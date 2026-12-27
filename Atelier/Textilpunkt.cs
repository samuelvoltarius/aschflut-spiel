using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A cut must hit the first visible thread, not an invisible supporting
// triangle behind lace. Only a click pays for this ID and bind-space pass.
public partial class Ablauf {
 const int Unten=2,Innenfaden=3,FreiFaden=4,StrickFaden=9,BandFaden=13,RiemenFaden=29,HaarFaden=71,HautFaden=72,AnzahlFaden=74;
 static readonly int LeseStoff=Shader.PropertyToID("_FindeNaht"),TeilNr=Shader.PropertyToID("_Nahtobjekt");
 static readonly string[] stricknamen={"Strumpf.l","Strumpf.r","Spitzenband.l","Spitzenband.r"};
 bool Textilpunkt(Ray r,out Nahtsuche.Treffer hit,Action<Color[],int,int> tafel=null,bool haut=false){
    hit=default;hit.bahn=-1;
    if(!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat)
       ||!SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat))return false;
    var bild=cam.WorldToViewportPoint(r.GetPoint(1));
    if(tafel==null&&(bild.x<0||bild.x>1||bild.y<0||bild.y>1||bild.z<0))return true;
    var alt=cam.targetTexture;var aktiv=RenderTexture.active;
    int w=Max(320,RoundToInt(u.w*u.s)),h=Max(240,RoundToInt(u.h*u.s));
    int x=Clamp(FloorToInt(bild.x*w),0,w-1),y=Clamp(FloorToInt(bild.y*h),0,h-1);
    var ziel=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear,1);
    int i0=Clamp(x-1,0,w-3),j0=Clamp(y-1,0,h-3);
    var pixel=new Texture2D(tafel==null?3:w,tafel==null?3:h,TextureFormat.RGBAFloat,false,true);
    var vor=new List<(Renderer,MaterialPropertyBlock)>();
    var mat=new Dictionary<Material,Vector3Int>();
    var block=new MaterialPropertyBlock();
    void Teil(Renderer rd,int id){
       if(!rd||!rd.enabled||!rd.gameObject.activeInHierarchy)return;
       var vorher=new MaterialPropertyBlock();rd.GetPropertyBlock(vorher);
       vor.Add((rd,vorher.isEmpty?null:vorher));rd.GetPropertyBlock(block);
       block.SetFloat(TeilNr,id+1);rd.SetPropertyBlock(block);
       foreach(var m in rd.sharedMaterials){
          if(!m||mat.ContainsKey(m)||!m.HasProperty("_Src"))continue;
          mat[m]=new Vector3Int(m.GetInt("_Src"),m.GetInt("_Dst"),m.GetInt("_ZWrite"));
          m.SetInt("_ZWrite",1);m.SetInt("_Src",1);m.SetInt("_Dst",0);
       }
    }
    bool pkt=film.punkte;
    try{
       if(haut){Teil(held.rig.haut,HautFaden);Teil(held.rig.beine,HautFaden+1);}
       Teil(held.typ["Satinbahn.l"],0);Teil(held.typ["Satinbahn.r"],1);
       Teil(held.futter.netz,Unten);Teil(held.futter.mitte.ausgabe,Innenfaden);
       foreach(var bahn in held.gewebe.bahnen)Teil(bahn.ausgabe,FreiFaden+bahn.nr);
       for(int i=0;i<4;i++)if(held.strick.stoff.TryGetValue((SkinnedMeshRenderer)held.typ[stricknamen[i]],out var s))
         Teil(s.ausgabe,StrickFaden+i);
       for(int j=0;j<8;j++){
          var band=held.pflege.baender[j];
          for(int k=0;k<2;k++)Teil(band.enden[k].zeichner,BandFaden+j*2+k);
          if(band.riss2>0)Teil(band.enden[2].zeichner,RiemenFaden+Kerben.Riemen.Length+j);
       }
       for(int j=0;j<Kerben.Riemen.Length;j++)Teil(held.kerben.Netz(Kerben.Riemen[j]),RiemenFaden+j);
       film.punkte=true;
       Shader.SetGlobalFloat(LeseStoff,1);cam.targetTexture=ziel;cam.Render();
       RenderTexture.active=ziel;
       pixel.ReadPixels(tafel==null?new Rect(i0,j0,3,3):new Rect(0,0,w,h),0,0,false);
       if(tafel!=null){tafel(pixel.GetPixels(),w,h);return true;}
       int a=x-i0,b=y-j0;
       var c=pixel.GetPixel(a,b);hit=Fadenergebnis(c);
       if(hit.name!=null&&hit.bahn<0&&hit.bindung!=Vector3.zero){
          Vector3 Delta(int dx,int dy){
             int X=a+dx,Y=b+dy;if((uint)X>2||(uint)Y>2)return default;
             Color n=pixel.GetPixel(X,Y);
             if(Abs(n.r-c.r)>.01)return default;
             var v=new Vector3(n.g-c.g,n.b-c.b,n.a-c.a);
             return v.sqrMagnitude<.000144f?v*(dx+dy):default;
          }
          var normal=Vector3.Cross(Delta(-1,0)+Delta(1,0),Delta(0,-1)+Delta(0,1))*100000;
          hit.normal=normal.normalized;
       }
       if(Test)Log($"Stoffpixel {x} / {y} · {c:F4} · {hit.name??"frei"}");
       return true;
    }finally{
       Shader.SetGlobalFloat(LeseStoff,0);
       RenderTexture.active=aktiv;cam.targetTexture=alt;film.punkte=pkt;
       foreach(var v in vor)v.Item1.SetPropertyBlock(v.Item2);
       foreach(var p in mat){
          p.Key.SetInt("_Src",p.Value.x);p.Key.SetInt("_Dst",p.Value.y);p.Key.SetInt("_ZWrite",p.Value.z);
       }
       RenderTexture.ReleaseTemporary(ziel);Daten.Entferne(pixel);
    }
 }
 Nahtsuche.Treffer Fadenergebnis(Color c){
    int i=RoundToInt(c.r)-33;
    var p=new Nahtsuche.Treffer{bahn=-1};
    if(i<0||i>=AnzahlFaden||Abs(c.r-i-33)>.01f)return p;
    if(i<2)p.name=i==0?"Satinbahn.l":"Satinbahn.r";
    else if(i<FreiFaden)p.name=i==Unten?"Garnitur":"Steg";
    else if(i<StrickFaden){p.bahn=i-FreiFaden;p.name=held.gewebe.bahnen[p.bahn].name;}
    else if(i<BandFaden)p.name=stricknamen[i-StrickFaden];
    else if(i<RiemenFaden)p.name="Band "+(i-BandFaden)/2;
    else if(i<RiemenFaden+Kerben.Riemen.Length)p.name=Kerben.Riemen[i-RiemenFaden];
    else if(i>=RiemenFaden+Kerben.Riemen.Length&&i<RiemenFaden+Kerben.Riemen.Length+8)p.name="Band "+(i-RiemenFaden-Kerben.Riemen.Length);
    else if(i==HaarFaden){p.name="Haare";p.bindung=new Vector3(c.g,1.688f+c.b,-.051f);return p;}
    else if(i>=HautFaden)p.name=i==HautFaden?"Haut":"Bein";
    else return p;
    int mitte=RiemenFaden+Kerben.Riemen.Length;
    bool bandId=i>=BandFaden&&(i<RiemenFaden||(i>=mitte&&i<mitte+8));
    if(bandId||p.bahn>=0){
       p.uv=new Vector2(c.g,c.b);
       if(bandId){
          int nr=i<RiemenFaden?(i-BandFaden)/2:i-mitte;
          int ende=i<RiemenFaden?(i-BandFaden)%2:2;
          p.uv.x=held.pflege.baender[nr].Bandanteil(ende,c.g);
       }
    }else p.bindung=new Vector3(c.g,c.b+1.25f,c.a-.25f);
    return p;
 }
}
}
