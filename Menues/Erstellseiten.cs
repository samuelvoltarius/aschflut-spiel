using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
using F=Aschflut.Figurform.F;
namespace Aschflut {
// Inhalte der zehn Schritte. Jede Seite bekommt Ort, Breite und untere Grenze der Tafel.
public partial class Ablauf {
 // Große Auswahlkarte mit Titel und Unterzeile
 bool ErKarte(string id,string titel,string zeile,float x,float y,float b,float h,bool an){
  bool f=EMelde(id,x,y,b,h),o=u.Bereich(x,y,b,h);
  u.Grund(x,y,b,h,an?0x51331f:0x100f14,.86f);if(an||o)u.Verlauf(x,y,b,h,0xe3934d,.22f,.02f);
  u.Rahmen(x,y,b,h,an||o?Gold:Linie,an?1:.6f,an?1.6f:1);u.Raute(x+20,y+h*.5f,6,an?Gold:Linie,1,an);
  float t=u.textSkala;
  if(zeile==null)u.Wort(titel,x+38,y+h*.5f,19,an?Elfen:Text,4,0,0,1,b-50);
  else{u.Wort(titel,x+38,y+h*.5f-11*t,20,an?Elfen:Text,4,0,0,1,b-50);u.Wort(zeile,x+38,y+h*.5f+12*t,14,an?Text:Grau,0,0,0,1,b-50);}
  if(u.Taste(x,y,b,h)){eFokus=id;return true;}return f&&eEnter;
 }
 // Absatz, der in den Rest der Tafel passt: erst kleinere Schrift, dann ganze Sätze weg, nie über den Rand.
float erUeberlauf;string erGekuerzt;
 float ErAbsatz(string s,float x,float y,float b,float ende,int farbe=Text,int gross=16){
  int g=gross;float Hoch()=>(u.Zeilen(s,b,g)*g*1.42f+4)*u.textSkala;while(g>11&&Hoch()>ende-y)g--;
  while(Hoch()>ende-y){int p=s.TrimEnd('.').LastIndexOf(". ");erGekuerzt=s;if(p<0)return y;s=s.Substring(0,p+1);}
  float unten=u.Absatz(s,x,y+4*u.textSkala,b,g,farbe,0,1.42f);erUeberlauf=Max(erUeberlauf,y+Hoch()-ende);return unten;
 }
 // Mit --viele zeigt die Probe die Seiten mit sechs Völkern und mehr Karten.
 static readonly int erViele=Array.IndexOf(Environment.GetCommandLineArgs(),"--viele");
 static int ErZahlVolk=>erViele>0?6:Erstellwahl.Voelker.Length;static int ErZahlKlasse=>erViele>0?9:Erstellwahl.Klassen.Length;
 Klassenwahl ErKlasseJetzt=>Erstellwahl.Klasse(er.klasse);
 void ErVolk(float x,float y,float b,float ende){
  float t=u.textSkala,h=Min(66,50+14*(t-1)+6);
  int n=ErZahlVolk,sp=n>4?2:1;float kb=(b-(sp-1)*8)/sp;
  for(int i=0;i<n;i++)if(ErKarte("volk"+i,Erstellwahl.Volk(i).name,null,x+i%sp*(kb+8),y+i/sp*(h+8),kb,h,er.g.volk==i)&&er.g.volk!=i&&i<Erstellwahl.Voelker.Length){er.g.volk=i;er.g.merkmal=0;ErGeaendert();ErBuehneWechsel();}
  y+=(n+sp-1)/sp*(h+8);
  y+=10;u.Rubrik("Grundform",x,y);y+=10+8*t;float g=(b-8)*.5f;
  for(int i=0;i<2;i++)if(EKnopf("form"+i,i==0?"Frau":"Mann",x+i*(g+8),y,g,44,er.mann==(i==1),true,16)&&er.mann!=(i==1)){
   if(i==1&&!FalkBild.Verfuegbar(out string f)){ErSage(f);continue;}
   er.mann=i==1;er.g.stimme=0;er.g.bart=0;if(i==1)er.g.frisur=0;ErGeaendert();ErLaden("Deine Figur wird angekleidet",()=>{ErFigur();ErAnsicht(true);});return;}
  y+=44+20;y=ErAbsatz(Erstellwahl.Volk(er.g.volk).text,x,y,b,ende-30*t);
  if(y+22*t<ende)ErAbsatz("Alle Völker sind im Spiel gleich stark.",x,y+6*t,b,ende,Gold,14);
 }
 void ErHerkunft(float x,float y,float b,float ende){
  float t=u.textSkala,h=30+26*t;
  for(int i=0;i<Herkunft.Anzahl;i++){if(ErKarte("herkunft"+i,Herkunft.Namen[i],Herkunft.Beiwert(i),x,y,b,h+10*t,er.herkunft==i)){er.herkunft=i;ErSichern();}y+=h+10*t+8;}
  y+=8;string s=Herkunft.Geschichte(er.g.volk,er.herkunft,er.klasse).Replace(Herkunft.Beiwert(er.herkunft)+".","").Trim();ErAbsatz(s,x,y,b,ende,Text,17);
 }
 void ErKlasse(float x,float y,float b,float ende){
  float t=u.textSkala,h=24+32*t;
  int n=ErZahlKlasse,sp=n>4?2:1;float kb=(b-(sp-1)*7)/sp;if(sp>1)h=26+18*t;
  for(int i=0;i<n;i++){
   var w=Erstellwahl.Klassen[Min(i,Erstellwahl.Klassen.Length-1)];string waffe=Fahrt.Stile[w.stil]+"  ·  "+w.rolle;
   if(ErKarte("klasse"+(i<Erstellwahl.Klassen.Length?w.stil:i),w.name,sp>1?null:waffe,x+i%sp*(kb+7),y+i/sp*(h+7),kb,h,er.klasse==w.stil&&i<Erstellwahl.Klassen.Length)&&er.klasse!=w.stil){er.klasse=w.stil;erGangNr=0;erPoseZeit=0;erRuestung=w.Fest;ErRuestung();ErSichern();}
  }
  y+=(n+sp-1)/sp*(h+7)+8;var k=ErKlasseJetzt;if(sp>1)y=ErAbsatz(Fahrt.Stile[k.stil]+" · "+k.rolle,x,y-6,b,ende,Grau,14)+4;
  if(k.Fest){
   float r=t>1.35f?0:1;
   u.Wort("Klassenkraft: "+Klassenlehre.Kraftname[er.klasse],x,y+6*t,16,Gold,1,0,0,1,b);y+=8+16*t;
   if(r>0)y=ErAbsatz(Klassenlehre.Text[er.klasse,4],x,y,b,ende)+4;
   if(y+24*t<ende)y=ErAbsatz("Spielweisen später: "+Erstellwahl.Wege(er.klasse)+".",x,y,b,ende,Elfen,15);
  }else ErAbsatz("Du beginnst ohne festes Klassenprofil und trägst, was du findest.",x,y,b,ende);
 }
 bool ErTabs(string id,string[] namen,ref int tab,float x,ref float y,float b){
  float t=u.textSkala,h=32+7*(t-1);int n=namen.Length,spalten=t>1.3f?Min(n,n>6?4:3):n>6?4:n;float g=(b-(spalten-1)*5)/spalten;bool neu=false;
  for(int i=0;i<n;i++)if(EKnopf(id+i,namen[i],x+i%spalten*(g+5),y+i/spalten*(h+5),g,h,tab==i,true,13)){tab=i;neu=true;}
  y+=((n-1)/spalten+1)*(h+5)+12;return neu;
 }
 void ErVorlagen(string id,(string name,float[] w)[] liste,int von,int bis,float x,ref float y,float b){
  float t=u.textSkala,h=38+7*(t-1),g=(b-8)*.5f;
  for(int i=0;i<liste.Length;i++){
   bool an=true;for(int k=von;k<bis&&an;k++)an=Abs(er.g.Wert(k)-liste[i].w[k])<.004f;
   if(EKnopf(id+i,liste[i].name,x+i%2*(g+8),y+i/2*(h+7),g,h,an)){for(int k=von;k<bis;k++)if(!erFest[k])er.g.Setze(k,liste[i].w[k]);ErGeaendert();}
  }
  y+=((liste.Length+1)/2)*(h+7)+8;
 }
 static string ErZahl(float w){int p=RoundToInt(w*100);return p==0?"Mitte":(p>0?"+":"")+p;}
 void ErFormregler(int i,float x,ref float y,float b,string name=null){
  float w=er.g.Wert(i);
  if(ERegler("f"+i,name??Figurform.Namen[i],x,y,b,ref w,-1,1,ErZahl(w),ref erFest[i])){er.g.Setze(i,w);erRegler=true;erVergleich=false;ErZeigen();}y+=EReglerHoehe;
 }
 void ErKoerper(float x,float y,float b,float ende){
  if(ErTabs("ktab",new[]{"Vorlagen","Hals","Rumpf","Glieder","Haltung"},ref erTab,x,ref y,b)&&erTab==4){erGangNr=0;erPoseZeit=0;}
  if(erTab==4){ErHaltung(x,y,b,ende);return;}
  if(erTab==0){
   ErVorlagen("kv",Figurform.KoerperVorlagen,0,Figurform.Koerper,x,ref y,b);
   float w=er.g.groesse;if(ERegler("groesse","Körpergröße",x,y,b,ref w,-1,1,Eigenfigur.MaxGroesse*w>=0?"+"+(Eigenfigur.MaxGroesse*w*100).ToString("0.0")+" %":(Eigenfigur.MaxGroesse*w*100).ToString("0.0")+" %",ref erFest[ErX+5])){er.g.groesse=w;erRegler=true;ErZeigen();}y+=EReglerHoehe;
   ErFormregler((int)F.Statur,x,ref y,b);ErFormregler((int)F.Muskeln,x,ref y,b);
  }else{int von=erTab==1?2:erTab==2?5:10,bis=erTab==1?5:erTab==2?10:16;eReglerMax=(ende+14-y)/(bis-von);for(int i=von;i<bis;i++)ErFormregler(i,x,ref y,b);}
  string h=Figurform.Hinweis(er.g.form,er.g.volk);
  if(h!=null){u.Raute(x+7,y+12*u.textSkala,6,Gold);ErAbsatz(h,x+24,y+4,b-24,ende,Gold,14);}
 }
 void ErGesicht(float x,float y,float b,float ende){
  ErTabs("gtab",new[]{"Basis","Haut","Kopf","Augen","Nase","Mund","Zeichen"},ref erGesichtTab,x,ref y,b);float t=u.textSkala;var g=er.g;
  if(erGesichtTab==0){
   u.Rubrik("Grundgesicht",x,y);y+=8+8*t;float gb=(b-16)/3,h=40+7*(t-1);
   for(int i=0;i<3;i++)if(EKnopf("kopf"+i,"Gesicht "+(i+1),x+i*(gb+8),y,gb,h,er.kopf==i)&&er.kopf!=i){
    er.kopf=i;ErSichern();if(er.mann){fahrt.s.figurenId=Reisegesicht.Id(er.Profil);falkBild.Profil(er.Profil);ErZeigen();}else{ErLaden("Deine Figur wird angekleidet",()=>{ErFigur();ErAnsicht(true);});return;}}
   y+=h+20;u.Rubrik("Vorlagen",x,y);y+=8+8*t;ErVorlagen("gv",Figurform.GesichtVorlagen,Figurform.Koerper,Figurform.Anzahl,x,ref y,b);return;
  }
  if(erGesichtTab==1){
   int w=EWahl("haut","Hautton",Eigenfigur.HautNamen,g.haut,x,y,b,ref erFest[ErX+0],true,i=>Eigenfigur.Probe(0,i));if(w!=g.haut){g.haut=w;ErGeaendert();}y+=EWahlHoehe;
   w=EWahl("narbe","Narbe",Eigenfigur.NarbenNamen,g.narbe,x,y,b,ref erFest[ErX+7]);if(w!=g.narbe){g.narbe=w;ErGeaendert();}y+=EWahlHoehe;
   float s=g.sprossen;if(ERegler("sprossen","Sommersprossen",x,y,b,ref s,0,1,RoundToInt(s*100)+" %",ref erFest[ErX+4])){g.sprossen=s;erRegler=true;ErZeigen();}return;
  }
  if(erGesichtTab==6){ErZeichen(x,y,b,ende);return;}
  if(erGesichtTab==3){int w=EWahl("auge","Augenfarbe",Eigenfigur.AugenNamen,g.auge,x,y,b,ref erFest[ErX+2],true,i=>Eigenfigur.Probe(2,i));if(w!=g.auge){g.auge=w;ErGeaendert();}y+=EWahlHoehe;}
  int von=erGesichtTab==2?16:erGesichtTab==3?24:erGesichtTab==4?30:35,bis=erGesichtTab==2?24:erGesichtTab==3?30:erGesichtTab==4?35:39;
  eReglerMax=(ende+14-y)/(bis-von+(erGesichtTab==2&&g.volk==2?1:0));
  for(int i=von;i<bis;i++)ErFormregler(i,x,ref y,b);
  if(erGesichtTab==2&&g.volk==2)ErFormregler((int)F.Ohrspitzen,x,ref y,b);
 }
 void ErHaare(float x,float y,float b,float ende){
  var g=er.g;int w;
  if(!er.mann){w=EWahl("frisur","Frisur",Eigenfigur.FrisurNamen,g.frisur,x,y,b,ref erFest[ErX+3]);if(w!=g.frisur){g.frisur=w;ErGeaendert();}y+=EWahlHoehe;}
  w=EWahl("haar","Haarfarbe",Eigenfigur.HaarNamen,g.haar,x,y,b,ref erFest[ErX+1],true,i=>Eigenfigur.Probe(1,i));if(w!=g.haar){g.haar=w;ErGeaendert();}y+=EWahlHoehe;
  if(er.mann){w=EWahl("bart","Bart",Eigenfigur.BartNamen,g.bart,x,y,b,ref erFest[ErX+6]);if(w!=g.bart){g.bart=w;ErGeaendert();}y+=EWahlHoehe;}
 }
 void ErKleidung(float x,float y,float b,float ende){
  if(ErTabs("ltab",new[]{"Kleidung","Schmuck","Ausrüstung"},ref erKleidTab,x,ref y,b)){erAnsicht=-1;erZoom=1;}
  if(erKleidTab==1){ErSchmuck(x,y,b,ende);return;}if(erKleidTab==2){ErAusruestung(x,y,b,ende);return;}
  var g=er.g;int w=EWahl("tracht",er.mann?"Farbe des Wamses":"Farbe des Kleides",Eigenfigur.TrachtNamen,g.tracht,x,y,b,ref erFest[ErX+8],true,i=>Eigenfigur.Probe(3,i));if(w!=g.tracht){g.tracht=w;ErGeaendert();}y+=EWahlHoehe+6;
  y=ErAbsatz("Mit dieser Kleidung beginnst du. Gefundene und geschmiedete Rüstung legst du später darüber an.",x,y,b,ende);
  if(ErKlasseJetzt.ruestung>=0&&y+30<ende)ErAbsatz("Rechts unter „Bewegung“ siehst du deine Figur in der Klassenrüstung „"+ReiseSetNamen[ErKlasseJetzt.ruestung]+"“.",x,y+8,b,ende,Grau,15);
 }
 void ErStimme(float x,float y,float b,float ende){
  var g=er.g;float t=u.textSkala,h=48+7*(t-1);var n=Figurstimme.Namen(er.mann);
  for(int i=0;i<n.Length;i++){if(ErKarte("stimme"+i,n[i],null,x,y,b,h,g.stimme==i)){if(g.stimme!=i){g.stimme=i;ErGeaendert();}ErHoeren();}y+=h+8;}
  y+=8;float w=g.stimmlage;if(ERegler("lage","Stimmlage",x,y,b,ref w,-1,1,w<-.02f?"tiefer":w>.02f?"höher":"Mitte",ref erFest[ErX+10])){g.stimmlage=w;erRegler=true;}y+=EReglerHoehe+8;
  if(EKnopf("hoeren","Anhören",x,y,b,h,false,true,17,4))ErHoeren();y+=h+18;
  ErAbsatz("„"+Figurstimme.Text(er.mann,g.stimme)+"“",x,y,b,ende,Elfen,17);
 }
 void ErNamenWuerfeln(){
  var l=er.mann?Erstellwahl.Volk(er.g.volk).maenner:Erstellwahl.Volk(er.g.volk).frauen;erVorschlag=new string[4];int s=erWuerfel.Next(l.Length),n=0;
  for(int i=0;i<l.Length&&n<4;i++){var k=l[(s+i*3)%l.Length];if(Array.IndexOf(erVorschlag,k)<0&&Eigenfigur.NameFehler(k)==null&&ErNameBelegt(k)==null)erVorschlag[n++]=k;}
  erVorschlagArt=er.g.volk*2+(er.mann?1:0);
 }
 int erVorschlagArt=-1;
 void ErName(float x,float y,float b,float ende){
  float t=u.textSkala,h=50+8*(t-1);var g=er.g;string n=g.name;bool leer=string.IsNullOrEmpty(n);
  if(EKnopf("name",(leer?erTippt?"":"Name eingeben":n)+(erTippt&&Repeat(uiZeit,1)<.6f?" |":erTippt?"  ":""),x,y,b,h,erTippt,true,20,4))erTippt=!erTippt;y+=h+10;
  string fehler=leer?null:Eigenfigur.NameFehler(n)??ErBelegt(n);bool gut=!leer&&fehler==null;
  // Mit Weltzugang zusätzlich die Auskunft des Servers. Sie sperrt nichts: die eigene Reise bleibt auf diesem Gerät.
  var frage=NameFragen(gut?n:null);string welt=gut&&frage!=null?NameAuskunft(frage):null;bool vergeben=welt!=null&&frage.stand==Namensfrage.Stand.Belegt;
  if(gut){u.Strich(x+4,y+8*t,x+9,y+13*t,0x9fdc8a,1,2.4f);u.Strich(x+9,y+13*t,x+18,y+2*t,0x9fdc8a,1,2.4f);}else if(!leer){u.Strich(x+4,y+3*t,x+15,y+14*t,Rot,1,2.4f);u.Strich(x+15,y+3*t,x+4,y+14*t,Rot,1,2.4f);}
  y=ErAbsatz(gut?"Dieser Name ist auf diesem Gerät frei.":fehler??"Jede Figur braucht einen eigenen Namen.",leer?x:x+28,y,leer?b:b-28,ende,gut?0x9fdc8a:leer?Text:Rot,15)+10;
  if(welt!=null)y=ErAbsatz(vergeben?"In der gemeinsamen Welt: "+welt:welt,x+28,y-4,b-28,ende,vergeben?Rot:frage.stand==Namensfrage.Stand.Frei?0x9fdc8a:Grau,15)+10;
  if(erVorschlag==null||erVorschlagArt!=g.volk*2+(er.mann?1:0))ErNamenWuerfeln();
  u.Rubrik("Vorschläge",x,y+4);y+=12+8*t;float gb=(b-8)*.5f,vh=38+7*(t-1);
  for(int i=0;i<4;i++)if(erVorschlag[i]!=null&&EKnopf("vor"+i,erVorschlag[i],x+i%2*(gb+8),y+i/2*(vh+7),gb,vh,n==erVorschlag[i])){g.name=erVorschlag[i];erTippt=false;ErGeaendert();}
  y+=2*(vh+7);if(EKnopf("neuevor","Andere Vorschläge",x,y,b,vh,false,true,14))ErNamenWuerfeln();y+=vh+14;
  if(Pad.Verbunden&&!Test&&y+5*36<ende){ // Buchstabenfeld für Controller
   const string abc="ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÜ-";float k=(b-9*4)/10;
   for(int i=0;i<30;i++)if(EKnopf("abc"+i,abc[i].ToString(),x+i%10*(k+4),y+i/10*36,k,32,false,true,14)){string a=g.name??"";ErSetzeName(a+(a.Length==0||a.EndsWith(" ")||a.EndsWith("-")?abc[i]:char.ToLower(abc[i])));}
   if(EKnopf("abcweg","Löschen",x,y+3*36,b,32,false,true,14)&&!string.IsNullOrEmpty(g.name))ErSetzeName(g.name.Substring(0,g.name.Length-1));y+=4*36+8;
  }
  ErAbsatz("2 bis 23 Zeichen, am Anfang ein Buchstabe. Umlaute, Ziffern, Leerzeichen, - und ' sind erlaubt. Namen aus der Geschichte sind vergeben.",x,y,b,ende,Grau,14);
 }
 void ErSetzeName(string n){if(n.Length>23)return;er.g.name=n;ErGeaendert();}
 void ErTippen(){
  if(Test||!Application.isFocused)return;string n=er.g.name??"",alt=n;
  foreach(char c in Input.inputString){
   if(c=='\b'){if(n.Length>0)n=n.Substring(0,n.Length-(n.Length>1&&char.IsLowSurrogate(n[n.Length-1])?2:1));}
   else if(c=='\n'||c=='\r'){erTippt=false;eEnter=false;break;}
   else if(!char.IsControl(c)&&n.Length<23)n+=c;
  }
  if(eZurueck){erTippt=false;eZurueck=false;}if(n!=alt)ErSetzeName(n);
 }
 void ErUebersicht(float x,float y,float b,float ende){
  float t=u.textSkala,z=9+17*t;var g=er.g;
  u.Wort(string.IsNullOrWhiteSpace(g.name)?"Noch ohne Namen":g.name,x,y+4*t,30,Gold,4,0,0,1,b);y+=18+20*t;
  void Zeile(string a,string w){u.Wort(a,x,y,15,Grau,0,0,0,1,b*.36f);u.Wort(w,x+b*.38f,y,16,Text,1,0,0,1,b*.62f);y+=z;}
  Zeile("Volk",Figurform.VolkNamen[g.volk]+", "+(er.mann?"Mann":"Frau"));Zeile("Herkunft",Herkunft.Namen[er.herkunft]);Zeile("Klasse",ErKlasseJetzt.name);Zeile("Waffe",Fahrt.Stile[er.klasse]);
  Zeile("Stimme",Figurstimme.Namen(er.mann)[g.stimme]);Zeile("Gabe",Herkunft.Beiwert(er.herkunft));
  y+=8;u.Rubrik("Schwierigkeit",x,y);y+=8+8*t;float gb=(b-16)/3,h=40+7*(t-1);var w=Wissen.Buch;
  for(int i=0;i<3;i++)if(EKnopf("modus"+i,w.modes[i].name,x+i*(gb+8),y,gb,h,er.modus==i,true,14)){er.modus=i;ErSichern();}y+=h+12;
  y=ErAbsatz(w.modes[er.modus].note,x,y,b,ende,Grau,14)+12;
  if(y+40<ende){u.Grund(x,y,b,1,Linie,.5f);y+=14;string s=Herkunft.Geschichte(g.volk,er.herkunft,er.klasse).Replace(Herkunft.Beiwert(er.herkunft)+".","").Trim();ErAbsatz(s,x,y,b,ende,Text,16);}
 }
}
}
