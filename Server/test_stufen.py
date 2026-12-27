"""O60: gemeinsame Stufentabelle und Umrechnung alter Figuren."""
import json
import unittest
from pathlib import Path
import stufen
from kern import Held


class Stufen(unittest.TestCase):
    def test_schwellen(self):
        self.assertEqual(len(stufen.BEDARF), 19)
        self.assertEqual((stufen.stufe(0), stufen.stufe(599), stufen.stufe(600)), (1, 1, 2))
        for s in range(2, 21):
            self.assertEqual((stufen.stufe(stufen.SCHWELLE[s-1]-1), stufen.stufe(stufen.SCHWELLE[s-1])), (s-1, s))
        self.assertEqual((stufen.stufe(10**9), stufen.bedarf(20)), (20, 0))
        self.assertEqual((stufen.rest(650), stufen.bedarf(2)), (50, 1300))

    def test_alte_figur_behaelt_stufe_und_anteil(self):
        for xp in range(0, 2600, 7):          # alle Stände, die es mit 100 EP je Stufe geben konnte
            alt = min(20, 1+xp//100)
            h = Held(1, "Alt", "magie", "frau", stufe=alt, xp=xp)
            self.assertEqual((h.stufe, stufen.stufe(h.xp)), (alt, alt), xp)
            if 1 < alt < 20:
                self.assertAlmostEqual(stufen.rest(h.xp)/stufen.bedarf(alt), xp % 100/100, delta=.01)

    def test_nur_einmal(self):
        h = Held(1, "Alt", "magie", "frau", stufe=7, xp=640)
        self.assertGreater(h.xp, 640)
        neu = Held(**json.loads(json.dumps(h.daten())))
        self.assertEqual((neu.stufe, neu.xp), (7, h.xp))

    def test_neue_figur_unveraendert(self):
        for xp in (0, 32, 599, 600, 152799, 152800):
            self.assertEqual(Held(1, "Neu", "magie", "frau", stufe=stufen.stufe(xp), xp=xp).xp, xp)


class Verlies(unittest.TestCase):
    def test_schwerer_lohnt_mehr(self):
        """Der Lohn steigt stärker als die gemessene Kampfzeit (198, 251, 330 s)."""
        zeit = (198.4, 250.8, 329.6)
        for wert in (stufen.EP["Verlies"], stufen.EP["VerliesNochmal"]):
            je = [stufen.verlies(g, wert)/zeit[g] for g in range(3)]
            self.assertGreater(min(je[1:]), je[0])
        self.assertEqual([stufen.verlies(g, 1100) for g in range(3)], [1100, 1430, 1870])
        self.assertEqual([stufen.verlies(g, 12) for g in range(3)], [12, 15, 20])

    def test_stueck(self):
        self.assertEqual([stufen.verlies_stueck(g, 20, .6) for g in range(3)], [(3, 21), (4, 22), (4, 23)])
        self.assertEqual([stufen.verlies_stueck(g, 19, .9) for g in range(3)], [(3, 19)]*3)     # Vorsprung nur auf der Höchststufe

    def test_wie_im_spiel(self):
        t = (Path(__file__).resolve().parents[1]/"Spiel/Gegenstandsstufe.cs").read_text("utf-8-sig")
        for name, werte in (("VerliesHub", stufen.VERLIES_HUB), ("VerliesLegende", stufen.VERLIES_LEGENDE)):
            self.assertIn(name+"={"+",".join(map(str, werte))+"}", t)


if __name__ == "__main__":
    unittest.main()
