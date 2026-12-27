"""Tickets: ein Vorgang für Spiel und Website. Text, Ort und Bild liegen nur hier.

Spieler sehen ihre eigenen Tickets, das Team sieht zusätzlich interne Notizen.
"""
from __future__ import annotations
import base64
import binascii
from kern import pruefe, zahl
import besitz
from besitz import Buchung
from post import schrift

ARTEN = ("Feststecken", "Fehler", "Gegenstand verloren", "Spieler melden", "Konto", "Sonstiges")
STAND = ("neu", "in Arbeit", "erledigt")
BILD_MAX = 180_000
TEIL_MAX = 1600        # Base64-Zeichen je Rahmen vom Spielclient
LESETEIL = 24_000
BILDFRIST = 90*86400   # Startwert: So lange nach dem Erledigen bleibt ein Bild.

SCHEMA = """
CREATE TABLE IF NOT EXISTS ticket (
    id INTEGER PRIMARY KEY AUTOINCREMENT, konto TEXT, held INTEGER REFERENCES akteur(id), art TEXT NOT NULL, bezug TEXT NOT NULL,
    ort TEXT NOT NULL, x REAL, z REAL, version TEXT NOT NULL, stand TEXT NOT NULL DEFAULT 'neu' CHECK(stand IN ('neu','in Arbeit','erledigt')),
    zeit INTEGER NOT NULL, geaendert INTEGER NOT NULL, gelesen INTEGER NOT NULL DEFAULT 0, CHECK(konto IS NOT NULL OR held IS NOT NULL OR ort=''));
CREATE INDEX IF NOT EXISTS ticketkonto ON ticket(konto);
CREATE INDEX IF NOT EXISTS ticketheld ON ticket(held);
CREATE TABLE IF NOT EXISTS ticketzeile (
    id INTEGER PRIMARY KEY AUTOINCREMENT, ticket INTEGER NOT NULL REFERENCES ticket(id), team INTEGER NOT NULL, intern INTEGER NOT NULL DEFAULT 0,
    wer TEXT NOT NULL, inhalt TEXT NOT NULL, zeit INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS ticketverlauf ON ticketzeile(ticket);
CREATE TABLE IF NOT EXISTS ticketbild (ticket INTEGER PRIMARY KEY REFERENCES ticket(id), daten BLOB NOT NULL);
"""
besitz.TABELLEN += ["ticket", "ticketzeile"]


def saeubern(b):
    """Nur ein vollständiges JPEG, ohne Aufnahmeort, Vorschaubild, Kommentar oder angehängte Daten."""
    falsch = "Das Bild ist kein lesbares JPEG."
    pruefe(b[:2]==b"\xff\xd8" and len(b)<=BILD_MAX, falsch if len(b)<=BILD_MAX else "Das Bild ist zu groß.")
    ende = b.rfind(b"\xff\xd9")
    aus, i, gemessen = [b"\xff\xd8"], 2, False
    while True:
        pruefe(i+4<=len(b) and b[i]==0xff, falsch)
        m, n = b[i+1], int.from_bytes(b[i+2:i+4])
        pruefe(0xc0<=m<=0xfe and not 0xd0<=m<=0xd9 and n>=2 and i+2+n<=len(b), falsch)
        if m in (0xc0, 0xc1, 0xc2):
            hoehe, breite = int.from_bytes(b[i+5:i+7]), int.from_bytes(b[i+7:i+9])
            pruefe(0<hoehe<=4096 and 0<breite<=4096, "Das Bild ist zu groß.")
            gemessen = True
        if m==0xda:
            pruefe(gemessen and ende>i, falsch)
            return b"".join(aus)+b[i:ende+2]
        if not (0xe0<=m<=0xef and m!=0xee or m==0xfe):  # 0xEE beschreibt nur den Farbraum.
            aus.append(b[i:i+2+n])
        i += 2+n


class Tickets:
    def __init__(self, w, post, verwaltung):
        self.w, self.post, self.v = w, post, verwaltung
        self.db = w.buch.db
        besitz.anlegen(self.db, SCHEMA)
        self.teile = {}
        self.naechste = 0
        w.tickets = self
        w.module.append(self)
        w.aktionen.update({k:self.befehl for k in ("tickets", "ticket", "ticketNeu", "ticketAntwort", "ticketBild", "ticketBildLesen")})

    def figuren(self): return {}
    def sichern(self): pass
    def beitritt(self, h): pass
    def stand(self, h): pass
    def abgang(self, h): self.teile.pop(h.id, None)

    def tick(self, dt):
        if self.w.heute>=self.naechste:
            self.naechste = self.w.heute+3600
            with self.db:
                self.db.execute("DELETE FROM ticketbild WHERE ticket IN (SELECT id FROM ticket WHERE stand='erledigt' AND geaendert<?)",
                                (self.post.jetzt()-BILDFRIST,))

    # Wer gehört dazu?
    def konto_von(self, held):
        r = self.db.execute("SELECT konto FROM zuordnung WHERE held=?", (held,)).fetchone()
        return r and r[0]

    def _wo(self, konto, held):
        """Bedingung für die eigenen Tickets: über das Konto oder über eine eigene Figur."""
        if konto is None and held is not None:
            konto = self.konto_von(held)
        if konto is None:
            return "held=? AND konto IS NULL", (held,)
        return "(konto=? OR konto IS NULL AND held IN (SELECT held FROM zuordnung WHERE konto=?))", (konto, konto)

    def mein(self, i, konto=None, held=None):
        wo, werte = self._wo(konto, held)
        r = self.db.execute(f"SELECT * FROM ticket WHERE id=? AND {wo}", (zahl(i), *werte)).fetchone()
        pruefe(r, "Dieses Ticket gibt es nicht.")
        return r

    def irgendeines(self, i):
        r = self.db.execute("SELECT * FROM ticket WHERE id=?", (zahl(i),)).fetchone()
        pruefe(r, "Dieses Ticket gibt es nicht.")
        return r

    def fremd(self, t, wer):
        pruefe(t["konto"]!=wer and (t["held"] is None or self.konto_von(t["held"])!=wer), "Eigene Tickets bearbeitet jemand anderes.")
        pruefe(not self.betrifft(t, wer), "Dieses Ticket gibt es nicht.")

    def betrifft(self, t, konto):
        c = getattr(self.w, "chat", None)
        return bool(c and c.betrifft(t["id"], konto))

    def fuers_team(self, i, konto):
        """Wer im Chat gemeldet wurde, erfährt auch als Mitglied des Teams nicht, von wem."""
        t = self.irgendeines(i)
        pruefe(not self.betrifft(t, konto), "Dieses Ticket gibt es nicht.")
        return t

    # Ansichten
    def bild(self, t, team=False):
        neu = self.db.execute("SELECT 1 FROM ticketzeile WHERE ticket=? AND team=1 AND intern=0 AND id>?", (t["id"], t["gelesen"])).fetchone()
        name = ""
        if t["held"] is not None:
            name = (self.w.held.get(t["held"]) or self.w.buch._konto(t["held"])).name
        return dict(id=t["id"], art=t["art"], bezug=t["bezug"], stand=t["stand"], zeit=t["zeit"], geaendert=t["geaendert"],
                    figur=t["held"] or 0, name=name, neu=t["stand"]=="neu" if team else bool(neu))

    def ganz(self, t, team=False):
        verlauf = [dict(team=bool(z["team"]), intern=bool(z["intern"]), name="Spielleitung" if z["team"] else "", text=z["inhalt"], zeit=z["zeit"])
                   for z in self.db.execute("SELECT * FROM ticketzeile WHERE ticket=? AND (intern=0 OR ?) ORDER BY id", (t["id"], team))]
        c = getattr(self.w, "chat", None)
        gemeldet = dict(chat=c.zum_ticket(t["id"])) if team and c else {}
        return dict(self.bild(t, team), **gemeldet, ort=t["ort"], x=t["x"], z=t["z"], version=t["version"], team=team, verlauf=verlauf,
                    bild=bool(self.db.execute("SELECT 1 FROM ticketbild WHERE ticket=?", (t["id"],)).fetchone()))

    def liste(self, konto=None, held=None, zahl_=20):
        wo, werte = self._wo(konto, held)
        return [self.bild(t) for t in self.db.execute(f"SELECT * FROM ticket WHERE {wo} ORDER BY id DESC LIMIT ?", (*werte, zahl_)).fetchall()]

    def alle(self, auch_erledigte=False, zahl_=50, ab=0, wer=None):
        pruefe(type(auch_erledigte) is bool, "Unbekannte Auswahl.")
        r = []
        for t in self.db.execute("""SELECT * FROM ticket WHERE stand!='erledigt' OR ? ORDER BY stand='erledigt',stand='in Arbeit',geaendert DESC,id DESC
                                    LIMIT ? OFFSET ?""", (auch_erledigte, zahl_, zahl(ab, 0))).fetchall():
            if self.betrifft(t, wer):
                continue
            z = self.db.execute("SELECT inhalt FROM ticketzeile WHERE ticket=? ORDER BY id LIMIT 1", (t["id"],)).fetchone()
            r.append(dict(self.bild(t, True), anfang=z[0][:90] if z else ""))
        return r

    def offen(self):
        return self.db.execute("SELECT count(*) FROM ticket WHERE stand!='erledigt'").fetchone()[0]

    def bilddaten(self, t):
        r = self.db.execute("SELECT daten FROM ticketbild WHERE ticket=?", (t["id"],)).fetchone()
        pruefe(r, "Zu diesem Ticket gibt es kein Bild.")
        return base64.b64encode(r[0]).decode()

    # Änderungen, immer innerhalb einer Buchung
    def anlegen(self, b, konto, held, art, bezug, inhalt, version="", laenge=3000):
        pruefe(type(art) is str and art in ARTEN, "Bitte wählen, worum es geht.")
        bezug = schrift(bezug, 120, leer=True)
        version = schrift(version, 40, leer=True)
        inhalt = schrift(inhalt, laenge, zeilen=True)
        pruefe(len(inhalt)>=20, "Beschreib bitte in ein, zwei Sätzen, was passiert ist.")
        if held is not None and konto is None:
            konto = self.konto_von(held)
        t = self.post.jetzt()
        wo, werte = self._wo(konto, held)
        pruefe(b.db.execute(f"SELECT count(*) FROM ticket WHERE zeit>? AND {wo}", (t-3600, *werte)).fetchone()[0]<5,
               "Fünf Tickets in einer Stunde reichen erst einmal. Schreib neue Einzelheiten in ein offenes Ticket.")
        h = b.held(held) if held is not None else None
        i = b.db.execute("INSERT INTO ticket(konto,held,art,bezug,ort,x,z,version,zeit,geaendert) VALUES(?,?,?,?,?,?,?,?,?,?)",
                         (konto, held, art, bezug, self.v.wo(h) if h else "", round(h.x, 2) if h else None, round(h.z, 2) if h else None,
                          version, t, t)).lastrowid
        self._zeile(b, i, 0, 0, "", inhalt)
        return i

    def _zeile(self, b, i, team, intern, wer, inhalt):
        return b.db.execute("INSERT INTO ticketzeile(ticket,team,intern,wer,inhalt,zeit) VALUES(?,?,?,?,?,?)",
                            (i, team, intern, wer, inhalt, self.post.jetzt())).lastrowid

    def nachricht(self, b, t, inhalt, laenge=3000):
        """Vom Spieler. Ein erledigtes Ticket geht wieder auf."""
        inhalt = schrift(inhalt, laenge, zeilen=True)
        n = b.db.execute("SELECT count(*) FROM ticketzeile WHERE ticket=? AND team=0 AND zeit>?", (t["id"], self.post.jetzt()-3600)).fetchone()[0]
        pruefe(n<20, "Das sind sehr viele Nachrichten in einer Stunde. Bitte warte auf die Antwort.")
        self._zeile(b, t["id"], 0, 0, "", inhalt)
        b.db.execute("UPDATE ticket SET geaendert=?,stand=CASE stand WHEN 'erledigt' THEN 'neu' ELSE stand END WHERE id=?", (self.post.jetzt(), t["id"]))

    def antwort(self, b, t, wer, inhalt, intern, stand):
        """Vom Team. Der Spieler bekommt einen Brief, bei internen Notizen nicht."""
        self.fremd(t, wer)
        pruefe(type(intern) is bool and type(stand) is str and stand in STAND, "Unbekannter Stand.")
        inhalt = schrift(inhalt, 3000, leer=True, zeilen=True)
        pruefe(inhalt or stand!=t["stand"], "Schreib eine Antwort oder ändere den Stand.")
        if inhalt:
            self._zeile(b, t["id"], 1, int(intern), wer, inhalt)
        b.db.execute("UPDATE ticket SET stand=?,geaendert=? WHERE id=?", (stand, self.post.jetzt(), t["id"]))
        an = self._empfaenger(t) if inhalt and not intern else None
        if an is not None:
            self.post.einwerfen(b, "brief", an, "Antwort auf dein Ticket", f"Zu deinem Ticket {t['id']} ({t['art']}) gibt es eine Antwort. "
                                "Du findest sie unter Tickets, hier im Spiel und auf der Website.", vonname="Spielleitung", frist=30*86400)
        return dict(ticket=t["id"], stand=stand, brief=an is not None)

    def _empfaenger(self, t):
        for sql, wert in (("SELECT ?", t["held"]), ("SELECT held FROM zuordnung WHERE konto=? AND haupt=1", t["konto"])):
            r = self.db.execute(sql, (wert,)).fetchone() if wert is not None else None
            if r and not self.db.execute("SELECT 1 FROM entfernt WHERE held=?", (r[0],)).fetchone():
                return r[0]
        return None

    def anhaengen(self, b, t, daten):
        pruefe(not b.db.execute("SELECT 1 FROM ticketbild WHERE ticket=?", (t["id"],)).fetchone(), "Dieses Ticket hat schon ein Bild.")
        try:
            roh = base64.b64decode(daten, validate=True)
        except (binascii.Error, ValueError, TypeError):
            pruefe(False, "Das Bild ist unvollständig angekommen.")
        b.db.execute("INSERT INTO ticketbild VALUES(?,?)", (t["id"], saeubern(roh)))

    def gelesen(self, b, t):
        b.db.execute("UPDATE ticket SET gelesen=(SELECT coalesce(max(id),0) FROM ticketzeile WHERE ticket=?) WHERE id=?", (t["id"], t["id"]))

    def vergessen(self, b, konto):
        """Konto gelöscht: Der Vorgang bleibt als Nummer stehen, was die Person schrieb und zeigte, ist weg."""
        ids = [r[0] for r in b.db.execute("SELECT id FROM ticket WHERE konto=? OR held IN (SELECT held FROM zuordnung WHERE konto=?)", (konto, konto))]
        for i in ids:
            b.db.execute("UPDATE ticketzeile SET inhalt='(gelöscht)' WHERE ticket=? AND team=0", (i,))
            b.db.execute("DELETE FROM ticketbild WHERE ticket=?", (i,))
            b.db.execute("UPDATE ticket SET konto=NULL,held=NULL,bezug='',ort='',x=NULL,z=NULL WHERE id=?", (i,))

    # Befehle aus dem Spiel
    def befehl(self, h, d):
        typ = d["typ"]
        if typ=="tickets":
            self.w.sag(h, "tickets", jetzt=self.post.jetzt(), arten=list(ARTEN), tickets=self.liste(held=h.id))
            return "Tickets übermittelt."
        if typ=="ticketBildLesen":
            t = self.lesbar(h, d.get("ticket"))
            s = self.bilddaten(t)
            teile = -(-len(s)//LESETEIL)
            n = zahl(d.get("teil"), 0, teile-1)
            self.w.sag(h, "ticketBild", ticket=t["id"], teil=n, teile=teile, daten=s[n*LESETEIL:(n+1)*LESETEIL])
            return "Bild übermittelt."
        if typ=="ticketBild":
            return self.teil(h, d)
        with Buchung(self.w) as b:
            if typ=="ticketNeu":
                i = self.anlegen(b, None, h.id, d.get("art"), d.get("bezug", ""), d.get("text"), d.get("version", ""), 1000)
                antwort = f"Ticket {i} ist angelegt."
                b.erledigt.append(lambda:self.w.sag(h, "ticketNeu", id=i))
            else:
                t = self.mein(d.get("ticket"), held=h.id)
                i = t["id"]
                if typ=="ticket":
                    self.gelesen(b, t)
                    b.erledigt.append(lambda:self.w.sag(h, "ticket", **self.ganz(self.irgendeines(i))))
                    return "Ticket übermittelt."
                self.nachricht(b, t, d.get("text"), 1000)
                antwort = "Deine Nachricht ist angehängt."
            nr = b.beleg(h.id, typ, dict(ticket=i), nr=d["nr"])
            self.w.buch.quittieren(nr, [(h.id, d, antwort)], {})
        return antwort

    def lesbar(self, h, i):
        t = self.irgendeines(i)
        s = self.w.eingriffe.dienst(h)
        if s and not self.betrifft(t, s["konto"]):
            return t
        return self.mein(i, held=h.id)

    def teil(self, h, d):
        """Teile eines Bildes sammeln. Erst das vollständige Bild wird gespeichert."""
        t = self.mein(d.get("ticket"), held=h.id)
        n, teile, s = zahl(d.get("teil"), 0, 199), zahl(d.get("teile"), 1, 200), d.get("daten")
        pruefe(type(s) is str and 0<len(s)<=TEIL_MAX and n<teile, "Dieses Bildteil ist ungültig.")
        if n==0:
            self.teile[h.id] = (t["id"], teile, [])
        lauf = self.teile.get(h.id)
        pruefe(lauf and lauf[0]==t["id"] and lauf[1]==teile and len(lauf[2])==n, "Die Bildteile kommen nicht der Reihe nach. Bitte von vorn beginnen.")
        lauf[2].append(s)
        if n+1<teile:
            return f"Bildteil {n+1} von {teile}."
        del self.teile[h.id]
        with Buchung(self.w) as b:
            self.anhaengen(b, t, "".join(lauf[2]))
            nr = b.beleg(h.id, "ticketBild", dict(ticket=t["id"]), nr=d["nr"])
            self.w.buch.quittieren(nr, [(h.id, d, "Das Bild ist angehängt.")], {})
        return "Das Bild ist angehängt."
