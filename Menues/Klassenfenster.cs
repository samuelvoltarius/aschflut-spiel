using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Welche Klassen die Oberfläche nennt. Jede Liste, jeder Reiter und jede Auswahl fragt hier und nie die Tabelle selbst:
// Unfertige Klassen kommen nicht vor, auch nicht als leeres Feld.
public static class Klassensicht {
 public static bool Offen(Klassenart a,string eigene=null)=>a.Fertig;
 public static List<Klassenart> Liste(string eigene=null){var l=new List<Klassenart>();foreach(var a in Klassentafel.Alle)if(Offen(a,eigene))l.Add(a);return l;}
 public static string Waffe(Klassenart a)=>a.Waffe??Fahrt.Stile[a.Stil];
}
// Fenster "Klassen": links alle Klassen, rechts die gewählte mit drei Wegen, Klassenkraft und Künsten.
// Alle Angaben stammen aus Klassentafel; für eine neue Klasse ist hier nichts zu tun.
public partial class Ablauf {
 bool klassenAnsicht;int klassenWahl=-1;string klassenMeldung;
 void KlassenOeffnen(int wahl=-1){ausbildungAnsicht=talentAnsicht=rollenMenue=talentRueck=false;klassenAnsicht=true;klassenWahl=wahl;klassenMeldung=null;}
 // Text im vorgesehenen Feld: der größte Grad bis 12, mit dem er in die Höhe passt.
 float Textfeld(string t,float x,float y,float b,float h,int size,int farbe=Text,float zeile=1.3f){
  if(string.IsNullOrEmpty(t))return y;
  while(size>12&&u.Zeilen(t,b,size)*size*u.textSkala*zeile>h)size--;
  return u.Absatz(t,x,y,b,size,farbe,0,zeile);
 }
 // null = der Wechsel ist möglich, sonst der Grund.
 string KlassenGrund(Klassenart a){
  var f=fahrt;var s=f.s;
  if(f.probe||f.p.hp<=0)return "Hier nicht möglich.";
  if(f.k.gefahr>0||f.p.kunst>=0)return "Im Kampf nicht möglich.";
  if(f.VersuchAktiv)return "Beende zuerst die Talente auf Probe.";
  foreach(int id in s.aktiv){var stueck=s.Finde(id);if(stueck!=null&&!Ausruestungsprofile.Passt(stueck.rollenMaske,a.Kennung))return "Lege zuerst ab: "+stueck.name+".";}
  return null;
 }
 bool KlasseWechseln(Klassenart a,out string meldung){
  meldung=KlassenGrund(a);if(meldung!=null)return false;
  bool ok=fahrt.RolleWaehlen(a.Kennung);meldung=ok?"Du bist jetzt "+a.Name+". Alle Gegenstände bleiben, Talente gelten je Klasse.":"Das ist gerade nicht möglich.";
  if(ok){ausgewaehlt=fahrt.s.aktiv[0];ton.Effekt("tap",.4f);}return ok;
 }
 // Klassenkraft einer Klasse: fünf gemeinsame Punkte oder der eigene Vorrat mit seinen Grenzen. Rückgabe = Stand in Worten.
 string Kraftbild(Klassenart a,float x,float y,float b,bool frei){
  var f=fahrt;
  if(a.Werk.EigeneKraft){
   float stand=frei?Clamp01(a.Werk.Kraftstand(f)):0;u.Balken(x,y,b,9,stand,a.Farbe);
   var marken=a.Werk.Kraftmarken;if(marken!=null)foreach(float m in marken)u.Grund(x+b*Clamp01(m)-1,y-3,2,15,Elfen,.85f);
   string lage=frei?a.Werk.Kraftlage(f):null;return !frei?null:(string.IsNullOrEmpty(lage)?a.Kraftname:lage)+"  ·  "+RoundToInt(stand*100);
  }
  float p=frei?f.p.klassenkraft:0;bool alle=p>=Klassenlehre.Kraftvoll;
  for(int i=0;i<Klassenlehre.Kraftvoll;i++)u.Raute(x+8+i*Min(24,(b-16)/(Klassenlehre.Kraftvoll-1)),y+4,Min(7,b*.065f),alle?Gold:p>=i+1?a.Farbe:Linie,1,p>=i+1);
  return !frei?null:alle?a.Kraftname+" bereit":a.Kraftname+"  ·  "+FloorToInt(p)+" von "+Klassenlehre.Kraftvoll;
 }
 // Über der Fokuskugel im Kampf.
 void KlassenkraftHud(float x,float y){
  var f=fahrt;if(!f.KlassenkraftFrei)return;
  float h=15*u.textSkala;u.Band(x-86,y-h-7,172,h+24,.74f);
  string t=Kraftbild(f.Klasse,x-46,y,92,true);u.Wort(t,x,y-h*.5f-3,13,!f.Werk.EigeneKraft&&f.p.klassenkraft>=Klassenlehre.Kraftvoll?Gold:Elfen,1,1,0,1,160);
 }
 void Klassenseite(){
  var f=fahrt;var s=f.s;int aktiv=f.AktiveKampfklasse;var liste=Klassensicht.Liste(s.ausruestungsRolle);
  if(klassenWahl<0||!liste.Exists(k=>k.Nr==klassenWahl))klassenWahl=aktiv>=0?aktiv:liste[0].Nr;
  var a=Klassentafel.Alle[klassenWahl];bool meine=aktiv==a.Nr;
  float x=Platte(aktiv<0?"Noch keine Klasse gewählt":"Du bist "+f.Klasse.Name,"Klassen",1240,800,out float y);x+=33;
  float ty=y+122,lb=292,rx=x+lb+16,rb=1174-lb-16,gz=u.textSkala-1;
  // Liste
  float zh=Min(66,(568-(liste.Count-1)*6f)/liste.Count);
  for(int i=0;i<liste.Count;i++){
   var k=liste[i];float zy=ty+i*(zh+6);bool dabei=k.Nr==klassenWahl;
   if(u.Zeile(x,zy,lb,zh,dabei)){klassenWahl=k.Nr;klassenMeldung=null;ton.Effekt("tap",.32f);}
   u.Raute(x+24,zy+zh*.5f,8,k.Farbe,1,dabei||k.Nr==aktiv);
   u.Wort(k.Name,x+44,zy+zh*.33f-gz,18,dabei?Elfen:Text,1,0,0,1,lb-84);
   u.Wort(Klassensicht.Waffe(k),x+44,zy+zh*.72f+gz,13,Grau,0,0,0,1,lb-84);
   if(k.Nr==aktiv)u.Symbol("haken",x+lb-22,zy+zh*.5f,8,Gold);
  }
  // Gewählte Klasse
  var lehre=f.Lehre(a.Nr);
  u.Wort(a.Name,rx,ty+16,29,Elfen,3,0,.4f,1,430);
  string lern=lehre.schritt>=Klassenlehre.Schritte?"Ausbildung abgeschlossen":"Lernweg "+lehre.schritt+" von "+Klassenlehre.Schritte;
  u.Wort(Klassensicht.Waffe(a)+"   ·   "+lern,rx+rb,ty+18,15,meine?Gold:Grau,1,2,0,1,420);
  float ky=ty+44,kh=258,kb=(rb-24)/3;
  // Alle Wegtexte im selben Grad: der längste bestimmt ihn
  float wh=kh-90-8*gz;int wz=15;for(int i=0;i<Klassentafel.Wege(a.Nr);i++){string wt=Klassentafel.Weg(a.Nr,Klassentafel.AnStelle(a.Nr,i)).Text;while(wz>12&&!string.IsNullOrEmpty(wt)&&u.Zeilen(wt,kb-32,wz)*wz*u.textSkala*1.3f>wh)wz--;}
  for(int i=0;i<Klassentafel.Wege(a.Nr);i++){
   int nr=Klassentafel.AnStelle(a.Nr,i);var w=Klassentafel.Weg(a.Nr,nr);float kx=rx+i*(kb+12);bool an=lehre.weise==nr;int farbe=Rollenlehre.Farbe[(int)w.Rolle];
   u.Mulde(kx,ky,kb,kh,.72f,an?Gold:Stil.Bronze,an?.95f:.42f);
   u.Verlauf(kx+4,ky+4,kb-8,60+14*gz,farbe,.2f,0,true);
   u.Wort(w.Name,kx+16,ky+24,20,Elfen,3,0,0,1,kb-60);if(an)u.Symbol("haken",kx+kb-24,ky+24,8,Gold);
   u.Wort(Rollenlehre.Name[(int)w.Rolle],kx+16,ky+50+8*gz,14,farbe,1,0,0,1,kb-32);
   Textfeld(w.Text,kx+16,ky+82+8*gz,kb-32,wh,wz);
  }
  // Klassenkraft und Künste
  float uy=ky+kh+12,uh=568-(uy-ty),qb=kb,mx=rx+qb+12,mb=rb-qb-12;
  string kt=a.Werk.Krafttext??a.Lerntext[4];while(qb<kb+100&&u.Zeilen(kt,qb-32,12)*12*u.textSkala*1.3f>uh-109-4*gz){qb+=10;mx+=10;mb-=10;}
  u.Mulde(rx,uy,qb,uh);u.Rubrik("Klassenkraft",rx+16,uy+24);
  bool kraftFrei=meine&&f.KlassenkraftFrei;string stand=Kraftbild(a,rx+17,uy+48,qb-34,kraftFrei);
  u.Wort(stand??a.Kraftname+"  ·  ab Lernschritt 5",rx+16,uy+78+3*gz,13,kraftFrei?Elfen:Grau,1,0,0,1,qb-32);
  Textfeld(kt,rx+16,uy+101+4*gz,qb-32,uh-109-4*gz,14);
  u.Mulde(mx,uy,mb,uh);u.Rubrik("Künste",mx+16,uy+24);
  float qh=(uh-46)/4;
  for(int i=0;i<4;i++){
   float qy=uy+40+i*qh;if(i>0)u.Grund(mx+16,qy-1,mb-32,1,Linie,.4f);
   u.Wort(meine?f.KlassenBasisTitel(i+2):a.Kunstnamen[i],mx+16,qy+qh*.5f,15,Elfen,1,0,0,1,150);
   string t=meine?f.KlassenHinweis(i+2):a.Kunsttexte[i];int z=14;while(z>12&&u.Zeilen(t,mb-198,z)*z*u.textSkala*1.2f>qh-4)z--;
   float hoch=u.Zeilen(t,mb-198,z)*z*u.textSkala*1.2f;u.Absatz(t,mx+182,qy+qh*.5f-hoch*.5f+z*u.textSkala*.6f,mb-198,z,Text,0,1.2f);
  }
  // Fußleiste
  string grund=meine?null:KlassenGrund(a);
  u.Wort(klassenMeldung??(meine?"Das ist deine Klasse. Den Weg wählst du in der Ausbildung am Feuer.":grund??"Ein Wechsel behält alle Gegenstände. Lernweg und Talente zählen je Klasse."),x,y+712,15,klassenMeldung!=null?Elfen:Grau,1,0,0,1,1174);
  if(u.Knopf(meine?"Deine Klasse":"Als "+a.Wort+" spielen",x,y+734,lb,40,!meine,!meine&&grund==null))KlasseWechseln(a,out klassenMeldung);
  if(u.Knopf("Talentbaum",x+664,y+734,150,40)){klassenAnsicht=false;TalenteOeffnen(a.Nr);return;}
  if(u.Knopf("Ausbildung",x+824,y+734,150,40)){klassenAnsicht=false;ausbildungAnsicht=true;return;}
  if(u.Knopf("Zurück",x+984,y+734,190,40,true)){klassenAnsicht=false;klassenMeldung=null;}
 }
}
}
