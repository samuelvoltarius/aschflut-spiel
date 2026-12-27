using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Nachschmieden in der gemeinsamen Welt. Kosten, Grenzen und Wirkung kommen vom Server (Doku/Wo-ist-was/schmiede-server.md); hier wird nur gezeigt.
public partial class Ablauf {
 [Serializable] sealed class SchmiedeStueck{public int id,guete,stufe,gegenstandsstufe,staub,stahl,kern,zerlegt;public string vorlage,name,fach,seltenheit;public bool gesperrt,hebbar;[NonSerialized] public Fund bild;}
 [Serializable] sealed class SchmiedeStand{public int staub,stahl,kern,grenze,staubJeErz,kernStahl,kernMuenzen;public bool rueckstand;public SchmiedeStueck[] stuecke;}
 SchmiedeStand schmiedeStand;int schmiedeWahl,schmiedeWeg,schmiedeMenge=1;float schmiedeFrage;
 // Die Nachricht kommt auch nach Kämpfen, deshalb öffnet sie das Fenster nie.
 void SchmiedeLesen(string json){
   var n=JsonUtility.FromJson<SchmiedeStand>(json);if(n?.stuecke==null||n.stuecke.Length>200)return;
   foreach(var q in n.stuecke){
     if(q==null||q.id<=0||q.guete<0||q.guete>5)return;
     var m=System.Text.RegularExpressions.Regex.Match(q.vorlage??"","^satz([0-3])_platz([0-4])$");if(!m.Success)return;
     q.bild=new Fund{id=q.id,set=m.Groups[1].Value[0]-'0',slot=m.Groups[2].Value[0]-'0',rank=q.guete,level=q.stufe};
   }
   schmiedeStand=n;if(Array.FindIndex(n.stuecke,q=>q.id==schmiedeWeg)<0)schmiedeWeg=0;
 }
 void SchmiedeOeffnen(){Fenster("nachschmieden");hilfeMeldung="";schmiedeWeg=0;SchmiedeHolen();}
 void SchmiedeHolen(){schmiedeFrage=Time.unscaledTime+8;HilfeSende("schmiede",NetzJson("schmiede"));}
 // Nach einer Ablehnung kann der gezeigte Stand veraltet sein, deshalb wird er neu geholt; die Meldung bleibt stehen.
 void SchmiedeTun(string typ,params object[] felder){hilfeMeldung="";schmiedeWeg=0;HilfeSende(typ,NetzJson(typ,felder),s=>HilfeSage(s),SchmiedeHolen);}
 void NetzSchmiedeSeite(){
   const float b=1080,h=700;float x=Platte("Gemeinsame Welt","Nachschmieden",b,h,out float y,false);
   if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)){Fenster("");return;}
   var n=schmiedeStand;bool frei=HilfeFrei;float lx=x+32,ly=y+118,lw=388;
   if(n==null&&frei&&Time.unscaledTime>schmiedeFrage)SchmiedeHolen();
   if(u.Knopf("Zurück",lx,y+h-74,lw,42)){schmiedeWeg=0;Fenster("netz");return;}
   if(n==null){u.Wort(hilfeSchlecht&&hilfeMeldung!=""?hilfeMeldung:"Der Stand der Schmiede wird geholt …",lx,ly+20,16,Text,0,0,0,1,b-64);return;}
   // Links die Tasche
   var a=Array.Find(n.stuecke,q=>q.id==schmiedeWahl);if(a==null&&n.stuecke.Length>0){a=n.stuecke[0];schmiedeWahl=a.id;}
   int[] hat={n.staub,n.stahl,n.kern};
   u.Wort("In deiner Tasche",lx,ly+8,14,Gold,1);u.Wort("Gegenstandsstufe",lx+lw-12,ly+8,14,Gold,1,2);
   const float rh=332;RolleMitStick("schmiedestuecke");float zy=u.Rolle("schmiedestuecke",lx,ly+24,lw,rh);
   foreach(var q in n.stuecke){
     if(zy>ly+24-56&&zy<ly+24+rh){
       if(u.Zeile(lx,zy,lw,51,q==a)){if(schmiedeWahl!=q.id)hilfeMeldung="";schmiedeWahl=q.id;schmiedeWeg=0;a=q;}
       Fundbild(q.bild,lx+7,zy+5,41);
       u.Wort(NetzText(q.name),lx+58,zy+17,15,fahrt.w.Farbe(q.guete),1,0,0,1,lw-(q.gesperrt?176:150));
       u.Wort("Stufe "+q.stufe+"   ·   "+NetzText(q.fach),lx+58,zy+37,13,Text,0,0,0,1,lw-150);
       if(q.gesperrt)u.Symbol("schloss",lx+lw-100,zy+25.5f,7,Gold);
       if(q.hebbar&&SchmiedeFehlt(hat,new[]{q.staub,q.stahl,q.kern})==null)u.Symbol("hoch",lx+lw-74,zy+25.5f,7,Wasser);
       u.Wort(""+q.gegenstandsstufe,lx+lw-14,zy+25.5f,18,Elfen,1,2);
     }
     zy+=56;
   }
   u.RollEnde(zy);
   if(a==null)u.Absatz("Hier liegt noch kein Einzelstück.",lx+4,ly+40,lw-8,15,Text);
   u.Absatz(n.rueckstand?"Du holst auf: Heben kostet weniger, Zerlegen gibt mehr Staub.":"Angelegtes und Gelagertes erscheint hier nicht. Hol es zuerst in die Tasche.",lx,ly+382,lw,14,n.rueckstand?Wasser:Text,0,1.3f);
   // Rechts das Stück und die Kosten
   float rx=x+452,ry=ly,rw=b-484;int[] bedarf=a!=null&&a.hebbar?new[]{a.staub,a.stahl,a.kern}:new int[3];
   if(a==null){u.Mulde(rx,ry,rw,SchmiedeKopfH);u.Wort("Beute aus Kämpfen landet in deiner Tasche.",rx+rw*.5f,ry+SchmiedeKopfH*.5f,18,Text,4,1,0,1,rw-30);}
   else SchmiedeKopf(a.bild,NetzText(a.name),NetzText(a.fach)+"   ·   "+NetzText(a.seltenheit)+(a.gesperrt?"   ·   gesperrt":""),a.stufe,n.grenze,a.gegenstandsstufe,0,a.hebbar,rx,ry,rw);
   SchmiedeKarten(hat,bedarf,new[]{"Zerlegen, Erz, Mühle","Mühle, Leittiere","Selbst gegossen"},rx,ry+SchmiedeKopfH+8,rw);
   float cy=ry+282;string fehlt=SchmiedeFehlt(hat,bedarf);bool kann=a!=null&&a.hebbar&&fehlt==null;
   bool meldung=hilfeMeldung!="";
   string satz=meldung?hilfeMeldung.Replace('\n',' '):a==null?"":!a.hebbar?a.stufe>=Spirale.HoechstStufe?"Höchste Stufe erreicht.":"Deine Grenze ist zurzeit Stufe "+n.grenze+".":fehlt??"Alles liegt bereit. Das Stück kann nicht misslingen.";
   u.Wort(satz,rx,cy,14,meldung?hilfeSchlecht?Stil.Schlecht:Stil.Gut:kann?Wasser:a!=null&&a.hebbar?Stil.Schlecht:Gold,1,0,0,1,rw);
   if(u.Knopf("Um eine Stufe heben",rx,cy+14,rw,44,kann,kann&&frei))SchmiedeTun("schmiedeHeben","stueck",a.id,"stufe",a.stufe);
   // Werkstoffe und Zerlegen
   float wy=cy+72;int erz=0;if(netzStand?.bestand!=null)foreach(var w in netzStand.bestand)if(w!=null&&w.ware=="erz")erz=w.menge;int gold=netzStand?.gold??0;
   u.Trenner(rx,wy,rw,.5f);u.Wort("Werkstoffe gewinnen",rx,wy+18,14,Gold,1);u.Wort(erz+" Erz   ·   "+gold+" Münzen",rx+rw,wy+18,13,Text,0,2);
   const float kb=196;float tx=rx+kb+12,tb=rw-kb-12,ay=wy+36;int hoechst=Clamp(erz,1,100);schmiedeMenge=Clamp(schmiedeMenge,1,hoechst);
   if(u.Knopf("Erz zerstoßen",rx,ay,kb,42,false,erz>0&&frei))SchmiedeTun("schmiedeStaub","menge",schmiedeMenge);
   if(u.Knopf("−",tx,ay,42,42,false,schmiedeMenge>1,1,20))schmiedeMenge--;
   u.Wort(""+schmiedeMenge,tx+67,ay+21,18,Elfen,1,1);
   if(u.Knopf("+",tx+92,ay,42,42,false,schmiedeMenge<hoechst,1,20))schmiedeMenge++;
   if(u.Knopf("Alles",tx+140,ay,70,42,false,schmiedeMenge<hoechst,1,14))schmiedeMenge=hoechst;
   u.Wort(erz>0?"gibt "+schmiedeMenge*n.staubJeErz+" Staub":"Kein Erz da",tx+tb,ay+21,14,erz>0?Elfen:Text,0,2,0,1,tb-218);
   ay+=50;bool giessen=n.stahl>=n.kernStahl&&gold>=n.kernMuenzen;
   if(u.Knopf("Glockenkern gießen",rx,ay,kb,42,false,giessen&&frei))SchmiedeTun("schmiedeKern");
   u.Wort(n.kernStahl+" Flutstahl und "+n.kernMuenzen+" Münzen",tx,ay+12,14,Elfen,0,0,0,1,tb);
   u.Wort(giessen?"Alles liegt bereit.":n.stahl<n.kernStahl?"Dir fehlt Flutstahl.":"Dir fehlen Münzen.",tx,ay+32,13,giessen?Wasser:Text,0,0,0,1,tb);
   ay+=50;if(a==null)return;
   if(schmiedeWeg==a.id){ // „Behalten“ liegt dort, wo eben „Zerlegen“ stand: ein Doppelklick zerstört nichts
     if(u.Knopf("Behalten",rx,ay,kb,42,true))schmiedeWeg=0;
     if(u.Knopf("Ja, zerlegen",tx,ay,140,42,false,frei))SchmiedeTun("schmiedeZerlegen","stueck",a.id);
     u.Absatz("Das Stück ist danach endgültig weg.",tx+150,ay+12,tb-150,14,Stil.Schlecht,1,1.3f);
   }else{
     bool geht=a.zerlegt>0&&!a.gesperrt;
     if(u.Knopf("Zerlegen",rx,ay,kb,42,false,geht&&frei)){schmiedeWeg=a.id;hilfeMeldung="";}
     u.Wort(a.zerlegt>0?"Gibt "+a.zerlegt+" Schmiedestaub":"Gibt keinen Schmiedestaub",tx,ay+12,14,Elfen,0,0,0,1,tb);
     u.Wort(a.gesperrt?"Auf der Website gesperrt. Dort entsperren.":a.zerlegt>0?"Du wirst vorher noch einmal gefragt.":"Dafür ist es zu einfach gearbeitet.",tx,ay+32,13,Text,0,0,0,1,tb);
   }
 }
}
}
