using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Aschflut {
// Sichtbare, bewegte Nutztiere als reine Darstellung. Die Weidesimulation liefert
// Kartenposition, Blickrichtung (Bogenmaß wie Fahrt.Richtung), fortlaufende Zeit,
// Tempo (m/s), Zustand und stabile ID. Koordinaten: Karte (x,y) entspricht Welt (x, -y).
public enum Weideart { Kuh=0, Schaf=1 }
public enum Weidezustand { Stehen=0, Grasen=1, Ruhen=2, Gehen=3, Flucht=4, Pause=5 }

public sealed class Weidetiere : IDisposable {
 public const int Varianten=3;
 const int TeilRumpf=0,TeilHals=1,TeilKopf=2,TeilOhr=3,TeilSchwanz=4,TeilObenVorn=5,
           TeilUntenVorn=6,TeilObenHinten=7,TeilUntenHinten=8,TeilHuf=9,TeilAnzahl=10;
 // Spielannahmen: Kuh geht im lateralen Viertakt, das Schaf versetzt diagonal;
 // Flucht nutzt bei der Kuh einen Galopp, beim Schaf einen gebundenen Trab.
 static readonly float[] PhasenKuhGehen={.25f,.75f,0f,.50f};
 static readonly float[] PhasenKuhFlucht={.48f,.60f,0f,.12f};
 static readonly float[] PhasenSchafGehen={.18f,.68f,0f,.50f};
 static readonly float[] PhasenSchafFlucht={.50f,.58f,0f,.08f};
 static readonly float[] KuhFlecken0={-1.15f,-.42f,.85f,.32f, 1.10f,-.18f,.75f,.36f, 2.70f,.30f,.95f,.40f, -2.50f,.36f,.85f,.36f, .20f,.70f,.80f,.25f};
 static readonly float[] KuhFlecken1={.80f,.18f,.75f,.28f, -1.70f,-.15f,.65f,.24f, -2.70f,.45f,.70f,.30f, 1.40f,-.55f,.60f,.22f};
 static readonly float[] KuhFlecken2={.90f,.20f,.55f,.22f, -2.30f,-.30f,.50f,.20f};
 static WeideVorrat geteilt;
 readonly Transform wurzel;
 readonly Dictionary<int,Tier> tiere=new Dictionary<int,Tier>();
 WeideVorrat vorrat;
 bool beendet;

 sealed class Gestalt {
  public Weideart art; public int variante;
  public float laengenF,breitenF,tiefenF,beinF,hochenF;
  public float rumpfHoehe,rumpfVornZ,rumpfHintenZ;
  public float vornHipX,vornHipY,vornHipZ,hintenHipX,hintenHipY,hintenHipZ;
  public float vornHufX,vornHufZ,hintenHufX,hintenHufZ,hufHoehe;
  public float obenVorn,untenVorn,obenHinten,untenHinten;
  public float halsY,halsZ,halsEndY,halsEndZ,kopfNaseY,kopfNaseZ;
  public float grasPitch,grasSenkung,grasAuslage,grasNaseHoehe,lieAblage;
  public float schrittGehen,dutyGehen,hubGehen,schrittFlucht,dutyFlucht,hubFlucht;
  public float ohrX,ohrY,ohrZ,ohrLaenge,ohrBreite,ohrDicke,schwanzY,schwanzZ;
  public float wolle,wollePhase,rau,hufBreite,hufLaenge,hufSep;
  public bool hoerner;
  static readonly Gestalt[] tabelle=new Gestalt[6];
  public static Gestalt Fuer(Weideart art,int variante){
     variante=((variante%Varianten)+Varianten)%Varianten;
     int idx=(int)art*Varianten+variante;
     if(tabelle[idx]==null)tabelle[idx]=new Gestalt().Baue(art,variante);
     return tabelle[idx];
  }
  Gestalt Baue(Weideart a,int v){
     art=a;variante=v;
     if(a==Weideart.Kuh){
        laengenF=v==0?.98f:v==1?1.06f:1.00f;
        breitenF=v==0?1.05f:v==1?.97f:.93f;
        tiefenF=v==0?1.04f:v==1?.98f:.96f;
        beinF=v==0?.99f:v==1?1.02f:1.04f;
        hochenF=v==0?1.00f:v==1?1.01f:1.03f;
        rumpfHoehe=1.00f*hochenF+(beinF-1f)*.35f;
        rumpfVornZ=-.72f*laengenF;rumpfHintenZ=.80f*laengenF;
        vornHipX=.225f*breitenF;vornHipY=-.04f;vornHipZ=-.50f*laengenF;
        hintenHipX=.245f*breitenF;hintenHipY=.02f;hintenHipZ=.56f*laengenF;
        vornHufX=.225f*breitenF;vornHufZ=-.60f*laengenF;
        hintenHufX=.235f*breitenF;hintenHufZ=.64f*laengenF;
        hufHoehe=.085f*hochenF;
        obenVorn=.50f*beinF;untenVorn=.50f*beinF;obenHinten=.56f*beinF;untenHinten=.52f*beinF;
        halsY=.02f*tiefenF;halsZ=-.58f*laengenF;halsEndY=.28f*tiefenF;halsEndZ=-.44f*laengenF;
        kopfNaseY=-.04f*tiefenF;kopfNaseZ=-.52f*laengenF;
        grasPitch=-6f;grasSenkung=.05f;grasAuslage=.46f*laengenF;grasNaseHoehe=.055f;
        lieAblage=.43f*hochenF;
        schrittGehen=.95f*laengenF;dutyGehen=.64f;hubGehen=.10f*hochenF;
        schrittFlucht=1.90f*laengenF;dutyFlucht=.36f;hubFlucht=.20f*hochenF;
        ohrLaenge=v==0?.20f:v==1?.22f:.21f;ohrBreite=.085f;ohrDicke=.028f;
        ohrX=.112f*breitenF;ohrY=.078f*tiefenF;ohrZ=-.060f*laengenF;
        schwanzY=.18f*tiefenF;schwanzZ=.765f*laengenF;
        wolle=0f;wollePhase=0f;rau=.78f;hoerner=v==2;
        hufBreite=.031f*breitenF;hufLaenge=.064f*laengenF;hufSep=.033f*breitenF;
     }else{
        laengenF=v==0?1.00f:v==1?.97f:1.05f;
        breitenF=v==0?1.00f:v==1?1.06f:.94f;
        tiefenF=v==0?1.00f:v==1?1.05f:.95f;
        beinF=v==0?1.00f:v==1?.96f:1.05f;
        hochenF=v==0?1.00f:v==1?.98f:1.03f;
        rumpfHoehe=.56f*hochenF+(beinF-1f)*.18f;
        rumpfVornZ=-.46f*laengenF;rumpfHintenZ=.48f*laengenF;
        vornHipX=.125f*breitenF;vornHipY=-.06f;vornHipZ=-.33f*laengenF;
        hintenHipX=.14f*breitenF;hintenHipY=.01f;hintenHipZ=.36f*laengenF;
        vornHufX=.13f*breitenF;vornHufZ=-.38f*laengenF;
        hintenHufX=.145f*breitenF;hintenHufZ=.41f*laengenF;
        hufHoehe=.055f*hochenF;
        obenVorn=.29f*beinF;untenVorn=.29f*beinF;obenHinten=.31f*beinF;untenHinten=.31f*beinF;
        halsY=.06f*tiefenF;halsZ=-.38f*laengenF;halsEndY=.18f*tiefenF;halsEndZ=-.27f*laengenF;
        kopfNaseY=-.02f*tiefenF;kopfNaseZ=-.25f*laengenF;
        grasPitch=-8f;grasSenkung=.015f;grasAuslage=.18f*laengenF;grasNaseHoehe=.050f;
        lieAblage=.20f*hochenF;
        schrittGehen=.62f*laengenF;dutyGehen=.58f;hubGehen=.075f*hochenF;
        schrittFlucht=1.25f*laengenF;dutyFlucht=.34f;hubFlucht=.15f*hochenF;
        ohrLaenge=v==1?.11f:.115f;ohrBreite=v==1?.050f:.052f;ohrDicke=.020f;
        ohrX=.068f*breitenF;ohrY=.070f*tiefenF;ohrZ=-.050f*laengenF;
        schwanzY=.10f*tiefenF;schwanzZ=.455f*laengenF;
        wolle=v==0?.055f:v==1?.075f:.06f;wollePhase=v*1.7f+.4f;rau=.90f;hoerner=v==2;
        hufBreite=.018f*breitenF;hufLaenge=.036f*laengenF;hufSep=.0155f*breitenF;
     }
     return this;
  }
 }

 sealed class Tier {
  public int id;public Weideart art;public int variante;public Gestalt g;
  public float massstab,versatz,phase,letzteZeit;public bool hatZeit,laeuft;
  public Transform wurzel,rumpf,hals,kopf,ohrL,ohrR,schwanz;
  public Transform[] oben,unten,huf;
  public Vector3[] hufSohlen,hufStuetzen,ziele;
  public float[] hufPitch;
 }

 // Alle Instanzen teilen sich sechs Varianten-Netze und ein Material. Der Vorrat
 // wird erst freigegeben, wenn der letzte Nutzer ihn entlässt.
 sealed class WeideVorrat {
  public int nutzer;
  public readonly Mesh[][] netze=new Mesh[6][];
  public readonly Material stoff;
  public WeideVorrat(){
     stoff=new Material(Daten.Effekt("Wild")){name="Weidetiere · Fell, Horn, Auge"};
     stoff.SetVector("_Wildhaut",new Vector4(0f,0f,0f,1f));
     stoff.SetVector("_Wildruf",new Vector4(0f,0f,0f,1f));
     for(int a=0;a<2;a++)for(int v=0;v<Varianten;v++){
        Gestalt g=Gestalt.Fuer((Weideart)a,v);
        netze[a*Varianten+v]=Baue(g);
     }
  }
  public static WeideVorrat Hole(){
     if(geteilt==null||geteilt.stoff==null||geteilt.netze[0]==null||geteilt.netze[0][0]==null){
        geteilt=new WeideVorrat();
     }
     geteilt.nutzer++;
     return geteilt;
  }
  public static void Frei(WeideVorrat v){
     if(v==null)return;
     v.nutzer--;
     if(v.nutzer>0)return;
     if(geteilt==v)geteilt=null;
     for(int i=0;i<v.netze.Length;i++){
        if(v.netze[i]==null)continue;
        for(int k=0;k<v.netze[i].Length;k++)Daten.Entferne(v.netze[i][k]);
     }
     Daten.Entferne(v.stoff);
  }
  struct Querschnitt {
     public Vector3 mitte,ex,ey;public float rx,ry;
     public Querschnitt(Vector3 m,Vector3 x,Vector3 y,float a,float b){mitte=m;ex=x;ey=y;rx=a;ry=b;}
  }
  sealed class Netzbau {
     readonly List<Vector3> p=new List<Vector3>(1024);
     readonly List<Color32> c=new List<Color32>(1024);
     readonly List<Vector2> uv=new List<Vector2>(1024);
     readonly List<Vector4> m=new List<Vector4>(1024);
     readonly List<int> t=new List<int>(4096);
     public int Anzahl{get{return p.Count;}}
     public int Punkt(Vector3 pos,Color32 farbe,float u,float v,Vector4 stoff){
        int i=p.Count;p.Add(pos);c.Add(farbe);uv.Add(new Vector2(u,v));m.Add(stoff);return i;
     }
     public void Dreieck(int a,int b,int d){t.Add(a);t.Add(b);t.Add(d);}
     public Mesh Fertig(string name){
        Vector3[] vv=p.ToArray();int[] tt=t.ToArray();Vector3[] nn=new Vector3[vv.Length];
        for(int i=0;i<tt.Length;i+=3){
           int a=tt[i],b=tt[i+1],d=tt[i+2];
           Vector3 n=Vector3.Cross(vv[b]-vv[a],vv[d]-vv[a]);
           nn[a]+=n;nn[b]+=n;nn[d]+=n;
        }
        for(int i=0;i<nn.Length;i++){
           if(nn[i].sqrMagnitude<1e-14f)nn[i]=Vector3.up;else nn[i].Normalize();
        }
        Mesh mesh=new Mesh{name=name};
        mesh.vertices=vv;mesh.normals=nn;mesh.colors32=c.ToArray();mesh.uv=uv.ToArray();
        mesh.SetUVs(1,m);mesh.triangles=tt;mesh.RecalculateBounds();
        return mesh;
     }
  }
  static Querschnitt[] RohrYZ(Vector3[] punkte,float[] rx,float[] ry){
     int n=punkte.Length;Querschnitt[] q=new Querschnitt[n];
     for(int i=0;i<n;i++){
        Vector3 a=punkte[i>0?i-1:i],b=punkte[i<n-1?i+1:i];
        Vector3 t=b-a;if(t.sqrMagnitude<1e-10f)t=Vector3.forward;else t.Normalize();
        Vector3 ex=new Vector3(1f,0f,0f);
        Vector3 ey=new Vector3(0f,t.z,-t.y);
        if(ey.sqrMagnitude<1e-6f)ey=new Vector3(0f,1f,0f);else ey.Normalize();
        q[i]=new Querschnitt(punkte[i],ex,ey,rx[i],ry[i]);
     }
     return q;
  }
  static Querschnitt[] RohrFrei(Vector3[] punkte,float[] radien){
     int n=punkte.Length;Querschnitt[] q=new Querschnitt[n];
     for(int i=0;i<n;i++){
        Vector3 a=punkte[i>0?i-1:i],b=punkte[i<n-1?i+1:i];
        Vector3 t=b-a;if(t.sqrMagnitude<1e-10f)t=Vector3.forward;else t.Normalize();
        Vector3 bezug=Abs(t.y)>.92f?Vector3.forward:Vector3.up;
        Vector3 ex=Vector3.Cross(bezug,t);
        if(ex.sqrMagnitude<1e-8f)ex=Vector3.right;else ex.Normalize();
        Vector3 ey=Vector3.Cross(t,ex);
        q[i]=new Querschnitt(punkte[i],ex,ey,radien[i],radien[i]);
     }
     return q;
  }
  static void Rohr(Netzbau nb,Querschnitt[] q,int seiten,bool kappeA,bool kappeB,Vector4 stoff,
                   Func<Vector3,Color32> farbe,float wolle,float phase){
     int n=q.Length;
     int basis=nb.Anzahl;
     for(int i=0;i<n;i++){
        Querschnitt s=q[i];float v=n>1?i/(float)(n-1):0f;
        for(int j=0;j<seiten;j++){
           float a=2f*PI*j/seiten;
           float wob=1f;
           if(wolle>0f)wob=1f+wolle*(.55f*Sin(s.mitte.z*17f+a*3f+phase)+.45f*Sin(a*5f+phase*2.3f-s.mitte.z*9f));
           Vector3 pos=s.mitte+s.ex*(s.rx*Cos(a)*wob)+s.ey*(s.ry*Sin(a)*wob);
           nb.Punkt(pos,farbe(pos),j/(float)seiten,v,stoff);
        }
     }
     for(int i=0;i<n-1;i++)for(int j=0;j<seiten;j++){
        int j2=(j+1)%seiten;
        int a=basis+i*seiten+j,b=basis+i*seiten+j2,d=basis+(i+1)*seiten+j2,e=basis+(i+1)*seiten+j;
        nb.Dreieck(a,b,d);nb.Dreieck(a,d,e);
     }
     if(kappeA){
        Querschnitt s=q[0];int c0=nb.Punkt(s.mitte,farbe(s.mitte),.5f,0f,stoff);
        for(int j=0;j<seiten;j++){
           int j2=(j+1)%seiten;
           nb.Dreieck(c0,basis+j2,basis+j);
        }
     }
     if(kappeB){
        int ring=basis+(n-1)*seiten;Querschnitt s=q[n-1];
        int c1=nb.Punkt(s.mitte,farbe(s.mitte),.5f,1f,stoff);
        for(int j=0;j<seiten;j++){
           int j2=(j+1)%seiten;
           nb.Dreieck(c1,ring+j,ring+j2);
        }
     }
  }
  static void Kugel(Netzbau nb,Vector3 mitte,float rx,float ry,float rz,int seiten,Vector4 stoff,Color32 farbe){
     float[] t={.80f,.42f,0f,-.42f,-.80f};float[] f={.60f,.91f,1f,.91f,.60f};
     Vector3[] pts=new Vector3[t.Length];float[] ax=new float[t.Length];float[] az=new float[t.Length];
     for(int i=0;i<t.Length;i++){pts[i]=new Vector3(mitte.x,mitte.y+t[i]*ry,mitte.z);ax[i]=rx*f[i];az[i]=rz*f[i];}
     Querschnitt[] q=new Querschnitt[pts.Length];
     for(int i=0;i<pts.Length;i++)q[i]=new Querschnitt(pts[i],new Vector3(1f,0f,0f),new Vector3(0f,0f,1f),ax[i],az[i]);
     Rohr(nb,q,seiten,true,true,stoff,p=>farbe,0f,0f);
  }
  static Color32 C32(float r,float g,float b){
     return new Color32((byte)Clamp(RoundToInt(r*255f),0,255),(byte)Clamp(RoundToInt(g*255f),0,255),
                        (byte)Clamp(RoundToInt(b*255f),0,255),0);
  }
  static Color32 C32(Color c){return C32(c.r,c.g,c.b);}
  static Color Misch(Color a,Color b,float t){
     t=Clamp01(t);return new Color(a.r+(b.r-a.r)*t,a.g+(b.g-a.g)*t,a.b+(b.b-a.b)*t,1f);
  }
  static float Glatt(float x){x=Clamp01(x);return x*x*(3f-2f*x);}
  static float Raus3(float x,float y,float z){
     return .5f*Sin(x*1.7f+y*2.3f+z*1.1f)+.3f*Sin(x*3.1f-y*1.3f+z*2.7f)+.2f*Sin(z*4.3f+x*.7f+y*3.3f);
  }
  static float Fleck(Vector3 p,float th0,float z0,float sth,float sz,float stoer){
     float th=Atan2(p.y+.02f,p.x);
     float dth=th-th0;while(dth>PI)dth-=2f*PI;while(dth<-PI)dth+=2f*PI;
     float dz=p.z-z0;
     float d=dth*dth/(sth*sth)+dz*dz/(sz*sz);
     return 1f-d+stoer*(.6f*Sin(p.z*11.3f+th*2.1f+th0*3f)+.4f*Sin(p.z*23.7f-th*3.3f+z0));
  }
  static float FleckMax(Vector3 p,float stoer,float[] b){
     float m=-9f;for(int i=0;i<b.Length;i+=4)m=Max(m,Fleck(p,b[i],b[i+1],b[i+2],b[i+3],stoer));return m;
  }
  static Vector4 FellStoff(Gestalt g){return new Vector4(3f,.02f,g.rau,1f);}
  static Color WollBasis(Gestalt g){
     if(g.variante==0)return new Color(.84f,.80f,.70f);
     if(g.variante==1)return new Color(.92f,.90f,.82f);
     return new Color(.38f,.29f,.19f);
  }
  static Color GesichtFarbe(Gestalt g){
     if(g.variante==0)return new Color(.145f,.12f,.10f);
     if(g.variante==1)return new Color(.72f,.62f,.48f);
     return new Color(.29f,.20f,.13f);
  }
  static Color WolleFarbe(Gestalt g,Vector3 p){
     float n=Raus3(p.x*11f+g.variante*2.3f,p.y*11f,p.z*11f);
     if(g.variante==0)return new Color(.83f+.05f*n,.79f+.045f*n,.69f+.04f*n);
     if(g.variante==1)return new Color(.91f+.04f*n,.885f+.04f*n,.81f+.035f*n);
     Color basis=new Color(.36f+.045f*n,.27f+.035f*n,.18f+.025f*n);
     return Misch(basis,new Color(.47f,.36f,.24f),Glatt((p.y+.02f)/.30f)*.55f);
  }
  static Color32 Ohrfarbe(Gestalt g){
     if(g.art==Weideart.Kuh){
        if(g.variante==0)return C32(.115f,.115f,.135f);
        if(g.variante==1)return C32(.45f,.25f,.12f);
        return C32(.24f,.13f,.08f);
     }
     Color c=GesichtFarbe(g);return C32(c);
  }
  static Color KuhKopfFarbe(Gestalt g,Vector3 p){
     float z0=g.halsZ+g.halsEndZ,ky=g.halsY+g.halsEndY;
     if(g.variante==0){
        float n=Raus3(p.x*9f+3f,p.y*9f,p.z*9f);
        Color weiss=new Color(.86f+.035f*n,.845f+.03f*n,.79f+.025f*n);
        Color dunkel=new Color(.10f+.012f*n,.10f+.012f*n,.115f+.014f*n);
        float maske=Glatt((p.z-(z0-.10f*g.laengenF))/(.08f*g.laengenF))*
                    Glatt((p.y-(ky+.075f*g.tiefenF))/(.06f*g.tiefenF));
        return Misch(weiss,dunkel,maske);
     }
     if(g.variante==1){
        float n=Raus3(p.x*8f+1.3f,p.y*8f,p.z*8f);
        Color braun=new Color(.56f+.045f*n,.31f+.03f*n,.15f+.02f*n);
        Color creme=new Color(.90f,.84f,.72f);
        float blaze=1f-Glatt((Abs(p.x)-.040f*g.breitenF)/(.035f*g.breitenF));
        float maule=Glatt(((z0-.40f*g.laengenF)-p.z)/(.06f*g.laengenF));
        return Misch(braun,creme,Max(blaze*.95f,maule*.9f));
     }
     Color basis=new Color(.28f,.155f,.09f),hell=new Color(.60f,.43f,.30f);
     float m=Glatt(((z0-.37f*g.laengenF)-p.z)/(.07f*g.laengenF));
     return Misch(basis,hell,m*.85f);
  }
  static Color32 Fellfarbe(Gestalt g,Vector3 p){
     if(g.art==Weideart.Kuh){
        float z0=g.halsZ+g.halsEndZ;
        if(p.z<z0-.01f)return C32(KuhKopfFarbe(g,p));
        if(g.variante==0){
           float n=Raus3(p.x*9f,p.y*9f,p.z*9f);
           Color weiss=new Color(.85f+.04f*n,.83f+.035f*n,.78f+.03f*n);
           Color dunkel=new Color(.095f+.012f*n,.10f+.012f*n,.115f+.014f*n);
           float m=Glatt((FleckMax(p,.11f,KuhFlecken0)+.08f)/.16f);
           return C32(Misch(weiss,dunkel,m));
        }
        if(g.variante==1){
           float n=Raus3(p.x*8f+1.3f,p.y*8f,p.z*8f);
           Color braun=new Color(.56f+.045f*n,.31f+.03f*n,.15f+.02f*n);
           Color creme=new Color(.90f,.84f,.72f);
           float m=Glatt((FleckMax(p,.11f,KuhFlecken1)+.08f)/.16f);
           m=Max(m,Glatt((-.17f-p.y)/.10f)*.95f);
           Color col=Misch(braun,creme,m);
           return C32(Misch(col,new Color(.39f,.20f,.095f),Glatt((p.y-.16f)/.14f)*.35f));
        }
        float nn=Raus3(p.x*8f+2.1f,p.y*8f,p.z*8f);
        Color basis=new Color(.275f+.025f*nn,.15f+.015f*nn,.085f+.01f*nn);
        Color col2=Misch(basis,new Color(.43f,.25f,.13f),Glatt((p.y-.02f)/.28f)*.72f);
        float f=FleckMax(p,.11f,KuhFlecken2);
        return C32(Misch(col2,new Color(.82f,.72f,.56f),Glatt((f+.06f)/.14f)*.9f));
     }
     float sz0=g.halsZ+g.halsEndZ;
     Color wolle=WolleFarbe(g,p);
     float kopf=1f-Glatt((p.z-(sz0-.035f))/.07f);
     if(kopf<=.001f)return C32(wolle);
     Color gesicht=GesichtFarbe(g);
     float lz=p.z-sz0;
     float wKap=Glatt((lz+.155f)/.105f);
     Color kf=Misch(gesicht,wolle,wKap);
     if(g.variante==1){
        kf=Misch(kf,new Color(.84f,.74f,.60f),Glatt((-.215f-lz)/.05f)*.6f);
     }else{
        Color maul=g.variante==0?new Color(.32f,.25f,.21f):new Color(.55f,.40f,.27f);
        kf=Misch(kf,maul,Glatt((-.205f-lz)/.05f)*.7f);
     }
     return C32(Misch(wolle,kf,kopf));
  }
  static Color32 Beinfarbe(Gestalt g,bool vorn,bool oben,float t){
     if(g.art==Weideart.Kuh){
        if(g.variante==0){
           float n=Raus3(t*7f,vorn?1.3f:2.1f,oben?3.1f:.7f);
           Color weiss=new Color(.85f+.03f*n,.83f+.03f*n,.78f+.025f*n);
           return C32(Misch(weiss,new Color(.68f,.66f,.61f),Glatt((t-.72f)/.28f)*.4f));
        }
        if(g.variante==1){
           Color braun=new Color(.56f,.31f,.15f),creme=new Color(.90f,.84f,.72f);
           if(oben)return C32(Misch(braun,creme,Glatt((t-.22f)/.50f)));
           return C32(Misch(creme,new Color(.77f,.71f,.59f),Glatt((t-.6f)/.4f)*.5f));
        }
        Color basis=new Color(.295f,.16f,.095f);
        return C32(Misch(basis,new Color(.20f,.11f,.07f),t*.4f));
     }
     Color woll=WollBasis(g),ges=GesichtFarbe(g);
     if(oben)return C32(Misch(woll,ges,Glatt((t-.28f)/.35f)));
     return C32(Misch(ges,Misch(ges,new Color(.06f,.05f,.045f),.55f),Glatt((t-.45f)/.55f)));
  }
  static Mesh RumpfNetz(Gestalt g,string name){
     Netzbau nb=new Netzbau();Vector4 fell=FellStoff(g);
     if(g.art==Weideart.Kuh){
        float[] zs={-.72f,-.66f,-.55f,-.40f,-.20f,.05f,.30f,.52f,.68f,.78f,.82f};
        float[] ys={.00f,-.01f,-.02f,-.01f,-.02f,-.03f,-.01f,.01f,.02f,.03f,.03f};
        float[] rxs={.15f,.22f,.255f,.275f,.295f,.305f,.295f,.275f,.235f,.17f,.09f};
        float[] rys={.22f,.29f,.34f,.375f,.385f,.39f,.375f,.335f,.28f,.20f,.11f};
        Vector3[] pts=new Vector3[zs.Length];float[] ax=new float[zs.Length],ay=new float[zs.Length];
        for(int i=0;i<zs.Length;i++){
           pts[i]=new Vector3(0f,ys[i]*g.tiefenF,zs[i]*g.laengenF);
           ax[i]=rxs[i]*g.breitenF;ay[i]=rys[i]*g.tiefenF;
        }
        Rohr(nb,RohrYZ(pts,ax,ay),26,true,true,fell,p=>Fellfarbe(g,p),g.wolle,g.wollePhase);
        float uf=g.variante==0?1.05f:g.variante==1?1.0f:.90f;
        Vector3[] up={
           new Vector3(0f,-.32f*g.tiefenF,.30f*g.laengenF),new Vector3(0f,-.35f*g.tiefenF,.31f*g.laengenF),
           new Vector3(0f,-.40f*g.tiefenF,.32f*g.laengenF),new Vector3(0f,-.44f*g.tiefenF,.32f*g.laengenF),
           new Vector3(0f,-.475f*g.tiefenF,.31f*g.laengenF),new Vector3(0f,-.495f*g.tiefenF,.30f*g.laengenF)};
        float[] urx={.06f,.10f,.125f,.115f,.075f,.025f},ury={.07f,.11f,.14f,.13f,.09f,.03f};
        float[] uax=new float[6],uay=new float[6];
        for(int i=0;i<6;i++){uax[i]=urx[i]*g.breitenF*uf;uay[i]=ury[i]*uf;}
        Vector4 euterStoff=new Vector4(3f,.02f,.86f,1f);
        Rohr(nb,RohrYZ(up,uax,uay),16,true,true,euterStoff,
             p=>{float n=Raus3(p.x*8f,p.y*8f,p.z*8f);return C32(.80f+.04f*n,.63f+.035f*n,.55f+.03f*n);},0f,0f);
        for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
           float tx=sx*.055f*g.breitenF*uf,tz=.31f*g.laengenF+sz*.055f*uf;
           Vector3[] tp={new Vector3(tx,-.47f*g.tiefenF,tz),new Vector3(tx,-.495f*g.tiefenF,tz),new Vector3(tx,-.52f*g.tiefenF,tz),new Vector3(tx,-.535f*g.tiefenF,tz)};
           float[] trx={.020f,.018f,.013f,.008f},tryy={.020f,.018f,.013f,.008f};
           Rohr(nb,RohrYZ(tp,trx,tryy),8,true,true,euterStoff,p=>C32(.78f,.60f,.53f),0f,0f);
        }
     }else{
        float[] zs={-.46f,-.41f,-.32f,-.18f,.00f,.18f,.34f,.44f,.48f};
        float[] ys={.00f,-.01f,-.02f,-.03f,-.04f,-.03f,-.01f,.01f,.015f};
        float[] rxs={.075f,.12f,.15f,.18f,.20f,.205f,.18f,.13f,.075f};
        float[] rys={.11f,.16f,.21f,.245f,.265f,.26f,.225f,.17f,.095f};
        Vector3[] pts=new Vector3[zs.Length];float[] ax=new float[zs.Length],ay=new float[zs.Length];
        for(int i=0;i<zs.Length;i++){
           pts[i]=new Vector3(0f,ys[i]*g.tiefenF,zs[i]*g.laengenF);
           ax[i]=rxs[i]*g.breitenF;ay[i]=rys[i]*g.tiefenF;
        }
        Rohr(nb,RohrYZ(pts,ax,ay),24,true,true,fell,p=>Fellfarbe(g,p),g.wolle,g.wollePhase);
        Vector4 hautEuter=new Vector4(3f,.02f,.86f,1f);
        for(int sx=-1;sx<=1;sx+=2){float x=sx*.035f*g.breitenF,z=.20f*g.laengenF;Vector3[] ep={new Vector3(x,-.24f*g.tiefenF,z),new Vector3(x,-.275f*g.tiefenF,z),new Vector3(x,-.305f*g.tiefenF,z)};float[] ex={.026f,.022f,.008f},ey={.025f,.019f,.007f};Rohr(nb,RohrYZ(ep,ex,ey),8,true,true,hautEuter,p=>C32(.75f,.59f,.52f),0,0);}
     }
     return nb.Fertig(name);
  }
  static Mesh HalsNetz(Gestalt g,string name){
     Netzbau nb=new Netzbau();bool kuh=g.art==Weideart.Kuh;
     float[] ts={0f,.18f,.4f,.62f,.82f,1f};
     float[] prx={1f,.98f,.92f,.84f,.75f,.66f},pry={1f,.97f,.90f,.82f,.74f,.66f};
     float brx=(kuh?.19f:.135f)*g.breitenF,bry=(kuh?.215f:.155f)*g.tiefenF;
     Vector3[] pts=new Vector3[ts.Length];float[] ax=new float[ts.Length],ay=new float[ts.Length];
     for(int i=0;i<ts.Length;i++){
        float t=ts[i],bogen=(kuh?.025f*g.tiefenF:.012f*g.tiefenF)*Sin(t*PI);
        pts[i]=new Vector3(0f,g.halsEndY*t+bogen,g.halsEndZ*t);
        ax[i]=brx*prx[i];ay[i]=bry*pry[i];
     }
     Rohr(nb,RohrYZ(pts,ax,ay),20,true,true,FellStoff(g),
          p=>Fellfarbe(g,new Vector3(p.x,g.halsY+p.y,g.halsZ+p.z)),kuh?0f:g.wolle*.5f,g.wollePhase+1.3f);
     return nb.Fertig(name);
  }
  static Mesh KopfNetz(Gestalt g,string name){
     Netzbau nb=new Netzbau();bool kuh=g.art==Weideart.Kuh;
     float z0=g.halsZ+g.halsEndZ,y0=g.halsY+g.halsEndY;
     Vector4 fell=FellStoff(g),horn=new Vector4(4f,.05f,.42f,1f),auge=new Vector4(6f,0f,.10f,1f),haut=new Vector4(0f,0f,.38f,1f);
     Func<Vector3,Color32> farbe=p=>Fellfarbe(g,new Vector3(p.x,y0+p.y,z0+p.z));
     if(kuh){
        float[] zs={-.02f,-.10f,-.20f,-.30f,-.40f,-.47f,-.52f,-.545f};
        float[] ys={.015f,.020f,.010f,-.010f,-.025f,-.035f,-.040f,-.040f};
        float[] rxs={.105f,.118f,.108f,.082f,.070f,.076f,.060f,.040f};
        float[] rys={.125f,.135f,.125f,.098f,.078f,.070f,.050f,.030f};
        Vector3[] pts=new Vector3[zs.Length];float[] ax=new float[zs.Length],ay=new float[zs.Length];
        for(int i=0;i<zs.Length;i++){
           pts[i]=new Vector3(0f,ys[i]*g.tiefenF,zs[i]*g.laengenF);
           ax[i]=rxs[i]*g.breitenF;ay[i]=rys[i]*g.tiefenF;
        }
        Rohr(nb,RohrYZ(pts,ax,ay),22,true,true,fell,farbe,0f,0f);
        for(int s=-1;s<=1;s+=2){
           Kugel(nb,new Vector3(s*.105f*g.breitenF,.048f*g.tiefenF,-.155f*g.laengenF),
                 .030f*g.breitenF,.034f*g.tiefenF,.032f*g.laengenF,10,auge,C32(.085f,.06f,.035f));
           Kugel(nb,new Vector3(s*.028f*g.breitenF,-.040f*g.tiefenF,-.542f*g.laengenF),
                 .013f*g.breitenF,.011f*g.tiefenF,.010f*g.laengenF,8,haut,C32(.08f,.06f,.06f));
        }
        if(g.hoerner){
           for(int s=-1;s<=1;s+=2){
              Vector3[] hp={
                 new Vector3(s*.075f*g.breitenF,.115f*g.tiefenF,-.055f*g.laengenF),
                 new Vector3(s*.115f*g.breitenF,.155f*g.tiefenF,-.050f*g.laengenF),
                 new Vector3(s*.155f*g.breitenF,.190f*g.tiefenF,-.035f*g.laengenF),
                 new Vector3(s*.175f*g.breitenF,.230f*g.tiefenF,-.015f*g.laengenF)};
              float[] hr={.024f*g.breitenF,.021f*g.breitenF,.016f*g.breitenF,.006f*g.breitenF};
              Rohr(nb,RohrFrei(hp,hr),10,true,true,horn,
                   p=>{float t=Glatt((p.y-.115f*g.tiefenF)/(.11f*g.tiefenF));return C32(.78f+.08f*t,.70f+.08f*t,.55f+.08f*t);},0f,0f);
           }
        }
     }else{
        float[] zs={-.015f,-.065f,-.12f,-.17f,-.215f,-.25f,-.268f};
        float[] ys={.010f,.012f,.004f,-.008f,-.016f,-.020f,-.020f};
        float[] rxs={.072f,.078f,.066f,.048f,.042f,.044f,.032f};
        float[] rys={.082f,.088f,.076f,.058f,.046f,.038f,.026f};
        Vector3[] pts=new Vector3[zs.Length];float[] ax=new float[zs.Length],ay=new float[zs.Length];
        for(int i=0;i<zs.Length;i++){
           pts[i]=new Vector3(0f,ys[i]*g.tiefenF,zs[i]*g.laengenF);
           ax[i]=rxs[i]*g.breitenF;ay[i]=rys[i]*g.tiefenF;
        }
        Rohr(nb,RohrYZ(pts,ax,ay),20,true,true,fell,farbe,0f,0f);
        for(int s=-1;s<=1;s+=2){
           Kugel(nb,new Vector3(s*.064f*g.breitenF,.038f*g.tiefenF,-.105f*g.laengenF),
                 .020f*g.breitenF,.024f*g.tiefenF,.022f*g.laengenF,10,auge,C32(.07f,.05f,.03f));
           Kugel(nb,new Vector3(s*.019f*g.breitenF,-.020f*g.tiefenF,-.256f*g.laengenF),
                 .009f*g.breitenF,.008f*g.tiefenF,.008f*g.laengenF,8,haut,C32(.07f,.055f,.05f));
        }
        if(g.hoerner){
           for(int s=-1;s<=1;s+=2){
              Vector3[] hp={
                 new Vector3(s*.060f*g.breitenF,.070f*g.tiefenF,-.035f*g.laengenF),
                 new Vector3(s*.110f*g.breitenF,.100f*g.tiefenF,-.020f*g.laengenF),
                 new Vector3(s*.150f*g.breitenF,.095f*g.tiefenF,.010f*g.laengenF),
                 new Vector3(s*.170f*g.breitenF,.055f*g.tiefenF,.035f*g.laengenF),
                 new Vector3(s*.155f*g.breitenF,.010f*g.tiefenF,.030f*g.laengenF)};
              float[] hr={.026f*g.breitenF,.024f*g.breitenF,.020f*g.breitenF,.014f*g.breitenF,.006f*g.breitenF};
              Rohr(nb,RohrFrei(hp,hr),10,true,true,horn,
                   p=>{float t=Glatt((p.y-.01f*g.tiefenF)/(.11f*g.tiefenF));return C32(.60f+.14f*t,.52f+.12f*t,.38f+.10f*t);},0f,0f);
           }
        }
     }
     return nb.Fertig(name);
  }
  static Mesh OhrNetz(Gestalt g,string name){
     Netzbau nb=new Netzbau();
     float[] ts={0f,.2f,.45f,.7f,.9f,1f};
     float[] pd={1f,.95f,.8f,.6f,.4f,.18f},pb={.55f,1f,1f,.82f,.5f,.16f};
     float droop=(g.art==Weideart.Kuh?.085f:.055f);
     Querschnitt[] q=new Querschnitt[ts.Length];
     for(int i=0;i<ts.Length;i++){
        float t=ts[i],x=t*g.ohrLaenge,y=-droop*Pow(t,1.6f);
        q[i]=new Querschnitt(new Vector3(x,y,0f),new Vector3(0f,1f,0f),new Vector3(0f,0f,1f),
                             g.ohrDicke*pd[i],g.ohrBreite*pb[i]);
     }
     Color32 oc=Ohrfarbe(g);
     Func<Vector3,Color32> farbe=p=>{
        float ton=.92f+.10f*Glatt(p.x/Max(.001f,g.ohrLaenge));
        return new Color32((byte)Clamp(RoundToInt(oc.r*ton),0,255),(byte)Clamp(RoundToInt(oc.g*ton),0,255),
                           (byte)Clamp(RoundToInt(oc.b*ton),0,255),0);
     };
     Rohr(nb,q,12,true,true,FellStoff(g),farbe,0f,0f);
     return nb.Fertig(name);
  }
  static Mesh SchwanzNetz(Gestalt g,string name){
     Netzbau nb=new Netzbau();bool kuh=g.art==Weideart.Kuh;
     Vector3[] pts;float[] rx,ry;
     if(kuh){
        pts=new Vector3[]{new Vector3(0f,0f,0f),new Vector3(0f,-.06f,.07f),new Vector3(0f,-.22f,.13f),
             new Vector3(0f,-.44f,.16f),new Vector3(0f,-.64f,.15f),new Vector3(0f,-.78f,.12f),
             new Vector3(0f,-.86f,.10f),new Vector3(0f,-.94f,.07f),new Vector3(0f,-.99f,.04f)};
        rx=new float[]{.042f,.044f,.040f,.035f,.030f,.026f,.046f,.042f,.018f};
        ry=new float[]{.042f,.040f,.038f,.033f,.028f,.024f,.040f,.036f,.015f};
        for(int i=0;i<pts.Length;i++){pts[i].y*=g.tiefenF;pts[i].z*=g.laengenF;rx[i]*=g.breitenF;ry[i]*=g.tiefenF;}
        Color32 tuft=g.variante==0?C32(.10f,.10f,.11f):g.variante==1?C32(.22f,.13f,.08f):C32(.08f,.06f,.05f);
        Func<Vector3,Color32> farbe=p=>{
           if(p.y<-.78f*g.tiefenF)return tuft;
           return Fellfarbe(g,new Vector3(p.x,g.schwanzY+p.y,g.schwanzZ+p.z));
        };
        Rohr(nb,RohrYZ(pts,rx,ry),14,true,true,FellStoff(g),farbe,0f,0f);
     }else{
        pts=new Vector3[]{new Vector3(0f,0f,0f),new Vector3(0f,-.04f,.05f),new Vector3(0f,-.11f,.085f),
             new Vector3(0f,-.18f,.10f),new Vector3(0f,-.25f,.085f),new Vector3(0f,-.29f,.055f)};
        rx=new float[]{.055f,.062f,.058f,.050f,.036f,.015f};
        ry=new float[]{.050f,.060f,.058f,.050f,.036f,.015f};
        for(int i=0;i<pts.Length;i++){pts[i].y*=g.tiefenF;pts[i].z*=g.laengenF;rx[i]*=g.breitenF;ry[i]*=g.tiefenF;}
        Func<Vector3,Color32> farbe=p=>Fellfarbe(g,new Vector3(p.x,g.schwanzY+p.y,g.schwanzZ+p.z));
        Rohr(nb,RohrYZ(pts,rx,ry),14,true,true,FellStoff(g),farbe,g.wolle*.5f,g.wollePhase+2.1f);
     }
     return nb.Fertig(name);
  }
  static Mesh BeinNetz(Gestalt g,bool vorn,bool oben,string name){
     Netzbau nb=new Netzbau();bool kuh=g.art==Weideart.Kuh;
     float len=vorn?(oben?g.obenVorn:g.untenVorn):(oben?g.obenHinten:g.untenHinten);
     float[] ts;float[] frx,frz;
     if(kuh){
        if(oben){
           ts=new float[]{0f,.22f,.5f,.78f,1f};
           if(vorn){frx=new float[]{.102f,.090f,.075f,.064f,.068f};frz=new float[]{.128f,.112f,.090f,.075f,.076f};}
           else{frx=new float[]{.125f,.112f,.090f,.068f,.067f};frz=new float[]{.160f,.140f,.110f,.082f,.078f};}
        }else{
           ts=new float[]{0f,.2f,.45f,.7f,.9f,1f};
           if(vorn){frx=new float[]{.056f,.046f,.038f,.036f,.040f,.044f};frz=new float[]{.060f,.050f,.041f,.038f,.044f,.050f};}
           else{frx=new float[]{.060f,.050f,.041f,.039f,.043f,.047f};frz=new float[]{.064f,.053f,.044f,.041f,.047f,.053f};}
        }
     }else{
        if(oben){
           ts=new float[]{0f,.22f,.5f,.78f,1f};
           if(vorn){frx=new float[]{.070f,.062f,.054f,.045f,.041f};frz=new float[]{.082f,.072f,.062f,.050f,.044f};}
           else{frx=new float[]{.080f,.070f,.058f,.046f,.041f};frz=new float[]{.094f,.082f,.066f,.052f,.045f};}
        }else{
           ts=new float[]{0f,.2f,.45f,.7f,.9f,1f};
           frx=new float[]{.036f,.031f,.026f,.025f,.028f,.031f};
           frz=new float[]{.040f,.034f,.028f,.026f,.031f,.034f};
        }
     }
     Querschnitt[] q=new Querschnitt[ts.Length];
     for(int i=0;i<ts.Length;i++){
        float t=ts[i];
        q[i]=new Querschnitt(new Vector3(0f,-t*len,0f),new Vector3(1f,0f,0f),new Vector3(0f,0f,1f),
                             frx[i]*g.breitenF,frz[i]*g.tiefenF);
     }
     Func<Vector3,Color32> farbe=p=>Beinfarbe(g,vorn,oben,Clamp01(-p.y/Max(.001f,len)));
     float wolle=(!kuh&&oben)?g.wolle*.35f:0f;
     Rohr(nb,q,14,true,true,FellStoff(g),farbe,wolle,g.wollePhase+1.1f);
     return nb.Fertig(name);
  }
  static Mesh HufNetz(Gestalt g,string name){
     Netzbau nb=new Netzbau();Vector4 horn=new Vector4(4f,.05f,.42f,1f);
     float h=g.hufHoehe;
     float[] ts={0f,.22f,.55f,.82f,1f};
     float[] fr={.80f,.94f,1f,1f,.86f},fz={.70f,.86f,1f,1f,.90f},zc={.010f,.004f,-.002f,-.006f,-.004f};
     for(int s=-1;s<=1;s+=2){
        Querschnitt[] q=new Querschnitt[ts.Length];
        for(int i=0;i<ts.Length;i++){
           float t=ts[i];
           q[i]=new Querschnitt(new Vector3(s*g.hufSep,-t*h,zc[i]*g.hufLaenge),
                                new Vector3(1f,0f,0f),new Vector3(0f,0f,1f),g.hufBreite*fr[i],g.hufLaenge*fz[i]);
        }
        Func<Vector3,Color32> farbe=p=>{
           float t=Clamp01(-p.y/Max(.001f,h)),sch=.80f+.20f*Glatt((t-.35f)/.65f);
           return C32(.24f*sch,.20f*sch,.155f*sch);
        };
        Rohr(nb,q,12,true,true,horn,farbe,0f,0f);
     }
     return nb.Fertig(name);
  }
  static Mesh[] Baue(Gestalt g){
     Mesh[] n=new Mesh[TeilAnzahl];
     string art=g.art==Weideart.Kuh?"Kuh":"Schaf",b="Weide · "+art+" "+g.variante+" · ";
     n[TeilRumpf]=RumpfNetz(g,b+"Rumpf");n[TeilHals]=HalsNetz(g,b+"Hals");n[TeilKopf]=KopfNetz(g,b+"Kopf");
     n[TeilOhr]=OhrNetz(g,b+"Ohr");n[TeilSchwanz]=SchwanzNetz(g,b+"Schwanz");
     n[TeilObenVorn]=BeinNetz(g,true,true,b+"Vorderbein oben");n[TeilUntenVorn]=BeinNetz(g,true,false,b+"Vorderbein unten");
     n[TeilObenHinten]=BeinNetz(g,false,true,b+"Hinterbein oben");n[TeilUntenHinten]=BeinNetz(g,false,false,b+"Hinterbein unten");
     n[TeilHuf]=HufNetz(g,b+"Huf");
     return n;
  }
 }

 public Weidetiere(Transform eltern=null){
    wurzel=Daten.Gruppe("Weidetiere",eltern).transform;
    vorrat=WeideVorrat.Hole();
 }
 public int Anzahl{get{return tiere.Count;}}
 public bool Enthaelt(int id){return tiere.ContainsKey(id);}

 static float Streu(int id,int salz){
    unchecked{
       uint h=(uint)id*2654435761u+(uint)salz*2246822519u+0x9E3779B9u;
       h^=h>>15;h*=2246822519u;h^=h>>13;h*=3266489917u;h^=h>>16;
       return (h&0xFFFFFFu)*(1f/16777216f);
    }
 }
 static float Frac(float x){return x-Floor(x);}
 static bool IstZahl(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}
 public static int VarianteFuer(int id,Weideart art){return Min(Varianten-1,(int)(Streu(id,7+(int)art*13)*Varianten));}

 static float Boden(Func<Vector2,float> boden,Vector2 p,float ersatz){
    if(boden==null)return ersatz;
    float h=boden(p);return IstZahl(h)?h:ersatz;
 }

 void WirfWennBeendet(){if(beendet)throw new ObjectDisposedException("Weidetiere");}

 Transform BaueTeil(Transform vater,string name,Mesh mesh){
    GameObject go=Daten.Gruppe(name,vater);go.layer=28;
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    MeshRenderer r=go.AddComponent<MeshRenderer>();
    r.sharedMaterial=vorrat.stoff;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
    return go.transform;
 }
 Vector3[] SohlenPunkte(Mesh huf,float hoehe){
    Vector3[] v=huf.vertices;List<Vector3> liste=new List<Vector3>();
    for(int i=0;i<v.Length;i++)if(v[i].y<=-hoehe*.99f)liste.Add(v[i]);
    if(liste.Count==0)liste.Add(new Vector3(0f,-hoehe,0f));
    return liste.ToArray();
 }
 Vector3[] StuetzPunkte(Mesh huf,float hoehe){
    Vector3[] v=huf.vertices;Vector3[] k=new Vector3[4];float[] beste={-9e9f,-9e9f,-9e9f,-9e9f};
    bool fund=false;
    for(int i=0;i<v.Length;i++){
       if(v[i].y>-hoehe*.99f)continue;
       fund=true;
       float s0=v[i].x+v[i].z,s1=v[i].x-v[i].z,s2=-v[i].x+v[i].z,s3=-v[i].x-v[i].z;
       if(s0>beste[0]){beste[0]=s0;k[0]=v[i];}
       if(s1>beste[1]){beste[1]=s1;k[1]=v[i];}
       if(s2>beste[2]){beste[2]=s2;k[2]=v[i];}
       if(s3>beste[3]){beste[3]=s3;k[3]=v[i];}
    }
    if(!fund){for(int j=0;j<4;j++)k[j]=new Vector3(0f,-hoehe,0f);}
    return k;
 }
 Tier Erzeuge(int id,Weideart art,int variante){
    if(art!=Weideart.Kuh&&art!=Weideart.Schaf)throw new ArgumentOutOfRangeException("art","Weidetiere · unbekannte Art");
    variante=((variante%Varianten)+Varianten)%Varianten;
    Gestalt g=Gestalt.Fuer(art,variante);
    Tier t=new Tier{id=id,art=art,variante=variante,g=g};
    Mesh[] netze=vorrat.netze[(int)art*Varianten+variante];
    t.massstab=1f+(Streu(id,31+(int)art*7+variante)-.5f)*.07f;
    t.versatz=Streu(id,53+(int)art*11+variante);
    t.wurzel=Daten.Gruppe("Weidetier #"+id+" · "+(art==Weideart.Kuh?"Kuh":"Schaf"),wurzel).transform;
    t.wurzel.gameObject.layer=28;
    t.wurzel.localScale=new Vector3(t.massstab,t.massstab,t.massstab);
    t.rumpf=BaueTeil(t.wurzel,"Rumpf",netze[TeilRumpf]);
    t.hals=BaueTeil(t.rumpf,"Hals",netze[TeilHals]);
    t.hals.localPosition=new Vector3(0f,g.halsY,g.halsZ);
    t.kopf=BaueTeil(t.hals,"Kopf",netze[TeilKopf]);
    t.kopf.localPosition=new Vector3(0f,g.halsEndY,g.halsEndZ);
    t.ohrL=BaueTeil(t.kopf,"Ohr L",netze[TeilOhr]);t.ohrR=BaueTeil(t.kopf,"Ohr R",netze[TeilOhr]);
    t.ohrL.localPosition=new Vector3(-g.ohrX,g.ohrY,g.ohrZ);t.ohrR.localPosition=new Vector3(g.ohrX,g.ohrY,g.ohrZ);
    t.schwanz=BaueTeil(t.rumpf,"Schwanz",netze[TeilSchwanz]);
    t.schwanz.localPosition=new Vector3(0f,g.schwanzY,g.schwanzZ);
    t.oben=new Transform[4];t.unten=new Transform[4];t.huf=new Transform[4];
    t.ziele=new Vector3[4];t.hufPitch=new float[4];
    for(int i=0;i<4;i++){
       bool vorn=i<2;int seite=(i%2==0)?-1:1;string n=(vorn?"Vorn":"Hinten")+(seite<0?"L":"R");
       t.oben[i]=BaueTeil(t.wurzel,n+" · Oben",netze[vorn?TeilObenVorn:TeilObenHinten]);
       t.unten[i]=BaueTeil(t.wurzel,n+" · Unten",netze[vorn?TeilUntenVorn:TeilUntenHinten]);
       t.huf[i]=BaueTeil(t.wurzel,n+" · Huf",netze[TeilHuf]);
    }
    t.hufSohlen=SohlenPunkte(netze[TeilHuf],g.hufHoehe);
    t.hufStuetzen=StuetzPunkte(netze[TeilHuf],g.hufHoehe);
    tiere.Add(id,t);
    SetzePose(t,Vector2.zero,0f,0f,0f,Weidezustand.Stehen,null);
    t.hatZeit=false;t.laeuft=false;t.phase=0f;t.letzteZeit=0f;
    return t;
 }
 public bool Anlegen(int id,Weideart art,int variante=-1){
    WirfWennBeendet();
    if(tiere.ContainsKey(id))return false;
    if(variante<0)variante=VarianteFuer(id,art);
    Erzeuge(id,art,variante);return true;
 }
 public bool Stelle(int id,Weideart art,Vector2 position,float richtung,float zeit,float tempo,Weidezustand zustand,Func<Vector2,float> boden){
    WirfWennBeendet();
    if(!tiere.ContainsKey(id))Erzeuge(id,art,VarianteFuer(id,art));
    return Aktualisiere(id,position,richtung,zeit,tempo,zustand,boden);
 }
 public bool Stelle(int id,Weideart art,int variante,Vector2 position,float richtung,float zeit,float tempo,Weidezustand zustand,Func<Vector2,float> boden){
    WirfWennBeendet();
    if(!tiere.ContainsKey(id))Erzeuge(id,art,variante);
    return Aktualisiere(id,position,richtung,zeit,tempo,zustand,boden);
 }
 public bool Aktualisiere(int id,Vector2 position,float richtung,float zeit,float tempo,Weidezustand zustand,Func<Vector2,float> boden){
    WirfWennBeendet();
    Tier t;
    if(!tiere.TryGetValue(id,out t))return false;
    if(!IstZahl(position.x)||!IstZahl(position.y)||!IstZahl(richtung))
       throw new ArgumentException("Weidetiere · Position oder Blickrichtung ist keine endliche Zahl");
    if(!IstZahl(zeit))throw new ArgumentException("Weidetiere · Animationszeit ist keine endliche Zahl");
    if(!IstZahl(tempo))throw new ArgumentException("Weidetiere · Tempo ist keine endliche Zahl");
    if((int)zustand<0||(int)zustand>5)throw new ArgumentOutOfRangeException("zustand","Weidetiere · unbekannter Zustand");
    if(tempo<0f)tempo=0f;
    SetzePose(t,position,richtung,zeit,tempo,zustand,boden);
    return true;
 }
 public bool Sichtbar(int id,bool sichtbar){
    WirfWennBeendet();
    Tier t;if(!tiere.TryGetValue(id,out t))return false;
    t.wurzel.gameObject.SetActive(sichtbar);return true;
 }
 public bool Entferne(int id){
    WirfWennBeendet();
    Tier t;if(!tiere.TryGetValue(id,out t))return false;
    tiere.Remove(id);
    if(t.wurzel){t.wurzel.gameObject.SetActive(false);Daten.Entferne(t.wurzel.gameObject);}
    return true;
 }
 Vector3 HufPunkt(Tier t,int i){
    Vector3 s=Vector3.zero;Vector3[] p=t.hufSohlen;
    for(int k=0;k<p.Length;k++)s+=t.huf[i].TransformPoint(p[k]);
    return s/Max(1,p.Length);
 }
 // Misst an den tatsächlichen untersten Netzvertices der vier Hufe:
 // hufer = Weltposition der Sohlenmitte, abstand = Höhe über dem Boden (negativ = eingedrückt).
 // Reihenfolge: 0 VornL, 1 VornR, 2 HintL, 3 HintR.
 public bool HufMessung(int id,Vector3[] hufer,float[] abstand,Func<Vector2,float> boden){
    WirfWennBeendet();
    if(hufer==null||abstand==null||hufer.Length<4||abstand.Length<4)
       throw new ArgumentException("Weidetiere · HufMessung braucht vier Plätze");
    Tier t;if(!tiere.TryGetValue(id,out t))return false;
    Vector3[] p=t.hufSohlen;
    for(int i=0;i<4;i++){
       Vector3 sum=Vector3.zero;float minFrei=float.PositiveInfinity;
       for(int k=0;k<p.Length;k++){
          Vector3 w=t.huf[i].TransformPoint(p[k]);sum+=w;
          float hue=w.y-Boden(boden,new Vector2(w.x,-w.z),0f);
          if(hue<minFrei)minFrei=hue;
       }
       hufer[i]=sum/Max(1,p.Length);
       abstand[i]=minFrei;
    }
    return true;
 }
 // Actual teat anchor in the animated body transform, including variant, scale and terrain pose.
 public bool EuterPunkte(int id,out Vector3 links,out Vector3 rechts){links=rechts=default;Tier t;if(beendet||!tiere.TryGetValue(id,out t)||!t.wurzel.gameObject.activeInHierarchy)return false;var g=t.g;if(t.art==Weideart.Kuh){float uf=g.variante==0?1.05f:g.variante==1?1f:.90f;links=t.rumpf.TransformPoint(new Vector3(-.055f*g.breitenF*uf,-.52f*g.tiefenF,.31f*g.laengenF));rechts=t.rumpf.TransformPoint(new Vector3(.055f*g.breitenF*uf,-.52f*g.tiefenF,.31f*g.laengenF));}else{links=t.rumpf.TransformPoint(new Vector3(-.035f*g.breitenF,-.29f*g.tiefenF,.20f*g.laengenF));rechts=t.rumpf.TransformPoint(new Vector3(.035f*g.breitenF,-.29f*g.tiefenF,.20f*g.laengenF));}return true;}
 public float HufAbstand(int id,int a,int b){
    WirfWennBeendet();
    Tier t;if(!tiere.TryGetValue(id,out t))throw new KeyNotFoundException("Weidetiere · unbekannte ID "+id);
    if(a<0||a>3||b<0||b>3)throw new ArgumentOutOfRangeException("a","Weidetiere · Hufindex 0..3");
    Vector3 pa=HufPunkt(t,a),pb=HufPunkt(t,b);
    float dx=pa.x-pb.x,dz=pa.z-pb.z;return Sqrt(dx*dx+dz*dz);
 }
 public void Dispose(){
    if(beendet)return;
    beendet=true;
    foreach(Tier t in tiere.Values){
       if(t.wurzel){t.wurzel.gameObject.SetActive(false);Daten.Entferne(t.wurzel.gameObject);}
    }
    tiere.Clear();
    if(wurzel){wurzel.gameObject.SetActive(false);Daten.Entferne(wurzel.gameObject);}
    WeideVorrat.Frei(vorrat);vorrat=null;
 }

 static void GrasWinkel(Gestalt g,float p,float rumpfY,float zielY,float zielZ,out float halsDeg,out float kopfDeg){
    float cp=Cos(p),sp=Sin(p);
    float pivY=rumpfY+g.halsY*cp-g.halsZ*sp;
    float pivZ=g.halsY*sp+g.halsZ*cp;
    float dy=zielY-pivY,dz=zielZ-pivZ;
    float nY=g.halsEndY*cp-g.halsEndZ*sp,nZ=g.halsEndY*sp+g.halsEndZ*cp;
    float hY=g.kopfNaseY*cp-g.kopfNaseZ*sp,hZ=g.kopfNaseY*sp+g.kopfNaseZ*cp;
    float L1=Sqrt(nY*nY+nZ*nZ),L2=Sqrt(hY*hY+hZ*hZ);
    float D=Sqrt(dy*dy+dz*dz),dmax=L1+L2-.003f,dmin=Abs(L1-L2)+.004f;
    if(D>dmax){float k=dmax/Max(.0001f,D);dy*=k;dz*=k;D=dmax;}
    else if(D<dmin){float k=dmin/Max(.0001f,D);dy*=k;dz*=k;D=dmin;}
    float fd=Atan2(dy,dz),fn=Atan2(nY,nZ),fh=Atan2(hY,hZ);
    float b1=Acos(Clamp((L1*L1+D*D-L2*L2)/(2f*L1*D),-1f,1f));
    float b2=Acos(Clamp((L2*L2+D*D-L1*L1)/(2f*L2*D),-1f,1f));
    float a1=fn-(fd+b1);
    float at=fh-(fd-b2);
    halsDeg=a1*Rad2Deg;kopfDeg=(at-a1)*Rad2Deg;
 }
 void SetzePose(Tier t,Vector2 position,float richtung,float zeit,float tempo,Weidezustand zustand,Func<Vector2,float> boden){
    Gestalt g=t.g;float m=t.massstab;bool kuh=t.art==Weideart.Kuh;
    float h0=Boden(boden,position,0f);
    t.wurzel.SetPositionAndRotation(new Vector3(position.x,h0,-position.y),Quaternion.Euler(0f,-richtung*Rad2Deg,0f));
    bool pause=zustand==Weidezustand.Pause,ruht=zustand==Weidezustand.Ruhen;
    bool flucht=zustand==Weidezustand.Flucht&&!pause&&!ruht;
    bool grasen=zustand==Weidezustand.Grasen&&!pause&&!ruht;
    float tempoR=(pause||ruht)?0f:tempo;
    bool laeuft=tempoR>.001f;
    float[] phaseTab=flucht?(kuh?PhasenKuhFlucht:PhasenSchafFlucht):(kuh?PhasenKuhGehen:PhasenSchafGehen);
    float stride=flucht?g.schrittFlucht:g.schrittGehen;
    float duty=flucht?g.dutyFlucht:g.dutyGehen;
    float hub=flucht?g.hubFlucht:g.hubGehen;
    float freq=laeuft?tempoR/(m*stride):0f;
    bool war=t.laeuft;
    if(!t.hatZeit||zeit<t.letzteZeit-.0001f||zeit-t.letzteZeit>2f){
       t.phase=laeuft?Frac(zeit*freq+t.versatz):0f;t.hatZeit=true;
    }else{
       float dt=zeit-t.letzteZeit;
       if(dt>0f&&laeuft&&war)t.phase=Frac(t.phase+dt*freq);
    }
    t.laeuft=laeuft;t.letzteZeit=zeit;
    float winkel=t.phase*2f*PI;
    float bob=0f,gPitch=0f,gRoll=0f;
    if(laeuft){
       if(flucht){
          if(kuh){bob=.030f*Sin(2f*winkel+.6f);gPitch=2.0f*Sin(2f*winkel+.9f);gRoll=1.6f*Sin(winkel);}
          else{bob=.028f*Sin(2f*winkel+.6f);gPitch=3.2f*Sin(2f*winkel+.9f);gRoll=2.1f*Sin(winkel);}
       }else{
          if(kuh){bob=.010f*Sin(2f*winkel+.4f);gPitch=.7f*Sin(2f*winkel+.5f);gRoll=.9f*Sin(winkel);}
          else{bob=.014f*Sin(2f*winkel+1.1f);gPitch=1.0f*Sin(2f*winkel+.5f);gRoll=1.25f*Sin(winkel);}
       }
    }
    Vector2 vorMap=new Vector2(Sin(richtung),Cos(richtung));
    Vector2 rechtsMap=new Vector2(Cos(richtung),Sin(richtung));
    float hV=0f,hH=0f,hR=0f,hL=0f;
    float laenge=Max(.2f,g.rumpfHintenZ-g.rumpfVornZ),breite=Max(.12f,g.breitenF*.60f);
    if(boden!=null){
       float vorD=laenge*.34f,seitD=breite*.5f;
       hV=Boden(boden,position+vorMap*vorD,h0)-h0;
       hH=Boden(boden,position-vorMap*vorD,h0)-h0;
       hR=Boden(boden,position+rechtsMap*seitD,h0)-h0;
       hL=Boden(boden,position-rechtsMap*seitD,h0)-h0;
    }
    float gelPitch=Clamp(Atan2(hV-hH,laenge*.68f)*Rad2Deg,-14f,14f);
    float gelRoll=Clamp(Atan2(hR-hL,breite)*Rad2Deg,-10f,10f);
    float rumpfY=g.rumpfHoehe+bob;
    if(ruht)rumpfY=g.rumpfHoehe-g.lieAblage;
    if(grasen)rumpfY-=g.grasSenkung;
    float rumpfPitch=gelPitch+gPitch+(grasen?g.grasPitch:0f);
    float rumpfRoll=gelRoll+gRoll;
    Quaternion rumpfRot=Quaternion.Euler(rumpfPitch,0f,rumpfRoll);

    float stepA=stride*duty*.5f;
    for(int i=0;i<4;i++){
       bool vorn=i<2;int seite=(i%2==0)?-1:1;
       float restX=(vorn?g.vornHufX:g.hintenHufX)*seite;
       float restZ=vorn?g.vornHufZ:g.hintenHufZ;
       float zielZ=restZ,lift=0f,hufPitch=0f;
       if(laeuft&&!ruht){
          float u=Frac(t.phase+phaseTab[i]);
          if(u<duty){
             float f=u/duty;zielZ=restZ+(-1f+2f*f)*stepA;
          }else{
             float s=(u-duty)/(1f-duty);
             float gl=s*s*(3f-2f*s);
             zielZ=restZ+(1f-2f*gl)*stepA;
             float bogen=Sin(PI*s);lift=hub*bogen*bogen;
             hufPitch=(kuh?24f:28f)*bogen*bogen*Sin(2f*PI*s);
          }
       }
       float goff=-9e9f;
       for(int k=0;k<4;k++){
          Vector3 sv=t.hufStuetzen[k];
          Vector3 wp=t.wurzel.TransformPoint(new Vector3(restX+sv.x,0f,zielZ+sv.z));
          float hh=Boden(boden,new Vector2(wp.x,-wp.z),h0);
          float gk=(hh-h0)/m;if(gk>goff)goff=gk;
       }
       if(goff<-8e9f)goff=0f;
       t.ziele[i]=new Vector3(restX,goff+g.hufHoehe+lift,zielZ);
       t.hufPitch[i]=hufPitch;
    }
    for(int pass=0;pass<2;pass++){
       float rumpfPosY=rumpfY,noetig=0f;Vector3 rumpfPos=new Vector3(0f,rumpfPosY,0f);
       for(int i=0;i<4;i++){
          bool vorn=i<2;int seite=(i%2==0)?-1:1;
          Vector3 hipLokal=new Vector3(seite*(vorn?g.vornHipX:g.hintenHipX),vorn?g.vornHipY:g.hintenHipY,vorn?g.vornHipZ:g.hintenHipZ);
          Vector3 start=rumpfPos+rumpfRot*hipLokal;
          float dist=(t.ziele[i]-start).magnitude;
          float maxL=(vorn?g.obenVorn+g.untenVorn:g.obenHinten+g.untenHinten)-.004f;
          if(dist>maxL)noetig=Max(noetig,dist-maxL);
       }
       if(noetig<=.00005f)break;
       rumpfY-=noetig*1.015f;
    }
    t.rumpf.SetLocalPositionAndRotation(new Vector3(0f,rumpfY,0f),rumpfRot);

    float halsPitch=0f,halsYaw=0f,halsRoll=0f,kopfPitch=0f,kopfYaw=0f,kopfRoll=0f;
    if(grasen){
       float p=rumpfPitch*Deg2Rad,cp=Cos(p),sp=Sin(p);
       float pivZ=g.halsY*sp+g.halsZ*cp;
       float zNase=pivZ-g.grasAuslage;
       Vector3 wpN=t.wurzel.TransformPoint(new Vector3(0f,0f,zNase));
       float hN=Boden(boden,new Vector2(wpN.x,-wpN.z),h0);
       float noseLocal=g.grasNaseHoehe+(hN-h0)/m;
       float gHals,gKopf;GrasWinkel(g,p,rumpfY,noseLocal,zNase,out gHals,out gKopf);
       float zt=zeit*2f*PI;
       float n1=Sin(zt*1.35f+t.versatz*6.283f);
       float n2=Sin(zt*.52f+t.versatz*6.283f+1.7f);
       float n3=Sin(zt*.91f+t.versatz*4.1f+.6f);
       halsPitch=gHals+(laeuft?(kuh?1.6f:2.2f)*Sin(2f*winkel+.6f):0f)+.7f*n1;
       kopfPitch=gKopf+(kuh?2.0f:2.6f)*n1;
       kopfYaw=(kuh?2.6f:3.2f)*n2;
       kopfRoll=(kuh?1.4f:1.9f)*n3*.5f;
    }else if(flucht){
       halsPitch=(kuh?-17f:-14f)+(laeuft?(kuh?2.0f:2.6f)*Sin(2f*winkel+.7f):0f);
       kopfPitch=(kuh?9f:7f)+(laeuft?(kuh?1.5f:2.0f)*Sin(2f*winkel+1.2f):0f);
    }else if(ruht){
       halsPitch=kuh?-6f:-4f;kopfPitch=kuh?4f:3f;
    }else if(laeuft){
       halsPitch=(kuh?2.0f:2.6f)*Sin(2f*winkel+.8f);
       kopfPitch=(kuh?1.4f:1.9f)*Sin(2f*winkel+1.3f);
    }
    t.hals.SetLocalPositionAndRotation(new Vector3(0f,g.halsY,g.halsZ),Quaternion.Euler(halsPitch,halsYaw,halsRoll));
    t.kopf.SetLocalPositionAndRotation(new Vector3(0f,g.halsEndY,g.halsEndZ),Quaternion.Euler(kopfPitch,kopfYaw,kopfRoll));

    for(int i=0;i<4;i++){
       bool vorn=i<2;int seite=(i%2==0)?-1:1;
       float a=vorn?g.obenVorn:g.obenHinten,b=vorn?g.untenVorn:g.untenHinten;
       Vector3 hipLokal=new Vector3(seite*(vorn?g.vornHipX:g.hintenHipX),vorn?g.vornHipY:g.hintenHipY,vorn?g.vornHipZ:g.hintenHipZ);
       Vector3 start=new Vector3(0f,rumpfY,0f)+rumpfRot*hipLokal;
       Vector3 ziel=t.ziele[i],d=ziel-start;float L=d.magnitude;
       float Lmax=a+b-.003f,Lmin=Abs(a-b)+.004f;
       if(L>Lmax){d*=Lmax/Max(.0001f,L);L=Lmax;ziel=start+d;}
       else if(L<Lmin){d*=Lmin/Max(.0001f,L);L=Lmin;ziel=start+d;}
       Vector3 dir=L>.0001f?d/L:Vector3.down;
       float x=Clamp((a*a-b*b+L*L)/(2f*Max(.0001f,L)),-a,a);
       float h=Sqrt(Max(0f,a*a-x*x));
       float aussen=ruht?(vorn?.42f:.50f):(vorn?.05f:.16f);
       Vector3 bend=rumpfRot*new Vector3(seite*aussen,0f,1f);
       Vector3 pol=bend-dir*Vector3.Dot(bend,dir);
       if(pol.sqrMagnitude<1e-6f){
          pol=rumpfRot*Vector3.right*seite;pol-=dir*Vector3.Dot(pol,dir);
       }
       if(pol.sqrMagnitude<1e-8f)pol=rumpfRot*Vector3.up;
       pol.Normalize();
       Vector3 knee=start+dir*x+pol*h;
       Vector3 obenDir=knee-start;if(obenDir.sqrMagnitude<1e-10f)obenDir=Vector3.down;
       Vector3 untenDir=ziel-knee;if(untenDir.sqrMagnitude<1e-10f)untenDir=Vector3.down;
       t.oben[i].SetLocalPositionAndRotation(start,Quaternion.FromToRotation(Vector3.down,obenDir.normalized));
       t.unten[i].SetLocalPositionAndRotation(knee,Quaternion.FromToRotation(Vector3.down,untenDir.normalized));
       t.huf[i].SetLocalPositionAndRotation(ziel,Quaternion.Euler(t.hufPitch[i],0f,0f));
    }
    for(int e=0;e<2;e++){
       int seite=e==0?-1:1;Transform ohr=e==0?t.ohrL:t.ohrR;
       float back=0f,lift=0f;
       if(pause||ruht){
          back=0f;lift=0f;
       }else if(flucht){
          back=26f+(laeuft?3f*Sin(2f*winkel+.5f):0f);lift=-4f;
       }else if(grasen){
          float ph=zeit*2f*PI*.43f+t.versatz*8f+(seite>0?1.7f:0f);
          float flick=Pow(Max(0f,Sin(ph)),8f);
          back=3f*flick;lift=14f*flick-3f;
       }else if(laeuft){
          lift=(kuh?3.5f:5f)*Sin(2f*winkel+(seite>0?.8f:0f)+.3f);
          back=(kuh?2f:3f)*Sin(2f*winkel+1.1f);
       }
       ohr.SetLocalPositionAndRotation(new Vector3(seite*g.ohrX,g.ohrY,g.ohrZ),
          Quaternion.Euler(0f,(seite<0?180f:0f)-seite*back,lift));
    }
    float tailPitch=0f,tailYaw=0f,tailRoll=0f;
    if(pause){
       tailPitch=0f;
    }else if(ruht){
       tailPitch=kuh?-55f:-18f;
    }else if(flucht){
       tailPitch=(kuh?-28f:-22f)+(laeuft?4f*Sin(2f*winkel+.4f):0f);
       tailYaw=laeuft?6f*Sin(winkel):0f;
    }else if(grasen){
       float ph=zeit*2f*PI;
       tailYaw=(kuh?7f:5f)*Sin(ph*.33f+t.versatz*7f)+(kuh?4f:3f)*Sin(ph*.71f+t.versatz*3f);
       tailPitch=(kuh?2.5f:1.5f)*Sin(ph*.47f+t.versatz*5f);
       tailRoll=(kuh?3f:2f)*Sin(ph*.29f+t.versatz*9f);
    }else if(laeuft){
       tailYaw=(kuh?6f:4.5f)*Sin(winkel+t.versatz*4f)+(kuh?2.5f:2f)*Sin(2f*winkel+.7f);
       tailPitch=(kuh?-4f:-2f)+(kuh?2.5f:2f)*Sin(2f*winkel+.9f);
    }
    t.schwanz.SetLocalPositionAndRotation(new Vector3(0f,g.schwanzY,g.schwanzZ),Quaternion.Euler(tailPitch,tailYaw,tailRoll));
 }

 static void Pruef(bool ok,string text){if(!ok)throw new InvalidOperationException("Weidetiere: "+text);}
 static bool Verschieden4(float[] a){
    for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)if(Abs(a[i]-a[j])<.04f)return false;
    return true;
 }
 static bool Gleich4(float[] a,float[] b){
    for(int i=0;i<4;i++)if(Abs(a[i]-b[i])>.001f)return false;
    return true;
 }
 static void NetzPruef(Mesh m,string name,long[] sum,out string signatur){
    Pruef(m!=null,"Netz fehlt: "+name);
    Vector3[] v=m.vertices;Vector3[] n=m.normals;Color32[] c=m.colors32;int[] t=m.triangles;
    Pruef(v.Length>=40&&t.Length>=60,"zu grobes Netz: "+name);
    Pruef(n.Length==v.Length&&c.Length==v.Length&&m.uv.Length==v.Length,"Netzkanäle unvollständig: "+name);
    Pruef(t.Length%3==0,"Dreiecksliste: "+name);
    double vol=0;Bounds b=m.bounds;
    for(int i=0;i<v.Length;i++){
       Vector3 p=v[i];
       Pruef(IstZahl(p.x)&&IstZahl(p.y)&&IstZahl(p.z),"ungültiger Vertex: "+name);
       Pruef(n[i].sqrMagnitude>.9f&&n[i].sqrMagnitude<1.1f,"Normale: "+name);
       Pruef(c[i].a==0,"Glühkanal gesetzt: "+name);
    }
    for(int i=0;i<t.Length;i+=3){
       int a=t[i],d=t[i+1],e=t[i+2];
       Pruef(a>=0&&d>=0&&e>=0&&a<v.Length&&d<v.Length&&e<v.Length,"Dreiecksindex: "+name);
       vol+=(double)Vector3.Dot(v[a],Vector3.Cross(v[d],v[e]))/6.0;
    }
    Pruef(vol>1e-8,"Flächenwicklung nach innen: "+name);
    Pruef(IstZahl(b.size.x)&&IstZahl(b.size.y)&&IstZahl(b.size.z)&&b.size.sqrMagnitude>1e-6f,"Hülle: "+name);
    List<Vector4> u1=new List<Vector4>();m.GetUVs(1,u1);
    Pruef(u1.Count==v.Length,"Stoffkanal fehlt: "+name);
    for(int i=0;i<u1.Count;i++){
       float a=u1[i].x;
       Pruef(Abs(a-3f)<.01f||Abs(a-4f)<.01f||Abs(a-6f)<.01f||Abs(a)<.01f,"Stoffart ungültig: "+name);
    }
    sum[0]+=v.Length;sum[1]+=t.Length/3;
    signatur=v.Length+"x"+t.Length+":"+b.size.x.ToString("0.000")+","+b.size.y.ToString("0.000")+","+b.size.z.ToString("0.000");
 }
 static float KopfTiefe(Tier t,Func<Vector2,float> boden){
    MeshFilter mf=t.kopf.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)return 0f;
    Vector3[] v=mf.sharedMesh.vertices;float min=float.PositiveInfinity;
    for(int i=0;i<v.Length;i++){
       Vector3 w=t.kopf.TransformPoint(v[i]);
       float h=Boden(boden,new Vector2(w.x,-w.z),0f);
       float d=w.y-h;if(d<min)min=d;
    }
    return min;
 }
 static void Gangprobe(Weidetiere w,int id,Weideart art,Weidezustand zustand,float tempo,Func<Vector2,float> boden,float dauer,
                       out float maxDrift,out float maxStanceAbw,out float[] maxHub){
    Tier t=w.tiere[id];Gestalt g=t.g;
    bool flucht=zustand==Weidezustand.Flucht;
    float stride=flucht?g.schrittFlucht:g.schrittGehen,duty=flucht?g.dutyFlucht:g.dutyGehen,hub=flucht?g.hubFlucht:g.hubGehen;
    float[] tab=flucht?(art==Weideart.Kuh?PhasenKuhFlucht:PhasenSchafFlucht):(art==Weideart.Kuh?PhasenKuhGehen:PhasenSchafGehen);
    Vector2 pos=new Vector2(7.3f+id*.013f,-2.7f);float r=.7f;Vector2 vor=new Vector2(Sin(r),Cos(r));
    float zeit=0f,dt=.02f;int schritte=(int)(dauer/dt);
    bool[] warStance=new bool[4];float[] uVor=new float[4];Vector3[] vorP=new Vector3[4];
    float[] drift=new float[4],stanceAbw=new float[4];int[] stanceFrames=new int[4];maxHub=new float[4];
    Vector3[] hufer=new Vector3[4];float[] ab=new float[4];
    maxDrift=0f;maxStanceAbw=0f;
    for(int s=0;s<=schritte;s++){
       w.Aktualisiere(id,pos,r,zeit,tempo,zustand,boden);
       w.HufMessung(id,hufer,ab,boden);
       for(int i=0;i<4;i++){
          float u=Frac(t.phase+tab[i]);bool stance=u<duty;
          if(stance){
             maxStanceAbw=Max(maxStanceAbw,Abs(ab[i]));stanceFrames[i]++;
          }else maxHub[i]=Max(maxHub[i],ab[i]);
          if(s>0&&stance&&warStance[i]&&u>uVor[i]){
             float dx=hufer[i].x-vorP[i].x,dz=hufer[i].z-vorP[i].z;
             drift[i]=Max(drift[i],Sqrt(dx*dx+dz*dz));
          }
          warStance[i]=stance;uVor[i]=u;vorP[i]=hufer[i];
       }
       pos+=vor*(tempo*dt);zeit+=dt;
    }
    for(int i=0;i<4;i++){
       maxDrift=Max(maxDrift,drift[i]);
       Pruef(stanceFrames[i]>schritte*duty*.45f,"Stützphase fehlt an Huf "+i);
    }
 }
 public static string Pruefen(){
    int gestalten=0;
    for(int a=0;a<2;a++){
       Weideart art=(Weideart)a;int[] varCount=new int[Varianten];
       for(int id=0;id<30;id++){
          int v=VarianteFuer(id,art);
          Pruef(v>=0&&v<Varianten,"Variante außerhalb 0..2");
          Pruef(VarianteFuer(id,art)==v,"Variante nicht deterministisch");
          varCount[v]++;
       }
       for(int v=0;v<Varianten;v++)Pruef(varCount[v]>0,"nicht alle drei Varianten erreichbar");
       string[] formen=new string[Varianten];
       for(int v=0;v<Varianten;v++){
          Gestalt g=Gestalt.Fuer(art,v);
          float l=g.rumpfHintenZ-g.rumpfVornZ;
          Pruef(l>(a==0?1.25f:.78f)&&l<(a==0?1.78f:1.10f),"Körperlänge außerhalb der adulten Spanne");
          Pruef(g.halsEndY>0f&&g.halsEndZ<0f&&g.kopfNaseZ<0f,"Hals oder Kopf fehlt");
          Pruef(g.ohrLaenge>.05f&&g.ohrBreite>.03f&&g.schwanzZ>g.rumpfVornZ&&g.hufHoehe>.03f,"Ohren, Schwanz oder Hufe fehlen");
          Pruef(g.dutyGehen>.4f&&g.dutyGehen<.8f&&g.dutyFlucht>.2f&&g.dutyFlucht<.5f,"Stützphase unplausibel");
          for(int modus=0;modus<2;modus++){
             float s=(modus==0?g.schrittGehen:g.schrittFlucht)*(modus==0?g.dutyGehen:g.dutyFlucht)*.5f;
             float dyV=g.rumpfHoehe+g.vornHipY-g.hufHoehe;
             float dzV=Max(Abs(g.vornHufZ-s-g.vornHipZ),Abs(g.vornHufZ+s-g.vornHipZ));
             Pruef(Sqrt(dyV*dyV+dzV*dzV)<g.obenVorn+g.untenVorn-.003f,"Vorderbein reicht nicht über den Schritt");
             float dyH=g.rumpfHoehe+g.hintenHipY-g.hufHoehe;
             float dzH=Max(Abs(g.hintenHufZ-g.hintenHipZ-s),Abs(g.hintenHufZ+s-g.hintenHipZ));
             Pruef(Sqrt(dyH*dyH+dzH*dzH)<g.obenHinten+g.untenHinten-.003f,"Hinterbein reicht nicht über den Schritt");
          }
          formen[v]=g.rumpfHoehe.ToString("0.000")+"|"+g.laengenF+"|"+g.breitenF+"|"+g.tiefenF+"|"+g.hufHoehe;
          gestalten++;
       }
       Pruef(formen[0]!=formen[1]&&formen[1]!=formen[2]&&formen[0]!=formen[2],"Varianten nicht unterscheidbar");
    }
    Pruef(Verschieden4(PhasenKuhGehen)&&Verschieden4(PhasenSchafGehen)&&Verschieden4(PhasenKuhFlucht)&&Verschieden4(PhasenSchafFlucht),"Gangphasen je Bein nicht getrennt");
    Pruef(!Gleich4(PhasenKuhGehen,PhasenSchafGehen)&&!Gleich4(PhasenKuhFlucht,PhasenSchafFlucht),"Arten teilen sich die Gangphasen");

    Weidetiere w=null;bool allein=geteilt==null||geteilt.stoff==null;
    float maxDriftAlle=0f;string ergebnis="";
    Material stoffRef=null;Mesh meshRef=null;string[] signaturen=new string[6];
    try{
       w=new Weidetiere(null);
       Pruef(w.vorrat!=null&&w.vorrat.stoff!=null&&w.vorrat.stoff.shader!=null,"Material fehlt");
       stoffRef=w.vorrat.stoff;meshRef=w.vorrat.netze[0][TeilRumpf];
       for(int a=0;a<2;a++){
          for(int v=0;v<Varianten;v++){
             Mesh[] teile=w.vorrat.netze[a*Varianten+v];long[] sum=new long[2];string sig="";
             for(int k=0;k<TeilAnzahl;k++){
                string sn;NetzPruef(teile[k],"Art "+a+" Variante "+v+" Teil "+k,sum,out sn);
                sig+=sn+";";
             }
             Pruef(sum[0]>=(a==0?1400:1000),"Modell zu arm an Geometrie: "+sum[0]+" Vertices");
             Pruef(teile[TeilRumpf].bounds.size.z>(a==0?1.25f:.78f)&&teile[TeilRumpf].bounds.size.x>(a==0?.5f:.32f),"Rumpfproportion");
             Pruef(teile[TeilKopf].bounds.size.z>(a==0?.35f:.18f)&&teile[TeilHuf].bounds.size.y>(a==0?.06f:.04f),"Kopf- oder Hufgröße");
             signaturen[a*Varianten+v]=sig;
          }
       }
       Func<Vector2,float> flach=p=>0f;
       Func<Vector2,float> huegel=p=>.25f*Sin(p.x*.35f)+.18f*Cos(p.y*.42f)+.08f*Sin((p.x-p.y)*.8f);
       int[][] herde=new int[2][];
       for(int a=0;a<2;a++){
          Weideart art=(Weideart)a;int[] ids=new int[Varianten*2];
          for(int v=0;v<Varianten;v++)for(int k=0;k<2;k++){
             int id=100+a*30+v*5+k;ids[v*2+k]=id;
             Vector2 pos=new Vector2(3f+a*8f+v*1.7f+k*.9f,-4f-v*.8f+k*1.1f);
             w.Stelle(id,art,v,pos,.4f+id*.07f,.5f+(k+v)*.1f,0f,Weidezustand.Stehen,flach);
          }
          herde[a]=ids;
          HashSet<string> herdFormen=new HashSet<string>();
          for(int v=0;v<Varianten;v++){
             Tier t0=w.tiere[ids[v*2]],t1=w.tiere[ids[v*2+1]];
             Pruef(t0.variante==v,"Variante nicht übernommen");
             Pruef(t0.rumpf.GetComponent<MeshFilter>().sharedMesh==t1.rumpf.GetComponent<MeshFilter>().sharedMesh,"Netz nicht geteilt");
             Pruef(t0.hals.GetComponent<MeshFilter>().sharedMesh==w.vorrat.netze[a*3+v][TeilHals],"Halsnetz nicht geteilt");
             Bounds b=t0.rumpf.GetComponent<MeshFilter>().sharedMesh.bounds;
             herdFormen.Add(b.size.x.ToString("0.000")+"|"+b.size.y.ToString("0.000")+"|"+b.size.z.ToString("0.000")+"|"+t0.g.rumpfHoehe.ToString("0.000"));
          }
          Pruef(herdFormen.Count>=3,"Herde zeigt keine drei Gestalten je Art");
       }
       int anzahl=0;Material gemein=null;int rCount=0;
       foreach(Tier t in w.tiere.Values){
          anzahl++;
          Pruef(t.massstab>.9f&&t.massstab<1.1f,"Maßstab außerhalb adulter Toleranz");
          MeshRenderer[] rs=t.wurzel.GetComponentsInChildren<MeshRenderer>(true);
          Pruef(rs.Length>=18,"Teile fehlen am Tier: "+rs.Length);
          for(int r=0;r<rs.Length;r++){
             MeshRenderer mr=rs[r];
             Pruef(mr.sharedMaterial==w.vorrat.stoff,"Material nicht geteilt");
             MeshFilter mf=mr.GetComponent<MeshFilter>();
             Pruef(mf!=null&&mf.sharedMesh!=null&&mf.sharedMesh.name.StartsWith("Weide · "),"kein prozedurales Netz");
             Pruef(mr.shadowCastingMode==ShadowCastingMode.On&&mr.receiveShadows,"Belichtung/Schatten fehlt");
             if(gemein==null)gemein=mr.sharedMaterial;
             Pruef(mr.sharedMaterial==gemein,"Material uneinheitlich");
             rCount++;
          }
       }
       Pruef(anzahl==12&&w.Anzahl==12,"Herdenbestand");
       Pruef(rCount==anzahl*18,"Teilezahl je Tier");
       Pruef(w.Entferne(herde[1][Varianten*2-1]),"Entferne unbekannt");
       Pruef(!w.Enthaelt(herde[1][Varianten*2-1])&&w.Anzahl==11,"Entferne");
       Pruef(!w.Entferne(herde[1][Varianten*2-1]),"doppeltes Entfernen");
       Pruef(!w.Sichtbar(herde[1][Varianten*2-1],false),"Sichtbar unbekannt");
       Pruef(w.Sichtbar(herde[0][0],false)&&w.Sichtbar(herde[0][0],true),"Sichtbarkeit");
       int testId=778899;Weideart ta=Weideart.Schaf;
       Pruef(w.Anlegen(testId,ta),"Anlegen");
       Tier tt=w.tiere[testId];
       Pruef(tt.variante==VarianteFuer(testId,ta),"Standardvariante");
       Pruef(!w.Anlegen(testId,ta),"doppelte ID");
       Pruef(!w.Aktualisiere(424242,Vector2.zero,0f,0f,0f,Weidezustand.Stehen,flach),"unbekannte ID");
       bool artFehler=false;try{w.Anlegen(778900,(Weideart)9);}catch(ArgumentOutOfRangeException){artFehler=true;}Pruef(artFehler,"Artprüfung");
       bool zahlFehler=false;try{w.Aktualisiere(testId,new Vector2(float.NaN,0f),0f,0f,0f,Weidezustand.Stehen,flach);}catch(ArgumentException){zahlFehler=true;}Pruef(zahlFehler,"Zahlprüfung");
       w.Entferne(testId);

       // D32.01: Stand, Pause, Grasen und Ruhen für beide Arten und alle Varianten.
       float maxGrasHoehe=0f,minGrasHoehe=9f;
       for(int a=0;a<2;a++){
          Weideart art=(Weideart)a;
          for(int v=0;v<Varianten;v++){
             int id=6000+a*100+v;
             Pruef(w.Anlegen(id,art,v),"Prüftier anlegen");
             for(int modus=0;modus<2;modus++){
                Func<Vector2,float> boden=modus==0?flach:huegel;
                Vector2 pos=new Vector2(11.2f+a*17f+v*2.3f+modus*3.1f,-6.4f+modus*2.2f);
                float r=.6f+a*.35f+v*.21f;
                Vector3[] hS=new Vector3[4],hP=new Vector3[4],hG=new Vector3[4],hG2=new Vector3[4],hR=new Vector3[4];float[] ab=new float[4];
                w.Aktualisiere(id,pos,r,1.0f,0f,Weidezustand.Stehen,boden);
                Tier t=w.tiere[id];
                Quaternion kopfS=t.kopf.localRotation;Quaternion[] hufS=new Quaternion[4];
                Pruef(w.HufMessung(id,hS,ab,boden),"HufMessung");
                float kopfStand=KopfTiefe(t,boden);
                for(int i=0;i<4;i++){
                   Pruef(Abs(ab[i])<.004f,"Huf nicht am Boden im Stand: "+ab[i]);hufS[i]=t.huf[i].localRotation;
                }
                float minPaar=9f;
                for(int i=0;i<4;i++)for(int j=i+1;j<4;j++){float q=w.HufAbstand(id,i,j);if(q<minPaar)minPaar=q;}
                Pruef(minPaar>(a==0?.30f:.18f),"Hufabstände zu eng: "+minPaar);
                w.Aktualisiere(id,pos,r,2.7f,0f,Weidezustand.Stehen,boden);
                Pruef(w.HufMessung(id,hP,ab,boden),"HufMessung Stand 2");
                for(int i=0;i<4;i++){
                   Pruef((hP[i]-hS[i]).magnitude<.0005f,"Huf wandert im Stand");
                   Pruef(Quaternion.Angle(hufS[i],t.huf[i].localRotation)<.05f,"Huf dreht sich im Stand");
                   Pruef(Abs(ab[i])<.004f,"Huf verliert Boden im Stand");
                }
                Pruef(Quaternion.Angle(kopfS,t.kopf.localRotation)<.001f,"Kopf dreht sich im Stand");
                // Pause: auch mit anliegendem Tempo keine Kopf- oder Fußdrehung.
                w.Aktualisiere(id,pos,r,1.0f,2.0f,Weidezustand.Pause,boden);
                Pruef(w.HufMessung(id,hP,ab,boden),"HufMessung Pause");
                Quaternion kopfP=t.kopf.localRotation;Quaternion[] hufP=new Quaternion[4];
                for(int i=0;i<4;i++){
                   hufP[i]=t.huf[i].localRotation;
                   Pruef(Abs(ab[i])<.004f,"Huf nicht am Boden in Pause");
                   Pruef(Quaternion.Angle(hufP[i],Quaternion.identity)<.05f,"Fußdrehung in Pause");
                }
                w.Aktualisiere(id,pos,r,1.9f,2.0f,Weidezustand.Pause,boden);
                Vector3[] hP2=new Vector3[4];w.HufMessung(id,hP2,ab,boden);
                Pruef(Quaternion.Angle(kopfP,t.kopf.localRotation)<.001f,"Kopfdrehung in Pause");
                for(int i=0;i<4;i++){
                   Pruef((hP2[i]-hP[i]).magnitude<.0005f,"Fußbewegung in Pause");
                   Pruef(Quaternion.Angle(hufP[i],t.huf[i].localRotation)<.05f,"Fußdrehung in Pause 2");
                }
                // Grasen: Hufe bleiben stehen, Kopf senkt sich und nibbelt.
                w.Aktualisiere(id,pos,r,1.0f,0f,Weidezustand.Grasen,boden);
                Pruef(w.HufMessung(id,hG,ab,boden),"HufMessung Grasen");
                Quaternion kopfG=t.kopf.localRotation;Quaternion hufG0=t.huf[0].localRotation;
                for(int i=0;i<4;i++){
                   Pruef(Abs(ab[i])<.005f,"Huf nicht am Boden beim Grasen: "+ab[i]);
                   Pruef((hG[i]-hS[i]).magnitude<.001f,"Huf versetzt beim Grasen");
                }
                float gTiefe=KopfTiefe(t,boden);
                Pruef(gTiefe>-.07f&&gTiefe<.20f,"Maul nicht am Gras: "+gTiefe);
                Pruef(kopfStand-gTiefe>(a==0?.6f:.35f),"Kopf wird beim Grasen nicht gesenkt");
                if(gTiefe>maxGrasHoehe)maxGrasHoehe=gTiefe;if(gTiefe<minGrasHoehe)minGrasHoehe=gTiefe;
                w.Aktualisiere(id,pos,r,2.2f,0f,Weidezustand.Grasen,boden);
                Pruef(w.HufMessung(id,hG2,ab,boden),"HufMessung Grasen 2");
                for(int i=0;i<4;i++){
                   Pruef(Abs(ab[i])<.005f,"Huf verliert Boden beim Grasen");
                   Pruef((hG2[i]-hG[i]).magnitude<.001f,"Huf wandert beim Grasen");
                   Pruef(Quaternion.Angle(hufG0,t.huf[i].localRotation)<.05f,"Hufdrehung beim Grasen");
                   Pruef(w.HufAbstand(id,i,(i+1)%4)>0f,"Hufabstand null beim Grasen");
                }
                float kopfBewegung=Quaternion.Angle(kopfG,t.kopf.localRotation);
                for(int ks=0;ks<5;ks++){
                   w.Aktualisiere(id,pos,r,1.35f+ks*.35f,0f,Weidezustand.Grasen,boden);
                   float kb=Quaternion.Angle(kopfG,t.kopf.localRotation);if(kb>kopfBewegung)kopfBewegung=kb;
                   w.HufMessung(id,hG2,ab,boden);
                   for(int i=0;i<4;i++)Pruef(Abs(ab[i])<.005f&&(hG2[i]-hG[i]).magnitude<.001f,"Huf bewegt sich beim Grasen");
                }
                Pruef(kopfBewegung>.3f,"keine Grasaufnahme (Kopfbewegung)");
                // Ruhen: abgesenkter, ruhender Körper, Hufe am Boden.
                w.Aktualisiere(id,pos,r,1.0f,0f,Weidezustand.Ruhen,boden);
                Pruef(w.HufMessung(id,hR,ab,boden),"HufMessung Ruhen");
                float ruhY=t.rumpf.localPosition.y;Quaternion ruhKopf=t.kopf.localRotation;Quaternion ruhHuf=t.huf[0].localRotation;
                Pruef(ruhY<t.g.rumpfHoehe-t.g.lieAblage*.8f,"Körper sinkt beim Ruhen nicht");
                for(int i=0;i<4;i++){
                   Pruef(Abs(ab[i])<.005f,"Huf nicht am Boden beim Ruhen");
                   Pruef((hR[i]-hS[i]).magnitude<.001f,"Huf versetzt beim Ruhen");
                   Pruef(Quaternion.Angle(t.huf[i].localRotation,Quaternion.identity)<.05f,"Hufdrehung beim Ruhen");
                }
                w.Aktualisiere(id,pos,r,2.5f,0f,Weidezustand.Ruhen,boden);
                w.HufMessung(id,hR,ab,boden);
                Pruef(Abs(t.rumpf.localPosition.y-ruhY)<.0005f,"Rumpf bewegt sich beim Ruhen");
                Pruef(Quaternion.Angle(ruhKopf,t.kopf.localRotation)<.001f,"Kopf dreht sich beim Ruhen");
                Pruef(Quaternion.Angle(ruhHuf,t.huf[0].localRotation)<.05f,"Fuß dreht sich beim Ruhen");
             }
          }
       }
       // Nachvollziehbarer Schritt beider Arten auf bewegtem Gelände: Stützfuß haftet, Huf trägt Bodenkontakt.
       float walkDriftK,walkAbwK,walkDriftS,walkAbwS,fleeDriftK,fleeAbwK,fleeDriftS,fleeAbwS;float[] hubK,abwK2;
       w.Anlegen(7001,Weideart.Kuh,0);w.Anlegen(7002,Weideart.Schaf,0);
       w.Anlegen(7003,Weideart.Kuh,1);w.Anlegen(7004,Weideart.Schaf,2);
       Gangprobe(w,7001,Weideart.Kuh,Weidezustand.Gehen,.85f,flach,3.2f,out walkDriftK,out walkAbwK,out hubK);
       Gangprobe(w,7002,Weideart.Schaf,Weidezustand.Gehen,.60f,flach,3.0f,out walkDriftS,out walkAbwS,out abwK2);
       for(int i=0;i<4;i++)Pruef(hubK[i]>.01f&&abwK2[i]>.01f,"Huf hebt beim Gehen nicht");
       Pruef(walkDriftK<.004f&&walkDriftS<.004f,"Stützfuß rutscht beim Gehen: "+walkDriftK+"/"+walkDriftS);
       Pruef(walkAbwK<.003f&&walkAbwS<.003f,"Huf verliert Boden beim Gehen");
       Gangprobe(w,7003,Weideart.Kuh,Weidezustand.Flucht,3.4f,huegel,2.2f,out fleeDriftK,out fleeAbwK,out hubK);
       Gangprobe(w,7004,Weideart.Schaf,Weidezustand.Flucht,2.8f,huegel,2.2f,out fleeDriftS,out fleeAbwS,out abwK2);
       for(int i=0;i<4;i++)Pruef(hubK[i]>.05f&&abwK2[i]>.03f,"Huf hebt bei Flucht nicht");
       Pruef(fleeDriftK<.012f&&fleeDriftS<.012f,"Stützfuß rutscht bei Flucht: "+fleeDriftK+"/"+fleeDriftS);
       Pruef(fleeAbwK<.004f&&fleeAbwS<.004f,"Huf verliert Boden bei Flucht");
       maxDriftAlle=Max(Max(walkDriftK,walkDriftS),Max(fleeDriftK,fleeDriftS));
       ergebnis="Weidetiere OK · 2 Arten × 3 Varianten · "+gestalten+" Gestalten · Stand/Grasen Hufe haften · Laufdrift "+maxDriftAlle.ToString("0.000")+" m · Maulhöhe "+minGrasHoehe.ToString("0.000")+"–"+maxGrasHoehe.ToString("0.000")+" m";
       w.Dispose();
       Pruef(w.vorrat==null&&w.Anzahl==0,"Dispose räumt nicht auf");
       if(allein){
          Pruef(geteilt==null,"gemeinsamer Vorrat bleibt nach Dispose");
          if(!Application.isPlaying)Pruef(stoffRef==null&&meshRef==null,"Material oder Netz nicht freigegeben");
          Weidetiere w2=new Weidetiere(null);
          for(int i=0;i<6;i++){
             Mesh[] teile=w2.vorrat.netze[i];long[] sum=new long[2];string sig="";
             for(int k=0;k<TeilAnzahl;k++){string sn;NetzPruef(teile[k],"Wiederholung "+i+" Teil "+k,sum,out sn);sig+=sn+";";}
             Pruef(sig==signaturen[i],"Modell nicht deterministisch");
          }
          w2.Dispose();
          Pruef(geteilt==null,"Vorrat der Wiederholung bleibt");
       }
       bool disposed=false;try{w.Anlegen(9911,Weideart.Kuh);}catch(ObjectDisposedException){disposed=true;}
       Pruef(disposed,"Zugriff nach Dispose nicht abgewiesen");
       w.Dispose();
    }finally{
       if(w!=null)w.Dispose();
    }
    return ergebnis;
 }
}
}
