using UnityEngine;
using UnityEngine.Rendering;
using System;
namespace Aschflut {
// The portico is full geometry. A separate colour target permits an optical
// blur without blurring hair silhouettes, transparent veils or UI text.
public sealed class Saal:IDisposable {
 public readonly Raum raum;
 public readonly Gestalt bogen;
 public readonly Spiegel spiegel;
 readonly GameObject gruppe;
 readonly Camera auge,hinten;
 readonly RenderTexture stage;
 readonly Material plan,glass;
 readonly MeshRenderer boden;
 readonly Material stein;
 public readonly Bodenlicht kontakt;
 readonly int maske;
 readonly CommandBuffer vor;
 int zuletzt;
 public Saal(Camera camera,bool rt){
   auge=camera;gruppe=Daten.Gruppe("Atelier · Spiegelsaal");
   raum=new Raum("Salon");bogen=raum.Setze(gruppe.transform);
   foreach(var m in raum.stoff)m.SetFloat("_Halle",1);
   foreach(var g in bogen.knoten)g.gameObject.layer=26;
   maske=auge.cullingMask;auge.cullingMask&=~(1<<26);
   stage=new RenderTexture(1120,700,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
   stage.useMipMap=true;stage.autoGenerateMips=true;stage.filterMode=FilterMode.Trilinear;stage.wrapMode=TextureWrapMode.Clamp;stage.Create();
   hinten=Daten.Gruppe("Galerie · Unschärfe",gruppe.transform).AddComponent<Camera>();hinten.enabled=false;
   hinten.cullingMask=1<<26;hinten.nearClipPlane=.04f;hinten.farClipPlane=33;
   hinten.allowHDR=true;hinten.allowMSAA=false;hinten.renderingPath=RenderingPath.Forward;
   hinten.clearFlags=CameraClearFlags.SolidColor;hinten.backgroundColor=new Color(.065f,.05f,.04f);
   hinten.targetTexture=stage;
   plan=new Material(Daten.Effekt("Hintergrund"));plan.SetTexture("_MainTex",stage);
   vor=new CommandBuffer{name="Spiegelsaal · Unschärfekreis"};
   vor.Blit(stage,BuiltinRenderTextureType.CameraTarget,plan,0);
   auge.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,vor);
   var f=GameObject.CreatePrimitive(PrimitiveType.Cylinder);f.name="Obsidiansockel";
   f.transform.SetParent(gruppe.transform,false);
   f.transform.localScale=new Vector3(9.58f,.068f,9.58f);
   f.transform.localPosition=Vector3.down*.168f;
   Daten.Entferne(f.GetComponent<Collider>());
   boden=f.GetComponent<MeshRenderer>();stein=new Material(raum.stoff[0]);boden.sharedMaterial=stein;
   stein.SetFloat("_Halle",2);
   stein.SetVector("_Dye",new Vector4(.054f,.046f,.052f,1));
   stein.SetVector("_Cloth",new Vector4(6,6,0,0));stein.SetVector("_Param",new Vector4(.272f,.468f,4,.136f));
   kontakt=new Bodenlicht(auge,stein);
   spiegel=new Spiegel(bogen,rt,auge);
   Camera.onPreCull+=Hintergrund;
 }
 public void Tick(float fuss,Spielerin held=null,Gestalt gast=null){
   kontakt.Tick(fuss,held,gast);
   var p=boden.transform.localPosition;p.y=fuss-.068f;boden.transform.localPosition=p;
   if(spiegel.aktiv)stein.EnableKeyword("ASCH_DXR");else stein.DisableKeyword("ASCH_DXR");
 }
 void Hintergrund(Camera cam){
   if(cam!=auge||!gruppe.activeInHierarchy)return;
   var pos=cam.transform.position;
   hinten.transform.SetPositionAndRotation(pos,cam.transform.rotation*Quaternion.Euler(-5.67f,-.163f,0));
   hinten.fieldOfView=cam.fieldOfView+3.46f;hinten.aspect=cam.aspect;
   plan.SetFloat("_Kreis",Mathf.Clamp(4.24f-pos.magnitude*.21f,1.56f,4.0f));
   var nodes=raum.satz.objects;
   foreach(int i in bogen.teile){
    if(nodes[i].kind!=5)continue;
    var o=bogen.knoten[i];
    bool shown=pos.magnitude<4.2f||Vector3.Dot(pos.normalized,o.position.normalized)<.22f;
    if(o.gameObject.activeSelf!=shown)o.gameObject.SetActive(shown);
   }
   hinten.Render();
 }
 public void Dispose(){
  Camera.onPreCull-=Hintergrund;kontakt.Dispose();
  if(auge){auge.cullingMask=maske;auge.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque,vor);}
  vor.Release();if(hinten)hinten.targetTexture=null;stage.Release();Daten.Entferne(stage);Daten.Entferne(plan);
  Daten.Entferne(stein);spiegel.Dispose();if(gruppe)gruppe.SetActive(false);bogen.Dispose();raum.Dispose();Daten.Entferne(gruppe);
 }
}
}
