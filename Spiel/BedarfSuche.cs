using System;using System.Collections;using System.Collections.Generic;using System.Diagnostics;using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 sealed class BedarfKnoten {public int x,y,folge;public float weg,wert;public BedarfKnoten vor;}
 sealed class BedarfKnotenOrdnung:IComparer<BedarfKnoten>{public int Compare(BedarfKnoten a,BedarfKnoten b){int c=a.wert.CompareTo(b.wert);return c!=0?c:a.folge.CompareTo(b.folge);}}
 // Independent incremental A*: no shared Wege heap and no reservations before commit.
 IEnumerator BedarfWegGestuft(Vector2 start,Vector2 ziel,Action<List<Vector2>> fertig){
  const float raster=.441f;int nx=Mathf.CeilToInt((g.max.x-g.min.x)/raster)+3,ny=Mathf.CeilToInt((g.max.y-g.min.y)/raster)+3;
  Func<int,int,Vector2> punkt=(x,y)=>g.min+new Vector2(x-1,y-1)*raster;
  var offen=new SortedSet<BedarfKnoten>(new BedarfKnotenOrdnung());var beste=new Dictionary<int,BedarfKnoten>();var geschlossen=new HashSet<int>();int folge=0;
  var zeit=Stopwatch.StartNew();int sx=Mathf.RoundToInt((start.x-g.min.x)/raster)+1,sy=Mathf.RoundToInt((start.y-g.min.y)/raster)+1;
  for(int dy=-3;dy<=3;dy++)for(int dx=-3;dx<=3;dx++){
   int x=sx+dx,y=sy+dy;if(x>=0&&y>=0&&x<nx&&y<ny){var q=punkt(x,y);if(BedarfFussFrei(q)&&g.Direkt(start,q,.34f,Offen)&&BedarfFussSegment(start,q)){float d=Vector2.Distance(start,q);var n=new BedarfKnoten{x=x,y=y,weg=d,wert=d+Vector2.Distance(q,ziel),folge=folge++};beste[y*nx+x]=n;offen.Add(n);}}
   if(zeit.Elapsed.TotalMilliseconds>=2){yield return null;zeit.Restart();}
  }
  while(offen.Count>0){
   var n=offen.Min;offen.Remove(n);int index=n.y*nx+n.x;if(geschlossen.Contains(index)||!beste.TryGetValue(index,out var aktuell)||aktuell!=n)continue;geschlossen.Add(index);var q=punkt(n.x,n.y);
   if((q-ziel).sqrMagnitude<2.1f&&g.Direkt(q,ziel,.34f,Offen)&&BedarfFussSegment(q,ziel)){var result=new List<Vector2>();for(var k=n;k!=null;k=k.vor)result.Add(punkt(k.x,k.y));result.Reverse();result.Add(ziel);fertig(result);yield break;}
   for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
    if(dx==0&&dy==0)continue;int x=n.x+dx,y=n.y+dy;if(x<0||y<0||x>=nx||y>=ny)continue;int nr=y*nx+x;
    if(!geschlossen.Contains(nr)){var v=punkt(x,y);float d=n.weg+Vector2.Distance(q,v);if((!beste.TryGetValue(nr,out var alt)||d<alt.weg)&&BedarfFussFrei(v)&&g.Direkt(q,v,.34f,Offen)&&BedarfFussSegment(q,v)){var neu=new BedarfKnoten{x=x,y=y,weg=d,wert=d+Vector2.Distance(v,ziel),vor=n,folge=folge++};beste[nr]=neu;offen.Add(neu);}}
    if(zeit.Elapsed.TotalMilliseconds>=2){yield return null;zeit.Restart();}
   }
  }
  fertig(null);
 }
 IEnumerator BedarfZugangGestuft(int ort,Vector2 richtung,Action<Vector2?> fertig){
  var mitte=MarktPosition(ort);var zeit=Stopwatch.StartNew();
  if(BedarfFussFrei(mitte)){fertig(mitte);yield break;}
  for(int ring=1;ring<=7;ring++)for(int i=0;i<16;i++){float winkel=i*Mathf.PI/8;var q=mitte+new Vector2(Mathf.Sin(winkel),Mathf.Cos(winkel))*ring;if(BedarfFussFrei(q)){fertig(q);yield break;}if(zeit.Elapsed.TotalMilliseconds>=2){yield return null;zeit.Restart();}}
  fertig(null);
 }
 public IEnumerator BedarfNachbestellenGestuft(Action<bool> fertig){
  var b=Markt.bedarf;if(b==null||b.AgrarFracht>0||(b.Status!=2&&b.Status!=3)||b.SeitMangel<20||b.Nachbestellt>0||p.hp<=0||k.gefahr>0||!BedarfNaheBewohner(b)){fertig(false);yield break;}
  var kandidaten=new List<int>();for(int i=0;i<5;i++)if(i!=b.Ziel&&MarktOrt(i)&&Markt.bestand[i*6+b.Art]-BedarfReserviert(i,b.Art)>0)kandidaten.Add(i);
  kandidaten.Sort((a,c)=>(MarktPosition(a)-MarktPosition(b.Ziel)).sqrMagnitude.CompareTo((MarktPosition(c)-MarktPosition(b.Ziel)).sqrMagnitude));
  int quelle=-1;float dist=float.PositiveInfinity;
  foreach(int i in kandidaten){
   if(Vector2.Distance(MarktPosition(i),MarktPosition(b.Ziel))-16>=dist)continue;bool aussen=i==4||b.Ziel==4;int innen=i==4?b.Ziel:i;
   if(aussen&&(innen<0||innen>2||g.strasse==null||WagenTiefe==null))continue;
   Vector2? start=null,ende=null;var e=BedarfZugangGestuft(aussen?innen:i,aussen?g.strasse.Punkt(0):MarktPosition(b.Ziel),v=>start=v);while(e.MoveNext())yield return null;if(!start.HasValue)continue;
   if(aussen)ende=g.strasse.Punkt(0);else{e=BedarfZugangGestuft(b.Ziel,MarktPosition(i),v=>ende=v);while(e.MoveNext())yield return null;}if(!ende.HasValue||!BedarfFussFrei(ende.Value))continue;
   List<Vector2> weg=null;e=BedarfWegGestuft(start.Value,ende.Value,v=>weg=v);while(e.MoveNext())yield return null;if(weg==null)continue;
   float d=0;var vor=start.Value;foreach(var q in weg){d+=Vector2.Distance(vor,q);vor=q;}
   bool frei=true;if(aussen){var zeit=Stopwatch.StartNew();for(int j=1;j<g.strasse.Punkte&&frei;j++){var q=g.strasse.Punkt(j);int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(vor,q)/.15f));for(int k=0;k<=n;k++){if(!BedarfFussFrei(Vector2.Lerp(vor,q,(float)k/n))){frei=false;break;}if(zeit.Elapsed.TotalMilliseconds>=2){yield return null;zeit.Restart();}}d+=Vector2.Distance(vor,q);vor=q;}if((vor-MarktPosition(4)).sqrMagnitude>64)frei=false;}
   if(frei&&d>0&&d<dist){quelle=i;dist=d;}
  }
  if(quelle<0||Markt.bedarf!=b||b.AgrarFracht>0||(b.Status!=2&&b.Status!=3)||b.SeitMangel<20||b.Nachbestellt>0||p.hp<=0||k.gefahr>0||!BedarfNaheBewohner(b)||!MarktOrt(quelle)){fertig(false);yield break;}
  int menge=Mathf.Min(b.Offen,Markt.bestand[quelle*6+b.Art]-BedarfReserviert(quelle,b.Art));if(menge<=0){fertig(false);yield break;}b.NachbestellOrt=quelle;b.Nachbestellt=menge;b.NachbestellMeter=dist;geaendert=true;fertig(true);
 }
}}
