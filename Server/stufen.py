"""Stufentempo (O60): dieselbe Tabelle wie im Einzelspiel (Spiel/Stufentempo.cs), gerechnet in tools/fortschritt/stufentempo.py.

xp ist am Server die Gesamtsumme, im Einzelspiel der Stand innerhalb der Stufe. "stufentempo.py --abgleich" vergleicht alle Zahlen.
"""
from bisect import bisect_right
from itertools import accumulate

BEDARF = (600, 1300, 2200, 4700, 5200, 5700, 6300, 6800, 7400, 8000, 8600, 9300, 10000, 10700, 11500, 12300, 13200, 14000, 15000)
SCHWELLE = (0, *accumulate(BEDARF))   # Gesamt-EP, mit denen Stufe 1 bis 20 beginnt
HOECHST = len(SCHWELLE)
EP = dict(Gegner=32, Schuetze=52, Elite=102, Boss=155, Auftrag=550, Hauptauftrag=1100, Arbeit=75, Ort=150, Verlies=1100, VerliesNochmal=150)

# Verlies je Grad (O86): normal, heroisch, Herausforderung. Begründung und gemessene Kampfzeiten: Doku/Wo-ist-was/fortschritt.md
VERLIES_GRAD = (100, 130, 170)     # Prozent auf EP und Münzen
VERLIES_LEGENDE = (50, 65, 80)     # Prozent, dass das Stück legendär statt episch ist
VERLIES_HUB = (1, 2, 3)            # Stufen über 20, nur für Figuren auf der Höchststufe
VERLIES_ERZ = (1, 2, 3)


def verlies(grad, wert):
    """EP oder Münzen eines Verlieses im gewählten Grad."""
    return wert*VERLIES_GRAD[grad]//100


def verlies_stueck(grad, s, wurf):
    """(Güte, Stufe) des Stücks für eine Figur der Stufe s; wurf liegt in 0..1."""
    return 4 if wurf*100 < VERLIES_LEGENDE[grad] else 3, s+(VERLIES_HUB[grad] if s >= HOECHST else 0)


def stufe(xp):
    return max(1, bisect_right(SCHWELLE, xp))


def bedarf(s):
    """EP von Stufe s zur nächsten; 0 auf der Höchststufe."""
    return BEDARF[s-1] if 1 <= s < HOECHST else 0


def rest(xp):
    """EP innerhalb der laufenden Stufe, passend zu bedarf(stufe(xp))."""
    return xp-SCHWELLE[stufe(xp)-1]


def anheben(h):
    """Figuren aus der Zeit von 100 EP je Stufe behalten Stufe und Anteil zur nächsten. Bei neuen Figuren ändert sich nichts."""
    if stufe(h.xp) < h.stufe <= HOECHST:
        h.xp = SCHWELLE[h.stufe-1]+bedarf(h.stufe)*(h.xp % 100)//100
