using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Eigene Kampfbewegungen der neuen Klassen an der Spielfigur (O70). Die Zeiten bleiben die des Kampfes: p.aktion, p.frei, p.ausklang.
// Bisher nur der Flutrufer: Er trägt den Magierstab als Platzhalter, dessen Maße zum Schöpfstab passen.
// Glockenhüter und Wildhüter folgen, sobald ihre Waffen im Spiel sind.
public partial class Ablauf {
 float klassenruhe=9;
 static string KlassenArt(int klasse,Wanderin p){
  if(klasse!=Flutlehre.Klasse||p.kunst<0)return null;
  return p.kunst switch{0=>p.stufe==0?"schoepfen3":p.stufe==1?"schoepfen1":"schoepfen2",1=>"unterstroemung",2=>"strudel",3=>"sturzwelle",4=>"wassermantel",5=>"springflut",_=>null};
 }
 // Vor der Pose rufen. marke: genau der Augenblick der Wirkung, ohne Zeitfortschritt.
 void KlassenbewegungFuehren(Wanderin p,float dt,bool marke){
  var f=fahrt;var rig=held.rig;string art=Leben.An&&!stabInHand?KlassenArt(f.AktiveKampfklasse,p):null;var s=rig.schlag;
  if(art==null&&s==null)return;
  if(s==null)rig.schlag=s=new Hammerkampf{gewicht=0};
  if(art!=null){
   if(s.gewicht<=0)klassenruhe=0;
   s.art=art;s.u=marke?1:Hammerkampf.U(p.aktion,p.frei,p.ausklang);klassenruhe=0;
   // Einblenden schneller als das Ausholen, damit der Treffer immer voll sitzt.
   s.gewicht=marke?1:Min(1,Max(s.gewicht,p.aktion>=p.frei?1:0)+dt/Max(.05f,p.frei*.45f));
  }else{klassenruhe+=dt;s.u=Min(2,s.u+dt*2);s.gewicht=Max(0,s.gewicht-dt/.22f);}
  if(rig.schwimmAnteil>.001f||p.schub>0||p.hp<=0)s.gewicht=0;
  float stand=f.Sprung.Aktiv||p.tempo>.15f?0:1;s.beine=marke?s.beine:MoveTowards(s.beine,stand,dt*7);
 }
}
}
