"""Namen, Tickets, Dienst und Verwaltung im Spiel. Aufruf im Ordner Server: python -B -m unittest test_leitung"""
import asyncio
import base64
import json
import re
import secrets
import sqlite3
import tempfile
import unittest
from pathlib import Path

import kampf
import muehlenraum
import namen
import nachschmieden
import tickets
from dienst import Dienst
from kern import Halt, START
from post import PAKETZEIT
from test_besitz import A, B, C, D, Grund, alles
from webzugang import Webzugang
from welt import Welt


def jpeg(anfang=b"", ende=b"", hoehe=40, breite=60):
    teil = lambda m, b:bytes((0xff, m))+(len(b)+2).to_bytes(2)+b
    return (b"\xff\xd8"+teil(0xe1, b"Exif GEHEIMER ORT")+anfang+teil(0xc0, b"\x08"+hoehe.to_bytes(2)+breite.to_bytes(2)+b"\x01\x01\x11\x00")
            +teil(0xda, b"\x01\x01\x00\x00\x3f\x00")+b"\x12\x34"*50+b"\xff\xd9"+ende)


class Leitgrund(Grund):
    def setUp(self):
        super().setUp()
        h, self.ticket["Dana"] = self.w.neu(dict(typ="beitritt", version=1, name="Dana", rolle="magie", form="w"))
        self.ok("verbinden", D, code=self.w.tun(h, dict(typ="webcode", nr=1)).split()[-1])
        self.f["Dana"] = h.id
        self.w.weg(h)
        self.anfang = self.summe()

    def tu(self, h, typ, **f):
        self.w.meldungen.clear()
        d = dict(typ=typ, nr=h.nr+1, **f)
        r = self.w.tun(h, d)
        self.letzte = d
        return r

    def nicht(self, h, typ, **f):
        with self.assertRaises(Halt) as e:
            self.tu(h, typ, **f)
        return str(e.exception)

    def post_an(self, h, typ):
        return [p for i, p in self.w.meldungen if i==h.id and p["typ"]==typ]

    def im_dienst(self, rolle, leer=True):
        self.ok("dienstAn", D, rolle, held=self.f["Dana"])
        h = self.komm("Dana")
        if leer:
            with self.w.buch.db:
                self.w.buch.db.executemany("INSERT INTO lager VALUES(?,?,?)", ((h.id, w, n) for w, n in h.beutel.items()))
                h.beutel.clear(); self.w.buch.sichern([h])
        return h

    def protokoll(self):
        return [tuple(r) for r in self.w.buch.db.execute("SELECT rolle,weg,was,ziel,ergebnis FROM leitprotokoll ORDER BY id")]


class Namensregeln(Leitgrund):
    def neu(self, name):
        return self.w.neu(dict(typ="beitritt", version=1, name=name, rolle="magie", form="w"))

    def test_gleich_aussehende_namen(self):
        self.w.weg(self.neu("Elia")[0])
        self.w.weg(self.neu("Ella")[0])  # Verschiedene Namen bleiben verschieden.
        for n in ("elia", "Élia", "El-ia", "EIia", "BeIa", "Be1a", "BELA", "Arnelie", "Lyra", "Adm1n", "Hurensohn", "Мила"):
            vorher = self.w.buch.pruefsumme()
            with self.assertRaises(Halt, msg=n): self.neu(n)
            self.assertFalse(self.w.namensfrage(n)["frei"], n)
            self.assertEqual(vorher, self.w.buch.pruefsumme(), n)
        for n in ("Badminton", "Jörg", "Anna-Lena", "Kassandra", "Falko"):
            self.assertEqual(self.w.namensfrage(n), dict(frei=True, grund=""), n)
        for n in (None, 5, "", "x"*24, "A\n"):
            self.assertFalse(self.w.namensfrage(n)["frei"])

    def test_wichtige_personen_und_bosse_sind_gesperrt(self):
        """Kommt im Spiel ein Ausbilder oder am Server ein Boss dazu, muss er auch hier stehen."""
        spiel = Path(__file__).resolve().parent.parent/"Spiel"
        texte = {p:(spiel/p).read_text("utf-8-sig") for p in ("Muehlenkunde.cs", "Flutausbilder.cs", *(q.name for q in spiel.glob("*.cs") if "Klassenausbilder" in q.read_text("utf-8-sig")))}
        namen_ = {n for t in texte.values() for n in re.findall(r'(?:Ausbilder=|Klassenausbilder\(|Lehrer\()"([^"]+)"', t)}
        namen_ |= {re.search(r'const string Name="([^"]+)"', texte[p])[1] for p in ("Muehlenkunde.cs", "Flutausbilder.cs")}
        self.assertGreaterEqual(len(namen_), 9)
        namen_ |= {a.name for a in kampf.LEITTIERE.values()} | set(muehlenraum.ELITE.values()) | {muehlenraum.WESEN[muehlenraum.WAECHTER][0]}
        frei = [n for n in sorted(namen_) if self.w.namensfrage(n)["frei"]]
        self.assertEqual(len(frei), 0, "Im Spiel vergeben, aber nicht gesperrt")
        for n in ("Odo", "Od0", "müller-odo", "Meister Falk", "Lyra die Alte", "Molk", "Kronenhirsch"):
            for art in ("figur", "gilde", "ort"):
                self.assertIn("Figur der Geschichte", self.w.namensfrage(n, art)["grund"], (n, art))
        for n in ("Odina", "Marena", "Müller", "Meister Anton", "Falk Eisenarm", "Die Alten", "Strömling"):
            self.assertTrue(self.w.namensfrage(n)["frei"], n)

    def test_ruhe_nach_umbenennen_und_entfernen(self):
        c, b = self.f["Cora"], self.f["Bela"]
        self.ok("admin", D, "moderation", was="umbenennen", held=c, name="Corinna", grund="Wunsch der Spielerin")
        self.assertIn("ruht", self.w.namensfrage("Cora")["grund"])
        self.ok("admin", D, "moderation", was="umbenennen", held=c, name="Cora", grund="Doch lieber der alte")  # Der eigene Name geht zurück.
        self.ok("admin", D, "administration", was="entfernen", held=b, grund="Zum Testen entfernt")
        self.assertIn("ruht", self.w.namensfrage("Bela")["grund"])
        Welt.jetzt += namen.RUHE+1
        self.w.verwaltung.namen.aufraeumen()
        self.w.weg(self.neu("Bela")[0])
        self.assertIn("vergeben", self.nein("admin", D, "administration", was="wiederherstellen", held=b, grund="Soll wieder zurück"))
        self.ok("admin", D, "moderation", was="umbenennen", held=b, name="Belinda", grund="Der alte ist vergeben")
        self.ok("admin", D, "administration", was="wiederherstellen", held=b, grund="Soll wieder zurück")
        self.assertEqual(self.w.weg(self.komm("Bela")), None)

    def test_neustart_gibt_freie_namen_nicht_zurueck(self):
        """Der Name einer entfernten Figur ruht 30 Tage. Danach ist er frei und bleibt es auch nach einem Neustart."""
        db, neustart = self.w.buch.db, lambda:namen.Namen(self.w.buch.db, self.w.post.jetzt)
        self.ok("admin", D, "administration", was="entfernen", held=self.f["Bela"], grund="Zum Testen entfernt")
        neustart()
        self.assertIn("ruht", self.w.namensfrage("Bela")["grund"])
        with db: db.execute("DELETE FROM name WHERE kennung=?", (self.f["Bela"],))  # Welt aus der Zeit vor der Namensliste
        neustart()
        self.assertIn("ruht", self.w.namensfrage("Bela")["grund"])
        Welt.jetzt += namen.RUHE+1
        self.w.verwaltung.namen.aufraeumen()
        for _ in range(2):
            self.assertTrue(self.w.namensfrage("Bela")["frei"])
            neustart()
        self.assertIn("vergeben", self.w.namensfrage("Cora")["grund"])
        self.w.weg(self.neu("Bela")[0])

    def test_neue_regel_gilt_auch_fuer_alte_figuren(self):
        db = self.w.buch.db
        self.w.weg(self.neu("Rosa")[0])
        with db: db.execute("DELETE FROM name WHERE kennung=(SELECT max(id) FROM akteur) AND form='rosa'")
        self.assertTrue(self.w.namensfrage("Rosa")["frei"])
        namen.Namen(db, self.w.post.jetzt)
        for n in ("Rosa", "Ro5a", "RO5A"): self.assertFalse(self.w.namensfrage(n)["frei"], n)

    def test_beitritt_nennt_denselben_grund_wie_die_frage(self):
        self.ok("admin", D, "moderation", was="umbenennen", held=self.f["Cora"], name="Corinna", grund="Wunsch der Spielerin")
        for n in ("Vesper", "PIP", "P-ip", "Lyra", "Admin", "Hurensohn", "Bela", "Be1a", "Cora", "Мила", "B", "x"*24, None, 7):
            grund = self.w.namensfrage(n)["grund"]
            self.assertTrue(grund, n)
            with self.assertRaises(Halt, msg=n) as e: self.neu(n)
            self.assertEqual(str(e.exception), grund, n)

    def test_frage_im_spiel(self):
        """Gilde und Ort gründet man im Spiel, also muss die Frage auch nach dem Beitritt gehen."""
        h = self.komm("Bela")
        def frage(name, **art):
            self.tu(h, "namefrei", name=name, **art)
            p, = self.post_an(h, "namefrei")
            self.assertEqual(p["name"], name)
            return p["frei"]
        with self.w.buch.db: self.w.verwaltung.namen.belegen("Nachtwache", 1, "gilde")
        self.assertEqual([frage("NACHTWACHE", art=a) for a in ("gilde", "ort", "figur", "tier")], [False, True, True, False])
        self.assertFalse(frage("Cora")); self.assertTrue(frage("Cora", art="ort"))
        h.x, h.z, h.gold = 60., 40., 20
        self.w.heute += 5
        vorher = self.w.buch.pruefsumme()
        self.assertTrue(frage("Birkenau", art="ort"))
        self.assertEqual((vorher, h.gold), (self.w.buch.pruefsumme(), 20))
        self.tu(h, "gruenden", name="Birkenau")
        self.assertFalse(frage("BIRKENAU", art="ort"))
        for f in (dict(), dict(name=None), dict(name="x"*61)): self.nicht(h, "namefrei", **f)

    def test_gilden_eigene_liste(self):
        n = self.w.verwaltung.namen
        with self.w.buch.db: n.belegen("Bela", 1, "gilde")  # Figur und Gilde dürfen gleich heißen.
        self.assertFalse(n.frage("BeIa", "gilde")["frei"])
        with self.assertRaises(Halt): n.belegen("Be-la", 2, "gilde")
        self.assertFalse(n.frage("Bela", "gefährte")["frei"])

    def test_alte_welt_behaelt_ihre_namen(self):
        db = self.w.buch.db
        with db:
            db.execute("DELETE FROM name")
            db.execute("UPDATE akteur SET daten=json_set(daten,'$.name','Be1a') WHERE id=?", (self.f["Cora"],))
        namen.Namen(db, self.w.post.jetzt)
        self.w.weg(self.komm("Bela")); self.w.weg(self.komm("Cora"))

    def test_gleichzeitig_ueber_echte_verbindungen(self):
        """Zwanzig Clients wollen denselben Namen in verschiedenen Schreibweisen. Genau einer bekommt ihn."""
        from websockets.asyncio.client import connect
        from websockets.asyncio.server import serve
        self.w.jetzt = Welt.jetzt
        async def lauf():
            s = Dienst(self.w)
            async with serve(s.beitritt, "127.0.0.1", 0, origins=[None], max_size=2048) as netz:
                weg = f"ws://127.0.0.1:{netz.sockets[0].getsockname()[1]}/welt"
                async def einer(n):
                    async with connect(weg) as ws:
                        await ws.send(json.dumps(dict(typ="namefrei", name=n)))
                        frei = json.loads(await ws.recv())
                        await ws.send(json.dumps(dict(typ="beitritt", version=1, name=n, rolle="magie", form="w")))
                        return frei["frei"], json.loads(await ws.recv())["typ"]
                r = await asyncio.gather(*(einer(n) for n in ("Milo", "MILO", "Mi-lo", "Mílo", "milo")*4))
                self.assertEqual(s.fragende, 0)
                return r
        r = asyncio.run(asyncio.wait_for(lauf(), 30))
        self.assertTrue(all(f for f, _ in r))  # Vorher war er für alle frei. Bindend ist der Beitritt.
        self.assertEqual(sorted(t for _, t in r), ["fehler"]*19+["willkommen"])
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM akteur WHERE json_extract(daten,'$.name') LIKE 'm%l%'").fetchone()[0], 1)


class Ortsnamen(Leitgrund):
    def gruende(self, wer, name, x=60., z=40.):
        h = self.w.held.get(self.f[wer]) or self.komm(wer)
        h.x, h.z, h.gold = x, z, 20
        self.w.heute += 5
        return h, self.tu(h, "gruenden", name=name)

    def abgelehnt(self, wer, name, **k):
        orte = {i:o.name for i, o in self.w.land.orte.items()}
        with self.assertRaises(Halt, msg=name) as e:
            self.gruende(wer, name, **k)
        self.assertEqual((self.w.held[self.f[wer]].gold, orte), (20, {i:o.name for i, o in self.w.land.orte.items()}), name)
        return str(e.exception)

    def test_zulaessig_und_doppelt(self):
        h, _ = self.gruende("Bela", "  Birkenau am See ")
        self.assertEqual((self.w.land.orte[h.ort].name, h.gold), ("Birkenau am See", 16))
        for n in ("Birkenau am See", "BIRKENAU AM SEE", "Birkenau-am-See", "Bírkenau am See", "Birkenau arn See"):
            self.assertIn("Ort mit diesem oder einem sehr ähnlichen Namen", self.abgelehnt("Cora", n, x=60., z=120.))
        self.gruende("Cora", "Bela", x=60., z=120.)  # Ort und Figur dürfen gleich heißen, eindeutig sind Orte nur untereinander.
        self.assertFalse(self.w.namensfrage("Bela")["frei"])
        self.assertEqual(len(self.w.land.orte), 2)

    def test_gleiche_regel_wie_figuren(self):
        for n in ("Hurensohn", "Hurens0hn", "Hur-en-sohn", "Húrensohn", "H1tler", "Adm1n", "Aschflut", "Lyra", "Мила", "B", "x"*24, "1Dorf", "Dorf\n!", "", None, 7):
            grund = self.abgelehnt("Bela", n)
            self.assertEqual(grund, self.w.namensfrage(n)["grund"], n)  # Wortgleich, also dieselbe Prüfung.
        for n in ("Hurensohn", "Hurens0hn", "Hur-en-sohn", "Húrensohn", "H1tler"):
            self.assertEqual(self.abgelehnt("Bela", n), "Dieser Name ist nicht erlaubt.")

    def test_umbenennen_durch_die_verwaltung(self):
        h, _ = self.gruende("Bela", "Birkenau")
        self.gruende("Cora", "Erlengrund", x=60., z=120.)
        o, db = self.w.land.orte[h.ort], self.w.buch.db
        gespeichert = lambda:db.execute("SELECT json_extract(daten,'$.name') FROM ort WHERE id=?", (o.id,)).fetchone()[0]
        um = dict(was="ortUmbenennen", ort=o.id, grund="Der Name führt andere in die Irre")
        vorher = (self.summe(), {k:v for k, v in vars(o).items() if k!="name"})
        for rolle, f in (("support", dict(name="Buchenau")), ("moderation", dict(name="Erlengrund")), ("moderation", dict(name="ErIengrund")),
                         ("moderation", dict(name="Hurensohn")), ("moderation", dict(name="Birkenau")), ("moderation", dict(name=None)),
                         ("moderation", dict()), ("moderation", dict(name="Buchenau", ort=99)), ("moderation", dict(name="Buchenau", ort=None)),
                         ("moderation", dict(name="Buchenau", grund="kurz"))):
            self.nein("admin", D, rolle, **{**um, **f})
            self.assertEqual((o.name, gespeichert()), ("Birkenau", "Birkenau"), f)
        self.assertEqual(self.protokoll()[-1][:4], ("moderation", "web", "ortUmbenennen", f"Ort {o.id}"))
        self.assertIn("eigenen Besitz", self.nein("admin", B if self.w.verwaltung.kurz(h.id)["konto"]==B else A, "administration", **um, name="Buchenau"))
        self.w.meldungen.clear()
        self.assertEqual(self.ok("admin", D, "moderation", **um, name="Buchenau")["alt"], "Birkenau")
        self.assertEqual((o.name, gespeichert(), self.w.post.ungelesen(h.id)), ("Buchenau", "Buchenau", 1))
        self.assertIn("in die Irre", self.w.post.liste(h.id)[0]["text"])
        self.assertEqual(self.protokoll()[-1][2:4], ("ortUmbenennen", f"Ort {o.id}"))
        self.assertEqual(vorher, (self.summe(), {k:v for k, v in vars(o).items() if k!="name"}))
        self.w.land.tick(0)
        self.assertEqual([p["name"] for p in self.post_an(h, "siedlung") if p["ort"]==o.id], ["Buchenau"])
        self.assertIn("ruht", self.w.namensfrage("Birkenau", "ort")["grund"])
        self.ok("admin", D, "moderation", **um, name="buchenau")  # Nur die Schreibweise geändert: Der Ort steht sich nicht selbst im Weg.

    def test_ortsliste_zeigt_lager_rechte_und_wechsel(self):
        """O41: Die Verwaltung sieht, wer in einem Ort was darf, und einen angekündigten Leitungswechsel."""
        h, _ = self.gruende("Bela", "Birkenau")
        z, _ = self.gruende("Cora", "Erlengrund", x=60., z=120.)
        o = self.w.land.orte[h.ort]
        self.nein("adminOrte", D, "support")
        lager = {x["name"]:x for x in self.ok("adminOrte", D, "moderation")}["Birkenau"]
        self.assertEqual((lager["grad"], lager["lager"], lager["abSpieler"], lager["mitglieder"], lager["neueLeitung"]),
                         ("Lager", True, 3, [dict(id=h.id, name="Bela", rang="leitung")], ""))
        o.lager, o.gruppe, o.rechte, o.gestoppt = False, [h.id, z.id], {str(z.id):"bau"}, ["haus"]
        o.wechsel = dict(an=z.id, ab=self.w.zeit+1)
        x = {x["name"]:x for x in self.ok("adminOrte", D, "moderation")}["Birkenau"]
        self.assertEqual((x["grad"], x["gestoppt"], x["neueLeitung"], x["neueLeitungTage"], x["mitglieder"][1]),
                         ("Siedlung", ["Wohnhaus"], "Cora", 1, dict(id=z.id, name="Cora", rang="bau")))

    def test_ruhe_nach_umbenennen_und_aufloesen(self):
        h, _ = self.gruende("Bela", "Birkenau")
        um = lambda name, ort:self.ok("admin", D, "moderation", was="ortUmbenennen", ort=ort, name=name, grund="Zum Testen umbenannt")
        erst = h.ort
        um("Buchenau", erst)
        self.assertIn("ruht", self.abgelehnt("Cora", "Birkenau", x=60., z=120.))
        um("Birkenau", erst)                         # Der Ort selbst darf zurück.
        um("Lindenau", erst)
        self.w.heute += 5
        h.x, h.z = 60., 40.
        self.tu(h, "ortVerlassen")
        self.assertEqual((h.ort, len(self.w.land.orte)), (0, 0))
        c, _ = self.gruende("Cora", "Erlengrund", x=60., z=120.)
        self.assertEqual(c.ort, erst)                # Die Nummer wird neu vergeben, die Ruhe geht nicht mit.
        for n in ("Birkenau", "BUCHENAU", "Linden-au"):
            self.assertIn("ruht", self.w.namensfrage(n, "ort")["grund"])
            self.assertIn("ruht", self.nein("admin", D, "moderation", was="ortUmbenennen", ort=c.ort, name=n, grund="Zum Testen umbenannt"))
            self.assertIn("ruht", self.abgelehnt("Bela", n))
        self.assertTrue(self.w.namensfrage("Lindenau")["frei"])      # Figuren sind davon nicht betroffen.
        namen.Namen(self.w.buch.db, self.w.post.jetzt)               # auch nach einem Neustart
        self.assertIn("ruht", self.w.namensfrage("Lindenau", "ort")["grund"])
        Welt.jetzt += namen.RUHE+1
        self.gruende("Bela", "Lindenau")
        self.w.verwaltung.namen.aufraeumen()
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM ortsruhe").fetchone()[0], 0)

    def test_gleichzeitig_ueber_echte_verbindungen(self):
        """Gilden und Orte: Alle Clients fragen erst nach, alle hören „frei“, dann gründen alle zugleich. Genau einer gewinnt."""
        from websockets.asyncio.client import connect
        from websockets.asyncio.server import serve
        self.w.jetzt = Welt.jetzt
        arten = ("Milo", "MILO", "Mi-lo", "Mílo", "milo", "MiIo", "Mi lo", "mI1o")
        async def lauf(typ, art, n0):
            s, tor = Dienst(self.w), asyncio.Barrier(len(arten))
            async with serve(s.beitritt, "127.0.0.1", 0, origins=[None], max_size=2048) as netz:
                async def einer(k, name):
                    async with connect(f"ws://127.0.0.1:{netz.sockets[0].getsockname()[1]}/welt") as ws:
                        async def bis(*typen):
                            while (p := json.loads(await ws.recv()))["typ"] not in typen: pass
                            return p
                        await ws.send(json.dumps(dict(typ="beitritt", version=1, name="Gast "+chr(65+n0+k), rolle="magie", form="w")))
                        h = self.w.held[(await bis("willkommen"))["id"]]
                        h.x, h.z, h.gold = -180.+(k%4)*70, 100.+(k//4)*70, 20    # acht gültige Bauplätze, nur der Name entscheidet
                        await ws.send(json.dumps(dict(typ="namefrei", nr=1, name=name, art=art)))
                        frei = (await bis("namefrei"))["frei"]
                        await tor.wait()
                        for nr in range(2, 40):      # Das Vermessen des Baugrunds lässt immer nur einen vor.
                            await ws.send(json.dumps(dict(typ=typ, nr=nr, name=name)))
                            p = await bis("ok", "fehler")
                            if not any(w in p["text"] for w in ("vermessen", "erneut", "Baugrund")): break
                            await asyncio.sleep(.1)
                        return frei, p["typ"], p["text"]
                async def takt():
                    while True:
                        self.w.heute += .1
                        s.versende()
                        await asyncio.sleep(.02)
                uhr = asyncio.create_task(takt())
                try: return await asyncio.gather(*(einer(k, n) for k, n in enumerate(arten)))
                finally: uhr.cancel()
        db = self.w.buch.db
        for typ, art, n0, zahl in (("gildeGruenden", "gilde", 0, "SELECT count(*) FROM gilde"), ("gruenden", "ort", 10, "SELECT count(*) FROM ort")):
            r = asyncio.run(asyncio.wait_for(lauf(typ, art, n0), 60))
            self.assertTrue(all(f for f, *_ in r), r)
            self.assertEqual(sorted(t for _, t, _ in r), ["fehler"]*7+["ok"], r)
            self.assertTrue(all("ähnliche" in x for _, t, x in r if t=="fehler"), r)
            self.assertEqual(db.execute(zahl).fetchone()[0], 1)

    def test_umbenennen_scheitert_ganz(self):
        """Fehlschlag nach dem Schreiben des Ortes: Weder Speicher noch Datenbank behalten den neuen Namen."""
        h, _ = self.gruende("Bela", "Birkenau")
        def bruch(*_, **__): raise Halt("Bruch")
        self.w.post.einwerfen, alt = bruch, self.w.post.einwerfen
        try: self.nein("admin", D, "moderation", was="ortUmbenennen", ort=h.ort, name="Buchenau", grund="Zum Testen umbenannt")
        finally: self.w.post.einwerfen = alt
        self.assertEqual(self.w.land.orte[h.ort].name, "Birkenau")
        self.assertEqual(self.w.buch.db.execute("SELECT json_extract(daten,'$.name') FROM ort").fetchone()[0], "Birkenau")

    def test_umbenennen_im_spiel(self):
        b, _ = self.gruende("Bela", "Birkenau")
        h = self.im_dienst("moderation")
        self.w.stand(h)  # Der Client hat sein Dienstfenster.
        self.tu(h, "leitung", was="ortUmbenennen", ort=b.ort, name="Buchenau", grund="Der Name führt in die Irre")
        self.assertEqual(self.post_an(h, "leitung")[0]["name"], "Buchenau")
        self.assertIn("Buchenau", [o["name"] for o in self.post_an(h, "dienst")[-1]["orte"]])
        self.assertEqual(self.w.tun(h, self.letzte), "Erledigt.")  # Wiederholung benennt nicht noch einmal um.
        self.nicht(h, "leitung", was="ortUmbenennen", ort=b.ort, ziel=b.id, name="Hurensohn", grund="Der Name führt in die Irre")
        self.assertEqual(self.protokoll()[-2][:4], ("moderation", "spiel", "ortUmbenennen", f"Ort {b.ort}"))

    def test_alter_ort_mit_unzulaessigem_namen(self):
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as t:
            db = Path(t)/"welt.db"
            w = Welt(db, alles)
            h, ticket = w.neu(dict(typ="beitritt", version=1, name="Greta", rolle="magie", form="w"))
            h.x, h.z = 60., 40.
            w.tun(h, dict(typ="gruenden", nr=h.nr+1, name="Altort"))
            i = h.ort
            w.pause()
            for alt, grund, neu in (("Hurensohn", "nicht erlaubt", "Henni"), ("Мила", "lateinische", "Oskar"), ("Altort", None, "Wanda")):
                q = sqlite3.connect(db)
                with q: q.execute("UPDATE ort SET daten=json_set(daten,'$.name',?) WHERE id=?", (alt, i))
                q.close()
                w = Welt(db, alles)
                try:
                    self.assertEqual(w.land.orte[i].name, alt)
                    self.assertEqual(w.neu(dict(typ="beitritt", version=1, ticket=ticket))[0].ort, i)
                    d = Webzugang(w, b"x"*32).tun(dict(aktion="innen", konto=D, rolle="administration", kennung=None, felder={}))["daten"]["ortsnamen"]
                    self.assertEqual([(o["id"], o["name"], o["leitung"]) for o in d], [(i, alt, h.id)] if grund else [])
                    if grund: self.assertIn(grund, d[0]["grund"])
                    n, _ = w.neu(dict(typ="beitritt", version=1, name=neu, rolle="magie", form="w"))
                    n.x, n.z = 60., 120.
                    w.tun(n, dict(typ="gruenden", nr=n.nr+1, name=neu))  # Ein Altname stört neue Gründungen nicht.
                finally:
                    w.pause()
                q = sqlite3.connect(db)
                self.assertEqual(q.execute("SELECT json_extract(daten,'$.name') FROM ort WHERE id=?", (i,)).fetchone()[0], alt)
                with q: q.execute("DELETE FROM ort WHERE id!=?", (i,))
                q.close()


class Ticketwesen(Leitgrund):
    def test_ein_vorgang_fuer_spiel_und_website(self):
        h = self.komm("Bela"); h.x, h.z = 20., 30.
        self.assertIn("zwei Sätzen", self.nicht(h, "ticketNeu", art="Fehler", text="kurz"))
        self.nicht(h, "ticketNeu", art="Quatsch", text="Lang genug ist dieser Text schon.")
        d = dict(art="Fehler", bezug="Brücke", text="Ich stehe im Fels und komme nicht heraus.", version="0.94")
        self.tu(h, "ticketNeu", **d)
        i = self.post_an(h, "ticketNeu")[0]["id"]
        self.assertEqual(self.w.tun(h, self.letzte), f"Ticket {i} ist angelegt.")  # Wiederholung legt nichts doppelt an.
        t, = self.ok("tickets", B)
        self.assertEqual((t["id"], t["x"], t["z"], t["version"], t["name"], t["stand"]), (i, 20., 30., "0.94", "Bela", "neu"))
        self.assertEqual(self.ok("tickets", A), [])
        self.nein("ticketAntwort", A, ticket=i, text="Ich mische mich ein")
        self.nein("adminTicket", A, "spieler", ticket=i)
        self.ok("leitAntwort", D, "support", ticket=i, text="Nur für uns", intern=True, stand="in Arbeit")
        self.assertEqual(self.w.post.ungelesen(h.id), 0)
        self.ok("leitAntwort", D, "support", ticket=i, text="Wir holen dich heraus.", intern=False, stand="erledigt")
        self.assertEqual(self.w.post.ungelesen(h.id), 1)
        self.tu(h, "tickets")
        self.assertTrue(self.post_an(h, "tickets")[0]["tickets"][0]["neu"])
        self.tu(h, "ticket", ticket=i)
        v = self.post_an(h, "ticket")[0]["verlauf"]
        self.assertEqual([(x["team"], x["text"]) for x in v], [(False, d["text"]), (True, "Wir holen dich heraus.")])
        self.tu(h, "tickets")
        self.assertFalse(self.post_an(h, "tickets")[0]["tickets"][0]["neu"])
        self.tu(h, "ticketAntwort", ticket=i, text="Es geht immer noch nicht.")
        self.assertEqual(self.ok("adminTicket", D, "support", ticket=i)["stand"], "neu")
        self.assertIn("jemand anderes", self.nein("leitAntwort", B, "support", ticket=i, text="Selbst erledigt", intern=False, stand="erledigt"))

    def test_bild_in_teilen_ohne_ortsangabe(self):
        h, fremd = self.komm("Bela"), self.komm("Cora")
        self.tu(h, "ticketNeu", art="Fehler", text="Hier fehlt eine ganze Wand im Haus.")
        i = self.post_an(h, "ticketNeu")[0]["id"]
        s = base64.b64encode(jpeg(ende=b"ANHANG"*400)).decode()
        st = [s[k:k+1600] for k in range(0, len(s), 1600)]
        self.nicht(fremd, "ticketBild", ticket=i, teil=0, teile=1, daten="AAAA")
        self.nicht(h, "ticketBild", ticket=i, teil=1, teile=len(st), daten=st[0])
        for n, x in enumerate(st):
            self.tu(h, "ticketBild", ticket=i, teil=n, teile=len(st), daten=x)
        self.assertEqual(self.w.tun(h, self.letzte), "Das Bild ist angehängt.")
        self.tu(h, "ticketBildLesen", ticket=i, teil=0)
        b = base64.b64decode(self.post_an(h, "ticketBild")[0]["daten"])
        self.assertNotIn(b"GEHEIMER ORT", b); self.assertNotIn(b"ANHANG", b); self.assertTrue(b.endswith(b"\xff\xd9"))
        self.nicht(fremd, "ticketBildLesen", ticket=i, teil=0)
        self.nein("ticketbild", C, ticket=i)
        for mist in (b"GIF89a", jpeg()[:30], jpeg(breite=9000), b"\xff\xd8"+b"\xff"*50, b"<svg>", b""):
            with self.assertRaises(Halt): tickets.saeubern(mist)
        self.ok("leitAntwort", D, "support", ticket=i, text="", intern=False, stand="erledigt")
        Welt.jetzt += tickets.BILDFRIST+1
        self.w.tickets.naechste = 0; self.w.tickets.tick(0)
        self.assertFalse(self.ok("tickets", B)[0]["bild"])

    def test_menge_und_kontoloeschung(self):
        for n in range(5):
            i = self.ok("ticketNeu", B, held=self.f["Bela"], art="Sonstiges", bezug="Meine Nummer", text="Das ist mein Anliegen Nummer "+str(n))["ticket"]
        self.assertIn("Fünf", self.nein("ticketNeu", B, held=self.f["Bela"], art="Konto", bezug="", text="Noch ein Anliegen von mir."))
        self.nein("ticketNeu", C, held=self.f["Bela"], art="Konto", bezug="", text="Mit fremder Figur melden.")
        self.ok("aufloesen", B)
        t = self.ok("adminTicket", D, "support", ticket=i)
        self.assertEqual((t["konto"], t["figur"], t["bezug"], t["x"], t["verlauf"][0]["text"]), (None, 0, "", None, "(gelöscht)"))


class Dienstbetrieb(Leitgrund):
    def test_ohne_pass_geht_nichts(self):
        h = self.komm("Bela")
        for typ, f in (("leitSuche", dict(text="")), ("leitTickets", {}), ("leitTicket", dict(ticket=1)), ("leitung", dict(was="durchsage", grund="Hallo an alle hier"))):
            self.assertIn("Recht", self.nicht(h, typ, **f))
        self.assertIn("Recht", self.nein("dienstAn", B, None, held=h.id)); self.nein("dienstAn", B, "support", held=self.f["Cora"])

    def test_rechte_im_spiel_wie_im_web(self):
        h, b = self.im_dienst("support"), self.f["Bela"]
        self.w.meldungen.clear(); self.w.stand(h)
        d, = self.post_an(h, "dienst")
        self.assertEqual((d["rolle"], sorted(d["rechte"])), ("support", ["beobachtenEnde", "heimholen", "herholen", "hinreisen", "tickets"]))
        self.assertIn("Recht", self.nicht(h, "leitung", was="figurSperren", ziel=b, dauer=60, grund="Weil ich es kann"))
        self.assertIn("Grund", self.nicht(h, "leitung", was="heimholen", ziel=b, grund="kurz"))
        self.assertIn("eigenen", self.nicht(h, "leitung", was="heimholen", ziel=h.id, grund="Mich selbst versetzen"))
        self.nicht(h, "leitung", was="heimholen", ziel=b, grund="Mit fremder Angabe", gold=5)
        self.assertTrue(all(e[4].startswith("abgelehnt") for e in self.protokoll()[1:]))
        self.assertEqual(len(self.protokoll()), 5)
        self.tu(h, "leitSuche", text="bel")
        x, = self.post_an(h, "leitSuche")[0]["figuren"]
        self.assertEqual(x["name"], "Bela"); self.assertNotIn("konto", x); self.assertNotIn("gold", x)

    def test_reisen_und_befreien(self):
        h, b = self.im_dienst("support", leer=False), self.komm("Bela")
        b.x, b.z = 50., 20.
        self.assertIn("leerer Tasche", self.nicht(h, "leitung", was="hinreisen", ziel=b.id, grund="Ich sehe mir das an"))
        h.beutel.clear()
        self.tu(h, "leitung", was="hinreisen", ziel=b.id, grund="Ich sehe mir das an")
        self.assertLess(abs(h.x-b.x)+abs(h.z-b.z), 2.5)
        self.assertEqual(self.w.tun(h, self.letzte), "Erledigt.")
        self.tu(h, "leitung", was="heimholen", ziel=b.id, grund="Steckt im Felsen fest")
        self.assertEqual((b.x, b.z), START)
        self.tu(h, "leitung", was="herholen", ziel=b.id, grund="Zum Gespräch geholt")
        self.assertLess(abs(h.x-b.x)+abs(h.z-b.z), 2.5)
        b.duel = 99
        self.assertIn("im Kampf", self.nicht(h, "leitung", was="heimholen", ziel=b.id, grund="Aus dem Duell holen"))
        b.duel = 0
        self.w.begleiten(b, "wagen", 5)
        self.assertIn("Wagen", self.nicht(h, "leitung", was="herholen", ziel=b.id, grund="Mit dem Wagen holen"))
        self.w.weg(b)
        self.assertIn("nicht im Spiel", self.nicht(h, "leitung", was="herholen", ziel=b.id, grund="Ist gar nicht da"))
        self.assertIn("nur im Spiel", self.nein("admin", D, "administration", was="hinreisen", held=b.id, grund="Vom Schreibtisch aus"))

    def test_beobachten_ist_unsichtbar_und_endet_am_alten_ort(self):
        h, b = self.im_dienst("moderation"), self.komm("Bela")
        b.x, b.z, h.x, h.z = 50., 20., 48., 20.
        class Leitung:
            def __init__(self, h): self.h, self.teilbild, self.wartet, self.raum, self.fifo, self.langsam, self.bild, self.gehalten, self.begruesst = h, False, None, None, [], False, None, (), True
            def bewegung(self, bild, takt): self.bild = bild or self.bild; self.takt = takt
            def wichtig(self, p, *_): pass
        def gesehen():
            s = Dienst(self.w); s.kanal = {x.id:Leitung(x) for x in (h, b)}
            s.versende()
            return [sorted(f["id"] for f in json.loads(s.kanal[x.id].bild)["figuren"] if f["id"] in (h.id, b.id)) for x in (h, b)]
        self.assertEqual(gesehen(), [sorted((h.id, b.id))]*2)
        self.w.gruppen.partner = {h.id:(h.id, b.id), b.id:(h.id, b.id)}
        self.tu(h, "leitung", was="beobachten", ziel=b.id, grund="Verdacht auf Betrug prüfen")
        self.assertEqual(gesehen(), [sorted((h.id, b.id)), [b.id]])
        self.assertNotIn(h.id, self.w._radien()); self.assertEqual(self.w.gruppen.partner, {})
        self.assertIn("Beobachten", self.nicht(h, "gruenden", name="Geheim"))
        self.assertIn("Beobachten", self.nicht(h, "postSenden", an="Bela", betreff="x", text="y"))
        with self.assertRaises(Halt): self.w.nah(b, h.id)
        self.tu(h, "lauf", x=1, z=0)
        self.tu(h, "leitung", was="beobachtenEnde", grund="Fertig beobachtet")
        self.assertEqual((h.x, h.z), (48., 20.)); self.assertFalse(self.w.unsichtbar)
        self.tu(h, "leitung", was="beobachten", ziel=b.id, grund="Noch einmal hinsehen")
        self.w.weg(h)
        self.assertEqual((self.held("Dana").x, self.held("Dana").z), (48., 20.))

    def test_rolle_weg_beendet_dienst(self):
        h, b = self.im_dienst("moderation"), self.komm("Bela")
        self.tu(h, "leitung", was="beobachten", ziel=b.id, grund="Verdacht auf Betrug prüfen")
        self.w.stand(h); self.w.meldungen.clear()
        self.ok("dienstAus", D)
        self.nicht(h, "leitTickets")
        self.w.heute += 5; self.w.eingriffe.tick(0)
        self.assertEqual(self.post_an(h, "dienst")[0]["rolle"], ""); self.assertFalse(self.w.unsichtbar)
        self.ok("dienstAn", D, "support", held=h.id)
        Welt.jetzt += 8*3600
        self.nicht(h, "leitTickets")

    def test_stumm_durchsage_sperre(self):
        h, b = self.im_dienst("moderation"), self.komm("Bela")
        self.tu(h, "leitung", was="stumm", ziel=b.id, dauer=10, grund="Beleidigende Briefe")
        self.assertIn("nichts verschicken", self.nicht(b, "postSenden", an="Cora", betreff="x", text="y"))
        self.nein("senden", B, held=b.id, an="Cora", betreff="x", text="y")
        self.tu(b, "ticketNeu", art="Sonstiges", text="Warum darf ich nicht schreiben?")
        Welt.jetzt += 601
        self.tu(b, "postSenden", an="Cora", betreff="x", text="y")
        self.tu(h, "leitung", was="durchsage", grund="In zehn Minuten startet der Server neu.")
        self.assertEqual(len(self.post_an(b, "durchsage")), 1)
        self.tu(h, "leitung", was="figurSperren", ziel=b.id, dauer=0, grund="Betrug im Handel")
        self.assertEqual(self.w.hinaus, {b.id})
        self.assertEqual([e[2] for e in self.protokoll()], ["dienst", "stumm", "durchsage", "figurSperren"])

    def test_korrektur_nur_mit_frischem_code(self):
        h, b = self.im_dienst("administration"), self.f["Bela"]
        self.tu(h, "leitung", was="korrektur", ziel=b, gold=5, grund="Ersatz nach Ticket 3")
        self.w.tun(h, self.letzte)
        self.assertEqual(self.summe()["gold"], self.anfang["gold"]+5)
        Welt.jetzt += 601
        self.assertIn("frischen Code", self.nicht(h, "leitung", was="korrektur", ziel=b, gold=5, grund="Ersatz nach Ticket 3"))
        self.assertEqual(self.summe()["gold"], self.anfang["gold"]+5)

    def test_ersatz_fuer_jedes_stueck_aus_der_muehle(self):
        h, b = self.im_dienst("administration"), self.f["Bela"]
        ersatz = dict(was="korrektur", ziel=b, vorlage="satz0_platz0", guete=4, grund="Ersatz nach Ticket 3")
        self.nicht(h, "leitung", stufe=27, **ersatz)
        self.tu(h, "leitung", stufe=26, **ersatz)
        self.assertEqual(self.w.buch.db.execute("SELECT guete,stufe FROM stueck WHERE besitzer=? ORDER BY id DESC", (b,)).fetchone()[:], (4, 26))
        formular = (Path(__file__).resolve().parent.parent/"Website/vorlagen/v_figur.html").read_text(encoding="utf-8")
        self.assertIn(f'name="stufe" type="number" min="1" max="{nachschmieden.STUECK_HOECHST}"', formular)

    def test_protokoll_ist_fest(self):
        self.nein("admin", D, "support", was="figurSperren", held=self.f["Bela"], grund="Weil ich es kann")
        self.ok("admin", D, "support", was="heimholen", held=self.f["Bela"], grund="Steckt im Felsen fest")
        db, e = self.w.buch.db, self.w.eingriffe
        self.assertEqual(self.ok("adminProtokoll", D, "administration")["gesamt"], 2)
        self.nein("adminProtokoll", D, "moderation")
        for sql in ("UPDATE leitprotokoll SET grund='anders'", "DELETE FROM leitprotokoll"):
            with self.assertRaises(Exception): db.execute(sql)
        self.assertEqual(e.heil(), 0)
        db.execute("DROP TRIGGER leitprotokoll_fest"); db.execute("UPDATE leitprotokoll SET grund='anders' WHERE id=1"); db.commit()
        self.assertEqual(e.heil(), 1)


class Postformat(Leitgrund):
    def test_unterwegs_bezug_und_serverzeit(self):
        self.ok("senden", B, held=self.f["Bela"], an="Cora", betreff="Holz", text="Geheim", ware="holz", menge=5, gold=3)
        h = self.komm("Cora")
        self.tu(h, "post")
        p, = self.post_an(h, "post"); s, = p["sendungen"]
        self.assertEqual((p["jetzt"], p["ungelesen"]), (Welt.jetzt, 0))
        self.assertEqual((s["text"], s["waren"], s["gold"], s["zustellung"], s["bezug"], s["nachnahme"]), ("", [], 0, Welt.jetzt+PAKETZEIT, 0, 0))
        self.nicht(h, "postLesen", sendung=s["id"])
        Welt.jetzt += PAKETZEIT
        self.tu(h, "postZurueck", sendung=s["id"]); self.w.tun(h, self.letzte)
        z, = self.ok("postfach", B, held=self.f["Bela"])["sendungen"]
        self.assertEqual((z["bezug"], z["art"]), (s["id"], "ruecksendung"))
        self.nein("ablehnen", B, held=self.f["Bela"], sendung=z["id"])
        self.assertEqual(self.summe(), self.anfang)


if __name__=="__main__":
    unittest.main()
