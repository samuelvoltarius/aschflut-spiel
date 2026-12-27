using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Contact positions are already in Unity world space. Keep the listener fixed
// to the actual camera, including a shoulder swap or a short camera boom.
public sealed class Klanglaub : IDisposable {
 const int Wiese=0, Boden=1, Zweig=2, Rabe=3, Tau=4;
 readonly GameObject wurzel;
 readonly AudioSource ufer;
 readonly System.Random zufall=new System.Random(573931);
 readonly AudioClip[][] satz=new AudioClip[5][];
 readonly int[] zuletzt={-1,-1,-1,-1,-1};
 readonly double[] frei=new double[4];
 readonly Vector3[] punkt=new Vector3[4];
 readonly float[] kraft=new float[4];
 readonly Stimme[] stimmen=new Stimme[8];
 float wellen,uhr;
 bool beendet;

 struct Stimme {
   public AudioSource ton;
   public Vector3 ort;
   public float pegel;
   public bool vogel;
 }
 public Klanglaub(Transform parent){
   wurzel=Daten.Gruppe("Glockenbruch · Laub und Ufer",parent);
   Lade(Wiese,"Wiese",6);Lade(Boden,"Boden",6);Lade(Zweig,"Zweig",5);
   Lade(Rabe,"Rabe",4);Lade(Tau,"Tau",3);
   for(int i=0;i<stimmen.Length;i++)stimmen[i].ton=Quelle();
   ufer=Quelle();ufer.loop=true;ufer.clip=Clip("See");ufer.priority=185;
 }
 static AudioClip Clip(string name){
   var c=Resources.Load<AudioClip>("Audio/Laub"+name);
   if(!c)throw new InvalidOperationException("Glockenbruch · Laub"+name+" fehlt");
   return c;
 }
 void Lade(int art,string name,int n){
   var a=satz[art]=new AudioClip[n];
   for(int i=0;i<n;i++)a[i]=Clip(name+i);
 }
 AudioSource Quelle(){
   var a=wurzel.AddComponent<AudioSource>();a.playOnAwake=false;
   a.spatialBlend=0;a.dopplerLevel=0;a.volume=0;
   return a;
 }
 AudioClip Auswahl(int gruppe){
   var clips=satz[gruppe];
   int vorige=zuletzt[gruppe],i=zufall.Next(clips.Length-(vorige<0?0:1));
   if(vorige>=0&&i>=vorige)i++;
   zuletzt[gruppe]=i;return clips[i];
 }
 float Zwischen(float a,float b)=>Lerp(a,b,(float)zufall.NextDouble());

 // The strongest contact in each family wins. A boot can touch many blades
 // in one simulation step, or graze dry leaves and turf at the same time.
 public void Streif(Vector3 welt,float staerke,int art){
   if(beendet||(uint)art>Rabe||!(staerke>kraft[art]))return;
   punkt[art]=welt;kraft[art]=Clamp01(staerke);
 }
 static float Abstand(float d,bool vogel){
   float nah=vogel?9:3.85f,fern=vogel?56:16;
   float x=Max(0,d-nah)/(vogel?18:5.25f);
   return (1-SmoothStep(0,1,InverseLerp(fern*.72f,fern,d)))/(1+x*x);
 }
 static void Richtung(ref Stimme s,Transform cam,float laut,float mix){
   var r=s.ort-cam.position;
   float d=r.magnitude;
   float pan=Vector3.Dot(r,cam.right)/Max(1.7f,d);
   float hinten=Clamp01(-Vector3.Dot(r,cam.forward)/Max(1,d));
   float ziel=laut*s.pegel*Abstand(d,s.vogel)*(1-.18f*hinten);
   s.ton.panStereo=Lerp(s.ton.panStereo,.79f*pan,mix);
   s.ton.volume=Lerp(s.ton.volume,ziel,mix);
 }
 void Anschlag(int art,Transform cam,float laut,float boe,float nass,double jetzt){
   float druck=kraft[art];
   if(druck<.028f||jetzt<frei[art])return;
   bool vogel=art==Rabe,tritt=art<=Boden;
   if(Abstand((punkt[art]-cam.position).magnitude,vogel)<.015f)return;
   float grund=vogel?.185f:art==Zweig?.222f:art==Boden?.211f:.202f;
   if(art==Zweig)grund*=1+.19f*boe;
   grund*=1-nass*(vogel?.37f:art==Boden?.22f:.1f);
   float neu=grund*Sqrt(druck)*Zwischen(.91f,1.05f);
   int i=0;float leise=float.MaxValue;
   for(int k=0;k<stimmen.Length;k++){
     if(!stimmen[k].ton.isPlaying){i=k;leise=-1;break;}
     if(!stimmen[k].vogel&&stimmen[k].pegel<leise){leise=stimmen[k].pegel;i=k;}
   }
   if(leise>=0&&leise>neu)return;
   ref Stimme s=ref stimmen[i];
   s.vogel=vogel;s.ort=punkt[art];s.pegel=neu;
   var a=s.ton;
   int gruppe=tritt&&nass>.12f&&zufall.NextDouble()<nass*.84f?Tau:art;
   a.clip=Auswahl(gruppe);a.priority=vogel?170:tritt?141:153;
   a.pitch=Zwischen(.925f,1.06f)*(1-nass*.04f)*(vogel?.973f:1.041f-.063f*druck);
   Richtung(ref s,cam,laut,1);a.Play();
   if(tritt)frei[Wiese]=frei[Boden]=jetzt+Zwischen(.135f,.176f);
   else frei[art]=jetzt+(vogel?Zwischen(2.4f,4.6f):Zwischen(.238f,.329f));
 }
 // Aus der Karte gelesen (Ablauf.UmgebungLesen). Früher galt eine feste Uferlinie bei x=20, an der längst kein Wasser mehr steht.
 public float Wassernaehe{get;set;}public Vector3 Wasserort{get;set;}public float Uferpegel{get;private set;}
 void Ufer(Transform cam,float dt,float laut,float boe,float nass){
   var p=cam.position;
   float nah=SmoothStep(0,1,Wassernaehe*1.15f);
   float wehen=1+.11f*Sin(uhr*.41f)*(.35f+boe);
   float ziel=nah*wehen*(.18f+.07f*boe+.014f*nass);
   float mix=1-Exp(-dt*2.7f);
   wellen=Lerp(wellen,ziel,mix);
   Uferpegel=wellen;
   if(wellen<.0004f&&ziel==0){
     if(ufer.isPlaying)ufer.Stop();
     return;
   }
   var quelle=Wasserort-p;quelle.y=0;quelle=quelle.sqrMagnitude>1?quelle.normalized:Vector3.zero;
   ufer.panStereo=Lerp(ufer.panStereo,.40f*Vector3.Dot(quelle,cam.right)+.05f*Sin(uhr*.23f),1-Exp(-dt*9));
   ufer.volume=laut*wellen;
   if(!ufer.isPlaying&&ufer.volume>0){
     ufer.timeSamples=zufall.Next(ufer.clip.samples);
     ufer.Play();
   }
 }
 public void Tick(Camera cam,float dt,float lautstaerke,float wind,float regen){
   if(beendet||!wurzel)return;
   float laut=cam?Clamp01(lautstaerke):0;
   if(laut<=0){
     for(int i=0;i<stimmen.Length;i++)if(stimmen[i].ton.isPlaying)stimmen[i].ton.Stop();
     if(ufer.isPlaying)ufer.Stop();
     wellen=0;uhr=0;Array.Clear(kraft,0,kraft.Length);return;
   }
   dt=Clamp(dt,0,.2f);uhr+=dt;
   float boe=InverseLerp(.7f,5.25f,wind),nass=Clamp01(regen);
   var blick=cam.transform;
   Ufer(blick,dt,laut,boe,nass);
   float mix=1-Exp(-dt*22);
   for(int i=0;i<stimmen.Length;i++)if(stimmen[i].ton.isPlaying)Richtung(ref stimmen[i],blick,laut,mix);
   double zeit=AudioSettings.dspTime;
   int schritt=kraft[Boden]>kraft[Wiese]?Boden:Wiese;
   Anschlag(schritt,blick,laut,boe,nass,zeit);
   Anschlag(Zweig,blick,laut,boe,nass,zeit);
   Anschlag(Rabe,blick,laut,boe,nass,zeit);
   Array.Clear(kraft,0,kraft.Length);
 }
 public void Dispose(){
   if(beendet)return;
   beendet=true;if(!wurzel)return;
   ufer.Stop();
   for(int i=0;i<stimmen.Length;i++)stimmen[i].ton.Stop();
   Daten.Entferne(wurzel);
 }
}
}
