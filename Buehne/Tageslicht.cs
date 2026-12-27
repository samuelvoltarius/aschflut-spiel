using UnityEngine;
namespace Aschflut {
// Licht der offenen Welt je Tagesphase (0 Morgengrauen, .25 Vormittag, .55 Abend, .65 bis .95 Nacht).
// Die Phase kommt aus derselben Uhr wie Tiere und Bewohner (TalfaunaTal.TagLaenge). Das Wetter regelt
// weiter allein die Stärke der Sonne (Schauer.Aussenlicht); die Tageszeit steckt nur in Farbe und Richtung.
// Zwischen .12 und .46 gelten genau die früheren festen Werte.
public struct Tageslicht {
 public Vector3 oben,unten,fern,nah,sonnenhof,ton,schein,richtung;
 public Color farbe;
 public float kraft,nebel,nacht;
 static readonly Tageslicht[] stand={
  // Morgengrauen: kühler Himmel, rosiger Rand, dichter Talnebel
  new Tageslicht{oben=new Vector3(.205f,.248f,.345f),unten=new Vector3(.066f,.054f,.066f),fern=new Vector3(.245f,.225f,.262f),nah=new Vector3(.105f,.125f,.168f),sonnenhof=new Vector3(.44f,.20f,.105f),ton=new Vector3(.80f,.70f,.74f),schein=new Vector3(.36f,.145f,.075f),farbe=new Color(1f,.70f,.50f),kraft=.62f,nebel=2.1f},
  // Tag
  new Tageslicht{oben=new Vector3(.275f,.367f,.474f),unten=new Vector3(.081f,.063f,.07f),fern=new Vector3(.192f,.256f,.332f),nah=new Vector3(.083f,.137f,.199f),sonnenhof=new Vector3(.372f,.175f,.064f),ton=Vector3.one,schein=new Vector3(.29f,.128f,.045f),farbe=new Color(1f,.84f,.648f),kraft=1f,nebel=1f},
  // Abendrot
  new Tageslicht{oben=new Vector3(.205f,.205f,.300f),unten=new Vector3(.082f,.052f,.052f),fern=new Vector3(.262f,.176f,.176f),nah=new Vector3(.108f,.098f,.132f),sonnenhof=new Vector3(.60f,.225f,.060f),ton=new Vector3(.98f,.64f,.56f),schein=new Vector3(.50f,.165f,.045f),farbe=new Color(1f,.60f,.32f),kraft=.80f,nebel=1.3f},
  // Mondnacht: dunkel, aber Wege und Umrisse bleiben lesbar
  new Tageslicht{oben=new Vector3(.090f,.130f,.212f),unten=new Vector3(.027f,.029f,.045f),fern=new Vector3(.031f,.050f,.086f),nah=new Vector3(.019f,.032f,.056f),sonnenhof=new Vector3(.020f,.032f,.052f),ton=new Vector3(.058f,.076f,.112f),schein=new Vector3(.018f,.030f,.050f),farbe=new Color(.52f,.70f,1f),kraft=.33f,nebel=1.5f,nacht=1f}
 };
 // Stützstellen auf der Tagesuhr: Phase und Eintrag oben
 static readonly float[] phasen={0f,.12f,.46f,.565f,.655f,.935f,1f};
 static readonly int[] art={0,1,1,2,3,3,0};
 // Sonne und Mond tauschen, während beide kein Licht geben. So springt kein sichtbarer Schatten.
 const float Untergang=.625f,Aufgang=.965f;
 static readonly Vector3 mond=new Vector3(.52f,.60f,.61f);
 public static readonly Vector3 Sonnenstand=new Vector3(-.57f,.476f,.826f);
 public static float Phase(float zeit)=>Weltzeit.Lichtphase(zeit);
 static Tageslicht Mische(Tageslicht a,Tageslicht b,float t)=>new Tageslicht{
  oben=Vector3.Lerp(a.oben,b.oben,t),unten=Vector3.Lerp(a.unten,b.unten,t),fern=Vector3.Lerp(a.fern,b.fern,t),nah=Vector3.Lerp(a.nah,b.nah,t),
  sonnenhof=Vector3.Lerp(a.sonnenhof,b.sonnenhof,t),ton=Vector3.Lerp(a.ton,b.ton,t),schein=Vector3.Lerp(a.schein,b.schein,t),
  farbe=Color.Lerp(a.farbe,b.farbe,t),kraft=Mathf.Lerp(a.kraft,b.kraft,t),nebel=Mathf.Lerp(a.nebel,b.nebel,t),nacht=Mathf.Lerp(a.nacht,b.nacht,t)};
 public static Tageslicht Tag=>Fest(stand[1]);
 static Tageslicht Fest(Tageslicht x){x.richtung=Sonnenstand;return x;}
 public static Tageslicht Bei(float phase){
  int i=0;while(i<phasen.Length-2&&phase>=phasen[i+1])i++;
  float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(phasen[i],phasen[i+1],phase));
  var x=Mische(stand[art[i]],stand[art[i+1]],t);
  bool istMond=phase>=Untergang&&phase<Aufgang;
  x.kraft*=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(Mathf.Abs(phase-Untergang),Mathf.Abs(phase-Aufgang))/.024f));
  x.nacht=istMond?Mathf.Max(x.nacht,.61f):Mathf.Min(x.nacht,.44f);
  if(istMond)x.richtung=mond;
  else {
   // Mittags steht die Sonne still, damit Schatten nicht über den Boden kriechen; morgens und abends wandert sie.
   float ab=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,Untergang,phase>=Aufgang?0:phase));
   float auf=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(Aufgang-1,.13f,phase>=Aufgang?phase-1:phase));
   var flach=Quaternion.Euler(0,-24*ab+38*auf,0)*new Vector3(Sonnenstand.x,0,Sonnenstand.z);
   x.richtung=new Vector3(flach.x,Mathf.Lerp(Sonnenstand.y,.115f,Mathf.Max(ab,auf)),flach.z);
  }
  return x;
 }
}
}
