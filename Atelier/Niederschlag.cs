using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using UnityEngine.Rendering;
namespace Aschflut {
// A pool in world metres. Detachment breaks every reference to the source:
// changing pose or removing clothes must never move a drop already in flight.
public sealed partial class Niederschlag:IDisposable {
 public enum Ort {Stoff,Hand,Strähne,Stein,Kinn,Ausrüstung}
 enum Art {Regen,Flug,Ring,Dunst,Flocke,Spritzer}
 struct Korn {
   public Vector3 p,v;public float r,t,ende,start,saat;public Art art;
   public int spur;
 }
 readonly Korn[] feld=new Korn[4200];
 readonly List<Vector3> punkte=new List<Vector3>(16800);
 readonly List<Vector4> werte=new List<Vector4>(16800);
 readonly List<Color> farben=new List<Color>(16800);
 readonly List<int> flaechen=new List<int>(25200);
 readonly GameObject objekt;
 readonly MeshRenderer ausgabe;
 readonly Mesh netz;
 readonly Material material;
 int zahl;
 public int Anzahl=>zahl;
 public readonly int[] von=new int[6],auf=new int[6];
 public int Striche,Schnee,Dunst,RegenBoden,Abgefangen,Fehler,Dachtreffer;
 public Topografie Feld;
 public float Spanne,Feuchte,Uhr;
 uint zustand=782664351;
 Vector3 ziel,rechts,oben,vorne,kamera,luft;
 float fuss,weite,sicht,schauer;
 bool draussen;
 Gebiet gebiet;
 Wetter wetter;
 float Los(){uint x=zustand;x^=x<<13;x^=x>>17;x^=x<<5;zustand=x;return (x>>8)*(1f/16777216);}
 public Niederschlag(){
   objekt=Daten.Gruppe("Fallendes Wasser");
   netz=new Mesh{name="Regen, Tropfen und Dunst"};netz.MarkDynamic();
   objekt.AddComponent<MeshFilter>().sharedMesh=netz;ausgabe=objekt.AddComponent<MeshRenderer>();
   material=new Material(Daten.Effekt("Schauer"));ausgabe.sharedMaterial=material;
   ausgabe.shadowCastingMode=ShadowCastingMode.Off;ausgabe.receiveShadows=false;
   ausgabe.lightProbeUsage=LightProbeUsage.Off;ausgabe.reflectionProbeUsage=ReflectionProbeUsage.Off;
   ausgabe.enabled=false;
 }
 public void Dispose(){
   Shader.SetGlobalVector("_Schauer",Vector4.zero);
   if(objekt)objekt.SetActive(false);
   Daten.Entferne(netz);Daten.Entferne(material);Daten.Entferne(objekt);
   SchaleWeg();
 }
 public ulong Zustand(){
    ulong sum=zustand;
    for(int i=0;i<zahl;i++){
      ref var a=ref feld[i];sum=unchecked(sum*1099511628211UL^(ulong)a.p.GetHashCode()^(ulong)a.v.GetHashCode()^(ulong)a.t.GetHashCode());
    }
    return sum;
 }
 float Grund(Vector3 p,float decke=99){
    if(!draussen)return fuss;
    var ab=Feld==null?gebiet.Hoehe(new Vector2(p.x,-p.z)):Feld.Grund(p.x,p.z,decke);
    return gebiet.Meer?Max(ab,Meeresspiegel):ab;
 }
 public float Meeresspiegel;
 void Neu(Art art,Vector3 p,Vector3 v,float r,float leben,int quelle=-1,float anfang=0){
    if(zahl>=feld.Length)return;
    feld[zahl++]=new Korn{p=p,v=v,t=anfang,start=p.y,r=r,saat=Los(),art=art,ende=leben,spur=quelle};
 }
 public void Gischt(Vector3 ort,Vector3 quelle){
    var x=Vector3.Cross(quelle,Vector3.up);
    for(int i=0;i<176;i++){
      float b=Los()-.5f;
      float v=.21f+Los()*.69f;
      var p=ort+x*(b*1.53f)+quelle*(v*.68f)+Vector3.up*(.15f+Los()*.736f);
      var seit=1.42f*b+Sign(b)*.36f;
      var vel=Vector3.up*(1.56f+Los()*2.58f)+seit*x-quelle*(.69f+Los()*2.43f);
      Neu(Art.Flug,p,vel,.00216f+Los()*.00221f,1.71f);
    }
    Feuchte=Max(.18f,Feuchte);
 }
 void Himmel(float dt){
   float regen=wetter.regen;
   if(regen<.002f)return;
   // Same continuous snow fraction as the ground weather: full snow at or
   // below -.67 °C, sleet in between, full rain from 1.3 °C. At both ends the
   // old particle behaviour and random sequence stay unchanged.
   float eis=1-SmoothStep(0,1,InverseLerp(-.67f,1.3f,wetter.temperatur));
   float tiefe=draussen?9.8f:3.58f;
   float rate=draussen?1660:1415;
   if(eis>=1f)rate*=.228f;else if(eis>0f)rate*=Lerp(1f,.228f,eis);
   schauer+=regen*rate*dt;
   while(schauer>=1){
      schauer--;
      bool flocke=eis>=1f||(eis>0f&&Los()<eis);
      var v=(flocke?.11f:.346f)*luft*(.69f+.48f*Los())+Vector3.down*(flocke?.74f+.59f*Los():5.99f+3.16f*Los());
      float zeit=tiefe/-v.y;
      var p=ziel+new Vector3((Los()-.5f)*weite,0,(Los()-.5f)*weite)-v*zeit*.56f;
      p.y=fuss+tiefe;
      if(draussen&&p.y<Grund(p)+.1f)continue;
      p+=v*(dt*Los());
      if(flocke){Neu(Art.Flocke,p,v,(.00216f+.0061f*Los())*(draussen?3:1),20);Schnee++;}
      else {Neu(Art.Regen,p,v,(.00039f+.00068f*Los())*(draussen?4:1),3.7f);Striche++;}
   }
 }
 // The test against a small set of moving caps avoids drawing falling
 // streaks that emerge from below the head, shoulders, forearms or legs.
 struct Dach {
    public Vector3 von,bis;public float q,rr;
    public Dach(Vector3 a,Vector3 b,float r){von=a;bis=b-a;q=1f/Max(1e-8f,bis.sqrMagnitude);rr=r*r;}
    public bool Hat(Vector3 p){
       Vector3 v=p-von;v-=bis*Clamp01(Vector3.Dot(bis,v)*q);return v.sqrMagnitude<=rr;
    }
 }
 readonly Dach[] schutz=new Dach[80];int saeulen;
 void Decke(Skelett r){
   if(saeulen+11>=schutz.Length)return;
   float s=r.pivot.lossyScale.y;
   void Dach(Vector3 a,Vector3 b,float radius){schutz[saeulen++]=new Dach(a,b,radius*s);}
   Dach(r.Kopf,r.Kopf+r.KopfQ*new Vector3(0,.122f*s,.015f*s),.113f);
   var p=r.Welt("spine_03");
   Dach(p,p-Vector3.up*(s*.297f),.166f);
   Dach(r.Welt("upperarm_l"),r.Welt("upperarm_r"),.072f);
   void Glied(string a,string b,string c,string d,string e,string f){
      var elle=r.Welt(b);var knie=r.Welt(e);
      Dach(r.Welt(a),elle,.053f);Dach(elle,r.Welt(c),.046f);
      Dach(r.Welt(d),knie,.091f);Dach(knie,r.Welt(f),.061f);
   }
   Glied("upperarm_l","lowerarm_l","hand_l","thigh_l","calf_l","foot_l");
   Glied("upperarm_r","lowerarm_r","hand_r","thigh_r","calf_r","foot_r");
 }
 bool AufFigur(Vector3 a,Vector3 b){
    if((a-ziel).sqrMagnitude>(draussen?32:10))return false;
    var c=Vector3.Lerp(a,b,.5f);
    for(int i=0;i<saeulen;i++){
       ref var d=ref schutz[i];
       if(d.Hat(c)||d.Hat(b))return true;
    }
    return false;
 }
 void Bewege(float dt){
   if(dt<=0)return;
   int n=Clamp(CeilToInt(dt/.019f),1,7);float h=dt/n;
   for(int j=0;j<n;j++){
    for(int i=zahl-1;i>=0;i--){
      ref var a=ref feld[i];a.t+=h;
      if(a.t>=a.ende){feld[i]=feld[--zahl];continue;}
      if(a.art==Art.Ring)continue;
      var alt=a.p;
      if(a.art==Art.Dunst){
         a.v+=h*(.122f*luft+new Vector3(.13f*Sin(7*a.t+a.saat*11),.097f,.136f*Cos(6*a.t+a.saat*27)));
         a.p+=a.v*h;continue;
      }
      bool frei=a.art==Art.Flug||a.art==Art.Spritzer;
      if(frei){
         var kraft=Vector3.down*9.81f+(luft*.43f-a.v)*(.259f+.00077f/a.r);
         a.p+=(a.v+.5f*h*kraft)*h;a.v+=kraft*h;
      }else{
         a.p+=a.v*h;
         if(a.art==Art.Flocke&&wetter.temperatur>1.3f){
           a.art=Art.Regen;a.r=.00063f;a.v.y=-Max(1.45f,Abs(a.v.y)*1.69f);a.v.x*=1.35f;
         }
         if(a.art==Art.Flocke)a.p+=new Vector3(.23f*Sin(a.saat*27+a.t*4.85f),0,.19f*Cos(a.t*4.1f+a.saat*17))*h;
         if(AufFigur(alt,a.p)){Abgefangen++;feld[i]=feld[--zahl];continue;}
      }
      if(!draussen&&a.p.y>fuss)continue;
      float plane=Grund(a.p,frei?a.start+.007f:99);
      if(a.p.y>plane)continue;
      if(!frei&&draussen&&plane>fuss+1.9f)Dachtreffer++;
      a.p.y=plane+.0023f;
      if(a.spur>=0){
         if(a.v.y>0||a.start<plane-.006f)Fehler++;
         auf[a.spur]++;Spanne=Max(Spanne,a.start-plane);
      }else if(!frei)RegenBoden++;
      bool vonOben=a.art==Art.Regen;
      if(a.art==Art.Spritzer||a.art==Art.Flocke||vonOben&&Los()>.113f){
         feld[i]=feld[--zahl];continue;
      }
      if(!vonOben||Los()<.126f){
        for(int f=0;f<3;f++){
           float ph=(f+Los()*.5f)*2.0944f;
           Neu(Art.Spritzer,a.p,new Vector3(Cos(ph)*.23f,.22f+.54f*Los(),Sin(ph)*.23f),.0014f+.00082f*Los(),.194f);
        }
      }
      a.art=Art.Ring;a.r=(.024f+.055f*Los())*(draussen?2.45f:1);
      a.ende=.208f+.163f*Los();a.t=0;
    }
   }
 }

 // Each emitter remembers the velocity of its own attachment, even when
 // several necklaces share the same rig. Preserve a little surface tension.
 sealed class Strom {
    public readonly Vector3[] start=new Vector3[36],v=new Vector3[36];
    public readonly float[] anteil=new float[36];
    public readonly bool[] sitzt=new bool[36];
    public readonly int[] index=new int[36];
    public float dampf;
 }
 readonly Dictionary<Klima,Strom> quellen=new Dictionary<Klima,Strom>();
 void Punkt(Strom f,int slot,Ort quelle,Vector3 p,float strom,float dt,int index=0){
   if(dt<=0)return;
   if(strom<.003f||p.y<Grund(p,p.y+.02f)+.009f){
      f.sitzt[slot]=false;f.anteil[slot]=0;return;
   }
   if(!f.sitzt[slot]||dt>.15f){
     f.anteil[slot]=Los()*.76f;f.v[slot]=Vector3.zero;
   }else if(f.index[slot]==index){
     var v=Vector3.ClampMagnitude((p-f.start[slot])/dt,3.98f);
     f.v[slot]=Vector3.Lerp(f.v[slot],v,1-Exp(-44*dt));
   }
   f.start[slot]=p;f.sitzt[slot]=true;f.index[slot]=index;
   f.anteil[slot]+=dt*strom;
   if(f.anteil[slot]<1)return;
   f.anteil[slot]=Max(0,f.anteil[slot]-(.84f+.32f*Los()));
   var v0=.846f*f.v[slot]+new Vector3(.041f*(Los()-.5f),-.094f,.04f*(Los()-.5f));
   if(zahl>=feld.Length)return;
   von[(int)quelle]++;
   Neu(Art.Flug,p,v0,.0021f+.0013f*Los(),3f,(int)quelle);
 }
 void Ablauf(float dt,Spielerin h,Gastkopf g){
    var r=h?.rig??g.hof.r;
    var k=h?.klima??g.klima;
    var haar=h?.haar??g?.haar;
    var root=r.pivot;
    if(wetter.regen>.001f)Decke(r);
    if(dt<=0)return;
    if(Max(k.haar,Max(k.haut,k.stoff))<.021f&&wetter.regen<.001f){
       quellen.Remove(k);return;
    }
    if(!quellen.TryGetValue(k,out var f))quellen[k]=f=new Strom();
    float Eis(float x)=>1-SmoothStep(0,1,InverseLerp(.08f,.51f,x));
    float Ab(float x,float eis)=>SmoothStep(0,1,InverseLerp(.09f,.71f,x))*Eis(eis);
    float Wasser(float x,float eis)=>Ab(x,eis)*x;
    float s=root.lossyScale.y;
    if(haar!=null&&k.haar>.058f)haar.Sammle(dt);
    for(int i=0;i<8;i++){
       var z=k.teile[132+(i%2==0?2:9)];
       if(haar!=null)Punkt(f,i,Ort.Strähne,haar.Spitze(i),.99f*Wasser(k.haar,z.eis),dt);
    }
    var kinn=(h?.haar??g?.haar)?.Rahmen.MultiplyPoint3x4(new Vector3(0,1.576f,.104f))??r.Kopf;
    var stirn=k.teile[120];
    Punkt(f,8,Ort.Kinn,kinn,1.145f*Wasser(stirn.haut.voll,stirn.eis),dt);
    for(int j=0;j<2;j++){
       var hand=k.teile[72+(j==0?2:9)];
       var ohr=k.teile[120+(j==0?2:9)];
       var stoff=hand.stoff;
       float anteil=Max(hand.haut.voll,stoff.aussen*.886f);
       var gabel=r.Gelenk(j==0?"middle_03_l":"middle_03_r");
       var mitte=r.Welt(j==0?"middle_02_l":"middle_02_r");
       var spitze=gabel.position+(gabel.position-mitte).normalized*(s*.019f);
       Punkt(f,9+j,Ort.Hand,spitze,1.977f*Wasser(anteil,hand.eis),dt);
       if(h!=null&&h.ohrringe){
          var a=r.Gelenk(j==0?"drop_l":"drop_r");
          Punkt(f,11+j,Ort.Stein,a.TransformPoint(Vector3.down*.050f),1.118f*Wasser(Max(k.haar*.82f,ohr.haut.aussen),ohr.eis),dt);
       }else f.sitzt[11+j]=false;
       if(h!=null&&h.armreif){
          var a=r.Gelenk(j==0?"hand_l":"hand_r");
          var b=r.Gelenk(j==0?"lowerarm_l":"lowerarm_r");
          var p=Vector3.Lerp(a.position,b.position,.154f)-Vector3.up*(s*.037f);
          Punkt(f,13+j,Ort.Ausrüstung,p,1.24f*Wasser(anteil,hand.eis),dt);
       }else f.sitzt[13+j]=false;
    }
    if(h!=null){
      foreach(var bahn in h.gewebe.bahnen){
        for(int j=0;j<2;j++){
          int slot=15+bahn.nr*2+j;
          int id=bahn.Rand(j*bahn.w/2,(j+1)*bahn.w/2);
          if(id<0){f.sitzt[slot]=false;continue;}
          var kontakt=bahn.p[id];
          int y=Clamp((int)((bahn.ruhe[id].y+.038f)*12/1.86f),0,11);
          var z=k.teile[12*y+bahn.Sektor];
          float fluss=1.38f*Wasser(z.stoff.voll,z.eis);
          Punkt(f,slot,Ort.Stoff,h.ort.TransformPoint(kontakt),fluss,dt,id);
        }
      }
      float dampf=k.hitze*(k.stoff+k.futter*.37f)*Eis(k.eis);
      f.dampf=Min(f.dampf+dt*dampf*57f,3.9f);
      int runden=0;
      while(f.dampf>=1&&runden++<48){
         var b=h.gewebe.bahnen[(int)(Los()*5)];
         int j=(int)(Los()*b.p.Length);
         if(!b.aktiv||!b.Feucht(j))continue;
         var p=root.TransformPoint(b.p[j]);
         if((p-Glutort).sqrMagnitude>1.8f*s*s)continue;
         var dampfV=new Vector3(.061f*(Los()-.5f),.25f+Los()*.124f,.074f*(Los()-.5f));
         Neu(Art.Dunst,p,dampfV,.065f+.062f*Los(),.74f+.423f*Los());f.dampf--;Dunst++;
      }
    }else{
       var z=k.teile[85];
       var lampe=g.hof.Rand(0);
       Punkt(f,15,Ort.Ausrüstung,lampe,1.477f*Wasser(z.stoff.aussen,z.eis),dt);
       for(int j=0;j<2;j++){
          var e=k.teile[36+(j==0?4:7)];
          var rand=g.hof.Rand(j+1);
          Punkt(f,16+j,Ort.Stoff,rand,2.1f*Wasser(e.stoff.voll,e.eis),dt);
       }
    }
 }
 void Viereck(Vector3 p,Vector3 x,Vector3 y,Art art,float t,Color c){
    int i=punkte.Count;
    punkte.Add(p-x-y);punkte.Add(p+x-y);punkte.Add(p+x+y);punkte.Add(p-x+y);
    float k=(float)art;
    werte.Add(new Vector4(-1,-1,k,t));werte.Add(new Vector4(1,-1,k,t));
    werte.Add(new Vector4(1,1,k,t));werte.Add(new Vector4(-1,1,k,t));
    farben.Add(c);farben.Add(c);farben.Add(c);farben.Add(c);
    flaechen.Add(i);flaechen.Add(i+1);flaechen.Add(i+2);flaechen.Add(i+2);flaechen.Add(i+3);flaechen.Add(i);
 }
 void Zeichne(){
   punkte.Clear();werte.Clear();farben.Clear();flaechen.Clear();
   for(int i=0;i<zahl;i++){
     ref var a=ref feld[i];var p=a.p;
     float ab=Vector3.Dot(p-kamera,vorne);
     if(ab<.048f)continue;
     float f=ab*sicht,t=Clamp01(a.t/a.ende);
     float weich=Clamp01((ab-.063f)*2.34f);
     var c=new Color(.641f,.816f,1.059f,weich);
     float len=a.r;
     if(a.art==Art.Regen){
        float nah=Clamp01((ab-.15f)/Max(.33f,(ziel-kamera).magnitude));
        float a0=.173f*(.36f+1.23f*a.saat)*Lerp(.204f,1,nah);
        float w=Max(f*.94f,len);
        c.a*=a0*Clamp(len/w,.36f,1f);
        var y=a.v*(.0047f+.0037f*a.saat);
        var x=Vector3.Cross(vorne,y).normalized;
        Viereck(p,x*w,y,a.art,a.saat,c);
     }else if(a.art==Art.Ring){
        len*=.181f+.819f*Sqrt(t);
        c.a*=.769f*(1-t)*(1-t);
        Viereck(p,Vector3.right*len,Vector3.forward*len,a.art,t,c);
     }else if(a.art==Art.Dunst){
        len*=.325f+1.36f*t;c=new Color(1.05f,.846f,.732f,.093f*Sin(PI*t));
        Viereck(p,rechts*len,oben*len,a.art,a.saat+Uhr*.5f,c);
     }else if(a.art==Art.Flocke){
        c.a*=.183f+.357f*a.saat;
        Viereck(p,rechts*len,oben*len,a.art,a.saat,c);
     }else{
        len=Max(len,1.045f*f);
        c.a*=a.art==Art.Flug?.82f:.49f;
        Vector3 y=a.v-vorne*Vector3.Dot(a.v,vorne);float bewegung=y.magnitude;
        y=bewegung>.01f?y/bewegung:oben;
        Viereck(p,Vector3.Cross(y,vorne)*len,y*(len*1.16f+.00095f*bewegung),a.art,t,c);
     }
   }
   ausgabe.enabled=punkte.Count!=0;
   if(!ausgabe.enabled)return;
   netz.Clear(false);netz.SetVertices(punkte);netz.SetColors(farben);netz.SetUVs(0,werte);netz.SetTriangles(flaechen,0,true);
 }
 public Vector3 Glutort;
 public void Beginn(Camera cam,float dt,float boden,Wetter w,Vector3 ort,Gebiet welt=null,float meer=0){
    gebiet=welt;draussen=welt!=null;
    objekt.layer=draussen?28:0;
    fuss=boden;ziel=ort;wetter=w;Uhr+=dt;Meeresspiegel=meer;
    kamera=cam.transform.position;vorne=cam.transform.forward;
    rechts=cam.transform.right;oben=cam.transform.up;
    sicht=2*Tan(cam.fieldOfView*Deg2Rad*.5f)/Max(640,cam.pixelHeight);
    luft=new Vector3(.948683f,0,.316228f)*w.wind;
    weite=draussen?21.5f:3.58f;
    saeulen=0;
    if(dt>0){
      Feuchte=Clamp01(Feuchte+(w.regen*(1-Feuchte)*.39f-Feuchte*Max(.005f,(1-w.feuchte)*(.028f+.004f*w.wind)))*dt);
      Himmel(dt);
    }
    Shader.SetGlobalVector("_Schauer",new Vector4(Feuchte,w.regen,w.temperatur,Uhr));
 }
 public void Figur(float dt,Spielerin h,Gastkopf g){
    if(h!=null||g!=null)Ablauf(dt,h,g);
 }
 public void Ende(float dt){Bewege(dt);Zeichne();}
 partial void SchaleWeg();
}
}
