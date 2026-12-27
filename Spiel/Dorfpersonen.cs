using System;
using System.Collections.Generic;
using UnityEngine;
using F=Aschflut.Figurform.F;
namespace Aschflut {
// Zwölf Dorfleute als Daten: wer sie sind und woran man sie erkennt. Hier steht nur das Aussehen;
// Körper- und Gesichtsform rechnet Formfeld/Dorfgestalt, die Kleidung bleibt bei der Tracht der Person.
// Farben sind Zielwerte (sRGB) für die Stofftexturen, damit sie auch in einem anderen Renderer gelten.
public sealed class Dorfperson {
 public string id,name,merkmal;   // merkmal: woran man die Person aus zehn Metern erkennt
 public bool mann=true;public int jahre,schnitt; // schnitt: 0 volles Haar, 1 Geheimratsecken, 2 Haarkranz, 3 kahl
 public Eigenfigur gestalt;
 public float ruecken,kopfvor,stand,takt; // Grad vorgebeugt, Kopf vor den Schultern in cm, Fußabstand mal Grundfigur, Versatz der Ruhebewegung in s
 public float fuelle;             // -1 hager bis 1 beleibt, zusätzlich zur Statur (Dorfgestalt)
 public float miene=-.12f;        // Ruhegesicht: unter 0 gesenkte, über 0 gehobene Mundwinkel
 public Vector4 brauen;           // Brauenbogen in mm: innen, Mitte, außen gehoben; w: um so viel steht die linke Seite höher
 public Color stoff,zweit,leder,umhang; // umhang ohne Deckung: dunkler Ton von stoff
 public Umriss umriss;            // zusätzliche Kleidungsteile (Dorfkleid)
 // Ruhehaltung: Gewicht links -1 bis rechts 1, rechter Fuß zurück -1 bis vor 1, Kopf seitlich in Grad, Schultern gezogen -1 bis hängend 1.
 // Vorzeichen wie im Menschbild (53 bis 56), aus Sicht der Figur: Gewicht rechts, rechter Fuß vorn, Kopf zur rechten Schulter, Schultern hängend.
 public float standbein,schritt,kopfneigung,schultern;
 public float kopfdreh;           // wohin der Kopf im Stehen meist schaut, Grad nach rechts
 public float armlage;            // hängende Arme: -1 eng und gerade bis 1 weit vom Leib und gebeugt; der zweite Arm hängt immer etwas anders
 public Armruhe links,rechts;public bool leereHand; // leereHand: ohne Stab oder Werkzeug, dann gilt auch rechts
 public float Alter=>Mathf.Clamp01((jahre-28)/44f); // 0 bis 28 Jahre glatt, 1 ab 72
}
public static class Dorfpersonen {
 public const string Haendler="dorf.haendler",Nachbar="dorf.nachbar",Bote="dorf.bote",Fischerin="dorf.fischerin";
 static Color C(int rgb)=>Daten.Farbe(rgb);
 static Eigenfigur G(int haut,int haar,int auge,int bart,float groesse,params (F f,float w)[] regler){
  var g=new Eigenfigur{version=Eigenfigur.Version,haut=haut,haar=haar,auge=auge,bart=bart,groesse=groesse};
  foreach(var (f,w) in regler)g.Setze((int)f,w);return g;
 }
 static Eigenfigur S(float sprossen,Eigenfigur g){g.sprossen=sprossen;return g;} // Sommersprossen, Altersflecken
 // Haut 1 bis 6, Haar 1 Schwarz 2 Kastanie 3 Kupfer 4 Honig 5 Asche 6 Silber, Bart 1 ohne 2 kurz 3 lang.
 public static readonly Dorfperson[] Alle={
  new Dorfperson{id=WirtPerson.Id,name="Wirt",kopfdreh=9,armlage=0.7f,fuelle=1,jahre=54,schnitt=2,merkmal="breit und rund, Haarkranz, helle Schürze",ruecken=-3,kopfvor=0,stand=1.2f,takt=3.1f,stoff=C(0x6E2F2A),zweit=C(0xD8CDB4),leder=C(0x4A3022),
   umriss=Umriss.Weste|Umriss.OhneHalstuch,standbein=.35f,kopfneigung=-4,
   gestalt=G(2,5,4,2,-.1f,(F.Statur,1),(F.Taille,1),(F.Huefte,.6f),(F.Brustkorb,.6f),(F.Halslaenge,-.8f),(F.Halsdicke,.8f),(F.Wangen,1),(F.Kiefer,.6f),(F.Kinnlaenge,-.6f),(F.Nasenbreite,.8f),(F.Nasenlaenge,-.5f),(F.Augengroesse,-.4f),(F.Mundwinkel,.6f))},
  new Dorfperson{id=Fahrt.BaeckerPerson,name="Bäcker",kopfdreh=-12,armlage=0.2f,fuelle=.4f,jahre=38,schnitt=3,merkmal="klein, kahl, starke Unterarme, mehlhell",ruecken=2,kopfvor=1,stand=.7f,takt=4.6f,stoff=C(0xCFC4AC),zweit=C(0x8C7A5E),leder=C(0x6B4A30),
   standbein=-.4f,schultern=-.3f,kopfneigung=2,
   gestalt=G(5,1,1,1,-1,(F.Statur,.5f),(F.Muskeln,.6f),(F.Armumfang,.9f),(F.Haende,.6f),(F.Beinlaenge,-.8f),(F.Rumpf,-.3f),(F.Kopf,.4f),(F.Stirnbreite,.6f),(F.Lippen,.8f),(F.Nasenbreite,1),(F.Augenabstand,.6f),(F.Ohren,.7f))},
  new Dorfperson{id=Fahrt.MuellerPerson,name="Müller",kopfdreh=6,armlage=0f,fuelle=.3f,jahre=63,schnitt=1,merkmal="langer weißer Bart, hängende Schultern",ruecken=9,kopfvor=4,stand=.55f,takt=6.8f,stoff=C(0x8E9298),zweit=C(0xC9C2B2),leder=C(0x5A4634),
   umriss=Umriss.Kittel,standbein=.3f,schultern=1,kopfneigung=-3,
   links=Armruhe.Ruecken,rechts=Armruhe.Ruecken,gestalt=G(1,6,5,3,.2f,(F.Statur,.2f),(F.Schultern,-.6f),(F.Taille,.5f),(F.Wangen,-.4f),(F.Nasenlaenge,.8f),(F.Nasenspitze,-.6f),(F.Brauen,-.7f),(F.Lider,-.6f),(F.Ohren,.8f),(F.Augentiefe,.5f))},
  new Dorfperson{id=Fahrt.FeldPerson,name="Feldkraft",kopfdreh=-8,armlage=0.3f,fuelle=-.7f,jahre=57,schnitt=1,merkmal="hager und sehnig, aschblondes Haar, bartlos, sonnenverbrannt",ruecken=7,kopfvor=1,stand=.8f,takt=1.7f,stoff=C(0x5F6B3C),zweit=C(0xB79A62),leder=C(0x7A5636),
   umriss=Umriss.WeiteHose,standbein=-1,schritt=-.3f,
   links=Armruhe.Huefte,gestalt=G(3,5,3,1,.4f,(F.Statur,-.7f),(F.Muskeln,.3f),(F.Taille,-.6f),(F.Armlaenge,.6f),(F.Beinlaenge,.5f),(F.Wangenknochen,.8f),(F.Wangen,-.8f),(F.Kinnlaenge,.5f),(F.Nasenruecken,.6f),(F.Kinnbreite,-.4f))},
  new Dorfperson{id=Vorortkraft.Id,name="Lagermeister",kopfdreh=14,armlage=1f,fuelle=.3f,jahre=46,schnitt=1,merkmal="massiger Hüne, schwarzer Kurzbart, dunkle Weste",ruecken=-2,kopfvor=0,stand=1.25f,takt=6.3f,stoff=C(0x2E3A48),zweit=C(0x8A6A3C),leder=C(0x2B211B),
   umriss=Umriss.Weste|Umriss.OhneHalstuch,schultern=-.4f,
   links=Armruhe.Guertel,gestalt=G(4,1,1,2,1,(F.Statur,.7f),(F.Muskeln,.9f),(F.Schultern,1),(F.Brustkorb,.9f),(F.Rumpf,.4f),(F.Halsdicke,.9f),(F.Armumfang,.7f),(F.Haende,.8f),(F.Kiefer,1),(F.Kinnbreite,.9f),(F.Brauen,-.6f),(F.Augentiefe,.7f),(F.Nasenbreite,.4f))},
  new Dorfperson{id=Nachbar,name="Nachbar",kopfdreh=-5,armlage=-0.6f,fuelle=-.8f,jahre=74,schnitt=2,merkmal="alt und gebeugt, silberner Haarkranz, Stab",ruecken=17,kopfvor=6,stand=.5f,takt=9.7f,stoff=C(0x6B5A74),zweit=C(0x9A8F7C),leder=C(0x57402E),
   umriss=Umriss.Mantel|Umriss.Kittel,standbein=.5f,schritt=.4f,schultern=.8f,kopfneigung=4,
   gestalt=G(6,6,1,2,-.8f,(F.Statur,-.6f),(F.Muskeln,-.7f),(F.Schultern,-.6f),(F.Halsdicke,-.6f),(F.Rumpf,-.3f),(F.Wangen,-1),(F.Wangenknochen,.6f),(F.Lippen,.3f),(F.Lider,-.9f),(F.Ohren,1),(F.Nasenbreite,.6f),(F.Nasenspitze,-.7f))},
  new Dorfperson{id=Bote,name="Bote",kopfdreh=17,armlage=-0.3f,fuelle=-.5f,jahre=26,schnitt=0,merkmal="lang und schmal, bartlos, Sommersprossen, kurzer blauer Umhang",ruecken=0,kopfvor=0,stand=.65f,takt=8.2f,stoff=C(0x2F5C86),zweit=C(0xC7A24A),leder=C(0x8A5A34),
   umriss=Umriss.Umhang,standbein=1,schritt=.7f,kopfneigung=5,
   links=Armruhe.Tasche,gestalt=G(2,4,4,1,.8f,(F.Statur,-.6f),(F.Beinlaenge,1),(F.Taille,-.7f),(F.Halslaenge,.5f),(F.Kopf,-.5f),(F.Kiefer,.1f),(F.Kinnlaenge,.8f),(F.Kinnbreite,.3f),(F.Wangen,-.6f),(F.Wangenknochen,.6f),(F.Nasenlaenge,.4f),(F.Nasenruecken,.7f),(F.Augentiefe,.5f),(F.Brauen,-.3f),(F.Mundbreite,.4f))},
  new Dorfperson{id=Haendler,name="Händler",kopfdreh=-14,armlage=0.4f,jahre=49,schnitt=0,merkmal="dunkle Haut, stattlich, weinroter Reisemantel",ruecken=-1,kopfvor=0,stand=.75f,takt=2.4f,stoff=C(0x7A2438),zweit=C(0xC08A32),leder=C(0x3B2A20),
   umriss=Umriss.Mantel,standbein=-.5f,schritt=.6f,schultern=-.4f,
   rechts=Armruhe.Guertel,gestalt=G(6,1,2,2,.5f,(F.Statur,.35f),(F.Brustkorb,.4f),(F.Taille,.3f),(F.Stirnhoehe,.6f),(F.Nasenruecken,.9f),(F.Nasenfluegel,.5f),(F.Lippen,.9f),(F.Wangenknochen,.5f),(F.Augenneigung,.4f),(F.Mundwinkel,.3f))},
  new Dorfperson{id=KettenRegel.PForst,name="Holzfäller",kopfdreh=11,armlage=0.8f,jahre=35,schnitt=0,merkmal="roter langer Bart, V-Form, grünes Wams",ruecken=1,kopfvor=0,stand=1.3f,takt=5.4f,stoff=C(0x35513A),zweit=C(0x9A3E24),leder=C(0x5E3B22),
   umriss=Umriss.Weste|Umriss.WeiteHose|Umriss.OhneHalstuch,schultern=-.3f,leereHand=true,
   rechts=Armruhe.Huefte,gestalt=G(2,3,3,3,.9f,(F.Statur,.2f),(F.Muskeln,1),(F.Schultern,.9f),(F.Taille,-.5f),(F.Armumfang,.9f),(F.Beinumfang,.5f),(F.Kiefer,.6f),(F.Stirnhoehe,-.4f),(F.Nasenbreite,.3f),(F.Augentiefe,.4f),(F.Wangenknochen,.3f))},
  new Dorfperson{id=SchmiedPerson.Id,name="Schmiedin",mann=false,jahre=47,merkmal="kräftig, langes schmales Gesicht, dunkelblondes Haar eng am Kopf gebunden, breiter Lederschurz",ruecken=2,kopfvor=1,stand=1.25f,takt=3.7f,stoff=C(0x4B4A4E),zweit=C(0xA2562A),leder=C(0x4F2F1D),miene=.05f,brauen=new Vector4(2.8f,-.6f,-2.2f,1.0f),
   gestalt=S(.45f,G(3,4,1,0,.4f,(F.Statur,.4f),(F.Muskeln,.8f),(F.Schultern,.7f),(F.Armumfang,.8f),(F.Kiefer,-.7f),(F.Kinnlaenge,.7f),(F.Wangen,-.6f),(F.Wangenknochen,.3f),(F.Nasenruecken,.7f),(F.Nasenbreite,.6f),(F.Nasenspitze,-.5f),(F.Brauen,.35f),(F.Augenabstand,.5f),(F.Augengroesse,.3f),(F.Lider,.45f),(F.Augenneigung,.15f),(F.Lippen,-.5f),(F.Mundbreite,.5f)))},
  new Dorfperson{id=Fischerin,name="Fischerin",kopfdreh=-10,armlage=-0.2f,mann=false,jahre=66,merkmal="klein und rundlich, wettergegerbt, silbernes Haar unter der Haube",ruecken=8,kopfvor=3,stand=1.1f,takt=7.5f,stoff=C(0x3E6670),zweit=C(0xC8B98E),leder=C(0x6A5038),miene=.14f,brauen=new Vector4(1.2f,.9f,-1.4f,-1.1f),
   standbein=.7f,kopfneigung=3,
   gestalt=S(.3f,G(3,6,5,0,-.9f,(F.Statur,.6f),(F.Taille,.8f),(F.Huefte,.6f),(F.Beinlaenge,-.6f),(F.Halslaenge,-.6f),(F.Wangen,1),(F.Kiefer,-.3f),(F.Kinnlaenge,-.7f),(F.Kinnbreite,-.2f),(F.Stirnhoehe,-.5f),(F.Brauen,.9f),(F.Lider,.35f),(F.Nasenlaenge,.4f),(F.Nasenbreite,.5f),(F.Nasenfluegel,.4f),(F.Nasenspitze,-.5f),(F.Lippen,-.3f),(F.Augengroesse,-.2f),(F.Augenneigung,.2f),(F.Ohren,.6f),(F.Mundwinkel,.25f)))},
  new Dorfperson{id=Fahrt.VesperPerson,name="Vesper",mann=false,jahre=34,merkmal="aufrecht und schlank, schwarzes Haar mit grauer Strähne, goldener Kranz",ruecken=-2,kopfvor=0,stand=.95f,takt=0,stoff=C(0x38304A),zweit=C(0xB08A4A),leder=C(0x33261E),
   gestalt=new Eigenfigur{version=Eigenfigur.Version}} // Figur der Geschichte: ihr Gesicht bleibt, die anderen weichen ihr aus
 };
 // Die Leute der Lieferkette (Kettenansicht.cs) tragen Trachten der anderen Rollen und brauchen deshalb erst recht ein eigenes Äußeres.
 public static readonly Dorfperson[] Handwerker={
  new Dorfperson{id=KettenRegel.PKoehler,name="Köhler",kopfdreh=-9,armlage=0.5f,fuelle=.2f,jahre=48,schnitt=3,merkmal="kahl, langer kastanienbrauner Bart, rußdunkle Kleidung",ruecken=6,kopfvor=3,stand=1.1f,takt=2.9f,stoff=C(0x3E3A38),zweit=C(0x7C6440),leder=C(0x2A221E),
   umriss=Umriss.Lederschurz|Umriss.WeiteHose,standbein=-.7f,schultern=1,kopfneigung=-3,leereHand=true,
   gestalt=G(4,2,3,3,-.5f,(F.Statur,.4f),(F.Muskeln,.5f),(F.Schultern,.3f),(F.Halslaenge,-.7f),(F.Stirnhoehe,.5f),(F.Nasenbreite,.7f),(F.Nasenlaenge,.4f),(F.Wangen,.5f),(F.Augentiefe,.8f),(F.Brauen,-.8f),(F.Ohren,.5f))},
  new Dorfperson{id=KettenRegel.PHauer,name="Bergmann",kopfdreh=12,armlage=0.9f,fuelle=0,jahre=27,schnitt=0,merkmal="klein und sehr breit, helle Haut, kastanienbrauner Schopf und Kurzbart",ruecken=4,kopfvor=2,stand=1.3f,takt=7.1f,stoff=C(0x7A5A3E),zweit=C(0x4F7480),leder=C(0x4A3526),
   umriss=Umriss.WeiteHose|Umriss.OhneHalstuch,standbein=.2f,schultern=-.5f,leereHand=true,
   links=Armruhe.Guertel,gestalt=G(1,2,5,2,-.95f,(F.Statur,.5f),(F.Muskeln,1),(F.Schultern,1),(F.Armumfang,1),(F.Beinlaenge,-.7f),(F.Halsdicke,1),(F.Kiefer,.8f),(F.Kinnbreite,.7f),(F.Nasenlaenge,-.7f),(F.Nasenbreite,.5f),(F.Augenabstand,-.4f),(F.Lippen,.4f),(F.Stirnhoehe,-.6f))},
  new Dorfperson{id=KettenRegel.PHuette,name="Schmelzer",kopfdreh=-15,armlage=-0.4f,fuelle=-.4f,jahre=52,schnitt=2,merkmal="groß und knochig, dunkler Teint, schwarzer Haarkranz, bartlos, hellgraues Leinenwams",ruecken=3,kopfvor=2,stand=.7f,takt=4.1f,stoff=C(0x8F8C86),zweit=C(0x54483E),leder=C(0x3A2A20),
   umriss=Umriss.Lederschurz,standbein=1,schritt=-.4f,kopfneigung=3,leereHand=true,
   gestalt=G(5,1,2,1,.95f,(F.Statur,-.4f),(F.Muskeln,.4f),(F.Schultern,.4f),(F.Armlaenge,.5f),(F.Wangenknochen,1),(F.Wangen,-.9f),(F.Kinnlaenge,.8f),(F.Nasenruecken,1),(F.Nasenlaenge,.6f),(F.Augentiefe,.6f),(F.Mundbreite,.6f),(F.Lippen,-.5f))},
  new Dorfperson{id=KettenRegel.PBauer,name="Bauer",kopfdreh=7,armlage=0.2f,fuelle=.8f,jahre=42,schnitt=1,merkmal="runder Bauch, honigblondes Haar und Kurzbart, strohgelber Kittel",ruecken=0,kopfvor=0,stand=.95f,takt=8.8f,stoff=C(0xA98A4C),zweit=C(0x55694A),leder=C(0x70502F),
   umriss=Umriss.Kittel,standbein=-.3f,kopfneigung=-2,
   links=Armruhe.Bauch,gestalt=G(3,4,4,2,0,(F.Statur,.6f),(F.Taille,.9f),(F.Muskeln,.2f),(F.Wangen,.9f),(F.Kinnlaenge,-.5f),(F.Nasenspitze,.8f),(F.Nasenbreite,.4f),(F.Nasenlaenge,-.6f),(F.Augengroesse,.3f),(F.Mundwinkel,.5f),(F.Ohren,.4f),(F.Halslaenge,-.4f))},
  new Dorfperson{id=KettenRegel.PFischer,name="Netzfischer",kopfdreh=-6,armlage=0.6f,fuelle=-.6f,jahre=67,schnitt=3,merkmal="schmal und krumm, kahl, langer aschgrauer Bart, seeblaues Wams",ruecken=11,kopfvor=5,stand=.7f,takt=5.9f,stoff=C(0x2F6474),zweit=C(0xBDAE92),leder=C(0x564434),
   umriss=Umriss.Umhang|Umriss.WeiteHose,standbein=.8f,schritt=-.6f,schultern=.7f,
   gestalt=G(3,5,3,3,.1f,(F.Statur,-.5f),(F.Schultern,-.5f),(F.Taille,-.3f),(F.Wangen,-.7f),(F.Kiefer,-.4f),(F.Nasenlaenge,1),(F.Nasenspitze,-.5f),(F.Ohren,.9f),(F.Lider,-.7f),(F.Augenneigung,-.3f),(F.Kinnbreite,-.3f))},
 };
 static Dictionary<string,Dorfperson> nach;
 public static Dorfperson Von(string id){
  if(nach==null){nach=new Dictionary<string,Dorfperson>(StringComparer.Ordinal);foreach(var p in Alle)nach.Add(p.id,p);foreach(var p in Handwerker)nach.Add(p.id,p);}
  return id!=null&&nach.TryGetValue(id,out var a)?a:null;
 }
 // Zahl der deutlich verschiedenen Merkmale, die man ohne Nahsicht sieht.
 public static int Unterschiede(Dorfperson a,Dorfperson b){
  float W(Dorfperson p,F f)=>p.gestalt.Wert((int)f);bool Fern(float x,float y,float d)=>Mathf.Abs(x-y)>=d;
  float Hell(Color c)=>c.r+c.g+c.b;bool Farbe(Color x,Color y)=>Mathf.Abs(x.r-y.r)+Mathf.Abs(x.g-y.g)+Mathf.Abs(x.b-y.b)>.28f||Fern(Hell(x),Hell(y),.3f);
  float Lang(Dorfperson p)=>p.gestalt.groesse+.6f*W(p,F.Beinlaenge)+.4f*W(p,F.Rumpf);
  int n=0;
  if(a.mann!=b.mann)n++;if(Fern(a.jahre,b.jahre,12))n++;if(Fern(Lang(a),Lang(b),.5f))n++;
  if(Fern(W(a,F.Statur)+W(a,F.Taille)*.5f,W(b,F.Statur)+W(b,F.Taille)*.5f,.4f))n++;if(Fern(W(a,F.Schultern),W(b,F.Schultern),.5f))n++;
  if(a.gestalt.haut!=b.gestalt.haut)n++;if(a.gestalt.haar!=b.gestalt.haar)n++;if(a.schnitt!=b.schnitt)n++;if(a.gestalt.bart!=b.gestalt.bart)n++;
  if(Fern(a.ruecken,b.ruecken,5))n++;if(Farbe(a.stoff,b.stoff))n++;
  return n;
 }
}
}
