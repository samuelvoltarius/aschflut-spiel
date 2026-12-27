using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O181 · Legt die gezeichneten Arbeitsplätze als Zellen für die Fußwege ab. Gemessen am Netz zwischen Knie und Schulter,
// deshalb stimmen Bild und Sperre überein, auch wenn später ein Gerät dazukommt oder umzieht.
public partial class Ablauf {
 const float FestUnten=.28f,FestOben=1.35f,FestKoerper=.24f;
 long festStand;float festZeit;
 static bool FestWurzel(string n)=>n.Contains("Werkplätze")||n.Contains("Arbeitsplätze")||n=="Wegbauten"||n.StartsWith("Nähplatz");
 // Getreide und Beete soll man durchqueren können.
 static bool FestWeich(string n)=>n.StartsWith("acker_")||n.StartsWith("Korn")||n.Contains("Rauch")||n.Contains("Licht");
 // Werkstattgeräte wechseln mit der Entfernung ihr Netz. Gemessen wird immer die mittlere Stufe, nur sie bleibt lesbar.
 Mesh FestMesh(MeshFilter m)=>m.sharedMesh.name.StartsWith("Werkstatt · ")&&kettenansicht!=null&&kettenansicht.Netze.teile.TryGetValue(m.name,out var teil)?teil.stufe[1]:m.sharedMesh;
 Fahrt festFahrt;IEnumerator<int> festLauf;readonly Dictionary<long,float> festHoehe=new Dictionary<long,float>();
 // Was einmal vermessen ist, bleibt bekannt; nach einer Lieferung kommt nur das neue Teil dazu.
 readonly Dictionary<(Mesh,Vector3,Vector3,Vector3),List<long>> festTeile=new Dictionary<(Mesh,Vector3,Vector3,Vector3),List<long>>();
 static readonly string[] FestDinge={"fass","fass_alt","kiste_gross","kiste_klein","loeschbottich","hackklotz","jaegertasche"};
 readonly List<(Transform ort,Bounds mass)> festDinge=new List<(Transform,Bounds)>();
 // Grundriss eines Dings: Kisten eckig, alles andere rund.
 void FestDing(Fahrt f,Transform ort,Bounds mass,HashSet<long> kern){
  var u=ort.TransformPoint(mass.min);var o=ort.TransformPoint(mass.max);float boden=f.g.Hoehe(new Vector2(ort.position.x,-ort.position.z));if(Max(u.y,o.y)<boden+FestUnten||Min(u.y,o.y)>boden+FestOben)return;
  bool eckig=ort.name.Contains("kiste");int n=Max(2,CeilToInt(Max(mass.size.x,mass.size.z)/.06f));
  for(int x=0;x<=n;x++)for(int z=0;z<=n;z++){float a=x/(float)n*2-1,b=z/(float)n*2-1;if(!eckig&&a*a+b*b>1)continue;var q=ort.TransformPoint(mass.center+new Vector3(a*mass.extents.x,0,b*mass.extents.z));kern.Add(Fahrt.FestSchluessel(new Vector2(q.x,-q.z)));}
 }
 void FestnetzPruefen(Fahrt f,float dt){
  if(f==null||!f.g.Bruch||bau==null)return;if(festFahrt!=f){festFahrt=f;festStand=0;festZeit=0;festLauf=null;festHoehe.Clear();}
  // Höchstens anderthalb Millisekunden je Bild; bis zum Ende gilt der vorige Stand.
  if(festLauf!=null){var u=System.Diagnostics.Stopwatch.StartNew();while(u.Elapsed.TotalMilliseconds<1.5)if(!festLauf.MoveNext()){festLauf=null;break;}return;}
  // Weit weg blenden sich die Arbeitsplätze aus; dann bleibt gültig, was zuletzt dort stand.
  if((festZeit-=dt)>0||f.Dorfkette!=null&&kettenansicht==null||(f.p.ort-new Vector2(0,54)).sqrMagnitude>8100)return;festZeit=2;long stand=17;var netze=new List<MeshFilter>();
  foreach(Transform w in bau.ort)if(w.gameObject.activeInHierarchy&&FestWurzel(w.name))foreach(var m in w.GetComponentsInChildren<MeshFilter>())if(m.sharedMesh&&m.GetComponent<MeshRenderer>()&&!FestWeich(m.name)&&!FestWeich(m.sharedMesh.name))netze.Add(m);
  foreach(var m in netze){var p=m.transform.position;stand=unchecked(stand*31+FestMesh(m).GetHashCode()+RoundToInt(p.x*2)*7919L+RoundToInt(p.z*2)*104729L);}
  // Fässer, Kisten, Kübel und Pfosten im Dorf: Ihre Netze sind nicht lesbar, das Körpermaß reicht.
  festDinge.Clear();foreach(var id in FestDinge)Dinge.Gestellte(id,festDinge);
  foreach(var d in festDinge){var p=d.ort.position;stand=unchecked(stand*31+RoundToInt(p.x*10)*7919L+RoundToInt(p.z*10)*104729L);}
  f.KarrenPfosten?.Invoke(q=>stand=unchecked(stand*31+RoundToInt(q.x*10)*7919L+RoundToInt(q.y*10)*104729L));
  if(stand==festStand)return;festStand=stand;festLauf=FestnetzMessen(f,netze);
 }
 // Für Proben: Bis Vespers Kisten und die Werkstätten stehen, dauert es einige Bilder. Die Leute selbst gehören nicht zum Gemessenen.
 void DorfAufbauen(Fahrt f){for(int i=0;i<60;i++){f.p.hueter=1;f.k.gegner.Clear();f.Tick(.016f);InsBild(.016f,i==0);}FestnetzSofort(f);}
 // Für Proben: sofort bis zum Ende rechnen.
 void FestnetzSofort(Fahrt f){festZeit=0;if(festLauf==null)FestnetzPruefen(f,0);if(festLauf!=null){while(festLauf.MoveNext()){}festLauf=null;}}
 IEnumerator<int> FestnetzMessen(Fahrt f,List<MeshFilter> netze){
  var u=new System.Diagnostics.Stopwatch();u.Start();var kern=new HashSet<long>();int blind=0,neu=0,zaehl=0;
  foreach(var m in netze){
   if(!m||!m.sharedMesh)continue;var netz=FestMesh(m);var tr=m.transform;
   var kennung=(netz,tr.position,tr.eulerAngles,tr.lossyScale);
   if(!festTeile.TryGetValue(kennung,out var teil)){
    if(!netz.isReadable){blind++;Log("Festnetz · nicht lesbar "+m.name);continue;}
    teil=new List<long>();neu++;var ecken=netz.vertices;var lage=tr.localToWorldMatrix;var mitte=m.GetComponent<MeshRenderer>().bounds;var eigen=new HashSet<long>();
    float boden=f.g.Hoehe(new Vector2(mitte.center.x,-mitte.center.z));
    if(mitte.min.y<=boden+FestOben+1&&mitte.max.y>=boden-1){
     for(int i=0;i<ecken.Length;i++){ecken[i]=lage.MultiplyPoint3x4(ecken[i]);if((i&511)==511)yield return 0;}
     for(int s=0;s<netz.subMeshCount;s++){if(netz.GetTopology(s)!=MeshTopology.Triangles)continue;var t=netz.GetTriangles(s);yield return 0;
      for(int i=0;i<t.Length;i+=3){
       Vector3 a=ecken[t[i]],b=ecken[t[i+1]]-a,c=ecken[t[i+2]]-a;int n=Clamp(CeilToInt(Max(b.magnitude,Max(c.magnitude,(b-c).magnitude))/.07f),1,120);
       for(int x=0;x<=n;x++)for(int y=0;y<=n-x;y++){
        var q=a+b*(x/(float)n)+c*(y/(float)n);var k=new Vector2(q.x,-q.z);long z=Fahrt.FestSchluessel(k);if(eigen.Contains(z))continue;
        if(!festHoehe.TryGetValue(z,out float grund))festHoehe[z]=grund=f.g.Hoehe(k);float h=q.y-grund;if(h>FestUnten&&h<FestOben){eigen.Add(z);teil.Add(z);}
        if((++zaehl&63)==0)yield return 0;
       }
      }}
    }
    festTeile[kennung]=teil;
   }
   kern.UnionWith(teil);yield return 0;
  }
  foreach(var d in festDinge)if(d.ort)FestDing(f,d.ort,d.mass,kern);yield return 0;
  f.KarrenPfosten?.Invoke(q=>{for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)kern.Add(Fahrt.FestSchluessel(q+new Vector2(i,j)*.05f));}); // Wegweiser
  if(festTeile.Count>600)festTeile.Clear();
  var zellen=new HashSet<long>();int w0=CeilToInt(FestKoerper/.1f);
  foreach(long k in kern){int x=(int)(k>>32),z=(int)k;for(int i=-w0;i<=w0;i++)for(int j=-w0;j<=w0;j++)if(i*i+j*j<=FestKoerper*FestKoerper*100+.01f)zellen.Add(((long)(x+i)<<32)|(uint)(z+j));if((++zaehl&31)==0)yield return 0;}
  f.FestSetzen(zellen);Log("Festnetz · "+netze.Count+" Netze und "+festDinge.Count+" Dinge, "+neu+" neu vermessen, "+kern.Count+" Kernzellen, "+zellen.Count+" gesperrt, "+blind+" nicht lesbar, "+u.ElapsedMilliseconds+" ms über die Bilder");
 }
}
public sealed partial class Hain {
 // Stämme für den Boden zwischen den Wegen, Radius wie bei der Wagenprüfung.
 public void Stammkreise(List<Vector3> ziel){
  if(felder!=null)foreach(var feld in felder)foreach(var b in feld.gruppe)if(!b.gefaellt&&!b.frei&&(b.art.typ==0||b.art.typ==1||b.art.typ==6))ziel.Add(new Vector3(b.p.x,-b.p.z,Clamp(b.art.r,.12f,.6f)*b.faktor));
 }
}
}
