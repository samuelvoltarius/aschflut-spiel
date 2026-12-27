using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Frisur {
 Vector3[] richtpunkte;
 int startProbe;
 void AnsatzProbe(uint[] roh){
   if(!Ablauf.Test||!hatZopf)return;
   for(int q=n-1;q>0;q--){
      if(roh[q*135+4]!=3)continue;
      startProbe=q-191;
      richtpunkte=new Vector3[192*17];
      for(int j=0;j<richtpunkte.Length;j++){
         int k=(startProbe+j/17)*135+5+8*(j%17);
         uint a=roh[k],b=roh[k+1];
         richtpunkte[j]=new Vector3(HalfToFloat((ushort)a),HalfToFloat((ushort)(a>>16)),HalfToFloat((ushort)b));
      }
      break;
   }
 }
 public void PruefeZopf(bool tief){
   if(richtpunkte==null)return;
   int index=fest*9+(startProbe-fest)*17;
   var d=new Vector4[richtpunkte.Length];var alt=new Vector4[d.Length];
   Anzeige.GetData(d,0,index,d.Length);Ausgabe.GetData(alt,0,index,alt.Length);
   float abw=0,senke=0,weg=0,ende=0;var g=Umkehr(Quaternion.Inverse(Rig.KopfQ),Vector3.down);
   for(int j=0;j<d.Length;j++){
     if(j%17==0){if(d[j].sqrMagnitude>1e-9f)throw new System.Exception("Haaransatz abgelöst");continue;}
     var p=richtpunkte[j]-richtpunkte[j-1];
     var v=p+(Vector3)(d[j]-d[j-1]);var w=p+(Vector3)(alt[j]-alt[j-1]);
     abw=Max(abw,Abs(v.magnitude-w.magnitude));
     if(j%17>=13)ende+=Vector3.Dot(g,v);
     if(j%17==16){
        senke+=Vector3.Dot(g,richtpunkte[j]-richtpunkte[j-16]+(Vector3)d[j]);
        weg+=d[j].magnitude;
     }
   }
   weg/=192;senke/=192;ende/=192;
   Ablauf.Log($"Zopfprüfung · 192 Fasern · Längenfehler {abw:F5} mm · Hub {weg:F2} · Fall {senke:F2} · Spitzen {ende:F2} mm");
   if(!(abw<.002f&&weg<905&&(!tief||senke>147&&ende>31)))throw new System.Exception("Zopfkontrolle");
 }
}
}
