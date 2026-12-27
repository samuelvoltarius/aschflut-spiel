"""Rückkehr nach einer Niederlage: nächstes besuchtes Gasthaus, sonst Altar (gasthaeuser.py)."""
import math
import unittest

import test_eigenes_dorf
import test_weltzustand
from kern import START
from orte import Ort
from test_weltzustand import regeln
from welt import Welt


class Gasthaus(unittest.TestCase):
    neu, erneut, tun, schritt = (getattr(test_weltzustand.Weltzustand, n) for n in ("neu", "erneut", "tun", "schritt"))
    dazu, setze, siedlung, laufen = (getattr(test_eigenes_dorf.Dorf, n) for n in ("dazu", "setze", "siedlung", "laufen"))
    setUp, tearDown = test_eigenes_dorf.Dorf.setUp, test_eigenes_dorf.Dorf.tearDown

    def gasthaus(self):
        self.siedlung()
        self.setze("brunnen", "gasthaus")
        self.platz = next(b["platz"] for b in self.o.bauten if b["bau"]=="gasthaus")
        self.tuer = self.o.platz(self.platz)["tuer"]
        self.o.bewohner.append(dict(name="Ada · Wirtin", form="w", bett=0, job=self.platz*10+1, x=self.o.x, z=self.o.z))
        self.w.land.personal(self.o)

    def meldungen(self, h):
        return [m["text"] for i, m in self.w.meldungen if i==h.id and m["typ"]=="meldung"]

    def besuchen(self, h):
        h.x, h.z = self.tuer
        self.w.land.gasthaus_merken(h)

    def fallen(self, h, x, z):
        h.x, h.z, h.hp = x, z, 5
        e = next(iter(self.w.kampf.menge.values()))
        self.w.kampf.einschlag(e, h, 500)
        self.assertEqual((h.hp, h.bis, h.rueckweg, h.unterkunft), (70, 0, [], []))
        return h.x, h.z

    def feld(self, weit=40.):
        """Ein Punkt außerhalb des Ortes, näher am Gasthaus als am Altar."""
        d = math.dist(self.tuer, START)
        return tuple(self.tuer[k]+(self.tuer[k]-START[k])/d*weit for k in (0, 1))

    def am_gasthaus(self, ort):
        self.assertLessEqual(math.dist(ort, self.tuer), 6.5)
        self.assertTrue(self.w.land.land.ausgang(*ort, False))
        self.assertTrue(self.w.kampf.schutz(*ort))

    def test_unbekannt_heisst_altar(self):
        self.gasthaus()
        self.assertEqual(self.fallen(self.d, *self.feld()), START)
        self.assertIn("Zurück am Altar.", self.meldungen(self.d)[-1])

    def test_besucht_auch_als_gast_und_ohne_verlust(self):
        self.gasthaus()
        gast = self.d
        self.assertNotIn(gast.id, self.o.gruppe)
        self.besuchen(gast); self.besuchen(gast)
        self.assertEqual(gast.gasthaeuser, [1])
        self.assertEqual(sum("kennst du jetzt" in m for m in self.meldungen(gast)), 1)
        vor = gast.gold, dict(gast.beutel), self.o.kasse["gold"]
        self.am_gasthaus(self.fallen(gast, *self.feld()))
        self.assertEqual((gast.gold, dict(gast.beutel), self.o.kasse["gold"]), vor)
        self.assertRegex(self.meldungen(gast)[-1], "^Ada · Wirtin: .*Gasthaus von Neuhain")

    def test_takt_merkt_den_besuch(self):
        self.gasthaus()
        h = self.d
        h.x, h.z = self.o.x, self.o.z
        weit = math.dist((h.x, h.z), self.tuer)
        self.assertGreater(weit, 4)
        self.laufen(1); self.assertEqual(h.gasthaeuser, [])
        h.x, h.z = self.tuer
        for _ in range(11): self.schritt(.1)
        self.assertEqual(h.gasthaeuser, [1])

    def test_naeher_am_altar_bleibt_es_beim_altar(self):
        self.gasthaus(); self.besuchen(self.d)
        self.assertEqual(self.fallen(self.d, START[0]+25, START[1]), START)

    def test_naechstes_von_zweien(self):
        self.gasthaus(); self.besuchen(self.d)
        o, x, z = self.o, *self.feld(80)
        p = dict(o.platz(self.platz), id=1, x=x, z=z, tuer=[x, z+2.88], winkel=0); p.pop("weg", None)
        self.w.land.orte[2] = Ort(2, "Hinterfeld", self.a.id, x, z+10, [self.a.id], [p], zeit=self.w.zeit, bauten=[dict(platz=1, bau="gasthaus", auto=False)],
                                  bewohner=[dict(name="Rike · Wirtin", form="w", bett=0, job=11, x=x, z=z+10)])
        self.w.land.land.haus(p, "gasthaus")
        self.d.gasthaeuser.append(2)
        self.assertLess(math.dist(self.fallen(self.d, x, z+12), p["tuer"]), 6.5)
        self.am_gasthaus(self.fallen(self.d, *self.feld(5)))

    def test_faellt_weg_wenn_es_nicht_geht(self):
        self.gasthaus(); self.besuchen(self.d)
        o = self.o
        wirtin, bauten = o.bewohner.pop(), list(o.bauten)
        self.assertEqual(self.fallen(self.d, *self.feld()), START)           # Niemand führt das Haus.
        o.bewohner.append(dict(wirtin, job=self.platz*10+2, name="Udo · Koch"))
        self.assertEqual(self.fallen(self.d, *self.feld()), START)
        o.bewohner[-1] = wirtin
        o.bauten = [b for b in bauten if b["bau"]!="gasthaus"]
        self.assertEqual(self.fallen(self.d, *self.feld()), START)           # Das Haus steht nicht mehr.
        o.bauten = bauten
        offen, o.offen = o.offen, lambda *a:False
        self.assertEqual(self.fallen(self.d, *self.feld()), START)           # Der Weg zur Tür ist verstellt.
        o.offen = offen
        self.am_gasthaus(self.fallen(self.d, *self.feld()))
        del self.w.land.orte[1]
        self.assertEqual(self.fallen(self.d, *self.feld()), START)           # Den Ort gibt es nicht mehr.

    def test_meldungen_passen_in_die_anzeige(self):
        from orte import VORNAMEN
        self.gasthaus()
        self.o.name = "W"*24
        self.o.bewohner[-1]["name"] = max((n for r in VORNAMEN.values() for n in r), key=len)+" · Wirtin"
        self.besuchen(self.d); self.fallen(self.d, *self.feld())
        for m in self.meldungen(self.d)[-2:]:
            self.assertIn("W"*24, m); self.assertLessEqual(len(m), 100)     # NetzMeldungsText in Spiel/Netzmenue.cs

    def test_voller_vorplatz(self):
        self.gasthaus()
        for h in self.leute: self.besuchen(h)
        orte = [self.fallen(h, *self.feld()) for h in self.leute]
        self.assertEqual(len(set(orte)), 5)
        for ort in orte: self.am_gasthaus(ort)
        self.w.land.land.umkreis = lambda *a:None
        self.assertEqual(self.fallen(self.d, *self.feld()), START)

    def test_neustart_und_alte_figur(self):
        self.gasthaus(); self.besuchen(self.d)
        self.w.sichern()
        s = self.w.welt_sichern()
        self.w.pause()
        self.w = Welt(":memory:", regeln, s)
        self.w.land.beitritt = lambda h:None
        d = self.erneut(self.tickets["Dorin"])
        self.o = self.w.land.orte[1]
        self.assertEqual(d.gasthaeuser, [1])
        self.am_gasthaus(self.fallen(d, *self.feld()))
        from kern import Held
        alt = d.daten(); alt.pop("gasthaeuser")
        self.assertEqual(Held(**alt).gasthaeuser, [])


if __name__=="__main__":
    unittest.main()
