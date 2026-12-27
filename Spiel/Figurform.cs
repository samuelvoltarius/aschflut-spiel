using System;
using static UnityEngine.Mathf;
namespace Aschflut {
// Regler der eigenen Gestalt. Werte -1..1 um die Grundform des Volkes; 0 ist immer eine stimmige Figur.
// Reihenfolge ist Teil des Spielstands: neue Regler nur hinten anhängen.
public static class Figurform {
 public enum F {Statur,Muskeln,Kopf,Halslaenge,Halsdicke,Schultern,Brustkorb,Rumpf,Taille,Huefte,Armlaenge,Beinlaenge,Haende,Fuesse,Armumfang,Beinumfang,
  Stirnhoehe,Stirnbreite,Wangenknochen,Wangen,Kiefer,Kinnlaenge,Kinnbreite,Ohren,Augengroesse,Augentiefe,Augenabstand,Augenneigung,Lider,Brauen,
  Nasenruecken,Nasenbreite,Nasenlaenge,Nasenspitze,Nasenfluegel,Mundbreite,Lippenform,Lippen,Mundwinkel,Ohrspitzen}
 public const int Koerper=16,Anzahl=40;
 public static readonly string[] Namen={"Statur","Muskulatur","Kopfgröße","Halslänge","Halsdicke","Schulterbreite","Brustkorb","Rumpflänge","Taille","Hüfte","Armlänge","Beinlänge","Hände","Füße","Armumfang","Beinumfang",
  "Stirnhöhe","Stirnbreite","Wangenknochen","Wangen","Kieferbreite","Kinnlänge","Kinnbreite","Ohrengröße","Augengröße","Augentiefe","Augenabstand","Augenneigung","Lider","Brauenhöhe",
  "Nasenrücken","Nasenbreite","Nasenlänge","Nasenspitze","Nasenflügel","Mundbreite","Lippenform","Lippenfülle","Mundwinkel","Ohrspitzen"};
 // Abschnitte der Seiten: Überschrift und erster Regler; der Abschnitt endet vor dem nächsten.
 public static readonly (string name,int von)[] Gruppen={("Gesamteindruck",0),("Kopf und Hals",2),("Rumpf",5),("Arme und Beine",10),("Stirn, Wangen, Kiefer",16),("Augen",24),("Nase",30),("Mund",35),("Ohren",39)};
 public static readonly string[] VolkNamen={"Mensch","Zwerg","Elf"};
 // Vorlagen je Seite. Leere Angaben bleiben 0.
 static float[] W(params (F f,float w)[] p){var a=new float[Anzahl];foreach(var (f,w) in p)a[(int)f]=w;return a;}
 public static readonly (string name,float[] w)[] KoerperVorlagen={
  ("Ausgewogen",W()),
  ("Drahtig",W((F.Statur,-.7f),(F.Muskeln,.35f),(F.Schultern,-.2f),(F.Taille,-.35f),(F.Armumfang,-.3f),(F.Beinumfang,-.25f))),
  ("Kräftig",W((F.Statur,.35f),(F.Muskeln,.8f),(F.Halsdicke,.45f),(F.Schultern,.6f),(F.Brustkorb,.5f),(F.Haende,.25f),(F.Armumfang,.45f),(F.Beinumfang,.4f))),
  ("Stattlich",W((F.Statur,.85f),(F.Halsdicke,.4f),(F.Brustkorb,.35f),(F.Taille,.6f),(F.Huefte,.5f),(F.Armumfang,.3f),(F.Beinumfang,.4f))),
  ("Hochgewachsen",W((F.Statur,-.25f),(F.Kopf,-.25f),(F.Halslaenge,.35f),(F.Armlaenge,.4f),(F.Beinlaenge,.65f))),
  ("Gedrungen",W((F.Statur,.45f),(F.Muskeln,.4f),(F.Halslaenge,-.4f),(F.Schultern,.35f),(F.Rumpf,.25f),(F.Beinlaenge,-.6f)))};
 public static readonly (string name,float[] w)[] GesichtVorlagen={
  ("Ausgewogen",W()),
  ("Markant",W((F.Wangenknochen,.5f),(F.Wangen,-.5f),(F.Kiefer,.55f),(F.Kinnlaenge,.25f),(F.Kinnbreite,.45f),(F.Nasenruecken,.4f),(F.Brauen,-.3f),(F.Augentiefe,.35f))),
  ("Sanft",W((F.Wangen,.45f),(F.Kiefer,-.35f),(F.Kinnlaenge,-.2f),(F.Augengroesse,.35f),(F.Nasenruecken,-.35f),(F.Nasenbreite,-.2f),(F.Lippen,.35f),(F.Mundwinkel,.3f))),
  ("Schmal",W((F.Stirnbreite,-.35f),(F.Wangen,-.45f),(F.Kiefer,-.6f),(F.Kinnlaenge,.4f),(F.Kinnbreite,-.45f),(F.Nasenlaenge,.25f),(F.Mundbreite,-.25f))),
  ("Rund",W((F.Stirnhoehe,-.2f),(F.Stirnbreite,.3f),(F.Wangen,.8f),(F.Kiefer,.35f),(F.Kinnlaenge,-.45f),(F.Nasenlaenge,-.3f),(F.Nasenspitze,.3f),(F.Mundwinkel,.2f))),
  ("Wach",W((F.Wangenknochen,.4f),(F.Augengroesse,.5f),(F.Augenneigung,.45f),(F.Lider,.4f),(F.Brauen,.45f),(F.Kinnbreite,-.25f))),
  ("Wettergegerbt",W((F.Stirnhoehe,.25f),(F.Wangenknochen,.35f),(F.Wangen,-.65f),(F.Augentiefe,.55f),(F.Lider,-.5f),(F.Nasenruecken,.6f),(F.Nasenlaenge,.35f),(F.Mundwinkel,-.35f),(F.Lippen,-.45f)))};
 // Sichtbare Hinweise bei Kombinationen, die in Rüstung oder Bewegung unruhig wirken. Verboten wird nichts.
 public static string Hinweis(float[] f,int volk){
  if(f==null||f.Length<Koerper)return null;float V(F a)=>f[(int)a];
  if(V(F.Statur)<-.6f&&V(F.Muskeln)>.6f)return "Sehr schmale Statur mit starker Muskulatur: Schultern und Arme wirken abgesetzt.";
  if(V(F.Beinlaenge)>.6f&&V(F.Rumpf)<-.6f)return "Lange Beine mit kurzem Rumpf: der Gürtel sitzt sehr hoch.";
  if(V(F.Kopf)>.7f&&V(F.Halsdicke)<-.5f)return "Großer Kopf auf dünnem Hals: Helme und Kragen stehen ab.";
  if(V(F.Schultern)<-.6f&&V(F.Huefte)>.7f)return "Schmale Schultern über breiter Hüfte: Schulterstücke sitzen schmal.";
  if(V(F.Haende)>.7f&&V(F.Armumfang)<-.6f)return "Große Hände an dünnen Armen: Handschuhe wirken weit.";
  return null;
 }
 public static bool Gueltig(float[] f){if(f==null||f.Length==0)return true;if(f.Length>Anzahl)return false;foreach(var x in f)if(!(x>=-1&&x<=1))return false;return true;}
 // Zufall mit Mitte: große Ausschläge sind selten, je Bereich bleibt die Figur stimmig.
 public static float Wurf(Random r)=>(float)Math.Round(Clamp((float)(r.NextDouble()+r.NextDouble()+r.NextDouble()-1.5)*.95f,-1,1),2);
}
}
