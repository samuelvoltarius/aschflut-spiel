using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Z57.2 / Z58 · Dienste der Schmiedewacht, eigene Kartenmarken und Heimort.
// Jeder Eintrag liest den echten Zustand; fehlt ein Bewohner oder Bau, sagt die Tafel das, statt einen Dienst zu erfinden.
public sealed class Ortsdienst {
 public string name,wer,stand;public bool offen;public Vector2? ort;
}
[Serializable] public sealed class Kartenmarke { public Vector2 ort;public string name; }
public partial class Fahrt {
 public const int MaxMarken=12;
 // Wirt und Schmied: 0 ohne Haus bei der Arbeit, 1 Heimweg, 2 Ruhe, 3 Weg zur Arbeit, 4 Arbeit.
 static string Dienststand(int status,string offen)=>status==1?"geht nach Hause, öffnet am Morgen":status==2?"schläft, öffnet am Morgen":status==3?"ist auf dem Weg zur Arbeit":offen;
 public List<Ortsdienst> Ortsdienste(){
   var l=new List<Ortsdienst>(10);if(!g.Bruch||probe)return l;
   void Dazu(string name,string wer,string stand,bool offen,Vector2? ort)=>l.Add(new Ortsdienst{name=name,wer=wer,stand=stand,offen=offen,ort=ort});
   var st=g.shrines;bool nacht=Nachtzeit;
   Dazu("Wache","Vesper",nacht?"hält Nachtwache":"Auskunft und Einweisung",true,st[8].P);
   var w=Wirt;
   if(w!=null){
     bool auf=w.status==0||w.status==4,gefahr=SiedlungsBauGefahr(w.Ort);
     Dazu("Herberge","Wirt",gefahr?"geschlossen, Feinde sind in der Nähe":Dienststand(w.status,"schenkt aus"),auf&&!gefahr,w.Arbeitsort);
   }else if(DorfdienstDa){bool heil=HausBewohnbar(Dorfdienste.Gasthaus);Dazu("Herberge",DienstName(Dorfdienste.Wirt),!heil?"Haus beschädigt, kein Lager":DorfgasthausOffen?"Lager für Gefallene, kostet nichts":"geschlossen, Feinde sind in der Nähe",DorfgasthausOffen,DienstPlatz(Dorfdienste.Wirt));
   }else Dazu("Herberge","niemand","noch keine Schankstube gebaut",false,null);
   Dazu("Klassenlehre",AusbilderDa(AktiveKampfklasse)?AusbilderName(AktiveKampfklasse):"Runenstein","Runen und Talente, "+TasteAnsprechen+" am Runenstein",true,AusbilderDa(AktiveKampfklasse)?AusbilderOrt(AktiveKampfklasse,out _):st[6].P);
   var m=Schmied;
   if(m!=null){bool auf=m.status==0||m.status==4;Dazu("Berufsausbildung","Schmied",Dienststand(m.status,"arbeitet und lehrt am Amboss"),auf,m.Arbeitsort);}
   else Dazu("Berufsausbildung","niemand","kein Schmied im Ort",false,null);
   bool markt=MarktOrt(0);Dazu("Markt",markt?MarktName(0):"niemand",markt?"Tausch und Bedarf am Platz":"kein Markt",markt,markt?MarktPosition(0):(Vector2?)null);
   var b=Bote;bool weg=b!=null&&b.phase!=3;
   Dazu("Post",weg?"Bote":markt?"Poststelle":"niemand",!weg?(markt?"Briefe und Pakete am Markt":"kein Bote unterwegs"):b.phase==2?"Bote ist verletzt":b.phase==1?"Bote kehrt zurück":"Bote trägt eine Bestellung aus",weg?b.phase<2:markt,weg?(b.phase!=2?b.ort:(Vector2?)null):markt?MarktPosition(0):(Vector2?)null);
   Dazu("Lager","Truhe der Wacht",s.lager.Count+" Stücke eingelagert",true,g.altar.P);
   if(DorfdienstDa)Dazu("Stall",DienstName(Dorfdienste.Stall),!k.reittierBekannt?"versorgt deine Tiere":Reitet?"du sitzt im Sattel":"versorgt Tiere, holt dein Reittier",true,DienstPlatz(Dorfdienste.Stall));
   else Dazu("Stall",k.reittierBekannt?"dein Reittier":"niemand",k.reittierBekannt?(Reitet?"du sitzt im Sattel":"steht bereit"):"kein Reittier bekannt",k.reittierBekannt,k.reittierBekannt?(Reitet?p.ort:k.reittierOrt):(Vector2?)null);
   Dazu("Heiler",DorfdienstDa?DienstName(Dorfdienste.Heiler):"Quellstein","füllt Leben und Rubintränke",true,DorfdienstDa?DienstPlatz(Dorfdienste.Heiler):st[1].P);
   int offen=0;for(int i=0;i<3;i++)if(AuftragStufe(i)<3)offen++;
   Dazu("Anschläge","Auftragsbuch",offen==0?"keine offenen Aufträge":offen+(offen==1?" offener Auftrag":" offene Aufträge"),offen>0,null);
   return l;
 }
 // Heimort: gilt nur für die gewollte Heimkehr. Nach einer Niederlage entscheidet Rueckkehr.cs.
 public bool HerbergeAlsHeim=>k.heimort==1;
 public bool HerbergeMoeglich=>g.Bruch&&!probe&&Wirt!=null&&Siedlungen.FuerGebiet(s,g.id)!=null;
 public bool HeimortWaehlen(bool herberge){
   if(herberge&&!HerbergeMoeglich)return Sage("Dafür braucht der Ort eine Schankstube mit Wirt.");
   k.heimort=herberge?1:0;geaendert=true;return true;
 }
 public Vector2 Heimziel(){
   return HerbergeAlsHeim&&HerbergeMoeglich?Gasthausplatz():g.altar.P;
 }
 // Freier Platz am Gasthaus; bei Gefahr oder ohne Rückweg bleibt es bei der Zuflucht.
 Vector2 Gasthausplatz(){
   if(SiedlungsBauGefahr(Wirt.Arbeitsort))return g.altar.P;
   var mitte=Wirt.Arbeitsort;
   for(float r=1.4f;r<=4.2f;r+=.7f)for(int i=0;i<12;i++){
     var q=mitte+Richtung(i*Mathf.PI/6)*r;
     // Nur ein Platz, von dem aus der Altar erreichbar ist, kann niemanden einsperren.
     if(g.Frei(q,.44f,Offen,true)&&g.suche.Finde(q,g.altar.P,Offen,heimProbe)&&heimProbe.Count>0&&(heimProbe[heimProbe.Count-1]-g.altar.P).sqrMagnitude<4)return q;
   }
   return g.altar.P;
 }
 readonly List<Vector2> heimProbe=new List<Vector2>();
 // Wer eine Fracht begleitet, darf sie nicht durch die Heimkehr zurücklassen.
 public string HeimSperre(){
   if(FaehrtMit)return "Steig zuerst vom Wagen.";
   var r=s.markt!=null&&s.markt.routen!=null&&s.markt.routen.Count>0?s.markt.routen[0]:null;
   return g.Bruch&&r!=null&&r.GeleitStatus==1?"Du begleitest eine Fracht. Bring sie ans Ziel oder brich das Geleit ab.":null;
 }
 public string MarkenName(Vector2 ort){
   Gebiet.Ort nah=null;float d=float.MaxValue;
   foreach(var z in g.zones){float e=(z.P-ort).sqrMagnitude;if(e<d){d=e;nah=z;}}
   return nah==null?"Eigene Marke":"Marke bei "+nah.name;
 }
 public int MarkeNahe(Vector2 ort,float weit){
   int best=-1;float d=weit*weit;
   for(int i=0;i<k.marken.Count;i++){float e=(k.marken[i].ort-ort).sqrMagnitude;if(e<=d){d=e;best=i;}}
   return best;
 }
 // Setzt eine Marke oder entfernt die vorhandene am selben Ort.
 public bool MarkeUmschalten(Vector2 ort,out string text){
   int i=MarkeNahe(ort,1.5f);
   if(i>=0){k.marken.RemoveAt(i);geaendert=true;text="Marke entfernt";return true;}
   if(k.marken.Count>=MaxMarken){text="Höchstens "+MaxMarken+" Marken. Entferne zuerst eine.";return false;}
   k.marken.Add(new Kartenmarke{ort=ort,name=MarkenName(ort)});geaendert=true;text="Marke gesetzt";return true;
 }
 static string Himmel(Vector2 d){
   string[] n={"Osten","Südosten","Süden","Südwesten","Westen","Nordwesten","Norden","Nordosten"};
   return n[((Mathf.RoundToInt(Mathf.Atan2(d.y,d.x)/(Mathf.PI/4))%8)+8)%8]; // Karte: +y zeigt nach Süden
 }
 // Erster Abzweig des wirklich begehbaren Wegs, von der Wacht aus gesehen.
 public string ErsterAbzweig(Vector2 ziel){
   if(!g.Bruch||!Daheim)return "";
   var weg=new List<Vector2>();if(!g.suche.Finde(p.ort,ziel,Offen,weg)||weg.Count==0)return "";
   var vor=p.ort;var tor=g.zones[0];
   foreach(var ende in weg){
     int n=Mathf.Max(1,Mathf.CeilToInt((ende-vor).magnitude/.5f));
     for(int i=1;i<=n;i++){
       var q=Vector2.Lerp(vor,ende,i/(float)n);if(tor.Rand(q)<=0)continue;
       foreach(var z in g.zones)if(z.id!=0&&z.Rand(q)<0)return " Verlass die Wacht nach "+Himmel(z.P-tor.P)+". Der erste Ort am Weg ist: "+z.name+".";
     }
     vor=ende;
   }
   return "";
 }
}
}
