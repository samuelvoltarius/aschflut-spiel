using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Stellt die Mühleneinrichtung (tools/haeuser/muehle.py) an die Stelle der einfachen Formen aus Spiel/Muehlenwelt.cs.
// Nur Bild: Sperren, Ankerpunkte, Drehung und Deckel kommen weiter aus der Mühle. Fehlen die Modelle, bleibt das alte Gerät stehen.
public static class Muehlengeraet {
 static readonly string[] satz={"mahlstein","muehlrad","radwelle","radlager","drehkreuz_fuss","drehkreuz","muehltruhe","muehltruhe_deckel","wandstaender"};
 // Höhe des Wandständers und Unterkante der Deckenbalken je Raum (Muehlenwelt.Halle).
 const float Staender=4.55f;
 public static int Gestellt;
 public static void Baue(Gestalt welt,Gebiet g,List<(Renderer[] netze,int raum)> sicht){
  Gestellt=0;if(welt==null||g==null||!g.Muehle)return;
  foreach(var id in satz)if(!Dinge.Da(id)){Ablauf.Log("Mühlengerät: "+id+" fehlt, die alten Formen bleiben");return;}
  var teil=new Dictionary<string,Transform>();foreach(var t in welt.knoten)if(t)teil[t.name]=t;
  foreach(var n in new[]{"Mühlrad","Wehrrad","Stauhebel","Truhe"})if(!teil.ContainsKey(n)){Ablauf.Log("Mühlengerät: Knoten "+n+" fehlt, die alten Formen bleiben");return;}
  int ebene=teil["Mühlrad"].gameObject.layer;
  foreach(var t in welt.knoten)if(t.name.StartsWith("Altgerät")||t.name=="Mühlrad"||t.name=="Wehrrad"||t.name=="Stauhebel"||t.name=="Truhe"){var r=t.GetComponent<Renderer>();if(r)r.forceRenderingOff=true;}
  void Setze(string id,Transform an,Vector3 ort,Quaternion dreh,Vector3 mass,float z){
   var d=Dinge.Setze(id,an,ebene);if(!d)return;d.transform.localPosition=ort;d.transform.localRotation=dreh;d.transform.localScale=mass;Gestellt++;sicht?.Add((d.GetComponentsInChildren<Renderer>(true),Muehlensicht.Raum(z)));}
  void Steht(string id,float x,float z,float winkel,float h=0,float gross=1,float hoch=1)=>Setze(id,welt.wurzel,new Vector3(x,g.GrundHoehe(new Vector2(x,z))+h,-z),Quaternion.Euler(0,winkel,0),new Vector3(gross,gross*hoch,gross),z);
  void Haengt(string id,string an,Quaternion dreh,float z)=>Setze(id,teil[an],Vector3.zero,dreh,Vector3.one,z);
  // Mahlwerk: drei Steinpaare, jedes anders gedreht
  for(int i=0;i<3;i++)Steht("mahlstein",-1.4f+i*1.4f,-64.6f,i*121);
  // Wasserrad aus drei gleichen Dritteln um die Achse
  for(int i=0;i<3;i++)Haengt("muehlrad","Mühlrad",Quaternion.Euler(i*120,0,0),-20);Haengt("radwelle","Mühlrad",Quaternion.identity,-20);Steht("radlager",-11.35f,-20,0);
  foreach(var (name,o) in new[]{("Wehrrad",Muehlenwelt.Wehrrad),("Stauhebel",Muehlenwelt.Stauhebel)}){Steht("drehkreuz_fuss",o.x,o.y,o.x*31);Haengt("drehkreuz",name,Quaternion.identity,o.y);}
  Steht("muehltruhe",Muehlenwelt.Truhe.x,Muehlenwelt.Truhe.y,0);Haengt("muehltruhe_deckel","Truhe",Quaternion.identity,Muehlenwelt.Truhe.y);
  // Kisten und Säcke bleiben innerhalb der alten Sperrkreise
  bool kiste=Dinge.Da("kiste_gross")&&Dinge.Da("kiste_klein"),sack=Dinge.Da("sack");
  if(kiste){
   Steht("kiste_gross",Muehlenwelt.Keilkiste.x,Muehlenwelt.Keilkiste.y,20);
   for(int i=0;i<Muehlenwelt.kisten.Length;i++){
    var p=Muehlenwelt.kisten[i];float w=i*37+8;var q=Quaternion.Euler(0,w,0);
    if(i%2==1&&sack){var v=q*new Vector3(0,0,.17f);Steht("kiste_gross",p.x+v.x,p.y-v.z,w);v=q*new Vector3(-.17f,0,-.32f);Steht("sack",p.x+v.x,p.y-v.z,w+25);v=q*new Vector3(.27f,0,-.29f);Steht("sack",p.x+v.x,p.y-v.z,w+200,0,.88f);}
    else{Steht("kiste_gross",p.x,p.y,w);var v=q*new Vector3(-.09f,0,.04f);Steht("kiste_klein",p.x+v.x,p.y-v.z,w+17,Dorfgeraet.KistenHoehe);}
   }
  }
  // Mehlsäcke in den Zwickeln des Mahlwerks, dort sperren die Steine ohnehin
  if(sack)foreach(var s in new[]{new Vector3(-.7f,-64.02f,15),new Vector3(.7f,-65.18f,190),new Vector3(-.7f,-65.18f,95),new Vector3(-2.32f,-64.75f,70)})Steht("sack",s.x,s.y,s.z);
  // Wandständer unter den Deckenbalken; nur wo wirklich Wand ist, halb im Mauerwerk
  void Reihe(float x,float z0,float schritt,int n,float balken){
   for(int i=0;i<n;i++)foreach(float s in new[]{-1f,1f}){
    float z=z0+schritt*i;bool wand=true;foreach(float d in new[]{-.3f,.3f})if(Muehlenwelt.Innen(new Vector2(s*(x+.5f),z+d))||!Muehlenwelt.Innen(new Vector2(s*(x-.5f),z+d)))wand=false;
    if(wand)Steht("wandstaender",s*(x+.15f),z,s*90,0,1,balken/Staender);}
  }
  Reihe(12,-1.5f,4,4,4.55f);Reihe(14,-13.5f,-4.6f,4,5.62f);Reihe(15,-43,-5,5,7.18f);
  Ablauf.Log("Mühlengerät: "+Gestellt+" Teile gestellt");
 }
}
}
