using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Lückenprobe der unteren Vorderbahn: kopiert slipPattern() (x = Futter, y = Netz)
 // aus Nachtaster.cginc, alt (nur Steg) und neu (Steg + Vorderbahn), und prüft sie gegen
 // die echten Ruhekoordinaten der Haut (UV1). Die Shader-Datei bleibt maßgeblich.
 static float LSt(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 static float LueckeBund(int cut,float x,float z){
   float f=LSt(-.069f,.060f,z),side=LSt(.018f,.19f,x);
   float waist=Lerp(1.015f,.970f,f)+Lerp(.038f,.083f,f)*side;
   if(cut==4)waist-=.011f;if(cut==3)waist+=.013f*(1-side);if(cut==5)waist+=.007f;
   return waist;
 }
 static (float solid,float netz) LueckeMuster(int cut,float px,float y,float z,bool bahn){
   float x=Abs(px);
   float f=LSt(-.069f,.060f,z);
   bool thin=cut==1,lace=cut==4,dotted=cut==5;
   float waist=LueckeBund(cut,x,z);
   float t=Clamp01((y-.866f)/(.11f+.031f*(1-f)));
   float tuck=1-LSt(.866f,.939f,y),taper=LSt(.9f,1.039f,y);
   float scallop=(lace?.0034f:.0016f)*Sin((y-.915f)*303f)*taper;
   float front=.029f+.053f*t*t+.004f*t+(cut==0?.012f:thin?-.005f:0f)*t+scallop;
   float back=.012f+.015f*tuck+.021f*Pow(t,5f)+(lace?.009f:dotted?.006f:0f)*Pow(t,4f);
   float radius=Lerp(back,front,f);
   float inset=Lerp(.0092f+.013f*tuck+.005f*t*t,.025f+.034f*t*t,f);
   float bridge=.0126f+.034f*LSt(.031f,.091f,z)+.002f*LSt(.042f,.098f,-z);
   radius=Min(radius,bridge+.077f*LSt(.918f,.976f,y));
   inset=Min(inset,bridge-.0016f+.069f*LSt(.922f,.976f,y));
   float rise=y-.857f-.54f*x-.005f*LSt(.013f,.083f,-z);
   float face=Min(rise,waist-y);
   float solid=Min(face-.0024f,inset-x);
   if(bahn)solid=Max(solid,Min(Min(face-.0024f,radius-.004f-x),z-.045f));
   return (solid,Min(face,radius-x));
 }
 IEnumerator Lueckenprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   versteckt=true;
   int zeilen=0;
   foreach(int q in new[]{1,0,2}){
     if(rolle!=q)Modell(q);
     var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;h.farbe=1;h.ruecken=false;
     var feld=new List<Vector3>();h.rig.haut.sharedMesh.GetUVs(1,feld);
     foreach(int cut in new[]{0,1,2,3,4,5,6}){
       // 1. Echte Hauteckpunkte im Netzfeld der Vorderseite (6 mm unter dem Band): alle gedeckt.
       int innen=0,altLeer=0,neuLeer=0;
       foreach(var p in feld){
         if(p.z<.06f||p.y<.9f||p.y>1.10f)continue;
         var neu=LueckeMuster(cut,p.x,p.y,p.z,true);
         if(neu.netz<.006f)continue;
         innen++;
         if(LueckeMuster(cut,p.x,p.y,p.z,false).solid<=0)altLeer++;
         if(neu.solid<=0)neuLeer++;
       }
       // 2. Zeilenmessung vorn: Mittelachse gedeckt, keine Löcher, keine Sprünge der Breite.
       float maxSprung=0,minBreite=1;int loecher=0;
       foreach(float z in new[]{.07f,.09f,.11f}){
         float vor=-1,oben=LueckeBund(cut,0,z)-.004f;
         for(float y=.88f;y<oben;y+=.002f){
           float breite=0;bool offen=true;
           for(float x=0;x<.14f;x+=.001f){
             if(LueckeMuster(cut,x,y,z,true).solid>0){if(!offen)loecher++;breite=x;offen=true;}
             else offen=false;
           }
           if(LueckeMuster(cut,0,y,z,true).solid<=0)loecher++;
           minBreite=Min(minBreite,breite);
           if(vor>=0)maxSprung=Max(maxSprung,Abs(breite-vor));
           vor=breite;zeilen++;
         }
       }
       Log($"Lückenprobe {Daten.Namen[h.id]} Schnitt {cut} · Netzpunkte {innen} · leer alt {altLeer} neu {neuLeer} · min. Breite {minBreite*1000:F1} mm · größter Sprung {maxSprung*1000:F1} mm · Löcher {loecher}");
       Check(neuLeer==0,$"Lückenprobe: {neuLeer} ungedeckte Netzpunkte, Figur {q} Schnitt {cut}");
       Check(loecher==0,$"Lückenprobe: {loecher} Löcher in der Vorderbahn, Figur {q} Schnitt {cut}");
       Check(minBreite>.012f,$"Lückenprobe: Vorderbahn zu schmal ({minBreite*1000:F1} mm), Figur {q} Schnitt {cut}");
       Check(maxSprung<.012f,$"Lückenprobe: Breitensprung {maxSprung*1000:F1} mm, Figur {q} Schnitt {cut}");
     }
     // 3. Laufzeit: Oberteil ein/aus lässt die untere Lage stehen, Haut und Futter teilen den Vektor.
     foreach(int cut in new[]{1,0,2,3,4,5,6}){
       h.schnitt=cut;h.tuell=.285f;h.Anziehen();
       foreach(bool ab in new[]{false,true,false}){
         // Ohne getragene Schärpe liegt die untere Lage frei; mit ihr entfällt sie (Gegenprobe unten).
         h.lagen[1]=false;
         h.lagen[0]=ab;
         for(int i=0;i<4;i++)Rahmen(.032f,1440,900);
         yield return null;
         var fu=h.futter;
         var lagen=fu.netz.sharedMaterial.GetVector("_Lagen");
         string wo=$"Figur {q} Schnitt {cut} Oberteil {(ab?"aus":"an")}";
         Check(fu.unten&&fu.netz.enabled&&fu.mitte.ausgabe.enabled,"Lückenprobe: untere Lage fehlt, "+wo);
         Check(lagen.y>.5f&&Approximately(lagen.z,cut)&&(lagen.x>.5f)==!ab,$"Lückenprobe: Lagenvektor {lagen} bei {wo}");
         Check(h.stoff["skin"].GetVector("_Lagen")==lagen&&h.stoff["lining"].GetVector("_Lagen")==lagen,"Lückenprobe: Haut und Futter nutzen verschiedene Lagen, "+wo);
       }
       // Gegenprobe: getragene Schärpe blendet untere Lage samt Steg aus, Oberteil-Zustand bleibt erhalten.
       h.lagen[1]=true;h.lagen[0]=true;
       for(int i=0;i<4;i++)Rahmen(.032f,1440,900);
       yield return null;
       Check(!h.futter.unten&&!h.futter.oben&&!h.futter.netz.enabled&&!h.futter.mitte.ausgabe.enabled,$"Lückenprobe: Unterwäsche unter Kleid, Figur {q} Schnitt {cut}");
       h.lagen[1]=false;
       for(int i=0;i<4;i++)Rahmen(.032f,1440,900);
       yield return null;
       Check(h.futter.unten&&h.futter.netz.enabled&&h.futter.mitte.ausgabe.enabled&&!h.futter.oben,$"Lückenprobe: Rückkehr der unteren Lage, Figur {q} Schnitt {cut}");
     }
     h.lagen[0]=false;h.schnitt=1;h.Anziehen();
   }
   Log($"Lückenprobe OK · {zeilen} Zeilen");
   ZumTitel();Application.Quit(0);
 }
}
}
