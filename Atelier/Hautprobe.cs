using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Hautprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
     if(rolle!=q)Modell(q);
     var h=held;var z=h.hautbild;var w=h.wetter;var k=h.klima;
     h.pflege.Neu();h.pflege.automatik=false;h.schaden.reaktion=false;
     z.Laden(null);w.Normal();k.Reset();h.licht=Vector4.zero;Ausschnitt(0,true);
     versteckt=still=false;leiste=0;SpielerPose("atelier");
     for(int i=0;i<9;i++)Bildgang(.04f);
     Prueftaste(KeyCode.F4);Klicke(1330,192);
     Check(labor==Hautseite&&leiste==3,"Haut im Labor fehlt");
     Klicke(1100,280);Klicke(1113,381);Klicke(1115,421);
     Check(z.Zahl==1&&z[0].art==0,"Spur über UI");
     yield return Beleg("Hautlabor"+q);
     Klicke(1279,561);Check(z.Zahl==0,"Spuren entfernen");
     Klicke(1110,508);Check(rissKlick,"Haut anklicken");
     versteckt=true;Bildgang(0);
     Vector2 pixel=default;float top=1e6f;
     Vector3 position=Vector3.zero;
     void Finde(Color[] an,int width,int height){
        for(int i=0;i<an.Length;i++){
           var t=an[i];if(Abs(t.r-105)>.01f)continue;
           Vector3 v=Fadenergebnis(t).bindung;
           var d=(v-new Vector3(-.044f,1.679f,.109f)).sqrMagnitude;
           if(d>=top)continue;
           top=d;position=v;
           pixel=new Vector2((i%width+.5f)/width,(i/width+.5f)/height);
        }
     }
     Check(Textilpunkt(cam.ViewportPointToRay(new Vector3(.5f,.5f)),out _,Finde,true)&&top<.00014f,"Keine sichtbare Wange");
     Check(KlickAufHaut(cam.ViewportPointToRay(pixel))&&z.Zahl==1&&Vector3.Distance(z[0].punkt,position)<.003f,"Klickziel");
     Log($"Hautauswahl {q} · {position:F5} · {pixel:F3}");
     var alt=z.Stand();z.Leeren();
     using(var t=new Proben(392,423,4,1)){
        h.Stoffdaten();t.Bild(cam,0);
        for(int j=0;j<3;j++){
           z.Leeren();z.Stelle((Hautbild.Art)j,position,.95f,.71f,.032f);h.Stoffdaten();
           t.Bild(cam,j+1);int punkte=t.Abweichung(j+1);
           Log($"Haut {q} · {spuren[j]} · {punkte} veränderte Pixel");
           Check(punkte>35,"Unveränderte Darstellung "+spuren[j]);
        }
        t.Sichern("Spuren"+q);
     }
     z.Laden(alt);h.pflege.Teststueck();Check(z.Zahl==1,"Neue Kleidung löscht Haut");
     float age=z[0].alter;z.Tick(0,12,k,w);Check(z[0].alter==age,"Pause heilt");
     z.Heilen(300);Check(z.Zahl==0,"Verblassen");
     for(int i=0;i<20;i++)z.Stelle((Hautbild.Art)(i%3),new Vector3(.277f,1+i*.025f,.022f),.8f);
     Check(z.Zahl==Hautbild.Limit,"Spurengrenze");z.Leeren();
     versteckt=false;leiste=3;Klicke(1081,192);
     Check(labor==0&&!rissKlick,"Klickmodus beim Wechsel");
     k.Reset();w.Normal();z.Laden(null);
     Ausschnitt(0,true);versteckt=true;Bildgang(.01f);
     using(var t=new Proben(408,445,3,1)){
        t.Bild(cam,0);
        w.anstrengung=1;w.last=.82f;
        void Simuliere(int schritte){
           for(int i=0;i<schritte;i++){k.Schritt(.2f,w,0,0);z.Tick(.2f,1,k,w);}
           h.Stoffdaten();
        }
        Simuliere(238);t.Bild(cam,1);
        Check(z.warm>.58f&&z.aktiv>.9f&&k.rate>.55f,"Keine thermische Reaktion");
        Log($"Anstrengung {q} · {z.warm:P1} Rötung · {k.rate:P1} Schweiß");
        w.Normal();Simuliere(390);Check(z.warm<.18f,"Erholung");
        k.Reset();versteckt=false;Bildgang();Klicke(1119,599);
        Check(w.temperatur<=-16&&w.regen>.74f,"Vereisen fehlt");
        versteckt=true;Bildgang(0);Simuliere(72);t.Bild(cam,2);t.Sichern("Temperatur"+q);
        Check(z.kalt>.76f&&k.eis>.01f,"Keine Kältereaktion");
        float maxZ=0;
        for(int j=0;j<18;j++){Bildgang(.034f);maxZ=Max(maxZ,Abs(z.wackeln));}
        Check(maxZ>.06f,"Kein Zittern");
        var zeit=z.zeit;float eis=k.eis;
        for(int j=0;j<4;j++)Bildgang(0);
        Check(z.zeit==zeit&&Abs(eis-k.eis)<.00001f,"Kälte läuft in Pause");
        Log($"Frost {q} · {z.kalt:P1} · Eis {eis:P1} · Bewegung {maxZ:F3}");
        versteckt=false;Bildgang();Klicke(1266,599);
        Check(w.temperatur>=24&&w.regen==0,"Auftauen fehlt");
        Simuliere(140);Check(z.kalt<.19f&&k.eis<eis,"Eis oder Kälte unverändert");
     }
     w.Normal();k.Reset();z.Laden(null);h.pflege.Teststueck();Faserprobe(false);
     Check(h.schaden.Start(0),"Hitzequelle");
     for(int j=0;j<48;j++)Bildgang(.031f);
     Check(z.Zahl>0&&z[0].art==2,"Fehlende Brandspur");
     h.schaden.Loeschen();h.pflege.Teststueck();Check(z.Zahl>0,"Brandspur an Stoff gebunden");
     yield return null;
   }
   ZumTitel();Log("Hautprobe bestanden");Application.Quit(0);
 }
}
}
