using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 static readonly string[] brandOrte={"Träger","Oberteil","Ärmel","Schleppe","Schärpe","Strumpf","Zierband","Ärmelband","Unterteil","Haare"};
 int brandAuswahl=1;
 float intensitaet=1;
 int BrandIndex(int i,int s){
    switch(i){
      case 0:return (held.lagen[0]?15:17)+s;
      case 1:return (held.lagen[0]?0:2)+s;
      case 2:return 14-s;
      case 3:return 12-s;
      case 4:return 10;
      case 5:return 6+s;
      case 6:return 21+s;
      case 7:return 19+s;
      case 8:return 4+s;
      case 9:return 8+s;
      default:return -1;
    }
 }
 void Brandkamera(int i,int s){
    if(i==9){BlickStoff(13);zoomZiel=.42f;zielWinkel=s==0?-2.39f:2.39f;return;}
    bool nah=i<2||i==7;
    BlickStoff(nah?1:i==8||i==6?8:2);
    zoomZiel=nah?.827f:i==8||i==6?.916f:1.946f;
    zielWinkel=i==3?s==0?-2.68f:2.68f:i==8&&s==1?PI:s==0?-.245f:.245f;
 }
 bool Brandklick(Nahtsuche.Treffer hit){
    if(hit.name==null)return false;
    int s=hit.bindung.x>0?0:1;
    int idx=-1;
    if(hit.name=="Haare")idx=8+s;
    else if(hit.bahn>=0)idx=10+hit.bahn;
    else if(hit.name.StartsWith("Band "))idx=15+int.Parse(hit.name.Substring(5));
    else if(hit.name.StartsWith("Satinbahn.")){
      s=hit.name.EndsWith(".l")?0:1;
      idx=hit.bindung.y>1.437f?15+s:s;
      hit.uv.x=InverseLerp(1.517f,1.437f,hit.bindung.y);
    }else if(hit.name.StartsWith("Strumpf")||hit.name.StartsWith("Spitzenband"))
        idx=hit.name.EndsWith(".l")?6:7;
    else if(hit.name=="Steg")idx=hit.bindung.z>=0?4:5;
    else if(hit.name=="Garnitur"){
        float y=hit.bindung.y;
        idx=y>1.1f?(y>1.415f&&held.schnitt!=4?17+s:2+s):hit.bindung.z>=0?4:5;
    }else if(hit.name.Contains("Haut")){
        float x=Abs(hit.bindung.x),y=hit.bindung.y,z=hit.bindung.z;
        if(!held.lagen[0]&&y>1.4f&&y<1.53f&&z>.025f&&Abs(x-.11f)<.017f)idx=17+s;
        else if(!held.lagen[0]&&y>=1.255f&&y<=1.392f&&x<.149f&&z>.099f)idx=2+s;
        else if(held.futter.unten&&y>.88f&&y<1.024f&&x<.055f)idx=z>=0?4:5;
    }
    if(idx<0)idx=Schaden.Stueck(hit.name);
    if(idx<0)return false;
    if(!held.schaden.Start(idx,intensitaet,hit.bindung,hit.uv))return false;
    for(int k=0;k<brandOrte.Length;k++)for(int l=0;l<2;l++)if(idx==BrandIndex(k,l)){
       brandAuswahl=k;stoffSeite=l;return true;
    }
    return true;
 }
 partial void Schadenfenster(float x,float y,float a,int seite,ref int seiten){
   seiten=3;
   float w=(a-12f)/3,b=(a-8f)/2;
   if(u.Knopf("Schaden",x+2*(w+6),y+37,w,34,stoffSeiteTab==2,true,1,13)){
     stoffSeiteTab=2;rissKlick=false;Brandkamera(brandAuswahl,seite);
   }
   if(stoffSeiteTab!=2)return;
   var d=held.schaden;
   u.Rubrik("Brandprobe",x,y+98);
   bool spl=brandAuswahl==8;
   if(u.Knopf(spl?"Vorne":"Links",x+151,y+82,79,33,stoffSeite==0,true,1,13)){stoffSeite=0;Brandkamera(brandAuswahl,0);}
   if(u.Knopf(spl?"Hinten":"Rechts",x+236,y+82,a-236,33,stoffSeite==1,true,1,13)){stoffSeite=1;Brandkamera(brandAuswahl,1);}
   for(int i=0;i<brandOrte.Length;i++){
      bool zier=i==6&&!held.lagen[0]&&!held.lagen[1];
      if(u.Knopf(brandOrte[i],x+(w+6)*(i%3),y+124+35*(i/3),w,31,brandAuswahl==i,zier||d.Getragen(BrandIndex(i,stoffSeite)),1,13)){
         brandAuswahl=i;rissKlick=false;Brandkamera(i,stoffSeite);
         if(zier)held.pflege.baender[21+stoffSeite-15].zierGewaehlt=true;
      }
   }
   if(u.Knopf("Frisur erneuern",x+w+6,y+229,2*w+6,31,false,d.teile[8].art!=0||d.teile[9].art!=0,1,13)){
      d.FrisurNeu();rissKlick=false;held.pflege.hinweis="Frisur erneuert";
   }
   int idx=BrandIndex(brandAuswahl,stoffSeite);
   var f=d.teile[idx];bool getragen=d.Getragen(idx);
   string status=!getragen?"Lage abgelegt":f.Grad>=1?(brandAuswahl==9?"Angesengt":"Verbrannt"):f.Glimmt?"Glüht":f.Grad>0?"Versengt":"Unversehrt";
   u.Wort(status,x,y+277,20,f.Glimmt?Gold:Elfen,4);
   u.Wort($"Brandfortschritt   {f.Grad*100:F0} %",x+a,y+277,13,Grau,0,2);
   u.Grund(x,y+295,a,3,Linie);u.Grund(x,y+295,a*f.Grad,3,Gold);
   intensitaet=u.Regler("brandStaerke","Wärmeimpuls",x,y+322,a,intensitaet*100,15,160," %")*.01f;
   if(u.Knopf("Entzünden",x,y+350,b,35,f.Glimmt,getragen&&!f.Glimmt&&f.Grad<1,1,14)){
     d.Start(idx,intensitaet);rissKlick=false;
   }
   if(u.Knopf("Löschen",x+b+8,y+350,b,35,false,true,1,14)){d.Loeschen();rissKlick=false;}
   if(u.Knopf(rissKlick?"Klickmodus aus":"Stelle anklicken",x,y+393,b,36,rissKlick,true,1,13))rissKlick=!rissKlick;
   if(u.Knopf("Ganzes Oberteil",x+b+8,y+393,b,36,false,true,1,13)){
     brandAuswahl=1;Brandkamera(1,stoffSeite);
     for(int s=0;s<2;s++)d.Start(BrandIndex(1,s),intensitaet*(1-.09f*s));
     rissKlick=false;
   }
   if(u.Knopf("Alle Stoffe",x,y+436,b,35,false,true,1,13)){
      int n=d.Alles(intensitaet);rissKlick=false;BlickStoff(2);zoomZiel=1.97f;
      held.pflege.hinweis=n+" Stoffteile · ohne Haare";
   }
   if(u.Knopf("Ausklopfen "+(d.reaktion?"an":"aus"),x+b+8,y+436,b,35,d.reaktion,true,1,13))d.reaktion=!d.reaktion;
   string text=rissKlick?"Stoff oder Haare wählen · ziehen zum Drehen":d.ziel>=Schaden.Besatz?d.NameDesTeils(d.ziel)+"  ·  "+d.teile[d.ziel].Grad.ToString("P0"):!getragen?"Diese Lage ist gerade abgelegt":f.licht>0?$"Licht {100*f.licht:F0} %   ·   Z Zeitlupe   ·   Leertaste Pause":$"Feuchte {100*d.naesse[idx]:F0} %   ·   Wetter unter F4";
   u.Wort(text,x,y+493,13,Text,0,0,0,1,a);
 }
}
}
