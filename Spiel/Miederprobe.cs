using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // O55: Wie nah liegt der Saum des Mieders am Leib? Ruhe, Gehen und Anhalten, Stufenaufstieg mit gehobenen Armen.
 // Grenzen mit --o55: Ruhe 15 mm, Geste 30 mm. Vor O55 gab es für den Saum keine Grenze (die Probe kam erst mit c7d2a0e5):
 // Ohne den Schalter wird der Saum nur gemessen, geprüft werden Bahnen und Innenteil. Ohne den Stufenaufstieg im Spiel entfällt die Geste (Zeile „Arme“ bleibt klein).
 // Heldin 1 und 2 heben die Arme nur mit --leben-alle, sonst behalten sie die Waffe in der Hand.
 // Bilder nur als ganze Figur, von vorn, von der Seite und von hinten.
 IEnumerator Miederprobe(){
  var c=CultureInfo.InvariantCulture;Bereit();ton.stumm=true;int profil=int.Parse(Arg("--profil","0"),c),fehler=0;string stand=Arg("--stand","neu");
  var f=new Fahrt(profil,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);versteckt=true;
  var start=f.p.ort;Vector2 weg=Vector2.right;float weit=-1;
  for(int n=0;n<40;n++){var o=f.g.Nahe(f.p.ort+new Vector2(Mathf.Cos(n*2.4f),Mathf.Sin(n*2.4f))*(2+n*.35f),1.2f,true,f.p.ort);for(int i=0;i<8;i++){var r=new Vector2(Mathf.Cos(i*Mathf.PI/4),Mathf.Sin(i*Mathf.PI/4));float w=0;while(w<5&&f.g.Frei(o+r*w,1.1f,true,true))w+=.25f;if(w>weit){weit=w;weg=r;start=o;}}}
  f.p.ort=start;f.p.winkel=f.p.richtung=Fahrt.Winkel(weg);const float dt=1/30f;
  void Bilder(string name){film.druck=null;for(int s=0;s<4;s++){var r=held.ort;float g=r.lossyScale.y;var ziel=r.position+Vector3.up*.98f*g;var von=ziel+Quaternion.Euler(0,new[]{-15,75,180,-80}[s],0)*r.forward*4.6f*g+Vector3.up*.1f*g;cam.transform.position=von;cam.transform.LookAt(ziel);cam.fieldOfView=30;Foto("Mieder_"+stand+"_"+name+"_"+s,640,900);if(s==0){cam.transform.position=ziel+(von-ziel).normalized*9*g+Vector3.up*2.2f*g;cam.transform.LookAt(ziel);cam.fieldOfView=42;Foto("Mieder_"+stand+"_"+name+"_spielweite",1280,800);}}}
  float saum=0,ecke=0,drittel=0,hoch=-9,tief=9,arm=0,taille=0;int hinter=0;
  void Null(){saum=ecke=drittel=arm=0;hoch=-9;tief=9;hinter=0;}
  void Miss(){foreach(var b in held.abdeckung.bahnen.Take(2)){b.Saummass(held.gewebe,ref saum,ref ecke,ref drittel,ref hoch,ref tief);hinter=Mathf.Max(hinter,b.Dahinter(held.gewebe,true));}
   var g=held.rig;arm=Mathf.Max(arm,Mathf.Max(g.stelle[g.mass.nr["hand_l"]].y,g.stelle[g.mass.nr["hand_r"]].y)-g.stelle[g.mass.nr["pelvis"]].y);taille=g.stelle[g.mass.nr["pelvis"]].y+g.hoehe;}
  void Urteil(string name,float grenze){bool neu=Seidenbahn.angemessen,gut=(!neu||saum<=grenze&&ecke<=grenze+.005f)&&hinter==0&&held.abdeckung.bahnen.Take(2).All(b=>b.Aktiv);if(!gut)fehler++;string Mm(float x)=>(x*1000).ToString("F0",c);
   Log((gut?"":"ABWEICHUNG | ")+"MIEDER | "+stand+" | Profil "+profil+" | "+name+" | Saum "+Mm(saum)+" mm ("+(neu?"Grenze "+Mm(grenze):"nur gemessen, vor O55 ohne Grenze")+") | seitliche Ecke "+Mm(ecke)+" | unteres Drittel "+Mm(drittel)+" | hinter dem Innenteil "+hinter+" | Saumhöhe über dem Becken "+Mm(tief-taille)+" bis "+Mm(hoch-taille)+" | Hand "+Mm(arm));}
  InsBild(.016f,true);for(int i=0;i<90;i++){InsBild(dt);if(i%10==9)yield return null;}
  Null();for(int i=0;i<60;i++){InsBild(dt);Miss();if(i%10==9)yield return null;}Urteil("Ruhe",.015f);Bilder("ruhe");yield return null;
  Null();float ging=0;for(int i=0;i<110;i++){var a=f.p.ort;f.k.gegner.Clear();bool geht=i<55&&ging<weit-.7f;f.Reisetick(dt,geht?weg:default,true,false,false,f.p.ort,0);ging+=Vector2.Distance(a,f.p.ort);InsBild(dt);Miss();if(i==40)Bilder("gehen");if(i%6==5)yield return null;}Urteil("Gehen und Anhalten, "+ging.ToString("F1",c)+" m",.030f);
  // Die Waffe ist verstaut, sonst bleiben die Arme unten.
  f.k.gegner.Clear();f.k.gefahr=0;for(int i=0;i<40;i++){held.zeichen.arbeitVerwahrt=1;InsBild(dt);}yield return null;
  f.Anstoss("level",f.p.ort,id:10);Null();float gipfel=-9;
  for(int i=0;i<276;i++){f.k.gegner.Clear();f.k.gefahr=0;versteckt=true;held.zeichen.arbeitVerwahrt=1;Bildgang(Fahrt.Takt);Miss();if(i==90||i==130||i==165)Bilder("geste"+i);gipfel=Mathf.Max(gipfel,arm);if(i%6==5)yield return null;}
  Urteil("Stufenaufstieg",.030f);if(gipfel<.35f)Log("MIEDER | Hinweis: Arme nicht gehoben, Geste fehlt in diesem Stand");
  Log("MIEDER | Ende Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
