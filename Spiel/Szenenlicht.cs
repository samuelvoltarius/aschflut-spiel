using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Einzelne Lichter einer Einstellung: Leuchtpfeil, Licht an der Stabspitze, fernes Feuer. Gezeichnet mit den vorhandenen
// Funken (Buehne/Lichtschrift.cs), deshalb ohne eigenen Shader und ohne eigene Szenenlampe.
public sealed class Szenenlicht {
 public Vector3 von,nach;                 // Weltkoordinaten
 public int boot=-1;                      // hängt als Hecklaterne an diesem Boot der Einstellung
 public bool amGriff;                     // hängt an der Waffe der eigenen Figur
 public float bogen,ab,dauer=1e6f,ein=.25f,aus=.5f; // Scheitelhöhe der Flugbahn, Beginn, Dauer, weich ein und aus
 public int farbe=0xffa040;public float gross=.3f,kraft=6,weit=6,schweif; // Schein in Metern, Licht auf der Umgebung, Schweif in Sekunden
}
public partial class Ablauf {
 void SzenenLichter(Einstellung e){
   foreach(var l in e.lichter){
     float t=szenenZeit-l.ab;if(t<0||t>l.dauer)continue;
     float k=SmoothStep(0,1,t/Max(.01f,l.ein))*SmoothStep(0,1,(l.dauer-t)/Max(.01f,l.aus));k*=.93f+.07f*Sin(szenenUhr*11+l.von.x);
     Vector3 Ort(float z){if(l.amGriff)return held.zeichen.punkt;if(l.boot>=0)return szenenboote[l.boot].Licht;float u=Clamp01(z/l.dauer);return Vector3.Lerp(l.von,l.nach,u)+Vector3.up*(l.bogen*4*u*(1-u));}
     var p=Ort(t);
     if(l.schweif>0)for(int i=0;i<6;i++){float a=Max(0,t-l.schweif*i/6),b=Max(0,t-l.schweif*(i+1)/6);if(a>b)funkeln.Strahl(Ort(b),Ort(a),l.farbe,1.6f*k*(1-i/6f),l.gross*.32f*(1-i/7f));}
     funkeln.Punkt(p,l.gross,l.farbe,2.2f*k);funkeln.Punkt(p,l.gross*.35f,0xfff2d8,2.6f*k);
     if(l.kraft>0&&funkeln.leuchten.Count<6){var f=Daten.Farbe(l.farbe).linear;funkeln.leuchten.Add(new Lichtschrift.Leuchte{ort=p,weit=l.weit,kraft=new Vector3(f.r,f.g,f.b)*(l.kraft*k)});}
   }
 }
}
}
