using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Gemeinsames Aussehen für das Nachschmieden allein (Hebefenster.cs) und in der gemeinsamen Welt (Netzschmiede.cs).
// Nur Anzeige: Stufen, Kosten und Gründe rechnet der Aufrufer oder der Server.
public partial class Ablauf {
 static readonly string[] SchmiedeStoffe={Fahrt.Schmiedestaub,Fahrt.Flutstahl,Fahrt.Glockenkern};
 const float SchmiedeKopfH=154,SchmiedeStoffH=100;
 // Stück mit jetziger und nächster Stufe, darunter die Leiste bis zur höchsten Stufe. danach 0: nicht bekannt
 void SchmiedeKopf(Fund bild,string name,string art,int stufe,int grenze,int wert,int danach,bool geht,float x,float y,float b){
   int farbe=fahrt.w.Farbe(bild.rank);
   u.Mulde(x,y,b,SchmiedeKopfH);u.Schein(x+66,y+62,210,190,geht?Stil.Glut:farbe,geht?.3f:.16f);
   u.Grund(x+14,y+12,100,100,0x0e0b10);Fundbild(bild,x+14,y+12,100);u.Rahmen(x+14,y+12,100,100,farbe,.9f,1.5f);
   float tx=x+130,rx=x+b-16,zahl=geht?168:84,platz=b-146-zahl;
   u.Wort(name,tx,y+30,21,farbe,4,0,0,1,platz);u.Wort(art,tx,y+58,14,Text,0,0,0,1,platz);
   u.Wort("Gegenstandsstufe "+wert,tx,y+88,15,Elfen,1,0,0,1,240);
   if(danach>wert)u.Wort("+"+(danach-wert),tx+Min(240,u.Breite("Gegenstandsstufe "+wert,15,1))+12,y+88,15,Wasser,1);
   u.Wort("Stufe",rx,y+24,14,Gold,1,2);
   if(geht){
     u.Wort(""+(stufe+1),rx,y+58,32,Wasser,4,2);u.Wort(""+stufe,rx-104,y+58,26,Text,4,2);
     float px=rx-88,py=y+59;u.Strich(px,py,px+26,py,Gold,.9f,2);u.Strich(px+18,py-7,px+26,py,Gold,.9f,2);u.Strich(px+18,py+7,px+26,py,Gold,.9f,2);
   }else u.Wort(""+stufe,rx,y+58,32,Elfen,4,2);
   // Stufenleiste: Kupfer bis zur Weltstufe, danach Flutstahl; gesperrte Stufen bleiben dunkel
   const int n=Spirale.HoechstStufe,w=Spirale.WeltStufe;float lx=x+14,lb=b-28,luecke=3,spalt=9,g=(lb-(n-1)*luecke-spalt)/n;
   for(int i=1;i<=n;i++){
     float sx=lx+(i-1)*(g+luecke)+(i>w?spalt:0),sy=y+128;bool hoch=i>w,naechste=geht&&i==stufe+1;
     u.Grund(sx,sy,g,10,i<=grenze?0x2a2123:0x100d10,.95f);
     if(i<=stufe)u.Verlauf(sx,sy,g,10,hoch?Wasser:Stil.Glut,.95f,.55f,true);
     else if(naechste){u.Schein(sx+g*.5f,sy+5,48,40,Wasser,.5f);u.Rahmen(sx,sy,g,10,Wasser,1,1.5f);}
     else u.Rahmen(sx,sy,g,10,hoch?Wasser:Stil.Bronze,i<=grenze?.45f:.18f);
   }
 }
 // Drei Karten nebeneinander: Vorrat und Bedarf
 void SchmiedeKarten(int[] hat,int[] bedarf,string[] woher,float x,float y,float b){
   float k=(b-16)/3;
   for(int i=0;i<3;i++){
     float kx=x+i*(k+8);bool braucht=bedarf[i]>0,genug=hat[i]>=bedarf[i];int ton=!braucht?Grau:genug?Wasser:Stil.Schlecht;float da=braucht?1:.6f;
     u.Mulde(kx,y,k,SchmiedeStoffH,.7f,braucht?ton:Stil.Bronze,braucht?.6f:.3f);
     Warenbild(SchmiedeStoffe[i],kx+10,y+9,42,da);
     string text=braucht?hat[i]+" / "+bedarf[i]:""+hat[i];
     u.Wort(text,kx+k-12,y+30,20,braucht?ton:Text,1,2,0,1,k-(braucht?92:70));
     if(braucht)u.Symbol(genug?"haken":"kreuz",kx+66,y+30,6,ton);
     u.Wort(SchmiedeStoffe[i],kx+12,y+66,14,braucht?Elfen:Text,1,0,0,1,k-24);
     u.Wort(woher[i],kx+12,y+86,13,Text,0,0,0,1,k-24);
   }
 }
 static string SchmiedeFehlt(int[] hat,int[] bedarf){
   for(int i=0;i<3;i++)if(hat[i]<bedarf[i]){int n=bedarf[i]-hat[i];return (n==1?"Es fehlt ":"Es fehlen ")+n+" "+SchmiedeStoffe[i]+".";}
   return null;
 }
 // Gezeichnete Werkstoffe, solange kein eigenes Bild unter Gegenstaende/ware_… liegt
 bool Schmiedezeichen(string kennung,float x,float y,float g,float alpha){
   int art=kennung=="ware_schmiedestaub"?0:kennung=="ware_flutstahl"?1:kennung=="ware_glockenkern"?2:-1;if(art<0)return false;
   u.Grund(x,y,g,g,0x0e0b10,.9f*alpha);
   u.Schein(x+g*.5f,y+g*.62f,g*1.15f,g,art==1?Wasser:Stil.Glut,.42f*alpha);
   // Gefüllte Umrisse aus schmalen Streifen: Mitte, Breite oben und unten, von oben nach unten
   void Form(float mx,float oben,float unten,System.Func<float,float> halb,int hell,int dunkel){
     const int n=14;float h=(unten-oben)*g/n;
     for(int i=0;i<n;i++){float t=(i+.5f)/n,w=halb(t)*g,yy=y+oben*g+i*h;int ton=t<.5f?hell:dunkel;
       u.Verlauf(x+mx*g-w,yy,w,h+.4f,dunkel,alpha,alpha);u.Verlauf(x+mx*g-w*.55f,yy,w*.55f,h+.4f,ton,.2f*alpha,.95f*alpha);u.Verlauf(x+mx*g,yy,w,h+.4f,hell,.95f*alpha,.35f*alpha);u.Verlauf(x+mx*g,yy,w,h+.4f,dunkel,.1f*alpha,.9f*alpha);}
   }
   if(art==0){
     Form(.5f,.5f,.84f,t=>.05f+.33f*Mathf.Sqrt(t),0xe0a066,0x6b3a20);
     float[] p={.5f,.44f,.36f,.56f,.63f,.55f,.27f,.7f,.47f,.64f,.7f,.72f,.4f,.77f,.58f,.78f,.38f,.3f,.61f,.26f,.52f,.16f};
     for(int i=0;i<p.Length;i+=2)u.Raute(x+p[i]*g,y+p[i+1]*g,g*(i>=16?.028f:.042f),i%4==0?0xffe0a8:0xffb066,alpha,true);
   }else if(art==1){
     Form(.33f,.55f,.8f,t=>.12f+.08f*t,0x9fc4cc,0x2b4a54);Form(.68f,.55f,.8f,t=>.12f+.08f*t,0x9fc4cc,0x2b4a54);Form(.505f,.27f,.52f,t=>.12f+.08f*t,0xd4f2f2,0x3c6a74);
     u.Strich(x+.39f*g,y+.28f*g,x+.62f*g,y+.28f*g,0xffffff,.8f*alpha,Max(1,g*.025f));
   }else{
     Form(.5f,.2f,.76f,t=>t<.25f?.1f+.3f*t:t<.8f?.175f+.09f*(t-.25f):.225f+.5f*(t-.8f),0xffd48a,0x7a4418);
     u.Kreis(x+.5f*g,y+.16f*g,.055f*g,0xe0a860,alpha,14,1,Max(1,g*.03f));u.Scheibe(x+.5f*g,y+.81f*g,.055f*g,0xffe6b0,alpha);
     u.Grund(x+.28f*g,y+.655f*g,.44f*g,Max(1,g*.022f),0xffe6b0,.55f*alpha);
   }
   u.Rahmen(x,y,g,g,Stil.Bronze,.7f*alpha);return true;
 }
}
}
