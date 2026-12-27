"""Freundesliste: Zustimmung, Verschwiegenheit, Mengen, Abbruch, Neustart. Aufruf im Ordner Server: python -B -m unittest test_freunde"""
import asyncio
import json
import unittest
from unittest.mock import patch

import freunde
from dienst import Dienst
from test_besitz import A, B, D, alles
from test_chat import Chatgrund
from welt import Welt


class Freundegrund(Chatgrund):
    def setUp(self):
        super().setUp()
        for h in (self.a, self.b, self.c): self.w.stand(h)
        self.takt()

    def takt(self, s=3.):
        self.w.meldungen.clear()
        self.w.heute += s
        self.w.freunde.tick(s)

    def liste(self, h):
        self.tu(h, "freunde")
        p = self.post_an(h, "freunde")[-1]
        return {q["name"]:q["da"] for q in p["freunde"]}, [q["name"] for q in p["anfragen"]], [q["name"] for q in p["gefragt"]]

    def befreunde(self, h, q):
        self.tu(h, "freundAnfragen", name=q.name); self.tu(q, "freundAntwort", figur=h.id, ja=True)

    def paare(self):
        return [tuple(r) for r in self.w.buch.db.execute("SELECT held,mit FROM freund ORDER BY held,mit")]


def verbunden(w, namen, einer):
    """Echte Verbindungen zugleich. `einer(tu, bis, name, id)` läuft je Figur; tu(typ, **felder) liefert ok oder fehler."""
    from websockets.asyncio.client import connect
    from websockets.asyncio.server import serve
    w.jetzt = Welt.jetzt
    async def lauf():
        s = Dienst(w)
        uhr = asyncio.create_task(s.uhr())
        tor, da = asyncio.Event(), []
        async with serve(s.beitritt, "127.0.0.1", 0, origins=[None], max_size=2048) as netz:
            async def person(n):
                async with connect(f"ws://127.0.0.1:{netz.sockets[0].getsockname()[1]}/welt") as ws:
                    async def bis(*typen):
                        while True:
                            p = json.loads(await asyncio.wait_for(ws.recv(), 10))
                            if p["typ"] in typen: return p
                    await ws.send(json.dumps(dict(typ="beitritt", version=1, name=n, rolle="magie", form="w")))
                    p = await bis("willkommen", "fehler")
                    assert p["typ"]=="willkommen", p
                    nr = p["stand"]
                    async def tu(typ, **f):
                        nonlocal nr
                        nr += 1
                        await ws.send(json.dumps(dict(typ=typ, nr=nr, **f)))
                        return await bis("ok", "fehler")
                    da.append(n)
                    if len(da)==len(namen): tor.set()
                    await tor.wait()
                    return await einer(tu, bis, n, p["id"])
            r = await asyncio.gather(*(person(n) for n in namen))
        s.stop.set(); await uhr
        assert not s.fatal
        return r
    return asyncio.run(asyncio.wait_for(lauf(), 60))


NAMEN = ["Tamdra", "Korgil", "Wulmos", "Nezfur", "Pagdra", "Tamgil"]


class Freunde(Freundegrund):
    def test_alle_fragen_alle_zugleich(self):
        for h in (self.a, self.b, self.c): self.w.weg(h)
        async def einer(tu, bis, n, i):
            return sum([(await tu("freundAnfragen", name=q))["typ"]=="ok" for q in NAMEN if q!=n])
        verbunden(self.w, NAMEN, einer)
        p = self.paare()
        self.assertEqual(len(p), 30); self.assertEqual({(b, a) for a, b in p}, set(p))
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM freundanfrage").fetchone()[0], 0)

    def test_anfrage_zusage_ende(self):
        self.assertIn("verschickt", self.tu(self.a, "freundAnfragen", name="bela"))
        self.assertEqual([q["name"] for q in self.post_an(self.b, "freunde")[0]["anfragen"]], ["Amelie"])
        self.assertEqual(self.liste(self.a), ({}, [], ["Bela"])); self.assertEqual(self.paare(), [])
        self.nicht(self.c, "freundAntwort", figur=self.a.id, ja=True); self.nicht(self.a, "freundAntwort", figur=self.b.id, ja=True)
        self.tu(self.b, "freundAntwort", figur=self.a.id, ja=True)
        self.assertEqual((self.liste(self.a), self.liste(self.b)), (({"Bela":True}, [], []), ({"Amelie":True}, [], [])))
        self.assertIn("schon befreundet", self.nicht(self.a, "freundAnfragen", name="Bela"))
        self.nicht(self.b, "freundAntwort", figur=self.a.id, ja=True)
        self.tu(self.b, "freundEnde", figur=self.a.id)
        self.assertEqual(self.post_an(self.a, "freunde")[0]["freunde"], []); self.assertEqual(self.paare(), [])
        self.nicht(self.a, "freundEnde", figur=self.b.id)

    def test_anfragen_kreuzen_sich(self):
        self.tu(self.a, "freundAnfragen", name="Bela")
        self.assertIn("Freundesliste", self.tu(self.b, "freundAnfragen", name="Amelie"))
        self.assertEqual(self.paare(), [(self.a.id, self.b.id), (self.b.id, self.a.id)])

    def test_abgemeldete_und_anwesenheit(self):
        self.w.weg(self.b); self.takt()
        self.tu(self.a, "freundAnfragen", name="Bela")
        self.b = self.komm("Bela"); self.w.meldungen.clear(); self.w.stand(self.b)
        self.assertEqual(len(self.post_an(self.b, "freunde")[0]["anfragen"]), 1)
        self.tu(self.b, "freundAntwort", figur=self.a.id, ja=True); self.takt()
        self.w.weg(self.b); self.takt()
        self.assertEqual(self.post_an(self.a, "freund"), [dict(typ="freund", id=self.b.id, name="Bela", da=False)])
        self.assertEqual(self.liste(self.a)[0], {"Bela":False})
        self.b = self.komm("Bela"); self.takt()
        self.assertTrue(self.post_an(self.a, "freund")[0]["da"]); self.assertEqual(self.post_an(self.c, "freund"), [])

    def test_fluestern_mit_freunden(self):
        self.stummer(self.a, "Hallo du", "fluestern", "Bela")
        self.befreunde(self.a, self.b)
        self.assertEqual(set(self.sag(self.a, "Hallo du", "fluestern", "Bela")), {self.a.id, self.b.id})
        self.tu(self.b, "freundEnde", figur=self.a.id)
        self.spaeter()
        self.stummer(self.a, "Noch da?", "fluestern", "Bela")

    def test_ablehnung_bleibt_geheim(self):
        self.tu(self.a, "freundAnfragen", name="Bela")
        offen = self.liste(self.a), self.nicht(self.a, "freundAnfragen", name="Bela")
        self.tu(self.b, "freundAntwort", figur=self.a.id, ja=False)
        self.assertEqual([i for i, p in self.w.meldungen if i==self.a.id], [])
        self.assertEqual(offen, (self.liste(self.a), self.nicht(self.a, "freundAnfragen", name="Bela")))
        self.assertEqual(self.liste(self.b)[1], [])
        # Zurückziehen und neu fragen umgeht die Ablehnung nicht sofort.
        self.tu(self.a, "freundZurueck", figur=self.b.id); self.nicht(self.a, "freundZurueck", figur=self.b.id)
        self.assertIn("nach einem Tag", self.nicht(self.a, "freundAnfragen", name="Bela"))
        # Wer abgelehnt hat, kann selbst fragen.
        self.tu(self.b, "freundAnfragen", name="Amelie"); self.assertEqual(self.liste(self.a)[1], ["Bela"])

    def test_ausgeblendet_merkt_nichts(self):
        anton = None
        self.tu(self.b, "chatAusblenden", figur=self.a.id, an=True)
        self.w.weg(self.a); anton = self.komm("Anton"); self.w.stand(anton)
        self.assertIn("verschickt", self.tu(anton, "freundAnfragen", name="Bela"))
        self.assertEqual(self.post_an(self.b, "freunde"), []); self.assertEqual(self.liste(self.b)[1], [])
        self.assertEqual(self.liste(anton)[2], ["Bela"])
        self.tu(self.b, "chatAusblenden", figur=self.a.id, an=False)
        self.assertEqual(self.liste(self.b)[1], ["Anton"])
        # Ausgeblendete Freunde sehen einen einfach nie im Spiel.
        self.tu(self.b, "freundAntwort", figur=anton.id, ja=True); self.tu(self.b, "chatAusblenden", figur=self.a.id, an=True)
        self.assertFalse(self.post_an(anton, "freunde")[-1]["freunde"][0]["da"])
        self.takt(); self.w.weg(self.b); self.takt()
        self.assertEqual(self.post_an(anton, "freund"), [])
        self.b = self.komm("Bela"); self.takt(); self.assertEqual(self.post_an(anton, "freund"), [])

    def test_unsichtbare_leitung(self):
        d = self.im_dienst("moderation"); self.w.stand(d); self.takt()
        self.befreunde(self.a, d); self.takt()
        self.tu(d, "leitung", was="beobachten", ziel=self.b.id, grund="Hinweis auf Beleidigungen")
        self.takt(); self.assertFalse(self.post_an(self.a, "freund")[0]["da"]); self.assertEqual(self.liste(self.a)[0], {"Dana":False})
        self.nicht(d, "freundAnfragen", name="Bela")

    def test_falsche_angaben(self):
        for f in (dict(name="Amelie"), dict(name="Anton"), dict(name="Niemandsland"), dict(name=None), dict(name=["Bela"]), dict(), dict(name="Bela", von=self.c.id)):
            self.w.heute += 3600
            self.nicht(self.a, "freundAnfragen", **f)
        for typ in ("freundAntwort", "freundZurueck", "freundEnde"):
            for i in (0, -1, "1", None, True, 99999, 2**70): self.nicht(self.a, typ, figur=i, **({"ja":True} if typ=="freundAntwort" else {}))
        self.nicht(self.a, "freundAntwort", figur=self.b.id, ja=1)
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM freundanfrage").fetchone()[0], 0)

    def test_mengen(self):
        for i in range(10): self.nicht(self.a, "freundAnfragen", name="Gibtsnicht")
        self.w.weg(self.a)
        self.assertIn("viele Anfragen", self.nicht(self.komm("Anton"), "freundAnfragen", name="Bela"))  # Gilt für das Konto.
        self.w.heute += 361
        self.tu(self.w.held[self.f["Anton"]], "freundAnfragen", name="Bela")
        with patch.object(freunde, "OFFENE", 1):
            self.tu(self.c, "freundAnfragen", name="Amelie"); self.assertIn("offene", self.nicht(self.c, "freundAnfragen", name="Bela"))
        with patch.object(freunde, "HOECHSTENS", 0):
            self.assertIn("voll", self.nicht(self.b, "freundAntwort", figur=self.f["Anton"], ja=True))
        self.assertEqual(self.paare(), [])
        self.assertEqual(self.liste(self.b)[1], ["Anton"])

    def test_frist(self):
        self.tu(self.a, "freundAnfragen", name="Bela")
        Welt.jetzt += freunde.FRIST+1
        self.assertIn("nicht mehr", self.nicht(self.b, "freundAntwort", figur=self.a.id, ja=True))
        self.assertEqual((self.liste(self.a)[2], self.liste(self.b)[1]), ([], []))
        self.takt(3700.)
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM freundanfrage").fetchone()[0], 0)
        self.tu(self.a, "freundAnfragen", name="Bela")

    def test_abbruch_und_wiederholung(self):
        self.tu(self.a, "freundAnfragen", name="Bela")
        summe = self.w.buch.pruefsumme()
        with patch.object(self.w.buch, "quittieren", side_effect=OSError), self.assertRaises(OSError):
            self.tu(self.b, "freundAntwort", figur=self.a.id, ja=True)
        self.assertEqual(summe, self.w.buch.pruefsumme()); self.assertEqual(self.w.meldungen, [])
        self.b.nr -= 1
        self.tu(self.b, "freundAntwort", figur=self.a.id, ja=True)
        d = dict(self.letzte)
        self.assertIn("Freundesliste", self.w.tun(self.b, d)); self.assertEqual(len(self.paare()), 2)

    def test_entfernt_und_geloescht(self):
        self.befreunde(self.a, self.b); self.tu(self.c, "freundAnfragen", name="Amelie")
        self.w.weg(self.a)
        self.ok("admin", D, "administration", was="entfernen", held=self.a.id, grund="Zum Testen entfernt")
        self.assertEqual((self.liste(self.b)[0], self.liste(self.c)[2]), ({}, []))
        self.ok("admin", D, "administration", was="wiederherstellen", held=self.a.id, grund="Zum Testen zurück")
        self.assertEqual(self.liste(self.b)[0], {"Amelie":False})
        self.ok("aufloesen", A)
        self.assertEqual(self.paare(), []); self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM freundanfrage").fetchone()[0], 0)

    def test_alte_welt_und_neustart(self):
        self.befreunde(self.a, self.b)
        import pathlib, sqlite3, tempfile
        self.w.sichern(); daten = self.w.buch.db.serialize()
        for ohne in (False, True):
            with tempfile.TemporaryDirectory() as o:
                pfad = pathlib.Path(o, "welt.db")
                q = sqlite3.connect(pfad); m = sqlite3.connect(":memory:"); m.deserialize(daten)
                if ohne:
                    for t in ("freund", "freundanfrage"): m.execute("DROP TABLE "+t)
                    m.commit()
                m.backup(q); q.close(); m.close()
                w = Welt(pfad, alles)
                h = w.neu(dict(typ="beitritt", version=1, ticket=self.ticket["Amelie"]))[0]
                w.stand(h)
                p = [p for i, p in w.meldungen if p["typ"]=="freunde"][0]
                self.assertEqual([(f["name"], f["da"]) for f in p["freunde"]], [] if ohne else [("Bela", False)])
                w.pause()

    def test_besitz_bleibt_unberuehrt(self):
        vorher = self.summe(); self.befreunde(self.a, self.b); self.assertEqual(vorher, self.summe())


if __name__=="__main__":
    unittest.main()
