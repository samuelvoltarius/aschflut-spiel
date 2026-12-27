using UnityEngine;
namespace Aschflut {
// Was der Sieg über die Versunkene Mühle im Dorf verändert. Jede Folge wirkt je Spielstand genau einmal (Weltfolgen.Dorf.cs).
// Gebucht wird erst im Glockenbruch: Im Verlies ruht die Dorfwirtschaft. Solange das Dorf noch nicht wirtschaftet, wird später erneut versucht.
public partial class Fahrt {
 const string MuellerFolge="muehle.odo",MuellerBetrieb="dorf.muehle";
 float muehlenfolgeTakt;
 // Odo hilft in der Dorfmühle, sobald ihn der Betrieb aufgenommen hat.
 public bool MuellerArbeitet=>WeltfolgeErledigt(MuellerFolge);
 public void MuehlenfolgenTick(float dt){
  if(!g.Bruch||probe||!s.muellerDaheim&&s.muehlenErinnerungen==0||(muehlenfolgeTakt-=dt)>0)return;muehlenfolgeTakt=5;
  if(s.muellerDaheim&&!MuellerArbeitet)WeltfolgeFachkraft(MuellerFolge,"Müller Odo","mueller",MuellerBetrieb);
  // Aus der ersten Truhe je höherem Grad kommt Glockenerz in die Dorfschmiede; daraus entstehen Meisterwaffen.
  for(int grad=1;grad<3;grad++)if((s.muehlenErinnerungen>>grad&1)!=0){
   string id="muehle.glockenerz."+grad;if(!WeltfolgeErledigt(id))WeltfolgeWare(id,KettenRegel.Schmiedehof,"glockenerz",1+grad,"Glockenerz aus der Versunkenen Mühle liegt in der Schmiede.");
  }
 }
}
}
