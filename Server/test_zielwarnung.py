"""Zielwarnung: wer bald oder gerade zum Ziel eines Gegners wird, erfährt es, sonst niemand.

Aufruf im Ordner Server: python -B -m unittest test_zielwarnung
"""
import unittest

from test_muehle import Muehlengrund
from test_wege import Wegegrund
from wege import NAEHER


class Warnung(Wegegrund):
    """Bela und Amelie machen Schaden, Cora ist Tank. Die Bedrohung wird gesetzt, gewählt wird wie im Kampf."""
    def setUp(self):
        super().setUp()
        self.a.weg, self.b.weg, self.c.weg, self.d.weg = 3, 1, 1, 2     # Glut, Schaden, Bollwerk, Schaden
        self.hin(self.a, self.b, self.c, self.d)
        for h in (self.a, self.b, self.c):
            self.z.beitraege[str(h.id)] = 1
        self.z.gegen = 1
        self.hass(c=1000)                                # Zuerst hat ihn der Tank.
        self.assertEqual(self.g.bann[self.z.id].opfer, self.c.id)
        self.w.meldungen.clear()

    def hass(self, a=0., b=0., c=0.):
        self.g.zeichen(self.z).hass.update({self.a.id:a, self.b.id:b, self.c.id:c})
        # Er schlägt und stirbt nicht, wählt aber.
        self.w.kampf.hiebe[self.z.id] = self.w.heute+99
        self.w.kampf.schlagziel.pop(self.z.id, None)
        self.takt(.1)
        for h in self.h.values(): h.hp = 100

    def neu(self, h):
        """Stufen seit dem letzten Blick, die frühe als „f“."""
        r = ["f" if d.get("frueh") else d["stufe"] for d in self.post(h, "zielwarnung") if d["quelle"]==self.z.id]
        self.w.meldungen[:] = [m for m in self.w.meldungen if not (m[0]==h.id and m[1]["typ"]=="zielwarnung")]
        return r

    def test_grenzen(self):
        for a, folge in ((790, []), (810, ["f"]), (940, []), (760, []), (960, [1]), (1090, []), (910, []), (890, ["f"]),
                         (940, []), (740, [0]), (790, []), (960, [1]), (700, [0])):
            self.hass(a=a, c=1000)
            self.assertEqual(self.neu(self.a), folge, a)

    def test_nachricht(self):
        """Die frühe Stufe trägt „frueh“, die anderen nicht: So liest es Menues/Zielwarnung.cs."""
        for a in (810, 960, 1200):
            self.hass(a=a, c=1000)
        self.hass(a=100, c=1000)
        self.assertEqual([(d["stufe"], d.get("frueh")) for d in self.post(self.a, "zielwarnung")], [(1, True), (1, None), (2, None), (0, None)])

    def test_wechsel_und_zurueck(self):
        self.hass(a=1050, c=1000)
        self.hass(a=1200, c=1000)
        self.assertEqual(self.g.bann[self.z.id].opfer, self.a.id)
        self.assertEqual(self.neu(self.a), [1, 2])
        self.hass(a=1300, c=1000)
        self.assertEqual(self.neu(self.a), [])           # Ziel bleibt sie, gesagt ist es schon.
        self.hass(a=1300, c=1600)
        self.assertEqual(self.g.bann[self.z.id].opfer, self.c.id)
        self.assertEqual(self.neu(self.a), ["f"])         # 1300 von 1600: Er schaut noch hin.
        self.assertEqual(self.neu(self.c), [])           # Tanks bekommen nichts, auch nicht vor dem Wechsel.

    def test_nur_die_hoechste_wird_gewarnt(self):
        self.hass(a=1000, b=990, c=1000)
        self.assertEqual((self.neu(self.a), self.neu(self.b), self.neu(self.c), self.neu(self.d)), ([1], [], [], []))
        self.hass(a=1000, b=1010, c=1000)
        self.assertEqual((self.neu(self.a), self.neu(self.b)), ([0], [1]))

    def test_erstes_ziel_ist_keine_warnung(self):
        self.g.bann.pop(self.z.id)
        self.hass(a=1000)
        self.assertEqual(self.g.bann[self.z.id].opfer, self.a.id)
        self.assertEqual(self.neu(self.a), [])

    def test_herausforderung(self):
        self.hass(a=1200, c=1000)
        self.hass(a=900, c=1000); self.hass(a=1200, c=1000)
        self.neu(self.a)
        self.g.herausfordern(self.c, self.z)             # vier Sekunden
        self.takt(.2)
        self.assertEqual(self.neu(self.a), ["f"])         # Knapp, aber solange der Ruf hält nicht „gleich“.
        self.takt(1.5)
        self.assertEqual(self.neu(self.a), [])
        self.w.kampf.hiebe[self.z.id] = self.w.heute+99
        self.takt(2.6)                                   # Mit dem Vorsprung aus dem Ruf (O172) ist es auch am Ende nicht „gleich“ so weit.
        self.assertEqual(self.g.bann[self.z.id].opfer, self.c.id)
        self.assertEqual(self.neu(self.a), [])
        tank = self.g.zeichen(self.z).hass[self.c.id]
        self.hass(a=tank*NAEHER*.9, c=tank)              # Wer danach aufholt, wird wieder gewarnt.
        self.assertEqual(self.neu(self.a), [1])

    def test_ohne_weg_bleibt_es_still(self):
        self.a.weg = self.b.weg = self.c.weg = 0
        for a, c in ((1000, 1000), (1500, 1000), (0, 5000)):
            self.hass(a=a, c=c)
        self.assertEqual((self.neu(self.a), self.neu(self.c)), ([], []))

    def test_vorbei_wenn_der_gegner_faellt_oder_die_figur(self):
        self.hass(a=1050, c=1000)
        self.assertEqual(self.neu(self.a), [1])
        self.g.bann.pop(self.z.id)
        self.takt(.1)
        self.assertEqual((self.neu(self.a), self.g.warnung.offen), ([0], {}))
        self.hass(c=1000)
        self.hass(a=1050, c=1000)
        self.a.hp = 0
        self.takt(.1)
        self.assertEqual(self.neu(self.a), [1, 0])

    def test_abmelden_raeumt_auf(self):
        self.hass(a=1050, c=1000)
        self.assertTrue(self.g.warnung.offen)
        self.w.weg(self.a)
        self.assertEqual(self.g.warnung.offen, {})
        self.takt(.2)

    def test_zielwahl_bleibt_gleich(self):
        """Dieselben Bedrohungen mit und ohne Warnung ergeben dieselben Ziele."""
        folge = [(a*7919%1500, a*104729%1500, a*1299709%1500) for a in range(1, 60)]
        def lauf():
            self.g.bann.pop(self.z.id, None)
            r = []
            for a, b, c in folge:
                self.hass(a, b, c)
                r.append(self.g.bann[self.z.id].opfer)
            return r
        mit = lauf()
        self.g.warnung.pruefen = lambda *a:None
        self.assertEqual(mit, lauf())
        self.assertGreater(len(set(mit)), 2)


class InDerMuehle(Muehlengrund):
    def test_wer_den_tank_ueberholt_wird_gewarnt(self):
        l = self.hinein(*self.h)
        v = next(iter(l.menge.values()))
        for i, h in enumerate(self.h):
            h.x, h.z = v.x+2, v.z+i*.8
        l.wecken(v)
        def hass(tank, glut):
            self.w.wege.zeichen(v).hass.update({self.tank.id:tank, self.glut.id:glut})
            self.takt(.1)
            for h in self.h: h.hp = 100
        hass(5000, 0); hass(5000, 5000); hass(5000, 6000)
        self.assertEqual(self.w.wege.bann[v.id].opfer, self.glut.id)
        self.assertEqual([d["stufe"] for d in self.post(self.glut, "zielwarnung") if d["quelle"]==v.id], [1, 2])
        self.assertEqual([h.name for h in self.h if self.post(h, "zielwarnung")], ["Gerda"])
        self.glut.hp = 0
        self.takt(.2)
        self.assertEqual(self.post(self.glut, "zielwarnung")[-1]["stufe"], 0)


if __name__=="__main__":
    unittest.main()
