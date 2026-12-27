using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Dunkles Wasser der Versunkenen Mühle (Resources/Shader/Kellerwasser.shader). Nur Bild: Höhe und Regeln der Flut bleiben in Muehlenbild.cs und Muehle.cs.
// Die Randkarte entsteht beim Bau der Mühle: Alle festen Netze werden auf Wasserhöhe geschnitten, daraus wird je Becken der Abstand zur nächsten Kante.
public static class Kellerwasser {
 const float Schritt=.1f,Weit=1.2f;
 // Name, x von/bis, Tiefe z von/bis in Kartenrichtung (Szene: -z)
 static readonly (string name,float x0,float x1,float z0,float z1)[] becken={("Wasser Stollen",-2.6f,2.6f,12.6f,21.6f),("Wasser Radkammer",-14.6f,14.6f,-30.4f,-10.6f),("Wasser Saal",-15.6f,15.6f,-66.6f,-39.6f)};
 sealed class Karte {public int b,h;public Vector2 fuss;public float[] rand,frei;}
 static readonly Dictionary<string,Karte> karten=new Dictionary<string,Karte>();
 static readonly Dictionary<string,Material> stoffe=new Dictionary<string,Material>();static readonly List<Texture2D> bilder=new List<Texture2D>();static AssetBundle versuch;

 // netze: Punkte, Dreiecke, Ort und ob das Teil frei steht (Pfosten, Steine, Kisten); hoehen: Schnitthöhe je Becken
 public static void Schneiden(List<(List<Vector3> p,List<int> ix,Vector3 ort,bool frei)> netze,params float[] hoehen){
  for(int k=0;k<becken.Length;k++){
   var a=becken[k];float y=hoehen[k];var c=new Karte{fuss=new Vector2(a.x0-Weit,-a.z1-Weit)};c.b=CeilToInt((a.x1-a.x0+2*Weit)/Schritt)+1;c.h=CeilToInt((a.z1-a.z0+2*Weit)/Schritt)+1;
   c.rand=new float[c.b*c.h];c.frei=new float[c.b*c.h];Array.Fill(c.rand,Weit);Array.Fill(c.frei,Weit);
   foreach(var (p,ix,ort,frei) in netze)for(int i=0;i<ix.Count;i+=3){
    var u=p[ix[i]]+ort;var v=p[ix[i+1]]+ort;var w=p[ix[i+2]]+ort;
    if(Min(u.y,Min(v.y,w.y))>y||Max(u.y,Max(v.y,w.y))<=y)continue;
    // Die Ecke, die allein auf ihrer Seite liegt, nach vorn; die Schnittlinie verbindet ihre beiden Kanten.
    bool ou=u.y>y,ov=v.y>y,ow=w.y>y;if(ou==ow&&ou!=ov){var t=u;u=v;v=w;w=t;}else if(ou==ov&&ou!=ow){var t=u;u=w;w=v;v=t;}
    Vector2 S(Vector3 m,Vector3 n){float f=(y-m.y)/(n.y-m.y);return new Vector2(Lerp(m.x,n.x,f),Lerp(m.z,n.z,f));}
    Linie(c,S(u,v),S(u,w),frei);
   }
   karten[a.name]=c;
  }
 }
 static void Linie(Karte c,Vector2 a,Vector2 b,bool frei){
  a=(a-c.fuss)/Schritt;b=(b-c.fuss)/Schritt;const float r=Weit/Schritt;var d=b-a;float l=Max(1e-6f,d.sqrMagnitude);
  int x0=Max(0,CeilToInt(Min(a.x,b.x)-r)),x1=Min(c.b-1,FloorToInt(Max(a.x,b.x)+r)),z0=Max(0,CeilToInt(Min(a.y,b.y)-r)),z1=Min(c.h-1,FloorToInt(Max(a.y,b.y)+r));
  for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
   var q=new Vector2(x,z);float m=(q-a-d*Clamp01(Vector2.Dot(q-a,d)/l)).magnitude*Schritt;int i=z*c.b+x;
   if(m<c.rand[i])c.rand[i]=m;if(frei&&m<c.frei[i])c.frei[i]=m;}
 }
 internal static Shader Hole(string name="Kellerwasser"){
  // --kellershader PFAD lädt den Shader für Versuche aus einem kleinen Paket (tools/haeuser/kellerpaket.py).
  var pfad=Ablauf.Test?Ablauf.Arg("--kellershader"):null;if(pfad==null)return Resources.Load<Shader>("Shader/"+name);
  if(versuch==null)versuch=AssetBundle.LoadFromFile(pfad);if(versuch!=null)foreach(var s in versuch.LoadAllAssets<Shader>())if(s.name=="Aschflut/"+name)return s;
  return null;
 }
 internal static Vector4 Wert(string schalter,Vector4 v){var a=Ablauf.Test?Ablauf.Arg(schalter):null;if(a==null)return v;var z=a.Split(',');for(int i=0;i<4;i++)v[i]=float.Parse(z[i],System.Globalization.CultureInfo.InvariantCulture);return v;}
 // Ohne Shader oder Karte bleibt das bisherige Wasser stehen.
 public static void Anlegen(Dictionary<string,Transform> teile){
  Weg();var s=Hole();if(s==null||!s.isSupported){Ablauf.Log("Kellerwasser · Shader fehlt, altes Wasser bleibt");return;}
  foreach(var a in becken){
   if(!teile.TryGetValue(a.name,out var ort)||!karten.TryGetValue(a.name,out var c))continue;
   var bild=new Texture2D(c.b,c.h,TextureFormat.RGFloat,false,true){name=a.name+" Rand",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
   var w=new Vector2[c.rand.Length];for(int i=0;i<w.Length;i++)w[i]=new Vector2(c.rand[i],c.frei[i]);bild.SetPixelData(w,0);bild.Apply(false,true);bilder.Add(bild);
   var m=new Material(s){name=a.name};m.SetTexture("_Rand",bild);m.SetVector("_RandLage",new Vector4(c.fuss.x-.5f*Schritt,c.fuss.y-.5f*Schritt,1/(c.b*Schritt),1/(c.h*Schritt)));
   m.SetVector("_Farbe",Wert("--kellerfarbe",m.GetVector("_Farbe")));m.SetVector("_Spiel",Wert("--kellerspiel",m.GetVector("_Spiel")));m.SetVector("_Saum",Wert("--kellersaum",m.GetVector("_Saum")));
   foreach(var r in ort.GetComponentsInChildren<Renderer>(true)){r.sharedMaterial=m;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
   stoffe[a.name]=m;
  }
  Ablauf.Log("Kellerwasser · "+stoffe.Count+" Becken");
 }
 public static void Pegel(string name,float y){if(stoffe.TryGetValue(name,out var m))m.SetFloat("_Pegel",y);}
 public static void Weg(){foreach(var m in stoffe.Values)Daten.Entferne(m);foreach(var b in bilder)Daten.Entferne(b);stoffe.Clear();bilder.Clear();}
}
}
