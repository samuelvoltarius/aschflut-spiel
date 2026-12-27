using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 bool bedarfSucheLaeuft;
 System.Collections.IEnumerator BedarfNachbestellungSuchen(Fahrt f){
  bedarfSucheLaeuft=true;bool ergebnis=false;var b=f.Markt.bedarf;var suche=f.BedarfNachbestellenGestuft(v=>ergebnis=v);
  while(fahrt==f&&f.Markt.bedarf==b&&b!=null&&(b.Status==2||b.Status==3)&&b.Nachbestellt==0&&f.p.hp>0&&f.k.gefahr<=0&&(f.p.ort-f.BedarfBewohnerOrt()).sqrMagnitude<=16&&suche.MoveNext())yield return null;
  bedarfSucheLaeuft=false;if(fahrt==f){if(ergebnis){Speichern();f.Anstoss("info",f.p.ort,text:"Nachbestellung reserviert.");}else f.Anstoss("info",f.p.ort,text:"Kein erreichbarer Vorrat verfügbar.");}
 }
 void BotenHinweis(Fahrt f,bool bei){var b=f.Bote;if(b==null)return;float x,y;
  if(f.BoteKannSprechen()&&Handlung("Boten nach seiner Suche fragen",f.k.gefahr<=0)){if(f.BoteBefragen()){f.Anstoss("info",f.p.ort,text:"Der Bote berichtet von seiner eigenen Wagensichtung.");Speichern();}else f.Anstoss("info",f.p.ort,text:"Der Bote hat den Wagen noch nicht gesehen.");}
  if(b.gesucht&&b.phase!=3){Ortstafel(365,154,out x,out y,"Der Bote ist noch nicht zurück");x+=14;y-=4;
   u.Absatz("Zuletzt vor "+Mathf.FloorToInt(Mathf.Max(0,f.k.zeit-b.sichtungZeit))+" s bei ("+Mathf.RoundToInt(b.sichtung.x)+", "+Mathf.RoundToInt(b.sichtung.y)+"). Suche entlang des vereinbarten Weges.",x,y+20,337,13,Text);
   if(bei&&!b.angenommen&&u.Knopf("Nach dem Boten suchen",x,y+65,300,38,false,f.k.gefahr<=0))if(f.BoteAnnehmen())Speichern();
   if(f.BoteVorOrt()&&u.Knopf("Dem Boten helfen",x,y+65,300,38,false,f.k.gefahr<=0))if(f.BoteFinden())Speichern();
   if(bei&&b.spielerHatSichtung&&b.spielerZeit>b.sichtungZeit&&u.Knopf("Eigene Botensichtung melden",x,y+104,300,38,false,f.k.gefahr<=0))if(f.BoteSichtungMelden())Speichern();
  }else if(bei&&b.phase==3&&b.gefunden&&!b.lohn){if(f.BedarfKasse()>=15){if(Handlung("Dank für die Botensuche · 15 Münzen",f.k.gefahr<=0,true))if(f.BoteLohn())Speichern();}else Lage("Die persönliche Auftraggeberkasse hat zu wenig Münzen.");}
 }
 void BedarfsHinweis(){
   var f=fahrt;var b=f.Markt.bedarf;if(b==null)return;
   bool bei=(f.p.ort-f.BedarfBewohnerOrt()).sqrMagnitude<=16;
   BotenHinweis(f,bei);
   bool sichtbar=b.Status==1&&bei||b.Status==2||b.Status==3||b.Status==4&&b.Geholfen&&!b.LohnGebucht&&bei;
   if(!sichtbar)return;
   bool suche=b.Status==2||b.Status==3,melden=bei&&b.SpielerHatSichtung&&b.SpielerSichtungZeit>b.SichtungZeit;
   float hoehe=!suche?b.Status==1?152:100:melden||bei&&f.Wirtschaft!=null?316:b.AgrarFracht==0&&(bei||b.Nachbestellt>0)?272:194;
   Ortstafel(365,hoehe,out float x,out float y,b.Status==1?"Bewohner von "+f.MarktName(b.Ziel):b.Status==4?"Dank des Bewohners":"Vermisste Lieferung");x+=14;y+=34;
   if(b.Status>=1&&b.Status<=3)u.Wort("Lager "+f.BedarfLager(b)+" · Fehlbedarf "+b.Offen+" × "+f.BedarfWareName(b),x,y-20,13,Grau,1,0,0,1,340);
   if(b.Status==1&&bei){
     u.Absatz(f.BedarfAngebot(),x,y+22,337,13,Text);
     if(u.Knopf("Nachforschung annehmen",x,y+76,330,40,false,f.k.gefahr<=0))if(f.BedarfAnnehmen())Speichern();
   }else if(b.Status==2){
     u.Wort("Letzte Sichtung vor "+Mathf.FloorToInt(Mathf.Max(0,f.k.zeit-b.SichtungZeit))+" s: "+f.g.zones[f.g.Bezirk(b.Sichtung)].name,x,y,14,Gold,1,0,0,1,340);
     if(u.Knopf("Sichtung auf Karte",x,y+24,250,40)){Fenster("karte");Kartenort(b.Sichtung,"Letzte Sichtung");return;}
     if(!b.Spur&&(f.p.ort-b.Sichtung).sqrMagnitude<=25&&u.Knopf("Spur untersuchen",x,y+72,250,40))if(f.BedarfSpur())Speichern();
     if(b.Spur){
       var r=f.Markt.routen.Count==1?f.Markt.routen[0]:null;
       Vector2 q=r!=null&&r.HandelsNr==b.Reise?f.Handelsposition(r):b.Sichtung;
       if((f.p.ort-q).sqrMagnitude<=36&&u.Knopf("Ursache vor Ort prüfen",x,y+72,285,40)){
         if(f.BedarfUntersuchen())Speichern();
       }else u.Wort("Folge dem Handelsweg und suche den Wagen.",x,y+79,13,Text);
     }
   }else if(b.Status==3){
     u.Wort("Fehlende Ware: "+b.Offen+" × "+f.BedarfWareName(b),x,y,14,Gold,1,0,0,1,340);
     u.Absatz(f.BedarfGrund(),x,y+22,337,13,Text);
     if(bei&&u.Knopf("Eine Einheit Ersatz liefern",x,y+74,295,40,false,f.k.gefahr<=0))if(f.BedarfAbgeben())Speichern();
   }
   if((b.Status==2||b.Status==3)&&u.Knopf("Nachforschung abbrechen",x,y+124,285,38))if(f.BedarfAbbrechen())Speichern();
   if((b.Status==2||b.Status==3)&&b.AgrarFracht==0){
     if(bei&&b.Nachbestellt==0&&b.SeitMangel<20)u.Wort("Nachbestellung in "+Mathf.CeilToInt(20-b.SeitMangel)+" s möglich",x,y+179,13,Grau,1);
     if(bei&&b.SeitMangel>=20&&b.Nachbestellt==0&&u.Knopf(bedarfSucheLaeuft?"Wegsuche läuft …":"Nachbestellung reservieren",x,y+170,300,38,false,f.k.gefahr<=0&&!bedarfSucheLaeuft))StartCoroutine(BedarfNachbestellungSuchen(f));
     if(b.Nachbestellt>0){
       u.Wort("Reserviert: "+b.Nachbestellt+" × bei "+f.MarktName(b.NachbestellOrt)+(b.NachbestellMeter>0?" · Weg ca. "+Mathf.RoundToInt(b.NachbestellMeter)+" m":""),x,y+174,13,Gold,1);
       if((f.p.ort-f.MarktPosition(b.NachbestellOrt)).sqrMagnitude<=64&&u.Knopf("Reservierte Ware kaufen · "+f.MarktPreis(b.NachbestellOrt,b.Art),x,y+196,330,38,false,f.k.gefahr<=0))if(f.BedarfNachbestellungAbholen())Speichern();
     }
   }
   if(bei&&Handlung("Beobachtungen austauschen",f.k.gefahr<=0)){if(f.FolgenGespraechMarkt()>0)Speichern();}
   if(bei&&b.SpielerHatSichtung&&b.SpielerSichtungZeit>b.SichtungZeit&&u.Knopf("Eigene Wagensichtung berichten",x,y+224,330,38,false,f.k.gefahr<=0))if(f.BedarfSichtungMelden())Speichern();
   if(b.Status==4&&b.Geholfen&&!b.LohnGebucht&&bei){
     if(f.BedarfKasse()>=15){if(u.Knopf("Dank des Bewohners · 15 Münzen",x,y+24,330,40))if(f.BedarfLohn())Speichern();}
     else u.Absatz("Die persönliche Auftraggeberkasse reicht derzeit nicht für den Dank.",x,y+24,330,13,Text);
   }
   if(bei&&(b.Status==2||b.Status==3)&&f.Wirtschaft!=null)u.Wort("Persönliche Auftraggeberkasse: "+f.BedarfKasse()+" Münzen",x,y+271,13,Gold,0,0,0,1,340);
 }
}
}
