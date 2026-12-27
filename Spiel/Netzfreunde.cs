using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Fenster „freunde“ der gemeinsamen Welt. Daten und Befehle: Netzmiteinander.cs, Regeln: Doku/Wo-ist-was/miteinander.md. Der Server entscheidet alles.
public partial class Ablauf {
 int freundeReiter;string freundName="",sicherFrage=""; // sicherFrage: offene Rückfrage in den Fenstern Freunde und Gilde
 void NetzFreundeLoeschen(){freundeReiter=0;freundName=sicherFrage="";}
 void NetzFreundeOeffnen(){Fenster("freunde");hilfeMeldung="";sicherFrage="";freundeReiter=FreundeOffen>0?1:0;}
 // Die neue Liste schickt der Server nach jeder Änderung von selbst.
 void MiteinanderTun(Action befehl){hilfeMeldung="";sicherFrage="";befehl();}
 void FreundFragen(){if(freundName.Trim().Length>1&&HilfeFrei)MiteinanderTun(()=>FreundAnfragen(freundName,()=>freundName=""));}

 // Flüstern und Brief führen aus jeder Liste in das passende Fenster, der Name steht dort schon.
 void PersonFluestern(string name){FeldEnde();ChatOeffnen();chatKanal=3;chatAn=name;}
 void PersonBrief(string name){FeldEnde();NetzPostOeffnen();netzPostArt=1;netzPostText[0]=name;}

 void PersonZeichen(NetzBekannter p,float x,float yy,float b,float zeile,string rang,bool mitStand){
   if(mitStand)u.Raute(x+16,yy+zeile*.5f,5,p.da?Stil.Gut:Grau,1,p.da);
   float tx=x+(mitStand?34:14),tb=b-(mitStand?34:14);
   u.Wort(NetzText(p.name),tx,yy+zeile*.5f,16,Elfen,1,0,0,1,tb);
   string z=(rang==""?"":rang+" · ")+(string.IsNullOrEmpty(p.rolle)?"":Netzklassen.Name(p.rolle)+" · Stufe "+p.stufe)+(mitStand?p.da?" · im Spiel":" · abgemeldet":"");
   if(z!="")u.Wort(z,tx,yy+zeile*1.5f,14,Text,0,0,0,1,tb);
 }
 // Kopf, Schließen und Meldungen, für Freunde und Gilde gleich. false: Das Fenster ist schon wieder zu.
 bool MiteinanderKopf(string titel,out float x,out float y,out float b,out float h){
   const float B=960,H=700;x=Platte("Gemeinsame Welt",titel,B,H,out float py,false);y=py+112;b=B-64;h=H-186;
   if(u.Knopf("×",x+B-66,py+24,39,39,false,true,0,25)||u.Knopf("Schließen",x+B-212,py+H-62,180,42)){FeldEnde();Fenster("");return false;}
   x+=32;HilfeFuss(x,py+H-42,b-200);return true;
 }
 void NetzFreundeSeite(){
   if(!MiteinanderKopf("Freunde",out float x,out float y,out float b,out float h))return;
   if(Freundesliste==null){u.Wort("Deine Freunde werden geholt …",x,y+20,16,Text);return;}
   int n=FreundeOffen;
   int neu=u.Reiter(new[]{"Freunde","Anfragen"+(n>0?" · "+n:"")},freundeReiter,x,y,400,38,15);if(neu!=freundeReiter){freundeReiter=neu;hilfeMeldung=sicherFrage="";FeldEnde();}
   u.Wort(Freundesliste.freunde.Length+" von "+Freundesliste.hoechstens,x+b,y+19,14,Text,0,2);
   y+=52;h-=52;
   bool los=Textfeld("freundname",ref freundName,x,y,330,40,23,"Name der Figur");
   if(u.Knopf("Freundschaft anbieten",x+342,y,230,40,true,freundName.Trim().Length>1&&HilfeFrei)||los)FreundFragen();
   u.Wort("Beide müssen zustimmen.",x+588,y+20,14,Grau,0,0,0,1,b-588);
   y+=54;h-=54;if(freundeReiter==0)FreundeListe(x,y,b,h);else FreundeOffeneListe(x,y,b,h);
 }
 void FreundeListe(float x,float y,float b,float h){
   u.Mulde(x,y,b,h,.6f);var l=Freundesliste.freunde;
   if(l.Length==0){u.Absatz("Noch steht hier niemand. Schreib oben den Namen einer Figur, die du kennst, oder wähle im Chat eine Zeile an.",x+16,y+26,b-32,16,Text);return;}
   float zeile=20*u.textSkala,hoch=Max(54,2*zeile+12);RolleMitStick("freunde");float yy=u.Rolle("freunde",x+6,y+6,b-20,h-12)+1;
   foreach(var p in l){
     if(yy>y-hoch&&yy<y+h){
       u.Mulde(x+8,yy,b-26,hoch,.5f);PersonZeichen(p,x+8,yy+6,b-400,zeile,"",true);float ky=yy+hoch*.5f-19,re=x+b-26;string frage="freund"+p.id;
       if(sicherFrage==frage){
         if(u.Knopf("Behalten",re-126,ky,126,38,true))sicherFrage="";
         if(u.Knopf("Ja, entfernen",re-282,ky,148,38,false,HilfeFrei))MiteinanderTun(()=>FreundBeenden(p.id));
       }else{
         if(u.Knopf("Entfernen",re-126,ky,126,38,false,HilfeFrei,1,14)){sicherFrage=frage;hilfeMeldung="";}
         if(u.Knopf("Brief",re-226,ky,92,38,false,true,1,14)){PersonBrief(p.name);break;}
         if(u.Knopf("Flüstern",re-346,ky,112,38,false,p.da&&ChatDa,1,14)){PersonFluestern(p.name);break;}
       }
     }
     yy+=hoch+6;
   }
   u.RollEnde(yy);
 }
 void FreundeOffeneListe(float x,float y,float b,float h){
   u.Mulde(x,y,b,h,.6f);var an=Freundesliste.anfragen;var aus=Freundesliste.gefragt;
   if(an.Length+aus.Length==0){u.Absatz("Gerade ist keine Anfrage offen.",x+16,y+26,b-32,16,Text);return;}
   float zeile=20*u.textSkala,hoch=Max(54,2*zeile+12);RolleMitStick("freundfragen");float yy=u.Rolle("freundfragen",x+6,y+6,b-20,h-12)+1,re=x+b-26;bool erste=true;
   if(an.Length>0){u.Wort("An dich",x+14,yy+14,15,Gold,1);yy+=30;}
   foreach(var p in an){
     u.Mulde(x+8,yy,b-26,hoch,.5f);PersonZeichen(p,x+8,yy+6,b-340,zeile,"",false);float ky=yy+hoch*.5f-19;
     if(u.Knopf("Annehmen",re-276,ky,138,38,erste,HilfeFrei))MiteinanderTun(()=>FreundAntworten(p.id,true));
     if(u.Knopf("Ablehnen",re-130,ky,130,38,false,HilfeFrei))MiteinanderTun(()=>FreundAntworten(p.id,false));
     erste=false;yy+=hoch+6;
   }
   if(aus.Length>0){u.Wort("Von dir, noch ohne Antwort",x+14,yy+18,15,Gold,1);yy+=36;}
   foreach(var p in aus){
     u.Mulde(x+8,yy,b-26,46,.5f);u.Wort(NetzText(p.name),x+22,yy+23,16,Elfen,1,0,0,1,b-230);
     if(u.Knopf("Zurückziehen",re-150,yy+4,150,38,false,HilfeFrei,1,14))MiteinanderTun(()=>FreundZurueckziehen(p.id));
     yy+=52;
   }
   u.RollEnde(yy);
 }
}
}
