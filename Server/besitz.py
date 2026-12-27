"""Einzelstücke, Lager, Kassen und unteilbare Buchungen über mehrere Figuren.

Jede Münze liegt an genau einem Ort: Figur, Ort, Sendung, Höchstgebot einer Auktion oder Kasse.
Jedes Einzelstück hat genau eine Zeile in `stueck` und damit genau einen Besitzer und Lagerort.
"""
from __future__ import annotations
import copy
import json
import sqlite3
import time
from contextlib import closing
from kern import VOLL, WAREN, TRAGLAST, abstand, digest, ladung, prozent, pruefe, text, zahl

LAGERLAST = 400        # Startwert, Gewicht wie in der Tasche
LAGERPLAETZE = 120
TASCHENPLAETZE = 30    # Einzelstücke belegen Plätze, Waren wiegen
FAECHER = ("Gewand", "Armreif", "Stiefel", "Amulett", "Ring")
SELTENHEIT = ("Schlicht", "Magisch", "Selten", "Episch", "Legendär", "Unikat")
WARENNAME = {"holz":"Holz", "stein":"Stein", "korn":"Korn", "erz":"Erz", "trank":"Trank", "fell":"Fell", "honig":"Honig", "wachs":"Wachs", "leder":"Leder"}
# Kennung und Namen wie im Spiel: Doku/Oberflaeche.md (satz<0-3>_platz<0-4>) und Buch.json (sets.pieces).
SAETZE = ("Hof der Asche", "Mitternachtsloge", "Elfenbeinhof", "Schwarze Krone")
VORLAGEN = {f"satz{i}_platz{j}":(name, j, i) for i, namen in enumerate((
    ("Obsidiankorsage", "Schmiedegold", "Schwarzleder", "Funkenherz", "Siegelring der Glut"),
    ("Nachtseide", "Sturmreif", "Donnerschritt", "Saphirstern", "Ring der Loge"),
    ("Perlmuttgewand", "Muschelgold", "Gischtstiefel", "Träne der Flut", "Perlenring"),
    ("Kleid der Leere", "Nachtsplitter", "Mondpfad", "Dunkles Auge", "Ring der Finsternis"),
)) for j, name in enumerate(namen)}

SCHEMA = """
CREATE TABLE IF NOT EXISTS zuordnung (
    held INTEGER PRIMARY KEY REFERENCES akteur(id), konto TEXT NOT NULL,
    haupt INTEGER NOT NULL DEFAULT 0 CHECK(haupt IN (0,1)), seit INTEGER NOT NULL);
CREATE UNIQUE INDEX IF NOT EXISTS eine_hauptfigur ON zuordnung(konto) WHERE haupt=1;
CREATE TABLE IF NOT EXISTS kopplung (
    code TEXT PRIMARY KEY, held INTEGER NOT NULL UNIQUE REFERENCES akteur(id), bis INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS lager (
    held INTEGER NOT NULL REFERENCES akteur(id), ware TEXT NOT NULL,
    menge INTEGER NOT NULL CHECK(menge>0), PRIMARY KEY(held,ware));
CREATE TABLE IF NOT EXISTS warensperre (
    held INTEGER NOT NULL REFERENCES akteur(id), ware TEXT NOT NULL, PRIMARY KEY(held,ware));
CREATE TABLE IF NOT EXISTS stueck (
    id INTEGER PRIMARY KEY AUTOINCREMENT, vorlage TEXT NOT NULL,
    guete INTEGER NOT NULL CHECK(guete BETWEEN 0 AND 5), stufe INTEGER NOT NULL,
    besitzer INTEGER NOT NULL REFERENCES akteur(id),
    ort TEXT NOT NULL CHECK(ort IN ('tasche','angelegt','lager','auktion','post','entnommen')),
    bezug INTEGER NOT NULL DEFAULT 0, gesperrt INTEGER NOT NULL DEFAULT 0 CHECK(gesperrt IN (0,1)),
    zustand INTEGER NOT NULL DEFAULT 1000 CHECK(zustand BETWEEN 0 AND 1000));
CREATE INDEX IF NOT EXISTS stueckbesitz ON stueck(besitzer,ort);
CREATE TABLE IF NOT EXISTS stueckweg (
    stueck INTEGER NOT NULL REFERENCES stueck(id), folge INTEGER NOT NULL,
    beleg INTEGER NOT NULL REFERENCES beleg(id), besitzer INTEGER NOT NULL, ort TEXT NOT NULL,
    PRIMARY KEY(stueck,folge));
CREATE TABLE IF NOT EXISTS kasse (name TEXT PRIMARY KEY, gold INTEGER NOT NULL CHECK(gold>=0));
CREATE TABLE IF NOT EXISTS webauftrag (
    kennung TEXT PRIMARY KEY, konto TEXT NOT NULL, anfrage TEXT NOT NULL,
    ergebnis TEXT NOT NULL, zeit INTEGER NOT NULL);
"""
TABELLEN = ["zuordnung", "kopplung", "lager", "warensperre", "stueck", "stueckweg", "kasse", "webauftrag"]
ZAEHLER = []  # Weitere Module melden hier, welche Münzen und Waren sie verwahren.


def anlegen(db, schema=SCHEMA):
    # Alles mit IF NOT EXISTS: ältere Welten bekommen die Tabellen beim ersten Start dazu.
    db.executescript(schema)
    if schema is SCHEMA and "zustand" not in spalten(db):  # Welten von vor der Haltbarkeit (O140): Jedes Stück beginnt voll.
        db.execute(f"ALTER TABLE stueck ADD COLUMN zustand INTEGER NOT NULL DEFAULT {VOLL} CHECK(zustand BETWEEN 0 AND {VOLL})")


def spalten(db):
    return {r[1] for r in db.execute("PRAGMA table_info(stueck)")}


def vorher_sichern(pfad):
    """Vor dem ersten Start mit Haltbarkeit eine Kopie der Weltdatei daneben legen. Gibt ihren Namen zurück, sonst None.

    Scheitert die Kopie, startet der Dienst nicht, und die Datei bleibt unverändert.
    """
    with closing(sqlite3.connect(pfad)) as db:
        if not db.execute("SELECT 1 FROM sqlite_master WHERE name='akteur'").fetchone() or "zustand" in spalten(db):
            return None
        ziel = f"{pfad}.vor-haltbarkeit-{int(time.time())}"
        with closing(sqlite3.connect(ziel)) as kopie:
            db.backup(kopie)
            pruefe(kopie.execute("PRAGMA integrity_check").fetchone()[0]=="ok", "Die Sicherung vor der Umstellung ist beschädigt.")
    return ziel


def vorhanden(db):
    import auktion, beute, geschichte, lieferketten, muehle, verwaltung  # noqa: F401  Melden ihre Tabellen an; so rechnet jeder Prozess gleich.
    da = {n for n, in db.execute("SELECT name FROM sqlite_master WHERE type='table'")}
    return [t for t in TABELLEN if t in da]


def zaehlen(db, zaehle):
    """Zusatz zu Speicher.besitzsummen. Fehlende Tabellen (alte Sicherung) zählen null."""
    da = set(vorhanden(db))
    if "lager" in da:
        for ware, menge in db.execute("SELECT ware,sum(menge) FROM lager GROUP BY ware"):
            zaehle({ware:menge})
    if "kasse" in da:
        for gold, in db.execute("SELECT gold FROM kasse"):
            zaehle({"gold":gold})
    for z in ZAEHLER:
        z(db, da, zaehle)


def bezeichnung(vorlage):
    return VORLAGEN[vorlage][0]


class Buchung:
    """Alles oder nichts. Gearbeitet wird auf Kopien; erst nach dem Festschreiben sieht die Welt sie.

    Ein Fehler mitten in der Buchung hinterlässt deshalb weder in SQLite noch im Speicher eine Spur.
    """
    def __init__(self, w):
        self.w = w
        self.db = w.buch.db
        self.kopien = {}
        self.wege = []
        self.erledigt = []

    def __enter__(self):
        pruefe(not self.w.gesperrt, "Die Welt wird gerade geprüft. Bitte später erneut versuchen.")
        assert not self.db.in_transaction
        self.db.execute("BEGIN IMMEDIATE")
        return self

    def __exit__(self, art, fehler, spur):
        if art is None:
            try:
                self.w.uhr_sichern()
                self.w.buch.sichern(self.kopien.values())
                self.db.execute("COMMIT")
            except BaseException:
                if self.db.in_transaction:
                    self.db.execute("ROLLBACK")
                raise
            for i, k in self.kopien.items():
                h = self.w.held.get(i)
                if h is not None:
                    h.gold, h.beutel, h.zustand = k.gold, k.beutel, k.zustand
                    self.w.aenderung.add(i)
            for f in self.erledigt:
                f()
        elif self.db.in_transaction:
            self.db.execute("ROLLBACK")
        return False

    def held(self, i):
        if i not in self.kopien:
            h = self.w.held.get(i) or self.w.buch._konto(i)
            k = copy.copy(h)
            k.beutel, k.zustand = dict(h.beutel), list(h.zustand)
            self.kopien[i] = k
        return self.kopien[i]

    def gold(self, held, n):
        h = self.held(held)
        pruefe(h.gold+n>=0, f"Nicht genug Münzen. {h.name} hat {h.gold}, nötig sind {-n}.")
        h.gold += n

    def kasse(self, name, n):
        self.db.execute("INSERT INTO kasse VALUES(?,?) ON CONFLICT(name) DO UPDATE SET gold=gold+excluded.gold", (name, n))

    # Waren
    def ware(self, held, ort, ware, n):
        pruefe(type(ware) is str and ware in WAREN, "Unbekannte Ware.")
        if ort=="tasche":
            h = self.held(held)
            neu = h.beutel.get(ware, 0)+n
            pruefe(neu>=0, f"So viel {WARENNAME[ware]} ist nicht in der Tasche.")
            h.beutel[ware] = neu
            if not neu:
                del h.beutel[ware]
            pruefe(n<0 or ladung(h.beutel)<=TRAGLAST, "Die Tasche ist zu voll. Mach Platz oder nimm das Lager.")
            return
        pruefe(ort=="lager", "Unbekannter Lagerort.")
        r = self.db.execute("SELECT menge FROM lager WHERE held=? AND ware=?", (held, ware)).fetchone()
        neu = (r[0] if r else 0)+n
        pruefe(neu>=0, f"So viel {WARENNAME[ware]} liegt nicht im Lager.")
        if neu:
            self.db.execute("INSERT INTO lager VALUES(?,?,?) ON CONFLICT(held,ware) DO UPDATE SET menge=excluded.menge", (held, ware, neu))
        else:
            self.db.execute("DELETE FROM lager WHERE held=? AND ware=?", (held, ware))
        pruefe(n<0 or lagerlast(self.db, held)<=LAGERLAST, "Das Lager ist voll.")

    def ware_frei(self, held, ware):
        pruefe(not self.db.execute("SELECT 1 FROM warensperre WHERE held=? AND ware=?", (held, ware)).fetchone(),
               f"{WARENNAME.get(ware, 'Diese Ware')} ist gesperrt. Erst entsperren, dann weggeben.")

    # Einzelstücke
    def stueck(self, i, held, orte=("tasche", "lager")):
        s = self.db.execute("SELECT * FROM stueck WHERE id=?", (zahl(i),)).fetchone()
        pruefe(s and s["besitzer"]==held and s["ort"] in orte, "Dieses Stück liegt nicht mehr dort.")
        return s

    def legen(self, i, besitzer, ort, bezug=0, gesperrt=0):
        if ort=="tasche":
            pruefe(anzahl(self.db, besitzer, "tasche")<TASCHENPLAETZE, "In der Tasche ist kein Platz mehr für ein Stück.")
        if ort=="lager":
            pruefe(anzahl(self.db, besitzer, "lager")<LAGERPLAETZE, "Im Lager ist kein Platz mehr für ein Stück.")
        a = self.db.execute("UPDATE stueck SET besitzer=?,ort=?,bezug=?,gesperrt=? WHERE id=?",
                            (besitzer, ort, bezug, gesperrt, i))
        assert a.rowcount==1
        self.wege.append((i, besitzer, ort))

    def beleg(self, held, typ, details, meldungen=None, nr=None):
        """Ein Beleg je Vorgang. Webvorgänge zählen abwärts und stören die Befehlsfolge des Spiels nicht."""
        h = self.held(held)
        b = self.w.buch._korrektur(h, typ, details) if nr is None else self.w.buch.belegen(h, typ, details, nr)
        self.w.buch.quittieren(b, [], meldungen or {})
        for i, besitzer, ort in self.wege:
            self.db.execute("""INSERT INTO stueckweg VALUES(?,(SELECT coalesce(max(folge),0)+1 FROM stueckweg WHERE stueck=?),?,?,?)""",
                            (i, i, b, besitzer, ort))
        self.wege.clear()
        return b


def lagerlast(db, held):
    return sum(WAREN[w]*n for w, n in db.execute("SELECT ware,menge FROM lager WHERE held=?", (held,)))


def anzahl(db, held, ort):
    return db.execute("SELECT count(*) FROM stueck WHERE besitzer=? AND ort=?", (held, ort)).fetchone()[0]


def gegenstandsstufe(guete, stufe):
    """Dieselbe Zahl wie Fund.Gegenstandsstufe im Spiel (Spiel/Gegenstandsstufe.cs), hier ohne Verstärkung. Berechnet, nie gespeichert."""
    return int(10*(1.74+.54*guete+.418*(stufe-1))+.5)


def stueckbild(s):
    name, fach, satz = VORLAGEN[s["vorlage"]]
    return dict(id=s["id"], vorlage=s["vorlage"], name=name, fach=FAECHER[fach], satz=SAETZE[satz], guete=s["guete"],
                seltenheit=SELTENHEIT[s["guete"]], stufe=s["stufe"], gegenstandsstufe=gegenstandsstufe(s["guete"], s["stufe"]), ort=s["ort"], gesperrt=bool(s["gesperrt"]),
                zustand=prozent(s["zustand"]))


def ruhig(w, held):
    """Im Kampf, im Duell und bei offenem Tausch bleibt der Besitz, wo er ist."""
    h = w.held.get(held)
    if h is None:
        return None
    pruefe(h.hp>0, f"{h.name} liegt am Boden. Erst zurückkehren.")
    bedroht = any(abstand(e, h)<=13. for m in w.module for e in getattr(m, "menge", {}).values())
    pruefe(not h.duel and w.heute>=h.bereit and not bedroht,
           f"{h.name} ist gerade im Kampf. Gleich noch einmal versuchen.")
    pruefe(h.id not in w.handel, f"{h.name} hat einen Tausch offen. Erst abschließen oder abbrechen.")
    return h


def einmal(b, kennung, konto, anfrage, tu):
    """Dieselbe Kennung bucht nie zweimal. Die Wiederholung bekommt die gespeicherte Antwort."""
    inhalt = digest(text(anfrage))
    r = b.db.execute("SELECT konto,anfrage,ergebnis FROM webauftrag WHERE kennung=?", (kennung,)).fetchone()
    if r:
        pruefe(r[0]==konto and r[1]==inhalt, "Diese Bestätigung wurde schon für einen anderen Vorgang benutzt. Bitte die Seite neu laden.")
        return json.loads(r[2])
    ergebnis = tu()
    b.db.execute("INSERT INTO webauftrag VALUES(?,?,?,?,?)", (kennung, konto, inhalt, text(ergebnis), int(time.time())))
    return ergebnis
