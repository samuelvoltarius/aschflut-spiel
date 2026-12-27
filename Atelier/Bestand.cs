using System;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
namespace Aschflut {
public partial class Ablauf {
 sealed class Proben:IDisposable {
  readonly int w,h,n;readonly Texture2D blatt;readonly RenderTexture feld;
  public Proben(int w,int h,int nx,int ny) {
    this.w=w;this.h=h;n=nx;
    blatt=new Texture2D(w*nx,h*ny,TextureFormat.RGB24,false,false);
    feld=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,2);
  }
  public void Bild(Camera cam,int i) {
    var vorher=RenderTexture.active;var alt=cam.targetTexture;
    cam.targetTexture=feld;cam.Render();RenderTexture.active=feld;
    blatt.ReadPixels(new Rect(0,0,w,h),w*(i%n),blatt.height-h*(1+i/n),false);
    cam.targetTexture=alt;RenderTexture.active=vorher;
  }
  // Number of pixels with an observable difference to the first
  // image of this row. Read only the render target, never resample it.
  public int Abweichung(int spalte){
    int zaehler=0;var f=blatt.GetRawTextureData<byte>();int stride=blatt.width*3;
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
       int i=y*stride+3*x,j=i+3*w*spalte;
       if(Math.Abs(f[i]-f[j])+Math.Abs(f[i+1]-f[j+1])+Math.Abs(f[i+2]-f[j+2])>=18)zaehler++;
    }
    return zaehler;
  }
  public void Referenz(string datei,int i) {
    var pic=new Texture2D(2,2,TextureFormat.RGB24,false,false);
    try{
     if(!pic.LoadImage(File.ReadAllBytes(datei))||pic.width!=w||pic.height!=h)
        throw new InvalidDataException("Bildmaße der Referenz "+datei);
     blatt.SetPixels32(w*(i%n),blatt.height-h*(1+i/n),w,h,pic.GetPixels32());
    }finally{Daten.Entferne(pic);}
  }
  public void Sichern(string name) {
    blatt.Apply();File.WriteAllBytes(Path.Combine(report,name+".png"),blatt.EncodeToPNG());Log("Tafel "+name);
  }
  public void Dispose(){RenderTexture.ReleaseTemporary(feld);Daten.Entferne(blatt);}
 }
 IEnumerator Bestand(){
  saal=new Saal(cam,strahlen);spiegel=saal.spiegel;
  StudioLicht(1.542f);saal.Tick(0);
  if(!Flag("--nurhaar")){
   using(var tafel=new Proben(180,180,6,6)){
    for(int id=3;id<rollen.catalogue.Length;id++){
      var r=Darsteller(id);var g=r.Setze();
      g.Schatten(spiegel);g.kopf?.Binde(spiegel,true);
      var probe=g.kopf?.hof.r.gelenke??g.knoten;
      var z=r.satz;
      var c=new Vector3(z.center[0],z.center[1],-z.center[2]);
      Blick(c,.25f,.37f,2.4f*Mathf.Max(z.width,z.height));StudioLicht(.45f);
      g.ort.rotation=Quaternion.identity;
      int bewegt=0;
      foreach(var clip in z.clips){
        g.Spiele(clip.name,0);
        var zuvor=probe.Select(k=>k.localToWorldMatrix).ToArray();
        bool anders=false;
        for(int i=1;i<=5;i++){
          g.Spiele(clip.name,clip.duration*.173f*i);
          for(int b=0;b<probe.Length;b++){
           var m=probe[b].localToWorldMatrix;
           Check(!float.IsNaN(m.determinant),id+" ungültige Knochenmatrix");
           if(m!=zuvor[b])anders=true;
          }
        }
        if(anders)bewegt++;else Log("Statisch "+id+" · "+clip.name);
      }
      Log("Rolle "+id+" "+rollen.catalogue[id].name+" bewegt "+bewegt+"/"+z.clips.Length);
      g.Spiele(id<6?"greet":"action",.417f,.1f);
      spiegel.Tick();yield return null;
      tafel.Bild(cam,id-3);
      if(g.kopf!=null){
         Check(g.kopf.haar.menge>0&&bewegt==z.clips.Length,"Film und sichtbare Gelenke "+id);
         Log("Gastrig "+id+" · "+probe.Length+" Gelenke · "+g.kopf.haar.menge+" Haare");
      }
      g.Zeige(false);g.Dispose();
      spiegel.Tick();
      if(id%4==0)yield return null;
    }
    tafel.Sichern("Rollen");
   }
  }
  for(int id=0;id<3;id++){
    if(!Flag("--alle")&&id!=1)continue;
    Besetze(id,true);held.ort.rotation=Quaternion.Euler(0,180,0);
    held.Pose("ruhe",1.542f,.01f,true,0);held.zeit=1.542f;saal.Tick(Sohlen());
    Blick(held.rig.Kopf+Vector3.up*.016f-Vector3.forward*.032f,.024f,-.511f,.668f);
    spiegel.Tick();yield return null;
    if(id==1){
      using(var b=new Proben(365,412,3,2)){
       int j=0;
       foreach(int m in new[]{-1,1,2,4,6,0}){
         held.haar.pruefmaske=m;b.Bild(cam,j++);
         Log("Fasernmaske "+m+" · "+held.haar.menge);
       }
       b.Sichern("Fasern");
      }
      held.haar.pruefmaske=-1;
    }
    if(Flag("--nurhaar"))continue;
    var lines=new List<string>{"clip,t,rootY,handL,handR,footL,footR,shoe,skin"};
    var m1=new Mesh();var rig=held.rig;
    var f=held.teile.OfType<SkinnedMeshRenderer>().Where(q=>q.name.Contains("Sandale")||q==rig.beine).ToArray();
    int row=0;
    for(int start=0;start<rig.mass.clips.Length;start+=5){
     using(var b=new Proben(158,220,6,5)){
      for(int index=start;index<Math.Min(start+5,rig.mass.clips.Length);index++){
       var clip=rig.mass.clips[index];
       for(int j=0;j<6;j++){
        float t=clip.duration*(j+.16f)/6;
        held.Pose(clip.name,t,.01666f,false,0);
        float shoe=100,skin=100;
        foreach(var q in f){
         q.BakeMesh(m1,true);var mat=q.transform.localToWorldMatrix;
         foreach(var v in m1.vertices){
          float y=mat.MultiplyPoint3x4(v).y;
          if(q==rig.beine)skin=Mathf.Min(skin,y);else shoe=Mathf.Min(shoe,y);
         }
        }
        lines.Add(clip.name+","+string.Join(",",new[]{t,rig.hoehe,rig.Welt("hand_l").y,rig.Welt("hand_r").y,rig.Welt("foot_l").y,rig.Welt("foot_r").y,shoe,skin}.Select(x=>x.ToString("F5",CultureInfo.InvariantCulture))));
        Blick(new Vector3(0,.91f+rig.hoehe,0),.043f,.24f,4.264f);
        spiegel.Tick();yield return null;b.Bild(cam,(index-start)*6+j);
       }
       row++;yield return null;
      }
      b.Sichern("Ablauf"+id+"-"+start);
     }
    }
    Destroy(m1);
    File.WriteAllLines(Path.Combine(report,"Stand"+id+".csv"),lines);
    Log("Heldin "+id+" · "+row+" Bewegungen geprüft");
  }
  Log("Bestandsmessung beendet");Application.Quit(0);
 }
}
}
