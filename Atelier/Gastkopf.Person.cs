using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using F=Aschflut.Figurform.F;
namespace Aschflut {
// Eigenes Gesicht für Dorffrauen am Gastkopf (O52, O10). Die Form steckt in Punkten und Normalen, nicht im Shader,
// gilt damit in jeder Darstellung und belegt keinen Platz im Formfeld. Regler und Messpunkte wie in Formfeld.Gesicht.
public sealed partial class Gastkopf {
 sealed class Punkt {public Vector3 ort,breite,weg,dehnen;public float neigung;public bool lid;public int seite;}
 sealed class Kopfnetze {public Mesh[] netz;}
 static readonly Dictionary<string,Kopfnetze> eigene=new Dictionary<string,Kopfnetze>(StringComparer.Ordinal);
 static readonly Vector3 kopfgelenk=new Vector3(0,1.6775f,.0228f);
 // Von Weitem müssen sich Gesichter stärker unterscheiden als bei der eigenen Figur aus der Nähe.
 internal const float Kraft=2.3f;
 public Dorfperson person{get;private set;}
 // Alle Gastköpfe tragen offenes Strähnenhaar. Die Sammelprobe berufsbildkontrolle fragt dieses Merkmal ab.
 internal bool GeschlosseneHaube=>false;
 static List<Punkt> Punkte(Eigenfigur g){
  var l=new List<Punkt>();float w(F f)=>Kraft*g.Wert((int)f);Vector3 V(float a,float b,float c)=>new Vector3(a,b,c);
  void P(Vector3 ort,Vector3 breite,Vector3 weg,Vector3 dehnen=default,float neigung=0,bool lid=false){
   if(weg.sqrMagnitude<1e-5f&&dehnen.sqrMagnitude<1e-7f&&Abs(neigung)<1e-4f)return;
   l.Add(new Punkt{ort=kopfgelenk+ort*.001f,breite=V(1000/breite.x,1000/breite.y,1000/breite.z),weg=weg*.001f,dehnen=dehnen,neigung=neigung,lid=lid});
  }
  P(V(0,98,98),V(75,38,60),V(0,5*w(F.Stirnhoehe),0));P(V(52,80,68),V(30,42,60),V(4*w(F.Stirnbreite),0,0));
  P(V(54,12,76),V(20,17,26),V(3.4f*w(F.Wangenknochen),1.1f*w(F.Wangenknochen),2.1f*w(F.Wangenknochen)));
  P(V(43,-16,80),V(20,22,30),V(3.8f*w(F.Wangen),0,2.4f*w(F.Wangen)));P(V(50,-46,40),V(26,26,46),V(4.6f*w(F.Kiefer),0,0));
  P(V(0,-63,95),V(34,22,34),V(0,-3.4f*w(F.Kinnlaenge),1.2f*w(F.Kinnlaenge)),V(.15f*w(F.Kinnbreite),0,0));
  P(V(31,49,97),V(22,9,20),V(0,2.6f*w(F.Brauen),0));
  P(V(31,32,82),V(18,15,24),V(1.7f*w(F.Augenabstand),0,-1.6f*w(F.Augentiefe)),Vector3.one*(.09f*w(F.Augengroesse)),.10f*w(F.Augenneigung));
  P(V(31,39,96),V(17,5.5f,14),V(0,1.2f*w(F.Lider),0),default,0,true);
  P(V(0,19,108),V(11,17,15),V(0,0,2.8f*w(F.Nasenruecken)));P(V(0,3,112),V(19,20,22),default,V(.17f*w(F.Nasenbreite),0,0));
  P(V(0,-3,116),V(17,17,19),V(0,-2.8f*w(F.Nasenlaenge),1.4f*w(F.Nasenlaenge)));P(V(0,-1,120),V(9,8,10),V(0,2*w(F.Nasenspitze),1.1f*w(F.Nasenspitze)));
  P(V(12,-6,106),V(8,8,12),V(1.6f*w(F.Nasenfluegel),0,0));P(V(0,-28,101),V(32,14,24),default,V(.12f*w(F.Mundbreite),0,0));
  P(V(0,-28,107),V(27,10,16),V(0,0,1.3f*w(F.Lippen)),V(0,.17f*w(F.Lippen),0));P(V(23,-28,96),V(10,9,16),V(0,1.7f*w(F.Mundwinkel),0));
  P(V(76,18,-1),V(20,38,28),default,Vector3.one*(.14f*w(F.Ohren)));
  return l;
 }
 // Kein Gesicht ist gespiegelt: eigener Bogen je Person, die linke Seite steht etwas anders als die rechte.
 static void Brauen(List<Punkt> l,Vector4 b){
  if(b==default)return;
  void P(float x,float y,float br,float weg,int seite){if(weg!=0)l.Add(new Punkt{ort=kopfgelenk+new Vector3(x,y,92)*.001f,breite=new Vector3(1000/br,1000/9f,1000/26f),weg=new Vector3(0,weg*.001f,0),seite=seite});}
  P(14,46,10,b.x,0);P(32,51,11,b.y,0);P(50,47,11,b.z,0);P(34,50,17,b.w,-1);
 }
 // Unter dem Kinn läuft alles aus, damit Hals, Kragen und Haube weiter anschließen.
 static Vector3 Forme(List<Punkt> l,Vector3 p,bool auge){
  float halt=SmoothStep(0,1,InverseLerp(1.588f,1.612f,p.y));if(halt<=0)return p;
  float s=p.x<0?-1:1;var q=new Vector3(p.x*s,p.y,p.z);Vector3 weg=default;float mitte=Clamp01(q.x*166);
  foreach(var o in l){
   if(auge&&o.lid||o.seite!=0&&o.seite!=(int)s)continue;Vector3 d=q-o.ort,e=Vector3.Scale(d,o.breite);float g=Exp(-e.sqrMagnitude);if(g<.0006f)continue;
   var t=o.weg+Vector3.Scale(o.dehnen,d);t.y+=o.neigung*d.x;t.x*=mitte;weg+=g*t;
  }
  q+=weg*halt;return new Vector3(q.x*s,q.y,q.z);
 }
 static Mesh Umformen(Mesh basis,List<Punkt> l,bool auge,string name){
  var g=UnityEngine.Object.Instantiate(basis);g.name=name;g.hideFlags=HideFlags.DontSave;var p=basis.vertices;var n=basis.normals;var neu=new Vector3[p.Length];
  const float e=.0003f;
  // Reines Rechnen über alle Kerne, sonst ruckte das Bild beim ersten Anblick.
  var jx=new Vector3[p.Length];var jy=new Vector3[p.Length];var jz=new Vector3[p.Length];
  System.Threading.Tasks.Parallel.For(0,p.Length,i=>{
   var v=p[i];neu[i]=Forme(l,v,auge);
   Vector3 D(Vector3 a)=>Forme(l,v+e*a,auge)-Forme(l,v-e*a,auge);Vector3 x=D(Vector3.right)/(2*e),y=D(Vector3.up)/(2*e),z=D(Vector3.forward)/(2*e);jx[i]=x;jy[i]=y;jz[i]=z;
   n[i]=(n[i].x*Vector3.Cross(y,z)+n[i].y*Vector3.Cross(z,x)+n[i].z*Vector3.Cross(x,y)).normalized;
  });
  // Mimik an der neuen Form: Ziel jedes Punkts mitverschieben, sonst schlössen Lider und Lippen nicht mehr.
  g.ClearBlendShapes();var dp=new Vector3[p.Length];var dn=new Vector3[p.Length];var dt=new Vector3[p.Length];
  for(int j=0;j<basis.blendShapeCount;j++){
   basis.GetBlendShapeFrameVertices(j,0,dp,dn,dt);
   System.Threading.Tasks.Parallel.For(0,p.Length,i=>{var d=dp[i];float w=d.sqrMagnitude;if(w>1e-6f)dp[i]=Forme(l,p[i]+d,auge)-neu[i];else if(w>1e-12f)dp[i]=jx[i]*d.x+jy[i]*d.y+jz[i]*d.z;});
   g.AddBlendShapeFrame(basis.GetBlendShapeName(j),basis.GetBlendShapeFrameWeight(j,0),dp,dn,null);
  }
  g.vertices=neu;g.normals=n;g.RecalculateBounds();return g;
 }
 // Nach Binde aufrufen, vor einer Tracht, die das Gesicht weiter umbaut.
 internal void Persoenlich(Dorfperson wer){
  if(wer==null||person!=null)return;person=wer;var l=form=Punkte(wer.gestalt);Brauen(l,wer.brauen);float alt=wer.Alter;
  if(l.Count>0){
   if(!eigene.TryGetValue(wer.id,out var k)){
    var uhr=System.Diagnostics.Stopwatch.StartNew();k=new Kopfnetze{netz=new Mesh[meshes.Count]};
    var wo=new List<int>();int punkte=0;for(int i=0;i<meshes.Count;i++){var art=teile[i].stoff[0];if(art=="skin"||art=="lash"||art=="eye"){wo.Add(i);punkte+=teile[i].form.vertexCount;}}
    bool neu=Ablauf.Flag("--koepfe-schreiben");var fertig=neu?null:Kopfdatei.Hole(wer,punkte);string herkunft=fertig!=null?"gelesen":"gerechnet";
    if(fertig!=null)for(int i=0;i<wo.Count;i++)k.netz[wo[i]]=fertig[i];
    else foreach(int i in wo){var art=teile[i].stoff[0];
     // Erst altern, dann formen: So wandern die Falten mit Auge, Nase und Mund an ihren Platz.
     var basis=alt>0&&art!="eye"?Altersform.Altern(teile[i].form,Matrix4x4.identity,alt,false,art=="skin"?1:0):teile[i].form;
     k.netz[i]=Umformen(basis,l,art=="eye",wer.name+" · "+art);if(basis!=teile[i].form)Daten.Entferne(basis);}
    if(neu)Kopfdatei.Schreibe(Ablauf.Kopfordner,wer,punkte,wo.ConvertAll(i=>k.netz[i]).ToArray());
    eigene.Add(wer.id,k);if(Ablauf.Test)Ablauf.Log($"Eigenes Gesicht {wer.name}: {l.Count} Punkte, {herkunft} in {uhr.ElapsedMilliseconds} ms");
   }
   licht?.Vergiss(haut.transform);
   for(int i=0;i<meshes.Count;i++)if(k.netz[i])meshes[i].sharedMesh=k.netz[i];
   licht?.Objekt(haut,new Color(.393f,.184f,.115f),true);
   if(flaum!=null){flaum.Dispose();flaum=new Flaum(0,Mitwandern,wer.gestalt.haar==0?(Color?)null:wer.gestalt.Haarfarbe(default)*.42f);}
  }
  foreach(var m in material){wer.gestalt.Toenen(m,m.GetVector("_Haar"));m.SetFloat("_Rolle",0);} // ohne die dunklen Augenhöhlen der Dochtwache
  if(alt>.7f&&AlteHaut)Teint(AlteHaut);
  haar?.Farbton(wer.gestalt.Haarfarbe(Spielerin.HaarFarbe(0))*Haardunkel);
 }
 List<Punkt> form;
 internal const float Haardunkel=.5f; // die Haarfarben sind für die Auswahl gedacht, im Freien überstrahlen sie sonst
 static Texture2D alteHaut;
 static Texture2D AlteHaut{get{
  if(alteHaut)return alteHaut;string bild=System.IO.Path.Combine(Application.streamingAssetsPath,"Menschen","Alte-Haut.jpg");if(!System.IO.File.Exists(bild))return null;
  alteHaut=new Texture2D(2,2,TextureFormat.RGB24,true,false){name="Alte Haut",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};alteHaut.LoadImage(System.IO.File.ReadAllBytes(bild),true);return alteHaut;}}
 // Brauen und Wimpern folgen Alter und Form ihrer Haut.
 Vector3[] Mitwandern(Vector3[] p){
  var q=new Vector3[p.Length];for(int i=0;i<p.Length;i++)q[i]=Typ(p[i]+kopfgelenk,meer);
  if(person.Alter>0){
   var n=new Vector3[p.Length];for(int i=0;i<n.Length;i++)n[i]=new Vector3(q[i].x*4,0,1).normalized;
   var m=new Mesh{name="Fasern",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=q,normals=n};var a=Altersform.Altern(m,Matrix4x4.identity,person.Alter,false);q=a.vertices;Daten.Entferne(a);Daten.Entferne(m);
  }
  for(int i=0;i<q.Length;i++)q[i]=Forme(form,q[i],false)-kopfgelenk;return q;
 }
 // Das Netz hat in Nulllage hängende Mundwinkel und innen hochgezogene Brauen. Werte aus Leben.Miene (menschen).
 void Ruhegesicht(float schreck){
  float ruhe=1-schreck,froh=person.miene;
  anteil[1]=(.12f+.72f*froh)*ruhe;anteil[12]=(.12f+.66f*froh)*ruhe;anteil[2]=(.05f+.85f*froh)*ruhe;anteil[11]=(.05f+.80f*froh)*ruhe;
  anteil[3]=.12f;anteil[4]=.45f*schreck;anteil[8]=.32f*ruhe;anteil[13]=.55f*ruhe;oss=anteil[7]=.42f*schreck;
 }
 // Größter Abstand zum Gesicht einer anderen Person, in Millimetern, für die Probe.
 internal float Abstand(Gastkopf b){var leer=new List<Punkt>();float x=0;foreach(var p in teile[meshes.IndexOf(haut)].form.vertices)if(p.y>1.61f)x=Max(x,(Forme(form??leer,p,false)-Forme(b.form??leer,p,false)).magnitude);return x*1000;}
}
}
