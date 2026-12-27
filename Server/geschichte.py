"""Hauptgeschichte: der Fortschritt jeder Figur liegt am Server, je Schritt genau eine Zeile.

Drei Leittiere stehen in der offenen Welt und gelten für alle. Ob ihr Fall die eigene Geschichte weiterbringt, entscheidet
der Stand der Figur. Kein Schritt ändert, was andere sehen. Weitere Kapitel brauchen nur Einträge in SCHRITTE.
Vorbild im Spiel: Spiel/Buch.cs (Wegweiser) und Spiel/Herkunftsweg.cs. Handlung: Doku/Geschichte/Handlungsbogen.md.
"""
from __future__ import annotations
from dataclasses import dataclass
import math

import besitz
from besitz import Buchung, WARENNAME
from kampf import LEITTIERE
from kern import pruefe, zahl

from stufen import EP  # Stufentabelle (O60)
HAUPT_EP, NEBEN_EP = EP["Hauptauftrag"], EP["Auftrag"]
NAHE = 5.
TOR_SUED, TOR_NORD, TOR_NAHE, TOR_GRUPPE = (0., -20.5), (0., -27.), 6., 25.


@dataclass(frozen=True)
class Weg:
    """Eine Art, den Schritt zu tun. Ein Schritt mit mehreren Wegen braucht nur einen davon."""
    hinweis: str
    fertig: str
    x: float = 0.
    z: float = 0.
    sieg: int = 0            # Kennung eines Leittiers, -1 für jeden Gegner
    ware: tuple = ()         # (Ware, Menge), wird abgegeben
    guete: int = 0           # ein eigenes Einzelstück ab dieser Güte zeigen


@dataclass(frozen=True)
class Schritt:
    strang: str              # haupt oder herkunft
    titel: str
    wege: tuple
    nach: tuple = ()
    ep: int = 0
    herkunft: int = 0        # nur für diese Herkunft, 0 für alle
    stueck: int = 0          # Güte eines Einzelstücks zum Abschluss


GLUT, NEBEL, KRONE = LEITTIERE
MEILER, MOOS, PFAEHLE = (-60., 88.), (58., -26.), (21., 51.)
SCHRITTE = {
    "ufer": Schritt("haupt", "In der Schmiedewacht", (
        Weg("Nimm die Jägertasche in der Schmiedewacht an dich.", "Die Tasche gehörte jemandem, den hier keiner mehr nennen kann. Jetzt trägst du sie.", 1.82, 55.25),), ep=NEBEN_EP//3),
    "glutpanzer": Schritt("haupt", "Der schwarze Schmelzer", (
        Weg("Der Glutpanzer ist unruhig, er spürt die nächste Flut. Stell ihn im roten Kessel.", "Der Glutpanzer liegt still. Du hast geholfen, den Westen zu beruhigen.", sieg=GLUT),), ("ufer",), HAUPT_EP),
    "nebelfluegel": Schritt("haupt", "Stimme der Gischt", (
        Weg("Der Nebelflügel zieht Wasser aus dem See. Stell ihn am Sturmweiher.", "Der Wirbel am Sturmweiher ist fort. Du hast geholfen, den Osten zu beruhigen.", sieg=NEBEL),), ("ufer",), HAUPT_EP),
    "kronenhirsch": Schritt("haupt", "Hüter der gebrochenen Glocke", (
        Weg("Das stumme Tor lässt dich durch. Folge dem Pilgerstieg nach Norden bis zur Glockenwarte.", "Der Kronenhirsch senkt das Geweih. Die Glocke ruft nicht länger mit seiner Stimme.", sieg=KRONE),),
        ("glutpanzer", "nebelfluegel"), HAUPT_EP),
    "flutglocke": Schritt("haupt", "Die Flutglocke", (
        Weg("Kehr in die Schmiedewacht zurück und läute die Flutglocke.", "Der Ton ist wieder dein eigener Name. Der Bruch ist ruhig, bis das Wasser wiederkommt.", -7.42, 48.16),),
        ("kronenhirsch",), HAUPT_EP, stueck=3),

    "asche.ort": Schritt("herkunft", "Wachglut am Kohlenmeiler", (
        Weg("Such den Kohlenmeiler auf, den Brandplatz deines Volkes.", "Am Kohlenmeiler liegt kalte Asche. Er wartet auf einen Funken.", *MEILER),), herkunft=1),
    "asche.spur": Schritt("herkunft", "Eine neue Glut", (
        Weg("Hol eine Glut aus dem Kampf mit einem Schlackenwächter.", "Die Glut aus dem Kampf hält. Kehre zum Kohlenmeiler zurück.", sieg=-1),
        Weg("Oder schlage am Funkenamboss einen Funken.", "Der Funke vom Funkenamboss ist bereit. Kehre zum Kohlenmeiler zurück.", -4.65, 52.26)), ("asche.ort",), herkunft=1),
    "asche.ende": Schritt("herkunft", "Die Wachglut", (
        Weg("Bring die Glut zum Kohlenmeiler.", "Die Wachglut des Aschenvolks brennt wieder.", *MEILER),), ("asche.spur",), NEBEN_EP, 1),

    "gezeiten.ort": Schritt("herkunft", "Klares Wasser an den Moosstufen", (
        Weg("Such die Moosstufen auf, die Quellen deines Volkes.", "Die Moosstufen führen trübes Wasser. Der Quell wartet auf klares.", *MOOS),), herkunft=2),
    "gezeiten.spur": Schritt("herkunft", "Ein klarer Lauf", (
        Weg("Schöpfe Wasser am Quellstein in der Schmiedewacht.", "Das Wasser vom Quellstein ist geschöpft. Kehre zu den Moosstufen zurück.", 4.84, 53.42),
        Weg("Oder zeige an den Moosstufen ein eigenes seltenes Stück.", "Das Stück trägt ein Flutzeichen. Du kennst die Hand, die es ritzte.", *MOOS, guete=2)), ("gezeiten.ort",), herkunft=2),
    "gezeiten.ende": Schritt("herkunft", "Der neue Lauf", (
        Weg("Kläre die Quelle an den Moosstufen.", "Die Quelle läuft klar. Das Gezeitenvolk liest den Lauf wieder.", *MOOS),), ("gezeiten.spur",), NEBEN_EP, 2),

    "hirten.ort": Schritt("herkunft", "Herdenzeichen an den alten Pfählen", (
        Weg("Such die alten Pfähle auf, das Gatter deines Volkes.", "An den alten Pfählen fehlt das Herdenzeichen. Der Zug wartet am Gatter.", *PFAEHLE),), herkunft=3),
    "hirten.spur": Schritt("herkunft", "Das fehlende Zeichen", (
        Weg("Nimm einem Schlackenwächter das Herdenzeichen ab.", "Das Herdenzeichen ist gewonnen. Kehre zu den alten Pfählen zurück.", sieg=-1),
        Weg("Oder lege an den Pfählen einen Heiltrank als Wegzehrung nieder.", "Die Wegzehrung liegt bereit. Der rechte Ton fällt dir wieder ein.", *PFAEHLE, ware=("trank", 1))), ("hirten.ort",), herkunft=3),
    "hirten.ende": Schritt("herkunft", "Der Zug findet heim", (
        Weg("Häng das Herdenzeichen an den Pfahl.", "Die Glockenhirten finden den Weg.", *PFAEHLE),), ("hirten.spur",), NEBEN_EP, 3),
}

SCHEMA = """
CREATE TABLE IF NOT EXISTS geschichte (
    held INTEGER NOT NULL REFERENCES akteur(id), schritt TEXT NOT NULL, weg INTEGER NOT NULL, tag INTEGER NOT NULL,
    PRIMARY KEY(held,schritt)) WITHOUT ROWID;
"""
besitz.TABELLEN.append("geschichte")


class Geschichte:
    def __init__(self, w):
        self.w, self.db = w, w.buch.db
        self.gesehen = set()
        besitz.anlegen(self.db)
        besitz.anlegen(self.db, SCHEMA)
        w.geschichte = self
        w.module.append(self)
        w.aktionen.update(geschichte=self.zeigen, geschichteTun=self.tun, geschichteTor=self.tor)

    def figuren(self): return {}
    def sichern(self): pass
    def beitritt(self, h): pass
    def tick(self, dt): pass

    def abgang(self, h):
        self.gesehen.discard(h.id)

    # ---- Stand einer Figur
    def getan(self, i):
        return {s:w for s, w in self.db.execute("SELECT schritt,weg FROM geschichte WHERE held=?", (i,)) if s in SCHRITTE}

    def offen(self, i, herkunft, getan=None):
        getan = self.getan(i) if getan is None else getan
        return [n for n, s in SCHRITTE.items() if n not in getan and s.herkunft in (0, herkunft) and all(v in getan for v in s.nach)]

    def tun_schritt(self, b, i, name, weg):
        """Schreibt den Schritt in die laufende Buchung. Der Schlüssel der Tabelle lässt ihn nur einmal zu."""
        s = SCHRITTE[name]
        self.db.execute("INSERT INTO geschichte VALUES(?,?,?,?)", (i, name, weg, self.w.beute.jetzt()//86400))
        t = s.wege[weg].fertig
        if s.ep:
            self.w.beute.lernen(b, i, s.ep)
            t += f" {s.ep} EP."
        if s.stueck:
            vorlage = self.w.beute.zufall.choice(sorted(besitz.VORLAGEN))
            nr = self.db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES(?,?,?,?,'post')", (vorlage, s.stueck, b.held(i).stufe, i)).lastrowid
            t += f" Dazu: {besitz.bezeichnung(vorlage)} ({besitz.SELTENHEIT[s.stueck]})."
            self.w.schmiede.erreicht(b, i, vorlage, b.held(i).stufe)
            if not self.w.beute.geben(b, i, stueck=nr):
                t += " Deine Tasche ist voll, das Stück liegt sieben Tage bei der Post."
        b.erledigt.append(lambda:self.melden(i, name))
        return t

    def sieg(self, b, v, mit):
        """Ein Gegner fällt, in derselben Buchung wie die Beute. Liefert je Figur den Zusatz zur Meldung."""
        r = {}
        for i in mit:
            offen = self.offen(i, b.held(i).herkunft)
            for name in offen:
                weg = next((k for k, g in enumerate(SCHRITTE[name].wege) if g.sieg==v.id or g.sieg==-1 and v.id not in LEITTIERE), None)
                if weg is not None:
                    r[i] = r.get(i, "")+" "+self.tun_schritt(b, i, name, weg)
            if v.id in LEITTIERE and i not in r:
                getan = self.getan(i)
                name = next(n for n, s in SCHRITTE.items() if s.wege[0].sieg==v.id)
                fehlt = [SCHRITTE[n].titel for n in SCHRITTE[name].nach if n not in getan]
                if name not in getan and fehlt:
                    r[i] = " Für deine Geschichte zählt das erst nach: "+", ".join(fehlt)+"."
        return r

    # ---- Befehle
    def bereit(self, h):
        k = self.w.kampf
        pruefe(h.hp>0 and not h.duel and h.id not in self.w.unsichtbar and k.wege.feld(h) is k, "Gerade nicht möglich.")
        pruefe(h.id not in k.anlauf and self.w.heute>=h.bereit, "Erst nach dem Kampf.")
        pruefe(not any(str(h.id) in m.beitraege and math.dist((m.x, m.z), (h.x, h.z))<20 for m in k.menge.values()), "Erst nach dem Kampf.")

    def tun(self, h, d):
        name, nr = d.get("schritt"), zahl(d.get("weg", 0), 0, 9)
        pruefe(type(name) is str and name in SCHRITTE, "Diesen Schritt gibt es nicht.")
        s = SCHRITTE[name]
        self.bereit(h)
        with Buchung(self.w) as b:
            getan = self.getan(h.id)
            pruefe(name not in getan, "Das hast du schon getan.")
            pruefe(name in self.offen(h.id, h.herkunft, getan), "So weit ist deine Geschichte noch nicht.")
            pruefe(nr<len(s.wege), "Diesen Weg gibt es nicht.")
            weg = s.wege[nr]
            pruefe(not weg.sieg, "Das entscheidet sich im Kampf.")
            pruefe(math.dist((h.x, h.z), (weg.x, weg.z))<=NAHE, "Geh näher heran.")
            if weg.guete:
                pruefe(self.db.execute("SELECT 1 FROM stueck WHERE besitzer=? AND ort='tasche' AND guete>=?", (h.id, weg.guete)).fetchone(),
                       "Dafür brauchst du ein eigenes seltenes Stück in der Tasche.")
            if weg.ware:
                ware, n = weg.ware
                pruefe(h.beutel.get(ware, 0)>=n, f"Dir fehlt {n} {WARENNAME[ware]}.")
                b.ware_frei(h.id, ware)
                b.ware(h.id, "tasche", ware, -n)
            antwort = self.tun_schritt(b, h.id, name, nr)
            beleg = b.beleg(h.id, "geschichte", dict(schritt=name, weg=nr), {h.id:antwort}, nr=d["nr"])
            self.w.buch.quittieren(beleg, [(h.id, d, antwort)], {})
        return antwort

    def darf_durch(self, i):
        getan = self.getan(i)
        return all(v in getan for v in SCHRITTE["kronenhirsch"].nach)

    def tor(self, h, d):
        """Das stumme Tor bleibt für alle sichtbar geschlossen und lässt nur einzelne Figuren durch. Zurück darf jede."""
        self.bereit(h)
        sued, nord = (math.dist((h.x, h.z), p)<=TOR_NAHE for p in (TOR_SUED, TOR_NORD))
        pruefe(sued or nord, "Geh näher an das stumme Tor.")
        nord = nord and (not sued or h.z<(TOR_SUED[1]+TOR_NORD[1])/2)
        if not nord:
            mit = [self.w.held[j] for j in self.w.gruppen.partner.get(h.id, ()) if j in self.w.held and j!=h.id]
            pruefe(self.darf_durch(h.id) or any(math.dist((p.x, p.z), (h.x, h.z))<=TOR_GRUPPE and self.darf_durch(p.id) for p in mit),
                   "Das Tor bleibt stumm. Erst müssen Glutpanzer und Nebelflügel Ruhe geben.")
        pruefe(not self.db.execute("SELECT 1 FROM begleitung WHERE held=? AND art IN ('tier','wagen')", (h.id,)).fetchone(),
               "Tier und Wagen passen nicht hindurch. Erst abspannen.")
        self.w.abbruch(h)
        h.x, h.z = TOR_SUED if nord else TOR_NORD
        h.vx = h.vz = 0.
        self.w.uebergabe(h)
        self.w.aenderung.add(h.id)
        return "Du stehst wieder vor dem Tor." if nord else "Das Tor lässt dich durch. Der Pilgerstieg liegt vor dir."

    # ---- Anzeige, nur für die eigene Figur
    def bild(self, i, herkunft):
        getan = self.getan(i)
        offen = self.offen(i, herkunft, getan)
        r = []
        for n, s in SCHRITTE.items():
            if n in getan:
                r.append(dict(id=n, strang=s.strang, titel=s.titel, stand="fertig", text=s.wege[min(getan[n], len(s.wege)-1)].fertig))
            elif n in offen:
                wege = []
                for k, g in enumerate(s.wege):
                    q = dict(weg=k, art="sieg" if g.sieg else "ort", text=g.hinweis)
                    if g.sieg>0:
                        q.update(ziel=g.sieg, name=LEITTIERE[g.sieg].name, x=LEITTIERE[g.sieg].x, z=LEITTIERE[g.sieg].z)
                    elif not g.sieg:
                        q.update(x=g.x, z=g.z)
                    if g.ware:
                        q.update(ware=g.ware[0], menge=g.ware[1])
                    wege.append(q)
                r.append(dict(id=n, strang=s.strang, titel=s.titel, stand="offen", ep=s.ep, wege=wege))
        return dict(schritte=r, tor=self.darf_durch(i))

    def melden(self, i, neu=""):
        h = self.w.held.get(i)
        if h:
            self.gesehen.add(i)
            self.w.sag(h, "geschichte", neu=neu, **self.bild(i, h.herkunft))

    def stand(self, h):
        if h.id not in self.gesehen:
            self.melden(h.id)

    def zeigen(self, h, d):
        self.melden(h.id)
        return "Geschichte übermittelt."
