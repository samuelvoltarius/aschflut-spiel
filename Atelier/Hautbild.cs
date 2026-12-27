using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A visual, time-dependent response in authored material coordinates.
// Durations below are game time, not clinical or therapeutic values.
public sealed class Hautbild {
 public const int Limit=12;
 public enum Art { Schnitt,Prellung,Brand }
 [Serializable]public struct Spur {
   public Vector3 punkt;
   public int art;
   public float winkel,gewicht,alter,breite;
   public float Dauer=>art==0?212:art==1?268:153;
   public bool Gueltig=>art>=0&&art<3&&punkt.sqrMagnitude<5&&punkt.y>=0&&punkt.y<1.88f&&
      gewicht>0&&gewicht<=1&&breite>0&&breite<.12f&&Abs(winkel)<=PI&&alter>=0&&alter<Dauer;
 }
 [Serializable]public sealed class Befund {
   public Spur[] flecken;
   public float kalt,warm,aktiv,zeit;
 }
 readonly Spur[] flecken=new Spur[Limit];
 readonly Vector4[] orte=new Vector4[Limit],wirkung=new Vector4[Limit];
 public int Zahl{get;private set;}
 public float kalt{get;private set;}
 public float warm{get;private set;}
 public float aktiv{get;private set;}
 public float zeit{get;private set;}
 public float wackeln{get;private set;}
 public Spur this[int i]=>flecken[i];
 public Befund Stand(){
    var kopie=new Spur[Zahl];Array.Copy(flecken,kopie,Zahl);
    return new Befund{flecken=kopie,kalt=kalt,warm=warm,aktiv=aktiv,zeit=zeit};
 }
 public void Laden(Befund s){
    Leeren();kalt=warm=aktiv=zeit=0;
    if(s==null)return;
    float F(float v,float max=1)=>v>0&&v<=max?v:0;
    kalt=F(s.kalt);warm=F(s.warm);aktiv=F(s.aktiv);zeit=F(s.zeit,3600);
    if(s.flecken==null)return;
    foreach(var f in s.flecken)if(f.Gueltig&&Zahl<Limit)flecken[Zahl++]=f;
 }
 public void Leeren(){Zahl=0;}
 public void Heilen(float sek){
    if(sek<=0)return;
    int pos=0;
    for(int j=0;j<Zahl;j++){
       var p=flecken[j];p.alter+=sek;
       if(p.alter<p.Dauer)flecken[pos++]=p;
    }
    Zahl=pos;
 }
 public void Stelle(Art art,Vector3 ort,float staerke,float winkel=.39f,float radius=0,bool frisch=true){
    if(staerke<.001f)return;
    float g=Clamp01(staerke);
    if(radius<=0)radius=(art==Art.Brand?.059f:art==Art.Prellung?.047f:.051f)*(.66f+.48f*g);
    var neu=new Spur{art=(int)art,punkt=ort,winkel=winkel,gewicht=g,breite=radius};
    if(!neu.Gueltig)return;
    int index=Zahl;
    float alt=-1;
    for(int j=0;j<Zahl;j++){
       var p=flecken[j];
       if(p.art==neu.art&&(p.punkt-ort).sqrMagnitude<.000384f){
          neu.gewicht=Max(p.gewicht,g);neu.breite=Max(p.breite,radius);
          neu.winkel=p.winkel;neu.punkt=p.punkt;
          if(!frisch&&p.alter<.37f)neu.alter=p.alter;
          index=j;break;
       }
       if(Zahl==Limit){
          float wert=p.alter/p.Dauer+.3f*(1-p.gewicht);
          if(wert>alt){alt=wert;index=j;}
       }
    }
    flecken[index]=neu;if(index==Zahl)Zahl++;
 }
 public void Probe(Art art,int region,int seite,float staerke){
    float s=seite==0?1:-1;
    Vector3 ort=region==0?new Vector3(.045f*s,1.674f,.108f):
                region==1?new Vector3(.224f*s,1.411f,.05f):
                region==2?new Vector3(.287f*s,1.34f,.045f):
                new Vector3(.352f*s,1.268f,.055f);
    Stelle(art,ort,staerke,(region==1?-.61f:.43f)*s,
           (region==0?.026f:.051f)*(.72f+.34f*staerke));
 }
 public void Treffer(string typ,int seite,float anteil,Vector3 punkt){
    if(anteil<=0)return;
    var art=typ=="pool"||typ=="funke"||typ=="ray"?Art.Brand:
        typ=="swing"||typ=="hit"||typ=="arc"?Art.Schnitt:Art.Prellung;
    float staerke=Clamp(.24f+anteil*2.7f,.22f,1);
    float winkel=typ=="arc"?-.86f:typ=="rush"?.16f:.46f;
    if(punkt==Vector3.zero){Probe(art,2,seite,staerke);return;}
    Stelle(art,punkt,staerke,seite==0?winkel:-winkel,punkt.y>1.564f?.023f:0);
 }
 public void Hitze(Schaden d,float dt){
    if(d==null||dt<=0||!d.Feuer)return;
    for(int i=0;i<Schaden.Zahl;i++){
       var f=d.teile[i];
       if(!f.Glimmt||f.zeit<.14f||f.Grad<.019f||f.art!=1||!d.Getragen(i))continue;
       // Heat reaches skin adjacent to a tight contact, not suspended
       // train panels, shoe soles or ornamental ribbons at a distance.
       float dose=Clamp01((f.zeit-.12f)*.58f)*(.7f+.27f*f.glut);
       var p=f.ort;
       if(i==8||i==9)p=new Vector3(i==8?.069f:-.069f,1.704f,.034f);
       else if(i>=10&&i<15||i>=21)continue;
       else if(i>=15&&i<=20&&p.y>1.396f)
          p=new Vector3(((i-15)%2==0?1:-1)*.095f,1.44f,.083f);
       Stelle(Art.Brand,p,dose,.42f,.025f+.045f*dose,false);
    }
 }
 public void Tick(float dt,float tempo,Klima k,Wetter w){
    if(dt<=0||dt>.4f)return;
    zeit=Repeat(zeit+dt,3600);Heilen(dt);
    float d=Min(3,dt*tempo);
    float luft=Clamp01((16-w.temperatur)*.038f);
    float zielKalt=Clamp01(luft*(.72f+.22f*k.haut+.028f*w.wind)+.27f*k.eis+.073f*k.haut-
        .16f*k.aufwand-.31f*k.hitze);
    float zielWarm=Clamp01((k.last-22)/65f+.13f*k.aufwand+.082f*w.sonne);
    kalt=Lerp(kalt,zielKalt,1-Exp(-d*(zielKalt>kalt?.61f:.29f)));
    warm=Lerp(warm,zielWarm*(1-.83f*kalt),1-Exp(-d*(zielWarm>warm?.45f:.21f)));
    aktiv=Lerp(aktiv,k.aufwand,1-Exp(-d*.79f));
 }
 public void Haltung(Skelett r,bool frei){
    wackeln=0;
    if(kalt<.05f||!frei)return;
    float f=SmoothStep(0,1,InverseLerp(.16f,.93f,kalt));
    float impuls=Clamp01(.34f+.42f*Sin(4.41f*zeit)+.24f*Sin(2.07f*zeit+.9f));
    float z=(Sin(zeit*47.7f)+.53f*Sin(zeit*69.21f+1.12f))*(.2f+.8f*impuls)*f;
    wackeln=z;
    void Dreh(string name,float a,float b,float c){
       if(r.mass.nr.TryGetValue(name,out var j))r.DreheUm(j,Quaternion.Euler(a,b,c));
    }
    Dreh("spine_03",2.4f*f+.51f*z,.26f*z,.37f*z);
    Dreh("clavicle_l",-.62f*z,2.4f*f,-3.81f*f-.72f*z);
    Dreh("clavicle_r",.49f*z,-2.36f*f,3.54f*f+.88f*z);
    Dreh("neck_01",1.56f*f-.47f*z,-.29f*z,.23f*z);
    Dreh("head",-1.02f*f+.17f*z,.18f*z,-.29f*z);
 }
 static readonly int Ort=Shader.PropertyToID("_Spurort"),ArtId=Shader.PropertyToID("_Spurart"),
       Anzahl=Shader.PropertyToID("_Spurenzahl"),Blut=Shader.PropertyToID("_Kreislauf");
 public void Binden(Material m){
    m.SetVector(Blut,new Vector4(warm,kalt,aktiv,wackeln));
    m.SetInt(Anzahl,Zahl);
    if(Zahl==0)return;
    for(int j=0;j<Zahl;j++){
       var p=flecken[j];
       orte[j]=new Vector4(p.punkt.x,p.punkt.y,p.punkt.z,p.breite);
       wirkung[j]=new Vector4(p.art,p.gewicht,p.winkel,p.alter/p.Dauer);
    }
    m.SetVectorArray(Ort,orte);m.SetVectorArray(ArtId,wirkung);
 }
}
}
