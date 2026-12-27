using System;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Klassenkünste (Tasten 1 bis 4) und Rollenkünste (5 bis 8) der gemeinsamen Welt, auf denselben Tasten wie im Einzelspiel; 9 wählt den nächsten Gefährten, 0 öffnet das Tier des Wildhüters.
// Namen, Fokus, Reichweite und Pausen kommen vom Server
// („wege“, „wegstand“). Er allein prüft Ziel, Fokus und Pause; die Leiste zeigt nur seinen letzten Stand weiter.
public partial class Ablauf {
 [Serializable] sealed class NetzKunstplatz{public string name,text;public float fokus,pause,weite;public bool freund;}
 [Serializable] sealed class NetzKuenste{public string rolle,rollenname;public NetzKunstplatz[] rollenkuenste,klassenkuenste;}
 [Serializable] sealed class NetzKunststand{public float fokus=-1,fokusMax,fluss,schild;public float[] rolle,kunst;}
 const string NetzHeiler="Heiler";const float KunstBreite=112,KunstHoehe=42,KunstLuecke=5;
 NetzKuenste netzKuenste;NetzKunststand netzFokus;float netzFokusAb;bool netzKuensteGefragt;
 void NetzKuensteLoeschen(){netzKuenste=null;netzFokus=null;netzKuensteGefragt=false;NetzWegeLoeschen();}
 // Liest nur mit: Netzklassen.cs braucht dieselben Nachrichten für die Klassenkraft.
 void NetzKuensteMeldung(string typ,string json){
  if(typ=="wege"){NetzWegeLesen(json);NetzTierartenLesen(json);var k=JsonUtility.FromJson<NetzKuenste>(json);if(k?.rollenkuenste?.Length==4&&k.klassenkuenste?.Length==4)netzKuenste=k;}
  else if(typ=="wegstand"){var s=JsonUtility.FromJson<NetzKunststand>(json);if(s!=null&&s.fokus>=0&&s.fokusMax>0&&s.rolle?.Length==4&&s.kunst?.Length==4){netzFokus=s;netzFokusAb=Time.unscaledTime;}}
 }
 // Klassen mit eigener Kraft fragen schon in NetzKraftTick.
 void NetzKuensteTick(){if(netzKuensteGefragt||EigeneNetzklasse.Kraft||!HilfeFrei)return;netzKuensteGefragt=true;HilfeSende("wege",NetzJson("wege"));}
 float NetzKunstRest(int i){var s=netzFokus;return s==null?0:Mathf.Max(0,(i<4?s.kunst[i]:s.rolle[i-4])-(Time.unscaledTime-netzFokusAb));}
 float NetzFokusJetzt=>netzFokus==null?-1:Mathf.Min(netzFokus.fokusMax,netzFokus.fokus+Mathf.Max(0,netzFokus.fluss)*(Time.unscaledTime-netzFokusAb));
 NetzKunstplatz NetzKunstAuf(int i){var q=i<4?netzKuenste.klassenkuenste[i]:netzKuenste.rollenkuenste[i-4];return string.IsNullOrEmpty(q?.name)?null:q;} // null: noch nicht gelernt
 string NetzKunstTaste(int i)=>i<4?ZauberTaste(i+2):padAnzeige?RollenTaste(i-4):(i+1).ToString();
 bool NetzLiegt=>NetzSelbst()?.hp<=0;
 // true: eine Kunsttaste war gedrückt
 bool NetzKuensteTasten(){
  if(u.benutzt||u.blockiert||NetzLiegt)return false;if(NetzTierTasten())return true;if(netzKuenste==null)return false;
  for(int i=0;i<8;i++)if(NetzKunstAuf(i)!=null&&Gedrueckt((KeyCode)((int)KeyCode.Alpha1+i))){NetzKuensteWirken(i);return true;}
  if(Gedrueckt(KeyCode.Alpha9)){NetzNaechsterGefaehrte();return true;}
  return false;
 }
 void NetzKuensteWirken(int i){
  var q=NetzKunstAuf(i);
  if(NetzKunstRest(i)>.1f){NetzToast(q.name+" lädt noch.",2);return;}
  int ziel=0;var n=NetzZielFigur(netzZiel);
  if(i>=4&&q.freund){if(n!=null&&n.art=="held"&&(NetzIstGruppe(n.id)))ziel=n.id;}
  else{
   if(n==null||n.art!="gegner"||n.hp<=0)n=NetzWahlAn(Schulter?new Vector2(u.w*.5f,u.h*.5f):u.Maus,64);
   if(n!=null&&n.art=="gegner"){ziel=n.id;netzZiel=n.id;}
  }
  if(i<4)NetzSende("klassenkunst",NetzJson("klassenkunst","platz",i+2,"ziel",ziel));else NetzSende("rollenkunst",NetzJson("rollenkunst","platz",i-4,"ziel",ziel));
 }
 void NetzNaechsterGefaehrte(){
  var alle=netzGruppe?.mitglieder;if(alle==null||alle.Length<2)return;int ab=Array.FindIndex(alle,m=>m!=null&&m.id==netzZiel);
  for(int i=1;i<=alle.Length;i++){var m=alle[(ab+i+alle.Length)%alle.Length];if(m!=null&&m.id!=weltprobeLeitung.Selbst&&NetzZielFigur(m.id)!=null){netzZiel=m.id;return;}}
 }
 void NetzKuensteLeiste(){
  if(netzKuenste==null)return;const float schritt=KunstBreite+KunstLuecke;float x=Mathf.Round(u.w*.5f-schritt*2),y=u.h-KunstHoehe*2-KunstLuecke-14,fokus=NetzFokusJetzt;
  u.Belegt(x,y-9,schritt*4-KunstLuecke,KunstHoehe*2+KunstLuecke+9);
  if(fokus>=0){u.Grund(x,y-9,schritt*4-KunstLuecke,4,0x241d20);u.Grund(x,y-9,(schritt*4-KunstLuecke)*fokus/netzFokus.fokusMax,4,Wasser);}
  for(int i=0;i<8;i++){
   var q=NetzKunstAuf(i);if(q==null)continue;float kx=x+i%4*schritt,ky=y+i/4*(KunstHoehe+KunstLuecke),rest=NetzKunstRest(i);bool geht=!NetzLiegt&&rest<=0&&(fokus<0||fokus>=q.fokus);
   u.Grund(kx,ky,KunstBreite,KunstHoehe,Dunkel,.84f);u.Grund(kx,ky,2,KunstHoehe,i<4?EigeneNetzklasse.Farbe:Gold,geht?.95f:.35f);
   u.Wort(NetzKunstTaste(i),kx+11,ky+13,14,Gold);u.Wort(rest>0?Mathf.CeilToInt(rest)+" s":q.fokus>0?q.fokus.ToString("0"):"",kx+KunstBreite-7,ky+13,13,geht?Text:Grau,0,2);
   u.Wort(q.name,kx+11,ky+30,13,geht?Elfen:Grau,0,0,0,1,KunstBreite-18);
   if(rest>0&&q.pause>0)u.Grund(kx+2,ky+KunstHoehe-2,(KunstBreite-2)*Mathf.Clamp01(1-rest/q.pause),2,Gold,.7f);
   if(NetzLiegt)u.Grund(kx,ky,KunstBreite,KunstHoehe,Dunkel,.72f); // am Boden wirkt keine Kunst
  }
 }
}
}
