using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Schaden {
 // Cut away fully lost triangles from the skinned mesh used for picking
 // and shadows. Only the irregular, sub-triangle edge lives in the shader.
 sealed class Restnetz:IDisposable {
   readonly SkinnedMeshRenderer r;
   Mesh quelle,kopie;
   readonly List<Vector3> pos=new List<Vector3>();
   int[][] index;bool[] innen;readonly List<int> offen=new List<int>();
   int stand=-1;
   public Restnetz(Renderer r){this.r=(SkinnedMeshRenderer)r;}
   void Ausgang(){
      if(kopie&&r.sharedMesh==kopie)return;
      if(kopie)Daten.Entferne(kopie);
      quelle=r.sharedMesh;kopie=UnityEngine.Object.Instantiate(quelle);Figurstufen.Einfach(kopie);
      kopie.name=quelle.name+" · Saum";kopie.MarkDynamic();
      quelle.GetUVs(1,pos);
      index=new int[quelle.subMeshCount][];innen=new bool[pos.Count];
      for(int j=0;j<index.Length;j++)index[j]=quelle.GetTriangles(j);
      r.sharedMesh=kopie;stand=-1;
   }
   public void Grenze(Brandstelle f,int id){
     if(f.Grad>=1||f.Grad<=0){Dispose();return;}
     Ausgang();
     int jetzt=FloorToInt(f.Radius(id)*384);
     if(stand==jetzt)return;
     stand=jetzt;
     float ab=Max(0,jetzt/384f-.0041f);
     for(int i=0;i<pos.Count;i++)innen[i]=(pos[i]-f.ort).sqrMagnitude<ab*ab;
     for(int j=0;j<index.Length;j++){
       var idx=index[j];offen.Clear();
       for(int i=0;i<idx.Length;i+=3){
         int a=idx[i],b=idx[i+1],c=idx[i+2];
         if(innen[a]&&innen[b]&&innen[c])continue;
         offen.Add(a);offen.Add(b);offen.Add(c);
       }
       kopie.SetTriangles(offen,j,false);
     }
   }
   public void Dispose(){
     if(!kopie)return;
     if(r&&r.sharedMesh==kopie)r.sharedMesh=quelle;
     Daten.Entferne(kopie);kopie=null;stand=-1;
   }
 }
 readonly Renderer[] seide=new Renderer[2];
 readonly Restnetz[] rest=new Restnetz[2];
 readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
 readonly Vector4[] rand=new Vector4[4];
 static readonly int Brand=Shader.PropertyToID("_Brandspur"),Status=Shader.PropertyToID("_Brandstatus");
 static readonly int[] Netzrand={Shader.PropertyToID("_FunkeL"),Shader.PropertyToID("_FunkeR"),Shader.PropertyToID("_FunkeV"),Shader.PropertyToID("_FunkeH")};
 partial void Anlegen(){
   for(int s=0;s<2;s++){
      seide[s]=h.typ[s==0?"Satinbahn.l":"Satinbahn.r"];rest[s]=new Restnetz(seide[s]);
   }
 }
 void Setze(Renderer r,int i,int modus){
    ref Brandstelle f=ref teile[i];
    r.GetPropertyBlock(block);
    if(f.art==0){
      if(!block.isEmpty){block.SetVector(Brand,Vector4.zero);block.SetVector(Status,Vector4.zero);r.SetPropertyBlock(block);}
      return;
    }
    block.SetVector(Brand,modus==2?new Vector4(f.uv.x,f.uv.y,0,f.Radius(i)):f.Kontakt(i));
    block.SetVector(Status,new Vector4(modus,f.glut,f.Grad,f.art));r.SetPropertyBlock(block);
 }
 partial void Zeichnen(){
   var m=h.stoff["nachtaster"];
   for(int i=0;i<4;i++){
      // Radius nach dem echten Slot (2..5), sonst bekommt das untere Dessous den Radius des oberen.
      var f=teile[2+i];rand[i]=f.Kontakt(2+i);
      if(f.Grad>=1)rand[i].w=3;
      m.SetVector(Netzrand[i],rand[i]);
      if(i>=2)h.stoff["zwickel"].SetVector(Netzrand[i],rand[i]);
   }
   for(int s=0;s<2;s++){
      ref var f=ref teile[s];
      rest[s].Grenze(f,s);
      seide[s].enabled=h.lagen[0]&&f.Grad<1;
      Setze(seide[s],s,1);
   }
   foreach(var pair in h.strick.stoff){
      if(pair.Key.name.Contains("Halter"))continue;
      int i=pair.Key.name.EndsWith(".l")?6:7;
      var r=pair.Value.ausgabe;r.enabled=pair.Key.enabled&&teile[i].Grad<1;
      Setze(r,i,1);
   }
   BesatzZeichnen();
   foreach(var bahn in h.gewebe.bahnen)Setze(bahn.ausgabe,10+bahn.nr,2);
 }
 partial void Schluss(){foreach(var r in rest)r.Dispose();}
}
}
