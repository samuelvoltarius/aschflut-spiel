using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Reine Diagnose: Normalbild gegen _Diagnose=7 (Objektfarben), Pixelzählung je Kategorie.
 // Kein Shader-, Material- oder Kleidungseingriff; die Heldin bleibt vollständig bekleidet.
 // Ausschnitt und Blick wie Ornamentprobe (PortraetBlick auf den Oberkörper), dazu der Unterteilbereich
 // mit und ohne Schärpe, jeweils nur so, wie er im Normalbetrieb bedeckt ist.
 static readonly string[] RandKat={"Haut","Blau(14)","Dunkelrot(19)","Gelb(9)","Gruen(10)","Magenta(11)","Dunkelgruen(12)","Rest/Grau"};
 static readonly Color[] RandFarbe={new Color(.62f,.27f,.15f),new Color(.01f,.3f,.67f),new Color(.37f,.03f,.13f),new Color(1f,.82f,.12f),
    new Color(.38f,.93f,.1f),new Color(.85f,.04f,.5f),new Color(.15f,.43f,.14f),new Color(.15f,.15f,.15f)};
 static int RandKategorie(Color32 c){
   float best=.09f;int wahl=-1;
   for(int k=0;k<RandFarbe.Length;k++){
     var f=RandFarbe[k];
     foreach(bool lin in new[]{false,true}){
       float r=f.r,g=f.g,b=f.b;
       if(lin){r=Pow(r,1/2.2f);g=Pow(g,1/2.2f);b=Pow(b,1/2.2f);}
       float d=Abs(c.r/255f-r)+Abs(c.g/255f-g)+Abs(c.b/255f-b);
       if(d<best){best=d;wahl=k;}
     }
   }
   return wahl;
 }
 static bool RandDunkel(Color32 c)=>(c.r*.299f+c.g*.587f+c.b*.114f)/255f<.15f;
 Color32[] RandLesen(RenderTexture feld,Texture2D lese,float diagnose,Proben b,int kachel){
   Shader.SetGlobalFloat("_Diagnose",diagnose);
   b.Bild(cam,kachel);
   var alt=cam.targetTexture;var vorher=RenderTexture.active;
   cam.targetTexture=feld;cam.Render();RenderTexture.active=feld;
   lese.ReadPixels(new Rect(0,0,lese.width,lese.height),0,0,false);
   cam.targetTexture=alt;RenderTexture.active=vorher;
   Shader.SetGlobalFloat("_Diagnose",0);
   return lese.GetPixels32();
 }
 IEnumerator Stoffrandprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   versteckt=true;
   const int W=600,H=720;
   var gier=new[]{.023f,-.79f};var ansicht=new[]{"vorn","dreiviertel"};
   // Oberteil: Brust wie Ornamentprobe; Unterteil: Hüfte/Bund darunter.
   var bereich=new[]{"Oberteil","Unterteil"};
   var zielY=new[]{1.353f,1.02f};var radius=new[]{.238f,.30f};var zielZ=new[]{.084f,.06f};
   var schaerpe=new[]{true,false};
   foreach(int nr in new[]{1,2,0}){
     if(rolle!=nr)Modell(nr);
     var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;h.ruecken=false;h.tuell=.285f;h.farbe=nr;
     using(var b=new Proben(W,H,4,4)){
       var feld=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,2);
       var lese=new Texture2D(W,H,TextureFormat.RGB24,false,false);
       try{
         int kachel=0;
         for(int sv=0;sv<2;sv++){
           // Oberteil an (dunkles Oberteil, Normalkleidung); Schärpe wechselt, Futter deckt sonst den Bund.
           h.lagen[0]=true;h.lagen[1]=schaerpe[sv];h.lagen[2]=false;h.lagen[3]=false;h.lagen[4]=false;h.lagen[5]=false;
           h.schnitt=1;h.Anziehen();boden=Sohlen();Ausschnitt(1,true);h.futter.Tick();
           for(int ar=0;ar<2;ar++)for(int s=0;s<2;s++){
             void Blick()=>PortraetBlick(h.ort.TransformPoint(new Vector3(0,zielY[ar],zielZ[ar])),.033f,gier[s],radius[ar]);
             Blick();
             for(int i=0;i<3;i++)Rahmen(.032f,1440,900);
             yield return null;
             Blick();
             var normal=RandLesen(feld,lese,0,b,kachel);
             var px=RandLesen(feld,lese,7,b,kachel+1);
             kachel+=2;
             string tag=$"Modell{nr} {bereich[ar]} {ansicht[s]} {(schaerpe[sv]?"mitSchaerpe":"ohneSchaerpe")}";
             int n=RandFarbe.Length;
             var zahl=new int[n];var x0=new int[n];var x1=new int[n];var y0=new int[n];var y1=new int[n];
             for(int k=0;k<n;k++){x0[k]=int.MaxValue;x1[k]=-1;y0[k]=int.MaxValue;y1[k]=-1;}
             for(int y=0;y<H;y++)for(int x=0;x<W;x++){
               int k=RandKategorie(px[y*W+x]);if(k<0)continue;
               zahl[k]++;if(x<x0[k])x0[k]=x;if(x>x1[k])x1[k]=x;if(y<y0[k])y0[k]=y;if(y>y1[k])y1[k]=y;
             }
             // Gewand = größte farbige Nicht-Haut-Kategorie; Überstand = Pixel anderer
             // Kategorien seitlich außerhalb ihres Spaltenbereichs.
             int gew=-1;for(int k=1;k<n-1;k++)if(zahl[k]>0&&(gew<0||zahl[k]>zahl[gew]))gew=k;
             Log($"Stoffrand {tag} Gewandkat={(gew<0?"keine":RandKat[gew])}");
             for(int k=0;k<n;k++){
               if(zahl[k]==0)continue;
               int aussen=0;
               if(gew>=0&&k!=gew)for(int y=y0[gew];y<=y1[gew];y++)for(int x=0;x<W;x++){
                 if(x>=x0[gew]&&x<=x1[gew])continue;
                 if(RandKategorie(px[y*W+x])==k)aussen++;
               }
               Log($"  {RandKat[k]}: px={zahl[k]} x={x0[k]}..{x1[k]} y={y0[k]}..{y1[k]} seitlichAussenGewand={aussen}");
             }
             Check(RandSumme(zahl)>2000,"Stoffrand: Diagnosebild leer "+tag);
             if(gew>=0){
               int offen=0;
               for(int y=y0[gew];y<=y1[gew];y++)for(int x=x0[gew];x<=x1[gew];x++)
                 if(RandKategorie(px[y*W+x])==0)offen++;
               Log($"  Haut innerhalb Gewandbox={offen} (Hals/Arme/Bein sind normal, nur Vergleichswert)");
               // Dunkle Seitenlaschen im Normalbild (Randband 18 % der Gewandbreite je Seite), nach Quelle im Diagnosebild:
               // Gewandfarbe = echter Stoff, Haut = Shader/Maske dunkelt Haut, sonst unklar.
               int band=Max(4,(x1[gew]-x0[gew]+1)*18/100);
               int stoff=0,haut=0,rest=0;
               for(int y=y0[gew];y<=y1[gew];y++)for(int x=x0[gew];x<=x1[gew];x++){
                 if(x>=x0[gew]+band&&x<=x1[gew]-band)continue;
                 if(!RandDunkel(normal[y*W+x]))continue;
                 int k=RandKategorie(px[y*W+x]);
                 if(k==0)haut++;else if(k>0&&k<n-1)stoff++;else rest++;
               }
               Log($"  Dunkle Seitenlaschen (Normalbild): Stoff={stoff} Shader-auf-Haut={haut} unklar={rest}");
             }
           }
         }
         b.Sichern("Stoffrand"+nr);
       }finally{RenderTexture.ReleaseTemporary(feld);Daten.Entferne(lese);}
     }
     h.lagen[0]=false;h.Anziehen();
     yield return null;
   }
   Shader.SetGlobalFloat("_Diagnose",0);
   Log("Stoffrandprobe OK");Application.Quit(0);
 }
 static int RandSumme(int[] a){int s=0;foreach(int v in a)s+=v;return s;}
}
}
