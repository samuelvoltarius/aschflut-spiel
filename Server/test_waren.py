"""Honig, Wachs und Leder gehen jeden Weg der anderen Waren: Tausch, Markt, Post, Lager, Auktion. Nichts entsteht, nichts verschwindet.

Aufruf im Ordner Server: python -B -m unittest test_waren
"""
import unittest

from besitz import WARENNAME, Buchung
from kern import TRAGLAST, WAREN, Halt
import test_besitz
import test_weltzustand
from test_besitz import A, B, C
from welt import Welt

NEU = ("honig", "wachs", "leder")


class Hand(unittest.TestCase):
    """Von Figur zu Figur und über den Marktstand."""
    def setUp(self):
        self.t = test_weltzustand.Weltzustand()
        self.t.setUp()
        self.addCleanup(self.t.tearDown)

    def test_tauschen(self):
        t = self.t
        for i, ware in enumerate(NEU):
            with self.subTest(ware):
                t.a.beutel, t.b.beutel = {ware:5}, {"holz":4}
                t.b.gold = 40
                vor = t.a.gold
                t.tun(t.a, "anbieten", ziel=t.b.id)
                x = t.w.handel[t.a.id]
                t.tun(t.a, "gebot", handel=x.id, revision=0, ware=ware, menge=3, gold=0)
                t.tun(t.b, "gebot", handel=x.id, revision=1, ware="holz", menge=2, gold=6)
                t.tun(t.a, "bestaetigen", handel=x.id, revision=2)
                t.tun(t.b, "bestaetigen", handel=x.id, revision=2)
                self.assertEqual((t.a.beutel[ware], t.a.beutel["holz"], t.a.gold-vor), (2, 2, 6))
                self.assertEqual((t.b.beutel[ware], t.b.beutel["holz"], t.b.gold), (3, 2, 34))

    def test_marktstand(self):
        t = self.t
        o = t.ort()
        o.bauten = [{"platz":1, "bau":"markt"}]
        t.b.x, t.b.z = t.a.x, t.a.z
        for ware in NEU:
            with self.subTest(ware):
                t.a.beutel, t.b.beutel, t.b.gold = {ware:4}, {}, 40
                vor = t.a.gold
                t.tun(t.a, "verkaufen", ware=ware, menge=4, preis=5)
                nr = max(t.w.markt.offen)
                self.assertEqual(t.a.beutel.get(ware, 0), 0)
                t.tun(t.b, "kaufen", angebot=nr, menge=3)
                t.tun(t.a, "zurueck", angebot=nr)
                self.assertEqual((t.b.beutel[ware], t.b.gold, t.a.beutel[ware], t.a.gold-vor), (3, 25, 1, 15))
                self.assertNotIn(nr, t.w.markt.offen)

    def test_zu_schwer(self):
        t = self.t
        o = t.ort()
        o.bauten = [{"platz":1, "bau":"markt"}]
        t.b.x, t.b.z = t.a.x, t.a.z
        t.a.beutel, t.b.beutel, t.b.gold = {"leder":2}, {"honig":TRAGLAST-1}, 40
        t.tun(t.a, "verkaufen", ware="leder", menge=2, preis=1)
        with self.assertRaisesRegex(Halt, "Platz"):
            t.tun(t.b, "kaufen", angebot=max(t.w.markt.offen), menge=2)
        t.tun(t.b, "kaufen", angebot=max(t.w.markt.offen), menge=1)


class Ferne(test_besitz.Grund):
    """Post, Lager und Auktion über die Website."""
    def setUp(self):
        super().setUp()
        vorher = self.anfang
        with Buchung(self.w) as b:
            for ware in NEU:
                b.ware(self.f["Bela"], "tasche", ware, 6)
        self.anfang = self.summe()
        for ware in NEU:
            self.assertEqual(self.anfang[ware], vorher[ware]+6)   # Auch der Vorrat der Zuflucht zählt mit.

    def test_namen(self):
        self.assertEqual(list(WAREN), list(WARENNAME))

    def test_post_und_lager(self):
        for ware in NEU:
            with self.subTest(ware):
                self.ok("senden", B, held=self.f["Bela"], an="Cora", betreff=WARENNAME[ware], text="", ware=ware, menge=4)
                Welt.jetzt += 86400
                s = self.ok("postfach", C, held=self.f["Cora"])["sendungen"][0]
                self.assertEqual((s["waren"][0]["ware"], s["waren"][0]["name"], s["waren"][0]["menge"]), (ware, WARENNAME[ware], 4))
                self.ok("holen", C, held=self.f["Cora"], sendung=s["id"], ziel="lager")
                self.nein("holen", C, held=self.f["Cora"], sendung=s["id"], ziel="tasche")
                self.assertEqual(self.summe(), self.anfang)

    def test_auktion(self):
        for ware in NEU:
            with self.subTest(ware):
                i = self.biete_an(ware=ware, start=2, sofort=5)
                self.ok("kaufen", A, auktion=i, preis=5)
                self.nein("kaufen", C, auktion=i, preis=5)
                s = self.ok("postfach", A, held=self.f["Amelie"])["sendungen"][0]
                self.ok("holen", A, held=self.f["Amelie"], sendung=s["id"], ziel="tasche")
                self.assertEqual((self.held("Amelie").beutel[ware], self.held("Bela").beutel[ware]), (4, 2))
                self.assertEqual(self.summe(), self.anfang)


if __name__ == "__main__":
    unittest.main()
