using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Rückblicke je Volk und Herkunft und Auftritte je Klasse: nur Daten, der Aufbau steht in Vorspann.cs (`Datenbilder`).
// Ein neues Volk oder eine neue Klasse braucht hier einen Eintrag, sonst nichts. Fehlt er, läuft der Vorspann ohne diesen Teil.
public struct Vorspannort { // fester Punkt im Glockenbruch
 public int schrein,zone;public Vector2 punkt;public bool ufer;
 public static Vorspannort Schrein(int nr)=>new Vorspannort{schrein=nr,zone=-1};
 public static Vorspannort Zone(int nr)=>new Vorspannort{schrein=-1,zone=nr};
 public static Vorspannort Frei(float x,float z)=>new Vorspannort{schrein=-1,zone=-1,punkt=new Vector2(x,z)};
 public static Vorspannort Ufer(float landein)=>new Vorspannort{schrein=-1,zone=-1,ufer=true,punkt=new Vector2(landein,0)}; // Stelle des Erwachens, Meter vom Wasser weg
 public Vector2 In(Gebiet g)=>schrein>=0?g.shrines[schrein].P:zone>=0?g.zones[zone].P:punkt;
}
public struct Vorspannperson { // im Rahmen der Figur: x rechts, y nach vorn; wer nicht geht, blickt nach `nach`
 public Vector2 von,nach;public float tempo;public string pose;
 public static Vorspannperson Geht(float x,float z,float nx,float nz,float tempo)=>new Vorspannperson{von=new Vector2(x,z),nach=new Vector2(nx,nz),tempo=tempo,pose="idle"};
 public static Vorspannperson Steht(float x,float z,float bx,float bz,string pose="idle")=>new Vorspannperson{von=new Vector2(x,z),nach=new Vector2(bx,bz),pose=pose};
}
public sealed class Vorspannbild {
 public string name;public float dauer;
 // Die Figur steht im Abstand `vor` vom Ort in Richtung `hin` und blickt zum Ort (oder zu `hin`, wenn blickHin), dazu `drehung` in Grad.
 public Vorspannort ort,hin;public float vor,drehung,frei=.3f;public bool blickHin;
 public string clip="ruhe";public float clipVon,clipTempo=1,clipBis=float.MaxValue;
 public int waffe=-1;                       // -1: Waffe der Klasse, 3: leere Hände, 4: weggesteckt am Körper, 5: wie 4, aber der Spielmann spielt die Laute
 public bool kopf;                          // Kamera und Schärfe am Gesicht statt an der ganzen Figur
 public Kamerastand von,bis;
 public Vector2 licht,belichtung=Vector2.one,ortslicht=Vector2.one,nick,geste=new Vector2(0,1.4f); // je Anfang und Ende; geste: Beginn und Dauer
 public float wolken=-1,regen=-1;
 public Vector2 flut=new Vector2(float.NaN,float.NaN);public bool flutMitFigur; // über dem Boden; mitFigur: das Ende wächst mit der Körpergröße
 public Vorspannperson[] leute={};           // höchstens vier; dieselbe Stelle in der Liste ist immer dieselbe Person
 public float geht,tempo=1.25f;             // Meter, die die Figur im Bild nach vorn geht; dazu clip leer lassen
 public int tier=-1;public float tierTempo;public Vector2 tierOrt,tierBlick; // tierTempo: läuft in m/s auf das Blickziel zu; Nummer in monsters, Ort und Blickziel im Rahmen der Figur
 public Szenenlicht[] lichter={};           // im Rahmen der Figur
 public Vorspannboot[] boote={};             // im Rahmen der Figur, je mit einer Hecklaterne
 public bool ohneFigur;
 public int fliehende;public bool leer;     // Leute, die an der Figur vorbei fliehen; leer: Bewohner fehlen im Bild
 public float blendeEin,blendeAus;
 public string[] texte={};public Vector2[] zeiten={}; // je Satz Beginn und Dauer
 public string ton;public string tonart="bruch";public Vector3 tonwerte; // Beginn, Lautstärke, Tonhöhe
 public float[] nachhall={};                // derselbe Ton noch einmal, je Beginn
}
public static class Vorspanndaten {
 static Kamerastand K(float ax,float ay,float az,float bx,float by,float bz,float fov,float iris=0)=>new Kamerastand(new Vector3(ax,ay,az),new Vector3(bx,by,bz),fov,iris);
 static Vector2 V(float a,float b)=>new Vector2(a,b);
 static Vorspannperson G(float x,float z,float nx,float nz,float tempo)=>Vorspannperson.Geht(x,z,nx,nz,tempo);
 static Vorspannperson S(float x,float z,float bx,float bz,string pose="idle")=>Vorspannperson.Steht(x,z,bx,bz,pose);
 static Szenenlicht Fern(float x,float y,float z,float dauer=1e6f)=>new Szenenlicht{von=new Vector3(x,y,z),nach=new Vector3(x,y,z),dauer=dauer,aus=1.2f,farbe=0xff9a3c,gross=.42f,kraft=5,weit=5};
 static Szenenlicht Leuchtpfeil(float ab,float x)=>new Szenenlicht{von=new Vector3(0,1.5f,.7f),nach=new Vector3(x,9,46),bogen=7,ab=ab,dauer=2.6f,ein=.05f,aus=.9f,gross=.34f,kraft=9,weit=9,schweif=.4f};
 // Schlüssel: Stelle in Erstellwahl.Voelker und Herkunft
 public static readonly Dictionary<(int volk,int herkunft),Vorspannbild[]> Rueckblick=new Dictionary<(int volk,int herkunft),Vorspannbild[]>{
  // Aschenvolk
  [(0,0)]=new[]{
   new Vorspannbild{name="feuer",dauer=8,ort=Vorspannort.Frei(5.31f,57.8f),hin=Vorspannort.Frei(10,57.4f),vor=1.75f,frei=.25f,waffe=3,blendeEin=1.2f,leer=true,
    von=K(1.5f,1.7f,-1.9f,-.2f,1.05f,1.8f,44,.12f),bis=K(1.1f,1.6f,-1.5f,-.1f,1.05f,2,42,.12f),licht=V(.685f,.69f),belichtung=V(1.25f,1.25f),
    leute=new[]{S(-.5f,3.6f,0,1.7f),S(2.3f,2.3f,0,1.6f),S(-2.3f,1.9f,0,1.6f),S(.8f,3.9f,0,1.7f)},
    texte=new[]{"Du kamst fremd ans Feuer. Sie rückten zusammen."},zeiten=new[]{V(1,6)}},
   new Vorspannbild{name="platz",dauer=7,ort=Vorspannort.Frei(5.31f,57.8f),hin=Vorspannort.Frei(10,57.4f),vor=1.75f,frei=.25f,waffe=3,kopf=true,leer=true,
    von=K(.75f,-.1f,1.35f,0,-.03f,0,32,.4f),bis=K(.55f,-.06f,1.1f,0,-.01f,0,30,.5f),licht=V(.70f,.705f),belichtung=V(1.25f,1.2f),nick=V(3,9),geste=V(2.2f,1.8f),blendeAus=.8f,
    texte=new[]{"Wer dich hereinrief, weißt du nicht mehr."},zeiten=new[]{V(.9f,5.2f)}}},
  [(1,0)]=new[]{
   new Vorspannbild{name="glut",dauer=8,ort=Vorspannort.Frei(2.44f,46.34f),hin=Vorspannort.Frei(2.2f,54),vor=1.6f,waffe=3,blendeEin=1.2f,leer=true,
    von=K(-2.9f,1.5f,.3f,0,1.1f,.75f,42,.1f),bis=K(-2.4f,1.45f,.2f,0,1.15f,.65f,40,.15f),ortslicht=V(.5f,.5f),licht=V(.655f,.665f),belichtung=V(1.2f,1.25f),nick=V(8,2),geste=V(2.5f,1.6f),
    texte=new[]{"Deine Sippe schürte die Feuer am Salzgrat."},zeiten=new[]{V(1,6)}},
   new Vorspannbild{name="allein",dauer=7.5f,ort=Vorspannort.Frei(2.44f,46.34f),hin=Vorspannort.Frei(2.2f,54),vor=1.6f,ohneFigur=true,leer=true,
    von=K(-2.3f,1.55f,.1f,0,.95f,1.6f,42,.12f),bis=K(-1.8f,1.5f,.3f,0,1.0f,1.6f,40,.15f),ortslicht=V(.8f,.8f),licht=V(.70f,.71f),belichtung=V(1.3f,1.15f),wolken=.25f,regen=.2f,flut=V(.35f,.62f),blendeAus=1,
    texte=new[]{"In der Flutnacht brannte eines weiter. Es war niemand mehr da."},zeiten=new[]{V(.9f,5.8f)}}},
  [(2,0)]=new[]{
   new Vorspannbild{name="ausblick",dauer=8.5f,ort=Vorspannort.Ufer(0),hin=Vorspannort.Ufer(10),vor=2.8f,waffe=3,blendeEin=1.2f,
    von=K(-1.6f,1.8f,-2.7f,.2f,1.25f,8,42,.08f),bis=K(-1.2f,1.75f,-2.2f,.2f,1.3f,8,40,.08f),licht=V(.69f,.70f),belichtung=V(1.35f,1.35f),
    lichter=new[]{Fern(-4.6f,.55f,9.3f),Fern(-2.3f,.5f,9.8f),Fern(3.4f,.6f,9.4f),Fern(-.4f,.5f,10,5.4f)},
    texte=new[]{"Jede Nacht zähltest du die Feuer am anderen Ufer."},zeiten=new[]{V(1,6.4f)}},
   new Vorspannbild{name="erloschen",dauer=7,ort=Vorspannort.Ufer(0),hin=Vorspannort.Ufer(10),vor=2.8f,waffe=3,kopf=true,
    von=K(-.8f,0,1.2f,0,0,0,32,.4f),bis=K(-.6f,.02f,1.0f,0,.01f,0,30,.5f),licht=V(.70f,.705f),belichtung=V(1.5f,1.4f),blendeAus=.8f,
    texte=new[]{"Eines erlosch, bevor die Flut kam. Du sahst es zuerst."},zeiten=new[]{V(.9f,5.4f)}}},
  // Gezeitenvolk
  [(0,1)]=new[]{
   new Vorspannbild{name="ueberfahrt",dauer=8,ort=Vorspannort.Ufer(0),hin=Vorspannort.Ufer(10),vor=2.8f,waffe=3,blendeEin=1.2f,
    von=K(-2.1f,1.55f,-2.6f,.7f,1.1f,1.6f,46,.12f),bis=K(-1.7f,1.5f,-2.2f,.8f,1.15f,1.8f,44,.12f),licht=V(.51f,.53f),
    leute=new[]{G(1.9f,-.9f,1.2f,2.0f,.42f),G(2.9f,-1.4f,2.2f,1.8f,.45f),G(3.9f,-1.9f,3.2f,1.7f,.48f)},
    texte=new[]{"Du schriebst jeden auf, der über das Wasser ging."},zeiten=new[]{V(1,6)}},
   new Vorspannbild{name="seite",dauer=7,ort=Vorspannort.Ufer(0),hin=Vorspannort.Ufer(10),vor=2.8f,waffe=3,kopf=true,
    von=K(.7f,.0f,1.2f,0,-.02f,0,32,.4f),bis=K(.5f,.02f,1.0f,0,0,0,30,.5f),licht=V(.55f,.57f),belichtung=V(1.2f,1.2f),nick=V(14,2),geste=V(2.4f,1.8f),blendeAus=.8f,
    texte=new[]{"Eine Seite ist leer. Das war sie nicht immer."},zeiten=new[]{V(.9f,5.2f)}}},
  [(1,1)]=new[]{
   new Vorspannbild{name="stein",dauer=8,ort=Vorspannort.Frei(30.5f,66.5f),hin=Vorspannort.Zone(16),vor=2.6f,waffe=3,blendeEin=1.2f,
    von=K(-1.9f,1.5f,-2.4f,.1f,1.25f,1.8f,42,.12f),bis=K(-1.5f,1.45f,-1.9f,.1f,1.3f,2,40,.12f),licht=V(.50f,.52f),
    texte=new[]{"Deine Sippe setzte die Steine der Mole. Jeder trägt euer Zeichen."},zeiten=new[]{V(1,6.4f)}},
   new Vorspannbild{name="zeichen",dauer=7,ort=Vorspannort.Frei(30.5f,66.5f),hin=Vorspannort.Zone(16),vor=2.6f,waffe=3,kopf=true,
    von=K(.75f,.02f,1.15f,0,0,0,32,.4f),bis=K(.55f,.03f,.98f,0,.01f,0,30,.5f),licht=V(.55f,.57f),nick=V(0,7),geste=V(2,1.6f),blendeAus=.8f,
    texte=new[]{"Einer trägt ein fremdes. Niemand weiß, seit wann."},zeiten=new[]{V(.9f,5.2f)}}},
  [(2,1)]=new[]{
   new Vorspannbild{name="lauschen",dauer=7.5f,ort=Vorspannort.Ufer(0),hin=Vorspannort.Ufer(10),vor=2.2f,waffe=3,kopf=true,blendeEin=1.2f,
    von=K(1.2f,.05f,.75f,0,0,0,32,.35f),bis=K(1.0f,.05f,.55f,0,.01f,0,30,.45f),licht=V(.60f,.61f),belichtung=V(1.5f,1.5f),nick=V(0,5),geste=V(1.6f,1.6f),
    ton="dark",tonart="effekt",tonwerte=new Vector3(1.0f,.5f,.5f),texte=new[]{"Du hörtest die Flut, lange bevor sie kam."},zeiten=new[]{V(1,5.4f)}},
   new Vorspannbild{name="gewarnt",dauer=8,ort=Vorspannort.Ufer(0),hin=Vorspannort.Ufer(10),vor=2.2f,blickHin=true,waffe=3,
    von=K(1.1f,1.6f,-2.2f,-.2f,1.2f,5,42,.1f),bis=K(.8f,1.55f,-1.8f,-.2f,1.2f,5,40,.1f),licht=V(.61f,.62f),belichtung=V(1.6f,1.6f),blendeAus=.9f,
    leute=new[]{G(-1.7f,3.0f,-3.2f,17,1.0f),G(.9f,4.2f,1.6f,18,.95f),G(-.4f,5.6f,-.6f,19,1.05f)},
    texte=new[]{"Du hast gewarnt. Niemand drehte sich um."},zeiten=new[]{V(.9f,5.6f)}}},
  // Glockenhirten
  [(0,2)]=new[]{
   new Vorspannbild{name="weide",dauer=8,ort=Vorspannort.Zone(16),hin=Vorspannort.Zone(3),vor=1,blickHin=true,waffe=3,blendeEin=1.2f,tier=7,tierOrt=V(-1.0f,2.7f),tierBlick=V(3,3.4f),
    von=K(2.0f,1.65f,-2.2f,-.4f,1.05f,1.9f,42,.1f),bis=K(1.6f,1.6f,-1.8f,-.4f,1.1f,2.1f,40,.1f),licht=V(.50f,.52f),
    texte=new[]{"Du kanntest jedes Tier beim Namen."},zeiten=new[]{V(1,5.6f)}},
   new Vorspannbild{name="hirte",dauer=7,ort=Vorspannort.Zone(16),hin=Vorspannort.Zone(3),vor=1,blickHin=true,waffe=3,kopf=true,
    von=K(-.75f,.0f,1.25f,0,-.01f,0,32,.4f),bis=K(-.55f,.02f,1.0f,0,0,0,30,.5f),licht=V(.56f,.58f),nick=V(0,8),geste=V(2.2f,1.6f),blendeAus=.8f,
    texte=new[]{"Nur den Hirten, der neben dir ging, nicht mehr."},zeiten=new[]{V(.9f,5.2f)}}},
  [(2,2)]=new[]{
   new Vorspannbild{name="abend",dauer=8.5f,ort=Vorspannort.Schrein(7),hin=Vorspannort.Zone(0),vor=2.6f,waffe=3,blendeEin=1.2f,
    von=K(1.4f,1.6f,-2.0f,-.1f,1.45f,1.6f,42,.12f),bis=K(1.0f,1.55f,-1.5f,-.1f,1.5f,1.8f,40,.15f),licht=V(.63f,.64f),belichtung=V(1.1f,1.1f),
    ton="Glocke",tonwerte=new Vector3(1.0f,.8f,.93f),texte=new[]{"Eines Abends klang eine Glocke falsch. Nur du hast es gehört."},zeiten=new[]{V(1.4f,6.4f)}},
   new Vorspannbild{name="geschwiegen",dauer=6.5f,ort=Vorspannort.Schrein(7),hin=Vorspannort.Zone(0),vor=2.6f,drehung=140,waffe=3,kopf=true,
    von=K(-.75f,.02f,1.1f,0,0,0,32,.45f),bis=K(-.55f,.03f,.95f,0,.01f,0,30,.55f),licht=V(.65f,.655f),belichtung=V(1.2f,1.2f),nick=V(0,9),geste=V(1.6f,1.8f),blendeAus=.8f,
    texte=new[]{"Du hast nichts gesagt."},zeiten=new[]{V(.9f,4.2f)}}},
  [(1,2)]=new[]{
   new Vorspannbild{name="giesser",dauer=8.5f,ort=Vorspannort.Schrein(7),hin=Vorspannort.Zone(0),vor=1.5f,waffe=3,blendeEin=1.2f,
    von=K(-1.7f,1.3f,-2.2f,.1f,1.45f,1.1f,40,.15f),bis=K(-1.2f,1.4f,-1.7f,.1f,1.5f,1.2f,37,.25f),licht=new Vector2(.50f,.53f),
    texte=new[]{"Deine Sippe goss die Glocken im Bruch. Jede bekam ihren eigenen Ton."},zeiten=new[]{new Vector2(1,6.8f)}},
   new Vorspannbild{name="ohr",dauer=7,ort=Vorspannort.Schrein(7),hin=Vorspannort.Zone(0),vor=1.5f,drehung=154.8f,waffe=3,kopf=true,
    von=K(.75f,.02f,.95f,0,0,0,32,.45f),bis=K(.55f,.03f,.85f,0,.01f,0,30,.55f),licht=new Vector2(.53f,.55f),nick=new Vector2(0,6),geste=new Vector2(1.4f,1.6f),blendeAus=.8f,
    ton="Glocke",tonwerte=new Vector3(.8f,.8f,1.12f),texte=new[]{"Eine davon war deine. Du hättest sie unter hundert erkannt."},zeiten=new[]{new Vector2(.8f,5.4f)}}}
 };
 // Schlüssel: Nummer stil der Klasse
 public static readonly Dictionary<int,Vorspannbild[]> Auftritt=new Dictionary<int,Vorspannbild[]>{
  [0]=new[]{
   new Vorspannbild{name="licht",dauer=9,ort=Vorspannort.Zone(11),hin=Vorspannort.Frei(0,54),blickHin=true,frei=.4f,clip="stab",clipVon=2.5f,clipTempo=.12f,clipBis=2.86f,blendeEin=1,
    von=K(1.9f,1.2f,3.2f,-.3f,1.35f,0,46),bis=K(1.35f,1.05f,2.8f,-.1f,1.35f,0,42,.12f),licht=V(.68f,.69f),belichtung=V(1.35f,1.35f),wolken=.25f,regen=.25f,leer=true,flut=V(.05f,.28f),
    lichter=new[]{new Szenenlicht{amGriff=true,ab=.8f,ein=1.6f,farbe=0xbcd6ff,gross=.34f,kraft=4.5f,weit=9}},
    leute=new[]{G(1.7f,-6,1.5f,9,1.2f),G(-1.6f,-4.4f,-1.7f,10,1.15f),G(2.3f,-9,1.9f,7,1.25f),G(-2.2f,-8,-1.9f,8,1.2f)},
    texte=new[]{"In der Flutnacht hieltest du ein Licht über das Wasser.","Solange es brannte, fanden sie hinüber."},zeiten=new[]{V(.8f,4.2f),V(5.1f,3.8f)}},
   new Vorspannbild{name="dunkel",dauer=7,ort=Vorspannort.Zone(11),hin=Vorspannort.Frei(0,54),blickHin=true,frei=.4f,clip="stab",clipVon=2.86f,clipTempo=0,
    von=K(-1.4f,1.9f,3.4f,0,1.1f,0,40,.12f),bis=K(-.8f,1.8f,2.6f,0,1.25f,0,38,.2f),licht=V(.69f,.70f),belichtung=V(1.35f,1.2f),wolken=.25f,regen=.35f,leer=true,flut=V(.35f,1.05f),flutMitFigur=true,blendeAus=1.6f,
    lichter=new[]{new Szenenlicht{amGriff=true,ein=.01f,dauer=5.9f,aus=2.6f,farbe=0xbcd6ff,gross=.34f,kraft=4.5f,weit=9}},
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.6f,.8f,.55f),texte=new[]{"Dann ging es aus, und das Wasser kam auch zu dir."},zeiten=new[]{V(.7f,4.6f)}}},
  [1]=new[]{
   new Vorspannbild{name="leuchtpfeil",dauer=9,ort=Vorspannort.Frei(0,46.8f),hin=Vorspannort.Frei(0,0),blickHin=true,frei=.4f,clip="bogen",clipVon=.1f,clipTempo=.36f,blendeEin=1,
    von=K(-1.7f,1.75f,-3.2f,.2f,1.9f,7,46),bis=K(-1.3f,1.5f,-2.6f,.2f,2.1f,7,44,.06f),licht=V(.68f,.69f),belichtung=V(1.35f,1.35f),wolken=.25f,regen=.2f,leer=true,flut=V(-.05f,.2f),
    lichter=new[]{Leuchtpfeil(1.42f,-3),Leuchtpfeil(3.89f,4),Leuchtpfeil(6.36f,0)},
    leute=new[]{G(1.7f,9,1.5f,-5,1.3f),G(-1.6f,12,-1.5f,-3,1.35f),G(1.3f,16,1.6f,-1,1.4f)},
    texte=new[]{"In der Flutnacht schossest du Feuer in den Himmel.","Wer ihm folgte, fand den Weg."},zeiten=new[]{V(.8f,3.8f),V(4.9f,3.6f)}},
   new Vorspannbild{name="koecher",dauer=7,ort=Vorspannort.Frei(0,46.8f),hin=Vorspannort.Frei(0,0),blickHin=true,frei=.4f,clip="bogen",clipVon=.234f,clipTempo=0,
    von=K(1.5f,2.0f,3.6f,0,.95f,0,40,.12f),bis=K(.8f,1.85f,2.6f,0,1.15f,0,38,.2f),licht=V(.69f,.70f),belichtung=V(1.35f,1.2f),wolken=.25f,regen=.35f,leer=true,flut=V(.3f,1.05f),flutMitFigur=true,ortslicht=V(1,.35f),blendeAus=1.6f,
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.6f,.8f,.55f),texte=new[]{"Dann war der Köcher leer, und das Wasser kam zu dir."},zeiten=new[]{V(.7f,5.7f)}}},
  [3]=new[]{
   new Vorspannbild{name="hand",dauer=8.5f,ort=Vorspannort.Frei(0,42),hin=Vorspannort.Frei(0,54),blickHin=true,frei=.4f,clip="hand",clipVon=4.12f,clipTempo=.02f,clipBis=4.22f,blendeEin=1,
    von=K(1.7f,1.55f,2.5f,-.25f,1.3f,.3f,46,.1f),bis=K(1.35f,1.5f,2.1f,-.25f,1.35f,.3f,45,.12f),licht=V(.68f,.69f),belichtung=V(1.35f,1.35f),wolken=.25f,regen=.35f,leer=true,flut=V(.35f,.6f),
    leute=new[]{S(-.55f,.70f,0,0)},
    texte=new[]{"In der Flutnacht hattest du nur deine Hände.","Mit einer hieltest du jemanden fest."},zeiten=new[]{V(.8f,3.4f),V(4.6f,3.4f)}},
   new Vorspannbild{name="leere",dauer=7,ort=Vorspannort.Frei(0,42),hin=Vorspannort.Frei(0,54),blickHin=true,frei=.4f,clip="hand",clipVon=4.22f,clipTempo=0,
    von=K(-1.4f,1.9f,3.3f,0,1.05f,0,40,.12f),bis=K(-.8f,1.8f,2.6f,0,1.2f,0,38,.2f),licht=V(.69f,.70f),belichtung=V(1.6f,1.4f),wolken=.25f,regen=.35f,leer=true,flut=V(.6f,1.1f),flutMitFigur=true,ortslicht=V(1,.35f),blendeAus=1.6f,
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.2f,.8f,.55f),texte=new[]{"Dann griffst du ins Leere."},zeiten=new[]{V(.7f,4.4f)}}},
  [2]=new[]{
   new Vorspannbild{name="tor",dauer=9,ort=Vorspannort.Frei(0,42),hin=Vorspannort.Frei(0,0),blickHin=true,frei=.4f,clip="klinge",clipVon=2.85f,clipTempo=.16f,clipBis=3.36f,blendeEin=1,
    von=K(1.9f,1.05f,3.0f,-.3f,1.25f,0,46),bis=K(1.3f,.95f,2.7f,-.1f,1.25f,0,42,.12f),licht=new Vector2(.67f,.68f),belichtung=new Vector2(1.35f,1.35f),
    wolken=.25f,regen=.35f,leer=true,flut=new Vector2(-.05f,.22f),fliehende=4,
    texte=new[]{"In der Flutnacht hieltest du den Weg frei.","Alle anderen kamen durch."},zeiten=new[]{new Vector2(.8f,3.4f),new Vector2(4.8f,3.6f)}},
   new Vorspannbild{name="wasser",dauer=7,ort=Vorspannort.Frei(0,42),hin=Vorspannort.Frei(0,0),blickHin=true,frei=.4f,clip="klinge",clipVon=3.36f,clipTempo=0,
    von=K(1.5f,2.0f,3.6f,0,.95f,0,40,.12f),bis=K(.8f,1.85f,2.6f,0,1.15f,0,38,.2f),licht=new Vector2(.68f,.69f),belichtung=new Vector2(1.35f,1.2f),
    wolken=.25f,regen=.35f,leer=true,flut=new Vector2(.3f,1.05f),flutMitFigur=true,ortslicht=new Vector2(1,.35f),blendeAus=1.6f,
    ton="dark",tonart="effekt",tonwerte=new Vector3(3.6f,.8f,.55f),texte=new[]{"Dann kam das Wasser auch zu dir."},zeiten=new[]{new Vector2(.7f,4.6f)}}}
 };
 // Der Satz nach dem eigenen Namen. Ohne Eintrag gilt der allgemeine.
 static readonly Dictionary<(int volk,int herkunft),string> ruf=new Dictionary<(int volk,int herkunft),string>{
  [(0,0)]="So rief dich schon einmal jemand. Ans Feuer.",
  [(1,0)]="Irgendwo brennt noch ein Feuer. Also wartet jemand.",
  [(2,0)]="Am anderen Ufer brennt wieder ein Licht.",
  [(0,1)]="Dein Name steht also noch geschrieben.",
  [(1,1)]="Und das Zeichen auf dem Stein? Wem gehört es?",
  [(2,1)]="Diesmal hörst du genau hin.",
  [(0,2)]="So hat dich nur einer gerufen.",
  [(1,2)]="Das ist deine Glocke. Aber sie klingt falsch.",
  [(2,2)]="Derselbe falsche Ton. Diesmal sagst du es."};
 public static string Ruf(int volk,int herkunft)=>ruf.TryGetValue((volk,herkunft),out var t)?t:"Jetzt weißt du es wieder.";
 // Alles, was in der Erstellung wählbar ist, braucht hier Rückblick, Ruf und Auftritt. null = vollständig.
 public static string Luecke(){
  for(int v=0;v<Erstellwahl.Voelker.Length;v++)for(int h=0;h<Herkunft.Anzahl;h++)if(!Rueckblick.ContainsKey((v,h))||!ruf.ContainsKey((v,h)))return "Rückblick oder Ruf für "+Erstellwahl.Voelker[v].name+", Herkunft "+h;
  foreach(var k in Erstellwahl.Klassen)if(!Auftritt.ContainsKey(k.stil))return "Auftritt für "+k.name;
  return null;
 }
}
}
