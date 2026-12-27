using System;
using System.Collections.Generic;
using System.IO;
namespace Aschflut {
public struct WeltBiotopWert {public float Feuchte,Tritt,Wuchs,KrautRest,BeerenRest;}
public struct WeltErnte {public float Kraut,Beeren;}
// Dynamische Außenstandorte als sparse 32-m-Zellen. Wetter wird einmal global
// verfolgt; lokale Störung und Fraß regenerieren bei Abruf analytisch nach.
public sealed class WeltBiotop {
 public const int Raster=32,MaxZellen=4096,MaxZeichen=50000;const int N=625,Version=1;
 struct Zustand {public double zeit;public float nass,tritt,wuchs,kraut,beere;}
 readonly Dictionary<int,Zustand> zellen=new Dictionary<int,Zustand>();
 double zeit;float regenNass;
 public int Anzahl=>zellen.Count;
 static float Clamp(float v)=>Math.Max(0,Math.Min(1,v));
 static bool Gueltig(double x,double z)=>!double.IsNaN(x)&&!double.IsNaN(z)&&!double.IsInfinity(x)&&!double.IsInfinity(z)&&x>=-10000&&x<10000&&z>=-10000&&z<10000;
 static int Key(double x,double z)=>(int)Math.Floor((z+10000)/Raster)*N+(int)Math.Floor((x+10000)/Raster);
 static float Ab(float x,double t,double dauer)=>(float)(x*Math.Exp(-Math.Max(0,t)/dauer));
 Zustand Aktuell(Zustand s){double d=zeit-s.zeit;s.nass=Ab(s.nass,d,120);s.tritt=Ab(s.tritt,d,180);s.wuchs=1-Ab(1-s.wuchs,d,360);s.kraut=1-Ab(1-s.kraut,d,300);s.beere=1-Ab(1-s.beere,d,600);s.zeit=zeit;return s;}
 Zustand Hol(int k)=>zellen.TryGetValue(k,out var s)?Aktuell(s):new Zustand{zeit=zeit,wuchs=1,kraut=1,beere=1};
 static bool Normal(Zustand s)=>s.nass<.002f&&s.tritt<.002f&&s.wuchs>.998f&&s.kraut>.998f&&s.beere>.998f;
 bool Schreib(int key,Zustand s){
  if(Normal(s)){zellen.Remove(key);return true;}
  if(!zellen.ContainsKey(key)&&zellen.Count>=MaxZellen){
   // Seltene Kapazitätsgrenze: vollständig regenerierte Einträge freigeben.
   var weg=new List<int>();foreach(var e in zellen)if(Normal(Aktuell(e.Value)))weg.Add(e.Key);foreach(int i in weg)zellen.Remove(i);
   if(zellen.Count>=MaxZellen)return false;
  }
  zellen[key]=s;return true;
 }
 public WeltBiotopWert Ort(double x,double z){
  if(!Gueltig(x,z))return default;var s=Hol(Key(x,z));
  return new WeltBiotopWert{Feuchte=Clamp(regenNass+s.nass),Tritt=s.tritt,Wuchs=s.wuchs,KrautRest=s.kraut,BeerenRest=s.beere};
 }
 public void Tick(float dt,float regen,float sonne,float temperatur,float wind){
  if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0||float.IsNaN(regen)||float.IsInfinity(regen)||float.IsNaN(sonne)||float.IsInfinity(sonne)||float.IsNaN(temperatur)||float.IsInfinity(temperatur)||float.IsNaN(wind)||float.IsInfinity(wind))return;
  zeit+=dt;regen=Clamp(regen);sonne=Clamp(sonne);wind=Math.Max(0,Math.Min(35,wind));
  float ziel=regen>0?regen:0;double dauer=regen>0?14:80/(1+sonne+Math.Max(0,temperatur)*.02+wind*.01);
  regenNass=Clamp((float)(ziel+(regenNass-ziel)*Math.Exp(-dt/dauer)));
 }
 public bool Stoere(double x,double z,float kraft){
  if(!Gueltig(x,z)||float.IsNaN(kraft)||float.IsInfinity(kraft)||kraft<=0)return false;
  int k=Key(x,z);var s=Hol(k);kraft=Clamp(kraft);s.tritt=Clamp(s.tritt+kraft);s.wuchs=Clamp(s.wuchs-.55f*kraft);return Schreib(k,s);
 }
 public bool Befeuchte(double x,double z,float menge){
  if(!Gueltig(x,z)||float.IsNaN(menge)||float.IsInfinity(menge)||menge<=0)return false;
  int k=Key(x,z);var s=Hol(k);s.nass=Clamp(s.nass+menge);return Schreib(k,s);
 }
 // Angebot muss aus einer tatsächlich vorhandenen Ressource stammen; die
 // Simulation erzeugt weder Pflanzen noch autonome Tierziele aus Restwerten.
 public WeltErnte Entnimm(double x,double z,float krautAngebot,float beerenAngebot,float kraut,float beeren){
  if(!Gueltig(x,z)||!float.IsFinite(krautAngebot)||!float.IsFinite(beerenAngebot)||!float.IsFinite(kraut)||!float.IsFinite(beeren))return default;
  int k=Key(x,z);var s=Hol(k);float kmax=Math.Max(0,krautAngebot)*s.kraut,bmax=Math.Max(0,beerenAngebot)*s.beere;
  float ek=Math.Min(Math.Max(0,kraut),kmax),eb=Math.Min(Math.Max(0,beeren),bmax);
  if(kmax>0)s.kraut=Clamp(s.kraut*(1-ek/kmax));if(bmax>0)s.beere=Clamp(s.beere*(1-eb/bmax));
  if(!Schreib(k,s))return default;return new WeltErnte{Kraut=ek,Beeren=eb};
 }
 static byte Pack(float v)=>(byte)Math.Round(Clamp(v)*255,MidpointRounding.AwayFromZero);
 public string Speichern(){
  using var m=new MemoryStream();using var b=new BinaryWriter(m);b.Write((byte)Version);b.Write(Pack(regenNass));
  var keys=new List<int>();foreach(var e in zellen)if(!Normal(Aktuell(e.Value)))keys.Add(e.Key);keys.Sort();b.Write((ushort)keys.Count);
  foreach(int k in keys){var s=Aktuell(zellen[k]);b.Write(k);b.Write(Pack(s.nass));b.Write(Pack(s.tritt));b.Write(Pack(s.wuchs));b.Write(Pack(s.kraut));b.Write(Pack(s.beere));}
  return Convert.ToBase64String(m.ToArray());
 }
 public bool Laden(string daten){
  if(string.IsNullOrEmpty(daten)||daten.Length>MaxZeichen)return false;byte[] raw;
  try{raw=Convert.FromBase64String(daten);}catch(FormatException){return false;}
  if(raw.Length<4)return false;
  using var m=new MemoryStream(raw);using var b=new BinaryReader(m);if(b.ReadByte()!=Version)return false;float nass=b.ReadByte()/255f;int count=b.ReadUInt16();
  if(count>MaxZellen||raw.Length!=4+count*9)return false;
  var neu=new Dictionary<int,Zustand>();
  for(int i=0;i<count;i++){
   int key=b.ReadInt32();if(key<0||key>=N*N||neu.ContainsKey(key))return false;
   var s=new Zustand{zeit=0,nass=b.ReadByte()/255f,tritt=b.ReadByte()/255f,wuchs=b.ReadByte()/255f,kraut=b.ReadByte()/255f,beere=b.ReadByte()/255f};neu.Add(key,s);
  }
  zellen.Clear();foreach(var e in neu)zellen.Add(e.Key,e.Value);regenNass=nass;zeit=0;return true;
 }
}
}
