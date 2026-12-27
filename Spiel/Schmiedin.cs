using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// Genähte Arbeitskleidung für Schmiedin und Fischerin, je auf ihrer eigenen Gast-Instanz.
// Der Hofstaat bleibt Träger der vorhandenen Gestik und Fingerbewegungen.
internal sealed partial class Schmiedin : IDisposable {
 readonly Gastkopf k;
 readonly Mesh alt,maske,gewand,gesicht;
 readonly Material[] original,stoff;
 readonly Camera auge;
 readonly CommandBuffer flaum;
 readonly Texture2D[] stoffkarte=new Texture2D[6];
 readonly bool alteAktualisierung,fischerin;
 bool beendet,ray;
 static V Gesicht(V p,bool alles){
  // Der untere Hals gehört vollständig zur separaten Kopfmaske. Die
  // seitlich auslaufende Anschlussfläche wird unter die Kragennaht
  // eingezogen. Die sichtbare Kieferlinie beginnt oberhalb 1,589 m.
  if(p.y<1.589f){
   float offen=SmoothStep(0,1,InverseLerp(1.561f,1.589f,p.y));
   float t=SmoothStep(0,1,InverseLerp(1.490f,1.565f,p.y));
   float mx=Lerp(.032f,.054f,t),mz=Lerp(.035f,.055f,t);
   float z=p.z+.011f,r=Sqrt(p.x*p.x/(mx*mx)+z*z/(mz*mz));
   // Die radiale Zuordnung bleibt auch in den Randdreiecken monoton.
   float a=Max(0,r-.87f);
   float f=a<=0?1f:Lerp((.87f+a/(1+5*a))/r,1f,offen);
   return new V(p.x*f,p.y,z*f-.011f);
  }
  float x=Abs(p.x);
  float Kern(float a,float b,float w,float h){
   float u=(x-a)/w,v=(p.y-b)/h;
   return Exp(-u*u-v*v);
  }
  if(!alles)return p; // das eigene Gesicht der Person steht schon
  // Unterkiefer breiter, tieferes Kinn, ausgeprägte Wangen, kurzer
  // Nasenrücken. Ohransatz, Augenränder und Mundschluss ausnehmen.
  float vorne=SmoothStep(0,1,InverseLerp(.023f,.081f,p.z));
  float frei=1f-SmoothStep(0f,1f,InverseLerp(.069f,.086f,x));
  float lid=1f-SmoothStep(0,1,InverseLerp(.011f,.023f,Abs(p.y-1.706f)));
  float mund=1f-SmoothStep(0,1,InverseLerp(.009f,.019f,Abs(p.y-1.648f)));
  float schutz=1f-Max(lid*SmoothStep(0,1,InverseLerp(.008f,.016f,x)),
                     mund*(1f-SmoothStep(0,1,InverseLerp(.022f,.036f,x))));
  float wange=Kern(.047f,1.679f,.023f,.019f),kiefer=Kern(.047f,1.635f,.029f,.029f);
  float kinn=Kern(.006f,1.618f,.027f,.018f),nase=Kern(0,1.682f,.014f,.019f);
  float braue=Kern(.031f,1.731f,.028f,.013f);
  float rechts=Clamp(p.x/.012f,-1,1);
  return p+vorne*frei*schutz*new V(
     rechts*(.0102f*kiefer+.0047f*wange+.002f*nase+.0021f*kinn),
     -.0056f*kinn+.0034f*nase-.0023f*wange-.0026f*braue,
     .0029f*kiefer+.0046f*kinn+.0048f*wange-.0059f*nase+.0031f*braue);
 }
 internal float Sitzhoehe{get;private set;}
 static Mesh Portraet(Mesh vorlage,bool alles){
  var g=UnityEngine.Object.Instantiate(vorlage);g.name="Schmiedin · Kiefer, Wangen und Nasenrücken";
  var p=vorlage.vertices;var n=vorlage.normals;
  // Die lokale Ableitung transportiert die importierten glatten Normalen.
  // Augen, Wimpern, Zähne und die vorhandenen Blendshapes bleiben erhalten.
  for(int j=0;j<p.Length;j++){
   var v=p[j];
   if(v.y>=1.5895f&&(!alles||v.z<=.022f||Abs(v.x)>.087f||v.y>1.786f))continue;
   p[j]=Gesicht(v,alles);
   const float e=.00027f;
   V D(V a)=>(Gesicht(v+e*a,alles)-Gesicht(v-e*a,alles))/(2*e);
   var x=D(V.right);var y=D(V.up);var z=D(V.forward);
   n[j]=(n[j].x*V.Cross(y,z)+n[j].y*V.Cross(z,x)+n[j].z*V.Cross(x,y)).normalized;
  }
  g.vertices=p;g.normals=n;g.RecalculateBounds();
  return g;
 }
 Mesh Einkleiden(){
  var r=k.hof.r;var bind=new V[r.mass.names.Length];
  for(int j=0;j<bind.Length;j++)bind[j]=Daten.V(r.mass.rest,3*j);
  var s=new Schnitt(bind,r.mass.nr);
  s.Haende(alt.vertices,alt.normals,alt.uv,alt.uv3,alt.boneWeights,alt.triangles);
  s.Schneidern(gesicht.vertices,k.person==null&&!fischerin,fischerin);
  if(fischerin)s.Kapuze();
  var m=new Mesh{name=(fischerin?"Fischerin":"Schmiedin")+" · Hose, Stiefel, Hemd und Schürze",
    indexFormat=s.p.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
  Sitzhoehe=s.Sitz();Farben(s,!fischerin,out var ton);
  m.SetVertices(s.p);m.SetNormals(s.n);m.SetUVs(0,s.uv);m.SetUVs(2,s.art);m.colors32=ton;
  m.SetUVs(1,s.p.ConvertAll(v=>new V(-v.x,v.y,v.z)));
  m.bindposes=alt.bindposes;m.boneWeights=s.w.ToArray();
  m.subMeshCount=s.index.Length;
  for(int i=0;i<s.index.Length;i++)m.SetTriangles(s.index[i],i,false);
  m.bounds=alt.bounds;
  return m;
 }
 // Drei kleine, nahtlos wiederholte Pigment- und Reliefkarten. Je eine
 // für das gewobene Leinen, das narbige Leder und das gebundene Haar.
 static float Korn(int x,int y,int n){
  unchecked{
   uint v=(((uint)(x&(n-1))*92837111u)^((uint)(y&(n-1))*689287499u))^0xa341316cu;
   v^=v>>15;v*=0x2c1b3c6d;v^=v>>12;v*=0x297a2d39;v^=v>>15;
   return (v&65535u)*(1f/65535f);
  }
 }
 static float Wolke(float x,float y,int n){
  x*=n;y*=n;int a=FloorToInt(x),b=FloorToInt(y);
  float u=SmoothStep(0,1,x-a),v=SmoothStep(0,1,y-b);
  return Lerp(Lerp(Korn(a,b,n),Korn(a+1,b,n),u),Lerp(Korn(a,b+1,n),Korn(a+1,b+1,n),u),v);
 }
 void Weben(int art){
  const int N=256;
  var ton=new Color32[N*N];var relief=new Color32[N*N];var h=new float[N*N];
  for(int j=0;j<N;j++)for(int i=0;i<N;i++){
   float x=i/(float)N,y=j/(float)N;
   float grob=Wolke(x,y,8)-.5f,mittel=Wolke(x,y,32)-.5f,fein=Korn(i,j,N)-.5f;
   float licht;
   if(art==0){
    // Gedrehte Garne, alternierend an Kette und Schuss gehoben.
    float a=Sin(2*PI*(64*x+.16f*grob)),b=Sin(2*PI*(48*y+.23f*mittel));
    float drall=Sin(2*PI*(32*x+24*y));
    float garn=.31f*(a+b)+.23f*drall*(b-a);
    h[j*N+i]=.206f*garn+.081f*mittel+.113f*fein;
    licht=.80f+.155f*garn+.03f*grob+.06f*mittel+.10f*fein; // gleichmäßig gefärbt, nur das Garn schwankt
   }else if(art==1){
    float narbe=Wolke(x,y,64)-.5f;
    float kerbe=Max(0,1-Abs(Sin(2*PI*(3*x+31*y+.09f*mittel)))*6)*
       SmoothStep(0,1,(grob-.045f)*5);
    float abrieb=SmoothStep(0,1,(mittel+narbe*.55f-.2f)*3);
    h[j*N+i]=.16f*narbe+.13f*mittel+.105f*fein-.23f*kerbe;
    licht=.727f+.29f*grob+.23f*mittel+.20f*narbe+.14f*fein+.14f*abrieb+.18f*kerbe;
   }else{
    float f=x+.007f*Sin(4*PI*y)+.0023f*grob;
    float strich=.64f*Sin(2*PI*61*f)+.36f*Cos(2*PI*29*f);
    licht=.69f+.21f*strich+.14f*grob+.13f*fein;
    h[j*N+i]=.11f*strich+.067f*fein;
   }
   ton[j*N+i]=new Color(licht,licht,licht,1);
  }
  for(int j=0;j<N;j++)for(int i=0;i<N;i++){
   float X=h[j*N+((i-1)&255)]-h[j*N+((i+1)&255)];
   float Y=h[((j-1)&255)*N+i]-h[((j+1)&255)*N+i];
   V n=new V(X,Y,1f).normalized;
   relief[j*N+i]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
  }
  for(int j=0;j<2;j++){
   var t=stoffkarte[2*art+j]=new Texture2D(N,N,TextureFormat.RGBA32,true,true){
    name="Schmiedin · "+art+(j==0?" Pigment":" Relief"),wrapMode=TextureWrapMode.Repeat,
    filterMode=FilterMode.Trilinear,anisoLevel=3};
   t.SetPixels32(j==0?ton:relief);t.Apply(true,true);
  }
 }
 // Feste Flecken im Binderaum. Der Ruß folgt Stulpe, Ärmel und Latz
 // beim Beugen. Die Materialkanten bleiben stumpf und matt.
 static void Farben(Schnitt s,bool russig,out Color32[] farben){
  farben=new Color32[s.p.Count];
  // Tuch ist gleichmäßig gefärbt. Hell wird es nur, wo es scheuert (Saum, Faltenrücken), dunkel in den Tälern.
  var tuch=new bool[s.p.Count];var falte=new float[s.p.Count];
  {var anzahl=new int[s.p.Count];
   for(int f=0;f<s.index.Length;f++){if(!s.Tuch(f))continue;var l=s.index[f];
    for(int i=0;i<l.Count;i++){int a=l[i],b=l[i/3*3+(i+1)%3];var weg=s.p[b]-s.p[a];float d=Max(4e-6f,weg.sqrMagnitude);tuch[a]=tuch[b]=true;
     falte[a]+=2*V.Dot(s.n[a],weg)/d;falte[b]-=2*V.Dot(s.n[b],weg)/d;anzahl[a]++;anzahl[b]++;}}
   for(int i=0;i<falte.Length;i++)if(anzahl[i]>0)falte[i]=Clamp(falte[i]/anzahl[i],-300,300);
   for(int runde=0;runde<2;runde++){var sum=(float[])falte.Clone();var z=new int[falte.Length];
    for(int f=0;f<s.index.Length;f++){if(!s.Tuch(f))continue;var l=s.index[f];for(int i=0;i<l.Count;i++){int a=l[i],b=l[i/3*3+(i+1)%3];sum[a]+=falte[b];sum[b]+=falte[a];z[a]++;z[b]++;}}
    for(int i=0;i<falte.Length;i++)falte[i]=sum[i]/(1+z[i]);}}
  for(int i=0;i<s.p.Count;i++){
   V p=s.p[i];
   float x=Abs(p.x),y=p.y,z=p.z;
   bool hand=Abs(s.art[i].x-6)<.01f;
   float fleck=Wolke(.71f*p.x+.33f*z,.78f*y-.2f*z,16);
   float narbe=Wolke(.73f*p.x+.28f*z,.87f*y,64);
   float staub=SmoothStep(0,1,(.32f-y)*3.2f);
   float russ=SmoothStep(0,1,(fleck+.39f*narbe-.55f)*2.1f);
   float front=SmoothStep(0,1,(z-.02f)*10)*SmoothStep(0,1,(y-.49f)*6)*SmoothStep(0,1,(1.47f-y)*6);
   float aermel=SmoothStep(0,1,(x-.17f)*8)*SmoothStep(0,1,(1.48f-y)*8);
   float abrieb=.09f*narbe+.058f*Sin(121*p.y+5*p.z);
   float wert=Clamp(.91f+abrieb-.15f*russ*(.37f+Max(front,aermel))-.095f*staub,.47f,1);
   if(tuch[i]){
    float tal=SmoothStep(0,1,InverseLerp(12,110,falte[i])),grat=SmoothStep(0,1,InverseLerp(35,190,-falte[i]));
    wert=.93f-.13f*tal+.07f*grat-.095f*staub-(russig?.16f*russ*Max(front,aermel):0);
   }
   if(hand)wert*=.92f;
   farben[i]=new Color(wert,wert*(1-.045f*staub),wert*(1-.08f*staub),1);
   if(hand)s.uv[i]=new Vector2(3.51f*(p.x+.64f*p.z),3.51f*(p.y+.24f*p.z));
  }
 }
 Material Gewebe(int art,string name,float r,float g,float b,float rau,float hub){
  var m=new Material(Daten.Effekt("Kammer")){name="Schmiedin · "+name};
  m.SetTexture("_MainTex",stoffkarte[2*art]);m.SetTexture("_Bump",stoffkarte[2*art+1]);
  m.SetVector("_Dye",new Vector4(r,g,b,1));m.SetVector("_Maps",new Vector4(0,1,0,.75f));
  m.SetVector("_Param",new Vector4(0,rau,0,hub));m.SetVector("_Cloth",new Vector4(1,1,0,0));
  return m;
 }
 static Material Beschlag(string name,Color farbe,float metall,float glatt){
  var m=new Material(Daten.Effekt("Jagdmetall")){name="Schmiedin · "+name};
  m.SetFloat("_Stueck",1);m.SetColor("_Color",farbe);
  m.SetFloat("_Metallic",metall);m.SetFloat("_Glossiness",glatt);
  return m;
 }
 internal Schmiedin(Gastkopf gast,bool fischerin=false){
  k=gast;this.fischerin=fischerin;var mantel=k.hof.mantel;var licht=k.Gastlicht;
  alteAktualisierung=mantel.updateWhenOffscreen;
  alt=mantel.sharedMesh;maske=k.haut.sharedMesh;original=mantel.sharedMaterials;
  gesicht=Portraet(maske,k.person==null);
  try{
   gewand=Einkleiden();
   stoff=new Material[7];
   for(int i=0;i<3;i++)Weben(i);
   stoff[Hemd]=Gewebe(0,"Rauchblaues Leinen",.148f,.217f,.218f,.86f,.77f);
   stoff[Hose]=Gewebe(0,"Graphitwolle",.065f,.076f,.084f,.89f,.69f);
   stoff[Leder]=Gewebe(1,"Gebrauchtes Rindsleder",.191f,.082f,.039f,.73f,.98f);
   // Der alte schwarze Handschuh lief bis unter die Stulpe. Seine
   // Geometrie und Greifgewichte bleiben, das Leder geht am Saum durch.
   stoff[Haut]=stoff[Leder];
   stoff[Kante]=Gewebe(0,"Garn und gebundenes Tuch",.198f,.119f,.071f,.88f,.72f);
   stoff[Haar]=Gewebe(2,"Gebundenes Haar",.084f,.033f,.016f,.65f,.7f);
   if(fischerin){
    foreach(int i in new[]{Hemd,Hose,Leder,Haar})Daten.Entferne(stoff[i]);
    stoff[Hemd]=Gewebe(0,"Petrolfarbenes Leinen",.050f,.108f,.112f,.88f,.80f);
    stoff[Hose]=Gewebe(0,"Braune Wolle",.088f,.066f,.047f,.90f,.72f);
    stoff[Leder]=stoff[Haut]=Gewebe(1,"Gefettetes Stiefelleder",.072f,.043f,.026f,.62f,.9f);
    stoff[Haar]=Gewebe(0,"Gewachstes Ockertuch",.270f,.158f,.052f,.70f,.85f); // Kapuze und Schürze
   }
   stoff[Eisen]=Beschlag("Geschmiedete Nieten",new Color(.245f,.237f,.203f),.60f,.38f);
   // Der alte DXR-Eintrag hat ein Teilnetz. Vor dem Wechsel abmelden,
   // danach aus dem tatsächlichen neuen Schnitt alle Teilnetze anmelden.
   licht?.Vergiss(mantel.transform);licht?.Vergiss(k.haut.transform);
   // Gesichts- und Körpernetz sollen auch beim Kameraschnitt denselben
   // Aktualisierungspfad besitzen. Betrifft allein die Schmiedin.
   mantel.updateWhenOffscreen=true;
   mantel.sharedMesh=gewand;mantel.sharedMaterials=stoff;k.haut.sharedMesh=gesicht;
   licht?.Objekt(mantel,new Color(.148f,.084f,.052f),true);
   licht?.Objekt(k.haut,new Color(.393f,.184f,.115f),true);
   // Die Gastfrisur ist bei GastImSpiel schon gebunden. Nur ihre eigene
   // Haarinstanz austragen. Brauen und Wimpern weiterhin am Gesicht führen.
   // Mit eigenem Gesicht trägt sie die echte, zum Knoten gebundene Strähnenfrisur.
   if(k.haar!=null&&k.person!=null&&!fischerin)k.haar.Farbton(k.person.gestalt.Haarfarbe(Spielerin.HaarFarbe(0))*Gastkopf.Haardunkel,false);
   else if(k.haar!=null&&k.person==null){licht?.Fasern(k.haar,false);k.haar.Dispose();k.haar=null;}
   auge=licht?.Kamera;
   if(auge&&k.haar==null&&k.flaum!=null){
    flaum=new CommandBuffer{name="Schmiedin · Brauen und Wimpern"};
    auge.AddCommandBuffer(CameraEvent.BeforeForwardAlpha,flaum);Camera.onPreCull+=VorKamera;
   }
   Tick(0,0,0);
  }catch{Dispose();throw;}
 }
 void VorKamera(Camera cam){
  if(auge!=cam||flaum==null)return;
  flaum.Clear();var r=k.haut;
  if(!r||!r.enabled||!r.gameObject.activeInHierarchy||(cam.cullingMask&(1<<r.gameObject.layer))==0)return;
  float dist=V.Distance(cam.transform.position,k.hof.r.Kopf)/Max(.12f,k.hof.figur.lossyScale.y);
  k.flaum?.Zeichne(k.hof.r,flaum,2f*dist*Tan(cam.fieldOfView*Deg2Rad*.5f),1f);
 }
 // Bestehender Aufruf nach dem Posieren. Der Saum folgt den Gelenken,
 // der Materialpfad bleibt bei geänderter Beleuchtung synchron.
 internal void Tick(float dt,float arbeit,float lauf){
  bool wechsel=ray!=k.ray;ray=k.ray;
  if(!wechsel)return;
  for(int j=1;j<stoff.Length;j++){
   if(ray)stoff[j].EnableKeyword("ASCH_DXR");else stoff[j].DisableKeyword("ASCH_DXR");
  }
 }
 public void Dispose(){
  if(beendet)return;beendet=true;
  if(flaum!=null){
   Camera.onPreCull-=VorKamera;
   if(auge)auge.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha,flaum);
   flaum.Release();
  }
  var mantel=k.hof.mantel;
  if(mantel&&mantel.sharedMesh==gewand){
   k.Gastlicht?.Vergiss(mantel.transform);
   mantel.updateWhenOffscreen=alteAktualisierung;
   mantel.sharedMesh=alt;mantel.sharedMaterials=original;
  }
  if(k.haut&&k.haut.sharedMesh==gesicht){
   k.Gastlicht?.Vergiss(k.haut.transform);k.haut.sharedMesh=maske;
  }
  if(stoff!=null)for(int j=1;j<stoff.Length;j++)if(stoff[j])Daten.Entferne(stoff[j]);
  foreach(var t in stoffkarte)if(t)Daten.Entferne(t);
  if(gewand)Daten.Entferne(gewand);if(gesicht)Daten.Entferne(gesicht);
 }
}
}
