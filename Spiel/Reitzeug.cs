using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Zahme Tiere mit Fell: Reithirsch, Glutläufer und Zugtier. Netze aus Wild3.bin und Wild4.bin (tools/reittiere/reittiere.py).
// Teile je Datei: Haut nah, Haut fern, Zeug. Das Zeug hängt an denselben Gelenken wie der Rücken und biegt sich mit ihm.
public enum Zahm {Nein,Hirsch,Reithirsch,Reitlaeufer,Zugtier}
public static class Reitmass {
 // Werte in Metern aus der Ausgabe von reittiere.py, MASS wie dort.
 public static float Mass(Zahm z)=>z==Zahm.Hirsch||z==Zahm.Reithirsch?.583f:.62f;
 public static int Form(Zahm z)=>z==Zahm.Hirsch||z==Zahm.Reithirsch?3:4;
 // 1 Haut nah, 2 Haut fern, 4 Sattelzeug, 8 Zuggeschirr, 16 Büschel unter dem Sattel
 public static int Teile(Zahm z)=>z==Zahm.Hirsch?1|2|16:z==Zahm.Zugtier?1|2|8|16:1|2|4;
 public static float Groesse(Zahm z,float hoch)=>z==Zahm.Zugtier?.80f:hoch/(Form(z)==3?2.8f:2.55f);
 public static Vector3 Sitz(Zahm z)=>z==Zahm.Reitlaeufer?new Vector3(0,1.529f,.140f):new Vector3(0,1.398f,.085f);
 public static Vector3 Riemen(Zahm z)=>z==Zahm.Reitlaeufer?new Vector3(.377f,1.230f,.142f):new Vector3(.299f,1.075f,.083f);
 public static Vector3 Trense(Zahm z)=>z==Zahm.Reitlaeufer?new Vector3(.098f,1.043f,-1.284f):new Vector3(.062f,1.626f,-1.056f);
 // Hier läuft der Zügel des Glutläufers am Hals vorbei, unter Ohr und Horn.
 public static readonly Vector3 Halspunkt=new Vector3(.270f,1.125f,-.850f);
 public static readonly Vector3 Zugring=new Vector3(.394f,.995f,.096f);
 // Leib in Grundhaltung für den Stoff der Reitfigur, an Fell und Decke angepasst: je Punkt x, y, z und Radius.
 // 0 Brust, 1 Bauch, 2 Lende, 3 Kruppe, 4 Hüfte, 5 Knie, 6 Sprunggelenk (4 bis 6 links, rechts gespiegelt), 7 Rolle hinter dem Sattel
 // nur Glutläufer: 8 Schweifansatz, 9 Schweifmitte, 10 Quaste
 static readonly Vector4[] hirschLeib={new Vector4(0,1.075f,-.246f,.309f),new Vector4(0,1.081f,-.057f,.310f),new Vector4(0,1.101f,.254f,.296f),new Vector4(0,1.061f,.556f,.215f),new Vector4(-.124f,1.063f,.476f,.193f),new Vector4(-.172f,.756f,.311f,.130f),new Vector4(-.169f,.517f,.478f,.055f),new Vector4(-.185f,1.413f,.395f,.074f)},
  laeuferLeib={new Vector4(0,1.021f,-.458f,.370f),new Vector4(0,1.112f,.006f,.433f),new Vector4(0,1.115f,.276f,.395f),new Vector4(0,1.079f,.634f,.349f),new Vector4(-.199f,.940f,.594f,.237f),new Vector4(-.226f,.753f,.447f,.159f),new Vector4(-.226f,.496f,.722f,.062f),new Vector4(-.185f,1.551f,.455f,.074f),
  new Vector4(0,1.325f,.920f,.092f),new Vector4(0,.980f,1.005f,.050f),new Vector4(0,.640f,1.030f,.105f)};
 public static Vector4[] Leib(Zahm z)=>Form(z)==3?hirschLeib:laeuferLeib;
 public static bool Da(Zahm z)=>File.Exists(Daten.Pfad("Wild"+Form(z)+".bin"));
}
// Zwei Steigbügel mit Riemen. Der feste Teil liegt im Sattelnetz, der lose reicht von der Schnalle am Blattrand bis zur Öse, gleich wie kurz die Beine sind.
sealed class Buegelpaar {
 readonly Jagdtier tier;readonly Transform[] eisen=new Transform[2],riemen=new Transform[2];
 public Buegelpaar(Jagdtier t){
  tier=t;Mesh b=t.Zubehoer(64),r=t.Zubehoer(128);
  for(int i=0;i<2;i++){eisen[i]=Teil("Steigbügel "+i,b);riemen[i]=Teil("Bügelriemen "+i,r);}
 }
 Transform Teil(string name,Mesh m){var o=Daten.Gruppe(name,tier.ort);o.layer=28;o.AddComponent<MeshFilter>().sharedMesh=m;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=tier.Stoff;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;return o.transform;}
 // Leer hängt der Bügel senkrecht neben dem Bauch.
 public Vector3 Haengt(int i,float lang){var a=tier.RiemenOrt(i);var seit=tier.ort.right*(i==0?1:-1);return a+seit*.01f+Vector3.down*lang;}
 public void Setze(int i,Vector3 tritt,Vector3 vor,float mass){
  var oben=tritt+Vector3.up*(.136f*mass);var an=tier.RiemenOrt(i);var weg=oben-an;float lang=Max(.05f,weg.magnitude);var ab=weg/lang;
  eisen[i].SetPositionAndRotation(tritt,Quaternion.LookRotation(vor,Vector3.up));eisen[i].localScale=Vector3.one*mass;
  riemen[i].SetPositionAndRotation(an,Quaternion.LookRotation(Vector3.ProjectOnPlane(vor,ab),-ab));riemen[i].localScale=new Vector3(1,lang,1);
 }
}
}
