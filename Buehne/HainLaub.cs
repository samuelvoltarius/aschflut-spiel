using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Blattbewegung, Berührung, Feuchte und Trocknung des Hains.
// Bäume, fallendes Blatt und Bodenlaub teilen die Windrichtung aus _Talwind.
// Feuchte und Kontakt werden getrennt auf Beweglichkeit und Haftung angewendet.
public sealed partial class Hain {
 const int LaubMax=192,LaubTrailAnzahl=9,LaubKontakteAnzahl=6;
 static readonly MeshUpdateFlags LaubFlags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers;
 [StructLayout(LayoutKind.Sequential)]
 struct Laubecke { public Vector3 p; public Vector3 n; public Color32 c; public Vector2 uv; }
 struct Laubblatt {
  public bool aktiv,liegt;
  public byte art,sorte;
  public float groesse,feuchte,schnee,alter,lebensdauer,phase,winkel,hitze;
  public Vector3 p,v,achse,farbe,schub;
  public Quaternion q;
 }
 struct LaubTritt {public Vector3 ort,richtung;public float kraft;}
 static readonly Vector3[] LaubBlattPunkte={
  new Vector3(0f,0f,-.5f),new Vector3(-.46f,.03f,-.015f),new Vector3(0f,.06f,-.015f),
  new Vector3(.46f,.03f,-.015f),new Vector3(0f,0f,.5f)};
 static readonly Vector3[] LaubBlattNormalen={
  new Vector3(0f,1f,0f),new Vector3(-.3f,.95f,0f),new Vector3(0f,1f,0f),
  new Vector3(.3f,.95f,0f),new Vector3(0f,.98f,.2f)};
 static readonly Vector2[] LaubBlattUV={
  new Vector2(2.5f,0f),new Vector2(2f,.485f),new Vector2(2.5f,.485f),
  new Vector2(3f,.485f),new Vector2(2.5f,1f)};
 static readonly Vector3[] LaubSchneePunkte={
  new Vector3(0f,0f,-.5f),new Vector3(-.45f,0f,-.1f),new Vector3(0f,.12f,0f),
  new Vector3(.45f,0f,-.1f),new Vector3(0f,0f,.5f)};
 static readonly Vector3[] LaubSchneeNormalen={
  Vector3.up,new Vector3(-.25f,.96f,0f),Vector3.up,new Vector3(.25f,.96f,0f),new Vector3(0f,.97f,.2f)};
 static readonly Color[] LaubHerbst={
  new Color(.62f,.36f,.06f),new Color(.72f,.52f,.10f),new Color(.58f,.20f,.05f),
  new Color(.42f,.22f,.07f),new Color(.38f,.42f,.10f),new Color(.65f,.58f,.18f)};
 // Von Schauer gelesen; ändert den Wetterverlauf nicht.
 internal static Vector4 Wetterlage;
 internal static float WetterSonne;
 // Extra bodies are world-space, queued until the next positive simulation tick.
 public Func<Vector3,float> LaubHitze;
 struct LaubKoerper {public Vector3 ort,tempo;public float radius;}
 readonly List<LaubKoerper> laubExtra=new List<LaubKoerper>(8);
 readonly LaubTritt[] laubTritte=new LaubTritt[4];
 int laubTrittN;
 float laubTakt;bool laubTaktBekannt;
 public void LaubKontakt(Vector3 ort,Vector3 tempo,float radius){
  if(radius<=0||!float.IsFinite(radius)||laubExtra.Count>=8||!float.IsFinite(ort.x)||!float.IsFinite(ort.y)||!float.IsFinite(ort.z)||!float.IsFinite(tempo.x)||!float.IsFinite(tempo.y)||!float.IsFinite(tempo.z))return;
  laubExtra.Add(new LaubKoerper{ort=ort,tempo=Vector3.ClampMagnitude(tempo,15f),radius=Clamp(radius,.05f,6f)});
 }
 public int FalllaubAktiv{get{int n=0;foreach(var l in laub)if(l.aktiv)n++;return n;}}
 public int FalllaubFliegend{get{int n=0;foreach(var l in laub)if(l.aktiv&&!l.liegt&&l.art==0)n++;return n;}}
 public int FalllaubKandidaten=>laubKandidaten.Count;
 public int FalllaubImBild{get;private set;}
 public static float LaubFeuchteSchritt(float feuchte,float regen,float temperatur,float trocknung,float waerme,bool liegt,bool nadel,float dt){
  if(dt<=0)return Clamp01(feuchte);
  float nass=Clamp01(feuchte);
  if(regen>.01f)nass=Min(1f,nass+dt*Clamp01(regen)*(liegt?.32f:.85f));
  if(temperatur>0||waerme>.01f)nass=Max(0f,nass-dt*(Max(0,trocknung)+1.1f*Clamp01(waerme))*(nadel?1.12f:1f)*(liegt?.55f:1f));
  return nass;
 }
 public static float LaubFallTempo(float nass,float schnee,float eis)=>Max(.5f,Lerp(.88f,2.15f,Clamp01(nass))+.4f*Clamp01(schnee)+.3f*Clamp01(eis));
 readonly Laubblatt[] laub=new Laubblatt[LaubMax];
 readonly Laubecke[] laubEcken=new Laubecke[LaubMax*5];
 readonly Vector4[] laubTrail=new Vector4[LaubTrailAnzahl];
 readonly Baum[] laubKontaktBaum=new Baum[LaubKontakteAnzahl];
 readonly float[] laubKontaktKraft=new float[LaubKontakteAnzahl],laubKontaktAlter=new float[LaubKontakteAnzahl];
 readonly List<Baum> laubKandidaten=new List<Baum>(256);
 readonly Vector3[] laubTierOrt=new Vector3[8],laubTierVel=new Vector3[8];
 readonly float[] laubTierR=new float[8];
 readonly System.Random laubZufall=new System.Random(90417);
 Mesh laubNetz;
 Material laubStoff;
 GameObject laubObjekt;
 MeshRenderer laubRender;
 bool laubGestartet,laubHeldBekannt,laubTrailBekannt,laubVorgesaeht;
 float laubLetzteZeit,laubLetzteKandidaten,laubSpawnTakt,laubSchneelast,laubWindStaerke;
 float laubRegen,laubSchneeFall,laubTemperatur,laubLuftfeuchte,laubSonne,laubNassWetter,laubLetzterWinkel;
 Vector3 laubWind,laubLetzterHeld,laubLetzterFokus,laubTrailPunkt;
 int laubTrailIdx,laubTierN;
 static float LaubStrich(float x)=>Repeat(Sin(x*12.9898f)*43758.5453f,1f);
 float LaubWert()=>(float)laubZufall.NextDouble();
 static Color32 LaubBack(float r,float g,float b,byte alpha){
  // Hain quadriert die Rohfarbe und tintet das Netz am Ursprung mit (0.651,0.819,0.762).
  r=Sqrt(Clamp01(r/.651f));g=Sqrt(Clamp01(g/.819f));b=Sqrt(Clamp01(b/.762f));
  return new Color32((byte)RoundToInt(Clamp01(r)*255f),(byte)RoundToInt(Clamp01(g)*255f),(byte)RoundToInt(Clamp01(b)*255f),alpha);
 }
 void LaubAnlegen(){
  if(laubNetz!=null)return;
  laubNetz=new Mesh{name="Glockenbruch · Falllaub"};
  laubNetz.MarkDynamic();
  laubNetz.SetVertexBufferParams(LaubMax*5,
   new VertexAttributeDescriptor(VertexAttribute.Position),
   new VertexAttributeDescriptor(VertexAttribute.Normal),
   new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
   new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
  var idx=new ushort[LaubMax*12];
  for(int i=0;i<LaubMax;i++){
   int v=i*5,k=i*12;
   idx[k]=(ushort)v;idx[k+1]=(ushort)(v+1);idx[k+2]=(ushort)(v+2);
   idx[k+3]=(ushort)v;idx[k+4]=(ushort)(v+2);idx[k+5]=(ushort)(v+3);
   idx[k+6]=(ushort)(v+2);idx[k+7]=(ushort)(v+1);idx[k+8]=(ushort)(v+4);
   idx[k+9]=(ushort)(v+2);idx[k+10]=(ushort)(v+4);idx[k+11]=(ushort)(v+3);
  }
  laubNetz.SetIndexBufferParams(idx.Length,IndexFormat.UInt16);
  laubNetz.SetIndexBufferData(idx,0,0,idx.Length,MeshUpdateFlags.DontRecalculateBounds);
  laubNetz.SetSubMesh(0,new SubMeshDescriptor(0,0),MeshUpdateFlags.DontRecalculateBounds);
  laubStoff=new Material(Daten.Effekt("Hain")){name="Glockenbruch · Falllaub"};
  laubStoff.SetFloat("_Ferne",0f);laubStoff.SetFloat("_Rinde",0f);
  laubObjekt=Daten.Gruppe("Glockenbruch · Falllaub");laubObjekt.layer=27;
  laubObjekt.AddComponent<MeshFilter>().sharedMesh=laubNetz;
  laubRender=laubObjekt.AddComponent<MeshRenderer>();
  laubRender.sharedMaterial=laubStoff;
  laubRender.shadowCastingMode=ShadowCastingMode.Off;laubRender.receiveShadows=true;
  laubRender.lightProbeUsage=LightProbeUsage.Off;laubRender.reflectionProbeUsage=ReflectionProbeUsage.Off;
  laubObjekt.SetActive(false);
 }
 void LaubSpurNeu(){
  Array.Clear(laubTrail,0,laubTrail.Length);
  Array.Clear(kontakte,0,kontakte.Length);
  Array.Clear(laubKontaktBaum,0,laubKontaktBaum.Length);
  Array.Clear(laubKontaktKraft,0,laubKontaktKraft.Length);
  Array.Clear(laubKontaktAlter,0,laubKontaktAlter.Length);
  Array.Clear(spuren,0,spuren.Length);
  laubTrailIdx=0;laubTrailBekannt=false;
  laubTrittN=0;laubTaktBekannt=false;
 }
 void LaubNeu(){
  Array.Clear(laub,0,laub.Length);
  LaubSpurNeu();
  laubHeldBekannt=false;laubVorgesaeht=false;
  laubLetzteKandidaten=-1e6f;laubSpawnTakt=0f;laubSchneelast=0f;laubTierN=0;
  foreach(var alt in laubKandidaten)if(alt!=null)alt.beruehrt=false;
  laubKandidaten.Clear();
 }
 partial void Abbau(){
  Array.Clear(laub,0,laub.Length);
  LaubSpurNeu();
  laubKandidaten.Clear();laubExtra.Clear();LaubHitze=null;
  if(laubObjekt!=null){Daten.Entferne(laubObjekt);laubObjekt=null;}
  if(laubNetz!=null){Daten.Entferne(laubNetz);laubNetz=null;}
  if(laubStoff!=null){Daten.Entferne(laubStoff);laubStoff=null;}
  laubRender=null;laubGestartet=false;laubVorgesaeht=false;laubTierN=0;
  Shader.SetGlobalVectorArray("_Talspur",spuren);
  Shader.SetGlobalVectorArray("_Talast",kontakte);
  Wetterlage=Vector4.zero;WetterSonne=0f;
 }
 float LaubKontaktRadius(Baum b){
  float r=b.art.r*b.faktor+.46f;
  if(b.art.typ==2)r=Max(r,.62f*b.art.breite*b.faktor+.18f);
  else if(b.art.hoch*b.faktor<7.5f)r=Max(r,.38f*b.art.breite*b.faktor);
  return Min(r,3.2f);
 }
 void LaubKandidatenBauen(Vector3 fokus){
  var altListe=new List<Baum>(laubKandidaten);
  laubKandidaten.Clear();
  foreach(var feld in felder){
   if(feld==null||feld.gruppe==null)continue;
   float gr=28f+feld.reichweite;
   if(feld.grenzen.SqrDistance(fokus)>gr*gr)continue;
   foreach(var b in feld.gruppe){
    if(b==null||b.art==null||b.frei)continue;
    int typ=b.art.typ;if(typ!=1&&typ!=2)continue;
    if((b.p-fokus).sqrMagnitude>900f)continue;
    laubKandidaten.Add(b);
   }
  }
  foreach(var alt in altListe)if(alt!=null&&!laubKandidaten.Contains(alt))alt.beruehrt=false;
 }
 int LaubPlatz(){
  for(int i=0;i<LaubMax;i++)if(!laub[i].aktiv)return i;
  int bester=-1;float maxF=0f;
  for(int i=0;i<LaubMax;i++){
   if(!laub[i].liegt)continue;
   float f=laub[i].alter/Max(.1f,laub[i].lebensdauer);
   if(f>maxF){maxF=f;bester=i;}
  }
  return bester;
 }
 static Vector3 LaubFlach(Vector3 v){v.y=0f;return v;}
 // Nur der lokale Wind bestimmt die Windseite; die Kamera bleibt aus der Richtung heraus.
 Vector3 LaubWindSeite(){
  Vector3 w=LaubFlach(laubWind);
  return w.sqrMagnitude>.0001f?w.normalized:Vector3.zero;
 }
 // Kontaktseite aus Baum und Berührungsort; ohne eindeutige Seite Bewegung, lokaler Wind, feste Ersatzrichtung.
 Vector3 LaubKontaktSeite(Baum b,Vector3 kontakt,Vector3 bewegung){
  Vector3 d=LaubFlach(kontakt-b.p);
  if(d.sqrMagnitude>.0001f)return d.normalized;
  Vector3 m=LaubFlach(bewegung);
  if(m.sqrMagnitude>.0001f)return m.normalized;
  Vector3 w=LaubWindSeite();
  if(w!=Vector3.zero)return w;
  return Vector3.forward;
 }
 void LaubSpawne(Baum b,float t,Vector3 zusatz,bool vorlauf=false,bool sichtbar=false){LaubSpawneGerichtet(b,t,zusatz,vorlauf,0,default(Vector3));}
 void LaubSpawneGerichtet(Baum b,float t,Vector3 zusatz,bool vorlauf,int modus,Vector3 seite){
  int slot=LaubPlatz();if(slot<0)return;
  Laubblatt l=default;
  l.aktiv=true;l.art=0;l.liegt=false;
  int typ=b.art.typ;l.sorte=(byte)(typ==2?1:0);
  float groesse=(typ==2?.058f+.05f*LaubWert():.10f+.085f*LaubWert())*Clamp(b.faktor,.8f,1.25f);
  if(modus==1)groesse*=typ==2?1.26f:1.10f;
  l.groesse=groesse;
  l.phase=LaubWert()*6.2831853f;
  float rad=b.art.breite*b.faktor*(typ==2?.72f:.58f);
  float hoch=b.art.hoch*b.faktor;
  // Kontaktblätter lösen an der berührten Kronenseite; Windblätter an der Windseite. Nicht an der Kamera.
  Vector3 richtung=LaubFlach(seite);
  bool gerichtet=modus>0&&richtung.sqrMagnitude>.0001f;
  if(gerichtet)richtung.Normalize();
  float basisWinkel=gerichtet?Atan2(richtung.z,richtung.x):0f;
  float winkel,rr,hy;
  if(gerichtet){
   winkel=basisWinkel+(LaubWert()-.5f)*(modus==1?.78f:1.05f);
   rr=rad*(modus==1?.82f+.24f*LaubWert():.52f+.48f*LaubWert());
   hy=typ==2?(modus==1?.44f+.34f*LaubWert():.24f+.56f*LaubWert()):(modus==1?.34f+.50f*LaubWert():.30f+.58f*LaubWert());
  }else{
   winkel=LaubWert()*6.2831853f;rr=Sqrt(LaubWert())*rad;
   hy=typ==2?.16f+.62f*LaubWert():.30f+.60f*LaubWert();
  }
  Vector3 p=b.p+new Vector3(Cos(winkel)*rr,hoch*hy,Sin(winkel)*rr);
  float boden=f.g.Hoehe(new Vector2(p.x,-p.z));
  if(p.y<boden+.25f)p.y=boden+.25f+LaubWert()*(typ==2?.5f:1.2f);
  l.farbe=new Vector3(LaubHerbst[0].r,LaubHerbst[0].g,LaubHerbst[0].b);
  int farbIdx=laubZufall.Next(LaubHerbst.Length);
  Color basis=new Color(b.art.farbe.x,b.art.farbe.y,b.art.farbe.z);
  if(basis.maxColorComponent<.02f)basis=LaubHerbst[farbIdx];
  Color farbe=Color.Lerp(LaubHerbst[farbIdx],basis*1.25f,.32f);
  farbe*=.78f+.42f*LaubWert();
  l.farbe=new Vector3(farbe.r,farbe.g,farbe.b);
  l.feuchte=Clamp01(.10f+.76f*laubNassWetter+(LaubWert()-.5f)*.16f);
  if(typ==2)l.feuchte=Clamp01(l.feuchte*1.06f);
  l.schnee=Clamp01(laubSchneeFall*(LaubWert()*.7f));
  Vector3 radial=typ==2?new Vector3(Cos(winkel),0f,Sin(winkel))*((float)laubZufall.NextDouble()-.5f)*.35f:Vector3.zero;
  l.v=laubWind*(.18f+.15f*LaubWert())+zusatz*Lerp(.55f,.25f,l.feuchte)+radial+
    new Vector3((LaubWert()-.5f)*.5f,(LaubWert()-.3f)*.24f,(LaubWert()-.5f)*.5f)*(1f-.5f*l.feuchte);
  l.schub=Vector3.zero;
  if(modus==1){
   float mit=Lerp(1f,.42f,l.feuchte)*(typ==2?.80f:.56f);
   Vector3 stoss=(gerichtet?richtung:Vector3.zero)*mit+Vector3.up*Lerp(.42f,.16f,l.feuchte);
   l.v+=stoss;l.schub=stoss;
  }
  Vector3 achse=new Vector3(LaubWert()*2f-1f,LaubWert()*2f-1f,LaubWert()*2f-1f);
  l.achse=achse.sqrMagnitude<.01f?Vector3.up:achse.normalized;
  l.winkel=(1.8f+5.5f*LaubWert())*(1f-.5f*l.feuchte);
  l.q=Quaternion.Euler(LaubWert()*360f,LaubWert()*360f,LaubWert()*360f);
  l.alter=0f;l.lebensdauer=12f;
  if(vorlauf){
   float alter=LaubWert()*3.1f;
   l.alter=alter;
   float b2=f.g.Hoehe(new Vector2(p.x,-p.z));
   l.p=new Vector3(p.x,Max(b2+.3f,p.y-alter*1.05f),p.z);
  }else l.p=p;
  laub[slot]=l;
 }
 void LaubSchneeSpawne(Baum b,Vector3 zusatz){
  int slot=LaubPlatz();if(slot<0)return;
  Laubblatt l=default;
  l.aktiv=true;l.art=1;l.liegt=false;
  float winkel=LaubWert()*6.2831853f;
  float rad=b.art.breite*b.faktor*.55f*Sqrt(LaubWert());
  float hoch=b.art.hoch*b.faktor;
  Vector3 p=b.p+new Vector3(Cos(winkel)*rad,hoch*(.25f+.55f*LaubWert()),Sin(winkel)*rad);
  float boden=f.g.Hoehe(new Vector2(p.x,-p.z));
  if(p.y<boden+.3f)p.y=boden+.3f;
  l.p=p;l.groesse=.035f+.045f*LaubWert();
  l.feuchte=1f;l.schnee=1f;l.alter=0f;l.lebensdauer=3f;l.phase=LaubWert()*6.2831853f;
  Vector3 achse=new Vector3(LaubWert()*2f-1f,LaubWert()*2f-1f,LaubWert()*2f-1f);
  l.achse=achse.sqrMagnitude<.01f?Vector3.up:achse.normalized;
  l.winkel=5f+6f*LaubWert();
  l.q=Quaternion.Euler(LaubWert()*360f,LaubWert()*360f,LaubWert()*360f);
  l.v=laubWind*.16f+zusatz*.25f+new Vector3((LaubWert()-.5f)*.6f,-.2f-LaubWert()*.5f,(LaubWert()-.5f)*.6f);
  l.farbe=Vector3.one;
  laub[slot]=l;
 }
 void LaubStoss(Baum b,Vector3 zusatz,float t){LaubStossAus(b,zusatz,t,default(Vector3));}
 void LaubStossAus(Baum b,Vector3 zusatz,float t,Vector3 kontakt){
  int anzahl=1+(LaubZufall()<.62f?1:0)+(LaubZufall()<.28f?1:0);
  if(b.art.typ==2&&anzahl>2)anzahl=2;
  if(laubNassWetter>.72f&&LaubZufall()<.5f)anzahl=Max(1,anzahl-1);
  if(laubWindStaerke>2.6f&&LaubZufall()<.3f)anzahl++;
  Vector3 seite=LaubKontaktSeite(b,kontakt!=Vector3.zero?kontakt:b.p,zusatz);
  for(int k=0;k<anzahl;k++)LaubSpawneGerichtet(b,t,zusatz,false,1,seite);
  if(laubSchneelast>.06f){
   int ns=1+(LaubZufall()<.5f?1:0);
   for(int k=0;k<ns;k++)LaubSchneeSpawne(b,zusatz);
   laubSchneelast=Max(0f,laubSchneelast-.035f*ns);
  }
 }
 float LaubZufall()=>(float)laubZufall.NextDouble();
 void LaubTiereSammeln(Vector3 held){
  laubTierN=0;
  for(int si=0;si<3;si++)spuren[9+si]=default;
  foreach(var extra in laubExtra){
   if(laubTierN>=laubTierOrt.Length)break;
   laubTierOrt[laubTierN]=extra.ort;laubTierVel[laubTierN]=extra.tempo;laubTierR[laubTierN]=extra.radius;laubTierN++;
   if(laubTierN<=3){float r=extra.radius+.35f;spuren[8+laubTierN]=new Vector4(extra.ort.x,extra.ort.z,1f/(r*r),Clamp01(.25f+extra.tempo.magnitude*.18f));}
  }
  laubExtra.Clear();
  foreach(var m in f.k.gegner){
   if(m==null||m.hp<=0f||m.tot>0f)continue;
   Vector3 o=f.g.Szene(m.ort);
   if((o-held).sqrMagnitude>900f)continue;
   Vector3 v=Vector3.zero;
   if(m.bewegt){float sp=Clamp(m.tempo,.2f,8f)*.8f;v=new Vector3(Sin(m.winkel)*sp,0f,-Cos(m.winkel)*sp);}
   float rad=Max(.28f,m.r);
   if(laubTierN<8){laubTierOrt[laubTierN]=o;laubTierVel[laubTierN]=v;laubTierR[laubTierN]=rad;laubTierN++;}
   if(laubTierN>0&&laubTierN<=3){
    float st=v.sqrMagnitude>.01f?Clamp01(.25f+v.magnitude*.18f):.18f;
    spuren[9+laubTierN-1]=new Vector4(o.x,o.z,1f/((rad+.35f)*(rad+.35f)),st);
   }
  }
 }
 void LaubTrail(Vector3 held,float dt){
  for(int i=0;i<LaubTrailAnzahl;i++){
   var v=laubTrail[i];
   if(v.w>0f){v.w*=Exp(-dt*1.85f);if(v.w<.04f)v=default;laubTrail[i]=v;}
  }
  if(!laubTrailBekannt||(held-laubTrailPunkt).sqrMagnitude>.0729f){
   laubTrail[laubTrailIdx]=new Vector4(held.x,held.z,1f/(.58f*.58f),1f);
   laubTrailIdx=(laubTrailIdx+1)%LaubTrailAnzahl;laubTrailPunkt=held;laubTrailBekannt=true;
  }
  for(int i=0;i<LaubTrailAnzahl;i++)spuren[i]=laubTrail[i];
 }
 // Gleicher Gangtakt wie BodenwetterSpuren: nur echte Fußkontakte, kein Dauerruck.
 void LaubTritteSammeln(Vector3 alt,Vector3 neu,Vector3 vel){
  laubTrittN=0;
  float takt=f.p.schritt;
  if(!laubTaktBekannt){laubTaktBekannt=true;laubTakt=takt;return;}
  float vor=laubTakt;laubTakt=takt;
  if(!(takt>vor)||takt-vor>1.6f||!(f.p.tempo>.12f)||!f.p.unterwegs||vel.sqrMagnitude<.04f)return;
  bool langsam=f.p.langsam;
  float ab=langsam?13f/24:.4f,anfang=langsam?5f/36:7f/40;
  int erste=FloorToInt((vor-anfang)/ab)+1;
  int ende=FloorToInt((takt-anfang)/ab);
  Vector2 d=Fahrt.Richtung(f.p.winkel);
  Vector3 v=new Vector3(d.x,0f,-d.y);
  Vector3 q=new Vector3(-v.z,0f,v.x);
  float kraft=Clamp01(.38f+vel.magnitude*.11f);
  for(int k=erste;k<=ende&&laubTrittN<laubTritte.Length;k++){
   float frac=InverseLerp(vor,takt,anfang+k*ab);
   bool rechts=(k&1)==0;
   Vector3 ort=Vector3.Lerp(alt,neu,frac)+v*.236f+q*(rechts?.093f:-.093f);
   ort.y=f.g.Hoehe(new Vector2(ort.x,-ort.z));
   laubTritte[laubTrittN++]=new LaubTritt{ort=ort,richtung=v,kraft=kraft};
  }
 }
 void LaubKontakteAltern(float dt){
  for(int i=0;i<LaubKontakteAnzahl;i++){
   if(laubKontaktBaum[i]==null){if(kontakte[i].w!=0f)kontakte[i]=default;continue;}
   laubKontaktAlter[i]+=dt;
   laubKontaktKraft[i]*=Exp(-dt*3.4f);
   float w=laubKontaktKraft[i]*Exp(-laubKontaktAlter[i]*1.4f)*Cos(laubKontaktAlter[i]*12.8f);
   var v=kontakte[i];v.w=w;
   if(laubKontaktAlter[i]>.9f&&Abs(w)<.014f){
    v=default;laubKontaktBaum[i]=null;laubKontaktKraft[i]=0f;laubKontaktAlter[i]=0f;
   }
   kontakte[i]=v;
  }
 }
 int LaubKontaktPlatz(Baum b,float radius){
  int frei=-1,schwach=0;float minK=float.MaxValue;
  for(int i=0;i<LaubKontakteAnzahl;i++){
   if(laubKontaktBaum[i]==b)return i;
   if(laubKontaktBaum[i]==null&&frei<0)frei=i;
   float k=Abs(kontakte[i].w);
   if(k<minK){minK=k;schwach=i;}
  }
  int n=frei>=0?frei:schwach;
  laubKontaktBaum[n]=b;laubKontaktKraft[n]=0f;laubKontaktAlter[n]=0f;
  kontakte[n]=new Vector4(b.p.x,b.p.z,1f/Max(.25f,radius*radius),0f);
  return n;
 }
 void LaubKontaktePruefen(float t,float dt,Vector3 held,Vector3 heldVel){
  float hs=heldVel.magnitude;
  for(int bi=0;bi<laubKandidaten.Count;bi++){
   var b=laubKandidaten[bi];if(b==null||b.art==null)continue;
   float r=LaubKontaktRadius(b),r2=r*r;
   float dx=held.x-b.p.x,dz=held.z-b.p.z;
   bool heldNear=dx*dx+dz*dz<r2&&held.y>=b.p.y-2.2f&&held.y<=b.p.y+b.art.hoch*b.faktor+.4f;
   bool enemyNear=false;Vector3 eV=Vector3.zero,eOrt=default(Vector3);
   for(int k=0;k<laubTierN;k++){
    float rr=r+laubTierR[k]*.7f;
    float ex=laubTierOrt[k].x-b.p.x,ez=laubTierOrt[k].z-b.p.z;
    if(ex*ex+ez*ez<rr*rr&&laubTierOrt[k].y>=b.p.y-2.2f&&laubTierOrt[k].y<=b.p.y+b.art.hoch*b.faktor+.6f){
     if(laubTierVel[k].sqrMagnitude>=eV.sqrMagnitude){eV=laubTierVel[k];eOrt=laubTierOrt[k];}
     enemyNear=true;
    }
   }
   bool near=heldNear||enemyNear,war=b.beruehrt;
   b.beruehrt=near;
   if(!near)continue;
   float speed=heldNear?hs:eV.magnitude;
   float impulse=.12f+.5f*Clamp01(speed*.42f);
   if(enemyNear&&!heldNear)impulse=Max(impulse,.16f+.36f*Clamp01(eV.magnitude*.4f));
   int slot=LaubKontaktPlatz(b,r);
   float kraft=Clamp(Max(laubKontaktKraft[slot],impulse)+impulse*dt*.7f,0f,1.8f);
   laubKontaktKraft[slot]=kraft;
   var kv=kontakte[slot];
   kv.w=Max(0f,kraft*Exp(-laubKontaktAlter[slot]*1.4f)*Cos(laubKontaktAlter[slot]*12.8f));
   kontakte[slot]=kv;
   bool erst=!war;
   if((erst||t-b.zuletzt>.42f)&&(erst||speed>.08f)&&t-b.zuletzt>.12f){
    b.zuletzt=t;
    LaubStossAus(b,heldNear?heldVel:eV,t,heldNear?held:eOrt);
   }
  }
 }
 void LaubWindStreuen(float dt,float t){
  // Kandidaten, Rate und Zeitfolge bleiben kamerafrei; die Kamera wählt nur den Sichtort im Spawn.
  int kand=laubKandidaten.Count;
  float rate=kand>0?kand*.022f:0f;
  rate*=1f-.55f*laubNassWetter;
  if(laubTemperatur<-.5f)rate*=.6f;
  laubSpawnTakt+=dt*rate;
  if(laubSpawnTakt>3f)laubSpawnTakt=3f;
  int versuche=0;
  while(laubSpawnTakt>=1f&&versuche<5){
   laubSpawnTakt-=1f;versuche++;
   Baum b=null;
   if(kand>0){
    for(int k=0;k<5;k++){var c=laubKandidaten[laubZufall.Next(kand)];if(c!=null&&t-c.zuletzt>.14f){b=c;break;}}
   }
   if(b==null)break;
   b.zuletzt=t;
   LaubSpawneGerichtet(b,t,Vector3.zero,false,2,LaubWindSeite());
  }
 }
 void LaubVorsaat(float t){
  laubVorgesaeht=true;
  int n=laubKandidaten.Count;
  if(n<=0)return;
  int anzahl=Min(10,Max(4,n));
  for(int k=0;k<anzahl;k++){
   Baum b=laubKandidaten[laubZufall.Next(n)];
   if(b==null)continue;
   LaubSpawneGerichtet(b,t,Vector3.zero,true,2,LaubWindSeite());
  }
 }
 void LaubLande(ref Laubblatt l,float boden,float nass){
  l.liegt=true;l.v=Vector3.zero;l.schub=Vector3.zero;
  float eps=.28f;
  float hx=(f.g.Hoehe(new Vector2(l.p.x+eps,-l.p.z))-f.g.Hoehe(new Vector2(l.p.x-eps,-l.p.z)))/(2f*eps);
  float hz=(f.g.Hoehe(new Vector2(l.p.x,-l.p.z-eps))-f.g.Hoehe(new Vector2(l.p.x,-l.p.z+eps)))/(2f*eps);
  Vector3 nrm=new Vector3(-hx,1f,-hz);
  if(nrm.sqrMagnitude<.01f)nrm=Vector3.up;nrm=nrm.normalized;
  float yaw=l.phase*Rad2Deg+LaubStrich(l.phase*3.3f)*30f;
  l.q=Quaternion.FromToRotation(Vector3.up,nrm)*Quaternion.AngleAxis(yaw,Vector3.up);
  l.p.y=boden+.018f+l.schnee*.012f;
  l.alter=0f;
  l.lebensdauer=(4.5f+6f*LaubStrich(l.phase*7.7f))*(1f+.85f*nass)*(1f+l.schnee);
  l.achse=Vector3.zero;l.winkel=0f;
 }
 void LaubAkteur(ref Laubblatt l,Vector3 pos,Vector3 vel,float radius){
  float dx=l.p.x-pos.x,dz=l.p.z-pos.z;
  if(l.liegt){
   if(dx*dx+dz*dz>radius*radius)return;
   float speed=vel.magnitude;
   if(speed<.08f&&l.v.sqrMagnitude<.01f)return;
   float eis=laubTemperatur<-.5f?Clamp01((-laubTemperatur)/6f)*l.feuchte:0f;
   float schwer=Clamp01(l.feuchte*.85f+l.schnee*.5f+eis*.4f);
   float kraft=Lerp(.85f,.28f,schwer);
   l.v.x+=vel.x*kraft;l.v.z+=vel.z*kraft;
   float maxV=2.4f,v2=l.v.x*l.v.x+l.v.z*l.v.z;
   if(v2>maxV*maxV){float s=maxV/Sqrt(v2);l.v.x*=s;l.v.z*=s;}
   if(schwer<.62f&&speed>.35f){
    l.liegt=false;l.v.y=.32f+(1f-schwer)*Min(.95f,speed*.22f);
    l.p.y+=.015f;l.alter=0f;
    l.q=Quaternion.Euler((LaubStrich(l.phase)-.5f)*42f,l.phase*Rad2Deg,(LaubStrich(l.phase*3.1f)-.5f)*42f)*l.q;
    float ax=LaubStrich(l.phase*2.3f)*2f-1f,az=LaubStrich(l.phase*4.7f)*2f-1f;
    Vector3 a=new Vector3(ax,.4f,az);
    l.achse=a.sqrMagnitude<.01f?Vector3.up:a.normalized;
    l.winkel=2.5f+4f*LaubStrich(l.phase*6.1f);
   }
   return;
  }
  if(l.schub.sqrMagnitude>.0004f)return;
  float cx=l.p.x-pos.x,cy=l.p.y-(pos.y+.85f),cz=l.p.z-pos.z;
  float rr=radius+.35f;
  if(cx*cx+cy*cy+cz*cz>rr*rr)return;
  float len=Sqrt(cx*cx+cz*cz)+.001f;
  float impuls=.55f*(1f-.4f*Clamp01(l.feuchte));
  l.v.x+=vel.x*.35f+(cx/len)*impuls;
  l.v.z+=vel.z*.35f+(cz/len)*impuls;
  l.v.y=Max(l.v.y,0f)+.18f*(1f-.5f*l.feuchte);
 }
 bool LaubFussImpuls(ref Laubblatt l,LaubTritt tritt){
  float dx=l.p.x-tritt.ort.x,dz=l.p.z-tritt.ort.z,d2=dx*dx+dz*dz;
  if(d2>.075f)return false;
  float nah=1f-d2/.075f*.5f;
  Vector3 radial=new Vector3(dx,0f,dz);
  Vector3 stoss=(tritt.richtung*(.34f+.26f*tritt.kraft)+radial*1.8f+Vector3.up*(.16f+.12f*tritt.kraft))*nah;
  if(l.liegt){
   l.liegt=false;l.alter=0f;
   l.q=Quaternion.Euler((LaubStrich(l.phase)-.5f)*36f,l.phase*Rad2Deg,(LaubStrich(l.phase*3.1f)-.5f)*36f)*l.q;
   float ax=LaubStrich(l.phase*2.3f)*2f-1f,az=LaubStrich(l.phase*4.7f)*2f-1f;
   Vector3 a=new Vector3(ax,.4f,az);l.achse=a.sqrMagnitude<.01f?Vector3.up:a.normalized;
   l.winkel=2.2f+3.4f*LaubStrich(l.phase*6.1f);
  }
  l.v.x+=stoss.x;l.v.z+=stoss.z;l.v.y=Max(l.v.y,stoss.y);
  l.schub+=stoss*.6f;
  return true;
 }
 void LaubSimulieren(float dt,float t,Vector3 fokus,Vector3 held,Vector3 heldVel){
  float temp=laubTemperatur;
  float gefrier=temp<-.5f?Clamp01((-temp)/6f):0f;
  float trocknungBasis=(.007f+.021f*laubWindStaerke+.075f*laubSonne)*(temp>0f?Clamp(temp/18f,.35f,1.6f):.2f)*(1.12f-.5f*laubLuftfeuchte);
  for(int i=0;i<LaubMax;i++){
   ref var l=ref laub[i];
   if(!l.aktiv)continue;
   l.alter+=dt;
   float boden=f.g.Hoehe(new Vector2(l.p.x,-l.p.z));
   if(l.art==1){
    l.v.y=Max(l.v.y-9.81f*dt,-4.2f);
    Vector3 ziel=laubWind*.22f;float k=1f-Exp(-dt*2.2f);
    l.v.x=Lerp(l.v.x,ziel.x,k);l.v.z=Lerp(l.v.z,ziel.z,k);
    if(l.liegt){
     l.v=Vector3.zero;l.p.y=boden+.03f;
     if(l.alter>l.lebensdauer)l.aktiv=false;
    }else{
     l.p+=l.v*dt;
     float schneeDreh=l.winkel*dt*Rad2Deg;if(schneeDreh!=0f)l.q=Quaternion.AngleAxis(schneeDreh,l.achse)*l.q;
     float b2=f.g.Hoehe(new Vector2(l.p.x,-l.p.z));
     if(l.p.y<=b2+.04f){
      l.p.y=b2+.03f;l.liegt=true;l.v=Vector3.zero;l.alter=0f;
      l.lebensdauer=1.1f+1.6f*LaubStrich(l.phase*3.1f);
      l.q=Quaternion.AngleAxis(l.phase*Rad2Deg,Vector3.up);
     }
    }
    continue;
   }
   float waerme=LaubHitze!=null?Clamp01(LaubHitze(l.p)):0f;
   l.hitze=MoveTowards(l.hitze,waerme,dt*(waerme>l.hitze?1.1f:.3f));
   l.feuchte=LaubFeuchteSchritt(l.feuchte,laubRegen,temp,trocknungBasis,l.hitze,l.liegt,l.sorte==1,dt);
   // A hot, dry leaf chars and disappears after a short interval. No world fire is created.
   if(l.hitze>.72f&&l.feuchte<.12f){l.farbe=Vector3.MoveTowards(l.farbe,new Vector3(.055f,.045f,.035f),dt*.22f);l.lebensdauer=Min(l.lebensdauer,l.alter+2f);}
   if(laubSchneeFall>.01f&&temp<-.2f)l.schnee=Min(1f,l.schnee+dt*laubSchneeFall*(l.liegt?.8f:.45f));
   else if(temp>-.2f){
    float tau=dt*(.08f+.16f*Max(0f,temp)+.25f*laubRegen)*(l.liegt?.6f:1f);
    if(l.schnee>0f){float melt=Min(l.schnee,tau);l.schnee-=melt;l.feuchte=Min(1f,l.feuchte+melt*.6f);}
   }
   float nass=Clamp01(l.feuchte);
   float eisF=gefrier*nass;
   float schwer=Clamp01(nass*.75f+l.schnee*.6f+eisF*.5f);
   if(l.liegt){
    l.p.y=boden+.018f+l.schnee*.012f;
    float vel2=l.v.x*l.v.x+l.v.z*l.v.z;
    if(vel2>.0004f){
     l.p.x+=l.v.x*dt;l.p.z+=l.v.z*dt;
     float reib=Exp(-dt*Lerp(2.2f,8.5f,nass)*(1f+.45f*eisF));
     l.v.x*=reib;l.v.z*=reib;l.v.y=0f;
     if(l.v.x*l.v.x+l.v.z*l.v.z<.004f)l.v=Vector3.zero;
     float b2=f.g.Hoehe(new Vector2(l.p.x,-l.p.z));l.p.y=b2+.018f+l.schnee*.012f;
    }
    if(l.schnee<.08f&&nass<.42f&&eisF<.15f&&laubWindStaerke>1f){
     float boee=Sin(t*1.63f+l.phase*2.7f)*Sin(t*.47f+l.phase*5.3f);
     if(boee>.62f){
      float kraft=dt*(2.2f+3.2f*laubWindStaerke)*(boee-.62f);
      l.v.x+=laubWind.x*kraft*.12f;l.v.z+=laubWind.z*kraft*.12f;
      if(laubWindStaerke>2.6f&&boee>.86f&&l.v.y<=0f){
       l.liegt=false;l.v.y=.35f+.35f*LaubStrich(l.phase*9.1f);l.alter=0f;
       float yaw=LaubStrich(l.phase*3f)*360f;
       l.q=Quaternion.Euler((LaubStrich(l.phase*5f)-.5f)*70f,yaw,(LaubStrich(l.phase*7f)-.5f)*70f);
       float ax=LaubStrich(l.phase*7f)*2f-1f,az=LaubStrich(l.phase*11f)*2f-1f;
       Vector3 a=new Vector3(ax,.5f,az);l.achse=a.sqrMagnitude<.01f?Vector3.up:a.normalized;
       l.winkel=3f+4f*LaubStrich(l.phase*13f);
      }
     }
    }
    LaubAkteur(ref l,held,heldVel,f.Reitet?(f.k.reittierArt==0?.58f:.66f):.52f);
    for(int k=0;k<laubTierN;k++)LaubAkteur(ref l,laubTierOrt[k],laubTierVel[k],laubTierR[k]+.35f);
    if(l.schnee<.08f&&nass<.42f&&eisF<.15f&&laubTrittN>0)
     for(int k=0;k<laubTrittN;k++)if(LaubFussImpuls(ref l,laubTritte[k]))break;
    if(l.alter>l.lebensdauer)l.aktiv=false;
    continue;
   }
   l.schub*=Exp(-dt*2.2f);if(l.schub.sqrMagnitude<.0004f)l.schub=Vector3.zero;
   float trockenF=1f-nass;
   float flatter=Lerp(1f,.28f,schwer);
   float fall=LaubFallTempo(nass,l.schnee,eisF);
   float mitnahme=Lerp(.95f,.34f,nass)*(1f-.4f*l.schnee)*(1f-.25f*eisF);
   Vector3 wv=laubWind*mitnahme;
   Vector3 quer=new Vector3(-laubWind.z,0f,laubWind.x);
   float qlen=quer.magnitude;if(qlen>.0001f)quer/=qlen;
   float fase=t*3.3f+l.phase;
   Vector3 zielV=wv+quer*(Sin(fase*1.31f)*flatter*(.45f+.16f*laubWindStaerke))+Vector3.up*(Sin(fase*1.87f)*flatter*.42f);
   zielV.y=Min(zielV.y,.32f*flatter);zielV+=l.schub;
   float resp=Lerp(3f,5.8f,nass),kk=1f-Exp(-dt*resp);
   l.v.x=Lerp(l.v.x,zielV.x,kk);l.v.z=Lerp(l.v.z,zielV.z,kk);
   l.v.y=Lerp(l.v.y,-fall+Sin(fase*1.87f)*flatter*.55f+l.schub.y,1f-Exp(-dt*resp*1.25f));
   l.p+=l.v*dt;
   float dreh=l.winkel*(1f-.45f*nass)*(1f-.4f*eisF)*(.6f+.4f*flatter);
   if(Abs(dreh)>.001f&&l.achse.sqrMagnitude>.001f)l.q=Quaternion.AngleAxis(dreh*dt*Rad2Deg,l.achse)*l.q;
   LaubAkteur(ref l,held,heldVel,f.Reitet?(f.k.reittierArt==0?.58f:.66f):.52f);
   for(int k=0;k<laubTierN;k++)LaubAkteur(ref l,laubTierOrt[k],laubTierVel[k],laubTierR[k]+.35f);
   float b3=f.g.Hoehe(new Vector2(l.p.x,-l.p.z));
   if(l.p.y<=b3+.02f)LaubLande(ref l,b3,nass);
   else if(l.alter>16f||(l.p-fokus).sqrMagnitude>1600f)l.aktiv=false;
  }
 }
 Color32 LaubFarbe(Laubblatt l){
  if(l.art==1)return LaubBack(.78f,.84f,.92f,0);
  float nass=Clamp01(l.feuchte);
  float eis=laubTemperatur<-.5f?Clamp01((-laubTemperatur)/6f)*nass:0f;
  float r=l.farbe.x,g=l.farbe.y,b=l.farbe.z;
  float d=Lerp(1f,.58f,nass);
  r*=d*Lerp(1f,.82f,nass);g*=d*Lerp(1f,.9f,nass);b*=d*Lerp(1f,1.12f,nass);
  if(eis>0f){r=Lerp(r,.68f,eis*.55f);g=Lerp(g,.74f,eis*.55f);b=Lerp(b,.82f,eis*.55f);}
  if(l.schnee>.01f){
   float s=Clamp01(l.schnee);
   r=Lerp(r,.80f,s*.85f);g=Lerp(g,.86f,s*.85f);b=Lerp(b,.93f,s*.85f);
  }
  return LaubBack(r,g,b,8);
 }
 void LaubZeichnen(Camera cam,Vector3 fokus){
  int n=0,count=0;FalllaubImBild=0;
  Vector3 auge=cam!=null?cam.transform.position:default,achse=cam!=null?cam.transform.forward:default;
  for(int i=0;i<LaubMax;i++){
   ref var l=ref laub[i];
   if(!l.aktiv)continue;
   if(cam!=null&&!l.liegt&&l.art==0){var v=cam.WorldToViewportPoint(l.p);if(v.z>0&&v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1)FalllaubImBild++;}
   float rest=l.lebensdauer-l.alter;
   float fade=(l.liegt||l.art==1)?Clamp01(rest/1.1f):1f;
   if(fade<=.01f)continue;
   float s=l.groesse*fade;
   // Nah an der Kamera höchstens etwa ein Fünfundzwanzigstel der Bildhöhe. Gemessen wird die Bildtiefe,
   // denn am Rand zieht die Perspektive ein Blatt zusätzlich in die Länge.
   if(cam!=null&&l.art==0)s=Min(s,Max(.012f,Vector3.Dot(l.p-auge,achse)*.034f));
   Color32 col=LaubFarbe(l);
   bool schnee=l.art==1;
   for(int k=0;k<5;k++){
    Vector3 lokal=schnee?LaubSchneePunkte[k]:LaubBlattPunkte[k];
    Vector3 nl=schnee?LaubSchneeNormalen[k]:LaubBlattNormalen[k];
    laubEcken[n].p=l.p+l.q*(lokal*s);
    laubEcken[n].n=l.q*nl;
    laubEcken[n].c=col;
    laubEcken[n].uv=schnee?Vector2.zero:LaubBlattUV[k];
    n++;
   }
   count++;
  }
  if(count<=0){if(laubObjekt!=null&&laubObjekt.activeSelf)laubObjekt.SetActive(false);return;}
  if(laubNetz==null)LaubAnlegen();
  laubNetz.SetVertexBufferData(laubEcken,0,0,n,0,LaubFlags);
  laubNetz.SetSubMesh(0,new SubMeshDescriptor(0,count*12),LaubFlags);
  Vector3 mitte=cam!=null?cam.transform.position:fokus;
  laubNetz.bounds=new Bounds(mitte,new Vector3(80f,50f,80f));
  if(!laubObjekt.activeSelf)laubObjekt.SetActive(true);
 }
 partial void Reagieren(float dt,float wind,float regen,Camera cam){
  if(f==null||f.g==null)return;
  Vector3 held=f.g.Szene(f.p.ort);
  if(!(dt>0f)||!float.IsFinite(dt)){
   if(laubGestartet||laubObjekt!=null)LaubZeichnen(cam,held);
   return;
  }
  dt=Min(dt,.1f);
  float t=f.k.Bild;
  if(!laubGestartet||t<laubLetzteZeit-.5f||t-laubLetzteZeit>2.5f){
   LaubNeu();laubGestartet=true;laubLetzteZeit=t;
   laubLetzterHeld=held;laubHeldBekannt=true;
  }
  laubLetzteZeit=t;
  Vector4 tw=Shader.GetGlobalVector("_Talwind");
  float ws=Max(0f,tw.z);
  laubWind=new Vector3(tw.x,0f,tw.y)*ws;laubWindStaerke=ws;
  Vector4 wl=Wetterlage;
  laubRegen=Clamp01(Max(regen,wl.x));
  laubSchneeFall=Clamp01(wl.y);
  laubTemperatur=wl.z;
  laubLuftfeuchte=Clamp01(wl.w);
  laubSonne=Clamp01(WetterSonne);
  laubNassWetter=Clamp01(laubRegen*1.25f+laubSchneeFall*.9f+Max(0f,laubLuftfeuchte-.55f)*.5f);
  Vector3 heldVor=laubLetzterHeld,heldVel=Vector3.zero;
  if(laubHeldBekannt){
   Vector3 d=held-laubLetzterHeld;
   if(d.sqrMagnitude>5.76f){LaubSpurNeu();}
   else heldVel=d/dt;
  }
  LaubTritteSammeln(heldVor,held,heldVel);
  laubLetzterHeld=held;laubHeldBekannt=true;
  LaubTiereSammeln(held);
  if(t-laubLetzteKandidaten>.4f||(held-laubLetzterFokus).sqrMagnitude>2.25f){
   LaubKandidatenBauen(held);laubLetzteKandidaten=t;laubLetzterFokus=held;
  }
  LaubTrail(held,dt);
  if(laubSchneeFall>.01f&&laubTemperatur<-.2f)laubSchneelast=Min(1f,laubSchneelast+dt*(.05f+.2f*laubSchneeFall)*(1f-.4f*laubSchneelast));
  else laubSchneelast=Max(0f,laubSchneelast-dt*(.02f+.035f*Max(0f,laubTemperatur)+.1f*laubRegen));
  LaubKontakteAltern(dt);
  LaubKontaktePruefen(t,dt,held,heldVel);
  if(!laubVorgesaeht)LaubVorsaat(t);
  LaubSimulieren(dt,t,held,held,heldVel);
  LaubWindStreuen(dt,t);
  LaubZeichnen(cam,held);
 }
}
}
