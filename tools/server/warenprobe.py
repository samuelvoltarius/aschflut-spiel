"""48 Welttage Warenkette ohne Spieler: Mahlzeiten, Aufträge, Preise und was die Dorfleute selbst erledigen.

Aufruf: python -X utf8 -B tools/server/warenprobe.py [--laeufe 12] [--tage 48]
Alles im Speicher, keine Karte, kein Netz. Gleiche Samen geben gleiche Zahlen.
"""
import argparse
import pathlib
import random
import statistics
import sys
import time

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2]/"Server"))
import lieferketten as lk            # noqa: E402
from test_besitz import alles        # noqa: E402
from welt import Welt                # noqa: E402

p = argparse.ArgumentParser()
p.add_argument("--laeufe", type=int, default=12)
p.add_argument("--tage", type=int, default=48)
A = p.parse_args()
zeilen, dauer, preise = [], [], {x:[] for x in lk.BASIS}
kassen = {x:[] for x in [*map(lk.konto, lk.BETRIEBE), lk.LEUTE, lk.KASSE]}
for same in range(A.laeufe):
    w = Welt(":memory:", alles)
    k, t = w.ketten, w.ketten.wert("stunde")
    k.zufall = random.Random(same)
    w.wetter = lambda:"regen" if t%24>=12 and t%24<18 else "klar"
    summe = dict(w.buch.besitzsummen())["gold"]-k.wert("umland")
    for _ in range(A.tage*24):
        t += 1
        ab = time.perf_counter()
        with k.db:
            k.stunde(t)
        if hasattr(k, "ankommen"):
            k.ankommen(t)
        dauer.append(time.perf_counter()-ab)
        if t%24==0:
            for x in preise:
                preise[x].append(k.preis(x)*100/lk.BASIS[x])
            for x in kassen:
                kassen[x].append(k.kasse(x))
    assert dict(w.buch.besitzsummen())["gold"]-k.wert("umland")==summe, "Münzen"
    n = lambda sql:k.db.execute(sql).fetchone()[0]
    zeilen.append((k.wert("hunger"), n("SELECT count(*) FROM kettenstoerung"), n("SELECT count(*) FROM kettenauftrag"),
                   n("SELECT count(*) FROM kettenauftrag WHERE ende='erfüllt'"), n("SELECT count(*) FROM kettenauftrag WHERE ende='verfallen'"), k.wert("getragen"),
                   n("SELECT count(*) FROM kettenstoerung WHERE ende='leute'"), n("SELECT count(*) FROM kettenstoerung WHERE ende='dorf' AND art NOT LIKE 'maeuse%'"),
                   k.wert("ueberstunden"), k.wert("armentisch"), k.wert("umland")))
    w.pause()
print(f"{A.laeufe} Läufe zu {A.tage} Tagen, {A.tage*12} Mahlzeiten je Lauf")
for name, werte in zip(("fehlende Mahlzeiten", "Störungen", "Aufträge", "  davon erfüllt", "  davon verfallen", "getragene Waren", "vom Dorf gerichtet", "nur geflickt",
                       "Überstunden", "Essen vom Dorf bezahlt", "Geld aus dem Umland"), zip(*zeilen)):
    print(f"{name:22} Mittel {statistics.mean(werte):6.1f}   {min(werte)} bis {max(werte)}")
print("Preis in % des Grundpreises, Mittel (niedrigster bis höchster): "+", ".join(f"{x} {statistics.mean(v):.0f} ({min(v):.0f} bis {max(v):.0f})" for x, v in preise.items()))
print("Kassen, Mittel (niedrigste bis höchste): "+", ".join(f"{x.removeprefix('betrieb.')} {statistics.mean(v):.0f} ({min(v)} bis {max(v)})" for x, v in kassen.items()))
dauer.sort()
print(f"Eine Weltstunde: Mitte {dauer[len(dauer)//2]*1000:.2f} ms, 99 % unter {dauer[len(dauer)*99//100]*1000:.2f} ms, längste {dauer[-1]*1000:.1f} ms")
