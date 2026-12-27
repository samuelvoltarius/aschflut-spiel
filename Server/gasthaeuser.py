"""Rückkehr nach einer Niederlage in der offenen Welt (O41, Regel aus den Vorgaben, wie Spiel/Rueckkehr.cs).

Es zählt das nächste schon besuchte Gasthaus. Die Zuflucht kennt jede Figur von Anfang an, dort bleibt es beim Altar.
Ein Gasthaus zählt nur, solange es steht, eine Wirtin dort wohnt, der Weg vom Dorfplatz zur Tür frei ist und davor jemand Platz hat.
Sonst gilt der Altar. Es kostet nichts, und außer der üblichen Abnutzung geht nichts verloren.
Verliese haben eigene Eingänge (muehle.py). Eingehängt in Landrecht (orte.py).
"""
from __future__ import annotations
import math

from kern import START

BEKANNT = 4.     # So nah an der Tür lernt man ein Gasthaus kennen, wie im Einzelspiel.
VORPLATZ = 6     # So weit um die Tür sucht der Dienst einen freien Platz.


class Gasthausregel:
    """Teil von Landrecht."""

    def gasthaus(self, o):
        """Bauplatz und Name der Wirtin, wenn man in diesem Ort aufwachen kann, sonst None."""
        for b in o.bauten:
            if b["bau"]=="gasthaus":
                p = o.platz(b["platz"])
                stellen = {n for n, j in o.stellen() if j=="Wirtin" and n//10==b["platz"]}
                wer = next((q["name"] for q in o.bewohner if q["job"] in stellen), None)
                if wer and o.offen(self.land, p):
                    return p, wer
        return None

    def gasthaus_merken(self, h):
        for o in self.orte.values():
            if o.id in h.gasthaeuser or h.hp<=0 or h.id in self.w.unsichtbar or math.dist((h.x, h.z), (o.x, o.z))>o.weite+BEKANNT:
                continue
            g = self.gasthaus(o)
            if g and math.dist((h.x, h.z), g[0]["tuer"])<BEKANNT:
                h.gasthaeuser.append(o.id)
                self.w.sag(h, "meldung", text=f"Das Gasthaus von {o.name} kennst du jetzt. Fällst du, erwachst du hier.")

    def erwachen(self, h):
        """Stellt eine gefallene Figur an ihren Rückkehrort und gibt die Meldung dazu zurück."""
        ort = h.x, h.z
        nah = sorted((math.dist(ort, g[0]["tuer"]), i, g) for i in h.gasthaeuser if i in self.orte and (g := self.gasthaus(self.orte[i])))
        ziel, text = START, "Zurück am Altar."
        for weit, i, (p, wer) in nah:
            if weit>=math.dist(ort, START):
                break
            platz = self.land.umkreis(p["tuer"], self.breit(h), self._rueckweg_frei(h), VORPLATZ)
            if platz:
                ziel, text = platz, f"{wer}: Du bist im Gasthaus von {self.orte[i].name}. Es kostet nichts."
                break
        h.x, h.z = ziel
        h.bis, h.zugang, h.rueckweg, h.unterkunft = 0, [], [], []
        return text
