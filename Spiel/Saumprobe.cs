using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Saumprobe(){
    Bereit();ZumTitel();Bildgang();
    foreach(int nr in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       int kap=nr==2?1:0;
       var f=new Fahrt(nr,0,kap,411528);f.s.stil=nr==2?3:nr;
       Einschiffen(f);versteckt=true;Bildgang();
       var p=f.p;var g=f.g;var h=held;var pf=h.pflege;
       var stoff=saumkontakt;var hemd=f.s.Getragen(0);
       void Impulse(){
         foreach(var a in f.ausgabe)Folgeimpuls(a);
         f.ausgabe.Clear();
       }
       void Spiele(Vector2 lauf=default,int takt=3){
         for(int j=0;j<takt;j++)f.Tick(Fahrt.Takt,lauf);
         Impulse();ZeigHeldin(takt*Fahrt.Takt);
       }
       void Frei(){
         p.schub=p.hueter=p.schmerz=p.blick=p.tempo=0;p.kunst=-1;p.unterwegs=false;
         p.schild=0;f.k.gefahr=0;f.k.heimkehr=0;f.k.finale=0;
       }
       Frei();pf.automatik=true;
       for(int i=0;i<15;i++)Spiele();
       Check(hemd!=null&&h.lagen[0]&&h.lagen[2]&&h.lagen[3]&&h.lagen[4],"Grundgewand");
       var wache=new Wache{k=1,hp=50,hoch=2.24f,farbe=0xd65941,ort=p.ort};
       void Ziel(int s){
           var v=h.ort.rotation*new Vector3(s==0?-1:1,0,.137f);
           wache.ort=p.ort+new Vector2(v.x,-v.z)*2;
       }
       Ziel(0);Frei();p.schild=219;
       f.Leiden(10,wache,"hit");Impulse();
       Check(h.hautbild.Zahl==0&&pf.schadensstufe==0,"Geblockter Treffer");
       for(int k=0;k<3;k++){
          int side=k&1;Ziel(side);Frei();p.hp=f.fx.hp*(k==0?.79f:k==1?.51f:.23f);
          f.Leiden(5,wache,k==0?"swing":k==1?"rush":"funke",null,k==0?1.87f:k==1?1.030f:1.482f);
          Impulse();ZeigHeldin(.026f);
          var z=h.hautbild;var sp=z[Max(0,z.Zahl-1)];
          Log($"Abenteuer {nr} · Treffer {k} · {z.Zahl} · Ort {sp.punkt:F3} · Naht {pf.schadensstufe} · Teile {stoff.geschnitten}");
          Check(z.Zahl==k+1&&sp.art==k&&pf.schadensstufe==k+1,"Schadenseffekt fehlt");
          Check((side==0?1:-1)*sp.punkt.x>.009f,"Richtung der Spur");
          if(k==0)Check(pf.baender[4].offen&&!pf.baender[5].offen,"Armseite");
          if(k==1)Check(pf.baender[1].offen&&!pf.baender[0].offen,"Schulterseite");
          if(k==2)Check(h.gewebe.bahnen[2].spalte>=0&&h.gewebe.bahnen[1].spalte<0,"Schleppenseite");
       }
       Check(stoff.geschnitten==4,"Zahl Risse");
       Frei();f.Heile(f.fx.hp);Impulse();
       Check(pf.schadensstufe==3&&pf.baender[1].offen,"Heilung näht Stoff");
       var b=f.Wuerfle(0,3,2);f.s.besitz.Add(b);Check(f.Trage(b),"Tragen");
       Impulse();Einkleiden();
       Check(!pf.baender[1].offen&&h.hautbild.Zahl==3,"Getrennte Kleidung");
       Check(f.Trage(hemd),"Zurückwechseln");Impulse();Einkleiden();
       Check(pf.schadensstufe==3&&pf.baender[1].offen&&h.gewebe.bahnen[2].spalte>=0,"Stoff verloren");
       Check(Speichern(),"Abenteuer speichern");ZumTitel();yield return null;
       var geladen=Spielstand.Lade(nr,out var fehler);Check(geladen!=null,fehler);
       f=new Fahrt(nr,0,kap,stand:geladen);Einschiffen(f);versteckt=true;Bildgang();
       p=f.p;h=held;g=f.g;pf=h.pflege;stoff=saumkontakt;Frei();
       Check(pf.schadensstufe==3&&pf.baender[1].offen&&h.gewebe.bahnen[2].spalte>=0&&h.hautbild.Zahl==3,"Neustart");
       Log($"Abenteuer {nr} · Wechsel, Heilung, Spielstand und Spuren erhalten");
       float freiMax=0;
       for(int j=0;j<175;j++){
          Spiele();
          freiMax=Max(freiMax,h.zeichen.verwahrt);
          if(j%10==0)yield return null;
          if(pf.t>.72f&&pf.job==Pflege.Typ.Schulter){
             Log($"Abenteuer {nr} · Griff {pf.t:F3} s");
             Spiele(Vector2.right);Spiele(Vector2.right);break;
          }
       }
       Check(stoff.griffNr>0&&(!pf.Beschaeftigt||pf.belegt)&&!pf.baender[1].knoten,"Richten nicht unterbrechbar");
       Frei();
       for(int i=0;i<325&&!pf.baender[1].knoten;i++){
          Spiele();freiMax=Max(freiMax,h.zeichen.verwahrt);
          if(i%11==0)yield return null;
       }
       Log($"Abenteuer {nr} · Griffe {stoff.griffNr} · Schulter verknotet {pf.baender[1].knoten} · Hände frei {freiMax:F3}");
       Check(pf.baender[1].knoten&&stoff.griffNr>=2&&freiMax>.98f,"Erneutes Binden");
       Check(f.Trage(f.s.Finde(b.id)),"Neues Gewand");Impulse();Einkleiden();Frei();
       for(int j=0;j<177;j++){Spiele(default,4);if(j%18==0)yield return null;}
       int weg=0;
       var start=p.ort;int rahmen=0;
       foreach(var pfosten in g.obstacles){
           if(pfosten.r<.153f||pfosten.r>2.6f||weg>=10||stoff.haenger>0)continue;
           if((start-pfosten.P).magnitude>48)continue;
           for(int i=0;i<8;i++){
              var aus=Fahrt.Richtung(i*PI*.25f);var tang=new Vector2(-aus.y,aus.x);
              var a=pfosten.P+aus*(pfosten.r+.387f);
              if(!g.Frei(a,.352f,f.Offen)||!g.Frei(a-tang*1.72f,.352f,f.Offen)||!g.Frei(a+tang*.79f,.352f,f.Offen)||g.feld.Luft(a)>.597f)continue;
              ++weg;
              Frei();p.ort=a-tang*1.72f;p.winkel=Fahrt.Winkel(tang);p.richtung=p.winkel;
              ZeigHeldin(.26f);ZeigHeldin(.04f);
              for(int j=0;j<26;j++){
                 var step=g.Gehe(p.ort,(tang-aus*.141f)*.142f,.343f,f.Offen);
                 p.schritt+=.041f;p.tempo=1;p.unterwegs=true;
                 p.ort=step;ZeigHeldin(.032f);
                 if(++rahmen%10==0)yield return null;
                 if(stoff.haenger>0)break;
              }
              if(stoff.haenger>0||weg>=10)break;
           }
       }
       Log($"Umfeld {nr} · Wege {weg} · Kontakt {stoff.druckpunkte} · Halt {stoff.haenger} · Teil {stoff.kontaktTeil} · Ort {stoff.pfahl:F3}");
       Check(stoff.druckpunkte>0&&stoff.haenger>0&&pf.saum!=null&&pf.saum.gefangen,"Kein Kontakt am Hindernis");
       var saum=pf.saum;int gehalten=saum.gehalten;
       float max=0,zeit=0;var pos=p.ort;
       for(int j=0;j<50;j++){
          var to=g.Gehe(p.ort,Fahrt.Richtung(p.winkel)*.035f,.348f,f.Offen);p.ort=to;
          ZeigHeldin(.025f);zeit+=.025f;
          if(!saum.gefangen)break;
          max=Max(max,Vector3.Distance(stoff.pfahl,h.ort.TransformPoint(saum.p[gehalten])));
          if(j%9==0)yield return null;
       }
       Log($"Umfeld {nr} · Ablösung {zeit:F3} s · Weg {Vector2.Distance(pos,p.ort):F3} m · Saum {1000*saum.senkung:F2} mm · Fehler {1000*max:F2} mm");
       Check(!saum.gefangen&&zeit<=.81f&&saum.senkung>.001f&&max<.09f,"Weltanker oder Ablösung");
       Frei();for(int i=0;i<141&&pf.Beschaeftigt;i++){ZeigHeldin(.043f);if(i%11==0)yield return null;}
       Check(!pf.Beschaeftigt&&saum.senkung<.001f,"Schleppe ungerichtet");
       if(Flag("--reisebund")){
          // Follow a real loop on clear ground. Neither the movement flag
          // nor the wardrobe event is injected here.
          var z=g.zones[0].P;
          var mitte=z;float radius=0,platz=0;
          for(float bogen=3.0f;bogen>1.16f; bogen-=.25f){
            for(int u=-10;u<=10;u++)for(int v=-10;v<=10;v++){
               var t=z+.5f*new Vector2(u,v);float frei=2;
               for(int j=0;j<52;j++){
                  var probe=t+bogen*Fahrt.Richtung(2*PI*j/52);
                  frei=Min(frei,g.feld.Luft(probe));
                  if(!g.Frei(probe,.351f,f.Offen)){frei=0;break;}
                  if(frei<1.38f)break;
               }
               if(frei<1.38f||frei<=platz)continue;
               platz=frei;mitte=t;radius=bogen;
            }
            if(radius>1.18f)break;
          }
          Log($"Probeweg um {mitte:F2} · Radius {radius:F2} · Abstand {platz:F2}");
          Check(radius>1.18f,"Testweg zu schmal "+platz);
          Frei();p.ort=mitte+Vector2.right*radius;
          f.s.stil=nr==2?2:nr;
          ZeigHeldin(.24f);
          int vor=pf.erfolge;float gelaufen=0,zeitBis=0,spitze=0;
          for(int i=0;i<860;i++){
             var vorort=p.ort;
             var r0=(vorort-mitte).normalized;
             var dir=new Vector2(-r0.y,r0.x)+r0*(radius-(vorort-mitte).magnitude-.029f)*1.6f;
             Spiele(dir.normalized);gelaufen+=Vector2.Distance(vorort,p.ort);zeitBis+=3*Fahrt.Takt;
             if(i%12==0)yield return null;
             if(pf.job==Pflege.Typ.Bund&&pf.belegt){
                spitze=Max(spitze,h.strick.seiten[pf.seite].gleiten);
                if(spitze>.027f&&pf.ablauf>1.50f)break;
             }
          }
          Log($"Bund im Feld {nr} · {Daten.Namen[h.id]} · Stil {f.s.stil} · Weg {gelaufen:F2} m · {zeitBis:F2} s · {pf.job} · {pf.belegt} · Gleitweg {spitze*1000:F2} mm");
          Check(gelaufen>29&&pf.job==Pflege.Typ.Bund&&pf.belegt&&spitze>.020f&&pf.t<.001f,"Kein Wartemoment beim Laufen");
          int seite=pf.seite;
          float griff=0,dauer=0;
          for(int j=0;j<390&&pf.Beschaeftigt;j++){
             Spiele();dauer+=3*Fahrt.Takt;griff=Max(griff,h.strick.seiten[seite].griff);
             if(j%9==0)yield return null;
          }
          Log($"Bund im Feld {nr} · {Daten.Namen[h.id]} · Ruhe {dauer:F2} s · Griff {griff:F2} · Rest {h.strick.seiten[seite].gleiten*1000:F2} mm");
          Check(!pf.Beschaeftigt&&pf.erfolge>vor&&griff>.91f&&dauer>4&&h.strick.seiten[seite].gleiten<.013f,"Bund nach Lauf");
       }
       ZumTitel();yield return null;
    }
    Log("Saumprobe bestanden");Application.Quit(0);
 }
}
}
