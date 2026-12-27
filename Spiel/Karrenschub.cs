using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// O116: Die Schubkarre braucht auf dem Weg Platz. Das Rad läuft anderthalb Meter voraus auf demselben Weg wie der Mann.
public partial class Fahrt {
 public const float KarreAbladen=1.5f;
 // So lange steht der Mann, bis er losgeht: hinstellen und anheben, auf dem Rückweg vorher abladen und danach wenden.
 static float KarrenHalt(KettenPerson a)=>a.tat==KettenTat.Rueck?KarreAbladen+2.3f:1.7f;
 // Punkt des Weges unter dem Rad: dorthin zeigt die Karre.
 public Vector2 KarrenBlick(KettenPerson a){
  float rest=Karrengang.Lang;var q=a.Ort;for(int i=a.index;i<a.weg.Count;i++){float l=(a.weg[i]-q).magnitude;if(l>=rest)return Vector2.Lerp(q,a.weg[i],rest/l)-a.Ort;rest-=l;q=a.weg[i];}
  return q-a.Ort;
 }
 // Angekommen ist, wessen Rad am Ziel steht. Sonst steckte die Karre im Tisch, an dem abgeladen wird.
 static bool KarreAmZiel(KettenPerson a){float l=0;var q=a.Ort;for(int i=a.index;i<a.weg.Count;i++){l+=(a.weg[i]-q).magnitude;if(l>Karrengang.Lang+.35f)return false;q=a.weg[i];}return true;}
 // Die Wegsuche rechnet mit der Breite eines Menschen, das Rad steht aber vor. Deshalb rückt der Weg von Brunnen, Bauten und Bäumen ab.
 // Drei Punkte je Schritt, immer vor dem Mann; das meiste ist fertig, bevor er losgeht. In Engstellen heben sich beide Seiten auf.
 void KarrenAbstand(KettenPerson a){
  var w=a.weg;if(a.karrenWeg!=w){a.karrenWeg=w;KarrenEcken(a);
   var von=a.Ort;for(int i=a.index;i<w.Count;i++){var bis=w[i];int n=Mathf.CeilToInt((bis-von).magnitude/.6f);for(int j=1;j<n;j++)w.Insert(i++,Vector2.Lerp(von,bis,(float)j/n));von=bis;}a.karrenStelle=a.index;}
  a.karrenStelle=Mathf.Max(a.karrenStelle,a.index+1);
  for(int zahl=0;zahl<3&&a.karrenStelle<w.Count-1;zahl++,a.karrenStelle++){
   int i=a.karrenStelle;var q=w[i];
   for(int mal=0;mal<4;mal++){var weg=Vector2.zero;for(int r=0;r<8;r++){var d=Richtung(r*Mathf.PI/4);if(!BotPunkt(q+d*.4f))weg-=d;}if(weg.sqrMagnitude<.5f)break;var neu=q+weg.normalized*.1f;if(!BotPunkt(neu))break;q=neu;}
   if(q!=w[i]&&BotDirekt(w[i-1],q)&&BotDirekt(q,w[i+1]))w[i]=q;
  }
 }
 // In engen Kurven schneidet die starre Karre die Ecke. Deshalb holt der Weg vor und nach der Ecke nach außen aus, wo Platz ist.
 void KarrenEcken(KettenPerson a){
  var w=a.weg;for(int i=w.Count-2;i>a.index;i--){
   Vector2 v=w[i]-w[i-1],n=w[i+1]-w[i];float lv=v.magnitude,ln=n.magnitude;if(lv<.5f||ln<.5f)continue;v/=lv;n/=ln;if(Vector2.Dot(v,n)>.85f)continue;var aus=(v-n).normalized;
   var p=w[i]-v*Mathf.Min(1.2f,lv*.5f);var r=w[i]+n*Mathf.Min(1.2f,ln*.5f);
   foreach(float s in new[]{.45f,.3f,.15f}){var q=w[i]+aus*s;if(!BotPunkt(q)||!BotDirekt(p,q)||!BotDirekt(q,r))continue;w[i]=r;w.Insert(i,q);w.Insert(i,p);break;}
  }
 }
}
}
