"""Beute (Z64): Anteile, Verteilung, Abbruch, volle Tasche, Verlassen der Gruppe, Neustart.

Aufruf im Ordner Server: python -B -m unittest test_beute
"""
import logging
import random
import sqlite3
import unittest
from unittest.mock import patch

import besitz
import beute
from beute import ABHOLZEIT, WAHLZEIT
from lieferketten import BETRIEBE
from kern import GEGNER_AB, Halt
from post import Post
from test_besitz import alles
from welt import Welt


class Wurf:
    """Zufall nach Drehbuch: Fund ja oder nein, wer gelost wird, welche Würfe fallen."""
    def __init__(self, fund=True, wer=None, wuerfe=None):
        self.fund, self.wer, self.wuerfe = fund, wer, wuerfe

    def random(self): return 0. if self.fund else .99
    def choices(self, a, g): return [2]
    def choice(self, a): return self.wer if self.wer in a else a[0]
    def sample(self, a, n): return (self.wuerfe or list(range(90, 0, -7)))[:n]


class Beutetest(unittest.TestCase):
    def setUp(self):
        Welt.jetzt = 1_000_000
        self.w = Welt(":memory:", alles)
        self.h, self.t = {}, {}
        for n, r in (("Amelie", "magie"), ("Bela", "bogen"), ("Cora", "krieger"), ("Dario", "krieger")):
            self.h[n], self.t[n] = self.w.neu(dict(typ="beitritt", version=1, name=n, rolle=r, form="w"))
        self.a, self.b, self.c, self.d = self.h.values()
        self.w.beute.zufall = Wurf(False)

    def tearDown(self):
        self.w.pause()

    def tun(self, h, typ, **f):
        d = dict(typ=typ, nr=h.nr+1, **f)
        return d, self.w.tun(h, d)

    def schritt(self, dt):
        self.w.tick(dt, self.w.heute+dt)

    def erneut(self, n):
        self.h[n] = self.w.neu(dict(typ="beitritt", version=1, ticket=self.t[n]))[0]
        return self.h[n]

    def gruppe(self, *wer, art="bedarf"):
        leiter = wer[0]
        for h in wer:
            h.x, h.z = 0., 40.
        for h in wer[1:]:
            self.schritt(1.1)
            self.tun(leiter, "gruppeEinladen", ziel=h.id)
            self.tun(h, "gruppeAnnehmen", einladung=self.w.gruppen.post[h.id][0])
        if art!="persoenlich":
            self.tun(leiter, "gruppeBeute", art=art)

    def feind(self, *wer, hp=5):
        z = self.w.kampf.menge[GEGNER_AB]
        z.hp = hp
        for h in wer:
            h.x, h.z = z.x+2, z.z
            z.beitraege[str(h.id)] = 20
        return z

    def fall(self, schlag, *mit, fund=False, wer=None, wuerfe=None):
        """Lässt den ersten Gegner durch einen echten Schlag fallen."""
        z = self.feind(schlag, *mit)
        self.w.beute.zufall = Wurf(fund, wer, wuerfe)
        d, r = self.tun(schlag, "schlag", ziel=z.id)
        self.schritt(.6)
        self.assertEqual(z.hp, 0)
        return d, r

    def lose(self, wo="1"):
        return self.w.buch.db.execute(f"SELECT * FROM beutelos WHERE {wo} ORDER BY id").fetchall()

    def stuecke(self):
        return [(s["besitzer"], s["ort"]) for s in self.w.buch.db.execute("SELECT * FROM stueck ORDER BY id")]

    def summe(self):
        return dict(self.w.buch.besitzsummen())

    # ---- Anteile
    def test_jeder_bekommt_seinen_anteil(self):
        v = self.summe()
        self.fall(self.a, self.b, self.c)
        self.assertEqual([(h.gold, h.xp, h.beutel.get("erz", 0)) for h in (self.a, self.b, self.c, self.d)],
                         [(44, 32, 1)]*3+[(40, 0, 0)])
        n = self.summe()
        self.assertEqual((n["gold"]-v["gold"], n["erz"]-v["erz"]), (12, 3))

    def test_heilen_und_schuetzen_zaehlt(self):
        z = self.feind(self.a, hp=122)
        z.beitraege = {str(self.a.id):20}
        self.a.hp = 40
        self.b.x, self.b.z = self.a.x, self.a.z
        self.tun(self.b, "helfen", ziel=self.a.id)
        self.assertGreaterEqual(z.beitraege[str(self.b.id)], beute.ANTEIL)
        vor = z.beitraege[str(self.a.id)]
        for _ in range(30):
            self.schritt(.1)
        self.assertGreater(z.beitraege[str(self.a.id)], vor)
        z.hp = 5
        self.tun(self.a, "schlag", ziel=z.id)
        self.schritt(.6)
        self.assertEqual((z.hp, self.b.xp), (0, 32))

    def test_zu_wenig_oder_zu_weit(self):
        z = self.feind(self.a, self.b, self.c)
        z.beitraege[str(self.b.id)] = 5
        self.c.x += 30
        self.tun(self.a, "schlag", ziel=z.id)
        self.schritt(.6)
        self.assertEqual((self.a.xp, self.b.xp, self.c.xp), (32, 0, 0))

    def test_volle_tasche_geht_zur_post(self):
        self.a.beutel["holz"] = 0
        while besitz.ladung(self.a.beutel)<besitz.TRAGLAST:
            self.a.beutel["holz"] += 1
        self.w.sichern()
        v = self.summe()
        self.fall(self.a)
        self.assertNotIn("erz", {k:n for k, n in self.a.beutel.items() if n and k=="erz"})
        s, = self.w.post.liste(self.a.id)
        self.assertEqual((s["art"], s["waren"][0]["ware"], s["waren"][0]["menge"]), ("beute", "erz", 1))
        self.assertEqual(s["frist"], Welt.jetzt+ABHOLZEIT)
        self.assertEqual(self.summe()["erz"]-v["erz"], 1)
        # Frist vorbei: ins Lager, genau einmal
        Welt.jetzt += ABHOLZEIT+1
        self.w.post.faellig()
        self.assertEqual(self.w.post.liste(self.a.id), [])
        self.w.post.faellig()
        lager = dict(self.w.buch.db.execute("SELECT ware,menge FROM lager WHERE held=?", (self.a.id,)).fetchall())
        self.assertEqual(lager, {"erz":1})
        self.assertEqual(self.w.post.liste(self.a.id), [])
        self.assertEqual(self.summe()["erz"]-v["erz"], 1)

    def test_volles_lager_verlaengert_die_frist(self):
        with self.w.buch.db:
            self.w.buch.db.execute("INSERT INTO lager VALUES(?,?,?)", (self.a.id, "holz", besitz.LAGERLAST//besitz.WAREN["holz"]))
        with besitz.Buchung(self.w) as b:
            self.w.post.einwerfen(b, "beute", self.a.id, "Deine Beute", "", waren=[("erz", 1)], frist=10)
        v = self.summe()
        Welt.jetzt += 11
        self.w.post.faellig()
        s, = self.w.post.liste(self.a.id)
        self.assertEqual((s["frist"], s["abgeholt"], self.summe()), (Welt.jetzt+ABHOLZEIT, False, v))

    # ---- Abbruch der Verbindung
    def test_abbruch_kurz_vor_dem_sieg(self):
        z = self.feind(self.a, self.b)
        self.w.weg(self.b)
        self.tun(self.a, "schlag", ziel=z.id)
        self.schritt(.6)
        b = self.erneut("Bela")
        self.assertEqual((b.gold, b.xp, b.beutel["erz"]), (44, 32, 1))
        self.assertIn("Gemeinsame Jagd", self.w.buch.zuletzt(b.id)[1])

    def test_lange_weg_oder_fern_abgemeldet(self):
        z = self.feind(self.a, self.b, self.c)
        self.c.x += 40
        self.w.weg(self.b)
        self.w.weg(self.c)
        self.w.zeit += (beute.FORT+1)*1_000_000
        self.tun(self.a, "schlag", ziel=z.id)
        self.schritt(.6)
        self.assertEqual((self.erneut("Bela").xp, self.erneut("Cora").xp), (0, 0))

    def test_neustart_mitten_im_kampf(self):
        z = self.feind(self.a, self.b)
        s = self.w.welt_sichern()
        self.w.pause()
        self.w = Welt(":memory:", alles, s)
        a = self.erneut("Amelie")
        z = self.w.kampf.menge[GEGNER_AB]
        self.w.beute.zufall = Wurf(False)
        a.x, a.z = z.x+2, z.z
        self.tun(a, "schlag", ziel=z.id)
        self.schritt(.6)
        self.assertEqual((a.xp, self.erneut("Bela").xp), (32, 32))

    # ---- Einzelstücke
    def test_persoenlich_gelost(self):
        self.fall(self.a, self.b, fund=True, wer=self.b.id)
        self.assertEqual(self.stuecke(), [(self.b.id, "tasche")])
        l, = self.lose()
        self.assertEqual((l["fertig"], l["gewinner"], l["stueck"]), (1, self.b.id, 1))

    def test_bedarf_vor_zweitbedarf(self):
        self.gruppe(self.a, self.b, self.c)
        self.fall(self.a, self.b, self.c, fund=True, wer=self.a.id, wuerfe=[99, 20, 50])
        self.assertEqual(self.stuecke(), [])
        los = self.lose()[0]["id"]
        self.tun(self.a, "beuteWahl", los=los, wahl="zweitbedarf")
        self.tun(self.b, "beuteWahl", los=los, wahl="bedarf")
        with self.assertRaisesRegex(Halt, "steht schon fest"):
            self.tun(self.b, "beuteWahl", los=los, wahl="verzicht")
        d, r = self.tun(self.c, "beuteWahl", los=los, wahl="bedarf")
        self.assertEqual(self.w.tun(self.c, d), r)
        self.assertEqual(self.stuecke(), [(self.c.id, "tasche")])
        with self.assertRaisesRegex(Halt, "schon entschieden"):
            self.tun(self.a, "beuteWahl", los=los, wahl="bedarf")

    def test_fremde_waehlen_nicht_mit(self):
        """Dario kämpft ohne Gruppe mit. Er hat dieselbe Aussicht auf das Los, stimmt aber nicht in der Gruppe ab."""
        self.gruppe(self.a, self.b)
        self.fall(self.a, self.b, self.d, fund=True, wer=self.a.id)
        los = self.lose()[0]["id"]
        with self.assertRaises(Halt):
            self.tun(self.d, "beuteWahl", los=los, wahl="bedarf")
        with self.assertRaises(Halt):
            self.tun(self.c, "beuteWahl", los=los, wahl="bedarf")
        self.assertEqual([m["los"] for i, m in self.w.meldungen if i==self.b.id and m["typ"]=="beute"][-1], los)

    def test_kein_bedarf_ohne_verbesserung(self):
        self.gruppe(self.a, self.b)
        with self.w.buch.db:
            for i in range(5):
                self.w.buch.db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES(?,5,20,?,'lager')", (f"satz0_platz{i}", self.a.id))
        self.fall(self.a, self.b, fund=True, wer=self.a.id)
        los = self.lose()[0]["id"]
        vor = self.w.buch.pruefsumme()
        with self.assertRaisesRegex(Halt, "Gleichwertiges"):
            self.tun(self.a, "beuteWahl", los=los, wahl="bedarf")
        self.assertEqual(vor, self.w.buch.pruefsumme())

    def test_frist_ohne_antwort(self):
        self.gruppe(self.a, self.b)
        self.fall(self.a, self.b, fund=True, wer=self.a.id, wuerfe=[10, 80])
        self.tun(self.a, "beuteWahl", los=1, wahl="verzicht")
        Welt.jetzt += WAHLZEIT+1
        with self.assertRaises(Halt):
            self.tun(self.b, "beuteWahl", los=1, wahl="bedarf")
        self.schritt(1.1)
        self.schritt(1.1)
        self.assertEqual(self.stuecke(), [(self.b.id, "tasche")])

    def test_alle_verzichten(self):
        self.gruppe(self.a, self.b)
        self.fall(self.a, self.b, fund=True, wer=self.a.id, wuerfe=[10, 80])
        for h in (self.a, self.b):
            self.tun(h, "beuteWahl", los=1, wahl="verzicht")
        self.assertEqual(self.stuecke(), [(self.b.id, "tasche")])

    def test_verlassen_und_abmelden_waehrend_der_wahl(self):
        self.gruppe(self.a, self.b, self.c)
        self.fall(self.a, self.b, self.c, fund=True, wer=self.a.id, wuerfe=[5, 60, 90])
        self.tun(self.b, "beuteWahl", los=1, wahl="bedarf")
        self.tun(self.b, "gruppeVerlassen")
        self.w.weg(self.b)
        self.w.weg(self.c)
        self.tun(self.a, "beuteWahl", los=1, wahl="bedarf")
        self.assertEqual(self.stuecke(), [])
        c = self.erneut("Cora")
        self.w.stand(c)
        m = [m for i, m in self.w.meldungen if i==c.id and m["typ"]=="beute"][-1]
        self.assertEqual((m["los"], m["wahl"]), (1, ""))
        self.tun(c, "beuteWahl", los=1, wahl="zweitbedarf")
        self.assertEqual(self.stuecke(), [(self.b.id, "tasche")])
        self.assertIn("Du erhältst", self.w.buch.zuletzt(self.erneut("Bela").id)[1])

    def test_neustart_waehrend_der_wahl(self):
        self.gruppe(self.a, self.b)
        self.fall(self.a, self.b, fund=True, wer=self.a.id, wuerfe=[70, 80])
        self.tun(self.a, "beuteWahl", los=1, wahl="bedarf")
        s = self.w.welt_sichern()
        self.w.pause()
        Welt.jetzt += WAHLZEIT+1
        self.w = Welt(":memory:", alles, s)
        self.schritt(1.1)
        self.assertEqual(self.stuecke(), [(self.a.id, "tasche")])

    def test_volle_faecher(self):
        with self.w.buch.db:
            for _ in range(besitz.TASCHENPLAETZE):
                self.w.buch.db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES('satz0_platz0',0,1,?,'tasche')", (self.a.id,))
        self.fall(self.a, fund=True, wer=self.a.id)
        self.assertEqual(self.stuecke()[-1], (self.a.id, "post"))
        s, = self.w.post.liste(self.a.id)
        self.assertEqual(len(s["stuecke"]), 1)
        Welt.jetzt += ABHOLZEIT+1
        self.w.post.faellig()
        self.assertEqual(self.stuecke()[-1], (self.a.id, "lager"))

    def test_pechschutz(self):
        z = self.w.kampf.menge[GEGNER_AB]
        with self.w.buch.db:
            self.w.buch.db.execute("INSERT INTO beutepech VALUES(?,?)", (z.id, beute.SPAETESTENS-1))
        self.fall(self.a)
        self.assertEqual(len(self.stuecke()), 1)
        self.assertEqual(self.w.buch.db.execute("SELECT nieten FROM beutepech").fetchone()[0], 0)

    # ---- Vereinbarung
    def test_regel_nur_vorab_und_nur_leitung(self):
        self.gruppe(self.a, self.b, self.c, art="persoenlich")
        self.assertEqual({self.w.gruppen.regel[h.id] for h in (self.a, self.b, self.c)}, {"persoenlich"})
        with self.assertRaisesRegex(Halt, "leitung"):
            self.tun(self.b, "gruppeBeute", art="bedarf")
        with self.assertRaises(Halt):
            self.tun(self.a, "gruppeBeute", art="alles meins")
        with self.assertRaises(Halt):
            self.tun(self.d, "gruppeBeute", art="bedarf")
        self.feind(self.b)
        with self.assertRaisesRegex(Halt, "Kampf"):
            self.tun(self.a, "gruppeBeute", art="bedarf")
        for m in self.w.kampf.menge.values():
            m.beitraege.clear()
        self.tun(self.a, "gruppeBeute", art="bedarf")
        self.tun(self.a, "gruppeVerlassen")
        self.assertEqual({self.w.gruppen.regel.get(h.id) for h in (self.b, self.c)}, {"bedarf"})
        self.assertNotIn(self.a.id, self.w.gruppen.regel)

    # ---- Abbruch in der Buchung
    def test_abbruch_in_der_buchung(self):
        self.gruppe(self.a, self.b)
        z = self.feind(self.a, self.b)
        self.w.sichern()
        vor = self.w.buch.pruefsumme()
        self.w.beute.zufall = Wurf(True, self.a.id)
        self.tun(self.a, "schlag", ziel=z.id)
        with patch.object(self.w.buch, "quittieren", side_effect=sqlite3.OperationalError("Probe")):
            with self.assertRaises(sqlite3.OperationalError):
                self.schritt(.6)
        self.assertTrue(self.w.gesperrt)
        self.assertEqual((vor, self.a.gold, self.a.xp, self.lose()), (self.w.buch.pruefsumme(), 40, 0, []))

    def test_abbruch_bei_der_zuteilung(self):
        self.gruppe(self.a, self.b)
        self.fall(self.a, self.b, fund=True, wer=self.a.id)
        self.tun(self.a, "beuteWahl", los=1, wahl="bedarf")
        vor = self.w.buch.pruefsumme()
        d = dict(typ="beuteWahl", nr=self.b.nr+1, los=1, wahl="bedarf")
        with patch.object(besitz.Buchung, "beleg", side_effect=[1, sqlite3.OperationalError("Probe")]):
            with self.assertRaises(sqlite3.Error):
                self.w.tun(self.b, d)
        self.assertEqual((vor, self.stuecke()), (self.w.buch.pruefsumme(), []))
        self.tun(self.b, "beuteWahl", los=1, wahl="bedarf")
        self.assertEqual(len(self.stuecke()), 1)

    def test_regeln_des_echten_dienstes(self):
        """dienst.spielregeln baut die Welt anders auf als die Tests. Abmelden und Jagen müssen auch dort gehen."""
        import dienst
        import orte
        from test_weltzustand import RASTER
        land = orte.Land
        with patch("orte.Land", lambda:land(RASTER)):
            w = Welt(":memory:", dienst.spielregeln)
        a, _ = w.neu(dict(typ="beitritt", version=1, name="Edda", rolle="magie", form="w"))
        z = w.beute.kampf.menge[GEGNER_AB]
        a.x, a.z, z.hp = z.x+2, z.z, 10
        w.tun(a, dict(typ="schlag", nr=1, ziel=z.id))
        w.tick(.6, w.heute+.6)
        self.assertEqual(a.xp, 32)
        w.weg(a)
        w.pause()

    # ---- Dauerlauf mit festem Startwert: Menge und Zuordnung stimmen nach jedem Schritt
    def test_dauerlauf(self):
        r = random.Random(20261223)
        self.gruppe(self.a, self.b, self.c)
        kaempfe = gefallen = 0
        anfang, umland = self.summe(), self.w.ketten.wert("umland")   # Darin steckt schon das Startgeld der Betriebe.
        for _ in range(250):
            namen = [n for n in self.h if self.h[n].id in self.w.held]
            was = r.random()
            if was<.12 and len(namen)>1:
                self.w.weg(self.h[r.choice(namen)])
            elif was<.35:
                for n in self.h:
                    if self.h[n].id not in self.w.held:
                        self.erneut(n)
                        break
            elif was<.6:
                offen = [(l["id"], h) for l in self.lose("fertig=0") for h in self.h.values() if h.id in self.w.held]
                if offen:
                    los, h = r.choice(offen)
                    try:
                        self.tun(h, "beuteWahl", los=los, wahl=r.choice(beute.WAHL))
                    except Halt:
                        pass
            elif was<.68:
                Welt.jetzt += r.choice((30, WAHLZEIT, ABHOLZEIT))
                self.schritt(6.)
            else:
                z = self.w.kampf.leben[GEGNER_AB]
                if z.hp==0:
                    self.w.zeit = z.zurueck_us
                    self.schritt(.1)
                wer = [self.h[n] for n in r.sample(namen, r.randint(1, len(namen)))]
                for h in wer:
                    h.hp, h.bereit = 100, 0.
                    self.w.kampf.sperre.pop(h.id, None)
                self.schritt(3.)
                self.fall(*wer, fund=r.random()<.5, wer=r.choice(wer).id, wuerfe=r.sample(range(1, 101), 4))
                kaempfe += 1
                gefallen += len(wer)
            s = self.summe()
            # Das Dorf fördert und verkauft nebenher selbst (lieferketten.py); hier zählt nur die Beute.
            erz = sum(d.get("erz", 0)-b.vorrat.get("erz", 0) for d, b in zip(self.w.ketten.bestand().values(), BETRIEBE.values()))
            self.assertEqual((s["gold"]-anfang["gold"]-self.w.ketten.wert("umland")+umland, s["erz"]-anfang["erz"]-erz), (4*gefallen, gefallen))
            fertig = self.lose("fertig=1")
            self.assertEqual(sorted(l["stueck"] for l in fertig), [i for i, in self.w.buch.db.execute("SELECT id FROM stueck ORDER BY id")])
            self.assertTrue(all((s_,)==tuple(self.w.buch.db.execute("SELECT besitzer FROM stueckweg WHERE stueck=? AND folge=1", (l["stueck"],)).fetchone())
                                for l in fertig for s_ in (l["gewinner"],)))
        self.assertGreater(kaempfe, 40)
        self.assertGreater(len(self.lose("fertig=1")), 15)


if __name__=="__main__":
    logging.disable(logging.CRITICAL)
    unittest.main()
