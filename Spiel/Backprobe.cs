using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace Aschflut {
// --backprobe: Liefert BakeMesh dieselben Punkte, wenn die Karte die Häute verformt (O169)? Socken, Nägel, Fußkontakt und Futter lesen sie zurück.
// Verglichen wird mit einer eigenen Rechnung aus Knochen, Gewichten und Formreglern, also ohne zweiten Spieler. Dazu die Kosten von BakeMesh.
public partial class Ablauf {
 IEnumerator Backprobe(){
  Bereit();ZumTitel();Bildgang(.01f);yield return null;var de=CultureInfo.InvariantCulture;
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);versteckt=true;yield return null;var hier=f.MarktPosition(0);hier=f.g.Nahe(hier,.35f,true,hier);f.p.ort=hier;f.Stopp();
  for(int i=0;i<200;i++){f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=hier;f.k.zeit=654;Bildgang(1/30f);yield return null;}
  int geprueft=0,ausgelassen=0,schlecht=0;float hoechst=0;double summe=0;long punkte=0;double ms=0;var m=new Mesh();string schlimmste="";
  var aus=new SortedDictionary<string,int>(System.StringComparer.Ordinal);void Aus(SkinnedMeshRenderer r,string grund){ausgelassen++;string k=grund+" | "+r.name;aus.TryGetValue(k,out int n);aus[k]=n+1;}
  foreach(var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)){
   var q=r.sharedMesh;string grund=!r.enabled?"aus":!q?"kein Netz":!q.isReadable?"nicht lesbar":r.bones.Length==0?"keine Knochen":r.bones.Any(b=>!b)?"Knochen fehlt":q.bindposes.Length!=r.bones.Length?"Bindung "+q.bindposes.Length+" zu "+r.bones.Length:r.quality!=SkinQuality.Bone4&&r.quality!=SkinQuality.Auto?"Guete "+r.quality:null;
   if(grund!=null){Aus(r,grund);continue;}
   var uhr=System.Diagnostics.Stopwatch.StartNew();r.BakeMesh(m,true);ms+=uhr.Elapsed.TotalMilliseconds;var ist=m.vertices;var v=q.vertices;if(ist.Length!=v.Length){schlecht++;Log("BACKEN | Punktzahl falsch "+r.name);continue;}
   var dv=new Vector3[v.Length];for(int k=0;k<q.blendShapeCount;k++){float w=r.GetBlendShapeWeight(k);if(w==0||q.GetBlendShapeFrameCount(k)!=1)continue;q.GetBlendShapeFrameVertices(k,0,dv,null,null);float a=w/q.GetBlendShapeFrameWeight(k,0);for(int i=0;i<v.Length;i++)v[i]+=dv[i]*a;}
   var bind=q.bindposes;var knochen=r.bones.Select((b,i)=>b.localToWorldMatrix*bind[i]).ToArray();var welt=r.transform.localToWorldMatrix;var g=q.boneWeights;if(g.Length!=v.Length){Aus(r,"Gewichte "+g.Length+" zu "+v.Length);continue;}
   float max=0;for(int i=0;i<v.Length;i++){var b=g[i];float s=b.weight0+b.weight1+b.weight2+b.weight3;if(s<=0)continue;
    var p=(knochen[b.boneIndex0].MultiplyPoint3x4(v[i])*b.weight0+knochen[b.boneIndex1].MultiplyPoint3x4(v[i])*b.weight1+knochen[b.boneIndex2].MultiplyPoint3x4(v[i])*b.weight2+knochen[b.boneIndex3].MultiplyPoint3x4(v[i])*b.weight3)/s;
    float d=(p-welt.MultiplyPoint3x4(ist[i])).magnitude;summe+=d;if(d>max)max=d;}
   punkte+=v.Length;geprueft++;if(max>.0005f)schlecht++;if(max>hoechst){hoechst=max;schlimmste=r.transform.root.name+"/"+r.name;}
  }
  Log(string.Format(de,"BACKEN | {0} Haeute geprueft, {1} ausgelassen, ueber 0,5 mm daneben {2}, groesste Abweichung {3:F3} mm bei {4}, Mittel {5:F5} mm; BakeMesh {6:F1} ms fuer {7} Tsd. Punkte",geprueft,ausgelassen,schlecht,hoechst*1000,schlimmste,punkte>0?summe/punkte*1000:0,ms,punkte/1000));
  foreach(var x in aus)Log("BACKEN | ausgelassen "+x.Value+" mal: "+x.Key);
  cam.targetTexture=null;u.Anfang(1920,1080,true);Foto("markt-backprobe",1920,1080);Destroy(m);
  yield return BackNah();Log("Backprobe OK");Application.Quit(0);
 }
 // Hände und Füße von nahem, im Atelier mit festem Takt: Nägel und Socken liegen auf gebackenen Punkten. Dieselben Bilder aus einem Spieler
 // mit Verformung auf dem Prozessor müssen gleich aussehen. Je Fuß einmal wie getragen und einmal ohne Schuhwerk.
 IEnumerator BackNah(){
  ZumAtelier(1);versteckt=true;
  foreach(int nr in new[]{1,0,2}){
   if(rolle!=nr)Modell(nr);Ausschnitt(2,true);for(int j=0;j<40;j++)Rahmen(1/30f,1440,900);yield return null;for(int j=0;j<4;j++)Rahmen(1/30f,1440,900);
   var netze=held.ort.GetComponentsInChildren<Renderer>().Where(x=>x.enabled).ToArray();Log("BACKEN | Figur "+nr+": "+string.Join(", ",netze.Select(x=>x.name).Distinct()));
   var schuhe=netze.Where(x=>x.name.Contains("Schuh")||x.name.Contains("Stiefel")||x.name.Contains("Sohle")||x.name.Contains("Sandale")||x.name.Contains("Riemen")).ToArray();
   using(var b=new Proben(900,700,2,3)){
    int i=0;
    foreach(var seite in new[]{"r","l"}){PortraetBlick((held.rig.Welt("hand_"+seite)+held.rig.Welt("middle_02_"+seite))*.5f,.033f,.5f*(seite=="r"?-1:1),.12f);b.Bild(cam,i++);}
    foreach(bool ohne in new[]{false,true}){
     foreach(var x in schuhe)x.forceRenderingOff=ohne;
     foreach(var seite in new[]{"r","l"}){PortraetBlick(held.rig.Welt("ball_"+seite),.35f,.5f*(seite=="r"?-1:1),.16f);b.Bild(cam,i++);}
    }
    foreach(var x in schuhe)x.forceRenderingOff=false;
    b.Sichern("nah"+nr);
   }
   yield return null;
  }
 }
}
}
