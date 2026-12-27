using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Leben im Jagdgebiet (C14): Tageslauf und Wetter je Verband, feste Ruhe- und Futterplätze, Begegnungen zwischen
// Verbänden, Rückzug der Bosse beim Phasenwechsel, Schäden an der Umgebung und Vorzeichen vor der Arena.
public partial class Fahrt {
 [NonSerialized] float witterung,witterungTakt,kontaktTakt;
 public float RegenJetzt=>witterung;
 public static float Tagphase(float zeit)=>Weltzeit.Tagphase(zeit);
 public bool Nachtzeit{get{float t=Tagphase(k.zeit);return t>=.65f&&t<.95f;}}
 // Wie rege ein Verband ist: Glut liebt Wärme und Licht, Nebel Nacht und Regen, Horn den Tag bei trockenem Wetter.
 public float Regsam(Wache m){
   if(!g.Bruch)return 1;
   int art=Jagdart(m);bool nacht=Nachtzeit;float regen=witterung;
   return Clamp01(art==0?(nacht?.3f:1)*(1-.55f*regen):art==1?(nacht?1:.72f)+.4f*regen:(nacht?.4f:1)*(1-.35f*regen));
 }
 // Sicht leidet nachts und im Regen, nur der Nebelverband sieht nachts besser.
 float WetterSicht(Wache m)=>!g.Bruch?1:(Nachtzeit?Jagdart(m)==1?1.1f:.82f:1)*(1-.18f*witterung);
 float WetterGehoer=>g.Bruch?1-.35f*witterung:1;

 // Ruheplatz in Deckung, Futterplatz im Offenen: je Tier einmal gesucht, danach fest.
 void Plaetze(Wache m){
   if(m.plaetze)return;
   m.plaetze=true;m.ruheort=m.futterort=m.heim;
   float ruhig=1e6f,frei=-1;uint los=(uint)(m.k*7919+(int)(m.heim.x*97)+(int)(m.heim.y*389)+31);
   for(int i=0;i<20;i++){
     los=los*1664525+1013904223;float a=(los>>8&0xffff)/65536f*2*PI;los=los*1664525+1013904223;float l=.35f+.6f*(los>>8&0xffff)/65536f;
     var q=m.heim+Richtung(a)*(Revier(m)*l);
     if(g.Bezirk(q)!=m.zone||!g.Direkt(m.heim,q,m.r+.02f,Offen))continue;
     float luft=g.feld!=null&&g.feld.Enthaelt(q)?g.feld.Luft(q):2;
     if(luft<ruhig){ruhig=luft;m.ruheort=q;}
     if(luft>frei){frei=luft;m.futterort=q;}
   }
 }
 // Verschiedene Verbände gehen sich aus dem Weg: das schwächere Tier weicht, das stärkere droht.
 void Artbegegnung(Wache m){
   if(!g.Bruch||m.Boss>=0||m.ergeben||m.verschont)return;
   foreach(var q in k.gegner){
     if(q==m||q.hp<=0||q.ruf||q.alarm>0||q.Boss<0&&Jagdart(q)==Jagdart(m))continue;
     float d=Vector2.Distance(q.ort,m.ort);if(d>(q.Boss>=0?9:5.5f)||!Sicht(m.ort,q.ort))continue;
     if(q.max>m.max*1.15f){
       var weg=(m.ort-q.ort).normalized;
       for(int i=0;i<5;i++){
         var ziel=m.ort+Richtung(Winkel(weg)+(i%2==1?1:-1)*((i+1)/2)*.5f)*3;
         if(Vector2.Distance(ziel,m.heim)<Revier(m)+1.1f&&g.Direkt(m.ort,ziel,m.r+.02f,Offen)){m.tat=Tat.Streifen;m.tatziel=ziel;m.tatzeit=4;m.weicht=4;return;}
       }
     }else if(m.max>q.max*1.15f&&d<4.5f){m.tat=Tat.Wachen;m.tatzeit=Max(m.tatzeit,1.6f);m.droht=1.6f;m.winkel=Winkel(q.ort-m.ort);return;}
   }
 }

 // Wanderzug: ab und zu zieht ein einzelnes Tier an den Rand eines Nachbarreviers, bleibt dort eine Weile und kehrt heim.
 public const float ZugWeite=60,Zugpause=25;
 [NonSerialized] float zugTakt=8;
 bool ZugWaehlen(){
   if(k.gegner.Exists(m=>m.gast&&m.hp>0))return false;
   foreach(var m in k.gegner){
     if(m.hp<=0||m.Boss>=0||m.elite||m.ruf||m.k%3!=0||m.alarm>0||m.ergeben||m.verschont||m.geflohen||IstGeleitAngreifer(m)||Regsam(m)<.6f||!Offen&&g.Zu(m.zone))continue;
     float d=Vector2.Distance(m.ort,p.ort);if(d<14||d>AlltagWeite-5)continue;
     if(Eigenlos(m)<.5f)continue;
     Wache ziel=null;float best=ZugWeite;
     foreach(var q in k.gegner){
       if(q.hp<=0||q.Boss>=0||q.ruf||Jagdart(q)==Jagdart(m)||!Offen&&g.Zu(q.zone))continue;
       float l=Vector2.Distance(m.heim,q.heim);if(l<best){best=l;ziel=q;}
     }
     if(ziel!=null&&ZugStarten(m,ziel))return true;
   }
   return false;
 }
 public bool ZugStarten(Wache m,Wache ziel){
   var her=(m.heim-ziel.heim).normalized;
   for(int i=0;i<9;i++){
     var q=ziel.heim+Richtung(Winkel(her)+(i%2==1?1:-1)*((i+1)/2)*.4f)*4.2f;
     if(!g.Frei(q,m.r+.05f,Offen))continue;
     var weg=new List<Vector2>();if(!g.suche.Finde(m.ort,q,Offen,weg)||weg.Count==0)continue;
     if(!m.gast)m.urheim=m.heim;
     m.gast=true;m.zug=weg;m.heimzug=false;m.gastzeit=24;return true;
   }
   return false;
 }
 // Wahr, solange das Tier unterwegs ist. Sein Revier wandert mit, damit Wahrnehmung und Rückweg stimmen.
 bool Durchzug(Wache m,float dt){
   if(!m.gast)return false;
   if(m.zug==null||m.zug.Count==0){
     if(m.heimzug){m.heim=m.urheim;m.gast=m.heimzug=false;m.zug=null;m.tatzeit=0;return false;}
     if((m.gastzeit-=dt)>0)return false;
     var weg=new List<Vector2>();m.heimzug=true;
     if(g.suche.Finde(m.ort,m.urheim,Offen,weg)&&weg.Count>0)m.zug=weg;
     else if(Vector2.Distance(m.ort,p.ort)>22)m.ort=m.urheim;
     else{m.heimzug=false;m.gastzeit=6;}
     return true;
   }
   m.bewegt=false;m.tat=Tat.Streifen;m.tatzeit=0;
   if(Vector2.Distance(m.ort,m.zug[0])<.35f){m.zug.RemoveAt(0);m.zugstau=0;}
   else if(!Schreite(m,Winkel(m.zug[0]-m.ort),m.tempo*.62f,dt)){m.zugstau+=dt;if(m.zugstau>2){m.zugstau=0;m.zug.RemoveAt(0);}}
   m.heim=m.ort;return true;
 }

 // Bosse lösen sich beim Phasenwechsel vom Kampf: sie weichen in ihrer Arena zurück, nehmen halben Schaden und greifen erst danach an.
 public const float Absetzdauer=1.5f;
 void PhaseBeginnt(Wache m){
   k.zeichen.RemoveAll(z=>z.wer==m.id);m.gesang=m.ritt=0;m.absetzen=Absetzdauer;
 }
 bool Absetzen(Wache m,float d,float dt){
   if(m.absetzen<=0||m.Boss<0)return false;
   m.absetzen=Max(0,m.absetzen-dt);var mitte=g.zones[m.zone].P;float weit=g.zones[m.zone].r;
   var weg=(m.ort-Zort(m)).normalized;if(weg.sqrMagnitude<.5f)weg=Richtung(m.winkel+PI);
   if(d<9){
     float best=-1,wahl=0;
     for(int i=0;i<7;i++){
       float a=Winkel(weg)+(i%2==1?1:-1)*((i+1)/2)*.45f,l=0;
       while(l<3&&Vector2.Distance(m.ort+Richtung(a)*(l+.5f),mitte)<weit&&g.Frei(m.ort+Richtung(a)*(l+.5f),m.r,Offen))l+=.5f;
       if(l-i*.2f>best){best=l-i*.2f;wahl=a;}
     }
     var alt=m.ort;m.ort=g.Gehe(alt,Richtung(wahl)*(dt*m.tempo*2.1f),m.r,Offen);m.bewegt=Vector2.Distance(alt,m.ort)>.0005f;
   }
   m.winkel+=Abstand(m.winkel,Winkel(Zort(m)-m.ort))*Min(1,dt*6);
   if(m.absetzen<=0){m.warten=Min(m.warten,.35f);BossUmwelt(m,1);Anstoss("summon",m.ort,m.farbe,r:3.1f);}
   return true;
 }
 float AbsetzFaktor(Wache m)=>m.absetzen>0?.5f:1;
 // Große Tiere hinterlassen Spuren in der Welt: aufgerissener Boden, umgestürzte Bäume, beim Glutboss Feuer.
 void BossUmwelt(Wache m,float wucht){
   if(!g.Bruch||m.Boss<0)return;
   NarbeSetzen(m.ort,m.r+.7f*wucht,m.Boss,m.winkel);
   BaumRammen(m.ort,m.r+2.4f,m.ort,"boss."+m.Boss);
   if(m.Boss==0)Brandfunke?.Invoke(m.ort,m.r+2,1.1f*wucht);
 }

 // Vorzeichen: Ruf aus der Ferne, Laub, das sich in seine Richtung regt, und eine Fährte bis zur Arena.
 public Action<int,int,float,List<Vector2>> Faehrtenbild;
 public Action<Vector2,Vector2> Luftstoss;
 [NonSerialized] float[] fernruf;[NonSerialized] readonly Dictionary<int,List<Vector2>> faehrten=new Dictionary<int,List<Vector2>>();
 [NonSerialized] readonly HashSet<int> gelesen=new HashSet<int>();
 public IReadOnlyList<Vector2> Faehrte(Wache m)=>faehrten.TryGetValue(m.id,out var l)?l:null;
 static readonly string[] Himmelsworte={"Norden","Nordosten","Osten","Südosten","Süden","Südwesten","Westen","Nordwesten"};
 // Karte: kleineres y liegt im Norden.
 public static string Himmelsrichtung(Vector2 v)=>Himmelsworte[RoundToInt(Repeat(Atan2(v.x,-v.y),2*PI)/(PI/4))%8];
 void Vorzeichen(float dt){
   if(!g.Bruch||probe||k.gegner.Count==0)return;
   if(fernruf==null)fernruf=new float[]{3,6,9};
   foreach(var m in k.gegner){
     if(m.hp<=0||m.ruf||m.Boss<0&&!m.elite)continue;
     float d=Vector2.Distance(m.ort,p.ort);
     if(d<75&&m.alarm<=0){
       if(!faehrten.TryGetValue(m.id,out var spur)){
         spur=new List<Vector2>();faehrten[m.id]=spur;FaehrteSuchen(m,spur);
         if(spur.Count>1)Faehrtenbild?.Invoke(m.id,Jagdart(m),m.hoch,spur);
       }
       if(!gelesen.Contains(m.id)&&k.gefahr<=0)foreach(var q in spur)if((q-p.ort).sqrMagnitude<2.6f){
         gelesen.Add(m.id);
         Sage("Frische Fährte: "+Jagdtier(m)+", nach "+Himmelsrichtung(m.ort-p.ort)+", etwa "+RoundToInt(d/5)*5+" m.");break;
       }
     }
     if(m.Boss<0||m.alarm>0||d<16||d>62||g.Zu(m.zone)&&!Offen)continue;
     fernruf[m.Boss]-=dt;if(fernruf[m.Boss]>0)continue;
     fernruf[m.Boss]=13+5*Eigenlos(m);
     Anstoss("fernruf",m.ort,m.farbe,m.Boss);Luftstoss?.Invoke(p.ort,(p.ort-m.ort).normalized*Lerp(5,1.6f,d/62));
   }
 }
 // Letztes Stück des Wegs, auf dem das Tier in sein Revier gezogen ist.
 void FaehrteSuchen(Wache m,List<Vector2> spur){
   var weg=new List<Vector2>();var von=g.altar.P;bool da=g.suche.Finde(von,m.heim,true,weg);
   // Liegt Wasser oder ein Riegel dazwischen, kam das Tier aus der näheren Umgebung.
   for(int i=0;i<13&&!da;i++){
     von=i==0?p.ort:m.heim+Richtung(Eigenlos(m)*2*PI+i*5*PI/12)*34;
     da=g.Frei(von,.36f,true)&&g.suche.Finde(von,m.heim,true,weg);
   }
   if(!da||weg.Count==0)return;
   weg.Insert(0,von);
   float rest=m.Boss>=0?42:16;var q=weg[weg.Count-1];spur.Add(q);
   for(int i=weg.Count-2;i>=0&&rest>0;i--){
     while(rest>0){
       var v=weg[i]-q;float l=v.magnitude;if(l<.6f)break;
       q+=v/l*.6f;rest-=.6f;spur.Add(q);
     }
   }
   spur.Reverse();
 }
 void JagdlebenTick(float dt){
   if(!g.Bruch)return;
   if((witterungTakt-=dt)<=0){witterungTakt=1;witterung=FischWetterQuelle!=null?Clamp01(FischWetterQuelle(p.ort).regen):0;}
   Vorzeichen(dt);
   if((zugTakt-=dt)<=0){zugTakt=Zugpause;if(!probe&&k.gefahr<=0)ZugWaehlen();}
   if((kontaktTakt-=dt)>0)return;
   kontaktTakt=.5f;
   foreach(var m in k.gegner)if(m.hp>0&&m.alarm<=0&&m.verdacht<=0&&m.weicht<=0&&(m.ort-p.ort).sqrMagnitude<AlltagWeite*AlltagWeite)Artbegegnung(m);
 }
}
}
