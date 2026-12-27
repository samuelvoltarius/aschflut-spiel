using UnityEngine;
using System;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Stoffpixelprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    versteckt=true;
    foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;
       int innen=0,oben=0;
       for(int k=-1;k<7;k++){
          h.pflege.Teststueck();h.schnitt=Max(0,k);
          Faserprobe(k>=0);Ausschnitt(2,true);
          h.tuell= k%2==0?.07f:.66f;
          for(int i=0;i<6;i++)Rahmen(.032f,1440,900);
          yield return null;
          PortraetBlick(h.ort.TransformPoint(new Vector3(0,1.14f,0)),.011f,.023f,.764f);
          var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f));
          int[] fund=new int[AnzahlFaden];int wahl=-1;var ziel=Vector2.zero;var probe=default(Nahtsuche.Treffer);
          float preis=1e5f;
          void Finde(Color[] bild,int w,int h){
             for(int j=0;j<bild.Length;j++){
                var c=bild[j];
                if(c.r<32.8f||c.r>62f)continue;
                int id=RoundToInt(c.r)-33;
                if(id<0||id>=AnzahlFaden)continue;
                fund[id]++;
                if(id!=(k<0?0:Unten))continue;
                var hit=Fadenergebnis(c);
                var a=hit.bindung;
                float d=(a-new Vector3(.091f,1.35f,.174f)).sqrMagnitude;
                if(d>preis)continue;
                preis=d;wahl=id;ziel=new Vector2((j%w+.5f)/w,(j/w+.5f)/h);probe=hit;
             }
          }
          Check(Textilpunkt(ray,out _,Finde),"Textilpass nicht verfügbar");
          Log($"Selektion {q} / {k} · {string.Join(" ",fund)} · {preis} · {probe.bindung:F4}");
          Check(wahl>=0&&preis<.003f&&fund[0]+fund[1]+fund[Unten]>510,"Gewebe nicht gefunden "+k);
          if(k<0){
             Check(fund[Unten]==0&&fund[Innenfaden]==0&&fund[4]>0&&fund[0]>110&&fund[1]>110,"Verdeckte Lage anwählbar");
             oben++;
          }else{
             Check(fund[0]+fund[1]==0&&fund[4]==0&&fund[Unten]>500,"Falscher Schnitt");
             innen++;
          }
          var zielstrahl=cam.ViewportPointToRay(ziel);
          Check(Textilpunkt(zielstrahl,out var hit),"Klick nicht verfügbar");
          Check(hit.name==probe.name&&(hit.bindung-probe.bindung).magnitude<.001f,"Versetzte Koordinaten");
          Check(Brandklick(hit)&&h.schaden.teile[k<0?0:2].Glimmt,"Klick nicht übernommen");
          for(int j=0;j<25;j++)h.schaden.Tick(.04f);
          Check(h.schaden.teile[k<0?0:2].Grad>.117f,"Brand ohne Effekt");
          // Do not advance the body or move the camera. The currently
          // open hole must no longer identify the consumed thread.
          Check(Textilpunkt(zielstrahl,out var jetzt)&&jetzt.name!=probe.name,"Unsichtbarer Stoff gewählt");
          h.schaden.Loeschen();h.pflege.Teststueck();
          Check(Textilpunkt(zielstrahl,out var neu)&&neu.name==probe.name,"Neues Teststück nicht wählbar");
          if(k==0||k==5||k==-1)Foto("Gewand"+q+"_"+(k+1),966,948);
       }
       Check(oben==1&&innen==7,"Schnitte unvollständig");
    }
    ZumTitel();Log("Stoffpixel bestanden");Application.Quit(0);
 }
}
}
