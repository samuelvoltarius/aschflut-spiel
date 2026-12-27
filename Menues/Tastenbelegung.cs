using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 // Umbelegbare Reiseaktionen der Tastatur. Der Controller hat eine eigene Belegung in Spiel/Controllerbelegung.cs.
 // Ansicht als Bitmaske: 1 Spiel (kein Fenster), 2 Karte. Fensteröffner gelten in beiden Ansichten.
 enum Bel { Beutefilter, Inventar, Runen, Buch, Karte, Siedlung, Rubintrank, Fokustrank, Krafttrank, Kampfstil, Rueckkehr, Ansprechen, Auftraege, Auswahl, Gruppe, Springen, Ausweichen, Langsam }
 static readonly KeyCode[] belStandard={KeyCode.L,KeyCode.I,KeyCode.K,KeyCode.J,KeyCode.M,KeyCode.B,KeyCode.Q,KeyCode.Z,KeyCode.C,KeyCode.G,KeyCode.R,KeyCode.E,KeyCode.U,KeyCode.Tab,KeyCode.O,KeyCode.Space,KeyCode.LeftControl,KeyCode.LeftAlt};
 // Standard bis Runde 34 (O185): Wer diese Tasten gespeichert hat, hat sie nie selbst gewählt und bekommt die neuen.
 static readonly KeyCode[] belFrueher={KeyCode.L,KeyCode.I,KeyCode.K,KeyCode.J,KeyCode.Tab,KeyCode.B,KeyCode.Q,KeyCode.Z,KeyCode.C,KeyCode.G,KeyCode.R,KeyCode.E,KeyCode.U,KeyCode.O,KeyCode.N};
 static readonly string[] belName={"Beutenamen filtern","Inventar","Runen verteilen","Buch und Aufgaben","Karte","Siedlung","Rubintrank","Fokustrank","Krafttrank","Kampfstil wechseln","Rückkehr / Neues Duell","Ansprechen oder nehmen","Aufträge auf der Karte","Vor Ort auswählen","Reisegruppe","Springen","Ausweichen","Langsam gehen"};
 static readonly int[] belAnsicht={1,3,3,3,3,3,1,1,1,1,1,1,2,1,1,1,1,1};
 static readonly KeyCode[] belFangTasten=BelFangListe();
 readonly KeyCode[] belTaste=(KeyCode[])belStandard.Clone();
 // belFange>=0: Aktion wartet auf eine Taste; belMit>=0: Taste ist belegt, Tausch oder Abbruch steht aus.
 bool belSeite;
 int belWahl,belFange=-1,belMit=-1;
 KeyCode belNeu;
 string belHinweis="";
 bool BelFangen=>belFange>=0||PadFangen;
 KeyCode TasteFuer(Bel b)=>belTaste[(int)b];
 // Ein Tastendruck kann ein Fenster schließen und im selben Rahmen die
 // nächste Ansicht erreichen. Im aktuellen Bild darf nur eine Aktion wirken.
 bool BelDruck(Bel b){
   if(belSeite||BelFangen||u.benutzt||!Gedrueckt(TasteFuer(b))&&!PadAktion(b))return false;
   u.benutzt=true;
   return true;
 }
 string TN(Bel b)=>padAnzeige&&PadName(b)!=null?PadName(b):TastenName(belTaste[(int)b]);
 static string TastenName(KeyCode k)=>k==KeyCode.None?"–":k==KeyCode.Space?"Leertaste":k==KeyCode.LeftControl?"Strg links":k==KeyCode.RightControl?"Strg rechts":k==KeyCode.LeftAlt?"Alt links":k>=KeyCode.Alpha0&&k<=KeyCode.Alpha9?((int)k-(int)KeyCode.Alpha0).ToString():k.ToString();
 // Für die schmalen Plätze der Zauberleiste
 static string TastenKurz(KeyCode k)=>k==KeyCode.Space?"LEER":k==KeyCode.LeftControl?"STRG":k==KeyCode.LeftAlt?"ALT":TastenName(k);
 static string AnsichtName(int a)=>a==3?"Spiel und Karte":a==2?"Karte":"Spiel";
 static KeyCode[] BelFangListe(){
   var l=new List<KeyCode>();
   for(var k=KeyCode.A;k<=KeyCode.Z;k++)l.Add(k);
   for(var k=KeyCode.Alpha0;k<=KeyCode.Alpha9;k++)l.Add(k);
   l.Add(KeyCode.Tab);l.Add(KeyCode.Space);l.Add(KeyCode.Home);l.Add(KeyCode.LeftAlt);l.Add(KeyCode.LeftControl);l.Add(KeyCode.RightControl);
   return l.ToArray();
 }
 // Feste Tasten (Bewegung, System, Zauber, Kamera) sind nicht umbelegbar: keine neuen System-Hotkeys.
 static string BelFest(KeyCode k){
   switch(k){
     case KeyCode.W:case KeyCode.A:case KeyCode.S:case KeyCode.D:return "Bewegung";
     case KeyCode.H:return "Anzeige verbergen";
     case KeyCode.P:return "Foto";
     case KeyCode.V:return "Perspektive";
     case KeyCode.X:return "Schulter";
     case KeyCode.Y:return "Tauchen";
     case KeyCode.RightControl:return "Langsam gehen";
     case KeyCode.Home:return "Kamera zurücksetzen";
     case KeyCode.Alpha1:case KeyCode.Alpha2:case KeyCode.Alpha3:case KeyCode.Alpha4:return "Zauber";
     case KeyCode.Alpha5:case KeyCode.Alpha6:case KeyCode.Alpha7:case KeyCode.Alpha8:return "Rollenkunst";
     case KeyCode.Alpha9:case KeyCode.Alpha0:return "Gruppe";
   }
   return null;
 }
 static bool BelErlaubt(KeyCode k)=>BelFest(k)==null&&(k>=KeyCode.A&&k<=KeyCode.Z||k==KeyCode.Tab||k==KeyCode.Space||k==KeyCode.LeftControl||k==KeyCode.LeftAlt||k>=KeyCode.Alpha0&&k<=KeyCode.Alpha9);
 // Auf der Karte setzt die Leertaste Marken, dort kann sie keine Aktion auslösen.
 static bool BelPasst(int b,KeyCode k)=>k!=KeyCode.Space||(belAnsicht[b]&2)==0;
 bool SpringenGedrueckt=>Gedrueckt(TasteFuer(Bel.Springen));
 bool LangsamGehalten=>Halt(TasteFuer(Bel.Langsam))||Halt(KeyCode.RightControl);
 string LangsamWort=>padAnzeige?"Stick nur leicht":TN(Bel.Langsam);
 bool AusweichenGedrueckt=>Gedrueckt(TasteFuer(Bel.Ausweichen));
 // Aktion, die mit b auf k in einer gemeinsamen Ansicht kollidiert (hart); -1 = frei.
 static int BelKollision(KeyCode[] t,int b,KeyCode k){
   for(int i=0;i<t.Length;i++)if(i!=b&&t[i]==k&&(belAnsicht[i]&belAnsicht[b])!=0)return i;
   return -1;
 }
 // Gleiche Taste in einer anderen Ansicht: erlaubt, wird aber angezeigt.
 static int BelMitbelegung(KeyCode[] t,int b,KeyCode k){
   for(int i=0;i<t.Length;i++)if(i!=b&&t[i]==k&&(belAnsicht[i]&belAnsicht[b])==0)return i;
   return -1;
 }
 // Reine Pruefroutine ohne Eingabe, PlayerPrefs oder Szene: leer = in Ordnung.
 static string BelegungPruefen(){
   for(int i=0;i<belStandard.Length;i++){
     if(!BelErlaubt(belStandard[i])||!BelPasst(i,belStandard[i]))return "Standardtaste "+belName[i];
     if(BelKollision(belStandard,i,belStandard[i])>=0)return "Standard doppelt "+belName[i];
   }
   var t=(KeyCode[])belStandard.Clone();
   t[(int)Bel.Inventar]=KeyCode.U;
   if(BelKollision(t,(int)Bel.Inventar,KeyCode.U)!=(int)Bel.Auftraege)return "Karte: Inventar gegen Aufträge";
   t=(KeyCode[])belStandard.Clone();
   t[(int)Bel.Auftraege]=KeyCode.L;
   if(BelKollision(t,(int)Bel.Auftraege,KeyCode.L)>=0||BelMitbelegung(t,(int)Bel.Auftraege,KeyCode.L)!=(int)Bel.Beutefilter)return "Aufträge und Beutefilter je Ansicht";
   int[] alt=Array.ConvertAll(belFrueher,k=>(int)k);int G(int i)=>i<alt.Length?alt[i]:-1;
   if(!Gleich(BelAus(G,true),belStandard))return "alte Standardtasten werden nicht umgestellt";
   if(!Gleich(BelAus(i=>-1,true),belStandard))return "ohne gespeicherte Tasten";
   alt[(int)Bel.Karte]=(int)KeyCode.O;alt[(int)Bel.Auswahl]=(int)KeyCode.Tab;t=BelAus(G,true);
   if(t[(int)Bel.Karte]!=KeyCode.O||t[(int)Bel.Auswahl]!=KeyCode.Tab||t[(int)Bel.Gruppe]!=KeyCode.N||t[(int)Bel.Springen]!=KeyCode.Space)return "eigene Tasten gehen verloren";
   for(int i=0;i<t.Length;i++)if(BelKollision(t,i,t[i])>=0)return "Umstellung belegt doppelt "+belName[i];
   alt=Array.ConvertAll(belStandard,k=>(int)k);alt[(int)Bel.Karte]=(int)KeyCode.Tab;alt[(int)Bel.Auswahl]=(int)KeyCode.M;t=BelAus(G,false);
   if(t[(int)Bel.Karte]!=KeyCode.Tab||t[(int)Bel.Auswahl]!=KeyCode.M)return "neue Belegung wird erneut umgestellt";
   if(BelErlaubt(KeyCode.W)||BelErlaubt(KeyCode.Escape)||BelErlaubt(KeyCode.Alpha1))return "feste Tasten";
   return "";
 }
 // Hinweistexte der Fahrt (Buch, Kräuter, Herkunftsweg) zeigen immer die aktuell gewählten Tasten.
 void BelSpiegeln(){
   Fahrt.TasteAnsprechen=TN(Bel.Ansprechen);Fahrt.TasteRueckkehr=TN(Bel.Rueckkehr);Fahrt.TasteInventar=TN(Bel.Inventar);Fahrt.TasteKarte=TN(Bel.Karte);Fahrt.TasteLangsam=LangsamWort;
 }
 static bool Gleich(KeyCode[] a,KeyCode[] b){for(int i=0;i<b.Length;i++)if(a[i]!=b[i])return false;return true;}
 // Belegung aus gespeicherten Werten (-1 = nichts gespeichert). Selbst gewählte Tasten bleiben. Steht einer Standardtaste
 // eine eigene im Weg, nimmt die Aktion ihre frühere Taste, sonst die erste freie.
 static KeyCode[] BelAus(Func<int,int> gespeichert,bool vorUmstellung){
   int n=belStandard.Length;var t=(KeyCode[])belStandard.Clone();var eigen=new bool[n];
   for(int i=0;i<n;i++){
     var k=(KeyCode)gespeichert(i);if((int)k<0||!Enum.IsDefined(typeof(KeyCode),k)||!BelErlaubt(k)||!BelPasst(i,k))continue;
     if(vorUmstellung&&i<belFrueher.Length&&k==belFrueher[i])continue;
     t[i]=k;eigen[i]=k!=belStandard[i];
   }
   for(int i=0;i<n;i++){
     if(eigen[i]||BelKollision(t,i,t[i])<0)continue;
     if(i<belFrueher.Length&&BelErlaubt(belFrueher[i])&&BelKollision(t,i,belFrueher[i])<0){t[i]=belFrueher[i];continue;}
     for(var k=KeyCode.A;k<=KeyCode.Z;k++)if(BelErlaubt(k)&&BelKollision(t,i,k)<0){t[i]=k;break;}
   }
   for(int i=0;i<n;i++)if(BelKollision(t,i,t[i])>=0)return (KeyCode[])belStandard.Clone();
   return t;
 }
 void BelLaden(){
   if(Test)return;
   Array.Copy(BelAus(i=>PlayerPrefs.GetInt("Reisetaste"+i,-1),PlayerPrefs.GetInt("Reisetasten",1)<2),belTaste,belTaste.Length);PadLaden();
   BelSpiegeln();
 }
 void BelSichern(){
   if(Test)return;PadSichern();PlayerPrefs.SetInt("Reisetasten",2);
   for(int i=0;i<belTaste.Length;i++)PlayerPrefs.SetInt("Reisetaste"+i,(int)belTaste[i]);
 }
 void TastenOeffnen(){belSeite=true;belPad=pad.zuletzt;padFange=padMit=-1;padHinweis="";belWahl=0;belFange=-1;belMit=-1;belHinweis="";}
 void TastenZurueck(){
   if(PadFangen){PadAbbruch();return;}
   if(belFange>=0){belFange=-1;belMit=-1;belHinweis="Abgebrochen   ·   Belegung unverändert";return;}
   belSeite=false;belWahl=0;belHinweis="";Einstellen();
 }
 void BelStart(int b){belFange=b;belMit=-1;belHinweis="";}
 void BelVersuch(int b,KeyCode k){
   string fest=BelFest(k);
   if(fest!=null||!BelErlaubt(k)){belHinweis=TastenName(k)+" ist fest vergeben"+(fest!=null?"   ·   "+fest:"");return;}
   if(!BelPasst(b,k)){belHinweis="Die Leertaste setzt auf der Karte Marken   ·   bitte eine andere wählen";return;}
   if(k==belTaste[b]){belFange=-1;belHinweis="Unverändert   ·   "+TastenName(k);return;}
   int c=BelKollision(belTaste,b,k);
   if(c>=0){belNeu=k;belMit=c;belHinweis="";return;}
   BelSetze(b,k);
 }
 void BelSetze(int b,KeyCode k){
   belTaste[b]=k;belFange=-1;belMit=-1;BelSpiegeln();
   int m=BelMitbelegung(belTaste,b,k);
   belHinweis=belName[b]+"   ·   "+TastenName(k)+(m>=0?"   ·   gleiche Taste in der Ansicht "+AnsichtName(belAnsicht[m])+": "+belName[m]:"");
   Einstellen();
 }
 void BelTausch(){
   int b=belFange,c=belMit;
   var probe=(KeyCode[])belTaste.Clone();
   probe[b]=belNeu;probe[c]=belTaste[b];
   int d=BelKollision(probe,b,probe[b]);if(d<0)d=BelKollision(probe,c,probe[c]);
   if(!BelPasst(c,probe[c])){belFange=-1;belMit=-1;belHinweis="Tausch nicht möglich   ·   die Leertaste setzt auf der Karte Marken";return;}
   if(d>=0){belFange=-1;belMit=-1;belHinweis="Tausch nicht möglich   ·   "+belName[d]+" nutzt die Taste ebenfalls";return;}
   Array.Copy(probe,belTaste,probe.Length);BelSpiegeln();
   belFange=-1;belMit=-1;
   belHinweis="Getauscht   ·   "+belName[b]+" "+TastenName(belTaste[b])+"   ·   "+belName[c]+" "+TastenName(belTaste[c]);
   Einstellen();
 }
 void BelStandardSetzen(){
   Array.Copy(belStandard,belTaste,belStandard.Length);BelSpiegeln();
   belFange=-1;belMit=-1;belHinweis="Standardbelegung wiederhergestellt";
   Einstellen();
 }
 KeyCode BelAufnahme(){
   foreach(var k in belFangTasten)if(Gedrueckt(k))return k;
   return KeyCode.None;
 }
 void TastenPlatte(bool zu){
   float b=belPad?1180:1240;
   float x=Platte("Einstellungen","Tastenbelegung",b,belPad?696:330+BelZeilen*58,out var y,zu);if(!belSeite)return;
   int neu=u.Reiter(hilfeReiter,belPad?1:0,x+36,y+116,b-72,38,16,new[]{!BelFangen,!BelFangen});
   if(neu!=(belPad?1:0)){belPad=neu==1;belHinweis=padHinweis="";u.benutzt=true;return;}
   if(u.benutzt)return;
   if(belPad)PadSeite(x+36,y+168,b-72);else TastenSeite(x+36,y+182,b-72);
 }
 // Tastaturfokus: erst alle Aktionen, dann Standardbelegung und Zurück. Esc bricht ab bzw. schließt (TastenZurueck).
 static int BelZeilen=>(belStandard.Length+2)/3; // drei Spalten
 void TastenSeite(float x,float y,float b){
   int n=belStandard.Length;
   bool bestaetigt=Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.KeypadEnter);
   // Eingabe oder Aufnahme und Klick dürfen nicht auf die gerade neu
   // gezeichneten Schaltflächen durchgreifen.
   if(bestaetigt)u.benutzt=true;
   if(belMit>=0){
     if(bestaetigt)BelTausch();
   }else if(belFange>=0){
     var k=BelAufnahme();
     if(k!=KeyCode.None){u.benutzt=true;BelVersuch(belFange,k);}
   }else{
     if(Gedrueckt(KeyCode.UpArrow))belWahl=(belWahl+n+1)%(n+2);
     if(Gedrueckt(KeyCode.DownArrow))belWahl=(belWahl+1)%(n+2);
     if(bestaetigt){
       if(belWahl<n)BelStart(belWahl);
       else if(belWahl==n)BelStandardSetzen();
       else TastenZurueck();
     }
   }
   bool fange=belFange>=0,konflikt=belMit>=0;
   float cw=(b-56)/3;
   for(int i=0;i<n;i++){
     float cx=x+i/BelZeilen*(cw+28),cy=y+i%BelZeilen*58;
     if(fange&&belFange==i)u.Rahmen(cx-6,cy-4-4*(u.textSkala-1),cw+12,44+14*(u.textSkala-1),Rot,.95f,2);
     else if(!fange&&belWahl==i)u.Rahmen(cx-6,cy-4-4*(u.textSkala-1),cw+12,44+14*(u.textSkala-1),Gold,.9f,2);
     u.Wort(belName[i],cx,cy+12-4*(u.textSkala-1),15,Text,1,0,0,1,cw-110);
     u.Wort(AnsichtName(belAnsicht[i]),cx,cy+31+4*(u.textSkala-1),13,Grau,1,0);
     if(u.Knopf(fange&&belFange==i?"…":TastenName(belTaste[i]),cx+cw-96,cy,96,36,fange&&belFange==i,!fange)){belWahl=i;BelStart(i);}
   }
   float fy=y+BelZeilen*58+8;
   if(konflikt){
     u.Wort(TastenName(belNeu)+" ist schon belegt: "+belName[belMit]+" ("+AnsichtName(belAnsicht[belMit])+")",x,fy+8-6*(u.textSkala-1),16,Rot,1,0,0,1,b);
     u.Wort("Neu für: "+belName[belFange]+" ("+AnsichtName(belAnsicht[belFange])+")   ·   Return tauscht beide Tasten   ·   Esc bricht ab",x,fy+32+3*(u.textSkala-1),14,Text,1,0,0,1,b);
     if(u.Knopf("Tauschen",x,fy+54,b/2-6,42,true))BelTausch();
     else if(u.Knopf("Abbrechen",x+b/2+6,fy+54,b/2-6,42))TastenZurueck();
   }else if(fange){
     u.Wort("Neue Taste für „"+belName[belFange]+"“ drücken   ·   Esc bricht ab",x,fy+8-6*(u.textSkala-1),16,Elfen,1,0,0,1,b);
     u.Wort(belHinweis,x,fy+32+3*(u.textSkala-1),14,Rot,1,0,0,1,b);
     if(u.Knopf("Abbrechen",x,fy+54,b,42))TastenZurueck();
   }else{
     int m=belWahl<n?BelMitbelegung(belTaste,belWahl,belTaste[belWahl]):-1;
     string zeile=belHinweis.Length>0?belHinweis:m>=0?"Gleiche Taste in der Ansicht "+AnsichtName(belAnsicht[m])+": "+belName[m]:"Hoch/Runter wählen   ·   Return oder Klick belegt neu";
     u.Wort(zeile,x,fy+8-6*(u.textSkala-1),15,Elfen,1,0,0,1,b);
     u.Wort("Feste Tasten: W A S D, 0–9, Strg rechts (langsam), Pos1, V, X, Y, P, H, F1, Esc.",x,fy+32+3*(u.textSkala-1),13,Grau,1,0,0,1,b);
     bool anders=false;
     for(int i=0;i<n;i++)anders|=belTaste[i]!=belStandard[i];
     if(!fange&&belWahl==n)u.Rahmen(x-5,fy+49,b/2+4,52,Gold,.95f,2);
     if(!fange&&belWahl==n+1)u.Rahmen(x+b/2+1,fy+49,b/2+4,52,Gold,.95f,2);
     if(u.Knopf("Standardbelegung",x,fy+54,b/2-6,42,false,anders))BelStandardSetzen();
     else if(u.Knopf("Zurück",x+b/2+6,fy+54,b/2-6,42,true))TastenZurueck();
   }
 }
}
}
