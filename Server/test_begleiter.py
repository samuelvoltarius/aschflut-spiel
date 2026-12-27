"""Tiergefährten: Regeln, Missbrauch, Gleichzeitigkeit. Aufruf im Ordner Server: python -B -m unittest test_begleiter

Die Klasse und alle Zahlen hier gibt es nur in diesem Test. Sie sind absichtlich rund und sagen nichts über das Spiel.
"""
import json
import math
import types
import unittest
from collections import Counter
from dataclasses import replace
from unittest.mock import patch

import kampf
import klassen
from begleiter import AB, FOLGT
from dienst import Leitung
from kern import GEGNER_AB, Halt
from klassen import HEILER, KRAFT, LEBEN, NAH, TANK, Gefaehrte, Klassenkunst, Tierart, Weg
from test_muehle import Muehlengrund
from test_wege import Wegegrund

K = klassen.KLASSEN["krieger"]
PROBE = replace(K,
    gefaehrte=Gefaehrte((Tierart("a", "Probetier", 1., 1., .2, 1., 6., 2.), Tierart("b", "Zweittier", 2., 2., .2, .5, 6., 2.)),
                        leine=18., rueckzug=.2, wieder_da=.5, erholung=.05, ohnmacht=20., erwacht=.3, ruhe=.05, allein=1.5, allein_schutz=.5),
    kuenste=(Klassenkunst("Eins", "", "kreis", 1., 4., stoesse=((.3, 1., 1.),)),
             Klassenkunst("Zwei", "", "ort", 3., 2., tier="sprung", ohne_tier=.5),
             Klassenkunst("Drei", "", "schutz", schutz=.4, tierschild=.5),
             Klassenkunst("Vier", "", "kreis", 1., 4., stoesse=((.1, 1., 1.), (.5, 1., 1.)), tier="ruf")),
    wege=(replace(K.wege[0], name="Haelt", rolle=TANK, tierhaelt=True, bosshalt=1., tierschutz=.5, tierkraft=1.),
          Weg("Heilt", HEILER, 0, "", rundheilung=(.1, 12.), wellenheilung=(.05, 12.)),
          Weg("Beisst", NAH, 0, "", tierkraft=2.)))


class Mit:
    def setUp(self):
        p = patch.dict(klassen.KLASSEN, {"krieger":PROBE})
        p.start()
        self.addCleanup(p.stop)
        super().setUp()
        self.t = self.w.wege.tiere

    def rufen(self, h, art="a"):
        self.tu(h, "tierRufen", art=art)
        return self.t.da[h.id]


class Offen(Mit, Wegegrund):
    def jagd(self, h=None, d=2.):
        h = h or self.c
        self.hin(h, d=d)
        t = self.rufen(h)
        self.ruhe()
        self.z.hp = 122
        self.fuss(h)
        self.tu(h, "schlag", ziel=self.z.id)
        self.takt(.4)
        return t

    def test_nur_klassen_mit_tier_und_nur_bekannte_arten(self):
        self.nein("führt kein Tier", self.a, "tierRufen", art="a")
        for art in ("x", None, 3, ["a"], {"a":1}):
            self.nein("kennst du nicht", self.c, "tierRufen", art=art)
        self.nein("kein Tier bei dir", self.c, "tierGehen")
        self.rufen(self.c)
        self.nein("schon bei dir", self.c, "tierRufen", art="a")
        self.assertEqual(len(self.t.da), 1)

    def test_andere_klassen_fuehren_kein_tier(self):
        with patch.dict(klassen.KLASSEN, {"krieger":K}):
            self.assertEqual([k for k, v in klassen.KLASSEN.items() if v.gefaehrte], ["wildhueter"])
            self.nein("führt kein Tier", self.c, "tierRufen", art="a")
            self.assertFalse(self.t.allein(self.c))

    def test_kein_platz_in_der_gruppe_und_keine_figur(self):
        t = self.rufen(self.c)
        self.assertNotIn(t.id, self.w.held)
        self.assertNotIn(t.id, self.g.trupp(self.c))
        self.assertTrue(all(t.id not in m.figuren() for m in self.w.module))
        self.nein("Keine gegenseitige", self.a, "schlag", ziel=t.id)

    def test_beisst_was_die_figur_angreift(self):
        t = self.jagd()
        vor = self.z.hp
        self.takt(3)
        self.assertLess(self.z.hp, vor)
        self.assertEqual((vor-self.z.hp)%round(KRAFT), 0)
        self.assertLessEqual(math.dist((t.x, t.z), (self.z.x, self.z.z)), 3)
        # Schaden, Bedrohung und Beitrag zählen für die Figur, nie für das Tier.
        self.assertEqual(self.z.beitraege, {str(self.c.id):122-self.z.hp})
        self.assertEqual(set(self.g.bann[self.z.id].hass), {self.c.id})

    def test_wer_nichts_tut_bekommt_nichts(self):
        self.hin(self.c)
        self.rufen(self.c)
        self.takt(12)
        self.assertEqual((self.z.beitraege, self.z.hp), ({}, self.z.maxhp))

    def test_das_tier_kaempft_nicht_allein_weiter(self):
        self.jagd()
        self.takt(FOLGT+1)
        self.z.hp = 122
        self.takt(10)
        self.assertEqual(self.z.hp, 122)

    def test_leine(self):
        t = self.jagd()
        self.c.x += 40
        vor = self.z.hp
        self.takt(1)
        self.assertEqual(self.z.hp, vor)
        self.assertLess(math.dist((t.x, t.z), (self.c.x, self.c.z)), 5)

    def test_laeuft_nicht_schneller_als_erlaubt_und_nicht_durch_waende(self):
        t = self.rufen(self.c)
        self.c.x += 12
        land = self.w.kampf.land.land
        for _ in range(40):
            vor = t.x, t.z
            self.w.tick(.1, self.w.heute+.1)
            if (t.x, t.z)!=(self.c.x, self.c.z):
                self.assertLessEqual(math.dist(vor, (t.x, t.z)), .6+1e-6)
            self.assertTrue(vor==(t.x, t.z) or land.fuss(t.x, t.z))
        self.assertLess(math.dist((t.x, t.z), (self.c.x, self.c.z)), 2.5)

    def test_schutzgebiet(self):
        self.jagd()
        vor = self.z.hp
        with patch.object(self.w.kampf, "geschuetzt", lambda p:True):
            self.takt(3)
        self.assertEqual(self.z.hp, vor)

    def test_gegner_greift_das_gebundene_tier_an(self):
        self.weg(self.c, 1)
        t = self.jagd()
        self.takt(1.5)
        self.assertIs(self.t.vertreter(self.c, self.z), t)
        self.w.kampf.fessel.clear()
        self.w.kampf.hiebe.clear()
        self.z.hp, leben = 122, self.c.hp
        self.takt(3)
        self.assertEqual(self.c.hp, leben)
        self.assertLess(t.leben, 1)

    def test_ohne_haltenden_weg_trifft_es_die_figur(self):
        self.weg(self.c, 3)
        self.jagd()
        self.takt(1.5)
        self.assertIsNone(self.t.vertreter(self.c, self.z))

    def test_herausfordern_bindet_ans_tier(self):
        self.weg(self.c, 1)
        t = self.jagd()
        t.haelt.clear()
        self.fuss(self.c)
        self.tu(self.c, "rollenkunst", platz=0, ziel=self.z.id)
        self.assertIn(self.z.id, t.haelt)

    def test_boss_bleibt_nur_kurz_und_nur_durch_eine_kunst_am_tier(self):
        self.weg(self.c, 1)
        t = self.jagd()
        feld = self.g.feld(self.c)
        for stark, kunst, biss in ((2, 1., None), (1, 4., 6.), (0, 4., 6.)):
            with self.subTest(stark=stark), patch.object(feld, "stark", lambda v:stark):
                for platz in (0, 1):                 # Bärenruf, Grollen
                    t.haelt.clear()
                    self.g.vorrat.clear()
                    self.fuss(self.c)
                    self.g.hassen(self.c, self.z, 5)
                    self.tu(self.c, "rollenkunst", platz=platz, ziel=self.z.id)
                    self.assertAlmostEqual(t.haelt[self.z.id]-self.w.heute, kunst)
                t.haelt.clear()
                self.t.beissen(self.c, t, self.z, 1)
                self.assertEqual(self.z.id in t.haelt, biss is not None)
                t.haelt.clear()
                self.t.binden(self.c, self.z, klassen.TIERRUF)
                self.assertEqual(self.z.id in t.haelt, biss is not None)

    def test_schaden_schild_ohnmacht(self):
        self.weg(self.c, 1)
        t = self.rufen(self.c)
        self.t.leiden(t, 24)
        self.assertAlmostEqual(t.leben, 1-12/LEBEN)
        self.t.schuetzen(self.c, 10, 5)
        self.t.leiden(t, 24)
        self.assertAlmostEqual(t.leben, 1-14/LEBEN)
        self.t.leiden(t, 9999)
        self.assertEqual(t.leben, 0)
        self.assertFalse(self.t.kaempft(self.c))
        self.t.heilen(self.c, 1.)
        self.assertEqual(t.leben, 0)      # Ohnmacht heilt niemand weg.
        self.takt(19)
        self.assertEqual(t.leben, 0)
        self.takt(1.5)
        self.assertAlmostEqual(t.leben, .3, delta=.1)
        self.assertIn(self.c.id, self.t.da)

    def test_verletzt_zieht_es_sich_zurueck(self):
        t = self.jagd()
        t.leben = .1
        self.takt(.2)
        self.assertTrue(t.zurueck)
        vor = self.z.hp
        self.takt(1)
        self.assertEqual(self.z.hp, vor)
        self.takt(9)
        self.assertFalse(t.zurueck)

    def test_ohne_tier_kaempft_die_figur_haerter(self):
        self.ruhe()
        self.hin(self.c)
        allein = self.schaden(self.c, ziel=self.z.id)
        self.w.wege.vorrat.clear()
        t = self.rufen(self.c)
        with patch.object(self.t, "schritt", lambda *a:None):
            mit = self.schaden(self.c, ziel=self.z.id)
        self.assertEqual((mit, allein), (K.schaden, round(K.schaden*1.5)))
        t.ohnmacht_bis = self.w.heute+5
        self.assertEqual(self.g.leiden(self.c, 20), 10)

    def test_abmelden_und_wechseln_heilt_nicht(self):
        t = self.rufen(self.c)
        self.t.leiden(t, 9999)
        with self.assertRaisesRegex(Halt, "nach dem Kampf"):
            self.tu(self.c, "tierRufen", art="b")
        self.takt(6)
        rest = t.ohnmacht_bis
        t = self.rufen(self.c, "b")
        self.assertEqual((t.leben, t.ohnmacht_bis), (0, rest))
        self.tu(self.c, "tierGehen")
        self.assertEqual(self.rufen(self.c, "b").ohnmacht_bis, rest)
        self.w.weg(self.c)
        self.assertEqual(self.t.da, {})
        self.t.beitritt(self.c)
        self.assertEqual(self.t.da[self.c.id].ohnmacht_bis, rest)

    def test_abmelden_mitten_im_biss(self):
        t = self.jagd()
        t.hieb = self.w.heute+.1
        self.w.weg(self.c)
        vor = self.z.hp
        self.takt(2)
        self.assertEqual((self.z.hp, self.t.da), (vor, {}))

    def test_sprung(self):
        self.ruhe()
        self.hin(self.c, d=9)
        t = self.rufen(self.c)
        self.assertEqual(self.schaden(self.c, "klassenkunst", 1.4, platz=3, ziel=self.z.id), round(3*KRAFT))
        self.t.wegtun(self.c.id)
        self.fuss(self.c)
        fokus = self.g.voll(self.c).fokus
        self.nein("zu weit weg", self.c, "klassenkunst", platz=3, ziel=self.z.id)
        self.assertEqual(self.g.voll(self.c).fokus, fokus)
        self.hin(self.c, d=2)
        self.assertEqual(self.schaden(self.c, "klassenkunst", .1, platz=3, ziel=self.z.id), round(1.5*KRAFT))

    def test_ruf_geht_vom_tier_aus(self):
        self.weg(self.c, 1)
        self.ruhe()
        self.hin(self.c, d=9)
        t = self.rufen(self.c)
        self.fuss(self.c)
        self.nein("Kein Gegner in Reichweite", self.c, "klassenkunst", platz=5, ziel=0)
        t.x, t.z = self.z.x+1, self.z.z
        with patch.object(self.t, "schritt", lambda *a:None):
            self.g.zeichen(self.z).hass[self.c.id] = 1
            n = self.schaden(self.c, "klassenkunst", .8, platz=5, ziel=0)
        self.assertEqual(n, 2*round(KRAFT))
        self.assertIn(self.z.id, t.haelt)

    def test_schutz_und_heilung_erreichen_tier_und_gruppe(self):
        self.weg(self.c, 2)
        self.trupp(self.c, self.a)
        self.hin(self.c, self.a, self.b)
        t = self.rufen(self.c)
        t.leben, self.a.hp, self.b.hp, self.c.hp = .5, 50, 50, 50
        self.fuss(self.c)
        self.tu(self.c, "klassenkunst", platz=4, ziel=0)
        self.assertAlmostEqual(t.leben, .6)
        self.assertEqual((self.a.hp, self.b.hp, self.c.hp), (50+round(LEBEN*.1), 50, 50+round(LEBEN*.1)))
        self.assertAlmostEqual(t.schild, self.g.lage[self.c.id].schild/2)

    def test_viele_gleichzeitig(self):
        """Mehrere Tiere am selben Gegner: Der Sieg fällt genau einmal, jeder Treffer zählt höchstens das übrige Leben."""
        self.jagd(self.c)
        self.hin(self.c, self.d, d=2.5)
        self.rufen(self.d)
        self.fuss(self.d)
        self.tu(self.d, "schlag", ziel=self.z.id)
        self.takt(.5)
        echt, siege = self.w.kampf.treffen, []
        def zaehlen(h, v, *a, **k):
            da = v.id in self.w.kampf.menge
            echt(h, v, *a, **k)
            siege.append((da, v.hp))
        self.z.hp = 20
        with patch.object(self.w.kampf, "treffen", zaehlen):
            self.takt(4)
        self.assertTrue(all(da for da, _ in siege))
        self.assertEqual(sum(hp==0 for _, hp in siege), 1)
        self.assertNotIn(self.z.id, self.w.kampf.menge)
        self.assertTrue(all(not t.hieb and not t.sprung for t in self.t.da.values()))

    def test_anzeige(self):
        self.hin(self.c, self.a)
        self.w.meldungen.clear()
        t = self.rufen(self.c)
        for h in (self.c, self.a):
            m = self.post(h, "gefaehrte")[-1]
            self.assertEqual((m["id"], m["von"], m["art"], m["hp"], m["lage"]), (AB+self.c.id, self.c.id, "a", LEBEN, "wach"))
        self.takt(1)
        n = len(self.post(self.a, "gefaehrte"))
        self.takt(2)
        self.assertEqual(len(self.post(self.a, "gefaehrte")), n)       # Steht es still, kommt nichts Neues.
        self.a.x += 60
        self.takt(.3)
        self.assertEqual(len(self.post(self.a, "gefaehrteFort")), 1)
        self.t.wegtun(self.c.id)
        self.assertEqual(len(self.post(self.a, "gefaehrteFort")), 1)
        self.assertEqual(len(self.post(self.c, "gefaehrteFort")), 1)

    def test_langsame_leitung_staut_keine_tierbilder(self):
        l = Leitung(None, None)
        for i in range(500):
            l.laufend(dict(typ="gefaehrte", id=1+i%3, x=i))
        self.assertEqual((len(l.gefaehrten), len(l.fifo), l.langsam), (3, 0, False))
        self.assertEqual(json.loads(l.gefaehrten[2])["x"], 499)
        l.laufend(dict(typ="gefaehrteFort", id=2))
        self.assertEqual((sorted(l.gefaehrten), len(l.fifo)), ([1, 3], 1))


class Wildhueter(Wegegrund):
    """Die echte Klasse mit ihren Zahlen."""
    def setUp(self):
        super().setUp()
        self.f = self.w.neu(dict(typ="beitritt", version=1, name="Gerold", rolle="wildhueter", form="m"))[0]
        self.t = self.w.wege.tiere

    def anteil(self, weg, art, dauer=60):
        """Anteil des Tieres am Schaden: Dauerkampf gegen einen Gegner, der nicht fällt und nicht zurückschlägt."""
        f, z, k = self.f, self.z, self.w.kampf
        self.takt(20)
        self.hin(f)
        self.weg(f, weg)
        self.t.da.clear()
        self.tu(f, "tierRufen", art=art)
        z.hp = z.maxhp
        k.halten(z, 10**6)
        echt, tier, alles = k.treffen, [0], [0]
        def treffen(h, v, *a, **kw):
            vor = v.hp
            echt(h, v, *a, **kw)
            tier[0] += (vor-v.hp)*self.t.beisst*(not self.springt)
            alles[0] += vor-v.hp
            v.hp = v.maxhp
        self.springt, beissen = False, self.t.beissen
        def biss(h, t, v, schaden, waffe=False):
            self.springt = schaden>KRAFT*1.5     # Hetze zählt im Spiel als Kunst der Figur.
            beissen(h, t, v, schaden, waffe)
            self.springt = False
        with patch.object(k, "treffen", treffen), patch.object(self.t, "beissen", biss):
            for _ in range(dauer*10):
                for typ, felder in (*(("klassenkunst", dict(platz=p, ziel=z.id)) for p in (5, 3, 2)), ("schlag", dict(ziel=z.id))):
                    try:
                        self.tu(f, typ, **felder)
                    except Halt:
                        pass
                self.takt()
        return tier[0]/alles[0]

    def test_anteil_des_tieres_wie_im_spiel(self):
        """Prüfmaß von `tiere`: gemessen in `wildhueterprobe` (K45)."""
        for weg, art, soll in ((3, "wolf", .29), (1, "baer", .16), (2, "wolf", .19)):
            with self.subTest(weg=weg):
                n = self.anteil(weg, art)
                self.assertAlmostEqual(n, soll, delta=.05)

    def test_wurf_ohne_tier(self):
        self.ruhe()
        self.hin(self.f, d=10)
        self.fuss(self.f)
        self.assertEqual(self.schaden(self.f, "klassenkunst", .1, platz=3, ziel=self.z.id), round(2.9*.85*KRAFT))
        self.g.vorrat.clear()
        self.hin(self.f, d=17)
        self.fuss(self.f)
        self.nein("zu weit weg", self.f, "klassenkunst", platz=3, ziel=self.z.id)

    def test_rinde_haelt_am_tier_laenger(self):
        self.weg(self.f, 1)
        self.tu(self.f, "tierRufen", art="baer")
        self.fuss(self.f)
        self.tu(self.f, "klassenkunst", platz=4, ziel=0)
        t, l, jetzt = self.t.da[self.f.id], self.g.lage[self.f.id], self.w.heute
        self.assertEqual(l.schild, round((36+.32*KRAFT)*1.2))
        self.assertAlmostEqual(t.schild, l.schild*.9)
        self.assertAlmostEqual(t.schild_bis-l.schild_bis, 2)

    def test_grollen_bindet_hoechstens_drei_und_nicht_dauernd(self):
        self.weg(self.f, 1)
        self.hin(self.f)
        self.tu(self.f, "tierRufen", art="baer")
        self.takt(.1)
        t, feld = self.t.da[self.f.id], self.g.feld(self.f)
        viele = {9000+i:types.SimpleNamespace(**{**vars(self.z), "id":9000+i, "x":t.x+.1*i, "z":t.z}) for i in range(5)}
        for v in viele.values():
            b = self.g.zeichen(v)
            b.hass[self.f.id], b.opfer = 1, self.f.id
        with patch.object(feld, "menge", viele), patch.object(feld, "gerade", lambda *a:True), patch.object(feld, "frei", lambda *a:True), \
                patch.object(feld, "stark", lambda v:2 if v.id==9000 else 0):
            self.t.grollen(self.f, t, feld)
            self.assertEqual(sorted(t.haelt), [9001, 9002, 9003])     # Der Boss gehört nie dazu und kostet keinen Platz.
            t.haelt.clear()
            self.t.grollen(self.f, t, feld)
            self.assertEqual(t.haelt, {})
            self.w.heute += 5.1
            self.weg(self.f, 3)
            self.t.grollen(self.f, t, feld)
            self.assertEqual(t.haelt, {})
            self.weg(self.f, 1)
            self.t.grollen(self.f, t, feld)
            self.assertEqual(len(t.haelt), 3)

    def test_erholung_im_rueckzug_und_in_ruhe(self):
        self.tu(self.f, "tierRufen", art="wolf")
        t = self.t.da[self.f.id]
        t.leben = .5
        self.takt(9)
        self.assertAlmostEqual(t.leben, .6, 2)
        t.leben, t.zurueck = .3, True
        self.g.voll(self.f).kampf_bis = self.w.heute+99
        self.takt(5)
        self.assertAlmostEqual(t.leben, .45, 2)


class Bodenflaechen(Mit, Wegegrund):
    """Angesagte Flächen der Leittiere treffen das Tier wie eine Figur. Zahlen und Ausweichen wie im Spiel."""
    def setUp(self):
        super().setUp()
        self.k = self.w.kampf
        self.v = self.k.leben[GEGNER_AB+100]
        self.k.menge[self.v.id] = self.v
        self.c.x, self.c.z = self.v.x+6, self.v.z
        self.v.beitraege[str(self.c.id)] = 1
        self.tier = self.rufen(self.c)
        self.tier.x, self.tier.z = self.v.x+2, self.v.z

    def flaeche(self, *orte, name="kronenschlag"):
        """Flächen (Zeit, x, z, innen, außen) eines Angriffs, der jede Kennung höchstens einmal trifft."""
        wen = set()
        self.k.flaechen[self.v.id] = [(self.w.heute+t, x, z, innen, aussen, kampf.ANGRIFFE[name], wen) for t, x, z, innen, aussen in orte]
        return wen

    def test_trifft_das_tier_und_nur_wer_darin_steht(self):
        self.flaeche((0, self.v.x, self.v.z, 0., 3.))
        hp = self.c.hp
        with patch.object(self.t, "leiden", wraps=self.t.leiden) as leid:
            self.k.einschlaege(self.v)
        leid.assert_called_once_with(self.tier, self.v.wucht*kampf.ANGRIFFE["kronenschlag"].kraft, self.v)
        self.assertLess(self.tier.leben, 1.)
        self.assertEqual(self.c.hp, hp)

    def test_im_ring_steht_es_sicher(self):
        self.flaeche((0, self.v.x, self.v.z, 3., 8.))
        hp = self.c.hp
        self.k.einschlaege(self.v)
        self.assertEqual(self.tier.leben, 1.)
        self.assertLess(self.c.hp, hp)

    def test_ein_angriff_trifft_es_hoechstens_einmal(self):
        wen = self.flaeche((0, self.v.x, self.v.z, 0., 3.), (0, self.v.x+1, self.v.z, 0., 3.))
        with patch.object(self.t, "leiden", wraps=self.t.leiden) as leid:
            self.k.einschlaege(self.v)
        self.assertEqual(leid.call_count, 1)
        self.assertIn(self.tier.id, wen)

    def test_unbeteiligte_tiere_bleiben_heil(self):
        self.v.beitraege.clear()
        self.flaeche((0, self.v.x, self.v.z, 0., 9.))
        self.k.einschlaege(self.v)
        self.assertEqual(self.tier.leben, 1.)

    def test_weicht_aus_wer_haelt_spaeter(self):
        self.k.land = type("Frei", (), {"land":type("Feld", (), dict(gerade=lambda s, *a:True, gehe=lambda s, v, x, z:(x, z)))()})()
        def fort(weg, in_s):
            self.c.weg = weg
            self.tier.x, self.tier.z, self.tier.hieb = self.v.x+2, self.v.z, 5.
            self.flaeche((in_s, self.v.x, self.v.z, 0., 3.))
            return self.t.fliehen(self.c, self.tier, self.v, self.k, .1)
        self.assertTrue(fort(3, .7))
        self.assertEqual(self.tier.hieb, 0.)
        self.assertFalse(fort(1, .7))
        self.assertTrue(fort(1, .4))
        self.assertFalse(fort(3, 1.5))
        # Es kommt rechtzeitig heraus.
        self.c.weg = 3
        self.tier.x = self.v.x+2
        self.flaeche((.8, self.v.x, self.v.z, 0., 3.))
        for _ in range(7):
            self.t.fliehen(self.c, self.tier, self.v, self.k, .1)
            self.w.heute += .1
        self.assertGreater(math.dist((self.tier.x, self.tier.z), (self.v.x, self.v.z)), 3.)

    def test_ohne_freien_platz_kaempft_es_weiter(self):
        self.flaeche((.3, self.v.x, self.v.z, 0., 30.))
        self.assertFalse(self.t.fliehen(self.c, self.tier, self.v, self.k, .1))


class InDerMuehle(Mit, Muehlengrund):
    def kampf(self):
        l = self.hinein(self.tank, self.heiler)
        v = min(l.menge.values(), key=lambda v:v.z if v.stark==0 else 9e9)
        self.t.da.clear()
        t = None
        self.w.wege.vorrat.clear()
        self.tank.x, self.tank.z = v.x, v.z+1.5
        t = self.rufen(self.tank)
        v.hp = 9999
        self.tank.bereit = 0
        self.tu(self.tank, "schlag", ziel=v.id)
        return l, v, t

    def test_kommt_mit_kaempft_und_haelt(self):
        l, v, t = self.kampf()
        self.takt(4)
        self.assertTrue(l.innen(t))
        self.assertGreater(9999-v.hp, 0)
        self.assertEqual(set(v.beitraege)-{str(self.tank.id), str(self.heiler.id)}, set())
        self.assertIn(v.id, t.haelt)
        self.assertLess(t.leben, 1)

    def test_draussen_ist_es_wieder_bei_der_figur(self):
        l, v, t = self.kampf()
        self.takt(1)
        self.m.heraus(l, self.tank)
        self.takt(.2)
        self.assertLess(math.dist((t.x, t.z), (self.tank.x, self.tank.z)), 3)
        self.assertEqual(t.haelt, {})


if __name__ == "__main__":
    unittest.main()
