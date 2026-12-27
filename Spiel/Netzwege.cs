using System;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Klassenweg in der gemeinsamen Welt wählen (O66). Namen, Texte und Rollen der Wege kommen vom Server („wege“), er allein entscheidet und speichert.
// Der eigene Ausbilder steht am selben Platz am Feuer wie im Einzelspiel. Er ist nur im Bild, wie Müller Odo, und nur für die eigene Klasse.
public partial class Ablauf {
 [Serializable] sealed class Netzweg{public int nr,reihe;public string name,text,rolle,rollenname;}
 [Serializable] sealed class NetzWegtafel{public string klasse,rolle,rollenname;public int weg,abStufe=1;public Netzweg[] wege;}
 const int LehrerId=OdoId+1;const float LehrerNah=2.2f,WegHinweisWarten=6;
 NetzWegtafel wegtafel;bool wegHinweisDa,wegVomLehrer;float wegHinweisAb;NetzFigur lehrerFigur;NetzFigur[] figurenMitLehrer;
 void NetzWegeLoeschen(){wegtafel=null;wegHinweisDa=wegVomLehrer=false;wegHinweisAb=0;lehrerFigur=null;figurenMitLehrer=null;}
 // Liest nur mit: Netzkuenste.cs und Netzkraft.cs brauchen dieselbe Nachricht.
 void NetzWegeLesen(string json){
  var t=JsonUtility.FromJson<NetzWegtafel>(json);if(t?.wege==null||t.wege.Length==0||t.wege.Length>4||t.weg<0||t.weg>t.wege.Length)return;
  foreach(var w in t.wege)if(w==null||w.nr<1||w.nr>t.wege.Length||string.IsNullOrEmpty(w.name))return;
  foreach(var w in t.wege)w.text=(w.text??"").Replace(" %","\u00a0%"); // Zahl und Zeichen bleiben in einer Zeile
  Array.Sort(t.wege,(a,b)=>a.reihe.CompareTo(b.reihe));wegtafel=t;
 }
 int NetzStufe=>netzStand?.stufe??0;
 Netzweg NetzMeinWeg=>wegtafel==null?null:Array.Find(wegtafel.wege,w=>w.nr==wegtafel.weg);
 bool NetzWegOffen=>wegtafel!=null&&wegtafel.weg==0&&NetzStufe>=wegtafel.abStufe;
 Klassenausbilder NetzLehrer=>EigeneNetzklasse.Art.Ausbilder;
 // Gewählt wird wie im Einzelspiel im ganzen Kreis am Feuer (Server: LEHRPLATZ), angesprochen aus der Nähe.
 bool NetzAmLehrplatz=>MuehleHier&&!NetzLiegt&&fahrt.Daheim;
 bool NetzLehrerNah=>NetzAmLehrplatz&&NetzLehrer!=null&&Vector2.Distance(fahrt.p.ort,fahrt.AusbilderOrt(EigeneNetzklasse.Art.Nr,out _))<LehrerNah;
 // Wer eine Person angeklickt hat, meint sie.
 bool NetzLehrerDran=>wegtafel!=null&&NetzLehrerNah&&NetzZielFigur(netzZiel)?.art!="held";
 NetzFigur[] NetzMitLehrer(NetzFigur[] alle){
  var a=NetzLehrer;if(a==null||!MuehleHier)return alle;var o=fahrt.AusbilderOrt(EigeneNetzklasse.Art.Nr,out var blick);if(Vector2.Distance(fahrt.p.ort,o)>OdoSicht)return alle;
  lehrerFigur??=new NetzFigur{id=LehrerId,name=a.Name,form=a.Form,art="bewohner",beruf=a.Beruf,hp=100,maxhp=100,aktion="ruhe"};
  lehrerFigur.x=o.x;lehrerFigur.z=o.y;lehrerFigur.blick=Fahrt.Bewohnerblick(NetzLehrerNah?(fahrt.p.ort-o).normalized:blick);
  if(figurenMitLehrer==null||figurenMitLehrer.Length!=alle.Length+1)figurenMitLehrer=new NetzFigur[alle.Length+1];
  Array.Copy(alle,figurenMitLehrer,alle.Length);figurenMitLehrer[alle.Length]=lehrerFigur;return figurenMitLehrer;
 }
 // Einmal je Besuch und nur in freier Sicht. Zugewiesen wird nichts.
 void NetzWegeTick(){
  if(wegHinweisDa||!NetzWegOffen||ImNetzraum)return;float t=Time.unscaledTime;if(wegHinweisAb<=0)wegHinweisAb=t+WegHinweisWarten;
  if(t<wegHinweisAb||fenster!=""||durchsage!=null||uiZeit<meldungBis)return;
  wegHinweisDa=true;Melde("Dein Klassenweg ist noch offen. "+(NetzLehrer==null?"Du wählst ihn":NetzLehrer.Name+" zeigt dir die Wege")+" am Feuer der Zuflucht.",9);
 }
 void NetzWegeOeffnen(bool vomLehrer){Fenster("klassenweg");hilfeMeldung="";wegVomLehrer=vomLehrer;if(NetzWegOffen)wegHinweisDa=true;if(HilfeFrei)HilfeSende("wege",NetzJson("wege"));}
 void NetzWegWaehlen(int nr)=>HilfeSende("wegWaehlen",NetzJson("wegWaehlen","weg",nr),s=>HilfeSage(s));
 void NetzWegeSeite(){
  // Höhe nach dem längsten Text der Klasse; gemessen wird erst, wenn die Platte die Schriftgröße festgelegt hat.
  const float b=1120,lb=b-64;NetzZeitTick();var t=wegtafel;int lang=0;if(t!=null)foreach(var w in t.wege)lang=Mathf.Max(lang,w.text.Length);
  float h=lang<130?540:lang<240?600:660,x=Platte(EigeneNetzklasse.Name+"   ·   Stufe "+NetzStufe,"Klassenweg",b,h,out float y,false);
  if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)){HilfeZurueck();return;}
  float lx=x+32,ly=y+118,unten=y+h-68;
  if(u.Knopf(wegVomLehrer?"Schließen":"Zurück",x+b-212,unten,180,42)){HilfeZurueck();return;}
  if(t==null){u.Absatz(hilfeSchlecht&&hilfeMeldung!=""?hilfeMeldung:"Die Wege werden geholt …",lx,ly+16,lb,16,Text);return;}
  bool reif=NetzStufe>=t.abStufe,nah=NetzAmLehrplatz;string wer=NetzLehrer?.Name??"deinem Ausbilder";
  u.Absatz(!reif?"Ab Stufe "+t.abStufe+" wählst du bei "+wer+" einen von drei Wegen.":t.weg==0?"Wähle einen Weg. Er bestimmt deine Rolle in der Gruppe und die Künste auf den Tasten 5 bis 8.":
   "Dein Weg bestimmt deine Rolle in der Gruppe und die Künste auf den Tasten 5 bis 8.",lx,ly+6,lb,16,Text,0,1.3f);
  int n=t.wege.Length,grad=16;float ky=ly+54,f=u.textSkala,kb=(lb-(n-1)*14)/n,kh=unten-ky-42,th=kh-66*f-64;
  // Alle Texte im selben Grad: der größte, mit dem der längste passt
  foreach(var w in t.wege)while(grad>12&&u.Zeilen(w.text,kb-32,grad)*grad*f*1.3f>th)grad--;
  for(int i=0;i<t.wege.Length;i++){
   var w=t.wege[i];float kx=lx+i*(kb+14);bool mein=w.nr==t.weg;int farbe=Enum.TryParse(w.rolle,out Rolle r)?Rollenlehre.Farbe[(int)r]:Gold;
   u.Mulde(kx,ky,kb,kh,.6f,mein?Gold:Stil.Bronze,mein?.8f:.3f);u.Grund(kx+1,ky+1,kb-2,3,farbe,.9f);
   u.Wort(w.name,kx+16,ky+14+12*f,20,Elfen,3,0,0,1,kb-(mein?50:32));if(mein)u.Symbol("haken",kx+kb-22,ky+14+12*f,8,Gold);
   u.Wort(w.rollenname,kx+16,ky+14+36*f,15,farbe,1,0,0,1,kb-32);
   u.Absatz(w.text,kx+16,ky+16+58*f,kb-32,grad,Text,0,1.3f);
   if(mein)u.Wort("Dein Weg",kx+kb*.5f,ky+kh-32,16,Gold,1,1);
   else if(u.Knopf(t.weg==0?"Diesen Weg gehen":"Umlernen",kx+16,ky+kh-52,kb-32,40,t.weg==0,reif&&nah&&HilfeFrei))NetzWegWaehlen(w.nr);
  }
  float fy=ky+kh+22;
  if(hilfeMeldung!=""||hilfeOffen!=null&&hilfeOffen.art=="wegWaehlen")HilfeFuss(lx,fy,lb);
  else if(reif)u.Absatz(!nah?"Wählen und umlernen kannst du bei "+wer+" am Feuer der Zuflucht.":t.weg==0?"Du kannst hier später jederzeit umlernen, nur nicht im Kampf.":"Umlernen kostet nichts. Laufende Wirkungen enden, Pausen laufen weiter.",lx,fy,lb,14,Text);
 }
}
}
