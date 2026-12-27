"""O41: vom Lager einer Person bis zur Stadt. Rechte, Eigenheime, Zuzug, Werkstätten, neue Bauplätze, Leitungswechsel.

Aufruf im Ordner Server: python -B -m unittest test_eigenes_dorf
"""
import json
import math
import unittest
from unittest.mock import patch

import test_weltzustand
from kern import Halt, START
from orte import KOSTEN, Ort
from ortsregeln import DIENSTE, FORT, FRIST, einwohner
from test_weltzustand import regeln
from welt import Welt

X, Z = -60., -40.


class Dorf(unittest.TestCase):
    neu, erneut, tun, schritt = (getattr(test_weltzustand.Weltzustand, n) for n in ("neu", "erneut", "tun", "schritt"))

    def setUp(self):
        self.w = Welt(":memory:", regeln)
        self.w.land.beitritt = lambda h:None          # Die Plätze am Altar prüft test_rueckkehr.
        self.tickets, self.leute = {}, []
        for n in ("Amelie", "Bela", "Cora", "Dorin", "Edwin"):
            h, self.tickets[n] = self.neu(n, "krieger")
            h.x, h.z = X, Z
            h.gold = 200
            self.leute.append(h)
        self.a, self.b, self.c, self.d, self.e = self.leute
        self.tun(self.a, "gruenden", name="Neuhain")
        self.o = self.w.land.orte[1]

    def tearDown(self):
        self.w.pause()

    def laufen(self, sekunden):
        for _ in range(round(sekunden)):
            self.schritt(1.)

    def nein(self, grund, h, typ, **f):
        vor = self.w.buch.pruefsumme()
        with self.assertRaisesRegex(Halt, grund):
            self.tun(h, typ, **f)
        self.assertEqual(vor, self.w.buch.pruefsumme())
        self.assertFalse(self.w.gesperrt)

    def dazu(self, *leute, von=None):
        for h in leute:
            self.tun(von or self.a, "einladen", ziel=h.id)
            self.tun(h, "beitreten", ort=1)

    def siedlung(self):
        self.dazu(self.b, self.c)
        self.o.kasse.update(holz=60, stein=40, korn=60, gold=300)

    def setze(self, *namen):
        for n in namen:
            p = next(p for p in self.o.plaetze if p["id"] not in {b["platz"] for b in self.o.bauten})
            self.o.bauten.append(dict(platz=p["id"], bau=n, auto=False))
            self.w.land.land.haus(p, n)

    def summe(self):
        self.w.sichern()
        return dict(self.w.buch.besitzsummen())

    def test_lager_allein(self):
        o = self.o
        s = self.w.land.standort(o)
        self.assertEqual((o.lager, s["rang"], s["naechsterRang"], s["rangFehlt"]), (True, "lager", "siedlung", ["Noch 2 Spieler bis zur Siedlung"]))
        o.kasse.update(holz=30, stein=30, korn=60, gold=100)
        for bau in ("haus", "werkstatt", "markt"):
            self.nein("Ab 3 Spielern", self.a, "bauen", bau=bau)
        for bau in ("brunnen", "hof"):
            self.tun(self.a, "bauen", bau=bau)
            self.laufen(35)
        self.tun(self.a, "heimbau", stil=1, dach=2, farbe=5)
        self.laufen(400)
        self.assertEqual([b["bau"] for b in o.bauten], ["brunnen", "hof", "heim"])
        self.assertEqual((o.bewohner, o.zug, o.baustelle), ([], {}, {}))   # Niemand zieht in ein Lager.

    def test_ab_drei_spielern_ziehen_bewohner_zu(self):
        o = self.o
        self.dazu(self.b)
        self.assertTrue(o.lager)
        self.dazu(self.c)
        self.assertFalse(o.lager)
        o.kasse.update(holz=30, stein=20, korn=40, gold=60)
        self.setze("brunnen", "hof")
        self.laufen(120)
        self.assertGreaterEqual(o.zahl("haus"), 1)      # Haus und Zuzug kommen von selbst.
        self.assertGreaterEqual(len(o.bewohner), 1)
        for h in (self.b, self.c):                       # Wer geht, macht aus der Siedlung kein Lager.
            self.tun(h, "ortVerlassen")
        self.assertFalse(o.lager)

    def test_alte_orte_bleiben_siedlung(self):
        alt = json.loads(json.dumps(dict(id=2, name="Alt", leitung=self.b.id, x=0., z=0., gruppe=[self.b.id], plaetze=[], stufe=1, bewohner=[])))
        o = Ort(**alt)
        self.assertEqual((o.lager, o.weite, o.gestoppt), (False, 19., []))

    def test_rechte(self):
        a, b, c, d = self.a, self.b, self.c, self.d
        self.siedlung()
        o = self.o
        self.nein("Bauleute", b, "bauen", bau="haus")
        self.nein("Verwaltung", b, "einladen", ziel=d.id)
        self.nein("fehlt dir das Recht", b, "ortRang", figur=c.id, rang="bau")
        self.nein("fehlt dir das Recht", b, "anwerben", beruf="Müller")
        self.nein("eigenen Rang", a, "ortRang", figur=a.id, rang="bau")
        self.nein("Diesen Rang gibt es nicht", a, "ortRang", figur=b.id, rang="koenig")
        self.nein("gehört nicht zum Ort", a, "ortRang", figur=d.id, rang="bau")
        self.nein("keinem Ort", d, "ortRang", figur=b.id, rang="bau")
        self.tun(a, "ortRang", figur=b.id, rang="bau")
        self.tun(b, "bauen", bau="brunnen")
        self.tun(b, "baustopp")
        self.nein("Verwaltung", b, "einladen", ziel=d.id)
        self.tun(a, "ortRang", figur=b.id, rang="verwalter")
        self.dazu(d, von=b)
        self.tun(b, "ortRang", figur=c.id, rang="bau")
        self.nein("fehlt dir das Recht", b, "ortRang", figur=c.id, rang="verwalter")
        self.nein("fehlt dir das Recht", b, "ortRang", figur=a.id, rang="bau")
        self.nein("fehlt dir das Recht", b, "ortEntlassen", figur=a.id)
        self.nein("fehlt dir das Recht", c, "ortEntlassen", figur=d.id)
        self.nein("Übergib zuerst", a, "ortVerlassen")
        self.tun(a, "ortRang", figur=b.id, rang="leitung")
        self.assertEqual((o.leitung, o.rechte), (b.id, {str(a.id):"verwalter", str(c.id):"bau"}))
        self.tun(a, "ortVerlassen")
        self.assertEqual((a.ort, o.gruppe), (0, [b.id, c.id, d.id]))

    def test_abgemeldete_entlassen(self):
        self.siedlung()
        self.w.weg(self.c)
        self.tun(self.a, "ortEntlassen", figur=self.c.id)
        c = self.erneut(self.tickets["Cora"])
        self.assertEqual((c.ort, self.o.gruppe), (0, [self.a.id, self.b.id]))

    def test_eigenes_haus(self):
        a, b, o = self.a, self.b, self.o
        self.siedlung()
        vor, summe = (b.gold, b.beutel["holz"], b.beutel["stein"], dict(o.kasse)), self.summe()
        self.nein("ganze Zahl|gültig|Zahl|Wert", b, "heimbau", stil=9, dach=0, farbe=0)
        self.tun(b, "heimbau", stil=1, dach=2, farbe=3)
        self.assertEqual((b.gold, b.beutel["holz"], b.beutel["stein"], o.kasse), (vor[0]-10, vor[1]-4, vor[2]-2, vor[3]))  # aus der eigenen Tasche
        self.assertEqual(self.summe(), summe)
        self.nein("Nur wer es baut", a, "baustopp")
        self.tun(b, "baustopp")
        self.assertEqual((b.gold, b.beutel["holz"], b.beutel["stein"], o.kasse), vor)
        self.assertEqual(self.summe(), summe)
        self.tun(b, "heimbau", stil=1, dach=2, farbe=3)
        self.laufen(40)
        h, = (x for x in o.bauten if x["bau"]=="heim")
        self.assertEqual((h["held"], h["stufe"], h["stil"]), (b.id, 1, dict(stil=1, dach=2, farbe=3)))
        self.assertEqual(einwohner(o), 1+len(o.bewohner))
        self.nein("steht hier schon", b, "heimbau", stil=0, dach=0, farbe=0)
        b.beutel.update(holz=20, stein=12)
        for stufe in (2, 3):
            n = len(o.bauten)
            while o.baustelle:
                self.laufen(5)
            self.tun(b, "heimAusbau")
            self.laufen(40)
            self.assertEqual(h["stufe"], stufe)
        self.nein("Größer", b, "heimAusbau")
        self.assertEqual(sum(len(v) for v in self.w.land.land.bauten.values() if any(p["id"]==h["platz"] for p, _ in v))>0, True)
        self.tun(a, "ortEntlassen", figur=b.id)          # Das Haus bleibt trotzdem seins.
        self.assertEqual([x["held"] for x in o.bauten if x["bau"]=="heim"], [b.id])

    def test_eigenheime_lassen_platz_fuer_das_noetige(self):
        self.siedlung()
        n = len(self.o.plaetze)
        self.setze(*["heim"]*(n-3))
        for b in self.o.bauten: b["held"] = 0
        self.nein("letzten Plätze", self.a, "heimbau", stil=0, dach=0, farbe=0)

    def test_fuenf_eigenheime_versperren_den_aufstieg_nicht(self):
        self.siedlung()
        self.dazu(self.d, self.e)
        for h in self.leute:
            while self.o.baustelle:
                self.laufen(5)
            self.tun(h, "heimbau", stil=0, dach=0, farbe=0)
        self.laufen(40)
        for bau in ("brunnen", "hof"):
            while self.o.baustelle:
                self.laufen(5)
            self.tun(self.a, "bauen", bau=bau)
        self.o.kasse.update(holz=40, korn=90, gold=200)
        self.laufen(180*5)
        self.assertGreaterEqual(self.o.stufe, 1)
        self.assertGreater(len(self.o.plaetze), 10)

    def test_anwerben(self):
        self.siedlung()
        self.setze("brunnen", "werkstatt", "hof", "haus")
        self.nein("Beruf gibt es nicht", self.a, "anwerben", beruf="Kaiser")
        self.tun(self.a, "anwerben", beruf="Müller")
        self.laufen(20)
        self.assertTrue([*self.o.bewohner, self.o.zug][0]["name"].endswith("Müller"))
        self.assertEqual(self.o.sucht, "")

    def test_lager_abbrechen_gibt_alles_zurueck(self):
        a, o = self.a, self.o
        self.tun(a, "lagern", ware="holz", menge=9)
        self.tun(a, "lagern", ware="stein", menge=4)
        self.tun(a, "lagern", ware="gold", menge=30)
        self.tun(a, "bauen", bau="brunnen")
        self.nein("Stoppe zuerst", a, "ortVerlassen")
        self.laufen(40)
        self.assertEqual(o.zahl("brunnen"), 1)
        vor = self.summe()
        self.tun(a, "ortVerlassen")
        self.assertEqual((self.summe(), a.ort, self.w.land.orte, self.w.land.land.bauten), (vor, 0, {}, {}))
        s = self.w.welt_sichern()
        self.w.pause()
        self.w = Welt(":memory:", regeln, s)
        self.assertEqual(self.w.land.orte, {})

    def test_bewohner_bauen_werkstaetten_und_die_leitung_kann_stoppen(self):
        self.siedlung()
        o = self.o
        self.setze("brunnen", "hof", "haus")
        self.laufen(180)
        self.assertEqual(len(o.bewohner), 2)
        self.assertEqual(o.wunsch["bau"], "werkstatt")
        self.assertEqual(o.zahl("werkstatt"), 0)          # Erst sagen sie es, dann bauen sie.
        while not (o.baustelle and o.baustelle["bau"]=="werkstatt"):
            self.laufen(2)
            self.assertLess(o.tag, 5)
        self.tun(self.a, "baustopp")
        self.laufen(400)
        self.assertEqual((o.zahl("werkstatt"), o.gestoppt), (0, ["werkstatt"]))
        self.tun(self.a, "bauen", bau="werkstatt")
        self.assertEqual(o.gestoppt, [])

    def belegen(self, *bauten):
        """Bauten samt voller Belegschaft, ohne Zuzug und Wege."""
        self.setze(*bauten)
        o = self.o
        o.bewohner = [dict(name=j+" · "+j, form="w", bett=0, job=n, x=o.x, z=o.z, weg=0) for n, j in o.stellen()]
        return o

    def tage(self, n):
        for _ in range(n): self.w.land.tag(self.o)

    def test_imker_und_gerber_arbeiten(self):
        self.siedlung()
        o = self.belegen("imkerei", "gerberei", "werkstatt")
        o.kasse.update(holz=10, stein=0, korn=90, gold=0, fell=2); o.tag = 1
        self.tage(1)
        # Zwei Gerber: zwei Felle und zwei Holz geben vier Leder, eines davon braucht gleich die Schmiedin, der Tischler eine Kerze.
        self.assertEqual((o.kasse["fell"], o.kammer["honig"], o.kammer["wachs"], o.kammer["leder"]), (1, 3, 1, 3))
        self.assertEqual((o.kasse["holz"], o.kasse["stein"], o.verbraucht["fell"]), (10-2+3, 2, 2))
        self.tage(40)
        self.assertLessEqual(max(o.kammer.values()), 20)
        self.assertEqual({m["ware"] for m in self.w.land.standort(o)["kammer"]}, {"honig", "wachs", "leder"})
        self.w.sichern(); s = self.w.welt_sichern(); kammer = dict(o.kammer)
        self.w.pause(); self.w = Welt(":memory:", regeln, s)
        self.assertEqual(self.w.land.orte[1].kammer, kammer)

    def test_honig_hilft_bei_knappem_korn(self):
        self.siedlung()
        o = self.belegen("werkstatt", "imkerei")
        o.kasse.update(korn=1, holz=0); o.kammer["honig"] = 5
        self.tage(1)
        self.assertEqual((o.kasse["korn"], o.kasse["holz"]), (0, 3))      # Satt, also wird gearbeitet, eine Kerze hilft dem Tischler.
        self.assertEqual(o.kammer["honig"], 5-3+3)

    def test_winter_ohne_honig(self):
        self.siedlung()
        o = self.belegen("imkerei")
        with patch("lieferketten.jahreszeit", return_value=3):
            self.tage(3)
            self.assertEqual(o.kammer.get("honig", 0), 0)
            self.assertIn("Winter", self.w.land.standort(o)["mangel"])

    def test_ort_kauft_haeute(self):
        self.siedlung()
        o = self.belegen("gerberei")
        o.kasse.update(fell=0, gold=30)
        self.assertIn("sucht Häute", self.w.land.standort(o)["mangel"])
        self.b.beutel["fell"] = 6
        gold, vor = self.b.gold, self.summe()
        self.tun(self.b, "lagern", ware="fell", menge=5)                  # Vier braucht der Ort, für zwei reicht das Geld.
        self.assertEqual((self.b.gold-gold, o.kasse["gold"], o.kasse["fell"]), (24, 6, 5))
        self.assertEqual(self.summe(), vor)
        o.kasse["gold"] = 100; self.tun(self.b, "lagern", ware="fell", menge=1)
        self.assertEqual(o.kasse["gold"], 100)                            # Mehr als nötig ist ein Geschenk.

    def test_alte_orte_kennen_haeute(self):
        o = Ort(id=2, name="Alt", leitung=1, x=0., z=0., gruppe=[1], plaetze=[], kasse=dict(holz=1, stein=0, korn=0, gold=0), verbraucht=dict(holz=0, stein=0, korn=0))
        self.assertEqual((o.kasse["fell"], o.verbraucht["fell"], o.kammer), (0, 0, {}))

    def test_bewohner_wuenschen_imkerei_und_gerberei(self):
        self.siedlung()
        o = self.o
        self.setze("brunnen", "hof", "hof", "werkstatt", "markt")
        for bau in ("imkerei", "gerberei"):
            with patch.object(self.w.land, "passt", return_value=True), patch("ortsregeln.fehlend", return_value=[]):
                self.assertEqual(self.w.land.wunschbau(o), bau)
            self.tun(self.a, "bauen", bau=bau)
            self.laufen(60)
            self.assertEqual(o.zahl(bau), 1)
        self.assertIn("bereits vorhanden", self.w.land.baubar(o, "imkerei"))

    def test_vom_lager_zur_stadt_ohne_spieler(self):
        """Nach dem Anfang meldet sich niemand mehr an. Der Ort wächst mit eigener Arbeit weiter, wenn genug Vorrat da ist."""
        self.siedlung()
        o = self.o
        self.setze("brunnen", "hof", "haus")
        for h in list(self.leute):
            self.w.weg(h)
        verlauf, vor = {}, self.summe()["gold"]
        o.kasse["gold"] = 300
        for tag in range(60):
            self.w.tick(180., self.w.heute+180)
            verlauf.setdefault(o.stufe, tag+1)
            for p in o.plaetze:
                self.assertTrue(o.offen(self.w.land.land, p), p)
        self.assertEqual(o.stufe, 3, (verlauf, len(o.bewohner), o.kasse, o.notiz, self.w.land.rang(o), len(o.plaetze), [b["bau"] for b in o.bauten]))
        self.assertTrue(all(o.zahl(k) for r in DIENSTE for k in r))
        self.assertEqual((o.zahl("imkerei"), o.zahl("gerberei")), (1, 1))
        self.assertEqual(self.summe()["gold"], vor)       # Der Baulohn läuft im Kreis, es entsteht keine Münze.
        self.assertEqual(len({q["name"] for q in o.bewohner}), len(o.bewohner))
        self.assertEqual(len({q["bett"] for q in o.bewohner}), len(o.bewohner))
        print("\nStufe -> Tag", verlauf, "Bewohner", len(o.bewohner), "Plätze", len(o.plaetze), "Weite", o.weite, o.kasse, "Lohn", o.lohn, o.kammer)

    def test_enger_ort_stockt_auf_und_wird_stadt(self):
        """Auf der echten Karte finden viele Orte nur 13 bis 19 Plätze. Auch dort muss die Stadt erreichbar sein."""
        for plaetze in (13, 16):
            with self.subTest(plaetze=plaetze), patch("ortsregeln.PLAETZE", (0, plaetze, plaetze)):
                self.w.pause()
                self.setUp()
                self.siedlung()
                o = self.o
                self.setze("brunnen", "hof")
                vor = self.summe()["gold"]
                for _ in range(60):
                    self.w.tick(180., self.w.heute+180)
                stand = (len(o.bewohner), o.kasse, o.notiz, self.w.land.rang(o), [(b["bau"], b.get("stufe", 1)) for b in o.bauten])
                self.assertEqual((o.stufe, len(o.plaetze)), (3, plaetze), stand)
                self.assertEqual(self.summe()["gold"], vor)
                self.assertTrue(any(b.get("stufe", 1)==2 for b in o.bauten if b["bau"]=="haus"))
                self.assertEqual(len({b["platz"] for b in o.bauten}), len(o.bauten))
                for liste in ("bett", "job"):
                    self.assertEqual(len({q[liste] for q in o.bewohner}), len(o.bewohner))
                orte = {tuple(self.w.land.land.innen(o.platz(n//10), n)) for n in o.betten()}
                self.assertEqual(len(orte), len(o.betten()))       # Niemand schläft auf dem Platz eines anderen.
                self.assertTrue(all(self.w.land.land.fuss(*p) for p in orte))

    def test_sehr_enger_ort_wird_wenigstens_markt(self):
        with patch("ortsregeln.PLAETZE", (0, 0, 0)):
            self.siedlung()
            self.setze("brunnen", "hof")
            for _ in range(40):
                self.w.tick(180., self.w.heute+180)
            self.assertEqual((self.o.stufe, len(self.o.plaetze)), (2, 10), self.w.land.rang(self.o))

    def test_neue_bauplaetze(self):
        self.siedlung()
        o, land = self.o, self.w.land.land
        o.stufe = 1
        self.w.land.erweitern(o)
        self.assertEqual(len(o.plaetze), 18)
        o.stufe = 2
        self.w.land.erweitern(o)
        self.assertEqual((len(o.plaetze), [p["id"] for p in o.plaetze]), (28, list(range(1, 29))))
        self.setze(*["haus"]*28)
        for i, p in enumerate(o.plaetze):
            self.assertTrue(o.offen(land, p), p)          # Auch voll bebaut kommt man vom Platz zu jeder Tür.
            self.assertLessEqual(math.hypot(p["x"]-o.x, p["z"]-o.z), o.weite)
            for q in o.plaetze[:i]:
                self.assertGreater(max(abs(p["x"]-q["x"]), abs(p["z"]-q["z"])), 5.5)
        n = len(o.plaetze)
        o.stufe = 1
        self.w.land.erweitern(o)                          # Abstieg nimmt nichts weg, Wiederaufstieg gibt nichts doppelt.
        o.stufe = 2
        self.w.land.erweitern(o)
        self.assertEqual(len(o.plaetze), n)
        self.d.x, self.d.z = o.x+o.weite+10, o.z
        self.nein("Mehr Abstand", self.d, "gruenden", name="Dicht")

    def test_leitungswechsel_nach_langer_abwesenheit(self):
        self.siedlung()
        land, o = self.w.land, self.o
        self.tun(self.a, "ortRang", figur=self.c.id, rang="bau")
        self.w.weg(self.a)
        a = self.a.id
        def tag(us):
            self.w.zeit += us
            o.zeit = self.w.zeit
            land.tag(o)
        tag(FORT-1000)
        self.assertEqual(o.wechsel, {})
        tag(2000)
        self.assertEqual((o.leitung, o.wechsel["an"]), (a, self.c.id))   # Bauleute vor Bewohnern
        s = land.standort(o)
        self.assertEqual((s["neueLeitung"], s["neueLeitungTage"]), ("Cora", 7))
        self.a = self.erneut(self.tickets["Amelie"])                     # Rückkehr hebt die Ankündigung auf.
        tag(1000)
        self.assertEqual((o.leitung, o.wechsel), (a, {}))
        self.w.weg(self.a)
        tag(FORT)
        tag(FRIST)
        self.assertEqual((o.leitung, o.rechte), (self.c.id, {str(a):"verwalter"}))
        self.assertIn(a, o.gruppe)

    def test_neustart_mitten_im_eigenheim(self):
        self.siedlung()
        self.tun(self.b, "heimbau", stil=2, dach=1, farbe=4)
        self.laufen(10)
        s = self.w.welt_sichern()
        self.w.pause()
        self.w = Welt(":memory:", regeln, s)
        self.o = self.w.land.orte[1]
        self.laufen(40)
        self.assertEqual([b["bau"] for b in self.o.bauten], ["heim"])
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM begleitung WHERE art='auftrag'").fetchone()[0], 0)


if __name__ == "__main__":
    unittest.main()
