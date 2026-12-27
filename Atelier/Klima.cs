using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A game model in normalized units. External water and sweat keep their
// provenance even when liquid migrates between skin, lining and shell.
[Serializable] public sealed class Tuch {
 public float dicke=1,spannung=1,dichte=1,reibung=1;
 public void Wie(Tuch t){dicke=t.dicke;spannung=t.spannung;dichte=t.dichte;reibung=t.reibung;}
 public Vector4 Kennung(int modus)=>new Vector4(dicke,spannung,dichte,modus);
 public void Normal(){dicke=spannung=dichte=reibung=1;}
 public bool Gueltig=>dicke>=.339f&&dicke<=2.401f&&spannung>=.209f&&spannung<=2.711f&&
     dichte>=.299f&&dichte<=1.351f&&reibung>=.079f&&reibung<=2.401f;
}
[Serializable] public sealed class Wetter {
 // Preserve one common setting from older JSON, then maintain each of the
 // four fabrics independently. Wetness, heat and damage never follow a slider.
 public Tuch[] lagen;
 public Tuch Stoff(int i){
    if(lagen==null||lagen.Length!=4){
       lagen=new Tuch[4];
       var basis=new Tuch{dicke=dicke,spannung=spannung,dichte=dichte};
       if(!basis.Gueltig)basis.Normal();
       for(int a=0;a<4;a++){lagen[a]=new Tuch();lagen[a].Wie(basis);}
    }
    if(lagen[i]==null||!lagen[i].Gueltig)lagen[i]=new Tuch();
    return lagen[i];
 }
 public Tuch Kleid=>Stoff(0);
 public Tuch Schleier=>Stoff(1);
 public Tuch Futter=>Stoff(2);
 public Tuch Strick=>Stoff(3);
 public void Normalstoff(){
   dicke=spannung=dichte=1;
   for(int i=0;i<4;i++)Stoff(i).Normal();
 }
 public Tuch Auswahl(int art)=>art==21||art==23?Futter:art==16?Schleier:art==17||art==18?Strick:Kleid;
 [NonSerialized]public int getragen=-1;
 public void Ebenen(bool[] schicht){
    getragen=0;
    for(int i=0;i<schicht.Length;i++)if(schicht[i])getragen|=1<<i;
    bedeckt=(getragen&15)!=0;
 }
 // Approximation of area covered by each layer. Where tissues do not
 // overlap, a bare leg must not have to wet an imaginary skirt first.
 internal int Lage(int x,int y){
    if(getragen<0)return bedeckt&&y<10&&y>0?0:-1;
    if(y>=10)return -1;
    int a=x<6?x:11-x;
    if(y<6&&(getragen&16)!=0&&a<2)return 3;
    if(a==2&&y>=2&&(getragen&8)!=0)return 1;
    if(y<5&&(getragen&16)!=0&&a<=3)return 3;
    if(a>2&&y<8&&(getragen&4)!=0)return 0;
    if(y<8&&(getragen&2)!=0&&(a==0||y>=6))return 0;
    return y>=7&&(getragen&1)!=0?0:-1;
 }
 public float temperatur=19,feuchte=.49f,wind=1.15f,regen,hitze,winkel=-90,hoehe=1.14f,abstand=1.03f,sonne;
 [NonSerialized]public float wasser=-100;
 public float last=.38f,anstrengung=-1,schweiss=-1;
 public float dicke=1,spannung=1,dichte=1;
 public bool bedeckt=true,innen=true;
 public void Normal(){temperatur=19;feuchte=.49f;wind=1.15f;regen=hitze=sonne=0;anstrengung=schweiss=-1;}
}
public sealed class Klima:IDisposable {
 public const int Breite=12,Hoehe=12,N=Breite*Hoehe;
 public sealed class Feld {
  public float aussen,innen;
  public float voll=>aussen+innen;
  public void Add(float n,float fraction){
   n=Clamp(n,0,Max(0,1-voll));fraction=Clamp01(fraction);aussen+=n*(1-fraction);innen+=n*fraction;
  }
  public void Ab(float n){
   var f=Clamp01(1-n/Max(.00001f,voll));aussen*=f;innen*=f;
  }
  public void Gib(Feld to,float n){
   n=Min(Max(0,n),Max(0,Min(voll,1-to.voll)));if(n<=0)return;
   to.Add(n,innen/Max(voll,.00001f));Ab(n);
  }
  public void Leeren(){aussen=innen=0;}
 }
 public sealed class Zelle {
  public Feld haut=new Feld(),futter=new Feld(),stoff=new Feld();
  public float eis,waerme,schweiss,regen,einfall;
 }
 public readonly Zelle[] teile=new Zelle[N];
 readonly Color[] pixel=new Color[N],ursprung=new Color[N];
 public readonly Texture2D film,quelle;
 public float last=12,rate,haut,futter,stoff,regen,schweiss,haar,eis,bewegung,hitze,ablauf,tropf,schweissMenge,aufwand;
 public float links,rechts,vorn,hinten;
 public int revision;
 float bis;
 public Klima(){
  for(int i=0;i<N;i++)teile[i]=new Zelle();
  film=Karte("Wasser je Lage");quelle=Karte("Schweiß je Lage");Aktualisiere();
 }
 static Texture2D Karte(string name){
  var map=new Texture2D(Breite,Hoehe,TextureFormat.RGBAHalf,false,true){name=name,filterMode=FilterMode.Bilinear};
  map.wrapModeU=TextureWrapMode.Repeat;map.wrapModeV=TextureWrapMode.Clamp;return map;
 }
 public void Reset(float aussen=0,float innen=0){
  foreach(var z in teile){
   z.haut.Leeren();z.futter.Leeren();z.stoff.Leeren();z.eis=z.schweiss=z.waerme=z.regen=z.einfall=0;
   z.haut.Add(aussen,0);z.futter.Add(aussen,0);z.stoff.Add(aussen,0);z.haut.Add(innen,1);
  }
  last=12;rate=schweissMenge=aufwand=bewegung=hitze=ablauf=tropf=0;haar=aussen;bis=0;Aktualisiere();
 }
 static float Zone(int x,int y){
  float side=Abs(Sin((x+.5f)*2*PI/Breite)),front=Cos((x+.5f)*2*PI/Breite);
  if(y>=11)return .99f+.32f*front;
  if(y==10)return 1.17f-.22f*front;
  if(y==8||y==9)return 1.12f+.37f*side-.21f*front;
  if(y==6||y==7)return .92f-.24f*front;
  if(y<=1)return .39f;
  return .54f;
 }
 static void Kontakt(Feld a,Feld b,float f){
  float d=(a.voll-b.voll)*f;
  if(d>0)a.Gib(b,d);else b.Gib(a,-d);
 }
 // Water from a passing crest. Incoming direction is local to the wearer
 // in the same angular convention as the rain/heat texture. No change to sweat.
 public void Schwall(Wetter w,Vector3 seite,float hoch){
    float yaw=Atan2(-seite.x,seite.z);
    for(int y=0;y<Hoehe;y++){
       float h=(y+.5f)*1.86f/Hoehe;
       float anteil=1-SmoothStep(0,1,InverseLerp(hoch*.7f,hoch*1.52f,h));
       if(anteil<=0)continue;
       for(int x=0;x<Breite;x++){
          float a=2*PI*(x+.5f)/Breite;
          var z=teile[y*Breite+x];
          float menge=anteil*(.31f+.64f*Pow(.5f+.5f*Cos(a-yaw),2));
          float innen=w.innen&&y>=4&&y<10?1:0;
          bool ober=w.Lage(x,y)>=0;
          if(ober)z.stoff.Add(menge,0);
          if(innen>0)z.futter.Add(menge*(ober?.18f:1),0);
          z.haut.Add(menge*(ober?.16f:innen>0?.46f:1f),0);
       }
    }
    Aktualisiere();
 }
 public float Anteil(Wetter w,int nr){
   if(nr==2)return futter;
   float sum=0;int zahl=0;
   for(int i=0;i<N;i++)if(w.Lage(i%Breite,i/Breite)==nr){
     sum+=teile[i].stoff.voll;zahl++;
   }
   return zahl==0?0:sum/zahl;
 }
 public void Schritt(float dt,Wetter w,float arbeit,float yaw=0){
  if(dt<=0)return;
  // Limit each integration interval so identical presets work at low frame rates.
  while(dt>.000001f){float d=Min(dt,1/24f);Rechne(d,w,arbeit,yaw);dt-=d;bis-=d;}
  Aktualisiere(bis<=0);
  if(bis<=0)bis=1/25f;
 }
 void Rechne(float dt,Wetter w,float arbeit,float yaw){
  float act=Clamp01(w.anstrengung>=0?w.anstrengung:arbeit);
  aufwand=Lerp(aufwand,act,1-Exp(-dt*(act>aufwand?2.45f:1.04f)));
  float air=Max(0,w.wind)+aufwand*1.1f;
  float humidity=Clamp01(w.feuchte);
  float chill=Min(.28f,air*.014f*(1-humidity)*1.8f);
  float warm=w.hitze/(.39f+w.abstand*w.abstand);
  var kleid=w.Kleid;var schleier=w.Schleier;var strick=w.Strick;var unter=w.Futter;
  float isolation=(w.bedeckt?.069f:.012f)*kleid.dicke;
  if(w.getragen>=0){
    isolation=.005f+.007f*unter.dicke;
    if((w.getragen&3)!=0)isolation+=.028f*kleid.dicke;
    if((w.getragen&4)!=0)isolation+=.009f*kleid.dicke;
    if((w.getragen&8)!=0)isolation+=.006f*schleier.dicke;
    if((w.getragen&16)!=0)isolation+=.014f*strick.dicke;
  }
  float target=Clamp01(.052f+.019f*(w.temperatur-19)+.13f*(humidity-.45f)+
     .154f*w.sonne+isolation+aufwand*(.728f+.26f*w.last)+.35f*warm-chill-.075f*haut*(1-humidity)-.083f*w.regen);
  last=Lerp(last,100*target,1-Exp(-dt/(target*100>last?16.8f:26f)));
  float t=Clamp01((last-30)/70);
  rate=w.schweiss>=0?Clamp01(w.schweiss):t*(1.55f-.55f*t);
  schweissMenge+=dt*rate;
  float decay=Max(.065f,1.08f-humidity)*(.27f+.088f*air)*Clamp(.79f+(w.temperatur-15)*.024f,.14f,2);
  bewegung+=dt*(.24f+.34f*aufwand+air*.036f);
  // The skin and cloth share the authoring convention (positive X is actor left).
  float k=Deg2Rad*(yaw-w.winkel);
  hitze=0;ablauf=0;
  for(int y=0;y<Hoehe;y++)for(int x=0;x<Breite;x++){
   int idx=x+y*Breite;
   var z=teile[idx];
   float h=(y+.5f)*1.86f/Hoehe;
   float a=2*PI*(x+.5f)/Breite;
   float heat=warm*(.032f+.968f*Pow(Clamp01(.54f+.46f*Cos(a-k)),1.68f))/(1+4.8f*(h-w.hoehe)*(h-w.hoehe));
   z.einfall=heat;z.waerme=Clamp01(heat);hitze=Max(hitze,z.waerme);
   float exposed=Clamp01(.5f+.18f*Cos(a-.39f)+.29f*h);
   float ein=Clamp01(w.regen)*exposed*.32f*dt;
   int lage=w.Lage(x,y);
   bool shell=lage>=0;
   var ober=lage==3?strick:lage==1?schleier:kleid;
   bool liner=w.innen&&y<10&&y>3;
   var ext=shell?z.stoff:liner?z.futter:z.haut;
   ext.Add(ein,0);
   if(w.wasser>-.08f&&h<w.wasser+.155f){
      float wasser=dt*Clamp01((w.wasser+.155f-h)*9.1f);
      ext.Add(wasser*3.1f,0);z.haut.Add(wasser*1.11f,0);
      if(shell)z.stoff.Add(wasser*1.45f,0);
      if(liner)z.futter.Add(wasser*.78f,0);
   }
   z.schweiss=rate*Zone(x,y);
   z.haut.Add(dt*z.schweiss*.118f,1);
   float temp=w.temperatur+heat*49+.21f*(last-13);
   float frost=temp<-1?Clamp01(-temp*.115f):0;
   z.eis=Lerp(z.eis,frost*ext.voll,1-Exp(-dt*(.197f+heat)));
   float contact=dt*(1-.9f*z.eis);
   if(liner)Kontakt(z.haut,z.futter,contact*(.26f+unter.spannung*.245f+.31f*aufwand)/unter.dicke);
   if(shell)Kontakt(liner?z.futter:z.haut,z.stoff,contact*(.26f+ober.spannung*.245f+.31f*aufwand)*.68f/ober.dicke);
   float dry=(decay+heat*.86f)*(1-.89f*z.eis)*dt;
   z.haut.Ab(dry*(shell?.012f:liner?.023f:.056f)*Min(1,z.haut.voll*6));
   z.futter.Ab(dry*(shell?.019f:.048f)*Min(1,z.futter.voll*6)/unter.dicke);
   z.stoff.Ab(dry*.072f*Min(1,z.stoff.voll*6)/ober.dicke);
   float run=dt*Max(0,ext.voll-(shell?.73f:.39f))*(1-z.eis)*1.67f;
   if(y>0){
    var below=teile[idx-Breite];
    int weiter=w.Lage(x,y-1);
    // Flow leaving a textile edge meets the next real layer.
    var ziel=shell&&weiter>=0?below.stoff:(shell||liner)&&w.innen&&y>4&&y<=10?below.futter:below.haut;
    ext.Gib(ziel,run*.73f);
    if(shell&&z.haut.voll>.51f)z.haut.Gib(below.haut,dt*(z.haut.voll-.51f)*.83f);
   }
   float free=y==0?run:run*.27f;
   ext.Ab(free);ablauf+=free;
  }
  tropf+=ablauf;
  haar=Clamp01(haar+dt*((w.regen*.26f+.029f*rate)*(1-haar)-(.117f*decay+warm*.077f)*haar));
 }
 public void Aktualisiere(bool sichtbar=true){
  haut=futter=stoff=regen=schweiss=eis=links=rechts=vorn=hinten=0;
  for(int i=0;i<N;i++){
   var z=teile[i];
   pixel[i]=new Color(z.haut.voll,z.futter.voll,z.stoff.voll,z.eis);
   ursprung[i]=new Color(z.haut.innen,z.futter.innen,z.stoff.innen,z.waerme);
   haut+=z.haut.voll/N;futter+=z.futter.voll/N;stoff+=z.stoff.voll/N;eis+=z.eis/N;
   regen+=(z.haut.aussen+z.futter.aussen+z.stoff.aussen)/(3*N);
   schweiss+=(z.haut.innen+z.futter.innen+z.stoff.innen)/(3*N);
   float s=(z.haut.voll+z.futter.voll+z.stoff.voll)*2/(3*N);
   if(i%Breite<Breite/2)links+=s;else rechts+=s;
   if(i%Breite<Breite/4||i%Breite>=3*Breite/4)vorn+=s;else hinten+=s;
  }
  if(!sichtbar)return;
  film.SetPixels(pixel);quelle.SetPixels(ursprung);film.Apply(false);quelle.Apply(false);revision++;
 }
 public void Dispose(){Daten.Entferne(film);Daten.Entferne(quelle);}
}
}
