using System;
using System.IO;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 // In Unity gerenderte Porträts aus demselben Körper- und Ausrüstungssystem.
 // Die Bilddateien sind optional. Ein fehlender Ausschnitt blockiert keinen Spielstand.
 readonly Texture2D[] reiseBilder=new Texture2D[18];
 readonly bool[] reiseGeprueft=new bool[18];
 static readonly string[] ReiseSetNamen={"Nebelflügel","Kronenhirsch","Glutpanzer"};
 static readonly string[] ReiseStile={"Magie","Bogenschießen","Nahkampf","Freie Hand"};
 static readonly string[] ReiseKurzwahl={"Fernzauber mit dem Sternstab","Distanz und Bewegung mit dem Mondbogen","Schwert, Schild und Deckung","Ohne feste Waffe starten"};
 int AktuellesProfil=>neueFigur?reisenderProfil:schwester;
 static int ReiseFarbe(int i)=>i==0?0xc1e9fa:i==1?0xa9d9ba:0xf9bd93;
 Texture2D ReisePortraet(int i,int stil){
  if(i<0||i>5||stil<0||stil>2)return null;
  int k=i*3+stil;
  if(reiseGeprueft[k])return reiseBilder[k];
  reiseGeprueft[k]=true;
  var datei=Path.Combine(Application.streamingAssetsPath,"Bildnisse","Reise"+i+"_"+stil+".png");
  Texture2D probe=null;
  try{
   if(!File.Exists(datei))return null;
   var d=File.ReadAllBytes(datei);
   if(d.Length<100||d.Length>6400000)return null;
   probe=new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="Reise · "+i+" · "+stil,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
   if(!probe.LoadImage(d,true)||probe.width!=768||probe.height!=1034)return null;
   reiseBilder[k]=probe;probe=null;return reiseBilder[k];
  }catch(Exception){return null;}finally{if(probe)Destroy(probe);}
 }
 void ReiseBilderEnde(){
  for(int i=0;i<reiseBilder.Length;i++){if(reiseBilder[i])Destroy(reiseBilder[i]);reiseBilder[i]=null;reiseGeprueft[i]=false;}
 }
 bool ReiseKarte(int i,int stil,float l,float t,float b,float h,bool aktiv,string titel,string status,bool klein=false){
  bool hover=u.Bereich(l,t,b,h);
  var bild=ReisePortraet(i,stil);
  int farbe=aktiv?Gold:hover?Elfen:Linie;
  float m=l+b*.5f,wert=aktiv?1:hover?.95f:.77f;
  if(h<210&&bild){
   // Seitlich freigestellter Platz für Namen. Genug Kopfhöhe bis zum
   // Rüstungsansatz behalten, unabhängig vom Seitenverhältnis der Karte.
   int tint=aktiv?0x292026:0x100e13;
   float breite=b*.719f,links=l+b-breite,ry=h*bild.width/(breite*bild.height);
   float oben=Mathf.Min((i<3?.057f:.071f),1-ry);
   u.Grund(l-1,t-1,b+2,h+2,tint);
   u.Ausschnitt(bild,links,t,breite,h,new Rect(0,oben,1,ry),1,aktiv||hover?0xffffff:0xeee9e7);
   u.Verlauf(links,t,breite*.41f,h,tint,1,0);
   u.Verlauf(l,t+h*.56f,b,h*.44f,0x07060a,0,.8f,true);
   u.Verlauf(l,t,b*.51f,h,0x07060a,.6f,0);
   if(!klein){
    u.Raute(l+23,t+23,12,aktiv?Gold:Linie,.82f,false);
    u.Wort((i+1).ToString(),l+23,t+23,13,aktiv?Gold:Text,1,1);
   }
   float ty=t+h-(klein?25:47);
   u.Wort(titel,l+16,ty,21,aktiv?Elfen:Text,3,0,.22f,1,b*.65f);
   if(!klein)u.Wort(status,l+17,ty+24,14,aktiv?Gold:Grau,0,0,.09f,1,b*.58f);
   u.Rahmen(l,t,b,h,farbe,aktiv?1:hover?.8f:.55f,aktiv?2:1);
   if(aktiv){u.Rahmen(l-4,t-4,b+8,h+8,Gold,.52f);u.Raute(l+b*.5f,t,6,Gold,1,true);}
   return u.Taste(l,t,b,h);
  }
  u.Grund(l-2,t-2,b+4,h+4,0x08070b,.98f);
  bool kompakt=h<210;float hoch=kompakt?h-32:klein?h-21:h-78;
  float y=t+hoch;
  if(bild){
   float zoom=Mathf.Max(b/bild.width,hoch/bild.height);
   float rx=b/zoom/bild.width,ry=hoch/zoom/bild.height;
   u.Ausschnitt(bild,l,t,b,hoch,new Rect(.52f*(1-rx),(kompakt?.083f:.12f)*(1-ry),rx,ry),1,aktiv?0xffffff:hover?0xede8e5:0xbdb6b4);
  }else if(i<3){
   float hochAlt=b*2;
   u.Ausschnitt(u.Bild("heroines"),l,t,b,hoch,new Rect((i+.006f)/3,.005f,.988f/3,Mathf.Min(.99f,hoch/hochAlt)),wert);
  }else{
   u.Motiv("vesper",l,t,b,hoch,.74f,.38f,.44f);
   u.Stern(m,t+hoch*.48f,32,Gold);
  }
  u.Grund(l,y,b,h-hoch,0x0d0c12);
  u.Verlauf(l,y-hoch*.455f,b,hoch*.455f,0x0d0c12,0,1,true);
  u.Grund(l,t,b,klein?2:3,farbe,aktiv?1:.4f);
  u.Rahmen(l,t,b,h,farbe,aktiv?.96f:hover?.77f:.52f,aktiv?1.8f:1);
  if(aktiv){
   u.Rahmen(l-5,t-5,b+10,h+10,Gold,.43f);
   u.Raute(m,t,klein?5:7,Gold,1,true);
  }
  if(kompakt){
   u.Wort(titel,klein?m:l+14,y+16,20,aktiv?Elfen:Text,3,klein?1:0,.14f,1,klein?b-18:b*.53f);
   if(!klein){
    u.Wort(status,l+b-12,y+16,14,aktiv?Gold:Grau,0,2,.04f,1,108);
    u.Grund(l+8,t+8,22,22,0x08070b,.72f);u.Wort((i+1).ToString(),l+19,t+19,14,aktiv?Gold:Text,1,1);
   }
   return u.Taste(l,t,b,h);
  }
  u.Wort(titel,m,klein?t+h-26:y-5,klein?19:24,aktiv?Elfen:Text,3,1,.42f,1,b-12);
  if(!klein){
   u.Grund(m-b*.29f,y+24,b*.58f,1,Linie,.72f);
   u.Raute(m,y+24,3,Gold,1,true);
   u.Rubrik(status,m,y+51,aktiv?Gold:Grau,1,1.05f);
   u.Wort((i+1).ToString(),l+16,t+20,14,aktiv?Gold:Grau,1,1);
  }
  return u.Taste(l,t,b,h);
 }
 bool ReiseKlassenZeile(int i,int stil,float x,float y,float b,bool frei){
  bool an=i==stil,hover=frei&&u.Bereich(x,y,b,57);
  int ton=ReiseFarbe(i);
  u.Grund(x,y,b,57,an?0x392b24:0x100e13,.93f);
  if(an||hover)u.Verlauf(x,y,b,57,ton,an?.13f:.07f,.013f);
  u.Grund(x,y,3,57,ton,an?1:.42f);
  u.Rahmen(x,y,b,57,an?Gold:Linie,an?.83f:hover?.75f:.25f);
  u.Raute(x+24,y+28,6,an?Gold:Grau,an?1:.65f,an);
  u.Wort(ReiseStile[i],x+45,y+17,18,an?Elfen:Text,1,0,0,frei?1:.58f);
  u.Wort(ReiseKurzwahl[i],x+45,y+39,14,an?Elfen:Grau,0,0,0,frei?1:.61f,b-53);
  return u.Taste(x,y,b,57,frei);
 }
}
}
