"""Raumplan der Versunkenen Mühle: Grundriss, Hindernisse, Gegner. Zahlen aus Spiel/Muehlenwelt.cs, der Test vergleicht sie.

Karte wie im Spiel: x nach Osten, z nach Süden, Eingang im Süden bei z = 32.
"""
from __future__ import annotations
from functools import lru_cache
import math

X0, Z0, NX, NZ = -24, -70, 48, 108
PLAN = ((-6, 6, 22, 33), (-2, 2, 13, 22), (-12, 12, -4, 13), (-19, -14, 22, 30), (-14, -6, 25, 28), (-18, -15, 5, 22), (-15, -12, 5, 9),
        (-2, 2, -11, -4), (-14, 14, -30, -11), (-2, 2, -40, -30), (-15, 15, -66, -40))
STOLLEN, TOR = 1, 9     # bei Hochwasser überflutet; hinter dem Wehrtor
EINGANG, AUSGANG = (0., 27.6), (0., 32.)
WEHRRAD, STAUHEBEL, KEILKISTE = (-7.5, -20.), (11.5, -53.), (-4.2, -14.2)
_rund = [((-8., -47.), .95), ((8., -47.), .95), ((-8., -59.), .95), ((8., -59.), .95), ((-6., 4.5), .55), ((6., 4.5), .55)]
_rund += [(p, .6) for p in ((-11.4, -3.4), (-10.2, -3.4), (11.4, 12.4), (13.4, -11.6), (13.4, -12.8), (-14.6, 29.4))]
_rund += [(WEHRRAD, .45), (STAUHEBEL, .45), ((9.4, .5), .35), ((-6., -63.4), .7), (KEILKISTE, .5), ((-4.6, 30.6), .85), ((4.6, 24.4), .35)]
_rund += [((-12.7, -22.4+i*1.6), 1.) for i in range(4)]+[((-1.4+i*1.4, -64.6), 1.1) for i in range(3)]
HINDERNISSE = tuple(_rund)

# Nummer: Name, Leben, Schaden, Tempo, Radius
WESEN = {0:("Schlammkrabbe", 51, 10, 3.98, .389), 1:("Stollenlicht", 66, 13, 2.1, .42), 2:("Wehrbrecher", 149, 18, 2.32, .66),
         3:("Strömling", 60, 11, 4.23, .47), 5:("Radwächter", 161, 19, 1.83, .65), 11:("Der Mühlwächter", 2710, 29, 2.71, 1.24)}
ELITE = {1:"Hornbläserin Quell", 5:"Radwächter Molk"}
BESETZUNG = ((1, 7.6, .2, 1, True), (2, -3, 1.5, 1, False), (0, 3, 2.5, 1, False), (3, -16.5, 12, 3, False),
             (5, 0, -24.5, 2, True), (1, 7, -25, 2, False), (11, 0, -56, 5, False))
WAECHTER = 11


class Raum:
    """Ein begehbarer Zustand der Mühle. Es gibt höchstens vier: mit und ohne Hochwasser, Wehrtor zu oder offen."""
    def __init__(self, hochwasser, offen):
        zu = {STOLLEN} if hochwasser else set()
        if not offen:
            zu.add(TOR)
        self.zellen = {(x, z) for i, (a, b, c, d) in enumerate(PLAN) if i not in zu for x in range(a, b) for z in range(c, d)}
        self.fest = {}
        for (x, z), r in HINDERNISSE:
            for i in range(math.floor(x-2), math.floor(x+2)+1):
                for j in range(math.floor(z-2), math.floor(z+2)+1):
                    self.fest.setdefault((i, j), []).append((x, z, r))
        self.gehbar = {q for q in self.zellen if self.frei(q[0]+.5, q[1]+.5)}
        self.felder = {}

    def frei(self, x, z, r=.34):
        if any((math.floor(x+a), math.floor(z+b)) not in self.zellen for a in (-r, r) for b in (-r, r)):
            return False
        return all((x-u)**2+(z-v)**2>=(r+s)**2 for u, v, s in self.fest.get((math.floor(x), math.floor(z)), ()))

    def weg(self, x, z, u, v, r=.34):
        n = max(1, math.ceil(math.hypot(u-x, v-z)/.22))
        return all(self.frei(x+(u-x)*i/n, z+(v-z)*i/n, r) for i in range(1, n+1))

    def sicht(self, x, z, u, v):
        n = max(1, math.ceil(math.hypot(u-x, v-z)/.3))
        for i in range(1, n):
            a, b = x+(u-x)*i/n, z+(v-z)*i/n
            q = math.floor(a), math.floor(b)
            if q not in self.zellen or any(s>=.9 and (a-c)**2+(b-d)**2<s*s for c, d, s in self.fest.get(q, ())):
                return False
        return True

    def gehe(self, x, z, u, v):
        for q in ((u, v), (u, z), (x, v)):
            if q!=(x, z) and self.weg(x, z, *q):
                return q
        return x, z

    def zelle(self, x, z):
        q = math.floor(x), math.floor(z)
        if q in self.gehbar:
            return q
        nah = [(i, j) for i in range(q[0]-2, q[0]+3) for j in range(q[1]-2, q[1]+3) if (i, j) in self.gehbar]
        return min(nah, key=lambda n:(n[0]+.5-x)**2+(n[1]+.5-z)**2, default=None)

    def naechster(self, x, z, u, v):
        """Der nächste Wegpunkt von (x,z) nach (u,v), auch um Ecken. None, wenn es keinen Weg gibt."""
        if self.weg(x, z, u, v):
            return u, v
        a, b = self.zelle(x, z), self.zelle(u, v)
        if a is None or b is None:
            return None
        if b not in self.felder:
            if len(self.felder)>400:
                self.felder.clear()
            weite, reihe = {b:0}, [b]
            for i, j in reihe:
                for q in ((i+1, j), (i-1, j), (i, j+1), (i, j-1)):
                    if q in self.gehbar and q not in weite:
                        weite[q] = weite[i, j]+1
                        reihe.append(q)
            self.felder[b] = weite
        weite = self.felder[b]
        if a not in weite:
            return None
        # So weit voraus, wie es geradeaus geht; das glättet den Weg.
        punkt = None
        for _ in range(6):
            a = min(((a[0]+i, a[1]+j) for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))), key=lambda q:weite.get(q, 9999))
            q = a[0]+.5, a[1]+.5
            if punkt is None or self.weg(x, z, *q):
                punkt = q
            if not weite.get(a):
                break
        return punkt


@lru_cache(maxsize=4)
def raum(hochwasser, offen):
    return Raum(hochwasser, offen)
