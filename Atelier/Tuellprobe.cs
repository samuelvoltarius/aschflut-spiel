using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Tuellprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    versteckt=true;
    foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;
       h.schnitt=1;h.farbe=1;h.amulet=false;h.ruecken=false;
       Faserprobe(true);Ausschnitt(1,true);
       for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
       yield return null;
       var net=h.pflege.innenhaut;
       for(int s=0;s<2;s++){
          float mx=-1;var a=Vector3.zero;var b=Vector3.zero;
          for(int i=0;i<net.Muster.Count;i++){
             var v=net.Muster[i];
             if(v.x*(s==0?1:-1)<.021f||Abs(v.x)>.153f||v.y<1.244f||v.y>1.405f||v.z<=mx)continue;
             mx=v.z;a=v;b=net.Punkt(i);
          }
          var seat=h.futter.Anker(s);var c=net.Ort(net.Suche(seat.x,seat.y,seat.z));
          // Freigegebene Sitzpunkte in Millimetern (|x|,y in Ruhekoordinaten, Seite 0 bei +x,
          // Seite 1 bei -x), unabhängig von den Produktionswerten; gleich Sichtschutz.cginc.
          var freimm=new[]{new Vector2(114.9f,1369.9f),new Vector2(115.0f,1365.0f),new Vector2(107.6f,1373.3f)}[h.id];
          float sollx=(s==0?1:-1)*freimm.x*.001f,solly=freimm.y*.001f;
          // Tiefe der vordersten nach außen zeigenden Dreiecksfläche (UV1) am freigegebenen x/y:
          // eigener Strahl entlang -z, keine Mittelung über mehrere Lagen. Nächster Stützpunkt nur zur Anzeige.
          float nahe=float.MaxValue;
          for(int i=0;i<net.Muster.Count;i++){
             var v=net.Muster[i];
             if((v.x>0)!=(s==0))continue;
             nahe=Min(nahe,(new Vector2(v.x,v.y)-new Vector2(sollx,solly)).sqrMagnitude);
          }
          var tris=net.kopie.triangles;var uv1=net.Muster;
          bool treffer=false;float zv=float.MinValue;int ti=0;float tb=0,tc=0;
          for(int i=0;i+2<tris.Length;i+=3){
             Vector3 p0=uv1[tris[i]],p1=uv1[tris[i+1]],p2=uv1[tris[i+2]];
             float ex=p1.x-p0.x,ey=p1.y-p0.y,fx=p2.x-p0.x,fy=p2.y-p0.y;
             float det=ex*fy-ey*fx;
             if(Abs(det)<1e-12f)continue;
             float dx=sollx-p0.x,dy=solly-p0.y;
             float bb=(dx*fy-dy*fx)/det,cc=(ex*dy-ey*dx)/det;
             const float eps=1e-4f;
             if(bb<-eps||cc<-eps||bb+cc>1+eps)continue;
             float z=p0.z+(p1.z-p0.z)*bb+(p2.z-p0.z)*cc;
             if(z>zv){zv=z;treffer=true;ti=i;tb=bb;tc=cc;}
          }
          Check(treffer,"Keine Stofffläche am freigegebenen Sitz");
          var refpos=new Vector3(sollx,solly,treffer?zv:0);
          var naht=treffer?net.Ort(new Stoffanker.Heft{j=tris[ti],k=tris[ti+1],l=tris[ti+2],b=tb,c=tc}):Vector3.zero;
          float delta=Abs(seat.x)-Abs(a.x);
          Log($"Anker {q}/{s} · Sitz {seat:F5} · Soll {refpos:F5} · Fläche {Sqrt(nahe)*1000:F2} mm · altes Tiefenmaximum {a:F5} · außen {delta*1000:F1} mm · Abweichung zur lokalen Form {(c-naht).magnitude*1000:F2} mm");
          Check(Abs(seat.x-sollx)<.0001f&&Abs(seat.y-solly)<.0001f,"Sitz x/y weicht vom freigegebenen Punkt ab (mm-Prüfung)");
          Check(Abs(seat.z-refpos.z)<.0018f,"Sitztiefe liegt nicht auf der lokalen Stofffläche");
          // Altes Fenster 33–51 mm stammt von der gelöschten Netzerzeugung: nur noch Protokoll, keine Bedingung.
          Check((c-naht).magnitude<.002f&&(refpos-seat).magnitude<.0018f,"Lokales Merkmal nicht getroffen");
       }
       void Blickpunkt(float yaw=0,float y=1.353f,float r=.238f,float z=.084f){
           PortraetBlick(h.ort.TransformPoint(new Vector3(0,y,z)),.033f,yaw,r);
       }
       foreach(int k in Flag("--auswahl")?new[]{1,3,6,0,2,4,5}:new[]{1}){
          h.schnitt=k;h.tuell=.285f;h.Anziehen();
          for(int i=0;i<3;i++)Rahmen(.032f,1440,900);
          yield return null;
          if(k==1){Blickpunkt();Foto("Tuell"+q,1050,900);}
          using(var b=new Proben(465,418,3,2)){
             int pos=0;
             foreach(var yaw in new[]{.023f,-.79f}){
               Blickpunkt(yaw);
               foreach(float d in new[]{.05f,.285f,1f}){
                 h.tuell=d;h.futter.Tick();b.Bild(cam,pos++);
               }
             }
             b.Sichern("Tuell"+q+"_"+k);
          }
          h.tuell=.285f;h.futter.Tick();
          if(k==1){
            using(var b=new Proben(392,400,4,2)){
               int pos=0;
               foreach(float y in new[]{1.35f,.986f})foreach(float yaw in new[]{.11f,-.72f,1.31f,2.966f}){
                 Blickpunkt(yaw,y,.252f,.018f);b.Bild(cam,pos++);
               }
               b.Sichern("Naehte"+q);
            }
          }
        }
        h.schnitt=1;h.tuell=.285f;h.Anziehen();
        if(Flag("--passform")){
            var d=h.schaden;
            h.pflege.Teststueck();h.Stoffdaten();
            using(var t=new Proben(416,393,3,2)){
               for(int row=0;row<2;row++){
                  if(row==1){
                     Check(d.Start(2)&&d.Start(3),"Beide Seiten in der Testpose");
                     for(int j=0;j<90;j++)d.Tick(.1f);
                     h.Stoffdaten();for(int j=0;j<16;j++)h.abdeckung.Tick(.1f);
                     Check(h.abdeckung.magie[0]>=.999f&&h.abdeckung.magie[1]>=.999f,"Schleier nach Abbrand");
                     Check(h.licht.x>=.999f&&h.licht.y>=.999f&&d.teile[2].Grad>=1&&d.teile[3].Grad>=1,"Licht nach Abbrand");
                  }
                  int pos=row*3;
                  foreach(float w in new[]{-.72f,.0f,.72f}){
                     Blickpunkt(w,1.35f,.304f,.033f);t.Bild(cam,pos++);
                     if(Flag("--gewebe")){
                        int found=0;
                        void Reste(Color[] c,int width,int height){
                           foreach(var k in c){
                              if(Abs(k.r-(33+Unten))<.01f&&k.b+1.25f>1.16f)found++;
                           }
                        }
                        Check(Textilpunkt(cam.ViewportPointToRay(new Vector3(.5f,.5f)),out _,Reste),"Materialprüfung nicht verfügbar");
                        Log($"Passform {q} Stand {row} bei {w:F2} · {found} Pixel oberes Tüllnetz");
                        Check(row==0?found>50:found==0,"Tüllreste nach Abbrand oder leeres Ausgangsbild");
                     }
                  }
               }
               t.Sichern("Passform"+q);
            }
            h.pflege.Teststueck();h.Stoffdaten();
            Check(h.licht.sqrMagnitude==0,"Teststück behält Licht");
        }
        using(var b=new Proben(452,400,3,2)){
          int pos=0;
          for(int n=0;n<3;n++){
             if(n>0)Check(h.pflege.BandAb(Pflege.Typ.Schulter,n-1),"Träger");
             for(int i=0;i<14;i++)Rahmen(.036f,1440,900);
             yield return null;
             foreach(float yaw in new[]{.043f,-.869f}){
                Blickpunkt(yaw);b.Bild(cam,(pos%2)*3+pos/2);pos++;
             }
          }
          b.Sichern("Bander"+q);
        }
        h.pflege.Teststueck();
    }
    ZumTitel();Log("Tüllprobe beendet");Application.Quit(0);
 }
}
}
