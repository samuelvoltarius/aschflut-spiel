using UnityEngine;
namespace Aschflut {
// Einhängepunkte einer Klasse im Kampf. Jede neue Klasse leitet davon ab und trägt eine Instanz in Klassenart.Werk ein;
// die eigentlichen Regeln liegen in ihrer Datei als "partial class Fahrt". Ohne Überschreibung gilt das gemeinsame Verhalten.
// Das Werk selbst hat keinen Zustand (es gilt für alle Fahrten zugleich): Zustand gehört in Fahrt, Wanderin.klassenstand oder Gefaehrte.klassenstand.
public class Klassenwerk {
 public static readonly Klassenwerk Ohne=new Klassenwerk();
 // Kunst 0 bis 5 im Augenblick der Wirkung. Klang, Licht, Fokus und Abklingzeit sind schon verbucht. Wahr: gewirkt, die Standardwirkung entfällt.
 public virtual bool Senden(Fahrt f,int kunst,Wache m,Vector2 ziel,Vector2 hand,float hoehe)=>false;
 // Rollenkunst 0 bis 2. Freund-Kunst: wer = Gruppenplatz, m = null. Gegner-Kunst: zuerst wer = -1 und m = null (Umkreis), danach mit geprüftem Ziel m.
 public virtual bool Rolle(Fahrt f,int i,int wer,Wache m)=>false;
 public virtual void Treffer(Fahrt f,Wache m,int schaden,int kunst){}      // eigener Treffer, m kann daran gefallen sein
 public virtual void Block(Fahrt f,float menge){}                         // der eigene Schild hat Schaden abgefangen
 public virtual void Tick(Fahrt f,float dt){}                             // jeder Takt, nur solange die Klasse aktiv ist
 public virtual float Faktor(Fahrt f,Wache m,int kunst)=>1;               // auf eigenen Schaden
 public virtual float Leid(Fahrt f,Wache m)=>1;                           // auf Schaden an der Spielfigur
 public virtual void Entfernen(Fahrt f){}                                 // Wechsel von Klasse, Weg oder Belegung: nichts darf nachwirken
 // Eigener Vorrat statt der fünf gemeinsamen Punkte: Diese sammeln und verstärken dann nicht, die Anzeige zeigt Kraftstand (0 bis 1).
 // Den Lernschritt "Klassenkraft nutzen" meldet die Klasse dann selbst mit Lerne(4).
 public virtual bool EigeneKraft=>false;
 public virtual float Kraftstand(Fahrt f)=>0;
 public virtual string Krafttext=>null;                                  // ein Satz: wie der Vorrat steigt und was er bewirkt
 public virtual string Kraftlage(Fahrt f)=>null;                         // Name der jetzigen Lage, etwa Ebbe, Stillwasser, Flut
 public virtual float[] Kraftmarken=>null;                               // Grenzen der Lagen, 0 bis 1
 public virtual bool Lohnt(Fahrt f)=>true;                               // große Künste jetzt am stärksten; nur für Vergleichsrechnung und Anzeige
 public virtual void Bild(Ablauf a,float dt){}                            // eigene Körper und Lichter; läuft für jede Klasse in jedem Bild, ohne Wirkung sofort zurück
 public virtual void Laden(Kapitel q){}                                   // Spielstand prüfen: Unbrauchbares verwerfen, nie den Stand
 public virtual string Titel(Fahrt f,int kunst)=>null;                    // Kunst 2 bis 5 heißt auf diesem Weg anders
 public virtual string Hinweis(Fahrt f,int kunst)=>null;
 // Begleiter dieser Klasse im Kampf; wahr: der Schritt ist getan.
 public virtual bool Gefaehrte(Fahrt f,Gefaehrte c,float dt)=>false;
 // Jeder Takt eines lebenden Begleiters im Kampf, auch während er wirkt, läuft oder ausweicht: für alles, was sich mit der Zeit füllt.
 public virtual void GefaehrteTakt(Fahrt f,Gefaehrte c,float dt){}
 // Helfertier: Es ist kein Gruppenplatz, Schaden und Bedrohung zählen für Platz 0.
 public virtual Vector2 Opferort(Fahrt f,Wache m)=>f.p.ort;               // wohin ein Gegner zielt, der es auf Platz 0 abgesehen hat
 public virtual void Flaeche(Fahrt f,Zeichen a,Wache m){}                 // eine Warnfläche löst aus
 public virtual bool Pfuetze(Fahrt f,Zeichen a)=>false;                   // wahr: getroffen
 public virtual bool Faengt(Fahrt f,Vector2 von,Funke schuss)=>false;     // wahr: das Geschoss ist verbraucht
 public virtual bool Haelt(Fahrt f,Wache m,float kraft)=>false;           // wahr: der Hieb gegen Platz 0 trifft das Tier
}
}
