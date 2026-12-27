"""Post, Auktion, Lager und Verwaltung: Bilanz, Abbruch, Gleichzeitigkeit, Rechte.

Aufruf im Ordner Server: python -B -m unittest test_besitz
"""
import asyncio
import json
import logging
import random
import secrets
import time
import unittest

import besitz
from auktion import Auktion, einstellgebuehr, erloes
from chat import Chat
from freunde import Freunde
from geschichte import Geschichte
from gilden import Gilden
from gruppen import Gruppen
from muehle import Muehle
from lieferketten import Lieferketten
from gruppensuche import Gruppensuche
from kern import Halt
from post import FRIST, PAKETZEIT, Post
from test_weltzustand import regeln
from eingriffe import Eingriffe
from tickets import Tickets
from verwaltung import Verwaltung
from webzugang import Webzugang, siegel
from welt import Welt

A, B, C, D = ("%032x" % i for i in range(1, 5))


def alles(w):
    regeln(w)
    Gruppen(w)
    Muehle(w)
    Lieferketten(w)
    Geschichte(w)
    p = Post(w, w.markt)
    p.uhr = lambda:w.jetzt
    a = Auktion(w, p)
    v = Verwaltung(w, p, a, w.land)
    t = Tickets(w, p, v)
    c = Chat(w, p, v, Eingriffe(w, v, p, a, t), t)
    Gilden(w, p, v, c, Freunde(w, p, c))
    Gruppensuche(w, w.gruppen, c)


class Grund(unittest.TestCase):
    def setUp(self):
        Welt.jetzt = 1_000_000
        self.w = Welt(":memory:", alles)
        self.web = Webzugang(self.w, b"x"*32)
        self.f, self.ticket = {}, {}
        for konto, name, rolle in ((A, "Amelie", "magie"), (B, "Bela", "bogen"), (C, "Cora", "krieger"), (A, "Anton", "krieger")):
            h, t = self.w.neu(dict(typ="beitritt", version=1, name=name, rolle=rolle, form="w"))
            code = self.w.tun(h, dict(typ="webcode", nr=1)).split()[-1]
            self.ok("verbinden", konto, code=code)
            self.f[name], self.ticket[name] = h.id, t
            self.w.weg(h)
        self.anfang = self.summe()

    def tearDown(self):
        self.w.pause()

    def ruf(self, aktion, konto=None, rolle=None, kennung=None, **felder):
        return self.web.tun(dict(aktion=aktion, konto=konto, rolle=rolle, kennung=kennung or secrets.token_urlsafe(16), felder=felder))

    def ok(self, *a, **k):
        r = self.ruf(*a, **k)
        self.assertTrue(r["ok"], r)
        return r["daten"]

    def nein(self, *a, **k):
        vorher = self.w.buch.pruefsumme()
        r = self.ruf(*a, **k)
        self.assertFalse(r["ok"], r)
        self.assertNotIn("fehler", r)
        self.assertEqual(vorher, self.w.buch.pruefsumme())
        return r["grund"]

    def summe(self):
        return dict(self.w.buch.besitzsummen())

    def held(self, name):
        return self.w.held.get(self.f[name]) or self.w.buch._konto(self.f[name])

    def komm(self, name):
        return self.w.neu(dict(typ="beitritt", version=1, ticket=self.ticket[name]))[0]

    def biete_an(self, name="Bela", konto=B, start=10, sofort=20, menge=4, ware="holz", **k):
        return self.ok("einstellen", konto, held=self.f[name], ware=ware, menge=menge, start=start, sofort=sofort, **k)["auktion"]

    def stueck(self, name="Bela", ort="tasche"):
        d = self.ok("admin", D, "administration", was="korrektur", held=self.f[name], grund="Testbestand anlegen", vorlage="satz0_platz0", guete=2, stufe=5)
        konto = {"Bela":B, "Cora":C}.get(name, A)
        s = [x for x in self.ok("postfach", konto, held=self.f[name])["sendungen"] if not x["abgeholt"] and x["stuecke"]][0]
        self.ok("holen", konto, held=self.f[name], sendung=s["id"], ziel=ort)
        return d["stueck"]


class Auktionen(Grund):
    def test_sofortkauf_bilanz_und_post(self):
        i = self.biete_an()
        self.assertEqual(self.held("Bela").gold, 40-einstellgebuehr(10, 20))
        r = self.ok("kaufen", A, auktion=i, preis=20)
        self.assertEqual((r["name"], r["gold"], self.held("Amelie").gold), ("Amelie", 20, 20))
        self.assertEqual(self.held("Amelie").beutel["holz"], 16)  # Liegt in der Post, nicht in der Tasche.
        s = self.ok("postfach", A, held=self.f["Amelie"])["sendungen"][0]
        self.assertEqual((s["art"], s["waren"][0]["menge"], s["frist"]), ("auktion", 4, None))
        self.ok("holen", A, held=self.f["Amelie"], sendung=s["id"], ziel="lager")
        self.nein("holen", A, held=self.f["Amelie"], sendung=s["id"], ziel="lager")
        g = self.ok("postfach", B, held=self.f["Bela"])["sendungen"][0]
        self.assertEqual(g["gold"], erloes(20))
        self.ok("holen", B, held=self.f["Bela"], sendung=g["id"])
        self.assertEqual(self.held("Bela").gold, 40-1+19)
        self.assertEqual(self.summe(), self.anfang)

    def test_ueberbieten_gibt_alles_zurueck(self):
        i = self.biete_an(sofort=None)
        self.ok("bieten", A, auktion=i, betrag=10)
        self.assertIn("mindestens 11", self.nein("bieten", C, auktion=i, betrag=10))
        self.ok("bieten", C, auktion=i, betrag=12)
        self.assertEqual(self.held("Amelie").gold, 30)
        s = self.ok("postfach", A, held=self.f["Amelie"])["sendungen"][0]
        self.assertEqual((s["betreff"], s["gold"]), ("Gebot zurück", 10))
        self.ok("bieten", C, auktion=i, betrag=30)
        self.assertEqual(self.held("Cora").gold, 10)  # Eigene Erhöhung kostet nur die Differenz.
        Welt.jetzt += 86401
        self.assertEqual(self.w.auktion.faellig(), 1)
        self.assertEqual(self.w.auktion.faellig(), 0)
        self.assertEqual(self.ok("postfach", C, held=self.f["Cora"])["sendungen"][0]["waren"][0]["menge"], 4)
        self.assertEqual(self.summe(), self.anfang)

    def test_ablauf_ohne_gebot(self):
        i = self.biete_an()
        Welt.jetzt += 86401
        self.assertIn("beendet", self.nein("kaufen", A, auktion=i, preis=20))
        self.w.auktion.faellig()
        s = self.ok("postfach", B, held=self.f["Bela"])["sendungen"][0]
        self.assertEqual((s["betreff"], s["waren"][0]["menge"]), ("Nicht verkauft: 4 Holz", 4))
        self.assertEqual(self.summe(), self.anfang)

    def test_doppelklick(self):
        i = self.biete_an()
        k = secrets.token_urlsafe(16)
        erste = self.ok("kaufen", A, kennung=k, auktion=i, preis=20)
        self.assertEqual(self.ok("kaufen", A, kennung=k, auktion=i, preis=20), erste)
        self.assertEqual(self.held("Amelie").gold, 20)
        self.nein("kaufen", A, kennung=k, auktion=i, preis=21)
        self.nein("kaufen", C, kennung=k, auktion=i, preis=20)

    def test_eigenes_konto_und_geaenderter_preis(self):
        i = self.ok("einstellen", A, held=self.f["Anton"], ware="holz", menge=1, start=5, sofort=9)["auktion"]
        self.assertIn("eigenen Kontos", self.nein("kaufen", A, auktion=i, preis=9))
        self.assertIn("geändert", self.nein("kaufen", B, auktion=i, preis=8))
        self.assertIn("nicht dein", self.nein("zurueckziehen", B, auktion=i).replace("Diese Figur gehört nicht zu deinem Konto", "nicht dein"))

    def test_zu_wenig_muenzen(self):
        i = self.biete_an(start=41, sofort=50)
        self.assertIn("Nicht genug Münzen", self.nein("bieten", A, auktion=i, betrag=41))

    def test_spaetes_gebot_verlaengert(self):
        i = self.biete_an(sofort=None)
        Welt.jetzt += 86400-10
        self.ok("bieten", A, auktion=i, betrag=10)
        self.assertEqual(self.ok("auktion", A, auktion=i)["ende"], Welt.jetzt+300)

    def test_anhalten_fortsetzen_beenden(self):
        i = self.biete_an(sofort=None)
        self.ok("bieten", A, auktion=i, betrag=15)
        self.ok("admin", D, "moderation", was="auktionAnhalten", auktion=i, grund="Meldung wird geprüft")
        self.assertIn("angehalten", self.nein("bieten", C, auktion=i, betrag=20))
        Welt.jetzt += 90000
        self.assertEqual(self.w.auktion.faellig(), 0)
        self.assertEqual(self.summe(), self.anfang)
        self.ok("admin", D, "moderation", was="auktionFortsetzen", auktion=i, grund="Meldung geprüft, in Ordnung")
        self.ok("admin", D, "moderation", was="auktionBeenden", auktion=i, grund="Auf Wunsch rückabgewickelt")
        self.assertEqual(self.ok("postfach", A, held=self.f["Amelie"])["sendungen"][0]["gold"], 15)
        self.assertEqual(self.summe(), self.anfang)

    def test_zurueckziehen_nur_ohne_gebot(self):
        i = self.biete_an(sofort=None)
        self.ok("bieten", A, auktion=i, betrag=10)
        self.assertIn("schon ein Gebot", self.nein("zurueckziehen", B, auktion=i))
        j = self.biete_an(ware="stein", menge=2)
        self.ok("zurueckziehen", B, auktion=j)
        self.assertEqual(self.summe(), self.anfang)

    def test_einzelstueck(self):
        s = self.stueck()
        i = self.ok("einstellen", B, held=self.f["Bela"], stueck=s, start=5, sofort=8)["auktion"]
        self.nein("einstellen", B, held=self.f["Bela"], stueck=s, start=5, sofort=8)
        self.nein("senden", B, held=self.f["Bela"], an="Cora", betreff="Doppelt", text="", stueck=s)
        self.ok("kaufen", A, auktion=i, preis=8)
        z = self.w.buch.db.execute("SELECT besitzer,ort FROM stueck WHERE id=?", (s,)).fetchall()
        self.assertEqual([tuple(x) for x in z], [(self.f["Amelie"], "post")])
        weg = [r[0] for r in self.w.buch.db.execute("SELECT ort FROM stueckweg WHERE stueck=? ORDER BY folge", (s,))]
        self.assertEqual(weg, ["post", "tasche", "auktion", "post"])

    def test_abbruch_an_jeder_stelle(self):
        """Jede einzelne schreibende Anweisung einmal scheitern lassen: danach ist die Welt unverändert und spielbar."""
        i = self.biete_an(sofort=30)
        self.ok("bieten", C, auktion=i, betrag=12)
        echt, stelle = self.w.buch.db, 0
        logging.disable(logging.ERROR)
        self.addCleanup(logging.disable, logging.NOTSET)
        class Bruch:
            def __init__(s, bei): s.bei, s.n = bei, 0
            def __getattr__(s, k): return getattr(echt, k)
            def execute(s, sql, *a):
                if sql.split()[0] in ("INSERT", "UPDATE", "DELETE", "COMMIT"):
                    s.n += 1
                    if s.n==s.bei:
                        raise OSError("Platte voll")
                return echt.execute(sql, *a)
            def executemany(s, sql, *a):
                s.n += 1
                if s.n==s.bei:
                    raise OSError("Platte voll")
                return echt.executemany(sql, *a)
        komm = self.komm("Amelie")
        while True:
            stelle += 1
            vorher = self.w.buch.pruefsumme()
            self.w.buch.db = Bruch(stelle)
            r = self.ruf("kaufen", A, auktion=i, preis=30)
            self.w.buch.db = echt
            if r["ok"]:
                break
            self.assertTrue(r["fehler"])
            self.assertEqual(self.w.buch.pruefsumme(), vorher, stelle)
            self.assertEqual((komm.gold, self.w.gesperrt), (40, False))
        self.assertGreater(stelle, 12)
        self.assertEqual(komm.gold, 10)
        self.assertEqual(self.summe(), self.anfang)

    def test_abbruch_beim_ablauf_und_neustart(self):
        i = self.biete_an(sofort=None)
        self.ok("bieten", A, auktion=i, betrag=10)
        Welt.jetzt += 90000
        echt = self.w.auktion._abschluss
        def bruch(b, i):
            echt(b, i)
            raise OSError("Strom weg")
        self.w.auktion._abschluss = bruch
        with self.assertRaises(OSError):
            self.w.auktion.faellig()
        s = self.w.welt_sichern()
        self.w.pause()
        self.w = Welt(":memory:", alles, s)
        self.web = Webzugang(self.w, b"x"*32)
        self.assertEqual(self.w.auktion.faellig(), 1)
        self.assertEqual(self.summe(), self.anfang)
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM sendung").fetchone()[0], 2)


class Postwesen(Grund):
    def test_paket_mit_frist_geht_einmal_zurueck(self):
        r = self.ok("senden", B, held=self.f["Bela"], an="Cora", betreff="Holz", text="Für dein Dach", ware="holz", menge=5, gold=3)
        self.assertEqual(self.held("Bela").gold, 40-3-1)
        self.assertEqual(self.ok("postfach", C, held=self.f["Cora"])["sendungen"], [])
        self.nein("holen", C, held=self.f["Cora"], sendung=r["sendung"])
        Welt.jetzt += PAKETZEIT
        self.assertEqual(len(self.ok("postfach", C, held=self.f["Cora"])["sendungen"]), 1)
        self.nein("holen", A, held=self.f["Cora"], sendung=r["sendung"])
        Welt.jetzt += FRIST
        self.assertEqual((self.w.post.faellig(), self.w.post.faellig()), (1, 0))
        self.nein("holen", C, held=self.f["Cora"], sendung=r["sendung"])
        z = self.ok("postfach", B, held=self.f["Bela"])["sendungen"][0]
        self.assertEqual((z["art"], z["gold"], z["waren"][0]["menge"], z["frist"]), ("ruecksendung", 3, 5, None))
        self.assertEqual(self.summe(), self.anfang)

    def test_umbenannte_figur_bekommt_ihr_paket(self):
        r = self.ok("senden", B, held=self.f["Bela"], an="cora", betreff="Erz", text="", ware="stein", menge=1)
        self.ok("admin", D, "moderation", was="umbenennen", held=self.f["Cora"], name="Corinna", grund="Wunsch der Spielerin")
        Welt.jetzt += PAKETZEIT
        self.ok("holen", C, held=self.f["Cora"], sendung=r["sendung"], ziel="tasche")
        self.nein("senden", B, held=self.f["Bela"], an="Cora", betreff="x", text="y")

    def test_volle_tasche_verliert_nichts(self):
        self.ok("senden", A, held=self.f["Anton"], an="Amelie", betreff="Viel", text="", ware="holz", menge=16)
        s = self.ok("postfach", A, held=self.f["Amelie"])["sendungen"][0]  # Eigene Figuren: sofort da.
        h = self.w.buch._konto(self.f["Amelie"]); h.beutel["erz"] = 9
        with self.w.buch.db: self.w.buch.sichern([h])
        self.assertIn("zu voll", self.nein("holen", A, held=self.f["Amelie"], sendung=s["id"], ziel="tasche"))
        self.ok("holen", A, held=self.f["Amelie"], sendung=s["id"], ziel="lager")
        self.assertEqual(self.ok("figur", A, held=self.f["Amelie"])["lagerlast"], 16)

    def test_loeschen_nur_ohne_anhang(self):
        self.ok("senden", A, held=self.f["Anton"], an="Amelie", betreff="Geld", text="", gold=5)
        s = self.ok("postfach", A, held=self.f["Amelie"])["sendungen"][0]
        self.assertIn("Erst den Anhang", self.nein("wegwerfen", A, held=self.f["Amelie"], sendung=s["id"]))
        self.ok("holen", A, held=self.f["Amelie"], sendung=s["id"])
        self.ok("wegwerfen", A, held=self.f["Amelie"], sendung=s["id"])

    def test_unerlaubte_mengen(self):
        for f in (dict(ware="holz", menge=-1), dict(ware="holz", menge=17), dict(ware="gold", menge=1), dict(gold=-5), dict(gold=41), dict(ware="holz", menge=1.5), dict(ware="holz", menge=True)):
            self.nein("senden", B, held=self.f["Bela"], an="Cora", betreff="x", text="", **f)

    def test_im_spiel(self):
        h = self.komm("Bela")
        with self.assertRaises(Halt):
            self.w.tun(h, dict(typ="postSenden", nr=h.nr+1, an="Cora", betreff="Hallo", text="", gold=2))  # Kein Marktstand.
        d = dict(typ="postSenden", nr=h.nr+1, an="Cora", betreff="Hallo", text="Bis morgen")
        self.assertEqual(self.w.tun(h, d), "Verschickt.")
        self.assertEqual(self.w.tun(h, d), "Verschickt.")  # Wiederholung nach Abbruch der Leitung.
        self.assertEqual(len(self.ok("postfach", C, held=self.f["Cora"])["sendungen"]), 1)

    def test_paket_aus_dem_spiel(self):
        """Mehrere Waren und Stücke, Ausgang, Löschen: nichts entsteht oder verschwindet, auch nicht bei Ablehnung oder Wiederholung."""
        s, zweites = self.stueck(), self.stueck()
        anfang = self.summe()
        h = self.komm("Bela")
        orte = self.w.markt.ort
        self.addCleanup(setattr, self.w.markt, "ort", orte)
        self.w.markt.ort = lambda h:0
        post = []
        sag = self.w.sag
        self.w.sag = lambda h, typ, **f:post.append(f) if typ=="post" else sag(h, typ, **f)
        def bild(p):
            self.w.tun(p, dict(typ="post", nr=p.nr+1))
            return post[-1]
        def nein(p, typ, **f):
            vorher = self.w.buch.pruefsumme()
            with self.assertRaises(Halt) as e: self.w.tun(p, dict(typ=typ, nr=p.nr+1, **f))
            self.assertEqual(vorher, self.w.buch.pruefsumme())
            return str(e.exception)
        brief = dict(an="Cora", betreff="Paket", text="")
        self.assertEqual((bild(h)["stelle"], bild(h)["porto"], bild(h)["ausgang"]), (False, 1, []))
        for anhang in (dict(waren=["holz"], mengen=[1]), dict(stuecke=[s])):
            self.assertIn("Marktstand", nein(h, "postSenden", **brief, **anhang))
        self.w.markt.ort = lambda h:1
        self.assertTrue(bild(h)["stelle"])
        for anhang in (dict(waren=["holz"], mengen=[]), dict(waren="holz", mengen=[1]), dict(waren=["holz", "holz"], mengen=[1, 1]), dict(waren=["holz"], mengen=[1], ware="holz", menge=1),
                       dict(waren=["gold"], mengen=[1]), dict(waren=[["holz"]], mengen=[1]), dict(waren=["holz"], mengen=[0]), dict(waren=["holz"], mengen=[True]), dict(waren=["holz"], mengen=[17]),
                       dict(stuecke=[s, s]), dict(stuecke=[s, 999]), dict(stuecke=[str(s)]), dict(stuecke=list(range(1, 8))), dict(stuecke=s), dict(waren=None, mengen=None)):
            nein(h, "postSenden", **brief, **anhang)
        d = dict(typ="postSenden", nr=h.nr+1, waren=["holz", "erz"], mengen=[2, 1], stuecke=[s, zweites], gold=3, **brief)
        h.beutel["erz"] = h.beutel.get("erz", 0) or 1
        with self.w.buch.db: self.w.buch.sichern([h])
        anfang = self.summe()
        self.assertEqual((self.w.tun(h, d), self.w.tun(h, d)), ("Verschickt.", "Verschickt."))
        self.assertEqual(self.summe(), anfang)
        aus = bild(h)["ausgang"]
        self.assertEqual([(a["an"], a["betreff"]) for a in aus], [("Cora", "Paket")])
        i = aus[0]["id"]
        self.assertIn("nicht mehr da", nein(h, "postLoeschen", sendung=i))      # Fremde Post löscht niemand.
        Welt.jetzt += PAKETZEIT
        c = self.komm("Cora")
        da = [x for x in bild(c)["sendungen"] if x["id"]==i][0]
        self.assertEqual(({w["ware"]:w["menge"] for w in da["waren"]}, {x["id"] for x in da["stuecke"]}, da["gold"]), (dict(holz=2, erz=1), {s, zweites}, 3))
        self.assertIn("Erst den Anhang", nein(c, "postLoeschen", sendung=i))
        c.beutel.clear()
        with self.w.buch.db: self.w.buch.sichern([c])
        anfang = self.summe()
        self.assertEqual(self.w.tun(c, dict(typ="postHolen", nr=c.nr+1, sendung=i)), "Abgeholt.")
        d = dict(typ="postLoeschen", nr=c.nr+1, sendung=i)
        self.assertEqual((self.w.tun(c, d), self.w.tun(c, d)), ("Gelöscht.", "Gelöscht."))
        self.assertNotIn(i, [x["id"] for x in bild(c)["sendungen"]])
        self.assertEqual((bild(h)["ausgang"], self.summe()), ([], anfang))


class Lager(Grund):
    def test_befreien(self):
        b = self.f["Bela"]
        h = self.komm("Bela"); h.x, h.z = 20., 30.
        self.assertIn("im Spiel", self.nein("befreien", B, held=b, grund="Hinter dem Felsen"))
        self.w.weg(h)
        self.nein("befreien", C, held=b, grund="Hinter dem Felsen")
        r = self.ok("befreien", B, held=b, grund="Hinter dem Felsen")
        self.assertEqual((r["von"], r["nach"]), ([20., 30.], [0., 57.66]))
        self.assertIn("Minuten", self.nein("befreien", B, held=b, grund="Gleich noch einmal"))
        self.assertEqual(self.summe(), self.anfang)

    def test_raeumen_und_sperren(self):
        b = self.f["Bela"]
        self.ok("raeumen", B, held=b, nach="lager", ware="holz", menge=10)
        self.nein("raeumen", B, held=b, nach="lager", ware="holz", menge=7)
        self.ok("sperren", B, held=b, an=True, ware="holz")
        self.assertIn("gesperrt", self.nein("einstellen", B, held=b, ware="holz", menge=1, start=5))
        self.ok("raeumen", B, held=b, nach="tasche", ware="holz", menge=10)
        s = self.stueck()
        self.ok("sperren", B, held=b, an=True, stueck=s)
        self.ok("raeumen", B, held=b, nach="lager", stueck=s)
        self.assertIn("gesperrt", self.nein("senden", B, held=b, an="Cora", betreff="x", text="", stueck=s, quelle="lager"))
        self.assertEqual(self.summe(), self.anfang)

    def test_kampf_duell_und_unterwegs(self):
        h, b = self.komm("Bela"), self.f["Bela"]
        self.assertIn("unterwegs", self.nein("raeumen", B, held=b, nach="lager", ware="holz", menge=1))
        h.bereit = self.w.heute+5
        self.assertIn("im Kampf", self.nein("einstellen", B, held=b, ware="holz", menge=1, start=5))
        h.bereit = 0; h.duel = 99
        self.assertIn("im Kampf", self.nein("einstellen", B, held=b, ware="holz", menge=1, start=5))
        h.duel = 0; h.hp = 0
        self.assertIn("am Boden", self.nein("einstellen", B, held=b, ware="holz", menge=1, start=5))
        h.hp = 100
        self.ok("einstellen", B, held=b, ware="holz", menge=1, start=5)
        self.assertEqual((h.beutel["holz"], h.gold), (15, 39))  # Die laufende Sitzung sieht es sofort.
        self.w.sichern()
        self.assertEqual(self.summe(), self.anfang)


class Rechte(Grund):
    def test_niemand_greift_in_eigenen_besitz_ein(self):
        i = self.biete_an()
        self.nein("admin", B, "administration", was="korrektur", held=self.f["Bela"], grund="Fuer mich selbst", gold=5)
        self.nein("admin", B, "administration", was="auktionAnhalten", auktion=i, grund="Mein eigenes Angebot")
        self.nein("admin", B, "administration", was="kontoSperren", zielkonto=B, grund="Mein eigenes Konto")
        self.ok("admin", D, "administration", was="auktionAnhalten", auktion=i, grund="Fremdes Angebot pruefen")

    def test_fremde_figuren(self):
        b = self.f["Bela"]
        for aktion, f in (("raeumen", dict(nach="lager", ware="holz", menge=1)), ("senden", dict(an="Amelie", betreff="x", text="y")),
                          ("einstellen", dict(ware="holz", menge=1, start=1)), ("haupt", {}), ("sperren", dict(ware="holz", an=True))):
            self.assertIn("nicht zu deinem Konto", self.nein(aktion, A, held=b, **f))
        for aktion in ("figur", "postfach"):
            self.assertIn("nicht zu deinem Konto", self.nein(aktion, A, held=b))

    def test_verwaltung_nach_rolle(self):
        b = self.f["Bela"]
        for rolle in (None, "spieler", "support", "moderation", "Administration"):
            self.assertIn("Recht", self.nein("admin", D, rolle, was="korrektur", held=b, gold=5, grund="Ich will mehr Geld"))
        for rolle in (None, "spieler", "support"):
            self.assertIn("Recht", self.nein("admin", D, rolle, was="figurSperren", held=b, grund="Weil ich es kann"))
        self.assertIn("Recht", self.nein("adminFiguren", D, "spieler"))
        self.assertIn("Grund", self.nein("admin", D, "administration", was="korrektur", held=b, gold=5, grund="kurz"))

    def test_korrektur_ist_begruendet_und_bilanziert(self):
        b = self.f["Bela"]
        self.ok("admin", D, "administration", was="korrektur", held=b, gold=7, grund="Ersatz nach Fehler 12")
        self.ok("admin", D, "administration", was="korrektur", held=b, ware="holz", menge=-3, grund="Doppelte Ware entfernt")
        self.nein("admin", D, "administration", was="korrektur", held=b, gold=-41, grund="Mehr als vorhanden")
        self.nein("admin", D, "administration", was="korrektur", held=b, gold=1, ware="holz", menge=1, grund="Zwei Sachen zugleich")
        k = self.w.buch.db.execute("SELECT sum(gold),sum(CASE WHEN ware='holz' THEN menge END) FROM korrektur").fetchone()
        jetzt = self.summe()
        self.assertEqual((jetzt["gold"]-self.anfang["gold"], jetzt["holz"]-self.anfang["holz"]), tuple(k))
        self.assertEqual(tuple(k), (7, -3))

    def test_sperre_wirkt_im_spiel_und_im_web(self):
        h, b = self.komm("Bela"), self.f["Bela"]
        self.ok("admin", D, "moderation", was="figurSperren", held=b, bis=Welt.jetzt+100, grund="Belästigung im Dorf")
        self.assertEqual(self.w.hinaus, {b})
        self.w.weg(h)
        with self.assertRaises(Halt): self.komm("Bela")
        self.assertIn("gesperrt", self.nein("einstellen", B, held=b, ware="holz", menge=1, start=1))
        Welt.jetzt += 101
        self.w.weg(self.komm("Bela"))
        self.ok("admin", D, "moderation", was="kontoSperren", zielkonto=B, grund="Mehrfach aufgefallen")
        with self.assertRaises(Halt): self.komm("Bela")
        self.ok("admin", D, "moderation", was="kontoEntsperren", zielkonto=B, grund="Einspruch angenommen")
        self.komm("Bela")

    def test_namen(self):
        b = self.f["Bela"]
        for name in ("Amelie", "amelie", "Seraphine", "A", "x"*24):
            self.nein("admin", D, "moderation", was="umbenennen", held=b, name=name, grund="Name angepasst")
        self.ok("admin", D, "moderation", was="umbenennen", held=b, name="Belinda", grund="Name angepasst")
        with self.assertRaises(Halt):
            self.w.neu(dict(typ="beitritt", version=1, name="Bela", rolle="magie", form="w"))
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM akteur WHERE name='bela'").fetchone()[0], 0)

    def test_entfernen_und_wiederherstellen(self):
        b = self.f["Bela"]
        i = self.biete_an()
        self.ok("admin", D, "administration", was="entfernen", held=b, grund="Versehen nachstellen")
        self.assertEqual(self.ok("uebersicht", B), [])
        self.ok("kaufen", A, auktion=i, preis=20)
        self.ok("admin", D, "administration", was="wiederherstellen", held=b, grund="Versehen rückgängig")
        self.assertEqual(self.ok("postfach", B, held=b)["sendungen"][0]["gold"], 19)
        self.assertEqual(self.summe(), self.anfang)

    def test_kopplung(self):
        h, _ = self.w.neu(dict(typ="beitritt", version=1, name="Dora", rolle="magie", form="w"))
        code = self.w.tun(h, dict(typ="webcode", nr=1)).split()[-1]
        self.nein("verbinden", B, code="AAAAA-AAAAA")
        Welt.jetzt += 601
        self.nein("verbinden", B, code=code)
        code = self.w.tun(h, dict(typ="webcode", nr=2)).split()[-1]
        self.ok("verbinden", B, code=code.lower())
        self.nein("verbinden", C, code=code)
        with self.assertRaises(Halt): self.w.tun(h, dict(typ="webcode", nr=3))

    def test_konto_aufloesen(self):
        self.ok("aufloesen", A)
        self.assertEqual(self.ok("uebersicht", A), [])
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM zuordnung WHERE konto=?", (A,)).fetchone()[0], 0)
        self.assertEqual(self.summe(), self.anfang)


class Leitung(Grund):
    async def frage(self, port, d, schluessel=b"x"*32, roh=None):
        r, s = await asyncio.open_connection("127.0.0.1", port)
        inhalt = json.dumps(d).encode()
        s.write(roh or siegel(schluessel, inhalt).encode()+b" "+inhalt+b"\n")
        zeile = await r.readline()
        s.close()
        return json.loads(zeile.split(b" ", 1)[1]) if zeile else None

    def paket(self, aktion, konto, **f):
        return dict(aktion=aktion, konto=konto, kennung=secrets.token_urlsafe(16), marke=secrets.token_hex(8), zeit=time.time(), felder=f)

    def test_vierzig_gleichzeitige_kaeufe(self):
        ids = [self.biete_an(menge=1, start=1, sofort=2) for _ in range(5)]
        async def lauf():
            netz = await self.web.dienst(0)
            port = netz.sockets[0].getsockname()[1]
            fragen = [self.frage(port, self.paket("kaufen", k, auktion=i, preis=2)) for i in ids for k in (A, C)*4]
            random.Random(3).shuffle(fragen)
            r = await asyncio.gather(*fragen)
            netz.close()
            return r
        r = asyncio.run(lauf())
        self.assertEqual((len(r), sum(x["ok"] for x in r)), (40, 5))
        self.assertEqual(self.held("Amelie").gold+self.held("Cora").gold, 80-10)
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM auktion WHERE stand='verkauft'").fetchone()[0], 5)
        self.assertEqual(self.summe(), self.anfang)

    def test_siegel_und_wiederholung(self):
        async def lauf():
            netz = await self.web.dienst(0)
            port = netz.sockets[0].getsockname()[1]
            d = self.paket("uebersicht", A)
            erste = await self.frage(port, d)
            zweite = await self.frage(port, d)
            falsch = await self.frage(port, self.paket("uebersicht", A), b"y"*32)
            alt = await self.frage(port, dict(self.paket("uebersicht", A), zeit=time.time()-600))
            muell = await self.frage(port, None, roh=b"\xff\xfe kaputt\n")
            netz.close()
            return erste, zweite, falsch, alt, muell
        erste, *rest = asyncio.run(lauf())
        self.assertEqual(len(erste["daten"]), 2)
        self.assertEqual(rest, [None]*4)


class Dauerlauf(Grund):
    def test_zufaellige_vorgaenge(self):
        """Zweitausend zufällige Vorgänge, dazwischen Fristen und Neustarts. Die Bilanz stimmt nach jedem Schritt."""
        z = random.Random(7)
        namen = {"Amelie":A, "Anton":A, "Bela":B, "Cora":C}
        stuecke = [self.stueck(n) for n in ("Bela", "Cora", "Bela")]
        gut = 0
        for n in range(2000):
            name = z.choice(list(namen)); konto, held = namen[name], self.f[name]
            ware, ort = z.choice(("holz", "stein", "korn", "trank")), z.choice(("tasche", "lager"))
            offen = self.ok("suche")["angebote"]
            was = z.choice(("raeumen", "raeumen", "senden", "holen", "holen", "holen", "einstellen", "bieten", "kaufen", "ablehnen", "zurueckziehen", "zeit"))
            if was=="raeumen": f = dict(held=held, nach=ort, ware=ware, menge=z.randint(1, 8))
            elif was=="senden": f = dict(held=held, an=z.choice(list(namen)), betreff="Probe", text="", gold=z.randint(0, 5), quelle=ort,
                                         **(dict(stueck=z.choice(stuecke)) if z.random()<.4 else dict(ware=ware, menge=z.randint(0, 5))))
            elif was in ("holen", "ablehnen"):
                p = [s for s in self.ok("postfach", konto, held=held)["sendungen"] if not s["abgeholt"]]
                if not p: continue
                f = dict(held=held, sendung=z.choice(p)["id"], **(dict(ziel=ort) if was=="holen" else {}))
            elif was=="einstellen": f = dict(held=held, quelle=ort, start=z.randint(1, 9), sofort=z.choice((None, 9, 15)),
                                             **(dict(stueck=z.choice(stuecke)) if z.random()<.4 else dict(ware=ware, menge=z.randint(1, 5))))
            elif was in ("bieten", "kaufen", "zurueckziehen"):
                if not offen: continue
                a = z.choice(offen)
                f = dict(auktion=a["id"], **({"bieten":dict(betrag=a["mindestens"]+z.randint(0, 2)), "kaufen":dict(preis=a["sofort"] or 1)}.get(was, {})))
            else:
                Welt.jetzt += z.choice((600, 7200, 40000, 40000, 900000))
                self.w.auktion.faellig(); self.w.post.faellig()
                if z.random()<.15:
                    s = self.w.welt_sichern(); self.w.pause()
                    self.w = Welt(":memory:", alles, s); self.web = Webzugang(self.w, b"x"*32)
                f = None
            if f is not None:
                r = self.ruf(was, konto, **f)
                self.assertNotIn("fehler", r, (was, f))
                gut += r["ok"]
            self.assertEqual(self.summe(), self.anfang, (n, was, f))
        self.assertGreater(gut, 400)
        db = self.w.buch.db
        self.assertEqual(db.execute("SELECT count(*) FROM stueck").fetchone()[0], 3)
        for i, ort, bezug in db.execute("SELECT id,ort,bezug FROM stueck").fetchall():
            if ort=="auktion": self.assertEqual(db.execute("SELECT stand FROM auktion WHERE id=? AND stueck=?", (bezug, i)).fetchone()[0], "offen")
            if ort=="post": self.assertEqual(db.execute("SELECT abgeholt FROM sendung WHERE id=?", (bezug,)).fetchone()[0], 0)


if __name__=="__main__":
    unittest.main()
