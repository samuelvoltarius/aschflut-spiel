using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Prüfszene --menschenprobe --szenen hammer,hammerseite,hammerlauf --hammer ORDNER --glocke ORDNER (je netz.bytes, farbe.png, relief.png).
// Drei Schläge in Folge, Bodenschlag, Handglocke, Hammer auf den Rücken und Lauf, mit den Zeiten des Glockenhüters (O70).
sealed class Hammermuster:IDisposable {
 // Beginn, Bewegung, Treffer, Ende: dieselben Zeiten wie im Kampf. Holen und Verstauen sind kein Kampfzug.
 static readonly (float ab,string art,float frei,float ende,bool rueck)[] Folge={(.7f,"schlag1",.218f,.590f,false),(1.29f,"schlag2",.218f,.590f,false),(1.88f,"schlag3",.282f,.590f,false),(3.1f,"hammerfall",.352f,.892f,false),
  (4.5f,"glockeholen",.42f,.80f,false),(5.35f,"handglocke",.183f,.604f,false),(5.954f,"handglocke",.183f,.604f,false),(6.8f,"glockeholen",.42f,.80f,true),(7.8f,"verstauen",.68f,1.12f,false)};
 public const float Dauer=10f;const float Weg=8.5f;
 public static float Bild(int i,float u)=>Folge[i].ab+u*Folge[i].frei;
 internal sealed class Ding {
  public readonly GameObject o;readonly Mesh netz;readonly Material stoff;readonly Texture2D[] karten=new Texture2D[2];
  [Serializable] sealed class Kopf {public Stufe[] stufen;}[Serializable] sealed class Stufe {public Teil[] teile;}[Serializable] sealed class Teil {public int ecken,dreiecke,versatz;}
  public Ding(string ordner,Transform eltern){
   var b=File.ReadAllBytes(Path.Combine(ordner,"netz.bytes"));int n=BitConverter.ToInt32(b,0);var teile=JsonUtility.FromJson<Kopf>(System.Text.Encoding.UTF8.GetString(b,4,n)).stufen[0].teile;var c=new CombineInstance[teile.Length];
   for(int j=0;j<teile.Length;j++){
    var t=teile[j];int a=4+n+t.versatz;var w=new float[t.ecken*15];Buffer.BlockCopy(b,a,w,0,w.Length*4);var ix=new int[t.dreiecke*3];Buffer.BlockCopy(b,a+w.Length*4,ix,0,ix.Length*4);
    var p=new Vector3[t.ecken];var q=new Vector3[t.ecken];var u=new Vector2[t.ecken];for(int i=0,k=0;i<p.Length;i++,k+=15){p[i]=new Vector3(w[k],w[k+1],w[k+2]);q[i]=new Vector3(w[k+3],w[k+4],w[k+5]);u[i]=new Vector2(w[k+10],w[k+11]);}
    c[j]=new CombineInstance{mesh=new Mesh{vertices=p,normals=q,uv=u,triangles=ix},transform=Matrix4x4.identity};
   }
   netz=new Mesh{name="Muster"};netz.CombineMeshes(c);foreach(var x in c)UnityEngine.Object.Destroy(x.mesh);
   stoff=new Material(Daten.Effekt("Kammer"));int nr=0;foreach(var (datei,feld) in new[]{("farbe.png","_MainTex"),("relief.png","_Bump")}){var x=new Texture2D(2,2,TextureFormat.RGBA32,true,feld=="_Bump");x.LoadImage(File.ReadAllBytes(Path.Combine(ordner,datei)));x.anisoLevel=8;stoff.SetTexture(feld,x);karten[nr++]=x;}
   stoff.SetVector("_Param",new Vector4(.55f,.42f,0,1));
   o=new GameObject("Muster"){layer=eltern.gameObject.layer};o.transform.SetParent(eltern,false);o.AddComponent<MeshFilter>().sharedMesh=netz;o.AddComponent<MeshRenderer>().sharedMaterial=stoff;
  }
  public void Weg(){foreach(var x in karten)if(x)UnityEngine.Object.Destroy(x);UnityEngine.Object.Destroy(o);UnityEngine.Object.Destroy(netz);UnityEngine.Object.Destroy(stoff);}
 }
 readonly Skelett r;readonly Ding hammer,glocke;float amRuecken,amGurt=1;public float Abweichung;
 public Hammermuster(Skelett r,string h,string g){
  this.r=r;if(h!="")hammer=new Ding(h,r.pivot);if(g!="")glocke=new Ding(g,r.pivot);
  r.schlag=new Hammerkampf{gewicht=1,art="schlag1",u=0};r.schlag.vorBild=Stelle;
 }
 void Lege(Ding d,Vector3 o,Quaternion q,float w,Vector3 ablage,Quaternion ruht){
  if(d==null)return;if(w>0){Hammerkampf.Ruecken(r,ablage,ruht,out var ro,out var rq);o=Vector3.Lerp(o,ro,w);q=Quaternion.Slerp(q,rq,w);}d.o.transform.SetLocalPositionAndRotation(o,q);
 }
 void Stelle(){var s=r.schlag;Lege(hammer,s.Ort,s.Lage,amRuecken,Hammerkampf.HammerAblage+(r.leben!=null&&r.leben.hut?Hammerkampf.Krempe:Vector3.zero),Hammerkampf.HammerRuht);Lege(glocke,s.GlockeOrt,s.GlockeLage,amGurt,Hammerkampf.GlockeAblage,Hammerkampf.GlockeRuht);}
 public void Verstaut(){r.schlag.gewicht=0;amRuecken=amGurt=1;}
 public void Tick(float t){
  // Abstand des sichtbaren Mittelfinger-Grundgelenks von der Stielachse, aus dem zuletzt gezeigten Bild.
  var s=r.schlag;if(hammer!=null&&t>.1f&&t<4.4f)foreach(string k in new[]{"middle_01_r","middle_01_l"}){var d=r.Welt(k)-hammer.o.transform.position;Abweichung=Max(Abweichung,Vector3.Cross(d,hammer.o.transform.up).magnitude);}
  s.art="schlag1";s.u=0;s.gewicht=1;amRuecken=0;amGurt=1;
  if(t>=5.3f&&t<6.8f){s.art="handglocke";s.u=0;amGurt=0;}
  foreach(var f in Folge)if(t>=f.ab&&t<f.ab+f.ende){float u=Hammerkampf.U(f.rueck?f.ende-(t-f.ab):t-f.ab,f.frei,f.ende);s.art=f.art;s.u=u;if(f.art=="glockeholen")amGurt=1-SmoothStep(0,1,(u-1)/.12f);if(f.art=="verstauen")amRuecken=SmoothStep(0,1,(u-.82f)/.18f);}
  if(t>=Weg){s.art="verstauen";s.u=Min(2,Hammerkampf.U(t-7.8f,.68f,1.12f));amRuecken=1;s.gewicht=1-SmoothStep(0,1,(t-Weg)/.6f);}
 }
 public void Dispose(){r.schlag=null;hammer?.Weg();glocke?.Weg();}
}
}
