"""Gegner der offenen Welt laufen, verfolgen und kehren heim. Verlangsamung greift dabei messbar (O110)."""
import json
import math
import pathlib
import tempfile
import unittest

import kampf
from kampf import BREMSE, GEDULD, LEINE, LEITLEINE, LEITTIERE, SCHLAGWEITE, STECKT
from kern import GEGNER_AB, START
from test_besitz import alles
from test_wege import Wegegrund
from welt import Welt

GLUT = GEGNER_AB+100
SPIEL = pathlib.Path(__file__).resolve().parent.parent/"Spiel"


class Verfolgung(Wegegrund):
    def setUp(self):
        super().setUp()
        self.k = self.w.kampf
        self.heim = self.k.platz[self.z.id]

    def reizen(self, h, d, v=None):
        v = v or self.z
        h.x, h.z, h.hp = v.x+d, v.z, 100
        v.beitraege[str(h.id)] = 5
        return v

    def fern(self, v=None):
        v = v or self.z
        return math.dist((v.x, v.z), self.k.platz[v.id])

    def halte(self, h, x, z, s):
        """Die Figur bleibt an dieser Stelle und verliert kein Leben."""
        for _ in range(round(s*10)):
            h.x, h.z, h.hp = x, z, 100
            self.takt()

    def sperren(self, zu):
        """Ein Hindernis: `zu(x, z)` ist nicht begehbar."""
        land = self.k.land.land
        fuss = land.fuss
        land.fuss = lambda x, z, breit=False:not zu(x, z) and fuss(x, z, breit)
        self.addCleanup(setattr, land, "fuss", fuss)

    def test_zahlen_wie_im_spiel(self):
        s = (SPIEL/"Begegnungen.cs").read_text(encoding="utf-8-sig")
        self.assertIn(f"boss?{LEITLEINE}f:{LEINE}f", s)
        self.assertIn(f"m.verlangsamt>0?{BREMSE:g}f".replace("0.", ".", 1), s)
        self.assertRegex(s, rf"m\.alarm={GEDULD}f")
        self.assertRegex(s, r"zurueck\?1\.48f")
        self.assertRegex(s, r"m\.max\*dt\*\(.*:\.164f\)")
        self.assertEqual((kampf.HEIMWEG, kampf.HEILUNG), (1.48, .164))
        tafel = json.loads((SPIEL.parent/"StreamingAssets/Spielraum/Weg2.json").read_text(encoding="utf-8-sig"))
        tempo = {m["name"]:m["speed"] for m in tafel["monsters"]}
        self.assertEqual([tempo[a.name] for a in LEITTIERE.values()], [a.tempo for a in LEITTIERE.values()])
        self.assertEqual(kampf.GEWOEHNLICH.tempo, tempo["Gratwächter"])

    def test_ohne_kampf_steht_er(self):
        self.a.x, self.a.z = self.z.x+3, self.z.z
        self.takt(3)
        self.assertEqual(((self.z.x, self.z.z), self.z.aktion, self.k.weg), (self.heim, 0, {}))

    def test_laeuft_hin_und_schlaegt_erst_dann(self):
        self.reizen(self.b, 10)
        self.takt(.5)
        self.assertEqual((self.z.aktion, self.k.schlagziel), (1, {}))
        self.assertAlmostEqual(self.fern(), .5*4.77, delta=.5)
        self.halte(self.b, self.b.x, self.b.z, 2)
        self.assertLessEqual(math.dist((self.z.x, self.z.z), (self.b.x, self.b.z)), SCHLAGWEITE)
        self.assertTrue(self.post(self.b, "warnung"))

    def test_verlangsamung_greift(self):
        weg = []
        for langsam in (False, True):
            self.z.x, self.z.z = self.heim
            self.reizen(self.b, 11)
            self.g.zeichen(self.z).langsam_bis = self.w.heute+5 if langsam else 0.
            self.takt(1)
            weg.append(self.fern())
        self.assertAlmostEqual(weg[1]/weg[0], BREMSE, delta=.02)

    def test_verlangsamung_bremst_auch_leittiere(self):
        v = self.k.menge[GLUT]
        self.k.zug[v.id] = -1
        self.reizen(self.b, 12.5, v)
        self.g.zeichen(v).langsam_bis = self.w.heute+9
        self.takt(1)
        self.assertAlmostEqual(self.fern(v), 4.77*BREMSE, delta=.25)

    def test_kuenste_verlangsamen_leittiere_wirklich(self):
        """Die ganze Strecke: ausgelöst über den Befehl, danach läuft das Leittier nur noch mit 44 %."""
        v, wer = self.k.menge[GLUT], {}
        for name, rolle, form in (("Finja", "flutrufer", "w"), ("Gorm", "glockenhueter", "m"), ("Sante", "spielmann", "m"), ("Wenzel", "schattenklinge", "m")):
            wer[rolle] = self.w.neu(dict(typ="beitritt", version=1, name=name, rolle=rolle, form=form))[0], 2.6, "kunst", {}
        wer["bannpfeil"] = self.b, 6., "rollenkunst", dict(platz=1)
        wer["schwerthieb"] = self.c, 2.6, "schlag", {}                 # Gegenprobe: verlangsamt nicht.
        for was, (h, d, typ, f) in wer.items():
            with self.subTest(was):
                v.x, v.z = self.k.platz[v.id]
                v.hp, v.beitraege = 5000, {}
                for q in (self.k.weg, self.k.stau, self.k.schlagziel, self.k.flaechen, self.g.bann): q.pop(v.id, None)
                self.k.hiebe[v.id] = self.w.heute+99                   # Nur das Laufen zählt hier.
                self.k.zug[v.id] = -1
                h.x, h.z, h.hp = v.x+d, v.z, 100
                self.fuss(h)
                self.tu(h, typ, ziel=v.id, **f)
                self.takt(.7)                                  # Der längste Ansatz dauert .56 s.
                self.assertNotIn(v.id, self.k.fessel)                  # Festhalten lässt sich ein Leittier nicht.
                self.reizen(h, 12, v)
                x, z = v.x, v.z
                self.takt(.5)
                self.assertAlmostEqual(math.dist((x, z), (v.x, v.z)), .5*4.77*(1 if was=="schwerthieb" else BREMSE), delta=.15)

    def test_leine(self):
        x, z = self.heim
        self.reizen(self.b, 9)
        weit = 0
        for n in range(60):
            self.b.x, self.b.z, self.b.hp = x+min(LEINE+4, 9+n*.45), z, 100
            self.z.hp = 60
            self.takt()
            weit = max(weit, self.fern())
        self.assertTrue(3<weit<=LEINE)
        self.assertLess(self.fern(), weit)
        self.takt(12)
        self.assertLess(self.fern(), .2)
        self.assertEqual((self.z.hp, self.z.beitraege, self.z.id in self.k.weg, self.z.aktion), (self.z.maxhp, {}, False, 0))

    def test_unverletzt_erst_nach_der_heilung_vergessen(self):
        self.reizen(self.b, 2)
        self.z.hp = 30
        self.b.x += 40
        self.takt(1)
        self.assertTrue(self.z.beitraege and 30<self.z.hp<self.z.maxhp)

    def test_ein_anderer_in_reichweite_haelt_ihn(self):
        self.reizen(self.b, 2)
        self.reizen(self.a, 5)
        self.b.x += 40
        self.halte(self.a, self.a.x, self.a.z, 3)
        self.assertGreater(self.fern(), 2)
        self.assertTrue(self.z.beitraege)

    def test_betritt_kein_schutzgebiet(self):
        self.k.platz[self.z.id] = self.z.x, self.z.z = START[0]+26, START[1]
        self.reizen(self.b, 2)
        self.b.x = START[0]+24.5
        self.b.z += 3
        self.halte(self.b, START[0]+24.2, START[1]+6, 3)
        self.assertFalse(self.k.geschuetzt(self.z))
        self.b.x, self.b.z = START
        self.takt(8)
        self.assertLess(self.fern(), .2)

    def test_gibt_ohne_sicht_nach_einer_weile_auf(self):
        x, z = self.heim
        self.sperren(lambda a, b:x+3<=a<=x+3.6)
        self.reizen(self.b, 7)
        self.takt(GEDULD-1)
        self.assertFalse(self.k.weg[self.z.id][1])
        self.takt(8)
        self.assertLess(self.fern(), .2)
        self.assertFalse(self.z.beitraege)

    def test_unerreichbar_ist_nicht_unverwundbar(self):
        """Kommt er nicht vom Fleck, etwa an einer Schutzgrenze, schlägt er nach kurzer Zeit wieder aus der Ferne zu."""
        self.k.schreiten = lambda *a:False
        self.reizen(self.b, 9)
        self.takt(1)
        self.assertFalse(self.k.schlagziel)
        self.halte(self.b, self.b.x, self.b.z, STECKT+.6)
        self.assertTrue(self.post(self.b, "warnung"))

    def test_leittier_wechselt_zur_flaeche_wenn_es_nicht_herankommt(self):
        v = self.k.menge[GLUT]
        self.reizen(self.b, 12, v)
        for _ in range(60):
            self.b.x, self.b.hp = v.x+9, 100
            self.g.zeichen(v).langsam_bis = self.w.heute+9
            self.takt()
            if v.id in self.k.flaechen:break
        self.assertIn(v.id, self.k.flaechen)

    def test_weglocken_schafft_kein_bauland(self):
        v = self.k.menge[GLUT]
        ort = type("Ort", (), dict(x=v.x+40, z=v.z))
        vor = self.k.gefahram(ort), self.k.ortsgrenze(ort)
        v.x -= 15
        self.assertEqual((self.k.gefahram(ort), self.k.ortsgrenze(ort)), vor)

    def test_wiederkehr_am_startplatz(self):
        self.reizen(self.b, 2)
        self.z.x += 8
        self.b.x = self.z.x+1
        self.k.treffen(self.b, self.z, 999)
        self.b.x += 60
        self.w.zeit += 181_000_000
        self.takt()
        self.assertEqual(((self.z.x, self.z.z), self.z.hp), (self.heim, self.z.maxhp))

    def test_sog_zieht_nur_gewoehnliche(self):
        self.b.x, self.b.z = self.z.x+8, self.z.z
        self.k.ziehen(self.z, self.b)
        self.assertAlmostEqual(self.fern(), 1.)
        v = self.k.menge[GLUT]
        self.b.x, self.b.z = v.x+8, v.z
        self.k.ziehen(v, self.b)
        self.assertEqual(self.fern(v), 0)

    def test_neustart_beginnt_am_platz(self):
        with tempfile.TemporaryDirectory() as o:
            w = Welt(o+"/w.db", alles)
            v = w.kampf.menge[GEGNER_AB]
            v.x += 7
            w.pause()
            w = Welt(o+"/w.db", alles)
            v = w.kampf.menge[GEGNER_AB]
            self.assertEqual((v.x, v.z), self.heim)
            w.pause()


if __name__=="__main__":
    unittest.main()
