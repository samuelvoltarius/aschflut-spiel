using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Klassengeschichten der neuen Klassen: der eigene Auftritt in der Flutnacht und was der Lehrer davon weiß. Nur Daten.
// Schlüssel ist die Nummer in Klassentafel (ab 3), nicht die Grundform stil: Glockenhüter und Krieger teilen sich die Form 2.
// Sichtbar wird ein Eintrag erst, wenn die Klasse spielbar ist und die Figur sie führt; sonst gilt der Auftritt der Grundform.
// Regel für die Lehrer: Wen das Wasser nimmt, den vergessen alle. Sie erinnern sich an die Tat, nie an die Person, und
// sie reden von mehreren oder von irgendwem, denn viele Spieler hören denselben Satz.
public static class Klassengeschichten {
 static Kamerastand K(float ax,float ay,float az,float bx,float by,float bz,float fov,float iris=0)=>new Kamerastand(new Vector3(ax,ay,az),new Vector3(bx,by,bz),fov,iris);
 static Vector2 V(float a,float b)=>new Vector2(a,b);
 static Vorspannperson G(float x,float z,float nx,float nz,float tempo)=>Vorspannperson.Geht(x,z,nx,nz,tempo);
 public static readonly Dictionary<int,Vorspannbild[]> Auftritt=new Dictionary<int,Vorspannbild[]>{
  [3]=new[]{ // Glockenhüter, an der Flutglocke
   new Vorspannbild{name="gelaeut",dauer=9,ort=Vorspannort.Schrein(7),hin=Vorspannort.Zone(0),vor=1.5f,waffe=3,clip="hand",clipVon=5.2f,clipTempo=.05f,clipBis=5.6f,blendeEin=1,
    von=K(-1.8f,1.5f,-2.3f,.05f,1.4f,1.1f,46),bis=K(-1.45f,1.45f,-1.9f,.05f,1.45f,1.1f,43,.1f),licht=V(.68f,.69f),belichtung=V(1.35f,1.35f),wolken=.25f,regen=.25f,leer=true,flut=V(0,.42f),
    leute=new[]{G(3.2f,9,2.6f,-6,1.3f),G(-3.4f,8,-3.0f,-6,1.25f),G(3.8f,12,3.0f,-4,1.35f)},
    ton="Glocke",tonwerte=new Vector3(.3f,.9f,1),nachhall=new[]{2.6f,4.9f,7.2f},
    texte=new[]{"In der Flutnacht hast du die Glocke geläutet.","Wer sie hörte, kam heraus."},zeiten=new[]{V(.8f,3.8f),V(5f,3.6f)}},
   new Vorspannbild{name="seil",dauer=7,ort=Vorspannort.Schrein(7),hin=Vorspannort.Zone(0),vor=1.5f,drehung=180,waffe=3,clip="hand",clipVon=4.22f,clipTempo=0,
    von=K(-1.4f,1.9f,3.3f,0,1.15f,0,42,.12f),bis=K(-.85f,1.8f,2.6f,0,1.3f,0,40,.2f),licht=V(.69f,.70f),belichtung=V(1.35f,1.2f),wolken=.25f,regen=.35f,leer=true,flut=V(.35f,1.05f),flutMitFigur=true,ortslicht=V(1,.35f),blendeAus=1.6f,
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.6f,.8f,.55f),texte=new[]{"Dann riss das Seil, und das Wasser war schon da."},zeiten=new[]{V(.6f,5.8f)}}},
  [4]=new[]{ // Wildhüter, auf dem Weg den Hang hinauf
   new Vorspannbild{name="bergauf",dauer=9,ort=Vorspannort.Zone(5),hin=Vorspannort.Frei(0,0),vor=5,frei=.4f,waffe=3,clip="",geht=9,tempo=1.05f,blendeEin=1,
    von=K(2.3f,1.5f,-3.4f,0,1.3f,3.5f,46),bis=K(1.8f,1.4f,-2.8f,0,1.35f,4,44),licht=V(.67f,.68f),belichtung=V(1.45f,1.45f),wolken=.25f,regen=.25f,tier=7,tierOrt=V(-.7f,4.2f),tierBlick=V(-.7f,30),tierTempo=1.05f,
    leute=new[]{G(-1.5f,-1.2f,-1.4f,9,1.02f),G(1.3f,1.4f,1.2f,11,1),G(-1.9f,1.0f,-1.7f,10.5f,1.04f)},
    texte=new[]{"In der Flutnacht liefen die Tiere bergauf. Du gingst ihnen nach.","Alle, die du unterwegs fandest, nahmst du mit."},zeiten=new[]{V(.6f,5f),V(5.9f,2.9f)}},
   new Vorspannbild{name="umkehr",dauer=7,ort=Vorspannort.Zone(5),hin=Vorspannort.Frei(0,0),vor=1.5f,blickHin=true,frei=.4f,waffe=3,
    von=K(1.4f,1.9f,3.5f,0,1.05f,0,40,.12f),bis=K(.8f,1.8f,2.6f,0,1.25f,0,38,.2f),licht=V(.69f,.70f),belichtung=V(1.5f,1.3f),wolken=.25f,regen=.35f,flut=V(.35f,1.05f),flutMitFigur=true,blendeAus=1.6f,
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.6f,.8f,.55f),texte=new[]{"Einer fehlte noch. Für ihn bist du umgekehrt."},zeiten=new[]{V(.7f,5f)}}},
  [5]=new[]{ // Flutrufer, vor der Tür des Gasthauses
   new Vorspannbild{name="schwelle",dauer=9,ort=Vorspannort.Frei(-8.63f,60.41f),hin=Vorspannort.Frei(-2.6f,52.4f),vor=2.1f,blickHin=true,frei=.4f,clip="stab",clipVon=2.5f,clipTempo=.12f,clipBis=2.86f,blendeEin=1,
    von=K(-1.5f,1.95f,3.2f,.1f,1.2f,0,48),bis=K(-1.15f,1.85f,2.7f,.1f,1.25f,0,46,.1f),licht=V(.68f,.69f),belichtung=V(1.35f,1.35f),wolken=.25f,regen=.3f,leer=true,flut=V(-.05f,.3f),
    lichter=new[]{new Szenenlicht{amGriff=true,ab=.8f,ein=1.6f,farbe=0x7fc8d8,gross=.26f,kraft=3.2f,weit=7}},
    leute=new[]{G(1.2f,-1.0f,2.6f,9,1.2f),G(1.5f,-2.2f,2.2f,10,1.15f)},
    texte=new[]{"In der Flutnacht standest du vor einer Tür und hieltest das Wasser fern.","Gerade lange genug."},zeiten=new[]{V(.8f,5f),V(6.1f,2.7f)}},
   new Vorspannbild{name="schultern",dauer=7,ort=Vorspannort.Frei(-8.63f,60.41f),hin=Vorspannort.Frei(-2.6f,52.4f),vor=2.1f,blickHin=true,frei=.4f,clip="stab",clipVon=2.86f,clipTempo=0,
    von=K(-1.4f,1.9f,3.5f,0,1.1f,0,40,.12f),bis=K(-.8f,1.85f,2.6f,0,1.3f,0,38,.2f),licht=V(.69f,.70f),belichtung=V(1.35f,1.2f),wolken=.25f,regen=.35f,leer=true,flut=V(.45f,1.7f),flutMitFigur=true,ortslicht=V(1,.35f),blendeAus=1.6f,
    lichter=new[]{new Szenenlicht{amGriff=true,ein=.01f,dauer=5.6f,aus=2.4f,farbe=0x7fc8d8,gross=.26f,kraft=3.2f,weit=7}},
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.6f,.8f,.55f),texte=new[]{"Dann stieg es dir über die Schultern."},zeiten=new[]{V(.7f,4.6f)}}},
  [6]=new[]{ // Schattenklinge, am Anleger; in jedem Boot sitzt jemand an den Riemen. Leere Hände, bis die Dolche im Spiel sind
   new Vorspannbild{name="leinen",dauer=9,ort=Vorspannort.Ufer(0),hin=Vorspannort.Ufer(10),vor=2.2f,waffe=3,clip="hand",clipVon=4.12f,clipTempo=.02f,clipBis=4.22f,blendeEin=1,
    von=K(-1.7f,2.75f,-3.1f,-.55f,.75f,5,44),bis=K(-1.35f,2.6f,-2.6f,-.5f,.75f,6,41),licht=V(.68f,.69f),belichtung=V(1.45f,1.45f),wolken=.25f,regen=.25f,leer=true,
    boote=new[]{Vorspannboot.Faehrt(-2.6f,7.2f,-4.6f,24,-2.5f),Vorspannboot.Faehrt(2.4f,6.4f,3.6f,24,.4f),Vorspannboot.Faehrt(-.2f,6.2f,-.9f,22,2.4f)},
    texte=new[]{"In der Flutnacht hast du die Boote losgeschnitten.","In jedem saß jemand."},zeiten=new[]{V(.7f,4.6f),V(5.7f,2.9f)}},
   new Vorspannbild{name="ufer",dauer=7,ort=Vorspannort.Ufer(0),hin=Vorspannort.Ufer(10),vor=2.2f,waffe=3,clip="hand",clipVon=4.22f,clipTempo=0,
    von=K(-1.4f,1.9f,3.3f,0,1.05f,0,40,.12f),bis=K(-.8f,1.8f,2.6f,0,1.25f,0,38,.2f),licht=V(.69f,.70f),belichtung=V(1.5f,1.3f),wolken=.25f,regen=.35f,leer=true,flut=V(.35f,1.05f),flutMitFigur=true,blendeAus=1.6f,
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.6f,.8f,.55f),texte=new[]{"Das letzte fuhr ohne dich."},zeiten=new[]{V(.7f,4.6f)}}},
  [7]=new[]{ // Spielmann, mitten auf dem Weg; er spielt, und die Leute kommen dem Lied nach
   new Vorspannbild{name="lied",dauer=9,ort=Vorspannort.Frei(0,40),hin=Vorspannort.Frei(0,0),blickHin=true,frei=.4f,waffe=5,clip="ruhe",blendeEin=1,
    von=K(1.5f,1.5f,3.1f,-.25f,1.2f,0,44),bis=K(1.05f,1.45f,2.5f,-.15f,1.22f,0,42,.08f),licht=V(.68f,.69f),belichtung=V(1.35f,1.35f),wolken=.25f,regen=.25f,leer=true,flut=V(-.05f,.25f),ortslicht=V(.35f,.2f),
    leute=new[]{G(-2.6f,-10.5f,-1.9f,-3.9f,.85f),G(.5f,-11.5f,.9f,-4.3f,.9f),G(-4.2f,-13,-3.3f,-5.0f,1)},
    texte=new[]{"In der Flutnacht hast du im Dunkeln gespielt.","Wer nichts mehr sah, ging dem Lied nach."},zeiten=new[]{V(.7f,4.2f),V(5.2f,3.6f)}},
   new Vorspannbild{name="strophe",dauer=7,ort=Vorspannort.Frei(0,40),hin=Vorspannort.Frei(0,0),blickHin=true,frei=.4f,waffe=5,clip="ruhe",
    von=K(1.4f,1.9f,3.4f,0,1.05f,0,40,.12f),bis=K(.8f,1.8f,2.6f,0,1.25f,0,38,.2f),licht=V(.69f,.70f),belichtung=V(1.4f,1.25f),wolken=.25f,regen=.35f,leer=true,flut=V(.35f,1.05f),flutMitFigur=true,ortslicht=V(.6f,.25f),blendeAus=1.6f,
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.6f,.8f,.55f),texte=new[]{"Mitten in der letzten Strophe kam das Wasser."},zeiten=new[]{V(.6f,5.2f)}}}
 };
 // Drei Sätze je Lehrer: der erste am Anfang der Lehre, der zweite in ihrer Mitte, der dritte zum Schluss und danach.
 static readonly Dictionary<int,string[]> lehrer=new Dictionary<int,string[]>{
  [3]=new[]{ // Glockenmeister Wieland
   "In der Flutnacht hat hier jemand geläutet, bis das Seil riss. Wer, weiß ich nicht mehr. Das lässt mir keine Ruhe.",
   "Zeig mal deine Hände. Solche Striemen macht nur ein Glockenseil. Du weißt auch nicht, woher sie sind, oder?",
   "Ich habe ein neues Seil geknüpft. Das alte Stück hebe ich auf. Irgendwem hat das halbe Dorf sein Leben zu verdanken."},
  [4]=new[]{ // Hadwig
   "Am Morgen nach der Flut saßen Leute oben zwischen den Ziegen. Jemand hatte sie hinaufgebracht. An ein Gesicht erinnerte sich keiner.",
   "Du siehst dich um, bevor du losgehst, und zählst nach, ob alle da sind. Das habe ich dir nicht beigebracht.",
   "Wer den Tieren nachgeht, kommt oben an. Wer umkehrt, kommt vielleicht nicht zurück. Ich frage nicht, was richtig war."},
  [5]=new[]{ // Sodmeisterin Maren
   "Am Gasthaus blieb in der Flutnacht eine Schwelle länger trocken als alle anderen. Das macht kein Wasser von allein. Da hat jemand davorgestanden.",
   "Du stellst dich immer mit dem Rücken zur Tür. Das lernt man nicht bei mir. Das hast du mitgebracht.",
   "Alle aus dem Haus sind davongekommen. Gefragt habe ich jeden. Sie wissen nur noch, dass die Tür zuging."},
  [6]=new[]{ // Dachläuferin Hedda; dass sie selbst über die Dächer lief, sagt sie in Schattenlehre.Danach
   "Am Anleger lagen nach der Flut nur noch Leinenenden, alle sauber geschnitten. Ein Teil davon ist nicht von mir. Von wem, fällt mir nicht ein.",
   "Du prüfst jeden Knoten, bevor du schneidest. Das macht nur, wer einmal keine Zeit für einen zweiten Schnitt hatte.",
   "Die losgeschnittenen Boote sind alle angekommen. Im letzten war noch ein Platz frei, sagen sie. Für wen, wusste keiner."},
  [7]=new[]{ // Fiedlerin Ottilie; ihre fehlende Strophe steht in Spielmannslehre.Danach
   "In der Flutnacht spielte noch jemand, drüben auf dem Weg. Wir haben uns nicht gesehen, nur gehört. Dann spielte ich allein.",
   "Was summst du da beim Stimmen? Das Lied kenne ich. Diese Stelle kenne ich nicht.",
   "Frag die Leute, wie sie nach Hause fanden. Da war Musik, sagen sie. Und dann streiten sie, welches Lied es war."}
 };
 public static string[] Flutnacht(int klasse)=>lehrer.TryGetValue(klasse,out var t)?t:null;
 // Lernschritte 0 bis 2, 3 bis 5, danach.
 public static string Lehrersatz(int klasse,int schritt)=>Flutnacht(klasse)?[schritt<3?0:schritt<6?1:2];
 public static Vorspannbild[] AuftrittFuer(int stil,int klasse)=>Auftritt.TryGetValue(klasse,out var a)?a:Vorspanndaten.Auftritt.TryGetValue(stil,out var b)?b:null;
 // Auftritt und Lehrersätze gehören zusammen. null = stimmig.
 public static string Luecke(){
  foreach(var k in Auftritt.Keys)if(k<3||k>=Klassentafel.Alle.Length||Flutnacht(k)?.Length!=3)return "Klasse "+k;
  foreach(var k in lehrer.Keys)if(!Auftritt.ContainsKey(k))return "Auftritt für Klasse "+k;
  return null;
 }
}
}
