using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// G3: Tiere fangen und versorgen. Beobachten, passendes Futter, Beruhigen, Geduldsprobe.
// Das Tier verlässt die Wildnis und zählt dort im Bestand; nach zwölf Tagen lebt ein anderes an seinem Platz.
abstract class Fangziel {
 public Tierart art;public string kennung;public int saat;public float mass,ton;
 public abstract Vector2 Ort{get;}public abstract bool Bewegt{get;}
 public abstract void Zutrauen(float x);public abstract void Locken(Vector2 q);public abstract void Halten(bool frisst);public abstract void Loslassen();public abstract void Fliehen(Vector2 vor);
}
public sealed class Fangversuch {
 internal Fangziel ziel;
 public int phase,schritte;public float beobachtet,unruhe,zutrauen,zeit,wechsel,blickSeit;public Vector2 koeder;public bool frisst,genutzt;
 public Tierart Art=>ziel.art;public Vector2 Ort=>ziel.Ort;public string Kennung=>ziel.kennung;
 public const int Beobachten=0,Futter=1,Beruhigen=2,Probe=3;
}
public partial class Fahrt {
 const float TierTag=TalfaunaTal.TagLaenge,LueckeTage=12;
 public Tierbestand Tiere{get;private set;}public bool TiereSpeicherOk{get;private set;}=true;
 [NonSerialized]Fangversuch versuch;[NonSerialized]internal TalfaunaTal Kleintiere;
 [NonSerialized]readonly Dictionary<string,float> beobachtet=new Dictionary<string,float>();[NonSerialized]readonly Dictionary<string,float> verschreckt=new Dictionary<string,float>();
 [NonSerialized]uint tierLos=90211;[NonSerialized]float tierSuche,tierAbgleich;
 // Zuletzt gefangenes Tier, das noch keinen eigenen Namen hat: die Oberfläche öffnet dafür das Tierfenster.
 [NonSerialized]public int TierNeu;
 public Fangversuch Versuch=>versuch;
 float TierWuerfel(){tierLos=unchecked(tierLos*1664525u+1013904223u);return (tierLos>>8)*(1f/16777216);}

 // ------------------------------------------------ Schnittstelle für die Klasse Wildhüter (K3) und den Stall (G5)
 // Ohne gesetzten Haken kämpft kein Tier. Wer den Wildhüter baut, setzt nur diese Haken und nutzt die Methoden darunter.
 [NonSerialized]public Func<Tierling,bool> WildhueterKaempft;          // hilft dieses Tier gerade im Kampf?
 [NonSerialized]public Func<Tierling,Grosstier,float,bool> WildhueterFuehrt; // bewegt das Tier selbst; wahr = Folgen entfällt
 [NonSerialized]public Func<Tierart,string> WildhueterSperre;           // Grund, warum diese Art nicht gefangen werden darf, oder null
 [NonSerialized]public Func<Tierling,Vector2?> Stallplatz;              // Platz eines Tieres im Stall statt am Lagerfeuer
 public Tierling Begleittier=>Bestand.begleiter==0?null:Bestand.tiere.Find(t=>t.id==Bestand.begleiter);
 public Grosstier BegleiterKoerper=>beiMir;
 public Tierrolle BegleiterRolle=>Begleittier?.Werte.rolle??Tierrolle.Keine;
 public bool BegleiterKampfbereit{get{var t=Begleittier;return t!=null&&beiMir!=null&&t.Werte.rolle!=Tierrolle.Keine&&t.ohnmacht<=0&&t.satt>.1f&&t.ruhe>.1f&&WildhueterKaempft!=null&&WildhueterKaempft(t);}}
 public bool BegleiterGehe(Vector2 ziel,float tempo,float dt,float nah=.35f)=>beiMir!=null&&TierGehe(beiMir,ziel,tempo,dt,nah);
 // Stufe des Spielers; der Bär hält mehr aus als der Wolf.
 public float TierMaxLeben(Tierling t)=>fx.hp*(t.Art==Tierart.Baer?1.5f:t.Art==Tierart.Wolf?.85f:.35f);
 // Schaden am Begleiter. Bei null wird er bewusstlos und erholt sich, er stirbt nie.
 public bool BegleiterVerletzen(float schaden){
  var t=Begleittier;if(t==null||t.ohnmacht>0||schaden<=0||!float.IsFinite(schaden))return false;
  t.leben=Max(0,t.leben-schaden/Max(1,TierMaxLeben(t)));geaendert=true;if(t.leben>0)return true;
  t.ohnmacht=60;Sage(t.name+" ist bewusstlos und erholt sich.");return true;
 }

 // ------------------------------------------------ Bestand
 internal Tierbestand Bestand{get{if(Tiere==null)TiereLaden();return Tiere;}}
 public IReadOnlyList<Tierling> Tierliste=>Bestand.tiere;
 void TiereLaden(){
  TiereSpeicherOk=true;Tiere=new Tierbestand();if(string.IsNullOrEmpty(s.tierbestand))return;Tierbestand b=null;
  try{b=JsonUtility.FromJson<Tierbestand>(s.tierbestand);}catch(Exception){}
  if(!Tierbestand.Gueltig(b)){TiereSpeicherOk=false;Ablauf.Log("Tierbestand nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}
  Tiere=b;
 }
 public void TiereSichern(){if(TiereSpeicherOk&&Tiere!=null&&(Tiere.tiere.Count>0||Tiere.luecken.Count>0))s.tierbestand=JsonUtility.ToJson(Tiere);}
 int Lueckenfolge(string kennung)=>Bestand.luecken.Find(l=>l.kennung==kennung)?.folge??0;
 public bool TierFort(string kennung){foreach(var l in Bestand.luecken)if(l.kennung==kennung)return l.bis>s.spielzeit;return false;}
 // Wie viele Tiere dieser Art gerade frei leben.
 public int WildBestand(Tierart art){
  int n=0;if(Tierarten.Von(art).Gross){foreach(var t in grosswild)if(t.art==art&&!TierFort(t.kennung))n++;return n;}
  return Kleintiere?.Bestand(art==Tierart.Rabe?0:1)??0;
 }
 // Im Frühling führt etwa jedes dritte Tier Junge. Familien werden nicht getrennt.
 public bool FuehrtJunge(string kennung)=>Weltzeit.Zeit(k.zeit)==Jahreszeit.Fruehling&&TierSaat(kennung,Weltzeit.Jahr(k.zeit))%3==0;
 public string FangSperre(Tierart art,string kennung){
  var w=Tierarten.Von(art);
  if(!TiereSpeicherOk)return "Dein Tierbestand lässt sich gerade nicht lesen.";
  if(Bestand.tiere.Count>=Tierbestand.Hoechstens)return "Du versorgst schon "+Tierbestand.Hoechstens+" Tiere. Mehr schaffst du nicht.";
  if(art==Tierart.Hirsch&&Bestand.tiere.Exists(t=>t.Art==Tierart.Hirsch))return "Du hast schon einen eigenen Hirsch.";
  if(FuehrtJunge(kennung))return "Dieses Tier führt Junge. Lass die Familie in Ruhe.";
  if(WildBestand(art)<=w.mindest)return "Hier leben nur noch wenige dieser Art. Lass sie in Freiheit.";
  if(verschreckt.TryGetValue(kennung,out float bis)&&bis>s.spielzeit)return "Das Tier ist noch verschreckt. Komm später wieder.";
  return WildhueterSperre?.Invoke(art);
 }

 // ------------------------------------------------ Futter: nur echte Vorräte
 public bool TierFutter(Tierart art,bool nehmen,out string name){
  var w=Wirtschaft?.buch;var kr=Kraeuter.vorrat;
  bool Ware(string was){if(w==null||w.Frei("spieler",was)<=0)return false;return !nehmen||w.Verbrauchen("spieler",was,1);}
  bool Fisch(){var b=s.fischdienst?.buch;if(b==null||b.Frei(FischSpieler,"fisch")<=0)return false;return !nehmen||b.Verbrauchen(FischSpieler,"fisch",1);}
  bool Kraut(int i){if(kr[i]<=0)return false;if(nehmen)kr[i]--;return true;}
  name=null;
  switch(art){
   case Tierart.Wolf:if(Fisch())name="Fisch";break;
   case Tierart.Baer:name=Fisch()?"Fisch":Kraut(0)?"Beerensaft":null;break;
   case Tierart.Rabe:name=Ware("brot")?"Brot":Fisch()?"Fisch":null;break;
   default:name=Kraut(1)?"Blattgrün":Ware("getreide")?"Getreide":null;break;
  }
  if(name!=null&&nehmen)geaendert=true;return name!=null;
 }

 // ------------------------------------------------ Fangversuch
 sealed class Grossziel:Fangziel {
  readonly Fahrt f;public readonly Grosstier t;
  public Grossziel(Fahrt f,Grosstier t){this.f=f;this.t=t;art=t.art;kennung=t.kennung;saat=t.saat;mass=t.mass;ton=t.ton;}
  public override Vector2 Ort=>t.ort;public override bool Bewegt=>t.tempo>.1f;
  public override void Zutrauen(float x)=>t.zutrauen=x;
  public override void Locken(Vector2 q){if(t.tat==Wildtat.Flieht||t.tat==Wildtat.Greift)return;t.tat=Wildtat.Koeder;t.ziel=q;t.tatzeit=5;}
  public override void Halten(bool frisst){t.tat=Wildtat.Probe;t.tatzeit=2;t.blickWeg=frisst;}
  public override void Loslassen(){t.zutrauen=0;if(t.tat==Wildtat.Koeder||t.tat==Wildtat.Probe){t.tat=Wildtat.Schaut;t.tatzeit=2;}}
  public override void Fliehen(Vector2 vor)=>f.WildFliehe(t,vor);
 }
 bool Gefuehrt(Grosstier t)=>versuch!=null&&versuch.phase>0&&versuch.ziel is Grossziel z&&z.t==t;
 bool TierSichtbar(Vector2 q)=>Sicht(p.ort,q);
 void VersuchEnde(string text){if(versuch!=null&&versuch.phase>0)versuch.ziel.Loslassen();versuch=null;if(text!=null)TierMeldung(text);}
 [NonSerialized]public string TierText="";
 void TierMeldung(string text){TierText=text;Anstoss("info",p.ort,text:text);letzteMeldung=k.zeit;}
 void VersuchScheitert(string grund){
  var z=versuch.ziel;var w=Tierarten.Von(z.art);verschreckt[z.kennung]=s.spielzeit+180;beobachtet.Remove(z.kennung);versuch=null;
  bool wehrt=w.angriff>0&&(z.art==Tierart.Baer||TierWuerfel()<.6f);
  if(wehrt&&z is Grossziel gz){gz.t.zutrauen=0;WildAngreifen(gz.t);TierMeldung(grund+" "+Gross(w.artikel)+" greift an!");}
  else{z.Fliehen(p.ort);TierMeldung(grund+" "+Gross(w.artikel)+" flieht.");}
 }
 static string Gross(string t)=>char.ToUpper(t[0])+t.Substring(1);
 Fangziel NaechstesTier(float weite){
  Fangziel best=null;float d=weite;
  foreach(var t in grosswild){
   if(t.art!=Tierart.Hirsch&&!RaubwildBild||t.tat==Wildtat.Flieht||t.tat==Wildtat.Greift||TierFort(t.kennung))continue;
   float x=(t.ort-p.ort).magnitude;if(x<Min(d,t.Werte.sicht)&&TierSichtbar(t.ort)){d=x;best=new Grossziel(this,t);}
  }
  var klein=Kleintiere?.Naechstes(this,Min(d,9));if(klein!=null&&TierSichtbar(klein.Ort))best=klein;
  return best;
 }
 void VersuchTick(float dt){
  tierAbgleich-=dt;if(tierAbgleich<=0){tierAbgleich=4;LueckenPruefen();}
  if(p.hp<=0||k.gefahr>0||Reitet||Wasser.Schwimmt){if(versuch!=null)VersuchEnde(versuch.phase>0?"Der Fangversuch ist abgebrochen.":null);return;}
  bool ruhig=tierTempo<1.95f&&p.kunst<0&&p.schub<=0;
  if(versuch==null||versuch.phase==0){
   tierSuche-=dt;
   if(tierSuche<=0){
    tierSuche=.3f;var z=ruhig||versuch!=null?NaechstesTier(21):null;
    if(z==null)versuch=null;else if(versuch==null||versuch.Kennung!=z.kennung){beobachtet.TryGetValue(z.kennung,out float b);versuch=new Fangversuch{ziel=z,beobachtet=b};}
   }
   if(versuch==null)return;
   if(ruhig&&(versuch.Ort-p.ort).magnitude>2){versuch.beobachtet=Min(Tierarten.Von(versuch.Art).beobachten,versuch.beobachtet+dt);beobachtet[versuch.Kennung]=versuch.beobachtet;}
   return;
  }
  var v=versuch;var w=Tierarten.Von(v.Art);float d=(v.Ort-p.ort).magnitude;v.zeit+=dt;
  if(v.ziel is Grossziel gz&&(gz.t.tat==Wildtat.Flieht||gz.t.tat==Wildtat.Greift)||v.ziel is Kleinziel kz&&kz.Verloren){VersuchEnde(Gross(w.artikel)+" ist auf und davon.");return;}
  if(d>28){VersuchEnde("Du bist zu weit weg. "+Gross(w.artikel)+" zieht weiter.");return;}
  if(p.kunst>=0&&d<14){VersuchScheitert("Du hast es erschreckt.");return;}
  // Schnelle Bewegung in der Nähe macht unruhig, Stillhalten beruhigt.
  float hektik=Max(0,tierTempo-(v.phase==Fangversuch.Probe?.5f:1.95f));
  v.unruhe=Clamp(v.unruhe+dt*(hektik>0&&d<11?.25f+.35f*hektik:-.09f),0,1.2f);
  if(v.unruhe>=1){VersuchScheitert("Zu hastig.");return;}
  if(v.phase==Fangversuch.Futter){
   v.ziel.Zutrauen(.2f);
   if((v.koeder-p.ort).magnitude>=w.abstand-.05f||(v.Ort-v.koeder).magnitude<3)v.ziel.Locken(v.koeder);
   if((v.Ort-v.koeder).magnitude<w.r+1.75f&&!v.ziel.Bewegt){v.phase=Fangversuch.Beruhigen;v.zeit=0;v.zutrauen=w.Gross?.25f:.5f;TierMeldung(Gross(w.artikel)+" frisst. Komm ganz langsam näher.");}
   else if(v.zeit>75)VersuchEnde(Gross(w.artikel)+" hat das Interesse verloren.");
   return;
  }
  if(v.phase==Fangversuch.Beruhigen){
   if(ruhig)v.zutrauen=Min(1,v.zutrauen+dt*(d<6?.16f:.07f));v.ziel.Zutrauen(v.zutrauen);v.ziel.Halten(true);
   if(v.zeit>70)VersuchEnde(Gross(w.artikel)+" ist satt und zieht weiter.");
   return;
  }
  // Geduldsprobe: nur solange das Tier frisst und wegschaut, darf die Hand näher kommen.
  v.ziel.Zutrauen(1);v.wechsel-=dt;if(!v.frisst)v.blickSeit+=dt;
  if(v.wechsel<=0){v.frisst=!v.frisst;v.genutzt=false;v.blickSeit=0;v.wechsel=v.frisst?1.5f+1.3f*TierWuerfel():1.1f+1.5f*TierWuerfel();}
  v.ziel.Halten(v.frisst);
  if(d>w.greifen+1.2f){v.phase=Fangversuch.Beruhigen;v.schritte=0;v.zeit=0;v.zutrauen=.6f;TierMeldung("Zu weit weg. Komm wieder langsam näher.");}
 }
 public bool HandBereit(Fangversuch v)=>v!=null&&v.phase==Fangversuch.Beruhigen&&v.zutrauen>=.6f&&v.unruhe<.4f&&(v.Ort-p.ort).magnitude<=Tierarten.Von(v.Art).greifen;
 // E am Tier. Wahr, wenn die Taste hier verbraucht ist. Während der Geduldsprobe geht das Tier allem anderen vor.
 public bool TierAktion(bool nurProbe=false){
  if(!g.Bruch||probe||p.hp<=0)return false;var v=versuch;
  if(nurProbe&&(v==null||v.phase!=Fangversuch.Probe&&!HandBereit(v)))return false;
  if(v!=null){
   var w=Tierarten.Von(v.Art);
   if(FutterBereit(v)){
    var sperre=FangSperre(v.Art,v.Kennung);if(sperre!=null){TierMeldung(sperre);return true;}
    if(!TierFutter(v.Art,false,out _)){TierMeldung(Gross(w.artikel)+" mag "+w.futter+". Das hast du nicht dabei.");return true;}
    var q=p.ort+(v.Ort-p.ort).normalized*.9f;if(!g.Frei(q,w.r,Offen))q=p.ort;
    if(!TierFutter(v.Art,true,out string was))return true;
    v.koeder=q;v.phase=Fangversuch.Futter;v.zeit=0;v.unruhe=0;TierMeldung(was+" ausgelegt. Geh langsam zurück und warte.");return true;
   }
   if(v.phase==Fangversuch.Futter||v.phase==Fangversuch.Beruhigen){
    if(!HandBereit(v))return false;
    v.phase=Fangversuch.Probe;v.schritte=0;v.zeit=0;v.frisst=false;v.genutzt=false;v.blickSeit=0;v.wechsel=1.2f;TierMeldung("Halte still. Streck die Hand nur aus, wenn das Tier wegschaut.");return true;
   }
   if(v.phase==Fangversuch.Probe){
    if(v.frisst){if(!v.genutzt){v.genutzt=true;v.schritte++;if(v.schritte>=w.schritte)Gefangen();}return true;}
    // Kurze Nachsicht, wenn das Tier eben erst den Kopf hebt.
    if(v.blickSeit<.25f)return true;
    v.unruhe+=.38f;if(v.unruhe>=1)VersuchScheitert("Es hat dich gesehen.");return true;
   }
  }
  return false;
 }
 // Wer neben einer Person steht, spricht mit ihr; das Futter wartet.
 bool FutterBereit(Fangversuch v)=>v.phase==0&&v.beobachtet>=Tierarten.Von(v.Art).beobachten&&(v.Ort-p.ort).magnitude<14&&DorfNahe()==null;
 // Das eigene Tier kommt zuletzt dran: Funde, Kräuter und Leute gehen vor.
 bool TierVersorgen(){var t=!g.Bruch||probe||p.hp<=0||k.gefahr>0?null:TierBeiMir(2.3f);if(t==null)return false;TierFenster=t.id;return true;}
 // Ein beobachtetes Tier geht dem Kräutersammeln nur vor, wenn passendes Futter da ist.
 bool TierVorrang=>versuch!=null&&versuch.phase>0||versuch!=null&&TierFutter(versuch.Art,false,out _);
 // Wunsch der Spiellogik, das Tierfenster für dieses Tier zu öffnen; die Oberfläche setzt ihn zurück.
 [NonSerialized]public int TierFenster;
 public bool TierAktionText(out string text){
  text=null;var v=versuch;if(!g.Bruch||probe)return false;
  if(v!=null){
   var w=Tierarten.Von(v.Art);
   if(FutterBereit(v))text="Futter auslegen   ·   "+w.name;
   else if(HandBereit(v))text="Hand ausstrecken   ·   "+w.name;
   else if(v.phase==Fangversuch.Probe)text=v.frisst?v.genutzt?"Gut so, warte":"Jetzt näher kommen":"Still halten";
  }
  if(text==null&&DorfNahe()==null){var t=TierBeiMir(2.3f);if(t!=null&&k.gefahr<=0)text="Versorgen   ·   "+t.name;}
  return text!=null;
 }
 internal void LueckeSetzen(string kennung,Tierart art,float bis,int mehr){
  var l=Bestand.luecken.Find(x=>x.kennung==kennung);
  if(l==null){if(Bestand.luecken.Count>=Tierbestand.MaxLuecken)Bestand.luecken.RemoveAt(0);l=new Tierlucke{kennung=kennung,art=(int)art};Bestand.luecken.Add(l);}
  l.bis=bis;l.folge+=mehr;geaendert=true;
 }
 // Sorgt dafür, dass Kleintiere zum Bestand passen; große Tiere kehren als neues Tier an ihren Platz zurück.
 void LueckenPruefen(){
  Kleintiere?.Abgleich(this);
  foreach(var t in grosswild)if(!TierFort(t.kennung)&&t.saat!=(int)TierSaat(t.kennung,Lueckenfolge(t.kennung)))WildNeu(t);
 }
 void Gefangen(){
  var z=versuch.ziel;versuch=null;beobachtet.Remove(z.kennung);
  var t=new Tierling{id=Bestand.folge++,art=(int)z.art,saat=z.saat,name=Tierarten.Von(z.art).name,kennung=z.kennung,mass=z.mass,ton=z.ton,satt=.7f,ruhe=.8f,seit=s.spielzeit};
  var ort=z.Ort;Bestand.tiere.Add(t);LueckeSetzen(z.kennung,z.art,s.spielzeit+LueckeTage*TierTag,1);
  if(z.art==Tierart.Hirsch)ReitUebernehmen(ort);
  else if(Bestand.begleiter==0||Begleittier.ohnmacht>0){Bestand.begleiter=t.id;beiMir=null;BegleiterAnlegen(ort);}
  Kleintiere?.Abgleich(this);TierNeu=TierFenster=t.id;geaendert=true;Anstoss("petal",ort,0x9be0a8,t.id);TierMeldung(Tierarten.Von(z.art).name+" vertraut dir.");
 }
 // Der gefangene Hirsch nimmt den Platz des Leihtiers ein: Sattel und Reiten bleiben, wie sie sind.
 void ReitUebernehmen(Vector2 ort){
  ReitOrtSichern();if(!k.reittierBekannt||Reitet)return;bool erster=k.reittierArt==0;if(!erster&&!k.reittierZweiBekannt)return;
  var andere=erster?k.reittierOrt2:k.reittierOrt;if(!g.Frei(ort,.95f,Offen)||(ort-andere).magnitude<ReitTierAbstand)return;
  if(erster){k.reittierOrt=ort;k.reittierErschoepfung=0;k.reitKraft=null;}else{k.reittierOrt2=ort;k.reittierErschoepfung2=0;k.reitKraft2=null;}
 }

 // ------------------------------------------------ Pflege
 public Tierling TierVon(int id)=>Bestand.tiere.Find(t=>t.id==id);
 public bool TierErreichbar(Tierling t){
  if(t==null)return false;if(t.Art==Tierart.Hirsch)return k.reittierBekannt&&(p.ort-(k.reittierArt==0?k.reittierOrt:k.reittierOrt2)).magnitude<6;
  if(t.id==Bestand.begleiter)return beiMir!=null&&(beiMir.ort-p.ort).magnitude<8;return Daheim||LagerOrt(t) is Vector2 q&&(q-p.ort).magnitude<8;
 }
 public Tierling TierBeiMir(float weite){
  Tierling best=null;if(beiMir!=null&&(beiMir.ort-p.ort).magnitude<weite){weite=(beiMir.ort-p.ort).magnitude;best=beiMir.zu;}
  foreach(var x in lagerTiere)if((x.ort-p.ort).magnitude<weite){weite=(x.ort-p.ort).magnitude;best=x.zu;}return best;
 }
 public bool TierNennen(int id,string name,out string grund){
  var t=TierVon(id);grund=t==null?"Dieses Tier ist nicht bei dir.":Eigenfigur.NameFehler(name);if(grund!=null)return false;
  t.name=Eigenfigur.Ordne(name);if(TierNeu==id)TierNeu=0;geaendert=true;grund=t.name+" hört jetzt auf diesen Namen.";return true;
 }
 public bool TierFuettern(int id,out string grund){
  var t=TierVon(id);if(!TierErreichbar(t)){grund="Geh näher zu dem Tier.";return false;}if(k.gefahr>0){grund="Nicht mitten im Kampf.";return false;}
  if(t.satt>.92f){grund=t.name+" ist satt.";return false;}if(!TierFutter(t.Art,true,out string was)){grund=t.name+" mag "+t.Werte.futter+". Das hast du nicht dabei.";return false;}
  t.satt=Min(1,t.satt+.5f);t.vertrauen=Min(1,t.vertrauen+.06f);geaendert=true;grund=t.name+" frisst "+was+".";return true;
 }
 public bool TierMitnehmen(int id,out string grund){
  var t=TierVon(id);if(t==null||t.Art==Tierart.Hirsch){grund="Dieses Tier folgt nicht zu Fuß.";return false;}if(!TierErreichbar(t)){grund="Geh dafür zum Lagerplatz des Tieres.";return false;}
  if(t.ohnmacht>0){grund=t.name+" muss sich erst erholen.";return false;}if(t.satt<.15f){grund=t.name+" ist hungrig und bleibt liegen.";return false;}if(t.ruhe<.15f){grund=t.name+" braucht erst Ruhe.";return false;}
  Vector2? von=null;foreach(var x in lagerTiere)if(x.zu==t)von=x.ort;Bestand.begleiter=id;beiMir=null;lagerTiere.Clear();BegleiterAnlegen(von);geaendert=true;grund=t.name+" begleitet dich.";return true;
 }
 public bool TierInsLager(int id,out string grund){
  var t=TierVon(id);if(t==null||Bestand.begleiter!=id){grund="Dieses Tier begleitet dich nicht.";return false;}Bestand.begleiter=0;beiMir=null;lagerTiere.Clear();geaendert=true;grund=t.name+" geht zurück ins Lager und ruht sich aus.";return true;
 }
 // Freilassen: das Tier kehrt an seinen alten Platz zurück und zählt wieder im Bestand der Wildnis.
 public bool TierFreilassen(int id,out string grund){
  var t=TierVon(id);if(t==null){grund="Dieses Tier ist nicht bei dir.";return false;}if(k.gefahr>0||t.Art==Tierart.Hirsch&&Reitet){grund="Das geht gerade nicht.";return false;}
  if(Bestand.begleiter==id){Bestand.begleiter=0;beiMir=null;}Bestand.tiere.Remove(t);lagerTiere.Clear();
  var l=Bestand.luecken.Find(x=>x.kennung==t.kennung);if(l!=null&&l.bis>s.spielzeit){l.bis=s.spielzeit;l.folge=Max(0,l.folge-1);}
  if(TierNeu==id)TierNeu=0;LueckenPruefen();geaendert=true;grund=t.name+" läuft zurück in die Wildnis.";return true;
 }
 void PflegeTick(float dt){
  if(Bestand.tiere.Count==0)return;
  for(int i=0;i<Bestand.tiere.Count;i++){
   var t=Bestand.tiere[i];bool mit=t.id==Bestand.begleiter,liegt=mit&&beiMir!=null&&beiMir.liegen>.8f;
   // Im Lager findet ein Tier das Nötigste selbst; unterwegs braucht es Futter von dir.
   if(mit)t.satt=Max(0,t.satt-dt/(5*TierTag));else if(t.satt>.35f)t.satt=Max(.35f,t.satt-dt/(10*TierTag));else t.satt=Min(.35f,t.satt+dt/(4*TierTag));
   t.ruhe=Clamp01(t.ruhe+dt*(!mit?1/200f:liegt?1/150f:-1/(4*TierTag)));
   if(t.ohnmacht>0){t.ohnmacht=Max(0,t.ohnmacht-dt);if(t.ohnmacht<=0){t.leben=Max(t.leben,.35f);if(mit)Sage(t.name+" ist wieder bei Kräften.");}}
   else if(t.leben<1&&t.satt>.1f&&k.gefahr<=0)t.leben=Min(1,t.leben+dt/90);
   t.vertrauen=Clamp(t.vertrauen+dt*(t.satt>.3f&&t.ruhe>.2f?1:-1.5f)/(12*TierTag),.1f,1);
   if(mit&&t.ohnmacht<=0&&(t.satt<=.01f||t.ruhe<=.01f)&&k.gefahr<=0){string grund=t.satt<=.01f?"hungrig":"erschöpft";Bestand.begleiter=0;beiMir=null;geaendert=true;TierMeldung(t.name+" ist "+grund+" und geht zurück ins Lager.");}
  }
 }

 // ------------------------------------------------ Begleiter und Tiere im Lager
 [NonSerialized]Grosstier beiMir;[NonSerialized]readonly List<Grosstier> lagerTiere=new List<Grosstier>();[NonSerialized]List<Vector2> lagerPlaetze;[NonSerialized]float beiMirRuhe,lagerTakt;
 [NonSerialized]public readonly int[] LagerGrund=new int[4];public int LagerPlatzzahl=>lagerPlaetze?.Count??-1;
 public IReadOnlyList<Grosstier> LagerTiere=>lagerTiere;
 Grosstier Koerper(Tierling t,Vector2 q)=>new Grosstier{art=t.Art,kennung="eigen-"+t.id,saat=t.saat,mass=t.mass,ton=t.ton,zu=t,ort=q,heim=q,ziel=q,los=(uint)t.saat+17,winkel=Winkel(p.ort-q),tat=Wildtat.Folgt,zeit=t.id*3.1f};
 bool TierStand(Vector2 q)=>g.Frei(q,.4f,Offen)&&Wasserreise.Tiefe(g,q)<.05f;
 Vector2 NebenMir(){
  for(int i=0;i<24;i++){var q=p.ort+Richtung(p.winkel+PI+(i%2==0?1:-1)*((i+1)/2)*.26f)*(i<12?3.2f:2.1f);if(TierStand(q)&&g.Direkt(p.ort,q,.36f,Offen))return q;}return p.ort;
 }
 void BegleiterAnlegen(Vector2? von=null){var t=Begleittier;beiMir=t==null||t.Art==Tierart.Hirsch?null:Koerper(t,von??NebenMir());beiMirRuhe=0;}
 void BegleiterTick(float dt){
  if(g.Bruch)LagerTick(dt);var t=Begleittier;if(t==null){beiMir=null;return;}if(beiMir==null||beiMir.zu!=t)BegleiterAnlegen();var b=beiMir;if(b==null)return;
  b.zeit+=dt;var w=t.Werte;
  if(t.ohnmacht>0){b.tempo=0;TierHaltung(b,dt,true,false,false,false);return;}
  float d=(p.ort-b.ort).magnitude;
  // Nach Heimkehr, Ritt oder festem Hindernis schließt das Tier außer Sicht wieder auf.
  if(d>42||b.stau>.9f&&d>14){b.ort=NebenMir();b.route.Clear();b.planAb=b.stau=b.tempo=0;d=(p.ort-b.ort).magnitude;}
  if(BegleiterKampfbereit&&WildhueterFuehrt!=null&&WildhueterFuehrt(t,b,dt)){TierHaltung(b,dt,false,false,false,true);return;}
  bool geht=false;Wache feind=null;float nah=9;foreach(var m in k.gegner)if(m.hp>0){float x=(m.ort-b.ort).magnitude;if(x<nah&&(m.alarm>0||x<5)){nah=x;feind=m;}}
  if(feind!=null){
   // Kein Gefährte des Wildhüters: das Tier hält sich aus dem Kampf heraus.
   var weg=(b.ort-feind.ort).normalized;var ziel=b.ort;for(int i=0;i<7&&ziel==b.ort;i++){var q=b.ort+Richtung(Winkel(weg)+(i%2==0?1:-1)*((i+1)/2)*.45f)*4;if(TierStand(q)&&g.Direkt(b.ort,q,.36f,Offen))ziel=q;}
   if(ziel!=b.ort)geht=TierGehe(b,ziel,w.lauf*.85f,dt);beiMirRuhe=0;TierHaltung(b,dt,false,false,true,false);if(!geht)b.tempo=MoveTowards(b.tempo,0,dt*9);return;
  }
  if(TierPlatzmachen(b,dt)){beiMirRuhe=0;TierHaltung(b,dt,false,false,true,false);return;}
  bool folgt=d>(b.tempo>.2f?2.3f:3.6f);
  if(folgt){float tempo=Clamp(tierTempo*1.08f+(d-3)*.55f,w.geh,w.lauf*(t.satt<.25f?.7f:1));geht=TierGehe(b,p.ort,tempo,dt,2.1f);beiMirRuhe=0;}
  if(!geht){b.tempo=MoveTowards(b.tempo,0,dt*9);beiMirRuhe+=tierTempo<.3f?dt:-beiMirRuhe;if(beiMirRuhe<6)TierDrehen(b,p.ort,dt);}
  bool liegt=beiMirRuhe>14;TierHaltung(b,dt,liegt,!liegt&&beiMirRuhe>6&&beiMirRuhe<11,beiMirRuhe>0&&beiMirRuhe<4,false);
 }
 Vector2? LagerOrt(Tierling t){foreach(var x in lagerTiere)if(x.zu==t)return x.ort;return null;}
 // Tiere ohne Begleitdienst liegen am Rand des Lagers oder dort, wo der Stall sie hinstellt.
 void LagerTick(float dt){
  lagerTakt-=dt;foreach(var x in lagerTiere){x.zeit+=dt;TierHaltung(x,dt,true,false,false,false);}
  if(lagerTakt>0&&lagerTiere.Count>0)return;lagerTakt=2;
  if(lagerPlaetze==null){
   lagerPlaetze=new List<Vector2>();
   for(int ring=0;ring<34&&lagerPlaetze.Count<Tierbestand.Hoechstens;ring++)for(int i=0;i<48&&lagerPlaetze.Count<Tierbestand.Hoechstens;i++){
    var q=g.altar.P+Richtung(i*.1309f+ring*.05f)*(10+ring*.9f);bool gut=true;void Nein(int n){gut=false;LagerGrund[n]++;}
    if(!TierStand(q)||!g.Frei(q,.6f,Offen))Nein(0);else if(g.Tor(q,3))Nein(1);
    if(gut)foreach(var w in g.roads)if(w.Breite(q)>-.4f){Nein(2);break;}if(gut)foreach(var e in g.shrines)if((e.P-q).magnitude<3.2f){Nein(3);break;}
    if(gut&&!lagerPlaetze.Exists(x=>(x-q).magnitude<2.1f))lagerPlaetze.Add(q);
   }
  }
  int n=0;var soll=new List<Tierling>();foreach(var t in Bestand.tiere)if(t.id!=Bestand.begleiter&&t.Art!=Tierart.Hirsch)soll.Add(t);
  lagerTiere.RemoveAll(x=>!soll.Contains(x.zu));
  foreach(var t in soll){
   var platz=Stallplatz?.Invoke(t);var da=lagerTiere.Find(x=>x.zu==t);if(da!=null&&platz==null)continue;
   while(platz==null&&n<lagerPlaetze.Count){var q=lagerPlaetze[n++];if(!lagerTiere.Exists(x=>x.zu!=t&&(x.ort-q).magnitude<1))platz=q;}
   if(platz==null)continue;
   if(da==null){da=Koerper(t,platz.Value);da.liegen=1;da.winkel=Winkel(platz.Value-g.altar.P)+.9f*Sin(t.id*2.3f);lagerTiere.Add(da);}else da.ort=platz.Value;
  }
 }
}
}
