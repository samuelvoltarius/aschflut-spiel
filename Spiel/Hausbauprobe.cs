using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Hausbauprobe (D07): Bauteile, Tragwerk, Schutt und Umwege, Reparatur ohne zweiten Verbrauch, zweiter Helfer,
// versperrte Lieferung, alte Spielstände und Bilder aller Stufen.
public partial class Ablauf {
 IEnumerator Hausbauprobe(){
  Bereit();var m=new Kampfmessung(HbFahrt());
  HbTragwerk(m);yield return null;HbSchutt(m);yield return null;HbReparatur(m);yield return null;HbLieferung(m);yield return null;HbDauer(m);yield return null;
  yield return HbBilder(m);
  ZumTitel();Log("Hausbauprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static Fahrt HbFahrt(Chronik c=null){var f=c==null?new Fahrt(0,0,2,6088227):new Fahrt(0,0,2,6088227,c);f.k.gegner.Clear();return f;}
 // Haus 0 und 2 stehen sechs Meter auseinander: Schläge setzen direkt an der Wand an, sonst trifft es den Nachbarn.
 static Vector2 HbAussen(int i,int t,float weit=2.7f)=>Fahrt.HausOrt[i]+(t==0?Fahrt.HausRechts(i):t==1?-Fahrt.HausRechts(i):t==2?Fahrt.HausVorn(i):-Fahrt.HausVorn(i))*weit;
 static int HbSchlagen(Fahrt f,int i,int t,Func<bool> halt,int ziel=0){int n=0;while(n<60&&!halt()){f.Hausstoss(HbAussen(i,t),Fahrt.HausOrt[i],2.4f,false,ziel);n++;}return n;}
 static string HbTeile(Hausbau h){string s="";for(int t=0;t<Fahrt.Bauteile;t++)s+=(t>0?" ":"")+h.teil[t].ToString("F2");return s;}
 static Chronik HbLaden(Fahrt f){var c=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(c,0);return c;}
 static void HbTakt(Fahrt f,float sek){for(int i=0;i<sek*60;i++){f.k.gefahr=0;f.k.gegner.Clear();f.Tick(Fahrt.Takt);f.ausgabe.Clear();}}
 static void HbTragwerk(Kampfmessung m){
  for(int t=0;t<4;t++){
   var f=HbFahrt();var h=f.Bau(0);int n=HbSchlagen(f,0,t,()=>h.teil[t]>=1);int wand=0;for(int j=0;j<4;j++)if(h.teil[j]>=1)wand++;
   bool dach=t<2?h.teil[4+t]>=1&&h.teil[5-t]<1:h.teil[4]<1&&h.teil[5]<1&&h.teil[4]>0;
   m.Fall(n>=4&&wand==1&&dach,"Nur die getroffene Wand fällt: "+Fahrt.Bauteilname[t],n+" Schläge, "+(t<2?"ihre Dachhälfte folgt":"das Dach hält, ist aber geschwächt")+"; "+HbTeile(h));
  }
  var g=HbFahrt();var b=g.Bau(1);HbSchlagen(g,1,2,()=>b.teil[2]>=1);HbSchlagen(g,1,3,()=>b.teil[3]>=1);m.Fall(b.teil[4]>=1&&b.teil[5]>=1&&g.Hauslast(1)>=1,"Ohne beide Giebel stürzt alles ein",HbTeile(b));
  g=HbFahrt();b=g.Bau(1);int s=HbSchlagen(g,1,0,()=>b.teil[0]>=1);HbSchlagen(g,1,0,()=>b.teil[1]>0);m.Fall(b.teil[1]>0,"Weitere Schläge gehen durch die Lücke bis zur Wand dahinter",HbTeile(b));
  g=HbFahrt();b=g.Bau(2);var fuss=HbAussen(2,0,7);int vor=0;g.BaumFaellt(fuss,9,Fahrt.Winkel(Fahrt.HausOrt[2]-fuss),"probe");m.Fall(b.teil[4]>.6f&&b.teil[0]>.2f&&b.teil[1]==vor&&g.Baumbrueche.Count==1,"Stürzender Baum trifft Dachhälfte und Traufwand seiner Seite",HbTeile(b));
 }
 static void HbSchutt(Kampfmessung m){
  int sperrt=0,umweg=0,alle=0;string text="";
  for(int i=0;i<Fahrt.HausAnzahl;i++)for(int t=0;t<4;t++){
   var f=HbFahrt();f.p.ort=f.g.altar.P;var h=f.Bau(i);HbSchlagen(f,i,t,()=>h.teil[t]>=1);alle++;if(h.teil[t]<1)text+="steht "+i+"/"+t+" ";
   Fahrt.Schuttlinie(i,t,out var a,out var b);var mitte=(a+b)/2;var weg=new List<Vector2>();var ziel=f.Bauplatz(i);
   bool hin=f.g.suche.Finde(f.g.altar.P,ziel,true,weg);if(hin)umweg++;
   if(h.sperrt[t]){sperrt++;if(f.g.Frei(mitte,.34f,true))text+="offen "+i+"/"+t+" ";}
   if(h.sperrt[t]){f.p.ort=f.Bauplatz(i);HbStellen(f,i);float zeit=0;while(h.schutt[t]&&zeit<8){f.HausArbeiten(i,"spieler",.1f);zeit+=.1f;}if(h.sperrt[t])text+="Rest "+i+"/"+t+" ";}
  }
  m.Fall(sperrt>0&&umweg==alle&&text=="","Schutt sperrt nur mit Umweg, Räumen gibt ihn frei",sperrt+" von "+alle+" Schutthaufen sperren, "+umweg+" Häuser bleiben erreichbar "+text);
 }
 static void HbStellen(Fahrt f,int i){for(float l=.5f;l<2.6f;l+=.3f)for(int w=0;w<24;w++){var q=Fahrt.HausOrt[i]+Fahrt.Richtung(w*PI/12)*(2.6f+l);if(f.g.Frei(q,.34f,true)){f.p.ort=q;if(f.HausRand(i)<2.6f)return;}}}
 static void HbReparatur(Kampfmessung m){
  var f=HbFahrt();var h=f.Bau(0);HbSchlagen(f,0,0,()=>f.Hauslast(0)>=1);HbStellen(f,0);
  bool leer=true;int raeumen=0;while(f.HausArbeiten(0,"spieler",.25f)&&raeumen<400)raeumen++;string grund=f.Baugrund;leer=h.teil[0]>=1&&h.verbrauchtStein==0;
  m.Fall(leer&&grund.StartsWith("Es fehlen"),"Ohne Material kein Wiederaufbau",grund+" Aus dem Schutt: "+h.stein+" Stein, "+h.holz+" Holz");
  f.s.bauholz=40;f.s.baustein=40;int vorH=40+2,vorS=40+4; // Vorrat und alles, was der Schutt eines ganzen Hauses hergibt
  // Mitten in der Arbeit sichern, laden, abbrechen, weiterarbeiten; ein zweiter Helfer steigt ein.
  int laden=0;float zeit=0;bool helfer=false;
  while(f.Baustelle(0)>=0&&zeit<400){
   if(!f.HausArbeiten(0,"spieler",.25f))break;zeit+=.25f;
   if((int)(zeit*4)%14==0&&laden<12){laden++;var ort=f.p.ort;f=HbFahrt(HbLaden(f));f.p.ort=ort;h=f.Bau(0);}
   if(zeit>12&&!helfer){helfer=true;h.handwerker=60;}
   if(h.handwerker>0)f.HausArbeiten(0,"dorf.handwerker",.25f);
  }
  int restH=f.s.bauholz+h.holz,restS=f.s.baustein+h.stein;
  int sollH=4*1+2*3,sollS=4*2;m.Fall(f.Baustelle(0)<0&&f.Hauslast(0)==0&&h.verbrauchtHolz==sollH&&h.verbrauchtStein==sollS&&vorH-restH==sollH&&vorS-restS==sollS,"Wiederaufbau verbraucht das Material genau einmal",laden+" Mal geladen, "+zeit.ToString("F0")+" s, Holz "+h.verbrauchtHolz+" von "+sollH+", Stein "+h.verbrauchtStein+" von "+sollS+", übrig "+restH+" Holz und "+restS+" Stein von "+vorH+" und "+vorS);
  m.Fall(h.helfer.Contains("spieler")&&h.helfer.Contains("dorf.handwerker")&&h.helfer.Count==2,"Zweiter Helfer arbeitet mit",string.Join(", ",h.helfer));
  bool nochmal=f.HausArbeiten(0,"spieler",1);m.Fall(!nochmal&&f.s.bauholz+h.holz==restH,"Am heilen Haus wird nichts mehr verbraucht",f.Baugrund);
  // Treffer während der Arbeit: Fortschritt sinkt, bezahlt bleibt bezahlt.
  f=HbFahrt();h=f.Bau(1);f.s.bauholz=f.s.baustein=9;f.Hausstoss(HbAussen(1,2),Fahrt.HausOrt[1],2.4f,false);HbStellen(f,1);f.HausArbeiten(1,"spieler",1.5f);int nach=f.s.baustein;f.Hausstoss(HbAussen(1,2),Fahrt.HausOrt[1],2.4f,false);while(f.Baustelle(1)>=0&&f.HausArbeiten(1,"spieler",.5f)){}
  m.Fall(f.Hauslast(1)==0&&f.s.baustein==nach&&h.verbrauchtStein==1,"Neuer Treffer kostet kein zweites Material","Stein "+h.verbrauchtStein+", Holz "+h.verbrauchtHolz);
  f=HbFahrt();f.Hausstoss(HbAussen(1,2),Fahrt.HausOrt[1],2.4f,false);HbStellen(f,1);f.s.bauholz=f.s.baustein=5;f.k.gefahr=3;bool gefahr=f.HausArbeiten(1,"spieler",1);f.k.gefahr=0;f.p.ort=f.g.altar.P;f.p.ort+=Vector2.up*40;bool fern=f.HausArbeiten(1,"spieler",1);m.Fall(!gefahr&&!fern&&f.s.baustein==5,"Keine Arbeit in Gefahr oder aus der Ferne",f.Baugrund);
 }
 static void HbLieferung(Kampfmessung m){
  var f=HbFahrt();f.Markt.muenzen=100;var h=f.Bau(0);HbSchlagen(f,0,0,()=>f.Hauslast(0)>=1);HbStellen(f,0);f.p.ort=f.g.altar.P;
  bool los=f.MaterialBestellen(0),doppelt=f.MaterialBestellen(0);int geld=f.Markt.muenzen;float lang=0;for(int i=1;i<h.fracht.weg.Count;i++)lang+=Vector2.Distance(h.fracht.weg[i-1],h.fracht.weg[i]);
  var stelle=los?Fahrt.Frachtort(h.fracht,lang*.55f,out _):default;var vor=los?(Fahrt.Frachtort(h.fracht,lang*.55f+.3f,out _)-stelle).normalized:Vector2.up;var quer=new Vector2(vor.y,-vor.x)*1.6f;
  f.s.baumbrueche=new List<Baumbruch>{new Baumbruch{gebiet=2,ort=stelle-quer,spitze=stelle+quer,sperrt=true,ursache="probe"}};f.g.baumbrueche=f.s.baumbrueche;f.g.suche.Erneuern();
  HbTakt(f,lang/Fahrt.Karrentempo+20);bool steht=h.fracht.aktiv&&h.fracht.wartet&&h.holz==0&&h.stein==0;float halt=h.fracht.strecke;
  var c=HbLaden(f);var g=HbFahrt(c);g.p.ort=g.g.altar.P;var hg=g.Bau(0);HbTakt(g,5);bool nochmal=hg.fracht.aktiv&&hg.fracht.wartet&&Abs(hg.fracht.strecke-halt)<.8f;
  g.p.ort=stelle+quer*1.3f;bool frei=g.BaumZerlegen(g.Baumbrueche[0]);HbTakt(g,lang/Fahrt.Karrentempo+5);
  m.Fall(los&&!doppelt&&geld==100-Fahrt.LieferPreis&&steht&&nochmal,"Umgestürzter Baum hält die Lieferung auf, auch nach dem Laden",(lang).ToString("F0")+" m Weg, Karren steht nach "+halt.ToString("F0")+" m");
  m.Fall(frei&&!hg.fracht.aktiv&&hg.holz==4&&hg.stein==4&&g.s.bauholz==3&&g.Markt.muenzen==geld,"Baum zerlegt: Lieferung kommt einmal an","am Haus "+hg.stein+" Stein, "+hg.holz+" Holz, dazu "+g.s.bauholz+" Holz aus dem Stamm");
  g.p.ort=g.g.altar.P;HbTakt(g,20);m.Fall(hg.holz==4&&hg.stein==4,"Keine zweite Lieferung für dasselbe Geld","nach weiteren 20 s "+hg.stein+" Stein");
 }
 static void HbDauer(Kampfmessung m){
  var f=HbFahrt();HbSchlagen(f,2,0,()=>f.Bau(2).teil[0]>=1);string vor=HbTeile(f.Bau(2));var c=HbLaden(f);c.reisen.Clear();var g=HbFahrt(c);
  m.Fall(HbTeile(g.Bau(2))==vor&&g.Bau(2).schutt[0],"Schaden übersteht ein neues Kapitel und das Laden",vor);
  g.Hausstoss(HbAussen(0,0),Fahrt.HausOrt[0],2.4f,false);c=HbLaden(g);var kl=new Fahrt(0,0,0,6088227,c);string dort=HbTeile(kl.Bau(2));var z=HbFahrt(HbLaden(kl));m.Fall(dort==vor&&HbTeile(z.Bau(2))==vor&&z.Bau(0).teil[0]>0,"Schaden bleibt, während ein anderes Gebiet geladen ist",dort);
  // Alter Stand: nur eine Gesamtlast im Kapitel, keine Bauteilliste.
  string text="";bool gut=true;foreach(float alt in new[]{.3f,.7f,1f}){f=HbFahrt();f.k.hausschaeden=new[]{0,alt,0};f.s.hausbau=null;c=HbLaden(f);c.hausbau=null;g=HbFahrt(c);float neu=g.Hauslast(1);text+=alt.ToString("F1")+" wird "+neu.ToString("F2")+"; ";gut&=Abs(neu-alt)<.12f&&g.Hauslast(0)==0;}
  m.Fall(gut,"Alte Gesamtlast wird auf Bauteile übertragen",text);
  f=HbFahrt();f.Hauslast(0);c=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));c.hausbau[1].teil=new float[2];c.bauholz=-5;bool ok=true;try{Spielstand.Teste(c,0);ok=HbFahrt(c).Hauslast(1)==0&&c.bauholz==0;}catch(Exception){ok=false;}m.Fall(ok,"Beschädigte Hausliste macht den Stand nicht unlesbar","");
 }
 IEnumerator HbBilder(Kampfmessung m){
  var f=new Fahrt(0,0,2,6088227);f.k.gegner.Clear();Einschiffen(f);yield return null;var kam=new GameObject("Hauskamera").AddComponent<Camera>();kam.CopyFrom(cam);kam.enabled=false;kam.fieldOfView=46;
  const int B=720,H=460;var rt=new RenderTexture(B,H,24);kam.targetTexture=rt;var bogen=new Texture2D(B*3,H*3,TextureFormat.RGB24,false);int nr=0;
  int haus=1;f.HausHeilen();HbStellen(f,haus);f.p.ort=f.Bauplatz(haus);var h=f.Bau(haus);
  // Blick von Westen: dort steht weder Fels noch Nachbarhaus im Weg.
  var blick=Fahrt.Richtung(PI*1.5f);int seite=Vector2.Dot(Fahrt.HausRechts(haus),blick)>0?0:1;var auge=f.g.Szene(Fahrt.HausOrt[haus]+blick*9,4.6f);
  void Bild(){var ziel=f.g.Szene(Fahrt.HausOrt[haus],1.9f);kam.transform.position=auge;kam.transform.LookAt(ziel);kam.Render();RenderTexture.active=rt;bogen.ReadPixels(new Rect(0,0,B,H),nr%3*B,(2-nr/3)*H);RenderTexture.active=null;nr++;}
  IEnumerator Warte(int n){for(int i=0;i<n;i++){f.k.gegner.Clear();f.p.hueter=9;Bildgang(Fahrt.Takt);if(i%6==0)yield return null;}}
  yield return Warte(20);
  Bild();
  HbSchlagen(f,haus,seite,()=>h.teil[seite]>=.8f);yield return Warte(30);Bild();
  HbSchlagen(f,haus,seite,()=>h.teil[seite]>=1);yield return Warte(26);Bild();yield return Warte(90);Bild();bool eine=hausbruch.Fall(haus,seite)>=1&&hausbruch.Feldnetz(haus,seite^1)>hausbruch.Feldnetz(haus,seite);
  HbSchlagen(f,haus,seite,()=>f.Hauslast(haus)>=1);yield return Warte(120);Bild();
  f.s.bauholz=f.s.baustein=60;HbStellen(f,haus);for(int i=0;i<400&&h.schutt[0];i++)f.HausArbeiten(haus,"spieler",.1f);while(h.schutt[seite]||h.arbeit[seite]<.55f&&h.teil[seite]>0)if(!f.HausArbeiten(haus,"spieler",.1f))break;
  yield return Warte(10);Bild();
  h.handwerker=60;f.p.ort=f.Bauplatz(haus);yield return Warte(50);Bild();h.handwerker=0;HbStellen(f,haus);
  while(f.Baustelle(haus)>=0&&f.Baustelle(haus)<5)if(!f.HausArbeiten(haus,"spieler",.1f))break;for(int i=0;i<200&&(h.schutt[5]||h.arbeit[5]<.5f);i++)f.HausArbeiten(haus,"spieler",.1f);yield return Warte(10);Bild();
  while(f.Baustelle(haus)>=0)if(!f.HausArbeiten(haus,"spieler",.1f))break;yield return Warte(10);Bild();
  bogen.Apply();File.WriteAllBytes(Path.Combine(report,"Hausbau.png"),bogen.EncodeToPNG());
  m.Fall(eine&&hausbruch.Weltbild(haus)&&hausbruch.Truemmer(haus)==0&&!hausbruch.Zerlegt(haus),"Im Spiel: Bauteil fällt einzeln, nach dem Aufbau steht das alte Haus","Bilder "+nr);
  // Menü am Haus und Karren unterwegs.
  HbSchlagen(f,haus,seite,()=>h.teil[seite]>=1);HbStellen(f,haus);f.p.winkel=Fahrt.Winkel(Fahrt.HausOrt[haus]-f.p.ort);f.Markt.muenzen=100;bool los=f.MaterialBestellen(haus);StartKamera();yield return Warte(150);foreach(var x in tiere.Values)x.Zeige(false);tiere.Clear();yield return Beleg("Hausbau Menue");
  if(los&&h.fracht.aktiv){var q=Fahrt.Frachtort(h.fracht,h.fracht.strecke,out _);var p=f.g.Szene(q,1);kam.transform.position=p+new Vector3(3.6f,2.2f,3.4f);kam.transform.LookAt(p);kam.Render();RenderTexture.active=rt;var k=new Texture2D(B,H,TextureFormat.RGB24,false);k.ReadPixels(new Rect(0,0,B,H),0,0);k.Apply();File.WriteAllBytes(Path.Combine(report,"Baukarren.png"),k.EncodeToPNG());RenderTexture.active=null;}
  m.Fall(los&&baukarren!=null,"Karren und Träger sind im Spiel zu sehen","");Destroy(kam.gameObject);rt.Release();
 }
}
}
