using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Aufeinanderliegende Lagen am Becken sind getrennt gewichtet. In tiefen Hüftbeugen
// (Absprung, Landung, Ausfallschritt) drehte das Band deshalb durch seine Unterlage.
// Wo eine Lage in Schneiderpose anliegt, übernimmt sie hier die Gewichte der anderen;
// mit wachsendem Abstand bleibt die eigene Bindung. Schnitt und Ruhelage ändern sich nicht.
static class Sitznaht {
 const float Fest=.010f,Los=.028f,Zelle=.028f;
 static readonly (string lage,string unterlage)[] paare={("Taillenband","Innenfutter"),("Hüftgurt","Gürtel")};
 static readonly Dictionary<Mesh,int[]> fertig=new Dictionary<Mesh,int[]>();
 public static void Verbinden(Dictionary<string,Renderer> typ){
    foreach(var (lage,unterlage) in paare){
      if(!typ.TryGetValue(unterlage,out var u)||!(u is SkinnedMeshRenderer unten))continue;
      foreach(var seite in new[]{".l",".r"})
        if(typ.TryGetValue(lage+seite,out var o)&&o is SkinnedMeshRenderer oben)Naht(oben,unten);
    }
 }
 static void Naht(SkinnedMeshRenderer oben,SkinnedMeshRenderer unten){
    var m=oben.sharedMesh;var q=unten.sharedMesh;var fremd=unten.bones;
    // Neue Knochen je Figur anhängen, das Netz selbst nur einmal bearbeiten.
    bool neu=!fertig.TryGetValue(m,out var dazu);
    var knochen=new List<Transform>(oben.bones);
    if(neu){
      var bind=new List<Matrix4x4>(m.bindposes);var qb=q.bindposes;
      var weg=unten.transform.worldToLocalMatrix*oben.transform.localToWorldMatrix;
      var nr=new int[fremd.Length];var liste=new List<int>();
      for(int i=0;i<fremd.Length;i++){
        nr[i]=knochen.IndexOf(fremd[i]);
        if(nr[i]<0){nr[i]=knochen.Count;knochen.Add(fremd[i]);bind.Add(qb[i]*weg);liste.Add(i);}
      }
      dazu=liste.ToArray();
      int zahl=Gewichte(m,q,nr);
      m.bindposes=bind.ToArray();fertig.Add(m,dazu);
      if(Ablauf.Test)Ablauf.Log($"Sitznaht {oben.name} auf {unten.name}: {zahl}/{m.vertexCount} Punkte, {dazu.Length} Knochen dazu");
    }else foreach(int i in dazu)knochen.Add(fremd[i]);
    if(dazu.Length>0)oben.bones=knochen.ToArray();
 }
 static int Gewichte(Mesh m,Mesh q,int[] nr){
    var p=new List<Vector3>();var s=new List<Vector3>();m.GetUVs(1,p);q.GetUVs(1,s);
    if(p.Count!=m.vertexCount||s.Count!=q.vertexCount)return 0;
    var eigen=m.boneWeights;var andere=q.boneWeights;
    var feld=new Dictionary<Vector3Int,List<int>>();
    for(int i=0;i<s.Count;i++){
      var k=Vector3Int.FloorToInt(s[i]/Zelle);
      if(!feld.TryGetValue(k,out var l))feld.Add(k,l=new List<int>());l.Add(i);
    }
    var summe=new Dictionary<int,float>();int zahl=0;
    for(int i=0;i<p.Count;i++){
      float nah=Los*Los;var mitte=Vector3Int.FloorToInt(p[i]/Zelle);
      void Umkreis(Action<int,float> tu){
        for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)
          if(feld.TryGetValue(mitte+new Vector3Int(x,y,z),out var l))foreach(int k in l)tu(k,(s[k]-p[i]).sqrMagnitude);
      }
      Umkreis((k,d)=>nah=Min(nah,d));
      float an=1-SmoothStep(0,1,InverseLerp(Fest,Los,Sqrt(nah)));if(an<=0)continue;
      // Mittel über die nächsten Punkte, damit keine Kante im Gewichtsfeld entsteht.
      summe.Clear();float alles=0,weite=1/(2*.006f*.006f);
      void Dazu(int b,float w){if(w>0){summe.TryGetValue(b,out float a);summe[b]=a+w;}}
      Umkreis((k,d)=>{
        float g=Exp(-(d-nah)*weite);if(g<.01f)return;alles+=g;var w=andere[k];
        Dazu(nr[w.boneIndex0],w.weight0*g);Dazu(nr[w.boneIndex1],w.weight1*g);Dazu(nr[w.boneIndex2],w.weight2*g);Dazu(nr[w.boneIndex3],w.weight3*g);
      });
      if(alles<=0)continue;
      foreach(int b in new List<int>(summe.Keys))summe[b]*=an/alles;
      var e=eigen[i];float r=1-an;
      Dazu(e.boneIndex0,e.weight0*r);Dazu(e.boneIndex1,e.weight1*r);Dazu(e.boneIndex2,e.weight2*r);Dazu(e.boneIndex3,e.weight3*r);
      var o=new List<KeyValuePair<int,float>>(summe);o.Sort((a,b)=>b.Value.CompareTo(a.Value));
      float t=0;for(int j=0;j<Min(4,o.Count);j++)t+=o[j].Value;
      if(t<=0)continue;
      var n=new BoneWeight{boneIndex0=o[0].Key,weight0=o[0].Value/t};
      if(o.Count>1){n.boneIndex1=o[1].Key;n.weight1=o[1].Value/t;}
      if(o.Count>2){n.boneIndex2=o[2].Key;n.weight2=o[2].Value/t;}
      if(o.Count>3){n.boneIndex3=o[3].Key;n.weight3=o[3].Value/t;}
      eigen[i]=n;zahl++;
    }
    m.boneWeights=eigen;return zahl;
 }
}
}
