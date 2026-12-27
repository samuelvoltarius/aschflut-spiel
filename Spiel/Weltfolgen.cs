using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
// Gemeinsamer, serialisierbarer Zustands- und Reaktionsdienst. Keine Szene, kein
// MonoBehaviour und kein Sonderfall fuer Baeume oder eine einzelne Objektart.
[Serializable] public sealed partial class Weltfolgen {
 public const int MeldungsGrenze=512;
 public const int VorgangsGrenze=256;
 public const int AktiveGrenze=128;
 public const int WissensGrenze=2048;
 public const int ZustandsGrenze=512;
 public const int SchluesselGrenze=512;
 public const int GelegenheitsGrenze=128;
 public const int ErwartungsGrenze=512;
 public const int KettenGrenze=8;
 public const int TickGrenze=4096;
 public const int MeldungenProVorgang=32;
 public const float ZellenGroesse=64f;
 public const float Eps=0.0001f;

 public float zeit=0f;
 public int naechsteId=1;
 // Optionaler weltweiter Rahmen; negativ bedeutet nur der Rahmen je Vorgang.
 public float globalesBudget=-1f;
 public float gesamtVerbraucht=0f;
 public List<WeltfolgenRegel> regeln=new List<WeltfolgenRegel>();
 public List<WeltfolgenVorgang> vorgaenge=new List<WeltfolgenVorgang>();
 public List<WeltfolgenMeldung> meldungen=new List<WeltfolgenMeldung>();
 public List<WeltfolgenWissen> wissen=new List<WeltfolgenWissen>();
 public List<WeltfolgenGeruecht> geruechte=new List<WeltfolgenGeruecht>();
 public List<WeltfolgenNachricht> nachrichten=new List<WeltfolgenNachricht>();
 public List<WeltfolgenGeplant> geplant=new List<WeltfolgenGeplant>();
 public List<WeltfolgenErwartung> erwartungen=new List<WeltfolgenErwartung>();
 public List<WeltfolgenZustand> zustaende=new List<WeltfolgenZustand>();
 public List<string> schluessel=new List<string>();
 public List<WeltfolgenGelegenheit> gelegenheiten=new List<WeltfolgenGelegenheit>();

 [NonSerialized] Dictionary<int,WeltfolgenVorgang> vorgangsIndex=new Dictionary<int,WeltfolgenVorgang>();
 [NonSerialized] Dictionary<string,WeltfolgenRegel> regelIndex=new Dictionary<string,WeltfolgenRegel>(StringComparer.OrdinalIgnoreCase);
 [NonSerialized] Dictionary<long,List<int>> zellen=new Dictionary<long,List<int>>();
 [NonSerialized] HashSet<string> wissensIndex=new HashSet<string>();

 public Weltfolgen(){StandardregelnErgaenzen();}

 // ---------------------------------------------------------------- Oeffentliche Abfragen
 public WeltfolgenVorgang Vorgang(int id){
  Sicher();vorgangsIndex.TryGetValue(id,out var v);return v;
 }

 public WeltfolgenVorgang VorgangNachUrsache(string ursache){
  Sicher();if(string.IsNullOrWhiteSpace(ursache))return null;
  foreach(var v in vorgaenge)if(v!=null&&string.Equals(v.ursache,ursache,StringComparison.OrdinalIgnoreCase))return v;
  return null;
 }

 public List<WeltfolgenVorgang> AktiveHilferufe(){
  Sicher();var liste=new List<WeltfolgenVorgang>();
  foreach(var v in vorgaenge)if(v!=null&&!v.abgeschlossen&&!v.ueberholt&&v.handlungen.Count>0)liste.Add(v);
  return liste;
 }

 public List<WeltfolgenVorgang> OffeneVorgaenge(){
  Sicher();var liste=new List<WeltfolgenVorgang>();
  foreach(var v in vorgaenge)if(v!=null&&!v.abgeschlossen&&!v.ueberholt)liste.Add(v);
  return liste;
 }

 public List<WeltfolgenHandlung> Handlungen(int vorgangId){
  Sicher();var liste=new List<WeltfolgenHandlung>();var v=VorgangIntern(vorgangId);
  if(v!=null&&!v.ueberholt)foreach(var h in v.handlungen)liste.Add(h.Kopie());
  return liste;
 }

 public int HandlungId(int vorgangId,string name){
  Sicher();var v=VorgangIntern(vorgangId);if(v==null||string.IsNullOrWhiteSpace(name))return 0;
  foreach(var h in v.handlungen)if(string.Equals(h.name,name.Trim(),StringComparison.OrdinalIgnoreCase))return h.id;
  return 0;
 }

 // Prueft Faehigkeit, Werkzeug, Personal, Kosten, Begruendung und Reisezeit.
 public List<WeltfolgenHandlung> Optionen(int vorgangId,WeltfolgenKoennen koennen){
  Sicher();var liste=new List<WeltfolgenHandlung>();var v=VorgangIntern(vorgangId);
  if(v==null||koennen==null)return liste;
  foreach(var vorlage in v.handlungen){
   var h=vorlage.Kopie();float reisezeit;string grund;
   h.ausfuehrbar=PruefeHandlung(v,vorlage,koennen,out reisezeit,out grund);
   h.reisezeit=reisezeit;h.grund=grund;
   if(h.ausfuehrbar)liste.Add(h);
  }
  return liste;
 }

 public List<WeltfolgenHandlung> HandlungenMitPruefung(int vorgangId,WeltfolgenKoennen koennen){
  Sicher();var liste=new List<WeltfolgenHandlung>();var v=VorgangIntern(vorgangId);
  if(v==null)return liste;
  foreach(var vorlage in v.handlungen){
   var h=vorlage.Kopie();float reisezeit;string grund;
   h.ausfuehrbar=PruefeHandlung(v,vorlage,koennen,out reisezeit,out grund);
   h.reisezeit=reisezeit;h.grund=grund;liste.Add(h);
  }
  return liste;
 }

 public bool KannAusfuehren(int handlungId,WeltfolgenKoennen koennen,out string grund){
  Sicher();grund="";var v=FindeVorgangZuHandlung(handlungId,out var h);
  if(v==null||h==null){grund="Handlung unbekannt";return false;}
  float reisezeit;return PruefeHandlung(v,h,koennen,out reisezeit,out grund);
 }

 public WeltfolgenAusgang Ausgang(int vorgangId,string name){
  Sicher();var v=VorgangIntern(vorgangId);if(v==null||string.IsNullOrWhiteSpace(name))return null;
  foreach(var a in v.ausgaenge)if(string.Equals(a.name,name.Trim(),StringComparison.OrdinalIgnoreCase))return a;
  return null;
 }

 public List<WeltfolgenAusgang> Ausgaenge(int vorgangId,string art=""){
  Sicher();var liste=new List<WeltfolgenAusgang>();var v=VorgangIntern(vorgangId);if(v==null)return liste;
  foreach(var a in v.ausgaenge)if(string.IsNullOrWhiteSpace(art)||string.Equals(a.art,art.Trim(),StringComparison.OrdinalIgnoreCase))liste.Add(a);
  return liste;
 }

 // Getrennte Wirkung fuer Wagen, Reiter und Fussgaenger bzw. generische Wirkungsart.
 public float Wirkung(int vorgangId,string art,string verkehrsmittel=""){
  Sicher();var v=VorgangIntern(vorgangId);if(v==null||string.IsNullOrWhiteSpace(art))return 0f;
  art=art.Trim();bool gesucht=!string.IsNullOrWhiteSpace(verkehrsmittel);
  foreach(var a in v.ausgaenge){
   if(!string.Equals(a.art,art,StringComparison.OrdinalIgnoreCase)&&!string.Equals(a.name,art,StringComparison.OrdinalIgnoreCase))continue;
   if((gesucht&&string.Equals(a.verkehrsmittel,verkehrsmittel.Trim(),StringComparison.OrdinalIgnoreCase))||(!gesucht&&string.IsNullOrEmpty(a.verkehrsmittel)))return a.wert;
  }
  if(gesucht)foreach(var a in v.ausgaenge)if((string.Equals(a.art,art,StringComparison.OrdinalIgnoreCase)||string.Equals(a.name,art,StringComparison.OrdinalIgnoreCase))&&string.IsNullOrEmpty(a.verkehrsmittel))return a.wert;
  return 0f;
 }

 public List<WeltfolgenGelegenheit> OffeneGelegenheiten(){
  Sicher();var liste=new List<WeltfolgenGelegenheit>();
  foreach(var g in gelegenheiten)if(g!=null&&!g.genutzt)liste.Add(g);
  return liste;
 }

 public bool Weiss(string empfaenger,int vorgangId){
  Sicher();if(string.IsNullOrWhiteSpace(empfaenger))return false;
  return wissensIndex.Contains(WissensSchluessel(empfaenger.Trim(),vorgangId));
 }

 public List<WeltfolgenWissen> WissenVon(string empfaenger){
  Sicher();var liste=new List<WeltfolgenWissen>();if(string.IsNullOrWhiteSpace(empfaenger))return liste;
  string e=empfaenger.Trim();
  foreach(var w in wissen)if(w!=null&&string.Equals(w.empfaenger,e,StringComparison.OrdinalIgnoreCase))liste.Add(w);
  return liste;
 }

 // ---------------------------------------------------------------- Regeln
 public WeltfolgenRegel Regel(string name){
  Sicher();if(string.IsNullOrWhiteSpace(name))return null;
  regelIndex.TryGetValue(name.Trim(),out var r);return r;
 }

 public bool RegelEintragen(WeltfolgenRegel regel){
  Sicher();if(regel==null||string.IsNullOrWhiteSpace(regel.name))return false;
  if(regelIndex.ContainsKey(regel.name.Trim()))return false;
  RegelSichern(regel);regeln.Add(regel);regelIndex[regel.name]=regel;return true;
 }

 public bool RegelErsetzen(WeltfolgenRegel regel){
  Sicher();if(regel==null||string.IsNullOrWhiteSpace(regel.name))return false;
  RegelSichern(regel);
  for(int i=0;i<regeln.Count;i++)if(string.Equals(regeln[i].name,regel.name,StringComparison.OrdinalIgnoreCase)){regeln[i]=regel;regelIndex[regel.name]=regel;return true;}
  regeln.Add(regel);regelIndex[regel.name]=regel;return true;
 }

 // ---------------------------------------------------------------- Zustand melden
 public WeltfolgenMeldung Melde(WeltfolgenMeldung m){
  Sicher();return MeldeKern(m,0);
 }

 public WeltfolgenMeldung Melde(string ursache,string sender,Vector2 ort,string objekt,string eigenschaft,string alt,string neu,float zeit,float reichweite,string grund="",string verantwortlich="",string kanal="",string schluessel=null){
  return Melde(new WeltfolgenMeldung{ursache=ursache??"",sender=sender??"",ort=ort,objekt=objekt??"",eigenschaft=eigenschaft??"",alt=alt??"",neu=neu??"",zeit=zeit,reichweite=reichweite,grund=grund??"",verantwortlich=verantwortlich??"",kanal=kanal??"",schluessel=schluessel??""});
 }

 WeltfolgenMeldung MeldeKern(WeltfolgenMeldung m,int tiefe){
  if(m==null||tiefe>KettenGrenze)return null;
  if(!NormalisiereMeldung(m))return null;
  string signatur=Signatur(m);
  m.signatur=signatur;
  // Exakte Wiederholung liefert den vorhandenen Eintrag und legt nichts doppelt an.
  foreach(var altm in meldungen)if(altm!=null&&(altm.signatur==signatur||(!string.IsNullOrEmpty(m.schluessel)&&!string.IsNullOrEmpty(altm.schluessel)&&string.Equals(altm.schluessel,m.schluessel,StringComparison.OrdinalIgnoreCase))))return altm;
  if(schluessel.Contains("m:"+signatur))return null;
  var zustand=FindeZustand(m.objekt,m.eigenschaft);
  if(zustand!=null){
   if(m.zeit+Eps<zustand.zeit)return null; // verspaetete, ueberholte Meldung
   if(string.Equals(m.neu,zustand.wert,StringComparison.OrdinalIgnoreCase))return null; // keine Zustandsänderung
  }
  if(string.Equals(m.alt,m.neu,StringComparison.OrdinalIgnoreCase))return null;
  var v=VorgangNachUrsacheIntern(m.ursache);
  bool neuerVorgang=v==null;
  WeltfolgenRegel regel=neuerVorgang?RegelFinden(m):null;
  if(neuerVorgang){
   int aktive=0;foreach(var offen in vorgaenge)if(offen!=null&&!offen.abgeschlossen&&!offen.ueberholt)aktive++;
   if(regel!=null&&regel.hilfeMoeglich&&!regel.positiv&&aktive>=AktiveGrenze)return null;
   while(vorgaenge.Count>=VorgangsGrenze){int entfernbar=-1;for(int i=0;i<vorgaenge.Count;i++){var alt=vorgaenge[i];if(alt==null||(!alt.abgeschlossen&&!alt.ueberholt))continue;bool unterwegs=false;foreach(var n in nachrichten)if(n!=null&&n.vorgangId==alt.id){unterwegs=true;break;}if(!unterwegs){entfernbar=i;break;}}if(entfernbar<0)return null;vorgaenge.RemoveAt(entfernbar);}
  }
  int neueMeldungsId=NeueId();
  if(neuerVorgang){
   v=new WeltfolgenVorgang{
    id=NeueId(),ursache=m.ursache,regel=regel!=null?regel.name:"",wirkung=regel!=null?regel.wirkung:"",
    objekt=m.objekt,eigenschaft=m.eigenschaft,altWert=m.alt,neuerWert=m.neu,ort=m.ort,
    reichweite=m.reichweite>0f?m.reichweite:(regel!=null?Mathf.Max(0f,regel.reichweite):0f),
    zeit=m.zeit,letzteZeit=m.zeit,sender=m.sender,grund=m.grund,verantwortlich=m.verantwortlich,
    kanal=m.kanal,kettentiefe=tiefe
   };
   KopiereBetroffen(v.betroffen,m.betroffen);
   vorgaenge.Add(v);
   if(regel!=null)RegelAnwenden(v,regel,m);
   else {v.status="notiert";v.abgeschlossen=true;}
  } else {
   regel=VorgangRegel(v);
   v.letzteZeit=Mathf.Max(v.letzteZeit,m.zeit);
   if(string.IsNullOrEmpty(v.verantwortlich)&&!string.IsNullOrEmpty(m.verantwortlich))v.verantwortlich=m.verantwortlich;
  }
  var meldung=new WeltfolgenMeldung{
   id=neueMeldungsId,vorgangId=v.id,ursache=m.ursache,sender=m.sender,ort=m.ort,objekt=m.objekt,
   eigenschaft=m.eigenschaft,alt=m.alt,neu=m.neu,zeit=m.zeit,reichweite=m.reichweite,grund=m.grund,
   verantwortlich=m.verantwortlich,kanal=m.kanal,schluessel=m.schluessel,signatur=signatur,
   regel=regel!=null?regel.name:"",wirkung=v.wirkung
  };
  KopiereBetroffen(meldung.betroffen,m.betroffen);
  meldungen.Add(meldung);
  v.meldungAnzahl++;
  v.meldungIds.Add(meldung.id);
  if(v.meldungIds.Count>MeldungenProVorgang)v.meldungIds.RemoveAt(0);
  if(meldungen.Count>MeldungsGrenze)meldungen.RemoveAt(0);
  ZustandMerken(m,v.id,meldung.id);
  if(!string.IsNullOrEmpty(signatur))MerkeSchluessel("m:"+signatur);
  // Der neue, wahre Zustand loest ueberholte Hilferufe auf.
  if(neuerVorgang)UeberholteAufloesen(v,regel,m);
  if(meldungen.Count>MeldungsGrenze)meldungen.RemoveAt(0);
  IndexBauen();
  return meldung;
 }

 void RegelAnwenden(WeltfolgenVorgang v,WeltfolgenRegel regel,WeltfolgenMeldung m){
  v.wirkung=regel.wirkung??"";
  v.zielWert=regel.zielWert??"";
  v.zielFortschritt=regel.zielFortschritt>0f?regel.zielFortschritt:1f;
  v.belohnung=Mathf.Max(0f,regel.belohnung);
  v.budgetRahmen=regel.budget>0f?regel.budget:v.belohnung;
  if(v.budgetRahmen>0f)v.belohnung=Mathf.Min(v.belohnung,v.budgetRahmen);
  v.positiv=regel.positiv;
  v.empfaenger.Clear();
  foreach(var e in regel.empfaenger)if(e!=null)v.empfaenger.Add(e.Kopie());
  foreach(var vorlage in regel.ausgaenge){
   if(vorlage==null||string.IsNullOrWhiteSpace(vorlage.name))continue;
   string name=vorlage.name.Trim();string mittel=vorlage.verkehrsmittel??"";string emp=vorlage.empfaenger??"";
   bool doppelt=false;
   foreach(var a0 in v.ausgaenge)if(string.Equals(a0.name,name,StringComparison.OrdinalIgnoreCase)&&string.Equals(a0.verkehrsmittel,mittel,StringComparison.OrdinalIgnoreCase)&&string.Equals(a0.empfaenger,emp,StringComparison.OrdinalIgnoreCase)){doppelt=true;break;}
   if(doppelt)continue;
   float wert=vorlage.wert;
   if(vorlage.wertAusNeu)ParseZahl(m.neu,out wert);
   var aus=new WeltfolgenAusgang{
    id=NeueId(),vorgangId=v.id,zeit=m.zeit,name=name,art=vorlage.art??"",wert=wert,einheit=vorlage.einheit??"",
    empfaenger=emp,verkehrsmittel=mittel,regel=regel.name,beschreibung=vorlage.beschreibung??"",positiv=regel.positiv
   };
   v.ausgaenge.Add(aus);
   if(string.Equals(aus.art,"chance",StringComparison.OrdinalIgnoreCase)||string.Equals(aus.art,"gelegenheit",StringComparison.OrdinalIgnoreCase)||string.Equals(aus.name,"chance",StringComparison.OrdinalIgnoreCase)||string.Equals(aus.name,"gelegenheit",StringComparison.OrdinalIgnoreCase)){
    bool vorhanden=false;foreach(var g in gelegenheiten)if(g!=null&&g.vorgangId==v.id&&string.Equals(g.name,aus.name,StringComparison.OrdinalIgnoreCase)){vorhanden=true;break;}
    if(!vorhanden){
     var g=new WeltfolgenGelegenheit{id=NeueId(),vorgangId=v.id,name=aus.name,art=aus.art,empfaenger=aus.empfaenger,objekt=v.objekt,wert=aus.wert,zeit=m.zeit,ort=v.ort,genutzt=false,hinweis=aus.beschreibung};
     gelegenheiten.Add(g);
     if(gelegenheiten.Count>GelegenheitsGrenze)gelegenheiten.RemoveAt(0);
    }
   }
  }
  if(regel.hilfeMoeglich&&!regel.positiv){
   v.handlungen.Clear();
   foreach(var hv in regel.handlungen){
    if(hv==null||string.IsNullOrWhiteSpace(hv.name))continue;
    var h=hv.Kopie();h.id=NeueId();h.vorgangId=v.id;h.ort=v.ort;h.ausfuehrbar=true;h.grund="";h.reisezeit=0f;
    v.handlungen.Add(h);
   }
   v.status="offen";v.abgeschlossen=false;
  } else {
   v.handlungen.Clear();
   if(regel.positiv){
    bool entwarnung=false;foreach(var a in v.ausgaenge)if(string.Equals(a.art,"entwarnung",StringComparison.OrdinalIgnoreCase)||string.Equals(a.name,"entwarnung",StringComparison.OrdinalIgnoreCase)){entwarnung=true;break;}
    v.status=entwarnung?"entwarnung":"chance";
   } else v.status="notiert";
   v.abgeschlossen=true;
  }
  // Benannte Kopplungen werden als Daten geplant, nicht im Log versteckt.
  for(int i=0;i<regel.kopplungen.Count;i++){
   var k=regel.kopplungen[i];if(k==null||string.IsNullOrWhiteSpace(k.zielRegel))continue;
   if(!string.IsNullOrWhiteSpace(k.ausgang)){
    bool ausgangDa=false;foreach(var a in v.ausgaenge)if(string.Equals(a.name,k.ausgang,StringComparison.OrdinalIgnoreCase)){ausgangDa=true;break;}
    if(!ausgangDa)continue;
   }
   if(v.kettentiefe>=KettenGrenze)continue;
   string ks=v.id+":"+i;
   if(schluessel.Contains("k:"+ks)||HatGeplantenSchluessel("k:"+ks))continue;
   string zielRegelName=k.zielRegel.Trim();var zielRegel=RegelIntern(zielRegelName);
   string zielEigenschaft=!string.IsNullOrWhiteSpace(k.eigenschaft)?k.eigenschaft.Trim():(zielRegel!=null?zielRegel.eigenschaft:"");
   string zielObjekt=!string.IsNullOrWhiteSpace(k.objekt)?k.objekt.Trim():v.objekt;
   string zielNeu=!string.IsNullOrWhiteSpace(k.neuerWert)?k.neuerWert.Trim():(zielRegel!=null&&zielRegel.neuerWert!="*"?ErsterWert(zielRegel.neuerWert):"");
   var plan=new WeltfolgenGeplant{
    id=NeueId(),art="kopplung",schluessel=ks,faellig=m.zeit+Mathf.Max(0f,k.verzoegerung),ordnung=k.ordnung,
    quellVorgangId=v.id,kopplungIndex=i,kopplungName=k.name??"",zielRegel=zielRegelName,
    objekt=zielObjekt,eigenschaft=zielEigenschaft,altWert=k.altWert??"",neuerWert=zielNeu,
    grund=!string.IsNullOrWhiteSpace(k.grund)?k.grund:"Folge von "+regel.name,
    ort=v.ort,reichweite=k.reichweite>0f?k.reichweite:Mathf.Max(v.reichweite,m.reichweite),kettentiefe=v.kettentiefe,
    empfaenger=k.empfaenger??""
   };
   geplant.Add(plan);MerkeSchluessel("k:"+ks);
  }
 }

 void UeberholteAufloesen(WeltfolgenVorgang neu,WeltfolgenRegel regel,WeltfolgenMeldung m){
  foreach(var alt in vorgaenge){
   if(alt==null||alt.id==neu.id||alt.ueberholt||alt.abgeschlossen)continue;
   bool passt=false;
   if(regel!=null&&!string.IsNullOrWhiteSpace(regel.behebtWirkung)){
    bool wirkungPasst=WertPasst(regel.behebtWirkung,alt.wirkung);
    bool objektPasst;
    if(string.IsNullOrWhiteSpace(regel.behebtObjekt))objektPasst=string.Equals(alt.objekt,neu.objekt,StringComparison.OrdinalIgnoreCase);
    else if(regel.behebtObjekt=="*")objektPasst=true;
    else objektPasst=ObjektPasst(regel.behebtObjekt,alt.objekt);
    bool eigenschaftPasst=string.IsNullOrWhiteSpace(regel.behebtEigenschaft)||WertPasst(regel.behebtEigenschaft,alt.eigenschaft);
    passt=wirkungPasst&&objektPasst&&eigenschaftPasst&&alt.zeit<=neu.zeit+Eps;
   } else {
    passt=string.Equals(alt.objekt,neu.objekt,StringComparison.OrdinalIgnoreCase)&&string.Equals(alt.eigenschaft,neu.eigenschaft,StringComparison.OrdinalIgnoreCase)&&alt.zeit<=neu.zeit+Eps;
   }
   if(!passt)continue;
   alt.ueberholt=true;alt.abgeschlossen=true;alt.status="ueberholt";alt.ueberholtDurch=neu.id;
   alt.ueberholtGrund=!string.IsNullOrEmpty(m.grund)?m.grund:"Wahrer Zustand: "+m.neu;
   alt.ueberholtZeit=m.zeit;
   // Only the truth changes here. Knowledge of the old situation remains
   // stale until an actual observer or messenger reports the restoration.
  }
 }

 // ---------------------------------------------------------------- Lokales Wissen
 public List<int> Zeuge(string empfaenger,Vector2 ort,float sichtweite,float zeitpunkt){
  Sicher();var neu=new List<int>();
  if(string.IsNullOrWhiteSpace(empfaenger)||!Gueltig(ort)||!Zahl(sichtweite)||sichtweite<0f||!Zahl(zeitpunkt))return neu;
  string e=empfaenger.Trim();
  var kandidaten=new List<int>();
  int r=(int)Mathf.Ceil(sichtweite/ZellenGroesse);
  if(r>256){
   foreach(var v in vorgaenge)if(v!=null&&!v.ueberholt)kandidaten.Add(v.id);
  } else {
   int cx=ZelleX(ort.x),cy=ZelleY(ort.y);
   for(int x=cx-r;x<=cx+r;x++)for(int y=cy-r;y<=cy+r;y++){
    if(!zellen.TryGetValue(ZellSchluessel(x,y),out var ids))continue;
    for(int i=0;i<ids.Count;i++)kandidaten.Add(ids[i]);
   }
  }
  float sw2=sichtweite*sichtweite;
  foreach(int id in kandidaten){
   if(!vorgangsIndex.TryGetValue(id,out var v)||v==null||v.ueberholt)continue;
   if(wissensIndex.Contains(WissensSchluessel(e,id)))continue;
   float d2=(v.ort-ort).sqrMagnitude;
   if(d2>sw2+Eps)continue;
   if(v.reichweite>0f&&d2>v.reichweite*v.reichweite+Eps)continue;
   if(WissenEintragen(v,e,"zeuge",zeitpunkt,"ort", ""))neu.Add(id);
  }
  return neu;
 }

 // The caller must have verified the actual observer, position and line of sight.
 public bool Beobachte(int vorgangId,string empfaenger,float zeitpunkt,string quelle="ort"){
  Sicher();if(string.IsNullOrWhiteSpace(empfaenger)||!Zahl(zeitpunkt))return false;var v=VorgangIntern(vorgangId);return v!=null&&!v.ueberholt&&WissenEintragen(v,empfaenger,"zeuge",zeitpunkt,quelle,"");
 }

 // A claim is knowledge, never a world-state update. The caller verifies
 // that sender and receiver have actually communicated.
 public bool Geruecht(string sender,string empfaenger,string objekt,string eigenschaft,string behauptung,Vector2 ort,float zeitpunkt,string id){
  Sicher();if(string.IsNullOrWhiteSpace(sender)||string.IsNullOrWhiteSpace(empfaenger)||string.IsNullOrWhiteSpace(objekt)||string.IsNullOrWhiteSpace(eigenschaft)||string.IsNullOrWhiteSpace(behauptung)||string.IsNullOrWhiteSpace(id)||!Gueltig(ort)||!Zahl(zeitpunkt)||zeitpunkt<0)return false;
  string key="g:"+id.Trim()+":"+empfaenger.Trim();if(schluessel.Contains(key))return false;
  geruechte.Add(new WeltfolgenGeruecht{id=NeueId(),schluessel=id.Trim(),sender=sender.Trim(),empfaenger=empfaenger.Trim(),objekt=objekt.Trim(),eigenschaft=eigenschaft.Trim(),behauptung=behauptung.Trim(),ort=ort,zeit=zeitpunkt});MerkeSchluessel(key);while(geruechte.Count>512)geruechte.RemoveAt(0);return true;
 }
 public List<WeltfolgenGeruecht> GeruechteVon(string empfaenger){Sicher();var r=new List<WeltfolgenGeruecht>();foreach(var g in geruechte)if(g!=null&&string.Equals(g.empfaenger,empfaenger,StringComparison.OrdinalIgnoreCase))r.Add(new WeltfolgenGeruecht{id=g.id,schluessel=g.schluessel,sender=g.sender,empfaenger=g.empfaenger,objekt=g.objekt,eigenschaft=g.eigenschaft,behauptung=g.behauptung,ort=g.ort,zeit=g.zeit});return r;}

 public int Begegnung(string erster,string zweiter,float zeitpunkt){
  Sicher();
  if(string.IsNullOrWhiteSpace(erster)||string.IsNullOrWhiteSpace(zweiter)||!Zahl(zeitpunkt))return 0;
  string a=erster.Trim(),b=zweiter.Trim();if(string.Equals(a,b,StringComparison.OrdinalIgnoreCase))return 0;
  var vonA=new List<WeltfolgenWissen>();var vonB=new List<WeltfolgenWissen>();
  foreach(var w in wissen){
   if(w==null)continue;
   if(string.Equals(w.empfaenger,a,StringComparison.OrdinalIgnoreCase))vonA.Add(w);
   else if(string.Equals(w.empfaenger,b,StringComparison.OrdinalIgnoreCase))vonB.Add(w);
  }
  int anzahl=0;
  foreach(var w in vonA){var v=VorgangIntern(w.vorgangId);if(v!=null&&!wissensIndex.Contains(WissensSchluessel(b,v.id))&&WissenEintragen(v,b,"begegnung",zeitpunkt,a,"")){KopiereWissensinhalt(w,b);anzahl++;}}
  foreach(var w in vonB){var v=VorgangIntern(w.vorgangId);if(v!=null&&!wissensIndex.Contains(WissensSchluessel(a,v.id))&&WissenEintragen(v,a,"begegnung",zeitpunkt,b,"")){KopiereWissensinhalt(w,a);anzahl++;}}
  return anzahl;
 }

 void KopiereWissensinhalt(WeltfolgenWissen quelle,string empfaenger){foreach(var ziel in wissen)if(ziel.vorgangId==quelle.vorgangId&&string.Equals(ziel.empfaenger,empfaenger,StringComparison.OrdinalIgnoreCase)){ziel.objekt=quelle.objekt;ziel.eigenschaft=quelle.eigenschaft;ziel.wert=quelle.wert;ziel.beobachtet=quelle.beobachtet;ziel.sicher=false;return;}}
 public int NachrichtSenden(string von,string an,int vorgangId,float zeitpunkt,float dauer,string text="",string meldungsSchluessel=null){
  Sicher();
  if(string.IsNullOrWhiteSpace(von)||string.IsNullOrWhiteSpace(an)||!Zahl(zeitpunkt)||!Zahl(dauer))return 0;
  von=von.Trim();an=an.Trim();
  var v=VorgangIntern(vorgangId);if(v==null||!Weiss(von,vorgangId))return 0; // Ueberholtes Wissen kann weitergetragen werden.
  string key=string.IsNullOrWhiteSpace(meldungsSchluessel)?"":"n:"+meldungsSchluessel.Trim();
  if(key.Length>0){
   foreach(var n0 in nachrichten)if(n0!=null&&string.Equals(n0.schluessel,meldungsSchluessel.Trim(),StringComparison.OrdinalIgnoreCase))return n0.id;
   if(schluessel.Contains(key))return 0;
  }
  if(nachrichten.Count>=MeldungsGrenze)return 0;
  if(key.Length>0)MerkeSchluessel(key);
  WeltfolgenWissen stand=null;foreach(var w in wissen)if(w.vorgangId==vorgangId&&string.Equals(w.empfaenger,von,StringComparison.OrdinalIgnoreCase)){stand=w;break;}if(stand==null)return 0;
  var n=new WeltfolgenNachricht{
   id=NeueId(),vorgangId=vorgangId,von=von,an=an,text=text??"",schluessel=meldungsSchluessel??"",
   abgesendet=zeitpunkt,ankunft=zeitpunkt+Mathf.Max(0f,dauer),zugestellt=false,objekt=stand.objekt,eigenschaft=stand.eigenschaft,wert=stand.wert,beobachtet=stand.beobachtet
  };
  nachrichten.Add(n);
  return n.id;
 }

 // The caller verifies the actual encounter or physical delivery. Elapsed
 // time alone cannot transmit knowledge through an absent messenger.
 public bool NachrichtZustellen(int id,string empfaenger,float zeitpunkt){
  Sicher();if(string.IsNullOrWhiteSpace(empfaenger)||!Zahl(zeitpunkt))return false;WeltfolgenNachricht n=null;foreach(var x in nachrichten)if(x!=null&&x.id==id){n=x;break;}
  if(n==null||!string.Equals(n.an,empfaenger.Trim(),StringComparison.OrdinalIgnoreCase)||zeitpunkt<n.abgesendet)return false;var v=VorgangIntern(n.vorgangId);if(v==null)return false;
  if(WissenEintragen(v,n.an,"nachricht",zeitpunkt,n.von,n.text)){foreach(var w in wissen)if(w.vorgangId==n.vorgangId&&string.Equals(w.empfaenger,n.an,StringComparison.OrdinalIgnoreCase)){w.objekt=n.objekt;w.eigenschaft=n.eigenschaft;w.wert=n.wert;w.beobachtet=n.beobachtet;w.sicher=false;break;}}
  nachrichten.Remove(n);return true;
 }

 // Erwartete Lieferung: Ihr Ausbleiben wird nur fuer den lokalen Empfaenger zur Erkenntnis.
 public int ErwarteLieferung(string empfaenger,string objekt,string erwartet,Vector2 ort,float faellig,float zeitpunkt,float reichweite=40f,string meldungsSchluessel=null){
  Sicher();
  if(string.IsNullOrWhiteSpace(empfaenger)||string.IsNullOrWhiteSpace(objekt)||!Gueltig(ort)||!Zahl(faellig)||!Zahl(zeitpunkt))return 0;
  if(!string.IsNullOrWhiteSpace(meldungsSchluessel)){
   string s=meldungsSchluessel.Trim();
   foreach(var e0 in erwartungen)if(e0!=null&&string.Equals(e0.schluessel,s,StringComparison.OrdinalIgnoreCase))return e0.id;
   if(schluessel.Contains("e:"+s))return 0;
   MerkeSchluessel("e:"+s);
  }
  var e=new WeltfolgenErwartung{
   id=NeueId(),schluessel=meldungsSchluessel??"",empfaenger=empfaenger.Trim(),objekt=objekt.Trim(),
   erwartet=string.IsNullOrWhiteSpace(erwartet)?"geliefert":erwartet.Trim(),status="offen",ort=ort,
   erstellt=zeitpunkt,faellig=Mathf.Max(zeitpunkt,faellig),reichweite=Mathf.Max(0f,reichweite)
  };
  erwartungen.Add(e);
  while(erwartungen.Count>ErwartungsGrenze){int idx=-1;for(int i=0;i<erwartungen.Count;i++)if(erwartungen[i]!=null&&erwartungen[i].status!="offen"){idx=i;break;}if(idx<0)break;erwartungen.RemoveAt(idx);}
  return e.id;
 }

 public bool LieferungEingetroffen(int erwartungId,float zeitpunkt,string geliefert=""){
  Sicher();var e=FindeErwartung(erwartungId);if(e==null||e.status=="erfuellt"||!Zahl(zeitpunkt))return false;
  string alterStatus=e.status;string wert=string.IsNullOrWhiteSpace(geliefert)?e.erwartet:geliefert.Trim();
  e.status="erfuellt";e.geliefert=wert;e.erfuelltZeit=zeitpunkt;
  if(alterStatus=="ausgeblieben"||zeitpunkt>e.faellig+Eps){
   string key=string.IsNullOrWhiteSpace(e.schluessel)?e.id.ToString(CultureInfo.InvariantCulture):e.schluessel;
   var m=new WeltfolgenMeldung{
    ursache="lieferung-eingetroffen:"+key,sender="system:lieferung",ort=e.ort,objekt=e.objekt,eigenschaft="lieferung",
    alt=alterStatus=="ausgeblieben"?"ausgeblieben":"erwartet",neu="eingetroffen",zeit=zeitpunkt,reichweite=e.reichweite,
    grund="Erwartete Lieferung eingetroffen",kanal="lieferung",schluessel="lieferung-eingetroffen:"+key
   };
   var m2=Melde(m);if(m2!=null&&m2.vorgangId>0){e.vorgangId=m2.vorgangId;var v=VorgangIntern(m2.vorgangId);if(v!=null)WissenEintragen(v,e.empfaenger,"zeuge",zeitpunkt,"ankunft","Lieferung ist vor Ort eingetroffen");}
  }
  return true;
 }

 // ---------------------------------------------------------------- Zeit und verzögerte Ketten
 public int Tick(float dt){
  Sicher();
  if(!Zahl(dt)||dt<0f)dt=0f;
  zeit+=dt;
  int verarbeitet=0;
  for(int schleife=0;schleife<TickGrenze;schleife++){
   int art=-1;int idx=-1;float besteZeit=0f;int besteOrdnung=0;int besteId=0;
   for(int i=0;i<geplant.Count;i++){
    var g=geplant[i];if(g==null||g.art=="wartet"||g.faellig>zeit+Eps)continue;
    if(art<0||IstFrueher(g.faellig,0,g.ordnung,g.id,besteZeit,art,besteOrdnung,besteId)){art=0;idx=i;besteZeit=g.faellig;besteOrdnung=g.ordnung;besteId=g.id;}
   }
   for(int i=0;i<erwartungen.Count;i++){
    var e=erwartungen[i];if(e==null||e.status!="offen"||e.faellig>zeit+Eps)continue;
    if(art<0||IstFrueher(e.faellig,2,0,e.id,besteZeit,art,besteOrdnung,besteId)){art=2;idx=i;besteZeit=e.faellig;besteOrdnung=0;besteId=e.id;}
   }
   if(art<0||idx<0)break;
   if(art==0){
    var g=geplant[idx];geplant.RemoveAt(idx);verarbeiteGeplant(g);verarbeitet++;
   } else {
    var e=erwartungen[idx];e.status="ausgeblieben";
    string key=string.IsNullOrWhiteSpace(e.schluessel)?e.id.ToString(CultureInfo.InvariantCulture):e.schluessel;
    var m=new WeltfolgenMeldung{
     ursache="ausbleiben:"+key,sender="system:ausbleiben",ort=e.ort,objekt=e.objekt,eigenschaft="lieferung",
     alt=e.erwartet,neu="ausgeblieben",zeit=e.faellig,reichweite=e.reichweite,
     grund="Erwartete Lieferung nicht eingetroffen",kanal="ausbleiben",schluessel="ausbleiben:"+key
    };
    var m2=MeldeIntern(m,0);
    if(m2!=null&&m2.vorgangId>0){e.vorgangId=m2.vorgangId;var v=VorgangIntern(m2.vorgangId);if(v!=null)WissenEintragen(v,e.empfaenger,"ausbleiben",e.faellig,"erwartung",m.grund);}
    verarbeitet++;
   }
  }
  return verarbeitet;
 }

 // A delayed causal link is a request to check a real subsystem. It does
 // not itself change inventory, roads, harvest or any other world state.
 void verarbeiteGeplant(WeltfolgenGeplant g){if(g==null)return;if(g.art=="kopplung"){g.art="wartet";geplant.Add(g);}}
 public List<int> OffeneKopplungen(){Sicher();var r=new List<int>();foreach(var g in geplant)if(g!=null&&g.art=="wartet")r.Add(g.id);return r;}
 public bool KopplungBestaetigen(int id,string sender,string alt,string neu,float zeitpunkt){
  Sicher();if(string.IsNullOrWhiteSpace(sender)||string.IsNullOrWhiteSpace(alt)||string.IsNullOrWhiteSpace(neu)||!Zahl(zeitpunkt))return false;
  WeltfolgenGeplant g=null;foreach(var x in geplant)if(x!=null&&x.id==id&&x.art=="wartet"){g=x;break;}
  if(g==null||zeitpunkt+Eps<g.faellig||!string.Equals(neu,g.neuerWert,StringComparison.OrdinalIgnoreCase)||string.Equals(alt,neu,StringComparison.OrdinalIgnoreCase))return false;
  var quelle=VorgangIntern(g.quellVorgangId);var m=new WeltfolgenMeldung{ursache="folge:"+g.schluessel,sender=sender.Trim(),ort=g.ort,objekt=!string.IsNullOrWhiteSpace(g.objekt)?g.objekt:(quelle!=null?quelle.objekt:""),eigenschaft=g.eigenschaft,alt=alt,neu=neu,zeit=zeitpunkt,reichweite=g.reichweite,grund=g.grund,verantwortlich=quelle!=null?quelle.verantwortlich:"",kanal="bestaetigte-kopplung",schluessel="folge:"+g.schluessel};
  var neuMeldung=MeldeIntern(m,Mathf.Min(KettenGrenze,g.kettentiefe+1));if(neuMeldung==null)return false;geplant.Remove(g);MerkeSchluessel("e:"+g.schluessel);return true;
 }
 public bool KopplungVerwerfen(int id){Sicher();for(int i=0;i<geplant.Count;i++)if(geplant[i]!=null&&geplant[i].id==id&&geplant[i].art=="wartet"){geplant.RemoveAt(i);return true;}return false;}

 WeltfolgenMeldung MeldeIntern(WeltfolgenMeldung m,int tiefe){
  Sicher();return MeldeKern(m,tiefe);
 }

 // ---------------------------------------------------------------- Ausfuehren, verifizieren, Lohn
 public WeltfolgenErgebnis Ausfuehren(int handlungId,string akteur,WeltfolgenKoennen koennen,float zeitpunkt,string ausfuehrung=null){
  Sicher();var ergebnis=new WeltfolgenErgebnis{handlungId=handlungId,akteur=akteur??""};
  var v=FindeVorgangZuHandlung(handlungId,out var h);
  if(v==null||h==null){ergebnis.status="unbekannt";ergebnis.grund="Handlung unbekannt";return ergebnis;}
  ergebnis.vorgangId=v.id;ergebnis.fortschritt=v.fortschritt;ergebnis.ziel=v.zielFortschritt;ergebnis.helfer=v.helfer;
  if(string.IsNullOrWhiteSpace(akteur)){ergebnis.status="nicht_moeglich";ergebnis.grund="Akteur fehlt";return ergebnis;}
  if(!Zahl(zeitpunkt)){ergebnis.status="nicht_moeglich";ergebnis.grund="Zeit ungueltig";return ergebnis;}
  if(v.abgeschlossen||v.ueberholt){ergebnis.status="nicht_offen";ergebnis.grund="Vorgang bereits abgeschlossen oder ueberholt";return ergebnis;}
  float reisezeit;string grund;
  if(!PruefeHandlung(v,h,koennen,out reisezeit,out grund)){ergebnis.status="nicht_moeglich";ergebnis.reisezeit=reisezeit;ergebnis.grund=grund;return ergebnis;}
  string akteurKey=akteur.Trim();
  string key="a:"+handlungId+":"+akteurKey+(string.IsNullOrWhiteSpace(ausfuehrung)?"":":"+ausfuehrung.Trim());
  if(v.ausgefuehrt.Contains(key)){ergebnis.status="doppelt";ergebnis.grund="Bereits ausgefuehrt";return ergebnis;}
  v.ausgefuehrt.Add(key);
  ergebnis.reisezeit=reisezeit;ergebnis.ok=true;ergebnis.kosten=h.kosten;
  v.kosten+=Mathf.Max(0f,h.kosten);
  // Helferwechsel und Beteiligung als Daten festhalten.
  if(string.IsNullOrEmpty(v.helfer))v.helfer=akteurKey;
  else if(!string.Equals(v.helfer,akteurKey,StringComparison.OrdinalIgnoreCase)){
   v.helferWechsel.Add(new WeltfolgenWechsel{von=v.helfer,an=akteurKey,zeit=zeitpunkt,grund=h.art});
   v.helfer=akteurKey;
  }
  var beitrag=FindeBeitrag(v,akteurKey);
  if(beitrag==null){beitrag=new WeltfolgenBeitrag{akteur=akteurKey};v.beteiligte.Add(beitrag);}
  beitrag.letzteHandlung=h.name;beitrag.zeit=zeitpunkt;beitrag.anzahl++;
  float leistung=(h.art=="warten"||h.art=="umweg")?0f:h.fortschritt;
  beitrag.leistung+=leistung;
  if(h.art=="warten"){v.wartendBis=Mathf.Max(v.wartendBis,zeitpunkt+Mathf.Max(0f,h.dauer));v.begruendung=koennen.begruendung??"";}
  else if(h.art=="umweg"){v.umwegBis=Mathf.Max(v.umwegBis,zeitpunkt+reisezeit+Mathf.Max(0f,h.dauer));v.begruendung=koennen.begruendung??"";}
  else v.fortschritt=Mathf.Min(v.zielFortschritt,v.fortschritt+leistung);
  v.fortschrittVoll=v.fortschritt>=v.zielFortschritt-Eps;
  if(v.fortschrittVoll&&!v.abgeschlossen)v.status="bearbeitet";
  ergebnis.status=v.fortschrittVoll?"bearbeitet":"teilfortschritt";
  ergebnis.fortschritt=v.fortschritt;ergebnis.ziel=v.zielFortschritt;ergebnis.vollstaendig=v.fortschrittVoll;ergebnis.helfer=v.helfer;ergebnis.belohnung=v.belohnung;
  return ergebnis;
 }

 // Externe, vom Helfer unabhaengige Bestaetigung des wahren Zustands.
 public bool BehebungBestaetigen(int vorgangId,string aktuellerWert,float zeitpunkt,string pruefer){
  Sicher();var v=VorgangIntern(vorgangId);
  if(v==null||v.abgeschlossen||v.ueberholt||v.verifiziert||!Zahl(zeitpunkt)||string.IsNullOrWhiteSpace(pruefer)||string.IsNullOrWhiteSpace(aktuellerWert))return false;
  if(v.fortschritt+Eps<v.zielFortschritt)return false;
  if(zeitpunkt+Eps<v.zeit)return false;
  string p=pruefer.Trim();
  if(string.Equals(p,v.helfer,StringComparison.OrdinalIgnoreCase))return false;
  foreach(var b in v.beteiligte)if(b!=null&&string.Equals(b.akteur,p,StringComparison.OrdinalIgnoreCase))return false;
  string wert=aktuellerWert.Trim();
  bool passt=!string.IsNullOrWhiteSpace(v.zielWert)&&WertPasst(v.zielWert,wert);
  if(!passt)return false;
  v.behoben=true;v.verifiziert=true;v.abgeschlossen=true;v.status="behoben";v.behobenZeit=zeitpunkt;v.pruefer=p;v.nachweis=wert;
  bool hatWiederherstellung=false;
  foreach(var a in v.ausgaenge)if(string.Equals(a.art,"wiederherstellung",StringComparison.OrdinalIgnoreCase)||string.Equals(a.name,"wiederherstellung",StringComparison.OrdinalIgnoreCase)){hatWiederherstellung=true;break;}
  if(!hatWiederherstellung){
   string emp=v.empfaenger.Count>0&&v.empfaenger[0]!=null?v.empfaenger[0].schluessel:"";
   v.ausgaenge.Add(new WeltfolgenAusgang{id=NeueId(),vorgangId=v.id,zeit=zeitpunkt,name="wiederherstellung",art="wiederherstellung",wert=1f,einheit="status",empfaenger=emp,verkehrsmittel="",regel=v.regel,beschreibung="Extern bestaetigte Behebung",positiv=true});
  }
  return true;
 }

 // Belohnung nur nach verifizierter Behebung, genau einmal und nie ueber den Rahmen.
 public bool LohnAuszaheln(int vorgangId,string empfaenger,float zeitpunkt){
  Sicher();var v=VorgangIntern(vorgangId);
  if(v==null||!v.verifiziert||!v.behoben||v.lohnBezahlt||!Zahl(zeitpunkt)||string.IsNullOrWhiteSpace(empfaenger))return false;
  string emp=empfaenger.Trim();bool beteiligt=false;
  foreach(var b in v.beteiligte)if(b!=null&&string.Equals(b.akteur,emp,StringComparison.OrdinalIgnoreCase)){beteiligt=true;break;}
  if(!beteiligt&&!string.Equals(v.helfer,emp,StringComparison.OrdinalIgnoreCase))return false;
  if(v.belohnung<=0f)return false;
  if(v.budgetVerbraucht+v.belohnung>v.budgetRahmen+Eps)return false;
  if(globalesBudget>=0f&&gesamtVerbraucht+v.belohnung>globalesBudget+Eps)return false;
  v.lohnBezahlt=true;v.lohnEmpfaenger=emp;v.lohnZeit=zeitpunkt;v.budgetVerbraucht+=v.belohnung;gesamtVerbraucht+=v.belohnung;
  return true;
 }

 // ---------------------------------------------------------------- Speichern und Laden
 public string ZuJson(){Sicher();return JsonUtility.ToJson(this);}

 public static Weltfolgen AusJson(string json){
  if(string.IsNullOrEmpty(json))return null;
  var w=JsonUtility.FromJson<Weltfolgen>(json);
  if(w==null)return null;
  w.Sicher();return w;
 }

 // ---------------------------------------------------------------- Normalisierung und Indizes
 public void Sicher(){
  if(regeln==null)regeln=new List<WeltfolgenRegel>();
  if(vorgaenge==null)vorgaenge=new List<WeltfolgenVorgang>();
  if(meldungen==null)meldungen=new List<WeltfolgenMeldung>();
  if(wissen==null)wissen=new List<WeltfolgenWissen>();
  if(geruechte==null)geruechte=new List<WeltfolgenGeruecht>();
  if(nachrichten==null)nachrichten=new List<WeltfolgenNachricht>();
  if(geplant==null)geplant=new List<WeltfolgenGeplant>();
  if(erwartungen==null)erwartungen=new List<WeltfolgenErwartung>();
  if(zustaende==null)zustaende=new List<WeltfolgenZustand>();
  if(schluessel==null)schluessel=new List<string>();
  if(gelegenheiten==null)gelegenheiten=new List<WeltfolgenGelegenheit>();
  regeln.RemoveAll(r=>r==null);foreach(var r in regeln)RegelSichern(r);
  StandardregelnErgaenzen();
  vorgaenge.RemoveAll(v=>v==null);foreach(var v in vorgaenge)VorgangSichern(v);
  meldungen.RemoveAll(m=>m==null);foreach(var m in meldungen)MeldungSichern(m);
  wissen.RemoveAll(w=>w==null);foreach(var w in wissen)WissensSichern(w);
  geruechte.RemoveAll(g=>g==null);
  nachrichten.RemoveAll(n=>n==null);foreach(var n in nachrichten)NachrichtSichern(n);
  geplant.RemoveAll(g=>g==null);foreach(var g in geplant)GeplantSichern(g);
  erwartungen.RemoveAll(e=>e==null);foreach(var e in erwartungen)ErwartungsSichern(e);
  zustaende.RemoveAll(z=>z==null);foreach(var z in zustaende)ZustandSichern(z);
  gelegenheiten.RemoveAll(g=>g==null);foreach(var g in gelegenheiten)GelegenheitSichern(g);
  schluessel.RemoveAll(string.IsNullOrEmpty);
  if(!Zahl(zeit)||zeit<0f)zeit=0f;
  if(naechsteId<=0)naechsteId=1;
  int maxId=naechsteId-1;
  foreach(var v in vorgaenge){
   maxId=Mathf.Max(maxId,v.id);
   foreach(var h in v.handlungen)if(h!=null)maxId=Mathf.Max(maxId,h.id);
   foreach(var a in v.ausgaenge)if(a!=null)maxId=Mathf.Max(maxId,a.id);
   foreach(var mid in v.meldungIds)maxId=Mathf.Max(maxId,mid);
  }
  foreach(var m in meldungen)maxId=Mathf.Max(maxId,m.id);
  foreach(var w in wissen)maxId=Mathf.Max(maxId,w.id);
  foreach(var g in geruechte)maxId=Mathf.Max(maxId,g.id);
  foreach(var n in nachrichten)if(n!=null)maxId=Mathf.Max(maxId,n.id);
  foreach(var g in geplant)if(g!=null)maxId=Mathf.Max(maxId,g.id);
  foreach(var e in erwartungen)if(e!=null)maxId=Mathf.Max(maxId,e.id);
  foreach(var g in gelegenheiten)if(g!=null)maxId=Mathf.Max(maxId,g.id);
  naechsteId=Mathf.Max(naechsteId,maxId+1);
  while(meldungen.Count>MeldungsGrenze)meldungen.RemoveAt(0);
  while(wissen.Count>WissensGrenze)wissen.RemoveAt(0);
  while(geruechte.Count>512)geruechte.RemoveAt(0);
  while(zustaende.Count>ZustandsGrenze)zustaende.RemoveAt(0);
  while(schluessel.Count>SchluesselGrenze)schluessel.RemoveAt(0);
  while(gelegenheiten.Count>GelegenheitsGrenze)gelegenheiten.RemoveAt(0);
  while(erwartungen.Count>ErwartungsGrenze){int idx=-1;for(int i=0;i<erwartungen.Count;i++)if(erwartungen[i]!=null&&erwartungen[i].status!="offen"){idx=i;break;}if(idx<0)break;erwartungen.RemoveAt(idx);}
  int fertig=0;foreach(var v in vorgaenge)if(v.abgeschlossen||v.ueberholt)fertig++;
  while(vorgaenge.Count>VorgangsGrenze&&fertig>0){
   int idx=-1;for(int i=0;i<vorgaenge.Count;i++)if(vorgaenge[i]!=null&&(vorgaenge[i].abgeschlossen||vorgaenge[i].ueberholt)){idx=i;break;}
   if(idx<0)break;vorgaenge.RemoveAt(idx);fertig--;
  }
  IndexBauen();
 }

 void IndexBauen(){
  vorgangsIndex.Clear();regelIndex.Clear();zellen.Clear();wissensIndex.Clear();
  foreach(var r in regeln)if(r!=null&&!string.IsNullOrWhiteSpace(r.name)&&!regelIndex.ContainsKey(r.name))regelIndex.Add(r.name,r);
  foreach(var v in vorgaenge){
   if(v==null)continue;
   if(!vorgangsIndex.ContainsKey(v.id))vorgangsIndex.Add(v.id,v);
   if(v.ueberholt)continue;
   if(!Gueltig(v.ort))continue;
   long zs=ZellSchluessel(ZelleX(v.ort.x),ZelleY(v.ort.y));
   if(!zellen.TryGetValue(zs,out var liste)){liste=new List<int>();zellen.Add(zs,liste);}
   if(!liste.Contains(v.id))liste.Add(v.id);
  }
  foreach(var w in wissen)if(w!=null&&!string.IsNullOrWhiteSpace(w.empfaenger))wissensIndex.Add(WissensSchluessel(w.empfaenger,w.vorgangId));
 }

 int NeueId(){if(naechsteId<=0)naechsteId=1;return naechsteId++;}

 // ---------------------------------------------------------------- Hilfsfunktionen
 static bool Zahl(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}
 static bool Gueltig(Vector2 p){return Zahl(p.x)&&Zahl(p.y)&&Mathf.Abs(p.x)<=1000000f&&Mathf.Abs(p.y)<=1000000f;}
 static int ZelleX(float x)=>(int)Mathf.Floor(x/ZellenGroesse);
 static int ZelleY(float y)=>(int)Mathf.Floor(y/ZellenGroesse);
 static long ZellSchluessel(int x,int y){return ((long)(uint)x<<32)|(uint)y;}
 static string WissensSchluessel(string empfaenger,int vorgangId){return (empfaenger??"").Trim().ToLowerInvariant()+"\u0001"+vorgangId.ToString(CultureInfo.InvariantCulture);}

 static string Signatur(WeltfolgenMeldung m){
  if(!string.IsNullOrWhiteSpace(m.schluessel))return "s:"+m.schluessel.Trim();
  return string.Join("\u001f",new[]{
   m.ursache??"",m.sender??"",m.objekt??"",m.eigenschaft??"",m.alt??"",m.neu??"",m.grund??"",m.verantwortlich??"",
   m.zeit.ToString("R",CultureInfo.InvariantCulture),m.reichweite.ToString("R",CultureInfo.InvariantCulture),
   m.ort.x.ToString("R",CultureInfo.InvariantCulture),m.ort.y.ToString("R",CultureInfo.InvariantCulture)
  });
 }

 static bool NormalisiereMeldung(WeltfolgenMeldung m){
  if(m==null)return false;
  m.ursache=(m.ursache??"").Trim();m.sender=(m.sender??"").Trim();m.objekt=(m.objekt??"").Trim();
  m.eigenschaft=(m.eigenschaft??"").Trim();m.alt=(m.alt??"").Trim();m.neu=(m.neu??"").Trim();
  m.grund=(m.grund??"").Trim();m.verantwortlich=(m.verantwortlich??"").Trim();m.kanal=(m.kanal??"").Trim();
  m.schluessel=(m.schluessel??"").Trim();
  if(m.betroffen==null)m.betroffen=new List<string>();
  m.betroffen.RemoveAll(string.IsNullOrWhiteSpace);
  var gesehen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var liste=new List<string>();
  foreach(var b in m.betroffen){string t=b.Trim();if(gesehen.Add(t))liste.Add(t);}
  m.betroffen=liste;
  if(m.objekt.Length==0||m.eigenschaft.Length==0)return false;
  if(!Zahl(m.zeit)||m.zeit<0f||!Gueltig(m.ort))return false;
  if(!Zahl(m.reichweite)||m.reichweite<0f)m.reichweite=0f;
  if(m.sender.Length==0)m.sender="unbekannt";
  if(m.kanal.Length==0)m.kanal="direkt";
  if(m.ursache.Length==0)m.ursache=m.objekt+"|"+m.eigenschaft+"|"+m.zeit.ToString("R",CultureInfo.InvariantCulture)+"|"+m.grund;
  return !string.Equals(m.alt,m.neu,StringComparison.OrdinalIgnoreCase);
 }

 static void KopiereBetroffen(List<string> ziel,List<string> quelle){
  ziel.Clear();if(quelle==null)return;var gesehen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var b in quelle){if(string.IsNullOrWhiteSpace(b))continue;string t=b.Trim();if(gesehen.Add(t))ziel.Add(t);}
 }

 void ZustandMerken(WeltfolgenMeldung m,int vorgangId,int meldungId){
  var z=FindeZustand(m.objekt,m.eigenschaft);
  if(z==null){z=new WeltfolgenZustand{objekt=m.objekt,eigenschaft=m.eigenschaft};zustaende.Add(z);}
  else zustaende.Remove(z);
  z.wert=m.neu;z.zeit=m.zeit;z.vorgangId=vorgangId;z.meldungId=meldungId;z.signatur=m.signatur;z.sender=m.sender;
  zustaende.Add(z);
  while(zustaende.Count>ZustandsGrenze)zustaende.RemoveAt(0);
 }

 WeltfolgenZustand FindeZustand(string objekt,string eigenschaft){
  for(int i=zustaende.Count-1;i>=0;i--){var z=zustaende[i];if(z!=null&&string.Equals(z.objekt,objekt,StringComparison.OrdinalIgnoreCase)&&string.Equals(z.eigenschaft,eigenschaft,StringComparison.OrdinalIgnoreCase))return z;}
  return null;
 }

 bool MerkeSchluessel(string key){
  if(string.IsNullOrEmpty(key))return true;
  if(schluessel.Contains(key))return false;
  schluessel.Add(key);
  while(schluessel.Count>SchluesselGrenze)schluessel.RemoveAt(0);
  return true;
 }

 bool HatGeplantenSchluessel(string key){
  foreach(var g in geplant)if(g!=null&&string.Equals("k:"+g.schluessel,key,StringComparison.OrdinalIgnoreCase))return true;
  return false;
 }

 WeltfolgenVorgang VorgangIntern(int id){vorgangsIndex.TryGetValue(id,out var v);return v;}
 WeltfolgenVorgang VorgangNachUrsacheIntern(string ursache){if(string.IsNullOrWhiteSpace(ursache))return null;foreach(var v in vorgaenge)if(v!=null&&string.Equals(v.ursache,ursache,StringComparison.OrdinalIgnoreCase))return v;return null;}
 WeltfolgenRegel RegelIntern(string name){if(string.IsNullOrWhiteSpace(name))return null;regelIndex.TryGetValue(name.Trim(),out var r);return r;}

 WeltfolgenRegel VorgangRegel(WeltfolgenVorgang v){
  if(v==null||string.IsNullOrWhiteSpace(v.regel))return null;
  return RegelIntern(v.regel);
 }

 WeltfolgenRegel RegelFinden(WeltfolgenMeldung m){
  foreach(var r in regeln){
   if(r==null||!r.aktiv||string.IsNullOrWhiteSpace(r.name)||string.IsNullOrWhiteSpace(r.eigenschaft))continue;
   if(!string.Equals(r.eigenschaft.Trim(),m.eigenschaft,StringComparison.OrdinalIgnoreCase))continue;
   if(!ObjektPasst(r.objektMuster,m.objekt))continue;
   if(!WertPasst(r.alterWert,m.alt))continue;
   if(!WertPasst(r.neuerWert,m.neu))continue;
   if(!string.IsNullOrWhiteSpace(r.grundMuster)&&!WertPasst(r.grundMuster,m.grund))continue;
   return r;
  }
  return null;
 }

 static bool WertPasst(string muster,string wert){
  if(string.IsNullOrWhiteSpace(muster)||muster.Trim()=="*")return true;
  string w=(wert??"").Trim();
  foreach(var teil in muster.Split('|')){
   string t=teil.Trim();if(t.Length==0)continue;
   if(t=="*"||string.Equals(t,w,StringComparison.OrdinalIgnoreCase))return true;
  }
  return false;
 }

 static bool ObjektPasst(string muster,string objekt){
  if(string.IsNullOrWhiteSpace(muster)||muster.Trim()=="*")return true;
  string o=(objekt??"").Trim();
  foreach(var alt in muster.Split('|')){
   string m=alt.Trim();if(m.Length==0)continue;
   if(m=="*"||string.Equals(m,o,StringComparison.OrdinalIgnoreCase))return true;
   if(m.IndexOf('*')>=0){
    var teile=m.Split('*');int pos=0;bool ok=true;
    for(int i=0;i<teile.Length;i++){
     string t=teile[i];if(t.Length==0)continue;
     int f=o.IndexOf(t,pos,StringComparison.OrdinalIgnoreCase);if(f<0){ok=false;break;}pos=f+t.Length;
    }
    if(ok)return true;
   }
  }
  return false;
 }

 static string ErsterWert(string muster){
  if(string.IsNullOrWhiteSpace(muster)||muster.Trim()=="*")return "";
  foreach(var t in muster.Split('|'))if(t.Trim().Length>0&&t.Trim()!="*")return t.Trim();
  return "";
 }

 static bool ParseZahl(string text,out float wert){
  return float.TryParse((text??"").Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out wert);
 }

 bool WissenEintragen(WeltfolgenVorgang v,string empfaenger,string art,float zeitpunkt,string quelle,string hinweis){
  if(v==null||string.IsNullOrWhiteSpace(empfaenger))return false;
  string e=empfaenger.Trim();
  for(int i=0;i<wissen.Count;i++){
   var w=wissen[i];
   if(w!=null&&w.vorgangId==v.id&&string.Equals(w.empfaenger,e,StringComparison.OrdinalIgnoreCase)){w.zeit=Mathf.Max(w.zeit,zeitpunkt);if(art=="zeuge"||art=="ausbleiben")w.sicher=true;if(string.IsNullOrEmpty(w.hinweis)&&!string.IsNullOrEmpty(hinweis))w.hinweis=hinweis;return false;}
  }
  var nw=new WeltfolgenWissen{id=NeueId(),vorgangId=v.id,empfaenger=e,art=art??"",quelle=quelle??"",zeit=zeitpunkt,sicher=art=="zeuge"||art=="ausbleiben",hinweis=hinweis??"",objekt=v.objekt,eigenschaft=v.eigenschaft,wert=v.neuerWert,beobachtet=v.zeit};
  wissen.Add(nw);
  if(wissen.Count>WissensGrenze)wissen.RemoveAt(0);
  wissensIndex.Add(WissensSchluessel(e,v.id));
  return true;
 }

 WeltfolgenVorgang FindeVorgangZuHandlung(int handlungId,out WeltfolgenHandlung handlung){
  handlung=null;if(handlungId<=0)return null;
  foreach(var v in vorgaenge){
   if(v==null||v.handlungen==null)continue;
   foreach(var h in v.handlungen)if(h!=null&&h.id==handlungId){handlung=h;return v;}
  }
  return null;
 }

 WeltfolgenBeitrag FindeBeitrag(WeltfolgenVorgang v,string akteur){
  foreach(var b in v.beteiligte)if(b!=null&&string.Equals(b.akteur,akteur,StringComparison.OrdinalIgnoreCase))return b;
  return null;
 }

 bool PruefeHandlung(WeltfolgenVorgang v,WeltfolgenHandlung h,WeltfolgenKoennen k,out float reisezeit,out string grund){
  reisezeit=0f;grund="";
  if(v==null||h==null||k==null){grund="Daten fehlen";return false;}
  if(v.abgeschlossen||v.ueberholt){grund="Vorgang nicht offen";return false;}
  if(v.fortschrittVoll){grund="Fortschritt bereits vollstaendig";return false;}
  if(!string.IsNullOrWhiteSpace(h.verkehrsmittel)&&!string.Equals((k.verkehrsmittel??"").Trim(),h.verkehrsmittel.Trim(),StringComparison.OrdinalIgnoreCase)){grund="Verkehrsmittel passt nicht";return false;}
  if(!string.IsNullOrWhiteSpace(h.faehigkeit)&&!HatEintrag(k.faehigkeiten,h.faehigkeit)){grund="Faehigkeit fehlt: "+h.faehigkeit;return false;}
  if(!string.IsNullOrWhiteSpace(h.werkzeug)&&!HatEintrag(k.werkzeuge,h.werkzeug)){grund="Werkzeug fehlt: "+h.werkzeug;return false;}
  if(k.personal<h.personal){grund="Personal fehlt: "+h.personal;return false;}
  if(h.kosten>0f&&k.muenzen+Eps<h.kosten){grund="Muenzen fehlen";return false;}
  if(h.begruendungNoetig&&string.IsNullOrWhiteSpace(k.begruendung)){grund="Begruendung fehlt";return false;}
  if(!Gueltig(k.ort)){grund="Standort ungueltig";return false;}
  float tempo=Zahl(k.tempo)&&k.tempo>0f?k.tempo:4f;
  float distanz=h.art=="warten"?0f:Vector2.Distance(k.ort,v.ort);
  reisezeit=(distanz/tempo)*(1f+Mathf.Max(0f,h.umwegFaktor));
  if(!Zahl(reisezeit)){grund="Reisezeit ungueltig";return false;}
  if(k.verfuegbareZeit>=0f&&reisezeit+Mathf.Max(0f,h.dauer)>k.verfuegbareZeit+Eps){grund="Reisezeit reicht nicht";return false;}
  return true;
 }

 static bool HatEintrag(List<string> liste,string gesucht){
  if(liste==null||string.IsNullOrWhiteSpace(gesucht))return false;
  string g=gesucht.Trim();
  foreach(var e in liste)if(!string.IsNullOrWhiteSpace(e)&&string.Equals(e.Trim(),g,StringComparison.OrdinalIgnoreCase))return true;
  return false;
 }

 static bool IstFrueher(float zA,int artA,int ordA,int idA,float zB,int artB,int ordB,int idB){
  if(zA+Eps<zB)return true;
  if(zA>zB+Eps)return false;
  if(artA!=artB)return artA<artB;
  if(ordA!=ordB)return ordA<ordB;
  return idA<idB;
 }

 WeltfolgenErwartung FindeErwartung(int id){foreach(var e in erwartungen)if(e!=null&&e.id==id)return e;return null;}

 // ---------------------------------------------------------------- Feld-Sicherung
 void RegelSichern(WeltfolgenRegel r){
  if(r==null)return;
  r.name=(r.name??"").Trim();r.eigenschaft=(r.eigenschaft??"").Trim();r.objektMuster=string.IsNullOrWhiteSpace(r.objektMuster)?"*":r.objektMuster.Trim();
  r.alterWert=r.alterWert??"";r.neuerWert=r.neuerWert??"";r.grundMuster=r.grundMuster??"";r.wirkung=r.wirkung??"";
  r.zielWert=r.zielWert??"";r.behebtWirkung=r.behebtWirkung??"";r.behebtObjekt=r.behebtObjekt??"";r.behebtEigenschaft=r.behebtEigenschaft??"";
  if(r.ausgaenge==null)r.ausgaenge=new List<WeltfolgenAusgangsvorlage>();r.ausgaenge.RemoveAll(a=>a==null);
  foreach(var a in r.ausgaenge){a.name=(a.name??"").Trim();a.art=(a.art??"").Trim();a.einheit=a.einheit??"";a.empfaenger=a.empfaenger??"";a.verkehrsmittel=a.verkehrsmittel??"";a.beschreibung=a.beschreibung??"";if(!Zahl(a.wert))a.wert=0f;}
  if(r.empfaenger==null)r.empfaenger=new List<WeltfolgenEmpfaenger>();r.empfaenger.RemoveAll(e=>e==null);
  foreach(var e in r.empfaenger){e.schluessel=(e.schluessel??"").Trim();e.art=(e.art??"").Trim();e.kanal=(e.kanal??"").Trim();e.hinweis=e.hinweis??"";if(!Zahl(e.reichweite)||e.reichweite<0f)e.reichweite=0f;if(!Zahl(e.verzoegerung)||e.verzoegerung<0f)e.verzoegerung=0f;}
  if(r.kopplungen==null)r.kopplungen=new List<WeltfolgenKopplung>();r.kopplungen.RemoveAll(k=>k==null);
  foreach(var k in r.kopplungen){k.name=(k.name??"").Trim();k.ausgang=(k.ausgang??"").Trim();k.zielRegel=(k.zielRegel??"").Trim();k.objekt=(k.objekt??"").Trim();k.eigenschaft=(k.eigenschaft??"").Trim();k.altWert=(k.altWert??"").Trim();k.neuerWert=(k.neuerWert??"").Trim();k.grund=(k.grund??"").Trim();k.empfaenger=(k.empfaenger??"").Trim();if(!Zahl(k.verzoegerung)||k.verzoegerung<0f)k.verzoegerung=0f;if(!Zahl(k.reichweite)||k.reichweite<0f)k.reichweite=0f;}
  if(r.handlungen==null)r.handlungen=new List<WeltfolgenHandlung>();r.handlungen.RemoveAll(h=>h==null);
  foreach(var h in r.handlungen)HandlungSichern(h);
  if(!Zahl(r.reichweite)||r.reichweite<0f)r.reichweite=0f;
  if(!Zahl(r.zielFortschritt)||r.zielFortschritt<=0f)r.zielFortschritt=1f;
  if(!Zahl(r.belohnung)||r.belohnung<0f)r.belohnung=0f;
  if(!Zahl(r.budget)||r.budget<0f)r.budget=0f;
  if(r.positiv)r.automatischeQuest=false;
 }

 void HandlungSichern(WeltfolgenHandlung h){
  if(h==null)return;
  h.name=(h.name??"").Trim();h.art=(h.art??"").Trim();h.beschreibung=h.beschreibung??"";h.faehigkeit=(h.faehigkeit??"").Trim();h.werkzeug=(h.werkzeug??"").Trim();h.verkehrsmittel=(h.verkehrsmittel??"").Trim();h.begruendung=h.begruendung??"";h.grund=h.grund??"";
  if(h.personal<=0)h.personal=1;
  if(!Zahl(h.dauer)||h.dauer<0f)h.dauer=0f;
  if(!Zahl(h.fortschritt)||h.fortschritt<0f)h.fortschritt=0f;
  if(!Zahl(h.kosten)||h.kosten<0f)h.kosten=0f;
  if(!Zahl(h.umwegFaktor)||h.umwegFaktor<0f)h.umwegFaktor=0f;
  if(!Zahl(h.reisezeit)||h.reisezeit<0f)h.reisezeit=0f;
 }

 void VorgangSichern(WeltfolgenVorgang v){
  if(v==null)return;
  v.ursache=(v.ursache??"").Trim();v.regel=(v.regel??"").Trim();v.wirkung=(v.wirkung??"").Trim();v.objekt=(v.objekt??"").Trim();v.eigenschaft=(v.eigenschaft??"").Trim();
  v.altWert=(v.altWert??"").Trim();v.neuerWert=(v.neuerWert??"").Trim();if(!Zahl(v.ort.x)||!Zahl(v.ort.y))v.ort=Vector2.zero;v.sender=(v.sender??"").Trim();v.grund=(v.grund??"").Trim();v.verantwortlich=(v.verantwortlich??"").Trim();v.kanal=(v.kanal??"").Trim();v.status=(v.status??"").Trim();v.helfer=(v.helfer??"").Trim();v.zielWert=(v.zielWert??"").Trim();v.pruefer=(v.pruefer??"").Trim();v.nachweis=(v.nachweis??"").Trim();v.ueberholtGrund=(v.ueberholtGrund??"").Trim();v.begruendung=(v.begruendung??"").Trim();v.lohnEmpfaenger=(v.lohnEmpfaenger??"").Trim();
  if(v.betroffen==null)v.betroffen=new List<string>();v.betroffen.RemoveAll(string.IsNullOrWhiteSpace);
  if(v.ausgaenge==null)v.ausgaenge=new List<WeltfolgenAusgang>();v.ausgaenge.RemoveAll(a=>a==null);
  foreach(var a in v.ausgaenge){a.name=(a.name??"").Trim();a.art=(a.art??"").Trim();a.einheit=a.einheit??"";a.empfaenger=a.empfaenger??"";a.verkehrsmittel=a.verkehrsmittel??"";a.regel=a.regel??"";a.beschreibung=a.beschreibung??"";}
  if(v.empfaenger==null)v.empfaenger=new List<WeltfolgenEmpfaenger>();v.empfaenger.RemoveAll(e=>e==null);
  foreach(var e in v.empfaenger){e.schluessel=(e.schluessel??"").Trim();e.art=(e.art??"").Trim();e.kanal=(e.kanal??"").Trim();e.hinweis=e.hinweis??"";}
  if(v.handlungen==null)v.handlungen=new List<WeltfolgenHandlung>();v.handlungen.RemoveAll(h=>h==null);foreach(var h in v.handlungen)HandlungSichern(h);
  if(v.meldungIds==null)v.meldungIds=new List<int>();while(v.meldungIds.Count>MeldungenProVorgang)v.meldungIds.RemoveAt(0);
  if(v.ausgefuehrt==null)v.ausgefuehrt=new List<string>();v.ausgefuehrt.RemoveAll(string.IsNullOrEmpty);
  if(v.helferWechsel==null)v.helferWechsel=new List<WeltfolgenWechsel>();v.helferWechsel.RemoveAll(w=>w==null);
  if(v.beteiligte==null)v.beteiligte=new List<WeltfolgenBeitrag>();v.beteiligte.RemoveAll(b=>b==null);
  if(!Zahl(v.ort.x)||!Zahl(v.ort.y))v.ort=Vector2.zero;
  if(!Zahl(v.reichweite)||v.reichweite<0f)v.reichweite=0f;
  if(!Zahl(v.zeit)||v.zeit<0f)v.zeit=0f;
  if(!Zahl(v.letzteZeit)||v.letzteZeit<v.zeit)v.letzteZeit=v.zeit;
  if(!Zahl(v.zielFortschritt)||v.zielFortschritt<=0f)v.zielFortschritt=1f;
  if(!Zahl(v.fortschritt)||v.fortschritt<0f)v.fortschritt=0f;
  if(v.fortschritt>v.zielFortschritt)v.fortschritt=v.zielFortschritt;
  if(!Zahl(v.belohnung)||v.belohnung<0f)v.belohnung=0f;
  if(!Zahl(v.budgetRahmen)||v.budgetRahmen<0f)v.budgetRahmen=0f;
  if(!Zahl(v.budgetVerbraucht)||v.budgetVerbraucht<0f)v.budgetVerbraucht=0f;
  if(!Zahl(v.kosten)||v.kosten<0f)v.kosten=0f;
  if(!Zahl(v.wartendBis)||v.wartendBis<0f)v.wartendBis=0f;
  if(!Zahl(v.umwegBis)||v.umwegBis<0f)v.umwegBis=0f;
  if(v.meldungAnzahl<0)v.meldungAnzahl=0;
  if(v.kettentiefe<0)v.kettentiefe=0;
  if(string.IsNullOrEmpty(v.status))v.status=v.abgeschlossen?"abgeschlossen":"offen";
  if(v.abgeschlossen||v.ueberholt)v.handlungen.Clear();
 }

 void MeldungSichern(WeltfolgenMeldung m){if(m==null)return;m.ursache=m.ursache??"";m.sender=m.sender??"";m.objekt=m.objekt??"";m.eigenschaft=m.eigenschaft??"";m.alt=m.alt??"";m.neu=m.neu??"";m.grund=m.grund??"";m.verantwortlich=m.verantwortlich??"";m.kanal=m.kanal??"";m.schluessel=m.schluessel??"";m.signatur=m.signatur??"";m.regel=m.regel??"";m.wirkung=m.wirkung??"";if(m.betroffen==null)m.betroffen=new List<string>();if(!Gueltig(m.ort))m.ort=Vector2.zero;}
 void WissensSichern(WeltfolgenWissen w){if(w==null)return;w.empfaenger=(w.empfaenger??"").Trim();w.art=w.art??"";w.quelle=w.quelle??"";w.hinweis=w.hinweis??"";}
 void NachrichtSichern(WeltfolgenNachricht n){if(n==null)return;n.von=(n.von??"").Trim();n.an=(n.an??"").Trim();n.text=n.text??"";n.schluessel=n.schluessel??"";}
 void GeplantSichern(WeltfolgenGeplant g){if(g==null)return;g.art=g.art??"";g.schluessel=g.schluessel??"";g.kopplungName=g.kopplungName??"";g.zielRegel=g.zielRegel??"";g.objekt=g.objekt??"";g.eigenschaft=g.eigenschaft??"";g.altWert=g.altWert??"";g.neuerWert=g.neuerWert??"";g.grund=g.grund??"";g.empfaenger=g.empfaenger??"";if(!Gueltig(g.ort))g.ort=Vector2.zero;}
 void ErwartungsSichern(WeltfolgenErwartung e){if(e==null)return;e.schluessel=e.schluessel??"";e.empfaenger=(e.empfaenger??"").Trim();e.objekt=(e.objekt??"").Trim();e.erwartet=e.erwartet??"";e.status=e.status??"offen";e.geliefert=e.geliefert??"";if(!Gueltig(e.ort))e.ort=Vector2.zero;}
 void ZustandSichern(WeltfolgenZustand z){if(z==null)return;z.objekt=z.objekt??"";z.eigenschaft=z.eigenschaft??"";z.wert=z.wert??"";z.signatur=z.signatur??"";z.sender=z.sender??"";}
 void GelegenheitSichern(WeltfolgenGelegenheit g){if(g==null)return;g.name=g.name??"";g.art=g.art??"";g.empfaenger=g.empfaenger??"";g.objekt=g.objekt??"";g.hinweis=g.hinweis??"";if(!Gueltig(g.ort))g.ort=Vector2.zero;}
}

// ---------------------------------------------------------------- Serialisierbare Daten
[Serializable] public sealed class WeltfolgenMeldung {
 public int id,vorgangId;
 public string ursache="",sender="",objekt="",eigenschaft="",alt="",neu="",grund="",verantwortlich="",kanal="",schluessel="",signatur="",regel="",wirkung="";
 public Vector2 ort;
 public float zeit,reichweite;
 public List<string> betroffen=new List<string>();
}

[Serializable] public sealed class WeltfolgenZustand {
 public string objekt="",eigenschaft="",wert="",signatur="",sender="";
 public int vorgangId,meldungId;
 public float zeit;
}

[Serializable] public sealed class WeltfolgenAusgangsvorlage {
 public string name="",art="",einheit="",empfaenger="",verkehrsmittel="",beschreibung="";
 public float wert;
 public bool wertAusNeu;
}

[Serializable] public sealed class WeltfolgenAusgang {
 public int id,vorgangId;
 public float wert,zeit;
 public string name="",art="",einheit="",empfaenger="",verkehrsmittel="",regel="",beschreibung="";
 public bool positiv;
}

[Serializable] public sealed class WeltfolgenEmpfaenger {
 public string schluessel="",art="",kanal="",hinweis="";
 public float reichweite,verzoegerung;
 public WeltfolgenEmpfaenger Kopie(){return new WeltfolgenEmpfaenger{schluessel=schluessel,art=art,kanal=kanal,hinweis=hinweis,reichweite=reichweite,verzoegerung=verzoegerung};}
}

[Serializable] public sealed class WeltfolgenKopplung {
 public string name="",ausgang="",zielRegel="",objekt="",eigenschaft="",altWert="",neuerWert="",grund="",empfaenger="";
 public float verzoegerung,reichweite;
 public int ordnung;
}

[Serializable] public sealed class WeltfolgenHandlung {
 public int id,vorgangId;
 public string name="",art="",beschreibung="",faehigkeit="",werkzeug="",verkehrsmittel="",begruendung="",grund="";
 public int personal=1;
 public float dauer,fortschritt=1f,kosten,umwegFaktor,reisezeit;
 public bool begruendungNoetig,ausfuehrbar;
 public Vector2 ort;
 public WeltfolgenHandlung Kopie(){return new WeltfolgenHandlung{id=id,vorgangId=vorgangId,name=name,art=art,beschreibung=beschreibung,faehigkeit=faehigkeit,werkzeug=werkzeug,verkehrsmittel=verkehrsmittel,begruendung=begruendung,grund=grund,personal=personal,dauer=dauer,fortschritt=fortschritt,kosten=kosten,umwegFaktor=umwegFaktor,reisezeit=reisezeit,begruendungNoetig=begruendungNoetig,ausfuehrbar=ausfuehrbar,ort=ort};}
}

[Serializable] public sealed class WeltfolgenBeitrag {
 public string akteur="",letzteHandlung="";
 public float leistung,zeit;
 public int anzahl;
}

[Serializable] public sealed class WeltfolgenWechsel {
 public string von="",an="",grund="";
 public float zeit;
}

[Serializable] public sealed class WeltfolgenRegel {
 public string name="",eigenschaft="",objektMuster="*",alterWert="",neuerWert="",grundMuster="";
 public string wirkung="",zielWert="",behebtWirkung="",behebtObjekt="",behebtEigenschaft="";
 public bool aktiv=true,positiv,hilfeMoeglich,automatischeQuest;
 public float reichweite,zielFortschritt=1f,belohnung,budget;
 public List<WeltfolgenAusgangsvorlage> ausgaenge=new List<WeltfolgenAusgangsvorlage>();
 public List<WeltfolgenEmpfaenger> empfaenger=new List<WeltfolgenEmpfaenger>();
 public List<WeltfolgenKopplung> kopplungen=new List<WeltfolgenKopplung>();
 public List<WeltfolgenHandlung> handlungen=new List<WeltfolgenHandlung>();
}

[Serializable] public sealed class WeltfolgenVorgang {
 public int id;
 public string ursache="",regel="",wirkung="",objekt="",eigenschaft="",altWert="",neuerWert="",sender="",grund="",verantwortlich="",kanal="",status="offen",zielWert="";
 public Vector2 ort;
 public float reichweite,zeit,letzteZeit;
 public bool positiv,abgeschlossen,ueberholt,fortschrittVoll,behoben,verifiziert,lohnBezahlt;
 public int ueberholtDurch,kettentiefe,meldungAnzahl;
 public float ueberholtZeit,behobenZeit,lohnZeit,belohnung,budgetRahmen,budgetVerbraucht,kosten,wartendBis,umwegBis;
 public string ueberholtGrund="",pruefer="",nachweis="",lohnEmpfaenger="",helfer="",begruendung="";
 public float fortschritt,zielFortschritt=1f;
 public List<string> betroffen=new List<string>();
 public List<int> meldungIds=new List<int>();
 public List<WeltfolgenAusgang> ausgaenge=new List<WeltfolgenAusgang>();
 public List<WeltfolgenEmpfaenger> empfaenger=new List<WeltfolgenEmpfaenger>();
 public List<WeltfolgenHandlung> handlungen=new List<WeltfolgenHandlung>();
 public List<string> ausgefuehrt=new List<string>();
 public List<WeltfolgenWechsel> helferWechsel=new List<WeltfolgenWechsel>();
 public List<WeltfolgenBeitrag> beteiligte=new List<WeltfolgenBeitrag>();
}

[Serializable] public sealed class WeltfolgenGeruecht {
 public int id;public string schluessel="",sender="",empfaenger="",objekt="",eigenschaft="",behauptung="";public Vector2 ort;public float zeit;
}

[Serializable] public sealed class WeltfolgenWissen {
 public int id,vorgangId;
 public string empfaenger="",art="",quelle="",hinweis="",objekt="",eigenschaft="",wert="";
 public float zeit,beobachtet;
 public bool sicher;
}

[Serializable] public sealed class WeltfolgenNachricht {
 public int id,vorgangId;
 public string von="",an="",text="",schluessel="",objekt="",eigenschaft="",wert="";
 public float abgesendet,ankunft,beobachtet;
 public bool zugestellt;
}

[Serializable] public sealed class WeltfolgenGeplant {
 public int id,ordnung,kettentiefe,quellVorgangId,kopplungIndex;
 public string art="",schluessel="",kopplungName="",zielRegel="",objekt="",eigenschaft="",altWert="",neuerWert="",grund="",empfaenger="";
 public float faellig,reichweite;
 public Vector2 ort;
}

[Serializable] public sealed class WeltfolgenErwartung {
 public int id,vorgangId;
 public string schluessel="",empfaenger="",objekt="",erwartet="",status="offen",geliefert="";
 public Vector2 ort;
 public float erstellt,faellig,reichweite,erfuelltZeit;
}

[Serializable] public sealed class WeltfolgenGelegenheit {
 public int id,vorgangId;
 public string name="",art="",empfaenger="",objekt="",hinweis="";
 public float wert,zeit;
 public Vector2 ort;
 public bool genutzt;
}

[Serializable] public sealed class WeltfolgenKoennen {
 public Vector2 ort;
 public string verkehrsmittel="fussgaenger",begruendung="";
 public float tempo=4f,verfuegbareZeit=-1f,muenzen;
 public int personal=1;
 public List<string> faehigkeiten=new List<string>();
 public List<string> werkzeuge=new List<string>();
}

[Serializable] public sealed class WeltfolgenErgebnis {
 public bool ok,vollstaendig;
 public string status="",grund="",helfer="",akteur="";
 public int handlungId,vorgangId;
 public float fortschritt,ziel,reisezeit,kosten,belohnung;
 public Vector2 ort;
}
}
