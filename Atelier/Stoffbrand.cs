using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Stoffbrand(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;var d=h.schaden;var pf=h.pflege;
       pf.Neu();d.reaktion=false;pf.automatik=false;
       h.schnitt=1;h.amulet=false;h.ruecken=false;
       h.lagen[4]=h.lagen[5]=true;
       Faserprobe(false);Ausschnitt(2,true);
       leiste=2;stoffSeiteTab=2;brandAuswahl=1;
       versteckt=false;
       for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
       yield return null;
       Foto("Brandmenue"+q,1440,900);
       versteckt=true;
       bool Brennt(int i)=>d.teile[i].Glimmt||d.teile[i].Grad>0;
       int z=Schaden.Stueck("Gürtel");
       Check(Brandklick(new Nahtsuche.Treffer{name="Gürtel",bahn=-1,bindung=new Vector3(.06f,1.08f,.124f)}),"Gürtel nicht wählbar");
       for(int j=0;j<70&&d.teile[z].Grad<.999f;j++)d.Tick(.1f);
       Log($"Gürtelzustand {d.teile[z].Grad:F3} · Schnalle sichtbar {h.typ["Gürtelschnalle"].enabled} · gelöst {h.fall.Zahl}");
       for(int j=0;j<Schaden.Zahl;j++)Check(Brennt(j)==(j==z),"Gürtel und Nachbar "+j);
       Check(d.teile[z].Grad>.22f,"Gürtel ohne Brand");
       Check(!h.typ["Gürtelschnalle"].enabled&&h.fall.Liegt("Gürtelschnalle"),"Schnalle schwebt");
       var start=h.fall.Ort("Gürtelschnalle");
       h.fall.Tick(0);
       Check(h.fall.Ort("Gürtelschnalle")==start,"Fall trotz Pause");
       for(int j=0;j<110;j++)h.fall.Tick(.02f);
       var ende=h.fall.Ort("Gürtelschnalle");
       Log($"Schnalle {q} · {start:F3} → {ende:F3}");
       Check(start.y-ende.y>.6f&&Abs(ende.y-h.ort.position.y-h.gewebe.niveau)<.085f,"Schnalle nicht am Boden");
       pf.Teststueck();Check(!Brennt(z)&&h.fall.Zahl==0,"Gürtel nicht erneuert");
       foreach(bool innen in new[]{false,true}){
          Faserprobe(innen);pf.Teststueck();h.kragen=true;h.Anziehen();
          for(int i=0;i<4;i++)Rahmen(.032f,1440,900);
          yield return null;
          int count=d.Alles(1.34f);string code=q+(innen?"I":"A");
          Check(count>6,"Zu wenige Stoffteile "+count);
          bool[] begonnen=new bool[Schaden.Zahl];
          for(int i=0;i<Schaden.Zahl;i++)begonnen[i]=Brennt(i);
          for(int i=0;i<132;i++){
             d.Tick(.106f);h.fall.Tick(.106f);
             if(i==6||i==28||i==131){
               Rahmen(.034f,1440,900);yield return null;
               if(i==6||i==131)Foto("Brand"+code+"_"+i,974,990);
             }
          }
          for(int j=0;j<Schaden.Zahl;j++){
             if(j==8||j==9)Check(!Brennt(j),"Haare ohne Treffer");
             if(!begonnen[j])continue;
             Check(d.teile[j].Grad==1,"Faser übrig "+j+" / "+d.NameDesTeils(j)+" "+d.teile[j].Grad);
             if(j>=Schaden.Besatz)Check(!h.kerben.Netz(Kerben.Riemen[j-Schaden.Besatz]).enabled,"Besatz sichtbar "+j);
          }
          Log($"Anbauteile {code} · {d.Verloren} ab · {h.fall.Zahl} gefallen · {h.fall.Ruhend} ruhend");
          if(!innen){
             Check(!h.typ["Gürtelschnalle"].enabled&&!h.typ["Hüftkette.L"].enabled&&!h.typ["Taillenkette.r"].enabled,"Schmuck schwebt");
             Check(h.fall.Zahl>7&&h.fall.Zahl==h.fall.Ruhend,"Fall nicht abgeschlossen");
          }
          Check(h.licht==Vector4.one,"Lichtzustand "+h.licht);
          Check(!h.strick.seiten[0].strumpf.ausgabe.enabled&&!h.strick.seiten[1].spitze.ausgabe.enabled,"Gestrick sichtbar");
          for(int j=0;j<2;j++)Check(d.Halt(j)==0,"Halt ohne Träger");
          void Probe(Color[] farben,int w,int hh){
              int rest=0;string letzte=null;
              foreach(var c in farben){
                 if(c.r<32.8f||c.r>103.1f)continue;
                 var v=Fadenergebnis(c);if(v.name!=null){rest++;letzte=v.name;}
              }
              Log($"Vollbrand {code} · {count} Teile · {rest} Stoffpixel · {letzte}");
              Check(rest==0,"Reste von "+letzte);
          }
          foreach(float yaw in new[]{0f,1.13f,PI}){
             PortraetBlick(h.ort.TransformPoint(new Vector3(0,1.055f,0)),.033f,yaw,1.224f);
             Check(Textilpunkt(cam.ViewportPointToRay(new Vector3(.5f,.5f)),out _,Probe),"ID-Pass");
          }
          pf.Teststueck();h.Anziehen();Check(h.licht==Vector4.zero,"Licht blieb");
       }
    }
    ZumTitel();Log("Vollbrand bestanden");Application.Quit(0);
 }
}
}
