using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Both scores run at 80 bpm. Intensity changes only move the gains on a beat.
// The two atelier dances are the only music sources that follow slow motion.
public sealed partial class Klang:IDisposable {
 readonly GameObject ort;
 public bool stumm;
 public float musik=.72f,stimme=.91f,geraeusch=.72f,dorf=.8f; // dorf: Rufe der Dorfleute
 const int BruchAnfang=6,Wind=9,Stimmen=18;
 readonly AudioSource[] bahn=new AudioSource[Wind+1],sfx=new AudioSource[Stimmen];
 readonly AudioSource leserin;
 readonly AudioClip bank;
 readonly float[] ziel=new float[Wind+1],bruchPegel=new float[Stimmen];
 readonly Dictionary<string,(AudioClip clip,float laut,double abstand,double frei)> rufe=
   new Dictionary<string,(AudioClip,float,double,double)>();
 int mode=-1,wechsel,letzt=-1,art,kai;
 double start,bei,bruchStart=-1,rufBis;
 bool ImBruch=>kai==2&&art<=2;
 bool pause;
 public string text;
 readonly Dictionary<string,(float von,float dauer)> teile=new Dictionary<string,(float,float)>{
  {"stepstone",(0f,0.38f)},
  {"swish",(0.41f,0.689f)},
  {"ember",(1.129f,0.648f)},
  {"spark",(1.807f,0.872f)},
  {"shatter",(2.709f,1.004f)},
  {"impact",(3.743f,0.916f)},
  {"guard",(4.689f,1.62f)},
  {"dark",(6.339f,1.726f)},
  {"tink",(8.095f,0.526f)},
  {"tap",(8.651f,0.209f)},
  {"bag",(8.89f,0.538f)},
  {"smelt",(9.458f,1.08f)},
  {"blood",(10.568f,0.571f)},
  {"drop",(11.169f,1.16f)},
  {"gold",(12.359f,1.712f)},
  {"epic",(14.101f,2.24f)},
  {"ascend",(16.371f,1.971f)},
  {"health",(18.372f,1.53f)},
  {"death",(19.932f,3.76f)},
  {"knell",(23.722f,3.794f)},
  {"roar",(27.546f,1.856f)},
  {"break",(29.432f,0.671f)}
 };
 AudioSource Quelle(){var a=ort.AddComponent<AudioSource>();a.spatialBlend=0;a.playOnAwake=false;a.volume=0;return a;}
 public Klang(){
   ort=Daten.Gruppe("Aschflut · Partitur");bank=Clip("sounds");
   for(int i=0;i<BruchAnfang;i++){
    var s=bahn[i]=Quelle();s.loop=true;
    s.clip=Clip(i<4?"canto"+i:i==4?"mondflut":"azabache");
   }
   for(int j=0;j<sfx.Length;j++){sfx[j]=Quelle();sfx[j].clip=bank;}
   leserin=Quelle();start=AudioSettings.dspTime+.19;
   for(int i=0;i<4;i++)bahn[i].PlayScheduled(start);
   Wechsel(0);
 }
 static AudioClip Clip(string name){
   var c=Resources.Load<AudioClip>("Audio/"+name);if(!c)throw new Exception("Klang fehlt · "+name);return c;
 }
 double Schlag(double zeit)=>start+Math.Ceiling((zeit-start)/.75)*.75;
 void BruchBeginnen(){
   // Leave the new streams unopened in the atelier and the other chapters.
   if(!bahn[BruchAnfang]){
     for(int i=BruchAnfang;i<=Wind;i++){
       var a=bahn[i]=Quelle();a.loop=true;
       a.clip=Clip(i==Wind?"BruchWind":"Bruchcanto"+(i-BruchAnfang));
     }
     void Ruf(string key,float laut,double abstand)=>rufe.Add(key,(Clip("Bruch"+key),laut,abstand,0));
     Ruf("Glocke",.48f,2.1);Ruf("Schmiede",.66f,.42);Ruf("Fund",.48f,.19);
     // Fehlt eine der beiden Einzelaufnahmen, bleibt nur dieses Werkereignis stumm.
     // Der bisherige Menüklang enthält mehrere Schläge und bleibt eigenständig.
     void Werkton(string key){
        var clip=Resources.Load<AudioClip>("Audio/Bruch"+key);
        if(clip)rufe.Add(key,(clip,.66f,.42,0));
     }
     Werkton("Amboss");Werkton("Abschrecken");
     Ruf("Panzer",.55f,.105);Ruf("Hirsch",.76f,2.7);Ruf("Echse",.63f,1.42);Ruf("Fluegel",.57f,1.54);
   }
   // Sample the clock after loading. All stems start on the same DSP sample.
   bruchStart=Schlag(AudioSettings.dspTime+.19);
   for(int k=BruchAnfang;k<=Wind;k++)bahn[k].PlayScheduled(bruchStart);
 }
 void BruchBeenden(){
   for(int k=BruchAnfang;k<=Wind;k++){bahn[k].Stop();bahn[k].volume=ziel[k]=0;}
   bruchStart=-1;rufBis=0;
 }
 public void Wechsel(int stufe,int ort=0){
   if(stufe==art&&ort==kai&&mode!=-1)return;
   art=stufe;kai=ort;mode=1;
   double jetzt=AudioSettings.dspTime;
   bei=stufe>2||letzt>2||letzt<0?jetzt:Schlag(jetzt+.026);
   if(ImBruch){
     if(bruchStart<0)BruchBeginnen();
     bei=Math.Max(bei,bruchStart);
   }else if(bruchStart>jetzt)BruchBeenden();
   if(stufe>2){var s=bahn[stufe+1];s.Stop();s.time=0;s.volume=0;s.Play();if(pause)s.Pause();}
 }
 float stimmlage=1,sprechtempo=1;
 public float Aufnahmezeit=>leserin.clip&&text!=null?(float)leserin.timeSamples/leserin.clip.frequency:-1;
 internal Laut Silbe=>text==null||!leserin.clip?default:new Laut(Lesung,Aufnahmezeit);
 public void Spreche(string key,string untertitel="",float pitch=1){
  leserin.Stop();leserin.clip=Clip(key);stimmlage=pitch;leserin.pitch=pitch*sprechtempo;leserin.volume=stumm?0:stimme;leserin.Play();if(pause)leserin.Pause();text=untertitel;
 }
 public void Einzelbild(float sprung){
    if(leserin.clip&&text!=null){
       var c=leserin.clip;
       leserin.timeSamples=Min(c.samples-1,leserin.timeSamples+RoundToInt(sprung*stimmlage*c.frequency));
    }
 }
 public bool Pausiert=>pause;
 public string Lesung=>leserin.clip?leserin.clip.name:"";
 public void Ruhe(){if(leserin)leserin.Stop();text=null;}
 AudioSource Kanal(AudioClip clip,float laut,float pitch,float panorama){
   int i=wechsel++%sfx.Length;var e=sfx[i];e.Stop();
   if(e.clip!=clip)e.clip=clip;
   bruchPegel[i]=clip==bank?0:laut;
   e.panStereo=Clamp(panorama,-.86f,.86f);e.pitch=pitch;e.volume=Clamp01(laut*geraeusch);
   return e;
 }
 public void Bruch(string key,float laut=1,float pitch=1,float panorama=0){
   if(!ImBruch||stumm||geraeusch<=0||laut<=0||!rufe.TryGetValue(key,out var r))return;
   double jetzt=AudioSettings.dspTime;
   if(jetzt<r.frei)return;
   r.frei=jetzt+r.abstand;rufe[key]=r;
   // Keep the monster call audible when several weapons hit the same shell.
   pitch=Clamp(pitch,.5f,2);
   if(key=="Hirsch"||key=="Echse"||key=="Fluegel")rufBis=jetzt+r.clip.length/pitch;
   if(key=="Panzer"&&jetzt<rufBis)laut*=.7f;
   var e=Kanal(r.clip,r.laut*Clamp01(laut),pitch,panorama);
   e.timeSamples=0;e.PlayScheduled(jetzt+.016);
 }
 public void Effekt(string key,float laut=.66f,float pitch=1,float panorama=0){
   if(stumm||!teile.TryGetValue(key,out var clip))return;
   var e=Kanal(bank,laut,pitch,panorama);
   e.timeSamples=RoundToInt(clip.von*bank.frequency);
   double t=AudioSettings.dspTime+.016;
   e.PlayScheduled(t);e.SetScheduledEndTime(t+clip.dauer/pitch);
 }
 public void Tick(float dt,bool halt=false,float tempo=1){
   if(mode==1&&AudioSettings.dspTime>=bei){
     mode=2;letzt=art;
     bool aus=art>2||ImBruch;
     ziel[0]=aus?0:.673f;ziel[1]=aus?0:art==0?(kai==1?.49f:.728f):art==1?.471f:.344f;
     ziel[2]=aus?0:art==0?(kai==1?.063f:0):art==1?.753f:.828f;
     ziel[3]=aus?0:art==0?(kai==3?.133f:0):art==1?.117f:.728f;
     ziel[4]=art==3?.919f:0;ziel[5]=art==4?.89f:0;
     ziel[6]=!ImBruch?0:art==0?.92f:art==1?.74f:.64f;
     ziel[7]=!ImBruch||art==0?0:art==1?.85f:.77f;
     ziel[8]=ImBruch&&art==2?.91f:0;
     ziel[Wind]=ImBruch?(art==0?.19f:art==1?.27f:.31f):0;
   }
   if(tempo!=sprechtempo){sprechtempo=tempo;leserin.pitch=stimmlage*tempo;}
   if(halt!=pause){pause=halt;
    if(halt)leserin.Pause();else leserin.UnPause();
    for(int i=4;i<6;i++)if(halt)bahn[i].Pause();else bahn[i].UnPause();
   }
   leserin.volume=stumm?0:stimme;
   if(!leserin.isPlaying&&!halt)text=null;
   // A paused voice still owns the ducking slot even if isPlaying is false.
   bool spricht=text!=null&&leserin.clip&&(leserin.isPlaying||pause);
   bool ende=bruchStart>=0&&!ImBruch&&mode==2;
   for(int k=0;k<(bruchStart>=0?bahn.Length:BruchAnfang);k++){
     var a=bahn[k];bool tanz=k==4||k==5;
     float pegel=k==Wind?geraeusch:musik*.619f*(spricht?.44f:1f);
     float mix=stumm?0:ziel[k]*pegel*Kernpegel(k);
     if(tanz)a.pitch=tempo;
     if(!(tanz&&pause))a.volume=Lerp(a.volume,mix,1-Exp(-dt*(stumm?19:art>=3||tanz?4.6f:k==Wind?2.4f:spricht?6:1.55f)));
     if(tanz&&!pause&&mix==0&&ziel[k]==0&&a.volume<.0005f&&a.isPlaying&&mode==2)a.Stop();
     if(k>=BruchAnfang&&a.volume>=.0005f)ende=false;
   }
   if(ende)BruchBeenden();
   SchichtTick(dt,halt,spricht);
   for(int j=0;j<sfx.Length;j++){
     if(stumm){sfx[j].volume=0;bruchPegel[j]=0;continue;}
     if(bruchPegel[j]<=0)continue;
     var e=sfx[j];
     if(!ImBruch)bruchPegel[j]*=Exp(-dt*8);
     e.volume=Clamp01(bruchPegel[j]*geraeusch);
     if(bruchPegel[j]<.0005f){e.Stop();bruchPegel[j]=0;}
   }
 }
 public void Dispose(){Daten.Entferne(ort);}
}
}
