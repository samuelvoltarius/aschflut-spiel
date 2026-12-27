using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // 8) Sprung gegen ein festes Hindernis: Die Figur darf seitlich abgleiten, der Körper behält im Flug und
 // beim Aufprall die Absprungrichtung. Allein und kurz: --sprungprobe --hindernissprung.
 IEnumerator Hindernissprung(int nr){
   var f=fahrt;var g=f.g;var sp=f.Sprung;
   Vector2 mitte=default,achse=default;bool gestellt=false;
   // Maße des Handelskarrens aus PlatzFiguren.
   const float radius=.83f,halb=.43f;
   void Karren(Fahrt h){if(gestellt)h.PlatzMerken(g.Szene(mitte),radius,1.4f,achse,halb);}
   void Stelle(Vector2 kurs,float seite){
      var quer=new Vector2(-kurs.y,kurs.x);achse=quer;
      mitte=f.p.ort+kurs*3.2f+quer*seite;gestellt=true;
   }
   float Luecke()=>Fahrt.StammAbstand(f.p.ort,mitte-achse*halb,mitte+achse*halb)-radius-.341f;
   float Weg(Vector2 von,Vector2 kurs)=>Abs(Vector2.Dot(f.p.ort-von,new Vector2(-kurs.y,kurs.x)));
   bool Suche(bool frei,out Vector2 ziel){
      for(float r=9;r<=15;r+=2)for(int a=0;a<24;a++){
         ziel=f.p.ort+Fahrt.Richtung(a*2*PI/24)*r;
         if(g.Direkt(f.p.ort,ziel,.44f,f.Offen)&&f.PlatzStreckeFrei(ziel)==frei)return true;
      }
      ziel=default;return false;
   }
   IEnumerator Anfang(){
      f.Zurueck();
      for(int i=0;i<60;i++){Bildgang(.022f);if(f.p.hp<f.fx.hp*.7f)f.Heile(f.fx.hp);if(i%12==11)yield return null;}
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.pause<=0,"Hindernis Boden "+nr);
   }
   f.PlatzAnzeigen+=Karren;
   try{
      // Fall 0: was wirklich im Weg steht. Fall 1 und 2: Karren aus beiden Richtungen seitlich versetzt.
      for(int fall=0;fall<3;fall++){
         gestellt=false;yield return Anfang();
         if(!Suche(fall>0,out var ziel)){Check(fall==0,"Hindernis freier Anlauf "+nr);Log("Hindernissprung "+nr+" · kein vorhandener Körper am Weg");continue;}
         Check(f.Weg(ziel),"Hindernis Weg "+nr);
         for(int i=0;i<40&&sp.v.magnitude<3.6f;i++)Bildgang(.022f);
         Check(sp.v.magnitude>1.6f,"Hindernis Anlauf "+nr+" "+sp.v.magnitude);
         Prueftaste(KeyCode.Space);
         Check(sp.stufe==Sprungreise.Stufe.Ansatz,"Hindernis Absprung "+nr);
         float blick=f.p.winkel;var kurs=Fahrt.Richtung(blick);var von=f.p.ort;
         if(fall>0)Stelle(kurs,fall==1?.75f:-.75f);
         float koerper=0,winkel=0,luecke=100;bool wand=false;int n=0;
         while(sp.Aktiv&&n++<500){
            Bildgang(.022f);if(f.p.hp<f.fx.hp*.7f)f.Heile(f.fx.hp);
            Check(g.Frei(f.p.ort,.334f,f.Offen),"Hindernis Stellung "+nr);
            if(gestellt)luecke=Min(luecke,Luecke());
            wand|=sp.blockiert;
            if(sp.InLuft||sp.stufe==Sprungreise.Stufe.Landung&&sp.zeit<sp.AufprallEnde){
               winkel=Max(winkel,Abs(Fahrt.Abstand(blick,f.p.winkel))*Rad2Deg);
               koerper=Max(koerper,Abs(DeltaAngle(held.ort.eulerAngles.y,180-blick*Rad2Deg)));
            }
            if(n%12==0)yield return null;
         }
         float seite=Weg(von,kurs);
         string werte=nr+"/"+fall+" · Körper "+koerper.ToString("F2")+" Grad · Blick "+winkel.ToString("F2")+" Grad · seitlich "+seite.ToString("F2")+" m · Wand "+wand+" · Abstand "+luecke.ToString("F3");
         Log("Hindernissprung "+werte);
         Check(!sp.Aktiv,"Hindernis Ende "+werte);
         if(fall>0)Check(wand&&seite>.15f&&luecke>-.01f,"Hindernis lenkt ab, ohne durchlässig zu sein "+werte);
         Check(koerper<8&&winkel<8,"Hindernis Sprungblick "+werte);
      }
      // Gehaltene Richtungstaste: im Test ist Halt() gesperrt, deshalb derselbe Reisetakt direkt.
      gestellt=false;yield return Anfang();
      Check(Suche(true,out var bahn),"Hindernis Bahn "+nr);
      var dir=(bahn-f.p.ort).normalized;
      void Takt(Vector2 lauf){f.Reisetick(Fahrt.Takt,lauf,false,false,false,null,0);f.ausgabe.Clear();}
      for(int i=0;i<30;i++)Takt(dir);
      sp.Wunsch();Takt(dir);Check(sp.Aktiv,"Hindernis Absprung mit Taste "+nr);
      float soll=f.p.winkel,dreh=0;var ab=f.p.ort;Stelle(dir,.75f);bool traf=false;
      for(int i=0;i<200&&sp.Aktiv;i++){
         Takt(dir);traf|=sp.blockiert;
         if(sp.InLuft||sp.stufe==Sprungreise.Stufe.Landung&&sp.zeit<sp.AufprallEnde)dreh=Max(dreh,Abs(Fahrt.Abstand(soll,f.p.winkel))*Rad2Deg);
      }
      string mit=nr+" · Blick "+dreh.ToString("F2")+" Grad · seitlich "+Weg(ab,dir).ToString("F2")+" m · Wand "+traf;
      Log("Hindernissprung mit Taste "+mit);
      Check(traf&&dreh<8,"Hindernis Sprungblick mit Taste "+mit);
      // Gegenprobe: Lenken in der Luft dreht die Figur weiterhin.
      gestellt=false;yield return Anfang();
      for(int i=0;i<30;i++)Takt(dir);
      sp.Wunsch();Takt(dir);soll=f.p.winkel;dreh=0;
      for(int i=0;i<200&&sp.Aktiv;i++){
         Takt(sp.InLuft?new Vector2(-dir.y,dir.x):dir);
         if(sp.InLuft)dreh=Max(dreh,Abs(Fahrt.Abstand(soll,f.p.winkel))*Rad2Deg);
      }
      Log("Hindernissprung Luftlenkung "+nr+" · "+dreh.ToString("F1")+" Grad");
      Check(dreh>20,"Luftlenkung dreht die Figur "+nr+" "+dreh);
   }finally{f.PlatzAnzeigen-=Karren;}
   yield return Anfang();
 }
 // Ganz dauert die Probe drei Demos lang. Kurze Teile: --sprungdemo 0..2 nimmt eine Demo, dazu --hindernissprung
 // nur den Hindernisteil oder --ohnehindernis alles andere. Die Zeiten je Abschnitt stehen im Protokoll.
 // Sprungprobe: Demo-Eintritt, echte Tasten durch Steuern, Lauf-, Stand-, Übersichts-, Pausen-, Hang- und Warpsprung.
 IEnumerator SprungProbe(){
   Bereit();ZumTitel();Bildgang();
   string wurzel=Path.GetFullPath(report);
   Check(Path.GetFullPath(Spielstand.Ordner).StartsWith(wurzel,StringComparison.OrdinalIgnoreCase),"Prüfordner "+Spielstand.Ordner);
   var profile=new string[3];
   for(int i=0;i<3;i++){
      string pfad=Spielstand.Pfad(i);
      profile[i]=File.Exists(pfad)?File.ReadAllText(pfad):null;
   }
   int summe=0,nur=int.TryParse(Arg("--sprungdemo","-1"),out int gewaehlt)?gewaehlt:-1,demos=0;
   Check(nur>=-1&&nur<3,"Sprungdemo 0 bis 2");
   var uhr=System.Diagnostics.Stopwatch.StartNew();int bildAb=Time.frameCount;
   void Zeit(int nr,string teil){Log("Sprungzeit "+nr+" · "+teil+" · "+uhr.Elapsed.TotalSeconds.ToString("F1")+" s · Bilder "+(Time.frameCount-bildAb));uhr.Restart();bildAb=Time.frameCount;}
   for(int nr=0;nr<3;nr++){
      if(nur>=0&&nr!=nur)continue;demos++;
      if(ort!=Ort.Titel){ZumTitel();Bildgang();yield return null;Bildgang();}
      Check(ort==Ort.Titel,"Titel vor "+nr);
      Prueftaste(KeyCode.Return);Bildgang();
      Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag "+nr);
      Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));Bildgang();
      Prueftaste(KeyCode.Return);
      yield return Beleg("Sprung"+nr+"_Start");
      var f=fahrt;
      Check(f!=null&&f.g.Bruch&&Frei,"Sprungprobe bereit "+nr);
      var g=f.g;var sp=f.Sprung;
      f.Heile(f.fx.hp);f.Fokus(1000);
      foreach(var m in f.k.gegner){m.alarm=0;m.reiz=false;m.gesang=0;m.ritt=0;m.warten=Max(m.warten,.8f);}
      f.k.zeichen.Clear();f.k.warten.Clear();f.k.reste.Clear();f.k.strahlen.RemoveAll(s=>s.feind);
      for(int i=0;i<140&&(f.k.finale>0||sp.pause>0||f.p.kunst>=0);i++){Bildgang(.022f);Pflege();if(i%12==11)yield return null;}
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.pause<=0f&&f.p.kunst<0,"Boden bereit "+nr);
      if(!Schulter){Prueftaste(KeyCode.V);Bildgang();}
      Check(Schulter,"Schulterkamera "+nr);
      if(Flag("--hindernissprung")){Zeit(nr,"Start");yield return Hindernissprung(nr);Zeit(nr,"Hindernis");Heimseite();Bildgang();yield return null;Bildgang();continue;}
      Zeit(nr,"Start");
      int basis=sp.anzahl,erwartet=0;
      void Pflege(){if(f.p.hp<f.fx.hp*.7f)f.Heile(f.fx.hp);}

      // 1) Laufender Sprung in der Schulterkamera auf freiem Weg. Feste Körper prüft Hindernissprung.
      Vector2 ziel=default;bool zielOk=false;
      for(float r=9;r<=15&&!zielOk;r+=2)
        for(int a=0;a<24&&!zielOk;a++){
          var q=f.p.ort+Fahrt.Richtung(a*2*PI/24)*r;
          if(g.Direkt(f.p.ort,q,.44f,f.Offen)&&f.PlatzStreckeFrei(q)){ziel=q;zielOk=true;}
        }
      if(!zielOk){
         var weg=new List<Vector2>();
         for(float r=7;r<=13&&!zielOk;r+=2)
           for(int a=0;a<16&&!zielOk;a++){
              var q=f.p.ort+Fahrt.Richtung(a*PI/8)*r;
              if(g.suche.Finde(f.p.ort,q,f.Offen,weg)&&weg.Count>0&&Vector2.Distance(weg[weg.Count-1],q)<.8f){ziel=q;zielOk=true;}
           }
      }
      Check(zielOk,"Laufziel "+nr);
      bool gerade=zielOk&&g.Direkt(f.p.ort,ziel,.44f,f.Offen);
      Check(f.Weg(ziel),"Weg "+nr);
      int rahmen=0;
      while(sp.stufe==Sprungreise.Stufe.Boden&&sp.v.magnitude<3.6f&&rahmen++<40){Bildgang(.022f);Pflege();if(rahmen%12==0)yield return null;}
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.v.magnitude>1.6f,"Anlauf "+nr+" "+sp.v.magnitude);
      float kopfBoden=held.rig.Kopf.y-g.Hoehe(f.p.ort);
      Prueftaste(KeyCode.Space);
      erwartet++;
      Check(sp.stufe==Sprungreise.Stufe.Ansatz&&sp.anzahl==basis+erwartet&&sp.wunsch==0f,"Absprung "+nr);
      var phasen=new List<Sprungreise.Stufe>{sp.stufe};
      int schritte=0;bool kraft=false,bildOk=false;float kopfHub=0,hubCamMax=0,winkelAbw=0;
      while(sp.Aktiv&&schritte++<500){
         Bildgang(.022f);Pflege();
         if(phasen[phasen.Count-1]!=sp.stufe)phasen.Add(sp.stufe);
         Check(g.Frei(f.p.ort,.334f,f.Offen),"Sprungstellung "+nr);
         if(sp.Aktiv){
            Check(sp.anzahl==basis+erwartet,"Sprungzähler "+nr);
            Check(held.rig.name=="sprung","Sprungclip "+nr+" "+held.rig.name);
            Check(Abs(held.rig.t-sp.Posezeit)<.011f,"Sprungpose "+nr+" "+held.rig.t+" / "+sp.Posezeit);
            Check(Abs(held.rig.laufAnteil)<.0001f,"Sprunglaufanteil "+nr);
            Check(Abs(held.ort.position.y-(g.Hoehe(f.p.ort)-Auftritt.Grund*groesse))<.004f,"Sprungwurzel "+nr);
            Check(Vector2.Distance(new Vector2(held.ort.position.x,-held.ort.position.z),f.p.ort)<=1.25f*groesse+.03f,"Sprungversatz "+nr);
            kopfHub=Max(kopfHub,held.rig.Kopf.y-g.Hoehe(f.p.ort)-kopfBoden);
            hubCamMax=Max(hubCamMax,hubKamera);
            if(sp.stufe==Sprungreise.Stufe.Flug){
               Check(hubKamera>=0f&&hubKamera<=sp.hubMax*groesse+.09f,"Kamerahub "+nr+" "+hubKamera+" / "+sp.hubMax);
               if(sp.zeit>.2f&&sp.zeit<Lastpfad.Flug-.15f)
                  winkelAbw=Max(winkelAbw,Abs(DeltaAngle(held.ort.eulerAngles.y,180-f.p.winkel*Rad2Deg)));
               if(!bildOk&&sp.zeit>Lastpfad.Flug*.32f&&sp.zeit<Lastpfad.Flug*.62f){
                  bildOk=true;
                  yield return Beleg("Sprung"+nr+"_Flug");
               }
            }
            if(sp.stufe==Sprungreise.Stufe.Landung&&sp.zeit<.13f&&held.lastpfad.verhaeltnis>1f)kraft=true;
         }
         if(schritte%12==0)yield return null;
      }
      Check(sp.stufe==Sprungreise.Stufe.Boden&&!sp.Aktiv&&sp.anzahl==basis+erwartet,"Sprung Ende "+nr);
      Check(phasen.Count==4&&phasen[0]==Sprungreise.Stufe.Ansatz&&phasen[1]==Sprungreise.Stufe.Flug&&phasen[2]==Sprungreise.Stufe.Landung&&phasen[3]==Sprungreise.Stufe.Boden,"Sprung Phasen "+nr+" "+phasen.Count);
      Check(sp.pause>0f,"Sprung Sperre "+nr);
      Check(Abs(sp.luft-Lastpfad.Flug)<.012f,"Sprung Flugdauer "+nr+" "+sp.luft);
      Check(sp.ansatz>.26f&&sp.ansatz<.39f,"Sprung Ansatz "+nr+" "+sp.ansatz);
      Check(sp.erholung>=.7f-.001f&&sp.erholung<=1.15f+.001f&&Abs(sp.erholung-Clamp(sp.klip-Lastpfad.An-.06f,.7f,1.15f))<.0001f,"Sprung Erholung "+sp.erholung);
      Check(sp.hubMax>.35f&&sp.hubMax<2.2f,"Sprung Hub "+nr+" "+sp.hubMax);
      Check(hubCamMax>0f&&hubCamMax<=sp.hubMax*groesse+.1f,"Kamerahub max "+nr);
      Check(kopfHub>.28f*groesse,"Sprunghöhe "+nr+" "+kopfHub);
      Check(kraft,"Landungskraft "+nr);
      Check(winkelAbw<8f,"Sprungblick "+nr+" "+winkelAbw);
      Check(sp.vAbflug>1.2f,"Abflugtempo "+nr+" "+sp.vAbflug);
      if(gerade)Check(sp.strecke>4f,"Sprungstrecke "+nr+" "+sp.strecke);
      Log("Sprung "+nr+" Lauf · "+sp.letzte);
      for(int i=0;i<80&&(sp.nachlauf>0||sp.pause>0||hubKamera>.02f);i++){Bildgang(.022f);if(i%12==11)yield return null;}
      Check(sp.nachlauf<=0f&&sp.pause<=0f&&sp.hub==0f,"Sprung Nachlauf "+nr);
      Check(hubAusgleich.sqrMagnitude<.000001f&&hubKamera<.05f*groesse,"Sprung Kamera zurück "+nr);
      yield return Beleg("Sprung"+nr+"_Boden");
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.v==Vector2.zero,"Boden nach Beleg "+nr);

      Zeit(nr,"Lauf");
      // 2) Stehender Sprung: Mehrfachdruck, Ausweichen und Wirken in der Luft
      int wahl=-1;
      for(int warte=0;warte<900;warte++){
         foreach(int i in new[]{2,4,5})if(f.p.cd[i]<=.002f&&f.fx.kosten[i]<=f.p.fokus){wahl=i;break;}
         if(wahl>=0)break;
         Bildgang(.022f);Pflege();if(warte%12==11)yield return null;
      }
      Check(wahl>=0,"Luftwirken verfügbar "+nr);
      Check(sp.pause<=0f&&sp.stufe==Sprungreise.Stufe.Boden&&!sp.Aktiv,"Bereit für Hüpfer "+nr);
      Vector2 standOrt=f.p.ort;int zaehler2=sp.anzahl;
      Prueftaste(KeyCode.Space);
      erwartet++;
      Check(sp.stufe==Sprungreise.Stufe.Ansatz&&sp.anzahl==zaehler2+1&&sp.wunsch==0f,"Absprung stehend "+nr);
      bool luftAusweichen=false,luftWirken=false,luftHand=false,gesehenFlug2=false;
      int runde=0;
      while(sp.Aktiv&&runde++<500){
         bool druecken=sp.stufe!=Sprungreise.Stufe.Landung||sp.zeit<sp.erholung-.32f;
         if(druecken&&runde%2==0)Prueftaste(KeyCode.Space);
         else Bildgang(.022f);
         Pflege();
         Check(sp.anzahl==zaehler2+1,"Doppelauslösung "+nr+" "+sp.anzahl);
         Check(g.Frei(f.p.ort,.334f,f.Offen),"Hüpferstellung "+nr);
         if(sp.stufe==Sprungreise.Stufe.Flug){
            gesehenFlug2=true;
            if(!luftAusweichen&&sp.zeit>.12f){
               luftAusweichen=true;
               Prueftaste(KeyCode.LeftControl);
               Check(f.p.schub<=0f&&sp.anzahl==zaehler2+1&&sp.Aktiv,"Ausweichen in der Luft "+nr);
            }else if(luftAusweichen&&!luftWirken&&sp.zeit>.24f){
               luftWirken=true;
               int sig=f.p.signal;
               Prueftaste((KeyCode)((int)KeyCode.Alpha1+(wahl-2)));
               Check(f.p.signal==sig+1&&(f.p.kunst==wahl||f.p.gesendet),"Wirken in der Luft "+nr);
               Check(sp.anzahl==zaehler2+1&&g.Frei(f.p.ort,.334f,f.Offen),"Wirken hält Sprung "+nr);
            }else if(luftWirken&&!luftHand&&f.p.gesendet){
               luftHand=true;
               Check(held.rig.name=="sprung"&&Abs(held.rig.t-sp.Posezeit)<.03f,"Handpose im Flug "+nr);
            }
         }
         if(runde%12==0)yield return null;
      }
      Check(gesehenFlug2&&luftAusweichen&&luftWirken&&luftHand,"Luftproben "+nr);
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.anzahl==zaehler2+1,"Hüpfer Ende "+nr);
      int pauseRunden=0;
      while(sp.pause>0f&&pauseRunden++<40){
         Bildgang(.022f);Pflege();
         Check(sp.anzahl==zaehler2+1,"Kein Nachsprung "+nr);
         if(pauseRunden%10==0)yield return null;
      }
      Check(sp.pause<=0f&&sp.anzahl==zaehler2+1&&!sp.Aktiv,"Kein Doppelsprung "+nr);
      Check(Vector2.Distance(f.p.ort,standOrt)<.45f,"Stehender Sprung bleibt "+nr+" "+Vector2.Distance(f.p.ort,standOrt));

      Zeit(nr,"Luft");
      // 3) Ausweichen am Boden löst keinen Sprung aus
      int cdRunden=0;
      while(f.p.cd[6]>.002f&&cdRunden++<1200){Bildgang(.022f);Pflege();if(cdRunden%12==0)yield return null;}
      Check(f.p.cd[6]<=.002f,"Ausweichen bereit "+nr);
      Vector2 vorDodge=f.p.ort;
      Prueftaste(KeyCode.LeftControl);
      Check(f.p.schub>0f&&!sp.Aktiv&&sp.anzahl==zaehler2+1,"Ausweichen am Boden "+nr+" "+f.p.schub);
      Check(Vector2.Distance(f.p.ort,vorDodge)>.05f,"Ausweichen bewegt "+nr);
      int dodgeRunden=0;
      while(f.p.schub>0f&&dodgeRunden++<60){Bildgang(.022f);Pflege();if(dodgeRunden%12==0)yield return null;}
      Check(f.p.schub<=0f&&sp.anzahl==zaehler2+1&&!sp.Aktiv,"Ausweichen endet "+nr);

      Zeit(nr,"Ausweichen");
      // 4) Übersichtskamera (V) und frischer Druck
      Prueftaste(KeyCode.V);Bildgang();
      Check(!Schulter&&sp.pause<=0f&&sp.stufe==Sprungreise.Stufe.Boden&&sp.v==Vector2.zero,"Übersicht "+nr);
      int zaehler3=sp.anzahl;
      Prueftaste(KeyCode.Space);
      erwartet++;
      Check(sp.stufe==Sprungreise.Stufe.Ansatz&&sp.anzahl==zaehler3+1,"Absprung Übersicht "+nr);
      var phasen3=new List<Sprungreise.Stufe>{sp.stufe};
      float uebersichtHub=0;int r3=0;bool kraft3=false;
      while(sp.Aktiv&&r3++<500){
         Bildgang(.022f);Pflege();
         if(phasen3[phasen3.Count-1]!=sp.stufe)phasen3.Add(sp.stufe);
         Check(g.Frei(f.p.ort,.334f,f.Offen),"Übersicht Stellung "+nr);
         if(sp.Aktiv){
            Check(held.rig.name=="sprung"&&Abs(held.rig.t-sp.Posezeit)<.011f,"Übersicht Pose "+nr);
            if(sp.stufe==Sprungreise.Stufe.Flug){
               uebersichtHub=Max(uebersichtHub,spielMitte.y-(g.Hoehe(f.p.ort)+.897f));
               Check(hubKamera>0f,"Übersicht Kamerahub "+nr);
            }
            if(sp.stufe==Sprungreise.Stufe.Landung&&sp.zeit<.13f&&held.lastpfad.verhaeltnis>1f)kraft3=true;
         }
         if(r3%12==0)yield return null;
      }
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.anzahl==zaehler3+1&&sp.pause>0f,"Übersicht Ende "+nr);
      Check(phasen3.Count==4&&phasen3[2]==Sprungreise.Stufe.Landung,"Übersicht Phasen "+nr);
      Check(kraft3&&uebersichtHub>.05f,"Übersicht Kamera folgt "+nr+" "+uebersichtHub);
      Log("Sprung "+nr+" Übersicht · "+sp.letzte);
      for(int i=0;i<80&&(sp.nachlauf>0||sp.pause>0);i++){Bildgang(.022f);Pflege();if(i%12==11)yield return null;}
      Prueftaste(KeyCode.V);Bildgang();
      Check(Schulter&&sp.stufe==Sprungreise.Stufe.Boden&&sp.pause<=0f&&sp.v==Vector2.zero,"Zurück Schulter "+nr);

      Zeit(nr,"Übersicht");
      // 5) Pause friert den Sprung ein und verwirft Eingaben
      int zaehler4=sp.anzahl;
      Prueftaste(KeyCode.Space);
      erwartet++;
      Check(sp.Aktiv&&sp.anzahl==zaehler4+1,"Absprung Pause "+nr);
      int bisFlug=0;
      while(!(sp.stufe==Sprungreise.Stufe.Flug&&sp.zeit>Lastpfad.Flug*.3f)&&bisFlug++<80){Bildgang(.022f);Pflege();if(bisFlug%12==0)yield return null;}
      Check(sp.stufe==Sprungreise.Stufe.Flug&&sp.anzahl==zaehler4+1,"Pausenflug "+nr);
      Prueftaste(KeyCode.Escape);
      Check(fenster=="pause"&&!Frei,"Pause offen "+nr);
      float hZeit=f.k.zeit,hPhase=sp.zeit,hLuft=sp.luft,hPose=held.rig.t;Vector2 hOrt=f.p.ort;
      Sprungreise.Stufe hStufe=sp.stufe;Vector3 hCam=cam.transform.position;Vector3 hMitte=spielMitte;float hWeite=spielWeite;
      for(int i=0;i<8;i++){
         Bildgang(.022f);
         Check(sp.stufe==hStufe&&sp.zeit==hPhase&&sp.luft==hLuft&&f.p.ort==hOrt,"Pause friert Phase "+nr);
         Check(f.k.zeit==hZeit&&held.rig.t==hPose,"Pause friert Figur "+nr);
         Check((cam.transform.position-hCam).sqrMagnitude<.00001f&&(spielMitte-hMitte).sqrMagnitude<.00001f&&spielWeite==hWeite,"Pause friert Kamera "+nr);
         if(i%4==3)yield return null;
      }
      Prueftaste(KeyCode.Space);
      Check(sp.wunsch==0f&&sp.stufe==hStufe&&sp.zeit==hPhase,"Pause verwirft Taste "+nr);
      Prueftaste(KeyCode.Escape);
      Check(fenster==""&&Frei,"Pause gelöst "+nr);
      int nachPause=0;
      while(sp.Aktiv&&nachPause++<500){Bildgang(.022f);Pflege();Check(g.Frei(f.p.ort,.334f,f.Offen),"Pause Fortsetzung "+nr);if(nachPause%12==0)yield return null;}
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.anzahl==zaehler4+1,"Pause Sprung vollendet "+nr);
      for(int i=0;i<80&&(sp.pause>0||sp.v!=Vector2.zero||sp.nachlauf>0);i++){Bildgang(.022f);Pflege();if(i%12==11)yield return null;}
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.pause<=0f,"Boden vor Hang "+nr);

      Zeit(nr,"Pause");
      // 6) Sprung aufwärts am Hang
      Vector2 hangOrt=default,hangDir=default,zielHang=default;bool hangOk=false;
      for(float r=1f;r<=14f&&!hangOk;r+=.8f){
        for(int a=0;a<16&&!hangOk;a++){
          var q=f.p.ort+Fahrt.Richtung(a*2*PI/16)*r;
          if(!g.Frei(q,.45f,f.Offen)||g.feld.Luft(q)>.95f)continue;
          float hq=g.Hoehe(q);
          for(int b=0;b<12&&!hangOk;b++){
             var d=Fahrt.Richtung(b*2*PI/12);
             float letzte=hq;bool frei=true;
             for(int j=1;j<=5&&frei;j++){
                var qq=q+d*(.45f*j);
                if(!g.Frei(qq,.44f,f.Offen)){frei=false;break;}
                float hj=g.Hoehe(qq);
                if(hj<letzte+.022f){frei=false;break;}
                letzte=hj;
             }
             if(frei){hangOrt=q;hangDir=d;zielHang=q+d*2.25f;hangOk=true;}
          }
        }
      }
      if(hangOk){
         var hangWeg=new List<Vector2>();
         hangOk=g.suche.Finde(f.p.ort,hangOrt,f.Offen,hangWeg)&&hangWeg.Count>0;
      }
      if(hangOk){
         if(f.Weg(hangOrt)){
            int lauf=0;
            while(f.route.Count>0&&lauf++<1400){Bildgang(.022f);Pflege();if(lauf%12==0)yield return null;}
            for(int i=0;i<80&&(sp.pause>0||sp.v.magnitude>.05f);i++){Bildgang(.022f);Pflege();if(i%12==11)yield return null;}
            var posHang=f.p.ort;
            float hPos=g.Hoehe(posHang);
            bool steigt=g.Hoehe(posHang+hangDir*.7f)>hPos+.025f&&g.Hoehe(posHang+hangDir*1.5f)>g.Hoehe(posHang+hangDir*.7f)+.025f;
            if(f.route.Count==0&&Vector2.Distance(posHang,hangOrt)<1.15f&&g.Direkt(posHang,zielHang,.39f,f.Offen)&&steigt&&f.Weg(zielHang)){
               int hangAnzahl=sp.anzahl,hr=0;
               while(sp.stufe==Sprungreise.Stufe.Boden&&sp.v.magnitude<2.4f&&hr++<16){Bildgang(.022f);Pflege();}
               Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.v.magnitude>1.2f&&Vector2.Dot(sp.v.normalized,hangDir)>.25f,"Hanglaufrichtung "+nr+" "+sp.v);
               Prueftaste(KeyCode.Space);
               erwartet++;
               Check(sp.Aktiv&&sp.anzahl==hangAnzahl+1,"Hangabsprung "+nr);
               float hStart=g.Hoehe(sp.start),hMax=hStart;int hs=0;
               while(sp.Aktiv&&hs++<500){
                  Bildgang(.022f);Pflege();
                  Check(g.Frei(f.p.ort,.334f,f.Offen),"Hangstellung "+nr);
                  hMax=Max(hMax,g.Hoehe(f.p.ort));
                  if(hs%12==0)yield return null;
               }
               Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.anzahl==hangAnzahl+1,"Hanglandung "+nr);
               Check(sp.hubMax>.35f&&hMax>hStart+.025f,"Hanggewinn "+nr+" "+(hMax-hStart));
               Log("Sprung "+nr+" Hang · Steigung "+(g.Hoehe(f.p.ort)-hStart).ToString("F2")+" m · "+sp.letzte);
            }else{hangOk=false;Log("Sprungprobe "+nr+" · kein gerader Hanglauf");}
         }else{hangOk=false;Log("Sprungprobe "+nr+" · Hang nicht erreichbar");}
      }
      if(!hangOk)Log("Sprungprobe "+nr+" · Hang übersprungen");
      for(int i=0;i<120&&(sp.pause>0||sp.v.magnitude>.05f||sp.nachlauf>0);i++){Bildgang(.022f);Pflege();if(i%12==11)yield return null;}

      Zeit(nr,"Hang");
      // 7) Warp mitten im Flug beendet sauber
      Check(sp.stufe==Sprungreise.Stufe.Boden&&sp.pause<=0f,"Boden vor Warp "+nr);
      int zaehler6=sp.anzahl;
      Prueftaste(KeyCode.Space);
      erwartet++;
      Check(sp.Aktiv&&sp.anzahl==zaehler6+1,"Absprung Warp "+nr);
      int wf=0;
      while(!(sp.stufe==Sprungreise.Stufe.Flug&&sp.zeit>Lastpfad.Flug*.3f)&&wf++<80){Bildgang(.022f);Pflege();if(wf%12==0)yield return null;}
      Check(sp.stufe==Sprungreise.Stufe.Flug&&sp.anzahl==zaehler6+1,"Warpflug "+nr);
      f.Zurueck();
      Check(!sp.Aktiv&&sp.stufe==Sprungreise.Stufe.Boden&&sp.v==Vector2.zero&&sp.wunsch==0f,"Warp beendet "+nr);
      Check(sp.anzahl==zaehler6+1&&sp.letzte.Contains("Warp"),"Warp Diagnose "+nr+" "+sp.letzte);
      Check(Vector2.Distance(f.p.ort,g.altar.P)<.001f&&f.p.hp==f.fx.hp,"Warp Ziel "+nr);
      for(int i=0;i<4;i++){Bildgang(.022f);Pflege();if(i==1)yield return null;}
      Check(sp.stufe==Sprungreise.Stufe.Boden&&!sp.Aktiv&&sp.anzahl==zaehler6+1,"Warp bleibt Boden "+nr);
      Check(Abs(held.ort.position.x-g.altar.P.x)<.06f&&Abs(held.ort.position.z+g.altar.P.y)<.06f,"Warp Figur "+nr);
      Check(sp.anzahl==basis+erwartet,"Sprungzähler gesamt "+nr+" "+sp.anzahl+" / "+(basis+erwartet));
      summe+=sp.anzahl-basis;
      Zeit(nr,"Warp");
      if(!Flag("--ohnehindernis")){yield return Hindernissprung(nr);Zeit(nr,"Hindernis");}
      Log("Sprungprobe "+nr+" OK · "+sp.anzahl+" Sprünge · "+sp.Diagnose);
      Heimseite();Bildgang();yield return null;Bildgang();
      Check(ort==Ort.Titel,"Titel nach "+nr);
   }
   for(int i=0;i<3;i++){
      string pfad=Spielstand.Pfad(i);
      string jetzt=File.Exists(pfad)?File.ReadAllText(pfad):null;
      Check(jetzt==profile[i],"Hauptprofil "+i+" unverändert");
   }
   Log("Sprungprobe OK · "+summe+" Sprünge in "+demos+" von 3 Demos");
   Application.Quit(0);
 }
}
}
