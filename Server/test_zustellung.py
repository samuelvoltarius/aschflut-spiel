"""Zustellung über die eine Post: Kein Stück, keine Ware und keine Münze entsteht doppelt oder verschwindet.

Jeder Schritt wird an jeder schreibenden Anweisung einmal abgebrochen und danach mit derselben Kennung wiederholt.
Aufruf im Ordner Server: python -B -m unittest test_zustellung
"""
import logging
import re
import secrets
import unittest
from pathlib import Path
from types import SimpleNamespace

import besitz
import test_besitz as t
from besitz import Buchung
from kern import GEGNER_AB
from post import PAKETZEIT
from test_besitz import A, B, C
from webzugang import Webzugang
from welt import Welt

try:
    import beute
except ImportError:  # Beuteverteilung (O17) ist in diesem Stand noch nicht enthalten.
    beute = None


class Bruch:
    """Datenbank, deren n-te schreibende Anweisung scheitert."""
    def __init__(self, echt, bei): self.echt, self.bei, self.n = echt, bei, 0
    def __getattr__(self, k): return getattr(self.echt, k)

    def zaehle(self):
        self.n += 1
        if self.n==self.bei:
            raise OSError("Platte voll")

    def execute(self, sql, *a):
        if sql.split()[0] in ("INSERT", "UPDATE", "DELETE", "COMMIT"):
            self.zaehle()
        return self.echt.execute(sql, *a)

    def executemany(self, sql, *a):
        self.zaehle()
        return self.echt.executemany(sql, *a)


class Grund(t.Grund):
    def setUp(self):
        super().setUp()
        logging.disable(logging.ERROR)
        self.addCleanup(logging.disable, logging.NOTSET)

    def heil(self, stuecke):
        """Bilanz stimmt, und jedes Stück liegt genau dort, wo seine Zeile es sagt."""
        db = self.w.buch.db
        self.assertEqual(self.summe(), self.anfang)
        self.assertEqual(db.execute("SELECT count(*) FROM stueck").fetchone()[0], stuecke)
        self.assertEqual(db.execute("""SELECT count(*) FROM stueck s WHERE ort='post' AND NOT EXISTS
            (SELECT 1 FROM sendung p WHERE p.id=s.bezug AND p.an=s.besitzer AND p.abgeholt=0 AND p.weg=0)""").fetchone()[0], 0)
        self.assertEqual(db.execute("""SELECT count(*) FROM stueck s WHERE ort='auktion' AND NOT EXISTS
            (SELECT 1 FROM auktion a WHERE a.id=s.bezug AND a.stueck=s.id AND a.stand IN ('offen','angehalten'))""").fetchone()[0], 0)

    def ueberall(self, tu, stuecke):
        """`tu` sagt, ob es gelang. Jeder Abbruch davor lässt die Welt unverändert."""
        echt, stelle = self.w.buch.db, 0
        while True:
            stelle += 1
            vorher = self.w.buch.pruefsumme()
            self.w.buch.db = Bruch(echt, stelle)
            try: gut = tu()
            except OSError: gut = False
            finally: self.w.buch.db = echt
            if gut:
                break
            self.assertEqual(self.w.buch.pruefsumme(), vorher, stelle)
            self.assertFalse(self.w.gesperrt)
        self.assertGreater(stelle, 3)
        self.heil(stuecke)

    def schritt(self, stuecke, aktion, konto, **f):
        """Abbruch überall, Erfolg, Doppelklick und dasselbe Formular aus einem zweiten Fenster."""
        k, r = secrets.token_urlsafe(16), {}
        def tu():
            r.update(self.ruf(aktion, konto, kennung=k, **f))
            self.assertTrue(r["ok"] or r.get("fehler"), r)
            return r["ok"]
        self.ueberall(tu, stuecke)
        stand = self.w.buch.pruefsumme()
        self.assertEqual(self.ok(aktion, konto, kennung=k, **f), r["daten"])
        self.assertEqual(self.w.buch.pruefsumme(), stand)
        if aktion!="bieten":
            self.nein(aktion, konto, **f)
        return r["daten"]

    def wo(self, s):
        return tuple(self.w.buch.db.execute("SELECT besitzer,ort FROM stueck WHERE id=?", (s,)).fetchone())

    def brief(self, konto, name, art):
        return next(x for x in self.ok("postfach", konto, held=self.f[name])["sendungen"] if x["art"]==art and not x["abgeholt"])


class Wege(Grund):
    def test_stueck_durch_alle_haende(self):
        s, f = self.stueck(), self.f
        i = self.schritt(1, "einstellen", B, held=f["Bela"], stueck=s, start=5, sofort=20)["auktion"]
        self.schritt(1, "zurueckziehen", B, auktion=i)
        self.schritt(1, "holen", B, held=f["Bela"], sendung=self.brief(B, "Bela", "auktion")["id"], ziel="lager")
        i = self.schritt(1, "einstellen", B, held=f["Bela"], stueck=s, quelle="lager", start=5, sofort=20)["auktion"]
        self.schritt(1, "bieten", C, auktion=i, betrag=6)
        self.schritt(1, "kaufen", A, auktion=i, preis=20)
        self.schritt(1, "holen", A, held=f["Amelie"], sendung=self.brief(A, "Amelie", "auktion")["id"], ziel="tasche")
        self.assertEqual(self.wo(s), (f["Amelie"], "tasche"))
        p = self.schritt(1, "senden", A, held=f["Amelie"], an="Cora", betreff="Für dich", text="", stueck=s)["sendung"]
        Welt.jetzt += PAKETZEIT
        self.schritt(1, "ablehnen", C, held=f["Cora"], sendung=p)
        self.schritt(1, "holen", A, held=f["Amelie"], sendung=self.brief(A, "Amelie", "ruecksendung")["id"], ziel="lager")
        self.assertEqual(self.wo(s), (f["Amelie"], "lager"))

    def test_abholen_im_spiel_und_im_web(self):
        """Dieselbe Sendung in beiden Oberflächen: Nur der erste Griff zählt."""
        self.ok("senden", A, held=self.f["Anton"], an="Amelie", betreff="Holz", text="", ware="holz", menge=2, gold=3)
        n, h = self.brief(A, "Amelie", "paket")["id"], self.komm("Amelie")
        self.w.markt.ort = lambda h:True
        d = dict(typ="postHolen", nr=h.nr+1, sendung=n)
        self.assertEqual((self.w.tun(h, d), self.w.tun(h, d)), ("Abgeholt.", "Abgeholt."))
        self.assertIn("schon abgeholt", self.nein("holen", A, held=h.id, sendung=n, ziel="lager"))
        self.heil(0)

    def test_volles_postfach_nimmt_auktionen(self):
        """Die Grenze gilt für fremde Post. Käufe und Beute kommen immer an."""
        with self.w.buch.db as db:
            db.executemany("""INSERT INTO sendung(art,von,vonname,an,betreff,inhalt,gold,gesendet,zustellung) VALUES(?,0,'',?,'','',0,1,1)""",
                           [("beute", self.f["Cora"])]*60+[("auktion", self.f["Cora"])]*60+[("brief", self.f["Cora"])]*99)
        self.ok("senden", B, held=self.f["Bela"], an="Cora", betreff="Hallo", text="Letzter Platz")
        self.assertIn("voll", self.nein("senden", B, held=self.f["Bela"], an="Cora", betreff="Hallo", text="Zu viel"))
        i = self.biete_an()
        self.ok("kaufen", C, auktion=i, preis=20)
        self.heil(0)

    def test_gegenstandsstufe_wie_im_spiel(self):
        self.assertEqual([besitz.gegenstandsstufe(*x) for x in ((0, 1), (3, 5), (4, 20))], [17, 50, 118])
        quelle = Path(__file__).parent.parent/"Spiel"/"Gegenstandsstufe.cs"
        if quelle.exists():
            formel = re.search(r"Einheit\(int rang,int stufe\)=>([\d.+*()\-a-z]+);", quelle.read_text("utf8"))[1]
            for r in range(6):
                for s in range(1, 27):
                    self.assertEqual(besitz.gegenstandsstufe(r, s), int(10*eval(formel, {}, dict(rang=r, stufe=s))+.5))
                    if beute: self.assertEqual(besitz.gegenstandsstufe(r, s), int(10*beute.wert(r, s)+.5))
        self.ok("einstellen", B, held=self.f["Bela"], stueck=self.stueck(), start=5)
        self.biete_an()
        r = self.ok("suche", sort="stufe")["angebote"]
        self.assertEqual([x["stueck"] and x["stueck"]["gegenstandsstufe"] for x in r], [besitz.gegenstandsstufe(2, 5), None])


@unittest.skipUnless(beute, "Beuteverteilung (O17) fehlt in diesem Stand")
class Beutepost(Grund):
    def setUp(self):
        super().setUp()
        self.i = self.f["Bela"]
        with self.w.buch.db as db:  # Volle Tasche: Der Fund muss zur Post.
            db.executemany("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES('satz0_platz0',0,1,?,'tasche')", [(self.i,)]*besitz.TASCHENPLAETZE)
        self.w.beute.zufall = SimpleNamespace(random=lambda:0., choices=lambda a, g:[3], choice=lambda a:a[0], sample=lambda a, n:[50]*n)
        def fund():
            with Buchung(self.w) as b:
                self.w.beute.fund(b, SimpleNamespace(id=GEGNER_AB, stufe=5, runde=1), [self.i], {})
                b.beleg(self.i, "jagd", {})
            return True
        self.ueberall(fund, 31)
        self.s = self.w.buch.db.execute("SELECT stueck FROM beutelos").fetchone()[0]
        self.p = self.brief(B, "Bela", "beute")

    def test_beute_abholen_und_verkaufen(self):
        self.assertEqual((self.p["danach"], self.p["frist"], self.p["stuecke"][0]["gegenstandsstufe"]), ("lager", Welt.jetzt+beute.ABHOLZEIT, 50))
        self.assertIn("ungeöffnetes Paket", self.nein("ablehnen", B, held=self.i, sendung=self.p["id"]))
        self.assertIn("Erst den Anhang", self.nein("wegwerfen", B, held=self.i, sendung=self.p["id"]))
        self.nein("einstellen", B, held=self.i, stueck=self.s, start=5)
        self.nein("holen", B, held=self.i, sendung=self.p["id"], ziel="tasche")
        self.schritt(31, "holen", B, held=self.i, sendung=self.p["id"], ziel="lager")
        Welt.jetzt += beute.ABHOLZEIT
        self.w.post.faellig()
        self.assertEqual(self.wo(self.s), (self.i, "lager"))
        i = self.schritt(31, "einstellen", B, held=self.i, stueck=self.s, quelle="lager", start=5, sofort=9)["auktion"]
        self.schritt(31, "kaufen", C, auktion=i, preis=9)
        self.schritt(31, "holen", C, held=self.f["Cora"], sendung=self.brief(C, "Cora", "auktion")["id"], ziel="lager")
        self.assertEqual(self.wo(self.s), (self.f["Cora"], "lager"))

    def test_frist_zieht_ins_lager(self):
        s = self.w.welt_sichern()
        self.w.pause()
        self.w = Welt(":memory:", t.alles, s)
        self.web = Webzugang(self.w, b"x"*32)
        self.heil(31)
        Welt.jetzt += beute.ABHOLZEIT
        self.ueberall(lambda:self.w.post.faellig()==1, 31)
        self.assertEqual((self.wo(self.s), self.w.post.faellig()), ((self.i, "lager"), 0))
        self.assertIn("nicht mehr da", self.nein("holen", B, held=self.i, sendung=self.p["id"], ziel="lager"))
        self.heil(31)


if __name__=="__main__":
    unittest.main()
