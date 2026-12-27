using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Aschflut {
// Kleine Uferinsekten am stillen Weiher: Kleinlibellen (Zygoptera, ohne konkrete
// Artzuweisung; die fließgewässerliebenden Prachtlibellen Calopteryx werden bewusst
// nicht verwendet) und Wasserläufer. Die Startplätze stammen deterministisch aus den
// realen Uferleben-Standorten und der tatsächlichen Wasserfläche. Im Tick läuft keine
// teure Gelände-, Freiheits- oder Pflanzenabfrage; Umweltwerte werden gedrosselt gelesen.
// Der Baustein registriert sich nicht selbst im Spiel und verändert keine Spielstände.
public sealed class Uferinsekten:IDisposable {
 const int MaxLibellen=6,MaxLaeufer=7,WellenPool=16;
 const float SichtWeite=180f,LibellenSkala=.86f;
 const int LSitz=0,LFlug=1,LSchwebe=2,LAusweichen=3;
 const int WNormal=0,WHeim=1,WSchutz=2,WFlucht=3;
 static readonly int FarbID=Shader.PropertyToID("_Color");

 sealed class Sitz {
  public Vector2 q;public int ix,iz,blatt;
  public float tiefe,licht,phasePflanze,basisY,score;
  public Vector3 lokalVersatz;public Quaternion haltung;
  public Vector4 pflanzWasser;
 }
 sealed class Libelle {
  public GameObject obj;public Transform[] fluegel=new Transform[4];
  public Vector2 heim;public Sitz sitz;
  public Vector3[] flugPunkte=new Vector3[0];public Vector2[] flugMap=new Vector2[0];
  public float licht,pegel,streu,fluegelPhase,flugAnteil,modusZeit,alarmAbkling;
  public Vector3 pos,ziel;public Quaternion dreh=Quaternion.identity;
  public int modus,zielArt,letzterPunkt;
  public bool amHalm=true,heimFern,warStrom,warRegen,warSturm,stromStark;
  public uint rng;
  public Vector2 Ort=>new Vector2(pos.x,-pos.z);
 }
 sealed class Laeufer {
  public GameObject obj;public Transform beinL,beinR;
  public Vector2 heim,ort,ziel,schutz,stossRichtung,gleitRichtung;
  public float revier,pegel,licht,streu,phase,winkel;
  public int modus;
  public bool heimFern,warStrom,warRegen,warSturm,stromStark;
  public float stossZeit,stossDauer,stossTakt,stossTempo,gleitTempo,beinWinkel,zielZeit,alarmAbkling;
  public uint rng;
 }
 sealed class LaeuferPlatz {
  public Vector2 heim,schutz;public float revier,pegel,licht,score;public int ix,iz;
 }
 sealed class Welle {
  public GameObject obj;public MeshRenderer rend;public MaterialPropertyBlock block;public bool aktiv;
  public float alter,leben,r0,r1,staerke;public Vector3 mitte;
 }

 readonly Fahrt f;readonly Uferleben ufer;readonly GameObject wurzelObjekt;readonly Transform wurzel;
 readonly List<Mesh> meshe=new List<Mesh>();readonly List<Material> stoffe=new List<Material>();
 readonly List<Libelle> libellen=new List<Libelle>();readonly List<Laeufer> laeufer=new List<Laeufer>();
 readonly Welle[] wellen=new Welle[WellenPool];int wellenZeiger;
 Mesh libellenKoerperMesh,fluegelVorneR,fluegelVorneL,fluegelHintenR,fluegelHintenL;
 Mesh laeuferKoerperMesh,laeuferBeineR,laeuferBeineL,ringMesh;
 Material chitin,irisBlau,irisTuerkis,irisSmaragd,irisBronze,auge,fluegel,bernstein,bein,wellenMaterial;
 Material[] libellenStoffeBlau,libellenStoffeGruen,laeuferStoffe,fluegelStoffe,laeuferBeinStoffe,wellenStoffe;
 float zeit,umweltAlter;bool beendet,umweltBereit;
 Vector2 letzterSpieler;bool spielerBekannt;
 float regen,schnee,sonne,tag,hell,tagLicht;bool regenStark;

 public int Libellen=>libellen.Count;
 public int Wasserlaeufer=>laeufer.Count;
 public int FluchtReaktionen{get;private set;}
 public int AusweichReaktionen=>FluchtReaktionen;
 public int Wiederkehr{get;private set;}
 public int Rueckkehr=>Wiederkehr;
 public int Fluege{get;private set;}
 public int StromReaktionen{get;private set;}
 public int RegenReaktionen{get;private set;}
 public int SturmReaktionen{get;private set;}
 public int Ringwellen{get;private set;}
 public int WellenAktiv{get{int n=0;for(int i=0;i<wellen.Length;i++)if(wellen[i]!=null&&wellen[i].aktiv)n++;return n;}}
 public int LibellenSitzend{get{int n=0;for(int i=0;i<libellen.Count;i++)if(libellen[i].amHalm)n++;return n;}}
 public int LibellenFliegend=>libellen.Count-LibellenSitzend;
 public int WasserlaeuferAktiv{get{int n=0;for(int i=0;i<laeufer.Count;i++)if(laeufer[i].stossZeit>0f)n++;return n;}}
 public int Meshes=>meshe.Count;
 public int Materialien=>stoffe.Count;
 public int RendererAnzahl{
  get{
   int n=0;
   for(int i=0;i<libellen.Count;i++)if(libellen[i].obj!=null&&libellen[i].obj.activeSelf)n+=5;
   for(int i=0;i<laeufer.Count;i++)if(laeufer[i].obj!=null&&laeufer[i].obj.activeSelf)n+=3;
   for(int i=0;i<wellen.Length;i++)if(wellen[i]!=null&&wellen[i].aktiv)n++;
   return n;
  }
 }
 public int Dreiecke{get{int n=0;for(int i=0;i<meshe.Count;i++)if(meshe[i]!=null)n+=meshe[i].triangles.Length/3;return n;}}
 public bool Beendet=>beendet;

 public Uferinsekten(Fahrt f,Transform parent,Uferleben ufer){
  this.f=f;this.ufer=ufer;
  if(f==null||f.g==null||f.k==null||f.k.frau==null||ufer==null||!f.g.Bruch)return;
  wurzelObjekt=new GameObject("Sturmweiher · Uferinsekten");wurzelObjekt.layer=28;
  if(parent!=null)wurzelObjekt.transform.SetParent(parent,false);
  wurzel=wurzelObjekt.transform;
  BaueFormen();BaueLibellen();BaueLaeufer();BaueWellen();
 }

 static float Zufall(int a,int b,int c){
  unchecked{
   uint v=(uint)(a*73856093)^(uint)(b*19349663)^(uint)(c*83492791);
   v^=v>>16;v*=0x7feb352du;v^=v>>15;v*=0x846ca68bu;v^=v>>16;
   return (v>>8)*(1f/16777216f);
  }
 }
 static float Weiter(ref uint saat){saat=unchecked(1664525u*saat+1013904223u);return (saat>>8)*(1f/16777216f);}
 static void KeinSchatten(MeshRenderer r){
  r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
  r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
 }

 Material Stoff(string name,Color c,float metall,float glanz){
  var sh=Shader.Find("Standard")??Shader.Find("Unlit/Color");
  var m=new Material(sh){name=name,color=c};
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metall);
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",glanz);
  stoffe.Add(m);return m;
 }
 Material Glas(string name,Color c,float metall,float glanz){
  var sh=Shader.Find("Standard")??Shader.Find("Unlit/Color");
  var m=new Material(sh){name=name,color=c};
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metall);
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",glanz);
  if(m.HasProperty("_Mode")){
   m.SetFloat("_Mode",3f);
   m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
   m.SetInt("_ZWrite",0);
   m.DisableKeyword("_ALPHATEST_ON");m.EnableKeyword("_ALPHABLEND_ON");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
   m.renderQueue=(int)RenderQueue.Transparent;m.SetOverrideTag("RenderType","Transparent");
  }
  stoffe.Add(m);return m;
 }
 Mesh Merke(Mesh m){meshe.Add(m);return m;}

 void BaueFormen(){
  chitin=Stoff("Kleinlibelle · Chitin",new Color(.075f,.06f,.045f),.32f,.42f);
  irisBlau=Stoff("Kleinlibelle · Iris blau",new Color(.055f,.30f,.90f),.72f,.80f);
  irisTuerkis=Stoff("Kleinlibelle · Iris türkis",new Color(.04f,.52f,.58f),.66f,.80f);
  irisSmaragd=Stoff("Kleinlibelle · Iris smaragd",new Color(.05f,.42f,.18f),.70f,.80f);
  irisBronze=Stoff("Kleinlibelle · Iris bronze",new Color(.46f,.31f,.09f),.80f,.72f);
  auge=Stoff("Uferinsekt · Auge",new Color(.018f,.02f,.028f),.35f,.92f);
  bernstein=Stoff("Wasserläufer · Bernstein",new Color(.42f,.26f,.09f),.25f,.55f);
  bein=Stoff("Wasserläufer · Bein",new Color(.15f,.095f,.045f),.20f,.42f);
  fluegel=Glas("Kleinlibelle · Flügel",new Color(.72f,.63f,.42f,.32f),.18f,.78f);
  wellenMaterial=Glas("Uferinsekt · Ringwelle",new Color(.82f,.89f,.87f,.60f),0f,.60f);
  libellenStoffeBlau=new[]{chitin,irisBlau,irisTuerkis,auge};
  libellenStoffeGruen=new[]{chitin,irisSmaragd,irisBronze,auge};
  laeuferStoffe=new[]{chitin,bernstein,auge};
  fluegelStoffe=new[]{fluegel};
  laeuferBeinStoffe=new[]{bein};
  wellenStoffe=new[]{wellenMaterial};
  libellenKoerperMesh=Merke(UferinsektenForm.LibellenKoerper());
  fluegelVorneR=Merke(UferinsektenForm.LibellenFluegel(true,true));
  fluegelVorneL=Merke(UferinsektenForm.LibellenFluegel(false,true));
  fluegelHintenR=Merke(UferinsektenForm.LibellenFluegel(true,false));
  fluegelHintenL=Merke(UferinsektenForm.LibellenFluegel(false,false));
  laeuferKoerperMesh=Merke(UferinsektenForm.WasserlaeuferKoerper());
  laeuferBeineR=Merke(UferinsektenForm.WasserlaeuferBeine(true));
  laeuferBeineL=Merke(UferinsektenForm.WasserlaeuferBeine(false));
  ringMesh=Merke(UferinsektenForm.Ringwelle());
 }

 Transform FluegelTeil(string name,Mesh m,Transform p){
  var o=new GameObject(name);o.layer=28;o.transform.SetParent(p,false);
  o.AddComponent<MeshFilter>().sharedMesh=m;
  var r=o.AddComponent<MeshRenderer>();r.sharedMaterials=fluegelStoffe;KeinSchatten(r);
  return o.transform;
 }
 Transform Beingruppe(string name,Mesh m,Transform p){
  var o=new GameObject(name);o.layer=28;o.transform.SetParent(p,false);
  o.AddComponent<MeshFilter>().sharedMesh=m;
  var r=o.AddComponent<MeshRenderer>();r.sharedMaterials=laeuferBeinStoffe;KeinSchatten(r);
  return o.transform;
 }

 List<Sitz> LibellenPlaetze(){
  var ergebnis=new List<Sitz>();
  if(ufer.Standorte==null||ufer.Standorte.Count==0)return ergebnis;
  var roh=ufer.Standorte;var kandidaten=new List<Sitz>();
  for(int i=0;i<roh.Count;i++){
   var st=roh[i];if(st.Art!=0&&st.Art!=1)continue;
   if(st.Art==1&&st.Tiefe>.24f)continue;
   int ix=RoundToInt((st.Ort.x-58f)/.95f),iz=RoundToInt((st.Ort.y-47f)/.95f);
   float hnom=st.Art==0?1.05f:.50f;int nBl=st.Art==0?7:8;
   int blatt=Min(nBl-1,(int)(Zufall(ix,iz,7)*nBl));
   float hblatt=hnom*(.72f+.28f*((blatt*37)%11)/10f);
   float basis=f.g.GrundHoehe(st.Ort)-.015f;float pegel=Wasserreise.Stand(f.g,st.Ort);
   float t=Lerp(.42f,.68f,Zufall(ix,iz,3));
   float minY=pegel+.07f;
   if(basis+hblatt*t<minY)t=(minY-basis)/hblatt+.015f;
   if(t<.28f)t=.28f;
   if(t>.86f)continue;
   float a=blatt*6.283185f/nBl;float dx=Cos(a),dz=Sin(a);
   var lokal=new Vector3(dx*.16f*hblatt*t,hblatt*t,dz*.16f*hblatt*t);
   int hash=unchecked((ix*73856093)^(iz*19349663));
   float phase=((hash&1023)/1023f)*6.283185f;
   int dichte=0;
   for(int k=0;k<roh.Count;k++){var p=roh[k];if((p.Art==0||p.Art==1)&&(p.Ort-st.Ort).sqrMagnitude<1.4f*1.4f)dichte++;}
   float dicht=Clamp01(dichte/6f);
   float score=.34f*Clamp01(st.Licht)+.26f*dicht+.15f*(1f-Clamp01(st.Fels))+.10f*(st.Art==0?1f:.45f)+.15f*Zufall(ix,iz,1)-(t>.8f?.08f:0f)+(st.Tiefe>.02f?1.5f:0f);
   Vector3 bladeUp=new Vector3(dx*.16f,1f,dz*.16f).normalized;
   Quaternion q0=Quaternion.FromToRotation(Vector3.forward,bladeUp);
   Quaternion haltung=q0*Quaternion.AngleAxis(Zufall(ix,iz,11)*360f,Vector3.forward);
   kandidaten.Add(new Sitz{q=st.Ort,ix=ix,iz=iz,blatt=blatt,tiefe=st.Tiefe,licht=Clamp01(st.Licht),phasePflanze=phase,basisY=basis,score=score,lokalVersatz=lokal,haltung=haltung});
  }
  kandidaten.Sort((a,b)=>{int c=b.score.CompareTo(a.score);if(c!=0)return c;int d=a.ix.CompareTo(b.ix);return d!=0?d:a.iz.CompareTo(b.iz);});
  for(int i=0;i<kandidaten.Count&&ergebnis.Count<MaxLibellen;i++){
   var k=kandidaten[i];bool ok=true;
   for(int j=0;j<ergebnis.Count;j++)if((ergebnis[j].q-k.q).sqrMagnitude<.42f*.42f){ok=false;break;}
   if(ok)ergebnis.Add(k);
  }
  for(int i=0;i<kandidaten.Count&&ergebnis.Count<MaxLibellen;i++){
   var k=kandidaten[i];if(ergebnis.Contains(k))continue;bool ok=true;
   for(int j=0;j<ergebnis.Count;j++)if((ergebnis[j].q-k.q).sqrMagnitude<.22f*.22f){ok=false;break;}
   if(ok)ergebnis.Add(k);
  }
  return ergebnis;
 }

 bool WasserFrei(Vector2 q,float r){
  return Wasserreise.Rand(q)>.26f&&Wasserreise.Tiefe(f.g,q)>.035f&&f.g.Frei(q,r,f.Offen,true);
 }

 void BaueFlugpunkte(Libelle l){
  var punkte=new List<Vector3>();var maps=new List<Vector2>();
  float pegel=Wasserreise.Stand(f.g,l.heim);
  for(int k=0;k<10&&punkte.Count<4;k++){
   float w=l.streu+k*2.399963f;float r=.65f+Zufall(l.sitz.ix,l.sitz.iz,31+k)*2.0f;
   Vector2 q=l.heim+new Vector2(Cos(w),Sin(w))*r;
   if(!WasserFrei(q,.06f))continue;
   float h=Wasserreise.Stand(f.g,q)+.28f+.36f*Zufall(l.sitz.ix,l.sitz.iz,51+k);
   punkte.Add(new Vector3(q.x,h,-q.y));maps.Add(q);
  }
  if(punkte.Count==0){
   bool gefunden=false;
   for(int ring=1;ring<=24&&!gefunden;ring++){
    float r=ring*.45f;
    for(int k=0;k<16;k++){
     float w=l.streu+k*PI/8f;Vector2 q=l.heim+new Vector2(Cos(w),Sin(w))*r;
     if(!WasserFrei(q,.06f))continue;
     punkte.Add(new Vector3(q.x,Wasserreise.Stand(f.g,q)+.36f,-q.y));maps.Add(q);gefunden=true;break;
    }
   }
  }
  if(punkte.Count==0){punkte.Add(new Vector3(l.heim.x,pegel+.40f,-l.heim.y));maps.Add(l.heim);}
  l.flugPunkte=punkte.ToArray();l.flugMap=maps.ToArray();
 }

 void BaueLibellen(){
  var plaetze=LibellenPlaetze();
  for(int i=0;i<plaetze.Count;i++){
   var s=plaetze[i];int morph=Zufall(s.ix,s.iz,41)<.5f?0:1;
   var o=new GameObject("Kleinlibelle · "+(morph==0?"Blauform":"Grünform"));
   o.layer=28;o.transform.SetParent(wurzel,false);o.transform.localScale=Vector3.one*LibellenSkala;
   o.AddComponent<MeshFilter>().sharedMesh=libellenKoerperMesh;
   var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterials=morph==0?libellenStoffeBlau:libellenStoffeGruen;KeinSchatten(mr);
   var l=new Libelle{obj=o,sitz=s,heim=s.q,licht=Clamp01(s.licht),pegel=Wasserreise.Stand(f.g,s.q),streu=Zufall(s.ix,s.iz,17)*2*PI,
      fluegelPhase=Zufall(s.ix,s.iz,19)*2*PI,rng=unchecked((uint)(s.ix*7919+s.iz*104729+i*97+12345))|1u};
   l.fluegel[0]=FluegelTeil("Vorderflügel links",fluegelVorneL,o.transform);
   l.fluegel[1]=FluegelTeil("Vorderflügel rechts",fluegelVorneR,o.transform);
   l.fluegel[2]=FluegelTeil("Hinterflügel links",fluegelHintenL,o.transform);
   l.fluegel[3]=FluegelTeil("Hinterflügel rechts",fluegelHintenR,o.transform);
   l.fluegel[0].localPosition=new Vector3(-.0019f,.0020f,.0088f);
   l.fluegel[1].localPosition=new Vector3(.0019f,.0020f,.0088f);
   l.fluegel[2].localPosition=new Vector3(-.0019f,.0018f,.0068f);
   l.fluegel[3].localPosition=new Vector3(.0019f,.0018f,.0068f);
   s.pflanzWasser=Bodenwetter.AbflussAmOrt(f.g.Szene(s.q));
   BaueFlugpunkte(l);
   SitzPosition(l,out l.pos,out l.dreh);
   l.ziel=l.pos;l.modus=LSitz;l.amHalm=true;l.zielArt=1;l.modusZeit=1.2f+Zufall(s.ix,s.iz,23)*2.6f;
   o.transform.SetPositionAndRotation(l.pos,l.dreh);
   libellen.Add(l);
  }
 }

 bool WasserOK(Vector2 p){
  return Wasserreise.Rand(p)>.20f&&Wasserreise.Tiefe(f.g,p)>.05f&&f.g.Frei(p,.06f,f.Offen,true);
 }
 float RevierRadius(Vector2 q){
  float r=0f;
  for(float rad=.12f;rad<=1.45f;rad+=.12f){
   bool ok=true;
   for(int k=0;k<12;k++){
    float a=k*PI/6f;Vector2 p=q+new Vector2(Cos(a),Sin(a))*rad;
    if(!WasserOK(p)){ok=false;break;}
   }
   if(!ok)break;r=rad;
  }
  return r;
 }
 List<LaeuferPlatz> LaeuferPlaetze(){
  var ergebnis=new List<LaeuferPlatz>();var pflanzen=new List<Vector2>();
  if(ufer.Standorte!=null)for(int i=0;i<ufer.Standorte.Count;i++){
   var st=ufer.Standorte[i];if(st.Art==0||st.Art==1)pflanzen.Add(st.Ort);
  }
  var kandidaten=new List<LaeuferPlatz>();
  for(int iz=0;iz<44;iz++)for(int ix=0;ix<44;ix++){
   float x=58f+ix*.8f,z=47f+iz*.8f;var q=new Vector2(x,z);
   if(Wasserreise.Rand(q)<.35f)continue;
   float tiefe=Wasserreise.Tiefe(f.g,q);
   if(tiefe<.06f||tiefe>.72f)continue;
   if(!f.g.Frei(q,.07f,f.Offen,true))continue;
   float next=99f,dicht=0f;
   for(int k=0;k<pflanzen.Count;k++){
    float d=Vector2.Distance(pflanzen[k],q);if(d<next)next=d;if(d<2f)dicht+=1f-d/2f;
   }
   if(next<.22f)continue;
   float schutz=Clamp01(dicht*.85f);
   var v=f.Biotop.Ort(q);float licht=Clamp01(v.Licht);
   float strom=f.Wasser.StromAmOrt(q).magnitude;float stromGunst=1f-Clamp01(strom/.8f);
   float tiefeGunst=1f-Clamp01(Abs(tiefe-.28f)/.5f);
   float score=.30f*schutz+.20f*licht+.18f*tiefeGunst+.10f*stromGunst+.07f*(1f-Clamp01(v.Fels))+.15f*Zufall(ix,iz,5);
   kandidaten.Add(new LaeuferPlatz{heim=q,licht=licht,pegel=Wasserreise.Stand(f.g,q),schutz=q,score=score,ix=ix,iz=iz});
  }
  kandidaten.Sort((a,b)=>{int c=b.score.CompareTo(a.score);if(c!=0)return c;int d=a.ix.CompareTo(b.ix);return d!=0?d:a.iz.CompareTo(b.iz);});
  var gewaehlt=new List<LaeuferPlatz>();
  for(int pass=0;pass<2&&gewaehlt.Count<MaxLaeufer;pass++){
   float minAb=pass==0?.48f:.26f;
   for(int i=0;i<kandidaten.Count&&gewaehlt.Count<MaxLaeufer;i++){
    var k=kandidaten[i];if(gewaehlt.Contains(k))continue;
    bool ok=true;
    for(int j=0;j<gewaehlt.Count;j++)if((gewaehlt[j].heim-k.heim).sqrMagnitude<minAb*minAb){ok=false;break;}
    if(!ok)continue;
    float r=RevierRadius(k.heim);
    if(r<.24f)continue;
    k.revier=r;
    if(pflanzen.Count==0)k.schutz=k.heim;
    else{
     float best=-1f;Vector2 bestP=k.heim;
     for(int s=-1;s<8;s++){
      Vector2 p=s<0?k.heim:k.heim+new Vector2(Cos(s*PI/4f),Sin(s*PI/4f))*r*(s%2==0?.85f:.58f);
      float dicht=0f;
      for(int q=0;q<pflanzen.Count;q++){float d=Vector2.Distance(pflanzen[q],p);if(d<1.35f)dicht+=1f-d/1.35f;}
      float wert=dicht+(s<0?.12f:0f);
      if(wert>best){best=wert;bestP=p;}
     }
     k.schutz=bestP;
    }
    gewaehlt.Add(k);
   }
  }
  for(int i=0;i<gewaehlt.Count;i++)ergebnis.Add(gewaehlt[i]);
  return ergebnis;
 }

 void SetzeLaeufer(Laeufer l,float bob){
  l.obj.transform.position=new Vector3(l.ort.x,l.pegel+bob,-l.ort.y);
  l.obj.transform.rotation=Quaternion.Euler(0f,l.winkel*Rad2Deg,0f);
  if(l.beinL!=null)l.beinL.localRotation=Quaternion.Euler(0f,-l.beinWinkel,0f);
  if(l.beinR!=null)l.beinR.localRotation=Quaternion.Euler(0f,l.beinWinkel,0f);
 }
 void BaueLaeufer(){
  var orte=LaeuferPlaetze();
  for(int i=0;i<orte.Count;i++){
   var p=orte[i];var o=new GameObject("Wasserläufer");o.layer=28;o.transform.SetParent(wurzel,false);
   o.AddComponent<MeshFilter>().sharedMesh=laeuferKoerperMesh;
   var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterials=laeuferStoffe;KeinSchatten(mr);
   int sx=(int)Round(p.heim.x*10f),sz=(int)Round(p.heim.y*10f);
   var l=new Laeufer{obj=o,heim=p.heim,ort=p.heim,ziel=p.heim,schutz=p.schutz,revier=p.revier,pegel=p.pegel,licht=p.licht,
      streu=Zufall(sx,sz,71)*2*PI,phase=Zufall(sx,sz,72)*2*PI,winkel=Zufall(sx,sz,73)*2*PI,beinWinkel=-18f,
      stossTakt=.15f+Zufall(sx,sz,74)*.6f,zielZeit=.15f+Zufall(sx,sz,75)*.85f,
      rng=unchecked((uint)(sx*7919+sz*104729+i*131+54321))|1u};
   l.beinL=Beingruppe("Beine links",laeuferBeineL,o.transform);
   l.beinR=Beingruppe("Beine rechts",laeuferBeineR,o.transform);
   laeufer.Add(l);SetzeLaeufer(l,0f);
  }
 }

 void BaueWellen(){
  for(int i=0;i<WellenPool;i++){
   var o=new GameObject("Ringwelle");o.layer=28;o.transform.SetParent(wurzel,false);
   o.AddComponent<MeshFilter>().sharedMesh=ringMesh;
   var r=o.AddComponent<MeshRenderer>();r.sharedMaterials=wellenStoffe;KeinSchatten(r);r.enabled=false;
   o.SetActive(false);
   wellen[i]=new Welle{obj=o,rend=r,block=new MaterialPropertyBlock()};
  }
 }

 void SitzPosition(Libelle l,out Vector3 pos,out Quaternion dreh){
  var s=l.sitz;Vector4 wasser=s.pflanzWasser;
  Vector2 strom=new Vector2(wasser.y,-wasser.z);
  float druck=Clamp(strom.magnitude*8f+Max(0f,wasser.x)*.04f,0f,18f);
  float schwenk=Sin(zeit*1.2f+s.phasePflanze)*2.2f+druck;
  float yaw=strom.sqrMagnitude>.0001f?Atan2(strom.x,strom.y)*Rad2Deg:s.phasePflanze*Rad2Deg;
  Quaternion pflanzDreh=Quaternion.Euler(schwenk,yaw,schwenk*.6f);
  Vector3 basis=new Vector3(s.q.x,s.basisY,-s.q.y);
  pos=basis+wurzel.rotation*(pflanzDreh*s.lokalVersatz);
  dreh=wurzel.rotation*pflanzDreh*s.haltung;
 }

 void UmweltAktualisieren(){
  Vector4 wl=Hain.Wetterlage;
  regen=Clamp01(wl.x);schnee=Clamp01(wl.y);sonne=Clamp01(Hain.WetterSonne);
  tag=TalfaunaTal.Tagphase(f);
  tagLicht=SmoothStep(0f,.10f,tag)*(1f-SmoothStep(.54f,.68f,tag));
  hell=tagLicht*Lerp(.72f,1f,sonne);
  regenStark=Max(regen,schnee)>.22f;
  for(int i=0;i<libellen.Count;i++){
   var l=libellen[i];
   l.sitz.pflanzWasser=Bodenwetter.AbflussAmOrt(f.g.Szene(l.sitz.q));
   l.stromStark=StromStark(l.heim);
  }
  for(int i=0;i<laeufer.Count;i++){
   var l=laeufer[i];
   l.stromStark=StromStark(l.heim)||StromStark(l.schutz);
  }
 }
 bool StromStark(Vector2 q){
  var s=f.Wasser.StromAmOrt(q);
  return float.IsFinite(s.x)&&float.IsFinite(s.y)&&s.sqrMagnitude>.3025f;
 }

 void WaehleAusweichziel(Libelle l,Vector2 spieler){
  int n=l.flugPunkte.Length;if(n==0){l.ziel=new Vector3(l.heim.x,l.pegel+.4f,-l.heim.y);l.zielArt=2;return;}
  int best=0;float bd=-1f;
  for(int i=0;i<n;i++){
   float d=(l.flugMap[i]-spieler).sqrMagnitude;
   if(d>bd){bd=d;best=i;}
  }
  l.ziel=l.flugPunkte[best];l.zielArt=2;
 }
 void StarteAusweichen(Libelle l,Vector2 spieler,Vector3 sitzPos,Quaternion sitzDreh){
  if(l.modus==LSitz)Fluege++;
  WaehleAusweichziel(l,spieler);
  l.modus=LAusweichen;l.amHalm=false;l.heimFern=true;l.alarmAbkling=1.1f;l.modusZeit=0f;
  FluchtReaktionen++;
 }
 void StarteFlug(Libelle l){
  int n=l.flugPunkte.Length;if(n==0)return;
  int idx=(int)(Weiter(ref l.rng)*n);if(idx>=n)idx=n-1;
  if(n>1&&idx==l.letzterPunkt)idx=(idx+1)%n;
  l.letzterPunkt=idx;l.ziel=l.flugPunkte[idx];l.zielArt=0;l.modus=LFlug;l.modusZeit=0f;l.amHalm=false;l.heimFern=true;Fluege++;
 }
 bool FlugSchritt(Libelle l,float dt,Vector3 ziel,float tempo){
  Vector3 d=ziel-l.pos;float dist=d.magnitude;float schritt=tempo*dt;
  if(dist<=Max(schritt,.025f)){l.pos=ziel;return true;}
  Vector3 dir=d/dist;l.pos+=dir*schritt;
  Quaternion q=Quaternion.LookRotation(dir,Vector3.up);
  l.dreh=Quaternion.Slerp(l.dreh,q,1f-Exp(-dt*11f));
  return false;
 }
 void AnimiereFluegel(Libelle l){
  float a=l.flugAnteil,ph=l.fluegelPhase;
  for(int i=0;i<4;i++){
   bool rechts=(i==1||i==3),vorn=(i<2);
   float restY=76f,restZ=-16f;
   float flugY=vorn?12f:18f;
   float flugZ=(vorn?9f:7f)+(vorn?52f:46f)*Sin(ph+(vorn?0f:-.85f));
   float y=rechts?Lerp(restY,flugY,a):-Lerp(restY,flugY,a);
   float z=rechts?Lerp(restZ,flugZ,a):-Lerp(restZ,flugZ,a);
   if(l.fluegel[i]!=null)l.fluegel[i].localRotation=Quaternion.Euler(0f,y,z);
  }
 }

 void TickLibelle(Libelle l,float dt,Vector2 spieler,float spielerTempo){
  Vector3 sitzPos;Quaternion sitzDreh;SitzPosition(l,out sitzPos,out sitzDreh);
  l.alarmAbkling=Max(0f,l.alarmAbkling-dt);
  bool sturm=regenStark||l.stromStark;
  if(l.stromStark&&!l.warStrom)StromReaktionen++;
  if(regenStark&&!l.warRegen)RegenReaktionen++;
  if(sturm&&!l.warSturm)SturmReaktionen++;
  l.warStrom=l.stromStark;l.warRegen=regenStark;l.warSturm=sturm;
  float alarm=2.35f+Clamp(spielerTempo*.28f,0f,.85f);
  Vector2 ort=l.Ort;float d2=(spieler-ort).sqrMagnitude;
  bool nah=d2<alarm*alarm;
  float heimFreiAbstand=alarm+.6f;
  bool heimFrei=(spieler-l.heim).sqrMagnitude>heimFreiAbstand*heimFreiAbstand;
  bool aktiv=hell*Lerp(.60f,1f,Clamp01(l.licht))>.24f;
  bool ruhe=!aktiv||sturm;
  if(nah&&l.modus!=LAusweichen&&l.alarmAbkling<=0f)StarteAusweichen(l,spieler,sitzPos,sitzDreh);
  switch(l.modus){
   case LSitz:
    l.pos=sitzPos;l.dreh=sitzDreh;l.amHalm=true;
    if(!ruhe){l.modusZeit-=dt;if(l.modusZeit<=0f)StarteFlug(l);}
    else if(l.modusZeit<1.2f)l.modusZeit=1.2f;
    break;
   case LFlug:
    l.amHalm=false;
    if(ruhe&&l.zielArt==0){l.ziel=sitzPos;l.zielArt=1;}
    {
     float tempo=l.zielArt==2?1.18f:(l.zielArt==1?.74f:.62f);
     if(FlugSchritt(l,dt,l.ziel,tempo)){
      if(l.zielArt==1){
       l.modus=LSitz;l.amHalm=true;l.pos=sitzPos;l.dreh=sitzDreh;l.ziel=sitzPos;l.zielArt=1;
       l.modusZeit=Lerp(3.6f,8.2f,Weiter(ref l.rng));
       if(l.heimFern){Wiederkehr++;l.heimFern=false;}
      }else{
       l.modus=LSchwebe;l.modusZeit=.55f+1.15f*Weiter(ref l.rng);l.heimFern=true;
      }
     }
    }
    break;
   case LSchwebe:
    l.amHalm=false;
    if(ruhe){l.ziel=sitzPos;l.zielArt=1;l.modus=LFlug;break;}
    l.modusZeit-=dt;
    {
     Vector3 schwebe=l.ziel+new Vector3(Sin(zeit*2.7f+l.streu)*.045f,Sin(zeit*4.3f+l.streu*2f)*.025f,Cos(zeit*2.3f+l.streu)*.045f);
     l.pos=Vector3.Lerp(l.pos,schwebe,1f-Exp(-dt*6.5f));
     Vector3 blick=sitzPos-l.pos;blick.y*=.35f;
     if(blick.sqrMagnitude>.0001f)l.dreh=Quaternion.Slerp(l.dreh,Quaternion.LookRotation(blick.normalized,Vector3.up),1f-Exp(-dt*5f));
    }
    if(l.modusZeit<=0f){l.ziel=sitzPos;l.zielArt=1;l.modus=LFlug;}
    break;
   case LAusweichen:
    l.amHalm=false;
    if(heimFrei){l.ziel=sitzPos;l.zielArt=1;l.modus=LFlug;l.alarmAbkling=.35f;break;}
    if(l.zielArt!=2)WaehleAusweichziel(l,spieler);
    if((l.ziel-l.pos).sqrMagnitude>.0036f){
     FlugSchritt(l,dt,l.ziel,1.18f);
    }else{
     Vector3 schwebe=l.ziel+new Vector3(Sin(zeit*3.1f+l.streu)*.05f,Sin(zeit*4.7f+l.streu*2f)*.03f,Cos(zeit*2.7f+l.streu)*.05f);
     l.pos=Vector3.Lerp(l.pos,schwebe,1f-Exp(-dt*7f));
     Vector2 weg=l.heim-spieler;Vector3 blick=new Vector3(weg.x,.15f,-weg.y);
     if(blick.sqrMagnitude>.0001f)l.dreh=Quaternion.Slerp(l.dreh,Quaternion.LookRotation(blick.normalized,Vector3.up),1f-Exp(-dt*8f));
     if(d2<1.1f*1.1f&&l.alarmAbkling<=0f){WaehleAusweichziel(l,spieler);l.alarmAbkling=.5f;}
    }
    break;
  }
  l.flugAnteil=MoveTowards(l.flugAnteil,l.amHalm?0f:1f,dt*5.5f);
  if(l.flugAnteil>.001f)l.fluegelPhase+=dt*2*PI*Lerp(9.5f,11.5f,l.flugAnteil);
  if(l.fluegelPhase>2*PI)l.fluegelPhase-=2*PI*Floor(l.fluegelPhase/(2*PI));
  AnimiereFluegel(l);
  if(l.obj!=null)l.obj.transform.SetPositionAndRotation(l.pos,l.dreh);
 }

 void WelleAus(Vector2 q,float pegel,float r0,float r1,float leben,float staerke){
  wellenZeiger=(wellenZeiger+1)%wellen.Length;var w=wellen[wellenZeiger];if(w==null||w.obj==null)return;
  w.aktiv=true;w.alter=0f;w.leben=leben;w.r0=r0;w.r1=r1;w.staerke=staerke;
  w.mitte=new Vector3(q.x,pegel+.004f,-q.y);
  w.obj.transform.SetPositionAndRotation(w.mitte,Quaternion.identity);
  w.obj.transform.localScale=new Vector3(Mathf.Max(.001f,r0),1f,Mathf.Max(.001f,r0));
  w.obj.SetActive(true);w.rend.enabled=true;
  w.block.SetColor(FarbID,new Color(.84f,.92f,.9f,staerke));w.rend.SetPropertyBlock(w.block);
  Ringwellen++;
 }
 void WelleStarten(Laeufer l,bool startle){
  if(startle){
   WelleAus(l.ort,l.pegel,.03f,.40f,.62f,.95f);
   WelleAus(l.ort,l.pegel,.07f,.28f,.50f,.72f);
  }else WelleAus(l.ort,l.pegel,.03f,.24f,.55f,.62f);
 }
 void AktualisiereWellen(float dt){
  for(int i=0;i<wellen.Length;i++){
   var w=wellen[i];if(w==null||!w.aktiv||w.obj==null)continue;
   w.alter+=dt;
   if(w.alter>=w.leben){w.aktiv=false;w.obj.SetActive(false);continue;}
   float u=w.alter/w.leben;
   float r=Lerp(w.r0,w.r1,1f-(1f-u)*(1f-u));
   w.obj.transform.localScale=new Vector3(Mathf.Max(.001f,r),1f,Mathf.Max(.001f,r));
   w.block.SetColor(FarbID,new Color(.84f,.92f,.9f,w.staerke*(1f-u)*(1f-u)));
   w.rend.SetPropertyBlock(w.block);
  }
 }

 void TickLaeufer(Laeufer l,float dt,Vector2 spieler,float spielerTempo){
  l.alarmAbkling=Max(0f,l.alarmAbkling-dt);
  l.stossTakt-=dt;
  bool sturm=regenStark||l.stromStark;
  if(l.stromStark&&!l.warStrom)StromReaktionen++;
  if(regenStark&&!l.warRegen)RegenReaktionen++;
  if(sturm&&!l.warSturm)SturmReaktionen++;
  l.warStrom=l.stromStark;l.warRegen=regenStark;l.warSturm=sturm;
  float alarm=2.0f+Clamp(spielerTempo*.24f,0f,.9f);
  float d2=(spieler-l.ort).sqrMagnitude;
  bool nah=d2<alarm*alarm;
  float heimFreiAbstand=alarm+.5f;
  bool spielerFar=(spieler-l.heim).sqrMagnitude>heimFreiAbstand*heimFreiAbstand;
  bool willSchutz=sturm&&(l.schutz-l.heim).sqrMagnitude>.0025f;
  if(nah){
   if(l.modus!=WFlucht){
    l.modus=WFlucht;l.heimFern=true;l.alarmAbkling=1.1f;FluchtReaktionen++;
    l.stossZeit=0f;l.stossTakt=0f;l.gleitTempo=0f;WelleStarten(l,true);
   }
  }else if(l.modus==WFlucht){
   if(spielerFar){l.modus=WHeim;l.stossTakt=Min(l.stossTakt,.12f);}
  }else if(willSchutz){
   if(l.modus!=WSchutz){l.modus=WSchutz;l.heimFern=true;l.stossTakt=Min(l.stossTakt,.15f);}
  }else if(l.modus==WSchutz||l.modus==WHeim){
   if(l.modus!=WHeim)l.stossTakt=Min(l.stossTakt,.12f);
   l.modus=WHeim;
  }
  Vector2 ziel=l.ort;float maxTempo=.30f;
  if(l.modus==WFlucht){
   float best=-1f;Vector2 bestP=l.heim;
   for(int k=0;k<8;k++){
    float a=k*PI/4f;Vector2 p=l.heim+new Vector2(Cos(a),Sin(a))*(l.revier*.98f);
    float d=(p-spieler).sqrMagnitude;if(d>best){best=d;bestP=p;}
   }
   ziel=bestP;maxTempo=.92f;
  }else if(l.modus==WSchutz){ziel=l.schutz;maxTempo=.46f;}
  else if(l.modus==WHeim){ziel=l.heim;maxTempo=.52f;}
  else{
   l.zielZeit-=dt;
   Vector2 zuZiel=l.ziel-l.ort;
   if(l.zielZeit<=0f||zuZiel.sqrMagnitude<.04f){
    float w=l.streu+Weiter(ref l.rng)*2*PI;float r=l.revier*(.25f+.55f*Weiter(ref l.rng));
    l.ziel=l.heim+new Vector2(Cos(w),Sin(w))*r;l.zielZeit=1.8f+Weiter(ref l.rng)*3.2f;
   }
   ziel=l.ziel;maxTempo=.30f;
  }
  float aktiv=Clamp01(.25f+.75f*hell*Lerp(.5f,1f,Clamp01(l.licht)));
  if(l.modus==WNormal)maxTempo*=Lerp(.45f,1f,aktiv);
  Vector2 diff=ziel-l.ort;float dist=diff.magnitude;
  bool erreicht=false;
  if(l.modus==WHeim&&dist<.11f){
   l.ort=l.heim;l.modus=WNormal;l.ziel=l.heim;l.zielZeit=.5f+Weiter(ref l.rng)*1.5f;
   l.gleitTempo=0f;l.stossZeit=0f;l.stossTakt=.25f+Weiter(ref l.rng)*.4f;
   if(l.heimFern){Wiederkehr++;l.heimFern=false;}
   erreicht=true;
  }else if(l.modus==WSchutz&&dist<.08f){
   l.ort=Vector2.Lerp(l.ort,l.schutz,1f-Exp(-dt*6f));erreicht=true;
  }else if(l.modus==WNormal&&dist<.06f){erreicht=true;}
  if(!erreicht&&dist>.05f){
   if(l.stossZeit>0f){
    l.stossZeit-=dt;
    float u=Clamp01(1f-l.stossZeit/l.stossDauer);
    float tempoKurve=.55f+.45f*Sin(PI*u);
    l.ort+=l.stossRichtung*(l.stossTempo*tempoKurve*dt);
    if(l.stossZeit<=0f){
     l.stossZeit=0f;l.gleitTempo=l.stossTempo*.28f;l.gleitRichtung=l.stossRichtung;
     float p=l.modus==WFlucht?.12f+Weiter(ref l.rng)*.16f:
        (l.modus==WHeim||l.modus==WSchutz?.12f+Weiter(ref l.rng)*.13f:
        (.55f+Weiter(ref l.rng)*.85f)/Lerp(.5f,1f,aktiv));
     l.stossTakt=p;
    }
   }else{
    if(l.gleitTempo>.001f){
     l.ort+=l.gleitRichtung*(l.gleitTempo*dt);
     l.gleitTempo=Max(0f,l.gleitTempo-dt*(.75f+l.gleitTempo*1.4f));
    }
    if(l.stossTakt<=0f&&l.gleitTempo<.05f){
     Vector2 dir=ziel-l.ort;float dl=dir.magnitude;
     if(dl>.04f){
      dir/=dl;l.stossRichtung=dir;l.stossDauer=.20f+.10f*Weiter(ref l.rng);
      l.stossTempo=maxTempo*(.82f+.36f*Weiter(ref l.rng));
      if(l.modus==WFlucht){l.stossDauer=.24f;l.stossTempo=Max(l.stossTempo,.9f);}
      l.stossZeit=l.stossDauer;l.gleitTempo=0f;l.stossTakt=0f;
      WelleStarten(l,false);
     }
    }
   }
  }
  Vector2 heimDiff=l.ort-l.heim;float hd=heimDiff.magnitude;
  if(hd>l.revier)l.ort=l.heim+heimDiff*(l.revier/hd);
  Vector2 wunsch=Vector2.zero;
  if(l.stossZeit>0f)wunsch=l.stossRichtung;
  else if(l.gleitTempo>.02f&&l.gleitRichtung.sqrMagnitude>.01f)wunsch=l.gleitRichtung;
  else if(l.modus==WSchutz)wunsch=l.schutz-l.ort;
  else if(l.modus!=WFlucht)wunsch=ziel-l.ort;
  if(wunsch.sqrMagnitude>.0004f){
   float zielWinkel=Atan2(wunsch.x,wunsch.y);
   float deltaWinkel=Fahrt.Abstand(l.winkel,zielWinkel);
   l.winkel+=Clamp(deltaWinkel,-dt*7f,dt*7f);
  }
  float zielBein=l.stossZeit>0f?Lerp(-22f,28f,1f-l.stossZeit/l.stossDauer):-18f;
  l.beinWinkel=MoveTowards(l.beinWinkel,zielBein,dt*(l.stossZeit>0f?230f:70f));
  float bob=Sin(zeit*2.1f+l.phase)*.0011f-(l.stossZeit>0f?Sin(PI*(1f-l.stossZeit/l.stossDauer))*.0014f:0f);
  if(l.obj!=null){
   l.obj.transform.position=new Vector3(l.ort.x,l.pegel+bob,-l.ort.y);
   l.obj.transform.rotation=Quaternion.Euler(0f,l.winkel*Rad2Deg,0f);
   if(l.beinL!=null)l.beinL.localRotation=Quaternion.Euler(0f,-l.beinWinkel,0f);
   if(l.beinR!=null)l.beinR.localRotation=Quaternion.Euler(0f,l.beinWinkel,0f);
  }
 }

 public void Tick(float dt,Camera cam=null){
  if(beendet||wurzelObjekt==null||f==null||f.g==null||f.k==null||f.k.frau==null||!(dt>0f)||!float.IsFinite(dt))return;
  dt=Min(dt,.1f);zeit+=dt;
  umweltAlter-=dt;
  if(!umweltBereit||umweltAlter<=0f){UmweltAktualisieren();umweltAlter=.16f;}
  Vector2 spieler=f.p.ort;float tempo=0f;
  if(spielerBekannt){
   tempo=(spieler-letzterSpieler).magnitude/dt;
   if(!float.IsFinite(tempo)||tempo>12f)tempo=0f;
  }
  letzterSpieler=spieler;spielerBekannt=true;
  bool mitKamera=cam!=null;Vector3 auge=mitKamera?cam.transform.position:default;
  for(int i=0;i<libellen.Count;i++){
   var l=libellen[i];TickLibelle(l,dt,spieler,tempo);
   if(l.obj!=null){
    bool sicht=!mitKamera||(l.pos-auge).sqrMagnitude<SichtWeite*SichtWeite;
    if(l.obj.activeSelf!=sicht)l.obj.SetActive(sicht);
   }
  }
  for(int i=0;i<laeufer.Count;i++){
   var l=laeufer[i];TickLaeufer(l,dt,spieler,tempo);
   if(l.obj!=null){
    Vector3 wp=l.obj.transform.position;
    bool sicht=!mitKamera||(wp-auge).sqrMagnitude<SichtWeite*SichtWeite;
    if(l.obj.activeSelf!=sicht)l.obj.SetActive(sicht);
   }
  }
  AktualisiereWellen(dt);
 }

 public Vector2 LibellenOrt(int i)=>i>=0&&i<libellen.Count?new Vector2(libellen[i].pos.x,-libellen[i].pos.z):default;
 public Vector3 LibellenPosition(int i)=>i>=0&&i<libellen.Count?libellen[i].pos:default;
 public Vector2 LibellenHeim(int i)=>i>=0&&i<libellen.Count?libellen[i].heim:default;
 public bool LibellenSichtbar(int i)=>i>=0&&i<libellen.Count&&libellen[i].obj!=null&&libellen[i].obj.activeSelf;
 public bool LibelleAmHalm(int i)=>i>=0&&i<libellen.Count&&libellen[i].amHalm;
 public int LibellenModus(int i)=>i>=0&&i<libellen.Count?libellen[i].modus:-1;
 public float LibellenFluegel(int i)=>i>=0&&i<libellen.Count?libellen[i].fluegelPhase:0f;
 public Vector2 WasserlaeuferOrt(int i)=>i>=0&&i<laeufer.Count?laeufer[i].ort:default;
 public Vector2 WasserlaeuferHeim(int i)=>i>=0&&i<laeufer.Count?laeufer[i].heim:default;
 public Vector2 WasserlaeuferSchutz(int i)=>i>=0&&i<laeufer.Count?laeufer[i].schutz:default;
 public Vector3 WasserlaeuferPosition(int i)=>i>=0&&i<laeufer.Count&&laeufer[i].obj!=null?laeufer[i].obj.transform.position:default;
 public bool WasserlaeuferSichtbar(int i)=>i>=0&&i<laeufer.Count&&laeufer[i].obj!=null&&laeufer[i].obj.activeSelf;
 public int WasserlaeuferModus(int i)=>i>=0&&i<laeufer.Count?laeufer[i].modus:-1;
 public bool WasserlaeuferStoesst(int i)=>i>=0&&i<laeufer.Count&&laeufer[i].stossZeit>0f;
 public float WasserlaeuferBeinWinkel(int i)=>i>=0&&i<laeufer.Count?laeufer[i].beinWinkel:0f;
 public float WasserlaeuferRevier(int i)=>i>=0&&i<laeufer.Count?laeufer[i].revier:0f;
 public string Zahlenprobe(){
  return "Kleinlibellen "+Libellen+" · Wasserläufer "+Wasserlaeufer+" · Flüge "+Fluege+" · Ausweichen "+FluchtReaktionen+
   " · Wiederkehr "+Wiederkehr+" · Strom "+StromReaktionen+" · Regen "+RegenReaktionen+" · Sturm "+SturmReaktionen+
   " · Ringwellen "+Ringwellen+"/"+WellenAktiv+" · Renderer "+RendererAnzahl+" · Dreiecke "+Dreiecke;
 }
 public void Dispose(){
  if(beendet)return;beendet=true;
  if(wurzelObjekt!=null)Daten.Entferne(wurzelObjekt);
  for(int i=0;i<meshe.Count;i++)Daten.Entferne(meshe[i]);
  meshe.Clear();
  for(int i=0;i<stoffe.Count;i++)Daten.Entferne(stoffe[i]);
  stoffe.Clear();
  libellen.Clear();laeufer.Clear();
  for(int i=0;i<wellen.Length;i++)wellen[i]=null;
  letzterSpieler=default;spielerBekannt=false;umweltBereit=false;
 }
}
}
