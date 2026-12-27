"""Konten, Rechte, Sitzungen, Einmal-Links, Meldungen, Neuigkeiten und Protokoll der Website.

Eigene Datenbank, getrennt von der Welt. Figuren, Münzen und Waren stehen hier nirgends.
"""
from __future__ import annotations
import base64
import contextlib
import hashlib
import hmac
import json
import re
import secrets
import sqlite3
import struct
import threading
import time
from pathlib import Path
from urllib.parse import quote
from cryptography.fernet import Fernet

ROLLEN = ("spieler", "support", "moderation", "administration")
ROLLENNAME = {"spieler":"Spieler", "support":"Support", "moderation":"Moderation", "administration":"Administration"}
RECHTE = {
    "konten":1, "sitzungen":1, "reset":1, "figuren":1, "heimholen":1, "meldungen":1, "dienst":1,
    "sperren":2, "figurSperren":2, "figurEntsperren":2, "umbenennen":2, "ortUmbenennen":2, "gildeUmbenennen":2, "versetzen":2, "auktionen":2, "stumm":2, "stummEnde":2, "durchsage":2, "chat":2,
    "mail":3, "rollen":3, "korrektur":3, "entfernen":3, "wiederherstellen":3, "neuigkeiten":3, "protokoll":3, "server":3, "chatRegel":3,
}
TAG = 86400
RUHE = {"spieler":14*TAG, "verwaltung":8*3600}
FRISCH = 600
LOESCHFRIST = 14*TAG
LINK = {"bestaetigen":TAG, "kennwort":1800, "mailwechsel":3600}
HAEUFIG = {"passwort", "password", "kennwort", "123456", "1234567890", "qwertz", "qwerty", "hallo", "schalke", "iloveyou", "aschflut", "willkommen"}

SCHEMA = """
PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL; PRAGMA foreign_keys=ON;
CREATE TABLE IF NOT EXISTS konto (
    id TEXT PRIMARY KEY, mail TEXT NOT NULL UNIQUE, kennwort TEXT NOT NULL, bestaetigt INTEGER NOT NULL DEFAULT 0,
    angelegt INTEGER NOT NULL, zuletzt INTEGER, loeschen_ab INTEGER,
    gesperrt INTEGER NOT NULL DEFAULT 0, sperre_bis INTEGER, sperre_grund TEXT);
CREATE TABLE IF NOT EXISTS recht (
    konto TEXT PRIMARY KEY REFERENCES konto(id) ON DELETE CASCADE,
    rolle TEXT NOT NULL CHECK(rolle IN ('support','moderation','administration')), seit INTEGER NOT NULL, durch TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS zweitfaktor (
    konto TEXT PRIMARY KEY REFERENCES konto(id) ON DELETE CASCADE, geheim BLOB NOT NULL,
    aktiv INTEGER NOT NULL DEFAULT 0, letzter INTEGER NOT NULL DEFAULT 0, notcodes TEXT NOT NULL DEFAULT '[]');
CREATE TABLE IF NOT EXISTS sitzung (
    marke TEXT PRIMARY KEY, nr TEXT NOT NULL UNIQUE, konto TEXT NOT NULL REFERENCES konto(id) ON DELETE CASCADE, csrf TEXT NOT NULL,
    angelegt INTEGER NOT NULL, zuletzt INTEGER NOT NULL, geraet TEXT NOT NULL, zwei INTEGER NOT NULL DEFAULT 0,
    frisch INTEGER NOT NULL DEFAULT 0, hinweis TEXT);
CREATE INDEX IF NOT EXISTS sitzungkonto ON sitzung(konto);
CREATE TABLE IF NOT EXISTS einmallink (
    marke TEXT PRIMARY KEY, konto TEXT NOT NULL REFERENCES konto(id) ON DELETE CASCADE, zweck TEXT NOT NULL, bis INTEGER NOT NULL, daten TEXT);
CREATE TABLE IF NOT EXISTS versuch (schluessel TEXT NOT NULL, zeit REAL NOT NULL);
CREATE INDEX IF NOT EXISTS versuchzeit ON versuch(schluessel,zeit);
CREATE TABLE IF NOT EXISTS neuigkeit (
    id INTEGER PRIMARY KEY AUTOINCREMENT, titel TEXT NOT NULL, inhalt TEXT NOT NULL, zeit INTEGER NOT NULL, offen INTEGER NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS protokoll (
    id INTEGER PRIMARY KEY AUTOINCREMENT, zeit INTEGER NOT NULL, wer TEXT NOT NULL, rolle TEXT NOT NULL, was TEXT NOT NULL,
    ziel TEXT NOT NULL, grund TEXT NOT NULL, ergebnis TEXT NOT NULL, siegel TEXT NOT NULL);
CREATE TRIGGER IF NOT EXISTS protokoll_fest BEFORE UPDATE ON protokoll BEGIN SELECT RAISE(ABORT,'Das Protokoll ist unveränderlich.'); END;
CREATE TRIGGER IF NOT EXISTS protokoll_bleibt BEFORE DELETE ON protokoll BEGIN SELECT RAISE(ABORT,'Das Protokoll ist unveränderlich.'); END;
"""


class Nein(ValueError):
    """Verständliche Ablehnung. `feld` nennt die Stelle im Formular."""
    def __init__(self, text, feld=""):
        super().__init__(text)
        self.feld = feld


def abdruck(s):
    return hashlib.sha256(s.encode()).hexdigest()


# Kennwörter: scrypt, 32 MiB je Prüfung, höchstens vier zugleich.
_SCRYPT = dict(n=2**15, r=8, p=3)
_platz = threading.BoundedSemaphore(4)


def _rechne(kennwort, salz, n, r, p):
    with _platz:
        return hashlib.scrypt(kennwort.encode(), salt=salz, n=n, r=r, p=p, maxmem=129*n*r+2**20, dklen=32)


def verschluesseln(kennwort):
    salz = secrets.token_bytes(16)
    s = _SCRYPT
    return "$".join(("scrypt", str(s["n"]), str(s["r"]), str(s["p"]), salz.hex(), _rechne(kennwort, salz, **s).hex()))


def stimmt(kennwort, gespeichert):
    _, n, r, p, salz, wert = gespeichert.split("$")
    return hmac.compare_digest(_rechne(kennwort, bytes.fromhex(salz), int(n), int(r), int(p)).hex(), wert)


def kennwort_pruefen(k, mail=""):
    if type(k) is not str or len(k)<10:
        raise Nein("Mindestens zehn Zeichen. Ein kurzer Satz ist leicht zu merken und schwer zu raten.", "kennwort")
    if len(k)>200:
        raise Nein("Höchstens 200 Zeichen.", "kennwort")
    klein = k.casefold()
    rest = klein
    for w in HAEUFIG|({mail.split("@")[0]} if len(mail.split("@")[0])>3 else set()):
        rest = rest.replace(w, "")
    if len(set(klein))<5 or len(rest)<6:
        raise Nein("Das ist zu leicht zu erraten. Nimm mehrere Wörter, die nichts miteinander zu tun haben.", "kennwort")
    return k


def mail_pruefen(m):
    m = (m or "").strip()
    if len(m)>200 or not re.fullmatch(r"[^\s@<>\",;:\\]+@[^\s@<>\",;:\\]+\.[^\s@<>\",;:\\.]{2,}", m):
        raise Nein("Das sieht nicht nach einer E-Mail-Adresse aus. Beispiel: name@anbieter.at", "mail")
    return m.casefold()


def totp(geheim, schritt):
    h = hmac.new(geheim, struct.pack(">Q", schritt), hashlib.sha1).digest()
    o = h[-1]&15
    return f"{(struct.unpack('>I', h[o:o+4])[0]&0x7fffffff)%1000000:06d}"


class Konten:
    def __init__(self, ordner, uhr=time.time):
        self.ordner = Path(ordner)
        self.ordner.mkdir(parents=True, exist_ok=True)
        self.uhr = uhr
        schl = self.ordner/"website.schluessel"
        if not schl.exists():
            schl.write_bytes(Fernet.generate_key())
        self.schluessel = schl.read_bytes().strip()
        self.tresor = Fernet(self.schluessel)
        self.sperre = threading.RLock()
        self.db = sqlite3.connect(self.ordner/"konten.db", check_same_thread=False, isolation_level=None, timeout=5)
        self.db.row_factory = sqlite3.Row
        # Mit Mitschrift (WAL) kostet eine Buchung einen Plattenzugriff statt mehrerer. `leicht` spart auch den, siehe dort.
        self.db.execute("PRAGMA journal_mode=WAL")
        self.db.execute("PRAGMA synchronous=FULL")
        self.db.executescript(SCHEMA)
        self.attrappe = verschluesseln(secrets.token_hex(16))

    def jetzt(self):
        return int(self.uhr())

    def eins(self, sql, *w):
        with self.sperre:
            return self.db.execute(sql, w).fetchone()

    def alle(self, sql, *w):
        with self.sperre:
            return self.db.execute(sql, w).fetchall()

    def tu(self, sql, *w):
        with self.sperre:
            return self.db.execute(sql, w)

    class _Block:
        def __init__(self, k): self.k = k
        def __enter__(self):
            self.k.sperre.acquire(); self.k.db.execute("BEGIN IMMEDIATE"); return self.k
        def __exit__(self, art, *_):
            try: self.k.db.execute("ROLLBACK" if art else "COMMIT")
            finally: self.k.sperre.release()

    def block(self):
        return self._Block(self)

    @contextlib.contextmanager
    def leicht(self):
        """Für Zähler und Hinweise, die bei jedem Knopfdruck anfallen: gilt sofort, wartet aber nicht auf die Platte (O85).

        Ein Absturz der Website verliert nichts. Nur ein Stromausfall kann die letzten Sekunden kosten. Alles andere, etwa
        Konten, Kennwörter, Rechte und Protokoll, wird weiter erst nach dem Festschreiben bestätigt."""
        with self.sperre:
            self.db.execute("PRAGMA synchronous=NORMAL")
            try:
                yield
            finally:
                self.db.execute("PRAGMA synchronous=FULL")

    def zeichen(self, *teile):
        return hmac.new(self.schluessel, "\0".join(teile).encode(), hashlib.sha256).hexdigest()

    # Begrenzung
    def bremse(self, was, wer, anzahl, dauer):
        """Zählt den Versuch und lehnt ab, wenn es zu viele waren. Adressen werden nur als Abdruck gespeichert."""
        s, t = self.zeichen("bremse", was, wer), self.uhr()
        with self.leicht(), self.block():
            self.db.execute("DELETE FROM versuch WHERE zeit<?", (t-TAG,))
            n = self.db.execute("SELECT count(*) FROM versuch WHERE schluessel=? AND zeit>?", (s, t-dauer)).fetchone()[0]
            if n<anzahl:
                self.db.execute("INSERT INTO versuch VALUES(?,?)", (s, t))
        if n>=anzahl:
            raise Nein(f"Das waren zu viele Versuche. In etwa {max(1, dauer//60)} Minuten geht es weiter.")

    def entbremsen(self, was, wer):
        self.tu("DELETE FROM versuch WHERE schluessel=?", self.zeichen("bremse", was, wer))

    # Briefe: nichts verlässt den Rechner.
    def brief(self, an, betreff, inhalt):
        d = self.ordner/"briefe"
        d.mkdir(exist_ok=True)
        (d/f"{time.strftime('%Y%m%d-%H%M%S')}-{secrets.token_hex(3)}.txt").write_text(f"An: {an}\nBetreff: {betreff}\n\n{inhalt}\n", encoding="utf8")

    def link(self, konto, zweck, daten=None):
        m = secrets.token_urlsafe(32)
        with self.block():
            self.db.execute("DELETE FROM einmallink WHERE bis<? OR konto=? AND zweck=?", (self.jetzt(), konto, zweck))
            self.db.execute("INSERT INTO einmallink VALUES(?,?,?,?,?)", (abdruck(m), konto, zweck, self.jetzt()+LINK[zweck], daten))
        return m

    def link_da(self, m, zweck):
        return self.eins("SELECT * FROM einmallink WHERE marke=? AND zweck=? AND bis>?", abdruck(m), zweck, self.jetzt())

    def _einloesen(self, m, zweck):
        r = self.link_da(m, zweck)
        if not r or self.db.execute("DELETE FROM einmallink WHERE marke=?", (abdruck(m),)).rowcount!=1:
            raise Nein("Dieser Link ist abgelaufen oder schon benutzt. Fordere einfach einen neuen an.")
        return r

    # Konto
    def registrieren(self, mail, kennwort, basis):
        """Schreibt den Brief und liefert den Weg daraus. Zeigen darf ihn nur der Testbetrieb (Seite.testbetrieb)."""
        mail = mail_pruefen(mail)
        kennwort_pruefen(kennwort, mail)
        wert = verschluesseln(kennwort)  # Immer rechnen, damit die Dauer nichts über vorhandene Konten verrät.
        da = self.eins("SELECT id,bestaetigt FROM konto WHERE mail=?", mail)
        if da and da["bestaetigt"]:
            self.brief(mail, "Du hast schon ein Aschflut-Konto", f"Mit dieser Adresse wollte sich gerade jemand registrieren. Dein Konto gibt es schon.\n\nAnmelden: {basis}/anmelden\nKennwort vergessen: {basis}/vergessen\n\nWarst du das nicht, musst du nichts tun.")
            return "/anmelden"
        i = da["id"] if da else secrets.token_hex(16)
        if da:
            self.tu("UPDATE konto SET kennwort=? WHERE id=? AND bestaetigt=0", wert, i)
        else:
            self.tu("INSERT INTO konto(id,mail,kennwort,angelegt) VALUES(?,?,?,?)", i, mail, wert, self.jetzt())
        m = self.link(i, "bestaetigen")
        self.brief(mail, "Bestätige dein Aschflut-Konto", f"Fast geschafft. Bestätige deine Adresse innerhalb von 24 Stunden:\n\n{basis}/bestaetigen/{m}\n\nHast du dich nicht registriert, wirf diese Nachricht weg. Ohne Bestätigung entsteht kein nutzbares Konto.")
        return f"/bestaetigen/{m}"

    def bestaetigen(self, m):
        with self.block():
            r = self._einloesen(m, "bestaetigen")
            self.db.execute("UPDATE konto SET bestaetigt=1 WHERE id=?", (r["konto"],))
        return r["konto"]

    def anmelden(self, mail, kennwort, herkunft):
        mail = (mail or "").strip().casefold()[:200]
        self.bremse("ort", herkunft, 30, 900)
        self.bremse("anmelden", mail, 6, 900)
        k = self.eins("SELECT * FROM konto WHERE mail=?", mail)
        gut = stimmt(kennwort[:200] if type(kennwort) is str else "", k["kennwort"] if k else self.attrappe)
        if not (k and gut):
            raise Nein("E-Mail oder Kennwort passen nicht zusammen. Prüfe beides oder setze das Kennwort neu.", "kennwort")
        if not k["bestaetigt"]:
            raise Nein("Deine Adresse ist noch nicht bestätigt. Der Link steckt in der Nachricht, die du bekommen hast. Registriere dich mit derselben Adresse noch einmal, dann kommt ein neuer.")
        self.entbremsen("anmelden", mail)
        s = self.sperrtext(k)
        if s:
            raise Nein(s)
        return k

    def sperrtext(self, k):
        if not k["gesperrt"] or (k["sperre_bis"] and k["sperre_bis"]<=self.jetzt()):
            return ""
        bis = f" bis {time.strftime('%d.%m.%Y, %H:%M Uhr', time.localtime(k['sperre_bis']))}" if k["sperre_bis"] else " auf unbestimmte Zeit"
        return f"Dieses Konto ist{bis} gesperrt. Grund: {k['sperre_grund']}. Einspruch geht über die Hilfeseite."

    def vergessen(self, mail, basis):
        mail = mail_pruefen(mail)
        self.bremse("vergessen", mail, 3, 3600)
        k = self.eins("SELECT id FROM konto WHERE mail=? AND bestaetigt=1", mail)
        if k:
            self.reset_senden(k["id"], basis)

    def reset_senden(self, konto, basis):
        k = self.eins("SELECT mail FROM konto WHERE id=?", konto)
        m = self.link(konto, "kennwort")
        self.brief(k["mail"], "Neues Kennwort für Aschflut", f"Hier legst du ein neues Kennwort fest. Der Link gilt 30 Minuten und genau einmal:\n\n{basis}/neu/{m}\n\nHast du das nicht angefordert, musst du nichts tun. Dein altes Kennwort gilt weiter.")

    def neues_kennwort(self, m, kennwort):
        r = self.link_da(m, "kennwort")
        if r:
            kennwort_pruefen(kennwort, self.eins("SELECT mail FROM konto WHERE id=?", r["konto"])["mail"])
        wert = verschluesseln(kennwort or "")
        with self.block():
            r = self._einloesen(m, "kennwort")
            self.db.execute("UPDATE konto SET kennwort=? WHERE id=?", (wert, r["konto"]))
            self.db.execute("DELETE FROM sitzung WHERE konto=?", (r["konto"],))
        self.entbremsen("anmelden", self.eins("SELECT mail FROM konto WHERE id=?", r["konto"])["mail"])
        return r["konto"]

    def kennwort_da(self, konto, kennwort):
        self.bremse("bestaetigung", konto, 6, 900)
        if not stimmt((kennwort or "")[:200], self.eins("SELECT kennwort FROM konto WHERE id=?", konto)["kennwort"]):
            raise Nein("Das Kennwort stimmt nicht.", "alt")
        self.entbremsen("bestaetigung", konto)

    def kennwort_wechseln(self, konto, alt, neu, behalten):
        self.kennwort_da(konto, alt)
        kennwort_pruefen(neu, self.eins("SELECT mail FROM konto WHERE id=?", konto)["mail"])
        wert = verschluesseln(neu)
        with self.block():
            self.db.execute("UPDATE konto SET kennwort=? WHERE id=?", (wert, konto))
            self.db.execute("DELETE FROM sitzung WHERE konto=? AND marke!=?", (konto, behalten))

    # Sitzungen
    def rolle(self, konto):
        r = self.eins("SELECT rolle FROM recht WHERE konto=?", konto)
        return r[0] if r else "spieler"

    def sitzung_neu(self, konto, geraet, zwei=0):
        m = secrets.token_urlsafe(32)
        t = self.jetzt()
        with self.block():
            self.db.execute("DELETE FROM sitzung WHERE zuletzt<?", (t-RUHE["spieler"],))
            self.db.execute("INSERT INTO sitzung(marke,nr,konto,csrf,angelegt,zuletzt,geraet,zwei) VALUES(?,?,?,?,?,?,?,?)",
                            (abdruck(m), secrets.token_hex(6), konto, secrets.token_urlsafe(24), t, t, geraet[:60], zwei))
            self.db.execute("UPDATE konto SET zuletzt=? WHERE id=?", (t, konto))
        return m

    def sitzung(self, m):
        if not m or len(m)>100:
            return None
        s = self.eins("SELECT s.*,k.mail,k.gesperrt,k.sperre_bis,k.sperre_grund,k.loeschen_ab,k.angelegt AS seit FROM sitzung s JOIN konto k ON k.id=s.konto WHERE marke=?", abdruck(m))
        if not s:
            return None
        t = self.jetzt()
        rolle = self.rolle(s["konto"])
        if s["zuletzt"]<t-RUHE["spieler" if rolle=="spieler" else "verwaltung"] or self.sperrtext(s):
            self.tu("DELETE FROM sitzung WHERE marke=?", s["marke"])
            return None
        if s["zuletzt"]<t-60:
            with self.leicht():
                self.tu("UPDATE sitzung SET zuletzt=? WHERE marke=?", t, s["marke"])
        return dict(s, rolle=rolle)

    def sitzungen(self, konto):
        return self.alle("SELECT nr,marke,angelegt,zuletzt,geraet FROM sitzung WHERE konto=? ORDER BY zuletzt DESC", konto)

    def abmelden(self, konto, nr=None, ausser=None):
        if nr:
            return self.tu("DELETE FROM sitzung WHERE konto=? AND nr=?", konto, nr).rowcount
        return self.tu("DELETE FROM sitzung WHERE konto=? AND marke!=?", konto, ausser or "").rowcount

    def hinweis(self, marke, art, text):
        with self.leicht():
            self.tu("UPDATE sitzung SET hinweis=? WHERE marke=?", json.dumps([art, text]), marke)

    def hinweis_holen(self, s):
        if s and s.get("hinweis"):
            with self.leicht():
                self.tu("UPDATE sitzung SET hinweis=NULL WHERE marke=?", s["marke"])
            return json.loads(s["hinweis"])

    # Zwei-Faktor
    def zwei(self, konto):
        return self.eins("SELECT * FROM zweitfaktor WHERE konto=?", konto)

    def zwei_aktiv(self, konto):
        r = self.zwei(konto)
        return bool(r and r["aktiv"])

    def zwei_vorbereiten(self, konto, mail):
        r = self.zwei(konto)
        if r and r["aktiv"]:
            raise Nein("Die zweite Stufe ist schon eingerichtet.")
        if not r:
            self.tu("INSERT INTO zweitfaktor(konto,geheim) VALUES(?,?)", konto, self.tresor.encrypt(secrets.token_bytes(20)))
        g = base64.b32encode(self.tresor.decrypt(self.zwei(konto)["geheim"])).decode()
        return g, f"otpauth://totp/{quote('Aschflut:'+mail)}?secret={g}&issuer=Aschflut"

    def zwei_pruefen(self, konto, code, aktivieren=False):
        self.bremse("code", konto, 6, 900)
        r = self.zwei(konto)
        code = re.sub(r"[\s-]", "", code or "")
        if not r or not (r["aktiv"] or aktivieren):
            raise Nein("Die zweite Stufe ist noch nicht eingerichtet.")
        g, jetzt = self.tresor.decrypt(r["geheim"]), self.jetzt()//30
        treffer = [s for s in (jetzt-1, jetzt, jetzt+1) if s>r["letzter"] and hmac.compare_digest(totp(g, s), code)]
        if treffer:
            # Jeder Code gilt einmal, auch bei zwei gleichzeitigen Anfragen.
            if self.tu("UPDATE zweitfaktor SET letzter=? WHERE konto=? AND letzter<?", treffer[0], konto, treffer[0]).rowcount==1:
                self.entbremsen("code", konto)
                return True
        elif r["aktiv"] and len(code)==10:
            with self.block():
                rest = json.loads(self.db.execute("SELECT notcodes FROM zweitfaktor WHERE konto=?", (konto,)).fetchone()[0])
                if abdruck(code.lower()) in rest:
                    rest.remove(abdruck(code.lower()))
                    self.db.execute("UPDATE zweitfaktor SET notcodes=? WHERE konto=?", (json.dumps(rest), konto))
                    return True
        raise Nein("Der Code passt nicht. Nimm den, der gerade angezeigt wird, und prüfe die Uhrzeit deines Handys.", "code")

    def zwei_einschalten(self, konto, code):
        self.zwei_pruefen(konto, code, aktivieren=True)
        codes = [secrets.token_hex(5) for _ in range(8)]
        self.tu("UPDATE zweitfaktor SET aktiv=1,notcodes=? WHERE konto=?", json.dumps([abdruck(c) for c in codes]), konto)
        return [c[:5]+"-"+c[5:] for c in codes]

    def zwei_ausschalten(self, konto):
        if self.rolle(konto)!="spieler":
            raise Nein("Wer Verwaltungsrechte hat, braucht die zweite Stufe.")
        self.tu("DELETE FROM zweitfaktor WHERE konto=?", konto)

    # Rechte und Protokoll
    @staticmethod
    def darf(rolle, was):
        return ROLLEN.index(rolle)>=RECHTE[was]

    def rolle_setzen(self, ziel, rolle, durch):
        with self.block():
            alt = (self.db.execute("SELECT rolle FROM recht WHERE konto=?", (ziel,)).fetchone() or ["spieler"])[0]
            if rolle not in ROLLEN or rolle==alt:
                raise Nein("Bitte eine andere Rolle wählen.")
            if ziel==durch:
                raise Nein("Die eigene Rolle ändert immer jemand anderes.")
            if alt=="administration" and self.db.execute("SELECT count(*) FROM recht WHERE rolle='administration'").fetchone()[0]<2:
                raise Nein("Das ist das letzte Konto mit Administration. Es behält seine Rolle.")
            self.db.execute("DELETE FROM recht WHERE konto=?", (ziel,))
            if rolle!="spieler":
                self.db.execute("INSERT INTO recht VALUES(?,?,?,?)", (ziel, rolle, self.jetzt(), durch))
            self.db.execute("DELETE FROM sitzung WHERE konto=?", (ziel,))
        return alt

    def _siegel(self, vorher, zeile):
        return self.zeichen("protokoll", vorher, *map(str, zeile))

    def protokollieren(self, wer, rolle, was, ziel, grund, ergebnis):
        with self.block():
            v = self.db.execute("SELECT siegel FROM protokoll ORDER BY id DESC LIMIT 1").fetchone()
            zeile = (self.jetzt(), wer, rolle, was, ziel, grund, ergebnis)
            return self.db.execute("INSERT INTO protokoll(zeit,wer,rolle,was,ziel,grund,ergebnis,siegel) VALUES(?,?,?,?,?,?,?,?)",
                                   (*zeile, self._siegel(v[0] if v else "", zeile))).lastrowid

    def protokoll_heil(self):
        vorher, letzte = "", 0
        for z in self.alle("SELECT * FROM protokoll ORDER BY id"):
            if z["id"]!=letzte+1 or not hmac.compare_digest(z["siegel"], self._siegel(vorher, tuple(z)[1:8])):
                return z["id"]
            vorher, letzte = z["siegel"], z["id"]
        return 0

    # Löschen
    def loeschen_vormerken(self, konto):
        if self.rolle(konto)!="spieler":
            raise Nein("Gib zuerst deine Verwaltungsrechte ab. Das macht eine andere Person mit Administration.")
        self.tu("UPDATE konto SET loeschen_ab=? WHERE id=?", self.jetzt()+LOESCHFRIST, konto)

    def loeschen_abbrechen(self, konto):
        self.tu("UPDATE konto SET loeschen_ab=NULL WHERE id=?", konto)

    def faellig(self):
        return [r[0] for r in self.alle("SELECT id FROM konto WHERE loeschen_ab<=? LIMIT 20", self.jetzt())]

    def loeschen(self, konto):
        with self.block():
            self.db.execute("DELETE FROM konto WHERE id=?", (konto,))
        self.eins("PRAGMA wal_checkpoint(TRUNCATE)")  # Auch in der Mitschrift soll nichts davon liegen bleiben.

    def aufraeumen(self):
        # Nie bestätigte Anmeldungen bleiben höchstens zwei Tage liegen.
        self.tu("DELETE FROM konto WHERE bestaetigt=0 AND angelegt<?", self.jetzt()-2*TAG)
        self.tu("DELETE FROM einmallink WHERE bis<?", self.jetzt())
