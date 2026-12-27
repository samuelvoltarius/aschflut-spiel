using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Sichtbare Gefährten: dieselben voll ausgestatteten Figuren wie in der gemeinsamen Welt (Netzbild.cs), hier aus der eigenen Gruppe gespeist.
public partial class Fahrt {
 public const int GefaehrtenId=9000;
 // Gefallene kippen auf den Rücken; "um" läuft von 0 (steht) bis 1 (liegt).
 internal Transform GefaehrteKoerper(int id)=>netzBilder.TryGetValue(id,out var e)&&e.spielfigur!=null?e.spielfigur.ort:null;
 public void NetzLiegen(int id,float um){
  if(!netzBilder.TryGetValue(id,out var e)||!e.inhalt)return;
  um=um*um*(3-2*um);var steht=e.art=="held"?Quaternion.Euler(0,180,0):Quaternion.identity;
  e.inhalt.transform.localRotation=steht*Quaternion.Euler(-86*um,0,0);e.inhalt.transform.localPosition=Vector3.up*(.16f*um);
 }
}
public partial class Ablauf {
 NetzFigur[] gefaehrtenFiguren=System.Array.Empty<NetzFigur>();bool gefaehrtenBereit;readonly float[] gefaehrtenLage=new float[Fahrt.Gruppenplaetze];float eigeneLage;
 void GefaehrtenBild(float dt){
  var f=fahrt;if(weltprobeTemporaer||netzkoerperAn||f==null)return;
  // Müller Odo teilt sich die Figurenanzeige mit den Gefährten (Muehle.cs).
  bool mueller=f.s.muellerDaheim&&f.g.Bruch&&!f.probe&&f.g.zones.Length>26&&Vector2.Distance(f.p.ort,f.MuellerOrt(out _))<45;
  var lehrer=f.AusbilderSichtbar();int gaeste=lehrer.Count+(mueller?1:0);
  if(!f.GruppeDa&&gaeste==0){if(gefaehrtenFiguren.Length>0)GefaehrtenBildEnde();return;}
  if(!gefaehrtenBereit){f.NetzAuge=cam;f.NetzbildVorbereiten();gefaehrtenBereit=true;}
  var l=f.s.gruppe;if(gefaehrtenFiguren.Length!=l.Count+gaeste){gefaehrtenFiguren=new NetzFigur[l.Count+gaeste];for(int i=0;i<gefaehrtenFiguren.Length;i++)gefaehrtenFiguren[i]=new NetzFigur();}
  for(int i=0;i<l.Count;i++){
   var c=l[i];var a=Anwaerter.Alle[c.kennung];var n=gefaehrtenFiguren[i];
   n.id=Fahrt.GefaehrtenId+c.kennung;n.name=c.name;n.form=a.Form;n.art="held";n.figurenId=a.Figur;n.waffe=a.Waffe;n.klasse=a.Klasse;n.klassenstufe=Klassenwaffen.StufeNachLevel(f.s.level);n.hp=Max(1,(int)c.hp);n.maxhp=(int)c.max;
   if(n.satz==null||n.satz[0]!=a.Serie+".0")n.satz=new[]{a.Serie+".0",a.Serie+".1",a.Serie+".2"};
   n.x=c.ort.x;n.z=c.ort.y;n.blick=-c.winkel*Rad2Deg;
   n.aktion=c.hp<=0?"ruhe":c.kunst==3?"bau":c.unterwegs?"lauf":c.schlagzeit>0?"schlag":"ruhe";
  }
  if(mueller){var o=f.MuellerOrt(out var blick);var n=gefaehrtenFiguren[l.Count];n.klasse=-1;n.id=Fahrt.GefaehrtenId+90;n.name="Müller Odo";n.form="m";n.art="bewohner";n.beruf="feld";n.hp=n.maxhp=100;n.x=o.x;n.z=o.y;n.blick=Fahrt.Bewohnerblick(blick);n.aktion="ruhe";}
  for(int i=0;i<lehrer.Count;i++)f.AusbilderFigur(gefaehrtenFiguren[l.Count+gaeste-1-i],lehrer[i]);
  f.NetzbildAktualisieren(gefaehrtenFiguren,int.MinValue,dt);
  foreach(var c in l){float w=gefaehrtenLage[c.platz]=MoveTowards(gefaehrtenLage[c.platz],c.hp<=0?1:0,dt*(c.hp<=0?1.9f:1.3f));f.NetzLiegen(Fahrt.GefaehrtenId+c.kennung,w);}
 }
 // Eigene Figur liegt, solange die Gefährten weiterkämpfen.
 void EigeneLage(float dt){
  eigeneLage=fahrt.Liegend?MoveTowards(eigeneLage,1,dt*1.9f):fahrt.p.hp>0?MoveTowards(eigeneLage,0,dt*1.5f):0;
  if(eigeneLage<=0||held==null)return;float um=eigeneLage*eigeneLage*(3-2*eigeneLage);
  held.ort.rotation*=Quaternion.Euler(-86*um,0,0);held.ort.position+=Vector3.up*(.16f*um);
 }
 void GefaehrtenBildEnde(){fahrt?.NetzbildLoeschen();gefaehrtenFiguren=System.Array.Empty<NetzFigur>();gefaehrtenBereit=false;for(int i=0;i<gefaehrtenLage.Length;i++)gefaehrtenLage[i]=0;}
}
}
