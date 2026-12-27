using System;
using System.Text;
using UnityEngine;
namespace Aschflut {
public struct HoehlenWasserBefund{
 public bool Ok,Bilanz,Endlich,Lokal,Trocken,Nass,Absinken,Pause,Laden,Hz,Ident,Api;
 public double MaxBilanzFehler,MaxHzAbweichung;
 public string Text;
}
public sealed partial class Hoehlenwasser{
 // Static check without a scene, all three cave types, no real time:
 //   var b=Hoehlenwasser.Simulieren(); // b.Ok, b.Text
 // Per type: 3 h at 30/60/120 Hz (40 mm/h from 60 s to 1860 s) with volume ledger and deviation between the frame rates;
 // local levels; a dry higher branch after feeding the lowest node; pause; save/load in mid-rise (equal continuation, wrong
 // version/other cave/damaged data rejected); local query API.
 public static HoehlenWasserBefund Simulieren(int seed=25,float eingangshoehe=120f){
   var b=new HoehlenWasserBefund{Bilanz=true,Endlich=true,Lokal=true,Trocken=true,Nass=true,Absinken=true,Pause=true,Laden=true,Hz=true,Ident=true,Api=true};
   var sb=new StringBuilder("Hoehlenwasser C25:");
   foreach(var t in new[]{HoehlenTyp.Block,HoehlenTyp.Tief,HoehlenTyp.Tiefste}){
     var g=new Hoehlengang("hohl-c25-"+t.ToString().ToLowerInvariant(),t,seed,eingangshoehe,new Vector2(50f,40f));
     PruefeTyp(new Hoehlenwasser(g),ref b,sb);
   }
   b.Ok=b.Bilanz&&b.Endlich&&b.Lokal&&b.Trocken&&b.Nass&&b.Absinken&&b.Pause&&b.Laden&&b.Hz&&b.Ident&&b.Api;
   b.Text=sb.Append(" -> ").Append(b.Ok?"ok":"FEHLER").ToString();
   return b;
 }
 sealed class Lauf{
   public double Spitze,Ende,Fehler,Spreizung;
   public bool Endlich=true;
   public double[] Probe=new double[18];
 }
 static Lauf Laufen(Hoehlenwasser w,int hz){
   var r=new Lauf();w.Zuruecksetzen();
   float dt=1f/hz;
   for(int s=0;s<10800;s++){
     float regen=s>=60&&s<1860?40f:0f;
     for(int f=0;f<hz;f++)w.Voran(dt,regen);
     var bl=w.Bilanz();
     r.Fehler=Math.Max(r.Fehler,Math.Abs(bl.Fehler)/Math.Max(1,bl.Regen+bl.Einspeisung));
     if(!w.Endlich())r.Endlich=false;
     r.Spitze=Math.Max(r.Spitze,bl.InHoehle);
     r.Spreizung=Math.Max(r.Spreizung,w.Spreizung());
     if((s+1)%600==0)r.Probe[(s+1)/600-1]=bl.InHoehle;
     r.Ende=bl.InHoehle;
   }
   return r;
 }
 // spread of the absolute levels of all wet nodes (0 if fewer than two)
 double Spreizung(){
   int n=0;double lo=double.PositiveInfinity,hi=double.NegativeInfinity;
   for(int i=0;i<Knoten;i++){
     double h=Hoehe(i,V[i]);
     if(h-zmin[i]>.02){n++;lo=Math.Min(lo,h);hi=Math.Max(hi,h);}
   }
   return n>1?hi-lo:0;
 }
 static string Neu(string body){return body+"|#"+Pruefsumme(body).ToString("x8");}
 static void PruefeTyp(Hoehlenwasser w,ref HoehlenWasserBefund b,StringBuilder sb){
   // rain at three frame rates
   var hz=new[]{30,60,120};var l=new Lauf[3];
   double fehler=0,ab=0,kapGes=0;
   for(int k=0;k<3;k++){
     l[k]=Laufen(w,hz[k]);
     fehler=Math.Max(fehler,l[k].Fehler);
     if(!l[k].Endlich)b.Endlich=false;
   }
   for(int k=1;k<3;k++){
     ab=Math.Max(ab,Math.Max(Math.Abs(l[k].Spitze-l[0].Spitze),Math.Abs(l[k].Ende-l[0].Ende)));
     for(int j=0;j<18;j++)ab=Math.Max(ab,Math.Abs(l[k].Probe[j]-l[0].Probe[j]));
   }
   ab/=Math.Max(l[0].Spitze,1e-6);
   for(int i=0;i<w.Knoten;i++)kapGes+=w.kap[i];
   b.Bilanz&=fehler<=1e-9;b.MaxBilanzFehler=Math.Max(b.MaxBilanzFehler,fehler);
   b.Hz&=ab<=.01;b.MaxHzAbweichung=Math.Max(b.MaxHzAbweichung,ab);
   b.Nass&=l[1].Spitze>1e-3;
   b.Absinken&=l[1].Ende<l[1].Spitze-1e-3;
   bool lokalRegen=l[1].Spreizung>.5;

   // feed the lowest node, no rain: levels stay local, every node above the highest wet level stays dry
   w.Zuruecksetzen();
   int tief=0,hoch=0;
   for(int i=1;i<w.Knoten;i++){
     if(w.zmin[i]<w.zmin[tief])tief=i;
     if(w.zmin[i]>w.zmin[hoch])hoch=i;
   }
   w.Einspeisen(tief,.3*w.kap[tief]);
   w.Voran(.25f,0f);
   var pt=w.Gang.Ursprung+w.senke[tief];var ph=w.Gang.Ursprung+w.senke[hoch];
   bool api=w.Tauchtiefe(pt)>.01f&&w.Pegel(pt)>w.zmin[tief]&&w.FreieLuft(pt)>0&&w.Warnung(pt)!=HoehlenWarnung.Keine
     &&w.Naesse(pt)>=1&&w.Tauchtiefe(ph)<.01f&&w.Warnung(ph)==HoehlenWarnung.Keine&&w.Pegel(new Vector2(1e5f,1e5f))==Kein;
   for(int s=0;s<600;s++)w.Voran(1f,0f);
   double lmax=double.NegativeInfinity,lo=double.PositiveInfinity,hi=double.NegativeInfinity;
   for(int i=0;i<w.Knoten;i++){
     lmax=Math.Max(lmax,w.marke[i]);
     double h=w.Hoehe(i,w.V[i]);lo=Math.Min(lo,h);hi=Math.Max(hi,h);
   }
   int hoeher=0,nass=0;
   for(int j=0;j<w.Knoten;j++){
     if(w.zmin[j]<=lmax+.001)continue;
     hoeher++;
     if(w.V[j]>0||w.marke[j]>Kein/2)nass++;
   }
   var bi=w.Bilanz();
   b.Trocken&=hoeher>=1&&nass==0&&bi.Ok&&bi.Einspeisung>0;
   b.Lokal&=lokalRegen&&hi-lo>.5;
   b.Api&=api;

   // pause and save/load in the middle of the rise
   w.Zuruecksetzen();
   const int f60=60;float dt=1f/f60;double v540=0;
   for(int f=0;f<f60*600+13;f++){
     if(f==f60*540)v540=w.Bilanz().InHoehle;
     w.Voran(dt,f<f60*60?0f:40f);
   }
   bool anstieg=w.Bilanz().InHoehle>v540+1e-6&&w.rest>0;
   string s1=w.Speichern();
   w.Voran(0f,80f);w.Voran(-1f,80f);w.Voran(float.NaN,80f);
   bool pause=w.Speichern()==s1;
   var w2=new Hoehlenwasser(w.Gang,w.P);
   bool geladen=w2.Laden(s1);
   for(int f=0;f<f60*1200;f++){
     float r=f<f60*600?40f:0f;
     w.Voran(dt,r);w2.Voran(dt,r);
   }
   bool gleich=geladen&&w.Speichern()==w2.Speichern()&&w2.Endlich()&&w2.Bilanz().Ok;
   int p=s1.LastIndexOf("|#",StringComparison.Ordinal);string body=s1.Substring(0,p);
   string vor=w2.Speichern();
   bool ident=!w2.Laden(Neu(body.Replace("HW1|","HW9|")))&&!w2.Laden(Neu(body.Replace("|hohl-c25-","|hohl-x25-")))
     &&!w2.Laden(s1.Substring(0,s1.Length-1)+(s1[s1.Length-1]=='0'?'1':'0'))&&!w2.Laden("")&&w2.Speichern()==vor;
   b.Pause&=pause;b.Laden&=anstieg&&gleich;b.Ident&=ident;

   sb.Append(" | ").Append(w.Gang.Typ).Append(" K").Append(w.Knoten).Append("/").Append(w.Kanten).Append(" Kap ").Append(kapGes.ToString("F0"))
     .Append(" m3 Spitze ").Append(l[1].Spitze.ToString("F1")).Append(" Ende ").Append(l[1].Ende.ToString("F1"))
     .Append(" Hz-Abw ").Append(ab.ToString("E1")).Append(" Bilanz ").Append(fehler.ToString("E1"))
     .Append(" Spreizung ").Append(l[1].Spreizung.ToString("F1")).Append(" trocken-hoeher ").Append(hoeher)
     .Append(" Anstieg ").Append(anstieg?"ja":"nein").Append(" Laden ").Append(gleich?"gleich":"ABWEICHUNG");
 }
}
}
