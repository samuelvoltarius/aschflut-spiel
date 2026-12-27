using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // O90: Liegt der Stoff im Sattel auf dem Tier, oder geht er hindurch? Beide Tiere, Stand und Trab, ohne und mit
 // Auflage im selben Lauf. Aufruf: --seidenprobe --reiten. Bilder nur als ganze Figur mit Tier.
 IEnumerator Reitstoffprobe(int profil,System.Action<string> Info){
  var c=CultureInfo.InvariantCulture;int fehler=0;string Mm(float x)=>(x*1000).ToString("F0",c);
  var f=new Fahrt(profil,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);InsBild(.016f,true);
  for(int i=0;i<20;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%6==5)yield return null;}
  f.ReitOrtSichern();
  if(!f.k.reittierBekannt){Log("ABWEICHUNG | SEIDE | kein Reittier am Ort");Application.Quit(2);yield break;}
  // Offener, ebener Platz ohne Wasser, Platz für das zweite Tier sieben Meter daneben.
  var mitte=f.p.ort;
  for(int i=0;i<6000;i++){
   var q=mitte+Fahrt.Richtung(i*2.39996f)*(.7f*Mathf.Sqrt(i));if(!f.g.Frei(q,1.5f,f.Offen)||Wasserreise.Tiefe(f.g,q)>.05f)continue;
   float h=f.g.Hoehe(q);bool eben=true;for(int k=0;k<24&&eben;k++){var u=q+Fahrt.Richtung(k*Mathf.PI/4)*(1.6f+k/8*1.6f);eben=f.g.Frei(u,1.1f,f.Offen)&&Mathf.Abs(f.g.Hoehe(u)-h)<.6f;}
   var z=q+Fahrt.Richtung(f.k.reittierWinkel+Mathf.PI*.5f)*7;if(!eben||!f.g.Frei(z,1.2f,f.Offen))continue;
   mitte=q;break;
  }
  for(int tier=0;tier<2;tier++){
   if(tier>0)f.k.reittierArt=1-f.k.reittierArt;
   f.k.reittierOrt=mitte;f.k.reittierOrt2=mitte+Fahrt.Richtung(f.k.reittierWinkel+Mathf.PI*.5f)*7;f.Stopp();f.p.ort=mitte+Fahrt.Richtung(0)*2;
   for(int i=0;i<8;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%6==5)yield return null;}
   string art="Tier"+f.k.reittierArt;
   for(int i=0;i<8&&!f.Reitet;i++){var q=f.k.reittierOrt+Fahrt.Richtung(f.k.reittierWinkel+Mathf.PI*.5f+i*Mathf.PI/4)*1.35f;if(!f.g.Frei(q,.36f,f.Offen))continue;f.Stopp();f.p.ort=q;f.k.gegner.Clear();f.k.gefahr=0;Bildgang(.04f);f.ReitInteraktion();}
   if(!f.Reitet){fehler++;Log("ABWEICHUNG | SEIDE | "+art+" nicht aufgesessen");continue;}
   for(int i=0;i<100&&f.ReitBlend<1;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%6==5)yield return null;}
   foreach(bool alt in new[]{true,false}){
    // Beide Fassungen beginnen am selben Platz, sonst sind die Bilder nicht vergleichbar.
    f.k.reittierOrt=f.p.ort=mitte;InsBild(.016f,true);
    Gewebe.tierFrei=alt;string name=art+"_"+(alt?"vorher":"nachher");int zahlS=0,zahlT=0,kapseln=0;float tiefS=0,tiefT=0;string wo="-";
    for(int i=0;i<190;i++){
     f.k.gegner.Clear();f.k.gefahr=0;bool trab=i>=130;
     if(trab){f.ReitSchritt(1/30f,Fahrt.Richtung(f.k.reittierWinkel),false);InsBild(1/30f);}else Bildgang(1/30f);
     // Die ersten drei Sekunden gehören dem Aufsitzen und dem Fallen des Stoffs.
     if(i>=90){kapseln=held.gewebe.ImTier(out int n,out float tief);if(tief>Mathf.Max(tiefS,tiefT))wo=Gewebe.tierWo;if(trab){zahlT=Mathf.Max(zahlT,n);tiefT=Mathf.Max(tiefT,tief);}else{zahlS=Mathf.Max(zahlS,n);tiefS=Mathf.Max(tiefS,tief);}}
     if(i==40||i==129||i==165||i==189){
      film.druck=null; // ohne Anzeige, damit nichts vor der Figur steht
      for(int s=0;s<4;s++){ProbenBlick(f,held.ort.position+Vector3.up*.55f,.12f,held.ort.eulerAngles.y*Mathf.Deg2Rad+.5f+s*Mathf.PI/2,5.4f,Info);Foto("Reit_"+name+"_"+i.ToString("D3")+"_"+s,700,700);}film.druck=u;
     }
     if(i%6==5)yield return null;
    }
    // Ohne Kapseln, ohne Stoff oder ohne Sitz gilt die Messung nicht.
    bool gilt=f.Reitet&&kapseln>0&&held.gewebe.bahnen.Any(b=>b.aktiv),ok=gilt&&(alt||tiefS<.02f&&tiefT<.03f);if(!ok)fehler++;
    Log((ok?"":"ABWEICHUNG | ")+"SEIDE | Reiten "+name+" | Kapseln "+kapseln+" | Punkte im Tier: Stand "+zahlS+" bis "+Mm(tiefS)+" mm | Trab "+zahlT+" bis "+Mm(tiefT)+" mm | tiefster Punkt "+wo+(gilt?"":" | UNGÜLTIG"));
    for(int i=0;i<240&&f.ReitTempo.magnitude>.1f;i++){f.k.gegner.Clear();f.ReitSchritt(1/30f,Vector2.zero,false);InsBild(1/30f);}
   }
   f.ReitInteraktion();for(int i=0;i<110&&f.Reitet;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%6==5)yield return null;}
  }
  Gewebe.tierFrei=false;Info("Ende Reiten Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
