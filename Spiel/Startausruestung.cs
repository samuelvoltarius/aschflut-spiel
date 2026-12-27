using System;
using UnityEngine;
namespace Aschflut {
public sealed partial class Chronik {
 // Wegzehrung vom Anfang der Reise (O35): getrennt von der Handelsware, also nicht verkäuflich.
 public int wegbrot,wegwasser;
}
// Womit eine selbst erstellte Figur beginnt (O35). Die Erstellung zeigt genau diese Liste, und ErStarte übergibt sie.
// Alles ist an die Figur gebunden: kein Verkauf, kein Weitergeben, kein Splitter beim Zerlegen. Die Kleidung hat Rang 0
// und je Teil eine Eigenschaft wie die bisherigen Anfangsstücke. Fund.start: 0 = kein Startstück, sonst 1+Klasse*3+Platz.
public static class Startausruestung {
 public const int Brot=2,Wasser=3,Klassen=4;
 public struct Zeile {public string bild,name,text;}
 static readonly string[] stuecke={"Lehrlingsrobe mit Sternstickerei","Armbinden mit Sternborte","Weiche Stubenstiefel","Jägerrock mit Blattmuster","Armschutz aus Hirschleder","Leise Waldstiefel",
  "Gesteppter Waffenrock","Armschienen aus Ochsenleder","Genagelte Marschstiefel","Gestreifter Reisekittel","Armbinden aus Leinen","Ausgetretene Wanderstiefel"};
 static readonly string[] waffen={"Sternstab","Mondbogen","Schwert und Schild","Freie Hand"},
  werkzeug={"Feuerstahl der Wachfeuer","Netznadel aus Horn","Kleine Hirtenglocke"},
  werkzeugText={"Damit entzündet das Aschenvolk seine Feuer.","Damit flickt das Gezeitenvolk seine Netze.","Damit rufen die Glockenhirten ihre Herde."};
 // Dieselbe Rechnung wie im Spiel (Spiel/Gegenstandsstufe.cs): Rang 0, Stufe 1. Jeder erste Fund ist mindestens gleich gut.
 static string Stufe=>"Gegenstandsstufe "+new Fund{rank=0,level=1}.Gegenstandsstufe+".";
 public static string Stueck(int stil,int slot)=>stuecke[Mathf.Clamp(stil,0,Klassen-1)*3+slot];
 public static string Bild(int start)=>"start_"+(start-1);
 public static string WerkzeugBild(int h)=>"start_werkzeug_"+h;
 public static string Werkzeug(int h)=>h>=0&&h<werkzeug.Length?werkzeug[h]:null;
 public static string WerkzeugText(int h)=>h>=0&&h<werkzeug.Length?werkzeugText[h]:"";
 public static bool Gueltig(Fund a)=>a.start==0||a.start>0&&a.start<=Klassen*3&&(a.start-1)%3==a.slot&&a.rank==0&&a.schmuck==0&&a.sig<0&&a.gift<0;
 // Muster des Kleiderstoffs (Resources/Shader/Tragefalten.cginc, Startstoff): 1 Sterne, 2 Blätter, 3 Steppung, 4 Streifen.
 public static int Muster(Fund a)=>a!=null&&a.start>0?(a.start-1)/3+1:0;
 public static Zeile[] Liste(int stil,int herkunft){
  int k=Mathf.Clamp(stil,0,Klassen-1);Zeile Z(string b,string n,string t)=>new Zeile{bild=b,name=n,text=t};
  return new[]{Z("start_waffe_"+k,waffen[k],k==3?"Du kämpfst mit bloßen Händen.":"Deine Waffe."),Z(Bild(1+k*3),Stueck(k,0),"Am Körper getragen. "+Stufe),Z(Bild(2+k*3),Stueck(k,1),"An den Armen getragen. "+Stufe),Z(Bild(3+k*3),Stueck(k,2),"An den Füßen getragen. "+Stufe),
   Z("tasche_0","Reisetasche","Platz für 72 Funde."),Z("trank_rubin","3 Heiltränke","Am Quellkelch wieder zu füllen."),Z("start_brot",Brot+" Brote","Je Brot ein Viertel deines Lebens."),Z("start_wasser","Wasserschlauch","Für "+Wasser+" Schlucke gegen Erschöpfung."),
   Z("start_kupfer",new Marktstand().muenzen+" Kupfermünzen","Für die ersten Einkäufe."),Z(WerkzeugBild(herkunft),Werkzeug(herkunft)??"","Aus deiner Herkunft. "+WerkzeugText(herkunft))};
 }
 // Nur für eine frische Reise: ersetzt die beiden allgemeinen Anfangsstücke.
 public static void Geben(Fahrt f,int stil){
  var s=f.s;int k=Mathf.Clamp(stil,0,Klassen-1);
  for(int slot=0;slot<3;slot++){
   var a=s.Getragen(slot);if(a==null){a=f.Wuerfle(slot,0,s.hero);s.besitz.Add(a);s.aktiv[slot]=a.id;}
   a.start=1+k*3+slot;a.name=Stueck(k,slot);a.mindestStufe=1;a.rollenMaske=0;
  }
  s.wegbrot=Brot;s.wegwasser=Wasser;f.geaendert=true;
 }
}
public partial class Fahrt {
 public bool WegzehrungMoeglich(bool wasser)=>!probe&&p.hp>0&&k.gefahr<=0&&!Reitet&&!Wasser.Schwimmt&&(wasser?s.wegwasser>0:s.wegbrot>0);
 // Brot heilt in Ruhe, Wasser nimmt die Erschöpfung. Beides nur außerhalb des Kampfes.
 public bool WegzehrungNutzen(bool wasser,out string text){
  if((wasser?s.wegwasser:s.wegbrot)<=0){text=wasser?"Der Wasserschlauch ist leer.":"Das Brot ist aufgegessen.";return false;}
  if(!WegzehrungMoeglich(wasser)){text="Dafür brauchst du festen Boden und Ruhe.";return false;}
  if(wasser){
   var a=s.ausdauer;if(a==null||a.kurz<.02f&&a.lang<.02f){text="Du bist nicht durstig.";return false;}
   a.kurz=Mathf.Max(0,a.kurz-.6f);a.lang=Mathf.Max(0,a.lang-.35f);s.wegwasser--;text="Getrunken. Noch "+s.wegwasser+(s.wegwasser==1?" Schluck.":" Schlucke.");
  }else{
   if(p.hp>=fx.hp){text="Du bist nicht verletzt.";return false;}
   Heile(fx.hp*.25f);s.wegbrot--;text="Gegessen. Noch "+s.wegbrot+(s.wegbrot==1?" Brot.":" Brote.");
  }
  geaendert=true;return true;
 }
}
// Reiter „Ausrüstung“ der Erstellung und die Wegzehrung in der Tasche
public partial class Ablauf {
 void ErAusruestung(float x,float y,float b,float ende){
  var l=Startausruestung.Liste(er.klasse,er.herkunft);float t=u.textSkala;bool eng=t>1.35f;
  float fuss=eng?0:24,h=Mathf.Min(52,(ende-y-fuss)/l.Length),g=h-6;
  foreach(var z in l){
   Gegenstandsbild(z.bild,x,y,g);u.Rahmen(x,y,g,g,Druck.Linie,.7f);
   if(eng||h<40)u.Wort(z.name,x+g+12,y+g*.5f,Mathf.Min(16,h*.42f/t*1.3f),Druck.Elfen,3,0,0,1,b-g-12);
   else{u.Wort(z.name,x+g+12,y+g*.5f-9*t,16,Druck.Elfen,3,0,0,1,b-g-12);u.Wort(z.text,x+g+12,y+g*.5f+10*t,13,Druck.Text,0,0,0,1,b-g-12);}
   y+=h;
  }
  if(fuss>0)ErAbsatz("An dich gebunden: nicht verkäuflich, nicht zu verschenken.",x,y,b,ende+6,Druck.Grau,14);
 }
 void WegzehrungZeile(float x,float y,float b){
  var s=fahrt.s;string tool=Startausruestung.Werkzeug(s.herkunft);if(s.wegbrot+s.wegwasser==0&&!s.besitz.Exists(a=>a.start>0))return;
  float k=(b-24)/3;
  if(u.Knopf("Brot essen   ·   "+s.wegbrot,x+44,y,k-44,40,false,fahrt.WegzehrungMoeglich(false),1,14)){fahrt.WegzehrungNutzen(false,out string m);taschenMeldung=m;}Gegenstandsbild("start_brot",x,y,40,s.wegbrot>0?1:.45f);
  if(u.Knopf("Wasser trinken   ·   "+s.wegwasser,x+k+56,y,k-44,40,false,fahrt.WegzehrungMoeglich(true),1,14)){fahrt.WegzehrungNutzen(true,out string m);taschenMeldung=m;}Gegenstandsbild("start_wasser",x+k+12,y,40,s.wegwasser>0?1:.45f);
  if(tool!=null){float tx=x+2*(k+12);Gegenstandsbild(Startausruestung.WerkzeugBild(s.herkunft),tx,y,40);u.Wort(tool,tx+50,y+20,15,Druck.Elfen,3,0,0,1,k-52);}
 }
}
}
