using UnityEngine;
using System;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Brandprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    bool alle=Flag("--alle"),kurz=Flag("--kurz"),gross=Flag("--ganz");
    foreach(int q in alle?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;var d=h.schaden;var p=h.pflege;
       p.automatik=false;d.reaktion=false;
       h.wetter.Normal();h.klima.Reset();
       Faserprobe(Flag("--innen"));
       int i=BrandIndex(1,0);
       stoffSeiteTab=leiste=2;brandAuswahl=1;stoffSeite=0;
       Brandkamera(1,0);
       for(int j=0;j<12;j++)Rahmen(.045f,1440,900);
       yield return null;
       Foto("Brandmenue"+q,1440,900);
       versteckt=true;
       Check(d.Start(i),"Oberteil nicht auswählbar");
       if(gross)Check(d.Start(i+1,.91f),"Andere Seite fehlt");
       int bilder=0;
       float erstes=0,ende=0;
       using(var fest=new Proben(390,432,4,2)){
         for(int k=0;k<=180;k++){
           Rahmen(1/24f,1440,900);
           if(k%15==0)yield return null;
           refCheck(h,d,i,gross,k);
           if(h.licht.x>0&&erstes==0)erstes=(k+1)/24f;
           if(h.licht.x>=1&&ende==0)ende=(k+1)/24f;
           if(k==39){
              float u=d.teile[i].welle;var v=h.licht;
              still=true;Rahmen(.04f,1440,900);Rahmen(.04f,1440,900);still=false;
              Check(u==d.teile[i].welle&&v==h.licht,"Brand in Pause");
           }
           if(k==0||k==12||k==24||k==32||k==40||k==53||k==82||k==176){
             yield return null;
             PortraetBlick(h.ort.TransformPoint(new Vector3(0,1.43f,0)),.031f,-.161f,.79f);
             fest.Bild(cam,bilder++);
             if(k==176&&Flag("--lichtvergleich")){
                Foto("Ende"+q,872,950);
                var collier=h.futter.collier;
                Check(!h.amulet||collier.An&&collier.SteinBild.enabled,"Collier nach Brand");
                PortraetBlick(h.ort.TransformPoint(collier.Oese),.007f,-.163f,.193f,8.9f);
                Foto("Oese"+q,844,612);
                PortraetBlick(h.ort.TransformPoint(new Vector3(0,1.43f,0)),.031f,-.161f,.79f);
                if(spiegel.aktiv){
                   spiegel.Schalte(false);
                   Foto("Raster"+q,872,950);
                   spiegel.Schalte(true);spiegel.Tick();
                }
             }
             Log($"Brand {q} bei {k} · {d.teile[i].Grad:F3}/{d.teile[i].glut:F3} · Licht {h.licht} · Halt {d.Halt(0):F2}");
           }
         }
         fest.Sichern("Licht"+q);
       }
       Check(d.teile[i].Grad==1&&h.licht.x==1&&erstes>0&&ende-erstes>1.8f,"Lichtdauer oder Reststoff");
       Check(!h.lagen[0]||!h.typ["Satinbahn.l"].enabled,"Verbrannter Stoff sichtbar");
       Check(d.Halt(0)==0&&p.baender[i].asche==1,"Verlorene Aufhängung trägt");
       Check(!p.Beginne(Pflege.Typ.Schulter,0),"Asche verknotet");
       h.lagen[0]=!h.lagen[0];h.Anziehen();
       Check(h.licht.x==0,"Fremde Garnitur übernimmt Licht");
       h.lagen[0]=!h.lagen[0];h.Anziehen();
       Check(h.licht.x==1&&(!h.lagen[0]||!h.typ["Satinbahn.l"].enabled),"Asche beim Anziehen wieder da");
       Log($"Ausbreitung {erstes:F4} bis {ende:F4} s · {q}");
       var ablage=JsonUtility.FromJson<Nahtstand>(Merke(h));
       p.Teststueck();Rahmen(.036f,1440,900);
       Check(d.teile[i].Grad==0&&h.licht==Vector4.zero&&d.Halt(0)>.99f,"Neues Teststück");
       ablage.Laden(h);Rahmen(.035f,1440,900);
       Check(d.teile[i].Grad==1&&d.Halt(0)==0&&h.licht.x==1,"Brand nach Laden");
       p.Teststueck();
       if(!kurz){
         h.klima.Reset();h.wetter.Normal();
         int band=BrandIndex(0,1);
         Check(d.Start(band),"Trägerstart");
         for(int k=0;k<76;k++){Rahmen(.05f,1440,900);if(k%15==0)yield return null;}
         Check(h.licht==Vector4.zero&&p.baender[band-15].asche>=1&&d.Halt(1)==0,$"Träger ohne Fläche · {h.licht} · {p.baender[band-15].asche} · {d.Halt(1)}");
         p.Teststueck();h.klima.Reset(.96f);
         d.Start(i);
         for(int k=0;k<70;k++)d.Tick(1/30f);
         Check(d.teile[i].welle<.001f&&h.licht.x==0,"Nässe bremst nicht");
         d.Loeschen();p.Teststueck();h.klima.Reset();
         Faserprobe(false);
         // A saturated sector cannot retard its dry counterpart.
         for(int g=0;g<h.klima.teile.Length;g++)
           if(g%Klima.Breite<Klima.Breite/2)h.klima.teile[g].stoff.Add(.98f,0);
         Check(d.Start(0)&&d.Start(1),"Getrennter Brandstart");
         for(int k=0;k<60;k++)d.Tick(1/30f);
         Check(d.teile[0].Grad==0&&d.teile[1].Grad>.17f,"Nässe nicht lokal");
         Log($"Halbseitig nass · {d.teile[0].Grad:F3} und {d.teile[1].Grad:F3}");
         d.Loeschen();p.Teststueck();h.klima.Reset();
         int a=14;
         var b=h.gewebe.bahnen[4];
         for(int k=0;k<6;k++)Rahmen(.04f,1440,900);
         var o=b.mesh.GetIndexCount(0);float mass=b.gewicht;
         Check(d.Start(a),"Ärmelstart");
         for(int k=0;k<31;k++){Rahmen(.05f,1440,900);if(k%15==0)yield return null;}
         d.Loeschen();float st=d.teile[a].Grad;
         Check(st>0&&st<1&&b.mesh.GetIndexCount(0)<o&&b.gewicht<mass,"Loch ohne Wirkung");
         for(int k=0;k<14;k++)Rahmen(.04f,1440,900);
         Check(d.teile[a].Grad==st&&b.verbrannt==st&&b.entzuendet==0,"Gelöscht und doch weiter");
         Check(h.gewebe.bahnen[3].verbrannt==0&&h.licht==Vector4.zero,"Gegenseite");
         Ausschnitt(2,true);Rahmen(.04f,1440,900);yield return null;
         Foto("Aermel"+q,880,940);
         p.Teststueck();Rahmen(.04f,1440,900);
         Check(b.mesh.GetIndexCount(0)==o,"Ärmel nicht ersetzt");
         Log($"Ärmel {q} · Loch {st:P2} · Löschen OK");
       }
       versteckt=false;
    }
    ZumTitel();Log("Brandprobe bestanden");Application.Quit(0);
    static string Merke(Spielerin h){var n=new Nahtstand();n.Merken(h);return JsonUtility.ToJson(n);}
    static void refCheck(Spielerin h,Schaden d,int i,bool gross,int k){
       Check(h.rig.haut.enabled&&h.stoff["lining"].GetFloat("_ZWrite")>.99f,"Grundlage fehlt");
       Check(gross||h.licht.y==0&&d.teile[i+1].welle==0&&d.Halt(1)>.99f,"Gegenseite reagiert");
       Check(h.licht.z==0&&h.licht.w==0,"Falscher Schutz");
       if(k<11)Check(h.licht.x==0,"Licht verfrüht");
    }
 }
}
}
