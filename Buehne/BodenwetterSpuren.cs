using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Foot contacts are sparse world-space events. The texture is only a
// cache for the near field. Moving that window never moves a footprint.
internal sealed class BodenwetterSpuren {
 internal const int Raster=80,Seite=1280,Grenze=2048;
 const int S=80;
 static readonly byte[][] stempel=Schablonen();
 internal struct Abdruck {
    internal Vector2 ort,vor;
    internal float breite,laenge,druck,rest;
    internal int art;
    internal bool rechts,matsch;
    internal int Gruppe=>art==5?0:art;
    internal float Tiefe=>druck*Min(1,rest*1.52f);
    // Worn edges round off with age: the stamp slope flattens, never jumps.
    internal float Weich=>Min(.85f,Clamp01(1-rest)*1.2f);
 }
 sealed class Gang {
    public Vector2 ort,vor;
    public float zuletzt,still,phase,winkel,weite,bewegung;
    public bool wartet,langsam,rechts,oben;
 }
 readonly Dictionary<int,Gang> lauf=new Dictionary<int,Gang>(96);
 readonly BodenwetterFeld feld;
 internal readonly byte[] Bild=new byte[Seite*Seite];
 internal readonly int[] Faehrten=new int[5];
 internal readonly Abdruck[] Teile=new Abdruck[Grenze];
 internal int Anzahl {get;private set;}
 internal Vector2 Mitte {get;private set;}
 internal Vector2 Letzte {get;private set;}
 internal float MaxDruck {get;private set;}
 internal float Zeit {get;private set;}
 // Cumulative contacts placed by the heroine alone (id 0). Unlike Anzahl it
 // is immune to ageing, ring replacement and other actors.
 internal int HeldKontakte {get;private set;}
 int akteur=int.MinValue;
 float alterszeit,bildzeit=-1;
 int aelteste;
 bool wechsel;
 internal BodenwetterSpuren(BodenwetterFeld f){feld=f;}

 // Positive v points towards the toe, u outwards on a right shoe.
 // The mirrored template retains toe asymmetry instead of just duplicating it.
 static byte[][] Schablonen(){
    var vorlagen=new byte[6][];
    for(int k=0;k<6;k++){
       byte[] bild=vorlagen[k]=new byte[S*S];
       for(int j=0;j<S;j++)for(int i=0;i<S;i++){
          float u=(i+.5f)*2/S-1,v=(j+.5f)*2/S-1;
          float Ei(float x,float y,float a,float b,float knick=0){
             float h=(v-y)/b,w=(u-x-h*knick)/a;
             return Clamp01((1-h*h-w*w)*5);
          }
          float Klaue(float x,float y,float r){
             float t=Clamp01((x*u+y*v)/(x*x+y*y));
             float l=x*t-u,h=y*t-v;
             float b=r*(1-.64f*t);
             return Clamp01((b*b-l*l-h*h)*4/(b*b));
          }
          float f;
          if(k==0){
             // The narrow heel has its own bearing and an open arch.
             f=Max(Ei(-.078f,.292f,.78f,.628f,-.076f),Ei(.057f,.02f,.548f,.338f));
             f=Max(f,Ei(.085f,-.756f,.295f,.174f));
             if(Abs(v-.31f+.074f*u)<.029f)f*=.64f;
          }else if(k==5){
             float zehe=Max(Ei(-.065f,.303f,.838f,.641f,-.049f),Ei(.093f,.092f,.727f,.378f));
             float steg=Abs(v-.138f*Abs(u));
             if(Abs(steg-.194f)<.029f||Abs(steg-.512f)<.029f)zehe*=.29f;
             f=Max(zehe,Ei(.048f,-.681f,.688f,.238f)*(Abs(v+.685f)<.022f?.46f:1));
          }else if(k==1){
             f=Max(Ei(-.421f,.133f,.367f,.765f,.105f),Ei(.418f,.168f,.342f,.743f,-.101f));
             f=Max(f,.69f*Max(Ei(-.412f,-.754f,.157f,.134f),Ei(.433f,-.75f,.15f,.127f)));
          }else if(k==2){
             f=Max(Ei(-.247f,-.405f,.427f,.368f),Ei(.23f,-.405f,.439f,.361f));
             f=Max(f,Ei(0,-.213f,.455f,.325f));
             for(int z=0;z<4;z++){
                float x=(z-1.5f)*.449f,y=Abs(x)>.5f?.194f:.46f;
                f=Max(f,Ei(x,y,.191f,.26f,x*.137f));
                f=Max(f,Ei(x*1.11f,y+.381f,.067f,.109f,x*.031f));
             }
          }else if(k==3){
             f=Max(Klaue(-.812f,.613f,.166f),Klaue(.79f,.566f,.172f));
             f=Max(f,Max(Klaue(.063f,.92f,.184f),Klaue(-.213f,-.809f,.163f)));
             f=Max(f,Ei(.015f,.063f,.283f,.206f));
          }else{
             f=Max(Ei(.071f,-.218f,.521f,.692f,-.049f),Ei(-.095f,.226f,.693f,.384f));
             for(int z=-1;z<=1;z++)f=Max(f,Ei(.449f*z,z==0?.727f:.635f,.214f,.181f));
          }
          bild[i+j*S]=(byte)(255*f+.5f);
       }
    }
    return vorlagen;
 }
 internal void Laden(Abdruck[] alt,float zeit){
    Array.Clear(Faehrten,0,Faehrten.Length);lauf.Clear();
    Anzahl=aelteste=0;MaxDruck=alterszeit=0;Zeit=zeit;bildzeit=-1;wechsel=true;
    foreach(var d in alt)Eintragen(d);
 }
 void Eintragen(Abdruck d){
    if(Anzahl<Grenze)Teile[Anzahl++]=d;
    else {
       Faehrten[Teile[aelteste].Gruppe]--;
       Teile[aelteste]=d;aelteste=(aelteste+1)%Grenze;
    }
    Faehrten[d.Gruppe]++;
    MaxDruck=Max(MaxDruck,d.Tiefe);
    Letzte=d.ort+d.vor*(d.laenge*.14f);
    wechsel=true;
 }
 internal void Altern(float dt,BodenwetterFeld.Wetter w){
    Zeit+=dt;alterszeit+=dt;
    if(alterszeit<.248f)return;
    float zeit=alterszeit;alterszeit=0;
    int ziel=0;
    MaxDruck=0;
    for(int i=0;i<Anzahl;i++){
       var d=Teile[i];
       int k=BodenwetterFeld.Index(d.ort.x,d.ort.y);
       Color32 decke=k<0?default:feld.Karte[BodenwetterFeld.Anzahl+k];
       Vector4 strom=k<0?default:feld.Strom(k);
       d.rest-=zeit*(d.matsch?Schlammrate(decke,strom,w):Schneerate(decke,strom,w));
       if(d.rest<=0){
          Faehrten[d.Gruppe]--;wechsel=true;continue;
       }
       Teile[ziel++]=d;MaxDruck=Max(MaxDruck,d.Tiefe);
    }
    Anzahl=ziel;
    if(aelteste>=ziel)aelteste=0;
    wechsel=true;
 }
 // Local loss rates per second. Everything varies smoothly with the cell
 // state, so a print fades with its ground instead of vanishing at a threshold.
 static float Fluss(Vector4 strom,float tief)=>
    Min(2,Sqrt(strom.y*strom.y+strom.z*strom.z))*.05f*Clamp01(tief/6)+.0008f*Min(tief,40);
 static float Schlammrate(Color32 c,Vector4 strom,BodenwetterFeld.Wetter w){
    float nass=c.g/255f,schnee=c.r/255f,see=c.b/255f,eis=c.a/255f;
    float trocken=1-nass;
    // Damp (shaded) ground keeps a print long; dry sun-baked ground slowly settles.
    float stand=.006f*(.45f+.55f*trocken)+.014f*w.sonne*trocken*trocken;
    // Rain puddles in the print and softens its rim; wet soil collapses faster.
    float regen=w.regen*(.012f+.018f*nass);
    float tief=Max(0,strom.x);
    float tiefWasser=Clamp01(see*2+tief/30)*.25f;
    return stand+regen+Fluss(strom,tief)+tiefWasser+w.schnee*.088f+schnee*.03f+eis*.05f;
 }
 static float Schneerate(Color32 c,Vector4 strom,BodenwetterFeld.Wetter w){
    float schnee=c.r/255f,see=c.b/255f;
    float tief=Max(0,strom.x);
    // Thin or thawing cover loses the print gradually (old hard cut at r<6).
    float duenn=Clamp01(1-schnee*255f/40f)*.1f;
    float tau=Max(0,w.luft)*.0009f*(1-Clamp01(schnee*255f/96f)*.5f);
    return .0083f+.032f*w.schnee+.037f*w.regen+.00044f*w.wind+duenn+tau+
           Fluss(strom,tief)+Clamp01(see*2+tief/30)*.25f;
 }
 static Vector2 Quer(Vector2 vor)=>new Vector2(vor.y,-vor.x);
 static Vector2 Blick(float winkel)=>new Vector2(Sin(winkel),-Cos(winkel));
 bool Druck(Vector2 ort,Vector2 vor,int art,bool rechts,float breite,float laenge,float last){
    var d=feld.Probe(ort.x,ort.y);
    bool matsch=d.x<.074f;
    int zelle=BodenwetterFeld.Index(ort.x,ort.y);
    Vector4 s=zelle<0?default:feld.Strom(zelle);
    // Deep or fast water carries no print; shallow film still takes one.
    float tief=Max(0,s.x),schnell=Sqrt(s.y*s.y+s.z*s.z);
    float wasser=(1-Clamp01(tief/40))*(1-Clamp01(schnell*.35f)*Clamp01(tief/6));
    float kraft=(matsch?.805f*Clamp01((d.y-.29f)*1.61f)*(1-d.w)*(1-d.z):
                         Clamp01(.21f+1.83f*d.x)*(1-.6f*d.w))*wasser;
    if(kraft<.08f)return false;
    Eintragen(new Abdruck{ort=ort,vor=vor,art=art,rechts=rechts,breite=breite,laenge=laenge,
                         druck=Clamp01(kraft*last),rest=1,matsch=matsch});
    if(akteur==0)HeldKontakte++;
    return true;
 }
 bool Schritt(Vector2 p,Vector2 v,int art,bool rechts,float skala,float druck){
    float seite=rechts?1:-1;Vector2 q=Quer(v);
    if(art==4){
       // A rabbit places the smaller forefeet first, then both hind feet
       // beyond them. Both sides of the group belong to a single landing.
       bool ok=false;
       for(int s=-1;s<=1;s+=2){
          ok|=Druck(p+skala*(q*(s*.052f)-v*(.127f+s*.033f)),v,4,s>0,.071f*skala,.093f*skala,.78f*druck);
          ok|=Druck(p+skala*(q*(s*.088f)+v*.096f),v,4,s>0,.093f*skala,.177f*skala,druck);
       }
       return ok;
    }
    float ab=art==3?.058f:art==1?.182f:art==2?.128f:.093f;
    float b=art==3?.138f:art==1?.148f:art==2?.161f:art==5?.142f:.125f;
    float l=art==3?.163f:art==1?.185f:art==2?.188f:art==5?.318f:.288f;
    var vorne=(v+q*(seite*.092f)).normalized;
    return Druck(p+q*(skala*ab*seite),vorne,art,rechts,b*skala,l*skala,druck);
 }
 Gang Finde(int id,Vector2 p,Vector2 v,float dt,out bool neu){
    if(!lauf.TryGetValue(id,out var g)){g=new Gang{zuletzt=-9};lauf.Add(id,g);}
    float weit=(p-g.ort).sqrMagnitude;
    float max=Max(.55f,Min(2.81f,dt*22+.12f));
    neu=Zeit-g.zuletzt>Max(.26f,dt*1.6f)||weit>max*max;
    if(neu){
       g.ort=p;g.vor=v;g.still=g.phase=g.bewegung=0;g.wartet=g.oben=false;g.rechts=true;
    }
    g.zuletzt=Zeit;return g;
 }
 // Without a gait clock (villagers and wildlife) drive the alternating
 // contacts by travelled metres. The heroine uses the two stored clips.
 internal void Spur(int id,Vector2 p,float dt,int art,float skala,float winkel=0,
                    float takt=-1,bool langsam=false,bool ausweichen=false){
    if(!(dt>0&&skala>0)||art<0||art>5)return;
    skala=Clamp(skala,.29f,2.4f);
    akteur=id;
    bool held=takt>=0;
    var v=Blick(winkel);
    var g=Finde(id,p,v,dt,out bool neu);
    Vector2 weg=p-g.ort;float d=weg.magnitude;
    if(neu||g.langsam!=langsam){
       g.phase=held?takt:0;g.langsam=langsam;
       if(neu&&art==4)Schritt(p,v,art,true,skala,.84f);
    }
    if(!held)v=d>.00003f?weg/d:g.vor;
    if(ausweichen||g.oben){
       if(!ausweichen)Schritt(p,v,art,g.rechts,skala,1.21f);
       g.oben=ausweichen;g.still=0;g.wartet=false;g.phase=held?takt:0;
    }else if(d<=.00003f){
       g.still+=dt;
       if(held)g.phase=takt;
       if(!g.wartet&&g.still>.39f){
          g.wartet=Schritt(p,v,art,true,skala,.844f);
          if(art!=4)g.wartet|=Schritt(p,v,art,false,skala,.843f);
          g.still=0;
       }
    }else{
       g.still=0;g.wartet=false;
       float tempo=d/dt,last=Clamp(.823f+.057f*tempo,.81f,1.147f);
       if(held){
          // Right contact at samples 5/78 and 7/64; left half a stride later.
          // The run lasts 1.60 s, the walk 13/6 s, both with four contacts.
          float ab=langsam?13f/24:.4f,anfang=langsam?5f/36:7f/40;
          int erste=FloorToInt((g.phase-anfang)/ab)+1;
          int ende=FloorToInt((takt-anfang)/ab);
          for(int k=erste;k<=ende&&k<erste+3;k++){
             float f=InverseLerp(g.phase,takt,anfang+k*ab);
             g.rechts=(k&1)==0;
             Schritt(g.ort+weg*f+.236f*v,v,art,g.rechts,skala,last);
          }
          g.phase=takt;
       }else{
          float schritt=(art==3?.147f:art==4?.501f:art==1?.628f:art==2?.416f:.568f)*skala;
          schritt*=Clamp(.867f+.101f*tempo,.82f,1.58f);
          float add=d/schritt;
          for(float i=1-g.phase;i<=add;i++){
             Schritt(g.ort+weg*(i/add),v,art,g.rechts,skala,last);
             g.rechts=!g.rechts;
          }
          g.phase=Repeat(g.phase+add,1);
       }
    }
    g.ort=p;g.vor=v;
 }
 // Same foot anchors, two-beat gait, phase offsets and stride bounds as
 // Wildgang. No contacts in a flying charge or along a teleport segment.
 internal void Wild(int id,Vector2 p,float dt,int tier,float skala,float winkel,float spur,
                    float tempo,bool bewegt,bool flug,bool aufbaeumen){
    bool hirsch=tier==2,vogel=tier==1;
    int art=hirsch?1:vogel?3:2;
    float weite=hirsch?1.83f:vogel?1.72f:1.518f;
    Vector2 v=Blick(winkel),q=Quer(v);
    akteur=-1-id;
    var g=Finde(-1-id,p,v,dt,out bool neu);
    if(neu){
       g.phase=Repeat(spur*tempo/(weite*skala)+(id*.618034f%1)*PI*.32f,1);
       g.weite=Max(weite,tempo/(4.47f*skala));g.winkel=winkel;g.bewegung=bewegt?1:0;
    }
    var weg=p-g.ort;
    float d=weg.magnitude;
    float drehung=Abs(Atan2(Sin(winkel-g.winkel),Cos(winkel-g.winkel)));
    bool trab=bewegt||drehung>.396f*dt||d>.0001f;
    float k=1-Exp(-dt*13);
    g.bewegung=Lerp(g.bewegung,trab?1:0,k);
    float add=0;
    if(trab&&(d>.00001f||drehung>.00001f)){
       float soll=Clamp(d/(skala*Max(.001f,dt)*4.47f),weite,weite*1.63f);
       g.weite=Lerp(g.weite,soll,k);
       float bogen=drehung*(vogel?.36f:hirsch?.77f:.992f);
       add=Min((d/skala+bogen)/g.weite,dt*5.13f);
    }else if(g.bewegung>.002f)add=dt*g.bewegung*1.52f;
    float stand=Max(.418f,(vogel?.535f:hirsch?.559f:.592f)*weite/g.weite);
    Vector2 vortrieb=d>.00001f?weg/d:v;
    if(!trab)g.still+=dt;else{g.still=0;g.wartet=false;}
    bool pflanzen=!g.wartet&&g.still>.45f||g.oben&&!flug;
    if(pflanzen)g.still=0;
    if(!flug&&(pflanzen||add>.00001f&&trab)){
       for(int i=0;i<(vogel?2:4);i++){
          bool vorne=i>=2,rechts=(i&1)==1;
          if(vorne&&aufbaeumen)continue;
          float s=rechts?1:-1;
          float a=vogel?.489f:hirsch?(vorne?.418f:.417f):(vorne?1.014f:.916f);
          float b=vogel?.131f:hirsch?(vorne?.688f:-.895f):(vorne?.879f:-.874f);
          float u=Repeat(g.phase+(rechts?.5f:0)+(vorne?(hirsch?.5f:.389f):0),1);
          float breite=(vogel?.412f:hirsch?.272f:.438f)*skala;
          float laenge=(vogel?.532f:hirsch?.361f:.437f)*skala;
          Vector2 achse=(q*(-s*a)+v*b)*skala;
          if(pflanzen){
             g.wartet|=Druck(p+achse,v,art,rechts,breite,laenge,.837f);
          }else for(float j=1-u;j<=add;j++){
             var pos=g.ort+weg*(j/add)+achse+vortrieb*(.5f*stand*g.weite*skala*g.bewegung);
             Druck(pos,v,art,rechts,breite,laenge,.977f+.16f*skala);
          }
       }
    }
    g.phase=Repeat(g.phase+add,1);g.ort=p;g.vor=v;g.winkel=winkel;g.oben=flug;
 }
 static float Maske(Abdruck d,Vector2 p){
    var v=p-d.ort;
    float u=Vector2.Dot(v,Quer(d.vor))*(d.rechts?1:-1)/d.breite+.5f;
    float t=Vector2.Dot(v,d.vor)/d.laenge+.5f;
    if(u<0||t<0||u>=1||t>=1)return 0;
    float h=stempel[d.art][(int)(u*S)+(int)(t*S)*S]/255f,wk=d.Weich;
    return h*(1-wk+wk*h)*d.Tiefe;
 }
 internal float Probe(Vector2 p){
    float d=0;
    for(int k=0;k<Anzahl;k++){
       ref Abdruck a=ref Teile[k];
       if((a.ort-p).sqrMagnitude<.49f)d=Max(d,Maske(a,p));
    }
    return d;
 }
 internal bool Fenster(Vector2 mitte,bool neu=false){
    if(Anzahl==0)return false;
    float d=Zeit-bildzeit;
    if(!neu&&(Mitte-mitte).sqrMagnitude<1.96f&&d<(wechsel?.076f:.312f))return false;
    bildzeit=Zeit;wechsel=false;
    // Snap to integer texels. A stencil crossing the window edge is
    // clipped, never wrapped. Re-entering rasterizes the original contact.
    Mitte=new Vector2(Round(mitte.x*Raster),Round(mitte.y*Raster))/Raster;
    Array.Clear(Bild,0,Bild.Length);
    for(int k=0;k<Anzahl;k++){
       ref Abdruck a=ref Teile[k];var p=(a.ort-Mitte)*Raster;
       if(Abs(p.x)>Seite/2+64||Abs(p.y)>Seite/2+64)continue;
       float mx=p.x+Seite*.5f-.5f,my=p.y+Seite*.5f-.5f;
       float dx=.5f*Raster*(Abs(a.vor.y)*a.breite+Abs(a.vor.x)*a.laenge);
       float dy=.5f*Raster*(Abs(a.vor.x)*a.breite+Abs(a.vor.y)*a.laenge);
       int x0=Max(0,CeilToInt(mx-dx)),x1=Min(Seite-1,FloorToInt(mx+dx));
       int y0=Max(0,CeilToInt(my-dy)),y1=Min(Seite-1,FloorToInt(my+dy));
       var u=Quer(a.vor)*(S*(a.rechts?1:-1)/(a.breite*Raster));
       var v=a.vor*(S/(a.laenge*Raster));
       byte[] st=stempel[a.art];float druck=a.Tiefe,wk=a.Weich;
       for(int j=y0;j<=y1;j++){
          float s=(x0-mx)*u.x+(j-my)*u.y+S*.5f;
          float t=(x0-mx)*v.x+(j-my)*v.y+S*.5f;
          int i=j*Seite+x0;
          for(int x=x0;x<=x1;x++,s+=u.x,t+=v.x,i++){
             if(s<0||s>=S||t<0||t>=S)continue;
             int sv=st[(int)s+(int)t*S];
             byte h=(byte)(sv*druck*(1-wk+wk*sv*(1f/255))+.5f);
             if(h>Bild[i])Bild[i]=h;
          }
       }
    }
    return true;
 }
}
}
