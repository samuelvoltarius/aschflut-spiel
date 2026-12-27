using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Leichte simulierte Seidenbahn vor dem Innenteil (Abdeckung). Die obere Reihe ist am Körper
// angeheftet, der Rest fällt frei, folgt Lauf und Wind und liegt auf der echten Haut auf.
// Sie trägt keine Deckung: Ob sie flattert, fehlt oder sich gerade entfaltet, ist dafür gleich.
public sealed partial class Seidenbahn:IDisposable {
 const int NX=10,SX=2,SY=2,W=NX+1;
 public readonly int stelle;public readonly MeshRenderer ausgabe;
 readonly int ny;readonly bool oben;readonly Mesh mesh;readonly Skelett rig;readonly Material stoff;
 readonly Vector3[] p,alt,fein,glatt,pin,von,heftP,heftN;Vector3[] ruhe;readonly float[] inv;
 readonly BoneWeight[] heftW;readonly Matrix4x4[] bind;readonly Transform[] knochen;
 struct Faden{public int i,j;public float l,k;}
 Faden[] faden;
 Quaternion leib=Quaternion.identity;readonly int leibnr=-1;
 float auf,magie;bool aktiv,frisch=true;
 // O55: Die obere Bahn ist unten am Leib gehalten. Ohne das schlug sie beim Anhalten nach vorn und stand ab.
 // Probe --seidenprobe misst beide Fassungen; im Spiel gilt immer die gehaltene.
 internal static bool ungehalten;
 // Bis zur Abnahme gilt im Spiel das Mieder des Hauptstands (Seidenstand.cs). Neuer Sitz und matter Stoff nur mit --o55.
 internal static readonly bool angemessen=Ablauf.Flag("--o55");
 public bool Aktiv=>aktiv;public Vector3[] Punkte=>p;
 public Seidenbahn(Spielerin h,Mesh netz,Vector3[] feld,int nr){
   stelle=nr;oben=nr<2;rig=h.rig;ny=oben?13:19;
   var v=netz.vertices;var n=netz.normals;var w=netz.boneWeights;bind=netz.bindposes;knochen=rig.haut.bones;
   float sg=nr==0?1:nr==1?-1:0;
   int m=W*(ny+1);p=new Vector3[m];alt=new Vector3[m];ruhe=new Vector3[m];inv=new float[m];
   pin=new Vector3[W];von=new Vector3[W];heftP=new Vector3[W];heftN=new Vector3[W];heftW=new BoneWeight[W];
   for(int i=0;i<W;i++){
     float u=i/(float)NX;Vector3 z;
     if(oben){float a=Lerp(-.012f,.168f,u);z=new Vector3(sg*a,Abdeckung.Oben(Abs(a),.1f)-.005f,1);}
     else{float x=Lerp(-.128f,.128f,u);float t=nr==2?1:-1;z=new Vector3(x,Abdeckung.Bund(Abs(x),t*.1f)-.004f,t);}
     int k=-1;float best=9;
     for(int j=0;j<feld.Length;j++){var f=feld[j];if(f.z*z.z<(oben?.0f:.005f))continue;float d=(f.x-z.x)*(f.x-z.x)+(f.y-z.y)*(f.y-z.y)-.004f*Abs(f.z)*.1f;if(d<best){best=d;k=j;}}
     heftP[i]=v[k];heftN[i]=n[k];heftW[i]=w[k];var a0=feld[k];
     for(int j=0;j<=ny;j++){
       float t=j/(float)ny,rib=Sin(u*17f+nr*1.3f+1.1f*t);var q=new Vector3(-a0.x,a0.y,a0.z);
       if(oben){
         q.x-=sg*(.050f*(u-.3f)*t);q.y-=t*(.235f+.045f*Sin(u*2.6f)+.012f*Sin(u*9f));
         q.z+=.040f*Sin(Min(1,t*2.2f)*1.57f)-.022f*t+.011f*t*rib;
       }else{
         float r=nr==2?1:-1;
         q.x*=1+.38f*t;q.y-=t*(.44f-.07f*Abs(2*u-1)+.012f*Sin(u*11f));q.z+=r*(.030f*Min(1,t*4)+.050f*t+.017f*t*rib);
       }
       ruhe[j*W+i]=q;inv[j*W+i]=j==0?0:1;
     }
   }
   if(rig.mass.nr.TryGetValue("spine_03",out int brust))leibnr=brust;
   var l=new List<Faden>();
   void F(int a,int b,float k){if(inv[a]+inv[b]>0)l.Add(new Faden{i=a,j=b,l=Vector3.Distance(ruhe[a],ruhe[b]),k=k});}
   for(int j=0;j<=ny;j++)for(int i=0;i<W;i++){int k=j*W+i;
     if(i>0)F(k,k-1,.9f);if(j>0)F(k,k-W,1);if(i>0&&j>0){F(k,k-W-1,.32f);F(k-1,k-W,.32f);}if(i>1)F(k,k-2,.045f);if(j>1)F(k,k-2*W,.07f);}
   faden=l.ToArray();
   if(oben&&angemessen)Anmessen(h,netz,feld,sg);Shader.SetGlobalFloat("_SeideNeu",angemessen?1:0);
   var o=Daten.Gruppe("Seidenbahn "+nr,h.ort);mesh=new Mesh{name="Seidenbahn "+nr};mesh.MarkDynamic();
   o.AddComponent<MeshFilter>().sharedMesh=mesh;ausgabe=o.AddComponent<MeshRenderer>();
   ausgabe.sharedMaterial=stoff=h.MaterialFuer("seide"+nr);ausgabe.enabled=false;
   ausgabe.lightProbeUsage=LightProbeUsage.Off;ausgabe.reflectionProbeUsage=ReflectionProbeUsage.Off;
   int b=NX*SX+1,g=ny*SY+1;fein=new Vector3[b*g];glatt=new Vector3[b*g];var uv=new Vector2[b*g];var tuch=new Vector3[b*g];var tri=new List<int>();
   for(int y=0;y<g;y++)for(int x=0;x<b;x++){int k=y*b+x;uv[k]=new Vector2(x/(b-1f),y/(g-1f));var r=ruhe[y/SY*W+x/SX];tuch[k]=new Vector3(-r.x,r.y,r.z);
     if(x<b-1&&y<g-1){tri.Add(k);tri.Add(k+b);tri.Add(k+1);tri.Add(k+1);tri.Add(k+b);tri.Add(k+b+1);}}
   mesh.vertices=fein;mesh.uv=uv;mesh.SetUVs(1,tuch);mesh.SetTriangles(tri,0,false);
 }
 public bool Stelle(float entfaltet,float schleier,bool sichtbar){
   auf=entfaltet;magie=schleier;bool an=auf>.001f&&sichtbar;
   if(an&&!aktiv)frisch=true;
   aktiv=an;ausgabe.enabled=an;
   // Der Schattenpass kennt die Webkante der Entfaltung nicht; erst die ganze Bahn wirft Schatten.
   ausgabe.shadowCastingMode=auf>.99f?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
   stoff.SetVector("_Deck",new Vector4(magie,auf,stelle,0));
   return an;
 }
 void Pins(){
   var m=rig.pivot.worldToLocalMatrix;
   if(leibnr>=0)leib=rig.drehung[leibnr];
   for(int i=0;i<W;i++){
     var w=heftW[i];Vector3 x=default,y=default;
     void Z(int b,float g){if(g<=0)return;var t=m*knochen[b].localToWorldMatrix*bind[b];x+=t.MultiplyPoint3x4(heftP[i])*g;y+=t.MultiplyVector(heftN[i])*g;}
     Z(w.boneIndex0,w.weight0);Z(w.boneIndex1,w.weight1);Z(w.boneIndex2,w.weight2);Z(w.boneIndex3,w.weight3);
     pin[i]=x+y.normalized*.0035f;
   }
   if(oben&&angemessen)Ziele(m);
 }
 public void Hefte(bool start){
   if(!aktiv)return;Array.Copy(pin,von,W);Fassung();Pins();
   if(!start&&!frisch)return;frisch=false;
   Array.Copy(pin,von,W);if(oben&&angemessen)Array.Copy(ziel,zielVon,ziel.Length);
   for(int k=0;k<p.Length;k++)p[k]=alt[k]=oben&&angemessen&&!ungehalten&&k>=W?ziel[k]:pin[k%W]+ruhe[k]-ruhe[k%W];
 }
 public void Bewegen(Quaternion q,Vector3 v){
   if(!aktiv||frisch)return;
   for(int i=0;i<p.Length;i++){p[i]=q*p[i]+v;alt[i]=q*alt[i]+v;}
   for(int i=0;i<W;i++)pin[i]=q*pin[i]+v;
   if(oben&&angemessen)for(int i=0;i<ziel.Length;i++)ziel[i]=q*ziel[i]+v;
 }
 public void Schritt(Gewebe g,float dt,float f,float zeit,Vector3 luft){
   if(!aktiv)return;if(!angemessen){SchrittHaupt(g,dt,f,zeit,luft);return;}float h2=dt*dt;
   var unten=g.weltQ*Vector3.down;
   // Gewandseide fällt; der Schleier schwebt: weniger Gewicht, dafür eine langsame eigene Welle.
   var fall=unten*(Lerp(7.6f,2.7f,magie)*h2);float d=Max(0,1-Lerp(3.3f,4.6f,magie)*dt);
   float r=stelle==3?-1:1,eigen=Lerp(.55f,1.5f,magie);
   bool gehalten=oben&&!ungehalten;
   // Das Tuch hängt am Zuschnitt, und der Zuschnitt liegt am Leib (Seidensitz.cs): Taille und Saum folgen jeder Haltung, auch beim Schwimmen.
   float Halt(float t)=>SmoothStep(0,1,t/.22f);float regt=Clamp01(g.Gang.magnitude/2.6f);
   for(int k=0;k<p.Length;k++){
     int c=k%W,j=k/W;var a=p[k];
     if(j==0){alt[k]=a;p[k]=Vector3.LerpUnclamped(von[c],pin[c],f);continue;}
     float t=j/(float)ny;
     float welle=Sin(zeit*1.15f+stelle*1.9f+c*.42f-5.2f*t)+.5f*Sin(zeit*1.93f-c*.31f-7.4f*t+stelle);
     var kraft=luft*(.34f*t*(1+.3f*welle))+new Vector3(.35f*welle*t,0,r*(.55f+welle)*t)*eigen;
     // Lockere Erinnerung an den Zuschnitt hält die Falten offen.
     if(gehalten){
       float halt=Halt(t);var soll=Vector3.LerpUnclamped(zielVon[k],ziel[k],f);kraft+=(soll-a)*Lerp(Lerp(3.2f,6.4f,magie),90,halt);
       var ruhig=Vector3.ClampMagnitude((a-alt[k])*Max(0,d-7.5f*halt*dt),Lerp(.08f,.012f,halt));
       alt[k]=a;p[k]=Klemme(a+ruhig+fall+kraft*h2,soll,k,t,halt,regt);continue;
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
       if(gehalten){float t=(k/W)/(float)ny,halt=Halt(t);a=Klemme(a,Vector3.LerpUnclamped(zielVon[k],ziel[k],f),k,t,halt,regt);}
       // Die Kapseln beulen den Bund aus; oben genügt der echte Hautkontakt.
       if(!oben&&k/W>ny*3/5)g.Abstand(ref a);
       if(pass==2){if(gehalten)Davor(g,ref a,Luft((k/W)/(float)ny));else g.rumpf.Beruehre(ref a,oben?.0225f:.0095f,.032f);}
       if(!oben)g.Tier(ref a,Clamp(a.x*8,-1,1),Gewebe.tierluft-.002f);
       alt[k]+=(a-p[k])*.75f;p[k]=a;
     }
   }
 }
 // Die Hautsuche reicht nur gut einen Zentimeter. Beim Anhalten schwingt der Leib weiter nach vorn:
 // Von außen nach innen suchen, damit auch tiefer liegende Seide wieder vor das Innenteil kommt.
 void Davor(Gewebe g,ref Vector3 a,float luft,float tief=.054f){
   var vor=leib*Vector3.forward;
   for(float weg=tief;weg>-.001f;weg-=.018f){var q=a+vor*weg;if(g.rumpf.Beruehre(ref q,luft,.03f,true)){a=q;return;}}
 }
 public void Zeichne(Gewebe g){Feinform(g);Auftragen();}
 internal void Auftragen(){if(!aktiv)return;mesh.vertices=fein;mesh.RecalculateNormals();mesh.RecalculateBounds();}
 internal void Feinform(Gewebe g){
   if(!aktiv)return;int b=NX*SX+1;
   for(int y=0;y<=ny;y++)for(int x=0;x<=NX;x++){
     int k=y*W+x,z=y*SY*b+x*SX;fein[z]=p[k];
     if(x<NX)fein[z+1]=.5625f*(p[k]+p[k+1])-.0625f*(p[k-(x>0?1:0)]+p[k+(x<NX-1?2:1)]);
   }
   for(int y=0;y<ny;y++)for(int x=0;x<b;x++){
     int z=(y*SY+1)*b+x,s=SY*b,a=y*SY*b+x;
     fein[z]=.5625f*(fein[a]+fein[a+s])-.0625f*(fein[y>0?a-s:a]+fein[y<ny-1?a+2*s:a+s]);
   }
   // Aufliegende Seide spannt sich glatt: Der Hautkontakt drückt nur die grobe Form ab, die
   // Einzelpunkte werden danach entlang der Bahn ausgeglichen. Die Deckung trägt das Innenteil.
   for(int k=b*SY;k<fein.Length;k++)g.rumpf.Beruehre(ref fein[k],oben&&angemessen&&!ungehalten?Luft((k/b)/(float)(ny*SY)):oben?.0215f:.0085f,.034f,oben&&!ungehalten);
   if(oben){int hz=ny*SY+1;for(int mal=0;mal<(ungehalten||!angemessen?16:10);mal++){
     Array.Copy(fein,glatt,fein.Length);
     for(int y=2;y<hz-1;y++)for(int x=0;x<b;x++){int k=y*b+x;var m=x>0&&x<b-1?.25f*(glatt[k-1]+glatt[k+1]+glatt[k-b]+glatt[k+b]):.5f*(glatt[k-b]+glatt[k+b]);fein[k]=Vector3.Lerp(glatt[k],m,.6f);}
   }}
   // Der Saum ist die einzige Reihe, die oben ungeglättet bleibt; er knickte an jedem Stützpunkt.
   // Danach so weit nach unten, dass er nirgends höher endet als zuvor.
   if(oben&&!ungehalten){
     int u=ny*SY*b;Array.Copy(fein,u,glatt,0,b);float hoeher=0;
     for(int mal=0;mal<14;mal++){Vector3 links=fein[u];for(int x=1;x<b-1;x++){var hier=fein[u+x];fein[u+x]=.5f*hier+.25f*(links+fein[u+x+1]);links=hier;}}
     for(int x=0;x<b;x++)hoeher=Max(hoeher,fein[u+x].y-glatt[x].y);
     for(int x=0;x<b;x++){fein[u+x].y-=hoeher;fein[u-b+x].y-=.5f*hoeher;}
   }
   if(oben&&!ungehalten){if(angemessen)Querfalten(b);int hz=ny*SY+1;for(int mal=0;mal<2;mal++){
     for(int k=b*SY;k<fein.Length;k++)Davor(g,ref fein[k],angemessen?Luft((k/b)/(float)(ny*SY))*(mal==0?.8f:.72f):mal==0?.0165f:.0125f,mal==0?.054f:0);
     if(mal==1)break;
     Array.Copy(fein,glatt,fein.Length);
     for(int y=2;y<hz-1;y++)for(int x=1;x<b-1;x++){int k=y*b+x;fein[k]=Vector3.Lerp(glatt[k],.25f*(glatt[k-1]+glatt[k+1]+glatt[k-b]+glatt[k+b]),.5f);}
   }}
 }
 // Abstand der unteren Hälfte von der Haut dahinter, größter Wert je Spalte in Metern (Probe).
 // Die äußeren Spalten liegen neben der Taille; dort trifft die Messung erst den Rücken oder nichts.
 internal void Klaffen(Gewebe g,float[] spalten){
   if(!aktiv||!oben)return;
   for(int k=W*(ny/2);k<p.Length;k++){float weg=0;var q=p[k];while(weg<.40f){var z=q;if(g.rumpf.Beruehre(ref z,.012f,.03f))break;q.z-=.006f;weg+=.006f;}if(weg<.40f)spalten[k%W]=Max(spalten[k%W],weg);}
 }
 // Wie weit steht die untere Hälfte vor ihrem Zuschnitt am Brustkorb (Probe)? Trennt Flattern von der Neigung des Leibs:
 // Neigt sich nur der Brustkorb, wächst der Abstand zur Taille, dieser Wert aber nicht.
 internal float VorZuschnitt(int spalte){
  if(!aktiv||!oben)return 0;var gegen=Quaternion.Inverse(leib);float weit=-1;
  for(int k=W*(ny/2)+spalte;k<p.Length;k+=W)weit=Max(weit,(gegen*(p[k]-pin[spalte])-(ruhe[k]-ruhe[spalte])).z+.018f);
  return weit;
 }
 // Wie viele gezeichnete Punkte liegen tiefer als das Innenteil (Probe)? Sie wären von vorn nicht zu sehen.
 internal float Neigung=>Quaternion.Angle(leib,Quaternion.identity);
 // amLeib: vorn heißt in Richtung des gedrehten Brustkorbs. Ohne: in Blickrichtung der ganzen Figur; dreht sie den
 // Oberkörper weit, führt diese Richtung an der Flanke quer durch den Leib und zählt auch richtig liegende Seide.
 // Die anliegende Fassung reicht um die Flanke: dort zählt die Richtung vom Leib weg, nach vorn ginge die Suche quer hindurch.
 // Über dem Innenteil müssen 10 mm Luft bleiben; am Saum, wo nur noch Haut darunter liegt und der Stoff anliegen soll, gut 3 mm.
 Vector3 Aussen(int k,int b)=>aus[Min(ny,k/b/SY)*W+k%b/SX];
 internal int Dahinter(Gewebe g,bool amLeib=false){
   var vor=amLeib&&leibnr>=0?rig.drehung[leibnr]*Vector3.forward:Vector3.forward;
   int n=0;if(!aktiv||!oben)return 0;int b=NX*SX+1;
   for(int k=b*SY;k<fein.Length;k++)for(float weg=0;weg<.13f;weg+=.006f){var q=fein[k];q+=(ungehalten||!angemessen?vor:Aussen(k,b))*weg;if(g.rumpf.Beruehre(ref q,ungehalten||!angemessen?.010f:.010f*Luft((k/b)/(float)(ny*SY))/Luft(0),.01f,true)){n++;break;}}
   // Die Hautsuche reicht nur gut einen Zentimeter: deshalb Schritt für Schritt nach vorn suchen.
   return n;
 }
 public void Dispose(){Daten.Entferne(mesh);if(ausgabe)Daten.Entferne(ausgabe.gameObject);}
}
}
