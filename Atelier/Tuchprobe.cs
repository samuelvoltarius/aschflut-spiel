using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Tuchprobe(){
   Bereit();ZumAtelier(1);
   foreach(int nr in Flag("--alle")?new[]{1,0,2}:new[]{1}){
     if(nr!=rolle)Modell(nr);
     versteckt=false;leiste=3;labor=3;stoffZiel=0;
     var h=held;h.pflege.automatik=false;
     var k=h.klima;
     var w=h.wetter;
     h.Anziehen();w.Normal();k.Reset();w.Normalstoff();
     Ausschnitt(2,true);
     void Klick(float x,float y){
        u.Anfang(1440,900,true);
        u.mx=x;u.my=y;u.klick=u.gedrueckt=true;
        TafelRechts();
        Check(u.benutzt,"Keine Eingabe bei "+x+" / "+y);
        u.klick=u.gedrueckt=false;
     }
     void Lauf(int n){
        for(int j=0;j<n;j++)Rahmen(.025f,1440,900);
     }
     Lauf(5);
     float Grundlast(int i)=>h.lastpfad.textil[i];
     float kg=Grundlast(0),arm=Grundlast(1),bein=Grundlast(3);
     Check(kg>.1f&&arm>.002f&&bein>.052f,"Kleidungsgewicht");
     Klick(1170,280);Check(stoffZiel==1,"Wahl Ärmel");
     Klick(1049+319*(2-.34f)/(2.4f-.34f),337);
     Klick(1240,385);Klick(1100,433);Klick(1278,481);
     Lauf(4);
     Check(Abs(w.Schleier.dicke-2)<.0001f&&w.Schleier.spannung>1.3f&&w.Schleier.dichte<.68f&&w.Schleier.reibung>1.5f,"Regler Ärmel");
     for(int j=0;j<4;j++)if(j!=1)Check(w.Stoff(j).Kennung(1)==Vector4.one&&w.Stoff(j).reibung==1,"Falsche Lage "+j);
     Check(Abs(Grundlast(0)-kg)<.0003f&&Abs(Grundlast(3)-bein)<.0003f&&Abs(Grundlast(1)-2*arm)<.0003f,"Masse wirkt über die Lage hinaus");
     Check(h.stoff["veils"].GetVector("_Schnitt")==w.Schleier.Kennung(0)&&h.stoff["satin"].GetVector("_Schnitt")==w.Kleid.Kennung(0),"Stoffwerte im Shader");
     yield return null;
     Foto("Aermel"+nr,1440,900);
     Log($"Ärmel {nr} · {arm*1000:F2} auf {Grundlast(1)*1000:F2} g · Kleid {kg*1000:F2} und {Grundlast(0)*1000:F2} g");
     var cfg=new Nahtstand();cfg.Merken(h);
     string json=JsonUtility.ToJson(cfg);
     Klick(1116,520);
     for(int j=0;j<4;j++)Check(w.Stoff(j).Kennung(1)==w.Schleier.Kennung(1)&&w.Stoff(j).reibung==w.Schleier.reibung,"Alle Lagen");
     Klick(1298,520);
     Check(w.Schleier.Kennung(1)==Vector4.one&&w.Kleid.dicke>1.9f,"Diese Lage");
     JsonUtility.FromJson<Nahtstand>(json).Laden(h);w=h.wetter;
     Check(w.Schleier.dicke>1.99f&&w.Schleier.reibung>1.5f&&w.Futter.dicke==1,"Materialzustand");
     Klick(1317,710);
     for(int j=0;j<4;j++)Check(w.Stoff(j).Kennung(1)==Vector4.one&&w.Stoff(j).reibung==1,"Normalwerte");
     var alt=JsonUtility.FromJson<Wetter>("{\"dicke\":1.33,\"spannung\":1.41,\"dichte\":0.83}");
     Check(Abs(alt.Futter.dicke-1.33f)<.001f&&Abs(alt.Kleid.spannung-1.41f)<.001f&&Abs(alt.Strick.dichte-.83f)<.001f,"Übernahme aus alter Fassung");
     for(int j=0;j<6;j++)h.lagen[j]=j==4;
     h.Anziehen();w.schweiss=0;w.regen=1;k.Reset();k.Schritt(2.6f,w,0);
     float nass=k.Anteil(w,3);
     Check(nass>.08f&&k.teile[61].stoff.voll>.08f,"Strümpfe bleiben im Regen trocken");
     w.Normal();k.Reset();Lauf(4);
     float Rutsch(float f){
        var b=h.strick.seiten[0];b.Reset();w.Strick.reibung=f;
        b.Rutschen(.86f);Lauf(16);return b.gleiten;
     }
     float lose=Rutsch(.64f),fest=Rutsch(1.87f);
     Log($"Bund {nr} · Regen {nass:P1} · geringe Reibung {lose*1000:F3} · hoch {fest*1000:F3} mm");
     Check(lose>fest+.001f,"Keine Reibungswirkung "+lose+" / "+fest);
     w.Normalstoff();
     for(int j=0;j<6;j++)h.lagen[j]=false;
     h.Anziehen();Klick(1250,280);Check(stoffZiel==2,"Wahl Dessous");
     Ausschnitt(2,true);Lauf(8);
     float basis=Grundlast(2);
     Klick(1140,337);Klick(1220,385);Klick(1111,433);Klick(1200,481);
     Lauf(4);
     Check(Abs(Grundlast(2)-basis*w.Futter.dicke)<.0002f&&Grundlast(3)==0&&Grundlast(1)==0&&Grundlast(0)==0,"Futterlast");
     Check(h.stoff["nachtaster"].GetVector("_Schnitt")==w.Futter.Kennung(0),"Futtershader");
     Check(h.stoff["nachtaster"].GetFloat("_Tuelligkeit")<.33f,"Tülldichte");
     yield return null;Foto("Tuell"+nr,1440,900);
     w.Normalstoff();w.regen=1;w.schweiss=0;
     float Trocken(float faktor){
        w.Futter.dicke=faktor;k.Reset(.88f);w.regen=0;w.hitze=.71f;w.abstand=.76f;
        k.Schritt(15,w,0);k.Aktualisiere();
        return k.teile[9*12+2].futter.voll;
     }
     float leicht=Trocken(.54f),schwer=Trocken(2.16f);
     Log($"Trocknung {nr} · dünn {leicht:P2} · dick {schwer:P2}");
     Check(schwer>leicht+.061f,"Dicke ohne Wirkung");
     w.Normalstoff();w.Normal();k.Reset();
     for(int j=0;j<6;j++)h.lagen[j]=true;
     h.Anziehen();Lauf(3);
   }
   ZumTitel();Log("Tuchprobe OK");Application.Quit(0);
 }
}
}
