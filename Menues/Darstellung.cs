using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 bool bildSeite,hinweise=true,trefferZahl=true,bildStoss=true;
 float ruckZeit,ruckKraft;
 Vector2Int vorWechsel,wahlGroesse,probeGroesse;
 FullScreenMode vorModus;
 float entscheidung;
 Vector2Int Anzeigeformat=>Test?probeGroesse:new Vector2Int(Screen.width,Screen.height);
 readonly List<Vector2Int> formate=new List<Vector2Int>();
 void AnzeigeStart(){
    if(!Test){
      film.glanz=PlayerPrefs.GetInt("Leuchteffekte",1)!=0;
      hinweise=PlayerPrefs.GetInt("Wegweiser",1)!=0;
      trefferZahl=PlayerPrefs.GetInt("Trefferzahlen",1)!=0;
      bildStoss=PlayerPrefs.GetInt("Kamerastoss",1)!=0;
      nachLage=PlayerPrefs.GetInt("AnzeigeNachLage",1)!=0;
      karteImmer=PlayerPrefs.GetInt("RundeKarteImmer",0)!=0;
      empfindlich=Begrenze(PlayerPrefs.GetFloat("KameraEmpfindlichkeit",1),EmpfMin,EmpfMax,1);
      schulterAbstand=Begrenze(PlayerPrefs.GetFloat("KameraAbstand",1),AbstMin,AbstMax,1);
      sichtZusatz=Begrenze(PlayerPrefs.GetFloat("KameraSichtfeld",0),FovMin,FovMax,0);
      BelLaden();
      LesbarkeitLaden();
    }else probeGroesse=new Vector2Int(bQA,hQA);
    if(Flag("--sparsam"))film.glanz=false;
 }
 void AnzeigeSichern(){
    if(Test)return;
    if(!Flag("--sparsam")&&(!sicherStart||film.glanz))PlayerPrefs.SetInt("Leuchteffekte",film.glanz?1:0);
    PlayerPrefs.SetInt("Wegweiser",hinweise?1:0);
    PlayerPrefs.SetInt("Trefferzahlen",trefferZahl?1:0);
    PlayerPrefs.SetInt("Kamerastoss",bildStoss?1:0);
    PlayerPrefs.SetInt("AnzeigeNachLage",nachLage?1:0);
    PlayerPrefs.SetInt("RundeKarteImmer",karteImmer?1:0);
    PlayerPrefs.SetFloat("KameraEmpfindlichkeit",empfindlich);
    PlayerPrefs.SetFloat("KameraAbstand",schulterAbstand);
    PlayerPrefs.SetFloat("KameraSichtfeld",sichtZusatz);
    BelSichern();
    LesbarkeitSichern();
 }
 // Nutzerwerte der Schulterkamera: Standard 100 % / 100 % / ±0°, Grenzen halten die Kamera brauchbar.
 bool kameraSeite;
 float schulterAbstand=1,sichtZusatz;
 const float EmpfMin=.5f,EmpfMax=2f,AbstMin=.75f,AbstMax=1.5f,FovMin=-10f,FovMax=20f;
 static float Begrenze(float v,float lo,float hi,float std)=>float.IsNaN(v)||float.IsInfinity(v)?std:Clamp(v,lo,hi);
 // Tastaturfokus der Seite: 0 Empfindlichkeit, 1 Abstand, 2 Sichtfeld, 3 Standardwerte, 4 Zurück.
 int kamWahl,kamZug=-1;
 void KameraOeffnen(){kameraSeite=true;kamWahl=0;kamZug=-1;}
 void KameraZurueck(){kameraSeite=false;kamWahl=0;kamZug=-1;Einstellen();}
 // Schritt 5 % bzw. 1° pro Taste, immer innerhalb der Grenzen; Zeile 0/1 in Faktor, Zeile 2 in Grad.
 static float KameraSchritt(int zeile,float wert,int richtung){
   if(zeile==2)return Begrenze(RoundToInt(wert+richtung),FovMin,FovMax,0);
   float lo=zeile==0?EmpfMin:AbstMin,hi=zeile==0?EmpfMax:AbstMax;
   return Begrenze(RoundToInt((wert+richtung*.05f)*100)*.01f,lo,hi,1);
 }
 // Reine Pruefroutine ohne Eingabe, PlayerPrefs oder Szene: leer = in Ordnung.
 static string KameraSchrittPruefen(){
   if(!Approximately(KameraSchritt(0,1,1),1.05f))return "Empfindlichkeit +5 %";
   if(!Approximately(KameraSchritt(0,EmpfMax,1),EmpfMax)||!Approximately(KameraSchritt(0,EmpfMin,-1),EmpfMin))return "Empfindlichkeit Grenzen";
   if(!Approximately(KameraSchritt(1,AbstMin,-1),AbstMin)||!Approximately(KameraSchritt(1,AbstMax,1),AbstMax))return "Abstand Grenzen";
   if(KameraSchritt(2,0,1)!=1||KameraSchritt(2,FovMax,1)!=FovMax||KameraSchritt(2,FovMin,-1)!=FovMin)return "Sichtfeld";
   return "";
 }
 void Kamera(float x,float y,float b,float abstand){
   // Pfeile hoch/runter wählen, links/rechts stufen; Zurücksetzen und Zurück nur auf Return des fokussierten Knopfs.
   // Ein wirksamer Mausklick oder Reglerzug hat Vorrang: je Bild genau eine Aktion, Tasten ruhen dann.
   bool anders=!Approximately(empfindlich,1)||!Approximately(schulterAbstand,1)||sichtZusatz!=0;
   if(u.klick&&!u.benutzt)for(int i=0;i<3;i++)if(u.Bereich(x-6,y+i*abstand-9,b+12,39)){kamWahl=i;kamZug=i;}
   if(!u.gedrueckt)kamZug=-1;
   bool maus=kamZug>=0||u.klick&&!u.benutzt&&(u.Bereich(x,y+2*abstand+67,b,40)&&anders||u.Bereich(x,y+2*abstand+121,b,42));
   if(!maus){
     if(Gedrueckt(KeyCode.UpArrow))kamWahl=(kamWahl+4)%5;
     if(Gedrueckt(KeyCode.DownArrow))kamWahl=(kamWahl+1)%5;
   }
   int schritt=maus?0:(Gedrueckt(KeyCode.RightArrow)?1:0)-(Gedrueckt(KeyCode.LeftArrow)?1:0);
   if(schritt!=0&&kamWahl<3){
     if(kamWahl==0)empfindlich=KameraSchritt(0,empfindlich,schritt);
     else if(kamWahl==1)schulterAbstand=KameraSchritt(1,schulterAbstand,schritt);
     else sichtZusatz=KameraSchritt(2,sichtZusatz,schritt);
   }
   bool bestaetigt=!maus&&(Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.KeypadEnter));
   if(kamWahl<3)u.Rahmen(x-12,y+kamWahl*abstand-14,b+24,52,Gold,.9f,2);
   else if(kamWahl==3)u.Rahmen(x-5,y+2*abstand+62,b+10,50,Gold,.95f,2);
   else u.Rahmen(x-5,y+2*abstand+116,b+10,52,Gold,.95f,2);
   float e=u.Regler("kEmpf","Kameraempfindlichkeit",x,y,b,empfindlich*100,EmpfMin*100,EmpfMax*100," %");
   empfindlich=Begrenze(RoundToInt(e)*.01f,EmpfMin,EmpfMax,1);
   float a=u.Regler("kAbst","Kameraabstand",x,y+abstand,b,schulterAbstand*100,AbstMin*100,AbstMax*100," %");
   schulterAbstand=Begrenze(RoundToInt(a)*.01f,AbstMin,AbstMax,1);
   float s=u.Regler("kFov","Sichtfeld (Abweichung vom Standard)",x,y+2*abstand,b,sichtZusatz,FovMin,FovMax,"°");
   sichtZusatz=Begrenze(RoundToInt(s),FovMin,FovMax,0);
   anders=!Approximately(empfindlich,1)||!Approximately(schulterAbstand,1)||sichtZusatz!=0;
   if(u.Knopf("Standardwerte",x,y+2*abstand+67,b,40,false,anders)||bestaetigt&&kamWahl==3&&anders){empfindlich=1;schulterAbstand=1;sichtZusatz=0;}
   if(u.Knopf("Zurück",x,y+2*abstand+121,b,42,true)||bestaetigt&&kamWahl==4)KameraZurueck();
 }
 void Bildliste(){
    bildSeite=true;formate.Clear();
    var n=Screen.currentResolution;
    var limit=Test?new Vector2Int(2560,1440):new Vector2Int(n.width,n.height);
    wahlGroesse=Anzeigeformat;
    void Dazu(Vector2Int s){
      if(s.x>=800&&s.y>=540&&s.x<=limit.x&&s.y<=limit.y&&!formate.Contains(s))formate.Add(s);
    }
    foreach(int w in new[]{960,1152,1280,1440,1600,1728,1920,2048,2304,2560,2880,3200,3440,3840}){
       if(!Screen.fullScreen)Dazu(new Vector2Int(w,w*9/16));
       if(limit.x>0)Dazu(new Vector2Int(w,RoundToInt(w*limit.y/(2f*limit.x))*2));
    }
    Dazu(limit);if(!formate.Contains(wahlGroesse))formate.Add(wahlGroesse);
    formate.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
 }
 void Bildformat(Vector2Int size,FullScreenMode mode){
    if(Test)probeGroesse=size;
    else Screen.SetResolution(size.x,size.y,mode);
 }
 void BildZurueck(){
    if(entscheidung>0){Bildformat(vorWechsel,vorModus);entscheidung=0;wahlGroesse=vorWechsel;return;}
    bildSeite=false;Einstellen();
 }
 static string Mass(Vector2Int s)=>s.x+" × "+s.y;
 void Darstellung(float x,float y,float b){
   // Same coordinates relative to the header in the title screen and in the active game.
   if(entscheidung>0){
     if(Time.realtimeSinceStartup>=entscheidung){BildZurueck();return;}
     float m=x+b*.5f;
     u.Rubrik("Auflösung bestätigen",m,y+22,Gold,1);
     u.Wort(Mass(Anzeigeformat),m,y+76,36,Elfen,4,1);
     u.Wort("Zurück in "+CeilToInt(entscheidung-Time.realtimeSinceStartup)+" Sekunden",m,y+117,15,Text,1,1);
     u.Grund(x,y+143,b,2,Linie);u.Grund(x,y+143,b*Clamp01((entscheidung-Time.realtimeSinceStartup)/15),2,Gold);
     if(u.Knopf("Beibehalten",x,y+175,b,43,true)||Gedrueckt(KeyCode.Return)){entscheidung=0;wahlGroesse=Anzeigeformat;}
     else if(u.Knopf("Rückgängig",x,y+229,b,42))BildZurueck();
     return;
   }
   void Blattern(int d){int i=Max(0,formate.IndexOf(wahlGroesse));wahlGroesse=formate[(i+d+formate.Count)%formate.Count];}
   u.Rubrik("Auflösung",x,y+16);
   u.Wort("Aktuell   "+Mass(Anzeigeformat),x+b,y+16,14,Text,0,2);
   float rechts=b>700?b*.352f:132;
   float weite=b-rechts-12;
   if(u.Knopf("‹",x,y+35,34,41,false,true,4,26))Blattern(-1);
   u.Wort(Mass(wahlGroesse),x+weite*.5f,y+54,18,Elfen,1,1);
   if(u.Knopf("›",x+weite-34,y+35,34,41,false,true,4,26))Blattern(1);
   bool anders=wahlGroesse!=Anzeigeformat;
   if(u.Knopf("Anwenden",x+weite+12,y+35,rechts,41,anders,anders)){
     vorWechsel=Anzeigeformat;vorModus=Screen.fullScreenMode;entscheidung=Time.realtimeSinceStartup+15;
     Bildformat(wahlGroesse,vorModus);return;
   }
   void Schalter(string name,int i,ref bool wert){
      float top=y+90+39*i;
      wert=u.Schalter(name,x,top,b,wert,34);
   }
   Schalter("Leuchteffekte",0,ref film.glanz);
   Schalter("Kamerabewegung bei Treffern",1,ref bildStoss);
   Schalter("Schadenszahlen",2,ref trefferZahl);
   Schalter("Wegweiser und Tipps",3,ref hinweise);
   Schalter("Anzeige nur, wenn sie gebraucht wird",4,ref nachLage);
   Schalter("Runde Karte immer zeigen",5,ref karteImmer);
   if(!bildStoss)ruckKraft=0;
   if(!trefferZahl)zahlen.Clear();
   float links=b>700?(b-16)/2:190,abstand=b>700?16:10;
   if(u.Knopf("Lesbarkeit",x,y+332,links,42))LesbarkeitOeffnen();
   if(u.Knopf("Zurück",x+links+abstand,y+332,b-links-abstand,42,true))BildZurueck();
 }
 void Erschuetterung(Fahrt.Impuls a){
   if(!bildStoss||bewegungAus)return;
   float kraft=a.art=="hurt"?.081f:a.art=="smash"&&(a.p-fahrt.p.ort).sqrMagnitude<28.09f?.061f:
               a.art=="einsturz"&&(a.p-fahrt.p.ort).sqrMagnitude<225f?.109f:
               a.art=="phase"||a.art=="seal"?.139f:0;
   if(a.art=="warp")ruckKraft=0;
   if(kraft<=0)return;
   float t=fahrt.k.zeit;
   ruckKraft=Max(ruckKraft*Exp(-15.3f*Max(0,t-ruckZeit)),kraft);ruckZeit=t;
 }
 Vector3 Kamerabewegung(){
    if(!bildStoss||bewegungAus||ruckKraft<=0||standbild||taschenBlick)return Vector3.zero;
    float t=fahrt.k.zeit;
    float kraft=ruckKraft*Exp(-15.3f*Max(0,t-ruckZeit));
    if(kraft<.00012f)return Vector3.zero;
    return new Vector3(Sin(t*124),.6f*Cos(t*83),0)*kraft;
 }
 bool zeiger;
 void Wegmarke(Fahrt.Ziel ziel){
    var f=fahrt;zeiger=false;
    var d=ziel.p-f.p.ort;
    if(f.probe||!hinweise||f.k.gefahr>0||nachLage&&(HudKampf||HudBanner)||f.route.Count>0||d.sqrMagnitude<55.6516f)return;
    float a=Fahrt.Winkel(d)-spielWinkel;
    var v=new Vector2(Sin(a),Cos(a));
    var normal=new Vector2(-v.y,v.x);
    bool leise=nachLage&&hudSicht[(int)Hudteil.Aufgabe]<.5f;float h=v.y<0&&neuBis>f.k.zeit?.177f:leise&&v.y<0&&hudSicht[(int)Hudteil.Leiste]<.02f?.4f:.259f;int ab=u.Marke;
    float len=Min(u.h*h/Max(.003f,Abs(v.y)),u.w*.265f/Max(.003f,Abs(v.x)));
    var q=new Vector2(u.w/2,u.h/2)+len*v;
    // Tafeln und Schildern weicht die Marke auf dem kürzeren Weg zur Bildmitte aus. Findet sie keinen Platz, entfällt sie.
    float b=Clamp(Max(ziel.name.Length*8.6f,u.Breite(ziel.name,15,4))+24,82,182),mx=u.w*.5f,my=u.h*.5f;bool platz=false;
    for(int n=0;n<8&&!platz;n++){
       var feld=new Rect(q.x-b*.5f-6,q.y-22,b+12,70);platz=true;
       bool Weicht(Rect r){
          if(!r.Overlaps(feld))return false;
          float dx=q.x<mx?r.xMax-feld.xMin+1:r.xMin-feld.xMax-1,dy=q.y<my?r.yMax-feld.yMin+1:r.yMin-feld.yMax-1;
          if(Abs(dx)<=Abs(dy))q.x+=dx;else q.y+=dy;return true;
       }
       foreach(var r in hudAlt)if(Weicht(r)){platz=false;break;}
       if(platz)foreach(var r in schilder)if(Weicht(r)){platz=false;break;}
    }
    if(!platz||(q.x-mx)*v.x<-60||(q.y-my)*v.y<-60&&Abs(v.y)>.35f)return;
    zeiger=true;
    u.Scheibe(q.x,q.y,16,Dunkel,.85f);u.Kreis(q.x,q.y,15,Linie,.82f,24);
    void LinieVon(Vector2 p,Vector2 z,int col,float w)=>u.Strich(p.x,p.y,z.x,z.y,col,1,w);
    for(int s=-1;s<=1;s+=2){
       var e=q-v*6+normal*(s*7);
       LinieVon(q+v*9,e,Gold,2);LinieVon(e,q-v*2,Gold,1.5f);
    }
    LinieVon(q-v*2,q+v*9,Elfen,1.7f);
    if(leise){u.Blende(ab,.75f);return;} // unterwegs zeigt nur der kleine Pfeil den Weg
    Saum(q.x-b*.5f,q.y+17,b,25,.86f);
    Beschriftung(ziel.name,q.x,q.y+29,15,Elfen,4,1,1,b-12);
 }
}
}
