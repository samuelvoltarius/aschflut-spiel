"""Misst mit Testspielern, wie oft und wie schnell eine Fünfergruppe die Mühle am Server gewinnt.

python -X utf8 -B tools/muehle/messen.py                       alle Gruppen, alle Grade, 8 Läufe
python -X utf8 -B tools/muehle/messen.py --gruppe wild --grad 2 --laeufe 16 --kerne 4

Gleiche Samen, gleiche Gruppe bis auf den getauschten Platz: So lassen sich zwei Zeilen vergleichen. Die Testspieler sind die
aus test_muehle.py, dazu nutzen `Kenner` die Eigenart ihrer Klasse (Nachhall, Becken, Rindenhaut, Tier). Ohne Datei, ohne Netz.
"""
import argparse
import logging
import math
import random
import sys
from collections import defaultdict
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"Server"))
sys.dont_write_bytecode = True

import klassen                                     # noqa: E402
import muehle                                      # noqa: E402
from klassen import STUETZE                # noqa: E402
from muehle import GRADE                           # noqa: E402
from test_muehle import Muehlengrund, Spieler      # noqa: E402

# Platz: 0 Tank, 1 Heiler, 2 bis 4 Schaden. Ein dritter Eintrag im Weg nennt das Tier.
STAMM = (("krieger", 1), ("magie", 1), ("bogen", 1), ("magie", 3), ("krieger", 2))
GRUPPEN = {
    "stamm":{},
    "wild-baer":{0:("wildhueter", 1, "baer")}, "wild-kraeuter":{1:("wildhueter", 2, "wolf")}, "wild-wolf":{4:("wildhueter", 3, "wolf")},
    "flut-quell":{1:("flutrufer", 1)}, "flut-sturzflut":{3:("flutrufer", 2)}, "flut-gezeiten":{3:("flutrufer", 3)},
    "glocke-bollwerk":{0:("glockenhueter", 1)}, "glocke-segen":{1:("glockenhueter", 2)}, "glocke-laeuterung":{4:("glockenhueter", 3)},
    "spiel-taktgeber":{3:("spielmann", 1)}, "spiel-trostlied":{1:("spielmann", 2)}, "spiel-klingentanz":{4:("spielmann", 3)},
    "schatten-hinterhalt":{4:("schattenklinge", 1)}, "schatten-gift":{4:("schattenklinge", 2)}, "schatten-nebeltanz":{0:("schattenklinge", 3)},
}
RESERVE = 70.
NAMEN = ("Cora", "Amelie", "Bela", "Gerda", "Dario")


class Kenner(Spieler):
    """Spielt die Eigenart seines Weges aus. Entscheidet nur nach Daten, die auch ein Mensch sieht."""
    def fokus(self):
        return self.w.wege.voll(self.h).fokus

    def versuch(self, typ, **f):
        """Wartet mit einer Kunst meist auf den Schlag, wenn er gleich fällt. Trifft ihn nicht immer."""
        s = self.klasse.stand
        if typ in ("klassenkunst", "kunst") and s and s.schlag and f.get("platz")!=4:
            r = self.w.heute%s.schlag
            if s.fenster<r<s.schlag-s.fenster and s.schlag-r<=.7 and self.t.wuerfel.random()<.7:
                return False
        # Große Künste, die ihr Fenster brauchen, meist bis dahin aufheben.
        if typ=="klassenkunst" and s and s.grosse and f["platz"]!=4 and self.w.wege.voll(self.h).stand<s.hoch and self.t.wuerfel.random()<.9:
            return False
        return super().versuch(typ, **f)

    def taktieren(self, wach):
        """Ein Heiler mit Takt steht vorn und hält ihn mit Klinge und freier Fähigkeit, solange niemand ihn dringend braucht."""
        h = self.h
        ziel = min((v for v in self.l.menge.values() if v.wach), key=lambda v:math.dist((v.x, v.z), (h.x, h.z)))
        if math.dist((h.x, h.z), (ziel.x, ziel.z))>self.klasse.weite+ziel.r-.4:
            self.geh(ziel.x, ziel.z)
            return False
        if min(p.hp for p in self.l.leute() if p.hp>0)<72:
            return False
        for typ in ("kunst", "schlag"):
            if self.versuch(typ, ziel=ziel.id):
                self.denken = .1*self.t.wuerfel.uniform(.8, 2)
                return True
        return False

    def heile(self, leute, bereit):
        h, w = self.h, klassen.weg(self.h)
        wach = any(v.wach for v in self.l.menge.values())
        leben = [p.hp for p in leute if p.hp>0]
        if bereit and wach and min(leben)>=45:
            def wund(weite):
                return sum(p.hp<85 and math.dist((p.x, p.z), (h.x, h.z))<=weite for p in leute if p.hp>0)
            platz, voll = 0, self.fokus()>=RESERVE   # Teure Künste nur, wenn danach noch eine Heilung geht.
            if w.rundheilung and wund(w.rundheilung[1])>=2:
                platz = 4
            elif w.wellenheilung and voll and wund(w.wellenheilung[1])>=2:
                platz = 5
            elif w.becken and voll and wund(klassen.BECKEN["radius"])>=3:
                platz = 2
            elif w.hallheilung and voll and wund(klassen.HALL["weite"])>=3 and self.w.wege.voll(h).stand>=self.klasse.stand.tief:
                platz = 2
            elif w.schlagheilung and voll and wund(w.schlagheilung[0])>=2 and self.w.wege.voll(h).stand<self.klasse.stand.hoch:
                platz = 2 if self.w.heute>=self.w.wege.voll(h).kunst[0] else 5     # hält den Refrain
            if w.schlagheilung and not platz and self.taktieren(wach):
                return True
            if platz and self.versuch("klassenkunst", platz=platz, ziel=0):
                self.denken = .3*self.t.wuerfel.uniform(.8, 2)
                return True
        return super().heile(leute, bereit)

    def tick(self):
        wach = [v for v in self.l.menge.values() if v.wach]
        if wach and self.h.hp>0 and self.denken<=.1 and self.rolle==STUETZE and not self.l.geflutet:
            ziel = min(wach, key=lambda v:(-v.stark, v.hp))
            for platz, wen in ((1, 0), (0, ziel.id)):   # Die Gruppe stärken, das stärkste Ziel schwächen.
                if self.versuch("rollenkunst", platz=platz, ziel=wen):
                    self.denken = .3*self.t.wuerfel.uniform(.8, 2)
                    return
        super().tick()


class Messung(Muehlengrund):
    def runTest(self): pass

    def lauf(self, gruppe, grad, samen, einfach=False, frist=1200):
        self.setUp()
        self.wuerfel = random.Random(samen)
        self.m.zufall = random.Random(samen)
        for h in self.h:
            self.w.weg(h)
        plaetze = [GRUPPEN[gruppe].get(i, STAMM[i]) for i in range(5)]
        wer = []
        for i, p in enumerate(plaetze):
            h = self.neu("X"+NAMEN[i].lower(), p[0], p[1])
            wer.append(h)
        l = self.hinein(*wer, grad=grad)
        for h, p in zip(wer, plaetze):
            if len(p)>2:
                self.tu(h, "tierRufen", art=p[2])
        art = Spieler if einfach else Kenner
        spieler, nieder, alt = [art(self, l, h) for h in wer], [0], l.zurueck

        def zurueck():
            nieder[0] += 1
            alt()
        l.zurueck = zurueck
        tiere, t, fort, war = self.w.wege.tiere, 0, 0, 0
        taktende, refrain, zeit = [h for h in wer if klassen.KLASSEN[h.rolle].stand and klassen.KLASSEN[h.rolle].stand.schlag], 0, 0
        while t<frist*10 and not l.gewonnen and not nieder[0]:
            for s in spieler:
                s.tick()
            self.takt()
            self.w.meldungen.clear()
            t += 1
            if l.kampf():
                for h in taktende:
                    zeit += 1
                    refrain += self.w.wege.voll(h).stand>=klassen.KLASSEN[h.rolle].stand.tief
                for i, b in tiere.da.items():
                    war += 1
                    fort += not tiere.kaempft(self.w.held[i])
        rest = [v.stark for v in l.menge.values()]
        ende = "Sieg" if l.gewonnen else "Wächter" if any(v.stark==2 and v.wach for v in l.menge.values()) or nieder[0] and l.offen else "Weg"
        aus = dict(gruppe=gruppe, grad=grad, samen=samen, sieg=l.gewonnen, zeit=t/10, dauer=l.dauer, ende=ende, rest=len(rest),
                   anteil=[l.beitrag.get(h.id, 0) for h in wer], tierfort=fort/war if war else None, refrain=refrain/zeit if zeit else None)
        self.w.pause()
        return aus


def eins(auftrag):
    logging.disable(logging.CRITICAL)
    muehle.MASSWUCHT = auftrag[-1]
    return Messung().lauf(*auftrag[:-1])


if __name__=="__main__":
    a = argparse.ArgumentParser()
    a.add_argument("--gruppe", default="", help="Anfang des Namens, mehrere mit Komma: "+", ".join(GRUPPEN))
    a.add_argument("--grad", default="0,1,2")
    a.add_argument("--laeufe", type=int, default=8)
    a.add_argument("--ab", type=int, default=0, help="erster Samen")
    a.add_argument("--kerne", type=int, default=3)
    a.add_argument("--einfach", action="store_true", help="Testspieler ohne die Eigenart ihrer Klasse")
    a.add_argument("--wucht", type=float, default=muehle.MASSWUCHT, help="MASSWUCHT zum Ausprobieren")
    p = a.parse_args()
    namen = [g for g in GRUPPEN if any(g.startswith(x) for x in p.gruppe.split(","))]
    auftraege = [(g, int(q), s, p.einfach, p.wucht) for g in namen for q in p.grad.split(",") for s in range(p.ab, p.ab+p.laeufe)]
    alles = defaultdict(list)
    with ProcessPoolExecutor(p.kerne) as pool:
        for r in pool.map(eins, auftraege):
            alles[r["gruppe"], r["grad"]].append(r)
    print(f"{'Gruppe':20}{'Grad':17}{'Siege':8}{'Kampf s':>8}  {'verloren am':24}{'Beitrag je Platz in %':24}Tier fort")
    for (g, q), r in alles.items():
        s = [x for x in r if x["sieg"]]
        wo = ", ".join(f"{sum(x['ende']==e for x in r)}x {e}" for e in ("Weg", "Wächter") if any(x["ende"]==e for x in r))
        summe = [sum(x["anteil"][i] for x in r) for i in range(5)]
        teile = " ".join(f"{100*n/(sum(summe) or 1):3.0f}" for n in summe)
        tier = [x["tierfort"] for x in r if x["tierfort"] is not None]
        lied = [x["refrain"] for x in r if x["refrain"] is not None]
        print(f"{g:20}{GRADE[q]:17}{len(s):2} / {len(r):<3}{sum(x['dauer'] for x in s)/len(s) if s else 0:8.0f}  {wo:24}{teile:24}{f'{100*sum(tier)/len(tier):.0f} %' if tier else ''}{f'Refrain {100*sum(lied)/len(lied):.0f} % der Kampfzeit' if lied else ''}")
