"""Freundesliste: Anfrage, Zusage, Anwesenheit. Freundschaft gilt zwischen Figuren, beide müssen zustimmen.

Wer ablehnt oder jemanden ausblendet, wird nicht verraten: Für den Fragenden bleibt die Anfrage einfach offen, bis sie abläuft.
"""
from __future__ import annotations
from kern import pruefe, zahl
import besitz

HOECHSTENS = 100       # Startwerte
OFFENE = 30            # Eigene Anfragen, die noch auf eine Antwort warten
EINGANG = 50           # So viele fremde Anfragen zeigt die Liste
FRIST = 30*86400
PAUSE = 86400          # Nach dem Zurückziehen
VORRAT, NACHSCHUB = 10., 1/360   # Anfragen auf einmal, danach je Sekunde

SCHEMA = """
CREATE TABLE IF NOT EXISTS freund (
    held INTEGER NOT NULL REFERENCES akteur(id), mit INTEGER NOT NULL REFERENCES akteur(id), seit INTEGER NOT NULL, PRIMARY KEY(held,mit));
CREATE TABLE IF NOT EXISTS freundanfrage (
    von INTEGER NOT NULL REFERENCES akteur(id), an INTEGER NOT NULL REFERENCES akteur(id), bis INTEGER NOT NULL,
    stand TEXT NOT NULL CHECK(stand IN ('offen','abgelehnt','zurueck')), PRIMARY KEY(von,an));
CREATE INDEX IF NOT EXISTS freundanfragean ON freundanfrage(an);
"""
besitz.TABELLEN += ["freund", "freundanfrage"]
DA = "NOT IN (SELECT held FROM entfernt)"


class Freunde:
    def __init__(self, w, post, chat):
        self.w, self.post, self.chat = w, post, chat
        self.db = w.buch.db
        besitz.anlegen(self.db, SCHEMA)
        self.kennt = set()
        self.sichtbar = set()
        self.vorrat = {}     # Konto oder Figur -> (Rest, Zeitpunkt)
        self.naechste = self.putzen = 0
        w.freunde = self
        w.module.append(self)
        w.aktionen.update({k:self.befehl for k in ("freunde", "freundAnfragen", "freundAntwort", "freundZurueck", "freundEnde")})

    def figuren(self): return {}
    def beitritt(self, h): pass
    def sichern(self): pass
    def abgang(self, h): self.kennt.discard(h.id)

    def stand(self, h):
        if h.id not in self.kennt:
            self.liste(h)

    def tick(self, dt):
        t = self.w.heute
        if t<self.naechste:
            return
        self.naechste = t+2
        jetzt = {i for i in self.w.held if i not in self.w.unsichtbar}
        for i in jetzt^self.sichtbar:
            taub = None
            for f in self.von(i):
                if f in self.kennt and f in self.w.held:
                    taub = self.chat.versteckt(i) if taub is None else taub
                    if f not in taub:
                        self.w.sag(self.w.held[f], "freund", id=i, name=self.chat.name(i), da=i in jetzt)
        self.sichtbar = jetzt
        if t>=self.putzen:
            self.putzen = t+3600
            self.vorrat = {k:v for k, v in self.vorrat.items() if v[1]>t-3600}
            with self.db:
                self.db.execute("DELETE FROM freundanfrage WHERE bis<=?", (self.post.jetzt(),))

    # Auskunft
    def von(self, held):
        return [r[0] for r in self.db.execute(f"SELECT mit FROM freund WHERE held=? AND mit {DA} ORDER BY mit", (held,))]

    def sind(self, a, b):
        return bool(self.db.execute("SELECT 1 FROM freund WHERE held=? AND mit=?", (a, b)).fetchone())

    def kurz(self, i):
        h = self.w.held.get(i) or self.w.buch._konto(i)
        return dict(id=i, name=h.name, rolle=h.rolle, stufe=h.stufe)

    def liste(self, h):
        self.kennt.add(h.id)
        t, taub = self.post.jetzt(), self.chat.taub(h.id)
        weg = self.chat.versteckt(h.id)
        an = [r[0] for r in self.db.execute(f"SELECT von FROM freundanfrage WHERE an=? AND stand='offen' AND bis>? AND von {DA} ORDER BY bis DESC", (h.id, t))]
        aus = [r[0] for r in self.db.execute(f"SELECT an FROM freundanfrage WHERE von=? AND stand!='zurueck' AND bis>? AND an {DA} ORDER BY an", (h.id, t))]
        self.w.sag(h, "freunde", hoechstens=HOECHSTENS,
                   freunde=[dict(self.kurz(i), da=i in self.w.held and i not in self.w.unsichtbar and i not in taub) for i in self.von(h.id)],
                   anfragen=[self.kurz(i) for i in [i for i in an if i not in weg][:EINGANG]], gefragt=[dict(id=i, name=self.chat.name(i)) for i in aus])

    # Befehle aus dem Spiel
    def befehl(self, h, d):
        typ = d["typ"]
        if typ=="freunde":
            self.liste(h)
            return "Freundesliste übermittelt."
        if typ=="freundAnfragen":
            self.bremse(h)
        tat = {"freundAnfragen":self.anfragen, "freundAntwort":self.antworten, "freundZurueck":self.zurueck, "freundEnde":self.beenden}[typ]
        return self.chat._buchen(h, d, lambda b:tat(b, h, d))

    def bremse(self, h):
        t, k = self.w.heute, self.chat.t.konto_von(h.id) or h.id
        rest, wann = self.vorrat.get(k, (VORRAT, t))
        rest = min(VORRAT, rest+(t-wann)*NACHSCHUB)
        self.vorrat[k] = (max(0., rest-1), t)
        pruefe(rest>=1, "Das waren viele Anfragen. Bitte später weitermachen.")

    def zeigen(self, b, *wem):
        def fertig():
            for i in wem:
                if i in self.kennt and i in self.w.held:
                    self.liste(self.w.held[i])
        b.erledigt.append(fertig)

    def verbinden(self, b, a, c):
        for i in (a, c):
            pruefe(len(self.von(i))<HOECHSTENS, "Eine der beiden Freundeslisten ist voll.")
        t = self.post.jetzt()
        b.db.execute("DELETE FROM freundanfrage WHERE von=? AND an=? OR von=? AND an=?", (a, c, c, a))
        b.db.executemany("INSERT OR IGNORE INTO freund VALUES(?,?,?)", ((a, c, t), (c, a, t)))
        self.zeigen(b, a, c)
        return f"{self.chat.name(c)} steht jetzt auf deiner Freundesliste."

    def anfragen(self, b, h, d):
        an, t = self.post.empfaenger(d.get("name")), self.post.jetzt()
        pruefe(an not in self.chat.kreis(h.id), "Eigene Figuren brauchen keine Anfrage.")
        pruefe(not self.sind(h.id, an), "Ihr seid schon befreundet.")
        # Hat die andere Seite schon gefragt, ist das die Zusage.
        if b.db.execute("SELECT 1 FROM freundanfrage WHERE von=? AND an=? AND stand!='zurueck' AND bis>?", (an, h.id, t)).fetchone():
            return self.verbinden(b, h.id, an)
        r = b.db.execute("SELECT stand FROM freundanfrage WHERE von=? AND an=? AND bis>?", (h.id, an, t)).fetchone()
        pruefe(not r or r[0]!="zurueck", "Du hast deine Anfrage zurückgezogen. Die nächste geht nach einem Tag.")
        pruefe(not r, "Deine Anfrage ist schon unterwegs.")
        pruefe(b.db.execute("SELECT count(*) FROM freundanfrage WHERE von=? AND stand!='zurueck' AND bis>?", (h.id, t)).fetchone()[0]<OFFENE,
               "Zu viele offene Anfragen. Zieh zuerst eine zurück.")
        b.db.execute("INSERT OR REPLACE INTO freundanfrage VALUES(?,?,?,'offen')", (h.id, an, t+FRIST))
        self.zeigen(b, h.id, *(() if h.id in self.chat.versteckt(an) else (an,)))
        return f"Anfrage an {self.chat.name(an)} verschickt."

    def antworten(self, b, h, d):
        von, ja = zahl(d.get("figur")), d.get("ja")
        pruefe(type(ja) is bool, "Annehmen oder ablehnen wählen.")
        pruefe(b.db.execute(f"SELECT 1 FROM freundanfrage WHERE von=? AND an=? AND stand='offen' AND bis>? AND von {DA}", (von, h.id, self.post.jetzt())).fetchone(),
               "Diese Anfrage gibt es nicht mehr.")
        if ja:
            return self.verbinden(b, h.id, von)
        b.db.execute("UPDATE freundanfrage SET stand='abgelehnt' WHERE von=? AND an=?", (von, h.id))
        self.zeigen(b, h.id)
        return "Abgelehnt. Die andere Seite erfährt es nicht."

    def zurueck(self, b, h, d):
        an = zahl(d.get("figur"))
        n = b.db.execute("UPDATE freundanfrage SET stand='zurueck',bis=? WHERE von=? AND an=? AND stand!='zurueck' AND bis>?",
                         (self.post.jetzt()+PAUSE, h.id, an, self.post.jetzt())).rowcount
        pruefe(n, "Diese Anfrage gibt es nicht mehr.")
        self.zeigen(b, h.id, an)
        return "Anfrage zurückgezogen."

    def beenden(self, b, h, d):
        mit = zahl(d.get("figur"))
        pruefe(b.db.execute("DELETE FROM freund WHERE held=? AND mit=? OR held=? AND mit=?", (h.id, mit, mit, h.id)).rowcount, "Ihr seid nicht befreundet.")
        self.zeigen(b, h.id, mit)
        return "Von der Freundesliste genommen."

    def vergessen(self, b, ids):
        for i in ids:
            b.db.execute("DELETE FROM freund WHERE held=? OR mit=?", (i, i))
            b.db.execute("DELETE FROM freundanfrage WHERE von=? OR an=?", (i, i))
