using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace Aschflut {
// QA-Messwerte der sichtbaren Wegtafeln: Zahl, Namen, Richtung und Korridor.
[Serializable] public sealed class WegtafelMessung {
 public string version="wegtafel.messung.1";
 public int tafeln,bretter,ziele,orte,wege,strecken,bretterMitSchrift,uebersprungen;
 public float wagenRadius=.85f,korridorReserve=.45f,korridorSoll=1.30f,korridorMin=-1f;
 public string[] tafelIds=new string[0];
 public string[] tafelNamen=new string[0];
 public float[] tafelKorridor=new float[0],tafelX=new float[0],tafelZ=new float[0],tafelBodenAbstand=new float[0];
 public string[] zielIds=new string[0];
 public string[] zielNamen=new string[0];
 public string[] richtungen=new string[0],brettGruppen=new string[0];
 public float[] tafelNormalX=new float[0],tafelNormalZ=new float[0];
}
// Hölzerne Wegweiser an den realen Handelswegen des Glockenbruchs. Alle Ziele,
// Richtungen und Längen stammen aus Fahrt.HandelsnetzErstellen(); nur wirklich
// befahrbare Strecken (befahrbarJetzt) werden ausgeschildert. Stauwerk oder
// andere Orte ohne Handelsnetzstrecke erhalten keine Phantomtafel.
public sealed class Wegtafeln:IDisposable {
 sealed class Strecke { public string id; public bool offen; public Vector2[] p; public float[] bis; public float laenge; public int start,ziel; }
 sealed class Brett { public string zielId,zielName,wegId,gruppe; public float meter; public Vector2 richtung; public List<Brett> inhalt; public Strecke strecke; public int punkt; public bool vorwaerts; }
 sealed class Gruppe { public string key; public Vector2 richtung; public readonly List<Brett> liste=new List<Brett>(); }
 sealed class Anker { public string id,name; public Vector2 pos,richtung; public int ortIndex=-1; }
 sealed class Tafel { public string id,name,nahText; public Vector2 basis; public float korridor;public Transform ort; public readonly List<Brett> bretter=new List<Brett>(); }
 const float TafelHoeheOben=2.65f,TafelReihenAbstand=.70f,TafelVersatz=.34f,NahRadius=5.0f,AnkerAbstand=9.0f;
 const float KorridorSoll=.85f+.45f;
 const int MaxBretter=3;
 static readonly Vector4 PfostenTag=new Vector4(.42f,.27f,.16f,1f);
 static readonly Vector4 BrettTag=new Vector4(.64f,.50f,.36f,1f);
 readonly Fahrt f;readonly Gebiet g;
 public void Zeigen(bool an){if(wurzel&&wurzel.activeSelf!=an)wurzel.SetActive(an);}
 GameObject wurzel;Mesh pfeilMesh,pfostenMesh;Material pfostenStoff,bretterStoff;
 // Je Aufschrift ein Brettstoff mit eingeschnittener Schrift. Bleibt beim Neuaufbau erhalten.
 readonly Dictionary<string,Material> beschriftet=new Dictionary<string,Material>(StringComparer.Ordinal);
 readonly List<Tafel> tafeln=new List<Tafel>(8);
 WegtafelMessung messung;
 bool entsorgt;int signatur;
 static string Zahl(float v)=>v.ToString("0.00",CultureInfo.InvariantCulture);
 static WegtafelMessung Leer()=>new WegtafelMessung{korridorMin=-1f,korridorSoll=KorridorSoll,wagenRadius=.85f,korridorReserve=.45f};
 public WegtafelMessung Messung=>messung;
 public string BerichtJson()=>messung==null?"{}":JsonUtility.ToJson(messung,true);
 public Wegtafeln(Fahrt fahrt){
  f=fahrt??throw new ArgumentNullException(nameof(fahrt));g=f.g;
  if(g==null||!g.Bruch){entsorgt=true;messung=Leer();return;}
  signatur=NetzSignatur();Baue();
 }
 // Billige Zustandsprobe ohne Allokation: Siedlungen, Bauten, Handelsroute und Sperrlage.
 int NetzSignatur(){
  var s=f.s;if(s==null||g==null)return 0;int h=17;
  h=h*31+(f.Offen?1:0);h=h*31+g.id;
  if(s.siedlungen!=null)for(int i=0;i<s.siedlungen.Count;i++){
   var d=s.siedlungen[i];if(d==null||d.gebiet!=g.id)continue;
   h=h*31+d.id;h=h*31+d.stufe;h=h*31+Mathf.RoundToInt(d.x*10f);h=h*31+Mathf.RoundToInt(d.z*10f);
   if(d.bauten!=null)for(int j=0;j<d.bauten.Count;j++){
    var b=d.bauten[j];if(b==null)continue;
    h=h*31+b.id;h=h*31+b.art;h=h*31+Mathf.RoundToInt(b.x*20f);h=h*31+Mathf.RoundToInt(b.z*20f);
   }
  }
  var m=s.markt;if(m!=null){
   h=h*31+(m.siedlungsmarkt!=null?m.siedlungsmarkt.siedlungId+1:0);
   h=h*31+(m.aussenmarkt!=null&&m.aussenmarkt.freigegeben?1:0);h=h*31+m.routen.Count;
   for(int i=0;i<m.routen.Count;i++){
    var r=m.routen[i];if(r==null)continue;
    h=h*31+r.Start;h=h*31+r.Ziel;h=h*31+(r.WegGesperrt?1:0);
    h=h*31+(r.Weg!=null?r.Weg.Count:0);
    if(r.Weg!=null&&r.Weg.Count>0){var a=r.Weg[0];var b=r.Weg[r.Weg.Count-1];h=h*31+Mathf.RoundToInt(a.x*5f)+Mathf.RoundToInt(a.y*7f);h=h*31+Mathf.RoundToInt(b.x*5f)+Mathf.RoundToInt(b.y*7f);}
   }
  }
  return h;
 }
 void SicherRessourcen(){
  if(pfeilMesh==null)pfeilMesh=WegtafelHolz.Pfeil();
  if(pfostenMesh==null)pfostenMesh=WegtafelHolz.Pfosten();
  if(pfostenStoff==null||bretterStoff==null){
   var shader=Daten.Effekt("WegHolz");
   if(pfostenStoff==null)pfostenStoff=WegtafelHolz.Stoff("Wegtafel · Pfostenholz",shader,PfostenTag,.82f);
   if(bretterStoff==null)bretterStoff=WegtafelHolz.Stoff("Wegtafel · Bretterholz",shader,BrettTag,.78f);
  }
 }
 Material Beschriftet(List<string> zeilen){
  string k=string.Join("\n",zeilen);if(beschriftet.TryGetValue(k,out var m)&&m)return m;
  m=new Material(bretterStoff){name="Wegtafel · "+string.Join(", ",zeilen)};
  m.SetTexture("_Kerbe",Kerbschrift.Brett(zeilen,WegtafelHolz.Flaeche,WegtafelHolz.Schriftfeld,.23f));m.SetFloat("_Kerbtiefe",.007f);
  return beschriftet[k]=m;
 }
 // Der Weg der laufenden Fahrt weicht vom ausgeschilderten Netz ab, wenn der Wagen anders steht. Auch dort
 // muss neben dem Rad noch der Händler am Pfosten vorbeikommen.
 bool FahrtFrei(Vector2 q,float weite){
  var m=f.s.markt;if(m?.routen==null)return true;
  // Wo der Wagen steht oder ankommt, muss er samt Zugtier wenden können.
  float halt=m.zugtier?4.4f:2.4f;halt*=halt;if(m.routen.Count==0&&m.wagenGesetzt&&(m.letzterWagen-q).sqrMagnitude<halt)return false;
  foreach(var r in m.routen)if(r?.Weg!=null&&r.Weg.Count>1&&((r.Weg[0]-q).sqrMagnitude<halt||(r.Weg[r.Weg.Count-1]-q).sqrMagnitude<halt))return false;
  foreach(var r in m.routen)if(r?.Weg!=null)for(int i=1;i<r.Weg.Count;i++){
   Vector2 a=r.Weg[i-1],ab=r.Weg[i]-a;float t=Mathf.Clamp01(Vector2.Dot(q-a,ab)/Mathf.Max(.000001f,ab.sqrMagnitude));if((a+ab*t-q).sqrMagnitude<weite*weite)return false;
  }
  return true;
 }
 // Eine Tafel bleibt beim Neuaufbau stehen, solange ihr alter Platz noch passt.
 readonly Dictionary<string,Vector2> standort=new Dictionary<string,Vector2>();
 static Vector2 Richtung(Strecke st,int k){
  Vector2 d;
  if(k<=0)d=st.p[1]-st.p[0];
  else if(k>=st.p.Length-1)d=st.p[st.p.Length-1]-st.p[st.p.Length-2];
  else d=st.p[k+1]-st.p[k-1];
  if(d.sqrMagnitude<.0000001f)d=Vector2.right;
  return d.normalized;
 }
 // Aim from the actual sign at a point five path-metres beyond the
 // reachable projection, in travel direction. Never use destination air lines.
 Vector2 RichtungAbPfosten(Vector2 post,Strecke st,int knoten,bool vorwaerts){
  if(st==null||st.p==null||st.p.Length<2)return Vector2.zero;
  int lo=Mathf.Max(0,knoten-3),hi=Mathf.Min(st.p.Length-2,knoten+2),seg=-1;float best=float.PositiveInfinity,tbest=0;
  Vector2 projektion=default;
  for(int i=lo;i<=hi;i++){
   Vector2 a=st.p[i],d=st.p[i+1]-a;float l=d.sqrMagnitude;if(l<.000001f)continue;
   float t=Mathf.Clamp01(Vector2.Dot(post-a,d)/l);Vector2 q=a+d*t;float ab=(q-post).sqrMagnitude;
   if(ab<best){best=ab;seg=i;tbest=t;projektion=q;}
  }
  if(seg<0||!SchildDirekt(post,projektion,.30f))return Vector2.zero;
  Vector2 aktuell=projektion;int zielIndex=vorwaerts?seg+1:seg;int schritt=vorwaerts?1:-1;float noch=5f;
  while(zielIndex>=0&&zielIndex<st.p.Length){
   Vector2 ziel=st.p[zielIndex];float l=Vector2.Distance(aktuell,ziel);
   if(l>=noch){aktuell=Vector2.Lerp(aktuell,ziel,noch/l);noch=0;break;}
   noch-=l;aktuell=ziel;zielIndex+=schritt;
  }
  Vector2 result=aktuell-post;return result.sqrMagnitude>.04f?result.normalized:Vector2.zero;
 }
 bool SchildFrei(Vector2 p,float radius){
  // Outside the old map use the real streamed player terrain and water query.
  return g.Frei(p,radius,f.Offen,true)&&Wasserreise.Tiefe(g,p)<.15f;
 }
 bool SchildDirekt(Vector2 a,Vector2 b,float radius){
  int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));
  for(int i=0;i<=n;i++)if(!SchildFrei(Vector2.Lerp(a,b,(float)i/n),radius))return false;
  return true;
 }
 static float AbstandKorridor(Vector2 q,List<Strecke> routen){
  float best=float.PositiveInfinity;
  for(int r=0;r<routen.Count;r++){
   var st=routen[r];
   for(int i=1;i<st.p.Length;i++){
    Vector2 a=st.p[i-1],b=st.p[i],ab=b-a;float l2=ab.sqrMagnitude,dist;
    if(l2<.000000001f)dist=Vector2.Distance(q,a);
    else{float t=Mathf.Clamp01(Vector2.Dot(q-a,ab)/l2);dist=Vector2.Distance(q,a+ab*t);}
    if(dist<best)best=dist;
   }
  }
  return best;
 }
 void SammleRichtung(List<Gruppe> gruppen,List<Strecke> routen,Strecke st,int ri,Vector2 dir,string key,int zielKnoten,float startMeter,List<HandelsnetzOrt> orte,int punkt,bool vorwaerts){
  if(startMeter<0f)startMeter=0f;int n=orte.Count;
  var dist=new float[n];var fest=new bool[n];
  for(int i=0;i<n;i++)dist[i]=float.PositiveInfinity;
  dist[zielKnoten]=0f;
  for(int it=0;it<n;it++){
   int u=-1;float best=float.PositiveInfinity;
   for(int i=0;i<n;i++)if(!fest[i]&&dist[i]<best){best=dist[i];u=i;}
   if(u<0)break;fest[u]=true;
   for(int r=0;r<routen.Count;r++){
    if(r==ri)continue;var s=routen[r];if(!s.offen)continue;
    int v=-1;if(s.start==u)v=s.ziel;else if(s.ziel==u)v=s.start;else continue;
    float nd=dist[u]+s.laenge;if(nd<dist[v])dist[v]=nd;
   }
  }
  var knoten=new List<int>();
  for(int i=0;i<n;i++)if(!float.IsInfinity(dist[i]))knoten.Add(i);
  knoten.Sort((x,y)=>{
   int c=(startMeter+dist[x]).CompareTo(startMeter+dist[y]);if(c!=0)return c;
   string nx=string.IsNullOrEmpty(orte[x].name)?orte[x].id:orte[x].name,ny=string.IsNullOrEmpty(orte[y].name)?orte[y].id:orte[y].name;
   c=string.CompareOrdinal(nx,ny);return c!=0?c:string.CompareOrdinal(orte[x].id,orte[y].id);
  });
  Gruppe gr=null;for(int i=0;i<gruppen.Count;i++)if(Vector2.Dot(gruppen[i].richtung,dir)>.92f){gr=gruppen[i];break;}
  if(gr==null){gr=new Gruppe{key=key,richtung=dir};gruppen.Add(gr);}
  foreach(int k in knoten){
   float meter=startMeter+dist[k];if(meter<.05f)continue;
   var o=orte[k];string name=string.IsNullOrEmpty(o.name)?o.id:o.name;
   gr.liste.Add(new Brett{zielId=o.id,zielName=name,wegId=st.id,gruppe=key,meter=meter,richtung=dir,strecke=st,punkt=punkt,vorwaerts=vorwaerts});
  }
 }
 void Baue(){
  if(entsorgt)return;
  if(wurzel){wurzel.SetActive(false);Daten.Entferne(wurzel);wurzel=null;}
  tafeln.Clear();
  SicherRessourcen();
  var m=Leer();messung=m;
  var netz=f.HandelsnetzErstellen();
  if(netz==null||netz.orte==null||netz.wege==null){Melde(m);return;}
  m.orte=netz.orte.Count;m.wege=netz.wege.Count;
  var orteListe=new List<HandelsnetzOrt>();var orteIndex=new Dictionary<string,int>(StringComparer.Ordinal);
  foreach(var o in netz.orte){
   if(o==null||string.IsNullOrEmpty(o.id)||orteIndex.ContainsKey(o.id))continue;
   orteIndex.Add(o.id,orteListe.Count);orteListe.Add(o);
  }
  var routen=new List<Strecke>();var wegIds=new HashSet<string>(StringComparer.Ordinal);
  foreach(var w in netz.wege){
   if(w==null||string.IsNullOrEmpty(w.id)||w.punkte==null||w.punkte.Count<2)continue;
   if(!wegIds.Add(w.id))continue;
   if(string.IsNullOrEmpty(w.start)||string.IsNullOrEmpty(w.ziel))continue;
   if(!orteIndex.TryGetValue(w.start,out int si)||!orteIndex.TryGetValue(w.ziel,out int zi)||si==zi)continue;
   int np=w.punkte.Count;var p=new Vector2[np];bool ok=true;
   for(int i=0;i<np;i++){
    var q=w.punkte[i];if(q==null){ok=false;break;}
    var v=new Vector2(q.x,q.z);
    if(float.IsNaN(v.x)||float.IsNaN(v.y)||float.IsInfinity(v.x)||float.IsInfinity(v.y)){ok=false;break;}
    p[i]=v;
   }
   if(!ok)continue;
   var bis=new float[np];for(int i=1;i<np;i++)bis[i]=bis[i-1]+Vector2.Distance(p[i-1],p[i]);
   float laenge=bis[np-1];if(!(laenge>.5f))continue;
   routen.Add(new Strecke{id=w.id,offen=w.befahrbarJetzt,p=p,bis=bis,laenge=laenge,start=si,ziel=zi});
  }
  m.strecken=routen.Count;
  if(routen.Count==0||orteListe.Count==0){Melde(m);return;}
  // Anker: Netzorte, echte Zwischenorte auf der Strecke und Abzweigungen der Punktlisten.
  var anker=new List<Anker>();float ankerAb=AnkerAbstand*AnkerAbstand;
  bool ZuNah(Vector2 q){for(int i=0;i<anker.Count;i++)if((anker[i].pos-q).sqrMagnitude<ankerAb)return true;return false;}
  for(int oi=0;oi<orteListe.Count;oi++){
   var o=orteListe[oi];var ziel=new Vector2((float)o.x,(float)o.z);
   bool beteiligt=false;float best=float.PositiveInfinity;Vector2 bp=default,br=default;
   for(int r=0;r<routen.Count;r++){
    var st=routen[r];if(st.start!=oi&&st.ziel!=oi)continue;beteiligt=true;
    for(int j=0;j<st.p.Length;j++){
     float d=(st.p[j]-ziel).sqrMagnitude;
     if(d<best){best=d;bp=st.p[j];br=Richtung(st,j);}
    }
   }
   if(!beteiligt||best>64f)continue;
   anker.Add(new Anker{id=o.id,name=string.IsNullOrEmpty(o.name)?o.id:o.name,pos=bp,richtung=br,ortIndex=oi});
  }
  for(int zi=0;zi<g.zones.Length;zi++){
   var z=g.zones[zi];if(z==null)continue;
   Vector2 zc=z.P;float grenze=Mathf.Min(6.5f,z.r*.62f);float best=grenze*grenze;Vector2 bp=default,br=default;bool fund=false;
   for(int r=0;r<routen.Count;r++){
    var st=routen[r];
    for(int j=0;j<st.p.Length;j++){
     float d=(st.p[j]-zc).sqrMagnitude;
     if(d<best){best=d;bp=st.p[j];br=Richtung(st,j);fund=true;}
    }
   }
   if(!fund||ZuNah(bp))continue;
   anker.Add(new Anker{id="ort.zone."+z.id,name=string.IsNullOrEmpty(z.name)?("Ort "+z.id):z.name,pos=bp,richtung=br,ortIndex=-1});
  }
  const float kreuzung=2.6f;float k2=kreuzung*kreuzung;
  for(int i=0;i<routen.Count;i++)for(int j=i+1;j<routen.Count;j++){
   var a=routen[i];var b=routen[j];float best=k2;int bi=-1;
   for(int x=1;x<a.p.Length-1;x++)for(int y=1;y<b.p.Length-1;y++){
    float d=(a.p[x]-b.p[y]).sqrMagnitude;if(d<best){best=d;bi=x;}
   }
   if(bi<0)continue;
   Vector2 bp=a.p[bi];if(ZuNah(bp))continue;
   anker.Add(new Anker{id="abzweig."+a.id+"."+b.id+"."+bi,name="Abzweigung",pos=bp,richtung=Richtung(a,bi),ortIndex=-1});
  }
  int bretterMitSchrift=0;
  foreach(var a in anker){
   var gruppen=new List<Gruppe>();
   for(int ri=0;ri<routen.Count;ri++){
    var st=routen[ri];int k=-1;float bd=float.PositiveInfinity;
    for(int j=0;j<st.p.Length;j++){float d=(st.p[j]-a.pos).sqrMagnitude;if(d<bd){bd=d;k=j;}}
    if(k<0)continue;
    bool beteiligt=a.ortIndex>=0&&(st.start==a.ortIndex||st.ziel==a.ortIndex);
    if(!beteiligt&&bd>9f)continue;
    if(!st.offen)continue;
    Vector2 vor=Richtung(st,k);if(vor.sqrMagnitude<.5f)continue;
    bool nurZiel=false,nurStart=false;
    if(beteiligt){
     if(st.start==a.ortIndex&&st.ziel!=a.ortIndex)nurZiel=true;
     else if(st.ziel==a.ortIndex&&st.start!=a.ortIndex)nurStart=true;
    }else{
     float s0=st.bis[k];
     if(k<=1||s0<=2.2f)nurZiel=true;
     else if(k>=st.p.Length-2||st.laenge-s0<=2.2f)nurStart=true;
    }
    if(!nurStart)SammleRichtung(gruppen,routen,st,ri,vor,".hin",st.ziel,st.laenge-st.bis[k],orteListe,k,true);
    if(!nurZiel)SammleRichtung(gruppen,routen,st,ri,-vor,".rueck",st.start,st.bis[k],orteListe,k,false);
   }
   if(gruppen.Count==0){m.uebersprungen++;continue;}
   gruppen.Sort((g1,g2)=>{
    int c=Fahrt.Winkel(g1.richtung).CompareTo(Fahrt.Winkel(g2.richtung));
    return c!=0?c:string.CompareOrdinal(g1.key,g2.key);
   });
   var bretter=new List<Brett>();var schon=new HashSet<string>(StringComparer.Ordinal);
   foreach(var gr in gruppen){
    gr.liste.Sort((b1,b2)=>{
     int c=b1.meter.CompareTo(b2.meter);if(c!=0)return c;
     c=string.CompareOrdinal(b1.zielName,b2.zielName);return c!=0?c:string.CompareOrdinal(b1.zielId,b2.zielId);
    });
    var ziele=new List<Brett>();
    foreach(var b in gr.liste){
     // A cycle in the route graph must never point back to this same place.
     if(a.ortIndex>=0&&b.zielId==orteListe[a.ortIndex].id)continue;
     float bester=b.meter;foreach(var andere in gruppen)foreach(var kandidat in andere.liste)if(kandidat.zielId==b.zielId)bester=Mathf.Min(bester,kandidat.meter);
     if(b.meter>bester+.01f||!schon.Add(b.zielId))continue;ziele.Add(b);
    }
    if(ziele.Count>0)bretter.Add(new Brett{richtung=gr.richtung,gruppe=gr.key,inhalt=ziele});
   }
   if(bretter.Count>MaxBretter)bretter.RemoveRange(MaxBretter,bretter.Count-MaxBretter);
   if(bretter.Count==0){m.uebersprungen++;continue;}
   // Pfosten neben der Route: außerhalb Korridor (0,85 m Wagenradius + 0,45 m Reserve),
   // frei für Spieler/Pferd und abseits von Häusern, Hindernissen und Bauplätzen.
   Vector2 t=a.richtung;if(t.sqrMagnitude<.5f){m.uebersprungen++;continue;}
   Vector2 seite=new Vector2(-t.y,t.x);
   float[] versatz={1.35f,1.65f,1.95f,2.25f,2.55f,2.85f,3.15f,3.45f,3.75f,4.05f};
   float[] laengs={0f,.7f,-.7f,1.4f,-1.4f,2.1f,-2.1f,2.8f,-2.8f,3.5f,-3.5f};
   bool fund=false;Vector2 post=default;float postKorridor=0f;
   // Candidates are ordered from close to far. Stop at the first one that
   // passes every ground, clearance, road and visibility check; exhaustively
   // ranking equivalent valid points previously stalled the game thread.
   for(int li=-1;li<laengs.Length&&!fund;li++)for(int di=0;di<(li<0?1:versatz.Length)&&!fund;di++){
    float d=versatz[di];
    for(int si=-1;si<=1;si+=2){
     Vector2 kandidat;if(li<0){if(si>0||!standort.TryGetValue(a.id,out kandidat)||(kandidat-a.pos).sqrMagnitude>36)continue;}else kandidat=a.pos+t*laengs[li]+seite*(si*d);
     bool zuNah=false;
     if(g.shrines!=null)foreach(var ort in g.shrines)if(ort!=null&&(ort.P-kandidat).sqrMagnitude<2.8f*2.8f){zuNah=true;break;}
     if(zuNah)continue;
     // Am alten Platz kennt die laufende Fahrt den Pfosten schon.
     var markt=li<0?null:f.s.markt;if(markt!=null&&markt.ortGesetzt&&(markt.letzterOrt-kandidat).sqrMagnitude<2.3f*2.3f)continue;
     if(markt!=null){
      if(markt.routen!=null&&markt.routen.Count>0){bool amWagen=false;foreach(var route in markt.routen)if(route!=null&&(f.Handelsposition(route)-kandidat).sqrMagnitude<2.2f*2.2f){amWagen=true;break;}if(amWagen)continue;}
      else if((f.HaendlerStandort()-kandidat).sqrMagnitude<2.2f*2.2f)continue;
     }
     if(!SchildFrei(kandidat,.40f))continue;
     if(!Siedlungen.HandelsplatzFrei(f,kandidat,.30f))continue;
     if(!SchildDirekt(a.pos,kandidat,.30f))continue;
     float kor=AbstandKorridor(kandidat,routen);
     if(kor<KorridorSoll||!FahrtFrei(kandidat,li<0?f.s.markt?.zugtier==true?1.35f:1.15f:1.75f))continue;
     bool bretterFrei=true;
     for(int bi=0;bi<bretter.Count&&bretterFrei;bi++){
      Vector2 br=bretter[bi].richtung;var zielInfo=bretter[bi].inhalt[0];
      Vector2 peil=RichtungAbPfosten(kandidat,zielInfo.strecke,zielInfo.punkt,zielInfo.vorwaerts);if(peil.sqrMagnitude>.5f)br=peil;
      for(int s=0;s<3;s++){
       float off=s==0?-.48f:s==1?.45f:1.18f;
       Vector2 sp=kandidat+br*off;
       if(!SchildFrei(sp,.20f)||AbstandKorridor(sp,routen)<.95f){bretterFrei=false;break;}
      }
     }
     if(!bretterFrei)continue;
     float h0=g.Hoehe(kandidat),min=h0,max=h0;
     for(int i=0;i<8;i++){
      float w=i*Mathf.PI*.25f;float h=g.Hoehe(kandidat+new Vector2(Mathf.Cos(w),Mathf.Sin(w))*.34f);
      if(h<min)min=h;if(h>max)max=h;
     }
     float unb=max-min;if(unb>.34f)continue;
     float maxH=h0,minH=h0;
     for(int i=0;i<4;i++){
      float w=i*Mathf.PI*.5f;float h=g.Hoehe(kandidat+new Vector2(Mathf.Cos(w),Mathf.Sin(w))*1.5f);
      if(h>maxH)maxH=h;if(h<minH)minH=h;
     }
     float hg=Mathf.Max(Mathf.Abs(maxH-h0),Mathf.Abs(h0-minH))/1.5f;if(hg>.40f)continue;
     post=kandidat;standort[a.id]=post;postKorridor=kor;fund=true;break;
    }
   }
   if(!fund){m.uebersprungen++;continue;}
   foreach(var brett in bretter)if(brett.inhalt!=null&&brett.inhalt.Count>0){
    var info=brett.inhalt[0];var dir=RichtungAbPfosten(post,info.strecke,info.punkt,info.vorwaerts);
    if(dir.sqrMagnitude>.5f)brett.richtung=dir;
   }
   if(wurzel==null){wurzel=Daten.Gruppe("Wegtafeln · Glockenbruch");wurzel.layer=27;}
   var tafelGo=Daten.Gruppe("Wegtafel · "+a.name,wurzel.transform);tafelGo.layer=27;
   tafelGo.transform.position=new Vector3(post.x,g.Hoehe(post),-post.y);
   var pf=Daten.Gruppe("Pfosten",tafelGo.transform);pf.layer=27;
   pf.transform.localPosition=Vector3.zero;pf.transform.localRotation=Quaternion.identity;
   var pmf=pf.AddComponent<MeshFilter>();pmf.sharedMesh=pfostenMesh;
   var pmr=pf.AddComponent<MeshRenderer>();pmr.sharedMaterial=pfostenStoff;
   float pfostenHoehe=TafelHoeheOben-(bretter.Count-1)*TafelReihenAbstand-WegtafelHolz.BrettHoehe*.5f;
   pf.transform.localScale=new Vector3(1,pfostenHoehe/WegtafelHolz.PfostenSpitze,1);
   Schneehaube.Setze(pf.transform,Schneehaube.Pfosten,WegtafelHolz.PfostenOben);
   var kontakt=pf.AddComponent<CapsuleCollider>();kontakt.radius=.105f;kontakt.height=3.1f;kontakt.center=new Vector3(0,1.55f,0);
   var tf=new Tafel{id=a.id,name=a.name,basis=post,korridor=postKorridor,ort=tafelGo.transform};
   var sb=new StringBuilder();sb.Append("Wegweiser · ");
   for(int bi=0;bi<bretter.Count;bi++){
    var b=bretter[bi];tf.bretter.Add(b);
    // Nur Namen, die nächsten zuerst. Richtung zeigt das Brett selbst, Meterangaben gibt es in dieser Welt nicht.
    var zeilen=new List<string>();
    foreach(var ziel in b.inhalt){
     zeilen.Add(ziel.zielName);
     if(sb.Length>12)sb.Append(" · ");sb.Append(ziel.zielName);
    }
    var bg=Daten.Gruppe("Brett "+(bi+1)+" · "+b.inhalt[0].zielName,tafelGo.transform);bg.layer=27;
    Vector2 dir=b.richtung;float dx=dir.x,dz=-dir.y;
    bg.transform.localPosition=new Vector3(dir.x*TafelVersatz,TafelHoeheOben-bi*TafelReihenAbstand,-dir.y*TafelVersatz);
    bg.transform.localRotation=Quaternion.LookRotation(new Vector3(-dz,0f,dx),Vector3.up);
    var bmf=bg.AddComponent<MeshFilter>();bmf.sharedMesh=pfeilMesh;
    var bmr=bg.AddComponent<MeshRenderer>();bmr.sharedMaterial=Beschriftet(zeilen);bretterMitSchrift++;
    Schneehaube.Setze(bg.transform,Schneehaube.Brett,0);
    // Kurze dunkle Nagelköpfe sitzen an den Rändern, getrennt von der Schrift.
    for(int nagelSeite=-1;nagelSeite<=1;nagelSeite+=2)foreach(float nx in new[]{-.98f,.52f})foreach(float ny in new[]{-.21f,.21f}){
     var nagel=GameObject.CreatePrimitive(PrimitiveType.Sphere);nagel.name="Nagelkopf";nagel.layer=27;nagel.transform.SetParent(bg.transform,false);
     nagel.transform.localPosition=new Vector3(nx,ny,nagelSeite*(WegtafelHolz.BrettStaerke*.5f+.003f));nagel.transform.localScale=new Vector3(.035f,.035f,.009f);
     nagel.GetComponent<Renderer>().sharedMaterial=pfostenStoff;var collider=nagel.GetComponent<Collider>();if(collider){collider.enabled=false;UnityEngine.Object.Destroy(collider);}
    }
   }
   tf.nahText=sb.ToString();tafeln.Add(tf);
  }
  // Messwerte sammeln.
  var tIds=new List<string>();var tNamen=new List<string>();var tKorridor=new List<float>();
  var tX=new List<float>();var tZ=new List<float>();var tBoden=new List<float>();var nX=new List<float>();var nZ=new List<float>();var gruppenText=new List<string>();
  var zIds=new List<string>();var zNamen=new List<string>();var rList=new List<string>();var zieleSet=new HashSet<string>(StringComparer.Ordinal);
  float kmin=float.PositiveInfinity;int brettAnzahl=0;
  foreach(var t in tafeln){
   tIds.Add(t.id);tNamen.Add(t.name);tKorridor.Add(t.korridor);tX.Add(t.basis.x);tZ.Add(t.basis.y);
   tBoden.Add(t.ort?t.ort.position.y-g.Hoehe(t.basis):float.NaN);if(t.korridor<kmin)kmin=t.korridor;
   var richtung=t.bretter.Count>0?t.bretter[0].richtung:Vector2.up;nX.Add(richtung.y);nZ.Add(-richtung.x);
   foreach(var b in t.bretter){brettAnzahl++;gruppenText.Add(t.id+"|"+b.inhalt.Count);foreach(var ziel in b.inhalt){
    zieleSet.Add(ziel.zielId);zIds.Add(ziel.zielId);zNamen.Add(ziel.zielName);
    float grad=Fahrt.Winkel(b.richtung)*Mathf.Rad2Deg;
    rList.Add(t.id+"|"+ziel.zielName+"|"+Zahl(grad)+"|"+Zahl(ziel.meter)+"|"+Zahl(b.richtung.x)+"|"+Zahl(b.richtung.y)+"|"+ziel.wegId);
   }}
  }
  m.tafeln=tafeln.Count;m.bretter=brettAnzahl;m.ziele=zieleSet.Count;m.bretterMitSchrift=bretterMitSchrift;
  m.tafelIds=tIds.ToArray();m.tafelNamen=tNamen.ToArray();m.tafelKorridor=tKorridor.ToArray();
  m.tafelX=tX.ToArray();m.tafelZ=tZ.ToArray();m.tafelBodenAbstand=tBoden.ToArray();m.tafelNormalX=nX.ToArray();m.tafelNormalZ=nZ.ToArray();m.brettGruppen=gruppenText.ToArray();
  m.zielIds=zIds.ToArray();m.zielNamen=zNamen.ToArray();m.richtungen=rList.ToArray();
  m.korridorMin=tafeln.Count>0?kmin:-1f;
  Melde(m);
 }
 static void Melde(WegtafelMessung m){
  if(m==null)return;
  Ablauf.Log("Wegtafel Messung · Tafeln "+m.tafeln+" · Bretter "+m.bretter+" · Ziele "+m.ziele+" · Netz "+m.orte+"/"+m.wege+" · Korridor min "+Zahl(m.korridorMin)+" m (Soll "+Zahl(m.korridorSoll)+" m, Wagenradius "+Zahl(m.wagenRadius)+" m) · Schriftbretter "+m.bretterMitSchrift+" · übersprungen "+m.uebersprungen+" · Zielnamen ["+string.Join(", ",m.zielNamen)+"] · Richtungen ["+string.Join(" ; ",m.richtungen)+"]");
 }
 // Wird aus Ablauf.InsBild gerufen: billige Zustandsprobe, keine Allokation im Regelfall.
 public void Pfosten(Action<Vector2> dazu){foreach(var t in tafeln)if(t.ort)dazu(t.basis);}
 public void Aktualisieren(float zeit){
  if(entsorgt||f==null||g==null||!g.Bruch)return;
  int sig=NetzSignatur();
  if(sig!=signatur){signatur=sig;Baue();}
  Schneehaube.Tick();
 }
 public string NahText(Vector2 ort){
  if(entsorgt||tafeln.Count==0)return null;
  string txt=null;float best=NahRadius*NahRadius;
  for(int i=0;i<tafeln.Count;i++){
   var t=tafeln[i];float d=(t.basis-ort).sqrMagnitude;
   if(d<=best){best=d;txt=t.nahText+f.StoerungAushang(t.basis);}
  }
  return txt;
 }
 public void Dispose(){
  if(entsorgt)return;entsorgt=true;
  if(wurzel){wurzel.SetActive(false);Daten.Entferne(wurzel);wurzel=null;}
  tafeln.Clear();foreach(var m in beschriftet.Values)if(m){Daten.Entferne(m.GetTexture("_Kerbe"));Daten.Entferne(m);}beschriftet.Clear();
  if(pfeilMesh){Daten.Entferne(pfeilMesh);pfeilMesh=null;}
  if(pfostenMesh){Daten.Entferne(pfostenMesh);pfostenMesh=null;}
  if(pfostenStoff){Daten.Entferne(pfostenStoff);pfostenStoff=null;}
  if(bretterStoff){Daten.Entferne(bretterStoff);bretterStoff=null;}
 }
}
public partial class Ablauf {
 Wegtafeln wegtafeln;
 void WegtafelnAufbauen(Fahrt f){
  WegtafelnAbbauen();
  if(f!=null&&f.g!=null&&f.g.Bruch)wegtafeln=new Wegtafeln(f);
 }
 void WegtafelnAbbauen(){if(wegtafeln!=null){wegtafeln.Dispose();wegtafeln=null;}}
 void WegtafelnPflegen(float zeit){if(wegtafeln!=null)wegtafeln.Aktualisieren(zeit);}
 string WegtafelNahText(Vector2 ort)=>wegtafeln!=null?wegtafeln.NahText(ort):null;
 public WegtafelMessung WegtafelBestand=>wegtafeln!=null?wegtafeln.Messung:null;
 public string WegtafelBerichtJson()=>wegtafeln!=null?wegtafeln.BerichtJson():"";
}
}
