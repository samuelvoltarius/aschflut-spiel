using System;
using System.Collections.Generic;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Die Klassen der gemeinsamen Welt, einzige Stelle für Wahl, Anmeldung, gespeicherte Figuren und die zweite Angriffstaste.
// Name, Farbe und Grundform kommen aus der Klassentafel. Neu freigegeben wird eine Klasse mit einer Zeile in „frei“,
// sobald Server/klassen.py sie kennt. Klassen, die im Spiel fehlen, erscheinen nie, auch nicht als Lücke.
public sealed class Netzklasse {
 public string Kennung,Waffe,Text;
 public string Kunst,Kunsthilfe;public float Weite,Pause; // rechte Maustaste, wie im Einzelspiel: Klassenfähigkeit aus Server/klassen.py
 public bool Kraft;                                       // eigene Klassenkraft mit Stand 0 bis 100
 public Klassenart Art{get;internal set;}
 public string Name=>string.IsNullOrEmpty(Art.Wort)?Art.Name:Art.Wort; // wie in der Charaktererstellung: Magier, Bogenschütze; Art.Name nennt dort nur Magie und Bogen
 public int Stil=>Art.Stil;public int Farbe=>Art.Farbe;
}
public static class Netzklassen {
 static readonly Netzklasse[] frei={
  new Netzklasse{Kennung="magie",Waffe="Sternstab",Text="Fernzauber mit Frost, Licht und Glut.",Kunst="Sturmfessel",Kunsthilfe="Unterbricht den Wächterschlag. 9 m Reichweite. Im Duell verzögert sich die Antwort kurz.",Weite=9,Pause=5},
  new Netzklasse{Kennung="bogen",Waffe="Mondbogen",Text="Abstand halten, in Bewegung bleiben und von weit her treffen.",Kunst="Zwillingspfeil",Kunsthilfe="Zwei Pfeile. Ab 6 m Entfernung treffen sie härter. 13 m Reichweite.",Weite=13,Pause=4},
  new Netzklasse{Kennung="krieger",Waffe="Schwert und Schild",Text="Schwert, Schild und Deckung im Nahkampf.",Kunst="Eisenwacht",Kunsthilfe="Wehrt in den nächsten 2,5 s einen Treffer ab. 2,8 m Reichweite.",Weite=2.8f,Pause=5.5f},
  new Netzklasse{Kennung="glockenhueter",Waffe="Glockenhammer",Text="Langsame, schwere Schläge. Jeder Treffer sammelt Klang.",Kunst="Handglocke",Kunsthilfe="Trifft Gegner vor dir, bremst sie und gibt dir einen Schild. 2,9 m Reichweite.",Weite=2.95f,Pause=5,Kraft=true},
  new Netzklasse{Kennung="wildhueter",Waffe="Speer und Kräutertasche",Text="Nahkampf mit dem Speer. Wolf oder Bär kämpft an deiner Seite.",Kunst="Eisenwacht",Kunsthilfe="Wehrt in den nächsten 2,5 s einen Treffer ab. 2,8 m Reichweite.",Weite=2.8f,Pause=5.5f},
  new Netzklasse{Kennung="flutrufer",Waffe="Schöpfstab",Text="Wasserzauber aus mittlerer Entfernung. Jeder Angriff hebt den Flutstand.",Kunst="Unterströmung",Kunsthilfe="Trifft und bremst dein Ziel, hebt den Flutstand. 8,3 m Reichweite.",Weite=8.3f,Pause=5,Kraft=true},
  new Netzklasse{Kennung="schattenklinge",Waffe="Zwillingsdolche",Text="Schnelle Stiche. Treffer und Ausweichen sammeln Schatten.",Kunst="Nachsetzen",Kunsthilfe="Setzt dem Ziel nach, trifft und bremst es. 2,7 m Reichweite und ein Schritt.",Weite=2.7f,Pause=5,Kraft=true},
  new Netzklasse{Kennung="spielmann",Waffe="Laute und Klinge",Text="Kämpft im Takt. Künste auf den Schlag wirken stärker.",Kunst="Schriller Ton",Kunsthilfe="Trifft Gegner vor dir, bremst sie und gibt dir einen Schild. 2,85 m Reichweite.",Weite=2.85f,Pause=5,Kraft=true}};
 public static readonly Netzklasse[] Alle=Bauen();
 static Netzklasse[] Bauen(){
  var l=new List<Netzklasse>();
  foreach(var k in frei)foreach(var a in Klassentafel.Alle)if(a.Kennung==k.Kennung&&a.Fertig){k.Art=a;l.Add(k);}
  return l.ToArray();
 }
 public static Netzklasse Von(string kennung){foreach(var k in Alle)if(k.Kennung==kennung)return k;return null;}
 public static bool Gilt(string kennung)=>Von(kennung)!=null;
 public static string Name(string kennung)=>Von(kennung)?.Name??"Unbekannte Klasse";
 // Grundform für Bild und Haltung; unbekannt: Stab
 public static int Stil(string kennung)=>Von(kennung)?.Stil??0;
}
public partial class Ablauf {
 Netzklasse EigeneNetzklasse=>Netzklassen.Von(weltprobeRolle)??Netzklassen.Alle[0];
 // Zwei Spalten; darunter der Satz zur gewählten Klasse. Liefert die neue Wahl.
 int NetzKlassenwahl(int wahl,float x,float y,float b,float h){
  var alle=Netzklassen.Alle;const float luecke=8,zeile=46,sprung=zeile+5;float kb=(b-luecke)*.5f;
  for(int i=0;i<alle.Length;i++){
   var k=alle[i];float kx=x+i%2*(kb+luecke),ky=y+i/2*sprung;bool an=i==wahl,hover=u.Bereich(kx,ky,kb,zeile);
   u.Grund(kx,ky,kb,zeile,an?0x392b24:0x100e13,.93f);
   if(an||hover)u.Verlauf(kx,ky,kb,zeile,k.Farbe,an?.2f:.1f,.013f);
   u.Grund(kx,ky,3,zeile,k.Farbe,an?1:.5f);u.Rahmen(kx,ky,kb,zeile,an?Gold:Linie,an?.83f:hover?.75f:.25f);
   u.Wort(k.Name,kx+15,ky+13,17,an?Elfen:Text,1,0,0,1,kb-24);
   u.Wort(k.Waffe,kx+15,ky+34,13,an?Elfen:Grau,0,0,0,1,kb-24);
   if(u.Taste(kx,ky,kb,zeile))wahl=i;
  }
  float ty=y+(alle.Length+1)/2*sprung+3;string t=alle[Mathf.Clamp(wahl,0,alle.Length-1)].Text;
  int g=14;while(g>9&&u.Zeilen(t,b,g)*g*1.3f*u.textSkala>y+h-ty)g--;
  u.Absatz(t,x,ty+g*.6f,b,g,Text,0,1.3f);
  return wahl;
 }
}
}
