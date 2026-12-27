"""Eingriffe der Verwaltung: dieselben Aktionen, Rechte und Protokollzeilen für Website und Spiel.

Im Spiel gilt eine Rolle nur mit einem Dienstpass, den die Website nach einem frischen Code ausstellt. Der Client weist nichts nach.
"""
from __future__ import annotations
import re
from kern import Halt, digest, pruefe, text, zahl
import besitz
from besitz import Buchung, ruhig
from post import schrift
from verwaltung import RECHTE, ROLLEN

DIENSTZEIT = 8*3600    # wie eine Sitzung in der Verwaltung
FRISCH = 600
BRISANT = ("korrektur", "entfernen", "wiederherstellen")
IMSPIEL = ("hinreisen", "herholen", "beobachten", "beobachtenEnde")
OHNEZIEL = ("durchsage", "beobachtenEnde", "ortUmbenennen")
KONTO = re.compile(r"[0-9a-f]{32}")
# Was der Spielclient je Eingriff mitschicken darf. Bei `versetzen` heißt `ort` innen `ziel`.
ANGABEN = {"stumm":("dauer",), "figurSperren":("dauer",), "umbenennen":("name",), "versetzen":("ort",), "ortUmbenennen":("ort", "name"),
           "korrektur":("gold", "ware", "menge", "stueck", "vorlage", "guete", "stufe")}
SPIELAKTIONEN = ("hinreisen", "herholen", "heimholen", "beobachten", "beobachtenEnde", "stumm", "stummEnde", "figurSperren", "figurEntsperren",
                 "umbenennen", "versetzen", "ortUmbenennen", "durchsage", "korrektur", "entfernen", "wiederherstellen")
BEOBACHTER = frozenset(("lauf", "stand", "tickets", "ticket", "ticketBildLesen", "leitSuche", "leitTickets", "leitTicket", "leitAntwort", "leitung"))

SCHEMA = """
CREATE TABLE IF NOT EXISTS dienst (konto TEXT PRIMARY KEY, held INTEGER NOT NULL REFERENCES akteur(id), rolle TEXT NOT NULL, seit INTEGER NOT NULL, bis INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS leitprotokoll (
    id INTEGER PRIMARY KEY AUTOINCREMENT, zeit INTEGER NOT NULL, konto TEXT NOT NULL, rolle TEXT NOT NULL, weg TEXT NOT NULL CHECK(weg IN ('web','spiel')),
    was TEXT NOT NULL, ziel TEXT NOT NULL, grund TEXT NOT NULL, ergebnis TEXT NOT NULL, kette TEXT NOT NULL);
CREATE TRIGGER IF NOT EXISTS leitprotokoll_fest BEFORE UPDATE ON leitprotokoll BEGIN SELECT RAISE(ABORT,'Das Protokoll ist unveränderlich.'); END;
CREATE TRIGGER IF NOT EXISTS leitprotokoll_bleibt BEFORE DELETE ON leitprotokoll BEGIN SELECT RAISE(ABORT,'Das Protokoll ist unveränderlich.'); END;
"""


def ortsziel(ort, gilde=None):
    return f"Ort {ort}" if type(ort) is int else f"Gilde {gilde}" if type(gilde) is int else ""


class Eingriffe:
    def __init__(self, w, v, post, auktion, tickets):
        self.w, self.v, self.p, self.a, self.t = w, v, post, auktion, tickets
        self.db = w.buch.db
        besitz.anlegen(self.db, SCHEMA)
        self.herkunft = {}   # Beobachtende Figur -> Ort, an den sie zurückkehrt
        self.wach = set()    # Figuren, deren Client ein offenes Dienstfenster kennt
        self.naechste = 0
        w.eingriffe = self
        w.unsichtbar = self.herkunft.keys()
        w.beobachter = BEOBACHTER
        w.module.append(self)
        w.aktionen.update({k:self.befehl for k in ("leitSuche", "leitTickets", "leitTicket", "leitAntwort", "leitung")})

    def figuren(self): return {}
    def sichern(self): pass
    def beitritt(self, h): pass

    def abgang(self, h):
        self.wach.discard(h.id)
        if h.id in self.herkunft:  # Abmelden, Absturz des Clients oder Trennung enden wie „beobachtenEnde“.
            h.x, h.z = self.herkunft.pop(h.id)

    def stand(self, h):
        d = self.dienst(h)
        if d:
            self.wach.add(h.id)
            self.w.sag(h, "dienst", rolle=d["rolle"], bis=d["bis"], frischBis=d["seit"]+FRISCH, unsichtbar=h.id in self.herkunft, jetzt=self.p.jetzt(),
                       rechte=[k for k in (*SPIELAKTIONEN, "tickets") if ROLLEN.index(d["rolle"])>=RECHTE[k]],
                       orte=[dict(id=o.id, name=o.name) for o in self.v.land.orte.values()] if self.v.land else [])
        elif h.id in self.wach:
            self.wach.discard(h.id)
            self.w.sag(h, "dienst", rolle="", bis=0, frischBis=0, unsichtbar=False, jetzt=self.p.jetzt(), rechte=[], orte=[])

    def tick(self, dt):
        if self.w.heute<self.naechste:
            return
        self.naechste = self.w.heute+2
        for i in list(self.wach|set(self.herkunft)):
            h = self.w.held.get(i)
            if h is not None and not self.dienst(h):
                self.stand(h)
                if i in self.herkunft:
                    with Buchung(self.w) as b:
                        self._auftauchen(b, i)

    # Dienstpass
    def dienst(self, h):
        r = self.db.execute("""SELECT d.* FROM dienst d JOIN zuordnung z ON z.held=d.held AND z.konto=d.konto WHERE d.held=? AND d.bis>?
                               AND NOT EXISTS (SELECT 1 FROM kontosperre k WHERE k.konto=d.konto AND (k.bis IS NULL OR k.bis>?))""",
                            (h.id, self.p.jetzt(), self.p.jetzt())).fetchone()
        return dict(r) if r else None

    def antreten(self, b, konto, rolle, held):
        pruefe(rolle in ROLLEN[1:], "Dafür fehlt dir das Recht.")
        self.v.eigen(konto, held)
        t = self.p.jetzt()
        self.abtreten(b, konto)
        b.db.execute("INSERT INTO dienst VALUES(?,?,?,?,?)", (konto, held, rolle, t, t+DIENSTZEIT))
        self.protokollieren(konto, rolle, "web", "dienst", str(held), "Dienst angetreten", "erledigt")
        b.erledigt.append(lambda:self._melden(held))
        return dict(held=held, bis=t+DIENSTZEIT)

    def abtreten(self, b, konto):
        r = b.db.execute("SELECT held,rolle FROM dienst WHERE konto=?", (konto,)).fetchone()
        if r:
            b.db.execute("DELETE FROM dienst WHERE konto=?", (konto,))
            self.protokollieren(konto, r[1], "web", "dienstEnde", str(r[0]), "Dienst beendet", "erledigt")
            self.naechste = 0
        return dict(war=bool(r))

    def _melden(self, held):
        if held in self.w.held:
            self.stand(self.w.held[held])

    def passlage(self, konto):
        r = self.db.execute("SELECT held,rolle,bis FROM dienst WHERE konto=? AND bis>?", (konto, self.p.jetzt())).fetchone()
        return dict(r) if r else None

    # Protokoll
    def protokollieren(self, konto, rolle, weg, was, ziel, grund, ergebnis):
        """Innerhalb der Buchung des Eingriffs: Beides steht fest oder keines."""
        v = self.db.execute("SELECT kette FROM leitprotokoll ORDER BY id DESC LIMIT 1").fetchone()
        zeile = (self.p.jetzt(), konto, rolle, weg, was, ziel, grund, ergebnis)
        return self.db.execute("INSERT INTO leitprotokoll(zeit,konto,rolle,weg,was,ziel,grund,ergebnis,kette) VALUES(?,?,?,?,?,?,?,?,?)",
                               (*zeile, digest(text([v[0] if v else "", *zeile])))).lastrowid

    def abgelehnt(self, konto, rolle, weg, was, ziel, grund, warum):
        kurz = lambda s, n:s[:n] if type(s) is str else ""
        with self.db:
            self.protokollieren(konto, rolle if rolle in ROLLEN else "spieler", weg, kurz(was, 30), str(ziel or "")[:40], kurz(grund, 300), "abgelehnt: "+warum[:200])

    def heil(self):
        """0, solange die Kette stimmt, sonst die Nummer des ersten gestörten Eintrags."""
        v = ""
        for z in self.db.execute("SELECT * FROM leitprotokoll ORDER BY id"):
            if z["kette"]!=digest(text([v, *tuple(z)[1:9]])):
                return z["id"]
            v = z["kette"]
        return 0

    def eintraege(self, q="", ab=0):
        wo, w = "FROM leitprotokoll WHERE ?='' OR was=? OR ziel=? OR konto=?", (q,)*4
        return dict(gesamt=self.db.execute("SELECT count(*) "+wo, w).fetchone()[0], heil=self.heil(),
                    eintraege=[{k:z[k] for k in z.keys() if k!="kette"} for z in self.db.execute(f"SELECT * {wo} ORDER BY id DESC LIMIT 50 OFFSET ?", (*w, zahl(ab, 0)))])

    # Der eine Weg für alle Eingriffe
    def tun(self, b, konto, rolle, weg, was, grund, *, held=None, zielkonto=None, auktion=None, ich=None, **f):
        pruefe(type(was) is str and was in RECHTE and was in (*SPIELAKTIONEN, "gildeUmbenennen", "kontoSperren", "kontoEntsperren", "auktionAnhalten", "auktionFortsetzen", "auktionBeenden"),
               "Unbekannter Eingriff.")
        self.v.darf(was, rolle)
        grund = schrift(grund, 300)
        pruefe(len(grund)>=8, "Bitte den Grund so angeben, dass ihn später andere verstehen.")
        pruefe(ich is not None or was not in IMSPIEL, "Das geht nur im Spiel.")
        # Niemand greift in den eigenen Besitz ein, auch nicht mit allen Rechten.
        betroffen = held
        if was.startswith("auktion"):
            r = b.db.execute("SELECT von FROM auktion WHERE id=?", (zahl(auktion),)).fetchone()
            betroffen = r and r[0]
        elif was=="ortUmbenennen":
            o = self.v.land and self.v.land.orte.get(zahl(f.get("ort")))
            pruefe(o, "Diesen Ort gibt es nicht.")
            betroffen = o.leitung
        elif was=="gildeUmbenennen":
            betroffen = self.w.gilden.leitung(f.get("gilde"))
        pruefe(zielkonto!=konto and not b.db.execute("SELECT 1 FROM zuordnung WHERE held=? AND konto=?", (betroffen, konto)).fetchone(),
               "Am eigenen Besitz nimmt immer jemand anderes Eingriffe vor.")
        r = self._tat(b, konto, was, grund, held, zielkonto, auktion, ich, f)
        ziel = zielkonto or auktion or held or ortsziel(f.get("ort"), f.get("gilde"))
        self.protokollieren(konto, rolle, weg, was, str(ziel), grund, "erledigt"+(f", Beleg {r['beleg']}" if r.get("beleg") else ""))
        return r

    def _tat(self, b, wer, was, grund, held, zielkonto, auktion, ich, f):
        if was in ("kontoSperren", "kontoEntsperren"):
            pruefe(type(zielkonto) is str and KONTO.fullmatch(zielkonto), "Konto fehlt.")
            if was=="kontoSperren":
                self.abtreten(b, zielkonto)
                return self.v.kontosperre(b, zielkonto, f.get("bis"), grund)
            b.db.execute("DELETE FROM kontosperre WHERE konto=?", (zielkonto,))
            return dict(konto=zielkonto)
        if was.startswith("auktion"):
            r = {"auktionAnhalten":self.a.anhalten, "auktionFortsetzen":self.a.fortsetzen}[was](b, auktion) if was!="auktionBeenden" else \
                self.a.beenden(b, auktion, "Die Spielleitung hat das Angebot beendet. Grund: "+grund)
            return dict(r, beleg=b.beleg(r["von"], "verwaltung", dict(r, was=was, grund=grund, wer=wer)))
        if was=="ortUmbenennen":
            r = self.v.ort_umbenennen(b, f["ort"], f.get("name"), grund, wer)
            b.erledigt.append(lambda:[self._melden(i) for i in list(self.wach)])  # Offene Dienstfenster zeigen die Orte zur Auswahl.
            return r
        if was=="gildeUmbenennen":
            return self.w.gilden.umbenennen(b, f["gilde"], f.get("name"), grund, wer)
        if was=="durchsage":
            t, an = self.p.jetzt(), list(self.w.held)
            b.erledigt.append(lambda:[self.w.sag(self.w.held[i], "durchsage", text=grund, zeit=t) for i in an if i in self.w.held])
            return dict(empfaenger=len(an))
        if was=="beobachtenEnde":
            pruefe(ich.id in self.herkunft, "Du bist nicht unsichtbar.")
            self._auftauchen(b, ich.id)
            return dict(name=ich.name)
        zahl(held)
        if was in ("hinreisen", "beobachten"):
            return self._zu(b, ich, held, was=="beobachten")
        if was in ("entfernen", "wiederherstellen"):
            return self.v.entfernung(b, was, held, grund, wer)
        if was=="herholen":
            pruefe(held in self.w.held, "Diese Figur ist nicht im Spiel.")
            f = dict(platz=self._neben(ich))
        if was in ("stumm", "stummEnde") and held in self.w.held and hasattr(self.w, "chat"):
            b.erledigt.append(lambda:self.w.chat.lage(self.w.held[held]) if held in self.w.held else None)
        return self.v.eingriff(b, was, held, grund, wer=wer, **f)

    # Reisen im Dienst
    def _neben(self, h):
        """Ein begehbarer Platz neben der Figur, vom Ort der Figur aus erreichbar."""
        for dx, dz in ((1.3, 0.), (-1.3, 0.), (0., 1.3), (0., -1.3)):
            q = self.w.beschraenke(h, h.x+dx, h.z+dz)
            if abs(q[0]-h.x)+abs(q[1]-h.z)>.8:
                return q
        return h.x, h.z

    def _zu(self, b, ich, held, unsichtbar):
        ziel = self.w.held.get(held)
        pruefe(ziel is not None and held not in self.herkunft, "Diese Figur ist nicht im Spiel.")
        self.v.beweglich(b, ich.id)
        pruefe(not ich.beutel and not besitz.anzahl(b.db, ich.id, "tasche"), "Dienstreisen gehen nur mit leerer Tasche. Leg alles ins Lager.")
        alt = ich.x, ich.z
        self.v.stelle(b, ich.id, *self._neben(ziel))
        if unsichtbar and ich.id not in self.herkunft:
            def weg():
                self.w.gruppen.trennen(ich, False)  # Gruppen zeigen den Ort ihrer Mitglieder.
                for m in self.w.module:
                    for e in getattr(m, "menge", {}).values():
                        e.beitraege.pop(str(ich.id), None)
                self.herkunft[ich.id] = alt
                self.stand(ich)
            b.erledigt.append(weg)
        return dict(name=ziel.name)

    def _auftauchen(self, b, i):
        self.v.stelle(b, i, *self.herkunft[i])
        def fertig():
            self.herkunft.pop(i, None)
            self._melden(i)
        b.erledigt.append(fertig)

    # Befehle aus dem Spiel
    def befehl(self, h, d):
        s = self.dienst(h)
        pruefe(s, "Dafür fehlt dir das Recht.")
        typ, konto, rolle = d["typ"], s["konto"], s["rolle"]
        if typ=="leitSuche":
            self.v.darf("figuren", rolle)
            r = self.v.suchen(d.get("text", ""), d.get("ab", 0))
            felder = ("id", "name", "klasse", "stufe", "wo", "zustand", "sperre", "stumm")
            self.w.sag(h, "leitSuche", gesamt=r["gesamt"], ab=d.get("ab", 0), figuren=[{k:x[k] for k in felder} for x in r["figuren"]])
            return "Suche übermittelt."
        if typ!="leitung":
            self.v.darf("tickets", rolle)
        if typ=="leitTickets":
            self.w.sag(h, "leitTickets", jetzt=self.p.jetzt(), tickets=self.t.alle(d.get("alle", False), wer=konto))
            return "Tickets übermittelt."
        if typ=="leitTicket":
            self.w.sag(h, "ticket", **self.t.ganz(self.t.fuers_team(d.get("ticket"), konto), True))
            return "Ticket übermittelt."
        if typ=="leitAntwort":
            with Buchung(self.w) as b:
                r = self.ticketantwort(b, konto, rolle, "spiel", d.get("ticket"), d.get("text", ""), d.get("intern", False), d.get("stand"))
                nr = b.beleg(h.id, typ, r, nr=d["nr"])
                self.w.buch.quittieren(nr, [(h.id, d, "Gespeichert.")], {})
            return "Gespeichert."
        was, ziel, grund = d.get("was"), d.get("ziel"), d.get("grund")
        try:
            pruefe(type(was) is str and was in SPIELAKTIONEN, "Unbekannter Eingriff.")
            f = {k:v for k, v in d.items() if k not in ("typ", "nr", "was", "ziel", "grund")}
            pruefe(f.keys()<=set(ANGABEN.get(was, ())), "Diese Angabe gehört nicht zu diesem Eingriff.")
            if was in BRISANT:
                pruefe(self.p.jetzt()<s["seit"]+FRISCH, "Dafür brauchst du einen frischen Code. Tritt den Dienst auf der Website noch einmal an.")
            if "dauer" in ANGABEN.get(was, ()):
                dauer = zahl(f.pop("dauer", None), 0, 525600)
                f["bis"] = self.p.jetzt()+dauer*60 if dauer else None
            if was=="versetzen":
                f["ziel"] = f.pop("ort", None)
            with Buchung(self.w) as b:
                r = self.tun(b, konto, rolle, "spiel", was, grund, held=None if was in OHNEZIEL else zahl(ziel), ich=h, **f)
                nr = b.beleg(h.id, "leitung", dict(was=was, ziel=ziel or 0), nr=d["nr"])
                self.w.buch.quittieren(nr, [(h.id, d, "Erledigt.")], {})
        except Halt as e:
            self.abgelehnt(konto, rolle, "spiel", was, ziel or ortsziel(d.get("ort")), grund, str(e))
            raise
        self.w.sag(h, "leitung", was=was, ziel=ziel or 0, name=r.get("name", ""), beleg=r.get("beleg") or 0)
        return "Erledigt."

    def ticketantwort(self, b, konto, rolle, weg, ticket, inhalt, intern, stand):
        self.v.darf("tickets", rolle)
        r = self.t.antwort(b, self.t.irgendeines(ticket), konto, inhalt, intern, stand)
        self.protokollieren(konto, rolle, weg, "ticket", str(ticket), "interne Notiz" if intern and inhalt else "Antwort" if inhalt else "Stand geändert", stand)
        return r
