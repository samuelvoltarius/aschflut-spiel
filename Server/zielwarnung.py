"""Warnt eine Figur, dass ein Gegner gleich auf sie wechselt oder gerade gewechselt hat. Liest die Bedrohung nur, die Zielwahl bleibt in wege.ziele.

Nachricht `zielwarnung` {quelle, stufe}, nur an die betroffene Figur und nur bei Änderung:
1 mit `frueh` er achtet auf sie, 1 er wechselt gleich, 2 sie ist sein Ziel, nachdem es vorher jemand anderes war, 0 vorbei.
Gemessen wird wie im Spiel (Menues/Zielwarnung.cs, Zielnaehe.cs): die eigene Bedrohung im Verhältnis zu der des Angegriffenen.
Tanks bekommen nichts, sie sollen das Ziel sein. Auch nicht, wer sein Tier vorschickt, solange der Gegner das Tier angreift.
"""
import klassen
from klassen import TANK

FRUEH, GLEICH, ZIEL = 1, 2, 3          # Innere Stufen. Gesendet wird FRUEH als 1 mit `frueh`, GLEICH als 1, ZIEL als 2.
AB, BIS = .8, .75                      # Frühe Stufe: ab hier, darunter ist es vorbei
STARK, SCHWACH = .95, .9               # „Gleich“: ab hier, darunter wieder die frühe Stufe
RUHE = 2.                              # Hält ein Ruf den Gegner noch länger, kann es knapp sein, aber nicht gleich so weit.


class Zielwarnung:
    def __init__(self, wege):
        self.wege, self.w = wege, wege.w
        self.offen = {}      # Gegner -> {Figur: Stufe}, ohne Nullen

    def pruefen(self, v, vorher, f, ziele):
        """Nach der Zielwahl: `f` ist das Ziel, `vorher` die Nummer des alten, `ziele` die Reihenfolge aus wege.ziele."""
        war, neu, b = self.offen.get(v.id, {}), {}, self.wege.bann.get(v.id)
        # Ohne Klassenweg entscheidet die Entfernung, da gibt es nichts anzukündigen.
        if b is not None and any(h.weg for h in ziele):
            if (vorher and vorher!=f.id or war.get(f.id)==ZIEL) and self.trifft(f, v):
                neu[f.id] = ZIEL
            h = self.naechster(b, f, ziele)
            if h is not None:
                teil, bisher = b.hass.get(h.id, 0.)/max(1e-9, b.hass.get(f.id, 0.)), war.get(h.id, 0)
                ruf = b.zwang_bis-self.w.heute>RUHE
                stufe = (GLEICH if teil>=(SCHWACH if bisher==GLEICH else STARK) and not ruf
                         else FRUEH if teil>=(BIS if bisher in (FRUEH, GLEICH) else AB) else 0)
                if stufe and self.trifft(h, v):
                    neu[h.id] = stufe
        if neu!=war:
            self.setzen(v.id, war, neu)

    def naechster(self, b, f, ziele):
        if b.zwang_bis>self.w.heute:           # Bis dahin steht die Liste nach Entfernung.
            return max((h for h in ziele if h is not f), key=lambda h:b.hass.get(h.id, 0.), default=None)
        return next((h for h in ziele if h is not f), None)

    def trifft(self, h, v):
        return klassen.rolle(h)!=TANK and not self.wege.tiere.vertreter(h, v)

    def setzen(self, quelle, war, neu):
        for i in {**war, **neu}:
            h, stufe = self.w.held.get(i), neu.get(i, 0)
            if h is not None and stufe!=war.get(i, 0):
                self.w.sag(h, "zielwarnung", quelle=quelle, stufe=max(0, stufe-1) or int(stufe==FRUEH), **({"frueh":True} if stufe==FRUEH else {}))
        if neu: self.offen[quelle] = neu
        else: self.offen.pop(quelle, None)

    def tick(self):
        """Der Gegner ist tot oder kehrt heim, oder die Figur ist nicht mehr bei ihm."""
        for i, war in list(self.offen.items()):
            heim = self.w.kampf.weg.get(i, (0., 0.))[1]
            neu = {j:s for j, s in war.items() if i in self.wege.bann and not heim and (h := self.w.held.get(j)) and h.hp>0 and i in self.wege.feld(h).menge}
            if neu!=war:
                self.setzen(i, war, neu)

    def abgang(self, figur):
        for i in [i for i, war in self.offen.items() if war.pop(figur, None) and not war]:
            del self.offen[i]
