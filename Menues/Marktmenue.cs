using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int marktOrt=-1;
 string marktMeldung;
 float marktNaechsterKlick;
 void MarktHinweis(){
   var f=fahrt;if(!f.g.Bruch||f.probe||!string.IsNullOrEmpty(fenster))return;
   BedarfsHinweis();WirtschaftHinweis();WeideHinweis();StammHinweis();StoerungsHinweis();HausHinweis();MitreiseZeilen();
   if(f.Markt.routen.Count>0){
     var ge=f.Markt.routen[0];
     bool nahe=(f.p.ort-f.Handelsposition(ge)).sqrMagnitude<144;
     if(ge.GeleitStatus==1)Lage(ge.UeberfallPhase==2&&nahe?"Händler "+Mathf.CeilToInt(100-ge.HaendlerSchaden)+" / 100 · Monster abwehren":"Geleit · Händler bis zum Ziel schützen");
     else if(ge.GeleitStatus==2)Lage("Geleit gescheitert",Rot);
     else if(nahe&&ge.GeleitStatus==0&&ge.UeberfallPhase<2&&f.k.gefahr<=0&&Handlung("Geleit annehmen · 25 Münzen")){
       if(f.GeleitAnnehmen())Speichern();
     }
     if(nahe&&ge.RastZeit<=0&&ge.Ziel==4&&ge.Fortschritt>=1&&!f.VorortKraftArbeitet())Lage("Lagerkraft fehlt · Fracht wartet auf Entladung",Gold);
     if(nahe&&ge.RastZeit>0)Lage("Der Händler ruht sich aus.",Gold);
     if(nahe&&ge.WegGesperrt)Lage("Wagenweg blockiert · Hindernis oder tiefes Wasser",Rot);
     if(nahe&&ge.Festgefahren&&ge.PannenGrund>0){
       string grund=ge.PannenGrund==3?(f.Markt.zugtier?"Schlamm und erschöpftes Zugtier":"Schlamm und erschöpfter Händler"):ge.PannenGrund==1?"Der Wagen steckt im weichen Boden":ge.PannenGrund==2?"Die Steigung ist zu steil":"Zu wenig Zugkraft";
       Lage(grund+" · anschieben oder Bergung abwarten",Gold);
     }

     if(ge.GeleitStatus==1&&ge.UeberfallPhase==2&&ge.HaendlerSchaden>0&&(f.p.ort-f.Handelsposition(ge)).sqrMagnitude<=16&&Handlung("Händler heilen · 1 Trank")){
       if(f.GeleitHeilen())Speichern();
     }
     if(ge.GeleitStatus==1&&Handlung("Geleit abbrechen")){
       if(f.GeleitAbbrechen())Speichern();
     }
     if(nahe&&ge.UeberfallPhase==1)Lage("Achtung: Monster lauern voraus",Rot);
   }
   if(f.Markt.routen.Count==0&&f.Markt.verletzung>0&&(f.p.ort-f.HaendlerStandort()).sqrMagnitude<=16&&Handlung("Händler versorgen · 1 Trank",f.k.gefahr<=0)){
     if(f.HaendlerVersorgen())Speichern();
   }
   if(f.HaendlerErreichbar()&&Handlung("Händler ansprechen")){
     reisehandelMeldung=null;reisehandelNaechsterKlick=0;Fenster("reisender");return;
   }
   if(f.k.gefahr>0)return;
   if(f.Markt.routen.Count>0){
     var route=f.Markt.routen[0];
     if(route.Festgefahren&&!route.Angehalten&&(f.p.ort-f.Handelsposition(route)).sqrMagnitude<16){
       if(Handlung("Karren anschieben")){if(f.WagenAnschieben())Speichern();}
     }
   }
   for(int i=0;i<5;i++){
     if(!f.MarktOrt(i))continue;
     int ort=i;
     if(Vector2.Distance(f.p.ort,f.MarktPosition(ort))>8)continue;
     if(Handlung("Markt · "+f.MarktName(ort))){
       marktOrt=ort;marktMeldung=null;marktNaechsterKlick=0;Fenster("markt");
     }
     PostZeile();
     break;
   }
 }
 void Marktseite(){
   var f=fahrt;
   if(!f.MarktOrt(marktOrt)||Vector2.Distance(f.p.ort,f.MarktPosition(marktOrt))>8||f.k.gefahr>0){Fenster("");return;}
   const float b=960;float h=f.Wirtschaft==null?560:marktOrt==1?826:marktOrt==0?690:560;
   float x=Platte("Markt",f.MarktName(marktOrt),b,h,out float y)+32;if(fenster!="markt")return;
   bool handelOffen=marktOrt!=4||f.VorortKraftArbeitet();var w=f.Wirtschaft?.buch;
   u.Symbol("muenze",x+7,y+130,9,Gold);u.Wort(f.Markt.muenzen+" Münzen",x+24,y+130,17,Elfen,1);
   if(!handelOffen)u.Wort("Lagerkraft abwesend · Handel wartet",x+b-64,y+130,15,Rot,1,2);
   else if(marktOrt==0&&f.WirtschaftOrtsbild!=null)u.Wort("Versorgung · Stufe "+f.WirtschaftOrtsbild.StufeEinwohner,x+b-64,y+130,15,Text,0,2);
   u.Wort("Ware",x+12,y+160,14,Gold,1);u.Wort("Am Markt",x+330,y+160,14,Gold,1,1,0,1,96);u.Wort("Bei dir",x+430,y+160,14,Gold,1,1,0,1,84);u.Trenner(x,y+173,b-64,.5f);
   float yy=y+182;const float zh=50;
   // Eine Zeile je Ware: Name, Bestand, eigener Vorrat, Kauf und Verkauf zu festen Plätzen
   int Ware(string name,string frei,int mein,int kauf,int verkauf,bool darf,string hinweis=null){
     u.Mulde(x-4,yy,b-56,zh-6,.55f,Stil.Bronze,.28f);
     Warenbild(name,x+6,yy+4,36);u.Wort(name,x+54,yy+22,16,Elfen,1,0,0,1,208);u.Wort(frei,x+330,yy+22,15,Text,0,1,0,1,110);u.Wort(""+mein,x+430,yy+22,15,mein>0?Elfen:Grau,1,1);
     int tat=0;
     if(kauf>0&&u.Knopf("Kaufen · "+kauf,x+490,yy+4,190,36,false,darf,1,14))tat=1;
     if(verkauf>0&&u.Knopf("Verkaufen · "+verkauf,x+692,yy+4,190,36,false,darf&&mein>0,1,14))tat=2;
     yy+=zh;if(tat==0||Time.unscaledTime<marktNaechsterKlick)return 0;
     marktNaechsterKlick=Time.unscaledTime+.3f;return tat;
   }
   void Ergebnis(bool ok,string was,string nicht)=>marktMeldung=ok?(Speichern()?was+" gesichert":was+" erfolgt · Sicherung offen"):nicht;
   for(int art=0;art<6;art++){
     int lager=f.Markt.bestand[marktOrt*6+art],offen=f.MarktVerfuegbar(marktOrt,art);
     int t=Ware(Fahrt.Jagdstoffe[art],offen==lager?""+offen:offen+" von "+lager,f.s.vorrat[art],f.MarktPreis(marktOrt,art),f.MarktVerkaufspreis(marktOrt,art),handelOffen);
     if(t==1)Ergebnis(f.MarktKauf(marktOrt,art),"Kauf","Kauf nicht möglich");else if(t==2)Ergebnis(f.MarktVerkauf(marktOrt,art),"Verkauf","Verkauf nicht möglich");
   }
   if(marktOrt==0&&w!=null){
     int p=w.Preis(0,"brot"),t=Ware("Brot",""+w.Frei("dorf.baecker","brot"),w.Bestand("spieler","brot"),p,Mathf.Max(1,p/2),handelOffen);
     if(t>0)Ergebnis(f.WirtschaftBrotMarkt(t==1),t==1?"Brotkauf":"Brotverkauf",t==1?"Brotkauf nicht möglich":"Brotverkauf nicht möglich");
     p=w.Preis(0,"milch");t=Ware("Milch",""+w.Frei("dorf.hof","milch"),w.Bestand("spieler","milch"),p,Mathf.Max(1,p/2),handelOffen);
     if(t>0)Ergebnis(f.WirtschaftMilchMarkt(t==1),t==1?"Milchkauf":"Milchverkauf",t==1?"Milchkauf nicht möglich":"Milchverkauf nicht möglich");
     if(Ware("Bauholz",""+w.Frei("dorf.baecker","holz"),w.Bestand("spieler","holz"),w.Preis(0,"holz"),0,true)==1)Ergebnis(f.WirtschaftBauholzKaufen(),"Bauholz","Bauholz nicht verfügbar");
   }
   if(marktOrt==1&&w!=null){
     yy+=8;
     if(w.Orte.Count<2){if(u.Knopf("Lebensmittelmarkt einrichten",x,yy,340,42)){bool ok=f.AgrarMarktEinrichten();marktMeldung=ok?(Speichern()?"Lebensmittelmarkt eingerichtet":"Einrichtung erfolgt · Sicherung offen"):"Einrichtung nicht möglich";}}
     else{
       u.Wort("Lebensmittel",x,yy+18,18,Gold,3);u.Wort("Deine Marktkasse   "+f.AgrarKasse()+" Münzen",x+Mathf.Max(190,u.Breite("Lebensmittel",18,3)+24),yy+19,15,Text,0,0,0,1,380);
       if(u.Knopf("20 Münzen einzahlen",x+680,yy,202,36,false,true,1,14)){bool ok=f.AgrarKasseEinzahlen(20);marktMeldung=ok?(Speichern()?"Kasse finanziert":"Einzahlung erfolgt · Sicherung offen"):"Einzahlung nicht möglich";}
       yy+=42;string[] waren={"getreide","mehl","brot","milch"};
       foreach(string ware in waren){
        u.Mulde(x-4,yy,b-56,38,.55f,Stil.Bronze,.28f);Warenbild(ware,x+6,yy+4,30);u.Wort(f.AgrarName(ware),x+48,yy+19,15,Elfen,1,0,0,1,136);u.Wort(w.Frei("person.bedarf.kohlenwald",ware)+" frei  ·  "+f.AgrarPreis(1,ware)+" Münzen",x+190,yy+19,14,Text,0,0,0,1,216);
        bool Klick(string text,float kx)=>u.Knopf(text,kx,yy+3,148,32,false,true,1,14)&&Time.unscaledTime>=marktNaechsterKlick;
        if(Klick("2 bestellen",x+414)){marktNaechsterKlick=Time.unscaledTime+.3f;var auftrag=f.AgrarBestellen(ware,2);marktMeldung=auftrag!=null?(Speichern()?"Bestellung unterwegs":"Bestellung erfolgt · Sicherung offen"):"Nicht möglich: "+w.Grund;}
        if(Klick("1 kaufen",x+574)){marktNaechsterKlick=Time.unscaledTime+.3f;Ergebnis(f.AgrarKaufen(ware),"Kauf","Kauf nicht möglich");}
        if(Klick("1 abgeben",x+734)){marktNaechsterKlick=Time.unscaledTime+.3f;bool ok=f.AgrarEinlagern(ware,1);marktMeldung=ok?(Speichern()?"Ware eingelagert":"Abgabe erfolgt · Sicherung offen"):"Keine Ware im Beutel";}
        yy+=42;
       }
     }
   }
   u.Wort(marktMeldung??"Wenig Bestand erhöht den Preis, großer Bestand senkt ihn.",x,y+h-32,15,marktMeldung!=null?Gold:Grau,marktMeldung!=null?1:0,0,0,1,b-64);
 }
}
}
