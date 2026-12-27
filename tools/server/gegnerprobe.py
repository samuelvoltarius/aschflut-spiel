"""Misst, was laufende Gegner der offenen Welt den Server je Schritt kosten und was Verlangsamung bewirkt (O110).

python -X utf8 -B tools/server/gegnerprobe.py [--karte welt.zip] [--schritte 600]

Eigene Welt im Arbeitsspeicher. Alle Gegner werden zugleich gereizt, jeder von derselben Zahl Figuren, die um ihn herumlaufen.
Ohne --karte gilt die flache Prüfkarte. Ein Schritt des Servers darf 100 ms dauern (dienst.TAKT).
"""
import argparse
import math
import random
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"Server"))
sys.dont_write_bytecode = True

import test_weltzustand                                             # noqa: E402
from kern import GEGNER_AB                                          # noqa: E402
from test_besitz import alles                                       # noqa: E402
from welt import Welt                                               # noqa: E402
from weltraster import Weltraster                                   # noqa: E402

BUCHSTABEN = "abcdefghijklmnopqrstuvwxyz"


def welt(rollen):
    Welt.jetzt = 1_000_000
    w = Welt(":memory:", alles)
    leute = []
    for n, rolle in enumerate(rollen):
        name = "Probe"+BUCHSTABEN[n//26]+BUCHSTABEN[n%26]
        leute.append(w.neu(dict(typ="beitritt", version=1, name=name, rolle=rolle, form="w"))[0])
    return w, leute


def kosten(je, schritte, laufend):
    """Dauer von Kampf.tick in ms. `laufend`: Die Ziele laufen um die Gegner, sonst stehen alle außer Reichweite."""
    w, leute = welt(["bogen"]*8*je)
    k = w.kampf
    dauer, weit = [], 0.
    for n in range(schritte):
        for i, v in enumerate(k.leben.values()):
            v.hp = v.maxhp
            px, pz = k.platz[v.id]
            for j, h in enumerate(leute[i*je:(i+1)*je]):
                a = n*.045+j*2*math.pi/je
                h.x, h.z, h.hp = (px+9*math.cos(a), pz+9*math.sin(a), 100) if laufend else (px+40, pz+40, 100)
                if laufend:v.beitraege[str(h.id)] = 5
        w.heute += .1
        w.zeit += 100_000
        ab = time.perf_counter()
        k.tick(.1)
        dauer.append((time.perf_counter()-ab)*1000)
        weit = max(weit, *(math.dist((v.x, v.z), k.platz[v.id]) for v in k.leben.values()))
        w.meldungen.clear()
    dauer.sort()
    w.pause()
    return dauer[len(dauer)//2], dauer[int(len(dauer)*.99)], dauer[-1], weit


def flucht(bremsen, gegner, sekunden=40., samen=1):
    """Ein Bogenschütze weicht im Kreis aus. Gibt Zahl der Ansagen aus der Nähe und die mittlere Entfernung zurück."""
    w, (h,) = welt(["bogen"])
    k, v = w.kampf, w.kampf.leben[gegner]
    px, pz = k.platz[v.id]
    zufall = random.Random(samen)
    h.x, h.z = px+8, pz
    hiebe, weit, n = 0, 0., round(sekunden*10)
    for _ in range(n):
        v.hp, h.hp = v.maxhp, 100
        v.beitraege[str(h.id)] = 5
        if bremsen:w.wege.zeichen(v).langsam_bis = w.heute+1
        # Weg vom Gegner, aber höchstens 10 m vom Startplatz; der Schütze steht jede zweite Sekunde zum Zielen.
        if int(w.heute)%2:
            d = max(.1, math.dist((h.x, h.z), (v.x, v.z)))
            x, z = h.x+(h.x-v.x)/d*.45, h.z+(h.z-v.z)/d*.45
            if math.dist((x, z), (px, pz))>10:
                a = math.atan2(h.z-pz, h.x-px)+.045*(1 if zufall.random()<.97 else -1)
                x, z = px+10*math.cos(a), pz+10*math.sin(a)
            h.x, h.z = x, z
        w.heute += .1
        w.zeit += 100_000
        vor = k.schlagziel.get(v.id)
        k.tick(.1)
        hiebe += k.schlagziel.get(v.id) not in (None, vor)
        weit += math.dist((h.x, h.z), (v.x, v.z))/n
        w.meldungen.clear()
    w.pause()
    return hiebe, weit


if __name__=="__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--karte")
    p.add_argument("--schritte", type=int, default=600)
    a = p.parse_args()
    if a.karte:
        test_weltzustand.RASTER = Weltraster(a.karte)   # Von dort holt jede Testwelt ihren Boden.
    print("Kampf.tick mit 8 Gegnern, ms je Schritt        Mitte   99 %    längste   weiteste Verfolgung")
    for text, je, laufend in (("niemand kämpft, 8 Figuren", 1, False), ("je 1 Figur", 1, True), ("je 5 Figuren", 5, True), ("je 16 Figuren", 16, True)):
        m, q, x, weit = kosten(je, a.schritte, laufend)
        print(f"  {text:<42} {m:8.3f} {q:7.3f} {x:8.3f} {weit:8.1f} m")
    print("Ausweichender Bogenschütze, 40 s                    Schläge   mittlere Entfernung")
    for name, g in (("Schlackenwächter", GEGNER_AB+3), ("Glutpanzer", GEGNER_AB+100), ("Kronenhirsch", GEGNER_AB+102)):
        for bremsen in (False, True):
            n, weit = flucht(bremsen, g)
            print(f"  {name+(', verlangsamt' if bremsen else ''):<42} {n:8} {weit:14.1f} m")
