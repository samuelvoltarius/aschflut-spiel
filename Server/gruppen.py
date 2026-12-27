"""Temporäre Jagdgruppen. Einladungen gehören nur zur aktuellen Sitzung."""
from __future__ import annotations
import klassen
from kern import pruefe, zahl, abstand


class Gruppen:
    reichweite = 15.
    limit = 5

    def __init__(self, w):
        self.w = w
        self.partner = {}  # mehrere Verweise auf genau einen unveränderlichen Trupp
        self.post = {}     # Empfänger -> (Nummer, Absender, Ablauf)
        self.warte = {}
        self.regel = {}    # Mitglied -> vereinbarte Verteilung von Einzelstücken (beute.REGELN)
        self.id = 0
        self.naechste = 0.
        self.zaehler = -1
        w.gruppen = self
        w.module.append(self)
        w.aktionen.update({k: self.tun for k in (
            "gruppeEinladen", "gruppeAnnehmen", "gruppeAblehnen", "gruppeVerlassen")})

    def beitritt(self, h): pass
    def sichern(self): pass
    def figuren(self): return {}

    def zusammen(self, a, b):
        return b.id in self.partner.get(a.id, ())

    def stand(self, h):
        mit = self.partner.get(h.id, ())
        trupp = [self.w.held[i] for i in mit]
        nr, von, ende = self.post.get(h.id, (0, 0, 0.))
        brief = self.w.held.get(von)
        self.w.sag(h, "gruppe", online=len(self.w.held),
                   leiter=mit[0] if mit else 0, beute=self.regel.get(h.id, "persoenlich"),
                   mitglieder=[dict(id=q.id, name=q.name, rolle=q.rolle, hp=q.hp, maxhp=100, weg=q.weg, aufgabe=klassen.rolle(q),
                                    x=round(q.x, 2), z=round(q.z, 2)) for q in trupp],
                   einladung=nr, von=von, vonName=brief.name if brief else "",
                   rest=round(max(0., ende-self.w.heute), 2))

    def rueckruf(self, i):
        for ziel, (_, von, _) in list(self.post.items()):
            if i == von:
                del self.post[ziel]
                self.stand(self.w.held[ziel])

    def trennen(self, h, weg):
        alt = self.partner.pop(h.id, ())
        rest = tuple(i for i in alt if i != h.id)
        self.regel.pop(h.id, None)
        self.post.pop(h.id, None)
        self.rueckruf(h.id)
        for i in rest:
            if len(rest) >= 2:
                self.partner[i] = rest
            else:
                self.partner.pop(i, None)
                self.regel.pop(i, None)
            self.stand(self.w.held[i])
        if not weg:
            self.stand(h)

    def abgang(self, h):
        self.trennen(h, True)
        self.warte.pop(h.id, None)

    def tun(self, h, d):
        art = d["typ"]
        jetzt = self.w.heute
        if art == "gruppeVerlassen":
            pruefe(h.id in self.partner, "Du bist in keiner Gruppe.")
            self.trennen(h, False)
            return "Gruppe verlassen."
        if art == "gruppeEinladen":
            b = self.w.nah(h, d.get("ziel"), self.reichweite)
            mit = self.partner.get(h.id, (h.id,))
            pruefe(mit[0] == h.id, "Nur die Gruppenleitung kann einladen.")
            pruefe(len(mit) < self.limit, "Die Gruppe ist voll.")
            pruefe(not h.duel and not b.duel and h.hp > 0 and b.hp > 0, "Gerade nicht verfügbar.")
            pruefe(b.id not in self.partner and b.id not in self.post, "Bereits eingeladen oder in einer Gruppe.")
            pruefe(self.warte.get(h.id, 0.) <= jetzt, "Bitte kurz warten.")
            chat = getattr(self.w, "chat", None)
            pruefe(not chat or b.id not in chat.taub(h.id), "Gerade nicht verfügbar.")
            self.id += 1
            self.post[b.id] = (self.id, h.id, jetzt+30.)
            self.warte[h.id] = jetzt+1.
            self.stand(b)
            return "Einladung an "+b.name+" verschickt."
        nr = zahl(d.get("einladung"))
        post = self.post.get(h.id)
        pruefe(post and post[0] == nr and jetzt < post[2], "Einladung ungültig oder abgelaufen.")
        leiter = self.w.held[post[1]]
        if art == "gruppeAblehnen":
            del self.post[h.id]
            self.stand(h)
            self.w.sag(leiter, "meldung", text=h.name+" hat die Einladung abgelehnt.")
            return "Einladung abgelehnt."
        pruefe(abstand(leiter,h) <= self.reichweite, "Die Gruppenleitung ist zu weit weg.")
        self.aufnehmen(leiter, h)
        return "Gruppe beigetreten."

    def aufnehmen(self, leiter, h):
        """Nach der Zusage beider Seiten, über die Einladung oder die Gruppensuche."""
        mit = self.partner.get(leiter.id, (leiter.id,))
        pruefe(h.id not in self.partner and mit[0] == leiter.id, "Gruppe hat sich geändert.")
        pruefe(len(mit) < self.limit, "Die Gruppe ist voll.")
        pruefe(h.hp > 0 and leiter.hp > 0 and not h.duel and not leiter.duel, "Gerade nicht verfügbar.")
        neu = mit+(h.id,)
        self.post.pop(h.id, None)
        self.post.pop(leiter.id, None)
        self.rueckruf(h.id)
        if len(neu) == self.limit:
            self.rueckruf(leiter.id)
        for i in neu:
            self.partner[i] = neu
            self.regel[i] = self.regel.get(leiter.id, "persoenlich")
            self.stand(self.w.held[i])

    def tick(self, dt):
        if self.w.heute < self.naechste:
            return
        self.naechste = self.w.heute+.5
        aenderung = len(self.w.held) != self.zaehler
        self.zaehler = len(self.w.held)
        ziele = set(self.w.held) if aenderung else set(self.partner).union(self.post)
        for i, ein in list(self.post.items()):
            if self.w.heute >= ein[2]:
                del self.post[i]
        for i in ziele:
            self.stand(self.w.held[i])
