"""Versunkene Mühle in der gemeinsamen Welt: ein eigener Raum je Gruppe, höchstens fünf Personen.

Jeder Lauf liegt auf einem eigenen Platz am äußersten Kartenrand, 200 m vom nächsten entfernt. Damit gelten
Sichtweite, Chat in der Nähe und Berührung von selbst nur unter denen, die im selben Lauf stehen.
Der Lauf selbst lebt im Speicher. Dauerhaft sind nur Sieg und Beute, beides in einer Buchung.
Wer die Verbindung verliert oder nach einem Absturz zurückkommt, steht vor dem Eingang.
"""
from __future__ import annotations
from dataclasses import dataclass, field
import math
import random

import besitz
import klassen
import muehlenraum as plan
from besitz import Buchung
from beute import VOLLE_SIEGE
from kern import AKTION, GEGNER_AB, Halt, pruefe, zahl
from klassen import LEBEN, TANK, rolle

GRADE = ("Normal", "Heroisch", "Herausforderung")
# Leben und Wucht der Gegner je Grad. Heroisch hat seit 24.12.2026 1,45 statt 1,25: Vorher siegte jeder Weg immer.
# Bei 1,55 fallen Quell und Trostlied mit langsamen Spielern auf 0 und 1 von 12 (tools/muehle/schwierigkeit.py).
GRADLEBEN, GRADWUCHT = (1, 1.35, 1.6), (1, 1.45, 1.45)
# Maß des Servers. Das Verhältnis der Gegner untereinander kommt aus dem Spiel, diese beiden Zahlen legen fest,
# dass eine volle Gruppe mit Tank und Heiler siegt und eine ohne sie nicht (test_muehle.Gleichgewicht).
MASSLEBEN, MASSWUCHT = .75, .21
RAD, FLUT, RADWEITE = 20., 30., 1.9
HIEB, WOGE, URTEIL, ANSAGE, WUT, BLUTDURST = 2., 9., 15., 2.6, 120., .2
BREMSE = .442   # Verlangsamte laufen so viel langsamer, schlagen aber gleich oft (Spiel/Begegnungen.cs)
KEIL = (("holz", 4), ("erz", 2))
TOR, TORWEITE = (40., 82.), 14.    # Stauwerk
AB = GEGNER_AB+500_000
RAND, ABSTAND, PLAETZE = -9900., 200., 98
LEER = 300.
FORT = 300.
RUHE = 5.            # Leben je Sekunde außerhalb des Kampfes
LEID = ("Glutmal", "Schlammgift", "Bannfluch")
GESPERRT = {"duell":"In der Mühle gibt es kein Duell.", **dict.fromkeys(("gruenden", "bauen", "baustopp", "beitreten", "lagern", "ortRang", "ortEntlassen", "ortVerlassen", "anwerben", "heimbau", "heimAusbau"), "Das geht nur draußen.")}

SCHEMA = """
CREATE TABLE IF NOT EXISTS muehlensieg (
    held INTEGER NOT NULL REFERENCES akteur(id), grad INTEGER NOT NULL CHECK(grad BETWEEN 0 AND 2),
    siege INTEGER NOT NULL, best INTEGER NOT NULL, PRIMARY KEY(held,grad));
CREATE TABLE IF NOT EXISTS muehlentag (held INTEGER PRIMARY KEY REFERENCES akteur(id), tag INTEGER NOT NULL, siege INTEGER NOT NULL DEFAULT 1);
"""
besitz.TABELLEN += ["muehlensieg", "muehlentag"]


@dataclass
class Wesen:
    id: int
    art: int
    name: str
    x: float
    z: float
    hp: int
    maxhp: int
    wucht: float         # Schaden eines Hiebs
    tempo: float
    r: float
    zone: int
    stark: int           # 0 Helfer, 1 Elite, 2 Wächter
    stufe: int = 1
    ruf: bool = False    # im Kampf gerufen
    blick: int = 0
    aktion: int = 0
    heim: tuple = ()
    beitraege: dict = field(default_factory=dict)
    wach: bool = False
    kampfzeit: float = 0.
    hieb: float = 0.
    woge: float = 6.
    urteil: float = 10.
    ansage: float = 0.   # Rest des angesagten Angriffs
    starr: float = 0.
    rolle: str = "krieger"  # nur Aussehen in alten Programmen

    def figur(self):
        return dict(id=self.id, name=self.name, form="m", art="gegner", rolle=self.rolle, zeug="platte", wesen=self.art, stark=self.stark,
                    hp=self.hp, maxhp=self.maxhp, stufe=self.stufe, aktion=AKTION[self.aktion], blick=self.blick, x=round(self.x, 2), z=round(self.z, 2))


class Lauf:
    """Ein Raum mit seinen Gegnern. Zugleich das Kampffeld für wege.py und kampf.py."""
    def __init__(self, m, platz, grad, leiter):
        self.m, self.w, self.platz, self.grad, self.leiter = m, m.w, platz, grad, leiter
        self.ox, self.oz = -9700.+ABSTAND*platz, RAND
        self.hochwasser = m.tag()%7>=5
        self.stufe = 1
        self.drin, self.menge, self.beitrag, self.fort = [], {}, {}, {}
        self.wehr = self.wasser = self.dauer = 0.
        self.wellen = 0
        self.offen = self.keil = self.alarm = self.geflutet = self.gewonnen = False
        self.rad = None              # (0 Wehrrad oder 1 Stauhebel, Figur)
        self.flut, self.leer, self.niederlage, self.ruhe = 2., 0., 0., 0.
        self.rettung, self.leid = {}, {}
        self.gesendet = None
        for art, x, z, zone, elite in plan.BESETZUNG:
            leben, wucht = (.76, 3.6) if art==plan.WAECHTER else (9 if zone==1 else 8, 5.5) if elite else (4, 5.5) if zone!=3 else (1, 1.)
            self.stelle(art, x, z, zone, leben, wucht, elite)

    @property
    def raum(self): return plan.raum(self.hochwasser, self.offen)

    def stelle(self, art, x, z, zone, leben, wucht, elite=False, ruf=False):
        name, hp, schaden, tempo, r = plan.WESEN[art]
        boss = art==plan.WAECHTER
        hp *= (2.45 if elite else 1)*(.66 if ruf else 1)*(7.34 if boss else 3.47 if elite else 4.14 if zone==5 else 2.36 if ruf else 2.61)
        schaden *= (1.57 if boss else 1.04)*(1.29 if elite else 1)
        hp = max(1, round(hp*leben*GRADLEBEN[self.grad]*MASSLEBEN))
        self.m.nummer += 1
        v = Wesen(AB+self.m.nummer, art, plan.ELITE[art] if elite else name, self.ox+x, self.oz+z, hp, hp,
                  schaden*wucht*GRADWUCHT[self.grad]*MASSWUCHT, tempo*(1.12 if elite else 1), r*(1.19 if elite else 1), zone,
                  2 if boss else int(elite), self.stufe, ruf)
        v.heim = v.x, v.z
        v.wach = ruf
        if ruf:
            for i in self.lebende():
                v.beitraege[str(i)] = 1
        self.menge[v.id] = v
        return v

    # ---- Kampffeld
    def hat(self, h): return h.id in self.drin
    def frei(self, h, v): return h.hp>0 and v.hp>0
    def gerade(self, a, b): return self.raum.sicht(a.x-self.ox, a.z-self.oz, b.x-self.ox, b.z-self.oz)
    def stark(self, v): return v.stark
    def dick(self, v): return v.r if hasattr(v, "r") else 0.

    def brechen(self, v):
        if v.ansage<=0:
            return False
        v.ansage = 0.
        v.urteil = 11. if v.stark<2 else URTEIL
        self.sagen("unterbrochen", quelle=v.id)
        return True

    def halten(self, v, s):
        v.starr = max(v.starr, s) if s else 0.
        v.aktion = 0

    def ziehen(self, v, h):
        """Ein Sog holt laufende Gegner bis zu einen Meter heran. Der Wächter steht fest."""
        if v.stark<2 and math.dist((v.x, v.z), (h.x, h.z))>v.r+1.6:
            self.laufen(v, h, min(1., math.dist((v.x, v.z), (h.x, h.z))-v.r-1.6))

    def locken(self, h, v):
        v.beitraege.setdefault(str(h.id), 1)
        self.wecken(v)

    def geholfen(self, h, p, n):
        if self.kampf():
            self.zaehle(h.id, n*.5)

    def zaehle(self, i, n):
        self.beitrag[i] = self.beitrag.get(i, 0.)+n

    def treffen(self, h, v, schaden, anfrage=None, antwort="", grundangriff=False):
        if v.id not in self.menge:   # Schon gefallen oder mit dem Wächter verschwunden.
            return
        if v.stark==2 and self.geflutet:
            schaden = max(1, round(schaden*.25))
        self.locken(h, v)
        schaden = min(schaden, v.hp)
        v.beitraege[str(h.id)] += schaden
        self.zaehle(h.id, schaden)
        v.hp -= schaden
        self.w.wege.getroffen(h, v, schaden, grundangriff)
        if v.hp or self.menge.pop(v.id, None) is None:
            return
        v.aktion = 0
        self.w.wege.bann.pop(v.id, None)
        if v.stark==2:
            self.sieg(h)

    def reinigen(self, p):
        return self.leid.pop(p.id, None) is not None

    def retten(self, h, ziel, q, heiler):
        alle = [p for p in self.leute() if p.hp<=0]
        p = next((p for p in alle if p.id==ziel), None) or min(alle, key=lambda p:math.dist((p.x, p.z), (h.x, h.z)), default=None)
        pruefe(p, "Niemand braucht Hilfe beim Aufstehen.")
        pruefe(heiler or not self.kampf(), "Im Kampf kann nur ein Heiler wiederbeleben.")
        pruefe(math.dist((p.x, p.z), (h.x, h.z))<=q.weite and self.gerade(h, p), p.name+" ist zu weit weg.")
        zeit = 2.5 if heiler else 4.
        self.rettung[h.id] = [p.id, zeit, q, heiler, h.x, h.z]
        self.w.wege.ereignis(h, "rettung", p.id, (p.x, p.z), dauer=zeit)
        return "Halt still, bis "+p.name+" steht."

    # ---- Wer ist da
    def leute(self): return [self.w.held[i] for i in self.drin if i in self.w.held]
    def lebende(self): return [h.id for h in self.leute() if h.hp>0]
    def kampf(self): return any(v.wach for v in self.menge.values())

    def sagen(self, typ, **felder):
        for i in self.drin:
            if i in self.w.held:
                self.w.sag(self.w.held[i], typ, **felder)

    def text(self, t): self.sagen("meldung", text=t)

    def wecken(self, v):
        """Eine Halle kämpft gemeinsam."""
        if v.wach:
            return
        for q in self.menge.values():
            if q.zone==v.zone and not q.wach:
                q.wach, q.kampfzeit, q.hieb, q.woge, q.urteil, q.ansage = True, 0., 1., 6., 5. if q.stark==1 else 10., 0.
                for i in self.lebende():
                    q.beitraege.setdefault(str(i), 1)

    # ---- Schaden an Figuren
    def leiden(self, h, wert, v=None, art="hieb"):
        if h.hp<=0 or wert<=0:
            return
        wert = max(1, round(wert))
        if art=="hieb":
            wert = self.w.kampf.abwehr(h, wert+h.offen())
        n = self.w.wege.leiden(h, wert, v)
        h.hp = max(0, h.hp-n)
        self.w.haltbarkeit.treffer(h, n)
        if v is not None and rolle(h)==TANK:
            self.zaehle(h.id, wert*.5)
        self.w.aenderung.add(h.id)
        if h.hp<=0:
            self.faellt(h)

    def faellt(self, h):
        self.w.haltbarkeit.niederlage(h)
        self.w.wege.abgang(h)
        self.leid.pop(h.id, None)
        self.rettung.pop(h.id, None)
        self.w.kampf.anlauf.pop(h.id, None)
        self.w.ausstehend.pop(h.id, None)
        h.vx = h.vz = 0.
        h.aktion = 0
        self.w.abbruch(h)
        self.sagen("muehleFigur", figur=h.id, liegt=True)
        self.text(h.name+" ist gefallen.")

    def aufstehen(self, h, anteil, ort=None):
        h.hp = round(LEBEN*anteil)
        if ort:
            self.setzen(h, *ort)
        self.w.aenderung.add(h.id)
        self.sagen("muehleFigur", figur=h.id, liegt=False)

    def setzen(self, h, x, z):
        """Ein freier Platz bei (x,z), ohne jemanden zu überlagern."""
        andere = [(p.x-self.ox, p.z-self.oz) for p in self.leute() if p is not h and p.hp>0]
        for dx, dz in ((0, 0), (1, 0), (-1, 0), (2, 0), (-2, 0), (0, -1), (1, -1), (-1, -1)):
            if self.raum.frei(x+dx, z+dz) and all(math.dist((x+dx, z+dz), a)>.7 for a in andere):
                break
        h.x, h.z = self.ox+x+dx, self.oz+z+dz
        h.vx = h.vz = 0.
        h.bis, h.zugang, h.rueckweg, h.unterkunft = 0, [], [], []

    # ---- Ablauf
    def tick(self, dt):
        for i in list(self.drin):
            h = self.w.held.get(i)
            if h is None or not self.innen(h):  # abgemeldet oder von der Spielleitung versetzt
                self.drin.remove(i)
                if h is not None:
                    self.w.wege.loeschen(i)
        if not self.drin:
            self.leer += dt
            for v in self.menge.values():
                v.wach = False
            return
        self.leer = 0.
        kampf = self.kampf()
        if kampf:
            self.dauer += dt
            self.ruhe = 0.
        else:
            self.ruhe += dt*RUHE
            if self.ruhe>=5:
                self.ruhe -= 5
                for h in self.leute():
                    if 0<h.hp<LEBEN:
                        h.hp = min(LEBEN, h.hp+5)
                        self.w.aenderung.add(h.id)
        self.retten_tick(dt, kampf)
        self.leid_tick(dt)
        self.technik(dt)
        for v in list(self.menge.values()):
            if v.id in self.menge:
                self.wesen(v, dt)
        if not self.lebende():
            self.niederlage += dt
            if self.niederlage>=3:
                self.zurueck()
        else:
            self.niederlage = 0.
            if not self.kampf():
                for h in self.leute():
                    if h.hp<=0 and h.id in self.m.wollen:
                        self.m.wollen.discard(h.id)
                        self.aufstehen(h, .7, plan.EINGANG)
        self.melden()

    def innen(self, h):
        return self.ox+plan.X0<=h.x<=self.ox+plan.X0+plan.NX and self.oz+plan.Z0<=h.z<=self.oz+plan.Z0+plan.NZ

    def zurueck(self):
        """Alle liegen: Die Gruppe steht am Eingang wieder auf, lebende Gegner sind geheilt und zu Hause."""
        self.niederlage = 0.
        self.menge = {i:v for i, v in self.menge.items() if not v.ruf}
        for v in self.menge.values():
            self.heim(v)
        self.rad, self.wasser, self.geflutet = None, 0., False
        if not self.offen:
            self.wehr, self.wellen = 0., 0
        for h in self.leute():
            self.m.wollen.discard(h.id)
            self.aufstehen(h, .7, plan.EINGANG)
        self.text("Eure Gruppe ist gefallen und steht am Eingang wieder auf.")

    def heim(self, v):
        v.x, v.z = v.heim
        v.hp, v.wach, v.ansage, v.starr, v.aktion = v.maxhp, False, 0., 0., 0
        v.beitraege.clear()
        self.w.wege.bann.pop(v.id, None)

    def retten_tick(self, dt, kampf):
        k = self.w.kampf
        for i, r in list(self.rettung.items()):
            h, p = self.w.held.get(i), self.w.held.get(r[0])
            if (h is None or p is None or h.hp<=0 or p.hp>0 or i not in self.drin or p.id not in self.drin or math.dist((h.x, h.z), r[4:])>.3
                    or i in k.anlauf or i in k.zeiten or (kampf and not r[3])):
                del self.rettung[i]
                if h is not None and p is not None and p.hp<=0:
                    self.w.sag(h, "meldung", text="Aufhelfen abgebrochen.")
                continue
            r[1] -= dt
            if r[1]>0:
                continue
            del self.rettung[i]
            v = self.w.wege.voll(h)
            if v.fokus<r[2].fokus:
                self.w.sag(h, "meldung", text="Zu wenig Fokus.")
                continue
            self.w.wege.verbrauch(h, v.rolle, 3, r[2].fokus, r[2].pause)
            self.m.wollen.discard(p.id)
            self.aufstehen(p, .45 if r[3] else .3)
            self.zaehle(i, 10)
            self.w.wege.ereignis(h, "erweckt", p.id, (p.x, p.z), p.hp)

    def leid_tick(self, dt):
        for i, l in list(self.leid.items()):
            h = self.w.held.get(i)
            l["rest"] -= dt
            l["takt"] -= dt
            if h is None or h.hp<=0 or l["rest"]<=0:
                self.leid.pop(i, None)
            elif l["takt"]<=0:
                l["takt"] = 1.
                self.leiden(h, l["kraft"], art="leid")

    def technik(self, dt):
        """Wehrrad, Wehrtor, Wasser und Stauhebel."""
        k = self.w.kampf
        if self.rad:
            h = self.w.held.get(self.rad[1])
            ort = plan.STAUHEBEL if self.rad[0] else plan.WEHRRAD
            # Wer hält, hat keine Hand frei: Jeder Angriff und jede Kunst lässt los.
            if (h is None or h.id not in self.drin or h.hp<=0 or not self.gebraucht(self.rad[0]) or h.id in k.anlauf or h.id in k.zeiten
                    or math.dist((h.x-self.ox, h.z-self.oz), ort)>RADWEITE):
                self.rad = None
            else:
                self.zaehle(h.id, dt)
        if not self.offen:
            halt = self.keil or self.rad is not None and self.rad[0]==0
            self.wehr = max(0., min(1., self.wehr+(dt/RAD if halt else -dt/(RAD*2.5))))
            while halt and self.wellen<3 and self.wehr>.04+self.wellen*.32:
                self.wellen += 1
                self.stelle(0, 10.5, -26.5, 2, 2.2, 4.5, ruf=True)
                self.stelle(1 if self.wellen==2 else 3, -10.5, -27.5, 2, 2.2, 4.5, ruf=True)
                if self.grad>1:
                    self.stelle(0, 10, -14, 2, 2.2, 4.5, ruf=True)
                self.text("Aus dem Wasser kommt Antwort.")
            if self.wehr>=1:
                self.offen, self.rad = True, None
                self.text("Das Wehr ist oben. Der Weg zum Mahlsaal ist frei.")
        w = next((v for v in self.menge.values() if v.stark==2), None)
        im = w is not None and w.wach
        self.wasser += -dt/4 if self.rad and self.rad[0]==1 else dt/(FLUT*(.8 if self.grad>1 else 1)) if im else -dt/12
        self.wasser = max(0., min(1., self.wasser))
        if im and not self.geflutet and self.wasser>=.999:
            self.geflutet, self.flut = True, 1.
            for i in range(self.grad):
                self.stelle(3, 11 if i else -11, -61, 5, 2.2, 4.5, ruf=True)
            self.text("Das Wasser steht hoch und schützt den Wächter. Senkt es am Stauhebel.")
        if self.geflutet and (self.wasser<.3 or w is None):
            self.geflutet = False
            if im:
                self.halten(w, 1.5)
                self.text("Das Wasser fällt. Der Wächter liegt frei.")
        if self.geflutet and im:
            self.flut -= dt
            if self.flut<=0:
                self.flut = 2.
                for h in self.leute():
                    self.leiden(h, w.wucht*.16, w, "flut")

    def gebraucht(self, nr):
        return self.wasser>.02 and not self.gewonnen if nr else not self.offen and not self.keil

    # ---- Gegner
    def wesen(self, v, dt):
        leute = [h for h in self.leute() if h.hp>0]
        da = lambda h:math.dist((h.x, h.z), (v.x, v.z))
        if v.starr>0:
            v.starr = max(0., v.starr-dt)
        if not v.wach:
            if any(da(h)<8 and self.gerade(v, h) for h in leute):
                self.wecken(v)
            return
        b = self.w.wege.bann.get(v.id)
        langsam = b is not None and b.langsam_bis>self.w.heute
        v.kampfzeit += dt
        v.hieb -= dt
        ziele = self.w.wege.ziele(v, sorted((h for h in leute if da(h)<36), key=da))
        if not ziele:
            if not leute:
                return
            # Niemand mehr in Reichweite: heimgehen und heilen, aber nur, wenn die ganze Halle aufgibt.
            if not v.ruf:
                self.heim(v)
            else:
                self.menge.pop(v.id)
            return
        f = ziele[0]
        b = self.w.wege.zeichen(v)
        vorher, b.opfer = b.opfer, f.id
        self.w.wege.warnung.pruefen(v, vorher, f, ziele)
        zorn = 1+max(0., v.kampfzeit-WUT)/30
        if v.stark==2:
            zorn += BLUTDURST*sum(h.hp<=0 for h in self.leute())
        if v.stark:
            if self.sprechen(v, dt, zorn):
                return
        if v.starr>0:
            v.aktion = 0
            return
        if v.stark==2:
            v.woge -= dt
            if v.woge<=0:
                v.woge = WOGE
                self.woge(v, v.wucht*.42*zorn, "woge")
                getroffen = [h for h in self.leute() if h.hp>0]
                if getroffen and self.m.zufall.random()<.4:
                    self.fluch(self.m.zufall.choice(getroffen), v)
        tier = self.w.wege.tiere.vertreter(f, v)
        ort = tier or f
        d = da(ort)
        v.blick = round(math.degrees(math.atan2(ort.x-v.x, v.z-ort.z)))%360
        if d>v.r+1.6 or not self.gerade(v, ort):
            v.aktion = 1
            tempo = v.tempo if d<v.r+1.9 else max(v.tempo, 4.5*1.06)  # Weglaufen allein hilft nicht.
            self.laufen(v, ort, tempo*(BREMSE if langsam else 1)*dt)
            return
        v.aktion = 2 if v.hieb>HIEB-.5 else 0
        if v.hieb>0:
            return
        v.hieb = HIEB*(1 if v.stark==2 else 1.3)
        v.aktion = 2
        kraft = v.wucht*zorn*(1 if v.stark==2 else .35)
        # Nur ein Tank hat gelernt, solche Hiebe abzufangen; alle anderen trifft der Wächter schwerer.
        kraft *= .5 if rolle(f)==TANK else 1.7 if v.stark==2 else 1
        self.sagen("muehleHieb", quelle=v.id, ziel=ort.id)
        if tier:
            self.w.wege.tiere.leiden(tier, kraft, v)
            if rolle(f)==TANK:
                self.zaehle(f.id, kraft*.5)
        else:
            self.leiden(f, kraft, v)

    def laufen(self, v, f, weit):
        x, z = v.x-self.ox, v.z-self.oz
        while weit>1e-6:
            q = self.raum.naechster(x, z, f.x-self.ox, f.z-self.oz)
            if q is None:
                break
            d = math.dist((x, z), q)
            if d<1e-6:
                break
            t = min(1., weit/d)
            x, z = x+(q[0]-x)*t, z+(q[1]-z)*t
            weit -= d
        v.x, v.z = self.ox+x, self.oz+z

    def sprechen(self, v, dt, zorn):
        """Angesagte Angriffe: Hornruf und Urteil. True, solange der Gegner spricht."""
        if v.ansage>0:
            v.ansage -= dt
            if v.ansage>0:
                return True
            v.ansage = 0.
            v.urteil = URTEIL
            if v.stark==2:
                self.woge(v, v.wucht*1.5*zorn, "urteil")
            else:
                self.alarm = True
                for i in range(3):
                    self.stelle(1 if i==1 else 2-i, -2+i*2, -2.6, 1, 2.6, 4.5, ruf=True)
                self.text("Das Horn ruft Verstärkung aus der Tiefe.")
            return True
        if v.stark==1 and (v.zone!=1 or self.alarm):
            return False
        v.urteil -= dt
        if v.urteil>0 or v.starr>0:
            return False
        v.ansage = ANSAGE if v.stark==2 else 3.2
        v.aktion = 0
        self.sagen("muehleAnsage", quelle=v.id, titel="Urteil der Tiefe" if v.stark==2 else "Hornruf", dauer=v.ansage)
        return True

    def woge(self, v, kraft, art):
        self.sagen("muehleWoge", quelle=v.id, art=art)
        for h in self.leute():
            if h.hp>0 and math.dist((h.x, h.z), (v.x, v.z))<24:
                self.leiden(h, kraft, v, art)

    def fluch(self, h, v):
        art = 2 if v.stark==2 else 0
        self.leid[h.id] = dict(rest=8., takt=1., kraft=v.wucht*.06)
        self.sagen("muehleLeid", figur=h.id, name=LEID[art], dauer=8.)

    # ---- Sieg
    def sieg(self, h):
        self.gewonnen, self.rad, self.geflutet, self.wasser = True, None, False, 0.
        self.menge = {i:v for i, v in self.menge.items() if not v.ruf}
        self.leid.clear()
        for i in list(self.menge):
            self.menge[i].wach = False
        jetzt = self.w.heute
        mit = sorted(i for i, n in self.beitrag.items() if n>=self.m.beute.ANTEIL and not self.w.beute.entfernt(i)
                     and (i in self.drin or jetzt-self.fort.get(i, -FORT)<FORT))
        for p in self.leute():
            if p.hp<=0:
                self.m.wollen.discard(p.id)
                self.aufstehen(p, .5)
        self.m.belohnen(self, mit)

    # ---- Anzeige
    def melden(self, immer=False):
        # Räder und Wasser in Stufen von zwei Prozent, sonst schickt jeder Takt ein neues Bild.
        lage = dict(ox=self.ox, oz=self.oz, grad=self.grad, titel=GRADE[self.grad], hochwasser=self.hochwasser, offen=self.offen, keil=self.keil,
                    wehr=round(self.wehr*50)*2, wasser=round(self.wasser*50)*2, geflutet=self.geflutet, gewonnen=self.gewonnen, kampf=self.kampf(),
                    rad=self.rad[1] if self.rad and self.rad[0]==0 else 0, hebel=self.rad[1] if self.rad and self.rad[0]==1 else 0,
                    leute=[dict(id=h.id, name=h.name, hp=h.hp) for h in self.leute()])
        if immer or lage!=self.gesendet:
            self.gesendet = lage
            self.sagen("muehle", drin=True, dauer=round(self.dauer), **lage)


class Muehle:
    def __init__(self, w):
        import beute
        self.w, self.beute = w, beute
        self.laeufe = {}   # Platz -> Lauf
        self.erinnert = set()  # hat Rückkehr des Müllers und Erinnerungsstücke seit der Anmeldung erfahren
        self.wollen = set()  # liegt und möchte am Eingang aufstehen
        self.nummer = 0
        self.zufall = random.SystemRandom()
        self.naechste = 0.
        besitz.anlegen(w.buch.db, SCHEMA)
        if "siege" not in {r[1] for r in w.buch.db.execute("PRAGMA table_info(muehlentag)")}:  # Welten von vor dem Zähler
            with w.buch.db:
                w.buch.db.execute("ALTER TABLE muehlentag ADD COLUMN siege INTEGER NOT NULL DEFAULT 1")
        w.muehle = self
        w.module.insert(0, self)  # Vor allen anderen: Niemand soll je draußen an einem Raumplatz stehen.
        self.draussen = w.beschraenke
        w.beschraenke = self.gehe
        w.aktionen.update(muehleTafel=self.tafel, muehleBetreten=self.betreten, muehleVerlassen=self.verlassen, muehleHalten=self.halten,
                          muehleKeil=self.keilen, muehleAufstehen=self.wieder)
        for typ, grund in GESPERRT.items():
            w.aktionen[typ] = self.nur_draussen(w.aktionen[typ], grund)

    def nur_draussen(self, tat, grund):
        def geprueft(h, d):
            pruefe(self.lauf(h) is None, grund)
            return tat(h, d)
        return geprueft

    def sichern(self): pass

    def figuren(self):
        return {i:v for l in self.laeufe.values() if l.drin for i, v in l.menge.items()}

    def tag(self):
        """Kalendertag. Ein Welttag dauert nur drei Minuten und taugt nicht als Grenze für Beute."""
        return self.w.beute.jetzt()//86400

    def lauf(self, h):
        return next((l for l in self.laeufe.values() if h.id in l.drin), None)

    def am_rand(self, z):
        return z<RAND+plan.Z0+plan.NZ+102

    def gehe(self, h, x, z):
        l = self.lauf(h)
        if l is None and h.id in self.w.unsichtbar:
            l = next((l for l in self.laeufe.values() if l.innen(h)), None)
        if l is not None:
            if h.hp<=0:
                return h.x, h.z
            u, v = l.raum.gehe(h.x-l.ox, h.z-l.oz, x-l.ox, z-l.oz)
            # Genau die gefragte Zahl zurückgeben: Aufrufer vergleichen Ziel und Antwort.
            return (x if u==x-l.ox else l.ox+u), (z if v==z-l.oz else l.oz+v)
        if self.am_rand(z) and z<=h.z:
            return h.x, h.z
        return self.draussen(h, x, z)

    # ---- Kommen und Gehen
    def beitritt(self, h):
        if h.hp<=0:
            h.hp = 70
        if self.am_rand(h.z):  # Absturz mitten im Lauf
            self.hinaus(h)

    def hinaus(self, h):
        land = self.w.land.land
        h.x, h.z = land.umkreis(TOR, False, self.w.land._rueckweg_frei(h)) or TOR
        h.vx = h.vz = 0.
        h.bis, h.zugang, h.rueckweg, h.unterkunft = 0, [], [], []

    def abgang(self, h):
        self.erinnert.discard(h.id)
        l = self.lauf(h)
        if l:
            l.fort[h.id] = self.w.heute
            self.heraus(l, h)

    def heraus(self, l, h):
        l.drin.remove(h.id)
        l.rettung.pop(h.id, None)
        l.leid.pop(h.id, None)
        for v in l.menge.values():
            v.beitraege.pop(str(h.id), None)
        self.wollen.discard(h.id)
        self.w.wege.abgang(h)
        self.w.kampf.anlauf.pop(h.id, None)
        self.w.ausstehend.pop(h.id, None)
        self.w.abbruch(h)
        if h.hp<=0:
            h.hp = 70
        self.hinaus(h)

    def stand(self, h):
        l = self.lauf(h)
        if l:
            l.gesendet = None
        if h.id not in self.erinnert:
            self.erinnern(h)

    # ---- Rückkehr des Müllers und Erinnerungsstücke: Beides folgt aus den gebuchten Siegen, nichts davon wird eigens gespeichert.
    def mueller(self, db=None):
        """Odo kommt für die ganze Welt genau einmal zurück, mit dem ersten Sieg irgendeiner Gruppe."""
        return (db or self.w.buch.db).execute("SELECT 1 FROM muehlensieg WHERE siege>0 LIMIT 1").fetchone() is not None

    def siege(self, i, db=None):
        s = [0]*len(GRADE)
        for grad, n in (db or self.w.buch.db).execute("SELECT grad,siege FROM muehlensieg WHERE held=?", (i,)):
            s[grad] = n
        return s

    def erinnerungen(self, i, db=None):
        return [n>0 for n in self.siege(i, db)]

    def erinnern(self, h, vorher=None, kunde=False):
        """`neu` nennt den Grad, dessen Stück gerade dazukam, sonst -1. `kunde`: Odo ist eben erst zurückgekehrt. Texte: Muehlentexte.cs."""
        da = self.erinnerungen(h.id)
        self.erinnert.add(h.id)
        neu = next((g for g, x in enumerate(da) if x and not vorher[g]), -1) if vorher else -1
        self.w.sag(h, "muehleErinnerung", mueller=self.mueller(), stuecke=da, neu=neu, kunde=kunde)

    def am_tor(self, h):
        pruefe(self.lauf(h) is None, "Du bist schon in der Mühle.")
        pruefe(math.dist(TOR, (h.x, h.z))<=TORWEITE, "Der Eingang liegt am Stauwerk.")

    def der_gruppe(self, h):
        trupp = self.w.wege.trupp(h)
        for l in self.laeufe.values():
            if any(i in trupp for i in l.drin) or not l.drin and l.leiter in trupp:
                return l
        return self.abgerissen(h)

    def abgerissen(self, h):
        """Der Lauf, aus dem h ohne eigenes Zutun gefallen ist. Wer inzwischen eine andere Gruppe hat, gehört nicht mehr dazu."""
        if h.id in self.w.gruppen.partner: return None
        return next((l for l in self.laeufe.values() if self.w.heute-l.fort.get(h.id, -FORT)<FORT), None)

    def zurueck_zur_gruppe(self, l, h):
        """Mit der Verbindung ging auch die Gruppe verloren. Einladen könnte von drinnen niemand, dafür ist das Stauwerk zu weit weg."""
        g = self.w.gruppen
        g.aufnehmen(self.w.held[g.partner.get(l.drin[0], (l.drin[0],))[0]], h)

    def tafel(self, h, d):
        zeilen = {r["grad"]:r for r in self.w.buch.db.execute("SELECT * FROM muehlensieg WHERE held=?", (h.id,))}
        tag = self.w.buch.db.execute("SELECT tag,siege FROM muehlentag WHERE held=?", (h.id,)).fetchone()
        heute = tag[1] if tag and tag[0]>=self.tag() else 0
        l = self.der_gruppe(h)
        self.w.sag(h, "muehleTafel", hochwasser=self.tag()%7>=5, mueller=self.mueller(), beuteFrei=not heute, volleEp=max(0, VOLLE_SIEGE-heute),
                   grade=[dict(grad=g, name=n, siege=zeilen[g]["siege"] if g in zeilen else 0, best=zeilen[g]["best"] if g in zeilen else 0) for g, n in enumerate(GRADE)],
                   lauf=dict(grad=l.grad, gewonnen=l.gewonnen, drin=len(l.drin), kampf=l.kampf()) if l else None,
                   keil=[dict(ware=w, menge=n) for w, n in KEIL])
        return "Tafel gelesen."

    def betreten(self, h, d):
        grad, neu = zahl(d.get("grad"), 0, 2), d.get("neu", False)
        pruefe(type(neu) is bool, "Neu beginnen oder fortsetzen wählen.")
        self.am_tor(h)
        k = self.w.kampf
        pruefe(h.hp>0 and not h.duel and h.id not in k.anlauf and self.w.heute>=h.bereit, "Erst nach dem Kampf.")
        pruefe(not any(str(h.id) in m.beitraege and math.dist((m.x, m.z), (h.x, h.z))<20 for m in k.menge.values()), "Erst nach dem Kampf.")
        pruefe(h.id not in self.w.unsichtbar, "Beim Beobachten geht das nicht.")
        pruefe(not self.w.buch.db.execute("SELECT 1 FROM begleitung WHERE held=? AND art IN ('tier','wagen')", (h.id,)).fetchone(),
               "Tier und Wagen bleiben draußen. Erst abspannen.")
        l = self.der_gruppe(h)
        fehlte = l is not None and l is self.abgerissen(h)
        if fehlte and (neu or l.grad!=grad):
            l, fehlte = None, False           # Eigener Lauf, der alte bleibt den anderen.
        if l and l.drin:
            pruefe(l.grad==grad, f"Deine Gruppe ist schon in der Mühle, Grad {GRADE[l.grad]}.")
            pruefe(not neu, "Neu beginnen geht erst, wenn alle draußen sind.")
            pruefe(not l.kampf(), "Drinnen wird gekämpft. Der Eingang öffnet sich danach wieder.")
            pruefe(len(l.drin)<5, "Der Raum ist voll.")
            if fehlte: self.zurueck_zur_gruppe(l, h)
        elif l is None or neu or l.gewonnen or l.grad!=grad or l.hochwasser!=(self.tag()%7>=5):
            if l:
                del self.laeufe[l.platz]
                self.w.wege.felder.remove(l)
            platz = next((p for p in range(PLAETZE) if p not in self.laeufe), None)
            pruefe(platz is not None, "Gerade sind alle Räume belegt. Bitte später noch einmal.")
            l = self.laeufe[platz] = Lauf(self, platz, grad, h.id)
            self.w.wege.felder.append(l)
        self.w.abbruch(h)
        self.w.wege.loeschen(h.id)
        l.fort.pop(h.id, None)
        l.drin.append(h.id)
        if l.leiter not in l.drin:
            l.leiter = h.id
        l.setzen(h, *plan.EINGANG)
        self.w.uebergabe(h)
        self.w.aenderung.add(h.id)
        l.melden(True)
        return "Versunkene Mühle, Grad "+GRADE[grad]+"."

    def verlassen(self, h, d):
        l = self.lauf(h)
        pruefe(l, "Du bist nicht in der Mühle.")
        pruefe(h.hp<=0 or not l.kampf(), "Erst nach dem Kampf.")
        self.heraus(l, h)
        self.w.uebergabe(h)
        self.w.aenderung.add(h.id)
        self.w.sag(h, "muehle", drin=False)
        return "Du stehst wieder am Stauwerk."

    def wieder(self, h, d):
        l = self.lauf(h)
        pruefe(l and h.hp<=0, "Du liegst nicht am Boden.")
        if l.kampf():
            self.wollen.add(h.id)
            return "Sobald der Kampf vorbei ist, stehst du am Eingang auf."
        l.aufstehen(h, .7, plan.EINGANG)
        self.w.uebergabe(h)
        return "Du stehst am Eingang wieder auf."

    def halten(self, h, d):
        nr = zahl(d.get("rad"), 0, 1)
        l = self.lauf(h)
        pruefe(l and h.hp>0, "Du bist nicht in der Mühle.")
        pruefe(math.dist((h.x-l.ox, h.z-l.oz), plan.STAUHEBEL if nr else plan.WEHRRAD)<=RADWEITE, "Geh näher heran.")
        pruefe(l.gebraucht(nr), "Das Wasser steht tief." if nr else "Das Rad braucht niemanden mehr.")
        pruefe(h.id not in self.w.kampf.anlauf and h.id not in self.w.kampf.zeiten, "Noch nicht bereit.")
        pruefe(not l.rad or l.rad[1]==h.id or l.rad[0]!=nr, "Das hält schon jemand.")
        if l.rad and l.rad[0]!=nr:
            raise Halt("Gerade hält jemand das Rad.")
        l.rad = (nr, h.id)
        return "Du drückst den Stauhebel. Das Wasser sinkt." if nr else "Du hältst das Wehrrad."

    def keilen(self, h, d):
        l = self.lauf(h)
        pruefe(l and h.hp>0, "Du bist nicht in der Mühle.")
        pruefe(math.dist((h.x-l.ox, h.z-l.oz), plan.KEILKISTE)<=2.2, "Geh näher an die Kiste.")
        pruefe(not l.keil and not l.offen, "Das Rad braucht keinen Keil mehr.")
        pruefe(not any(v.zone==2 and v.stark==1 for v in l.menge.values()), "Zuerst muss der Radwächter fallen, sonst schlägt er den Keil heraus.")
        antwort = "Der Keil sitzt. Das Wehr hebt sich von allein."
        with Buchung(self.w) as b:
            for w, n in KEIL:
                b.ware(h.id, "tasche", w, -n)
            b.erledigt.append(lambda:(setattr(l, "keil", True), setattr(l, "rad", None)))
            beleg = b.beleg(h.id, "muehleKeil", dict(waren=dict(KEIL)), {}, nr=d["nr"])
            self.w.buch.quittieren(beleg, [(h.id, d, antwort)], {})
        return antwort

    # ---- Beute
    def belohnen(self, l, mit):
        """Sieg, EP und Beute für alle Beteiligten in einer Buchung. Volle Beute einmal je Figur und Kalendertag."""
        if not mit:
            return
        meldungen, dauer = {}, max(1, round(l.dauer))
        # Der Stand vor der Buchung entscheidet, wer welchen Text liest: Nur die erste Gruppe der Welt holt Odo heraus.
        zurueck, vorher = self.mueller(), {i:self.siege(i) for i in {*mit, *l.drin}}
        try:
            with Buchung(self.w) as b:
                for i in mit:
                    meldungen[i] = self.w.beute.verlies(b, i, l.grad, self.tag())
                    b.db.execute("""INSERT INTO muehlensieg VALUES(?,?,1,?) ON CONFLICT(held,grad)
                                    DO UPDATE SET siege=siege+1,best=min(best,excluded.best)""", (i, l.grad, dauer))
                b.beleg(mit[0], "muehle", dict(grad=l.grad, dauer=dauer, teilnehmer=mit), meldungen)
        except Exception:
            self.w.gesperrt = True
            raise
        for i, t in meldungen.items():
            if i in self.w.held:
                self.w.aenderung.add(i)
                self.w.sag(self.w.held[i], "meldung", text=t)
        for i in l.drin:
            if i in self.w.held:
                self.w.sag(self.w.held[i], "muehleSieg", grad=l.grad, dauer=dauer, beteiligt=i in meldungen, odoZurueck=zurueck,
                           siegeVorher=sum(vorher[i]), siegeVorherImGrad=vorher[i][l.grad])
        for i, h in self.w.held.items():
            neu = i in meldungen and not vorher[i][l.grad]
            if neu or not zurueck:
                self.erinnern(h, [n>0 for n in vorher[i]] if neu else None, kunde=not zurueck)

    # ---- Takt
    def tick(self, dt):
        for p, l in list(self.laeufe.items()):
            l.tick(dt)
            if l.leer>=LEER or l.gewonnen and not l.drin:
                del self.laeufe[p]
                self.w.wege.felder.remove(l)
        if self.w.heute<self.naechste:
            return
        self.naechste = self.w.heute+.5
        for h in list(self.w.held.values()):
            # Etwa von der Spielleitung zu jemandem im Raum gestellt: Dort gehört nur hin, wer eingetreten ist.
            if self.am_rand(h.z) and h.id not in self.w.unsichtbar and self.lauf(h) is None:
                self.hinaus(h)
                self.w.uebergabe(h)
                self.w.aenderung.add(h.id)
        for l in self.laeufe.values():
            if not l.drin:
                continue
            if l.leiter not in l.drin:
                l.leiter = l.drin[0]
            trupp = self.w.wege.trupp(self.w.held[l.leiter])
            for i in [i for i in l.drin if i!=l.leiter and i not in trupp]:
                h = self.w.held[i]
                self.heraus(l, h)
                self.w.uebergabe(h)
                self.w.aenderung.add(i)
                self.w.sag(h, "muehle", drin=False)
                self.w.sag(h, "meldung", text="Du gehörst nicht mehr zu dieser Gruppe und stehst wieder am Stauwerk.")
