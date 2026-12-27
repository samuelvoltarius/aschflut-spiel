using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Darstellung des Grubenbaus (nur Sicht). Huelle: Grubenbau.BauGeometrie liefert je Flaeche vier eigene Ecken mit Windung zum Gang;
// sie wird hier fein unterteilt (Rand fest, nur innere Punkte versetzt, also dicht) und mit Vertexfarben variiert. Einbauten:
// Stuetzrahmen nur dort, wo gestuetzt ist, Wasser, Adern je Stoff, Halden an der Front, Lager am Mundloch.
// Liest nur oeffentliche Abfragen des Grubenbau, aendert keinen Bestand, legt keine Kollision an. Unity-Raum Vector3(x,h,-z) wie
// Grubenbau.ZuUnity; die Wurzel liegt mit Identitaet unter dem Eltern-Transform. Eine Instanz besitzt 2 Meshes, 9 Materialien
// (Shader Aschflut/Kammer) und eine Wurzel; Dispose gibt alles frei. Neuaufbau nur bei geaenderter Sicht, Meshes werden wiederverwendet.
public sealed class Grubenbild : IDisposable {
 public const float Takt=0.25f;     // Mindestabstand der gedrosselten Pruefung in Aktualisiere(dt)
 public const int MaxHalde=14;      // sichtbare Brocken je Haldenstoff an der Front
 public const int MaxLager=24;      // sichtbare Brocken je Lagerstoff am Mundloch
 const int SubHolz=0, SubWasser=1, SubStoff=2, SubAnzahl=8;
 const float NaesseSicht=4f, FlutSicht=9f;
 const int MaxU=4, MaxW=6;
 const int ArtStuetze=1, ArtHalde=2, ArtWasser=3, ArtAderErk=4, ArtAderFrei=5, ArtAderLeer=6, ArtAbraum=7, ArtErz=8;
 static readonly Vector3[] Farbe={ new Vector3(.20f,.18f,.155f), new Vector3(.26f,.10f,.06f), new Vector3(.16f,.38f,.26f),
  new Vector3(.60f,.62f,.66f), new Vector3(.74f,.72f,.68f), new Vector3(.58f,.72f,.84f) };
 static readonly float[] Streu={.6f,.9f,.8f,.5f,.25f,.2f};
 static readonly int[] Fx={0,2,6,4, 1,5,7,3, 0,4,5,1, 2,3,7,6, 0,1,3,2, 4,6,7,5};
 static readonly Vector3 NassFarbe=new Vector3(.07f,.055f,.045f), WasserFarbe=new Vector3(.03f,.045f,.052f), HolzFarbe=new Vector3(.36f,.235f,.125f);

 static int lebendMaterial, lebendMesh;
 public static int LebendeMaterialien{ get{ return lebendMaterial; } }
 public static int LebendeMeshes{ get{ return lebendMesh; } }

 readonly Grubenbau bau;
 readonly Netz huelle=new Netz(1), ein=new Netz(SubAnzahl);
 readonly Material[] mat=new Material[9];     // 0 Fels; 1..8 = Einbauten-Submesh 0..7 (Holz, Wasser/Naesse, Stoff 0..5)
 readonly List<Vector3> gv=new List<Vector3>(); readonly List<int> gt=new List<int>();
 readonly List<GrubenSicht> sicht=new List<GrubenSicht>();
 readonly List<Vector3> endP=new List<Vector3>(), endF=new List<Vector3>();
 readonly Vector3[] gp=new Vector3[(MaxU+1)*(MaxW+1)]; readonly int[] gi=new int[(MaxU+1)*(MaxW+1)];
 readonly Vector3[] ec=new Vector3[8];
 int[] prv=new int[5], cur=new int[5], ring=new int[10];
 int[] abStamm=new int[0], abIndex=new int[0], abSeite=new int[0];
 readonly int[] aderBr=new int[6];
 Transform wurzel; Mesh meshH, meshE; MeshRenderer rendH, rendE;
 uint geoSig, objSig; bool gebaut, entsorgt; float takt;
 int matAnz, meshAnz, nHuelle, nObjekt, dreiH, dreiE, rahmen, portal, pfuetzen, baender, zonen, anrisse, narben, halden, lager;
 Vector2 richtung; bool richtungGesetzt;

 public Grubenbild(Grubenbau bau,Transform eltern):this(bau,eltern,Daten.Effekt("Kammer")){}
 public Grubenbild(Grubenbau bau,Transform eltern,Shader shader){
  if(bau==null) throw new ArgumentNullException("bau");
  if(shader==null) throw new ArgumentNullException("shader");
  this.bau=bau;
  try{ Aufbau(eltern,shader); Aktualisiere(); } catch{ Dispose(); throw; }
 }

 // ---------- oeffentliche Abfragen ----------
 public Transform Wurzel{ get{ return wurzel; } }
 public Mesh HuellMesh{ get{ return meshH; } }
 public Mesh EinbautenMesh{ get{ return meshE; } }
 public bool Sichtbar{ get{ return wurzel!=null&&wurzel.gameObject.activeSelf; } set{ if(wurzel!=null) wurzel.gameObject.SetActive(value); } }
 public int MaterialAnzahl{ get{ return matAnz; } }
 public int MeshAnzahl{ get{ return meshAnz; } }
 public int HuelleNeubauten{ get{ return nHuelle; } }
 public int ObjektNeubauten{ get{ return nObjekt; } }
 public int HuelleDreiecke{ get{ return dreiH; } }
 public int EinbautenDreiecke{ get{ return dreiE; } }
 public int Dreiecke{ get{ return dreiH+dreiE; } }
 public int Rahmen{ get{ return rahmen; } }            // Stuetzrahmen im Gang (ohne Portal)
 public int Portal{ get{ return portal; } }            // Stuetzrahmen am Mundloch (0 oder 1)
 public int Pfuetzen{ get{ return pfuetzen; } }
 public int WasserBaender{ get{ return baender; } }
 public int FeuchteZonen{ get{ return zonen; } }
 public int Anrisse{ get{ return anrisse; } }          // erkundete, noch nicht freigelegte Adern
 public int Narben{ get{ return narben; } }            // freigelegte, ausgeraeumte Adern
 public int HaldenBrocken{ get{ return halden; } }
 public int LagerBrocken{ get{ return lager; } }
 public int AderBrocken(GrubenStoff stoff){ int i=(int)stoff; return i<0||i>5?0:aderBr[i]; }
 // Nur fuer den Eingang, solange der erste Gang noch keinen Meter hat: Welt x/z-Richtung wie bei Grubenbau.Neu.
 // Ohne Angabe wird sie aus der Eisenader-Kette gelesen (Abweichung wenige Grad).
 public Vector2 MundlochRichtung{
  get{ return richtungGesetzt?richtung:Richtung0(); }
  set{ if(value.sqrMagnitude>1e-6f){ richtung=value.normalized; richtungGesetzt=true; } }
 }

 // ---------- Aktualisieren ----------
 // Sofortige Pruefung; true, wenn neu gezeichnet wurde. Kostet O(Punkte+Adern) und erzeugt kleinen Muell (Grubenbau.Sicht);
 // nach abgeschlossenen Arbeitsschritten, nach Laden und Gebietswechsel rufen.
 public bool Aktualisiere(){
  if(entsorgt) return false;
  uint g=GeoSig(); bau.Sicht(sicht); uint o=ObjSig(g);
  bool geo=!gebaut||g!=geoSig, obj=geo||o!=objSig;
  if(!obj) return false;
  geoSig=g; objSig=o; gebaut=true;
  if(geo) BauHuelle();
  BauEinbauten();
  return true;
 }
 // Fuer jeden Frame: dt = Time.unscaledDeltaTime (pausefest). Prueft hoechstens alle Takt Sekunden.
 public bool Aktualisiere(float dt){
  if(entsorgt) return false;
  takt+=dt>0f?dt:0f;
  if(gebaut&&takt<Takt) return false;
  takt=0f; return Aktualisiere();
 }
 public bool Neuzeichnen(){ if(entsorgt) return false; gebaut=false; return Aktualisiere(); }

 public void Dispose(){
  if(entsorgt) return;
  entsorgt=true;
  if(wurzel!=null){ Daten.Entferne(wurzel.gameObject); wurzel=null; }
  for(int i=0;i<mat.Length;i++) if(mat[i]!=null){ Daten.Entferne(mat[i]); mat[i]=null; lebendMaterial--; matAnz--; }
  if(meshH!=null){ Daten.Entferne(meshH); meshH=null; lebendMesh--; meshAnz--; }
  if(meshE!=null){ Daten.Entferne(meshE); meshE=null; lebendMesh--; meshAnz--; }
  rendH=null; rendE=null;
 }

 // ---------- Aufbau der Objekte ----------
 void Aufbau(Transform eltern,Shader sh){
  var go=new GameObject("Grubenbild"); wurzel=go.transform;
  if(eltern!=null){ wurzel.SetParent(eltern,false); go.layer=eltern.gameObject.layer; }
  Stoff(0,"Fels",sh,0f,.93f,0f); Stoff(1,"Holz",sh,0f,.82f,0f); Stoff(2,"Naesse und Wasser",sh,0f,.12f,4f);
  Stoff(3,"Abraum",sh,0f,.95f,0f); Stoff(4,"Eisenerz",sh,.35f,.55f,0f); Stoff(5,"Kupfererz",sh,.45f,.42f,0f);
  Stoff(6,"Silbererz",sh,.9f,.26f,0f); Stoff(7,"Quarz",sh,0f,.38f,0f); Stoff(8,"Bergkristall",sh,0f,.12f,0f);
  meshH=NeuesMesh("Grubenbild Huelle"); meshE=NeuesMesh("Grubenbild Einbauten");
  var em=new Material[SubAnzahl]; for(int i=0;i<SubAnzahl;i++) em[i]=mat[1+i];
  rendH=Kind("Huelle",meshH,new Material[]{mat[0]}); rendE=Kind("Einbauten",meshE,em);
 }
 void Stoff(int i,string name,Shader sh,float metall,float rau,float modus){
  var m=new Material(sh); m.name="Grubenbild "+name;
  m.SetVector("_Dye",new Vector4(1f,1f,1f,1f)); m.SetVector("_Param",new Vector4(metall,rau,modus,1f));
  mat[i]=m; lebendMaterial++; matAnz++;
 }
 Mesh NeuesMesh(string name){ var m=new Mesh(); m.name=name; m.MarkDynamic(); lebendMesh++; meshAnz++; return m; }
 MeshRenderer Kind(string name,Mesh me,Material[] ms){
  var go=new GameObject(name); go.transform.SetParent(wurzel,false); go.layer=wurzel.gameObject.layer;
  go.AddComponent<MeshFilter>().sharedMesh=me;
  var r=go.AddComponent<MeshRenderer>(); r.sharedMaterials=ms;
  r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided; r.receiveShadows=true;
  r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
  return r;
 }
 static void Setze(Mesh me,Netz m,int subs){
  me.Clear();
  me.indexFormat=m.pos.Count>60000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
  me.SetVertices(m.pos); me.SetNormals(m.nor); me.SetColors(m.kol); me.SetUVs(0,m.tex);
  me.subMeshCount=subs;
  for(int i=0;i<subs;i++) me.SetTriangles(m.t[i],i,false);
  me.RecalculateBounds();
 }

 // ---------- Zustandskennung (Neuaufbau nur bei Aenderung) ----------
 static int Art(string a){
  switch(a){
   case "Stuetze": return ArtStuetze; case "Halde": return ArtHalde; case "Wasser": return ArtWasser;
   case "AderErkundet": return ArtAderErk; case "AderFrei": return ArtAderFrei; case "AderLeer": return ArtAderLeer;
   case "Abraumhalde": return ArtAbraum; case "Erzlager": return ArtErz;
  }
  return 0;
 }
 static int WasserStufe(float w){ if(!(w>.3f)) return 0; return Mathf.Clamp(Mathf.RoundToInt(w*2f),1,40); }
 uint GeoSig(){
  unchecked {
   uint h=2166136261u; int n=bau.FrontAnzahl; h=(h^(uint)n)*16777619u;
   for(int j=0;j<n;j++){
    int c=bau.PunktAnzahl(j); h=(h^(uint)c)*16777619u;
    for(int i=0;i<c;i++){
     Vector3 p=bau.PunktWelt(j,i);
     h=(h^(uint)Mathf.RoundToInt(p.x*100f))*16777619u; h=(h^(uint)Mathf.RoundToInt(p.y*100f))*16777619u; h=(h^(uint)Mathf.RoundToInt(p.z*100f))*16777619u;
    }
   }
   Vector3 m=bau.MundlochWelt;
   h=(h^(uint)Mathf.RoundToInt(m.x*100f))*16777619u; h=(h^(uint)Mathf.RoundToInt(m.y*100f))*16777619u; h=(h^(uint)Mathf.RoundToInt(m.z*100f))*16777619u;
   if(bau.PunktAnzahl(0)<2){ Vector2 r=MundlochRichtung; h=(h^(uint)Mathf.RoundToInt(r.x*1000f))*16777619u; h=(h^(uint)Mathf.RoundToInt(r.y*1000f))*16777619u; }
   return h;
  }
 }
 uint ObjSig(uint g){
  unchecked {
   uint h=g^0x9E3779B9u; int n=bau.FrontAnzahl;
   for(int j=0;j<n;j++){ h=(h^(uint)bau.Gestuetzt(j))*16777619u; h=(h^(uint)WasserStufe(bau.Wasser(j)))*16777619u; }
   for(int i=0;i<sicht.Count;i++){
    GrubenSicht s=sicht[i]; int a=Art(s.art);
    if(a==0||a==ArtWasser||a==ArtStuetze) continue;
    h=(h^(uint)a)*16777619u; h=(h^(uint)s.stoff)*16777619u; h=(h^(uint)s.menge)*16777619u;
    h=(h^(uint)Mathf.RoundToInt(s.pos.x*100f))*16777619u; h=(h^(uint)Mathf.RoundToInt(s.pos.y*100f))*16777619u; h=(h^(uint)Mathf.RoundToInt(s.pos.z*100f))*16777619u;
   }
   return h;
  }
 }
 Vector2 Richtung0(){
  int ia=-1,ib=-1;
  for(int i=0;i<bau.AderAnzahl;i++){ if(bau.Ader(i).strang!=0) continue; if(ia<0) ia=i; ib=i; }
  if(ia>=0&&ib>ia){ Vector3 d=bau.Ader(ib).pos-bau.Ader(ia).pos; Vector2 v=new Vector2(d.x,d.z); if(v.sqrMagnitude>1e-6f) return v.normalized; }
  return Vector2.right;
 }

 // ---------- Rauschen und Farben ----------
 static uint Mix(uint h){ unchecked{ h^=h>>16; h*=0x7feb352du; h^=h>>15; h*=0x846ca68bu; h^=h>>16; return h; } }
 static uint Ha(int a,int b,int c,uint s){ unchecked{ return Mix((uint)a*73856093u^(uint)b*19349663u^(uint)c*83492791u^s*2654435761u); } }
 static float F(uint h){ return (h&0xFFFFFFu)/16777216f; }
 static float Rausch(float x,float y,float z,uint s){
  int xi=Mathf.FloorToInt(x),yi=Mathf.FloorToInt(y),zi=Mathf.FloorToInt(z);
  float fx=x-xi,fy=y-yi,fz=z-zi; fx=fx*fx*(3f-2f*fx); fy=fy*fy*(3f-2f*fy); fz=fz*fz*(3f-2f*fz);
  float a=Mathf.Lerp(F(Ha(xi,yi,zi,s)),F(Ha(xi+1,yi,zi,s)),fx), b=Mathf.Lerp(F(Ha(xi,yi+1,zi,s)),F(Ha(xi+1,yi+1,zi,s)),fx);
  float c=Mathf.Lerp(F(Ha(xi,yi,zi+1,s)),F(Ha(xi+1,yi,zi+1,s)),fx), d=Mathf.Lerp(F(Ha(xi,yi+1,zi+1,s)),F(Ha(xi+1,yi+1,zi+1,s)),fx);
  return Mathf.Lerp(Mathf.Lerp(a,b,fy),Mathf.Lerp(c,d,fy),fz);
 }
 // Der Shader quadriert Vertexfarben; hier wird der lineare Zielwert abgelegt (Wurzel). Alpha 0 = kein Leuchten.
 static byte B(float x){ return (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f,x))*255f),0,255); }
 static Color32 Kol(float r,float g,float b){ return new Color32(B(r),B(g),B(b),0); }
 static Color32 K(Vector3 c,float f){ return Kol(c.x*f,c.y*f,c.z*f); }
 static Color32 Kn(Vector3 c,float s,Vector3 p,uint seed,float amp){
  return K(c,s*(1f+amp*(Rausch(p.x*17f,p.y*17f,p.z*17f,seed)-.5f)*2f));
 }
 static Vector2 Uv(Vector3 p,Vector3 n){ return Mathf.Abs(n.y)>.5f?new Vector2(p.x*.5f,p.z*.5f):new Vector2((p.x+p.z)*.5f,p.y*.5f); }
 static Vector3 U(Grubenbau g,int j,int i){ return Grubenbau.ZuUnity(g.PunktWelt(j,i)); }
 Vector3 U(int j,int i){ return Grubenbau.ZuUnity(bau.PunktWelt(j,i)); }

 // ---------- Netzpuffer und Grundformen ----------
 sealed class Netz {
  public readonly List<Vector3> pos=new List<Vector3>(), nor=new List<Vector3>();
  public readonly List<Color32> kol=new List<Color32>();
  public readonly List<Vector2> tex=new List<Vector2>();
  public readonly List<int>[] t;
  public Netz(int sub){ t=new List<int>[sub]; for(int i=0;i<sub;i++) t[i]=new List<int>(); }
  public void Leer(){ pos.Clear(); nor.Clear(); kol.Clear(); tex.Clear(); for(int i=0;i<t.Length;i++) t[i].Clear(); }
  public int P(Vector3 p,Vector3 n,Color32 k,Vector2 u){ pos.Add(p); nor.Add(n); kol.Add(k); tex.Add(u); return pos.Count-1; }
  public int Dreiecke(){ int k=0; for(int i=0;i<t.Length;i++) k+=t[i].Count/3; return k; }
  // Unity: Vorderseite im Uhrzeigersinn, Normale = Cross(b-a,c-a). Flaechenlose Dreiecke werden verworfen.
  public void Tri(int sub,int a,int b,int c,Vector3 vorn){
   Vector3 g=Vector3.Cross(pos[b]-pos[a],pos[c]-pos[a]);
   if(g.sqrMagnitude<1e-12f) return;
   var l=t[sub];
   if(Vector3.Dot(g,vorn)>=0f){ l.Add(a); l.Add(b); l.Add(c); } else { l.Add(a); l.Add(c); l.Add(b); }
  }
 }
 // Ebenes Dreieck / Viereck (Ring a,b,c,d); aussen = gewuenschte Vorderseite.
 static void Dr(Netz m,int sub,Vector3 a,Vector3 b,Vector3 c,Vector3 aussen,Color32 ka,Color32 kb,Color32 kc){
  Vector3 n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-12f) return;
  n.Normalize(); if(Vector3.Dot(n,aussen)<0f) n=-n;
  int i0=m.P(a,n,ka,Uv(a,n)), i1=m.P(b,n,kb,Uv(b,n)), i2=m.P(c,n,kc,Uv(c,n));
  m.Tri(sub,i0,i1,i2,n);
 }
 static void Fl(Netz m,int sub,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 aussen,Color32 ka,Color32 kb,Color32 kc,Color32 kd){
  Vector3 n=Vector3.Cross(c-a,d-b); if(n.sqrMagnitude<1e-12f) return;
  n.Normalize(); if(Vector3.Dot(n,aussen)<0f) n=-n;
  int i0=m.P(a,n,ka,Uv(a,n)), i1=m.P(b,n,kb,Uv(b,n)), i2=m.P(c,n,kc,Uv(c,n)), i3=m.P(d,n,kd,Uv(d,n));
  m.Tri(sub,i0,i1,i2,n); m.Tri(sub,i0,i2,i3,n);
 }
 // Kantholz: ex, ey, ez sind halbe Kantenvektoren.
 static void Quader(Netz m,int sub,Vector3 c,Vector3 ex,Vector3 ey,Vector3 ez,Vector3 col,float streu,uint seed){
  for(int ax=0;ax<3;ax++) for(int sg=-1;sg<=1;sg+=2){
   Vector3 nA=ax==0?ex:(ax==1?ey:ez), uA=ax==0?ey:(ax==1?ez:ex), vA=ax==0?ez:(ax==1?ex:ey);
   Vector3 f=c+nA*sg; float s=1f+streu*(F(Ha(ax,sg,0,seed))-.5f)*2f;
   Vector3 p0=f-uA-vA,p1=f+uA-vA,p2=f+uA+vA,p3=f-uA+vA;
   Fl(m,sub,p0,p1,p2,p3,nA*sg,Kn(col,s,p0,seed,.12f),Kn(col,s,p1,seed,.12f),Kn(col,s,p2,seed,.12f),Kn(col,s,p3,seed,.12f));
  }
 }
 // Sechs- oder mehrseitiger, verjuengter Stab; kappen: 1 unten, 2 oben flach; spitze>0: Pyramide an b.
 static void Rohr(Netz m,int sub,Vector3 a,Vector3 b,float ra,float rb,int seiten,Vector3 ca,Vector3 cb,uint seed,int kappen,float spitze){
  Vector3 ax=b-a; float len=ax.magnitude; if(len<1e-4f) return; ax/=len;
  Vector3 hilf=Mathf.Abs(ax.y)<.9f?Vector3.up:Vector3.right;
  Vector3 e1=Vector3.Cross(ax,hilf).normalized, e2=Vector3.Cross(ax,e1);
  float rot=F(Mix(seed))*6.2832f, dw=6.2832f/seiten;
  for(int i=0;i<seiten;i++){
   Vector3 d0=e1*Mathf.Cos(rot+i*dw)+e2*Mathf.Sin(rot+i*dw), d1=e1*Mathf.Cos(rot+(i+1)*dw)+e2*Mathf.Sin(rot+(i+1)*dw);
   float s=.82f+.3f*F(Ha(i,0,0,seed));
   Vector3 q0=a+d0*ra,q1=a+d1*ra,q2=b+d1*rb,q3=b+d0*rb, aus=d0+d1;
   Color32 k0=K(ca,s), k1=K(cb,s*(.9f+.2f*F(Ha(i,1,0,seed))));
   Fl(m,sub,q0,q1,q2,q3,aus,k0,k0,k1,k1);
   if(spitze>0f) Dr(m,sub,q3,q2,b+ax*spitze,aus+ax*.5f,k1,k1,K(cb,1.12f));
   else if((kappen&2)!=0) Dr(m,sub,b,q3,q2,ax,K(cb,1.2f),K(cb,1.2f),K(cb,1.2f));
   if((kappen&1)!=0) Dr(m,sub,a,q1,q0,-ax,K(ca,.7f),K(ca,.7f),K(ca,.7f));
  }
 }
 // Jittrierter Brocken; up ist seine kurze Achse (Boden: Vector3.up, Wand: Wandnormale).
 void Brocken(Netz m,int sub,Vector3 c,Vector3 up,float sz,uint seed,Vector3 col,float streu){
  Vector3 hilf=Mathf.Abs(up.y)<.9f?Vector3.up:Vector3.right;
  Vector3 t1=Vector3.Cross(up,hilf).normalized, t2=Vector3.Cross(up,t1);
  float rot=F(Ha(1,0,0,seed))*6.2832f;
  Vector3 a1=t1*Mathf.Cos(rot)+t2*Mathf.Sin(rot), a2=Vector3.Cross(up,a1);
  float sx=sz*(.55f+.35f*F(Ha(2,0,0,seed))), sy=sz*(.4f+.3f*F(Ha(3,0,0,seed))), sw=sz*(.55f+.35f*F(Ha(4,0,0,seed)));
  for(int i=0;i<8;i++){
   float j=.78f+.4f*F(Ha(10+i,0,0,seed));
   ec[i]=c+a1*(((i&1)!=0?1f:-1f)*sx*j)+up*(((i&2)!=0?1f:-1f)*sy*j)+a2*(((i&4)!=0?1f:-1f)*sw*j);
  }
  for(int f=0;f<6;f++){
   Vector3 od=f==0?-a1:(f==1?a1:(f==2?-up:(f==3?up:(f==4?-a2:a2))));
   float sh=f==3?1.12f:(f==2?.6f:.95f); int o=f*4;
   Fl(m,sub,ec[Fx[o]],ec[Fx[o+1]],ec[Fx[o+2]],ec[Fx[o+3]],od,
    Kn(col,sh,ec[Fx[o]],seed,streu),Kn(col,sh,ec[Fx[o+1]],seed,streu),Kn(col,sh,ec[Fx[o+2]],seed,streu),Kn(col,sh,ec[Fx[o+3]],seed,streu));
  }
 }

 // ---------- Huelle ----------
 void EndenSammeln(){
  endP.Clear(); endF.Clear();
  int n=bau.FrontAnzahl;
  for(int j=0;j<n;j++){
   int c=bau.PunktAnzahl(j); if(c<2) continue;
   Vector3 e=U(j,c-1), f=e-U(j,c-2); f.y=0f; if(f.sqrMagnitude<1e-8f) f=Vector3.forward;
   endP.Add(e); endF.Add(f.normalized);
  }
 }
 float Frisch(Vector3 p){
  float f=0f;
  for(int e=0;e<endP.Count;e++){ float d=(p-endP[e]).magnitude; f=Mathf.Max(f,1f-d/2.5f); }
  return Mathf.Clamp01(f);
 }
 void BauHuelle(){
  gv.Clear(); gt.Clear(); bau.BauGeometrie(gv,gt);
  huelle.Leer(); nHuelle++;
  EndenSammeln();
  int q=gv.Count/4;
  for(int k=0;k<q;k++) Raster(k*4,k);
  Setze(meshH,huelle,1); dreiH=huelle.Dreiecke();
 }
 // Eine Flaeche aus BauGeometrie (Ring a,b,c,d, Windung zum Gang) in Zellen teilen. Randpunkte bleiben exakt, damit die Huelle
 // dicht bleibt und zur Kollision passt; nur innere Punkte werden um hoechstens wenige Zentimeter versetzt.
 // klasse: 0 Stoss, 1 Sohle, 2 Firste, 3 Ortsbrust (Kappe am Ende).
 void Raster(int o,int k){
  Vector3 a=gv[o],b=gv[o+1],c=gv[o+2],d=gv[o+3];
  int t0=k*6; if(t0+2>=gt.Count) return;
  Vector3 nf=Vector3.Cross(gv[gt[t0+1]]-gv[gt[t0]],gv[gt[t0+2]]-gv[gt[t0]]);
  if(nf.sqrMagnitude<1e-10f) return;
  nf.Normalize();
  Vector3 cen=(a+b+c+d)*.25f; int kl=nf.y>.7f?1:(nf.y<-.7f?2:0);
  if(kl==0){
   Vector3 nh=new Vector3(nf.x,0f,nf.z).normalized;
   for(int e=0;e<endP.Count;e++){
    Vector3 dv=cen-endP[e]; dv.y=0f;
    if(dv.magnitude<.9f&&Mathf.Abs(Vector3.Dot(nh,endF[e]))>.6f){ kl=3; break; }
   }
  }
  float l1=Mathf.Max((b-a).magnitude,(c-d).magnitude), l2=Mathf.Max((d-a).magnitude,(c-b).magnitude);
  int nu=Mathf.Clamp(Mathf.CeilToInt(l1/.35f),1,MaxU), nw=Mathf.Clamp(Mathf.CeilToInt(l2/.45f),1,MaxW);
  for(int iu=0;iu<=nu;iu++) for(int iw=0;iw<=nw;iw++){
   float u=iu/(float)nu, w=iw/(float)nw;
   Vector3 p=Vector3.Lerp(Vector3.Lerp(a,b,u),Vector3.Lerp(d,c,u),w);
   if(iu>0&&iu<nu&&iw>0&&iw<nw){
    float z=Rausch(p.x*2.3f,p.y*2.3f,p.z*2.3f,11u)*.65f+Rausch(p.x*5.9f,p.y*5.9f,p.z*5.9f,17u)*.35f;
    p+=nf*(kl==1?.015f*(2f*z-1f):.055f*(2f*z-1.3f));
   }
   gp[iu*(nw+1)+iw]=p;
  }
  for(int iu=0;iu<=nu;iu++) for(int iw=0;iw<=nw;iw++){
   int ix=iu*(nw+1)+iw; Vector3 p=gp[ix], nr=nf;
   if(iu>0&&iu<nu&&iw>0&&iw<nw){
    Vector3 du=gp[Mathf.Min(iu+1,nu)*(nw+1)+iw]-gp[Mathf.Max(iu-1,0)*(nw+1)+iw];
    Vector3 dwv=gp[iu*(nw+1)+Mathf.Min(iw+1,nw)]-gp[iu*(nw+1)+Mathf.Max(iw-1,0)];
    Vector3 g=Vector3.Cross(du,dwv); if(Vector3.Dot(g,nf)<0f) g=-g;
    if(g.sqrMagnitude>1e-12f) nr=g.normalized;
   }
   float u=iu/(float)nu, w=iw/(float)nw;
   float e=Mathf.Min(w,1f-w)*l2; if(kl==3) e=Mathf.Min(e,Mathf.Min(u,1f-u)*l1);
   float ao=.7f+.3f*Mathf.Clamp01(e/.4f);
   gi[ix]=huelle.P(p,nr,FelsFarbe(kl,p,ao,Frisch(p)),new Vector2(u*l1*.5f,w*l2*.5f));
  }
  for(int iu=0;iu<nu;iu++) for(int iw=0;iw<nw;iw++){
   int i00=gi[iu*(nw+1)+iw], i10=gi[(iu+1)*(nw+1)+iw], i11=gi[(iu+1)*(nw+1)+iw+1], i01=gi[iu*(nw+1)+iw+1];
   if(((iu+iw)&1)==0){ huelle.Tri(0,i00,i10,i11,nf); huelle.Tri(0,i00,i11,i01,nf); }
   else { huelle.Tri(0,i00,i10,i01,nf); huelle.Tri(0,i10,i11,i01,nf); }
  }
 }
 static Color32 FelsFarbe(int kl,Vector3 p,float ao,float frisch){
  Vector3 b=kl==1?new Vector3(.17f,.135f,.10f):(kl==2?new Vector3(.12f,.11f,.10f):(kl==3?new Vector3(.27f,.25f,.23f):new Vector3(.22f,.195f,.17f)));
  float f=.72f+.56f*Rausch(p.x*1.3f,p.y*1.3f,p.z*1.3f,3u);
  if(kl!=1){ float band=.5f+.5f*Mathf.Sin(p.y*6.5f+2.2f*Rausch(p.x*.7f,p.y*.7f,p.z*.7f,5u)); f*=.88f+.24f*band; }
  float st=Rausch(p.x*3.7f,p.y*3.7f,p.z*3.7f,23u);
  if(st>.74f){ float k=Mathf.Clamp01((st-.74f)*6f); b=Vector3.Lerp(b,new Vector3(b.x*1.5f,b.y*.95f,b.z*.7f),k); }
  if(kl==1&&Rausch(p.x*9f,p.y*9f,p.z*9f,29u)>.72f) f*=1.28f;
  if(kl==3) f*=.93f+.12f*Mathf.Abs(Mathf.Sin((p.x+p.z)*23f+p.y*5f));
  f*=(1f+.3f*frisch)*ao;
  return Kol(b.x*f,b.y*f,b.z*f);
 }

 // ---------- Einbauten ----------
 // Frame wie in BauGeometrie: fw = Gangrichtung (Unity), r = rechts, P = Sohle an Punkt i.
 bool Achse(int j,int i,out Vector3 P,out Vector3 fw,out Vector3 r){
  P=Vector3.zero; fw=Vector3.forward; r=Vector3.right;
  int n=bau.PunktAnzahl(j); if(i<0||i>=n) return false;
  P=U(j,i);
  if(n<2){ Vector2 d0=MundlochRichtung; fw=new Vector3(d0.x,0f,-d0.y); }
  else {
   Vector3 d=i==0?bau.PunktWelt(j,1)-bau.PunktWelt(j,0):(i==n-1?bau.PunktWelt(j,n-1)-bau.PunktWelt(j,n-2):bau.PunktWelt(j,i+1)-bau.PunktWelt(j,i-1));
   fw=new Vector3(d.x,0f,-d.z); if(fw.sqrMagnitude<1e-8f) fw=Vector3.forward;
  }
  fw.Normalize(); r=new Vector3(fw.z,0f,-fw.x); return true;
 }
 // Abzweige wie in BauGeometrie: Ast b hat ab dem zweiten Punkt eine Oeffnung in der Wand seines Stammes bei Punkt abIndex.
 void Abzweige(){
  int n=bau.FrontAnzahl; abStamm=new int[n]; abIndex=new int[n]; abSeite=new int[n];
  for(int b=0;b<n;b++) abStamm[b]=-1;
  for(int b=1;b<n;b++){
   if(bau.PunktAnzahl(b)<2) continue;
   Vector3 wp=bau.PunktWelt(b,0); bool gef=false;
   for(int t=0;t<b&&!gef;t++){
    int c=bau.PunktAnzahl(t);
    for(int i=1;i<c-1;i++){
     if((bau.PunktWelt(t,i)-wp).sqrMagnitude>=1e-8f) continue;
     Vector3 P,fw,r; if(!Achse(t,i,out P,out fw,out r)) continue;
     Vector3 bd=U(b,1)-U(b,0);
     abStamm[b]=t; abIndex[b]=i; abSeite[b]=Vector3.Dot(r,bd)>0f?1:-1; gef=true; break;
    }
   }
  }
 }
 void BauEinbauten(){
  ein.Leer(); nObjekt++;
  rahmen=0; portal=0; pfuetzen=0; baender=0; zonen=0; anrisse=0; narben=0; halden=0; lager=0;
  for(int i=0;i<aderBr.Length;i++) aderBr[i]=0;
  Abzweige(); BauPortal();
  int n=bau.FrontAnzahl;
  for(int j=0;j<n;j++){
   int g=bau.Gestuetzt(j), c=bau.PunktAnzahl(j);
   for(int i=1;i<=g&&i<c;i++) StuetzRahmen(j,i);
   WasserBild(j);
  }
  for(int i=0;i<sicht.Count;i++){
   GrubenSicht s=sicht[i]; int a=Art(s.art);
   if(a==ArtHalde) Halde(s);
   else if(a==ArtAderErk||a==ArtAderFrei||a==ArtAderLeer) AderBild(s,a);
   else if(a==ArtAbraum||a==ArtErz) Lager(s);
  }
  Setze(meshE,ein,SubAnzahl); dreiE=ein.Dreiecke();
 }
 // Tuerstock: zwei Stempel mit Anlauf und eine Kappe darueber.
 void Tuerstock(Vector3 P,Vector3 fw,Vector3 r,float halb,float hoch,float rad,uint seed,bool links,bool rechts,float alter){
  Vector3 up=Vector3.up, hc=HolzFarbe*(1f-.35f*alter); float an=.06f;
  if(links) Rohr(ein,SubHolz,P-r*halb-up*.04f,P-r*(halb-an)+up*(hoch-.22f),rad*1.1f,rad,6,hc,hc*1.15f,Ha(1,0,0,seed),3,0f);
  if(rechts) Rohr(ein,SubHolz,P+r*halb-up*.04f,P+r*(halb-an)+up*(hoch-.22f),rad*1.1f,rad,6,hc,hc*1.15f,Ha(2,0,0,seed),3,0f);
  Quader(ein,SubHolz,P+up*(hoch-.12f),r*(halb+.12f),up*.10f,fw*.10f,hc*1.05f,.3f,Ha(3,0,0,seed));
 }
 void StuetzRahmen(int j,int i){
  Vector3 P,fw,r; if(!Achse(j,i,out P,out fw,out r)) return;
  bool links=true,rechts=true;
  for(int b=1;b<abStamm.Length;b++) if(abStamm[b]==j&&abIndex[b]==i){ if(abSeite[b]>0) rechts=false; else links=false; }   // Oeffnung bleibt frei
  Tuerstock(P,fw,r,Grubenbau.Breite-.08f,Grubenbau.Hoehe,.085f,Ha(j,i,0,101u),links,rechts,0f);
  rahmen++;
 }
 // Eingang: kleiner Stuetzrahmen mit Stirnbrettern, steht ab dem ersten Tag (auch ohne Gang) und sieht aus wie ein fruher Stollen.
 void BauPortal(){
  Vector3 P,fw,r; if(!Achse(0,0,out P,out fw,out r)) return;
  float halb=Grubenbau.Breite+.05f; uint seed=Ha(0,0,0,202u);
  Tuerstock(P,fw,r,halb,Grubenbau.Hoehe+.04f,.105f,seed,true,true,.5f);
  for(int k=0;k<4;k++)
   Quader(ein,SubHolz,P+Vector3.up*(Grubenbau.Hoehe+.18f+k*.21f)-fw*.04f,r*(halb+.35f),Vector3.up*.095f,fw*.03f,HolzFarbe*.62f,.35f,Ha(k,1,0,seed));
  portal=1;
 }

 // ---------- Wasser, Naesse ----------
 void Streifen(int j,int i0,int n,float halb,float yFix,float hoeh,float taper,Vector3 col,uint seed){
  Vector3 up=Vector3.up;
  for(int i=i0;i<n;i++){
   Vector3 P,fw,r; if(!Achse(j,i,out P,out fw,out r)) return;
   float tp=i==i0?taper:1f;
   for(int c=0;c<5;c++){
    float rd=(c==0||c==4)?.7f+.3f*F(Ha(i,c,j,seed)):1f;
    Vector3 p=P+r*((c-2)*.5f*halb*tp*rd); p.y=float.IsNaN(yFix)?P.y+hoeh:yFix;
    cur[c]=ein.P(p,up,Kn(col,1f,p,seed,.3f),Uv(p,up));
   }
   if(i>i0) for(int c=0;c<4;c++){ ein.Tri(SubWasser,prv[c],prv[c+1],cur[c+1],up); ein.Tri(SubWasser,prv[c],cur[c+1],cur[c],up); }
   int[] tmp=prv; prv=cur; cur=tmp;
  }
 }
 void Pfuetze(Vector3 c,Vector3 r,Vector3 tang,float rad,uint seed){
  const int sg=10; Vector3 up=Vector3.up;
  int mid=ein.P(c,up,Kn(WasserFarbe,1.4f,c,seed,.2f),Uv(c,up));
  for(int i=0;i<sg;i++){
   float an=i*6.2832f/sg, rr=rad*(.72f+.38f*F(Ha(i,3,0,seed)));
   Vector3 p=c+r*(Mathf.Cos(an)*rr)+tang*(Mathf.Sin(an)*rr*.8f);
   ring[i]=ein.P(p,up,Kn(WasserFarbe,1f,p,seed,.2f),Uv(p,up));
  }
  for(int i=0;i<sg;i++) ein.Tri(SubWasser,mid,ring[i],ring[(i+1)%sg],up);
  pfuetzen++;
 }
 // Feuchte Sohle ueber die letzten Meter; ab Naessegrenze steht Wasser (waagerechte Flaeche), darunter liegen einzelne Pfuetzen.
 void WasserBild(int j){
  float w=bau.Wasser(j); if(!(w>.3f)) return;
  int n=bau.PunktAnzahl(j); if(n<2) return;
  int ks=Mathf.Min(n-1,2+Mathf.RoundToInt(w*1.2f)), i0=n-1-ks;
  uint seed=Ha(j,n,Mathf.RoundToInt(w*2f),55u);
  Streifen(j,i0,n,Grubenbau.Breite-.06f,float.NaN,.022f,.35f,NassFarbe,seed); zonen++;
  if(w>=NaesseSicht){
   float y=U(j,n-1).y+.05f*Mathf.Min(w,FlutSicht);
   Streifen(j,i0,n,Grubenbau.Breite+.03f,y,0f,.85f,WasserFarbe,seed+1u); baender++;
   return;
  }
  for(int i=i0;i<n-1;i++){
   Vector3 P,fw,r; if(!Achse(j,i,out P,out fw,out r)) continue;
   Vector3 pa=U(j,i), pb=U(j,i+1), tang=(pb-pa).normalized;
   for(int q=0;q<(w>1.5f?2:1);q++){
    uint hs=Ha(i,q,j,seed);
    float rad=.22f+.05f*Mathf.Min(w,4f)+.12f*F(Ha(1,0,0,hs));
    float off=(F(Ha(2,0,0,hs))*2f-1f)*(Grubenbau.Breite-rad-.1f);
    Vector3 c=Vector3.Lerp(pa,pb,.15f+.7f*F(Ha(3,0,0,hs)))+r*off+Vector3.up*.032f;
    Pfuetze(c,r,tang,rad,hs);
   }
  }
 }

 // ---------- Halden und Lager ----------
 float Boden(Vector3 p,float vorgabe){ float h; if(bau.Boden(new Vector2(p.x,-p.z),out h)) return h; return vorgabe; }
 void Haufen(Vector3 c,float y,int cnt,int st,float rad,uint seed){
  for(int k=0;k<cnt;k++){
   uint hs=Ha(k,st,7,seed);
   float an=k*2.399963f, rr=rad*Mathf.Sqrt((k+.5f)/cnt), sz=.12f+.07f*F(Ha(1,k,0,hs));
   float hoch=(1f-rr/Mathf.Max(rad,.01f))*.16f;
   Vector3 p=new Vector3(c.x+Mathf.Cos(an)*rr,y+sz*.6f+hoch,c.z+Mathf.Sin(an)*rr);
   Brocken(ein,SubStoff+st,p,Vector3.up,sz,hs,Farbe[st],Streu[st]);
  }
 }
 void Halde(GrubenSicht s){
  int st=Mathf.Clamp(s.stoff,0,5), cnt=Mathf.Min(s.menge,MaxHalde); if(cnt<=0) return;
  Vector3 ende=Vector3.zero; float bd=1e9f; int na=bau.FrontAnzahl;
  for(int j=0;j<na;j++){ Vector3 e=U(j,bau.PunktAnzahl(j)-1); float d=(e-s.pos).sqrMagnitude; if(d<bd){ bd=d; ende=e; } }
  Vector3 fw=ende-s.pos; fw.y=0f; if(fw.sqrMagnitude<1e-6f) fw=Vector3.forward; fw.Normalize();   // die Halde liegt hinter dem Ende
  Vector3 r=new Vector3(fw.z,0f,-fw.x);
  Vector3 mitte=ende-fw*(.55f+(st/3)*.6f)+r*((st%3-1)*.5f);
  Haufen(mitte,Boden(mitte,ende.y),cnt,st,.18f+.05f*Mathf.Sqrt(cnt),Ha(st,cnt,0,303u));
  halden+=cnt;
 }
 void Lager(GrubenSicht s){
  int st=Mathf.Clamp(s.stoff,0,5), cnt=Mathf.Min(s.menge,MaxLager); if(cnt<=0) return;
  Vector3 P,fw,r; if(!Achse(0,0,out P,out fw,out r)) return;
  Vector3 mitte=P-fw*(2.1f+(st/3)*1.2f)+r*((st%3-1)*1.15f);   // vor dem Mundloch, neben dem Weg
  float y=P.y;
  if(bau.Gelaende!=null) y=Mathf.Clamp(bau.Gelaende(new Vector2(mitte.x,-mitte.z)),P.y-.8f,P.y+.4f);
  Haufen(mitte,y,cnt,st,.3f+.065f*Mathf.Sqrt(cnt),Ha(st,cnt,1,404u));
  lager+=cnt;
 }

 // ---------- Adern ----------
 // Naechste Wand (oder Ortsbrust) des Ganges zur Ader; false, wenn der Gang weiter als 4 m entfernt ist (dann nichts zu sehen).
 bool AderOrt(Vector3 ap,out Vector3 O,out Vector3 nIn,out Vector3 tg){
  O=Vector3.zero; nIn=Vector3.forward; tg=Vector3.right;
  float best=16f; int bj=-1,bi=0; float bt=0f; int na=bau.FrontAnzahl;
  for(int j=0;j<na;j++){
   int c=bau.PunktAnzahl(j);
   for(int i=0;i<c-1;i++){
    Vector3 a=U(j,i), b=U(j,i+1); Vector2 ab=new Vector2(b.x-a.x,b.z-a.z); float l=ab.sqrMagnitude;
    float t=l<1e-8f?0f:Mathf.Clamp01(Vector2.Dot(new Vector2(ap.x-a.x,ap.z-a.z),ab)/l);
    float dx=ap.x-(a.x+ab.x*t), dz=ap.z-(a.z+ab.y*t), d=dx*dx+dz*dz;
    if(d<best){ best=d; bj=j; bi=i; bt=t; }
   }
  }
  if(bj<0) return false;
  Vector3 p0=U(bj,bi), p1=U(bj,bi+1), q=Vector3.Lerp(p0,p1,bt);
  tg=p1-p0; tg.y=0f; if(tg.sqrMagnitude<1e-8f) return false;
  tg.Normalize();
  Vector3 r=new Vector3(tg.z,0f,-tg.x), v=ap-q; v.y=0f;
  float lat=Vector3.Dot(v,r), vor=Vector3.Dot(v,tg);
  bool ende=bi==bau.PunktAnzahl(bj)-2&&bt>.999f&&vor>.3f;
  float fy=Mathf.Clamp(ap.y,q.y+.45f,q.y+1.75f);
  if(ende){ O=new Vector3(p1.x,fy,p1.z)-tg*.03f+r*Mathf.Clamp(lat,-.4f,.4f); nIn=-tg; tg=r; }
  else { float sd=lat>=0f?1f:-1f; O=new Vector3(q.x,fy,q.z)+r*(sd*(Grubenbau.Breite-.03f)); nIn=-r*sd; }
  return true;
 }
 // Erkundet = duenner Anriss; freigelegt = erhabener Gang mit je einem Brocken pro verbliebener Einheit; leer = Rinne ohne Erz.
 void AderBild(GrubenSicht s,int art){
  Vector3 O,nIn,tg; if(!AderOrt(s.pos,out O,out nIn,out tg)) return;
  int st=Mathf.Clamp(s.stoff,1,5), sub=SubStoff+st;
  uint seed=Ha(Mathf.RoundToInt(s.pos.x*10f),Mathf.RoundToInt(s.pos.y*10f),Mathf.RoundToInt(s.pos.z*10f),(uint)st);
  Vector3 col=Farbe[st]*(art==ArtAderLeer?.35f:1f);
  float len=art==ArtAderErk?.7f:1.2f, wid=art==ArtAderErk?.035f:(art==ArtAderLeer?.12f:.17f), hh=art==ArtAderErk?.008f:(art==ArtAderLeer?-.03f:.04f);
  float th=(F(Ha(5,0,0,seed))-.5f)*1.2f;
  Vector3 pd=(tg*Mathf.Cos(th)+Vector3.up*Mathf.Sin(th)).normalized, perp=Vector3.Cross(nIn,pd).normalized;
  Vector3 pL=Vector3.zero,pM=pL,pR=pL;
  for(int k=0;k<=4;k++){
   Vector3 pc=O+pd*((k/4f-.5f)*len)+perp*(.03f*Mathf.Sin(k*1.9f+(seed&7u)));
   float wk=wid*(.6f+.8f*F(Ha(20+k,0,0,seed)))*((k==0||k==4)?.5f:1f);
   Vector3 L=pc-perp*wk, M=pc+nIn*hh, R=pc+perp*wk;
   if(k>0){
    Color32 kc=Kn(col,1f,pc,seed,.35f);
    Fl(ein,sub,pL,pM,M,L,nIn,kc,kc,kc,kc); Fl(ein,sub,pM,pR,R,M,nIn,kc,kc,kc,kc);
   }
   pL=L; pM=M; pR=R;
  }
  if(art==ArtAderErk){ anrisse++; return; }
  if(art==ArtAderLeer){ narben++; return; }
  int cnt=Mathf.Min(s.menge,6);
  for(int q=0;q<cnt;q++){
   uint hs=Ha(q,st,3,seed);
   Vector3 c=O+pd*(((q+.5f)/cnt-.5f)*len*.8f)+perp*((F(Ha(1,0,0,hs))-.5f)*.06f)+nIn*.05f;
   if(st<=3) Brocken(ein,sub,c,nIn,.12f+.06f*F(Ha(2,0,0,hs)),hs,Farbe[st],Streu[st]);
   else if(st==4){
    Brocken(ein,sub,c,nIn,.11f,hs,Farbe[4],Streu[4]);
    for(int x=0;x<2;x++) Kristall(c+nIn*.03f,nIn,perp,pd,.13f+.05f*F(Ha(3+x,0,0,hs)),.045f,Ha(x,5,0,hs),sub,st);
   } else {
    for(int x=0;x<4;x++) Kristall(c+perp*((x-1.5f)*.05f),nIn,perp,pd,.2f+.2f*F(Ha(3+x,0,0,hs)),.03f+.02f*F(Ha(8+x,0,0,hs)),Ha(x,6,0,hs),sub,st);
   }
   aderBr[st]++;
  }
 }
 void Kristall(Vector3 basis,Vector3 nIn,Vector3 perp,Vector3 pd,float len,float rad,uint hs,int sub,int st){
  Vector3 dir=(nIn+perp*((F(Ha(1,0,0,hs))-.5f)*.9f)+pd*((F(Ha(2,0,0,hs))-.5f)*.9f)).normalized;
  Vector3 c0=st==5?new Vector3(.52f,.68f,.80f):new Vector3(.74f,.72f,.68f), c1=st==5?new Vector3(.78f,.90f,.98f):new Vector3(.88f,.87f,.84f);
  Rohr(ein,sub,basis,basis+dir*len,rad,rad*.85f,6,c0,c1,hs,1,rad*2.2f);
 }

 // ---------- Pruefung ----------
 static void Pf(bool ok,string was){ if(!ok) throw new InvalidOperationException("Grubenbild.Pruefen: "+was); }
 static Vector2 XZ(Vector3 p){ return new Vector2(p.x,p.z); }
 static bool Endlich(Vector3 v){ return !(float.IsNaN(v.x)||float.IsInfinity(v.x)||float.IsNaN(v.y)||float.IsInfinity(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.z)); }
 static string Gueltig(Netz m,string tag){
  int nv=m.pos.Count;
  if(m.nor.Count!=nv||m.kol.Count!=nv||m.tex.Count!=nv) return tag+": Attributlaengen";
  for(int s=0;s<m.t.Length;s++){
   var l=m.t[s]; if(l.Count%3!=0) return tag+": Indexzahl";
   for(int i=0;i<l.Count;i+=3){
    int a=l[i],b=l[i+1],c=l[i+2];
    if(a<0||b<0||c<0||a>=nv||b>=nv||c>=nv) return tag+": Index ausserhalb";
    if(a==b||b==c||a==c) return tag+": doppelter Index";
    Vector3 pa=m.pos[a],pb=m.pos[b],pc=m.pos[c];
    if(!Endlich(pa)||!Endlich(pb)||!Endlich(pc)) return tag+": nicht endlich";
    if(Vector3.Cross(pb-pa,pc-pa).sqrMagnitude<1e-12f) return tag+": Dreieck ohne Flaeche";
   }
  }
  for(int i=0;i<nv;i++){ float q=m.nor[i].sqrMagnitude; if(!(q>.9f&&q<1.1f)) return tag+": Normale"; }
  return "";
 }
 // Erster Treffer eines Strahls auf der Huelle (Abstand oder -1); vorn = Dreieck zeigt zum Betrachter.
 float Strahl(Vector3 o,Vector3 d,float len,out bool vorn){
  float best=-1f; vorn=false; var t=huelle.t[0];
  for(int i=0;i+2<t.Count;i+=3){
   Vector3 a=huelle.pos[t[i]],b=huelle.pos[t[i+1]],c=huelle.pos[t[i+2]];
   Vector3 e1=b-a,e2=c-a,pv=Vector3.Cross(d,e2); float det=Vector3.Dot(e1,pv);
   if(Mathf.Abs(det)<1e-9f) continue;
   float inv=1f/det; Vector3 tv=o-a; float u=Vector3.Dot(tv,pv)*inv; if(u<0f||u>1f) continue;
   Vector3 qv=Vector3.Cross(tv,e1); float v=Vector3.Dot(d,qv)*inv; if(v<0f||u+v>1f) continue;
   float t0=Vector3.Dot(e2,qv)*inv; if(t0<0f||t0>len) continue;
   if(best<0f||t0<best){ best=t0; vorn=Vector3.Dot(Vector3.Cross(e1,e2),d)<0f; }
  }
  return best;
 }
 static GrubenErgebnis Tu(Grubenbau g,int id,GrubenAktion a,int front,int ziel,float grad){
  if(g.Ermuedung(id)>0.7f) g.Rast(id,30f);
  var au=GrubenAuftrag.Neu(a,front,ziel,grad); GrubenErgebnis e=null;
  for(int i=0;i<40;i++){ e=g.Arbeite(id,au,2f); if(!e.ok||e.fertig) break; }
  return e;
 }
 static void An(Grubenbau g,int id,int front){ g.SetzePosition(id,g.FrontPosition(front)); }
 static void Abfuhr(Grubenbau g,int id,int front){
  for(int guard=0;guard<60&&(g.HaldeSumme(front)>0||g.Traglast(id)>0);guard++){
   An(g,id,front);
   var e=g.HaldeSumme(front)>0?Tu(g,id,GrubenAktion.Aufnehmen,front,-1,0f):null;
   if(e==null||e.grund==GrubenGrund.Ueberlast){
    g.SetzePosition(id,XZ(g.MundlochWelt));
    Pf(Tu(g,id,GrubenAktion.Abtransportieren,-1,-1,0f).ok,"Abtransport");
    continue;
   }
   Pf(e.ok,"Aufnehmen "+e.grund);
  }
  g.SetzePosition(id,XZ(g.MundlochWelt)); if(g.Traglast(id)>0) Pf(Tu(g,id,GrubenAktion.Abtransportieren,-1,-1,0f).ok,"Abtransport Rest");
  An(g,id,front);
 }
 static void Meter(Grubenbau g,int id,int front){
  An(g,id,front);
  var e=Tu(g,id,GrubenAktion.Vortrieb,front,-1,0f);
  if(e.grund==GrubenGrund.HaldeVoll){ Abfuhr(g,id,front); e=Tu(g,id,GrubenAktion.Vortrieb,front,-1,0f); }
  Pf(e.ok&&e.fertig,"Vortrieb "+e.grund);
  e=Tu(g,id,GrubenAktion.Stuetzen,front,-1,0f); Pf(e.ok&&e.fertig,"Stuetzen "+e.grund);
 }

 // Regeltests: Eingang ohne Gang, Stuetzrahmen nur bei Stuetzung, Kappe an der neuen Front, offener Abzweig ohne alte Wand,
 // Halden/Lager/Adern folgen dem Bestand, Wasser, Neuaufbau nur bei Aenderung, Rueckbau nach Laden, Dispose ohne Verlust.
 // Braucht den Shader "Kammer" (oder ersatzweise "Standard"); wirft InvalidOperationException mit dem ersten Fehler.
 public static string Pruefen(){
  int n=0, m0=lebendMaterial, k0=lebendMesh;
  Shader sh=null;
  try{ sh=Daten.Effekt("Kammer"); } catch(InvalidOperationException){ sh=Shader.Find("Standard"); }
  Pf(sh!=null,"weder Shader Kammer noch Standard verfuegbar");
  GameObject host=new GameObject("Grubenbild-Pruefung");
  Grubenbild gb=null,gc=null,gw=null; string erg="";
  try {
   Vector2 mu=new Vector2(100f,50f);
   var g=new Grubenbau(); g.Neu(7,mu,12f,new Vector2(1f,0f),null);
   g.Registriere(1,mu); g.Registriere(3,mu); g.Gib(1,30,4); g.Gib(3,10,2);
   gb=new Grubenbild(g,host.transform,sh);
   Pf(gb.MaterialAnzahl==9&&gb.MeshAnzahl==2&&lebendMaterial==m0+9&&lebendMesh==k0+2,"Material-/Meshbestand"); n++;
   Pf(gb.HuelleNeubauten==1&&gb.ObjektNeubauten==1&&!gb.Aktualisiere(),"Erstaufbau einmalig"); n++;
   Pf(gb.HuelleDreiecke==0&&gb.Portal==1&&gb.Rahmen==0&&gb.EinbautenDreiecke>0,"Eingang: nur Stuetzrahmen am Mundloch"); n++;
   Pf(gb.Wurzel.parent==host.transform&&gb.Wurzel.localPosition==Vector3.zero,"Eltern-Transform"); n++;
   Pf(g.Genehmige(1,0,16).ok,"Genehmigung");
   Pf(Tu(g,1,GrubenAktion.Vortrieb,0,-1,0f).fertig,"Meter 1"); Pf(Tu(g,1,GrubenAktion.Vortrieb,0,-1,0f).fertig,"Meter 2");
   Pf(gb.Aktualisiere()&&gb.HuelleNeubauten==2&&gb.HuelleDreiecke>0&&gb.Rahmen==0,"ungestuetzter Gang ohne Rahmen"); n++;
   Pf(Tu(g,1,GrubenAktion.Stuetzen,0,-1,0f).fertig,"Stuetzen 1");
   Pf(gb.Aktualisiere()&&gb.Rahmen==1&&gb.HuelleNeubauten==2&&gb.ObjektNeubauten==3,"Rahmen nur bei Stuetzung, Huelle unveraendert"); n++;
   Pf(Tu(g,1,GrubenAktion.Stuetzen,0,-1,0f).fertig,"Stuetzen 2"); Pf(gb.Aktualisiere()&&gb.Rahmen==g.Gestuetzt(0),"Rahmen gleich Stuetzung");
   for(int i=0;i<3;i++) Meter(g,1,0);
   gb.Aktualisiere();
   int c0=g.PunktAnzahl(0); Vector3 eA=U(g,0,c0-1), fA=eA-U(g,0,c0-2); fA.y=0f; fA.Normalize();
   bool vn; float th=gb.Strahl(eA-fA*.5f+Vector3.up*1.1f,fA,1.5f,out vn);
   Pf(th>.4f&&th<.62f&&vn,"Kappe an der Front "+th); n++;
   Meter(g,1,0); Pf(gb.Aktualisiere(),"Vortrieb neu gezeichnet");
   Pf(gb.Strahl(eA-fA*.4f+Vector3.up*1.1f,fA,.8f,out vn)<0f,"alte Verschlusswand steht noch");
   Vector3 eB=U(g,0,g.PunktAnzahl(0)-1);
   th=gb.Strahl(eB-fA*.5f+Vector3.up*1.1f,fA,1.5f,out vn); Pf(th>.4f&&th<.62f&&vn,"Kappe an neuer Front "+th); n++;
   for(int i=0;i<6;i++) Meter(g,1,0);
   Pf(g.PunktAnzahl(0)-1==12&&gb.Aktualisiere()&&gb.Rahmen==g.Gestuetzt(0),"12 m gestuetzt");
   // Halde, Lager
   Pf(g.HaldeSumme(0)>0&&gb.HaldenBrocken==g.HaldeSumme(0),"Halde an der Front sichtbar"); n++;
   An(g,1,0); Abfuhr(g,1,0);
   Pf(gb.Aktualisiere()&&gb.HaldenBrocken==0&&gb.LagerBrocken>0&&gb.LagerBrocken==Mathf.Min(MaxLager,g.Fortschritt().abraumGeliefert),"Lager am Mundloch statt Halde"); n++;
   Pf(g.NimmGeliefert(GrubenStoff.Abraum,100)>0&&gb.Aktualisiere()&&gb.LagerBrocken==0,"entnommenes Lager verschwindet"); n++;
   // Ader: erkunden, freilegen, abbauen
   int hb=gb.HuelleNeubauten;
   An(g,1,0); var e=Tu(g,1,GrubenAktion.Erkunden,0,-1,0f); Pf(e.ok&&e.menge>0,"Erkunden");
   Pf(gb.Aktualisiere()&&gb.Anrisse>0&&gb.HuelleNeubauten==hb,"Anriss ohne neue Huelle"); n++;
   Vector3 fe=g.PunktWelt(0,g.PunktAnzahl(0)-1); GrubenAder best=null; float bd=1e9f;
   for(int i=0;i<g.AderAnzahl;i++){ var a=g.Ader(i); if(a.stoff!=1||!a.erkundet) continue; float d=(a.pos-fe).magnitude; if(d<bd){ bd=d; best=a; } }
   Pf(best!=null&&bd<Grubenbau.Reichweite,"Eisenader nicht erreichbar "+bd);
   e=Tu(g,1,GrubenAktion.Freilegen,0,best.id,0f); Pf(e.ok&&e.fertig,"Freilegen "+e.grund);
   int menge0=g.Ader(best.id).menge;
   Pf(gb.Aktualisiere()&&gb.AderBrocken(GrubenStoff.Eisenerz)==Mathf.Min(6,menge0),"freigelegte Ader zeigt Erz"); n++;
   An(g,1,0); e=Tu(g,1,GrubenAktion.Abbauen,0,best.id,0f); Pf(e.ok&&e.fertig,"Abbauen "+e.grund);
   Pf(gb.Aktualisiere()&&gb.AderBrocken(GrubenStoff.Eisenerz)==Mathf.Min(6,menge0-1)&&gb.HaldenBrocken==g.HaldeSumme(0),"abgebaute Menge verschwindet, Halde waechst"); n++;
   for(int guard=0;guard<30&&g.Ader(best.id).menge>0;guard++){
    An(g,1,0); e=Tu(g,1,GrubenAktion.Abbauen,0,best.id,0f);
    if(e.grund==GrubenGrund.HaldeVoll){ Abfuhr(g,1,0); continue; }
    Pf(e.ok&&e.fertig,"Abbauen "+e.grund);
   }
   Pf(g.Ader(best.id).menge==0&&gb.Aktualisiere()&&gb.AderBrocken(GrubenStoff.Eisenerz)==0&&gb.Narben>=1,"leere Ader ohne Erz"); n++;
   Abfuhr(g,1,0);
   Pf(gb.Aktualisiere()&&gb.HaldenBrocken==0&&gb.LagerBrocken>0,"Erz im Lager");
   g.NimmGeliefert(GrubenStoff.Eisenerz,99); g.NimmGeliefert(GrubenStoff.Abraum,100);
   Pf(gb.Aktualisiere()&&gb.LagerBrocken==0,"Lager leer"); n++;
   // Abzweig: Wand bleibt zu, bis der Ast waechst, dann offen bis zur neuen Front
   g.SetzePosition(3,XZ(g.PunktWelt(0,5)));
   e=Tu(g,3,GrubenAktion.Abzweigen,0,5,90f); Pf(e.ok&&e.fertig&&e.id==1,"Abzweigen "+e.grund);
   Vector3 p5=U(g,0,5);
   Pf(gb.Aktualisiere(),"Abzweig neu gezeichnet");
   An(g,3,1); Pf(g.Genehmige(3,1,6).ok,"Genehmigung Abzweig");
   Meter(g,3,1);
   Pf(g.PunktAnzahl(1)==2,"erster Meter des Asts "+g.PunktAnzahl(1));
   Vector3 bdir=U(g,1,1)-U(g,1,0); bdir.y=0f; bdir.Normalize();
   Pf(gb.Aktualisiere(),"Abzweig nach erstem Meter gezeichnet");
   th=gb.Strahl(p5+Vector3.up*1.1f,bdir,3.5f,out vn); Pf(th>.85f&&th<1.15f,"Wand vor dem Vortrieb "+th);
   for(int i=0;i<2;i++) Meter(g,3,1);
   Pf(gb.Aktualisiere()&&g.PunktAnzahl(1)==4,"Ast gewachsen");
   th=gb.Strahl(p5+Vector3.up*1.1f,bdir,3.5f,out vn); Pf(th>2.8f&&th<3.2f&&vn,"offener Abzweig reicht bis zur Front "+th);
   th=gb.Strahl(p5+Vector3.up*1.1f,-bdir,3.5f,out vn); Pf(th>.85f&&th<1.15f,"Gegenwand fehlt "+th); n++;
   Pf(gb.Rahmen==g.Gestuetzt(0)+g.Gestuetzt(1),"Rahmen im Abzweig"); n++;
   // gueltige Dreiecke, Windung zum Gang, feine Unterteilung
   Pf(Gueltig(gb.huelle,"Huelle")==""&&Gueltig(gb.ein,"Einbauten")=="",Gueltig(gb.huelle,"Huelle")+" "+Gueltig(gb.ein,"Einbauten")); n++;
   var v=new List<Vector3>(); var tr=new List<int>(); g.BauGeometrie(v,tr);
   Pf(gb.HuelleDreiecke>=tr.Count/3&&tr.Count>0,"Huelle feiner als BauGeometrie");
   bool innen=true; int geprueft=0; var ht=gb.huelle.t[0];
   for(int i=0;i+2<ht.Count;i+=3){
    Vector3 a0=gb.huelle.pos[ht[i]],b0=gb.huelle.pos[ht[i+1]],c1=gb.huelle.pos[ht[i+2]];
    Vector3 cen=(a0+b0+c1)/3f, nr=Vector3.Cross(b0-a0,c1-a0).normalized;
    float bdx=1e9f; Vector3 bp=Vector3.zero;
    for(int j=0;j<g.FrontAnzahl;j++) for(int m=0;m<g.PunktAnzahl(j);m++){ Vector3 q=U(g,j,m); float dd=(q-cen).magnitude; if(dd<bdx){ bdx=dd; bp=q; } }
    float dt=Vector3.Dot(nr,bp+Vector3.up-cen);
    if(Mathf.Abs(dt)>.35f){ geprueft++; if(dt<0f) innen=false; }
   }
   Pf(innen&&geprueft>100,"Windung der Huelle zeigt in den Gang ("+geprueft+")"); n++;
   // Neuaufbau nur bei Aenderung, Meshes bleiben dieselben
   int hb2=gb.HuelleNeubauten, ob2=gb.ObjektNeubauten, lm=lebendMaterial, lk=lebendMesh;
   Mesh mid=gb.HuellMesh, mid2=gb.EinbautenMesh;
   for(int i=0;i<50;i++){ gb.Aktualisiere(); gb.Aktualisiere(.1f); }
   g.Tick(30f); Pf(!gb.Aktualisiere(),"Tick ohne Sichtaenderung");
   g.Pause(true); g.SetzeRegen(1f); g.Tick(100f); Pf(!gb.Aktualisiere(),"Pause: keine Aenderung"); g.Pause(false); g.SetzeRegen(0f);
   Pf(gb.HuelleNeubauten==hb2&&gb.ObjektNeubauten==ob2&&lebendMaterial==lm&&lebendMesh==lk,"unnoetiger Neuaufbau"); n++;
   string s1=JsonUtility.ToJson(g.Speichern());
   for(int i=0;i<5;i++) Pf(gb.Neuzeichnen(),"Neuzeichnen");
   Pf(JsonUtility.ToJson(g.Speichern())==s1&&g.BilanzFehler()=="","Darstellung aendert den Bestand");
   Pf(ReferenceEquals(gb.HuellMesh,mid)&&ReferenceEquals(gb.EinbautenMesh,mid2)&&lebendMaterial==lm&&lebendMesh==lk&&gb.MaterialAnzahl==9,"Neuaufbau legt Objekte neu an"); n++;
   // Rueckbau: alter Stand laden, Darstellung geht zurueck; geladener Stand sieht gleich aus
   GrubenSave sv=g.Speichern(); int triA=gb.HuelleDreiecke;
   Meter(g,1,0); Pf(gb.Aktualisiere()&&gb.HuelleDreiecke>triA,"Vortrieb sichtbar");
   Pf(g.Laden(sv),"Laden"); Pf(gb.Aktualisiere()&&gb.HuelleDreiecke==triA,"Rueckbau nach Laden"); n++;
   var gl=new Grubenbau(); Pf(gl.Laden(sv),"Laden 2");
   gc=new Grubenbild(gl,host.transform,sh);
   Pf(gc.HuelleDreiecke==gb.HuelleDreiecke&&gc.EinbautenDreiecke==gb.EinbautenDreiecke&&gc.Rahmen==gb.Rahmen&&gc.HaldenBrocken==gb.HaldenBrocken,"geladener Stand sieht gleich aus"); n++;
   // Wasser
   var rw=new GrubenRegeln(); rw.grundwasserY=13f; rw.gelaendeHoehe=20f;
   var w=new Grubenbau(); w.Neu(3,mu,12f,new Vector2(1f,0f),rw); w.Registriere(1,mu); w.Gib(1,10,2);
   Pf(w.Genehmige(1,0,8).ok,"Genehmigung Wasserwelt");
   Meter(w,1,0); w.Tick(60f);
   Pf(w.Wasser(0)>NaesseSicht&&w.Wasser(0)<FlutSicht,"Testwelt Wasser "+w.Wasser(0));
   gw=new Grubenbild(w,host.transform,sh);
   Pf(gw.WasserBaender==1&&gw.FeuchteZonen==1&&Gueltig(gw.ein,"Wasser")=="","Wasserflaeche ab Naessegrenze"); n++;
   for(int i=0;i<2;i++){ An(w,1,0); Pf(Tu(w,1,GrubenAktion.Pumpen,0,-1,0f).ok,"Pumpen"); }
   Pf(gw.Aktualisiere()&&gw.WasserBaender==0&&gw.Pfuetzen>=(w.Wasser(0)>.3f?1:0),"nach dem Pumpen nur Pfuetzen"); n++;
   w.Tick(1e7f); string sw=JsonUtility.ToJson(w.Speichern());
   Pf(gw.Aktualisiere()&&gw.WasserBaender==1&&Gueltig(gw.ein,"Flut")==""&&JsonUtility.ToJson(w.Speichern())==sw,"Flut gezeichnet, Bestand unveraendert"); n++;
   erg="Grubenbild ok: "+n+" Pruefgruppen, Huelle "+gb.HuelleDreiecke+" und Einbauten "+gb.EinbautenDreiecke+" Dreiecke, "+gb.Rahmen+" Rahmen, 9 Materialien je Instanz";
  } finally {
   if(gb!=null) gb.Dispose();
   if(gc!=null) gc.Dispose();
   if(gw!=null) gw.Dispose();
   Daten.Entferne(host);
  }
  Pf(gb.MaterialAnzahl==0&&gb.MeshAnzahl==0&&gb.Wurzel==null&&!gb.Aktualisiere(),"Dispose gibt nicht alles frei");
  gb.Dispose();
  Pf(lebendMaterial==m0&&lebendMesh==k0,"Ressourcenverlust: "+(lebendMaterial-m0)+" Materialien, "+(lebendMesh-k0)+" Meshes");
  return erg;
 }
}
}
