"""O46: die Hinweise zu Zuzug, Hausbau, Baustopp, Stadtrang, Baubereich und Einlagern in orte.py.

Aufruf im Ordner Server: python -B -m unittest test_orte_bau
"""
import sqlite3
import unittest
from unittest.mock import patch

from kern import Halt
from orte import BAUZEIT
from ortsregeln import umland
import test_weltzustand
from test_weltzustand import regeln
from welt import Welt


class Ortsbau(unittest.TestCase):
    setUp, tearDown, neu, erneut, tun, schritt, ort = (getattr(test_weltzustand.Weltzustand, n) for n in
        ("setUp", "tearDown", "neu", "erneut", "tun", "schritt", "ort"))

    def laufen(self, sekunden):
        for _ in range(round(sekunden*2)):
            self.schritt(.5)

    def bauten(self, o, *namen):
        o.bauten = [dict(platz=i, bau=b) for i, b in enumerate(namen, 1)]
        for b in o.bauten:
            self.w.land.land.haus(o.platz(b["platz"]), b["bau"])

    def test_wartender_zuzug_laesst_bauen(self):
        o = self.ort()
        self.bauten(o, "haus", "brunnen", "werkstatt")
        self.laufen(5)
        self.assertTrue(o.zug)
        o.kasse["korn"] = 0
        self.laufen(5)
        self.assertIn("wartet", o.notiz)
        self.tun(self.a, "bauen", bau="hof")          # Nur der Hof bringt wieder Korn.
        self.laufen(BAUZEIT+15)
        self.assertEqual(o.zahl("hof"), 1)
        self.assertTrue(o.zug)
        o.kasse["korn"] = 9
        self.laufen(30)
        self.assertGreaterEqual(len(o.bewohner), 1)

    def test_gestoppter_hausbau_bleibt_gestoppt(self):
        o = self.ort()
        self.bauten(o, "brunnen", "werkstatt")
        self.laufen(5)
        self.assertEqual((o.baustelle["bau"], o.baustelle["auto"]), ("haus", True))
        self.tun(self.a, "baustopp")
        self.laufen(20)
        self.assertFalse(o.baustelle)
        self.assertEqual((o.kasse["holz"], o.kasse["gold"]), (8, 12))
        s = self.w.welt_sichern()                      # Der Stopp übersteht den Neustart.
        self.w.pause()
        self.w = Welt(":memory:", regeln, s)
        self.a, o = self.erneut(self.ta), self.w.land.orte[1]
        self.laufen(20)
        self.assertFalse(o.baustelle)
        self.tun(self.a, "bauen", bau="haus")          # Ein eigener Auftrag hebt ihn auf.
        self.laufen(BAUZEIT+15)
        self.assertEqual(o.zahl("haus"), 1)
        self.assertTrue(o.zug or o.bewohner)

    def test_voll_bebauter_ort_wird_stadt(self):
        o = self.ort()
        o.plaetze = self.w.land.land.bauplaetze(o.x, o.z)
        self.assertGreaterEqual(len(o.plaetze), 8)
        o.plaetze += umland(self.w.land.land, o, 24, lambda u, v:False)
        namen = ["brunnen", "markt", "gasthaus", "backhaus", "wachhaus", "heilhaus", "hof", "werkstatt", "hof", "werkstatt"]
        self.bauten(o, *namen, *["haus"]*(len(o.plaetze)-len(namen)))
        o.kasse["korn"] = 99
        o.stufe = 2
        o.bewohner = [dict(job=p*10+i, bett=0) for p in range(2, 10) for i in (1, 2)]
        self.assertEqual(o.frei(self.w.land.land), [])
        self.assertEqual(self.w.land.rang(o), (3, []))

    def test_spieler_im_baubereich_haelt_bau_nicht_auf(self):
        o = self.ort()
        self.tun(self.a, "bauen", bau="haus")
        p = o.platz(1)
        self.b.x, self.b.z = p["x"], p["z"]            # Steht einfach da und tut nichts.
        self.laufen(BAUZEIT+40)
        self.assertEqual(o.zahl("haus"), 1)
        land = self.w.land.land
        self.assertTrue(land.aussen(p, "haus", self.b.x, self.b.z))
        self.assertTrue(land.ausgang(self.b.x, self.b.z, False))
        self.assertLess(abs(self.b.x-p["x"])+abs(self.b.z-p["z"]), 12)

    def test_baubereich_ohne_ausweg_wartet_unveraendert(self):
        o = self.ort()
        self.tun(self.a, "bauen", bau="haus")
        p = o.platz(1)
        self.b.x, self.b.z = p["x"], p["z"]
        land = self.w.land.land
        with patch.object(land, "_neubau", return_value=None), patch.object(land, "umkreis", return_value=None):
            self.laufen(BAUZEIT+40)
        self.assertEqual((o.zahl("haus"), self.b.x, self.b.z, land.bauten), (0, p["x"], p["z"], {}))
        self.assertEqual(o.notiz, "Ein Spieler steht im Baubereich.")
        self.laufen(1)
        self.assertEqual(o.zahl("haus"), 1)

    def test_vorwarnung_laesst_zeit_zum_gehen(self):
        o = self.ort()
        self.tun(self.a, "bauen", bau="haus")
        p = o.platz(1)
        self.b.x, self.b.z = p["x"], p["z"]
        while "Spieler" not in o.notiz:
            self.schritt(.1)
        self.assertTrue(any(i==self.b.id and "zur Seite" in m.get("text", "") for i, m in self.w.meldungen))
        self.assertEqual((self.b.x, self.b.z), (p["x"], p["z"]))
        self.b.x -= 6
        ort = self.b.x, self.b.z
        self.schritt(.2)
        self.assertEqual((o.zahl("haus"), self.b.x, self.b.z), (1, *ort))

    def test_einlagern_mit_gescheiterter_buchung(self):
        o = self.ort()
        vor = self.w.buch.pruefsumme()
        for ware in ("holz", "gold"):
            with self.subTest(ware):
                with patch.object(self.w.buch, "belegen", side_effect=sqlite3.OperationalError("voll")):
                    with self.assertRaises(sqlite3.OperationalError):
                        self.tun(self.a, "lagern", ware=ware, menge=3)
                self.assertTrue(self.w.gesperrt)
                with self.assertRaises(Halt):          # Weder Speicherlauf noch Abmelden schreibt Halbes.
                    self.w.sichern()
                self.w.weg(self.a)
                self.assertEqual(self.w.buch.pruefsumme(), vor)
                s = self.w.buch.welt_sichern()
                self.w.pause()
                self.w = Welt(":memory:", regeln, s)
                self.a, o = self.erneut(self.ta), self.w.land.orte[1]
                self.assertEqual((self.a.gold, self.a.beutel["holz"], o.kasse["holz"], o.kasse["gold"]), (40, 16, 8, 12))
                vor = self.w.buch.pruefsumme()
        self.tun(self.a, "lagern", ware="holz", menge=3)
        self.assertEqual((self.a.beutel["holz"], o.kasse["holz"]), (13, 11))


if __name__ == "__main__":
    unittest.main()
