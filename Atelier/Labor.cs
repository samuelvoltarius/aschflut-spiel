using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int stoffZiel;
 int labor,wertX=10,wertY=8,werkzeug,teil;
 float zeitstufe=1;
 bool rissKlick;
 string probeHinweis;
 float probeBis;
 void Hinweis(string h){probeHinweis=h;probeBis=uiZeit+4;}
 void Diagnose(){
   if(held==null){
      if(gast?.kopf!=null){
        var k=gast.kopf;k.klimaTempo=leiste==3?zeitstufe:1;
        if(leiste!=3){zeitstufe=1;k.stoffTest=0;}
      }
      rissKlick=vorgemerkt=false;return;
   }
   var m=held.muskeln;
   m.Anzeige(leiste==5);
   if(leiste!=3){held.stoffTest=0;zeitstufe=1;}
   if(leiste!=2&&!(leiste==3&&labor==Hautseite)||schrankZeigen)rissKlick=false;
   if(!rissKlick||hilfe||versteckt)vorgemerkt=false;
 }
 int LesePunkt(float x,float y,bool alle=false){
   var save=cam.targetTexture;var aktiv=RenderTexture.active;
   int w=Max(320,RoundToInt(u.w*u.s)),h=Max(240,RoundToInt(u.h*u.s));
   int px=Clamp(RoundToInt(x*u.s),0,w-1),py=Clamp(h-1-RoundToInt(y*u.s),0,h-1);
   var ziel=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear,1);
   var pixel=new Texture2D(alle?w:1,alle?h:1,TextureFormat.RGBA32,false,true);
   try{
    film.punkte=true;
    Shader.SetGlobalFloat("_LeseFaser",1);cam.targetTexture=ziel;cam.Render();
    RenderTexture.active=ziel;
    pixel.ReadPixels(alle?new Rect(0,0,w,h):new Rect(px,py,1,1),0,0,false);
    pixel.Apply(false);
    var farben=pixel.GetPixels32();var ids=alle?new HashSet<int>():null;
    foreach(var c in farben){
      if(Abs(c.g-43)>1||Abs(c.b-181)>1||c.r==0||c.r>146)continue;
      if(!alle)return c.r;
      ids.Add(c.r);
    }
    return alle?ids.Count:0;
   }finally{
    RenderTexture.active=aktiv;cam.targetTexture=save;film.punkte=false;
    Shader.SetGlobalFloat("_LeseFaser",0);
    RenderTexture.ReleaseTemporary(ziel);Daten.Entferne(pixel);
   }
 }
 void AuswahlMaus(){
   if(hilfe||held==null||versteckt)return;
   if(vorgemerkt&&!Test&&Input.GetMouseButtonUp(0)){
     vorgemerkt=false;
     if(!u.blockiert&&!u.benutzt&&(klickStart-u.Maus).sqrMagnitude<20){
       Ray strahl=cam.ViewportPointToRay(new Vector3(u.mx/u.w,1-u.my/u.h));
       if(leiste==3&&labor==Hautseite)KlickAufHaut(strahl);else Schnitt(strahl);
       u.benutzt=true;ziehen=false;
     }
   }
   if(u.blockiert||u.benutzt||!Linksklick)return;
   if(leiste==5){
    int i=LesePunkt(u.mx,u.my);
    if(i>0){
     var m=held.muskeln;m.markiert=m.markiert==i?0:i;
     u.benutzt=true;ziehen=false;
    }
   }else if(rissKlick&&(leiste==2||leiste==3&&labor==Hautseite)){
    vorgemerkt=true;klickStart=u.Maus;
   }
 }
 void MuskelFenster(float x,float y,float a){
   var m=held.muskeln;
   u.Absatz("Klicke auf eine sichtbare Faser oder blättere durch die Muskelgruppen. Ihre Helligkeit zeigt die Aktivität.",x,y+3,a,15,Text);
   int id=m.markiert;
   y+=107;
   if(u.Knopf("<",x,y,37))m.markiert=id<=1?146:id-1;
   if(u.Knopf(">",x+a-37,y,37))m.markiert=id==146?1:id+1;
   u.Wort(id==0?"Faser auswählen":m.Name(id),x+a/2,y+18,20,Elfen,4,1,0,1,a-90);
   int k=m.Platz(id);var f=m.daten[k];
   void Balken(int nr,string name,float wert,string detail,int farbe){
    float ty=y+89+nr*62;
    u.Wort(name,x,ty,15,Text);u.Wort(id==0?"–":detail,x+a,ty,15,farbe,1,2);
    u.Grund(x,ty+18,a,4,Linie,.3f);
    if(id>0)u.Grund(x,ty+18,a*Clamp01(wert),4,farbe);
   }
   Balken(0,"Aktivität",f.x,f.x.ToString("P0"),Gold);
   Balken(1,"Zug",f.y,f.y.ToString("P0"),Rot);
   Balken(2,"Faserlänge",f.z/1.5f,f.z.ToString("P0"),Wasser);
   Balken(3,"Sehnendehnung",f.w/16,k<20?"–":f.w.ToString("F2")+" mm",Elfen);
   if(u.Knopf("Andere Seite",x,y+342,a,38,false,id>0))m.markiert+=id%2==1?1:-1;
   if(u.Knopf("Auswahl aufheben",x,y+391,a,38,false,id>0))m.markiert=0;
   u.Absatz("Zug relativ zur Referenzkraft der Simulation.",x,y+459,a,13,Grau);
 }
 static readonly string[] laborTitel={"Wetter","Last","Wärme","Stoff","Feuchte","Kontakt","Kräfte","Haut"};
 static readonly string[] ansichten={"Normal","Haut","Futter","Stoff","Haut innen","Futter innen","Stoff innen"};
 void Labor(float x,float y,float a){
   var g=gast?.kopf;
   var w=held?.wetter??g.wetter;var k=held?.klima??g.klima;
   if(g!=null&&(labor==5||labor==3||labor==Kraefte||labor==Hautseite))labor=0;
   int mark=held?.stoffTest??g.stoffTest;
   float b=(a-12)/3;
   for(int i=0;i<laborTitel.Length;i++){
      float breite=(a-18)/4;
      int feld=i==Hautseite?3:i<3?i:i+1;
      if(u.Knopf(laborTitel[i],x+(breite+6)*(feld%4),y-7+(feld/4)*40,breite,34,labor==i,g==null||i!=5&&i!=3&&i!=Kraefte&&i!=Hautseite,1,13)){
         if(labor!=i)rissKlick=vorgemerkt=false;
         labor=i;mark=0;
      }
   }
   if(labor==Kraefte&&held!=null){
      held.stoffTest=0;zeitstufe=1;
      LastBefehle(x,y+91,a);
      return;
   }
   y+=91;
   float Wert(int i,string n,float f,float min=0,float max=1,string suffix="",int stellen=0){
    return u.Regler("L"+labor+"-"+i,n,x,y+i*51,a,f,min,max,suffix,stellen);
   }
   float Prozent(int i,string n,float v)=>Wert(i,n,100*v,0,100," %")*.01f;
   void Zeile(int i,string n,string text,int farbe=Wasser){
     u.Wort(n,x,y+i*32,15);u.Wort(text,x+a,y+i*32,15,farbe,1,2);
   }
   float[] rate={1,4,12};
   if(labor==0){
    w.temperatur=Wert(0,"Lufttemperatur",w.temperatur,-25,48," °C",1);
    w.feuchte=Prozent(1,"Luftfeuchte",w.feuchte);
    w.regen=Prozent(2,"Regen",w.regen);
    w.wind=Wert(3,"Wind",w.wind,0,19," m/s",1);
    w.sonne=Prozent(4,"Sonne",w.sonne);
    if(u.Knopf("Regenschauer",x,y+256,a/2-4,38,w.regen>.74f))w.regen=w.regen>.74f?0:1;
    if(u.Knopf("Schneefrost",x+a/2+4,y+256,a/2-4,38,w.temperatur<0))w.temperatur=w.temperatur<0?19:-13;
    if(u.Knopf("Vereisen",x,y+307,a/2-4,38,w.temperatur<=-16&&w.regen>.74f)){
      w.regen=1;w.temperatur=-18;w.hitze=w.sonne=0;zeitstufe=rate[2];
    }
    if(u.Knopf("Auftauen",x+a/2+4,y+307,a/2-4,38,w.temperatur>=24&&k.eis>.001f)){
      w.regen=w.hitze=0;w.temperatur=26;w.sonne=.72f;zeitstufe=rate[2];
    }
    Zeile(11,"Eis",k.eis.ToString("P1"));
    Zeile(12,"Feuchte im Haar",k.haar.ToString("P1"));
   }else if(labor==1){
    bool auto=w.anstrengung<0,selbst=w.schweiss<0;
    if(u.Knopf(auto?"Belastung aus Bewegung":"Belastung manuell",x,y-8,a,36,auto))w.anstrengung=auto?k.aufwand:-1;
    if(auto)Zeile(2,"Bewegung",k.aufwand.ToString("P0"));
    else w.anstrengung=Prozent(1,"Anstrengung",w.anstrengung);
    w.last=Prozent(2,"Zusatzlast",w.last);
    if(u.Knopf(selbst?"Schweiß automatisch":"Schweiß manuell",x,y+147,a,36,selbst))w.schweiss=selbst?k.rate:-1;
    if(!selbst)w.schweiss=Prozent(4,"Abgabe",w.schweiss);
    else Zeile(7,"Schweißrate",k.rate.ToString("P0"));
    Zeile(8,"Wärmelast",k.last.ToString("F1")+" / 100",Gold);
    Zeile(9,"In den Lagen",k.schweiss.ToString("P1"));
    string aktiv=g==null?"laufen":g.meer?"action":"signal";
    if(u.Knopf(g==null?"Dauerlauf":Bewegung(aktiv),x,y+329,a/2-4,39,folge==aktiv))SpielerPose(aktiv);
    if(u.Knopf("Erholen",x+a/2+4,y+329,a/2-4)){w.schweiss=w.anstrengung=-1;SpielerPose(g==null?"atelier":"idle");}
   }else if(labor==2){
    w.hitze=Prozent(0,"Wärmequelle",w.hitze);
    w.winkel=Wert(1,"Richtung",w.winkel,-180,180,"°");
    w.abstand=Wert(2,"Abstand",w.abstand,.15f,3.8f," m",2);
    w.hoehe=Wert(3,"Höhe",w.hoehe,.1f,2," m",2);
    string[] richtung={"Links","Vorn","Rechts","Hinten"};
    float[] grad={-90,0,90,180};
    for(int i=0;i<4;i++)if(u.Knopf(richtung[i],x+i*(a+5)/4,y+205,(a-15)/4,34,Abs(w.winkel-grad[i])<.9f,true,1,12)){
      w.winkel=grad[i];if(w.hitze<.01f)w.hitze=.83f;
    }
    Zeile(9,"Links   /   rechts",k.links.ToString("P0")+"   /   "+k.rechts.ToString("P0"));
    Zeile(10,"Vorne   /   hinten",k.vorn.ToString("P0")+"   /   "+k.hinten.ToString("P0"));
    Zeile(11,"Stärkste Wärme",k.hitze.ToString("P0"),Gold);
   }else if(labor==3){
    string[] stoffNamen={"Kleid","Ärmel","Dessous","Strumpf"};
    for(int j=0;j<4;j++)if(u.Knopf(stoffNamen[j],x+j*(a+5)/4,y-8,(a-15)/4,33,stoffZiel==j,true,1,12))stoffZiel=j;
    var m=w.Stoff(stoffZiel);
    float Regle(int i,string n,float f,float min,float max)=>
       u.Regler("Lage"+stoffZiel+"-"+i,n,x,y+43+i*48,a,f,min,max," ×",2);
    m.dicke=Regle(0,"Dicke",m.dicke,.34f,2.4f);
    m.spannung=Regle(1,"Spannung",m.spannung,.21f,2.71f);
    m.dichte=Regle(2,"Blickdichte",m.dichte,.3f,1.35f);
    m.reibung=Regle(3,"Reibung",m.reibung,.08f,2.4f);
    if(u.Knopf("Auf alle Lagen",x,y+232,a*.52f-4,33,false,true,1,13))
        for(int j=0;j<4;j++)w.Stoff(j).Wie(m);
    if(u.Knopf("Diese zurück",x+a*.52f+4,y+232,a*.48f-4,33,false,true,1,13))m.Normal();
    var l=held.lagen;bool da=stoffZiel==0?l[0]||l[1]||l[2]:stoffZiel==1?l[3]:stoffZiel==2?!l[0]||!l[1]:l[4];
    u.Wort(da?"Getragene Masse":stoffZiel==2?"Unter dem Kleid verdeckt":"Diese Lage ist abgelegt",x,y+290,14,da?Text:Gold,1);
    if(da)u.Wort((held.lastpfad.textil[stoffZiel]*1000).ToString("F1")+" g",x+a,y+290,15,Gold,1,2);
    float feuchte=k.Anteil(w,stoffZiel);
    Zeile(10,stoffZiel==2?"Tüllfeinheit unter F2":"Feuchte dieser Lage",stoffZiel==2?"":feuchte.ToString("P1"));
    if(u.Knopf("Durchnässen",x,y+342,a/2-4))k.Reset(.94f);
    if(u.Knopf("Trocknen",x+a/2+4,y+342,a/2-4))k.Reset();
   }else if(labor==4){
    for(int i=1;i<=6;i++)
     if(u.Knopf(ansichten[i],x+(i-1)%3*(b+6),y-11+(i-1)/3*38,b,32,mark==i,true,1,12))mark=mark==i?0:i;
    float l=x+3,top=y+80;
    for(int i=0;i<144;i++){
     int col=i%12,row=i/12;
     var z=k.teile[i];
     var teil=mark==1||mark==4?z.haut:mark==2||mark==5?z.futter:z.stoff;
     float f=mark>3?teil.innen:teil.voll;
     float sx=l+col*13,sy=top+(11-row)*13;
     u.Grund(sx,sy,12,12,0x353039);
     u.Grund(sx,sy,12,12,0x54dcd5,Sqrt(f));
     if(col==wertX&&row==wertY)u.Rahmen(sx-1,sy-1,14,14,Gold);
     if(u.Taste(sx,sy,13,13)){wertX=col;wertY=row;}
    }
    u.Wort("Messpunkt",x+183,y+92,15,Gold,1);
    u.Wort((wertY*1.86f/12).ToString("F2")+" m",x+183,y+123);
    u.Wort((wertX<6?"Links":"Rechts")+(wertX<3||wertX>=9?" vorn":" hinten"),x+183,y+153,14);
    if(u.Knopf("Normal",x+181,y+191,a-181,38,mark==0))mark=0;
    var punkt=k.teile[wertY*12+wertX];
    void Reihe(int j,string name,Klima.Feld f){
      Zeile(j,name,f.innen.ToString("P0")+"      "+f.aussen.ToString("P0")+"      "+f.voll.ToString("P0"));
    }
    Zeile(8,"Lage","Innen    Außen    Summe",Gold);
    Reihe(9,"Haut",punkt.haut);Reihe(10,"Futter",punkt.futter);Reihe(11,"Stoff",punkt.stoff);
   }else if(labor==Hautseite){mark=0;Hautregler(x,y,a);}
   else Handversuch(x,y,a);
   u.Grund(x,y+390,a,1,Linie,.54f);
   for(int i=0;i<3;i++)if(u.Knopf(rate[i]+"×",x+i*61,y+416,55,38,zeitstufe==rate[i]))zeitstufe=rate[i];
   if(u.Knopf("Normalwerte",x+189,y+416,a-189,38)){
     if(held!=null){held.auflage.aktiv=true;held.auflage.kraft[0]=held.auflage.kraft[1]=.23f;}w.Normal();w.Normalstoff();w.last=.38f;k.Reset();zeitstufe=1;mark=0;
   }
   if(held!=null)held.stoffTest=mark;else g.stoffTest=mark;
   if(held!=null&&held.pflege.getrennt+held.kerben.Zahl>0)
     u.Wort($"Getrennte Bänder  {held.pflege.getrennt}    ·    Schnitte  {held.kerben.Zahl}",x,y+489,14,Gold);
   else u.Wort("Nur die Wetterzeit wird beschleunigt.",x,y+489,13,Grau);
 }
 partial void Handversuch(float x,float y,float a);
 partial void Stoffversuch(float x,float y,float a);
 partial void Schnitt(Ray r);
 partial void Versuchsreihe(float x,float y,float b){
   if(leiste==2)Stoffversuch(x,y,b);
   if(leiste==3)Labor(x,y,b);
   if(leiste==5)MuskelFenster(x,y,b);
 }
}
}
