"""O97: Werte des Nachschmiedens gegen das Einzelspiel, dazu die Regeln."""
import re
import unittest
from pathlib import Path
import nachschmieden as n


class Nachschmieden(unittest.TestCase):
    def test_wie_im_spiel(self):
        t = (Path(__file__).resolve().parents[1]/"Spiel/Gegenstandsstufe.cs").read_text("utf-8-sig")
        for name, wert in dict(HoechstStufe=n.STUECK_HOECHST, StaubJeRang=n.STAUB_JE_RANG, StaubGrund=n.STAUB_GRUND, StaubTeiler=n.STAUB_TEILER,
                               StaubOben=n.STAUB_OBEN, StahlStufen=n.STAHL_STUFEN, KernStufen=n.KERN_STUFEN, Rueckstand=n.RUECKSTAND,
                               StaubJeEisen=n.STAUB_JE_EISEN, StahlLohn=n.STAHL_LOHN, KernLohn=n.KERN_LOHN, KernStahl=n.KERN_STAHL,
                               VerliesStahl=n.VERLIES_STAHL, BossStahl=n.BOSS_STAHL).items():
            m = re.search(r"\b"+name+r"\s*=\s*(\{[^}]*\}|\d+)", t)
            self.assertIsNotNone(m, name)
            ist = tuple(map(int, m[1][1:-1].split(","))) if m[1][0] == "{" else int(m[1])
            self.assertEqual(ist, wert, name)

    def test_kosten(self):
        self.assertIsNone(n.kosten(8, 8))                               # nie über die eigene Stufe
        self.assertEqual(n.kosten(7, 8), (3, 0, 0))
        self.assertEqual(n.kosten(7, 12, rueckstand=True), (1, 0, 0))
        self.assertEqual(n.kosten(19, 20), (6, 0, 0))
        self.assertEqual([n.kosten(s, 20) for s in range(20, 27)],
                         [(30, 2, 0), (30, 2, 0), (30, 3, 0), (30, 3, 0), (30, 4, 0), (30, 4, 1), None])
        self.assertEqual(n.kosten(22, 20, 24), (30, 0, 0))              # schon einmal geschafft
        self.assertEqual(n.kosten(24, 20, 24), (30, 4, 0))

    def test_staub_haelt_schritt(self):
        """In jedem Grad reicht der Staub der Mühle, bis der Flutstahl für alle sechs Plätze beisammen ist."""
        k = [n.kosten(s, 20) for s in range(20, 26)]
        staub, stahl = 6*sum(x[0] for x in k), 6*sum(x[1]+n.KERN_STAHL*x[2] for x in k)
        self.assertEqual((staub, stahl), (1080, 120))
        for grad in range(3):
            self.assertGreaterEqual(stahl/n.VERLIES_STAHL[grad]*n.VERLIES_STAUB[grad], staub)

    def test_zerlegen_und_rueckstand(self):
        self.assertEqual([n.zerlegen(g) for g in range(6)], [0, 0, 1, 2, 3, 4])
        self.assertEqual([n.zerlegen(g, True) for g in range(6)], [1, 1, 2, 4, 6, 8])
        self.assertTrue(n.im_rueckstand(14, [6, 5, 6, 0, 4, 0]))
        self.assertFalse(n.im_rueckstand(20, [26]*3+[15]*3))


if __name__ == "__main__":
    unittest.main()
