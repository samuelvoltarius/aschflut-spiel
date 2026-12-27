using System;
using UnityEngine;
namespace Aschflut {
// Eigenes Aussehen in der gemeinsamen Welt: Der Beitritt schickt die gestalt einer eigenen Figur mit, der Server prüft sie
// (Server/gestalt.py) und gibt sie mit jeder Figur weiter. Nur Bild: Treffer, Wege und Reichweiten kennen sie nicht.
public partial class Fahrt {
 // Fremde Angaben gelten nur, wenn sie jede Grenze einhalten; sonst zeigt der Client die Vorlage.
 internal static Eigenfigur NetzGestalt(NetzFigur n){if(Feuerleute.Von(n) is Feuerperson a)return a.p.gestalt;var g=n?.gestalt;return n==null||n.art!="held"||g==null||g.Leer||g.Fehler()!=null?null:g;}
 void NetzGestaltAnlegen(NetzPaket p,Eigenfigur g){
  var person=p.person;if(g==null&&person.gestalt==null)return;
  person.Gestalten(g,NetzAuge);p.falk?.Gestalten(g);p.falkSatz?.Tracht(g?.tracht??0);
  person.farbe=g!=null&&g.tracht>0?g.tracht-1:person.id;person.Satzfarbe();
 }
 // Ferne Figuren sind einfache Netze ohne Formfeld: Höhe und Breite des Volks genügen dort.
 static Vector3 NetzFernmass(Eigenfigur g,bool mann){
  if(g==null)return Vector3.one;var m=Formfeld.Von(g,mann);float breit=(m.schulter+m.taille+m.huefte)/3*g.Mass;return new Vector3(breit,Formfeld.HoeheVon(m)*g.Mass,breit);
 }
 static float NetzHoehe(NetzFigur n){var g=NetzGestalt(n);return g==null?1:Formfeld.HoeheVon(Formfeld.Von(g,n.form=="m"))*g.Mass;}
}
public partial class Ablauf {
 // Auf der Seite „Gemeinsame Welt“ wählbar: das Aussehen einer eigenen Figur von diesem Gerät. -1 = Erscheinung aus der Auswahl.
 int netzTitelEigen=-1;
 void NetzTitelEigenWeiter(){
  EigeneLesen();for(int i=1;i<=eigene.Length+1;i++){int k=netzTitelEigen+i;if(k>=eigene.Length)break;if(eigene[k]?.gestalt!=null&&!eigene[k].gestalt.Leer){netzTitelEigen=k;netzTitelFigur=Spielstand.Vorlage(eigene[k]);if(netzTitelName=="")netzTitelName=eigene[k].gestalt.name;return;}}
  netzTitelEigen=-1;
 }
 Eigenfigur NetzTitelGestalt()=>netzTitelEigen>=0&&netzTitelEigen<eigene.Length?eigene[netzTitelEigen]?.gestalt:null;
}
}
