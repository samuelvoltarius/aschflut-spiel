using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Teil "eingabe" der Oberflächenprobe: Controller und Tastatur werden simuliert, geprüft wird die Wirkung im Spiel.
public partial class Ablauf {
 int EingabePruefen(){
   int ab=0;var f=fahrt;padProbe=fokusProbe=true;
   void Soll(bool gut,string name){Log((gut?"ok":"ABWEICHUNG")+" | EINGABE | "+name);if(!gut)ab++;}
   void Los(){pad.Pruefe(0);Bildgang(.022f);}
   void Druck(int t,int halten=0){pad.Pruefe(t|halten,default,default,(t&Steuergeraet.LT)!=0?1:0,(t&Steuergeraet.RT)!=0?1:0);Bildgang(.022f);pad.Pruefe(halten);Bildgang(.022f);}
   void Ruhe(){f.k.gefahr=0;foreach(var m in f.k.gegner){m.alarm=0;m.reiz=false;}}
   f.s.einweisung=Einweisung.Entschieden|Einweisung.Alle;f.Einweisung.Ablehnen(f);
   if(fenster!="")Fenster("");Los();
   var ort0=f.p.ort;
   foreach(var r in new[]{Vector2.up,Vector2.right,Vector2.down,Vector2.left}){
     f.p.ort=ort0;f.Stopp();Los();for(int i=0;i<25;i++){pad.Pruefe(0,r);Bildgang(.022f);Ruhe();}
     Soll((f.p.ort-ort0).magnitude>.5f,"Stick "+r+" läuft "+(f.p.ort-ort0).magnitude.ToString("F2")+" m");
   }
   f.p.ort=ort0;f.Stopp();Los();float voll=0,sacht=0;
   for(int i=0;i<25;i++){pad.Pruefe(0,Vector2.up);Bildgang(.022f);Ruhe();}voll=(f.p.ort-ort0).magnitude;
   f.p.ort=ort0;f.Stopp();Los();for(int i=0;i<25;i++){pad.Pruefe(0,Vector2.up*.4f);Bildgang(.022f);Ruhe();}sacht=(f.p.ort-ort0).magnitude;
   Soll(sacht>.1f&&sacht<voll*.8f,"leicht gedrückt langsamer: "+sacht.ToString("F2")+" statt "+voll.ToString("F2")+" m");
   Los();float w=spielWinkel;for(int i=0;i<10;i++){pad.Pruefe(0,default,Vector2.right);Bildgang(.022f);}
   Soll(Abs(Fahrt.Abstand(w,spielWinkel))>.05f,"rechter Stick dreht die Kamera");Los();
   int nr=-1;f.p.fokus=f.fx.fokus;for(int i=0;i<4&&nr<0;i++){float vor=f.p.fokus;Druck(new[]{Steuergeraet.A,Steuergeraet.B,Steuergeraet.X,Steuergeraet.Y}[i],Steuergeraet.LB);for(int j=0;j<4;j++)Bildgang(.022f);if(f.p.fokus<vor-.5f)nr=i+1;}
   Soll(nr>0,"LB und Knopf wirkt Zauber "+nr);Los();for(int i=0;i<70;i++)Bildgang(.022f);
   Druck(Steuergeraet.Start);Soll(fenster=="pause","Menü öffnet Pause");
   Druck(Steuergeraet.B);Soll(fenster=="","B schließt Pause");
   Druck(Steuergeraet.Hoch);Soll(fenster=="sack","Kreuz auf öffnet Inventar");
   Druck(Steuergeraet.B);Soll(fenster=="","B schließt Inventar");
   Druck(Steuergeraet.Runter);Soll(fenster=="runen","Kreuz ab öffnet Runen");
   Druck(Steuergeraet.B);Soll(fenster=="","B schließt Runen");
   Druck(Steuergeraet.Ansicht);Soll(fenster=="karte","Ansicht öffnet Karte");
   int kf=kartenFokus;Druck(Steuergeraet.RB);Soll(kartenFokus!=kf&&kartenFokus>=0,"RB wählt einen Ort");
   // Jeder Ort der Karte muss ohne Maus wählbar sein
   var orte=new System.Collections.Generic.HashSet<int>();for(int i=0;i<f.g.zones.Length;i++){Druck(Steuergeraet.RB);orte.Add(kartenFokus);}
   Soll(orte.Count==f.g.zones.Length,"Karte: "+orte.Count+" von "+f.g.zones.Length+" Orten anwählbar");
   Druck(Steuergeraet.B);Soll(fenster=="","B schließt Karte");
   // Umbelegen über die Seite, Wirkung danach im Spiel
   int St(PB a)=>padStandard[(int)a];int Ist(PB a)=>padBelegung[(int)a];
   Soll(PadGueltig(padStandard),"Standardbelegung ohne Doppel");Soll(PadLies(PadText(padStandard))!=null&&PadLies("1,2")==null&&PadLies("")==null&&PadLies("x")==null,"Belegung als Text: heil lesbar, kaputte abgelehnt");
   var frueher=new int[25];Array.Copy(padStandard,frueher,25);frueher[(int)PB.Siedlung]=St(PB.Auswahl);var jetzt=PadLies(PadText(frueher));Soll(jetzt!=null&&jetzt[(int)PB.Siedlung]==St(PB.Auswahl)&&jetzt[(int)PB.Auswahl]==0,"ältere Belegung bleibt, neue Aktion verdrängt nichts");
   pad.zuletzt=true;Fenster("optionen");TastenOeffnen();Los();Soll(belSeite&&belPad,"Seite öffnet mit Controller auf „Controller“");
   void Nimm(PB a,int t,int halten=0){PadStart((int)a);Los();if(halten!=0){pad.Pruefe(halten);Bildgang(.022f);}Druck(t,halten);Los();}
   Nimm(PB.Inventar,Steuergeraet.Runter);Soll(padMit==(int)PB.Runen&&Ist(PB.Inventar)==St(PB.Inventar),"doppelte Taste wird gemeldet, noch nichts geändert");
   Druck(Steuergeraet.B);Soll(!PadFangen&&belSeite&&Ist(PB.Inventar)==St(PB.Inventar),"B bricht den Tausch ab, Seite bleibt offen");
   Nimm(PB.Inventar,Steuergeraet.Runter);Druck(Steuergeraet.A);Soll(Ist(PB.Inventar)==St(PB.Runen)&&Ist(PB.Runen)==St(PB.Inventar)&&!PadFangen,"A tauscht beide Tasten");
   Nimm(PB.Beutefilter,Steuergeraet.Y,Steuergeraet.LB);Soll(padMit==(int)PB.Zauber4,"Zweitbelegung mit gehaltener Umschalttaste erkannt");Druck(Steuergeraet.B);
   Nimm(PB.Umschalt,Steuergeraet.RB);Druck(Steuergeraet.A);Soll(Ist(PB.Umschalt)==Steuergeraet.RB&&Ist(PB.Kampfstil)==Steuergeraet.LB&&PadGueltig(padBelegung),"Umschalttaste getauscht, keine Taste doppelt");
   Nimm(PB.Ansprechen,Steuergeraet.RT);Druck(Steuergeraet.A);Soll(Ist(PB.Ansprechen)==Steuergeraet.RT&&Ist(PB.Angriff)==Steuergeraet.A,"Trigger lässt sich belegen");
   PadLeeren((int)PB.Rubintrank);Soll(Ist(PB.Rubintrank)==0&&PadName(Bel.Rubintrank)==null&&PadGueltig(padBelegung),"Aktion ohne Taste erlaubt");
   var gemerkt=PadText(padBelegung);padBelegung=PadLies(gemerkt);Soll(padBelegung!=null&&PadText(padBelegung)==gemerkt,"gespeicherte Belegung kommt gleich zurück");
   PadStart(0);Los();Druck(Steuergeraet.Start);Soll(belSeite&&!PadFangen,"Menütaste bricht die Aufnahme ab");
   Druck(Steuergeraet.B);Soll(!belSeite,"B schließt die Seite");Fenster("");Los();
   Druck(Steuergeraet.Runter);Soll(fenster=="sack","neu belegt: Kreuz ab öffnet Inventar");Druck(Steuergeraet.B);
   Druck(Steuergeraet.Hoch);Soll(fenster=="runen","neu belegt: Kreuz auf öffnet Runen");Druck(Steuergeraet.B);
   Druck(Steuergeraet.Hoch,Steuergeraet.RB);Soll(fenster=="buch"||fenster=="karte","neue Umschalttaste + Kreuz auf öffnet das Buch: "+fenster);Druck(Steuergeraet.B);if(fenster!="")Fenster("");
   string rolleVor=f.s.ausruestungsRolle;f.s.ausruestungsRolle="";int stil=f.s.stil;Druck(Steuergeraet.LB);Soll(f.s.stil!=stil,"neu belegt: LB wechselt den Kampfstil: "+stil+" zu "+f.s.stil+", vorgemerkt "+f.p.wechsel+", Fenster „"+fenster+"“, frei "+Frei+", Rolle „"+f.s.ausruestungsRolle+"“, Kunst "+f.p.kunst+", reitet "+f.Reitet);f.s.ausruestungsRolle=rolleVor;f.s.stil=stil;
   Fenster("pause");Los();pad.Pruefe(Steuergeraet.A);Bildgang(.022f);if(fenster!="")Fenster("");pad.Pruefe(Steuergeraet.A);Bildgang(.022f);
   Soll(!PadHalt(PB.Angriff),"Angriff auf A: im Fenster gedrücktes A schlägt im Spiel nicht zu");Los();pad.Pruefe(Steuergeraet.A);Bildgang(.022f);Soll(PadHalt(PB.Angriff),"Angriff auf A: neu gedrückt wirkt");Los();
   Fenster("optionen");TastenOeffnen();PadUebernehmen((int[])padStandard.Clone(),"");Soll(PadText(padBelegung)==PadText(padStandard),"Zurücksetzen stellt den Standard her");Fenster("");Los();
   Druck(Steuergeraet.Hoch);Soll(fenster=="sack","nach Zurücksetzen: Kreuz auf öffnet Inventar");Druck(Steuergeraet.B);
   // Umschalttaste + Kreuz: im Frieden Fenster, im Kampf und in der Gruppe Rollenkünste
   if(fenster!="")Fenster("");Los();string kl=f.s.ausruestungsRolle;f.s.ausruestungsRolle=Ausruestungsprofile.Krieger;Ruhe();f.s.gruppe.Clear();Druck(Steuergeraet.Hoch,Steuergeraet.LB);Soll(fenster=="buch"||fenster=="karte","Umschalttaste + Kreuz auf öffnet im Frieden das Buch, im Dorf die Karte: "+fenster);if(fenster!="")Fenster("");Los();
   f.k.gefahr=5;pad.Pruefe(Steuergeraet.LB);pad.Pruefe(Steuergeraet.LB|Steuergeraet.Hoch);bool kunst=PadTaste(KeyCode.Alpha6),ohneBuch=!PadAktion(Bel.Buch);f.k.gefahr=0;bool frieden=!PadTaste(KeyCode.Alpha6)&&PadAktion(Bel.Buch);
   Soll(kunst&&ohneBuch,"im Kampf wirkt Umschalttaste + Kreuz die Rollenkunst statt des Buchs");Soll(frieden,"ohne Kampf und Gruppe bleibt das Buch");
   Los();Druck(Steuergeraet.L3,Steuergeraet.LB);Soll(fenster=="gruppe","Umschalttaste + L3 öffnet die Reisegruppe");if(fenster!="")Fenster("");Los();f.s.ausruestungsRolle=kl;
   // Rollenkünste teilen sich Umschalttaste + Kreuz mit den Fensteröffnern: Mit Gruppe oder im Kampf gelten sie, sonst die Fenster.
   {string rolleAlt=f.s.ausruestungsRolle;float gefahrAlt=f.k.gefahr;f.s.ausruestungsRolle=Ausruestungsprofile.Krieger;
    float gefahr=0; // nach Los() setzen: ohne Gegner stellt jedes Bild die Gefahr zurück
    bool Kunst(int t,KeyCode k){Los();f.k.gefahr=gefahr;pad.Pruefe(Steuergeraet.LB);pad.Pruefe(Steuergeraet.LB|t);return PadTaste(k);}
    bool ruhig=!f.GruppeDa&&!Kunst(Steuergeraet.Hoch,KeyCode.Alpha6)&&PadAktion(Bel.Buch);
    gefahr=5;bool kampf=Kunst(Steuergeraet.Links,KeyCode.Alpha5)&&!PadAktion(Bel.Rueckkehr)&&Kunst(Steuergeraet.Hoch,KeyCode.Alpha6)&&!PadAktion(Bel.Buch)&&Kunst(Steuergeraet.Rechts,KeyCode.Alpha7)&&Kunst(Steuergeraet.Runter,KeyCode.Alpha8)&&Kunst(Steuergeraet.RB,KeyCode.Alpha9)&&!PadHalt(PB.Tauchen);
    Kunst(Steuergeraet.L3,KeyCode.Alpha1);bool gruppe=PadAktion(Bel.Gruppe)&&!PadAktion(Bel.Karte)&&!PadNeu(PB.Perspektive);
    f.k.gefahr=gefahrAlt;f.s.ausruestungsRolle=rolleAlt;Los();
    Soll(ruhig&&kampf&&gruppe,"Umschalttaste + Kreuz: außerhalb Fenster, im Kampf Rollenkünste; + L3 Reisegruppe: "+ruhig+" "+kampf+" "+gruppe);}
   // Fokus mit Kreuz, A drückt den Knopf unter dem Fokus
   Druck(Steuergeraet.Start);bool raus=false;
   for(int i=0;i<12&&!raus;i++){Druck(Steuergeraet.Runter);if(!u.fokusAn)continue;var v=u.Maus;raus=Abs(v.x-u.w*.5f)<200&&v.y>u.h*.25f;}
   Soll(raus&&u.fokusAn,"Kreuz führt den Fokus auf einen Knopf der Pause");
   Druck(Steuergeraet.Hoch);Druck(Steuergeraet.A);Soll(fenster==""&&!hilfe,"Kreuz auf und A lösen „Weiter“ aus: "+(fenster==""?"zurück im Spiel":fenster));
   if(fenster!="")Fenster("");hilfe=false;Los();pad.da=false;
   // Dasselbe mit der Tastatur
   Prueftaste(KeyCode.Escape);Soll(fenster=="pause","Esc öffnet Pause");
   for(int i=0;i<3;i++)Prueftaste(KeyCode.DownArrow);Soll(u.fokusAn,"Pfeil setzt den Fokus");
   Prueftaste(KeyCode.Return);Bildgang(.022f);Soll(fenster!="pause"||hilfe,"Eingabe löst den Knopf aus: "+(fenster==""?"zurück im Spiel":fenster));
   if(fenster!="")Fenster("");
   // Tastatur nach O185: Leertaste springt, Strg links weicht aus, M Karte, O Gruppe, Tab Vor Ort; F, M und T schalten nichts mehr um
   string bel=BelegungPruefen();Soll(bel=="","Belegung, Umstellung alter Tasten: "+(bel==""?"in Ordnung":bel));
   Array.Copy(belStandard,belTaste,belTaste.Length);f.p.ort=ort0;f.Stopp();Ruhe();for(int i=0;i<70;i++)Bildgang(.022f);
   Prueftaste(KeyCode.Space);bool luft=false;for(int i=0;i<8;i++){Bildgang(.022f);luft|=f.Sprung.Aktiv;}Soll(luft,"Leertaste springt");
   for(int i=0;i<90;i++)Bildgang(.022f);Ruhe();var vorAus=f.p.ort;Prueftaste(KeyCode.LeftControl);luft=false;for(int i=0;i<12;i++){Bildgang(.022f);luft|=f.Sprung.Aktiv;}
   Soll(!luft&&(f.p.ort-vorAus).magnitude>.5f,"Strg links weicht aus: "+(f.p.ort-vorAus).magnitude.ToString("F2")+" m");
   bool stumm=ton.stumm;Prueftaste(KeyCode.M);Soll(fenster=="karte"&&ton.stumm==stumm,"M öffnet die Karte, der Ton bleibt");if(fenster!="")Fenster("");
   Prueftaste(KeyCode.O);Soll(fenster=="gruppe","O öffnet die Reisegruppe: "+fenster);if(fenster!="")Fenster("");
   var schirm=Screen.fullScreenMode;Prueftaste(KeyCode.F);Prueftaste(KeyCode.T);Soll(Screen.fullScreenMode==schirm&&fenster=="","F und T ohne Wirkung");
   Soll(TasteFuer(Bel.Langsam)==KeyCode.LeftAlt&&BelErlaubt(KeyCode.LeftAlt)&&LangsamWort.Length>0,"Langsam gehen: "+LangsamWort);
   {float Gang(params KeyCode[] tasten){f.p.ort=ort0;f.Stopp();for(int i=0;i<30;i++)Bildgang(.022f);f.p.ort=ort0;testHalt=tasten;for(int i=0;i<25;i++){Bildgang(.022f);Ruhe();}testHalt=null;return (f.p.ort-ort0).magnitude;}
    float schnell=Gang(KeyCode.W),alt=Gang(KeyCode.W,KeyCode.LeftAlt),strg=Gang(KeyCode.W,KeyCode.RightControl),steht=Gang(KeyCode.LeftAlt);
    Soll(schnell>1&&alt>.1f&&alt<schnell*.5f&&Abs(strg-alt)<.1f&&steht<.05f,"gehalten: W "+schnell.ToString("F2")+" m, mit Alt links "+alt.ToString("F2")+" m, mit Strg rechts "+strg.ToString("F2")+" m, Alt allein "+steht.ToString("F2")+" m");}
   belTaste[(int)Bel.Springen]=KeyCode.F;for(int i=0;i<60;i++)Bildgang(.022f);Prueftaste(KeyCode.F);luft=false;for(int i=0;i<8;i++){Bildgang(.022f);luft|=f.Sprung.Aktiv;}Soll(luft,"Springen umbelegt auf F");
   Array.Copy(belStandard,belTaste,belTaste.Length);if(fenster!="")Fenster("");
   // Atelier: drehen, zoomen, Fokus, zurück
   ZumAtelier(1);for(int i=0;i<4;i++)Bildgang(.022f);
   float zw=zielWinkel,zz=zoomZiel;for(int i=0;i<12;i++){pad.Pruefe(0,default,Vector2.right);Bildgang(.022f);}
   Soll(Abs(zielWinkel-zw)>.1f,"Atelier: rechter Stick dreht");
   for(int i=0;i<12;i++){pad.Pruefe(0,default,default,1);Bildgang(.022f);}Soll(zoomZiel>zz*1.1f,"Atelier: LT entfernt die Kamera");
   int ro=rolle;Druck(Steuergeraet.RB);for(int i=0;i<3;i++)Bildgang(.022f);Soll(rolle!=ro,"Atelier: RB wechselt die Figur");
   Druck(Steuergeraet.Runter);Druck(Steuergeraet.Runter);Soll(u.fokusAn,"Atelier: Kreuz setzt den Fokus");
   padProbe=fokusProbe=false;pad.zuletzt=pad.da=false;return ab;
 }
}
}
