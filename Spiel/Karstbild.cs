using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aschflut {
// D31: Sichtbarer Innenraum des tatsaechlichen Hoehlengang mit dem echten Wasserstand aus Hoehlenwasser.
// Die Felswand kommt aus Hoehlengang.NetzGanz (geschlossene Innenflaeche, keine Kappen an Abzweigungen).
// Salz- und Feuchtzonen sind Teilmengen derselben Dreiecke; Spalten und Steine liegen ausschliesslich im
// nicht begehbaren Wandstreifen (Wandabstand < Koerper). Wasser wird nur in Zellen gezeichnet, deren vier
// Eckpunkte im gefluteten Knoten unter dem echten Pegel liegen. Aktualisieren() allokiert nicht.
public sealed class Karstbild : IDisposable {
 public const float FelsZelle=.5f;
 public const float WasserZelle=.5f;
 public const float FeuchtZelle=.7f;

 public Transform Eltern {get; private set;}
 public Hoehlengang Gang {get; private set;}
 public Hoehlenwasser Wasser {get; private set;}
 public GameObject Wurzel {get; private set;}
 public bool Entsorgt {get; private set;}
 public int Stil {get; private set;}
 public int OberflaecheDreiecke {get; private set;}
 public int FelsDreiecke {get; private set;}
 public int WandFeuchtDreiecke {get; private set;}
 public int SalzDreiecke {get; private set;}
 public int SpaltDreiecke {get; private set;}
 public int SteinDreiecke {get; private set;}
 public int FeuchtDreiecke {get; private set;}
 public int WasserDreiecke {get; private set;}
 public int Wasserzellen {get; private set;}
 public bool WasserSichtbar {get; private set;}

 // Stilwerte: Blockhoehle warm, bruechig, viel Geröll; Tiefhoehle kuehl, glatt, schmaleres Salzband.
 Color farbeFels,farbeWandFeucht,farbeSalz,farbeSpalte,farbeStein,farbeRand,farbeWasser;
 float glanzFels,glanzWandFeucht,glanzSalz,glanzRand,glanzWasser;
 float salzMitte,salzBreite,salzWelle,dampfWand,dampfBoden;
 float steinDichte,spaltDichte,steinSchritt,spaltLaenge;

 // Wiederverwendete Materialien und Netze (Eigentum dieser Instanz, Dispose raeumt auf).
 Material felsStoff,feuchtStoff,salzStoff,spalteStoff,steinStoff,randStoff,wasserStoff;
 Material[] felsStoffe,schmuckStoffe,feuchtStoffe,wasserStoffe;
 Mesh felsNetz,schmuckNetz,feuchtNetz,wasserNetz;
 MeshRenderer felsRenderer,schmuckRenderer,feuchtRenderer,wasserRenderer;
 bool wasserAktiv,feuchtAktiv;
 Bounds netzGrenzen;

 // Vorberechnete Wasserzellen (4 Ecken je Zelle: a, b, d, c wie im Bodenraster von HoehlenNetz).
 int wzAnzahl;
 Vector2[] wzEcken;
 int[] wzKnoten,wzSlot;
 float[] wzBoden,wzDecke;
 Vector3[] wVerts,wNorms;
 Vector2[] wUvs;
 int[] wTris;
 bool[] knotenWasser,knotenFeucht;
 float[] knotenPegel;

 // Vorberechnete Feuchtrand-Zellen auf dem Boden.
 int fzAnzahl;
 Vector2[] fEcken,fMitte;
 float[] fBoden;
 Vector3[] fVerts,fNorms;
 Vector2[] fUvs;
 int[] fTris;

 public Karstbild(Transform eltern,Hoehlengang gang,Hoehlenwasser wasser){
  if(eltern==null)throw new ArgumentNullException("eltern");
  if(gang==null)throw new ArgumentNullException("gang");
  if(wasser==null)throw new ArgumentNullException("wasser");
  if(!object.ReferenceEquals(wasser.Gang,gang))throw new ArgumentException("Wasser gehoert nicht zu diesem Gang","wasser");
  Eltern=eltern;Gang=gang;Wasser=wasser;
  bool fertig=false;
  try{
   StilSetzen();
   Shader standard=SucheShader(new string[]{"Standard"});
   Shader lit=standard;
   if(lit==null)lit=SucheShader(new string[]{"Universal Render Pipeline/Lit","Legacy Shaders/Diffuse","Diffuse","Legacy Shaders/VertexLit","VertexLit"});
   if(lit==null){
    Shader kammer=Resources.Load<Shader>("Shader/Kammer");
    if(kammer!=null&&kammer.isSupported)lit=kammer;
   }
   // Eigener Höhlenfels mit Gesteinsbild; fehlt er, bleibt der einfache Stoff von oben.
   var karst=Resources.Load<Shader>("Shader/Karstfels");if(karst!=null&&karst.isSupported)lit=karst;
   var nass=Resources.Load<Shader>("Shader/Karstwasser");
   if(lit==null)throw new InvalidOperationException("Karstbild: kein beleuchtbarer Shader (Standard/Diffuse) verfuegbar");
   felsStoff=ErzeugeStoff(lit,"Karstbild Fels",farbeFels,glanzFels,0f,true);
   feuchtStoff=ErzeugeStoff(lit,"Karstbild Wandfeuchte",farbeWandFeucht,glanzWandFeucht,0f,true);
   salzStoff=ErzeugeStoff(lit,"Karstbild Salzband",farbeSalz,glanzSalz,0f,true);
   spalteStoff=ErzeugeStoff(lit,"Karstbild Spalte",farbeSpalte,.05f,0f,true);
   steinStoff=ErzeugeStoff(lit,"Karstbild Stein",farbeStein,glanzFels*.7f,0f,true);
   randStoff=ErzeugeStoff(lit,"Karstbild Feuchtrand",farbeRand,glanzRand,0f,false);
   wasserStoff=nass!=null&&nass.isSupported?ErzeugeStoff(nass,"Karstbild Wasser",farbeWasser,glanzWasser,0f,true):ErzeugeWasserStoff(standard,lit,farbeWasser);
   netzGrenzen=HoehlenBounds(Gang);
   felsStoffe=new Material[]{felsStoff,feuchtStoff,salzStoff};
   schmuckStoffe=new Material[]{spalteStoff,steinStoff};
   feuchtStoffe=new Material[]{randStoff};
   wasserStoffe=new Material[]{wasserStoff};

   // Nässe und Salzband laufen als weiche Schichten über den Fels statt an Dreieckskanten; alle drei Teile rechnen gleich.
   foreach(var m in felsStoffe)if(m.HasProperty("_Schichten")){
    m.SetFloat("_Schichten",1);m.SetColor("_Color",farbeFels);m.SetFloat("_Glossiness",glanzFels);
    m.SetColor("_Feucht",farbeWandFeucht);m.SetColor("_Salz",farbeSalz);m.SetVector("_Band",new Vector4(salzMitte,salzBreite,dampfWand,dampfBoden));
   }
   Wurzel=new GameObject("Karstbild "+Gang.Kennung);
   Wurzel.transform.SetParent(Eltern,false);
   Wurzel.transform.localPosition=Vector3.zero;
   Wurzel.transform.localRotation=Quaternion.identity;
   Wurzel.transform.localScale=Vector3.one;

   BaueFels();
   BaueSchmuck();
   BaueWasserzellen();
   BaueFeuchtzellen();
   Aktualisieren();
   fertig=true;
  }finally{
   if(!fertig)Dispose();
  }
 }

 // Komfortform ohne eigenes Wasser: beginnt trocken, der Aufrufer kann Wasser spaeter einspeisen oder regnen lassen.
 public Karstbild(Transform eltern,Hoehlengang gang):this(eltern,gang,new Hoehlenwasser(gang)){}

 // ---- Stil ----
 void StilSetzen(){
  switch(Gang.Typ){
   case HoehlenTyp.Block:
    Stil=0;
    farbeFels=new Color(.56f,.45f,.31f,1f);
    farbeWandFeucht=new Color(.27f,.21f,.15f,1f);
    farbeSalz=new Color(.88f,.81f,.63f,1f);
    farbeSpalte=new Color(.035f,.028f,.022f,1f);
    farbeStein=new Color(.47f,.39f,.29f,1f);
    farbeRand=new Color(.16f,.12f,.09f,1f);
    farbeWasser=new Color(.18f,.36f,.30f,.55f);
    glanzFels=.18f;glanzWandFeucht=.48f;glanzSalz=.12f;glanzRand=.72f;glanzWasser=.92f;
    salzMitte=.28f;salzBreite=.14f;salzWelle=.04f;
    dampfWand=.12f;dampfBoden=.60f;
    steinDichte=.78f;spaltDichte=.58f;steinSchritt=1.15f;spaltLaenge=.62f;
    break;
   case HoehlenTyp.Tief:
    Stil=1;
    farbeFels=new Color(.44f,.47f,.48f,1f);
    farbeWandFeucht=new Color(.16f,.20f,.22f,1f);
    farbeSalz=new Color(.86f,.89f,.85f,1f);
    farbeSpalte=new Color(.02f,.024f,.03f,1f);
    farbeStein=new Color(.37f,.40f,.41f,1f);
    farbeRand=new Color(.10f,.15f,.17f,1f);
    farbeWasser=new Color(.08f,.27f,.34f,.55f);
    glanzFels=.22f;glanzWandFeucht=.55f;glanzSalz=.14f;glanzRand=.78f;glanzWasser=.94f;
    salzMitte=.36f;salzBreite=.11f;salzWelle=.035f;
    dampfWand=.11f;dampfBoden=.62f;
    steinDichte=.52f;spaltDichte=.55f;steinSchritt=1.45f;spaltLaenge=.78f;
    break;
   default:
    Stil=2;
    farbeFels=new Color(.35f,.39f,.43f,1f);
    farbeWandFeucht=new Color(.11f,.15f,.18f,1f);
    farbeSalz=new Color(.82f,.88f,.91f,1f);
    farbeSpalte=new Color(.012f,.015f,.022f,1f);
    farbeStein=new Color(.29f,.33f,.36f,1f);
    farbeRand=new Color(.07f,.11f,.14f,1f);
    farbeWasser=new Color(.05f,.21f,.33f,.56f);
    glanzFels=.26f;glanzWandFeucht=.60f;glanzSalz=.16f;glanzRand=.80f;glanzWasser=.95f;
    salzMitte=.42f;salzBreite=.09f;salzWelle=.03f;
    dampfWand=.10f;dampfBoden=.64f;
    steinDichte=.42f;spaltDichte=.60f;steinSchritt=1.60f;spaltLaenge=.90f;
    break;
  }
 }

 // ---- kleine deterministische Helfer ----
 static float Zufall(int a,int b,int c){
  unchecked{
   uint h=(uint)a*374761393u+(uint)b*668265263u+(uint)c*2246822519u;
   h=(h^(h>>13))*1274126177u;h^=h>>16;
   return (h&0xFFFFFF)/16777216f;
  }
 }
 static float Rauschen(float x,float y,int s){
  int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y);
  float fx=x-ix,fy=y-iy;fx=fx*fx*(3f-2f*fx);fy=fy*fy*(3f-2f*fy);
  float a=Zufall(ix,iy,s),b=Zufall(ix+1,iy,s),c=Zufall(ix,iy+1,s),d=Zufall(ix+1,iy+1,s);
  return Mathf.Lerp(Mathf.Lerp(a,b,fx),Mathf.Lerp(c,d,fx),fy);
 }
 static Shader SucheShader(string[] namen){
  for(int i=0;i<namen.Length;i++){
   Shader s=Shader.Find(namen[i]);
   if(s!=null&&s.isSupported)return s;
  }
  return null;
 }
 static Material ErzeugeStoff(Shader shader,string name,Color farbe,float glanz,float metall,bool beidseitig){
  Material m=new Material(shader);m.name=name;
  if(m.HasProperty("_Color"))m.SetColor("_Color",farbe);
  if(m.HasProperty("_SteinN")){m.SetTexture("_Stein",Resources.Load<Texture2D>("Material/rock_face_03_diff_2k"));m.SetTexture("_SteinN",Resources.Load<Texture2D>("Linear/rock_face_03_nor_gl_2k"));}
  if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",farbe);
  if(m.HasProperty("_Dye"))m.SetVector("_Dye",new Vector4(farbe.r,farbe.g,farbe.b,farbe.a));
  if(m.HasProperty("_Param"))m.SetVector("_Param",new Vector4(0f,Mathf.Clamp01(1f-glanz*.5f),0f,1f));
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",Mathf.Clamp01(glanz));
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",Mathf.Clamp01(glanz));
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",Mathf.Clamp01(metall));
  if(beidseitig&&m.HasProperty("_Cull"))m.SetFloat("_Cull",0f);
  return m;
 }
 Material ErzeugeWasserStoff(Shader standard,Shader lit,Color farbe){
  if(standard!=null){
   Material m=ErzeugeStoff(standard,"Karstbild Wasser",farbe,glanzWasser,.05f,true);
   if(m.HasProperty("_Mode")){
    m.SetFloat("_Mode",2f);
    m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
    m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    m.SetInt("_ZWrite",0);
    m.DisableKeyword("_ALPHATEST_ON");m.EnableKeyword("_ALPHABLEND_ON");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
    m.SetOverrideTag("RenderType","Transparent");
    m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
   }
   return m;
  }
  Shader s=SucheShader(new string[]{"Legacy Shaders/Transparent/Diffuse","Transparent/Diffuse","Sprites/Default"});
  if(s!=null){
   Material m=new Material(s);m.name="Karstbild Wasser";
   if(m.HasProperty("_Color"))m.SetColor("_Color",farbe);
   m.renderQueue=3000;
   return m;
  }
  Material ersatz=ErzeugeStoff(lit,"Karstbild Wasser",farbe,glanzWasser,.05f,true);
  ersatz.renderQueue=3000;return ersatz;
 }

 static void SetzeIndexformat(Mesh m,int ecken){
  if(ecken>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
 }
 static Bounds HoehlenBounds(Hoehlengang gang){
  Rect g=gang.Grenze;
  float low=gang.Eingangshoehe-gang.MaxTiefe-5f;
  float high=gang.Eingangshoehe+gang.Fassade+gang.MaxTiefe+8f;
  Vector3 c=Hoehlengang.Szene(new Vector2((g.xMin+g.xMax)*.5f,(g.yMin+g.yMax)*.5f),(low+high)*.5f);
  return new Bounds(c,new Vector3(g.width+4f,high-low,g.height+4f));
 }
 static Mesh ErzeugeTeilnetz(string name,Vector3[] ecken,Vector3[] normalen,Vector2[] uvs,int[][] teile){
  Mesh m=new Mesh();m.name=name;SetzeIndexformat(m,ecken.Length);
  m.SetVertices(ecken);m.SetNormals(normalen);m.SetUVs(0,uvs);
  m.subMeshCount=teile.Length;
  for(int i=0;i<teile.Length;i++)m.SetTriangles(teile[i],i);
  m.RecalculateBounds();return m;
 }
 MeshRenderer HaengeKind(string name,Mesh mesh,Material[] stoffe){
  GameObject go=new GameObject(name);go.transform.SetParent(Wurzel.transform,false);
  go.AddComponent<MeshFilter>().sharedMesh=mesh;
  MeshRenderer r=go.AddComponent<MeshRenderer>();r.sharedMaterials=stoffe;r.receiveShadows=true;
  return r;
 }

 // Entfernung zum nächsten Höhlenmund: so weit reicht das Tageslicht hinein (uv.x für Karstfels)
 float TiefeImBerg(Vector2 welt){
  float nah=1e9f;foreach(var m in Gang.Muender)nah=Mathf.Min(nah,(welt-m.Mitte).magnitude-m.Radius);
  return nah;
 }
 // ---- Felskoerper mit trockenen, feuchten und Salzband-Flaechen ----
 void BaueFels(){
  HoehlenNetz netz=Gang.NetzGanz(FelsZelle);
  Vector3[] ecken=netz.Ecken;int nv=ecken.Length;
  Vector2[] uvs=new Vector2[nv];float[] wand=new float[nv],rel=new float[nv];
  for(int i=0;i<nv;i++){
   Vector3 p=ecken[i];Vector2 welt=new Vector2(p.x,-p.z);
   HoehlenOrt o=Gang.Abfrage(welt);
   wand[i]=o.Wandabstand;
   rel[i]=(p.y-o.Boden)/Mathf.Max(.05f,o.Decke-o.Boden);
   uvs[i]=new Vector2(TiefeImBerg(welt),wand[i]);
  }
  int[] dr=netz.Dreiecke;int anzahl=dr.Length/3;
  int[] art=new int[anzahl]; // 0 Fels, 1 Wandfeuchte, 2 Salzband
  int salzSeed=unchecked(Gang.Seed*73856093^(int)Gang.Typ*19349663^0x51ED);
  int salzZahl=0;
  for(int d=0;d<anzahl;d++){
   int t=d*3,ia=dr[t],ib=dr[t+1],ic=dr[t+2];
   if(t<netz.BodenIndizes){
    float w=(wand[ia]+wand[ib]+wand[ic])/3f;
    art[d]=w<dampfBoden?1:0;
   }else{
    float rh=(rel[ia]+rel[ib]+rel[ic])/3f;
    Vector3 n=netz.Normalen[ia]+netz.Normalen[ib]+netz.Normalen[ic];
    float horiz=Mathf.Sqrt(n.x*n.x+n.z*n.z)/Mathf.Max(1e-5f,n.magnitude);
    float cx=(ecken[ia].x+ecken[ib].x+ecken[ic].x)/3f,cy=-(ecken[ia].z+ecken[ib].z+ecken[ic].z)/3f;
    float rausch=Rauschen(cx*.27f,cy*.27f,salzSeed);
    float welle=(Rauschen(cx*.19f+11.3f,cy*.19f-7.1f,salzSeed+17)-.5f)*2f*salzWelle;
    float mitte=salzMitte+welle;
    float breite=salzBreite*(.78f+.44f*Rauschen(cx*.4f+3.7f,cy*.4f+9.2f,salzSeed+31));
    if(rh<dampfWand*(.8f+.4f*rausch))art[d]=1;
    else if(horiz>.20f&&Mathf.Abs(rh-mitte)<=breite){art[d]=2;salzZahl++;}
    else art[d]=0;
   }
  }
  // Sichere Sichtbarkeit des Bandes auch auf sehr grob aufgeloesten Waenden; bleibt eine Teilmenge der Deckendreiecke.
  if(salzZahl==0){
   for(int d=0;d<anzahl;d++){
    int t=d*3;if(t<netz.BodenIndizes)continue;
    int ia=dr[t],ib=dr[t+1],ic=dr[t+2];
    float rh=(rel[ia]+rel[ib]+rel[ic])/3f;
    Vector3 n=netz.Normalen[ia]+netz.Normalen[ib]+netz.Normalen[ic];
    float horiz=Mathf.Sqrt(n.x*n.x+n.z*n.z)/Mathf.Max(1e-5f,n.magnitude);
    if(horiz>.15f&&rh>=.10f&&rh<=.62f){art[d]=2;salzZahl++;}
   }
  }
  List<int> trocken=new List<int>(),feucht=new List<int>(),salz=new List<int>();
  for(int d=0;d<anzahl;d++){
   int t=d*3;
   if(art[d]==0){trocken.Add(dr[t]);trocken.Add(dr[t+1]);trocken.Add(dr[t+2]);}
   else if(art[d]==1){feucht.Add(dr[t]);feucht.Add(dr[t+1]);feucht.Add(dr[t+2]);}
   else{salz.Add(dr[t]);salz.Add(dr[t+1]);salz.Add(dr[t+2]);}
  }
  FelsDreiecke=trocken.Count/3;WandFeuchtDreiecke=feucht.Count/3;SalzDreiecke=salz.Count/3;
  OberflaecheDreiecke=anzahl;
  felsNetz=ErzeugeTeilnetz("Karstbild Fels",ecken,netz.Normalen,uvs,
   new int[][]{trocken.ToArray(),feucht.ToArray(),salz.ToArray()});
  var schicht=new Vector2[nv];for(int i=0;i<nv;i++)schicht[i]=new Vector2(rel[i],wand[i]);
  felsNetz.SetUVs(1,schicht);
  felsRenderer=HaengeKind("Fels",felsNetz,felsStoffe);
  felsRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
 }

 // ---- Spalten und kleine Steine, nur im wandnahen, nicht begehbaren Streifen ----
 bool FindeWand(Vector2 start,Vector2 richtung,float minW,float maxW,out Vector2 treffer,out HoehlenOrt ort){
  for(int s=1;s<=200;s++){
   Vector2 q=start+richtung*(s*.05f);
   HoehlenOrt o=Gang.Abfrage(q);
   if(!o.Innen)break;
   if(o.Wandabstand>=minW&&o.Wandabstand<=maxW){treffer=q;ort=o;return true;}
  }
  treffer=start;ort=default(HoehlenOrt);return false;
 }
 static bool DreieckOben(List<Vector3> ecken,List<int> indizes,int a,int b,int c){
  Vector3 pa=ecken[a],pb=ecken[b],pc=ecken[c];
  Vector3 cr=Vector3.Cross(pb-pa,pc-pa);
  if(cr.sqrMagnitude<1e-14f)return false;
  if(cr.y<0f){int h=b;b=c;c=h;}
  indizes.Add(a);indizes.Add(b);indizes.Add(c);return true;
 }
 void VersucheStein(int schluessel,Vector2 mitte,Vector2 richtung,List<Vector3> ecken,List<Vector3> normalen,List<int> steine){
  int seed=Gang.Seed;
  float br=.036f+.058f*Zufall(seed,schluessel,1201);
  float rx=br*(.85f+.30f*Zufall(seed,schluessel,1202)),rz=br*(.85f+.30f*Zufall(seed,schluessel,1203));
  float rH=Mathf.Max(rx,rz);
  float minW=rH+.032f,maxW=Hoehlengang.Koerper-rH-.03f;
  if(maxW<=minW)return;
  Vector2 pos;HoehlenOrt ort;
  if(!FindeWand(mitte,richtung,minW,maxW,out pos,out ort))return;
  if(ort.Lichtraum<.8f)return;
  float ry=br*(.55f+.35f*Zufall(seed,schluessel,1204));
  float wink=Zufall(seed,schluessel,1205)*6.2831853f;
  float cs=Mathf.Cos(wink),sn=Mathf.Sin(wink);
  Vector2 ax=new Vector2(cs,sn),az=new Vector2(-sn,cs);
  float ox=(Zufall(seed,schluessel,1206)-.5f)*.35f*br,oz=(Zufall(seed,schluessel,1207)-.5f)*.35f*br;
  Vector2[] map=new Vector2[6];float[] ly=new float[6];
  map[0]=pos+ax*ox+az*oz;ly[0]=ry*1.05f;
  map[1]=pos;ly[1]=-ry*.35f;
  map[2]=pos+ax*rx;ly[2]=ry*(.08f+.10f*Zufall(seed,schluessel,1211));
  map[3]=pos-ax*rx;ly[3]=ry*(.08f+.10f*Zufall(seed,schluessel,1212));
  map[4]=pos+az*rz;ly[4]=ry*(.08f+.10f*Zufall(seed,schluessel,1213));
  map[5]=pos-az*rz;ly[5]=ry*(.08f+.10f*Zufall(seed,schluessel,1214));
  float[] boden=new float[6];
  for(int i=0;i<6;i++){
   HoehlenOrt o=Gang.Abfrage(map[i]);
   if(!o.Innen||o.Lichtraum<.35f)return;
   if(!(o.Wandabstand>.012f&&o.Wandabstand<=Hoehlengang.Koerper-.012f))return;
   boden[i]=Gang.Boden(map[i]);
  }
  int basis=ecken.Count;
  for(int i=0;i<6;i++){
   Vector3 v=Hoehlengang.Szene(map[i],boden[i]+ly[i]);ecken.Add(v);
   float dx=map[i].x-pos.x,dz=-(map[i].y-pos.y);
   Vector3 n=new Vector3(dx/(rx*rx),ly[i]/(ry*ry),dz/(rz*rz));
   if(n.sqrMagnitude<1e-12f)n=Vector3.up;else n.Normalize();
   normalen.Add(n);
  }
  int[] faces={0,4,2, 0,2,5, 0,5,3, 0,3,4, 1,2,4, 1,5,2, 1,3,5, 1,4,3};
  for(int i=0;i<faces.Length;i+=3){
   int a=basis+faces[i],b=basis+faces[i+1],c=basis+faces[i+2];
   Vector3 pa=ecken[a],pb=ecken[b],pc=ecken[c];
   Vector3 cr=Vector3.Cross(pb-pa,pc-pa);
   if(cr.sqrMagnitude<1e-14f)continue;
   steine.Add(a);steine.Add(b);steine.Add(c);
  }
 }
 void VersucheSpalte(int schluessel,Vector2 mitte,Vector2 tan,Vector2 richtung,List<Vector3> ecken,List<Vector3> normalen,List<int> spalten){
  int seed=Gang.Seed;
  float laenge=spaltLaenge*(.75f+.5f*Zufall(seed,schluessel,2201));
  float breite=.012f+.018f*Zufall(seed,schluessel,2202);
  Vector2[] punkte=new Vector2[3];
  for(int a=0;a<3;a++){
   Vector2 start=mitte+tan*((a-1)*laenge*.5f);
   if(!Gang.Abfrage(start).Innen)return;
   Vector2 q;HoehlenOrt o;
   if(!FindeWand(start,richtung,.065f,.29f,out q,out o))return;
   if(!(o.Wandabstand>.05f&&o.Wandabstand<=.34f)||o.Lichtraum<.2f)return;
   punkte[a]=q;
  }
  if((punkte[2]-punkte[0]).magnitude<.06f)return;
  Vector2[] links=new Vector2[3],rechts=new Vector2[3];float[] bodenL=new float[3],bodenR=new float[3];
  for(int a=0;a<3;a++){
   Vector2 vor=a==0?punkte[1]-punkte[0]:a==2?punkte[2]-punkte[1]:punkte[2]-punkte[0];
   if(vor.sqrMagnitude<1e-6f)return;vor.Normalize();
   Vector2 quer=new Vector2(-vor.y,vor.x);
   links[a]=punkte[a]+quer*(breite*.5f);rechts[a]=punkte[a]-quer*(breite*.5f);
   HoehlenOrt ol=Gang.Abfrage(links[a]),or=Gang.Abfrage(rechts[a]);
   if(!ol.Innen||!or.Innen||ol.Lichtraum<.15f||or.Lichtraum<.15f)return;
   if(!(ol.Wandabstand>.012f&&ol.Wandabstand<=Hoehlengang.Koerper-.012f))return;
   if(!(or.Wandabstand>.012f&&or.Wandabstand<=Hoehlengang.Koerper-.012f))return;
   bodenL[a]=Gang.Boden(links[a])+.025f;bodenR[a]=Gang.Boden(rechts[a])+.025f;
  }
  int basis=ecken.Count;
  for(int a=0;a<3;a++){
   ecken.Add(Hoehlengang.Szene(links[a],bodenL[a]));normalen.Add(Vector3.up);
   ecken.Add(Hoehlengang.Szene(rechts[a],bodenR[a]));normalen.Add(Vector3.up);
  }
  for(int a=0;a<2;a++){
   int l0=basis+a*2,r0=l0+1,l1=l0+2,r1=l0+3;
   DreieckOben(ecken,spalten,l0,r0,l1);
   DreieckOben(ecken,spalten,r0,r1,l1);
  }
 }
 void BaueSchmuck(){
  List<Vector3> ecken=new List<Vector3>(),normalen=new List<Vector3>();
  List<int> spalten=new List<int>(),steine=new List<int>();
  for(int e=0;e<Gang.Kantenzahl;e++){
   int ai,bi;Gang.KanteVonBis(e,out ai,out bi);
   Vector2 pa=Gang.Knotenpunkt(ai),pb=Gang.Knotenpunkt(bi);
   Vector2 ab=pb-pa;float l=ab.magnitude;if(l<1.6f)continue;
   Vector2 tan=ab/l,perp=new Vector2(-tan.y,tan.x);
   int anzahl=Mathf.Max(1,Mathf.FloorToInt((l-1.4f)/steinSchritt));
   for(int s=0;s<anzahl;s++){
    float laengeAbstand=.7f+(s+.5f)*steinSchritt;if(laengeAbstand>l-.4f)break;
    Vector2 mitte=Vector2.Lerp(pa,pb,laengeAbstand/l);
    for(int seite=-1;seite<=1;seite+=2){
     Vector2 richtung=perp*(float)seite;
     int schluessel=unchecked(e*131+s*17+(seite>0?7:3));
     if(Zufall(Gang.Seed,schluessel,1101)<steinDichte)VersucheStein(schluessel,mitte,richtung,ecken,normalen,steine);
     if(Zufall(Gang.Seed,schluessel,2203)<spaltDichte)VersucheSpalte(schluessel,mitte,tan,richtung,ecken,normalen,spalten);
    }
   }
  }
  // Deterministischer Notlauf, falls die Dichtewuerfel an einer Kante nichts geliefert haben.
  if(spalten.Count==0||steine.Count==0){
   bool fertig=false;
   for(int e=0;e<Gang.Kantenzahl&&!fertig;e++){
    int ai,bi;Gang.KanteVonBis(e,out ai,out bi);
    Vector2 pa=Gang.Knotenpunkt(ai),pb=Gang.Knotenpunkt(bi);
    Vector2 ab=pb-pa;float l=ab.magnitude;if(l<1.6f)continue;
    Vector2 tan=ab/l,perp=new Vector2(-tan.y,tan.x);
    int anzahl=Mathf.Max(1,Mathf.FloorToInt((l-1.4f)/steinSchritt));
    for(int s=0;s<anzahl&&!fertig;s++){
     float laengeAbstand=.7f+(s+.5f)*steinSchritt;if(laengeAbstand>l-.4f)break;
     Vector2 mitte=Vector2.Lerp(pa,pb,laengeAbstand/l);
     for(int seite=-1;seite<=1;seite+=2){
      Vector2 richtung=perp*(float)seite;
      int schluessel=unchecked(e*131+s*17+(seite>0?7:3));
      if(steine.Count==0)VersucheStein(schluessel,mitte,richtung,ecken,normalen,steine);
      if(spalten.Count==0)VersucheSpalte(schluessel,mitte,tan,richtung,ecken,normalen,spalten);
      if(steine.Count>0&&spalten.Count>0){fertig=true;break;}
     }
    }
   }
  }
  int nv=ecken.Count;Vector2[] uvs=new Vector2[nv];
  for(int i=0;i<nv;i++)uvs[i]=new Vector2(TiefeImBerg(new Vector2(ecken[i].x,-ecken[i].z)),0);
  SpaltDreiecke=spalten.Count/3;SteinDreiecke=steine.Count/3;
  if(nv==0){
   schmuckNetz=new Mesh();schmuckNetz.name="Karstbild Schmuck";
  }else{
   schmuckNetz=ErzeugeTeilnetz("Karstbild Schmuck",ecken.ToArray(),normalen.ToArray(),uvs,
    new int[][]{spalten.ToArray(),steine.ToArray()});
  }
  schmuckRenderer=HaengeKind("Spalten und Steine",schmuckNetz,schmuckStoffe);
  schmuckRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
 }

 // ---- echte Wasserflaechen und Feuchtraender vorbereiten ----
 void BaueWasserzellen(){
  float z=WasserZelle,x0=Gang.Grenze.xMin;
  int nx=Mathf.CeilToInt(Gang.Grenze.width/z),ny=Mathf.CeilToInt(Gang.Grenze.yMax/z);
  List<Vector2> ecken=new List<Vector2>();List<int> knoten=new List<int>();List<float> boden=new List<float>(),decke=new List<float>();
  for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
   Vector2 a=new Vector2(x0+i*z,j*z),b=new Vector2(x0+(i+1)*z,j*z),d=new Vector2(x0+(i+1)*z,(j+1)*z),c=new Vector2(x0+i*z,(j+1)*z);
   Vector2[] q=new Vector2[]{a,b,d,c};bool ok=true;
   int[] ns=new int[4];float[] bo=new float[4],de=new float[4];
   for(int k=0;k<4;k++){
    HoehlenOrt o=Gang.Abfrage(q[k]);int n=Wasser.KnotenAn(q[k]);
    if(!o.Innen||n<0||n>=Wasser.Knoten||o.Decke<=o.Boden+.03f){ok=false;break;}
    ns[k]=n;bo[k]=o.Boden;de[k]=o.Decke;
   }
   if(!ok)continue;
   for(int k=0;k<4;k++){ecken.Add(q[k]);knoten.Add(ns[k]);boden.Add(bo[k]);decke.Add(de[k]);}
  }
  wzAnzahl=ecken.Count/4;wzEcken=ecken.ToArray();wzKnoten=knoten.ToArray();wzBoden=boden.ToArray();wzDecke=decke.ToArray();
  int maxV=wzAnzahl*4;wzSlot=new int[wzAnzahl];
  for(int i=0;i<wzAnzahl;i++)wzSlot[i]=-1;
  wVerts=new Vector3[maxV];wNorms=new Vector3[maxV];wUvs=new Vector2[maxV];wTris=new int[wzAnzahl*6];
  for(int i=0;i<maxV;i++)wNorms[i]=Vector3.up;
  for(int i=0;i<maxV;i++)wUvs[i]=new Vector2(wzEcken[i].x*.25f,wzEcken[i].y*.25f);
  knotenPegel=new float[Wasser.Knoten];knotenWasser=new bool[Wasser.Knoten];knotenFeucht=new bool[Wasser.Knoten];
  wasserNetz=new Mesh();wasserNetz.name="Karstbild Wasser";SetzeIndexformat(wasserNetz,maxV);wasserNetz.MarkDynamic();
  wasserNetz.bounds=netzGrenzen;
  wasserRenderer=HaengeKind("Wasser",wasserNetz,wasserStoffe);
  wasserRenderer.receiveShadows=false;
  wasserRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  wasserRenderer.enabled=false;wasserAktiv=false;
 }
 void BaueFeuchtzellen(){
  float z=FeuchtZelle,x0=Gang.Grenze.xMin;
  int nx=Mathf.CeilToInt(Gang.Grenze.width/z),ny=Mathf.CeilToInt(Gang.Grenze.yMax/z);
  List<Vector2> ecken=new List<Vector2>(),mitten=new List<Vector2>();List<float> boden=new List<float>();
  for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
   Vector2 a=new Vector2(x0+i*z,j*z),b=new Vector2(x0+(i+1)*z,j*z),d=new Vector2(x0+(i+1)*z,(j+1)*z),c=new Vector2(x0+i*z,(j+1)*z);
   Vector2 mitte=new Vector2((a.x+b.x)*.5f,(a.y+d.y)*.5f);
   Vector2[] q=new Vector2[]{a,b,d,c};bool ok=true;float[] bo=new float[4];
   for(int k=0;k<4;k++){
    HoehlenOrt o=Gang.Abfrage(q[k]);
    if(!o.Innen||o.Decke<=o.Boden+.05f){ok=false;break;}
    bo[k]=o.Boden;
   }
   if(!ok||!Gang.Abfrage(mitte).Innen)continue;
   for(int k=0;k<4;k++){ecken.Add(q[k]);boden.Add(bo[k]);}
   mitten.Add(mitte);
  }
  fzAnzahl=mitten.Count;fEcken=ecken.ToArray();fMitte=mitten.ToArray();fBoden=boden.ToArray();
  int maxV=fzAnzahl*4;
  fVerts=new Vector3[maxV];fNorms=new Vector3[maxV];fUvs=new Vector2[maxV];fTris=new int[fzAnzahl*6];
  for(int i=0;i<maxV;i++){fNorms[i]=Vector3.up;fUvs[i]=new Vector2(TiefeImBerg(fEcken[i]),0);}
  feuchtNetz=new Mesh();feuchtNetz.name="Karstbild Feuchtrand";SetzeIndexformat(feuchtNetz,maxV);feuchtNetz.MarkDynamic();
  feuchtNetz.bounds=netzGrenzen;
  feuchtRenderer=HaengeKind("Feuchtrand",feuchtNetz,feuchtStoffe);
  feuchtRenderer.receiveShadows=false;
  feuchtRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  feuchtRenderer.enabled=false;feuchtAktiv=false;
 }

 // ---- laufende Aktualisierung: nur vorbestimmte Puffer und echte Wasserwerte, keine neuen Quellen ----
 public void Aktualisieren(){
  if(Entsorgt||Wasser==null||Wurzel==null)throw new ObjectDisposedException("Karstbild");
  WasserAktualisieren();
  FeuchtAktualisieren();
 }
 void WasserAktualisieren(){
  for(int i=0;i<knotenPegel.Length;i++){
   HoehlenWasserKnoten ki=Wasser.Knoteninfo(i);
   knotenPegel[i]=ki.Pegel;knotenWasser[i]=ki.Volumen>1e-6;
   knotenFeucht[i]=knotenWasser[i]||ki.Marke>Hoehlenwasser.Kein*.5f;
  }
  int zellen=0,ix=0;
  for(int c=0;c<wzAnzahl;c++){
   int b=c*4;bool nass=true;
   for(int k=0;k<4;k++){
    int n=wzKnoten[b+k];float p=knotenPegel[n];
    if(!knotenWasser[n]||!(p>wzBoden[b+k]+.02f&&p<wzDecke[b+k]-.02f)){nass=false;break;}
   }
   if(!nass){wzSlot[c]=-1;continue;}
   wzSlot[c]=zellen;
   int vb=zellen*4;
   for(int k=0;k<4;k++){
    Vector2 q=wzEcken[b+k];wVerts[vb+k]=new Vector3(q.x,knotenPegel[wzKnoten[b+k]],-q.y);
   }
   wTris[ix++]=vb;wTris[ix++]=vb+1;wTris[ix++]=vb+2;
   wTris[ix++]=vb;wTris[ix++]=vb+2;wTris[ix++]=vb+3;
   zellen++;
  }
  Wasserzellen=zellen;WasserDreiecke=zellen*2;WasserSichtbar=zellen>0;
  if(zellen>0){
   wasserNetz.SetVertices(wVerts);wasserNetz.SetNormals(wNorms);wasserNetz.SetUVs(0,wUvs);
   wasserNetz.SetIndices(wTris,0,ix,MeshTopology.Triangles,0,false,0);
   wasserNetz.bounds=netzGrenzen;
   if(!wasserRenderer.enabled)wasserRenderer.enabled=true;
   wasserAktiv=true;
  }else if(wasserAktiv){
   wasserNetz.Clear();wasserRenderer.enabled=false;wasserAktiv=false;
  }
 }
 void FeuchtAktualisieren(){
  int zellen=0,ix=0;
  for(int c=0;c<fzAnzahl;c++){
   int n=Wasser.KnotenAn(fMitte[c]);
   if(n<0||!knotenFeucht[n])continue;
   if(!(Wasser.Naesse(fMitte[c])>.08f))continue;
   int vb=zellen*4,b=c*4;
   for(int k=0;k<4;k++){
    Vector2 q=fEcken[b+k];fVerts[vb+k]=new Vector3(q.x,fBoden[b+k]+.028f,-q.y);
   }
   fTris[ix++]=vb;fTris[ix++]=vb+1;fTris[ix++]=vb+2;
   fTris[ix++]=vb;fTris[ix++]=vb+2;fTris[ix++]=vb+3;
   zellen++;
  }
  FeuchtDreiecke=zellen*2;
  if(zellen>0){
   feuchtNetz.SetVertices(fVerts);feuchtNetz.SetNormals(fNorms);feuchtNetz.SetUVs(0,fUvs);
   feuchtNetz.SetIndices(fTris,0,ix,MeshTopology.Triangles,0,false,0);
   feuchtNetz.bounds=netzGrenzen;
   if(!feuchtRenderer.enabled)feuchtRenderer.enabled=true;
   feuchtAktiv=true;
  }else if(feuchtAktiv){
   feuchtNetz.Clear();feuchtRenderer.enabled=false;feuchtAktiv=false;
  }
 }

 // ---- Aufraeumen ----
 static void Zerstoere(UnityEngine.Object o){
  if(o==null)return;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }
 public void Dispose(){
  if(Entsorgt)return;
  Entsorgt=true;
  Zerstoere(Wurzel);Wurzel=null;
  Zerstoere(wasserNetz);Zerstoere(feuchtNetz);Zerstoere(schmuckNetz);Zerstoere(felsNetz);
  wasserNetz=null;feuchtNetz=null;schmuckNetz=null;felsNetz=null;
  Zerstoere(wasserStoff);Zerstoere(randStoff);Zerstoere(steinStoff);Zerstoere(spalteStoff);
  Zerstoere(salzStoff);Zerstoere(feuchtStoff);Zerstoere(felsStoff);
  wasserStoff=null;randStoff=null;steinStoff=null;spalteStoff=null;salzStoff=null;feuchtStoff=null;felsStoff=null;
  felsStoffe=null;schmuckStoffe=null;feuchtStoffe=null;wasserStoffe=null;
  felsRenderer=null;schmuckRenderer=null;feuchtRenderer=null;wasserRenderer=null;
  wzEcken=null;wzKnoten=null;wzSlot=null;wzBoden=null;wzDecke=null;wVerts=null;wNorms=null;wUvs=null;wTris=null;
  knotenPegel=null;knotenWasser=null;knotenFeucht=null;
  fEcken=null;fMitte=null;fBoden=null;fVerts=null;fNorms=null;fUvs=null;fTris=null;
  wzAnzahl=0;fzAnzahl=0;Wasserzellen=0;WasserDreiecke=0;FeuchtDreiecke=0;WasserSichtbar=false;
 }

 // ---- statische Regelpruefung: wirft bei jedem Regelverstoss eine benannte Ausnahme ----
 static void Erwarte(bool bedingung,string grund){
  if(!bedingung)throw new InvalidOperationException("Karstbild D31: "+grund);
 }
 static void Gleich<T>(T[] a,T[] b,string was){
  Erwarte(a!=null&&b!=null,was+": Array fehlt");
  Erwarte(a.Length==b.Length,was+": Laenge "+a.Length+" statt "+b.Length);
  for(int i=0;i<a.Length;i++)if(!object.Equals(a[i],b[i]))Erwarte(false,was+" weicht bei Index "+i+" ab");
 }
 static void PruefeTeilnetz(Mesh m,int[] erwartet,string was){
  Erwarte(m!=null,was+": Netz fehlt");
  Vector3[] v=m.vertices;Vector3[] n=m.normals;
  Erwarte(v.Length>0,was+": keine Ecken");
  Erwarte(n.Length==v.Length,was+": Normalenlaenge");
  for(int i=0;i<v.Length;i++){
   Erwarte(!float.IsNaN(v[i].x)&&!float.IsNaN(v[i].y)&&!float.IsNaN(v[i].z)&&!float.IsInfinity(v[i].x)&&!float.IsInfinity(v[i].y)&&!float.IsInfinity(v[i].z),was+": Ecke nicht endlich");
   Erwarte(!float.IsNaN(n[i].x)&&!float.IsNaN(n[i].y)&&!float.IsNaN(n[i].z)&&n[i].sqrMagnitude>.5f,was+": Normale ungueltig");
  }
  for(int s=0;s<erwartet.Length;s++){
   int[] tri=m.GetTriangles(s);
   Erwarte(tri.Length%3==0,was+": Dreiecksarray nicht durch 3 teilbar");
   Erwarte(tri.Length/3==erwartet[s],was+" Teil "+s+": "+tri.Length/3+" statt "+erwartet[s]+" Dreiecke");
   for(int t=0;t<tri.Length;t+=3){
    int ia=tri[t],ib=tri[t+1],ic=tri[t+2];
    Erwarte(ia>=0&&ib>=0&&ic>=0&&ia<v.Length&&ib<v.Length&&ic<v.Length,was+": Index ausserhalb");
    Erwarte(ia!=ib&&ib!=ic&&ia!=ic,was+": Dreieck mit doppelter Ecke");
    float flaeche=Vector3.Cross(v[ib]-v[ia],v[ic]-v[ia]).magnitude*.5f;
    Erwarte(flaeche>1e-8f&&!float.IsNaN(flaeche),was+": entartetes Dreieck");
   }
  }
 }
 static float OberflaecheMax(Karstbild k){
  float max=float.NegativeInfinity;int n=0;
  for(int c=0;c<k.wzAnzahl;c++){
   int slot=k.wzSlot[c];if(slot<0)continue;
   for(int j=0;j<4;j++){max=Mathf.Max(max,k.wVerts[slot*4+j].y);n++;}
  }
  return n>0?max:float.NaN;
 }
 static void PruefeBau(Karstbild k,HoehlenTyp typ){
  string was=typ.ToString();
  Erwarte(k.Wurzel!=null&&k.Wurzel.transform.parent==k.Eltern,was+": Wurzel nicht am Eltern-Transform");
  Erwarte(k.Stil==(int)typ,was+": Stil passt nicht zum Typ");
  Erwarte(k.FelsDreiecke>0&&k.WandFeuchtDreiecke>0&&k.SalzDreiecke>0,was+": Fels, Wandfeuchte oder Salzband fehlt");
  Erwarte(k.SpaltDreiecke>0&&k.SteinDreiecke>0,was+": Spalten oder Steine fehlen");
  Erwarte(k.FelsDreiecke+k.WandFeuchtDreiecke+k.SalzDreiecke==k.OberflaecheDreiecke,was+": Flaechenanteile decken den Fels nicht");
  PruefeTeilnetz(k.felsNetz,new int[]{k.FelsDreiecke,k.WandFeuchtDreiecke,k.SalzDreiecke},was+" Fels");
  PruefeTeilnetz(k.schmuckNetz,new int[]{k.SpaltDreiecke,k.SteinDreiecke},was+" Schmuck");
  Erwarte(k.felsRenderer.sharedMaterials.Length==3&&k.felsRenderer.sharedMaterials[0]==k.felsStoff
   &&k.felsRenderer.sharedMaterials[1]==k.feuchtStoff&&k.felsRenderer.sharedMaterials[2]==k.salzStoff,was+": Felsmaterialien nicht wiederverwendet");
  Erwarte(k.schmuckRenderer.sharedMaterials.Length==2&&k.schmuckRenderer.sharedMaterials[0]==k.spalteStoff
   &&k.schmuckRenderer.sharedMaterials[1]==k.steinStoff,was+": Schmuckmaterialien nicht wiederverwendet");
  Erwarte(k.wasserRenderer.sharedMaterial!=null&&k.wasserRenderer.sharedMaterial==k.wasserStoff,was+": Wassermaterial nicht wiederverwendet");
  Erwarte(k.feuchtRenderer.sharedMaterial!=null&&k.feuchtRenderer.sharedMaterial==k.randStoff,was+": Feuchtmaterial nicht wiederverwendet");
  Erwarte(k.Wurzel.GetComponentsInChildren<Collider>(true).Length==0,was+": unerwarteter Collider");
  Vector3[] sv=k.schmuckNetz.vertices;
  for(int i=0;i<sv.Length;i++){
   Vector2 welt=new Vector2(sv[i].x,-sv[i].z);HoehlenOrt o=k.Gang.Abfrage(welt);
   Erwarte(o.Innen,was+": Schmuck ausserhalb des Hohlraums");
   Erwarte(o.Wandabstand>.004f&&o.Wandabstand<=Hoehlengang.Koerper-.005f,was+": Schmuck in der Gehlinie");
   Erwarte(!k.Gang.Begehbar(welt),was+": Schmuck auf begehbarer Flaeche");
  }
 }
 static void PruefeAbzweige(Karstbild k,HoehlenTyp typ){
  string was=typ.ToString();int n=k.Gang.Knotenzahl;
  int[] grad=new int[n];
  for(int e=0;e<k.Gang.Kantenzahl;e++){int a,b;k.Gang.KanteVonBis(e,out a,out b);grad[a]++;grad[b]++;}
  int kreuze=0;
  for(int i=0;i<n;i++){
   if(grad[i]<3)continue;
   kreuze++;
   Vector2 p=k.Gang.Knotenpunkt(i);
   Erwarte(k.Gang.Begehbar(p),was+": Abzweigknoten nicht begehbar");
   for(int e=0;e<k.Gang.Kantenzahl;e++){
    int a,b;k.Gang.KanteVonBis(e,out a,out b);
    if(a!=i&&b!=i)continue;
    int ander=a==i?b:a;Vector2 q=k.Gang.Knotenpunkt(ander);Vector2 d=q-p;float l=d.magnitude;
    if(l<.01f)continue;d/=l;
    float ende=Mathf.Min(1.4f,l-.05f);
    for(float s=.2f;s<=ende+.0001f;s+=.2f)Erwarte(k.Gang.Begehbar(p+d*s),was+": Verschluss am Abzweig "+i);
   }
  }
  Erwarte(kreuze>0,was+": kein Abzweig gefunden");
 }
 static void PruefeWasser(Karstbild k,Hoehlenwasser w,HoehlenTyp typ,bool trockenNoetig){
  string was=typ.ToString();
  Erwarte(object.ReferenceEquals(k.Wasser,w),was+": falsche Wasserquelle");
  Erwarte(k.WasserDreiecke==k.Wasserzellen*2,was+": Wasserzellen und Dreiecke passen nicht");
  Erwarte(k.WasserSichtbar==(k.WasserDreiecke>0),was+": WasserSichtbarkeit falsch");
  Erwarte(k.wasserRenderer.enabled==k.WasserSichtbar,was+": Wasserrenderer nicht passend geschaltet");
  if(k.WasserDreiecke>0)PruefeTeilnetz(k.wasserNetz,new int[]{k.WasserDreiecke},was+" Wasser");
  for(int c=0;c<k.wzAnzahl;c++){
   int slot=k.wzSlot[c];
   if(slot<0){
    bool blockiert=false;
    for(int j=0;j<4;j++){
     int n=k.wzKnoten[c*4+j];float p=w.Pegel(n);
     if(!k.knotenWasser[n]||!(p>k.wzBoden[c*4+j]+.02f&&p<k.wzDecke[c*4+j]-.02f))blockiert=true;
    }
    Erwarte(blockiert,was+": Wasserzelle ohne Wasser nicht abgeschaltet");
    continue;
   }
   for(int j=0;j<4;j++){
    int n=k.wzKnoten[c*4+j];float p=w.Pegel(n);
    float bo=k.wzBoden[c*4+j],de=k.wzDecke[c*4+j];Vector2 q=k.wzEcken[c*4+j];
    Erwarte(k.knotenWasser[n]&&p>bo+.015f&&p<de-.015f,was+": Wasserzelle ohne echten Pegel");
    Vector3 pos=k.wVerts[slot*4+j];
    Erwarte(Mathf.Abs(pos.x-q.x)<1e-4f&&Mathf.Abs(pos.z+q.y)<1e-4f&&Mathf.Abs(pos.y-p)<1e-4f,was+": Wasseroberflaeche nicht auf echtem Pegel");
    HoehlenOrt o=k.Gang.Abfrage(q);
    Erwarte(o.Innen&&pos.y>o.Boden+.005f&&pos.y<o.Decke-.005f,was+": Wasser ausserhalb des gefluteten Hohlraums");
   }
  }
  bool[] benutzt=new bool[w.Knoten];
  for(int c=0;c<k.wzAnzahl;c++){
   if(k.wzSlot[c]<0)continue;
   for(int j=0;j<4;j++)benutzt[k.wzKnoten[c*4+j]]=true;
  }
  int trocken=-1;
  for(int i=0;i<w.Knoten;i++){
   HoehlenWasserKnoten ki=w.Knoteninfo(i);
   if(ki.Volumen<=1e-6&&!benutzt[i]){trocken=i;break;}
  }
  if(trockenNoetig&&k.WasserDreiecke>0)Erwarte(trocken>=0,was+": trotz lokaler Flutung keine trockene Kammer");
  Erwarte(k.feuchtRenderer.enabled==(k.FeuchtDreiecke>0),was+": Feuchtrandrenderer nicht passend geschaltet");
  if(k.FeuchtDreiecke>0)PruefeTeilnetz(k.feuchtNetz,new int[]{k.FeuchtDreiecke},was+" Feuchtrand");
 }
 static void PruefeGleich(Karstbild a,Karstbild b,string phase){
  Gleich(a.felsNetz.vertices,b.felsNetz.vertices,phase+": Fels Ecken");
  Gleich(a.felsNetz.normals,b.felsNetz.normals,phase+": Fels Normalen");
  for(int s=0;s<3;s++)Gleich(a.felsNetz.GetTriangles(s),b.felsNetz.GetTriangles(s),phase+": Fels Teil "+s);
  Gleich(a.schmuckNetz.vertices,b.schmuckNetz.vertices,phase+": Schmuck Ecken");
  Gleich(a.schmuckNetz.normals,b.schmuckNetz.normals,phase+": Schmuck Normalen");
  for(int s=0;s<2;s++)Gleich(a.schmuckNetz.GetTriangles(s),b.schmuckNetz.GetTriangles(s),phase+": Schmuck Teil "+s);
  Erwarte(a.WasserDreiecke==b.WasserDreiecke&&a.Wasserzellen==b.Wasserzellen&&a.FeuchtDreiecke==b.FeuchtDreiecke,phase+": dynamische Anzahl weicht ab");
  Gleich(a.wasserNetz.GetTriangles(0),b.wasserNetz.GetTriangles(0),phase+": Wasser Dreiecke");
  Gleich(a.wasserNetz.vertices,b.wasserNetz.vertices,phase+": Wasser Ecken");
  Gleich(a.feuchtNetz.GetTriangles(0),b.feuchtNetz.GetTriangles(0),phase+": Feuchtrand Dreiecke");
  Gleich(a.feuchtNetz.vertices,b.feuchtNetz.vertices,phase+": Feuchtrand Ecken");
 }
 static float Farbabstand(Color a,Color b){
  float dr=a.r-b.r,dg=a.g-b.g,db=a.b-b.b;return Mathf.Sqrt(dr*dr+dg*dg+db*db);
 }

 // Statische Selbstpruefung ohne Szene: alle drei Hoehlentypen, Determinismus, Dreiecksgueltigkeit,
 // sichtbare Schichten, Abzweige ohne Verschluss, echte lokale Pegel, Abfluss und Regen ohne Zusatzquelle,
 // unveraenderte Pufferreferenzen und Dispose. Ergebnis kurz, bei Fehler InvalidOperationException.
 public static string Pruefen(){
  GameObject pruef=new GameObject("Karstbild D31 Pruefung");
  Color[] felsFarben=new Color[3],wasserFarben=new Color[3];float[] salzMitten=new float[3],steinDichten=new float[3];
  try{
   HoehlenTyp[] typen=new HoehlenTyp[]{HoehlenTyp.Block,HoehlenTyp.Tief,HoehlenTyp.Tiefste};
   Vector2 ursprung=new Vector2(50f,40f);int seed=31;float eingang=120f;
   for(int ti=0;ti<typen.Length;ti++){
    HoehlenTyp typ=typen[ti];string was=typ.ToString();
    Hoehlengang g1=new Hoehlengang("karst-d31-"+was,typ,seed,eingang,ursprung);
    Hoehlengang g2=new Hoehlengang("karst-d31-"+was,typ,seed,eingang,ursprung);
    Hoehlenwasser w1=new Hoehlenwasser(g1),w2=new Hoehlenwasser(g2);
    Karstbild a=null,b=null;
    try{
     a=new Karstbild(pruef.transform,g1,w1);
     b=new Karstbild(pruef.transform,g2,w2);
     PruefeBau(a,typ);PruefeBau(b,typ);PruefeAbzweige(a,typ);PruefeAbzweige(b,typ);
     PruefeGleich(a,b,"trocken");Erwarte(w1.Speichern()==w2.Speichern(),was+": Wasserzustand trocken nicht deterministisch");
     Erwarte(a.WasserDreiecke==0&&a.FeuchtDreiecke==0&&!a.WasserSichtbar&&!a.wasserRenderer.enabled,was+": trockener Anfang zeigt Wasser oder Feuchtrand");
     felsFarben[ti]=a.farbeFels;wasserFarben[ti]=a.farbeWasser;salzMitten[ti]=a.salzMitte;steinDichten[ti]=a.steinDichte;

     // tiefsten Knoten gezielt fluten; hoehere Kammern muessen trocken bleiben
     int tief=0;float tiefBoden=float.PositiveInfinity;
     for(int i=0;i<w1.Knoten;i++){float bo=w1.Knoteninfo(i).Boden;if(bo<tiefBoden){tiefBoden=bo;tief=i;}}
     double menge=.30*w1.Knoteninfo(tief).Kapazitaet;
     double acc1=w1.Einspeisen(tief,menge),acc2=w2.Einspeisen(tief,menge);
     Erwarte(acc1>0&&acc2>0,was+": Fluesse nicht annehmbar");
     w1.Voran(.25f,0f);w2.Voran(.25f,0f);
     Vector3[] wvRef=a.wVerts;Vector3[] wnRef=a.wNorms;int[] wtRef=a.wTris;int[] wzRef=a.wzSlot;
     Vector3[] fvRef=a.fVerts;int[] ftRef=a.fTris;Mesh wasserMeshRef=a.wasserNetz,feuchtMeshRef=a.feuchtNetz;
     string sv=w1.Speichern();
     a.Aktualisieren();b.Aktualisieren();
     Erwarte(w1.Speichern()==sv,was+": Aktualisieren veraendert den Wasserzustand");
     Erwarte(a.WasserDreiecke>0&&a.FeuchtDreiecke>0&&a.WasserSichtbar,was+": Flutung nicht sichtbar");
     PruefeWasser(a,w1,typ,true);PruefeGleich(a,b,"geflutet");Erwarte(w1.Speichern()==w2.Speichern(),was+": Wasserzustand geflutet nicht deterministisch");
     Erwarte(object.ReferenceEquals(a.wVerts,wvRef)&&object.ReferenceEquals(a.wNorms,wnRef)&&object.ReferenceEquals(a.wTris,wtRef)
      &&object.ReferenceEquals(a.wzSlot,wzRef)&&object.ReferenceEquals(a.fVerts,fvRef)&&object.ReferenceEquals(a.fTris,ftRef),was+": Puffer im Bild neu allokiert");
     Erwarte(object.ReferenceEquals(a.wasserNetz,wasserMeshRef)&&object.ReferenceEquals(a.feuchtNetz,feuchtMeshRef),was+": Netz im Bild ersetzt");
     float hVor=OberflaecheMax(a);
     string sVorUpdate=w1.Speichern();a.Aktualisieren();Erwarte(w1.Speichern()==sVorUpdate,was+": wiederholtes Aktualisieren veraendert Wasser");

     // Abfluss ohne neue Quelle: nur Voran(1,0), Pegel sinkt, danach Regen aus dem vorhandenen Modell
     for(int s=0;s<300;s++){w1.Voran(1f,0f);w2.Voran(1f,0f);}
     float hNachDrain=float.NaN;string sDrain=w1.Speichern();
     string sBilanz=w1.Bilanz().Ok?"ok":"fehler";
     // Aktualisieren darf den Zustand nicht anfassen; Oberflaeche danach separat messen
     a.Aktualisieren();b.Aktualisieren();
     Erwarte(w1.Speichern()==sDrain&&sBilanz=="ok",was+": Abfluss oder Bilanz waehrend Aktualisieren veraendert");
     hNachDrain=OberflaecheMax(a);
     Erwarte(float.IsNaN(hNachDrain)||hNachDrain<hVor-.0005f,was+": Wasseroberflaeche folgt Pegelsenkung nicht");
     PruefeWasser(a,w1,typ,false);PruefeGleich(a,b,"abgelaufen");Erwarte(w1.Speichern()==w2.Speichern(),was+": Wasserzustand abgelaufen nicht deterministisch");
     double volNach=w1.Bilanz().InHoehle;
     for(int s=0;s<1800;s++){w1.Voran(1f,40f);w2.Voran(1f,40f);}
     double volRegen=w1.Bilanz().InHoehle;string sRegen=w1.Speichern();
     a.Aktualisieren();b.Aktualisieren();
     Erwarte(w1.Speichern()==sRegen,was+": Aktualisieren veraendert Regenzustand");
     Erwarte(volRegen>volNach+1e-5&&w1.Bilanz().Ok,was+": Regen erhoeht Volumen nicht oder Bilanz kippt");
     Erwarte(a.WasserDreiecke>0&&a.WasserSichtbar,was+": Regenflutung nicht sichtbar");
     float hRegen=OberflaecheMax(a);
     Erwarte(!float.IsNaN(hRegen)&&(float.IsNaN(hNachDrain)||hRegen>hNachDrain+.0005f),was+": Wasseroberflaeche folgt Pegelanstieg nicht");
     PruefeWasser(a,w1,typ,false);PruefeGleich(a,b,"Regen");Erwarte(w1.Speichern()==w2.Speichern(),was+": Wasserzustand Regen nicht deterministisch");
     Erwarte(object.ReferenceEquals(a.wVerts,wvRef)&&object.ReferenceEquals(a.fVerts,fvRef),was+": Puffer nach Pegelwechsel ersetzt");

     // Aufraeumen und Idempotenz
     a.Dispose();b.Dispose();
     Erwarte(a.Entsorgt&&b.Entsorgt&&a.Wurzel==null&&b.Wurzel==null,was+": Dispose unvollstaendig");
     Erwarte(a.felsNetz==null&&a.schmuckNetz==null&&a.feuchtNetz==null&&a.wasserNetz==null&&a.felsStoff==null&&a.wasserStoff==null,was+": Dispose haelt Ressourcen");
     Erwarte(a.wVerts==null&&a.fVerts==null&&a.fEcken==null&&a.wzEcken==null,was+": Dispose haelt Puffer");
     a.Dispose();b.Dispose();
     bool geworfen=false;try{a.Aktualisieren();}catch(ObjectDisposedException){geworfen=true;}
     Erwarte(geworfen,was+": Aktualisieren nach Dispose ohne Ausnahme");
     a=null;b=null;
    }finally{
     if(a!=null)a.Dispose();if(b!=null)b.Dispose();
    }
   }
   Erwarte(Farbabstand(felsFarben[0],felsFarben[1])>.08f&&Farbabstand(wasserFarben[0],wasserFarben[1])>.04f, "Block- und Tiefhoehle sind farblich nicht unterschieden");
   Erwarte(salzMitten[0]<salzMitten[1]&&steinDichten[0]>steinDichten[1],"Block- und Tiefhoehle sind formal nicht unterschieden");
   return "Karstbild D31 ok: 3 Tiefen, Fels/Salz/Feuchte/Spalten/Steine, je Typ deterministisch, Pegel sinkt und steigt ohne Zusatzquelle, Dispose sauber";
  }finally{
   if(pruef!=null)Zerstoere(pruef);
  }
 }
}
}
