using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Tafel an den Plätzen der Dorfkette. Alle Angaben, Preise und Regeln kommen aus Fahrt und Wirtschaftsbuch.
public partial class Ablauf {
 static readonly string[][] kettenRein={new string[0],new[]{"holz"},new string[0],new[]{"eisenerz","holzkohle"},new[]{"eisen","holz","holzkohle"},new string[0],new string[0],new string[0],new[]{"fell","rinde"}};
 static readonly string[][] kettenArbeit={new string[0],new[]{"holzkohle"},new[]{"graben","schoepfen"},new[]{"eisen"},new[]{"werkzeug","waffe"},new string[0],new string[0],new[]{"zeideln"},new[]{"lohgerben"}};
 bool KettenHinweis(){
  var f=fahrt;var d=f.Dorfkette;if(d==null)return false;var w=f.Wirtschaft.buch;
  const float b=340,in_=314;float x,y;
  if(f.KetteSpielerRezept!=""){
   float teil=f.KetteSpielerFortschritt/Max(.01f,f.KetteSpielerDauer);
   Ortstafel(b,58,out x,out y,"Arbeit: "+KettenTaetigkeit(f.KetteSpielerRezept));
   u.Wort(RoundToInt(100*teil)+" %",x+14,y+18,14,Elfen,1);u.Balken(x+14,y+34,150,6,teil,Gold);
   if(u.Knopf("Abbrechen",x+185,y+8,142,38))f.KetteSpielerAbbruch("Arbeit abgebrochen, nichts verbraucht.");
   return true;
  }
  int platz=f.KetteNahePlatz(),baum=f.KetteNaherBaum(),zeilen=0;
  foreach(var o in d.auftraege)if(o.stand<=2&&f.KetteAuftragOrt(o)&&zeilen<2)zeilen++;
  void Ergebnis(bool ok){if(ok)Speichern();else Melde(f.KetteSpielerGrund);}
  void Tun(string was){if(!f.KetteSpielerStart(was))Melde(f.KetteSpielerGrund);}
  // Bis zu zwei Aufträge stehen oben in der Tafel, beim Auftraggeber auch ohne Platz
  void Auftraege(ref float yy){
   int n=0;foreach(var o in d.auftraege){
    if(o.stand>2||!f.KetteAuftragOrt(o)||n>=2)continue;n++;
    u.Mulde(x+8,yy,b-16,48);Warenbild(o.ware,x+14,yy+8,32);bool knopf=o.art==0||d.werkAuftrag!=o.id;float lb=knopf?170:260;
    if(o.art==0){
     u.Wort(o.menge+" "+KettenWort(o.ware)+" für "+Fahrt.KetteOrtsname(o.geber),x+54,yy+16,14,Elfen,1,0,0,1,lb);u.Wort("Lohn "+o.lohn+" · bis Tag "+o.frist+", heute "+w.Tag,x+54,yy+34,14,Text,0,0,0,1,lb);
     if(u.Knopf(o.stand==0?"Annehmen":"Abliefern",x+232,yy+7,94,34,true,true,1,14)){Ergebnis(o.stand==0?f.KetteAnnehmen(o.id):f.KetteAbliefernSpieler(o.id));return;}
    }else{
     u.Wort("Bestellt: "+KettenWort(o.ware),x+54,yy+16,14,Elfen,1,0,0,1,lb);u.Wort(o.stand==2?"Fertig":d.werkAuftrag==o.id?"In Arbeit":"Wartet auf den Schmied",x+54,yy+34,14,o.stand==2?Gold:Text,0,0,0,1,lb);
     if(knopf&&u.Knopf(o.stand==2?"Abholen":"Abbrechen",x+232,yy+7,94,34,o.stand==2,true,1,14)){Ergebnis(o.stand==2?f.KetteAbholen(o.id):f.KetteBestellungAbbrechen(o.id));return;}
    }
    yy+=54;
   }
  }
  if(platz<0){
   if(zeilen>0){Ortstafel(b,zeilen*54+10,out x,out y,"Auftrag");float ay=y+4;Auftraege(ref ay);}
   if(baum<0)return zeilen>0;
   if(w.Frei("spieler","werkzeug")<1&&(f.p.ort-d.baeume[baum].P).sqrMagnitude>2.2f)return false;
   if(Handlung("Baum fällen · "+Fahrt.KetteStammholz(d.baeume[baum].hoehe)+" Holz"))Tun("faellen");return true;
  }
  var a=d.leute[platz];string eigen=KettenRegel.Waren[platz],betrieb=KettenRegel.Betriebe[platz];var rein=kettenRein[platz];var arbeit=kettenArbeit[platz];
  string person=Fahrt.KetteName(a.id)+": "+(a.grund==""?"arbeitet":a.grund);
  string hunger=a.hungerTage>=3?"Hungert seit "+a.hungerTage+" Tagen und arbeitet langsamer":a.hungerTage>0?"Hat heute noch nichts gegessen":"";
  string stand=platz==1&&d.meilerDauer>0?"Der Meiler brennt: "+RoundToInt(100*d.meiler/d.meilerDauer)+" %":platz==2?"Erz im Gang: "+d.erz+" · Wasser "+RoundToInt(100*d.grubenWasser)+" %":platz==6?"Fische im Becken: "+(d.fische>110?"viele":d.fische>50?"einige":"wenige"):platz==5?KettenAcker(w,d):platz==KettenRegel.Imker?"Waben zu "+RoundToInt(100*d.waben/ZeidelRegel.WabenMax)+" % voll, "+(f.KetteWabenReif?"reif zum Schneiden":"das Winterfutter bleibt im Stock"):"";
  string grund=f.KettePreisgrund(eigen);
  int defekt=f.KetteDefektAm(platz);string dazu=platz==2?"glockenerz":platz==0?"rinde":platz==KettenRegel.Imker?"wachs":"";bool fund=dazu!=""&&w.Frei(betrieb,dazu)>0,meister=platz==4&&w.Frei("spieler","glockenerz")>=2;
  const float z=19;const float dichte=z/14;
  u.Lupe(1);float Hoch(string t)=>t==""?0:u.Zeilen(t,in_,14,0)*z;
  string lehre=f.KetteLehrlingText(platz); // darunter ohne Lehrling der Knopf zum Vermitteln
  float hoehe=8+(lehre==""?42:Hoch(lehre)+4)+zeilen*54+Hoch(person)+Hoch(hunger)+Hoch(stand)+8+88+Hoch(grund)+(grund==""?0:6)+rein.Length*40+(platz==4?meister?114:76:arbeit.Length>0?42:0)+(defekt>=0?42:0)+(fund?40:0)+6;
  Ortstafel(b,hoehe,out x,out y,KettenRegel.Ortsname[platz]);
  float yy=y+6;Auftraege(ref yy);yy+=2;
  void Text_(string t,int farbe){if(t=="")return;u.Absatz(t,x+13,yy+z*.5f,in_,14,farbe,0,dichte);yy+=Hoch2(t);}
  float Hoch2(string t)=>u.Zeilen(t,in_,14,0)*z;
  Text_(person,Text);Text_(hunger,Rot);Text_(stand,Text);yy+=8;
  if(lehre!=""){yy-=4;Text_(lehre,Elfen);yy+=8;}
  else{if(u.Knopf("Lehrling vermitteln · "+LehrRegel.Lehrgeld+" Münzen Lehrgeld",x+12,yy,b-24,34,false,true,1,14)){if(f.KetteLehrlingVermitteln(platz)){Melde("Der Lehrling kommt.");Speichern();}else Melde(f.KetteSpielerGrund);}yy+=42;}
  if(defekt>=0){var bruch=Fahrt.Geraete[defekt];if(u.Knopf(bruch.name+" reparieren · "+bruch.menge+" "+KettenWort(bruch.material),x+12,yy,b-24,34,true,true,1,14))Tun("richten");yy+=42;}
  // Eigene Ware des Platzes: Bestand, Preis, Handel
  u.Mulde(x+8,yy,b-16,82);Warenbild(eigen,x+14,yy+6,34);
  u.Wort(KettenWort(eigen),x+56,yy+15,16,Elfen,1,0,0,1,150);u.Wort("Lager "+w.Frei(betrieb,eigen)+" · Tasche "+w.Frei("spieler",eigen),x+56,yy+34,14,Text,0,0,0,1,180);
  u.Wort(w.Preis(0,eigen)+" Münzen",x+b-18,yy+22,15,Gold,1,2,0,1,96);
  void Handel(string ware,bool kaufen)=>Ergebnis(f.KetteHandel(platz,ware,kaufen));
  if(u.Knopf("Kaufen",x+14,yy+45,152,32,false,true,1,14))Handel(eigen,true);
  if(u.Knopf("Verkaufen",x+174,yy+45,152,32,false,true,1,14))Handel(eigen,false);
  yy+=88;if(grund!=""){Text_(grund,Gold);yy+=6;}
  void Zeile(string r,string tat,bool kaufen){
   Warenbild(r,x+14,yy+3,32);u.Wort(KettenWort(r),x+56,yy+11,14,Elfen,1,0,0,1,120);u.Wort("Lager "+w.Frei(betrieb,r)+" · Tasche "+w.Frei("spieler",r),x+56,yy+28,14,Text,0,0,0,1,146);
   if(u.Knopf(tat+" · "+w.Preis(0,r),x+204,yy+3,128,32,false,true,1,14))Handel(r,kaufen);
   yy+=40;
  }
  if(fund)Zeile(dazu,"Kaufen",true);
  // Was der Platz zum Arbeiten ankauft
  foreach(var r in rein)Zeile(r,"Verkaufen",false);
  // Beim Schmied je Ware eine Zeile: selbst schmieden oder bestellen. Die Meisterwaffe erst mit zwei Glockenerz in der Tasche
  void Schmiede(string was){
   if(u.Knopf(KettenTaetigkeit(was),x+8,yy,204,34,true,true,1,14))Tun(was);
   if(u.Knopf("Bestellen · "+f.KetteBestellLohn(was),x+214,yy,118,34,false,true,1,14)){if(f.KetteBestellen(was)){Melde("Material und Lohn sind hinterlegt.");Speichern();}else Melde(f.KetteSpielerGrund);}
   yy+=38;
  }
  if(platz==4){foreach(var was in arbeit)Schmiede(was);if(meister)Schmiede("meisterwaffe");}
  else for(int i=0;i<arbeit.Length;i++){float kb=arbeit.Length==1?b-24:156;if(u.Knopf(KettenTaetigkeit(arbeit[i]),x+12+i*160,yy,kb,34,true,true,1,14))Tun(arbeit[i]);}
  return true;
 }
 static string KettenAcker(Ortswirtschaft w,KettenStand d){int reif=0,steht=0,schaden=0;foreach(int id in d.acker){var x=w.Feld(id);if(x==null||x.Zustand!=0)continue;steht++;if(w.Tag-x.Tag>=Ortswirtschaft.ReifeTage)reif++;schaden=Max(schaden,x.Schaden);}return steht+" von 5 Streifen bestellt, "+reif+" reif"+(schaden>0?", Schaden bis "+schaden+" %":"");}
 static string KettenWort(string ware)=>Fahrt.KetteWort(ware);
 static string KettenTaetigkeit(string was){switch(was){case "faellen":return "Baum fällen";case "graben":return "Erz brechen";case "schoepfen":return "Wasser schöpfen";case "holzkohle":return "Kohle brennen (4 Holz)";case "eisen":return "Eisen schmelzen (3 Erz, 2 Kohle)";case "werkzeug":return "Werkzeug schmieden";case "waffe":return "Waffe schmieden";case "meisterwaffe":return "Meisterwaffe schmieden";case "richten":return "Reparieren";case "zeideln":return "Waben schneiden (2 Honig, 1 Wachs)";case "lohgerben":return "Leder gerben (1 Fell, 1 Rinde)";default:return was;}}
}
}
