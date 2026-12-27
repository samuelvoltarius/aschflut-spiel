"""Haltbarkeit am Server (O140): Zahlen wie im Spiel, Abnutzen, Flicken, Übergang alter Welten, Weg durch Lager, Post und Auktion.

Aufruf im Ordner Server: python -B -m unittest test_haltbarkeit
"""
import json
import re
import sqlite3
import tempfile
import unittest
import unittest.mock
from pathlib import Path

import besitz
import haltbarkeit as r
from klassen import KLASSEN
from kern import VOLL, Halt, Held, Speicher, prozent
from test_besitz import A, B, C, Grund, alles
from test_muehle import Muehlengrund
from welt import Welt

SPIEL = Path(__file__).resolve().parents[1]/"Spiel"


def altern(pfad):
    """Dieselbe Welt, wie sie vor der Haltbarkeit in der Datei stand."""
    q = sqlite3.connect(pfad)
    q.execute("CREATE TABLE neu AS SELECT id,vorlage,guete,stufe,besitzer,ort,bezug,gesperrt FROM stueck")
    q.execute("PRAGMA foreign_keys=OFF")
    q.execute("DROP TABLE stueck")
    q.executescript(besitz.SCHEMA.replace(",\n    zustand INTEGER NOT NULL DEFAULT 1000 CHECK(zustand BETWEEN 0 AND 1000)", ""))
    q.execute("INSERT INTO stueck SELECT * FROM neu")
    q.execute("DROP TABLE neu")
    for i, d in q.execute("SELECT id,daten FROM akteur").fetchall():
        d = json.loads(d)
        del d["zustand"]
        q.execute("UPDATE akteur SET daten=? WHERE id=?", (json.dumps(d), i))
    q.commit()
    assert "zustand" not in besitz.spalten(q)
    q.close()


class Zustand(Grund):
    def setze(self, i, z):
        with self.w.buch.db:
            self.w.buch.db.execute("UPDATE stueck SET zustand=? WHERE id=?", (z, i))

    def roh(self, i):
        return self.w.buch.db.execute("SELECT zustand,ort,besitzer FROM stueck WHERE id=?", (i,)).fetchone()

    def test_neues_ist_heil(self):
        i = self.stueck()
        self.assertEqual(self.roh(i)["zustand"], VOLL)
        f = self.ok("figur", B, held=self.f["Bela"])
        self.assertEqual([s["zustand"] for s in f["stuecke"]], [100])
        self.assertEqual([(s["fach"], s["zustand"]) for s in f["start"]], [("Gewand", 100), ("Armteile", 100), ("Stiefel", 100), ("Waffe", 100)])
        h = self.komm("Bela")
        self.assertEqual(h.stand()["zustand"], [100]*4)

    def test_anzeige_beschoenigt_nichts(self):
        self.assertEqual([prozent(z) for z in (0, 1, 9, 10, 640, 999, VOLL)], [0, 1, 1, 1, 64, 99, 100])

    def test_grenzen(self):
        i = self.stueck()
        for z in (-1, VOLL+1):
            with self.assertRaises(sqlite3.IntegrityError): self.setze(i, z)

    def test_lager_post_und_zurueck(self):
        i = self.stueck()
        self.setze(i, 643)
        for nach in ("lager", "tasche"):
            self.ok("raeumen", B, held=self.f["Bela"], stueck=i, nach=nach)
            self.assertEqual(tuple(self.roh(i)), (643, nach, self.f["Bela"]))
        self.ok("senden", B, held=self.f["Bela"], an="Cora", betreff="Für dich", text="", stueck=i)
        Welt.jetzt += 3601
        s = self.ok("postfach", C, held=self.f["Cora"])["sendungen"][0]
        self.assertEqual(s["stuecke"][0]["zustand"], 64)      # Vor dem Annehmen sichtbar.
        self.ok("ablehnen", C, held=self.f["Cora"], sendung=s["id"])
        s = self.ok("postfach", B, held=self.f["Bela"])["sendungen"][0]
        self.assertEqual((s["art"], s["stuecke"][0]["zustand"]), ("ruecksendung", 64))
        self.ok("holen", B, held=self.f["Bela"], sendung=s["id"], ziel="lager")
        self.assertEqual(tuple(self.roh(i)), (643, "lager", self.f["Bela"]))

    def test_auktion(self):
        i = self.stueck()
        self.setze(i, 5)
        a = self.ok("einstellen", B, held=self.f["Bela"], stueck=i, start=5, sofort=9)["auktion"]
        self.assertEqual(self.ok("auktion", A, auktion=a)["stueck"]["zustand"], 1)      # Vor dem Kauf sichtbar.
        self.assertEqual(self.ok("suche", A)["angebote"][0]["stueck"]["zustand"], 1)
        self.ok("kaufen", A, auktion=a, preis=9)
        s = self.ok("postfach", A, held=self.f["Amelie"])["sendungen"][0]
        self.ok("holen", A, held=self.f["Amelie"], sendung=s["id"], ziel="lager")
        self.assertEqual(tuple(self.roh(i)), (5, "lager", self.f["Amelie"]))

    def test_zerschlissenes_geht_auf_keinem_weg_verloren(self):
        """Zustand 0 durch Lager, Paket, Ablehnen, Auktion ohne Gebot, Rückzug, Verkauf, Sichern und Neustart: immer dieselbe Zeile."""
        i, b, c = self.stueck(), self.f["Bela"], self.f["Cora"]
        self.setze(i, 0)
        def hier(ort, wer=b):
            self.assertEqual(tuple(self.roh(i)), (0, ort, wer))
            self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM stueck").fetchone()[0], 1)
        def holen(konto, wer, ziel="tasche"):
            s, = [s for s in self.ok("postfach", konto, held=wer)["sendungen"] if s["stuecke"]]
            self.assertEqual(s["stuecke"][0]["zustand"], 0)
            self.ok("holen", konto, held=wer, sendung=s["id"], ziel=ziel)
        self.ok("raeumen", B, held=b, stueck=i, nach="lager"); hier("lager")
        self.ok("raeumen", B, held=b, stueck=i, nach="tasche"); hier("tasche")
        self.ok("senden", B, held=b, an="Cora", betreff="Zum Flicken", text="", stueck=i)
        Welt.jetzt += 3601
        self.ok("ablehnen", C, held=c, sendung=self.ok("postfach", C, held=c)["sendungen"][0]["id"])
        holen(B, b); hier("tasche")
        a = self.ok("einstellen", B, held=b, stueck=i, start=5)["auktion"]
        self.ok("zurueckziehen", B, auktion=a)
        holen(B, b); hier("tasche")
        self.ok("einstellen", B, held=b, stueck=i, start=5)
        Welt.jetzt += 8*86400
        self.w.auktion.tick(0)
        holen(B, b); hier("tasche")
        a = self.ok("einstellen", B, held=b, stueck=i, start=5, sofort=9)["auktion"]
        self.assertEqual(self.ok("auktion", C, auktion=a)["stueck"]["zustand"], 0)
        self.ok("kaufen", C, auktion=a, preis=9)
        holen(C, c, "lager"); hier("lager", c)
        with tempfile.TemporaryDirectory() as o:
            neu = Welt(Path(o, "neu.db"), alles, sicherung=self.w.buch.welt_sichern())
            self.assertEqual(tuple(neu.buch.db.execute("SELECT zustand,ort,besitzer FROM stueck WHERE id=?", (i,)).fetchone()), (0, "lager", c))
            neu.pause()

    def test_abgebrochene_buchung_laesst_den_zustand(self):
        h = self.komm("Bela")
        with self.assertRaises(Halt), besitz.Buchung(self.w) as b:
            b.held(h.id).zustand[0] = 10
            b.gold(h.id, -10**6)
        self.assertEqual(h.zustand, [VOLL]*4)
        with besitz.Buchung(self.w) as b:
            b.held(h.id).zustand[0] = 10
        self.assertEqual((h.zustand, self.w.buch._konto(h.id).zustand), ([10, VOLL, VOLL, VOLL],)*2)


class AlteWelt(Grund):
    def test_uebergang(self):
        """Alte Datei: Kopie daneben, alles voll, Besitz gleich. Beim zweiten Start geschieht nichts mehr."""
        i = self.stueck(ort="lager")
        summe = self.summe()
        with tempfile.TemporaryDirectory() as o:
            pfad = Path(o, "welt.db")
            self.w.sichern()
            q = sqlite3.connect(pfad)
            self.w.buch.db.backup(q)
            q.close()
            altern(pfad)
            kopie = besitz.vorher_sichern(pfad)
            for start in range(2):
                for getrennt in (True, False):
                    w = Welt(pfad, alles, getrennt=getrennt)
                    if getrennt: w.buch.db.fertig()
                    s = w.buch.db.execute("SELECT * FROM stueck WHERE id=?", (i,)).fetchone()
                    self.assertEqual((s["zustand"], s["ort"], s["besitzer"], s["guete"], s["stufe"]), (VOLL, "lager", self.f["Bela"], 2, 5))
                    self.assertEqual(dict(w.buch.besitzsummen()), summe)
                    h, _ = w.neu(dict(typ="beitritt", version=1, ticket=self.ticket["Bela"]))
                    self.assertEqual(h.zustand, [VOLL]*4)
                    w.pause()
                self.assertIsNone(besitz.vorher_sichern(pfad))
            self.assertEqual(len(list(Path(o).glob("*.vor-haltbarkeit-*"))), 1)
            q = sqlite3.connect(kopie)
            self.assertNotIn("zustand", besitz.spalten(q))
            self.assertEqual(q.execute("SELECT count(*) FROM stueck").fetchone()[0], 1)
            q.close()

    def test_alte_weltsicherung(self):
        """Auch eine Sicherung aus der Zeit davor lässt sich noch einspielen."""
        i = self.stueck()
        with tempfile.TemporaryDirectory() as o:
            pfad = Path(o, "welt.db")
            q = sqlite3.connect(pfad)
            self.w.buch.db.backup(q)
            q.close()
            altern(pfad)
            alt = Speicher(pfad)
            sicherung = alt.welt_sichern()
            alt.db.close()
            w = Welt(Path(o, "neu.db"), alles, sicherung=sicherung)
            self.assertEqual(w.buch.db.execute("SELECT zustand FROM stueck WHERE id=?", (i,)).fetchone()[0], VOLL)
            w.pause()

    def test_neue_welt_braucht_keine_kopie(self):
        with tempfile.TemporaryDirectory() as o:
            self.assertIsNone(besitz.vorher_sichern(Path(o, "welt.db")))
            self.assertEqual(len(list(Path(o).iterdir())), 1)

    def test_alte_figur(self):
        d = Held(1, "Alma", "magie", "w").daten()
        del d["zustand"]
        self.assertEqual(Held(**d).zustand, [VOLL]*4)
        self.assertIsNot(Held(**d).zustand, Held(**d).zustand)


class Zahlen(unittest.TestCase):
    def test_wie_im_spiel(self):
        if not (SPIEL/"Haltbarkeitszahlen.cs").exists():
            self.skipTest("Spiel/Haltbarkeitszahlen.cs (O139) ist auf diesem Zweig noch nicht da.")
        t = (SPIEL/"Haltbarkeitszahlen.cs").read_text("utf-8-sig")
        for name, wert in dict(Voll=VOLL, VollAb=r.VOLL_AB, Warnung=r.WARNUNG, Behelf=r.BEHELF, JeLeben=r.JE_LEBEN, JeNiederlage=r.JE_NIEDERLAGE, TankAnteil=r.TANK_ANTEIL,
                               Schritte=r.SCHRITTE, WaffeLuecke=r.WAFFE_LUECKE, WaffeSekunden=r.WAFFE_SEKUNDEN, WaffeLeer=r.WAFFE_LEER,
                               WaffeFreiBis=r.WAFFE_FREI_BIS, LohnGrund=r.LOHN[0], LohnJeRang=r.LOHN[1], LohnJeStufe=r.LOHN[2]).items():
            self.assertEqual(float(re.search(r"\b"+name+r"=([\d.]+)f?[,;]", t)[1]), float(wert), name)
        for name, wert in dict(Folge=r.FOLGE, Menge=r.MENGE).items():
            self.assertEqual(tuple(map(int, re.search(r"\b"+name+r"=\{([\d,]+)\}", t)[1].split(","))), wert, name)
        for name, wert in dict(Beruf=r.BERUF, Serverware=r.WARE).items():
            self.assertEqual(tuple(re.findall(r'"(\w+)"', re.search(r"\b"+name+r"=\{([^}]+)\}", t)[1])), wert, name)
        self.assertIn("zustand>=VollAb?Schritte:zustand<=0?0:(zustand*Schritte+VollAb-1)/VollAb;", t)
        self.assertIn("zustand>=VollAb?Voll:zustand<=0?WaffeLeer:WaffeLeer+(Voll-WaffeLeer)*zustand/VollAb;", t)
        t = (SPIEL/"Haltbarkeit.cs").read_text("utf-8-sig")
        arten = {"Stoff":r.STOFF, "Leder":r.LEDER, "Metall":r.METALL, "Holz":r.HOLZ}
        self.assertEqual(tuple(arten[a] for a in re.findall(r"Machart\.(\w+)", t[t.index("satz={"):t.index("jagd={")])), r.SATZ)
        z = re.search(r"Machart Machart=>(kennung==.*?)\?Machart\.Metall:Machart\.Holz;", t)[1]
        self.assertEqual({k for k, a in r.WAFFENART.items() if a==r.METALL}, set(re.findall(r'"(\w+)"', z))&set(KLASSEN))
        self.assertIn("(Wert(i)*Z.Zwanzigstel(Tausendstel)*2+Z.Schritte)/(2*Z.Schritte)", t)

    def test_wirkung(self):
        self.assertEqual([r.zwanzigstel(z) for z in (VOLL, 300, 299, 150, 1, 0)], [20, 20, 20, 10, 1, 0])
        self.assertEqual([r.waffenkraft(z) for z in (VOLL, 300, 150, 0)], [1000, 1000, 850, 700])

    def test_preise(self):
        self.assertEqual(r.preis(VOLL, r.HOLZ, 0, 20), (0, 0))
        self.assertEqual(r.preis(0, r.HOLZ, 0, 20), (11, 1))
        self.assertEqual(r.preis(501, r.METALL, 3, 10), (6, 0))     # Material erst ab halbem Schaden
        self.assertEqual(r.preis(500, r.STOFF, 3, 10), (6, 2))
        self.assertEqual(r.preis(999, r.METALL, 0, 5), (1, 0))      # mindestens eine Münze


class Kampf(Muehlengrund):
    """Abnutzen und Flicken, in der Mühle und in der offenen Welt."""
    def nichts(self, h, d, text):
        vorher = self.w.buch.pruefsumme()
        with self.assertRaisesRegex(Halt, text): self.w.tun(h, dict(d, nr=h.nr+1))
        self.assertEqual(vorher, self.w.buch.pruefsumme())

    def flick(self, h, **d): return self.w.tun(h, dict(typ="flicken", nr=h.nr+1, **d))

    def test_treffer_gehen_reihum_und_sammeln_bruchteile(self):
        h, g = self.stoss, self.w.haltbarkeit
        for _ in range(5): g.treffer(h, 50)
        self.assertEqual(h.zustand, [VOLL-9, VOLL-3, VOLL-3, VOLL])
        for _ in range(5): g.treffer(h, 10)         # je 0,6: beim Gewand macht das dreimal 1,8
        self.assertEqual(h.zustand, [VOLL-10, VOLL-3, VOLL-3, VOLL])
        g.treffer(h, 10**6)
        self.assertEqual(h.zustand[0], VOLL-10-6)   # höchstens 6; der Rest von 0,8 bleibt
        h.getragen = 0
        for _ in range(9): g.treffer(h, 100)
        self.assertEqual(h.zustand[0], VOLL-16)     # Was nicht getragen wird, leidet nicht.

    def test_tank_verliert_je_treffer_die_haelfte(self):
        h, g = self.tank, self.w.haltbarkeit
        for _ in range(10): g.treffer(h, 50)
        self.assertEqual(h.zustand, [VOLL-9, VOLL-3, VOLL-3, VOLL])     # so viel wie andere nach fünf Treffern
        g.niederlage(h)
        self.assertEqual(h.zustand, [VOLL-29, VOLL-23, VOLL-23, VOLL])  # Niederlage und Waffe zählen voll.
        g.waffe(h)
        self.assertAlmostEqual(g.rest[h.id][3], 3/15)
        h.weg = 2                                                       # Vorstoß ist kein Tank.
        for _ in range(5): g.treffer(h, 50)
        self.assertEqual(h.zustand, [VOLL-38, VOLL-26, VOLL-26, VOLL])

    def test_schlag_und_niederlage_in_der_muehle(self):
        l = self.hinein(*self.h)
        v = next(iter(l.menge.values()))
        self.w.wege.gestalt(self.tank).schild, self.w.wege.gestalt(self.tank).schild_bis = 10**6, self.w.heute+99
        l.leiden(self.tank, 40, v)                  # ganz abgefangen: nur die Waffe samt Schild arbeitet
        self.assertEqual((self.tank.hp, self.tank.zustand[:3]), (100, [VOLL]*3))
        self.assertGreater(self.w.haltbarkeit.rest[self.tank.id][3], 0)
        l.leiden(self.heiler, 5000, v)
        self.assertEqual((self.heiler.hp, self.heiler.zustand), (0, [VOLL-26, VOLL-20, VOLL-20, VOLL]))

    def test_niederlage_draussen(self):
        h, k = self.tank, self.w.kampf
        h.x, h.z = -44., 19.
        v = next(iter(k.menge.values()))
        k.einschlag(v, h, 500)
        self.assertEqual((h.hp, h.zustand), (70, [VOLL-23, VOLL-20, VOLL-20, VOLL]))
        self.assertEqual(self.w.buch._konto(h.id).zustand, h.zustand)

    def test_bei_null_ist_schluss_und_flicken_geht(self):
        h, g = self.tank, self.w.haltbarkeit
        h.zustand, h.gold, h.beutel, h.stufe = [0]*4, 40, {"erz":3}, 20
        for _ in range(9): g.treffer(h, 100); self.w.heute += 1; g.waffe(h)
        g.niederlage(h)
        self.w.sichern()
        self.assertEqual((h.zustand, h.getragen, self.w.buch._konto(h.id).zustand), ([0]*4, 15, [0]*4))
        for j in range(3): self.flick(h, platz=j, lohn=0)
        self.flick(h, platz=3, lohn=r.preis(0, r.METALL, 0, 20)[0])
        self.assertEqual(h.zustand, [VOLL]*4)

    def test_waffe_zahlt_zeit_nicht_treffer(self):
        h, g = self.bogen, self.w.haltbarkeit
        for i in range(21):                         # 20 s Kampf, je Takt drei Ziele, dazu 3 s für den ersten
            self.w.heute += 1
            for _ in range(3): g.waffe(h)
        self.w.heute += 900
        g.waffe(h)                                  # Pause zählt höchstens 3 s: zusammen 26 s
        self.assertEqual(h.zustand, [VOLL, VOLL, VOLL, VOLL-1])
        self.assertAlmostEqual(g.rest[h.id][3], 26/15-1)

    def test_schwache_waffe_und_tierbiss(self):
        l = self.hinein(*self.h)
        g, v = self.w.wege, next(iter(l.menge.values()))
        voll = g.schaden(self.glut, v, 1000)
        self.glut.zustand[3] = 0
        self.assertEqual(g.schaden(self.glut, v, 1000), round(voll*.7))
        g.tiere.ohne_waffe = True
        self.assertEqual(g.schaden(self.glut, v, 1000), voll)
        g.getroffen(self.glut, v, 5)
        self.assertNotIn(self.glut.id, self.w.haltbarkeit.uhr)
        g.tiere.ohne_waffe = False
        g.getroffen(self.glut, v, 5)
        self.assertIn(self.glut.id, self.w.haltbarkeit.uhr)

    def test_zerschlissene_ruestung_schuetzt_nicht(self):
        h = self.tank
        self.assertEqual(h.offen(), 0)
        h.zustand = [300, 300, 300, 0]
        self.assertEqual(h.offen(), 0)
        h.zustand = [0, 0, 0, VOLL]
        self.assertEqual(h.offen(), 4)              # wie ausgezogen
        h.getragen = 8
        self.assertEqual(h.offen(), 4)

    def test_duell_kostet_nichts(self):
        a, b, k = self.tank, self.stoss, self.w.kampf
        a.x, a.z, b.x, b.z = 60., 60., 61., 60.
        a.duel, b.duel = b.id, a.id
        k.eisen[b.id] = self.w.heute+99
        with unittest.mock.patch.object(k, "frei", lambda *_:True), unittest.mock.patch.object(k.land.land, "gerade", lambda *_:True):
            for _ in range(2): k.aufloesen(a, (0, b.id, False, "Angriff", 20, 5., {}, 0))
            self.assertEqual(b.hp, 80)
            a.zustand[3] = 0
            k.aufloesen(a, (0, b.id, False, "Angriff", 20, 5., {}, 0))
        self.assertEqual((b.hp, b.zustand, a.zustand[:3], self.w.haltbarkeit.uhr), (66, [VOLL]*4, [VOLL]*3, {}))
        k.beenden(a, "Ende")

    def test_flicken_zahlt_einmal(self):
        h = self.tank
        h.stufe, h.gold, h.beutel, h.zustand = 20, 40, {"erz":3}, [900, VOLL, VOLL, 400]
        self.w.sichern()
        self.w.tun(h, dict(typ="flickstand", nr=h.nr+1))
        m = [p for i, p in self.w.meldungen if i==h.id and p["typ"]=="flickstand"][-1]
        self.assertEqual([(t["zustand"], t["lohn"], t["ware"], t["menge"]) for t in m["teile"]], [(90, 0, "", 0), (100, 0, "", 0), (100, 0, "", 0), (40, 7, "erz", 1)])
        self.nichts(h, dict(typ="flicken", platz=3, lohn=6), "Preis hat sich geändert")
        self.nichts(h, dict(typ="flicken", platz=3), "Ungültige Menge")
        self.nichts(h, dict(typ="flicken", platz=3, lohn=7, zustand=1000), "fremde Zustandsdaten")
        self.nichts(h, dict(typ="flicken", platz=1, lohn=0), "ist heil")
        self.nichts(h, dict(typ="flicken", platz=1, stueck=1, lohn=0), "Genau ein Stück")
        self.nichts(h, dict(typ="flicken", platz=3, behelf=True), "Notbehelf")
        d = dict(typ="flicken", nr=h.nr+1, platz=3, lohn=7)
        antwort = self.w.tun(h, d)
        for _ in range(3): self.assertEqual(self.w.tun(h, dict(d)), antwort)     # doppelte Nachricht: dieselbe Antwort, nichts bezahlt
        self.assertEqual((h.gold, h.beutel, h.zustand), (33, {"erz":2}, [900, VOLL, VOLL, VOLL]))
        self.assertEqual(self.w.buch.db.execute("SELECT gold FROM kasse WHERE name='schmied'").fetchone()[0], 7)
        self.assertEqual(self.flick(h, platz=0, lohn=0), "Glutplatte, Gewand ist wieder heil.")
        self.assertEqual((h.gold, self.w.buch._konto(h.id).zustand), (33, [VOLL]*4))

    def test_flicken_ohne_mittel_und_gesperrt(self):
        h = self.bogen
        h.stufe, h.gold, h.beutel, h.zustand[3] = 20, 40, {}, 100
        self.w.sichern()
        lohn = r.preis(100, r.HOLZ, 0, 20)[0]
        self.nichts(h, dict(typ="flicken", platz=3, lohn=lohn), "Holz")
        self.assertEqual((h.gold, h.zustand[3]), (40, 100))
        h.beutel = {"holz":5}
        self.w.sichern()
        with self.w.buch.db: self.w.buch.db.execute("INSERT INTO warensperre VALUES(?,'holz')", (h.id,))
        self.nichts(h, dict(typ="flicken", platz=3, lohn=lohn), "gesperrt")
        self.assertIn("notdürftig", self.flick(h, platz=3, behelf=True))
        self.assertEqual((h.gold, h.beutel, h.zustand[3]), (40, {"holz":5}, 200))
        h.stufe, h.zustand[3] = 4, 100                                           # bis Stufe 4 umsonst
        self.flick(h, platz=3, lohn=0)
        self.assertEqual((h.gold, h.zustand[3]), (40, VOLL))

    def test_einzelstueck(self):
        h, db = self.tank, self.w.buch.db
        h.gold, h.beutel = 40, {"fell":4}
        with db:
            i, ring, lager = (db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort,zustand) VALUES(?,3,10,?,?,250)", (v, h.id, ort)).lastrowid
                              for v, ort in (("satz1_platz0", "tasche"), ("satz1_platz4", "tasche"), ("satz1_platz0", "lager")))
        self.w.sichern()
        lohn, menge = r.preis(250, r.STOFF, 3, 10)
        for x in (ring, lager): self.nichts(h, dict(typ="flicken", stueck=x, lohn=lohn), "liegt nicht in deiner Tasche")
        self.assertIn("Nachtseide ist wieder heil", self.flick(h, stueck=i, lohn=lohn))
        self.assertEqual((h.gold, h.beutel), (40-lohn, {"fell":4-menge}))
        self.assertEqual([x for x, in db.execute("SELECT zustand FROM stueck ORDER BY id")], [VOLL, 250, 250])
        self.assertEqual(db.execute("SELECT gold FROM kasse WHERE name='schneider'").fetchone()[0], lohn)

    def test_nicht_im_kampf(self):
        l = self.hinein(*self.h)
        self.tank.zustand[0] = 500
        self.w.sichern()
        l.wecken(next(iter(l.menge.values())))
        self.nichts(self.tank, dict(typ="flicken", platz=0, lohn=0), "Kampf")


del Grund, Muehlengrund
if __name__=="__main__":
    unittest.main()
