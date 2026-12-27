using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
// Standortsuche für die Bühne der Charaktererstellung: rund um den Teich im Glockenbruch je Uferstelle ein Bild,
// Figur knöcheltief im Wasser, --tiefe Meter, --stellen Nummern, --schraeg Blick in Grad gegen die Teichmitte, --uhr Weltzeit.
public partial class Ablauf {
 IEnumerator Erstellorte(){
   Bereit();ZumTitel();yield return null;
   ErWelt(2,0,null);yield return null;var g=fahrt.g;float tief=float.Parse(Arg("--tiefe","0.1"),System.Globalization.CultureInfo.InvariantCulture);
   var teich=new Vector2(76,64);
   var stellen=System.Array.ConvertAll(Arg("--stellen","0,1,2,3,4,5,21,22,23").Split(','),int.Parse);var schraeg=System.Array.ConvertAll(Arg("--schraeg","0").Split(','),int.Parse);float uhr=float.Parse(Arg("--uhr","684"));
   foreach(int a in stellen)foreach(int grad in schraeg){
     var d=Fahrt.Richtung(a*PI/12);float r=1;while(r<26&&Wasserreise.Tiefe(g,teich+d*r)>.02f)r+=.1f;if(r>=26)continue;
     // Knöcheltief vor dem Schilfgürtel, Kamera über dem Wasser: --tiefe Meter am Standort.
     float t=0;while(t<9&&Wasserreise.Tiefe(g,teich+d*(r-t))<tief)t+=.05f;var p=teich+d*(r-t);
     float yaw=Fahrt.Winkel(-d)+grad*Deg2Rad;Log($"Ufer {a:00} {p} Blick {yaw:0.000} Abstand {t:0.0} Tiefe {Wasserreise.Tiefe(g,p):0.00} vor der Kamera {Wasserreise.Tiefe(g,p-d*3):0.00}");
     erWinkelZiel=yaw;erNeigZiel=.03f;erWeiteZiel=1.25f;erSpringt=true;erVersatz=0;erBlick=g.Szene(p,.95f*groesse);
     for(int i=0;i<3;i++){if(Flag("--nebel"))erKlar=0;ErTick(1/30f,uhr,p,yaw);yield return null;}
     u.Anfang(1440,900,true);Foto($"ufer-{a:00}{grad:+0;-0;+0}",640,400);
   }
   ZumTitel();yield return null;Log("Erstellorte OK");Application.Quit(0);
 }
}
}
