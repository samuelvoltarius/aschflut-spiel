using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Werkroutinen der Schmiedewacht: Abschrecken, Halt bei Gefahr und Regen, Vespers Bündel, Ausweichen.
 IEnumerator Werkprobe(){
   Bereit();ZumTitel();Bildgang();
   int nr=Clamp(int.Parse(Arg("--person","0")),0,2);
   yield return Beleg("Titel");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));yield return Beleg("Auswahl");
   Prueftaste(KeyCode.Return);yield return Beleg("Start");
   var f=fahrt;var w=schmiedewacht;
   Check(f!=null&&f.g.Bruch&&Frei,"Demo spielbereit");
   Check(w!=null&&w.SchmiedAktiv&&w.RatBereit,"Schmiedewacht aktiv");
   void Setze(Vector2 p){
      f.Stopp();f.p.unterwegs=false;f.k.gefahr=0;f.k.heimkehr=0;f.p.ort=p;
      InsBild(.04f,true);
   }
   Setze(f.g.Nahe(f.g.altar.P,.38f,f.Offen,f.p.ort));
   Check(Vector2.Distance(f.p.ort,w.AmbossWelt)>1.5f&&Vector2.Distance(f.p.ort,w.RatHeim)>3.4f,"Spielerin abseits");
   // 1. Schmied erreicht Abschrecken (Abschnitt 5) und taucht ein: Dampf wird gezählt.
   bool sahKuehlen=false;
   for(int i=0;i<1400&&!sahKuehlen;i++){
      Bildgang(.05f);
      sahKuehlen=w.SchmiedZustand==5&&w.Kuehlungen>0;
      if(i%20==19)yield return null;
   }
   Log(w.Befund);
   Check(sahKuehlen,"Schmied löscht das Werkstück ab");
   // 2. Gefahr hält ihn an, nach Entwarnung arbeitet er weiter (Schlagzähler muss wieder steigen).
   bool schlug=false;
   for(int i=0;i<1400&&!(schlug=w.SchmiedZustand==3&&w.Hammerschlaege>0);i++){
      Bildgang(.05f);
      if(i%20==19)yield return null;
   }
   Check(schlug,"Schmied schmiedet wieder");
   // Gefahr entsteht echt: Verfolge() setzt k.gefahr jeden Schritt neu, ein geschriebener Wert würde sofort überschrieben.
   var feind=f.Stelle(0,f.p.ort+new Vector2(3f,0),0);
   void Reize(){feind.reiz=true;feind.starr=9f;}
   Reize();
   for(int i=0;i<60&&!w.SchmiedHaelt;i++){Reize();Bildgang(.05f);}
   Check(f.k.gefahr>0,"Gefahr ist für den Schmied beobachtbar");
   Check(w.SchmiedHaelt,"Schmied hält bei Gefahr an");
   int hitsH=w.Hammerschlaege,zustH=w.SchmiedZustand;var smH=w.SchmiedWelt;
   for(int i=0;i<60;i++){Reize();Bildgang(.05f);}
   Check(w.Hammerschlaege==hitsH&&w.SchmiedZustand==zustH&&Vector2.Distance(w.SchmiedWelt,smH)<.02f,"Schmied bleibt in Gefahr stehen");
   f.k.gegner.Remove(feind);f.k.gefahr=0;
   bool weiter=false;
   for(int i=0;i<400&&!weiter;i++){
      Bildgang(.05f);
      weiter=!w.SchmiedHaelt&&(w.Hammerschlaege>hitsH||w.SchmiedZustand!=zustH||Vector2.Distance(w.SchmiedWelt,smH)>.05f);
      if(i%20==19)yield return null;
   }
   Check(weiter,"Schmied nimmt die Arbeit nach Entwarnung wieder auf");
   // 3. Regen hält ihn ebenfalls an.
   w.RegenTest=.8f;
   for(int i=0;i<60&&!w.SchmiedHaelt;i++)Bildgang(.05f);
   Check(w.SchmiedHaelt,"Schmied wartet im Regen");
   w.RegenTest=-1;
   for(int i=0;i<30&&w.SchmiedHaelt;i++)Bildgang(.05f);
   Check(!w.SchmiedHaelt,"Schmied arbeitet nach dem Regen");
   // 4. Vesper trägt das Bündel zu einer Kiste und sortiert dort.
   Check(w.RatWerkBereit&&w.BuendelFigur!=null,"Vesper hat Ablage, Kisten und Bündel");
   // Zählt einen weiteren vollständigen Zyklus ab dem jetzigen Stand; Vesper kann schon früher sortiert haben.
   int sort0=w.RatSortierungen;
   var b0=w.BuendelFigur.position;float bWeg=0;bool trug=false;
   for(int i=0;i<1600&&w.RatSortierungen==sort0;i++){
      Bildgang(.05f);
      bWeg=Max(bWeg,Vector3.Distance(w.BuendelFigur.position,b0));
      trug|=w.RatTraegt;
      if(i%20==19)yield return null;
   }
   Check(trug&&w.RatSortierungen>sort0&&bWeg>.5f,"Vesper holt das Bündel und sortiert an der Kiste");
   // 5. Spielerin steht auf dem Platz des Schmieds: er weicht aus.
   Setze(w.SchmiedWelt);
   for(int i=0;i<30;i++)Bildgang(.05f);
   Check(Vector2.Distance(w.SchmiedWelt,f.p.ort)>.3f,"Schmied weicht der Spielerin aus");
   Log("Werkprobe OK "+nr+" · "+w.Befund.Replace('\n',' '));
   ZumTitel();Bildgang();yield return null;
   Application.Quit(0);
 }
}
}
