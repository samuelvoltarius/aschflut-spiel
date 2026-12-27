using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Verhalten im Kampf: Rollen, Hilferuf, Reaktion auf Verbündete, Abwehr, Unterbrechung, Flucht und Aufgabe.
// Rolle nach Wache.k%3: 0 Umgeher (greift von der Seite an), 1 Schütze (hält Abstand), 2 Wächter (deckt den Schützen).
// Verband nach k/3: 0 Glut wird bei Verlusten wütend, 1 Nebel weicht, 2 Horn rückt zusammen.
public partial class Fahrt {
 public const float Rufweite=13,FluchtDauer=5.5f,FestDauer=5f;
 const int NahPlaetze=2;
 int nahAngreifer;
 static bool Fern(Wache m)=>m.k<9&&m.k%3==1;
 static bool Verband(Wache a,Wache b)=>a!=b&&b.hp>0&&a.Boss<0&&b.Boss<0&&a.k/3==b.k/3&&!b.ergeben&&!b.verschont;
 bool Geselle(Wache m)=>m.Boss<0&&!IstGeleitAngreifer(m);
 void KampfZaehlen(){
   nahAngreifer=0;foreach(var m in k.gegner)if(m.hp>0&&m.alarm>0&&m.gesang>0&&m.Boss<0&&!Fern(m))nahAngreifer++;
 }
 bool DarfAngreifen(Wache m)=>m.Boss>=0||Fern(m)||nahAngreifer<NahPlaetze;
 // Wer die Figur sicher bemerkt, ruft nach kurzem Moment. Ein Treffer vorher verhindert den Ruf.
 void RufTick(Wache m,float dt){
   if(m.rufzeit<=0)return;
   if(m.starr>0||m.stoss>0){m.rufzeit=0;return;}
   if((m.rufzeit-=dt)>0)return;
   m.rufzeit=0;bool gehoert=false;
   foreach(var q in k.gegner)if(Verband(m,q)&&q.alarm<=0&&Vector2.Distance(m.ort,q.ort)<Rufweite){Verdacht(q,m.reizort,6);gehoert=true;}
   if(gehoert)Anstoss("ruf",m.ort,m.farbe,m.id,r:2.2f);
 }
 void VerbandReagiert(Wache m,bool tot){
   if(!Geselle(m))return;
   foreach(var q in k.gegner){
     if(!Verband(m,q)||Vector2.Distance(m.ort,q.ort)>9||!Sicht(q.ort,m.ort))continue;
     if(q.alarm<=0){Verdacht(q,Zort(m),6);continue;}
     int art=q.k/3;
     if(art==0)q.wut=Max(q.wut,tot?6:2.5f);
     else if(art==1){if(tot&&!q.elite&&q.flucht<=0)q.scheu=Max(q.scheu,2.2f);}
     else q.schutz=Max(q.schutz,tot?6:3);
   }
 }
 // Nach jedem Treffer der Spielfigur auf einen lebenden Gegner.
 void GegnerGetroffen(Wache m,float faktor){
   if(m.ergeben){m.ergeben=false;m.geflohen=true;m.alarm=5.8f;}
   m.verschont=false;
   if(!Geselle(m))return;
   if(m.gesang>0&&m.fest<=0&&faktor>=(m.elite?2.6f:m.k%3==2?2f:1.5f)){
     Unterbrich(m);m.fest=FestDauer;
   }
   if(m.hp<m.max*.6f&&!m.angeschlagen){m.angeschlagen=true;VerbandReagiert(m,false);}
   if(m.ruf||m.geflohen||m.hp>m.max*(m.elite?.18f:.28f)||m.k%3==2&&!m.elite)return;
   m.geflohen=true;m.brechbar=false;m.ritt=m.gesang=0;k.zeichen.RemoveAll(z=>z.wer==m.id);
   bool allein=!k.gegner.Exists(q=>Verband(m,q)&&q.alarm>0&&Vector2.Distance(m.ort,q.ort)<9);
   if(m.k==0&&allein&&!m.elite)Ergeben(m);
   else{m.flucht=FluchtDauer;Anstoss("flieht",m.ort,m.farbe,m.id);}
 }
 // Wer die Ansage löscht, muss auch "brechbar" löschen: Urteil und Hornruf gelten sonst als zu Ende gesprochen und lösen sofort aus.
 // Der angesagte Angriff reißt ab; zählt als Übung für den Lernschritt "Unterbrechen".
 void Unterbrich(Wache m){
   k.zeichen.RemoveAll(z=>z.wer==m.id);
   m.gesang=0;m.brechbar=false;m.starr=Max(m.starr,.55f);m.warten=Max(m.warten,1.1f);
   Anstoss("bricht",m.ort,0x9fe0ff,m.id,"Unterbrochen",hoehe:m.hoch+.6f);if(handelt==0)Lerne(2);
 }
 void Ergeben(Wache m){
   m.ergeben=true;m.alarm=m.gesang=m.ritt=m.flucht=0;m.kennt=false;m.tatzeit=0;m.gnade=0;
   k.zeichen.RemoveAll(z=>z.wer==m.id);Anstoss("ergibt",m.ort,m.farbe,m.id);
   Sage(m.name+" gibt auf. Du kannst "+(OberartVon(m)==Oberart.Tier?"das Tier":"das Wesen")+" ziehen lassen.");
 }
 // Wahr, solange der Gegner flieht, weicht oder aufgegeben hat; dann entfällt der übrige Ablauf dieses Takts.
 bool Rueckzug(Wache m,float d,float dt){
   if(m.ergeben){
     m.bewegt=false;m.alarm=0;m.tat=Tat.Ruhen;m.gnade=d>7?m.gnade+dt:0;
     if(m.gnade<3)return true;
     // Verschonte Tiere greifen nicht mehr an. Der halbe Lohn an Erfahrung wird genau einmal gebucht.
     m.ergeben=false;m.verschont=true;m.tatzeit=0;int schonung=Max(1,KampfEP(m)/2);Punkte(schonung);
     Anstoss("gain",m.ort,id:schonung);geaendert=true;return true;
   }
   if(m.flucht<=0&&m.scheu<=0||m.starr>0)return false;
   bool flieht=m.flucht>0;m.flucht=Max(0,m.flucht-dt);m.scheu=Max(0,m.scheu-dt);
   if(d>(flieht?15:7)){m.bewegt=false;if(flieht&&m.flucht<=0)m.alarm=0;return flieht;}
   float weg=Winkel(m.ort-Zort(m)),best=weg,luft=-1;
   // Den freisten von fünf Wegen wählen, statt gegen die Wand zu laufen.
   for(int i=0;i<5;i++){
     float a=weg+(i%2==1?1:-1)*((i+1)/2)*.6f,l=0;
     while(l<3&&g.Frei(m.ort+Richtung(a)*(l+.5f),m.r,Offen))l+=.5f;
     if(l>luft+.4f){luft=l;best=a;}
   }
   bool geht=luft>=.5f&&Schreite(m,best,m.tempo*(flieht?1.3f:.95f),dt);
   m.enge=geht?0:m.enge+dt;
   if(flieht&&m.enge>.6f&&d<3.5f&&!m.elite){Ergeben(m);return true;}
   if(m.enge>.6f){m.flucht=m.scheu=m.enge=0;return false;}
   if(flieht&&m.flucht<=0&&!Sicht(m.ort,Zort(m))){m.alarm=0;m.kennt=false;}
   return true;
 }
 // Ein erkannter Angriff der Spielfigur: der Wächter stemmt sich dagegen, die übrigen weichen zur Seite oder zurück.
 void AbwehrTick(Wache m,float d,bool sieht,float dt){
   m.fest=Max(0,m.fest-dt);m.wut=Max(0,m.wut-dt);m.schutz=Max(0,m.schutz-dt);
   m.abwehr=Max(0,m.abwehr-dt);m.abwehrpause=Max(0,m.abwehrpause-dt);
   if(!Geselle(m)||!sieht||m.alarm<=0||m.abwehrpause>0||m.gesang>0||m.starr>0||m.ritt>0||p.kunst<0||p.gesendet)return;
   if(p.zielId!=m.id||(m.opfer==0?d:Vector2.Distance(m.ort,p.ort))>(s.stil==2?3.6f:12))return;
   m.abwehrpause=4+3*Eigenlos(m);
   if(Eigenlos(m)>(m.elite?.75f:.5f))return;
   m.abwehr=m.k%3==2||m.elite?.75f:.3f;m.seite=Eigenlos(m)<.5f?-1:1;
   Anstoss("abwehr",m.ort,m.farbe,m.id);
 }
 // Gemessener Abstand vom Standpunkt zur Vorderkante des Körpers im Schlag (Gegnerprobe, "Körper gegen Warnfläche").
 static readonly float[] Vorsprung={.72f,0,1.06f,.62f,0,1.04f,1.07f,0,1.81f};
 const float SatzZeit=.17f;
 // Kurz vor dem Treffer springt der Nahkämpfer so weit vor, dass sein Körper den Rand der Warnfläche erreicht.
 // Die angesagte Fläche und der Schaden bleiben unverändert am angesagten Ort.
 void Satz(Wache m,float d,float dt){
   if(!Geselle(m)||m.k%3==1||m.starr>0)return;
   foreach(var a in k.zeichen){
     if(a.wer!=m.id||a.form!="arc")continue;
     float rest=a.dauer-a.zeit;if(rest>SatzZeit||rest<=0)return;
     float weg=a.r-Vorsprung[m.k]*(m.elite?1.19f:1)-Vector2.Dot(m.ort-a.ort,Richtung(a.winkel));
     weg=Min(weg,d-m.r-.4f);if(weg<=.01f)return;
     m.ort=g.Gehe(m.ort,Richtung(a.winkel)*(weg*Min(1,dt/Max(dt,rest))),m.r,Offen);m.bewegt=true;return;
   }
 }
 // Ausfallschritt des Schwertkämpfers: Die Klinge reicht 1,5 m weit, der Schritt schließt die Lücke zum gewählten Gegner.
 const float Klinge=1.35f;
 void Ausfallschritt(float dt){
   if(p.kunst!=0||s.stil!=2||p.gesendet||p.zielId==0||p.schub>0)return;
   var m=k.Wacht(p.zielId);if(m==null||m.hp<=0)return;
   float d=Vector2.Distance(p.ort,m.ort),weg=d-m.r-Klinge;if(weg<=.01f||weg>.95f)return;
   p.ort=PlatzSchritt(p.ort,(m.ort-p.ort)/d*(weg*Min(1,dt/Max(dt,p.frei-p.aktion))));
 }
 bool Gestemmt(Wache m)=>m.abwehr>0&&(m.k%3==2||m.elite);
 // Von vorn auf einen gestemmten Gegner geht weniger durch; von der Seite und von hinten voller Schaden.
 float AbwehrFaktor(Wache m,Vector2 von)=>MuehlenPanzer(m)*(Gestemmt(m)&&Abs(Abstand(m.winkel,Winkel(von-m.ort)))<1.1f?.5f:1);
 bool Ausweichen(Wache m,float dt){
   if(m.abwehr<=0||m.starr>0)return false;
   if(!Gestemmt(m)){
     float a=Winkel(p.ort-m.ort)+(Fern(m)?PI:m.seite*PI*.5f);
     m.ort=g.Gehe(m.ort,Richtung(a)*(dt*6.5f),m.r,Offen);m.bewegt=true;
   }
   m.winkel+=Abstand(m.winkel,Winkel(p.ort-m.ort))*Min(1,dt*8);return true;
 }
 // Zielpunkt im Nahkampf je Rolle. Wer keinen Angriffsplatz hat, kreist außerhalb der Schlagweite.
 Vector2 Rollenziel(Wache m,float d,out bool halten){
   halten=false;var zo=Zort(m);
   if(m.Boss>=0||Fern(m))return zo;
   float von=Winkel(m.ort-zo);
   if(m.k%3==2){
     Wache schuetze=null;float nah=10;
     foreach(var q in k.gegner)if(Verband(m,q)&&q.alarm>0&&Fern(q)){float l=Vector2.Distance(q.ort,m.ort);if(l<nah){nah=l;schuetze=q;}}
     if(schuetze!=null&&d>2.6f&&Vector2.Distance(schuetze.ort,zo)>3.2f)return Vector2.Lerp(schuetze.ort,zo,.6f);
   }else if(d>2.2f&&d<7&&k.gegner.Exists(q=>q!=m&&q.hp>0&&q.alarm>0&&Vector2.Distance(q.ort,zo)<6))
     return zo+Richtung(von+(m.id%2==1?1:-1)*.9f)*Min(d*.6f,2.4f);
   if(!DarfAngreifen(m)&&m.gesang<=0&&d<m.r+2.6f){halten=true;return zo+Richtung(von+(m.id%2==1?1:-1)*.7f)*(m.r+2.3f);}
   return zo;
 }
 // Urteil und Hornruf brauchen keine Sicht, Verstecken hält sie nicht auf.
 // Ein Schütze bricht ab, wenn die Figur vor dem Schuss hinter eine Deckung tritt.
 void SchussPruefen(Wache m){
   if(m.gesang<=.15f||m.brechbar||!Fern(m)||Sicht(m.ort,Zort(m)))return;
   k.zeichen.RemoveAll(z=>z.wer==m.id);m.gesang=0;m.warten=Max(m.warten,.7f);Anstoss("bricht",m.ort,0xb8b8b8,m.id,"");
 }
 // Schwerer Treffer während eines Zaubers (Plätze 3 bis 6): der Zauber reißt ab, die Hälfte des Fokus kommt zurück.
 void SpielerUnterbrechen(float schaden,string grund){
   if(p.kunst<2||p.kunst>5||p.gesendet||schaden<fx.hp*(grund=="rush"?.07f:.13f))return;
   int i=p.kunst;Fokus(fx.kosten[i]*.5f);p.cd[i]=Min(p.cd[i],1.2f);p.kunst=p.danach=-1;p.blick=p.bereit=0;
   Anstoss("bricht",p.ort,0xff9a7a,0,"Unterbrochen",hoehe:2.7f);
 }
 // Abstand bis zur ersten Wand in Schlagrichtung, sonst die volle Reichweite.
 float Wandweite(Vector2 von,float winkel,float weit){
   for(float l=.35f;l<weit;l+=.08f){
     var q=von+Richtung(winkel)*l;
     if(Wand(q)||g.Bruch&&Hausanteil(von,q)<=1)return l;
   }
   return weit;
 }
 // Klinge trifft vor dem Gegner die Wand: Funken, kurzer Rückprall, die Figur ist länger gebunden.
 void Klingenprall(float weit,float halb,float ziel){
   float nah=weit,wo=p.winkel;
   for(int i=-2;i<=2;i++){float a=p.winkel+i*halb*.3f,l=Wandweite(p.ort,a,weit);if(l<nah){nah=l;wo=a;}}
   if(nah>=weit-.25f||nah>=ziel)return;
   p.bereit+=.16f;p.ausklang+=.14f;p.cd[0]=Max(p.cd[0],p.bereit-p.aktion);
   Anstoss("abprall",p.ort+Richtung(wo)*nah,0xffd9a0,hoehe:1.1f);Geraeusch(p.ort,9);
 }
}
}
