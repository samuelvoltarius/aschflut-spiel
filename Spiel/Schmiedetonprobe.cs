using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Schmiedetöne: beide Aufnahmen aus dem gebauten Spiel laden und einen Arbeitsgang in Echtzeit mitzählen.
 // Der Ton läuft ohne --stumm durch die normale Klangsteuerung, die Ausgabe am Gerät steht auf -34 dB.
 // Noch leiser geht nicht: Unter etwa 0,0004 Gesamtlautstärke rechnet Unity eine Stimme gar nicht mehr und die Messung ergibt null.
 // Aufruf ohne --stumm. Exit 0 = je Hammerkontakt und je Abschrecken ein Ton, sonst 2.
 IEnumerator Schmiedetonprobe(){
  AudioListener.volume=.02f;Bereit();ton.stumm=false;
  bool gut=true;
  foreach(var (name,anzahl) in new[]{("BruchAmboss",23680),("BruchAbschrecken",49600)}){
   var c=Resources.Load<AudioClip>("Audio/"+name);
   if(!c){Log("Schmiedeton | ABWEICHUNG | "+name+" fehlt in den Spieldaten");gut=false;continue;}
   c.LoadAudioData();for(int i=0;i<120&&c.loadState==AudioDataLoadState.Loading;i++)yield return null;
   bool ok=c.loadState==AudioDataLoadState.Loaded&&c.samples==anzahl&&c.channels==2&&c.frequency==32000;gut&=ok;
   Log("Schmiedeton | "+(ok?"ok":"ABWEICHUNG")+" | "+name+" | "+c.loadState+" | "+c.samples+" Werte, "+c.channels+" Kanäle, "+c.frequency+" Hz, "+c.length.ToString("F3")+" s | "+c.loadType);
  }
  var f=new Fahrt(0,0,2);f.p.ort=f.g.Nahe(f.g.altar.P,.38f,f.Offen,f.p.ort);Einschiffen(f);
  var w=schmiedewacht;Check(w!=null&&w.SchmiedAktiv,"Schmiede aktiv");
  var quellen=GameObject.Find("Aschflut · Partitur").GetComponents<AudioSource>();var lief=new bool[quellen.Length];
  int leise=0,schlag=0,zisch=0,falsch=0,h0=w.Hammerschlaege,k0=w.Kuehlungen;float amboss=0,wasser=0,start=Time.realtimeSinceStartup;
  // Gemessen wird das Signal, das beim Hörer ankommt, zurückgerechnet auf volle Lautstärke. Alle anderen Quellen
  // sind dafür stummgeschaltet.
  var signal=new float[1024];float ruhe=0;
  bool Zaehle(){
   int amb=0,was=0;
   foreach(var q in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))q.mute=!(q.clip&&(q.clip.name=="BruchAmboss"||q.clip.name=="BruchAbschrecken"));
   for(int i=0;i<quellen.Length;i++){
    var q=quellen[i];string n=q.clip?q.clip.name:"";bool jetzt=q.isPlaying&&(n=="BruchAmboss"||n=="BruchAbschrecken"||n=="BruchSchmiede");
    if(jetzt&&n=="BruchAmboss")amb++;if(jetzt&&n=="BruchAbschrecken")was++;
    if(jetzt&&!lief[i]){if(n=="BruchAmboss")schlag++;else if(n=="BruchAbschrecken")zisch++;else falsch++;}
    lief[i]=jetzt;
   }
   float spitze=0;for(int k=0;k<2;k++){AudioListener.GetOutputData(signal,k);foreach(float x in signal)spitze=Max(spitze,Abs(x)/AudioListener.volume);}
   if(amb>0)amboss=Max(amboss,spitze);else if(was>0)wasser=Max(wasser,spitze);else leise++;
   if(amb+was>0)leise=0;else if(leise>30)ruhe=Max(ruhe,spitze);
   return amb+was>0;
  }
  // Bis zum Abschrecken, danach noch so lange, bis dessen Ton zu Ende ist.
  while(Time.realtimeSinceStartup-start<75&&(w.Kuehlungen==k0||Zaehle())){Bildgang(Min(Time.unscaledDeltaTime,.1f));Zaehle();yield return null;}
  int hs=w.Hammerschlaege-h0,ks=w.Kuehlungen-k0;bool passt=hs>0&&ks==1&&schlag==hs&&zisch==ks&&falsch==0&&amboss>.01f+ruhe&&wasser>.01f+ruhe;gut&=passt;
  Log("Schmiedeton | "+(passt?"ok":"ABWEICHUNG")+" | Arbeitsgang | Hammerkontakte "+hs+", Hammertöne "+schlag+" | Abschrecken "+ks+", Zischtöne "+zisch+" | alter Menüklang "+falsch+" | Signalspitze am Hörer: Amboss "+amboss.ToString("F4")+", Wasser "+wasser.ToString("F4")+", ohne Ton "+ruhe.ToString("F4"));
  ZumTitel();Log("Schmiedeton | Ergebnis | "+(gut?"beide Töne geladen und im Ablauf ausgelöst":"Abweichung"));Application.Quit(gut?0:2);
 }
}
}
