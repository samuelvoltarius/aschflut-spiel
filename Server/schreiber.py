"""Trennt das Schreiben auf die Platte von Netz und Takt (O109).

Die Welt rechnet in einer SQLite-Datenbank im Speicher. Jede abgeschlossene Buchung geht als Folge genau derselben Befehle an
einen eigenen Strang, der sie in derselben Reihenfolge und unteilbar in die Datei einspielt. `folge` zählt die Buchungen,
`fest` nennt die letzte, die sicher auf der Platte steht. Der Dienst bestätigt nichts, was noch nicht `fest` ist.

Ein Absturz hinterlässt in der Datei immer einen Anfang der Buchungsfolge: alles bis zu einer Buchung, danach nichts.
Weicht die Datei beim Einspielen auch nur in einer Zeilenzahl oder Nummer ab, hält der Schreiber an, und die Welt sperrt sich.

Hält ein anderes Programm Datei oder Journal kurz fest, wiederholt der Schreiber dasselbe Bündel bis zu `GEDULD` Sekunden (O133).
Jedes Bündel trägt eine laufende Marke im Dateikopf (`application_id`), die nur zusammen mit ihm gilt. So steht nach einem Fehler
beim Abschließen fest, ob es schon in der Datei ist. Der Änderungszähler von SQLite daneben verrät jede fremde Buchung.
"""
import logging
import re
import sqlite3
import threading
import time
from collections import deque

GRENZE = 1.      # Sekunden. Dauert ein Festschreiben länger, steht es im Protokoll und in der Verwaltung.
STAU = 20.       # Wartet die älteste Buchung länger, nimmt die Welt vorerst nichts Neues an.
GEDULD = 60.     # So lange wird ein vorübergehender Fehler wiederholt. Danach hält die Welt geordnet an.
VORUEBERGEHEND = {sqlite3.SQLITE_BUSY, sqlite3.SQLITE_LOCKED, sqlite3.SQLITE_IOERR, sqlite3.SQLITE_FULL, sqlite3.SQLITE_CANTOPEN, sqlite3.SQLITE_PROTOCOL}
BUENDEL = 400    # Wartende Buchungen gehen zusammen in ein Festschreiben, auch das ganz oder gar nicht.
AENDERT = re.compile(r"\s*(INSERT|UPDATE|DELETE|REPLACE|CREATE|ALTER|DROP)\b", re.I)
EINFUEGEN = re.compile(r"\s*(?:INSERT(?:\s+OR\s+\w+)?|REPLACE)\s+INTO\s+\"?(\w+)", re.I)
EINSTELLUNG = re.compile(r"\s*PRAGMA\s+(secure_delete|user_version|foreign_keys)\s*=", re.I)


class Messwerte:
    """Dauer je Festschreiben und Wartezeit je Buchung, nur im Speicher."""
    def __init__(self):
        self.anzahl = self.buchungen = 0
        self.summe = self.laengste = self.wartezeit = 0.
        self.neu = deque(maxlen=50)      # Noch nicht im Speicherprotokoll der Welt.
        self.langsame = 0
        self.stoerung = None             # Läuft gerade: (seit, Art, Versuche)
        self.stoerungen = 0
        self.behoben = deque(maxlen=50)  # Noch nicht in der Tabelle: (Zeit, Dauer, Versuche, Art)

    def nimm(self, dauer, buchungen, wartezeit):
        self.anzahl += 1
        self.buchungen += buchungen
        self.summe += dauer
        self.laengste, self.wartezeit = max(self.laengste, dauer), max(self.wartezeit, wartezeit)
        if max(dauer, wartezeit)>GRENZE:
            self.langsame += 1
            self.neu.append((int(time.time()), round(dauer, 2), buchungen, round(wartezeit, 2)))
            logging.warning("Speichern dauert: %.2f s für %d Buchungen, die älteste wartete %.2f s", dauer, buchungen, wartezeit)

    def bild(self):
        return dict(anzahl=self.anzahl, buchungen=self.buchungen, mittel=round(1000*self.summe/self.anzahl, 1) if self.anzahl else 0, laengste=round(self.laengste, 2),
                    wartezeit=round(self.wartezeit, 2), langsame=self.langsame, grenze=GRENZE,
                    stoerungen=self.stoerungen, stoerung=self._laufend(self.stoerung))

    @staticmethod
    def _laufend(s):
        return dict(seit=round(time.time()-s[0], 1), art=s[1], versuche=s[2], geduld=GEDULD) if s else None


def voruebergehend(e):
    """Erweiterte Fehlernummern tragen die Art in den unteren acht Bit."""
    return isinstance(e, sqlite3.Error) and (getattr(e, "sqlite_errorcode", None) or 0)&0xff in VORUEBERGEHEND


class Schreibbuch(sqlite3.Connection):
    """Verhält sich für die Spielregeln wie die gewöhnliche Verbindung zur Datei."""
    def einrichten(self, pfad):
        self.befehle, self.folge, self.fest, self.wichtig = [], 0, 0, 0
        self.nebenbei = False     # Regelmäßiges Sichern bestätigt niemandem etwas, darauf wartet also auch niemand.
        self.unklar = False
        self.bremse = None        # Nur für Prüfungen: läuft im Schreibstrang vor jedem Festschreiben.
        self.fehler = None
        self.messwerte = Messwerte()
        self.rufe = []            # Wird im Schreibstrang gerufen, sobald `fest` steigt oder etwas scheitert.
        self.schlange, self.sperre = deque(), threading.Condition()
        self.schluss = False
        self.platte = sqlite3.connect(pfad, timeout=5., check_same_thread=False, isolation_level=None)
        self.platte.execute("PRAGMA journal_mode=DELETE")
        self.platte.execute("PRAGMA synchronous=FULL")
        self.platte.execute("PRAGMA foreign_keys=ON")
        self.platte.backup(self)
        # Bleibt offen bis nach `platte`: Unter Linux gäbe das Schließen sonst deren Dateisperren frei.
        self.kopf = open(pfad, "rb", buffering=0) if str(pfad)!=":memory:" else None
        self.stand = 0
        self.marke = self._marke()
        self.stand = self._zaehler()
        self.ohne = None          # Tabellen ohne laufende Nummer
        self.strang = threading.Thread(target=self._schreiben, name="Schreiber", daemon=True)
        self.strang.start()

    # ---- Seite der Welt
    def _merke(self, sql, werte, vorher, zeiger):
        zahl = self.total_changes-vorher
        if AENDERT.match(sql) or EINSTELLUNG.match(sql):
            # `lastrowid` gilt nur für eine wirklich neue, nummerierte Zeile. Sonst steht dort die Nummer
            # irgendeines früheren INSERT, vielleicht eines zurückgerollten, das die Datei nie gesehen hat.
            # Auch nach einem ON CONFLICT DO UPDATE.
            t = EINFUEGEN.match(sql) if zahl and "ON CONFLICT" not in sql.upper() else None
            neu = t and t[1].lower() not in self.ohne_nummer()
            self.befehle.append((sql, werte, zahl, zeiger.lastrowid if neu else None))
        elif zahl:
            # Eine Änderung, die hier niemand erkennt, darf nie nur im Speicher stehen.
            self.unklar = True
            if not self.in_transaction:   # Schon festgeschrieben, zurückrollen geht nicht mehr. Ab hier bucht niemand mehr.
                self.fehler = RuntimeError("Unerkannte Änderung")
                raise self.fehler

    def ohne_nummer(self):
        if self.ohne is None:
            self.ohne = {r[0].lower() for r in super().execute("SELECT name,sql FROM sqlite_master WHERE type='table'") if "WITHOUT ROWID" in (r[1] or "").upper()}
        return self.ohne

    def execute(self, sql, werte=()):
        wort = sql.strip().rstrip(";").upper()
        if wort=="COMMIT":
            self.commit()
            return self
        if wort=="ROLLBACK":
            self.rollback()
            return self
        werte = dict(werte) if isinstance(werte, dict) else tuple(werte)
        vorher = self.total_changes
        zeiger = super().execute(sql, werte)
        self._merke(sql, werte, vorher, zeiger)
        if self.befehle and not self.in_transaction:
            self._abgeben()
        return zeiger

    def executemany(self, sql, reihen):
        """Zeile für Zeile, damit auch nach einem Fehler mittendrin feststeht, was gilt."""
        zeiger = None
        for werte in reihen:
            zeiger = self.execute(sql, werte)
        return zeiger

    def executescript(self, sql):
        self.commit()
        zeiger = super().executescript(sql)
        self.befehle.append((sql, None, None, None))
        self.ohne = None
        self._abgeben()
        return zeiger

    def commit(self):
        if self.unklar or self.fehler:
            super().rollback()
            self.befehle, self.unklar = [], False
            raise RuntimeError("Die Buchung lässt sich nicht sicher auf die Platte bringen.")
        super().commit()
        self._abgeben()

    def rollback(self):
        super().rollback()
        self.befehle, self.unklar = [], False

    def __exit__(self, art, fehler, spur):
        if art is None:
            try:
                self.commit()
            except BaseException:
                self.rollback()
                raise
        else:
            self.rollback()
        return False

    def _abgeben(self):
        if not self.befehle:
            return
        self.folge += 1
        if not self.nebenbei:
            self.wichtig = self.folge
        with self.sperre:
            self.schlange.append((self.folge, self.befehle, time.monotonic()))
            self.sperre.notify_all()
        self.befehle = []

    def stau(self):
        """Seit wie vielen Sekunden die älteste Buchung auf die Platte wartet."""
        with self.sperre:
            return time.monotonic()-self.schlange[0][2] if self.schlange else 0.

    def fertig(self, frist=None):
        """Wartet, bis alles bisher Gebuchte auf der Platte steht. Nur beim Start und beim Beenden, nie im Takt."""
        with self.sperre:
            da = self.sperre.wait_for(lambda:self.fest>=self.folge or self.fehler, frist)
        if self.fehler:
            raise RuntimeError("Speichern auf der Platte gescheitert") from self.fehler
        return bool(da)

    def close(self):
        try:
            if self.strang.is_alive():
                self.fertig()
        finally:
            with self.sperre:
                self.schluss = True
                self.sperre.notify_all()
            self.strang.join()
            self.platte.close()
            if self.kopf:
                self.kopf.close()
            super().close()

    # ---- Schreibstrang. Nur er benutzt `platte`.
    def _marke(self):
        return self.platte.execute("PRAGMA application_id").fetchone()[0]

    def _zaehler(self):
        """Änderungszähler im Dateikopf. Jede Buchung, auch eine fremde, erhöht ihn um eins."""
        if self.kopf is None:        # Nur in Prüfungen: Ohne Datei schreibt auch kein anderer hinein.
            return self.stand+(self._marke()!=self.marke)
        try:
            self.kopf.seek(24)
            return int.from_bytes(self.kopf.read(4), "big")
        except OSError as e:
            f = sqlite3.OperationalError("Dateikopf nicht lesbar")
            f.sqlite_errorcode, f.sqlite_errorname = sqlite3.SQLITE_IOERR, "SQLITE_IOERR"
            raise f from e

    def _versuch(self, teil, marke):
        """Bringt das Bündel genau einmal in die Datei, auch wenn ein früherer Versuch schon gelungen war."""
        if self.platte.in_transaction:
            self.platte.execute("ROLLBACK")
        self.platte.execute("BEGIN IMMEDIATE")   # Rollt zuerst ein liegengebliebenes Journal zurück.
        da, stand = self._marke(), self._zaehler()
        danach = (self.stand+1)&0xffffffff
        if (da, stand)==(marke, danach):
            self.platte.execute("ROLLBACK")      # Nur die Meldung über den Erfolg war gescheitert.
        elif (da, stand)!=(self.marke, self.stand):
            raise RuntimeError("Ein anderes Programm hat die Weltdatei verändert")
        else:
            if teil[0][1][0][1] is None:
                self.platte.execute("ROLLBACK")
                self.platte.executescript("BEGIN IMMEDIATE;\n"+teil[0][1][0][0])
            else:
                for _, befehle, _ in teil:
                    self._einspielen(befehle)
            self.platte.execute(f"PRAGMA application_id={marke}")
            if self.bremse:
                self.bremse()
            self.platte.execute("COMMIT")
        self.marke, self.stand = marke, danach

    def _festschreiben(self, teil):
        """None oder der Fehler, der nicht vorübergeht."""
        marke, m, seit, versuche = (self.marke+1)&0x7fffffff, self.messwerte, None, 0
        while True:
            try:
                self._versuch(teil, marke)
            except BaseException as e:
                versuche += 1
                art = getattr(e, "sqlite_errorname", None) or type(e).__name__
                jetzt = time.monotonic()
                if seit is None:
                    seit, uhr = jetzt, time.time()
                if not voruebergehend(e) or jetzt-seit>=GEDULD:
                    logging.error("Speichern auf der Platte gescheitert: %s nach %d Versuchen in %.1f s", art, versuche, jetzt-seit)
                    return e
                if versuche==1:
                    m.stoerungen += 1
                m.stoerung = (uhr, art, versuche)
                logging.warning("Speichern vorübergehend gestört: %s, Versuch %d wird wiederholt, seit %.1f s", art, versuche, jetzt-seit)
                time.sleep(min(2., .05*2**min(versuche, 6)))
                continue
            if versuche:
                dauer = time.monotonic()-seit
                m.behoben.append((int(uhr), round(dauer, 2), versuche, m.stoerung[1]))
                m.stoerung = None
                logging.warning("Speichern geht wieder nach %.1f s, %d Fehlversuche. Nichts ging verloren.", dauer, versuche)
            return None

    def _einspielen(self, befehle):
        for sql, werte, zahl, nummer in befehle:
            vorher = self.platte.total_changes
            zeiger = self.platte.execute(sql, werte)
            if self.platte.total_changes-vorher!=zahl or nummer is not None and zeiger.lastrowid!=nummer:
                raise RuntimeError("Datei und Speicher weichen voneinander ab")

    def _schreiben(self):
        while True:
            with self.sperre:
                self.sperre.wait_for(lambda:self.schlange or self.schluss)
                if self.schluss:
                    return
                teil = []
                for posten in self.schlange:
                    skript = posten[1][0][1] is None
                    if teil and (skript or len(teil)>=BUENDEL):
                        break
                    teil.append(posten)
                    if skript:    # Skripte legen beim Start Tabellen an und schließen selbst ab.
                        break
            t = time.monotonic()
            fehler = self._festschreiben(teil)
            if fehler is not None:
                try:
                    if self.platte.in_transaction:
                        self.platte.execute("ROLLBACK")
                except sqlite3.Error:
                    pass
                with self.sperre:
                    self.fehler = fehler
                    self.sperre.notify_all()
                self._melden()
                return
            ende = time.monotonic()
            self.messwerte.nimm(ende-t, len(teil), ende-teil[0][2])
            with self.sperre:
                for _ in teil:
                    self.schlange.popleft()
                self.fest = teil[-1][0]
                self.sperre.notify_all()
            self._melden()

    def _melden(self):
        for ruf in list(self.rufe):
            try:
                ruf()
            except RuntimeError:    # Der Dienst ist schon beendet.
                pass
