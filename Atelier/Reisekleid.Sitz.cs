using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Ärmel und Hosenbeine liegen auf Haut und Strumpf. Ihre eigene Zweiknochenbindung kannte
// keine Armdrehung; bei hohem Knie trat das Bein bis zu 3 cm durch das Tuch.
// Nahe am Körper übernehmen sie darum dessen Gewichte. Der weite Rock bleibt, wie er ist.
internal sealed partial class Reisekleid {
   const float SitzFest=.026f,SitzLos=.048f;
   internal sealed class Koerperfeld {
      public readonly List<Vector3> ort=new List<Vector3>();
      public readonly List<Vector3> huelle=new List<Vector3>(); // wirklicher Körper dieser Figur im Raum des Schnitts
      public float weiter; // so weit liegt der wirkliche Körper höchstens neben den gemeinsamen Schneiderkoordinaten
      public readonly List<BoneWeight> gewicht=new List<BoneWeight>();
      public readonly Dictionary<Vector3Int,List<int>> zelle=new Dictionary<Vector3Int,List<int>>();
   }
   static readonly Dictionary<Mesh,Koerperfeld> koerper=new Dictionary<Mesh,Koerperfeld>();
   internal static Koerperfeld Feldkarte(Skelett rig){
      var schluessel=rig.haut.sharedMesh;
      if(koerper.TryGetValue(schluessel,out var k))return k;
      k=new Koerperfeld();var da=new HashSet<Vector3Int>();
      var ruhe=new Matrix4x4[rig.gelenke.Length];for(int i=0;i<ruhe.Length;i++)ruhe[i]=Matrix4x4.TRS(Daten.V(rig.mass.rest,3*i),rig.achsen[i],Vector3.one);
      foreach(var r in new[]{rig.haut,rig.beine}){
         var m=r.sharedMesh;var p=new List<Vector3>();m.GetUVs(1,p);var w=m.boneWeights;
         if(p.Count!=m.vertexCount)continue;
         var echt=m.vertices;var binde=m.bindposes;
         // Schneiderkoordinaten sind seitenverkehrt zum Achsenraum der Gelenke.
         for(int i=0;i<p.Count;i++)p[i]=new Vector3(-p[i].x,p[i].y,p[i].z);
         var nr=System.Array.ConvertAll(r.bones,b=>System.Array.IndexOf(rig.gelenke,b));
         for(int i=0;i<p.Count;i++){
            if(p[i].y>1.53f||!da.Add(Vector3Int.FloorToInt(p[i]/.010f)))continue;
            var g=w[i];
            if(nr[g.boneIndex0]<0||g.weight1>0&&nr[g.boneIndex1]<0||g.weight2>0&&nr[g.boneIndex2]<0||g.weight3>0&&nr[g.boneIndex3]<0)continue;
            g.boneIndex0=nr[g.boneIndex0];g.boneIndex1=Max(0,nr[g.boneIndex1]);g.boneIndex2=Max(0,nr[g.boneIndex2]);g.boneIndex3=Max(0,nr[g.boneIndex3]);
            var z=Vector3Int.FloorToInt(p[i]/SitzLos);
            if(!k.zelle.TryGetValue(z,out var l))k.zelle.Add(z,l=new List<int>());
            l.Add(k.ort.Count);k.ort.Add(p[i]);k.gewicht.Add(g);
            // Die Schneiderkoordinaten sind für alle Figuren gleich. Der wirkliche Körper liegt dort, wohin seine Bindung ihn in der Ruhelage des Schnitts stellt.
            if(p[i].y<1.25f&&Abs(p[i].x)<.262f){
               var h=w[i];Vector3 V1(int bein,float wert,int nummer)=>wert<=0?Vector3.zero:wert*(ruhe[nummer]*binde[bein]).MultiplyPoint3x4(echt[i]);
               var o=V1(h.boneIndex0,h.weight0,g.boneIndex0)+V1(h.boneIndex1,h.weight1,g.boneIndex1)+V1(h.boneIndex2,h.weight2,g.boneIndex2)+V1(h.boneIndex3,h.weight3,g.boneIndex3);
               k.huelle.Add(o);k.weiter=Max(k.weiter,(o-p[i]).magnitude);
            }
         }
      }
      koerper.Add(schluessel,k);return k;
   }
   void Anpassen(int anfang,int ende,bool hose){
      var k=feld??Feldkarte(rig);if(k.ort.Count==0)return;
      var summe=new float[rig.gelenke.Length];var benutzt=new List<int>();var nah=new List<(int,float)>();
      float mitte=0;int zahl=0;
      for(int i=anfang;i<ende;i++){
         var p=punkte[i];var z=Vector3Int.FloorToInt(p/SitzLos);float best=SitzLos*SitzLos;nah.Clear();
         for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int t=-1;t<=1;t++)
            if(k.zelle.TryGetValue(z+new Vector3Int(x,y,t),out var l))foreach(int j in l){
               float d=(k.ort[j]-p).sqrMagnitude;if(d>=SitzLos*SitzLos)continue;nah.Add((j,d));best=Min(best,d);
            }
         if(nah.Count==0)continue;
         float an=1-SmoothStep(0,1,InverseLerp(SitzFest,SitzLos,Sqrt(best)));
         mitte+=Sqrt(best);zahl++;
         if(an<=0)continue;
         void Dazu(int b,float w){if(w<=0)return;if(summe[b]==0)benutzt.Add(b);summe[b]+=w;}
         float alles=0;foreach(var (j,d) in nah)alles+=Exp((best-d)*3472f);
         foreach(var (j,d) in nah){
            float f=an*Exp((best-d)*3472f)/alles;var g=k.gewicht[j];
            Dazu(g.boneIndex0,g.weight0*f);Dazu(g.boneIndex1,g.weight1*f);Dazu(g.boneIndex2,g.weight2*f);Dazu(g.boneIndex3,g.weight3*f);
         }
         var e=gewichte[i];float r=1-an;
         Dazu(e.boneIndex0,e.weight0*r);Dazu(e.boneIndex1,e.weight1*r);Dazu(e.boneIndex2,e.weight2*r);Dazu(e.boneIndex3,e.weight3*r);
         benutzt.Sort((a,b)=>summe[b].CompareTo(summe[a]));
         int n=Min(4,benutzt.Count);float s=0;for(int j=0;j<n;j++)s+=summe[benutzt[j]];
         gewichte[i]=new BoneWeight{
            boneIndex0=benutzt[0],weight0=summe[benutzt[0]]/s,
            boneIndex1=n>1?benutzt[1]:0,weight1=n>1?summe[benutzt[1]]/s:0,
            boneIndex2=n>2?benutzt[2]:0,weight2=n>2?summe[benutzt[2]]/s:0,
            boneIndex3=n>3?benutzt[3]:0,weight3=n>3?summe[benutzt[3]]/s:0};
         foreach(int b in benutzt)summe[b]=0;benutzt.Clear();
      }
      if(Ablauf.Test)Ablauf.Log($"Reisekleid Sitz · {(hose?"Hose":"Ärmel")} {zahl}/{ende-anfang} Punkte am Körper, Abstand im Mittel {1000*mitte/Max(1,zahl):F1} mm, Feld {k.ort.Count}");
   }
}
}
