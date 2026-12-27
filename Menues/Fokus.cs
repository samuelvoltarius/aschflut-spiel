using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Fokus für Tastatur und Controller: jede Taste, jede Listenzeile und jeder Regler eines Fensters wird beim Zeichnen gemerkt.
// Pfeile oder Stick wandern zum nächsten Feld, Eingabe oder A klickt es. Der Zeiger steht dabei auf dem Feld,
// deshalb gelten Hervorhebung und Klick genau wie mit der Maus. Maße hier immer im Grundmaß (Lupe 1).
public sealed partial class Druck {
 struct Fokusfeld {public Rect r;public bool regler;public string rolle;public Rect sicht;public float lupe;}
 List<Fokusfeld> fokusFelder=new List<Fokusfeld>(64),fokusAlt=new List<Fokusfeld>(64);
 public bool fokusAn;public int fokusSchritt;
 Rect fokus;bool fokusRegler;
 void FokusAnfang(){var t=fokusAlt;fokusAlt=fokusFelder;fokusFelder=t;fokusFelder.Clear();fokusSchritt=0;fokusErstAlt=fokusErst;fokusErst=0;}
 int fokusErst,fokusErstAlt;
 public int FokusZahl=>fokusFelder.Count;
 // Ab hier beginnen die Felder, auf denen der Fokus zuerst stehen soll
 public int FokusMerken()=>fokusErst=fokusFelder.Count;
 void MerkeFokus(float x,float y,float a,float b,bool erlaubt){
   bool regler=fokusRegler;fokusRegler=false;
   if(!erlaubt||a*b*lupe*lupe>300000)return;
   var f=new Fokusfeld{r=new Rect(x*lupe,y*lupe,a*lupe,b*lupe),regler=regler,lupe=lupe};
   if(schnitt.HasValue){var q=schnitt.Value;f.rolle=rollName;f.sicht=new Rect(q.x*lupe,q.y*lupe,q.width*lupe,q.height*lupe);}
   fokusFelder.Add(f);
 }
 int FokusNaechst(List<Fokusfeld> l,float weit){
   int n=-1;float d=weit;
   for(int i=0;i<l.Count;i++){float q=Vector2.Distance(l[i].r.center,fokus.center)+.2f*Abs(l[i].r.width-fokus.width);if(q<d){d=q;n=i;}}
   return n;
 }
 // Erstes Feld einer Seite: nicht das Schließkreuz, das jede Platte zuerst zeichnet.
 int FokusErstes(List<Fokusfeld> l){for(int i=l==fokusAlt?fokusErstAlt:fokusErst;i<l.Count;i++)if(l[i].r.width>60)return i;for(int i=0;i<l.Count;i++)if(l[i].r.width>60)return i;return l.Count>0?0:-1;}
 public void FokusNeu(){fokus=new Rect(-9999,-9999,0,0);}
 static float Luecke(float a0,float a1,float b0,float b1)=>Max(0,Max(b0-a1,a0-b1));
 static int FokusZiel(List<Fokusfeld> l,int von,int dx,int dy,bool reihe){
   if(reihe)return l.Count==0?-1:(von+(dx+dy>0?1:l.Count-1))%l.Count; // Seiten mit eigener Liste: Felder der Reihe nach
   var a=l[von].r;int n=-1;float best=1e9f;
   for(int i=0;i<l.Count;i++){
     if(i==von)continue;var b=l[i].r;
     float weg=dx!=0?(b.center.x-a.center.x)*dx:(b.center.y-a.center.y)*dy;if(weg<3)continue;
     float vor=dx!=0?Max(0,dx>0?b.xMin-a.xMax:a.xMin-b.xMax):Max(0,dy>0?b.yMin-a.yMax:a.yMin-b.yMax);
     float quer=dx!=0?Luecke(a.yMin,a.yMax,b.yMin,b.yMax):Luecke(a.xMin,a.xMax,b.xMin,b.xMax);
     float mitte=dx!=0?Abs(b.center.y-a.center.y):Abs(b.center.x-a.center.x);
     // Waagrecht zählt nur, was wirklich daneben liegt
     if(dx!=0&&quer>0&&quer>vor*1.2f)continue;
     float w=vor+quer*2.6f+mitte*.12f+weg*.05f;if(w<best){best=w;n=i;}
   }
   return n;
 }
 // Gibt true zurück, wenn die Richtung verbraucht ist.
 public bool FokusWeiter(int dx,int dy,bool reihe){
   if(fokusAlt.Count==0)return false;
   int von=fokusAn?FokusNaechst(fokusAlt,60):-1,ziel;
   if(von<0)ziel=FokusErstes(fokusAlt);
   else if(dx!=0&&fokusAlt[von].regler){fokusSchritt=dx;return true;}
   else ziel=FokusZiel(fokusAlt,von,dx,dy,reihe);
   fokusAn=true;if(ziel>=0)FokusSetzen(ziel);return true;
 }
 void FokusSetzen(int i){
   var f=fokusAlt[i];fokus=f.r;
   if(f.rolle==null)return;
   float schub=f.r.yMax>f.sicht.yMax-8?f.r.yMax-f.sicht.yMax+14:f.r.yMin<f.sicht.yMin+8?f.r.yMin-f.sicht.yMin-14:0;
   if(schub==0||!rollen.TryGetValue(f.rolle,out var z))return;
   float neu=Clamp(z.x+schub/f.lupe,0,Max(0,z.y-f.sicht.height/f.lupe));
   fokus.y-=(neu-z.x)*f.lupe;z.x=neu;rollen[f.rolle]=z;
 }
 // Zeiger auf das Fokusfeld legen; klick = bestätigt
 public void FokusZeiger(bool bestaetigt,bool zweit){
   if(!fokusAn)return;
   int i=FokusNaechst(fokusAlt,60);
   if(i<0)i=FokusErstes(fokusAlt);
   if(i<0){mx=my=-100;klick=false;return;}
   if(fokus.x<-999)FokusSetzen(i);else if(FokusNaechst(fokusAlt,60)<0)FokusSetzen(i);
   mx=fokus.center.x;my=fokus.center.y;klick=bestaetigt;rechts=zweit;gedrueckt=false;
 }
 public void FokusZeichnen(){
   if(!fokusAn)return;Lupe(1,1);
   int i=FokusNaechst(fokusFelder,60);if(i<0)return;
   var f=fokusFelder[i];var r=f.r;if(f.rolle!=null&&!f.sicht.Overlaps(r))return;
   Rahmen(r.x-5,r.y-5,r.width+10,r.height+10,0x050406,.9f,4);Rahmen(r.x-4,r.y-4,r.width+8,r.height+8,Elfen,1,2);
 }
 // Für Proben: kleinstes bedienbares Feld unter einem Punkt, beides im Grundmaß
 public Rect FokusfeldAn(float x,float y){
   Rect aus=default;foreach(var f in fokusFelder)if(f.r.Contains(new Vector2(x,y))&&(aus.width==0||f.r.width*f.r.height<aus.width*aus.height))aus=f.r;
   return aus;
 }
 // Prüfung: Felder des gezeichneten Bildes, die sich vom Startfeld aus nicht erreichen lassen
 public List<string> FokusLuecken(bool reihe){
   var aus=new List<string>();var l=fokusFelder;if(l.Count==0||reihe)return aus;
   var da=new HashSet<int>();var offen=new Queue<int>();int s0=FokusErstes(l);da.Add(s0);offen.Enqueue(s0);
   while(offen.Count>0){
     int v=offen.Dequeue();
     for(int k=0;k<4;k++){
       int dx=k==0?1:k==1?-1:0,dy=k==2?1:k==3?-1:0;if(dx!=0&&l[v].regler)continue;
       int n=FokusZiel(l,v,dx,dy,false);if(n>=0&&da.Add(n))offen.Enqueue(n);
     }
   }
   for(int i=0;i<l.Count;i++)if(!da.Contains(i)){
     bool doppelt=false;foreach(int j in da)doppelt|=l[j].r==l[i].r;
     if(!doppelt)aus.Add("OHNE MAUS NICHT ERREICHBAR "+l[i].r);
   }
   return aus;
 }
}
}
