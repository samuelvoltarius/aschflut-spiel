"""Private Aschflut-Welt. Alle Entfernungen in Metern auf der x,z-Karte."""
from __future__ import annotations
from contextlib import contextmanager,nullcontext
from dataclasses import dataclass, field
import hashlib
import json
import math
import re
import secrets
import sqlite3
import time
import unicodedata

import gestalt as eigene_gestalt
import stufen
from klassen import KLASSEN

START = (0., 57.66)
KARTE = 10000.
SICHT = 100.
KACHEL = 50.
TRAGLAST = 72
TAG_US = 180_000_000  # 24 Spielstunden im privaten Zeitraffer
TRACHT = {k:q.tracht for k,q in KLASSEN.items()}
WAFFE = {k:q.waffe for k,q in KLASSEN.items()}
GEWAND = {k:q.gewand for k,q in KLASSEN.items()}
WAREN = {"holz":1, "stein":2, "korn":1, "erz":3, "trank":1, "fell":1, "honig":1, "wachs":1, "leder":1}
AKTION = ("ruhe", "lauf", "schlag", "bau")
SPIELER_MAX = 900000
ANTRAG = re.compile(r"[A-Za-z0-9_-]{43}")  # 32 Zufallsbytes des Spiels
GEGNER_AB = 1000000
NPC_AB = 2000000


def text(d):
    return json.dumps(d, ensure_ascii=False, allow_nan=False, separators=(",",":"))


def lade(s):
    def eindeutig(pairs):
        obj={}
        for key,v in pairs:
            if key in obj:
                raise ValueError("Doppelter Schlüssel")
            obj[key]=v
        return obj
    def schlecht(_):
        raise ValueError("Zahl erwartet")
    d=json.loads(s, object_pairs_hook=eindeutig, parse_constant=schlecht)
    if type(d) is not dict or type(d.get("typ")) is not str:
        raise ValueError("Kein Befehl")
    return d


class Halt(ValueError):
    """Erwartete, dem Spiel mitteilbare Ablehnung."""


def pruefe(wahr,grund):
    if not wahr:
        raise Halt(grund)


def zahl(z, a=1, b=2**31-1):
    pruefe(type(z) is int and a<=z<=b, "Ungültige Menge oder Kennung.")
    return z


VOLL = 1000     # Zustand eines Ausrüstungsstücks in Tausendsteln. Bei 0 zählen Rüstung und Kleidung erst nach dem Flicken wieder, eine Waffe bleibt führbar.


def prozent(zustand):
    """Für die Anzeige. 100 heißt wirklich heil, 0 wirklich unbrauchbar."""
    return zustand and max(1, zustand*100//VOLL)


def mass(z, lo=-1., hi=1.):
    pruefe(type(z) in (float,int) and lo<=z<=hi, "Eingabe außerhalb der Grenzen.")
    return float(z)


def name_von(a):
    pruefe(isinstance(a,str),"Name fehlt.")
    a=unicodedata.normalize("NFC", a.strip())
    pruefe(2<=len(a)<=23 and re.fullmatch(r"[^\W\d_][^\W_]*(?:[ '-][^\W_]+)*", a), "Zwei bis 23 Buchstaben oder Ziffern, beginnend mit einem Buchstaben.")
    return a


def digest(s):
    return hashlib.sha256(s.encode("utf8")).hexdigest()


def abstand(a,b):
    return math.hypot(a.x-b.x, a.z-b.z)


def auftragsinhalt(d):
    # Die Reihenfolge flacher JSON-Felder ist ohne Bedeutung. Zahl und Text bleiben verschieden.
    return digest(text(dict(sorted(d.items()))))


def ladung(d):
    return sum(WAREN[k]*n for k,n in d.items())


@dataclass
class Held:
    id:int
    name:str
    rolle:str
    form:str
    x:float=START[0]
    z:float=START[1]
    blick:int=180
    hp:int=100
    stufe:int=1
    gold:int=40
    beutel:dict=field(default_factory=lambda: {"holz":16,"stein":6,"korn":12,"trank":2})
    nr:int=0
    ort:int=0
    xp:int=0
    figurenId:int=-1
    herkunft:int=0  # 0 unbekannt (Altstand), 1 Aschenvolk, 2 Gezeitenvolk, 3 Glockenhirten
    gestalt:dict|None=None  # geprüftes Aussehen (gestalt.py), None = Vorlage
    getragen:int=15  # drei klassengebundene Startteile plus aktive Waffe
    rueckweg:list=field(default_factory=list)  # Nur die vom Server begangenen letzten Wegpunkte.
    unterkunft:list=field(default_factory=list)
    zustand:list=field(default_factory=lambda:[VOLL]*4)  # Startausrüstung in der Reihenfolge von getragen: Gewand, Armteile, Stiefel, Waffe samt Schild (O140)
    weg:int=0  # gewählter Klassenweg (klassen.py), 0 = keiner. Wirkt nur über wege.py.
    gasthaeuser:list=field(default_factory=list)  # Orte, deren Gasthaus die Figur schon besucht hat (gasthaeuser.py).
    # Nur die folgenden Felder bleiben flüchtig.
    vx:float=0.
    vz:float=0.
    bis:int=0  # Ablauf der letzten Laufrichtung in Weltmikrosekunden.
    schlag:float=0.
    aktion:int=0
    bereit:float=0.
    aktiv:bool=False
    duel:int=0

    kleidung_ab:float=0.

    def __post_init__(self):
        stufen.anheben(self)  # alte Figuren einmalig auf die Tabelle von O60

    def daten(self):
        daten={k:v for k,v in vars(self).items() if k not in
                ("kleidung_ab","zugang","vx","vz","bis","schlag","aktion","bereit","aktiv","duel")}
        if getattr(self,"zugang",None):
            daten["rueckweg"]=self.zugang[-52:]
        return daten

    def kleidung(self):
        return dict(herkunft=self.herkunft,waffe=WAFFE[self.rolle] if self.getragen&8 else "leer",
                    satz=[GEWAND[self.rolle]+"."+str(j) if self.getragen&(1<<j) else ""
                          for j in range(3)])

    def offen(self):
        # Der Grundschaden gilt für den vollständigen Startsatz.
        # Der Oberkörper zählt doppelt, die übrigen Teile jeweils einfach.
        # Ein zerschlissenes Teil hilft nur noch zum Teil, bei 0 gar nicht mehr (haltbarkeit.py).
        from haltbarkeit import wert_jetzt
        return sum(m-(wert_jetzt(m,self.zustand[j]) if self.getragen&(1<<j) else 0) for j,m in enumerate((2,1,1)))

    def figur(self):
        return dict(id=self.id,name=self.name,rolle=self.rolle,form=self.form,art="held",**self.kleidung(),
                    **({"gestalt":self.gestalt} if self.gestalt else {}),
                    figurenId=self.figurenId if self.figurenId>=0 else (3 if self.form=="m" else 0),
                    stufe=self.stufe,zeug=TRACHT[self.rolle],hp=self.hp,maxhp=100,
                    x=round(self.x,2),z=round(self.z,2),blick=self.blick,aktion=AKTION[self.aktion])

    def stand(self):
        return dict(typ="stand",**self.kleidung(),zustand=[prozent(z) for z in self.zustand],id=self.id,gold=self.gold,bestand=[dict(ware=k,menge=v)
                    for k,v in sorted(self.beutel.items()) if v],ort=self.ort,stufe=self.stufe,
                    xp=self.xp,duell=self.duel,last=ladung(self.beutel),kapazitaet=TRAGLAST)


@dataclass(frozen=True)
class Weltsicherung:
    daten:bytes
    summe:str
    besitz:tuple
    dateisumme:str


@dataclass(frozen=True)
class Kontosicherung:
    profil:str
    summe:str


class Speicher:
    """Ein Schreiber. Einnahmen, Ausgaben und Belege in derselben SQLite-Transaktion."""
    def __init__(self,pfad,sicherung=None,getrennt=False):
        """`getrennt`: im Speicher rechnen, ein eigener Strang schreibt auf die Platte (schreiber.py). So läuft der Dienst."""
        self.getrennt=getrennt
        if getrennt:
            if sicherung is not None:
                Speicher(pfad,sicherung).db.close()
                sicherung=None
            from schreiber import Schreibbuch
            self.db=sqlite3.connect(":memory:",factory=Schreibbuch)
            self.db.einrichten(pfad)
        else:
            self.db=sqlite3.connect(pfad,timeout=2.)
        self.db.row_factory=sqlite3.Row
        self.namenspruefung=None  # Setzt die Verwaltung: dieselbe Antwort wie beim Tippen.
        if sicherung is not None:
            try:
                self._welt_laden(sicherung)
            except Exception:
                self.db.close()
                raise
        self.db.execute("PRAGMA journal_mode=DELETE")
        self.db.execute("PRAGMA synchronous=FULL")
        self.db.execute("PRAGMA foreign_keys=ON")
        pruefe(self.db.execute("PRAGMA user_version").fetchone()[0] in (0,1), "Schema nicht unterstützt.")
        self.db.executescript("""
        CREATE TABLE IF NOT EXISTS akteur (
            id INTEGER PRIMARY KEY,
            name TEXT NOT NULL UNIQUE,
            ticket TEXT NOT NULL UNIQUE,
            daten TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS ort (id INTEGER PRIMARY KEY,daten TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS eintrag (id INTEGER PRIMARY KEY,daten TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS gegner (id INTEGER PRIMARY KEY,daten TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS beleg (
            id INTEGER PRIMARY KEY, zeit INTEGER NOT NULL,
            held INTEGER NOT NULL REFERENCES akteur(id), nr INTEGER NOT NULL,
            typ TEXT NOT NULL, inhalt TEXT NOT NULL, UNIQUE(held,nr));
        CREATE TABLE IF NOT EXISTS meta (name TEXT PRIMARY KEY,wert INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS antwort (
            held INTEGER NOT NULL REFERENCES akteur(id), nr INTEGER NOT NULL,
            anfrage TEXT NOT NULL, ergebnis TEXT NOT NULL,
            beleg INTEGER NOT NULL REFERENCES beleg(id), PRIMARY KEY(held,nr));
        CREATE TABLE IF NOT EXISTS empfang (
            held INTEGER NOT NULL REFERENCES akteur(id), beleg INTEGER NOT NULL REFERENCES beleg(id),
            meldung TEXT NOT NULL, PRIMARY KEY(held,beleg));
        CREATE TABLE IF NOT EXISTS entfernt (
            held INTEGER PRIMARY KEY REFERENCES akteur(id), beleg INTEGER NOT NULL REFERENCES beleg(id));
        CREATE TABLE IF NOT EXISTS begleitung (
            art TEXT NOT NULL CHECK(art IN ('tier','wagen','auftrag')), kennung INTEGER NOT NULL,
            held INTEGER NOT NULL REFERENCES akteur(id), bis INTEGER NOT NULL,
            PRIMARY KEY(art,kennung));
        CREATE TABLE IF NOT EXISTS speicherprotokoll (
            id INTEGER PRIMARY KEY, zeit INTEGER NOT NULL, dauer REAL NOT NULL, buchungen INTEGER NOT NULL, wartezeit REAL NOT NULL);
        CREATE TABLE IF NOT EXISTS speicherstoerung (
            id INTEGER PRIMARY KEY, zeit INTEGER NOT NULL, dauer REAL NOT NULL, versuche INTEGER NOT NULL, art TEXT NOT NULL);
        CREATE INDEX IF NOT EXISTS reisegruppe ON begleitung(held);
        PRAGMA user_version=1;
        """)
        if self.db.execute("PRAGMA quick_check").fetchone()[0]!="ok":
            raise RuntimeError("Speicherprüfung fehlgeschlagen")

    # Ohne getrennten Schreiber steht alles auf der Platte, sobald die Buchung zurückkehrt: Es gibt nie etwas abzuwarten.
    @property
    def fest(self):return self.db.fest if self.getrennt else 0

    @property
    def wichtig(self):return self.db.wichtig if self.getrennt else 0

    @property
    def fehler(self):return self.db.fehler if self.getrennt else None

    @contextmanager
    def nebenbei(self):
        """Regelmäßiges Sichern von Ort und Zeit. Darauf muss keine Antwort warten."""
        if not self.getrennt:
            yield
            return
        vorher,self.db.nebenbei=self.db.nebenbei,True
        try:yield
        finally:self.db.nebenbei=vorher

    def zu_langsam(self):
        pruefe(not self.stockt(),"Die Welt speichert gerade sehr langsam. Bitte gleich noch einmal versuchen.")

    def messwerte(self):
        """Für die Verwaltung. None: Es schreibt kein eigener Strang."""
        if not self.getrennt:return None
        spaet=[dict(zeit=z,dauer=d,buchungen=n,wartezeit=w) for z,d,n,w in
               self.db.execute("SELECT zeit,dauer,buchungen,wartezeit FROM speicherprotokoll ORDER BY id DESC LIMIT 10")]
        gestoert=[dict(zeit=z,dauer=d,versuche=n,art=a) for z,d,n,a in
                  self.db.execute("SELECT zeit,dauer,versuche,art FROM speicherstoerung ORDER BY id DESC LIMIT 10")]
        return dict(self.db.messwerte.bild(),wartet=round(self.db.stau(),1),langsam=spaet,gestoert=gestoert)

    def protokollieren(self):
        """Langsames Speichern dauerhaft festhalten, höchstens 500 Zeilen. Läuft mit dem regelmäßigen Sichern."""
        behoben=self.db.messwerte.behoben if self.getrennt else ()
        if behoben:
            while behoben:
                self.db.execute("INSERT INTO speicherstoerung(zeit,dauer,versuche,art) VALUES(?,?,?,?)",behoben.popleft())
            self.db.execute("DELETE FROM speicherstoerung WHERE id<=(SELECT max(id) FROM speicherstoerung)-500")
        neu=self.db.messwerte.neu if self.getrennt else ()
        if neu:
            while neu:
                self.db.execute("INSERT INTO speicherprotokoll(zeit,dauer,buchungen,wartezeit) VALUES(?,?,?,?)",neu.popleft())
            self.db.execute("DELETE FROM speicherprotokoll WHERE id<=(SELECT max(id) FROM speicherprotokoll)-500")

    def stockt(self):
        from schreiber import STAU
        return self.getrennt and self.db.stau()>=STAU

    def verbinde(self,d,*,mit_beitritt=False):
        pruefe(d.keys() <= {"typ","version","teilbild","ticket","name","rolle","form","figurenId","herkunft","gestalt","antrag"},
               "Die Anmeldung übernimmt keine lokalen Spielstände.")
        pruefe(zahl(d.get("version"))==1,"Spielstand und Client benötigen dasselbe Protokoll.")
        ticket=d.get("ticket","")
        pruefe(type(ticket) is str and len(ticket)<=128,"Ungültige Anmeldung.")
        if ticket:
            s=self.db.execute("SELECT daten FROM akteur WHERE ticket=? AND id NOT IN (SELECT held FROM entfernt)",(digest(ticket),)).fetchone()
            pruefe(s,"Wiederanmeldung fehlgeschlagen.")
            return Held(**json.loads(s[0])),ticket
        from namen import zulaessig  # namen.py baut auf dieser Datei auf.
        n=(self.namenspruefung or zulaessig)(d.get("name"))
        profil=d.get("rolle")
        form=d.get("form")
        pruefe(isinstance(profil,str) and profil in TRACHT and form in ("m","w"),"Unbekanntes Profil.")
        # Einmal-Kennung des Spiels für diese neue Figur, zugleich ihr Ticket. Ging nur die Antwort verloren,
        # öffnet derselbe Antrag dieselbe Figur, statt an ihrem eigenen Namen zu scheitern.
        antrag=d.get("antrag","")
        pruefe(type(antrag) is str and (not antrag or ANTRAG.fullmatch(antrag)),"Ungültige Anmeldung.")
        if antrag:
            s=self.db.execute("SELECT name,daten FROM akteur WHERE ticket=? AND id NOT IN (SELECT held FROM entfernt)",(digest(antrag),)).fetchone()
            if s:
                pruefe(s[0]==n.casefold(),"Ungültige Anmeldung.")
                return Held(**json.loads(s[1])),antrag
        figur=zahl(d.get("figurenId",3 if form=="m" else 0),0,5)
        pruefe((figur>=3)==(form=="m"),"Modell und Körperform stimmen nicht überein.")
        try:
            aussehen=eigene_gestalt.lies(d.get("gestalt"))
        except ValueError as e:
            raise Halt(str(e)) from None
        ticket=antrag or secrets.token_urlsafe(32)
        try:
            with nullcontext() if mit_beitritt else self.db:
                ident=self.db.execute("INSERT INTO akteur(name,ticket,daten) VALUES(?,?,?)",
                                      (n.casefold(),digest(ticket),"{}")).lastrowid
                pruefe(ident<=SPIELER_MAX, "Keine weiteren Plätze.")
                h=Held(ident,n,profil,form,figurenId=figur,herkunft=zahl(d.get("herkunft",0),0,3),gestalt=aussehen)
                self.sichern([h])
        except sqlite3.IntegrityError:
            raise Halt("Name bereits vergeben.") from None
        return h,ticket

    def sichern(self,helden):
        self.db.executemany("UPDATE akteur SET daten=? WHERE id=?",
                            ((text(h.daten()),h.id) for h in helden))

    def grund(self,k,klasse):
        assert k in ("ort","eintrag","gegner")
        return {int(i):klasse(**json.loads(x)) for i,x in self.db.execute(f"SELECT id,daten FROM {k}")}

    def speichern(self,k,teile):
        assert k in ("ort","eintrag","gegner")
        self.db.executemany(f"INSERT INTO {k} VALUES(?,?) ON CONFLICT(id) DO UPDATE SET daten=excluded.daten",
                           ((x.id,text(vars(x))) for x in teile))

    def belegen(self,h,typ,inhalt,auftrag=None):
        return self.db.execute("INSERT INTO beleg(zeit,held,nr,typ,inhalt) VALUES(?,?,?,?,?)",
                (int(time.time()),h.id,h.nr if auftrag is None else auftrag,typ,text(inhalt))).lastrowid

    def antwort(self,held,anfrage):
        zeile=self.db.execute("SELECT anfrage,ergebnis FROM antwort WHERE held=? AND nr=?",
                              (held,anfrage["nr"])).fetchone()
        pruefe(zeile and zeile[0]==auftragsinhalt(anfrage),"Die Nummer gehört zu einem anderen oder abgelaufenen Auftrag.")
        return zeile[1]

    def quittieren(self,beleg,antworten,empfang):
        self.db.executemany("INSERT INTO antwort VALUES(?,?,?,?,?)",
                ((i,d["nr"],auftragsinhalt(d),antwort,beleg) for i,d,antwort in antworten))
        self.db.executemany("INSERT INTO empfang VALUES(?,?,?)",
                ((i,beleg,s) for i,s in empfang.items()))

    def zuletzt(self,held):
        return self.db.execute("SELECT beleg,meldung FROM empfang WHERE held=? ORDER BY beleg DESC LIMIT 1",
                               (held,)).fetchone()

    def besitzsummen(self,db=None):
        db=db or self.db
        # Bestände in der Auslage und reservierte Baukosten liegen nicht mehr im Beutel.
        gesamt=dict.fromkeys((*WAREN,"gold"),0)
        def zaehle(d):
            for ware,menge in d.items():
                pruefe(ware in gesamt and type(menge) is int and menge>=0,"Ungültiger Besitz.")
                gesamt[ware]+=menge
        for daten, in db.execute("SELECT daten FROM akteur"):
            h=json.loads(daten)
            zaehle(h["beutel"])
            zaehle({"gold":h["gold"]})
        for daten, in db.execute("SELECT daten FROM eintrag"):
            e=json.loads(daten)
            zaehle({e["ware"]:e["menge"]})
        for daten, in db.execute("SELECT daten FROM ort"):
            o=json.loads(daten)
            zaehle(o["kasse"])
            zaehle(o.get("baustelle",{}).get("reserviert",{}))
            zaehle({"gold":o.get("lohn",0)})
        import besitz
        besitz.zaehlen(db,zaehle)
        return tuple(sorted(gesamt.items()))

    def pruefsumme(self,db=None):
        # Beim SQLite-Backup dürfen sich Seitenzähler ändern. Daten und Belege müssen gleich bleiben.
        db=db or self.db
        import besitz
        wert=hashlib.sha256()
        for t in ("akteur","ort","eintrag","gegner","beleg","meta","antwort","empfang","entfernt","begleitung",*besitz.vorhanden(db)):
            for zeile in db.execute(f"SELECT * FROM {t} ORDER BY 1,2"):
                wert.update(text((t,tuple(zeile))).encode("utf8"))
        return wert.hexdigest()

    def welt_sichern(self):
        pruefe(not self.db.in_transaction,"Laufende Buchung zuerst beenden.")
        daten=self.db.serialize()
        return Weltsicherung(daten,self.pruefsumme(),self.besitzsummen(),hashlib.sha256(daten).hexdigest())

    def _welt_laden(self,s):
        # Ausschließlich in einen leeren Zielbestand. Niemals einen laufenden Markt zurücksetzen.
        pruefe(not self.db.execute("SELECT 1 FROM sqlite_master LIMIT 1").fetchone(),"Zielwelt ist nicht leer.")
        pruefe(isinstance(s,Weltsicherung) and hashlib.sha256(s.daten).hexdigest()==s.dateisumme,
               "Weltprüfung fehlgeschlagen.")
        quelle=sqlite3.connect(":memory:")
        try:
            quelle.deserialize(s.daten)
            pruefe(quelle.execute("PRAGMA integrity_check").fetchone()[0]=="ok" and
                   quelle.execute("PRAGMA user_version").fetchone()[0]==1 and
                   not quelle.execute("PRAGMA foreign_key_check").fetchone(),"Weltbestand unvollständig.")
            pruefe(self.pruefsumme(quelle)==s.summe and self.besitzsummen(quelle)==s.besitz,
                   "Prüfsumme oder Besitzsummen stimmen nicht.")
            quelle.backup(self.db)
            pruefe(self.pruefsumme()==s.summe and self.besitzsummen()==s.besitz,
                   "Wiederherstellung unvollständig.")
        finally:
            quelle.close()

    def _konto(self,held):
        s=self.db.execute("SELECT daten FROM akteur WHERE id=?",(zahl(held),)).fetchone()
        pruefe(s,"Figur fehlt.")
        return Held(**json.loads(s[0]))

    def konto_sichern(self,held):
        # Nur die Figur sichern. Ticket, Inventar, Fortschritt, aktueller Ort und Geld bleiben beim Konto.
        h=self._konto(held)
        profil=text({k:getattr(h,k) for k in ("id","name","rolle","form","figurenId","herkunft","gestalt")})
        return Kontosicherung(profil,digest(profil))

    def _korrektur(self,h,typ,details):
        nr=self.db.execute("SELECT MIN(nr) FROM beleg WHERE held=? AND nr<0",(h.id,)).fetchone()[0]
        return self.belegen(h,typ,details,(nr or 0)-1)

    def entfernen(self,held):
        # Zurückstellbare Entfernung. Bereits hinterlegte Marktware bleibt verkäuflich.
        with self.db:
            h=self._konto(held)
            pruefe(not self.db.execute("SELECT 1 FROM entfernt WHERE held=?",(held,)).fetchone(),
                   "Figur bereits entfernt.")
            b=self._korrektur(h,"entfernen",{"figur":held})
            self.db.execute("INSERT INTO entfernt VALUES(?,?)",(held,b))
        return b

    def konto_wiederherstellen(self,held,s):
        pruefe(isinstance(s,Kontosicherung) and digest(s.profil)==s.summe,"Kontoprüfung fehlgeschlagen.")
        with self.db:
            h=self._konto(held)
            original=self.db.execute("SELECT beleg FROM entfernt WHERE held=?",(held,)).fetchone()
            pruefe(original,"Figur nicht entfernt.")
            p=json.loads(s.profil)
            pruefe(p["id"]==held and p["name"]==h.name and p["rolle"]==h.rolle,
                   "Sicherung gehört zu einer anderen Figur.")
            h.form,h.figurenId,h.herkunft=p["form"],p["figurenId"],p["herkunft"]
            h.gestalt=p.get("gestalt",h.gestalt)
            self.sichern([h])
            b=self._korrektur(h,"wiederherstellen",{"gegenbeleg":original[0],"profil":s.summe})
            self.db.execute("DELETE FROM entfernt WHERE held=?",(held,))
            self.quittieren(b,[],{held:"Figur wiederhergestellt. Aktueller Besitz beibehalten."})
        return b
