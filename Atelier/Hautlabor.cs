using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 const int Hautseite=7;
 int spurArt,spurSeite,spurGebiet;
 float spurKraft=.87f;
 static readonly string[] spuren={"Schnitt","Prellung","Brand"};
 static readonly string[] stellen={"Wange","Schulter","Oberarm","Armbeuge"};
 bool KlickAufHaut(Ray ray){
    if(held==null||!Textilpunkt(ray,out var p,null,true)||p.name!="Haut"&&p.name!="Bein"){
       Hinweis("Freie Haut auswählen");return false;
    }
    held.hautbild.Stelle((Hautbild.Art)spurArt,p.bindung,spurKraft,p.bindung.x>=0?.42f:-.42f,p.bindung.y>1.585f?.026f:.043f);
    Hinweis(spuren[spurArt]+" · an der Oberfläche");return true;
 }
 void Hautregler(float x,float y,float a){
    var z=held.hautbild;float d=(a-12)/3,b=(a-6)*.5f;
    for(int i=0;i<3;i++)if(u.Knopf(spuren[i],x+(d+6)*i,y-10,d,34,spurArt==i,true,1,14))spurArt=i;
    spurKraft=u.Regler("hautspur","Intensität",x,y+51,a,spurKraft*100,10,100," %",0)*.01f;
    for(int i=0;i<2;i++)if(u.Knopf(i==0?"Links":"Rechts",x+i*(b+6),y+88,b,34,spurSeite==i))spurSeite=i;
    for(int i=0;i<4;i++){
       if(u.Knopf(stellen[i],x+i%2*(b+6),y+134+i/2*40,b,34,i==spurGebiet,true,1,14)){
          spurGebiet=i;
          z.Probe((Hautbild.Art)spurArt,i,spurSeite,spurKraft);
          Ausschnitt(i==0?0:i<3?9:1);
          Hinweis(spuren[spurArt]+" · "+stellen[i]+(spurSeite==0?" links":" rechts"));
       }
    }
    if(u.Knopf(rissKlick?"Klickmodus aus":"Auf Haut klicken",x,y+221,a,39,rissKlick)){
       rissKlick=!rissKlick;vorgemerkt=false;
    }
    if(u.Knopf("Zeit + 1 Min.",x,y+270,b,35,false,z.Zahl>0,1,14))z.Heilen(60);
    if(u.Knopf("Spuren löschen",x+b+6,y+270,b,35,false,z.Zahl>0,1,14))z.Leeren();
    u.Wort(z.Zahl+" von "+Hautbild.Limit+" Spuren",x,y+330,15,Elfen,1);
    u.Wort("Kälte "+z.kalt.ToString("P0"),x+a,y+330,14,Wasser,1,2);
    u.Wort("Anstrengung "+z.aktiv.ToString("P0"),x,y+362,14,Text);
    u.Wort("Rötung "+z.warm.ToString("P0"),x+a,y+362,14,Gold,1,2);
 }
}
}
