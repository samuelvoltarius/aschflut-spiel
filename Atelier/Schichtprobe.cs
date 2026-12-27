using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
// Schichtwechsel der Abdeckung in Zeitlupe (5 ms je Schritt) für alle Lagen und Schnitte:
// immer genau ein Innenteil und höchstens eine Bahn je Stelle, Schleier nie über heilem Stoff,
// kein Sprung beim Ein- und Ausblenden, abgelegte Lagen weder im Schatten noch im Strahlenbild.
public partial class Ablauf {
 IEnumerator Schichtprobe(){
   Bereit();ZumAtelier(1);
   foreach(int nr in new[]{0,1,2}){
     if(rolle!=nr)Modell(nr);
     var h=held;var a=h.abdeckung;var p=h.pflege;p.automatik=false;h.schaden.reaktion=false;p.Neu();
     int kombis=0,takte=0;float sprung=0;var vor=new float[8];
     void Grund(string wo){
       Check(a.innen&&a.innen.enabled==h.rig.haut.enabled&&a.innen.gameObject.activeInHierarchy,"Innenteil fehlt "+wo);
       for(int j=0;j<a.innen.sharedMesh.blendShapeCount;j++){int k=h.rig.haut.sharedMesh.GetBlendShapeIndex(a.innen.sharedMesh.GetBlendShapeName(j));
         Check(Abs(a.innen.GetBlendShapeWeight(j)-h.rig.haut.GetBlendShapeWeight(k))<.001f,"Innenteil in anderer Form "+wo);}
       for(int s=0;s<4;s++){
         var z=a.Zustand(s);var b=a.bahnen[s];
         Check(z!=Abdeckung.Lage.Schleier||a.Schadhaft(s),"Schleier über heilem Stoff "+wo+" "+s);
         Check(b.ausgabe.enabled==(a.auf[s]>.001f&&h.rig.haut.enabled),"Bahn und Entfaltung uneins "+wo+" "+s);
         Check(a.auf[s]>=.99f||b.ausgabe.shadowCastingMode==ShadowCastingMode.Off,"Unfertige Bahn wirft Schatten "+wo);
       }
       foreach(var kv in h.gruppe)if(kv.Key&&kv.Key.enabled)Check(h.Tragen(kv.Key,kv.Value),"Abgelegtes Teil sichtbar "+kv.Key.name+" "+wo);
       foreach(var b in h.gewebe.bahnen)Check(!b.ausgabe.enabled||h.lagen[b.lage]&&b.verbrannt<1,"Abgelegte Bahn sichtbar "+b.name+" "+wo);
     }
     void Zeit(float dauer,string wo){
       for(float t=0;t<dauer;t+=.005f){
         for(int s=0;s<4;s++){vor[s]=a.magie[s];vor[s+4]=a.auf[s];}
         h.schaden.Tick(.005f);h.Stoffdaten();a.Tick(.005f);h.gewebe.Tick(.005f);takte++;
         for(int s=0;s<4;s++)sprung=Max(sprung,Max(Abs(a.magie[s]-vor[s]),Abs(a.auf[s]-vor[s+4])));
         Grund(wo);
       }
     }
     // Jede Tragart mit jedem Schnitt: unten wie oben immer dieselbe eindeutige Zuordnung.
     for(int maske=0;maske<16;maske++)for(int schnitt=0;schnitt<Futter.Namen.Length;schnitt++){
       for(int j=0;j<4;j++)h.lagen[j]=(maske>>j&1)==1;
       h.schnitt=schnitt;h.Anziehen();a.Tick(9);a.Tick(.1f);for(int i=0;i<16;i++)a.Tick(.1f);kombis++;
       Grund("Tragart "+maske+" Schnitt "+schnitt);
       bool ob=h.lagen[0],vo=h.lagen[1],hi=h.lagen[2];
       Check(a.Zustand(0)==(ob?Abdeckung.Lage.Seide:Abdeckung.Lage.Schleier)&&a.Zustand(1)==a.Zustand(0),"Zuordnung oben "+maske);
       Check(a.Zustand(2)==(vo?Abdeckung.Lage.Gewand:Abdeckung.Lage.Schleier)&&a.Zustand(3)==(hi?Abdeckung.Lage.Gewand:Abdeckung.Lage.Schleier),"Zuordnung unten "+maske);
       for(int s=0;s<4;s++)Check(a.magie[s]==(a.Zustand(s)==Abdeckung.Lage.Schleier?1:0)&&a.auf[s]==(a.Zustand(s)==Abdeckung.Lage.Gewand?0:1),"Endstand "+maske+" "+s);
     }
     yield return null;
     // Heil: 2 s Zeitlupe ohne jedes Leuchten. Dann Brand, Übergang, Ausbrennen, neues Stück.
     p.Neu();System.Array.Fill(h.lagen,true);h.schnitt=1;h.Anziehen();for(int i=0;i<16;i++)a.Tick(.1f);
     Zeit(2,"heil");for(int s=0;s<4;s++)Check(a.magie[s]==0,"Leuchten am heilen Kleid");
     Check(h.schaden.Start(0)&&h.schaden.Start(10)&&h.schaden.Start(11),"Brand beginnt nicht");
     float beginn=-1,ueber=0;
     for(int i=0;i<60;i++){
       bool heil=h.schaden.teile[0].Grad<=0&&a.magie[0]==0;
       Zeit(.25f,"Brand");if(i%6==0)yield return null;
       if(beginn<0&&a.magie[0]>0)beginn=h.schaden.teile[0].Grad;
       if(a.magie[2]>0&&h.gewebe.bahnen[0].verbrannt<1)ueber+=.25f;
       if(h.schaden.teile[0].Grad>=1&&h.gewebe.bahnen[0].verbrannt>=1&&a.magie[0]>=1&&a.magie[2]>=1)break;
     }
     Check(beginn>0,"Schleier vor dem Schaden");
     Check(a.magie[0]>=1&&a.magie[2]>=1&&a.magie[1]==0,"Schleier nur an der Schadstelle "+a.magie[0]+" "+a.magie[1]+" "+a.magie[2]);
     Check(ueber<=2.5f,"Zwei Erscheinungen zu lange: "+ueber);
     h.schaden.Ersetzen(true);p.Neu();System.Array.Fill(h.lagen,true);h.Anziehen();Zeit(1.6f,"Neu");
     for(int s=0;s<4;s++)Check(a.magie[s]==0&&a.auf[s]==(s<2?1:0),"Schleier bleibt nach neuem Kleid "+s);
     Check(sprung<=.0051f,"Sprung im Übergang "+sprung);
     Log($"Schichten {nr} · {kombis} Tragarten und Schnitte, {takte} Zeitlupenschritte · Schleier ab Schaden {beginn:F2} · Überlappung {ueber:F2} s · größter Schritt {sprung:F4}");
   }
   Log("Schichtprobe OK");Application.Quit(0);
 }
}
}
