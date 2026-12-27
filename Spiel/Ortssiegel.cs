using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aschflut {
// D46 Ortsiegel: eigenstaendiges Zunftzeichen aus drei Meshteilen (starre Aufhaengung,
// schwingende Tafel, schwingendes Anhaengsel). Reine Darstellung, keine Kollision,
// keine Lichtquelle, keine Schrift, keine Dateien. Alle Werte sind Spielannahmen.
public sealed class Ortssiegel : IDisposable {
 public const int MaxStufe=3,MaxRenderer=3,MaxDreiecke=4300,MaxMaterialSlots=6;
 public const float MinX=-.43f,MaxX=.43f,MinY=-.51f,MaxY=0f,MinZ=0f,MaxZ=.14f;

 const int S_HOLZ=0,S_DUNKEL=1,S_EISEN=2,S_MESSING=3,S_ORTSFARBE=4;
 const float TafelY=-.060f,TafelZ=.050f;
 const float AhreY=-.335f,AhreZ=.080f;
 const float WaageY=-.172f,WaageZ=.086f;
 static readonly Vector3 TafelPivot=new Vector3(0f,TafelY,TafelZ);
 static readonly Vector3 AhrePivot=new Vector3(0f,AhreY,AhreZ);
 static readonly Vector3 WaagePivot=new Vector3(0f,WaageY,WaageZ);

 // Breiten- und Hoehenparameter der vier aufbauenden Stufen (Spielannahmen in Metern).
 static readonly float[] HB={.175f,.225f,.275f,.305f};
 static readonly float[] RH={.200f,.238f,.272f,.290f};
 static readonly float[] STREAM_HALF={0f,.287f,.355f,.395f};

 // Traegheitswerte (Spielannahmen): schwere Tafel langsam, leichte Anhaengsel schneller.
 const float TafelRollAmp=.020f,TafelPitchAmp=.028f,TafelRollOmega=1.70f,TafelPitchOmega=1.35f;
 const float AhreRollAmp=.075f,AhrePitchAmp=.090f,AhreRollOmega=5.20f,AhrePitchOmega=6.50f;
 const float WaageRollAmp=.065f,WaagePitchAmp=.078f,WaageRollOmega=4.10f,WaagePitchOmega=5.30f;

 readonly List<Material> eigeneStoffe=new List<Material>();
 readonly List<Mesh> netze=new List<Mesh>();
 readonly List<MeshRenderer> rendererListe=new List<MeshRenderer>();
 GameObject wurzel;
 Transform tafel,anhaengsel;
 MeshRenderer rWurzel,rTafel,rAnhaengsel;
 bool entsorgt;
 float rollTafel,pitchTafel,rollAnhaengsel,pitchAnhaengsel;

 public int Stufe{get;private set;}
 public int Ort{get;private set;}
 public float Breite{get;private set;}
 public int Dreiecke{get;private set;}
 public int RendererAnzahl{get;private set;}
 public int MaterialSlots{get;private set;}
 public bool Entsorgt{get{return entsorgt;}}
 public GameObject Wurzel{get{return wurzel;}}
 public Transform Tafel{get{return tafel;}}
 public Transform Anhaengsel{get{return anhaengsel;}}
 public float TafelRoll{get{return rollTafel;}}
 public float TafelPitch{get{return pitchTafel;}}
 public float AnhaengselRoll{get{return rollAnhaengsel;}}
 public float AnhaengselPitch{get{return pitchAnhaengsel;}}

 public Ortssiegel(Transform eltern,int stufe,int ort,Material holz,Material metall){
  if(eltern==null)throw new ArgumentNullException("eltern");
  if(stufe<0||stufe>MaxStufe)throw new ArgumentOutOfRangeException("stufe","Stufe muss zwischen 0 und 3 liegen.");
  Stufe=stufe;Ort=ort;
  try{
   Shader ersatz=null;
   if(holz==null||metall==null){
    ersatz=FindeShader();
    if(ersatz==null)throw new InvalidOperationException("Ortssiegel: kein Shader fuer Ersatzmaterial verfuegbar.");
   }
   Material[] palette=new Material[5];
   palette[S_HOLZ]=Erzeuge(holz,"Ortssiegel · Holz",HolzFarbe(stufe),HolzGlanz(stufe),0f,ersatz);
   if(stufe<3)palette[S_DUNKEL]=Erzeuge(holz,"Ortssiegel · Holz dunkel",DunkelFarbe(stufe),DunkelGlanz(stufe),0f,ersatz);
   palette[S_EISEN]=Erzeuge(metall,"Ortssiegel · Eisen",EisenFarbe(stufe),EisenGlanz(stufe),EisenMetall(stufe),ersatz);
   if(stufe>=2)palette[S_MESSING]=Erzeuge(metall,"Ortssiegel · Messing",MessingFarbe(stufe),MessingGlanz(stufe),MessingMetall(stufe),ersatz);
   palette[S_ORTSFARBE]=Erzeuge(metall,"Ortssiegel · Ortsfarbe",Ortsfarbe(stufe,ort),.68f,.18f,ersatz);

   Vector3 anhPivot=stufe<=1?AhrePivot:WaagePivot;
   Bau bW=new Bau(5,Vector3.zero);
   Bau bT=new Bau(5,TafelPivot);
   Bau bA=new Bau(5,anhPivot);
   BaueAufhaengung(bW);
   BaueTafel(bT,stufe);
   BaueAnhaengsel(bA,stufe);

   Material[] matsW,matsT,matsA;int triW,triT,triA;
   Mesh meshW=bW.Fertig("Ortssiegel Aufhaengung",palette,out matsW,out triW);
   netze.Add(meshW);
   Mesh meshT=bT.Fertig("Ortssiegel Tafel",palette,out matsT,out triT);
   netze.Add(meshT);
   Mesh meshA=bA.Fertig("Ortssiegel Anhaengsel",palette,out matsA,out triA);
   netze.Add(meshA);

   wurzel=new GameObject("Ortssiegel");
   wurzel.layer=0;
   wurzel.transform.SetParent(eltern,false);
   wurzel.transform.localPosition=Vector3.zero;
   wurzel.transform.localRotation=Quaternion.identity;
   wurzel.transform.localScale=Vector3.one;
   rWurzel=MeshteilAnbauen(wurzel,meshW,matsW,wurzel.transform);
   rendererListe.Add(rWurzel);

   GameObject tafelGo=new GameObject("Ortssiegel · Tafel");
   tafelGo.layer=0;
   tafelGo.transform.SetParent(wurzel.transform,false);
   tafel=tafelGo.transform;
   tafel.localPosition=TafelPivot;tafel.localRotation=Quaternion.identity;tafel.localScale=Vector3.one;
   rTafel=MeshteilAnbauen(tafelGo,meshT,matsT,tafel);
   rendererListe.Add(rTafel);

   GameObject anhGo=new GameObject("Ortssiegel · Anhaengsel");
   anhGo.layer=0;
   anhGo.transform.SetParent(tafel,false);
   anhaengsel=anhGo.transform;
   anhaengsel.localPosition=anhPivot-TafelPivot;
   anhaengsel.localRotation=Quaternion.identity;anhaengsel.localScale=Vector3.one;
   rAnhaengsel=MeshteilAnbauen(anhGo,meshA,matsA,anhaengsel);
   rendererListe.Add(rAnhaengsel);

   RendererAnzahl=3;
   Dreiecke=triW+triT+triA;
   MaterialSlots=matsW.Length+matsT.Length+matsA.Length;
   Breite=Gesamtbreite(bW,bT,bA);
   Tick(0f,0f);
  }catch{
   Dispose();
   throw;
  }
 }

 static MeshRenderer MeshteilAnbauen(GameObject go,Mesh mesh,Material[] mats,Transform t){
  MeshFilter mf=go.AddComponent<MeshFilter>();
  mf.sharedMesh=mesh;
  MeshRenderer mr=go.AddComponent<MeshRenderer>();
  mr.sharedMaterials=mats;
  mr.lightProbeUsage=LightProbeUsage.Off;
  mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
  mr.shadowCastingMode=ShadowCastingMode.On;
  mr.receiveShadows=true;
  return mr;
 }

 static float Gesamtbreite(Bau a,Bau b,Bau c){
  float min=float.MaxValue,max=float.MinValue;
  Bau[] bs={a,b,c};
  for(int k=0;k<bs.Length;k++){
   Bau q=bs[k];
   for(int i=0;i<q.V.Count;i++){
    float x=q.V[i].x+q.Versatz.x;
    if(x<min)min=x;if(x>max)max=x;
   }
  }
  return max>=min?max-min:0f;
 }

 // ---------------------------------------------------------------- Materialwerte
 static Shader FindeShader(){
  string[] namen={"Standard","Universal Render Pipeline/Lit","Legacy Shaders/Diffuse","Sprites/Default","Unlit/Color","Unlit/Texture"};
  for(int i=0;i<namen.Length;i++){
   Shader s=Shader.Find(namen[i]);
   if(s!=null&&s.isSupported)return s;
  }
  return null;
 }

 Material Erzeuge(Material vorlage,string name,Color farbe,float glaette,float metall,Shader ersatz){
  Material m;
  if(vorlage!=null)m=new Material(vorlage);
  else{
   if(ersatz==null)throw new InvalidOperationException("Ortssiegel: kein Shader fuer "+name+".");
   m=new Material(ersatz);
  }
  m.name=name;
  SetzeStoff(m,farbe,glaette,metall);
  eigeneStoffe.Add(m);
  return m;
 }

 static void SetzeStoff(Material m,Color farbe,float glaette,float metall){
  if(m==null)return;
  if(m.HasProperty("_Color"))m.SetColor("_Color",farbe);
  if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",farbe);
  if(m.HasProperty("_Dye"))m.SetVector("_Dye",new Vector4(farbe.r,farbe.g,farbe.b,farbe.a));
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",Mathf.Clamp01(glaette));
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",Mathf.Clamp01(glaette));
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",Mathf.Clamp01(metall));
  if(m.HasProperty("_Param"))m.SetVector("_Param",new Vector4(Mathf.Clamp01(metall),Mathf.Clamp01(1f-glaette),0f,1f));
  if(m.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",Color.black);
  if(m.HasProperty("_Fire"))m.SetVector("_Fire",Vector4.zero);
  if(m.HasProperty("_Maps"))m.SetVector("_Maps",Vector4.zero);
  m.DisableKeyword("_EMISSION");
 }

 static Color HolzFarbe(int stufe){
  switch(stufe){case 0:return new Color(.360f,.255f,.165f,1f);case 1:return new Color(.285f,.155f,.070f,1f);case 2:return new Color(.265f,.135f,.055f,1f);default:return new Color(.250f,.120f,.045f,1f);}
 }
 static float HolzGlanz(int stufe){switch(stufe){case 0:return .12f;case 1:return .52f;case 2:return .58f;default:return .62f;}}
 static Color DunkelFarbe(int stufe){
  switch(stufe){case 0:return new Color(.155f,.095f,.055f,1f);case 1:return new Color(.145f,.072f,.030f,1f);default:return new Color(.125f,.060f,.024f,1f);}
 }
 static float DunkelGlanz(int stufe){switch(stufe){case 0:return .08f;case 1:return .48f;default:return .54f;}}
 static Color EisenFarbe(int stufe){
  switch(stufe){case 0:return new Color(.130f,.135f,.145f,1f);case 1:return new Color(.150f,.155f,.165f,1f);case 2:return new Color(.145f,.150f,.160f,1f);default:return new Color(.135f,.140f,.150f,1f);}
 }
 static float EisenGlanz(int stufe){switch(stufe){case 0:return .34f;case 1:return .42f;case 2:return .44f;default:return .46f;}}
 static float EisenMetall(int stufe){switch(stufe){case 0:return .82f;case 1:return .88f;case 2:return .88f;default:return .90f;}}
 static Color MessingFarbe(int stufe){return stufe>=3?new Color(.550f,.420f,.190f,1f):new Color(.560f,.430f,.195f,1f);}
 static float MessingGlanz(int stufe){return stufe>=3?.64f:.60f;}
 static float MessingMetall(int stufe){return stufe>=3?.76f:.74f;}

 static float AkzentBasis(int stufe){
  switch(stufe){case 0:return .09f;case 1:return .31f;case 2:return .56f;default:return .98f;}
 }
 static Color Ortsfarbe(int stufe,int ort){
  uint h=unchecked((uint)ort*2654435761u);
  uint h2=h^(h>>16);
  float a=((float)(h&1023u)/1023f)-.5f;
  float b=((float)(h2&255u)/255f)-.5f;
  float c=((float)((h2>>8)&255u)/255f)-.5f;
  float hue=Mathf.Repeat(AkzentBasis(stufe)+a*.09f,1f);
  float sat=Mathf.Clamp(.66f+b*.12f,.50f,.82f);
  float val=Mathf.Clamp(.62f+c*.10f,.50f,.74f);
  Color col=Color.HSVToRGB(hue,sat,val);
  col.a=1f;
  return col;
 }

 // ---------------------------------------------------------------- Aufbau der drei Meshteile
 static void BaueAufhaengung(Bau b){
  b.Slot=S_EISEN;
  // Montageplatte buendig am Tuersturz: Oberkante exakt y=0, Ruecken z=0.
  b.Box(new Vector3(0f,-.014f,.012f),new Vector3(.120f,.028f,.024f),Quaternion.identity);
  b.Ellipsoid(new Vector3(-.045f,-.014f,.024f),new Vector3(.0065f,.0065f,.0035f),7,3);
  b.Ellipsoid(new Vector3(.045f,-.014f,.024f),new Vector3(.0065f,.0065f,.0035f),7,3);
  // Gebogener Aufhaengebuegel, starr mit der Wurzel verbunden.
  Vector3[] buegel={
   new Vector3(0f,-.014f,.031f),new Vector3(0f,-.020f,.041f),new Vector3(0f,-.030f,.049f),
   new Vector3(0f,-.041f,.054f),new Vector3(0f,-.052f,.053f),new Vector3(0f,-.060f,.050f)};
  b.RohrPfad(buegel,.0075f,6,true);
  // Schmiede-Rankenspirale am Buegelansatz.
  Vector3[] spirale={
   new Vector3(0f,-.020f,.036f),new Vector3(0f,-.010f,.047f),new Vector3(0f,-.008f,.059f),
   new Vector3(0f,-.016f,.066f),new Vector3(0f,-.027f,.064f),new Vector3(0f,-.030f,.055f)};
  b.RohrPfad(spirale,.0045f,5,true);
  // Oese, in der die Tafel am Pivot haengt.
  b.RingXY(TafelPivot,.018f,.0105f,.044f,.056f,14);
 }

 static void BaueTafel(Bau b,int stufe){
  float hb=HB[stufe],rh=RH[stufe];
  int linienSlot=stufe<3?S_DUNKEL:S_EISEN;

  // Holzschild mit Giebelspitze; nach oben schmaler, unten sanft gerundet.
  b.Slot=S_HOLZ;
  Vector3[] schild={
   new Vector3(-hb*.80f,-.330f,0f),new Vector3(0f,-.348f,0f),new Vector3(hb*.80f,-.330f,0f),
   new Vector3(hb*.985f,-.298f,0f),new Vector3(hb,-.160f,0f),new Vector3(hb*.82f,-.118f,0f),
   new Vector3(0f,-.082f,0f),new Vector3(-hb*.82f,-.118f,0f),new Vector3(-hb,-.160f,0f),
   new Vector3(-hb*.985f,-.298f,0f)};
  b.PolygonXY(schild,.040f,.068f);

  // Geschnitzter First: breiter Giebelbalken mit Endknaeufen.
  Vector3[] first={
   new Vector3(-rh,-.120f,0f),new Vector3(0f,-.074f,0f),new Vector3(rh,-.120f,0f),
   new Vector3(rh-.024f,-.146f,0f),new Vector3(0f,-.100f,0f),new Vector3(-rh+.024f,-.146f,0f)};
  b.PolygonXY(first,.056f,.086f);
  for(int s=-1;s<=1;s+=2){
   float cx=s*rh,cy=-.120f;
   Vector3[] knauf={
    new Vector3(cx-.014f,cy,0f),new Vector3(cx,cy+.015f,0f),new Vector3(cx+.014f,cy,0f),new Vector3(cx,cy-.017f,0f)};
   b.PolygonXY(knauf,.050f,.090f);
  }

  // Feine, leicht unregelmaessige Gravuren auf First und Schild.
  b.Slot=linienSlot;
  b.StabXY(new Vector2(-rh+.034f,-.131f),new Vector2(-.020f,-.093f),.0030f,.0868f,.0024f);
  b.StabXY(new Vector2(.018f,-.094f),new Vector2(rh-.030f,-.132f),.0027f,.0868f,.0024f);
  b.StabXY(new Vector2(-.44f*rh-.0015f,-.101f),new Vector2(-.41f*rh+.0015f,-.113f),.0024f,.0868f,.0024f);
  b.StabXY(new Vector2(.45f*rh-.0015f,-.103f),new Vector2(.49f*rh+.0015f,-.116f),.0024f,.0868f,.0024f);
  b.StabXY(new Vector2(-.70f*hb,-.180f),new Vector2(-.66f*hb,-.250f),.0022f,.0689f,.0018f);
  b.StabXY(new Vector2(.68f*hb,-.190f),new Vector2(.65f*hb,-.255f),.0022f,.0689f,.0018f);
  b.StabXY(new Vector2(.35f*hb,-.300f),new Vector2(.25f*hb,-.320f),.0020f,.0689f,.0018f);

  // Fleckiges Eichenholz in Stufe 0, nur noch wenige Flecken im geölten Holz.
  if(stufe<3){
   if(stufe==0){
    BaueFleck(b,-.115f,-.162f,.013f,.008f,.3f,S_DUNKEL);
    BaueFleck(b,.098f,-.172f,.011f,.009f,1.1f,S_DUNKEL);
    BaueFleck(b,-.062f,-.262f,.012f,.007f,2.0f,S_DUNKEL);
    BaueFleck(b,.112f,-.283f,.010f,.008f,.7f,S_DUNKEL);
    BaueFleck(b,-.118f,-.298f,.011f,.006f,1.7f,S_DUNKEL);
    BaueFleck(b,.060f,-.145f,.010f,.006f,2.5f,S_DUNKEL);
    BaueFleck(b,-.030f,-.205f,.009f,.007f,.4f,S_DUNKEL);
    BaueFleck(b,.135f,-.225f,.008f,.009f,1.3f,S_DUNKEL);
   }else if(stufe==1){
    BaueFleck(b,-.130f,-.185f,.014f,.009f,.6f,S_DUNKEL);
    BaueFleck(b,.125f,-.270f,.012f,.008f,1.4f,S_DUNKEL);
    BaueFleck(b,-.070f,-.300f,.011f,.007f,2.3f,S_DUNKEL);
   }else{
    BaueFleck(b,-.160f,-.205f,.013f,.008f,.9f,S_DUNKEL);
    BaueFleck(b,.150f,-.292f,.012f,.007f,1.8f,S_DUNKEL);
   }
  }

  // Kleiner Ortsfarben-Knopf im First; Farbe variiert mit der Ortskennung.
  b.Slot=S_ORTSFARBE;
  b.Ellipsoid(new Vector3(0f,-.088f,.087f),new Vector3(.014f,.017f,.0065f),10,5);

  // Schmiedenaegel an den Schildfeldern ab Stufe 1.
  if(stufe>=1){
   b.Slot=S_EISEN;
   b.Ellipsoid(new Vector3(-.76f*hb,-.150f,.0695f),new Vector3(.005f,.005f,.003f),6,3);
   b.Ellipsoid(new Vector3(.76f*hb,-.150f,.0695f),new Vector3(.005f,.005f,.003f),6,3);
   b.Ellipsoid(new Vector3(-.68f*hb,-.315f,.0695f),new Vector3(.005f,.005f,.003f),6,3);
   b.Ellipsoid(new Vector3(.68f*hb,-.315f,.0695f),new Vector3(.005f,.005f,.003f),6,3);
  }

  // Zwei individuelle kleine Dachgiebel ab Stufe 1.
  if(stufe>=1){
   float gxL=stufe==1?-.200f:stufe==2?-.240f:-.252f;
   float gxR=stufe==1?.190f:stufe==2?.226f:.238f;
   BaueGiebelLinks(b,gxL,linienSlot);
   BaueGiebelRechts(b,gxR,linienSlot);
  }

  // Bachlauf mit seitlichen Wangen ab Stufe 1.
  if(stufe>=1)BaueBach(b,stufe);

  // Aufhaengeung der Marktwaage am Schild ab Stufe 2.
  if(stufe>=2){
   b.Slot=S_EISEN;
   b.Box(new Vector3(0f,-.142f,.073f),new Vector3(.012f,.100f,.010f),Quaternion.identity);
   b.Box(new Vector3(0f,-.172f,.074f),new Vector3(.028f,.028f,.012f),Quaternion.identity);
   b.Box(new Vector3(0f,-.172f,.084f),new Vector3(.010f,.010f,.012f),Quaternion.identity);
  }

  // Die Ähre haengt ab Stufe 2 fest am Schild, waehrend die Waage schwingt.
  if(stufe>=2)BaueAhre(b,S_HOLZ);

  // Stufe 3: schlanke Tuerme, Blattranken-Rahmen und eingepraegtes Wappen.
  if(stufe==3){
   BaueTuerme(b);
   BaueRanken(b);
   BaueWappen(b);
  }
 }

 static void BaueFleck(Bau b,float cx,float cy,float rx,float ry,float phase,int slot){
  b.Slot=slot;
  Vector3[] p=new Vector3[7];
  for(int k=0;k<7;k++){
   float w=2f*Mathf.PI*k/7f+phase;
   float r=.82f+.18f*Mathf.Sin(3f*w+phase*2.3f);
   p[k]=new Vector3(cx+Mathf.Cos(w)*rx*r,cy+Mathf.Sin(w)*ry*r,0f);
  }
  b.PolygonXY(p,.068f,.070f);
 }

 static void BaueGiebelLinks(Bau b,float cx,int linienSlot){
  b.Slot=S_HOLZ;
  Vector3[] wand={
   new Vector3(cx-.062f,-.232f,0f),new Vector3(cx+.062f,-.232f,0f),new Vector3(cx+.062f,-.192f,0f),
   new Vector3(cx,-.156f,0f),new Vector3(cx-.062f,-.192f,0f)};
  b.PolygonXY(wand,.052f,.078f);
  Vector3[] dach={
   new Vector3(cx-.083f,-.196f,0f),new Vector3(cx,-.140f,0f),new Vector3(cx+.083f,-.196f,0f),
   new Vector3(cx+.062f,-.211f,0f),new Vector3(cx,-.158f,0f),new Vector3(cx-.062f,-.211f,0f)};
  b.PolygonXY(dach,.070f,.088f);
  Vector3[] knopf={
   new Vector3(cx-.008f,-.140f,0f),new Vector3(cx,-.132f,0f),new Vector3(cx+.008f,-.140f,0f),new Vector3(cx,-.149f,0f)};
  b.PolygonXY(knopf,.068f,.091f);
  b.Slot=linienSlot;
  b.StabXY(new Vector2(cx-.070f,-.200f),new Vector2(cx-.012f,-.164f),.0024f,.0888f,.0018f);
  b.StabXY(new Vector2(cx+.012f,-.164f),new Vector2(cx+.070f,-.200f),.0024f,.0888f,.0018f);
  b.StabXY(new Vector2(cx-.028f,-.214f),new Vector2(cx-.022f,-.226f),.0018f,.0788f,.0016f);
  b.Slot=S_EISEN;
  b.Ellipsoid(new Vector3(cx-.055f,-.197f,.0885f),new Vector3(.004f,.004f,.0026f),6,3);
  b.Ellipsoid(new Vector3(cx+.055f,-.197f,.0885f),new Vector3(.004f,.004f,.0026f),6,3);
 }

 static void BaueGiebelRechts(Bau b,float cx,int linienSlot){
  b.Slot=S_HOLZ;
  Vector3[] wand={
   new Vector3(cx-.058f,-.228f,0f),new Vector3(cx+.058f,-.228f,0f),new Vector3(cx+.058f,-.192f,0f),
   new Vector3(cx+.010f,-.160f,0f),new Vector3(cx-.058f,-.194f,0f)};
  b.PolygonXY(wand,.052f,.076f);
  Vector3[] dach={
   new Vector3(cx-.076f,-.196f,0f),new Vector3(cx+.010f,-.152f,0f),new Vector3(cx+.078f,-.192f,0f),
   new Vector3(cx+.058f,-.207f,0f),new Vector3(cx+.010f,-.168f,0f),new Vector3(cx-.056f,-.211f,0f)};
  b.PolygonXY(dach,.070f,.086f);
  Vector3[] knopf={
   new Vector3(cx+.002f,-.152f,0f),new Vector3(cx+.010f,-.1445f,0f),new Vector3(cx+.018f,-.152f,0f),new Vector3(cx+.010f,-.160f,0f)};
  b.PolygonXY(knopf,.068f,.089f);
  b.Slot=linienSlot;
  b.StabXY(new Vector2(cx-.064f,-.199f),new Vector2(cx+.006f,-.160f),.0024f,.0868f,.0018f);
  b.StabXY(new Vector2(cx+.014f,-.160f),new Vector2(cx+.066f,-.196f),.0024f,.0868f,.0018f);
  b.StabXY(new Vector2(cx+.022f,-.214f),new Vector2(cx+.030f,-.224f),.0018f,.0768f,.0016f);
  b.Slot=S_EISEN;
  b.Ellipsoid(new Vector3(cx-.050f,-.197f,.0868f),new Vector3(.004f,.004f,.0026f),6,3);
  b.Ellipsoid(new Vector3(cx+.050f,-.196f,.0868f),new Vector3(.004f,.004f,.0026f),6,3);
 }

 static float WellenMitte(float x,float sh){
  float q=x/sh;
  return -.478f+.0055f*Mathf.Sin(q*2.4f*Mathf.PI+.35f)+.0015f*Mathf.Sin(q*5.1f*Mathf.PI+1.1f);
 }

 static void BaueBach(Bau b,int stufe){
  float sh=STREAM_HALF[stufe],hb=HB[stufe];
  int n=10;
  Vector3[] top=new Vector3[n+1],bot=new Vector3[n+1];
  for(int i=0;i<=n;i++){
   float x=-sh+2f*sh*i/n;
   float mitte=WellenMitte(x,sh);
   top[i]=new Vector3(x,mitte+.0065f,0f);
   bot[i]=new Vector3(x,mitte-.0065f,0f);
  }
  Vector3[] poly=new Vector3[(n+1)*2];
  for(int i=0;i<=n;i++)poly[i]=top[i];
  for(int i=0;i<=n;i++)poly[n+1+i]=bot[n-i];
  int bachSlot=stufe<3?S_DUNKEL:S_HOLZ;
  b.Slot=bachSlot;
  b.PolygonXY(poly,.050f,.074f);
  int kammSlot=stufe<3?S_HOLZ:S_MESSING;
  b.Slot=kammSlot;
  for(int i=1;i<=3;i++){
   float x0=-sh+2f*sh*(i-1)/n,x1=-sh+2f*sh*i/n;
   b.StabXY(new Vector2(x0,WellenMitte(x0,sh)-.0020f),new Vector2(x1,WellenMitte(x1,sh)-.0020f),.0022f,.0749f,.0016f);
  }
  for(int i=6;i<=8;i++){
   float x0=-sh+2f*sh*(i-1)/n,x1=-sh+2f*sh*i/n;
   b.StabXY(new Vector2(x0,WellenMitte(x0,sh)+.0010f),new Vector2(x1,WellenMitte(x1,sh)+.0010f),.0020f,.0749f,.0016f);
  }
  b.Slot=S_HOLZ;
  for(int s=-1;s<=1;s+=2){
   Vector3[] wange={
    new Vector3(s*.88f*hb,-.305f,.060f),
    new Vector3(s*(.93f*hb+.004f),-.352f,.062f),
    new Vector3(s*(sh-.010f),-.414f,.062f),
    new Vector3(s*(sh-.003f),-.476f,.060f)};
   b.RohrPfad(wange,.0055f,5,true);
  }
 }

 static void BaueAhre(Bau b,int slot){
  b.Slot=slot;
  b.StabXY(new Vector2(0f,-.335f),new Vector2(0f,-.458f),.0048f,.0825f,.0070f);
  float[] yk={-.372f,-.393f,-.414f,-.435f};
  for(int i=0;i<yk.Length;i++){
   for(int s=-1;s<=1;s+=2){
    Vector2 basis=new Vector2(s*.003f,yk[i]);
    Vector2 spitze=new Vector2(s*.040f,yk[i]-.006f-(i%2==0?0f:.002f));
    b.Blatt(basis,spitze,.0058f,.077f,.089f);
   }
  }
  b.Blatt(new Vector2(0f,-.440f),new Vector2(0f,-.462f),.0055f,.077f,.089f);
  for(int i=0;i<3;i++){
   for(int s=-1;s<=1;s+=2){
    b.StabXY(new Vector2(s*.039f,yk[i]-.006f),new Vector2(s*.050f,yk[i]+.024f),.0016f,.083f,.0030f);
   }
  }
 }

 static void BaueAnhaengsel(Bau b,int stufe){
  if(stufe<=1)BaueAhre(b,S_HOLZ);
  else BaueWaage(b);
 }

 static void BaueWaage(Bau b){
  b.Slot=S_MESSING;
  b.RingXY(WaagePivot,.011f,.006f,.084f,.094f,10);
  b.StabXY(new Vector2(0f,-.181f),new Vector2(0f,-.197f),.0065f,.091f,.0060f);
  b.StabXY(new Vector2(-.206f,-.199f),new Vector2(.206f,-.199f),.0110f,.095f,.0140f);
  for(int s=-1;s<=1;s+=2){
   float cx=s*.206f,cy=-.199f;
   Vector3[] knopf={
    new Vector3(cx-.014f,cy,0f),new Vector3(cx,cy+.014f,0f),new Vector3(cx+.014f,cy,0f),new Vector3(cx,cy-.014f,0f)};
   b.PolygonXY(knopf,.089f,.102f);
  }
  b.Ellipsoid(new Vector3(0f,-.199f,.097f),new Vector3(.013f,.013f,.006f),8,4);
  float[] kerben={-.105f,-.055f,.055f,.105f};
  for(int i=0;i<kerben.Length;i++)b.Box(new Vector3(kerben[i],-.197f,.1025f),new Vector3(.004f,.006f,.003f),Quaternion.identity);
  for(int s=-1;s<=1;s+=2){
   float px=s*.195f;
   Vector3[] teller={
    new Vector3(px-.036f,-.304f,0f),new Vector3(px-.030f,-.318f,0f),new Vector3(px-.018f,-.327f,0f),
    new Vector3(px,-.330f,0f),new Vector3(px+.018f,-.327f,0f),new Vector3(px+.030f,-.318f,0f),
    new Vector3(px+.036f,-.304f,0f)};
   b.PolygonXY(teller,.084f,.101f);
   b.Box(new Vector3(px,-.304f,.0925f),new Vector3(.078f,.005f,.018f),Quaternion.identity);
   float ax=s*.200f;
   b.StabXY(new Vector2(ax,-.204f),new Vector2(px-.032f,-.304f),.0026f,.094f,.0032f);
   b.StabXY(new Vector2(ax,-.204f),new Vector2(px,-.302f),.0026f,.094f,.0032f);
   b.StabXY(new Vector2(ax,-.204f),new Vector2(px+.032f,-.304f),.0026f,.094f,.0032f);
  }
 }

 static void BaueTuerme(Bau b){
  for(int s=-1;s<=1;s+=2){
   float bx=s*.345f;
   b.Slot=S_EISEN;
   Vector3[] schaft={
    new Vector3(bx-.024f,-.322f,0f),new Vector3(bx+.024f,-.322f,0f),new Vector3(bx+.017f,-.172f,0f),new Vector3(bx-.017f,-.172f,0f)};
   b.PolygonXY(schaft,.048f,.072f);
   b.Box(new Vector3(bx,-.314f,.058f),new Vector3(.060f,.016f,.032f),Quaternion.identity);
   b.StabXY(new Vector2(s*.286f,-.282f),new Vector2(bx-s*.026f,-.296f),.010f,.060f,.016f);
   b.Box(new Vector3(bx,-.176f,.060f),new Vector3(.046f,.010f,.030f),Quaternion.identity);
   b.Slot=S_MESSING;
   b.Box(new Vector3(bx,-.192f,.061f),new Vector3(.040f,.005f,.028f),Quaternion.identity);
   b.Slot=S_EISEN;
   float tipY=s<0?-.086f:-.092f;
   float tipX=bx+s*.062f;
   Vector3[] helm={
    new Vector3(bx-s*.019f,-.181f,0f),new Vector3(bx+s*.020f,-.181f,0f),new Vector3(tipX,tipY,0f)};
   b.PolygonXY(helm,.050f,.078f);
   b.Slot=S_MESSING;
   b.Ellipsoid(new Vector3(tipX,tipY,.064f),new Vector3(.008f,.008f,.008f),7,4);
   b.StabXY(new Vector2(tipX,tipY),new Vector2(tipX+s*.012f,tipY+.010f),.0032f,.064f,.0040f);
   b.Ellipsoid(new Vector3(bx,-.222f,.0735f),new Vector3(.005f,.015f,.003f),6,3);
   b.Ellipsoid(new Vector3(bx,-.262f,.0728f),new Vector3(.004f,.011f,.0028f),6,3);
  }
 }

 static void BaueRanken(Bau b){
  Vector3[] links={
   new Vector3(-.300f,-.105f,.062f),new Vector3(-.335f,-.130f,.064f),new Vector3(-.378f,-.158f,.066f),
   new Vector3(-.408f,-.195f,.067f),new Vector3(-.415f,-.225f,.066f),new Vector3(-.408f,-.262f,.065f),
   new Vector3(-.398f,-.300f,.064f),new Vector3(-.408f,-.338f,.063f),new Vector3(-.402f,-.378f,.062f),
   new Vector3(-.380f,-.420f,.061f),new Vector3(-.356f,-.454f,.060f),new Vector3(-.372f,-.480f,.059f),
   new Vector3(-.400f,-.488f,.058f),new Vector3(-.408f,-.470f,.058f)};
  Vector3[] rechts=new Vector3[links.Length];
  for(int i=0;i<links.Length;i++)rechts[i]=new Vector3(-links[i].x,links[i].y+(i%3==1?.002f:0f),links[i].z);
  b.Slot=S_EISEN;
  b.RohrPfad(links,.0048f,5,true);
  b.RohrPfad(rechts,.0048f,5,true);

  // Blattranken: wechselnd Eisen und antikes Messing, leicht ungleichmaessig.
  Vector2[][] blaetter={
   new Vector2[]{new Vector2(-.333f,-.130f),new Vector2(-.348f,-.108f)},
   new Vector2[]{new Vector2(-.376f,-.158f),new Vector2(-.398f,-.143f)},
   new Vector2[]{new Vector2(-.408f,-.232f),new Vector2(-.396f,-.254f)},
   new Vector2[]{new Vector2(-.396f,-.300f),new Vector2(-.378f,-.316f)},
   new Vector2[]{new Vector2(-.402f,-.340f),new Vector2(-.398f,-.365f)},
   new Vector2[]{new Vector2(-.378f,-.420f),new Vector2(-.364f,-.442f)},
   new Vector2[]{new Vector2(-.370f,-.478f),new Vector2(-.354f,-.492f)},
   new Vector2[]{new Vector2(.333f,-.128f),new Vector2(.350f,-.109f)},
   new Vector2[]{new Vector2(.376f,-.160f),new Vector2(.397f,-.144f)},
   new Vector2[]{new Vector2(.408f,-.230f),new Vector2(.396f,-.252f)},
   new Vector2[]{new Vector2(.396f,-.302f),new Vector2(.378f,-.318f)},
   new Vector2[]{new Vector2(.402f,-.342f),new Vector2(.398f,-.366f)},
   new Vector2[]{new Vector2(.380f,-.418f),new Vector2(.365f,-.441f)},
   new Vector2[]{new Vector2(.372f,-.476f),new Vector2(.355f,-.491f)}};
  for(int i=0;i<blaetter.Length;i++){
   b.Slot=(i%3==1)?S_MESSING:S_EISEN;
   b.Blatt(blaetter[i][0],blaetter[i][1],i%2==0?.009f:.008f,.054f,.068f);
  }

  b.Slot=S_MESSING;
  b.Ellipsoid(new Vector3(-.342f,-.145f,.068f),new Vector3(.006f,.006f,.006f),6,3);
  b.Ellipsoid(new Vector3(.342f,-.146f,.068f),new Vector3(.006f,.006f,.006f),6,3);
  b.Ellipsoid(new Vector3(-.390f,-.322f,.067f),new Vector3(.0055f,.0055f,.0055f),6,3);
  b.Ellipsoid(new Vector3(.390f,-.324f,.067f),new Vector3(.0055f,.0055f,.0055f),6,3);
 }

 static void BaueWappen(Bau b){
  b.Slot=S_MESSING;
  Vector3[] schild={
   new Vector3(-.034f,-.252f,0f),new Vector3(.034f,-.252f,0f),new Vector3(.035f,-.285f,0f),
   new Vector3(.026f,-.305f,0f),new Vector3(0f,-.331f,0f),new Vector3(-.026f,-.305f,0f),
   new Vector3(-.035f,-.285f,0f)};
  b.PolygonXY(schild,.068f,.088f);
  b.Slot=S_ORTSFARBE;
  Vector3[] innen=new Vector3[schild.Length];
  for(int i=0;i<schild.Length;i++){
   innen[i]=new Vector3(schild[i].x*.68f,-.286f+(schild[i].y+.286f)*.68f,0f);
  }
  b.PolygonXY(innen,.086f,.092f);
  b.Slot=S_MESSING;
  Vector3[] chevron={
   new Vector3(-.018f,-.281f,0f),new Vector3(0f,-.270f,0f),new Vector3(.018f,-.281f,0f),
   new Vector3(.018f,-.289f,0f),new Vector3(0f,-.278f,0f),new Vector3(-.018f,-.289f,0f)};
  b.PolygonXY(chevron,.090f,.0945f);
 }

 // ---------------------------------------------------------------- Bewegung
 static float BereinigeZeit(float zeit){
  if(float.IsNaN(zeit)||float.IsInfinity(zeit))return 0f;
  return zeit;
 }
 static float BereinigeWind(float wind){
  if(float.IsNaN(wind)||float.IsInfinity(wind))return 0f;
  return Mathf.Clamp01(wind);
 }

 public void Tick(float zeit,float wind){
  if(entsorgt||tafel==null||anhaengsel==null)return;
  float t=BereinigeZeit(zeit),w=BereinigeWind(wind);
  rollTafel=w*TafelRollAmp*(.78f*Mathf.Sin(TafelRollOmega*t)+.22f*Mathf.Sin(1.73f*TafelRollOmega*t+.9f));
  pitchTafel=w*TafelPitchAmp*(.82f*Mathf.Sin(TafelPitchOmega*t+1.1f)+.18f*Mathf.Sin(1.57f*TafelPitchOmega*t+.3f));
  float rollAmp,pitchAmp,rollOmega,pitchOmega,phaseR,phaseP;
  if(Stufe<=1){
   rollAmp=AhreRollAmp;pitchAmp=AhrePitchAmp;rollOmega=AhreRollOmega;pitchOmega=AhrePitchOmega;
   phaseR=.4f+Stufe*.3f;phaseP=2.1f+Stufe*.2f;
  }else{
   rollAmp=WaageRollAmp;pitchAmp=WaagePitchAmp;rollOmega=WaageRollOmega;pitchOmega=WaagePitchOmega;
   phaseR=.5f+Stufe*.25f;phaseP=1.9f+Stufe*.18f;
  }
  rollAnhaengsel=w*rollAmp*(.75f*Mathf.Sin(rollOmega*t+phaseR)+.25f*Mathf.Sin(1.67f*rollOmega*t+1.7f));
  pitchAnhaengsel=w*pitchAmp*(.80f*Mathf.Sin(pitchOmega*t+phaseP)+.20f*Mathf.Sin(1.59f*pitchOmega*t+.6f));
  Quaternion tafelRot=Quaternion.Euler(Mathf.Rad2Deg*pitchTafel,0f,Mathf.Rad2Deg*rollTafel);
  Quaternion anhWelt=Quaternion.Euler(Mathf.Rad2Deg*pitchAnhaengsel,0f,Mathf.Rad2Deg*rollAnhaengsel);
  tafel.localRotation=tafelRot;
  anhaengsel.localRotation=Quaternion.Inverse(tafelRot)*anhWelt;
 }

 // ---------------------------------------------------------------- Aufraeumen
 static void Zerstoere(UnityEngine.Object o){
  if(o==null)return;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }

 public void Dispose(){
  if(entsorgt)return;
  entsorgt=true;
  for(int i=0;i<rendererListe.Count;i++){
   MeshRenderer r=rendererListe[i];
   if(r==null)continue;
   MeshFilter mf=r.GetComponent<MeshFilter>();
   if(mf!=null)mf.sharedMesh=null;
   r.sharedMaterials=new Material[0];
  }
  if(wurzel!=null){
   wurzel.SetActive(false);
   wurzel.transform.SetParent(null,false);
   Zerstoere(wurzel);
  }
  for(int i=0;i<netze.Count;i++)Zerstoere(netze[i]);
  netze.Clear();
  for(int i=0;i<eigeneStoffe.Count;i++)Zerstoere(eigeneStoffe[i]);
  eigeneStoffe.Clear();
  rendererListe.Clear();
  wurzel=null;tafel=null;anhaengsel=null;rWurzel=null;rTafel=null;rAnhaengsel=null;
  RendererAnzahl=0;Dreiecke=0;MaterialSlots=0;Breite=0f;
  rollTafel=0f;pitchTafel=0f;rollAnhaengsel=0f;pitchAnhaengsel=0f;
 }

 // ---------------------------------------------------------------- Pruefung
 static void Erwarte(bool ok,string was){
  if(!ok)throw new InvalidOperationException("Ortssiegel D46: "+was);
 }

 static string F(float v){return v.ToString("R",CultureInfo.InvariantCulture);}

 static string StoffZustand(Material m){
  if(m==null)return "null";
  StringBuilder sb=new StringBuilder();
  sb.Append(m.name).Append('|').Append(m.shader!=null?m.shader.name:"-");
  if(m.HasProperty("_Color")){Color c=m.GetColor("_Color");sb.Append("|c=").Append(F(c.r)).Append(',').Append(F(c.g)).Append(',').Append(F(c.b)).Append(',').Append(F(c.a));}
  if(m.HasProperty("_BaseColor")){Color c=m.GetColor("_BaseColor");sb.Append("|bc=").Append(F(c.r)).Append(',').Append(F(c.g)).Append(',').Append(F(c.b)).Append(',').Append(F(c.a));}
  if(m.HasProperty("_Dye")){Vector4 v=m.GetVector("_Dye");sb.Append("|d=").Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(',').Append(F(v.w));}
  if(m.HasProperty("_Glossiness"))sb.Append("|g=").Append(F(m.GetFloat("_Glossiness")));
  if(m.HasProperty("_Smoothness"))sb.Append("|s=").Append(F(m.GetFloat("_Smoothness")));
  if(m.HasProperty("_Metallic"))sb.Append("|m=").Append(F(m.GetFloat("_Metallic")));
  if(m.HasProperty("_Param")){Vector4 v=m.GetVector("_Param");sb.Append("|p=").Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(',').Append(F(v.w));}
  return sb.ToString();
 }

 static Color StoffFarbe(Material m){
  if(m==null)return Color.black;
  if(m.HasProperty("_Color"))return m.GetColor("_Color");
  if(m.HasProperty("_BaseColor"))return m.GetColor("_BaseColor");
  if(m.HasProperty("_Dye")){Vector4 v=m.GetVector("_Dye");return new Color(v.x,v.y,v.z,v.w);}
  return Color.black;
 }

 static float GlanzWert(Material m){
  if(m==null)return 0f;
  if(m.HasProperty("_Smoothness"))return m.GetFloat("_Smoothness");
  if(m.HasProperty("_Glossiness"))return m.GetFloat("_Glossiness");
  if(m.HasProperty("_Param"))return 1f-m.GetVector("_Param").y;
  return 0f;
 }

 static float MetallWert(Material m){
  if(m==null)return 0f;
  if(m.HasProperty("_Metallic"))return m.GetFloat("_Metallic");
  if(m.HasProperty("_Param"))return m.GetVector("_Param").x;
  return 0f;
 }

 static Material FindeStoff(Ortssiegel s,string name){
  if(s==null)return null;
  for(int i=0;i<s.rendererListe.Count;i++){
   MeshRenderer r=s.rendererListe[i];
   if(r==null)continue;
   Material[] ms=r.sharedMaterials;
   for(int k=0;k<ms.Length;k++)if(ms[k]!=null&&ms[k].name==name)return ms[k];
  }
  return null;
 }

 static bool MaterialienStabil(Ortssiegel s,Material[][] snap){
  if(s==null||snap==null||s.rendererListe.Count!=snap.Length)return false;
  for(int i=0;i<snap.Length;i++){
   MeshRenderer r=s.rendererListe[i];
   if(r==null)return false;
   Material[] ms=r.sharedMaterials;
   if(ms==null||ms.Length!=snap[i].Length)return false;
   for(int k=0;k<ms.Length;k++)if(!object.ReferenceEquals(ms[k],snap[i][k]))return false;
  }
  return true;
 }

 static string Stellung(Ortssiegel s){
  StringBuilder sb=new StringBuilder();
  Vector3 p=s.tafel.localPosition;Quaternion q=s.tafel.localRotation;
  sb.Append(F(p.x)).Append(',').Append(F(p.y)).Append(',').Append(F(p.z)).Append(';');
  sb.Append(F(q.x)).Append(',').Append(F(q.y)).Append(',').Append(F(q.z)).Append(',').Append(F(q.w)).Append('|');
  p=s.anhaengsel.localPosition;q=s.anhaengsel.localRotation;
  sb.Append(F(p.x)).Append(',').Append(F(p.y)).Append(',').Append(F(p.z)).Append(';');
  sb.Append(F(q.x)).Append(',').Append(F(q.y)).Append(',').Append(F(q.z)).Append(',').Append(F(q.w));
  return sb.ToString();
 }

 static void Grenzen(Ortssiegel s,out float minX,out float maxX,out float minY,out float maxY,out float minZ,out float maxZ){
  minX=float.MaxValue;maxX=float.MinValue;minY=float.MaxValue;maxY=float.MinValue;minZ=float.MaxValue;maxZ=float.MinValue;
  Transform wurzelT=s.wurzel.transform;
  MeshRenderer[] rs=s.wurzel.GetComponentsInChildren<MeshRenderer>(true);
  for(int i=0;i<rs.Length;i++){
   MeshFilter mf=rs[i].GetComponent<MeshFilter>();
   if(mf==null||mf.sharedMesh==null)continue;
   Vector3[] vs=mf.sharedMesh.vertices;
   Transform rt=rs[i].transform;
   for(int k=0;k<vs.Length;k++){
    Vector3 p=wurzelT.InverseTransformPoint(rt.TransformPoint(vs[k]));
    Erwarte(!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&!float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z),"Nicht endliche Mesh-Ecke");
    if(p.x<minX)minX=p.x;if(p.x>maxX)maxX=p.x;
    if(p.y<minY)minY=p.y;if(p.y>maxY)maxY=p.y;
    if(p.z<minZ)minZ=p.z;if(p.z>maxZ)maxZ=p.z;
   }
  }
 }

 static void PruefeGrenzen(Ortssiegel s,string wo){
  float minX,maxX,minY,maxY,minZ,maxZ;
  Grenzen(s,out minX,out maxX,out minY,out maxY,out minZ,out maxZ);
  Erwarte(minX>=MinX-.0008f&&maxX<=MaxX+.0008f&&minY>=MinY-.0008f&&maxY<=MaxY+.0008f&&minZ>=MinZ-.0008f&&maxZ<=MaxZ+.0008f,
   wo+": ausserhalb des Ausschnitts X["+F(minX)+","+F(maxX)+"] Y["+F(minY)+","+F(maxY)+"] Z["+F(minZ)+","+F(maxZ)+"]");
 }

 public static string Pruefen(){
  GameObject buehne=new GameObject("Ortssiegel D46 Pruefung");
  Transform eltern=null;
  Material holz=null,metall=null;
  Ortssiegel s=null,z=null;
  try{
   Shader sh=FindeShader();
   Erwarte(sh!=null,"kein Shader fuer die Pruefvorlagen");
   holz=new Material(sh);
   holz.name="D46 Vorlage Holz";
   SetzeStoff(holz,new Color(.42f,.30f,.18f,1f),.20f,0f);
   metall=new Material(sh);
   metall.name="D46 Vorlage Metall";
   SetzeStoff(metall,new Color(.48f,.50f,.55f,1f),.50f,.80f);
   string holzVorher=StoffZustand(holz),metallVorher=StoffZustand(metall);

   eltern=new GameObject("D46 Eltern").transform;
   eltern.SetParent(buehne.transform,false);

   bool fehler=false;
   try{s=new Ortssiegel(null,0,0,holz,metall);}catch(ArgumentNullException){fehler=true;}
   Erwarte(fehler,"null eltern nicht abgelehnt");
   s=null;fehler=false;
   try{s=new Ortssiegel(eltern,-1,0,holz,metall);}catch(ArgumentOutOfRangeException){fehler=true;}
   Erwarte(fehler,"Stufe -1 nicht abgelehnt");
   s=null;fehler=false;
   try{s=new Ortssiegel(eltern,4,0,holz,metall);}catch(ArgumentOutOfRangeException){fehler=true;}
   Erwarte(fehler,"Stufe 4 nicht abgelehnt");
   s=null;
   Erwarte(eltern.childCount==0,"ungueltige Anlage hinterlaesst Objekte");

   float vorigeBreite=0f;int vorigeTris=0;
   float glanz0=-1f,glanz1=-1f,glanz2=-1f,glanz3=-1f;
   float[] breiten=new float[4];int[] dreiecke=new int[4];
   for(int stufe=0;stufe<=3;stufe++){
    int ort=7;
    s=new Ortssiegel(eltern,stufe,ort,holz,metall);
    Erwarte(s.Wurzel!=null&&s.Wurzel.transform.parent==eltern,"Wurzel nicht am uebergebenen Eltern-Transform");
    Erwarte(s.Wurzel.transform.localPosition==Vector3.zero&&s.Wurzel.transform.localRotation==Quaternion.identity&&s.Wurzel.transform.localScale==Vector3.one,"Wurzel nicht neutral");
    Erwarte(s.Stufe==stufe&&s.Ort==ort&&!s.Entsorgt,"Stammdaten der Stufe");
    Transform[] alleT=s.Wurzel.GetComponentsInChildren<Transform>(true);
    Erwarte(alleT.Length==3,"Fremde Spielobjekte: "+alleT.Length);
    for(int i=0;i<alleT.Length;i++)Erwarte(alleT[i].GetComponent<MeshFilter>()!=null&&alleT[i].GetComponent<MeshRenderer>()!=null,"Nicht-Meshteil im Siegel");
    MeshRenderer[] rs=s.Wurzel.GetComponentsInChildren<MeshRenderer>(true);
    Erwarte(rs.Length==3&&s.RendererAnzahl==3,"Rendereranzahl");
    Erwarte(s.Wurzel.GetComponentsInChildren<Renderer>(true).Length==3,"Fremde Renderer");
    Erwarte(s.Wurzel.GetComponentsInChildren<Collider>(true).Length==0&&s.Wurzel.GetComponentsInChildren<Collider2D>(true).Length==0,"Collider im Siegel");
    Erwarte(s.Wurzel.GetComponentsInChildren<Light>(true).Length==0,"Lichtquelle im Siegel");
    Erwarte(s.Wurzel.GetComponentsInChildren<TextMesh>(true).Length==0,"Schrift im Siegel");

    int tris=0,slots=0;
    List<Material> refsMat=new List<Material>();
    List<Mesh> refsMesh=new List<Mesh>();
    Material[][] snap=new Material[rs.Length][];
    for(int i=0;i<rs.Length;i++){
     MeshFilter mf=rs[i].GetComponent<MeshFilter>();
     Erwarte(mf!=null&&mf.sharedMesh!=null,"MeshFilter fehlt");
     Mesh m=mf.sharedMesh;
     Erwarte(m.name.StartsWith("Ortssiegel",StringComparison.Ordinal),"Fremdes Mesh");
     Erwarte(m.vertexCount>0&&m.subMeshCount>0,"Leeres Netz");
     int mt=0;
     for(int sub=0;sub<m.subMeshCount;sub++){
      int[] tr=m.GetTriangles(sub);
      Erwarte(tr.Length>0&&tr.Length%3==0,"Leeres oder unvollstaendiges Subnetz");
      mt+=tr.Length/3;
     }
     tris+=mt;refsMesh.Add(m);
     Material[] ms=rs[i].sharedMaterials;
     Erwarte(ms!=null&&ms.Length==m.subMeshCount,"Materialzahl passt nicht zu Submeshes");
     snap[i]=(Material[])ms.Clone();
     slots+=ms.Length;
     for(int k=0;k<ms.Length;k++){
      Erwarte(ms[k]!=null,"Materialeintrag null");
      Erwarte(ms[k]!=holz&&ms[k]!=metall,"Vorlagenmaterial direkt verwendet");
      Erwarte(ms[k].name.StartsWith("Ortssiegel",StringComparison.Ordinal),"Material nicht eigenstaendig");
      Erwarte(ms[k].shader==sh,"Shader der Vorlage veraendert");
      if(!refsMat.Contains(ms[k]))refsMat.Add(ms[k]);
     }
    }
    Erwarte(tris>0&&tris<=MaxDreiecke,"Dreiecksbudget ueberschritten: "+tris);
    Erwarte(s.Dreiecke==tris,"Dreieckszaehler weicht ab: "+s.Dreiecke+" statt "+tris);
    Erwarte(s.MaterialSlots==slots&&slots<=MaxMaterialSlots,"Materialslots ausserhalb des Budgets: "+slots);
    Erwarte(refsMat.Count>=4&&refsMat.Count<=MaxMaterialSlots,"Materialpalette: "+refsMat.Count);
    Erwarte(s.Breite>0f,"Breite nicht gesetzt");

    s.Tick(0f,0f);
    float minX,maxX,minY,maxY,minZ,maxZ;
    Grenzen(s,out minX,out maxX,out minY,out maxY,out minZ,out maxZ);
    Erwarte(minX>=MinX-.001f&&maxX<=MaxX+.001f&&minY>=MinY-.001f&&maxY<=MaxY+.001f&&minZ>=MinZ-.001f&&maxZ<=MaxZ+.001f,
     "Ausschnitt Stufe "+stufe+" verletzt: X["+F(minX)+","+F(maxX)+"] Y["+F(minY)+","+F(maxY)+"] Z["+F(minZ)+","+F(maxZ)+"]");
    Erwarte(Mathf.Abs(maxY)<=.001f,"Oberkante nicht buendig am Tuersturz: "+F(maxY));
    Erwarte(Mathf.Abs(minX+maxX)<=.004f,"Silhouette nicht mittig: "+F(minX)+" / "+F(maxX));
    float breite=maxX-minX;
    Erwarte(Mathf.Abs(s.Breite-breite)<=.002f,"Breitenangabe weicht ab: "+F(s.Breite)+" statt "+F(breite));
    Erwarte(stufe==0||breite>vorigeBreite+.05f,"Breite waechst nicht mit der Stufe: "+F(breite)+" nach "+F(vorigeBreite));
    Erwarte(stufe==0||tris>vorigeTris,"Silhouette baut nicht sichtbar auf: "+tris+" nach "+vorigeTris);
    breiten[stufe]=breite;dreiecke[stufe]=tris;

    Material mHolzS=FindeStoff(s,"Ortssiegel · Holz");
    Erwarte(mHolzS!=null,"Holzmaterial fehlt");
    float gl=GlanzWert(mHolzS);
    if(stufe==0)glanz0=gl;else if(stufe==1)glanz1=gl;else if(stufe==2)glanz2=gl;else glanz3=gl;
    if(stufe==1)Erwarte(gl>glanz0+.20f,"Holz wechselt nicht von fleckiger Eiche zu geöltem Holz: "+F(glanz0)+" -> "+F(gl));
    if(stufe==2)Erwarte(gl>glanz1+.02f,"Holzwerte Stufe 2 nicht gesteigert");
    if(stufe==3)Erwarte(gl>glanz2+.02f,"Holzwerte Stufe 3 nicht gesteigert");
    Material mEisenS=FindeStoff(s,"Ortssiegel · Eisen");
    Erwarte(mEisenS!=null&&MetallWert(mEisenS)>.60f,"Eisenwert zu niedrig");
    Material mMessingS=FindeStoff(s,"Ortssiegel · Messing");
    Erwarte((mMessingS!=null)==(stufe>=2),"Messing tritt nicht ab Stufe 2 auf");
    if(mMessingS!=null)Erwarte(MetallWert(mMessingS)>.50f&&GlanzWert(mMessingS)>.40f,"Messingwerte zu niedrig");

    // Zweite Instanz gleicher Stufe mit anderer Ortskennung: kleine Farbvariante, getrennte Ressourcen.
    z=new Ortssiegel(eltern,stufe,ort+1,holz,metall);
    Erwarte(z.Wurzel!=null&&z.Wurzel.transform.parent==eltern,"Zweitinstanz nicht am Eltern-Transform");
    Material ortA=FindeStoff(s,"Ortssiegel · Ortsfarbe"),ortB=FindeStoff(z,"Ortssiegel · Ortsfarbe");
    Erwarte(ortA!=null&&ortB!=null,"Ortsfarbe fehlt");
    Color ca=StoffFarbe(ortA),cb=StoffFarbe(ortB);
    float df=Mathf.Max(Mathf.Abs(ca.r-cb.r),Mathf.Max(Mathf.Abs(ca.g-cb.g),Mathf.Abs(ca.b-cb.b)));
    Erwarte(df>.003f&&df<.35f,"Ortsfarbe variiert nicht angemessen: "+F(df));
    Erwarte(z.Dreiecke==s.Dreiecke&&Mathf.Abs(z.Breite-s.Breite)<.001f,"Ortsfarbe veraendert die Form");
    Erwarte(z.Wurzel.GetComponent<MeshFilter>().sharedMesh!=s.Wurzel.GetComponent<MeshFilter>().sharedMesh,"Meshes geteilt");
    Material zHolz=FindeStoff(z,"Ortssiegel · Holz");
    Erwarte(zHolz!=null&&zHolz!=mHolzS,"Materialien geteilt");
    z.Dispose();
    Erwarte(z.Entsorgt&&z.Wurzel==null&&z.RendererAnzahl==0&&z.Dreiecke==0&&z.MaterialSlots==0,"Dispose der Zweitinstanz unvollstaendig");
    z=null;

    Erwarte(StoffZustand(holz)==holzVorher&&StoffZustand(metall)==metallVorher,"Vorlagenmaterial veraendert");

    // Wind 0: Ruhelage, keine Auslenkung, Ausschnitt bleibt erhalten.
    for(int i=0;i<12;i++){
     float t=i*.37f;
     s.Tick(t,0f);
     Erwarte(Quaternion.Angle(s.Tafel.localRotation,Quaternion.identity)<1e-4f&&Quaternion.Angle(s.Anhaengsel.localRotation,Quaternion.identity)<1e-4f,"Wind 0 bewegt die Anhaengsel");
     if(i%3==0)PruefeGrenzen(s,"Wind 0 Stufe "+stufe);
    }

    // Starre Aufhaengung: Wurzeltransform und Aufhaengungsnetz bleiben unveraendert.
    Vector3 wPos=s.Wurzel.transform.localPosition,wScale=s.Wurzel.transform.localScale;
    Quaternion wRot=s.Wurzel.transform.localRotation;
    Mesh stat=s.Wurzel.GetComponent<MeshFilter>().sharedMesh;
    Vector3[] statKopie=(Vector3[])stat.vertices.Clone();

    // Wind 1: Schwingung mit unterschiedlicher Traegheit, Pause, Materialkonstanz, Ausschnitt.
    float maxT=0f,maxA=0f,maxDiff=0f;
    int wechselT=0,wechselA=0;float prevRT=0f,prevRA=0f;bool erste=true;
    for(int i=0;i<=200;i++){
     float t=i*.04f;
     s.Tick(t,1f);
     Quaternion qT=Quaternion.Inverse(s.Wurzel.transform.rotation)*s.Tafel.rotation;
     Quaternion qA=Quaternion.Inverse(s.Wurzel.transform.rotation)*s.Anhaengsel.rotation;
     float aT=Quaternion.Angle(Quaternion.identity,qT);if(aT>maxT)maxT=aT;
     float aA=Quaternion.Angle(Quaternion.identity,qA);if(aA>maxA)maxA=aA;
     float ad=Quaternion.Angle(qT,qA);if(ad>maxDiff)maxDiff=ad;
     float rT=2f*Mathf.Atan2(qT.z,qT.w),rA=2f*Mathf.Atan2(qA.z,qA.w);
     if(!erste){if(prevRT*rT<0f)wechselT++;if(prevRA*rA<0f)wechselA++;}
     prevRT=rT;prevRA=rA;erste=false;
     if(i%5==0)PruefeGrenzen(s,"Wind 1 Stufe "+stufe+" t="+F(t));
     Erwarte(MaterialienStabil(s,snap),"Material im Tick ersetzt");
     Erwarte(s.Wurzel.transform.localPosition==wPos&&s.Wurzel.transform.localRotation==wRot&&s.Wurzel.transform.localScale==wScale,"Aufhaengung im Tick bewegt");
    }
    Erwarte(maxT>.50f,"Tafel schwingt zu wenig: "+F(maxT)+" Grad");
    Erwarte(maxA>1.50f,"Anhaengsel schwingt zu wenig: "+F(maxA)+" Grad");
    Erwarte(maxDiff>1.20f,"Tafel und Anhaengsel schwingen nahezu gleich: "+F(maxDiff)+" Grad");
    Erwarte(wechselA>wechselT&&wechselA>=4,"Unterschiedliche Traegheit nicht belegt: "+wechselT+" / "+wechselA);
    Vector3[] statNach=stat.vertices;
    Erwarte(statNach.Length==statKopie.Length,"Aufhaengungsnetz veraendert");
    for(int i=0;i<statNach.Length;i++)Erwarte(statNach[i]==statKopie[i],"Aufhaengung verformt");

    // Windstärke skaliert die Auslenkung, ungueltige Werte werden begrenzt.
    s.Tick(.9f,.25f);float a25=Quaternion.Angle(Quaternion.identity,Quaternion.Inverse(s.Wurzel.transform.rotation)*s.Anhaengsel.rotation);
    s.Tick(.9f,.50f);float a50=Quaternion.Angle(Quaternion.identity,Quaternion.Inverse(s.Wurzel.transform.rotation)*s.Anhaengsel.rotation);
    s.Tick(.9f,1f);float a100=Quaternion.Angle(Quaternion.identity,Quaternion.Inverse(s.Wurzel.transform.rotation)*s.Anhaengsel.rotation);
    Erwarte(a100>a50+.40f&&a50>a25+.20f&&a25>.20f,"Windskalierung: "+F(a25)+" / "+F(a50)+" / "+F(a100));
    s.Tick(1.3f,2f);string poseWind=Stellung(s);
    s.Tick(1.3f,1f);Erwarte(Stellung(s)==poseWind,"Wind >1 nicht begrenzt");
    s.Tick(1.3f,-1f);Erwarte(Quaternion.Angle(s.Tafel.localRotation,Quaternion.identity)<1e-4f&&Quaternion.Angle(s.Anhaengsel.localRotation,Quaternion.identity)<1e-4f,"Wind <0 nicht begrenzt");
    s.Tick(float.NaN,1f);string poseNan=Stellung(s);
    s.Tick(0f,1f);Erwarte(Stellung(s)==poseNan,"Zeit NaN nicht wie 0 behandelt");
    s.Tick(1.3f,float.NaN);Erwarte(Quaternion.Angle(s.Tafel.localRotation,Quaternion.identity)<1e-4f&&Quaternion.Angle(s.Anhaengsel.localRotation,Quaternion.identity)<1e-4f,"Wind NaN nicht wie 0 behandelt");

    // Pause und Determinismus.
    s.Tick(.77f,.80f);string p1=Stellung(s);
    s.Tick(.77f,.80f);Erwarte(Stellung(s)==p1,"Pause mit gleicher Zeit veraendert die Pose");
    s.Tick(2.5f,.40f);s.Tick(.77f,.80f);Erwarte(Stellung(s)==p1,"Tick ist nicht deterministisch");
    PruefeGrenzen(s,"Mischwind Stufe "+stufe);

    // Vollstaendige Freigabe eigener Ressourcen.
    s.Dispose();
    Erwarte(s.Entsorgt&&s.Wurzel==null&&s.RendererAnzahl==0&&s.Dreiecke==0&&s.MaterialSlots==0,"Dispose unvollstaendig");
    s.Dispose();s.Tick(.5f,.5f);
    Erwarte(eltern.childCount==0,"Objekte nach Dispose noch am Eltern-Transform");
    if(!Application.isPlaying){
     for(int i=0;i<refsMesh.Count;i++)Erwarte(refsMesh[i]==null,"Mesh nicht freigegeben");
     for(int i=0;i<refsMat.Count;i++)Erwarte(refsMat[i]==null,"Material nicht freigegeben");
    }
    s=null;
    Erwarte(StoffZustand(holz)==holzVorher&&StoffZustand(metall)==metallVorher,"Vorlagen nach Dispose veraendert");
    vorigeBreite=breite;vorigeTris=tris;
   }

   // Ersatzmaterialien bei fehlenden Vorlagen.
   s=new Ortssiegel(eltern,2,3,null,null);
   Erwarte(s.Wurzel!=null&&s.Dreiecke>0&&s.RendererAnzahl==3&&s.MaterialSlots<=MaxMaterialSlots,"Ersatzmaterialien fehlerhaft");
   s.Dispose();s=null;

   return "Ortssiegel D46: 4 Stufen, Breiten "+F(breiten[0])+"/"+F(breiten[1])+"/"+F(breiten[2])+"/"+F(breiten[3])+" m, Dreiecke "+dreiecke[0]+"/"+dreiecke[1]+"/"+dreiecke[2]+"/"+dreiecke[3]+", 3 Renderer, max 6 Materialslots, Bewegung/Ortsfarbe/Dispose OK";
  }finally{
   if(s!=null)s.Dispose();
   if(z!=null)z.Dispose();
   if(buehne!=null)Zerstoere(buehne);
   if(holz!=null)Zerstoere(holz);
   if(metall!=null)Zerstoere(metall);
  }
 }

 // ---------------------------------------------------------------- Meshbaustein
 sealed class Bau {
  public readonly List<Vector3> V=new List<Vector3>();
  public readonly List<Vector3> N=new List<Vector3>();
  public readonly List<Vector2> UV=new List<Vector2>();
  readonly List<int>[] T;
  public readonly Vector3 Versatz;
  public int Slot;
  public Bau(int slots,Vector3 versatz){
   Versatz=versatz;
   T=new List<int>[slots];
   for(int i=0;i<slots;i++)T[i]=new List<int>();
  }
  public int Dreiecke{
   get{
    int n=0;
    for(int i=0;i<T.Length;i++)n+=T[i].Count/3;
    return n;
   }
  }
  public void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 soll){
   Vector3 cr=Vector3.Cross(b-a,c-a);
   if(cr.sqrMagnitude<1e-14f)return;
   Vector3 n=cr.normalized;
   if(soll.sqrMagnitude>1e-12f&&Vector3.Dot(cr,soll)<0f){
    Vector3 tmp=b;b=c;c=tmp;n=-n;
   }
   if(Slot<0||Slot>=T.Length)throw new InvalidOperationException("Ortssiegel: ungueltiger Materialplatz.");
   int i0=V.Count;
   V.Add(a-Versatz);N.Add(n);UV.Add(new Vector2(a.x*5f+a.z*3f,a.y*5f+a.z));
   V.Add(b-Versatz);N.Add(n);UV.Add(new Vector2(b.x*5f+b.z*3f,b.y*5f+b.z));
   V.Add(c-Versatz);N.Add(n);UV.Add(new Vector2(c.x*5f+c.z*3f,c.y*5f+c.z));
   T[Slot].Add(i0);T[Slot].Add(i0+1);T[Slot].Add(i0+2);
  }
  public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 soll){
   Tri(a,b,c,soll);Tri(a,c,d,soll);
  }
  public void Box(Vector3 center,Vector3 size,Quaternion rot){
   float hx=size.x*.5f,hy=size.y*.5f,hz=size.z*.5f;
   Vector3[] l={
    new Vector3(-hx,-hy,-hz),new Vector3(hx,-hy,-hz),new Vector3(hx,hy,-hz),new Vector3(-hx,hy,-hz),
    new Vector3(-hx,-hy,hz),new Vector3(hx,-hy,hz),new Vector3(hx,hy,hz),new Vector3(-hx,hy,hz)};
   Vector3[] c=new Vector3[8];
   for(int i=0;i<8;i++)c[i]=center+rot*l[i];
   Quad(c[4],c[5],c[6],c[7],rot*Vector3.forward);
   Quad(c[1],c[0],c[3],c[2],rot*Vector3.back);
   Quad(c[5],c[1],c[2],c[6],rot*Vector3.right);
   Quad(c[0],c[4],c[7],c[3],rot*Vector3.left);
   Quad(c[3],c[7],c[6],c[2],rot*Vector3.up);
   Quad(c[0],c[1],c[5],c[4],rot*Vector3.down);
  }
  public void StabXY(Vector2 a,Vector2 b,float breite,float zMitte,float tiefe){
   Vector2 d=b-a;float len=d.magnitude;
   if(len<1e-6f)return;
   float winkel=Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;
   Quaternion rot=Quaternion.Euler(0f,0f,winkel);
   Vector3 center=new Vector3((a.x+b.x)*.5f,(a.y+b.y)*.5f,zMitte);
   Box(center,new Vector3(len,breite,tiefe),rot);
  }
  static bool PunktImDreieck(Vector2 P,Vector2 A,Vector2 B,Vector2 C){
   float d1=(B.x-A.x)*(P.y-A.y)-(B.y-A.y)*(P.x-A.x);
   float d2=(C.x-B.x)*(P.y-B.y)-(C.y-B.y)*(P.x-B.x);
   float d3=(A.x-C.x)*(P.y-C.y)-(A.y-C.y)*(P.x-C.x);
   return d1>=-1e-9f&&d2>=-1e-9f&&d3>=-1e-9f;
  }
  void DreieckFlaeche(Vector2 A,Vector2 B,Vector2 C,float z0,float z1){
   Tri(new Vector3(A.x,A.y,z1),new Vector3(B.x,B.y,z1),new Vector3(C.x,C.y,z1),Vector3.forward);
   Tri(new Vector3(A.x,A.y,z0),new Vector3(B.x,B.y,z0),new Vector3(C.x,C.y,z0),Vector3.back);
  }
  public void PolygonXY(Vector3[] roh,float z0,float z1){
   if(roh==null||roh.Length<3)return;
   List<Vector2> p=new List<Vector2>();
   for(int i=0;i<roh.Length;i++){
    Vector2 q=new Vector2(roh[i].x,roh[i].y);
    if(p.Count>0&&(p[p.Count-1]-q).sqrMagnitude<1e-10f)continue;
    p.Add(q);
   }
   if(p.Count>2&&(p[0]-p[p.Count-1]).sqrMagnitude<1e-10f)p.RemoveAt(p.Count-1);
   if(p.Count<3)return;
   float area=0f;
   for(int i=0;i<p.Count;i++){
    int j=(i+1)%p.Count;
    area+=p[i].x*p[j].y-p[j].x*p[i].y;
   }
   area*=.5f;
   if(Mathf.Abs(area)<1e-9f)return;
   if(area<0f)p.Reverse();
   List<int> idx=new List<int>();
   for(int i=0;i<p.Count;i++)idx.Add(i);
   int schutz=0;
   while(idx.Count>3&&schutz++<p.Count*p.Count+16){
    bool geschnitten=false;
    for(int i=0;i<idx.Count;i++){
     int ia=idx[(i+idx.Count-1)%idx.Count],ib=idx[i],ic=idx[(i+1)%idx.Count];
     Vector2 A=p[ia],B=p[ib],C=p[ic];
     float cr=(B.x-A.x)*(C.y-A.y)-(B.y-A.y)*(C.x-A.x);
     if(cr<=1e-12f)continue;
     bool drin=false;
     for(int j=0;j<idx.Count;j++){
      int ij=idx[j];
      if(ij==ia||ij==ib||ij==ic)continue;
      if(PunktImDreieck(p[ij],A,B,C)){drin=true;break;}
     }
     if(drin)continue;
     DreieckFlaeche(A,B,C,z0,z1);
     idx.RemoveAt(i);geschnitten=true;break;
    }
    if(!geschnitten)break;
   }
   if(idx.Count==3)DreieckFlaeche(p[idx[0]],p[idx[1]],p[idx[2]],z0,z1);
   else if(idx.Count>3){
    for(int i=1;i<idx.Count-1;i++)DreieckFlaeche(p[idx[0]],p[idx[i]],p[idx[i+1]],z0,z1);
   }
   for(int i=0;i<p.Count;i++){
    Vector2 a=p[i],b=p[(i+1)%p.Count];
    Vector2 d=b-a;float len=d.magnitude;
    if(len<1e-8f)continue;
    Vector3 nor=new Vector3(d.y/len,-d.x/len,0f);
    Vector3 a0=new Vector3(a.x,a.y,z0),b0=new Vector3(b.x,b.y,z0);
    Vector3 b1=new Vector3(b.x,b.y,z1),a1=new Vector3(a.x,a.y,z1);
    Quad(a0,b0,b1,a1,nor);
   }
  }
  public void RingXY(Vector3 center,float rO,float rI,float z0,float z1,int seg){
   for(int k=0;k<seg;k++){
    float a0=2f*Mathf.PI*k/seg,a1=2f*Mathf.PI*(k+1)/seg;
    float c0=Mathf.Cos(a0),s0=Mathf.Sin(a0),c1=Mathf.Cos(a1),s1=Mathf.Sin(a1);
    Vector3 o00=new Vector3(center.x+c0*rO,center.y+s0*rO,z0),o01=new Vector3(center.x+c0*rO,center.y+s0*rO,z1);
    Vector3 o10=new Vector3(center.x+c1*rO,center.y+s1*rO,z0),o11=new Vector3(center.x+c1*rO,center.y+s1*rO,z1);
    Vector3 i00=new Vector3(center.x+c0*rI,center.y+s0*rI,z0),i01=new Vector3(center.x+c0*rI,center.y+s0*rI,z1);
    Vector3 i10=new Vector3(center.x+c1*rI,center.y+s1*rI,z0),i11=new Vector3(center.x+c1*rI,center.y+s1*rI,z1);
    Quad(i01,o01,o11,i11,Vector3.forward);
    Quad(i00,i10,o10,o00,Vector3.back);
    Vector3 rad=new Vector3((c0+c1)*.5f,(s0+s1)*.5f,0f).normalized;
    Quad(o00,o10,o11,o01,rad);
    Quad(i00,i01,i11,i10,-rad);
   }
  }
  public void Ellipsoid(Vector3 c,Vector3 r,int seg,int ring){
   if(seg<3||ring<2)return;
   Vector3[][] p=new Vector3[ring+1][];
   for(int i=0;i<=ring;i++){
    float ph=Mathf.PI*i/ring;
    float sy=Mathf.Sin(ph),cy=Mathf.Cos(ph);
    p[i]=new Vector3[seg];
    for(int j=0;j<seg;j++){
     float th=2f*Mathf.PI*j/seg;
     p[i][j]=c+new Vector3(sy*Mathf.Cos(th)*r.x,cy*r.y,sy*Mathf.Sin(th)*r.z);
    }
   }
   for(int i=0;i<ring;i++){
    for(int j=0;j<seg;j++){
     int j2=(j+1)%seg;
     Vector3 a=p[i][j],b=p[i][j2],c2=p[i+1][j],d=p[i+1][j2];
     Vector3 nor=(a-c)+(b-c)+(c2-c)+(d-c);
     Quad(a,b,c2,d,nor);
    }
   }
  }
  public void RohrPfad(Vector3[] roh,float radius,int seiten,bool kappen){
   if(roh==null||radius<=0f||seiten<3)return;
   List<Vector3> pts=new List<Vector3>();
   for(int i=0;i<roh.Length;i++){
    if(pts.Count>0&&(pts[pts.Count-1]-roh[i]).sqrMagnitude<1e-10f)continue;
    pts.Add(roh[i]);
   }
   int n=pts.Count;
   if(n<2)return;
   Vector3[] tan=new Vector3[n];
   for(int i=0;i<n;i++){
    Vector3 d;
    if(i==0)d=pts[1]-pts[0];
    else if(i==n-1)d=pts[n-1]-pts[n-2];
    else d=pts[i+1]-pts[i-1];
    if(d.sqrMagnitude<1e-12f)d=Vector3.up;
    tan[i]=d.normalized;
   }
   Vector3 refv=Mathf.Abs(Vector3.Dot(tan[0],Vector3.right))<.9f?Vector3.right:Vector3.up;
   Vector3 n1=Vector3.Cross(tan[0],refv);
   if(n1.sqrMagnitude<1e-10f)n1=Vector3.Cross(tan[0],Vector3.up);
   n1.Normalize();
   Vector3[][] ringP=new Vector3[n][];
   Vector3[][] radial=new Vector3[n][];
   for(int i=0;i<n;i++){
    if(i>0){
     n1=n1-Vector3.Dot(n1,tan[i])*tan[i];
     if(n1.sqrMagnitude<1e-10f){
      Vector3 rf=Mathf.Abs(Vector3.Dot(tan[i],Vector3.right))<.9f?Vector3.right:Vector3.up;
      n1=Vector3.Cross(tan[i],rf);
     }
     n1.Normalize();
    }
    Vector3 n2=Vector3.Cross(tan[i],n1).normalized;
    ringP[i]=new Vector3[seiten];
    radial[i]=new Vector3[seiten];
    for(int k=0;k<seiten;k++){
     float w=2f*Mathf.PI*k/seiten;
     Vector3 rad=n1*Mathf.Cos(w)+n2*Mathf.Sin(w);
     radial[i][k]=rad;
     ringP[i][k]=pts[i]+rad*radius;
    }
   }
   for(int i=0;i<n-1;i++){
    for(int k=0;k<seiten;k++){
     int k2=(k+1)%seiten;
     Vector3 a=ringP[i][k],b=ringP[i][k2],c=ringP[i+1][k2],d=ringP[i+1][k];
     Vector3 nor=radial[i][k]+radial[i][k2];
     Tri(a,b,c,nor);Tri(a,c,d,nor);
    }
   }
   if(kappen){
    for(int k=0;k<seiten;k++){
     int k2=(k+1)%seiten;
     Tri(pts[0],ringP[0][k],ringP[0][k2],-tan[0]);
     Tri(pts[n-1],ringP[n-1][k],ringP[n-1][k2],tan[n-1]);
    }
   }
  }
  public void Blatt(Vector2 basis,Vector2 spitze,float halbBreite,float z0,float z1){
   Vector2 achse=spitze-basis;float len=achse.magnitude;
   if(len<1e-5f)return;
   Vector2 dir=achse/len;
   Vector2 perp=new Vector2(-dir.y,dir.x);
   Vector2[] q={
    basis,
    basis+dir*(len*.18f)+perp*(halbBreite*.55f),
    basis+dir*(len*.45f)+perp*halbBreite,
    basis+dir*(len*.74f)+perp*(halbBreite*.62f),
    spitze,
    basis+dir*(len*.74f)-perp*(halbBreite*.62f),
    basis+dir*(len*.45f)-perp*halbBreite,
    basis+dir*(len*.18f)-perp*(halbBreite*.55f)};
   Vector3[] p=new Vector3[q.Length];
   for(int i=0;i<q.Length;i++)p[i]=new Vector3(q[i].x,q[i].y,0f);
   PolygonXY(p,z0,z1);
  }
  public Mesh Fertig(string name,Material[] palette,out Material[] usedMats,out int dreiecke){
   List<int> used=new List<int>();
   for(int i=0;i<T.Length;i++)if(T[i].Count>0)used.Add(i);
   if(used.Count==0)throw new InvalidOperationException("Ortssiegel: leeres Netz "+name+".");
   usedMats=new Material[used.Count];
   Mesh mesh=new Mesh();
   mesh.name=name;
   mesh.SetVertices(V);
   mesh.SetNormals(N);
   mesh.SetUVs(0,UV);
   mesh.subMeshCount=used.Count;
   for(int j=0;j<used.Count;j++){
    int slot=used[j];
    Material m=palette[slot];
    if(m==null)throw new InvalidOperationException("Ortssiegel: Material fehlt fuer "+name+".");
    usedMats[j]=m;
    mesh.SetTriangles(T[slot],j);
   }
   mesh.RecalculateBounds();
   dreiecke=Dreiecke;
   return mesh;
  }
 }
}
}
