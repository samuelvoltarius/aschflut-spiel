using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// „Vor Ort auswählen“: Im Schulterblick ist die Maus gefangen, der Controller hat ohne Fenster keinen Fokus.
// Diese Auswahl hält die Reise wie ein Fenster an und gibt Maus und Fokus für die Tafeln und Knöpfe in der Welt frei.
public partial class Ablauf {
 bool vorOrt,vorOrtArbeit;int vorOrtZahl;
 bool VorOrtArbeitet=>fahrt!=null&&(fahrt.KetteSpielerRezept!=""||fahrt.AktuelleBerufsaktion?.phase==1);
 // Rückgabe true: Taste ist verbraucht
 bool VorOrtTaste(){
   if(fenster!=""||versteckt||weltprobeTemporaer){vorOrt=false;return false;}
   bool arbeit=VorOrtArbeitet;if(vorOrt&&arbeit&&!vorOrtArbeit)vorOrt=false;vorOrtArbeit=arbeit; // begonnene Arbeit braucht laufende Zeit
   if(vorOrt&&(vorOrtZahl==0||Gedrueckt(KeyCode.W)||Gedrueckt(KeyCode.A)||Gedrueckt(KeyCode.S)||Gedrueckt(KeyCode.D)))vorOrt=false;
   if(!BelDruck(Bel.Auswahl))return false;
   if(vorOrt)vorOrt=false;
   else if(vorOrtZahl>0){vorOrt=true;fahrt.Stopp();}
   else Melde("Hier gibt es gerade nichts auszuwählen.");
   return true;
 }
 // Große Schrift: Am Rand ist neben der Zauberleiste kein Platz zum Wachsen. Während der Auswahl steht die erste Tafel deshalb groß in der Mitte.
 int vorOrtGross; // 0 aus, 1 erlaubt, 2 steht
 bool GrosseTafel(float b,float h,out float x,out float y){
   x=y=0;if(vorOrtGross!=1)return false;vorOrtGross=2;
   u.Lupe(1);float weite=u.w,hoehe=u.h,z=Clamp((hoehe-40)/h,1,textGroesse);
   u.Lupe(z);x=(weite/z-b)*.5f;y=(hoehe/z-h)*.5f;u.Belegt(x,y,b,h);return true;
 }
 // „Post · Markt · 2 mehr“: nennt, was hier zu tun ist, solange die Knöpfe noch eingeklappt sind
 string VorOrtKurz(float platz){
   int n=hudHandlungen.Count;if(n==0)return "Vor Ort auswählen";
   string s="";int rest=n;
   for(int i=n-1;i>=0;i--){ // in der Reihenfolge, in der die Knöpfe untereinander stehen; was nicht passt, zählt mit
     string neu=s+(s==""?"":"  ·  ")+hudHandlungen[i].Split(new[]{" · "},System.StringSplitOptions.None)[0];
     if(u.Breite(neu+(rest>1?"  ·  "+(rest-1)+" mehr":""),14,1)>platz)continue;s=neu;rest--;
   }
   return s==""?"Vor Ort auswählen":rest>0?s+"  ·  "+rest+" mehr":s;
 }
 // Zählt die bedienbaren Felder der Tafeln und zeigt, mit welcher Taste man sie erreicht
 void VorOrtHinweise(){
   int vor=u.FokusMerken();hudHandlungen.Clear();
   vorOrtGross=vorOrt&&textGroesse>1.001f?1:0;MarktHinweis();if(vorOrtGross==1)vorOrtGross=0;
   vorOrtZahl=u.FokusZahl-vor+hudHandlungen.Count;
   if(vorOrtZahl==0||weltprobeTemporaer||!vorOrt&&!Schulter&&!padAnzeige)return;
   u.Lupe(1);float l=StapelLupe(),b=316;hudRoh+=40;hudLinksUnten-=32*l;u.Lupe(l);float y=hudLinksUnten/l;hudLinksUnten-=8*l;hudStapel+=40*l;
   HudKarte(16,y,b,32,.95f,vorOrt?Wasser:Gold);float x=30+u.Kappe(vorOrt?padAnzeige?"B":"Esc":TN(Bel.Auswahl),30,y+16)+10;
   u.Wort(vorOrt?"Auswahl beenden":VorOrtKurz(b+8-x),x,y+16,14,Elfen,1,0,0,1,b+8-x);
 }
}
}
