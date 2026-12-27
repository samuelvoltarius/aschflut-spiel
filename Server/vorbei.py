"""An Figuren vorbeikommen: gleiten, um Wartende herumtreten, durch versperrte Türen schlüpfen (O155).

Niemand wird geschoben: Geändert wird immer nur der Schritt dessen, der selbst läuft.
"""
from __future__ import annotations
import math

ENG = .7               # Nur Figuren ohne Gespann, Summe beider Radien
TRITT = 200_000        # So lange frontal vor einem Wartenden, dann ein Schritt zur Seite (Mikrosekunden)
SCHLUPF = 600_000      # Geht es auch seitlich nicht, lässt der Wartende durch
WINKEL = math.radians(25)


class Vorbei:
    def __init__(self):
        self.stau = {}         # Figur -> wie lange sie kaum vorankommt
        self.vor = {}          # Figur -> wer sie in diesem Schritt aufhält
        self.durch = set()     # (Läufer, Wartender), solange sie sich durchlassen

    def haelt(self, i, j, r):
        """j hält i auf. Ein Gespann lässt niemanden durch."""
        if r<=ENG:
            self.vor.setdefault(i, set()).add(j)

    def frei(self, i, j):
        return bool(self.durch) and ((i, j) in self.durch or (j, i) in self.durch)

    def wartende(self, held, i):
        """Stehende Figuren, die i gerade aufhalten."""
        return [j for j in self.vor.get(i, ()) if j in held and not (held[j].vx or held[j].vz)]

    def richtung(self, w, h):
        """Laufrichtung für diesen Schritt. Wer genau frontal vor einem Wartenden steht, tritt etwas zur Seite, wenn es dort weitergeht."""
        if self.stau.get(h.id, 0)>=TRITT:
            for j in self.wartende(w.held, h.id):
                b = w.held[j]
                dx, dz = b.x-h.x, b.z-h.z
                d = math.hypot(dx, dz)
                if d<.6 or abs(dx*h.vz-dz*h.vx)>.1*d:
                    continue
                for a in (WINKEL, -WINKEL):
                    c, s = math.cos(a), math.sin(a)
                    x, z = h.vx*c-h.vz*s, h.vx*s+h.vz*c
                    # Neben dem Wartenden und dahinter muss Platz sein, sonst träte er vor einer Tür nur gegen die Wand.
                    q = h.x+dx+(x-h.vx*c)/abs(s)*.8, h.z+dz+(z-h.vz*c)/abs(s)*.8
                    weit = 2*q[0]-h.x, 2*q[1]-h.z
                    if w.beschraenke(h, *q)==q and w.beschraenke(h, *weit)==weit:
                        return x, z
        return h.vx, h.vz

    def gelaufen(self, held, h, dx, dz, weit, dauer):
        """Nach dem Schritt: Kommt h voran? Sonst nach einer Weile durch die Wartenden hindurch."""
        l = math.hypot(h.vx, h.vz)
        steht = (dx*h.vx+dz*h.vz)/l<.25*weit*l and self.wartende(held, h.id)
        if not steht:
            self.stau.pop(h.id, None)
            return
        t = self.stau[h.id] = self.stau.get(h.id, 0)+dauer
        if t>=SCHLUPF:
            self.stau[h.id] = 0
            for j in steht:
                self.durch.add((h.id, j))

    def aufraeumen(self, held, radien, bewegte):
        for i in [i for i in self.stau if i not in bewegte]:
            del self.stau[i]
        for i, j in list(self.durch):
            if i in radien and j in radien:
                a, b = held[i], held[j]
                dx, dz = b.x-a.x, b.z-a.z
                r = radien[i]+radien[j]
                # Erst wieder fest, wenn beide auseinander sind und der Läufer nicht mehr hinein will.
                if r<=ENG and (dx*dx+dz*dz<r*r or i in bewegte and dx*a.vx+dz*a.vz>0):
                    continue
            self.durch.discard((i, j))
