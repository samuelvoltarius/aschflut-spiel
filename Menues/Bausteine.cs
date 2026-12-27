using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gemeinsame Bausteine aller Fenster und Anzeigen: Tafel, Feld, Knopf, Reiter, Schalter, Listenzeile, Balken, Symbole, Rollbereich.
public sealed partial class Druck {
 public bool ruhig; // Übergänge aus (Bewegung reduzieren, Proben)
 readonly Dictionary<long,float> verlaeufe=new Dictionary<long,float>();
 // Lupe: vergrößert ganze Bereiche mitsamt Abständen. w, h, mx und my gelten danach im vergrößerten Maß,
 // rest ist die Textvergrößerung, die zusätzlich noch auf Wort wirkt. Ein Fenster bleibt so auch bei großer Schrift heil.
 public float lupe=1;
 public void Lupe(float z,float rest=1){
   z=Max(.5f,z);float f=z/lupe;s*=f;w/=f;h/=f;mx/=f;my/=f;lupe=z;textSkala=Clamp(rest,.5f,2);
 }
 // Belegte Flächen der Spielanzeige in Grundmaß; Weltschilder weichen ihnen im nächsten Bild aus.
 public readonly List<Rect> hudFelder=new List<Rect>(16);
 public void Belegt(float x,float y,float a,float b)=>hudFelder.Add(new Rect(x*lupe,y*lupe,a*lupe,b*lupe));
 // Ruhiger Übergang 0..1 je Bedienfeld
 float Uebergang(float x,float y,float a,float b,bool an,float dauer=.13f){
   long id=((long)RoundToInt(x*2)<<40)^((long)RoundToInt(y*2)<<20)^RoundToInt(a*2)^((long)RoundToInt(b)<<10);
   if(ruhig)return an?1:0;
   verlaeufe.TryGetValue(id,out float v);
   v=MoveTowards(v,an?1:0,Min(Time.unscaledDeltaTime,.05f)/dauer);
   if(v>0)verlaeufe[id]=v;else verlaeufe.Remove(id);
   if(verlaeufe.Count>600)verlaeufe.Clear();
   return v*v*(3-2*v);
 }
 void Bildfeld(Texture t,float x,float y,float a,float b,Rect q,Color oben,Color unten){
   if(a<=0||b<=0)return;
   liste.Add(new Feld{a=new Rect(x,y,a,b),c=oben,d=oben,e=unten,bild=t,quelle=q,schnitt=schnitt,mass=s});
 }
 // Neunteiliges Bild: rand = Breite der Ecken in Einheiten, anteil = Ecke im Bild (0..0,5)
 public void NeunTeil(string karte,float x,float y,float a,float b,float rand,float anteil,int rgb,float alpha,float alphaUnten=-1,int rgbUnten=-1){
   var t=Stil.Karte(karte);if(alphaUnten<0)alphaUnten=alpha;if(rgbUnten<0)rgbUnten=rgb;
   rand=Min(rand,Min(a,b)*.5f);Color o=Ton(rgb,alpha),u=Ton(rgbUnten,alphaUnten);
   for(int j=0;j<3;j++){
     float y0=j==0?0:j==1?rand:b-rand,y1=j==0?rand:j==1?b-rand:b,v0=j==0?0:j==1?anteil:1-anteil,v1=j==0?anteil:j==1?1-anteil:1;
     if(y1-y0<.01f)continue;Color c=Color.Lerp(o,u,y0/b),d=Color.Lerp(o,u,y1/b);
     for(int i=0;i<3;i++){
       float x0=i==0?0:i==1?rand:a-rand,x1=i==0?rand:i==1?a-rand:a,u0=i==0?0:i==1?anteil:1-anteil,u1=i==0?anteil:i==1?1-anteil:1;
       if(x1-x0<.01f)continue;
       Bildfeld(t,x+x0,y+y0,x1-x0,y1-y0,new Rect(u0,v0,u1-u0,v1-v0),c,d);
     }
   }
 }
 public void Korn(float x,float y,float a,float b,float alpha)=>Bildfeld(Stil.Karte("Korn"),x,y,a,b,new Rect(x/300,y/300,a/300,b/300),Ton(0xffffff,alpha),Ton(0xffffff,alpha));
 public void Schein(float x,float y,float a,float b,int rgb,float alpha)=>Bildfeld(Stil.Karte("Schein"),x-a*.5f,y-b*.5f,a,b,new Rect(0,0,1,1),Ton(rgb,alpha),Ton(rgb,alpha));
 public void Schatten(float x,float y,float a,float b,float weite=22,float alpha=.72f)=>NeunTeil("Schatten",x-weite,y-weite*.7f,a+2*weite,b+2*weite,weite*1.55f,.48f,0x000000,alpha);
 // Fenster und große Blätter: gebrochene Ecken, Eisen mit Korn, Glut am Kopf, Gezeiten am Fuß, Bronzeleiste
 public void Tafel(float x,float y,float a,float b,float alpha=.97f){
   Schutz(x,y,a,b);MerkeTafel(x,y,a,b,alpha);
   bool gross=a>300&&b>170;
   if(alpha>.5f)Schatten(x,y,a,b,gross?26:14,gross?.8f:.55f);
   NeunTeil("Flaeche",x,y,a,b,10,.3125f,0x211a1c,Deckung(alpha),Deckung(alpha),0x0d0b10);
   if(alpha>.5f){
     Korn(x+5,y+5,a-10,b-10,gross?.34f:.24f);
     Verlauf(x+6,y+5,a-12,Min(gross?150:44,b*.6f),0x9a4f24,gross?.2f:.13f,0,true);
     if(gross)Verlauf(x+6,y+b-Min(120,b*.3f)-5,a-12,Min(120,b*.3f),0x1e6468,0,.13f,true);
   }
   NeunTeil("Rahmen",x,y,a,b,10,.3125f,Stil.Bronze,.95f);
   if(gross&&alpha>.5f)Beschlag(x,y,a,b);
 }
 void Beschlag(float x,float y,float a,float b,float g=52){
   g=Min(g,Min(a,b)*.3f);var t=Stil.Karte("Ecke");Color o=Ton(0xf0c380),u=Ton(0xb98548);
   Bildfeld(t,x-2,y-2,g,g,new Rect(0,0,1,1),o,o);Bildfeld(t,x+a+2-g,y-2,g,g,new Rect(1,0,-1,1),o,o);
   Bildfeld(t,x-2,y+b+2-g,g,g,new Rect(0,1,1,-1),u,u);Bildfeld(t,x+a+2-g,y+b+2-g,g,g,new Rect(1,1,-1,-1),u,u);
 }
 // Vertieftes Feld in einer Tafel: Gruppen, Listen, Karteikarten
 public void Mulde(float x,float y,float a,float b,float alpha=.72f,int rand=Stil.Bronze,float randAlpha=.42f){
   NeunTeil("KnopfFlaeche",x,y,a,b,6,.25f,0x070608,alpha,alpha*.82f,0x120e12);
   NeunTeil("KnopfRahmen",x,y,a,b,6,.25f,rand,randAlpha);
 }
 // Dunkles Band für Schrift über der Welt; läuft seitlich aus
 public void Band(float x,float y,float b,float h,float alpha=.86f,int ton=Stil.EisenTief,bool leisten=true){
   float l=Min(64,b*.2f);
   Verlauf(x,y,l,h,ton,0,alpha);Grund(x+l,y,b-2*l,h,ton,alpha);Verlauf(x+b-l,y,l,h,ton,alpha,0);
   if(!leisten)return;
   foreach(float yy in new[]{y,y+h-1}){Verlauf(x+l*.5f,yy,b*.5f-l*.5f,1,Stil.Bronze,0,.62f*alpha);Verlauf(x+b*.5f,yy,b*.5f-l*.5f,1,Stil.Bronze,.62f*alpha,0);}
 }
 public bool Knopf(string t,float x,float y,float a,float b=39,bool markiert=false,bool aktiv=true,int typ=1,float size=15){
   bool over=Bereich(x,y,a,b)&&aktiv;float g=Uebergang(x,y,a,b,over);bool druck=over&&gedrueckt;
   Knopfkoerper(x,y,a,b,markiert,aktiv,g,druck);
   float platz=Max(1,a-14),mitte=x+a*.5f,hoehe=y+b*.5f+(druck?1:0);
   int ton=over||markiert?Elfen:Text;float deckung=aktiv?1:.5f;
   // Hohe Mehrzeilenfelder erhalten den vollen gewählten Schriftgrad.
   // Bei einem kleinen Symbolknopf zuerst die tatsächliche Höhe beachten.
   if(b>=2.45f*size*textSkala+4&&Breite(t,size,typ)>platz&&Zeilen(t,platz,RoundToInt(size),typ)==2){
    float dy=.58f*size*textSkala;
    foreach(var zeile in Umbruch(t,platz,RoundToInt(size),typ)){
      Wort(zeile,mitte,hoehe-dy,size,ton,typ,1,0,deckung,platz);
      dy=-dy;
    }
   }else Wort(t,mitte,hoehe,Min(size,Max(9,b-4)/textSkala),ton,typ,1,0,deckung,platz);
   return Taste(x,y,a,b,aktiv);
 }
 void Knopfkoerper(float x,float y,float a,float b,bool markiert,bool aktiv,float glut,bool druck){
   float ecke=Min(6,b*.22f);
   if(aktiv)NeunTeil("KnopfFlaeche",x,y+1.5f,a,b,ecke,.25f,0,.5f);
   if(markiert)NeunTeil("KnopfFlaeche",x,y,a,b,ecke,.25f,druck?0x5d3420:Stil.Kupfer,Deckung(aktiv?.98f:.6f),Deckung(aktiv?.98f:.6f),Stil.KupferTief);
   else NeunTeil("KnopfFlaeche",x,y,a,b,ecke,.25f,aktiv?druck?0x120d0e:0x2a2123:0x161216,Deckung(aktiv?.94f:.6f),Deckung(aktiv?.94f:.6f),0x100c10);
   if(aktiv&&b>20)Korn(x+4,y+3,a-8,b-6,.2f);
   if(markiert&&b>20)Verlauf(x+6,y+1.5f,a-12,b*.42f,0xffc98a,.2f,0,true);
   if(glut>0){
     Verlauf(x+4,y+b*.3f,a-8,b*.7f-2,Stil.Glut,0,.36f*glut,true);
     Schein(x+a*.5f,y+b,Min(a*.9f,260),b*1.3f,Stil.Glut,.2f*glut);
   }
   NeunTeil("KnopfRahmen",x,y,a,b,ecke,.25f,glut>.5f?0xffdca2:markiert?0xf0c07c:Stil.Bronze,aktiv?Max(markiert?.95f:.62f,glut):.3f);
 }
 // Reiterleiste; gibt den neuen Index zurück. Der gewählte Reiter trägt eine Glutlinie.
 public int Reiter(string[] namen,int wahl,float x,float y,float b,float h=Stil.ReiterH,float size=Stil.Neben,bool[] frei=null){
   float g=(b-(namen.Length-1)*4)/namen.Length;int neu=wahl;
   // Alle Reiter tragen denselben Schriftgrad
   float weit=1;foreach(var t in namen)weit=Max(weit,Breite(t,size,1));if(weit>g-8)size*=(g-9)/weit;
   Grund(x,y+h-1,b,1,Stil.Bronze,.5f);
   for(int i=0;i<namen.Length;i++){
     float xx=x+i*(g+4);bool ok=frei==null||frei[i],an=i==wahl,over=ok&&Bereich(xx,y,g,h);float v=Uebergang(xx,y,g,h,over);
     Verlauf(xx,y,g,h-1,an?Stil.Kupfer:0x2a2123,an?.12f:.28f,an?.78f:.1f,true);
     if(v>0&&!an)Verlauf(xx,y,g,h-1,Stil.Glut,0,.25f*v,true);
     if(an){Grund(xx,y+h-2.5f,g,2.5f,0xffc27a);Schein(xx+g*.5f,y+h,g,18,Stil.Glut,.3f);}
     Wort(namen[i],xx+g*.5f,y+h*.5f-1,size,an||over?Elfen:Text,1,1,0,ok?1:.45f,g-8);
     if(Taste(xx,y,g,h,ok))neu=i;
   }
   return neu;
 }
 // Listenzeile mit Auswahl; Text setzt der Aufrufer
 public bool Zeile(float x,float y,float b,float h,bool wahl,bool aktiv=true,int rand=Gold){
   bool over=aktiv&&Bereich(x,y,b,h);float v=Uebergang(x,y,b,h,over);
   NeunTeil("KnopfFlaeche",x,y,b,h,5,.25f,wahl?0x4b2d1c:0x171216,.88f,.88f,wahl?0x25170f:0x0e0b0f);
   if(v>0&&!wahl)Verlauf(x+3,y+2,b-6,h-4,Stil.Glut,.18f*v,.03f*v);
   NeunTeil("KnopfRahmen",x,y,b,h,5,.25f,wahl?0xf0c07c:rand==Gold?Stil.Bronze:rand,wahl?.95f:.34f+.4f*v);
   if(wahl)Grund(x+1.5f,y+6,3,h-12,0xffc27a);
   return Taste(x,y,b,h,aktiv);
 }
 public bool Schalter(string name,float x,float y,float b,bool an,float h=38,string hinweis=null){
   bool over=Bereich(x,y,b,h);float v=Uebergang(x,y,b,h,over);
   if(v>0)Verlauf(x-6,y,b+12,h,Stil.Glut,.1f*v,.02f*v);
   Wort(name,x,y+h*.5f,Stil.Name-1,over?Elfen:Text,1,0,0,1,b-116);
   float kx=x+b-58,ky=y+h*.5f-11;
   Wort(an?"An":"Aus",kx-10,y+h*.5f,Stil.Neben,an?Gold:Grau,1,2);
   NeunTeil("KnopfFlaeche",kx,ky,58,22,5,.25f,an?Stil.Kupfer:0x100c10,.96f,.96f,an?Stil.KupferTief:0x1c1618);
   NeunTeil("KnopfRahmen",kx,ky,58,22,5,.25f,an?0xf0c07c:Stil.Bronze,an||over?.95f:.6f);
   Raute(an?kx+45:kx+13,ky+11,9,an?Elfen:Grau,1,true);
   return Taste(x-6,y,b+12,h)?!an:an;
 }
 public void Balken(float x,float y,float b,float h,float anteil,int farbe,float alpha=1){
   Grund(x-1,y-1,b+2,h+2,0x050406,.85f*alpha);
   float f=b*Clamp01(anteil);
   if(f>.5f){Verlauf(x,y,f,h,farbe,.62f*alpha,alpha);if(h>=4)Verlauf(x,y,f,h*.45f,0xffffff,.28f*alpha,.05f*alpha,true);}
   Rahmen(x-1,y-1,b+2,h+2,Stil.Bronze,.6f*alpha);
 }
 public IEnumerable<string> Umgebrochen(string t,float width,int size,int typ=0)=>Umbruch(t,width,size,typ);
 public void Trenner(float x,float y,float b,float alpha=.8f){
   Raute(x+4,y,4,Gold,alpha,true);Verlauf(x+12,y-.5f,b-12,1,Stil.Bronze,alpha,.08f);
 }
 // Taste als kleine Kappe; gibt die Breite zurück
 public float Kappe(string taste,float x,float y,float size=Stil.Hinweis,bool mittig=false){
   float b=Max(size*textSkala+11,Breite(taste,size,1)+13),h=size*textSkala+9;if(mittig)x-=b*.5f;
   NeunTeil("KnopfFlaeche",x,y-h*.5f+1.5f,b,h,4,.25f,0,.7f);
   NeunTeil("KnopfFlaeche",x,y-h*.5f,b,h,4,.25f,0x3a2e2e,.98f,.98f,0x1a1417);
   NeunTeil("KnopfRahmen",x,y-h*.5f,b,h,4,.25f,Stil.Bronze,.85f);
   Wort(taste,x+b*.5f,y,size,Elfen,1,1);return b;
 }
 public float Regler(string key,string name,float x,float y,float width,float value,float min,float max,string einheit="",int stellen=0){
   string zahl=value.ToString("F"+stellen)+einheit;
   float rechts=Breite(zahl,14,1),platz=Max(1,width-rechts-12);
   Wort(name,x,y,14,Text,0,0,0,1,platz);Wort(zahl,x+width,y,14,Gold,1,2,0,1,width);
   bool over=Bereich(x-6,y-9,width+12,39);
   fokusRegler=true;if(Taste(x-6,y-9,width+12,39))aktiv=key;
   if(fokusAn&&over&&fokusSchritt!=0){float stufe=(max-min)/20;value=Clamp(Round(value/stufe+fokusSchritt)*stufe,min,max);fokusSchritt=0;}
   if(gedrueckt&&aktiv==key){value=Lerp(min,max,(mx-x)/width);blockiert=true;}
   float q=InverseLerp(min,max,value),v=Uebergang(x,y,width,39,over||gedrueckt&&aktiv==key);
   Grund(x,y+17,width,5,0x050406,.9f);Rahmen(x-1,y+16,width+2,7,Stil.Bronze,.5f);
   Verlauf(x,y+17,width*q,5,Stil.Glut,.45f,.95f);
   Schein(x+width*q,y+19.5f,34,34,Stil.Glut,.25f+.35f*v);
   Raute(x+width*q,y+19.5f,12+2*v,0x120d0e,1,true);Raute(x+width*q,y+19.5f,8.5f+2*v,over?Elfen:Gold,1,true);
   return value;
 }
 // Rollbereich: alles bis RollEnde wird auf das Feld zugeschnitten. Rückgabe = Versatz für die Inhalte.
 Rect? schnitt;float rollX,rollY,rollB,rollH;string rollName;
 readonly Dictionary<string,Vector2> rollen=new Dictionary<string,Vector2>(); // x = Stand, y = Inhaltshöhe
 public float Rolle(string name,float x,float y,float b,float h){
   rollen.TryGetValue(name,out var z);float weit=Max(0,z.y-h);
   if(Bereich(x,y,b,h)&&rad!=0){z.x-=rad*46;}
   z.x=Clamp(z.x,0,weit);rollen[name]=z;
   rollX=x;rollY=y;rollB=b;rollH=h;rollName=name;schnitt=new Rect(x,y,b,h);
   return y-z.x;
 }
 public void RollEnde(float ende){
   schnitt=null;var z=rollen[rollName];z.y=ende-(rollY-z.x);float weit=z.y-rollH;
   if(weit>1){
     float bx=rollX+rollB+4,gr=Max(28,rollH*rollH/z.y),lauf=rollH-gr;
     bool over=Bereich(bx-6,rollY,18,rollH);if(over)blockiert=true;
     if(over&&klick&&!benutzt){aktiv="rolle:"+rollName;benutzt=true;}
     if(gedrueckt&&aktiv=="rolle:"+rollName)z.x=Clamp01((my-rollY-gr*.5f)/lauf)*weit;
     z.x=Clamp(z.x,0,weit);
     Grund(bx,rollY,5,rollH,0x050406,.7f);Verlauf(bx,rollY+lauf*z.x/weit,5,gr,over?Gold:Stil.Bronze,.95f,.7f);
     if(z.x<weit-1)Verlauf(rollX,rollY+rollH-26,rollB,26,Stil.EisenTief,0,.8f,true);
     if(z.x>1)Verlauf(rollX,rollY,rollB,18,Stil.EisenTief,.8f,0,true);
   }else z.x=0;
   rollen[rollName]=z;
 }
 public void RolleZurueck(string name)=>rollen.Remove(name);
 public void RolleAnsEnde(string name)=>rollen[name]=new Vector2(1e6f,1e6f);
 public void RolleSchieben(string name,float weg){if(weg!=0&&rollen.TryGetValue(name,out var z)){z.x+=weg;rollen[name]=z;}}
 // Liniensymbole, r = halbe Kantenlänge
 public void Symbol(string art,float x,float y,float r,int farbe=Gold,float alpha=1){
   float d=Max(1.3f,r*.15f);
   void L(float a,float b,float c,float e)=>Strich(x+a*r,y+b*r,x+c*r,y+e*r,farbe,alpha,d);
   void Zug(params float[] p){for(int i=0;i+3<p.Length;i+=2)L(p[i],p[i+1],p[i+2],p[i+3]);}
   void K(float a,float b,float g,int n=18)=>Kreis(x+a*r,y+b*r,g*r,farbe,alpha,n,1,d);
   switch(art){
     case "karte":Zug(-.9f,-.6f,-.3f,-.8f,.3f,-.6f,.9f,-.8f,.9f,.6f,.3f,.8f,-.3f,.6f,-.9f,.8f,-.9f,-.6f);L(-.3f,-.8f,-.3f,.6f);L(.3f,-.6f,.3f,.8f);break;
     case "sack":Zug(-.45f,-.35f,-.85f,.35f,-.6f,.85f,.6f,.85f,.85f,.35f,.45f,-.35f,-.45f,-.35f);Zug(-.4f,-.35f,-.55f,-.85f,0,-.65f,.55f,-.85f,.4f,-.35f);break;
     case "runen":Zug(0,-.95f,.75f,0,0,.95f,-.75f,0,0,-.95f);L(0,-.45f,0,.5f);L(0,-.1f,.3f,-.35f);L(0,.2f,-.3f,-.05f);break;
     case "buch":Zug(0,-.55f,-.9f,-.75f,-.9f,.6f,0,.8f,.9f,.6f,.9f,-.75f,0,-.55f);L(0,-.55f,0,.8f);break;
     case "pause":Zug(-.5f,-.7f,-.5f,.7f);Zug(.5f,-.7f,.5f,.7f);break;
     case "muenze":K(0,0,.85f);K(0,0,.55f);L(0,-.3f,0,.3f);break;
     case "splitter":Zug(0,-.95f,.5f,-.1f,.2f,.9f,-.35f,.7f,-.5f,-.15f,0,-.95f);L(0,-.95f,-.05f,.25f);L(-.05f,.25f,.2f,.9f);L(-.05f,.25f,-.5f,-.15f);break;
     case "lager":Zug(-.85f,-.3f,-.6f,-.75f,.6f,-.75f,.85f,-.3f,.85f,.7f,-.85f,.7f,-.85f,-.3f);L(-.85f,-.1f,.85f,-.1f);Zug(-.15f,-.1f,-.15f,.2f,.15f,.2f,.15f,-.1f);break;
     case "trank":Zug(-.25f,-.9f,-.25f,-.35f,-.7f,.3f,-.45f,.85f,.45f,.85f,.7f,.3f,.25f,-.35f,.25f,-.9f);L(-.4f,-.9f,.4f,-.9f);L(-.6f,.3f,.6f,.3f);break;
     case "schloss":Zug(-.6f,-.1f,.6f,-.1f,.6f,.8f,-.6f,.8f,-.6f,-.1f);Zug(-.38f,-.1f,-.38f,-.6f,-.15f,-.85f,.15f,-.85f,.38f,-.6f,.38f,-.1f);break;
     case "haken":Zug(-.7f,.05f,-.2f,.6f,.75f,-.6f);break;
     case "kreuz":L(-.6f,-.6f,.6f,.6f);L(.6f,-.6f,-.6f,.6f);break;
     case "hoch":Zug(-.6f,.2f,0,-.5f,.6f,.2f);L(0,-.5f,0,.7f);break;
     case "runter":Zug(-.6f,-.2f,0,.5f,.6f,-.2f);L(0,.5f,0,-.7f);break;
     case "ziel":K(0,0,.6f);L(0,-.95f,0,-.35f);L(0,.35f,0,.95f);L(-.95f,0,-.35f,0);L(.35f,0,.95f,0);break;
     case "warnung":Zug(0,-.85f,.9f,.75f,-.9f,.75f,0,-.85f);L(0,-.25f,0,.25f);L(0,.45f,0,.55f);break;
     case "person":K(0,-.45f,.36f);Zug(-.75f,.85f,-.55f,.2f,0,.05f,.55f,.2f,.75f,.85f);break;
     case "brief":Zug(-.9f,-.6f,.9f,-.6f,.9f,.65f,-.9f,.65f,-.9f,-.6f);Zug(-.9f,-.6f,0,.15f,.9f,-.6f);break;
     case "amboss":Zug(-.95f,-.5f,.8f,-.5f,.6f,-.1f,.2f,0,.2f,.4f,.55f,.75f,-.55f,.75f,-.2f,.4f,-.2f,0,-.6f,-.15f,-.95f,-.5f);break;
     case "zahnrad":K(0,0,.55f);K(0,0,.2f,10);for(int i=0;i<8;i++){float a=i*PI/4;L(Cos(a)*.55f,Sin(a)*.55f,Cos(a)*.92f,Sin(a)*.92f);}break;
     default:Raute(x,y,r*.7f,farbe,alpha);break;
   }
 }
}
}
