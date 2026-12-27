using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int siedlungsBauArt;
 string siedlungsMeldung="";
 bool siedlungsSuche;
 void SiedlungSucheStart(Fahrt f,float radius){
   if(siedlungsSuche)return;siedlungsSuche=true;siedlungsMeldung="Bauplatzsuche läuft …";
   StartCoroutine(Siedlungen.SucheUndGruendeAsync(f,f.p.ort,radius,()=>fahrt==f&&fenster=="siedlung",(ok,text)=>{
     siedlungsSuche=false;if(fahrt!=f||fenster!="siedlung")return;
     siedlungsMeldung=ok?(Speichern()?text:text+" · Sicherung offen"):text;
   }));
 }
 void Siedlungsfenster(){
   var f=fahrt;var s=f.s;
   float breite=780+330*Clamp01(u.textSkala-1);float hoehe=Siedlungen.FuerGebiet(f.s,f.g.id)==null?500:846;
   float links=Platte("Eigenes Land","Siedlungen",breite,hoehe,out var oben);
   float x=links+34,y=oben+132;
   if(siedlungsBauArt<0||siedlungsBauArt>=Siedlungen.BauAnzahl)siedlungsBauArt=0;
   string grund=null;
   var sied=Siedlungen.FuerGebiet(s,f.g.id);
   if(sied==null){
     y=u.Absatz("Gründe hier ein eigenes Dorf. Der Platz muss am Wegenetz liegen, frei zugänglich sein und Abstand zu Leuchten und Altar halten. Splitter werden erst nach bestandener Prüfung abgezogen.",x,y,breite-68,15,Text)+14;
     u.Wort("Gründung prüfen",x,y,18,Gold,1);y+=28;
     y=u.Absatz("Am eigenen Standort wird deine aktuelle Position geprüft. Ist sie gesperrt, zu eng oder unerreichbar, bleibt der Stand unverändert. Die Suche findet den nächsten erlaubten Platz in der Nähe.",x,y,breite-68,14,Grau)+8;
     if(u.Knopf("Am eigenen Standort gründen",x,y,345,42,false,!siedlungsSuche))SiedlungSucheStart(f,0);
     if(u.Knopf("Freien Platz suchen und gründen",x+357,y,355,42,false,!siedlungsSuche))SiedlungSucheStart(f,26f);
     y+=58;
     u.Wort("Kosten der Gründung: "+Siedlungen.GruendungKosten+" Splitter   ·   Guthaben: "+s.splitter,x,y,15,Gold,1);
   }else{
     u.Wort(Siedlungen.Bezeichnung(sied),x,y,22,Elfen,3);y+=32;
     u.Wort("Stufe "+sied.stufe+" / 3   ·   Gebäude "+Siedlungen.Anzahl(sied)+" / "+Siedlungen.MaxBauten(sied.stufe)+"   ·   Fläche "+Siedlungen.Siedlungsradius(sied).ToString("F1")+" m   ·   Splitter "+s.splitter,x,y,14,Gold,1,0,0,1,breite-68);
     y+=28;
     string bestand="";
     for(int art=0;art<Siedlungen.BauAnzahl;art++){
       int n=Siedlungen.AnzahlBauten(sied,art);
       if(n>0)bestand+=(bestand==""?"":"   ·   ")+n+"× "+Siedlungen.BauName(art);
     }
     u.Absatz(bestand==""?"Noch keine Gebäude errichtet.":bestand,x,y,breite-68,14,Text);
     var profil=f.SiedlungsProfilFinden(sied.id);if(profil!=null)u.Wort("Entwicklung "+profil.grad.grad+" / 3 · Brot "+(f.Wirtschaft?.buch?.Frei(profil.lager,"brot")??0)+" · Wasser "+profil.wasserLager,x+410,y-28,13,Gold);
     y+=34;
     u.Wort("Gebäude wählen"+(sied.stufe==1&&Siedlungen.Anzahl(sied)<3&&sied.plaetze!=null?" · erste Plätze sind markiert":""),x,y,17,Gold,1);y+=28;
     for(int art=0;art<Siedlungen.BauAnzahl;art++){
       int spalte=art%4,reihe=art/4;
       bool frei=sied.stufe>=Siedlungen.BauStufe[art];
       float kx=x+spalte*179,kh=52+12*(u.textSkala-1),ky=y+reihe*(kh+4);
       bool druck=u.Knopf("",kx,ky,171,kh,siedlungsBauArt==art,frei);
       u.Wort(Siedlungen.BauName(art),kx+85,ky+17,15,frei?Elfen:Grau,1,1,0,1,160);
       u.Wort(Siedlungen.BauKosten[art]+" Splitter"+(frei?"":"  ·  "+Siedlungen.StufeName(Siedlungen.BauStufe[art])),kx+85,ky+kh-16,13,frei?Text:Grau,0,1,0,1,160);
       if(druck){
         siedlungsBauArt=art;siedlungsMeldung="";
       }
     }
     y+=126+24*(u.textSkala-1);
     int gewaehlt=siedlungsBauArt;
     var projekt=f.AktuelleBaustelle;bool aktiv=projekt!=null&&(projekt.status==1||projekt.status==2||projekt.status==5);
     bool kann=Siedlungen.KannBauen(sied,gewaehlt)&&!aktiv;
     u.Wort("Gewählt: "+Siedlungen.BauName(gewaehlt)+"   ·   "+Siedlungen.BauKosten[gewaehlt]+" Splitter   ·   Radius "+Siedlungen.BauRadius(gewaehlt).ToString("F1")+" m"+(kann?"":"   ·   Stufe oder Platz fehlt"),x,y,14,kann?Gold:Grau,1);
     y+=28;
     if(u.Knopf("Baustelle vor mir · 2 Holz",x,y,230,40,false,kann)){
       bool ok=f.SiedlungsBauStart(sied.id,gewaehlt,Siedlungen.BauVorne(f,gewaehlt),out grund);
       siedlungsMeldung=grund;if(ok){Speichern();Fenster("");return;}
     }
     if(u.Knopf("Freien Bauplatz suchen · 2 Holz",x+242,y,355,40,false,kann)){
       bool ok=Siedlungen.SucheBauplatz(f,sied.id,gewaehlt,f.p.ort,out var platz,out grund)&&f.SiedlungsBauStart(sied.id,gewaehlt,platz,out grund);
       siedlungsMeldung=grund;if(ok){Speichern();Fenster("");return;}
     }
     if(aktiv){u.Wort("Baustelle: "+(projekt.status==1?"Feldkraft unterwegs":projekt.status==5?"Feldkraft auf dem Rückweg":Mathf.FloorToInt(projekt.arbeit)+" / "+Mathf.CeilToInt(projekt.dauer)+" s")+" · "+projekt.grund,x,y+44,13,Gold);
       if(projekt.status!=5&&u.Knopf("Baustelle abbrechen",x+390,y+44,207,30)){f.SiedlungsBauAbbrechen(out grund);siedlungsMeldung=grund;Speichern();}}
     y+=62;
     if(sied.stufe<3){
       u.Wort("Ausbau zu "+Siedlungen.StufeName(sied.stufe+1)+"   ·   "+Siedlungen.AusbauKosten[sied.stufe]+" Splitter   ·   "+Siedlungen.AusbauHinweis(sied),x,y,14,Gold,1,0,0,1,breite-68);
       y+=28;
       if(profil==null||profil.grad.grad<sied.stufe)u.Wort("Benötigt gesicherten Entwicklungsgrad "+sied.stufe,x+370,y+20,14,Grau,0,0,0,1,330);
       if(u.Knopf("Siedlung ausbauen",x,y,355,40,false,Siedlungen.KannAusbauen(sied,s.splitter)&&profil!=null&&profil.grad.grad>=sied.stufe)){
         bool ok=Siedlungen.Ausbauen(f,sied.id,out grund);
         siedlungsMeldung=ok?Siedlungen.StufeName(sied.stufe)+" ausgebaut.":grund;
       }
     }else{
       u.Wort("Voll ausgebaut. Die Siedlung bleibt als eigene Stätte in deinem Spielstand erhalten.",x,y,14,Gold,1);
     }
   }
   if(sied!=null){
     int art=siedlungsBauArt;var bau=Siedlungen.NaheBau(f,art);
     if(bau!=null){
       float yy=oben+hoehe-236;
       if(art==0||art==1||art==7){
         if(u.Knopf((art==0||art==7)?"Im Wohnhaus erholen":"Am Brunnen erfrischen",x,yy,300,40)){
           bool ok=Siedlungen.Nutze(f,art,false,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;
         }
       }else if(art==2){
         if(u.Knopf("Einlagern · "+bau.lager,x,yy,210,40)){
           bool ok=Siedlungen.Nutze(f,2,false,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;
         }
         if(u.Knopf("Entnehmen",x+220,yy,180,40)){
           bool ok=Siedlungen.Nutze(f,2,true,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;
         }
         if(u.Knopf("Brot +1",x+410,yy,130,40)){bool ok=f.SiedlungsBrotLiefern(sied.id,1,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;}
         if(u.Knopf("Holz +1",x+550,yy,130,40)){bool ok=f.SiedlungsHolzLiefern(sied.id,1,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;}
         if(u.Knopf("Wasser aus Eimer",x,yy+46,210,38)){bool ok=f.SiedlungsWasserLiefern(sied.id,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;}
         if(u.Knopf("Wasser verkaufen · "+f.SiedlungsWasserPreis(sied.id)+" M",x+220,yy+46,260,38,false,f.SiedlungsWasserPreis(sied.id)>0)){bool ok=f.SiedlungsWasserVerkaufen(sied.id,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;}
       }else if(art==3){if(u.Knopf("Werkstatt öffnen",x,yy,250,40,false,!f.probe&&f.k.gefahr<=0)){Fenster("schmiede");return;}}
       else if(art==6){
         if(u.Knopf("Brot an Wirt geben",x,yy,200,40)){bool ok=f.SchenkeLiefern("brot",1,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;}
         if(u.Knopf("Brot "+(2*(f.Wirtschaft?.buch?.Preis(0,"brot")??0))+" M",x+210,yy,170,40)){bool ok=f.SchenkeMahl("brot",out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;}
         if(u.Knopf("Milch geben",x+390,yy,140,40)){bool ok=f.SchenkeLiefern("milch",1,out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;}
         if(u.Knopf("Milch "+(2*(f.Wirtschaft?.buch?.Preis(0,"milch")??0))+" M",x+540,yy,140,40)){bool ok=f.SchenkeMahl("milch",out grund);siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;}
       }else u.Wort(art==4?"Marktstand: Lieferung bringt 4 Splitter.":"Das Tor lässt den Weg zwischen den Pfosten frei.",x,yy+12,14,Gold);
     }else u.Wort("Zum gewählten Gebäude gehen, um es zu nutzen.",x,oben+hoehe-216,14,Grau);
   }
   if(sied!=null&&f.Wirtschaft!=null&&(f.p.ort-f.Wirtschaft.NpcOrt).sqrMagnitude<=16){
     var einzug=f.SiedlungsEinzugFeldkraft();float yy=oben+hoehe-282;
     if(einzug==null){Siedlungsbau haus=null;var profil=f.SiedlungsProfilFinden(sied.id);if(sied.bauten!=null)foreach(var b in sied.bauten)if(b!=null&&Siedlungen.IstWohnung(b.art)){bool belegt=false;if(profil?.externe!=null)foreach(var e in profil.externe)if(e!=null&&e.haus==b.id)belegt=true;if(!belegt){haus=b;break;}}
       if(haus!=null&&u.Knopf("Feldkraft zum Einzug einladen",x,yy,355,36)){bool ok=f.SiedlungsEinzugStart(sied.id,haus.id,out grund);siedlungsMeldung=grund;if(ok){Speichern();Fenster("");return;}}
       if(haus==null&&u.Knopf("Wohnantrag der Feldkraft",x,yy,355,36)){bool ok=f.SiedlungsWohnantrag(sied.id,"dorf.feldkraft",out grund);siedlungsMeldung=grund;if(ok){Speichern();Fenster("");return;}}
     }else if(einzug.status==2&&u.Knopf("Feldkraft zur Arbeit bitten",x,yy,355,36)){if(f.SiedlungsWegZurArbeit(out grund)){Speichern();Fenster("");return;}siedlungsMeldung=grund;}
     else if(einzug.status==4&&u.Knopf("Feldkraft nach Hause bitten",x,yy,355,36)){if(f.SiedlungsWegNachHause(out grund)){Speichern();Fenster("");return;}siedlungsMeldung=grund;}
   }
   if(sied!=null){var profil=f.SiedlungsProfilFinden(sied.id);if(profil!=null&&u.Knopf(profil.selbstbau?"Eigenbau: an":"Eigenbau: aus",x+370,oben+hoehe-120,260,40,profil.selbstbau)){
     bool ok=f.SiedlungsAutoBauSetzen(sied.id,!profil.selbstbau);siedlungsMeldung=ok?"Eigenbau nutzt Holz aus dem Speicher und deine Splitter.":"Baurecht fehlt.";if(ok)Speichern();}}
   if(sied!=null&&f.Schmied!=null&&f.Schmied.haus==0&&(f.p.ort-f.Schmied.Ort).sqrMagnitude<=16){
     Siedlungsbau haus=null;if(sied.bauten!=null)foreach(var b in sied.bauten)if(b!=null&&Siedlungen.IstWohnung(b.art)){var profil=f.SiedlungsProfilFinden(sied.id);bool belegt=profil?.einzug!=null&&profil.einzug.haus==b.id;if(profil?.externe!=null)foreach(var e in profil.externe)if(e!=null&&e.haus==b.id)belegt=true;if(!belegt){haus=b;break;}}
     if(haus!=null&&u.Knopf("Schmied zum Einzug einladen",x+370,oben+hoehe-282,300,36)){bool ok=f.SiedlungsSchmiedEinzugStart(sied.id,haus.id,out grund);siedlungsMeldung=grund;if(ok){Speichern();Fenster("");return;}}
     if(haus==null&&u.Knopf("Wohnantrag des Schmieds",x+370,oben+hoehe-282,300,36)){bool ok=f.SiedlungsWohnantrag(sied.id,SchmiedPerson.Id,out grund);siedlungsMeldung=grund;if(ok){Speichern();Fenster("");return;}}
   }
   if(sied!=null&&f.Wirt!=null&&f.Wirt.haus==0&&(f.p.ort-f.Wirt.Ort).sqrMagnitude<=16&&!(f.Schmied!=null&&f.Schmied.haus==0&&(f.p.ort-f.Schmied.Ort).sqrMagnitude<=16)){
     Siedlungsbau haus=null;var profil=f.SiedlungsProfilFinden(sied.id);if(sied.bauten!=null)foreach(var b in sied.bauten)if(b!=null&&Siedlungen.IstWohnung(b.art)){bool belegt=profil?.einzug!=null&&profil.einzug.haus==b.id;if(profil?.externe!=null)foreach(var e in profil.externe)if(e!=null&&e.haus==b.id)belegt=true;if(!belegt){haus=b;break;}}
     if(haus!=null&&u.Knopf("Wirt zum Einzug einladen",x+370,oben+hoehe-282,300,36)){bool ok=f.SiedlungsWirtEinzugStart(sied.id,haus.id,out grund);siedlungsMeldung=grund;if(ok){Speichern();Fenster("");return;}}
     if(haus==null&&u.Knopf("Wohnantrag des Wirts",x+370,oben+hoehe-282,300,36)){bool ok=f.SiedlungsWohnantrag(sied.id,WirtPerson.Id,out grund);siedlungsMeldung=grund;if(ok){Speichern();Fenster("");return;}}
   }
   var offenerWohnantrag=f.AktuelleBaustelle;if(sied!=null&&offenerWohnantrag!=null&&offenerWohnantrag.status==3&&!string.IsNullOrEmpty(offenerWohnantrag.bewerber)&&(f.p.ort-offenerWohnantrag.Platz).sqrMagnitude<=36&&u.Knopf("Wohnantrag freigeben",x+370,oben+hoehe-324,300,36)){bool ok=f.SiedlungsWohnantragFreigeben(out grund);siedlungsMeldung=grund;if(ok)Speichern();}
   int lieferwert=Siedlungen.NaheBau(f,4)!=null?4:3;
   if(sied!=null&&f.g.Bruch&&u.Knopf("Glutschuppe liefern · "+lieferwert+" Splitter",x,oben+hoehe-120,355,40)){
     bool ok=Siedlungen.Liefere(f,sied.id,out grund);
     siedlungsMeldung=ok?(Speichern()?grund:grund+" · Sicherung offen"):grund;
   }
   if(!string.IsNullOrEmpty(siedlungsMeldung))u.Absatz(siedlungsMeldung,x,oben+hoehe-64,breite-68,14,Elfen);
 }
}
}
