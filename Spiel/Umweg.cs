using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Der Klickweg kennt nur Gelände. Stehen Personen, Tiere oder Karren darauf, legt UmwegTakt eine kurze Schleife um sie.
// Ohne sie endete der Weg am ersten Körper: Vesper steht beim Start zwei Schritte vor der Figur.
public partial class Fahrt {
 public const float UmwegTaktzeit=.2f,UmwegSicht=2.4f,UmwegWeite=5.5f,UmwegGeduld=1.6f;
 const float UmwegRaster=.24f,UmwegLuft=.06f;
 const int UmwegHalb=23,UmwegBreit=UmwegHalb*2+1;
 float umwegUhr,umwegStau;
 public int Umwege {get;private set;}
 float[] umwegWeg;int[] umwegVor;bool[] umwegFertig;
 readonly List<Vector2> umwegLinie=new List<Vector2>(24);
 bool UmwegFrei(Vector2 q,float luft){
   float fuss=g.HoeheSpieler(q);
   foreach(var x in platzNah){
     if(fuss>=x.oben||fuss+1.8f<=x.unten)continue;
     var d=q-x.mitte;d-=x.achse*Clamp(Vector2.Dot(d,x.achse),-x.halb,x.halb);
     float r=x.radius+luft;if(d.sqrMagnitude<r*r)return false;
   }
   return true;
 }
 bool UmwegStreckeFrei(Vector2 a,Vector2 b,float luft,bool boden){
   int n=Max(1,CeilToInt(Vector2.Distance(a,b)/.12f));
   for(int i=1;i<=n;i++)if(!UmwegFrei(Vector2.Lerp(a,b,i/(float)n),luft))return false;
   return !boden||g.Direkt(a,b,.36f,Offen);
 }
 // Vor jedem Schritt auf einem Klickweg. true: gerade blockiert, der Weg bleibt aber noch bestehen.
 void UmwegTakt(float dt){
   if((umwegUhr-=dt)>0||route.Count==0||probe||Reitet||k.sturzAktiv||Wasser.Schwimmt||FischSpielerImBoot)return;
   umwegUhr=UmwegTaktzeit;
   PlatzSammeln(p.ort,UmwegWeite+1.5f);if(platzNah.Count==0)return;
   // Erste versperrte Stelle auf den nächsten Metern des Weges.
   var von=p.ort;float rest=UmwegSicht;bool versperrt=false;
   for(int i=0;i<route.Count&&rest>0&&!versperrt;i++){
     var ab=route[i]-von;float l=ab.magnitude;if(l<.001f)continue;
     var bis=von+ab*Min(1,rest/l);versperrt=!UmwegStreckeFrei(von,bis,0,false);rest-=l;von=route[i];
   }
   // Eine vergebliche Suche ist teuer: erst nach .8 s wieder.
   if(versperrt&&!UmwegSuchen())umwegUhr=.8f;
 }
 // Kürzeste Schleife im Umkreis: zurück auf den Weg an der ersten freien Stelle hinter dem Körper.
 bool UmwegSuchen(){
   var start=p.ort;var ziel=default(Vector2);int abschnitt=-1;bool drin=false;var von=start;
   for(int i=0;i<route.Count&&abschnitt<0;i++){
     float l=Vector2.Distance(von,route[i]);int n=Max(1,CeilToInt(l/.2f));
     for(int j=1;j<=n;j++){
       var q=Vector2.Lerp(von,route[i],j/(float)n);
       if((q-start).sqrMagnitude>(UmwegWeite-.6f)*(UmwegWeite-.6f)){i=route.Count;break;}
       bool frei=UmwegFrei(q,.12f);
       if(!frei)drin=true;else if(drin&&g.Frei(q,.36f,Offen)){ziel=q;abschnitt=i;break;}
     }
     if(i<route.Count)von=route[i];
   }
   if(abschnitt<0)return false; // Das Ziel selbst ist besetzt: bis an den Körper heran, wie bisher.
   int gross=UmwegBreit*UmwegBreit;
   if(umwegWeg==null){umwegWeg=new float[gross];umwegVor=new int[gross];umwegFertig=new bool[gross];}
   for(int i=0;i<gross;i++){umwegWeg[i]=float.MaxValue;umwegVor[i]=-1;umwegFertig[i]=false;}
   Vector2 P(int i)=>start+new Vector2(i%UmwegBreit-UmwegHalb,i/UmwegBreit-UmwegHalb)*UmwegRaster;
   int mitte=UmwegHalb*UmwegBreit+UmwegHalb,ende=-1;umwegWeg[mitte]=0;
   var offen=new List<int>(128){mitte};
   while(offen.Count>0){
     int b=0;float best=float.MaxValue;
     for(int i=0;i<offen.Count;i++){float f=umwegWeg[offen[i]]+Vector2.Distance(P(offen[i]),ziel);if(f<best){best=f;b=i;}}
     int c=offen[b];offen[b]=offen[offen.Count-1];offen.RemoveAt(offen.Count-1);
     if(umwegFertig[c])continue;umwegFertig[c]=true;var q=P(c);
     if((q-ziel).sqrMagnitude<.13f&&UmwegStreckeFrei(q,ziel,0,true)){ende=c;break;}
     int cx=c%UmwegBreit,cy=c/UmwegBreit;
     for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
       int nx=cx+x,ny=cy+y;if(x==0&&y==0||nx<0||ny<0||nx>=UmwegBreit||ny>=UmwegBreit)continue;
       int e=ny*UmwegBreit+nx;if(umwegFertig[e])continue;
       float w=umwegWeg[c]+(x*y!=0?1.414214f:1)*UmwegRaster;if(w>=umwegWeg[e])continue;
       var r=P(e);
       // Aus einer Berührung heraus darf der erste Schritt knapper sein.
       if(!UmwegFrei(r,c==mitte?0:UmwegLuft)||!g.Direkt(q,r,.36f,Offen))continue;
       umwegWeg[e]=w;umwegVor[e]=c;offen.Add(e);
     }
   }
   if(ende<0)return false;
   umwegLinie.Clear();umwegLinie.Add(ziel);
   for(int i=ende;i>=0&&i!=mitte;i=umwegVor[i])umwegLinie.Add(P(i));
   route.RemoveRange(0,abschnitt);
   // Kürzen: vom Standort jeweils zum fernsten Punkt mit freier Sicht.
   var neu=new List<Vector2>(8);var hier=start;
   for(int i=umwegLinie.Count-1;i>=0;){
     int j=0;while(j<i&&!UmwegStreckeFrei(hier,umwegLinie[j],UmwegLuft*.5f,true))j++;
     hier=umwegLinie[j];neu.Add(hier);i=j-1;
   }
   route.InsertRange(0,neu);Umwege++;umwegStau=0;return true;
 }
 // Ein Weg endet erst, wenn auch nach kurzem Warten niemand Platz macht und keine Schleife passt.
 bool UmwegHaelt(bool bewegt,float dt){
   if(bewegt){umwegStau=0;return true;}
   if(route.Count==0||probe)return false;
   if(platzNah.Count==0||(route[route.Count-1]-p.ort).sqrMagnitude<1.4f)return false;
   return (umwegStau+=dt)<UmwegGeduld;
 }
}
}
