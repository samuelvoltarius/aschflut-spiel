using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Berufsrock: Der feste Schnitt lag hinten enger als manche Körper, unter dem Gürtel trat der Leib durch den Stoff.
// Hier wird je Richtung und Höhe gemessen, wie weit der Rock nach außen muss. Alle Lagen (Rock, Schürze, Borte, Tasche) rücken gleich weit.
internal sealed partial class Reisekleid {
   const int LuftRund=72,LuftHoch=42;const float LuftUnten=590,LuftOben=1166,LuftMass=26; // mm Abstand zum Körper
   float[] rockluft;
   void RockluftMessen(Func<float,float,float,Stich> rock){
      var k=feld??Feldkarte(rig);var m=new float[LuftRund*LuftHoch];if(k.huelle.Count==0){rockluft=m;return;}
      float schritt=(LuftOben-LuftUnten)/(LuftHoch-1),hoechst=0;
      for(int j=0;j<LuftHoch;j++){
         float y=LuftUnten+schritt*j;var nah=new System.Collections.Generic.List<Vector3>();
         foreach(var o in k.huelle){var q=o*1000;if(Abs(q.y-y)<schritt&&Abs(q.x)<255)nah.Add(q);}
         for(int i=0;i<LuftRund;i++){
            float phi=2*PI*i/LuftRund-PI;var p=rock(phi,y,0).ort;var d=rock(phi,y,10).ort-p;d.y=0;float l=d.magnitude;d/=l;float weit=-1e9f;
            foreach(var q in nah){var v=q-p;v.y=0;float t=Vector3.Dot(v,d);if(t>-70&&t>weit&&(v-d*t).sqrMagnitude<24*24)weit=t;}
            m[j*LuftRund+i]=Clamp((weit+LuftMass)*10/l,0,90);hoechst=Max(hoechst,weit);
         }
      }
      // Erst das Höchste der Nachbarn, dann weich: Eine einzelne Stelle beult den Rock nicht aus.
      float[] Runde(bool max){var n=new float[m.Length];for(int j=0;j<LuftHoch;j++)for(int i=0;i<LuftRund;i++){float s=0;int z=0;
         for(int b=-1;b<=1;b++)for(int a=-1;a<=1;a++){int c=j+b;if(c<0||c>=LuftHoch)continue;float x=m[c*LuftRund+(i+a+LuftRund)%LuftRund];s=max?Max(s,x):s+x;z++;}n[j*LuftRund+i]=max?s:s/z;}return n;}
      m=Runde(true);m=Runde(true);m=Runde(false);m=Runde(false);rockluft=m;
      if(Ablauf.Test)Ablauf.Log($"Berufsrock {figur} · Körper stand höchstens {hoechst:F0} mm vor dem Stoff, Rock rückt höchstens {Max(m):F0} mm nach außen, Körper bis {k.weiter*1000:F0} mm neben den Schneiderkoordinaten");
   }
   // Oben unter dem Gürtel läuft der Zuschlag aus, unten ist der Rock ohnehin weit.
   float Rockluft(float phi,float y){
      if(rockluft==null)return 0;float a=Repeat((phi+PI)/(2*PI),1)*LuftRund,b=Clamp((y-LuftUnten)/(LuftOben-LuftUnten),0,1)*(LuftHoch-1);
      int i=(int)a%LuftRund,j=Min((int)b,LuftHoch-2),n=(i+1)%LuftRund;float u=a-(int)a,v=b-j;
      return Lerp(Lerp(rockluft[j*LuftRund+i],rockluft[j*LuftRund+n],u),Lerp(rockluft[(j+1)*LuftRund+i],rockluft[(j+1)*LuftRund+n],u),v)*W(LuftUnten,690,y)*(1-.5f*W(1140,1166,y));
   }
}
}
