using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// G3: Anzeige beim Fangen und das Fenster „Deine Tiere“ mit Name, Futter, Ruhe, Begleitung und Freilassen.
public partial class Ablauf {
 int tierWahl,tierFrei;bool tierTippt;string tierEntwurf="",tierInfo;
 // Hinweis und Balken während Beobachten, Futter, Beruhigen und Geduldsprobe.
 void TierHud(){
  var f=fahrt;if(f==null||f.probe||!f.g.Bruch)return;
  if(f.TierFenster!=0&&fenster==""){TierOeffnen(f.TierFenster);f.TierFenster=0;return;}
  var v=f.Versuch;if(v==null||f.k.gefahr>0)return;var w=Tierarten.Von(v.Art);if(v.phase==0&&v.beobachtet<.8f)return;
  bool fertig=v.beobachtet>=w.beobachten;if(nachLage&&v.phase==0&&HudBanner)return;if(nachLage&&v.phase==0&&v.beobachtet>=w.beobachten&&!HudZeile("tier "+v.Art))return;float c=u.w/2,y=u.h-(nachLage?288:330);string titel,text;float teil;int ton=Gold;
  if(v.phase==0){titel="Beobachten  ·  "+w.name;teil=v.beobachtet/w.beobachten;text=fertig?"Mag "+w.futter+(f.TierFutter(v.Art,false,out _)?"":" (fehlt dir)"):"Bleib ruhig und beobachte das Tier.";}
  else if(v.phase==Fangversuch.Futter){titel="Futter  ·  "+w.name;teil=Clamp01((v.koeder-f.p.ort).magnitude/w.abstand);text=teil<1?"Geh langsam vom Futter zurück.":"Warte ruhig, bis das Tier kommt.";}
  else if(v.phase==Fangversuch.Beruhigen){titel="Beruhigen  ·  "+w.name;teil=v.zutrauen;text=v.zutrauen<.6f?"Beweg dich nur langsam ("+LangsamWort+").":(v.Ort-f.p.ort).magnitude>w.greifen?"Komm langsam ganz heran.":"Es lässt dich heran.";}
  else{titel="Geduldsprobe  ·  "+v.schritte+" / "+w.schritte;teil=v.schritte/(float)w.schritte;ton=v.frisst?0x8befb2:Rot;text=v.frisst?v.genutzt?"Gut. Warte auf das nächste Mal.":"Es schaut weg: "+TN(Bel.Ansprechen)+" drücken":"Es schaut dich an: nicht bewegen";}
  Saum(c-230,y,460,74,nachLage?.6f:.84f);u.Belegt(c-230,y,460,74);Beschriftung(titel,c,y+16,17,ton,1);Beschriftung(text,c,y+38,15,Elfen,1,1,1,430);
  u.Grund(c-160,y+54,320,4,0x120e15,.9f);u.Grund(c-160,y+54,320*Clamp01(teil),4,ton,.95f);
  if(v.unruhe>.05f){u.Grund(c-160,y+62,320,4,0x120e15,.9f);u.Grund(c-160,y+62,320*Clamp01(v.unruhe),4,Rot,.95f);Beschriftung("Unruhe",c-170,y+64,12,Grau,1,2);}
 }
 void TierOeffnen(int id){tierWahl=id;tierFrei=0;tierTippt=false;tierInfo=null;Fenster("tiere");if(fahrt.TierNeu==id&&fahrt.TierVon(id)!=null){tierEntwurf="";tierTippt=true;tierInfo="Gib dem Tier einen Namen.";}}
 // Solange ein Name getippt wird, gehören alle Tasten dem Eingabefeld.
 bool TierTippen(){
  if(!tierTippt)return false;if(fenster!="tiere"){tierTippt=false;return false;}
  if(Gedrueckt(KeyCode.Escape)){tierTippt=false;return true;}
  if(!Test&&Application.isFocused)foreach(char z in Input.inputString){
   if(z=='\b'){if(tierEntwurf.Length>0)tierEntwurf=tierEntwurf.Substring(0,tierEntwurf.Length-1);}
   else if(z=='\n'||z=='\r'){TierName();break;}
   else if(!char.IsControl(z)&&tierEntwurf.Length<23)tierEntwurf+=z;
  }
  return true;
 }
 void TierName(){if(fahrt.TierNennen(tierWahl,tierEntwurf,out tierInfo)){tierTippt=false;Speichern();}}
 void TierBalken(string name,float x,float y,float wert,string text){
  u.Wort(name,x,y,15,Grau,1);u.Wort(text,x+470,y,15,wert<.2f?Rot:Text,1,2);u.Grund(x,y+15,470,7,0x120e15,.95f);u.Grund(x,y+15,470*Clamp01(wert),7,wert<.2f?Rot:Gold,.9f);
 }
 void Tierfenster(){
  var f=fahrt;var liste=f.Tierliste;float x=Platte(liste.Count+" von "+Tierbestand.Hoechstens+" Tieren","Deine Tiere",1000,690,out float y);x+=33;float ty=y+122;
  if(liste.Count==0){
   u.Absatz("Noch begleitet dich kein Tier. Hasen, Raben, Hirsche, Wölfe und Bären leben frei in der Wildnis.",x,ty+10,900,18,Text);
   string[] weg={"Beobachten: Bleib ruhig stehen oder schleiche ("+LangsamWort+"), bis das Tier dich duldet.","Futter: Leg passendes Futter aus und geh langsam zurück.","Beruhigen: Lass es fressen und komm ganz langsam näher.","Geduldsprobe: Streck die Hand nur aus, wenn das Tier wegschaut."};
   for(int i=0;i<4;i++){u.Raute(x+10,ty+92+i*42,7,Gold,1,true);u.Wort(weg[i],x+32,ty+92+i*42,16,Elfen,0,0,0,1,880);}
   u.Absatz("Muttertiere, Jungtiere und die letzten einer Art lassen sich nicht fangen.",x,ty+280,900,15,Grau);
   if(u.Knopf("Zurück",x+744,y+624,190,40,true))Fenster("");return;
  }
  var t=f.TierVon(tierWahl);if(t==null){t=liste[0];tierWahl=t.id;}
  for(int i=0;i<liste.Count;i++){
   var a=liste[i];float zy=ty+i*57;bool an=a.id==tierWahl,hover=u.Bereich(x,zy,330,51);u.Grund(x,zy,330,51,an?0x473225:hover?0x2d2026:Dunkel,.96f);u.Rahmen(x,zy,330,51,an?Gold:Linie,an||hover?1:.34f);
   u.Wort(a.name,x+16,zy+17,18,Elfen,4,0,0,1,300);u.Wort(TierLage(f,a),x+16,zy+38,13,a.ohnmacht>0||a.satt<.2f?Rot:Grau,1,0,0,1,300);
   if(u.Taste(x,zy,330,51)&&!an){tierWahl=a.id;tierFrei=0;tierTippt=false;tierInfo=null;}
  }
  float rx=x+364,rb=570;var w=t.Werte;u.Grund(rx,ty,rb,452,Dunkel,.93f);u.Rahmen(rx,ty,rb,452,Linie,.59f);
  if(tierTippt){u.Grund(rx+24,ty+18,330,40,0x120e15,.97f);u.Rahmen(rx+24,ty+18,330,40,Gold);u.Wort(tierEntwurf+(Repeat(Time.unscaledTime,1)<.55f?"|":""),rx+36,ty+38,20,Elfen,4,0,0,1,306);
   if(u.Knopf("Übernehmen",rx+368,ty+18,178,40,true))TierName();}
  else{u.Wort(t.name,rx+24,ty+38,26,Elfen,3,0,0,1,330);if(u.Knopf("Namen ändern",rx+368,ty+18,178,40)){tierTippt=true;tierEntwurf=t.name==w.name?"":t.name;tierInfo=null;}}
  string rolle=w.rolle==Tierrolle.Tank?"Gefährte des Wildhüters: hält Gegner auf":w.rolle==Tierrolle.Schaden?"Gefährte des Wildhüters: greift an":t.Art==Tierart.Hirsch?"Reittier":"Friedlicher Begleiter";
  u.Wort(w.name+"  ·  "+rolle,rx+24,ty+78,15,Gold,1,0,0,1,rb-48);
  u.Wort("Größe "+RoundToInt(t.mass*100)+" %  ·  seit "+Max(0,FloorToInt((f.s.spielzeit-t.seit)/TalfaunaTal.TagLaenge))+" Tagen bei dir  ·  mag "+w.futter,rx+24,ty+102,14,Grau,0,0,0,1,rb-48);
  TierBalken("Sättigung",rx+24,ty+140,t.satt,t.satt>.7f?"satt":t.satt>.3f?"könnte fressen":"hungrig");TierBalken("Ruhe",rx+24,ty+184,t.ruhe,t.ruhe>.6f?"ausgeruht":t.ruhe>.2f?"etwas müde":"erschöpft");
  TierBalken("Vertrauen",rx+24,ty+228,t.vertrauen,t.vertrauen>.7f?"treu":t.vertrauen>.35f?"zutraulich":"scheu");TierBalken("Leben",rx+24,ty+272,t.leben,t.ohnmacht>0?"bewusstlos, noch "+CeilToInt(t.ohnmacht)+" s":RoundToInt(t.leben*100)+" %");
  bool nah=f.TierErreichbar(t),ruhig=f.k.gefahr<=0,mit=f.Begleittier==t;
  if(u.Knopf("Füttern",rx+24,ty+330,250,44,true,nah&&ruhig)){if(f.TierFuettern(t.id,out tierInfo))Speichern();}
  if(t.Art==Tierart.Hirsch)u.Absatz("Steht gesattelt bereit. Aufsitzen mit "+TN(Bel.Ansprechen)+".",rx+294,ty+342,250,14,Grau);
  else if(mit){if(u.Knopf("Ins Lager schicken",rx+294,ty+330,252,44,false,ruhig)&&f.TierInsLager(t.id,out tierInfo))Speichern();}
  else if(u.Knopf("Mitnehmen",rx+294,ty+330,252,44,false,nah&&ruhig)){if(f.TierMitnehmen(t.id,out tierInfo))Speichern();}
  if(u.Knopf(tierFrei==t.id?"Wirklich freilassen?":"Freilassen",rx+24,ty+386,250,44,false,ruhig)){
   if(tierFrei!=t.id){tierFrei=t.id;tierInfo=t.name+" kehrt dann in die Wildnis zurück.";}else{tierFrei=0;if(f.TierFreilassen(t.id,out tierInfo))Speichern();}
  }
  u.Wort(tierInfo??(nah?"":"Zum Versorgen musst du beim Tier oder im Lager sein."),x,y+644,15,tierInfo!=null?Elfen:Grau,1,0,0,1,720);
  if(u.Knopf("Zurück",x+744,y+624,190,40,true)){tierTippt=false;Fenster("");}
 }
 static string TierLage(Fahrt f,Tierling a)=>a.ohnmacht>0?"bewusstlos, erholt sich":a.Art==Tierart.Hirsch?"Reittier":f.Begleittier==a?"begleitet dich":a.satt<.2f?"hungrig im Lager":"ruht im Lager";
}
}
