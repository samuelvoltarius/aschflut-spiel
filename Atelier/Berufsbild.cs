using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Visual adapter only. Time, safety, inventory and workplace belong to Fahrt.
// A resident resolver can call the same instance with its real rig and ID.
public sealed class Berufsbild : IDisposable {
 BerufsWerkzeug ding; BerufsWerkzeugArt art; int id=-1;
 // Nur die männliche Fachperson an ihrer Dorfmühle erhält diesen Griff.
 internal bool IstDorfmueller;
 Mahlhand mueller;
 public float GriffFehler {get;private set;}
 public bool Sichtbar=>(mueller!=null&&mueller.Sichtbar)||(ding!=null&&ding.objekt.activeSelf);
 public Transform Werkzeug=>mueller!=null&&mueller.Sichtbar?mueller.Ort:ding?.Ort;
 public Vector3 GriffLinks=>mueller!=null&&mueller.Sichtbar?mueller.Links:ding==null?Vector3.zero:ding.LinksWelt;
 public Vector3 GriffRechts=>mueller!=null&&mueller.Sichtbar?mueller.Rechts:ding==null?Vector3.zero:ding.RechtsWelt;
 public static bool Auswahl(Berufsvorgang v,out BerufsWerkzeugArt art,out Berufsbewegung bewegung,out bool beidh){
  art=BerufsWerkzeugArt.Sichel;bewegung=Berufsbewegung.Feldarbeit;beidh=false;
  if(v==null)return false;
  switch(v.rolle){
   case "viehbauer": if(v.aktion!="melken"||v.werkzeug!="melkeimer"||v.zielTier<=0)return false;art=BerufsWerkzeugArt.Melkeimer;bewegung=Berufsbewegung.Melken;beidh=true;return true;
   case "ackerbauer": if(v.aktion!="ernten"||v.werkzeug!="sichel")return false;art=BerufsWerkzeugArt.Sichel;bewegung=Berufsbewegung.Feldarbeit;return true;
   case "mueller": if(v.aktion!="mahlen"||v.werkzeug!="mehlschaufel")return false;art=BerufsWerkzeugArt.Muellerschaufel;bewegung=Berufsbewegung.Hof;beidh=true;return true;
   case "baecker": if(v.aktion!="backen"||v.werkzeug!="brotschieber")return false;art=BerufsWerkzeugArt.Backschaufel;bewegung=Berufsbewegung.Backen;beidh=true;return true;
   case "zimmerer": if(v.aktion!="bauen"||v.werkzeug!="beil")return false;art=BerufsWerkzeugArt.Beil;bewegung=Berufsbewegung.Axt;beidh=true;return true;
   default:return false;
  }
 }
 public static float Gewicht(Berufsvorgang v){
  if(v==null||v.phase!=1||v.dauer<=0||!float.IsFinite(v.fortschritt))return 0;
  float zeit=Clamp(v.fortschritt,0,v.dauer),rand=Min(.30f,v.dauer*.16f);
  return SmoothStep(0,1,InverseLerp(0,rand,zeit))*SmoothStep(0,1,InverseLerp(0,rand,v.dauer-zeit));
 }
 // Invoke after base pose has run. Caller calls Anwenden after this method.
 // anchor is the scene position of the actual workplace, not a fictional prop.
 public void Zeige(Skelett rig,Berufsvorgang v,string akteur,Vector3 anchor,Vector3? euterLinks=null,Vector3? euterRechts=null){
  if(rig==null||v==null||v.akteur!=akteur||!Auswahl(v,out var neu,out var bewegung,out bool beidh)||Gewicht(v)<=.001f){Verstecke();return;}
  if(bewegung==Berufsbewegung.Melken&&(!euterLinks.HasValue||!euterRechts.HasValue)){Verstecke();return;}
  if(IstDorfmueller&&akteur==Fahrt.MuellerPerson&&neu==BerufsWerkzeugArt.Muellerschaufel){
   if(ding!=null)ding.Sichtbar(false);
   if(mueller==null||id!=v.id){mueller?.Dispose();mueller=new Mahlhand(rig,anchor);id=v.id;}
   GriffFehler=mueller.Zeige(v,anchor,Gewicht(v));return;
  }
  mueller?.Aus();
  if(ding==null||art!=neu||id!=v.id){ding?.Dispose();art=neu;id=v.id;ding=new BerufsWerkzeug(art,null);}
  ding.objekt.SetActive(true);float gewicht=Gewicht(v);
  // Clip phases are derived only from saved progress: pause/load never runs
  // a second clock or silently finishes an economic action.
  float phase=v.fortschritt/1.8f;var z=Berufsgesten.Zyklus(bewegung,phase);
  if(bewegung==Berufsbewegung.Melken){
   Vector3 lz=euterLinks.Value,rz=euterRechts.Value;float rhythm=Sin(phase*2*PI);lz+=Vector3.up*(.018f*rhythm);rz-=Vector3.up*(.018f*rhythm);
   Vector3 mitteEuter=(lz+rz)*.5f;Vector3 fuss=rig.pivot.position;Vector3 eimer=Vector3.Lerp(fuss,mitteEuter,.45f);eimer.y=fuss.y;ding.Ort.SetPositionAndRotation(eimer,Quaternion.identity);
   float tiefe=Clamp(.9f-(mitteEuter.y-fuss.y),.35f,.60f)*gewicht;var fuesse=new Vector3[2];int index=0;foreach(string seite in new[]{"_l","_r"}){if(rig.mass.nr.TryGetValue("foot"+seite,out int f))fuesse[index]=rig.stelle[f];index++;}
   if(rig.mass.nr.TryGetValue("pelvis",out int becken))rig.DreheUm(becken,Quaternion.Euler(68f*gewicht,0,0));rig.hoehe-=tiefe;index=0;
   foreach(string seite in new[]{"_l","_r"}){if(rig.mass.nr.TryGetValue("thigh"+seite,out int ob)&&rig.mass.nr.TryGetValue("calf"+seite,out int kn)&&rig.mass.nr.TryGetValue("foot"+seite,out int fu)){Vector3 ziel=fuesse[index]+Vector3.up*tiefe;rig.Kette(ob,kn,fu,ziel,rig.stelle[kn]+Vector3.forward*.35f,gewicht);}index++;}
   Berufsgesten.Haltung(rig,lz,rz,z,gewicht,true,true);GriffFehler=Max(Kontakt(rig,"_l",lz,gewicht),Kontakt(rig,"_r",rz,gewicht));// Der Eimer steht am Boden. Beide Hände greifen am Tier und suchen keinen Werkzeugstiel.
   Greife(rig,"_l",gewicht,null);Greife(rig,"_r",gewicht,null);return;
  }
  Vector3 origin=rig.pivot.position;Vector3 vor=Vector3.ProjectOnPlane(anchor-origin,Vector3.up);
  if(vor.sqrMagnitude<.01f)vor=Vector3.ProjectOnPlane(rig.pivot.forward,Vector3.up);
  if(vor.sqrMagnitude<.01f)vor=Vector3.forward;vor.Normalize();
  Quaternion basis=Quaternion.LookRotation(vor,Vector3.up);
  Vector3 mitte=origin+vor*.34f+Vector3.up*(1.02f*rig.pivot.lossyScale.y);
  Quaternion q=basis*Quaternion.Euler(0,0,-85)*Quaternion.Euler(z.werkzeugWinkel*.45f);
  if(bewegung==Berufsbewegung.Backen){
   // Der Schieber zeigt zum Ofen und läuft rechts am Körper vorbei; das Blatt liegt flach.
   mitte=origin+vor*(.44f*rig.pivot.lossyScale.y)+basis*Vector3.right*(.12f*rig.pivot.lossyScale.x)+Vector3.up*(1.04f*rig.pivot.lossyScale.y);
   q=basis*Quaternion.Euler(84+z.werkzeugWinkel.x*.45f,-13,0);ding.Backgut(v.dauer>0?v.fortschritt/v.dauer:0);
  }
  if(bewegung==Berufsbewegung.Axt){
   // Langsam heben, schnell zuschlagen, kurz stehen lassen. Die Schneide führt, der Stiel zeigt zum Balken.
   float u=Repeat(phase,1),hoch=SmoothStep(0,1,InverseLerp(.06f,.60f,u)),zu=InverseLerp(.63f,.76f,u);zu*=zu;float oben=hoch*(1-zu),m=rig.pivot.lossyScale.y;
   z.rumpfVor=17-12*oben;z.rumpfDreh=-7*oben;z.werkzeugWeg=Vector3.zero;
   mitte=origin+vor*(Lerp(.43f,.30f,oben)*m)+Vector3.up*(Lerp(.93f,1.24f,oben)*m);q=basis*Quaternion.Euler(Lerp(99,18,oben),Lerp(0,-10,oben),0);
   ding.Werkstueck(origin+vor*(.86f*m),basis,v.dauer>0?v.fortschritt/v.dauer:0);
  }
  // Keep the intended work position but project the shared handle centre
  // inside the reach of each active arm; both hands still target the same tool.
  Vector3 griffmitte=(ding.GriffLinks+ding.GriffRechts)*.5f;
  Vector3 zielmitte=mitte+basis*(z.werkzeugWeg*.35f);
  void Begrenze(string seite,Vector3 offset){
   if(!rig.mass.nr.TryGetValue("upperarm"+seite,out int a)||!rig.mass.nr.TryGetValue("lowerarm"+seite,out int b)||!rig.mass.nr.TryGetValue("hand"+seite,out int c))return;
   Vector3 schulter=rig.pivot.TransformPoint(rig.stelle[a]+Vector3.up*rig.hoehe);
   float reich=((rig.stelle[a]-rig.stelle[b]).magnitude+(rig.stelle[b]-rig.stelle[c]).magnitude)*rig.pivot.lossyScale.x*.88f;
   Vector3 ziel=zielmitte+q*(offset-griffmitte),richtung=ziel-schulter;
   if(richtung.magnitude>reich)zielmitte+=schulter+richtung.normalized*reich-ziel;
  }
  for(int n=0;n<6;n++){Begrenze("_r",ding.GriffRechts);if(beidh)Begrenze("_l",ding.GriffLinks);}
  ding.Ort.rotation=q;ding.Ort.position=zielmitte-q*griffmitte;
  Berufsgesten.Haltung(rig,ding.LinksWelt,ding.RechtsWelt,z,gewicht,beidh,true);
  // Correct the actual hand contact point, not just the wrist. The existing
  // rig's measured Hofstaat.Punkt is shared by player and resident rigs.
  float rechts=Kontakt(rig,"_r",ding.RechtsWelt,gewicht);
  float links=beidh?Kontakt(rig,"_l",ding.LinksWelt,gewicht):0;
  GriffFehler=Max(links,rechts);
  if(Hammerkampf.GriffLohnt(rig)){
   // Quer vor dem Körper zeigen beide Daumen nach innen, sonst zum Kopf des Geräts.
   var stiel=ding.Ort.up;bool quer=Abs(Vector3.Dot(stiel,basis*Vector3.right))>.7f;float innen=Sign(Vector3.Dot(stiel,basis*Vector3.right));
   Hammerkampf.Fasse(rig,1,ding.RechtsWelt,quer?-innen*stiel:stiel,gewicht);if(beidh)Hammerkampf.Fasse(rig,0,ding.LinksWelt,quer?innen*stiel:stiel,gewicht);return;
  }
  Greife(rig,"_r",gewicht,ding.Ort);if(beidh)Greife(rig,"_l",gewicht,ding.Ort);
 }
 internal static float Kontakt(Skelett rig,string seite,Vector3 zielWelt,float gewicht){
  if(!rig.mass.nr.TryGetValue("upperarm"+seite,out int a)||!rig.mass.nr.TryGetValue("lowerarm"+seite,out int b)||!rig.mass.nr.TryGetValue("hand"+seite,out int c))return float.PositiveInfinity;
  Vector3 ziel=rig.pivot.InverseTransformPoint(zielWelt)-Vector3.up*rig.hoehe;
  for(int i=0;i<4;i++){
    Vector3 punkt=rig.stelle[c]+rig.drehung[c]*Hofstaat.Punkt;
    rig.Kette(a,b,c,rig.stelle[c]+ziel-punkt,rig.stelle[b],gewicht);
  }
  return Vector3.Distance(rig.stelle[c]+rig.drehung[c]*Hofstaat.Punkt,ziel)*rig.pivot.lossyScale.x;
 }
 internal static void Greife(Skelett rig,string seite,float gewicht,Transform werkzeug){
  foreach(string finger in new[]{"thumb","index","middle","ring","pinky"}){
   if(!rig.mass.nr.TryGetValue(finger+"_01"+seite,out int a)||!rig.mass.nr.TryGetValue(finger+"_02"+seite,out int b)||!rig.mass.nr.TryGetValue(finger+"_03"+seite,out int c))continue;
   var n=Vector3.Cross(rig.stelle[b]-rig.stelle[a],rig.stelle[c]-rig.stelle[b]);if(n.sqrMagnitude<1e-10f)continue;n.Normalize();
   if(finger!="thumb"){rig.DreheUm(a,Quaternion.AngleAxis(7*gewicht,n));rig.DreheUm(b,Quaternion.AngleAxis(30*gewicht,n));rig.DreheUm(c,Quaternion.AngleAxis(16*gewicht,n));}
   // The procedural tools use local +Y as their real handle axis. Move the
   // finger chain toward the outside of that shaft, never extend the bones.
   if(werkzeug){
    Vector3 welt=rig.pivot.TransformPoint(rig.stelle[c]+Vector3.up*rig.hoehe);
    Vector3 achse=werkzeug.up.normalized;Vector3 mitte=werkzeug.position+achse*Vector3.Dot(welt-werkzeug.position,achse);
    Vector3 radial=welt-mitte;if(radial.sqrMagnitude>1e-8f){
     float handmass=Mathf.Max(.01f,Mathf.Abs(rig.pivot.lossyScale.x));
     float radius=.023f+.018f*handmass;
     Vector3 ziel=mitte+radial.normalized*radius;Vector3 delta=Vector3.ClampMagnitude(ziel-welt,.025f*handmass);
     Vector3 lokal=rig.pivot.InverseTransformPoint(welt+delta)-Vector3.up*rig.hoehe;
     rig.Kette(a,b,c,lokal,rig.stelle[b],gewicht);

    }
   }
  }
 }
 public void Verstecke(){mueller?.Aus();if(ding!=null)ding.Sichtbar(false);GriffFehler=0;}
 public Transform Geraet=>ding!=null&&ding.objekt.activeSelf?ding.objekt.transform:null;
 public void Dispose(){mueller?.Dispose();mueller=null;ding?.Dispose();ding=null;}
}
}
