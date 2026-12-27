using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 float reisehandelNaechsterKlick;
 string reisehandelMeldung;
 void ReisenderSeite(){
   var f=fahrt;if(!f.HaendlerErreichbar()){Fenster("");return;}
   var r=f.Markt.routen[0];float b=720,h=490,x=Platte("Reisender Händler",f.MarktName(r.Start)+" → "+f.MarktName(r.Ziel),b,h,out float y);if(fenster!="reisender")return;y+=18;
   Warenbild(f.HandelsWareName(r),x+30,y+95,40);u.Wort(f.HandelsWareName(r)+"   ·   Wagen "+r.Menge+" / "+Fahrt.Reisekapazitaet+(r.AgrarFracht>0?" · bereits bestellt":" · Tasche "+f.s.vorrat[r.Art]),x+82,y+115,16,Text,0,0,0,1,b-112);
   u.Wort("Münzen "+f.Markt.muenzen,x+30,y+145,15,Gold,1);
   if(r.AgrarFracht==0&&u.Knopf("Kaufen · "+f.Reisekaufpreis(r),x+30,y+190,270,42)&&Time.unscaledTime>=reisehandelNaechsterKlick){
     reisehandelNaechsterKlick=Time.unscaledTime+.3f;bool ok=f.ReiseKaufen();reisehandelMeldung=ok?(Speichern()?"Kauf gesichert":"Kauf erfolgt · Sicherung offen"):"Kauf nicht möglich";
   }
   if(r.AgrarFracht==0&&u.Knopf("Verkaufen · "+f.Reiseverkaufspreis(r),x+315,y+190,270,42)&&Time.unscaledTime>=reisehandelNaechsterKlick){
     reisehandelNaechsterKlick=Time.unscaledTime+.3f;bool ok=f.ReiseVerkaufen();reisehandelMeldung=ok?(Speichern()?"Verkauf gesichert":"Verkauf erfolgt · Sicherung offen"):"Verkauf nicht möglich";
   }
   if(u.Knopf(f.Markt.zugtier?"Zugtier ausspannen":"Zugtier anspannen",x+30,y+250,270,42)){
     reisehandelMeldung=f.ZugtierWunsch()?"Der Wagen hält zum Wechsel an.":"Wechsel hier nicht möglich.";
     Speichern();
   }
   if(f.Markt.zugtier){
     u.Wort("Futter "+f.Markt.zugFutter+" · Wasser "+f.Markt.zugWasser,x+315,y+255,14,Text);
     if(u.Knopf("Vorräte ergänzen · 4 Münzen",x+315,y+286,300,42)){
       reisehandelMeldung=f.ZugProviant()?"Vorräte ergänzt.":"Vorräte nicht verfügbar.";Speichern();
     }
     u.Wort("Futterbedarf "+Mathf.RoundToInt(f.Markt.zugHunger*100)+" % · Durst "+Mathf.RoundToInt(f.Markt.zugDurst*100)+" %",x+30,y+310,14,Gold);
   }
   if(reisehandelMeldung!=null)u.Wort(reisehandelMeldung,x+30,y+370,14,Gold);
   u.Wort("Der Händler hält für Futter und Wasser an.",x+30,y+415,13,Grau);
 }
}
}
