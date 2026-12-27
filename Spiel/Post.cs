using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Z67 · Post im Einzelspiel. Briefe laufen nach Entfernung, Pakete fahren wirklich mit dem Handelswagen: steht der Wagen vor
// einem Baum oder im Schlamm, kommt auch das Paket später. Abgeholt wird an der Poststelle des Zielmarkts.
// Münzen und Ware wechseln nur in PostEinwerfen, PostHolen und PostAnkunft den Besitzer, jeweils genau einmal.
// stand: 0 unterwegs, 1 liegt bereit, 2 abgeschlossen. ort: Markt, an dem das Paket gerade liegt; -1 auf dem Wagen reise.
[Serializable] public sealed class PostSendung {
 public int id,stand,ware=-1,menge,gold,nachnahme,von,nach,ort,reise,bezug,wunschWare=-1,wunschMenge;
 public string art="brief",vonName="",betreff="",text="";public bool anSpieler,vonSpieler,gelesen,abgeholt;public float gesendet,zustellung,frist;
 public bool Paket=>ware>=0;public bool Anhang=>!abgeholt&&(ware>=0||gold>0);
}
[Serializable] public sealed class PostStand {public int version=1,folge=1;public float anfrageAb;public List<PostSendung> liste=new List<PostSendung>();}
public sealed partial class Chronik {public string post;}
public partial class Fahrt {
 public const int PostPorto=1,PostMenge=6,PostKiste=12,PostOffen=40;public const float PostTempo=3.2f;
 public static float PostFrist=>12*TalfaunaTal.TagLaenge;
 PostStand post;float postTakt;public bool PostSpeicherOk{get;private set;}=true;
 public PostStand Post{get{if(post==null)PostLaden();return post;}}

 // ------------------------------------------------ Speichern
 void PostLaden(){
  PostSpeicherOk=true;post=new PostStand();if(string.IsNullOrEmpty(s.post))return;PostStand d=null;try{d=JsonUtility.FromJson<PostStand>(s.post);}catch(Exception){}
  if(!PostGueltig(d)){PostSpeicherOk=false;Ablauf.Log("Post nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}post=d;
 }
 public void PostSichern(){if(PostSpeicherOk&&post!=null&&(post.liste.Count>0||post.folge>1||post.anfrageAb>0))s.post=JsonUtility.ToJson(post);}
 public static bool PostGueltig(PostStand d){
  if(d==null||d.version!=1||d.folge<1||d.liste==null||d.liste.Count>200||!DorfZahl(d.anfrageAb,0,1e9f))return false;var ids=new HashSet<int>();
  foreach(var x in d.liste)if(x==null||x.id<1||x.id>=d.folge||!ids.Add(x.id)||x.stand<0||x.stand>2||x.ware<-1||x.ware>5||x.menge<0||x.menge>PostMenge||x.ware>=0!=x.menge>0||x.gold<0||x.gold>1000000||x.nachnahme<0||x.nachnahme>1000000||
   x.von<0||x.von>4||x.nach<0||x.nach>4||x.ort<-1||x.ort>4||x.wunschWare<-1||x.wunschWare>5||x.wunschMenge<0||x.wunschMenge>PostMenge||x.betreff==null||x.betreff.Length>60||x.text==null||x.text.Length>1000||x.vonName==null||x.vonName.Length>60||
   !DorfZahl(x.gesendet,0,1e9f)||!DorfZahl(x.zustellung,0,1e9f)||!DorfZahl(x.frist,0,1e9f))return false;
  return true;
 }
 public PostSendung PostVon(int id)=>Post.liste.Find(x=>x.id==id);

 // ------------------------------------------------ Poststellen
 // Markt, an dessen Poststelle die Figur gerade steht; -1 wenn keine in Reichweite ist.
 public int PostStelle(){if(!g.Bruch||probe||p.hp<=0||k.gefahr>0||!PostSpeicherOk)return -1;for(int i=0;i<5;i++)if(MarktOrt(i)&&(i!=4||VorortKraftArbeitet())&&Vector2.Distance(p.ort,MarktPosition(i))<=8)return i;return -1;}
 // Was die Figur hier wissen kann: Sendungen, die an dieser Stelle für sie liegen, und was sie selbst aufgegeben hat.
 public List<PostSendung> PostHier(int ort){var l=new List<PostSendung>();foreach(var x in Post.liste)if(x.anSpieler&&x.stand>=1&&x.nach==ort)l.Add(x);l.Sort((a,b)=>b.zustellung!=a.zustellung?b.zustellung.CompareTo(a.zustellung):b.id-a.id);return l;}
 public List<PostSendung> PostAufgegeben(){var l=Post.liste.FindAll(x=>x.vonSpieler&&x.stand<2);l.Sort((a,b)=>b.id-a.id);return l;}
 public int PostUngelesen(int ort){int n=0;foreach(var x in Post.liste)if(x.anSpieler&&x.stand==1&&x.nach==ort&&(!x.gelesen||x.Anhang))n++;return n;}
 float PostLaufzeit(int von,int nach)=>von==nach?5:20+Vector2.Distance(MarktPosition(von),MarktPosition(nach))*1.3f/PostTempo;
 // Der Wagen fährt 0–1–2 und von 2 nach 3 oder 4. Ein Paket steigt nur ein, wenn die Fahrt es dem Ziel näherbringt.
 static int PostEtappen(int a,int b){if(a==b)return 0;if(a>2&&b>2)return 2;if(a>2)return 3-b;if(b>2)return 3-a;return Mathf.Abs(a-b);}

 // ------------------------------------------------ Aufgeben
 PostSendung PostEinwerfen(PostSendung x){
  x.id=Post.folge++;x.gesendet=FolgenZeit;x.ort=x.von;x.zustellung=x.Paket?0:FolgenZeit+PostLaufzeit(x.von,x.nach);post.liste.Add(x);geaendert=true;return x;
 }
 bool PostAnnehmen(int ziel,int ware,int menge,out int ort,out string text){
  ort=PostStelle();if(ort<0){text="Post gibst du an einem Markt auf.";return false;}
  if(!MarktOrt(ziel)||ziel==ort){text="Wähle einen anderen Markt als Ziel.";return false;}
  if(ware<0||ware>5||menge<1||menge>PostMenge){text="Ein Paket fasst höchstens "+PostMenge+" Stück. Größere Mengen brauchen einen eigenen Wagen.";return false;}
  if(PostAufgegeben().Count>=PostOffen||Post.liste.Count>=150){text="Es sind schon sehr viele Sendungen von dir unterwegs.";return false;}
  if(Markt.muenzen<PostPorto){text="Für das Porto fehlt eine Münze.";return false;}text="";return true;
 }
 // Paket: entweder postlagernd für dich selbst oder an den Markt, der es bei Ankunft zum dortigen Preis bezahlt.
 public bool PostPaket(int ziel,int ware,int menge,bool verkaufen,out string text){
  if(!PostAnnehmen(ziel,ware,menge,out int ort,out text))return false;if(s.vorrat[ware]<menge){text="So viel "+Jagdstoffe[ware]+" hast du nicht bei dir.";return false;}
  s.vorrat[ware]-=menge;Markt.muenzen-=PostPorto;
  PostEinwerfen(new PostSendung{art="paket",von=ort,nach=ziel,ware=ware,menge=menge,vonSpieler=true,anSpieler=!verkaufen,vonName=FigurenName,betreff=menge+" × "+Jagdstoffe[ware],text=verkaufen?"Zum Verkauf gegen Nachnahme.":"Postlagernd für dich."});
  text="Aufgegeben. Der nächste Wagen Richtung "+MarktName(ziel)+" nimmt das Paket mit.";return true;
 }
 // Bestellbrief: der Zielmarkt packt aus seinem wirklichen Bestand ein Paket, das du bei Abholung bezahlst.
 public bool PostBestellen(int ziel,int ware,int menge,out string text){
  if(!PostAnnehmen(ziel,ware,menge,out int ort,out text))return false;Markt.muenzen-=PostPorto;
  PostEinwerfen(new PostSendung{von=ort,nach=ziel,vonSpieler=true,wunschWare=ware,wunschMenge=menge,vonName=FigurenName,betreff="Bestellung "+menge+" × "+Jagdstoffe[ware],text="Bitte per Nachnahme hierher schicken."});
  text="Die Bestellung ist unterwegs nach "+MarktName(ziel)+". Bezahlt wird bei Abholung.";return true;
 }

 // ------------------------------------------------ Abholen
 PostSendung PostMeine(int id,out string text){
  int ort=PostStelle();var x=PostVon(id);text="";if(ort<0){text="Abgeholt wird an der Poststelle am Markt.";return null;}
  if(x==null||!x.anSpieler||x.stand!=1||x.nach!=ort){text="Diese Sendung liegt hier nicht.";return null;}return x;
 }
 public bool PostLesen(int id){var x=PostMeine(id,out _);if(x==null||x.gelesen)return x!=null;x.gelesen=true;if(!x.Anhang){x.stand=2;x.zustellung=FolgenZeit;}geaendert=true;return true;}
 // Der Anhang geht ganz über oder bleibt ganz liegen.
 public bool PostHolen(int id,out string text){
  var x=PostMeine(id,out text);if(x==null)return false;if(!x.Anhang){text="Der Anhang ist schon abgeholt.";return false;}
  if(x.nachnahme>Markt.muenzen){text="Die Nachnahme kostet "+x.nachnahme+" Münzen. So viele hast du nicht.";return false;}
  if(x.ware>=0&&s.vorrat[x.ware]>9999-x.menge||x.gold>int.MaxValue-Markt.muenzen){text="Dafür ist bei dir kein Platz. Die Sendung bleibt liegen.";return false;}
  if(x.ware>=0)s.vorrat[x.ware]+=x.menge;Markt.muenzen+=x.gold-x.nachnahme;x.abgeholt=x.gelesen=true;x.stand=2;x.zustellung=FolgenZeit;geaendert=true;
  text=(x.ware>=0?x.menge+" × "+Jagdstoffe[x.ware]+" erhalten":x.gold+" Münzen erhalten")+(x.nachnahme>0?", "+x.nachnahme+" Münzen bezahlt.":".");return true;
 }
 public bool PostZurueck(int id,out string text){
  var x=PostMeine(id,out text);if(x==null)return false;if(!x.Paket||x.abgeholt||x.bezug!=0||x.vonSpieler){text="Nur ein ungeöffnetes Paket von anderen geht zurück.";return false;}
  PostRuecksendung(x,"Die Annahme wurde abgelehnt.");text="Das Paket geht zurück.";return true;
 }
 // Genau eine Rücksendung: der Inhalt zieht in eine neue Sendung um, die alte ist leer. Rücksendungen verfallen nicht mehr.
 void PostRuecksendung(PostSendung x,string grund){
  x.abgeholt=x.gelesen=true;x.stand=2;x.zustellung=FolgenZeit;
  PostEinwerfen(new PostSendung{art="ruecksendung",von=x.nach,nach=x.von,ware=x.ware,menge=x.menge,gold=x.gold,bezug=x.id,anSpieler=x.vonSpieler,vonName=MarktName(x.nach),betreff=Kurz("Zurück: "+x.betreff,60),text=grund});
 }
 static string Kurz(string t,int n)=>t.Length<=n?t:t.Substring(0,n);

 // ------------------------------------------------ Wagen
 // Liegt am Halt ein Paket, das über den Nachbarmarkt näher ans Ziel kommt, geht diese Fahrt vor.
 bool PostWartet(int ort,int nachbar){if(PostSpeicherOk)foreach(var x in Post.liste)if(x.stand==0&&x.Paket&&x.ort==ort&&PostEtappen(nachbar,x.nach)<PostEtappen(ort,x.nach))return true;return false;}
 void PostVerladen(Handelsroute r){
  if(!PostSpeicherOk)return;int voll=0;foreach(var x in Post.liste){if(x.stand!=0||!x.Paket||x.ort!=r.Start||PostEtappen(r.Ziel,x.nach)>=PostEtappen(r.Start,x.nach)||voll+x.menge>PostKiste)continue;x.ort=-1;x.reise=r.HandelsNr;voll+=x.menge;geaendert=true;}
 }
 void PostAusladen(Handelsroute r){
  if(!PostSpeicherOk)return;foreach(var x in Post.liste)if(x.stand==0&&x.ort==-1&&x.reise==r.HandelsNr){x.ort=r.Ziel;x.reise=0;geaendert=true;}
 }

 // ------------------------------------------------ Zustellen
 void PostTick(float dt){
  if(!g.Bruch||probe||!PostSpeicherOk||(postTakt-=dt)>0)return;postTakt=1;float jetzt=FolgenZeit;var l=Post.liste;
  for(int i=l.Count-1;i>=0;i--){var x=l[i];
   if(x.stand==2){if(jetzt-x.zustellung>2*TalfaunaTal.TagLaenge)l.RemoveAt(i);continue;}
   if(x.stand==1){
    if(x.frist<=0||jetzt<x.frist)continue;if(x.Paket)PostRuecksendung(x,"Das Paket wurde nicht rechtzeitig abgeholt.");else if(x.gold==0){x.stand=2;x.zustellung=jetzt;}geaendert=true;continue;}
   if(!MarktOrt(x.nach))continue;
   if(x.Paket){
    // Wer kein passendes Fahrzeug mehr zu erwarten hat, verliert nichts: ein Paket ohne Wagen wartet am Aufgabeort.
    if(x.ort==-1&&!Markt.routen.Exists(r=>r.HandelsNr==x.reise)){x.ort=Markt.standort;x.reise=0;geaendert=true;}
    if(x.ort!=x.nach)continue;
   }else if(jetzt<x.zustellung)continue;
   PostAnkunft(x,jetzt);
  }
  PostAnfragen(jetzt);
 }
 void PostAnkunft(PostSendung x,float jetzt){
  if(x.anSpieler){x.stand=1;x.zustellung=jetzt;x.frist=x.bezug!=0||x.gold>0&&!x.Paket?0:jetzt+PostFrist;geaendert=true;return;}
  if(x.nach==4&&!VorortKraftArbeitet())return;int ort=x.nach;string hier=MarktName(ort);
  if(x.wunschWare>=0){
   int w=x.wunschWare,n=x.wunschMenge;x.stand=2;x.zustellung=jetzt;geaendert=true;
   if(MarktVerfuegbar(ort,w)<n){PostEinwerfen(new PostSendung{von=ort,nach=x.von,anSpieler=true,vonName=hier,betreff="Leider nicht vorrätig",text="Von "+Jagdstoffe[w]+" haben wir gerade nur "+MarktVerfuegbar(ort,w)+" Stück frei. Wir konnten die Bestellung nicht packen."});return;}
   int preis=MarktPreis(ort,w)*n;Markt.bestand[ort*6+w]-=n;
   PostEinwerfen(new PostSendung{art="paket",von=ort,nach=x.von,ware=w,menge=n,nachnahme=preis,anSpieler=true,vonName=hier,betreff=n+" × "+Jagdstoffe[w],text="Deine Bestellung. Zu zahlen bei Abholung: "+preis+" Münzen."});return;
  }
  if(!x.Paket){x.stand=2;x.zustellung=jetzt;geaendert=true;return;}
  int lager=ort*6+x.ware;if(Markt.bestand[lager]>9999-x.menge){PostRuecksendung(x,"Das Lager ist voll.");return;}
  int gold=0;for(int i=0;i<x.menge;i++){if(x.vonSpieler)gold+=MarktVerkaufspreis(ort,x.ware);if(x.vonSpieler&&BedarfMarktNimmt(ort,x.ware)>0)BedarfMarktLieferung();else Markt.bestand[lager]++;}
  x.abgeholt=true;x.stand=2;x.zustellung=jetzt;geaendert=true;
  if(gold>0)PostEinwerfen(new PostSendung{von=ort,nach=x.von,gold=gold,anSpieler=true,vonName=hier,betreff="Bezahlt: "+x.betreff,text="Die Ware ist angekommen. Hier ist der Erlös."});
 }
 // Fehlt einem Markt etwas, schreibt er. So erfährt die Figur von der Knappheit durch einen Brief und nicht durch Allwissen.
 void PostAnfragen(float jetzt){
  if(jetzt<post.anfrageAb)return;post.anfrageAb=jetzt+TalfaunaTal.TagLaenge*.5f;
  if(post.liste.Exists(x=>x.art=="anfrage"&&x.stand<2))return;
  for(int ort=1;ort<5;ort++)if(MarktOrt(ort)&&(ort!=4||VorortKraftArbeitet()))for(int w=0;w<6;w++)if(MarktVerfuegbar(ort,w)<=1){
   PostEinwerfen(new PostSendung{art="anfrage",von=ort,nach=0,anSpieler=true,vonName=MarktName(ort),betreff="Uns fehlt "+Jagdstoffe[w],text="Bei uns ist "+Jagdstoffe[w]+" knapp. Wir zahlen im Augenblick "+MarktVerkaufspreis(ort,w)+" Münzen je Stück. Ein Paket mit dem Wagen genügt."});post.anfrageAb=jetzt+3*TalfaunaTal.TagLaenge;return;}
 }
}
}
