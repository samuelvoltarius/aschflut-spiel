"""Eigene Gestalt auf dem Server: Fassung, Grenzen, Namen, Speichern. Nur lokal, SQLite im Speicher."""
import json
import os
import unittest

import gestalt
from kern import Halt, Held
from test_weltzustand import regeln
from welt import Welt


class Grenzen(unittest.TestCase):
    def test_vorlage_und_altstand(self):
        for d in (None, {"version":0}, {"version":0, "name":"", "form":[]}):
            self.assertIsNone(gestalt.lies(d))
        alt = dict(id=1, name="Alt", rolle="bogen", form="w")
        self.assertIsNone(Held(**alt).gestalt)
        self.assertNotIn("gestalt", Held(**alt).figur())

    def test_volle_gestalt(self):
        g = gestalt.lies(dict(version=2, volk=1, bart=2, haut=3, form=[1.]*20+[-1.]*20, groesse=-1, stimme=2))
        self.assertEqual((g["volk"], len(g["form"]), g["groesse"]), (1, 40, -1.))
        self.assertEqual(gestalt.lies(json.loads(json.dumps(g))), g)

    def test_fassung_drei(self):
        g = dict(version=3, volk=2, zeichen=5, zeichenton=2, merkmal=3, ohr=4, stirn=2, metall=1, haltung=2)
        self.assertEqual(gestalt.lies(g), g)

    def test_ablehnung(self):
        for d in ([], dict(version=4), dict(version=True), dict(version=2, zeichen=1), dict(version=1, haltung=2), dict(version=3, zeichen=7), dict(version=3, merkmal=4), dict(version=2, volk=3), dict(version=2, volk=-1), dict(version=2, haut="1"),
                  dict(version=2, groesse=1.01), dict(version=2, form=[0]*41), dict(version=2, form=[1.2]),
                  dict(version=2, form=[float("nan")]), dict(version=2, tempo=2), dict(version=1, volk=2)):
            with self.assertRaises(ValueError, msg=str(d)):
                gestalt.lies(d)

    def test_grenzen_wie_im_spiel(self):
        cs = open(os.path.join(os.path.dirname(__file__), "..", "Spiel", "Figurform.cs"), encoding="utf-8-sig").read()
        self.assertIn(f"Anzahl={gestalt.REGLER}", cs)
        cs = open(os.path.join(os.path.dirname(__file__), "..", "Spiel", "Eigenfigur.cs"), encoding="utf-8-sig").read()
        self.assertIn(f"Version={gestalt.FASSUNG}", cs)
        for name, feld in (("HautNamen", "haut"), ("HaarNamen", "haar"), ("AugenNamen", "auge"), ("FrisurNamen", "frisur"),
                           ("BartNamen", "bart"), ("NarbenNamen", "narbe"), ("TrachtNamen", "tracht")):
            liste = cs.split(name+"={", 1)[1].split("}", 1)[0]
            self.assertEqual(liste.count('"')//2, gestalt.AUSWAHL[feld], name)
        cs2 = open(os.path.join(os.path.dirname(__file__), "..", "Spiel", "Merkmale.cs"), encoding="utf-8-sig").read()
        for name, feld, je in (("ZeichenNamen", "zeichen", 1), ("ZeichentonNamen", "zeichenton", 1), ("OhrNamen", "ohr", 1), ("StirnNamen", "stirn", 1),
                               ("MetallNamen", "metall", 1), ("HaltungNamen", "haltung", 1), ("MerkmalNamen", "merkmal", len(gestalt.VOELKER))):
            liste = cs2.split(name+"={", 1)[1].split("}", 1)[0]
            self.assertEqual(liste.count('"')//2, gestalt.AUSWAHL[feld]*je, name)
        for n in gestalt.RESERVIERT:
            self.assertIn(f'"{n}"', cs)


class Anmeldung(unittest.TestCase):
    def setUp(self):
        self.w = Welt(":memory:", regeln)

    def tearDown(self):
        self.w.pause()

    def neu(self, name, **mehr):
        return self.w.neu(dict(typ="beitritt", version=1, name=name, rolle="bogen", form="w", **mehr))

    def test_speichern_und_rueckkehr(self):
        g = dict(version=2, volk=2, form=[.25]*40, haar=4)
        h, k = self.neu("Mirane", gestalt=g)
        self.assertEqual(h.figur()["gestalt"], g)
        self.w.weg(h)
        zurueck, _ = self.w.neu(dict(typ="beitritt", version=1, ticket=k))
        self.assertEqual(zurueck.gestalt, g)

    def test_kein_vorteil(self):
        # Alle Regler an der Grenze: jedes andere Feld der Figur bleibt gleich.
        a, _ = self.neu("Klein", gestalt=dict(version=2, volk=1, form=[-1.]*40, groesse=-1))
        b, _ = self.neu("Gross", gestalt=dict(version=2, volk=2, form=[1.]*40, groesse=1))
        weg = {"id", "name", "gestalt", "zugang", "ort", "x"}  # x: Startplätze stehen nebeneinander
        self.assertEqual({k:v for k, v in vars(a).items() if k not in weg}, {k:v for k, v in vars(b).items() if k not in weg})
        for datei in ("kampf.py", "welt.py", "orte.py", "markt.py"):
            text = open(os.path.join(os.path.dirname(__file__), datei), encoding="utf-8").read()
            self.assertNotIn("gestalt", text, datei)

    def test_ablehnung_legt_nichts_an(self):
        for mehr in (dict(gestalt=dict(version=2, volk=9)), dict(gestalt=dict(version=2, tempo=5))):
            with self.assertRaises(Halt):
                self.neu("Frei", **mehr)
        for name in ("Lyra", "FALK", "system"):
            with self.assertRaises(Halt):
                self.neu(name)
        self.neu("Frei")
        with self.assertRaises(Halt):
            self.neu("FREI")


if __name__=="__main__":
    unittest.main()
