"""Haltbarkeit am Server (O140): Kleidung, Rüstung und Waffen nutzen sich ab und werden geflickt.

Zahlen und Rechenweg wie in Spiel/Haltbarkeitszahlen.cs (O139), test_haltbarkeit.py vergleicht sie. Zustand in Tausendsteln, 1000 = heil.
Der Zustand steht bei der Figur (`Held.zustand`: Gewand, Armteile, Stiefel, Waffe samt Schild) oder beim Einzelstück (`stueck.zustand`).
Das Spiel schickt nur den Wunsch zu flicken. Laufen, Fehlschläge und Duelle kosten nichts, und kein Stück geht je verloren.
"""
from __future__ import annotations
from fractions import Fraction
from besitz import Buchung, VORLAGEN, WARENNAME, bezeichnung, ruhig
from kern import VOLL, prozent, pruefe, zahl
from klassen import KLASSEN, LEBEN, TANK, rolle

VOLL_AB, WARNUNG, BEHELF = 300, 400, 200
JE_LEBEN, JE_NIEDERLAGE, SCHRITTE = 6, 20, 20
TANK_ANTEIL = .5      # Je Treffer, nicht bei Niederlagen und Waffe: Wer als Tank spielt, bekommt weit mehr ab.
FOLGE = (0, 0, 1, 0, 2)
WAFFE_LUECKE, WAFFE_SEKUNDEN, WAFFE_LEER, WAFFE_FREI_BIS = 3., 15., 700, 4
LOHN = Fraction(3), Fraction(2), Fraction(2, 5)      # Grund, je Rang, je Stufe
STOFF, LEDER, METALL, HOLZ = range(4)
BERUF = ("schneider", "schneider", "schmied", "schmied")
WARE = ("fell", "fell", "erz", "holz")
MENGE = (2, 1, 1, 1)
SATZ = (METALL, METALL, LEDER, STOFF, METALL, LEDER, STOFF, METALL, LEDER, STOFF, METALL, LEDER)   # je Satz Gewand, Armreif, Stiefel
WAFFENART = {k:METALL if k in ("krieger", "glockenhueter", "schattenklinge") else HOLZ for k in KLASSEN}
WAFFE, PLAETZE = 3, 3      # Platz der Waffe; davor die drei Rüstungsplätze. Schmuck nutzt sich nicht ab.


def zwanzigstel(z):
    """Anteil der Werte eines Rüstungsstücks. Aufgerundet: Nur bei 0 zählt wirklich nichts."""
    return SCHRITTE if z>=VOLL_AB else (z*SCHRITTE+VOLL_AB-1)//VOLL_AB if z>0 else 0


def wert_jetzt(wert, z):
    return (wert*zwanzigstel(z)*2+SCHRITTE)//(2*SCHRITTE)


def waffenkraft(z):
    """Schadensanteil in Tausendsteln."""
    return VOLL if z>=VOLL_AB else WAFFE_LEER+(VOLL-WAFFE_LEER)*max(0, z)//VOLL_AB


def preis(z, art, rang, stufe, umsonst=False):
    """(Münzen, Menge der Ware) für ein ganzes Ausbessern."""
    if z>=VOLL or umsonst:
        return 0, 0
    schaden = Fraction(VOLL-z, VOLL)
    return max(1, round(schaden*(LOHN[0]+LOHN[1]*rang+LOHN[2]*stufe))), MENGE[art] if 2*schaden>=1 else 0


class Haltbarkeit:
    def __init__(self, w):
        self.w, self.db = w, w.buch.db
        self.rest, self.folge, self.uhr = {}, {}, {}     # Bruchteile, Zähler der Treffer, letzter Waffentreffer. Nur im Speicher.
        w.haltbarkeit = self
        w.aktionen.update(flickstand=self.lesen, flicken=self.flicken)

    def abgang(self, h):
        for d in (self.rest, self.folge, self.uhr):
            d.pop(h.id, None)

    # ---- Abnutzen
    def abnutzen(self, h, platz, menge):
        """Zieht ganze Tausendstel ab und merkt sich den Bruchteil. Was nicht getragen wird, nimmt keinen Schaden."""
        if not h.getragen&(1<<platz) or h.zustand[platz]<=0 or menge<=0:
            return
        rest = self.rest.setdefault(h.id, [0.]*4)
        rest[platz] += menge
        n = int(rest[platz]+1e-9)
        if n:
            rest[platz] -= n
            vorher = prozent(h.zustand[platz])
            h.zustand[platz] = max(0, h.zustand[platz]-n)
            if prozent(h.zustand[platz])!=vorher:
                self.w.aenderung.add(h.id)

    def treffer(self, h, schaden):
        """Nur was wirklich ankommt. Der Server kennt keine Trefferhöhe, deshalb geht es reihum."""
        if schaden>0:
            n = self.folge[h.id] = self.folge.get(h.id, -1)+1
            self.abnutzen(h, FOLGE[n%len(FOLGE)], JE_LEBEN*(TANK_ANTEIL if rolle(h)==TANK else 1)*min(1, schaden/LEBEN))

    def niederlage(self, h):
        for j in range(PLAETZE):
            self.abnutzen(h, j, JE_NIEDERLAGE)

    def waffe(self, h):
        """Ein eigener Treffer oder ein abgewehrter Schlag kostet die Zeit seit dem vorigen. Mehrere im selben Takt zählen einmal."""
        jetzt, zuletzt = self.w.heute, self.uhr.get(h.id)
        self.uhr[h.id] = jetzt
        if zuletzt!=jetzt:
            self.abnutzen(h, WAFFE, min(WAFFE_LUECKE, WAFFE_LUECKE if zuletzt is None else jetzt-zuletzt)/WAFFE_SEKUNDEN)

    # ---- Flicken
    def teile(self, h, stueck=None):
        """Alles Beschädigte, was die Figur bei sich hat, mit Preis. `stueck`: nur dieses Einzelstück, auch heil."""
        r, k = [], KLASSEN[h.rolle]
        if stueck is None:
            for j, z in enumerate(h.zustand):
                art = WAFFENART[h.rolle] if j==WAFFE else None
                lohn, menge = preis(z, art, 0, h.stufe, h.stufe<=WAFFE_FREI_BIS) if j==WAFFE else (0, 0)     # Startkleidung flickt jeder umsonst.
                r.append(self.zeile(j, 0, k.startteile[1] if j==WAFFE else f"{k.startteile[0]}, {('Gewand', 'Armteile', 'Stiefel')[j]}", z, art, lohn, menge))
        for s in self.db.execute("SELECT * FROM stueck WHERE besitzer=? AND ort='tasche' AND (zustand<? OR id=?) ORDER BY id", (h.id, VOLL, stueck or 0)).fetchall():
            _, fach, satz = VORLAGEN[s["vorlage"]]
            if fach<PLAETZE and stueck in (None, s["id"]):
                art = SATZ[satz*3+fach]
                r.append(self.zeile(-1, s["id"], bezeichnung(s["vorlage"]), s["zustand"], art, *preis(s["zustand"], art, s["guete"], s["stufe"])))
        return r

    @staticmethod
    def zeile(platz, stueck, name, z, art, lohn, menge):
        return dict(platz=platz, stueck=stueck, name=name, tausendstel=z, zustand=prozent(z), beruf=BERUF[art] if art is not None else "",
                    lohn=lohn, ware=WARE[art] if menge else "", menge=menge, behelf=z<BEHELF)

    def lesen(self, h, d):
        self.zeigen(h.id)
        return "Zustand gelesen."

    def zeigen(self, held):
        h = self.w.held.get(held)
        if h is not None:
            self.w.sag(h, "flickstand", teile=self.teile(h), warnung=prozent(WARNUNG))

    def flicken(self, h, d):
        """Ein Stück ausbessern: `platz` (0 bis 3) oder `stueck`. `lohn` ist der Preis, den der Spieler gesehen und bestätigt hat.

        Mit `behelf` flickt die Figur selbst, umsonst, aber nur bis zu einem Fünftel.
        """
        behelf = d.get("behelf", False)
        pruefe(type(behelf) is bool and ("platz" in d)!=("stueck" in d), "Genau ein Stück zum Flicken wählen.")
        with Buchung(self.w) as b:
            ruhig(self.w, h.id)
            lauf = self.w.muehle.lauf(h) if hasattr(self.w, "muehle") else None
            pruefe(lauf is None or not lauf.kampf(), "Erst nach dem Kampf.")
            if "platz" in d:
                t = self.teile(h)[zahl(d["platz"], 0, WAFFE)]
            else:
                t = next(iter(self.teile(h, zahl(d["stueck"]))), None)
                pruefe(t, "Dieses Stück liegt nicht in deiner Tasche oder nutzt sich nicht ab.")
            pruefe(t["tausendstel"]<VOLL, f"{t['name']} ist heil.")
            lohn, menge, neu = t["lohn"], t["menge"], VOLL
            if behelf:
                pruefe(t["behelf"], "Der Notbehelf hilft nur bei fast zerschlissenen Stücken.")
                lohn, menge, neu = 0, 0, BEHELF
            else:
                pruefe(zahl(d.get("lohn"), 0)==lohn, "Der Preis hat sich geändert. Bitte neu ansehen.")
            if menge:
                b.ware_frei(h.id, t["ware"])
                b.ware(h.id, "tasche", t["ware"], -menge)
            if lohn:
                b.gold(h.id, -lohn)
                b.kasse(t["beruf"], lohn)
            if t["stueck"]:
                b.db.execute("UPDATE stueck SET zustand=? WHERE id=?", (neu, t["stueck"]))
            else:
                b.held(h.id).zustand[t["platz"]] = neu
            antwort = f"{t['name']} "+("ist notdürftig geflickt." if behelf else "ist wieder heil.")
            if lohn:
                antwort += f" {lohn} Münze{'n' if lohn>1 else ''}"+(f" und {menge} {WARENNAME[t['ware']]}" if menge else "")+"."
            nr = b.beleg(h.id, "flicken", dict(platz=t["platz"], stueck=t["stueck"], von=t["tausendstel"], auf=neu, lohn=lohn, ware=t["ware"] if menge else "", menge=menge), nr=d["nr"])
            self.w.buch.quittieren(nr, [(h.id, d, antwort)], {})
            b.erledigt.append(lambda:self.zeigen(h.id))
        return antwort
