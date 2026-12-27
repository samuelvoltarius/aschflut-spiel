using System;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Prüffilm --klassenfilm: der Flutrufer wirkt im echten Kampf seine Künste, im Stand und im Lauf, mit naher Kamera (O70).
// Prüft nebenbei, dass das Wasser beim Auslösen an der Kelle beginnt und die Bewegung nach dem Kampf ganz ausklingt.
public partial class Ablauf {
 IEnumerator Klassenfilm(){
  Bereit();var f=KpFertig(Flutlehre.Klasse,2,9).f;Einschiffen(f);yield return null;for(int i=0;i<20;i++)Bildgang(Fahrt.Takt);
  var n=new Kampfmessung(f);n.Frisch(0);int bild=0;float fehlt=0,spitze=0;string text="";
  void Nah(float seite,float weit){var r=held.ort;float g=r.lossyScale.y;var ziel=r.position+Vector3.up*1.0f*g;var d=Quaternion.Euler(0,seite,0)*r.forward;cam.transform.position=ziel+d*weit*g+Vector3.up*.25f*g;cam.transform.LookAt(ziel);cam.fieldOfView=30;}
  var folge=new (string name,int[] kuenste,bool lauf,float seite)[]{("schwarz",new[]{0,0,0},false,-50),("stroemung",new[]{1},false,-50),("strudel",new[]{2},false,-50),("sturzwelle",new[]{3},false,-50),("mantel",new[]{4},false,-50),("springflut",new[]{5},false,-50),("vorn",new[]{0,0,0,3},false,25),("lauf",new[]{0,0,0},true,-70)};
  foreach(var (name,kuenste,lauf,seite) in folge){
   f.k.gegner.Clear();f.k.flutwellen.Clear();f.k.strahlen.Clear();f.k.quellbecken.Clear();flutspuren.Clear();f.p.huelle=0;f.p.kunst=-1;f.p.folge=0;var z=n.Gegner(2,lauf?9f:5f,ruhig:true);z.hp=z.max=1e6f;
   for(int i=0;i<30;i++)Bildgang(Fahrt.Takt);
   int dran=0;bool war=false;
   for(int i=0;i<(name=="vorn"?170:lauf?110:kuenste.Length*40+60);i++){
    f.p.fokus=f.fx.fokus;f.k.gefahr=1;if(dran<kuenste.Length&&i>5&&(f.p.kunst<0||f.p.gesendet&&f.p.aktion>=f.p.bereit)){f.p.cd[kuenste[dran]]=0;if(f.Wirke(kuenste[dran],z.ort,null,true,z.id))dran++;}
    bool vorher=f.p.kunst>=0&&!f.p.gesendet;if(lauf)Bildgang(Fahrt.Takt,KeyCode.D);else Bildgang(Fahrt.Takt);var s=held.rig.schlag;
    if(s!=null&&s.gewicht>.99f)fehlt=Max(fehlt,s.Fehlt);
    if(vorher&&f.p.gesendet&&s!=null){war=true;spitze=Max(spitze,(held.zeichen.punkt-held.ort.TransformPoint(s.Ort+s.Lage*Vector3.up*.814f)).magnitude);}
    if(i%2==0){Nah(seite,4.6f);Foto("Klasse-"+name+"-"+(i/2).ToString("D3"),720,800);bild++;yield return null;}
   }
   for(int i=0;i<40;i++)Bildgang(Fahrt.Takt);
   text+=$"{name} {(war?"gewirkt":"OHNE WIRKUNG")} Rest {held.rig.schlag?.gewicht??-1:F2}, ";
  }
  Log($"Klassenfilm | {bild} Bilder | {text}Hand verfehlt höchstens {fehlt*100:F1} cm | Wirkpunkt neben der Kelle höchstens {spitze*100:F1} cm");Application.Quit(0);
 }
}
}
