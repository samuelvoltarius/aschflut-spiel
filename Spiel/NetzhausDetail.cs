using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Owns only the meshes and material copies created for one network building.
public sealed class NetzhausDetail:MonoBehaviour {
 public readonly List<Mesh> eigeneNetze=new List<Mesh>();
 public readonly List<Material> eigeneStoffe=new List<Material>();
 public void Netz(Mesh m){if(m)eigeneNetze.Add(m);}
 public void Stoff(Material m){if(m)eigeneStoffe.Add(m);}
 [NonSerialized]public Ortssiegel siegel;
 [NonSerialized]public float siegelPhase;
 void Update(){
  if(hub>0&&winde!=null&&welle){
   float dt=Mathf.Clamp(Time.deltaTime,0,Mathf.Max(0,6-hub));hub+=dt;
   winde.Tick(dt,1);welle.localRotation=Quaternion.Euler(winde.Wellenwinkel,0,0);
   if(hub>5.999f)Hub(0);
  }
  if(glutlicht&&esse!=null)glutlicht.intensity=2.55f+esse.Luftstoss*2.7f;
  if(siegel==null)return;
  float t=Time.time+siegelPhase;
  siegel.Tick(t,.23f+.14f*Mathf.Sin(t*.54f)+.067f*Mathf.Sin(t*1.11f));
 }
 [NonSerialized]public Light glutlicht;
 [NonSerialized]public Transform welle;
 [NonSerialized]public Wasserwinde winde;
 float hub;
 public void Hub(float anlauf){
   if(winde==null||!welle)return;
   if(anlauf<=0){hub=0;winde.Setze(0);welle.localRotation=Quaternion.identity;return;}
   if(hub<=0||Mathf.Abs(anlauf-hub)>.32f){hub=anlauf;winde.Setze(anlauf);welle.localRotation=Quaternion.Euler(winde.Wellenwinkel,0,0);}
 }
 [NonSerialized]public Werkesse esse;
 [NonSerialized]public Marktkorb korb;
 void OnDestroy(){
  winde?.Dispose();winde=null;
  korb?.Dispose();korb=null;esse?.Dispose();esse=null;
  siegel?.Dispose();siegel=null;
  for(int i=0;i<eigeneNetze.Count;i++)Daten.Entferne(eigeneNetze[i]);
  for(int i=0;i<eigeneStoffe.Count;i++)Daten.Entferne(eigeneStoffe[i]);
  eigeneNetze.Clear();eigeneStoffe.Clear();
 }
}
// One merged mesh buffer per material. Coordinates are local to the building root.
sealed class NetzHausNetz {
 readonly List<Vector3> punkte=new List<Vector3>(),normalen=new List<Vector3>();
 readonly List<Vector2> uv=new List<Vector2>();readonly List<Color32> farben=new List<Color32>();
 readonly List<int> dreiecke=new List<int>();
 public readonly float uvMassstab;
 readonly bool maserung;
 public NetzHausNetz(float uvMassstab=.5f,bool holz=false){this.uvMassstab=uvMassstab;maserung=holz;}
 public bool Leer=>punkte.Count==0;
 static Vector2 Uv(Vector3 p,Vector3 n,float k){
  float ax=Mathf.Abs(n.x),ay=Mathf.Abs(n.y),az=Mathf.Abs(n.z);
  if(ay>=ax&&ay>=az)return new Vector2(p.x,p.z)*k;
  if(ax>=az)return new Vector2(p.z,p.y)*k;
  return new Vector2(p.x,p.y)*k;
 }
 void Punkt(Vector3 p,Vector3 n,Vector2 t,Color32 col){punkte.Add(p);normalen.Add(n);uv.Add(t);farben.Add(col);}
 public void Dreieck(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color32 col){
  n=n.normalized;
  if(Vector3.Dot(Vector3.Cross(b-a,c-a),n)<0f){var t=b;b=c;c=t;}
  int i=punkte.Count;Punkt(a,n,Uv(a,n,uvMassstab),col);Punkt(b,n,Uv(b,n,uvMassstab),col);Punkt(c,n,Uv(c,n,uvMassstab),col);
  dreiecke.Add(i);dreiecke.Add(i+1);dreiecke.Add(i+2);
 }
 public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color32 col){
  n=n.normalized;
  if(Vector3.Dot(Vector3.Cross(b-a,c-a),n)<0f){var t=b;b=d;d=t;}
  int i=punkte.Count;
  if(maserung){
   // Planken verlaufen entlang U. Jedes Brett trägt seine Maserung längs.
   var ab=b-a;var ad=d-a;bool drehe=ad.sqrMagnitude>ab.sqrMagnitude;
   float u=(drehe?ad:ab).magnitude*.62f;
   float v=(drehe?ab:ad).magnitude;
   float phase=(a.x+c.x)*52.3f+(a.y+c.y)*91.93f+(a.z+c.z)*7.3f;
   float x=Mathf.Repeat(.073f*phase,1f);
   float y=v>.24f?.225f:(Mathf.Sin(phase)>0?.234f:.549f);
   var org=new Vector2(x,y);
   Vector2 du=new Vector2(u,0),dv=new Vector2(0,v>.24f?v*uvMassstab:Mathf.Min(.155f,v*.72f));
   org-=dv*.5f;
   Punkt(a,n,org,col);Punkt(b,n,org+(drehe?dv:du),col);Punkt(c,n,org+du+dv,col);Punkt(d,n,org+(drehe?du:dv),col);
   dreiecke.Add(i);dreiecke.Add(i+1);dreiecke.Add(i+2);dreiecke.Add(i);dreiecke.Add(i+2);dreiecke.Add(i+3);
   return;
  }
  Punkt(a,n,Uv(a,n,uvMassstab),col);Punkt(b,n,Uv(b,n,uvMassstab),col);
  Punkt(c,n,Uv(c,n,uvMassstab),col);Punkt(d,n,Uv(d,n,uvMassstab),col);
  dreiecke.Add(i);dreiecke.Add(i+1);dreiecke.Add(i+2);dreiecke.Add(i);dreiecke.Add(i+2);dreiecke.Add(i+3);
 }
 public void Box(Vector3 m,Vector3 h,Color32? farbe=null){
  var col=farbe??new Color32(255,255,255,255);
  var X=new Vector3(h.x,0,0);var Y=new Vector3(0,h.y,0);var Z=new Vector3(0,0,h.z);
  Quad(m+X-Y-Z,m+X+Y-Z,m+X+Y+Z,m+X-Y+Z,Vector3.right,col);
  Quad(m-X-Y-Z,m-X+Y-Z,m-X+Y+Z,m-X-Y+Z,Vector3.left,col);
  Quad(m+Y-X-Z,m+Y+X-Z,m+Y+X+Z,m+Y-X+Z,Vector3.up,col);
  Quad(m-Y-X-Z,m-Y+X-Z,m-Y+X+Z,m-Y-X+Z,Vector3.down,col);
  Quad(m+Z-X-Y,m+Z+X-Y,m+Z+X+Y,m+Z-X+Y,Vector3.forward,col);
  Quad(m-Z-X-Y,m-Z+X-Y,m-Z+X+Y,m-Z-X+Y,Vector3.back,col);
 }
 public void Kasten(Vector3 m,Vector3 groesse,Color32? farbe=null)=>Box(m,groesse*.5f,farbe);
 public void BoxRot(Vector3 m,Vector3 h,Quaternion q,Color32? farbe=null){
  var col=farbe??new Color32(255,255,255,255);
  var X=q*new Vector3(h.x,0,0);var Y=q*new Vector3(0,h.y,0);var Z=q*new Vector3(0,0,h.z);
  Quad(m+X-Y-Z,m+X+Y-Z,m+X+Y+Z,m+X-Y+Z,q*Vector3.right,col);
  Quad(m-X-Y-Z,m-X+Y-Z,m-X+Y+Z,m-X-Y+Z,q*Vector3.left,col);
  Quad(m+Y-X-Z,m+Y+X-Z,m+Y+X+Z,m+Y-X+Z,q*Vector3.up,col);
  Quad(m-Y-X-Z,m-Y+X-Z,m-Y+X+Z,m-Y-X+Z,q*Vector3.down,col);
  Quad(m+Z-X-Y,m+Z+X-Y,m+Z+X+Y,m+Z-X+Y,q*Vector3.forward,col);
  Quad(m-Z-X-Y,m-Z+X-Y,m-Z+X+Y,m-Z-X+Y,q*Vector3.back,col);
 }
 public void KastenRot(Vector3 m,Vector3 groesse,Quaternion q,Color32? farbe=null)=>BoxRot(m,groesse*.5f,q,farbe);
 public void Balken(Vector3 a,Vector3 b,float breite,float hoehe,Color32? farbe=null,Vector3? upHint=null){
  var col=farbe??new Color32(255,255,255,255);
  Vector3 achse=b-a;float len=achse.magnitude;if(len<1e-5f)return;Vector3 dir=achse/len;
  Vector3 up=upHint??(Mathf.Abs(Vector3.Dot(dir,Vector3.forward))>.94f?Vector3.up:Vector3.forward);
  Vector3 rechts=Vector3.Cross(dir,up);
  if(rechts.sqrMagnitude<1e-8f)rechts=Vector3.Cross(dir,Vector3.up);
  rechts.Normalize();Vector3 oben=Vector3.Cross(rechts,dir).normalized;
  Vector3 X=rechts*(breite*.5f),Y=oben*(hoehe*.5f),Z=dir*(len*.5f);Vector3 m=(a+b)*.5f;
  Quad(m+X-Y-Z,m+X+Y-Z,m+X+Y+Z,m+X-Y+Z,rechts,col);
  Quad(m-X-Y-Z,m-X+Y-Z,m-X+Y+Z,m-X-Y+Z,-rechts,col);
  Quad(m+Y-X-Z,m+Y+X-Z,m+Y+X+Z,m+Y-X+Z,oben,col);
  Quad(m-Y-X-Z,m-Y+X-Z,m-Y+X+Z,m-Y-X+Z,-oben,col);
  Quad(m+Z-X-Y,m+Z+X-Y,m+Z+X+Y,m+Z-X+Y,dir,col);
  Quad(m-Z-X-Y,m-Z+X-Y,m-Z+X+Y,m-Z-X+Y,-dir,col);
 }
 public void Kreis(Vector3 mitte,float radius,int seiten,Color32? farbe=null,bool oben=true){
  var col=farbe??new Color32(255,255,255,255);int n=Mathf.Max(3,seiten);Vector3 nn=oben?Vector3.up:Vector3.down;
  for(int i=0;i<n;i++){
   float a0=i*Mathf.PI*2f/n,a1=(i+1)*Mathf.PI*2f/n;
   Vector3 p0=mitte+new Vector3(Mathf.Cos(a0)*radius,0,Mathf.Sin(a0)*radius);
   Vector3 p1=mitte+new Vector3(Mathf.Cos(a1)*radius,0,Mathf.Sin(a1)*radius);
   Dreieck(mitte,p0,p1,nn,col);
  }
 }
 public void Zylinder(Vector3 fuss,float radius,float hoehe,int seiten,Color32? farbe=null,bool deckel=true,bool unten=false){
  var col=farbe??new Color32(255,255,255,255);int n=Mathf.Max(3,seiten);
  for(int i=0;i<n;i++){
   float a0=i*Mathf.PI*2f/n,a1=(i+1)*Mathf.PI*2f/n,am=(a0+a1)*.5f;
   Vector3 p0=fuss+new Vector3(Mathf.Cos(a0)*radius,0,Mathf.Sin(a0)*radius);
   Vector3 p1=fuss+new Vector3(Mathf.Cos(a1)*radius,0,Mathf.Sin(a1)*radius);
   Vector3 q0=p0+Vector3.up*hoehe,q1=p1+Vector3.up*hoehe;
   Quad(p0,p1,q1,q0,new Vector3(Mathf.Cos(am),0,Mathf.Sin(am)).normalized,col);
  }
  if(deckel)Kreis(fuss+Vector3.up*hoehe,radius,n,col,true);
  if(unten)Kreis(fuss,radius,n,col,false);
 }
 public void Kegel(Vector3 fuss,float rUnten,float rOben,float hoehe,int seiten,Color32? farbe=null,bool deckel=true){
  var col=farbe??new Color32(255,255,255,255);int n=Mathf.Max(3,seiten);if(hoehe<=0f)return;
  for(int i=0;i<n;i++){
   float a0=i*Mathf.PI*2f/n,a1=(i+1)*Mathf.PI*2f/n,am=(a0+a1)*.5f;
   Vector3 p0=fuss+new Vector3(Mathf.Cos(a0)*rUnten,0,Mathf.Sin(a0)*rUnten);
   Vector3 p1=fuss+new Vector3(Mathf.Cos(a1)*rUnten,0,Mathf.Sin(a1)*rUnten);
   Vector3 q0=fuss+new Vector3(Mathf.Cos(a0)*rOben,hoehe,Mathf.Sin(a0)*rOben);
   Vector3 q1=fuss+new Vector3(Mathf.Cos(a1)*rOben,hoehe,Mathf.Sin(a1)*rOben);
   Vector3 nn=new Vector3(Mathf.Cos(am)*hoehe,rUnten-rOben,Mathf.Sin(am)*hoehe).normalized;
   Quad(p0,p1,q1,q0,nn,col);
  }
  if(deckel&&rOben>.001f)Kreis(fuss+Vector3.up*hoehe,rOben,n,col,true);
 }
 public void Ring(Vector3 fuss,float rAussen,float rInnen,float hoehe,int seiten,Color32? farbe=null){
  var col=farbe??new Color32(255,255,255,255);int n=Mathf.Max(3,seiten);
  float ri=Mathf.Min(rInnen,rAussen-.02f);
  for(int i=0;i<n;i++){
   float a0=i*Mathf.PI*2f/n,a1=(i+1)*Mathf.PI*2f/n,am=(a0+a1)*.5f;
   Vector3 o0=fuss+new Vector3(Mathf.Cos(a0)*rAussen,0,Mathf.Sin(a0)*rAussen);
   Vector3 o1=fuss+new Vector3(Mathf.Cos(a1)*rAussen,0,Mathf.Sin(a1)*rAussen);
   Vector3 i0=fuss+new Vector3(Mathf.Cos(a0)*ri,0,Mathf.Sin(a0)*ri);
   Vector3 i1=fuss+new Vector3(Mathf.Cos(a1)*ri,0,Mathf.Sin(a1)*ri);
   Vector3 up=Vector3.up*hoehe;
   Vector3 nA=new Vector3(Mathf.Cos(am),0,Mathf.Sin(am)).normalized;
   Quad(o0,o1,o1+up,o0+up,nA,col);
   Quad(i0,i1,i1+up,i0+up,-nA,col);
   Quad(i0+up,i1+up,o1+up,o0+up,Vector3.up,col);
   Quad(o0,o1,i1,i0,Vector3.down,col);
  }
 }
 public Mesh Fertig(string name){
  var m=new Mesh{name=name};
  m.SetVertices(punkte);m.SetNormals(normalen);m.SetUVs(0,uv);m.SetColors(farben);m.SetTriangles(dreiecke,0);m.RecalculateBounds();
  return m;
 }
}
sealed class NetzHausPalette {
 public Material stein,putz,holz,holzDunkel,holzHell,dach,schindel,metall,kupfer,messing;
 public Material tuch,tuchHell,leinen,deckeA,deckeB,stroh,laden,licht,glut,geschirr,wasser;
}
public partial class Ablauf {
 Material NetzHausKopie(NetzhausDetail bestand,Material basis,string name,Color dye,Vector4? feuer=null,float? metall=null,float? rauh=null){
  Material m;
  if(basis!=null)m=new Material(basis);
  else{var sh=Shader.Find("Standard");if(!sh)sh=Daten.Effekt("Kammer");m=new Material(sh);}
  m.name=name;
  if(m.HasProperty("_Dye"))m.SetVector("_Dye",new Vector4(dye.r,dye.g,dye.b,1f));
  else if(m.HasProperty("_Color"))m.SetColor("_Color",dye);
  if(feuer.HasValue&&m.HasProperty("_Fire"))m.SetVector("_Fire",feuer.Value);
  if(rauh.HasValue&&m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",1f-Mathf.Clamp01(rauh.Value));
  if(m.HasProperty("_Param")){var v=m.GetVector("_Param");if(metall.HasValue)v.x=metall.Value;if(rauh.HasValue)v.y=rauh.Value;m.SetVector("_Param",v);}
  bestand?.Stoff(m);
  return m;
 }
 Material NetzHausTextil(NetzhausDetail bestand,string name,Color farbe){
  var m=new Material(Daten.Effekt("Kammer")){name=name};var f=QualitySettings.activeColorSpace==ColorSpace.Linear?farbe.linear:farbe;
  m.SetVector("_Dye",new Vector4(f.r,f.g,f.b,1));m.SetVector("_Fire",Vector4.zero);m.SetVector("_Param",new Vector4(0,.98f,0,1));m.SetVector("_Maps",Vector4.zero);bestand.Stoff(m);return m;
 }
 NetzHausPalette NetzHausFarben(NetzhausDetail bestand,int art){
  Material stein=art==4?NetzBaustoff("Pflaster","Granit","Quader","Schiefer"):NetzBaustoff("Quader","Granit","Pflaster","Schiefer");
  Material putz=NetzBaustoff("Kalk","Putz","Leinen","Granit","Quader");
  Material holz=NetzBaustoff("Balken","Steg");
  Material hell=NetzBaustoff("Steg","Balken","Bretter");
  Material dach=art==3?NetzBaustoff("Schiefer","Dach","Ziegel"):NetzBaustoff("Ziegel","Dach","Schiefer");
  Material metall=NetzBaustoff("Eisen","Kupfer","Messing","Rost");
  Material kupfer=NetzBaustoff("Kupfer","Messing","Eisen","Rost");
  Material leinen=NetzBaustoff("Leinen","Tuch","Kalk","Blau");
  Material blau=NetzBaustoff("Blau","Karmin","Tuch","Leinen");
  Material licht=NetzBaustoff("Licht","Glut","Spur","Gischt");
  Material glut=NetzBaustoff("Glut","Licht","Spur","Gischt");
  var p=new NetzHausPalette();
  p.stein=stein??holz??leinen;p.putz=putz??leinen??stein;p.holz=holz??stein??leinen;
  p.holz=NetzHausKopie(bestand,holz??p.stein,"Netzhaus · Eiche",new Color(.70f,.63f,.55f),rauh:.92f);
  p.holzDunkel=NetzHausKopie(bestand,holz??p.stein,"Netzhaus · Eiche geteert",new Color(.36f,.345f,.335f),rauh:.78f);
  p.holzHell=NetzHausKopie(bestand,hell??p.holz,"Netzhaus · Eiche frisch",new Color(1.04f,.975f,.96f),rauh:.81f);
  p.dach=dach??p.holz;p.schindel=NetzHausKopie(bestand,p.dach,"Netzhaus · Schindeln",art==3?new Color(.56f,.58f,.62f):new Color(.64f,.40f,.30f),rauh:.9f);
  p.metall=NetzHausKopie(bestand,putz??metall,"Netzhaus · Schwarzstahl",new Color(.36f,.42f,.49f),metall:.67f,rauh:.56f);p.kupfer=kupfer??p.metall;
  p.messing=NetzHausKopie(bestand,p.metall,"Netzhaus · Messing",new Color(.76f,.54f,.24f),metall:.78f,rauh:.34f);
  p.tuch=NetzHausKopie(bestand,blau??leinen??p.holz,"Netzhaus · Tuch",new Color(.42f,.16f,.12f),rauh:.86f);
  p.tuchHell=NetzHausKopie(bestand,leinen??p.holz,"Netzhaus · Tuch hell",new Color(.86f,.79f,.62f),rauh:.9f);
  p.leinen=NetzHausTextil(bestand,"Netzhaus · Leinen",new Color(.48f,.43f,.34f));
  p.deckeA=NetzHausTextil(bestand,"Netzhaus · Decke blau",new Color(.24f,.27f,.25f));
  p.deckeB=NetzHausTextil(bestand,"Netzhaus · Decke warm",new Color(.38f,.26f,.18f));
  p.stroh=NetzHausKopie(bestand,leinen??p.holz,"Netzhaus · Stroh",new Color(.80f,.66f,.34f),rauh:.96f);
  Color ladenFarbe=art==3?new Color(.27f,.34f,.40f):art==2?new Color(.52f,.23f,.16f):new Color(.22f,.36f,.27f);
  p.laden=NetzHausKopie(bestand,p.holz,"Netzhaus · Läden",ladenFarbe,rauh:.8f);
  p.licht=NetzHausKopie(bestand,licht??p.leinen,"Netzhaus · Licht",new Color(.98f,.64f,.30f),new Vector4(3.6f,1.55f,.45f,0f),rauh:.5f);
  p.glut=NetzHausKopie(bestand,glut??p.holz,"Netzhaus · Glut",new Color(.96f,.30f,.08f),new Vector4(3.1f,.62f,.10f,0f),rauh:.6f);
  p.geschirr=NetzHausKopie(bestand,p.putz,"Netzhaus · Geschirr",new Color(.80f,.78f,.70f),rauh:.42f);
  p.wasser=NetzHausKopie(bestand,blau??p.holz,"Netzhaus · Wasser",new Color(.10f,.21f,.24f),metall:.05f,rauh:.18f);
  if(p.stein==null)p.stein=p.holzHell;if(p.putz==null)p.putz=p.holzHell;if(p.holz==null)p.holz=p.holzHell;
  if(p.dach==null)p.dach=p.holzHell;if(p.metall==null)p.metall=p.holzHell;if(p.kupfer==null)p.kupfer=p.metall;
  return p;
 }
 void NetzHausWurf(NetzhausDetail bestand,Transform t,string name,NetzHausNetz netz,Material stoff,bool schatten=true){
  if(netz==null||netz.Leer||stoff==null)return;
  var mesh=netz.Fertig(name);
  var o=Daten.Gruppe(name,t);
  o.AddComponent<MeshFilter>().sharedMesh=mesh;
  var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=stoff;
  r.shadowCastingMode=schatten?ShadowCastingMode.On:ShadowCastingMode.Off;
  r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
  bestand.Netz(mesh);
 }
}
}
