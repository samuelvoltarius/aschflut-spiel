using UnityEngine;
using UnityEngine.Rendering;
using System;
namespace Aschflut {
// A camera-independent map of the lowest visible surfaces. The four channels
// have different falloff lengths, giving soft occlusion away from the floor.
public sealed class Bodenlicht:IDisposable {
 readonly Camera kamera;
 readonly Material mat,boden;
 readonly CommandBuffer proj;
 public readonly RenderTexture abstand;
 public bool sichtbar=true;
 public Bodenlicht(Camera cam,Material b){
   kamera=cam;boden=b;
   mat=new Material(Daten.Effekt("Abdruck"));
   abstand=new RenderTexture(768,768,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){
     name="Bodennähe",useMipMap=true,autoGenerateMips=false,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
   abstand.Create();boden.SetTexture("_Abdruck",abstand);
   proj=new CommandBuffer{name="Körperschatten · vier Entfernungen"};
   cam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,proj);
 }
 public void Tick(float fuss,Spielerin h,Gestalt gast){
    proj.Clear();
    bool an=Messstufen.An("bodenlicht")&&sichtbar&&(h!=null||gast!=null);
    boden.SetFloat("_Auflage",an?1:0);
    if(!an)return;
    mat.SetFloat("_Niveau",fuss);
    proj.SetRenderTarget(abstand);
    proj.ClearRenderTarget(false,true,Color.clear);
    void Teil(Renderer r,int n=1){
       if(!r||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy)return;
       for(int i=0;i<n;i++)proj.DrawRenderer(r,mat,i,0);
    }
    if(h!=null){
       Teil(h.rig.haut);Teil(h.rig.beine);
       Teil(h.typ["Sandale.l"]);Teil(h.typ["Sandale.r"]);
       if(h.gewebe!=null)foreach(var b in h.gewebe.bahnen)if(b.aktiv)Teil(b.ausgabe);
    }else if(gast.netze!=null){
       foreach(var r in gast.netze)if(r&&r.bounds.min.y<fuss+.49f)Teil(r);
    }
    proj.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
    proj.GenerateMips(abstand);
 }
 public void Dispose(){
    if(kamera)kamera.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque,proj);
    proj.Release();abstand.Release();Daten.Entferne(abstand);Daten.Entferne(mat);
 }
}
}
