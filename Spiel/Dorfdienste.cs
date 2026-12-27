using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Dienste der Zuflucht als echte Personen (O19, O21): Wirt, Heilerin, Stallknecht und die Lehrer der drei Grundklassen.
// Jeder Dienst hat zwei Leute. Um 6 und um 21 Uhr lösen sie sich ab: Wer fertig ist, geht ins Haus, danach kommt die andere Person heraus.
// Alles folgt aus der Spielzeit, gespeichert wird nur, ob das Gasthaus schon besucht ist. Anzeige und Ansprechen laufen über Klassenausbilder.cs.
public sealed class Dorfdienst {
 public string Amt,Beruf;public string[] Name,Form;       // je Tag und Nacht
 public string[][] Satz;                                  // je Tag und Nacht
}
public static class Dorfdienste {
 public const int Ab=100,Wirt=0,Heiler=1,Stall=2,Gasthaus=1; // Gasthaus: Nummer des festen Dorfhauses, es steht für sich und kehrt eine Seite dem Feuer zu
 public const float Morgen=6,Abend=21,Gang=1.4f,Pause=1.5f;
 public static readonly Dorfdienst[] Alle={
  new Dorfdienst{Amt="Wirt",Beruf="wirt",Name=new[]{"Godehard","Swantje"},Form=new[]{"m","w"},Satz=new[]{
   new[]{"Ein Lager ist immer frei. Wen die Glocke zurückruft, den bringen wir hierher. Geld nehmen wir dafür keines.","Im Haus schläft gerade die Nachtwirtin. Leise bitte, sie beißt."},
   new[]{"Godehard schläft. Wer nachts ankommt, bekommt trotzdem ein Lager und Wasser.","Nachts kommen die, die draußen liegen geblieben sind. Ich lasse das Licht an."}}},
  new Dorfdienst{Amt="Heilerin",Beruf="heiler",Name=new[]{"Irmgard","Ewald"},Form=new[]{"w","m"},Satz=new[]{
   new[]{"Halt still. So, das hält wieder. Die Tränke sind auch aufgefüllt."},new[]{"Irmgard schläft, also bekommst du mich. Fertig. Trink das hier unterwegs, nicht jetzt."}}},
  new Dorfdienst{Amt="Stallknecht",Beruf="stall",Name=new[]{"Hinnerk","Gesa"},Form=new[]{"m","w"},Satz=new[]{
   new[]{"Hier steht gerade kein Tier von dir. Bring eins mit, dann kümmere ich mich darum."},new[]{"Kein Tier von dir im Stall. Mir ist das recht, nachts treten sie."}}}};
 static Klassenausbilder Lehrer(string name,string form,string[] schritt,string[] danach,string[] fremde)=>new Klassenausbilder(name,form){Schritt=schritt,Danach=danach,Fremde=fremde};
 // Lehrer der Grundklassen 0 bis 2; alle anderen Klassen bringen ihren Lehrer in der eigenen Datei mit.
 public static readonly Klassenausbilder[] Grundlehrer={
  Lehrer("Ottilie","w",new[]{"Fang klein an. Ein Funke, der trifft, ist mehr wert als ein Feuer, das danebengeht.","Bleib nie stehen, wenn dich jemand ansieht. Zaubern kannst du auch einen Schritt weiter.","Kälte macht langsam. Nutz das, bevor sie bei dir sind.","Die Hülle hält nicht ewig. Leg sie an, bevor du sie brauchst.","Hör auf, wenn die Kraft leer ist, und fang neu an. Dreimal, dann sitzt es.","Such dir einen, vor dem andere weglaufen, und besieg ihn. Danach reden wir weiter.","Licht, Frost oder Glut. Nimm, was du auch müde noch kannst."},
   new[]{"Die Bücher sind bei der ersten Flut nass geworden. Seitdem lernt man es hier am Feuer.","Wer nur noch Glut wirft, dem fehlt irgendwann der Schatten zum Ausruhen."},new[]{"Magie? Kann jeder lernen, der still sitzen kann. Also die wenigsten."}),
  Lehrer("Volkmar","m",new[]{"Erst atmen, dann loslassen. Der Pfeil wartet auf dich, nicht umgekehrt.","Ein Schütze, der steht, ist ein Ziel. Geh zur Seite, wenn einer ausholt.","Mehrere auf einmal? Dann nimm mehrere Pfeile.","Such dir Deckung, bevor sie dir fehlt.","Gute Schüsse kommen in Folge. Dreimal hintereinander, dann hast du den Takt.","Da draußen ist einer, den keiner allein angeht. Geh ihn allein an, aber von weit weg.","Präzision, Fallen oder Späher. Überleg dir, wie nah du ihnen kommen willst."},
   new[]{"Sehnen trocken halten. Das klingt dumm, bis es regnet.","Ich zähle meine Pfeile jeden Abend. Es werden nie mehr."},new[]{"Der Bogen da ist meiner. Anschauen kostet nichts."}),
  Lehrer("Mechthild","w",new[]{"Schlag zu, als ob es zählt. Zweimal halb ist nicht einmal ganz.","Wenn der Hieb kommt, sei woanders. Der Schild ist für die, die zu langsam waren.","Bring sie aus dem Tritt. Wer stolpert, schlägt nicht.","Jetzt der Schutz. Du merkst selbst, wann du ihn zu spät hebst.","Wut hilft, wenn du sie sammelst. Dreimal, dann weißt du, wann sie reicht.","Geh und besieg einen von den Großen. Dann komm wieder, auf eigenen Beinen.","Schild, Vorstoß oder Banner. Vorn stehst du in jedem Fall."},
   new[]{"Das Schwert putzt man sofort. Morgen ist es Rost.","Ich habe drei Schilde verloren und keinen Arm. Gutes Geschäft."},new[]{"Du hältst die Waffe, als wollte sie weg. Such dir jemanden, der dir das zeigt."})};
 // Wer nachts für den Lehrer der Klasse einspringt.
 public static readonly string[] NachtName={"Ansgar","Gerlind","Reimund","Dörte","Joost","Wenke","Klaas","Tomma",""},NachtForm={"m","w","m","w","m","w","m","w","m"};
}
public sealed partial class Kapitel {public bool dorfgasthausBekannt;}
public partial class Fahrt {
 [NonSerialized] readonly Vector2[] dienstPlatz=new Vector2[Dorfdienste.Alle.Length];[NonSerialized] Gebiet dienstGebiet;[NonSerialized] int dienstSatz;
 // Wege vom Platz zur Haustür, je Person einmal gesucht; neu, sobald ein anderes Haus Unterkunft ist.
 [NonSerialized] readonly Dictionary<int,List<Vector2>> dienstWege=new Dictionary<int,List<Vector2>>();[NonSerialized] int dienstHaus=-2;[NonSerialized] bool dienstOffen;
 // Die Seite des Hauses, die zum Feuer zeigt.
 public Vector2 HausTuer(int i){var v=HausVorn(i);if(Vector2.Dot(v,g.altar.P-HausOrt[i])<0)v=-v;return HausOrt[i]+v*(HausHalbe.y+.9f);}
 public bool HausBewohnbar(int i){var h=Bau(i);if(h==null)return false;for(int t=0;t<Bauteile;t++)if(h.teil[t]>=1||h.schutt[t])return false;return Hauslast(i)<.6f;}
 int Unterkunft(){if(HausBewohnbar(Dorfdienste.Gasthaus))return Dorfdienste.Gasthaus;for(int i=0;i<HausAnzahl;i++)if(HausBewohnbar(i))return i;return -1;}
 public bool DorfdienstDa=>g!=null&&k!=null&&g.Bruch&&!probe&&g.zones.Length>26;
 public Vector2 DienstPlatz(int i){
  if(dienstGebiet!=g){
   dienstGebiet=g;dienstWege.Clear();dienstVersatz.Clear();var belegt=new List<Vector2>();for(int n=0;n<lehrerOrt.Length;n++)if(AusbilderDa(n))belegt.Add(AusbilderOrt(n,out _));
   var tuer=HausTuer(Dorfdienste.Gasthaus);var schwelle=g.Nahe(tuer,.35f,true,g.altar.P);var seite=HausRechts(Dorfdienste.Gasthaus);
   for(int n=0;n<dienstPlatz.Length;n++){
    // Wirt neben der Tür, Heilerin beim Quellstein, Stallknecht zwischen den beiden anderen Häusern. 3,2 m Abstand zu Feuer und Quellstein: Dort sammeln sich die Dorfleute.
    var mitte=n==Dorfdienste.Wirt?tuer+seite*1.5f:n==Dorfdienste.Heiler?g.shrines[1].P:(HausTuer(0)+HausTuer(2))*.5f;float von=n==Dorfdienste.Heiler?3.3f:0,bis=n==Dorfdienste.Heiler?5:n==Dorfdienste.Stall?7:4,best=float.MaxValue;dienstPlatz[n]=mitte;
    for(float r=von;r<=bis;r+=.35f)for(int j=0;j<(r<.1f?1:16);j++){
     var q=mitte+Richtung(j*PI/8)*r;if(!g.Frei(q,.6f,true)||FestGezeichnet(q)||AmWagenplatz(q)||AmArbeitsplatz(q)||(q-schwelle).sqrMagnitude<1.6f||belegt.Exists(b=>(b-q).sqrMagnitude<1.6f)||Wasserreise.Tiefe(g,q)>0||Vector2.Distance(q,g.altar.P)<3.2f||Vector2.Distance(q,g.shrines[1].P)<3.2f)continue;
     float wert=r+Abs(g.GrundHoehe(q)-g.GrundHoehe(mitte));foreach(var b in belegt)if(Vector2.Distance(b,q)<2.2f)wert+=6;foreach(var a in g.shrines)if(Vector2.Distance(a.P,q)<2.6f)wert+=6;
     // Der Stallknecht soll nicht hinter einem Baum oder zwischen zwei Wänden stehen.
     if(n==Dorfdienste.Stall){var zu=(g.altar.P-q).normalized;if(!g.Frei(q,1.1f,true))wert+=4;if(!g.Frei(q+zu*1.4f,.6f,true)||!g.Frei(q+zu*2.6f,.6f,true))wert+=8;if(!Sicht(g.altar.P,q))wert+=4;}
     if(wert<best&&g.suche.Finde(q,g.altar.P,true,heimProbe)&&heimProbe.Count>0){best=wert;dienstPlatz[n]=q;}
    }
    belegt.Add(dienstPlatz[n]);
   }
   karrenScheibenZahl++;KarrenRaumVergessen();
  }
  return dienstPlatz[i];
 }
 // Weg vom Platz zur Tür; ohne Haus oder ohne Weg leer, dann wechselt die Schicht ohne Gang.
 List<Vector2> DienstWeg(int nr,Vector2 platz){
  int haus=Unterkunft();if(haus!=dienstHaus||Offen!=dienstOffen){dienstHaus=haus;dienstOffen=Offen;dienstWege.Clear();dienstVersatz.Clear();}
  if(dienstWege.TryGetValue(nr,out var l))return l;
  l=new List<Vector2>();if(haus>=0){var tuer=g.Nahe(HausTuer(haus),.35f,Offen,platz);if(g.suche.Finde(platz,tuer,Offen,l)&&l.Count>0&&Vector2.Distance(l[l.Count-1],tuer)<1.5f)l.Insert(0,platz);else l.Clear();}
  dienstWege[nr]=l;return l;
 }
 static float Weglaenge(List<Vector2> l){float d=0;for(int i=1;i<l.Count;i++)d+=Vector2.Distance(l[i-1],l[i]);return d;}
 static Vector2 Wegpunkt(List<Vector2> l,float weit,out Vector2 richtung){
  richtung=Vector2.up;for(int i=1;i<l.Count;i++){float d=Vector2.Distance(l[i-1],l[i]);if(d>.001f)richtung=(l[i]-l[i-1])/d;if(weit<=d)return l[i-1]+richtung*Max(0,weit);weit-=d;}
  return l[l.Count-1];
 }
 // Wer gerade Dienst hat und wo die Person steht. Falsch, solange zwischen zwei Schichten niemand draußen ist.
 public bool Schicht(int nr,Vector2 platz,Vector2 blickImDienst,out bool nacht,out Vector2 ort,out Vector2 blick,out bool geht){
  float h=Weltzeit.Stunde(k.zeit);nacht=h>=Dorfdienste.Abend||h<Dorfdienste.Morgen;ort=platz;blick=blickImDienst;geht=false;
  float seit=Repeat(h-(nacht?Dorfdienste.Abend:Dorfdienste.Morgen),24)/24*TalfaunaTal.TagLaenge;if(seit>90||k.zeit<seit)return true;
  var weg=DienstWeg(nr,platz);if(weg.Count<2)return true;
  float dauer=Weglaenge(weg)/Dorfdienste.Gang;Vector2 r;
  // Wer später dran ist, bleibt so lange auf seinem Platz.
  seit-=DienstVersatz(nr);if(seit<0){nacht=!nacht;return true;}
  if(seit<dauer){nacht=!nacht;geht=true;ort=Wegseite(Wegpunkt(weg,seit*Dorfdienste.Gang,out r),r,nr,Min(seit,dauer-seit));blick=r;return true;}
  seit-=dauer+Dorfdienste.Pause;if(seit<0)return false;
  if(seit<dauer){geht=true;ort=Wegseite(Wegpunkt(weg,(dauer-seit)*Dorfdienste.Gang,out r),-r,nr,Min(seit,dauer-seit));blick=-r;}
  return true;
 }
 public bool DienstStand(int i,out bool nacht,out Vector2 ort,out Vector2 blick,out bool geht){
  var platz=DienstPlatz(i);return Schicht(Dorfdienste.Ab+i,platz,(g.altar.P-platz).normalized,out nacht,out ort,out blick,out geht);
 }
 int DienstNah(){
  if(!DorfdienstDa||k.gefahr>0||p.hp<=0)return -1;int best=-1;float d=1.8f;
  for(int i=0;i<dienstPlatz.Length;i++)if(DienstStand(i,out _,out var o,out _,out _)){float e=Vector2.Distance(p.ort,o);if(e<d){d=e;best=i;}}
  return best;
 }
 string DienstName(int i){DienstStand(i,out bool nacht,out _,out _,out _);return Dorfdienste.Alle[i].Name[nacht?1:0];}
 bool DienstText(out string text){int i=DienstNah();text=i<0?null:"Ansprechen   ·   "+DienstName(i)+", "+(i==Dorfdienste.Wirt?"Gasthaus":i==Dorfdienste.Heiler?"Heilkunde":"Stall");return i>=0;}
 bool DienstTat(){
  int i=DienstNah();if(i<0)return false;Stopp();
  DienstStand(i,out bool nacht,out _,out _,out _);var d=Dorfdienste.Alle[i];var l=d.Satz[nacht?1:0];string satz=l[dienstSatz++%l.Length];
  if(i==Dorfdienste.Wirt){DorfgasthausMerken(false);if(!HausBewohnbar(Dorfdienste.Gasthaus))satz="Das Haus ist beschädigt, darin kann niemand liegen. Bis es steht, bringt dich die Glocke zum Feuer.";}
  else if(i==Dorfdienste.Heiler){Werte(true);p.traenke=Max(p.traenke,3);foreach(var c in s.gruppe)c.hp=c.max;Anstoss("well",p.ort);geaendert=true;}
  else satz=StallPflege()??satz;
  Sage(d.Name[nacht?1:0]+": "+satz);return true;
 }
 // Versorgt alle Tiere, die im Lager oder bei dir sind, so weit, dass sie wieder mitkommen, und holt ein abgelegenes Reittier zurück.
 string StallPflege(){
  int n=0;string name="";foreach(var t in Bestand.tiere)if(t.satt<.7f||t.ruhe<.7f){if(!TierErreichbar(t)&&t.Art!=Tierart.Hirsch)continue;t.satt=Max(t.satt,.7f);t.ruhe=Max(t.ruhe,.7f);n++;name=t.name;}
  bool geholt=false;ReitOrtSichern();
  if(k.reittierBekannt&&!Reitet&&(k.reittierOrt-p.ort).magnitude>40)
   for(float r=2.2f;r<=7&&!geholt;r+=.8f)for(int j=0;j<16&&!geholt;j++){var q=DienstPlatz(Dorfdienste.Stall)+Richtung(j*PI/8)*r;if(g.Frei(q,1.1f,Offen)&&(!k.reittierZweiBekannt||(q-k.reittierOrt2).magnitude>=ReitTierAbstand)&&(q-g.altar.P).magnitude>3.5f&&g.suche.Finde(q,g.altar.P,Offen,heimProbe)&&heimProbe.Count>0){k.reittierOrt=q;geholt=true;}}
  if(n>0||geholt)geaendert=true;
  if(geholt)return "Dein Reittier stand weit draußen. Ich habe es geholt, es steht hier."+(n>0?" Gefüttert ist auch.":"");
  if(n>0)return n==1?name+" ist gefüttert und ausgeruht.":n+" Tiere sind gefüttert und ausgeruht.";
  return Bestand.tiere.Count>0||k.reittierBekannt?"Deinen Tieren fehlt nichts. Ich habe gerade nachgesehen.":null;
 }
 // Bewohner blicken bei null nach Karten-Süden, anders als Helden (siehe NetzDarstellen). Wer steht, wendet sich dem zu, der vor ihm steht.
 public static float Bewohnerblick(Vector2 blick)=>180-Winkel(blick)*Rad2Deg;
 Vector2 Zuwenden(Vector2 ort,Vector2 blick,bool geht){var d=p.ort-ort;return !geht&&d.magnitude>.3f&&d.magnitude<2.6f?d.normalized:blick;}
 // Für die Probe: wohin die gezeichnete Figur wirklich schaut, in Kartenrichtung.
 internal bool FigurBlick(int id,out Vector2 blick){blick=default;if(!netzBilder.TryGetValue(id,out var e)||!e.root)return false;var v=e.root.transform.forward;blick=new Vector2(v.x,-v.z).normalized;return true;}
 void DienstFigur(NetzFigur n,int i){
  DienstStand(i,out bool nacht,out var o,out var blick,out bool geht);var d=Dorfdienste.Alle[i];int w=nacht?1:0;
  n.id=GefaehrtenId+130+2*i+w;n.name=d.Name[w];n.form=d.Form[w];n.art="bewohner";n.beruf=d.Beruf;n.hp=n.maxhp=100;n.x=o.x;n.z=o.y;n.blick=Bewohnerblick(Zuwenden(o,blick,geht));n.aktion=geht?"lauf":"ruhe";
 }
 // ---- Gasthaus der Zuflucht als Rückkehrort (O21), die Regel steht in Rueckkehr.cs ----
 void DorfgasthausMerken(bool melden){if(k.dorfgasthausBekannt)return;k.dorfgasthausBekannt=geaendert=true;if(melden)Sage("Dieses Gasthaus kennst du jetzt. Ruft dich die Glocke zurück, erwachst du hier.");}
 public bool DorfgasthausOffen=>DorfdienstDa&&HausBewohnbar(Dorfdienste.Gasthaus)&&!SiedlungsBauGefahr(HausTuer(Dorfdienste.Gasthaus));
 // Vor der Tür, neben dem Strohlager; nur ein Platz mit freiem Weg zum Feuer, sonst der Altar.
 public Vector2 Dorfgasthausplatz(){
  var t=HausTuer(Dorfdienste.Gasthaus);
  for(float r=0;r<=2.8f;r+=.4f)for(int i=0;i<(r<.1f?1:12);i++){var q=t+Richtung(i*PI/6)*r;if(g.Frei(q,.44f,Offen,true)&&Vector2.Distance(q,DienstPlatz(Dorfdienste.Wirt))>.9f&&g.suche.Finde(q,g.altar.P,Offen,heimProbe)&&heimProbe.Count>0&&(heimProbe[heimProbe.Count-1]-g.altar.P).sqrMagnitude<4)return q;}
  return g.altar.P;
 }
 string ErwachenGruss(bool dorf){
  if(!dorf){var w=Wirt;return w==null?null:w.status==2||w.status==1?"Der Wirt schläft. Auf dem Tisch stehen Wasser und Brot für dich.":"Wirt: Da bist du ja wieder. Das Lager kostet nichts, das Mahl nachher schon.";}
  DienstStand(Dorfdienste.Wirt,out bool nacht,out _,out _,out _);
  return Dorfdienste.Alle[Dorfdienste.Wirt].Name[nacht?1:0]+(nacht?": Langsam aufstehen. Sie haben dich vorhin gebracht. Es kostet nichts, und deine Sachen sind alle da.":": Ausgeschlafen? Die Glocke hat dich gerufen, wir haben dich getragen. Es kostet nichts, und es fehlt nichts.");
 }
}
}
