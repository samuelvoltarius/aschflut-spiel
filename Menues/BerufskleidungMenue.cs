using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int berufskleidWahl,berufskleidStufe=1;
 void BerufskleidZeile(float x,float y,float b){Fundbild(new Fund{slot=0,set=berufskleidWahl,arbeitsBeruf=Fahrt.BerufskleidBerufe[berufskleidWahl]},x,y,42);x+=52;b-=52;float k=(b-24)/3;
  var f=fahrt;
  if(u.Knopf(Fahrt.BerufskleidNamen[berufskleidWahl],x,y,k,42,false,true,1,14))berufskleidWahl=(berufskleidWahl+1)%Fahrt.BerufskleidNamen.Length;
  if(u.Knopf("Berufsstufe "+berufskleidStufe,x+k+12,y,k,42,false,true,1,14))berufskleidStufe=berufskleidStufe==1?2:1;
  if(u.Knopf("Nähen · "+(berufskleidStufe==1?6:10)+" Splitter",x+2*(k+12),y,k,42,false,true,1,14)){
   f.BerufskleidFertigen(berufskleidWahl,berufskleidStufe,out string meldung);taschenMeldung=meldung;
  }
 }
}
}
