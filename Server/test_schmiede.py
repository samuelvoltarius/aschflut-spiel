"""Nachschmieden am Server (O97): Kosten, Grenzen, Quellen, Missbrauch, Doppelklick, Abbruch.

Aufruf im Ordner Server: python -B -m unittest test_schmiede
"""
import logging
import sqlite3
from unittest.mock import patch

import besitz
import nachschmieden as regel
import schmiede
from besitz import Buchung
from kampf import LEITTIERE
from kern import Halt
from test_beute import Beutetest as Basis, Wurf


class Schmiedetest(Basis):
    def stufe(self, h, n):
        xp = 0
        while self.w.kampf.stufe(xp)<n:
            xp += 50
        h.xp, h.stufe = xp, self.w.kampf.stufe(xp)
        self.w.sichern()

    def stueck(self, h, stufe=20, guete=3, vorlage="satz0_platz0", ort="tasche"):
        db = self.w.buch.db
        i = db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES(?,?,?,?,?)", (vorlage, guete, stufe, h.id, ort)).lastrowid
        db.commit()
        return i

    def gib(self, h, **n):
        with Buchung(self.w) as b:
            self.w.schmiede.aendern(b, h.id, **n)
            b.beleg(h.id, "test", {})

    def gut(self, h): return tuple(schmiede.gut(self.w.buch.db, h.id).values())

    def zeile(self, i): return self.w.buch.db.execute("SELECT * FROM stueck WHERE id=?", (i,)).fetchone()

    def nein(self, h, typ, text, **f):
        vorher = self.lage()
        nr = h.nr
        with self.assertRaisesRegex(Halt, text):
            self.w.tun(h, dict(typ=typ, nr=nr+1, **f))
        self.assertEqual(vorher, self.lage())

    def lage(self):
        db = self.w.buch.db
        return [tuple(r) for t in ("stueck", "schmiedegut", "schmiedehoechste", "kasse", "stueckweg") for r in db.execute(f"SELECT * FROM {t} ORDER BY 1,2").fetchall()], \
            [(h.gold, dict(h.beutel)) for h in self.h.values()]

    # ---- Heben
    def test_ganzer_weg_von_20_auf_26(self):
        self.stufe(self.a, 20)
        i = self.stueck(self.a)
        self.gib(self.a, staub=180, stahl=18, kern=1)
        for s in range(20, 26):
            self.tun(self.a, "schmiedeHeben", stueck=i, stufe=s)
        self.assertEqual((self.zeile(i)["stufe"], self.gut(self.a)), (26, (0, 0, 0)))
        self.assertEqual(self.w.schmiede.hoechste(self.a.id)[0], 26)
        self.nein(self.a, "schmiedeHeben", "Höher geht es nicht", stueck=i, stufe=26)
        # Zweites Stück am selben Platz: nur noch Staub. Ein anderer Platz kostet voll.
        self.gib(self.a, staub=60)
        j, k = self.stueck(self.a), self.stueck(self.a, vorlage="satz0_platz1")
        self.tun(self.a, "schmiedeHeben", stueck=j, stufe=20)
        self.nein(self.a, "schmiedeHeben", "Flutstahl", stueck=k, stufe=20)
        self.assertEqual(self.gut(self.a), (30, 0, 0))

    def test_grenze_ist_die_eigene_stufe(self):
        self.stufe(self.a, 8)
        i = self.stueck(self.a, 7)
        self.gib(self.a, staub=50)
        self.tun(self.a, "schmiedeHeben", stueck=i, stufe=7)
        self.nein(self.a, "schmiedeHeben", "höchstens auf Stufe 8", stueck=i, stufe=8)

    def test_doppelter_klick_zahlt_einmal(self):
        self.stufe(self.a, 20)
        i = self.stueck(self.a)
        self.gib(self.a, staub=100, stahl=10)
        d, antwort = self.tun(self.a, "schmiedeHeben", stueck=i, stufe=20)
        self.assertEqual(self.w.tun(self.a, d), antwort)
        self.assertEqual((self.zeile(i)["stufe"], self.gut(self.a)), (21, (70, 8, 0)))
        # Zweiter Klick mit neuer Nummer: Der Preis galt für Stufe 20.
        self.nein(self.a, "schmiedeHeben", "andere Stufe", stueck=i, stufe=20)

    def test_fremdes_verkauftes_und_eingelagertes_bleibt(self):
        self.stufe(self.a, 20)
        self.gib(self.a, staub=500, stahl=50)
        for ort, text in (("lager", "aus dem Lager"), ("auktion", "nicht mehr dort"), ("post", "nicht mehr dort"), ("entnommen", "nicht mehr dort")):
            i = self.stueck(self.a, ort=ort)
            self.nein(self.a, "schmiedeHeben", text, stueck=i, stufe=20)
            self.nein(self.a, "schmiedeZerlegen", text, stueck=i)
        i = self.stueck(self.b)
        self.nein(self.a, "schmiedeHeben", "nicht mehr dort", stueck=i, stufe=20)
        self.nein(self.a, "schmiedeZerlegen", "nicht mehr dort", stueck=i)

    def test_falsche_eingaben(self):
        i = self.stueck(self.a, 1)
        for f in (dict(stueck="1", stufe=1), dict(stueck=i), dict(stueck=True, stufe=1), dict(stueck=-1, stufe=1), dict(stueck=i, stufe=1, staub=99)):
            self.nein(self.a, "schmiedeHeben", "", **f)
        for m in (0, -5, 101, 1.5, "3", None, True):
            self.nein(self.a, "schmiedeStaub", "", menge=m)

    def test_geliehenes_stueck_spart_keinen_stahl(self):
        self.stufe(self.a, 20)
        self.gib(self.a, staub=90, stahl=6)
        i = self.stueck(self.a, 24)           # gekauft, die Stufen 21 bis 24 hat eine andere Figur bezahlt
        self.tun(self.a, "schmiedeHeben", stueck=i, stufe=24)
        self.assertEqual((self.gut(self.a), self.w.schmiede.hoechste(self.a.id)[0]), ((60, 2, 0), 0))
        j = self.stueck(self.a, 20)
        self.tun(self.a, "schmiedeHeben", stueck=j, stufe=20)
        self.assertEqual((self.gut(self.a), self.w.schmiede.hoechste(self.a.id)[0]), ((30, 0, 0), 21))

    def test_im_kampf_nicht(self):
        i = self.stueck(self.a, 1)
        self.a.bereit = self.w.heute+5
        for typ, f in (("schmiedeHeben", dict(stueck=i, stufe=1)), ("schmiedeZerlegen", dict(stueck=i)), ("schmiedeStaub", dict(menge=1)), ("schmiedeKern", {})):
            self.nein(self.a, typ, "im Kampf", **f)

    # ---- Zerlegen und Umwandeln
    def test_zerlegen_genau_einmal(self):
        i = self.stueck(self.a, 1, 5)
        d, antwort = self.tun(self.a, "schmiedeZerlegen", stueck=i)
        self.assertEqual(self.w.tun(self.a, d), antwort)
        self.assertEqual((self.gut(self.a), self.zeile(i)["ort"]), ((4, 0, 0), "entnommen"))
        self.nein(self.a, "schmiedeZerlegen", "nicht mehr dort", stueck=i)

    def test_gesperrt_und_wertlos(self):
        i, j = self.stueck(self.a, 1, 5), self.stueck(self.a, 1, 0)
        self.w.buch.db.execute("UPDATE stueck SET gesperrt=1 WHERE id=?", (i,))
        self.w.buch.db.commit()
        self.nein(self.a, "schmiedeZerlegen", "gesperrt", stueck=i)
        self.nein(self.a, "schmiedeZerlegen", "keinen Schmiedestaub", stueck=j)

    def test_erz_zu_staub_und_kern_giessen(self):
        self.a.beutel["erz"], self.a.gold = 3, 60
        self.w.sichern()
        vorher = self.summe()
        self.tun(self.a, "schmiedeStaub", menge=2)
        self.assertEqual((self.a.beutel["erz"], self.gut(self.a)), (1, (2, 0, 0)))
        self.nein(self.a, "schmiedeStaub", "nicht in der Tasche", menge=2)
        self.nein(self.a, "schmiedeKern", "Es fehlen 2 Flutstahl")
        self.gib(self.a, stahl=4)
        d, antwort = self.tun(self.a, "schmiedeKern")
        self.assertEqual(self.w.tun(self.a, d), antwort)
        self.assertEqual((self.a.gold, self.gut(self.a)), (0, (2, 2, 1)))
        self.nein(self.a, "schmiedeKern", "Nicht genug Münzen")
        nachher = self.summe()
        self.assertEqual((nachher["gold"], nachher["erz"]), (vorher["gold"], vorher["erz"]-2))   # Die Münzen liegen in der Kasse.

    # ---- Quellen
    def muehle(self, h, grad, tag):
        with Buchung(self.w) as b:
            t = self.w.beute.verlies(b, h.id, grad, tag)
            b.beleg(h.id, "test", {})
        return t

    def test_muehle_nur_drei_siege_und_nur_auf_20(self):
        self.assertNotIn("Flutstahl", self.muehle(self.b, 2, 5))
        self.assertEqual(self.gut(self.b), (0, 0, 0))
        self.stufe(self.a, 20)
        for grad in range(3):
            vor = self.gut(self.a)
            for _ in range(5):
                self.muehle(self.a, grad, 10+grad)
            nach = self.gut(self.a)
            self.assertEqual((nach[0]-vor[0], nach[1]-vor[1]), (3*regel.VERLIES_STAUB[grad], 3*regel.VERLIES_STAHL[grad]))
        self.assertGreaterEqual(max(self.w.schmiede.hoechste(self.a.id)), 20)

    def leittier(self, *wer):
        z = self.w.kampf.menge[next(i for i, a in LEITTIERE.items() if a.stark==2)]
        z.hp, z.zurueck_us = 5, 0
        for h in wer:
            h.x, h.z = z.x+2, z.z
            h.hp = h.maxhp if hasattr(h, "maxhp") else h.hp
            z.beitraege[str(h.id)] = 20
        self.w.beute.zufall = Wurf(False)
        self.w.beute.jagd(wer[0], z, None, None)

    def test_leittier_einmal_am_tag(self):
        self.stufe(self.a, 20)
        self.leittier(self.a, self.b)
        self.leittier(self.a, self.b)
        self.assertEqual((self.gut(self.a), self.gut(self.b)), ((0, 1, 0), (0, 0, 0)))
        type(self.w).jetzt += 86400
        self.leittier(self.a)
        self.assertEqual(self.gut(self.a), (0, 2, 0))

    # ---- Abbruch, Gleichzeitigkeit, Neustart
    def test_abbruch_hinterlaesst_nichts(self):
        self.stufe(self.a, 20)
        i = self.stueck(self.a)
        self.gib(self.a, staub=100, stahl=10)
        vorher = self.lage()
        with patch.object(self.w.buch, "quittieren", side_effect=sqlite3.OperationalError("Platte voll")), self.assertRaises(Exception):
            logging.disable(logging.CRITICAL)
            try:
                self.tun(self.a, "schmiedeHeben", stueck=i, stufe=20)
            finally:
                logging.disable(logging.NOTSET)
        self.assertEqual(vorher, self.lage())

    def test_stand_und_verwaltung(self):
        self.stufe(self.a, 20)
        i = self.stueck(self.a)
        self.gib(self.a, staub=5, stahl=2, kern=1)
        with patch.object(self.w, "sag") as sag:
            self.tun(self.a, "schmiede")
        m = next(c.kwargs for c in sag.call_args_list if c.args[1]=="schmiede")
        self.assertEqual((m["staub"], m["stahl"], m["kern"], m["grenze"]), (5, 2, 1, 26))
        s, = m["stuecke"]
        self.assertEqual((s["id"], s["hebbar"], s["staub"], s["stahl"], s["kern"], s["zerlegt"]), (i, True, 30, 2, 0, 4))
        self.assertEqual(self.w.verwaltung.ganz(self.a.id)["schmiede"], dict(staub=5, stahl=2, kern=1))

    def test_nicht_handelbar(self):
        self.gib(self.a, staub=50, stahl=5, kern=1)
        for w in ("staub", "stahl", "kern"):
            self.assertNotIn(w, besitz.WAREN)
        for t in ("schmiedegut", "schmiedehoechste", "leittiertag"):
            self.assertIn(t, besitz.vorhanden(self.w.buch.db))


# Die geerbten Beutetests laufen schon in test_beute.
for n in [n for n in dir(Basis) if n.startswith("test_")]:
    if n not in vars(Schmiedetest):
        setattr(Schmiedetest, n, None)
del Basis
