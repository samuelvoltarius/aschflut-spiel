using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Z65: ein Tagebuch über alle vorhandenen Aufträge. Es besitzt die bisherigen Aufträge nicht, sondern liest sie:
// Hauptweg (Buch.cs), Nebenaufträge (Auftrag.cs), Herkunft (Herkunftsweg.cs), vermisste Lieferung und Bote
// (Marktbedarf.cs, Botengang.cs) sowie die Baustelle. Eigen sind nur die kleinen Aufträge einzelner Bewohner.
// Persönliches (Notizen, Pause, Lohn) liegt hier; der Zustand der Welt bleibt bei seinem Eigentümer.
public enum Auftragsart {Haupt,Erinnerung,Neben,Herkunft,Klasse,Beruf,Gruppe,Wiederholbar}
[Serializable] public sealed class AuftragsNachricht {public string text,quelle;public float zeit;}
[Serializable] public sealed class AuftragsNotiz {public string id;public bool pause;public List<AuftragsNachricht> post=new List<AuftragsNachricht>();}
// stand: 1 offen, 2 pausiert, 3 erledigt, 4 gescheitert, 5 ohne eigenes Zutun gelöst
[Serializable] public sealed class AuftragsFall {
 public string id,thema,geber,grund,vorgaenger,geteiltVon,empfaenger;public int stand=1,zahl,soll,weg,lohn;public bool lohnOffen;public float zeit;
}
[Serializable] public sealed class AuftragsStand {
 public int version=1;public string verfolgt="";public List<AuftragsNotiz> notizen=new List<AuftragsNotiz>();public List<AuftragsFall> faelle=new List<AuftragsFall>();
 public List<string> belohnt=new List<string>(); // jeder Lohn höchstens einmal je Profil, auch nach erneutem Beitritt
}
[Serializable] sealed class AuftragsEinladung {public int version=1;public string id,thema,geber,von;public int soll,lohn;}
// Fertig aufbereitete Zeile für die Anzeige; enthält nur, was die Spielfigur wissen kann.
public sealed class AuftragsZeile {
 public string id,titel,geber,voraussetzung,lohn,empfaenger,alternativen,welt="",naechstes="";public Auftragsart art;public int stand;public Vector2? ort;public AuftragsNachricht nachricht;
 public List<string> ziele=new List<string>();public List<bool> fertig=new List<bool>();public bool pausierbar,teilbar;public int neben=-1;
}
public sealed partial class Chronik {public string auftragsbuch;}
public partial class Fahrt {
 public static readonly string[] AuftragsartNamen={"Hauptgeschichte","Deine Geschichte","Nebenauftrag","Herkunft","Klasse","Beruf","Gruppe","Wiederholbar"};
 public static readonly string[] AuftragsstandNamen={"Verfügbar","Offen","Pausiert","Erledigt","Gescheitert","Ohne dich gelöst"};
 public AuftragsStand Auftragsbuch{get;private set;}public bool AuftragsbuchOk{get;private set;}=true;
 float auftragTakt;string angebotVon,angebotThema;float angebotBis;
 AuftragsStand BuchDa(){if(Auftragsbuch==null)AuftragsbuchLaden();return Auftragsbuch;}
 void AuftragsbuchLaden(){
  AuftragsbuchOk=true;Auftragsbuch=new AuftragsStand();if(string.IsNullOrEmpty(s.auftragsbuch))return;AuftragsStand d=null;try{d=JsonUtility.FromJson<AuftragsStand>(s.auftragsbuch);}catch(Exception){}
  if(!AuftragsbuchGueltig(d)){AuftragsbuchOk=false;Ablauf.Log("Auftragsbuch nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}Auftragsbuch=d;
 }
 public void AuftragsbuchSichern(){if(AuftragsbuchOk&&Auftragsbuch!=null&&(Auftragsbuch.notizen.Count>0||Auftragsbuch.faelle.Count>0))s.auftragsbuch=JsonUtility.ToJson(Auftragsbuch);}
 public static bool AuftragsbuchGueltig(AuftragsStand d){
  if(d==null||d.version!=1||d.notizen==null||d.faelle==null||d.belohnt==null||d.notizen.Count>512||d.faelle.Count>256||d.belohnt.Count>4096)return false;var ids=new HashSet<string>();
  foreach(var x in d.notizen)if(x==null||string.IsNullOrEmpty(x.id)||x.post==null||x.post.Contains(null))return false;
  foreach(var x in d.faelle)if(x==null||string.IsNullOrEmpty(x.id)||!ids.Add(x.id)||x.stand<1||x.stand>5||x.zahl<0||x.soll<0||x.lohn<0||!DorfBekannt(x.geber))return false;if(d.verfolgt==null)d.verfolgt="";return true;
 }
 AuftragsNotiz Notiz(string id,bool anlegen=false){foreach(var x in BuchDa().notizen)if(x.id==id)return x;if(!anlegen)return null;var n=new AuftragsNotiz{id=id};Auftragsbuch.notizen.Add(n);return n;}
 void AuftragPost(string id,string text,string quelle){var n=Notiz(id,true);if(n.post.Count>0&&n.post[n.post.Count-1].text==text)return;n.post.Add(new AuftragsNachricht{text=text,quelle=quelle,zeit=FolgenZeit});if(n.post.Count>8)n.post.RemoveAt(0);geaendert=true;}
 public AuftragsFall Fall(string id){foreach(var x in BuchDa().faelle)if(x.id==id)return x;return null;}

 // ------------------------------------------------ Lesen
 public List<AuftragsZeile> Auftragszeilen(){
  var l=new List<AuftragsZeile>();if(g==null||!g.Bruch||probe)return l;BuchDa();
  var haupt=Wegweiser(true);l.Add(Zeile(new AuftragsZeile{id="haupt",art=Auftragsart.Haupt,titel=haupt.titel,geber="Eigener Weg",voraussetzung="Keine. Dieser Weg bleibt immer offen.",stand=k.gewonnen?3:1,ort=haupt.p,naechstes=haupt.hinweis,lohn="Der Weg durch den Glockenbruch",empfaenger="Du",alternativen="Die beiden Siegel lassen sich in beliebiger Reihenfolge holen."},
   new[]{"Glutpanzer besiegen","Nebelflügel besiegen","Kronenhirsch besiegen"},new[]{k.tot[0],k.tot[1],k.gewonnen},haupt.hinweis,"Eigene Beobachtung"));
  ErinnerungZeilen(l);
  string[] neben1={"3 Schmelzherzen am Fundort","3 Gischtperlen am Fundort","2 Kronensplitter und ein Gewandstück"},neben2={"Bei Vesper: "+VesperLohn(0),"Bei Vesper: "+VesperLohn(1),"Vesper muss den Klöppel zuerst richten."};
  for(int i=0;i<3;i++){int st=AuftragStufe(i);if(st==0&&!NebenBekannt(i))continue;var z=AuftragZiel(i);int hat=Mathf.Min(Haben(2*i),auftragMenge[i]);
   var zeile=new AuftragsZeile{id="neben."+i,neben=i,art=Auftragsart.Neben,titel=buch.records[i].name,geber="Spur am Fundort",voraussetzung="Die Spur am Fundort lesen.",stand=st==3?3:st==0?0:1,ort=z.p,naechstes=z.hinweis,lohn=neben1[i],empfaenger="Du, beim Ablegen",alternativen=neben2[i],pausierbar=true,teilbar=st<3};
   l.Add(Zeile(zeile,i==2?new[]{"Spur lesen","2 Sichelhorn ("+(st>=2?2:hat)+" / 2)","Klöppel bei Vesper richten","Klöppel einhängen"}:new[]{"Spur lesen",auftragMenge[i]+" × "+Jagdstoffe[2*i]+" ("+(st==3?auftragMenge[i]:hat)+" / "+auftragMenge[i]+")","Am Fundort oder bei Vesper abgeben"},
    i==2?new[]{st>0,st>=2||hat>=2,st>=2,st==3}:new[]{st>0,st==3||hat>=auftragMenge[i],st==3},st==0?null:st==3?"Abgeschlossen.":AuftragLesetext(i),st>=2&&i==2?"Vesper":"Spur am Fundort"));}
  if(s.herkunft>=0&&s.herkunft<Herkunftsweg.Anzahl){var h=Herkunftsweg.Zustand(this);string text=Herkunftsweg.Hinweis(this)??"";int c=text.IndexOf(": ",StringComparison.Ordinal);string kopf=c>0?text.Substring(0,c):"Herkunft";if(c>0)text=text.Substring(c+2);int punkt=kopf.LastIndexOf(" · ",StringComparison.Ordinal);if(punkt>=0)kopf=kopf.Substring(punkt+3);
   l.Add(Zeile(new AuftragsZeile{id="herkunft",art=Auftragsart.Herkunft,titel=kopf,geber=RufHerkunft,voraussetzung="Herkunft "+RufHerkunft+".",stand=h.stufe==2?3:h.stufe,ort=Herkunftsweg.Zielort(this),naechstes=text,lohn="1 "+Herkunftsweg.Lohn(s.herkunft),empfaenger="Du, am Ort",alternativen="Zwei Wege, einer genügt.",pausierbar=true},
    new[]{"Am Ort beginnen","Einen der zwei Wege erfüllen","Am Ort abschließen"},new[]{h.stufe>0,h.stufe==2||(h.spur&3)!=0,h.stufe==2},h.stufe==0?null:text,"Überlieferung deines Volkes"));}
  LieferungZeile(l);BotenZeile(l);BauZeile(l);StoerungZeilen(l);KettenAuftragszeilen(l);
  foreach(var x in Auftragsbuch.faelle)l.Add(FallZeile(x));
  return l;
 }
 AuftragsZeile Zeile(AuftragsZeile z,string[] ziele,bool[] fertig,string text,string quelle){
  z.ziele.AddRange(ziele);z.fertig.AddRange(fertig);var n=Notiz(z.id);if(n!=null&&n.pause&&z.stand==1)z.stand=2;
  z.nachricht=n!=null&&n.post.Count>0?n.post[n.post.Count-1]:text==null?null:new AuftragsNachricht{text=text,quelle=quelle,zeit=-1};return z;
 }
 // Unbekannte Fundorte verrät das Buch nicht, bis man in ihre Nähe kam oder Vesper davon erzählt hat.
 bool NebenBekannt(int nr)=>e.verfolge==nr||k.offen!=null&&k.offen.Length>5&&k.offen[5];
 void LieferungZeile(List<AuftragsZeile> l){
  var b=s.markt?.bedarf;if(b==null)return;string id="lieferung."+b.Reise;bool persoenlich=b.Status==2||b.Status==3||Notiz(id)!=null;if(!persoenlich)return;
  int stand=b.Status==4?b.Geholfen?3:5:b.Status==5?5:b.Status>=2?1:2;string ort=MarktName(b.Ziel);
  l.Add(Zeile(new AuftragsZeile{id=id,art=Auftragsart.Wiederholbar,titel="Die vermisste Lieferung",geber="Bewohner in "+ort,voraussetzung="Eine Lieferung ist ausgeblieben.",stand=stand,ort=b.Status==2?b.Sichtung:BedarfBewohnerOrt(),
   naechstes=b.Status==2?"Suche an der letzten bekannten Stelle nach dem Wagen.":b.Status==3?BedarfGrund():b.Status==1?"Nimm den Auftrag beim Bewohner wieder auf.":b.Geholfen&&!b.LohnGebucht?"Hol deinen Lohn beim Bewohner ab.":"Hilf bei der nächsten Lieferung oder hör dir an, was geschehen ist.",
   lohn="15 Münzen aus der Kasse des Bewohners",empfaenger=b.LohnGebucht?"Du hast ihn erhalten":b.Geholfen?"Steht dir zu":"Wer hilft",alternativen="Dem Händler helfen oder "+BedarfWareName(b)+" selbst besorgen.",welt=b.Status>=4?(b.Offen==0?"Die Ware ist in "+ort+" angekommen"+(b.Geholfen?".":", ohne deine Hilfe."):"Der Bedarf ist gedeckt."):"In "+ort+" fehlen noch "+b.Offen+" × "+BedarfWareName(b)+".",pausierbar=b.Status==2||b.Status==3},
   new[]{"Auftrag annehmen","Spur finden","Ursache klären","Ware liefern"},new[]{b.Status>=2,b.Spur||b.Status>=3,b.Status>=3,b.Status>=4},null,""));
 }
 void BotenZeile(List<AuftragsZeile> l){
  var b=Bote;if(b==null||!b.angenommen&&!b.gefunden)return;string wer=DorfName(BoteAkteur(b));if(!DorfBekannt(BoteAkteur(b)))wer="Der Bote";
  l.Add(Zeile(new AuftragsZeile{id="bote."+b.id,art=Auftragsart.Wiederholbar,titel="Der ausgebliebene Bote",geber="Auftraggeber der Lieferung",voraussetzung="Ein Bote ist nicht zurückgekehrt.",stand=b.phase==3?b.gefunden?3:5:1,ort=b.phase==3||b.gefunden?BedarfBewohnerOrt():b.sichtung,
   naechstes=b.phase==3?b.gefunden&&!b.lohn?"Hol deinen Lohn beim Auftraggeber ab.":"Nichts mehr zu tun.":b.gefunden?wer+" ist versorgt und geht heim.":"Suche an der letzten bekannten Stelle.",lohn="15 Münzen aus der Kasse des Auftraggebers",empfaenger=b.lohn?"Du hast ihn erhalten":b.gefunden?"Steht dir zu":"Wer den Boten findet",
   alternativen="Bewohner suchen ebenfalls. Fällt der Bote aus, bleibt die Lieferung selbst eine Aufgabe.",welt=b.phase==3?wer+" ist zurück.":b.gefunden?wer+" ist auf dem Heimweg.":wer+" wird vermisst."},new[]{"Den Boten finden","Heimkehr abwarten"},new[]{b.gefunden,b.phase==3},null,""));
 }
 void BauZeile(List<AuftragsZeile> l){
  var b=AktuelleBaustelle;if(b==null||b.status==4)return;var sied=SiedlungId(b.siedlung);bool gruppe=(SiedlungsProfilFinden(b.siedlung)?.gruppe??0)>0;
  l.Add(Zeile(new AuftragsZeile{id="bau."+b.siedlung+"."+b.id,art=gruppe?Auftragsart.Gruppe:Auftragsart.Beruf,titel="Baustelle"+(sied!=null&&!string.IsNullOrEmpty(sied.name)?" in "+sied.name:""),geber=gruppe?"Deine Gruppe":"Eigene Siedlung",voraussetzung="Eine angelegte Baustelle.",stand=1,ort=sied!=null?(Vector2?)new Vector2(sied.x,sied.z):null,naechstes="Baustoffe bringen und die Arbeit einteilen.",lohn="Das fertige Gebäude",empfaenger=gruppe?"Die Gruppe":"Deine Siedlung",alternativen="Selbst bauen oder Bewohner beauftragen."},new[]{"Bau abschließen"},new[]{false},null,""));
 }
 AuftragsZeile FallZeile(AuftragsFall x){
  bool brot=x.thema=="brot";var o=DorfOrt(x.geber);bool offen=x.stand==1||x.stand==2;string geber=DorfName(x.geber);string vertreter=offen?AuftragVertreter(x):x.geber;
  var z=new AuftragsZeile{id=x.id,art=brot?Auftragsart.Wiederholbar:Auftragsart.Klasse,titel=brot?"Brot für: "+geber:FallTitel(x),geber=geber+(x.geteiltVon!=""&&x.geteiltVon!=null?" · geteilt":""),voraussetzung=brot?geber+" hat Hunger und kein Brot.":x.vorgaenger!=null&&x.vorgaenger!=""?"Der erste Versuch ist gescheitert.":"Kampfart "+StilName()+".",stand=x.stand,
   ort=vertreter==null?o:DorfOrt(vertreter),lohn=x.lohn>0?x.lohn+" Münzen":"Dank und Vertrauen",empfaenger=x.lohnOffen?"Steht dir zu, die Kasse ist leer":!string.IsNullOrEmpty(x.empfaenger)?x.empfaenger:"Du, bei "+(vertreter==null?geber:DorfName(vertreter)),teilbar=offen&&!brot,pausierbar=offen,
   alternativen=brot?"Ein eigenes Brot geben oder das Geld für eines.":"Siege vor Zeugen, oder 2 Jagdstoffe als Beleg, wenn niemand zusah."};
  z.naechstes=x.lohnOffen?"Frag "+geber+" später noch einmal nach dem Lohn.":!offen?(x.grund??""):vertreter!=null&&vertreter!=x.geber?geber+" fällt gerade aus. Sprich mit: "+DorfName(vertreter)+".":brot?"Sprich mit "+geber+", wenn du Brot oder Münzen dabeihast.":x.zahl>=x.soll?"Sprich mit "+geber+".":"Besiege Gegner, während Bewohner zusehen.";
  return Zeile(z,brot?new[]{"Brot oder Geld übergeben"}:new[]{"Bezeugte Siege ("+Mathf.Min(x.zahl,x.soll)+" / "+x.soll+")","Bei "+geber+" melden"},brot?new[]{x.stand==3}:new[]{x.zahl>=x.soll||x.stand==3,x.stand==3},null,"");
 }
 string StilName(){string n=Herkunft.Klasse(s.stil);return n.Length>0?n:"Freie Hand";}
 string FallTitel(AuftragsFall x)=>"Probe der Kampfart: "+StilName()+(string.IsNullOrEmpty(x.vorgaenger)?"":", zweiter Anlauf");

 // ------------------------------------------------ Verfolgen, pausieren, wiederaufnehmen, teilen
 public bool AuftragsbuchVerfolgen(string id){
  BuchDa();if(id!=null&&id.StartsWith("neben.",StringComparison.Ordinal)){int nr=id[6]-'0';bool an=AuftragVerfolgen(nr);Auftragsbuch.verfolgt="";return an;}
  e.verfolge=-1;geaendert=true;if(Auftragsbuch.verfolgt==id||id=="haupt"){Auftragsbuch.verfolgt="";return false;}Auftragsbuch.verfolgt=id??"";return true;
 }
 public bool AuftragsbuchVerfolgt(string id)=>id!=null&&(id.StartsWith("neben.",StringComparison.Ordinal)?e.verfolge==id[6]-'0':id=="haupt"?e.verfolge<0&&BuchDa().verfolgt=="":BuchDa().verfolgt==id);
 // Das verfolgte Ziel für Wegweiser und Karte; null, wenn der Auftrag beendet, pausiert oder unbekannt ist.
 // Der Wegweiser fragt in jedem Bild; berechnet wird höchstens dreimal je Sekunde.
 Ziel? auftragsZiel;string auftragsZielId;float auftragsZielAb;
 Ziel? AuftragsbuchZiel(){string id=Auftragsbuch?.verfolgt;if(string.IsNullOrEmpty(id))return null;if(id==auftragsZielId&&k.zeit>=auftragsZielAb&&k.zeit<auftragsZielAb+.33f)return auftragsZiel;auftragsZielId=id;auftragsZielAb=k.zeit;return auftragsZiel=AuftragsbuchZielNeu();}
 Ziel? AuftragsbuchZielNeu(){if(string.IsNullOrEmpty(Auftragsbuch?.verfolgt))return null;foreach(var z in Auftragszeilen())if(z.id==Auftragsbuch.verfolgt)return z.stand!=0&&z.stand!=1&&!(z.stand==3&&z.empfaenger.StartsWith("Steht",StringComparison.Ordinal))||!z.ort.HasValue?(Ziel?)null:new Ziel(z.ort.Value,z.titel,z.naechstes);return null;}
 public bool AuftragsbuchPause(string id){
  AuftragsZeile z=Auftragszeilen().Find(x=>x.id==id);if(z==null||!z.pausierbar||z.stand!=1)return false;var f=Fall(id);
  if(id.StartsWith("lieferung.",StringComparison.Ordinal)){if(!BedarfAbbrechen())return false;Notiz(id,true);}else if(f!=null)f.stand=2;else Notiz(id,true).pause=true;
  if(z.neben>=0&&e.verfolge==z.neben)e.verfolge=-1;if(Auftragsbuch.verfolgt==id)Auftragsbuch.verfolgt="";AuftragPost(id,"Auftrag zurückgestellt. Der Fortschritt bleibt erhalten.","Eigene Notiz");geaendert=true;return true;
 }
 public bool AuftragsbuchWeiter(string id,out string text){
  text="Wieder aufgenommen.";var z=Auftragszeilen().Find(x=>x.id==id);if(z==null||z.stand!=2){text="Der Auftrag ist nicht pausiert.";return false;}var f=Fall(id);
  if(id.StartsWith("lieferung.",StringComparison.Ordinal)){if(!BedarfAnnehmen()){text="Geh dafür zum Bewohner, der die Lieferung vermisst.";return false;}}else if(f!=null)f.stand=1;else{var n=Notiz(id);if(n!=null)n.pause=false;}
  AuftragPost(id,text,"Eigene Notiz");geaendert=true;return true;
 }
 // Teilen liefert nur Auftrag und Bedingungen. Fortschritt und Lohn bleiben bei jeder Person selbst.
 public string AuftragsbuchTeilen(string id,string von){
  var f=Fall(id);if(f!=null&&(f.stand==1||f.stand==2)&&f.thema!="brot")return JsonUtility.ToJson(new AuftragsEinladung{id=f.id,thema=f.thema,geber=f.geber,von=von??"",soll=f.soll,lohn=f.lohn});
  if(id!=null&&id.StartsWith("neben.",StringComparison.Ordinal)&&AuftragStufe(id[6]-'0') is int st&&st>0&&st<3)return JsonUtility.ToJson(new AuftragsEinladung{id=id,thema="neben",geber="",von=von??""});return null;
 }
 public bool AuftragsbuchBeitreten(string einladung,out string text){
  BuchDa();text="Die Einladung ist nicht lesbar.";AuftragsEinladung x=null;try{x=JsonUtility.FromJson<AuftragsEinladung>(einladung);}catch(Exception){}if(x==null||x.version!=1||string.IsNullOrEmpty(x.id))return false;
  if(x.thema=="neben"){int nr=x.id.Length==7?x.id[6]-'0':-1;if(nr<0||nr>2)return false;int st=AuftragStufe(nr);if(st==3){text="Diesen Auftrag hast du schon abgeschlossen.";return false;}if(st==0){AuftragStufen[nr]=1;AuftragWildErneuern(nr);}AuftragPost(x.id,AuftragLesetext(nr),x.von==""?"Gruppe":x.von);text="Auftrag übernommen. Dein eigener Fortschritt zählt.";geaendert=true;return true;}
  if(!FallThema(x.thema)||!DorfBekannt(x.geber)||x.soll<1||x.soll>3||x.lohn<0||x.lohn>12)return false;
  if(Auftragsbuch.belohnt.Contains(FallSchluessel(x.thema))){text="Dafür hast du deinen Lohn schon erhalten.";return false;}var alt=Auftragsbuch.faelle.Find(f=>f.thema==x.thema&&f.stand<=2);if(alt!=null){text="Diese Aufgabe hast du bereits offen.";return false;}
  var neu=FallAnlegen(x.thema,x.geber,x.soll,x.lohn,null);neu.geteiltVon=x.von;AuftragPost(neu.id,"Zusammen begonnen. Jeder braucht eigene bezeugte Siege.",x.von==""?"Gruppe":x.von);text="Auftrag übernommen. Dein eigener Fortschritt zählt.";return true;
 }

 // ------------------------------------------------ Kleine Aufträge der Bewohner
 bool FallThema(string t)=>t=="klasse."+Mathf.Max(0,s.stil);
 static string FallSchluessel(string thema)=>thema;
 AuftragsFall FallAnlegen(string thema,string geber,int soll,int lohn,string vorgaenger){
  int nr=1;while(Fall(thema+"."+nr)!=null)nr++;var x=new AuftragsFall{id=thema+"."+nr,thema=thema,geber=geber,soll=soll,lohn=lohn,vorgaenger=vorgaenger??"",geteiltVon="",empfaenger="",grund=FallThema(thema)?s.siege.ToString():"",zeit=FolgenZeit};
  Auftragsbuch.faelle.Add(x);if(Auftragsbuch.faelle.Count>128){int weg=Auftragsbuch.faelle.FindIndex(q=>q.stand>=3&&!q.lohnOffen);if(weg>=0){Auftragsbuch.notizen.RemoveAll(q=>q.id==Auftragsbuch.faelle[weg].id);Auftragsbuch.faelle.RemoveAt(weg);}}
  geaendert=true;return x;
 }
 // Der Auftraggeber selbst oder, wenn er ausfällt, die Person, die ihm am nächsten steht.
 string AuftragVertreter(AuftragsFall x){
  if(AuftragErreichbar(x.geber))return x.geber;string best=null;int wert=-101;foreach(var id in dorfIds)if(id!=x.geber&&id!=VesperPerson&&id!=Vorortkraft.Id&&AuftragErreichbar(id)){int v=DorfVerhaeltnis(id,x.geber);if(v>wert){wert=v;best=id;}}return best;
 }
 internal bool AuftragErreichbar(string id){if(!DorfOrt(id).HasValue)return false;var f=WirtschaftFach(id);return (f==null||f.hp>0)&&(Bote==null||BoteAkteur(Bote)!=id||Bote.phase==3);}
 bool AuftragKasse(string id,int betrag){
  var w=Wirtschaft?.buch;if(w==null)return false;var a=w.Akt(id);if(a==null){if(!w.Akteur(id,0,0,1,"personenkonto",id))return false;a=w.Akt(id);}if(a.Betrieb!="personenkonto")return false;
  int fehlt=Mathf.Min(betrag-w.Geld(id),w.Geld("dorf.haushalt"));if(fehlt>0)w.Uebertragen("dorf.haushalt",id,"",0,fehlt);return true;
 }
 void FallLohn(AuftragsFall x,string bei){
  string key=x.thema=="brot"?x.id:FallSchluessel(x.thema);if(Auftragsbuch.belohnt.Contains(key)){x.lohnOffen=false;return;}
  if(x.lohn>0){string kasse=AuftragErreichbar(x.geber)?x.geber:bei;AuftragKasse(kasse,x.lohn);if(Wirtschaft?.buch==null||!Wirtschaft.buch.SpielAuszahlung(kasse,x.lohn,ref Markt.muenzen)){x.lohnOffen=true;AuftragPost(x.id,"Die Kasse ist leer. "+x.lohn+" Münzen stehen dir weiter zu.",DorfName(bei));geaendert=true;return;}x.empfaenger="Du, "+x.lohn+" Münzen von: "+DorfName(kasse);}
  else x.empfaenger="Du, Vertrauen von: "+DorfName(x.geber);
  x.lohnOffen=false;Auftragsbuch.belohnt.Add(key);AuftragEP();geaendert=true;
 }
 // Wird beim Ansprechen gefragt, bevor die Person etwas Allgemeines sagt.
 bool AuftragsGespraech(string id,out string rede){
  if(ErinnerungGespraech(id,out rede))return true;
  rede=null;BuchDa();if(!AuftragsbuchOk)return false;if(StoerungsGespraech(id,out rede)||SchneiderGespraech(id,out rede)||SchmiedGespraech(id,out rede))return true;var w=Wirtschaft?.buch;
  foreach(var x in Auftragsbuch.faelle){
   if(x.lohnOffen&&x.geber==id){FallLohn(x,id);rede=x.lohnOffen?"Ich schulde dir noch "+x.lohn+" Münzen. Gerade habe ich nichts.":"Hier, dein Lohn. Danke für die Geduld.";return true;}
   if(x.stand!=1||AuftragVertreter(x)!=id)continue;
   if(x.thema=="brot"){
    if(w!=null&&w.Frei("spieler","brot")>0&&w.Verbrauchen("spieler","brot",1)){FallHunger(x.geber,60);FallFertig(x,id,1,"Ein eigenes Brot geteilt.");rede="Du hast wirklich Brot gebracht. Das vergesse ich dir nicht.";return true;}
    int preis=w==null?0:w.Preis(0,"brot");if(w!=null&&Markt.muenzen>=preis&&preis>0&&AuftragKasse(id,0)){if(!Zusage(id,"geld")){rede="Kein Brot dabei? Für "+preis+" Münzen kaufe ich mir selbst eines. Noch einmal "+TasteAnsprechen+", wenn du zahlen willst.";return true;}
     if(w.SpielLohn(id,preis,ref Markt.muenzen)){if(w.Kaufen(id,"dorf.baecker","brot",1)&&w.Verbrauchen(id,"brot",1))FallHunger(x.geber,60);FallFertig(x,id,2,preis+" Münzen für Brot gegeben.");rede="Damit komme ich über den Tag. Danke.";return true;}}
    rede="Ich habe immer noch Hunger. Ein Brot oder ein paar Münzen würden helfen.";return true;
   }
   if(x.zahl>=x.soll){FallFertig(x,id,1,x.soll+" bezeugte Siege.");rede=(id==x.geber?"":DorfName(x.geber)+" fällt aus, also entscheide ich. ")+(x.lohnOffen?"Das war gute Arbeit. Den Lohn bekommst du, sobald Geld in der Kasse ist.":"Man hat gesehen, was du kannst. Hier sind "+x.lohn+" Münzen.");return true;}
   int stoff=-1;for(int i=0;i<s.vorrat.Length&&i<Jagdstoffe.Length;i++)if(s.vorrat[i]>=2){stoff=i;break;}
   if(stoff>=0&&FallEigeneSiege(x)>=x.soll){if(!Zusage(id,"beleg")){rede="Niemand hat dir zugesehen. 2 × "+Jagdstoffe[stoff]+" lasse ich als Beleg gelten. Noch einmal "+TasteAnsprechen+" zum Abgeben.";return true;}
    s.vorrat[stoff]-=2;FallFertig(x,id,2,"2 × "+Jagdstoffe[stoff]+" als Beleg abgegeben.");rede="Das ist frisch. Gut, ich glaube dir."+(x.lohnOffen?" Den Lohn bekommst du später.":" Hier ist dein Lohn.");return true;}
   if((DorfBindungVon(id,"spieler",true).gespraeche&1)==0){rede=x.zahl>0?"Von "+x.zahl+" Siegen habe ich gehört. Es fehlen noch "+(x.soll-x.zahl)+".":"Kämpfe dort, wo dich jemand sieht. Sonst bring mir einen Beleg.";return true;}
  }
  // Angebote: erst nennen, beim zweiten Ansprechen annehmen.
  bool hungrig=DorfHunger(id)>=60&&id!=VesperPerson&&!DorfMahlMoeglich(DorfPersonVon(id))&&Auftragsbuch.faelle.Find(x=>x.thema=="brot"&&x.geber==id&&x.stand<=2)==null;
  if(hungrig){if(Zusage(id,"brot")){var x=FallAnlegen("brot",id,0,0,null);AuftragPost(x.id,"Seit gestern kein Brot. Kannst du etwas auftreiben?",DorfName(id));rede="Danke. Ich warte hier.";return true;}rede="Mir knurrt der Magen, und Brot ist keines da. Hilfst du mir? Noch einmal "+TasteAnsprechen+" für Ja.";return true;}
  string thema="klasse."+Mathf.Max(0,s.stil);var letzter=Auftragsbuch.faelle.FindLast(x=>x.thema==thema);bool zweiter=letzter!=null&&letzter.stand==4;
  if((id==SchmiedPerson.Id||zweiter)&&!Auftragsbuch.belohnt.Contains(thema)&&(letzter==null||zweiter)&&!(klasseRuheVon==id&&k.zeit<klasseRuheBis)||Angeboten(id,"klasse")){
   if(Zusage(id,"klasse")){var x=FallAnlegen(thema,id,zweiter?2:3,zweiter?6:12,zweiter?letzter.id:null);x.weg=0;AuftragKasse(id,x.lohn);AuftragPost(x.id,"Zeig den Leuten, was du kannst: "+x.soll+" Siege vor Zeugen.",DorfName(id));rede="Abgemacht. "+x.soll+" Siege, und jemand muss sie gesehen haben.";return true;}
   klasseRuheVon=id;klasseRuheBis=k.zeit+60;rede=(zweiter?"Einmal gefallen heißt nicht verloren. Zwei Siege vor Zeugen, 6 Münzen.":"Du kämpfst als "+StilName()+"? Drei Siege vor Zeugen, dann zahle ich 12 Münzen.")+" Noch einmal "+TasteAnsprechen+" zum Annehmen.";return true;}
  return false;
 }
 // Ein nicht angenommenes Angebot ruht eine Minute, damit die Person auch anderes erzählen kann.
 string klasseRuheVon;float klasseRuheBis;
 bool Angeboten(string id,string was)=>angebotVon==id&&angebotThema==was&&k.zeit<angebotBis&&angebotBis-k.zeit<=9;
 public string Angebotsthema=>k.zeit<angebotBis?angebotThema:null;
 bool Zusage(string id,string was){if(Angeboten(id,was)){angebotVon=null;return true;}angebotVon=id;angebotThema=was;angebotBis=k.zeit+8;return false;}
 int FallEigeneSiege(AuftragsFall x)=>int.TryParse(x.grund,out int ab)?Mathf.Max(0,s.siege-ab):0;
 void FallHunger(string id,float um){var f=WirtschaftFach(id);if(f!=null)f.hunger=Mathf.Max(0,f.hunger-um);var a=DorfPersonVon(id);if(a!=null)a.hunger=Mathf.Max(0,a.hunger-um);}
 void FallFertig(AuftragsFall x,string bei,int weg,string wie){x.stand=3;x.weg=weg;x.grund=wie;FallLohn(x,bei);AuftragPost(x.id,wie+(x.lohnOffen?" Lohn steht noch aus.":""),DorfName(bei));if(x.thema=="brot")DorfErinnere(x.geber,"spieler","hast mir gegen den Hunger geholfen",12,x.id);else DorfErinnere(bei,"spieler","hast die Probe bestanden",8,x.id);geaendert=true;}
 // Nur Siege, die jemand gesehen hat, zählen für die Probe.
 void AuftragSieg(int anzahl,List<string> zeugen){if(anzahl<=0||zeugen.Count==0)return;BuchDa();foreach(var x in Auftragsbuch.faelle)if(x.stand==1&&x.thema.StartsWith("klasse.",StringComparison.Ordinal)&&x.zahl<x.soll){x.zahl=Mathf.Min(x.soll,x.zahl+anzahl);AuftragPost(x.id,"Sieg "+x.zahl+" von "+x.soll+" gesehen.",DorfName(zeugen[0]));}}

 // Der Spieltakt endet beim Tod sofort, deshalb wird der Fehlschlag dort eingetragen und nicht im Tick unten.
 void AuftragGefallen(){
  if(!g.Bruch||probe||Auftragsbuch==null||!AuftragsbuchOk)return;
  foreach(var x in Auftragsbuch.faelle)if(x.stand==1&&FallThema(x.thema)&&x.thema!="brot"){x.stand=4;x.grund="Du bist gefallen. Jeder Bewohner bietet dir einen zweiten Anlauf an.";AuftragPost(x.id,x.grund,"Eigene Erfahrung");geaendert=true;}
 }
 // ------------------------------------------------ Nachführen
 void AuftragsbuchTick(float dt){
  if(!g.Bruch||probe||dt<=0)return;BuchDa();auftragTakt-=dt;if(auftragTakt>0)return;auftragTakt=1;if(!AuftragsbuchOk)return;
  foreach(var x in Auftragsbuch.faelle){if(x.stand!=1&&x.stand!=2)continue;
   if(x.thema=="brot"){if(DorfHunger(x.geber)<35){x.stand=5;x.grund="Hat inzwischen selbst gegessen.";AuftragPost(x.id,x.grund,DorfName(x.geber));}}
  }
  // Neue Nachrichten zu Lieferung und Bote: nur was die Spielfigur selbst angenommen, gesehen oder gehört hat.
  var b=s.markt?.bedarf;if(b!=null){string id="lieferung."+b.Reise;if(b.Status==2)AuftragPost(id,b.Spur?"Die Spur führt entlang des Handelswegs.":"Es fehlen "+b.Offen+" × "+BedarfWareName(b)+". Letzte Sichtung ist markiert.",b.Spur?"Eigene Beobachtung":"Bewohner in "+MarktName(b.Ziel));else if(b.Status==3)AuftragPost(id,BedarfGrund(),"Eigene Beobachtung");
   else if(b.Status==4&&Notiz(id)!=null&&BedarfNaheBewohner(b))AuftragPost(id,b.Geholfen?"Die Lieferung ist angekommen, dank dir.":"Die Lieferung ist auch ohne dich angekommen.","Bewohner in "+MarktName(b.Ziel));
   if(b.Status==4&&b.Geholfen)TatMelden(id,Tatart.Hilfe,Tatabsicht.Absicht,b.Ziel,1,"","Fehlende Ware nach "+MarktName(b.Ziel)+" gebracht",new List<string>{"bewohner"});}
  var bot=Bote;if(bot!=null&&bot.angenommen){string id="bote."+bot.id;AuftragPost(id,bot.gefunden?"Du hast den Boten verletzt gefunden.":"Der Bote ist überfällig. Die letzte Sichtung ist markiert.",bot.gefunden?"Eigene Beobachtung":"Auftraggeber der Lieferung");}
 }
}
}
