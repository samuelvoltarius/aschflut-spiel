using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Gruppe auf dem Schirm: Lebensbalken und Zustände der Gefährten, Rollenkünste (5 bis 8), Fenster "Reisegruppe".
public partial class Ablauf {
 void Rollentasten(){
  var f=fahrt;if(f.Wasser.Schwimmt)return;
  for(int i=0;i<4;i++)if(Gedrueckt((KeyCode)((int)KeyCode.Alpha5+i)))f.RolleWirken(i,markiert);
  if(f.GruppeDa&&Gedrueckt(KeyCode.Alpha9))f.NaechsterSchuetzling();
  if(f.GruppeDa&&Gedrueckt(KeyCode.Alpha0)){f.s.gruppeRuht=!f.s.gruppeRuht;Melde(f.s.gruppeRuht?"Die Gefährten halten sich zurück und folgen dir.":"Die Gefährten kämpfen mit.");}
 }
 // Liegend: Hilfe annehmen oder aufgeben, bevor sonst eine Eingabe gilt.
 bool Liegetasten(){
  if(!fahrt.Liegend)return false;
  if(fahrt.p.angebot>0&&Gedrueckt(KeyCode.Return)){u.benutzt=true;fahrt.RettungAnnehmen();}
  else if(BelDruck(Bel.Rueckkehr))fahrt.Aufgeben();
  return true;
 }
 void Gruppenanzeige(){
  var f=fahrt;if(f.probe)return;
  if(f.RollenkuensteFrei)hudRechtsUnten=Min(hudRechtsUnten,u.h-160*LeistenLupe);
  if(!f.GruppeDa){return;}
  int n=0;for(int i=0;i<Fahrt.Gruppenplaetze;i++)if(Sichtbar(i))n++;
  bool Sichtbar(int i)=>i==0?f.MeineRolle==Rolle.Heiler||f.Schuetzling==0:f.Mitglied(i)!=null;
  float hoehe=n*42+34;Platz(false,250,hoehe,out float x,out float y);HudKarte(x,y,250,hoehe);y+=6;
  for(int i=0;i<Fahrt.Gruppenplaetze;i++){
   if(!Sichtbar(i))continue;var c=f.Mitglied(i);
   bool ziel=f.Schuetzling==i;int farbe=Rollenlehre.Farbe[(int)f.RolleVon(i)];float leben=f.Lebenvon(i),schild=i==0?f.p.schild/f.fx.hp:c.schild/c.max;
   if(ziel){u.Grund(x+7,y+1,238,39,Gold,.12f);u.Rahmen(x+7,y+1,238,39,Gold,.9f,1.5f);}
   u.Grund(x+11,y+5,3,31,farbe);
   u.Wort((i==0?"Du":c.name)+"  ·  "+Rollenlehre.Kurz[(int)f.RolleVon(i)],x+21,y+13,14,f.Lebt(i)?Elfen:Grau,1,0,0,1,138);
   string lage=!f.Lebt(i)?"gefallen":i>0&&c.kunst==3?"hilft auf":i>0&&c.kunst==0?"heilt":f.Beschirmt(i)?"beschirmt":f.Gestaerkt(i)?"gestärkt":"";
   if(lage!="")u.Wort(lage,x+239,y+13,13,!f.Lebt(i)?Rot:Gold,1,2);
   u.Balken(x+21,y+25,218,8,leben,leben<.35f?Stil.Schlecht:Stil.Gut);
   if(schild>0)u.Grund(x+21,y+35,218*Clamp01(schild),2,Wasser);
   var leid=f.Zustaende(i);if(leid!=null)for(int j=0;j<leid.Count;j++)u.Raute(x+165+j*15,y+13,5,Fahrt.LeidFarbe[leid[j].art],1,true);
   if(u.Taste(x+7,y+1,238,39))f.Anvisieren(i);
   y+=42;
  }
  u.Wort(padAnzeige?RollenTaste(4)+" Ziel   ·   "+PN(PB.Gruppe)+" Gruppe":"9 Ziel   ·   0 "+(f.s.gruppeRuht?"Kämpfen":"Zurückrufen")+"   ·   "+TN(Bel.Gruppe)+" Gruppe",x+14,y+12,13,Grau,1,0,0,1,226);
  u.Lupe(1);
  foreach(var c in f.s.gruppe){
   var w=f.g.Szene(c.ort,c.hp>0?2.12f:.8f);var z=Kartenort(w);if(z.x<260||z.x>u.w-10||z.y<14||z.y>u.h-130||Vector2.Distance(c.ort,f.p.ort)>26||!WeltBeschriftungSichtbar(w)||!Figurenschild(z.x,z.y-10,c.hp>0?c.name:c.name+" · gefallen",14))continue;
   Beschriftung(c.hp>0?c.name:c.name+" · gefallen",z.x,z.y-10,14,c.hp>0?Rollenlehre.Farbe[c.rolle]:Rot,1,1);
   if(c.hp>0&&c.hp<c.max*.995f){u.Grund(z.x-28,z.y,56,5,0x130c11,.9f);u.Grund(z.x-27,z.y+1,54*Clamp01(c.hp/c.max),3,0x5fbf7c);}
  }
  if(f.p.hp<=0)Liegeanzeige();
 }
 // Über jedem kämpfenden Gegner: wen er angreift. Nur in der Gruppe, allein ist es immer die Spielfigur.
 void Gegnerziel(Wache m,Vector2 z){
  var f=fahrt;if((m.bloesszeit>0||m.schwachzeit>0)&&NebenTafeln(z.x,z.y+(f.GruppeDa?33:18),"wunder Punkt",12))Beschriftung("wunder Punkt",z.x,z.y+(f.GruppeDa?33:18),12,Rollenlehre.Farbe[(int)Rolle.Stuetze],1,1);
  if(!f.GruppeDa||m.alarm<=0)return;
  string t=m.fessel>0?"gefesselt":"→ "+(m.opfer==0?"dich":f.Namevon(m.opfer));
  int zs=m.fessel>0?0:Zielstufe(m.id,out _);if(zs>0)t=Zielwort(zs);
  if(NebenTafeln(z.x,z.y+18,t,12))Beschriftung(t,z.x,z.y+18,12,zs>0?Zielfarbe(zs):m.fessel>0?0xd0a2ff:m.opfer==0&&f.MeineRolle!=Rolle.Tank?0xff9a80:Grau,1,1);
 }
 string RollenTaste(int i)=>PN(PB.Umschalt)+"+"+PadKurz(rollenTasten[i]);
 // Steuerkreuz mit hervorgehobener Richtung
 void Kreuztaste(int taste,float x,float y){
  u.Grund(x-10,y-9,20,19,0x0d0a0c);u.Grund(x-7,y-2,14,5,Linie);u.Grund(x-2.5f,y-6.5f,5,14,Linie);
  float dx=taste==Steuergeraet.Links?-1:taste==Steuergeraet.Rechts?1:0,dy=taste==Steuergeraet.Hoch?-1:taste==Steuergeraet.Runter?1:0;
  u.Grund(x+dx*4.5f-2.5f,y+.5f+dy*4.5f-2.5f,5,5,Elfen);
 }
 void Rollenleiste(){
  var f=fahrt;if(f.probe||!f.RollenkuensteFrei)return;var p=f.p;u.Lupe(LeistenLupe);
  float x0=u.w*.5f+412,y=u.h-86;if(x0+250>u.w){x0=u.w-262;y=u.h-196;}
  HudKarte(x0-10,y-58,262,94);
  int farbe=Rollenlehre.Farbe[(int)f.MeineRolle];
  u.Wort(Rollenlehre.Name[(int)f.MeineRolle]+(padAnzeige?"   ·   "+PadKurz(padBelegung[(int)PB.Umschalt])+" + Kreuz":""),x0+121,y-44,13,farbe,1,1,0,1,236);
  for(int i=0;i<4;i++){
   var kunst=f.Kunstvon(i);float x=x0+i*62,cd=f.RollenPause(i);bool leer=p.fokus<kunst.Fokus;
   u.Grund(x,y-28,56,56,0x0b0809,.96f);u.Verlauf(x+1,y-27,54,54,farbe,.06f,.34f,true);
   Rollenzeichen(f.MeineRolle,i,x+28,y-4,leer?Grau:farbe);
   if(cd>.05f){u.Grund(x+1,y-27,54,54*Clamp01(cd/kunst.Pause),0x090711,.86f);if(cd>.4f)Beschriftung(cd<1?cd.ToString("0.0"):""+CeilToInt(cd),x+28,y-4,21,Elfen,5);}
   bool over=u.Bereich(x,y-28,56,56);u.Rahmen(x,y-28,56,56,over?Elfen:cd>0?Linie:Gold,over?.96f:.7f,over?2:1);
   if(padAnzeige)Kreuztaste(rollenTasten[i],x+28,y+26);
   else{u.Grund(x+19,y+18,18,17,0x0d0a0c);u.Rahmen(x+19,y+18,18,17,Linie,.8f);u.Wort(""+(5+i),x+28,y+26,13,Elfen,5,1);}
   if(over){
    float l=Min(x-90,u.w-352);u.Tafel(l,y-190,342,142);u.Wort(kunst.Name,l+17,y-166,21,farbe,3);u.Absatz(kunst.Text,l+17,y-138,310,14,Text,0,1.31f);
    u.Wort((kunst.Fokus>0?kunst.Fokus+" Fokus   ·   ":"")+kunst.Pause.ToString("0.#")+" s Abklingzeit",l+17,y-66,13,Gold,1);
    if(u.Taste(x,y-28,56,56))f.RolleWirken(i,markiert);
   }
  }
  if(p.rettet>0){float c=u.w*.5f;Saum(c-170,u.h-250,340,40);Beschriftung(f.Namevon(p.rettet)+" aufhelfen",c,u.h-233,16,Gold,1);u.Grund(c-122,u.h-215,244*f.Rettungsstand,3,Wasser);}
 }
 // Einfache gezeichnete Zeichen je Kunst, damit keine zusätzliche Bilddatei nötig ist.
 void Rollenzeichen(Rolle r,int i,float x,float y,int c){
  void S(float a,float b,float d,float e,float w=2.4f)=>u.Strich(x+a,y+b,x+d,y+e,c,1,w);
  if(i==3){S(0,12,0,-8);S(0,-13,-7,-5);S(0,-13,7,-5);S(-9,12,9,12);return;}
  if(r==Rolle.Tank){
   if(i==0){u.Kreis(x,y,12,c,1,40,1,2);S(-16,0,-7,0);S(7,0,16,0);S(0,-16,0,-7);S(0,7,0,16);}
   else if(i==1){for(int j=1;j<=3;j++)u.Kreis(x,y,j*5,c,1.1f-j*.25f,40,1,2);}
   else{S(-11,-11,11,-11);S(-11,-11,-10,3);S(11,-11,10,3);S(-10,3,0,14);S(10,3,0,14);}
  }else if(r==Rolle.Heiler){
   if(i==0){S(0,-12,0,12,5);S(-12,0,12,0,5);}
   else if(i==1){S(-11,-11,11,-11);S(-11,-11,-10,3);S(11,-11,10,3);S(-10,3,0,14);S(10,3,0,14);S(0,-5,0,5);S(-5,0,5,0);}
   else{S(0,-13,-8,3);S(0,-13,8,3);u.Kreis(x,y+5,8,c,1,30,1,2);}
  }else if(r==Rolle.Stuetze){
   if(i==0){u.Kreis(x,y,12,c,1,40,1,2);u.Raute(x,y,5,c,1,true);S(0,-16,0,-9);S(0,9,0,16);}
   else if(i==1){S(-8,-14,-8,14,3);S(-8,-13,11,-13);S(11,-13,6,-6);S(6,-6,11,1);S(11,1,-8,1);}
   else{S(-12,2,0,-10);S(0,-10,12,2);S(-12,10,0,-2);S(0,-2,12,10);}
  }else if(i==0){S(-12,-12,12,12,3.2f);S(12,-12,-12,12,3.2f);}
  else if(i==1){u.Kreis(x-5,y-4,7,c,1,30,1,2.4f);u.Kreis(x+5,y+4,7,c,1,30,1,2.4f);}
  else{S(-13,0,11,0);S(-13,0,-5,-8);S(-13,0,-5,8);}
 }
 void Liegeanzeige(){
  var f=fahrt;float x=u.w*.5f,y=u.h*.32f;
  u.Grund(0,0,u.w,u.h,0x12060a,.36f);Saum(x-330,y-46,660,172,.92f);
  Beschriftung("Du bist gefallen",x,y-16,28,Rot,3,1);
  Beschriftung(f.p.angebot>0?f.Namevon(f.p.angebotvon)+" will dir aufhelfen. Du stehst mit "+RoundToInt(f.p.angebot*100)+" % Leben auf.":"Deine Gefährten kämpfen weiter. Ein Heiler kann dir aufhelfen, sonst ruft dich die Glocke zurück.",x,y+20,16,Elfen,1,1,1,630);
  Beschriftung("Folgst du der Glocke, ist der Kampf verloren. Deine Ausrüstung bleibt, es kostet nichts.",x,y+46,13,Grau,1,1,1,630);
  u.Schutz(x-330,y-46,660,172);
  if(u.Knopf("Aufstehen   ·   Eingabe",x-268,y+68,260,40,true,f.p.angebot>0))f.RettungAnnehmen();
  if(u.Knopf("Der Glocke folgen   ·   "+TN(Bel.Rueckkehr),x+8,y+68,260,40))f.Aufgeben();
 }
 static readonly string[] gruppenReiter={"Tank","Heiler","Schaden","Unterstützung"};
 static int GruppenReiter(Rolle r)=>r==Rolle.Tank?0:r==Rolle.Heiler?1:r==Rolle.Stuetze?3:2;
 int gruppenWahl=-1; // gezeigte Rolle der Einladeliste; -1 = die Rolle, die noch fehlt
 void Gruppenseite(){
  var f=fahrt;var s=f.s;bool frei=f.GruppeAenderbar;float gz=u.textSkala-1;
  float x=Platte("Tank, Heiler, Schaden, Unterstützung","Reisegruppe",1240,800,out var y);x+=33;y+=122;
  const float lb=576,rb=582;float rx=x+lb+16;
  if(f.RolleGewechselt){
   u.Grund(x,y,1174,60,0x3a2417,.9f);u.Rahmen(x,y,1174,60,Gold,.8f);
   u.Wort("Du hast der Gruppe "+Rollenlehre.PlatzName[s.zugesagt]+" zugesagt, spielst jetzt aber "+Rollenlehre.PlatzName[Rollenlehre.Platz(f.MeineRolle)]+".",x+18,y+20-2*gz,16,Elfen,1,0,0,1,650);
   u.Wort("Bestätigen tauscht einen Gefährten gegen die fehlende Rolle.",x+18,y+42+3*gz,13,Text,1,0,0,1,650);
   if(u.Knopf("Neue Rolle bestätigen",x+686,y+11,236,38,true,frei))f.RolleBestaetigen();
   if(u.Knopf("Rolle zurücknehmen",x+930,y+11,230,38,false,frei))f.RolleZuruecknehmen();
   y+=70;
  }
  string luecke=f.GruppenLuecke();float zs=f.RolleGewechselt?57:67,zh=zs-6;
  // Die Zeile wächst mit dem Text
  float Hoehe(string text,float pb,float knopf)=>zh+(u.Zeilen(text,pb-knopf-34,13,0)-1)*(17+15*gz);
  void Person(float px,float py,float pb,string name,Rolle r,string text,bool gefallen,float knopf){
   float h=gefallen?zh:Hoehe(text,pb,knopf);u.Mulde(px,py,pb,h,.6f);u.Grund(px+3,py+6,4,h-12,Rollenlehre.Farbe[(int)r]);float w=pb-knopf-34;string rolle=Rollenlehre.Name[(int)r];
   u.Wort(rolle,px+18+w,py+zh*.33f-2*gz,13,Rollenlehre.Farbe[(int)r],1,2,0,1,w*.45f);
   u.Wort(name,px+18,py+zh*.33f-2*gz,17,Elfen,1,0,0,1,w*.53f);
   if(gefallen)u.Wort("gefallen",px+18,py+zh*.71f+3*gz,13,Rot,0,0,0,1,w);
   else u.Absatz(text,px+18,py+zh*.71f+3*gz,w,13,Text,0,(17+15*gz)/(13*u.textSkala));
  }
  // Links: die eigene Gruppe
  u.Rubrik("Deine Gruppe   ·   "+(s.gruppe.Count+1)+" von "+Fahrt.Gruppenplaetze,x,y+8);float l=y+26;
  Person(x,l,lb,f.FigurenName+"  (du)",f.MeineRolle,"Rolle nach Klasse und Weg",f.p.hp<=0,0);
  float gy=l+zs;for(int i=1;i<Fahrt.Gruppenplaetze;i++){
   if(i>s.gruppe.Count){u.Rahmen(x,gy,lb,zh,Linie,.45f);u.Wort("freier Platz",x+18,gy+zh*.5f,14,Grau,0);gy+=zs;continue;}
   var c=s.gruppe[i-1];string was=Anwaerter.Alle[c.kennung].Text;Person(x,gy,lb,c.name,c.Rolle,was,c.hp<=0,124);float ph=c.hp<=0?zh:Hoehe(was,lb,124);
   if(u.Knopf("Entlassen",x+lb-124,gy+ph*.5f-17,114,34,false,frei)&&f.Entlassen(c.platz))break;
   gy+=ph+6;
  }
  float listenH=Max(5*zs,gy-l);
  // Rechts: wer mitkommen kann, nach Rolle
  if(gruppenWahl<0)gruppenWahl=f.Anzahl(0)==0?0:f.Anzahl(1)==0?1:2;
  u.Rubrik("Mögliche Gefährten",rx,y+8);
  int neu=u.Reiter(gruppenReiter,gruppenWahl,rx,l,rb,36,14);if(neu!=gruppenWahl){gruppenWahl=neu;return;}
  float ly=l+44,lh=listenH-44+8,yp=u.Rolle("gefaehrten"+gruppenWahl,rx,ly,rb-12,lh);int zahl=0,geladen=-1;float zy=yp;
  for(int i=0;i<Anwaerter.Alle.Length;i++){
   var a=Anwaerter.Alle[i];if(!a.Da||GruppenReiter(a.Rolle)!=gruppenWahl||s.gruppe.Exists(c=>c.kennung==i))continue;
   float ph=Hoehe(a.Text,rb-16,118);zahl++;Person(rx,zy,rb-16,a.Name,a.Rolle,a.Text,false,118);
   if(u.Knopf("Einladen",rx+rb-16-118,zy+ph*.5f-17,108,34,false,frei&&s.gruppe.Count<Fahrt.Gruppenplaetze-1))geladen=i;
   zy+=ph+6;
  }
  if(zahl==0)u.Wort("Alle aus dieser Rolle sind schon dabei.",rx+8,ly+20,14,Grau,0,0,0,1,rb-20);
  u.RollEnde(zy);if(geladen>=0&&f.Einladen(geladen))gruppenWahl=-1;
  // Stand und Befehle
  float un=l+listenH+16;bool ohneHeiler=f.Anzahl(1)==0&&s.gruppe.Count>0;
  u.Wort(luecke==""?"Vollständig: 1 Tank, 1 Heiler, 3 Schaden oder Unterstützung.":s.gruppe.Count==0?"Allein unterwegs. Im Alltag brauchst du keine Gruppe.":"Es fehlt: "+luecke+"."+(ohneHeiler?" Ohne Heiler hilft im Kampf niemand Gefallenen auf.":""),x,un+18,15,luecke==""?0x8befb2:ohneHeiler?0xff9a80:Gold,1,0,0,1,frei?840:560);
  if(!frei)u.Wort("Änderungen erst nach dem Kampf.",x+834,un+18,13,Grau,1,2,0,1,260);
  if(u.Knopf("Auffüllen",x+844,un,160,38,luecke!=""&&frei,frei&&luecke!="")){f.RolleBestaetigen();gruppenWahl=-1;}
  if(u.Knopf(s.gruppeRuht?"Kämpfen mit":"Zurückhalten",x+1014,un,160,38,false,f.GruppeDa))s.gruppeRuht=!s.gruppeRuht;
  // Auswertung des letzten Kampfes
  var b=f.LetzterKampf;float by=un+50;const float bh=196;u.Mulde(x,by,1174,bh);
  u.Rubrik(b==null?"Letzter Kampf":"Letzter Kampf   ·   "+Round(b.dauer)+" s   ·   "+b.ende,x+18,by+20);
  if(b==null)u.Wort("Nach dem ersten Kampf steht hier, wer wie viel Schaden, Heilung und Treffer hatte.",x+18,by+54,14,Grau,0,0,0,1,1138);
  else{
   string[] kopf={"Name","Schaden","Heilung","Erlitten","Unterbrochen","Gefallen"};float Sp(int j)=>j==0?x+18:x+286+j*174;
   for(int j=0;j<6;j++)u.Wort(kopf[j],Sp(j),by+46,13,Grau,1,j==0?0:2);int z=0;
   for(int i=0;i<Fahrt.Gruppenplaetze;i++){
    if(i>0&&f.Mitglied(i)==null)continue;float yy=by+72+z++*25;string[] w={i==0?"Du":f.Namevon(i),""+RoundToInt(b.getan[i]),""+RoundToInt(b.geheilt[i]),""+RoundToInt(b.erlitten[i]),""+b.unterbrochen[i],""+b.gefallen[i]};
    if(i%2==0)u.Grund(x+8,yy-12,1158,24,0xffffff,.03f);
    for(int j=0;j<6;j++)u.Wort(w[j],Sp(j),yy,14,j==0?Elfen:Text,j==0?1:0,j==0?0:2);
   }
  }
 }
}
}
