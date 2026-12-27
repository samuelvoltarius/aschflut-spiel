using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Mäuse im Vorrat (O105): Wo keine Katze lebt, wächst über Tage der Befall und frisst Korn und Mehl. Daraus folgen Knappheit, Preis und ein Aushang.
// Die Regel hält nur fest, ob ein Ort eine Katze hat. Das Tier selbst zeichnet die Tierwelt aus KatzeDa, KatzenOrt und KatzeNummer.
[Serializable] public sealed class MausStand {
 public bool katze=true;public int nummer=1,lohn,seit=-1; // nummer steigt mit jeder neuen Katze; seit: Buchstunde des Aushangs, -1 ohne
 public float befall,rest; // rest: angefressene Teilmenge
}
public static class MausRegel {
 public const int Orte=3,NpcStunden=48,NotStunden=96,Lohn=10;
 public const float Wachsen=1/96f,Sinken=1/30f,Leer=1/72f,Aushang=.35f,SturmFort=.004f;
 public static float Frass=.01f,Fort=1/(14f*24);public static int Salz; // nur Messreihen ändern sie
 public static readonly string[] Namen={"Kornspeicher","Mühle","Backhaus"},Wo={"im Kornspeicher","in der Mühle","im Backhaus"};
 public static bool Gueltig(List<MausStand> l){
  if(l==null||l.Count==0)return true;if(l.Count!=Orte)return false; // alte Stände haben noch keine Einträge
  foreach(var m in l)if(m==null||!KettenRegel.Zahl(m.befall,0,1)||!KettenRegel.Zahl(m.rest,0,10)||m.lohn<0||m.lohn>1000||m.nummer<1||m.seit<-1)return false;return true;
 }
}
public partial class Fahrt {
 public const int KatzenOrte=MausRegel.Orte;
 static readonly string[] mausKonto={KettenRegel.Ackerhof,Muehle,Baecker};
 [NonSerialized] public int MausVersuch; // nur Proben: 1 keine Mäuse, 2 nie wieder eine Katze
 // Alte Spielstände beginnen mit einer Katze an jedem Ort.
 List<MausStand> KetteMaeuse(){if(Dorfkette==null)return null;var l=dkette.maeuse??=new List<MausStand>();while(l.Count<KatzenOrte)l.Add(new MausStand());return l;}
 MausStand Maus(int ort)=>ort<0||ort>=KatzenOrte?null:KetteMaeuse()?[ort];
 bool MausOrtDa(int i)=>Dorfkette!=null&&(i==0?!KetteFehlt(KettenRegel.Acker):KBuch?.Akt(mausKonto[i])!=null);

 // ---- Abfrage für die Tierwelt
 public bool KatzeDa(int ort)=>MausOrtDa(ort)&&Maus(ort).katze;
 public int KatzeNummer(int ort)=>Maus(ort)?.nummer??0;
 public float MausBefall(int ort)=>Maus(ort)?.befall??0;
 public bool MausAushang(int ort)=>Maus(ort)?.seit>=0;
 public int MausLohn(int ort)=>Maus(ort)?.lohn??0;
 public Vector2 KatzenOrt(int ort)=>ort>=0&&ort<KatzenOrte&&MausOrtDa(ort)?KetteLadeort(mausKonto[ort]):Vector2.zero;
 public bool KatzeKommt(int ort,bool vomSpieler){
  var m=Maus(ort);if(m==null||m.katze||!MausOrtDa(ort))return false;m.katze=true;m.nummer++;
  int lohn=MausSchluss(m,vomSpieler?Spieler:null,ort);KetteMelde("Eine Katze lebt jetzt "+MausRegel.Wo[ort]+"."+(lohn>0?" Lohn "+lohn+" Münzen.":""));if(vomSpieler)AuftragEP();geaendert=true;return true;
 }
 public bool KatzeFort(int ort,string grund){
  var m=Maus(ort);if(m==null||!m.katze||!MausOrtDa(ort))return false;m.katze=false;KetteMelde("Die Katze "+MausRegel.Wo[ort]+" ist fort. "+grund);geaendert=true;return true;
 }

 // ---- Einmal je Buchstunde
 void KetteMausTakt(Vector4 wetter){
  if(MausVersuch==1)return;var l=KetteMaeuse();var w=KBuch;
  for(int i=0;i<KatzenOrte;i++){
   if(!MausOrtDa(i))continue;var m=l[i];
   if(m.katze){
    bool sturm=wetter.w>13||wetter.z>.75f;if(MausVersuch==2||KetteLos(w.Takt,41+i+MausRegel.Salz)<MausRegel.Fort+(sturm?MausRegel.SturmFort:0))KatzeFort(i,sturm?"Der Sturm hat sie verscheucht.":"Sie ist von ihrem Streifzug nicht zurückgekommen.");
   }
   MausFrei(i,out int korn,out int mehl);int frei=korn+mehl;
   m.befall=Mathf.Clamp01(m.befall+(m.katze?-MausRegel.Sinken:frei>0?MausRegel.Wachsen:-MausRegel.Leer));
   m.rest=Mathf.Min(5,m.rest+m.befall*MausRegel.Frass*frei);
   if(m.rest>=1&&frei>0){m.rest--;bool k0=korn>=mehl;if(w.Verlieren(mausKonto[i],k0?"getreide":"mehl",1,"Mäuse "+MausRegel.Wo[i]+".")>0){if(k0)dkette.mausKorn++;else dkette.mausMehl++;}}
   if(m.seit<0){if(!m.katze&&m.befall>=MausRegel.Aushang)MausAushaengen(m,i);continue;}
   if(m.katze){MausSchluss(m,null,i);continue;}
   // Hat bis dahin niemand geholfen, holt jemand aus dem Haushalt eine Katze. Ohne Lohn dauert es, bis eine von selbst zuläuft.
   if(MausVersuch!=2&&w.Takt-m.seit>=(m.lohn>0?MausRegel.NpcStunden:MausRegel.NotStunden)){bool bezahlt=m.lohn>0;m.katze=true;m.nummer++;MausSchluss(m,KettenRegel.Haushalt,i);KetteMelde((bezahlt?"Jemand aus dem Haushalt hat eine Katze besorgt. Sie lebt jetzt ":"Eine Streunerin ist zugelaufen. Sie lebt jetzt ")+MausRegel.Wo[i]+".");}
  }
 }
 // Was Mäuse erreichen. Saatkorn und der Bedarf für den nächsten Arbeitsgang stehen in dichten Truhen: daran verhungert niemand.
 void MausFrei(int i,out int korn,out int mehl){
  var w=KBuch;string a=mausKonto[i];
  korn=i==2?0:Mathf.Max(0,w.Frei(a,"getreide")-(i==0?Mathf.Max(0,KettenRegel.Saatreserve-w.Frei(a,"saatgut")):3));mehl=i==0?0:Mathf.Max(0,w.Frei(a,"mehl")-2);
 }
 void MausAushaengen(MausStand m,int i){
  var w=KBuch;m.seit=w.Takt;m.lohn=0;
  if(KetteTreuhand())foreach(var q in new[]{mausKonto[i],KettenRegel.Wache})if(w.Geld(q)>=MausRegel.Lohn+40&&w.Uebertragen(q,Treuhand,"",0,MausRegel.Lohn)){m.lohn=MausRegel.Lohn;break;}
  KetteMelde("Mäuse "+MausRegel.Wo[i]+"! Korn und Mehl verderben. Katze gesucht.");
 }
 // Schließt den Aushang. Der hinterlegte Lohn geht an wer geholfen hat, sonst an den Betrieb zurück.
 int MausSchluss(MausStand m,string wer,int i){
  int lohn=m.lohn;m.lohn=0;m.seit=-1;if(lohn==0)return 0;var w=KBuch;
  if(wer==Spieler){if(!w.SpielAuszahlung(Treuhand,lohn,ref Markt.muenzen))throw new InvalidOperationException("Hinterlegter Lohn fehlt");return lohn;}
  if(!w.Uebertragen(Treuhand,wer??mausKonto[i],"",0,lohn))throw new InvalidOperationException("Hinterlegter Lohn fehlt");return lohn;
 }

 // ---- Der Spieler stellt Fallen: Der Befall ist weg und der Lohn verdient, ohne Katze kommen die Mäuse aber wieder.
 public int MausNahe(){if(Dorfkette==null||!g.Bruch)return -1;for(int i=0;i<KatzenOrte;i++)if(MausAushang(i)&&(p.ort-KatzenOrt(i)).sqrMagnitude<9)return i;return -1;}
 public bool MausFallen(int ort){
  var m=Maus(ort);if(m==null||m.seit<0||MausNahe()!=ort||k.gefahr>0||p.hp<=0)return KetteNein("Hier ist nichts zu tun.");
  if(!KBuch.Verbrauchen(Spieler,"holz",1))return KetteNein("Für die Fallen brauchst du 1 Holz.");
  m.befall=0;m.rest=0;int lohn=MausSchluss(m,Spieler,ort);AuftragEP();KetteMelde("Du hast Fallen gestellt, die Mäuse "+MausRegel.Wo[ort]+" sind fort."+(lohn>0?" Lohn "+lohn+" Münzen.":"")+" Eine Katze fehlt noch.");geaendert=true;return true;
 }
 string MausPreisgrund(string ware){
  if(MausVersuch==1)return "";for(int i=0;i<KatzenOrte;i++)if(MausOrtDa(i)&&MausBefall(i)>=MausRegel.Aushang&&(ware!="getreide"||i<2))return "Mäuse "+MausRegel.Wo[i]+" fressen am Vorrat.";return "";
 }
 void MausAuftragszeilen(List<AuftragsZeile> l){
  for(int i=0;i<KatzenOrte;i++)if(MausAushang(i)){var m=Maus(i);
   l.Add(Zeile(new AuftragsZeile{id="maeuse."+i,art=Auftragsart.Beruf,titel="Mäuse "+MausRegel.Wo[i]+", Katze gesucht",geber=MausRegel.Namen[i],voraussetzung="Dort lebt keine Katze mehr.",stand=1,ort=KatzenOrt(i),naechstes="Stell mit 1 Holz Fallen auf. Sonst besorgt jemand aus dem Dorf eine Katze.",lohn=m.lohn>0?m.lohn+" Münzen, schon hinterlegt":"Erfahrung, das Dorf hat gerade kein Geld",empfaenger="Du, sobald die Mäuse fort sind",alternativen="Abwarten, aber bis dahin verderben Korn und Mehl."},new[]{"Mäuse vertreiben"},new[]{false},null,""));}
 }
}
public partial class Ablauf {
 void MaeuseHinweis(){
  int i=fahrt.MausNahe();if(i<0)return;int lohn=fahrt.MausLohn(i);
  if(Handlung("Mausefallen stellen · 1 Holz"+(lohn>0?" · Lohn "+lohn:""))){if(fahrt.MausFallen(i)){Melde("Die Mäuse sind fort. Eine Katze fehlt noch.");Speichern();}else Melde(fahrt.KetteSpielerGrund);}
 }
}
}
