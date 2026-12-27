using UnityEngine;
namespace Aschflut {
// The bloom pyramid stays in HDR until the final film curve. UI is painted
// afterwards, so lettering never contributes to the glare.
[RequireComponent(typeof(Camera))]
public sealed class Film:MonoBehaviour {
 Material mat;
 Camera auge;
 public bool atelier,punkte,vordergrund;
 bool Vorne=>!atelier&&!punkte&&(vordergrund||iris>.0001f);
 [System.NonSerialized]public Druck druck;
 public float belichtung=1,ebene,iris;
 public bool tiefen=true,glanz=true;
 public int stufen;
 public void Awake(){
  auge=GetComponent<Camera>();
  auge.depthTextureMode|=DepthTextureMode.Depth;
  mat=new Material(Daten.Effekt("Film")){name="Gegenlicht"};
  vorhang=new UnityEngine.Rendering.CommandBuffer{name="Linsenunschärfe vor Haar und Schleiern"};
  auge.AddCommandBuffer(UnityEngine.Rendering.CameraEvent.BeforeForwardAlpha,vorhang);
 }
 static RenderTexture Stufe(int x,int y){
  var rt=RenderTexture.GetTemporary(Mathf.Max(2,x),Mathf.Max(2,y),0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
  rt.filterMode=FilterMode.Bilinear;rt.wrapMode=TextureWrapMode.Clamp;return rt;
 }
 bool bufferLog;
 public int ausgaben;
 UnityEngine.Rendering.CommandBuffer vorhang;
 readonly int kopie=Shader.PropertyToID("_FokusKopie");
 void OnPreCull(){
    vorhang.Clear();
    if(!Vorne)return;
    var ziel=UnityEngine.Rendering.BuiltinRenderTextureType.CameraTarget;
    mat.SetVector("_Film",new Vector4(0,belichtung,ebene,iris));mat.SetFloat("_DepthWeight",tiefen?1:0);
    vorhang.GetTemporaryRT(kopie,-1,-1,0,FilterMode.Bilinear,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear,1);
    vorhang.Blit(ziel,kopie,mat,4);
    if(iris>.001f)vorhang.Blit(kopie,ziel,mat,5);
    else vorhang.Blit(kopie,ziel);
    vorhang.ReleaseTemporaryRT(kopie);
 }

 // Lichtbahnen nur, wenn Sonne oder Mond vor der Kamera stehen; gehören zum Schalter „Leuchteffekte“.
 RenderTexture Lichtbahnen(RenderTexture src,int w,int h){
  if(Shader.GetGlobalFloat("_Bruch")<.5f||auge.clearFlags!=CameraClearFlags.Skybox)return null;
  Vector4 r=Shader.GetGlobalVector("_HimmelRichtung"),farbe=Shader.GetGlobalVector("_HimmelSchein");
  float vor=Vector3.Dot(auge.transform.forward,r);
  float staerke=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.8f,vor))*(1-Shader.GetGlobalFloat("_Gewitter"));
  if(staerke<.01f)return null;
  var ort=auge.WorldToViewportPoint(auge.transform.position+(Vector3)r*200);
  mat.SetVector("_Strahl",new Vector4(ort.x,ort.y,staerke*.85f,w/(float)h));mat.SetVector("_StrahlFarbe",farbe);
  var grob=Stufe(w/4,h/4);Graphics.Blit(src,grob,mat,6);
  var weich=Stufe(w/4,h/4);Graphics.Blit(grob,weich,mat,1);RenderTexture.ReleaseTemporary(grob);
  return weich;
 }
 void OnRenderImage(RenderTexture src,RenderTexture dst){
   ausgaben++;
  if(!mat||punkte){Graphics.Blit(src,dst);return;}
  int w=src.width,h=src.height;
  mat.SetFloat("_Vorab",Vorne?1:0);
  mat.SetVector("_Film",new Vector4(atelier?1:0,belichtung,ebene,iris));
  mat.SetFloat("_DepthWeight",tiefen?1:0);
  RenderTexture a=null,b=null,c=null,d=null,e=null,halb=null,bahn=null;
  stufen=0;
  try{
   if(atelier){
    if(Ablauf.Test&&!bufferLog){bufferLog=true;Ablauf.Log($"Porträtpuffer {src.format}");}
    mat.SetVector("_Objektiv",new Vector4(2*Mathf.Tan(auge.fieldOfView*Mathf.Deg2Rad*.5f)/h,0,0,0));
    halb=Stufe(w,h);Graphics.Blit(src,halb,mat,3);mat.SetTexture("_Horizontal",halb);
   }
   if(glanz){
   a=Stufe(w/2,h/2);b=Stufe(w/4,h/4);c=Stufe(w/8,h/8);d=Stufe(w/16,h/16);e=Stufe(w/32,h/32);
   stufen=5;
   Graphics.Blit(src,a,mat,0);
   Graphics.Blit(a,b,mat,1);Graphics.Blit(b,c,mat,1);
   Graphics.Blit(c,d,mat,1);Graphics.Blit(d,e,mat,1);
   mat.SetTexture("_Halo",b);mat.SetTexture("_Glare",c);
   mat.SetTexture("_Smoke",d);mat.SetTexture("_Air",e);
   }else{
    Texture2D schwarz=Texture2D.blackTexture;
    mat.SetTexture("_Halo",schwarz);mat.SetTexture("_Glare",schwarz);
    mat.SetTexture("_Smoke",schwarz);mat.SetTexture("_Air",schwarz);
   }
   if(glanz&&!atelier)bahn=Lichtbahnen(src,w,h);
   mat.SetTexture("_Strahlen",bahn?(Texture)bahn:Texture2D.blackTexture);
   Graphics.Blit(src,dst,mat,2);
   druck?.Zeichne(dst,w,h);
  }finally{
   if(bahn)RenderTexture.ReleaseTemporary(bahn);
   if(halb)RenderTexture.ReleaseTemporary(halb);
   if(e)RenderTexture.ReleaseTemporary(e);if(d)RenderTexture.ReleaseTemporary(d);if(c)RenderTexture.ReleaseTemporary(c);
   if(b)RenderTexture.ReleaseTemporary(b);if(a)RenderTexture.ReleaseTemporary(a);
  }
 }
 void OnDestroy(){if(vorhang!=null){if(auge)auge.RemoveCommandBuffer(UnityEngine.Rendering.CameraEvent.BeforeForwardAlpha,vorhang);vorhang.Release();}Daten.Entferne(mat);}
}
}
