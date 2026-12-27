using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Fahrt {
 public const int HausAnzahl=3;
 public const int Freischuss=-1;
 public static readonly Vector2[] HausOrt={
   new Vector2(13.71f,58.774f),new Vector2(-10.2f,62.49f),new Vector2(9.811f,63.31f)};
 public static readonly Vector2 HausHalbe=new Vector2(3.27f,2.6f);
 public static readonly float[] HausGrad={104.76f,-143.01f,149.89f};
 const float HausWucht=2.4f;
 // Kartenkoordinaten sind (x,-z): Die Weltachsen des Hauses (cos,-sin)/(sin,cos) werden hier mit z-Spiegelung abgebildet.
 public static Vector2 HausRechts(int i){
   float a=HausGrad[i]*Deg2Rad;return new Vector2(Cos(a),Sin(a));
 }
 public static Vector2 HausVorn(int i){
   float a=HausGrad[i]*Deg2Rad;return new Vector2(Sin(a),-Cos(a));
 }
 static Vector2 HausLokal(int i,Vector2 q){
   var d=q-HausOrt[i];
   return new Vector2(Vector2.Dot(d,HausRechts(i)),Vector2.Dot(d,HausVorn(i)));
 }
 static bool HausKante(float p,float d,float min,float max,ref float t0,ref float t1){
   if(Abs(d)<.000001f)return p>=min&&p<=max;
   float u=(min-p)/d,v=(max-p)/d;
   if(u>v){float z=u;u=v;v=z;}
   t0=Max(t0,u);t1=Min(t1,v);return t0<=t1;
 }
 static bool HausSchnitt(int i,Vector2 a,Vector2 b,out float t,out Vector2 kontakt){
   var pa=HausLokal(i,a);var pb=HausLokal(i,b);
   float t0=0,t1=1;
   if(!HausKante(pa.x,pb.x-pa.x,-HausHalbe.x,HausHalbe.x,ref t0,ref t1)||
      !HausKante(pa.y,pb.y-pa.y,-HausHalbe.y,HausHalbe.y,ref t0,ref t1)){t=1;kontakt=b;return false;}
   t=Clamp01(t0);kontakt=Vector2.Lerp(a,b,t);return true;
 }
 static Vector2 HausPunkt(int i,Vector2 q,out float d){
   var l=HausLokal(i,q);
   var p=HausOrt[i]+HausRechts(i)*Clamp(l.x,-HausHalbe.x,HausHalbe.x)+
          HausVorn(i)*Clamp(l.y,-HausHalbe.y,HausHalbe.y);
   d=Vector2.Distance(q,p);return p;
 }
 float[] Hausfeld(){
   var h=k.hausschaeden;
   if(h==null||h.Length<HausAnzahl){
     var n=new float[HausAnzahl];
     if(h!=null)Array.Copy(h,n,Min(h.Length,HausAnzahl));
     k.hausschaeden=n;h=n;
   }
   // Beschädigte oder von Hand geänderte Sicherungen dürfen weder NaN noch negative Last liefern.
   for(int i=0;i<HausAnzahl;i++)h[i]=float.IsNaN(h[i])||h[i]<0?0:Min(1,h[i]);
   return h;
 }
 public float Hauslast(int i){
   if(k==null||i<0||i>=HausAnzahl)return 0;
   return g.Bruch?Baulast(Hausbauten[i]):Clamp01(Hausfeld()[i]);
 }
 public static bool HausTrifft(int i,Vector2 a,Vector2 b,out float t,out Vector2 kontakt){
   if(i<0||i>=HausAnzahl){t=1;kontakt=b;return false;}
   return HausSchnitt(i,a,b,out t,out kontakt);
 }
 public float Hausanteil(Vector2 a,Vector2 b){
   float best=2;
   for(int i=0;i<HausAnzahl;i++){
     float t;Vector2 q;
     if(HausSchnitt(i,a,b,out t,out q)&&t<best)best=t;
   }
   return best;
 }
 // ziel: 0 Wand an der Einschlagseite, 1 Dach, 2 umstürzender Baum (Dach und Traufwand).
 public bool Hausstoss(Vector2 a,Vector2 b,float kraft,bool glut,int ziel=0){
   if(g==null||k==null||!g.Bruch)return false;
   int treffer=-1;float best=2;Vector2 punkt=b;
   for(int i=0;i<HausAnzahl;i++){
     float t;Vector2 q;
     if(!HausSchnitt(i,a,b,out t,out q)||t>=best)continue;
     best=t;treffer=i;punkt=q;
   }
   if(treffer<0)return false;
   float wucht=Clamp01(Abs(kraft)/HausWucht);
   if(wucht<=.002f)return false;
   if(Hauslast(treffer)<1){
     BauteilSchaden(treffer,punkt,a,wucht*(ziel==2?.75f:glut?.26f:.18f),ziel);
     Anstoss("bruch",punkt,glut?0xff8a3d:0xd8c9a6,treffer,r:.62f+wucht*.44f,hoehe:2.2f);
     if(Hauslast(treffer)>=1)Anstoss("einsturz",punkt,0x9a7c58,treffer,r:3.9f);
     geaendert=true;
   }
   return true;
 }
 void Hausrad(Vector2 q,float r,float kraft,bool glut){
   if(g==null||k==null||!g.Bruch||r<=0)return;
   for(int i=0;i<HausAnzahl;i++){
     float d;var p=HausPunkt(i,q,out d);
     if(d>r)continue;
     // Der nächste Randpunkt liegt exakt auf der Kante: ein Stück nach innen verlängern, sonst verfehlt ihn die Rundung.
     var innen=HausOrt[i]-p;
     if(innen.sqrMagnitude>.0001f)p+=innen.normalized*.08f;
     Hausstoss(q,p,kraft*Clamp01(1-d/Max(r,.01f)),glut);
   }
 }
}
}
