using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.Linq;
namespace Aschflut {
public sealed class Beleuchtung:IDisposable {
 public readonly Light sonne;public readonly Camera cam;
 public readonly GameObject pivot;
 readonly Vector4[] pos=new Vector4[24],power=new Vector4[24];
 public bool hafen,bruch;
 Material panorama,abend;
 Material alterHimmel;
 public void PassEnde(){
   werklichter.Clear();bruch=false;
   Shader.SetGlobalFloat("_Bruch",0);
   Shader.SetGlobalFloat("_Gewitter",0);
   if(panorama&&RenderSettings.skybox==panorama)RenderSettings.skybox=alterHimmel;
   if(cam){cam.clearFlags=CameraClearFlags.SolidColor;cam.farClipPlane=148f;}
   QualitySettings.shadowDistance=48;
   QualitySettings.shadowCascades=2;
 }
 public static Color Farbwert(float r,float g,float b)=>new Color(r,g,b,1);
 public Beleuchtung(Camera c){
  cam=c;
  Shader.SetGlobalTexture("_Historisch",Resources.Load<Cubemap>("Raum/old_hall_1k"));
  Shader.SetGlobalTexture("_Salon",Resources.Load<Texture2D>("Raum/ballroom_2k"));
  pivot=Daten.Gruppe("Licht der Gezeiten");
  var o=Daten.Gruppe("Studiolicht",pivot.transform);sonne=o.AddComponent<Light>();
  sonne.type=LightType.Directional;sonne.shadows=LightShadows.Soft;sonne.shadowStrength=.87f;
  sonne.shadowBias=.075f;sonne.shadowNormalBias=.285f;sonne.shadowNearPlane=.15f;
  sonne.shadowResolution=LightShadowResolution.VeryHigh;sonne.shadowCustomResolution=3072;
  RenderSettings.sun=sonne;RenderSettings.ambientMode=AmbientMode.Trilight;
  RenderSettings.ambientIntensity=1f;
  QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowDistance=48;
  QualitySettings.shadowCascades=2;QualitySettings.shadowCascade2Split=.44f;
  QualitySettings.shadowProjection=ShadowProjection.StableFit;QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
  cam.clearFlags=CameraClearFlags.SolidColor;
  cam.allowHDR=true;cam.allowMSAA=true;cam.nearClipPlane=.065f;cam.farClipPlane=148;
  cam.renderingPath=RenderingPath.Forward;cam.fieldOfView=29;
 }
 // Farben von Himmel, Dunst und Sonne. Die Sonnenstärke bleibt beim Wetter: die Tageszeit dunkelt nur die
 // Lichtfarbe, die Unity im Gammaraum mit der Stärke malnimmt.
 void Tageswerte(Tageslicht x){
  Shader.SetGlobalVector("_DunstNah",x.nah);
  Shader.SetGlobalVector("_DunstSonne",new Vector4(x.sonnenhof.x,x.sonnenhof.y,x.sonnenhof.z,x.nebel));
  if(!bruch)return;
  Shader.SetGlobalVector("_TopLight",x.oben);Shader.SetGlobalVector("_BottomLight",x.unten);Shader.SetGlobalVector("_FogWater",x.fern);
  var r=x.richtung.normalized;
  Shader.SetGlobalVector("_HimmelRichtung",new Vector4(r.x,r.y,r.z,x.nacht));
  Shader.SetGlobalVector("_HimmelTon",x.ton);Shader.SetGlobalVector("_HimmelSchein",x.schein);
  RenderSettings.ambientSkyColor=Farbwert(x.oben.x,x.oben.y,x.oben.z).gamma;
  RenderSettings.ambientEquatorColor=Farbwert(x.oben.x*.71f,x.oben.y*.52f,x.oben.z*.456f).gamma;
  RenderSettings.ambientGroundColor=Farbwert(x.unten.x,x.unten.y,x.unten.z).gamma;
  float k=Mathf.LinearToGammaSpace(x.kraft);
  sonne.color=new Color(x.farbe.r*k,x.farbe.g*k,x.farbe.b*k);
 }
 public float ortsfeuer=1; // 0 löscht Laternen und Feuer der Umgebung, nur Szenen ändern den Wert
 public Lichtschrift zauber; // laufende Zauber leuchten die Umgebung kurz an
 Satz.Feuer[] nearby;int[] order;float[] range;float next=-200;
 public void Szene(bool port,Satz.Feuer[] lights,bool pass=false,bool untertage=false){
  if(bruch&&!pass)PassEnde();
  if(untertage){if(abend&&RenderSettings.skybox==abend)RenderSettings.skybox=alterHimmel;cam.clearFlags=CameraClearFlags.SolidColor;}
  else if(!pass){
     if(!abend)abend=new Material(Daten.Effekt("Abendhimmel"));
     if(RenderSettings.skybox!=abend){alterHimmel=RenderSettings.skybox;RenderSettings.skybox=abend;}
     cam.clearFlags=CameraClearFlags.Skybox;
  }
  bruch=pass;Shader.SetGlobalFloat("_Bruch",bruch?1:0);
  if(pass){
     if(!panorama){
        panorama=new Material(Daten.Effekt("Himmelsgrat"));
        panorama.SetTexture("_Bild",Resources.Load<Texture2D>("Raum/kloppenheim_06_2k"));
     }
     if(RenderSettings.skybox!=panorama)alterHimmel=RenderSettings.skybox;
     RenderSettings.skybox=panorama;
     cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=620f;
     QualitySettings.shadowDistance=69;QualitySettings.shadowCascades=4;
     QualitySettings.shadowCascade4Split=new Vector3(.112f,.269f,.54f);
  }
  UnityEngine.Rendering.GraphicsSettings.lightsUseLinearIntensity=false;hafen=port;nearby=lights??Array.Empty<Satz.Feuer>();
  order=new int[nearby.Length];range=new float[nearby.Length];next=-100f;
  Shader.SetGlobalFloat("_Port",port?1:0);
  Tageswerte(Tageslicht.Tag);
  Vector3 sky=port?new Vector3(.219f,.3f,.409f):new Vector3(.079f,.128f,.194f);
  Vector3 low=port?new Vector3(.041f,.029f,.034f):new Vector3(.026f,.017f,.028f);
  Vector3 fog=port?new Vector3(.071f,.146f,.218f):new Vector3(.019f,.044f,.070f);
  if(pass){
     sky=new Vector3(.275f,.367f,.474f);low=new Vector3(.081f,.063f,.07f);
     fog=new Vector3(.192f,.256f,.332f);
  }
  if(untertage){sky=new Vector3(.125f,.165f,.195f);low=new Vector3(.075f,.062f,.056f);fog=new Vector3(.012f,.024f,.032f);}
  cam.backgroundColor=Farbwert(fog.x,fog.y,fog.z).gamma;
  Shader.SetGlobalVector("_TopLight",sky);Shader.SetGlobalVector("_BottomLight",low);Shader.SetGlobalVector("_FogWater",fog);
  RenderSettings.ambientSkyColor=Farbwert(sky.x,sky.y,sky.z).gamma;
  RenderSettings.ambientEquatorColor=Farbwert(.195f,.19f,.216f).gamma;
  RenderSettings.ambientGroundColor=Farbwert(low.x,low.y,low.z).gamma;
  sonne.color=port?new Color(1f,.827f,.606f):new Color(.589f,.747f,1f);
  sonne.intensity=port?2.084f:.982f;
  if(pass){Tageswerte(Tageslicht.Tag);sonne.intensity=2.14f;}
 }
 // Die handgezeichneten Shader erwarten die Lichtliste der Spielwelt.
 // Nur die vier nächsten eingeschalteten Ortslichter belegen bestehende Plätze.
 readonly System.Collections.Generic.List<Light> werklichter=new System.Collections.Generic.List<Light>(32);
 readonly int[] nachbar=new int[4]; readonly float[] abstand=new float[4];
 public void Ortlicht(Light kerze){if(kerze&&!werklichter.Contains(kerze))werklichter.Add(kerze);}
 void OrtslichtEintragen(float t,Vector3 ziel,ref int count){
  int num=0;
  for(int j=werklichter.Count-1;j>=0;j--){
   var lampe=werklichter[j];
   if(!lampe){werklichter.RemoveAt(j);continue;}
  }
  for(int j=0;j<werklichter.Count;j++){
   var lampe=werklichter[j];if(!lampe.isActiveAndEnabled)continue;
   float d=(lampe.transform.position-ziel).sqrMagnitude;if(d>400f)continue;
   int slot=0;while(slot<num&&abstand[slot]<=d)slot++;
   if(slot>=nachbar.Length)continue;
   num=Mathf.Min(nachbar.Length,num+1);
   for(int k=num-1;k>slot;k--){nachbar[k]=nachbar[k-1];abstand[k]=abstand[k-1];}
   nachbar[slot]=j;abstand[slot]=d;
  }
  for(int j=0;j<num&&count<pos.Length;j++){
   var l=werklichter[nachbar[j]];var p=l.transform.position;var c=l.color;
   float ruhig=.96f+.056f*Mathf.Sin(10.73f*t+p.x)+.026f*Mathf.Cos(15.7f*t+p.z);
   float helligkeit=l.intensity*ruhig*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((abstand[j]-144f)/256f)));
   pos[count]=new Vector4(p.x,p.y,p.z,1f/Mathf.Max(.12f,l.range*l.range));
   power[count++]=new Vector4(c.r,c.g,c.b,0)*(helligkeit*ortsfeuer);
  }
 }
 public void Tick(float t,Vector3 ziel){
  Shader.SetGlobalFloat("_Clock",t);
  Shader.SetGlobalFloat("_Sea",Gebiet.Pegel(t));
  var dir=hafen?new Vector3(-.69f+.12f*Mathf.Cos(.015f*t),.58f+.11f*Mathf.Cos(.017f*t),.77f):new Vector3(-.57f,.82f,.66f);
  float nacht=0;
  if(bruch){var tag=Tageslicht.Bei(Tageslicht.Phase(t));dir=tag.richtung;nacht=tag.nacht;Tageswerte(tag);}
  sonne.transform.rotation=Quaternion.LookRotation(-dir);
  if(!bruch){var r=dir.normalized;Shader.SetGlobalVector("_HimmelRichtung",new Vector4(r.x,r.y,r.z,0));}
  if(t>next||t<next-.37f){
   for(int i=0;i<nearby.Length;i++){order[i]=i;range[i]=(nearby[i].Ort-ziel).magnitude-nearby[i].radius*.27f;}
   Array.Sort(range,order);next=t+.25f;
  }
  int n=0;
  pos[n]=ziel+new Vector3(.733f,2.4f,-1.167f);pos[n].w=.027f;power[n++]=new Vector4(2.81f,1.968f,1.55f,0)*(bruch?.31f-.12f*nacht:hafen?.32f:1);
  OrtslichtEintragen(t,ziel,ref n);
  if(zauber!=null)foreach(var z in zauber.leuchten){
   if(n>=pos.Length)break;
   pos[n]=z.ort;pos[n].w=1f/Mathf.Max(.12f,z.weit*z.weit);power[n++]=z.kraft;
  }
  foreach(int i in order){
   if(n>=pos.Length)break;
   var f=nearby[i];pos[n]=f.Ort;pos[n].w=1f/Mathf.Max(.12f,f.radius*f.radius);
   float flamme=1f+f.wave*(Mathf.Sin(t*12.23f+f.x)+.61f*Mathf.Sin(t*16.1f+f.z)+.48f*Mathf.Cos(t*22.2f+f.y));
   power[n++]=Daten.V(f.c)*f.power*flamme*ortsfeuer*(bruch?2.4f:hafen?1.77f:3.26f);
  }
  Shader.SetGlobalVectorArray("_Point",pos);Shader.SetGlobalVectorArray("_Power",power);Shader.SetGlobalInt("_Amount",n);
 }
 public void Dispose(){if(abend&&RenderSettings.skybox==abend)RenderSettings.skybox=null;Daten.Entferne(abend);Daten.Entferne(panorama);Daten.Entferne(pivot);}
}
}
