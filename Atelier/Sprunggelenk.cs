using System;
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace Aschflut {
// Per-side area loss, measured before correcting the pose. Keep relaxed
// geometry exactly as authored and leave the midsoles out of the fit.
public sealed partial class BeinAtlas {
 sealed class Sprunggelenk {
   static readonly Sprunggelenk[] formen=new Sprunggelenk[3];
   public static Sprunggelenk Hole(int id,int n)=>formen[id]??=new Sprunggelenk(id,n);
   public readonly int[] ring,zentrum,bezug;
   public readonly float[] anteil,soll;
   public readonly int breite;
   Sprunggelenk(int id,int n){
     using var file=new BinaryReader(File.OpenRead(Mass.Pfad($"Spann{id}.bin")));
     if(file.ReadInt32()!=8301||file.ReadInt32()!=n)throw new InvalidDataException("Muster am Sprunggelenk passt nicht");
     int t=file.ReadInt32(),m=file.ReadInt32();breite=file.ReadInt32();
     if(t<=0||t>50000||m<=0||m>n||breite!=80)throw new InvalidDataException("Sprunggelenk · Umfang");
     void Fuelle(Array v){int count=v.Length*4;Buffer.BlockCopy(file.ReadBytes(count),0,v,0,count);}
     Fuelle(ring=new int[t*3]);Fuelle(soll=new float[t]);
     Fuelle(zentrum=new int[m]);Fuelle(anteil=new float[m]);Fuelle(bezug=new int[m*breite]);
     foreach(int i in ring)if((uint)i>=(uint)n)throw new InvalidDataException("Sprunggelenk · Dreieck");
     foreach(int i in zentrum)if((uint)i>=(uint)n)throw new InvalidDataException("Sprunggelenk · Mitte");
     foreach(int i in bezug)if((i&65535)>=n)throw new InvalidDataException("Sprunggelenk · Einfluss");
   }
   public Vector2 Druck(Vector3[] p,Vector3[] rest){
     float l=1,r=1;
     for(int j=0;j<soll.Length;j++){
       int i=ring[j*3];var a=p[i];
       var d=Vector3.Cross(p[ring[j*3+1]]-a,p[ring[j*3+2]]-a);
       float f=d.sqrMagnitude*soll[j];
       if(rest[i].x>0)l=Min(f,l);else r=Min(f,r);
     }
     return new Vector2(S(.331f,.131f,Sqrt(l)),S(.331f,.131f,Sqrt(r)));
   }
 }
 readonly Sprunggelenk gelenk;
 Vector2 stauchung;
 void Fussgelenk(Matrix4x4[] m){
    if(stauchung.sqrMagnitude<=1e-10f)return;
    var ids=gelenk.zentrum;
    if(StoffKern.an){
      StoffKern.Sprung(m,binde,imBein,this,aktuell,ids,gelenk.anteil,gelenk.bezug,gelenk.breite,stauchung,ober);
      return;
    }
    for(int j=0;j<ids.Length;j++){
      int i=ids[j];float w=gelenk.anteil[j]*(rest[i].x>0?stauchung.x:stauchung.y);
      var d=Vector3.zero;
      for(int k=0;k<gelenk.breite&&w>1e-5f;k++){
        int z=gelenk.bezug[j*gelenk.breite+k];d+=(ort[z&65535]-ort[i])*(z>>16);
      }
      ober[i]=d*(w/32767f);
    }
    foreach(int i in ids){
      var off=ober[i];if(off.sqrMagnitude<1e-19f)continue;
      var w=gewicht[i];var ax=Achse(m,w,Vector3.right);var ay=Achse(m,w,Vector3.up);var az=Achse(m,w,Vector3.forward);
      var yz=Vector3.Cross(ay,az);float det=Vector3.Dot(ax,yz);
      if(Abs(det)<1e-14f)continue;
      aktuell[imBein[i]]+=new Vector3(Vector3.Dot(yz,off),Vector3.Dot(Vector3.Cross(az,ax),off),Vector3.Dot(Vector3.Cross(ax,ay),off))/det;
      ort[i]+=off;
    }
 }
}
}
