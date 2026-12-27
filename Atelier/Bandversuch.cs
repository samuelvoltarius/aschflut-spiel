using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int bandTyp;
 static readonly Pflege.Typ[] bandArten={Pflege.Typ.Schulter,Pflege.Typ.Arm,Pflege.Typ.Zier};
 void BandZeigen(Pflege.Typ t,int seite){
   BlickStoff(t==Pflege.Typ.Zier?8:1);
   zoomZiel=t==Pflege.Typ.Zier?.691f:t==Pflege.Typ.Arm?.919f:.681f;
   zielWinkel=seite==0?-.134f:.134f;
 }
 void AmBand(Pflege.Typ t,int seite){
   var p=held.pflege;
   if(p.Beginne(t,seite)){BandZeigen(t,seite);rissKlick=false;}
   else Hinweis(p.hinweis??"Hände belegt");
 }
 partial void Bandtreffer(Nahtsuche.Treffer hit,ref bool erkannt){
   if(hit.name==null)return;
   var p=held.pflege;
   int s=hit.bindung.x>=0?0:1;float y=hit.bindung.y;
   float f=.5f;Pflege.Typ typ;
   if(hit.name.StartsWith("Satinbahn.")){
     s=hit.name.EndsWith(".l")?0:1;
     if(y<1.437f||y>1.518f||!held.lagen[0]||hit.bindung.z<.018f||Abs(hit.bindung.x)>.113f)return;
     typ=Pflege.Typ.Schulter;f=InverseLerp(1.517f,1.437f,y);
   }else if(hit.name.StartsWith("Band ")){
     int id=int.Parse(hit.name.Substring(5));var teil=p.baender[id];s=teil.s;typ=teil.typ;
     f=hit.uv.x;
   }else if(!held.lagen[0]&&(hit.name.Contains("Haut")||hit.name=="Garnitur")){
     float x=Abs(hit.bindung.x);
     if(y>(held.schnitt==2?1.396f:1.415f)&&y<1.52f&&hit.bindung.z>.018f){
       float mitte=held.schnitt==2?.011f+.053f*SmoothStep(0,1,InverseLerp(1.395f,1.539f,y)):.11f;
       if(Abs(mitte-x)>.017f)return;
       typ=Pflege.Typ.Schulter;f=InverseLerp(1.52f,1.404f,y);
     }else return;
   }else return;
   bandTyp=Array.IndexOf(bandArten,typ);
   if(bandTyp<0){bandTyp=0;return;}
   stoffSeite=s;
   erkannt=p.BandAb(typ,s,f);
 }
 partial void Schadenfenster(float x,float y,float a,int seite,ref int seiten);
 partial void AndereTests(float x,float y,float a,int seite,ref int seiten){
   seiten=2;
   var p=held.pflege;
   float w=(a-12f)/3;
   if(u.Knopf("Sitz",x,y+37,w,34,stoffSeiteTab==0,true,1,13))stoffSeiteTab=0;
   if(u.Knopf("Bänder",x+w+6,y+37,w,34,stoffSeiteTab==1,true,1,13))stoffSeiteTab=1;
   Schadenfenster(x,y,a,seite,ref seiten);
   if(stoffSeiteTab!=1)return;
   float b=(a-8)/2;
   u.Rubrik("Befestigung",x,y+99);
   if(u.Knopf("Links",x+153,y+83,78,33,stoffSeite==0,true,1,13))stoffSeite=0;
   if(u.Knopf("Rechts",x+236,y+83,a-236,33,stoffSeite==1,true,1,13))stoffSeite=1;
   int s=stoffSeite;
   var schicht=held.lagen[0]?"Träger":"Dessousträger";
   for(int i=0;i<3;i++){
     if(u.Knopf(i==0?schicht:i==1?"Ärmelband":"Zierband",x+i*(w+6),y+131,w,38,bandTyp==i,true,1,i==0&&!held.lagen[0]?12:13)){
       bandTyp=i;BandZeigen(bandArten[i],s);
     }
   }
   var t=bandArten[bandTyp];
   var v=p.Auswahl(t,s);
   if(t==Pflege.Typ.Zier&&!held.lagen[0]&&!held.lagen[1])for(int j=6;j<8;j++)p.baender[j].zierGewaehlt=true;
   bool offen=!p.Beschaeftigt&&v.Sichtbar,bindbar=offen&&v.offen&&!v.knoten&&v.asche<=0&&!v.Zweifach;
   string status=v.Sichtbar?v.Zustand:t==Pflege.Typ.Zier?"Nur mit Dessous":t==Pflege.Typ.Schulter?"Schulterfrei":"Abgelegt";
   u.Wort(status,x,y+194,20,Elfen,4);
   u.Wort($"Nass {v.nass*100:F0} %   Eis {v.eis*100:F0} %",x+a,y+194,14,Grau,0,2);
   bool trennbar=offen&&v.asche==0&&(!v.offen||v.ZweitschnittMoeglich);
   if(u.Knopf("Trennen",x,y+221,b,37,false,trennbar)){
      float wo=t==Pflege.Typ.Arm?.39f:.5f;
      if(v.offen)wo=v.riss>=(v.p.Length-1)/2f?.30f:.70f;
      if(p.BandAb(t,s,wo))BandZeigen(t,s);
   }
   if(u.Knopf("Enden verknoten",x+b+8,y+221,b,37,v.arbeitet,bindbar,1,14))AmBand(t,s);
   if(u.Knopf("Am Träger ziehen",x,y+267,b,37,p.job==Pflege.Typ.Ziehen,t==Pflege.Typ.Schulter&&offen&&!v.offen&&v.asche==0,1,14))AmBand(Pflege.Typ.Ziehen,s);
   if(u.Knopf(rissKlick?"Klickmodus aus":"Per Klick trennen",x+b+8,y+267,b,37,rissKlick,true,1,14))rissKlick=!rissKlick;
   p.zugweg=.001f*u.Regler("zughoehe","Zugweg",x,y+330,a,p.zugweg*1000f,9,55," mm");
   if(u.Knopf(p.warmreiben?"Hände wärmen die Enden":"Anwärmen ausgeschaltet",x,y+371,a,34,p.warmreiben,true,1,14))p.warmreiben=!p.warmreiben;
   string hilfe=rissKlick?"Klicke auf ein sichtbares Band. Mit gedrückter Taste lässt sich die Figur drehen.":!v.Sichtbar?t==Pflege.Typ.Schulter?"Dieser Schnitt hat keine Schulterträger. Wähle in F2 einen anderen Schnitt.":t==Pflege.Typ.Arm?"Bitte Ärmel und Gewand anlegen.":"Das Zierband gehört zur Unterwäsche. Wähle Dessous testen.":v.asche>0?"Verbrannte Enden haben keine tragfähige Naht mehr. Nimm ein neues Teststück.":p.heizen?"Das Band ist zu steif. Die Hände müssen es erst anwärmen.":v.knoten?"Die Naht bleibt verkürzt. Die losen Enden hängen unter dem Knoten.":v.Zweifach?"Das Mittelstück fehlt. Die verbliebenen Enden hängen an ihren Ankern; Verknoten ist nicht möglich.":p.belegt?"Wechsle zu Entspannt. Erst mit zwei freien Händen kann sie die Enden verknoten.":v.offen?"Trennen löst die beiden Enden. Ein zweiter Schnitt an anderer Stelle trennt das Mittelstück.":"Trennen und Verknoten sind getrennte Versuche. Den Zugweg kannst du bis 55 mm einstellen.";
   u.Absatz(hilfe,x+1,y+432,a-2,14,Text,0,1.39f);
 }
}
}
