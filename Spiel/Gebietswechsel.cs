using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Glockenbruch 0.9.0 (20 Zonen) -> 0.9.1 (32 Zonen, 416 m x 416 m um 0/-32).
// Die Zonen 0 bis 19 behalten ihre Nummern, rücken aber auseinander. Umgezogen wird
// nur im Speicher, beim Eintritt in das neue Gelände; die Datei bleibt bis zum nächsten Speichern unberührt.
public static class Gebietswechsel {
 public const int ZonenAlt=20,ZonenNeu=32,Welt=1;
 static readonly Vector2[] Vorher={
   new Vector2(0,54),new Vector2(-32,31),new Vector2(-58,-6),new Vector2(33,32),new Vector2(59,-4),
   new Vector2(0,-39),new Vector2(3,-72),new Vector2(-63,38),new Vector2(61,40),new Vector2(-39,5),
   new Vector2(38,6),new Vector2(0,24),new Vector2(0,-8),new Vector2(-24,-9),new Vector2(23,-8),
   new Vector2(-21,51),new Vector2(21,51),new Vector2(0,6),new Vector2(-15,-55),new Vector2(16,-55)};
 static readonly Vector2[] Nachher={
   new Vector2(0,54),new Vector2(-32,31),new Vector2(-126,-25),new Vector2(33,32),new Vector2(126,-25),
   new Vector2(0,-39),new Vector2(3,-177),new Vector2(-96,52),new Vector2(96,62),new Vector2(-78,12),
   new Vector2(80,14),new Vector2(0,24),new Vector2(0,-8),new Vector2(-58,-26),new Vector2(58,-26),
   new Vector2(-21,51),new Vector2(21,51),new Vector2(0,6),new Vector2(-55,-105),new Vector2(61,-110)};
 static readonly float[] Radien={
   14,14,16.3f,14.4f,16,11,17.4f,10.3f,11.4f,12,12,12,11.1f,9,9,9.3f,9.7f,8.3f,7.5f,7.6f};
 public static Vector2 Versatz(int zone)=>Nachher[zone]-Vorher[zone];
 // Punkte ohne Zone folgen den Zonen ringsum; je näher am Zonenrand, desto stärker.
 public static Vector2 Verschiebe(Vector2 p){
   Vector2 summe=Vector2.zero;float gewicht=0;
   for(int i=0;i<ZonenAlt;i++){
      float d=Max(.25f,Vector2.Distance(p,Vorher[i])-Radien[i]),w=1/(d*d);
      summe+=Versatz(i)*w;gewicht+=w;
   }
   return gewicht>0?p+summe/gewicht:p;
 }
 static Vector2 Verschiebe(Vector2 p,int zone)=>zone>=0&&zone<ZonenAlt?p+Versatz(zone):Verschiebe(p);
 public static bool Unmigriert(Chronik s){
   foreach(var k in s.reisen)if(k.id==2&&k.welt==0)return true;
   return false;
 }
 // Gibt true zurück, wenn mindestens ein Kapitel umgezogen wurde. Ein zweiter Aufruf ändert nichts.
 public static bool Umziehen(Chronik s){
   bool getan=false;
   foreach(var k in s.reisen){
      if(k.id!=2||k.welt!=0||k.gesehen==null||k.gesehen.Length!=ZonenAlt)continue;
      var gesehen=new bool[ZonenNeu];
      Array.Copy(k.gesehen,gesehen,ZonenAlt);k.gesehen=gesehen;
      var f=k.frau;
      if(f!=null){
         f.ort=Verschiebe(f.ort);
         if(f.ziel!=Vector2.zero)f.ziel=Verschiebe(f.ziel);
         if(f.folgeziel!=Vector2.zero)f.folgeziel=Verschiebe(f.folgeziel);
      }
      foreach(var m in k.gegner){
         var abstand=m.ort-m.heim;
         m.heim=Verschiebe(m.heim,m.zone);m.ort=m.heim+abstand;
      }
      foreach(var l in k.beute)l.ort=Verschiebe(l.ort);
      foreach(var z in k.zeichen)z.ort=Verschiebe(z.ort);
      foreach(var z in k.reste)z.ort=Verschiebe(z.ort);
      foreach(var e in k.strahlen){e.ort=Verschiebe(e.ort);e.quelle=Verschiebe(e.quelle);}
      foreach(var r in k.warten)r.ort=Verschiebe(r.ort);
      k.welt=Welt;k.umgezogen=true;getan=true;
      Ablauf.Log($"Gebietswechsel · Glockenbruch von 0.9.0 umgezogen · {k.gegner.Count} Gegner, {k.beute.Count} Beute");
   }
   return getan;
 }
 public static bool Erreichbar(Fahrt f,Vector2 ziel){
   var weg=new List<Vector2>();
   if(!f.g.suche.Finde(f.g.altar.P,ziel,f.Offen,weg)||weg.Count==0)return false;
   return Vector2.Distance(ziel,weg[weg.Count-1])<.6f;
 }
 // Läuft einmal nach dem Umzug, wenn Gelände und Kapitel zusammenpassen.
 public static void Absichern(Fahrt f){
   var k=f.k;var g=f.g;
   if(!k.umgezogen||!g.Bruch||g.zones.Length<ZonenNeu)return;
   k.umgezogen=false;
   // Die neuen Zonen bevölkern, ohne vorhandene Gegner, Bosse oder Schlüssel anzutasten.
   bool neuBesetzt=false;
   foreach(var m in k.gegner)if(m.zone>=ZonenAlt)neuBesetzt=true;
   int dazu=0;
   if(!neuBesetzt&&!k.gewonnen)foreach(var a in g.spawn)if(a.zone>=ZonenAlt){f.Stelle(a.k,a.P,a.zone,a.elite);dazu++;}
   foreach(var m in k.gegner)if(m.hp>0&&!g.Frei(m.ort,m.r,true))m.ort=m.heim;
   foreach(var l in k.beute)if(!g.Frei(l.ort,.243f,true))l.ort=g.Nahe(f.p.ort,.243f,true,g.altar.P);
   var p=f.p;
   if(!Erreichbar(f,p.ort)){
      var ziele=new List<Vector2>();
      foreach(var s in g.shrines)ziele.Add(s.P);
      foreach(var z in g.zones)ziele.Add(z.P);
      var von=p.ort;
      ziele.Sort((a,b)=>Vector2.Distance(a,von).CompareTo(Vector2.Distance(b,von)));
      var neu=g.altar.P;
      foreach(var z in ziele){
         var q=g.Nahe(z,.342f,f.Offen,g.altar.P);
         if(g.Frei(q,.34f,f.Offen)&&Erreichbar(f,q)){neu=q;break;}
      }
      p.ort=neu;p.unterwegs=false;f.Stopp();
      f.Sage("Das Gelände ist gewachsen. Du stehst an einem nahen Wegpunkt.");
      Ablauf.Log($"Gebietswechsel · Standort {von} nicht erreichbar, Wegpunkt {neu}");
   }
   Ablauf.Log($"Gebietswechsel · abgesichert · {dazu} neue Gegner");
 }
}
}
