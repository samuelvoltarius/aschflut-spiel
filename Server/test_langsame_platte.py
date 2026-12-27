"""O109: Eine langsame Platte hält die Welt nicht an, und bestätigt wird nur, was gespeichert ist."""
import asyncio
import json
import logging
import random
import sqlite3
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

import kern
from dienst import Dienst
from schreiber import STAU
from test_besitz import alles
from webzugang import Webzugang, siegel
from welt import Welt

NAMEN = ("Tamdra", "Korgil", "Wulmos", "Nezfur", "Pagdra", "Tamgil")
SCHLUESSEL = b"x"*32


def lies(pfad, sql, *werte):
    """Mit eigener Verbindung: Nur was wirklich in der Datei steht."""
    q = sqlite3.connect(f"file:{Path(pfad).as_posix()}?mode=ro", uri=True, timeout=20)
    try:
        return q.execute(sql, werte).fetchall()
    finally:
        q.close()


def bilanz(pfad):
    s = kern.Speicher(pfad)
    try:
        assert s.db.execute("PRAGMA integrity_check").fetchone()[0]=="ok" and not s.db.execute("PRAGMA foreign_key_check").fetchone()
        return dict(s.besitzsummen())
    finally:
        s.db.close()


class Figur:
    """Eine echte Verbindung. Antworten werden nach Nummer zugeordnet, alles Übrige gesammelt."""
    def __init__(self, ws):
        self.ws, self.nr, self.offen, self.post, self.bilder = ws, 0, {}, [], []

    @classmethod
    async def rein(cls, url, name, **f):
        from websockets.asyncio.client import connect
        s = cls(await connect(url, open_timeout=30))
        await s.ws.send(json.dumps(dict(typ="beitritt", version=1, **(f or dict(name=name, rolle="magie", form="w")))))
        p = json.loads(await asyncio.wait_for(s.ws.recv(), 30))
        assert p["typ"]=="willkommen", p
        s.id, s.ticket, s.nr, s.erste = p["id"], p["ticket"], p["stand"], p
        s.lese = asyncio.create_task(s.lesen())
        return s

    async def lesen(self):
        try:
            async for roh in self.ws:
                p = json.loads(roh)
                if p["typ"]=="takt": self.bilder.append(time.monotonic())
                elif p["typ"] in ("ok", "fehler") and p["nr"] in self.offen:
                    self.offen.pop(p["nr"]).set_result(p)
                else: self.post.append((time.monotonic(), p))
        finally:
            for f in self.offen.values():
                if not f.done(): f.set_exception(ConnectionError())

    async def tu(self, typ, **f):
        self.nr += 1
        antwort = self.offen[self.nr] = asyncio.get_running_loop().create_future()
        await self.ws.send(json.dumps(dict(typ=typ, nr=self.nr, **f)))
        return await asyncio.wait_for(antwort, 40)

    async def weg(self):
        await self.ws.close()
        await asyncio.gather(self.lese, return_exceptions=True)


class Platte(unittest.TestCase):
    def setUp(self):
        o = tempfile.TemporaryDirectory(ignore_cleanup_errors=True); self.addCleanup(o.cleanup)
        self.pfad = Path(o.name)/"welt.db"
        Welt.jetzt = 1_000_000
        logging.disable(logging.ERROR); self.addCleanup(logging.disable, logging.NOTSET)
        self.auf()

    def auf(self):
        self.w = Welt(self.pfad, alles, getrennt=True); self.db = self.w.buch.db
        self.db.fertig(); self.addCleanup(self.zu, self.w)

    def zu(self, w):
        w.buch.db.bremse = None
        try: w.buch.db.close()
        except (RuntimeError, sqlite3.ProgrammingError): pass

    def dienst(self, ablauf, frist=60, heil=True):
        async def lauf():
            from websockets.asyncio.server import serve
            s = self.s = Dienst(self.w); uhr = asyncio.create_task(s.uhr())
            async with serve(s.beitritt, "127.0.0.1", 0, origins=[None], max_size=2048) as netz:
                r = await ablauf(f"ws://127.0.0.1:{netz.sockets[0].getsockname()[1]}/welt")
            s.stop.set(); await uhr
            self.assertEqual(s.fatal, not heil)
            return r
        return asyncio.run(asyncio.wait_for(lauf(), frist))

    def test_welt_laeuft_waehrend_drei_sekunden_schreiben(self):
        """Der Beleg zu O109. Mit Schreiben im selben Strang standen hier Namensfragen, Bewegung und Chat bis zu 18 s."""
        async def ablauf(url):
            from websockets.asyncio.client import connect
            f = [await Figur.rein(url, n) for n in NAMEN]
            await asyncio.sleep(.3)
            self.db.bremse = lambda:time.sleep(3)
            t = time.monotonic(); fragen, laeufe, chat = [], [], []
            async def bucht(p, an):
                r = await p.tu("tragen", slot=0, an=an)
                fest = lies(self.pfad, "SELECT count(*) FROM beleg WHERE held=? AND nr=?", p.id, r["nr"])[0][0]
                return r["typ"], fest, time.monotonic()-t
            async def fragt(n):
                async with connect(url) as ws:
                    while time.monotonic()<t+5:
                        a = time.monotonic()
                        await ws.send(json.dumps(dict(typ="namefrei", name="Fremd"+"abcdefghijklmnop"[len(fragen)%16]+n))); await ws.recv()
                        fragen.append(time.monotonic()-a)
            async def laeuft(p):
                while time.monotonic()<t+5:
                    a = time.monotonic(); r = await p.tu("lauf", x=1, z=0); laeufe.append(time.monotonic()-a)
                    self.assertEqual(r["typ"], "ok"); await asyncio.sleep(.2)
            async def redet(p, q):
                await asyncio.sleep(.5)
                a = time.monotonic(); r = await p.tu("chat", kanal="umgebung", text="Hallo zusammen am Brunnen")
                self.assertEqual(r["typ"], "ok", r)
                while not (da := [z for z, x in q.post if x["typ"]=="chat"]) and time.monotonic()<a+20: await asyncio.sleep(.02)
                chat.append(da[0]-a)
            r = await asyncio.gather(bucht(f[0], False), bucht(f[1], False), fragt("ra"), fragt("lo"), laeuft(f[2]), laeuft(f[3]), redet(f[4], f[0]), redet(f[5], f[5-1]))
            self.db.bremse = None
            pausen = [b-a for p in f for a, b in zip(p.bilder, p.bilder[1:]) if a>t]
            for p in f: await p.weg()
            return r[:2], fragen, laeufe, chat, pausen
        gebucht, fragen, laeufe, chat, pausen = self.dienst(ablauf)
        for typ, fest, dauer in gebucht:
            self.assertEqual((typ, fest), ("ok", 1)); self.assertGreater(dauer, 2.9)
        self.assertGreater(len(fragen), 20); self.assertLess(max(fragen), 1.5)
        self.assertGreater(len(laeufe), 20); self.assertLess(max(laeufe), 1.5)
        self.assertLess(max(chat), 1.5)      # Auch f[0] hört zu, obwohl seine eigene Buchung noch wartet.
        self.assertLess(max(pausen), 1.5)

    def test_reihenfolge_bleibt(self):
        """Was nach einer wartenden Buchung kommt, überholt sie nicht, und der Bestand anderer erzählt nichts Ungespeichertes."""
        async def ablauf(url):
            a, b = [await Figur.rein(url, n) for n in NAMEN[:2]]
            await asyncio.sleep(.3)
            self.db.bremse = lambda:time.sleep(1.)
            folge = []
            async def tu(p, *x, **f): r = await p.tu(*x, **f); folge.append(r["nr"]); return r
            n = a.nr
            await asyncio.gather(tu(a, "tragen", slot=0, an=False), tu(a, "lauf", x=1, z=0), tu(a, "lauf", x=0, z=0))
            self.assertEqual(folge, [n+1, n+2, n+3])
            for p in (a, b): await p.weg()
        self.dienst(ablauf)

    def test_beitritt_erst_nach_dem_speichern(self):
        async def ablauf(url):
            self.db.bremse = lambda:time.sleep(1.)
            t = time.monotonic(); a = await Figur.rein(url, "Tamdra")
            self.assertGreater(time.monotonic()-t, .9)
            self.assertEqual(len(lies(self.pfad, "SELECT 1 FROM akteur WHERE id=?", a.id)), 1)
            self.db.bremse = None; await a.weg()
        self.dienst(ablauf)

    def test_schreibfehler_bestaetigt_nichts(self):
        def voll(): raise OSError("Platte voll")
        async def ablauf(url):
            a = await Figur.rein(url, "Tamdra"); await asyncio.sleep(.3); self.db.fertig()
            self.db.bremse = voll
            with self.assertRaises((ConnectionError, asyncio.TimeoutError)): await asyncio.wait_for(a.tu("tragen", slot=0, an=False), 3)
            await a.weg(); return a
        a = self.dienst(ablauf, heil=False)
        self.assertTrue(self.w.gesperrt)
        self.assertEqual(lies(self.pfad, "SELECT count(*) FROM beleg WHERE held=? AND typ='tragen'", a.id)[0][0], 0)
        self.zu(self.w); self.auf()
        h, _ = self.w.neu(dict(typ="beitritt", version=1, ticket=a.ticket))
        self.assertEqual((h.id, h.getragen&1), (a.id, 1))

    # ---- O133: kurz nicht zu öffnen
    def sperre(self):
        """Ein Ordner an der Stelle des Journals: SQLite meldet `unable to open database file` wie am 23.12.2026."""
        j = Path(str(self.pfad)+"-journal"); j.mkdir()
        self.addCleanup(lambda:j.exists() and j.rmdir())
        return j

    def warte(self, was, frist=10):
        ende = time.monotonic()+frist
        while not was():
            self.assertLess(time.monotonic(), ende); time.sleep(.01)

    def test_kurz_nicht_zu_oeffnen(self):
        """Der Dienst läuft weiter, niemand fliegt raus, bestätigt wird erst nach dem Speichern."""
        async def ablauf(url):
            a, b = [await Figur.rein(url, n) for n in NAMEN[:2]]
            await asyncio.sleep(.3); self.db.fertig()
            j = self.sperre(); m = self.db.messwerte
            buchung = asyncio.create_task(a.tu("tragen", slot=0, an=False))
            await asyncio.sleep(1.2)
            self.assertFalse(buchung.done())
            self.assertTrue(m.stoerung[1].startswith("SQLITE_CANTOPEN")); self.assertEqual(self.w.buch.messwerte()["stoerung"]["art"], m.stoerung[1])
            t = time.monotonic(); self.assertEqual((await b.tu("lauf", x=1, z=0))["typ"], "ok"); self.assertLess(time.monotonic()-t, 1.)
            j.rmdir()
            r = await buchung
            self.assertEqual(r["typ"], "ok")
            self.assertEqual(lies(self.pfad, "SELECT count(*) FROM beleg WHERE held=? AND nr=?", a.id, r["nr"]), [(1,)])
            for p in (a, b): await p.weg()
        self.dienst(ablauf)
        self.w.sichern(); self.db.fertig()
        w = self.w.buch.messwerte()
        self.assertEqual((w["stoerung"], w["stoerungen"], w["gestoert"][0]["art"][:15]), (None, 1, "SQLITE_CANTOPEN"))
        self.assertGreater(w["gestoert"][0]["dauer"], 1.)
        self.assertEqual(list(self.db.iterdump()), list(self.db.platte.iterdump()))

    def einmal(self, tun):
        """Läuft genau beim nächsten Festschreiben, unmittelbar vor dem Abschließen."""
        def bremse():
            self.db.bremse = None; tun()
        self.db.bremse = bremse

    def buche(self, n):
        with self.db: self.db.execute("INSERT INTO meta VALUES(?,1)", (n,)); self.db.execute("UPDATE meta SET wert=wert+1 WHERE name=?", (n,))

    def test_abschluss_gelungen_meldung_gescheitert(self):
        """Das Bündel steht schon in der Datei. Ein zweites Mal wäre doppelt."""
        def gelungen():
            self.db.platte.execute("COMMIT")
            e = sqlite3.OperationalError("disk I/O error"); e.sqlite_errorcode = sqlite3.SQLITE_IOERR|10<<8; raise e
        self.einmal(gelungen); self.buche("einmal"); self.db.fertig()
        self.assertEqual(lies(self.pfad, "SELECT wert FROM meta WHERE name='einmal'"), [(2,)])
        self.buche("danach"); self.db.fertig()
        self.assertEqual((self.db.messwerte.stoerungen, list(self.db.iterdump())), (1, list(self.db.platte.iterdump())))

    def test_skript_nach_fehler_nur_einmal(self):
        def gelungen():
            self.db.platte.execute("COMMIT")
            e = sqlite3.OperationalError(); e.sqlite_errorcode = sqlite3.SQLITE_BUSY; raise e
        self.einmal(gelungen); self.db.executescript("CREATE TABLE nur_einmal(x); INSERT INTO nur_einmal VALUES(1);"); self.db.fertig()
        self.assertEqual(lies(self.pfad, "SELECT x FROM nur_einmal"), [(1,)])

    @unittest.skipUnless(sys.platform=="win32", "Nur Windows verweigert das Löschen offener Dateien")
    def test_fremdes_programm_haelt_das_journal(self):
        """Echter Abbruch beim Abschließen: SQLite kann sein Journal nicht löschen und muss die Buchung zurückrollen."""
        griff = []
        self.einmal(lambda:griff.append(open(str(self.pfad)+"-journal", "rb")))
        self.buche("gehalten"); self.warte(lambda:self.db.messwerte.stoerung and self.db.messwerte.stoerung[2]>2)
        self.assertEqual(self.db.messwerte.stoerung[1], "SQLITE_IOERR_DELETE"); self.assertLess(self.db.fest, self.db.folge)
        griff[0].close(); self.db.fertig()
        self.assertEqual(lies(self.pfad, "SELECT wert FROM meta WHERE name='gehalten'"), [(2,)])
        self.buche("danach"); self.db.fertig()
        self.assertEqual(list(self.db.iterdump()), list(self.db.platte.iterdump()))

    def test_fremde_buchung_waehrend_der_stoerung(self):
        """Wer währenddessen in die Datei schreibt, wird nie für die eigene Buchung gehalten."""
        def fremd():
            self.db.platte.execute("ROLLBACK")
            q = sqlite3.connect(self.pfad); q.execute("INSERT INTO meta VALUES('fremd',1)"); q.commit(); q.close()
            e = sqlite3.OperationalError(); e.sqlite_errorcode = sqlite3.SQLITE_BUSY; raise e
        self.einmal(fremd); self.buche("eigen")
        with self.assertRaises(RuntimeError): self.db.fertig()
        self.assertEqual(lies(self.pfad, "SELECT name FROM meta WHERE name IN ('fremd','eigen')"), [("fremd",)])

    def test_gestoert_ohne_ende(self):
        import schreiber
        alt = schreiber.GEDULD; schreiber.GEDULD = .5; self.addCleanup(setattr, schreiber, "GEDULD", alt)
        async def ablauf(url):
            a = await Figur.rein(url, "Tamdra"); await asyncio.sleep(.3); self.db.fertig(); self.sperre()
            with self.assertRaises((ConnectionError, asyncio.TimeoutError)): await asyncio.wait_for(a.tu("tragen", slot=0, an=False), 5)
            await a.weg()
        self.dienst(ablauf, heil=False)
        self.assertTrue(self.w.gesperrt); self.assertIn("SQLITE_CANTOPEN", self.db.fehler.sqlite_errorname)

    def test_dienst_haelt_geordnet_an(self):
        """Als eigener Prozess: Fehlernummer, ein klarer Satz, keine Stapelausgabe, Grund an die Spielenden, danach Neustart möglich."""
        self.zu(self.w)
        p = subprocess.Popen([sys.executable, "-X", "utf8", "-B", __file__, "--anhalten", str(self.pfad)], stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding="utf-8", cwd=Path(__file__).parent)
        self.addCleanup(p.stdout.close); self.addCleanup(p.stderr.close); self.addCleanup(p.wait); self.addCleanup(p.kill)
        port = p.stdout.readline().split()[3]
        async def lauf():
            a = await Figur.rein(f"ws://127.0.0.1:{port}/welt", "Tamdra"); await asyncio.sleep(.5); self.sperre()
            with self.assertRaises(ConnectionError): await a.tu("tragen", slot=0, an=False)
            return a, a.ws.close_code, a.ws.close_reason
        a, nummer, grund = asyncio.run(asyncio.wait_for(lauf(), 40))
        fehler = p.stderr.read(); self.assertEqual(p.wait(20), 1, fehler)
        self.assertEqual((nummer, grund), (1011, "Die Welt musste anhalten"))
        self.assertIn("Welt angehalten", fehler); self.assertIn("SQLITE_CANTOPEN", fehler); self.assertNotIn("Traceback", fehler)
        Path(str(self.pfad)+"-journal").rmdir(); self.auf()
        h, _ = self.w.neu(dict(typ="beitritt", version=1, ticket=a.ticket)); self.assertEqual(h.getragen&1, 1)

    def test_fremde_aenderung_haelt_an(self):
        q = sqlite3.connect(self.pfad); q.execute("INSERT INTO meta VALUES('fremd',1)"); q.commit(); q.close()
        self.w.neu(dict(typ="beitritt", version=1, name="Tamdra", rolle="magie", form="w"))
        with self.assertRaises(RuntimeError): self.db.fertig()
        self.assertEqual(lies(self.pfad, "SELECT count(*) FROM akteur"), [(0,)])

    def test_nummer_nach_zurueckgerollter_zeile(self):
        """Tabellen ohne eigene Nummer melden die des letzten INSERT, auch eines zurückgerollten. Das ist keine Abweichung."""
        self.db.executescript("CREATE TABLE a(id INTEGER PRIMARY KEY AUTOINCREMENT,x); CREATE TABLE b(k TEXT PRIMARY KEY) WITHOUT ROWID;")
        with self.db: self.db.execute("INSERT INTO a(x) VALUES(1)")
        try:
            with self.db:
                self.db.execute("INSERT INTO a(x) VALUES(2)"); raise ValueError
        except ValueError: pass
        with self.db:
            self.db.execute("INSERT INTO b VALUES('x')"); self.db.executemany("INSERT OR IGNORE INTO b VALUES(?)", [("x",), ("y",)])
            self.assertEqual(self.db.execute("INSERT INTO a(x) VALUES(3)").lastrowid, 2)
        self.db.fertig()
        self.assertEqual((lies(self.pfad, "SELECT * FROM a"), lies(self.pfad, "SELECT k FROM b ORDER BY k")), ([(1, 1), (2, 3)], [("x",), ("y",)]))

    def test_unerkannte_aenderung_wird_nicht_gebucht(self):
        sql = "WITH n(x) AS (VALUES(1)) INSERT INTO meta SELECT 'seltsam',x FROM n"
        with self.assertRaises(RuntimeError):
            with self.db: self.db.execute("BEGIN"); self.db.execute(sql)
        self.assertIsNone(self.db.execute("SELECT 1 FROM meta WHERE name='seltsam'").fetchone())
        self.w.sichern()                                          # Zurückgerollt, die Welt läuft weiter.
        with self.assertRaises(RuntimeError): self.db.execute(sql)
        with self.assertRaises(RuntimeError): self.w.sichern()    # Nicht zurückzurollen, also bucht niemand mehr.
        self.assertEqual(lies(self.pfad, "SELECT 1 FROM meta WHERE name='seltsam'"), [])

    def web(self, port, aktion, kennung=None, **f):
        async def frage():
            r, s = await asyncio.open_connection("127.0.0.1", port, limit=2**20)
            b = json.dumps(dict(aktion=aktion, konto="a"*32, rolle="administration", kennung=kennung, felder=f, marke=f"{random.random()}", zeit=time.time())).encode()
            s.write(siegel(SCHLUESSEL, b).encode()+b" "+b+b"\n")
            z = await r.readline(); s.close()
            return json.loads(z.partition(b" ")[2]) if z else None
        return frage()

    def test_website_wartet_und_sieht_das_protokoll(self):
        h, _ = self.w.neu(dict(typ="beitritt", version=1, name="Tamdra", rolle="magie", form="w")); self.w.weg(h)
        code = "K"*16
        async def lauf():
            z = Webzugang(self.w, SCHLUESSEL); d = await z.dienst(0); port = d.sockets[0].getsockname()[1]
            self.db.fertig(); self.db.bremse = lambda:time.sleep(1.5)
            t = time.monotonic()
            buchen = asyncio.create_task(self.web(port, "admin", code, was="korrektur", grund="Prüfung der Platte", held=h.id, gold=5))
            await asyncio.sleep(.2)
            a = time.monotonic(); lage = await self.web(port, "innen"); self.assertLess(time.monotonic()-a, 1.); self.assertTrue(lage["ok"], lage)
            r = await buchen; self.assertGreater(time.monotonic()-t, 1.4)
            self.assertIsNotNone(r)
            self.assertEqual(len(lies(self.pfad, "SELECT 1 FROM webauftrag WHERE kennung=?", code)), int(r["ok"]), r)
            self.db.bremse = None
            self.assertEqual((await self.web(port, "admin", code, was="korrektur", grund="Prüfung der Platte", held=h.id, gold=5)).get("daten"), r.get("daten"))
            self.w.sichern(); s = (await self.web(port, "innen"))["daten"]["speichern"]
            self.assertTrue(s["langsam"] and s["langsam"][0]["dauer"]>1.4 and s["langsame"]>=1 and s["laengste"]>1.4, s)
            d.close()
            return r
        r = asyncio.run(lauf()); self.assertTrue(r["ok"], r)
        self.db.fertig(); self.zu(self.w); self.auf()
        self.assertTrue(self.w.buch.messwerte()["langsam"])   # Übersteht den Neustart.

    def test_stau_nimmt_nichts_neues_an(self):
        h, _ = self.w.neu(dict(typ="beitritt", version=1, name="Tamdra", rolle="magie", form="w"))
        self.w.tick(.1, self.w.heute+.1); self.db.fertig(); self.db.stau = lambda:STAU+1
        with self.assertRaises(kern.Halt): self.w.tun(h, dict(typ="tragen", nr=h.nr+1, slot=0, an=False))
        self.w.tun(h, dict(typ="lauf", nr=h.nr+1, x=1, z=0)); self.assertEqual(h.getragen&1, 1)
        folge = self.db.folge; self.w.letztsichern = -99; self.w.tick(.1, self.w.heute+.1); self.assertEqual(self.db.folge, folge)
        del self.db.stau


class Absturz(unittest.TestCase):
    """Der Server wird mitten im Schreiben hart beendet. Danach steht alles Bestätigte da, und keine Buchung nur halb."""
    def starte(self, pfad, bremse):
        p = subprocess.Popen([sys.executable, "-X", "utf8", "-B", __file__, "--dienst", str(pfad), str(bremse)], stdout=subprocess.PIPE, text=True, cwd=Path(__file__).parent)
        self.addCleanup(p.stdout.close); self.addCleanup(p.wait); self.addCleanup(p.kill)
        return p, f"ws://127.0.0.1:{p.stdout.readline().split()[1]}/welt"

    async def handel(self, a, b, belege):
        """Zwei tauschen Münzen, bis der Server stirbt. Jede bestätigte Nummer kommt auf die Liste."""
        async def tu(p, typ, **f):
            r = await p.tu(typ, **f)
            if r["typ"]=="ok" and typ in ("bestaetigen", "tragen"): belege.append((p.id, r["nr"], typ, r["text"]))
            return r
        async def neu(p, seit):
            while True:
                x = [x for _, x in p.post[seit:] if x["typ"]=="tausch"]
                if x: return x[-1]
                if p.lese.done(): raise ConnectionError
                await asyncio.sleep(.01)
        n = 0
        while True:
            n += 1
            i, j = len(a.post), len(b.post)
            r = await tu(a, "anbieten", ziel=b.id)
            if r["typ"]!="ok": await tu(a, "tragen", slot=0, an=bool(n%2)); await asyncio.sleep(.3); continue
            x = await neu(a, i)
            for p, g in ((a, 3), (b, 1+n%2)):
                k = len(p.post); await tu(p, "gebot", handel=x["handel"], revision=x["revision"], ware="holz", menge=0, gold=g); x = await neu(p, k)
            await asyncio.gather(tu(a, "bestaetigen", handel=x["handel"], revision=x["revision"]), tu(b, "bestaetigen", handel=x["handel"], revision=x["revision"]))

    def test_hart_beendet(self):
        zufall = random.Random(109)
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as o:
            pfad, tickets, mitten, bestaetigt = Path(o)/"welt.db", {}, 0, 0
            erwartet = None
            for runde in range(8):
                p, url = self.starte(pfad, .15)
                belege = []
                async def lauf():
                    f = []
                    for n in NAMEN[:4]:
                        f.append(await Figur.rein(url, n, **(dict(ticket=tickets[n]) if n in tickets else {}))); tickets[n] = f[-1].ticket
                    spiel = [asyncio.create_task(self.handel(f[i], f[i+1], belege)) for i in (0, 2)]
                    await asyncio.sleep(1.5+zufall.random())
                    p.kill()
                    r = await asyncio.gather(*spiel, return_exceptions=True)
                    for x in r: self.assertNotIsInstance(x, (AssertionError, KeyError, TypeError), x)
                    for x in f: x.lese.cancel()
                asyncio.run(asyncio.wait_for(lauf(), 60)); p.wait()
                mitten += Path(str(pfad)+"-journal").exists()
                summe = bilanz(pfad)
                self.assertEqual(summe["gold"], erwartet or summe["gold"]); erwartet = summe["gold"]
                da = {(h, n) for h, n in lies(pfad, "SELECT held,nr FROM antwort")} | {(h, n) for h, n in lies(pfad, "SELECT held,nr FROM beleg")}
                fest = [x for x in belege if x[2]=="tragen" or "Zweite" not in x[3]]
                self.assertEqual([x for x in fest if x[:2] not in da], [], "bestätigt, aber nicht gespeichert")
                bestaetigt += len(fest)
                # Lückenlos: Nichts Späteres steht da, wenn Früheres fehlt.
                nummern = [r[0] for r in lies(pfad, "SELECT id FROM beleg ORDER BY id")]
                self.assertEqual(nummern, list(range(1, len(nummern)+1)))
                self.assertEqual(len(lies(pfad, "SELECT DISTINCT beleg FROM antwort WHERE beleg NOT IN (SELECT id FROM beleg)")), 0)
            self.assertGreater(bestaetigt, 10); self.assertGreater(mitten, 0, "kein Abbruch fiel ins Schreiben")


async def _dienst(pfad, bremse):
    from websockets.asyncio.server import serve
    Welt.jetzt = 1_000_000
    w = Welt(pfad, alles, getrennt=True); w.buch.db.fertig()
    w.buch.db.bremse = lambda:time.sleep(bremse)
    s = Dienst(w)
    async with serve(s.beitritt, "127.0.0.1", 0, origins=[None], max_size=2048) as netz:
        print("Tor", netz.sockets[0].getsockname()[1], flush=True)
        await s.uhr()


async def _anhalten(pfad):
    import schreiber
    schreiber.GEDULD = .5
    Welt.jetzt = 1_000_000
    w = Welt(pfad, alles, getrennt=True); w.buch.db.fertig()
    await Dienst(w).laufen(0)


if __name__=="__main__":
    if "--anhalten" in sys.argv:
        asyncio.run(_anhalten(sys.argv[2]))
    elif "--dienst" in sys.argv:
        asyncio.run(_dienst(sys.argv[2], float(sys.argv[3])))
    else:
        unittest.main()
