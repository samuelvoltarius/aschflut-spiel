using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Änderbare Controller-Belegung (O16). Sticks, Menütaste und die Bedienung in Fenstern bleiben fest.
// Ein Eintrag ist eine Taste (Bits aus Steuergeraet), mit Ebene zusätzlich „Umschalttaste halten“. 0 = nicht belegt.
public partial class Ablauf {
 enum PB { Ansprechen, Ausweichen, Springen, Angriff, Zweitangriff, Umschalt, Zauber1, Zauber2, Zauber3,
   Zauber4, Kampfstil, Rubintrank, Fokustrank, Krafttrank, Zielfest, Perspektive, Schulterseite, Tauchen,
   Inventar, Runen, Buch, Karte, Siedlung, Rueckkehr, Beutefilter, Auswahl, Gruppe }
 const int PadEbene=1<<20;
 static readonly string[] padName={"Ansprechen oder nehmen","Ausweichen","Springen","Angriff","Zweiter Angriff","Umschalttaste (halten)","Zauber 1","Zauber 2","Zauber 3",
   "Zauber 4","Kampfstil wechseln","Rubintrank","Fokustrank","Krafttrank","Ziel fixieren","Perspektive","Schulterseite","Tauchen (halten)",
   "Inventar","Runen verteilen","Buch und Aufgaben","Karte","Siedlung","Rückkehr / Neues Duell","Beutenamen filtern","Vor Ort auswählen","Reisegruppe"};
 static readonly int[] padStandard={Steuergeraet.A,Steuergeraet.B,Steuergeraet.Y,Steuergeraet.RT,Steuergeraet.LT,Steuergeraet.LB,PadEbene|Steuergeraet.A,PadEbene|Steuergeraet.B,PadEbene|Steuergeraet.X,
   PadEbene|Steuergeraet.Y,Steuergeraet.RB,Steuergeraet.X,Steuergeraet.Links,Steuergeraet.Rechts,Steuergeraet.R3,Steuergeraet.L3,PadEbene|Steuergeraet.R3,PadEbene|Steuergeraet.RB,
   Steuergeraet.Hoch,Steuergeraet.Runter,PadEbene|Steuergeraet.Hoch,Steuergeraet.Ansicht,PadEbene|Steuergeraet.Runter,PadEbene|Steuergeraet.Links,PadEbene|Steuergeraet.Rechts,PadEbene|Steuergeraet.Ansicht,PadEbene|Steuergeraet.L3};
 // Belegbare Tasten; die Menütaste fehlt mit Absicht, damit die Pause immer erreichbar bleibt.
 static readonly int[] padTasten={Steuergeraet.A,Steuergeraet.B,Steuergeraet.X,Steuergeraet.Y,Steuergeraet.LB,Steuergeraet.RB,Steuergeraet.LT,Steuergeraet.RT,Steuergeraet.Hoch,Steuergeraet.Runter,Steuergeraet.Links,Steuergeraet.Rechts,Steuergeraet.L3,Steuergeraet.R3,Steuergeraet.Ansicht};
 static readonly string[] padTastenName={"A","B","X","Y","LB","RB","LT","RT","Kreuz auf","Kreuz ab","Kreuz links","Kreuz rechts","L3","R3","Ansicht"};
 int[] padBelegung=(int[])padStandard.Clone();
 // padFange>=0: Aktion wartet auf eine Taste; padMit>=0: Taste ist belegt, Tausch oder Abbruch steht aus.
 bool belPad,padFangFrei,padFangEbene;int padFange=-1,padMit=-1,padNeu;string padHinweis="";
 bool PadFangen=>belSeite&&belPad&&padFange>=0;

 // ---------- Abfrage im Spiel ----------
 bool PadPasst(int[] t,int code){
   if(code==0)return false;
   bool halt=pad.An(t[(int)PB.Umschalt]);
   if((code&PadEbene)!=0)return halt;
   // Mit gehaltener Umschalttaste gilt die Grundbelegung nur, wenn die Taste dort nichts Eigenes hat
   return !halt||code==t[(int)PB.Umschalt]||Array.IndexOf(t,PadEbene|code)<0;
 }
 // Mit Gruppe oder im Kampf gehören Umschalttaste + Kreuz den Rollenkünsten 1 bis 4 und Umschalttaste + RB der Gefährtenwahl.
 // Die Fensteröffner und das Tauchen auf diesen Tasten ruhen so lange; hat jemand dort etwas anderes belegt, geht das vor.
 static readonly int[] rollenTasten={Steuergeraet.Links,Steuergeraet.Hoch,Steuergeraet.Rechts,Steuergeraet.Runter,Steuergeraet.RB};
 static bool Weicht(int a)=>a==(int)PB.Buch||a==(int)PB.Siedlung||a==(int)PB.Rueckkehr||a==(int)PB.Beutefilter||a==(int)PB.Tauchen;
 bool RollenEbene=>fahrt!=null&&!fahrt.probe&&fahrt.RollenkuensteFrei&&!fahrt.Wasser.Schwimmt&&(fahrt.GruppeDa||fahrt.k.gefahr>0);
 bool RolleNeu(int i){
   int um=padBelegung[(int)PB.Umschalt];if(rollenTasten[i]==um||!RollenEbene||!pad.An(um)||!pad.Neu(rollenTasten[i]))return false;
   int c=Array.IndexOf(padBelegung,PadEbene|rollenTasten[i]);return c<0||Weicht(c);
 }
 bool Ruht(PB a){int c=padBelegung[(int)a];return Weicht((int)a)&&(c&PadEbene)!=0&&Array.IndexOf(rollenTasten,c&~PadEbene)>=0&&RollenEbene;}
 bool PadNeu(PB a){if(Ruht(a))return false;int c=padBelegung[(int)a];return pad.Neu(c&~PadEbene)&&PadPasst(padBelegung,c);}
 int padSperre;
 bool PadHalt(PB a){if(Ruht(a))return false;int c=padBelegung[(int)a];return (padSperre&c)==0&&pad.An(c&~PadEbene)&&PadPasst(padBelegung,c);}
 static int PadZu(Bel b){
   switch(b){
     case Bel.Ansprechen:return (int)PB.Ansprechen;case Bel.Rubintrank:return (int)PB.Rubintrank;case Bel.Fokustrank:return (int)PB.Fokustrank;case Bel.Krafttrank:return (int)PB.Krafttrank;
     case Bel.Kampfstil:return (int)PB.Kampfstil;case Bel.Inventar:return (int)PB.Inventar;case Bel.Runen:return (int)PB.Runen;case Bel.Buch:return (int)PB.Buch;case Bel.Karte:return (int)PB.Karte;
     case Bel.Siedlung:return (int)PB.Siedlung;case Bel.Rueckkehr:return (int)PB.Rueckkehr;case Bel.Beutefilter:return (int)PB.Beutefilter;case Bel.Auswahl:return (int)PB.Auswahl;case Bel.Gruppe:return (int)PB.Gruppe;
     case Bel.Springen:return (int)PB.Springen;case Bel.Ausweichen:return (int)PB.Ausweichen;
   }
   return -1;
 }
 bool PadAktion(Bel b){int a=PadZu(b);return a>=0&&pad.da&&!Menue&&!standbild&&PadNeu((PB)a);}
 string PadName(Bel b){int a=PadZu(b);return a<0||padBelegung[a]==0?null:PadCode(padBelegung[a]);}
 string PN(PB a)=>PadCode(padBelegung[(int)a]);
 string PadCode(int code){
   if(code==0)return "–";
   int i=Array.IndexOf(padTasten,code&~PadEbene);string n=i<0?"?":padTastenName[i];
   if((code&PadEbene)==0)return n;
   string um=PadCode(padBelegung[(int)PB.Umschalt]);if(um.StartsWith("Kreuz"))n=n.Replace("Kreuz ",""); // „Kreuz rechts+auf“
   return um+"+"+n;
 }
 // Taste am Zauberplatz der Leiste: 0 Angriff, 1 zweiter Angriff, 2 bis 5 Zauber, 6 Ausweichen
 string ZauberTaste(int i)=>!padAnzeige?i==6?TastenKurz(TasteFuer(Bel.Ausweichen)):fahrt.w.spells[i].key:PadKurz(padBelegung[(int)(i==0?PB.Angriff:i==1?PB.Zweitangriff:i==6?PB.Ausweichen:PB.Zauber1+(i-2))]);
 // Für schmale Plätze: „K re“ statt „Kreuz rechts“; eine lange Umschalttaste schrumpft auf das Pluszeichen
 string PadKurz(int code){
   if(code==0)return "–";
   string n=PadCode(code&~PadEbene).Replace("Kreuz ","K ").Replace("rechts","re").Replace("links","li").Replace("Ansicht","Ans.");
   if((code&PadEbene)==0)return n;
   string um=PN(PB.Umschalt);return (um.Length<3&&n.Length<3?um:"")+"+"+n;
 }
 string PadZauber(){
   int e=PadEbene;bool alle=true;for(int i=0;i<4;i++)alle&=(padBelegung[(int)PB.Zauber1+i]&e)!=0;
   string s=alle?PN(PB.Umschalt)+" +":"";
   for(int i=0;i<4;i++){int c=padBelegung[(int)PB.Zauber1+i];s+=(s==""?"":" ")+PadCode(alle?c&~e:c);}
   return s;
 }

 // ---------- Regeln, ohne Eingabe und ohne PlayerPrefs prüfbar ----------
 static bool PadGueltig(int[] t){
   if(t==null||t.Length!=padStandard.Length)return false;
   int um=t[(int)PB.Umschalt];if(um==0||(um&PadEbene)!=0)return false;
   for(int i=0;i<t.Length;i++){
     if(t[i]==0)continue;
     if(Array.IndexOf(padTasten,t[i]&~PadEbene)<0||t[i]==(PadEbene|um))return false;
     for(int j=0;j<i;j++)if(t[j]==t[i])return false;
   }
   return true;
 }
 static int PadKollision(int[] t,int b,int code){for(int i=0;i<t.Length;i++)if(i!=b&&code!=0&&t[i]==code)return i;return -1;}
 // Neue Belegung mit b auf code; ein Mitnutzer bekommt die alte Taste von b. null = nicht möglich.
 static int[] PadBelegt(int[] alt,int b,int code){
   var t=(int[])alt.Clone();int um=(int)PB.Umschalt,vorher=alt[um],c=PadKollision(alt,b,code);
   t[b]=code;if(c>=0)t[c]=alt[b];
   // Wird eine Taste selbst zur Umschalttaste, rückt ihre Zweitbelegung auf die alte Umschalttaste
   if(t[um]!=vorher)for(int i=0;i<t.Length;i++)if(t[i]==(PadEbene|t[um]))t[i]=PadEbene|vorher;
   return PadGueltig(t)?t:null;
 }
 static string PadText(int[] t)=>string.Join(",",t);
 static int[] PadLies(string s){
   if(string.IsNullOrEmpty(s))return null;
   var z=s.Split(',');if(z.Length<25||z.Length>padStandard.Length)return null;var t=new int[padStandard.Length];
   for(int i=0;i<z.Length;i++)if(!int.TryParse(z[i],out t[i]))return null;
   // Ältere Belegung: neue Aktionen bekommen ihren Standard, wenn die Taste noch frei ist, sonst keine
   for(int i=z.Length;i<t.Length;i++)t[i]=PadKollision(t,i,padStandard[i])<0?padStandard[i]:0;
   return PadGueltig(t)?t:null;
 }
 void PadLaden(){padBelegung=PadLies(PlayerPrefs.GetString("ControllerBelegung",""))??(int[])padStandard.Clone();}
 void PadSichern()=>PlayerPrefs.SetString("ControllerBelegung",PadText(padBelegung));

 // ---------- Seite ----------
 void PadStart(int b){padFange=b;padMit=-1;padFangFrei=padFangEbene=false;padHinweis="";}
 void PadAbbruch(){padFange=padMit=-1;padHinweis="Abgebrochen   ·   Belegung unverändert";}
 void PadUebernehmen(int[] t,string text){
   padFange=padMit=-1;if(t==null){padHinweis="Nicht möglich   ·   die Umschalttaste braucht eine eigene Taste";return;}
   padBelegung=t;BelSpiegeln();padHinweis=text;Einstellen();
 }
 void PadVersuch(int code){
   int b=padFange;
   if(code==padBelegung[b]){padFange=-1;padHinweis="Unverändert   ·   "+PadCode(code);return;}
   int c=PadKollision(padBelegung,b,code);
   if(c>=0){padNeu=code;padMit=c;return;}
   var t=PadBelegt(padBelegung,b,code);PadUebernehmen(t,"");if(t!=null)padHinweis=padName[b]+"   ·   "+PadCode(code);
 }
 void PadTausch(){
   int b=padFange,c=padMit;var t=PadBelegt(padBelegung,b,padNeu);PadUebernehmen(t,"");
   if(t!=null)padHinweis="Getauscht   ·   "+padName[b]+" "+PadCode(t[b])+"   ·   "+padName[c]+" "+(t[c]==0?"nicht belegt":PadCode(t[c]));
 }
 void PadAufnahme(){
   if(padMit>=0){if(pad.Neu(Steuergeraet.A))PadTausch();else if(pad.Neu(Steuergeraet.B))PadAbbruch();return;}
   // Der Druck, der die Aufnahme gestartet hat, zählt nicht
   if(!padFangFrei){padFangFrei=!pad.An(0x3ffff);return;}
   int um=padBelegung[(int)PB.Umschalt];bool selbst=padFange==(int)PB.Umschalt;
   foreach(int t in padTasten)if(pad.Neu(t)){
     if(t==um&&!selbst){padFangEbene=true;continue;}
     PadVersuch((!selbst&&pad.An(um)?PadEbene:0)|t);return;
   }
   if(padFangEbene&&!pad.An(um)){padFangEbene=false;PadVersuch(um);}
 }
 void PadLeeren(int a)=>PadUebernehmen(PadBelegt(padBelegung,a,0),padName[a]+"   ·   nicht belegt");
 void PadSeite(float x,float y,float b){
   int n=padStandard.Length;bool bestaetigt=padMit>=0&&(Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.KeypadEnter));
   if(bestaetigt){u.benutzt=true;PadTausch();}else if(padFange>=0)PadAufnahme();
   bool fange=padFange>=0,konflikt=padMit>=0;const float zh=41;float cw=(b-48)/3;
   for(int i=0;i<n;i++){
     float cx=x+i/9*(cw+24),cy=y+i%9*zh;bool hier=fange&&padFange==i;
     if(i%9%2==0)u.Grund(cx-6,cy,cw+12,zh,0x000000,.22f);
     u.Wort(padName[i],cx,cy+zh/2,15,hier?Gold:Text,1,0,0,1,cw-150);
     if(u.Knopf(hier&&!konflikt?"…":PadCode(padBelegung[i]),cx+cw-140,cy+3,140,zh-6,hier,!fange&&pad.da,1,14))PadStart(i);
     else if(!fange&&pad.da&&u.rechts&&padBelegung[i]!=0&&i!=(int)PB.Umschalt&&u.Bereich(cx+cw-140,cy+3,140,zh-6)){u.rechts=false;PadLeeren(i);}
   }
   float fy=y+9*zh+10;
   if(konflikt){
     int alt=padBelegung[padFange];
     u.Wort("Doppelt belegt: "+PadCode(padNeu)+" gehört schon zu „"+padName[padMit]+"“",x,fy+4,16,Rot,1,0,0,1,b);
     u.Wort("Tauschen: "+padName[padFange]+" bekommt "+PadCode(padNeu)+", "+padName[padMit]+(alt==0?" ist dann nicht belegt":" bekommt "+PadCode(alt))+"   ·   A tauscht, B bricht ab",x,fy+35,14,Text,1,0,0,1,b);
     if(u.Knopf("Tauschen",x,fy+54,b/2-6,42,true))PadTausch();
     else if(u.Knopf("Abbrechen",x+b/2+6,fy+54,b/2-6,42))PadAbbruch();
   }else if(fange){
     bool um=padFange==(int)PB.Umschalt;
     u.Wort("Neue Taste für „"+padName[padFange]+"“ drücken   ·   Menütaste oder Esc bricht ab",x,fy+8,16,Elfen,1,0,0,1,b);
     u.Wort(um?"Solange du sie hältst, gilt die zweite Belegung der übrigen Tasten.":"Halte "+PN(PB.Umschalt)+" und drücke eine Taste für die zweite Belegung.",x,fy+33,14,Text,1,0,0,1,b);
     if(u.Knopf("Nicht belegen",x,fy+54,b/2-6,42,false,!um&&padBelegung[padFange]!=0))PadLeeren(padFange);
     else if(u.Knopf("Abbrechen",x+b/2+6,fy+54,b/2-6,42))PadAbbruch();
   }else{
     u.Wort(!pad.da?"Kein Controller erkannt. Schließ einen an, um Tasten zu ändern.":padHinweis!=""?padHinweis:"Aktion wählen, dann die neue Taste am Controller drücken.   ·   X oder Rechtsklick entfernt eine Belegung.",x,fy+8,15,pad.da?Elfen:Gold,1,0,0,1,b);
     u.Wort("Fest: Sticks, Menütaste (Pause). In Fenstern immer A bestätigen, B zurück, LB/RB blättern.",x,fy+33,14,Grau,1,0,0,1,b);
     bool anders=false;for(int i=0;i<n;i++)anders|=padBelegung[i]!=padStandard[i];
     if(u.Knopf("Standardbelegung",x,fy+54,b/2-6,42,false,anders))PadUebernehmen((int[])padStandard.Clone(),"Standardbelegung wiederhergestellt");
     else if(u.Knopf("Zurück",x+b/2+6,fy+54,b/2-6,42,true))TastenZurueck();
   }
 }
}
}
