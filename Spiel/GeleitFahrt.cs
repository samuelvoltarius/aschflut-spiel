using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 float geleitFolgenSichtTimer;
 void GeleitMeldeNah(Handelsroute r,string text){
   Vector2 ort=Handelsposition(r);if((p.ort-ort).sqrMagnitude<=400)Anstoss("geleit",ort,text:text);
 }
 void GeleitPlanen(Handelsroute r){
   if(r.GeleitPlanFest)return;
   bool alarm=false;Vector2 ort=Handelsposition(r);
   foreach(var m in k.gegner)if(m.hp>0&&m.alarm>0&&(m.ort-ort).sqrMagnitude<225){alarm=true;break;}
   r.GeleitPlan=s.Wurf()<(alarm?.65:.35)?(int)(s.Wurf()*3)+1:-1;
   r.GeleitPlanFest=true;geaendert=true;
 }
 public bool GeleitAnnehmen(){
   if(!g.Bruch||probe||Markt.routen.Count!=1)return false;
   var r=Markt.routen[0];
   if(r.GeleitStatus!=0||r.UeberfallPhase>=2||(p.ort-Handelsposition(r)).sqrMagnitude>144)return false;
   r.GeleitStatus=1;geaendert=true;Anstoss("geleit",p.ort,text:"Geleit angenommen · Beschütze die Fracht");return true;
 }
 public bool GeleitAbbrechen(){
   if(s.markt==null||s.markt.routen.Count!=1)return false;var r=s.markt.routen[0];
   if(r.GeleitStatus!=1)return false;r.GeleitStatus=2;geaendert=true;Anstoss("geleit",p.ort,text:"Geleit abgebrochen");return true;
 }
 public bool GeleitHeilen(){
   if(s.markt==null||s.markt.routen.Count!=1||p.hp<=0||p.traenke<=0)return false;
   var r=s.markt.routen[0];if(r.GeleitStatus!=1||r.UeberfallPhase!=2||r.HaendlerSchaden<=0||(p.ort-Handelsposition(r)).sqrMagnitude>16)return false;
   p.traenke--;r.HaendlerSchaden=Mathf.Max(0,r.HaendlerSchaden-35);Markt.verletzung=r.HaendlerSchaden;geaendert=true;
   Anstoss("geleit",Handelsposition(r),text:"Händler versorgt · ein Trank verbraucht");return true;
 }
 public bool HaendlerVersorgen(){
   if(s.markt==null||s.markt.routen.Count!=0||s.markt.verletzung<=0||p.hp<=0||p.traenke<=0||k.gefahr>0||(p.ort-HaendlerStandort()).sqrMagnitude>16)return false;
   p.traenke--;s.markt.verletzung=Mathf.Max(0,s.markt.verletzung-35);geaendert=true;return true;
 }
 bool IstGeleitAngreifer(Wache m)=>m!=null&&s.markt!=null&&s.markt.routen.Count==1&&s.markt.routen[0].UeberfallPhase==2&&s.markt.routen[0].Angreifer==m.id;
 void GeleitTreffer(Zeichen schlag){
   if(s.markt==null||s.markt.routen.Count==0)return;
   var r=s.markt.routen[0];
   if(r.UeberfallPhase!=2||schlag.wer!=r.Angreifer||!schlag.Trifft(Handelsposition(r),.45f))return;
   // Steht die Begleitung am Angreifer, fängt sie den Hieb ab.
   var wer=k.Wacht(r.Angreifer);if(wer!=null&&GeleitDeckung(wer).HasValue)return;
   r.HaendlerSchaden=Mathf.Min(100,r.HaendlerSchaden+Mathf.Max(1,schlag.schaden));Markt.verletzung=r.HaendlerSchaden;geaendert=true;
   GeleitMeldeNah(r,"Händler getroffen · Zustand "+Mathf.CeilToInt(100-r.HaendlerSchaden)+" / 100");
 }
 void GeleitTod(){
   if(!g.Bruch||s.markt==null||s.markt.routen.Count==0)return;
   var r=s.markt.routen[0];if(r.GeleitStatus==1){r.GeleitStatus=2;geaendert=true;}
   if(r.UeberfallPhase==2)GeleitTick(r,.001f);
 }
 bool GeleitSpawn(Handelsroute r){
   Vector2 ort=Handelsposition(r);int zone=g.Bezirk(ort);
   for(int i=0;i<16;i++){
     float winkel=i*Mathf.PI/4;float radius=i<8?3.5f:5f;
     Vector2 q=ort+Richtung(winkel)*radius;
     if(!g.Frei(q,.6f,Offen)||!g.Direkt(q,ort,.2f,Offen))continue;
     var m=Stelle(3,q,zone,false,true);
     if(!g.Frei(m.ort,m.r,Offen)){k.gegner.Remove(m);continue;}
     m.alarm=6;m.warten=0;m.kennt=true;m.reizort=ort;r.Angreifer=m.id;geaendert=true;return true;
   }
   return false;
 }
 void GeleitEntfernen(Handelsroute r,Wache m){
   if(m!=null){Anstoss("geleitEnde",m.ort,id:m.id);k.zeichen.RemoveAll(z=>z.wer==m.id);k.reste.RemoveAll(z=>z.wer==m.id);k.gegner.Remove(m);}
   r.Angreifer=0;
 }
 bool GeleitGegner(Wache m,float dt){
   if(s.markt==null||s.markt.routen.Count!=1)return false;
   var r=s.markt.routen[0];if(r.UeberfallPhase!=2||m.id!=r.Angreifer)return false;
   // Wer den Wagen begleitet und nah am Angreifer steht, zieht dessen Schläge auf sich.
   Vector2 haendler=GeleitDeckung(m)??Handelsposition(r);bool sichtbar=Sicht(m.ort,haendler)&&g.Direkt(m.ort,haendler,.2f,Offen);
   if(sichtbar){m.kennt=true;m.reizort=haendler;}
   Vector2 ziel=m.kennt?m.reizort:m.heim,delta=ziel-m.ort;float d=delta.magnitude;
   m.starr=Mathf.Max(0,m.starr-dt);m.treffer=Mathf.Max(0,m.treffer-dt);
   m.gesang=Mathf.Max(0,m.gesang-dt);m.schlag=Mathf.Max(0,m.schlag-dt);m.warten=Mathf.Max(0,m.warten-dt);
   m.bewegt=false;m.alarm=6;
   if((p.ort-m.ort).sqrMagnitude<100)k.gefahr=Mathf.Max(k.gefahr,1);
   if(m.hp<=0)return true;
   if(m.starr<=0&&m.gesang<=0){
     m.winkel=Winkel(delta);
     if(d>1.3f){var alt=m.ort;m.ort=g.Gehe(m.ort,delta.normalized*dt*m.tempo,m.r,Offen);m.bewegt=(m.ort-alt).sqrMagnitude>.000001f;}
     else if(m.warten<=0&&sichtbar){
       k.zeichen.Add(new Zeichen{wer=m.id,form="disc",art="hit",ort=ziel,r=1.25f,dauer=.7f,schaden=m.kraft,c=m.farbe});
       m.gesang=.7f;m.ansage=.7f;m.warten=2.2f;
     }
   }
   m.schritt=Mathf.Lerp(m.schritt,m.bewegt?1:0,Mathf.Min(1,dt*12));m.spur+=dt*m.schritt;
   return true;
 }
 void GeleitTick(Handelsroute r,float dt){
   GeleitPlanen(r);
   float stelle=r.GeleitPlan==1?.34f:r.GeleitPlan==2?.52f:.72f;
   if(r.GeleitPlan>0&&r.UeberfallPhase==0&&r.Fortschritt>=stelle-.14f){
     r.UeberfallPhase=1;geaendert=true;GeleitMeldeNah(r,"Gefahr auf der Handelsroute · Begleite den Händler");
   }
   if(r.UeberfallPhase==1&&r.Fortschritt>=stelle){
     if(!GeleitSpawn(r)){
       r.Angehalten=true;r.UeberfallZeit+=dt;geaendert=true;
       if(r.UeberfallZeit>=8){r.UeberfallPhase=3;r.Angehalten=false;GeleitMeldeNah(r,"Die Gefahr zieht vorüber");}
       return;
     }
     r.UeberfallPhase=2;r.UeberfallZeit=0;r.Angehalten=true;FolgenAngriff(r,true);
     geaendert=true;GeleitMeldeNah(r,"Monster greifen den Händler an!");
   }
   if(r.UeberfallPhase!=2)return;
   geleitFolgenSichtTimer-=dt;if(geleitFolgenSichtTimer<=0){geleitFolgenSichtTimer=.5f;FolgenAngriffBeobachten(r,"spieler",p.ort);}
   r.Angehalten=true;var feind=k.Wacht(r.Angreifer);
   // Missing objects after loading are recreated safely, never counted as a defeat.
   if(feind==null){if(!GeleitSpawn(r))return;feind=k.Wacht(r.Angreifer);}
   r.UeberfallZeit+=dt;
   bool besiegt=feind.hp<=0;
   if(!besiegt&&r.UeberfallZeit<25&&p.hp>0&&r.HaendlerSchaden<100)return;
   int zwischen=(r.Start==0||r.Ziel==0)?15:9;
   var e=Geleit.Auswerten(r.Start==3||r.Start==4?2:r.Start,zwischen,r.Art,Mathf.Max(1,r.Menge),Mathf.Max(.001f,r.Fortschritt),Geleit.Gefahr.Monster,besiegt,besiegt?1:0,true);
   // Cargo is lost only when the attacker actually reaches and harms the trader.
   int verlust=besiegt?0:Mathf.Min(r.Menge,Mathf.CeilToInt(e.verlust*Mathf.Clamp01(r.HaendlerSchaden/100f)));
   r.Menge=Geleit.Verbuchen(r.Menge,verlust,false);
   if(!besiegt&&verlust>0&&r.GeleitStatus==1)r.GeleitStatus=2;
   if(besiegt)BedarfHilfe(r);else if(verlust>0)GeleitVerloren(r);
   FolgenAngriff(r,false);GeleitEntfernen(r,feind);r.UeberfallPhase=3;r.Angehalten=false;geaendert=true;
   GeleitMeldeNah(r,besiegt?"Angriff abgewehrt · Der Wagen fährt weiter":verlust>0?"Überfall verloren · "+verlust+" Fracht verloren":"Der Angreifer zieht ohne Fracht ab");
 }
}
}
