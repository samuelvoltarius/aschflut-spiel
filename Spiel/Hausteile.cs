using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Zerlegt ein Pilgerhaus in Bauteile und Mauerfelder. Die Weltnetze sind auf der Grafikkarte nicht lesbar, deshalb werden
// dieselben Punkte noch einmal aus der Weltdatei gelesen, an einem Raster geschnitten und je Feld ein- oder ausgeblendet.
public sealed class Hausteile:IDisposable {
 public const int Spalten=12,Reihen=10,Felder=Spalten*Reihen;
 const float Boden=.53f,Feldhoch=.51f,Traufe=2.98f,First=5.48f,Neigung=.923f,Dicke=.2f;
 struct Punkt {public Vector3 p,n;public Color32 c;public Vector2 uv;}
 sealed class Netz {
   public string stoff;public Material material;public readonly List<Punkt> punkte=new List<Punkt>();
   public readonly List<int>[] felder=new List<int>[Felder];public Mesh mesh,fall;public MeshRenderer r,rf;
 }
 sealed class Teil {public readonly Dictionary<string,Netz> netze=new Dictionary<string,Netz>();public GameObject ort,sturz;public ulong a,b;public bool gesetzt;}
 readonly Teil[] teile=new Teil[Fahrt.Bauteile+1];
 public readonly GameObject wurzel;
 public int Dreiecke{get;private set;}
 public int Sichtbar(int t){int n=0;foreach(var e in teile[t].netze.Values)if(e.mesh)n+=(int)e.mesh.GetIndexCount(0)/3;return n;}
 public static float Dachhoch(float x)=>First-Neigung*Abs(x);
 public Hausteile(Gestalt bau,Transform haus,List<KeyValuePair<int,Material>> netze){
   wurzel=Daten.Gruppe("Pilgerhaus · Bauteile",haus);
   for(int i=0;i<teile.Length;i++)teile[i]=new Teil();
   using(var datei=File.OpenRead(Daten.Pfad(bau.daten.name+".bin")))
     foreach(var e in netze)Lesen(datei,bau.daten.satz.geos[e.Key],e.Value);
   for(int t=0;t<teile.Length;t++){
     var teil=teile[t];teil.ort=Daten.Gruppe("Bauteil "+t,wurzel.transform);
     foreach(var n in teil.netze.Values){n.mesh=Bau(n);n.r=Bild(teil.ort.transform,n,n.mesh);}
     if(t==4||t==5){teil.sturz=Daten.Gruppe("Gestürztes Dach "+t,wurzel.transform);foreach(var n in teil.netze.Values){if(n.stoff=="Ziegel"||n.stoff=="Ruß")continue;n.fall=Bau(n);n.rf=Bild(teil.sturz.transform,n,n.fall);Zeigen(n,n.fall,f=>Los(f,9)>.24f);}teil.sturz.SetActive(false);}
     Setzen(t,f=>true);
   }
 }
 // Fester Zufall je Feld.
 public static float Los(int feld,int saat){uint z=(uint)(feld*73856093)^(uint)(saat*19349663)^0x9e3779b9;z^=z>>13;z*=1274126177;z^=z>>16;return (z&0xffff)/65536f;}
 static void Lies(Stream s,byte[] b,int offset,int menge){s.Position=offset;for(int i=0;i<menge;){int n=s.Read(b,i,menge-i);if(n==0)throw new EndOfStreamException("Pilgerhaus");i+=n;}}
 void Lesen(Stream datei,Satz.Flaeche geo,Material stoff){
   var roh=new byte[geo.count*36];Lies(datei,roh,geo.offset,roh.Length);var ib=new byte[geo.indices*4];Lies(datei,ib,geo.offset+roh.Length,ib.Length);
   var ix=new int[geo.indices];Buffer.BlockCopy(ib,0,ix,0,ib.Length);var p=new Punkt[geo.count];
   for(int i=0;i<p.Length;i++){
     int o=i*36;float F(int j)=>BitConverter.ToSingle(roh,o+j*4);
     p[i]=new Punkt{p=new Vector3(F(0),F(1),F(2)),n=new Vector3(F(3),F(4),F(5)),c=new Color32(roh[o+24],roh[o+25],roh[o+26],roh[o+27]),uv=new Vector2(F(7),F(8))};
   }
   var a=new List<Punkt>();var b=new List<Punkt>();var offen=new List<List<Punkt>>();var weiter=new List<List<Punkt>>();
   for(int i=0;i+2<ix.Length;i+=3){
     offen.Clear();offen.Add(new List<Punkt>{p[ix[i]],p[ix[i+1]],p[ix[i+2]]});
     Schneiden(ref offen,ref weiter,0,0,1,0);
     Schneiden(ref offen,ref weiter,1,Boden,Reihen+1,Feldhoch);
     foreach(var v in offen.ToArray()){
       var m=Mitte(v);var n=v[0].n;int t=Zuteilen(m,n,stoff.name);
       var stuecke=new List<List<Punkt>>{v};
       if(t<2||t>=4&&t<6)Schneiden(ref stuecke,ref weiter,2,-2.66f,Spalten+1,5.32f/Spalten);else if(t<4)Schneiden(ref stuecke,ref weiter,0,-3.07f,Spalten+1,6.14f/Spalten);
       foreach(var q in stuecke)Ablegen(t,q,stoff);
     }
   }
 }
 static Vector3 Mitte(List<Punkt> v){var m=Vector3.zero;foreach(var q in v)m+=q.p;return m/v.Count;}
 static int Zuteilen(Vector3 m,Vector3 n,string stoff){
   if(m.y<Boden+.02f)return 6;
   if(stoff=="Ziegel"||stoff=="Ruß")return 5;
   bool giebel=Abs(n.z)>.8f&&Abs(m.z)>2f&&m.y<Dachhoch(m.x)+.05f;
   if(!giebel&&m.y>Min(3.02f,Dachhoch(m.x)-.2f))return m.x>=0?4:5;
   if(giebel&&m.y>3.1f)return m.z>=0?2:3;
   return Abs(m.x)/2.55f>=Abs(m.z)/2.16f?m.x>=0?0:1:m.z>=0?2:3;
 }
 static int Feld(int t,Vector3 m){
   if(t>=6)return 0;
   if(t>=4)return Clamp((int)((1-Abs(m.x)/3.07f)*8),0,7)*Spalten+Clamp((int)((m.z+2.66f)/5.32f*Spalten),0,Spalten-1);
   int reihe=Clamp((int)((m.y-Boden)/Feldhoch),0,Reihen-1);
   return reihe*Spalten+(t<2?Clamp((int)((m.z+2.66f)/5.32f*Spalten),0,Spalten-1):Clamp((int)((m.x+3.07f)/6.14f*Spalten),0,Spalten-1));
 }
 // Schneidet alle Vielecke an mehreren parallelen Ebenen.
 static void Schneiden(ref List<List<Punkt>> l,ref List<List<Punkt>> puffer,int achse,float start,int zahl,float schritt){
   for(int e=0;e<zahl;e++){
     float w=start+e*schritt;puffer.Clear();
     foreach(var v in l){
       float lo=1e9f,hi=-1e9f;foreach(var q in v){lo=Min(lo,q.p[achse]);hi=Max(hi,q.p[achse]);}
       if(hi<=w+.001f||lo>=w-.001f){puffer.Add(v);continue;}
       var u=new List<Punkt>();var o=new List<Punkt>();
       for(int i=0;i<v.Count;i++){
         var a=v[i];var b=v[(i+1)%v.Count];float da=a.p[achse]-w,db=b.p[achse]-w;
         if(da<=0)u.Add(a);if(da>=0)o.Add(a);
         if(da<0&&db>0||da>0&&db<0){float s=da/(da-db);var m=new Punkt{p=Vector3.Lerp(a.p,b.p,s),n=Vector3.Lerp(a.n,b.n,s),c=Color32.Lerp(a.c,b.c,s),uv=Vector2.Lerp(a.uv,b.uv,s)};u.Add(m);o.Add(m);}
       }
       if(u.Count>2)puffer.Add(u);if(o.Count>2)puffer.Add(o);
     }
     var t=l;l=puffer;puffer=t;
   }
 }
 void Ablegen(int t,List<Punkt> v,Material stoff){
   var teil=teile[t];if(!teil.netze.TryGetValue(stoff.name,out var n))teil.netze[stoff.name]=n=new Netz{stoff=stoff.name,material=stoff};
   var m=Mitte(v);int f=Feld(t,m);var l=n.felder[f]??(n.felder[f]=new List<int>());
   Faecher(n,l,v,Vector3.zero,1);
   // Putz und Giebel sind in der Welt nur Haut; gebrochen zeigen sie Mauerstärke.
   bool haut=t<4&&(stoff.name=="Kalk"||stoff.name=="Dach")&&Abs(v[0].n.y)<.3f;if(!haut)return;
   var tief=-v[0].n.normalized*Dicke;Faecher(n,l,v,tief,-1);
   for(int i=0;i<v.Count;i++){
     var a=v[i];var b=v[(i+1)%v.Count];if((a.p-b.p).sqrMagnitude<.0004f)continue;
     var q=Vector3.Cross(b.p-a.p,tief).normalized;int k=n.punkte.Count;
     Punkt P(Punkt x,Vector3 d,float u)=>new Punkt{p=x.p+d,n=q,c=x.c,uv=x.uv+new Vector2(u,0)};
     n.punkte.Add(P(a,Vector3.zero,0));n.punkte.Add(P(b,Vector3.zero,0));n.punkte.Add(P(b,tief,.1f));n.punkte.Add(P(a,tief,.1f));
     l.Add(k);l.Add(k+1);l.Add(k+2);l.Add(k);l.Add(k+2);l.Add(k+3);
   }
 }
 static void Faecher(Netz n,List<int> l,List<Punkt> v,Vector3 d,int seite){
   int k=n.punkte.Count;foreach(var q in v){var x=q;x.p+=d;x.n*=seite;n.punkte.Add(x);}
   for(int i=1;i+1<v.Count;i++){l.Add(k);l.Add(seite>0?k+i:k+i+1);l.Add(seite>0?k+i+1:k+i);}
 }
 Mesh Bau(Netz n){
   var m=new Mesh{name="Bauteil "+n.stoff,indexFormat=n.punkte.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
   var p=new List<Vector3>();var nn=new List<Vector3>();var c=new List<Color32>();var uv=new List<Vector2>();foreach(var q in n.punkte){p.Add(q.p);nn.Add(q.n);c.Add(q.c);uv.Add(q.uv);}
   m.SetVertices(p);m.SetNormals(nn);m.SetColors(c);m.SetUVs(0,uv);foreach(var l in n.felder)if(l!=null)Dreiecke+=l.Count/3;return m;
 }
 static MeshRenderer Bild(Transform t,Netz n,Mesh m){
   var o=Daten.Gruppe(n.stoff,t);o.layer=27;o.AddComponent<MeshFilter>().sharedMesh=m;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=n.material;
   r.shadowCastingMode=ShadowCastingMode.TwoSided;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;return r;
 }
 static void Zeigen(Netz n,Mesh m,Func<int,bool> an){var l=new List<int>();for(int f=0;f<Felder;f++)if(n.felder[f]!=null&&an(f))l.AddRange(n.felder[f]);m.SetTriangles(l,0,false);m.RecalculateBounds();}
 public void Setzen(int t,Func<int,bool> an){
   var teil=teile[t];ulong a=0,b=0;for(int f=0;f<Felder;f++)if(an(f)){if(f<64)a|=1UL<<f;else b|=1UL<<f-64;}
   if(teil.gesetzt&&teil.a==a&&teil.b==b)return;
   teil.gesetzt=true;teil.a=a;teil.b=b;foreach(var n in teil.netze.Values)Zeigen(n,n.mesh,an);
 }
 public bool An(int t,int feld)=>feld<64?(teile[t].a>>feld&1)!=0:(teile[t].b>>feld-64&1)!=0;
 public bool Steht(int t,Vector3 ort)=>An(t,Feld(t,ort));
 public void Faerben(int t,Action<MeshRenderer,string> farbe){foreach(var n in teile[t].netze.Values){farbe(n.r,n.stoff);if(n.rf)farbe(n.rf,n.stoff);}}
 // Gestürzte Dachhälfte: schwenkt um ihre Traufe ins Haus. "tief" heißt, dass auch die tragende Wand fehlt.
 public void Sturz(int t,bool an,float weg,bool tief){
   var s=teile[t].sturz;if(!s)return;if(s.activeSelf!=an)s.SetActive(an);if(!an)return;
   float seite=t==4?1:-1,w=weg*weg;var angel=new Vector3(2.9f*seite,2.75f,0);
   var q=Quaternion.Euler(0,(t==4?3:-4)*w,(tief?47:t==4?73:64)*w*seite);var zug=new Vector3(tief?-.35f*seite*w:0,tief?-1.85f*w:0,0);
   var mass=new Vector3(1,1,Lerp(1,.8f,w));s.transform.localRotation=q;s.transform.localScale=mass;s.transform.localPosition=angel+zug-q*Vector3.Scale(mass,angel);
 }
 public void Dispose(){foreach(var t in teile)foreach(var n in t.netze.Values){Daten.Entferne(n.mesh);Daten.Entferne(n.fall);}if(wurzel)Daten.Entferne(wurzel);}
}
}
