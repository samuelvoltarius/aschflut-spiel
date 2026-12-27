using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aschflut {
// Reine Darstellung der Klassenwirkungen (0 Magie, 1 Bogen, 2 Hieb). Keine Treffer- oder Spielregeln:
// Spielen() wird erst nach einem bestaetigten Serverereignis gerufen. Alle Argumente sind Weltkoordinaten.
// Pro Instanz ein fester Pool aus 8 Plaetzen; Meshes und Klone der Materialvorlagen entstehen nur im Konstruktor,
// danach schreibt Tick() nur in vorhandene Arrays und Transforms. Alle Koerper sind geschlossen oder beidseitig.
public sealed class Wirkbild : IDisposable {
 const int Plaetze=8;
 const int RingeStrang=12,RingeGabel=8,Seiten=3;
 const float Grenze=100000f,MaxDt=.25f,Schwerkraft=9.8f,BlitzDauer=.13f;
 const float MagieFlug=.38f;
 const float StreichZeit=.26f,StreichBeschl=1.8f,StreichRadius=1.25f,StreichWinkel=1.15f,StreichNeigung=.5f;
 const float SpitzeLaenge=.44f;

 sealed class Band {
   public GameObject go;public MeshRenderer mr;public Mesh mesh;
   public int n;public Vector3[] pt,bez,rv,vt;public float[] w,th;
   public bool soll,an;
 }
 sealed class Pfeil { public GameObject go;public Transform t;public bool soll,an; }
 sealed class Zack { public Transform t;public MeshRenderer mr;public bool soll,an; }
 sealed class Platz {
   public GameObject go;
   public Band[] band=new Band[4];
   public Pfeil[] pfeil=new Pfeil[2];
   public Zack[] blitz=new Zack[3],funke=new Zack[3];
   public bool aktiv;
   public int rolle,var,seed,nr;
   public float t,dauer,tf,laenge,masse,ph0;
   public Vector3 s,z,d,p1,p2;
 }

 readonly Transform ort;
 readonly int ebene;
 readonly Platz[] pl=new Platz[Plaetze];
 readonly List<Mesh> meshe=new List<Mesh>();
 readonly List<Material> stoffe=new List<Material>();
 Material azur,bern,holz,feder,stahl,glut;
 Mesh zacke,schaft,spitze,fiedern;
 int zaehler;
 bool disposed;

 public Wirkbild(Transform eltern,Material stoff,Material metall){
   if(stoff==null)throw new ArgumentNullException("stoff");
   if(metall==null)throw new ArgumentNullException("metall");
   ort=eltern;ebene=eltern!=null?eltern.gameObject.layer:0;
   azur=Klon(stoff,"Wirkbild Azur",new Color(.10f,.52f,.86f));
   bern=Klon(stoff,"Wirkbild Bernstein",new Color(.93f,.58f,.12f));
   holz=Klon(stoff,"Wirkbild Holz",new Color(.42f,.27f,.13f));
   feder=Klon(stoff,"Wirkbild Feder",new Color(.80f,.76f,.64f));
   stahl=Klon(metall,"Wirkbild Stahl",new Color(.60f,.62f,.66f));
   glut=Klon(metall,"Wirkbild Funke",new Color(1f,.72f,.28f));
   zacke=Koerper("Wirkbild Spitze",4,new Vector3[]{new Vector3(0f,0f,-.3f),Vector3.zero,new Vector3(0f,0f,.7f)},new float[]{0f,.5f,0f},new float[]{0f,.5f,0f},Vector3.up);
   float[] sz={-.425f,-.42f,-.39f,-.37f,.365f,.3655f},sw={0f,.0115f,.0115f,.009f,.009f,0f};
   var sp=new Vector3[sz.Length];
   for(int i=0;i<sz.Length;i++)sp[i]=new Vector3(0f,0f,sz[i]);
   schaft=Koerper("Wirkbild Schaft",6,sp,sw,sw,Vector3.up);
   spitze=Koerper("Wirkbild Pfeilspitze",4,new Vector3[]{new Vector3(0f,0f,.36f),new Vector3(0f,0f,.3605f),new Vector3(0f,0f,.385f),new Vector3(0f,0f,.44f)},new float[]{0f,.022f,.015f,0f},new float[]{0f,.007f,.005f,0f},Vector3.right);
   fiedern=BaueFiedern();
   for(int i=0;i<Plaetze;i++)pl[i]=NeuPlatz(i);
 }

 public bool Aktiv{get{
   if(disposed)return false;
   for(int i=0;i<pl.Length;i++)if(pl[i].aktiv)return true;
   return false;
 }}

 public void Spielen(int rolle,Vector3 start,Vector3 ziel,int variante){
   if(disposed||rolle<0||rolle>2||!Fin(start)||!Fin(ziel))return;
   start=Klemme(start);ziel=Klemme(ziel);
   Platz p=Frei();
   p.aktiv=true;p.nr=++zaehler;p.rolle=rolle;p.var=variante>0?1:0;
   p.seed=p.nr*7919+rolle*31+p.var;p.ph0=Zufall(p.seed,1)*6.2831853f;
   p.s=start;p.z=ziel;
   Vector3 d=ziel-start;p.laenge=d.magnitude;
   p.d=Norm(d,Vector3.forward);
   p.p1=Norm(Vector3.Cross(Vector3.up,p.d),Vector3.right);
   p.p2=Vector3.Cross(p.d,p.p1);
   p.masse=Mathf.Clamp(.8f+p.laenge*.01f,.8f,2f);
   p.t=0f;p.tf=0f;
   if(rolle==0)p.dauer=p.var==1?.66f:.62f;
   else if(rolle==1){p.tf=Mathf.Clamp(p.laenge/70f,.16f,.46f);p.dauer=p.tf+.22f+(p.var==1?.03f:0f);}
   else p.dauer=p.var==1?.56f:.44f;
   Belegen(p);
   p.go.SetActive(true);
   Zeichne(p);
 }

 public void Tick(float dt){
   if(disposed||!(dt>0f))return;
   if(dt>MaxDt)dt=MaxDt;
   for(int i=0;i<pl.Length;i++){
     Platz p=pl[i];if(!p.aktiv)continue;
     p.t+=dt;
     if(p.t>=p.dauer)Ende(p);else Zeichne(p);
   }
 }

 public void Dispose(){
   if(disposed)return;
   disposed=true;
   for(int i=0;i<pl.Length;i++){pl[i].aktiv=false;Daten.Entferne(pl[i].go);}
   for(int i=0;i<meshe.Count;i++)Daten.Entferne(meshe[i]);meshe.Clear();
   for(int i=0;i<stoffe.Count;i++)Daten.Entferne(stoffe[i]);stoffe.Clear();
 }

 // ---- Pool ----
 Platz Frei(){
   for(int i=0;i<pl.Length;i++)if(!pl[i].aktiv)return pl[i];
   Platz best=pl[0];float bf=-1f;
   for(int i=0;i<pl.Length;i++){
     float f=pl[i].t/pl[i].dauer;
     if(f>bf||(f==bf&&pl[i].nr<best.nr)){bf=f;best=pl[i];}
   }
   return best;
 }
 void Ende(Platz p){
   p.aktiv=false;Verberge(p);Anwenden(p);p.go.SetActive(false);
 }
 static void Verberge(Platz p){
   for(int i=0;i<p.band.Length;i++)p.band[i].soll=false;
   for(int i=0;i<p.pfeil.Length;i++)p.pfeil[i].soll=false;
   for(int i=0;i<3;i++){p.blitz[i].soll=false;p.funke[i].soll=false;}
 }
 static void Anwenden(Platz p){
   for(int i=0;i<p.band.Length;i++){Band b=p.band[i];if(b.soll!=b.an){b.an=b.soll;b.mr.enabled=b.soll;}}
   for(int i=0;i<p.pfeil.Length;i++){Pfeil f=p.pfeil[i];if(f.soll!=f.an){f.an=f.soll;f.go.SetActive(f.soll);}}
   for(int i=0;i<3;i++){
     Zack b=p.blitz[i];if(b.soll!=b.an){b.an=b.soll;b.mr.enabled=b.soll;}
     Zack f=p.funke[i];if(f.soll!=f.an){f.an=f.soll;f.mr.enabled=f.soll;}
   }
 }
 static void Mat(MeshRenderer r,Material m){if(r.sharedMaterial!=m)r.sharedMaterial=m;}
 void Belegen(Platz p){
   if(p.rolle==0){
     Mat(p.band[0].mr,azur);Mat(p.band[1].mr,bern);Mat(p.band[2].mr,azur);Mat(p.band[3].mr,bern);
     for(int k=0;k<3;k++){Mat(p.blitz[k].mr,k==1?bern:azur);Mat(p.funke[k].mr,glut);}
   }else if(p.rolle==1){
     Mat(p.band[0].mr,feder);Mat(p.band[1].mr,feder);
     for(int k=0;k<3;k++)Mat(p.funke[k].mr,holz);
   }else{
     Mat(p.band[0].mr,stahl);Mat(p.band[1].mr,stahl);
     for(int k=0;k<3;k++){Mat(p.blitz[k].mr,glut);Mat(p.funke[k].mr,glut);}
   }
 }

 // ---- Ablauf je Rolle ----
 void Zeichne(Platz p){
   Verberge(p);
   if(p.rolle==0)Magie(p);else if(p.rolle==1)Bogen(p);else Hieb(p);
   Anwenden(p);
 }

 // Zwei gegenlaeufige Straenge (Azur/Bernstein) um die Achse, Kontaktblitz, Gabel(n), fallende Funken.
 void Magie(Platz p){
   float x=Mathf.Clamp01(p.t/MagieFlug),h=x*(2f-x);
   float fuss=Mathf.Max(h-.6f,Glatt((p.t-MagieFlug)/(p.dauer-MagieFlug)));
   Strang(p,p.band[0],1f,fuss,h);
   Strang(p,p.band[1],-1f,fuss,h);
   Gabel(p,p.band[2],.20f,.44f,0f);
   if(p.var==1)Gabel(p,p.band[3],.25f,.49f,3.1416f);
   Kranz(p,MagieFlug,.5f*p.masse,.05f*p.masse,3);
   Funken(p,MagieFlug,p.var==1?3:2,1f,.11f);
 }
 void Strang(Platz p,Band b,float vorz,float u0,float u1){
   if(u1-u0<.004f)return;
   float amp=Mathf.Clamp(p.laenge*.035f,.10f,.45f),bog=Mathf.Clamp(p.laenge*.04f,.05f,1.2f)*vorz;
   float r0=Mathf.Clamp(.016f+p.laenge*.0003f,.016f,.045f);
   for(int i=0;i<b.n;i++){
     float f=i/(float)(b.n-1),u=Mathf.Lerp(u0,u1,f),env=Mathf.Sin(Mathf.PI*u);
     float w=u*9.4f*vorz+p.ph0+p.t*16f*vorz;
     b.pt[i]=Vector3.Lerp(p.s,p.z,u)+(p.p1*Mathf.Cos(w)+p.p2*Mathf.Sin(w))*(amp*env)+p.p1*(bog*env);
     b.w[i]=b.th[i]=r0*Mathf.Sqrt(Bogen01(f))*(.55f+.45f*f);
     b.bez[i]=p.p1;
   }
   b.soll=true;Fuelle(b);
 }
 void Gabel(Platz p,Band b,float ts,float te,float wink){
   float g=(p.t-ts)/(te-ts);
   if(g<=0f||g>=1f)return;
   float kopf=Mathf.Min(1f,g*2.2f),fuss=Mathf.Max(0f,(g-.45f)/.55f);
   if(kopf-fuss<.02f)return;
   Vector3 o=Vector3.Lerp(p.s,p.z,.5f);
   float a=p.ph0+wink,quer=Mathf.Clamp(.3f+p.laenge*.08f,.3f,2.5f);
   Vector3 e=o+p.d*(p.laenge*.2f)+(p.p1*Mathf.Cos(a)+p.p2*Mathf.Sin(a))*quer;
   Vector3 q=Norm(Vector3.Cross(Norm(e-o,p.d),p.d),p.p1);
   float r0=Mathf.Clamp(.008f+p.laenge*.00012f,.008f,.02f);
   int tak=(int)(p.t*60f);
   for(int i=0;i<b.n;i++){
     float f=i/(float)(b.n-1),u=Mathf.Lerp(fuss,kopf,f);
     float zig=((i&1)==0?1f:-1f)*quer*.16f*Mathf.Sin(Mathf.PI*u)*(.6f+.4f*Zufall(p.seed,i+tak));
     b.pt[i]=Vector3.Lerp(o,e,u)+q*zig;
     b.w[i]=b.th[i]=r0*Mathf.Sqrt(Bogen01(f));
     b.bez[i]=p.p1;
   }
   b.soll=true;Fuelle(b);
 }

 // Holzpfeil auf Parabel, bei variante 1 zweiter Pfeil mit eigener Spur daneben; am Ziel kurzes Nachzittern.
 void Bogen(Platz p){
   for(int j=0;j<=p.var;j++)Pfeilbahn(p,j);
   Funken(p,p.tf,2,.7f,.09f);
 }
 static Vector3 Bahn(Vector3 a,Vector3 b,float hoch,float s){return Vector3.Lerp(a,b,s)+Vector3.up*(4f*hoch*s*(1f-s));}
 void Pfeilbahn(Platz p,int j){
   float te=p.t-j*.03f;
   if(te<=0f)return;
   Pfeil pf=p.pfeil[j];Band spur=p.band[j];
   float s=Mathf.Min(1f,te/p.tf),tau=Mathf.Max(0f,te-p.tf);
   float seite=j==1?Mathf.Clamp(.12f+p.laenge*.004f,.12f,.6f):0f,ende=j==1?Mathf.Clamp(p.laenge*.002f,.05f,.15f):0f;
   Vector3 a=p.s+p.p1*seite,z=p.z+p.p1*ende;
   float hoch=Mathf.Clamp(p.laenge*.07f,.12f,8f);
   float sk=Mathf.Clamp01((p.tf+.20f-te)/.06f);
   if(sk>0f){
     Vector3 tn=Norm((z-a)+Vector3.up*(4f*hoch*(1f-2f*s)),p.d);
     float gr=Mathf.Clamp(.9f+p.laenge*.012f,.9f,2f)*sk;
     Quaternion q=Blick(tn)*Quaternion.AngleAxis(Mathf.Min(te,p.tf)/p.tf*480f,Vector3.forward);
     if(tau>0f)q=q*Quaternion.AngleAxis(4f*Mathf.Exp(-tau*16f)*Mathf.Sin(tau*80f),Vector3.right);
     Setze(pf.t,Bahn(a,z,hoch,s)-q*Vector3.forward*(SpitzeLaenge*gr),q,Vector3.one*gr);
     pf.soll=true;
   }
   float kopf=s,fuss=Mathf.Max(Mathf.Max(0f,s-.45f),Mathf.Clamp01(tau/.12f));
   if(kopf-fuss>.01f){
     for(int i=0;i<spur.n;i++){
       float f=i/(float)(spur.n-1);
       spur.pt[i]=Bahn(a,z,hoch,Mathf.Lerp(fuss,kopf,f));
       spur.w[i]=spur.th[i]=.011f*Bogen01(Mathf.Pow(f,1.6f));
       spur.bez[i]=p.p1;
     }
     spur.soll=true;Fuelle(spur);
   }
 }

 // Beschleunigter Schnitt als Sichelband aus Klingenfacetten um den Zielpunkt; variante 1 faehrt einen
 // zweiten, gegenlaeufigen Bogen. Der Funkenkontakt liegt genau dort, wo der Bogen das Ziel kreuzt.
 void Hieb(Platz p){
   Streich(p,p.band[0],0f,.6f,1f);
   if(p.var==1)Streich(p,p.band[1],.14f,-.6f,-1f);
   float tc=StreichZeit*Mathf.Pow(.5f,1f/StreichBeschl);
   float tk=(p.var==1&&p.t>=tc+BlitzDauer)?tc+.14f:tc;
   Kranz(p,tk,.42f*p.masse,.035f*p.masse,3);
   Funken(p,tc,3,1f,.10f);
 }
 void Streich(Platz p,Band b,float t0,float neigung,float vorz){
   float x=(p.t-t0)/StreichZeit;
   if(x<=0f)return;
   float h=x>=1f?1f:Mathf.Pow(x,StreichBeschl);
   float fuss=Mathf.Max(h-.65f,x>1f?Glatt((x-1f)/.55f):0f);
   if(h-fuss<.01f)return;
   Vector3 ax=Norm(p.p1*Mathf.Cos(neigung)+p.p2*Mathf.Sin(neigung),p.p1)*vorz;
   Vector3 nn=Norm(Vector3.Cross(p.d,ax),p.p2);
   Vector3 qq=Norm(nn*Mathf.Cos(StreichNeigung)-p.d*Mathf.Sin(StreichNeigung),nn);
   Vector3 mitte=p.z+qq*StreichRadius;
   for(int i=0;i<b.n;i++){
     float f=i/(float)(b.n-1),u=Mathf.Lerp(fuss,h,f),ang=-StreichWinkel+2f*StreichWinkel*u;
     Vector3 rad=ax*Mathf.Sin(ang)-qq*Mathf.Cos(ang);
     float k=Bogen01(Mathf.Pow(f,1.6f));
     b.pt[i]=mitte+rad*StreichRadius;
     b.w[i]=.16f*k;b.th[i]=.014f*k;b.bez[i]=rad;
   }
   b.soll=true;Fuelle(b);
 }

 // ---- gemeinsame Effekte am Ziel ----
 void Kranz(Platz p,float tk,float laenge,float breite,int anzahl){
   float g=(p.t-tk)/BlitzDauer;
   if(g<=0f||g>=1f)return;
   float s=Bogen01(Mathf.Sqrt(g));
   for(int k=0;k<anzahl;k++){
     float a=p.ph0*2f+k*2.1f;
     Vector3 e=Norm(p.p1*Mathf.Cos(a)+p.p2*Mathf.Sin(a)-p.d*.6f,p.p1);
     float len=laenge*s*(.8f+.4f*Zufall(p.seed,10+k));
     Setze(p.blitz[k].t,p.z+e*(len*.3f),Blick(e),new Vector3(breite*s,breite*s,len));
     p.blitz[k].soll=true;
   }
 }
 void Funken(Platz p,float tk,int anzahl,float tempo,float laenge){
   float tau=p.t-tk;
   if(tau<=0f)return;
   float rest=Mathf.Clamp01((p.dauer-p.t)/.12f);
   for(int k=0;k<anzahl;k++){
     float a=p.ph0*1.7f+k*2.4f;
     Vector3 v0=Norm(p.p1*Mathf.Cos(a)+p.p2*Mathf.Sin(a),p.p1)*((1.4f+1.2f*Zufall(p.seed,20+k))*tempo)
       +Vector3.up*((1.1f+.8f*Zufall(p.seed,30+k))*tempo)-p.d*(.8f*tempo);
     Vector3 pos=p.z+v0*tau+Vector3.down*(.5f*Schwerkraft*tau*tau);
     Vector3 e=Norm(v0+Vector3.down*(Schwerkraft*tau),Vector3.down);
     float len=laenge*p.masse*rest;
     Setze(p.funke[k].t,pos,Blick(e),new Vector3(len*.22f,len*.22f,len));
     p.funke[k].soll=true;
   }
 }

 // ---- Mathematik ----
 // Sinusbogen 0..1 -> 0..1..0; Mathf.PI ist als float etwas zu gross, sin(PI) waere -8.7e-8 und Sqrt davon NaN.
 static float Bogen01(float x){return x<=0f||x>=1f?0f:Mathf.Sin(Mathf.PI*x);}
 static float Glatt(float x){return x<=0f?0f:x>=1f?1f:x*x*(3f-2f*x);}
 static Vector3 Norm(Vector3 v,Vector3 fb){float q=v.sqrMagnitude;return q<1e-12f?fb:v/Mathf.Sqrt(q);}
 static Quaternion Blick(Vector3 e){return Quaternion.LookRotation(e,Mathf.Abs(e.y)>.95f?Vector3.right:Vector3.up);}
 static bool Fin(float f){return !float.IsNaN(f)&&!float.IsInfinity(f);}
 static bool Fin(Vector3 v){return Fin(v.x)&&Fin(v.y)&&Fin(v.z);}
 static Vector3 Klemme(Vector3 v){return new Vector3(Mathf.Clamp(v.x,-Grenze,Grenze),Mathf.Clamp(v.y,-Grenze,Grenze),Mathf.Clamp(v.z,-Grenze,Grenze));}
 static float Zufall(int seed,int k){
   unchecked{
     uint h=(uint)seed*374761393u+(uint)k*668265263u+362437u;
     h=(h^(h>>13))*1274126177u;h^=h>>16;
     return (h&0xFFFFFFu)/16777216f;
   }
 }
 Vector3 Lokal(Vector3 w){return ort!=null?ort.InverseTransformPoint(w):w;}
 void Setze(Transform t,Vector3 pos,Quaternion rot,Vector3 groesse){
   t.position=pos;t.rotation=rot;
   if(ort!=null){
     Vector3 l=ort.lossyScale;
     groesse=new Vector3(Mathf.Abs(l.x)>1e-5f?groesse.x/l.x:groesse.x,Mathf.Abs(l.y)>1e-5f?groesse.y/l.y:groesse.y,Mathf.Abs(l.z)>1e-5f?groesse.z/l.z:groesse.z);
   }
   t.localScale=groesse;
 }

 // Dreiseitige/n-seitige Koerper entlang einer Mittellinie. Ring i: Mittelpunkt pt, Breite w entlang bez
 // (senkrecht zur Tangente), Dicke th entlang tangente x bez. Rechtshaendig, Normalen zeigen nach aussen.
 static void Ringe(Vector3[] pt,float[] w,float[] th,Vector3[] bez,int n,int m,Vector3[] rv){
   Vector3 tv=Vector3.forward;
   for(int i=0;i<n;i++){
     Vector3 dv=i==0?pt[1]-pt[0]:i==n-1?pt[n-1]-pt[n-2]:pt[i+1]-pt[i-1];
     tv=Norm(dv,tv);
     Vector3 b=Norm(bez[i]-tv*Vector3.Dot(bez[i],tv),Norm(Vector3.Cross(tv,Vector3.up),Vector3.right));
     Vector3 dd=Vector3.Cross(tv,b);
     for(int k=0;k<m;k++){
       float a=k*6.2831853f/m;
       rv[i*m+k]=pt[i]+b*(Mathf.Cos(a)*w[i])+dd*(Mathf.Sin(a)*th[i]);
     }
   }
 }
 // Je Segment und Seite vier eigene Eckpunkte (flache Schattierung, Facettenlook).
 static void Flaechen(Vector3[] rv,int n,int m,Vector3[] vt){
   int o=0;
   for(int r=0;r+1<n;r++)for(int k=0;k<m;k++){
     int k2=(k+1)%m;
     vt[o++]=rv[r*m+k];vt[o++]=rv[r*m+k2];vt[o++]=rv[(r+1)*m+k];vt[o++]=rv[(r+1)*m+k2];
   }
 }
 static int[] Dreiecke(int n,int m){
   var t=new int[(n-1)*m*6];int o=0;
   for(int s=0;s<(n-1)*m;s++){int b=s*4;t[o++]=b;t[o++]=b+1;t[o++]=b+2;t[o++]=b+1;t[o++]=b+3;t[o++]=b+2;}
   return t;
 }
 void Fuelle(Band b){
   Ringe(b.pt,b.w,b.th,b.bez,b.n,Seiten,b.rv);
   for(int i=0;i<b.rv.Length;i++)b.rv[i]=Lokal(b.rv[i]);
   Flaechen(b.rv,b.n,Seiten,b.vt);
   b.mesh.vertices=b.vt;b.mesh.RecalculateNormals();b.mesh.RecalculateBounds();
 }

 // ---- Aufbau (nur im Konstruktor) ----
 Material Klon(Material vorlage,string name,Color c){
   var m=new Material(vorlage){name=name};
   if(m.HasProperty("_Color"))m.color=c;
   if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
   stoffe.Add(m);return m;
 }
 Mesh Koerper(string name,int m,Vector3[] pt,float[] w,float[] th,Vector3 bez){
   int n=pt.Length;var bz=new Vector3[n];
   for(int i=0;i<n;i++)bz[i]=bez;
   var rv=new Vector3[n*m];Ringe(pt,w,th,bz,n,m,rv);
   var vt=new Vector3[(n-1)*m*4];Flaechen(rv,n,m,vt);
   var me=new Mesh{name=name};me.vertices=vt;me.triangles=Dreiecke(n,m);me.RecalculateNormals();me.RecalculateBounds();
   meshe.Add(me);return me;
 }
 // Drei beidseitige Federfahnen mit gezackter Aussenkante am hinteren Schaftende.
 Mesh BaueFiedern(){
   float[] zz={-.415f,-.388f,-.361f,-.334f,-.307f,-.280f,-.253f},hh={.010f,.032f,.042f,.046f,.040f,.036f,.020f};
   var v=new Vector3[3*28];var t=new int[3*72];int to=0;
   for(int a=0;a<3;a++){
     float wk=(90f+a*120f)*Mathf.Deg2Rad,cx=Mathf.Cos(wk),cy=Mathf.Sin(wk);
     int b0=a*28;
     for(int i=0;i<7;i++){
       float hr=hh[i]-((i&1)==1?.006f:0f);
       for(int s=0;s<2;s++){
         v[b0+s*14+i*2]=new Vector3(cx*.008f,cy*.008f,zz[i]);
         v[b0+s*14+i*2+1]=new Vector3(cx*hr,cy*hr,zz[i]);
       }
     }
     for(int i=0;i<6;i++){
       int p0=b0+i*2,p1=p0+1,p2=p0+2,p3=p0+3;
       t[to++]=p0;t[to++]=p1;t[to++]=p3;t[to++]=p0;t[to++]=p3;t[to++]=p2;
       t[to++]=p0+14;t[to++]=p3+14;t[to++]=p1+14;t[to++]=p0+14;t[to++]=p2+14;t[to++]=p3+14;
     }
   }
   var me=new Mesh{name="Wirkbild Federn"};me.vertices=v;me.triangles=t;me.RecalculateNormals();me.RecalculateBounds();
   meshe.Add(me);return me;
 }
 GameObject Kind(string name,Transform eltern){
   var o=new GameObject(name);o.layer=ebene;o.transform.SetParent(eltern,false);return o;
 }
 MeshRenderer Zeichner(GameObject o,Mesh m,Material mat){
   o.AddComponent<MeshFilter>().sharedMesh=m;
   var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
   return r;
 }
 Band NeuBand(Transform eltern,string name,int n){
   var b=new Band();b.n=n;
   b.pt=new Vector3[n];b.bez=new Vector3[n];b.w=new float[n];b.th=new float[n];
   b.rv=new Vector3[n*Seiten];b.vt=new Vector3[(n-1)*Seiten*4];
   b.mesh=new Mesh{name="Wirkbild "+name};b.mesh.MarkDynamic();
   b.mesh.vertices=b.vt;b.mesh.triangles=Dreiecke(n,Seiten);
   meshe.Add(b.mesh);
   b.go=Kind(name,eltern);b.mr=Zeichner(b.go,b.mesh,azur);b.mr.enabled=false;
   return b;
 }
 Pfeil NeuPfeil(Transform eltern,string name){
   var f=new Pfeil();
   f.go=Kind(name,eltern);f.t=f.go.transform;
   Zeichner(Kind("Schaft",f.t),schaft,holz);
   Zeichner(Kind("Federn",f.t),fiedern,feder);
   Zeichner(Kind("Spitze",f.t),spitze,stahl);
   f.go.SetActive(false);
   return f;
 }
 Zack NeuZack(Transform eltern,string name){
   var z=new Zack();
   GameObject o=Kind(name,eltern);z.t=o.transform;z.mr=Zeichner(o,zacke,glut);z.mr.enabled=false;
   return z;
 }
 Platz NeuPlatz(int i){
   var p=new Platz();
   p.go=new GameObject("Wirkbild "+(i+1));p.go.layer=ebene;
   if(ort!=null)p.go.transform.SetParent(ort,false);
   Transform w=p.go.transform;
   p.band[0]=NeuBand(w,"Strang A",RingeStrang);
   p.band[1]=NeuBand(w,"Strang B",RingeStrang);
   p.band[2]=NeuBand(w,"Gabel A",RingeGabel);
   p.band[3]=NeuBand(w,"Gabel B",RingeGabel);
   for(int j=0;j<2;j++)p.pfeil[j]=NeuPfeil(w,"Pfeil "+(j+1));
   for(int k=0;k<3;k++){p.blitz[k]=NeuZack(w,"Kontaktspitze "+(k+1));p.funke[k]=NeuZack(w,"Funke "+(k+1));}
   p.go.SetActive(false);
   return p;
 }

 // ---- Pruefung ----
 static void Soll(bool ok,string text){if(!ok)throw new InvalidOperationException("Wirkbild.Pruefen: "+text);}
 static bool Nah(Vector3 a,Vector3 b,float e){return (a-b).sqrMagnitude<=e*e;}
 int Ressourcen(){
   int teile=0;
   for(int i=0;i<pl.Length;i++)teile+=pl[i].go.GetComponentsInChildren<Transform>(true).Length;
   return meshe.Count*1000000+stoffe.Count*10000+teile;
 }
 int Maske(){
   int m=0;
   for(int i=0;i<pl.Length;i++){
     Platz p=pl[i];
     for(int b=0;b<p.band.Length;b++)if(p.band[b].an)m|=1<<b;
     for(int f=0;f<p.pfeil.Length;f++)if(p.pfeil[f].an)m|=1<<(4+f);
     for(int k=0;k<3;k++){if(p.blitz[k].an)m|=64;if(p.funke[k].an)m|=128;}
   }
   return m;
 }
 Platz Letzter(){
   Platz r=null;
   for(int i=0;i<pl.Length;i++)if(pl[i].aktiv&&(r==null||pl[i].nr>r.nr))r=pl[i];
   return r;
 }
 static bool Innen(Vector3 v,Vector3 lo,Vector3 hi){
   return Fin(v)&&v.x>=lo.x&&v.y>=lo.y&&v.z>=lo.z&&v.x<=hi.x&&v.y<=hi.y&&v.z<=hi.z;
 }
 string Fehlort="";
 bool Schlecht(string name,Vector3 v,Vector3 lo,Vector3 hi,int platz){
   if(Innen(v,lo,hi))return false;
   Fehlort=name+" Platz "+platz+" bei "+v;return true;
 }
 bool Gueltig(Vector3 lo,Vector3 hi){
   Fehlort="";
   for(int i=0;i<pl.Length;i++){
     Platz p=pl[i];
     for(int b=0;b<p.band.Length;b++)if(p.band[b].an)for(int k=0;k<p.band[b].vt.Length;k++)if(Schlecht("Band "+b+" Punkt "+k,p.band[b].vt[k],lo,hi,i))return false;
     for(int f=0;f<p.pfeil.Length;f++)if(p.pfeil[f].an&&(Schlecht("Pfeil "+f,p.pfeil[f].t.position,lo,hi,i)||!Fin(p.pfeil[f].t.localScale)))return false;
     for(int k=0;k<3;k++){
       if(p.blitz[k].an&&(Schlecht("Kontaktspitze "+k,p.blitz[k].t.position,lo,hi,i)||!Fin(p.blitz[k].t.localScale)))return false;
       if(p.funke[k].an&&(Schlecht("Funke "+k,p.funke[k].t.position,lo,hi,i)||!Fin(p.funke[k].t.localScale)))return false;
     }
   }
   return true;
 }
 static double Volumen(Mesh m){
   Vector3[] v=m.vertices;int[] t=m.triangles;Vector3 c=m.bounds.center;double s=0;
   for(int i=0;i+2<t.Length;i+=3){
     Vector3 a=v[t[i]]-c,b=v[t[i+1]]-c,d=v[t[i+2]]-c;
     s+=Vector3.Dot(a,Vector3.Cross(b,d));
   }
   return s/6.0;
 }
 static Vector3 Spitzenort(Pfeil f){return f.t.position+f.t.rotation*Vector3.forward*(SpitzeLaenge*f.t.localScale.z);}
 static int Lauf(Wirkbild w,int r,int v,Vector3 s,Vector3 z,out float dauer){
   w.Spielen(r,s,z,v);
   Soll(w.Aktiv,"Spielen startet nicht ("+r+"/"+v+")");
   Platz p=w.Letzter();dauer=p.dauer;
   Vector3 a=Klemme(s),b=Klemme(z);float m=12f+.2f*(b-a).magnitude;
   Vector3 lo=Vector3.Min(a,b)-Vector3.one*m,hi=Vector3.Max(a,b)+Vector3.one*m;
   int mk=w.Maske(),n=0;
   while(p.aktiv&&n<120){
     w.Tick(1f/60f);mk|=w.Maske();n++;
     Soll(w.Gueltig(lo,hi),"Geometrie ausserhalb der Grenzen oder nicht endlich ("+r+"/"+v+", Schritt "+n+", Strecke "+a+" -> "+b+", Grenzen "+lo+" .. "+hi+", Fund "+w.Fehlort+")");
   }
   Soll(!p.aktiv&&n<=48,"Wirkung endet nicht unter 0.8 s ("+r+"/"+v+")");
   Soll(w.Maske()==0&&!p.go.activeSelf,"Reste nach Ende ("+r+"/"+v+")");
   return mk;
 }
 static void Leeren(Wirkbild w){
   for(int i=0;i<200&&w.Aktiv;i++)w.Tick(.05f);
   Soll(!w.Aktiv,"Pool laeuft nicht leer");
 }

 // Wirft InvalidOperationException beim ersten Regelverstoss; Rueckgabe = knappes Ergebnis.
 public static string Pruefen(){
   var wurzel=new GameObject("WirkbildPruefung");
   Shader sh=Shader.Find("Standard");if(sh==null)sh=Shader.Find("Unlit/Color");
   if(sh==null){Daten.Entferne(wurzel);throw new InvalidOperationException("Wirkbild.Pruefen: kein Shader fuer Pruefmaterial");}
   var ms=new Material(sh);var mm=new Material(sh);
   Wirkbild w=null,w2=null;
   try{
     bool abgelehnt=false;
     try{new Wirkbild(wurzel.transform,null,mm);}catch(ArgumentNullException){abgelehnt=true;}
     Soll(abgelehnt,"Stoffvorlage null wird nicht abgelehnt");
     abgelehnt=false;
     try{new Wirkbild(wurzel.transform,ms,null);}catch(ArgumentNullException){abgelehnt=true;}
     Soll(abgelehnt,"Metallvorlage null wird nicht abgelehnt");

     w=new Wirkbild(wurzel.transform,ms,mm);
     int ress=w.Ressourcen();
     Soll(w.pl.Length==Plaetze&&!w.Aktiv,"Pool nicht bereit");
     Soll(Volumen(w.zacke)>1e-8,"Spitze nicht geschlossen/aussen orientiert");
     Soll(Volumen(w.schaft)>1e-8,"Schaft nicht geschlossen/aussen orientiert");
     Soll(Volumen(w.spitze)>1e-8,"Pfeilspitze nicht geschlossen/aussen orientiert");

     // Dauer, Ende, Form je Rolle und Variante (Verlauf und Teilemenge muessen sich unterscheiden)
     Vector3 start=new Vector3(0f,1f,0f),ziel=new Vector3(12f,2f,-5f);
     var maske=new int[3,2];var dau=new float[3];
     for(int r=0;r<3;r++)for(int v=0;v<2;v++){
       float d;maske[r,v]=Lauf(w,r,v,start,ziel,out d);
       Soll(d<.8f&&d>.25f,"Dauer ausserhalb .25..0.8 s ("+r+"/"+v+")");
       if(v==0)dau[r]=d;
       Soll(maske[r,v]!=0,"Rolle zeigt nichts ("+r+"/"+v+")");
     }
     for(int r=0;r<3;r++){
       Soll((maske[r,1]&maske[r,0])==maske[r,0]&&maske[r,1]!=maske[r,0],"Talent ohne sichtbare Zusatzform (Rolle "+r+")");
       for(int q=r+1;q<3;q++){
         Soll(maske[r,0]!=maske[q,0],"Rollen "+r+"/"+q+" haben gleiche Formen");
         Soll(Mathf.Abs(dau[r]-dau[q])>.01f,"Rollen "+r+"/"+q+" haben gleichen Verlauf");
       }
     }
     Soll(w.Ressourcen()==ress,"Ressourcen nach Dauerlauf veraendert");

     // Endpunkte
     w.Spielen(0,start,ziel,0);Platz p=w.Letzter();w.Tick(.2f);w.Tick(.2f);
     Soll(Nah(p.band[0].pt[RingeStrang-1],ziel,.01f)&&Nah(p.band[1].pt[RingeStrang-1],ziel,.01f),"Magie: Straenge enden nicht im Ziel");
     Leeren(w);
     for(int v=0;v<2;v++){
       w.Spielen(1,start,ziel,v);p=w.Letzter();float tf=p.tf;
       w.Tick(tf*.5f);
       float hoch=Mathf.Clamp((ziel-start).magnitude*.07f,.12f,8f);
       Soll(Nah(Spitzenort(p.pfeil[0]),Vector3.Lerp(start,ziel,.5f)+Vector3.up*hoch,.01f),"Bogen: Parabelscheitel falsch");
       w.Tick(tf);
       Soll(Nah(Spitzenort(p.pfeil[0]),ziel,.001f),"Bogen: Pfeil 1 endet nicht im Ziel");
       if(v==1)Soll(p.pfeil[1].an&&Nah(Spitzenort(p.pfeil[1]),ziel,.2f),"Bogen: zweiter Pfeil fehlt oder endet daneben");
       else Soll(!p.pfeil[1].an,"Bogen: zweiter Pfeil ohne Talent");
       Leeren(w);
     }
     w.Spielen(2,start,ziel,0);p=w.Letzter();w.Tick(.2f);
     float nahe=float.MaxValue;
     for(int i=0;i<p.band[0].n;i++)nahe=Mathf.Min(nahe,(p.band[0].pt[i]-ziel).magnitude);
     Soll(p.band[0].an&&nahe<=.15f,"Hieb: Bogen kreuzt das Ziel nicht");
     Leeren(w);

     // extreme Distanzen und Randlagen
     Vector3[,] faelle={
       {Vector3.zero,Vector3.zero},{Vector3.zero,new Vector3(0f,1e-5f,0f)},{Vector3.zero,new Vector3(0f,50f,0f)},
       {new Vector3(0f,50f,0f),Vector3.zero},{new Vector3(-1e5f,0f,-1e5f),new Vector3(1e5f,50f,1e5f)},
       {new Vector3(-1e9f,0f,0f),new Vector3(1e9f,0f,1e9f)}};
     for(int c=0;c<faelle.GetLength(0);c++)for(int r=0;r<3;r++)for(int v=0;v<2;v++){float d;Lauf(w,r,v,faelle[c,0],faelle[c,1],out d);}

     // negative dt, ungueltige Eingaben
     w.Spielen(0,start,ziel,0);p=w.Letzter();
     w.Tick(-1f);w.Tick(float.NaN);w.Tick(0f);w.Tick(float.NegativeInfinity);
     Soll(p.t==0f&&w.Aktiv,"Negatives oder ungueltiges dt veraendert den Ablauf");
     w.Tick(1000f);
     Soll(Mathf.Abs(p.t-MaxDt)<1e-6f,"dt wird nicht begrenzt");
     Leeren(w);
     w.Spielen(3,start,ziel,0);w.Spielen(-1,start,ziel,0);
     w.Spielen(0,new Vector3(float.NaN,0f,0f),ziel,0);w.Spielen(1,start,new Vector3(0f,float.PositiveInfinity,0f),0);
     Soll(!w.Aktiv,"Ungueltige Eingaben starten eine Wirkung");

     // Pool: 9 Starts auf 8 Plaetze, unabhaengige Zeiten, Wiederverwendung ohne neue Ressourcen
     int n0=w.zaehler;
     for(int i=0;i<Plaetze+1;i++)w.Spielen(i%3,start+Vector3.right*i,ziel,i&1);
     int aktiv=0;
     for(int i=0;i<Plaetze;i++){
       if(w.pl[i].aktiv)aktiv++;
       Soll(w.pl[i].nr!=n0+1,"Neunter Start ersetzt nicht den aeltesten Platz");
     }
     Soll(aktiv==Plaetze&&w.Letzter().nr==n0+Plaetze+1,"Pool nicht voll belegt");
     Leeren(w);
     w.Spielen(0,start,ziel,0);Platz a=w.Letzter();w.Tick(.15f);w.Tick(.15f);
     w.Spielen(2,start,ziel,0);Platz b=w.Letzter();w.Tick(.1f);
     Soll(a!=b&&Mathf.Abs(a.t-.4f)<1e-4f&&Mathf.Abs(b.t-.1f)<1e-4f,"Plaetze laufen nicht unabhaengig");
     while(a.aktiv)w.Tick(.01f);
     Soll(b.aktiv&&b.t>.1f&&b.t<b.dauer,"Zweiter Platz endet mit dem ersten");
     Leeren(w);
     Soll(w.Ressourcen()==ress,"Ressourcen nach Pool-Wiederverwendung veraendert");
     w.Spielen(0,start,ziel,1);w.Tick(.2f);
     Soll(Volumen(w.Letzter().band[0].mesh)>1e-8,"Strang nicht geschlossen/aussen orientiert");
     Leeren(w);

     // Dispose
     w2=new Wirkbild(wurzel.transform,ms,mm);
     w2.Spielen(1,start,ziel,0);w2.Dispose();w2.Dispose();w2.Spielen(1,start,ziel,0);w2.Tick(.1f);
     Soll(!w2.Aktiv,"Wirkung nach Dispose aktiv");
     return "Wirkbild ok: "+Plaetze+" Plaetze, 3 Rollen x 2 Varianten, Dauer Magie/Bogen/Hieb "
       +dau[0].ToString("0.00")+"/"+dau[1].ToString("0.00")+"/"+dau[2].ToString("0.00")+" s, Ressourcen konstant, Randlagen "+faelle.GetLength(0);
   }finally{
     if(w!=null)w.Dispose();
     if(w2!=null)w2.Dispose();
     Daten.Entferne(ms);Daten.Entferne(mm);Daten.Entferne(wurzel);
   }
 }
}
}
