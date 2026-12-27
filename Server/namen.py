"""Einmalige Namen (O36): Figuren und Gilden je einmal auf dem ganzen Server, Gefährten frei.

Gegründete Orte benutzen dieselbe Regel (`zulaessig`, `aehnlich`), eindeutig sind sie unter den Orten (`orte.py`).
Ihre alten Namen ruhen in `ortsruhe`; `ort` ist 0, sobald es den Ort nicht mehr gibt, denn seine Nummer wird neu vergeben.

Jeder Name belegt seine Formen in der Tabelle `name`. Der Schlüssel (art, form) entscheidet, auch bei gleichzeitigen Anfragen.
"""
from __future__ import annotations
import re
import sqlite3
import unicodedata
from kern import Halt, name_von, pruefe

RUHE = 30*86400        # Startwert
SCHEMA = """
CREATE TABLE IF NOT EXISTS name (
    art TEXT NOT NULL CHECK(art IN ('figur','gilde')), form TEXT NOT NULL, kennung INTEGER NOT NULL, bis INTEGER, PRIMARY KEY(art,form));
CREATE INDEX IF NOT EXISTS nametraeger ON name(art,kennung);
CREATE TABLE IF NOT EXISTS ortsruhe (form TEXT PRIMARY KEY, ort INTEGER NOT NULL, bis INTEGER NOT NULL);
"""
SONDER = {"ß":"ss", "æ":"ae", "œ":"oe", "ø":"o", "ł":"l", "đ":"d", "ð":"d", "þ":"th", "ı":"i", "ŋ":"n", "ħ":"h", "ĸ":"k", "ſ":"s"}
PERSONEN = ("Seraphine", "Lyra", "Aurelia", "Falk", "Jorin", "Bram", "Vesper", "Pip", "Odo",
            "Hadwig", "Hedda", "Maren", "Mechthild", "Ottilie", "Volkmar", "Wieland")      # Ausbilder; test_leitung.py vergleicht mit dem Spiel
# Einmalige Gegner. Gewöhnliche Arten bleiben als Namen frei.
BOSSE = ("Glutpanzer", "Nebelflügel", "Kronenhirsch", "Mühlwächter", "Radwächter Molk", "Molk", "Hornbläserin Quell", "Alte Schere", "Wehrsängerin",
         "Yllis", "Knarz", "Nerissa", "Glaswyrm", "Goldschere", "Schlackenfürst", "Hüter des Grats", "Tiefenwacht", "Archivar der Leere")
# Zählen nicht mit, wenn daneben nur noch ein gesperrter Name steht: „Müller Odo“, „Meister Falk“, „Lyra die Alte“.
ANREDE = ("der", "die", "das", "Herr", "Frau", "Meister", "Meisterin", "alte", "alter", "Müller", "Schmied", "Schmiedin", "Ausbilder", "Ausbilderin",
          "Glockenmeister", "Sodmeisterin", "Dachläuferin", "Fiedlerin")
ZIFFER = str.maketrans("258", "zsb")  # Sehen aus wie Z, S und B.
# Ganze Namen, auch mit angehängter Zahl.
TEAM = ("Admin", "Mod", "Moderator", "Support", "System", "Server", "Team", "GM", "Spielleiter")
# Überall im Namen verboten.
TEAMTEIL = ("Administrator", "Moderation", "Spielleitung", "Gamemaster", "Aschflut")
# Wortweise geprüft, damit harmlose Namen mit gleichem Anfang frei bleiben.
WORT = ("Arsch", "Fotze", "Fick", "Ficker", "Hure", "Nutte", "Sau", "Schwanz", "Pisser", "Spast", "Kanake", "Neger", "Nazi", "Hitler",
        "Fuck", "Fucker", "Cunt", "Bitch", "Slut", "Whore", "Rape", "Nigger", "Nigga", "Faggot", "Dick", "Cock", "Heil", "SS", "Mongo")
TEIL = ("Arschloch", "Hurensohn", "Wichser", "Missgeburt", "Schlampe", "Kinderficker", "Vergewaltig", "Motherfuck", "Nigger", "Hitler",
        "Himmler", "Goebbels", "Siegheil", "Judensau", "Schwuchtel", "Asshole", "Pedophil", "Behindert")


def _grund(s, gross):
    """Nur lateinische Buchstaben ohne Zeichen darüber. Alles andere ist nicht erlaubt."""
    aus = []
    for c in s:
        if c in " '-":
            continue
        # Großes I und die Ziffer 1 sehen aus wie ein kleines L.
        c = "l" if c=="1" or gross and c=="I" else "o" if c=="0" else c.lower()
        for d in SONDER.get(c) or unicodedata.normalize("NFKD", c):
            if unicodedata.combining(d):
                continue
            pruefe(d.isascii() and d.isalnum(), "Nur lateinische Buchstaben, Ziffern, Leerzeichen, Bindestrich und Apostroph.")
            aus.append(d)
    return "".join(aus)


def formen(name):
    """Eine Form nach dem Klang der Buchstaben, eine nach dem Aussehen. Stimmt eine überein, gilt der Name als gleich."""
    return {_grund(name, False), _grund(name, True).replace("rn", "m").replace("vv", "w").translate(ZIFFER)}


def _hart(s):
    """Für die Sperrliste zusätzlich Zahlen als Buchstaben und Doppelungen."""
    s = _grund(s, False).translate(str.maketrans("3457", "east")).replace("l", "i").replace("j", "i")
    return re.sub(r"(.)\1+", r"\1", s)


HART = {k:tuple(_hart(x) for x in v) for k, v in dict(team=TEAM, teamteil=TEAMTEIL, wort=WORT, teil=TEIL).items()}
GEHEIM = frozenset(f for p in PERSONEN+BOSSE for f in formen(p))
BEIWORT = frozenset(f for p in ANREDE for f in formen(p))


def gesperrt(name):
    kern = "".join(w for w in re.split(r"[ '-]+", name) if not formen(w) & BEIWORT)
    if (formen(name) | formen(kern)) & GEHEIM:
        return "Dieser Name gehört einer Figur der Geschichte."
    ganz = _hart(name)
    ohne = _hart(re.sub(r"[\d ]+$", "", name))
    if {ganz, ohne} & set(HART["team"]) or any(t in ganz for t in HART["teamteil"]):
        return "Dieser Name ist der Spielleitung vorbehalten."
    worte = {_hart(w) for w in re.split(r"[ '-]", name)} | {ganz, ohne}
    if worte & set(HART["wort"]) or any(t in ganz for t in HART["teil"]):
        return "Dieser Name ist nicht erlaubt."
    return None


def zulaessig(name):
    """Die eine Regel für Figuren, Gilden und gegründete Orte. Gibt den bereinigten Namen zurück oder nennt den Grund."""
    name = name_von(name)
    pruefe(min(map(len, formen(name)))>=2, "Der Name braucht mindestens zwei Zeichen.")
    g = gesperrt(name)
    pruefe(not g, g)
    return name


def mangel(name):
    """Der Grund, warum ein vorhandener Name heute nicht mehr ginge, sonst nichts."""
    try:
        zulaessig(name)
    except Halt as e:
        return str(e)


def aehnlich(neu, alt):
    """`alt` darf ein Altname sein, der die heutige Regel nicht erfüllt."""
    try:
        return bool(formen(neu) & formen(alt))
    except Halt:
        return neu.casefold()==alt.casefold()


class Namen:
    def __init__(self, db, uhr):
        self.db, self.uhr = db, uhr
        db.executescript(SCHEMA)
        with db:
            # Auch bekannte Figuren: Kommt eine Regel dazu, bekommen sie die neuen Formen. Entfernte ohne Namen bleiben namenlos.
            for i, n, weg in db.execute("""SELECT id,json_extract(daten,'$.name'),id IN (SELECT held FROM entfernt) AS weg FROM akteur
                    WHERE NOT weg OR name NOT LIKE '#%' AND id NOT IN (SELECT kennung FROM name WHERE art='figur') ORDER BY id""").fetchall():
                try:
                    f = formen(n)
                except Halt:
                    f = set()
                # Wer schon da ist, behält seinen Namen. Die Marke zeigt das auch, wenn ein anderer dieselbe Form trägt.
                db.executemany("INSERT OR IGNORE INTO name VALUES('figur',?,?,?)", ((x, i, uhr()+RUHE if weg else None) for x in sorted(f)+["#"+str(i)]))

    def pruefen(self, name, art="figur", kennung=0):
        """Gibt den bereinigten Namen zurück oder nennt den Grund, warum er nicht geht."""
        name = zulaessig(name)
        for x in sorted(formen(name)):
            r = self.db.execute("SELECT kennung,bis FROM name WHERE art=? AND form=?", (art, x)).fetchone()
            if r and r[0]!=kennung and (r[1] is None or r[1]>self.uhr()):
                pruefe(r[1] is not None, "Dieser oder ein sehr ähnlicher Name ist schon vergeben.")
                pruefe(False, "Dieser Name ruht noch und ist erst später wieder frei.")
        return name

    def frage(self, name, art="figur"):
        if art not in ("figur", "gilde"):
            return dict(frei=False, grund="Unbekannte Anfrage.")
        try:
            self.pruefen(name, art)
        except Halt as e:
            return dict(frei=False, grund=str(e))
        return dict(frei=True, grund="")

    def belegen(self, name, kennung, art="figur"):
        """Innerhalb einer Buchung. Der Schlüssel der Tabelle entscheidet, nicht die Prüfung davor."""
        name = self.pruefen(name, art, kennung)
        self.db.execute("DELETE FROM name WHERE art=? AND form LIKE '#%' AND kennung=?", (art, kennung))
        for x in sorted(formen(name)):
            self.db.execute("DELETE FROM name WHERE art=? AND form=? AND (kennung=? OR bis<=?)", (art, x, kennung, self.uhr()))
            try:
                self.db.execute("INSERT INTO name VALUES(?,?,?,NULL)", (art, x, kennung))
            except sqlite3.IntegrityError:
                raise Halt("Dieser oder ein sehr ähnlicher Name ist schon vergeben.") from None
        return name

    def ruhen(self, kennung, art="figur"):
        """Umbenannt oder entfernt: Der bisherige Name bleibt 30 Tage frei von anderen."""
        self.db.execute("UPDATE name SET bis=? WHERE art=? AND kennung=? AND bis IS NULL", (self.uhr()+RUHE, art, kennung))

    def ort_ruhen(self, ort, name, weg=False):
        """In der Buchung, die den Ort umbenennt oder (`weg`) auflöst."""
        try:
            f = formen(name)
        except Halt:         # Altname, den heute ohnehin niemand mehr wählen darf
            f = ()
        if weg:
            self.db.execute("UPDATE ortsruhe SET ort=0 WHERE ort=?", (ort,))
        self.db.executemany("INSERT OR REPLACE INTO ortsruhe VALUES(?,?,?)", ((x, 0 if weg else ort, self.uhr()+RUHE) for x in sorted(f)))

    def ort_frei(self, name, ort=0):
        """`ort` darf zu seinem eigenen früheren Namen zurück."""
        for x in formen(name):
            r = self.db.execute("SELECT ort FROM ortsruhe WHERE form=? AND bis>?", (x, self.uhr())).fetchone()
            pruefe(not r or ort and r[0]==ort, "Dieser Name ruht noch und ist erst später wieder frei.")

    def hat(self, kennung, art="figur"):
        return bool(self.db.execute("SELECT 1 FROM name WHERE art=? AND kennung=? AND bis IS NULL", (art, kennung)).fetchone())

    def aufraeumen(self):
        """Nach der Ruhe gibt auch eine entfernte Figur ihren Namen her. Ihre Daten bleiben unberührt."""
        t = self.uhr()
        with self.db:
            self.db.execute("""UPDATE akteur SET name='#'||id WHERE id IN (SELECT held FROM entfernt) AND name NOT LIKE '#%'
                               AND id IN (SELECT kennung FROM name WHERE art='figur' AND bis<=?)
                               AND id NOT IN (SELECT kennung FROM name WHERE art='figur' AND (bis IS NULL OR bis>?))""", (t, t))
            self.db.execute("DELETE FROM name WHERE bis<=?", (t,))
            self.db.execute("DELETE FROM ortsruhe WHERE bis<=?", (t,))
