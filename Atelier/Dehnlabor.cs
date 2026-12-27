using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 bool dehnAnsicht;
 static readonly string[] standnamen={"Links","Beide","Rechts"};
 static readonly string[] dehnziele={"Links","Vorn","Rechts","Zurück"};
 static readonly int[] gradziele={-90,0,90,180};
 void DehnStart(string key,bool halten=false){
   still=false;
   if(folge!=key)SpielerPose(key);
   else if(!halten||abschnitt>=Dehnung.Ankunft)abschnitt=0;
   zielPhase=halten?Dehnung.Ankunft:-1;
 }
 void DehnBefehle(float x,float y,float a){
   var d=held.dehnung;
   float b=(a-7)/2;
   bool bueck=folge=="beugen",streck=folge=="strecken";
   if(u.Knopf("Vorbeugen",x,y-9,b,37,bueck))DehnStart("beugen");
   if(u.Knopf("Strecken",x+b+7,y-9,b,37,streck))DehnStart("strecken");
   u.Rubrik("STANDBEIN BEIM STRECKEN",x,y+53);
   b=(a-12)/3;
   void Strecken(){if(!streck){DehnStart("strecken");streck=true;}else if(still)still=false;}
   for(int i=0;i<3;i++)
     if(u.Knopf(standnamen[i],x+(b+6)*i,y+70,b,34,d.bein==i-1)){
        d.bein=i-1;Strecken();
     }
   float alt=d.richtung;
   d.richtung=u.Regler("Dehn-Winkel","Richtung",x,y+130,a,d.richtung,-180,180,"°",0);
   if(Abs(alt-d.richtung)>.003f)Strecken();
   b=(a-15)/4;
   for(int i=0;i<4;i++)if(u.Knopf(dehnziele[i],x+i*(b+5),y+168,b,33,Abs(DeltaAngle(d.richtung,gradziele[i]))<.4f,true,1,13)){
      d.richtung=gradziele[i];Strecken();
   }
   alt=d.neigung;
   d.neigung=.01f*u.Regler("Dehn-Weite","Neigung",x,y+227,a,d.neigung*100,0,100," %",0);
   if(Abs(alt-d.neigung)>.0001f)Strecken();
   b=(a-7)/2;
   var k=streck?"strecken":"beugen";
   if(u.Knopf("Ablauf",x,y+273,b,35))DehnStart(k);
   if(u.Knopf("Am Ziel halten",x+b+7,y+273,b,35,zielPhase>0||still&&Abs(abschnitt-Dehnung.Ankunft)<.001f))DehnStart(k,true);
   b=(a-12)/3;
   if(u.Knopf(still?"Weiter":"Pause",x,y+316,b,35,still))still=!still;
   if(u.Knopf("+ 1 Bild",x+b+6,y+316,b,35)){still=true;Einzel=true;zielPhase=-1;}
   if(u.Knopf("Zeitlupe",x+2*b+12,y+316,b,35,langsam))langsam=!langsam;
   b=(a-7)/2;
   if(u.Knopf(held.lagen[5]?"Mit Absätzen":held.lagen[4]?"In Strümpfen":"Barfuß",x,y+361,b,35,held.lagen[5]))Umschalten(5);
   if(u.Knopf("Entspannen",x+b+7,y+361,b,35,folge=="atelier")){
      SpielerPose("atelier");Ausschnitt(2);still=false;
   }
   u.Grund(x,y+413,a,1,Linie);
   if(bueck||streck){
      u.Wort(bueck?"Finger bis Fuß":"Fußkraft",x,y+437,14,Text);
      string m=bueck?$"{1000*d.abstand[0]:F0} / {1000*d.abstand[1]:F0} mm":$"{held.lastpfad.links:F0} / {held.lastpfad.rechts:F0} N";
      u.Wort(m,x+a,y+437,15,Wasser,1,2);
      u.Wort("Links / rechts   ·   Modellwerte",x,y+464,13,Grau);
   }else u.Wort("Wähle oben einen Bewegungsablauf.",x,y+443,14,Grau);
   if(u.Knopf("Zur Sprungprüfung",x,y+489,a,35))dehnAnsicht=false;
 }
}
}
