using UnityEngine;
using System;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 KeyCode testTaste=KeyCode.None;
 Vector2 klickOrt=new Vector2(-100,-100);
 bool pruefKlick,pruefRechts;
 int bQA=1440,hQA=900;
 void Bildgang(float dt=.016f,KeyCode taste=KeyCode.None){
   testTaste=taste;Rahmen(dt,bQA,hQA);
   testTaste=KeyCode.None;pruefKlick=pruefRechts=false;klickOrt=new Vector2(-100,-100);
 }
 void Prueftaste(KeyCode key)=>Bildgang(.022f,key);
 void Klicke(float x,float y,bool rechts=false){
    klickOrt=new Vector2(x,y);pruefKlick=!rechts;pruefRechts=rechts;Bildgang();
 }
 IEnumerator Beleg(string name){
   Bildgang();yield return null;Bildgang();yield return null;
   Foto(name,bQA,hQA);
 }
 IEnumerator Reiseklick(){
   Bereit();ZumTitel();Bildgang();Prueftaste(KeyCode.DownArrow);
   Prueftaste(KeyCode.Return);
   Check(ort==Ort.Wahl,"Vom Titel zur Wahl");
   Bildgang();
   Waehle(1);Eintritt(false);Bildgang();
   var f=fahrt;var s=f.s;
   Check(fenster=="intro"&&!ton.Pausiert,"Einleitung mit Ton");
   yield return Beleg("Prolog");Prueftaste(KeyCode.Return);
   yield return Beleg("Zuflucht");
   Check(fenster==""&&s.Tasche==0,"Noch keine Beute");
   var ort1=f.g.shrines[5].P;
   Check(f.Weg(ort1,5),"Schatzweg");
   for(int i=0;i<80&&f.k.beute.Count<2;i++)Bildgang(.034f);
   Check(f.k.offen[5]&&f.k.beute.Count==2,"Erste Truhe");
   yield return Beleg("Fund");
   for(int i=0;i<2;i++){if(f.Nah()<0)f.p.ort=f.k.beute[0].ort;Prueftaste(KeyCode.E);}
   Check(f.k.beute.Count==0&&s.Tasche==2,"Zwei Teile aufnehmen");
   Prueftaste(KeyCode.I);yield return Beleg("Inventar");
   Check(katalogLicht&&(cam.cullingMask&(1<<27))==0,"Figur freigestellt");
   Check(ratgeber.kopf.haar.menge==0&&held.haar.menge>0,"Keine verwaisten Haare im Inventar");
   Check(fenster=="sack"&&tasche.Count==2,"Tasche öffnen");
   int neu=tasche[0].id,slot=tasche[0].slot;
   Klicke(474,297);Klicke(474,297);Bildgang();
   Check(s.aktiv[slot]==neu&&s.Tasche==1,"Doppelklick");
   Check(held.kombination[slot]==s.Getragen(slot).set,"Stück an der Figur");
   KlickAuf("Verstärken    ·    "+s.Getragen(slot).Preis+" Splitter");
   Check(s.Getragen(slot).up==1,"Verstärken");
   Klicke(474,297);Klicke(1319,672);
   var a=s.Finde(ausgewaehlt);
   Check(a.fest&&a.id!=neu,"Schutz");
   Klicke(1314,794);Check(verarbeiten<0,"Geschützt beim Zerlegen");
   Klicke(1319,672);Klicke(1314,794);Check(verarbeiten==a.id,"Rückfrage");
   Klicke(1307,755);Check(verarbeiten<0&&s.Finde(a.id)==a,"Abbruch");
   Klicke(1314,794);Klicke(1145,755);Bildgang();
   Check(s.Finde(a.id)==null,"Zerlegen");
   f.Punkte(Stufentempo.Grenze(s.level));Bildgang();Prueftaste(KeyCode.K);yield return Beleg("Runen");
   int frei=s.Punkte;Klicke(678,310);
   Check(s.Punkte==frei-1,"Rune erhöhen");
   Klicke(583,310);Check(s.Punkte==frei,"Rückerstattung");
   Prueftaste(KeyCode.Escape);Check(Frei,"Weiter nach Runen");
   yield return Beleg("ZurueckImHof");
   Check(ratgeber.kopf.haar.menge>0,"Haare nach Inventar");
   int erwartet=f.s.folge;for(int i=0;i<43;i++)f.Fall(f.p.ort,i%5,i%5,i%4);
   f.Fall(f.p.ort,sig:0);
   Prueftaste(KeyCode.I);Klicke(805,166);
   Check(s.Tasche==44&&f.k.beute.Count==0,"Bergen");
   Klicke(479,298);yield return Beleg("Voll");
   Prueftaste(KeyCode.Escape);Prueftaste(KeyCode.Escape);
   Check(fenster=="pause","Pause");
   yield return Beleg("Pause");
   var zeit=f.k.zeit;
   Klicke(620,479);
   Check(ort==Ort.Atelier&&held.id==1&&rueckreise==f,"Atelier im Spiel");
   Prueftaste(KeyCode.F2);Bildgang();Klicke(1299,350);
   Check(leiste==7,"Ausrüstung im Atelier");
   Klicke(1129,278);Check(Array.TrueForAll(held.kombination,v=>v==2),"Komplette Reihe");
   Prueftaste(KeyCode.Alpha3);
   for(int i=0;i<18;i++)Bildgang(.035f);
   yield return Beleg("Spielsets");
   Klicke(1351,501);Check(held.kombination[2]==3&&held.kombination[3]==2,"Einzeln wechseln");
   Prueftaste(KeyCode.Escape);Prueftaste(KeyCode.Escape);
   Check(ort==Ort.Reise&&rueckreise==null&&fahrt==f&&fenster=="pause","Rückkehr");
   Check(!katalogLicht&&cam.cullingMask==spielMask,"Licht und Umgebung nach Rückkehr");
   Check(f.s.folge==erwartet+44&&s.Tasche==44&&zeit==f.k.zeit&&held.kombination[2]==s.Getragen(2).set,"Getrennte Kleidung und Pause");
   Check(Speichern(),"Speichern");
   var copy=Spielstand.Lade(1,out var error);
   Check(copy!=null&&copy.aktiv[slot]==neu&&copy.Tasche==44&&copy.Getragen(slot).up==1,"Spielstand "+error);
   Prueftaste(KeyCode.Escape);
   yield return Zusatzklick();
   ZumTitel();Bildgang();yield return null;
   Log("Reiseklick OK");Application.Quit(0);
 }
 IEnumerator RaetselKlick(int id){
    var f=fahrt;bool meer=f.g.Meer;
    void AnOrt(int n){
       f.Stopp();
       var p=f.g.shrines[n].P;f.p.ort=f.g.Nahe(p,.37f,f.Offen,f.p.ort);f.k.gefahr=0;f.k.heimkehr=0;
       InsBild(.03f,true);
       Check(f.Interaktion(n),"Interaktion am Ziel "+n);Bildgang(.001f);
    }
    void Z(int i)=>Prueftaste((KeyCode)((int)KeyCode.Alpha1+i));
    AnOrt(9);Check(fenster=="ton","Klangfenster");
    if(!meer){
       Prueftaste(KeyCode.P);Bildgang(.25f);Bildgang(.75f);
       Check(vortrag==2&&bell==f.e.A[1],"Zweiter Ton");
       yield return Beleg("Glocke");
       Bildgang(.8f);Bildgang(.8f);
       Z((f.e.A[0]+1)%3);Check(antwort=="miss","Falscher Ton");
    }else{
       Z(2);Z(2);Check(antwort=="miss","Falsches Gewicht");
       yield return Beleg("Gewichte");
    }
    for(int r=0;r<2;r++){
       int[] los=meer?r==0?new[]{0,2}:new[]{1,1,2}:f.e.Melodie;
       foreach(int i in los)Z(i);
       Check(f.e.runde==r+1,"Gewicht oder Melodie "+r);
    }
    yield return Beleg("Segen"+id);Prueftaste(KeyCode.Return);
    Check(fenster==""&&f.e.geloest[0],"Zurück nach Melodie");
    foreach(int n in new[]{10,11,12})AnOrt(n);
    if(!meer)f.k.tot[0]=f.k.tot[1]=true;
    AnOrt(13);Check(fenster=="kompass","Kompassfenster");
    yield return Beleg("Kompass"+id);
    for(int j=0;j<3&&!f.e.geloest[2];j++){
       int ziel=meer&&j==2?1:0;
       for(int l=0;l<4&&f.e.ringe[j]!=ziel&&!f.e.geloest[2];l++)Z(j);
    }
    Check(f.e.geloest[2],"Kompass lösen");Prueftaste(KeyCode.Return);
    AnOrt(8);Check(fenster=="gast"&&f.e.Anzahl==3,"Drei Erinnerungen");
    Klicke(841,521);
    Check(amulettWahl==1,"Amulett ausgewählt");yield return Beleg("Lohn"+id);
    Klicke(928,695);Check(f.e.preis==1,"Einmalige Belohnung");Prueftaste(KeyCode.Escape);
    Check(fenster=="","Reise nach Gespräch");Log("Dialog und Rätsel OK · "+id);
 }
 // Merkt Linse und Lage vor dem Fotomodus. Der Rückgabewert prüft, ob alles wieder so steht.
 Action ObjektivMerken(string wo){
    Bildgang(0);
    var stelle=cam.transform.position;var blick=cam.transform.rotation;
    float weit=cam.fieldOfView,nah=cam.nearClipPlane,fern=cam.farClipPlane;
    return ()=>{
       string werte=wo+" · Bildwinkel "+weit+" > "+cam.fieldOfView+" · Nahgrenze "+nah+" > "+cam.nearClipPlane;
       Log("Objektiv · "+werte);
       Check(Abs(cam.fieldOfView-weit)<.01f&&Abs(cam.nearClipPlane-nah)<.0001f&&cam.farClipPlane==fern,"Objektiv zurück · "+werte);
       Check(Vector3.Distance(cam.transform.position,stelle)<.01f&&Quaternion.Angle(cam.transform.rotation,blick)<.1f,"Kamera zurück · "+wo);
    };
 }
 IEnumerator FotoKlick(int id){
    Check(Frei,"Fotostart");
    void Schwenk(){for(int i=0;i<30&&blickMisch<1;i++)Bildgang(.034f);Check(blickMisch>=1,"Kameraschwenk beendet");}
    float bewegung=fahrt.k.zeit;
    var zurueck=ObjektivMerken("Schulterblick "+id);
    Prueftaste(KeyCode.P);
    Check(standbild&&still,"Foto hält das Spiel an");
    for(int i=0;i<3;i++){
       Prueftaste(KeyCode.Alpha1+i);
       Check(motiv==i&&fokusPunkt>.5f,"Bildwahl");
       yield return Beleg("ReiseFoto"+id+"_"+i);
       if(i==0){Aufzeichnen(1366,768);System.IO.File.Move(System.IO.Path.Combine(report,"Spielerbild.png"),System.IO.Path.Combine(report,"Frei"+id+".png"));
          blende=0;Bildgang();Check(film.vordergrund&&film.iris==0,"Kontaktschatten vor den Haaren");
          yield return Beleg("Klar"+id);
       }
    }
    Prueftaste(KeyCode.H);Check(versteckt&&bewegung==fahrt.k.zeit,"Zeit und Anzeige");
    Prueftaste(KeyCode.Escape);Check(!standbild&&Frei&&!versteckt&&!film.vordergrund,"Fortsetzen");
    zurueck();
    // Die Übersicht hat einen anderen Bildwinkel als der Schulterblick. Beide müssen unverändert zurückkommen.
    Prueftaste(KeyCode.V);Schwenk();Check(!Schulter&&Frei,"Übersicht für Foto");
    zurueck=ObjektivMerken("Übersicht "+id);
    Prueftaste(KeyCode.P);Prueftaste(KeyCode.Alpha1);Bildgang(0);
    Check(standbild&&cam.fieldOfView<12&&cam.nearClipPlane>1,"Fotolinse aus der Übersicht");
    Prueftaste(KeyCode.Escape);Check(!standbild&&Frei,"Fortsetzen in der Übersicht");
    zurueck();
    Prueftaste(KeyCode.V);Schwenk();Check(Schulter&&Frei,"Schulterblick nach Foto");
    Log("Foto · "+id+" · drei Ansichten, Standbild, Datei, Weiter");
 }
 IEnumerator Zusatzklick(){
    for(int id=0;id<2;id++){
      if(id>0){fahrt.Reise(id);Einschiffen(fahrt);Bildgang();}
      var f=fahrt;
      yield return FotoKlick(id);
      Prueftaste(KeyCode.M);yield return Beleg("Karte"+id);
      Check(fenster=="karte"&&gefunden,"Gebietsziel "+id+" · "+kartenName);
      Klicke(1121,440);
      Check(kartenName==f.g.bosses[0].name&&gefunden,"Boss wählen");
      Klicke(1121,596);
      Check(kartenName==f.g.bosses[2].name&&!gefunden,"Tor verschlossen");
      Klicke(1121,440);Klicke(1173,804);
      Check(fenster==""&&f.route.Count>0,"Weg von Karte");
      f.Stopp();
      var a=f.g.shrines[8];
      f.p.ort=f.g.Nahe(a.P,.37f,f.Offen,f.p.ort);
      InsBild(.03f,true);
      Prueftaste(KeyCode.E);yield return Beleg("Gast"+id);
      Check(fenster=="gast"&&!ton.Pausiert,"Begrüßung mit Stimme "+fenster);
      Klicke(811,757);yield return Beleg("Rat"+id);
      Check(ratSeite==f.Empfehlung()&&ratSeite>=0,"Um Rat bitten");
      Klicke(788,622);Bildgang();
      Check(fenster==""&&f.geselle.art=="point"&&f.e.verfolge>=0,"Hinweis");
      Prueftaste(KeyCode.J);yield return Beleg("Erinnerung"+id);
      Check(fenster=="buch"&&seiteBuch==f.e.verfolge,"Richtige Seite");
      Klicke(241,310);yield return Beleg("Buch"+id);
      Check(seiteBuch==3,"Zur Übersicht");
      Klicke(215,726);
      Check(fenster==""&&f.e.verfolge==-1,"Hauptweg");
      yield return RaetselKlick(id);
    }
 }
}
}
