using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using F=Aschflut.Figurform.F;
namespace Aschflut {
// Ausbilder und Dienstleute am Feuer als eigene Menschen (O52): Gesicht, Körperbau, Größe, Alter, Haar, Farben, Schnitt und Haltung.
// Hier stehen nur Daten. Wer nicht in der Tabelle steht, sieht aus wie bisher (Beruf und Form).
public sealed class Feuerperson {
 public Dorfperson p;             // dieselben Angaben wie bei den Dorfleuten (Dorfpersonen.cs)
 public int modell=3;             // 0 bis 2 Frauenkörper, 3 Männerkörper
 public int kopf=3;               // Männer: Kopfvorlage 3 bis 5
 public string serie="nebel";     // Frauen: Schnitt des Gewands (glut, nebel, hirsch)
 public int grund,einsatz;        // Frauen: Farben des Gewands (sRGB)
 public bool alte;                // eigener Körper mit Kopftuch, Schultertuch und langem Kleid (Altfrau)
 public Vector3 hell;             // Männer: eigene Helligkeit der Haut, null = nach Hautton
 public bool brille;              // Frauen: Brille
 public bool gurt;                // Werkzeuggurt, Schürze und Mütze des Berufs
 public string Arbeit=>"#"+p.name;
 // Alles, was das Bild bestimmt. Ändert sich etwas, gilt eine abgelegte Sammelfigur nicht mehr.
 public string Kennung=>FormattableString.Invariant($"{p.id}|{p.jahre}|{p.schnitt}|{p.fuelle}|{(int)p.umriss}|{ColorUtility.ToHtmlStringRGBA(p.stoff)}|{ColorUtility.ToHtmlStringRGBA(p.zweit)}|{ColorUtility.ToHtmlStringRGBA(p.leder)}|{ColorUtility.ToHtmlStringRGBA(p.umhang)}|{modell}|{kopf}|{serie}|{grund:x}|{einsatz:x}|{alte}|{gurt}|{hell}|{brille}|2");
}
public static class Feuerleute {
 static Color C(int rgb)=>Daten.Farbe(rgb);
 static Eigenfigur G(int haut,int haar,int auge,int bart,int frisur,float groesse,params (F f,float w)[] regler){
  var g=new Eigenfigur{version=Eigenfigur.Version,haut=haut,haar=haar,auge=auge,bart=bart,frisur=frisur,groesse=groesse};foreach(var (f,w) in regler)g.Setze((int)f,w);return g;}
 // Haut 1 bis 6, Haar 1 Schwarz 2 Kastanie 3 Kupfer 4 Honig 5 Asche 6 Silber, Bart 1 ohne 2 kurz 3 lang, Frisur 1 halboffen 2 hochgesteckt 3 geflochten.
 public static readonly Feuerperson[] Alle={
  new Feuerperson{alte=true,modell=0,p=new Dorfperson{id="feuer.ottilie",name="Ottilie",mann=false,jahre=73,merkmal="alt und gebeugt, Kopftuch, Schultertuch, langes Kleid",
   miene=-.05f,brauen=new Vector4(1.6f,.5f,-1.8f,.8f),stoff=C(0x3F4C5C),zweit=C(0xB9A98C),leder=C(0x9A8468),
   gestalt=G(2,6,5,0,0,-.9f,(F.Wangen,-.6f),(F.Wangenknochen,.7f),(F.Kiefer,-.5f),(F.Kinnlaenge,.5f),(F.Nasenlaenge,.7f),(F.Nasenruecken,.8f),(F.Nasenspitze,-.6f),(F.Lider,.4f),(F.Lippen,-.7f),(F.Mundbreite,.3f),(F.Augentiefe,.4f))}},
  new Feuerperson{kopf=5,hell=new Vector3(1.75f,1.95f,2.15f),p=new Dorfperson{id="feuer.wieland",name="Glockenmeister Wieland",jahre=46,schnitt=0,fuelle=.55f,merkmal="groß und breit, helle Haut, honigblondes volles Haar, langer Bart, Lederweste",
   ruecken=-2,stand=1.25f,takt=3.4f,standbein=.5f,kopfneigung=-3,kopfdreh=8,armlage=.8f,stoff=C(0xB4A888),zweit=C(0x7C3B2A),leder=C(0x5A3A24),umriss=Umriss.Weste|Umriss.WeiteHose|Umriss.OhneHalstuch,
   links=Armruhe.Guertel,gestalt=G(1,4,4,3,0,1,(F.Statur,.8f),(F.Muskeln,.9f),(F.Schultern,1),(F.Brustkorb,1),(F.Taille,.5f),(F.Halsdicke,1),(F.Armumfang,1),(F.Haende,.8f),(F.Kiefer,.9f),(F.Wangen,.6f),(F.Nasenbreite,.9f),(F.Nasenlaenge,-.3f),(F.Brauen,-.5f),(F.Stirnbreite,.6f))}},
  new Feuerperson{modell=1,serie="hirsch",grund=0x8A3B2C,einsatz=0xC9973F,p=new Dorfperson{id="feuer.hedda",name="Dachläuferin Hedda",mann=false,jahre=23,merkmal="jung und drahtig, dunkle Haut, schwarzes geflochtenes Haar, rostrote Kleidung",
   ruecken=-1,stand=.7f,takt=6.2f,standbein=-.8f,schritt=.5f,kopfneigung=4,kopfdreh=-9,armlage=.1f,stoff=C(0x8A3B2C),zweit=C(0xC9973F),leder=C(0x3B2A20),
   gestalt=G(6,1,2,0,3,.15f,(F.Statur,-.6f),(F.Muskeln,.4f),(F.Taille,-.5f),(F.Beinlaenge,.6f),(F.Halslaenge,.4f),(F.Kiefer,-.5f),(F.Kinnlaenge,-.4f),(F.Wangenknochen,.9f),(F.Wangen,.2f),(F.Nasenbreite,.8f),(F.Nasenlaenge,-.5f),(F.Nasenruecken,-.5f),(F.Lippen,.9f),(F.Mundbreite,.4f),(F.Augengroesse,.5f),(F.Augenneigung,.4f))}},
 };
 static Dictionary<string,Feuerperson> nach;
 public static Feuerperson Von(string name){
  if(nach==null){var d=new Dictionary<string,Feuerperson>(StringComparer.Ordinal);foreach(var x in Alle)d.Add(x.p.name,x);nach=d;}
  return name!=null&&nach.TryGetValue(name,out var a)?a:null;}
 internal static bool Aus; // Proben: alle wie früher
 public static Feuerperson Von(NetzFigur n)=>Aus||n==null||n.art!="bewohner"?null:Von(n.name);
 // Gewandfarben, Aufruf aus Zunftstoff mit "#Name".
 internal static int Farbe(string arbeit,bool einsatz){var a=Von(arbeit.Substring(1));return a==null?0x534543:einsatz?a.einsatz:a.grund;}
 // Eigene Ruhehaltung, gleich für den vollen Körper und die Sammelfigur.
 internal static void Haltung(Skelett r,Feuerperson a,float w,float zeit){
  if(w<=.001f)return;if(a.alte){Altfrau.Beugen(r,w);Altfrau.Handhaltung(r,w);return;}
  Ruhehaltung.Beine(r,a.p,w,zeit);if(a.modell!=3)return; // über dem weiten Rock hängen die Arme, wie das Gewand geschnitten ist
  Ruhehaltung.Arm(r,-1,a.p.links,w,zeit,a.p);Ruhehaltung.Arm(r,1,a.p.rechts,w,zeit,a.p);
 }
}
public partial class Fahrt {
 // Männer: Alter, Haarschnitt, Leibesfülle, Stofffarben und zusätzliche Kleidungsteile. Der Körper bleibt dieser Person im Vorrat vorbehalten.
 static void FeuerFrau(NetzPaket k,Feuerperson a){k.person.brille=a.brille;k.person.Anziehen();}
 static void FeuerMann(NetzPaket k,Feuerperson a){
  var p=a.p;if(k.person.form!=null)k.person.form.fuelle=p.fuelle;
  foreach(var r in k.falk.Darstellung.GetComponentsInChildren<Renderer>(true))foreach(var m in r.sharedMaterials){
   if(!m)continue;if(m.HasProperty("_Art")){int art=m.GetInt("_Art");if(art==50){m.SetFloat("_Alter",p.Alter);m.SetFloat("_Haarschnitt",p.schnitt);m.SetFloat("_Stoppeln",1);}else if(art==53)m.SetFloat("_Haarschnitt",p.schnitt);if(a.hell!=default&&(art==50||art==52))m.SetVector("_Hautton",new Vector4(a.hell.x,a.hell.y,a.hell.z,1));}
   if(m.HasProperty("_Farbe")&&!r.name.StartsWith("Dorfkleid"))Dorfmann.Faerben(m,p);}
  Dorfmann.Haarton(k.falk.Darstellung.transform,p);k.umriss??=new Dorfkleid(k.falk.Darstellung.transform,p);
 }
 // Die alte Frau hat einen eigenen Körper. Er bleibt verborgen im Vorrat, bis er wieder gebraucht wird.
 internal static Func<Gestalt> NetzGast;
 sealed class Feuergast {public Feuerperson wer;public Gestalt g;public Altfrau alte;public void Dispose(){alte.Dispose();g.Dispose();}}
 readonly List<Feuergast> feuerVorrat=new List<Feuergast>();
 Feuergast FeuergastHolen(Feuerperson a){
  for(int i=0;i<feuerVorrat.Count;i++)if(feuerVorrat[i].wer==a){var x=feuerVorrat[i];feuerVorrat.RemoveAt(i);x.g.Zeige(true);return x;}
  var g=NetzGast();try{g.kopf.Persoenlich(a.p);var f=new Feuergast{wer=a,g=g,alte=new Altfrau(g)};g.Zeige(true);return f;}catch{g.Dispose();throw;}
 }
 void FeuergastZurueck(Feuergast f){if(f==null)return;if(!f.g.ort)return;f.g.Zeige(false);f.g.ort.SetParent(null,false);feuerVorrat.Add(f);}
 void FeuerVorratLeeren(){foreach(var f in feuerVorrat)f.Dispose();feuerVorrat.Clear();}
}
}
