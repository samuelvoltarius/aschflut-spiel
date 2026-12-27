using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.BodenwetterFeld;
namespace Aschflut {
// Store physical quantities, not the current image. This keeps excess
// snow during a thaw and footprints outside the current camera window.
internal static class BodenwetterSpeicher {
 // Kopf is the old v1 record (nass 8 bit, range AltNass); Kopf2 stores nass in 16 bit.
 const uint Kopf=0x31574742,Kopf2=0x32574742;
 // Longest accepted base64 text. Positions use 1/128 m over the 417 m map.
 internal const int Grenze=900000;
 const float Teiler=128;
 static byte Pack(float v,float max)=>(byte)(255*Sqrt(Clamp01(v/max))+.5f);
 static float Wert(int b,float max)=>b*b*(max/65025f);
 internal static string Schreiben(BodenwetterFeld f,BodenwetterSpuren spur){
    if(f.Schneedecke+f.Feuchte+f.Wasser<=0&&spur.Anzahl==0)return string.Empty;
    using var bytes=new MemoryStream();
    using(var gz=new GZipStream(bytes,System.IO.Compression.CompressionLevel.Fastest,true))
    using(var w=new BinaryWriter(gz)){
       w.Write(Kopf2);w.Write((ushort)N);w.Write(spur.Zeit);
       byte[] kanal=new byte[Anzahl],fein=new byte[Anzahl];
       var feld=f.Bestand;
       for(int n=0;n<3;n++){
          for(int i=0;i<Anzahl;i++){
             var v=feld[i];
             if(n==1){
                // 16 bit square-root code keeps tiny puddles and 400 mm ponds;
                // high and low planes compress separately.
                int q=(int)(65535*Sqrt(Clamp01(v.nass/MaxNass))+.5f);
                kanal[i]=(byte)(q>>8);fein[i]=(byte)q;
             }else kanal[i]=n==0?Pack(v.schnee,MaxSchnee):Pack(v.eis,MaxEis);
          }
          w.Write(kanal);
          if(n==1)w.Write(fein);
       }
       w.Write((ushort)spur.Anzahl);
       for(int i=0;i<spur.Anzahl;i++){
          var a=spur.Teile[i];
          w.Write((ushort)Clamp(RoundToInt((a.ort.x-X)*Teiler),0,ushort.MaxValue));
          w.Write((ushort)Clamp(RoundToInt((a.ort.y-Z)*Teiler),0,ushort.MaxValue));
          w.Write((ushort)RoundToInt((Atan2(a.vor.x,a.vor.y)+PI)*(65535/(2*PI))));
          w.Write((ushort)RoundToInt(a.breite*1000));
          w.Write((ushort)RoundToInt(a.laenge*1000));
          w.Write((byte)RoundToInt(a.druck*255));
          w.Write((byte)RoundToInt(a.rest*255));
          w.Write((byte)(a.art|(a.rechts?8:0)|(a.matsch?16:0)));
       }
       w.Write(~Kopf2);
    }
    // A record the reader would reject must not displace the previous profile.
    string text=Convert.ToBase64String(bytes.GetBuffer(),0,(int)bytes.Length);
    return text.Length>Grenze?string.Empty:text;
 }
 internal static bool Lesen(string stand,BodenwetterFeld f,BodenwetterSpuren spur){
    if(string.IsNullOrEmpty(stand)||stand.Length>Grenze)return false;
    try{
       using var bytes=new MemoryStream(Convert.FromBase64String(stand));
       using var gz=new GZipStream(bytes,CompressionMode.Decompress);
       using var r=new BinaryReader(gz);
       uint kopf=r.ReadUInt32();
       if((kopf!=Kopf&&kopf!=Kopf2)||r.ReadUInt16()!=N)return false;
       bool neu=kopf==Kopf2;
       float zeit=r.ReadSingle();
       if(!float.IsFinite(zeit)||zeit<0)return false;
       var gespeichert=new Depot[Anzahl];
       for(int n=0;n<3;n++){
          byte[] kanal=r.ReadBytes(Anzahl);
          if(kanal.Length!=Anzahl)return false;
          byte[] fein=null;
          if(n==1&&neu){
             fein=r.ReadBytes(Anzahl);
             if(fein.Length!=Anzahl)return false;
          }
          for(int i=0;i<Anzahl;i++){
             if(n==0)gespeichert[i].schnee=Wert(kanal[i],MaxSchnee);
             else if(n==1){
                if(neu){float q=(kanal[i]<<8)|fein[i];gespeichert[i].nass=q*q*(MaxNass/4294836225f);}
                else gespeichert[i].nass=Wert(kanal[i],AltNass);
             }
             else gespeichert[i].eis=Wert(kanal[i],MaxEis);
          }
       }
       int zahl=r.ReadUInt16();
       if(zahl>BodenwetterSpuren.Grenze)return false;
       var teile=new BodenwetterSpuren.Abdruck[zahl];
       for(int i=0;i<zahl;i++){
          var p=new Vector2(X+r.ReadUInt16()/Teiler,Z+r.ReadUInt16()/Teiler);
          float w=r.ReadUInt16()*(2*PI/65535)-PI;
          float b=r.ReadUInt16()*.001f,l=r.ReadUInt16()*.001f;
          float d=r.ReadByte()/255f,a=r.ReadByte()/255f;
          int form=r.ReadByte();
          if(Index(p.x,p.y)<0||b<=0||b>1||l<=0||l>1||(form&7)>5||form>31)return false;
          teile[i]=new BodenwetterSpuren.Abdruck{ort=p,vor=new Vector2(Sin(w),Cos(w)),breite=b,
                 laenge=l,druck=d,rest=a,art=form&7,rechts=(form&8)!=0,matsch=(form&16)!=0};
       }
       if(r.ReadUInt32()!=~kopf||gz.ReadByte()!=-1)return false;
       // Commit only after the entire, size-bounded record has been validated.
       f.Laden(gespeichert);spur.Laden(teile,zeit);return true;
    }catch(Exception e)when(e is IOException||e is InvalidDataException||e is FormatException||e is ArgumentException){
       return false;
    }
 }
}
}
