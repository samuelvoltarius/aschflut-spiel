using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Ausrüstungsspirale (O37): Gegenstandsstufe, Nachschmieden, Werkstoffe, Aufholen.
// Alle Zahlen kommen aus tools/fortschritt/spirale.py. Wer hier etwas ändert, ändert es dort mit;
// `python -X utf8 tools/fortschritt/spirale.py --abgleich` vergleicht beide.
public static class Spirale {
 public const int HoechstStufe=26,WeltStufe=20;
 // Staub entsteht beim Zerlegen, je Rang
 public static readonly int[] StaubJeRang={0,0,1,2,3,4};
 // O79: Auf Höchststufe gibt ein zerlegter Fund nur noch die Hälfte seines Grundwerts, die Verstärkung zählt ganz
 public const int SplitterTeiler=2;
 public const int StaubGrund=1,StaubTeiler=4,StaubOben=30,StaubJeEisen=8;
 // Flutstahl und Glockenkern für die Schritte auf 21 bis 26
 public static readonly int[] StahlStufen={2,2,3,3,4,4};
 public static readonly int[] KernStufen={0,0,0,0,0,1};
 public const int Rueckstand=3;
 public const int StahlEisen=1,StahlJagd=1,StahlSplitter=10,StahlBeruf=3,StahlMeister=8,StahlLohn=15;
 public const int KernStahl=2,KernJagd=1,KernSplitter=20,KernBeruf=8,KernLohn=60;
 // Lohn der Bosse und der Orte für Gruppen
 public const int BossStahl=1,RaidStahl=4,RaidKern=2,RaidHub=4;
 public static readonly int[] VerliesStahl={2,3,4};
 public static readonly int[] VerliesHub={1,2,3},VerliesLegende={50,65,80};
 public static double Einheit(int rang,int stufe)=>1.74+.54*rang+.418*(stufe-1);
}
public sealed partial class Fund {
 public int gehoben; // Stufen über der Fundstufe; 0 bei allen alten Funden
 public int Teilestufe=>level+gehoben;
 double Hub=>gehoben<=0?1:Spirale.Einheit(rank,Teilestufe)/Spirale.Einheit(rank,level);
 // Rein berechnet, daher haben auch alte Funde sofort eine passende Zahl.
 public int Gegenstandsstufe=>Rund(10*Spirale.Einheit(rank,Teilestufe)*(1+.218*up));
}
public sealed partial class Chronik {
 public int schmiedestaub,flutstahl,glockenkern;
 public int[] teilHoechst=new int[6]; // je Platz die höchste schon getragene oder geschmiedete Stufe, fällt nie
 public int Ausruestungsstufe{get{int n=0;for(int i=0;i<6;i++)n+=Getragen(i)?.Gegenstandsstufe??0;return Fund.Rund(n/6.0);}}
 // Alte Stände haben die Felder nicht: Vorräte 0, Höchststufen aus dem Besitz. Aufgerufen aus Spielstand.Teste.
 public void SpiraleBereinigen(){
   schmiedestaub=Clamp(schmiedestaub,0,99999);flutstahl=Clamp(flutstahl,0,9999);glockenkern=Clamp(glockenkern,0,9999);
   bool alt=teilHoechst==null||teilHoechst.Length!=6;if(alt)teilHoechst=new int[6];
   for(int i=0;i<6;i++){
     teilHoechst[i]=Clamp(teilHoechst[i],0,Spirale.HoechstStufe);
     if(teilHoechst[i]==0)foreach(var a in besitz)if(a!=null&&a.slot==i)teilHoechst[i]=Max(teilHoechst[i],Clamp(a.Teilestufe,0,Spirale.HoechstStufe));
   }
 }
}
public partial class Fahrt {
 public const string Schmiedestaub="Schmiedestaub",Flutstahl="Flutstahl",Glockenkern="Glockenkern";
 void TeileMerken(){for(int i=0;i<6;i++){var a=s.Getragen(i);if(a!=null&&a.Teilestufe>s.teilHoechst[i])s.teilHoechst[i]=Min(a.Teilestufe,Spirale.HoechstStufe);}}
 // Wer deutlich hinter der eigenen Stufe liegt, holt billiger auf. Gemessen an den Höchststufen, die nie fallen:
 // Ablegen oder Zerlegen verbilligt also nichts.
 public bool ImRueckstand{get{int n=0;for(int i=0;i<6;i++)n+=Min(Spirale.WeltStufe,s.teilHoechst[i]);return s.level-n/6f>=Spirale.Rueckstand;}}
 public int StaubAus(Fund a){if(a.start>0)return 0;int n=Spirale.StaubJeRang[a.rank];return ImRueckstand?Max(1,2*n):n;}
 public int SplitterAus(Fund a){if(a.start>0)return 0;int auf=a.up*3,grund=a.Splitter-auf;return (s.level>=Spirale.WeltStufe?Max(1,grund/Spirale.SplitterTeiler):grund)+auf;}
 public int HebeGrenze=>s.level>=Spirale.WeltStufe?Spirale.HoechstStufe:s.level;
 public bool HebeKosten(Fund a,out int staub,out int stahl,out int kern){
   staub=stahl=kern=0;if(a==null||a.Teilestufe>=HebeGrenze)return false;
   int ziel=a.Teilestufe+1;
   if(ziel<=Spirale.WeltStufe)staub=ImRueckstand?1:Spirale.StaubGrund+ziel/Spirale.StaubTeiler;
   else{
     staub=Spirale.StaubOben;
     // Eine an diesem Platz schon einmal erreichte Stufe kostet nur noch Staub.
     if(ziel>s.teilHoechst[a.slot]){stahl=Spirale.StahlStufen[ziel-21];kern=Spirale.KernStufen[ziel-21];}
   }
   return true;
 }
 bool AmAmboss(out string grund){
   grund=null;
   if(!(Daheim||Siedlungen.WerkstattNah(this)))grund="Nur in der Zuflucht oder an einer Werkstatt.";
   else if(probe||k.gefahr>0||p.hp<=0)grund="Erst die Gefahr beenden.";
   return grund==null;
 }
 static string Fehlt(int n,string was)=>(n==1?"Es fehlt ":"Es fehlen ")+n+" "+was+".";
 public bool HebeGrund(Fund a,out string grund){
   if(a==null||s.Finde(a.id)!=a){grund="Kein Stück gewählt.";return false;}
   if(!HebeKosten(a,out int staub,out int stahl,out int kern)){grund=a.Teilestufe>=Spirale.HoechstStufe?"Höchste Stufe erreicht.":"Erst ab deiner Stufe "+(a.Teilestufe+1)+" weiter hebbar.";return false;}
   if(!AmAmboss(out grund))return false;
   grund=s.schmiedestaub<staub?Fehlt(staub-s.schmiedestaub,Schmiedestaub):s.flutstahl<stahl?Fehlt(stahl-s.flutstahl,Flutstahl):s.glockenkern<kern?Fehlt(kern-s.glockenkern,Glockenkern):null;
   if(grund!=null)return false;
   grund="Alles liegt bereit. Das Stück kann nicht misslingen.";return true;
 }
 public bool Nachschmieden(Fund a){
   if(!HebeGrund(a,out _)||!HebeKosten(a,out int staub,out int stahl,out int kern))return false;
   s.schmiedestaub-=staub;s.flutstahl-=stahl;s.glockenkern-=kern;a.gehoben++;
   if(a.mindestStufe>0)a.mindestStufe=Min(Spirale.WeltStufe,a.Teilestufe);
   s.teilHoechst[a.slot]=Max(s.teilHoechst[a.slot],a.Teilestufe);
   Werte();Anstoss("craft",p.ort,id:a.id);return true;
 }
 // ---- Werkstoffe aus Handwerk. art 0: Eisen zu Staub, 1: Flutstahl, 2: Glockenkern
 public int EigenesEisen=>KBuch==null?0:KBuch.Frei(Spieler,"eisen");
 // Von den drei seltenen Jagdstoffen der, von dem am meisten da ist
 int SeltenerJagdstoff{get{int b=1;for(int i=3;i<6;i+=2)if(s.vorrat[i]>s.vorrat[b])b=i;return b;}}
 public int WerkLohn(int art)=>art==1&&Berufsstufe("held","schmied")<Spirale.StahlBeruf?Spirale.StahlLohn:art==2&&Berufsstufe("held","schmied")<Spirale.KernBeruf?Spirale.KernLohn:0;
 public int WerkMenge(int art)=>art==0?Spirale.StaubJeEisen:art==1&&Berufsstufe("held","schmied")>=Spirale.StahlMeister?2:1;
 public string WerkBedarf(int art)=>(art==0?"1 Eisen":art==1?Spirale.StahlEisen+" Eisen, "+Spirale.StahlJagd+" "+Jagdstoffe[SeltenerJagdstoff]+", "+Spirale.StahlSplitter+" Splitter"
   :Spirale.KernStahl+" Flutstahl, je "+Spirale.KernJagd+" "+Jagdstoffe[1]+", "+Jagdstoffe[3]+" und "+Jagdstoffe[5]+", "+Spirale.KernSplitter+" Splitter")+(WerkLohn(art)>0?", "+WerkLohn(art)+" Münzen Lohn":"");
 public bool WerkGrund(int art,out string grund){
   if(art<0||art>2){grund="Unbekanntes Werkstück.";return false;}
   if(!AmAmboss(out grund))return false;
   int eisen=art==0?1:art==1?Spirale.StahlEisen:0,splitter=art==1?Spirale.StahlSplitter:art==2?Spirale.KernSplitter:0,lohn=WerkLohn(art);
   if(EigenesEisen<eisen)grund="Es fehlt Eisen (Schmelzhütte oder Dorfschmied).";
   else if(art==1&&s.vorrat[SeltenerJagdstoff]<Spirale.StahlJagd)grund="Es fehlt seltener Jagdstoff (Boss oder Elite).";
   else if(art==2&&s.flutstahl<Spirale.KernStahl)grund=Fehlt(Spirale.KernStahl-s.flutstahl,Flutstahl);
   else if(s.splitter<splitter)grund="Es fehlen "+(splitter-s.splitter)+" Splitter.";
   else if(lohn>0&&KBuch?.Akt(KettenRegel.Schmiedehof)==null)grund="Ohne Dorfschmied brauchst du selbst Schmied Stufe "+(art==1?Spirale.StahlBeruf:Spirale.KernBeruf)+".";
   else if(lohn>0&&Markt.muenzen<lohn)grund="Der Schmied verlangt "+lohn+" Münzen.";
   else if(s.berufsfolge==int.MaxValue)grund="Keine freie Herstellungsnummer.";
   if(grund==null&&art==2)for(int i=1;i<6;i+=2)if(s.vorrat[i]<Spirale.KernJagd)grund="Es fehlt "+Jagdstoffe[i]+".";
   if(grund!=null)return false;
   grund="Alles liegt bereit.";return true;
 }
 public bool Werkstoff(int art){
   if(!WerkGrund(art,out _))return false;
   int lohn=WerkLohn(art),menge=WerkMenge(art),eisen=art==0?1:art==1?Spirale.StahlEisen:0;
   // Alles ist geprüft. Der Lohn geht als Einziges noch durch eine Prüfung im Wirtschaftsbuch, deshalb zuerst.
   if(lohn>0&&!KBuch.SpielEinzahlung(KettenRegel.Schmiedehof,lohn,ref Markt.muenzen))return Sage("Der Schmied nimmt gerade keinen Auftrag an.");
   if(eisen>0&&!KBuch.Verbrauchen(Spieler,"eisen",eisen))return false;
   if(art==0)s.schmiedestaub+=menge;
   else if(art==1){s.vorrat[SeltenerJagdstoff]-=Spirale.StahlJagd;s.splitter-=Spirale.StahlSplitter;s.flutstahl+=menge;}
   else{for(int i=1;i<6;i+=2)s.vorrat[i]-=Spirale.KernJagd;s.splitter-=Spirale.KernSplitter;s.flutstahl-=Spirale.KernStahl;s.glockenkern+=menge;}
   if(art>0&&lohn==0)BerufLernenEinmal("held","schmied",10,BerufVorgangReservieren());
   geaendert=true;Anstoss("craft",p.ort);return true;
 }
 // ---- Lohn. Bosse der Welt geben Flutstahl erst auf der Höchststufe, vorher ist er nutzlos.
 // Der Wächter der Mühle zählt nicht dazu: Sein Flutstahl liegt einmal je Spieltag in der Truhe (VerliesLohn).
 void BossWerkstoff(){if(!g.Muehle&&s.level>=Spirale.WeltStufe)s.flutstahl+=Spirale.BossStahl;}
 // Für Verliese (grad 0 normal, 1 heroisch, 2 Herausforderung) und Raid: ein Fund mit Vorsprung und Werkstoffe.
 // Der Aufrufer sorgt dafür, dass jeder Sieg nur einmal gebucht wird.
 public Fund VerliesLohn(int grad){
   grad=Clamp(grad,0,2);if(s.level>=Spirale.WeltStufe)s.flutstahl+=Spirale.VerliesStahl[grad];
   return MitVorsprung(Wuerfle(-1,s.Wurf()*100<Spirale.VerliesLegende[grad]?4:3),Spirale.VerliesHub[grad]);
 }
 public Fund RaidLohn(){
   if(s.level>=Spirale.WeltStufe){s.flutstahl+=Spirale.RaidStahl;s.glockenkern+=Spirale.RaidKern;}
   return MitVorsprung(Wuerfle(-1,4),Spirale.RaidHub);
 }
 Fund MitVorsprung(Fund a,int hub){if(s.level>=Spirale.WeltStufe)a.gehoben=Min(hub,Spirale.HoechstStufe-a.level);geaendert=true;return a;}
}
}
