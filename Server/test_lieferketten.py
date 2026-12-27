"""Lieferketten für alle: gesundes Dorf, Störung und Folge, Auftrag, Lohn, Missbrauch, Abbruch, Neustart, Gleichzeitigkeit.

Aufruf im Ordner Server: python -B -m unittest test_lieferketten
"""
import asyncio
import pathlib
import random
import re
import tempfile
import unittest
import unittest.mock

import lieferketten as lk
from besitz import Buchung
from beute import AUFTRAG_EP
from kern import Halt, WAREN, ladung
from lieferketten import BETRIEBE, FUHREN, KASSE, NOT, STOERUNGEN, STUNDE, TREUHAND
from test_besitz import alles
from test_freunde import NAMEN, verbunden
from welt import Welt


class Tafeln(unittest.TestCase):
    def test_tafeln_passen_zusammen(self):
        for von, ware, an, soll, n, wege in FUHREN:
            self.assertTrue(ware==BETRIEBE[von].gibt[0] or ware in BETRIEBE[von].dazu or (von, ware)==("forst", "fell"))
            self.assertTrue(ware in BETRIEBE[an].braucht or ware in BETRIEBE[an].hilft or ware=="werkzeug" and BETRIEBE[an].werkzeug)
            self.assertTrue(set(wege)<=set(STOERUNGEN))
        for o, b in BETRIEBE.items():
            for x in b.braucht:
                self.assertTrue(any(f[1:3]==(x, o) for f in FUHREN), (o, x))
                self.assertIn(x, b.vorrat)
            self.assertTrue(not b.geraet or b.geraet in STOERUNGEN)
        for ort, ware, genug, menge in NOT:
            self.assertTrue(any(f[1:3]==(ware, ort) for f in FUHREN), (ort, ware))   # Von dort holen es auch die Dorfleute.
            self.assertEqual(BETRIEBE[ort].braucht[ware], genug)
        self.assertEqual([x for _, x, _, _ in NOT if x not in WAREN], ["mehl", "rinde"])
        self.assertTrue(all(s.material[0] in WAREN for s in STOERUNGEN.values()))

    def test_grundpreise_wie_im_spiel(self):
        s = (pathlib.Path(__file__).resolve().parent.parent/"Spiel"/"Warenbuch.cs").read_text(encoding="utf-8")
        for ware, n in lk.BASIS.items():
            name = {"korn":"getreide", "erz":"eisenerz", "kohle":"holzkohle"}.get(ware, ware)
            self.assertEqual(int(re.search(rf'"{name}\|[^|]+\|(\d+)\|', s)[1]), n, ware)


    def quelle(self, name):
        return (pathlib.Path(__file__).resolve().parent.parent/"Spiel"/name).read_text(encoding="utf-8")

    def test_rezepte_wie_im_spiel(self):
        s, namen = self.quelle("Ortswirtschaft.Kette.cs"), {"korn":"getreide", "erz":"eisenerz", "kohle":"holzkohle"}
        for o, rezept in (("meiler", "holzkohle"), ("ofen", "eisen"), ("schmiede", "werkzeug"), ("muehle", "mahlen"), ("backhaus", "backen"), ("gerberei", "lohgerben")):
            a, n, b, m, aus, k = re.search(rf'new Rez\("{rezept}",\d,"\w*","(\w*)",(\d+),"(\w*)",(\d+),"(\w+)",(\d+),', s).groups()
            soll = {x:int(y) for x, y in ((a, n), (b, m)) if x}
            self.assertEqual({namen.get(x, x):y for x, y in BETRIEBE[o].braucht.items()}, soll, o)
            self.assertEqual((namen.get(BETRIEBE[o].gibt[0], BETRIEBE[o].gibt[0]), BETRIEBE[o].gibt[1]), (aus, int(k)), o)

    def test_umlauf_schaden_und_ueberstunden_wie_im_spiel(self):
        s = self.quelle("Kornkette.cs")
        self.assertIn(f"int viel=w.Geld(x)-{lk.REICH};if(viel>=3&&w.Uebertragen(x,KettenRegel.Wache,\"\",0,viel/3))", s)
        self.assertIn(f"kasse=w.Geld(KettenRegel.Wache)-{lk.NOTGROSCHEN},fehlt={lk.ARM}-w.Geld(x);if(kasse<4)break;", s)
        self.assertIn(f"lohn=Mathf.Min({lk.DIENSTLOHN},Mathf.Min(fehlt,kasse))", s)
        self.assertIn(f"Mathf.CeilToInt(lohn/{lk.STUNDENLOHN}f)", s)
        s = self.quelle("Betriebsschaden.cs")
        for name, art in (("Haspel", "haspel"), ("Blasebalg", "balg")):
            ware, n = re.search(rf'name="{name}",schaden="[^"]+",material="(\w+)",menge=(\d+)', s).groups()
            self.assertEqual(STOERUNGEN[art].material, (ware, int(n)))
            self.assertEqual(lk.math.ceil(STOERUNGEN[art].arbeit/lk.RICHTEN), int(re.search(r"GeraetStunden=(\d+)", s)[1]))
        self.assertEqual(lk.SELBSTHILFE, int(re.search(r"GeraetNotTakt=(\d+)", s)[1]))
        self.assertIn(f"w.GastArbeit(a.betrieb,{len(lk.UEBERSTUNDEN)})", self.quelle("Kettenauftrag.cs"))
        self.assertEqual({s.material[0] for s in STOERUNGEN.values()}, {BETRIEBE[lk.MATERIALQUELLE].gibt[0]})

    def test_preisregel_wie_im_spiel(self):
        s = self.quelle("Ortswirtschaft.cs")
        self.assertIn("(int)(200L*richt/summe)", s)
        self.assertIn(f"if(k<{lk.BILLIG})k={lk.BILLIG};if(k>{lk.TEUER})k={lk.TEUER};", s)
        self.assertIn("((long)basis*o.Lage*k+5000)/10000", s)
        self.assertIn(f"KBuch.Knappheit(0,ware)>={lk.KNAPP}", self.quelle("Kettenauftrag.cs"))
        self.assertIn(f"Tempo={lk.TEMPO}f", self.quelle("Ortskette.cs"))


class Kettengrund(unittest.TestCase):
    def setUp(self):
        Welt.jetzt = 1_000_000
        self.w = Welt(":memory:", alles)
        self.k = self.w.ketten
        self.k.zufall = random.Random(3)
        self.ruhig = unittest.mock.patch.object(lk, "CHANCE", 0)
        self.ruhig.start()
        # Die älteren Fälle prüfen lange Schäden. Dass das Dorf sie früher selbst richtet, prüft die Klasse Umlauf.
        warten = unittest.mock.patch.object(lk, "EIGENHILFE", 999)
        warten.start()
        self.addCleanup(warten.stop)
        bleibt = unittest.mock.patch.object(lk, "KATZE_FORT", 0)
        bleibt.start()
        self.addCleanup(bleibt.stop)
        self.a, self.b, self.c = (self.neu(n) for n in ("Amelie", "Bela", "Cora"))
        self.t = self.k.wert("stunde")

    def tearDown(self):
        self.ruhig.stop()
        self.w.pause()

    def neu(self, name):
        h, t = self.w.neu(dict(typ="beitritt", version=1, name=name, rolle="krieger", form="w"))
        self.tickets = {**getattr(self, "tickets", {}), name:t}
        return h

    def tu(self, h, typ, **f):
        return self.w.tun(h, dict(typ=typ, nr=h.nr+1, **f))

    def nein(self, grund, h, typ, **f):
        vor = self.w.buch.pruefsumme()
        with self.assertRaisesRegex(Halt, grund):
            self.tu(h, typ, **f)
        self.assertEqual(vor, self.w.buch.pruefsumme())
        self.assertFalse(self.w.gesperrt)

    def stunden(self, n):
        for _ in range(n):
            self.t += 1
            with self.w.buch.db:
                self.k.stunde(self.t)
            self.k.ankommen(self.t)
            self.stimmt()

    def stimmt(self):
        """Die Treuhand hält auf die Münze genau die Reste der offenen Aufträge und Störungen."""
        db = self.w.buch.db
        rest = sum(db.execute(f"SELECT coalesce(sum(rest),0) FROM {t}").fetchone()[0] for t in ("kettenauftrag", "kettenstoerung"))
        self.assertEqual(self.k.kasse(TREUHAND), rest)

    def stoere(self, art):
        with self.w.buch.db:
            self.k.melden(art, self.t)
        self.stimmt()
        return self.k.offene()[art]["id"]

    def hin(self, h, ort):
        o = BETRIEBE.get(ort) or STOERUNGEN[ort]
        h.x, h.z = o.x+1, o.z+1

    def auftraege(self):
        return self.w.buch.db.execute("SELECT * FROM kettenauftrag WHERE ende IS NULL ORDER BY id").fetchall()

    def not_(self, ort="muehle"):
        """Eine Störung, bis der Betrieb einen Auftrag aushängt."""
        self.stoere({"muehle":"steg", "backhaus":"baum", "ofen":"haspel"}[ort])
        for _ in range(71):
            self.stunden(1)
            r = [r for r in self.auftraege() if r["ort"]==ort]
            if r: return r[0]
        self.fail("kein Auftrag")

    def gold(self):
        return dict(self.w.buch.besitzsummen())["gold"]


class Dorf(Kettengrund):
    def test_48_tage_ohne_spieler_satt(self):
        self.stunden(48*24)
        self.assertEqual((self.k.wert("hunger"), self.auftraege()), (0, []))
        l = self.k.bestand()
        self.assertTrue(all(l[o].get(b.gibt[0], 0)>=b.halde//2 for o, b in BETRIEBE.items() if o!="schmiede"), l)
        # Aus dem Umland kommt nur Geld, solange die Dorfkasse unter dem Ziel liegt. Über 400 Tage gemessen bleibt es bei 1650.
        self.assertLessEqual(self.k.kasse()+sum(self.k.kasse(lk.konto(o)) for o in BETRIEBE), lk.KASSENZIEL+len(BETRIEBE)*lk.REICH+100)

    def test_48_tage_mit_stoerungen_ohne_hilfe(self):
        self.ruhig.stop(); self.ruhig = unittest.mock.patch.object(lk, "CHANCE", .04); self.ruhig.start()
        with unittest.mock.patch.object(self.w, "wetter", lambda:"regen" if self.t%24>=12 and self.t%24<18 else "klar"):
            self.stunden(48*24)
        n = self.w.buch.db.execute("SELECT count(*) FROM kettenstoerung").fetchone()[0]
        self.assertTrue(6<=n<=24, n)
        self.assertLess(self.k.wert("hunger"), 48*12*.1)       # Störungen kneifen, das Dorf übersteht sie.
        self.assertLessEqual(self.w.buch.db.execute("SELECT count(*) FROM kettennachricht").fetchone()[0], 41)

    def ohne_katzen(self):
        with self.w.buch.db:
            for ort in lk.SPEICHER: self.k.katze(ort, False)

    def test_maeuse_ohne_katze_und_selbsthilfe(self):
        self.stunden(48)
        self.assertEqual([self.k.wert("befall."+o) for o in lk.SPEICHER], [0, 0, 0])
        self.ohne_katzen()
        self.stunden(24)
        self.assertEqual(self.k.offene(), {})                  # Der Befall wächst erst.
        self.stunden(24)
        self.assertEqual(set(self.k.offene()), {"maeuse."+o for o in lk.SPEICHER})
        self.assertGreater(self.k.wert("gefressen.korn"), 0)
        self.stunden(72)
        self.assertEqual(self.k.offene(), {})
        self.assertTrue(all(self.k.katze_da(o) for o in lk.SPEICHER))
        self.assertEqual(self.k.wert("hunger"), 0)

    def test_maeuse_nie_wieder_eine_katze(self):
        with unittest.mock.patch.object(self.k, "katze_da", lambda o:False):
            self.stunden(48*24)
        print("48 Tage ohne Katzen: gefressen", self.k.wert("gefressen.korn"), "Korn", self.k.wert("gefressen.mehl"), "Mehl, fehlende Mahlzeiten", self.k.wert("hunger"))
        self.assertGreater(self.k.wert("gefressen.korn")+self.k.wert("gefressen.mehl"), 20)
        self.assertLess(self.k.wert("hunger"), 48*12*.1)

    def test_maeuse_vertreiben(self):
        self.ohne_katzen()
        self.stunden(60)
        self.hin(self.a, "maeuse.muehle")
        for ende, katze in (("notdürftig", False), ("gut", True)):
            i = self.k.offene()["maeuse.muehle"]["id"]
            if katze:
                self.a.beutel["holz"] = 2
                self.tu(self.a, "kettenHelfen", stoerung=i, menge=2)
            for _ in range(5 if katze else 10):
                self.w.heute += 6
                self.tu(self.a, "kettenHelfen", stoerung=i)
            self.assertEqual((self.k.katze_da("muehle"), self.k.wert("befall.muehle")), (katze, 0))
            if not katze:
                self.stunden(60)                                # Fallen allein: Die Mäuse kommen wieder.
        self.stimmt()

    def test_steg_verteuert_brot_bis_zur_reparatur(self):
        self.stunden(48)
        vorher = self.k.preis("brot")
        self.stoere("steg")
        self.stunden(60)
        mitten = self.k.preis("brot")
        self.assertGreater(mitten, vorher)
        self.assertEqual(self.k.grund("backhaus", "mehl", self.k.bestand(), self.k.offene()), "Nebelsteg beschädigt")
        with self.w.buch.db: self.k.beheben(self.k.offene()["steg"], self.t, "gut")
        self.stunden(72)
        self.assertLess(self.k.preis("brot"), mitten)

    def test_selbsthilfe_nach_drei_tagen(self):
        self.stoere("haspel")
        self.stunden(71)
        self.assertIn("haspel", self.k.offene())
        self.stunden(1)
        self.assertEqual(self.k.offene(), {})
        self.assertEqual(self.w.buch.db.execute("SELECT ende FROM kettenstoerung").fetchone()[0], "dorf")

    def test_mangel_nennt_die_erste_ursache(self):
        r = self.not_("muehle")
        self.assertEqual((r["ware"], r["grund"]), ("korn", "Nebelsteg beschädigt"))
        self.stunden(1)
        self.assertEqual(len([x for x in self.auftraege() if x["ort"]=="muehle"]), 1)   # nicht zweimal

    def test_auftrag_ohne_lieferung_wird_zurueckgezogen(self):
        self.not_("muehle")
        with self.w.buch.db: self.k.beheben(self.k.offene()["steg"], self.t, "gut")
        self.stunden(3)
        self.assertEqual((self.auftraege(), self.k.kasse(TREUHAND)), ([], 0))

    def test_leere_dorfkasse(self):
        with self.w.buch.db: self.w.buch.db.execute("UPDATE kasse SET gold=0 WHERE name=?", (KASSE,))
        i = self.stoere("steg")
        self.stunden(40)
        self.hin(self.a, "steg")
        self.a.beutel["holz"] = 8
        gold = self.a.gold
        self.tu(self.a, "kettenHelfen", stoerung=i, menge=8)
        self.assertEqual(self.a.gold, gold)
        self.stimmt()

    def test_takt_der_welt(self):
        self.w.tick(.1, self.w.heute+.1)
        t = self.k.wert("stunde")
        self.w.zeit += 3*STUNDE
        for _ in range(5): self.w.tick(.1, self.w.heute+.1)
        self.assertEqual(self.k.wert("stunde"), t+3)
        self.w.zeit += 1000*STUNDE
        with unittest.mock.patch.object(self.k, "stunde", wraps=self.k.stunde) as s:
            for _ in range(5): self.w.tick(.1, self.w.heute+.1)
        self.assertEqual((s.call_count, self.k.wert("stunde")), (72, t+1003))


class Preise(Kettengrund):
    def test_preis_folgt_dem_bestand(self):
        soll = lk.sollbestand("brot")
        for n, knapp, preis in ((soll, 100, 9), (0, 200, 12), (soll//3, 150, 12), (9*soll, 20, 7)):
            l = {o:{} for o in BETRIEBE}
            l["backhaus"]["brot"] = n
            self.assertEqual((self.k.knappheit("brot", l), self.k.preis("brot", l)), (knapp, preis))

    def test_hunger_haelt_den_preis_hoch(self):
        with self.w.buch.db:
            for x in ("mehl", "brot", "honig"): self.w.buch.db.execute("UPDATE kettenlager SET menge=0 WHERE ware=?", (x,))
        self.stunden(4)
        self.assertEqual(self.k.wert("nachfrage.brot"), self.k.wert("hunger"))
        self.assertGreater(self.k.wert("nachfrage.brot"), 0)
        self.stunden(24*20)
        self.assertEqual(self.k.wert("nachfrage.brot"), 0)


class Dorfleute(Kettengrund):
    def besitz(self):
        """Münzen, dazu was Dorf und Träger zusammen an Korn haben."""
        return self.gold()-self.k.wert("umland"), self.k.eigenes()["korn"]

    def los(self):
        """Bis jemand mit Korn zur Mühle unterwegs ist."""
        r = self.not_("muehle")
        self.stunden(lk.VORRANG-1)
        self.assertEqual(self.k.lage()["traeger"], [])                # Zuerst sind die Spieler dran.
        self.stunden(1)
        return r, self.w.buch.db.execute("SELECT * FROM kettentraeger").fetchone()

    def test_tragen_an_der_sperre_vorbei(self):
        r, x = self.los()
        self.assertEqual((x["von"], x["an"], x["ware"], x["menge"], x["ankunft"]), ("acker", "muehle", "korn", lk.LAST, self.t+lk.weg("acker", "muehle")))
        mehl = self.k.bestand()["muehle"].get("mehl", 0)
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None):    # Nur die Träger bewegen etwas.
            davor = self.besitz()
            self.stunden(x["ankunft"]-self.t)
            self.assertEqual(self.besitz(), davor)
            self.assertEqual(self.k.bestand()["muehle"]["korn"], lk.LAST)
            self.assertEqual(self.auftraege()[0]["geliefert"], lk.LAST)
            lohn = lk.LAST*(r["preis"]-self.k.preis("korn"))
            self.assertTrue(0<self.k.kasse(lk.LEUTE)<=lohn)
        self.stunden(24)
        self.assertGreater(self.k.bestand()["muehle"].get("mehl", 0)+self.k.bestand()["backhaus"].get("mehl", 0), mehl)

    def test_spieler_ist_schneller(self):
        r, x = self.los()
        self.hin(self.a, "muehle"); self.a.beutel["korn"] = 12
        self.tu(self.a, "kettenLiefern", auftrag=r["id"], menge=r["menge"])
        korn = self.k.bestand()["muehle"]["korn"]
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None):
            self.stunden(x["ankunft"]-self.t)
        self.assertEqual((self.k.bestand()["muehle"]["korn"], self.k.kasse(lk.LEUTE)), (korn+lk.LAST, 0))   # Ware ja, Lohn nein.

    def test_anteil_zaehlt_nur_eigenes(self):
        r, x = self.los()
        self.hin(self.a, "muehle"); self.a.beutel["korn"] = 12
        xp = self.a.xp
        eigen = r["menge"]-lk.LAST
        self.tu(self.a, "kettenLiefern", auftrag=r["id"], menge=eigen)
        self.w.weg(self.a)
        self.stunden(x["ankunft"]-self.t)
        self.assertEqual(self.w.buch.db.execute("SELECT ende FROM kettenauftrag WHERE id=?", (r["id"],)).fetchone()[0], "erfüllt")
        self.assertEqual(self.w.buch._konto(self.a.id).xp-xp, AUFTRAG_EP*eigen//r["menge"])

    def test_abbruch_bei_der_uebergabe(self):
        _, x = self.los()
        with self.w.buch.db: self.k.setze("stunde", x["ankunft"])
        vor = self.w.buch.pruefsumme()
        with unittest.mock.patch.object(self.k, "umbuchen", side_effect=RuntimeError("Strom weg")), self.assertRaises(RuntimeError):
            self.k.ankommen(x["ankunft"])
        self.assertEqual(self.w.buch.pruefsumme(), vor)
        self.k.ankommen(x["ankunft"]); einmal = self.w.buch.pruefsumme()
        self.k.ankommen(x["ankunft"])
        self.assertEqual(self.w.buch.pruefsumme(), einmal)

    def test_mehl_bringt_nur_das_dorf(self):
        with self.w.buch.db: self.w.buch.db.execute("UPDATE kettenlager SET menge=0 WHERE ort='backhaus' AND ware='mehl'")
        self.stoere("steg")
        self.stunden(lk.WARTEZEIT+1)
        r = next(x for x in self.auftraege() if x["ware"]=="mehl")
        self.assertTrue(next(x for x in self.k.lage()["auftraege"] if x["id"]==r["id"])["nurDorf"])
        self.hin(self.a, "backhaus")
        self.nein("Leute aus dem Dorf", self.a, "kettenLiefern", auftrag=r["id"], menge=1)
        self.stunden(lk.VORRANG)
        self.assertIn(("muehle", "mehl"), [(x["von"], x["ware"]) for x in self.k.lage()["traeger"]])

    def test_engpass_mit_ursache_und_dauer(self):
        self.not_("muehle")
        self.w.meldungen.clear()
        self.tu(self.a, "ketten")
        e = [d for _, d in self.w.meldungen if d["typ"]=="ketten"][0]["engpaesse"]
        e = next(x for x in e if x["betrieb"]=="muehle")
        self.assertEqual((e["ware"], e["fehlt"], e["grund"]), ("korn", 3, "Nebelsteg beschädigt"))
        self.assertGreaterEqual(e["stunden"], lk.WARTEZEIT)
        with self.w.buch.db: self.k.beheben(self.k.offene()["steg"], self.t, "gut")
        self.stunden(3)
        self.assertEqual(self.k.engpaesse(self.k.bestand(), self.k.offene(), self.t), [])

    def test_neustart_mit_ware_unterwegs(self):
        self.w.pause()
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as ordner:
            datei = str(pathlib.Path(ordner)/"welt.db")
            self.w = Welt(datei, alles); self.k = self.w.ketten
            self.t = self.k.wert("stunde")
            _, x = self.los()
            vor = self.w.buch.besitzsummen(), self.k.lage()["traeger"]
            self.w.pause()
            self.w = Welt(datei, alles); self.k = self.w.ketten
            self.assertEqual((self.w.buch.besitzsummen(), self.k.lage()["traeger"]), vor)
            self.stunden(x["ankunft"]-self.t)
            self.assertEqual(self.k.wert("getragen"), lk.LAST)
            self.w.pause()
        self.w = Welt(":memory:", alles)


class Umlauf(Kettengrund):
    """Etappe 2: Kasse je Betrieb, Reparatur mit gekauftem Material, Überstunden."""
    def setUp(self):
        super().setUp()
        frueh = unittest.mock.patch.object(lk, "EIGENHILFE", 36); frueh.start(); self.addCleanup(frueh.stop)
        self.db = self.w.buch.db

    def geld(self, **g):
        with self.db: self.db.executemany("UPDATE kasse SET gold=? WHERE name=?", [(n, x if x in (KASSE, lk.LEUTE) else lk.konto(x)) for x, n in g.items()])

    def alle(self):
        return {o:self.k.kasse(lk.konto(o)) for o in BETRIEBE}

    def lager(self, ort, ware, n):
        with self.db: self.db.execute("INSERT OR REPLACE INTO kettenlager VALUES(?,?,?)", (ort, ware, n))

    def test_48_tage_mit_schaeden_satt_und_auf_die_muenze(self):
        summe = self.gold()-self.k.wert("umland")
        with unittest.mock.patch.object(lk, "CHANCE", .04), unittest.mock.patch.object(self.w, "wetter", lambda:"regen" if self.t%24>=12 and self.t%24<18 else "klar"):
            self.stunden(48*24)
        self.assertEqual(self.gold()-self.k.wert("umland"), summe)
        self.assertLess(self.k.wert("hunger"), 6)
        arten = dict(self.db.execute("SELECT ende,count(*) FROM kettenstoerung WHERE ende IS NOT NULL GROUP BY ende").fetchall())
        self.assertGreater(arten.get("leute", 0), 5, arten)
        self.assertTrue(all(n>=0 for n in self.alle().values()))

    def test_fuhre_wird_bezahlt(self):
        for x in ("eisen", "holz"): self.lager("schmiede", x, 0)
        self.lager("ofen", "eisen", 6); self.lager("forst", "holz", 0); self.geld(schmiede=60, ofen=10)
        preis = self.k.preis("eisen")
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None): self.stunden(1)
        self.assertEqual((self.k.bestand()["schmiede"]["eisen"], self.k.bestand()["ofen"]["eisen"]), (1, 5))
        self.assertEqual(self.k.kasse(lk.konto("ofen"))+self.k.kasse(lk.konto("schmiede")), 70)
        self.assertEqual(self.k.kasse(lk.konto("schmiede")), 60-preis)
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None): self.stunden(1)
        self.assertEqual(self.k.bestand()["schmiede"]["eisen"], 1)               # Ohne Geld keine Ware.

    def test_grundversorger_bekommen_zuschuss(self):
        self.lager("muehle", "korn", 0); self.geld(muehle=0, dorf=100)
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None): self.stunden(1)
        self.assertEqual(self.k.bestand()["muehle"]["korn"], 4)
        self.assertLess(self.k.kasse(), 100)

    def test_essen_auch_ohne_geld(self):
        self.geld(**{o:0 for o in BETRIEBE}, dorf=0)
        brot = self.k.bestand()["backhaus"]["brot"]
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None), unittest.mock.patch.object(lk, "FUHREN", ()):
            self.stunden(4)
        self.assertEqual((brot-self.k.bestand()["backhaus"]["brot"], self.k.wert("hunger"), self.k.wert("armentisch")), (2, 0, 2))

    def test_abgabe_und_dorfdienst(self):
        geld = {**{lk.konto(o):100 for o in BETRIEBE}, lk.LEUTE:0, KASSE:20}
        geld.update({lk.konto("schmiede"):190, lk.konto("ofen"):30, lk.konto("muehle"):85})
        def zahle(von, an, n): geld[von] -= n; geld[an] += n
        summe, fort = sum(geld.values()), self.k.wert("fort.ofen")
        with self.db: self.k.umlauf(geld, zahle, self.k.bestand())
        # Abgabe 20. Der Ofen ist knapp und bekommt sie ganz, für die Mühle bleibt nichts.
        self.assertEqual((geld[lk.konto("schmiede")], geld[lk.konto("ofen")], geld[lk.konto("muehle")], geld[KASSE], sum(geld.values())), (170, 50, 85, 20, summe))
        self.assertEqual(self.k.wert("fort.ofen"), fort-4)

    def test_dorf_kauft_material_und_richtet(self):
        self.stunden(24)
        i = self.stoere("haspel")
        summe = self.gold()-self.k.wert("umland")
        self.stunden(35)
        self.assertEqual((self.k.lage()["traeger"], self.k.offene()["haspel"]["geliefert"]), ([], 0))    # Zuerst sind die Spieler dran.
        self.stunden(1)
        x = self.k.lage()["traeger"][0]
        self.assertEqual((x["von"], x["an"], x["ware"], x["menge"]), ("forst", "haspel", "holz", 2))
        self.stunden(x["rest"])
        self.assertEqual(self.k.offene()["haspel"]["geliefert"], 2)
        self.assertTrue(self.k.lage()["stoerungen"][0]["dorfRichtet"])
        self.stunden(3)
        self.assertEqual(self.k.offene(), {})
        self.assertEqual(self.db.execute("SELECT ende FROM kettenstoerung WHERE id=?", (i,)).fetchone()[0], "leute")
        self.assertEqual(self.gold()-self.k.wert("umland"), summe)

    def test_material_ohne_geld_oder_holz_bleibt_die_notloesung(self):
        i = self.stoere("haspel")
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None):
            self.lager("forst", "holz", 0)
            self.stunden(71)
            self.assertIn("haspel", self.k.offene())
            self.stunden(1)
        self.assertEqual(self.db.execute("SELECT ende FROM kettenstoerung WHERE id=?", (i,)).fetchone()[0], "dorf")

    def test_spieler_bringt_material_waehrend_jemand_unterwegs_ist(self):
        self.stunden(24); i = self.stoere("mahlwerk"); self.stunden(36)
        x = self.k.lage()["traeger"][0]
        self.hin(self.a, "mahlwerk"); self.a.beutel["holz"] = 2; xp = self.a.xp
        self.tu(self.a, "kettenHelfen", stoerung=i, menge=2)
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None), unittest.mock.patch.object(lk, "FUHREN", ()):
            holz = self.k.bestand()["forst"]["holz"]
            self.stunden(x["rest"])
            self.assertEqual((self.k.offene()["mahlwerk"]["geliefert"], self.k.bestand()["forst"]["holz"]), (3, holz+2))   # Zu viel kommt zurück.
        self.w.weg(self.a); self.stunden(3)
        self.assertEqual(self.k.offene(), {})
        # Zwei von drei Holz und fünf Handgriffen, auch abgemeldet.
        self.assertEqual(self.w.buch._konto(self.a.id).xp-xp, AUFTRAG_EP*2//8)

    def test_abbruch_beim_richten(self):
        self.stunden(24); self.stoere("haspel"); self.stunden(36+lk.weg("forst", "haspel")+2)
        self.t += 1
        with self.db: self.k.stunde(self.t)
        vor = self.w.buch.pruefsumme()
        with unittest.mock.patch.object(self.k, "beheben", side_effect=RuntimeError("Strom weg")), self.assertRaises(RuntimeError): self.k.ankommen(self.t)
        self.assertEqual(self.w.buch.pruefsumme(), vor)
        self.k.ankommen(self.t); self.assertEqual(self.k.offene(), {}); self.stimmt()

    def test_ueberstunden_nur_satt_und_knapp(self):
        def fort(knapp, hunger):
            with self.db: self.k.setze("fort.ofen", 0); self.k.setze("hungerstunde", self.t if hunger else -99)
            l = {o:dict(d) for o, d in self.k.bestand().items()}
            with unittest.mock.patch.object(self.k, "knappheit", lambda w, l=None:160 if knapp and w=="eisen" else 100):
                while self.t%24!=17: self.t += 1
                self.t += 1
                with self.db: self.k.stunde(self.t)
            n = self.k.wert("fort.ofen"); self.t += 6
            return n
        self.assertEqual([fort(True, False), fort(False, False), fort(True, True)], [4, 2, 2])

    def test_alte_welt_bekommt_kassen(self):
        self.w.pause()
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as ordner:
            datei = str(pathlib.Path(ordner)/"welt.db")
            w = Welt(datei, alles)
            with w.buch.db: w.buch.db.execute("DELETE FROM kasse WHERE name LIKE 'betrieb.%'"); w.ketten.setze("umland", 50)
            w.pause()
            for _ in range(2):                                                      # Beim zweiten Start kommt nichts mehr dazu.
                w = Welt(datei, alles)
                self.assertEqual([w.ketten.kasse(lk.konto(o)) for o in BETRIEBE], [lk.ARM]*len(BETRIEBE))
                self.assertEqual(w.ketten.wert("umland"), 50+len(BETRIEBE)*lk.ARM)
                w.pause()
        self.w = Welt(":memory:", alles)


class ImkerUndGerber(Kettengrund):
    def lager(self, ort, **waren):
        with self.w.buch.db:
            for x, n in waren.items(): self.w.buch.db.execute("INSERT INTO kettenlager VALUES(?,?,?) ON CONFLICT(ort,ware) DO UPDATE SET menge=excluded.menge", (ort, x, n))

    def monat(self, zeit):
        """Auf den ersten Tag einer Jahreszeit springen."""
        while lk.jahreszeit(self.t)!=zeit: self.t += 1

    def test_kalender_wie_im_spiel(self):
        s = (pathlib.Path(__file__).resolve().parent.parent/"Spiel"/"Weltzeit.cs").read_text(encoding="utf-8")
        self.assertIn("JahrTage=48,ZeitTage=JahrTage/4", s); self.assertIn("StartTag=2*ZeitTage+4", s)
        self.assertEqual((lk.STARTTAG, lk.ZEITTAGE, [lk.jahreszeit(24*n) for n in (0, 8, 20, 32, 44)]), (28, 12, [2, 3, 0, 1, 2]))

    def test_ein_jahr_honig_wachs_leder(self):
        menge = {}
        for zeit in range(48):
            self.stunden(24)
            l = self.k.bestand()
            self.assertGreaterEqual(self.k.wert("waben"), lk.WINTERFUTTER)
            menge[lk.jahreszeit(self.t)] = menge.get(lk.jahreszeit(self.t), 0)+l["imkerei"].get("honig", 0)
        self.assertEqual((self.k.wert("hunger"), self.auftraege()), (0, []))
        self.assertGreater(self.k.wert("verbraucht.honig"), 5); self.assertGreater(self.k.wert("verbraucht.leder"), 15)
        self.stimmt()

    def test_winter_und_regen_geben_keine_tracht(self):
        self.monat(3); self.stunden(30)
        vorher = self.k.wert("waben", lk.WABEN)
        self.stunden(24*5)
        self.assertLessEqual(self.k.wert("waben", lk.WABEN), vorher)

    def test_ohne_brot_gibt_es_honig(self):
        self.lager("backhaus", brot=0, mehl=0); self.lager("muehle", mehl=0, korn=0); self.lager("imkerei", honig=2)
        geld = self.k.kasse(lk.konto("imkerei"))
        with unittest.mock.patch.object(self.k, "arbeiten", lambda *a:None), unittest.mock.patch.object(lk, "FUHREN", ()):
            self.stunden(4)
            self.assertEqual((self.k.wert("hunger"), self.k.bestand()["imkerei"]["honig"]), (0, 0))
            self.stunden(2)
        self.assertEqual(self.k.wert("hunger"), 1)
        self.assertGreater(self.k.kasse(lk.konto("imkerei")), geld)

    def test_gerber_sucht_haeute_und_bezahlt(self):
        self.lager("gerberei", leder=0, fell=0)
        with unittest.mock.patch.object(lk, "HAUT_MAX", 0):
            self.lager("forst", fell=0)
            for _ in range(40):
                self.stunden(1)
                r = next((r for r in self.auftraege() if r["ort"]=="gerberei"), None)
                if r: break
        self.assertEqual((r["ware"], r["menge"], r["grund"]), ("fell", 3, "In den Schlingen war zu wenig"))
        a = self.a; a.beutel["fell"] = 3; gold = a.gold; self.hin(a, "gerberei")
        self.tu(a, "kettenLiefern", auftrag=r["id"], menge=3)
        self.assertEqual((a.gold, self.k.bestand()["gerberei"]["fell"]), (gold+3*r["preis"], 3))
        self.stunden(6)
        self.assertGreaterEqual(self.k.bestand()["gerberei"]["leder"], 2)

    def test_geborstene_beute_haelt_den_imker_an(self):
        self.stoere("beute"); self.lager("imkerei", honig=0)
        with self.w.buch.db: self.k.setze("waben", lk.WABEN_MAX)
        self.stunden(20)
        self.assertEqual(self.k.bestand()["imkerei"]["honig"], 0)
        with unittest.mock.patch.object(lk, "EIGENHILFE", 36): self.stunden(50)                                                            # Danach richtet das Dorf sie selbst.
        self.assertNotIn("beute", self.k.offene()); self.assertGreater(self.k.bestand()["imkerei"]["honig"], 0)


class Liefern(Kettengrund):
    def test_gemeinsam_beliefert(self):
        r = self.not_("muehle")
        summe = self.gold()
        for h in (self.a, self.b): self.hin(h, "muehle"); h.beutel["korn"] = 12
        ga, gb, xa, xb = self.a.gold, self.b.gold, self.a.xp, self.b.xp
        self.tu(self.a, "kettenLiefern", auftrag=r["id"], menge=r["menge"]-3)
        self.assertEqual(self.a.xp, xa)
        self.nein("nur noch 3", self.b, "kettenLiefern", auftrag=r["id"], menge=4)
        self.w.weg(self.a)
        self.tu(self.b, "kettenLiefern", auftrag=r["id"], menge=3)
        a = self.w.buch._konto(self.a.id)
        self.assertEqual((a.gold-ga, self.b.gold-gb), ((r["menge"]-3)*r["preis"], 3*r["preis"]))
        self.assertEqual((a.xp-xa, self.b.xp-xb), (AUFTRAG_EP*(r["menge"]-3)//r["menge"], AUFTRAG_EP*3//r["menge"]))
        self.assertEqual(self.gold(), summe)
        self.nein("erledigt", self.b, "kettenLiefern", auftrag=r["id"], menge=1)
        self.stimmt()

    def test_doppelklick_und_unsinn(self):
        r = self.not_("muehle")
        i = r["id"]
        self.nein("näher", self.a, "kettenLiefern", auftrag=i, menge=1)
        self.hin(self.a, "muehle")
        self.a.beutel["korn"] = 5
        self.nein("nicht in der Tasche", self.a, "kettenLiefern", auftrag=i, menge=6)
        for f in (dict(auftrag=i, menge=0), dict(auftrag=i, menge=-3), dict(auftrag=i, menge=True), dict(auftrag=i, menge=1.5), dict(auftrag=i),
                  dict(auftrag=999, menge=1), dict(auftrag="1", menge=1)):
            self.nein("", self.a, "kettenLiefern", **f)
        d = dict(typ="kettenLiefern", nr=self.a.nr+1, auftrag=i, menge=2)
        self.assertEqual(self.w.tun(self.a, dict(d)), self.w.tun(self.a, dict(d)))
        self.assertEqual(self.a.beutel["korn"], 3)
        with self.w.buch.db: self.w.buch.db.execute("INSERT INTO warensperre VALUES(?,?)", (self.a.id, "korn"))
        self.nein("gesperrt", self.a, "kettenLiefern", auftrag=i, menge=1)

    def test_abbruch_mitten_in_der_buchung(self):
        r = self.not_("muehle")
        self.hin(self.a, "muehle"); self.a.beutel["korn"] = 12
        vor, gold = self.w.buch.pruefsumme(), self.a.gold
        with unittest.mock.patch.object(Buchung, "beleg", side_effect=RuntimeError("Strom weg")):
            with self.assertRaises(RuntimeError):
                self.tu(self.a, "kettenLiefern", auftrag=r["id"], menge=r["menge"])
        self.assertEqual((vor, gold, 12), (self.w.buch.pruefsumme(), self.a.gold, self.a.beutel["korn"]))

    def test_frist(self):
        self.stoere("steg")
        r = None
        while not r:
            self.stunden(1); r = next((x for x in self.auftraege() if x["ort"]=="muehle"), None)
        self.hin(self.a, "muehle"); self.a.beutel["korn"] = 2
        self.tu(self.a, "kettenLiefern", auftrag=r["id"], menge=1)
        self.stunden(lk.FRIST)
        self.nein("erledigt", self.a, "kettenLiefern", auftrag=r["id"], menge=1)


class Helfen(Kettengrund):
    def griff(self, h, i):
        self.w.heute += 5.1
        return self.tu(h, "kettenHelfen", stoerung=i)

    def test_gruendlich(self):
        i = self.stoere("steg")
        s = STOERUNGEN["steg"]
        summe = self.gold()
        self.nein("näher", self.a, "kettenHelfen", stoerung=i)
        for h in (self.a, self.b): self.hin(h, "steg"); h.beutel["holz"] = 10
        self.tu(self.a, "kettenHelfen", stoerung=i, menge=5)
        self.nein("nur noch 3", self.b, "kettenHelfen", stoerung=i, menge=4)
        self.tu(self.b, "kettenHelfen", stoerung=i, menge=3)
        self.nein("braucht es Hände", self.b, "kettenHelfen", stoerung=i, menge=1)
        self.griff(self.a, i)
        self.nein("durchatmen", self.a, "kettenHelfen", stoerung=i)
        for _ in range(s.arbeit-1): self.griff(self.b, i)
        self.assertEqual(self.k.offene(), {})
        self.assertEqual(self.w.buch.db.execute("SELECT ende FROM kettenstoerung").fetchone()[0], "gut")
        self.assertEqual(self.gold(), summe)
        self.assertGreater(self.a.xp, 0)
        self.nein("schon behoben", self.a, "kettenHelfen", stoerung=i)
        self.stimmt()

    def test_notduerftig_ohne_material(self):
        i = self.stoere("mahlwerk")
        self.hin(self.a, "mahlwerk")
        for _ in range(2*STOERUNGEN["mahlwerk"].arbeit): self.griff(self.a, i)
        self.assertEqual(self.w.buch.db.execute("SELECT ende FROM kettenstoerung").fetchone()[0], "notdürftig")
        self.assertEqual(self.k.wert("ruhe"), self.t+lk.RUHEZEIT-lk.NOTDUERFTIG)
        self.stimmt()


class Kaufen(Kettengrund):
    def test_kaufen(self):
        self.hin(self.a, "forst")
        self.a.beutel.clear()
        summe, p = self.gold(), self.k.preis("holz")
        frei = self.k.verkaeuflich("forst", self.k.bestand())
        self.nein("Preis hat sich", self.a, "dorfKaufen", betrieb="forst", menge=1, preis=p+1)
        self.nein("abzugeben", self.a, "dorfKaufen", betrieb="forst", menge=frei+1, preis=p)
        for o in ("ofen", "backhaus", "", None, ["forst"]):
            self.nein("nichts zu kaufen", self.a, "dorfKaufen", betrieb=o, menge=1, preis=p)
        self.nein("näher", self.b, "dorfKaufen", betrieb="forst", menge=1, preis=p)
        self.a.gold = p-1
        self.nein("Nicht genug", self.a, "dorfKaufen", betrieb="forst", menge=1, preis=p)
        self.a.gold = 40
        self.tu(self.a, "dorfKaufen", betrieb="forst", menge=3, preis=p)
        self.assertEqual((self.a.beutel["holz"], self.a.gold, self.gold()), (3, 40-3*p, summe))

    def test_honig_wachs_und_leder_kaufen(self):
        """Honig, Wachs als Nebenware und Leder: mit Rest für das Dorf, bezahlt, tragbar, ohne dass etwas entsteht oder verschwindet."""
        def setze(ort, ware, n):
            with self.w.buch.db as db:
                db.execute("INSERT INTO kettenlager VALUES(?,?,?) ON CONFLICT(ort,ware) DO UPDATE SET menge=excluded.menge", (ort, ware, n))
        for ort, ware, halde in (("imkerei", "honig", BETRIEBE["imkerei"].halde), ("imkerei", "wachs", BETRIEBE["imkerei"].dazu["wachs"][1]), ("gerberei", "leder", BETRIEBE["gerberei"].halde)):
            with self.subTest(ware):
                rest = halde//4
                setze(ort, ware, rest+2)
                self.hin(self.a, ort)
                self.a.beutel.clear()
                self.a.gold = 200
                self.w.sichern()
                p, umlauf = self.k.preis(ware), self.gold()
                self.nein("abzugeben", self.a, "dorfKaufen", betrieb=ort, ware=ware, menge=3, preis=p)
                self.nein("Preis hat sich", self.a, "dorfKaufen", betrieb=ort, ware=ware, menge=1, preis=p+1)
                self.tu(self.a, "dorfKaufen", betrieb=ort, ware=ware, menge=2, preis=p)
                self.assertEqual((self.a.beutel[ware], self.a.gold, self.gold(), self.k.bestand()[ort][ware]), (2, 200-2*p, umlauf, rest))
                self.assertEqual(ladung(self.a.beutel), 2*WAREN[ware])
                self.nein("abzugeben", self.a, "dorfKaufen", betrieb=ort, ware=ware, menge=1, preis=self.k.preis(ware))
        self.hin(self.a, "imkerei")
        for ware in ("holz", "leder", "", None, ["honig"], 7):
            self.nein("nichts zu kaufen", self.a, "dorfKaufen", betrieb="imkerei", ware=ware, menge=1, preis=10)
        self.hin(self.a, "forst")
        for ware in ("fell", "rinde"):   # Häute und Rinde holt der Gerber selbst.
            self.nein("nichts zu kaufen", self.a, "dorfKaufen", betrieb="forst", ware=ware, menge=1, preis=10)

    def test_anzeige_nennt_die_nebenware(self):
        self.w.meldungen.clear()
        self.tu(self.a, "ketten")
        d = [x for i, x in self.w.meldungen if i==self.a.id and x["typ"]=="ketten"][-1]
        dazu = {b["id"]:[x["ware"] for x in b["dazu"]] for b in d["betriebe"]}
        self.assertEqual({o:x for o, x in dazu.items() if x}, {"imkerei":["wachs"]})
        self.assertEqual({k for b in d["betriebe"] for x in b["dazu"] for k in x}, {"ware", "name", "preis", "ueblich", "abzugeben"})


class Anzeige(Kettengrund):
    def test_alle_sehen_dasselbe_einmal(self):
        self.w.meldungen.clear(); self.k.alt = None
        self.stoere("steg")
        self.k.rundruf(); self.k.rundruf()
        m = [(i, d) for i, d in self.w.meldungen if d["typ"]=="kettenlage"]
        self.assertEqual([i for i, _ in m], [self.a.id, self.b.id, self.c.id])
        self.assertEqual(m[0][1], m[2][1])
        self.assertEqual(m[0][1]["stoerungen"][0]["titel"], "Nebelsteg beschädigt")
        self.tu(self.a, "ketten")
        k = [d for _, d in self.w.meldungen if d["typ"]=="ketten"][0]
        self.assertEqual([b["id"] for b in k["betriebe"]], list(BETRIEBE))
        self.assertNotIn(self.a.name, str(k))

    def test_neustart(self):
        self.w.pause()
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as ordner:
            datei = str(pathlib.Path(ordner)/"welt.db")
            self.w = Welt(datei, alles); self.k = self.w.ketten
            self.t = self.k.wert("stunde")
            self.not_("muehle")
            lage, bestand, summen = self.k.lage(), self.k.bestand(), self.w.buch.besitzsummen()
            self.w.pause()
            self.w = Welt(datei, alles); self.k = self.w.ketten
            self.assertEqual((lage, bestand, summen), (self.k.lage(), self.k.bestand(), self.w.buch.besitzsummen()))
            self.w.pause()
        self.w = Welt(":memory:", alles)


class Verbindungen(Kettengrund):
    def test_ein_auftrag_viele_haende(self):
        r = self.not_("muehle")
        summe = self.gold()
        ziel = r["menge"]
        async def einer(tu, bis, name, i):
            h = self.w.held[i]
            self.hin(h, "muehle"); h.beutel["korn"] = 12
            n = 0
            for _ in range(5):
                a = await tu("kettenLiefern", auftrag=r["id"], menge=1)
                n += a["typ"]=="ok"
            return n, h.beutel["korn"], h.gold
        erg = verbunden(self.w, NAMEN, einer)
        self.assertEqual(sum(n for n, _, _ in erg), ziel)
        self.assertTrue(all(korn==12-n and gold==40+n*r["preis"] for n, korn, gold in erg), erg)
        self.assertEqual(self.gold(), summe+40*len(NAMEN))
        self.stimmt()


if __name__ == "__main__":
    unittest.main()
