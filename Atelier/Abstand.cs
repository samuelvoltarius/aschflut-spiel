using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A clearance for the chain inside the fold. A correction in bind space
// is carried by every bone, shadow pass and ray-traced triangle.
public static class Abstand {
 public static void Einnaehen(int figur,string name,Mesh mesh,Vector3[] rest,Matrix4x4 mat){
   var v=mesh.vertices;
   var inv=mat.inverse;
   float s(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
   bool gurt=name.StartsWith("Satinbahn");
   bool kette=name.StartsWith("Halskette");
   for(int i=0;i<v.Length;i++){
     var p=rest[i];
     float x=Abs(p.x);
     Vector3 delta;
     if(name=="Brille"){
       float f=s(.016f,.0095f,x)*s(.139f,.134f,p.z);
       float weg=figur==0?(p.x<0?.00048f:.000195f):figur==1?.000035f:-.000417f;
       delta=new Vector3(-Sign(p.x)*weg*f,0,0);
     }else if(name.StartsWith("Zierkette")){
       // The final three links turn into the seam, under the two folds.
       float t=s(1.386f,1.43f,p.y);
       delta=new Vector3(-Sign(p.x)*.00863f,-.0031f,.0009f)*t;
     }else if(gurt){
       float naht=s(1.465f,1.492f,p.y)*s(1.54f,1.518f,p.y)*s(.084f,.063f,x);
       var normal=new Vector3(-Sign(p.x)*.413f,.398f,1).normalized;
       delta=normal*(.00287f*naht);
       // Tuck the free upper cut edge behind the collar piping.
       delta-=normal*(.0051f*s(1.531f,1.544f,p.y));
       // Seitenschluss: Rest.x ist gespiegelt (Spielerin.cs: pos.x*=-1);
       // außen ist deshalb -Sign(p.x) in Welt-x. Die Außenkante wandert oben
       // nach innen (.132 bei y 1.372 -> .115 bei y 1.42); der Rand folgt
       // dieser Kurve statt eines festen x-Schwellwerts. Der Kern bleibt
       // frei; erst ganz außen wächst der Rückversatz, oben zusätzlich
       // Stoffreserve für den Schnitt. Rest/UV1 bleiben unverändert.
        // R10: Konturwerte für Seraphine (figur 0, Katalog 1) exakt wie
        // freigegeben. Lyra (figur 1) hat 11-44 Restpixel in der unteren
        // Hälfte, Aurelia (figur 2) nach Schnitt bis 253 Pixel an der
        // Unterkante: dort an der unteren Abrundung nur den basalen
        // Rückversatz .013 -> .008 bzw. .007 und den Aufstieg .029 -> .026
        // bzw. .024 verringern; bogen, druck, kante und fenster bleiben.
       float fenster=s(1.28f,1.335f,p.y)*s(1.46f,1.432f,p.y);
       float saumx=.132f-.3667f*Max(0f,p.y-1.372f);
       float kante=s(saumx-.036f,saumx,x);
       float oben=s(1.325f,1.414f,p.y);
        float bogen=s(1.308f,1.386f,p.y);
        float druck=s(1.402f,1.437f,p.y);
       float rueck=s(saumx-.020f,saumx,x);
       if(figur==0){
          // D01-Nacharbeit: Seraphine (figur 0) war am äußeren Umriss 21 mm zu weit
           // ausgestellt. Nur hier den von Codex getesteten Kandidaten einsetzen;
           // Lyra, Aurelia und der gemeinsame Grundzustand bleiben unverändert.
           delta+=new Vector3(-Sign(p.x)*(.0135f+.0095f*bogen-.016f*druck),.029f*oben,-(.007f+.054f*bogen-.019f*druck)*rueck)*(kante*fenster);
        }else{
          float rueckbasis=figur==1?.008f:.007f;
          float aufstieg=figur==1?.026f:.024f;
          delta+=new Vector3(-Sign(p.x)*(.022f+.011f*bogen-.017f*druck),aufstieg*oben,-(rueckbasis+.050f*bogen-.021f*druck)*rueck)*(kante*fenster);
        }
        // Saumweite: am unteren Anker (y um 1,27) laeuft die Hueftkontur aussen
        // vor der schmalen Bahn. Nur die aeussere Randzone wird weich bis an die
        // Hueftlinie nach aussen gedreht, ohne Z-Versatz und ohne die oberen
        // Baender zu veraendern; unterhalb des Saums bleibt das Mesh unberuehrt.
        float hoch=s(1.285f,1.318f,p.y);
        float unten=s(1.17f,1.20f,p.y);
        float rand=s(.150f,.172f,x)*unten;
        float ist=x-Sign(p.x)*delta.x;
        float zug=Max(0f,.1945f-ist)*rand*(1f-hoch);
        delta.x-=Sign(p.x)*zug;
     }else if(kette){
       float f=s(.030f,.047f,x);
       delta=new Vector3(Sign(p.x)*.00023f,-.00015f,-.00071f)*f;
     }else{
       var dir=new Vector3(-p.x,0,p.z-.003f).normalized;
       delta=dir*.00127f;
     }
     v[i]+=inv.MultiplyVector(delta);
   }
   mesh.vertices=v;
 }
}
}
