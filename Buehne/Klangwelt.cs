using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O71: Klang je Ort und Tageszeit mit weichen Übergängen, einzelne Tierstimmen und die nahende Flut.
// Alle Klänge kommen aus Tonwerk. Laub, Raben und Ufer bleiben in Klanglaub, Amboss und Abschrecken in Schmiedewacht.
public sealed class Klangwelt:IDisposable {
 public struct Umgebung {
  public int gebiet;public Vector2 ort;public float hell,wald,dorf,schmiede,mahlen,brandung,unterTage,regen,schutz,waerme,wind,strudel;public bool ufer,daemmert,winter,schmiedWach;
 }
 enum Bett { Wald,Grillen,Dorf,Glut,Mahlstein,Brandung,Stollen,Regen,Grollen,Wasser,Anzahl }
 static readonly string[] name={"wald","grillen","dorf","glut","mahlstein","brandung","stollen","regen","flutgrollen","flutwasser"};
 // Zeitkonstante der Übergänge in s: Orte gehen langsam ineinander über, das Wasser kommt schneller.
 static readonly float[] traege={2.2f,3.5f,2.6f,1.4f,1.1f,2.2f,1.8f,2.4f,1.1f,.7f};
 readonly GameObject wurzel;readonly AudioSource[] bett=new AudioSource[(int)Bett.Anzahl],stimme=new AudioSource[8];
 readonly float[] pegel=new float[(int)Bett.Anzahl],ziel=new float[(int)Bett.Anzahl],seite=new float[(int)Bett.Anzahl];
 readonly float[] stimmpegel=new float[8];readonly bool[] stimmtier=new bool[8];
 readonly System.Random zufall=new System.Random(71);
 float naechstesTier=2,naechsterTropfen=1,glocke=.4f,leben=1,grollen;int zweitschlag;float zweitRest;bool beendet;
 public int Glocken{get;private set;} public int Tiere{get;private set;} public string LetztesTier{get;private set;}="";
 public float Leben=>leben;public float Grollen=>grollen;
 public float Pegel(string n)=>pegel[Array.IndexOf(name,n)];
 public bool Bereit{get{foreach(string n in name)if(!Tonlager.Clip(n))return false;return true;}}
 public Klangwelt(Transform eltern){
  wurzel=Daten.Gruppe("Klangwelt",eltern);Tonlager.Beginne();
  for(int i=0;i<bett.Length;i++){bett[i]=Quelle();bett[i].loop=true;bett[i].priority=i>=(int)Bett.Grollen?20:160;}
  for(int i=0;i<stimme.Length;i++)stimme[i]=Quelle();
 }
 AudioSource Quelle(){var a=wurzel.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;a.dopplerLevel=0;a.volume=0;return a;}
 float Z(float a,float b)=>Lerp(a,b,(float)zufall.NextDouble());
 // Kurzer Einzelklang. tier: verstummt mit dem Leben, sobald die Flut naht.
 bool Einzeln(string n,float laut,float pan,float pitch,bool tier){
  var c=Tonlager.Clip(n);if(!c)return false;int i=-1;for(int k=0;k<stimme.Length;k++)if(!stimme[k].isPlaying){i=k;break;}
  if(i<0){if(tier)return false;i=0;for(int k=1;k<stimme.Length;k++)if(stimmpegel[k]<stimmpegel[i])i=k;}
  var a=stimme[i];a.Stop();a.clip=c;a.pitch=pitch;a.panStereo=Clamp(pan,-.85f,.85f);stimmpegel[i]=laut;stimmtier[i]=tier;a.volume=0;a.priority=tier?170:10;a.Play();return true;
 }
 static float Seite(Transform cam,Vector3 hin)=>Vector3.Dot(hin,cam.right)/Max(2,hin.magnitude);
 // Im Kampf treten Wald und Dorf zurück, damit Trommel und Treffer Platz haben; die Flut bleibt immer hörbar.
 public float Kampf{get;set;}public bool Rede{get;set;}float gedraenge,rede=1;
 public void Tick(Fahrt f,Camera kamera,float dt,float laut,Umgebung u,Flutlage flut){
  if(beendet||!wurzel||!kamera)return;Tonlager.Schritt();var cam=kamera.transform;dt=Clamp(dt,0,.2f);
  float nacht=1-u.hell,frei=1-u.unterTage,innen=1-.72f*u.schutz;
  // Stille vor der Flut: rasch weg, danach nur zögernd wieder da.
  float lebt=Flutklang.Leben(flut);leben=MoveTowards(leben,lebt,dt*(lebt<leben?.55f:.07f));
  float ruhe=.3f+.7f*leben;gedraenge=MoveTowards(gedraenge,Min(1,Kampf*1.6f),dt*.6f);rede=MoveTowards(rede,Rede?.5f:1,dt*1.5f);
  float g=Flutklang.Grollen(flut);grollen=Lerp(grollen,g,1-Exp(-dt*(g>grollen?2.2f:.4f)));
  ziel[(int)Bett.Wald]=u.gebiet==2?frei*innen*ruhe*(.10f+.42f*u.wald)*(.75f+.12f*Min(3,u.wind)):0;
  ziel[(int)Bett.Grillen]=u.gebiet==2&&!u.winter?frei*innen*leben*nacht*(1-Clamp01(u.regen*1.6f))*InverseLerp(-5,8,u.waerme)*(.20f-.08f*u.dorf):0;
  ziel[(int)Bett.Dorf]=u.gebiet==2?frei*innen*leben*u.dorf*(.05f+.33f*u.hell)*(1-.45f*Clamp01(u.regen)):0;
  ziel[(int)Bett.Glut]=frei*u.schmiede*(u.schmiedWach?.40f:.10f)*(1-.6f*Flutklang.Wasser(flut));
  ziel[(int)Bett.Mahlstein]=u.mahlen*.34f*leben;
  ziel[(int)Bett.Brandung]=u.brandung*ruhe;
  ziel[(int)Bett.Stollen]=u.unterTage*.55f;
  ziel[(int)Bett.Regen]=frei*Clamp01(u.regen)*(1-.55f*u.schutz)*.50f;
  ziel[(int)Bett.Grollen]=g;
  ziel[(int)Bett.Wasser]=Max(Flutklang.Wasser(flut),u.strudel);
  var von=flut.von.HasValue&&f!=null?Seite(cam,f.g.Szene(flut.von.Value)-cam.position):0;
  seite[(int)Bett.Grollen]=.35f*von;seite[(int)Bett.Wasser]=.5f*von*(1-flut.stand);
  for(int i=0;i<bett.Length;i++){
   var a=bett[i];float t=traege[i];pegel[i]=Lerp(pegel[i],ziel[i],1-Exp(-dt/t));if(pegel[i]<.0006f&&ziel[i]<=0)pegel[i]=0;
   float v=Clamp01(pegel[i]*laut*rede*(i==(int)Bett.Grollen||i==(int)Bett.Wasser?1:1-.5f*gedraenge));if(v<=0){if(a.isPlaying)a.Stop();a.volume=0;continue;}
   if(!a.isPlaying){var c=Tonlager.Clip(name[i]);if(!c)continue;a.clip=c;a.volume=0;a.Play();a.timeSamples=zufall.Next(c.samples);}
   a.volume=v;a.panStereo=Lerp(a.panStereo,seite[i],1-Exp(-dt*3));
  }
  for(int i=0;i<stimme.Length;i++)if(stimme[i].isPlaying)stimme[i].volume=Clamp01(stimmpegel[i]*laut*(stimmtier[i]?SmoothStep(0,1,leben*1.4f):1));
  if(laut<=0||dt<=0)return;
  Laeuten(f,cam,dt,flut);
  if(u.unterTage>.3f&&(naechsterTropfen-=dt)<=0){naechsterTropfen=Z(.7f,3.4f);Einzeln("tropfen"+zufall.Next(3),u.unterTage*Z(.10f,.26f),Z(-.8f,.8f),Z(.86f,1.12f),false);}
  Tierstimmen(cam,dt,u,frei*innen);
 }
 void Laeuten(Fahrt f,Transform cam,float dt,Flutlage flut){
  float abstand=Flutklang.Glocke(flut);
  if(zweitschlag>0&&(zweitRest-=dt)<=0){zweitschlag=0;Glockenschlag(f,cam,flut,.55f);}
  if(abstand<=0){glocke=.4f;return;}
  if((glocke-=dt)>0)return;glocke=abstand;Glockenschlag(f,cam,flut,1);zweitschlag=1;zweitRest=Min(1.15f,abstand*.42f);
 }
 void Glockenschlag(Fahrt f,Transform cam,Flutlage flut,float anteil){
  float pan=0,nah=.8f;if(f!=null&&f.g.Bruch&&f.g.shrines.Length>7){var hin=f.g.Szene(f.g.shrines[7].P,3)-cam.position;pan=.6f*Seite(cam,hin);nah=1/(1+Max(0,hin.magnitude-12)/85);}
  if(Einzeln("flutglocke",flut.kraft*anteil*(.24f+.46f*nah),pan,anteil<1?.944f:1,false))Glocken++;
 }
 void Tierstimmen(Transform cam,float dt,Umgebung u,float offen){
  if(u.gebiet!=2||(naechstesTier-=dt)>0)return;
  if(leben<.85f){naechstesTier=1.5f;return;}
  bool nacht=u.hell<.12f;float nass=Clamp01(u.regen*1.4f);
  naechstesTier=nacht?Z(9,24):u.daemmert?Z(1.4f,3.6f):Z(3.2f,8.5f);naechstesTier*=(1+2.2f*nass)*(u.winter?2.4f:1)*(1.35f-.5f*u.wald);
  if(offen<.25f||zufall.NextDouble()<nass*.6f)return;
  string wer;float grund;
  if(nacht){if(u.ufer&&u.waerme>8&&zufall.NextDouble()<.6f){wer="frosch"+zufall.Next(2);grund=.24f;naechstesTier*=.35f;}else{if(u.dorf>.7f&&zufall.NextDouble()<.5f)return;wer="kauz"+zufall.Next(2);grund=.15f;}}
  else if(u.winter||zufall.NextDouble()<.34f){wer="meise"+zufall.Next(2);grund=.085f;}
  else if(u.daemmert||zufall.NextDouble()<.55f){wer="amsel"+zufall.Next(3);grund=.13f;}
  else{wer="fink"+zufall.Next(2);grund=.10f;}
  float d=Z(7,38);if(Einzeln(wer,grund*offen/(1+d*d/520)*(.7f+.5f*u.wald),Z(-.85f,.85f),Z(.94f,1.06f),true)){Tiere++;LetztesTier=wer;}
 }
 public void Dispose(){if(beendet)return;beendet=true;Daten.Entferne(wurzel);}
}
public partial class Ablauf {
 Klangwelt klangwelt;Klangwelt.Umgebung umgebung;float umgebungBis;Fahrt umgebungFahrt;readonly List<Hain.Baumstelle> klangBaeume=new List<Hain.Baumstelle>();
 static float Naehe(Vector2 a,Vector2 b,float nah,float fern){float d=Vector2.Distance(a,b);return (1-SmoothStep(0,1,InverseLerp(fern*.55f,fern,d)))/(1+Pow(Max(0,d-nah)/Max(1,nah*1.6f),2));}
 // Ort und Umgebung zweimal je Sekunde, das genügt den langsamen Blenden.
 void UmgebungLesen(Fahrt f){
  if(umgebungFahrt==f&&uiZeit<umgebungBis&&uiZeit>umgebungBis-1)return;umgebungFahrt=f;umgebungBis=uiZeit+.5f;
  var q=f.p.ort;var g=f.g;var u=new Klangwelt.Umgebung{gebiet=g.id,ort=q};
  if(g.Bruch){
   klangBaeume.Clear();hain?.SammleBaeume(q,15,klangBaeume,14);u.wald=Clamp01(klangBaeume.Count/12f);
   u.dorf=1-SmoothStep(0,1,InverseLerp(16,48,Vector2.Distance(q,g.zones[0].P)));
   // Das Glutbett liegt dort, wo der Schmied steht; er ist auch ohne gegründete Dorfwirtschaft da.
   if(schmiedewacht!=null&&schmiedewacht.SchmiedAktiv&&schmiedewacht.SchmiedOrt)u.schmiede=Naehe(q,Karte(schmiedewacht.SchmiedOrt.position),3,26);
   if(f.KornVorgang(Fahrt.MuellerPerson)!=null)u.mahlen=Naehe(q,f.Wirtschaft.Platz(1),2.5f,20);
   u.schmiedWach=!f.DorfNacht;
   // Nächstes Wasser rundum: Es gibt dem Ufer Lautstärke und Seite, statt einer festen Linie auf der Karte.
   {var seite=Vector2.zero;float nah=0;for(int i=0;i<10;i++){var r=Fahrt.Richtung(i*PI/5);for(int k=0;k<4;k++){float d=2+k*3.6f;if(Wasserreise.Tiefe(g,q+r*d)<=.05f)continue;float w=1-d/16;nah=Max(nah,w);seite+=r*w;break;}}
    if(g.karst!=null&&g.karst.Drin(q))nah=0;u.ufer=nah>0;if(klanglaub!=null){klanglaub.Wassernaehe=nah;klanglaub.Wasserort=g.Szene(q+(seite.sqrMagnitude>.01f?seite.normalized*8:Vector2.zero));}}
   u.unterTage=g.karst!=null&&g.karst.Drin(q)?1:0;u.schutz=f.DorfHimmel==null?0:1-Clamp01(f.DorfHimmel(q));
   u.winter=Weltzeit.Zeit(f.k.zeit)==Jahreszeit.Winter;
  }else if(g.Meer)u.brandung=.30f+.22f*InverseLerp(-.72f,.67f,f.Pegel);
  else if(g.Muehle){u.unterTage=.8f;if(g.hochwasser)u.strudel=.10f+.34f*Naehe(q,new Vector2(0,17),6,60);else u.strudel=.05f;}
  else u.unterTage=.45f;
  umgebung=u;
 }
 void KlangweltTick(Fahrt f,float dt){
  if(ton.stumm&&klangwelt==null)return; // Stumme Läufe rechnen keine Klänge.
  klangwelt??=new Klangwelt(bau.ort);UmgebungLesen(f);
  var u=umgebung;u.hell=f.g.Bruch?Weltzeit.Helligkeit(f.k.zeit):1;u.daemmert=f.g.Bruch&&u.hell>=.12f&&u.hell<.88f;u.regen=u.gebiet==0||u.gebiet==3?0:bodenRegen;u.waerme=draussen.temperatur;u.wind=draussen.wind;
  if(szene!=null&&Szenenbild!=null&&Szenenbild.leer){u.dorf=0;u.mahlen=0;u.schmiede=0;} // Die Leute sind geflohen.
  var flut=FlutImSpiel();klangwelt.Kampf=f==null?0:Kampfspannung(f);klangwelt.Rede=ton.Spricht;klangwelt.Tick(f,cam,dt,ton.stumm?0:ton.geraeusch,u,flut);
  ton.Flut=Max(Flutklang.Grollen(flut),Flutklang.Wasser(flut));
 }
 // Während der Stille vor der Flut rufen auch die Raben nicht.
 bool KlangStille=>klangwelt!=null&&klangwelt.Leben<.8f;
 void KlangweltEnde(){klangwelt?.Dispose();klangwelt=null;umgebungFahrt=null;if(ton!=null)ton.Flut=ton.Spannung=0;}
}
}
