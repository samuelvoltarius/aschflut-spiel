using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Maße, Schriftstufen, Farben und selbst errechnete Oberflächen des Aschflut-Stils. Beschreibung: Doku/Oberflaeche.md.
// Alle Maße in Einheiten der 900er-Höhe; Druck rechnet sie in Bildpunkte um.
public static class Stil {
 // Raster
 public const float Eng=4,Klein=8,Mittel=16,Gross=24,Rand=32;
 public const float Zeile=34,KnopfH=40,KnopfGross=48,ReiterH=38,Kopf=105;
 // Schriftstufen; kleiner als Hinweis wird nichts gesetzt
 public const float Titel=32,Abschnitt=21,Name=17,Fliess=15,Neben=14,Hinweis=13;
 // Farben: Esse (warm) und Gezeiten (kühl) auf dunklem Eisen
 public const int Eisen=0x1b1518,EisenTief=0x0d0a0d,EisenHell=0x2b2122,Kupfer=0x94552d,KupferTief=0x45261a,Bronze=0xb2814c,Glut=0xff9145,Gezeit=0x4fb8b8;
 public const int Gut=0x8fe0b4,Schlecht=0xf28c76,Warnung=0xffc061;
 static readonly Dictionary<string,Texture2D> karten=new Dictionary<string,Texture2D>();
 public static Texture2D Karte(string name){
   if(karten.TryGetValue(name,out var t)&&t)return t;
   switch(name){
     case "Flaeche":t=Male(name,128,(x,y)=>Weiss(Deckt(Fase(x,y,32,8),4)));break;
     case "Rahmen":t=Male(name,128,(x,y)=>Leiste(x,y,32,8,1.7f,4.6f));break;
     case "KnopfFlaeche":t=Male(name,96,(x,y)=>Weiss(Deckt(Fase(x,y,24,5),4)));break;
     case "KnopfRahmen":t=Male(name,96,(x,y)=>Leiste(x,y,24,5,1.25f,0));break;
     case "Schatten":t=Male(name,96,(x,y)=>{float d=Fase(x,y,24,8)+11;return Weiss(Pow(Clamp01(1-d/11),2.2f));});break;
     case "Scheibe":t=Male(name,256,(x,y)=>Weiss(Clamp01((31.5f-new Vector2(x-32,y-32).magnitude)*4+.5f)));break;
     case "Schein":t=Male(name,128,(x,y)=>Weiss(Pow(Clamp01(1-new Vector2(x-16,y-16).magnitude/16),2)));break;
     case "Ecke":t=Male(name,256,Ecke);break;
     case "Korn":t=Korn();break;
     default:throw new System.ArgumentException("Stilkarte "+name);
   }
   karten[name]=t;return t;
 }
 static Color Weiss(float a)=>new Color(1,1,1,Clamp01(a));
 static float Deckt(float d,float jeEinheit)=>Clamp01(.5f-d*jeEinheit);
 // Abstand zu einem Quadrat 0..g mit gebrochenen Ecken; innen negativ
 static float Fase(float x,float y,float g,float ecke){
   float px=Abs(x-g/2)-g/2,py=Abs(y-g/2)-g/2;
   return Max(Max(px,py),(px+py+ecke)*.70711f);
 }
 // Geschmiedete Leiste: oben und links hell, unten dunkel, dahinter eine feine zweite Linie
 static Color Leiste(float x,float y,float g,float ecke,float dick,float zweite){
   float d=-Fase(x,y,g,ecke),l=Clamp01(.5f+(d)*4)*Clamp01(.5f+(dick-d)*4);
   float licht=Lerp(1f,.52f,Clamp01((x+y)/(2*g)*1.25f-.1f)),kante=.8f+.2f*Clamp01(1-Abs(d-dick*.35f)*2);
   float a=l,h=licht*kante;
   if(zweite>0){float z=Clamp01(1.1f-Abs(d-zweite)*3)*.42f;if(z>a){a=z;h=licht*.9f;}}
   return new Color(h,h,h,a);
 }
 // Eckbeschlag: zwei auslaufende Arme, Niet und eine eingerollte Welle. Für die anderen Ecken gespiegelt.
 static Color Ecke(float x,float y){
   float a=0,h=1;
   void Strich(float d,float dick,float kraft,float ton){float v=Clamp01((dick*.5f-d)*4+.5f)*kraft;if(v>a){a=v;h=ton;}}
   Strich(Abs(y-2.2f),Lerp(4.2f,.4f,x/60),x>6&&x<60?1-Pow(x/60,3):0,Lerp(1,.75f,y/5));
   Strich(Abs(x-2.2f),Lerp(4.2f,.4f,y/60),y>6&&y<60?1-Pow(y/60,3):0,Lerp(1,.75f,x/5));
   Strich(Abs(x+y-10.4f)*.7071f,3.4f,x<10.5f&&y<10.5f?1:0,.92f);
   float niet=(Abs(x-12.5f)+Abs(y-12.5f));Strich(Max(0,niet-3.4f),.6f,1,niet<1.6f?1:.72f);
   // Welle entlang beider Arme, flach auslaufend
   for(int s=0;s<2;s++){float u=s==0?x:y,v=s==0?y:x;if(u>17&&u<50){float k=1-(u-17)/33;Strich(Abs(v-7.4f-2.1f*k*Sin((u-17)*.62f)),1.05f,k*.85f,.86f);}}
   return new Color(h,h,h,Clamp01(a));
 }
 static float Rausch(int x,int y,int n,int saat){
   x=((x%n)+n)%n;y=((y%n)+n)%n;uint v=(uint)(x*374761393+y*668265263+saat*362437);
   v=(v^(v>>13))*1274126177u;return ((v^(v>>16))&0xffff)/65535f;
 }
 static float Weich(float x,float y,int n,int saat){
   int a=FloorToInt(x),b=FloorToInt(y);float u=x-a,v=y-b;u=u*u*(3-2*u);v=v*v*(3-2*v);
   return Lerp(Lerp(Rausch(a,b,n,saat),Rausch(a+1,b,n,saat),u),Lerp(Rausch(a,b+1,n,saat),Rausch(a+1,b+1,n,saat),u),v);
 }
 // Kachelbares, gehämmertes Eisen: Licht von oben links auf einem weichen Höhenfeld; Schwarz und Weiß mit wenig Deckung
 static Texture2D Korn(){
   const int g=256;var hoehe=new float[g*g];var p=new Color32[g*g];
   for(int y=0;y<g;y++)for(int x=0;x<g;x++){
     float n=0,k=1;for(int o=0;o<4;o++){int z=10<<o;n+=k*Weich(x*z/(float)g,y*z/(float)g,z,o+3);k*=.46f;}
     hoehe[y*g+x]=n;
   }
   for(int y=0;y<g;y++)for(int x=0;x<g;x++){
     float licht=(hoehe[y*g+(x+2)%g]-hoehe[y*g+(x+g-2)%g]-hoehe[(y+2)%g*g+x]+hoehe[(y+g-2)%g*g+x])*.62f+(Rausch(x,y,g,41)-.5f)*.12f;
     byte h=(byte)(licht>0?255:0);p[y*g+x]=new Color32(h,h,h,(byte)(Clamp01(Abs(licht)*(licht>0?.55f:1))*110));
   }
   var t=new Texture2D(g,g,TextureFormat.RGBA32,true){name="Korn",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,hideFlags=HideFlags.HideAndDontSave};
   t.SetPixels32(p);t.Apply(true,true);return t;
 }
 // Vier Bildpunkte je Einheit; y zählt von oben wie in Druck
 static Texture2D Male(string name,int g,System.Func<float,float,Color> f){
   var p=new Color32[g*g];
   for(int y=0;y<g;y++)for(int x=0;x<g;x++)p[(g-1-y)*g+x]=f((x+.5f)/4,(y+.5f)/4);
   var t=new Texture2D(g,g,TextureFormat.RGBA32,true){name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,hideFlags=HideFlags.HideAndDontSave};
   t.SetPixels32(p);t.Apply(true,true);return t;
 }
}
}
