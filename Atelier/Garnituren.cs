using System;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
public sealed partial class Spielerin {
 // Order mirrors the five wearable inventory slots. Keep an individual
 // dye per piece, even if a different slot changes its set later.
 public readonly int[] kombination={-1,-1,-1,-1,-1};
 public int farbstand;
 public int startmuster; // Stoffmuster der Startkleidung, 0 = keines; FalkBild liest es mit
 int prior=-1;
 static readonly int[,] muster={
    {0x17141c,0x251821,0x631c2d,0x211920,0x422525,0xde4220},
    {0x171521,0x13121e,0x201d31,0x171b2b,0x17131b,0x25304f},
    {0x18202d,0xe6d5bd,0xeedbc0,0x212433,0x40394b,0x39e4e6},
    {0x1d1723,0x3f2044,0x702f70,0x23162a,0x573049,0xdb63ff}
 };
 public static Color Stoffton(int nr,int spalte)=>Daten.Farbe(muster[nr,spalte]).linear;
 public void Satzfarbe(){
    int key=farbe+1;
    for(int j=0;j<5;j++)key=key*7+kombination[j]+1;
    key=(key*31+beize)*5+startmuster;
    if(prior!=key){prior=key;farbstand++;}
    foreach(var eintrag in stoff){
      var m=eintrag.Value;var name=eintrag.Key;if(name.StartsWith("zier",System.StringComparison.Ordinal))continue; // eigener Schmuck behält sein Metall
      Color farb=Farben[farbe%Farben.Length].linear;
      Color stein=akzent;
      int nr=0,col=1;
      switch(name){
        case "satin":case "selvedge":case "leather":col=0;break;
        case "lining":col=2;break;
        case "boot":case "footbed":nr=2;col=3;break;
        case "cuff":nr=2;col=4;break;
        case "brace":nr=1;col=4;break;
        case "wrist":nr=1;break;
        case "bootgem":nr=2;break;
        case "chain":nr=3;break;
        case "ring":nr=4;break;
      }
      var set=kombination[nr];
      if(set>=0&&set<4){farb=Stoffton(set,col);stein=Stoffton(set,5);}
      if(beize>=0&&(name=="satin"||name=="selvedge"))farb=Beizton(farb,beize);
      m.SetVector("_Farbe",(Vector4)farb);m.SetFloat("_Startmuster",startmuster);
      m.SetVector("_Schmuck",(Vector4)stein);
      m.SetFloat("_Gewandfarbe",set>=0?1:0);
    }
 }
}
public partial class Ablauf {
 void Garnituren(float x,float y,float b){
    var w=Wissen.Buch;
    u.Rubrik("Ensembles",x,y);
    for(int i=0;i<4;i++){
      bool alle=Array.TrueForAll(held.kombination,q=>q==i);
      if(u.Knopf(w.sets[i].name,x+i%2*(b+7)*.5f,y+27+i/2*47,(b-7)*.5f,41,alle,true,1,13)){
         for(int j=0;j<5;j++){held.kombination[j]=i;AnprobeAktiv(j);}
         held.Anziehen();boden=Sohlen();
      }
    }
    for(int i=0;i<5;i++){
      var yy=y+152+71*i;int q=held.kombination[i];
      u.Rubrik(w.slotNames[i],x,yy);
      bool an=i==0?held.lagen[0]:held.Sichtbar(i==1?8:i==2?5:i==3?9:7);
      if(u.Knopf(an?"An":"Aus",x+b-52,yy-15,52,29,an,true,1,12)){
        if(i==0){for(int j=0;j<5;j++)held.lagen[j]=!an;held.umkleide.Wechsel();}
        else Umschalten(i==1?8:i==2?5:i==3?9:7);
      }
      int d=0;
      if(u.Knopf("<",x,yy+13,32,31))d=-1;
      if(u.Knopf(">",x+b-32,yy+13,32,31))d=1;
      u.Wort(q<0?"Eigene Farbe":w.sets[q].pieces[i],x+b*.5f,yy+28,19,an?Elfen:Grau,4,1,0,1,b-82);
      if(d!=0){
        held.kombination[i]=(q+1+5+d)%5-1;
        AnprobeAktiv(i);held.Anziehen();if(i==2)boden=Sohlen();
      }
    }
    if(u.Knopf("Eigene Farben",x,y+511,b,36)){Array.Fill(held.kombination,-1);held.Anziehen();}
    if(u.Knopf("Zur Anprobe",x,y+560,b,40,true))leiste=1;
 }
 void AnprobeAktiv(int i){
    if(i==0)for(int j=0;j<5;j++)held.lagen[j]=true;
    if(i==1)held.armreif=true;
    if(i==2)held.lagen[5]=true;
    if(i==3){
      if(held.KragenDefekt){Hinweis("Kragen beschädigt · neues Teststück wählen");return;}
      held.amulet=true;
    }
    if(i==4)held.ring=true;
 }
}
}
