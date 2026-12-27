"""Hauptgeschichte: Reihenfolge, einmaliger Lohn, Leittiere, Tor, Herkunft, Missbrauch, Abbruch, Neustart, Gleichzeitigkeit.

Aufruf im Ordner Server: python -B -m unittest test_geschichte
"""
import json
import math
import pathlib
import tempfile
import unittest
import unittest.mock

import geschichte as g
from besitz import Buchung
from beute import XP
from geschichte import GLUT, KRONE, NEBEL, SCHRITTE
from kampf import ANGRIFFE, LEITTIERE
from kern import GEGNER_AB, Halt, START
from klassen import KLASSEN
from test_besitz import alles
from test_freunde import NAMEN, verbunden
from welt import Welt

WAECHTER = GEGNER_AB


class Grund(unittest.TestCase):
    def setUp(self):
        Welt.jetzt = 1_000_000
        self.w = Welt(":memory:", alles)
        self.g, self.k = self.w.geschichte, self.w.kampf
        self.k.beute.zufall = unittest.mock.Mock(random=lambda:1., choice=lambda a:a[0], choices=lambda a, w:[a[0]], sample=lambda a, n:list(a)[:n])
        self.a, self.b = self.neu("Amelie", 1), self.neu("Bela", 2)

    def tearDown(self):
        self.w.pause()

    def neu(self, name, herkunft=0, rolle="krieger"):
        h, self.ticket = self.w.neu(dict(typ="beitritt", version=1, name=name, rolle=rolle, form="w", herkunft=herkunft))
        h.getragen = 15
        return h

    def tu(self, h, typ, **f):
        return self.w.tun(h, dict(typ=typ, nr=h.nr+1, **f))

    def nein(self, grund, h, typ, **f):
        vor = self.w.buch.pruefsumme()
        with self.assertRaisesRegex(Halt, grund):
            self.tu(h, typ, **f)
        self.assertEqual(vor, self.w.buch.pruefsumme())
        self.assertFalse(self.w.gesperrt)

    def schritt(self, h, name, weg=0):
        q = SCHRITTE[name].wege[weg]
        h.x, h.z = q.x+1, q.z+1
        return self.tu(h, "geschichteTun", schritt=name, weg=weg)

    def fall(self, gegner, *wer):
        """Der Gegner fällt durch den letzten Treffer der ersten Figur."""
        v = self.k.leben[gegner]
        if v.hp==0:
            v.hp = v.art.hp
            self.k.menge[gegner] = v
        for h in wer:
            h.x, h.z = v.x+1, v.z
            h.hp, h.bereit = 100, 0.
            v.beitraege[str(h.id)] = 50
        self.k.treffen(wer[0], v, v.hp)
        self.w.heute += 5
        self.k.tick(.1)

    def namen(self, h):
        return set(self.g.getan(h.id))

    def durch(self, h, bis="flutglocke"):
        self.schritt(h, "ufer")
        for name, i in (("glutpanzer", GLUT), ("nebelfluegel", NEBEL), ("kronenhirsch", KRONE)):
            if name==bis: return
            self.fall(i, h)


class Tafel(unittest.TestCase):
    def test_tafel(self):
        d = json.loads((pathlib.Path(__file__).resolve().parent.parent/"StreamingAssets/Spielraum/Weg2.json").read_text(encoding="utf-8-sig"))
        self.assertEqual([a.name for a in LEITTIERE.values()], [b["name"] for b in d["bosses"]])
        for a, b in zip(LEITTIERE.values(), d["bosses"]):
            z = d["zones"][b["zone"]]
            self.assertLessEqual(math.dist((a.x, a.z), (z["x"], z["z"])), z["r"])
        stellen = {s["name"]:(s["x"], s["z"]) for s in d["shrines"]}
        for name, weg, stelle in (("ufer", 0, "Jägertasche"), ("flutglocke", 0, "Flutglocke"), ("asche.spur", 1, "Funkenamboss"), ("gezeiten.spur", 0, "Quellstein")):
            q = SCHRITTE[name].wege[weg]
            self.assertEqual((q.x, q.z), stellen[stelle])
        for n, s in SCHRITTE.items():
            self.assertTrue(set(s.nach)<=set(SCHRITTE), n)
            self.assertTrue(all(SCHRITTE[v].herkunft in (0, s.herkunft) for v in s.nach))


class Ablauf(Grund):
    def test_ganze_geschichte(self):
        h = self.a
        self.nein("So weit", h, "geschichteTun", schritt="flutglocke")
        self.durch(h)
        self.assertEqual(self.namen(h), {"ufer", "glutpanzer", "nebelfluegel", "kronenhirsch"})
        t = self.schritt(h, "flutglocke")
        self.assertIn("Dazu", t)
        db = self.w.buch.db
        self.assertEqual([tuple(r) for r in db.execute("SELECT besitzer,guete,ort FROM stueck")], [(h.id, 3, "tasche")])
        self.nein("schon getan", h, "geschichteTun", schritt="flutglocke")
        self.assertEqual(self.namen(self.b), set())

    def test_reihenfolge_zaehlt(self):
        h = self.a
        self.w.meldungen.clear()
        self.fall(GLUT, h)
        self.assertEqual(self.namen(h), set())
        self.assertTrue(any("erst nach: In der Schmiedewacht" in d.get("text", "") for _, d in self.w.meldungen))
        self.schritt(h, "ufer")
        self.fall(KRONE, h)
        self.assertEqual(self.namen(h), {"ufer"})
        self.fall(NEBEL, h); self.fall(GLUT, h); self.fall(KRONE, h)
        self.assertIn("kronenhirsch", self.namen(h))

    def test_gemeinsamer_sieg_jeder_nach_seinem_stand(self):
        self.schritt(self.a, "ufer")
        c = self.neu("Cora"); self.schritt(c, "ufer")
        self.fall(GLUT, self.a, self.b, c)
        self.assertIn("glutpanzer", self.namen(self.a)&self.namen(c))
        self.assertEqual(self.namen(self.b), set())
        xp = self.a.xp
        self.fall(GLUT, self.a)
        self.assertEqual(self.a.xp-xp, XP*3)     # Beim zweiten Mal nur noch die Beute der Jagd.

    def test_wer_die_verbindung_verliert_behaelt_den_sieg(self):
        self.schritt(self.b, "ufer")
        v = self.k.leben[GLUT]
        self.b.x, self.b.z = v.x+2, v.z
        v.beitraege[str(self.b.id)] = 60
        self.w.weg(self.b)
        self.fall(GLUT, self.a)
        self.assertIn("glutpanzer", self.namen(self.b))

    def test_volle_tasche(self):
        self.durch(self.a)
        self.a.beutel.clear(); self.a.beutel["holz"] = 72
        with self.w.buch.db:
            self.w.buch.db.executemany("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES('satz0_platz0',0,1,?,'tasche')", [(self.a.id,)]*60)
        self.assertIn("Post", self.schritt(self.a, "flutglocke"))


class Herkunft(Grund):
    def test_kampf_oder_amboss(self):
        for name, weg in (("Asta", 0), ("Alwin", 1)):
            h = self.neu(name, 1)
            self.schritt(h, "asche.ort")
            self.nein("So weit", h, "geschichteTun", schritt="asche.ende")
            if weg: self.schritt(h, "asche.spur", 1)
            else:
                self.nein("im Kampf", h, "geschichteTun", schritt="asche.spur", weg=0)
                self.fall(WAECHTER, h)
            xp = h.xp
            self.schritt(h, "asche.ende")
            self.assertEqual(h.xp-xp, g.NEBEN_EP)
            self.nein("schon getan", h, "geschichteTun", schritt="asche.spur", weg=1)

    def test_fremde_herkunft(self):
        self.nein("So weit", self.b, "geschichteTun", schritt="asche.ort")
        c = self.neu("Cora", 0)
        self.assertEqual(self.g.offen(c.id, 0), ["ufer"])

    def test_stueck_zeigen_und_trank_geben(self):
        self.schritt(self.b, "gezeiten.ort")
        self.nein("seltenes Stück", self.b, "geschichteTun", schritt="gezeiten.spur", weg=1)
        with self.w.buch.db:
            self.w.buch.db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES('satz0_platz0',2,1,?,'tasche')", (self.b.id,))
        self.schritt(self.b, "gezeiten.spur", 1)
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM stueck").fetchone()[0], 1)    # gezeigt, nicht abgegeben
        c = self.neu("Cora", 3)
        self.schritt(c, "hirten.ort")
        c.beutel["trank"] = 0
        self.nein("fehlt", c, "geschichteTun", schritt="hirten.spur", weg=1)
        c.beutel["trank"] = 2
        self.schritt(c, "hirten.spur", 1)
        self.assertEqual(c.beutel["trank"], 1)


class Tor(Grund):
    def test_tor(self):
        a, b = self.a, self.b
        a.x, a.z = g.TOR_SUED
        self.nein("stumm", a, "geschichteTor")
        self.durch(a, "kronenhirsch")
        self.nein("näher", a, "geschichteTor")
        a.x, a.z = g.TOR_SUED
        self.tu(a, "geschichteTor")
        self.assertEqual((a.x, a.z), g.TOR_NORD)
        self.tu(a, "geschichteTor")
        self.assertEqual((a.x, a.z), g.TOR_SUED)
        b.x, b.z = g.TOR_SUED
        self.nein("stumm", b, "geschichteTor")           # daneben stehen reicht nicht
        self.w.gruppen.partner.update({a.id:{b.id}, b.id:{a.id}})
        self.tu(b, "geschichteTor")
        self.assertEqual((b.x, b.z), g.TOR_NORD)

    def test_zurueck_darf_jeder(self):
        self.b.x, self.b.z = g.TOR_NORD
        self.tu(self.b, "geschichteTor")
        self.assertEqual((self.b.x, self.b.z), g.TOR_SUED)

    def test_nicht_im_kampf(self):
        self.b.x, self.b.z = g.TOR_NORD
        self.b.bereit = self.w.heute+5
        self.nein("Kampf", self.b, "geschichteTor")


class Leittiere(Grund):
    def test_bild_und_wiederkehr(self):
        v = self.k.leben[KRONE]
        self.assertEqual({k:v.figur()[k] for k in ("name", "maxhp", "tier", "art")}, dict(name="Kronenhirsch", maxhp=720, tier="kronenhirsch", art="gegner"))
        self.assertNotIn("tier", self.k.leben[WAECHTER].figur())
        self.fall(KRONE, self.a)
        self.assertEqual(v.hp, 0)
        self.w.zeit = v.zurueck_us
        self.k.tick(.1)
        self.assertEqual(v.hp, 720)

    def test_kein_ort_neben_einem_leittier(self):
        v = self.k.leben[GLUT]
        self.fall(GLUT, self.a)
        for d, nah in ((30, True), (60, False)):
            self.assertEqual(self.k.gefahram(unittest.mock.Mock(x=v.x-d, z=v.z-d/9)), nah)

    def gefahr(self, h, v, x, z):
        """Liegt der Punkt in einer angesagten Fläche, die h noch treffen kann?"""
        s = self.k.schlagziel.get(v.id)
        if s and s[1]==h.id and math.dist(s[2:], (x, z))<=v.art.radius+.15:
            return True
        return any(innen-.15<=math.dist((fx, fz), (x, z))<=aussen+.15 and h.id not in wen for _, fx, fz, innen, aussen, _, wen in self.k.flaechen.get(v.id, ()))

    def kampf(self, tier, rollen, sieht=lambda n:True, dauer=240, traenke=3):
        """Spielt einen Kampf mit echtem Lauftempo und 0,4 s Reaktionszeit. `sieht(n)` sagt, ob die n-te Ansage bemerkt wird."""
        v = self.k.leben[tier]
        v.hp, v.gegen, v.zurueck_us = v.art.hp, 1, 0
        v.beitraege.clear()
        self.k.menge[tier] = v
        for x in (self.k.schlagziel, self.k.flaechen, self.k.zug, self.k.hiebe, self.k.anlauf):
            x.clear()
        leute = []
        for n, rolle in enumerate(rollen):
            h = self.neu(f"Probe{chr(97+self.nr//26)}{chr(97+self.nr%26)}", 0, rolle)
            self.nr += 1
            w = n*2*math.pi/len(rollen)
            h.beutel["trank"] = traenke
            h.x, h.z = v.x+2.4*math.cos(w), v.z+2.4*math.sin(w)
            v.beitraege[str(h.id)] = 1
            leute.append(h)
        ab, tote, getrunken, ansage, bemerkt, reif = self.w.heute, 0, 0, None, {}, {}
        hoch = v.maxhp
        while v.hp and self.w.heute-ab<dauer:
            self.w.heute += .1
            jetzt = id(self.k.flaechen.get(tier)) if tier in self.k.flaechen else self.k.schlagziel.get(tier)
            kennung = self.k.hiebe.get(tier)
            for n, h in enumerate(leute):
                if math.dist((h.x, h.z), (v.x, v.z))>25:      # am Altar wieder aufgestanden
                    tote += 1
                    h.x, h.z = v.x+2.4, v.z
                    v.beitraege[str(h.id)] = 1
                if kennung!=reif.get(h.id, (None,))[0]:
                    reif[h.id] = kennung, self.w.heute+.4
                    bemerkt[h.id] = bemerkt.get(h.id, n)+1
                if jetzt and self.w.heute>=reif[h.id][1] and sieht(bemerkt[h.id]) and self.gefahr(h, v, h.x, h.z):
                    wege = [(r, h.x+r*math.cos(w*math.pi/8), h.z+r*math.sin(w*math.pi/8)) for r in (.6, 1.2, 1.8, 2.4, 3., 3.6, 4.2, 5., 6.) for w in range(16)]
                    frei = [q for q in wege if not self.gefahr(h, v, *q[1:]) and math.dist(q[1:], (v.x, v.z))<12]
                    if frei:
                        r, x, z = min(frei, key=lambda q:(q[0], math.dist(q[1:], (v.x, v.z))))
                        h.x, h.z = h.x+(x-h.x)*min(1, .45/r), h.z+(z-h.z)*min(1, .45/r)
                    continue
                if self.w.heute<h.bereit or h.id in self.k.anlauf:
                    continue
                if h.hp<=45 and h.beutel.get("trank", 0):
                    self.tu(h, "heilen")
                    getrunken += 1
                elif math.dist((h.x, h.z), (v.x, v.z))<=KLASSEN[h.rolle].weite+v.art.dick-.2:
                    self.tu(h, "schlag", ziel=tier)
                elif not self.gefahr(h, v, h.x+(v.x-h.x)*.15, h.z+(v.z-h.z)*.15):
                    d = math.dist((h.x, h.z), (v.x, v.z))
                    h.x, h.z = h.x+(v.x-h.x)*.45/d, h.z+(v.z-h.z)*.45/d
            self.k.tick(.1)
            hoch = max(hoch, v.maxhp)
        for h in leute:
            self.w.weg(h)
        return dict(sieg=v.hp==0, zeit=round(self.w.heute-ab), tote=tote, traenke=getrunken, maxhp=hoch)

    nr = 0

    def test_allein_zu_schaffen(self):
        """Jede Klasse besiegt jedes Leittier allein, wenn sie zwei von drei Ansagen bemerkt und ihre drei Tränke nutzt."""
        for tier in LEITTIERE:
            for rolle in KLASSEN:
                r = self.kampf(tier, [rolle], lambda n:n%3)
                self.assertTrue(r["sieg"] and not r["tote"], (tier, rolle, r))
        self.assertGreater(sum(self.kampf(KRONE, [r], lambda n:False)["tote"] for r in KLASSEN), 0)   # Stehen bleiben reicht nicht.

    def test_gruppe_kaempft_gleich_lang(self):
        for tier in LEITTIERE:
            allein = self.kampf(tier, ["krieger"], lambda n:n%3)
            for gruppe in (["krieger", "magie"], ["krieger", "magie", "bogen"], ["krieger", "magie", "bogen", "magie", "krieger"]):
                r = self.kampf(tier, gruppe, lambda n:n%3)
                self.assertTrue(r["sieg"], (tier, r))
                self.assertGreater(r["maxhp"], allein["maxhp"]*(1+.7*(len(gruppe)-1)))
                self.assertTrue(.7<r["zeit"]/allein["zeit"]<1.5, (tier, len(gruppe), allein, r))

    def bereit(self, tier, *wer):
        v = self.k.leben[tier]
        for n, h in enumerate(wer):
            h.x, h.z, h.hp = v.x+2+n, v.z, 100
            v.beitraege[str(h.id)] = 1
        return v

    def ansagen(self, tier, k, *wer):
        v = self.bereit(tier, *wer)
        self.w.meldungen.clear()
        dauer = self.k.ansagen(v, wer[0], k)
        self.k.hiebe[tier] = self.w.heute+99
        return v, dauer

    def warnungen(self, h):
        return [m for i, m in self.w.meldungen if i==h.id and m["typ"]=="warnung"]

    def test_folge_und_wut(self):
        v = self.bereit(GLUT, self.a)
        def folge():
            r = []
            while len(r)<10:
                self.a.hp = 100
                self.k.hiebe.pop(GLUT, None); self.k.flaechen.clear(); self.k.schlagziel.clear()
                self.k.tick(.1)
                r.append(self.k.flaechen[GLUT][0][5].name if GLUT in self.k.flaechen else "")
            return r
        self.assertEqual(folge(), ["", "", "Glutregen", "", "Panzersturm"]*2)
        v.hp = 200
        self.assertEqual(folge().count(""), 5)      # Unter halbem Leben ist es jeder zweite Angriff statt zwei von fünf.
        for art in LEITTIERE.values():
            self.assertTrue(set(art.folge+art.wild)-{""}<=set(ANGRIFFE))
        for a in ANGRIFFE.values():                 # Grenzen, in denen jedes Programm die Fläche zeigt (Spiel/Netzwarnung.cs)
            n = len(a.ringe) or a.zahl
            self.assertLess(a.zeit+a.abstand*(n-1), 4, a.name)
            self.assertLess(max([a.radius]+[r[1] for r in a.ringe]), 8, a.name)
            self.assertGreaterEqual(a.zeit, 1, a.name)

    def test_ring_schont_die_mitte(self):
        v, dauer = self.ansagen(NEBEL, "windauge", self.a, self.b)
        self.b.x = v.x+5
        self.w.heute += dauer-.1; self.k.tick(.1)
        self.assertEqual((self.a.hp, self.b.hp), (100, 100))
        self.w.heute += .2; self.k.tick(.1)
        self.assertEqual(self.a.hp, 100)
        self.assertLess(self.b.hp, 100)
        self.assertNotIn(NEBEL, self.k.flaechen)

    def test_ein_angriff_trifft_einmal(self):
        v, dauer = self.ansagen(KRONE, "dreiklang", self.a)
        for r in (1.5, 4., 6.5):                    # mitten hinein in jeden Ring
            self.a.x, self.a.z = v.x+r, v.z
            self.w.heute += .8 if r>1.5 else 1.45
            self.k.tick(.1)
        self.assertEqual(self.a.hp, 100-round(17*1.3))

    def test_ansage_an_alle_die_mitkaempfen(self):
        c = self.neu("Cara")
        v = self.k.leben[GLUT]
        c.x, c.z = v.x, v.z+2                       # steht daneben, kämpft nicht mit
        v, dauer = self.ansagen(GLUT, "glutregen", self.a, self.b)
        self.b.x += 4
        self.assertEqual([len(self.warnungen(h)) for h in (self.a, self.b, c)], [2, 2, 0])
        for h, x in ((self.a, v.x+2), (self.b, v.x+3)):
            w = self.warnungen(h)
            self.assertEqual((w[0]["x"], w[0]["radius"], w[0]["name"]), (round(x, 2), 2.4, "Glutregen"))   # die gefährlichste zuerst
            self.assertEqual({m["nr"] for m in w}, {0, 1})
        self.w.heute += dauer+.1; self.k.tick(.1)
        self.assertEqual((c.hp, self.b.hp), (100, 100))
        self.assertLess(self.a.hp, 100)

    def test_unterbrechen_hebt_alle_flaechen_auf(self):
        v, dauer = self.ansagen(GLUT, "panzersturm", self.a, self.b)
        self.w.meldungen.clear()
        self.assertTrue(self.k.brechen(v))
        self.assertEqual({i for i, m in self.w.meldungen if m["typ"]=="unterbrochen"}, {self.a.id, self.b.id})
        self.w.heute += dauer+.1; self.k.tick(.1)
        self.assertEqual(self.a.hp, 100)
        self.assertFalse(self.k.brechen(v))

    def test_kraft_folgt_der_gruppe(self):
        v = self.bereit(KRONE, self.a)
        v.hp = 360
        def messen():
            self.k.messen = 0.; self.k.hiebe[KRONE] = self.w.heute+99
            self.k.tick(.1)
            return v.maxhp, v.hp, round(v.wucht, 2)
        self.assertEqual(messen(), (720, 360, 17))
        self.bereit(KRONE, self.a, self.b)
        self.assertEqual(messen(), (1296, 648, 18.02))
        self.assertEqual(v.figur()["maxhp"], 1296)
        for _ in range(5):                          # Kommen und Gehen macht das Tier weder schwächer noch stärker.
            self.b.x += 60
            self.assertEqual(messen(), (720, 360, 17))
            self.b.x -= 60
            self.assertEqual(messen(), (1296, 648, 18.02))
        self.b.hp = 0
        self.assertEqual(messen()[0], 720)
        self.b.hp = 100
        messen()
        with self.w.buch.db: self.k.sichern()
        self.assertEqual(self.w.buch.grund("gegner", type(v))[KRONE].maxhp, 1296)
        self.k.treffen(self.a, v, v.hp)
        self.w.zeit = v.zurueck_us; self.k.tick(.1)
        self.assertEqual((v.hp, v.maxhp), (720, 720))

    def test_gewoehnliche_gegner_bleiben_wie_sie_waren(self):
        v = self.bereit(WAECHTER, self.a, self.b)
        self.k.tick(.1)
        self.assertEqual((v.maxhp, v.wucht, self.k.flaechen), (122, 9, {}))

    def test_gespielter_kampf(self):
        h, v = self.a, self.k.leben[GLUT]
        self.schritt(h, "ufer")
        h.x, h.z = v.x+2, v.z
        for _ in range(3000):
            self.w.heute += .1
            if v.hp==0: break
            if self.gefahr(h, v, h.x, h.z):         # dem Bereich entkommen, bevor der Schlag fällt
                h.x, h.z = next((v.x+r*math.cos(w), v.z+r*math.sin(w)) for r in (2, 2.4, 3, 4, 6, 9) for w in (q*.4 for q in range(16))
                                if not self.gefahr(h, v, v.x+r*math.cos(w), v.z+r*math.sin(w)))
            elif math.dist((h.x, h.z), (v.x, v.z))>2.5:
                h.x, h.z = v.x+2, v.z
            elif self.w.heute>=h.bereit and h.id not in self.k.anlauf:
                self.tu(h, "schlag", ziel=v.id)
            self.k.tick(.1)
        self.assertEqual((v.hp, h.hp), (0, 100))
        self.assertIn("glutpanzer", self.namen(h))


class Sicher(Grund):
    def test_unsinn(self):
        for f in (dict(schritt="nix"), dict(schritt=None), dict(schritt=["ufer"]), dict(schritt="ufer", weg=1), dict(schritt="ufer", weg=-1),
                  dict(schritt="ufer", weg=True), dict(schritt="ufer", weg="0"), dict()):
            self.nein("", self.a, "geschichteTun", **f)
        self.a.x, self.a.z = 60, 60
        self.nein("näher", self.a, "geschichteTun", schritt="ufer")
        with self.assertRaises(Halt):
            self.tu(self.a, "geschichteTun", schritt="ufer", fertig=True)

    def test_doppelklick(self):
        q = SCHRITTE["ufer"].wege[0]
        self.a.x, self.a.z = q.x, q.z
        d = dict(typ="geschichteTun", nr=self.a.nr+1, schritt="ufer")
        self.assertEqual(self.w.tun(self.a, dict(d)), self.w.tun(self.a, dict(d)))
        self.assertEqual(self.a.xp, g.NEBEN_EP//3)

    def test_abbruch(self):
        self.durch(self.a)
        q = SCHRITTE["flutglocke"].wege[0]
        self.a.x, self.a.z = q.x, q.z
        vor, xp = self.w.buch.pruefsumme(), self.a.xp
        with unittest.mock.patch.object(Buchung, "beleg", side_effect=RuntimeError("Strom weg")), self.assertRaises(RuntimeError):
            self.tu(self.a, "geschichteTun", schritt="flutglocke")
        self.assertEqual((vor, xp), (self.w.buch.pruefsumme(), self.a.xp))
        self.assertNotIn("flutglocke", self.namen(self.a))

    def test_abbruch_beim_sieg_haelt_die_welt_an(self):
        self.schritt(self.a, "ufer")
        with unittest.mock.patch.object(self.g, "sieg", side_effect=RuntimeError("Strom weg")), self.assertRaises(RuntimeError):
            self.fall(GLUT, self.a)
        self.assertTrue(self.w.gesperrt)
        self.assertEqual(self.namen(self.a), {"ufer"})
        self.w.gesperrt = False

    def test_nur_die_eigene_geschichte(self):
        self.w.meldungen.clear()
        self.schritt(self.a, "ufer")
        m = [(i, d) for i, d in self.w.meldungen if d["typ"]=="geschichte"]
        self.assertEqual([(i, d["neu"]) for i, d in m], [(self.a.id, "ufer")])
        schritte = {s["id"]:s for s in m[0][1]["schritte"]}
        self.assertEqual({n:s["stand"] for n, s in schritte.items()}, {"ufer":"fertig", "glutpanzer":"offen", "nebelfluegel":"offen", "asche.ort":"offen"})
        self.assertEqual(schritte["glutpanzer"]["wege"][0]["name"], "Glutpanzer")
        self.assertNotIn("Kronenhirsch", str(m))        # Späteres verrät die Nachricht nicht.

    def test_neustart(self):
        self.w.pause()
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as ordner:
            datei = str(pathlib.Path(ordner)/"welt.db")
            self.w = Welt(datei, alles); self.g, self.k = self.w.geschichte, self.w.kampf
            h = self.neu("Amelie", 1)
            self.schritt(h, "ufer"); self.fall(GLUT, h)
            stand, i = self.namen(h), h.id
            self.w.pause()
            self.w = Welt(datei, alles); self.g = self.w.geschichte
            self.assertEqual(set(self.g.getan(i)), stand)
            self.assertEqual(self.w.kampf.leben[GLUT].hp, 0)
            self.w.pause()
        self.w = Welt(":memory:", alles)

    def test_alte_welt_bekommt_die_leittiere(self):
        self.w.pause()
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as ordner:
            datei = str(pathlib.Path(ordner)/"welt.db")
            self.w = Welt(datei, alles)
            with self.w.buch.db:
                self.w.buch.db.execute("DELETE FROM gegner WHERE id>=?", (GEGNER_AB+100,))
                self.w.buch.db.execute("DROP TABLE geschichte")
            self.w.kampf.leben = {i:v for i, v in self.w.kampf.leben.items() if i<GEGNER_AB+100}
            self.w.buch.db.close()
            self.w = Welt(datei, alles)
            self.assertEqual([self.w.kampf.leben[i].hp for i in LEITTIERE], [a.hp for a in LEITTIERE.values()])
            self.w.pause()
        self.w = Welt(":memory:", alles)


class Verbindungen(Grund):
    def test_viele_zugleich(self):
        async def einer(tu, bis, name, i):
            h = self.w.held[i]
            q = SCHRITTE["ufer"].wege[0]
            h.x, h.z = q.x, q.z
            r = [(await tu("geschichteTun", schritt="ufer"))["typ"] for _ in range(3)]
            return r, h.xp, len(self.g.getan(i))
        for r in verbunden(self.w, NAMEN, einer):
            self.assertEqual(r, (["ok", "fehler", "fehler"], g.NEBEN_EP//3, 1))


if __name__ == "__main__":
    unittest.main()
