"""Versunkene Mühle: Raumplan wie im Spiel, Eintritt, Trennung der Räume, Technik, Fallen und Aufstehen, Beute, Gleichgewicht.

Aufruf im Ordner Server: python -B -m unittest test_muehle
"""
import math
import pathlib
import random
import re
import tempfile
import unittest
import unittest.mock

import klassen
import muehlenraum as plan
from besitz import Buchung
from kern import Halt
from klassen import FERN, HEILER, TANK
from beute import NOCHMAL_EP, VERLIES_EP
from stufen import SCHWELLE
from muehle import AB, ABSTAND, BREMSE, KEIL, PLAETZE, RAND, TOR, Muehle
from test_besitz import alles
from test_freunde import NAMEN, verbunden
from welt import Welt

SPIEL = pathlib.Path(__file__).resolve().parent.parent/"Spiel"


class Plan(unittest.TestCase):
    def test_wie_im_spiel(self):
        s = (SPIEL/"Muehlenwelt.cs").read_text(encoding="utf-8")
        for k, n, hp, dmg, speed, r in re.findall(r'M\((\d+),"([^"]+)",(\d+),(\d+),([\d.]+)f,([\d.]*)f', s):
            if int(k) in plan.WESEN:
                self.assertEqual(plan.WESEN[int(k)], (n, int(hp), int(dmg), float(speed), float(r)))
        z = s[s.index("g.spawn="):]
        starts = re.findall(r"A\((\d+),(-?[\d.]+)f?,(-?[\d.]+)f?,(\d+)(,true)?\)", z[:z.index("};")])
        self.assertEqual([(int(a), float(b), float(c), int(d), bool(e)) for a, b, c, d, e in starts], [tuple(q) for q in plan.BESETZUNG])
        for name, ort in (("Wehrrad", plan.WEHRRAD), ("Stauhebel", plan.STAUHEBEL), ("Keilkiste", plan.KEILKISTE)):
            m = re.search(name+r"=new Vector2\((-?[\d.]+)f?,(-?[\d.]+)f?\)", s)
            self.assertEqual((float(m[1]), float(m[2])), ort, name)

    def test_raeume_wie_im_spiel(self):
        s = (SPIEL/"Netzraum.cs").read_text(encoding="utf-8")
        m = re.search(r"Rand=(-?\d+),Ab=(-?\d+),Abstand=(\d+),Grenze=(-?\d+)", s)
        rand, ab, abstand, grenze = map(int, m.groups())
        self.assertEqual((rand, ab, abstand), (RAND, RAND+ABSTAND, ABSTAND))
        # Jeder Punkt des Raumplans liegt für das Spiel jenseits der Grenze, die gemeinsame Welt nie.
        self.assertLess(RAND+plan.AUSGANG[1], grenze)
        self.assertLess(grenze, RAND+300)

    def test_wege(self):
        zu, auf, flut = plan.raum(False, False), plan.raum(False, True), plan.raum(True, True)
        ein = plan.EINGANG
        self.assertIsNone(zu.naechster(*ein, 0, -50))     # Das Wehrtor ist zu.
        for r in (auf, flut):
            x, z = ein
            for _ in range(200):
                if math.dist((x, z), (0, -50))<.1: break
                q = r.naechster(x, z, 0, -50)
                self.assertTrue(r.weg(x, z, *q))
                x, z = q
            self.assertLess(math.dist((x, z), (0, -50)), .1)
        self.assertTrue(auf.frei(0, 17) and not flut.frei(0, 17))
        for r in (zu, auf, flut):
            for art, x, z, zone, elite in plan.BESETZUNG:
                self.assertTrue(r.frei(x, z) or zone==5 and r is zu, (x, z))


class Muehlengrund(unittest.TestCase):
    def setUp(self):
        Welt.jetzt = 1_000_000
        self.w = Welt(":memory:", alles)
        self.m = self.w.muehle
        self.m.zufall = random.Random(5)
        self.tag = 100       # kein Hochwasser
        self.m.tag = lambda:self.tag
        self.h = [self.neu(n, r, weg) for n, r, weg in (("Cora", "krieger", 1), ("Amelie", "magie", 1), ("Bela", "bogen", 1),
                                                       ("Gerda", "magie", 3), ("Dario", "krieger", 2))]
        self.tank, self.heiler, self.bogen, self.glut, self.stoss = self.h

    def tearDown(self):
        self.w.pause()

    def neu(self, name, rolle, weg=0):
        h, h_ticket = self.w.neu(dict(typ="beitritt", version=1, name=name, rolle=rolle, form="w"))
        h.weg = weg
        self.tickets = {**getattr(self, "tickets", {}), name:h_ticket}
        return h

    def tu(self, h, typ, **f):
        return self.w.tun(h, dict(typ=typ, nr=h.nr+1, **f))

    def nein(self, grund, h, typ, **f):
        vor = h.x, h.z, h.gold, dict(h.beutel)
        with self.assertRaisesRegex(Halt, grund):
            self.tu(h, typ, **f)
        self.assertEqual(vor, (h.x, h.z, h.gold, dict(h.beutel)))

    def takt(self, s=.1):
        for _ in range(round(s*10)):
            self.w.tick(.1, self.w.heute+.1)

    def trupp(self, *wer):
        for h in wer:
            self.w.gruppen.partner[h.id] = tuple(q.id for q in wer)
            self.w.gruppen.regel[h.id] = "persoenlich"

    def ans_tor(self, *wer):
        for i, h in enumerate(wer):
            h.x, h.z = TOR[0]+i, TOR[1]

    def hinein(self, *wer, grad=0):
        if len(wer)>1:
            self.trupp(*wer)
        self.ans_tor(*wer)
        for h in wer:
            self.tu(h, "muehleBetreten", grad=grad)
        return self.m.lauf(wer[0])

    def an(self, l, h, x, z):
        h.x, h.z = l.ox+x, l.oz+z

    def post(self, h, typ):
        return [d for i, d in self.w.meldungen if i==h.id and d["typ"]==typ]

    def siegen(self, l, *wer):
        """Der Wächter fällt; alle haben beigetragen."""
        l.offen = True
        v = next(v for v in l.menge.values() if v.stark==2)
        for h in wer:
            l.zaehle(h.id, 50)
        v.hp = 1
        l.treffen(wer[0], v, 5)


class Eintritt(Muehlengrund):
    def test_ein_raum_je_gruppe(self):
        a = self.hinein(self.tank, self.heiler)
        b = self.hinein(self.bogen, self.glut)
        c = self.hinein(self.stoss)
        self.assertEqual(len({a.platz, b.platz, c.platz}), 3)
        self.assertEqual((a.drin, b.drin), ([self.tank.id, self.heiler.id], [self.bogen.id, self.glut.id]))
        self.assertGreater(math.dist((self.tank.x, self.tank.z), (self.bogen.x, self.bogen.z)), 100)  # außer Sicht und Hörweite
        self.assertEqual(len({v for l in (a, b, c) for v in l.menge}), 21)
        v = next(iter(b.menge))
        self.nein("Keine gegenseitige|Kein Gegner", self.tank, "schlag", ziel=v)
        self.nein("Kein Gegner", self.tank, "rollenkunst", platz=0, ziel=v)
        self.assertGreaterEqual(min(a.menge), AB)

    def test_nur_am_tor_und_ausserhalb_des_kampfes(self):
        self.nein("Stauwerk", self.tank, "muehleBetreten", grad=0)
        self.ans_tor(self.tank)
        for falsch in (3, -1, "0", None, True, 1.5):
            with self.assertRaises(Halt):
                self.tu(self.tank, "muehleBetreten", grad=falsch)
        with self.assertRaises(Halt):
            self.tu(self.tank, "muehleBetreten", grad=0, neu=1)
        self.tank.bereit = self.w.heute+5
        self.nein("nach dem Kampf", self.tank, "muehleBetreten", grad=0)
        self.tank.bereit = 0
        self.tu(self.tank, "muehleBetreten", grad=0)
        self.nein("schon in der Mühle", self.tank, "muehleBetreten", grad=0)
        self.nein("nur draußen|kein Duell", self.tank, "duell", ziel=self.heiler.id)
        self.nein("nur draußen", self.tank, "gruenden", name="Mühlheim")

    def test_grad_und_neubeginn(self):
        l = self.hinein(self.tank, self.heiler, grad=1)
        self.ans_tor(self.bogen)
        self.trupp(self.tank, self.heiler, self.bogen)
        self.nein("schon in der Mühle, Grad Heroisch", self.bogen, "muehleBetreten", grad=0)
        self.nein("wenn alle draußen", self.bogen, "muehleBetreten", grad=1, neu=True)
        next(iter(l.menge.values())).wach = True
        self.nein("Drinnen wird gekämpft", self.bogen, "muehleBetreten", grad=1)
        for v in l.menge.values(): v.wach = False
        self.tu(self.bogen, "muehleBetreten", grad=1)
        l.offen = True
        for h in (self.tank, self.heiler, self.bogen):
            self.tu(h, "muehleVerlassen")
            self.assertLess(math.dist((h.x, h.z), TOR), 14)
        self.tu(self.tank, "muehleBetreten", grad=1)
        self.assertIs(self.m.lauf(self.tank), l)       # Fortsetzen
        self.tu(self.tank, "muehleVerlassen")
        self.tu(self.tank, "muehleBetreten", grad=1, neu=True)
        self.assertFalse(self.m.lauf(self.tank).offen)
        self.assertEqual(len(self.w.wege.felder), 2)

    def test_leerer_raum_vergeht(self):
        self.hinein(self.tank)
        self.tu(self.tank, "muehleVerlassen")
        self.m.laeufe[0].leer = 299.95
        self.takt(.2)
        self.assertEqual((self.m.laeufe, len(self.w.wege.felder)), ({}, 1))

    def test_wer_die_gruppe_verlaesst_steht_draussen(self):
        l = self.hinein(self.tank, self.heiler)
        self.tu(self.heiler, "gruppeVerlassen")
        self.takt(.7)
        self.assertEqual(l.drin, [self.tank.id])
        self.assertLess(math.dist((self.heiler.x, self.heiler.z), TOR), 14)

    def test_niemand_kommt_zu_fuss_oder_durch_die_wand(self):
        l = self.hinein(self.tank)
        w = self.w.beschraenke
        self.an(l, self.tank, 5.5, 27.5)
        self.assertLess(w(self.tank, l.ox+7, l.oz+27.5)[0], l.ox+6)
        f = self.bogen
        f.x, f.z = 0., -9760.
        self.assertEqual(w(f, 0., -9760.4), (0., -9760.))
        f.x, f.z = l.ox, l.oz+27        # von der Spielleitung danebengestellt
        self.takt(.6)
        self.assertLess(math.dist((f.x, f.z), TOR), 14)

    def test_abmelden_und_absturz(self):
        l = self.hinein(self.tank, self.heiler)
        self.w.weg(self.tank)
        self.assertEqual(l.drin, [self.heiler.id])
        k = self.w.buch._konto(self.tank.id)
        self.assertLess(math.dist((k.x, k.z), TOR), 14)
        with self.w.buch.db:                           # Der Prozess endet, während die Figur drinnen steht.
            k.x, k.z = l.ox, l.oz+27
            k.hp = 0
            self.w.buch.sichern([k])
        h = self.w.neu(dict(typ="beitritt", version=1, ticket=self.tickets["Cora"]))[0]
        self.assertLess(math.dist((h.x, h.z), TOR), 14)
        self.assertEqual(h.hp, 70)

    def wiederkommen(self, h):
        self.w.weg(h)
        return self.w.neu(dict(typ="beitritt", version=1, ticket=self.tickets[h.name]))[0]

    def test_nach_der_trennung_wieder_hinein(self):
        """Zu zweit und zu dritt: Lauf auf der Tafel, zurück in Raum und Gruppe, ohne Einladung."""
        for wer in ((self.tank, self.heiler), (self.stoss, self.glut, self.bogen)):
            l = self.hinein(*wer)
            weg = self.wiederkommen(wer[0])        # Bei zweien löst sich die Gruppe auf, sonst geht die Leitung verloren.
            self.assertNotIn(weg.id, self.w.gruppen.partner)
            self.tu(weg, "muehleTafel")
            self.assertEqual(self.post(weg, "muehleTafel")[-1]["lauf"]["drin"], len(wer)-1)
            v = next(iter(l.menge.values()))
            v.wach = True
            self.nein("Drinnen wird gekämpft", weg, "muehleBetreten", grad=0)
            self.assertNotIn(weg.id, self.w.gruppen.partner)
            v.wach = False
            self.tu(weg, "muehleBetreten", grad=0)
            self.assertIs(self.m.lauf(weg), l)
            self.assertEqual({len(self.w.gruppen.partner[i]) for i in l.drin}, {len(wer)})
            self.takt(1)
            self.assertEqual(len(l.drin), len(wer))
            self.assertEqual(l.fort, {})

    def test_nach_der_trennung_alle_draussen(self):
        l = self.hinein(self.tank, self.heiler)
        a, b = self.wiederkommen(self.tank), self.wiederkommen(self.heiler)
        for h in (a, b): self.tu(h, "muehleBetreten", grad=0)
        self.assertEqual(l.drin, [a.id, b.id])
        self.assertIn(b.id, self.w.gruppen.partner[a.id])

    def test_nach_der_trennung_kein_fremder_raum(self):
        l = self.hinein(self.tank, self.heiler)
        a = self.wiederkommen(self.tank)
        self.tu(a, "muehleBetreten", grad=0, neu=True)      # Neu beginnen heißt: für sich, der alte Lauf bleibt.
        self.assertIsNot(self.m.lauf(a), l)
        self.assertEqual(l.drin, [self.heiler.id])
        self.tu(a, "muehleVerlassen")
        self.assertIsNot(self.m.der_gruppe(a), l)
        c = self.hinein(self.bogen)
        self.bogen = self.wiederkommen(self.bogen)
        self.trupp(self.bogen, self.stoss)                  # Neue Gruppe: der alte Lauf ist vergessen.
        self.assertIsNone(self.m.abgerissen(self.bogen))
        self.w.gruppen.partner.clear()
        self.takt(1)
        for x in (l, c): x.fort = {self.glut.id:self.w.heute-301}
        self.assertIsNone(self.m.der_gruppe(self.glut))      # Nach fünf Minuten auch.


class Technik(Muehlengrund):
    def leeren(self, l, *zonen):
        for i in [i for i, v in l.menge.items() if v.zone in zonen]:
            del l.menge[i]

    def test_wehrrad_halten_und_loslassen(self):
        l = self.hinein(self.tank, self.heiler)
        self.leeren(l, 1, 2, 3)
        self.nein("näher", self.tank, "muehleHalten", rad=0)
        self.an(l, self.tank, -7.5, -21.2)
        self.an(l, self.heiler, -6.4, -19.6)
        self.tu(self.tank, "muehleHalten", rad=0)
        self.nein("schon jemand", self.heiler, "muehleHalten", rad=0)
        self.nein("Wasser steht tief|näher", self.heiler, "muehleHalten", rad=1)
        l.wellen = 3
        self.takt(5)
        self.assertAlmostEqual(l.wehr, .25, places=2)
        self.an(l, self.tank, 0, -20)
        self.takt(5)
        self.assertIsNone(l.rad)
        self.assertAlmostEqual(l.wehr, .15, places=2)
        self.tu(self.heiler, "muehleHalten", rad=0)
        self.takt(17.2)
        self.assertTrue(l.offen)
        self.nein("niemanden mehr", self.heiler, "muehleHalten", rad=0)

    def test_keil_kostet_einmal(self):
        l = self.hinein(self.tank)
        self.tank.beutel.update(holz=10, erz=5)
        self.an(l, self.tank, -4.2, -13)
        self.nein("Radwächter", self.tank, "muehleKeil")
        self.leeren(l, 1, 2, 3)
        d = dict(typ="muehleKeil", nr=self.tank.nr+1)
        self.assertEqual(self.w.tun(self.tank, dict(d)), self.w.tun(self.tank, dict(d)))   # Doppelklick
        self.assertEqual([self.tank.beutel[w] for w, _ in KEIL], [6, 3])
        self.nein("keinen Keil", self.tank, "muehleKeil")
        l.wellen = 3
        self.takt(20.2)
        self.assertTrue(l.offen)

    def test_keil_ohne_material_oder_mit_abbruch(self):
        l = self.hinein(self.tank)
        self.leeren(l, 1, 2, 3)
        self.an(l, self.tank, -4.2, -13)
        self.tank.beutel.update(holz=10, erz=1)
        with self.assertRaises(Halt):
            self.tu(self.tank, "muehleKeil")
        self.assertEqual((self.tank.beutel["holz"], l.keil), (10, False))

    def test_hornruf(self):
        l = self.hinein(self.tank, self.bogen)
        horn = next(v for v in l.menge.values() if v.stark==1 and v.zone==1)
        for v in list(l.menge.values()):
            if v.zone==1 and v is not horn: del l.menge[v.id]
        for h in (self.tank, self.bogen): self.an(l, h, 8, 3)
        l.wecken(horn)
        horn.wucht = 0
        self.takt(5.2)
        self.assertGreater(horn.ansage, 0)
        self.bogen.bereit = 0
        self.tu(self.bogen, "rollenkunst", platz=0, ziel=horn.id)
        self.assertEqual((horn.ansage, len([v for v in l.menge.values() if v.ruf])), (0, 0))
        horn.urteil = .1
        self.takt(4.5)
        self.assertEqual(len([v for v in l.menge.values() if v.ruf]), 3)
        self.assertTrue(l.alarm)

    def test_hochwasser_schuetzt_den_waechter(self):
        l = self.hinein(self.tank, self.bogen)
        l.offen = True
        w = next(v for v in l.menge.values() if v.stark==2)
        self.an(l, self.tank, 11.5, -51.5)
        self.an(l, self.bogen, -10, -45)
        w.wach, w.starr, l.wasser = True, 60, .99
        self.takt(.5)
        self.assertTrue(l.geflutet)
        vor = w.hp
        l.treffen(self.bogen, w, 40)
        self.assertEqual(vor-w.hp, 10)
        hp = self.bogen.hp
        self.takt(2)
        self.assertLess(self.bogen.hp, hp)
        self.tu(self.tank, "muehleHalten", rad=1)
        self.takt(3)
        self.assertFalse(l.geflutet)
        vor = w.hp
        l.treffen(self.bogen, w, 40)
        self.assertEqual(vor-w.hp, 40)

    def test_hochwasser_sperrt_den_stollen(self):
        self.tag = 103*7+5
        l = self.hinein(self.tank)
        self.assertTrue(l.hochwasser)
        self.an(l, self.tank, 0, 22.5)
        self.assertGreaterEqual(self.w.beschraenke(self.tank, self.tank.x, l.oz+21.8)[1], l.oz+22)


class Bremse(Muehlengrund):
    def gegner(self, langsam, abstand):
        """Ein einzelner wacher Gegner, der Tank steht `abstand` Meter neben ihm."""
        l = self.hinein(self.tank)
        v = next(v for v in l.menge.values() if not v.stark)
        l.menge = {v.id:v}
        v.x, v.z = l.ox, l.oz-20
        v.heim, v.wach = (v.x, v.z), True
        self.an(l, self.tank, abstand, -20)
        if langsam:
            self.w.wege.zeichen(v).langsam_bis = self.w.heute+1000
        return l, v

    def test_wie_im_spiel_nur_das_laufen(self):
        spiel = (SPIEL/"Begegnungen.cs").read_text(encoding="utf-8")
        self.assertEqual(BREMSE, float(re.search(r"verlangsamt>0\?(\.\d+)f:1", spiel)[1]))
        weg, hiebe = [], []
        for langsam in (False, True):
            l, v = self.gegner(langsam, 9)
            x = v.x
            l.wesen(v, .1)
            weg.append(v.x-x)
            self.an(l, self.tank, 9+1, -20)
            v.x = self.tank.x-1
            self.w.meldungen.clear()
            for _ in range(200):
                self.tank.hp = 100
                l.wesen(v, .1)
            hiebe.append(len(self.post(self.tank, "muehleHieb")))
            self.tearDown(); self.setUp()
        self.assertAlmostEqual(weg[1]/weg[0], BREMSE, 6)
        self.assertGreater(hiebe[0], 5)
        self.assertEqual(hiebe[0], hiebe[1])


class Fallen(Muehlengrund):
    def liegend(self):
        l = self.hinein(self.tank, self.heiler, self.bogen)
        self.an(l, self.tank, 0, 26); self.an(l, self.heiler, 1, 26); self.an(l, self.bogen, -1, 26)
        l.leiden(self.tank, 5000)
        return l

    def test_liegen(self):
        l = self.liegend()
        t = self.tank
        self.assertEqual(t.hp, 0)
        for typ, f in (("schlag", dict(ziel=next(iter(l.menge)))), ("rollenkunst", dict(platz=0, ziel=0)), ("klassenkunst", dict(platz=4, ziel=0)),
                       ("heilen", {}), ("ausweichen", dict(x=1, z=0)), ("muehleHalten", dict(rad=0)), ("muehleKeil", {})):
            self.nein("", t, typ, **f)
        self.nein("", self.heiler, "helfen", ziel=t.id)          # Ein Trank weckt niemanden.
        self.assertEqual(self.w.beschraenke(t, t.x+.3, t.z), (t.x, t.z))
        self.takt(20)
        self.assertEqual(t.hp, 0)

    def test_aufhelfen_und_wiederbeleben(self):
        l = self.liegend()
        self.tu(self.bogen, "rollenkunst", platz=3, ziel=self.tank.id)
        self.bogen.x -= .5
        self.takt(.2)
        self.assertEqual(l.rettung, {})
        self.takt(1)
        self.tu(self.bogen, "rollenkunst", platz=3, ziel=self.tank.id)
        self.takt(4.2)
        self.assertGreaterEqual(self.tank.hp, 30)
        l.leiden(self.tank, 5000)
        v = next(iter(l.menge.values())); v.wach, v.starr, v.beitraege = True, 60, {}
        self.bogen.bereit = 0
        self.w.wege.vorrat.clear()
        self.nein("nur ein Heiler", self.bogen, "rollenkunst", platz=3, ziel=self.tank.id)
        self.heiler.bereit = 0
        self.tu(self.heiler, "rollenkunst", platz=3, ziel=self.tank.id)
        for q in l.menge.values(): q.starr = 60
        with unittest.mock.patch.object(l, "wesen"):
            self.takt(2.7)
        self.assertEqual(self.tank.hp, 45)
        self.heiler.bereit = 0
        l.leiden(self.tank, 5000)
        self.nein("lädt noch", self.heiler, "rollenkunst", platz=3, ziel=self.tank.id)

    def test_eingang_erst_nach_dem_kampf(self):
        l = self.liegend()
        self.an(l, self.tank, 0, 5)
        with unittest.mock.patch.object(l, "wesen"):
            v = next(iter(l.menge.values())); v.wach = True
            self.assertIn("vorbei", self.tu(self.tank, "muehleAufstehen"))
            self.takt(1)
            self.assertEqual(self.tank.hp, 0)
            v.wach = False
            self.takt(.2)
        self.assertGreaterEqual(self.tank.hp, 70)
        self.assertLess(math.dist((self.tank.x-l.ox, self.tank.z-l.oz), plan.EINGANG), 3)
        self.nein("liegst nicht", self.tank, "muehleAufstehen")

    def test_alle_gefallen(self):
        l = self.liegend()
        v = next(v for v in l.menge.values() if v.zone==1)
        v.wach, v.hp = True, 1
        l.wehr = .5
        for h in (self.heiler, self.bogen): l.leiden(h, 5000)
        with unittest.mock.patch.object(l, "wesen"):
            self.takt(3.2)
        self.assertTrue(all(h.hp>=70 for h in (self.tank, self.heiler, self.bogen)))
        self.assertEqual((v.hp, v.wach, l.wehr), (v.maxhp, False, 0))
        orte = [(h.x, h.z) for h in (self.tank, self.heiler, self.bogen)]
        self.assertTrue(all(math.dist(a, b)>.7 for i, a in enumerate(orte) for b in orte[:i]))

    def test_reinigen(self):
        l = self.liegend()
        self.nein("nichts zu reinigen", self.heiler, "rollenkunst", platz=2, ziel=self.bogen.id)
        l.fluch(self.bogen, next(v for v in l.menge.values() if v.stark==2))
        self.takt(1.1)
        self.assertLess(self.bogen.hp, 100)
        self.tu(self.heiler, "rollenkunst", platz=2, ziel=self.bogen.id)
        self.assertEqual(l.leid, {})


class Lohn(Muehlengrund):
    def stuecke(self, h):
        return self.w.buch.db.execute("SELECT count(*) FROM stueck WHERE besitzer=?", (h.id,)).fetchone()[0]

    def test_lohn_je_grad(self):
        erwartet = [(1100, 12, 1), (1430, 15, 2), (1870, 20, 3)]
        for grad, soll in enumerate(erwartet):
            for stufe, hub in ((8, 0), (20, grad+1)):
                with self.subTest(grad=grad, stufe=stufe):
                    self.w.pause()
                    self.setUp()
                    h = self.tank
                    h.xp, h.stufe = SCHWELLE[stufe-1], stufe
                    l = self.hinein(h, self.heiler, grad=grad)
                    xp, gold, erz = h.xp, h.gold, h.beutel.get("erz", 0)
                    self.siegen(l, h)
                    self.assertEqual((h.xp-xp, h.gold-gold, h.beutel.get("erz", 0)-erz), soll)
                    r = self.w.buch.db.execute("SELECT guete,stufe FROM stueck WHERE besitzer=?", (h.id,)).fetchone()
                    self.assertIn(r[0], (3, 4))
                    self.assertEqual(r[1], stufe+hub)

    def test_volle_beute_einmal_am_tag(self):
        wer = self.tank, self.heiler, self.bogen
        l = self.hinein(*wer)
        gold = [h.gold for h in wer]
        self.siegen(l, self.tank, self.heiler)
        self.assertEqual([h.gold-g for h, g in zip(wer, gold)], [12, 12, 0])          # Ohne Beitrag kein Anteil.
        self.assertEqual([self.stuecke(h) for h in wer], [1, 1, 0])
        xp = self.tank.xp
        for h in wer: self.tu(h, "muehleVerlassen")
        self.takt()
        self.assertEqual(self.m.laeufe, {})
        for h in wer: self.tu(h, "muehleBetreten", grad=0)
        self.siegen(self.m.lauf(self.tank), self.tank)
        self.assertEqual(self.stuecke(self.tank), 1)
        self.assertEqual(self.tank.xp-xp, VERLIES_EP)                                # Volle EP für drei Siege,
        for ep, frei in ((VERLIES_EP, 0), (NOCHMAL_EP, 0)):                          # danach weniger.
            for h in wer: self.tu(h, "muehleVerlassen")
            self.takt()
            for h in wer: self.tu(h, "muehleBetreten", grad=0)
            xp, gold = self.tank.xp, self.tank.gold
            self.siegen(self.m.lauf(self.tank), self.tank)
            self.assertEqual((self.tank.xp-xp, self.tank.gold-gold, self.stuecke(self.tank)), (ep, 4, 1))
            self.w.meldungen.clear()
            self.tu(self.tank, "muehleTafel")
            self.assertEqual(self.post(self.tank, "muehleTafel")[0]["volleEp"], frei)
        self.tag += 1
        for h in wer: self.tu(h, "muehleVerlassen")
        self.takt()
        for h in wer: self.tu(h, "muehleBetreten", grad=2)
        self.siegen(self.m.lauf(self.tank), self.tank)
        self.assertEqual(self.stuecke(self.tank), 2)
        self.w.meldungen.clear()
        self.tu(self.tank, "muehleVerlassen")
        self.tu(self.tank, "muehleTafel")
        t = self.post(self.tank, "muehleTafel")[0]
        self.assertEqual(([g["siege"] for g in t["grade"]], t["beuteFrei"]), ([4, 0, 1], False))
        self.assertEqual(self.w.buch._konto(self.tank.id).gold, self.tank.gold)

    def test_mueller_und_erinnerungsstuecke(self):
        def letzte(h):
            return {k:v for k, v in (self.post(h, "muehleErinnerung") or [{}])[-1].items() if k!="typ"}
        self.w.stand(self.tank)
        self.assertEqual(letzte(self.tank), dict(mueller=False, stuecke=[False]*3, neu=-1, kunde=False))
        self.tu(self.tank, "muehleTafel")
        self.assertFalse(self.post(self.tank, "muehleTafel")[0]["mueller"])
        self.w.meldungen.clear()
        self.w.stand(self.tank)
        self.assertEqual(self.post(self.tank, "muehleErinnerung"), [])                # Einmal je Anmeldung genügt.
        wer = self.tank, self.heiler, self.bogen
        # Grad, erster Sieg der Welt, Stücke, neues Stück, eigene Siege vorher insgesamt und im Grad
        soll = ((1, True, [False, True, False], 1, 0, 0), (1, False, None, None, 1, 1), (0, False, [True, True, False], 0, 2, 0))
        for grad, erster, stuecke, neu, alle, im_grad in soll:
            l = self.hinein(*wer, grad=grad)
            self.w.meldungen.clear()
            self.siegen(l, self.tank, self.heiler)
            for h in wer:
                m, = self.post(h, "muehleSieg")
                b = h is not self.bogen
                self.assertEqual((m["grad"], m["beteiligt"], m["odoZurueck"], m["siegeVorher"], m["siegeVorherImGrad"]), (grad, b, not erster, alle*b, im_grad*b))
            if stuecke is None:                                                      # Derselbe Grad bringt kein zweites Stück.
                self.assertEqual(self.post(self.tank, "muehleErinnerung"), [])
            else:
                for h in wer[:2]:
                    self.assertEqual(len(self.post(h, "muehleErinnerung")), 1)
                    self.assertEqual(letzte(h), dict(mueller=True, stuecke=stuecke, neu=neu, kunde=erster))
                # Die Kunde von Odo geht einmal an alle in der Welt, auch draußen. Ein Stück bekommt nur, wer beigetragen hat.
                for h in self.w.held.values():
                    if h not in wer[:2]:
                        self.assertEqual(self.post(h, "muehleErinnerung"), [dict(typ="muehleErinnerung", mueller=True, stuecke=[False]*3, neu=-1, kunde=True)]*erster)
            for h in wer: self.tu(h, "muehleVerlassen")
            self.takt()
        self.assertEqual(self.m.erinnerungen(self.bogen.id), [False]*3)
        # Nach einer neuen Anmeldung kommt der Stand noch einmal, aber nichts davon als neu.
        self.w.weg(self.heiler)
        h = self.w.neu(dict(typ="beitritt", version=1, ticket=self.tickets["Amelie"]))[0]
        self.w.meldungen.clear()
        self.w.stand(h)
        self.assertEqual(letzte(h), dict(mueller=True, stuecke=[True, True, False], neu=-1, kunde=False))
        self.w.meldungen.clear()
        self.tu(self.bogen, "muehleTafel")                                          # Ohne eigenen Sieg, trotzdem ist Odo zurück.
        t = self.post(self.bogen, "muehleTafel")[0]
        self.assertEqual((t["mueller"], sum(g["siege"] for g in t["grade"])), (True, 0))

    def test_nachrichten_passen_zum_spiel(self):
        """O84: Fehlt dem Spiel ein Feld, liest es still eine Null. Deshalb muss jedes Feld, das es kennt, hier auch kommen."""
        cs = "".join((SPIEL/d).read_text("utf-8-sig") for d in ("Muehlenkunde.cs", "Netzmuehle.cs"))
        def felder(klasse):
            innen = re.search(r"sealed class "+klasse+r"\{([^}]*)\}", cs)[1]
            return {n.split("=")[0].strip():typ for typ, namen in re.findall(r"public ([\w\[\]]+) ([^;]+);", innen) for n in namen.split(",")}
        arten = {"bool":bool, "int":int, "float":(int, float), "string":str, "bool[]":list, "MuehleGrad[]":list, "MuehleGast[]":list, "MuehleLaufStand":dict}
        def passt(klasse, d):
            for n, typ in felder(klasse).items():
                self.assertIn(n, d, klasse)
                self.assertIsInstance(d[n], arten[typ], (klasse, n))
        l = self.hinein(self.tank, self.heiler)
        self.siegen(l, self.tank, self.heiler)
        self.tu(self.tank, "muehleTafel")
        lage = self.post(self.tank, "muehle")[-1]
        tafel = self.post(self.tank, "muehleTafel")[-1]
        for klasse, d in (("MuehleErinnerung", self.post(self.tank, "muehleErinnerung")[-1]), ("MuehleSiegStand", self.post(self.tank, "muehleSieg")[-1]),
                          ("MuehleTafelStand", tafel), *(("MuehleGrad", g) for g in tafel["grade"]),
                          ("MuehleLaufStand", tafel["lauf"]), ("MuehleLage", lage), *(("MuehleGast", g) for g in lage["leute"])):
            passt(klasse, d)

    def test_erinnerung_nur_mit_gebuchtem_sieg(self):
        l = self.hinein(self.tank, self.heiler)
        self.w.meldungen.clear()
        with unittest.mock.patch.object(Buchung, "beleg", side_effect=RuntimeError("Strom weg")):
            with self.assertRaises(RuntimeError):
                self.siegen(l, self.tank, self.heiler)
        self.assertEqual((self.post(self.tank, "muehleErinnerung"), self.m.erinnerungen(self.tank.id)), ([], [False]*3))
        self.assertFalse(self.m.mueller())

    def test_getrennt_kurz_vor_dem_sieg(self):
        l = self.hinein(self.tank, self.heiler, self.bogen)
        for h in (self.heiler, self.bogen): l.zaehle(h.id, 50)
        self.w.weg(self.heiler)
        gold = self.w.buch._konto(self.heiler.id).gold
        self.w.weg(self.bogen)
        l.fort[self.bogen.id] -= 301        # zu lange fort
        self.siegen(l, self.tank)
        self.assertEqual(self.w.buch._konto(self.heiler.id).gold-gold, 12)
        self.assertEqual((self.stuecke(self.heiler), self.stuecke(self.bogen)), (1, 0))

    def test_abbruch_mitten_in_der_buchung(self):
        l = self.hinein(self.tank, self.heiler)
        vor = self.w.buch.pruefsumme()
        with unittest.mock.patch.object(Buchung, "beleg", side_effect=RuntimeError("Strom weg")):
            with self.assertRaises(RuntimeError):
                self.siegen(l, self.tank, self.heiler)
        self.assertEqual((vor, self.w.gesperrt, self.tank.gold), (self.w.buch.pruefsumme(), True, 40))

    def test_neustart_behaelt_sieg_und_tag(self):
        self.w.pause()
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as ordner:
            datei = str(pathlib.Path(ordner)/"welt.db")
            self.w = Welt(datei, alles); self.m = self.w.muehle; self.m.tag = lambda:100
            t = self.neu("Cora", "krieger", 1)
            self.siegen(self.hinein(t), t)
            self.w.pause()
            self.w = Welt(datei, alles); self.m = self.w.muehle; self.m.tag = lambda:100
            h = self.w.neu(dict(typ="beitritt", version=1, ticket=self.tickets["Cora"]))[0]
            self.assertLess(math.dist((h.x, h.z), TOR), 14)
            self.siegen(self.hinein(h), h)
            self.assertEqual(self.stuecke(h), 1)
            self.assertEqual(self.w.buch.db.execute("SELECT siege FROM muehlensieg").fetchone()[0], 2)
            self.w.pause()
            self.w = Welt(":memory:", alles)


class Altbestand(unittest.TestCase):
    def test_tag_ohne_zaehler(self):
        """Welten von vor dem Zähler: Der gebuchte Sieg gilt als erster des Tages."""
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as ordner:
            datei = str(pathlib.Path(ordner)/"welt.db")
            Welt.jetzt = 1_000_000
            w = Welt(datei, alles)
            h, _ = w.neu(dict(typ="beitritt", version=1, name="Cora", rolle="krieger", form="w"))
            with w.buch.db:
                w.buch.db.execute("ALTER TABLE muehlentag DROP COLUMN siege")
                w.buch.db.execute("INSERT INTO muehlentag VALUES(?,100)", (h.id,))
            w.pause()
            w = Welt(datei, alles)
            self.assertEqual(tuple(w.buch.db.execute("SELECT tag,siege FROM muehlentag").fetchone()), (100, 1))
            w.pause()


class Spieler:
    """Spielt wie ein Mensch mit einer halben Sekunde Reaktionszeit und nur über Befehle des Spiels."""
    def __init__(self, t, l, h):
        self.t, self.l, self.h, self.w = t, l, h, t.w
        self.rolle, self.klasse = klassen.rolle(h), klassen.KLASSEN[h.rolle]
        self.denken = t.wuerfel.random()*.5

    def versuch(self, typ, **f):
        try:
            self.t.tu(self.h, typ, **f)
            return True
        except Halt:
            return False

    def geh(self, x, z, nah=.3, dt=.1):
        h, l = self.h, self.l
        if math.dist((h.x, h.z), (x, z))<=nah or h.id in self.w.kampf.anlauf:
            return
        q = l.raum.naechster(h.x-l.ox, h.z-l.oz, x-l.ox, z-l.oz)
        if q is None: return
        d = math.dist((h.x-l.ox, h.z-l.oz), q) or 1
        t = min(1, 4.5*dt/d)
        h.x, h.z = self.w.beschraenke(h, h.x+(q[0]+l.ox-h.x)*t, h.z+(q[1]+l.oz-h.z)*t)

    def tick(self):
        h, l = self.h, self.l
        if h.hp<=0: return
        self.denken -= .1
        bereit = self.denken<=0
        wach = [v for v in l.menge.values() if v.wach]
        if h.id in l.rettung: return
        if l.rad and l.rad[1]==h.id: return
        leute = l.leute()
        if not wach:
            self.weiter(leute)
            return
        waechter = next((v for v in wach if v.stark==2), None)
        # Einer der Fernkämpfer bedient den Hebel.
        dienst = next((p for p in leute if p.hp>0 and klassen.rolle(p) not in (TANK, HEILER)), None)
        if waechter and l.geflutet and dienst is h:
            ort = l.ox+plan.STAUHEBEL[0], l.oz+plan.STAUHEBEL[1]
            if math.dist((h.x, h.z), ort)<1.7:
                if self.versuch("muehleHalten", rad=1): return
            self.geh(*ort, 1.2)
            return
        ziel = min(wach, key=lambda v:(v.stark, v.hp) if self.rolle!=TANK else (-v.stark, v.hp))
        if self.rolle==HEILER and self.heile(leute, bereit): return
        gefahr = next((v for v in wach if v.ansage>0), None)
        if bereit and gefahr and self.rolle not in (TANK, HEILER):
            # Abgesprochen: Wer zuerst kann, unterbricht.
            if self.versuch("rollenkunst", platz=0, ziel=gefahr.id): self.denken = .5*self.t.wuerfel.uniform(.8, 2); return
        weite = self.klasse.weite+ziel.r-.4
        d = math.dist((h.x, h.z), (ziel.x, ziel.z))
        if d>weite or not l.gerade(h, ziel):
            self.geh(ziel.x, ziel.z)
            if d>weite+3: return
        if not bereit: return
        if self.rolle==TANK:
            lose = [v for v in wach if self.w.wege.zeichen(v).opfer not in (0, h.id)]
            if lose and (self.versuch("rollenkunst", platz=1, ziel=0) or self.versuch("rollenkunst", platz=0, ziel=lose[0].id)): self.denken = .3*self.t.wuerfel.uniform(.8, 2); return
        if h.hp<60 and self.versuch("klassenkunst", platz=4, ziel=0): self.denken = .3*self.t.wuerfel.uniform(.8, 2); return
        for typ, f in (("klassenkunst", dict(platz=5, ziel=ziel.id)), ("klassenkunst", dict(platz=3, ziel=ziel.id)), ("klassenkunst", dict(platz=2, ziel=ziel.id)),
                       ("kunst", dict(ziel=ziel.id)), ("schlag", dict(ziel=ziel.id))):
            if self.rolle==HEILER and typ=="klassenkunst": continue
            if self.versuch(typ, **f): self.denken = .1*self.t.wuerfel.uniform(.8, 2); return

    def heile(self, leute, bereit):
        h, l = self.h, self.l
        not_ = sorted((p for p in leute if p.hp>0), key=lambda p:p.hp)
        ziel = not_[0]
        if ziel is not h and (math.dist((h.x, h.z), (ziel.x, ziel.z))>14 or not l.gerade(h, ziel)):
            self.geh(ziel.x, ziel.z, 8)
            return True
        if not bereit: return ziel.hp<70
        if ziel.hp<72 and self.versuch("rollenkunst", platz=0, ziel=ziel.id): self.denken = .3*self.t.wuerfel.uniform(.8, 2); return True
        if ziel.hp<85 and self.versuch("rollenkunst", platz=1, ziel=ziel.id): self.denken = .3*self.t.wuerfel.uniform(.8, 2); return True
        if l.leid and self.versuch("rollenkunst", platz=2, ziel=next(iter(l.leid))): self.denken = .3*self.t.wuerfel.uniform(.8, 2); return True
        if any(p.hp<=0 for p in leute) and ziel.hp>60 and self.versuch("rollenkunst", platz=3, ziel=0): return True
        if h.hp<60 and self.versuch("klassenkunst", platz=4, ziel=0): return True
        return ziel.hp<55

    def weiter(self, leute):
        """Zwischen den Kämpfen: aufhelfen, ausruhen, gemeinsam zur nächsten Aufgabe."""
        h, l = self.h, self.l
        liegt = next((p for p in leute if p.hp<=0), None)
        if liegt:
            if not l.rettung:
                self.geh(liegt.x, liegt.z, 2)
                self.versuch("rollenkunst", platz=3, ziel=liegt.id)
            return
        if any(p.hp<95 for p in leute): return
        naechste = min((v for v in l.menge.values() if v.zone in (1, 2)), key=lambda v:v.zone, default=None)
        if naechste is None:
            if not l.offen:
                a = next((p for p in leute if klassen.rolle(p) not in (TANK, HEILER)), h)
                if a is h:
                    x, z = l.ox+plan.WEHRRAD[0], l.oz+plan.WEHRRAD[1]
                    self.geh(x+1.2, z+.6)
                    self.versuch("muehleHalten", rad=0)
                else: self.geh(l.ox-3, l.oz-20, 2.5)
                return
            naechste = next((v for v in l.menge.values() if v.stark==2), None)
            if naechste is None: return
        spitze = next((p for p in leute if klassen.rolle(p)==TANK), leute[0])
        if h is spitze or math.dist((h.x, h.z), (spitze.x, spitze.z))>5:
            ziel = naechste if h is spitze else spitze
            self.geh(ziel.x, ziel.z, 1)


EDDA = ("Edda", "bogen", 2)


class Gleichgewicht(Muehlengrund):
    def spiele(self, *wer, grad=0, samen=1, frist=1200, versuche=1):
        """(gewonnen, Sekunden, Niederlagen). Jede Niederlage der ganzen Gruppe zählt; nach `versuche` ist Schluss."""
        # Jeder Versuch in einer frischen Welt.
        self.w.pause()
        self.setUp()
        self.wuerfel = random.Random(samen)
        self.m.zufall = random.Random(samen)
        wer = [self.neu(*n) if n==EDDA else self.h[n] for n in wer]
        l = self.hinein(*wer, grad=grad)
        spieler = [Spieler(self, l, h) for h in wer]
        nieder, alt = [0], l.zurueck
        def zurueck(): nieder[0] += 1; alt()
        l.zurueck = zurueck
        for t in range(frist*10):
            for s in spieler: s.tick()
            self.takt()
            self.w.meldungen.clear()
            if l.gewonnen or nieder[0]>=versuche: break
        return l.gewonnen, t/10, nieder[0], l

    def test_volle_gruppe_siegt(self):
        # Die Herausforderung gewinnt sie mit zwei Versuchen nicht immer (gemessen 46 von 48). Drei Samen wären dort Glückssache.
        for grad, laeufe, siege in ((0, 3, 3), (1, 3, 3), (2, 8, 6)):
            with self.subTest(grad=grad):
                r = [self.spiele(*range(5), grad=grad, samen=s, versuche=2)[:3] for s in range(laeufe)]
                self.assertGreaterEqual(sum(x[0] for x in r), siege, r)
                self.assertTrue(all(x[1]<900 for x in r if x[0]), r)

    def test_ohne_tank_ohne_heiler_oder_allein_nicht(self):
        for name, wer in (("ohne Tank", (1, 2, 3, 4, EDDA)), ("ohne Heiler", (0, 2, 3, 4, EDDA)),
                          ("Tank allein", (0,)), ("Heiler allein", (1,)), ("Bogen allein", (2,))):
            with self.subTest(name):
                r = [self.spiele(*wer, samen=s)[:3] for s in range(3)]
                self.assertFalse(any(x[0] for x in r), r)


class Verbindungen(unittest.TestCase):
    def test_alle_zugleich(self):
        Welt.jetzt = 1_000_000
        w = Welt(":memory:", alles)
        async def einer(tu, bis, name, i):
            h = w.held[i]
            h.x, h.z = TOR[0]+NAMEN.index(name), TOR[1]
            r = [(await tu("muehleBetreten", grad=0))["typ"], (await tu("muehleBetreten", grad=0))["typ"]]
            l = w.muehle.lauf(h)
            r += [l.platz, len(l.drin), (await tu("muehleVerlassen"))["typ"], (await tu("muehleVerlassen"))["typ"]]
            return r
        erg = verbunden(w, NAMEN, einer)
        self.assertEqual([r[:2]+r[3:] for r in erg], [["ok", "fehler", 1, "ok", "fehler"]]*len(NAMEN))
        self.assertEqual(len({r[2] for r in erg}), len(NAMEN))
        w.pause()

    def test_ein_trupp_zugleich(self):
        Welt.jetzt = 1_000_000
        w = Welt(":memory:", alles)
        async def einer(tu, bis, name, i):
            import asyncio
            h = w.held[i]
            trupp = tuple(p.id for p in w.held.values())[:5]
            if i in trupp: w.gruppen.partner[i] = trupp
            h.x, h.z = TOR[0]+NAMEN.index(name), TOR[1]
            await asyncio.sleep(.3)
            r = await tu("muehleBetreten", grad=0)
            await asyncio.sleep(.5)
            return r["typ"], w.muehle.lauf(h).platz, i in trupp
        erg = verbunden(w, NAMEN, einer)
        self.assertEqual([r[0] for r in erg], ["ok"]*6)
        self.assertEqual(len({p for _, p, t in erg if t}), 1)
        self.assertEqual(len({p for _, p, _ in erg}), 2)
        w.pause()


class Durchschuss(Muehlengrund):
    def test_waechter_faellt_vor_seinem_helfer(self):
        """Ein durchschlagender Pfeil tötet den Wächter und fliegt durch den Helfer dahinter. Das hielt früher die ganze Welt an."""
        q, b = next(z for z in klassen.KLASSEN["bogen"].kuenste if z.durch), self.bogen
        l = self.hinein(*self.h)
        w = next(v for v in l.menge.values() if v.stark==2)
        b.x, b.z = w.x, w.z-5
        w.hp, l.beitrag[b.id] = 1, 100
        helfer = l.stelle(0, 0, 0, 5, 1, 1, ruf=True)
        helfer.x, helfer.z, helfer.hp = w.x, w.z+2.5, 5
        for v in l.menge.values():
            if v not in (w, helfer): v.x += 500
        self.assertEqual(self.w.wege.einschlagen(b, q, (w.x, w.z), 30, q.radius, w.id), 1)
        self.assertTrue(l.gewonnen)
        for v in (w, helfer): l.treffen(b, v, 50)    # Auch ein verspäteter Treffer aus anderer Quelle schadet nicht.
        self.assertEqual(sum(l.m.siege(b.id)), 1)

    def test_draussen_faellt_jeder_nur_einmal(self):
        k, h = self.w.kampf, self.bogen
        v = next(iter(k.menge.values()))
        for _ in range(3): k.treffen(h, v, 10**6)
        self.assertEqual(v.runde, 1)


if __name__ == "__main__":
    unittest.main()
