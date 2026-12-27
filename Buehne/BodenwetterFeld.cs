using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// A cell is 1.0 m square. All stores are millimetres of liquid-water
// equivalent. One millimetre in one cell is 1 litre (Flaeche). Weather rates
// are game-time rates. Heat, cold and rain never bypass the local budget.
internal sealed partial class BodenwetterFeld {
 // The map covers east [-208,208] and north [-176,240] with sample
 // centres on every metre. Positive Unity z is north.
 internal const int N=417,Anzahl=N*N;
 internal const float X=-208,Z=-176,D=1f,Takt=.25f;
 internal const double Flaeche=D*D;
 // The slope and relief constants below were tuned for 0.5 m samples.
 const float Nachbar=.5f/D;
 internal const float Satt=1.14f,MaxSchnee=24,MaxNass=400,AltNass=19,MaxEis=12;
 internal struct Depot {
    internal float schnee,nass,eis;
 }
 struct Hangzelle {
    internal float hoehe,offen,haft,eben,feuer,fall;
 }
 internal struct Wetter {
    internal float regen,schnee,luft,wind,sonne;
    public Wetter(float regen,float schnee,float temperatur,float wind,float sonne){
       this.regen=Clamp01(regen);this.schnee=Clamp01(schnee);luft=temperatur;
       this.wind=Clamp(wind,0,35);this.sonne=Clamp01(sonne);
    }
    internal void Hinzu(Wetter a,float d){
       regen+=a.regen*d;schnee+=a.schnee*d;luft+=a.luft*d;wind+=a.wind*d;sonne+=a.sonne*d;
    }
 }
 readonly Hangzelle[] hang=new Hangzelle[Anzahl];
 float[] brand=new float[Anzahl],waermePuffer=new float[Anzahl];
 internal Depot[] Bestand {get; private set;}=new Depot[Anzahl];
 Depot[] neu=new Depot[Anzahl];
 readonly Color32[] bild=new Color32[Anzahl];
 internal readonly Color32[] Karte=new Color32[2*Anzahl];
 Wetter klima,mittel;
 Task arbeit;
 float phase;
 bool begonnen,aktiv,brennend;
 float schneeMax,nassMax,seeMax;
 int seeStelle,schneeStelle;
 double zugang,abgang;
 internal float Phase=>phase/Takt;
 internal float Schneedecke {get;private set;}
 internal float Feuchte {get;private set;}
 internal float Wasser {get;private set;}
 internal Vector3 Pfuetze {get;private set;}
 internal Vector3 Schneeort {get;private set;}
 internal double Eintrag {get;private set;}
 internal double Abtrag {get;private set;}
 internal double Vorrat {
    get {
       double menge=0;
       foreach(var b in Bestand)menge+=(double)b.schnee+b.nass+b.eis;
       return Flaeche*menge;
    }
 }
 // The central camp is perfectly planar. Add small fixed undulations only
 // to the hydraulic head, never to the colliders or the placement of feet.
 static float Korn(int x,int z){
    unchecked{
       uint h=(uint)x*2654435761u+(uint)z*2246822519u+1203917u;
       h=(h^(h>>16))*2246822519u;h=(h^(h>>13))*3266489917u;
       return ((h^(h>>16))&65535u)*(1f/65535f)-.5f;
    }
 }
 static float Rau(float x,float z){
    int i=(int)x,j=(int)z;float u=x-i,v=z-j;
    u=u*u*(3-2*u);v=v*v*(3-2*v);
    float a=Korn(i,j),b=Korn(i,j+1);
    return (a+u*(Korn(i+1,j)-a))*(1-v)+(b+u*(Korn(i+1,j+1)-b))*v;
 }
 internal BodenwetterFeld(Func<float,float,float> boden,Func<float,float,float> dach){
    var y=new float[Anzahl];
    for(int j=0;j<N;j++)for(int i=0;i<N;i++)y[j*N+i]=boden(X+i*D,Z+j*D);
    for(int j=0;j<N;j++)for(int i=0;i<N;i++){
       int k=j*N+i;float x=X+i*D,z=Z+j*D,h=y[k];
       float l=y[i==0?k:k-1],r=y[i==N-1?k:k+1],b=y[j==0?k:k-N],v=y[j==N-1?k:k+N];
       float ab=(h-Min(Min(l,r),Min(b,v)))*Nachbar;
       float steil=((r-l)*(r-l)+(v-b)*(v-b))*Nachbar*Nachbar;
       float offen=1;
       if(dach!=null){
          // The roof map also contains the floor. Compare every tap to
          // its interpolated terrain height so steep bare rock stays exposed.
          float frei=dach(x,z)>h+.135f?0:4;
          const float e=.375f*D;
          for(int u=-1;u<=1;u+=2)for(int w=-1;w<=1;w+=2){
             float p=h+e*(u*(r-l)+w*(v-b))/(2*D);
             if(dach(x+u*e,z+w*e)<=p+.159f)frei++;
          }
          offen=frei*.125f;
       }
       float relief=27*Rau(.5f*D*i,.5f*D*j)+9.8f*Rau(.41f*i,.41f*j);
       float eben=1-SmoothStep(0,1,InverseLerp(.012f,.106f,ab));
       float haft=1-SmoothStep(0,1,InverseLerp(.074f,1.64f,steil));
       hang[k]=new Hangzelle{hoehe=1000*h+relief,offen=offen,eben=eben,haft=haft,
          fall=SmoothStep(0,1,InverseLerp(.6f,1.6f,(h-Min(Min(l,r),Min(b,v)))/D))};
    }
 }
 internal static int Index(float x,float z){
    int i=RoundToInt((x-X)/D),j=RoundToInt((z-Z)/D);
    return i<0||j<0||i>=N||j>=N?-1:j*N+i;
 }
 Vector3 Ort(int k)=>new Vector3(X+(k%N)*D,hang[k].hoehe*.001f,Z+(k/N)*D);
 internal void Waerme(Vector3 p,float leistung,float dt,bool fest=false){
    if(!(dt>0&&leistung>0))return;
    float kraft=Min(leistung,1.5f);
    float radius=1.62f+1.81f*kraft;
    int x0=Max(0,CeilToInt((p.x-X-radius)/D)),x1=Min(N-1,FloorToInt((p.x-X+radius)/D));
    int z0=Max(0,CeilToInt((p.z-Z-radius)/D)),z1=Min(N-1,FloorToInt((p.z-Z+radius)/D));
    for(int j=z0;j<=z1;j++)for(int i=x0;i<=x1;i++){
       int k=j*N+i;
       float dx=X+i*D-p.x,dz=Z+j*D-p.z,dy=Max(0,Abs(p.y-hang[k].hoehe*.001f)-.77f);
       float r2=dx*dx+dz*dz+.82f*dy*dy;
       float q=1-r2/(radius*radius);
       if(q<=0)continue;
       float einfall=kraft*q*q/(1+.38f*r2);
       if(fest)hang[k].feuer+=einfall;
       else {waermePuffer[k]+=dt*einfall;brennend=true;}
    }
 }
 [MethodImpl(MethodImplOptions.AggressiveInlining)]
 static float Anteil(float wert)=>wert<0?0:wert>1?1:wert;
 [MethodImpl(MethodImplOptions.AggressiveInlining)]
 static byte Byte(float wert)=>(byte)(wert*255+.5f);
 // A face uses exactly the same head difference from both sides. A cell
 // can lose at most four times 23% of the water above field capacity.
 [MethodImpl(MethodImplOptions.AggressiveInlining)]
 static float Rand(float diff,float hier,float dort){
    if(diff>0)return diff>=hier?hier:diff;
    return diff<=-dort?-dort:diff;
 }
 [MethodImpl(MethodImplOptions.AggressiveInlining)]
 float Abfluss(int b,float frei,float spiegel){
    if(hang[b].offen==0)return 0;
    float neben=Bestand[b].nass-Satt;if(neben<0)neben=0;
    return Rand(.167f*(spiegel-(hang[b].hoehe+neben)),.23f*frei,.23f*neben);
 }
 [MethodImpl(MethodImplOptions.AggressiveInlining)]
 void Fuelle(int k,Depot d){
    float s=Anteil(d.schnee*.224f);
    float nass=Anteil(d.nass/Satt);
    float eis=Anteil(d.eis*.63f);
    float see=Anteil((d.nass+d.eis-Satt)*.323f)*hang[k].eben;
    nass=Anteil(nass+.49f*eis);
    bild[k]=new Color32(Byte(s),Byte(nass),Byte(see),Byte(eis));
    if(s>schneeMax){schneeMax=s;schneeStelle=k;}
    if(nass>nassMax)nassMax=nass;
    if(see>seeMax){seeMax=see;seeStelle=k;}
 }
 void Bereich(){
    float luft=klima.luft,licht=klima.sonne,wind=klima.wind;
    float regen=klima.regen*(Takt*.292f),schnee=klima.schnee*(Takt*.275f);
    float verdunstung=.0021f+.00079f*wind;
    var alt=Bestand;
    for(int k=0;k<Anzahl;k++){
       ref Hangzelle ort=ref hang[k];
       Depot b=alt[k];
       float hitze=ort.feuer;
       if(brand[k]>0){
          hitze+=brand[k]/Takt;brand[k]=0;
       }
       float offen=ort.offen,lichtHier=licht*offen;
       float t=luft+2.18f*lichtHier+.00009f*(5250-ort.hoehe)+34*hitze;
       float warm=t>0?t:0;
       float zu=offen*regen,neuFest=offen*ort.haft*schnee;
       float fluss=0,fl=0,fr=0,fb=0,fv=0,frei=b.nass-Satt;
       if(frei<0)frei=0;
       if(offen>0){
          int i=k%N;
          float h=ort.hoehe+frei;
          if(i>0)fl=Abfluss(k-1,frei,h);
          if(i+1<N)fr=Abfluss(k+1,frei,h);
          if(k>=N)fb=Abfluss(k-N,frei,h);
          if(k+N<Anzahl)fv=Abfluss(k+N,frei,h);
          fluss=fl+fr+fb+fv;
       }
       b.nass+=zu-fluss;b.schnee+=neuFest;
       zugang+=zu+neuFest;
       if(t>0||hitze>0){
          float tau=Takt*((.0134f+.00053f*wind)*warm+.432f*hitze)+.19f*zu;
          float aus=b.schnee<tau?b.schnee:tau;
          b.schnee-=aus;b.nass+=aus;
          float rest=(tau-aus)*.74f;
          float schmelze=b.eis<rest?b.eis:rest;
          b.eis-=schmelze;b.nass+=schmelze;
       }else if(t<-.54f&&b.nass>.57f){
          float frost=Takt*.024f*(-t-.54f);
          float masse=b.nass-.57f;if(masse>frost)masse=frost;
          b.nass-=masse;b.eis+=masse;
       }
       float luftverlust=verdunstung+lichtHier*.015f+.00112f*warm+.168f*hitze;
       float sickern=b.nass>Satt?.012f+.024f*(1-ort.eben):.0038f;
       float weg=(luftverlust+sickern)*Takt;
       if(weg>b.nass)weg=b.nass;
       b.nass-=weg;
       // Ponds store up to MaxNass and spill through the head transfer above.
       // Only water beyond this safety depth is booked as loss.
       if(b.nass>MaxNass){weg+=b.nass-MaxNass;b.nass=MaxNass;}
       stromNeu[k]=Stroemung(ort.fall,frei,b.nass,fl,fr,fb,fv);
       if(b.schnee>MaxSchnee){weg+=b.schnee-MaxSchnee;b.schnee=MaxSchnee;}
       if(b.eis>MaxEis){weg+=b.eis-MaxEis;b.eis=MaxEis;}
       abgang+=weg;
       neu[k]=b;Fuelle(k,b);
    }
 }
 void Festlegen(){
    Array.Copy(Karte,Anzahl,Karte,0,Anzahl);
    Array.Copy(bild,0,Karte,Anzahl,Anzahl);
    var strom=stromAlt;stromAlt=stromNeu;stromNeu=strom;
    Schneedecke=schneeMax;Feuchte=nassMax;Wasser=seeMax;
    Pfuetze=Ort(seeStelle);Schneeort=Ort(schneeStelle);
    aktiv=nassMax+schneeMax+seeMax>0;
    schneeMax=nassMax=seeMax=0;schneeStelle=seeStelle=0;
    Eintrag+=Flaeche*zugang;Abtrag+=Flaeche*abgang;zugang=abgang=0;
 }
 // The worker has no Unity resources and reads one immutable prior state.
 // The main thread alone publishes complete maps and feeds new heat inputs.
 void Start(){
    var fertig=brand;brand=waermePuffer;waermePuffer=fertig;
    brennend=false;
    arbeit=Task.Run(Bereich);
 }
 internal void Abschliessen(){
    if(arbeit==null)return;
    arbeit.GetAwaiter().GetResult();
    arbeit=null;
 }
 internal bool Tick(float dt,Wetter w){
    if(!(dt>0)||!float.IsFinite(dt))return false;
    if(!begonnen&&!aktiv&&w.regen<=0&&w.schnee<=0){
       if(brennend){Array.Clear(waermePuffer,0,Anzahl);brennend=false;}
       return false;
    }
    if(!begonnen){klima=w;begonnen=true;}
    bool fertig=false;
    while(dt>0){
       if(arbeit==null)Start();
       float delta=Min(dt,Takt-phase);
       dt-=delta;mittel.Hinzu(w,delta/Takt);phase+=delta;
       if(phase<Takt-.000001f)break;
       Abschliessen();phase=0;
       var vorher=Bestand;Bestand=neu;neu=vorher;
       klima=mittel;mittel=default;
       Festlegen();fertig=true;
       if(!aktiv&&w.regen<=0&&w.schnee<=0&&klima.regen<=0&&klima.schnee<=0){
          begonnen=false;
          Array.Clear(Karte,0,Karte.Length);
          Array.Clear(stromAlt,0,Anzahl);
          break;
       }
    }
    return fertig;
 }
 internal void Laden(Depot[] gespeichert){
    Abschliessen();
    Bestand=gespeichert;
    phase=0;mittel=default;begonnen=brennend=false;
    schneeMax=nassMax=seeMax=0;schneeStelle=seeStelle=0;
    Eintrag=Abtrag=zugang=abgang=0;
    Array.Clear(brand,0,brand.Length);
    Array.Clear(waermePuffer,0,Anzahl);
    Array.Clear(stromAlt,0,Anzahl);Array.Clear(stromNeu,0,Anzahl);
    for(int k=0;k<Anzahl;k++)Fuelle(k,Bestand[k]);
    Festlegen();
    Array.Copy(bild,0,Karte,0,Anzahl);
 }
 internal Vector4 Probe(float x,float z){
    float a=(x-X)/D,b=(z-Z)/D;
    if(a<0||a>N-1||b<0||b>N-1)return default;
    int i=Min(N-2,(int)a),j=Min(N-2,(int)b);
    int k=j*N+i+Anzahl;float u=a-i,v=b-j;
    var l=Karte[k];var r=Karte[k+1];var t=Karte[k+N];var q=Karte[k+N+1];
    float A=(1-u)*(1-v)/255f,B=u*(1-v)/255f,C=(1-u)*v/255f,E=u*v/255f;
    return new Vector4(l.r*A+r.r*B+t.r*C+q.r*E,l.g*A+r.g*B+t.g*C+q.g*E,
                       l.b*A+r.b*B+t.b*C+q.b*E,l.a*A+r.a*B+t.a*C+q.a*E);
 }
}
}
