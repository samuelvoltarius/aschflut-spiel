using System;
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace Aschflut {
// Original normalized muscle-tendon pairs. Lengths in mm and force relative
// to the strand's reference load. These drive authored surface correctives.
public sealed class Muskelzug:IDisposable {
 [Serializable]public sealed class Plan{
  public string[] labels;public float[] tracks,spec;public int size;
 }
 public sealed class Einheit {
  public float aktiv,relativ=1,kraft,weg,laenge,fehler;
  public bool bereit;
  readonly float L,T,ruhe,d,breite,auf,ab;
  public Einheit(float[] spec,int i){
    i*=6;L=spec[i];T=spec[i+1];ruhe=T+L*Cos(spec[i+2]);breite=L*Sin(spec[i+2]);
    d=spec[i+3];auf=spec[i+4];ab=spec[i+5];
  }
  float naechste;
  float Differenz(float gesamt,float epsilon,float tempo){
    float p=Max(.31f*L,gesamt-T*(1+epsilon));
    float l=Sqrt(p*p+breite*breite),r=l/L;
    float v=Clamp((r-relativ)*tempo,-1,1.1f);
    float fl=Exp(-(r-1)*(r-1)/.158f);
    float fv=v<0?(1+v)/(1-3.85f*v):1+.42f*v/(.098f+v);
    float passiv=r>1?(Exp(Min(4.5f,6.1f*(r-1)))-1)/36:0;
    float f=Max(0,aktiv*fl*fv+passiv+.095f*v)*p/l;
    naechste=r;
    return epsilon*epsilon/(d*d)-f;
  }
  public void Schritt(float ziel,float zug,float dt){
    bool init=!bereit||dt>.12f;
    if(!init&&dt<=0)return;
    float total=ruhe-Clamp(zug,-.412f*L,.398f*L);
    float start=init?total:laenge;
    ziel=Clamp01(ziel);if(init)aktiv=ziel;
    int steps=init?1:Max(1,CeilToInt(dt*120-.00001f));
    float h=init?0:dt/steps;
    for(int k=1;k<=steps;k++){
      float wert=Lerp(start,total,k/(float)steps);aktiv+=(ziel-aktiv)*(1-Exp(-h*(ziel>aktiv?auf:ab)));
      float v=h>0?1/(h*9.5f):0;
      float min=0,max=.124f;
      for(int j=0;j<16;j++){
        float x=.5f*(min+max);
        if(Differenz(wert,x,v)>0)max=x;else min=x;
      }
      float dehnung=min==0?0:(min+max)*.5f;
      fehler=Differenz(wert,dehnung,v);weg=T*dehnung;kraft=dehnung*dehnung/(d*d);relativ=naechste;
    }
    laenge=total;bereit=true;
  }
  public float Relief=>Clamp01(.62f*aktiv+.21f*kraft+Max(0,1/Sqrt(Max(.45f,relativ))-1)*1.04f);
 }
 readonly Spielerin figur;readonly Skelett r;
 public readonly Plan plan;
 public readonly Einheit[] paare=new Einheit[60];
 public readonly Vector4[] daten=new Vector4[60],kurven=new Vector4[365];
 readonly float[] letzter=new float[12],z=new float[14],d=new float[14];
 static readonly int[] zeiger={20,22,26,28,30,34};
 public int markiert;
 public bool zeigen;
 public float lastRechts,lastLinks;
 Texture2D zellen;
 public Muskelzug(Spielerin person){
  figur=person;r=figur.rig;
  plan=JsonUtility.FromJson<Plan>(File.ReadAllText(Mass.Pfad("Muskel"+person.id+".json")));
  if(plan.size!=4||plan.tracks.Length!=kurven.Length*4)throw new InvalidDataException("Muskelraster");
  for(int j=0;j<kurven.Length;j++){
    int p=j*4;kurven[j]=new Vector4(plan.tracks[p],plan.tracks[p+1],plan.tracks[p+2],plan.tracks[p+3]);
  }
  for(int j=20;j<48;j++)paare[j]=new Einheit(plan.spec,(j-20)/2);
  for(int j=48;j<60;j++)paare[j]=paare[zeiger[(j-48)/2]+j%2];
 }
 static float Winkel(Vector3 a,Vector3 b)=>Acos(Clamp(Vector3.Dot(a.normalized,b.normalized),-1,1));
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 void Seite(int id,float dt,float last){
   string s=id==0?"_l":"_r";float sign=id==0?-1:1;
   var f=r.formen;bool warm=paare[20+id].bereit;
   Vector3 P(string n)=>r.Lokal(n+s);
   Vector3 Q(string k)=>r.drehung[r.mass.nr[k]]*Vector3.forward;
   float Aenderung(int i,float v){
     int k=id*6+i;
     float a=warm&&dt>0&&dt<.111f?Clamp((v-letzter[k])*.137f/dt,-1,1):0;
     letzter[k]=v;return a;
   }
   Vector3 down=r.Lokal("pelvis")-r.Lokal("neck_01");
   var arm=P("lowerarm")-P("upperarm");var unten=P("hand")-P("lowerarm");
   var distal=P("middle_01")-P("hand");
   float bend=Winkel(arm,unten),c=Aenderung(0,bend);
   float lift=Winkel(arm,down),reach=Winkel(unten,down),sweep=Aenderung(1,lift);
   float high=S(.19f,1.58f,lift),lever=S(.42f,1.48f,reach),curl=S(.13f,2.38f,bend);
   float hand=Winkel(unten,distal),opening=Aenderung(2,hand);
   float hold=S(.24f,2.72f,Winkel(P("middle_03")-P("middle_02"),distal));
   float thumb=S(.12f,.023f,(P("index_02")-P("thumb_03")).magnitude);
   float effort=Clamp01(last),w=S(.17f,1.4f,hand);
   float druck=id==0?lastLinks:lastRechts;
   float auflage=Clamp01(.37f*druck+.31f*Max(0,1-P("hand").y*9));
   float gewicht=figur.gewebe!=null?figur.gewebe.masse:0;
   d[0]=.04f+.612f*curl+.123f*lever+.24f*Max(c,0)+.176f*hold+.088f*gewicht;
   d[1]=.051f+.52f*auflage+.23f*high*(1-curl)+.44f*Max(-c,0)+.37f*effort*(1-curl)+.04f*hold;
   d[2]=.042f+.27f*auflage+.74f*high+.26f*Abs(sweep)+.11f*lever+.084f*hold+.104f*gewicht;
   d[3]=.025f+.127f*druck+.766f*hold+.135f*curl+.12f*w+.11f*Max(opening,0);
   d[4]=.049f+.39f*auflage+.12f*lever+.24f*hold+.39f*w+.287f*Max(-opening,0)+.155f*effort;
   var bein=P("calf")-P("thigh");var wade=P("foot")-P("calf");
   float flex=Winkel(bein,wade),knie=Aenderung(3,flex),beuge=S(.13f,1.61f,flex);
   float hip=Winkel(bein,down),step=Aenderung(4,hip),swing=S(.13f,1.41f,hip);
   float ankle=Winkel(wade,P("ball")-P("foot"))-.665f,rate=Aenderung(5,ankle);
   float diff=P("foot").y-r.Lokal(id==0?"foot_r":"foot_l").y;
   float shift=sign*r.Lokal("pelvis").x;
   float luft=S(.006f,.128f,r.hoehe);
   float stutz=Clamp01(.565f+.29f*(float)Math.Tanh(13*shift)-.563f*(float)Math.Tanh(24*diff))*(1-luft);
   float land=S(.91f,.483f,r.Lokal("pelvis").y)*stutz;
   float boden=stutz*(.18f+.45f*effort+.43f*beuge)+land*.4f;
   d[5]=.041f+.039f*druck+.35f*swing+boden+.38f*Max(-knie,0)+.145f*Abs(step);
   d[6]=.034f+.061f*druck+.65f*beuge+.32f*stutz*swing+.31f*Max(knie,0)+.105f*land+.182f*Max(-step,0);
   d[7]=.018f+.22f*stutz+.28f*boden+.23f*S(0,.45f,-ankle)+.41f*Max(-rate,0)+.13f*luft;
   d[8]=.027f+.21f*beuge+.32f*S(.025f,.54f,ankle)+.36f*Max(rate,0)+.21f*(1-stutz)*swing;
   var forward=Q("spine_03");var face=Q("head");
   float yaw=-sign*(face.x-forward.x),incline=forward.y-face.y,twist=sign*forward.x,torso=-forward.y;
   d[9]=.038f+.58f*S(-.04f,.64f,yaw)+.15f*f[8]+.2f*f[13]+.19f*Abs(incline);
   d[10]=.032f+.12f*f[3]+.21f*effort+1.24f*Max(0,twist)+.46f*land+.16f*swing+.78f*Max(0,torso);
   d[11]=.043f+.24f*high+.14f*effort+.94f*Max(0,-twist)+.27f*swing+.87f*Max(0,-torso);
   d[12]=(.035f+.29f*f[13]+.417f*f[8]+.16f*effort+.056f*f[id==0?12:1])*(1-S(.05f,.46f,f[7]));
   d[13]=.036f+.764f*thumb+.16f*hold;
   // Include the moment of the moving distal segments and only apply
   // support where the current pose transfers force to the ground.
   var lastpfad=figur.lastpfad;
   if(lastpfad!=null&&lastpfad.aktiv){
      var m=lastpfad.moment;
      float seite=id==0?lastpfad.druckL:lastpfad.druckR;
      float impulse=lastpfad.stoss;
      d[0]+=.116f*Clamp01(m[id,1]/19f);
      d[1]+=.205f*Clamp01(m[id,1]/31f)+.15f*(id==1?Clamp01(lastpfad.hand/75):0);
      d[2]+=.185f*Clamp01(m[id,0]/41f);
      d[3]+=.11f*Clamp01(m[id,2]/4f);
      d[5]+=.196f*Clamp01(m[id,4]/158f)+.244f*Clamp01(seite)*impulse;
      d[6]+=.184f*Clamp01(m[id,3]/221f);
      d[7]+=.116f*Clamp01(m[id,5]/99f)+.143f*impulse*Clamp01(seite);
      d[8]+=.062f*Clamp01(m[id,5]/92f);
      d[10]+=.081f*impulse;
   }
   float e=bend-1.06f,k=flex-.626f,a=lift-.576f;
   z[0]=23.7f*e+5.8f*(Sin(bend-1.36f)+Sin(.3f))+2.7f*a;
   z[1]=-21.2f*e-2.8f*a;z[2]=23.8f*a+2.7f*Sin(a);
   z[3]=21.3f*(hold-.29f)+9.3f*(hand-.36f);
   z[4]=-16.7f*(hold-.29f)-7.2f*(hand-.36f);
   z[5]=-29.8f*k-3.2f*Sin(k)+5.5f*(hip-.32f);
   z[6]=24*k-15.3f*(hip-.32f);
   z[7]=-36.1f*ankle+7.61f*k;z[8]=31.7f*ankle;z[9]=20.1f*(yaw+.29f*incline);
   z[10]=23.2f*twist+16.1f*torso;z[11]=-16.2f*twist-26.7f*torso;
   z[12]=-6.8f*f[7];z[13]=9.3f*(thumb-.2f);
   for(int j=0;j<14;j++){
     int p=20+2*j+id;var motor=paare[p];bool erst=!motor.bereit||dt>.12f;motor.Schritt(d[j],z[j],dt);
     float k0=erst?1:1-Exp(-dt*(p>=38&&p<=45?12.13f:75.7f));
     f[p]=Lerp(f[p],motor.Relief,k0);
   }
   for(int i=0;i<6;i++)f[48+id+i*2]=Lerp(f[48+id+i*2],Clamp01(paare[zeiger[i]+id].kraft),warm?1-Exp(-dt*93.64f):1);
 }
 public int Platz(int id)=>id>0?(int)plan.tracks[20*((id-1)/2)+16+(id-1)%2]:0;
 public string Name(int id)=>id>0?plan.labels[(id-1)/2]+(id%2==1?" links":" rechts"):"";
 public void Aktualisiere(float dt,float arbeit){
  Seite(0,dt,arbeit);Seite(1,dt,arbeit);
  for(int j=0;j<60;j++){
   var m=paare[j];float w=r.formen[j];
   daten[j]=new Vector4(j<48&&m!=null?m.aktiv:w,m?.kraft??w,m?.relativ??1,m?.weg??0);
  }
  if(zeigen){
   if(!zellen){
    zellen=new Texture2D(22*18*4,70,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point};
    zellen.LoadRawTextureData(File.ReadAllBytes(Mass.Pfad("Muskel"+figur.id+".bin")));zellen.Apply(false,true);
    foreach(var key in new[]{"skin","legs","lining"}){
     var m=figur.stoff[key];m.SetTexture("_Bins",zellen);m.SetVectorArray("_Tracks",kurven);
    }
   }
   foreach(var key in new[]{"skin","legs","lining"}){
      var m=figur.stoff[key];m.SetVectorArray("_Load",daten);m.SetFloat("_GewaehlteFaser",markiert);
   }
  }
 }
 public void Anzeige(bool an){
   if(zeigen==an)return;
   zeigen=an;foreach(var key in new[]{"skin","legs","lining"})figur.stoff[key].SetFloat("_Anatomie",an?1:0);
 }
 public void Dispose(){Daten.Entferne(zellen);}
}
}
