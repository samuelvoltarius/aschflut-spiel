using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// The FBX head keeps its expressions and material channels independently.
public sealed partial class Gastkopf:IDisposable {
 sealed class Teil{
    public Mesh form;
    public string[] stoff;
    public int[] kanaele;
 }
 static readonly Teil[][] quelle=new Teil[2][];
 readonly List<SkinnedMeshRenderer> meshes=new List<SkinnedMeshRenderer>();
 readonly List<Material> material=new List<Material>();
 readonly Teil[] teile;
 readonly List<Transform> kieferanker=new List<Transform>();
 public readonly Transform hals;
 public readonly Hofstaat hof;
 public readonly Hautbild hautbild=new Hautbild();
 public readonly Wetter wetter=new Wetter();
 public readonly Klima klima=new Klima();
 public Frisur haar;
 public Flaum flaum;
 public bool atelier;
 public float klimaTempo=1;
 public int stoffTest;
 public readonly bool meer;
 public Vector3 Blickpunkt=>hals.TransformPoint(new Vector3(0,1.695f,.059f));
 public float Faktor=>hals.TransformVector(Vector3.up).magnitude;
 public SkinnedMeshRenderer haut;
 public float schluss,oss;readonly Lidschlag lider=new Lidschlag();
 public int Formen=>haut.sharedMesh.blendShapeCount;
 Spiegel licht;
 internal Spiegel Gastlicht=>licht;
 readonly float[] anteil=new float[64];
 static Vector3 Typ(Vector3 p,bool sea){
    float a=Abs(p.x);
    float Maske(float x,float y,float w,float h){
       float u=(a-x)/w,v=(p.y-y)/h;return Exp(-u*u-v*v);
    }
    float gesicht=SmoothStep(0,1,InverseLerp(.039f,.108f,p.z));
    float cheek=Maske(.046f,1.681f,.020f,.020f),jaw=Maske(.05f,1.632f,.026f,.031f);
    float chin=Maske(0,1.619f,.025f,.019f);
    float nose=Maske(0,1.681f,.014f,.017f);
    float brow=Maske(.021f,1.73f,.025f,.012f);
    float lip=Maske(0,1.648f,.026f,.010f);
    float h=sea?-1:1;
    p.x+=Sign(p.x)*gesicht*(h*(.0038f*jaw+.0011f*cheek)+.0017f*lip*a/.023f);
    p.y+=gesicht*(h*(.0017f*chin-.0018f*brow-.0014f*nose-.0011f*lip)-.0018f*cheek);
    p.z+=gesicht*(h*(.0028f*brow+.0022f*nose+.0024f*chin)-.0011f*lip+.0019f*cheek);
    return p;
 }
 static Teil[] Bau(bool sea){
    var src=Resources.Load<GameObject>("Besetzung/Seraphine");
    var liste=new List<Teil>();
    var m=Mass.Lade(0);
    foreach(var r in src.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
      var basis=r.sharedMesh;
      bool haut=basis.blendShapeCount==m.skin.Length;
      string key=r.sharedMaterial.name;
      bool wimper=key=="lash";
      if(!haut&&!wimper&&key!="eye"&&key!="enamel"&&key!="tongue"&&key!="mandible")continue;
      Spielerin.Koordinaten(r,haut,0,false);
      var uv=basis.uv;
      var xyz=basis.vertices;
      Matrix4x4 mat=r.transform.localToWorldMatrix,nmat=mat.inverse.transpose;
      var feld=new List<Vector3>();basis.GetUVs(1,feld);
      var ao=basis.uv3;var oral=basis.uv4;
      var normal=basis.normals;
      var idx=new int[xyz.Length];Array.Fill(idx,-1);
      var ids=new List<int>();
      for(int i=0;i<xyz.Length;i++){
         var p=mat.MultiplyPoint3x4(xyz[i]);
         if(p.y<1.547f||Abs(p.x)>.118f)continue;
         idx[i]=ids.Count;ids.Add(i);
         xyz[i]=p;normal[i]=nmat.MultiplyVector(normal[i]).normalized;
      }
      var tr=new List<int[]>();var names=new List<string>();
      for(int u=0;u<basis.subMeshCount;u++){
         var auswahl=new List<int>();var q=basis.GetTriangles(u);
         for(int j=0;j<q.Length;j+=3){
           int a=idx[q[j]],b=idx[q[j+1]],c=idx[q[j+2]];
           if(a<0||b<0||c<0)continue;
           auswahl.Add(a);auswahl.Add(b);auswahl.Add(c);
         }
         if(auswahl.Count>0){tr.Add(auswahl.ToArray());names.Add(r.sharedMaterials[u].name);}
      }
      if(tr.Count==0)continue;
      T[] Hole<T>(IList<T> a){
         var z=new T[ids.Count];if(a.Count==0)return z;
         for(int j=0;j<z.Length;j++)z[j]=a[ids[j]];
         return z;
      }
      var g=new Mesh{name=(sea?"Nerissa":"Vesper")+" · "+key,
         indexFormat=ids.Count<65535?IndexFormat.UInt16:IndexFormat.UInt32};
      var v=Hole(xyz);var n=Hole(normal);
      var start=Array.ConvertAll(v,p=>new Vector3(-p.x,p.y,p.z));
      var startN=Array.ConvertAll(n,p=>new Vector3(-p.x,p.y,p.z));
      for(int j=0;j<v.Length;j++)v[j]=Typ(v[j],sea);
      g.vertices=v;g.normals=n;g.SetUVs(4,start);g.SetUVs(5,startN);g.uv=Hole(uv);g.SetUVs(1,Hole(feld));
      g.uv3=Hole(ao);g.uv4=Hole(oral);
      g.bindposes=new[]{Matrix4x4.identity};
      var gewicht=new BoneWeight[v.Length];for(int j=0;j<v.Length;j++)gewicht[j].weight0=1;
      g.boneWeights=gewicht;g.subMeshCount=tr.Count;
      for(int j=0;j<tr.Count;j++)g.SetTriangles(tr[j],j,false);
      var kan=new List<int>();var dp=new Vector3[xyz.Length];var dn=new Vector3[xyz.Length];
      for(int j=0;j<basis.blendShapeCount;j++){
         int k=haut?m.skin[j]:j==0?0:6;
         if (k>19)continue;
         basis.GetBlendShapeFrameVertices(j,0,dp,dn,null);
         var pos=Hole(dp);var nr=Hole(dn);
         for(int l=0;l<v.Length;l++){
            pos[l]=mat.MultiplyVector(pos[l]);nr[l]=nmat.MultiplyVector(nr[l]);
         }
         g.AddBlendShapeFrame(basis.GetBlendShapeName(j),100,pos,nr,null);
         if(key!="tongue")kan.Add(k);
      }
      g.RecalculateBounds();
      liste.Add(new Teil{form=g,stoff=names.ToArray(),kanaele=kan.ToArray()});
    }
    return liste.ToArray();
 }
 public Gastkopf(Gestalt figur,bool sea){
   meer=sea;
   hals=Daten.Gruppe(sea?"Nerissa · Maske":"Vesper · Gesicht",figur.ort).transform;
   hof=new Hofstaat(figur.ort,hals,meer);
   teile=quelle[sea?1:0]??=Bau(sea);
   foreach(var teil in teile){
      var go=Daten.Gruppe(teil.form.name,hals);
      var r=go.AddComponent<SkinnedMeshRenderer>();
      var slot=teil.stoff[0];
      var dreh=slot=="tongue"||slot=="mandible"?Daten.Gruppe(slot+" · Kiefer",hals).transform:hals;
      r.sharedMesh=teil.form;r.rootBone=hals;r.bones=new[]{dreh};
      if(slot=="tongue")zunge=r;
      r.updateWhenOffscreen=true;r.shadowCastingMode=teil.stoff[0]=="skin"?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
      r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
      r.sharedMaterials=Array.ConvertAll(teil.stoff,Stoff);
      meshes.Add(r);kieferanker.Add(dreh);
      if(teil.stoff[0]=="skin")haut=r;
   }
   if(!haut||Formen<12||!material.Exists(o=>o.name=="eye"))throw new System.IO.InvalidDataException("Gesichtsübernahme "+hals.name);
   zahnlicht=new Zahnlicht(haut.sharedMesh,teile[meshes.IndexOf(haut)].kanaele,Matrix4x4.identity);
   if(Ablauf.Test)Ablauf.Log($"Mimik · {hals.name} · {haut.sharedMesh.vertexCount} / {Formen} Formen · "+string.Join(" ",material.Select(o=>o.name)));
 }
 Material Stoff(string name){
   var m=new Material(Daten.Effekt("Figur")){name=name};
   m.SetInt("_Art",Spielerin.Art(name));m.SetInt("_Id",0);
   m.SetFloat("_Rolle",meer?2:1);
   m.SetTexture("_Teint",Resources.Load<Texture2D>("Art/seraphine"));
   m.SetVector("_Haar",new Vector4(.019f,.007f,.004f,0));
   material.Add(m);return m;
 }
 public void Binde(Spiegel spiegel,bool studio){
    atelier=studio;licht=spiegel;hof.Binde(spiegel,studio);
    if(spiegel.Kamera){
       flaum=new Flaum(0);
       haar=new Frisur(null,0,spiegel.Kamera,this);spiegel.Fasern(haar,true);
    }
    foreach(var m in material){
       m.SetTexture("_FilmWasser",klima.film);m.SetTexture("_Quelle",klima.quelle);
    }
    hof.mat.SetTexture("_FilmWasser",klima.film);hof.mat.SetTexture("_Quelle",klima.quelle);
    foreach(var m in material)m.SetFloat("_Rahmen",studio?1:0);
    if(!studio)foreach(var r in meshes)r.gameObject.layer=28;
    spiegel.Objekt(haut,meer?new Color(.14f,.326f,.38f):new Color(.393f,.184f,.115f),true);
 }
 readonly Zahnlicht zahnlicht;
 public bool ray;
 internal Laut rede;
 internal SkinnedMeshRenderer zunge;
 internal void Sprechen(Laut wert){
   bool ende=rede.Sprache&&!wert.Sprache;
   rede=wert;
   if(ende){anteil[7]=.046f;for(int j=9;j<=17;j++)anteil[j]=0;oss=anteil[7];}
   if(rede.Sprache||ende)Gesicht();
 }
 void Gesicht(){
    if(hof.r.leben==null||rede.Sprache)rede.Lippen(anteil,1,false);oss=anteil[7];
    zahnlicht.Stelle(anteil);
    foreach(var m in material)if(m.name=="enamel"||m.name=="mandible")zahnlicht.Setze(m);
    var kiefer=Quaternion.AngleAxis(oss*.114f*Rad2Deg,Vector3.right);
    var a=Vector3.up*1.692f+.016f*Vector3.forward;
    for(int j=0;j<teile.Length;j++){
       var channels=teile[j].kanaele;var r=meshes[j];var m=teile[j].stoff[0];
       for(int i=0;i<channels.Length;i++)r.SetBlendShapeWeight(i,100*anteil[channels[i]]);
       if(m=="tongue"||m=="mandible"){
          // The guest version has a single bone. Rotate in mesh space
          // around the same hinge as the original lower row.
          kieferanker[j].SetLocalPositionAndRotation(a-kiefer*a,kiefer);
          if(m=="tongue")Mundraum.Stellen(r,rede,oss);
       }
    }
 }
 // Eigene, gealterte Kopie der Haut und Wimpern. Die Bindelage ist die Kopfpose selbst.
 internal void Altern(float a,System.Collections.Generic.List<UnityEngine.Object> merken){
  for(int i=0;i<meshes.Count;i++){var n=teile[i].stoff[0];if(n!="skin"&&n!="lash")continue;var m=Altersform.Altern(meshes[i].sharedMesh,Matrix4x4.identity,a,false,n=="skin"?3:0);meshes[i].sharedMesh=m;merken.Add(m);}
 }
 internal void Teint(Texture2D bild){foreach(var m in material)m.SetTexture("_Teint",bild);}
 // Nur die besetzte Instanz kann eine eigene Haltung vor Haar, Blick und Wetter setzen.
 internal Action<string,float,float> Berufspose;
 public void Spiele(string verb,float t,float dt){
    long u=Figurzeit.Los();if(Berufspose!=null)Berufspose(verb,t,dt);
    else hof.Pose(verb,t,dt);
    u=Figurzeit.Bis("C Skelett und Haltung",u);
    if(dt>0&&dt<.23f){
       klima.Schritt(dt*klimaTempo,wetter,verb=="action"?.66f:verb=="move"?.394f:verb=="signal"?.16f:.021f,DeltaAngle(180,hof.figur.eulerAngles.y));
    }
    u=Figurzeit.Bis("C Naesse und Waerme",u);
    hautbild.Tick(dt,klimaTempo,klima,wetter);
    u=Figurzeit.Bis("C Haut",u);haar?.Tick(dt);u=Figurzeit.Bis("C Haar",u);
    bool rtx=licht!=null&&licht.aktiv;
    if(rtx!=ray){
        ray=rtx;hof.Ray(ray);
        foreach(var m in material)if(ray)m.EnableKeyword("ASCH_DXR");else m.DisableKeyword("ASCH_DXR");
    }
    float v=Repeat(t,4.56f);
    float schreckt=verb=="react"?1:0;lider.Tick(dt,schreckt,verb=="action"?1:0);
    float a=verb=="action"||verb=="signal"||verb=="greet"?SmoothStep(0,1,InverseLerp(.04f,.6f,v))*(1-SmoothStep(0,1,InverseLerp(2.92f,3.8f,v))):0;
    float w=verb=="react"?SmoothStep(0,1,InverseLerp(.6f,.06f,t)):0;
    float tief=Clamp01(-lider.Y/16);float augL=Lerp(.166f+.2f*tief,1,lider.Links),augR=Lerp(.135f+.2f*tief,1,lider.Rechts);
    schluss=augL;
    anteil[0]=augL;anteil[6]=augR;
    anteil[1]=.055f+.09f*a;anteil[2]=.091f+.064f*Sin(t*2.7f);
    anteil[3]=Sin(t*2.7f)*.09f;anteil[4]=-.12f-.19f*w;
    anteil[8]=.211f+.18f*w;
    oss=anteil[7]=.046f+.017f*Sin(t*1.61f)+a*(meer?.351f:.126f)*(.77f+.23f*Sin(t*17.84f));
    if(person!=null)Ruhegesicht(w);
    var leben=hof.r.leben;if(leben!=null){leben.stimme=rede.Sprache;leben.Miene(anteil,1);schluss=anteil[0];augL=anteil[0];augR=anteil[6];oss=anteil[7];}
    Array.Copy(anteil,hof.r.formen,20);
    Gesicht();
    u=Figurzeit.Bis("C Gesicht",u);var q=Matrix4x4.Scale(new Vector3(-1,1,1))*Matrix4x4.Rotate(Quaternion.Inverse(hals.rotation));
    // The eye shader uses a displacement in the corneal plane, in metres.
    var gaze=new Vector4(lider.X*.0002f,-.00045f+lider.Y*.0002f,augL,augR);
    if(leben!=null){gaze.x=Clamp(leben.BlickX*.0002f,-.0036f,.0036f);gaze.y=Clamp(leben.BlickY*.0002f,-.0021f,.0021f);}
    if(Ablauf.Test&&Mathf.Abs(gaze.x)+Mathf.Abs(gaze.y)>.0058f)throw new System.IO.InvalidDataException("Blick außerhalb der Lider");
    var zustand=new Vector4(klima.last*.01f,klima.rate,klima.haar,wetter.regen);
    var test=new Vector4(wetter.dicke,wetter.spannung,wetter.dichte,stoffTest);
    hof.mat.SetVector("_Klima",zustand);hof.mat.SetVector("_Schnitt",test);
    foreach(var m in material){
       if(m.name=="skin")hautbild.Binden(m);
       m.SetVector("_Klima",zustand);m.SetVector("_Schnitt",test);
       m.SetVector("_Blick",gaze);m.SetFloat("_Puls",t);
       if(m.name=="eye")m.SetMatrix("_Kopf",q);
    } Figurzeit.Bis("C Stoffwerte",u);
 }
 public void Dispose(){
   if(haar!=null){licht?.Fasern(haar,false);haar.Dispose();}
   flaum?.Dispose();klima.Dispose();hof.Dispose();foreach(var m in material)Daten.Entferne(m);}
}
}
