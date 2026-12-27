using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// O67 · Titel der Spielerfassung: Weiterspielen, Neues Spiel, Gemeinsame Welt, Meine Figuren.
// Das alte Menü mit Atelier und Kampfprobe bleibt für Proben und mit --pruefmenue erreichbar (Haupt.cs).
public partial class Ablauf {
 bool titelSchau; // Oberflächenprobe: den Titel der Spieler zeigen
 bool Spielertitel=>abenteuer&&(titelSchau||!Test&&!Flag("--pruefmenue"));
 Chronik titelStand;int titelPlatz=-1,titelFiguren;bool titelDemo,titelGelesen,titelAlteDemo,titelAlteReise,titelEntwurf;
 static DateTime StandZeit(int i,bool demo){
  var t=DateTime.MinValue;string p=Spielstand.Pfad(i,demo);
  foreach(var q in new[]{p,p+".bak"})if(File.Exists(q)){var z=File.GetLastWriteTimeUtc(q);if(z>t)t=z;}
  return t;
 }
 // Sucht den jüngsten lesbaren Spielstand. Es wird nur gelesen, und nur, bis einer passt.
 void TitelLesen(){
  if(titelGelesen)return;titelGelesen=true;titelStand=null;titelPlatz=-1;titelFiguren=0;titelAlteDemo=titelAlteReise=false;titelEntwurf=ErLesen()!=null;
  var alle=new System.Collections.Generic.List<(DateTime zeit,int platz,bool demo)>();
  void Dazu(int i,bool demo){var t=StandZeit(i,demo);if(t==DateTime.MinValue)return;alle.Add((t,i,demo));if(i<Spielstand.EigenAb){if(demo)titelAlteDemo=true;else titelAlteReise=true;}}
  for(int i=0;i<Spielstand.EigenAnzahl;i++)Dazu(Spielstand.EigenAb+i,false);
  for(int i=0;i<Spielstand.EigenAb;i++)Dazu(i,true);
  for(int i=0;i<3;i++)Dazu(i,false);
  titelFiguren=alle.Count;alle.Sort((a,b)=>b.zeit.CompareTo(a.zeit));
  foreach(var q in alle){var s=Spielstand.Lade(q.platz,out _,q.demo);if(s==null)continue;titelStand=s;titelPlatz=q.platz;titelDemo=q.demo;break;}
 }
 static string TitelDauer(float sekunden){int m=Max(1,RoundToInt(sekunden/60));return m<60?m+" Min. gespielt":m/60+" Std. gespielt";}
 string TitelStandText(){
  var s=titelStand;string name=s.gestalt?.name;if(string.IsNullOrEmpty(name))name=PlatzName(titelPlatz%Spielstand.EigenAb);
  return name+"  ·  Stufe "+s.level+"  ·  "+reiseNamen[Clamp(s.gebiet,0,reiseNamen.Length-1)]+"  ·  "+TitelDauer(s.spielzeit);
 }
 void TitelWeiter(){
  if(titelStand==null)return;int nr=titelPlatz;bool demo=titelDemo;
  if(nr>=Spielstand.EigenAb){uebung=false;EigeneLesen();EigeneFortsetzen(nr-Spielstand.EigenAb);return;}
  Taufe(false,demo);Profile();Waehle(nr);if(profile[nr]!=null)Eintritt(true);
 }
 void TitelNeu(){
  if(ErFreierPlatz()>=0){Taufe();ErBeginne();return;}
  EigeneOeffnen();Melde("Alle sechs Plätze sind belegt. Archiviere zuerst eine Figur.",6);
 }
 void SpielerTitel(float x,float c){
  TitelLesen();bool stand=titelStand!=null,offen=NetzTitelFreigegeben();
  var namen=new[]{"Weiterspielen","Neues Spiel","Gemeinsame Welt","Meine Figuren","Einstellungen","Beenden"};
  var zusatz=new[]{stand?TitelStandText():"",titelEntwurf?"Deine angefangene Figur wartet":"Eine eigene Figur erschaffen",offen?"Mit anderen spielen":"Noch nicht geöffnet",titelFiguren==1?"Eine Figur auf diesem Gerät":titelFiguren+" Figuren auf diesem Gerät","",""};
  bool Da(int i)=>i==0?stand:i!=3||titelFiguren>0;
  bool Geht(int i)=>Da(i)&&(i!=2||offen);
  if(startNr>=namen.Length||!Geht(startNr))startNr=stand?0:1;
  int Schritt(int i,int d){do i=(i+d+namen.Length)%namen.Length;while(!Geht(i));return i;}
  if(Gedrueckt(KeyCode.UpArrow))startNr=Schritt(startNr,-1);
  if(Gedrueckt(KeyCode.DownArrow))startNr=Schritt(startNr,1);
  if(Gedrueckt(KeyCode.Escape)){titelUntermenu=2;return;}
  float schrift=u.textSkala;u.textSkala=Min(schrift,1.25f);const float zeile=62,b=470;float y=c+2;
  for(int i=0;i<namen.Length;i++){
   if(!Da(i))continue;bool geht=Geht(i);
   if(geht&&u.Bereich(x,y-29,b-22,58)&&!Test&&(u.fokusAn||Abs(Input.GetAxisRaw("Mouse X"))+Abs(Input.GetAxisRaw("Mouse Y"))>.02f||u.klick))startNr=i;
   bool sel=i==startNr;string z=sel||i==0||!geht?zusatz[i]:"";float ny=z==""?y:y-9*u.textSkala;
   if(sel){u.Verlauf(x-12,y-30,b,60,0xbd7735,.205f,0);u.Verlauf(x-12,y+30,b-44,1,Gold,.671f,0);}
   u.Raute(x+9,ny,sel?7:4,geht?Gold:Linie,sel?1:.6f);if(sel)u.Raute(x+9,ny,3,Gold,1,true);
   u.Wort(namen[i],x+34,ny,sel?30:28,sel?Elfen:geht?Text:Grau,4,0,0,1,b-60);
   if(z!="")u.Wort(z,x+35,y+17+16*(u.textSkala-1),14,sel?Text:Grau,0,0,0,1,b-60);
   if(geht&&(u.Taste(x-12,y-29,b,58)||sel&&Gedrueckt(KeyCode.Return))){
    startNr=i;
    if(i==0)Plan(TitelWeiter);else if(i==1)Plan(TitelNeu);else if(i==2)NetzTitelOeffnen();else if(i==3)Plan(EigeneOeffnen);else titelUntermenu=i-3;
    break;
   }
   y+=zeile;
  }
  u.textSkala=schrift;
 }
}
}
