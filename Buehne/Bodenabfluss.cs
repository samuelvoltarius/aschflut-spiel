using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Glockenbruch water contract: the solver writes stromNeu on the worker and
// publishes it by swapping on the main thread once a step is complete.
internal sealed partial class BodenwetterFeld {
 Vector4[] stromAlt=new Vector4[Anzahl],stromNeu=new Vector4[Anzahl];
 // x depth above saturation (mm), y east and z north velocity (m/s),
 // w steep cascade strength 0..1. Latest complete step, main thread only.
 internal Vector4 Strom(int k)=>(uint)k<Anzahl?stromAlt[k]:default;
 // Faces carry outflow in mm per step (positive leaves the cell). The mean of
 // both opposing faces is the through-flow, q[m2/s]=mm*1e-3/Takt, u=q/depth.
 static Vector4 Stroemung(float fall,float frei,float nass,float fl,float fr,float fb,float fv){
    float tiefe=.5f*(frei+(nass>Satt?nass-Satt:0));
    float aus=(fl>0?fl:0)+(fr>0?fr:0)+(fb>0?fb:0)+(fv>0?fv:0);
    if(tiefe<=0&&aus<=0&&fl==0&&fr==0&&fb==0&&fv==0)return default;
    float d=tiefe>.05f?tiefe:.05f,f=.5f/(Takt*d);
    float u=Clamp((fr-fl)*f,-6f,6f),v=Clamp((fv-fb)*f,-6f,6f);
    float w=fall*Clamp01((aus-.04f)/.5f);
    return new Vector4(tiefe,u,v,w);
 }
 // Rational method Q=C*i*A as basic target: 50 mm/h on 10000 m2 with C=.6
 // gives about .083 m3/s of peak discharge at the outlet.
 internal static float Spitzenabfluss(float regenMmProStunde,float flaecheM2,float beiwert)
    =>beiwert*regenMmProStunde*flaecheM2/3.6e6f;
}
}
