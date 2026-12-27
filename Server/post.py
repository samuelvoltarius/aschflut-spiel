"""Post: Briefe und Pakete mit Anhang, Zustellung, Frist und einmalige Rücksendung (Z67).

Ein Anhang wird ganz abgeholt oder gar nicht. Solange er unterwegs ist, gehört er der Sendung.
"""
from __future__ import annotations
import time
import unicodedata
from kern import Halt, TRAGLAST, WAREN, ladung, name_von, pruefe, zahl
import besitz
from besitz import Buchung, WARENNAME, ruhig

FRIST = 30*86400       # Startwerte
PAKETZEIT = 3600
PORTO = 1              # Münze je Paket, bleibt in der Postkasse
OFFEN_MAX = 100
STUECKE = 6            # je Paket
ARTEN = ("brief", "paket", "auktion", "korrektur", "ruecksendung", "beute")

DANACH = {"paket":"zurueck", "beute":"lager"}   # Was nach der Frist mit dem Anhang geschieht. Alles andere wartet ohne Frist.

SCHEMA = """
CREATE TABLE IF NOT EXISTS sendung (
    id INTEGER PRIMARY KEY AUTOINCREMENT, art TEXT NOT NULL,
    von INTEGER NOT NULL, vonname TEXT NOT NULL, an INTEGER NOT NULL REFERENCES akteur(id),
    betreff TEXT NOT NULL, inhalt TEXT NOT NULL, gold INTEGER NOT NULL CHECK(gold>=0),
    bezug INTEGER NOT NULL DEFAULT 0, gesendet INTEGER NOT NULL, zustellung INTEGER NOT NULL, frist INTEGER,
    gelesen INTEGER NOT NULL DEFAULT 0, abgeholt INTEGER NOT NULL DEFAULT 0, weg INTEGER NOT NULL DEFAULT 0);
CREATE INDEX IF NOT EXISTS postfach ON sendung(an,weg,zustellung);
CREATE TABLE IF NOT EXISTS anhang (
    sendung INTEGER NOT NULL REFERENCES sendung(id), ware TEXT NOT NULL,
    menge INTEGER NOT NULL CHECK(menge>0), PRIMARY KEY(sendung,ware));
"""
besitz.TABELLEN += ["sendung", "anhang"]


def _zaehle(db, da, zaehle):
    if "sendung" in da:
        zaehle({"gold":db.execute("SELECT coalesce(sum(gold),0) FROM sendung WHERE abgeholt=0").fetchone()[0]})
        for ware, n in db.execute("SELECT ware,sum(menge) FROM anhang JOIN sendung ON id=sendung WHERE abgeholt=0 GROUP BY ware"):
            zaehle({ware:n})


besitz.ZAEHLER.append(_zaehle)


def schrift(s, laenge, leer=False, zeilen=False):
    pruefe(type(s) is str, "Text erwartet.")
    s = unicodedata.normalize("NFC", s.replace("\r\n", "\n")).strip()
    pruefe(leer or s, "Der Text fehlt noch.")
    pruefe(len(s)<=laenge, f"Der Text ist zu lang. Höchstens {laenge} Zeichen.")
    pruefe(all(unicodedata.category(c)[0]!="C" or zeilen and c=="\n" for c in s), "Der Text enthält unzulässige Zeichen.")
    return s


class Post:
    def __init__(self, w, markt=None):
        self.w, self.markt = w, markt
        self.uhr = time.time
        self.db = w.buch.db
        besitz.anlegen(self.db)
        besitz.anlegen(self.db, SCHEMA)
        if "bezug" not in {r[1] for r in self.db.execute("PRAGMA table_info(sendung)")}:
            self.db.execute("ALTER TABLE sendung ADD COLUMN bezug INTEGER NOT NULL DEFAULT 0")
        w.post = self
        w.module.append(self)
        w.aktionen.update({k:self.befehl for k in ("post", "postLesen", "postHolen", "postSenden", "postZurueck", "postLoeschen")})
        self.naechste = 0

    def figuren(self): return {}
    def sichern(self): pass
    def beitritt(self, h): pass
    def abgang(self, h): pass

    def stand(self, h):
        n = self.ungelesen(h.id)
        if n:
            self.w.sag(h, "postwink", ungelesen=n)

    def jetzt(self):
        return int(self.uhr())

    def ungelesen(self, held):
        return self.db.execute("SELECT count(*) FROM sendung WHERE an=? AND weg=0 AND gelesen=0 AND zustellung<=?",
                               (held, self.jetzt())).fetchone()[0]

    # Bausteine für Auktion und Verwaltung. Immer innerhalb einer Buchung.
    def einwerfen(self, b, art, an, betreff, inhalt, *, von=0, vonname="Aschflut", gold=0, waren=(), stuecke=(), dauer=0, frist=None, bezug=0):
        assert art in ARTEN and gold>=0
        t = self.jetzt()
        i = b.db.execute("""INSERT INTO sendung(art,von,vonname,an,betreff,inhalt,gold,gesendet,zustellung,frist,bezug)
                            VALUES(?,?,?,?,?,?,?,?,?,?,?)""",
                         (art, von, vonname, an, betreff, inhalt, gold, t, t+dauer, None if frist is None else t+dauer+frist, bezug)).lastrowid
        b.db.executemany("INSERT INTO anhang VALUES(?,?,?)", ((i, w, n) for w, n in waren))
        for s in stuecke:
            b.legen(s, an, "post", i)
        if an in self.w.held:
            b.erledigt.append(lambda:self.w.sag(self.w.held[an], "postwink", ungelesen=self.ungelesen(an)) if an in self.w.held else None)
        return i

    def anhang(self, i):
        return ([dict(ware=w, name=WARENNAME[w], menge=n) for w, n in self.db.execute("SELECT ware,menge FROM anhang WHERE sendung=? ORDER BY ware", (i,))],
                [besitz.stueckbild(s) for s in self.db.execute("SELECT * FROM stueck WHERE ort='post' AND bezug=? ORDER BY id", (i,))])

    def liste(self, held, ab=0, zahl_=50, unterwegs=False):
        """`unterwegs`: auch Pakete vor der Zustellung, dann ohne Text und Anhang."""
        r, t = [], self.jetzt()
        for s in self.db.execute("""SELECT * FROM sendung WHERE an=? AND weg=0 AND zustellung<=? ORDER BY zustellung DESC,id DESC LIMIT ? OFFSET ?""",
                                 (held, 2**53 if unterwegs else t, zahl_, ab)).fetchall():
            da = s["zustellung"]<=t
            waren, stuecke = self.anhang(s["id"]) if da else ([], [])
            r.append(dict(id=s["id"], art=s["art"], von=s["von"], vonName=s["vonname"], an=s["an"], betreff=s["betreff"],
                          text=s["inhalt"] if da else "", waren=waren, stuecke=stuecke, gold=s["gold"] if da else 0,
                          bezug=s["bezug"], nachnahme=0, zustellung=s["zustellung"], frist=s["frist"],
                          danach=DANACH.get(s["art"], "") if s["frist"] else "", gelesen=bool(s["gelesen"]), abgeholt=bool(s["abgeholt"])))
        return r

    def unterwegs(self, held):
        """Eigene Pakete, die noch nicht angekommen oder noch nicht abgeholt sind."""
        return [dict(id=s["id"], an=s["name"], betreff=s["betreff"], zustellung=s["zustellung"], frist=s["frist"]) for s in self.db.execute(
            """SELECT s.*,json_extract(a.daten,'$.name') name FROM sendung s JOIN akteur a ON a.id=s.an
               WHERE von=? AND art='paket' AND abgeholt=0 ORDER BY s.id DESC LIMIT 30""", (held,))]

    def empfaenger(self, name):
        n = name_von(name)
        r = self.db.execute("SELECT id FROM akteur WHERE name=? AND id NOT IN (SELECT held FROM entfernt)", (n.casefold(),)).fetchone()
        pruefe(r, f"Es gibt keine Figur namens {n}. Bitte die Schreibweise prüfen.")
        return r[0]

    def eigene(self, a, c):
        """Zwei Figuren desselben Kontos schicken sich Pakete ohne Wartezeit."""
        return bool(self.db.execute("""SELECT 1 FROM zuordnung x JOIN zuordnung y ON x.konto=y.konto WHERE x.held=? AND y.held=?""", (a, c)).fetchone())

    def senden(self, b, von, an, betreff, inhalt, *, waren=(), stuecke=(), gold=0, quelle="tasche"):
        ruhig(self.w, von)
        v = getattr(self.w, "verwaltung", None)
        pruefe(v is None or not v.stumm(von), "Diese Figur darf gerade nichts verschicken. Fragen dazu beantwortet ein Ticket.")
        pruefe(an!=von, "An sich selbst braucht die Figur nichts zu schicken. Nimm dafür das Lager.")
        zahl(gold, 0, 1000000)
        betreff = schrift(betreff, 60)
        inhalt = schrift(inhalt, 500, leer=True, zeilen=True)
        paket = bool(waren or stuecke or gold)
        pruefe(paket or inhalt, "Ein Brief braucht einen Text.")
        pruefe(len(stuecke)<=STUECKE and len(set(stuecke))==len(stuecke), "Höchstens sechs Stücke je Paket.")
        pruefe(all(type(w) is str and w in WAREN for w, _ in waren), "Unbekannte Ware.")
        pruefe(sum(WAREN[w]*n for w, n in waren)<=TRAGLAST, "Zu schwer für ein Paket. Größere Mengen brauchen einen Wagen.")
        offen = b.db.execute("SELECT count(*) FROM sendung WHERE an=? AND weg=0 AND art NOT IN ('auktion','beute')", (an,)).fetchone()[0]
        pruefe(offen<OFFEN_MAX, "Das Postfach dieser Figur ist voll.")
        heute = b.db.execute("SELECT count(*) FROM sendung WHERE von=? AND gesendet>?", (von, self.jetzt()-3600)).fetchone()[0]
        pruefe(heute<30, "Diese Figur hat in der letzten Stunde sehr viel verschickt. Bitte später weitermachen.")
        h = b.held(von)
        for ware, n in waren:
            b.ware_frei(von, ware)
            b.ware(von, quelle, ware, -zahl(n, 1, TRAGLAST))
        for s in stuecke:
            pruefe(not b.stueck(s, von, (quelle,))["gesperrt"], "Ein gesperrtes Stück bleibt hier. Erst entsperren.")
        if paket:
            b.gold(von, -gold-PORTO)
            b.kasse("post", PORTO)
        i = self.einwerfen(b, "paket" if paket else "brief", an, betreff, inhalt, von=von, vonname=h.name, gold=gold, waren=waren,
                           stuecke=stuecke, dauer=PAKETZEIT if paket and not self.eigene(von, an) else 0, frist=FRIST)
        return i, dict(sendung=i, an=an, gold=gold, porto=PORTO if paket else 0, waren=[list(x) for x in waren], stuecke=list(stuecke))

    @staticmethod
    def beigelegt(d):
        """Anhang aus dem Spiel: `waren` und `mengen` gleich lang, `stuecke` als Nummern. Ältere Programme schicken eine `ware` mit `menge`."""
        n = zahl(d.get("menge", 0), 0, TRAGLAST)
        waren, mengen, stuecke = (d.get(k, []) for k in ("waren", "mengen", "stuecke"))
        pruefe(all(type(l) is list for l in (waren, mengen, stuecke)) and len(waren)==len(mengen)<=len(WAREN) and len(stuecke)<=STUECKE, "Der Anhang ist unvollständig.")
        if n:
            waren, mengen = [d.get("ware") or "", *waren], [n, *mengen]
        pruefe(all(type(w) is str and w in WAREN for w in waren), "Unbekannte Ware.")
        pruefe(len(set(waren))==len(waren), "Jede Ware kommt nur einmal in ein Paket.")
        return [(w, zahl(m, 1, TRAGLAST)) for w, m in zip(waren, mengen)], [zahl(s) for s in stuecke]

    def _meine(self, b, held, i):
        s = b.db.execute("SELECT * FROM sendung WHERE id=? AND an=? AND weg=0 AND zustellung<=?", (zahl(i), held, self.jetzt())).fetchone()
        pruefe(s, "Diese Sendung ist nicht mehr da.")
        return s

    def holen(self, b, held, i, ziel="tasche"):
        ruhig(self.w, held)
        s = self._meine(b, held, i)
        pruefe(not s["abgeholt"], "Diese Sendung ist schon abgeholt.")
        waren = b.db.execute("SELECT ware,menge FROM anhang WHERE sendung=?", (i,)).fetchall()
        stuecke = [r[0] for r in b.db.execute("SELECT id FROM stueck WHERE ort='post' AND bezug=?", (i,))]
        pruefe(waren or stuecke or s["gold"], "In dieser Sendung liegt nichts zum Abholen.")
        if (waren or stuecke) and ziel=="tasche":
            self.vor_ort(held)
        for ware, n in waren:
            b.ware(held, ziel, ware, n)
        for x in stuecke:
            b.legen(x, held, ziel)
        if s["gold"]:
            b.gold(held, s["gold"])
        b.db.execute("UPDATE sendung SET abgeholt=1,gelesen=1 WHERE id=?", (i,))
        return dict(sendung=i, gold=s["gold"], waren=[list(x) for x in waren], stuecke=stuecke, ziel=ziel)

    def vor_ort(self, held):
        """Wer gerade spielt, braucht für seine Tasche eine Abholstelle. Das Lager geht immer."""
        h = self.w.held.get(held)
        if h is not None and self.markt is not None:
            pruefe(self.markt.ort(h), f"{h.name} ist gerade unterwegs. Für die Tasche muss die Figur an einem Marktstand stehen oder abgemeldet sein.")

    def zurueck(self, b, s, grund):
        """Genau eine Rücksendung: der Inhalt zieht in eine neue Sendung um, die alte ist leer."""
        i = s["id"]
        waren = b.db.execute("SELECT ware,menge FROM anhang WHERE sendung=?", (i,)).fetchall()
        stuecke = [r[0] for r in b.db.execute("SELECT id FROM stueck WHERE ort='post' AND bezug=?", (i,))]
        b.db.execute("UPDATE sendung SET abgeholt=1,gelesen=1,weg=1 WHERE id=?", (i,))
        n = self.einwerfen(b, "ruecksendung", s["von"], ("Zurück: "+s["betreff"])[:60], grund, von=s["an"], vonname=b.held(s["an"]).name,
                           gold=s["gold"], waren=waren, stuecke=stuecke, bezug=i)
        return dict(sendung=i, neu=n, an=s["von"])

    def ablehnen(self, b, held, i):
        s = self._meine(b, held, i)
        pruefe(s["art"]=="paket" and not s["abgeholt"], "Nur ein ungeöffnetes Paket einer anderen Figur geht zurück.")
        return self.zurueck(b, s, "Die Annahme wurde abgelehnt.")

    def loeschen(self, b, held, i):
        s = self._meine(b, held, i)
        w, st = self.anhang(i)
        pruefe(s["abgeholt"] or not (w or st or s["gold"]), "Erst den Anhang abholen, dann löschen.")
        b.db.execute("UPDATE sendung SET weg=1 WHERE id=?", (i,))

    def tick(self, dt):
        if self.w.heute<self.naechste:
            return
        self.naechste = self.w.heute+5
        self.faellig()

    def faellig(self):
        """Fristen. Jede Rücksendung ist eine eigene Buchung; nach einem Abbruch läuft sie einfach erneut."""
        n = 0
        for i, art in self.db.execute("""SELECT id,art FROM sendung WHERE weg=0 AND frist IS NOT NULL AND frist<=? LIMIT 50""", (self.jetzt(),)).fetchall():
            with Buchung(self.w) as b:
                s = b.db.execute("SELECT * FROM sendung WHERE id=? AND weg=0", (i,)).fetchone()
                if art=="beute" and not s["abgeholt"]:
                    self.w.beute.einlagern(b, s)
                elif s["abgeholt"] or art!="paket":
                    b.db.execute("UPDATE sendung SET weg=1 WHERE id=?", (i,))
                else:
                    d = self.zurueck(b, s, "Das Paket wurde nicht rechtzeitig abgeholt.")
                    b.beleg(s["an"], "postfrist", d)
            n += 1
        return n

    # Befehle aus dem Spiel. Gleiche Regeln wie im Web, Beleg und Antwort wie bei jedem Spielbefehl.
    def befehl(self, h, d):
        typ = d["typ"]
        if typ=="post":
            alles = self.liste(h.id, zahl_=20, unterwegs=True)
            self.w.sag(h, "post", jetzt=self.jetzt(), ungelesen=self.ungelesen(h.id), sendungen=alles,
                       ausgang=self.unterwegs(h.id), porto=PORTO, stelle=self.markt is None or bool(self.markt.ort(h)))
            return "Post übermittelt."
        with Buchung(self.w) as b:
            if typ=="postSenden":
                an = self.empfaenger(d.get("an"))
                waren, stuecke = self.beigelegt(d)
                pruefe(self.markt is None or self.markt.ort(h) or not (waren or stuecke or d.get("gold")), "Pakete gibst du an einem Marktstand auf.")
                _, details = self.senden(b, h.id, an, d.get("betreff"), d.get("text", ""), waren=waren, stuecke=stuecke, gold=d.get("gold", 0))
                antwort = "Verschickt."
            else:
                i = zahl(d.get("sendung"))
                if typ=="postLesen":
                    self._meine(b, h.id, i)
                    b.db.execute("UPDATE sendung SET gelesen=1 WHERE id=?", (i,))
                    details, antwort = dict(sendung=i), "Gelesen."
                elif typ=="postHolen":
                    pruefe(self.markt is None or self.markt.ort(h), "Pakete holst du an einem Marktstand ab.")
                    details, antwort = self.holen(b, h.id, i), "Abgeholt."
                elif typ=="postLoeschen":
                    self.loeschen(b, h.id, i)
                    details, antwort = dict(sendung=i), "Gelöscht."
                else:
                    details, antwort = self.ablehnen(b, h.id, i), "Zurückgeschickt."
            nr = b.beleg(h.id, typ, details, nr=d["nr"])
            self.w.buch.quittieren(nr, [(h.id, d, antwort)], {})
        return antwort
