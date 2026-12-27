using UnityEngine;
using System;
using System.IO;
using System.IO.Compression;
using static UnityEngine.Mathf;
namespace Aschflut {
// A top surface and a bottom surface. A drop that starts underneath a
// roof is not allowed to jump back up onto it. Distances are in metres.
public sealed class Topografie:IDisposable {
 readonly int w,h,n;
 readonly float x0,z0;
 readonly short[] hoehen;
 readonly Texture2D dach;
 public readonly Gebiet gebiet;Bodenraster raster;
 public Topografie(Gebiet g){
    gebiet=g;
    using var file=Daten.Oeffne("Auflage"+g.id+".gz");
    using var zip=new GZipStream(file,CompressionMode.Decompress);
    using var b=new BinaryReader(zip);
    if(b.ReadInt32()!=0x31444f42)throw new InvalidDataException("Deckung "+g.id);
    w=b.ReadInt32();h=b.ReadInt32();n=b.ReadInt32();
    if(w<32||h<32||n<2||n>128||(long)w*h>33000000)throw new InvalidDataException("Raster "+g.id);
    x0=b.ReadSingle();z0=b.ReadSingle();
    hoehen=new short[2*w*h];int size=4*w*h;
    byte[] bytes=b.ReadBytes(size);
    if(bytes.Length!=size||zip.ReadByte()!=-1)throw new InvalidDataException("Länge des Rasters "+g.id);
    Buffer.BlockCopy(bytes,0,hoehen,0,size);
    var feld=new ushort[w*h];
    for(int i=0;i<feld.Length;i++)feld[i]=(ushort)(hoehen[2*i]+32768);
    dach=new Texture2D(w,h,TextureFormat.R16,false,true){name="Regenabschattung",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
    dach.SetPixelData(feld,0);dach.Apply(false,true);
    Shader.SetGlobalTexture("_Regendach",dach);
    Shader.SetGlobalVector("_KarteDach",new Vector4(x0,z0,n/(float)w,n/(float)h));
 }
 int Index(float x,float z){
    int i=RoundToInt((x-x0)*n),j=RoundToInt((z-z0)*n);
    return i<0||i>=w||j<0||j>=h?-1:2*(i+w*j);
 }
 public float Oben(float x,float z){
    int i=Index(x,z);return i<0?-32:.001f*hoehen[i];
 }
 public float Grund(float x,float z,float decke){
    int i=Index(x,z);
    if(i>=0){
       float top=hoehen[i]*.001f,f=hoehen[i+1]*.001f;
       if(top<=decke&&top>-5)return top;
       if(f<=decke&&f>-5)return f;
    }
    return (raster??=new Bodenraster(gebiet)).Hoehe(new Vector2(x,-z));
 }
 public float Offen(Vector3 kopf,float r){
    int treff=0;
    for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++){
       if(Oben(kopf.x+j*r,kopf.z+k*r)>kopf.y)treff++;
    }
    return 1f-treff/9f;
 }
 public void Dispose(){
    Shader.SetGlobalVector("_KarteDach",Vector4.zero);Shader.SetGlobalTexture("_Regendach",null);Daten.Entferne(dach);
 }
}
}
