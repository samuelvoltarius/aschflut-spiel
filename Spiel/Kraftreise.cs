using System;
using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 public Func<Vector2,float> KraftTemperatur;
 float kraftHinweisBis;
 // Von Begleitstoff.Beginn aus Spielerin.StossTempo gesetzt; 1 ohne laufenden Treffer.
 public float TrefferTempo=1;
 // Von Begleitstoff gesetzt: (dt, Müdigkeit aus EigeneKraft) -> StossTempo. Läuft im Reisetick, nicht im Renderpfad.
 public Func<float,float,float> TrefferFuehren;
 public float KraftMuede=>Mathf.Clamp01((1f-Erschoepfung.Tempo(EigeneKraft,false))/.44f);
 public float KraftNass=>ReitBoden!=null?Mathf.Clamp01(ReitBoden(p.ort).x):0;
 public float KraftTemperaturAm(Vector2 q)=>KraftTemperatur!=null?KraftTemperatur(q):18f;
 public Erschoepfung.Zustand EigeneKraft=>s.ausdauer??(s.ausdauer=new Erschoepfung.Zustand());
 public float KraftHang(Vector2 ort,Vector2 richtung){
   if(richtung.sqrMagnitude<.0001f)return 0;var r=richtung.normalized*.3f;
   return Mathf.Clamp((g.Hoehe(ort+r)-g.Hoehe(ort-r))/.6f,-1,1);
 }
 void KraftFigur(float dt,float aktiv,Vector2 richtung){
   // D18 Wasserreise owns breath, warning and rescue. The fatigue model only
   // reads its complement, never runs a second breath clock.
   EigeneKraft.atem=1f-Wasser.LuftAnteil;
   Erschoepfung.Schritt(EigeneKraft,dt,aktiv,ReitLast/120f,KraftHang(p.ort,richtung),KraftNass,KraftTemperaturAm(p.ort),
      false,k.gefahr>0,false);
   if(!Wasser.Schwimmt&&Erschoepfung.PauseEmpfohlen(EigeneKraft)&&k.zeit>=kraftHinweisBis){
      kraftHinweisBis=k.zeit+30;Sage("Du bist erschöpft. Eine Pause gibt dir Kraft zurück.");
   }
 }
}
}
