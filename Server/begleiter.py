"""Tiergefährten im Kampf. Ein Tier gehört zu einer Figur, hat eigenes Leben und belegt keinen Platz in der Gruppe.

Sein Schaden, seine Bedrohung und sein Anteil an der Beute zählen für die Figur. Hier stehen nur Regeln; welche Klasse ein
Tier führt und alle Zahlen stehen in klassen.py (`Klasse.gefaehrte`, `Weg.tier*`, `Klassenkunst.tier*`).

Ein Tier kämpft nur mit, solange seine Figur selbst kämpft: Es greift an, was sie in den letzten Sekunden getroffen hat.
Wer danebensteht und nichts tut, bekommt von seinem Tier nichts. Nichts davon wird gespeichert; Leben und Ohnmacht
bleiben beim Abmelden stehen, damit Ab- und Anmelden kein Tier heilt.
"""
from __future__ import annotations
from dataclasses import dataclass, field
import math

import klassen
from kern import AKTION, pruefe
from klassen import KRAFT, LEBEN

AB = 3_000_000       # Kennung: AB + Nummer der Figur
FOLGT = 10.          # So lange nach dem letzten eigenen Treffer der Figur kämpft das Tier weiter
HAELT = 6.           # So lange bleibt ein Gegner nach einem Biss beim Tier, wenn der Weg das vorsieht
SPRUNGZEIT = 1.6
AUSWEICHEN = 9.      # Sekunden, die der neue Platz frei von angesagten Flächen bleiben soll
LAUFWEITE = 9.       # Wo Gegner laufen können, kommen sie von so weit zum Tier
BILD, BILDWEITE, ZUSCHAUER = .2, 40., 8


@dataclass
class Tier:
    id: int
    von: int
    art: klassen.Tierart
    x: float
    z: float
    leben: float = 1.        # Anteil
    seit: float = 0.         # wann `leben` galt, während die Figur abgemeldet ist
    blick: int = 0
    aktion: int = 0
    ohnmacht_bis: float = 0.
    zurueck: bool = False    # zieht sich verletzt zurück
    schild: float = 0.
    schild_bis: float = 0.
    ziel: int = 0
    ziel_bis: float = 0.
    pause_bis: float = 0.
    hieb: float = 0.         # Zeitpunkt des angesetzten Bisses
    grollt: float = 0.       # ab wann es wieder von selbst bindet
    sprung: tuple = ()       # (Gegner, Schaden, spätestens)
    haelt: dict = field(default_factory=dict)  # Gegner: bis wann er das Tier statt der Figur angreift
    gezeigt: tuple = ()
    leute: tuple = ()        # wer es gerade sieht


@dataclass
class Punkt:
    x: float
    z: float


class Gefaehrten:
    def __init__(self, w, wege):
        self.w, self.wege = w, wege
        self.da, self.fort = {}, {}
        self.beisst = self.ohne_waffe = False
        self.naechstes_bild = 0.
        w.module.append(self)
        w.aktionen.update(tierRufen=self.rufen, tierGehen=self.gehen)

    def figuren(self): return {}
    def sichern(self): pass

    def stand(self, h):
        if h.id in self.da:
            self.da[h.id].gezeigt = ()

    # ---- Rufen und Fortschicken
    @staticmethod
    def lehre(h):
        return klassen.KLASSEN[h.rolle].gefaehrte

    def rufen(self, h, d):
        g = self.lehre(h)
        pruefe(g, "Deine Klasse führt kein Tier in den Kampf.")
        art = next((a for a in g.arten if a.kennung==d.get("art")), None)
        pruefe(art, "Dieses Tier kennst du nicht.")
        self.ruhig(h)
        alt = self.da.get(h.id) or self.fort.get(h.id)
        pruefe(h.id not in self.da or alt.art is not art, art.name+" ist schon bei dir.")
        t = Tier(AB+h.id, h.id, art, h.x, h.z)
        if alt:
            # Ein anderes Tier zu rufen heilt nichts: Verletzung und Ohnmacht gelten für den Gefährten, nicht für die Art.
            self.erholen(alt, g)
            t.leben, t.ohnmacht_bis, t.grollt = alt.leben, alt.ohnmacht_bis, alt.grollt
        self.fort.pop(h.id, None)
        self.da[h.id] = t
        self.zeigen(t, h)
        return art.name+" kommt zu dir."

    def gehen(self, h, d=None):
        pruefe(h.id in self.da, "Es ist kein Tier bei dir.")
        self.ruhig(h)
        self.wegtun(h.id)
        return "Dein Tier geht seiner Wege."

    def ruhig(self, h):
        k = self.w.kampf
        pruefe(h.hp>0 and not h.duel, "Gerade nicht möglich.")
        pruefe(h.id not in k.anlauf and self.wege.voll(h).kampf_bis<=self.w.heute, "Erst nach dem Kampf.")

    def abgang(self, h):
        self.wegtun(h.id)

    def wegtun(self, i):
        t = self.da.pop(i, None)
        if t is None:
            return
        self.verabschieden(t, t.leute)
        t.leute = ()
        t.seit = self.w.heute
        t.haelt.clear()
        self.fort[i] = t

    def beitritt(self, h):
        """Wer wiederkommt, findet sein Tier so vor, wie er es verlassen hat."""
        t = self.fort.pop(h.id, None)
        if t is None or not self.lehre(h):
            return
        self.erholen(t, self.lehre(h))
        t.x, t.z, t.gezeigt = h.x, h.z, ()
        t.ziel, t.sprung, t.hieb, t.schild, t.zurueck = 0, (), 0., 0., False
        self.da[h.id] = t

    def erholen(self, t, g):
        """Erholung, während das Tier fort war."""
        if t.seit:
            ab = max(t.seit, t.ohnmacht_bis)
            if t.ohnmacht_bis and self.w.heute>=t.ohnmacht_bis:
                t.leben, t.ohnmacht_bis = max(t.leben, g.erwacht), 0.
            t.leben = min(1., t.leben+max(0., self.w.heute-ab)*g.ruhe)
            t.seit = 0.

    # ---- Auskunft für wege.py, kampf.py und muehle.py
    def kaempft(self, h):
        t = self.da.get(h.id)
        return t is not None and t.leben>0 and not t.ohnmacht_bis and not t.zurueck

    def allein(self, h):
        """Klasse mit Tier, deren Tier gerade nicht mitkämpft."""
        return self.lehre(h) is not None and not self.kaempft(h)

    def bei(self, h):
        """Das kämpfende Tier oder None."""
        return self.da[h.id] if self.kaempft(h) else None

    def vertreter(self, h, v):
        """Das Tier, wenn dieser Gegner es statt der Figur angreift."""
        t = self.bei(h)
        if t is None or t.haelt.get(v.id, 0.)<=self.w.heute:
            return None
        feld = self.wege.feld(h)
        if math.dist((t.x, t.z), (v.x, v.z))>feld.dick(v)+(LAUFWEITE if hasattr(feld, "ziehen") else t.art.weite+2.5):
            return None
        return t

    def angriff(self, h, v):
        """Die Figur selbst hat getroffen: Das Tier folgt ihr auf dieses Ziel."""
        t = self.da.get(h.id)
        if t is not None and not self.beisst:
            t.ziel, t.ziel_bis = v.id, self.w.heute+FOLGT

    def binden(self, h, v, dauer, gewaehlt=False):
        """`gewaehlt`: durch eine Rollenkunst der Figur. Einen Boss hält das Tier nur damit und nur kurz (O137, nur am Server)."""
        t, w = self.bei(h), klassen.weg(h)
        if self.wege.feld(h).stark(v)>1:
            dauer = w.bosshalt if gewaehlt else 0.
        if t is not None and w.tierhaelt and dauer:
            t.haelt[v.id] = max(t.haelt.get(v.id, 0.), self.w.heute+dauer)

    def grollen(self, h, t, feld):
        """Bindet von selbst, was gerade die Figur angreift."""
        q, jetzt = klassen.weg(h).grollen, self.w.heute
        if not q or jetzt<t.grollt or not self.kaempft(h):
            return
        alle, zahl, weite, dauer = q
        um = [v for v in feld.menge.values() if v.id not in t.haelt and feld.stark(v)<2 and self.wege.zeichen_hass(v) and self.wege.bann[v.id].opfer==h.id
              and math.dist((t.x, t.z), (v.x, v.z))<=weite+feld.dick(v) and feld.frei(h, v) and feld.gerade(t, v)]
        for v in sorted(um, key=lambda v:math.dist((t.x, t.z), (v.x, v.z)))[:zahl]:
            self.binden(h, v, dauer)
        if um:
            t.grollt = jetzt+alle

    # ---- Schaden, Schild, Heilung
    def leiden(self, t, wert, v=None):
        """Schaden am Tier. Bei null wird es ohnmächtig, es stirbt nie."""
        h = self.w.held[t.von]
        jetzt, b = self.w.heute, self.wege.bann.get(v.id) if v is not None else None
        self.wege.kaempft(h)
        wert *= klassen.weg(h).tierschutz*(1-b.schwaeche if b and b.schwaeche_bis>jetzt else 1)
        if t.schild_bis>jetzt:
            n = min(wert, t.schild)
            t.schild -= n
            wert -= n
        t.leben = max(0., t.leben-wert/(LEBEN*t.art.leben))
        if t.leben<=1e-9:
            t.leben, t.ohnmacht_bis = 0., jetzt+self.lehre(h).ohnmacht
            t.haelt.clear()
            t.sprung, t.hieb, t.ziel = (), 0., 0
            self.w.sag(h, "meldung", text=t.art.name+" ist ohnmächtig und braucht Zeit.")

    def schuetzen(self, h, n, dauer):
        t = self.bei(h)
        if t is not None and n>0:
            t.schild = max(n, t.schild if t.schild_bis>self.w.heute else 0.)
            t.schild_bis = self.w.heute+dauer

    def heilen(self, h, anteil):
        t = self.da.get(h.id)
        if t is not None and not t.ohnmacht_bis:
            t.leben = min(1., t.leben+anteil)

    def kann_springen(self, h, v):
        t = self.bei(h)
        weit = self.lehre(h).leine if t else 0.
        return t is not None and math.dist((t.x, t.z), (v.x, v.z))<=weit and math.dist((h.x, h.z), (v.x, v.z))<=weit and self.wege.feld(h).gerade(t, v)

    def springen(self, h, v, schaden):
        t = self.da[h.id]
        t.sprung, t.hieb = (v.id, schaden*t.art.sprung, self.w.heute+SPRUNGZEIT), 0.
        self.angriff(h, v)

    def beissen(self, h, t, v, schaden, waffe=False):
        """`waffe`: Der Sprung ist eine Kunst der Figur und hängt an ihrer Waffe, der gewöhnliche Biss nicht. Wie im Spiel."""
        feld = self.wege.feld(h)
        self.ohne_waffe = not waffe
        self.beisst = True      # Ein Biss verlängert nicht die Zeit, die das Tier der Figur folgt.
        try:
            self.binden(h, v, HAELT)
            feld.treffen(h, v, self.wege.schaden(h, v, max(1, round(schaden))))
        finally:
            self.beisst = self.ohne_waffe = False

    # ---- Takt
    def tick(self, dt):
        jetzt = self.w.heute
        for i, t in list(self.da.items()):
            h = self.w.held.get(i)
            if h is None or not self.lehre(h):
                self.wegtun(i)
            else:
                self.schritt(h, t, dt)
        if jetzt>=self.naechstes_bild:
            self.naechstes_bild = jetzt+BILD
            for i, t in self.da.items():
                self.zeigen(t, self.w.held[i])
        if len(self.fort)>200:
            # Nach dieser Zeit ist jedes Tier wieder gesund.
            self.fort = {i:t for i, t in self.fort.items() if jetzt-max(t.seit, t.ohnmacht_bis)<600}

    def schritt(self, h, t, dt):
        jetzt, g, feld = self.w.heute, self.lehre(h), self.wege.feld(h)
        t.haelt = {i:z for i, z in t.haelt.items() if z>jetzt and i in feld.menge}
        t.aktion = 0
        if math.dist((t.x, t.z), (h.x, h.z))>g.leine*1.5:
            t.x, t.z = h.x, h.z          # Tor, Mühle, Altar: Das Tier kommt mit.
            t.haelt.clear()
            t.sprung, t.hieb = (), 0.
        if t.ohnmacht_bis:
            if jetzt<t.ohnmacht_bis:
                return
            t.ohnmacht_bis, t.leben = 0., g.erwacht
        kampf = self.wege.voll(h).kampf_bis>jetzt
        if kampf and not t.zurueck and t.leben<g.rueckzug:
            t.zurueck = True
            t.haelt.clear()
            t.sprung, t.hieb = (), 0.
            self.w.sag(h, "meldung", text=t.art.name+" ist verletzt und zieht sich zurück.")
        if t.zurueck or not kampf:
            t.leben = min(1., t.leben+(g.erholung if kampf else g.ruhe)*dt)
            if t.zurueck and (t.leben>=g.wieder_da or not kampf):
                t.zurueck = False
        if kampf and h.hp>0 and not h.duel and h.getragen&8:
            self.grollen(h, t, feld)
        v = None if t.zurueck or h.hp<=0 or h.duel or not h.getragen&8 else self.gegner(h, t, feld, g)
        if v is None:
            t.sprung, t.hieb = (), 0.
            if math.dist((t.x, t.z), (h.x, h.z))>2.2:
                self.laufen(h, t, feld, h, t.art.lauf*dt, 1.8)
            return
        if not t.sprung and self.fliehen(h, t, v, feld, dt):
            return
        weite, fern = t.art.weite+feld.dick(v), math.dist((t.x, t.z), (v.x, v.z))
        t.blick = round(math.degrees(math.atan2(t.x-v.x, v.z-t.z)))%360
        if t.sprung:
            _, schaden, bis = t.sprung
            if fern<=weite+.3 and feld.gerade(t, v):
                t.sprung, t.aktion, t.pause_bis = (), 2, jetzt+.5
                self.beissen(h, t, v, schaden, True)
            elif jetzt>=bis:
                t.sprung = ()
            else:
                self.laufen(h, t, feld, v, t.art.lauf*1.7*dt, weite)
            return
        if t.hieb:
            t.aktion = 2
            if jetzt+1e-8>=t.hieb:
                t.hieb = 0.
                if fern<=weite+.5 and feld.gerade(t, v):
                    self.beissen(h, t, v, KRAFT*t.art.kraft*klassen.weg(h).tierkraft)
            return
        if fern>weite or not feld.gerade(t, v):
            self.laufen(h, t, feld, v, t.art.lauf*dt, weite-.1)
        elif jetzt>=t.pause_bis:
            t.pause_bis, t.hieb, t.aktion = jetzt+t.art.pause, jetzt+t.art.ansatz, 2

    def fliehen(self, h, t, v, feld, dt):
        """Weicht angesagten Bodenflächen aus wie im Spiel, wer Gegner hält, erst im letzten Augenblick. Den Kampf bricht es dafür ab."""
        droht = getattr(feld, "droht", None)
        if droht is None or not droht(t.x, t.z, .5 if klassen.weg(h).tierhaelt else .8):
            return False
        for weit in (1.3, 2.6, 3.9):
            orte = [Punkt(t.x+math.sin(i*math.pi/6)*weit, t.z+math.cos(i*math.pi/6)*weit) for i in range(12)]
            orte = [q for q in orte if not droht(q.x, q.z, AUSWEICHEN) and feld.gerade(t, q)]
            if orte:
                t.hieb = 0.
                self.laufen(h, t, feld, min(orte, key=lambda q:math.dist((q.x, q.z), (v.x, v.z))), t.art.lauf*1.1*dt, 0.)
                return True
        return False

    def gegner(self, h, t, feld, g):
        """Nur, was die Figur selbst angreift, nur in Reichweite der Leine."""
        v = feld.menge.get(t.sprung[0] if t.sprung else t.ziel)
        if v is None or not t.sprung and self.w.heute>=t.ziel_bis or not feld.frei(h, v) or math.dist((h.x, h.z), (v.x, v.z))>g.leine:
            return None
        return v

    def laufen(self, h, t, feld, ziel, weit, bis):
        t.aktion = 1
        fern = math.dist((t.x, t.z), (ziel.x, ziel.z))
        weit = min(weit, max(0., fern-bis)) if feld.gerade(t, ziel) else weit
        vor = t.x, t.z
        feld.laufen(t, ziel, weit)
        if weit and ziel is h and vor==(t.x, t.z):
            t.x, t.z = h.x, h.z      # Hängt fest: Es findet auf anderem Weg zurück.
        elif vor!=(t.x, t.z):
            t.blick = round(math.degrees(math.atan2(vor[0]-t.x, t.z-vor[1])))%360

    # ---- Anzeige
    def zuschauer(self, t):
        nah = sorted((p for p in self.w.held.values() if p.id!=t.von and abs(p.x-t.x)<=BILDWEITE and math.dist((p.x, p.z), (t.x, t.z))<=BILDWEITE),
                     key=lambda p:math.dist((p.x, p.z), (t.x, t.z)))[:ZUSCHAUER]
        return ([self.w.held[t.von]] if t.von in self.w.held else [])+nah

    def verabschieden(self, t, wen):
        for i in wen:
            if i in self.w.held:
                self.w.sag(self.w.held[i], "gefaehrteFort", id=t.id)

    def zeigen(self, t, h):
        """Eigene Nachricht statt einer Figur: Alte Programme würden ein unbekanntes Wesen als Mensch zeichnen."""
        if h.id in self.w.unsichtbar:
            return
        jetzt = self.w.heute
        voll = LEBEN*t.art.leben
        lage = "ohnmacht" if t.ohnmacht_bis else "zurueck" if t.zurueck else "wach"
        bild = (round(t.x, 2), round(t.z, 2), t.blick, t.aktion, math.ceil(t.leben*voll-1e-6), lage, round(t.schild) if t.schild_bis>jetzt else 0)
        leute = self.zuschauer(t)
        schluessel = bild, tuple(p.id for p in leute)
        if schluessel==t.gezeigt:
            return
        self.verabschieden(t, set(t.leute)-set(schluessel[1]))
        t.gezeigt, t.leute = schluessel, schluessel[1]
        for p in leute:
            self.w.sag(p, "gefaehrte", id=t.id, von=t.von, art=t.art.kennung, name=t.art.name, x=bild[0], z=bild[1], blick=t.blick, aktion=AKTION[t.aktion],
                       hp=bild[4], maxhp=round(voll), lage=lage, schild=bild[6], rest=round(max(0., t.ohnmacht_bis-jetzt), 1))
