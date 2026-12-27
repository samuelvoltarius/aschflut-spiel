"""Gruppensuche: Ein Gesuch aushängen, sich bewerben, aufnehmen. Ohne freien Text, nur mit festen Angaben.

Gesuche und Bewerbungen gehören zur Sitzung und stehen nicht in der Datenbank. Aufgenommen wird über `Gruppen`.
"""
from __future__ import annotations
import klassen
import muehle
from kern import pruefe, zahl

# Ziele mit Schwierigkeitsgraden. Ein weiteres Verlies oder ein Raid ist ein weiterer Eintrag.
ZIELE = {"Mühle":muehle.GRADE}
ZWECKE = (*ZIELE, "Jagd", "Bauen", "Handel", "Reisen", "Kennenlernen")
KLASSEN = tuple(klassen.KLASSEN)
# Zwecke, bei denen Tank, Heiler und Schaden zählen: so viele je Platz. In der Jagd ist beim Schaden nur die Gruppe die Grenze.
ROLLEN = klassen.PLATZNAME
SOLL = {**{z:klassen.PLATZSOLL for z in ZIELE}, "Jagd":(1, 1, 5)}
STUFEN = 20
DAUER = 1800.          # Startwerte
WARTEN = 120.          # So lange liegt eine Bewerbung
BEWERBUNGEN = 3        # gleichzeitig je Figur
EINGANG = 10           # je Gesuch
SEITE = 20             # höchstens; das Fenster fragt nach so vielen, wie es zeigen kann
PAUSE = 60.            # Nach einer Absage nicht gleich noch einmal beim selben Gesuch


class Gruppensuche:
    def __init__(self, w, gruppen, chat):
        self.w, self.g, self.chat = w, gruppen, chat
        self.gesuch = {}     # Leitung -> dict(zweck, grad, rollen, klassen, ab, bis, ende)
        self.bewerber = {}   # (Figur, Leitung) -> Ablauf
        self.absage = {}     # (Figur, Leitung) -> wieder ab
        self.naechste = 0
        w.gruppensuche = self
        w.module.append(self)
        w.aktionen.update({k:self.befehl for k in ("suche", "sucheAushang", "sucheEnde", "sucheBewerben", "sucheZurueck", "sucheAntwort")})

    def figuren(self): return {}
    def beitritt(self, h): pass
    def sichern(self): pass
    def stand(self, h): pass

    def abgang(self, h):
        self.schliessen(h.id, "Das Gesuch gibt es nicht mehr.")
        for k in [k for k in self.bewerber if k[0]==h.id]:
            self._weg(k)

    def tick(self, dt):
        t = self.w.heute
        if t<self.naechste:
            return
        self.naechste = t+1
        for i, g in list(self.gesuch.items()):
            if g["ende"]<=t or not self.gueltig(i):
                self.schliessen(i, "Das Gesuch gibt es nicht mehr.")
                self.lage(i)
            else:
                self.nachsehen(i)
        for k, ende in list(self.bewerber.items()):
            if k[0] in self.g.partner or k[0] in self.w.unsichtbar:
                self._weg(k)
            elif ende<=t:
                self._weg(k, "Auf deine Bewerbung kam keine Antwort.")
        self.absage = {k:v for k, v in self.absage.items() if v>t}

    # Zustand
    def gueltig(self, i):
        """Nur wer frei ist oder eine Gruppe mit Platz leitet, sucht noch."""
        mit = self.g.partner.get(i, (i,))
        return i in self.w.held and i not in self.w.unsichtbar and mit[0]==i and len(mit)<self.g.limit

    def besetzt(self, i):
        """Wie viele aus der Gruppe jeden Platz ausfüllen. Die Rolle folgt immer aus dem gewählten Weg."""
        n = [0, 0, 0]
        for j in self.g.partner.get(i, (i,)):
            n[klassen.platz(self.w.held[j])] += 1
        return n

    def platz(self, figur, i):
        """Rolle einer Figur für dieses Gesuch, -1, wo Rollen nicht zählen."""
        return klassen.platz(self.w.held[figur]) if self.gesuch[i]["zweck"] in SOLL else -1

    def offen(self, i):
        """Plätze, die noch gesucht werden."""
        g = self.gesuch[i]
        if g["zweck"] not in SOLL:
            return ()
        n = self.besetzt(i)
        return tuple(p for p in g["rollen"] if n[p]<SOLL[g["zweck"]][p])

    def nachsehen(self, i):
        """Nach jeder Änderung der Gruppe: Ist gefunden, was gesucht war?"""
        if self.gesuch[i]["zweck"] not in SOLL:
            return
        offen = self.offen(i)
        if not offen:
            self.schliessen(i, "Alle gesuchten Rollen sind jetzt besetzt.")
            self.lage(i)
            if i in self.w.held:
                self.w.sag(self.w.held[i], "meldung", text="Alle gesuchten Rollen sind besetzt. Dein Gesuch ist abgenommen.")
            return
        for k in list(self.bewerber):
            if k[1]==i and self.platz(*k) not in offen:
                self._weg(k, "Deine Rolle wird dort nicht mehr gesucht.")

    def _weg(self, k, warum=None):
        if self.bewerber.pop(k, None) is None:
            return
        for i in k:
            self.lage(i)
        if warum and k[0] in self.w.held:
            self.w.sag(self.w.held[k[0]], "meldung", text=warum)

    def schliessen(self, i, warum):
        self.gesuch.pop(i, None)
        for k in [k for k in self.bewerber if k[1]==i]:
            self._weg(k, warum)

    def kurz(self, i):
        h = self.w.held[i]
        return dict(id=i, name=h.name, rolle=h.rolle, stufe=h.stufe)

    def bild(self, i):
        g, mit = self.gesuch[i], self.g.partner.get(i, (i,))
        return dict(self.kurz(i), zweck=g["zweck"], grad=g["grad"], sucht=list(self.offen(i)), klassen=list(g["klassen"]), ab=g["ab"], bis=g["bis"], mitglieder=[self.w.held[j].rolle for j in mit],
                    frei=self.g.limit-len(mit), rest=round(max(0., g["ende"]-self.w.heute)))

    def lage(self, i):
        """Eigenes Gesuch mit Bewerbungen und die eigenen Bewerbungen. Geht bei jeder Änderung von selbst hinaus."""
        if i not in self.w.held:
            return
        t = self.w.heute
        self.w.sag(self.w.held[i], "sucheLage", meins=self.bild(i) if i in self.gesuch else None,
                   bewerbungen=[dict(self.kurz(k[0]), platz=self.platz(*k), rest=round(max(0., e-t))) for k, e in self.bewerber.items() if k[1]==i and i in self.gesuch],
                   beworben=[dict(id=k[1], name=self.w.held[k[1]].name, platz=self.platz(*k), rest=round(max(0., e-t))) for k, e in self.bewerber.items() if k[0]==i and k[1] in self.gesuch],
                   zwecke=list(ZWECKE), ziele=[dict(zweck=z, grade=list(g)) for z, g in ZIELE.items()],
                   mitrolle=list(SOLL), rollen=list(ROLLEN), offenerWeg=not self.w.held[i].weg and self.w.held[i].stufe>=klassen.AB_STUFE, platz=klassen.platz(self.w.held[i]), klassen=list(KLASSEN), stufen=STUFEN)

    def fremd(self, a, b):
        """Hat eine der beiden Personen die andere ausgeblendet?"""
        return b in self.chat.taub(a) or b in self.chat.versteckt(a)

    # Befehle aus dem Spiel
    def befehl(self, h, d):
        return {"suche":self.suchen, "sucheAushang":self.aushaengen, "sucheEnde":self.beenden, "sucheBewerben":self.bewerben,
                "sucheZurueck":self.zurueck, "sucheAntwort":self.antworten}[d["typ"]](h, d)

    def suchen(self, h, d):
        zweck, passend, ab = d.get("zweck", ""), d.get("passend", False), zahl(d.get("ab", 0), 0, 10000)
        pruefe(zweck=="" or type(zweck) is str and zweck in ZWECKE, "Diesen Zweck gibt es nicht.")
        pruefe(type(passend) is bool, "Unbekannte Auswahl.")
        rolle, grad, je = d.get("rolle", -1), d.get("grad", -1), zahl(d.get("je", SEITE), 1, SEITE)
        pruefe(type(rolle) is int and -1<=rolle<len(ROLLEN), "Diese Rolle gibt es nicht.")
        pruefe(type(grad) is int and -1<=grad<max(map(len, ZIELE.values())), "Diesen Grad gibt es nicht.")
        taub = self.chat.taub(h.id)
        liste = [i for i, g in self.gesuch.items() if i!=h.id and i not in taub and self.gueltig(i) and zweck in ("", g["zweck"])
                 and grad in (-1, g["grad"]) and (rolle<0 or rolle in self.offen(i)) and (g["zweck"] not in SOLL or self.offen(i)) and (not passend or self.passt(h, i))]
        weg = self.chat.versteckt(h.id)
        liste = sorted((i for i in liste if i not in weg), key=lambda i:-self.gesuch[i]["ende"])
        self.w.sag(h, "suche", gesamt=len(liste), ab=ab, gesuche=[dict(self.bild(i), passt=self.passt(h, i), als=self.platz(h.id, i)) for i in liste[ab:ab+je]])
        self.lage(h.id)
        return "Gesuche übermittelt."

    def meine(self, h, d):
        """Das Fenster schickt die Rolle mit, die es gezeigt hat. Gelten kann nur die des gewählten Weges."""
        pruefe(type(d.get("rolle")) is int and d["rolle"]==klassen.platz(h), "Es zählt die Rolle deines Weges. Einen anderen Weg wählst du bei deinem Ausbilder.")

    def passt(self, h, i):
        g = self.gesuch[i]
        return h.rolle in g["klassen"] and g["ab"]<=h.stufe<=g["bis"] and (g["zweck"] not in SOLL or klassen.platz(h) in self.offen(i))

    def aushaengen(self, h, d):
        zweck, wer = d.get("zweck"), d.get("klassen")
        pruefe(type(zweck) is str and zweck in ZWECKE, "Bitte wählen, wofür du eine Gruppe suchst.")
        pruefe(type(wer) is list and 0<len(wer)<=len(KLASSEN) and all(type(k) is str and k in KLASSEN for k in wer), "Bitte mindestens eine Klasse wählen.")
        ab, bis = zahl(d.get("ab"), 1, STUFEN), zahl(d.get("bis"), 1, STUFEN)
        pruefe(ab<=bis, "Die kleinste Stufe liegt über der größten.")
        mit = self.g.partner.get(h.id, (h.id,))
        pruefe(mit[0]==h.id, "Nur die Gruppenleitung kann suchen.")
        pruefe(len(mit)<self.g.limit, "Die Gruppe ist voll.")
        kreis = set(self.chat.kreis(h.id))
        pruefe(not any(i!=h.id and i in kreis for i in self.gesuch), "Von dir hängt schon ein Gesuch.")
        grad, rollen = -1, ()
        if zweck in ZIELE:
            grad = d.get("grad")
            pruefe(type(grad) is int and 0<=grad<len(ZIELE[zweck]), "Bitte einen Grad wählen.")
        if zweck in SOLL:
            self.meine(h, d)
            rollen = d.get("rollen")
            pruefe(type(rollen) is list and 0<len(rollen)<=len(ROLLEN) and all(type(p) is int and 0<=p<len(ROLLEN) for p in rollen), "Bitte wählen, welche Rollen du suchst.")
        neu = dict(zweck=zweck, grad=grad, rollen=tuple(p for p in range(len(ROLLEN)) if p in rollen),
                   klassen=tuple(k for k in KLASSEN if k in wer), ab=ab, bis=bis, ende=self.w.heute+DAUER)
        alt = self.gesuch.get(h.id)
        self.gesuch[h.id] = neu
        if zweck in SOLL and not self.offen(h.id):
            self.gesuch.pop(h.id)
            if alt: self.gesuch[h.id] = alt
            pruefe(False, "Diese Rollen sind in deiner Gruppe schon besetzt.")
        for k in list(self.bewerber):
            if k[1]==h.id and (alt is None or alt["zweck"]!=zweck or alt["grad"]!=grad or zweck in SOLL and self.platz(*k) not in self.offen(h.id)):
                self._weg(k, f"{h.name} sucht jetzt etwas anderes.")
        self.lage(h.id)
        return "Dein Gesuch hängt für 30 Minuten aus."

    def beenden(self, h, d):
        pruefe(h.id in self.gesuch, "Von dir hängt kein Gesuch.")
        self.schliessen(h.id, "Das Gesuch gibt es nicht mehr.")
        self.lage(h.id)
        return "Gesuch abgenommen."

    def bewerben(self, h, d):
        i, t = zahl(d.get("gesuch")), self.w.heute
        g = self.gesuch.get(i)
        # Ausgeblendet klingt wie verschwunden.
        pruefe(g and i!=h.id and g["ende"]>t and self.gueltig(i) and not self.fremd(h.id, i), "Dieses Gesuch gibt es nicht mehr.")
        pruefe(h.id not in self.g.partner, "Du bist schon in einer Gruppe.")
        if g["zweck"] in SOLL:
            self.meine(h, d)
        pruefe(self.passt(h, i), "Gesucht werden andere Klassen, Rollen oder Stufen.")
        pruefe((h.id, i) not in self.bewerber, "Deine Bewerbung ist schon unterwegs.")
        pruefe(self.absage.get((h.id, i), 0)<=t, "Dort hast du dich gerade erst beworben. Bitte etwas warten.")
        pruefe(sum(k[0]==h.id for k in self.bewerber)<BEWERBUNGEN, f"Höchstens {BEWERBUNGEN} Bewerbungen zugleich.")
        pruefe(sum(k[1]==i for k in self.bewerber)<EINGANG, "Dort liegen gerade sehr viele Bewerbungen.")
        self.bewerber[h.id, i] = t+WARTEN
        self.absage[h.id, i] = t+PAUSE
        # Wer sich bewirbt, will angesprochen werden. Beide dürfen eine Weile flüstern.
        self.chat.kennenlernen(h.id, i)
        self.lage(i); self.lage(h.id)
        return f"Bewerbung an {self.w.held[i].name} verschickt."

    def zurueck(self, h, d):
        k = (h.id, zahl(d.get("gesuch")))
        pruefe(k in self.bewerber, "Diese Bewerbung gibt es nicht mehr.")
        self._weg(k)
        return "Bewerbung zurückgezogen."

    def antworten(self, h, d):
        k, ja = (zahl(d.get("figur")), h.id), d.get("ja")
        pruefe(type(ja) is bool, "Aufnehmen oder absagen wählen.")
        pruefe(self.bewerber.get(k, 0)>self.w.heute and h.id in self.gesuch and k[0] in self.w.held and k[0] not in self.w.unsichtbar, "Diese Bewerbung gibt es nicht mehr.")
        q = self.w.held[k[0]]
        if not ja:
            self.absage[k] = self.w.heute+PAUSE
            self._weg(k, f"{h.name} hat sich anders entschieden.")
            return "Abgesagt."
        pruefe(not self.fremd(*k), "Gerade nicht verfügbar.")
        rolle = self.platz(*k)
        pruefe(rolle<0 or rolle in self.offen(h.id), "Diese Rolle ist schon besetzt.")
        self.g.aufnehmen(h, q)
        self._weg(k)
        for andere in [x for x in self.bewerber if x[0]==q.id]:
            self._weg(andere)
        self.schliessen(q.id, "Das Gesuch gibt es nicht mehr.")
        self.w.sag(q, "meldung", text=f"{h.name} hat dich in die Gruppe aufgenommen.")
        if not self.gueltig(h.id):
            self.schliessen(h.id, "Die Gruppe ist jetzt voll.")
        else:
            self.nachsehen(h.id)
        self.lage(h.id); self.lage(q.id)
        return f"{q.name} ist jetzt in der Gruppe."
