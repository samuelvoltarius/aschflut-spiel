using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wind in Stoff und Haar ohne Stoffrechnung (O44): zwei Formen je Netz, um eine Viertelwelle versetzt.
// Zusammen ergeben sie eine Welle, die über den Saum läuft. Böen ändern Stärke und Tempo, der Zug schiebt den Stoff zur Seite.
// Als Netzform wandert der Wind auch in andere Darstellungen mit.
public sealed class Windform {
 struct Teil {public SkinnedMeshRenderer r;public int a;public float staerke;}
 readonly List<Teil> teile=new List<Teil>();readonly float n0=UnityEngine.Random.value*90;float phase;
 // gewicht: 0 fest, 1 freier Saum, in Kopf- und Rumpfkoordinaten der Bindepose (Meter).
 public void Dazu(SkinnedMeshRenderer r,Matrix4x4 lage,Func<Vector3,float> gewicht,float hub,float welle,HashSet<int> nur=null){
  var m=r.sharedMesh;if(!m||!m.isReadable)return;var p=m.vertices;var n=m.normals;var a=new Vector3[p.Length];var b=new Vector3[p.Length];var c=new Vector3[p.Length];var inv=lage.inverse;bool etwas=false;
  for(int i=0;i<p.Length;i++){
   if(nur!=null&&!nur.Contains(i))continue;var q=lage.MultiplyPoint3x4(p[i]);float w=gewicht(q);if(w<=.001f)continue;etwas=true;
   var v=lage.MultiplyVector(n[i]).normalized;v.y*=.3f;float bogen=Atan2(q.x,q.z),f=bogen*welle-q.y*17;
   // Der Stoff weicht nur nach außen aus, damit er nicht in den Körper schlägt.
   a[i]=inv.MultiplyVector(v*(hub*w*(.5f+.5f*Sin(f))));b[i]=inv.MultiplyVector(v*(hub*w*(.5f+.5f*Cos(f))));c[i]=inv.MultiplyVector(new Vector3(.9f,.12f,.25f)*(hub*1.6f*w*w));
  }
  if(!etwas)return;int k=m.blendShapeCount;m.AddBlendShapeFrame("WindA",100,a,null,null);m.AddBlendShapeFrame("WindB",100,b,null,null);m.AddBlendShapeFrame("Windzug",100,c,null,null);r.sharedMesh=null;r.sharedMesh=m;teile.Add(new Teil{r=r,a=k,staerke=1});
 }
 // seite: Windrichtung quer zur Person, -1 bis 1.
 public void Tick(float zeit,float wind,float fahrt,float seite){
  float boe=Clamp01(.25f+1.3f*PerlinNoise(n0+zeit*.31f,3.7f)-.35f+.25f*PerlinNoise(n0+zeit*1.7f,8.1f)),s=Clamp01(wind*boe*1.5f+fahrt*.4f);phase=zeit*(5.2f+n0*.01f)+2.2f*PerlinNoise(n0+zeit*.4f,1);
  foreach(var t in teile){if(!t.r)continue;t.r.SetBlendShapeWeight(t.a,100*s*(.5f+.5f*Sin(phase)));t.r.SetBlendShapeWeight(t.a+1,100*s*(.5f+.5f*Cos(phase)));t.r.SetBlendShapeWeight(t.a+2,100*s*seite);}
 }
}
}
