using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 // Nachschmieden: ein Stück um Stufen heben und die Werkstoffe dafür herstellen. Regeln: Spiel/Gegenstandsstufe.cs
 bool HebenOffen;int hebePlatz;string hebeMeldung;
 void HebenZu(){HebenOffen=false;hebeMeldung=null;}
 void Hebeseite(){
   var f=fahrt;var s=f.s;const float b=1080,h=700;
   float x=Platte("Ausrüstung "+s.Ausruestungsstufe,"Nachschmieden",b,h,out float y,false);
   if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)){HebenZu();return;}
   // Links die sechs getragenen Stücke; ein im Inventar gewähltes Taschenstück steht nur rechts
   var a=s.Finde(hebePlatz);if(a==null)for(int i=0;i<6&&a==null;i++)a=s.Getragen(i);
   float lx=x+32,ly=y+118,lw=388;bool fremd=a!=null&&s.aktiv[a.slot]!=a.id;
   u.Wort("Angelegt",lx,ly+8,14,Gold,1);u.Wort("Gegenstandsstufe",lx+lw-12,ly+8,14,Gold,1,2);
   for(int i=0;i<6;i++){
     var o=s.Getragen(i);float zy=ly+24+i*56;
     if(u.Zeile(lx,zy,lw,51,o!=null&&o==a,o!=null)&&o!=null){hebePlatz=o.id;hebeMeldung=null;a=o;fremd=false;}
     if(o==null){u.Rahmen(lx+8,zy+6,39,39,Stil.Bronze,.35f);u.Raute(lx+27.5f,zy+25.5f,7,Stil.Bronze,.5f);u.Wort(f.w.slotNames[i]+"   ·   leer",lx+58,zy+25.5f,14,Grau,0);continue;}
     Fundbild(o,lx+7,zy+5,41);
     u.Wort(o.name,lx+58,zy+17,15,f.w.Farbe(o.rank),1,0,0,1,lw-150);
     u.Wort("Stufe "+o.Teilestufe+(o.up>0?"   ·   +"+o.up:""),lx+58,zy+37,13,Text,0);
     if(f.HebeGrund(o,out _))u.Symbol("hoch",lx+lw-74,zy+25.5f,7,Wasser);
     u.Wort(""+o.Gegenstandsstufe,lx+lw-14,zy+25.5f,18,Elfen,1,2);
   }
   if(fremd)u.Wort("Gewählt ist ein Stück aus der Tasche.",lx,ly+374,14,Gold,1,0,0,1,lw);
   u.Absatz(f.ImRueckstand?"Du holst auf: Bis Stufe 20 kostet jeder Schritt nur 1 Staub, Zerlegen gibt doppelt Staub.":"Eine einmal erreichte Stufe gilt für den Platz. Neue Stücke dort bringst du nur mit Staub wieder hoch.",lx,ly+400,lw,14,f.ImRueckstand?Wasser:Text,0,1.3f);
   if(u.Knopf("Zurück zum Inventar",lx,y+h-74,lw,42)){HebenZu();return;}
   // Rechts das Stück und die Kosten
   float rx=x+452,ry=y+118,rw=b-484;
   if(a==null){u.Mulde(rx,ry,rw,SchmiedeKopfH);u.Wort("Lege zuerst ein Fundstück an.",rx+rw*.5f,ry+SchmiedeKopfH*.5f,18,Text,4,1,0,1,rw-30);return;}
   bool geht=f.HebeKosten(a,out int staub,out int stahl,out int kern);
   int danach=0;if(geht){a.gehoben++;danach=a.Gegenstandsstufe;a.gehoben--;}
   SchmiedeKopf(a,a.name,f.w.slotNames[a.slot]+(fremd?"   ·   in der Tasche":"   ·   angelegt"),a.Teilestufe,f.HebeGrenze,a.Gegenstandsstufe,danach,geht,rx,ry,rw);
   SchmiedeKarten(new[]{s.schmiedestaub,s.flutstahl,s.glockenkern},new[]{staub,stahl,kern},new[]{"Zerlegen, Eisen","Verlies, Weltbosse","Raid, Handwerk"},rx,ry+SchmiedeKopfH+8,rw);
   float cy=ry+282;bool kann=f.HebeGrund(a,out string grund);
   u.Wort(hebeMeldung??grund,rx,cy,14,hebeMeldung!=null||a.Teilestufe>=Spirale.HoechstStufe?Gold:kann?Wasser:Stil.Schlecht,1,0,0,1,rw);
   if(u.Knopf("Um eine Stufe heben",rx,cy+14,rw,44,kann,kann)&&f.Nachschmieden(a))hebeMeldung=Speichern()?"Gehoben auf Stufe "+a.Teilestufe+".":"Gehoben, Sicherung offen.";
   // Werkstoffe herstellen
   float wy=cy+72;u.Trenner(rx,wy,rw,.5f);u.Wort("Werkstoffe herstellen",rx,wy+18,14,Gold,1);u.Wort(f.EigenesEisen+" Eisen   ·   "+s.splitter+" Splitter   ·   "+f.Markt.muenzen+" Münzen",rx+rw,wy+18,13,Text,0,2);
   string[] tat={"Eisen feilen","Flutstahl schmieden","Glockenkern gießen"};
   for(int i=0;i<3;i++){
     float zy=wy+36+i*46;bool ok=f.WerkGrund(i,out string warum);
     if(u.Knopf(tat[i]+(f.WerkMenge(i)>1?"  ("+f.WerkMenge(i)+")":""),rx,zy,196,39,false,ok,1,14)&&f.Werkstoff(i))hebeMeldung=Speichern()?f.WerkMenge(i)+" "+(i==0?Fahrt.Schmiedestaub:i==1?Fahrt.Flutstahl:Fahrt.Glockenkern)+" hergestellt.":"Hergestellt, Sicherung offen.";
     if(i<2)u.Wort(f.WerkBedarf(i),rx+208,zy+11,13,Elfen,0,0,0,1,rw-208);
     float ny=i<2?zy+29:u.Absatz(f.WerkBedarf(i),rx+208,zy+11,rw-208,13,Elfen,0,1.35f);
     u.Wort(warum,rx+208,ny,13,ok?Wasser:Text,0,0,0,1,rw-208);
   }
 }
}
}
