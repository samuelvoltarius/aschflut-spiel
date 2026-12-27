using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O22 / C02, C05: Haft auf Eis, Nässe und Schnee, Ausrutschen, Stolpern auf Geröll und Kanten, Übersteigen und Klettern.
// Alles flüchtig, nichts davon im Spielstand. Im Kampf gibt es keine Fehltritte, nur die Haft gilt immer.
public sealed class SprungUeber {
 public bool aktiv,klettern;
 public Vector2 von,ziel,hindernis; // hindernis: Punkt, auf den sich die Hand stützt
 public float hoehe;                // Höhe dieses Punkts über dem Absprung
}
public partial class Fahrt {
 public enum Fehltritt {Keiner,Stolpern,Rutschen}
 public const float StolperDauer=1.05f,RutschDauer=1.15f,TrittRuhe=11;
 public Fehltritt Tritt {get;private set;}
 public float TrittZeit {get;private set;}
 public int TrittSeite {get;private set;}
 public int Fehltritte {get;private set;}
 public float Haft {get;private set;}=1;
 internal Func<Vector2,bool> GeroellAm;
 float haftUhr,trittPause=6,trittWeg;int trittLos;
 public float TrittDauer=>Tritt==Fehltritt.Stolpern?StolperDauer:Tritt==Fehltritt.Rutschen?RutschDauer:0;
 // 0..1..0: rasch hinein, langsamer heraus.
 public float TrittStaerke=>Tritt==Fehltritt.Keiner?0:SmoothStep(0,1,InverseLerp(0,.13f,TrittZeit))*(1-SmoothStep(0,1,InverseLerp(.38f*TrittDauer,TrittDauer,TrittZeit)));
 public float TrittTempo=>1-(Tritt==Fehltritt.Stolpern?.32f:.3f)*TrittStaerke;
 // Nass ab .72, Schnee .70, blankes Eis .15 (Spielwerte, keine Reibungslehre).
 public static float HaftWert(float nass,float schnee,float eis)=>Clamp(1-.28f*Clamp01(nass)-.30f*Clamp01(schnee)-.85f*Clamp01(eis),.15f,1);
 // Wie schnell die Geschwindigkeit folgen darf. Bis nasser Boden bleibt alles wie bisher.
 public static float HaftRate(float haft)=>Lerp(.24f,1,Clamp01(InverseLerp(.15f,.68f,haft)));
 public static float RutschGefahr(float haft,float hang,float zug)=>haft>=.8f?0:Clamp01(.25f+.9f*Abs(hang)+.35f*Clamp01(zug)-.6f*haft);
 float Unebenheit(Vector2 q,Vector2 d)=>Abs(g.HoeheSpieler(q+d*.22f)+g.HoeheSpieler(q-d*.22f)-2*g.HoeheSpieler(q));
 internal void TrittAusloesen(Fehltritt art,int seite){Tritt=art;TrittZeit=0;TrittSeite=seite<0?-1:1;trittPause=TrittRuhe;if(art!=Fehltritt.Keiner)Fehltritte++;}
 void TrittTakt(float dt,Vector2 vor,bool langsam){
   trittPause=Max(0,trittPause-dt);
   if(Tritt!=Fehltritt.Keiner&&((TrittZeit+=dt)>=TrittDauer||Sprung.Aktiv||p.schub>0||Reitet||Wasser.Schwimmt))Tritt=Fehltritt.Keiner;
   if((haftUhr-=dt)<=0){haftUhr=.1f;var b=ReitBoden!=null&&g.Bruch?ReitBoden(p.ort):Vector4.zero;Haft=HaftWert(b.x,b.y,b.z);}
   float weg=Vector2.Distance(vor,p.ort);if(weg>1)return;trittWeg+=weg;if(trittWeg<1)return;
   trittWeg-=1;trittLos++;
   // Je gelaufenem Meter eine Entscheidung; wer geht, tritt sicher.
   if(probe||langsam||k.gefahr>0||trittPause>0||Tritt!=Fehltritt.Keiner||Sprung.Aktiv||p.schub>0||p.kunst>=0||Reitet||Wasser.Schwimmt||SturzSichtbar||BefreienRest>0)return;
   var d=Richtung(p.winkel);float muede=KraftMuede;
   float los=Repeat(Sin(trittLos*12.9898f+s.weltsaat%997*.713f)*43758.547f,1);
   float rutsch=RutschGefahr(Haft,KraftHang(p.ort,d),Sprung.v.magnitude/Max(.1f,fx.tempo)-.6f)*.3f;
   float stolper=(GeroellAm!=null&&GeroellAm(p.ort)?.05f:0)+(Unebenheit(p.ort,d)>.05f?.05f:0);
   if(los<rutsch*(1+muede))TrittAusloesen(Fehltritt.Rutschen,trittLos%2*2-1);
   else if(los>1-stolper*(1+1.5f*muede))TrittAusloesen(Fehltritt.Stolpern,trittLos%2*2-1);
 }

 // Übersteigen und Klettern laufen als Sprung, dessen Flug auf einem geprüften Weg über das Hindernis führt.
 // Noch nicht fertig (Klettern schwebt, Hand vor der Wand, Fuß in der Stufe): nur mit --trittbau, sonst wie bisher.
 // Kein Feld: Ein Aufruf von Ablauf aus dem Initialisierer von Fahrt kann vor Ablauf.args laufen und bricht dann den Start ab.
 public static bool TrittBau=>Ablauf.Flag("--trittbau");
 public const float UeberWeite=1.15f,UeberBreite=2.6f,KletterMin=.45f,KletterMax=1.75f;
 public readonly SprungUeber Ueber=new SprungUeber();
 // Übersteigbar sind liegende Stämme und Schutt. Häuser, Mauern, Tore und Dickicht bleiben zu.
 bool UeberKoerper(Vector2 q,out float hoch){
   hoch=0;
   if(g.wegstaemme!=null)foreach(var x in g.wegstaemme)if(x!=null&&x.aktiv&&StammAbstand(q,x.a,x.b)<x.radius+.341f){hoch=x.radius*2;return true;}
   if(g.baumbrueche!=null)foreach(var x in g.baumbrueche)if(x!=null&&x.sperrt&&x.gebiet==g.id&&StammAbstand(q,x.ort,x.spitze)<.16f+.341f){hoch=.45f;return true;}
   if(g.hausbau!=null&&g.Bruch)foreach(var h in g.hausbau)if((q-HausOrt[h.haus]).sqrMagnitude<49)for(int t=0;t<4;t++)if(h.sperrt[t]){
     Schuttlinie(h.haus,t,out var a,out var b);if(StammAbstand(q,a,b)<.42f+.341f){hoch=.6f;return true;}
   }
   return false;
 }
 // Ohne den Körper muss die ganze Strecke begehbar sein. So öffnet Übersteigen nie ein gesperrtes Gebiet.
 bool UeberGrundFrei(Vector2 a,Vector2 b){
   g.ohneStamm=true;
   try{int n=Max(1,CeilToInt(Vector2.Distance(a,b)/.1f));for(int i=0;i<=n;i++)if(!g.Frei(Vector2.Lerp(a,b,i/(float)n),.35f,Offen,true))return false;return true;}
   finally{g.ohneStamm=false;}
 }
 public bool UeberFinden(Vector2 richtung,out Vector2 ziel,out Vector2 kante,out float hoch,out bool klettern){
   ziel=kante=default;hoch=0;klettern=false;
   if(!TrittBau||probe||richtung.sqrMagnitude<.0001f||g.karst!=null&&g.karst.Drin(p.ort))return false;
   var d=richtung.normalized;
   return UeberKoerperFinden(d,out ziel,out kante,out hoch)||(klettern=KletterFinden(d,out ziel,out kante,out hoch));
 }
 bool UeberKoerperFinden(Vector2 d,out Vector2 ziel,out Vector2 kante,out float hoch){
   ziel=kante=default;hoch=0;float boden=g.HoeheSpieler(p.ort),beginn=0;
   for(float t=.1f;t<=UeberBreite+UeberWeite;t+=.1f){
     var q=p.ort+d*t;bool drin=UeberKoerper(q,out float h);
     if(beginn<=0){if(drin){beginn=t;kante=q+d*.3f;hoch=h;}else if(t>UeberWeite)return false;continue;}
     if(drin){hoch=Max(hoch,h);if(t-beginn>UeberBreite)return false;continue;}
     ziel=q+d*.1f;
     return Abs(g.HoeheSpieler(ziel)-boden)<=.7f&&g.Frei(ziel,.35f,Offen,true)&&UeberGrundFrei(p.ort,ziel);
   }
   return false;
 }
 // Klettern gibt es dort, wo Gehen an der Steigung scheitert (Gebiet.Gehe, freie Welt außerhalb des Tals).
 bool KletterFinden(Vector2 d,out Vector2 ziel,out Vector2 kante,out float hoch){
   ziel=kante=default;hoch=0;if(!g.Bruch||g.weltmodell==null||g.feld.Enthaelt(p.ort))return false;
   float boden=g.HoeheSpieler(p.ort),vor=boden,beginn=0,flach=0;
   for(float t=.1f;t<=UeberWeite+1.6f;t+=.1f){
     var q=p.ort+d*t;if(g.feld.Enthaelt(q)||!g.Frei(q,.35f,Offen,true)||Wasserreise.Tiefe(g,q)>.4f)return false;
     float h=g.HoeheSpieler(q),steigung=(h-vor)/.1f;vor=h;
     if(beginn<=0){if(steigung>.95f)beginn=t;else if(t>.8f)return false;continue;}
     if(h-boden>KletterMax+.15f||t-beginn>1.6f)return false;
     if(steigung>.7f){flach=0;continue;}
     if(flach==0)kante=q;if((flach+=.1f)<.29f)continue;
     hoch=g.HoeheSpieler(kante)-boden;if(hoch<KletterMin||hoch>KletterMax)return false;
     ziel=q;
     // Über der Kante darf kein Fels, Haus oder Karren stehen.
     var von=g.SzeneSpieler(p.ort);von.y=boden+hoch+.75f;var strecke=new Vector3(d.x,0,-d.y)*t;
     return !Physics.SphereCast(von,.24f,strecke.normalized,out _,t,1<<27,QueryTriggerInteraction.Ignore);
   }
   return false;
 }
 bool UeberBeginnen(Vector2 eingabe,bool will){
   var d=will?eingabe:Sprung.v.sqrMagnitude>.25f?Sprung.v:Richtung(p.winkel);
   if(!UeberFinden(d,out var ziel,out var kante,out float hoch,out bool klettern))return false;
   Ueber.aktiv=true;Ueber.klettern=klettern;Ueber.von=p.ort;Ueber.ziel=ziel;Ueber.hindernis=kante;Ueber.hoehe=hoch;return true;
 }
 // Bahn im Flug: erst hoch und heran, dann hinüber. Zurück kommt nie ein Punkt im Hindernis.
 public float UeberAnteil=>!Ueber.aktiv||!Sprung.Aktiv?0:Sprung.stufe==Sprungreise.Stufe.Ansatz?0:Sprung.stufe==Sprungreise.Stufe.Landung?1:Clamp01(Sprung.zeit/Lastpfad.Flug);
 void UeberSchritt(){
   if(!Ueber.aktiv)return;
   if(!Sprung.Aktiv||Sprung.frau!=p){Ueber.aktiv=false;if(p.hp>0&&!g.Frei(p.ort,.34f,Offen,true))p.ort=g.Nahe(p.ort,.342f,Offen,Ueber.von,wasser:true);return;}
   float t=UeberAnteil;t=Ueber.klettern?SmoothStep(0,1,InverseLerp(.45f,.95f,t)):SmoothStep(0,1,InverseLerp(.05f,.92f,t));
   p.ort=Vector2.Lerp(Ueber.von,Ueber.ziel,t);Sprung.ort=p.ort;p.winkel=p.richtung=Winkel(Ueber.ziel-Ueber.von);
   if(Sprung.stufe==Sprungreise.Stufe.Landung)Ueber.aktiv=false;
 }
}
public partial class Ablauf {
 // --- Darstellung: Arme, Rumpf und Hände vor dem Fußaufsatz (Spielerin.oberhaltung) ---
 const float StuetzWeite=.62f;
 float stuetz,stuetzUhr;bool stuetzLinks;Vector3 stuetzPunkt,stuetzNormal;Vector2 stuetzOrt;
 public float Abstuetzung=>stuetz;
 readonly Fehltrittkoerper trittKoerper=new Fehltrittkoerper();int trittGesehen;
 int GlNr(string n)=>held.rig.mass.nr[n];
 void Dreh(string n,float x,float y,float z,float w){if(Abs(w)>.001f)held.rig.DreheUm(GlNr(n),Quaternion.Euler(x*w,y*w,z*w));}
 bool HandFrei(bool links)=>fahrt.s.stil==3||fahrt.s.stil==0&&links;
 // Hand flach auf eine Fläche: Finger nach oben, Handfläche zur Wand.
 void HandAuf(bool links,Vector3 welt,Vector3 normale,float gewicht){
   if(gewicht<=.001f)return;
   var r=held.rig;string e=links?"_l":"_r";int a=GlNr("upperarm"+e),b=GlNr("lowerarm"+e),c=GlNr("hand"+e);
   var n=held.ort.InverseTransformDirection(normale).normalized;var ziel=held.ort.InverseTransformPoint(welt)-Vector3.up*r.hoehe;
   var lang=(r.stelle[GlNr("middle_01"+e)]-r.stelle[c]).normalized;
   var quer=r.stelle[GlNr("index_01"+e)]-r.stelle[GlNr("pinky_01"+e)];
   var flaeche=Vector3.Cross(lang,quer).normalized*(links?-1:1);
   var auf=Vector3.ProjectOnPlane(Vector3.up,n);if(auf.sqrMagnitude<.04f)auf=Vector3.ProjectOnPlane(Vector3.forward,n);auf.Normalize();
   var hand=Quaternion.LookRotation(-n,auf)*Quaternion.Inverse(Quaternion.LookRotation(flaeche,lang));
   var gelenk=ziel+n*.028f-auf*.06f;
   r.Kette(a,b,c,gelenk,r.stelle[a]+Vector3.down*.35f-Vector3.forward*.12f+Vector3.right*(Sign(r.stelle[a].x)*.18f),gewicht);
   // Nach der Kette hat sich die Hand mitgedreht: Drehung aus der jetzigen Lage bestimmen.
   lang=(r.stelle[GlNr("middle_01"+e)]-r.stelle[c]).normalized;quer=r.stelle[GlNr("index_01"+e)]-r.stelle[GlNr("pinky_01"+e)];
   flaeche=Vector3.Cross(lang,quer).normalized*(links?-1:1);
   hand=Quaternion.LookRotation(-n,auf)*Quaternion.Inverse(Quaternion.LookRotation(flaeche,lang));
   r.DreheUm(c,Quaternion.Slerp(Quaternion.identity,hand,gewicht));
 }
 // Wand in Armlänge suchen: feste Flächen der Ebene 27, möglichst senkrecht.
 bool StuetzSuche(bool links,out Vector3 punkt,out Vector3 normale){
   punkt=normale=default;var r=held.rig;float m=held.ort.lossyScale.x;
   var schulter=held.ort.TransformPoint(r.stelle[GlNr(links?"upperarm_l":"upperarm_r")]+Vector3.up*(r.hoehe-.08f));
   float seite=Sign(r.stelle[GlNr(links?"upperarm_l":"upperarm_r")].x),best=StuetzWeite*m;bool da=false;
   for(int i=0;i<6;i++){
     var dir=held.ort.rotation*(Quaternion.Euler(0,seite*i*18f,0)*Vector3.forward);
     if(!Physics.Raycast(schulter,dir,out var hit,best,1<<27,QueryTriggerInteraction.Ignore)||Abs(hit.normal.y)>.35f||hit.distance<.2f*m)continue;
     best=hit.distance;punkt=hit.point;normale=hit.normal;da=true;
   }
   return da;
 }
 void AbstuetzTakt(float dt){
   if(!Fahrt.TrittBau)return;
   var f=fahrt;var p=f.p;
   bool ruhe=!p.unterwegs&&p.tempo<.12f&&p.kunst<0&&p.schub<=0&&f.k.gefahr<=0&&!f.Sprung.Aktiv&&f.Wasser.Mischung<=0&&f.AktuelleBerufsaktion==null;
   bool halt=ruhe&&stuetz>0&&(p.ort-stuetzOrt).sqrMagnitude<.0025f;
   if(ruhe&&!halt&&stuetz<=0&&(stuetzUhr-=dt)<=0){
     stuetzUhr=.35f;
     foreach(bool links in new[]{true,false})if(HandFrei(links)&&StuetzSuche(links,out stuetzPunkt,out stuetzNormal)){stuetzLinks=links;stuetzOrt=p.ort;stuetz=.001f;halt=true;break;}
   }
   if(!ruhe)stuetzUhr=.6f;
   stuetz=MoveTowards(stuetz,halt?1:0,dt*(halt?2.2f:4.5f));
 }
 // Reaktion im Körper. Wird in Pose vor dem Fußaufsatz gerufen; wirkt nur auf die gezeigte Figur.
 void TrittHaltung(float dt){
   var f=fahrt;if(f==null||f.Reitet||held==null)return;
   // Stolpern und Ausrutschen: eigener Körper mit Schwung. Jeder Fehltritt fällt etwas anders aus.
   if(trittGesehen!=f.Fehltritte){trittGesehen=f.Fehltritte;if(f.Tritt!=Fahrt.Fehltritt.Keiner)trittKoerper.Beginne(f.Tritt,Lerp(.72f,1.08f,Repeat(f.Fehltritte*.618034f+.31f,1))*Lerp(.7f,1,Clamp01(f.Sprung.v.magnitude/4)));}
   trittKoerper.Schritt(held.rig,held.ort,dt,f.Sprung.Aktiv||f.p.kunst>=0||f.Wasser.Schwimmt);
   trittKoerper.Arme(held.rig,HandFrei(true)?1:.5f,HandFrei(false)?1:.5f);
   var u=f.Ueber;
   if(u.aktiv&&f.Sprung.Aktiv){
     float a=f.UeberAnteil;float w=SmoothStep(0,1,InverseLerp(0,.16f,a))*(1-SmoothStep(0,1,InverseLerp(u.klettern?.72f:.5f,u.klettern?.95f:.75f,a)));
     if(w>0){
       float boden=f.g.HoeheSpieler(u.von)+u.hoehe;var quer=held.ort.right*(.17f*groesse);
       var mitte=new Vector3(u.hindernis.x,boden,-u.hindernis.y);
       float seite=Sign(held.rig.stelle[GlNr("upperarm_l")].x);
       if(HandFrei(true)||u.klettern)HandAuf(true,mitte+quer*seite,Vector3.up,w);
       if(HandFrei(false))HandAuf(false,mitte-quer*seite,Vector3.up,w);
     }
   }
   AbstuetzTakt(dt);
   if(stuetz>0){
     float w=SmoothStep(0,1,stuetz);
     Dreh("spine_01",0,0,-Sign(held.rig.stelle[GlNr(stuetzLinks?"upperarm_l":"upperarm_r")].x)*2.4f,w);
     HandAuf(stuetzLinks,stuetzPunkt,stuetzNormal,w);
   }
 }
 // Zusätzlicher Hub beim Klettern: der Körper steigt an der Kante, bevor er hinübergeht.
 float UeberHub(Fahrt f){
   if(!f.Ueber.aktiv||!f.Sprung.InLuft)return 0;
   float t=f.UeberAnteil,ziel=f.g.HoeheSpieler(f.Ueber.ziel),von=f.g.HoeheSpieler(f.Ueber.von);
   float weg=Lerp(von,ziel,SmoothStep(0,1,InverseLerp(0,f.Ueber.klettern?.6f:.8f,t)));
   return weg-f.g.HoeheSpieler(f.p.ort);
 }
 // Stufen und kleine Kanten: Die Wurzel gleitet, statt je Stufe zu springen.
 float stufenRest,stufenAlt;Vector2 stufenOrt;bool stufenBekannt;
 public float StufenRest=>stufenRest;
 float StufenAusgleich(float dt){
   if(!Fahrt.TrittBau)return 0;
   var f=fahrt;float h=f.g.HoeheSpieler(f.p.ort);float weg=Vector2.Distance(stufenOrt,f.p.ort),dh=h-stufenAlt;
   if(!stufenBekannt||weg>1||f.Wasser.Mischung>0)stufenRest=0;
   else if(Abs(dh)>.045f&&Abs(dh)<.5f&&Abs(dh)>weg*.8f)stufenRest=Clamp(stufenRest-dh,-.4f,.4f);
   stufenOrt=f.p.ort;stufenAlt=h;stufenBekannt=true;
   stufenRest*=Exp(-Max(0,dt)*11);if(Abs(stufenRest)<.0005f)stufenRest=0;
   return stufenRest;
 }
}
}
