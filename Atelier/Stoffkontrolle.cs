using UnityEngine;
using System;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Stoffkontrolle(){
   Bereit();ZumAtelier(1);
   foreach(int nr in new[]{1,0,2}){
     if(rolle!=nr)Modell(nr);
     var h=held;var p=h.pflege;var g=h.gewebe;var r=h.rig;
     leiste=2;versteckt=false;Ausschnitt(2,true);
     for(int i=0;i<5;i++)Rahmen(.034f,1440,900);
     yield return null;
     if(nr==1)Foto("Stofftest",1440,900);
     versteckt=true;
     foreach(int s in new[]{0,1}){
       p.Neu();var a=h.strick.seiten[s];var b=h.strick.seiten[1-s];
       // Full dress on one side, detached garters on the other.
       h.lagen[1]=s==0;h.lagen[2]=s==0;h.Anziehen();
       StartPflege(Pflege.Typ.Bund,s);
       int k=0;float aus=0,spitze=0,amZiel=0;
       var filme=new[]{.2f,1.05f,1.43f,2.13f,2.67f,3.141f,3.48f,4.4f};
       int ziel=0;
       using(var fotos=new Proben(314,384,4,2)){
         while(p.Beschaeftigt&&k++<260){
           if(k==39){
             float vor=p.t,bu=a.gleiten;Vector3 v=p.Griff(s);
             still=true;Rahmen(.044f,1440,900);still=false;
             Log($"Pause {nr} {s} · {Abs(p.t-vor)} / {(v-p.Griff(s)).magnitude*1000:F4} mm");
             Check(Abs(p.t-vor)<.00001f&&Abs(a.gleiten-bu)<.00001f,"Zeit läuft weiter");
           }
           Rahmen(1/24f,1440,900);
           aus=Max(aus,a.gleiten);spitze=Max(spitze,b.gleiten);
           if(a.griff>.98f)amZiel=Max(amZiel,p.abstand);
           if(ziel<filme.Length&&p.t>=filme[ziel]){
             yield return null;
             var q=r.Welt(s==0?"thigh_l":"thigh_r");
             PortraetBlick(q+Vector3.down*.087f,.09f,s==0?-.618f:.618f,.421f,18);
             fotos.Bild(cam,ziel);
             if(Flag("--messen")&&(ziel==2||ziel==3||ziel==4||ziel==5)){
                string prefix=$"Zug{nr}_{s}_{ziel}";MesseNetz(prefix);
                if(h.lagen[3]){
                  using(var w=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(report,prefix+".schleier")))){
                    foreach(int l in new[]{3,4}){
                      var m=h.gewebe.bahnen[l].mesh;
                      w.Write(m.vertexCount);
                      foreach(var pt in m.vertices){w.Write(pt.x);w.Write(pt.y);w.Write(pt.z);}
                    }
                  }
                }
                if(h.lagen[1]){
                  var pf=System.IO.Path.Combine(report,prefix+".front");
                  using(var w=new System.IO.BinaryWriter(System.IO.File.Create(pf))){
                    var m=h.gewebe.bahnen[0].mesh;
                    w.Write(m.vertexCount);
                    foreach(var pt in m.vertices){w.Write(pt.x);w.Write(pt.y);w.Write(pt.z);}
                    foreach(int l in m.triangles)w.Write(l);
                  }
                }
             }
             if(nr==1&&s==0&&ziel==3){
               using(var lage=new Proben(386,496,3,1)){
                 var m=r.Welt("thigh_l")*.423f+r.Welt("calf_l")*.577f;
                 PortraetBlick(m,.09f,-.618f,.315f,18);
                 lage.Bild(cam,0);
                 var st=h.strick.seiten[0].strumpf.ausgabe;
                 for(int f=0;f<5;f++)h.gewebe.bahnen[f].ausgabe.enabled=false;
                 lage.Bild(cam,1);
                 st.enabled=false;
                 lage.Bild(cam,2);st.enabled=true;
                 h.Anziehen();
                 lage.Sichern("Material");
               }
             }
             ++ziel;
           }else if(k%10==0)yield return null;
         }
         fotos.Sichern("Richten"+nr+s);
       }
       Log($"Richten {nr} {s} · {k} Bilder · {aus*1000:F2} zu {a.gleiten*1000:F2} mm · anderes Bein {spitze*1000:F2} mm · Griff {amZiel*1000:F2} mm · {p.versuche} erneut");
       Check(!p.Beschaeftigt&&aus>.029f&&a.gleiten<.013f&&spitze<.002f&&ziel==filme.Length,"Richten misslungen");
       if(Flag("--kurz"))break;
     }
     p.Neu();Faserprobe(false);
     SpielerPose("laufen");
     p.Beginne(Pflege.Typ.Bund,1);
     for(int k=0;k<37;k++)Rahmen(1/24f,1440,900);
     Check(p.belegt&&p.t==0&&p.Beschaeftigt,"Greift beim Laufen");
     SpielerPose("atelier");for(int k=0;k<8;k++)Rahmen(1/24f,1440,900);
     Check(!p.belegt&&p.t>.2f,"Hand nicht frei");
     p.Neu();
     Ausschnitt(2,true);Rahmen(1/24f,1440,900);
     yield return null;
     bool erfolgreich=false;
     foreach(int j in new[]{0,4,3,2,1}){
       var bahn=g.bahnen[j];
       var p0=bahn.p[bahn.w*RoundToInt(bahn.ny*.55f)+bahn.nx/2];
       var ziel=h.ort.TransformPoint(p0);
       var ray=new Ray(cam.transform.position,ziel-cam.transform.position);
       Schnitt(ray);
       foreach(var teil in g.bahnen)if(teil.spalte>=0)erfolgreich=true;
       if(erfolgreich)break;
     }
     Check(erfolgreich,"Keine freie Stoffbahn für den Testklick");
     for(int k=0;k<14;k++)Rahmen(.037f,1440,900);
     yield return null;
     Foto("Riss"+nr,884,1024);
     p.Neu();
     foreach(var b in g.bahnen)Check(b.spalte<0&&b.verbrannt==0,"Reset Bahn");
     if(Flag("--kurz"))break;
   }
   Log("Stofftest · Sitz, Seiten, Klick und neues Teststück OK");
   Application.Quit(0);
 }
}
}