using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Tageslicht am Ausgang der Versunkenen Mühle (O167): Blick ins Freie statt der leuchtenden Tafel, dazu der Lichtschacht in den Raum.
// Nur Bild. Fehlt ein Shader, bleibt die alte Tafel stehen. Nachts fällt nur schwaches, kühles Licht herein.
public static class Muehlenausgang {
 const float Tiefe=33.05f,Halb=1.3f,Hoehe=2.6f,Weit=8.5f;
 static Material blick,strahl;static GameObject kasten;
 public static void Anlegen(Dictionary<string,Transform> teile,Gebiet g,List<(Renderer[] netze,int raum)> sicht){
  Weg();if(!teile.TryGetValue("Ausgang",out var tafel))return;var a=Kellerwasser.Hole("Ausgangsblick");var b=Kellerwasser.Hole("Ausgangsstrahl");
  if(a==null||b==null||!a.isSupported||!b.isSupported){Ablauf.Log("Mühlenausgang · Shader fehlt, alte Tafel bleibt");return;}
  float boden=g.GrundHoehe(new Vector2(0,Tiefe-.6f));var tor=new Vector4(0,boden,-Tiefe,Halb);
  blick=new Material(a){name="Ausgangsblick"};strahl=new Material(b){name="Ausgangsstrahl"};blick.SetVector("_Tor",tor);strahl.SetVector("_Tor",tor);
  strahl.SetVector("_Mass",Kellerwasser.Wert("--ausgangmass",strahl.GetVector("_Mass")));
  foreach(var r in tafel.GetComponentsInChildren<Renderer>(true)){r.sharedMaterial=blick;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
  kasten=GameObject.CreatePrimitive(PrimitiveType.Cube);kasten.name="Lichtschacht";Daten.Entferne(kasten.GetComponent<Collider>());kasten.layer=tafel.gameObject.layer;
  kasten.transform.SetParent(tafel,false);kasten.transform.position=new Vector3(.5f,boden+1.25f,-Tiefe+Weit*.5f);kasten.transform.localScale=new Vector3(6.4f,3.3f,Weit);
  var k=kasten.GetComponent<MeshRenderer>();k.sharedMaterial=strahl;k.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;k.receiveShadows=false;
  sicht?.Add((new Renderer[]{k},Muehlensicht.Raum(Tiefe)));Ablauf.Log("Mühlenausgang · Tageslicht steht");
 }
 public static void Tick(float zeit){
  if(blick==null)return;var tag=Tageslicht.Bei(Tageslicht.Phase(zeit));float n=Clamp01(tag.nacht);
  var licht=Vector4.Lerp(new Vector4(1,1,1,1),new Vector4(.055f,.08f,.13f,1),SmoothStep(0,1,n));blick.SetVector("_Licht",licht);strahl.SetVector("_Licht",licht);
 }
 public static void Weg(){if(kasten)Daten.Entferne(kasten);kasten=null;Daten.Entferne(blick);Daten.Entferne(strahl);blick=strahl=null;}
}
}
