"""Gilden: Gründung, Namen, Ränge, Nachfolge, Missbrauch, Gleichzeitigkeit. Aufruf im Ordner Server: python -B -m unittest test_gilden"""
import json
import pathlib
import sqlite3
import tempfile
import unittest
from unittest.mock import patch

import gilden
import namen
from dienst import Dienst, Leitung
from test_besitz import A, B, D, alles
from test_freunde import NAMEN, Freundegrund, verbunden
from welt import Welt


class Gildengrund(Freundegrund):
    def takt(self, s=3.):
        super().takt(s)
        self.w.meldungen.clear()
        self.w.gilden.tick(s)

    def gilde(self, h):
        self.tu(h, "gilde")
        return self.post_an(h, "gilde")[-1]

    def raenge(self, h):
        return {m["name"]:m["rang"] for m in self.gilde(h)["mitglieder"]}

    def dazu(self, h, q):
        self.tu(h, "gildeEinladen", name=q.name)
        self.tu(q, "gildeAntwort", gilde=self.gilde(q)["einladungen"][0]["gilde"], ja=True)

    def drei(self):
        """Amelie leitet, Bela vertritt, Cora ist Mitglied."""
        self.tu(self.a, "gildeGruenden", name="Flutwacht"); self.dazu(self.a, self.b); self.dazu(self.a, self.c)
        self.tu(self.a, "gildeRang", figur=self.b.id, rang="vertretung")

    def zahl(self, tabelle):
        return self.w.buch.db.execute(f"SELECT count(*) FROM {tabelle}").fetchone()[0]


class Gilden(Gildengrund):
    def test_gruenden_einladen_beitreten(self):
        self.assertIn("gegründet", self.tu(self.a, "gildeGruenden", name=" Flutwacht "))
        p = self.gilde(self.a); self.assertEqual((p["name"], p["rang"], len(p["mitglieder"])), ("Flutwacht", "leitung", 1))
        self.assertIn("schon zu einer", self.nicht(self.a, "gildeGruenden", name="Zweite"))
        self.tu(self.a, "gildeEinladen", name="Bela")
        r = self.post_an(self.b, "gilde")[0]["einladungen"]
        self.assertEqual((r[0]["name"], r[0]["vonName"]), ("Flutwacht", "Amelie")); self.assertEqual(self.zahl("gildenmitglied"), 1)
        self.assertIn("schon eingeladen", self.nicht(self.a, "gildeEinladen", name="Bela"))
        self.nicht(self.c, "gildeAntwort", gilde=p["id"], ja=True)
        self.tu(self.b, "gildeAntwort", gilde=p["id"], ja=True)
        self.assertEqual(self.raenge(self.a), {"Amelie":"leitung", "Bela":"mitglied"})
        self.nicht(self.b, "gildeAntwort", gilde=p["id"], ja=True)
        self.assertIn("Vertretung", self.nicht(self.b, "gildeEinladen", name="Cora"))

    def test_namen(self):
        self.tu(self.a, "gildeGruenden", name="Flutwacht")
        for n in ("flutwacht", "Flut-Wacht", "FIutwacht", "Lyra", "Hurensohn", "Admin", "", None, 5, "x"*24, "A\nB"):
            vorher = self.w.buch.pruefsumme()
            self.nicht(self.b, "gildeGruenden", name=n); self.assertEqual(vorher, self.w.buch.pruefsumme(), n)
        self.tu(self.b, "namefrei", name="Flutwacht", art="gilde"); self.assertFalse(self.post_an(self.b, "namefrei")[0]["frei"])
        self.tu(self.b, "gildeGruenden", name="Amelie")  # Figuren und Gilden dürfen gleich heißen.

    def test_schild_und_alte_felder(self):
        self.tu(self.a, "gildeGruenden", name="Flutwacht")
        self.assertEqual(self.w.schild, {self.a.id:"Flutwacht"}); self.assertNotIn("Flutwacht", str(self.a.daten()))
        class Ws: pass
        s = Dienst(self.w); l = s.kanal[self.b.id] = Leitung(Ws(), self.b); l.teilbild = True
        s.versende()
        def figuren(p, feld): return {f["id"]:f.get("gilde") for f in json.loads(p)[feld] if f["id"]<1000000}
        self.assertEqual(figuren(l.raum, "figuren"), {self.a.id:"Flutwacht", self.b.id:None, self.c.id:None})
        l.raum = None; l.fifo.clear()
        self.tu(self.a, "gildeAufloesen", name="Flutwacht"); self.w.takt += 1; s.versende()
        neu = [p for p in l.fifo if '"wechsel"' in p]
        self.assertEqual(figuren(neu[-1], "neu"), {self.a.id:None})

    def test_raenge(self):
        self.drei()
        for h, typ, f in ((self.b, "gildeRang", dict(figur=self.c.id, rang="vertretung")), (self.c, "gildeEntlassen", dict(figur=self.b.id)), (self.b, "gildeEntlassen", dict(figur=self.a.id)),
                          (self.b, "gildeEntlassen", dict(figur=self.b.id)), (self.b, "gildeAufloesen", dict(name="Flutwacht")), (self.a, "gildeRang", dict(figur=self.a.id, rang="mitglied")),
                          (self.a, "gildeRang", dict(figur=self.c.id, rang="kaiser")), (self.a, "gildeRang", dict(figur=self.c.id, rang=2)), (self.a, "gildeRang", dict(figur=self.f["Dana"], rang="mitglied")),
                          (self.a, "gildeEntlassen", dict(figur=self.f["Dana"])), (self.a, "gildeAufloesen", dict(name="flutwacht")), (self.a, "gildeVerlassen", {})):
            self.nicht(h, typ, **f)
        self.tu(self.b, "gildeEntlassen", figur=self.c.id); self.assertEqual(self.post_an(self.c, "gilde")[0]["id"], 0)
        self.tu(self.a, "gildeRang", figur=self.b.id, rang="leitung")
        self.assertEqual(self.raenge(self.a), {"Bela":"leitung", "Amelie":"vertretung"})
        self.tu(self.a, "gildeVerlassen"); self.tu(self.b, "gildeVerlassen")
        self.assertEqual((self.zahl("gilde"), self.zahl("gildenmitglied"), self.w.schild), (0, 0, {}))
        self.assertIn("ruht", self.w.namensfrage("Flutwacht", "gilde")["grund"])

    def test_pause_zwischen_gruendungen(self):
        self.tu(self.a, "gildeGruenden", name="Flutwacht"); self.tu(self.a, "gildeVerlassen")
        self.assertIn("nach einem Tag", self.nicht(self.a, "gildeGruenden", name="Zweite"))
        self.w.weg(self.a); self.assertIn("nach einem Tag", self.nicht(self.komm("Anton"), "gildeGruenden", name="Zweite"))
        Welt.jetzt += gilden.GRUENDUNGSPAUSE+1
        self.tu(self.w.held[self.f["Anton"]], "gildeGruenden", name="Zweite")
        self.nicht(self.c, "gildeGruenden", name="Flutwacht"); Welt.jetzt += namen.RUHE
        self.tu(self.c, "gildeGruenden", name="Flutwacht")

    def test_ablehnen_ausblenden_verraten_nichts(self):
        self.tu(self.a, "gildeGruenden", name="Flutwacht"); self.tu(self.a, "gildeEinladen", name="Bela")
        g = self.gilde(self.a); vorher = g, self.nicht(self.a, "gildeEinladen", name="Bela")
        self.tu(self.b, "gildeAntwort", gilde=g["id"], ja=False)
        self.assertEqual(vorher, (self.gilde(self.a), self.nicht(self.a, "gildeEinladen", name="Bela"))); self.assertEqual(self.gilde(self.b)["einladungen"], [])
        self.tu(self.c, "chatAusblenden", figur=self.a.id, an=True)
        self.assertIn("verschickt", self.tu(self.a, "gildeEinladen", name="Cora"))
        self.assertEqual(self.post_an(self.c, "gilde"), []); self.assertEqual(self.gilde(self.c)["einladungen"], [])

    def test_fristen_und_mengen(self):
        self.tu(self.a, "gildeGruenden", name="Flutwacht")
        with patch.object(gilden, "OFFENE", 1):
            self.tu(self.a, "gildeEinladen", name="Bela"); self.assertIn("offene", self.nicht(self.a, "gildeEinladen", name="Cora"))
        with patch.object(gilden, "HOECHSTENS", 1):
            self.assertIn("voll", self.nicht(self.b, "gildeAntwort", gilde=self.gilde(self.a)["id"], ja=True)); self.assertIn("voll", self.nicht(self.a, "gildeEinladen", name="Cora"))
        Welt.jetzt += gilden.FRIST+1
        self.nicht(self.b, "gildeAntwort", gilde=self.gilde(self.a)["id"], ja=True); self.takt(3700.); self.assertEqual(self.zahl("gildenruf"), 0)
        self.tu(self.a, "gildeEinladen", name="Bela")
        for _ in range(12): letzter = self.nicht(self.a, "gildeEinladen", name="Gibtsnicht")
        self.assertIn("viele Anfragen", letzter)

    def test_gildenchat(self):
        self.assertIn("keiner Gilde", self.stummer(self.a, kanal="gilde"))
        self.drei(); self.b.x += 500; self.spaeter()
        r = self.sag(self.a, "Treffen am Altar", "gilde"); self.assertEqual(set(r), {self.a.id, self.b.id, self.c.id}); self.assertEqual(r[self.b.id]["kanal"], "gilde")
        self.tu(self.c, "chatMelden", nachricht=r[self.c.id]["id"], grund="Anderes")
        self.tu(self.c, "chatAusblenden", figur=self.a.id, an=True); self.w.weg(self.b)
        self.assertEqual(set(self.sag(self.a, "Noch jemand?", "gilde")), {self.a.id})
        d = self.im_dienst("moderation")
        self.assertIn("keiner Gilde", self.stummer(d, kanal="gilde"))

    def test_anwesenheit(self):
        self.drei(); self.takt(); self.w.weg(self.b); self.takt()
        self.assertEqual(self.post_an(self.a, "gildenmitglied"), [dict(typ="gildenmitglied", id=self.b.id, name="Bela", da=False)])
        self.b = self.komm("Bela"); self.takt(); self.assertTrue(self.post_an(self.c, "gildenmitglied")[0]["da"])
        self.tu(self.b, "chatAusblenden", figur=self.c.id, an=True)
        self.assertEqual({m["name"]:m["da"] for m in self.gilde(self.c)["mitglieder"]}, {"Amelie":True, "Bela":False, "Cora":True})

    def test_nachfolge(self):
        self.drei(); self.w.weg(self.a)
        self.ok("aufloesen", A)
        self.assertEqual(self.raenge(self.b), {"Bela":"leitung", "Cora":"mitglied"})
        self.w.weg(self.b)
        self.ok("admin", D, "administration", was="entfernen", held=self.b.id, grund="Zum Testen entfernt")
        self.assertEqual(self.raenge(self.c), {"Cora":"leitung"})
        self.ok("admin", D, "administration", was="wiederherstellen", held=self.b.id, grund="Zum Testen zurück")
        self.assertEqual(self.gilde(self.komm("Bela"))["id"], 0)
        self.w.weg(self.c); self.w.entfernen(self.c.id); self.takt(3700.)
        self.assertEqual((self.zahl("gilde"), self.w.schild), (0, {}))

    def test_abbruch(self):
        for typ, h, f in (("gildeGruenden", self.a, dict(name="Flutwacht")), ("gildeEinladen", self.a, dict(name="Bela")), ("gildeAntwort", self.b, dict(gilde=1, ja=True)),
                          ("gildeRang", self.a, dict(figur=self.b.id, rang="leitung")), ("gildeEntlassen", self.b, dict(figur=self.a.id)), ("gildeVerlassen", self.b, {})):
            summe, schild = self.w.buch.pruefsumme(), dict(self.w.schild)
            with patch.object(self.w.buch, "quittieren", side_effect=OSError), self.assertRaises(OSError): self.tu(h, typ, **f)
            self.assertEqual((summe, schild), (self.w.buch.pruefsumme(), self.w.schild), typ); self.assertEqual(self.w.meldungen, [])
            h.nr -= 1
            r = self.tu(h, typ, **f); self.assertEqual(r, self.w.tun(h, dict(self.letzte)))
            self.assertLessEqual(self.w.buch.db.execute("SELECT count(*) FROM gildenmitglied WHERE rang=2").fetchone()[0], 1)

    def test_umbenennen_durch_die_moderation(self):
        self.drei(); g = self.gilde(self.a)["id"]
        f = dict(was="gildeUmbenennen", gilde=g, name="Glockenwacht", grund="Der Name stört andere")
        self.assertIn("Recht", self.nein("admin", D, "support", **f)); self.assertIn("jemand anderes", self.nein("admin", A, "administration", **f))
        self.nein("admin", D, "moderation", **(f|dict(name="Hurensohn"))); self.nein("admin", D, "moderation", **(f|dict(gilde=99))); self.nein("admin", D, "moderation", **(f|dict(name="Flutwacht")))
        self.nein("adminGilden", D, "support")
        self.ok("admin", D, "moderation", **f)
        self.assertEqual((self.gilde(self.c)["name"], self.w.schild[self.c.id]), ("Glockenwacht",)*2); self.assertIn("ruht", self.w.namensfrage("Flutwacht", "gilde")["grund"])
        self.assertIn("Glockenwacht", str(self.w.post.liste(self.a.id))); self.assertIn("Gilde 1", [z[3] for z in self.protokoll()])
        self.assertEqual([(x["name"], x["mitglieder"], x["leitname"]) for x in self.ok("adminGilden", D, "moderation")], [("Glockenwacht", 3, "Amelie")])
        d = self.im_dienst("moderation"); self.nicht(d, "leitung", was="gildeUmbenennen", ziel=g, grund="Der Name stört", name="Xaver")

    def test_neustart_und_alte_welt(self):
        self.drei(); self.w.sichern(); daten = self.w.buch.db.serialize()
        for ohne in (False, True):
            with tempfile.TemporaryDirectory() as o:
                pfad = pathlib.Path(o, "welt.db"); q = sqlite3.connect(pfad); m = sqlite3.connect(":memory:"); m.deserialize(daten)
                if ohne:
                    for t in ("gildenruf", "gildenmitglied", "gildengruendung", "gilde"): m.execute("DROP TABLE "+t)
                    m.commit()
                m.backup(q); q.close(); m.close()
                w = Welt(pfad, alles); h = w.neu(dict(typ="beitritt", version=1, ticket=self.ticket["Bela"]))[0]; w.stand(h)
                p = [p for i, p in w.meldungen if p["typ"]=="gilde"][0]
                self.assertEqual((p["name"], p["rang"], len(w.schild)), ("", "", 0) if ohne else ("Flutwacht", "vertretung", 3))
                w.pause()

    def test_gleichzeitig_ueber_echte_verbindungen(self):
        """Alle wollen denselben Namen. Eine gründet, lädt alle ein, alle nehmen doppelt an."""
        for h in (self.a, self.b, self.c): self.w.weg(h)
        async def einer(tu, bis, n, i):
            if (await tu("gildeGruenden", name="Flutwacht"))["typ"]=="ok":
                for q in NAMEN:
                    if q!=n: assert (await tu("gildeEinladen", name=q))["typ"]=="ok"
                return True
            while True:
                r = (await bis("gilde"))["einladungen"]
                if r: break
            assert (await tu("gildeAntwort", gilde=r[0]["gilde"], ja=True))["typ"]=="ok"
            return (await tu("gildeAntwort", gilde=r[0]["gilde"], ja=True))["typ"]=="ok"
        self.assertEqual(sum(verbunden(self.w, NAMEN, einer)), 1)
        self.assertEqual((self.zahl("gilde"), self.zahl("gildenmitglied"), self.zahl("gildenruf")), (1, 6, 0))

    def test_besitz_bleibt_unberuehrt(self):
        vorher = self.summe(); self.drei(); self.tu(self.a, "gildeAufloesen", name="Flutwacht"); self.assertEqual(vorher, self.summe())


if __name__=="__main__":
    unittest.main()
