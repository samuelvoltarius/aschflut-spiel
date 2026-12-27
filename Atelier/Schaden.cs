using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Per article, not per material or colour. Slots 0..1 bodice, 2..5 inner
// dress, 6..7 stockings, 8..9 hair, 10..14 free cloth, 15..22 bindings.
[Serializable] public struct Brandstelle {
 public Vector3 ort;
 public Vector2 uv;
 public float eintrag,reichweite,welle,glut,treiber,temperatur,licht,loeschsperre,zeit;
 public int art;
 public bool Glimmt=>glut>.002f||treiber>0;
 public bool Leer=>art==0&&temperatur<=0&&loeschsperre<=0;
 public float Grad=>art==1?welle:0;
 public float Radius(int nr)=>welle*(reichweite>0?reichweite:Schaden.Groesse(nr));
 public Vector4 Kontakt(int nr)=>new Vector4(ort.x,ort.y,ort.z,Radius(nr));
 public void Aus(float sperre=1.6f){
   glut=treiber=temperatur=0;loeschsperre=sperre;
 }
}
// Units are chosen for the game's timescale. This is a reduced model for
// VFX and cloth response, not an engineering model of ignition or injury.
public sealed partial class Schaden:IDisposable {
 public const int Zahl=46;
 public readonly Spielerin h;
 public readonly Brandstelle[] teile=new Brandstelle[Zahl];
 public bool reaktion=true;
 public int ziel=-1;
 public float staerke;
 public readonly float[] naesse=new float[Zahl];
 readonly int[] zellen=new int[Zahl];
 bool alt;
 public bool Feuer=>staerke>.003f;
 const int Innen=2,Hinten=5,Bahn=10,Band=15;
 public static float Groesse(int id)=>id<4?.439f:id<6?.361f:id<8?.81f:id<10?.29f:id<15?1.32f:.152f;
 public static Vector3 Standard(int id){
    float s=(id&1)==0?1:-1;
    if(id<4)return new Vector3(s*.088f,1.406f,.147f);
    if(id<6)return new Vector3(.003f,.984f,id==4?.119f:-.153f);
    if(id<8)return new Vector3(.11f*s,.629f,.073f);
    if(id<10)return new Vector3(.093f*s,1.676f,-.049f);
    if(id<15){
       int nr=id-10;
       return nr==0?new Vector3(0,.614f,.17f):nr<3?
       new Vector3(s*.208f,.623f,-.161f):new Vector3(s*.277f,1.19f,.021f);
    }
    int g=(id-Band)/2;s=-s;
    return g==2?new Vector3(s*.266f,1.308f,.017f):g==3?new Vector3(s*.13f,1.121f,.08f):
           new Vector3(s*(g==0?.057f:.107f),1.467f,.086f);
 }
 Vector3 Mitte(int id){
    if(id<4)return h.futter.Anker(id%2);
    return new Vector3(0,.929f,id==4?.105f:-.151f);
 }
 public Schaden(Spielerin person){
    h=person;
    for(int i=0;i<Zahl;i++)zellen[i]=Raster(Standard(i));
    Anlegen();Aufnahme();
 }
 public bool Getragen(int i){
    if(i<0||i>=Zahl)return false;
    if(i<2)return h.lagen[0];
    if(i<4)return !h.lagen[0];
    if(i<6)return h.futter.unten;
    if(i<8)return h.lagen[4];
    if(i<10)return true;
    if(i<15)return h.lagen[h.gewebe.bahnen[i-Bahn].lage];
    return i>=Besatz?Vorhanden(i-Besatz):h.pflege.baender[i-Band].Sichtbar;
 }
 // Select the warm cell in the same authored coordinates as the shader.
 static int Raster(Vector3 p){
    int x=(FloorToInt(Atan2(p.x,p.z)*Klima.Breite/(2*PI))+Klima.Breite)%Klima.Breite;
    return x+Klima.Breite*Clamp(FloorToInt(p.y*Klima.Hoehe/1.86f),0,Klima.Hoehe-1);
 }
 public bool Start(int i,float kraft=1,Vector3? wo=null,Vector2? uv=null){
    if(!Getragen(i)||kraft<=0)return false;
    ref var f=ref teile[i];
    if(f.Grad>=1||f.Glimmt)return false;
    if(f.Grad==0){
      if(wo.HasValue&&wo.Value.sqrMagnitude<1e-10f)wo=null;
      f=new Brandstelle{ort=wo??(i>=Besatz?sitz[i-Besatz]:Standard(i)),uv=uv??new Vector2(.51f,.28f),art=1};
      if(i>=Besatz)f.reichweite=groesse[i-Besatz];
      if(i>=Bahn&&i<Band){
         var b=h.gewebe.bahnen[i-Bahn];
         b.feuerX=Clamp(RoundToInt(f.uv.x*b.nx),0,b.nx);
         b.feuerY=Clamp(RoundToInt(f.uv.y*b.ny),0,b.ny);
         Vector3 p=b.ruhe[b.feuerX+b.w*b.feuerY];
         f.ort=new Vector3(-p.x,p.y,p.z);
      }
    }
    f.art=1;f.eintrag=kraft;f.loeschsperre=0;f.treiber=Clamp(kraft,.1f,1.8f)*.84f;
    if(f.uv.x<=0&&i>=Band)f.uv.x=.5f;
    if(h.pflege.Beschaeftigt&&i>=Band&&i<Besatz&&h.pflege.angefasst==h.pflege.baender[i-Band])h.pflege.Abbruch();
    h.pflege.hinweis="Wärmeimpuls";
    return true;
 }
 public void Loeschen(){
   for(int i=0;i<Zahl;i++)if(!teile[i].Leer)teile[i].Aus();
   staerke=0;ziel=-1;
   h.pflege.hinweis="Gelöscht · Schaden bleibt";
   Uebertrage();
 }
 public void Ersetzen(bool alle){
    h.kerben.Neu(alle);
    for(int i=0;i<Zahl;i++){
       bool getragen=Getragen(i);
       if(i>=Band&&i<Band+8)getragen=((i-Band)/2) switch{0=>h.lagen[0],1=>!h.lagen[0],2=>h.lagen[3],_=>!h.lagen[0]&&!h.lagen[1]};
       if(alle||getragen&&i!=8&&i!=9)teile[i]=default;
    }
    Ende();
    if(alle){Weg();reaktion=true;}
    staerke=0;ziel=-1;alt=true;
    Uebertrage();
 }
 public void Laden(Brandstelle[] daten,int von=0,int n=Zahl){
    Array.Clear(teile,von,n);
    if(daten!=null&&(daten.Length==n||von==0&&n==Zahl&&daten.Length==Besatz))Array.Copy(daten,0,teile,von,daten.Length);
    staerke=0;ziel=-1;alt=true;
    Uebertrage();
 }
 public Brandstelle[] Merken(int von=0,int n=Zahl){
    var copy=new Brandstelle[n];Array.Copy(teile,von,copy,0,n);return copy;
 }
 public float Halt(int seite){
    int idx=h.lagen[0]?seite:seite+2;
    var b=h.pflege.baender[idx];var f=teile[idx];
    if(b.Abgehaengt||b.offen&&!b.knoten||b.asche>0||f.Grad>=1)return 0;
    return 1-SmoothStep(0,1,InverseLerp(.08f,.353f,f.Grad));
 }
 Vector4 schnittlicht;
 public void Tick(float dt,bool neu=false){
    // Solve with bounded timesteps so time dilation doesn't accelerate a burn.
    int n=Clamp(CeilToInt(dt*60),1,30);
    float d=Min(dt,.5f)/n;
    staerke=0;ziel=-1;
    var w=h.wetter;
    bool radiert=w.hitze>.51f&&w.abstand<.615f;
    bool aenderung=false;
    for(int i=0;i<Zahl;i++){
       ref Brandstelle f=ref teile[i];
       if(!radiert&&f.Leer)continue;
       if(!Getragen(i)){
          if(f.Glimmt)f.Aus();
          continue;
       }
       if(f.Grad>=1&&(f.licht>=1||i>Hinten&&i!=Besatz+17))continue;
       bool frei=i>=Bahn&&i<Band,haar=i==8||i==9;
       bool innen=(i>=2&&i<=5||i==17||i==18||i>=21&&i<Besatz);
       var z=h.klima.teile[f.art==0?zellen[i]:Raster(f.ort)];
       float nass=Clamp01(haar?h.klima.haar:innen?z.futter.voll:z.stoff.voll);
       naesse[i]=nass;
       var tuch=i>=Band&&i<Besatz?h.pflege.baender[i-Band].Material:
          i>=13&&i<15?w.Schleier:i==6||i==7?w.Strick:innen?w.Futter:w.Kleid;
       float dicke=haar?.74f:tuch.dicke;
       float dichte=i>=Band?1.58f:haar?.48f:i==10?1.06f:frei?.95f:1;
       float bezug=1/(dicke*dichte);
       float warm=radiert?Clamp01((z.waerme-.79f)*5.5f)*Clamp01((.615f-w.abstand)*4.56f):0;
       float kraft=(1-nass)*(1-nass)*(1-z.eis);
       for(int j=0;j<n&&d>0;j++){
          f.loeschsperre=Max(0,f.loeschsperre-d);
          if(f.Grad<1){
            float direkt=f.loeschsperre>0?0:warm*1.438f;
            float schub=f.treiber>0?4.13f:0;
            f.treiber=Max(0,f.treiber-d);
            float ein=(direkt+schub+f.glut*1.67f)*kraft/Sqrt(dicke);
            float ab=.91f+nass*2.9f+z.eis*4.5f+w.regen*2.15f;
            f.temperatur=Clamp(f.temperatur+(ein/ab-f.temperatur)*(1-Exp(-ab*d)),0,1.37f);
            if(f.temperatur<.001f&&ein<.001f)f.temperatur=0;
            if(f.art==0&&f.temperatur>=.6f){
               f.art=1;f.ort=i>=Besatz?sitz[i-Besatz]:Standard(i);if(i>=Besatz)f.reichweite=groesse[i-Besatz];f.uv=new Vector2(.51f,.28f);
               if(frei){
                 var b=h.gewebe.bahnen[i-Bahn];
                 b.feuerX=b.nx/2;b.feuerY=RoundToInt(b.ny*.28f);
               }
            }
            float zielGlut=SmoothStep(0,1,InverseLerp(.61f,1.019f,f.temperatur));
            if(nass>.625f||w.regen>.61f)zielGlut=0;
            f.glut=Lerp(f.glut,zielGlut,1-Exp(-d*(zielGlut>f.glut?9:6.8f)));
            if(f.glut<.001f&&zielGlut<.001f)f.glut=0;
            if(f.art==1){
              float tempo=i>=Besatz?.322f:i>=Band?.577f:haar?.137f:frei?.241f:i>=6?.144f:i<2?.169f:.209f;
              f.welle=Clamp01(f.welle+d*tempo*f.glut*(.21f+.79f*kraft)*bezug*(1+.013f*Min(12,w.wind)));
              f.zeit+=d;
              if(f.welle>=1)f.Aus(0);
            }
          }
          if((i<=Hinten||i==Besatz+17)&&f.art==1){
            float band=i<4?Futter.Radius:.026f;
            float grenze=Max(.003f,Vector3.Distance(Mitte(i==Besatz+17?(f.ort.z>=0?4:5):i),f.ort)-band);
            if(f.licht>0||f.Radius(i)>=grenze||f.Grad>=1)
               f.licht=Min(1,f.licht+d/1.89f);
          }
       }
       if(f.glut>staerke){staerke=f.glut;ziel=i;}
       if(f.art!=0)aenderung=true;
    }
    Vector4 ziellicht=h.kerben.Zahl>0?h.kerben.Lichtziel():Vector4.zero;
    if(ziellicht!=schnittlicht||neu){
       for(int j=0;j<4;j++)schnittlicht[j]=ziellicht[j]<=0?0:MoveTowards(schnittlicht[j],ziellicht[j],Min(.5f,dt)/1.31f);
       aenderung=true;
    }
    ausloesen=dt>0;
    if(aenderung||alt||radiert||neu)Uebertrage();
    ausloesen=false;
    Stand(dt);
 }
 void Uebertrage(){
   h.licht=Vector4.zero;h.feuer=Vector4.zero;
   bool any=false;
   for(int i=0;i<Zahl;i++)if(teile[i].art!=0&&Getragen(i)){
      any=true;
      var f=teile[i];
      if(i<6){
         int j=i<4?i%2:i-2;
         h.licht[j]=f.licht;h.feuer[j]=f.glut;
         if(i<4&&f.Grad>0){
            // The thread can fail before the burn reaches the protected area.
            float weg=f.Radius(i)-Vector3.Distance(Standard(Band+i),f.ort);
            if(!(i>=2&&h.schnitt==4)&&(weg>=-.008f||f.Grad>=1)){
                ref Brandstelle g=ref teile[Band+i];
                if(g.art==0)g=new Brandstelle{ort=Standard(Band+i),uv=new Vector2(.5f,.5f),art=1};
                g.welle=Max(g.welle,SmoothStep(0,1,InverseLerp(-.008f,.061f,weg)));
                if(f.Grad>=1){g.welle=1;g.Aus(0);}
            }
         }
      }else if(i>=Bahn&&i<Band){
         var b=h.gewebe.bahnen[i-Bahn];
         b.entzuendet=f.glut;b.verbrannt=f.Grad;
      }else if(i>=Besatz){
         if(i==Besatz+17){
            int j=f.ort.z>=0?2:3;h.licht[j]=Max(h.licht[j],f.licht);
            if(f.Grad>=1)h.licht[5-j]=Max(h.licht[5-j],f.licht);
         }
      }else if(i>=Band){
         var b=h.pflege.baender[i-Band];
         b.brennt=f.glut;b.asche=f.Grad;
         if(f.Grad>.001f){
           if(!b.offen){
             if(h.pflege.angefasst==b)h.pflege.Abbruch();
             b.Schneiden(f.uv.x);
           }else if(b.knoten){
             // Der Brand zerstört den Knoten, aber nicht die Lage des schon vorhandenen Schnitts.
             if(h.pflege.angefasst==b)h.pflege.Abbruch();
             b.knoten=false;b.gestrafft=0;
           }
         }
      }
   }
   h.licht=Vector4.Max(h.licht,schnittlicht);
   if(any||alt)Zeichnen();
   alt=any;
 }
 partial void Anlegen();
 partial void Zeichnen();
 partial void Weg();
 partial void Stand(float dt);
 partial void Schluss();
 public void Dispose(){AlarmAus();Schluss();}
}
}
