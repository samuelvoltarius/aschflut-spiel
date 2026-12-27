using System;
using System.Collections.Generic;
namespace Aschflut {
public struct WeltSenke {
 public double X,Z,Hoehe,EinzugKm2;public int Zelle;
}
// Ein 2D-D8-Höhenmodell mit exakter Erhaltung aller Rasterzellen. Randzellen
// sind ausdrücklich unbekannte Auslässe, keine behaupteten geschlossenen Seen.
// Die Auflösung ist eine Approximation, kein Volumen- oder Fließzeitsimulator.
public sealed class WeltEinzuege {
 readonly int n,d,anzahl;readonly string[] ziel;readonly double[] hoehe;readonly int[] abfluss,einzug;
 readonly List<WeltSenke> senken=new List<WeltSenke>();
 public const string RandAbfluss="welt.rand.unbekannt";
 public int Senken=>senken.Count;
 public int OhneZiel{get;private set;}
 public int Rand{get;private set;}
 public int MitZiel=>anzahl-OhneZiel-Rand;
 public int Zellen=>anzahl;public int Zellweite=>d;
 public IReadOnlyList<WeltSenke> SenkenDaten=>senken;
 public WeltEinzuege(Weltmodell welt,int zellweite=100){
  if(welt==null)throw new ArgumentNullException(nameof(welt));
  if(zellweite<25||zellweite>500||20000%zellweite!=0)throw new ArgumentOutOfRangeException(nameof(zellweite));
  d=zellweite;n=20000/d;anzahl=n*n;ziel=new string[anzahl];hoehe=new double[anzahl];abfluss=new int[anzahl];einzug=new int[anzahl];var sort=new int[anzahl];
  for(int z=0;z<n;z++)for(int x=0;x<n;x++){
   int i=z*n+x;var o=welt.GrundOrt(-10000+(x+.5)*d,-10000+(z+.5)*d);
   hoehe[i]=o.Hoehe;ziel[i]=o.Wasser?o.GewaesserId:x==0||z==0||x==n-1||z==n-1?RandAbfluss:null;
   sort[i]=i;abfluss[i]=-1;einzug[i]=1;
  }
  for(int z=0;z<n;z++)for(int x=0;x<n;x++){
   int i=z*n+x;if(ziel[i]!=null)continue;double best=0;
   for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){
    if(dx==0&&dz==0)continue;int xx=x+dx,zz=z+dz;if(xx<0||xx>=n||zz<0||zz>=n)continue;
    int j=zz*n+xx;double gefaelle=(hoehe[i]-hoehe[j])/(dx!=0&&dz!=0?1.4142135623730951:1);
    if(gefaelle>best){best=gefaelle;abfluss[i]=j;}
   }
  }
  Array.Sort(sort,(a,b)=>{int v=hoehe[a].CompareTo(hoehe[b]);return v!=0?v:a.CompareTo(b);});
  foreach(int i in sort)if(ziel[i]==null&&abfluss[i]>=0)ziel[i]=ziel[abfluss[i]];
  for(int i=sort.Length-1;i>=0;i--){int k=sort[i];if(abfluss[k]>=0)einzug[abfluss[k]]+=einzug[k];}
  int endsumme=0;
  for(int i=0;i<anzahl;i++){
   if(ziel[i]==RandAbfluss)Rand++;else if(ziel[i]==null)OhneZiel++;
   if(abfluss[i]<0){endsumme+=einzug[i];if(ziel[i]==null)senken.Add(new WeltSenke{X=-10000+(i%n+.5)*d,Z=-10000+(i/n+.5)*d,Hoehe=hoehe[i],EinzugKm2=einzug[i]*(double)d*d/1e6,Zelle=i});}
  }
  if(endsumme!=anzahl)throw new InvalidOperationException("D8-Einzugsfläche ist nicht erhalten");
 }
 int Index(double x,double z){
  if(double.IsNaN(x)||double.IsNaN(z)||double.IsInfinity(x)||double.IsInfinity(z)||x< -10000||x>=10000||z< -10000||z>=10000)return -1;
  return (int)Math.Floor((z+10000)/d)*n+(int)Math.Floor((x+10000)/d);
 }
 // Null: außerhalb der Karte oder im Raster ohne Ausgang; RandAbfluss ist
 // eindeutig vom bestätigten Gewässer getrennt.
 public string Einzug(double x,double z){int i=Index(x,z);return i<0?null:ziel[i];}
 public double Einzugsflaeche(double x,double z){int i=Index(x,z);return i<0?0:einzug[i]*(double)d*d/1e6;}
 public bool Naechster(double x,double z,out double weiterX,out double weiterZ){
  weiterX=weiterZ=0;int i=Index(x,z);if(i<0||abfluss[i]<0)return false;int j=abfluss[i];weiterX=-10000+(j%n+.5)*d;weiterZ=-10000+(j/n+.5)*d;return true;
 }
}
}
