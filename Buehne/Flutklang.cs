using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Lage der Flut für Ton und jeden anderen, der darauf hören will.
// rest: Sekunden, bis das Wasser hier ankommt (0 = es ist da). vorlauf: so lange vorher beginnt sie hörbar zu werden.
// stand: 0..1, wie hoch und nah das Wasser nach der Ankunft steht. kraft: Lautstärke der ganzen Folge.
public struct Flutlage {
 public bool da;public float rest,vorlauf,stand,kraft;public Vector2? von;
 public static Flutlage Naht(float rest,float vorlauf,float stand=0,float kraft=1,Vector2? von=null)=>new Flutlage{da=rest<vorlauf,rest=Max(0,rest),vorlauf=Max(.5f,vorlauf),stand=Clamp01(stand),kraft=Clamp01(kraft),von=von};
}
// O71: Die nahende Flut ist zu hören, bevor man sie sieht. Reine Rechnung: fernes Grollen, dann die Glocke,
// dann verstummen Vögel, Grillen und Dorf, zuletzt kommt das Wasser.
public static class Flutklang {
 public const float Vorlauf=90,GlockeAb=.20f,StilleAb=.36f,StilleBis=.52f,WasserAb=.62f;
 public static float U(Flutlage l)=>!l.da?0:Clamp01(1-l.rest/l.vorlauf);
 public static float Wasser(Flutlage l){float u=U(l);return l.kraft*(.82f*Pow(InverseLerp(WasserAb,1,u),1.7f)+(u>=1?.18f*l.stand:0));}
 public static float Grollen(Flutlage l){float u=U(l);return u<=0?0:l.kraft*(.10f*Min(1,u*25)+.90f*Pow(u,2.1f))*(u>=1?1-.45f*l.stand:1);}
 public static float Leben(Flutlage l){float u=U(l);return 1-Min(1,l.kraft*1.6f)*SmoothStep(0,1,InverseLerp(StilleAb,StilleBis,u));}
 // Abstand der Glockenschläge in s, 0 = sie schweigt. Kurze Vorläufe läuten entsprechend enger. Hohes Wasser nimmt ihr die Stimme.
 public static float Glocke(Flutlage l){float u=U(l);return u<GlockeAb||u>=1&&l.stand>.45f?0:Max(2.1f,Lerp(8.5f,3.2f,InverseLerp(GlockeAb,.95f,u))*Min(1,l.vorlauf/60));}
}
public partial class Fahrt {
 // Anschluss für ein Ereignis der Welt: Wer die Flut kommen lässt (eigene Uhr oder Server), setzt diese Quelle.
 // Ton, Musik und Tiere richten sich danach. Keine Quelle, keine Flut: Es gibt keinen falschen Alarm.
 [System.NonSerialized]public System.Func<Flutlage> FlutQuelle;
 public Flutlage FlutJetzt(){
  if(FlutQuelle!=null)return FlutQuelle();
  // Meer: Das Hochwasser schlägt bei 16,2 s jedes Umlaufs zu (Begegnungen.cs), die Bahnen treffen bis 3,5 s später.
  if(g.Meer&&k.gefahr>0&&!k.gewonnen&&(k.anker>=1&&k.anker<=5||k.anker==8||k.anker==9)){
   float t=k.Bild%44;if(t<18.3f)return Flutlage.Naht(18.3f-t,16,0,.6f);if(t<25)return Flutlage.Naht(0,16,.5f*(1-InverseLerp(20,25,t)),.6f*(1-SmoothStep(0,1,InverseLerp(20,25,t))));
  }
  return default;
 }
}
public partial class Ablauf {
 // In Szenen kommt die Flut aus den Einstellungen: Der Ton setzt in den trockenen Bildern davor ein.
 Flutlage FlutImSpiel(){
  if(szene==null)return fahrt==null?default:fahrt.FlutJetzt();
  bool Nass(Einstellung e)=>!float.IsNaN(e.flutVon);bool Ruhig(Einstellung e)=>!e.leer&&e.titel==null&&Max(e.flutVon,float.IsNaN(e.flutBis)?e.flutVon:e.flutBis)<Wasserreise.Pegel+.13f;
  var jetzt=Szenenbild;if(jetzt==null)return default;
  if(Nass(jetzt))return Ruhig(jetzt)?Flutlage.Naht(0,5,0,.10f):Flutlage.Naht(0,5,.35f+.3f*Clamp01(szenenZeit/Max(.1f,jetzt.dauer)),jetzt.titel!=null?.5f:jetzt.leer?1:.8f);
  float rest=jetzt.dauer-szenenZeit,vor=szenenZeit;int n=szenenNr+1;
  while(n<szene.bilder.Count&&!Nass(szene.bilder[n])&&szene.bilder[n].teil==jetzt.teil)rest+=szene.bilder[n++].dauer;
  if(n>=szene.bilder.Count||szene.bilder[n].teil!=jetzt.teil||Ruhig(szene.bilder[n]))return default;
  for(int i=szenenNr-1;i>=0&&!Nass(szene.bilder[i])&&szene.bilder[i].teil==jetzt.teil;i--)vor+=szene.bilder[i].dauer;
  return Flutlage.Naht(rest,Min(14,rest+vor+.01f));
 }
}
}
