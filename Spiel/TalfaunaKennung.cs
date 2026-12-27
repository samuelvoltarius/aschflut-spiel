using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Stabile Tierkennung und Erfassung der Talfauna (Z51.1, Z51.5). Nur lesend: ändert weder
// Ziel noch Position noch Zufallszustand. Die Kennung hängt an Art, Gebiet und vertrautem
// Futterplatz, nicht an der Listenposition (nr). Sie bleibt nach Laden und Wiedereintritt
// gleich, solange die Population gleich erzeugt wird; Darstellung (Nah-/Fernmodell) hat keinen Einfluss.
sealed partial class TalfaunaTal {
 public struct Erfasst {
    public string kennung,grund;
    public int art,gruppe,lage;
    public float radius,uhr;
    public Vector2 start,ziel;
    public bool flieht;
 }
 // Art, Gebiet (Bezirk des Futterplatzes) und Futterplatz in Dezimetern.
 public string Kennung(TalfaunaTier t)=>
    t.art+"-"+g.Bezirk(t.futter)+"@"+RoundToInt(t.futter.x*10)+","+RoundToInt(t.futter.y*10);
 // Für Tests: Tiere (ohne Falter), deren Kennung mehr als einmal vorkommt. Soll 0 sein.
 public int DoppelteKennungen(){
    var gesehen=new HashSet<string>();
    int doppelt=0;
    foreach(var t in tiere)if(t.art!=2&&!gesehen.Add(Kennung(t)))doppelt++;
    return doppelt;
 }
 // Für Tests: Tiere mit eigener Kennung (ohne Falter). Eine Kennung = ein Platz, auch bei mehreren Darstellungen.
 public int KennungenZahl(){
    var gesehen=new HashSet<string>();
    foreach(var t in tiere)if(t.art!=2)gesehen.Add(Kennung(t));
    return gesehen.Count;
 }
 // Diagnose der nahen Gruppe (Spieltest): Tiere, Kennungen, Doppelte, Lagen und zwei kleinste Lücken.
 // Im Plan: Abstand minus Platzradien (Raum zum Auffliegen, beim Raben weit größer als der Körper), kurzzeitig
 // negativ, wenn Tiere aneinander vorbeilaufen. Zwischen Körpern: erst hier hieße negativ mögliche Berührung.
 // Null, wenn niemand in der Nähe ist.
 public string NahDiagnose(Vector2 mitte,float radius){
    var gesehen=new HashSet<string>();
    var nah=new List<TalfaunaTier>();
    int doppelt=0,traenke=0,schlaf=0,flucht=0;
    foreach(var t in tiere){
       if(t.art==2||(t.ort-mitte).sqrMagnitude>radius*radius)continue;
       nah.Add(t);
       if(!gesehen.Add(Kennung(t)))doppelt++;
       if(t.lage==1)traenke++;else if(t.lage==2)schlaf++;
       if(t.flieht&&t.unterwegs)flucht++;
    }
    if(nah.Count==0)return null;
    float luecke=1e9f,koerper=1e9f;
    for(int i=0;i<nah.Count;i++)for(int j=i+1;j<nah.Count;j++){
       float d=(nah[i].ort-nah[j].ort).magnitude;
       luecke=Min(luecke,d-PlatzRadius(nah[i].art)-PlatzRadius(nah[j].art));
       koerper=Min(koerper,d-Koerper(nah[i])-Koerper(nah[j]));
    }
    return "Talfauna nah · "+nah.Count+" Tiere · "+gesehen.Count+" Kennungen · doppelt "+doppelt+" · Tränke "+traenke+
           " · Schlaf "+schlaf+" · Flucht "+flucht+(nah.Count>1?" · kleinste Lücke im Plan "+(RoundToInt(luecke*10)/10f).ToString("0.0")+" m, zwischen Körpern "+(RoundToInt(koerper*10)/10f).ToString("0.0")+" m":"");
 }
 public Erfasst Erfasse(TalfaunaTier t){
    // flieht bleibt nach der Landung gesetzt; Flucht gilt nur, solange das Tier wirklich unterwegs ist.
    bool flucht=t.flieht&&t.unterwegs;
    string grund=flucht?"Flucht":t.lage==1?"Tränke":t.lage==2?"Schlafplatz":t.lage==3?"Rast":
                 t.hatPlatz&&t.platz!=t.futter?"Standort nach Deckung, Wetter, Tageszeit":"vertrauter Futterplatz";
    return new Erfasst{kennung=Kennung(t),grund=grund,art=t.art,gruppe=g.Bezirk(t.futter),lage=t.lage,
                       radius=PlatzRadius(t.art),uhr=tag,start=t.unterwegs?t.start:t.ort,ziel=t.unterwegs?t.ziel:t.heim,flieht=flucht};
 }
}
}
