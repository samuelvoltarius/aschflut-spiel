using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aschflut {
// Beweglicher Schoepfvorgang am Netzbrunnen (Netzgebaeude.cs art==1).
// Lokaler Ursprung = Mitte Brunnenoberkante = Bodenanker + (0,f,0), +Y oben, +X Windenachse.
// Besitzt nur eigene Meshes (kein Primitiv, kein Collider, keine eigenen Materialien).
// arbeit 0..1 ist die Arbeitsstaerke: 0 = Leerlauf (Eimer oben), 1 = voller Schoepfzyklus.
// Wellenwinkel ist die Windendrehung um X in Grad, positiv beim Ablassen (Abwickeln),
// berechnet aus der tatsaechlichen freien Seillaenge: (L - Lruhe) / Wellenradius.
// Anschluss: new Wasserwinde(eltern, holz, eisen, seil, wasser); jeden Frame Tick(dt, arbeit);
// alte Welle mit Quaternion.Euler(Wellenwinkel,0,0) drehen; am Ende Dispose().
// Altmodell in Netzgebaeude.cs art==1: Zeilen 227-234 (Seil, Eimer, Reifen, Buegel) entfernen; Zeile 213 bleibt Brunnenwasser.
public sealed class Wasserwinde : IDisposable {
 // Netzgebaeude.cs art==1, lokale Masse ab f: Ring 0..0.90, oeffnung oben 2*0.52,
 // Wasseroberflaeche f+0.30, Schaftmitte f+1.78 mit 0.17er Vierkant.
 const float BrunnenSteinOben=0.90f;
 const float BrunnenRingInnen=0.52f;
 const float BrunnenWasserY=0.30f;
 const float SchaftMitteY=1.78f;
 const float SchaftHalb=0.085f;
 const float SeilRadius=0.012f;
 const float SeilAnkerY=SchaftMitteY-SchaftHalb-SeilRadius; // 1.683
 // Effektiver Wickelradius der Seillage auf dem Vierkantschaft (Umfang der Superellipse / 2*pi).
 const float Wellenradius=0.108f;
 const float EimerHoehe=0.34f;
 const float EimerBodenRadius=0.176f;
 const float EimerObenRadius=0.216f;
 const float EimerWand=0.016f;
 const float EimerBodenDicke=0.038f;
 const float EimerBodenUnten=0.010f;
 const float EimerBodenBrettRadius=0.165f;
 const int DaubenAnzahl=14;
 const float DaubenSpalt=0.018f;
 const float RuheBoden=0.945f; // 0.045 ueber dem Steinring
 const float TauchBoden=0.115f; // ueber dem Boden der Wasserwalze (0.10)
 const float FuellMax=BrunnenWasserY-TauchBoden; // 0.185
 const float EimerWasserMin=0.048f; // erst ueber dem Holzboden sichtbar
 const float BuegelX=0.226f;
 const float BuegelY=0.302f;
 const float BuegelHub=0.132f;
 const float AugMitte=0.144f;
 const float AugRadius=0.011f;
 const float AugRohr=0.005f;
 const float BuegelRohr=0.0105f;
 const float GreifpunktY=BuegelY+AugMitte+AugRadius; // 0.457
 const float SeilRuheLaenge=SeilAnkerY-(RuheBoden+GreifpunktY); // 0.281
 const float ZyklusSekunden=6f;
 const float P_RUHE=0.08f;
 const float P_ABLASSEN=0.34f;
 const float P_EINTAUCHEN=0.50f;
 const float P_HOCHZIEHEN=0.86f;
 const float QuerBreite=0.012f;
 const double WellenTempo=2.4;
 const int ROPE_RINGS=12;
 const int ROPE_SEITEN=9;
 const int WASSER_RINGE=4;
 const int WASSER_SEGMENTE=24;
 const int WASSER_UNTEN_START=1+WASSER_RINGE*WASSER_SEGMENTE;
 const int WASSER_OBEN_START=WASSER_UNTEN_START+WASSER_SEGMENTE;
 const int WASSER_PUNKTE=WASSER_OBEN_START+WASSER_SEGMENTE;
 const string NameWurzel="Wasserwinde";
 const string NameEimer="Wasserwinde Eimer";
 const string NameHolz="Wasserwinde Dauben";
 const string NameEisen="Wasserwinde Reifen";
 const string NameBuegel="Wasserwinde Buegel";
 const string NameWasser="Wasserwinde Eimerwasser";
 const string NameSeil="Wasserwinde Seil";
 static readonly double ZweiPiD=Math.PI*2.0;
 static int lebend;

 readonly List<Mesh> netze=new List<Mesh>();
 bool wurzelGehoert;
 bool entsorgt;
 GameObject wurzel;
 Transform eimer,buegel;
 Mesh meshSeil,meshWasser;
 MeshRenderer rendWasser;
 List<Vector3> seilPunkte,seilNormalen;
 Vector3[] wasserPunkte,wasserNormalen;
 int seilFreiStart;
 float letzteSeilLaenge=-1f,letzteSeilQuer;
 float letzteBodenY,letzteQuer,letzteFuelle,letzteUnruhe,letzteNeigung;
 float wellenwinkel;
 double phase,wellenPhase;
 int formUpdates,seilFormUpdates,dreieckeGesamt,rendererAnzahl;

 public Wasserwinde(Transform parent,Material holz,Material eisen,Material seil,Material wasser){
  if(parent==null)throw new ArgumentNullException("parent");
  try{Aufbauen(parent,holz,eisen,seil,wasser);}
  catch{Dispose();throw;}
 }

 public float Wellenwinkel{get{return wellenwinkel;}}

 public void Dispose(){
  if(entsorgt)return;
  entsorgt=true;
  if(wurzelGehoert){
   Zerstoere(wurzel);wurzelGehoert=false;lebend--;
  }
  for(int i=0;i<netze.Count;i++){
   Zerstoere(netze[i]);lebend--;
  }
  netze.Clear();
  wurzel=null;eimer=null;buegel=null;rendWasser=null;meshSeil=null;meshWasser=null;
  seilPunkte=null;seilNormalen=null;wasserPunkte=null;wasserNormalen=null;
 }

 static void Zerstoere(UnityEngine.Object o){
  if(o==null)return;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);
  else UnityEngine.Object.DestroyImmediate(o);
 }

 static Mesh NeuesMesh(string name){
  Mesh m=new Mesh();m.name=name;lebend++;return m;
 }

 void Aufbauen(Transform parent,Material holz,Material eisen,Material seilMaterial,Material wasserMaterial){
  wurzel=new GameObject(NameWurzel);wurzelGehoert=true;lebend++;wurzel.layer=parent.gameObject.layer;
  wurzel.transform.SetParent(parent,false);
  wurzel.transform.localPosition=Vector3.zero;
  wurzel.transform.localRotation=Quaternion.identity;
  wurzel.transform.localScale=Vector3.one;
  GameObject eg=new GameObject(NameEimer);eg.layer=wurzel.layer;eg.transform.SetParent(wurzel.transform,false);
  eimer=eg.transform;eimer.localPosition=Vector3.zero;eimer.localRotation=Quaternion.identity;eimer.localScale=Vector3.one;

  Mesh mHolz=BaueHolzNetz();netze.Add(mHolz);NeuesTeil(NameHolz,eimer,mHolz,holz);
  Mesh mEisen=BaueEisenNetz();netze.Add(mEisen);NeuesTeil(NameEisen,eimer,mEisen,eisen);
  Mesh mBuegel=BaueBuegelNetz();netze.Add(mBuegel);
  GameObject bg=NeuesTeil(NameBuegel,eimer,mBuegel,eisen);buegel=bg.transform;
  buegel.localPosition=new Vector3(0f,BuegelY,0f);buegel.localRotation=Quaternion.identity;buegel.localScale=Vector3.one;
  BaueSeilNetz(seilMaterial);
  BaueWasserNetz(wasserMaterial);

  MeshFilter[] filter=wurzel.GetComponentsInChildren<MeshFilter>(true);
  int tris=0;
  for(int i=0;i<filter.Length;i++)if(filter[i].sharedMesh!=null)tris+=filter[i].sharedMesh.triangles.Length/3;
  dreieckeGesamt=tris;
  rendererAnzahl=wurzel.GetComponentsInChildren<Renderer>(true).Length;
  if(rendererAnzahl>8)throw new InvalidOperationException("Wasserwinde: mehr als 8 Renderer");
  if(tris>4200)throw new InvalidOperationException("Wasserwinde: mehr als 4200 Dreiecke");
  Aktualisieren();
 }

 GameObject NeuesTeil(string name,Transform parent,Mesh mesh,Material material){
  GameObject go=new GameObject(name);go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
  go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;
  go.AddComponent<MeshFilter>().sharedMesh=mesh;
  MeshRenderer mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=material;
  mr.shadowCastingMode=ShadowCastingMode.On;mr.receiveShadows=true;
  return go;
 }

 public void Setze(float sek){
  if(entsorgt)return;
  phase=Mathf.Clamp01(sek/ZyklusSekunden);phase-=Math.Floor(phase);
  Aktualisieren();
 }
 public void Tick(float dt,float arbeit){
  if(entsorgt)return;
  if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<0f)dt=0f;
  if(dt>3600f)dt=3600f;
  if(float.IsNaN(arbeit)||float.IsInfinity(arbeit))arbeit=0f;else arbeit=Mathf.Clamp01(arbeit);
  if(dt>0f){
   if(arbeit>0f){
    phase+=((double)dt*(double)arbeit)/(double)ZyklusSekunden;
    phase-=Math.Floor(phase);
   }
   wellenPhase=(wellenPhase+(double)dt*WellenTempo)%ZweiPiD;
   if(wellenPhase<0.0)wellenPhase+=ZweiPiD;
  }
  Aktualisieren();
 }

 void Aktualisieren(){
  if(entsorgt||wurzel==null||eimer==null)return;
  float p=(float)phase;
  float y=RuheBoden,b=0f,fuell=0f,unruhe=0f,neigung=0f;
  if(p<P_RUHE){
   y=RuheBoden;
  }else if(p<P_ABLASSEN){
   float u=(p-P_RUHE)/(P_ABLASSEN-P_RUHE);
   y=Mathf.Lerp(RuheBoden,TauchBoden,Glatt(u));
   b=QuerVersatz(u,.35f);
   fuell=Mathf.Clamp(BrunnenWasserY-y,0f,FuellMax);
   unruhe=.010f*Mathf.Sin(Mathf.PI*u);
   neigung=.005f*Mathf.Sin(Mathf.PI*u)*Mathf.Sin(2f*Mathf.PI*u);
  }else if(p<P_EINTAUCHEN){
   float u=(p-P_ABLASSEN)/(P_EINTAUCHEN-P_ABLASSEN);
   y=TauchBoden;fuell=FuellMax;
   unruhe=.009f*Mathf.Sin(Mathf.PI*u);
   neigung=.005f*Mathf.Sin(Mathf.PI*u)*Mathf.Sin(2f*Mathf.PI*u+.5f);
  }else if(p<P_HOCHZIEHEN){
   float u=(p-P_EINTAUCHEN)/(P_HOCHZIEHEN-P_EINTAUCHEN);
   y=Mathf.Lerp(TauchBoden,RuheBoden,Glatt(u));
   b=QuerVersatz(u,1.15f);
   fuell=FuellMax;
   unruhe=.010f*Mathf.Sin(Mathf.PI*u);
   neigung=.006f*Mathf.Sin(Mathf.PI*u)*Mathf.Sin(2f*Mathf.PI*u+.7f);
  }else{
   float u=(p-P_HOCHZIEHEN)/(1f-P_HOCHZIEHEN);
   y=RuheBoden;
   if(u<=.30f)fuell=FuellMax;
   else fuell=FuellMax*(1f-Glatt(Mathf.Clamp01((u-.30f)/.70f)));
   unruhe=.0025f*Mathf.Sin(Mathf.PI*u);
  }
  eimer.localPosition=new Vector3(0f,y,b);
  eimer.localRotation=Quaternion.identity;
  letzteBodenY=y;letzteQuer=b;

  Vector3 anker=new Vector3(0f,SeilAnkerY,0f);
  Vector3 griff=new Vector3(0f,y+GreifpunktY,b);
  float laenge=Vector3.Distance(anker,griff);
  float delta=laenge-SeilRuheLaenge;
  if(Mathf.Abs(delta)<1e-6f)delta=0f;
  wellenwinkel=delta/Wellenradius*Mathf.Rad2Deg;
  bool seilGeaendert=letzteSeilLaenge<0f||Mathf.Abs(laenge-letzteSeilLaenge)>1e-6f||Mathf.Abs(b-letzteSeilQuer)>1e-6f;
  if(seilGeaendert){
   SchreibeSeil(anker,griff,wellenwinkel);
   if(meshSeil!=null){
    meshSeil.SetVertices(seilPunkte);meshSeil.SetNormals(seilNormalen);meshSeil.RecalculateBounds();
    seilFormUpdates++;
   }
   letzteSeilLaenge=laenge;letzteSeilQuer=b;
  }
  SetzeWasser(fuell,unruhe,neigung);
 }

 static float Glatt(float u){u=Mathf.Clamp01(u);return u*u*(3f-2f*u);}

 static float QuerVersatz(float u,float verschiebung){
  if(u<=0f||u>=1f)return 0f;
  return QuerBreite*Mathf.Sin(Mathf.PI*u)*Mathf.Sin(2f*Mathf.PI*u+verschiebung);
 }

 static float RausNominal(float y){return Mathf.Lerp(EimerBodenRadius,EimerObenRadius,Mathf.Clamp01(y/EimerHoehe));}
 static float DaubenFaktor(int i){return 1f+.006f*Mathf.Sin(i*2.31f+.7f);}
 static float DaubenHoehe(int i){return EimerHoehe+.003f*Mathf.Sin(i*1.73f+.4f);}
 static float HoopInnen(float y){return RausNominal(y)*1.006f+.0015f;}
 static float HoopAussen(float y){return HoopInnen(y)+.0065f;}
 static float WasserRadius(float y){return RausNominal(y)-EimerWand-.003f;}
 static Vector3 ZylP(float r,float winkel,float y){return new Vector3(Mathf.Cos(winkel)*r,y,Mathf.Sin(winkel)*r);}

 static void SchreibeSeilInListen(List<Vector3> punkte,List<Vector3> normalen,int start,Vector3 a,Vector3 b,float winkelGrad){
  Vector3 d=b-a;float len=d.magnitude;if(len<1e-6f)return;
  Vector3 achse=d/len;
  Vector3 u=Vector3.right-achse*Vector3.Dot(Vector3.right,achse);
  if(u.sqrMagnitude<1e-8f)u=Vector3.forward;
  u.Normalize();
  Vector3 v=Vector3.Cross(achse,u).normalized;
  float twist=winkelGrad*Mathf.Deg2Rad*1.4f;
  int idx=start;
  for(int r=0;r<ROPE_RINGS;r++){
   float t=r/(float)(ROPE_RINGS-1);
   Vector3 c=a+d*t;
   for(int s=0;s<ROPE_SEITEN;s++){
    float w=2f*Mathf.PI*s/ROPE_SEITEN;
    Vector3 radial=Mathf.Cos(w)*u+Mathf.Sin(w)*v;
    float wulst=1f+.16f*Mathf.Cos(3f*w+15f*t+twist);
    punkte[idx]=c+radial*(SeilRadius*wulst);
    normalen[idx]=radial;
    idx++;
   }
  }
 }

 void SchreibeSeil(Vector3 a,Vector3 b,float winkelGrad){
  if(seilPunkte==null||seilNormalen==null)return;
  SchreibeSeilInListen(seilPunkte,seilNormalen,seilFreiStart,a,b,winkelGrad);
 }

 void SetzeWasser(float fuell,float unruhe,float neigung){
  letzteFuelle=fuell;letzteUnruhe=unruhe;letzteNeigung=neigung;
  bool sicht=fuell>EimerWasserMin;
  if(rendWasser!=null&&rendWasser.enabled!=sicht)rendWasser.enabled=sicht;
  if(!sicht||meshWasser==null)return;
  FuelleWasserArray(fuell,unruhe,neigung,(float)wellenPhase);
  meshWasser.SetVertices(wasserPunkte);
  meshWasser.SetNormals(wasserNormalen);
  meshWasser.RecalculateBounds();
  formUpdates++;
 }

 static int WasserTopIndex(int ring,int seite){return 1+(ring-1)*WASSER_SEGMENTE+seite;}

 static float WasserWelleH(float x,float z,float R,float stand,float unruhe,float neigung,float phaseW){
  float r=Mathf.Sqrt(x*x+z*z);float norm=r/R;float th=r>1e-6f?Mathf.Atan2(z,x):0f;
  float ring=.62f*Mathf.Sin(3f*th+2f*phaseW+2.2f*norm)+.38f*Mathf.Sin(5f*th-3f*phaseW+1.3f);
  return stand+unruhe*ring*norm+neigung*(x/R)*norm;
 }

 void FuelleWasserArray(float stand,float unruhe,float neigung,float phaseW){
  float R=WasserRadius(stand);
  wasserPunkte[0]=new Vector3(0f,stand,0f);wasserNormalen[0]=Vector3.up;
  float eps=.004f;
  for(int k=1;k<=WASSER_RINGE;k++){
   float rf=k/(float)WASSER_RINGE;
   for(int s=0;s<WASSER_SEGMENTE;s++){
    float th=2f*Mathf.PI*s/WASSER_SEGMENTE;
    float x=Mathf.Cos(th)*R*rf,z=Mathf.Sin(th)*R*rf;
    float y=WasserWelleH(x,z,R,stand,unruhe,neigung,phaseW);
    float dx=(WasserWelleH(x+eps,z,R,stand,unruhe,neigung,phaseW)-WasserWelleH(x-eps,z,R,stand,unruhe,neigung,phaseW))/(2f*eps);
    float dz=(WasserWelleH(x,z+eps,R,stand,unruhe,neigung,phaseW)-WasserWelleH(x,z-eps,R,stand,unruhe,neigung,phaseW))/(2f*eps);
    int idx=WasserTopIndex(k,s);
    wasserPunkte[idx]=new Vector3(x,y,z);
    wasserNormalen[idx]=new Vector3(-dx,1f,-dz).normalized;
    if(k==WASSER_RINGE){
     int si=WASSER_OBEN_START+s;
     wasserPunkte[si]=new Vector3(x,y,z);
     wasserNormalen[si]=new Vector3(Mathf.Cos(th),0f,Mathf.Sin(th));
    }
   }
  }
 }

 void BaueWasserNetz(Material material){
  wasserPunkte=new Vector3[WASSER_PUNKTE];wasserNormalen=new Vector3[WASSER_PUNKTE];
  float yU=EimerBodenDicke+.002f;float rU=WasserRadius(yU);
  for(int s=0;s<WASSER_SEGMENTE;s++){
   float th=2f*Mathf.PI*s/WASSER_SEGMENTE;
   float cs=Mathf.Cos(th),sn=Mathf.Sin(th);
   wasserPunkte[WASSER_UNTEN_START+s]=new Vector3(cs*rU,yU,sn*rU);
   wasserNormalen[WASSER_UNTEN_START+s]=new Vector3(cs,0f,sn);
  }
  FuelleWasserArray(FuellMax,0f,0f,0f);
  List<int> tri=new List<int>();
  for(int s=0;s<WASSER_SEGMENTE;s++){
   int s2=(s+1)%WASSER_SEGMENTE;
   DreieckMit(tri,wasserPunkte,0,WasserTopIndex(1,s),WasserTopIndex(1,s2),Vector3.up);
  }
  for(int k=1;k<WASSER_RINGE;k++)for(int s=0;s<WASSER_SEGMENTE;s++){
   int s2=(s+1)%WASSER_SEGMENTE;
   ViereckMit(tri,wasserPunkte,WasserTopIndex(k,s),WasserTopIndex(k,s2),WasserTopIndex(k+1,s2),WasserTopIndex(k+1,s),Vector3.up);
  }
  for(int s=0;s<WASSER_SEGMENTE;s++){
   int s2=(s+1)%WASSER_SEGMENTE;
   float am=2f*Mathf.PI*(s+.5f)/WASSER_SEGMENTE;
   Vector3 rad=new Vector3(Mathf.Cos(am),0f,Mathf.Sin(am));
   ViereckMit(tri,wasserPunkte,WASSER_UNTEN_START+s,WASSER_UNTEN_START+s2,WASSER_OBEN_START+s2,WASSER_OBEN_START+s,rad);
  }
  meshWasser=NeuesMesh(NameWasser);netze.Add(meshWasser);
  meshWasser.SetVertices(wasserPunkte);meshWasser.SetNormals(wasserNormalen);meshWasser.SetTriangles(tri,0);
  Vector2[] uv=new Vector2[WASSER_PUNKTE];
  for(int i=0;i<WASSER_PUNKTE;i++)uv[i]=new Vector2(wasserPunkte[i].x,wasserPunkte[i].z);
  meshWasser.SetUVs(0,uv);meshWasser.RecalculateBounds();
  GameObject go=NeuesTeil(NameWasser,eimer,meshWasser,material);
  rendWasser=go.GetComponent<MeshRenderer>();
  rendWasser.shadowCastingMode=ShadowCastingMode.Off;rendWasser.receiveShadows=true;rendWasser.enabled=false;
 }

 static void DreieckMit(List<int> tri,Vector3[] p,int ia,int ib,int ic,Vector3 aussen){
  Vector3 cr=Vector3.Cross(p[ib]-p[ia],p[ic]-p[ia]);
  if(Vector3.Dot(cr,aussen)<0f){int t=ib;ib=ic;ic=t;}
  tri.Add(ia);tri.Add(ib);tri.Add(ic);
 }

 static void ViereckMit(List<int> tri,Vector3[] p,int ia,int ib,int ic,int id,Vector3 aussen){
  Vector3 cr=Vector3.Cross(p[ib]-p[ia],p[ic]-p[ia]);
  if(Vector3.Dot(cr,aussen)<0f){int t=ib;ib=id;id=t;}
  tri.Add(ia);tri.Add(ib);tri.Add(ic);tri.Add(ia);tri.Add(ic);tri.Add(id);
 }

 Mesh BaueHolzNetz(){
  Bau b=new Bau();
  for(int i=0;i<DaubenAnzahl;i++){
   float mitte=2f*Mathf.PI*i/DaubenAnzahl;
   float halb=(2f*Mathf.PI/DaubenAnzahl-DaubenSpalt)*.5f;
   float aL=mitte-halb,aM=mitte,aR=mitte+halb;
   float hTop=DaubenHoehe(i),rf=DaubenFaktor(i);
   float[] winkel={aL,aM,aR};
   for(int k=0;k<2;k++){
    float u0=winkel[k],u1=winkel[k+1],um=(u0+u1)*.5f;
    Vector3 rad=new Vector3(Mathf.Cos(um),0f,Mathf.Sin(um));
    float rbo=RausNominal(0f)*rf,rto=RausNominal(hTop)*rf,rbiIn=rbo-EimerWand,rtiIn=rto-EimerWand;
    b.Flaeche(ZylP(rbo,u0,0f),ZylP(rbo,u1,0f),ZylP(rto,u1,hTop),ZylP(rto,u0,hTop),rad);
    b.Flaeche(ZylP(rbiIn,u0,0f),ZylP(rbiIn,u1,0f),ZylP(rtiIn,u1,hTop),ZylP(rtiIn,u0,hTop),-rad);
   }
   float rb=RausNominal(0f)*rf,rt=RausNominal(hTop)*rf,rbi=rb-EimerWand,rti=rt-EimerWand;
   Vector3 tanL=new Vector3(-Mathf.Sin(aL),0f,Mathf.Cos(aL));
   Vector3 tanR=new Vector3(-Mathf.Sin(aR),0f,Mathf.Cos(aR));
   b.Flaeche(ZylP(rb,aL,0f),ZylP(rt,aL,hTop),ZylP(rti,aL,hTop),ZylP(rbi,aL,0f),-tanL);
   b.Flaeche(ZylP(rb,aR,0f),ZylP(rt,aR,hTop),ZylP(rti,aR,hTop),ZylP(rbi,aR,0f),tanR);
   b.Flaeche(ZylP(rt,aL,hTop),ZylP(rt,aR,hTop),ZylP(rti,aR,hTop),ZylP(rti,aL,hTop),Vector3.up);
   b.Flaeche(ZylP(rb,aL,0f),ZylP(rb,aR,0f),ZylP(rbi,aR,0f),ZylP(rbi,aL,0f),Vector3.down);
  }
  int seg=16;
  Vector3 untenMitte=new Vector3(0f,EimerBodenUnten,0f),obenMitte=new Vector3(0f,EimerBodenDicke,0f);
  for(int s=0;s<seg;s++){
   float a0=2f*Mathf.PI*s/seg,a1=2f*Mathf.PI*(s+1)/seg;
   Vector3 p0u=ZylP(EimerBodenBrettRadius,a0,EimerBodenUnten),p1u=ZylP(EimerBodenBrettRadius,a1,EimerBodenUnten);
   Vector3 p0o=ZylP(EimerBodenBrettRadius,a0,EimerBodenDicke),p1o=ZylP(EimerBodenBrettRadius,a1,EimerBodenDicke);
   b.Dreieck(obenMitte,p0o,p1o,Vector3.up);
   b.Dreieck(untenMitte,p0u,p1u,Vector3.down);
   float am=(a0+a1)*.5f;Vector3 rad=new Vector3(Mathf.Cos(am),0f,Mathf.Sin(am));
   b.Flaeche(p0u,p1u,p1o,p0o,rad);
  }
  return b.Fertig(NameHolz);
 }

 static void Band(Bau b,float yMitte,float hoehe,int seg){
  float y0=yMitte-hoehe*.5f,y1=yMitte+hoehe*.5f;
  float i0=HoopInnen(y0),i1=HoopInnen(y1),a0=HoopAussen(y0),a1=HoopAussen(y1);
  for(int s=0;s<seg;s++){
   float t0=2f*Mathf.PI*s/seg,t1=2f*Mathf.PI*(s+1)/seg,tm=(t0+t1)*.5f;
   Vector3 rad=new Vector3(Mathf.Cos(tm),0f,Mathf.Sin(tm));
   b.Flaeche(ZylP(a0,t0,y0),ZylP(a0,t1,y0),ZylP(a1,t1,y1),ZylP(a1,t0,y1),rad);
   b.Flaeche(ZylP(i0,t0,y0),ZylP(i0,t1,y0),ZylP(i1,t1,y1),ZylP(i1,t0,y1),-rad);
   b.Flaeche(ZylP(i1,t0,y1),ZylP(i1,t1,y1),ZylP(a1,t1,y1),ZylP(a1,t0,y1),Vector3.up);
   b.Flaeche(ZylP(i0,t0,y0),ZylP(i0,t1,y0),ZylP(a0,t1,y0),ZylP(a0,t0,y0),Vector3.down);
  }
 }

 static void Niete(Bau b,Vector3 c,Vector3 n,float r,float h){
  Vector3 nn=n.normalized;
  Vector3 t=Vector3.Cross(Vector3.up,nn);if(t.sqrMagnitude<.01f)t=Vector3.right;t.Normalize();
  Vector3 u=Vector3.Cross(nn,t).normalized;
  Vector3 nt=(nn+t*.8f).normalized,nu=(nn+u*.8f).normalized;
  int top=b.Punkt(c+nn*h,nn),bot=b.Punkt(c-nn*h,-nn);
  int[] ring=new int[4];
  ring[0]=b.Punkt(c+t*r,nt);
  ring[1]=b.Punkt(c+u*r,nu);
  ring[2]=b.Punkt(c-t*r,(nn-t*.8f).normalized);
  ring[3]=b.Punkt(c-u*r,(nn-u*.8f).normalized);
  for(int j=0;j<4;j++){
   int a=ring[j],d=ring[(j+1)%4];
   b.DreieckIdx(top,a,d,b.normalen[top]+b.normalen[a]+b.normalen[d]);
   b.DreieckIdx(bot,a,d,b.normalen[bot]+b.normalen[a]+b.normalen[d]);
  }
 }

 static void Kasten(Bau b,Vector3 mitte,Vector3 halb,Quaternion q){
  Vector3 X=q*new Vector3(halb.x,0f,0f),Y=q*new Vector3(0f,halb.y,0f),Z=q*new Vector3(0f,0f,halb.z);
  b.Flaeche(mitte+X-Y-Z,mitte+X+Y-Z,mitte+X+Y+Z,mitte+X-Y+Z,q*Vector3.right);
  b.Flaeche(mitte-X-Y-Z,mitte-X+Y-Z,mitte-X+Y+Z,mitte-X-Y+Z,q*Vector3.left);
  b.Flaeche(mitte+Y-X-Z,mitte+Y+X-Z,mitte+Y+X+Z,mitte+Y-X+Z,q*Vector3.up);
  b.Flaeche(mitte-Y-X-Z,mitte-Y+X-Z,mitte-Y+X+Z,mitte-Y-X+Z,q*Vector3.down);
  b.Flaeche(mitte+Z-X-Y,mitte+Z+X-Y,mitte+Z+X+Y,mitte+Z-X+Y,q*Vector3.forward);
  b.Flaeche(mitte-Z-X-Y,mitte-Z+X-Y,mitte-Z+X+Y,mitte-Z-X+Y,q*Vector3.back);
 }

 static void ZylinderX(Bau b,Vector3 mitte,float radius,float halb,int seiten){
  int[] li=new int[seiten];int[] ri=new int[seiten];
  for(int j=0;j<seiten;j++){
   float a=2f*Mathf.PI*j/seiten;Vector3 nrm=new Vector3(0f,Mathf.Cos(a),Mathf.Sin(a));
   li[j]=b.Punkt(mitte-Vector3.right*halb+nrm*radius,nrm);
   ri[j]=b.Punkt(mitte+Vector3.right*halb+nrm*radius,nrm);
  }
  for(int j=0;j<seiten;j++){
   int j2=(j+1)%seiten;
   Vector3 aussen=b.normalen[li[j]]+b.normalen[li[j2]];
   b.ViereckIdx(li[j],li[j2],ri[j2],ri[j],aussen);
  }
  int cl=b.Punkt(mitte-Vector3.right*halb,-Vector3.right);
  int cr=b.Punkt(mitte+Vector3.right*halb,Vector3.right);
  for(int j=0;j<seiten;j++){
   int j2=(j+1)%seiten;
   b.DreieckIdx(cl,li[j],li[j2],-Vector3.right);
   b.DreieckIdx(cr,ri[j],ri[j2],Vector3.right);
  }
 }

 Mesh BaueEisenNetz(){
  Bau b=new Bau();
  float[] hoehen={.083f,.257f};
  for(int h=0;h<2;h++){
   float ym=hoehen[h];Band(b,ym,.032f,24);
   float ra=HoopAussen(ym);
   for(int k=0;k<12;k++){
    float th=(k+.5f)*(2f*Mathf.PI/12f)+(h == 0 ? .17f : 0f);
    Vector3 nrm=new Vector3(Mathf.Cos(th),0f,Mathf.Sin(th));
    Niete(b,nrm*(ra-.001f)+new Vector3(0f,ym,0f),nrm,.005f,.0032f);
   }
  }
  for(int s=-1;s<=1;s+=2){
   Quaternion q=Quaternion.Euler(0f,0f,-s*6.7f);
   Kasten(b,new Vector3(s*.219f,.309f,0f),new Vector3(.006f,.030f,.020f),q);
   ZylinderX(b,new Vector3(s*BuegelX,BuegelY,0f),.014f,.006f,10);
  }
  return b.Fertig(NameEisen);
 }

 static void RohrOffen(Bau b,Vector3[] pfad,int seiten,float radius,bool kappen){
  int n=pfad.Length;if(n<2)return;
  Vector3[] tang=new Vector3[n];
  for(int i=0;i<n;i++){
   Vector3 d;
   if(i==0)d=pfad[1]-pfad[0];
   else if(i==n-1)d=pfad[n-1]-pfad[n-2];
   else d=pfad[i+1]-pfad[i-1];
   tang[i]=d.normalized;
  }
  int[] start=new int[n];Vector3 prevU=Vector3.zero;
  for(int i=0;i<n;i++){
   Vector3 t=tang[i],u;
   if(i==0){
    Vector3 hilf=Mathf.Abs(t.z)<.9f?Vector3.forward:Vector3.up;
    u=Vector3.Cross(t,hilf);
   }else{
    u=prevU-t*Vector3.Dot(prevU,t);
    if(u.sqrMagnitude<1e-8f){
     Vector3 hilf=Mathf.Abs(t.z)<.9f?Vector3.forward:Vector3.up;
     u=Vector3.Cross(t,hilf);
    }
   }
   u.Normalize();
   Vector3 v=Vector3.Cross(t,u).normalized;prevU=u;
   start[i]=b.punkte.Count;
   for(int j=0;j<seiten;j++){
    float a=2f*Mathf.PI*j/seiten;
    Vector3 nrm=Mathf.Cos(a)*u+Mathf.Sin(a)*v;
    b.Punkt(pfad[i]+nrm*radius,nrm);
   }
  }
  for(int i=0;i<n-1;i++)for(int j=0;j<seiten;j++){
   int j2=(j+1)%seiten;
   int ia=start[i]+j,ib=start[i+1]+j,ic=start[i+1]+j2,id=start[i]+j2;
   Vector3 aussen=b.normalen[ia]+b.normalen[ib]+b.normalen[ic]+b.normalen[id];
   b.ViereckIdx(ia,ib,ic,id,aussen);
  }
  if(kappen){
   Vector3 n0=-tang[0];
   int c0=b.Punkt(pfad[0],n0);
   for(int j=0;j<seiten;j++)b.DreieckIdx(c0,start[0]+j,start[0]+(j+1)%seiten,n0);
   int last=n-1;Vector3 n1=tang[last];
   int c1=b.Punkt(pfad[last],n1);
   for(int j=0;j<seiten;j++)b.DreieckIdx(c1,start[last]+j,start[last]+(j+1)%seiten,n1);
  }
 }

 static void TorusXY(Bau b,Vector3 mitte,float R,float rohr,int seg,int seiten){
  int[,] idx=new int[seg,seiten];
  for(int i=0;i<seg;i++){
   float phi=2f*Mathf.PI*i/seg;
   Vector3 er=new Vector3(Mathf.Cos(phi),Mathf.Sin(phi),0f),ez=Vector3.forward;
   Vector3 c=mitte+er*R;
   for(int j=0;j<seiten;j++){
    float a=2f*Mathf.PI*j/seiten;
    Vector3 nrm=er*Mathf.Cos(a)+ez*Mathf.Sin(a);
    idx[i,j]=b.Punkt(c+nrm*rohr,nrm);
   }
  }
  for(int i=0;i<seg;i++){
   int i2=(i+1)%seg;
   for(int j=0;j<seiten;j++){
    int j2=(j+1)%seiten;
    int ia=idx[i,j],ib=idx[i2,j],ic=idx[i2,j2],id=idx[i,j2];
    Vector3 aussen=b.normalen[ia]+b.normalen[ib]+b.normalen[ic]+b.normalen[id];
    b.ViereckIdx(ia,ib,ic,id,aussen);
   }
  }
 }

 Mesh BaueBuegelNetz(){
  Bau b=new Bau();
  int seg=20;Vector3[] pfad=new Vector3[seg+1];
  for(int i=0;i<=seg;i++){
   float t=i/(float)seg;
   pfad[i]=new Vector3(-BuegelX+2f*BuegelX*t,BuegelHub*Mathf.Sin(Mathf.PI*t),0f);
  }
  RohrOffen(b,pfad,6,BuegelRohr,true);
  TorusXY(b,new Vector3(0f,AugMitte,0f),AugRadius,AugRohr,14,6);
  return b.Fertig(NameBuegel);
 }

 void BaueSeilNetz(Material material){
  Bau b=new Bau();
  int wseg=36;Vector3[] pfad=new Vector3[wseg+1];
  for(int i=0;i<=wseg;i++){
   float t=i/(float)wseg;
   double theta=-Math.PI*.5-2.0*Math.PI*2.0*(1.0-t);
   float cs=(float)Math.Cos(theta),sn=(float)Math.Sin(theta);
   float basis=SchaftHalb+SeilRadius;
   float rr=basis*(float)Math.Pow((float)(Math.Pow(Math.Abs(cs),4.0)+Math.Pow(Math.Abs(sn),4.0)),-.25);
   float x=Mathf.Lerp(-.042f,0f,t);
   pfad[i]=new Vector3(x,SchaftMitteY+rr*sn,rr*cs);
  }
  pfad[wseg]=new Vector3(0f,SeilAnkerY,0f);
  RohrOffen(b,pfad,6,SeilRadius,true);
  seilFreiStart=b.punkte.Count;
  for(int r=0;r<ROPE_RINGS;r++)for(int s=0;s<ROPE_SEITEN;s++)b.Punkt(Vector3.zero,Vector3.up);
  seilPunkte=b.punkte;seilNormalen=b.normalen;
  Vector3 anker=new Vector3(0f,SeilAnkerY,0f);
  Vector3 griff=new Vector3(0f,RuheBoden+GreifpunktY,0f);
  SchreibeSeilInListen(seilPunkte,seilNormalen,seilFreiStart,anker,griff,0f);
  for(int r=0;r<ROPE_RINGS-1;r++)for(int s=0;s<ROPE_SEITEN;s++){
   int s2=(s+1)%ROPE_SEITEN;
   int i0=seilFreiStart+r*ROPE_SEITEN+s;
   int i1=seilFreiStart+r*ROPE_SEITEN+s2;
   int i2=seilFreiStart+(r+1)*ROPE_SEITEN+s2;
   int i3=seilFreiStart+(r+1)*ROPE_SEITEN+s;
   Vector3 aussen=seilNormalen[i0]+seilNormalen[i1]+seilNormalen[i2]+seilNormalen[i3];
   b.ViereckIdx(i0,i1,i2,i3,aussen);
  }
  meshSeil=b.Fertig(NameSeil);netze.Add(meshSeil);
  NeuesTeil(NameSeil,wurzel.transform,meshSeil,material);
 }

 // ------------------------------------------------------------------ eigene Netzbauhilfe
 sealed class Bau {
  public readonly List<Vector3> punkte=new List<Vector3>();
  public readonly List<Vector3> normalen=new List<Vector3>();
  public readonly List<Vector2> uv=new List<Vector2>();
  public readonly List<int> dreiecke=new List<int>();

  static Vector2 Uv(Vector3 p,Vector3 n){
   float ax=Mathf.Abs(n.x),ay=Mathf.Abs(n.y),az=Mathf.Abs(n.z);
   if(ay>=ax&&ay>=az)return new Vector2(p.x,p.z);
   if(ax>=az)return new Vector2(p.z,p.y);
   return new Vector2(p.x,p.y);
  }

  public int Punkt(Vector3 p,Vector3 n){
   int i=punkte.Count;punkte.Add(p);normalen.Add(n);uv.Add(Uv(p,n));return i;
  }

  public void DreieckIdx(int ia,int ib,int ic,Vector3 aussen){
   Vector3 cr=Vector3.Cross(punkte[ib]-punkte[ia],punkte[ic]-punkte[ia]);
   if(Vector3.Dot(cr,aussen)<0f){int t=ib;ib=ic;ic=t;}
   dreiecke.Add(ia);dreiecke.Add(ib);dreiecke.Add(ic);
  }

  public void ViereckIdx(int ia,int ib,int ic,int id,Vector3 aussen){
   Vector3 cr=Vector3.Cross(punkte[ib]-punkte[ia],punkte[ic]-punkte[ia]);
   if(Vector3.Dot(cr,aussen)<0f){int t=ib;ib=id;id=t;}
   dreiecke.Add(ia);dreiecke.Add(ib);dreiecke.Add(ic);
   dreiecke.Add(ia);dreiecke.Add(ic);dreiecke.Add(id);
  }

  public void Dreieck(Vector3 a,Vector3 b,Vector3 c,Vector3 aussen){
   Vector3 cr=Vector3.Cross(b-a,c-a);
   if(Vector3.Dot(cr,aussen)<0f){Vector3 t=b;b=c;c=t;cr=Vector3.Cross(b-a,c-a);}
   Vector3 n=cr.sqrMagnitude>1e-16f?cr.normalized:aussen.normalized;
   int i=Punkt(a,n);Punkt(b,n);Punkt(c,n);
   dreiecke.Add(i);dreiecke.Add(i+1);dreiecke.Add(i+2);
  }

  public void Flaeche(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 aussen){
   Vector3 cr=Vector3.Cross(b-a,c-a);
   if(Vector3.Dot(cr,aussen)<0f){Vector3 t=b;b=d;d=t;cr=Vector3.Cross(b-a,c-a);}
   Vector3 n=cr.sqrMagnitude>1e-16f?cr.normalized:aussen.normalized;
   int i=Punkt(a,n);Punkt(b,n);Punkt(c,n);Punkt(d,n);
   dreiecke.Add(i);dreiecke.Add(i+1);dreiecke.Add(i+2);
   dreiecke.Add(i);dreiecke.Add(i+2);dreiecke.Add(i+3);
  }

  public Mesh Fertig(string name){
   Mesh m=NeuesMesh(name);
   m.SetVertices(punkte);m.SetNormals(normalen);m.SetUVs(0,uv);m.SetTriangles(dreiecke,0);m.RecalculateBounds();
   return m;
  }
 }

 // ------------------------------------------------------------------ Pruefung
 static void Muss(bool ok,string was){
  if(!ok)throw new InvalidOperationException("Wasserwinde: "+was);
 }

 static string F3(float x){return x.ToString("F3",CultureInfo.InvariantCulture);}

 static Material PruefStoff(string name,Color farbe){
  Shader sh=Shader.Find("Standard");
  if(sh==null)sh=Shader.Find("Unlit/Color");
  if(sh==null)sh=Shader.Find("Sprites/Default");
  if(sh==null)return null;
  Material m=new Material(sh);m.name=name;
  if(m.HasProperty("_Color"))m.color=farbe;
  return m;
 }

 static Mesh FindeMesh(Wasserwinde w,string name){
  if(w==null||w.wurzel==null)return null;
  MeshFilter[] fs=w.wurzel.GetComponentsInChildren<MeshFilter>(true);
  for(int i=0;i<fs.Length;i++)if(fs[i].gameObject.name==name)return fs[i].sharedMesh;
  return null;
 }

 static bool NaheAmNetz(Mesh m,Vector3 ziel,float tol){
  Vector3[] vs=m.vertices;float t2=tol*tol;
  for(int i=0;i<vs.Length;i++)if((vs[i]-ziel).sqrMagnitude<=t2)return true;
  return false;
 }

 static void PruefeMaterialien(Wasserwinde w,Material holz,Material eisen,Material seil,Material wasser){
  Renderer[] rs=w.wurzel.GetComponentsInChildren<Renderer>(true);
  for(int i=0;i<rs.Length;i++){
   Renderer r=rs[i];Material[] ms=r.sharedMaterials;
   Material erwartet=null;string n=r.gameObject.name;
   if(n==NameHolz)erwartet=holz;
   else if(n==NameEisen||n==NameBuegel)erwartet=eisen;
   else if(n==NameSeil)erwartet=seil;
   else if(n==NameWasser)erwartet=wasser;
   else Muss(false,"unerwarteter Renderer "+n);
   if(ms.Length==0&&erwartet==null)continue;
   Muss(ms.Length==1,n+": Materialslots "+ms.Length);
   Muss(ms[0]==erwartet,n+": Material nicht unveraendert durchgereicht");
  }
 }

 static void PruefeGeometrie(Wasserwinde w){
  Renderer[] rs=w.wurzel.GetComponentsInChildren<Renderer>(true);
  MeshFilter[] fs=w.wurzel.GetComponentsInChildren<MeshFilter>(true);
  Muss(rs.Length==fs.Length&&rs.Length==w.rendererAnzahl&&rs.Length>=4&&rs.Length<=8,"Rendererzahl "+rs.Length);
  Muss(w.wurzel.GetComponentsInChildren<Collider>(true).Length==0,"Collider vorhanden");
  Muss(w.wurzel.GetComponentsInChildren<Rigidbody>(true).Length==0,"Rigidbody vorhanden");
  HashSet<Mesh> gesehen=new HashSet<Mesh>();int tris=0;
  for(int i=0;i<fs.Length;i++){
   Mesh m=fs[i].sharedMesh;
   Muss(m!=null,fs[i].gameObject.name+": Mesh fehlt");
   Muss(gesehen.Add(m),fs[i].gameObject.name+": Mesh mehrfach verwendet");
   Muss(m.name.StartsWith("Wasserwinde"),fs[i].gameObject.name+": fremdes Mesh");
   Vector3[] vs=m.vertices;int[] ix=m.triangles;
   Muss(vs.Length>0&&ix.Length>0&&ix.Length%3==0,fs[i].gameObject.name+": leeres Netz");
   for(int k=0;k<vs.Length;k++)Muss(!float.IsNaN(vs[k].x)&&!float.IsNaN(vs[k].y)&&!float.IsNaN(vs[k].z)&&!float.IsInfinity(vs[k].x)&&!float.IsInfinity(vs[k].y)&&!float.IsInfinity(vs[k].z),fs[i].gameObject.name+": ungueltiger Eckpunkt");
   for(int k=0;k<ix.Length;k+=3){
    Vector3 a=vs[ix[k]],b=vs[ix[k+1]],c=vs[ix[k+2]];
    Muss(Vector3.Cross(b-a,c-a).sqrMagnitude>1e-14f,fs[i].gameObject.name+": entartetes Dreieck");
   }
   tris+=ix.Length/3;
  }
  Muss(tris==w.dreieckeGesamt&&tris<=4200&&tris>=1200,"Dreiecke "+tris);

  Muss(w.eimer!=null&&w.eimer.parent==w.wurzel.transform,"Eimer nicht unter Wurzel");
  Muss(w.buegel!=null&&w.buegel.parent==w.eimer,"Buegel nicht am Eimer");
  Muss((w.buegel.localPosition-new Vector3(0f,BuegelY,0f)).sqrMagnitude<1e-8f,"Buegellager verschoben");

  Mesh mHolz=FindeMesh(w,NameHolz),mEisen=FindeMesh(w,NameEisen),mBuegel=FindeMesh(w,NameBuegel),mSeil=FindeMesh(w,NameSeil),mWasser=FindeMesh(w,NameWasser);
  Muss(mHolz!=null&&mEisen!=null&&mBuegel!=null&&mSeil!=null&&mWasser!=null,"eines der fuenf eigenen Netze fehlt");

  Vector3[] vh=mHolz.vertices;float maxR=0f,minY=999f,maxY=-999f;
  for(int i=0;i<vh.Length;i++){
   float r=Mathf.Sqrt(vh[i].x*vh[i].x+vh[i].z*vh[i].z);
   if(r>maxR)maxR=r;if(vh[i].y<minY)minY=vh[i].y;if(vh[i].y>maxY)maxY=vh[i].y;
  }
  Muss(Mathf.Abs(minY)<.002f&&maxY>.335f&&maxY<.346f,"Daubenhoehe "+F3(minY)+".."+F3(maxY));
  Muss(maxR>EimerObenRadius-.01f&&maxR<EimerObenRadius*1.008f+.002f,"Daubenradius "+F3(maxR));
  for(int i=0;i<DaubenAnzahl;i++){
   float g=2f*Mathf.PI*(i+.5f)/DaubenAnzahl;bool frei=true;
   for(int k=0;k<vh.Length;k++){
    if(vh[k].y<=.28f)continue;
    float d=Mathf.Abs(Mathf.Repeat(Mathf.Atan2(vh[k].z,vh[k].x)-g+Mathf.PI,2f*Mathf.PI)-Mathf.PI);
    if(d<DaubenSpalt*.35f){frei=false;break;}
   }
   Muss(frei,"Daubenspalt "+i+" nicht offen");
  }

  Vector3[] ve=mEisen.vertices;
  float[] hoehen={.083f,.257f};
  for(int h=0;h<2;h++){
   float ym=hoehen[h];int treffer=0;
   for(int i=0;i<ve.Length;i++){
    if(Mathf.Abs(ve[i].y-ym)>.017f)continue;
    float r=Mathf.Sqrt(ve[i].x*ve[i].x+ve[i].z*ve[i].z);
    float rOut=HoopAussen(ve[i].y);
    if(r>=rOut-.0015f&&r<=rOut+.001f)treffer++;
   }
   Muss(treffer>=24,"Reifen "+(h+1)+" unvollstaendig ("+treffer+")");
  }
  float eisenMaxR=0f,eisenMaxY=-999f;
  for(int i=0;i<ve.Length;i++){
   float r=Mathf.Sqrt(ve[i].x*ve[i].x+ve[i].z*ve[i].z);
   if(r>eisenMaxR)eisenMaxR=r;if(ve[i].y>eisenMaxY)eisenMaxY=ve[i].y;
  }
  Muss(eisenMaxR<.26f&&eisenMaxY<.345f,"Beschlag verlaesst Eimerhuelle");

  Bounds bb=mBuegel.bounds;
  Muss(Mathf.Abs(bb.min.x+(BuegelX+BuegelRohr))<.005f&&Mathf.Abs(bb.max.x-(BuegelX+BuegelRohr))<.005f,"Buegelbreite");
  Muss(Mathf.Abs(bb.max.y-(AugMitte+AugRadius+AugRohr))<.006f,"Buegelhoehe");
  Muss(Mathf.Abs(bb.min.y+BuegelRohr)<.004f,"Buegeltiefe");
  for(int k=1;k<=9;k++){
   float t=k/10f;Vector3 ziel=new Vector3(-BuegelX+2f*BuegelX*t,BuegelHub*Mathf.Sin(Mathf.PI*t),0f);
   Muss(NaheAmNetz(mBuegel,ziel,BuegelRohr+.0015f),"Buegel nicht gebogen bei t="+t.ToString("F1",CultureInfo.InvariantCulture));
  }
  Muss(NaheAmNetz(mBuegel,new Vector3(0f,AugMitte+AugRadius,0f),AugRohr+.002f),"Augenring am Buegel fehlt");

  Vector3[] vSeil=mSeil.vertices;float sMinY=999f,sMaxY=-999f,sMinX=999f,sMaxX=-999f;
  for(int i=0;i<w.seilFreiStart;i++){
   if(vSeil[i].y<sMinY)sMinY=vSeil[i].y;if(vSeil[i].y>sMaxY)sMaxY=vSeil[i].y;
   if(vSeil[i].x<sMinX)sMinX=vSeil[i].x;if(vSeil[i].x>sMaxX)sMaxX=vSeil[i].x;
  }
  Muss(sMinY<SchaftMitteY-SchaftHalb&&sMaxY>SchaftMitteY+SchaftHalb,"Seilwicklung umschlingt den Schaft nicht");
  Muss(sMinX>=-.06f&&sMaxX<=.02f,"Seilwicklung liegt neben dem Schaft");
  Muss(w.wasserPunkte!=null&&w.wasserNormalen!=null&&w.wasserPunkte.Length==WASSER_PUNKTE,"Wassernetz unvollstaendig");
 }

 static void PruefeZustand(Wasserwinde w,string wo,out float gemesseneLaenge){
  Muss(!w.entsorgt&&w.wurzel!=null&&w.eimer!=null&&w.meshSeil!=null&&w.seilPunkte!=null,"nicht aktiv in "+wo);
  int basis=w.seilFreiStart;
  Muss(basis>0&&w.seilPunkte.Count==basis+ROPE_RINGS*ROPE_SEITEN,"Seilnetz in "+wo);
  Vector3 oben=Vector3.zero,unten=Vector3.zero;
  for(int s=0;s<ROPE_SEITEN;s++){
   oben+=w.seilPunkte[basis+s];
   unten+=w.seilPunkte[basis+(ROPE_RINGS-1)*ROPE_SEITEN+s];
  }
  oben/=(float)ROPE_SEITEN;unten/=(float)ROPE_SEITEN;
  Vector3 anker=new Vector3(0f,SeilAnkerY,0f);
  Vector3 griff=new Vector3(0f,w.letzteBodenY+GreifpunktY,w.letzteQuer);
  Muss((oben-anker).magnitude<.0005f,wo+": Seil nicht am Schaft");
  Muss((unten-griff).magnitude<.0005f,wo+": Seil nicht am Henkel");
  Muss((griff-new Vector3(0f,w.eimer.localPosition.y+GreifpunktY,w.eimer.localPosition.z)).magnitude<.0005f,wo+": Henkelpunkt passt nicht zum Eimer");
  gemesseneLaenge=(unten-oben).magnitude;
  float erwartet=(gemesseneLaenge-SeilRuheLaenge)/Wellenradius*Mathf.Rad2Deg;
  Muss(Sicher(w.Wellenwinkel)&&Mathf.Abs(w.Wellenwinkel-erwartet)<.02f,wo+": Winde dreht nicht nach Seillaenge ("+F3(w.Wellenwinkel)+" statt "+F3(erwartet)+")");
 }

 static bool Sicher(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}

 static void PruefeMauerwerk(Wasserwinde w,int schritt){
  Renderer[] rs=w.wurzel.GetComponentsInChildren<Renderer>(true);
  for(int ri=0;ri<rs.Length;ri++){
   Renderer r=rs[ri];if(!r.enabled)continue;
   MeshFilter mf=r.GetComponent<MeshFilter>();if(mf==null||mf.sharedMesh==null)continue;
   Vector3[] vs=mf.sharedMesh.vertices;Transform tr=r.transform;
   for(int i=0;i<vs.Length;i++){
    Vector3 p=w.wurzel.transform.InverseTransformPoint(tr.TransformPoint(vs[i]));
    if(p.y>BrunnenSteinOben+.001f)continue;
    float rad=Mathf.Sqrt(p.x*p.x+p.z*p.z);
    Muss(rad<BrunnenRingInnen-.02f,"Mauerwerk durchstossen bei Schritt "+schritt+" ("+r.gameObject.name+", r="+F3(rad)+")");
   }
  }
 }

 // Reproduzierbare Pruefung ohne Szene/Datei (nur Unity-Laufzeit fuer Mesh/GameObject).
 // Wirft InvalidOperationException mit der verletzten Regel, sonst knappe Zusammenfassung.
 public static string Pruefen(){
  int lebend0=lebend;
  GameObject eltern=new GameObject("Wasserwinde-Pruefung");
  Material holz=PruefStoff("Wasserwinde Holz",new Color(.36f,.22f,.11f));
  Material eisen=PruefStoff("Wasserwinde Eisen",new Color(.20f,.20f,.22f));
  Material seil=PruefStoff("Wasserwinde Seil",new Color(.55f,.47f,.33f));
  Material wasser=PruefStoff("Wasserwinde Wasser",new Color(.04f,.09f,.11f));
  Wasserwinde w=null,w30=null,w120=null;
  try{
   Color hf=holz!=null?holz.color:Color.clear,ef=eisen!=null?eisen.color:Color.clear,sf=seil!=null?seil.color:Color.clear,wf=wasser!=null?wasser.color:Color.clear;
   Shader hs=holz!=null?holz.shader:null;
   Muss(BrunnenSteinOben>.80f&&BrunnenRingInnen>.30f&&BrunnenWasserY>.10f&&BrunnenWasserY<BrunnenSteinOben,"Brunnenmasse unplausibel");
   Muss(FuellMax>.12f&&EimerWasserMin>EimerBodenDicke&&WasserRadius(FuellMax)>BuegelX*.4f,"Wassertiefe im Eimer unplausibel");
   Muss(RuheBoden>BrunnenSteinOben+.02f,"Ruheboden nicht ueber Steinring");
   Muss(TauchBoden>.10f&&TauchBoden+EimerBodenDicke<BrunnenWasserY-.08f,"Eimer taucht nicht tief genug");
   Muss(BrunnenRingInnen-(BuegelX+BuegelRohr)>.15f,"Eimer zu breit fuer Brunnenoeffnung");

   bool fehler=false;
   try{new Wasserwinde(null,holz,eisen,seil,wasser);}catch(ArgumentNullException){fehler=true;}
   Muss(fehler,"Elternteil null muss ArgumentNullException werfen");
   Muss(lebend==lebend0,"Fehlkonstruktion haelt Ressourcen");

   w=new Wasserwinde(eltern.transform,holz,eisen,seil,wasser);
   Muss(w.wurzel!=null&&w.wurzel.transform.parent==eltern.transform,"Wurzel nicht am Elternteil");
   Muss(w.wurzel.transform.localPosition==Vector3.zero&&w.wurzel.transform.localRotation==Quaternion.identity&&w.wurzel.transform.localScale==Vector3.one,"Wurzeltransform veraendert");
   PruefeMaterialien(w,holz,eisen,seil,wasser);
   PruefeGeometrie(w);

   float laenge;
   PruefeZustand(w,"Start",out laenge);
   Muss(Mathf.Abs(laenge-SeilRuheLaenge)<.001f,"Ruheseillaenge "+F3(laenge));
   Muss(w.letzteBodenY>BrunnenSteinOben+.02f,"Eimerboden bei Ruhe nicht ueber Steinring");
   Muss(!w.rendWasser.enabled,"Wasser im Leerlauf sichtbar");
   Muss(Mathf.Abs(w.Wellenwinkel)<.001f,"Winde im Leerlauf nicht null");

   int f0=w.formUpdates,s0=w.seilFormUpdates;
   for(int i=0;i<300;i++)w.Tick(1f/30f,0f);
   PruefeZustand(w,"Leerlauf",out laenge);
   Muss(Mathf.Abs(w.letzteBodenY-RuheBoden)<.0001f&&Mathf.Abs(w.letzteQuer)<.0001f&&Mathf.Abs(w.Wellenwinkel)<.001f,"Leerlauf bewegt Eimer/Winde");
   Muss(!w.rendWasser.enabled&&w.formUpdates==f0&&w.seilFormUpdates==s0,"Leerlauf erzeugt Wasser- oder Seilbewegung");

   float zyMin=RuheBoden,zyMax=RuheBoden,zy1Min=0f,zy2Min=0f,zy1Max=0f,zy2Max=0f;
   float maxWinkel=0f,wasserMax=0f,ende1=-1f,ende2=-1f;
   int standStopps=0;bool imHochMitWasser=false;
   Vector3[] wa=null,wb=null;
   for(int i=0;i<720;i++){
    w.Tick(1f/60f,1f);
    PruefeZustand(w,"Schritt "+i,out laenge);
    float y=w.letzteBodenY;
    Muss(y>=TauchBoden-.0005f&&y<=RuheBoden+.0005f,"Eimer verlaesst Hubbereich bei Schritt "+i+" ("+F3(y)+")");
    if(Mathf.Abs(y-TauchBoden)<.0002f)standStopps++;
    if(y<zyMin)zyMin=y;if(y>zyMax)zyMax=y;
    if(w.Wellenwinkel>maxWinkel)maxWinkel=w.Wellenwinkel;
    if(w.rendWasser.enabled){
     if(w.letzteFuelle>wasserMax)wasserMax=w.letzteFuelle;
     if(w.phase>P_EINTAUCHEN&&w.phase<P_HOCHZIEHEN&&y<RuheBoden-.15f&&y>TauchBoden+.15f&&w.letzteFuelle>=FuellMax-.003f)imHochMitWasser=true;
    }
    if((i%4)==0)PruefeMauerwerk(w,i);
    if(i==135)wa=(Vector3[])w.wasserPunkte.Clone();
    if(i==160)wb=(Vector3[])w.wasserPunkte.Clone();
    if(i==359){ende1=y;zy1Min=zyMin;zy1Max=zyMax;zyMin=RuheBoden;zyMax=RuheBoden;}
    if(i==719){ende2=y;zy2Min=zyMin;zy2Max=zyMax;}
   }
   PruefeMauerwerk(w,719);
   Muss(Mathf.Abs(zy1Min-TauchBoden)<.0005f&&Mathf.Abs(zy2Min-TauchBoden)<.0005f,"Eimer taucht nicht gleich tief ein");
   Muss(zy1Max<=RuheBoden+.0005f&&zy2Max<=RuheBoden+.0005f,"Aufwaertswanderung des Eimers");
   Muss(Mathf.Abs(ende1-RuheBoden)<.0005f&&Mathf.Abs(ende2-RuheBoden)<.0005f,"Eimer kehrt nicht auf Ruhehoehe zurueck");
   Muss(standStopps>=40,"Eimer stoppt nicht am tiefsten Punkt ("+standStopps+")");
   Muss(imHochMitWasser,"Eimer wird nicht mit Wasser gehoben");
   Muss(wasserMax>=FuellMax-.003f,"Eimer schoepft nicht voll ("+F3(wasserMax)+")");
   Muss(wa!=null&&wb!=null&&wa.Length==WASSER_PUNKTE&&wb.Length==WASSER_PUNKTE,"Wasserproben fehlen");
   float wasserDiff=0f;
   for(int k=0;k<WASSER_PUNKTE;k++){float dd=(wa[k]-wb[k]).magnitude;if(dd>wasserDiff)wasserDiff=dd;}
   Muss(wasserDiff>.0008f,"Wasserflaeche im Eimer bewegt sich nicht ("+wasserDiff.ToString("F4",CultureInfo.InvariantCulture)+")");
   Muss(maxWinkel>360f,"Winde dreht weniger als eine volle Windung ("+F3(maxWinkel)+")");

   w.Tick(float.NaN,float.NaN);w.Tick(-5f,7f);w.Tick(0f,1f);
   PruefeZustand(w,"Muellwerte",out laenge);
   Muss(Sicher(w.letzteBodenY)&&Sicher(w.Wellenwinkel)&&Sicher(w.letzteFuelle),"Tick mit Muellwerten liefert ungueltige Werte");

   w30=new Wasserwinde(eltern.transform,holz,eisen,seil,wasser);
   w120=new Wasserwinde(eltern.transform,holz,eisen,seil,wasser);
   for(int i=0;i<126;i++)w30.Tick(1f/30f,1f);
   for(int i=0;i<504;i++)w120.Tick(1f/120f,1f);
   float l30,l120;PruefeZustand(w30,"30 fps",out l30);PruefeZustand(w120,"120 fps",out l120);
   Muss(Mathf.Abs(w30.letzteBodenY-w120.letzteBodenY)<.002f,"30/120 fps: Eimerhoehe");
   Muss(Mathf.Abs(w30.Wellenwinkel-w120.Wellenwinkel)<.05f,"30/120 fps: Wellenwinkel");
   Muss(Mathf.Abs(l30-l120)<.002f,"30/120 fps: Seillaenge");
   Muss(Mathf.Abs(w30.letzteFuelle-w120.letzteFuelle)<.002f,"30/120 fps: Fuellstand");
   Muss(w30.rendWasser.enabled&&w120.rendWasser.enabled,"30/120 fps: Wasser nicht sichtbar");
   float fpsDiff=0f;
   for(int k=0;k<WASSER_PUNKTE;k++){float dd=(w30.wasserPunkte[k]-w120.wasserPunkte[k]).magnitude;if(dd>fpsDiff)fpsDiff=dd;}
   Muss(fpsDiff<.003f,"30/120 fps: Wasserflaeche ("+fpsDiff.ToString("F4",CultureInfo.InvariantCulture)+")");
   for(int i=0;i<54;i++)w30.Tick(1f/30f,1f);
   for(int i=0;i<216;i++)w120.Tick(1f/120f,1f);
   PruefeZustand(w30,"30 fps Ende",out l30);PruefeZustand(w120,"120 fps Ende",out l120);
   Muss(Mathf.Abs(w30.letzteBodenY-RuheBoden)<.003f&&Mathf.Abs(w120.letzteBodenY-RuheBoden)<.003f,"30/120 fps: Zyklusende Eimerhoehe");
   Muss(Mathf.Abs(w30.Wellenwinkel)<.3f&&Mathf.Abs(w120.Wellenwinkel)<.3f,"30/120 fps: Zyklusende Winde");
   Muss(!w30.rendWasser.enabled&&!w120.rendWasser.enabled,"30/120 fps: Wasser am Zyklusende sichtbar");
   Muss(Sicher(w30.letzteBodenY)&&Sicher(w120.letzteBodenY),"30/120 fps: ungueltige Werte");

   PruefeMaterialien(w,holz,eisen,seil,wasser);
   int dreiecke=w.dreieckeGesamt;
   w.Dispose();w.Dispose();w.Tick(.016f,1f);
   Muss(w.entsorgt&&w.wurzel==null&&w.eimer==null&&w.buegel==null&&w.meshSeil==null&&w.meshWasser==null&&w.rendWasser==null&&w.seilPunkte==null&&w.seilNormalen==null&&w.wasserPunkte==null&&w.wasserNormalen==null,"Dispose gibt nicht alles frei");
   w30.Dispose();w30.Dispose();w30.Tick(.016f,1f);
   w120.Dispose();w120.Dispose();w120.Tick(.016f,1f);
   Muss(w30.entsorgt&&w120.entsorgt&&w30.wurzel==null&&w120.wurzel==null,"Dispose der Rahmeninstanzen");
   Muss(lebend==lebend0,"Ressourcenleck: "+(lebend-lebend0)+" Objekte");
   if(holz!=null)Muss(holz!=null&&holz.color==hf&&holz.shader==hs,"Holzmaterial veraendert oder zerstoert");
   if(eisen!=null)Muss(eisen!=null&&eisen.color==ef,"Eisenmaterial veraendert oder zerstoert");
   if(seil!=null)Muss(seil!=null&&seil.color==sf,"Seilmaterial veraendert oder zerstoert");
   if(wasser!=null)Muss(wasser!=null&&wasser.color==wf,"Wassermaterial veraendert oder zerstoert");

   return "Wasserwinde ok: "+w.rendererAnzahl.ToString(CultureInfo.InvariantCulture)+" Renderer, "+dreiecke.ToString(CultureInfo.InvariantCulture)+" Dreiecke, 2 Schoepfzyklen, Wellenwinkel bis "+F3(maxWinkel)+" Grad, Wasser bewegt, 30/120 fps gleich, Dispose frei";
  }finally{
   if(w!=null)w.Dispose();
   if(w30!=null)w30.Dispose();
   if(w120!=null)w120.Dispose();
   Zerstoere(holz);Zerstoere(eisen);Zerstoere(seil);Zerstoere(wasser);Zerstoere(eltern);
  }
 }
}
}
