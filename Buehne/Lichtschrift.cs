using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using UnityEngine.Rendering;
namespace Aschflut {
// One dynamic draw for the area geometry, wisps and transient highlights.
// Footprints reuse the exact dimensions read by Zeichen.Trifft.
public sealed class Lichtschrift:IDisposable {
 readonly GameObject objekt;
 readonly MeshRenderer ausgabe;
 readonly Mesh netz;
 readonly Material material;
 readonly List<Vector3> punkte=new List<Vector3>(24576);
 readonly List<Vector4> werte=new List<Vector4>(24576);
 readonly List<Color> farben=new List<Color>(24576);
 readonly List<int> flaechen=new List<int>(36864);
 readonly Dictionary<int,Color> toene=new Dictionary<int,Color>();
 readonly List<Blitz> aktiv=new List<Blitz>(144);
 struct Blitz{public string art;public int c,id;public Vector3 von,bis;public float r,winkel,zeit,dauer,wert;}
 Vector3 rechts,oben,vorne;
 Gebiet welt;
 // Kurze Lichtquellen der laufenden Zauber für Beleuchtung.Tick: Ort mit Reichweite, Farbe mal Stärke.
 public struct Leuchte{public Vector3 ort;public float weit;public Vector3 kraft;}
 public readonly List<Leuchte> leuchten=new List<Leuchte>(8);
 void Leuchtet(Vector3 p,int c,float kraft,float weit){
   if(leuchten.Count>=6||kraft<=.02f)return;
   var f=Daten.Farbe(c).linear;leuchten.Add(new Leuchte{ort=p,weit=weit,kraft=new Vector3(f.r,f.g,f.b)*kraft});
 }
 public int Rechtecke=>punkte.Count/4;
 public int Aktiv=>aktiv.Count;
 public Action dazu; // zusätzliche Lichter der Spielwelt, in Welt() vor dem Abschluss gerufen
 public Lichtschrift(){
   objekt=Daten.Gruppe("Aschflut · Gezeitenlicht");
   netz=new Mesh{name="Lichtlinien",indexFormat=IndexFormat.UInt32};netz.MarkDynamic();
   objekt.AddComponent<MeshFilter>().sharedMesh=netz;ausgabe=objekt.AddComponent<MeshRenderer>();
   material=new Material(Daten.Effekt("Flut"));ausgabe.sharedMaterial=material;
   ausgabe.shadowCastingMode=ShadowCastingMode.Off;ausgabe.receiveShadows=false;
   ausgabe.lightProbeUsage=LightProbeUsage.Off;ausgabe.reflectionProbeUsage=ReflectionProbeUsage.Off;
 }
 public void Leeren(){aktiv.Clear();leuchten.Clear();ausgabe.enabled=false;}
 public void Ebene(int wert){objekt.layer=wert;}
 public void Dispose(){if(objekt)objekt.SetActive(false);Daten.Entferne(netz);Daten.Entferne(material);Daten.Entferne(objekt);}
 public void Beginn(Camera cam,Gebiet g=null){
    welt=g;rechts=cam.transform.right;oben=cam.transform.up;vorne=cam.transform.forward;
    punkte.Clear();werte.Clear();farben.Clear();flaechen.Clear();leuchten.Clear();
 }
 public void Ende(){
    ausgabe.enabled=punkte.Count>0;
    if(!ausgabe.enabled)return;
    netz.Clear(false);netz.SetVertices(punkte);netz.SetColors(farben);netz.SetUVs(0,werte);
    netz.SetTriangles(flaechen,0,true);
 }
 void Feld(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int farbe,float alpha,int form,float info=0,float u=0,float v=1){
    if(alpha<.001f)return;
    int i=punkte.Count;
    if(!toene.TryGetValue(farbe,out var f))toene.Add(farbe,f=Daten.Farbe(farbe).linear);
    f.a=alpha;
    punkte.Add(a);punkte.Add(b);punkte.Add(c);punkte.Add(d);
    farben.Add(f);farben.Add(f);farben.Add(f);farben.Add(f);
    werte.Add(new Vector4(u,0,form,info));werte.Add(new Vector4(v,0,form,info));
    werte.Add(new Vector4(v,1,form,info));werte.Add(new Vector4(u,1,form,info));
    flaechen.Add(i);flaechen.Add(i+1);flaechen.Add(i+2);flaechen.Add(i);flaechen.Add(i+2);flaechen.Add(i+3);
 }
 // Rauch- oder Staubwolke; alter 0..1 lässt sie aufreißen.
 void Wolke(Vector3 p,float r,int c,float kraft,float alter){
    var a=rechts*r;var b=oben*r;Feld(p-a-b,p+a-b,p+a+b,p-a+b,c,kraft,10,alter);
 }
 public void Punkt(Vector3 p,float r,int c,float kraft=1,int form=0){
    var a=rechts*r;var b=oben*r;
    Feld(p-a-b,p+a-b,p+a+b,p-a+b,c,kraft,form);
 }
 public void Strahl(Vector3 a,Vector3 b,int c,float staerke,float r,int form=4,float info=0){
   Vector3 q=Vector3.Cross(vorne,b-a).normalized*r;
   Feld(a-q,b-q,b+q,a+q,c,staerke,form,info);
 }
 // Weicher Lichtschleier von a nach b, der an beiden Enden und an den Seiten ausläuft: keine Schnittkante an Boden oder Figur. deckt(0..1) = Helligkeit entlang der Länge.
 public void Schleier(Vector3 a,Vector3 b,int c,float staerke,float r,Func<float,float> deckt,int teile=8){
   if(staerke<.001f)return;if(!toene.TryGetValue(c,out var f))toene.Add(c,f=Daten.Farbe(c).linear);
   Vector3 q=Vector3.Cross(vorne,b-a).normalized*r;int i=punkte.Count;
   for(int j=0;j<=teile;j++){float t=(float)j/teile;var m=Vector3.Lerp(a,b,t);f.a=staerke*deckt(t);
     for(int k=0;k<2;k++){punkte.Add(k==0?m-q:m+q);farben.Add(f);werte.Add(new Vector4(.5f,k,4,0));}
     if(j>0){int n=i+2*j;flaechen.Add(n-2);flaechen.Add(n);flaechen.Add(n+1);flaechen.Add(n-2);flaechen.Add(n+1);flaechen.Add(n-1);}}
 }
 Vector3 Grund(Vector2 p,float h)=>welt==null?new Vector3(p.x,h,-p.y):welt.Szene(p,h);
 public void Ring(Vector2 p,float r,int c,float alpha,float h=.088f,float breite=.054f,float winkel=0,float teil=PI,float innen=-1,float fort=0,int form=-1){
    if(alpha<=.001f||r<=.003f)return;
    int n=Clamp(CeilToInt(14*teil*Sqrt(r)),9,108);
    float a=innen>=0?innen:Max(0,r-breite),b=innen>=0?r:r+breite;
    Vector3 alt=default,tief=default;
    for(int j=0;j<=n;j++){
       float v=(float)j/n;var dir=Fahrt.Richtung(winkel+teil*(2*v-1));
       var da=Grund(p+dir*a,h);var db=Grund(p+dir*b,h);
       if(j>0)Feld(alt,da,db,tief,c,alpha,form>=0?form:innen>=0?2:1,fort,v-1f/n,v);
       alt=da;tief=db;
    }
 }
 void Linie(Vector2 start,Vector2 ende,int c,float alpha,float breite,bool voll=false,float info=0,float hoehe=.091f){
   var d=ende-start;Vector2 q=new Vector2(d.y,-d.x).normalized*breite;
   int n=Clamp(CeilToInt(d.magnitude),1,30);
   Vector3 alt=Grund(start-q,hoehe),tief=Grund(start+q,hoehe);
   for(int i=1;i<=n;i++){
     float f=(float)i/n;var p=Vector2.Lerp(start,ende,f);
     var a=Grund(p-q,hoehe);var b=Grund(p+q,hoehe);
     Feld(alt,a,b,tief,c,alpha,voll?2:1,info,f-1f/n,f);
     alt=a;tief=b;
   }
 }
 public void Gefahr(Zeichen a,bool rest=false){
    // Nachglühende Fläche eines Gegners: ruhig, aber in der Farbe der Gefahr und genau so groß wie der Treffer.
    if(rest&&a.form=="disc"&&a.innen<=.02f){
      float weg=Clamp01(a.zeit/a.dauer),da=SmoothStep(0,1,Clamp01(a.zeit/.18f))*(1-SmoothStep(0,1,InverseLerp(.86f,1,weg)));
      Ring(a.ort,a.r,a.flut?0xff592d:0xff4a1f,da,.082f,.05f,0,PI,0,a.r,11);
      return;
    }
    float f=Clamp01(a.zeit/a.dauer);
    int c=rest?0xdf5c95:a.flut?0xff592d:0xf63c25;
    float kraft=rest?1.19f*(1-SmoothStep(0,1,InverseLerp(.81f,1,f))):1.31f+f*1.6f;
    var q=a.ort;var v=Fahrt.Richtung(a.winkel);
    if(a.form=="line"){
      var ende=q+a.lang*v;var b=new Vector2(v.y,-v.x)*a.breit;
      Linie(q,ende,c,1,a.breit,true,f);
      Linie(q-b,ende-b,c,kraft,.084f);Linie(q+b,ende+b,c,kraft,.084f);
      Linie(ende-b,ende+b,c,kraft,.083f);Linie(q-b,q+b,c,kraft,.083f);
      var jetzt=Vector2.Lerp(q,ende,f);Linie(jetzt-b,jetzt+b,0xff945d,1.52f,.118f);
      return;
    }
    float teil=a.form=="arc"?a.bogen:PI;
    Ring(q,a.r,c,1,.082f,.05f,a.winkel,teil,a.innen,rest?.79f:f);
    Ring(q,a.r,c,kraft,.088f,.094f,a.winkel,teil);
    if(a.innen>.02f)Ring(q,a.innen,c,kraft,.096f,.077f,a.winkel,teil);
    if(teil<PI)for(int j=-1;j<=1;j+=2){
       var e=Fahrt.Richtung(a.winkel+j*teil);
       Linie(q+e*a.innen,q+e*a.r,c,kraft,.071f);
    }
    if(!rest)Ring(q,Lerp(a.innen,a.r,f),0xff8e47,1.62f,.104f,.069f,a.winkel,teil);
 }
 public void Zuengeln(Vector3 a,float gross,float kraft,float saat,float wind,int farbe=0xff6821,int schein=0xff9b43){
    var d=rechts*(gross*.563f);
    var b=a-Vector3.up*(gross*.15f);
    var h=a+Vector3.up*gross+Vector3.right*(.022f*gross*Min(wind,9f));
    Feld(b-d,b+d,h+d,h-d,farbe,kraft,6,saat);
    Punkt(a,gross*.63f,schein,.37f*kraft);
 }
 public void Feuer(Vector3 wo,int c,float gross,float t,int n){
    Punkt(wo+Vector3.up*.164f,.68f*gross,c,1.72f);
    var b=rechts*.33f*gross;var h=wo+Vector3.up*(1.17f+2.01f*gross);
    Feld(wo-b,wo+b,h+b,h-b,c,gross*1.48f,3);
    for(int i=0;i<6;i++){
      float k=Repeat(i*.514f+t*.533f+n*.076f,1);
      Punkt(wo+new Vector3(.142f*Cos(i*7.7f+k*2),1.61f*k,.162f*Sin(i*6+k)),grosse(k),c,3f*Sin(PI*k));
    }
    float grosse(float k)=>gross*(.075f+.032f*Sin(k*14));
 }
 public void Hinzu(Fahrt.Impuls a,Gebiet g){
   string art=Rollenlehre.Licht(a.art);
   float dauer=.57f;
   switch(art){
     case "hit":case "cast":case "swing":case "chain":case "rush":case "cleave":case "step":case "hurt":dauer=.319f;break;
     case "level":case "seal":case "chest":case "well":case "warp":case "petal":case "summon":dauer=1.311f;break;
     case "ice":case "smash":dauer=.94f;break;
     case "dark":dauer=.76f;break;
     case "guard":case "channel":case "kill":case "wave":case "path":case "phase":case "beam":break;
     default:return;
   }
   // Viele Treffer auf dasselbe Ziel im selben Augenblick ergeben ein Licht, nicht einen Haufen (O72).
   if(art=="hit"&&a.id!=0)foreach(var b in aktiv)if(b.art=="hit"&&b.id==a.id&&b.zeit<.14f)return;
   Vector3 p=g.Szene(a.p,art=="cast"||art=="chain"||art=="kill"||art=="hit"?a.hoehe:.122f);
   var ziel=art=="chain"?g.Szene(a.q,a.r):art=="beam"?g.Szene(a.p+Fahrt.Richtung(a.q.x)*a.q.y,.298f):p;
   Neu(art,p,a.c,a.r,dauer,ziel,a.q.x,a.q.y,a.id);
 }
 public void Neu(string art,Vector3 start,int c,float r,float dauer,Vector3 ziel=default,float winkel=0,float wert=0,int nr=0){
    if(aktiv.Count>=248)aktiv.RemoveAt(0);
    aktiv.Add(new Blitz{art=art,von=start,bis=ziel,r=r,c=c,zeit=0,dauer=dauer,winkel=winkel,wert=wert,id=nr});
 }
 void Lichtbogen(Vector3 start,Vector3 ziel,int c,float t){
    Vector3 alt=start;float dist=Vector3.Distance(start,ziel);
    int n=Clamp((int)(dist*6),9,58);
    for(int k=1;k<=n;k++){
       float u=(float)k/n;
       float d=Sin(k*864.13f+Floor(t*12));
       var p=Vector3.Lerp(start,ziel,u)+(.032f*Min(6,dist)*Sin(u*PI))*(d*rechts+oben*Cos(k*49.87f+t*6.251f));
       Strahl(alt,p,c,5.89f*(1-t),.047f);Strahl(alt,p,c,.71f*(1-t),.162f);alt=p;
    }
 }
 public void Tick(float dt){
   for(int i=aktiv.Count-1;i>=0;i--){
      var a=aktiv[i];float f=Clamp01(a.zeit/a.dauer);
      float z=1-f,q=1-z*z;
      int c=a.c;var p=a.von;var h=new Vector2(p.x,-p.z);
      bool blitz=a.art=="hit"||a.art=="cast"||a.art=="kill"||a.art=="hurt";
      if(a.art=="chain"){Lichtbogen(p,a.bis,c,f);Leuchtet(Vector3.Lerp(p,a.bis,.8f)+Vector3.up*.2f,c,17f*z*(.8f+.2f*Sin(a.zeit*90)),7f);}
      else if(a.art=="beam"){
        Strahl(p,a.bis,c,4.24f*z,.151f);Strahl(p,a.bis,c,.8f*z,.664f);Leuchtet(Vector3.Lerp(p,a.bis,.35f)+Vector3.up*.3f,c,14f*z,7f);
      }else if(a.art=="cleave"){
        // Rundhiebe ohne Winkelangabe laufen einmal um die Figur.
        float bogen=a.wert>.05f&&a.wert<PI?a.wert:PI,mitte=a.wert>.05f&&a.wert<PI?a.winkel:0;
        Ring(h,a.r,c,3.1f*Min(1,2.4f*z),.90f,0,mitte,bogen,a.r*.36f,f,9);
        Ring(h,a.r*.86f,c,1.2f*Min(1,2.4f*z),.74f,0,mitte,bogen,a.r*.42f,f*.94f,9);
        Leuchtet(p+Vector3.up*.7f,c,5f*z,5.5f);
      }else if(a.art=="uebung"){
        Punkt(p,.084f*z,c,2,5);
        var b=Vector3.Lerp(p,a.bis,q);Strahl(Vector3.Lerp(p,a.bis,Max(0,q-.373f)),b,c,3*z,.047f);Punkt(b,.183f,c,2.32f*z);
      }else if(blitz){
        // Ein Treffer blitzt kurz an der Wunde auf; Gegner und Figur bleiben dahinter erkennbar.
        bool wunde=a.art=="hit"||a.art=="hurt";float r=a.art=="cast"?.529f:wunde?.43f:.771f,hell=wunde?.55f*z:1;
        Punkt(p,r,c,2.3f*z*hell,5);Punkt(p,r,c,1.71f*z*hell);Leuchtet(p,c,(a.art=="cast"?4f:wunde?2.6f:7f)*z,4.5f);
      }else{
        float r=Clamp(a.r,.41f,9f)*(.314f+.686f*q);
        bool eis=a.art=="ice",glut=a.art=="smash",dunkel=a.art=="dark",wucht=eis||glut||dunkel||a.art=="wave";
        if(wucht){
          // Die Front erreicht den wirklichen Wirkradius früh, danach klingt nur noch der Boden aus.
          float gross=Clamp(a.r,.41f,9f),lauf=1-Pow(1-Min(1,f*1.9f),2.2f),aus=1-SmoothStep(0,1,InverseLerp(.42f,1,f));
          Ring(h,gross*1.06f,c,1.5f*aus,.10f,0,0,PI,0,Lerp(.12f,.945f,lauf),8);
          Ring(h,gross*Lerp(.12f,1f,lauf),c,1.5f*z*z,.118f,.035f);
          Leuchtet(p+Vector3.up*.8f,c,(glut?26f:a.art=="wave"?5f:15f)*z*z,gross*1.6f+3f);
          if(eis)for(int k=0;k<22;k++){
            // Kristalle stehen in zwei Kränzen, wachsen der Front nach und kippen nach außen.
            bool aussen=k%3!=0;float wo=(aussen?.80f:.44f)+.13f*Sin(k*73.1f);
            float wuchs=SmoothStep(0,1,InverseLerp(wo*.24f,wo*.24f+.16f,f));if(wuchs<=0)continue;
            var v=Fahrt.Richtung(k*2*PI/22+.17f*Sin(k*31.7f));var b=Grund(h+v*(gross*wo),-.05f);
            float hoch=(aussen?.62f:.94f)*(.72f+.42f*Abs(Sin(k*17.3f)))*Min(1.25f,.55f+gross*.2f)*wuchs;
            Strahl(b,b+Vector3.up*hoch+new Vector3(v.x,0,-v.y)*(hoch*(.16f+.3f*wo)),c,1.25f*aus,.115f+.06f*Abs(Sin(k*5.1f)),7,.13f*k);
          }
          if(glut||dunkel)for(int k=0;k<12;k++){
            float wo=.28f+.62f*Repeat(k*.618f,1);float an=SmoothStep(0,1,InverseLerp(wo*.2f,wo*.2f+.14f,f))*aus;if(an<=0)continue;
            var b=Grund(h+Fahrt.Richtung(k*2.399f)*(gross*wo),.05f);float hoch=(.62f+.5f*Abs(Sin(k*9.7f)))*Min(1.3f,.6f+gross*.2f);
            Zuengeln(b,hoch*(.5f+.5f*an),(glut?.82f:.62f)*an,k*1.37f+a.id,0,glut?0xff6821:c,glut?0xff9b43:c);
          }
          if(glut)for(int k=0;k<7;k++){
            var v=Fahrt.Richtung(k*.8976f+.4f);var b=Grund(h+v*(gross*(.25f+.45f*q)),.45f+q*(1.0f+.5f*Abs(Sin(k*3.3f))));
            Wolke(b,(.42f+.75f*q)*Min(1.4f,.5f+gross*.24f),0x3a2c26,.62f*Min(1,f*7)*z,f*.8f);
          }
        }else{
          Ring(h,r,c,3.54f*z,.118f,.116f);
          Ring(h,r*.82f,c,1.49f*z,.112f,.054f);
          Leuchtet(p+Vector3.up*.6f,c,(a.art=="path"||a.art=="step"?1.2f:5f)*z,4f+r);
        }
      }
      if(a.art!="path"){
        int n=blitz?11:21;
        for(int k=0;k<n;k++){
           float pulse=Repeat(k*.618f+.2f*a.id,1);
           float x=Sin(k*73.71f),y=Cos(k*73.71f);
           float r=(blitz?.131f+q*.478f:Clamp(a.r,.19f,4.17f)*(.326f+q*.647f))*(.36f+.626f*pulse);
           var b=p+new Vector3(r*x,(blitz?-.17f:.09f)+q*(.41f+pulse*1.14f)-a.zeit*a.zeit*.978f,r*y);
           if(a.art=="uebung")b=Vector3.Lerp(p,a.bis,q)+new Vector3(r*x,r*y,r*.3f)*.11f;
           var v=new Vector3(x*.04f,.039f+.046f*pulse,y*.04f);
           Strahl(b-v,b,c,3.1f*z,.016f+.015f*pulse);
        }
      }
      a.zeit+=dt;
      if(a.zeit>a.dauer)aktiv.RemoveAt(i);else aktiv[i]=a;
   }
 }
 public void Welt(Fahrt f,Spielerin person,Camera cam,int ziel,float dt){
   Beginn(cam,f.g);var k=f.k;float t=k.Bild;
   foreach(var a in k.zeichen)Gefahr(a);
   foreach(var a in k.reste)Gefahr(a,true);
   foreach(var b in k.strahlen){
      var p=f.g.Szene(b.ort,b.hoehe);
      var d=new Vector3(b.richtung.x,0,-b.richtung.y);
      var q=p-Min(b.alter*b.tempo,b.pfeil?1.87f:.868f)*d;
      q.y=Lerp(p.y,b.anfang,1-Clamp01((p-q).magnitude/Max(.001f,b.alter*b.tempo))*.38f);
      if(b.alter*b.tempo>1.3f)q.y=p.y;
      Punkt(p,.542f,b.c,2.92f);Punkt(p,.326f,b.c,3.22f,5);Leuchtet(p,b.c,6.5f,5.5f);
      Punkt(Vector3.Lerp(p,q,.22f),.34f,b.c,1.35f);Punkt(Vector3.Lerp(p,q,.5f),.22f,b.c,.9f);
      Strahl(q,p,b.c,3.29f,b.pfeil?.064f:.143f);
      for(int j=0;j<7;j++){
         float u=Repeat(.149f*j+t*1.61f,1);
         var pos=Vector3.Lerp(p,q,u)+new Vector3(Cos(j*941.7f+12*t),Sin(j*371.3f+17*t),0)*(.101f*u);
         Punkt(pos,.098f,b.c,1.17f);
      }
   }
   foreach(var a in k.warten)if(a.art=="meteor"){
     var unten=f.g.Szene(a.ort,.062f);var p=unten+new Vector3(.9f,12,-.16f)*Clamp(a.nach*1.61f,0,1.2f);
     Ring(a.ort,Max(.2f,a.r*.887f),0xffbd62,1.124f);Punkt(p,1.08f,0xff6821,4.33f);Strahl(p,p+Vector3.up*3,0xff872b,1.336f,.602f);
     Zuengeln(p-Vector3.up*.2f,1.9f,1.1f,a.ort.x,0);Leuchtet(p,0xff7a2b,18f,9f);
   }
   foreach(var q in k.beute)if(Vector2.Distance(f.p.ort,q.ort)<24){
     int c=f.w.Farbe(q.teil.rank);var p=f.g.Szene(q.ort,.084f);
     Feuer(p,c,.39f+.142f*q.teil.rank,t,q.teil.id);
     Ring(q.ort,.241f+.015f*Sin(4.971f*t),c,1.85f,.097f,.027f);
   }
   if(!f.probe)foreach(var a in f.g.shrines){
     if(k.offen[a.id]||Vector2.Distance(a.P,f.p.ort)>10.43f||a.id==7&&!k.gewonnen||a.id==13&&!f.g.Meer&&!f.Offen)continue;
     int c=a.id==8?0xffcd6b:a.id>=9?0x37edcd:a.id==5?0xffa848:0x74b0e1;
     Ring(a.P,.558f,c,.617f+.263f*Cos(t*2.08f+a.id),.132f,.041f);
   }
   foreach(var a in k.gegner)if(a.hp>0){
     if(a.elite||a.id==ziel||a.Boss>=0&&a.alarm>0)
       Ring(a.ort,a.r+.096f,a.id==ziel?0xff6042:a.farbe,a.id==ziel?1.86f:.728f,.112f,.068f);
     if(a.starr>0)Punkt(f.g.Szene(a.ort,.53f*a.hoch),a.r*1.62f,0x82e5ff,.63f);
   }
   if(f.p.kunst>=0&&!f.p.gesendet){
     var p=person.form?.Waffe(person.zeichen.punkt)??person.zeichen.punkt;float phi=Clamp01(f.p.aktion/f.p.frei);
     Punkt(p,.52f*phi,f.Farbe(f.p.kunst),2.27f*phi);
     Punkt(p,.57f*phi,f.Farbe(f.p.kunst),3.12f*phi,5);Leuchtet(p,f.Farbe(f.p.kunst),4.5f*phi,4f);
   }
   if(f.GruppeDa){
     foreach(var c in f.s.gruppe){
       int rolle=Rollenlehre.Farbe[c.rolle];Ring(c.ort,.42f,rolle,f.Schuetzling==c.platz?2.1f:.7f,.1f,.045f);
       if(c.hp>0&&c.schild>0)for(int j=0;j<3;j++)Ring(c.ort,.9f,0x6adcf7,1.2f,1.18f+.5f*Sin(2*t+j*2.1f),.044f,t*2+j*2.094f,.5f);
       if(c.hp>0&&c.kunst>=0)Punkt(f.g.Szene(c.ort,1.45f),.4f*(1-Clamp01(c.guss/Max(.01f,c.gussdauer))),c.kunst==4?rolle:0x9ff0c0,1.8f,5);
     }
   }
   foreach(var a in k.gegner)if(a.hp>0&&a.fessel>0)for(int j=0;j<3;j++)Ring(a.ort,a.r+.3f,0xd0a2ff,1.5f,.3f+j*.45f,.05f,t*(j%2==0?1.4f:-1.4f)+j,1.9f);
   if(f.p.schild>0&&f.p.huelle>0){
     for(int j=0;j<4;j++)Ring(f.p.ort,.937f,0x6adcf7,1.42f,1.18f+.528f*Sin(2*t+j*1.59f),.048f,t*2+j*1.571f,.42f);
   }
   if(f.route.Count>0){
     Vector2 p=f.p.ort;
     foreach(var q in f.route){
       var d=q-p;
       for(float r=.52f;r<d.magnitude;r+=.586f)if(Vector2.Distance(p,f.p.ort)<18)
          Punkt(Grund(p+d.normalized*r,.137f),.096f,0xf5c679,1.774f);
       p=q;
     }
   }
   person?.schaden?.Funken(this);Tick(dt);dazu?.Invoke();Ende();
 }
}
}
