using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Schäden am Gerät eines Betriebs: Boot, Netz, Haspel, Blasebalg. Sie nutzen sich durch Arbeit und Sturm ab, fallen aus und
// werden mit gekauftem Material gerichtet, vom Betroffenen selbst oder vom Spieler. Die Mühle hat ihren Schaden im Wirtschaftsbuch.
// Es gibt immer einen Ausweg: Ist drei Tage lang kein Material zu bekommen, wird notdürftig geflickt.
public sealed class Betriebsgeraet {
 public string name,schaden,material,beruf;public int platz,menge;public float arbeit; // Verschleiß je Arbeitsgang
}
public partial class Fahrt {
 public const int GeraetBoot=0,GeraetNetz=1,GeraetHaspel=2,GeraetBalg=3,GeraetBeute=4;const int GeraetNotTakt=72;const float GeraetStunden=3;public const int GeraetLohn=10;
 public static readonly Betriebsgeraet[] Geraete={
  new Betriebsgeraet{name="Boot",schaden="Das Boot ist leck",material="holz",menge=3,platz=6,arbeit=.02f,beruf="bootsbauer"},
  new Betriebsgeraet{name="Netz",schaden="Das Netz ist gerissen",material="hanf",menge=1,platz=6,arbeit=.025f,beruf="netzmacher"},
  new Betriebsgeraet{name="Haspel",schaden="Die Haspel ist gebrochen",material="holz",menge=2,platz=2,arbeit=.02f,beruf="grubenbauer"},
  new Betriebsgeraet{name="Blasebalg",schaden="Der Blasebalg ist gerissen",material="holz",menge=2,platz=3,arbeit=.06f,beruf="schmelzer"},
  new Betriebsgeraet{name="Klotzbeute",schaden="Eine Klotzbeute ist geborsten",material="holz",menge=2,platz=7,arbeit=.03f,beruf="imker"}};
 // Alte Spielstände haben noch keine Geräte: alles ist heil, aber nicht neu, damit nicht alles am selben Tag bricht.
 void KetteGeraeteAnlegen(){if(Dorfkette==null)return;int n=Geraete.Length;if(dkette.geraete!=null&&dkette.geraete.Length==n&&dkette.geraetSeit!=null&&dkette.geraetSeit.Length==n)return;var alt=dkette.geraete;var seit=dkette.geraetSeit;dkette.geraete=new[]{.9f,.7f,.8f,.6f,.85f};dkette.geraetSeit=new int[n];if(alt!=null&&seit!=null&&alt.Length==seit.Length)for(int i=0;i<alt.Length&&i<n;i++){dkette.geraete[i]=alt[i];dkette.geraetSeit[i]=seit[i];}}
 public bool KetteDefekt(int g0)=>Dorfkette!=null&&dkette.geraete!=null&&g0<dkette.geraete.Length&&dkette.geraete[g0]<=0&&!KetteFehlt(Geraete[g0].platz);
 public int KetteDefektAm(int platz){for(int i=0;i<Geraete.Length;i++)if(Geraete[i].platz==platz&&KetteDefekt(i))return i;return -1;}
 public void KetteVerschleiss(int g0,float menge){
  if(Dorfkette==null||menge<=0)return;KetteGeraeteAnlegen();if(dkette.geraete[g0]<=0)return;dkette.geraete[g0]=Mathf.Max(0,dkette.geraete[g0]-menge);
  if(dkette.geraete[g0]<=0){dkette.geraetSeit[g0]=KBuch.Takt;KetteMelde(Geraete[g0].schaden+". "+KetteName(KettenRegel.Personen[Geraete[g0].platz])+" muss es erst richten.");geaendert=true;}
 }
 // Einmal je Buchstunde: Sturm reißt am Boot und am Netz.
 void KetteGeraeteWetter(Vector4 wetter){float sturm=Mathf.Clamp01(Mathf.Max(wetter.z,(wetter.w-9)/8));if(sturm>.1f){KetteVerschleiss(GeraetBoot,.03f*sturm);KetteVerschleiss(GeraetNetz,.02f*sturm);}}
 static string GeraetQuelle(string ware)=>ware=="hanf"?KettenRegel.Ackerhof:KettenRegel.Forst;
 // true: die Person kümmert sich um den Schaden oder wartet darauf. Der Fischer angelt solange mit der Rute weiter.
 bool KetteSchadenGang(KettenPerson a){
  int i=KetteDefektAm(a.platz);if(i<0)return false;var x=Geraete[i];var w=KBuch;bool not=w.Takt-dkette.geraetSeit[i]>=GeraetNotTakt;int hat=w.Frei(a.betrieb,x.material);
  if(hat>=x.menge||not){if(!KetteStart(a,KettenTat.Richten,dkette.Stand(a.platz),x.schaden+(hat>=x.menge?", er repariert":", er flickt es notdürftig")))return a.platz!=6;a.rezept="geraet"+i;a.dauer=GeraetStunden*(hat>=x.menge?1:2);return true;}
  string quelle=GeraetQuelle(x.material);int fehlt=x.menge-hat,preis=w.Werkpreis(x.material)*fehlt;
  if(w.Frei(quelle,x.material)>=fehlt&&(w.Geld(a.betrieb)>=preis||KetteDorfZahlt(a.betrieb,preis))&&KetteStart(a,KettenTat.MaterialHolen,KetteLadeort(quelle),x.schaden+", holt "+fehlt+" "+KetteWort(x.material))){a.rezept="geraet"+i;a.ziel=quelle;return true;}
  a.grund=x.schaden+", es fehlt "+KetteWort(x.material);if(a.platz==6)return false;a.warte=4;return true;
 }
 void KetteMaterialGeholt(KettenPerson a){
  int i=KetteDefektAm(a.platz);string quelle=a.ziel;a.rezept="";if(i>=0){var x=Geraete[i];int fehlt=x.menge-KBuch.Frei(a.betrieb,x.material);if(fehlt>0)KBuch.Direktkauf(a.betrieb,quelle,x.material,fehlt,KBuch.Werkpreis(x.material));}
  KetteZurueck(a,"Bringt Material für die Reparatur");
 }
 void KetteGerichtet(KettenPerson a){
  int i=KetteDefektAm(a.platz);a.rezept="";if(i<0){KetteFrei(a,.5f,"");return;}var x=Geraete[i];bool gut=KBuch.Verbrauchen(a.betrieb,x.material,x.menge);
  dkette.geraete[i]=gut?1:.35f;BerufLernen(a.id,x.beruf,1);KetteMelde(KetteName(a.id)+(gut?" hat repariert: "+x.name+", "+x.menge+" "+KetteWort(x.material)+" verbraucht.":" hat notdürftig geflickt: "+x.name+"."));KetteFrei(a,.5f,"");
 }
 // Der Spieler richtet mit eigenem Material oder dem des Betriebs und bekommt Lohn aus der Betriebskasse.
 string KetteRichtKonto(int i){var x=Geraete[i];return KBuch.Frei(Spieler,x.material)>=x.menge?Spieler:KBuch.Frei(KettenRegel.Betriebe[x.platz],x.material)>=x.menge?KettenRegel.Betriebe[x.platz]:null;}
 bool KetteSpielerRichtet(int platz){
  int i=KetteDefektAm(platz);if(i<0)return false;var x=Geraete[i];string konto=KetteRichtKonto(i);if(konto==null||!KBuch.Verbrauchen(konto,x.material,x.menge))return false;
  dkette.geraete[i]=1;string kasse=KettenRegel.Betriebe[platz];if(KBuch.Geld(kasse)<GeraetLohn)KetteDorfZahlt(kasse,GeraetLohn);int lohn=Mathf.Min(GeraetLohn,KBuch.Geld(kasse));
  // An den Spieler zahlt das Wirtschaftsbuch nur vom Treuhandkonto aus, nie direkt aus einer Betriebskasse.
  if(lohn>0&&(!KetteTreuhand()||!KBuch.Uebertragen(kasse,Treuhand,"",0,lohn)))lohn=0;if(lohn>0&&!KBuch.SpielAuszahlung(Treuhand,lohn,ref Markt.muenzen)){KBuch.Uebertragen(Treuhand,kasse,"",0,lohn);lohn=0;}
  KetteMelde("Du hast repariert: "+x.name+(lohn>0?". Lohn "+lohn+" Münzen.":"."));return true;
 }
 // Das Boot am Wehrbecken gehört zur Dorffischerei: ein Zustand, ein Fischbestand, ein Lager.
 void FischAusKette(){if(fischBoot==null||Dorfkette==null||dkette.geraete==null||dkette.geraete.Length!=Geraete.Length)return;var z=fischBoot.Zustand.ausruestung;if(z==null)return;z.bootZustand=dkette.geraete[GeraetBoot];z.netzZustand=Mathf.Max(.06f,dkette.geraete[GeraetNetz]);}
 // Der Bootsgeselle liefert an die Dorffischerei. false: es gibt keine, dann gilt der alte Weg.
 bool FischAnsDorf(int menge){if(Dorfkette==null||KetteFehlt(6)||!KBuch.Fund(KettenRegel.Fischerei,"fisch",menge,"Fang vom Boot"))return false;return true;}
 // Was im Becken nachwächst, zieht auch wieder an die Fangstellen: aus demselben Bestand, ein Fisch zählt nur einmal.
 void FischNachwuchs(){var d=s.fischdienst;if(d==null||!d.bereit||d.fangBestand==null||d.fangAnfang==null)return;for(int i=0;i<d.fangBestand.Length&&i<d.fangAnfang.Length;i++)while(dkette.fische>70&&d.fangBestand[i]<Mathf.Min(d.fangAnfang[i],6)){d.fangBestand[i]++;dkette.fische--;}}
}
}
