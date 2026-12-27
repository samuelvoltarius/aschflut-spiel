using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Fenster und Anzeige zu „Ich stecke fest“. Regeln stehen in Spiel/Befreien.cs.
public partial class Ablauf {
 int befreienWahl;
 void PauseBefreien(float x,float y,float b){
   if(u.Knopf("Ich stecke fest",x,y,b,46,false,!fahrt.probe&&!weltprobeTemporaer)){befreienWahl=0;Fenster("befreien");}
 }
 void BefreienSeite(){
   var f=fahrt;var sperre=f.BefreienSperre();
   float x=Platte("Hilfe","Ich stecke fest",566,486,out var y)+34;y+=128;
   u.Absatz("Bleib nach dem Start "+(int)Fahrt.BefreienDauer+" Sekunden stehen. Dann kommst du zum letzten sicheren Punkt. Du verlierst nichts.",x,y,498,16,Text);
   u.Wort("Was ist passiert?",x,y+72,15,Gold,1);
   for(int i=0;i<Fahrt.BefreienAngaben.Length;i++)
     if(u.Knopf(Fahrt.BefreienAngaben[i],x,y+90+i*46,498,40,befreienWahl==i))befreienWahl=i;
   u.Wort(sperre??"Danach erst in "+RoundToInt(Fahrt.BefreienPause/60)+" Minuten wieder möglich.",x,y+248,14,sperre==null?Grau:Rot,0);
   if(u.Knopf("Befreien",x,y+272,244,46,true,sperre==null)&&f.BefreienStart(befreienWahl))Fortfahren();
   if(u.Knopf("Zurück",x+254,y+272,244,46))Fenster("pause");
 }
 bool BefreienHud(float c){
   var f=fahrt;if(f.BefreienRest<=0)return false;
   Saum(c-190,u.h-204,380,43);Beschriftung("Bleib stehen · noch "+CeilToInt(f.BefreienRest)+" s",c,u.h-185,17,Gold,1);
   float len=284*(1-f.BefreienRest/Fahrt.BefreienDauer);u.Grund(c-len/2,u.h-165,len,3,Wasser);return true;
 }
}
}
