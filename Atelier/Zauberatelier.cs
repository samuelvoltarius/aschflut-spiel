using UnityEngine;
namespace Aschflut {
// Der kurze Ateliervorgang benutzt genau eine vorhandene Freihandgeste der aktuellen Figur.
public partial class Ablauf {
 int zauberSignal=-1,zauberPhase=-1,zauberMarke=-1;
 bool zauberGesendet,zauberImpuls;
 float zauberLos,zauberKontakt,zauberAusklang,zauberEnde;
 static readonly string[] zauberName={"Vorbereitung","Wirkung","Erholung"};
 void ZauberAusloeser(){
   var r=held.rig;var c=r.Clip("hand");
   // Die letzte beidarmige Geste trägt in allen drei Modellen dieselbe Marke. Die Zeiten kommen aus deren eigenem Clip.
   zauberMarke=c.marks==null?-1:System.Array.FindIndex(c.marks,m=>m.stamp==38);
   if(zauberMarke<1||c.sample==null||c.sample.Length<=zauberMarke||c.sample[zauberMarke].stamp!=38){
     SpielerPose("atelier");Melde("Freihandgeste für diese Figur fehlt.");return;
   }
   zauberEnde=r.Clip("zauber").Laenge;
   zauberLos=zauberEnde*.33f;zauberAusklang=zauberEnde*.66f;
   zauberSignal=1+Mathf.Max(zauberSignal,Zauberspur.signal);
   zauberPhase=-1;zauberGesendet=zauberImpuls=false;
   // Auch aus der laufenden Freihandstudie von der letzten tatsächlichen Pose überblenden.
   if(r.name=="hand")r.name=null;
   zuletzt=null;
   Zauberspur.Ausloeser(zauberSignal,c.marks[zauberMarke].key,System.Array.IndexOf(Fahrt.Stellungen,"hand"),sek);
 }
 void ZauberPose(float dt){
   var c=held.rig.Clip("hand");var m=c.marks[zauberMarke];var vor=c.marks[zauberMarke-1];
   float los=c.sample[zauberMarke].at;
   // Im ersten Wirkbild exakt den aufgenommenen Handkontakt treffen, unabhängig vom Simulationstakt.
   float zeit=abschnitt<zauberLos?Mathf.Lerp(vor.t+vor.end,los,abschnitt/zauberLos):
      !zauberGesendet?los:
      abschnitt<zauberAusklang?Mathf.Lerp(los,m.t+m.end,Mathf.InverseLerp(zauberKontakt,zauberAusklang,abschnitt)):
      Mathf.Lerp(m.t+m.end,c.Laenge,Mathf.InverseLerp(zauberAusklang,zauberEnde,abschnitt));
   held.Pose("hand",zeit,dt,false,.253f);
 }
 void ZauberTick(bool gespielt){
   zauberImpuls=false;
   if(held==null||folge!="zauber"||!gespielt||zauberSignal<0){
     if(zauberPhase>=0&&meldung!=null&&meldung.StartsWith("Zaubern · ",System.StringComparison.Ordinal))meldungBis=0;
     zauberPhase=-1;return;
   }
   int phase=abschnitt<zauberLos?0:abschnitt<zauberAusklang?1:2;
   Zauberspur.Clip(zauberSignal,zauberMarke,held.rig.t);
   if(phase==1&&!zauberGesendet){
     zauberKontakt=abschnitt;zauberGesendet=zauberImpuls=true;
     Zauberspur.Senden(zauberSignal,abschnitt,held.zeichen.punkt);
   }
   if(phase!=zauberPhase){
     zauberPhase=phase;
     if(!versteckt&&!hilfe)Melde("Zaubern · "+zauberName[phase],phase==0?zauberLos:phase==1?zauberAusklang-zauberLos:zauberEnde-zauberAusklang);
   }
 }
 // Derselbe Lichtschrift-Effekt wie in Schimmer. Ein eigener Impuls verhindert doppelte Freigaben bei Pause oder Einzelschritt.
 void ZauberSchimmer(float dt){
   if(atelierFunken==null)atelierFunken=new Lichtschrift();
   if(zuletzt!="zauber")atelierFunken.Leeren();
   zuletzt="zauber";vergangen=held.rig.t;
   atelierFunken.Beginn(cam);
   var m=held.rig.Clip("hand").marks[zauberMarke];
   int farbe=Wissen.Buch.spells[m.key].c;
   if(zauberPhase==0&&held.rig.t>m.t){
     float f=Mathf.InverseLerp(m.t,m.t+m.start,held.rig.t);
     var p=held.zeichen.Handpunkt(m.mark=="left"?1:-1);
     atelierFunken.Punkt(p,.145f,farbe,1.73f*f);
     atelierFunken.Punkt(p,.196f,farbe,1.34f*f,5);
   }
   if(zauberImpuls){
     Vector3 p=held.zeichen.punkt;
     // Vom gemessenen Handpunkt seitlich nach vorn, damit der Funke Gesicht und Hände freigibt.
     var weg=held.ort.TransformDirection(new Vector3(m.mark=="left"?-.68f:.68f,-.41f,.59f));
     atelierFunken.Neu("uebung",p,farbe,.184f,.379f,p+weg);
     menge++;
   }
   held.schaden.Funken(atelierFunken);atelierFunken.Tick(dt);atelierFunken.Ende();
 }
 string ZauberAnzeige()=>folge=="zauber"&&zauberPhase>=0?"Zauber: "+zauberName[zauberPhase]+"  "+abschnitt.ToString("0.00")+" s":"";
}
}
