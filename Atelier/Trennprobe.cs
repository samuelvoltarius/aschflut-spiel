using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Trennprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    versteckt=true;
    foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;var d=h.schaden;var pf=h.pflege;
       pf.Teststueck();d.reaktion=false;pf.automatik=false;
       h.schnitt=1;h.amulet=false;h.ruecken=false;
       Faserprobe(true);Ausschnitt(1,true);
       for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
       yield return null;
       var ray=default(Ray);
       void Kamera(float y,float yaw,float r,float pitch=0){
           PortraetBlick(h.ort.TransformPoint(new Vector3(0,y,0)),pitch,yaw,r);
           ray=cam.ViewportPointToRay(new Vector3(.5f,.5f));
       }
       Ray Suche(string name,Vector3 ziel,int pfad=-1){
           float preis=float.PositiveInfinity;int n=0;var treffer=Vector2.zero;
           int[] ids=new int[AnzahlFaden];
           void Lesung(Color[] a,int w,int h){
              for(int j=w+1;j<a.Length-w-1;j++){
                 var c=a[j];if(c.r<32.8f||c.r>104.1f)continue;
                 int id=RoundToInt(c.r)-33;
                 if(id<0||id>=AnzahlFaden)continue;
                 ids[id]++;
                 var v=Fadenergebnis(c);if(pfad>=0?v.bahn!=pfad:v.name!=name)continue;
                 var p=v.bindung;
                 float e=pfad>=0?Vector2.SqrMagnitude(v.uv-new Vector2(ziel.x,ziel.y)):(p-ziel).sqrMagnitude;
                 if(Abs(a[j-1].r-c.r)>.01f||Abs(a[j+1].r-c.r)>.01f||Abs(a[j-w].r-c.r)>.01f||Abs(a[j+w].r-c.r)>.01f)e+=.0001f;
                 n++;if(e>=preis)continue;
                 treffer=new Vector2((j%w+.5f)/w,(j/w+.5f)/h);preis=e;
              }
           }
           Check(Textilpunkt(ray,out _,Lesung),"Auswahlpuffer");
           if(n==0)Log("Sichtbare Flächen "+string.Join(" ",ids));
           Check(n>0,"Kein Stoffpunkt für "+name);
           var z=cam.ViewportPointToRay(treffer);
           Check(Textilpunkt(z,out var hit)&&(pfad<0?hit.name==name:hit.bahn==pfad),"Falsches Ziel "+name);
           Log($"Treffer {q} · {name} · {hit.bindung:F4} · {n} px · Abweichung {Sqrt(preis):F4}");
           return z;
       }
       void Schneide(string name,Vector3 ziel,int licht=-1){
           int start=h.kerben.Zahl;var z=Suche(name,ziel);stoffSeiteTab=0;
           Schnitt(z);
           Check(h.kerben.Zahl==start+1,"Schnitt fehlt "+name);
           Check(Textilpunkt(z,out var nachher)&&nachher.name!=name,"Selber Faden bleibt stehen "+name);
           if(licht>=0){
              for(int j=0;j<44;j++)d.Tick(.04f);
              h.Stoffdaten();
              for(int j=0;j<4;j++)Check(Abs(h.licht[j]-(licht==j?1:0))<.001f,"Falsches Licht "+name+" "+h.licht);
           }
       }
       for(int i=0;i<2;i++){
          Kamera(1.34f,i==0?-.37f:.48f,.256f);
          Schneide("Garnitur",h.futter.Anker(i),i);
          Check(!pf.baender[2].offen&&!pf.baender[3].offen,"Träger ohne Treffer getrennt");
          pf.Teststueck();h.Anziehen();
          yield return null;
       }
       for(int s=0;s<2;s++){
          Kamera(.923f,s==0?-.128f:PI-.176f,.247f);
          Schneide("Garnitur",new Vector3(.006f,.947f,s==0?.113f:-.148f),2+s);
          pf.Teststueck();h.Anziehen();yield return null;
       }
       Kamera(.886f,.05f,.221f,-.314f);
       Schneide("Steg",new Vector3(.003f,.882f,.086f),2);
       pf.Teststueck();h.Anziehen();yield return null;
       Kamera(1.678f,-2.729f,.323f);
       var haar=Suche("Haare",new Vector3(.048f,1.661f,-.051f));stoffSeiteTab=2;Schnitt(haar);
       Check(d.teile[8].Glimmt!=d.teile[9].Glimmt,"Haarbrand nicht einseitig");
       for(int j=0;j<50;j++)d.Tick(.036f);
       Check(d.teile[8].Grad+d.teile[9].Grad>.04f,"Keine Reaktion der Haare");
       d.FrisurNeu();d.Loeschen();
       Faserprobe(false);pf.Teststueck();
       for(int i=0;i<7;i++)Rahmen(.036f,1440,900);
       yield return null;
       // Historical ray: a grazing cut. Check it independently, against
       // the actual measured half-width rather than a fixed role/side.
       Kamera(1.16f,.049f,.68f);
       Schneide("Satinbahn.l",new Vector3(.074f,1.339f,.16f));
       var k=h.kerben.Merken(false)[0];var m=h.futter.Anker(0);
       float dmin=100;
       for(int j=-640;j<=640;j++){
          float u=j/640f;var rel=k.punkt+u*k.laenge*k.achse-m;
          rel.z*=.788f;
          dmin=Min(dmin,rel.magnitude-k.weite*Sqrt(1-Abs(u))-Futter.Radius);
       }
       Log($"Rand {q} · {Daten.Namen[h.id]} · Abstand {dmin*1000:F3} mm · Achse {k.achse:F4} · Auslösung {h.kerben.Lichtziel().x}");
       Check(Abs(Kerben.Rand(k,m)-dmin)<.00002f&&h.kerben.Lichtziel().x==(dmin<=.0016f?1:0),"Satinbahn am Rand");
       k.punkt=m+Vector3.up*(Futter.Radius+k.weite+.0022f);k.achse=Vector3.right;
       Check(!Kerben.Beruehrt(k,m),"Schnitt außerhalb");
       k.punkt-=Vector3.up*.003f;
       Check(Kerben.Beruehrt(k,m),"Schnitt am Saum");
       pf.Teststueck();h.Anziehen();
       for(int i=1;i>=0;i--){
          Kamera(1.34f,i==0?-.308f:.331f,.339f);
          Schneide(i==0?"Satinbahn.l":"Satinbahn.r",h.futter.Anker(i),i);
          if(i==1){pf.Teststueck();h.Anziehen();yield return null;}
       }
       Kamera(1.16f,.049f,.68f);
       Schneide("Gürtel",new Vector3(-.057f,1.06f,.135f));
       Check(!h.kerben.Gezeichnet("Satinbahn.r")&&!h.kerben.Gezeichnet("Hüftgurt.l"),"Unbeteiligtes Kleidungsstück");
       for(int j=0;j<3;j++)Check(Schneiden(4,.525f,.281f),"Mehrfachriss");
       Check(h.gewebe.bahnen[4].kerben.Count==3&&h.gewebe.bahnen[3].kerben.Count==0,"Falscher Ärmel");
       pf.Teststueck();h.Anziehen();
       Check(h.kerben.Zahl==0,"Alte Schnitte");
       yield return null;
    }
    ZumTitel();Log("Trennprobe bestanden");Application.Quit(0);
 }
}
}
