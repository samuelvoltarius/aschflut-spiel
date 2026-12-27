using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Aschflut.Seidenband;
namespace Aschflut {
public sealed partial class Pflege {
 public sealed partial class Borte {
   const int M=Seidenband.N;
   float vorher,letzteDs,letzteDt;
   readonly Vector3[][] zipfel={new Vector3[Seidenband.Frei+1],new Vector3[Seidenband.Frei+1],new Vector3[Seidenband.Frei+1]};
   readonly Vector3[][] vergangen={new Vector3[Seidenband.Frei+1],new Vector3[Seidenband.Frei+1],new Vector3[Seidenband.Frei+1]};
   readonly bool[] frisch={true,true,true};
   readonly bool[] freiAktiv=new bool[N+1],frischFrei=new bool[N+1];
   bool ortBekannt;
   readonly Vector3[] weltP=new Vector3[N+1],weltAlt=new Vector3[N+1];
    readonly bool[] bodenKontakt=new bool[N+1];
    readonly float[] bodenStoss=new float[N+1];
   readonly float[] flach=new float[N+1],grundWelt=new float[N+1];
   Matrix4x4 jetztWelt=Matrix4x4.identity,letzteWelt=Matrix4x4.identity;
   float Bodenradius()=>schulter?(innen?.0041f:.0092f):(innen?.0039f:.0063f);
    float Bodenhoehe(Vector3 q){
      float grund=h.gewebe.niveau+Max(.006f,Bodenradius()+.0012f);
      if(q.y<grund+.26f&&h.gewebe.boden!=null)grund+=h.gewebe.boden(q);
      return grund;
    }
    void GrundLage(Vector3 qW,float deckeAlt,out float grundW,out float rAlt){
      float massstab=Abs(h.ort.lossyScale.y);
      if(pf.Weltboden!=null){
        grundW=pf.Weltboden(qW.x,qW.z,deckeAlt);
        rAlt=Max(.006f,Bodenradius()*massstab+.0012f);
      }else{
        var q=h.ort.InverseTransformPoint(qW);
        float off=Max(.006f,Bodenradius()+.0012f);
        float alt=h.gewebe.niveau+off;
        if(q.y<alt+.26f&&h.gewebe.boden!=null)alt+=h.gewebe.boden(q);
        float flaeche=h.ort.TransformPoint(new Vector3(q.x,alt-off,q.z)).y;
        float oben=h.ort.TransformPoint(new Vector3(q.x,alt,q.z)).y;
        grundW=flaeche;rAlt=oben-flaeche;
      }
    }
    float Flachradius()=>Dicke(Bodenradius())*Abs(h.ort.lossyScale.y)+.001f;
    static float StartFlach(float hoehe,float rAlt,float rFlach){
      float span=Max(1e-5f,rAlt-rFlach);
      return Clamp01(Acos(Clamp01((hoehe-rFlach)/span))*(2f/PI));
    }
    void WeltKontakt(ref Vector3 qW,int j,bool letzter,float ds){
      var q=h.ort.InverseTransformPoint(qW);
      if(pf.kontur.bereit)pf.kontur.Stuetze(ref q,schulter?(innen?.0076f:.0112f):.0072f);
      if(letzter)Satinkontakt(ref q,j);
      if(gruppe==0&&q.y<=HueftGrenze)Stoffhuelle(ref q,schulter?(innen?.0076f:.0112f):.0072f,h.ort.InverseTransformPoint(weltAlt[j]));
      qW=h.ort.TransformPoint(q);
      float decke=Max(qW.y,weltAlt[j].y);
      GrundLage(qW,decke,out float grundW,out float rAlt);
      grundWelt[j]=grundW;
      float rFlach=Flachradius();
      if(letzter){
        float ziel=qW.y-grundW<=rAlt+.018f?1f:0f;
        flach[j]=MoveTowards(flach[j],ziel,ds*(ziel>flach[j]?6f:2f));
      }
      float radius=rFlach+(rAlt-rFlach)*Max(0f,Cos(flach[j]*PI*.5f));
      float yW=grundW+radius;
      if(qW.y<=yW+.0005f){
          if(qW.y<yW)bodenStoss[j]+=yW-qW.y;
          qW.y=yW;
          if(letzter)bodenKontakt[j]=true;
       }else if(letzter)bodenKontakt[j]=false;
   }
    void Simulieren(float dt){
      if(dt<=0)return;
      // Distinct loose pieces. No constraint, including a bend constraint,
      // survives across a cut. Held ends remain on their seams; every piece
      // with no remaining anchor is solved in world space and keeps its velocity.
      int n=Clamp(CeilToInt(dt*120),1,Teilschritt.Hoechst(120,16));float ds=Min(Teilschritt.alle?.12f:1/24f,dt)/n;
      for(int i=0;i<=N;i++){
        bool f=false;
        if(schulter&&offen){
          if(riss2>0){
             int lo=Lo,hi=Hi;
             if(i<=lo)f=Abgehaengt;
             else if(i<=hi)f=!mitteFehlt;
          }else f=Abgehaengt&&i<=riss;
        }
        if(f&&!freiAktiv[i]){
           weltP[i]=jetztWelt.MultiplyPoint3x4(p[i]);
           freiAktiv[i]=true;frischFrei[i]=true;flach[i]=0f;
        }else if(!f&&freiAktiv[i]){
           p[i]=jetztWelt.inverse.MultiplyPoint3x4(weltP[i]);alt[i]=p[i];
           freiAktiv[i]=false;frischFrei[i]=false;flach[i]=0f;
        }
      }
      float reibung=Exp(-ds*(LoseNaht?5.7f:14.1f)*(1+nass+.65f*eis)*(.61f+.39f*Material.reibung));
      float wind=h.wetter.wind/(1+1.93f*nass);
      var a=new Vector3(wind*(.43f+.59f*Sin(h.zeit*3.1f+s)), -9.81f,wind*.28f);
       float haft=Clamp((.62f+.31f*nass+.11f*eis)*Material.reibung,.035f,2.2f);
       float muHaft=haft*1.18f,muGleit=haft*.88f;
      for(int q=0;q<n;q++){
        for(int i=0;i<=N;i++){bodenKontakt[i]=false;bodenStoss[i]=0;}
         float ratio=q>0||vorher==0?1:Clamp(ds/vorher,.25f,3.8f);
        if(q==0){
           float dsVor=Max(1e-6f,letzteDs),dtVor=Max(1e-6f,letzteDt);
           for(int i=0;i<=N;i++)if(frischFrei[i]){
              Vector3 vLokal=ortBekannt?letzteWelt.MultiplyVector(p[i]-alt[i])/dsVor:Vector3.zero;
              Vector3 vWurzel=ortBekannt?(weltP[i]-letzteWelt.MultiplyPoint3x4(p[i]))/dtVor:Vector3.zero;
              weltAlt[i]=weltP[i]-(vLokal+vWurzel)*ds/Max(1e-4f,ratio*reibung);
              frischFrei[i]=false;
           }
        }
        for(int i=0;i<=N;i++){
          bool istFrei=freiAktiv[i];
          if(!istFrei&&(i==0&&!Abgehaengt||i==N)){alt[i]=p[i]=ziel[i];continue;}
          if(mitteFehlt&&riss2>0&&i>Lo&&i<=Hi){alt[i]=p[i]=ziel[i];continue;}
          var x=istFrei?weltP[i]:p[i];
          var vel=Vector3.ClampMagnitude((x-(istFrei?weltAlt[i]:alt[i]))*(ratio*reibung),ds*3.67f);
          if(istFrei)weltAlt[i]=x;else alt[i]=x;
          var force=a;
          if(schulter&&LoseNaht&&!istFrei){
            bool untenAmStoff=!offen||i>Hi;
            float abschnitt=untenAmStoff?(N-i)/(float)N:i/(float)N;
            float gestaucht=Clamp01(abschnitt*2);
            float beat=Sin(h.zeit*3.86f+abschnitt*4.28f+s*2.7f);
            force+=new Vector3(sign*(untenAmStoff?1.18f:-.74f)*(1-eis*.74f)+wind*.38f*beat,0,.219f+gestaucht*(.67f+.48f*beat))*gestaucht;
          }
          if(!LoseNaht)force+=(ziel[i]-x)*(schulter?1130:397);
          if(istFrei)weltP[i]=x+vel+force*(ds*ds);
          else p[i]=x+vel+force*(ds*ds);
        }
        for(int iter=0;iter<5;iter++){
           for(int k=0;k<N;k++){
             int i=(iter%2==1)?N-1-k:k;
             if(offen&&(i==riss||(riss2>0&&i==riss2)))continue;
             bool istFrei=freiAktiv[i];
             var diff=istFrei?weltP[i+1]-weltP[i]:p[i+1]-p[i];
             float l=diff.magnitude;if(l<1e-8f)continue;
             float ruhe=LoseNaht?schulter?innen?.00505f:.00582f:innen?.0091f:.01434f:Vector3.Distance(ziel[i],ziel[i+1])*1.021f;
             float frei=(i==0&&!Abgehaengt||i+1==N)?1:2;
             float alpha=1.38e-6f*(1+.68f*nass)/(ds*ds*(1+5.31f*eis)*Material.spannung);
             var delta=diff*((l-ruhe)/(l*(frei+alpha)));
             if(istFrei){
                if(i!=0||Abgehaengt)weltP[i]+=delta;
                if(i+1!=N)weltP[i+1]-=delta;
             }else{
                if(i!=0||Abgehaengt)p[i]+=delta;
                if(i+1!=N)p[i+1]-=delta;
             }
           }
           if(iter==1||iter==4)for(int j=Abgehaengt?0:1;j<N;j++){
              if(freiAktiv[j]){
                  WeltKontakt(ref weltP[j],j,iter==4,ds);
                  if(iter==4&&bodenKontakt[j]){
                     var schritt=weltP[j]-weltAlt[j];
                     var tangential=new Vector3(schritt.x,0,schritt.z);
                     float laenge=tangential.magnitude;
                     if(laenge>1e-7f){
                        float normal=Max(bodenStoss[j],9.81f*ds*ds);
                        Vector3 neu=laenge<=muHaft*normal?Vector3.zero:tangential*(1f-muGleit*normal/laenge);
                        weltP[j]=new Vector3(weltAlt[j].x+neu.x,weltP[j].y,weltAlt[j].z+neu.z);
                     }
                  }
               }
              else{
                 Kontakt(ref p[j],j/(float)N);
                 if(iter==4)Satinkontakt(ref p[j],j);
              }
           }
        }
      }
      var rueck=jetztWelt.inverse;
      for(int i=0;i<=N;i++)if(freiAktiv[i])p[i]=rueck.MultiplyPoint3x4(weltP[i]);
      vorher=ds;letzteDs=ds;
    }
   static void Ausweichen(ref Vector3 q,Vector3 a,Vector3 b,float ra,float rb){
      var v=b-a;float t=Clamp01(Vector3.Dot(q-a,v)/Max(.001f,v.sqrMagnitude));
      var p=a+v*t;var x=q-p;float rad=Lerp(ra,rb,t);
      if(x.sqrMagnitude<rad*rad)q=p+rad*x.normalized;
   }
   // Free pieces meet the hip sheets up to this height; the body capsules stay below 1 m.
   const float HueftGrenze=1.22f;
   readonly Seidenband.Huelle[] huellen=new Seidenband.Huelle[3];
   readonly bool[] huellFrei=new bool[3];
   Seidenband.Huelle armHuelle;
   // Body contour for the drawn rings: torso raster plus the hip sheets of a loose piece.
   void Huelle(ref Vector3 q,float rad,bool frei){
     if(pf.kontur.bereit)pf.kontur.Stuetze(ref q,rad);
     if(gruppe==0&&q.y<=(frei?HueftGrenze:1f))Stoffhuelle(ref q,rad,q);
   }
   void Kontakt(ref Vector3 q,float f,bool frei=false){
     if(gruppe==2){
       string e=s==0?"_l":"_r";
       var mitte=r.Lokal("lowerarm"+e)+Vector3.up*r.hoehe;
       var oben=r.Lokal("upperarm"+e)+Vector3.up*r.hoehe;
       var unten=r.Lokal("hand"+e)+Vector3.up*r.hoehe;
       Ausweichen(ref q,oben,mitte,.066f,.055f);
       Ausweichen(ref q,mitte,unten,.055f,.039f);
       h.gewebe?.rumpf.Beruehre(ref q,.0072f,.02f);
       Boden(ref q);return;
     }
     if(pf.kontur.bereit){
       pf.kontur.Stuetze(ref q,schulter?(innen?.0076f:.0112f):.0072f);
     }else{
       // Do not mix the inside and outside of the same cloth, even if a
       // fast-moving free end would cross the collar or upper seam.
       int k=Clamp(RoundToInt(f*N),0,N);
       float extra=q.y<ziel[k].y?Min(.088f,(ziel[k].y-q.y)*.86f):0;
       float lo=ziel[k].z+extra-.002f;
       if(schulter){
         float peak=ziel[N].z+.052f*(1-S(.05f,.114f,Abs(q.y-ziel[N].y+.076f)));
         if(q.y<ziel[N].y+.022f)lo=Max(lo,peak*S(ziel[N].y+.035f,ziel[N].y-.055f,q.y));
         if(q.y<ziel[N].y-.18f)lo=Lerp(lo,ziel[0].z+.059f,S(.18f,.31f,ziel[N].y-q.y));
       }
       if(q.z<lo)q.z=lo;
     }
     if(gruppe==0&&q.y<=(frei?HueftGrenze:1f))Stoffhuelle(ref q,schulter?(innen?.0076f:.0112f):.0072f,q);
     Boden(ref q);
   }
   // Free end pieces rest on the drawn satin, like the held nodes (full radius, no seam fade).
   void Satinfrei(ref Vector3 q){
     if(gruppe==0&&schulter)quelle.Raus(ref q,.0045f,.03f);
   }
   // Legs, hips and the cloth below the torso: the raster of Aufhaengung ends above them.
   // Body capsules and the real sheets of skirt and sash (Gewebe.Bahn.p) block a node of
   // radius rad from the outer side; it may slide along them. von = position before the step,
   // so a fast fall cannot tunnel through a sheet.
   void Stoffhuelle(ref Vector3 q,float rad,Vector3 von){
     var g=h.gewebe;
     if(g==null||gruppe!=0||!schulter)return;
     // The real hip skin first (own raster, nearest worn triangle); capsules and sheets stay as outer bounds.
     if(pf.huefthautAktiv&&q.y<=HueftGrenze)pf.huefthaut.Raus(ref q,Min(rad,.0045f),.03f);
     var vor=q;
     if(q.y<=1f){
       g.Abstand(ref q);
       var schub=q-vor;
       if(schub.sqrMagnitude>1e-10f)q+=schub.normalized*rad;
     }
     float achse=r.Lokal("pelvis").z;
     foreach(var b in g.bahnen){
       if(b.arm||b.ab||!b.aktiv)continue;
       var lo=Vector3.Min(q,von)-Vector3.one*rad;var hi=Vector3.Max(q,von)+Vector3.one*rad;
       for(int j=0;j<b.ny;j++)for(int i=0;i<b.nx;i++){
         int k=j*b.w+i,w=b.w;
         if(!b.Vorhanden(k)||!b.Vorhanden(k+1)||!b.Vorhanden(k+w)||!b.Vorhanden(k+w+1))continue;
         Vector3 a0=b.p[k],a1=b.p[k+1],a2=b.p[k+w],a3=b.p[k+w+1];
         if(Min(Min(a0.y,a1.y),Min(a2.y,a3.y))>hi.y||Max(Max(a0.y,a1.y),Max(a2.y,a3.y))<lo.y)continue;
         if(Min(Min(a0.x,a1.x),Min(a2.x,a3.x))>hi.x||Max(Max(a0.x,a1.x),Max(a2.x,a3.x))<lo.x)continue;
         if(Min(Min(a0.z,a1.z),Min(a2.z,a3.z))>hi.z||Max(Max(a0.z,a1.z),Max(a2.z,a3.z))<lo.z)continue;
         if(Stoss(a0,a1,a2,achse,q,von,rad,out Vector3 neu))q=neu;
         if(Stoss(a1,a3,a2,achse,q,von,rad,out neu))q=neu;
       }
     }
   }
   static bool Stoss(Vector3 a,Vector3 b,Vector3 c,float achse,Vector3 q,Vector3 von,float rad,out Vector3 neu){
     neu=q;
     var n=Vector3.Cross(b-a,c-a);float len=n.magnitude;
     if(len<1e-9f)return false;
     n/=len;
     var m=(a+b+c)*(1f/3f);
     // The outer side points away from the body axis (front sheet forward, trains backward).
     if(Vector3.Dot(n,new Vector3(m.x,0,m.z-achse))<0)n=-n;
     float ds=Vector3.Dot(von-a,n),dq=Vector3.Dot(q-a,n);
     var p=Stoffanker.Naechster(q,a,b,c);
     var e=q-p;float l=e.magnitude;
     if(l<rad){
       neu=dq>=0&&l>1e-6f?p+e/l*rad:p+n*rad;
       return true;
     }
     if(ds>=0&&dq<0){
       // Crossing from the outer side between two steps: stop at the sheet, keep the tangential part.
       var x=von+(q-von)*(ds/(ds-dq));
       var u=b-a;var w=c-a;var t=x-a;
       float uu=Vector3.Dot(u,u),uw=Vector3.Dot(u,w),ww=Vector3.Dot(w,w),tu=Vector3.Dot(t,u),tw=Vector3.Dot(t,w);
       float det=uu*ww-uw*uw;
       if(Abs(det)<1e-14f)return false;
       float s=(ww*tu-uw*tw)/det,v=(uu*tw-uw*tu)/det;
       if(s<0||v<0||s+v>1)return false;
       neu=q+n*(rad-dq);
       return true;
     }
     return false;
   }
   // Exact contact with the worn satin that remains after the cut (baked pose, grid lookup).
   // Held nodes fade in over four nodes so the seam itself never moves.
   void Satinkontakt(ref Vector3 q,int j){
     if(gruppe!=0||!schulter||j<0||j>N)return;
     if(mitteFehlt&&riss2>0&&j>Lo&&j<=Hi)return;
     float fest=freiAktiv[j]?1f:S(0,1,Min(Abgehaengt?N:j,N-j)/4f);
     float r=.0045f*fest;
     if(r<.0005f)return;
     quelle.Raus(ref q,r,.03f);
   }
   void Boden(ref Vector3 q){
     float grund=Bodenhoehe(q);
     
     if(q.y<grund)q.y=grund;
   }
   const float WeltGrenze=500f;
   static bool WeltpunktGueltig(Vector3 w)=>
     float.IsFinite(w.x)&&float.IsFinite(w.y)&&float.IsFinite(w.z)&&
     Abs(w.x)<=WeltGrenze&&Abs(w.y)<=WeltGrenze&&Abs(w.z)<=WeltGrenze;
    Vector3 BodenNormale(Vector3 mitteW){
      if(pf.Weltboden==null&&h.gewebe.boden==null)return Vector3.up;
      const float e=.035f;
      float d=mitteW.y;
      float Hoehe(Vector3 q){
        if(pf.Weltboden!=null)return pf.Weltboden(q.x,q.z,d);
        GrundLage(q,q.y,out float g,out float r);return g;
      }
      float gx1=Hoehe(mitteW+new Vector3(e,0,0));
      float gx0=Hoehe(mitteW-new Vector3(e,0,0));
      float gz1=Hoehe(mitteW+new Vector3(0,0,e));
      float gz0=Hoehe(mitteW-new Vector3(0,0,e));
      var n=new Vector3(-(gx1-gx0)/(2*e),1f,-(gz1-gz0)/(2*e));
      if(!float.IsFinite(n.x)||!float.IsFinite(n.y)||!float.IsFinite(n.z))return Vector3.up;
      n.Normalize();
      return n.y<.25f?Vector3.up:n;
    }
   internal bool MitteMerken(out Vector3[] punkte){
     punkte=null;
     if(gruppe!=0||!schulter||!offen||riss2<=0||mitteFehlt||!Sichtbar)return false;
     int a=Lo+1,b=Hi;
     if(b<=a)return false;
     var q=new Vector3[b-a+1];
     for(int i=a;i<=b;i++){
       if(!freiAktiv[i])return false;
       var w=weltP[i];
       if(!WeltpunktGueltig(w))return false;
       q[i-a]=w;
     }
     punkte=q;return true;
   }
   internal bool MitteSetzen(Vector3[] punkte){
     if(gruppe!=0||!schulter||!offen||riss2<=0||!Sichtbar)return false;
     int a=Lo+1,b=Hi;
     if(punkte==null||b<=a||punkte.Length!=b-a+1)return false;
     for(int i=0;i<punkte.Length;i++)if(!WeltpunktGueltig(punkte[i]))return false;
     var rueck=h.ort.worldToLocalMatrix;
     for(int i=a;i<=b;i++){
       int k=i-a;
       weltP[i]=punkte[k];weltAlt[i]=weltP[i];
       p[i]=rueck.MultiplyPoint3x4(weltP[i]);alt[i]=p[i];
       freiAktiv[i]=true;frischFrei[i]=false;
        GrundLage(weltP[i],weltP[i].y,out float grundW,out float rAlt);
        grundWelt[i]=grundW;
        flach[i]=StartFlach(weltP[i].y-grundW,rAlt,Flachradius());
     }
     mitteFehlt=false;
     return true;
   }
   internal void MitteVerloren(){
     if(riss2<=0)return;
     mitteFehlt=true;
     for(int i=Lo+1;i<=Hi;i++){freiAktiv[i]=false;frischFrei[i]=false;flach[i]=0f;p[i]=alt[i]=ziel[i];}
     enden[2].An=false;
   }
   Vector3 Lose(int j,float f){
     int lo=Zweifach?Min(riss,riss2):riss;
     int hi=Zweifach?Max(riss,riss2):riss;
     if(j==2){
       if(!Zweifach)return p[Clamp(lo,0,N)];
       int a=lo+1,b=hi;
       if(b<=a)return p[Clamp(a,0,N)];
       float k=a+f*(b-a);
       int ix=Clamp((int)k,a,b-1);
       return Vector3.LerpUnclamped(p[ix],p[ix+1],k-ix);
     }
     float kk=j==0?f*lo:N-f*(N-hi-1);
     int ii=Clamp((int)kk,0,N-1);
     return Vector3.LerpUnclamped(p[ii],p[ii+1],kk-ii);
   }
   bool EndeFrei(int j){
     if(j==0)return freiAktiv[0];
     if(j==2&&riss2>0)return freiAktiv[Clamp(Lo+1,0,N)];
     return false;
   }
   void Ende(int j,Vector3 start,Vector3 side,Vector3 outDir,float dt,float inHand){
      var a=zipfel[j];var old=vergangen[j];int sideSign=j==0?-1:1;
      float segment=(schulter?j==0?.052f:.045f:innen?.061f:.083f)/Seidenband.Frei;
      float f=(j==0?riss:N-riss-1)/14.5f;
      segment*=Clamp(f,.52f,1.46f);
      int n=Clamp(CeilToInt(dt*120),1,Teilschritt.Hoechst(120,16));float ds=Min(Teilschritt.alle?.12f:1/24f,dt)/n;
      if(frisch[j]||Vector3.Distance(a[0],start)>.13f){
        for(int k=0;k<=Seidenband.Frei;k++)old[k]=a[k]=start+(side*(sideSign*.59f)+Vector3.down*.7f+outDir*.36f).normalized*(segment*k);
        frisch[j]=false;
      }
      if(dt<=0)return;
      for(int q=1;q<=n;q++){
        old[0]=a[0]=Vector3.Lerp(a[0],start,1f/(n+1-q));
        for(int i=1;i<=Seidenband.Frei;i++){
          var v=Vector3.ClampMagnitude((a[i]-old[i])*Exp(-ds*(7+nass*6)),ds*3);
          old[i]=a[i];var ziel=a[0]+side*(sideSign*segment*i*.8f)+outDir*.012f;
          a[i]+=v+(new Vector3(h.wetter.wind*.52f*Sin(h.zeit*3.84f+j)/(1+nass),-9.81f,.177f)+(ziel-a[i])*(inHand*158+eis*90+13))*(ds*ds);
        }
        for(int k=0;k<6;k++)for(int i=1;i<=Seidenband.Frei;i++){
          var z=a[i]-a[i-1];float l=z.magnitude;if(l<1e-8f)continue;
          var d=z*((l-segment)/l*(i==1?1:.5f));
          a[i]-=d;if(i>1)a[i-1]+=d;
          if(k==5){Kontakt(ref a[i],.5f,true);Satinfrei(ref a[i]);}
        }
        // Reziprok: Segmentmitten stützen und beide Endstücke halten Abstand.
        var gegen=zipfel[1-j];
        for(int i=1;i<=Seidenband.Frei;i++){
          var mitteSeg=(a[i]+a[i-1])*.5f;var vor=mitteSeg;
          Kontakt(ref mitteSeg,.5f,true);Satinfrei(ref mitteSeg);
          var schub=mitteSeg-vor;
          if(schub.sqrMagnitude>0){a[i]+=schub;if(i>1)a[i-1]+=schub;}
          var ab=a[i]-gegen[i];float dq=ab.magnitude;
          if(i>1&&dq<.0032f&&dq>1e-8f)a[i]+=ab*((.0032f-dq)/dq*.5f);
        }
      }
   }
   public bool AnkerFehlt(int j){
     if(j<0||j>1)return false;
     if(!schulter||h.schaden==null)return false;
     Stichlage();
     int naht=gruppe*2+s;
     var f=h.schaden.teile[naht];
     if(f.Grad<=0)return false;
     // A burned-away anchor cannot keep the lower tail suspended.
     // Locate each stitch separately in the parent's cut pattern.
     return Vector3.Distance(f.ort,quelle.Vorlage(stich[j*10]))<f.Radius(naht)+.002f;
   }
   void Knoten(float dt){
     bool bindet=arbeitet&&pf.job!=Typ.Ziehen;
     float t=bindet?pf.t:knoten?6:0;
     float kreuz=S(1.76f,2.52f,t),schling=S(2.46f,3.54f,t);
     if(bindet&&t>=4.433f&&!knoten){knoten=true;Geknotet();}
     float los=S(4.405f,5.184f,t);
     float kraft=S(3.691f,4.43f,t);
     float reiben=pf.heizen&&pf.warmreiben&&bindet?Sin(pf.ablauf*14.19f)*.0061f:0;
     var mitte=ziel[N/2]+new Vector3(schulter?0:sign*(innen?.012f:.017f),0,schulter?.015f:innen?.021f:.033f);
     // Match the fingers to a material point of each free end first.
     // Keep the crossing in the animated pose data after both ends are held.
     if(bindet&&dt>=0){
       for(int j=0;j<2;j++){
         int hand=j==0?1-s:s;
         var a=Lose(j,.884f);
         float schluss=j==0?1.07f:schulter?.723f:1.381f;
         float nehmen=Puls(schluss-.37f,schluss,schluss+.033f,1.83f,t);
         if(nehmen>0)pf.Arm(hand,a,nehmen);
         if(reiben!=0)pf.Arm(hand,mitte+new Vector3((j==1?sign:-sign)*.023f,(j==0?1:-1)*(.012f+reiben),.088f+(j==0?.012f:-.01f)),.75f);
       }
     }
     var zentrum=Vector3.Lerp((pf.Griff(0)+pf.Griff(1))*.5f,mitte,los);
     var achse=Vector3.Lerp(Vector3.up,(ziel[N/2-2]-ziel[N/2+2]).normalized,los).normalized;
     Vector3 vor=new Vector3(sign*(schulter?.34f:.42f)*los,0,1).normalized;
     Vector3 seitlich=Vector3.Cross(achse,vor).normalized;
     if(seitlich.sqrMagnitude<.1f)seitlich=Vector3.right;
     vor=Vector3.Cross(seitlich,achse).normalized;
     float scale=(schulter?innen?.55f:.82f:innen?.737f:.93f)*(1.51f-.51f*kraft);
     Vector3 Bogen(int se,float f){
        float phase=se*PI*.5f;float u=f*2*PI+phase;
        float z=se*.0036f+.0081f*Sin(1.5f*u+.6f*phase);
        return zentrum+(achse*(.0126f*Sin(u)+.0049f*se*(2*f-1))+
          seitlich*(.0147f*Cos(u)+.011f*se*f)+vor*z)*scale;
     }
     packt=ortsfehler=0;
     int anzahl=riss2>0&&!mitteFehlt?3:2;
     if((riss2<=0||mitteFehlt)&&enden[2].An)enden[2].An=false;
     for(int j=0;j<anzahl;j++){
        var teil=enden[j];var v=teil.bahn;int se=j==1?1:-1;
        if(Abgehaengt&&!offen&&j==0){teil.An=false;continue;}
        if(j<2&&AnkerFehlt(j)){
           teil.An=false;
           continue;
        }
        float grab=j==0?S(.729f,1.071f,t):S(schulter?.434f:1.073f,schulter?.792f:1.398f,t);
        float wickeln=(.49f*kreuz+.51f*schling)*grab;
        var start=ziel[j==0?0:N];
        var finger=pf.Griff(j==0?1-s:s);
        if(wickeln>0){
           for(int i=0;i<=Gerade;i++){
             float f=i/(float)Gerade;
             var weg=Vector3.Lerp(start,Bogen(se,0),f)+Sin(PI*f)*new Vector3(0,-.046f*(1-kraft),.028f);
             var heim=Vector3.Lerp(start,mitte,f)+Sin(PI*f)*new Vector3(0,0,.0054f);
             v[i]=Vector3.Lerp(weg,heim+(Bogen(se,0)-mitte)*(f*f*f*f),los);
           }
           for(int i=1;i<=Rund;i++)v[Gerade+i]=Bogen(se,i/(float)Rund);
           Ende(j,v[Gerade+Rund],seitlich,vor,dt,1-los);
           for(int i=1;i<=Seidenband.Frei;i++)v[Gerade+Rund+i]=zipfel[j][i];
        }else {frisch[j]=true;}
        for(int i=0;i<=M;i++){
           float f=i/(float)M;
           if(wickeln<1){
             var q=Bandpunkt(j,f*(1-asche));
             if(grab>0){
               var zieht=Vector3.Lerp(start,finger,Min(1,f*1.094f));
               zieht.z+=(.034f-.031f*eis)*Sin(PI*f);
               zieht.y-=(.043f+.017f*nass-.037f*eis)*Sin(PI*f)+.0023f*Max(0,i-M+6);
               q=Vector3.Lerp(q,zieht,grab);
             }
             v[i]=wickeln>0?Vector3.Lerp(q,v[i],wickeln):q;
           }
           if(griffVerdeckt(i))Kontakt(ref v[i],j==0?f*.5f:1-f*.5f);
        }
        bool griffVerdeckt(int i)=>i>0&&i<Gerade&&wickeln>.21f;
        float zu=bindet?grab*(j==0?Puls(.916f,1.156f,4.41f,4.81f,t):Puls(schulter?.694f:1.225f,schulter?.968f:1.539f,4.601f,4.959f,t)):0;
        if(zu>0){
          int k=M-4;
          for(int i=Gerade+Rund;i<=M;i++){
            float u=(i-(Gerade+Rund))/(float)(k-(Gerade+Rund));
            v[i]=Vector3.Lerp(v[i],Vector3.LerpUnclamped(v[(Gerade+Rund)],finger,u),zu*wickeln);
          }
          v[k]=Vector3.Lerp(v[k],finger,zu);
          if(zu>.999f)ortsfehler=Max(ortsfehler,Vector3.Distance(v[k],finger));
          packt+=.5f*zu;
        }
        if(pf.kontur.bereit&&gruppe!=2&&!EndeFrei(j)){
           for(int i=1;i<=M;i++){
              if(zu>.60f&&i>=M-7)continue;
              pf.kontur.Stuetze(ref v[i],innen?.0078f:.0117f);
           }
        }
        bool freiBoden=EndeFrei(j)&&wickeln<=.001f&&grab<=.001f&&zu<=0f;
        float maxFlach=0f;
        if(freiBoden){
          for(int r=0;r<=M;r++){
            float f=r/(float)M,u=f*(1-asche),w=0f;
            if(j==2){
              int a=Lo+1,b=Hi;
              if(b<=a)w=flach[Clamp(a,0,N)];
              else{
                float k=a+u*(b-a);int ix=Clamp((int)k,a,b-1);
                w=Lerp(flach[ix],flach[ix+1],Clamp01(k-ix));
              }
            }else if(j==0){
              int lo=Zweifach?Min(riss,riss2):riss;
              float k=u*lo;int ix=Clamp((int)k,0,N-1);
              w=Lerp(flach[ix],flach[ix+1],Clamp01(k-ix));
            }
            teil.bodenflach[r]=Clamp01(w);
            if(w>maxFlach)maxFlach=w;
          }
        }
        if(freiBoden&&maxFlach>.001f){
          Vector3 mitteW=jetztWelt.MultiplyPoint3x4(v[M/2]);
          teil.bodennormale=BodenNormale(mitteW);
          teil.bodenlage=true;
        }else teil.bodenlage=false;
        float breite=schulter?innen?.0041f:.0092f:innen?.0039f:.0063f;
        bool lose=grab<=.001f&&wickeln<=.001f&&zu<=0f;
        teil.traeger=gruppe==0&&lose?quelle:null;
        teil.haut=gruppe==0&&lose&&pf.huefthautAktiv?pf.huefthaut:null;
        // Rings of free pieces also meet the body contour (torso raster, hip sheets); read-only, no feedback.
        huellFrei[j]=Abgehaengt||EndeFrei(j)||j==2;
        if(huellen[j]==null){int jj=j;huellen[j]=(ref Vector3 q,float rad)=>Huelle(ref q,rad,huellFrei[jj]);}
        if(gruppe==2&&armHuelle==null)armHuelle=(ref Vector3 q,float rad)=>h.gewebe?.rumpf.Beruehre(ref q,rad,.02f);
        teil.koerper=gruppe==2?armHuelle:lose?huellen[j]:null;
        teil.halt=j<2&&!EndeFrei(j)?7:0;
        teil.Zeichne(breite,new Vector3(-sign*.114f,schulter?1.458f:innen?1.128f:1.319f,.126f),
           Spielerin.Farben[h.farbe%Spielerin.Farben.Length],nass,eis,asche,h.zeit+j,offen,wickeln>.35f,brennt);
     }
   }
   Vector3 Bandpunkt(int j,float f){
      if(offen)return Lose(j,f);
      if(Abgehaengt){
         float u=(1-f)*N;int ix=Min(N-1,(int)u);
         return Vector3.LerpUnclamped(p[ix],p[ix+1],u-ix);
      }
      float y=(j==0?f:2-f)*(N/2);int k=Min(N-1,(int)y);
      return Vector3.LerpUnclamped(p[k],p[k+1],y-k);
   }
 }
}
}
