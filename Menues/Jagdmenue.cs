using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 bool JagdbankOffen;
 string JagdMeldung;
 void Jagdseite(){
   var f=fahrt;var s=f.s;var w=f.w;
   int rezept=Clamp(s.wunsch,0,8);
   // Tastatur und Gamepad: hoch/runter oder LB/RB wählen das Rezept, Eingabe/A schmiedet, Rücktaste/B geht zurück.
   int schritt=Gedrueckt(KeyCode.DownArrow)||Gedrueckt(KeyCode.JoystickButton5)?1:Gedrueckt(KeyCode.UpArrow)||Gedrueckt(KeyCode.JoystickButton4)?-1:0;
   if(schritt!=0){s.wunsch=Clamp(rezept+schritt,0,8);JagdMeldung=null;f.geaendert=true;}
   if(Gedrueckt(KeyCode.Backspace)||Gedrueckt(KeyCode.JoystickButton1)){JagdbankOffen=false;JagdMeldung=null;return;}
   const float b=1220,h=800;
   float x=Platte("Jagdbank   ·   "+f.g.shrines[0].name,"Neun Teile aus drei Jagden",b,h,out float y,false);
   if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)){JagdbankOffen=false;JagdMeldung=null;return;}
   float lx=x+32,ly=y+122,lw=404;
   int[] ton={0xf0a06a,0x8fcaff,0xd8b06a};
   for(int serie=0;serie<3;serie++){
     float gy=ly+serie*196;
     u.Wort(f.g.bosses[serie].name,lx,gy+8,18,ton[serie],3);u.Trenner(lx,gy+24,lw,.5f);
     for(int slot=0;slot<3;slot++){
       int r=serie*3+slot;float zy=gy+34+slot*51;
       if(u.Zeile(lx,zy,lw,46,r==rezept)){s.wunsch=r;JagdMeldung=null;f.geaendert=true;}
       bool geht=f.JagdKann(r);u.Symbol(geht?"haken":"schloss",lx+20,zy+23,8,geht?Wasser:Grau);
       u.Wort(Fahrt.JagdSlots[slot],lx+38,zy+23,15,Elfen,1);
       u.Wort(f.JagdKosten(r),lx+lw-12,zy+23,13,geht?Text:Grau,0,2,0,1,lw-60-u.Breite(Fahrt.JagdSlots[slot],15,1));
     }
   }
   rezept=Clamp(s.wunsch,0,8);
   float rx=x+468,ry=y+122,rw=b-500;
   var a=f.Jagdzeigen(rezept);int farbe=a!=null?w.Farbe(a.rank):Linie;
   u.Mulde(rx,ry,rw,206);
   if(a!=null){
     Fundbild(a,rx+14,ry+14,92);u.Rahmen(rx+14,ry+14,92,92,farbe,.9f);
     u.Wort(a.name,rx+124,ry+28,23,farbe,4,0,0,1,rw-140);
     u.Wort(w.rarity[a.rank]+"   ·   Stufe "+a.level+"   ·   "+w.sets[a.set].name,rx+124,ry+56,14,Text,0,0,0,1,rw-140);
     string wert="Wert "+a.Guete;u.Wort(wert,rx+124,ry+84,17,Elfen,1);
     var alt=s.Getragen(a.slot);
     if(alt!=null){int d=a.Guete-alt.Guete;float vx=rx+140+u.Breite(wert,17,1);if(d!=0)u.Symbol(d>0?"hoch":"runter",vx+7,ry+84,7,d>0?Wasser:Rot);u.Wort((d>0?"+":"")+d+" zum angelegten Stück",vx+22,ry+84,14,d>0?Wasser:d==0?Grau:Rot,1,0,0,1,rw-200);}
     for(int j=0;j<a.arten.Length;j++)u.Wort(a.Zeile(j),rx+16+(j%2)*rw*.5f,ry+128+j/2*24,15,Elfen,0,0,0,1,rw*.5f-24);
   }
   float ty=ry+226;
   u.Wort("Werkstoff",rx+30,ty,14,Gold,1);u.Wort("Fundort",rx+190,ty,14,Gold,1);u.Wort("Vorrat",rx+rw-96,ty,14,Gold,1,2);u.Wort("Bedarf",rx+rw-14,ty,14,Gold,1,2);
   u.Trenner(rx,ty+13,rw,.5f);
   for(int i=0;i<6;i++){
     int bed=f.Jagdbedarf(rezept,i);bool braucht=bed>0,genug=s.vorrat[i]>=bed;float yy=ty+22+i*31;
     if(braucht)u.Mulde(rx,yy,rw,28,.6f,genug?Wasser:Rot,.4f);
     if(braucht)u.Symbol(genug?"haken":"kreuz",rx+15,yy+14,6,genug?Wasser:Rot);
     Warenbild(Fahrt.Jagdstoffe[i],rx+30,yy+2,24,braucht?1:.55f);u.Wort(Fahrt.Jagdstoffe[i],rx+62,yy+14,14,braucht?Elfen:Grau,braucht?1:0,0,0,1,122);
     u.Wort(f.JagdQuelle(i),rx+190,yy+14,14,braucht?Text:Grau,0,0,0,1,rw-350);
     u.Wort(""+s.vorrat[i],rx+rw-96,yy+14,14,braucht?genug?Wasser:Rot:Grau,1,2);
     u.Wort(braucht?""+bed:"–",rx+rw-14,yy+14,14,braucht?genug?Wasser:Rot:Grau,1,2);
   }
   float cy=y+h-154;bool kann=f.JagdKann(rezept);string fehlt=null;
   for(int i=0;i<6&&fehlt==null;i++){
     int bed=f.Jagdbedarf(rezept,i);
     if(bed>s.vorrat[i])fehlt="Es fehlen "+(bed-s.vorrat[i])+" × "+Fahrt.Jagdstoffe[i]+"   ·   Fundort: "+f.JagdQuelle(i);
   }
   f.JagdGrund(rezept,out string hinweis);if(hinweis=="Es fehlen Werkstoffe der Jagd.")hinweis=fehlt??hinweis;
   // Fehlende Werkstoffe stehen rot in der Liste; jeder andere Grund (volle Tasche, Stufe) gehört hinter die Fertigmeldung
   string stand=JagdMeldung==null?hinweis:JagdMeldung+(kann||fehlt!=null?"":"   ·   "+hinweis);
   u.Wort(stand,rx,cy-24,15,JagdMeldung!=null?Gold:kann?Wasser:Rot,1,0,0,1,rw);
   if(u.Knopf("Schmieden",rx,cy,rw*.58f,48,true,kann)||kann&&(Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.JoystickButton0))){
     var neu=f.Jagdschmiede(rezept);
     if(neu!=null)JagdMeldung="Gefertigt: "+neu.name+(Speichern()?"   ·   in der Tasche":"   ·   Sicherung offen");
   }
   if(u.Knopf("Zurück zur Schmiede",rx+rw*.58f+12,cy,rw*.42f-12,48)){JagdbankOffen=false;JagdMeldung=null;}
   u.Wort("Schmied Stufe "+f.Berufsstufe("held","schmied")+" von "+Fahrt.JagdBerufsstufe(rezept)+" nötig"+(a!=null&&a.rollenMaske!=0?"   ·   Tragbar für: "+Ausruestungsprofile.Namen(a.rollenMaske,f.s.ausruestungsRolle):""),rx,cy+68,14,Text,0,0,0,1,rw);
   u.Wort("Hoch/Runter oder LB/RB   Rezept   ·   Eingabe oder A   Schmieden   ·   Rücktaste oder B   Zurück",x+32,y+h-32,14,Grau,0,0,0,1,b-64);
   u.Wort("Der Boss lässt sein eigenes Teil weiterhin direkt fallen.",rx,cy+92,14,Grau,0,0,0,1,rw);
 }
}
}
