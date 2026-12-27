using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Nine separately rigged objects. No CPU cutting and no per-frame mesh copies.
// The source item itself, including its level and ownership, stays untouched.
public sealed class FalkSatz:IDisposable {
 readonly SkinnedMeshRenderer[,] stoff=new SkinnedMeshRenderer[3,3];
 readonly List<Renderer>[] reise={new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
 readonly Dictionary<Renderer,bool> zustand=new Dictionary<Renderer,bool>();
 readonly int[] getragen={-1,-1,-1};
 readonly int[] rang={-1,-1,-1};
 readonly Material wams;
 Color grund;readonly Color vorlageGrund;
 // Startfarbe des Wamses einer eigenen Figur; 0 = Vorlage. Rüstungsteile behalten ihre Farbe.
 public void Tracht(int nr){grund=nr>0?Color.Lerp(vorlageGrund,Spielerin.Farben[(nr-1)%Spielerin.Farben.Length].linear*1.5f,.82f):vorlageGrund;if(wams&&getragen[0]<0)wams.SetColor(art,grund);}
 readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
 static readonly int art=Shader.PropertyToID("_Farbe");
 public int SichtbareTeile {get{int n=0;for(int i=0;i<3;i++)if(Serie(i)>=0)n++;return n;}}
 public int Serie(int slot){
  if(slot<0||slot>=3)return -1;
  int i=getragen[slot];return i>=0&&stoff[i,slot]&&stoff[i,slot].enabled?i:-1;
 }
 public FalkSatz(Spielerin held,FalkBild bild){
  if(held==null||bild==null||!bild.Gewand)throw new InvalidOperationException("Falk-Gewandnetz fehlt.");
  string[] start={"Fahrtleib_","Fahrtarm_","Fahrtbein_"};
  foreach(var r in bild.Darstellung.GetComponentsInChildren<Renderer>(true)){
   string n=r.name;
   if(n.StartsWith("Satz_",StringComparison.Ordinal)){
    var f=n.Split('_');int serie,slot;
    if(f.Length!=4||!int.TryParse(f[1],out serie)||!int.TryParse(f[2],out slot)||serie<0||serie>2||slot<0||slot>2||
        stoff[serie,slot]||!(r is SkinnedMeshRenderer haut)||!haut.sharedMesh||haut.sharedMesh.vertexCount==0)
     throw new InvalidOperationException("Rüstungsteil "+n+" ungültig oder doppelt.");
    stoff[serie,slot]=haut;haut.enabled=false;haut.updateWhenOffscreen=false;
   }else{
    for(int k=0;k<3;k++)if(n.StartsWith(start[k],StringComparison.Ordinal)||(k==0&&n=="Wickelkragen")){
     reise[k].Add(r);zustand[r]=r.enabled;
    }
   }
  }
  for(int s=0;s<3;s++)for(int k=0;k<3;k++)if(!stoff[s,k])throw new InvalidOperationException("Falk · Rüstungsteil fehlt "+s+" / "+k);
  foreach(var ma in bild.Gewand.sharedMaterials)if(ma&&ma.name.Contains("Wams_Leinen")){wams=ma;grund=vorlageGrund=ma.GetColor(art);}
 }
 static Color Ton(int i){
  return Daten.Farbe(i==0?0x2F2930:i==1?0x1A3147:0x273F31).linear;
 }
 public void Anlegen(Fund a,Fund b,Fund c){Teil(0,a);Teil(1,b);Teil(2,c);}
 void Teil(int slot,Fund item){
  int code=item?.schmuck??0;
  int serie=code>=1&&code<=9&&(code-1)%3==slot?(code-1)/3:-1;
  int stufe=serie<0?-1:Mathf.Clamp(item.up,0,3);
  if(getragen[slot]==serie&&rang[slot]==stufe)return;
  getragen[slot]=serie;rang[slot]=stufe;
  for(int i=0;i<3;i++){
   var haut=stoff[i,slot];
   haut.enabled=serie==i;
   if(i!=serie)continue;
   var materialien=haut.sharedMaterials;
   for(int j=0;j<materialien.Length;j++){
    var ma=materialien[j];if(!ma||!ma.name.Contains("Eisen_"))continue;
    block.Clear();block.SetColor(art,ma.GetColor(art)*(1f+.069f*stufe));haut.SetPropertyBlock(block,j);
   }
  }
  foreach(var r in reise[slot])if(r)r.enabled=serie<0&&zustand[r];
  if(slot==0&&wams)wams.SetColor(art,serie<0?grund:Ton(serie));
 }
 public void Tick(){
  // Bone transforms are applied natively by Unity. Visibility is refreshed
  // only if an appearance pass restored the rest of the model.
  for(int k=0;k<3;k++){
   for(int i=0;i<3;i++){var r=stoff[i,k];bool an=i==getragen[k];if(r&&r.enabled!=an)r.enabled=an;}
   if(getragen[k]>=0)foreach(var r in reise[k])if(r&&r.enabled)r.enabled=false;
  }
 }
 public void Dispose(){
  if(wams)wams.SetColor(art,vorlageGrund);
  foreach(var e in zustand)if(e.Key)e.Key.enabled=e.Value;
  foreach(var r in stoff)if(r){r.enabled=false;r.SetPropertyBlock(null);}
 }
}
}
