using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Ohrschmuck und Stirnschmuck der eigenen Figur. Die Teile sitzen am Kopfgelenk und tragen den Figurenstoff,
// also wandern sie mit Gesichtsform und Völkern mit. Maße in Millimetern im Kopfraum (tools/charakter/kopfpunkte.py).
public sealed class Zierde:IDisposable {
 const int Stufen=3;
 readonly Spielerin h;readonly List<Mesh> netze=new List<Mesh>();GameObject o;int schluessel=-1;bool ohneOhr;
 static readonly Texture2D[] karte=new Texture2D[2];
 public Zierde(Spielerin person){h=person;}
 public int Teile=>o?o.transform.childCount:0;
 // falkKopf: Kopfgelenk des Männermodells, sonst null.
 public void Setze(Eigenfigur g,Transform falkKopf=null){
  bool mann=falkKopf;int ohr=g?.ohr??0,stirn=g?.stirn??0;
  bool ohne=ohr>0;if(ohne!=ohneOhr){ohneOhr=ohne;h.ohrringe=!ohne;if(!mann)h.Anziehen();}
  if(g!=null&&(ohr>1||stirn>0)){Farben(g.metall);}
  int k=ohr<2&&stirn==0?0:1+ohr+8*stirn+64*(mann?1:0);
  if(k==schluessel&&(k==0||o&&o.transform.parent==(mann?falkKopf:h.rig.Gelenk("head"))))return;
  Weg();schluessel=k;if(k==0)return;
  var kopf=mann?falkKopf:h.rig.Gelenk("head");
  o=new GameObject("Zierde"){layer=h.ort.gameObject.layer};o.transform.SetParent(kopf,false);
  // Lage des Kopfraums am Gelenk: gleicher Rahmen wie beim langen Bart, aus der gerade gezeigten Haltung.
  var ziel=kopf.worldToLocalMatrix*Matrix4x4.TRS(h.rig.Kopf,h.rig.KopfQ,Vector3.one*h.ort.lossyScale.y);
  var lod=new LOD[Stufen];
  for(int s=0;s<Stufen;s++){
   var b=new Bauer(s);if(ohr>1)Ohren(b,ohr,mann);if(stirn>0)Stirn(b,stirn,mann);
   var netz=b.Fertig(ziel,mann);netze.Add(netz);
   var t=new GameObject("Zierde "+s){layer=o.layer};t.transform.SetParent(o.transform,false);t.AddComponent<MeshFilter>().sharedMesh=netz;var r=t.AddComponent<MeshRenderer>();
   r.sharedMaterials=new[]{h.MaterialFuer("ziermetall"),h.MaterialFuer("zierstein"),h.MaterialFuer("zierleder")};
   r.shadowCastingMode=s==0?ShadowCastingMode.On:ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
   lod[s]=new LOD(s==0?.10f:s==1?.035f:.008f,new Renderer[]{r});
  }
  var gruppe=o.AddComponent<LODGroup>();gruppe.SetLODs(lod);gruppe.RecalculateBounds();
 }
 void Farben(int metall){
  var m=h.MaterialFuer("ziermetall");m.SetTexture("_Teint",Karte(0));m.SetVector("_Farbe",(Vector4)Merkmale.Metall(metall).linear);m.SetFloat("_Gewandfarbe",1);
  m=h.MaterialFuer("zierleder");m.SetTexture("_Teint",Karte(1));m.SetVector("_Farbe",(Vector4)Daten.Farbe(0x5A3420).linear);m.SetFloat("_Gewandfarbe",0);
  h.MaterialFuer("zierstein").SetVector("_Schmuck",(Vector4)Merkmale.Stein(metall).linear);
 }
 // Eigene Oberflächen: gehämmertes Metall mit Perlrand und eingeritzter Welle, geflochtenes Leder. a = Glätte.
 static Texture2D Karte(int art){
  if(karte[art])return karte[art];
  const int B=256,H=64;var c=new Color[B*H];
  for(int y=0;y<H;y++)for(int x=0;x<B;x++){
   float u=(x+.5f)/B,v=(y+.5f)/H,n=PerlinNoise(x*.21f,y*.21f)*.6f+PerlinNoise(x*.53f+7,y*.53f)*.4f,w,glatt;
   if(art==0){
    float welle=Exp(-Pow((v-.5f-.13f*Sin(u*PI*16))/.045f,2)),rand=Min(v,1-v),perle=rand<.13f?.72f+.35f*Abs(Sin(u*PI*64)):1;
    w=(.80f+.34f*n)*perle*(1-.62f*welle);glatt=Clamp01(.75f-.55f*welle+.3f*(n-.5f));
   }else{
    // Drei Stränge, die übereinanderlaufen
    float best=0;for(int i=0;i<3;i++){float mitte=.5f+.30f*Sin(u*PI*24+i*PI*2/3),d=Abs(v-mitte)/.21f,hoch=.62f+.38f*Cos(u*PI*24+i*PI*2/3);if(d<1)best=Max(best,Sqrt(1-d*d)*hoch);}
    w=.28f+.85f*best*(.8f+.4f*n);glatt=.25f+.3f*best;
   }
   c[y*B+x]=new Color(w,w,w,glatt);
  }
  var t=new Texture2D(B,H,TextureFormat.RGBA32,true,true){name=art==0?"Zierde Metall":"Zierde Leder",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};t.SetPixels(c);t.Apply(true,true);return karte[art]=t;
 }
 static void Ohren(Bauer b,int art,bool mann){
  // Ohrläppchen: außen, unten; der Schmuck hängt frei neben dem Hals.
  Vector3 l=mann?new Vector3(87,-23,23):new Vector3(71.5f,-9.5f,8.5f);
  foreach(int s in new[]{-1,1}){
   var p=new Vector3(l.x*s,l.y,l.z);
   if(art==2){b.Dreh(p+new Vector3(1.2f*s,1.5f,0),new Vector3(s,0,0),new[]{new Vector2(2.9f,-1),new Vector2(3.1f,.3f),new Vector2(2.3f,1.2f)},0);b.Dreh(p+new Vector3(1.9f*s,1.5f,0),new Vector3(s,0,0),new[]{new Vector2(2.2f,0),new Vector2(1.9f,1.1f),new Vector2(.9f,1.9f),new Vector2(0,2.1f)},1);}
   if(art==3)b.Ring(p+new Vector3(.8f*s,-7.2f,0),new Vector3(1,.0f,.18f*s).normalized,9.2f,1.25f);
   if(art==4){
    b.Ring(p+new Vector3(.6f*s,-1.2f,0),Vector3.right,3.2f,.55f);
    b.Dreh(p+new Vector3(.8f*s,-9.5f,0),Vector3.up,new[]{new Vector2(2.6f,0),new Vector2(2.3f,1.8f),new Vector2(1f,3.9f),new Vector2(.6f,5.4f)},0);
    b.Dreh(p+new Vector3(.8f*s,-9.4f,0),Vector3.down,new[]{new Vector2(2.4f,0),new Vector2(3.7f,4),new Vector2(3.9f,6.5f),new Vector2(2.8f,9.4f),new Vector2(0,11)},1);
   }
  }
 }
 // Halbmesser der Haut rund um den Kopf, alle 15 Grad von vorn nach hinten, Mitte (0, y, 10).
 static readonly float[] rundFrau={94,94,88,80,74,71,72,75,80,84,88,92,93},rundMann={112,110,104,98,90,85,82,82,82,86,90,89,87};
 static float Rund(bool mann,float grad){var t=mann?rundMann:rundFrau;grad=Abs(DeltaAngle(0,grad))/15;int i=Min((int)grad,11);return Lerp(t[i],t[i+1],grad-i);}
 static void Stirn(Bauer b,int art,bool mann){
  float y=mann?70:80;bool leder=art==3;float hoch=leder?5.2f:art==2?2.3f:2.9f,dick=leder?1.1f:1f;int n=b.Fein(96,48,24);
  var p=new List<Vector3>();var a=new List<Vector3>();
  for(int i=0;i<n;i++){
   float g=360f*i/n,w=g*Deg2Rad,r=Rund(mann,g)+dick+.5f,vorn=Abs(DeltaAngle(0,g));
   // Der Reif mit Stein läuft vorn in einer flachen Spitze zur Nasenwurzel, hinten sitzt jeder Reif etwas tiefer.
   float dy=(art==2?-7f*SmoothStep(0,1,1-vorn/26f):0)-6*SmoothStep(0,1,(vorn-70)/110);if(art==2)r+=2.2f*SmoothStep(0,1,1-vorn/26f);
   p.Add(new Vector3(Sin(w)*r,y+dy,10+Cos(w)*r));a.Add(new Vector3(Sin(w),0,Cos(w)));
  }
  b.Band(p,a,hoch,dick,leder?2:0,leder?14:20);
  if(art==2){var c=p[0]+new Vector3(0,-1.5f,.6f);b.Dreh(c,Vector3.forward,new[]{new Vector2(5.4f,-1),new Vector2(5.6f,.8f),new Vector2(4.4f,1.8f)},0,1.35f);b.Dreh(c+Vector3.forward,Vector3.forward,new[]{new Vector2(4.3f,0),new Vector2(3.7f,1.7f),new Vector2(2f,2.9f),new Vector2(0,3.3f)},1,1.35f);}
 }
 void Weg(){if(o)UnityEngine.Object.Destroy(o);o=null;foreach(var m in netze)if(m)UnityEngine.Object.Destroy(m);netze.Clear();}
 public void Dispose()=>Weg();
 // Kleine Flächen in Millimetern: Band, Ring, Drehkörper. teil 0 Metall, 1 Stein, 2 Leder.
 sealed class Bauer {
  readonly int stufe;readonly List<Vector3> v=new List<Vector3>(),nor=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int>[] t={new List<int>(),new List<int>(),new List<int>()};
  public Bauer(int s){stufe=s;}
  public int Fein(int a,int b,int c)=>stufe==0?a:stufe==1?b:c;
  void Gitter(int o,int laengs,int quer,int teil){for(int i=0;i<laengs;i++)for(int j=0;j<quer;j++){int a=o+i*(quer+1)+j,b=a+quer+1;t[teil].AddRange(new[]{a,b,a+1,a+1,b,b+1});}}
  public void Band(List<Vector3> p,List<Vector3> aussen,float hoch,float dick,int teil,float jeMm){
   int n=p.Count,q=Fein(12,8,4),o=v.Count;float lang=0,ganz=0;for(int i=0;i<n;i++)ganz+=(p[(i+1)%n]-p[i]).magnitude;float faktor=Round(ganz/(jeMm*4))/ganz;
   for(int i=0;i<=n;i++){
    var c=p[i%n];var au=aussen[i%n];var tan=(p[(i+1)%n]-p[(i+n-1)%n]).normalized;var auf=Vector3.Cross(au,tan).normalized;if(auf.y<0)auf=-auf;
    for(int j=0;j<=q;j++){float w=2*PI*j/q;v.Add(c+auf*(Cos(w)*hoch)+au*(Sin(w)*dick));nor.Add(auf*(Cos(w)/hoch)+au*(Sin(w)/dick));uv.Add(new Vector2(lang*faktor,.5f+.5f*Cos(w)));}
    lang+=(p[(i+1)%n]-c).magnitude;
   }
   Gitter(o,n,q,teil);
  }
  public void Ring(Vector3 m,Vector3 achse,float r,float dick){
   int n=Fein(32,18,10),q=Fein(10,6,4),o=v.Count;var a=Vector3.ProjectOnPlane(Vector3.up,achse).normalized;var b=Vector3.Cross(achse,a);
   for(int i=0;i<=n;i++){float w=2*PI*i/n;var d=a*Cos(w)+b*Sin(w);float s=dick*(1-.35f*Max(0,Cos(w)));for(int j=0;j<=q;j++){float z=2*PI*j/q;v.Add(m+d*(r+Cos(z)*s)+achse*(Sin(z)*s));nor.Add(d*Cos(z)+achse*Sin(z));uv.Add(new Vector2(i/(float)n,.5f+.5f*Sin(z)));}}
   Gitter(o,n,q,0);
  }
  // Profil aus Halbmesser und Höhe um achse; hoch streckt quer zur Achse (ovale Steine).
  public void Dreh(Vector3 m,Vector3 achse,Vector2[] profil,int teil,float hoch=1){
   int n=Fein(20,12,6),o=v.Count;var a=Abs(achse.y)>.9f?Vector3.forward:Vector3.up;var b=Vector3.Cross(achse,a);
   for(int i=0;i<=n;i++){float w=2*PI*i/n;var d=a*(Cos(w)*hoch)+b*Sin(w);for(int j=0;j<profil.Length;j++){v.Add(m+d*profil[j].x+achse*profil[j].y);var e=profil[Min(j+1,profil.Length-1)]-profil[Max(j-1,0)];nor.Add(d*e.y-achse*e.x);uv.Add(new Vector2(i/(float)n,j/(float)(profil.Length-1)));}}
   Gitter(o,n,profil.Length-1,teil);
  }
  public Mesh Fertig(Matrix4x4 ziel,bool mann){
   var p=new Vector3[v.Count];var q=new Vector3[v.Count];var bind=new List<Vector3>(v.Count);
   for(int i=0;i<p.Length;i++){var k=v[i]*.001f;p[i]=ziel.MultiplyPoint3x4(k);q[i]=ziel.MultiplyVector(nor[i]).normalized;bind.Add(k+new Vector3(0,1.6775f,.0228f));}
   var m=new Mesh{name="Zierde"};m.SetVertices(p);m.SetUVs(0,uv);m.SetUVs(1,bind);m.subMeshCount=3;
   for(int j=0;j<3;j++)m.SetTriangles(t[j],j);m.SetNormals(q);m.RecalculateBounds();return m;
  }
 }
}
}
