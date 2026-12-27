using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Per torso atlas in a moving chest frame. Rasterize posed triangles at
// ~2.25 mm only when a strap is loose. Queries distinguish the two free
// ends and include the actual garment surface outside the actor.
public sealed class Aufhaengung {
 const int W=241,H=289;
 const float D=448;
 readonly Spielerin h;
 readonly float[] feld=new float[W*H],bild=new float[W*H];
 Vector3 zentrum,x,y,z;
 internal bool bereit;
 Texture2D tiefe;
 public void Dispose(){if(tiefe)Daten.Entferne(tiefe);}
 public void Setze(Material m){
    if(!bereit||!tiefe)return;
    Matrix4x4 g=Matrix4x4.identity;
    g.SetRow(0,new Vector4(x.x,x.y,x.z,-Vector3.Dot(x,zentrum)));
    g.SetRow(1,new Vector4(y.x,y.y,y.z,-Vector3.Dot(y,zentrum)));
    g.SetRow(2,new Vector4(z.x,z.y,z.z,-Vector3.Dot(z,zentrum)));
    var a=g*h.ort.worldToLocalMatrix;
    m.SetMatrix("_Sitzraum",a);m.SetMatrix("_SitzWelt",a.inverse);
    m.SetTexture("_Fallkontakt",tiefe);
 }
 // Mirror of StoffSitz in Figur.shader: the same chest frame, the same bilinear
 // lookup of the uploaded contact image (bild, not the raster still being filled)
 // and the same fade range, so the CPU sees the satin where it is drawn.
 public Vector3 Anlegen(Vector3 pos,Vector3 fall,Vector3 muster,bool innen=false){
    float w=S(1.165f,1.232f,muster.y)*(1-S(1.422f,1.503f,muster.y));
    if(w<.001f||!bereit||!tiefe)return pos;
    float l=S(.0f,.106f,muster.z);
    var v=pos-zentrum;
    float bx=Vector3.Dot(v,x)+w*fall.x*l,by=Vector3.Dot(v,y)+w*fall.y,bz=Vector3.Dot(v,z)+w*fall.z*l;
    float px=bx*D+120,py=by*D+162;
    bool drin=px>=-.5f&&py>=-.5f&&px<=W-.5f&&py<=H-.5f;
    float t=Bild(px,py);
    float d=bz-t;
    float halt=drin?l*S(-.037f,.001f,t)*(1-S(.161f,.227f,d)):0;
    float ein=S(.016f,.123f,-fall.y)*.86f;
    float k=innen?.0046f:.0069f;
    bz+=halt*(Max(0,k-d)-ein*Max(0,d-k));
    return zentrum+x*bx+y*by+z*bz;
 }
 float Bild(float px,float py){
    px=Clamp(px,0,W-1);py=Clamp(py,0,H-1);
    int i=Min(W-2,(int)px),j=Min(H-2,(int)py);
    float fx=px-i,fy=py-j;int k=j*W+i;
    return Lerp(Lerp(bild[k],bild[k+1],fx),Lerp(bild[k+W],bild[k+W+1],fx),fy);
 }
 // Posed point to raster coordinates: the last step of Projiziere.
 public Vector3 Raster(Vector3 pos){
    var v=pos-zentrum;
    return new Vector3(Vector3.Dot(v,x)*D+120,Vector3.Dot(v,y)*D+162,Vector3.Dot(v,z));
 }
 void Kontaktbild(){
    if(!h.pflege.sitz.aktiv)return;
    if(!tiefe)tiefe=new Texture2D(W,H,TextureFormat.RFloat,false,true){name="Kontaktfläche",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    tiefe.SetPixelData(feld,0);tiefe.Apply(false,false);
    Array.Copy(feld,bild,feld.Length);
 }
 public int kontakte;
 public Aufhaengung(Spielerin fig){h=fig;}
 public void Start(){
    bereit=h.pflege.sitz.aktiv;kontakte=0;
    var p=h.pflege;
    for(int i=0;i<8;i++){
       var band=p.baender[i];
       if(i!=4&&i!=5&&band.Sichtbar&&band.asche<1&&(band.offen||band.Abgehaengt||i>5))bereit=true;
    }
    if(!bereit)return;
    var r=h.rig;
    x=(r.Lokal("upperarm_r")-r.Lokal("upperarm_l")).normalized;
    y=(r.Lokal("spine_03")-r.Lokal("spine_01")).normalized;
    z=Vector3.Cross(x,y).normalized;
    if(z.sqrMagnitude<.9f){bereit=false;return;}
    y=Vector3.Cross(z,x).normalized;
    zentrum=r.Lokal("spine_03")+Vector3.up*r.hoehe;
    Array.Fill(feld,-1);
    var a=p.innenhaut;
    if(h.lagen[0]&&h.lagen[1]&&!h.amulet){h.futter.Kopie();a.Lese();}
    a.Schicht(this,true);Kontaktbild();
    if(h.lagen[0])for(int j=0;j<2;j++){
       if(!h.typ[j==0?"Satinbahn.l":"Satinbahn.r"].enabled)continue;
       var q=p.baender[j].Quelle;
       q.Lese();q.Schicht(this,false);
    }
 }
 public Vector3 Projiziere(Vector3 pos,Vector3 muster,Vector3 quelle,bool innen){
    if(quelle.y>1.21f&&quelle.y<1.547f&&quelle.z>.023f&&Abs(quelle.x)<.209f){
       int b=(h.lagen[0]?0:2)+(quelle.x<0?1:0);
       var band=h.pflege.baender[b];
       float mx=Abs(quelle.x);
       float soft=S(.011f,.043f,mx)*(1-S(.143f,.207f,mx));
       float force=soft*S(.026f,.085f,quelle.z);
       float belly=S(1.217f,1.296f,quelle.y)*(1-S(1.381f,1.519f,quelle.y));
       float support=force*belly*.587f;
       if(innen)support*=S(1.249f,1.298f,muster.y);
       float fold=S(1.29f,1.43f,quelle.y)*(1-S(1.466f,1.516f,quelle.y));
       float linkage=innen?S(1.365f,1.452f,muster.y):1f;
       Vector3 zug=band.reaktion;
       pos+=zug*(support+fold*soft*linkage*(1-support));
    }
    // The shader lets the slip act on every vertex of the bodice, not only in the pull zone.
    // The inner reference raster (innen) feeds the contact image itself and must follow the body
    // contour only: Naht would read the previous contact image back into it (feedback).
    if(!innen&&h.pflege.sitz.aktiv)pos=h.pflege.sitz.Naht(pos,muster,innen);
    return Raster(pos);
 }
 static float S(float a,float b,float f){f=Clamp01((f-a)/(b-a));return f*f*(3-2*f);}
 public void Feld(Vector3 a,Vector3 b,Vector3 c){
    float bx=b.x-a.x,by=b.y-a.y,cx=c.x-a.x,cy=c.y-a.y;
    float det=bx*cy-cx*by;
    if(Abs(det)<.00001f)return;
    int x0=Max(0,CeilToInt(Min(a.x,Min(b.x,c.x)))),x1=Min(W-1,FloorToInt(Max(a.x,Max(b.x,c.x))));
    int y0=Max(0,CeilToInt(Min(a.y,Min(b.y,c.y)))),y1=Min(H-1,FloorToInt(Max(a.y,Max(b.y,c.y))));
    float inv=1/det;
    for(int i=y0;i<=y1;i++){
       float v=i-a.y;
       for(int j=x0;j<=x1;j++){
          float u=j-a.x;
          float s=(u*cy-v*cx)*inv,t=(v*bx-u*by)*inv;
          if(s<-.00001f||t<-.00001f||s+t>1.00001f)continue;
          int k=i*W+j;float d=a.z+(b.z-a.z)*s+(c.z-a.z)*t;
          if(d>feld[k])feld[k]=d;
       }
    }
 }
 public float Luft(Vector3 q){
    if(!bereit)return 1;
    var v=q-zentrum;
    int a=RoundToInt(Vector3.Dot(v,x)*D)+120,b=RoundToInt(Vector3.Dot(v,y)*D)+162;
    if(a<1||a>W-2||b<1||b>H-2)return 1;
    int j=b*W+a;
    float spitze=Max(feld[j],Max(Max(feld[j-1],feld[j+1]),Max(feld[j+W],feld[j-W])));
    return Vector3.Dot(v,z)-spitze;
 }
 public void Stuetze(ref Vector3 q,float dist){
    float d=Luft(q);
    if(d<dist){
       q+=z*(dist-d);kontakte++;
    }
 }
}
public sealed partial class Stoffanker {
 Vector3[] schicht;int[] auswahl;Vector3[] ursprung;
 public void Schicht(Aufhaengung g,bool innen){
    if(schicht==null){
       schicht=new Vector3[referenz.Count];
       var bind=new List<Vector3>();original.GetUVs(4,bind);
       ursprung=innen&&bind.Count==referenz.Count?bind.ToArray():referenz.ToArray();
       var tr=new List<int>();
       for(int j=0;j<index.Length;j+=3){
         var q=referenz[index[j]];
         if(innen&&(q.y<.92f||q.y>1.575f||Abs(q.x)>.242f||q.z<-.031f))continue;
         tr.Add(index[j]);tr.Add(index[j+1]);tr.Add(index[j+2]);
       }
       auswahl=tr.ToArray();
    }
    for(int k=0;k<schicht.Length;k++){
       var p=referenz[k];
       if(innen&&(p.y<.844f||p.y>1.584f||Abs(p.x)>.30f||p.z<-.101f)){schicht[k]=new Vector3(0,0,-6);continue;}
       // The worn satin enters the raster as drawn (pull, fold and slip of the vertex shader).
       schicht[k]=satin&&!innen?g.Raster(Getragen(k)):g.Projiziere(Punkt(k),p,ursprung[k],innen);
    }
    for(int j=0;j<auswahl.Length;j+=3){
       var a=schicht[auswahl[j]];var b=schicht[auswahl[j+1]];var c=schicht[auswahl[j+2]];
       if(a.z<-.5f||b.z<-.5f||c.z<-.5f)continue;
       g.Feld(a,b,c);
    }
 }
}
}
