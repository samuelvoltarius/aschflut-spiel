using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Oberfläche der Szenen: Balken, Untertitel, Titelkarte, Pause, Überspringen.
public partial class Ablauf {
 static readonly string[] untertitelStufen={"Klein","Normal","Groß","Sehr groß"};
 static readonly float[] untertitelGrade={20,26,33,41};
 int untertitelStufe=-1;bool untertitelAus;float szenenHinweis;
 void UntertitelLaden(){
   if(untertitelStufe>=0)return;
   untertitelStufe=1;untertitelAus=false;if(Test)return;
   untertitelStufe=Clamp(PlayerPrefs.GetInt("UntertitelStufe",1),0,3);untertitelAus=PlayerPrefs.GetInt("UntertitelAus",0)==1;
 }
 void UntertitelSichern(){if(Test)return;PlayerPrefs.SetInt("UntertitelStufe",untertitelStufe);PlayerPrefs.SetInt("UntertitelAus",untertitelAus?1:0);}
 // true = Szene beenden. Esc, P oder Leertaste öffnet die Pause. Der erste Druck auf Eingabe zeigt den Hinweis, der zweite überspringt
 // den laufenden Teil. In der Pause überspringt Eingabe alles.
 bool SzenenTasten(){
   UntertitelLaden();
   if(Gedrueckt(KeyCode.Escape)||Gedrueckt(KeyCode.P)||Gedrueckt(KeyCode.Space)||Gedrueckt(KeyCode.JoystickButton7)){szenenPause=!szenenPause;ton.Effekt("tap",.3f);return false;}
   if(Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.KeypadEnter)||Gedrueckt(KeyCode.JoystickButton1)){
     if(szenenPause)return true;
     if(szenenHinweis>uiZeit){TeilUeberspringen();szenenHinweis=uiZeit+2;return false;}
     szenenHinweis=uiZeit+3.5f;
   }else if(!Test&&(Linksklick||Input.anyKeyDown))szenenHinweis=uiZeit+3.5f;
   return false;
 }
 void SzenenHud(){
   UntertitelLaden();
   var e=Szenenbild;if(e==null)return;
   float deckung=u.deckungsZusatz;int kontrast=u.kontrastStufe;u.deckungsZusatz=0;u.kontrastStufe=0; // Blenden brauchen echte Deckung
   u.Schutz(0,0,u.w,u.h);float balken=u.h*.118f;
   if(blendeRest>0&&szenenBlende!=null)u.Ausschnitt(szenenBlende,0,0,u.w,u.h,new Rect(0,0,1,1),SmoothStep(0,1,blendeRest/blendeDauer));
   float schwarz=0;
   if(e.blendeEin>0)schwarz=Max(schwarz,1-SmoothStep(0,1,szenenZeit/e.blendeEin));
   if(e.blendeAus>0)schwarz=Max(schwarz,1-SmoothStep(0,1,(e.dauer-szenenZeit)/e.blendeAus));
   Schwarz(0,0,u.w,u.h,schwarz);
   // Balken fahren am Anfang herein und bei der letzten Fahrt wieder hinaus.
   float auf=Min(1,szenenUhr/1.1f);if(e.zurReise)auf*=1-SmoothStep(0,1,InverseLerp(e.dauer-1.4f,e.dauer-.1f,szenenZeit));
   Schwarz(0,0,u.w,balken*auf,1);Schwarz(0,u.h-balken*auf,u.w,balken*auf,1);
   if(e.titel!=null&&szenenZeit>e.titelAb){
     float a=SmoothStep(0,1,(szenenZeit-e.titelAb)/1.5f)*SmoothStep(0,1,(e.dauer-szenenZeit)/.9f);
     u.Verlauf(0,u.h*.43f-150,u.w,150,0x120d10,0,.34f*a,true);u.Verlauf(0,u.h*.43f,u.w,210,0x120d10,.34f*a,0,true);
     u.Wort(e.titel,u.w*.5f,u.h*.43f,92,Elfen,3,1,9*Lerp(.8f,1,a),a);
     u.Verlauf(u.w*.5f-240,u.h*.43f+66,240,1,Gold,0,.8f*a);u.Verlauf(u.w*.5f,u.h*.43f+66,240,1,Gold,.8f*a,0);u.Raute(u.w*.5f,u.h*.43f+66,4,Gold,a,true);
     if(e.untertitelTitel!=null)u.Wort(e.untertitelTitel,u.w*.5f,u.h*.43f+98,24,Elfen,4,1,1.2f,a);
   }
   if(!untertitelAus)foreach(var t in e.texte){
     float z=szenenZeit-t.von;if(z<0||z>t.dauer)continue;
     UntertitelZeigen(t,Min(1,Min(z/.35f,(t.dauer-z)/.35f)),balken,kontrast);
   }
   u.deckungsZusatz=deckung;u.kontrastStufe=kontrast;
   if(szenenPause)SzenenPauseSeite();
   else if(szenenHinweis>uiZeit)u.Wort("Eingabe  Weiter zum nächsten Teil     ·     Esc  Pause und alles überspringen",u.w-34,balken*.5f,14,Text,1,2,0,Min(1,(szenenHinweis-uiZeit)*2));
 }
 void Schwarz(float x,float y,float b,float h,float a){if(a>.002f)u.Grund(x,y,b,h,0,a);}
 void UntertitelZeigen(Untertitel t,float a,float balken,int kontrast){
   float grad=untertitelGrade[untertitelStufe],alt=u.textSkala;
   // Die eigene Stufe gilt zusätzlich zur allgemeinen Textgröße, aber höchstens bis zur lesbaren Bildbreite.
   u.textSkala=Min(alt,1.5f);
   float breite=Min(u.w*.86f,1120*Max(1,grad/26)),zeile=grad*u.textSkala*1.38f;
   int n=UntertitelZeilen(t.text,0,0,breite,grad,zeile,0);
   // Mehrere Zeilen gleich lang umbrechen, damit kein einzelnes Wort übrig bleibt.
   if(n>1)while(breite>200&&UntertitelZeilen(t.text,0,0,breite-24,grad,zeile,0)==n)breite-=24;
   // Der Text steht im unteren Balken, also immer auf Schwarz. Was darüber hinausragt, bekommt eine dunkle Fläche.
   bool name=!string.IsNullOrEmpty(t.sprecher);float hoch=n*zeile+(name?22+zeile*.1f:0);
   float unten=Min(u.h-14,u.h-balken*.5f+hoch*.5f),oben=unten-n*zeile,kante=u.h-balken,rand=unten-hoch-8;
   if(rand<kante){float grund=(kontrast>0?.95f:.8f)*a;u.Verlauf(0,rand-46,u.w,46,0x050407,0,grund,true);u.Grund(0,rand,u.w,kante-rand,0x050407,grund);}
   if(name)u.Wort(t.sprecher.ToUpperInvariant(),u.w*.5f,oben-9,13,Gold,1,1,2.2f,a);
   UntertitelZeilen(t.text,u.w*.5f,oben+zeile*.5f,breite,grad,zeile,a);
   u.textSkala=alt;
 }
 int UntertitelZeilen(string text,float x,float y,float breite,float grad,float zeile,float a){
   string reihe="";int n=0;
   void Weg(){if(reihe=="")return;n++;if(a<=0){reihe="";return;}u.Wort(reihe,x+1.6f,y+1.8f,grad,Dunkel,4,1,0,a);u.Wort(reihe,x,y,grad,Elfen,4,1,0,a);y+=zeile;reihe="";}
   foreach(string w in text.Split(' ')){string probe=reihe==""?w:reihe+" "+w;if(u.Breite(probe,grad,4)>breite){Weg();reihe=w;}else reihe=probe;}
   Weg();return n;
 }
 void SzenenPauseSeite(){
   Schwarz(0,0,u.w,u.h,.5f);
   float b=520,x=(u.w-b)*.5f,y=u.h*.5f-217;
   u.Tafel(x,y,b,434,.985f);u.Rubrik("Pause",x+34,y+34);u.Wort(szene.name,x+32,y+68,27,Elfen,3,0,.3f,1,b-64);
   if(u.Knopf("Weiter",x+34,y+104,b-68,46,true))szenenPause=false;
   if(u.Knopf("Diesen Teil überspringen",x+34,y+158,b-68,46)){TeilUeberspringen();return;}
   if(u.Knopf("Alles überspringen   ·   Eingabe",x+34,y+212,b-68,46)){SzeneEnde();return;}
   y+=54;
   u.Wort("Untertitel",x+34,y+232,15,Text,1);
   for(int i=0;i<4;i++){float kb=(b-68-24)/5f;if(u.Knopf(untertitelStufen[i],x+34+i*(kb+6),y+250,kb,38,!untertitelAus&&untertitelStufe==i,true,1,13)){untertitelStufe=i;untertitelAus=false;UntertitelSichern();}}
   {float kb=(b-68-24)/5f;if(u.Knopf("Aus",x+34+4*(kb+6),y+250,kb,38,untertitelAus,true,1,13)){untertitelAus=!untertitelAus;UntertitelSichern();}}
   if(u.Knopf(bewegungAus?"Bewegung reduzieren: An":"Bewegung reduzieren: Aus",x+34,y+306,b-68,42,bewegungAus)){bewegungAus=!bewegungAus;LesbarkeitAnwenden();LesbarkeitSichern();}
 }
 // Weiche Blende vom letzten Szenenbild in die freie Reise, gezeichnet über der Anzeige.
 void SzenenNachblende(float dt){
   if(szene!=null||blendeRest<=0||szenenBlende==null)return;
   u.Ausschnitt(szenenBlende,0,0,u.w,u.h,new Rect(0,0,1,1),SmoothStep(0,1,blendeRest/blendeDauer));
   blendeRest-=dt;if(blendeRest<=0){szenenBlende.Release();Destroy(szenenBlende);szenenBlende=null;}
 }
}
}
