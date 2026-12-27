using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Prüft das gerade gezeichnete Bild: Texte übereinander, angeschnitten, außerhalb oder zu klein, Tasten übereinander.
// Arbeitet auf derselben Liste, aus der gezeichnet wird. Im normalen Spiel ohne Kosten (merken = false).
public sealed partial class Druck {
 public bool merken;
 readonly List<Rect> tastenFelder=new List<Rect>(96);
 readonly List<Rect> tafelFelder=new List<Rect>(16);
 readonly List<float> tafelDeckung=new List<float>(16);
 readonly List<int> tafelAb=new List<int>(16);
 // Für die Probe: Bild unter einem Schlüssel vorgeben und zählen, wie oft eine Textur im Bild steht
 public void BildVorgeben(string key,Texture2D tex)=>bilder[key]=tex;
 public int BildAnzahl(Texture tex){int n=0;foreach(var k in liste)if(k.bild==tex&&tex)n++;return n;}
 void MerkeTaste(float x,float y,float a,float b){
   if(!merken)return;var r=new Rect(x,y,a,b);
   if(schnitt.HasValue){var q=schnitt.Value;if(!q.Overlaps(r))return;r=Rect.MinMaxRect(Max(r.xMin,q.xMin),Max(r.yMin,q.yMin),Min(r.xMax,q.xMax),Min(r.yMax,q.yMax));}
   tastenFelder.Add(new Rect(r.x*lupe,r.y*lupe,r.width*lupe,r.height*lupe));
 }
 void MerkeTafel(float x,float y,float a,float b,float alpha){if(merken){tafelDeckung.Add(alpha);tafelFelder.Add(new Rect(x*lupe,y*lupe,a*lupe,b*lupe));tafelAb.Add(liste.Count);}}
 // Mitte der zuletzt gezeichneten Taste, auf der genau dieser Text steht. „erste“: die zuerst gezeichnete, wenn ein Text mehrmals vorkommt
 public bool PruefOrt(string text,out Vector2 ort,bool erste=false){
   ort=default;Lupe(1);
   for(int k=liste.Count-1;k>=0;k--){
     int i=erste?liste.Count-1-k:k;if(!liste[i].schrift||liste[i].wort!=text)continue;
     var m=Textkasten(liste[i]).center;
     foreach(var r in tastenFelder)if(r.Contains(m)){ort=m;return true;}
   }
   return false;
 }
 public bool Steht(string text){foreach(var k in liste)if(k.schrift&&k.wort!=null&&k.wort.IndexOf(text,System.StringComparison.OrdinalIgnoreCase)>=0)return true;return false;}
 void MerkenLeeren(){tastenFelder.Clear();tafelFelder.Clear();tafelAb.Clear();tafelDeckung.Clear();}
 Rect Textkasten(Feld k){
   var f=fonts[k.typ];f.RequestCharactersInTexture(k.wort,k.grad);
   float l=Laenge(f,k.wort,k.grad,k.abstand),x=k.a.x*k.mass-.5f*k.ausrichtung*l;
   float y=k.a.y*k.mass+k.grad*(k.typ==4?.292f:k.typ==5?.347f:.354f),oben=0,unten=0;
   foreach(char ch in k.wort)if(f.GetCharacterInfo(ch,out var g,k.grad)){oben=Max(oben,g.maxY);unten=Min(unten,g.minY);}
   return new Rect(x/s,(y-oben)/s,l/s,(oben-unten)/s);
 }
 static float Schnitt(Rect a,Rect b)=>Max(0,Min(a.xMax,b.xMax)-Max(a.xMin,b.xMin))*Max(0,Min(a.yMax,b.yMax)-Max(a.yMin,b.yMin));
 // Fenster liegen über der Welt: Text unter einer deckenden Fläche zählt nur, wenn er halb hervorschaut.
 public List<string> Pruefe(float kleinste=12){
   Lupe(1);
   var fehler=new List<string>();var texte=new List<(Rect r,string t,int nr)>();
   void Decke(Rect q){
     for(int j=texte.Count-1;j>=0;j--){
       float teil=Schnitt(texte[j].r,q)/Max(1,texte[j].r.width*texte[j].r.height);
       if(teil<.12f)continue;
       if(teil<.9f)fehler.Add("VERDECKT „"+texte[j].t+"“ zu "+(teil*100).ToString("0")+" %");
       texte.RemoveAt(j);
     }
   }
   int tafel=0;
   for(int i=0;i<liste.Count;i++){
     while(tafel<tafelAb.Count&&tafelAb[tafel]<=i){if(tafelDeckung[tafel]>=.85f)Decke(tafelFelder[tafel]);tafel++;}
     var k=liste[i];
     if(k.schrift){
       if(k.c.a<.2f||string.IsNullOrWhiteSpace(k.wort))continue;
       var r=Textkasten(k);
       if(k.schnitt.HasValue){var q=k.schnitt.Value;float m=k.mass/s;q=new Rect(q.x*m,q.y*m,q.width*m,q.height*m);if(!q.Overlaps(r))continue;r=Rect.MinMaxRect(Max(r.xMin,q.xMin),Max(r.yMin,q.yMin),Min(r.xMax,q.xMax),Min(r.yMax,q.yMax));}
       // Schattenwurf: dasselbe Wort ein bis zwei Einheiten versetzt darunter
       if(texte.Count>0&&texte[texte.Count-1].t==k.wort&&Abs(texte[texte.Count-1].r.x-r.x)<2.5f&&Abs(texte[texte.Count-1].r.y-r.y)<2.5f)texte.RemoveAt(texte.Count-1);
       texte.Add((r,k.wort,i));
       if(k.grad/s<kleinste-.5f)fehler.Add("KLEIN "+(k.grad/s).ToString("0.0")+" „"+k.wort+"“");
       if(r.xMin<-1||r.yMin<-1||r.xMax>w+1||r.yMax>h+1)fehler.Add("AUSSERHALB „"+k.wort+"“ "+r);
       if(Klartext.HatKennung(k.wort))fehler.Add("KENNUNG „"+k.wort+"“");
       continue;
     }
     if(k.linie||k.modus!=0||k.bild||k.c.a<.85f||k.d.a<.85f||k.e.a<.85f||k.a.width<24||k.a.height<14)continue;
     {float m=k.mass/s;Decke(new Rect(k.a.x*m,k.a.y*m,k.a.width*m,k.a.height*m));}
   }
   for(int i=0;i<texte.Count;i++)for(int j=i+1;j<texte.Count;j++){
     float fl=Schnitt(texte[i].r,texte[j].r),kl=Min(texte[i].r.width*texte[i].r.height,texte[j].r.width*texte[j].r.height);
     if(fl>.06f*kl&&fl>4)fehler.Add("UEBEREINANDER „"+texte[i].t+"“ und „"+texte[j].t+"“");
   }
   // Spielanzeige: Text gehört ganz auf eine Tafel oder ganz daneben. Zwei Einheiten Abstand, damit auch bloßes Anstoßen auffällt.
   foreach(var t in texte)foreach(var q in hudFelder){
     float teil=Schnitt(t.r,new Rect(q.x-2,q.y-2,q.width+4,q.height+4))/Max(1,t.r.width*t.r.height);
     if(teil>.01f&&teil<.99f)fehler.Add("STOESST AN „"+t.t+"“ an Tafel "+q);
   }
   foreach(var t in texte){
     int nr=-1;for(int i=0;i<tafelFelder.Count;i++)if(tafelAb[i]<=t.nr&&tafelFelder[i].Contains(t.r.center))nr=i;
     if(nr<0)continue;var p=tafelFelder[nr];
     if(t.r.xMin<p.xMin-1||t.r.xMax>p.xMax+1||t.r.yMin<p.yMin-1||t.r.yMax>p.yMax+1)fehler.Add("RAGT HERAUS „"+t.t+"“");
   }
   for(int i=0;i<tastenFelder.Count;i++)for(int j=i+1;j<tastenFelder.Count;j++){
     var a=tastenFelder[i];var b=tastenFelder[j];float fl=Schnitt(a,b),kl=Min(a.width*a.height,b.width*b.height);
     if(fl>.04f*kl&&fl<.98f*kl)fehler.Add("TASTEN "+a+" und "+b);
   }
   for(int i=0;i<tastenFelder.Count;i++)if(tastenFelder[i].xMin<-1||tastenFelder[i].yMin<-1||tastenFelder[i].xMax>w+1||tastenFelder[i].yMax>h+1)fehler.Add("TASTE AUSSERHALB "+tastenFelder[i]);
   return fehler;
 }
}
}
