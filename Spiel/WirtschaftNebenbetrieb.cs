using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 public Weidewirtschaft WirtschaftWeide=>Wirtschaft?.weide;
 public Ortsbild WirtschaftOrtsbild=>Wirtschaft?.ortsbild;
 void WirtschaftNebenbetriebeVerbinden(){
  var d=Wirtschaft;if(d?.buch==null)return;
  if(d.weide!=null&&!string.IsNullOrEmpty(d.weide.Name)){d.weide.Lager=new WeideLagerOrtswirtschaft(d.buch,"dorf.hof");if(g.Bruch){var ort=d.buch.OrtDaten(0);bool nah=ort!=null&&ort.Wasser>=Weidewirtschaft.WasserMin&&WeideNaturquelle(new Vector2(d.weide.X,d.weide.Z));if(d.weide.WasserNah!=nah){d.weide.WasserNah=nah;geaendert=true;}}}
  if(d.ortsbild==null||string.IsNullOrEmpty(d.ortsbild.Ortsname))d.ortsbild=Ortsbild.Fortschreiben(d.buch,0,null);
  d.buch.NachSchritt=WirtschaftFolgeTakt;
 }
 void WirtschaftFolgeTakt(int takt){
  var d=Wirtschaft;if(d?.buch==null)return;
  if(d.weide!=null&&!string.IsNullOrEmpty(d.weide.Name)){
    if(d.weide.Takt!=takt-1){d.weide.Grund="taktabweichung";return;}
    var ort=d.buch.OrtDaten(0);if(g.Bruch&&d.weideEigentuemer=="dorf.hof"&&ort!=null)d.weide.WasserNah=ort.Wasser>=Weidewirtschaft.WasserMin&&WeideNaturquelle(new Vector2(d.weide.X,d.weide.Z));d.weide.Wetter(ort);d.weide.Voranschreiten(Weidewirtschaft.SchrittSek);if(takt%Ortswirtschaft.StundenTag==0)WeideUnterhaltTick();
  }
  if(takt%Ortswirtschaft.StundenTag==0){d.ortsbild=Ortsbild.Fortschreiben(d.buch,0,d.ortsbild);SiedlungsTag();}
 }
 public bool WirtschaftBauholzKaufen(){var d=Wirtschaft;if(d?.buch==null||!MarktOrt(0)||k.gefahr>0||(p.ort-MarktPosition(0)).sqrMagnitude>64)return false;
   bool ok=d.buch.SpielKauf("spieler","dorf.baecker","holz",1,ref Markt.muenzen);if(ok)geaendert=true;return ok;}
 public bool WirtschaftMilchMarkt(bool kaufen){var d=Wirtschaft;if(d?.buch==null||!MarktOrt(0)||k.gefahr>0||(p.ort-MarktPosition(0)).sqrMagnitude>64)return false;
   bool ok=kaufen?d.buch.SpielKauf("spieler","dorf.hof","milch",1,ref Markt.muenzen):d.buch.SpielVerkauf("spieler","dorf.hof","milch",1,ref Markt.muenzen);
   if(ok)geaendert=true;return ok;
 }
}
}
