using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
namespace Aschflut {
// A height lookup uses the exact same diagonal as the indexed terrain.
// Coordinates here are always map (east, south) before mirroring into Unity.
public sealed class Hang {
 readonly int w,h,n,x0,z0;
 readonly short[] hoehen;
 public Hang(){
   using var b=new BinaryReader(new GZipStream(File.OpenRead(Daten.Pfad("Hang2.gz")),CompressionMode.Decompress));
   if(b.ReadInt32()!=0x31474E48)throw new InvalidDataException("Glockenbruch · Höhen");
   w=b.ReadInt32();h=b.ReadInt32();n=b.ReadInt32();x0=b.ReadInt32();z0=b.ReadInt32();
   if(w<2||h<2||n<1||(long)w*h>16000000)throw new InvalidDataException("Geländemaß");
   hoehen=new short[w*h];
   var bytes=b.ReadBytes(2*w*h);
   if(bytes.Length!=2*hoehen.Length||b.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Unvollständige Höhenkarte");
   Buffer.BlockCopy(bytes,0,hoehen,0,bytes.Length);
 }
 public float Hoehe(Vector2 p){
   float x=Mathf.Clamp((p.x-x0)*n,0,w-1),z=Mathf.Clamp((p.y-z0)*n,0,h-1);
   int i=Mathf.Min((int)x,w-2),j=Mathf.Min((int)z,h-2),k=i+j*w;
   x-=i;z-=j;
   return .001f*(x+z<=1?hoehen[k]*(1-x-z)+hoehen[k+1]*x+hoehen[k+w]*z:
      hoehen[k+w+1]*(x+z-1)+hoehen[k+w]*(1-x)+hoehen[k+1]*(1-z));
 }
}
}
