using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Spielerzentrierte Geländekacheln außerhalb des unveränderten Bestands.
// Die erste Kachel entsteht synchron, danach höchstens eine pro Bild.
public sealed class WeltStream:IDisposable {
 const int Kante=32,Radius=5,NahRadius=2;
 sealed class Kachel {public GameObject root;public Mesh boden,wasser;public bool fein;public int wasserRevision;}
 readonly Dictionary<long,Kachel> aktiv=new Dictionary<long,Kachel>();
 readonly HashSet<long> wagenKacheln=new HashSet<long>();
 readonly Weltmodell modell;readonly Strassenbau strasse;readonly WeltPflanzen pflanzen;readonly Transform parent;readonly Material bodenstoff,wasserstoff;
 public int Anzahl=>aktiv.Count;public int Pflanzen=>pflanzen?.Bestand??0;
 public WeltStream(Weltmodell modell,Transform parent,Raum vorlage,WeltPflanzen pflanzen=null,Strassenbau strasse=null){
  this.modell=modell??throw new ArgumentNullException(nameof(modell));this.parent=parent;this.pflanzen=pflanzen;this.strasse=strasse;
  foreach(var m in vorlage.stoff){if(m.name=="Talgrund")bodenstoff=m;else if(m.name=="Lache")wasserstoff=m;}
  if(!bodenstoff||!wasserstoff)throw new InvalidOperationException("Weltstream: Boden-/Wassermaterial fehlt");
 }
 static long Key(int x,int z)=>((long)x<<32)|(uint)z;
 static bool Bestand(int x,int z)=>x>=0&&x<13&&z>=0&&z<13;
 static int Ix(float x)=>Mathf.FloorToInt((x+208)/Kante);
 static int Iz(float z)=>Mathf.FloorToInt((z+240)/Kante);
 public bool Geladen(Vector2 p)=>Bestand(Ix(p.x),Iz(p.y))||aktiv.TryGetValue(Key(Ix(p.x),Iz(p.y)),out var k)&&k.fein;
 public bool Sichtbar(Vector2 p)=>Bestand(Ix(p.x),Iz(p.y))||aktiv.ContainsKey(Key(Ix(p.x),Iz(p.y)));
 // Eine real angeforderte Wagenkachel bleibt für die Dauer der Fahrt geladen.
 public bool SichereWagenKachel(Vector2 p){
  int x=Ix(p.x),z=Iz(p.y);if(Bestand(x,z))return false;
  long key=Key(x,z);wagenKacheln.Add(key);
  if(aktiv.TryGetValue(key,out var k)&&k.fein)return false;
  Ersetze(x,z,true);return true;
 }
 public void WagenKachelnFreigeben()=>wagenKacheln.Clear();
 // O07: Dieselbe Kachel in Stücken, damit keine Wegsuche für sie ein Bild anhält. Keine Kachel nötig: long.MinValue.
 public const int KachelTeile=70;IEnumerator<int> bau;long bauKey;
 public static long WagenKachel(Vector2 p){int x=Ix(p.x),z=Iz(p.y);return Bestand(x,z)?long.MinValue:Key(x,z);}
 public void WagenKachelTeil(Vector2 p,bool ganz){
  int x=Ix(p.x),z=Iz(p.y);if(Bestand(x,z))return;long key=Key(x,z);wagenKacheln.Add(key);
  if(aktiv.TryGetValue(key,out var k)&&k.fein){if(bauKey==key)bau=null;return;}
  if(bau==null||bauKey!=key){bau=ErzeugeTeile(x,z,true).GetEnumerator();bauKey=key;}
  do{if(!bau.MoveNext()){bau=null;Physics.SyncTransforms();return;}}while(ganz);
 }
 // Kern und bisheriger Fünferring bleiben vollständig. Für weitere Kacheln
 // zählt die Entfernung zur nächsten Kante, nicht zum Zellmittelpunkt.
 static bool Reichweite(int x,int z,Vector2 p,float m){
  float dx=Mathf.Max(0,Mathf.Abs(-208+(x+.5f)*Kante-p.x)-Kante*.5f);
  float dz=Mathf.Max(0,Mathf.Abs(-240+(z+.5f)*Kante-p.y)-Kante*.5f);
  return dx*dx+dz*dz<=m*m;
 }
 public void Tick(Vector2 p){
  int x=Ix(p.x),z=Iz(p.y);var weg=new List<long>();
  float ladeweite=(pflanzen?.Ladeweite(p)??0f)+Kante;
  int ring=Math.Max(Radius,Mathf.FloorToInt(ladeweite/Kante)+1);
  foreach(var item in aktiv){
   int ax=(int)(item.Key>>32),az=unchecked((int)(uint)item.Key);
   if(wagenKacheln.Contains(item.Key))continue;
   if((Math.Abs(ax-x)>Radius+1||Math.Abs(az-z)>Radius+1)&&!Reichweite(ax,az,p,ladeweite+Kante))weg.Add(item.Key);
  }
  foreach(long key in weg){Entferne(aktiv[key]);aktiv.Remove(key);pflanzen?.Entferne((int)(key>>32),unchecked((int)(uint)key));}
  if(modell.Seen!=null){long stale=0;bool gefundenWasser=false;foreach(var item in aktiv){int ax=(int)(item.Key>>32),az=unchecked((int)(uint)item.Key);double px=-208+(ax+.5)*Kante,pz=-240+(az+.5)*Kante;if(item.Value.wasserRevision!=modell.Seen.Revision&&(modell.Seen.Nahe(px,pz)||(modell.Baeche!=null&&modell.Baeche.Nahe(px,pz)))){stale=item.Key;gefundenWasser=true;break;}}if(gefundenWasser){int sx=(int)(stale>>32),sz=unchecked((int)(uint)stale);bool feinWasser=aktiv[stale].fein;Ersetze(sx,sz,feinWasser);return;}}
  if(!Bestand(x,z)&&(!aktiv.TryGetValue(Key(x,z),out var hier)||!hier.fein)){Ersetze(x,z,true);return;}
  int bx=0,bz=0,best=int.MaxValue;bool gefunden=false,fein=false;
  for(int dz=-ring;dz<=ring;dz++)for(int dx=-ring;dx<=ring;dx++){
   int xx=x+dx,zz=z+dz;if(Bestand(xx,zz))continue;
   bool zusatz=Math.Abs(dx)>Radius||Math.Abs(dz)>Radius;
   if(zusatz&&!Reichweite(xx,zz,p,ladeweite))continue;
   bool sollFein=Math.Abs(dx)<=NahRadius&&Math.Abs(dz)<=NahRadius;
   bool vorhanden=aktiv.TryGetValue(Key(xx,zz),out var alt);
   // Feine Kacheln erst im Außenbereich herunterstufen, um Flattern zu vermeiden.
   bool herunter=vorhanden&&alt.fein&&!wagenKacheln.Contains(Key(xx,zz))&&(Math.Abs(dx)>NahRadius+1||Math.Abs(dz)>NahRadius+1);
   if(vorhanden&&(!sollFein||alt.fein)&&!herunter)continue;
   double px=-208+(xx+.5)*Kante,pz=-240+(zz+.5)*Kante;
   if(px< -Weltmodell.Grenze||px>=Weltmodell.Grenze||pz< -Weltmodell.Grenze||pz>=Weltmodell.Grenze)continue;
   int ab=dx*dx+dz*dz+(zusatz?2*Radius*Radius:0);if(ab<best){best=ab;bx=xx;bz=zz;gefunden=true;fein=sollFein;}
  }
  if(gefunden)Ersetze(bx,bz,fein);
 }
 void Ersetze(int x,int z,bool fein){
  foreach(int _ in ErzeugeTeile(x,z,fein)){}
 }
 // Die alte Fassung der Kachel bleibt stehen, bis die neue fertig ist.
 IEnumerable<int> ErzeugeTeile(int x,int z,bool fein){
  int revision=modell.Seen?.Revision??0;
  int Raster=fein?64:16;float Schritt=Kante/(float)Raster;
  float x0=-208+x*Kante,z0=-240+z*Kante;int seite=Raster+1,n=seite*seite,gesamt=n+(fein?0:4*seite);
  var v=new Vector3[gesamt];var normal=new Vector3[gesamt];var uv=new Vector2[gesamt];var farbe=new Color32[gesamt];
  var w=new Vector3[gesamt];var wasserfarbe=new Color32[gesamt];var nass=new bool[gesamt];bool hatWasser=false;
  for(int j=0;j<=Raster;j++)for(int i=0;i<=Raster;i++){
   int k=j*seite+i;float px=x0+i*Schritt,pz=z0+j*Schritt;var o=modell.Ort(px,pz);
   float h=(float)o.Hoehe;v[k]=new Vector3(i*Schritt,h,-j*Schritt);
   // Gleiche Welt-UV-Skalierung und Farbkodierung wie der bestehende Talgrund.
   uv[k]=new Vector2(px*.337f,-pz*.337f);
   float fels=o.SubstratFels,feuchte=o.Feuchte;
   farbe[k]=new Color32((byte)Mathf.Clamp(193-9*fels+3*feuchte,0,255),(byte)Mathf.Clamp(180-8*fels+5*feuchte,0,255),(byte)Mathf.Clamp(187-12*fels+2*feuchte,0,255),(byte)Mathf.RoundToInt(255*(strasse?.Strassenmaske(new Vector2(px,pz))??0)));
   wasserfarbe[k]=new Color32(255,255,255,255);
   nass[k]=o.Wasser;hatWasser|=o.Wasser;w[k]=new Vector3(i*Schritt,o.Wasser?(float)o.Wasserstand:h-.04f,-j*Schritt);
   if(i==Raster)yield return j;
  }
  // An trockenen Randpunkten die benachbarte Wasserhöhe fortsetzen; der
  // Boden schneidet die Fläche, statt schräg ansteigende Wasserkeile zu bauen.
  if(hatWasser)for(int j=0;j<=Raster;j++)for(int i=0;i<=Raster;i++){
   int k=j*seite+i;if(nass[k])continue;float sum=0;int zahl=0;
   for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){
    int xx=i+dx,zz=j+dz;if(xx<0||xx>Raster||zz<0||zz>Raster)continue;int m=zz*seite+xx;if(nass[m]){sum+=w[m].y;zahl++;}
   }
   if(zahl>0){var q=w[k];q.y=sum/zahl;w[k]=q;}
  }
  for(int j=0;j<=Raster;j++)for(int i=0;i<=Raster;i++){
   int k=j*seite+i;float px=x0+i*Schritt,pz=z0+j*Schritt;
   float l=i>0?v[k-1].y:(float)modell.Ort(px-Schritt,pz).Hoehe;
   float r=i<Raster?v[k+1].y:(float)modell.Ort(px+Schritt,pz).Hoehe;
   float u=j>0?v[k-seite].y:(float)modell.Ort(px,pz-Schritt).Hoehe;
   float d=j<Raster?v[k+seite].y:(float)modell.Ort(px,pz+Schritt).Hoehe;
   normal[k]=new Vector3(l-r,2*Schritt,d-u).normalized;
  }
  yield return Raster+1;
  var idx=new int[Raster*Raster*6+(fein?0:4*Raster*6)];var wi=new List<int>();int t=0;
  for(int j=0;j<Raster;j++)for(int i=0;i<Raster;i++){
   int a=j*seite+i,b=a+1,c=a+seite,d=c+1;
   idx[t++]=a;idx[t++]=b;idx[t++]=c;idx[t++]=b;idx[t++]=d;idx[t++]=c;
   if(nass[a]||nass[b]||nass[c]){wi.Add(a);wi.Add(b);wi.Add(c);}
   if(nass[b]||nass[d]||nass[c]){wi.Add(b);wi.Add(d);wi.Add(c);}
  }
  // Kurze geometrische Randstreifen schließen T-Nähte zwischen Detailstufen.
  if(!fein)for(int seiteNr=0;seiteNr<4;seiteNr++){
   int baseIndex=n+seiteNr*seite;
   for(int i=0;i<=Raster;i++){
    int oben=seiteNr==0?i:seiteNr==1?i*seite+Raster:seiteNr==2?Raster*seite+(Raster-i):(Raster-i)*seite;
    int unten=baseIndex+i;v[unten]=v[oben]+Vector3.down*2;w[unten]=w[oben];normal[unten]=normal[oben];uv[unten]=uv[oben];farbe[unten]=farbe[oben];wasserfarbe[unten]=wasserfarbe[oben];
   }
   for(int i=0;i<Raster;i++){
    int a=seiteNr==0?i:seiteNr==1?i*seite+Raster:seiteNr==2?Raster*seite+(Raster-i):(Raster-i)*seite;
    int b=seiteNr==0?i+1:seiteNr==1?(i+1)*seite+Raster:seiteNr==2?Raster*seite+(Raster-i-1):(Raster-i-1)*seite;
    int c=baseIndex+i,d=c+1;idx[t++]=a;idx[t++]=c;idx[t++]=b;idx[t++]=b;idx[t++]=c;idx[t++]=d;
   }
  }
  yield return Raster+2;if(aktiv.TryGetValue(Key(x,z),out var alt)){Entferne(alt);aktiv.Remove(Key(x,z));}
  var root=Daten.Gruppe($"Weltkachel {x}/{z}",parent);root.transform.position=new Vector3(x0,0,-z0);root.layer=27;
  var mesh=new Mesh{name="Weltboden"};mesh.vertices=v;mesh.normals=normal;mesh.uv=uv;mesh.colors32=farbe;mesh.triangles=idx;mesh.RecalculateBounds();
  root.AddComponent<MeshFilter>().sharedMesh=mesh;root.AddComponent<MeshRenderer>().sharedMaterial=bodenstoff;if(fein)root.AddComponent<MeshCollider>().sharedMesh=mesh;
  Mesh wm=null;if(hatWasser&&wi.Count>0){
   var go=Daten.Gruppe("Weltwasser",root.transform);go.layer=27;wm=new Mesh{name="Weltwasser"};wm.vertices=w;wm.uv=uv;wm.colors32=wasserfarbe;wm.triangles=wi.ToArray();wm.RecalculateNormals();wm.RecalculateBounds();
   go.AddComponent<MeshFilter>().sharedMesh=wm;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=wasserstoff;renderer.shadowCastingMode=ShadowCastingMode.Off;
  }
  aktiv.Add(Key(x,z),new Kachel{root=root,boden=mesh,wasser=wm,fein=fein,wasserRevision=revision});pflanzen?.Setze(x,z);
 }
 static void Entferne(Kachel k){if(k.root)k.root.SetActive(false);Daten.Entferne(k.root);Daten.Entferne(k.boden);Daten.Entferne(k.wasser);}
 public void Dispose(){foreach(var k in aktiv.Values)Entferne(k);aktiv.Clear();wagenKacheln.Clear();}
}
}
