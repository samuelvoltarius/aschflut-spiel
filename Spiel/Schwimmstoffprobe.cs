using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Echtes Wasser: vom Ufer hinein, schwimmen, umdrehen, heraus. Reißt der Stoff beim Wechsel zwischen Waten und Schwimmen aus?
 // Ohne und mit Wasser im Stoff, drei Bildraten. Aufruf: --seidenprobe --schwimmen. Nur ganze Figur.
 IEnumerator Schwimmstoffprobe(int profil,System.Action<string> Info){
  var c=CultureInfo.InvariantCulture;int fehler=0;string Z(float x)=>x.ToString("F2",c);
  foreach(int rate in new[]{30,60,12}){float ruckVor=0,weitVor=0;foreach(bool alt in new[]{true,false}){
   Gewebe.ohneWaten=alt;float dt=1f/rate;string name=alt?"vorher":"nachher";
   var f=new Fahrt(profil,0,2);f.k.gegner.Clear();f.k.gefahr=0;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);
   // Nächste Stelle mit Schwimmtiefe, zu der ein gerader, freier Weg vom Ufer führt.
   Vector2 ufer=default,weg=default;float lang=0;
   for(int i=0;i<16000&&lang==0;i++){
    var n=f.p.ort+Fahrt.Richtung(i*2.39996f)*(1.4f*Mathf.Sqrt(i));float t=Wasserreise.Tiefe(f.g,n);if(t<1.4f||t>4)continue;
    for(int j=0;j<16&&lang==0;j++){var r=Fahrt.Richtung(j*Mathf.PI/8);
     for(float w=0;w<14;w+=.25f){var q=n+r*w;if(!f.g.Frei(q,.45f,f.Offen,true))break;if(Wasserreise.Tiefe(f.g,q)<.02f&&f.g.Frei(q+r,.45f,f.Offen,true)){ufer=q+r;weg=-r;lang=w+1;break;}}}
   }
   if(lang==0){fehler++;Log("ABWEICHUNG | SEIDE | kein Ufer mit Schwimmtiefe gefunden");break;}
   f.p.ort=ufer;f.p.winkel=f.p.richtung=Fahrt.Winkel(weg);InsBild(.016f,true);for(int i=0;i<rate;i++){InsBild(dt);if(i%10==9)yield return null;}
   var bahnen=held.gewebe.bahnen.Where(b=>b.aktiv).ToArray();Vector3 Lage(Vector3 q)=>held.ort.TransformPoint(q)-held.ort.TransformPoint(held.rig.Lokal("pelvis"));var davor=bahnen.Select(b=>b.p.Select(Lage).ToArray()).ToArray();
   float ruck=0,weit=0,ruckZeit=0,schwamm=0,mix=0;bool zurueck=false,heil=true;int phase=-1;float ende=0;string wo="";
   for(int i=0;i*dt<40;i++){
    float t=i*dt;f.k.gegner.Clear();if(!zurueck&&schwamm>2.5f)zurueck=true;bool land=zurueck&&Vector2.Distance(f.p.ort,ufer)<.6f;if(land)ende+=dt;if(ende>2)break;
    f.Reisetick(dt,land?default:zurueck?(ufer-f.p.ort).normalized:weg,true,false,false,f.p.ort,0);InsBild(dt);if(f.Wasser.Schwimmt)schwamm+=dt;mix=Mathf.Max(mix,f.Wasser.Mischung);
    // Ruck: schnellste Bewegung eines Stoffpunkts um das Becken, in der Welt gemessen; Umdrehen der Figur zählt so nicht mit.
    var becken=held.rig.Lokal("pelvis");
    for(int b=0;b<bahnen.Length;b++)for(int k=0;k<bahnen[b].p.Length;k++){
     var q=bahnen[b].p[k];if(float.IsNaN(q.x+q.y+q.z)){heil=false;continue;}
     var l=Lage(q);float v=(l-davor[b][k]).magnitude/dt;if(v>ruck){ruck=v;ruckZeit=t;}weit=Mathf.Max(weit,(q-becken).magnitude);davor[b][k]=l;
    }
    // Hineinwaten, Übergang, Schwimmen, Auftauchen, an Land.
    int jetzt=ende>1.5f?4:zurueck&&!f.Wasser.Schwimmt&&schwamm>0?3:f.Wasser.Mischung>.95f?2:f.Wasser.Mischung>.3f&&!zurueck?1:Wasserreise.Tiefe(f.g,f.p.ort)>.5f&&!zurueck?0:-1;
    if(rate==30&&jetzt>phase){phase=jetzt;for(int s=0;s<2;s++){Blick(held.ort.position+Vector3.up*(jetzt==2?.3f:.85f),.25f,Mathf.Atan2(weg.x,-weg.y)+Mathf.PI/2+.7f+s*.55f,4.4f);Foto("Schwimm_"+name+"_"+jetzt+"_"+s,700,700);}wo+=" "+jetzt+"@"+Z(t);}
    if(i%6==5)yield return null;
   }
   if(alt){ruckVor=ruck;weitVor=weit;}
   bool ok=heil&&schwamm>2&&mix>.95f&&ende>1.9f&&(alt||ruck<=ruckVor*1.15f+.5f&&weit<=weitVor+.05f);if(!ok)fehler++;
   Log((ok?"":"ABWEICHUNG | ")+"SEIDE | Schwimmen "+name+" | "+rate+" Bilder je s | geschwommen "+Z(schwamm)+" s | schnellster Stoffpunkt "+Z(ruck)+" m/s bei "+Z(ruckZeit)+" s | am weitesten vom Becken "+Z(weit)+" m | an Land "+Z(ende)+" s |"+wo);
  }}
  Gewebe.ohneWaten=false;Info("Ende Schwimmen Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
