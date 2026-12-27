using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Fenster „gilde“ der gemeinsamen Welt. Daten und Befehle: Netzmiteinander.cs, Regeln: Doku/Wo-ist-was/miteinander.md. Der Server entscheidet alles.
public partial class Ablauf {
 int gildenReiter,gildenWahl,gildenAlt;string gildenName="",gildenGast="",gildenEnde="";
 void NetzGildeLoeschen(){gildenReiter=gildenWahl=gildenAlt=0;gildenName=gildenGast=gildenEnde="";}
 void NetzGildeOeffnen(){Fenster("gilde");hilfeMeldung="";sicherFrage="";gildenReiter=0;}

 void NetzGildeSeite(){
   var g=Gildenliste;if(!MiteinanderKopf(g!=null&&g.Drin?g.name:"Gilde",out float x,out float y,out float b,out float h))return;
   if(g==null){u.Wort("Deine Gilde wird geholt …",x,y+20,16,Text);return;}
   if(g.id!=gildenAlt){gildenAlt=g.id;gildenReiter=gildenWahl=0;gildenEnde=sicherFrage="";}
   if(!g.Drin){GildeOhne(g,x,y,b,h);return;}
   int rang=NetzGildenliste.Rang(g.rang),n=g.eingeladen.Length;string[] namen=rang>0?new[]{"Mitglieder","Einladen"+(n>0?" · "+n+" offen":""),"Verlassen"}:new[]{"Mitglieder","Verlassen"};
   gildenReiter=Clamp(gildenReiter,0,namen.Length-1);int neu=u.Reiter(namen,gildenReiter,x,y,200*namen.Length,38,15);
   if(neu!=gildenReiter){gildenReiter=neu;hilfeMeldung=sicherFrage="";FeldEnde();}
   u.Wort(NetzGildenliste.Rangname(g.rang)+" · "+g.mitglieder.Length+" von "+g.hoechstens,x+b,y+19,14,Text,0,2);y+=52;h-=52;
   if(gildenReiter==0)GildeMitglieder(g,rang,x,y,b,h);else if(rang>0&&gildenReiter==1)GildeGaeste(g,x,y,b,h);else GildeAustritt(g,rang,x,y,b,h);
 }
 void GildeOhne(NetzGildenliste g,float x,float y,float b,float h){
   y+=12;h-=12;
   u.Wort("Eine Gilde gründen",x,y+12,18,Gold,3);
   float yy=u.Absatz("Eine Gilde hat einen eigenen Chat und zeigt, wer gerade spielt. Gründen kostet nichts, geht aber nur einmal am Tag.",x,y+42,b,15,Text)+4;
   string grund=NamePruefen(gildenName,"gilde");bool los=Textfeld("gildenname",ref gildenName,x,yy,380,40,23,"Name der Gilde");
   if((u.Knopf("Gründen",x+392,yy,160,40,true,grund==""&&HilfeFrei)||los)&&grund==""&&HilfeFrei)MiteinanderTun(()=>GildeGruenden(gildenName,()=>gildenName=""));
   if(grund!=null)u.Absatz(grund==""?"Der Name ist frei.":grund,x+568,yy+(grund==""?20:10),b-568,14,grund==""?Stil.Gut:Stil.Schlecht,0,1.3f);
   yy+=62;u.Wort("Einladungen an dich",x,yy+12,18,Gold,3);yy+=32;float lh=y+h-yy;u.Mulde(x,yy,b,lh,.6f);
   if(g.einladungen.Length==0){u.Absatz("Gerade lädt dich keine Gilde ein.",x+16,yy+26,b-32,16,Text);return;}
   float zeile=20*u.textSkala,hoch=Max(54,2*zeile+12);RolleMitStick("gildenrufe");float zy=u.Rolle("gildenrufe",x+6,yy+6,b-20,lh-12)+1,re=x+b-26;bool erste=true;
   foreach(var r in g.einladungen){
     u.Mulde(x+8,zy,b-26,hoch,.5f);u.Wort(NetzText(r.name),x+22,zy+6+zeile*.5f,16,Elfen,1,0,0,1,b-350);u.Wort("Eingeladen von "+NetzText(r.vonName),x+22,zy+6+zeile*1.5f,14,Text,0,0,0,1,b-350);
     float ky=zy+hoch*.5f-19;
     if(u.Knopf("Beitreten",re-276,ky,138,38,erste,HilfeFrei))MiteinanderTun(()=>GildeAntworten(r.gilde,true));
     if(u.Knopf("Ablehnen",re-130,ky,130,38,false,HilfeFrei))MiteinanderTun(()=>GildeAntworten(r.gilde,false));
     erste=false;zy+=hoch+6;
   }
   u.RollEnde(zy);
 }
 void GildeMitglieder(NetzGildenliste g,int rang,float x,float y,float b,float h){
   int selbst=weltprobeLeitung?.Selbst??0;var wahl=Array.Find(g.mitglieder,p=>p.id==gildenWahl&&p.id!=selbst);
   const float fuss=58;float zeile=20*u.textSkala,hoch=Max(50,2*zeile+10),lh=h-fuss;
   u.Mulde(x,y,b,lh,.6f);RolleMitStick("gilde");float yy=u.Rolle("gilde",x+6,y+6,b-20,lh-12)+1;
   foreach(var p in g.mitglieder){
     if(yy>y-hoch&&yy<y+lh){
       if(p.id==selbst)u.Mulde(x+8,yy,b-26,hoch,.5f);
       else if(u.Zeile(x+8,yy,b-26,hoch,p==wahl)){gildenWahl=p==wahl?0:p.id;sicherFrage="";hilfeMeldung="";}
       PersonZeichen(p,x+8,yy+5,b-(p.id==selbst?90:40),zeile,NetzGildenliste.Rangname(p.rang),true);if(p.id==selbst)u.Wort("Du",x+b-32,yy+hoch*.5f,14,Gold,1,2);
     }
     yy+=hoch+5;
   }
   u.RollEnde(yy);
   float ky=y+h-44;if(wahl==null){u.Wort(g.mitglieder.Length>1?"Wähle jemanden aus, um zu flüstern oder zu schreiben.":"Noch bist du allein. Unter „Einladen“ holst du andere dazu.",x,ky+20,14,Text,0,0,0,1,b);return;}
   if(sicherFrage!=""){
     bool leitung=sicherFrage=="leitung";
     u.Wort(leitung?NetzText(wahl.name)+" führt dann die Gilde, du wirst Vertretung.":NetzText(wahl.name)+" wirklich entlassen?",x,ky+20,15,Stil.Warnung,1,0,0,1,b-330);
     if(u.Knopf("Doch nicht",x+b-140,ky,140,40,true))sicherFrage="";
     if(u.Knopf(leitung?"Ja, übergeben":"Ja, entlassen",x+b-308,ky,160,40,false,HilfeFrei))MiteinanderTun(()=>{if(leitung)GildeRang(wahl.id,"leitung");else GildeEntlassen(wahl.id);});
     return;
   }
   int sein=NetzGildenliste.Rang(wahl.rang);float kx=x;
   bool Kn(string t,float kb,bool frei=true){bool k=u.Knopf(t,kx,ky,kb,40,false,frei,1,14);kx+=kb+8;return k;}
   if(Kn("Flüstern",130,wahl.da&&ChatDa)){PersonFluestern(wahl.name);return;}
   if(Kn("Brief",100)){PersonBrief(wahl.name);return;}
   if(rang==2){
     if(Kn(sein==0?"Zur Vertretung machen":"Zum Mitglied machen",230,HilfeFrei))MiteinanderTun(()=>GildeRang(wahl.id,sein==0?"vertretung":"mitglied"));
     if(Kn("Leitung übergeben",190,HilfeFrei)){sicherFrage="leitung";hilfeMeldung="";}
   }
   if(g.DarfEntlassen(wahl)&&u.Knopf("Entlassen",x+b-140,ky,140,40,false,HilfeFrei,1,14)){sicherFrage="entlassen";hilfeMeldung="";}
 }
 void GildeGaeste(NetzGildenliste g,float x,float y,float b,float h){
   bool los=Textfeld("gildengast",ref gildenGast,x,y,330,40,23,"Name der Figur"),gut=gildenGast.Trim().Length>1&&HilfeFrei;
   if((u.Knopf("Einladen",x+342,y,160,40,true,gut)||los)&&gut)MiteinanderTun(()=>GildeEinladen(gildenGast,()=>gildenGast=""));
   u.Wort("Geht auch, wenn die Figur gerade nicht spielt.",x+518,y+20,14,Text,0,0,0,1,b-518);
   y+=56;h-=56;
   // Freunde ohne Tippen einladen
   float fx=x;bool kopf=false;if(Freundesliste!=null)foreach(var p in Freundesliste.freunde){
     if(Array.Exists(g.mitglieder,q=>q.id==p.id)||Array.Exists(g.eingeladen,q=>q.id==p.id))continue;
     if(!kopf){u.Wort("Freunde",x,y+18,15,Gold,1);fx=x+u.Breite("Freunde",15,1)+16;kopf=true;}
     string n=NetzText(p.name);float kb=u.Breite(n,14,1)+28;if(fx+kb>x+b)break;if(u.Knopf(n,fx,y,kb,36,gildenGast==p.name,true,1,14)){gildenGast=p.name;FeldEnde();}fx+=kb+8;
   }
   if(kopf){y+=50;h-=50;}
   u.Wort("Offene Einladungen",x,y+10,16,Gold,1);y+=26;h-=26;u.Mulde(x,y,b,h,.6f);
   if(g.eingeladen.Length==0){u.Absatz("Gerade ist niemand eingeladen. Eine Einladung gilt sieben Tage.",x+16,y+26,b-32,16,Text);return;}
   RolleMitStick("gildengaeste");float yy=u.Rolle("gildengaeste",x+6,y+6,b-20,h-12)+1;foreach(var p in g.eingeladen){u.Mulde(x+8,yy,b-26,38,.5f);u.Wort(NetzText(p.name),x+22,yy+19,16,Elfen,0,0,0,1,b-60);yy+=43;}u.RollEnde(yy);
 }
 void GildeAustritt(NetzGildenliste g,int rang,float x,float y,float b,float h){
   bool allein=g.mitglieder.Length<=1,darf=rang<2||allein;
   u.Wort("Austreten",x,y+12,18,Gold,3);
   float yy=u.Absatz(!darf?"Du leitest die Gilde. Übergib zuerst die Leitung an jemand anderen, dann kannst du gehen.":allein?"Du bist das letzte Mitglied. Gehst du, endet die Gilde, und der Name ist 30 Tage lang gesperrt.":"Zurück kommst du nur mit einer neuen Einladung.",x,y+42,b,15,Text)+4;
   if(sicherFrage=="austritt"){
     if(u.Knopf("Doch nicht",x,yy,180,42,true))sicherFrage="";
     if(u.Knopf("Ja, austreten",x+192,yy,180,42,false,HilfeFrei))MiteinanderTun(()=>GildeVerlassen());
   }else if(u.Knopf("Gilde verlassen",x,yy,220,42,false,darf&&HilfeFrei)){sicherFrage="austritt";hilfeMeldung="";}
   if(rang<2)return;
   yy+=70;u.Trenner(x,yy,b,.5f);yy+=26;u.Wort("Gilde auflösen",x,yy,18,Gold,3);
   yy=u.Absatz("Alle Mitglieder verlieren die Gilde, das lässt sich nicht zurücknehmen. Schreib zur Bestätigung den Namen: "+NetzText(g.name),x,yy+30,b,15,Text)+4;
   Textfeld("gildenende",ref gildenEnde,x,yy,380,40,23,"Name der Gilde");
   if(u.Knopf("Endgültig auflösen",x+392,yy,220,40,false,gildenEnde.Trim()==g.name&&HilfeFrei))MiteinanderTun(()=>GildeAufloesen(g.name,()=>gildenEnde=""));
 }
}
}
