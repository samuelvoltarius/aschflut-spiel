using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
namespace Aschflut {
[Serializable]public sealed class Schnittmuster {
 [Serializable]public sealed class Naht {
   public string name;
   public float[] p,weight;
   public int[] bone;
   public Vector3 Ort(int i,Skelett r){
    var a=Daten.V(p,3*i);var q=Vector3.zero;
    for(int k=i*4;k<i*4+4;k++){
     if(weight[k]<.00001f)continue;
     int b=bone[k];
     q+=weight[k]*(r.stelle[b]+r.drehung[b]*(a-Daten.V(r.mass.rest,3*b)));
    }
    return q;
   }
 }
 public Naht[] seams;
 public Naht this[string name]=>Array.Find(seams,s=>s.name==name);
 public static Schnittmuster Laden(int id)=>JsonUtility.FromJson<Schnittmuster>(System.IO.File.ReadAllText(Mass.Pfad("Schnitt"+id+".json")));
}
// Woven surfaces. Only the sewn loops and short wrist tacks follow bones.
// Ein Stück Tierleib unter der Reiterin: Kapsel in Weltkoordinaten, Radius an a und an b in Metern.
public struct Tierleib {public Vector3 a,b;public float ra,rb;}
// The solver stores metres relative to the figure's root, right-handed
// author data having already been reflected once at export.
public sealed class Gewebe:IDisposable {
 public readonly Spielerin person;
 public readonly Schnittmuster muster;
 public readonly Bahn[] bahnen;
 readonly Skelett r;
 Vector3 vorher;
 Quaternion drehe;
 bool beginnt;
 float zeit,uhr;
 public float niveau=-.0732f;
 public Func<Vector3,float> boden;
 public Begleitstoff umfeld;
 public float masse,restfehler;
 // 0..1: Schärpe mittig halten. Im Sattel und beim Aufsitzen drückt ein gehobener Schenkel sie
 // sonst zur Seite; so legt sie sich über ihn und deckt weiter wie im Stand.
 internal float mitte;
 // O91: Beim Umdrehen und Losrennen schlug die vordere Bahn waagrecht zur Seite weg. Sie darf schwingen,
 // aber nur so weit, dass sie vorn deckt. Probe --seidenprobe --anlauf misst beide Fassungen.
 internal static bool frontFrei;
 public static bool ohneWaten; // nur Prüfung: Stand ohne Wasser im Stoff
 // Beide Schleppenbahnen sind in der Mitte vernäht und glitten im Stand gemeinsam zur Seite: ein Bein stand dann frei.
 // Nach innen haben sie nur begrenzt Spiel, nach außen schwingen sie frei. Probe --rockprobe, alte Fassung mit --schleppefrei.
 internal static bool schleppeFrei=Ablauf.Flag("--schleppefrei");
 // O90: Im Sattel liegt der Stoff auf dem Tier. Die Reitansicht füllt die Kapseln je Bild, 0 heißt: kein Tier.
 public readonly Tierleib[] tier=new Tierleib[12];public int tierZahl;
 readonly Kapsel[] leib=new Kapsel[12];int leibZahl;
 void Tierform(){
   leibZahl=Min(tierZahl,leib.Length);float m=1/Max(.12f,person.ort.lossyScale.x);
   for(int i=0;i<leibZahl;i++){ref var t=ref tier[i];leib[i]=new Kapsel(person.ort.InverseTransformPoint(t.a),person.ort.InverseTransformPoint(t.b),t.ra*m,t.rb*m);}
 }
 // Wie viele Stoffpunkte stecken im Tier, wie tief höchstens (Probe)? Gibt die Zahl der Kapseln zurück.
 internal static string tierWo="-";
 internal int ImTier(out int punkte,out float tief){
   int n=0;float t=0;string teil="";int nr=0;tierWo="-";
   void Miss(Vector3 q){float am=0;int welche=0;nr++;for(int i=0;i<leibZahl;i++){ref var k=ref leib[i];var ab=q-k.p;float f=Clamp01(Vector3.Dot(ab,k.d)*k.l);float hier=k.rad+f*k.r2-(ab-k.d*f).magnitude;if(hier>am){am=hier;welche=i;}}if(am>.003f)n++;if(am>t){t=am;tierWo=teil+" Punkt "+(nr-1)+" Kapsel "+welche;}}
   foreach(var b in bahnen)if(b.aktiv){teil="Bahn "+Array.IndexOf(bahnen,b);nr=0;foreach(var q in b.p)Miss(q);}
   foreach(var b in person.abdeckung.bahnen)if(b.Aktiv&&b.stelle>1){teil="Seide "+b.stelle;nr=0;foreach(var q in b.Punkte)Miss(q);}
   punkte=n;tief=t;return leibZahl;
 }
 // seite: -1 links, 0 Mitte, 1 rechts. Was unter die Achse des Leibs geraten ist, kommt nicht am Bauch heraus:
 // die Mitte steigt über den Rücken, die Seiten gleiten auf die Flanken.
 // Waten: Wasserspiegel als Welthöhe und Strömung in m/s. Unter -900 gilt der Wasserstand des Orts (Wetter).
 public float wasserHoehe=-1000;public Vector3 strom;
 // Waten: Zug der Strömung je s, Auftrieb unter Wasser in m/s², Mehrgewicht über Wasser, Anteil des Wassers, den sie beim Gehen mitzieht.
 internal static float stromzug=1.6f,auftrieb=4.5f,nasslast=2.5f,mitzug=.55f;
 internal Vector3 Gang=>gang;
 Vector3 gang; // eigene Geschwindigkeit im Figurenraum, m/s
 // Das Fell ragt an der Kruppe bis 3 cm aus den Kapseln.
 internal static float tierluft=.034f;
 internal static bool tierFrei; // Probeschalter: ohne Auflage, wie vor O90
 internal bool Tier(ref Vector3 q,float seite,float luft){
   bool an=false;if(tierFrei)return false;
   for(int i=0;i<leibZahl;i++){
     ref var k=ref leib[i];var ab=q-k.p;float f=Clamp01(Vector3.Dot(ab,k.d)*k.l),v=k.rad+f*k.r2+luft;ab-=k.d*f;
     if(ab.sqrMagnitude>=v*v)continue;
     if(ab.y<0){
       float c=Abs(seite);var quer=new Vector3(ab.x,0,ab.z);
       // Weit außen an der Flanke genügt der kurze Weg nach außen.
       if(quer.magnitude<v*.6f)quer=new Vector3(seite,0,0)*v;
       var ziel=(quer.normalized*c+Vector3.up*(1-c)).normalized;
       float dot=Vector3.Dot(ab,ziel);q+=ziel*(-dot+Sqrt(Max(0,dot*dot+v*v-ab.sqrMagnitude)));
     }else q+=ab.sqrMagnitude<1e-8f?Vector3.up*v:ab*(v/ab.magnitude-1);
     an=true;
   }
   return an;
 }
 // Querachse der Hüfte in der Ebene, ohne ihre Neigung.
 Vector3 Quer(){var q=r.drehung[r.mass.nr["pelvis"]]*Vector3.right;q.y=0;return q.sqrMagnitude<.04f?Vector3.right:q.normalized;}
 public float lastWind;
 // Dynamic forward envelope in the character frame. Capsules alone miss
 // the sides of the raised knee and cannot follow a compressed quadriceps.
 const int Spalten=81,Reihen=116;
 const float Zellen=80;
 readonly float[] vorne=new float[Spalten*Reihen];
 void Knieprofil(){
   var a=person.strick.atlas;
   for(int i=0;i<vorne.Length;i++)vorne[i]=-2;
   for(int k=0;k<a.ort.Length;k++){
     if(a.rest[k].y>1.085f||a.rest[k].y<.059f)continue;
     var p=a.ort[k];
     int x=(int)(p.x*Zellen+40.5f),y=(int)(p.y*Zellen+5.5f);
     if(x<=0||x>=Spalten-1||y<=0||y>=Reihen-1)continue;
     int idx=x+Spalten*y;
     if(vorne[idx]<p.z)vorne[idx]=p.z;
   }
 }
 float Vorne(Vector3 a){
   float px=a.x*Zellen+40,py=a.y*Zellen+5;
   int x=FloorToInt(px),y=FloorToInt(py);
   if(x<2||x>=Spalten-3||y<2||y>=Reihen-3)return -2;
   float z=-2;
   for(int j=y-1;j<=y+2;j++){
     int idx=x+Spalten*j;
     float k=py-j;
     for(int i=-1;i<=2;i++){
       float l=px-(x+i);
       z=Max(z,vorne[idx+i]+.011f-.00208f*(k*k+l*l));
     }
   }
   return z;
 }
 internal struct Kapsel {
   public Vector3 p,d;
   public float l,rad,r2;
   public Kapsel(Vector3 a,Vector3 b,float ra,float rb){
     p=a;d=b-a;l=1/Max(.000001f,d.sqrMagnitude);rad=ra;r2=rb-ra;
   }
   public void Kontakt(ref Vector3 q){
     float dx=q.x-p.x,dy=q.y-p.y,dz=q.z-p.z;
     float f=Clamp01((dx*d.x+dy*d.y+dz*d.z)*l);
     dy-=d.y*f;float v=rad+f*r2;if(dy<-v||dy>v)return;
     dx-=d.x*f;dz-=d.z*f;
     float l2=dx*dx+dy*dy+dz*dz;
     if(l2>=v*v||l2<1e-12f)return;
     float a=v/Sqrt(l2)-1;
     q.x+=dx*a;q.y+=dy*a;q.z+=dz*a;
   }
 }
 internal readonly BeinKontakt kontakt;
 internal readonly Rumpfkontakt rumpf;
 readonly Kapsel[] kapseln=new Kapsel[24];
 int anzahl;
 public void Abstand(ref Vector3 q){
    q.y-=r.hoehe;
    for(int k=0;k<anzahl;k++)kapseln[k].Kontakt(ref q);
    q.y+=r.hoehe;
 }
 void Huellen(){
   anzahl=0;
   Vector3 Punkt(string key,Vector3 delta){
    int j=r.mass.nr[key];return r.stelle[j]+r.drehung[j]*delta;
   }
   void Paar(string a,string b,float radius,float ende,Vector3 p=default,Vector3 q=default){
    kapseln[anzahl++]=new Kapsel(Punkt(a,p),Punkt(b,q),radius,ende);
   }
   for(int i=0;i<2;i++){
    string s=i==0?"_l":"_r";float sign=i==0?-1:1;
    Paar("thigh"+s,"calf"+s,.113f,.069f,new Vector3(0,-.045f,.021f),Vector3.up*.016f);
    Paar("pelvis","thigh"+s,.123f,.109f,new Vector3(.082f*sign,-.036f,-.034f),new Vector3(.013f*sign,-.087f,-.016f));
    Paar("calf"+s,"foot"+s,.069f,.041f,new Vector3(0,-.009f,-.012f));
    Paar("foot"+s,"ball"+s,.057f,.061f,new Vector3(0,-.027f,-.013f),new Vector3(0,.019f,.027f));
    Paar("upperarm"+s,"lowerarm"+s,.065f,.048f,Vector3.down*.026f);
    Paar("lowerarm"+s,"hand"+s,.049f,.033f);
    Paar("hand"+s,"middle_02"+s,.037f,.032f);
   }
   Paar("pelvis","spine_01",.137f,.119f,new Vector3(0,-.056f,.007f),new Vector3(0,.041f,.035f));
   Paar("spine_01","spine_03",.142f,.154f,new Vector3(0,.028f,.031f),new Vector3(0,.067f,.016f));
   for(int j=-1;j<=1;j+=2)Paar("spine_03","spine_03",.098f,.08f,new Vector3(j*.084f,.086f,.132f),new Vector3(j*.089f,.153f,.119f));
   Paar("spine_03","spine_03",.096f,.096f,new Vector3(-.092f,.166f,.019f),new Vector3(.092f,.166f,.019f));
   Paar("neck_01","head",.069f,.107f,new Vector3(0,-.013f,.02f),new Vector3(0,.042f,.037f));
 }
 public sealed class Bahn:IDisposable {
  public readonly int nx,ny,w,vorzeichen,lage,nr;
  public readonly string name;
  public readonly bool arm,front;
  public readonly Mesh mesh;
  public readonly MeshRenderer ausgabe;
  readonly Schnittmuster.Naht rand,haken;
  readonly Gewebe stoff;
  public readonly Vector3[] p,alt,ruhe;
  readonly float[] masse,inv,feucht,frost,eintauch,nassStoff,saug;
  readonly Vector3[] pins,von,hands,letzte;
  readonly Vector3[] fein;
  readonly Vector2[] uv;
  readonly int sx,sy,b,h;
  public float trocken,gewicht;
  public float riss,entzuendet,verbrannt,senkung,mued;
  public int spalte=-1,anfang;
  public bool gefangen,ab,aussen;
  public bool Vorhanden(int i)=>!Frei(i%w,i/w);
  public Vector3 hakt;
  public int gehalten;
  public int feuerX,feuerY;
  public bool aktiv;
  internal struct Bindung{
   public int i,j;
   public float laenge,elastisch,sum;
  }
  readonly Bindung[] band;
  readonly List<int> flaeche;
  int stand=-1,linie=-1;
  bool sichtbar;
  public Bahn(Gewebe g,int nummer,string key,int sign,int zeilen,int schicht){
   stoff=g;nr=nummer;name=key;
   vorzeichen=sign;lage=schicht;front=lage==1;arm=lage==3;
   rand=g.muster[key];haken=arm?g.muster["drape"+key[key.Length-1]]:null;
   w=rand.p.Length/3;nx=w-1;ny=zeilen;
   pins=new Vector3[w];von=new Vector3[w];hands=new Vector3[3];letzte=new Vector3[3];
   int n=w*(ny+1);
   p=new Vector3[n];alt=new Vector3[n];ruhe=new Vector3[n];
   inv=new float[n];masse=new float[n];feucht=new float[n];frost=new float[n];eintauch=new float[n];saug=new float[n];nassStoff=new float[n];
   var paar=new List<Bindung>(n*6);
   void Verknuepfe(int i,int j,float alpha){
    if(j<w&&i<w)return;
    float l=Vector3.Distance(ruhe[i],ruhe[j]);
    if(arm&&i<7*w){
      float f=1-SmoothStep(0,1,(i/w-1)/6f);
      if(i-j==1)l=Max(l,.0108f*f);else if(i-j==w)l*=1+.093f*f;
    }
    paar.Add(new Bindung{i=i,j=j,laenge=l,elastisch=alpha});
   }
   float warp=arm?3.7e-7f:front?1.3e-7f:2.1e-7f;
   float weft=arm?9.1e-7f:front?5.7e-7f:6.1e-7f;
   float bias=arm?4.9e-5f:front?9.4e-6f:1.3e-5f;
   float bend=arm?4.9e-4f:front?5.8e-5f:8.9e-5f;
   for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
     float u=(float)i/nx,t=(float)j/ny,a=SmoothStep(0,1,t/.177f);
     var x=Daten.V(rand.p,i*3);
     if(arm){
      float rib=Sin(u*21.6f+1.43f*t-.45f*sign+.69f*Sin(7*u+4.9f*t));
      x.x+=sign*(.022f*a+(.115f-.096f*u)*t+.0252f*t*rib+.019f*Sin(11*u+3.1f*t)*a);
      x.y-=t*(.784f+.469f*u+.061f*Sin(7*u)+.025f*Sin(16.2f*u));
      x.z-=(.042f+.117f*u)*a+(.02f+.141f*u)*t-(.021f*a+.044f*t)*rib-.024f*a*Cos(6.7f*u+3.8f*t);
     }else if(front){
      x.y-=t*(1.106f-.046f*Abs(u-.5f));
      x.x*=1-.624f*SmoothStep(0,1,t/.34f)+.302f*t*t;
      x.z+=.043f*a+.058f*t+(.006f*a+.009f*t)*Sin(u*15.8f-2.7f*t+.94f*Sin(6*t));
     }else{
      float shape=SmoothStep(0,1,t/.121f),rib=Sin(21.3f*u+1.43f*t+.257f*Sin(u*13.8f));
      x.x+=sign*u*(.047f*shape+.347f*t+.062f*t*rib);
      x.y-=t*(1.239f-.079f*u+.031f*Sin(17.5f*u));
      x.z-=(.046f+.035f*u)*shape+t*(.345f-.123f*u)-(.019f*shape+.033f*t)*rib;
     }
     int k=j*w+i;ruhe[k]=x;
     if(i>0)Verknuepfe(k,k-1,weft);
     if(j>0)Verknuepfe(k,k-w,warp);
     if(i>0&&j>0)Verknuepfe(k,k-w-1,bias);
     if(i<nx&&j>0)Verknuepfe(k,k-w+1,bias);
     if(i>1)Verknuepfe(k,k-2,bend*.83f);
     if(j>1)Verknuepfe(k,k-w*2,bend);
   }
   band=paar.ToArray();
   float kg=arm?.063f:front?.188f:.137f;
   void Dreieck(int i,int j,int k){
     float m=Vector3.Cross(ruhe[j]-ruhe[i],ruhe[k]-ruhe[i]).magnitude*kg/6;
     masse[i]+=m;masse[j]+=m;masse[k]+=m;trocken+=3*m;
   }
   for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
    int k=j*w+i;Dreieck(k,k+1,k+w);Dreieck(k+1,k+w+1,k+w);
   }
   var obj=Daten.Gruppe("Bewegter Stoff · "+name,g.person.ort);
   mesh=new Mesh{name="Genähte Bahn "+name};mesh.MarkDynamic();
   obj.AddComponent<MeshFilter>().sharedMesh=mesh;
   ausgabe=obj.AddComponent<MeshRenderer>();ausgabe.sharedMaterial=g.person.stoff[arm?"veils":"train"];
   ausgabe.shadowCastingMode=arm?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
   sx=sy=g.person.studio?3:2;
   b=nx*sx+1;h=ny*sy+1;
   fein=new Vector3[b*h];uv=new Vector2[fein.Length];var textile=new Vector3[fein.Length];
   for(int row=0;row<h;row++)for(int col=0;col<b;col++){
    int k=row*b+col;uv[k]=new Vector2((float)col/(b-1),(float)row/(h-1));
    var rest=ruhe[row/sy*w+col/sx];
    textile[k]=new Vector3(-rest.x,rest.y,rest.z);
   }
   flaeche=new List<int>((b-1)*(h-1)*6);
   mesh.vertices=fein;mesh.uv=uv;mesh.SetUVs(1,textile);
   Oberflaeche();
   Hefte(true);
  }
  public void Hefte(bool start){
   var r=stoff.r;
   if(start)for(int i=0;i<eintauch.Length;i++)eintauch[i]=saug[i]=0;
   for(int i=0;i<w;i++){
    von[i]=pins[i];pins[i]=rand.Ort(i,r)+Vector3.up*r.hoehe;
    if(senkung>0)pins[i]+=new Vector3(vorzeichen*.233f,-1,.16f)*senkung*SmoothStep(0,1,(float)i/nx);
    if(start)von[i]=pins[i];
   }
   if(arm)for(int j=0;j<3;j++){
    letzte[j]=hands[j];hands[j]=haken.Ort(j,r)+Vector3.up*r.hoehe;
    if(start)letzte[j]=hands[j];
   }
   if(!start)return;
   for(int i=0;i<p.Length;i++){
    int col=i%w;
    var q=pins[col]+ruhe[i]-ruhe[col];
    if(arm){
      float f=Exp(-.018f*col*col)*Min(1,i/w/12f);
      q+=f*(hands[0]-pins[0]-ruhe[w*12]+ruhe[0]);
    }
    q.y=Max(stoff.niveau+.005f,q.y);
    p[i]=alt[i]=q;
   }
   if(!gefangen)gehalten=p.Length-1;
  }
  public void Riss(float x,float y){
    spalte=Clamp(RoundToInt(x*nx),1,nx-2);
    anfang=Clamp(RoundToInt(y*ny),2,ny-1);riss=.001f;
  }
  public void Neu(){
    kerben.Clear();spalte=-1;anfang=0;mued=senkung=riss=verbrannt=entzuendet=0;gefangen=aussen=ab=false;stand=-1;
    Hefte(true);Oberflaeche();
  }
  // Nach dem Laden die vorhandenen Kerben und Brandlöcher sofort auf das Netz übertragen.
  internal void Auffrischen(){stand=-1;Oberflaeche();}
  // Choose only an intact, wet edge. An opening in the topology cannot
  // be a source of runoff. Between wet edges favour a local low point.
  public int Rand(int von,int bis){
     if(!aktiv||verbrannt>=1)return -1;
     int id=-1;float tief=float.MaxValue;
     int unten=ny*w;
     for(int j=von;j<bis;j++){
        int i=unten+j;
        while(i-w>=0&&Frei(j,i/w))i-=w;
        if(Frei(j,i/w)||feucht[i]-.91f*frost[i]<.12f||frost[i]>.47f)continue;
        float preis=p[i].y-.019f*feucht[i];
        if(preis<tief){tief=preis;id=i;}
     }
     return id;
  }
  public bool Feucht(int i)=>feucht[i]>.068f&&frost[i]<.34f&&!Frei(i%w,i/w);
  public int Sektor=>front?0:arm?vorzeichen<0?2:9:vorzeichen<0?4:7;
  bool Frei(int x,int y){
    if(verbrannt>=1)return true;
    if(verbrannt<=0)return false;
    float dx=(x-feuerX)/(float)nx,dy=(y-feuerY)/(float)ny;
    float rad=Max(0,verbrannt*1.32f-.011f);
    return dx*dx+dy*dy<rad*rad;
  }
  [Serializable]public struct Rissort {
     public int x,y,ende;
     public Rissort(int x,int y,int ende){this.x=x;this.y=y;this.ende=ende;}
  }
  public readonly List<Rissort> kerben=new List<Rissort>();
  public bool RissHier(float u,float v){
     int x=Clamp(FloorToInt(u*nx),0,nx-1),y=Clamp(FloorToInt(v*ny),0,ny-1);
     if(Spalt(x,y)||Frei(x,y)||verbrannt>=1)return false;
     float ab=Vector3.Distance(ruhe[y*w+x],ruhe[(y+1)*w+x]);
     int n=Clamp(CeilToInt(.052f/Max(.012f,ab)),1,4);
     int von=Clamp(y-(n-1)/2,0,ny-n);
     kerben.Add(new Rissort(x,von,von+n));
     if(spalte<0){spalte=x;anfang=von;riss=0;}
     stand=-1;Oberflaeche();
     return true;
  }
  bool Gespalten(int a,int b,int y){
     if(spalte<0)return false;
     for(int i=Min(a,b);i<Max(a,b);i++)if(Spalt(i,y))return true;
     return false;
  }
  bool Spalt(int x,int y){
     if(spalte<0)return false;
     if(riss>0&&spalte==x&&y>=anfang&&y<anfang+(ny+1-anfang)*riss)return true;
     for(int j=0;j<kerben.Count;j++){
       var k=kerben[j];if(x==k.x&&y>=k.y&&y<k.ende)return true;
     }
     return false;
  }
  void Oberflaeche(){
    int s=(int)(verbrannt*63)*100+FloorToInt(riss*(ny+1-anfang));
    if(s==stand&&linie==spalte)return;
    stand=s;linie=spalte;flaeche.Clear();
    for(int y=0;y<h-1;y++)for(int x=0;x<b-1;x++){
     int i=y*b+x;
     if(Spalt(x/sx,y/sy)||Frei(x/sx,y/sy))continue;
     flaeche.Add(i);flaeche.Add(i+b);flaeche.Add(i+1);
     flaeche.Add(i+1);flaeche.Add(i+b);flaeche.Add(i+b+1);
    }
    mesh.SetTriangles(flaeche,0,false);
  }
  public void Material(float dt){
   var person=stoff.person;
   sichtbar=person.lagen[lage];
   if(sichtbar&&!aktiv)Hefte(true);
   aktiv=sichtbar;ausgabe.enabled=sichtbar&&verbrannt<1;
   if(!sichtbar)return;
   if(verbrannt>=1){aktiv=false;gewicht=0;ab=true;return;}
   var k=person.klima;var wtr=person.wetter;
   if(spalte>=0&&riss>0)riss=Min(1,riss+dt*2.85f);
   // Heat integration is shared with the fitted cloth in Schaden.
   // Detach only when the last load-bearing yarn has failed.
   if(verbrannt>0&&!ab){
      bool halt=false;
      for(int j=0;j<w;j++)if(!Frei(j,0)){halt=true;break;}
      if(arm)for(int j=0;j<3;j++)if(!Frei(j,12))halt=true;
      if(!halt)ab=true;
   }
   gewicht=0;
   float dicke=arm?wtr.Schleier.dicke:wtr.Kleid.dicke;
   for(int i=0;i<p.Length;i++){
    var pos=ruhe[i];
    int sector=Sektor;
    int y=Clamp((int)((pos.y+.038f)*Klima.Hoehe/1.86f),0,Klima.Hoehe-1);
    var teil=k.teile[y*Klima.Breite+sector];
    float wet=feucht[i]=teil.stoff.voll;
    frost[i]=teil.eis;
    float m=masse[i]*dicke*(1+wet*(arm?1.43f:front?.97f:.94f));
    if(!Frei(i%w,i/w))gewicht+=m;
    inv[i]=!ab&&(i<w||arm&&i/w==12&&i%w<=2)?0:Clamp(.000121f/Max(1e-8f,m),.135f,8);
   }
   if(gewicht<1e-8f&&verbrannt>.8f)ab=true;
  }
  public void Bewegen(Quaternion q,Vector3 diff){
   if(!aktiv)return;
   for(int i=0;i<p.Length;i++){
    p[i]=q*p[i]+diff;alt[i]=q*alt[i]+diff;
   }
   if(gefangen&&!aussen)hakt=q*hakt+diff;
   for(int i=0;i<von.Length;i++)von[i]=q*von[i]+diff;
   for(int i=0;i<letzte.Length;i++)letzte[i]=q*letzte[i]+diff;
  }
  // Ein Schritt in vier Teilen: Bewegung und Festigen rechnen auf eigenen Kernen, Boden und Umfeld fragen die Welt und bleiben auf dem Hauptfaden.
  public void Schritt(float dt,float f,float zeit,Vector3 luft,float vorher){Bewegung(dt,f,zeit,luft,vorher);Boden(false);Festigen();Boden(true);}
  float h2,zug;
  internal float[][] Merken(){
    float[] F(Vector3[] v){var a=new float[v.Length*3];for(int i=0;i<v.Length;i++){a[3*i]=v[i].x;a[3*i+1]=v[i].y;a[3*i+2]=v[i].z;}return a;}
    return new[]{F(p),F(alt),(float[])eintauch.Clone(),(float[])saug.Clone()};
  }
  internal void Setzen(float[][] s){
    for(int i=0;i<p.Length;i++){p[i]=new Vector3(s[0][3*i],s[0][3*i+1],s[0][3*i+2]);alt[i]=new Vector3(s[1][3*i],s[1][3*i+1],s[1][3*i+2]);}
    s[2].CopyTo(eintauch,0);s[3].CopyTo(saug,0);
  }
  internal void Bewegung(float dt,float f,float zeit,Vector3 luft,float vorher){
   var person=stoff.person;var r=person.rig;
   h2=dt*dt;
   var mus=arm?person.wetter.Schleier:person.wetter.Kleid;
   zug=1/Max(.2f,mus.spannung);
   float druck=arm?1.77f:front?.62f:.87f;
   float drag=arm?3.11f:front?2.86f:2.17f;
   float wi=Clamp(dt/Max(.0001f,vorher),.25f,2.1f);
   // Stoffpunkte liegen im Figurenraum; Schwerkraft bleibt in der Welt unten,
   // auch wenn sich die Schwimmerin waagrecht dreht.
   float swim=Clamp01(r.schwimmAnteil);
   var down=(r.schwimmAnteil>.01f?stoff.weltQ*Vector3.down:Vector3.down)*(9.81f*h2);
   float flut=person.wetter.wasser;
   bool imWasser=flut>-50f;
   float wasserY=stoff.weltOrt.y+flut*stoff.weltMass;
   if(stoff.wasserHoehe>-900){imWasser=true;wasserY=stoff.wasserHoehe;}
   // Wer steht oder watet: Unter Wasser treibt der Stoff mit der Strömung, darüber hängt er vollgesogen und schwer.
   bool waten=!ohneWaten&&imWasser&&swim<.5f&&wasserY>stoff.weltOrt.y+.02f;float mass=stoff.weltMass;
   var fluss=waten?stoff.weltQ*stoff.strom/Max(.12f,mass):Vector3.zero;
   var aufwaerts=swim>.001f?stoff.weltQ*Vector3.up:Vector3.zero;
   for(int i=0;i<p.Length;i++){
    int c=i%w,j=i/w;
    if(inv[i]<=0){
     eintauch[i]=0;
     alt[i]=p[i];p[i]=j==0?Vector3.LerpUnclamped(von[c],pins[c],f):Vector3.LerpUnclamped(letzte[c],hands[c],f);continue;
    }
    if(gefangen&&i==gehalten){alt[i]=p[i]=hakt;continue;}
    var mid=p[i];
    float k=(float)j/ny,wet=feucht[i],ice=frost[i];
    float unter=0;
    if(imWasser&&swim>.001f){
       float weltHoehe=stoff.weltM.MultiplyPoint3x4(mid).y;
       unter=Clamp01((wasserY-weltHoehe)*3f);
    }
    float treibt=0;
    if(waten){treibt=Clamp01((wasserY-stoff.weltM.MultiplyPoint3x4(mid).y)*14f)*(1-swim);if(treibt>.3f)saug[i]=Min(1,saug[i]+dt*4);}
    // Der Stoff zieht das Wasser ein Stück hoch; an der Luft tropft er langsam ab.
    if(i+w<p.Length&&saug[i]<saug[i+w]*.93f)saug[i]=MoveTowards(saug[i],saug[i+w]*.93f,dt*1.6f);
    if(treibt<=0&&saug[i]>0)saug[i]=Max(0,saug[i]-dt*.012f);
    eintauch[i]=MoveTowards(eintauch[i],swim*unter,dt*(swim*unter>eintauch[i]?5.5f:3.4f));
    // Eintauchen benetzt zügig, beim Auftauchen klingt der Eintauchanteil weich ab.
     float im=eintauch[i],nass=Max(wet,im),schwer=saug[i]*(1-swim);wet=Max(wet,.85f*schwer);
    float hold=mus.reibung*(.067f+.233f*wet)*(mid.y-stoff.niveau<.013f?3.23f:0)*(1-swim);
    float dragStep=wi*Max(0,1-(drag+feucht[i]*3.86f+ice*5.7f+im*(2.8f+3.2f*nass))*dt)*Max(0,1-hold);
    Vector3 vel=Vector3.ClampMagnitude((mid-alt[i])*dragStep,.086f);
    var delta=ruhe[i]-ruhe[c];
    float wind=Sin(zeit*2.763f+mid.y*5.16f+mid.z*3.333f)+.664f*Cos(zeit*1.873f+mid.x*5.53f);
    float air=druk(wet,ice,wind);
    float druk(float v,float e,float b)=>druck*(.515f+.172f*b)*(1-.545f*v)*(1-.86f*e)/Max(.4f,mus.dicke);
    var force=luft*air*(1-.82f*im);
    // Im Wasser kein Auftrieb auf die Oberfläche: der nasse Stoff wird weich
    // gedämpft; in Bauchlage schleppt der Saum aus der Pose und der Nässe
    // weich hinter der Figur her, und der Zug klingt beim Auftauchen ab.
    if(!front&&!arm&&swim>.001f){
       float hoch=Vector3.Dot(delta,aufwaerts);
       if(hoch>0)delta-=aufwaerts*(hoch*swim);
       // Nasser Stoff schleppt weich unter der Oberfläche hinterher; der Zug
       // folgt dem Schwimmanteil und der Nässe und klingt beim Auftauchen ab.
       delta-=aufwaerts*(swim*k*(.058f+.17f*nass));
    }
    if(!ab&&!gefangen){
     var dest=pins[c]+delta;
     if(!front&&!arm){dest.z-=.054f*k*(1-swim);dest.x+=.025f*k*vorzeichen*(1-swim);}
     if(arm){
       float wt=Min(1,j/12f)*Exp(-.014f*c*c);
       dest+=wt*(hands[0]-pins[0]-ruhe[w*12]+ruhe[0]);
     }
     float zugpunkt=(front?14.1f:arm?9.37f:9.89f)*(1-.57f*wet)*(1-.64f*Max(im,.70f*swim));
     force+=(dest-mid)*zugpunkt;
     if(arm&&j<7)force.x+=vorzeichen*4.6f*(1-j/7f)*(1-.5f*im);
     if(front)force.z+=1.09f*(1-wet)*(1-.55f*im);
     else if(!arm)force.z-=2.2f*(1-wet)*(1-swim);
    }
    if(schwer>0){
     // Nasse Bahn: kaum Wind, wenig Rückstellung, spürbar mehr Zug nach unten.
     // Gebremst wird gegen das mitgezogene Wasser, nicht gegen die ruhende Welt; sonst steht die Schleppe beim Waten waagrecht weg.
     force*=1-.72f*schwer*(1-treibt);var mit=stoff.gang*(mitzug*schwer*dt);vel+=mit*Clamp01((drag+feucht[i]*3.86f)*dt);
     if(treibt>0){force*=1-.85f*treibt;vel=Vector3.Lerp(vel,fluss*dt+mit,Clamp01(stromzug*dt*treibt));
      force.y+=treibt*auftrieb;}
    }
    alt[i]=mid;p[i]=mid+vel+down*((1-.70f*im)*(1+nasslast*schwer*(1-treibt)))+force*h2;
   }
   for(int i=0;i<nassStoff.Length;i++)nassStoff[i]=Max(feucht[i],.82f*Max(eintauch[i],saug[i]));
   Dehnung(0);Dehnung(1);Kontakt(false);
  }
  internal void Festigen(){Dehnung(2);Kontakt(true);}
  void Dehnung(int pass){
    bool back=pass==1;
    if(StoffKern.an&&spalte<0&&verbrannt<=0)StoffKern.Dehnen(band,p,inv,nassStoff,frost,h2,zug,pass);
    else for(int k=0;k<band.Length;k++){
     ref var e=ref band[back?band.Length-1-k:k];
     int l=e.i,m=e.j;
     if(Gespalten(l%w,m%w,Max(l/w,m/w)))continue;
     if(verbrannt>0&&(Frei(l%w,l/w)||Frei(m%w,m/w)))continue;
     ref var a=ref p[l];ref var b=ref p[m];
     float dx=a.x-b.x,dy=a.y-b.y,dz=a.z-b.z;
     float len=Sqrt(dx*dx+dy*dy+dz*dz);
     if(len<.000001f)continue;
     float alpha=e.elastisch*zug*(1+.676f*nassStoff[l])/(h2*(1+frost[l]*17.24f));
     float w0=inv[l],w1=inv[m];
     if(pass==0)e.sum=0;
     float s=(e.laenge-len-alpha*e.sum)/(w0+w1+alpha);
     e.sum+=s;float u=s*w0/len,v=s*w1/len;
     a.x+=dx*u;a.y+=dy*u;a.z+=dz*u;b.x-=dx*v;b.y-=dy*v;b.z-=dz*v;
    }
  }
  internal void Boden(bool letzter){
   var g=stoff;float reibung=arm?g.person.wetter.Schleier.reibung:g.person.wetter.Kleid.reibung;
   if(g.r.schwimmAnteil<=.5f)for(int i=0;i<p.Length;i++){ // Beim Schwimmen ist die Bodenebene nicht mehr die lokale Y-Ebene.
    if(inv[i]==0)continue;
    ref var a=ref p[i];
    float ground=g.niveau+.003f;
    if(a.y<ground+.26f&&g.boden!=null)ground+=g.boden(a);
    if(a.y<ground){
      a.y=ground;
      if(letzter){
       var q=alt[i];q.y=ground;alt[i]=Vector3.Lerp(q,a,reibung*(.236f+.419f*feucht[i]));
      }
    }
   }
   if(letzter)stoff.umfeld?.Kollision(this,inv);
   if(gefangen&&aussen&&Vorhanden(gehalten)){
      if((hakt-p[gehalten]).sqrMagnitude>.0676f)gefangen=false;
      else p[gehalten]=alt[gehalten]=hakt;
   }
  }
  float Spiel(int i)=>.025f+.115f*(i/w)/ny;
  // Wie tief steckt der gezeichnete Stoff im Leib, in Metern (Probe)? Die obersten Reihen sind angenäht und zählen nicht.
  internal float Steckt(){
   float tief=0;if(!aktiv)return 0;
   for(int j=b*sy*3;j<fein.Length;j++){var q=fein[j];stoff.kontakt.Beruehre(ref q,0);tief=Max(tief,(q-fein[j]).magnitude);q=fein[j];if(stoff.rumpf.Beruehre(ref q,0,.05f))tief=Max(tief,(q-fein[j]).magnitude);}
   return tief;
  }
  // Größter seitlicher Ausschlag gegen den Zuschnitt in Metern (Probe).
  internal float Ausschlag(){
   var quer=stoff.Quer();var h=stoff.r.Lokal("pelvis");float weit=0;
   for(int i=w;i<p.Length;i++)weit=Max(weit,Abs((p[i].x-h.x)*quer.x+(p[i].z-h.z)*quer.z-ruhe[i].x));
   return weit;
  }
  public void Kontakt(bool letzter){
   var g=stoff;
   float hoehe=g.r.hoehe;
   int count=g.anzahl;
   if(StoffKern.an){
     var info=new StoffKern.Huelleninfo{
       nx=nx,ny=ny,kind=ab||arm?0:front?1:2,height=hoehe,hip=g.r.Lokal("pelvis").z,
       kl=g.r.Lokal("calf_l").z,kr=g.r.Lokal("calf_r").z,fl=g.r.Lokal("foot_l").z,fr=g.r.Lokal("foot_r").z
     };
     StoffKern.Huellen(info,count,g.kapseln,p,inv);
   }else for(int i=0;i<p.Length;i++){
    if(inv[i]==0)continue;
    ref var a=ref p[i];
    a.y-=hoehe;
    if(!ab&&i>=w){
     if(front&&a.y>.087f){
       // The centre fold always stays on the forward side of the knees.
       var center=stoff.r.Lokal("pelvis");
       float t=(float)(i/w)/ny;
       float min=Max(.079f,.131f-.069f*t);
       float left=Lerp(stoff.r.Lokal("calf_l").z,stoff.r.Lokal("foot_l").z,Clamp01((t-.532f)*2.1f));
       float right=Lerp(stoff.r.Lokal("calf_r").z,stoff.r.Lokal("foot_r").z,Clamp01((t-.532f)*2.1f));
       a.z=Max(a.z,Lerp(center.z,Max(left,right),Clamp01(t*1.892f))+min);
     }else if(!front&&!arm&&i%w<nx*.531f&&a.y>.12f){
       float back=Min(stoff.r.Lokal("pelvis").z,Min(stoff.r.Lokal("calf_l").z,stoff.r.Lokal("calf_r").z));
       float trocken=1f-Clamp01(stoff.r.schwimmAnteil);
       a.z=Lerp(a.z,Min(a.z,back-.126f+.035f*(i%w)/nx),trocken);
     }
    }
    for(int j=0;j<count;j++)g.kapseln[j].Kontakt(ref a);
    a.y+=hoehe;
   }
   if(letzter&&g.person.studio)for(int i=0;i<p.Length;i++){
    if(inv[i]==0)continue;
    ref var a=ref p[i];
    if(a.y>.638f&&a.y<1.255f){
     Vector3 world=g.person.ort.TransformPoint(a);
     g.person.auflage.Gleiten(ref world);
     a=g.person.ort.InverseTransformPoint(world);
    }
   }
   if(!front&&letzter)g.kontakt.Beruehre(0,p,.0135f,inv);
   // Rumpf, Hüfte und Arme: die Kapseln oben sind dort nur eine grobe Hülle.
   if(letzter&&!ab&&!front)for(int i=w;i<p.Length;i++){
    if(inv[i]==0)continue;
    var a=p[i];
    if(!g.rumpf.Beruehre(ref a,.0105f*Min(1,(i/w)/3f),.014f))continue;
    // Der Hub ist Lagekorrektur, kein Schwung: die alte Lage zum größten Teil mitnehmen.
    alt[i]+=(a-p[i])*.8f;p[i]=a;
   }
   bool halten=front&&!ab&&!frontFrei&&g.r.schwimmAnteil<.5f;var quer=halten?g.Quer():default;var huefte=halten?g.r.Lokal("pelvis"):default;
   bool schleppe=!front&&!arm&&!ab&&!schleppeFrei&&g.leibZahl==0&&g.r.schwimmAnteil<.01f&&g.strom==default;if(schleppe){quer=g.Quer();huefte=g.r.Lokal("pelvis");}
   for(int i=0;i<p.Length;i++){
    if(inv[i]==0)continue;
    ref var a=ref p[i];
    if(schleppe&&i>=w){
      float d=((a.x-huefte.x)*quer.x+(a.z-huefte.z)*quer.z-ruhe[i].x)*vorzeichen,fehlt=-(.03f+.10f*(i/w)/ny)-d;
      if(fehlt>0){fehlt*=.35f*vorzeichen;a.x+=fehlt*quer.x;a.z+=fehlt*quer.z;alt[i].x+=fehlt*quer.x;alt[i].z+=fehlt*quer.z;}
    }
    if(halten&&i>=w){
      float d=(a.x-huefte.x)*quer.x+(a.z-huefte.z)*quer.z-ruhe[i].x,spiel=Spiel(i),zuviel=d-Clamp(d,-spiel,spiel);
      if(zuviel!=0){
        a.x-=zuviel*quer.x;a.z-=zuviel*quer.z;
        // Am Anschlag endet der Schwung zur Seite, sonst schlüge die Bahn zurück.
        float rest=(a.x-alt[i].x)*quer.x+(a.z-alt[i].z)*quer.z;alt[i].x+=rest*quer.x;alt[i].z+=rest*quer.z;
      }
    }
    if(front&&!ab&&g.mitte>0&&i>=w){
      float weg=(g.r.Lokal("pelvis").x+ruhe[i].x-a.x)*g.mitte*(letzter?.6f:.3f)*Min(1,(i/w)*.25f);
      a.x+=weg;alt[i].x+=weg;
      // Vorgebeugt hinge sie sonst frei vor dem Schoß: am Körper anliegen lassen.
      float an=g.Vorne(a);if(an>-1&&a.z>an+.012f){weg=(an+.012f-a.z)*g.mitte*(letzter?.6f:.3f)*Min(1,(i/w)*.25f);a.z+=weg;alt[i].z+=weg;}
    }
    if(front&&!ab&&a.y>.046f)a.z=Max(a.z,g.Vorne(a));
    if(g.leibZahl>0&&i>=w){
      var vor=a;float seite=arm?Sign(a.x):front?Clamp(ruhe[i].x*7,-1,1):Sign(ruhe[i].x)*Clamp01((i%w)/(float)nx*1.4f);
      // Aufliegender Stoff rutscht kaum: den Hub fast ganz in die alte Lage übernehmen.
      if(g.Tier(ref a,seite,tierluft)){alt[i]+=a-vor;alt[i]=Vector3.Lerp(alt[i],a,.35f);}
    }
   }
  }
  public void Naht(Bahn l){
    if(!aktiv||!l.aktiv||ab||l.ab)return;
    for(int j=1;j<=ny;j++){
      int i=j*w;var a=(p[i]+l.p[i])*.5f;
      if(Frei(0,j)||l.Frei(0,j))continue;
      // Im Sattel liegen die Hälften links und rechts auf, ihre Mitte läge im Rücken des Tiers.
      if(stoff.leibZahl>0){var vor=a;if(stoff.Tier(ref a,0,tierluft)){alt[i]+=a-vor;l.alt[i]+=a-vor;}}
      p[i]=l.p[i]=a;
    }
  }
  static Vector3 Kurve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t){
    float t2=t*t;float l=-.5f*t+t2-.5f*t2*t,u=1-2.5f*t2+1.5f*t2*t,v=.5f*t+2*t2-1.5f*t2*t,m=-.5f*t2+.5f*t2*t;
    return new Vector3(a.x*l+b.x*u+c.x*v+d.x*m,a.y*l+b.y*u+c.y*v+d.y*m,a.z*l+b.z*u+c.z*v+d.z*m);
  }
  public void Zeichne(){Feinform();Auftragen();}
  internal void Auftragen(){
   if(!aktiv||verbrannt>=1)return;
   Oberflaeche();mesh.vertices=fein;mesh.RecalculateNormals();mesh.RecalculateBounds();
  }
  internal void Feinform(){
   if(!aktiv||verbrannt>=1)return;
   for(int y=0;y<=ny;y++){
    int a=y*w,d=y*sy*b;
    for(int x=0;x<nx;x++){
      int k=a+x;
      Vector3 l=p[a+Max(0,x-1)],q=p[a+Min(nx,x+2)];
      if(Spalt(x+1,y))q=p[k+1];
      if(Spalt(x-1,y))l=p[k];
      for(int j=0;j<sx;j++)fein[d+x*sx+j]=Kurve(l,p[k],p[k+1],q,j/(float)sx);
    }
    fein[d+b-1]=p[a+nx];
   }
   for(int y=0;y<ny;y++){
    int prev=Max(y-1,0)*b*sy,a=y*b*sy,q=a+b*sy,last=Min(y+2,ny)*b*sy;
    for(int j=1;j<sy;j++){
     int k=a+j*b;float t=j/(float)sy;
     for(int x=0;x<b;x++){
       var p=Kurve(fein[prev+x],fein[a+x],fein[q+x],fein[last+x],t);
       p.y=Max(stoff.niveau+.001f,p.y);fein[k+x]=p;
     }
    }
   }
   if(front&&!ab)for(int j=b*sy;j<fein.Length;j++)if(fein[j].y>.046f)fein[j].z=Max(fein[j].z,stoff.Vorne(fein[j])-.0017f);
   if(!front)stoff.kontakt.Beruehre(b*sy,fein,.0102f);
   if(!front&&!ab)for(int j=b*sy;j<fein.Length;j++)stoff.rumpf.Beruehre(ref fein[j],.0062f*Min(1,(j/b)/(3f*sy)),.02f);
  }
  public void Dispose(){Daten.Entferne(mesh);if(ausgabe)Daten.Entferne(ausgabe.gameObject);}
 }
 public Gewebe(Spielerin h){
  person=h;r=h.rig;kontakt=new BeinKontakt(h.strick.atlas);rumpf=new Rumpfkontakt(h);muster=Schnittmuster.Laden(person.id);
  bahnen=new[]{
    new Bahn(this,0,"front",0,22,1),new Bahn(this,1,"trainr",1,26,2),new Bahn(this,2,"trainl",-1,26,2),
    new Bahn(this,3,"sleever",1,23,3),new Bahn(this,4,"sleevel",-1,23,3)};
  foreach(var q in person.teile)if(Frei(q.name))q.enabled=false;
 }
 public static bool Frei(string n)=>n=="Frontschal"||n.StartsWith("Schleppe.")||n.StartsWith("Schleier.");
 readonly double[] zeiten=new double[6];long startZeit;int schritte;
 static readonly string[] stoffposten={"G Huellen und Hautkontakt lesen","G Heften und Material","G Bewegung und Dehnung","G Boden und Umfeld","G Naht","G Feinform und Netz"};long figurzeit;
 internal void Messung(int i){
    if(Figurzeit.An){if(i>0)Figurzeit.Bis(stoffposten[i-1],figurzeit);figurzeit=Figurzeit.Los();}
    if(!Gestrick.Spur)return;
    long zeit=System.Diagnostics.Stopwatch.GetTimestamp();
    if(i>0)zeiten[i-1]+=(zeit-startZeit)*1000.0/System.Diagnostics.Stopwatch.Frequency;
    startZeit=zeit;
    if(i==6&&++schritte%24==0){
      Ablauf.Log("Bahnzeit ms · "+string.Join(" / ",Array.ConvertAll(zeiten,x=>(x/24).ToString("F2"))));
      Array.Clear(zeiten,0,zeiten.Length);
    }
 }
 public void Versetzen(){beginnt=false;uhr=0;}
 public void Reset(){beginnt=false;zeit=0;foreach(var b in bahnen)b.Neu();}
 float schritt=1/108f;
 // Weltlage der Figur für diesen Zug, damit die Bahnen abseits des Hauptfadens keinen Transform fragen.
 internal Matrix4x4 weltM;internal Quaternion weltQ;internal Vector3 weltOrt;internal float weltMass;
 int teil;float jetztF;Vector3 jetztLuft;Action<int> bewegen,festigen,feinform,huelle;
 void Verteile(Action<int> a){
   // Im Studio fragt der Kontakt die Requisiten; das geht nur nacheinander auf dem Hauptfaden.
   if(person.studio)for(int i=0;i<teil;i++)a(i);else Mehrkern.Jeder(teil,a);
 }
 public void Tick(float dt){
   var root=person.ort;
   var inv=Quaternion.Inverse(root.rotation);
   float delta=(root.position-vorher).sqrMagnitude;
   bool init=!beginnt||delta>Max(.21f,dt*dt*365)||dt>.183f;
   bool neu=false;
   foreach(var panel in bahnen)if(person.lagen[panel.lage]&&panel.verbrannt<1&&!panel.aktiv){neu=true;break;}
   var deck=person.abdeckung;
   if(dt<=0&&!init&&!neu)return;
   Messung(0);weltM=root.localToWorldMatrix;weltQ=inv;weltOrt=root.position;weltMass=root.lossyScale.y;
   Huellen();Tierform();
   bool beruehrt=person.lagen[1]||person.lagen[2]||person.lagen[3]||deck.Noetig;if(beruehrt)rumpf.Lage();else rumpf.Leeren();
   huelle??=i=>{if(i==0){if(person.lagen[1])Knieprofil();}else if(i==1)kontakt.Tick();else rumpf.Tick();};
   Mehrkern.Jeder(beruehrt?3:1,huelle);masse=0;Messung(1);
   Quaternion q=inv*drehe;Vector3 v=inv*(vorher-root.position)/Max(.12f,root.lossyScale.x);
   gang=init||dt<.001f?Vector3.zero:Vector3.Lerp(gang,Vector3.ClampMagnitude(v/-dt,8),Min(1,dt*12));
   foreach(var panel in bahnen){
     bool lagAn=panel.aktiv;
     panel.Material(dt);if(!panel.aktiv)continue;
     masse+=panel.gewicht;
     if(lagAn)panel.Hefte(init);
     if(!init&&lagAn&&(delta>.000001f||Abs(q.w)<.999999f))panel.Bewegen(q,v);
     if(!init&&!lagAn){
        // Einschwingen in der aktuellen Pose ohne andere Stoffe oder die Spieluhr vorzustellen.
        for(int i=0;i<12;i++)panel.Schritt(1/96f,1,zeit,Vector3.zero,1/96f);
        panel.Zeichne();
     }
   }
   if(deck.Noetig){if(!init&&(delta>.000001f||Abs(q.w)<.999999f))deck.Bewegen(q,v);deck.Hefte(init);}
   Messung(2);vorher=root.position;drehe=root.rotation;beginnt=true;
   uhr+=Max(0,dt);
   const float fest=1/96f;
   int n=init?19:Min(10,FloorToInt(uhr/fest));
   if(init)uhr=0;else uhr-=n*fest;
   if(n==0)return;
   float speed=Min(16,person.wetter.wind);
   float gust=.84f+.173f*Sin(zeit*1.79f)+.09f*Sin(zeit*3.72f);
   var wind=inv*new Vector3(.291f*speed*speed*gust,0,.097f*speed*speed*gust);
   for(int j=1;j<=n;j++){
     float f=init?1:(float)j/n;zeit+=fest;
     jetztF=f;jetztLuft=wind;int seide=deck.Noetig?deck.Zahl:0;teil=bahnen.Length+seide;
     bewegen??=i=>{
       if(i<bahnen.Length){if(bahnen[i].aktiv)bahnen[i].Bewegung(fest,jetztF,zeit,jetztLuft,schritt);}
       else person.abdeckung.Schritt(i-bahnen.Length,this,fest,jetztF,zeit,jetztLuft);
     };
     festigen??=i=>{if(bahnen[i].aktiv)bahnen[i].Festigen();};
     Verteile(bewegen);Messung(3);foreach(var panel in bahnen)if(panel.aktiv)panel.Boden(false);
     teil=bahnen.Length;Messung(4);Verteile(festigen);Messung(3);foreach(var panel in bahnen)if(panel.aktiv)panel.Boden(true);Messung(4);
     schritt=fest;bahnen[1].Naht(bahnen[2]);
   }
   Messung(5);teil=bahnen.Length+(deck.Noetig?deck.Zahl:0);
   feinform??=i=>{if(i<bahnen.Length)bahnen[i].Feinform();else person.abdeckung.Feinform(i-bahnen.Length,this);};
   Verteile(feinform);foreach(var panel in bahnen)panel.Auftragen();if(deck.Noetig)deck.Auftragen();Messung(6);
 }
 // Rechnet dieselben Schritte nacheinander und verteilt und nennt die größte Abweichung in Metern (Probe). Der Stand davor kommt zurück.
 internal float Gleichprobe(int schritte){
   float ab=0;var vor=Array.ConvertAll(bahnen,b=>b.Merken());var nach=new List<float[][]>();bool war=Mehrkern.aus;
   for(int lauf=0;lauf<2;lauf++){
     Mehrkern.aus=lauf==0;for(int i=0;i<bahnen.Length;i++)bahnen[i].Setzen(vor[i]);
     for(int j=0;j<schritte;j++){
       Mehrkern.Jeder(bahnen.Length,i=>{if(bahnen[i].aktiv)bahnen[i].Bewegung(1/96f,1,zeit+j/96f,Vector3.right,1/96f);});foreach(var b in bahnen)if(b.aktiv)b.Boden(false);
       Mehrkern.Jeder(bahnen.Length,i=>{if(bahnen[i].aktiv)bahnen[i].Festigen();});foreach(var b in bahnen)if(b.aktiv)b.Boden(true);bahnen[1].Naht(bahnen[2]);
     }
     var stand=Array.ConvertAll(bahnen,b=>b.Merken());
     if(lauf==0)nach.AddRange(stand);else for(int i=0;i<bahnen.Length;i++)for(int k=0;k<stand[i].Length;k++)for(int m=0;m<stand[i][k].Length;m++)ab=Max(ab,Abs(stand[i][k][m]-nach[i][k][m]));
   }
   for(int i=0;i<bahnen.Length;i++)bahnen[i].Setzen(vor[i]);Mehrkern.aus=war;return ab;
 }
 public void Dispose(){foreach(var b in bahnen)b.Dispose();}
}
}
