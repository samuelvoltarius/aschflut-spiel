using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Was den Umriss einer Person ändert. Reine Angabe, der Zuschnitt für den heutigen Männerkörper steht in Dorfkleid.
// Der neue Körper von figurenbau bringt eigene Teile mit und liest dieselben Angaben.
[Flags]public enum Umriss {Ohne=0,Weste=1,Kittel=2,WeiteHose=4,Umhang=8,Mantel=16,Lederschurz=32,OhneHalstuch=64}
// Zusätzliche Kleidungsteile über dem unveränderten Körper. Sie hängen an denselben Gelenken wie das Wams und tragen
// dessen Stoffe, deshalb folgen sie Bewegung, Körperform (Formfeld) und Webart ohne eigene Rechnung je Bild.
internal sealed class Dorfkleid:IDisposable {
 readonly List<GameObject> teile=new List<GameObject>();readonly List<Material> eigene=new List<Material>();readonly List<Renderer> aus=new List<Renderer>();
 static readonly Dictionary<(Mesh,Umriss),Mesh> netze=new Dictionary<(Mesh,Umriss),Mesh>();
 public Dorfkleid(Transform modell,Dorfperson p){
  SkinnedMeshRenderer wams=null;Material leder=null;
  foreach(var r in modell.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
   if(r.name=="Wams_Hose_Stiefel")wams=r;
   if(r.name=="Wickelkragen"&&(p.umriss&Umriss.OhneHalstuch)!=0&&r.enabled){r.enabled=false;aus.Add(r);}
   foreach(var m in r.sharedMaterials)if(m&&!leder&&m.name.Contains("Sattelleder"))leder=m;
  }
  if(!wams||!leder)return;Material tuch=null,hose=null;foreach(var m in wams.sharedMaterials)if(m){if(m.name.Contains("Wams"))tuch=m;if(m.name.Contains("Hose"))hose=m;}
  if(!tuch||!hose)return;
  Material Eigen(Material m,string name,Color c){var n=new Material(m){name="Falk · "+name};c=Dorfmann.Erdig(c);n.SetColor("_Farbe",c.linear);eigene.Add(n);return n;}
  foreach(Umriss u in new[]{Umriss.WeiteHose,Umriss.Kittel,Umriss.Weste,Umriss.Lederschurz,Umriss.Umhang,Umriss.Mantel}){
   if((p.umriss&u)==0)continue;
   if(!netze.TryGetValue((wams.sharedMesh,u),out var netz)||!netz){
    var uhr=System.Diagnostics.Stopwatch.StartNew();netz=new Zuschnitt(wams).Naehe(u);netze[(wams.sharedMesh,u)]=netz;
    if(Ablauf.Test)Ablauf.Log($"Dorfkleid {u}: {netz.vertexCount} Punkte, {netz.triangles.Length/3} Dreiecke in {uhr.ElapsedMilliseconds} ms");
   }
   var stoff=u==Umriss.WeiteHose?hose:u==Umriss.Kittel?tuch:u==Umriss.Weste?Eigen(leder,"Weste",p.leder*1.25f):u==Umriss.Lederschurz?Eigen(leder,"Lederschurz",p.leder*1.5f):Eigen(hose,"Umhang",p.umhang.a>0?p.umhang:p.stoff*.72f);
   var o=new GameObject("Dorfkleid_"+u);o.layer=wams.gameObject.layer;o.transform.SetParent(wams.transform.parent,false);o.transform.SetLocalPositionAndRotation(wams.transform.localPosition,wams.transform.localRotation);o.transform.localScale=wams.transform.localScale;
   var s=o.AddComponent<SkinnedMeshRenderer>();s.sharedMesh=netz;s.bones=wams.bones;s.rootBone=wams.rootBone;s.sharedMaterial=stoff;s.quality=SkinQuality.Bone4;s.updateWhenOffscreen=true;s.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;s.enabled=wams.enabled;
   teile.Add(o);
  }
 }
 public void Dispose(){
  foreach(var o in teile)if(o){o.SetActive(false);UnityEngine.Object.Destroy(o);}foreach(var m in eigene)if(m)UnityEngine.Object.Destroy(m);foreach(var r in aus)if(r)r.enabled=true;
  teile.Clear();eigene.Clear();aus.Clear();
 }
 // Schneidert in der Bindelage: Meter, y oben, z vorn, linke Seite bei -x.
 sealed class Zuschnitt {
  readonly Mesh quelle;readonly Vector3[] p,n;readonly BoneWeight[] w;readonly Dictionary<string,int> nr=new Dictionary<string,int>();
  readonly List<int> wamsPunkte=new List<int>(),beinPunkte=new List<int>();readonly int wamsTeil,hosenTeil;
  readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<BoneWeight> g=new List<BoneWeight>();readonly List<int> tri=new List<int>();
  const float Rumpfmitte=.005f;
  public Zuschnitt(SkinnedMeshRenderer r){
   quelle=r.sharedMesh;var a=quelle.vertices;var na=quelle.normals;w=quelle.boneWeights;var b=quelle.uv2;var c=quelle.uv3;p=new Vector3[a.Length];n=new Vector3[a.Length];
   for(int i=0;i<a.Length;i++){p[i]=new Vector3(a[i].x*100,a[i].z*100,-a[i].y*100);n[i]=new Vector3(na[i].x,na[i].z,-na[i].y);if((p[i]-new Vector3(b[i].x,b[i].y,c[i].x)).sqrMagnitude>1e-6f)throw new InvalidOperationException("Dorfkleid: andere Bindelage");}
   for(int i=0;i<r.bones.Length;i++)if(r.bones[i]&&!nr.ContainsKey(r.bones[i].name))nr.Add(r.bones[i].name,i);
   for(int i=0;i<r.sharedMaterials.Length;i++){string s=r.sharedMaterials[i]?r.sharedMaterials[i].name:"";if(s.Contains("Wams"))wamsTeil=i;if(s.Contains("Hose"))hosenTeil=i;}
   var schon=new HashSet<int>();foreach(int i in quelle.GetTriangles(wamsTeil))if(schon.Add(i))wamsPunkte.Add(i);
   schon.Clear();for(int s=0;s<quelle.subMeshCount;s++)if(s!=wamsTeil)foreach(int i in quelle.GetTriangles(s))if(schon.Add(i))beinPunkte.Add(i);
  }
  public Mesh Naehe(Umriss u){
   switch(u){
    case Umriss.Weste:Schale(.016f,Westenrand);Rock(1.085f,.875f,.016f,.012f,.22f,PI);break;
    case Umriss.Kittel:Rock(1.035f,.545f,.085f,.075f,-1,PI);break;
    case Umriss.WeiteHose:Hosenbein(-1);Hosenbein(1);break;
    case Umriss.Lederschurz:Schale(.024f,Latzrand);Rock(1.075f,.60f,.030f,.035f,-1,1.02f);break;
    case Umriss.Umhang:Behang(.93f,.05f);break;
    case Umriss.Mantel:Behang(.40f,.13f);break;
   }
   var m=new Mesh{name="Dorfkleid "+u,hideFlags=HideFlags.DontSave};
   if(v.Count>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   m.SetVertices(v.ConvertAll(q=>new Vector3(q.x*.01f,-q.z*.01f,q.y*.01f)));m.SetUVs(0,uv);m.SetUVs(1,v.ConvertAll(q=>new Vector2(q.x,q.y)));m.SetUVs(2,v.ConvertAll(q=>new Vector2(q.z,0)));
   m.SetTriangles(tri,0,false);m.bindposes=quelle.bindposes;m.boneWeights=g.ToArray();m.RecalculateNormals();m.RecalculateBounds();return m;
  }
  static float Weich(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
  int Punkt(Vector3 q,BoneWeight b,float x=0,float y=0){v.Add(q);g.Add(b);uv.Add(new Vector2(x,y));return v.Count-1;}
  // ---- Gewichte ----
  readonly Dictionary<int,float> summe=new Dictionary<int,float>();
  void Dazu(int k,float x){if(x<=0)return;summe.TryGetValue(k,out float s);summe[k]=s+x;}
  void Dazu(BoneWeight b,float x){Dazu(b.boneIndex0,b.weight0*x);Dazu(b.boneIndex1,b.weight1*x);Dazu(b.boneIndex2,b.weight2*x);Dazu(b.boneIndex3,b.weight3*x);}
  BoneWeight Fertig(){
   var l=new List<KeyValuePair<int,float>>(summe);summe.Clear();l.Sort((a,b)=>b.Value!=a.Value?b.Value.CompareTo(a.Value):a.Key.CompareTo(b.Key));float s=0;for(int i=0;i<4&&i<l.Count;i++)s+=l[i].Value;
   var r=new BoneWeight();if(l.Count>0){r.boneIndex0=l[0].Key;r.weight0=l[0].Value/s;}if(l.Count>1){r.boneIndex1=l[1].Key;r.weight1=l[1].Value/s;}if(l.Count>2){r.boneIndex2=l[2].Key;r.weight2=l[2].Value/s;}if(l.Count>3){r.boneIndex3=l[3].Key;r.weight3=l[3].Value/s;}return r;
  }
  // Vom Körper darunter übernommen: die sechs nächsten Punkte, nahe zählen mehr.
  BoneWeight Haut(Vector3 q,List<int> von,Func<Vector3,bool> gilt=null){
   var na=new int[6];var d=new float[6];for(int i=0;i<6;i++){na[i]=-1;d[i]=1e9f;}
   foreach(int i in von){if(gilt!=null&&!gilt(p[i]))continue;float e=(p[i]-q).sqrMagnitude;if(e>=d[5])continue;int k=5;while(k>0&&d[k-1]>e){d[k]=d[k-1];na[k]=na[k-1];k--;}d[k]=e;na[k]=i;}
   for(int i=0;i<6;i++)if(na[i]>=0)Dazu(w[na[i]],1/(d[i]+.0004f));return Fertig();
  }
  // Rockteile: oben wie der Rumpf, nach unten folgt jede Seite ihrem Oberschenkel.
  BoneWeight Rockhaut(Vector3 q,float halt){
   float s=halt*Weich(1.03f,.74f,q.y),t=SmoothStep(0,1,.5f+q.x*3.6f);var b=Haut(new Vector3(q.x,Max(q.y,1.03f),q.z),wamsPunkte,x=>Abs(x.x)<.22f);
   Dazu(b,1-s);Dazu(nr["thigh_l"],s*(1-t));Dazu(nr["thigh_r"],s*t);return Fertig();
  }
  // ---- Flächen ----
  // Netzbahn aus Reihen; zu: der Ring schließt sich. Unten ein eingeschlagener Saum, sonst wirkt der Stoff wie Papier.
  void Bahn(int spalten,int reihen,bool zu,Func<float,float,Vector3> ort,Func<Vector3,BoneWeight> gewicht,bool umkehren=false){
   int start=v.Count,breit=zu?spalten:spalten+1;
   for(int j=0;j<=reihen+2;j++)for(int i=0;i<breit;i++){
    float a=i/(float)spalten,b=Min(1,j/(float)reihen);var q=ort(a,b);
    if(j>reihen){var ein=new Vector3(-q.x,0,-(q.z-Rumpfmitte)).normalized;q+=ein*.006f+Vector3.up*(j==reihen+1?-.002f:.028f);}
    Punkt(q,j>reihen?g[start+reihen*breit+i]:gewicht(q),a,b);
    if(j==0||!zu&&i==spalten)continue;int o=start+(j-1)*breit,k=(i+1)%breit;
    Viereck(o+i,o+k,o+breit+k,o+breit+i,umkehren);
   }
  }
  void Viereck(int a,int b,int c,int d,bool um){if(um){(b,d)=(d,b);}tri.Add(a);tri.Add(c);tri.Add(b);tri.Add(a);tri.Add(d);tri.Add(c);}
  // Rock, Schoß oder Schurz um die Hüfte. offen: halbe Breite des Spalts vorn in rad (-1 geschlossen). bogen: halbe Breite der Bahn von vorn aus.
  void Rock(float oben,float unten,float weit,float falten,float offen,float bogen){
   bool zu=offen<0&&bogen>=PI;
   Vector3 Ort(float a,float t){
    float y=Lerp(oben,unten,t),w=zu?2*PI*a:bogen<PI?Lerp(-bogen,bogen,a):Lerp(offen,2*PI-offen,a),s=Sin(w),c=Cos(w),f=Weich(oben,oben-.16f,y);
    // Etwas eckiger als eine Ellipse, damit die Hüftknochen Platz haben.
    float e=1/Pow(Pow(Abs(s),2.4f)+Pow(Abs(c),2.4f),1/2.4f);float x=.222f+weit*t+.016f*f,vor=.176f+.75f*weit*t+.014f*f,hin=.150f+.75f*weit*t+.050f*f; // hinten mehr Luft: Das Wams bewegt sich dort beim Stehen und Gehen bis 2 cm gegen den Rock
    float falte=falten*f*(.30f+.70f*t)*(.55f*Sin(w*11+.7f+1.3f*t)+.30f*Sin(w*17+2.1f)+.25f*Sin(w*5+.4f+.8f*t));
    return new Vector3(s*e*x+s*falte,y-.006f*Sin(w*3+1)*t,Rumpfmitte+c*e*(c>0?vor:hin)+c*falte);
   }
   Bahn(zu?96:bogen<PI?40:84,Max(6,RoundToInt((oben-unten)/.032f)),zu,Ort,q=>Rockhaut(q,.94f));
  }
  // Umhang und Mantel: von der Halsbeuge über die Schultern, dann frei nach unten. Unten schmaler, damit die Arme davor frei bleiben.
  void Behang(float unten,float weit){
   var y=new[]{1.548f,1.520f,1.478f,1.395f,Lerp(1.395f,unten,.33f),Lerp(1.395f,unten,.66f),unten};
   var x=new[]{.096f,.150f,.238f,.287f,.300f+.2f*weit,.306f+.55f*weit,.310f+weit};
   var hin=new[]{.088f,.108f,.128f,.150f,.158f+.25f*weit,.166f+.6f*weit,.176f+weit};
   var bis=new[]{2.35f,2.15f,1.86f,1.55f,1.30f,1.22f,1.20f};
   float Kurve(float[] k,float t){float f=t*6;int i=Min(5,FloorToInt(f));f-=i;float a=k[Max(0,i-1)],b=k[i],c=k[i+1],d=k[Min(6,i+2)];return b+.5f*f*(c-a+f*(2*a-5*b+4*c-d+f*(3*(b-c)+d-a)));}
   Vector3 Ort(float a,float t){
    float w=Lerp(-1,1,a)*Kurve(bis,t),s=Sin(w),c=Cos(w),f=Weich(.42f,1,t);float falte=f*(.016f+.10f*weit)*(.6f*Sin(w*9+.5f)+.4f*Sin(w*14+1.7f+t));
    return new Vector3(s*(Kurve(x,t)+falte),Kurve(y,t)-.010f*f*Cos(w*4),Rumpfmitte-.012f-c*((c>0?Kurve(hin,t):.080f+.055f*Weich(0,.4f,t))+falte));
   }
   BoneWeight Haengt(Vector3 q){
    float s=Weich(1.44f,1.30f,q.y),tief=Weich(1.30f,.98f,q.y),bein=.55f*Weich(.92f,.50f,q.y),t=SmoothStep(0,1,.5f+q.x*3);
    if(s<1)Dazu(Haut(q,wamsPunkte,k=>k.y>1.33f&&Abs(k.x)<.27f),1-s);
    Dazu(nr["spine_03"],s*(1-tief));Dazu(nr["spine_01"],s*tief*(1-bein)*.45f);Dazu(nr["pelvis"],s*tief*(1-bein)*.55f);Dazu(nr["thigh_l"],s*tief*bein*(1-t));Dazu(nr["thigh_r"],s*tief*bein*t);return Fertig();
   }
   Bahn(72,unten<.7f?40:26,false,Ort,Haengt,true);
  }
  // Weites Hosenbein, über dem Stiefelschaft gebauscht. Der Verlauf des Beins wird am Körper gemessen.
  void Hosenbein(int seite){
   const int Reihen=30,Spalten=36;var mx=new float[Reihen+1];var mz=new float[Reihen+1];var rx=new float[Reihen+1];var rz=new float[Reihen+1];
   for(int j=0;j<=Reihen;j++){
    float y=Lerp(.985f,.372f,j/(float)Reihen),x0=1e9f,x1=-1e9f,z0=1e9f,z1=-1e9f;
    foreach(int i in beinPunkte){var q=p[i];if(q.x*seite<-.001f||Abs(q.y-y)>.045f)continue;x0=Min(x0,q.x*seite);x1=Max(x1,q.x*seite);z0=Min(z0,q.z);z1=Max(z1,q.z);}
    mx[j]=.5f*(x0+x1);mz[j]=.5f*(z0+z1);rx[j]=.5f*(x1-x0);rz[j]=.5f*(z1-z0);
   }
   float Glatt(float[] a,float t){float s=0,k=0;for(int j=0;j<=Reihen;j++){float d=(j-t*Reihen)/1.7f,e=Exp(-d*d);s+=a[j]*e;k+=e;}return s/k;}
   Vector3 Ort(float a,float t){
    float y=Lerp(.985f,.372f,t),w=2*PI*a,s=Sin(w),c=Cos(w);float bausch=.010f+.040f*Weich(.97f,.66f,y)+.014f*Weich(.62f,.45f,y);bausch*=Weich(.374f,.425f,y);bausch+=.004f;
    float falte=Weich(.95f,.75f,y)*Weich(.372f,.44f,y)*(.0065f*Sin(5*w+.9f+3*t)+.0045f*Sin(9*w+2.2f*seite)+.004f*Sin(26*t+2*w)*Weich(.70f,.45f,y));
    float x=Glatt(mx,t)+s*(Glatt(rx,t)+bausch+falte);x=Max(x,.004f);return new Vector3(x*seite,y,Glatt(mz,t)+c*(Glatt(rz,t)+bausch+falte));
   }
   Bahn(Spalten,Reihen,true,Ort,q=>Haut(q,beinPunkte,k=>k.x*seite>-.001f),seite<0);
  }
  // ---- Schalen: Ausschnitt des Wamses, nach außen gerückt ----
  static float Westenrand(Vector3 q){
   float arm=Lerp(.262f,.182f,Weich(1.22f,1.40f,q.y))-Abs(q.x),hals=1.532f-q.y,vorn=q.z>.0f?Abs(q.x)-(.040f+.062f*Weich(1.24f,1.50f,q.y)):1,unten=q.y-1.055f;
   return Min(Min(arm,hals),Min(vorn,unten));
  }
  static float Latzrand(Vector3 q)=>q.z<.03f?-1:Min(.118f+.05f*Weich(1.20f,1.06f,q.y)-Abs(q.x),Min(1.352f-q.y,q.y-1.045f));
  void Schale(float dick,Func<Vector3,float> rand){
   // Gleiche Orte zusammenlegen, sonst reißt die Fläche an den Kanten der Vorlage auf.
   var eins=new Dictionary<Vector3Int,int>();var ort=new List<Vector3>();var weg=new List<Vector3>();var haut=new List<BoneWeight>();var zu=new Dictionary<int,int>();
   foreach(int i in wamsPunkte){var k=Vector3Int.RoundToInt(p[i]*20000);if(!eins.TryGetValue(k,out int j)){j=ort.Count;eins.Add(k,j);ort.Add(p[i]);weg.Add(Vector3.zero);haut.Add(w[i]);}weg[j]+=n[i];zu[i]=j;}
   for(int i=0;i<weg.Count;i++)weg[i]=weg[i].normalized;
   var d=new List<int>();foreach(int i in quelle.GetTriangles(wamsTeil))d.Add(zu[i]);
   BoneWeight Mitte(BoneWeight a,BoneWeight b,float t){Dazu(a,1-t);Dazu(b,t);return Fertig();}
   int Neu(int a,int b,float t){ort.Add(Vector3.Lerp(ort[a],ort[b],t));weg.Add(Vector3.Lerp(weg[a],weg[b],t).normalized);haut.Add(Mitte(haut[a],haut[b],t));return ort.Count-1;}
   for(int runde=0;runde<2;runde++){var kante=new Dictionary<(int,int),int>();var f=new List<int>();int M(int a,int b){var k=(Min(a,b),Max(a,b));if(!kante.TryGetValue(k,out int m))kante[k]=m=Neu(k.Item1,k.Item2,.5f);return m;}
    for(int i=0;i<d.Count;i+=3){int a=d[i],b=d[i+1],c=d[i+2];if(rand(ort[a])<-.09f&&rand(ort[b])<-.09f&&rand(ort[c])<-.09f)continue;int ab=M(a,b),bc=M(b,c),ca=M(c,a);f.AddRange(new[]{a,ab,ca,ab,b,bc,ca,bc,c,ab,bc,ca});}d=f;}
   // Am Rand sauber abschneiden, Schnittpunkte je Kante nur einmal.
   var schnitt=new Dictionary<(int,int),int>();var fertig=new List<int>();var wert=ort.ConvertAll(q=>rand(q));
   int Schnitt(int a,int b){var k=(Min(a,b),Max(a,b));if(!schnitt.TryGetValue(k,out int m)){float x=wert[k.Item1],y=wert[k.Item2];schnitt[k]=m=Neu(k.Item1,k.Item2,x/(x-y));wert.Add(0);}return m;}
   for(int i=0;i<d.Count;i+=3){var ein=new List<int>(4);for(int k=0;k<3;k++){int a=d[i+k],b=d[i+(k+1)%3];if(wert[a]>=0)ein.Add(a);if(wert[a]>=0!=(wert[b]>=0))ein.Add(Schnitt(a,b));}for(int k=2;k<ein.Count;k++){fertig.Add(ein[0]);fertig.Add(ein[k-1]);fertig.Add(ein[k]);}}
   var nummer=new Dictionary<int,int>();int Aussen(int i){if(!nummer.TryGetValue(i,out int k))nummer[i]=k=Punkt(ort[i]+weg[i]*dick,haut[i]);return k;}
   var offen=new HashSet<(int,int)>();for(int i=0;i<fertig.Count;i+=3)for(int k=0;k<3;k++){int a=fertig[i+k],b=fertig[i+(k+1)%3];if(!offen.Remove((b,a)))offen.Add((a,b));}
   foreach(int i in fertig)tri.Add(Aussen(i));
   var innen=new Dictionary<int,int>();int Innen(int i){if(!innen.TryGetValue(i,out int k))innen[i]=k=Punkt(ort[i]+weg[i]*dick*.35f,haut[i]);return k;}
   foreach(var (a,b) in offen){int c=Punkt(ort[a]+weg[a]*dick,haut[a]),e=Punkt(ort[b]+weg[b]*dick,haut[b]);tri.Add(c);tri.Add(Innen(a));tri.Add(e);tri.Add(e);tri.Add(Innen(a));tri.Add(Innen(b));}
  }
 }
}
}
