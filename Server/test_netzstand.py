"""Z79.2/3. Mit python -B -m unittest test_weltzustand test_netzstand im Ordner Server.
Laufzeitpfade im Speicher und Feldvergleich mit dem Client. Kein Unity-Ersatz.
"""
import json
from pathlib import Path
import re
import sqlite3
import unittest
from unittest.mock import patch

from kern import Halt, TAG_US, WAREN, text
from orte import Ort
import test_weltzustand as basis
from welt import Welt

SPIEL = Path(__file__).parent.parent / "Spiel"
MENU = (SPIEL / "Netzmenue.cs").read_text(encoding="utf-8-sig")
WELT = (SPIEL / "Netzweltmenue.cs").read_text(encoding="utf-8-sig")


def felder(cs, name):
    typ = re.search(r"\[Serializable\]\s+sealed class " + name + r"\s*\{([^{}]*)\}", cs)
    return {f.strip(): t for t, block in re.findall(r"public\s+(\w+(?:\[\])?)\s+([^;]+);", typ[1])
            for f in block.split(",")}


def liste(cs, name):
    inhalt = re.search(r"\b" + name + r"\s*=\s*\{([^}]+)\}", cs)[1]
    return json.loads("[" + inhalt + "]")


class Netzstand(unittest.TestCase):
    def setUp(self):
        self.t = basis.Weltzustand()
        self.t.setUp()
        self.addCleanup(self.t.tearDown)
        self.o = self.t.ort()

    def stand(self, h):
        w = self.t.w
        anfang = len(w.meldungen)
        w.stand(h)
        s, = [d for i, d in w.meldungen[anfang:] if i == h.id and d["typ"] == "stand"]
        return json.loads(text(s))

    def abgleich(self, cs, klasse, s):
        schema = felder(cs, klasse)
        self.assertEqual(set(schema), set(s))
        for name, wert in s.items():
            typ = schema[name]
            if typ.endswith("[]"):
                self.assertIsInstance(wert, list)
                for teil in wert:
                    if typ == "string[]":
                        self.assertIsInstance(teil, str)
                    elif typ == "int[]":
                        self.assertIs(type(teil), int)
                    else:
                        self.abgleich(cs, typ[:-2], teil)
            elif typ == "string":
                self.assertIsInstance(wert, str)
            else:
                self.assertIs(type(wert), int)
                self.assertIn(typ, ("int","long"))
                self.assertLessEqual(abs(wert), 2**(31 if typ == "int" else 63)-1)

    def test_client_felder_und_zeitbreite(self):
        t = self.t
        t.w.zeit = 2_250_000_000
        self.o.zeit = t.w.zeit
        t.w.begleiten(t.a, "tier", 9, 3_000_000_000)
        t.w.begleiten(t.a, "wagen", 9)
        t.tun(t.a, "bauen", bau="brunnen")
        s = self.stand(t.a)
        self.abgleich(MENU, "NetzStand", s)
        self.assertEqual((s["weltzeit"], s["wetter"]), (2_250_000_000, "regen"))
        self.assertEqual([x["art"] for x in s["begleitung"]], ["auftrag","tier","wagen"])
        self.assertEqual(TAG_US, int(re.search(r"NetzTagMikrosekunden=(\d+)L", MENU)[1]))
        for feld in ("s.gebiet","s.wassergebiet","s.wetter","s.weltzeit","s.begleitung","b.rest"):
            self.assertIn(feld, MENU.split("static string NetzZeitstand",1)[1].split("sealed class NetzGebotWert",1)[0])
        self.assertIn("NetzReiseStand(x+30,y+408)", MENU)
        self.assertIn("weltprobeLeitung??netzTitelLeitung", MENU)
        self.assertIn("NetzStandLesen(json,leitung.Selbst)", MENU)
        self.assertIn("s.id!=selbst", MENU)
        # Gegenfälle belegen, dass die Prüfung bei einer fehlenden oder zu kurzen Angabe anschlägt.
        for alt, neu in (("public long weltzeit;", "public int weltzeit;"),
                         ("public long rest;", "public int rest;"), (",wassergebiet;", ";")):
            with self.assertRaises(AssertionError):
                self.abgleich(MENU.replace(alt,neu), "NetzStand", s)

    def test_f7_rueckweg_aller_sechs_profile(self):
        # Keine Kontodateien. Vergleiche die Grenzen beider F7-Zweige mit echten
        # Figurenmeldungen nach einer Wiederanmeldung in der Testwelt.
        cs = (SPIEL/"Netzreise.cs").read_text(encoding="utf-8-sig")
        zeile = next(z for z in cs.splitlines() if "static int NetzMerkfigur(" in z)
        self.assertIn('n.form=="m"?', zeile)
        grenzen = re.findall(r"Mathf\.Clamp\(n\.figurenId,(\d+),(\d+)\)", zeile)
        self.assertEqual(grenzen, [("3","5"),("0","2")])
        self.assertIn("figur=NetzMerkfigur(n);rolle=n.rolle;form=n.form;", cs)
        self.assertIn("weltprobeLeitung.Ticket,form,rolle,figur)", cs)
        for nr in range(6):
            form = "m" if nr>=3 else "w"
            h, k = self.t.w.neu(dict(typ="beitritt", version=1, name=f"Profil{nr}",
                                       rolle="bogen", form=form, figurenId=nr))
            self.t.w.weg(h)
            f = self.t.erneut(k).figur()
            lo, hi = map(int, grenzen[0 if f["form"]=="m" else 1])
            self.assertEqual((f["form"],min(hi,max(lo,f["figurenId"]))), (form,nr))

    def test_fremde_werte_nicht_uebernehmen(self):
        t = self.t
        vorher = t.w.buch.pruefsumme()
        for k, v in (("gebiet","kern"), ("wassergebiet","kern"), ("weltzeit",1),
                     ("wetter","klar"), ("begleitung",[]), ("bestand",[{"ware":"erz","menge":99}])):
            with self.assertRaises(Halt):
                t.tun(t.a, "stand", **{k:v})
            with self.assertRaises(Halt):
                t.w.neu(dict(typ="beitritt", version=1, ticket=t.ta, **{k:v}))
        self.assertEqual(t.w.buch.pruefsumme(), vorher)
        self.assertFalse(t.w.reise(t.a)["begleitung"])

    def test_lager_und_markt_getrennt(self):
        t = self.t
        lager = liste(WELT, "NetzLagerWaren")
        markt = liste(MENU, "NetzWaren")
        self.assertEqual(lager, list(self.o.kasse))
        self.assertEqual(markt, list(WAREN))
        for quelle, auswahl in (("NetzLagerWaren","netzLagerArt"),("NetzWaren","netzMarktArt")):
            self.assertIn(quelle+",ref "+auswahl, WELT)
            self.assertIn("ware="+quelle+"["+auswahl+"]", WELT)
        t.a.beutel["fell"] = 1
        for k in lager:
            vor = self.o.kasse[k]
            t.tun(t.a, "lagern", ware=k, menge=1)
            self.assertEqual(self.o.kasse[k], vor+1)
        for k in set(markt)-set(lager):
            with self.assertRaises(Halt):
                t.tun(t.a, "lagern", ware=k, menge=1)
        self.o.bauten = [{"platz":1,"bau":"markt"}]
        grenze = int(re.search(r"NetzMarktHoechstpreis=(\d+)", WELT)[1])
        self.assertIn("Mathf.Min(NetzMarktHoechstpreis,netzPreis+1)", WELT)
        self.assertIn("Mathf.Clamp(netzPreis,1,NetzMarktHoechstpreis)", WELT)
        t.tun(t.a, "verkaufen", ware="holz", menge=1, preis=grenze)
        with self.assertRaises(Halt):
            t.tun(t.a, "verkaufen", ware="holz", menge=1, preis=grenze+1)
        self.assertEqual([x.preis for x in t.w.markt.offen.values()], [10000])

    def test_bauauftrag_grenze_wiederanmeldung_und_abnahme(self):
        t = self.t
        # Fiktiver Ort am östlichen Rand der synthetischen Testebene.
        self.o.x = t.a.x = 207.9
        for p in self.o.plaetze:
            p["x"] += self.o.x
            p["tuer"][0] += self.o.x
        d, antwort = t.tun(t.a, "bauen", bau="brunnen")
        nr = self.o.baustelle["auftrag"]
        self.assertEqual(t.w.verantwortung("auftrag",nr), (t.a.id,"kern"))
        t.tun(t.a, "lauf", x=1, z=0)
        t.schritt(.1)
        t.w.weg(t.a)
        self.assertEqual(t.w.verantwortung("auftrag",nr), (t.a.id,"39:39"))
        s = t.w.welt_sichern()
        t.w.pause()
        t.w = Welt(":memory:",basis.regeln,s)
        a = t.erneut(t.ta)
        self.assertEqual(t.w.tun(a,d), antwort)
        stand = self.stand(a)
        self.assertEqual(stand["begleitung"], [dict(art="auftrag",id=nr,gebiet="39:39",rest=0)])
        self.assertEqual((stand["gebiet"],stand["wassergebiet"],stand["weltzeit"]), ("39:39","39:39",100000))
        self.assertIn("Bau beauftragt",stand["belegtext"])
        self.assertEqual(t.w.land.orte[1].x,207.9)
        t.w.weg(a)
        t.schritt(35.)
        self.assertFalse(self.stand(t.erneut(t.ta))["begleitung"])
        self.assertEqual(t.w.land.orte[1].zahl("brunnen"),1)
        with self.assertRaises(Halt):
            t.w.verantwortung("auftrag",nr)

    def test_baustopp_entfernt_nur_diesen_auftrag(self):
        t = self.t
        t.w.begleiten(t.b,"auftrag",1)
        vorher = self.o.kasse.copy()
        t.tun(t.a,"bauen",bau="brunnen")
        alt = self.o.baustelle["auftrag"]
        d, r = t.tun(t.a,"baustopp")
        self.assertEqual(t.w.tun(t.a,d), r)
        self.assertEqual(self.o.kasse, vorher)
        self.assertFalse(self.stand(t.a)["begleitung"])
        self.assertEqual(t.w.verantwortung("auftrag",1)[0], t.b.id)
        t.tun(t.a,"bauen",bau="brunnen")
        self.assertGreater(self.o.baustelle["auftrag"],alt)
        t.schritt(35.)
        neu = [s for i,s in t.w.meldungen if i==t.a.id and s["typ"]=="stand"][-1]
        self.assertFalse(neu["begleitung"])

    def test_baustopp_rollback(self):
        t = self.t
        t.tun(t.a,"bauen",bau="brunnen")
        vorher = t.w.buch.pruefsumme()
        nr = self.o.baustelle["auftrag"]
        with patch.object(t.w.buch,"quittieren",side_effect=sqlite3.OperationalError("Probe")):
            with self.assertRaises(sqlite3.OperationalError):
                t.tun(t.a,"baustopp")
        self.assertTrue(t.w.gesperrt)
        self.assertEqual(t.w.buch.pruefsumme(), vorher)
        self.assertEqual(t.w.buch.grund("ort",Ort)[1].baustelle["auftrag"],nr)

    def test_abnahme_rollback(self):
        t = self.t
        t.tun(t.a,"bauen",bau="brunnen")
        vorher = t.w.buch.pruefsumme()
        with patch.object(t.w.land,"speichern",side_effect=sqlite3.OperationalError("Probe")):
            with self.assertRaises(sqlite3.OperationalError):
                t.schritt(35.)
        self.assertTrue(t.w.gesperrt)
        self.assertEqual(t.w.buch.pruefsumme(),vorher)

    def test_auto_und_altbau_ohne_reiseauftrag(self):
        t = self.t
        for auto in (True,False):
            t.w.land.reservieren(self.o, "haus", auto)
            self.assertNotIn("auftrag", self.o.baustelle)
            self.assertFalse(self.stand(t.a)["begleitung"])
            t.tun(t.a,"baustopp")
            self.assertFalse(self.o.baustelle)


if __name__ == "__main__":
    unittest.main()
