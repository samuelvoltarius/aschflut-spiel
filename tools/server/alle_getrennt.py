"""Lässt Servertests mit getrenntem Schreiber laufen (O109) und vergleicht am Ende jeder Welt Speicher und Datei Zeile für Zeile.

python -X utf8 -B tools/server/alle_getrennt.py test_post test_auktion ...
"""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"Server"))
sys.dont_write_bytecode = True

import kern                                                         # noqa: E402
import schreiber                                                    # noqa: E402

abweichung, geprueft = [], [0]
roh_init, roh_zu = kern.Speicher.__init__, schreiber.Schreibbuch.close


def init(self, pfad, sicherung=None, getrennt=False):
    roh_init(self, pfad, sicherung, sicherung is None)  # Aus einer Sicherung entsteht die Datei direkt.


def vergleiche(db):
    if db.in_transaction:
        return
    db.fertig()
    geprueft[0] += 1
    a, b = list(db.iterdump()), list(db.platte.iterdump())
    if a!=b:
        abweichung.append(next(((x, y) for x, y in zip(a, b) if x!=y), (len(a), len(b))))


def zu(self):
    if self.strang.is_alive():
        vergleiche(self)
    roh_zu(self)


class Pruefung(unittest.TextTestResult):
    def stopTest(self, test):
        for w in list(offene):
            try:
                if not w.fehler and w.strang.is_alive():
                    vergleiche(w)
            except Exception as e:
                abweichung.append((str(test), repr(e)))
        offene.clear()
        super().stopTest(test)


offene = []
roh_ein = schreiber.Schreibbuch.einrichten


def einrichten(self, pfad):
    roh_ein(self, pfad)
    offene.append(self)


kern.Speicher.__init__ = init
schreiber.Schreibbuch.close = zu
schreiber.Schreibbuch.einrichten = einrichten

if __name__=="__main__":
    r = unittest.TextTestRunner(resultclass=Pruefung, verbosity=0).run(unittest.defaultTestLoader.loadTestsFromNames(sys.argv[1:]))
    print("Welten verglichen:", geprueft[0], "Abweichungen:", len(abweichung), *map(str, abweichung[:5]), sep="\n")
    sys.exit(not r.wasSuccessful() or bool(abweichung))
