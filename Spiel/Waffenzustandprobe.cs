using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Zustand an der Waffe sehen (O141):  --waffenzustandprobe
// Jede Waffe heil, gebraucht, stark abgenutzt und unbrauchbar, danach geflickt. Bilder "Zustand-…"; gemessen wird, wie stark sich das Bild ändert.
public partial class Ablauf {
 IEnumerator Waffenzustandprobe(){
  Bereit();Dinge.sofort=true;int faelle=0,fehler=0;
  void Fall(bool ok,string was,string wert=""){faelle++;if(!ok)fehler++;Log("ZUSTANDBILD | "+(ok?"ok":"ABWEICHUNG")+" | "+was+(wert==""?"":" | "+wert));}
  void Auf(Vector3 vor,Vector3 nach,float fov){cam.nearClipPlane=.03f;cam.transform.position=vor;cam.transform.LookAt(nach);cam.fieldOfView=fov;Effekte(.0001f);Dinge.Tick(cam);u.Anfang(1440,900,true);}
  Color32[] Klein(){
   var rt=RenderTexture.GetTemporary(360,360,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var alt=cam.targetTexture;var akt=RenderTexture.active;cam.targetTexture=rt;cam.Render();cam.targetTexture=alt;
   RenderTexture.active=rt;var t=new Texture2D(360,360,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,360,360),0,0);RenderTexture.active=akt;RenderTexture.ReleaseTemporary(rt);var c=t.GetPixels32();Destroy(t);return c;
  }
  float Anders(Color32[] a,Color32[] b){float s=0;for(int i=0;i<a.Length;i++)s+=Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b);return s/(3*a.Length);}
  // Nur die Waffe zeigen, Kamera an der Mitte ihrer Hülle und quer zu ihrer flachen Seite. "voll" ist das ganze Stück, "nah" ein halber Meter davon, verschoben um den Anteil der Länge.
  var versteckt=new List<Renderer>();
  void Allein(Transform o,string wort,string name,float versatz){
   var lo=Vector3.one*99;var hi=-lo;var teile=new HashSet<Renderer>();
   foreach(var x in o.GetComponentsInChildren<Renderer>()){
    if(!x.enabled||x.forceRenderingOff)continue;var m=x is SkinnedMeshRenderer h?h.sharedMesh:x.GetComponent<MeshFilter>()?.sharedMesh;if(!m)continue;teile.Add(x);var l=o.worldToLocalMatrix*x.transform.localToWorldMatrix;
    for(int i=0;i<8;i++){var q=l.MultiplyPoint3x4(m.bounds.center+Vector3.Scale(m.bounds.extents,new Vector3((i&1)*2-1,(i>>1&1)*2-1,(i>>2&1)*2-1)));lo=Vector3.Min(lo,q);hi=Vector3.Max(hi,q);}
   }
   // Die Netze der Dinge (Schwert, Hammer, Klinge) nennen im Spiel keine brauchbare Hülle, ihr Maß steht im Modellkopf.
   var ding=o.GetComponentInChildren<Ding>();if(ding){var l=o.worldToLocalMatrix*ding.transform.localToWorldMatrix;lo=Vector3.one*99;hi=-lo;for(int i=0;i<8;i++){var q=l.MultiplyPoint3x4(ding.Mass.center+Vector3.Scale(ding.Mass.extents,new Vector3((i&1)*2-1,(i>>1&1)*2-1,(i>>2&1)*2-1)));lo=Vector3.Min(lo,q);hi=Vector3.Max(hi,q);}}
   if(ding&&name=="100"){var b=ding.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;Fall(b.magnitude>.1f,wort+": das Netz kennt seine Hülle",b.ToString("F2"));}
   if(teile.Count==0){Fall(false,wort+" hat Netze");return;}
   foreach(var x in held.ort.GetComponentsInChildren<Renderer>())if(!teile.Contains(x)&&!x.forceRenderingOff){x.forceRenderingOff=true;versteckt.Add(x);}
   if(name=="100")Log("ZUSTANDBILD | "+wort+" Größe "+Vector3.Scale(hi-lo,o.lossyScale).ToString("F2")+" m, Teile "+teile.Count);
   var g=Vector3.Scale(hi-lo,o.lossyScale);if(name=="100")Fall(Mathf.Max(g.x,g.y,g.z)>.2f,wort+" passt ins Bild",g.ToString("F2"));int duenn=g.x<g.y?g.x<g.z?0:2:g.y<g.z?1:2,weit=g.x>g.y?g.x>g.z?0:2:g.y>g.z?1:2;Vector3 Achse(int i)=>i==0?o.right:i==1?o.up:o.forward;
   // Nie von unten schauen, dort steht die Kamera im Boden.
   var mitte=o.TransformPoint((lo+hi)*.5f);var quer=Achse(duenn);if(Mathf.Abs(quer.y)>.35f?quer.y<0:Vector3.Dot(quer,mitte-held.ort.position-Vector3.up)<0)quer=-quer;var lang=Achse(weit);
   void Los(Vector3 ziel,float halb,string zusatz){cam.nearClipPlane=.03f;cam.fieldOfView=30;cam.transform.position=ziel+(quer+Achse(3-duenn-weit)*.12f).normalized*(halb/Mathf.Tan(15*Mathf.Deg2Rad));cam.transform.LookAt(ziel,Mathf.Abs(lang.y)>.3f?Vector3.up:lang);Effekte(.0001f);Dinge.Tick(cam);u.Anfang(1440,900,true);Foto("Zustand-"+wort+"-"+name+zusatz,1100,1100);}
   Los(mitte,g[weit]*.54f,"-voll");Los(mitte+lang*(g[weit]*versatz),.25f,"-nah");
  }
  var wer=new List<(string wort,int klasse,int stil)>{("stab",-1,0),("bogen",-1,1),("schwert",-1,2),("hammer",Glockenlehre.Klasse,1),("klinge",Spielmannslehre.Klasse,1)};
  foreach(var (wort,klasse,stil) in wer){
   var n=KpFertig(klasse<0?stil:klasse,1,9);var f=n.f;if(klasse<0)f.s.stil=stil;Einschiffen(f);f.k.gegner.Clear();yield return null;
   // Gezogene Waffe: Gefahr halten, sonst steckt die Figur sie weg. Ohne f.Tick, der setzt die Gefahr ohne Gegner sofort auf null.
   void Halt(){f.k.gegner.Clear();f.k.gefahr=5;f.p.hueter=1;f.k.zeit+=Fahrt.Takt;}for(int i=0;i<240;i++){Halt();InsBild(Fahrt.Takt);if(i%20==0)yield return null;}Fall(held.zeichen.verwahrt<.05f,wort+" ist gezogen","verwahrt "+held.zeichen.verwahrt.ToString("F2"));
   var w=f.Waffe;Fall(w!=null,wort+" hat einen Zustand",w?.kennung);if(w==null)continue;var h=held.ort;Color32[] heil=null;
   foreach(var (name,z) in new[]{("100",1f),("060",.6f),("030",.3f),("000",0f),("geflickt",1f)}){
    if(name=="geflickt"){Fall(f.Flicken(w,1),wort+" lässt sich flicken");}else w.verschleiss=1-z;
    yield return null;held.zeichen.Zustand(w.Zustand);
    int platz=Mathf.Min(2,held.zeichen.form);var o=held.zeichen.Waffenort(platz);
    Allein(o,wort,name,wort=="hammer"?.36f:wort=="stab"?.3f:.08f);var jetzt=Klein();foreach(var x in versteckt)x.forceRenderingOff=false;versteckt.Clear();
    if(name=="100")heil=jetzt;else{float d=Anders(heil,jetzt);if(name=="geflickt")Fall(d<.3f,wort+" ist nach dem Flicken wieder sauber",d.ToString("F2"));else if(name=="000")Fall(d>.5f,wort+" sieht verbraucht aus",d.ToString("F2"));else Log("ZUSTANDBILD | "+wort+" bei "+name+" % | Unterschied "+d.ToString("F2"));}
    if(wort=="schwert"){Allein(held.zeichen.Waffenort(3),"schild",name,-.22f);foreach(var x in versteckt)x.forceRenderingOff=false;versteckt.Clear();}
    if(name=="100"||name=="030"||name=="000"){var m=h.position+Vector3.up;Auf(m+h.forward*2.6f+h.right*.8f+Vector3.up*.35f,m,42);Foto("Zustand-"+wort+"-"+name+"-ganz",1100,1100);}
   }
   w.verschleiss=1;Halt();InsBild(Fahrt.Takt);Fall(Mathf.Abs(held.zeichen.Zustandsgrad-1)<.02f,wort+": der Zustand kommt im laufenden Spiel an der Waffe an",held.zeichen.Zustandsgrad.ToString("F2"));
  }
  Dinge.sofort=false;Log("ZUSTANDBILD | Ergebnis | Fälle "+(faelle-fehler)+"/"+faelle);Application.Quit(fehler==0?0:2);
 }
}
}
