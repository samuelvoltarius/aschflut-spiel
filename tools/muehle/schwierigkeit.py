"""Wie schwer ist ein Grad der Mühle am Server wirklich, und was bringt er je Stunde? Ergänzt messen.py, ändert keine Spielwerte.

python -X utf8 -B tools/muehle/schwierigkeit.py                                      Vergleichsgruppe, alle Grade, 48 Läufe
python -X utf8 -B tools/muehle/schwierigkeit.py --grad 1 --traege 3 --gruppe alle    jeder Weg mit langsamen Spielern
python -X utf8 -B tools/muehle/schwierigkeit.py --grad 1 --gradwucht 1.35            einen anderen Gradwert ausprobieren

--traege N: Die Testspieler brauchen N-mal so lange zum Überlegen. --ohne 4 lässt einen Platz weg (2 bis 4 sind Schaden).
Siege zählen beim ersten Anlauf. Nach einer Niederlage geht der Lauf weiter wie im Spiel, höchstens --versuche Anläufe.
Lohn: ohne Rückweg und Sammeln der Gruppe, mit --anlauf Minuten je Lauf dazu (Annahme).
"""
import argparse
import ast
import logging
import random
import sys
from collections import defaultdict
from concurrent.futures import ProcessPoolExecutor
from math import sqrt
from statistics import mean

import messen                                      # setzt auch den Pfad auf Server/
import beute
import klassen
import muehle
import nachschmieden
import stufen
from messen import GRUPPEN, NAMEN, STAMM, Kenner, Messung
from muehle import GRADE


class Traege(Kenner):
    traege = 1.

    def tick(self):
        if self.denken>0:
            self.denken += .1*(1-1/self.traege)
        super().tick()


class Schwere(Messung):
    def spiel(self, gruppe, grad, samen, traege, ohne, versuche, frist=2400):
        self.setUp()
        self.wuerfel = random.Random(samen)
        self.m.zufall = random.Random(samen)
        for h in self.h:
            self.w.weg(h)
        plaetze = [(NAMEN[i], GRUPPEN[gruppe].get(i, STAMM[i])) for i in range(5) if i not in ohne]
        wer = [self.neu("X"+n.lower(), p[0], p[1]) for n, p in plaetze]
        l = self.hinein(*wer, grad=grad)
        for h, (_, p) in zip(wer, plaetze):
            if len(p)>2:
                self.tu(h, "tierRufen", art=p[2])
        spieler, nieder, alt = [Traege(self, l, h) for h in wer], [0], l.zurueck
        for s in spieler:
            s.traege = traege

        def zurueck():
            nieder[0] += 1
            alt()
        l.zurueck = zurueck
        t = stuerze = 0
        liegt, tief = set(), 100.
        while t<frist*10 and not l.gewonnen and nieder[0]<versuche:
            for s in spieler:
                s.tick()
            self.takt()
            self.w.meldungen.clear()
            t += 1
            unten = {h.id for h in wer if h.hp<=0}
            if not nieder[0]:
                stuerze += len(unten-liegt)
                tief = min([tief]+[h.hp for h in wer])
            liegt = unten
        aus = dict(gruppe=gruppe, grad=grad, erst=l.gewonnen and not nieder[0], sieg=l.gewonnen, zeit=t/10, stuerze=stuerze, tief=max(0, tief))
        self.w.pause()
        return aus


def ausprobieren(gruppe, setze):
    """Werte des getauschten Wegs nur für diese Messung ändern: Feldname=Wert, bei der Schattenklinge auch nebel.vorbei=(.3,.5)."""
    for teil in filter(None, setze.split(";")):
        feld, wert = teil.split("=")
        wert = ast.literal_eval(wert)
        if feld.startswith("nebel."):
            klassen.NEBEL[feld[6:]] = wert
            continue
        for klasse, weg, *_ in GRUPPEN[gruppe].values():
            w = klassen.KLASSEN[klasse].wege[weg-1]
            getattr(w, feld)
            object.__setattr__(w, feld, wert)


def eins(a):
    logging.disable(logging.CRITICAL)
    *auftrag, wucht, leben, setze = a
    grad = auftrag[1]
    ausprobieren(auftrag[0], setze)
    for name, wert in (("GRADWUCHT", wucht), ("GRADLEBEN", leben)):
        if wert:
            alt = getattr(muehle, name)
            setattr(muehle, name, alt[:grad]+(wert,)+alt[grad+1:])
    try:
        return Schwere().spiel(*auftrag)
    except KeyError as e:          # Serverfehler, kein Messergebnis: am Ende melden, nicht als Niederlage zählen
        return dict(gruppe=auftrag[0], grad=grad, samen=auftrag[2], fehler=repr(e))


def spanne(k, n):
    """Wilson, 95 %."""
    z, p = 1.96, k/n
    m, d = p+z*z/(2*n), z*sqrt(p*(1-p)/n+z*z/(4*n*n))
    return 100*(m-d)/(1+z*z/n), 100*(m+d)/(1+z*z/n)


def lohn(grad, minuten):
    """Je Stunde, für den 1. bis 3. Sieg des Tages im Mittel und für jeden weiteren."""
    f = 60/minuten
    ep, nochmal = stufen.verlies(grad, beute.VERLIES_EP), stufen.verlies(grad, beute.NOCHMAL_EP)
    gold = (stufen.verlies(grad, beute.VERLIES_GOLD)+(beute.VOLLE_SIEGE-1)*stufen.verlies(grad, beute.GOLD))/beute.VOLLE_SIEGE
    return (f"{f:5.1f} Siege/h | 1.-3. Sieg: {f*ep:5.0f} EP, {f*gold:4.0f} Münzen, {f*stufen.VERLIES_ERZ[grad]:4.1f} Erz, Stufe 20 dazu {f*nachschmieden.VERLIES_STAUB[grad]:4.0f} Staub, "
            f"{f*nachschmieden.VERLIES_STAHL[grad]:4.1f} Stahl | danach: {f*nochmal:5.0f} EP, {f*stufen.verlies(grad, beute.GOLD):3.0f} Münzen")


if __name__=="__main__":
    a = argparse.ArgumentParser()
    a.add_argument("--gruppe", default="stamm", help="Anfang des Namens, mehrere mit Komma, oder alle")
    a.add_argument("--grad", default="0,1,2")
    a.add_argument("--laeufe", type=int, default=48)
    a.add_argument("--ab", type=int, default=100, help="erster Samen")
    a.add_argument("--kerne", type=int, default=2)
    a.add_argument("--versuche", type=int, default=1)
    a.add_argument("--traege", type=float, default=1.)
    a.add_argument("--ohne", default="", help="Plätze, die leer bleiben, etwa 4 oder 3,4")
    a.add_argument("--gradwucht", type=float, default=0)
    a.add_argument("--gradleben", type=float, default=0)
    a.add_argument("--setze", default="", help="Werte des Wegs ausprobieren, mit ; getrennt: tierschutz=.8;rundheilung=(.05,12.)")
    a.add_argument("--anlauf", type=float, default=8., help="Minuten je Lauf außerhalb der Mühle, Annahme")
    p = a.parse_args()
    ohne = tuple(int(x) for x in p.ohne.split(",") if x)
    namen = [g for g in GRUPPEN if p.gruppe=="alle" or any(g.startswith(x) for x in p.gruppe.split(","))]
    auftraege = [(g, int(q), s, p.traege, ohne, p.versuche, p.gradwucht, p.gradleben, p.setze) for g in namen for q in p.grad.split(",") for s in range(p.ab, p.ab+p.laeufe)]
    alles, kaputt = defaultdict(list), []
    with ProcessPoolExecutor(p.kerne) as pool:
        for r in pool.map(eins, auftraege, chunksize=4):
            if "fehler" in r:
                kaputt.append(r)
            else:
                alles[r["gruppe"], r["grad"]].append(r)
    print(f"traege {p.traege:g}, ohne {ohne or '-'}, Versuche {p.versuche}, Gradwucht {p.gradwucht or muehle.GRADWUCHT}, Gradleben {p.gradleben or muehle.GRADLEBEN} {p.setze}")
    print(f"{'Gruppe':20}{'Grad':17}{'erster Anlauf':16}{'95 %':>10}{'am Ende':>9}{'min/Sieg':>9}{'Stürze':>8}{'ohne Sturz':>11}{'tiefstes Leben':>15}")
    summe = defaultdict(list)
    for (g, q), r in alles.items():
        n, k, e = len(r), sum(x["erst"] for x in r), sum(x["sieg"] for x in r)
        u, o = spanne(k, n)
        je = sum(x["zeit"] for x in r)/60/e if e else 0
        summe[q].append((r, je))
        print(f"{g:20}{GRADE[q]:17}{f'{k} / {n}':16}{f'{u:.0f}-{o:.0f}':>10}{e:9}{je:9.1f}{mean(x['stuerze'] for x in r):8.1f}{sum(not x['stuerze'] for x in r):11}{mean(x['tief'] for x in r):15.0f}")
    for r in kaputt:
        print(f"ABBRUCH durch Serverfehler, nicht gezählt: {r['gruppe']} {GRADE[r['grad']]} Samen {r['samen']}: {r['fehler']}")
    print("\nLohn je Stunde und Figur, Niederlagen eingerechnet")
    for q, l in summe.items():
        r = [x for y, _ in l for x in y]
        siege = sum(x["sieg"] for x in r)
        if siege:
            je = sum(x["zeit"] for x in r)/60/siege
            for z in (0, p.anlauf):
                print(f"{GRADE[q]:17}{f'+{z:g} min Anlauf':16}{lohn(q, je+z*len(r)/siege)}")
