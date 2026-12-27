"""Auktionshaus. Ware und Höchstgebot sind hinterlegt, bevor irgendjemand sie sieht (Z69).

Verkaufte Ware geht per Post an die bietende Figur, der Erlös per Post an die verkaufende.
Bezahlt wird nur mit Spielmünzen.
"""
from __future__ import annotations
import time
from kern import WAREN, pruefe, zahl
import besitz
from besitz import Buchung, WARENNAME, ruhig

DAUER = {12:43200, 24:86400, 48:172800}
EINSTELL_PROZENT = 2   # Startwerte. Einstellgebühr mindestens 1 Münze, wird nicht erstattet
ERLOES_PROZENT = 5     # abgerundet, nur bei Verkauf
SCHRITT_PROZENT = 5
OFFEN_MAX = 20
SPAET = 300            # Gebote in den letzten fünf Minuten verlängern auf fünf Minuten
PREIS_MAX = 1000000

SCHEMA = """
CREATE TABLE IF NOT EXISTS auktion (
    id INTEGER PRIMARY KEY AUTOINCREMENT, von INTEGER NOT NULL REFERENCES akteur(id),
    ware TEXT, menge INTEGER NOT NULL CHECK(menge>0), stueck INTEGER REFERENCES stueck(id),
    start INTEGER NOT NULL CHECK(start>0), sofort INTEGER CHECK(sofort>=start), gebuehr INTEGER NOT NULL,
    gebot INTEGER NOT NULL DEFAULT 0, bieter INTEGER REFERENCES akteur(id),
    beginn INTEGER NOT NULL, ende INTEGER NOT NULL, rest INTEGER,
    stand TEXT NOT NULL DEFAULT 'offen' CHECK(stand IN ('offen','angehalten','verkauft','abgelaufen','beendet')),
    schluss INTEGER, CHECK((ware IS NULL)<>(stueck IS NULL)), CHECK((gebot=0)=(bieter IS NULL)));
CREATE INDEX IF NOT EXISTS auktionsende ON auktion(stand,ende);
CREATE UNIQUE INDEX IF NOT EXISTS ein_angebot ON auktion(stueck) WHERE stueck IS NOT NULL AND stand IN ('offen','angehalten');
CREATE TABLE IF NOT EXISTS gebot (
    id INTEGER PRIMARY KEY AUTOINCREMENT, auktion INTEGER NOT NULL REFERENCES auktion(id),
    held INTEGER NOT NULL REFERENCES akteur(id), betrag INTEGER NOT NULL, zeit INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS gebotliste ON gebot(auktion,id);
CREATE INDEX IF NOT EXISTS gebotheld ON gebot(held,auktion);
"""
besitz.TABELLEN += ["auktion", "gebot"]


def _zaehle(db, da, zaehle):
    if "auktion" in da:
        offen = "stand IN ('offen','angehalten')"
        zaehle({"gold":db.execute(f"SELECT coalesce(sum(gebot),0) FROM auktion WHERE {offen}").fetchone()[0]})
        for ware, n in db.execute(f"SELECT ware,sum(menge) FROM auktion WHERE {offen} AND ware IS NOT NULL GROUP BY ware"):
            zaehle({ware:n})


besitz.ZAEHLER.append(_zaehle)


def einstellgebuehr(start, sofort):
    return max(1, -(-max(start, sofort or 0)*EINSTELL_PROZENT//100))


def erloes(preis):
    return preis-preis*ERLOES_PROZENT//100


def mindestgebot(a):
    return a["start"] if not a["gebot"] else a["gebot"]+max(1, -(-a["gebot"]*SCHRITT_PROZENT//100))


class Auktion:
    def __init__(self, w, post):
        self.w, self.post = w, post
        self.db = w.buch.db
        besitz.anlegen(self.db, SCHEMA)
        w.auktion = self
        w.module.append(self)
        self.naechste = 0

    def figuren(self): return {}
    def sichern(self): pass
    def beitritt(self, h): pass
    def abgang(self, h): pass
    def stand(self, h): pass

    def jetzt(self):
        return self.post.jetzt()

    def name(self, a):
        if a["stueck"]:
            return besitz.bezeichnung(self.db.execute("SELECT vorlage FROM stueck WHERE id=?", (a["stueck"],)).fetchone()[0])
        return f'{a["menge"]} {WARENNAME[a["ware"]]}'

    def einstellen(self, b, held, *, ware=None, menge=1, stueck=None, quelle="tasche", start=1, sofort=None, stunden=24):
        ruhig(self.w, held)
        pruefe(quelle in ("tasche", "lager"), "Unbekannter Lagerort.")
        pruefe(stunden in DAUER, "Laufzeit 12, 24 oder 48 Stunden wählen.")
        zahl(start, 1, PREIS_MAX)
        if sofort is not None:
            zahl(sofort, 1, PREIS_MAX)
            pruefe(sofort>=start, "Der Sofortpreis muss mindestens so hoch sein wie das Startgebot.")
        offen = b.db.execute("SELECT count(*) FROM auktion WHERE von=? AND stand IN ('offen','angehalten')", (held,)).fetchone()[0]
        pruefe(offen<OFFEN_MAX, f"Höchstens {OFFEN_MAX} Angebote je Figur.")
        g = einstellgebuehr(start, sofort)
        b.gold(held, -g)
        b.kasse("auktion", g)
        t = self.jetzt()
        if stueck is not None:
            pruefe(ware is None and menge==1, "Entweder ein Stück oder eine Ware anbieten.")
            pruefe(not b.stueck(stueck, held, (quelle,))["gesperrt"], "Ein gesperrtes Stück bleibt hier. Erst entsperren.")
        else:
            b.ware_frei(held, ware)
            b.ware(held, quelle, ware, -zahl(menge, 1, 72//WAREN.get(ware, 1)))  # höchstens eine Taschenladung
        i = b.db.execute("INSERT INTO auktion(von,ware,menge,stueck,start,sofort,gebuehr,beginn,ende) VALUES(?,?,?,?,?,?,?,?,?)",
                         (held, ware, menge, stueck, start, sofort, g, t, t+DAUER[stunden])).lastrowid
        if stueck is not None:
            b.legen(stueck, held, "auktion", i)
        return dict(auktion=i, ware=ware, menge=menge, stueck=stueck, start=start, sofort=sofort, gebuehr=g)

    def _offen(self, b, i):
        a = b.db.execute("SELECT * FROM auktion WHERE id=?", (zahl(i),)).fetchone()
        pruefe(a, "Dieses Angebot gibt es nicht.")
        pruefe(a["stand"]!="angehalten", "Dieses Angebot ist gerade angehalten und wird geprüft.")
        pruefe(a["stand"]=="offen" and a["ende"]>self.jetzt(), "Dieses Angebot ist schon beendet. Dir wurde nichts abgezogen.")
        return a

    def _fremd(self, a, held):
        pruefe(a["von"]!=held and not self.post.eigene(a["von"], held), "Auf Angebote des eigenen Kontos kannst du nicht bieten.")

    def _rueck(self, b, a, grund):
        """Das bisherige Höchstgebot geht vollständig zurück, in derselben Buchung wie das neue."""
        if a["bieter"]:
            self.post.einwerfen(b, "auktion", a["bieter"], "Gebot zurück", f"{self.name(a)}: {grund} Dein Gebot von {a['gebot']} Münzen liegt bei.",
                                vonname="Auktionshaus", gold=a["gebot"])

    def bieten(self, b, held, i, betrag):
        ruhig(self.w, held)
        a = self._offen(b, i)
        self._fremd(a, held)
        zahl(betrag, 1, PREIS_MAX)
        if a["sofort"] and betrag>=a["sofort"]:
            return self.kaufen(b, held, i, a["sofort"])
        pruefe(betrag>=mindestgebot(a), f"Inzwischen sind mindestens {mindestgebot(a)} Münzen nötig.")
        if a["bieter"]==held:
            b.gold(held, a["gebot"]-betrag)  # Nur die Erhöhung, das alte Gebot ist schon hinterlegt.
        else:
            b.gold(held, -betrag)
            self._rueck(b, a, "Du wurdest überboten.")
        t = self.jetzt()
        b.db.execute("UPDATE auktion SET gebot=?,bieter=?,ende=? WHERE id=?", (betrag, held, max(a["ende"], t+SPAET), i))
        b.db.execute("INSERT INTO gebot(auktion,held,betrag,zeit) VALUES(?,?,?,?)", (i, held, betrag, t))
        return dict(auktion=i, gebot=betrag, vorher=a["bieter"], zurueck=a["gebot"])

    def kaufen(self, b, held, i, preis):
        ruhig(self.w, held)
        a = self._offen(b, i)
        self._fremd(a, held)
        pruefe(a["sofort"], "Hier gibt es keinen Sofortkauf.")
        pruefe(preis==a["sofort"], "Der Preis hat sich geändert. Bitte neu ansehen.")
        pruefe(a["gebot"]<a["sofort"], "Das Höchstgebot liegt schon über dem Sofortpreis.")
        if a["bieter"]==held:
            b.gold(held, a["gebot"]-preis)
        else:
            b.gold(held, -preis)
            self._rueck(b, a, "Jemand hat sofort gekauft.")
        b.db.execute("UPDATE auktion SET gebot=?,bieter=? WHERE id=?", (preis, held, i))
        b.db.execute("INSERT INTO gebot(auktion,held,betrag,zeit) VALUES(?,?,?,?)", (i, held, preis, self.jetzt()))
        self._abschluss(b, i)
        return dict(auktion=i, gekauft=True, preis=preis, vorher=a["bieter"], zurueck=a["gebot"])

    def _abschluss(self, b, i):
        a = b.db.execute("SELECT * FROM auktion WHERE id=?", (i,)).fetchone()
        name = self.name(a)
        waren = [(a["ware"], a["menge"])] if a["ware"] else []
        stuecke = [a["stueck"]] if a["stueck"] else []
        if a["bieter"]:
            rein = erloes(a["gebot"])
            self.post.einwerfen(b, "auktion", a["bieter"], "Ersteigert: "+name, f"Zuschlag für {a['gebot']} Münzen. Die Ware liegt bei.",
                                vonname="Auktionshaus", waren=waren, stuecke=stuecke)
            self.post.einwerfen(b, "auktion", a["von"], "Verkauft: "+name,
                                f"Verkauft für {a['gebot']} Münzen, abzüglich {a['gebot']-rein} Münzen Gebühr.", vonname="Auktionshaus", gold=rein)
            b.kasse("auktion", a["gebot"]-rein)
            stand = "verkauft"
        else:
            self.post.einwerfen(b, "auktion", a["von"], "Nicht verkauft: "+name, "Es gab kein Gebot. Die Ware liegt bei.",
                                vonname="Auktionshaus", waren=waren, stuecke=stuecke)
            stand = "abgelaufen"
        b.db.execute("UPDATE auktion SET stand=?,schluss=? WHERE id=?", (stand, self.jetzt(), i))
        return dict(auktion=i, stand=stand, preis=a["gebot"], an=a["bieter"])

    def zurueckziehen(self, b, held, i):
        a = self._offen(b, i)
        pruefe(a["von"]==held, "Das ist nicht dein Angebot.")
        pruefe(not a["bieter"], "Es gibt schon ein Gebot. Das Angebot läuft bis zum Ende.")
        return self.beenden(b, i, "Du hast das Angebot zurückgezogen.")

    # Verwaltung
    def anhalten(self, b, i):
        a = self._offen(b, i)
        b.db.execute("UPDATE auktion SET stand='angehalten',rest=? WHERE id=?", (max(SPAET, a["ende"]-self.jetzt()), i))
        return dict(auktion=i, von=a["von"])

    def fortsetzen(self, b, i):
        a = b.db.execute("SELECT * FROM auktion WHERE id=? AND stand='angehalten'", (zahl(i),)).fetchone()
        pruefe(a, "Dieses Angebot ist nicht angehalten.")
        b.db.execute("UPDATE auktion SET stand='offen',ende=?,rest=NULL WHERE id=?", (self.jetzt()+a["rest"], i))
        return dict(auktion=i, von=a["von"])

    def beenden(self, b, i, grund):
        """Rückabwicklung: Gebot an die bietende, Ware an die anbietende Figur."""
        a = b.db.execute("SELECT * FROM auktion WHERE id=? AND stand IN ('offen','angehalten')", (zahl(i),)).fetchone()
        pruefe(a, "Dieses Angebot ist schon beendet.")
        self._rueck(b, a, "Das Angebot wurde beendet.")
        self.post.einwerfen(b, "auktion", a["von"], "Zurück: "+self.name(a), grund, vonname="Auktionshaus",
                            waren=[(a["ware"], a["menge"])] if a["ware"] else [], stuecke=[a["stueck"]] if a["stueck"] else [])
        b.db.execute("UPDATE auktion SET stand='beendet',gebot=0,bieter=NULL,schluss=? WHERE id=?", (self.jetzt(), i))
        return dict(auktion=i, von=a["von"], zurueck=a["gebot"], an=a["bieter"])

    def tick(self, dt):
        if self.w.heute>=self.naechste:
            self.naechste = self.w.heute+1
            self.faellig()

    def faellig(self):
        n = 0
        for i, von in self.db.execute("SELECT id,von FROM auktion WHERE stand='offen' AND ende<=? ORDER BY ende LIMIT 50", (self.jetzt(),)).fetchall():
            with Buchung(self.w) as b:
                b.beleg(von, "auktionsende", self._abschluss(b, i))
            n += 1
        return n

    # Ansichten
    def bild(self, a, ich=()):
        s = self.db.execute("SELECT * FROM stueck WHERE id=?", (a["stueck"],)).fetchone() if a["stueck"] else None
        return dict(id=a["id"], ware=a["ware"], menge=a["menge"], stueck=besitz.stueckbild(s) if s else None, name=self.name(a),
                    start=a["start"], sofort=a["sofort"] if not a["gebot"] or a["gebot"]<(a["sofort"] or 0) else None,
                    gebot=a["gebot"], mindestens=mindestgebot(a), ende=a["ende"], stand=a["stand"], schluss=a["schluss"], beginn=a["beginn"],
                    verkaeufer=self.db.execute("SELECT json_extract(daten,'$.name') FROM akteur WHERE id=?", (a["von"],)).fetchone()[0],
                    gebote=self.db.execute("SELECT count(*) FROM gebot WHERE auktion=?", (a["id"],)).fetchone()[0],
                    eigen=a["von"] in ich, fuehrt=a["bieter"] in ich if a["bieter"] else False)

    def suche(self, ich=(), text="", art="", fach="", guete=None, hoechstens=None, sort="ende", ab=0, stand=("offen",), menge=30):
        teile, werte = [f"a.stand IN ({','.join('?'*len(stand))})"], list(stand)
        if stand==("offen",):
            teile.append("a.ende>?"); werte.append(self.jetzt())
        if text:
            t = text.casefold()
            waren = [k for k, n in WARENNAME.items() if t in n.casefold()]
            vorl = [k for k, v in besitz.VORLAGEN.items() if t in v[0].casefold()]
            teile.append(f"(a.ware IN ({','.join('?'*len(waren))}) OR s.vorlage IN ({','.join('?'*len(vorl))}))"); werte += waren+vorl
        if art=="ware":
            teile.append("a.ware IS NOT NULL")
        if art=="stueck":
            teile.append("a.stueck IS NOT NULL")
        if fach in besitz.FAECHER:
            vorl = [k for k, v in besitz.VORLAGEN.items() if besitz.FAECHER[v[1]]==fach]
            teile.append(f"s.vorlage IN ({','.join('?'*len(vorl))})"); werte += vorl
        if guete is not None:
            teile.append("s.guete>=?"); werte.append(zahl(guete, 0, 5))
        if hoechstens is not None:
            teile.append("max(a.start,a.gebot)<=?"); werte.append(zahl(hoechstens, 1, PREIS_MAX))
        ordnung = {"ende":"a.ende", "preis":"max(a.start,a.gebot)", "teuer":"max(a.start,a.gebot) DESC", "neu":"a.beginn DESC",
                   "stufe":".54*s.guete+.418*s.stufe DESC"}.get(sort, "a.ende")
        wo = "FROM auktion a LEFT JOIN stueck s ON s.id=a.stueck WHERE "+" AND ".join(teile)
        gesamt = self.db.execute("SELECT count(*) "+wo, werte).fetchone()[0]
        zeilen = self.db.execute(f"SELECT a.* {wo} ORDER BY {ordnung},a.id LIMIT ? OFFSET ?", (*werte, menge, zahl(ab, 0))).fetchall()
        return dict(gesamt=gesamt, angebote=[self.bild(a, ich) for a in zeilen])

    def eigene(self, ich):
        fr = ",".join("?"*len(ich))
        a = self.db.execute(f"SELECT * FROM auktion WHERE von IN ({fr}) ORDER BY stand NOT IN ('offen','angehalten'),coalesce(schluss,ende) DESC LIMIT 60", ich)
        g = self.db.execute(f"""SELECT * FROM auktion WHERE id IN (SELECT auktion FROM gebot WHERE held IN ({fr}))
                                ORDER BY stand NOT IN ('offen','angehalten'),coalesce(schluss,ende) DESC LIMIT 60""", ich)
        return dict(angebote=[self.bild(x, ich) for x in a.fetchall()], gebote=[self.bild(x, ich) for x in g.fetchall()])

    def umsaetze(self, a):
        """Tatsächliche Verkäufe derselben Ware oder Vorlage, keine Schätzung."""
        if a["ware"]:
            r = self.db.execute("SELECT gebot,menge,schluss FROM auktion WHERE stand='verkauft' AND ware=? ORDER BY schluss DESC LIMIT 8", (a["ware"],))
        else:
            r = self.db.execute("""SELECT gebot,menge,schluss FROM auktion a JOIN stueck s ON s.id=a.stueck WHERE stand='verkauft'
                AND s.vorlage=(SELECT vorlage FROM stueck WHERE id=?) ORDER BY schluss DESC LIMIT 8""", (a["stueck"],))
        return [dict(preis=p, menge=m, zeit=z) for p, m, z in r]
