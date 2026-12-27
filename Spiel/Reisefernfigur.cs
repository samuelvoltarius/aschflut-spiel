using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Leichte optische Fernfigur für Mitspieler und Bewohner (nicht Gegner): Ersatz des Kapselmodells aus Netzbild.cs.
// Rein optisch: kein Collider, keine Mechanik, nur Kinder des übergebenen Elternobjekts. Lokal +Z = Gesicht, Fußpunkt y=0.
// Alle Meshes entstehen einmal prozedural im Konstruktor (Rohre entlang von Pfaden mit Normalen); Tick bewegt nur Gelenke.
public sealed class Reisefernfigur : IDisposable {
 const int Haut=0,Haar=1,Stoff=2,Besatz=3,Leder=4,Metall=5,Dunkel=6,Band=7,Hose=8,Stoffe=9;
 const int MaxDreiecke=5000,MaxRenderer=14;
 const float Gangzeit=2.166667f,SchlagDauer=.7f,Ober=.44f,Unter=.38f,Sohle=.08f,HuefteY=-.02f,Ruhehoehe=.92f,Grad=Mathf.Rad2Deg;
 // Gelenkkanäle (Radiant): Beine/Knie vorwärts positiv, Rumpf Neigung vorwärts positiv, Arme vorwärts/abgespreizt positiv.
 const int TR=0,TL=1,KR=2,KL=3,SP=4,SY=5,SZ=6,HY=7,HZ=8,SW=9,KP=10,KY=11,RF=12,RB=13,RE=14,LF=15,LB=16,LE=17,WP=18,WY=19,WZ=20,Kanaele=21;

 struct Ring { public Vector3 p; public float a,b; }
 static Ring R(float x,float y,float z,float a,float b){ Ring r; r.p=new Vector3(x,y,z); r.a=a; r.b=b; return r; }
 static float Zahl(float x)=>float.IsNaN(x)||float.IsInfinity(x)?0:x;
 static float Kurve(float u,float a,float b){ float t=Mathf.Clamp01((u-a)/(b-a)); return t*t*(3-2*t); }

 // Sammelt Vertices und Dreiecke je Stoff; sx<0 spiegelt in X (Wicklung wird mitgedreht).
 sealed class Gitter {
  readonly List<Vector3> v=new List<Vector3>(512);
  readonly List<int>[] t=new List<int>[Stoffe];
  public float sx=1; public int dreiecke;
  public Gitter(){ for(int i=0;i<Stoffe;i++)t[i]=new List<int>(192); }
  int Punkt(Vector3 q){ if(sx<0)q.x=-q.x; v.Add(q); return v.Count-1; }
  void Dreieck(int sub,int a,int b,int c){ if(sx<0){ int h=b; b=c; c=h; } var l=t[sub]; l.Add(a); l.Add(b); l.Add(c); dreiecke++; }
  // Rohr mit elliptischem Querschnitt (a entlang seite, b senkrecht) entlang der Ringmitten.
  public void Rohr(int sub,int seg,Vector3 seite,bool kappen,params Ring[] r){
   int n=r.Length; if(n<2)return;
   var start=new int[n]; Vector3 T=Vector3.up;
   for(int i=0;i<n;i++){
    Vector3 d=i==0?r[1].p-r[0].p:i==n-1?r[i].p-r[i-1].p:r[i+1].p-r[i-1].p;
    if(d.sqrMagnitude>1e-10f)T=d.normalized;
    Vector3 s=seite-T*Vector3.Dot(seite,T);
    if(s.sqrMagnitude<1e-6f)s=Vector3.Cross(T,Mathf.Abs(T.y)<.9f?Vector3.up:Vector3.right);
    s.Normalize(); Vector3 u=Vector3.Cross(T,s);
    start[i]=v.Count;
    for(int k=0;k<seg;k++){ float w=2*Mathf.PI*k/seg; Punkt(r[i].p+s*(Mathf.Cos(w)*r[i].a)+u*(Mathf.Sin(w)*r[i].b)); }
   }
   for(int i=0;i<n-1;i++)for(int k=0;k<seg;k++){
    int k2=(k+1)%seg,a=start[i]+k,b=start[i]+k2,c=start[i+1]+k,d=start[i+1]+k2;
    Dreieck(sub,a,b,c); Dreieck(sub,b,d,c);
   }
   if(kappen){
    int c0=Punkt(r[0].p),c1=Punkt(r[n-1].p),e=start[n-1];
    for(int k=0;k<seg;k++){ int k2=(k+1)%seg; Dreieck(sub,c0,start[0]+k2,start[0]+k); Dreieck(sub,c1,e+k,e+k2); }
   }
  }
  public void Kugel(int sub,float x,float y,float z,float rx,float ry,float rz,int seg,int ringe){
   var r=new Ring[ringe];
   for(int i=0;i<ringe;i++){ float w=Mathf.PI*(i+.5f)/ringe; r[i]=R(x,y-ry*Mathf.Cos(w),z,rx*Mathf.Sin(w),rz*Mathf.Sin(w)); }
   Rohr(sub,seg,Vector3.right,true,r);
  }
  public Mesh Bauen(string name,out int[] stoffe){
   var benutzt=new List<int>();
   for(int i=0;i<Stoffe;i++)if(t[i].Count>0)benutzt.Add(i);
   var m=new Mesh{name=name};
   m.SetVertices(v); m.subMeshCount=benutzt.Count;
   for(int i=0;i<benutzt.Count;i++)m.SetTriangles(t[benutzt[i]],i);
   m.RecalculateNormals(); m.RecalculateBounds();
   stoffe=benutzt.ToArray(); return m;
  }
 }

 sealed class Teil { public Transform t; public MeshRenderer r; public Mesh m; }

 // Schnitt und Gangcharakter je Rolle (0 Magie, 1 Bogen, 2 Krieger, 3 Bewohner).
 sealed class Profil {
  public int rolle,beruf,waffe,aermel,haar,kopf; public bool frau,platte,robe,pack,satz;
  public float skala=1,schulter,brust,taille,hueft,tiefe,kragen=.62f;
  public float schritt,knie,hDreh,sDreh,schwanken,neigung,rollen,armR,armL,abd,ruheRF,ruheRE,ruheLF,ruheLE,wRuhe;
  public float saumL,saumFlare;
 }

 static readonly Color[] Serienfarbe={new Color(.78f,.30f,.10f),new Color(.42f,.54f,.66f),new Color(.36f,.44f,.20f)};
 static readonly Color[] Hauttoene={new Color(.86f,.69f,.56f),new Color(.72f,.52f,.38f),new Color(.48f,.33f,.24f)};
 static readonly Color[] Haarfarben={new Color(.12f,.09f,.07f),new Color(.32f,.20f,.10f),new Color(.62f,.46f,.22f),new Color(.58f,.57f,.55f)};

 readonly Profil p;
 readonly float[] k=new float[Kanaele];
 readonly Material[] mat=new Material[Stoffe];
 readonly List<Teil> teile=new List<Teil>(MaxRenderer);
 readonly Transform[] th=new Transform[2],sh=new Transform[2],ua=new Transform[2],fa=new Transform[2],greif=new Transform[2];
 readonly Teil[] tOber=new Teil[2],tUnter=new Teil[2],tArm=new Teil[2],tFore=new Teil[2];
 Ring[] rumpf;
 Transform root,hips,spine,head;
 Teil tTorso,tKopf,tSaum,tZub,tWaffe,tSchild,tPfeil;
 float gehG,bauG,spann; bool lebt;

 public Reisefernfigur(Transform eltern,NetzFigur n,Material stoff,Material metall){
  if(eltern==null)throw new ArgumentNullException("eltern");
  if(n==null)throw new ArgumentNullException("n");
  if(stoff==null)throw new ArgumentNullException("stoff");
  if(metall==null)throw new ArgumentNullException("metall");
  if(n.art=="gegner")throw new ArgumentException("Gegner nutzen die Fernfigur nicht.","n");
  p=Nehmen(n);
  try{ Aufbauen(eltern,n,stoff,metall); lebt=true; Tick("",0,0,0,0); }
  catch{ lebt=true; Dispose(); throw; }
 }

 static Profil Nehmen(NetzFigur n){
  var p=new Profil();
  int id=n.id&0x7fffffff;
  p.frau=n.form=="w"; p.satz=n.satz!=null&&n.satz.Length==3;
  p.platte=n.zeug=="platte"; p.robe=n.zeug=="robe"; p.pack=n.zeug=="reise"||n.zeug=="leder";
  int w=n.waffe=="stab"?0:n.waffe=="bogen"?1:n.waffe=="klinge"?2:3;
  if(n.art=="bewohner"){
   p.rolle=3; p.beruf=n.rolle=="mueller"?1:n.rolle=="baecker"?2:n.rolle=="fischer"?3:n.rolle=="schmied"?4:0;
  } else p.rolle=n.rolle=="magie"?0:n.rolle=="bogen"?1:n.rolle=="krieger"?2:w==0?0:w==1?1:2;
  p.waffe=w;
  switch(p.rolle){
   case 0:
    p.skala=1.01f; p.schulter=.168f; p.brust=.160f; p.taille=.130f; p.hueft=.165f; p.tiefe=.112f; p.kragen=.645f;
    p.schritt=.30f; p.knie=.75f; p.hDreh=.05f; p.sDreh=.07f; p.schwanken=.018f; p.neigung=.02f; p.rollen=.03f; p.abd=.07f;
    p.aermel=1; p.saumL=.86f; p.saumFlare=.75f; p.haar=p.frau?1:2; p.kopf=0; break;
   case 1:
    p.skala=1f; p.schulter=.180f; p.brust=.172f; p.taille=.140f; p.hueft=.160f; p.tiefe=.118f;
    p.schritt=.46f; p.knie=.95f; p.hDreh=.06f; p.sDreh=.10f; p.schwanken=.02f; p.neigung=.05f; p.rollen=.03f; p.abd=.08f;
    p.aermel=0; p.saumL=.30f; p.saumFlare=.22f; p.haar=3; p.kopf=0; break;
   case 2:
    p.skala=1.02f; p.schulter=.215f; p.brust=.205f; p.taille=.170f; p.hueft=.178f; p.tiefe=.140f;
    p.schritt=.38f; p.knie=.80f; p.hDreh=.07f; p.sDreh=.10f; p.schwanken=.035f; p.neigung=.07f; p.rollen=.045f; p.abd=.17f;
    p.aermel=2; p.saumL=.47f; p.saumFlare=.20f; p.haar=p.frau?3:0; p.kopf=p.platte?1:0; break;
   default:
    p.skala=.99f; p.schulter=.180f; p.brust=.172f; p.taille=.150f; p.hueft=.168f; p.tiefe=.120f;
    p.schritt=.42f; p.knie=.85f; p.hDreh=.06f; p.sDreh=.09f; p.schwanken=.022f; p.neigung=.03f; p.rollen=.03f; p.abd=.09f;
    p.aermel=0;
    p.saumL=p.beruf==0?.34f:p.beruf==1?.40f:p.beruf==2?.62f:p.beruf==3?.56f:.52f;
    p.saumFlare=p.beruf==0?.15f:p.beruf==1?.18f:p.beruf==3?.22f:p.beruf==2?.20f:.18f;
    p.kopf=p.beruf==0?5:p.beruf==1?6:p.beruf==2?2:p.beruf==3?4:0;
    p.haar=p.frau?(id%2==0?4:3):(id%5==0?5:0);
    if(p.beruf==4)p.schulter*=1.07f;
    break;
  }
  if(p.haar==5&&p.kopf==0)p.kopf=6;
  if(p.robe&&p.rolle!=0){ p.saumL=.80f; p.saumFlare=.55f; }
  if(p.frau){ p.skala*=.955f; p.schulter*=.90f; p.taille*=.90f; p.hueft*=1.05f; p.brust*=.97f; }
  // Ruhehaltung der Arme richtet sich nach der getragenen Waffe (Bogen links, sonst rechts).
  p.ruheRF=.05f; p.ruheRE=.18f; p.ruheLF=.05f; p.ruheLE=.18f; p.armR=.36f; p.armL=.36f; p.wRuhe=0;
  if(p.rolle==3){ p.ruheRF=.30f; p.ruheRE=.90f; p.armR=.12f; p.wRuhe=.40f; }
  else if(w==0){ p.ruheRF=.30f; p.ruheRE=.85f; p.armR=.08f; p.wRuhe=.05f; p.ruheLF=.08f; p.ruheLE=.25f; p.armL=.28f; }
  else if(w==1){ p.ruheLF=.50f; p.ruheLE=.75f; p.armL=.06f; p.wRuhe=0; }
  else if(w==2){ p.ruheRF=.25f; p.ruheRE=.90f; p.armR=.12f; p.wRuhe=.55f; p.ruheLF=.10f; p.ruheLE=.50f; p.armL=.22f; }
  return p;
 }

 static int Serie(string id){
  if(string.IsNullOrEmpty(id))return -1;
  return id.StartsWith("glut.",StringComparison.Ordinal)?0:id.StartsWith("nebel.",StringComparison.Ordinal)?1:id.StartsWith("hirsch.",StringComparison.Ordinal)?2:-1;
 }

 static Material Variante(Material vorlage,string name,Color c,float metallisch,float glatt){
  var m=new Material(vorlage){name="Reisefernfigur · "+name,color=c};
  if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallisch);
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",glatt);
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",glatt);
  return m;
 }

 void Farben(NetzFigur n,Material stoff,Material metall){
  int id=n.id&0x7fffffff;
  Color s,b,l,band;
  switch(p.rolle){
   case 0: s=new Color(.20f,.23f,.46f); b=new Color(.78f,.64f,.30f); l=new Color(.28f,.20f,.15f); band=new Color(.45f,.72f,.90f); break;
   case 1: s=new Color(.26f,.36f,.22f); b=new Color(.62f,.52f,.32f); l=new Color(.36f,.25f,.15f); band=new Color(.55f,.42f,.22f); break;
   case 2: s=new Color(.45f,.17f,.14f); b=new Color(.70f,.58f,.28f); l=new Color(.22f,.16f,.12f); band=new Color(.60f,.15f,.12f); break;
   default:
    l=new Color(.30f,.21f,.14f); band=new Color(.80f,.70f,.40f);
    switch(p.beruf){
     case 1: s=new Color(.70f,.66f,.58f); b=new Color(.45f,.40f,.34f); break;
     case 2: s=new Color(.52f,.40f,.30f); b=new Color(.88f,.86f,.80f); break;
     case 3: s=new Color(.22f,.35f,.40f); b=new Color(.80f,.70f,.25f); break;
     case 4: s=new Color(.36f,.33f,.31f); b=new Color(.30f,.20f,.14f); break;
     default: s=new Color(.55f,.47f,.32f); b=new Color(.35f,.28f,.20f); break;
    }
    break;
  }
  if(p.satz){
   int a0=Serie(n.satz[0]),a1=Serie(n.satz[1]),a2=Serie(n.satz[2]);
   if(a0>=0)band=Serienfarbe[a0];
   if(a1>=0)b=Color.Lerp(b,Serienfarbe[a1],.7f);
   if(a2>=0)l=Color.Lerp(l,Serienfarbe[a2],.5f);
  }
  mat[Haut]=Variante(stoff,"Haut",Hauttoene[id%3],0,.2f);
  mat[Haar]=Variante(stoff,"Haar",Haarfarben[(id/3)%4],0,.35f);
  mat[Stoff]=Variante(stoff,"Stoff",s,0,.08f);
  mat[Besatz]=Variante(stoff,"Besatz",b,0,.15f);
  mat[Leder]=Variante(stoff,"Leder",l,0,.28f);
  mat[Metall]=Variante(metall,"Metall",new Color(.62f,.64f,.66f),.7f,.55f);
  mat[Dunkel]=Variante(stoff,"Dunkel",new Color(.17f,.12f,.08f),0,.2f);
  mat[Band]=Variante(stoff,"Band",band,0,.3f);
  mat[Hose]=Variante(stoff,"Hose",Color.Lerp(s,new Color(.1f,.09f,.08f),p.rolle==1?.25f:.45f),0,.08f);
 }

 // ---------------------------------------------------------------- Aufbau
 static Transform Knochen(string name,Transform eltern,float x,float y,float z){
  var o=new GameObject(name); var t=o.transform;
  t.SetParent(eltern,false); t.localPosition=new Vector3(x,y,z); return t;
 }

 Teil Zeichnen(Transform t,Gitter g,string name){
  int[] sub; var m=g.Bauen(name,out sub);
  var teil=new Teil{t=t,m=m};
  teile.Add(teil);
  t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
  var r=t.gameObject.AddComponent<MeshRenderer>();
  var arr=new Material[sub.Length];
  for(int i=0;i<sub.Length;i++)arr[i]=mat[sub[i]];
  r.sharedMaterials=arr;
  r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows=false;
  teil.r=r; return teil;
 }

 void Aufbauen(Transform eltern,NetzFigur n,Material stoff,Material metall){
  Farben(n,stoff,metall);
  root=new GameObject("Reisefernfigur").transform;
  root.SetParent(eltern,false); root.localScale=Vector3.one*p.skala;
  hips=Knochen("Hüfte",root,0,Ruhehoehe,0);
  spine=Knochen("Brust",hips,0,0,0);
  float sj=p.schulter*.97f,hx=p.hueft*.52f;
  head=Knochen("Kopf",spine,0,.64f,0);
  rumpf=RumpfRinge();
  var g=new Gitter(); Rumpf(g); tTorso=Zeichnen(spine,g,"Rumpf");
  g=new Gitter(); Kopf(g); tKopf=Zeichnen(head,g,"Kopf");
  for(int s=0;s<2;s++){
   float sg=s==0?1:-1;
   ua[s]=Knochen(s==0?"Oberarm R":"Oberarm L",spine,sg*sj,.52f,0);
   fa[s]=Knochen(s==0?"Unterarm R":"Unterarm L",ua[s],0,-.29f,0);
   greif[s]=Knochen(s==0?"Griff R":"Griff L",fa[s],0,-.33f,.02f);
   th[s]=Knochen(s==0?"Oberschenkel R":"Oberschenkel L",hips,sg*hx,HuefteY,0);
   sh[s]=Knochen(s==0?"Unterschenkel R":"Unterschenkel L",th[s],0,-Ober,0);
   g=new Gitter(); g.sx=sg; Oberarm(g); tArm[s]=Zeichnen(ua[s],g,"Oberarm");
   g=new Gitter(); g.sx=sg; Unterarm(g); tFore[s]=Zeichnen(fa[s],g,"Unterarm");
   g=new Gitter(); g.sx=sg; Oberschenkel(g); tOber[s]=Zeichnen(th[s],g,"Oberschenkel");
   g=new Gitter(); g.sx=sg; Unterschenkel(g); tUnter[s]=Zeichnen(sh[s],g,"Unterschenkel");
  }
  var hem=Knochen("Saum",hips,0,0,0);
  g=new Gitter(); Saum(g); tSaum=Zeichnen(hem,g,"Saum");
  g=new Gitter(); Zubehoer(g);
  if(g.dreiecke>0)tZub=Zeichnen(Knochen("Zubehör",spine,0,0,0),g,"Zubehör");
  g=new Gitter();
  bool werkzeug=p.rolle==3;
  if(werkzeug||p.waffe<3){
   Waffe(g,werkzeug?-1:p.waffe);
   tWaffe=Zeichnen(Knochen("Waffe",greif[p.waffe==1&&!werkzeug?1:0],0,0,0),g,werkzeug?"Werkzeug":"Waffe");
  }
  g=new Gitter();
  if(p.rolle==2&&p.waffe!=1){
   // Rundschild am linken Unterarm (Außenseite = -X); mit Bogen bleibt die linke Hand frei.
   g.Kugel(Besatz,-.075f,-.15f,.015f,.022f,.19f,.19f,12,5);
   g.Kugel(Metall,-.10f,-.15f,.015f,.035f,.05f,.05f,8,3);
   tSchild=Zeichnen(Knochen("Schild",fa[1],0,0,0),g,"Schild");
  } else if(p.waffe==1&&!werkzeug){
   // Pfeil: wird beim Spannen an die rechte Hand gesetzt.
   g.Rohr(Dunkel,5,Vector3.right,true,R(0,0,0,.006f,.006f),R(0,0,.72f,.006f,.006f));
   g.Rohr(Metall,5,Vector3.right,true,R(0,0,.70f,.011f,.011f),R(0,0,.76f,.001f,.001f));
   g.Rohr(Besatz,4,Vector3.right,true,R(0,0,.02f,.018f,.002f),R(0,0,.13f,.018f,.002f));
   tPfeil=Zeichnen(Knochen("Pfeil",root,0,0,0),g,"Pfeil");
   tPfeil.r.enabled=false;
  }
  if(teile.Count>MaxRenderer)throw new InvalidOperationException("Reisefernfigur: zu viele Renderer ("+teile.Count+")");
 }

 // ---------------------------------------------------------------- Rumpf
 Ring[] RumpfRinge(){
  float t=p.tiefe;
  return new[]{
   R(0,-.10f,0,p.hueft*.92f,t*.80f), R(0,-.02f,-.005f,p.hueft,t*.84f), R(0,.08f,0,p.taille,t*.76f),
   R(0,.22f,0,(p.taille+p.brust)*.5f,t*.82f), R(0,.36f,.01f,p.brust,t*(p.frau?1.04f:.96f)),
   R(0,.48f,0,p.schulter*.97f,t*.84f), R(0,.555f,-.005f,p.schulter*.66f,t*.68f), R(0,.60f,-.005f,.076f,.07f),
   R(0,p.kragen,-.005f,.066f,.062f)
  };
 }

 void Querschnitt(float y,out float a,out float b,out float z){
  int n=rumpf.Length;
  if(y<=rumpf[0].p.y){ a=rumpf[0].a; b=rumpf[0].b; z=rumpf[0].p.z; return; }
  for(int i=1;i<n;i++)if(y<=rumpf[i].p.y){
   float f=Mathf.InverseLerp(rumpf[i-1].p.y,rumpf[i].p.y,y);
   a=Mathf.Lerp(rumpf[i-1].a,rumpf[i].a,f); b=Mathf.Lerp(rumpf[i-1].b,rumpf[i].b,f); z=Mathf.Lerp(rumpf[i-1].p.z,rumpf[i].p.z,f); return;
  }
  a=rumpf[n-1].a; b=rumpf[n-1].b; z=rumpf[n-1].p.z;
 }

 // Zweite Lage dicht über dem Rumpf (Weste, Brustplatte).
 void Lage(Gitter g,int sub,float y0,float y1,float dicke){
  var r=new Ring[5];
  for(int i=0;i<5;i++){ float y=Mathf.Lerp(y0,y1,i/4f),a,b,z; Querschnitt(y,out a,out b,out z); r[i]=R(0,y,z,a+dicke,b+dicke); }
  g.Rohr(sub,10,Vector3.right,false,r);
 }

 // Flache Platte vorn auf dem Rumpf (Schürzenlatz).
 void Latz(Gitter g,int sub,float halb,float y0,float y1){
  var r=new Ring[4];
  for(int i=0;i<4;i++){ float y=Mathf.Lerp(y1,y0,i/3f),a,b,z; Querschnitt(y,out a,out b,out z); r[i]=R(0,y,z+b+.004f,halb,.012f); }
  g.Rohr(sub,6,Vector3.right,true,r);
 }

 void Rumpf(Gitter g){
  g.Rohr(Stoff,10,Vector3.right,false,rumpf);
  // Gürtel mit Schnalle
  float a,b,z; Querschnitt(.09f,out a,out b,out z);
  g.Rohr(Leder,10,Vector3.right,false,R(0,.045f,z,a+.008f,b+.008f),R(0,.115f,z,a+.008f,b+.008f));
  g.Kugel(p.rolle==2?Metall:Besatz,0,.08f,z+b+.008f,.026f,.026f,.012f,8,4);
  switch(p.rolle){
   case 0:
    // Stola vorn, breite Schärpe, Stehkragen mit Besatz
    for(int s=0;s<2;s++){
     g.sx=s==0?1:-1;
     var r=new Ring[4];
     for(int i=0;i<4;i++){ float y=Mathf.Lerp(.60f,.10f,i/3f),aa,bb,zz; Querschnitt(y,out aa,out bb,out zz); r[i]=R(.045f,y,zz+bb+.004f,.026f,.01f); }
     g.Rohr(Besatz,6,Vector3.right,true,r);
    }
    g.sx=1;
    g.Rohr(Besatz,10,Vector3.right,false,R(0,.595f,-.005f,.079f,.073f),R(0,.62f,-.005f,.074f,.068f));
    break;
   case 1:
    // Lederweste mit Schnürung
    Lage(g,Leder,.06f,.50f,.007f);
    var sn=new Ring[4];
    for(int i=0;i<4;i++){ float y=Mathf.Lerp(.48f,.12f,i/3f),aa,bb,zz; Querschnitt(y,out aa,out bb,out zz); sn[i]=R(0,y,zz+bb+.012f,.014f,.006f); }
    g.Rohr(Besatz,6,Vector3.right,true,sn);
    break;
   case 2:
    if(p.platte){
     Lage(g,Metall,.02f,.50f,.014f);
     g.Rohr(Metall,10,Vector3.right,false,R(0,.585f,-.005f,.088f,.082f),R(0,.64f,-.005f,.082f,.076f));
    } else Lage(g,Leder,.06f,.50f,.008f);
    for(int s=0;s<2;s++){
     g.sx=s==0?1:-1;
     g.Kugel(Metall,p.schulter*.97f+.015f,.525f,0,.095f,.065f,.10f,10,4);
     g.Rohr(Metall,10,Vector3.forward,false,R(p.schulter*.97f+.015f,.51f,0,.085f,.088f),R(p.schulter*.97f+.02f,.47f,0,.098f,.10f));
    }
    g.sx=1;
    break;
   default:
    if(p.beruf==2||p.beruf==4)Latz(g,p.beruf==2?Besatz:Leder,.10f,.02f,.45f);
    if(p.beruf==3){ Lage(g,Besatz,.04f,.55f,.006f); }
    if(p.beruf==1)Latz(g,Besatz,.09f,.05f,.30f);
    break;
  }
 }

 // ---------------------------------------------------------------- Kopf
 void Kopf(Gitter g){
  g.Rohr(Haut,8,Vector3.right,false,R(0,-.08f,0,.05f,.052f),R(0,0,.004f,.046f,.05f),R(0,.05f,.008f,.044f,.048f));
  g.Rohr(Haut,10,Vector3.right,true,
   R(0,.005f,.03f,.04f,.048f),R(0,.04f,.014f,.064f,.072f),R(0,.085f,0,.076f,.088f),R(0,.13f,-.004f,.078f,.092f),
   R(0,.175f,-.008f,.074f,.092f),R(0,.212f,-.012f,.056f,.078f),R(0,.235f,-.012f,.025f,.045f));
  g.Rohr(Haut,6,Vector3.right,true,R(0,.112f,.082f,.011f,.013f),R(0,.092f,.096f,.0095f,.012f),R(0,.078f,.106f,.012f,.008f));
  for(int s=0;s<2;s++){
   g.sx=s==0?1:-1;
   g.Kugel(Haut,.079f,.10f,-.004f,.011f,.028f,.02f,6,3);
   g.Kugel(Dunkel,.032f,.126f,.083f,.0095f,.0065f,.0065f,6,3);
  }
  g.sx=1;
  bool helm=p.kopf==1;
  if(p.haar!=5&&!helm&&p.kopf!=2&&p.kopf!=4&&p.kopf!=5&&p.kopf!=6){
   g.Rohr(Haar,10,Vector3.right,true,R(0,.13f,-.016f,.083f,.094f),R(0,.16f,-.016f,.084f,.102f),R(0,.19f,-.016f,.075f,.098f),R(0,.22f,-.014f,.05f,.08f),R(0,.238f,-.012f,.02f,.045f));
  }
  switch(p.haar){
   case 1: g.Rohr(Haar,8,Vector3.right,true,R(0,.14f,-.10f,.07f,.025f),R(0,.0f,-.13f,.085f,.03f),R(0,-.2f,-.15f,.09f,.03f),R(0,-.36f,-.14f,.06f,.026f)); break;
   case 2: g.Rohr(Haar,8,Vector3.right,true,R(0,.14f,-.10f,.07f,.025f),R(0,.0f,-.125f,.082f,.03f),R(0,-.12f,-.135f,.085f,.028f)); break;
   case 3: g.Rohr(Haar,6,Vector3.right,true,R(0,.14f,-.105f,.03f,.03f),R(0,.02f,-.135f,.03f,.03f),R(0,-.1f,-.14f,.026f,.026f),R(0,-.24f,-.135f,.02f,.02f));
    g.Kugel(Besatz,0,-.24f,-.135f,.024f,.016f,.024f,6,3); break;
   case 4: g.Kugel(Haar,0,.2f,-.09f,.045f,.04f,.045f,8,4); break;
  }
  // Unter der Krempe bleibt das kurze Haar im Nacken und an den Schläfen sichtbar.
  if(!Hutsitz.Alt&&(p.kopf==4||p.kopf==5)&&p.haar!=5)g.Rohr(Haar,10,Vector3.right,true,R(0,.055f,-.026f,.068f,.070f),R(0,.10f,-.022f,.0785f,.082f),R(0,.148f,-.016f,.081f,.092f));
  switch(p.kopf){
   case 1:
    g.Rohr(Metall,10,Vector3.right,true,R(0,.11f,-.02f,.088f,.10f),R(0,.15f,-.02f,.09f,.108f),R(0,.2f,-.02f,.082f,.105f),R(0,.235f,-.015f,.05f,.07f),R(0,.25f,-.015f,.015f,.03f));
    g.Rohr(Metall,4,Vector3.right,true,R(0,.19f,.09f,.006f,.004f),R(0,.09f,.1f,.006f,.004f));
    g.Rohr(Band,5,Vector3.right,true,R(0,.25f,-.03f,.01f,.03f),R(0,.28f,-.10f,.01f,.03f),R(0,.22f,-.17f,.01f,.03f));
    break;
   case 2: g.Rohr(Besatz,10,Vector3.right,true,R(0,.15f,-.01f,.088f,.10f),R(0,.2f,-.012f,.092f,.105f),R(0,.27f,-.014f,.098f,.11f),R(0,.30f,-.014f,.075f,.085f)); break;
   case 4:
    if(Hutsitz.Alt){g.Rohr(Stoff,10,Vector3.right,true,R(0,.16f,-.01f,.088f,.10f),R(0,.21f,-.012f,.082f,.095f),R(0,.245f,-.012f,.05f,.06f),R(0,.255f,-.012f,.015f,.02f));g.Kugel(Stoff,0,.17f,-.01f,.17f,.012f,.18f,12,3);break;}
    // Krone um den Schädel, Krempe knapp über den Augen (O160).
    g.Rohr(Stoff,10,Vector3.right,true,R(0,.145f,-.01f,.085f,.101f),R(0,.20f,-.012f,.082f,.098f),R(0,.24f,-.012f,.060f,.074f),R(0,.254f,-.012f,.02f,.026f));
    g.Kugel(Stoff,0,.149f,-.01f,.17f,.009f,.18f,12,3);
    break;
   case 5:
    if(Hutsitz.Alt){g.Rohr(Band,10,Vector3.right,true,R(0,.16f,-.01f,.088f,.10f),R(0,.21f,-.012f,.082f,.095f),R(0,.24f,-.012f,.04f,.05f));g.Kugel(Band,0,.17f,-.01f,.20f,.012f,.21f,12,3);break;}
    g.Rohr(Band,10,Vector3.right,true,R(0,.145f,-.01f,.085f,.101f),R(0,.20f,-.012f,.082f,.098f),R(0,.242f,-.012f,.070f,.084f),R(0,.252f,-.012f,.045f,.055f));
    g.Kugel(Band,0,.149f,-.01f,.20f,.009f,.21f,12,3);
    break;
   case 6:
    g.Rohr(Stoff,10,Vector3.right,true,R(0,.13f,-.014f,.082f,.095f),R(0,.17f,-.014f,.082f,.10f),R(0,.21f,-.014f,.066f,.088f),R(0,.235f,-.014f,.03f,.05f));
    g.Kugel(Stoff,0,.15f,-.115f,.03f,.025f,.03f,6,3);
    break;
  }
  if(p.rolle<3&&!helm)g.Rohr(Band,10,Vector3.right,false,R(0,.15f,-.016f,.087f,.105f),R(0,.172f,-.016f,.086f,.105f));
 }

 // ---------------------------------------------------------------- Arme
 void Oberarm(Gitter g){
  float ru=p.aermel==2?.062f:p.aermel==1?.048f:.052f;
  g.Kugel(Stoff,0,0,0,ru+.008f,ru+.008f,ru+.008f,8,4);
  g.Rohr(Stoff,8,Vector3.right,false,R(0,0,0,ru+.006f,ru+.004f),R(0,-.10f,0,ru,ru-.002f),R(0,-.20f,0,ru-.006f,ru-.008f),R(0,-.29f,0,ru-.01f,ru-.01f));
  if(p.rolle==2&&p.platte)g.Rohr(Metall,8,Vector3.right,false,R(0,-.07f,0,ru+.008f,ru+.006f),R(0,-.21f,0,ru-.002f,ru-.004f));
 }

 void Unterarm(Gitter g){
  float rf=p.aermel==2?.048f:p.aermel==1?.038f:.040f;
  g.Kugel(Stoff,0,0,0,rf+.004f,rf+.004f,rf+.004f,8,4);
  if(p.aermel==1){
   // Glockenärmel mit Besatzkante
   g.Rohr(Stoff,8,Vector3.right,false,R(0,0,0,rf,rf),R(0,-.10f,0,.048f,.048f),R(0,-.20f,0,.07f,.07f),R(0,-.30f,0,.095f,.095f));
   g.Rohr(Besatz,8,Vector3.right,false,R(0,-.275f,0,.093f,.093f),R(0,-.31f,0,.099f,.099f));
  } else {
   g.Rohr(Stoff,8,Vector3.right,false,R(0,0,0,rf,rf-.001f),R(0,-.08f,0,rf-.002f,rf-.003f),R(0,-.18f,0,rf-.007f,rf-.008f),R(0,-.27f,0,rf-.009f,rf-.01f));
   if(p.rolle==1||p.rolle==2)g.Rohr(p.rolle==2&&p.platte?Metall:Leder,8,Vector3.right,false,R(0,-.09f,0,rf+.004f,rf+.004f),R(0,-.26f,0,rf-.003f,rf-.004f));
   if(p.rolle==3&&p.beruf==4)g.Rohr(Leder,8,Vector3.right,false,R(0,-.21f,0,rf,rf),R(0,-.265f,0,rf-.006f,rf-.006f));
  }
  // Hand (nackt): Handteller, Finger, Daumen
  g.Rohr(Haut,8,Vector3.right,true,R(0,-.26f,0,.030f,.020f),R(0,-.30f,.004f,.037f,.021f),R(0,-.345f,.012f,.034f,.018f),R(0,-.385f,.02f,.024f,.013f));
  g.Rohr(Haut,6,Vector3.right,true,R(-.022f,-.29f,.014f,.011f,.011f),R(-.028f,-.345f,.034f,.008f,.008f));
 }

 // ---------------------------------------------------------------- Beine
 void Oberschenkel(Gitter g){
  float f=p.rolle==2?1.12f:p.rolle==0?.92f:1f;
  g.Kugel(Hose,0,0,0,.085f*f,.085f*f,.085f*f,8,4);
  g.Rohr(Hose,8,Vector3.right,false,R(0,-.02f,0,.090f*f,.088f*f),R(0,-.06f,0,.090f*f,.090f*f),R(0,-.22f,0,.074f*f,.077f*f),R(0,-.38f,0,.058f*f,.060f*f),R(0,-.44f,0,.055f*f,.055f*f));
 }

 void Unterschenkel(Gitter g){
  float f=p.rolle==2?1.1f:1f;
  g.Kugel(Hose,0,0,0,.056f*f,.056f*f,.056f*f,8,4);
  g.Rohr(Hose,8,Vector3.right,false,R(0,0,0,.054f*f,.054f*f),R(0,-.10f,-.005f,.056f*f,.060f*f),R(0,-.22f,0,.043f*f,.045f*f),R(0,-.34f,0,.036f,.037f),R(0,-.38f,0,.036f,.037f));
  // Stiefelschaft: Höhe je nach Schnitt
  float top=p.rolle==1?-.12f:p.rolle==2?-.08f:p.rolle==0?-.22f:p.rolle==3&&p.beruf==3?-.05f:-.24f;
  g.Rohr(Leder,8,Vector3.right,false,R(0,top,-.003f,.056f*f+.004f,.060f*f+.004f),R(0,top-.02f,-.003f,.052f*f+.002f,.056f*f+.002f),R(0,-.28f,0,.043f,.046f),R(0,-.38f,0,.041f,.044f),R(0,-.41f,0,.043f,.046f));
  if(p.rolle==2&&p.platte){
   g.Rohr(Metall,8,Vector3.right,false,R(0,-.06f,.004f,.060f*f,.064f*f),R(0,-.16f,.004f,.056f*f,.062f*f),R(0,-.27f,.002f,.047f,.05f));
   g.Kugel(Metall,0,0,.045f,.05f,.05f,.03f,8,4);
  }
  // Fuß: Ferse bis Zehen, Sohle auf -0.46 (lokal)
  g.Rohr(Leder,8,Vector3.right,true,R(0,-.42f,-.075f,.036f,.040f),R(0,-.42f,-.02f,.042f,.040f),R(0,-.428f,.07f,.046f,.032f),R(0,-.438f,.15f,.040f,.022f),R(0,-.446f,.205f,.026f,.014f));
 }

 // ---------------------------------------------------------------- Saum / Rock / Robe
 void SaumMass(float t,out float a,out float b){
  float f=t*(.5f+.5f*t);
  a=p.hueft*1.06f*(1+p.saumFlare*f); b=p.tiefe*.88f*(1+p.saumFlare*.9f*f);
 }

 void Saum(Gitter g){
  float L=p.saumL;
  var r=new Ring[5];
  for(int i=0;i<5;i++){ float t=i/4f,a,b; SaumMass(t,out a,out b); r[i]=R(0,-t*L,0,a,b); }
  g.Rohr(Stoff,12,Vector3.right,false,r);
  // Besatzkante am unteren Rand
  float a1,b1,a2,b2; SaumMass(.9f,out a1,out b1); SaumMass(1f,out a2,out b2);
  if(p.rolle==0||p.rolle==2||p.rolle==1)g.Rohr(Besatz,12,Vector3.right,false,R(0,-.9f*L,0,a1+.004f,b1+.004f),R(0,-L,0,a2+.006f,b2+.006f));
  if(p.rolle==3&&(p.beruf==1||p.beruf==2||p.beruf==4)){
   // Schürze: flaches Band vorn
   var s=new Ring[4]; float lang=p.beruf==1?.7f:.92f;
   for(int i=0;i<4;i++){ float t=lang*i/3f,a,b; SaumMass(t,out a,out b); s[i]=R(0,-t*L,b+.004f,p.beruf==2?.14f:.11f,.012f); }
   g.Rohr(p.beruf==4?Leder:Besatz,6,Vector3.right,true,s);
  }
  if(p.rolle==1){ g.Kugel(Leder,p.hueft*1.05f,-.10f,.03f,.045f,.06f,.04f,8,4); }
  if(p.rolle==2){
   for(int s=0;s<2;s++){ g.sx=s==0?1:-1; g.Rohr(Metall,6,Vector3.right,true,R(.06f,-.02f,p.tiefe*.9f,.05f,.012f),R(.07f,-.30f,p.tiefe*1.0f,.055f,.012f)); }
   g.sx=1;
  }
 }

 // ---------------------------------------------------------------- Rückenstücke
 void Zubehoer(Gitter g){
  switch(p.rolle){
   case 0:
    // Schulterumhang mit Stehkragen
    g.Rohr(Besatz,10,Vector3.right,false,R(0,.645f,-.005f,.078f,.072f),R(0,.62f,-.01f,.13f,.105f),R(0,.53f,-.01f,.185f,.13f),R(0,.43f,-.01f,.205f,.145f));
    break;
   case 1:
    // Köcher mit Pfeilen, Brustgurt und Halbumhang links (asymmetrisch)
    g.Rohr(Leder,8,Vector3.right,true,R(-.07f,.10f,-.17f,.048f,.048f),R(.0f,.34f,-.185f,.052f,.052f),R(.10f,.58f,-.20f,.058f,.058f));
    for(int i=0;i<3;i++){ float dx=(i-1)*.022f; g.Rohr(Dunkel,5,Vector3.right,true,R(.10f+dx,.59f,-.20f,.007f,.007f),R(.115f+dx,.72f,-.20f,.007f,.007f)); g.Kugel(Besatz,.116f+dx,.72f,-.20f,.016f,.03f,.004f,5,3); }
    var gurt=new Ring[4]; float[] xs={.10f,.03f,-.04f,-.10f},ys={.50f,.34f,.20f,.06f};
    for(int i=0;i<4;i++){ float a,b,z; Querschnitt(ys[i],out a,out b,out z); float q=Mathf.Clamp01(1-(xs[i]*xs[i])/(a*a)); gurt[i]=R(xs[i],ys[i],z+b*Mathf.Sqrt(q)+.01f,.006f,.02f); }
    g.Rohr(Leder,6,Vector3.forward,true,gurt);
    g.Kugel(Besatz,-p.schulter*.97f,.52f,0,.105f,.075f,.115f,10,4);
    g.Rohr(Besatz,8,Vector3.right,true,R(-p.schulter*.97f,.46f,-.07f,.085f,.015f),R(-p.schulter*.97f-.01f,.32f,-.10f,.085f,.015f),R(-p.schulter*.97f-.02f,.20f,-.11f,.075f,.012f));
    break;
   case 2:
    // Schwerer Rückenumhang
    g.Rohr(Besatz,10,Vector3.right,true,R(0,.56f,-.105f,.15f,.02f),R(0,.30f,-.145f,.185f,.02f),R(0,0,-.165f,.20f,.02f),R(0,-.30f,-.185f,.21f,.02f));
    break;
   default:
    if(p.beruf==1)g.Kugel(Besatz,-.14f,.64f,-.12f,.12f,.16f,.10f,8,4);
    if(p.beruf==3)g.Kugel(Leder,0,.28f,-.19f,.13f,.16f,.10f,8,4);
    break;
  }
  if(p.pack){
   g.Kugel(Leder,0,.30f,-.20f,.13f,.17f,.09f,10,4);
   g.Rohr(Stoff,8,Vector3.up,true,R(-.14f,.53f,-.21f,.055f,.055f),R(.14f,.53f,-.21f,.055f,.055f));
  }
 }

 // ---------------------------------------------------------------- Waffen und Werkzeug (Ursprung = Griff, Spitze +Y)
 void Waffe(Gitter g,int art){
  switch(art){
   case 0:
    g.Rohr(Dunkel,8,Vector3.right,false,R(0,-.70f,0,.016f,.016f),R(0,.55f,0,.02f,.02f),R(0,.86f,0,.03f,.03f));
    g.Rohr(Metall,8,Vector3.right,true,R(0,.84f,0,.032f,.032f),R(0,.90f,0,.036f,.036f));
    g.Kugel(Band,0,1.0f,0,.045f,.065f,.045f,8,4);
    for(int s=0;s<2;s++){ g.sx=s==0?1:-1; g.Rohr(Metall,5,Vector3.right,true,R(.03f,.90f,0,.008f,.008f),R(.06f,1.0f,0,.007f,.007f),R(.04f,1.10f,0,.006f,.006f)); }
    g.sx=1; break;
   case 1:
    // Ungleich lange Wurfarme, Sehne auf der Schützenseite (-Z)
    g.Rohr(Dunkel,6,Vector3.right,true,R(0,-.48f,-.16f,.010f,.012f),R(0,-.30f,-.07f,.014f,.014f),R(0,-.06f,0,.018f,.016f),R(0,.10f,-.01f,.016f,.014f),R(0,.34f,-.08f,.013f,.012f),R(0,.58f,-.17f,.009f,.01f));
    g.Rohr(Leder,6,Vector3.right,true,R(0,-.07f,0,.02f,.019f),R(0,.07f,0,.02f,.019f));
    g.Rohr(Besatz,4,Vector3.right,true,R(0,-.48f,-.16f,.0025f,.0025f),R(0,.58f,-.17f,.0025f,.0025f));
    break;
   case 2:
    g.Rohr(Leder,8,Vector3.right,true,R(0,-.12f,0,.016f,.016f),R(0,0,0,.017f,.017f));
    g.Kugel(Metall,0,-.135f,0,.026f,.026f,.026f,8,4);
    g.Rohr(Metall,6,Vector3.forward,true,R(-.10f,.012f,0,.012f,.012f),R(.10f,.012f,0,.012f,.012f));
    g.Rohr(Metall,4,Vector3.right,true,R(0,.025f,0,.034f,.007f),R(0,.30f,0,.033f,.0065f),R(0,.70f,0,.028f,.005f),R(0,.90f,0,.012f,.003f),R(0,.96f,0,.002f,.0015f));
    break;
   default:
    switch(p.beruf){
     case 1:
      g.Rohr(Dunkel,6,Vector3.right,true,R(0,-.15f,0,.015f,.015f),R(0,.40f,0,.015f,.015f));
      g.Rohr(Metall,6,Vector3.right,true,R(0,.40f,0,.04f,.02f),R(0,.55f,0,.075f,.03f),R(0,.68f,0,.07f,.012f)); break;
     case 2:
      g.Rohr(Dunkel,6,Vector3.right,true,R(0,-.50f,0,.016f,.016f),R(0,.62f,0,.016f,.016f));
      g.Rohr(Dunkel,6,Vector3.right,true,R(0,.62f,0,.04f,.008f),R(0,.75f,0,.12f,.008f),R(0,1.05f,0,.125f,.006f),R(0,1.12f,0,.06f,.004f)); break;
     case 3:
      g.Rohr(Dunkel,5,Vector3.right,true,R(0,-.20f,0,.014f,.014f),R(0,.60f,.05f,.009f,.009f),R(0,1.30f,.20f,.004f,.004f)); break;
     case 4:
      g.Rohr(Dunkel,6,Vector3.right,true,R(0,-.12f,0,.018f,.018f),R(0,.40f,0,.018f,.018f));
      g.Rohr(Metall,6,Vector3.forward,true,R(-.085f,.40f,0,.04f,.04f),R(.085f,.40f,0,.04f,.04f)); break;
     default:
      g.Rohr(Dunkel,6,Vector3.right,true,R(0,-.45f,0,.017f,.017f),R(0,.85f,0,.015f,.015f));
      g.Rohr(Metall,4,Vector3.right,true,R(0,.86f,0,.05f,.008f),R(0,.86f,.13f,.05f,.008f)); break;
    }
    break;
  }
 }

 // ---------------------------------------------------------------- Bewegung
 // aktion: "lauf" | "bau" | sonst Ruhe. laufZeit: Gangzeit (Zyklus 2,1667 wie in Netzbild), zeit: freie Uhr,
 // schlagZeit: 0 = kein Schlag, sonst Sekunden seit Schlagbeginn (0,7 s Dauer). Keine Allokation.
 public void Tick(string aktion,float laufZeit,float zeit,float schlagZeit,float dt){
  if(!lebt||root==null)return;
  dt=Mathf.Clamp(Zahl(dt),0,.25f); laufZeit=Zahl(laufZeit); zeit=Zahl(zeit); schlagZeit=Zahl(schlagZeit);
  float f=1-Mathf.Exp(-9*dt);
  gehG+=((aktion=="lauf"?1f:0f)-gehG)*f; bauG+=((aktion=="bau"?1f:0f)-bauG)*f;
  Ruhe(zeit);
  if(gehG>.001f)Gehen(laufZeit*2*Mathf.PI/Gangzeit,gehG);
  if(bauG>.001f)Bauen(zeit,bauG);
  spann=0;
  if(schlagZeit>0)Schlagen(Mathf.Clamp01(schlagZeit/SchlagDauer));
  Anwenden();
 }

 void Zu(int c,float wert,float w){ k[c]+=(wert-k[c])*w; }

 void Ruhe(float t){
  float a=Mathf.Sin(t*1.7f);
  k[TR]=.03f; k[TL]=-.03f; k[KR]=.05f; k[KL]=.05f;
  k[SP]=p.neigung+.012f*a; k[SY]=0; k[SZ]=.012f*Mathf.Sin(t*.5f); k[HY]=0; k[HZ]=0; k[SW]=0;
  k[KP]=-.03f*a; k[KY]=.12f*Mathf.Sin(t*.4f);
  k[RF]=p.ruheRF+.02f*a; k[RB]=p.abd+.015f*a; k[RE]=p.ruheRE;
  k[LF]=p.ruheLF+.02f*a; k[LB]=p.abd+.015f*a; k[LE]=p.ruheLE;
  k[WP]=p.wRuhe; k[WY]=0; k[WZ]=0;
 }

 void Gehen(float phi,float w){
  float s=Mathf.Sin(phi),c=Mathf.Cos(phi),cr=Mathf.Cos(phi-.45f);
  Zu(TR,p.schritt*s,w); Zu(TL,-p.schritt*s,w);
  Zu(KR,.06f+p.knie*Mathf.Max(0,cr),w); Zu(KL,.06f-p.knie*Mathf.Min(0,cr),w);
  Zu(SW,-p.schwanken*c,w); Zu(SP,p.neigung,w);
  Zu(SY,(p.hDreh+p.sDreh)*s,w); Zu(HY,-p.hDreh*s,w); Zu(SZ,p.rollen*c,w); Zu(HZ,.5f*p.rollen*c,w);
  Zu(KY,-.4f*p.sDreh*s,w);
  Zu(RF,p.ruheRF-p.armR*s,w); Zu(RE,p.ruheRE+p.armR*.8f*Mathf.Max(0,-s),w);
  Zu(LF,p.ruheLF+p.armL*s,w); Zu(LE,p.ruheLE+p.armL*.8f*Mathf.Max(0,s),w);
 }

 void Bauen(float t,float w){
  float s=Mathf.Sin(t*4.8f);
  Zu(SP,.20f+.10f*(1-(.5f+.5f*s)),w); Zu(SY,.1f,w);
  Zu(TR,.32f,w); Zu(TL,.18f,w); Zu(KR,.6f,w); Zu(KL,.5f,w);
  Zu(RF,1.15f+.95f*s,w); Zu(RE,1.0f+.5f*s,w); Zu(RB,.12f,w);
  Zu(LF,.75f+.1f*s,w); Zu(LE,1.0f,w); Zu(LB,.2f,w);
  Zu(KP,.15f,w);
  if(p.waffe!=1||p.rolle==3)Zu(WP,Mathf.PI-(k[RF]+k[RE])+.5f,w);
 }

 // Schlag je Waffe: 0 Zauber, 1 Bogen (Spannen, Lösen), sonst Hieb. Hüllkurve e blendet am Anfang und Ende weich ein und aus.
 void Schlagen(float u){
  float e=Kurve(u,0,.14f)*(1-Kurve(u,.78f,1));
  int art=p.rolle==3?2:p.waffe;
  if(art==0){
   float r=Kurve(u,0,.35f),c=Kurve(u,.35f,.55f),d=Kurve(u,.65f,1);
   float rf=p.ruheRF; rf=Mathf.Lerp(rf,1.0f,r); rf=Mathf.Lerp(rf,1.45f,c); rf=Mathf.Lerp(rf,p.ruheRF,d);
   float re=p.ruheRE; re=Mathf.Lerp(re,.9f,r); re=Mathf.Lerp(re,.15f,c); re=Mathf.Lerp(re,p.ruheRE,d);
   float wp=p.wRuhe; wp=Mathf.Lerp(wp,-.15f,r); wp=Mathf.Lerp(wp,1.15f,c); wp=Mathf.Lerp(wp,p.wRuhe,d);
   float lf=p.ruheLF; lf=Mathf.Lerp(lf,1.2f,r); lf=Mathf.Lerp(lf,1.55f,c); lf=Mathf.Lerp(lf,p.ruheLF,d);
   float le=p.ruheLE; le=Mathf.Lerp(le,.5f,r); le=Mathf.Lerp(le,.2f,c); le=Mathf.Lerp(le,p.ruheLE,d);
   float sp=p.neigung; sp=Mathf.Lerp(sp,-.06f,r); sp=Mathf.Lerp(sp,.14f,c); sp=Mathf.Lerp(sp,p.neigung,d);
   Zu(RF,rf,e); Zu(RE,re,e); Zu(WP,wp,e); Zu(LF,lf,e); Zu(LE,le,e); Zu(LB,.25f,e); Zu(SP,sp,e);
   k[TR]+=.25f*c*e;
  } else if(art==1){
   float r=Kurve(u,0,.5f),c=Kurve(u,.5f,.62f),d=Kurve(u,.7f,1);
   float rf=p.ruheRF; rf=Mathf.Lerp(rf,.65f,r); rf=Mathf.Lerp(rf,.5f,c); rf=Mathf.Lerp(rf,p.ruheRF,d);
   float rb=p.abd; rb=Mathf.Lerp(rb,.9f,r); rb=Mathf.Lerp(rb,p.abd,d);
   float re=p.ruheRE; re=Mathf.Lerp(re,2.5f,r); re=Mathf.Lerp(re,1.4f,c); re=Mathf.Lerp(re,p.ruheRE,d);
   float lf=p.ruheLF; lf=Mathf.Lerp(lf,1.45f,r); lf=Mathf.Lerp(lf,p.ruheLF,d);
   float le=p.ruheLE; le=Mathf.Lerp(le,.06f,r); le=Mathf.Lerp(le,p.ruheLE,d);
   float sy=Mathf.Lerp(0,.45f,r)*(1-d);
   Zu(RF,rf,e); Zu(RB,rb,e); Zu(RE,re,e); Zu(LF,lf,e); Zu(LE,le,e); Zu(LB,.12f,e);
   Zu(SY,sy,e); Zu(HY,sy*.35f,e); Zu(SP,.04f,e);
   k[TL]+=.3f*r*(1-d)*e; k[TR]-=.25f*r*(1-d)*e; k[KL]+=.1f*r*(1-d)*e;
   spann=Kurve(u,0,.2f)*(1-Kurve(u,.5f,.62f));
  } else {
   float r=Kurve(u,0,.30f),c=Kurve(u,.30f,.52f),d=Kurve(u,.60f,1);
   float rf=p.ruheRF; rf=Mathf.Lerp(rf,2.6f,r); rf=Mathf.Lerp(rf,1.05f,c); rf=Mathf.Lerp(rf,p.ruheRF,d);
   float re=p.ruheRE; re=Mathf.Lerp(re,1.1f,r); re=Mathf.Lerp(re,.35f,c); re=Mathf.Lerp(re,p.ruheRE,d);
   float rb=p.abd; rb=Mathf.Lerp(rb,.35f,r); rb=Mathf.Lerp(rb,.1f,c); rb=Mathf.Lerp(rb,p.abd,d);
   float sy=0; sy=Mathf.Lerp(sy,.55f,r); sy=Mathf.Lerp(sy,-.55f,c); sy=Mathf.Lerp(sy,0,d);
   float sp=p.neigung; sp=Mathf.Lerp(sp,-.05f,r); sp=Mathf.Lerp(sp,.32f,c); sp=Mathf.Lerp(sp,p.neigung,d);
   float wp=p.wRuhe; wp=Mathf.Lerp(wp,-.55f,r); wp=Mathf.Lerp(wp,2.0f,c); wp=Mathf.Lerp(wp,p.wRuhe,d);
   float lf=p.ruheLF; lf=Mathf.Lerp(lf,.9f,r); lf=Mathf.Lerp(lf,.3f,c); lf=Mathf.Lerp(lf,p.ruheLF,d);
   float le=p.ruheLE; le=Mathf.Lerp(le,.8f,r); le=Mathf.Lerp(le,.4f,c); le=Mathf.Lerp(le,p.ruheLE,d);
   Zu(RF,rf,e); Zu(RE,re,e); Zu(RB,rb,e); Zu(SY,sy,e); Zu(SP,sp,e); Zu(WP,wp,e); Zu(LF,lf,e); Zu(LE,le,e); Zu(LB,.4f,e);
   float lu=Kurve(u,0,.4f)*(1-Kurve(u,.7f,1));
   k[TL]+=.5f*lu*e; k[TR]-=.2f*lu*e; k[KL]+=.35f*lu*e; k[KR]+=.3f*lu*e;
  }
 }

 // Tiefster Sohlenpunkt relativ zum Hüftgelenk (negativ) bei Oberschenkelwinkel f und Kniebeugung kn.
 static float Boden(float f,float kn){
  float a=f-kn,ca=Mathf.Cos(a),sa=Mathf.Sin(a);
  float knoechel=-(Ober*Mathf.Cos(f)+Unter*ca);
  float ferse=-Sohle*ca-.07f*sa,spitze=-Sohle*ca+.20f*sa;
  return knoechel+Mathf.Min(ferse,spitze);
 }

 void Anwenden(){
  // Becken so setzen, dass der tiefere Fuß genau auf y=0 steht (Fußpunkt, kein Schweben oder Einsinken).
  float tief=Mathf.Min(Boden(k[TR],k[KR]),Boden(k[TL],k[KL]));
  hips.localPosition=new Vector3(k[SW],-HuefteY-tief,0);
  hips.localRotation=Quaternion.Euler(0,k[HY]*Grad,k[HZ]*Grad);
  spine.localRotation=Quaternion.Euler(k[SP]*Grad,k[SY]*Grad,k[SZ]*Grad);
  head.localRotation=Quaternion.Euler(k[KP]*Grad,k[KY]*Grad,0);
  th[0].localRotation=Quaternion.Euler(-k[TR]*Grad,0,0); th[1].localRotation=Quaternion.Euler(-k[TL]*Grad,0,0);
  sh[0].localRotation=Quaternion.Euler(k[KR]*Grad,0,0); sh[1].localRotation=Quaternion.Euler(k[KL]*Grad,0,0);
  ua[0].localRotation=Quaternion.Euler(-k[RF]*Grad,0,k[RB]*Grad); ua[1].localRotation=Quaternion.Euler(-k[LF]*Grad,0,-k[LB]*Grad);
  fa[0].localRotation=Quaternion.Euler(-k[RE]*Grad,0,0); fa[1].localRotation=Quaternion.Euler(-k[LE]*Grad,0,0);
  if(tWaffe!=null){
   // Waffe richtet sich im Figurenrahmen aus (Bogen bleibt trotz Rumpfdrehung geradeaus gerichtet).
   float wy=p.waffe==1&&p.rolle!=3?-(k[SY]+k[HY]):k[WY];
   tWaffe.t.rotation=root.rotation*Quaternion.Euler(k[WP]*Grad,wy*Grad,k[WZ]*Grad);
  }
  if(tPfeil!=null&&tWaffe!=null){
   bool an=spann>.05f;
   if(tPfeil.r.enabled!=an)tPfeil.r.enabled=an;
   if(an){ tPfeil.t.position=greif[0].position; tPfeil.t.rotation=tWaffe.t.rotation; }
  }
 }

 // ---------------------------------------------------------------- Aufräumen
 static void Weg(UnityEngine.Object o){
  if(o==null)return;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
 }
 static void Sofort(UnityEngine.Object o){ if(o!=null)UnityEngine.Object.DestroyImmediate(o); }

 public void Dispose(){
  if(!lebt)return;
  lebt=false;
  foreach(var t in teile){
   if(t.r!=null){ t.r.sharedMaterials=new Material[0]; }
   var mf=t.t!=null?t.t.GetComponent<MeshFilter>():null; if(mf!=null)mf.sharedMesh=null;
   Sofort(t.m);
  }
  teile.Clear();
  for(int i=0;i<mat.Length;i++){ Sofort(mat[i]); mat[i]=null; }
  if(root!=null){ root.SetParent(null,false); root.gameObject.SetActive(false); Weg(root.gameObject); }
  root=null;
 }

 // ---------------------------------------------------------------- Prüfung
 static void Pflicht(bool ok,string regel){ if(!ok)throw new InvalidOperationException("Reisefernfigur: "+regel); }

 static NetzFigur Fall(int id,string art,string rolle,string form,string waffe,string zeug,string[] satz){
  return new NetzFigur{id=id,art=art,rolle=rolle,form=form,waffe=waffe,zeug=zeug,satz=satz,hp=10,maxhp=10,name="P"+id};
 }

 static Bounds Huelle(Reisefernfigur f,Teil nur,bool ohneWaffe){
  bool erst=true; var b=new Bounds();
  foreach(var t in f.teile){
   if(nur!=null&&t!=nur)continue;
   if(ohneWaffe&&(t==f.tWaffe||t==f.tPfeil))continue;
   foreach(var q in t.m.vertices){ var w=t.t.TransformPoint(q); if(erst){ b=new Bounds(w,Vector3.zero); erst=false; } else b.Encapsulate(w); }
  }
  return b;
 }

 static float Tiefster(Teil a,Teil b){
  float m=float.MaxValue;
  foreach(var t in new[]{a,b})foreach(var q in t.m.vertices)m=Mathf.Min(m,t.t.TransformPoint(q).y);
  return m;
 }

 static float Beuge(Transform t){ return Mathf.DeltaAngle(0,t.localRotation.eulerAngles.x); }

 public static string Pruefen(){
  var shader=Shader.Find("Standard")??Shader.Find("Universal Render Pipeline/Lit");
  Pflicht(shader!=null,"kein Standard-Shader als Materialvorlage gefunden");
  var stoff=new Material(shader); var metall=new Material(shader);
  var eltern=new GameObject("Reisefernfigur-Prüfung");
  int faelle=0,maxTri=0,maxRend=0;
  int meshVor=Resources.FindObjectsOfTypeAll<Mesh>().Length,matVor=Resources.FindObjectsOfTypeAll<Material>().Length;
  try{
   bool nullBlock=false,gegnerBlock=false;
   try{ new Reisefernfigur(null,Fall(1,"held","krieger","m","klinge","platte",null),stoff,metall); }catch(ArgumentNullException){ nullBlock=true; }
   try{ new Reisefernfigur(eltern.transform,Fall(2,"gegner","krieger","m","klinge","platte",null),stoff,metall); }catch(ArgumentException){ gegnerBlock=true; }
   Pflicht(nullBlock,"fehlendes Elternobjekt wird nicht gemeldet");
   Pflicht(gegnerBlock,"Gegner wird nicht abgelehnt");
   Pflicht(eltern.transform.childCount==0,"abgelehnte Figur hinterlässt Objekte");

   var satz1=new[]{"glut.0","nebel.1","hirsch.2"};
   var liste=new List<NetzFigur>();
   string[] rollen={"magie","bogen","krieger"},waffen={"stab","bogen","klinge"},zeuge={"robe","leder","platte"};
   int nr=10;
   foreach(var form in new[]{"m","w"})for(int i=0;i<3;i++)liste.Add(Fall(nr++,"held",rollen[i],form,waffen[i],zeuge[i],i==1?null:satz1));
   foreach(var beruf in new[]{"bauer","mueller","baecker","fischer","schmied"})liste.Add(Fall(nr++,"bewohner",beruf,"m","","",null));
   liste.Add(Fall(nr++,"held","krieger","m","","reise",null));

   var signaturen=new HashSet<string>();
   float schulterMagie=0,schulterBogen=0,schulterKrieger=0,saumMagie=0,saumBogen=0;
   foreach(var n in liste){
    var f=new Reisefernfigur(eltern.transform,n,stoff,metall);
    string bez=n.art+" "+n.rolle+" "+n.form+" #"+n.id;
    faelle++;
    // C42.02 Budget
    int tri=0,verts=0; int rend=f.teile.Count;
    foreach(var t in f.teile){ for(int s=0;s<t.m.subMeshCount;s++)tri+=(int)(t.m.GetIndexCount(s)/3); verts+=t.m.vertexCount; }
    maxTri=Mathf.Max(maxTri,tri); maxRend=Mathf.Max(maxRend,rend);
    Pflicht(tri<=MaxDreiecke,bez+": "+tri+" Dreiecke über Budget "+MaxDreiecke);
    Pflicht(tri>=900,bez+": nur "+tri+" Dreiecke, Figur zu grob");
    Pflicht(rend<=MaxRenderer&&eltern.GetComponentsInChildren<MeshRenderer>(true).Length==rend,bez+": "+rend+" Renderer über Budget oder fremde Renderer");
    foreach(var t in f.teile){
     var nv=t.m.normals; var vv=t.m.vertices;
     Pflicht(nv.Length==vv.Length&&nv.Length>0,bez+": "+t.m.name+" ohne Normalen");
     for(int i=0;i<nv.Length;i++){
      Pflicht(!float.IsNaN(vv[i].x+vv[i].y+vv[i].z),bez+": "+t.m.name+" Vertex NaN");
      Pflicht(Mathf.Abs(nv[i].magnitude-1)<.05f,bez+": "+t.m.name+" Normale nicht normiert");
     }
     Pflicht(t.r.sharedMaterials.Length==t.m.subMeshCount,bez+": "+t.m.name+" Materialzahl passt nicht zu Submeshes");
     Pflicht(t.t.GetComponent<Collider>()==null,bez+": Collider vorhanden");
    }
    // Nur Kinder des Elternobjekts
    Pflicht(f.root.parent==eltern.transform,bez+": Wurzel nicht unter Eltern");
    // Ruhe: Fußpunkt, Größe, Gesicht +Z
    f.Tick("",0,0,0,0);
    var body=Huelle(f,null,true);
    float ymin=Tiefster(f.tUnter[0],f.tUnter[1]);
    Pflicht(Mathf.Abs(ymin)<.015f,bez+": Fußpunkt y="+ymin.ToString("F3"));
    Pflicht(body.max.y>1.55f&&body.max.y<1.95f,bez+": Körperhöhe "+body.max.y.ToString("F2")+" unplausibel");
    Pflicht(body.min.y>-.02f,bez+": Geometrie unter dem Boden");
    var kopf=f.tKopf; var idx=kopf.m.GetIndices(0); float zmax=-9,xz=0;
    var kv=kopf.m.vertices;
    foreach(int ix in idx)if(kv[ix].z>zmax){ zmax=kv[ix].z; xz=kv[ix].x; }
    Pflicht(zmax>.1f&&Mathf.Abs(xz)<.02f,bez+": Nase zeigt nicht nach +Z");
    Pflicht(kopf.r.sharedMaterials.Length>=3,bez+": Kopf ohne Frisur oder Kopfbedeckung");
    // komplett bekleidet: Haut nur an Kopf und Händen
    foreach(var t in f.teile){
     if(t==f.tKopf)continue;
     if(t.m.subMeshCount==0)continue;
     var ids=t.r.sharedMaterials; int haut=-1;
     for(int i=0;i<ids.Length;i++)if(ids[i]==f.mat[Haut])haut=i;
     if(haut<0)continue;
     bool arm=t==f.tFore[0]||t==f.tFore[1];
     Pflicht(arm,bez+": nackte Haut an "+t.m.name);
     var tv=t.m.vertices;
     foreach(int ix in t.m.GetIndices(haut))Pflicht(tv[ix].y<-.255f,bez+": nackte Haut am Unterarm oberhalb des Handgelenks");
    }
    // Waffe nach n.waffe, Bogen links
    int wa=n.waffe=="stab"?0:n.waffe=="bogen"?1:n.waffe=="klinge"?2:3;
    if(n.art=="held"){
     Pflicht((f.tWaffe!=null)==(wa<3),bez+": Waffe passt nicht zu n.waffe");
     if(wa<3){
      var wb=f.tWaffe.m.bounds; float h=wb.size.y;
      if(wa==0)Pflicht(h>1.5f,bez+": Stab zu kurz");
      if(wa==1){ Pflicht(h>1.0f&&h<1.4f,bez+": Bogenhöhe"); Pflicht(f.tWaffe.t.IsChildOf(f.fa[1])&&!f.tWaffe.t.IsChildOf(f.fa[0]),bez+": Bogen nicht in der linken Hand"); Pflicht(Mathf.Abs(wb.max.y)!=Mathf.Abs(wb.min.y),bez+": Bogen symmetrisch"); }
      if(wa==2){ Pflicht(h>.95f&&h<1.3f,bez+": Klingenlänge"); Pflicht(f.tWaffe.t.IsChildOf(f.fa[0]),bez+": Klinge nicht in der rechten Hand"); }
     }
    } else Pflicht(f.tWaffe!=null,bez+": Bewohner ohne Werkzeug");
    if(n.rolle=="bogen"){ Pflicht(f.tZub!=null&&f.tZub.m.bounds.min.z<-.2f,bez+": Köcher sitzt nicht am Rücken"); Pflicht(f.tPfeil!=null&&!f.tPfeil.r.enabled,bez+": Pfeil im Ruhezustand sichtbar"); }
    if(n.rolle=="krieger")Pflicht(f.tSchild!=null&&f.tSchild.t.IsChildOf(f.fa[1]),bez+": Schild fehlt");
    // C42.01 Schnittformen unterscheiden sich (Signatur ohne Rollenname)
    var tb=f.tTorso.m.bounds;
    string sig="";
    if(n.art=="held"&&n.form=="m"){
     if(n.rolle=="magie"){ schulterMagie=tb.size.x; saumMagie=f.tSaum.m.bounds.min.y; }
     if(n.rolle=="bogen"){ schulterBogen=tb.size.x; saumBogen=f.tSaum.m.bounds.min.y; }
     if(n.rolle=="krieger")schulterKrieger=tb.size.x;
    }
    if(n.form=="m")Pflicht(signaturen.Add(sig+"|"+tri+"|"+Mathf.RoundToInt(body.size.x*100)+"|"+Mathf.RoundToInt(f.tSaum.m.bounds.size.y*100)),bez+": Schnitt nicht von anderer Rolle unterscheidbar");
    // Gang: Gelenke, Bodenkontakt, Gegenschwung
    float knieMax=-9,knieMin=9,ellMax=-9,ellMin=9,hy0=9,hy1=-9,fuss0=9,fuss1=-9,springMax=0;
    var vor=new float[Kanaele];
    f.gehG=0; f.bauG=0;
    for(int i=0;i<=240;i++){
     float lz=i*.05f;
     f.Tick("lauf",lz,lz,0,1/60f);
     if(i>30){
      for(int s=0;s<2;s++){ float kb=Beuge(f.sh[s]),eb=-Beuge(f.fa[s]); knieMax=Mathf.Max(knieMax,kb); knieMin=Mathf.Min(knieMin,kb); ellMax=Mathf.Max(ellMax,eb); ellMin=Mathf.Min(ellMin,eb); }
      hy0=Mathf.Min(hy0,f.hips.localPosition.y); hy1=Mathf.Max(hy1,f.hips.localPosition.y);
      float fy=Tiefster(f.tUnter[0],f.tUnter[1]); fuss0=Mathf.Min(fuss0,fy); fuss1=Mathf.Max(fuss1,fy);
      for(int c=0;c<Kanaele;c++)if(c!=SW)springMax=Mathf.Max(springMax,Mathf.Abs(f.k[c]-vor[c]));
     }
     Array.Copy(f.k,vor,Kanaele);
    }
    Pflicht(knieMin>=-.5f,bez+": Knie überstreckt ("+knieMin.ToString("F1")+"°)");
    Pflicht(knieMax>25f,bez+": Knie beugt beim Gehen nicht ("+knieMax.ToString("F1")+"°)");
    Pflicht(ellMin>=-.5f&&ellMax>20f,bez+": Ellbogen beugt nicht oder überstreckt");
    Pflicht(hy1-hy0>.005f,bez+": Becken bewegt sich beim Gehen nicht");
    Pflicht(fuss0>-.02f&&fuss1<.03f,bez+": Fuß verlässt Bodenebene ("+fuss0.ToString("F3")+" bis "+fuss1.ToString("F3")+")");
    Pflicht(springMax<.45f,bez+": Gelenksprung "+springMax.ToString("F2")+" rad pro Bild");
    f.Tick("lauf",Gangzeit*.25f,0,0,.25f); f.Tick("lauf",Gangzeit*.25f,0,0,.25f);
    Pflicht(f.k[TR]>0&&f.k[TL]<0,bez+": Beine schwingen nicht gegenläufig");
    Pflicht(f.k[RF]<f.p.ruheRF&&f.k[LF]>f.p.ruheLF,bez+": Arme schwingen nicht gegen die Beine");
    // Schlag: Bewegung, weiche Übergänge, Rückkehr
    for(int i=0;i<500;i++)f.Tick("",0,5,0,.05f);
    var ruhe=new float[Kanaele]; Array.Copy(f.k,ruhe,Kanaele);
    Vector3 hand0=(f.tWaffe!=null?f.tWaffe.t:f.greif[0]).position,hand1=hand0; float weg=0;
    Array.Copy(f.k,vor,Kanaele); springMax=0;
    for(int i=1;i<=60;i++){
     float sz=i/60f*SchlagDauer; f.Tick("schlag",0,5,sz,1/60f);
     var q=(f.tWaffe!=null?f.tWaffe.t:f.greif[0]).position; weg=Mathf.Max(weg,(q-hand0).magnitude);
     for(int c=0;c<Kanaele;c++)springMax=Mathf.Max(springMax,Mathf.Abs(f.k[c]-vor[c])); Array.Copy(f.k,vor,Kanaele);
    }
    Pflicht(weg>.3f,bez+": Schlag bewegt die Waffenhand nur "+weg.ToString("F2")+" m");
    Pflicht(springMax<.6f,bez+": Schlag mit Sprung "+springMax.ToString("F2")+" rad pro Bild");
    for(int i=0;i<10;i++)f.Tick("",0,5,0,.016f);
    for(int c=0;c<Kanaele;c++)Pflicht(Mathf.Abs(f.k[c]-ruhe[c])<.02f,bez+": Kanal "+c+" kehrt nach dem Schlag nicht zur Ruhe zurück");
    // Bauen
    for(int i=0;i<60;i++)f.Tick("bau",0,i*.05f,0,.05f);
    Pflicht(f.k[SP]>.15f,bez+": Bauhaltung ohne Neigung");
    Pflicht(Mathf.Abs(Tiefster(f.tUnter[0],f.tUnter[1]))<.03f,bez+": Fuß beim Bauen nicht am Boden");
    // Allokationsfreiheit des Ticks
    for(int i=0;i<60;i++){ f.Tick("lauf",i*.05f,i*.05f,0,.016f); f.Tick("schlag",0,i*.05f,(i%14)*.05f+.001f,.016f); f.Tick("bau",0,i*.05f,0,.016f); }
    long m0=GC.GetTotalMemory(false);
    for(int i=0;i<600;i++){ f.Tick("lauf",i*.02f,i*.02f,0,.016f); f.Tick("schlag",0,i*.02f,(i%14)*.05f+.001f,.016f); f.Tick("bau",0,i*.02f,0,.016f); }
    long m1=GC.GetTotalMemory(false);
    Pflicht(m1-m0<8192,bez+": Tick allokiert ("+(m1-m0)+" Byte in 1800 Aufrufen)");
    f.Tick("lauf",float.NaN,float.PositiveInfinity,float.NaN,float.NaN);
    for(int c=0;c<Kanaele;c++)Pflicht(!float.IsNaN(f.k[c]),bez+": NaN-Eingabe verseucht Kanal "+c);
    f.Dispose(); f.Dispose(); f.Tick("lauf",1,1,0,.016f);
    Pflicht(eltern.transform.childCount==0,bez+": Wurzel hängt nach Dispose noch am Elternobjekt");
   }
   Pflicht(schulterKrieger>schulterBogen&&schulterBogen>schulterMagie,"Schulterbreite Krieger > Bogen > Magie verletzt");
   Pflicht(saumMagie<-.7f&&saumBogen>-.45f&&saumMagie<saumBogen,"Magie trägt keine bodenlange Robe oder Bogen einen zu langen Saum");
   // Satz färbt die Figur
   var satzA=new Reisefernfigur(eltern.transform,Fall(900,"held","krieger","m","klinge","platte",new[]{"glut.0","glut.1","glut.2"}),stoff,metall);
   var satzB=new Reisefernfigur(eltern.transform,Fall(900,"held","krieger","m","klinge","platte",new[]{"nebel.0","nebel.1","nebel.2"}),stoff,metall);
   Pflicht(satzA.mat[Band].color!=satzB.mat[Band].color&&satzA.mat[Besatz].color!=satzB.mat[Besatz].color,"n.satz ändert die Farben nicht");
   satzA.Dispose(); satzB.Dispose();
   var rest=Resources.FindObjectsOfTypeAll<Mesh>().Length-meshVor;
   var matRest=Resources.FindObjectsOfTypeAll<Material>().Length-matVor;
   Pflicht(rest<=0,"Mesh-Leck: "+rest+" Meshes bleiben nach Dispose");
   Pflicht(matRest<=0,"Material-Leck: "+matRest+" Materialien bleiben nach Dispose");
  } finally {
   Sofort(eltern); Sofort(stoff); Sofort(metall);
  }
  return "Reisefernfigur ok: "+faelle+" Fälle, max "+maxTri+" Dreiecke, max "+maxRend+" Renderer";
 }
}
}
