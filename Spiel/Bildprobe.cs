using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Bildprobe(){
    Bereit();ZumTitel();Bildgang();
    KlickAuf("Einstellungen");Check(titelUntermenu==1,"Titel öffnet Einstellungen");
    yield return Beleg("Klang");
    KlickAuf("Bild und Spielhilfen");Check(bildSeite&&formate.Count>2,"Titel öffnet Bild");
    yield return Beleg("Bildmenue");
    var alt=Anzeigeformat;var schalter=new[]{"Leuchteffekte","Kamerabewegung bei Treffern","Schadenszahlen","Wegweiser und Tipps"};
    KlickAuf("›");Check(wahlGroesse!=alt,"Anderes Format");KlickAuf("Anwenden");
    Check(entscheidung>0&&Anzeigeformat!=alt,"Wechsel beginnen");yield return Beleg("Format");
    Prueftaste(KeyCode.Escape);Check(entscheidung==0&&Anzeigeformat==alt&&bildSeite,"Auflösung zurück");
    KlickAuf("›");KlickAuf("Anwenden");entscheidung=.00001f;Bildgang();
    Check(entscheidung==0&&Anzeigeformat==alt&&bildSeite,"Rückkehr nach Zeitablauf");
    KlickAuf("‹");KlickAuf("Anwenden");Prueftaste(KeyCode.Return);
    Check(entscheidung==0&&Anzeigeformat!=alt,"Auflösung behalten");
    foreach(string s in schalter)KlickAuf(s);
    Check(!film.glanz&&!hinweise&&!trefferZahl&&!bildStoss,"Alle Schalter aus");
    Prueftaste(KeyCode.Escape);Prueftaste(KeyCode.Escape);
    Check(!bildSeite&&titelUntermenu==0,"Zurück zum Titel");
    KlickAuf("Spiel beginnen");Bildgang();Waehle(0);Eintritt(false);Bildgang();
    Check(fenster=="intro","Erster Besuch im Kloster");KlickAuf("Das Kloster betreten");
    Check(fenster=="","Einleitung abschließen");
    var f=fahrt;
    void Stoss(){
       f.Anstoss("zahl",f.p.ort,text:"102",hoehe:2.38f);f.Anstoss("hurt",f.p.ort);
       Bildgang();
    }
    Stoss();Check(zahlen.Count==0&&Kamerabewegung()==Vector3.zero&&!zeiger,"Anzeige und Stoss aus");
    yield return Beleg("Ohne");Check(film.stufen==0,"Keine Zusatzpassagen");
    film.glanz=true;Foto("MitGlanz",bQA,hQA);Check(film.stufen==5,"Lichtpyramide");film.glanz=false;
    Prueftaste(KeyCode.Escape);var zeit=f.k.zeit;
    KlickAuf("Klang und Darstellung");Check(fenster=="optionen","Einstellungen aus Pause");yield return Beleg("ReiseKlang");
    KlickAuf("Bild und Spielhilfen");Check(bildSeite,"Bildmenü in der Pause");yield return Beleg("ReiseBild");
    if(Flag("--fenster")){
       foreach(var wh in new[]{new Vector2Int(960,540),new Vector2Int(1280,720),new Vector2Int(1397,853),
                   new Vector2Int(1600,900),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(1033,1021)}){
           bQA=wh.x;hQA=wh.y;
           yield return Beleg("Format"+wh.x);
           Check(fenster=="optionen"&&bildSeite,"Offene Bildseite");
           KlickAuf(schalter[0]);Check(film.glanz,"Format-Schalter "+wh.x);KlickAuf(schalter[0]);Check(!film.glanz,"Zurück "+wh.x);
       }
       bQA=1440;hQA=900;Bildgang();
    }
    foreach(string s in schalter)KlickAuf(s);
    Check(film.glanz&&hinweise&&trefferZahl&&bildStoss,"Alle Schalter an");
    KlickAuf("Zurück");Check(!bildSeite&&fenster=="optionen","Zurück zur Konfiguration");
    Prueftaste(KeyCode.Escape);Check(fenster=="pause"&&f.k.zeit==zeit,"Spiel bleibt angehalten");
    Prueftaste(KeyCode.Escape);f.k.offen[5]=true;f.k.gefahr=0;neuBis=0;Bildgang();
    var ziel=f.Wegweiser();var d=ziel.p-f.p.ort;spielWinkel=Fahrt.Winkel(d)-PI*.5f;
    Stoss();var p=Kamerabewegung();
    Check(zahlen.Count==1&&p.sqrMagnitude>0,"Zahl und Bewegung an");
    Check(zeiger,"Zeiger aktiv "+d+" "+ziel.name);
    yield return Beleg("Richtung");
    Prueftaste(KeyCode.Escape);var v=Kamerabewegung();for(int i=0;i<9;i++)Bildgang(.044f);
    Check(Kamerabewegung()==v&&v.sqrMagnitude>0,"Stopp während Pause");
    Prueftaste(KeyCode.Escape);for(int i=0;i<22;i++)Bildgang(.044f);
    Check(Kamerabewegung()==Vector3.zero&&zahlen.Count==0,"Stoß abgeklungen");
    f.k.gefahr=2;Bildgang();Check(!zeiger,"Kampf verdeckt Wegmarke");
    f.k.gefahr=0;f.route.Add(ziel.p);Bildgang();Check(!zeiger,"Route ersetzt Wegmarke");
    ZumTitel();Bildgang();yield return null;Log("Bildprobe OK · Titel, Pause, vier Schalter, Formatwechsel im Testpuffer, Wegmarke, Stoß");Application.Quit(0);
 }
}
}
