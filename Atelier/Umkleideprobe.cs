using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// An- und Ausziehen als Handlung, abgelegte Stücke auf unebenem Boden, Falten aus der Haltung und
// verschiedene Stoffe unter demselben Windstoß. Bilder nur als Ganzkörperansicht.
public partial class Ablauf {
 static readonly int AnzugRand=Shader.PropertyToID("_Anzug"),FaltenWert=Shader.PropertyToID("_Falten");
 // Steine im Prüfboden: drei Kuppen vor der Figur.
 static float Prüfsteine(Vector3 q){float h=0;foreach(var s in new[]{new Vector3(.10f,.09f,.42f),new Vector3(-.22f,.06f,.30f),new Vector3(.02f,.12f,.75f)}){float d=new Vector2(q.x-s.x,q.z-s.z).magnitude/.17f;if(d<1)h=Max(h,s.y*Sqrt(1-d*d));}return h;}
 IEnumerator Umkleideprobe(){
   Bereit();ZumAtelier(1);
   foreach(int nr in Arg("--profil")!=null?new[]{int.Parse(Arg("--profil"))}:new[]{0,1,2}){
     if(rolle!=nr)Modell(nr);
     var h=held;var u=h.umkleide;h.pflege.automatik=false;h.pflege.Neu();System.Array.Fill(h.lagen,true);h.Anziehen();
     var altBoden=h.gewebe.boden;if(!Flag("--bilder"))h.gewebe.boden=Prüfsteine;Ausschnitt(2,true);
     for(int i=0;i<12;i++)Rahmen(1/30f,1440,900);
     for(int l=0;l<6;l++)Check(!u.Laeuft(l)&&u.AmBoden(l)==0,"Handlung ohne Absicht");
     float weg=0,sprung=0;var griff=new Vector3[2];int punkte=0;float tief=1,hoch=0,flug=0;
     foreach(int l in new[]{0,2,3,1,4}){
       // Ablegen: Zustand sofort, Stück fällt und liegt.
       h.lagen[l]=false;u.Wechsel();
       Check(u.AmBoden(l)>0,"Kein abgelegtes Stück "+l);Check(l==0||l==4||!h.gewebe.bahnen[l==1?0:l==2?1:3].ausgabe.enabled,"Ablegen "+l);
       var start=new Vector3[2];for(int s=0;s<2;s++)start[s]=griff[s]=h.pflege.Griff(s);
       for(int i=0;i<210&&!u.Ruht(l);i++){
         Rahmen(1/30f,1440,900);if(i%20==0)yield return null;
         for(int s=0;s<2;s++){var g=h.pflege.Griff(s);weg=Max(weg,(g-start[s]).magnitude);sprung=Max(sprung,(g-griff[s]).magnitude);griff[s]=g;}
         if(nr==0&&l==2&&i==12)Foto("Ablegen",900,1200);
       }
       Check(u.Ruht(l),"Abgelegtes kommt nicht zur Ruhe "+l);
       foreach(var a in u.Stuecke(l)){flug=Max(flug,a.Zeit);
         for(int i=0;i<a.Punkte;i++){var q=h.ort.InverseTransformPoint(a.Punkt(i));float d=q.y-h.gewebe.niveau-(h.gewebe.boden!=null?h.gewebe.boden(q):0);tief=Min(tief,d);hoch=Max(hoch,d);punkte++;}}
     }
     Check(tief>-.0005f,"Stoff im Stein "+tief);Check(hoch<.16f,"Stoff schwebt "+hoch);
     Check(weg>.12f,"Hände greifen nicht "+weg);Check(sprung<.13f,"Hand springt "+sprung);
 for(int i=0;i<6;i++)Rahmen(1/30f,1440,900);yield return null;Foto("Abgelegt"+nr,900,1200);
     // Ein Laden oder Reparieren darf nichts davon auslösen, bewusstes Anlegen hebt das Stück auf.
     var b=new MaterialPropertyBlock();int bilder=0;
     foreach(int l in new[]{4,1,3,2,0}){
       h.lagen[l]=true;u.Wechsel();Check(u.Laeuft(l)&&u.AmBoden(l)==0,"Anlegen "+l);
       var r=l==0?h.typ["Satinbahn.l"]:l==4?h.strick.seiten[0].strumpf.ausgabe:h.gewebe.bahnen[l==1?0:l==2?1:3].ausgabe;
       Check(r.enabled,"Stück beim Anlegen verborgen "+l);float vor=l<4?9:-9;
       for(int i=0;i<60&&u.Laeuft(l);i++){
         Rahmen(1/30f,1440,900);if(!u.Laeuft(l))break;r.GetPropertyBlock(b);var v=b.GetVector(AnzugRand);
         Check(v.z>.5f&&(l<4?v.x<=vor+1e-4f:v.x>=vor-1e-4f),"Rand läuft zurück "+l);vor=v.x;bilder++;
         if(nr==0&&l==2&&i==20)Foto("Anlegen",900,1200);
       }
       r.GetPropertyBlock(b);Check(!u.Laeuft(l)&&b.GetVector(AnzugRand)==Vector4.zero,"Rand bleibt stehen "+l);yield return null;
     }
     // Mitten im Anlegen wieder ablegen und schnelles Hin und Her.
     for(int i=0;i<8;i++){h.lagen[0]=!h.lagen[0];u.Wechsel();Rahmen(.05f,1440,900);}
     h.lagen[0]=true;h.Anziehen();for(int i=0;i<50;i++)Rahmen(1/30f,1440,900);
     Check(h.lagen[0]&&!u.Laeuft(0)&&u.AmBoden(0)==0,"Schneller Wechsel");
     h.gewebe.boden=altBoden;
     // Falten: im Stand fast keine, beim Beugen und Drehen deutlich, stetig über der Zeit.
     float ruhe=0,max=0,stufe=0;Vector4 letzt=default;bool da=false;
     foreach(string key in new[]{"ruhe","tango","studie","laufen"})for(int t=0;t<24;t++){
       h.Pose(key,t/24f,t==0?1:.3f,true,0);var f=h.stoff["satin"].GetVector(FaltenWert);float g=Abs(f.x)+Abs(f.y)+Abs(f.z);
       if(key=="ruhe")ruhe=Max(ruhe,g);else max=Max(max,g);if(da&&t>1)stufe=Max(stufe,(f-letzt).magnitude);letzt=f;da=true;}
     Check(max>ruhe+.15f,"Falten folgen der Haltung nicht "+ruhe+" "+max);
     // Gleicher Windstoß, verschiedene Stoffe: Tüll weicht weiter aus als die Schärpe, diese weiter als der Strumpf (0).
     h.Pose("ruhe",0,1,true,0);var wind=h.wetter.wind;float[] aus=new float[5];var weit=new Vector3[5][];
     h.wetter.wind=0;for(int i=0;i<60;i++)Rahmen(1/30f,1440,900);
     for(int j=0;j<5;j++)weit[j]=(Vector3[])h.gewebe.bahnen[j].p.Clone();
     h.wetter.wind=6;for(int i=0;i<45;i++)Rahmen(1/30f,1440,900);
     for(int j=0;j<5;j++){var q=h.gewebe.bahnen[j];for(int i=q.w*8;i<q.p.Length;i++)aus[j]+=(q.p[i]-weit[j][i]).magnitude/(q.p.Length-q.w*8);
       // Ausschlag je Bahnlänge: lange Bahnen schwingen immer weiter, der Stoff zeigt sich erst im Verhältnis.
       float lang=0;for(int y=1;y<=q.ny;y++)lang+=(q.ruhe[y*q.w+q.w/2]-q.ruhe[(y-1)*q.w+q.w/2]).magnitude;aus[j]/=Max(.1f,lang);}
     h.wetter.wind=wind;
     Check(aus[3]+aus[4]>1.05f*(aus[1]+aus[2]),"Tüll reagiert träger als Satin "+(aus[3]+aus[4])+" "+(aus[1]+aus[2]));
     Log($"Anprobe {nr} · Handweg {weg*100:F0} cm, größter Schritt {sprung*100:F1} cm · {punkte} Bodenpunkte, tiefster {tief*1000:F1} mm, höchster {hoch*1000:F0} mm, Fall {flug:F1} s · {bilder} Anlegebilder · Falten Stand {ruhe:F2}, Bewegung {max:F2}, größte Stufe {stufe:F2} · Wind je Länge Tüll {(aus[3]+aus[4])*50:F0} %, Satin {(aus[1]+aus[2])*50:F0} %, Schärpe {aus[0]*100:F0} %");
   }
   Log("Umkleideprobe OK");Application.Quit(0);
 }
}
}
