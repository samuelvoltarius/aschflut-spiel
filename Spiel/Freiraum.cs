using UnityEngine;
using System;
using System.IO;
using System.IO.Compression;
using static UnityEngine.Mathf;
namespace Aschflut {
// Signed world-space clearance computed against the actual meshes between
// shoe & crown. Animated gates are tested independently by Gebiet.Tor.
public sealed partial class Freiraum {
 readonly int nx,nz,dichte;
 readonly float x0,z0;
 readonly short[] distanz;
 public Freiraum(int nr){
   using var datei=Daten.Oeffne("Abstand"+nr+".gz");
   using var strom=new GZipStream(datei,CompressionMode.Decompress);
   using var b=new BinaryReader(strom);
   if(b.ReadInt32()!=0x31474557)throw new InvalidDataException("Geometrie "+nr);
   nx=b.ReadInt32();nz=b.ReadInt32();dichte=b.ReadInt32();
   if(nx<16||nz<16||(long)nx*nz>33000000||dichte<2||dichte>128)throw new InvalidDataException("Kollision "+nr);
   x0=b.ReadSingle();z0=b.ReadSingle();
   distanz=new short[nx*nz];
   var bytes=b.ReadBytes(2*nx*nz);
   if(bytes.Length!=distanz.Length*2||strom.ReadByte()!=-1)throw new InvalidDataException("Abstände "+nr);
   Buffer.BlockCopy(bytes,0,distanz,0,bytes.Length);
 }
 public bool Enthaelt(Vector2 p){float x=(p.x-x0)*dichte,z=(-p.y-z0)*dichte;return x>=0&&x<nx-1&&z>=0&&z<nz-1;}
 public float Luft(Vector2 p){
   float x=(p.x-x0)*dichte,z=(-p.y-z0)*dichte;
   int u=(int)x,v=(int)z;
   if(u<0||u>=nx-1||v<0||v>=nz-1)return -2;
   int j=v*nx+u;
   float t=x-u;
   return .001f*LerpUnclamped(
       LerpUnclamped(distanz[j],distanz[j+1],t),
       LerpUnclamped(distanz[j+nx],distanz[j+nx+1],t),z-v);
 }
 public Vector2 Streife(Vector2 p,float r){
   float weg=Luft(p)-r;
   if(weg>=0)return p;
   Vector2 u=Vector2.right*(.82f/dichte),v=Vector2.up*(.82f/dichte);
   var a=new Vector2(Luft(p+u)-Luft(p-u),Luft(p+v)-Luft(p-v));
   return p+a.normalized*Min(.169f,.002f-weg);
 }
}
}
