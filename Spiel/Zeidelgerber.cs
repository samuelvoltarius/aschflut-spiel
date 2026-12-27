using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Imker und Gerber der Dorfkette (O41). Der Imker schneidet Honig und Wachs aus drei Klotzbeuten; die Tracht wächst nur bei mildem,
// trockenem Wetter und nie im Winter, und ein Winterfutter bleibt immer im Stock. Der Gerber holt Häute und Rinde beim Holzfäller und
// macht daraus Leder. Honig ist auch Notvorrat für alle, Wachs brennt als Grubenlicht, Leder geht an den Schneider und in Schuhe.
// Ältere Spielstände bekommen beide beim nächsten Besuch im Dorf nachträglich.
public static class ZeidelRegel {
 public const float WabenStart=8,WabenMax=26,Winterfutter=6,JeStunde=.13f,Zeideln=3,Sammeln=3,LichtStunden=24;
 public const int Honig=2,Wachs=1,SchuhTage=14,RindeMax=8,RindeJeBaum=2,HautMax=3,LederRest=2;
 public const int Knapp=14; // so viel Essen im ganzen Dorf gilt als knapp. Mit 9 hungert das verregnete Dorf 12 statt 8 Tage (wirt-238)
 public const float Schlingen=.5f; // mit Gerber lohnen sich mehr Schlingen am Waldrand als die 0,25 für den Schneider allein
 public static float Zeit(Jahreszeit z)=>z==Jahreszeit.Winter?0:z==Jahreszeit.Sommer?1:z==Jahreszeit.Herbst?.4f:.8f;
 public static bool Flugwetter(Vector4 w)=>w.x<.25f&&w.y>8&&w.w<9&&w.z<.4f;
}
public static class Kettennachzug {
 // Stände von vor O41 haben sieben Plätze. Die neuen bleiben leer (Ort 0, 0 heißt: fehlt), bis das Dorf sie einrichtet.
 public static void Auffuellen(KettenStand k){
  if(k?.leute==null||k.leute.Count!=7||k.px?.Length!=7||k.pz?.Length!=7||k.sx?.Length!=7||k.sz?.Length!=7)return;
  Array.Resize(ref k.px,KettenRegel.Anzahl);Array.Resize(ref k.pz,KettenRegel.Anzahl);Array.Resize(ref k.sx,KettenRegel.Anzahl);Array.Resize(ref k.sz,KettenRegel.Anzahl);
  for(int i=7;i<KettenRegel.Anzahl;i++)k.leute.Add(Person(i));
 }
 public static KettenPerson Person(int i)=>new KettenPerson{id=KettenRegel.Personen[i],betrieb=KettenRegel.Betriebe[i],beruf=KettenRegel.Berufe[i],platz=i,warte=1+i};
}
public partial class Fahrt {
 // ------------------------------------------------ Nachzug: eigene Platzsuche nach dem Einrichten
 int nachzugPlatz=KettenRegel.Imker,nachzugRing,nachzugLauf,nachzugTeil;float nachzugWarte;Vector2 nachzugStart,nachzugOrt,nachzugStand;bool nachzugLaeuft;List<Vector2> nachzugTore;
 [NonSerialized] public int KetteNachzugVersuche; // so oft ging die Suche ohne Ergebnis zu Ende
 public bool KetteNachzugOffen=>Dorfkette!=null&&(KetteFehlt(KettenRegel.Imker)||KetteFehlt(KettenRegel.Gerber));
 // Was neben dem Kreis des Platzes noch im Weg steht: Verschiebung quer und zum Arbeitenden, Halbmesser. Gleich dem Modell in Kettenansicht.
 internal static readonly Vector3[][] NachzugSeiten={new[]{new Vector3(-.85f,1.0f,.6f),new Vector3(.85f,1.0f,.6f),new Vector3(1.6f,1.45f,.35f)},new[]{new Vector3(-1.5f,1.1f,.45f),new Vector3(1.5f,1.1f,.45f),new Vector3(0,.95f,.7f)}};
 IEnumerable<(Vector2 ort,float r)> KetteSeiten(int i,Vector2 platz,Vector2 stand){
  if(i<KettenRegel.Imker)yield break;var zu=(stand-platz).normalized;var quer=new Vector2(-zu.y,zu.x);foreach(var x in NachzugSeiten[i-KettenRegel.Imker])yield return (platz+quer*x.x+zu*x.y,x.z);
 }
 void KetteNachzug(float dt){
  if(!KetteSzene||!KetteNachzugOffen||(KetteVersuch&4)!=0||k.gefahr>0||Schmied==null||(nachzugWarte-=dt)>0)return;
  int i=nachzugPlatz;if(!KetteFehlt(i)){nachzugPlatz=i==KettenRegel.Imker?KettenRegel.Gerber:KettenRegel.Imker;nachzugLaeuft=false;nachzugTore=null;return;}
  if(nachzugTore!=null){KetteAnkunft(i);return;}
  if(!nachzugLaeuft){nachzugStart=g.Nahe(MarktPosition(0),.38f,Offen,MarktPosition(0),22);ketteStart=nachzugStart;nachzugRing=nachzugLauf=nachzugTeil=0;Array.Clear(ketteNein,0,10);nachzugLaeuft=true;return;}
  float radius=(i==KettenRegel.Imker?18:16)+nachzugRing*3;
  if(radius>85){nachzugRing=nachzugTeil=0;if(++nachzugLauf<2)return;
   KetteNachzugVersuche++;nachzugLaeuft=false;nachzugWarte=120;Ablauf.Log("Dorfkette: kein Platz für "+KettenRegel.Ortsname[i]+", Ablehnungen "+string.Join("/",ketteNein));nachzugPlatz=i==KettenRegel.Imker?KettenRegel.Gerber:KettenRegel.Imker;return;}
  int teile=Mathf.CeilToInt(radius*1.3f);
  for(int stueck=0;nachzugTeil<teile;stueck++){
   if(stueck==12&&!DorfSucheAmStueck)return;var q=nachzugStart+Richtung((nachzugTeil+++.37f*nachzugRing)*2*Mathf.PI/teile)*radius;int nein=KetteGelaende(i,q,nachzugLauf==0);if(nein>0){ketteNein[nein]++;continue;}
   if(!KetteStandplatz(i,q,out var stand)){ketteNein[0]++;continue;}
   bool frei=true;foreach(var x in KetteSeiten(i,q,stand))frei&=g.Frei(x.ort,x.r,Offen,true)&&(g.strasse==null||!g.strasse.Fahrbahn(x.ort,x.r+.6f));if(!frei||TierWohntBei(q,stand)){ketteNein[1]++;continue;}
   int da=DorfPfadStand(nachzugStart,stand,new List<Vector2>());if(da<0){nachzugTeil--;return;}if(da==0){ketteNein[0]++;return;}
   nachzugOrt=q;nachzugStand=stand;nachzugTore=KetteTore(stand);return;}
  nachzugTeil=0;nachzugRing++;
 }
 // Wer zuzieht, kommt draußen auf dem Fahrweg an und geht von dort an seinen Platz. Dem Spieler erscheint niemand vor der Nase.
 List<Vector2> KetteTore(Vector2 stand){
  var l=new List<Vector2>();var markt=MarktPosition(0);if(g.strasse==null)return l;
  for(int ring=0;ring<4;ring++)for(int j=0;j<48;j++){var q=markt+Richtung(j*Mathf.PI/24)*(36-4*ring);if(g.strasse.Fahrbahn(q,.6f)&&BotPunkt(q)&&(q-stand).sqrMagnitude>225&&(q-p.ort).sqrMagnitude>225)l.Add(q);}
  l.Sort((a,b)=>(a-stand).sqrMagnitude.CompareTo((b-stand).sqrMagnitude));if(l.Count>8)l.RemoveRange(8,l.Count-8);return l;
 }
 // Je Bild ein Schritt der Wegsuche. Führt vom Fahrweg nichts hin, kommt die Person vom Markt; dieser Weg ist schon geprüft.
 void KetteAnkunft(int i){
  var von=nachzugStart;
  while(nachzugTore.Count>0){var q=nachzugTore[0];if(DorfBesetzt(q,1,null)||KarrenTiefe(q,.6f)>0){nachzugTore.RemoveAt(0);continue;}int da=DorfPfadStand(q,nachzugStand,new List<Vector2>());if(da<0)return;if(da==0){nachzugTore.RemoveAt(0);return;}von=q;break;}
  nachzugTore=null;nachzugLaeuft=false;KetteZuzug(i,nachzugOrt,nachzugStand,von);
 }
 // Wo ein Rabe oder Hase frisst, schläft oder trinkt, baut niemand: Das Tier bliebe sonst mitten in der Werkstatt sitzen.
 bool TierWohntBei(Vector2 platz,Vector2 stand){
  if(Kleintiere!=null)foreach(var t in Kleintiere.tiere){
   if(t.art==2)continue;foreach(var p in new[]{t.ort,t.heim,t.futter,t.hatSchutz?t.schutz:t.heim,t.hatWasser?t.wasser:t.heim})if((p-platz).sqrMagnitude<3.2f*3.2f||(p-stand).sqrMagnitude<2f*2f)return true;
  }
  return false;
 }
 void KetteZuzug(int i,Vector2 q,Vector2 stand,Vector2 von){
  var w=KBuch;string b=KettenRegel.Betriebe[i];
  if(w.Akt(b)==null&&!w.Zuziehen(b,KettenRegel.Betriebsart[i],KettenRegel.Personen[i],110,0)){Ablauf.Log("Dorfkette: "+b+" "+w.Grund);nachzugWarte=120;return;}
  dkette.px[i]=q.x;dkette.pz[i]=q.y;dkette.sx[i]=stand.x;dkette.sz[i]=stand.y;var a=dkette.leute[i]=Kettennachzug.Person(i);a.x=von.x;a.z=von.y;a.essenTag=w.Tag;a.schuhTag=w.Tag;
  // Mundvorrat für den Anfang, der Imker dazu zwei Töpfe Honig aus dem Vorjahr.
  w.Mitbringen(a.id,"brot",1);if(i==KettenRegel.Imker){w.Mitbringen(b,"honig",2);dkette.waben=ZeidelRegel.WabenStart;}else w.Mitbringen(b,"rinde",2);
  KetteHindernisseAn(i);KarrenRaumVergessen();g.suche?.Erneuern();KetteMelde(i==KettenRegel.Imker?"Ein Imker hat am Dorfrand seine Klotzbeuten aufgestellt.":"Ein Gerber hat am Dorfrand eine Lohgrube angelegt.");if(!KetteStart(a,KettenTat.Rueck,stand,"Kommt den Weg herauf"))KetteFrei(a,1,"Kommt den Weg herauf");geaendert=true;
 }
 // Nur für die Vergleichsmessung: das Dorf vor O41. Die Konten bleiben, damit die Bilanz stimmt, es arbeitet und isst dort nur niemand.
 internal void KetteOhneNachzug(){KetteVersuch|=4;if(Dorfkette!=null)for(int i=KettenRegel.Imker;i<KettenRegel.Anzahl;i++)dkette.px[i]=dkette.pz[i]=dkette.sx[i]=dkette.sz[i]=0;}
 void KetteHindernisseAn(int i){KarrenScheibeDazu(dkette.Platz(i),i<KettenRegel.Imker?KettenRegel.Radius[i]:1.1f,false,true);foreach(var x in KetteSeiten(i,dkette.Platz(i),dkette.Stand(i)))KarrenScheibeDazu(x.ort,x.r,false,true);}

 // ------------------------------------------------ Imker
 // Einmal je Buchstunde bei Tag: Die Bienen tragen ein, solange es blüht und das Wetter sie fliegen lässt.
 void KetteBienen(Vector4 wetter){
  if(KetteFehlt(KettenRegel.Imker)||Weltzeit.IstNacht(k.zeit)||wetter.y<=8)return;
  float t=ZeidelRegel.Zeit(Weltzeit.Zeit(k.zeit))*Mathf.Clamp01(1-1.4f*wetter.x)*Mathf.Clamp01((13-wetter.w)/6);if(KetteDefekt(GeraetBeute))t*=.4f;
  dkette.waben=Mathf.Min(ZeidelRegel.WabenMax,dkette.waben+ZeidelRegel.JeStunde*t);
 }
 public bool KetteWabenReif=>Dorfkette!=null&&dkette.waben>=ZeidelRegel.Winterfutter+ZeidelRegel.Honig;
 void KetteImkern(KettenPerson a,Vector4 wetter){
  if(!KetteWabenReif){a.grund=Weltzeit.Zeit(k.zeit)==Jahreszeit.Winter?"Winterruhe, das Futter bleibt im Stock":"Die Waben sind noch nicht voll";a.warte=6;return;}
  if(!ZeidelRegel.Flugwetter(wetter)){a.grund="Öffnet die Beuten erst bei mildem, trockenem Wetter";a.warte=6;return;}
  if(KBuch.ArbeitFrei(a.betrieb)<ZeidelRegel.Zeideln){a.grund="Tagwerk geschafft";a.warte=5;return;}
  if(KetteStart(a,KettenTat.Werken,dkette.Stand(a.platz),"Schneidet Honigwaben")){a.rezept="zeideln";a.dauer=ZeidelRegel.Zeideln;}
 }
 bool KetteWabenSchneiden(string konto){
  var w=KBuch;if(!KetteWabenReif||w.Bestand(konto,"honig")>9000||!w.Arbeiten(konto,Mathf.CeilToInt(ZeidelRegel.Zeideln)))return false;
  if(!w.Fund(konto,"honig",ZeidelRegel.Honig,"Honig aus den Klotzbeuten")||!w.Fund(konto,"wachs",ZeidelRegel.Wachs,"Wachs aus den Klotzbeuten"))return false;
  dkette.waben-=ZeidelRegel.Honig;KetteVerschleiss(GeraetBeute,Geraete[GeraetBeute].arbeit);return true;
 }
 // ------------------------------------------------ Gerber
 // Der Gerber holt sich Haut und Rinde selbst, damit dem Holzfäller keine Zeit fehlt.
 bool KetteGerberGang(KettenPerson a){
  var w=KBuch;string b=a.betrieb,forst=KettenRegel.Forst;if(a.platz!=KettenRegel.Gerber||w.Frei(b,"leder")>=KettenRegel.Halde[a.platz])return false;
  int haut=w.Frei(b,"fell"),rinde=w.Frei(b,"rinde");bool ohneHaut=haut<1&&w.Frei(forst,"fell")>0&&w.Geld(b)>=w.Werkpreis("fell"),ohneRinde=haut>0&&rinde<1&&w.Frei(forst,"rinde")>0&&w.Geld(b)>=w.Werkpreis("rinde");
  if(!ohneHaut&&!ohneRinde||!KetteStart(a,KettenTat.MaterialHolen,KetteLadeort(forst),ohneHaut?"Holt Häute beim Holzfäller":"Holt Rinde beim Holzfäller"))return false;a.ziel=forst;return true;
 }
 // Am Holzplatz: erst die Häute, dann dazu passende Rinde. Beides trägt er selbst heim.
 void KetteGerberKauft(KettenPerson a){
  var w=KBuch;string forst=KettenRegel.Forst;int geholt=0;
  void Kauf(string ware,int soll){int n=Mathf.Min(soll-w.Bestand(a.betrieb,ware),Mathf.Min(w.Frei(forst,ware),w.Geld(a.betrieb)/Mathf.Max(1,w.Werkpreis(ware))));if(n>0&&w.Direktkauf(a.betrieb,forst,ware,n,w.Werkpreis(ware))&&w.Uebertragen(a.betrieb,a.id,ware,n,0))geholt+=n;}
  Kauf("fell",ZeidelRegel.HautMax);Kauf("rinde",4);KetteTraegt(a);KetteZurueck(a,geholt>0?"Trägt Häute und Rinde heim":"Hat nichts bekommen");
 }
 void KetteGerben(KettenPerson a){
  var w=KBuch;if(!w.KannProduzieren(a.betrieb,"lohgerben",1,a.id)){a.grund=w.Grund=="arbeit"?"Tagwerk geschafft":w.Frei(a.betrieb,"fell")<1?"Wartet auf Häute":"Wartet auf Rinde für die Lohe";a.warte=5;return;}
  if(KetteStart(a,KettenTat.Werken,dkette.Stand(a.platz),"Gerbt eine Haut in der Lohe")){a.rezept="lohgerben";a.dauer=KetteStunden("lohgerben",1);}
 }
 // Beim Fällen fällt Rinde ab, solange es einen Gerber gibt, der sie braucht.
 void KetteRinde(string wer){if(!KetteFehlt(KettenRegel.Gerber)&&KBuch.Bestand(wer,"rinde")<=ZeidelRegel.RindeMax-ZeidelRegel.RindeJeBaum)KBuch.Fund(wer,"rinde",ZeidelRegel.RindeJeBaum,"Rinde vom gefällten Stamm");}
 // ------------------------------------------------ Knappe Zeiten
 // Ist im Dorf kaum noch Essen da, nehmen die beiden den anderen nichts weg: Sie suchen am Waldrand Pilze, Beeren und Wurzeln für sich selbst.
 // Ohne das stieg der Hunger im verregneten Jahr von 9 auf 52 Tage (wirt-230). Das Gesammelte wird gleich gegessen und nie verkauft.
 // Auch wer noch satt ist, kauft dann nichts auf Vorrat.
 bool KetteVerzichtet(KettenPerson a){if(a.platz<KettenRegel.Imker)return false;int da=0;foreach(var x in KetteSpeisen)da+=KBuch.Frei(KetteSpeiseBei(x),x);return da<ZeidelRegel.Knapp;}
 bool KetteSammelGang(KettenPerson a){
  if(a.satt>0||!KetteVerzichtet(a))return false;var w=KBuch;foreach(var x in KetteSpeisen)if(w.Bestand(a.id,x)>0)return false;
  var heim=dkette.Stand(a.platz);var fort=(heim-MarktPosition(0)).normalized;float dreh=(w.Tag*7+a.platz*3)%5*.3f-.6f;var hin=new Vector2(fort.x*Mathf.Cos(dreh)-fort.y*Mathf.Sin(dreh),fort.x*Mathf.Sin(dreh)+fort.y*Mathf.Cos(dreh));
  for(int i=0;i<3;i++)if(KetteStart(a,KettenTat.Ernten,heim+hin*(10-3*i),Weltzeit.Zeit(k.zeit)==Jahreszeit.Winter?"Sucht Wurzeln und Bucheckern für sich":"Sucht Pilze und Beeren für sich")){a.rezept="";a.dauer=ZeidelRegel.Sammeln;return true;}
  return false;
 }
 void KetteGesammelt(KettenPerson a){a.satt=2;a.hungerTage=0;KetteZurueck(a,"Hat sich am Waldrand satt gesammelt");}
 // ------------------------------------------------ Abnehmer
 // Einmal je Tag: neue Schuhe für einen Betrieb nach dem anderen und ein Topf Honig für den Haushalt. Nichts davon geht vor Essen.
 void KetteLederUndHonig(){
  var w=KBuch;
  if(!KetteFehlt(KettenRegel.Gerber))foreach(var a in dkette.leute){
   if(KetteFehlt(a.platz))continue;if(a.schuhTag<0)a.schuhTag=w.Tag-a.platz;if(w.Tag-a.schuhTag<ZeidelRegel.SchuhTage||w.Frei(KettenRegel.Gerberei,"leder")<=ZeidelRegel.LederRest)continue;
   if(a.betrieb!=KettenRegel.Gerberei){int preis=w.Werkpreis("leder");if(w.Geld(a.betrieb)<preis+50||!w.Direktkauf(a.betrieb,KettenRegel.Gerberei,"leder",1,preis))continue;}
   if(w.Verbrauchen(a.betrieb,"leder",1))a.schuhTag=w.Tag;}
  if(w.Tag%3==0)w.Verbrauchen(KettenRegel.Haushalt,"honig",1);
 }
 // Ein Wachslicht in der Grube: Der Hauer sieht, was er tut, und kommt ein Zehntel schneller voran.
 bool KetteGrubenlicht=>KBuch.Bestand(KettenRegel.Erzgrube,"wachs")>0;
 void KetteLichtBrennt(float stunden){if(!KetteGrubenlicht)return;dkette.licht+=stunden;if(dkette.licht<ZeidelRegel.LichtStunden)return;dkette.licht=0;KBuch.Verbrauchen(KettenRegel.Erzgrube,"wachs",1);}
 string KetteNeuPreisgrund(string ware){
  var w=KBuch;switch(ware){
   case "honig":case "wachs":return KetteFehlt(KettenRegel.Imker)?"Kein Imker im Dorf.":KetteDefekt(GeraetBeute)?"Eine Klotzbeute ist geborsten.":Weltzeit.Zeit(k.zeit)==Jahreszeit.Winter?"Im Winter bleibt der Honig den Bienen.":KetteWetter.x>.25f?"Im Regen fliegen die Bienen nicht.":!KetteWabenReif?"Die Waben sind noch nicht voll.":"";
   case "leder":return KetteFehlt(KettenRegel.Gerber)?"":w.Frei(KettenRegel.Gerberei,"fell")<1?"Dem Gerber fehlen Häute.":w.Frei(KettenRegel.Gerberei,"rinde")<1?"Dem Gerber fehlt Rinde.":"";
  }return "";
 }
}
}
