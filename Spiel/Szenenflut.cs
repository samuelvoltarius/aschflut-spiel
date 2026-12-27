using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wasserfläche der Aschflut für Szenen: eine große waagrechte Fläche, deren Höhe die Einstellung vorgibt.
// Sie berührt weder Pegel noch Wegenetz des Spiels und verschwindet mit der Szene.
public sealed class Szenenflut:IDisposable {
 readonly GameObject ort;readonly Mesh netz;readonly Material stoff;
 Szenenflut(Shader s){
   stoff=new Material(s){name="Aschflut"};
   Vector4 Wert(string schalter,Vector4 v){var a=Ablauf.Arg(schalter);if(a==null)return v;var z=a.Split(',');for(int i=0;i<4;i++)v[i]=float.Parse(z[i],System.Globalization.CultureInfo.InvariantCulture);return v;}
   stoff.SetVector("_Spiel",Wert("--flutspiegel",new Vector4(.22f,.085f,.8f,.26f)));stoff.SetVector("_Decke",Wert("--flutasche",new Vector4(5,1,.32f,1)));
   const float r=420;netz=new Mesh{name="Aschflut",vertices=new[]{new Vector3(-r,0,-r),new Vector3(-r,0,r),new Vector3(r,0,r),new Vector3(r,0,-r)},triangles=new[]{0,1,2,0,2,3}};netz.RecalculateBounds();
   ort=new GameObject("Aschflut"){layer=27};ort.AddComponent<MeshFilter>().sharedMesh=netz;
   var bild=ort.AddComponent<MeshRenderer>();bild.sharedMaterial=stoff;bild.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;bild.receiveShadows=false;ort.SetActive(false);
 }
 // Fehlt der Shader (alter Bau), läuft die Szene ohne Flut weiter.
 public static Szenenflut Versuche(){var s=Resources.Load<Shader>("Shader/Aschwasser");if(s==null||!s.isSupported){Ablauf.Log("Aschflut · Shader fehlt");return null;}return new Szenenflut(s);}
 public void Stellen(Vector3 mitte,float hoehe,float asche,float glut){ort.SetActive(true);ort.transform.position=new Vector3(mitte.x,hoehe,mitte.z);stoff.SetFloat("_Asche",asche);stoff.SetFloat("_Glut",glut);}
 public void Weg(){if(ort)ort.SetActive(false);}
 public void Dispose(){Daten.Entferne(ort);Daten.Entferne(netz);Daten.Entferne(stoff);}
}
}
