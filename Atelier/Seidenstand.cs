using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Rechenschritt der Seide wie im Hauptstand dd9a0ae, wörtlich übernommen; nur die Lage kommt aus g.weltQ, weil der Schritt auf mehreren Fäden läuft. Gilt ohne --o55. Nach der Abnahme von O55 kann die Datei weg.
public sealed partial class Seidenbahn {
 void SchrittHaupt(Gewebe g,float dt,float f,float zeit,Vector3 luft){
   if(!aktiv)return;float h2=dt*dt;
   var unten=g.weltQ*Vector3.down;
   // Gewandseide fällt; der Schleier schwebt: weniger Gewicht, dafür eine langsame eigene Welle.
   var fall=unten*(Lerp(7.6f,2.7f,magie)*h2);float d=Max(0,1-Lerp(3.3f,4.6f,magie)*dt);
   float r=stelle==3?-1:1,eigen=Lerp(.55f,1.5f,magie);
   bool gehalten=oben&&!ungehalten;float wach=1-Clamp01(rig.schwimmAnteil*3);
   // Unterhalb der Brust hält das Tuch am Zuschnitt: nach vorn, oben und zur Seite nur wenig Weg.
   // Ohne den seitlichen Halt liefen die beiden Hälften beim Anhalten in der Mitte auseinander.
   float Halt(float t)=>SmoothStep(0,1,(t-.18f)/.5f)*wach;
   // Der Zuschnitt dreht mit dem Brustkorb und liegt überall vor dem Innenteil. Er ist Ziel und Maß:
   // Nach hinten bleibt nur so viel Weg, dass die Seide nie hinter das Innenteil gerät.
   var gegen=Quaternion.Inverse(leib);
   Vector3 Heim(int c,int k,float halt){var z=ruhe[k]-ruhe[c];z.z-=.018f*halt;return pin[c]+leib*z;}
   Vector3 Klemme(Vector3 q,Vector3 heim,float t,float halt){
     var ab=gegen*(q-heim);float vor=.022f+.016f*t,hoch=.012f+.016f*t,quer=.010f+.012f*t,hinten=.012f+.030f*t;
     ab.z=Lerp(ab.z,Min(ab.z,vor),halt);ab.y=Lerp(ab.y,Min(ab.y,hoch),halt);ab.x=Lerp(ab.x,Clamp(ab.x,-quer,quer),halt);
     ab.z=Lerp(ab.z,Max(ab.z,-hinten),wach);return heim+leib*ab;}
   for(int k=0;k<p.Length;k++){
     int c=k%W,j=k/W;var a=p[k];
     if(j==0){alt[k]=a;p[k]=Vector3.LerpUnclamped(von[c],pin[c],f);continue;}
     float t=j/(float)ny;
     float welle=Sin(zeit*1.15f+stelle*1.9f+c*.42f-5.2f*t)+.5f*Sin(zeit*1.93f-c*.31f-7.4f*t+stelle);
     var kraft=luft*(.34f*t*(1+.3f*welle))+new Vector3(.35f*welle*t,0,r*(.55f+welle)*t)*eigen;
     // Lockere Erinnerung an den Zuschnitt hält die Falten offen.
     if(gehalten){
       float halt=Halt(t);var ziel=Heim(c,k,halt);kraft+=(ziel-a)*Lerp(Lerp(3.2f,6.4f,magie),46,halt);
       var ruhig=Vector3.ClampMagnitude((a-alt[k])*Max(0,d-7.5f*halt*dt),Lerp(.08f,.012f,halt));
       alt[k]=a;p[k]=Klemme(a+ruhig+fall+kraft*h2,ziel,t,halt);continue;
     }
     var heim=pin[c]+ruhe[k]-ruhe[c];
     kraft+=(heim-a)*Lerp(3.2f,6.4f,magie);
     var weg=Vector3.ClampMagnitude((a-alt[k])*d,.08f);alt[k]=a;p[k]=a+weg+fall+kraft*h2;
   }
   for(int pass=0;pass<3;pass++){
     for(int n=0;n<faden.Length;n++){
       ref var e=ref faden[(pass&1)==0?n:faden.Length-1-n];ref var a=ref p[e.i];ref var b=ref p[e.j];
       float x=a.x-b.x,y=a.y-b.y,z=a.z-b.z,l=Sqrt(x*x+y*y+z*z),w0=inv[e.i],w1=inv[e.j];if(l<1e-6f)continue;
       float s=(e.l-l)/l*e.k/(w0+w1),s0=s*w0,s1=s*w1;
       a.x+=x*s0;a.y+=y*s0;a.z+=z*s0;b.x-=x*s1;b.y-=y*s1;b.z-=z*s1;
     }
     if(pass==0)continue;
     for(int k=W;k<p.Length;k++){
       var a=p[k];
       if(gehalten){float t=(k/W)/(float)ny,halt=Halt(t);if(wach>0)a=Klemme(a,Heim(k%W,k,halt),t,halt);}
       // Die Kapseln beulen den Bund aus; oben genügt der echte Hautkontakt.
       if(!oben&&k/W>ny*3/5)g.Abstand(ref a);
       if(pass==2){if(gehalten){g.rumpf.Beruehre(ref a,.008f,.02f);Davor(g,ref a,.0225f);}else g.rumpf.Beruehre(ref a,oben?.0225f:.0095f,.032f);}
       if(!oben)g.Tier(ref a,Clamp(a.x*8,-1,1),Gewebe.tierluft-.002f);
       alt[k]+=(a-p[k])*.75f;p[k]=a;
     }
   }
 }
}
}
