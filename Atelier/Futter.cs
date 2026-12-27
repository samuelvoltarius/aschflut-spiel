using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A separate fitted mesh shares the skeleton, never the material or the
// original triangle list. Shrink the morph set to channels used on the trunk.
public sealed class Futter:IDisposable {
 sealed class Vorlage {
   public Mesh netz;
   public int[] kanaele;
   public Vector3[] beide;
 }
 static readonly Vorlage[] cache=new Vorlage[3];
 readonly Spielerin h;
 readonly Vorlage vorlage;
 public readonly SkinnedMeshRenderer netz;
 public bool oben,unten;
 public readonly Zwickel mitte;
 public readonly Gliederkette kette,collier;
 public static readonly string[] Namen={"Nachtaster","Hauch Tüll","Neckholder","Schwarze Blüte","Chantilly","Punkttüll","Blütenkreuz"};
 // Match the small convex feature in the authored base mesh, rather
 // than the global depth maximum. Those are separated by ~4 cm here.
 // Fit a tangent plane in a 14 mm neighbourhood, rank the positive
 // residuals and use their weighted centroid. No per-frame search.
 public const float Radius=.026f;
 static Vector3 Sitz(List<Vector3> v,int seite){
   var flaeche=v.FindAll(p=>Abs(p.x)>.04f&&Abs(p.x)<.156f&&p.y>1.253f&&p.y<1.401f&&p.z>.12f&&(p.x>0)==(seite==0));
   var merkmale=new List<(Vector3 ort,float hoehe)>();
   foreach(Vector3 p in flaeche){
      if(Abs(p.x)<.075f||Abs(p.x)>.136f||p.y<1.29f||p.y>1.375f||p.z<.156f)continue;
      int n=0;Vector3 s=Vector3.zero;float xx=0,xy=0,yy=0,xz=0,yz=0;
      foreach(var q in flaeche){
         Vector3 d=(q-p)*1000;
         if(d.sqrMagnitude>196)continue;
         n++;s+=d;xx+=d.x*d.x;xy+=d.x*d.y;yy+=d.y*d.y;xz+=d.x*d.z;yz+=d.y*d.z;
      }
      if(n<6)continue;
      s/=n;xx-=n*s.x*s.x;xy-=n*s.x*s.y;yy-=n*s.y*s.y;xz-=n*s.x*s.z;yz-=n*s.y*s.z;
      float det=xx*yy-xy*xy;if(det<.001f)continue;
      float u=(xz*yy-yz*xy)/det,w=(yz*xx-xz*xy)/det;
      float relief=(u*s.x+w*s.y-s.z)/Sqrt(1+u*u+w*w);
      if(relief>0)merkmale.Add((p,relief));
   }
   if(merkmale.Count<6)throw new InvalidOperationException("Stoff ohne lokale Passpunkte");
   merkmale.Sort((a,b)=>b.hoehe.CompareTo(a.hoehe));
   Vector3 sum=Vector3.zero;float norm=0;
   for(int i=0;i<Min(24,merkmale.Count);i++){
      var t=merkmale[i];if((t.ort-merkmale[0].ort).sqrMagnitude>.000196f)continue;
      float f=t.hoehe*t.hoehe*t.hoehe;
      sum+=t.ort*f;norm+=f;
   }
   return sum/norm;
 }
 public Vector3 Anker(int seite)=>vorlage.beide[seite];
 static Vorlage Ausschnitt(Skelett rig,int id){
   var quelle=rig.haut.sharedMesh;
   var pos=quelle.vertices;var normal=quelle.normals;
   var w=quelle.boneWeights;var feld=new List<Vector3>();quelle.GetUVs(1,feld);
   var ids=new List<int>();var index=new int[pos.Length];
   for(int j=0;j<pos.Length;j++){
     Vector3 p=feld[j];float x=Abs(p.x);
     bool innen=p.y>.763f&&p.y<1.582f&&x<(p.y<1.10f?.231f:.313f);
     index[j]=innen?ids.Count:-1;
     if(innen)ids.Add(j);
   }
   var tr=new List<int>();var f=quelle.triangles;
   for(int j=0;j<f.Length;j+=3){
     int a=index[f[j]],b=index[f[j+1]],c=index[f[j+2]];
     if(a<0||b<0||c<0)continue;
     tr.Add(a);tr.Add(b);tr.Add(c);
   }
   T[] Hole<T>(IList<T> src){
     T[] dst=new T[ids.Count];for(int j=0;j<dst.Length;j++)dst[j]=src[ids[j]];
     return dst;
   }
   var m=new Mesh{name="Atelier · Schnitt",indexFormat=ids.Count<65535?IndexFormat.UInt16:IndexFormat.UInt32};
   m.vertices=Hole(pos);m.normals=Hole(normal);m.boneWeights=Hole(w);m.bindposes=quelle.bindposes;
   var start=new List<Vector3>();quelle.GetUVs(4,start);
   m.SetUVs(4,Hole(start));m.SetUVs(1,Hole(feld));m.SetTriangles(tr,0,true);
   var dp=new Vector3[pos.Length];var dn=new Vector3[pos.Length];
   var channels=new List<int>();
   for(int i=0;i<quelle.blendShapeCount;i++){
     quelle.GetBlendShapeFrameVertices(i,0,dp,dn,null);
     bool aktiv=false;
     foreach(int j in ids)if(dp[j].sqrMagnitude>1e-14f||dn[j].sqrMagnitude>1e-10f){aktiv=true;break;}
     if(!aktiv)continue;
     channels.Add(i);
     m.AddBlendShapeFrame(quelle.GetBlendShapeName(i),quelle.GetBlendShapeFrameWeight(i,0),Hole(dp),Hole(dn),null);
   }
   if(Ablauf.Test)Ablauf.Log($"Futterschnitt {m.vertexCount} Punkte, {tr.Count/3} Dreiecke, {channels.Count} Formen");
   return new Vorlage{netz=m,beide=id>=0&&id<freigabe.Length?Freigabe(id,feld,f):new[]{Sitz(feld,0),Sitz(feld,1)},kanaele=channels.ToArray()};
 }
 // Freigegebene Sitzpunkte je Figur (id 0..2), |x| und y in Ruhekoordinaten; gleich
 // den Eichpunkten in Sichtschutz.cginc. Seite 0 liegt bei +x, Seite 1 bei -x.
 static readonly Vector2[] freigabe={new Vector2(.1149f,1.3699f),new Vector2(.1150f,1.3650f),new Vector2(.1076f,1.3733f)};
 // Tiefe aus UV1 der vorhandenen Haut: Dreieck unter dem Punkt, sonst gewichtete nächste Punkte.
 static float FreigabeTiefe(List<Vector3> feld,int[] f,Vector2 xy,int seite){
   float tiefe=float.NegativeInfinity;
   for(int j=0;j<f.Length;j+=3){
     Vector3 a=feld[f[j]],b=feld[f[j+1]],c=feld[f[j+2]];
     if((a.x>0)!=(seite==0)||(b.x>0)!=(seite==0)||(c.x>0)!=(seite==0))continue;
     float d=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);
     if(Abs(d)<1e-12f)continue;
     float u=((b.y-c.y)*(xy.x-c.x)+(c.x-b.x)*(xy.y-c.y))/d;
     float v=((c.y-a.y)*(xy.x-c.x)+(a.x-c.x)*(xy.y-c.y))/d;
     if(u<-1e-4f||v<-1e-4f||u+v>1.0001f)continue;
     float z=u*a.z+v*b.z+(1-u-v)*c.z;
     if(z>.12f&&z>tiefe)tiefe=z;
   }
   if(!float.IsNegativeInfinity(tiefe))return tiefe;
   float sum=0,norm=0;
   for(int j=0;j<feld.Count;j++){
     Vector3 p=feld[j];
     if(p.z<=.12f||(p.x>0)!=(seite==0))continue;
     float q=(new Vector2(p.x,p.y)-xy).sqrMagnitude;
     if(q>.015f*.015f)continue;
     float g=1/(q+1e-8f);sum+=p.z*g;norm+=g;
   }
   if(norm<=0)throw new InvalidOperationException("Stoff ohne Fläche am freigegebenen Sitz");
   return sum/norm;
 }
 static Vector3[] Freigabe(int id,List<Vector3> feld,int[] f){
   var e=freigabe[id];var r=new Vector3[2];
   for(int s=0;s<2;s++){
     var xy=new Vector2(s==0?e.x:-e.x,e.y);
     r[s]=new Vector3(xy.x,xy.y,FreigabeTiefe(feld,f,xy,s));
   }
   return r;
 }
 public Futter(Spielerin h){
   this.h=h;var haut=h.rig.haut;
   vorlage=cache[h.id]??=Ausschnitt(h.rig,h.id);
   var o=Daten.Gruppe("Nachtaster");o.transform.SetParent(haut.transform,false);
   netz=o.AddComponent<SkinnedMeshRenderer>();
   netz.sharedMesh=vorlage.netz;netz.bones=haut.bones;netz.rootBone=haut.rootBone;
   netz.quality=SkinQuality.Bone4;netz.updateWhenOffscreen=true;netz.localBounds=haut.localBounds;
   netz.shadowCastingMode=ShadowCastingMode.Off;netz.lightProbeUsage=LightProbeUsage.Off;
   netz.reflectionProbeUsage=ReflectionProbeUsage.Off;
   mitte=new Zwickel(h,vorlage.netz);kette=new Gliederkette(h,vorlage.netz);collier=new Gliederkette(h,vorlage.netz,true);
   var mat=h.MaterialFuer("nachtaster");netz.sharedMaterial=mat;
   mat.SetFloat("_ZWrite",0);mat.SetInt("_Src",(int)BlendMode.SrcAlpha);mat.SetInt("_Dst",(int)BlendMode.OneMinusSrcAlpha);
   mat.renderQueue=2980;
   var l=Anker(0);var r=Anker(1);
   var punkt=new Vector4(Abs(l.x),l.y,Abs(r.x),r.y);
   foreach(var m in new[]{mat,h.stoff["skin"],h.stoff["lining"],h.stoff["legs"]}){m.SetVector("_Einsatz",punkt);m.SetVector("_Passmass",new Vector4(l.z,r.z,Radius,0));}
 }
 public void Kopie(){
   for(int j=0;j<vorlage.kanaele.Length;j++)netz.SetBlendShapeWeight(j,h.rig.haut.GetBlendShapeWeight(vorlage.kanaele[j]));
 }
 public void Tick(){
   // Unter getragenem Kleid keine Wäsche: oben/unten sind reine Zeichenflags je Außenlage.
   // Schnitt, Farbe, Kerben und Steg-Bindung bleiben gespeichert und kehren unverändert zurück.
   oben=!h.lagen[0];unten=!h.lagen[1];
   netz.enabled=oben||unten;mitte.Sicht();kette.Sicht();collier.Sicht();
   var einstellung=new Vector4(oben?1:0,unten?1:0,h.schnitt,h.ruecken?1:0);
   // Haut, Innenfutter und Beine lesen dieselben Anzeigeflags; die deckende Schutzlage
   // bleibt davon unberührt (der Innenteil hängt nicht an _Lagen.x/y).
   var schutz=einstellung;
   h.stoff["skin"].SetVector("_Lagen",schutz);
   h.stoff["lining"].SetVector("_Lagen",schutz);
   h.stoff["legs"].SetVector("_Lagen",schutz);
   if(!netz.enabled&&!h.amulet)return;
   Kopie();
   netz.sharedMaterial.SetFloat("_Tuelligkeit",h.tuell);
   netz.sharedMaterial.SetVector("_Lagen",einstellung);
 }
 public void Dispose(){collier.Dispose();kette.Dispose();mitte.Dispose();if(netz)Daten.Entferne(netz.gameObject);}
}
}
