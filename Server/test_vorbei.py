"""O155: An anderen Figuren gleitet man entlang, durch versperrte Türen kommt man, geschoben wird niemand."""
import itertools
import math
import random
import unittest

import muehlenraum
from welt import Welt

R = .682
NR = itertools.count()


class Vorbeikommen(unittest.TestCase):
    durch = ()
    def setUp(self):
        self.w = Welt(":memory:", lambda w:None)
        self.addCleanup(self.w.pause)

    def neu(self, x=0., z=0.):
        h = self.w.neu(dict(typ="beitritt", version=1, name="Probe"+str(next(NR)), rolle="bogen", form="w"))[0]
        h.x, h.z = x, z
        return h

    def lauf(self, h, grad):
        a = math.radians(grad)
        self.w.tun(h, dict(typ="lauf", nr=h.nr+1, x=round(math.sin(a), 4), z=round(math.cos(a), 4)))

    def halt(self, h):
        self.w.tun(h, dict(typ="lauf", nr=h.nr+1, x=0, z=0))

    def takt(self, wer, n, dt=.1, fest=True):
        """wer: (Figur, Richtung in Grad). Prüft bei jedem Takt den Abstand."""
        spur = []
        for _ in range(n):
            for h, grad in wer:
                self.lauf(h, grad)
            self.w.tick(dt, self.w.heute+dt)
            spur.append({h.id:(h.x, h.z) for h in self.w.held.values()})
            if fest:
                durch = getattr(self.w, "vorbei", self).durch if fest=="ohne Schlupf" else ()
                q = list(self.w.held.values())
                for i, a in enumerate(q):
                    for b in q[:i]:
                        if (a.id, b.id) in durch or (b.id, a.id) in durch:
                            continue
                        self.assertGreaterEqual(math.dist((a.x, a.z), (b.x, b.z)), R-1e-8)
        return spur

    def halle(self, breit, tuer=None):
        """Gang der Breite `breit` für Figurenmitten, bei z=0 eine Tür mit eigener Breite."""
        def frei(x, z):
            return abs(x)<=breit/2 and (tuer is None or abs(z)>.4 or abs(x)<=tuer/2)
        def gehe(h, x, z):
            for q in ((x, z), (x, h.z), (h.x, z)):
                n = max(1, math.ceil(math.dist(q, (h.x, h.z))/.1))
                if q!=(h.x, h.z) and all(frei(h.x+(q[0]-h.x)*i/n, h.z+(q[1]-h.z)*i/n) for i in range(1, n+1)):
                    return q
            return h.x, h.z
        self.w.beschraenke = gehe

    def test_gleiten_in_jedem_winkel(self):
        a, b = self.neu(), self.neu()
        for grad in (5, 15, 30, 45, 60, 85, -5, -30, -60):
            a.x, a.z, b.x, b.z = 0., 0., 0., R
            self.takt([(a, grad)], 10)
            weit = a.x*math.sin(math.radians(grad))+a.z*math.cos(math.radians(grad))
            self.assertGreater(weit, 2.2, grad)
            self.assertEqual((b.x, b.z), (0., R), "Der Wartende wurde bewegt")

    def test_frontal_im_freien_tritt_zur_seite(self):
        a, b = self.neu(0, 0), self.neu(0, 3)
        self.takt([(a, 0)], 20)          # `takt` prüft: nie durch den anderen hindurch
        self.assertGreater(a.z, 6.)
        self.assertEqual((b.x, b.z), (0., 3.))

    def test_wartende_in_tuer_und_gang(self):
        faelle = {"Haustür":(4., .4, [(0., 0.)]), "vor der Tür":(4., .4, [(0., -.5)]), "enger Stollen":(1.2, None, [(0., 0.)]),
                  "zwei nebeneinander":(1.4, None, [(-.4, 0.), (.4, 0.)]), "zwei hintereinander":(.6, None, [(0., 0.), (0., .8)])}
        for name, (breit, tuer, orte) in faelle.items():
            with self.subTest(name):
                self.setUp()
                self.halle(breit, tuer)
                a = self.neu(.1, -2.5)
                steht = [self.neu(*q) for q in orte]
                for _ in range(40):     # Er steuert auf die Türmitte zu, danach geradeaus.
                    self.takt([(a, math.degrees(math.atan2(-a.x, .3-a.z)) if a.z<-.4 else 0)], 1, fest=False)
                self.assertGreater(a.z, 2.)
                self.assertEqual([(h.x, h.z) for h in steht], orte)
                self.assertFalse(self.w.vorbei.durch)          # danach ist er wieder fest
                self.takt([(a, 180)], 3)

    def test_zwei_gegeneinander_in_breitem_gang(self):
        self.halle(3.32)              # Gang der Mühle: vier Meter
        for versatz in (0., .1, -.3):
            a, b = self.neu(0, -2), self.neu(versatz, 2)
            self.takt([(a, 0), (b, 180)], 10)
            self.halt(b)
            self.takt([(a, 0)], 25)      # Einer bleibt stehen, der andere kommt vorbei
            self.assertGreater(a.z, b.z+1)
            self.w.weg(a); self.w.weg(b)

    def test_muehle_vollbesetzter_stollen(self):
        r = muehlenraum.raum(False, True)
        self.w.beschraenke = lambda h, x, z:r.gehe(h.x, h.z, x, z)
        steht = [self.neu(x, -36.) for x in (-1.5, -.5, .5, 1.5)]
        a = self.neu(0, -32)
        self.takt([(a, 180)], 30, fest=False)
        self.assertLess(a.z, -38.)
        self.assertEqual([h.x for h in steht], [-1.5, -.5, .5, 1.5])

    def test_stehenbleiben_mitten_im_wartenden(self):
        self.halle(.6)
        a, b = self.neu(0, -1), self.neu(0, 0)
        for _ in range(20):
            if a.z<-.3:
                self.takt([(a, 0)], 1, fest=False)
        self.assertGreater(a.z, -.5)
        self.halt(a)
        self.takt([], 12, fest=False)
        self.takt([(b, 0)], 10, fest=False)       # auch der Wartende kommt frei
        self.assertGreater(b.z, 3.)
        self.halt(b)
        a.z = b.z-1.
        self.takt([(a, 0)], 3)                    # und ist danach wieder fest

    def test_gedraenge_ohne_schieben(self):
        rng = random.Random(155)
        leute = [self.neu(.75*(i%4), .75*(i//4)) for i in range(16)]
        steht = leute[::3]
        orte = [(h.x, h.z) for h in steht]
        for _ in range(60):
            wer = [(h, rng.random()*360) for h in leute if h not in steht]
            alt = [(h.x, h.z) for h in leute]
            self.takt(wer, 3, fest="ohne Schlupf")
            self.assertEqual([(h.x, h.z) for h in steht], orte)
            for h, q in zip(leute, alt):
                self.assertLessEqual(math.dist(q, (h.x, h.z)), 1.35+1e-6)     # nie schneller als erlaubt

    def test_gespann_laesst_niemanden_durch(self):
        self.halle(3.)
        a, b = self.neu(0, -4), self.neu(0, 0)
        self.w.begleiten(b, "wagen", 7)
        self.takt([(a, 0)], 40, fest=False)
        self.assertLessEqual(a.z, -2.541+1e-6)


if __name__=="__main__":
    unittest.main()
