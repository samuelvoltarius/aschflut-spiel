"""Lieferketten der Zuflucht: ein Dorf, eine Lage, für alle dieselbe. Störung, Knappheit und Auftrag entstehen einmal.

Der ganze Zustand liegt in SQLite, im Speicher steht nichts. Eine Weltstunde und jede Handlung einer Figur sind je eine
Buchung. Der Lohn liegt vom Aushang bis zum Schluss in der Treuhandkasse; was übrig bleibt, geht an die Dorfkasse zurück.
Neue Betriebe, Fuhren, Störungen oder Aufträge brauchen nur eine Zeile in den Tafeln. Vorbild im Spiel: Spiel/Ortskette.cs,
Kettenauftrag.cs, Betriebsschaden.cs, Stoerungen.cs.
"""
from __future__ import annotations
from dataclasses import dataclass, field
import math
import random

import besitz
from besitz import Buchung, WARENNAME
from beute import AUFTRAG_EP
from kern import TAG_US, TRAGLAST, WAREN, pruefe, zahl

STUNDE = TAG_US//24
NAME = {**WARENNAME, "kohle":"Holzkohle", "eisen":"Eisen", "werkzeug":"Werkzeug", "mehl":"Mehl", "brot":"Brot", "rinde":"Rinde"}
BASIS = {"holz":3, "korn":4, "erz":5, "kohle":9, "eisen":38, "werkzeug":52, "mehl":8, "brot":9,
         "honig":14, "wachs":10, "fell":10, "rinde":2, "leder":18}  # Spiel/Warenbuch.cs


@dataclass(frozen=True)
class Betrieb:
    titel: str
    x: float
    z: float
    gibt: tuple          # (Ware, Menge)
    stunden: int         # Dauer eines Arbeitsgangs
    halde: int           # darüber wird nicht weiter gearbeitet
    vorrat: dict         # Bestand einer neuen Welt
    braucht: dict = field(default_factory=dict)
    geraet: str = ""     # Störungsart, die den Betrieb anhält
    werkzeug: bool = False
    dazu: dict = field(default_factory=dict)   # Nebenprodukt je Arbeitsgang: Ware -> (Menge, Halde)
    hilft: tuple = ()    # Waren, die nur helfen. Ohne sie läuft der Betrieb weiter.


IMKER_X, IMKER_Z, GERBER_X, GERBER_Z = 51, 40, -44, 72
BETRIEBE = {
    "forst": Betrieb("Holzplatz im Kohlenwald", -32, 31, ("holz", 3), 2, 24, dict(holz=20, werkzeug=2, rinde=4, fell=1), werkzeug=True, dazu=dict(rinde=(1, 8))),
    "meiler": Betrieb("Kohlenmeiler", -60, 88, ("kohle", 2), 4, 10, dict(holz=12, kohle=6), dict(holz=4)),
    "grube": Betrieb("Erzgrube am Schwarzen Hammer", -78, 12, ("erz", 2), 2, 18, dict(erz=12, werkzeug=2, wachs=1), geraet="haspel", werkzeug=True, hilft=("wachs",)),
    "ofen": Betrieb("Schmelzwerk am roten Kessel", -126, -25, ("eisen", 1), 5, 6, dict(erz=9, kohle=6, eisen=2), dict(erz=3, kohle=2), geraet="balg"),
    "schmiede": Betrieb("Schmiede der Zuflucht", 0, 54, ("werkzeug", 1), 7, 4, dict(eisen=2, holz=4, werkzeug=2), dict(eisen=1, holz=1)),
    "acker": Betrieb("Acker am Wisperhain", 33, 32, ("korn", 3), 3, 40, dict(korn=30, werkzeug=2), werkzeug=True),
    "muehle": Betrieb("Windmühle", 80, 14, ("mehl", 2), 3, 10, dict(korn=9, mehl=4), dict(korn=3), geraet="mahlwerk"),
    "backhaus": Betrieb("Backhaus der Zuflucht", 21, 51, ("brot", 3), 3, 36, dict(mehl=6, holz=6, brot=24), dict(mehl=2, holz=1)),
    "imkerei": Betrieb("Imkerei am Hain", IMKER_X, IMKER_Z, ("honig", 2), 3, 12, dict(honig=4, wachs=2), geraet="beute", dazu=dict(wachs=(1, 8))),
    "gerberei": Betrieb("Gerberei der Zuflucht", GERBER_X, GERBER_Z, ("leder", 2), 4, 8, dict(leder=4, fell=1, rinde=2), dict(fell=1, rinde=1)),
}
# von, Ware, an, Sollbestand, größte Fuhre je Stunde, Störungen auf dem Weg
FUHREN = (
    ("forst", "holz", "backhaus", 8, 4, ("baum",)), ("forst", "holz", "schmiede", 4, 2, ("baum",)), ("forst", "holz", "meiler", 16, 6, ("baum",)),
    ("meiler", "kohle", "ofen", 6, 3, ()), ("grube", "erz", "ofen", 9, 4, ()), ("ofen", "eisen", "schmiede", 3, 1, ()),
    ("schmiede", "werkzeug", "forst", 2, 1, ()), ("schmiede", "werkzeug", "grube", 2, 1, ()), ("schmiede", "werkzeug", "acker", 2, 1, ()),
    ("acker", "korn", "muehle", 12, 4, ("steg",)), ("muehle", "mehl", "backhaus", 8, 3, ("steg",)),
    ("imkerei", "wachs", "grube", 2, 1, ()), ("forst", "fell", "gerberei", 2, 1, ("baum",)), ("forst", "rinde", "gerberei", 3, 2, ("baum",)),
)


@dataclass(frozen=True)
class Stoerungsart:
    titel: str
    ursache: str
    folge: str
    x: float
    z: float
    material: tuple      # (Ware, Menge): gründliche Reparatur
    arbeit: int          # Handgriffe mit Material; ohne Material doppelt so viele, dann nur notdürftig
    wetter: str = ""     # entsteht nur bei diesem Wetter
    speicher: str = ""   # Mäuse in diesem Betrieb: entsteht nur, wenn dort die Katze fehlt


STOERUNGEN = {
    "baum": Stoerungsart("Baum auf dem Westweg", "Der Regen hat eine Fichte entwurzelt.", "Kein Holz kommt aus dem Kohlenwald.", -21, 51, ("holz", 2), 6, "regen"),
    "steg": Stoerungsart("Nebelsteg beschädigt", "Das Hochwasser hat Bohlen aus dem Steg gerissen.", "Korn und Mehl bleiben liegen.", 48, 10, ("holz", 8), 6, "regen"),
    "haspel": Stoerungsart("Haspel gebrochen", "Die Haspel der Erzgrube ist verschlissen.", "Die Grube fördert kein Erz.", -78, 12, ("holz", 2), 5),
    "balg": Stoerungsart("Blasebalg gerissen", "Der Blasebalg im Schmelzwerk ist durchgescheuert.", "Das Schmelzwerk gibt kein Eisen.", -126, -25, ("holz", 2), 5),
    "mahlwerk": Stoerungsart("Mahlwerk verkeilt", "Ein Zahnrad der Windmühle ist gesprungen.", "Die Mühle gibt kein Mehl.", 80, 14, ("holz", 3), 5),
    "beute": Stoerungsart("Klotzbeute geborsten", "Der Stamm einer Klotzbeute ist aufgerissen.", "Der Imker schneidet keine Waben.", IMKER_X, IMKER_Z, ("holz", 2), 5),
}
# Speicher: was für den nächsten Arbeitsgang in dichten Truhen steht. Daran kommen Mäuse nicht, also verhungert niemand.
SPEICHER = {"acker": dict(korn=6), "muehle": dict(korn=3, mehl=2), "backhaus": dict(mehl=2)}
for _o, _wo in (("acker", "im Kornspeicher"), ("muehle", "in der Mühle"), ("backhaus", "im Backhaus")):
    STOERUNGEN["maeuse."+_o] = Stoerungsart("Mäuse "+_wo, "Dort lebt keine Katze mehr.", "Korn und Mehl verderben.", BETRIEBE[_o].x, BETRIEBE[_o].z,
                                            ("holz", 2), 5, speicher=_o)
KATZE_FORT = 1/(30*24)   # je Stunde und Speicher
BEFALL_AB, BEFALL_AUF, AUSHANG = 33, 10, 350   # Tausendstel je Stunde mit und ohne Katze; ab hier wird Hilfe gesucht
FRASS = .03              # Anteil des erreichbaren Vorrats je Stunde bei vollem Befall
HOECHSTENS = 2           # gleichzeitig offene Störungen
RUHEZEIT = 48            # Stunden nach dem Ende der letzten, ehe eine neue entstehen darf
CHANCE = .04             # je Stunde danach
SELBSTHILFE = 72         # Stunden, dann flickt das Dorf notdürftig
NOTDUERFTIG = 24         # um so viele Stunden kürzer ist die Ruhe nach einer Notlösung
EIGENHILFE = 36          # Stunden (4,5 Minuten), die eine Reparatur zuerst den Spielern gehört. Danach kauft das Dorf Material und richtet es.
RICHTEN = 2              # Handgriffe der Dorfleute je Stunde
MATERIALQUELLE = "forst" # Alles Reparaturmaterial ist Holz.
GRIFFLOHN, GRIFFPAUSE = 1, 5.

# Betrieb, Ware, ab wann genug, Menge des Auftrags. Was Figuren nicht tragen können (nicht in WAREN), bringen nur die Dorfleute.
NOT = (("meiler", "holz", 4, 12), ("ofen", "erz", 3, 9), ("schmiede", "holz", 1, 4), ("muehle", "korn", 3, 12), ("backhaus", "holz", 1, 6),
       ("backhaus", "mehl", 2, 6), ("gerberei", "fell", 1, 3), ("gerberei", "rinde", 1, 4))
ERST_AB = {"gerberei":2}  # Hier fehlt erst etwas, wenn von der eigenen Ware höchstens so viel übrig ist.
# Imker und Gerber, Zahlen aus Spiel/Zeidelgerber.cs. Tracht in Hundertsteln je Stunde; es regnet hier jeden Nachmittag, darum mehr als dort.
WABEN, WABEN_MAX, WINTERFUTTER, WABE_JE_GANG, TRACHT = 800, 2600, 600, 300, 20
TRACHTZEIT = (80, 100, 40, 0)   # Prozent: Frühling, Sommer, Herbst, Winter
STARTTAG, ZEITTAGE = 28, 12     # Spiel/Weltzeit.cs
SCHLINGEN, HAUT_MAX = 48, 3     # alle so viele Stunden eine Haut, höchstens so viele beim Holzfäller
SCHUHTAGE, LEDER_REST, SCHUHGELD, HONIGTAGE = 14, 2, 50, 3
WARTEZEIT, FRIST, AUFTRAEGE = 24, 72, 3
NAHE = 8.
ESSEN = 2                # alle so viele Stunden ein Brot
UMLAND, KASSENZIEL = 2, 600   # Münzen je überzähligem Brot, solange die Dorfkasse darunter liegt
KASSE, TREUHAND = "dorf", "dorftreuhand"
# Geldumlauf je Tag, Zahlen aus Spiel/Kornkette.cs KetteUmlauf: Über REICH geht ein Drittel an die Dorfkasse. Sie bezahlt Leuten unter ARM Dorfdienst.
REICH, ARM, DIENSTLOHN, STUNDENLOHN, NOTGROSCHEN = 130, 90, 24, 12, 20
GRUNDVERSORGER = ("muehle", "backhaus")   # Reicht ihr Geld nicht für Rohware, legt die Dorfkasse zu.
UEBERSTUNDEN = (18, 19, 20)               # Diese Stunden zählen doppelt, wenn die eigene Ware knapp ist und niemand hungert.
BILLIG, TEUER, KNAPP = 80, 130, 150   # Prozent, wie Ortswirtschaft.Preis und KetteKnapp
# Dorfleute, die Aufträge selbst erledigen: zu Fuß, also auch dort, wo kein Karren durchkommt.
LEUTE = "dorfleute"      # ihre Kasse: Lohn hinein, Brotgeld hinaus
VORRANG = 12             # Stunden, die ein Auftrag zuerst den Spielern gehört
TRAEGER, LAST = 2, 6     # zugleich unterwegs, Stück je Gang
TEMPO, UMWEG = 1.3, 1.3  # m/s wie KettenRegel.Tempo; Weg gegen Luftlinie

SCHEMA = """
CREATE TABLE IF NOT EXISTS kettenlager (ort TEXT NOT NULL, ware TEXT NOT NULL, menge INTEGER NOT NULL CHECK(menge>=0), PRIMARY KEY(ort,ware));
CREATE TABLE IF NOT EXISTS kettenwert (name TEXT PRIMARY KEY, wert INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS kettenstoerung (
    id INTEGER PRIMARY KEY AUTOINCREMENT, art TEXT NOT NULL, seit INTEGER NOT NULL, bis INTEGER,
    geliefert INTEGER NOT NULL DEFAULT 0, geleistet INTEGER NOT NULL DEFAULT 0, rest INTEGER NOT NULL CHECK(rest>=0), ende TEXT);
CREATE UNIQUE INDEX IF NOT EXISTS eine_stoerung ON kettenstoerung(art) WHERE bis IS NULL;
CREATE TABLE IF NOT EXISTS kettenauftrag (
    id INTEGER PRIMARY KEY AUTOINCREMENT, ort TEXT NOT NULL, ware TEXT NOT NULL, menge INTEGER NOT NULL CHECK(menge>0),
    geliefert INTEGER NOT NULL DEFAULT 0 CHECK(geliefert BETWEEN 0 AND menge), preis INTEGER NOT NULL CHECK(preis>0),
    rest INTEGER NOT NULL CHECK(rest>=0), seit INTEGER NOT NULL, frist INTEGER NOT NULL, grund TEXT NOT NULL, ende TEXT);
CREATE UNIQUE INDEX IF NOT EXISTS ein_auftrag ON kettenauftrag(ort,ware) WHERE ende IS NULL;
CREATE TABLE IF NOT EXISTS kettenbeitrag (
    art TEXT NOT NULL CHECK(art IN ('auftrag','stoerung')), nummer INTEGER NOT NULL, held INTEGER NOT NULL REFERENCES akteur(id),
    menge INTEGER NOT NULL, gold INTEGER NOT NULL, PRIMARY KEY(art,nummer,held));
CREATE TABLE IF NOT EXISTS kettentraeger (
    id INTEGER PRIMARY KEY AUTOINCREMENT, auftrag INTEGER NOT NULL, von TEXT NOT NULL, an TEXT NOT NULL, ware TEXT NOT NULL,
    menge INTEGER NOT NULL CHECK(menge>=0), ankunft INTEGER NOT NULL, heim INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS kettennachricht (id INTEGER PRIMARY KEY AUTOINCREMENT, stunde INTEGER NOT NULL, text TEXT NOT NULL);
"""
besitz.TABELLEN += ["kettenlager", "kettenwert", "kettenstoerung", "kettenauftrag", "kettenbeitrag", "kettentraeger", "kettennachricht"]


def konto(ort):
    """Name der Kasse eines Betriebs."""
    return "betrieb."+ort


def zahler(art):
    """Wem die Störung schadet, der bezahlt. Wege sind Sache der Dorfkasse."""
    return STOERUNGEN[art].speicher or next((o for o, b in BETRIEBE.items() if b.geraet==art), "")


def stueckpreis(ware):
    """Was das Dorf für Reparaturmaterial zahlt."""
    return math.ceil(BASIS.get(ware, 7)*1.2)


def sollbestand(ware):
    """Volle Halde beim Erzeuger und volle Vorräte bei allen Abnehmern."""
    return max(2, sum(b.halde for b in BETRIEBE.values() if b.gibt[0]==ware)+sum(b.dazu[ware][1] for b in BETRIEBE.values() if ware in b.dazu)
               +(HAUT_MAX if ware=="fell" else 0)+sum(f[3] for f in FUHREN if f[1]==ware))


def jahreszeit(t):
    """0 Frühling bis 3 Winter, wie Weltzeit.Zeit im Spiel."""
    return (t//24+STARTTAG)%(4*ZEITTAGE)//ZEITTAGE


def weg(von, an):
    """Stunden für einen Gang zu Fuß."""
    a, b = BETRIEBE[von], BETRIEBE.get(an) or STOERUNGEN[an]
    return math.ceil(math.dist((a.x, a.z), (b.x, b.z))*UMWEG/TEMPO/(STUNDE/1e6))


def _zaehle(db, da, zaehle):
    for tabelle in ("kettenlager", "kettentraeger"):  # Münzen stehen in der Tabelle kasse und zählen dort.
        if tabelle in da:
            for ware, n in db.execute(f"SELECT ware,sum(menge) FROM {tabelle} GROUP BY ware"):
                if ware in WAREN:
                    zaehle({ware:n})


besitz.ZAEHLER.append(_zaehle)


class Lieferketten:
    def __init__(self, w):
        self.w, self.db = w, w.buch.db
        self.zufall = random.SystemRandom()
        self.griff, self.gesehen, self.alt = {}, set(), None
        besitz.anlegen(self.db)
        besitz.anlegen(self.db, SCHEMA)
        if not self.db.execute("SELECT 1 FROM kettenwert").fetchone():
            with self.db:
                self.db.executemany("INSERT INTO kettenlager VALUES(?,?,?)", [(o, x, n) for o, b in BETRIEBE.items() for x, n in b.vorrat.items()])
                self.setze("stunde", w.zeit//STUNDE)
                self.setze("ruhe", w.zeit//STUNDE+RUHEZEIT)
                self.db.execute("INSERT INTO kasse VALUES(?,200) ON CONFLICT(name) DO NOTHING", (KASSE,))
        # Auch ältere Welten bekommen je Betrieb eine Kasse. Das Startgeld zählt wie das Geld aus dem Umland als Eigenes des Dorfs.
        neu = [o for o in BETRIEBE if not self.db.execute("SELECT 1 FROM kasse WHERE name=?", (konto(o),)).fetchone()]
        if neu:
            with self.db:
                self.db.executemany("INSERT INTO kasse VALUES(?,?)", [(konto(o), ARM) for o in neu])
                self.setze("umland", self.wert("umland")+ARM*len(neu))
                # Kam der Betrieb erst später ins Dorf, bringt er seinen Anfangsvorrat mit.
                self.db.executemany("INSERT OR IGNORE INTO kettenlager VALUES(?,?,?)", [(o, x, n) for o in neu for x, n in BETRIEBE[o].vorrat.items()])
        w.ketten = self
        w.module.append(self)
        w.aktionen.update(ketten=self.zeigen, kettenLiefern=self.liefern, kettenHelfen=self.helfen, dorfKaufen=self.kaufen)

    def figuren(self): return {}
    def sichern(self): pass
    def beitritt(self, h): pass

    def abgang(self, h):
        self.gesehen.discard(h.id)

    # ---- Kleinzeug
    def setze(self, name, n):
        self.db.execute("INSERT INTO kettenwert VALUES(?,?) ON CONFLICT(name) DO UPDATE SET wert=excluded.wert", (name, n))

    def wert(self, name, sonst=0):
        r = self.db.execute("SELECT wert FROM kettenwert WHERE name=?", (name,)).fetchone()
        return r[0] if r else sonst

    def bestand(self):
        """Eine Kopie des Lagers. Wer sie ändert, schreibt sie mit `lagern` zurück."""
        l = {o:{} for o in BETRIEBE}
        for o, x, n in self.db.execute("SELECT ort,ware,menge FROM kettenlager"):
            l.setdefault(o, {})[x] = n
        return l

    def eigenes(self):
        """Was das Dorf selbst geschaffen und noch hat: sein Lager und die Münzen aus dem Umland. Der Rest der Welt bleibt davon unberührt."""
        return dict(self.db.execute(f"SELECT ware,sum(menge) FROM (SELECT ware,menge FROM kettenlager UNION ALL SELECT ware,menge FROM kettentraeger)"
                                    f" WHERE ware IN ({','.join('?'*len(WAREN))}) GROUP BY ware", tuple(WAREN)).fetchall(),
                    gold=self.wert("umland"))

    def lagern(self, l):
        self.db.executemany("INSERT INTO kettenlager VALUES(?,?,?) ON CONFLICT(ort,ware) DO UPDATE SET menge=excluded.menge WHERE menge<>excluded.menge",
                            [(o, x, n) for o, d in l.items() for x, n in d.items()])

    def umbuchen(self, von, an, n):
        """Zwischen Dorfkasse und Treuhand. Die Tabelle lässt keine Schulden zu."""
        if n:
            self.db.execute("UPDATE kasse SET gold=gold-? WHERE name=?", (n, von))
            self.db.execute("INSERT INTO kasse VALUES(?,?) ON CONFLICT(name) DO UPDATE SET gold=gold+excluded.gold", (an, n))

    def kasse(self, name=KASSE):
        r = self.db.execute("SELECT gold FROM kasse WHERE name=?", (name,)).fetchone()
        return r[0] if r else 0

    def betriebsmittel(self, ort, l=None):
        """Was der nächste Arbeitsgang an Rohware kostet. Den Grundversorgern hilft beim Einkauf die Dorfkasse."""
        return 0 if ort in GRUNDVERSORGER else sum(n*self.preis(x, l) for x, n in BETRIEBE[ort].braucht.items())

    def verfuegbar(self, ort, l=None):
        """Was für einen Auftrag dieses Betriebs da ist: sein Geld über den Betriebsmitteln, dazu die Dorfkasse."""
        return (max(0, self.kasse(konto(ort))-self.betriebsmittel(ort, l)) if ort else 0)+self.kasse()

    def hinterlegen(self, ort, n, l=None):
        eigen = min(n, self.verfuegbar(ort, l)-self.kasse()) if ort else 0
        self.umbuchen(konto(ort), TREUHAND, eigen)
        self.umbuchen(KASSE, TREUHAND, n-eigen)

    def nachricht(self, stunde, text):
        self.db.execute("INSERT INTO kettennachricht(stunde,text) VALUES(?,?)", (stunde, text))
        self.db.execute("DELETE FROM kettennachricht WHERE id<=(SELECT max(id) FROM kettennachricht)-40")

    def offene(self):
        return {r["art"]:r for r in self.db.execute("SELECT * FROM kettenstoerung WHERE bis IS NULL")}

    def knappheit(self, ware, l=None):
        """Wie Ortswirtschaft.Knappheit: 0 bis 200 %, bei 100 deckt der Bestand den Bedarf. Was gerade getragen wird, zählt nicht mit."""
        l = l or self.bestand()
        richt = sollbestand(ware)+self.wert("nachfrage."+ware)
        return 200*richt//(sum(d.get(ware, 0) for d in l.values())+richt)

    def preis(self, ware, l=None):
        """Wie Ortswirtschaft.Preis: der eine Preis der Ware im Dorf, 80 bis 130 % des Grundpreises."""
        return max(1, (BASIS[ware]*max(BILLIG, min(TEUER, self.knappheit(ware, l)))+50)//100)

    def grund(self, ort, ware, l, offen, tiefe=0):
        """Warum hier etwas fehlt: die nächste wirkliche Ursache entlang der Kette."""
        f = next((f for f in FUHREN if f[1]==ware and f[2]==ort), None)
        if f is None:
            return ""
        for s in f[5]:
            if s in offen:
                return STOERUNGEN[s].titel
        von = BETRIEBE[f[0]]
        if ware=="fell":
            return "In den Schlingen war zu wenig"
        if von.geraet in offen:
            return STOERUNGEN[von.geraet].titel
        if tiefe<6:
            for x, n in von.braucht.items():
                if l[f[0]].get(x, 0)<n:
                    return self.grund(f[0], x, l, offen, tiefe+1) or f"{von.titel} hat kein {NAME[x]}"
        return STOERUNGEN["maeuse."+f[0]].titel if "maeuse."+f[0] in offen else "Der Vorrat ist verkauft"

    # ---- Eine Weltstunde
    def stunde(self, t):
        l, offen = self.bestand(), self.offene()
        geld = dict(self.db.execute("SELECT name,gold FROM kasse").fetchall())
        vorher = dict(geld)
        geld.setdefault(LEUTE, 0)
        def zahle(von, an, n):
            geld[von] -= n
            geld[an] += n
        self.tracht(t, offen)
        satt = t-self.wert("hungerstunde", -99)>=24
        for o, b in BETRIEBE.items():
            self.arbeiten(o, b, l[o], offen, 2 if t%24 in UEBERSTUNDEN and satt and self.knappheit(b.gibt[0], l)>=KNAPP else 1)
        preis = {x:self.preis(x, l) for x in BASIS}
        for von, ware, an, soll, meist, wege in FUHREN:
            n = min(meist, l[von].get(ware, 0), soll-l[an].get(ware, 0))
            if n>0 and not any(s in offen for s in wege):
                fehlt = n*preis[ware]-geld[konto(an)]
                if fehlt>0 and an in GRUNDVERSORGER:
                    zahle(KASSE, konto(an), min(fehlt, geld[KASSE]))
                n = min(n, geld[konto(an)]//preis[ware])
                zahle(konto(an), konto(von), n*preis[ware])
                l[von][ware] -= n
                l[an][ware] = l[an].get(ware, 0)+n
        if t%ESSEN==0:
            # Ohne Brot isst das Dorf Honig, solange welcher da ist.
            von, ware = next((x for x in (("backhaus", "brot"), ("imkerei", "honig")) if l[x[0]].get(x[1], 0)), ("", ""))
            if ware:
                l[von][ware] -= 1
            if ware!="brot":
                self.setze("nachfrage.brot", min(2*sollbestand("brot"), self.wert("nachfrage.brot")+1))
            if not ware:
                self.setze("hunger", self.wert("hunger")+1)
                self.setze("hungerstunde", t)
            else:
                # Reihum isst jeder Betrieb. Zuerst zahlt, wer mit Tragen verdient hat, sonst der Betrieb, im Notfall die Dorfkasse.
                # Reicht auch die nicht, gibt der Betrieb es so her: Hungern muss niemand wegen Geld.
                wer = next((x for x in (LEUTE, konto(list(BETRIEBE)[t//ESSEN%len(BETRIEBE)]), KASSE) if geld[x]>=preis[ware]), "")
                if wer:
                    zahle(wer, konto(von), preis[ware])
                if wer in ("", KASSE):
                    self.setze("armentisch", self.wert("armentisch")+1)
        if t%24==0:
            n = self.wert("nachfrage.brot")
            self.setze("nachfrage.brot", max(0, n-max(1, n//10)))
            for o, b in BETRIEBE.items():
                if b.werkzeug:
                    l[o]["werkzeug"] = max(0, l[o].get("werkzeug", 0)-1)
            n = max(0, min(10, l["backhaus"].get("brot", 0)-26, (KASSENZIEL-geld[KASSE])//UMLAND))
            if n:
                l["backhaus"]["brot"] -= n
                geld[konto("backhaus")] += n*UMLAND
                self.setze("umland", self.wert("umland")+n*UMLAND)
            self.schuhe_und_honig(t, l, geld, zahle, preis)
            self.umlauf(geld, zahle, l)
        self.db.executemany("INSERT INTO kasse VALUES(?,?) ON CONFLICT(name) DO UPDATE SET gold=excluded.gold",
                            [(x, n) for x, n in geld.items() if n!=vorher.get(x, 0)])
        self.maeuse(t, l, offen)
        self.lagern(l)
        self.stoeren(t, offen)
        self.aushaengen(t, l, self.offene())
        self.losgehen(t, l)
        self.material_holen(t, l)
        self.setze("stunde", t)

    def tracht(self, t, offen):
        """Bienen fliegen bei Tag und trockenem Wetter, nie im Winter."""
        if "beute" not in offen and 6<=t%24<20 and self.w.wetter()!="regen":
            self.setze("waben", min(WABEN_MAX, self.wert("waben", WABEN)+TRACHT*TRACHTZEIT[jahreszeit(t)]//100))

    def waben_reif(self):
        """Unter dem Winterfutter wird nie geschnitten."""
        return self.wert("waben", WABEN)-WABE_JE_GANG>=WINTERFUTTER

    def schuhe_und_honig(self, t, l, geld, zahle, preis):
        """Einmal am Tag: Schlingen leeren, neue Schuhe für einen Betrieb nach dem anderen, alle drei Tage ein Topf Honig. Nichts davon geht vor Essen."""
        if t%SCHLINGEN==0 and l["forst"].get("fell", 0)<HAUT_MAX:
            l["forst"]["fell"] = l["forst"].get("fell", 0)+1
        def verbrauchen(wer, von, ware, rest, polster):
            if l[von].get(ware, 0)>rest and geld[wer]>=preis[ware]+polster:
                zahle(wer, konto(von), preis[ware])
                l[von][ware] -= 1
                self.setze("verbraucht."+ware, self.wert("verbraucht."+ware)+1)
        tag, orte = t//24, list(BETRIEBE)
        if tag%SCHUHTAGE<len(orte):
            verbrauchen(konto(orte[tag%SCHUHTAGE]), "gerberei", "leder", LEDER_REST, SCHUHGELD)
        if tag%HONIGTAGE==0:
            verbrauchen(KASSE, "imkerei", "honig", 0, SCHUHGELD)

    def umlauf(self, geld, zahle, l):
        """Wie KetteUmlauf im Einzelspiel. Es entsteht kein Geld, und die Dienststunden fehlen dem Helfer im eigenen Betrieb."""
        for x in [konto(o) for o in BETRIEBE]+[LEUTE]:
            if geld[x]-REICH>=3:
                zahle(x, KASSE, (geld[x]-REICH)//3)
        # Zuerst kommt, wem das Geld für den nächsten Einkauf fehlt. Sonst bliebe er knapp unter dem Preis seiner Rohware stehen.
        for o in sorted(BETRIEBE, key=lambda o:(geld[konto(o)]>=self.betriebsmittel(o, l), geld[konto(o)], o)):
            kasse = geld[KASSE]-NOTGROSCHEN
            if kasse<4:
                break
            lohn = min(DIENSTLOHN, ARM-geld[konto(o)], kasse)
            if lohn>0:
                zahle(KASSE, konto(o), lohn)
                self.setze("fort."+o, self.wert("fort."+o)-2*math.ceil(lohn/STUNDENLOHN))

    def arbeiten(self, o, b, d, offen, mal=1):
        ware, n = b.gibt
        if b.geraet in offen or d.get(ware, 0)>=b.halde or any(d.get(x, 0)<m for x, m in b.braucht.items()) \
                or o=="imkerei" and not self.waben_reif():
            return
        # Ohne Werkzeug dauert alles doppelt so lange.
        fort = self.wert("fort."+o)+mal*(2 if not b.werkzeug or d.get("werkzeug", 0) else 1)
        if "wachs" in b.hilft and d.get("wachs", 0):      # Grubenlicht: ein Zehntel mehr, eine Kerze reicht 24 Arbeitsstunden.
            licht = self.wert("licht."+o)+1
            fort += 2*(licht%10==0)
            if licht>=24:
                licht, d["wachs"] = 0, d["wachs"]-1
            self.setze("licht."+o, licht)
        if mal>1:
            self.setze("ueberstunden", self.wert("ueberstunden")+1)
        if fort>=b.stunden*2:
            fort = 0
            for x, m in b.braucht.items():
                d[x] -= m
            d[ware] = d.get(ware, 0)+n
            for x, (m, meist) in b.dazu.items():
                d[x] = max(d.get(x, 0), min(meist, d.get(x, 0)+m))
            if o=="imkerei":
                self.setze("waben", self.wert("waben", WABEN)-WABE_JE_GANG)
        self.setze("fort."+o, fort)

    # ---- Mäuse und Katzen (Vorbild: Spiel/Vorratsmaeuse.cs)
    def katze_da(self, ort):
        return ort in SPEICHER and not self.wert("ohnekatze."+ort)

    def katze(self, ort, da):
        self.setze("ohnekatze."+ort, int(not da))

    def maeuse(self, t, l, offen):
        for ort, truhe in SPEICHER.items():
            if self.katze_da(ort) and self.zufall.random()<KATZE_FORT:
                self.katze(ort, False)
                self.nachricht(t, STOERUNGEN["maeuse."+ort].titel.replace("Mäuse", "Die Katze")+" ist fort.")
            frei = {x:max(0, l[ort].get(x, 0)-n) for x, n in truhe.items()}
            befall = self.wert("befall."+ort)
            befall = max(0, min(1000, befall+(BEFALL_AUF if not self.katze_da(ort) and any(frei.values()) else -BEFALL_AB)))
            rest = self.wert("frass."+ort)+round(befall*FRASS*sum(frei.values()))
            if rest>=1000 and any(frei.values()):
                ware = max(frei, key=frei.get)
                l[ort][ware] -= 1
                rest -= 1000
                self.setze("gefressen."+ware, self.wert("gefressen."+ware)+1)
            self.setze("befall."+ort, befall)
            self.setze("frass."+ort, min(rest, 5000))
            if befall>=AUSHANG and not self.katze_da(ort) and "maeuse."+ort not in offen:
                self.melden("maeuse."+ort, t)

    def stoeren(self, t, offen):
        for r in offen.values():
            if t-r["seit"]>=SELBSTHILFE:
                self.beheben(r, t, "dorf")
        offen = self.offene()
        if sum(not STOERUNGEN[a].speicher for a in offen)>=HOECHSTENS or t<self.wert("ruhe") or self.zufall.random()>=CHANCE:
            return
        wetter = self.w.wetter()
        moeglich = [a for a, s in STOERUNGEN.items() if a not in offen and not s.speicher and s.wetter in ("", wetter)]
        if moeglich:
            self.melden(self.zufall.choice(moeglich), t)

    def melden(self, art, t):
        s = STOERUNGEN[art]
        ware, n = s.material
        lohn = min(self.verfuegbar(zahler(art)), n*stueckpreis(ware)+s.arbeit*2*GRIFFLOHN)
        self.hinterlegen(zahler(art), lohn)
        self.db.execute("INSERT INTO kettenstoerung(art,seit,rest) VALUES(?,?,?)", (art, t, lohn))
        if not s.speicher:
            self.setze("ruhe", t+RUHEZEIT)
        self.nachricht(t, f"{s.titel}. {s.folge}"+(" Katze gesucht." if s.speicher else ""))

    def beheben(self, r, t, ende):
        """ende: gut, leute (vom Dorf mit Material gerichtet), notdürftig oder dorf (Selbsthilfe nach drei Tagen ohne Material)."""
        zahlt = zahler(r["art"])
        self.umbuchen(TREUHAND, konto(zahlt) if zahlt else KASSE, r["rest"])
        self.db.execute("UPDATE kettenstoerung SET bis=?,rest=0,ende=? WHERE id=?", (t, ende, r["id"]))
        ort = STOERUNGEN[r["art"]].speicher
        if ort:   # Fallen allein helfen nur eine Weile, eine neue Katze auf Dauer.
            self.setze("befall."+ort, 0)
            self.katze(ort, ende!="notdürftig")
            self.nachricht(t, STOERUNGEN[r["art"]].titel+{"gut":": vertrieben. Dort lebt wieder eine Katze.", "notdürftig":": vertrieben, aber eine Katze fehlt noch.",
                                                          "dorf":": Jemand aus dem Dorf hat eine Katze besorgt."}[ende])
            return
        self.setze("ruhe", t+RUHEZEIT-(0 if ende in ("gut", "leute") else NOTDUERFTIG))
        self.nachricht(t, STOERUNGEN[r["art"]].titel+{"gut":": gründlich behoben.", "leute":": Leute aus dem Dorf haben es gerichtet.", "notdürftig":": notdürftig behoben.", "dorf":": Das Dorf hat sich selbst beholfen."}[ende])

    def aushaengen(self, t, l, offen):
        for r in self.db.execute("SELECT * FROM kettenauftrag WHERE ende IS NULL").fetchall():
            genug = next(x[2] for x in NOT if x[:2]==(r["ort"], r["ware"]))
            if t>=r["frist"]:
                self.schliessen(r, t, "verfallen")
            elif not r["geliefert"] and l[r["ort"]].get(r["ware"], 0)>=genug:
                self.schliessen(r, t, "erledigt")   # Die Fuhre kam doch noch, das Geld wird wieder gebraucht.
        da = {(r["ort"], r["ware"]) for r in self.db.execute("SELECT ort,ware FROM kettenauftrag WHERE ende IS NULL")}
        for ort, ware, genug, menge in NOT:
            seit = f"not.{ort}.{ware}"
            if l[ort].get(ware, 0)>=genug or l[ort].get(BETRIEBE[ort].gibt[0], 0)>ERST_AB.get(ort, 10**9):
                self.setze(seit, -1)
                self.setze("mangel"+seit[3:], -1)
                continue
            if self.wert(seit, -1)<0:
                self.setze(seit, t)
            if self.wert("mangel"+seit[3:], -1)<0:
                self.setze("mangel"+seit[3:], t)
            # Die drei Plätze gehören Aufträgen, die auch Figuren erledigen können.
            if t-self.wert(seit)<WARTEZEIT or (ort, ware) in da or ware in WAREN and sum(x in WAREN for _, x in da)>=AUFTRAEGE:
                continue
            preis = math.ceil(self.preis(ware, l)*1.2)
            menge = min(menge, self.verfuegbar(ort, l)//preis)
            if menge<genug:
                continue
            self.hinterlegen(ort, menge*preis, l)
            grund = self.grund(ort, ware, l, offen)
            self.db.execute("INSERT INTO kettenauftrag(ort,ware,menge,preis,rest,seit,frist,grund) VALUES(?,?,?,?,?,?,?,?)",
                            (ort, ware, menge, preis, menge*preis, t, t+FRIST, grund))
            da.add((ort, ware))
            self.setze(seit, t)
            self.nachricht(t, f"{BETRIEBE[ort].titel} sucht {menge} {NAME[ware]}. {grund}.")

    def schliessen(self, r, t, ende):
        self.umbuchen(TREUHAND, konto(r["ort"]), r["rest"])
        self.db.execute("UPDATE kettenauftrag SET rest=0,ende=? WHERE id=?", (ende, r["id"]))
        if ende=="erfüllt":
            self.nachricht(t, f"{BETRIEBE[r['ort']].titel} hat wieder {NAME[r['ware']]}. Danke an alle, die geliefert haben.")

    # ---- Dorfleute erledigen Aufträge selbst
    def losgehen(self, t, l):
        """Hat nach `VORRANG` niemand geliefert, trägt jemand aus dem Dorf die Ware vom Erzeuger hin. Ab hier gehört sie dem Träger."""
        self.db.execute("DELETE FROM kettentraeger WHERE menge=0 AND heim<=?", (t,))
        unterwegs = self.db.execute("SELECT auftrag FROM kettentraeger WHERE auftrag>0").fetchall()
        frei = TRAEGER-len(unterwegs)
        for r in self.db.execute("SELECT * FROM kettenauftrag WHERE ende IS NULL ORDER BY id").fetchall():
            if frei<1:
                return
            if t-r["seit"]<VORRANG or any(x[0]==r["id"] for x in unterwegs):
                continue
            von = next(f[0] for f in FUHREN if f[1:3]==(r["ware"], r["ort"]))
            n = min(LAST, r["menge"]-r["geliefert"], l[von].get(r["ware"], 0))
            if n<1:
                continue
            l[von][r["ware"]] -= n
            self.db.execute("UPDATE kettenlager SET menge=menge-? WHERE ort=? AND ware=?", (n, von, r["ware"]))
            hin = weg(von, r["ort"])
            self.db.execute("INSERT INTO kettentraeger(auftrag,von,an,ware,menge,ankunft,heim) VALUES(?,?,?,?,?,?,?)",
                            (r["id"], von, r["ort"], r["ware"], n, t+hin, t+2*hin))
            self.nachricht(t, f"Jemand aus dem Dorf trägt {n} {NAME[r['ware']]} zu Fuß. Ziel: {BETRIEBE[r['ort']].titel}.")
            frei -= 1

    def material_holen(self, t, l):
        """Hat den Schaden nach `EIGENHILFE` niemand gerichtet, kauft das Dorf das fehlende Material beim Holzplatz und trägt es hin."""
        for r in self.offene().values():
            s = STOERUNGEN[r["art"]]
            ware, soll = s.material
            n = soll-r["geliefert"]
            if s.speicher or t-r["seit"]<EIGENHILFE or n<1 or l[MATERIALQUELLE].get(ware, 0)<n \
                    or self.db.execute("SELECT 1 FROM kettentraeger WHERE auftrag=? AND menge>0", (-r["id"],)).fetchone():
                continue
            kosten = n*self.preis(ware, l)
            aus_lohn = min(kosten, r["rest"])
            if kosten-aus_lohn>self.kasse():
                continue     # Ohne Geld bleibt die Notlösung nach drei Tagen.
            self.umbuchen(TREUHAND, konto(MATERIALQUELLE), aus_lohn)
            self.umbuchen(KASSE, konto(MATERIALQUELLE), kosten-aus_lohn)
            self.db.execute("UPDATE kettenstoerung SET rest=rest-? WHERE id=?", (aus_lohn, r["id"]))
            l[MATERIALQUELLE][ware] -= n
            self.db.execute("UPDATE kettenlager SET menge=menge-? WHERE ort=? AND ware=?", (n, MATERIALQUELLE, ware))
            hin = weg(MATERIALQUELLE, r["art"])
            self.db.execute("INSERT INTO kettentraeger(auftrag,von,an,ware,menge,ankunft,heim) VALUES(?,?,?,?,?,?,?)",
                            (-r["id"], MATERIALQUELLE, r["art"], ware, n, t+hin, t+2*hin))
            self.nachricht(t, f"Jemand aus dem Dorf holt {n} {NAME[ware]} für die Reparatur. {s.titel}.")

    def in_arbeit(self, r, t):
        """Das Dorf richtet es gerade selbst: Das Material liegt da, und die Spieler hatten ihre Zeit."""
        s = STOERUNGEN[r["art"]]
        return not s.speicher and t-r["seit"]>=EIGENHILFE and r["geliefert"]>=s.material[1]

    def ankommen(self, t):
        """Übergabe der Träger, die bis `t` da sind, und eine Stunde Reparatur durch das Dorf.
        Haben Spieler einen Auftrag schon erfüllt, kommt die Ware einfach ins Lager."""
        arbeit = [r for r in self.offene().values() if self.in_arbeit(r, t)]
        if not arbeit and not self.db.execute("SELECT 1 FROM kettentraeger WHERE menge>0 AND ankunft<=?", (t,)).fetchone():
            return
        with Buchung(self.w) as b:
            meldungen = {}
            for r in arbeit:
                s = STOERUNGEN[r["art"]]
                fertig = min(s.arbeit, r["geleistet"]+RICHTEN)
                self.db.execute("UPDATE kettenstoerung SET geleistet=max(geleistet,?) WHERE id=?", (fertig, r["id"]))
                if fertig>=s.arbeit:
                    self.beheben(r, t, "leute")
                    meldungen.update(self.danken(b, "stoerung", r, s.material[1]+s.arbeit))
            for x in self.db.execute("SELECT * FROM kettentraeger WHERE menge>0 AND ankunft<=? ORDER BY id", (t,)).fetchall():
                self.db.execute("UPDATE kettentraeger SET menge=0 WHERE id=?", (x["id"],))
                r, ziel, rein = None, x["an"], x["menge"]
                if x["auftrag"]<0:
                    # Reparaturmaterial. Was Spieler inzwischen gebracht haben, kommt zum Holzplatz zurück.
                    r = self.db.execute("SELECT * FROM kettenstoerung WHERE id=? AND bis IS NULL", (-x["auftrag"],)).fetchone()
                    n = min(rein, STOERUNGEN[ziel].material[1]-r["geliefert"]) if r else 0
                    if n:
                        self.db.execute("UPDATE kettenstoerung SET geliefert=geliefert+? WHERE id=?", (n, r["id"]))
                    ziel, rein = x["von"], rein-n
                self.db.execute("INSERT INTO kettenlager VALUES(?,?,?) ON CONFLICT(ort,ware) DO UPDATE SET menge=menge+excluded.menge", (ziel, x["ware"], rein))
                self.setze("getragen", self.wert("getragen")+x["menge"])
                if x["auftrag"]<0:
                    continue
                r = self.db.execute("SELECT * FROM kettenauftrag WHERE id=? AND ende IS NULL", (x["auftrag"],)).fetchone()
                if not r:
                    continue
                n = min(x["menge"], r["menge"]-r["geliefert"])
                # Den Warenwert bekommt der Erzeuger, der Träger, was der Auftrag darüber zahlt.
                wert = n*min(r["preis"], self.preis(x["ware"]))
                self.umbuchen(TREUHAND, konto(x["von"]), wert)
                self.umbuchen(TREUHAND, LEUTE, n*r["preis"]-wert)
                self.db.execute("UPDATE kettenauftrag SET geliefert=geliefert+?,rest=rest-? WHERE id=?", (n, n*r["preis"], r["id"]))
                if n==r["menge"]-r["geliefert"]:
                    self.schliessen(self.db.execute("SELECT * FROM kettenauftrag WHERE id=?", (r["id"],)).fetchone(), t, "erfüllt")
                    for i, text in self.danken(b, "auftrag", r).items():
                        meldungen[i] = text
            def sagen():
                for i, text in meldungen.items():
                    if i in self.w.held:
                        self.w.sag(self.w.held[i], "meldung", text=text)
            b.erledigt.append(sagen)

    # ---- Was Figuren tun
    def nahe(self, h, ort):
        pruefe(h.hp>0 and not h.duel and h.id not in self.w.unsichtbar, "Gerade nicht möglich.")
        pruefe(math.dist((h.x, h.z), (ort.x, ort.z))<=NAHE, f"Geh näher heran: {ort.titel}.")

    def beitragen(self, b, art, r, h, menge, gold):
        self.db.execute("""INSERT INTO kettenbeitrag VALUES(?,?,?,?,?) ON CONFLICT(art,nummer,held)
                           DO UPDATE SET menge=menge+excluded.menge,gold=gold+excluded.gold""", (art, r["id"], h.id, menge, gold))
        if gold:
            self.db.execute("UPDATE kasse SET gold=gold-? WHERE name=?", (gold, TREUHAND))
            b.gold(h.id, gold)

    def danken(self, b, art, r, gesamt=0):
        """EP für alle, die beigetragen haben, nach ihrem Anteil. Auch wer gerade abgemeldet ist, bekommt sie. Was Dorfleute trugen, zählt nicht."""
        teile = self.db.execute("SELECT held,menge FROM kettenbeitrag WHERE art=? AND nummer=? ORDER BY held", (art, r["id"])).fetchall()
        gesamt, meldungen = r["menge"] if art=="auftrag" else max(gesamt, sum(n for _, n in teile)), {}
        for i, n in teile:
            if self.w.beute.entfernt(i):
                continue
            ep = max(1, AUFTRAG_EP*n//gesamt)
            self.w.beute.lernen(b, i, ep)
            meldungen[i] = f"Gemeinsam geschafft. Dein Anteil: {ep} EP."
        return meldungen

    def abschluss(self, b, h, typ, details, d, antwort, meldungen):
        meldungen[h.id] = antwort+(" "+meldungen[h.id] if h.id in meldungen else "")
        beleg = b.beleg(h.id, typ, details, meldungen, nr=d["nr"])
        self.w.buch.quittieren(beleg, [(h.id, d, antwort)], {})
        def sagen():
            for i, t in meldungen.items():
                if i!=h.id and i in self.w.held:
                    self.w.sag(self.w.held[i], "meldung", text=t)
            self.rundruf()
        b.erledigt.append(sagen)

    def liefern(self, h, d):
        nummer, n = zahl(d.get("auftrag")), zahl(d.get("menge"), 1, TRAGLAST)
        with Buchung(self.w) as b:
            r = self.db.execute("SELECT * FROM kettenauftrag WHERE id=? AND ende IS NULL", (nummer,)).fetchone()
            pruefe(r, "Dieser Auftrag ist erledigt.")
            pruefe(r["ware"] in WAREN, f"{NAME[r['ware']]} tragen die Leute aus dem Dorf selbst.")
            self.nahe(h, BETRIEBE[r["ort"]])
            fehlt = r["menge"]-r["geliefert"]
            pruefe(n<=fehlt, f"Es {'fehlt' if fehlt==1 else 'fehlen'} nur noch {fehlt} {NAME[r['ware']]}.")
            b.ware_frei(h.id, r["ware"])
            b.ware(h.id, "tasche", r["ware"], -n)
            self.db.execute("INSERT INTO kettenlager VALUES(?,?,?) ON CONFLICT(ort,ware) DO UPDATE SET menge=menge+excluded.menge", (r["ort"], r["ware"], n))
            self.db.execute("UPDATE kettenauftrag SET geliefert=geliefert+?,rest=rest-? WHERE id=?", (n, n*r["preis"], nummer))
            self.beitragen(b, "auftrag", r, h, n, n*r["preis"])
            meldungen = {}
            if n==fehlt:
                self.schliessen(self.db.execute("SELECT * FROM kettenauftrag WHERE id=?", (nummer,)).fetchone(), self.wert("stunde"), "erfüllt")
                meldungen = self.danken(b, "auftrag", r)
            antwort = f"{n} {NAME[r['ware']]} abgegeben, {n*r['preis']} Münzen erhalten."
            self.abschluss(b, h, "kettenLiefern", dict(auftrag=nummer, ware=r["ware"], menge=n, gold=n*r["preis"]), d, antwort, meldungen)
        return antwort

    def helfen(self, h, d):
        """Material bringen (`menge`) oder zupacken (ohne `menge`)."""
        nummer = zahl(d.get("stoerung"))
        n = zahl(d["menge"], 1, TRAGLAST) if "menge" in d else 0
        pruefe(h.id not in self.w.kampf.anlauf and self.w.heute>=h.bereit, "Erst nach dem Kampf.")
        pruefe(n or self.w.heute>=self.griff.get(h.id, 0), "Kurz durchatmen.")
        with Buchung(self.w) as b:
            r = self.db.execute("SELECT * FROM kettenstoerung WHERE id=? AND bis IS NULL", (nummer,)).fetchone()
            pruefe(r, "Das ist schon behoben.")
            s = STOERUNGEN[r["art"]]
            self.nahe(h, s)
            ware, soll = s.material
            if n:
                fehlt = soll-r["geliefert"]
                pruefe(fehlt>0, "Material ist genug da. Jetzt braucht es Hände.")
                pruefe(n<=fehlt, f"Es {'fehlt' if fehlt==1 else 'fehlen'} nur noch {fehlt} {NAME[ware]}.")
                b.ware_frei(h.id, ware)
                b.ware(h.id, "tasche", ware, -n)
                # Die Handgriffe behalten ihren Lohn, das Material bekommt höchstens den Rest.
                gold = min(max(0, r["rest"]-s.arbeit*GRIFFLOHN), n*stueckpreis(ware))
                antwort = f"{n} {NAME[ware]} für die Reparatur gebracht."
            else:
                gold = min(r["rest"], GRIFFLOHN)
                antwort = "Mit angepackt."
            geliefert, geleistet = r["geliefert"]+n, r["geleistet"]+(not n)
            self.db.execute("UPDATE kettenstoerung SET geliefert=?,geleistet=?,rest=rest-? WHERE id=?", (geliefert, geleistet, gold, nummer))
            self.beitragen(b, "stoerung", r, h, n or 1, gold)
            if gold:
                antwort += f" {gold} {'Münze' if gold==1 else 'Münzen'} erhalten."
            ende = "gut" if geliefert>=soll and geleistet>=s.arbeit else "notdürftig" if geleistet>=2*s.arbeit else ""
            meldungen = {}
            if ende:
                self.beheben(self.db.execute("SELECT * FROM kettenstoerung WHERE id=?", (nummer,)).fetchone(), self.wert("stunde"), ende)
                meldungen = self.danken(b, "stoerung", r)
            if not n:
                b.erledigt.append(lambda:self.griff.__setitem__(h.id, self.w.heute+GRIFFPAUSE))
            self.abschluss(b, h, "kettenHelfen", dict(stoerung=nummer, art=r["art"], ware=ware if n else "", menge=n, gold=gold), d, antwort, meldungen)
        return antwort

    def verkaeuflich(self, ort, l, ware=""):
        """Was Figuren tragen können, gibt der Erzeuger ab, bis auf ein Viertel der Halde. Ohne `ware` seine erste Ware."""
        b = BETRIEBE[ort]
        halden = {b.gibt[0]:b.halde, **{x:meist for x, (_, meist) in b.dazu.items()}}
        ware = ware or b.gibt[0]
        return max(0, l[ort].get(ware, 0)-halden[ware]//4) if ware in WAREN and ware in halden else 0

    def kaufen(self, h, d):
        ort, n, preis = d.get("betrieb"), zahl(d.get("menge"), 1, TRAGLAST), zahl(d.get("preis"), 1)
        pruefe(type(ort) is str and ort in BETRIEBE, "Hier gibt es nichts zu kaufen.")
        ware = d.get("ware", BETRIEBE[ort].gibt[0])
        pruefe(type(ware) is str and ware in WAREN and ware in (BETRIEBE[ort].gibt[0], *BETRIEBE[ort].dazu), "Hier gibt es nichts zu kaufen.")
        with Buchung(self.w) as b:
            self.nahe(h, BETRIEBE[ort])
            l = self.bestand()
            pruefe(self.preis(ware, l)==preis, f"Der Preis hat sich geändert: {self.preis(ware, l)} Münzen je Stück.")
            frei = self.verkaeuflich(ort, l, ware)
            pruefe(n<=frei, f"Davon sind nur {frei} abzugeben.")
            b.gold(h.id, -n*preis)
            b.ware(h.id, "tasche", ware, n)
            self.db.execute("UPDATE kettenlager SET menge=menge-? WHERE ort=? AND ware=?", (n, ort, ware))
            b.kasse(konto(ort), n*preis)
            antwort = f"{n} {NAME[ware]} für {n*preis} Münzen gekauft."
            self.abschluss(b, h, "dorfKaufen", dict(betrieb=ort, ware=ware, menge=n, preis=preis), d, antwort, {})
        return antwort

    # ---- Anzeige: für alle dieselbe
    def lage(self):
        t = self.wert("stunde")
        auftraege = [dict(id=r["id"], betrieb=r["ort"], titel=BETRIEBE[r["ort"]].titel, x=BETRIEBE[r["ort"]].x, z=BETRIEBE[r["ort"]].z, ware=r["ware"],
                          menge=r["menge"], geliefert=r["geliefert"], preis=r["preis"], rest=r["frist"]-t, grund=r["grund"], nurDorf=r["ware"] not in WAREN,
                          helfer=self.helfer("auftrag", r["id"])) for r in self.db.execute("SELECT * FROM kettenauftrag WHERE ende IS NULL ORDER BY id")]
        stoerungen = []
        for a, r in self.offene().items():
            s = STOERUNGEN[a]
            stoerungen.append(dict(id=r["id"], art=a, titel=s.titel, ursache=s.ursache, folge=s.folge, x=s.x, z=s.z, ware=s.material[0], menge=s.material[1],
                                   geliefert=r["geliefert"], arbeit=s.arbeit, geleistet=r["geleistet"], ohneMaterial=2*s.arbeit, rest=r["seit"]+SELBSTHILFE-t, dorfRichtet=self.in_arbeit(r, t),
                                   helfer=self.helfer("stoerung", r["id"])))
        l = self.bestand()
        knapp = [x for x in BASIS if self.knappheit(x, l)>=KNAPP]
        traeger = [dict(id=r["id"], von=r["von"], an=r["an"], ware=r["ware"], menge=r["menge"], rest=(r["ankunft"] if r["menge"] else r["heim"])-t)
                   for r in self.db.execute("SELECT * FROM kettentraeger ORDER BY id")]
        return dict(stoerungen=stoerungen, auftraege=auftraege, knapp=knapp, traeger=traeger)

    def engpaesse(self, l, offen, t):
        """Welcher Betrieb gerade nicht weiterarbeiten kann, was ihm fehlt, seit wann und warum."""
        return [dict(betrieb=o, ware=x, fehlt=genug-l[o].get(x, 0), stunden=t-seit, grund=self.grund(o, x, l, offen))
                for o, x, genug, _ in NOT if (seit:=self.wert(f"mangel.{o}.{x}", -1))>=0 and l[o].get(x, 0)<genug]

    def helfer(self, art, nummer):
        return self.db.execute("SELECT count(*) FROM kettenbeitrag WHERE art=? AND nummer=?", (art, nummer)).fetchone()[0]

    def rundruf(self):
        neu = self.lage()
        vergleich = {k:[{n:w for n, w in x.items() if n!="rest"} for x in v] if k!="knapp" else v for k, v in neu.items()}
        if vergleich==self.alt:
            return
        self.alt = vergleich
        for h in self.w.held.values():
            self.gesehen.add(h.id)
            self.w.sag(h, "kettenlage", **neu)

    def stand(self, h):
        if h.id not in self.gesehen:
            self.gesehen.add(h.id)
            self.w.sag(h, "kettenlage", **self.lage())

    def zeigen(self, h, d):
        l, offen, t = self.bestand(), self.offene(), self.wert("stunde")
        betriebe = []
        for o, b in BETRIEBE.items():
            ware, _ = b.gibt
            fehlt = [x for x, n in b.braucht.items() if l[o].get(x, 0)<n]
            grund = STOERUNGEN[b.geraet].titel if b.geraet in offen else self.grund(o, fehlt[0], l, offen) if fehlt else ""
            ruht = "" if o!="imkerei" or grund or self.waben_reif() else "Im Winter bleibt der Honig den Bienen" if jahreszeit(t)==3 else "Die Waben sind noch nicht voll"
            betriebe.append(dict(id=o, titel=b.titel, x=b.x, z=b.z, ware=ware, name=NAME[ware], bestand=[dict(ware=x, name=NAME[x], menge=n) for x, n in sorted(l[o].items())],
                                 stand="steht" if grund else "ruht" if ruht or l[o].get(ware, 0)>=b.halde else "arbeitet", grund=grund or ruht,
                                 preis=self.preis(ware, l), ueblich=BASIS[ware], knappheit=self.knappheit(ware, l), abzugeben=self.verkaeuflich(o, l), kasse=self.kasse(konto(o)),
                                 dazu=[dict(ware=x, name=NAME[x], preis=self.preis(x, l), ueblich=BASIS[x], abzugeben=self.verkaeuflich(o, l, x)) for x in b.dazu if x in WAREN],
                                 **(dict(katze=self.katze_da(o)) if o in SPEICHER else {})))
        self.w.sag(h, "ketten", stunde=t%24, betriebe=betriebe, engpaesse=self.engpaesse(l, offen, t), nachrichten=[dict(vor=t-r[0], text=r[1]) for r in self.db.execute(
            "SELECT stunde,text FROM kettennachricht ORDER BY id DESC LIMIT 12")], **self.lage())
        return "Lage des Dorfs übermittelt."

    # ---- Takt
    def tick(self, dt):
        jetzt = self.w.zeit//STUNDE
        t = self.wert("stunde") if self.w.takt%5==0 else jetzt
        if t>=jetzt:
            return
        # Nach einem langen Sprung zählen höchstens drei Tage nach, ab der Gegenwart gerechnet.
        for n in range(max(t+1, jetzt-SELBSTHILFE+1), jetzt+1):
            try:
                with self.db:
                    self.w.uhr_sichern()
                    self.stunde(n)
                self.ankommen(n)
            except Exception:
                self.w.gesperrt = True
                raise
        self.griff = {i:z for i, z in self.griff.items() if z>self.w.heute}
        self.rundruf()
