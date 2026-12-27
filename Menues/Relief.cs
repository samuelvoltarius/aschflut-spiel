using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 RenderTexture stich;
 bool graviertOffen;Vector2 graviertMitte;float graviertMass;
 void KarteWeg(){
    if(!stich)return;
    stich.Release();Daten.Entferne(stich);stich=null;
 }
 // Build one relief print per gate state from the chapter's actual static meshes.
 // Exclude dynamic actors and the active camera's cutaway. Map axes match collision space.
 void ZeichneRelief(float x,float y,float b,float h,float mass,Vector2 mitte){
    if(!stich||graviertOffen!=fahrt.Offen||(graviertMitte-mitte).sqrMagnitude>.0001f||Mathf.Abs(graviertMass-mass)>.0001f){
       KarteWeg();
       var g=fahrt.g;
       var zauber=Daten.Gruppe("Kartendruck");
       var linse=zauber.AddComponent<Camera>();linse.enabled=false;linse.cullingMask=1<<27;
       linse.clearFlags=CameraClearFlags.SolidColor;linse.backgroundColor=new Color(.5f,.5f,0,0);
       linse.orthographic=true;linse.orthographicSize=.5f*h/mass;
       linse.aspect=b/h;linse.nearClipPlane=1;linse.farClipPlane=120;
       linse.transform.SetPositionAndRotation(new Vector3(mitte.x,73,-mitte.y),Quaternion.Euler(90,0,0));
       int breite=RoundToInt(b*2),hoch=RoundToInt(h*2);
       var vorlage=RenderTexture.GetTemporary(breite,hoch,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear,1);
       var alt=RenderTexture.active;
       var tafel=new Material(Daten.Effekt("Kartendruck"));
       var frei=new List<GameObject>();
       try {
         foreach(int i in bau.schnitte){
            var o=bau.knoten[i].gameObject;
            if(!o.activeSelf){frei.Add(o);o.SetActive(true);}
         }
         linse.targetTexture=vorlage;
         linse.RenderWithShader(Daten.Effekt("Relief"),"");
         stich=new RenderTexture(breite,hoch,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Kupferstich · "+g.id,wrapMode=TextureWrapMode.Clamp};
         tafel.SetFloat("_Meer",g.Meer?1f:0);
         Graphics.Blit(vorlage,stich,tafel);
         graviertOffen=fahrt.Offen;graviertMitte=mitte;graviertMass=mass;
       }finally{
         foreach(var o in frei)o.SetActive(false);
         linse.targetTexture=null;RenderTexture.active=alt;
         RenderTexture.ReleaseTemporary(vorlage);Daten.Entferne(tafel);Daten.Entferne(zauber);
       }
    }
    u.Ausschnitt(stich,x,y,b,h,new Rect(0,0,1,1),.87f);
 }
}
}
