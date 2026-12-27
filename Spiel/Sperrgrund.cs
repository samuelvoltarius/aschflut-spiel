using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// D00.13 · Wer trotz Laufeingabe hängen bleibt, erfährt, was dort blockiert.
// Dieselben Prüfungen wie Gebiet.Frei, in derselben Reihenfolge; die Bewegung selbst ändert sich nicht.
public sealed partial class Gebiet {
 internal string SperreAm(Vector2 p,float r,bool offen){
   if(karst!=null&&karst.Drin(p))return karst.Frei(p,r)?null:"Hier ist die Höhlenwand.";
   if(!StammFrei(p,r))return "Ein umgestürzter Baum versperrt den Weg.";
   if(WeltFrei(p,r,offen))return null;
   if(hochwasser&&Abs(p.x)<2.7f&&p.y>12&&p.y<22.5f)return "Der Hauptstollen steht unter Wasser. Der Seitenstollen im Westen ist offen.";
   if(!offen&&Tor(p,r))return Muehle?"Das Wehrtor hängt am Wehrrad in der Radkammer.":Bruch?"Der Nordpass öffnet sich erst nach beiden Siegeln.":"Dieses Tor ist noch verschlossen.";
   bool feuer=FeuerBegehbar(p,r);
   if(!SiedlungFrei(p,r))return "Ein Gebäude steht im Weg.";
   if(!feuer)foreach(var s in obstacles)if((s.P-p).sqrMagnitude<(r+s.r)*(r+s.r))return "Ein Hindernis steht im Weg.";
   if(BewegungsBreite(p,r,true)<r+.135f&&!InselOffen(p,r))return "Hier endet der begehbare Boden. "+TasteWege;
   if(!feuer&&feld.Luft(p)<r+.011f)return "Fels oder Dickicht versperrt den Weg.";
   return Frei(p,r,offen,true)?null:"Hier geht es nicht weiter.";
 }
 internal static string TasteWege="Die Karte zeigt die Wege.";
}
public partial class Fahrt {
 public const float SperrZeit=.7f,SperrPause=8;
 float sperrDauer,sperrMeldung=-100;
 public string SperrGrund {get;private set;}
 // gewollt: verlangte Strecke dieses Takts. Abgleiten entlang einer Wand zählt nicht als Hängenbleiben.
 void SperrTakt(Vector2 vor,Vector2 gewollt,float dt){
   if(k.zeit<sperrMeldung)sperrMeldung=-100;
   if(probe||p.schub>0||Reitet||Sprung.Aktiv||Wasser.Schwimmt||k.gefahr>0||gewollt.magnitude<.002f||
      Vector2.Distance(vor,p.ort)>gewollt.magnitude*.15f){sperrDauer=0;return;}
   if((sperrDauer+=dt)<SperrZeit||k.zeit-sperrMeldung<SperrPause)return;
   sperrMeldung=k.zeit;var dir=gewollt.normalized;string grund=null;
   float fuss=g.HoeheSpieler(p.ort);
   foreach(var x in platzNah)if((x.Begrenze(p.ort,dir*.15f,fuss)-dir*.15f).sqrMagnitude>1e-6f){grund=x.lang?"Ein Tier oder Karren steht im Weg.":"Jemand steht im Weg.";break;}
   for(float d=.05f;grund==null&&d<=.6f;d+=.05f)grund=g.SperreAm(p.ort+dir*d,.341f,Offen);
   SperrGrund=grund??"Hier geht es nicht weiter.";Sage(SperrGrund);
 }
}
}
