using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Sichtbare Folgen der Hausschäden im Glockenbruch. Heile Häuser bleiben unverändert in der Welt; sobald ein Bauteil Löcher
// bekommt oder fällt, übernimmt die zerlegte Fassung (Hausteile). Schutt, Risse und Splitter nutzen eigene Stoffkopien,
// Färbung läuft über Property-Blöcke, geteilte Stoffe bleiben unberührt.
public sealed class Hausbruch:IDisposable {
 const int Splitter=64,Rissplaetze=14,Ebene=27;
 static readonly string[] Dachstoffe={"Dach","Ziegel","Schiefer"};
 sealed class Teil {
   public Transform tr;public MeshRenderer r;public int netz;public string stoff;public bool dach;
   public Vector3 lo,hi;public Vector4 dye,feuer;public bool farbig,gluehend;
 }
 sealed class Stueck {
   public Transform tr;public MeshRenderer r;public Vector3 v,dreh,mass;public float leben;public bool ruht;
 }
 sealed class Rissbild {public GameObject o;public int teil;public Vector3 ort;}
 sealed class Schutt {public Transform tr;public Vector3 von,nach;public Quaternion lage;public float zeit;}
 sealed class Haus {
   public int nr;public Transform wurzel;
   public readonly List<Teil> teile=new List<Teil>();
   public Vector3 lo=new Vector3(1e9f,1e9f,1e9f),hi=new Vector3(-1e9f,-1e9f,-1e9f);
   public float dachFuss,last=-1,tonung;public long zeichen;
   public Hausteile netz;public bool zerlegt;
   public readonly float[] fall=new float[Fahrt.Bauteile];
   public readonly List<Schutt>[] haufen=new List<Schutt>[Fahrt.Bauteile];
   public readonly Material[] stoffe=new Material[4];
   public readonly List<Rissbild> risse=new List<Rissbild>();
 }
 struct Verzug {public float zeit;public int haus,art,teil;}
 public Action<string,Vector2,float,float> Ton;
 readonly Fahrt f;
 readonly Gestalt bau;
 readonly Lichtschrift funken;
 readonly Transform wurzel;
 readonly List<Haus> haeuser=new List<Haus>();
 readonly List<Stueck> splitter=new List<Stueck>();
 readonly List<Verzug> verzug=new List<Verzug>();
 readonly List<Material> eigene=new List<Material>();
 readonly List<Mesh> netze=new List<Mesh>();
 readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
 readonly System.Random zufall=new System.Random(4711);
 Mesh wuerfel;
 int naechster;
 public Hausbruch(Fahrt fahrt,Gestalt gestalt,Lichtschrift funkeln){
   f=fahrt;bau=gestalt;funken=funkeln;
   wurzel=Daten.Gruppe("Hausbruch · Trümmer",bau.ort).transform;
   wuerfel=Wuerfel();netze.Add(wuerfel);
   var knoten=bau.daten.satz.objects;
   for(int i=0;i<knoten.Length;i++){
     if(knoten[i].label!="Pilgerhaus")continue;
     var t=bau.knoten[i];
     int nr=Zuordnen(new Vector2(t.position.x,-t.position.z));
     if(nr<0||Nummer(nr)!=null)continue;
     var h=Bauen(nr,t);
     if(h!=null)haeuser.Add(h);
   }
   if(haeuser.Count>0){
     Physics.SyncTransforms();
     foreach(var h in haeuser)Details(h);
     for(int i=0;i<Splitter;i++){
       var s=new Stueck();
       var o=Daten.Gruppe("Splitter",wurzel);o.layer=Ebene;
       o.AddComponent<MeshFilter>().sharedMesh=wuerfel;
       s.r=o.AddComponent<MeshRenderer>();Stil(s.r,true);
       s.tr=o.transform;o.SetActive(false);splitter.Add(s);
     }
   }
   Tick(0,true);
 }
 public int Anzahl=>haeuser.Count;
 public int Fliegend{get{int n=0;foreach(var s in splitter)if(s.tr.gameObject.activeSelf)n++;return n;}}
 Haus Nummer(int nr){foreach(var h in haeuser)if(h.nr==nr)return h;return null;}
 static int Zuordnen(Vector2 ort){
   int best=-1;float d=1.5f;
   for(int i=0;i<Fahrt.HausAnzahl;i++){
     float e=Vector2.Distance(ort,Fahrt.HausOrt[i]);
     if(e<d){d=e;best=i;}
   }
   return best;
 }
 static void Stil(MeshRenderer r,bool schatten){
   r.shadowCastingMode=schatten?ShadowCastingMode.On:ShadowCastingMode.Off;
   r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
 }
 static void Huelle(Transform haus,Transform kind,Mesh netz,out Vector3 lo,out Vector3 hi){
   lo=new Vector3(1e9f,1e9f,1e9f);hi=new Vector3(-1e9f,-1e9f,-1e9f);
   var b=netz.bounds;
   for(int i=0;i<8;i++){
     var c=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
     var p=haus.InverseTransformPoint(kind.TransformPoint(c));
     lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);
   }
 }
 int Netznummer(Transform c){var l=bau.daten.satz.objects;for(int i=0;i<l.Length;i++)if(bau.knoten[i]==c)return l[i].mesh;return -1;}
 static bool IstDach(string stoff){return Array.IndexOf(Dachstoffe,stoff)>=0;}
 Haus Bauen(int nr,Transform t){
   var h=new Haus{nr=nr,wurzel=t};
   var rohe=new List<Teil>();
   foreach(Transform c in t){
     var r=c.GetComponent<MeshRenderer>();var mf=c.GetComponent<MeshFilter>();
     if(!r||!mf||!mf.sharedMesh||!r.sharedMaterial)continue;
     var k=new Teil{tr=c,r=r,netz=Netznummer(c),stoff=r.sharedMaterial.name};
     Huelle(t,c,mf.sharedMesh,out k.lo,out k.hi);
     var m=r.sharedMaterial;
     if(m.HasProperty("_Dye")){k.dye=m.GetVector("_Dye");k.farbig=true;}
     if(m.HasProperty("_Fire")){k.feuer=m.GetVector("_Fire");k.gluehend=true;}
     rohe.Add(k);
   }
   if(rohe.Count==0)return null;
   float dachMin=float.MaxValue;
   foreach(var k in rohe)if(IstDach(k.stoff))dachMin=Min(dachMin,k.lo.y);
   bool hatDach=dachMin<1e8f;
   foreach(var k in rohe){
     k.dach=hatDach&&(IstDach(k.stoff)||k.lo.y>=dachMin-.15f);
     if(!k.dach){h.lo=Vector3.Min(h.lo,k.lo);h.hi=Vector3.Max(h.hi,k.hi);}
   }
   if(h.lo.x>1e8f){h.lo=rohe[0].lo;h.hi=rohe[0].hi;}
   h.dachFuss=hatDach?dachMin:h.hi.y;
   h.teile.AddRange(rohe);
   h.stoffe[0]=Kopie(h,"Stein",new Color(.46f,.44f,.41f),"Quader","Granit");
   h.stoffe[1]=Kopie(h,"Putz",new Color(.62f,.58f,.5f),"Kalk");
   h.stoffe[2]=Kopie(h,"Holz",new Color(.3f,.22f,.15f),"Balken");
   h.stoffe[3]=Kopie(h,"Dach",new Color(.4f,.3f,.26f),"Ziegel","Schiefer","Dach");
   return h;
 }
 // Eigene Kopie eines Hausstoffs, leicht zum Staub hin gefärbt. Der geteilte Welt-Stoff bleibt unverändert.
 Material Kopie(Haus h,string name,Color staub,params string[] quellen){
   Material src=null;
   foreach(var q in quellen){
     foreach(var k in h.teile)if(k.stoff==q){src=k.r.sharedMaterial;break;}
     if(src)break;
   }
   if(!src)src=h.teile[0].r.sharedMaterial;
   var m=new Material(src){name="Hausbruch · "+name};
   if(m.HasProperty("_Dye")){
     var d=(Vector4)m.GetVector("_Dye");
     m.SetVector("_Dye",new Vector4(Lerp(d.x,staub.r,.3f),Lerp(d.y,staub.g,.3f),Lerp(d.z,staub.b,.3f),d.w));
   }
   eigene.Add(m);return m;
 }
 // Risse (an der echten Wandfläche per Strahl gesucht, nie schwebend) und Schutt (deterministisch im Grundriss).
 void Details(Haus h){
   var rnd=new System.Random(nrSaat(h.nr));
   var risstoff=new Material[2];
   for(int j=0;j<2;j++){
     risstoff[j]=Kopie(h,"Riss "+j,j==0?new Color(.04f,.035f,.03f):new Color(.16f,.07f,.04f),"Kalk","Quader");
     if(risstoff[j].HasProperty("_Dye"))risstoff[j].SetVector("_Dye",j==0?new Vector4(.05f,.045f,.04f,1):new Vector4(.14f,.06f,.035f,1));
     if(risstoff[j].HasProperty("_Fire"))risstoff[j].SetVector("_Fire",Vector4.zero);
   }
   var risse=new Mesh[3];
   for(int j=0;j<3;j++){risse[j]=Riss(h.nr*3+j);netze.Add(risse[j]);}
   float oben=Max(h.lo.y+1.2f,Min(h.hi.y,h.dachFuss)*.86f);
   for(int i=0;i<Rissplaetze*3&&h.risse.Count<Rissplaetze;i++){
     int seite=i%4;
     float y=Lerp(h.lo.y+.7f,oben,(float)rnd.NextDouble());
     float u=(float)rnd.NextDouble();
     Vector3 von,dir;
     if(seite<2){
       float z=Lerp(h.lo.z+.5f,h.hi.z-.5f,u);
       von=new Vector3(seite==0?h.hi.x+1.6f:h.lo.x-1.6f,y,z);dir=new Vector3(seite==0?-1:1,0,0);
     }else{
       float x=Lerp(h.lo.x+.5f,h.hi.x-.5f,u);
       von=new Vector3(x,y,seite==2?h.hi.z+1.6f:h.lo.z-1.6f);dir=new Vector3(0,0,seite==2?-1:1);
     }
     if(!Physics.Raycast(h.wurzel.TransformPoint(von),h.wurzel.TransformDirection(dir),out var treffer,3.6f,1<<Ebene,QueryTriggerInteraction.Ignore))continue;
     if(!treffer.collider.transform.IsChildOf(h.wurzel)||Abs(treffer.normal.y)>.5f)continue;
     var o=Daten.Gruppe("Riss",wurzel);o.layer=Ebene;
     o.AddComponent<MeshFilter>().sharedMesh=risse[i%3];
     var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=risstoff[rnd.NextDouble()<.7?0:1];Stil(r,false);
     float gr=1f+(float)rnd.NextDouble()*.9f;
     o.transform.SetPositionAndRotation(treffer.point+treffer.normal*.02f,
       Quaternion.LookRotation(-treffer.normal,Vector3.up)*Quaternion.Euler(0,0,(float)(rnd.NextDouble()-.5)*50));
     o.transform.localScale=new Vector3(gr,gr*1.5f,1);
     o.SetActive(false);var lokal=h.wurzel.InverseTransformPoint(treffer.point);
     h.risse.Add(new Rissbild{o=o,teil=seite,ort=lokal});
   }
   for(int t=0;t<Fahrt.Bauteile;t++)h.haufen[t]=Haufen(h,t);
 }
 // Schutthaufen eines Bauteils: Platten, Quader und Balken, vor der Wand aufgeschüttet, beim Dach im Haus.
 List<Schutt> Haufen(Haus h,int t){
   var rnd=new System.Random(nrSaat(h.nr)+t*101);float Z(float a,float b)=>Lerp(a,b,(float)rnd.NextDouble());
   var l=new List<Schutt>();int zahl=t<4?26:9;
   for(int i=0;i<zahl;i++){
     bool balken=t>=4||i%7==3;Vector3 nach,von;float hoch;
     if(t<4){
       float d=Pow((float)rnd.NextDouble(),1.5f)*1.45f-.25f,u=Z(-1,1)*(t<2?2.1f:2.5f);hoch=Max(0,.5f-.42f*Max(0,d))*Z(.1f,1);
       float seite=t%2==0?1:-1;nach=t<2?new Vector3(seite*(2.65f+d),0,u):new Vector3(u,0,seite*(2.3f+d));
       von=t<2?new Vector3(seite*2.5f,Z(1.1f,3),u):new Vector3(u,Z(1.1f,4.2f),seite*2.1f);
     }else{nach=new Vector3((t==4?1:-1)*Z(-.2f,2),0,Z(-1.7f,1.7f));hoch=Z(.05f,.45f);von=nach+Vector3.up*Z(2.4f,4);}
     float gr=Z(.2f,.52f);var mass=balken?new Vector3(.13f,.12f,Z(.8f,1.9f)):i%3==0?new Vector3(gr*1.35f,.17f,gr*1.1f):new Vector3(gr,gr*Z(.55f,.9f),gr*Z(.7f,1.1f));
     var w=h.wurzel.TransformPoint(nach);bool innen=Abs(nach.x)<2.5f&&Abs(nach.z)<2.1f;
     float boden=innen?h.wurzel.TransformPoint(Vector3.up*.55f).y:f.g.Hoehe(new Vector2(w.x,-w.z));
     var o=Daten.Gruppe("Schutt",wurzel);o.layer=Ebene;o.AddComponent<MeshFilter>().sharedMesh=wuerfel;
     var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=h.stoffe[balken?2:t>=4?3:i%3==0?1:0];Stil(r,true);
     o.transform.localScale=mass;o.SetActive(false);
     var lage=h.wurzel.rotation*Quaternion.Euler(Z(-24,24),Z(0,360),Z(-24,24));
     l.Add(new Schutt{tr=o.transform,von=h.wurzel.TransformPoint(von),nach=new Vector3(w.x,boden+hoch+mass.y*.35f,w.z),lage=lage,zeit=Z(0,.35f)});
   }
   return l;
 }
 static int nrSaat(int nr)=>7919*nr+13;
 // Gezackter Streifen als Rissmuster, beidseitig, damit die Windung nie entscheidet.
 static Mesh Riss(int saat){
   var rnd=new System.Random(saat*31+5);
   const int n=8;
   var v=new Vector3[n*2];var nrm=new Vector3[n*2];var uv=new Vector2[n*2];var col=new Color32[n*2];
   float x=0;
   for(int i=0;i<n;i++){
     float y=-.5f+i/(float)(n-1);
     x=Clamp(x+(float)(rnd.NextDouble()-.5)*.2f,-.28f,.28f);
     float w=.006f+.034f*Sin(PI*i/(n-1));
     v[2*i]=new Vector3(x-w,y,0);v[2*i+1]=new Vector3(x+w,y,0);
     nrm[2*i]=nrm[2*i+1]=new Vector3(0,0,-1);col[2*i]=col[2*i+1]=new Color32(255,255,255,255);
     uv[2*i]=new Vector2(0,y);uv[2*i+1]=new Vector2(1,y);
   }
   var ix=new List<int>();
   for(int i=0;i<n-1;i++){
     int a=2*i,b=2*i+1,c=2*i+2,d=2*i+3;
     ix.Add(a);ix.Add(c);ix.Add(d);ix.Add(a);ix.Add(d);ix.Add(b);
     ix.Add(a);ix.Add(d);ix.Add(c);ix.Add(a);ix.Add(b);ix.Add(d);
   }
   var m=new Mesh{name="Riss"};
   m.vertices=v;m.normals=nrm;m.uv=uv;m.colors32=col;m.triangles=ix.ToArray();m.RecalculateBounds();
   return m;
 }
 static Mesh Wuerfel(){
   var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();var c=new List<Color32>();
   Vector3[] ax={Vector3.right,Vector3.up,Vector3.forward};
   for(int a=0;a<3;a++)for(int s=-1;s<=1;s+=2){
     var nn=ax[a]*s;var u=ax[(a+1)%3];var w=ax[(a+2)%3];int i=v.Count;
     v.Add((nn-u-w)*.5f);v.Add((nn+u-w)*.5f);v.Add((nn+u+w)*.5f);v.Add((nn-u+w)*.5f);
     for(int j=0;j<4;j++){n.Add(nn);c.Add(new Color32(255,255,255,255));}
     uv.Add(new Vector2(0,0));uv.Add(new Vector2(1,0));uv.Add(new Vector2(1,1));uv.Add(new Vector2(0,1));
     if(s>0){t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);}
     else{t.Add(i);t.Add(i+2);t.Add(i+1);t.Add(i);t.Add(i+3);t.Add(i+2);}
   }
   var m=new Mesh{name="Splitter"};
   m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateBounds();
   return m;
 }
 // Bild eines Hauses aus dem Zustand je Bauteil. Netze werden nur neu gesetzt, wenn sich sichtbar etwas ändert.
 void Stufe(Haus h,bool direkt){
   var b=f.Bau(h.nr);if(b==null)return;float l=f.Hauslast(h.nr);
   long z=17;for(int t=0;t<Fahrt.Bauteile;t++)z=z*1009+RoundToInt(b.teil[t]*24)*32+(b.schutt[t]?16:0)+(b.teil[t]>0?(int)(b.arbeit[t]*12):0);
   if(!direkt&&z==h.zeichen)return;
   h.zeichen=z;h.last=l;
   bool offen=false;for(int t=0;t<Fahrt.Bauteile;t++)offen|=b.teil[t]>=Loch;
   if(offen&&h.netz==null){
     var netze=new List<KeyValuePair<int,Material>>();foreach(var k in h.teile)if(k.netz>=0)netze.Add(new KeyValuePair<int,Material>(k.netz,k.r.sharedMaterial));
     h.netz=new Hausteile(bau,h.wurzel,netze);
   }
   if(offen!=h.zerlegt){h.zerlegt=offen;foreach(var k in h.teile)k.r.enabled=!offen;h.netz.wurzel.SetActive(offen);}
   for(int t=0;t<Fahrt.Bauteile;t++){
     bool unten=b.teil[t]>=1;
     if(direkt)h.fall[t]=unten?1:0;else if(!unten)h.fall[t]=0;
     if(offen)Felder(h,b,t);
     foreach(var s in h.haufen[t])if(s.tr.gameObject.activeSelf!=b.schutt[t])s.tr.gameObject.SetActive(b.schutt[t]);
   }
   Lage(h,b);Faerbe(h,b,l);
   var zahl=new int[4];foreach(var r in h.risse){
     float last=b.teil[r.teil];bool an=last<1&&zahl[r.teil]++<CeilToInt(last*5)&&(!offen||h.netz.Steht(r.teil,r.ort));if(r.o.activeSelf!=an)r.o.SetActive(an);
   }
 }
 const float Loch=.55f;
 static void Felder(Haus h,Hausbau b,int t){
   float last=b.teil[t],bau=b.schutt[t]?0:b.arbeit[t];int saat=h.nr*7+t;
   if(last<Loch){h.netz.Setzen(t,x=>true);return;}
   if(last<1){
     // Einzelne Löcher, die mit weiteren Treffern wachsen und beim Flicken wieder zugehen.
     float weg=Lerp(.05f,.3f,InverseLerp(Loch,1,last))*(1-bau);
     h.netz.Setzen(t,x=>{int reihe=x/Hausteile.Spalten;return t<4&&(reihe<1||reihe>4)||Hausteile.Los(x,saat)>weg;});return;
   }
   if(t<4){
     // Mauerstumpf, an den Ecken höher; beim Wiederaufbau wächst die Wand von unten.
     bool links=b.teil[t<2?3:1]<1,rechts=b.teil[t<2?2:0]<1;float neu=bau*(t<2?6:Hausteile.Reihen);
     h.netz.Setzen(t,x=>{int reihe=x/Hausteile.Spalten,sp=x%Hausteile.Spalten;float hoch=.35f+1.7f*Hausteile.Los(sp,saat);
       if(links&&sp<2)hoch+=1.8f-sp;if(rechts&&sp>Hausteile.Spalten-3)hoch+=1.8f-(Hausteile.Spalten-1-sp);return reihe<Max(hoch,neu);});
   }else h.netz.Setzen(t,x=>x/Hausteile.Spalten<bau*8.9f-.5f);
 }
 void Lage(Haus h,Hausbau b){
   for(int t=0;t<Fahrt.Bauteile;t++){
     if(h.netz!=null&&t>=4)h.netz.Sturz(t,h.zerlegt&&b.schutt[t],h.fall[t],b.teil[t-4]>=1);
     if(!b.schutt[t])continue;
     foreach(var s in h.haufen[t]){
       float u=Clamp01((h.fall[t]-s.zeit)/(1-s.zeit));var p=Vector3.Lerp(s.von,s.nach,u);p.y=Lerp(s.von.y,s.nach.y,u*u);
       s.tr.SetPositionAndRotation(p,Quaternion.Slerp(s.lage*Quaternion.Euler(140,60,90),s.lage,u));
     }
   }
 }
 void Faerbe(Haus h,Hausbau b,float l){
   if(h.zerlegt)for(int j=0;j<Fahrt.Bauteile;j++){float w=b.teil[j]>=1?.55f:b.teil[j]*.8f;h.netz.Faerben(j,(r,stoff)=>{
     Vector4 dye=default;foreach(var k in h.teile)if(k.stoff==stoff){dye=k.dye;break;}
     if(w<=0||!r.sharedMaterial.HasProperty("_Dye")){r.SetPropertyBlock(null);return;}
     var ziel=stoff=="Kalk"?new Vector3(.36f,.33f,.29f):new Vector3(.1f,.09f,.08f);float m=.5f*w;block.Clear();
     block.SetVector("_Dye",new Vector4(Lerp(dye.x,ziel.x,m),Lerp(dye.y,ziel.y,m),Lerp(dye.z,ziel.z,m),dye.w));if(stoff=="Licht")block.SetVector("_Fire",Vector4.zero);r.SetPropertyBlock(block);});}
   float t=Clamp01(l);h.tonung=t;
   foreach(var k in h.teile){
     if(!k.farbig&&!k.gluehend)continue;
     if(t<=0){k.r.SetPropertyBlock(null);continue;}
     bool licht=k.stoff=="Licht",putz=k.stoff=="Kalk";
     float m=licht?.85f*t:(putz?.5f:.4f)*t;
     var ziel=licht?new Vector3(.05f,.05f,.05f):putz?new Vector3(.36f,.33f,.29f):new Vector3(.1f,.09f,.08f);
     k.r.GetPropertyBlock(block);
     if(k.farbig)block.SetVector("_Dye",new Vector4(Lerp(k.dye.x,ziel.x,m),Lerp(k.dye.y,ziel.y,m),Lerp(k.dye.z,ziel.z,m),k.dye.w));
     if(licht&&k.gluehend)block.SetVector("_Fire",k.feuer*(1-.9f*t));
     k.r.SetPropertyBlock(block);
   }
 }
 void Bewege(Haus h,float dt){
   var b=f.Bau(h.nr);if(b==null||dt<=0)return;bool neu=false;
   for(int t=0;t<Fahrt.Bauteile;t++)if(b.teil[t]>=1&&h.fall[t]<1){h.fall[t]=Min(1,h.fall[t]+dt/(t<4?.85f:1.05f));neu=true;}
   if(neu)Lage(h,b);
 }
 void Sturzstaub(Haus h,int t){
   for(int i=0;i<3;i++)verzug.Add(new Verzug{zeit=.05f+.28f*i,haus=h.nr,art=1,teil=t});
   verzug.Add(new Verzug{zeit=.9f,haus=h.nr,art=2,teil=t});
 }
 Vector3 Weltpunkt(Haus h,Vector3 lokal){
   var w=h.wurzel.TransformPoint(lokal);return w;
 }
 void Folge(Verzug v){
   var h=Nummer(v.haus);if(h==null)return;
   float x=Lerp(-2.4f,2.4f,(float)zufall.NextDouble()),z=Lerp(-2,2,(float)zufall.NextDouble());
   if(v.teil<2)x=v.teil==0?2.7f:-2.7f;else if(v.teil<4)z=v.teil==2?2.4f:-2.4f;else x=Abs(x)*(v.teil==4?1:-1);
   var oben=Weltpunkt(h,new Vector3(x,v.teil<4?1.9f:h.dachFuss,z));
   var unten=new Vector3(oben.x,f.g.Hoehe(new Vector2(oben.x,-oben.z)),oben.z);
   var map=new Vector2(oben.x,-oben.z);
   var aus=map-Fahrt.HausOrt[h.nr];aus=aus.sqrMagnitude>.01f?aus.normalized:Vector2.up;
   int n=v.art==2?12:7;
   for(int i=0;i<n;i++)Werfen(h,oben,aus,v.art==2?3.4f:2.2f);
   funken.Neu("smash",unten+Vector3.up*.12f,0xb9ab8c,v.art==2?2.8f:1.5f,.57f);
   Ton?.Invoke(v.art==2?"shatter":"impact",map,v.art==2?.8f:.5f,v.art==2?.6f:.75f);
 }
 void Werfen(Haus h,Vector3 ort,Vector2 aus,float tempo){
   var s=splitter[naechster];naechster=(naechster+1)%splitter.Count;
   float gr=.06f+(float)zufall.NextDouble()*.13f;
   s.r.sharedMaterial=h.stoffe[(int)(zufall.NextDouble()*4)];
   s.tr.SetPositionAndRotation(ort,UnityEngine.Random.rotation);
   s.mass=new Vector3(1,.6f+(float)zufall.NextDouble()*.6f,.7f+(float)zufall.NextDouble()*.5f)*gr;
   s.tr.localScale=s.mass;
   var d=Fahrt.Richtung(Fahrt.Winkel(aus)+(float)(zufall.NextDouble()-.5)*2.2f);
   float v=tempo*(.45f+(float)zufall.NextDouble());
   s.v=new Vector3(d.x*v,1.2f+(float)zufall.NextDouble()*3.2f,-d.y*v);
   s.dreh=new Vector3((float)zufall.NextDouble()-.5f,(float)zufall.NextDouble()-.5f,(float)zufall.NextDouble()-.5f)*900;
   s.leben=5+(float)zufall.NextDouble()*2.5f;s.ruht=false;
   s.tr.gameObject.SetActive(true);
 }
 void Fliegen(float dt){
   if(dt<=0)return;
   foreach(var s in splitter){
     if(!s.tr.gameObject.activeSelf)continue;
     s.leben-=dt;
     if(s.leben<=0){s.tr.gameObject.SetActive(false);continue;}
     if(s.leben<.8f)s.tr.localScale=s.mass*(s.leben/.8f);
     if(s.ruht)continue;
     s.v.y-=9.81f*dt;
     var p=s.tr.position+s.v*dt;
     float boden=f.g.Hoehe(new Vector2(p.x,-p.z))+s.mass.x*.4f;
     if(p.y<boden){
       p.y=boden;
       if(s.v.y<-1.1f){s.v=new Vector3(s.v.x*.55f,-s.v.y*.3f,s.v.z*.55f);s.dreh*=.5f;}
       else{s.v=Vector3.zero;s.dreh=Vector3.zero;s.ruht=true;}
     }
     s.tr.position=p;s.tr.Rotate(s.dreh*dt,Space.Self);
   }
 }
 // Einschlag aus Fahrt.Hausstoss ("bruch") oder letzter Einsturz ("einsturz"): Splitter, Funken und Staub am Treffpunkt.
 public void Schlag(Fahrt.Impuls a){
   var h=Nummer(a.id);if(h==null)return;
   if(a.art=="bauteil"){Sturzstaub(h,Clamp(RoundToInt(a.r),0,5));return;}
   bool ein=a.art=="einsturz";
   var aus=a.p-Fahrt.HausOrt[h.nr];aus=aus.sqrMagnitude>.0001f?aus.normalized:Vector2.up;
   float wucht=ein?1:Clamp01((a.r-.62f)/.44f);
   float hoch=Clamp(a.hoehe>0?a.hoehe:1.8f,.5f,Max(.8f,h.dachFuss*.92f));
   int n=ein?22:5+RoundToInt(8*wucht);
   for(int i=0;i<n;i++)
     Werfen(h,f.g.Szene(a.p,hoch+(float)(zufall.NextDouble()-.5)*.8f)+new Vector3(aus.x,0,-aus.y)*.12f,aus,ein?3.2f:1.6f+2.2f*wucht);
   bool glut=a.c==0xff8a3d;
   funken.Neu("hit",f.g.Szene(a.p,hoch),a.c,1,.319f,default,0,0,h.nr*7+n);
   if(glut)funken.Neu("hit",f.g.Szene(a.p,hoch-.1f),0xffd385,1,.319f,default,0,0,h.nr*7+n+1);
   funken.Neu("smash",f.g.Szene(a.p,.12f),0xd8c9a6,(ein?3.2f:.8f+wucht*.9f),.57f);
   if(ein){
     for(int i=1;i<=3;i++)verzug.Add(new Verzug{zeit=.2f*i,haus=h.nr,art=1,teil=i});
   }
 }
 public void Tick(float dt,bool direkt=false){
   foreach(var h in haeuser){
     Stufe(h,direkt);
     if(!direkt)Bewege(h,dt);
   }
   for(int i=verzug.Count-1;i>=0;i--){
     var v=verzug[i];v.zeit-=dt;
     if(v.zeit>0){verzug[i]=v;continue;}
     verzug.RemoveAt(i);Folge(v);
   }
   Fliegen(dt);
 }
 // Prüfzugriffe für Hausprobe
 public bool Zerlegt(int nr)=>Nummer(nr)?.zerlegt??false;
 public float Fall(int nr,int t)=>Nummer(nr)?.fall[t]??0;
 public int Feldnetz(int nr,int t){var h=Nummer(nr);return h?.netz==null?-1:h.netz.Sichtbar(t);}
 public int Risse(int nr){var h=Nummer(nr);int n=0;if(h!=null)foreach(var o in h.risse)if(o.o.activeSelf)n++;return n;}
 public int Rissplatz(int nr)=>Nummer(nr)?.risse.Count??0;
 public int Truemmer(int nr,int t=-1){var h=Nummer(nr);int n=0;if(h!=null)for(int i=0;i<Fahrt.Bauteile;i++)if(t<0||t==i)foreach(var o in h.haufen[i])if(o.tr.gameObject.activeSelf)n++;return n;}
 public bool Weltbild(int nr){var h=Nummer(nr);if(h==null)return false;foreach(var k in h.teile)if(!k.r.enabled)return false;return true;}
 public float Tonung(int nr)=>Nummer(nr)?.tonung??0;
 public Vector2 Mass(int nr){var h=Nummer(nr);return h==null?Vector2.zero:new Vector2((h.hi.x-h.lo.x)/2,(h.hi.z-h.lo.z)/2);}
 public Vector2 Mitte(int nr){var h=Nummer(nr);return h==null?Vector2.zero:new Vector2((h.hi.x+h.lo.x)/2,(h.hi.z+h.lo.z)/2);}
 public bool Achsen(int nr){
   var h=Nummer(nr);if(h==null)return false;var t=h.wurzel;
   return Vector2.Distance(Fahrt.HausRechts(nr),new Vector2(t.right.x,-t.right.z))<.03f&&
          Vector2.Distance(Fahrt.HausVorn(nr),new Vector2(t.forward.x,-t.forward.z))<.03f;
 }
 public void Dispose(){
   foreach(var h in haeuser){
     foreach(var k in h.teile){
       if(k.r){k.r.enabled=true;k.r.SetPropertyBlock(null);}
     }
     h.netz?.Dispose();
   }
   haeuser.Clear();splitter.Clear();verzug.Clear();
   if(wurzel)Daten.Entferne(wurzel.gameObject);
   foreach(var m in eigene)Daten.Entferne(m);
   foreach(var m in netze)Daten.Entferne(m);
   eigene.Clear();netze.Clear();
 }
}
public partial class Ablauf {
 Hausbruch hausbruch;
 void Hausschlag(Fahrt.Impuls a){
   if(hausbruch==null)return;
   hausbruch.Schlag(a);if(a.art=="bauteil"){HausTon("shatter",a.p,.6f,.7f);return;}
   bool ein=a.art=="einsturz";
   HausTon(ein?"shatter":"impact",a.p,ein?.85f:.5f,ein?.62f:.7f+.1f*Mathf.Clamp01((a.r-.62f)/.44f));
   HausTon(ein?"dark":"shatter",a.p,ein?.4f:.2f,ein?.5f:1.3f);
 }
 void HausTon(string key,Vector2 p,float volumen,float pitch){
   var f=fahrt;if(f==null||ton==null)return;
   var delta=p-f.p.ort;
   float seite=(Mathf.Cos(spielWinkel)*delta.x-Mathf.Sin(spielWinkel)*delta.y)*.091f;
   ton.Effekt(key,volumen/(1+.08f*delta.magnitude),pitch,seite);
 }
}
}
