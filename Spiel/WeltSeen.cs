using System;using System.Collections.Generic;using System.Globalization;
namespace Aschflut {
public struct WeltSeeBefund {public string Id;public double X,Z,Grund,Pegel,Flaeche,Vorrat,Eingang,Verdunstung,Auslauf,Nachlauf,Kapazitaet;}
// Zwei kleine, nur bei nachweislich geschlossener Geländeform erzeugte Becken.
// Die Rasterprofile sind Laufzeitdaten; lediglich die Wasservolumina werden gespeichert.
public sealed class WeltSeen {
 sealed class Becken {public string id;public double x0,z0;public bool[] maske;public double[] hoehen;public int minimum;public WeltSeeBilanz wasser;public double sichtPegel;}
 const int N=101, D=10, R=500;
 readonly List<Becken> seen=new List<Becken>();readonly int saat;
 public int Anzahl=>seen.Count;public int Revision{get;private set;}
 struct K {public int i;public double h;public K(int i,double h){this.i=i;this.h=h;}}
 sealed class Heap {readonly List<K> a=new List<K>();public int Count=>a.Count;public void Add(K k){int i=a.Count;a.Add(k);while(i>0){int p=(i-1)/2;if(a[p].h<=k.h)break;a[i]=a[p];i=p;}a[i]=k;}public K Pop(){K r=a[0],k=a[a.Count-1];a.RemoveAt(a.Count-1);if(a.Count==0)return r;int i=0;while(true){int l=2*i+1;if(l>=a.Count)break;int j=l+1<a.Count&&a[l+1].h<a[l].h?l+1:l;if(a[j].h>=k.h)break;a[i]=a[j];i=j;}a[i]=k;return r;}}
 public WeltSeen(Weltmodell w,int seed){if(w==null)throw new ArgumentNullException(nameof(w));saat=seed;var einzug=new WeltEinzuege(w,50);double[,] anker={{3200,3300},{5700,3500}};
  for(int t=0;t<anker.GetLength(0);t++){WeltSenke best=default;double ab=double.PositiveInfinity;foreach(var s in einzug.SenkenDaten){double dx=s.X-anker[t,0],dz=s.Z-anker[t,1],q=dx*dx+dz*dz;if(q<ab&&s.EinzugKm2>=1){best=s;ab=q;}}if(ab>500*500)continue;var b=Baue(w,best,t);if(b!=null)seen.Add(b);}
 }
 static Becken Baue(Weltmodell w,WeltSenke s,int nummer){
  int count=N*N;var h=new double[count];double x0=s.X-R,z0=s.Z-R;int min=-1;double tief=double.PositiveInfinity;
  for(int z=0;z<N;z++)for(int x=0;x<N;x++){int i=z*N+x;double px=x0+x*D,pz=z0+z*D;var o=w.GrundOrt(px,pz);if(!o.Gueltig||o.Wasser||Math.Max(Math.Abs(px),Math.Abs(pz))<800)return null;h[i]=o.Hoehe;if(Math.Abs(px-s.X)<=150&&Math.Abs(pz-s.Z)<=150&&h[i]<tief){min=i;tief=h[i];}}
  if(min<0)return null;var dist=new double[count];for(int i=0;i<count;i++)dist[i]=double.PositiveInfinity;var heap=new Heap();dist[min]=h[min];heap.Add(new K(min,h[min]));double sill=double.PositiveInfinity;
  while(heap.Count>0){var q=heap.Pop();if(q.h!=dist[q.i])continue;int x=q.i%N,z=q.i/N;if(x==0||z==0||x==N-1||z==N-1){sill=q.h;break;}
   // First crossing into another local depression is already a spill, even
   // when the larger valley is surrounded by a much higher outer saddle.
   if(q.i!=min){bool tiefpunkt=true;for(int dz=-1;dz<=1&&tiefpunkt;dz++)for(int dx=-1;dx<=1;dx++)if((dx!=0||dz!=0)&&h[(z+dz)*N+x+dx]<=h[q.i]){tiefpunkt=false;break;}if(tiefpunkt){sill=q.h;break;}}
   for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){if(dx==0&&dz==0)continue;int j=(z+dz)*N+x+dx;double v=Math.Max(q.h,h[j]);if(v<dist[j]){dist[j]=v;heap.Add(new K(j,v));}}}
  // Local raster saddle; downstream remains explicitly unresolved.
  double ober=sill;if(double.IsInfinity(ober)||ober-tief<2)return null;var mask=new bool[count];var queue=new Queue<int>();var boden=new List<double>();mask[min]=true;queue.Enqueue(min);
  while(queue.Count>0){int i=queue.Dequeue(),x=i%N,z=i/N;if(x==0||z==0||x==N-1||z==N-1)return null;boden.Add(h[i]);for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){if(dx==0&&dz==0)continue;int j=(z+dz)*N+x+dx;if(!mask[j]&&h[j]<ober){mask[j]=true;queue.Enqueue(j);}}}
  if(boden.Count<10)return null;var bilanz=new WeltSeeBilanz(boden.ToArray(),D*D,s.EinzugKm2*1000000,ober,tief+1.5);
  var becken=new Becken{id="see.gebirge."+(nummer+1),x0=x0,z0=z0,maske=mask,hoehen=h,minimum=min,wasser=bilanz,sichtPegel=bilanz.Pegel};Maske(becken);return becken;
 }
 static void Maske(Becken b){var m=new bool[N*N];var q=new Queue<int>();if(b.hoehen[b.minimum]<b.wasser.Pegel){m[b.minimum]=true;q.Enqueue(b.minimum);}while(q.Count>0){int i=q.Dequeue(),x=i%N,z=i/N;if(x==0||z==0||x==N-1||z==N-1)continue;for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){if(dx==0&&dz==0)continue;int j=(z+dz)*N+x+dx;if(!m[j]&&b.hoehen[j]<b.wasser.Pegel){m[j]=true;q.Enqueue(j);}}}b.maske=m;}
 public WeltSeeBefund Befund(int i){var b=seen[i];return new WeltSeeBefund{Id=b.id,X=b.x0+(b.minimum%N)*D,Z=b.z0+(b.minimum/N)*D,Grund=b.hoehen[b.minimum],Pegel=b.wasser.Pegel,Flaeche=b.wasser.Flaeche,Vorrat=b.wasser.Vorrat,Eingang=b.wasser.Eingang,Verdunstung=b.wasser.Verdunstung,Auslauf=b.wasser.Auslauf,Nachlauf=b.wasser.Nachlauf,Kapazitaet=b.wasser.Kapazitaet};}
 public bool Wasser(double x,double z,double boden,out double stand,out string id){stand=0;id=null;foreach(var b in seen){int ix=(int)Math.Round((x-b.x0)/D),iz=(int)Math.Round((z-b.z0)/D);if(ix<0||iz<0||ix>=N||iz>=N||!b.maske[iz*N+ix]||boden>=b.wasser.Pegel)continue;stand=b.wasser.Pegel;id=b.id;return true;}return false;}
 public void Tick(double dt,double regen,double sonne){foreach(var b in seen){bool aktiv=b.wasser.Nachlauf>100;b.wasser.Tick(dt,Math.Max(0,Math.Min(1,regen))*30,.08+Math.Max(0,Math.Min(1,sonne))*.12,.12);if(aktiv!=(b.wasser.Nachlauf>100))Revision++;if(Math.Abs(b.wasser.Pegel-b.sichtPegel)>=.05){b.sichtPegel=b.wasser.Pegel;Maske(b);Revision++;}}}
 public bool Zentrum(string id,out double x,out double z){foreach(var b in seen)if(b.id==id){x=b.x0+(b.minimum%N)*D;z=b.z0+(b.minimum/N)*D;return true;}x=z=0;return false;}
 public bool ZuflussAktiv(string id){foreach(var b in seen)if(b.id==id)return b.wasser.Nachlauf>100;return false;}
 public double Pegel(string id){foreach(var b in seen)if(b.id==id)return b.wasser.Pegel;return double.NegativeInfinity;}
 public bool Nahe(double x,double z){foreach(var b in seen)if(x>=b.x0-32&&x<=b.x0+1000+32&&z>=b.z0-32&&z<=b.z0+1000+32)return true;return false;}
 public string Speichern(){var s="2|"+saat.ToString(CultureInfo.InvariantCulture);foreach(var b in seen)s+="|"+b.id+":"+b.wasser.Vorrat.ToString("R",CultureInfo.InvariantCulture)+":"+b.wasser.Nachlauf.ToString("R",CultureInfo.InvariantCulture);return s;}
 public bool Laden(string daten){if(string.IsNullOrEmpty(daten))return true;var t=daten.Split('|');if(t.Length!=seen.Count+2||(t[0]!="1"&&t[0]!="2")||t[1]!=saat.ToString(CultureInfo.InvariantCulture))return false;var vals=new double[seen.Count];var nach=new double[seen.Count];for(int i=0;i<seen.Count;i++){var a=t[i+2].Split(':');if(a.Length!=(t[0]=="1"?2:3)||a[0]!=seen[i].id||!double.TryParse(a[1],NumberStyles.Float,CultureInfo.InvariantCulture,out vals[i])||double.IsNaN(vals[i])||double.IsInfinity(vals[i])||vals[i]<0||vals[i]>seen[i].wasser.Kapazitaet)return false;if(a.Length==3&&(!double.TryParse(a[2],NumberStyles.Float,CultureInfo.InvariantCulture,out nach[i])||double.IsNaN(nach[i])||double.IsInfinity(nach[i])||nach[i]<0))return false;}for(int i=0;i<seen.Count;i++){seen[i].wasser.SetzeZustand(vals[i],nach[i]);seen[i].sichtPegel=seen[i].wasser.Pegel;Maske(seen[i]);}Revision++;return true;}
}
}
