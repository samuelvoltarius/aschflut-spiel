"""Chat: wer hört was, Ausblenden, Melden, Mengen, Frist, Rechte. Aufruf im Ordner Server: python -B -m unittest test_chat"""
import asyncio
import json
import unittest

from chat import AUSBLENDEN_MAX, LAENGE, REICHWEITE
from dienst import Dienst
from kern import Halt
from test_besitz import A, B, C, D, alles
from test_leitung import Leitgrund
from welt import Welt

TAG = 86400


class Chatgrund(Leitgrund):
    def setUp(self):
        super().setUp()
        self.a, self.b, self.c = (self.komm(n) for n in ("Amelie", "Bela", "Cora"))
        for q in (self.b, self.c): q.x, q.z = self.a.x, self.a.z
        self.w.meldungen.clear()

    def spaeter(self, s=60.):
        """Beide Uhren weiter: die der Sitzung und die des Kalenders."""
        self.w.heute += s
        Welt.jetzt += int(s)

    def sag(self, h, text="Hallo zusammen", kanal="umgebung", an=None):
        self.tu(h, "chat", kanal=kanal, text=text, **({"an":an} if an else {}))
        return {i:p for i, p in self.w.meldungen if p["typ"]=="chat"}

    def stummer(self, h, text="Hallo zusammen", kanal="umgebung", an=None):
        g = self.nicht(h, "chat", kanal=kanal, text=text, **({"an":an} if an else {}))
        self.assertFalse([p for _, p in self.w.meldungen if p["typ"]=="chat"])
        return g

    def gruppe(self, *wer):
        self.w.gruppen.partner.update({q.id:tuple(p.id for p in wer) for q in wer})

    def zeilen(self):
        with self.w.buch.db: self.w.chat.sichern()
        return [tuple(r) for r in self.w.buch.db.execute("SELECT kanal,von,inhalt FROM chat ORDER BY id")]


class Hoeren(Chatgrund):
    def test_umgebung_nur_in_hoerweite(self):
        self.c.x += REICHWEITE+1
        r = self.sag(self.a, "  Wer   kommt mit?  ")
        self.assertEqual(set(r), {self.a.id, self.b.id})
        p = r[self.b.id]
        self.assertEqual((p["text"], p["name"], p["von"], p["kanal"], p["leitung"]), ("Wer kommt mit?", "Amelie", self.a.id, "umgebung", False))

    def test_gruppe_hoert_ueberall_und_sonst_niemand(self):
        self.assertIn("keiner Gruppe", self.stummer(self.a, kanal="gruppe"))
        self.gruppe(self.a, self.b)
        self.b.x += 500
        self.assertEqual(set(self.sag(self.a, kanal="gruppe")), {self.a.id, self.b.id})

    def test_fluestern_erst_nach_erlaubnis(self):
        """Voreinstellung: Fremde können nicht anflüstern. Wer selbst anfängt, bekommt eine Antwort."""
        fremd = self.stummer(self.a, kanal="fluestern", an="Bela")
        self.tu(self.b, "chatWahl", fluestern="alle")
        r = self.sag(self.a, "Nur für dich", "fluestern", "bela")
        self.assertEqual(set(r), {self.a.id, self.b.id}); self.assertEqual(r[self.a.id]["anName"], "Bela")
        self.assertEqual(set(self.sag(self.b, "Antwort", "fluestern", "Amelie")), {self.a.id, self.b.id})
        self.spaeter(1801)
        self.stummer(self.b, "Noch da?", "fluestern", "Amelie")
        self.tu(self.b, "chatWahl", fluestern="niemand")
        self.gruppe(self.a, self.b)
        self.assertEqual(fremd, self.stummer(self.a, "Und jetzt", "fluestern", "Bela"))
        # Abwesend, ausgeblendet und nicht erlaubt klingen gleich.
        self.tu(self.b, "chatWahl", fluestern="alle"); self.tu(self.b, "chatAusblenden", figur=self.a.id, an=True)
        self.spaeter()
        self.assertEqual(fremd, self.stummer(self.a, "Hallo?", "fluestern", "Bela"))
        self.w.weg(self.b)
        self.assertEqual(fremd, self.stummer(self.a, "Hallo du", "fluestern", "Bela"))

    def test_ausblenden_gilt_fuer_die_person(self):
        self.w.weg(self.a)
        anton = self.komm("Anton"); anton.x, anton.z = self.b.x, self.b.z
        self.tu(self.b, "chatAusblenden", figur=self.f["Amelie"], an=True)
        self.assertEqual(self.post_an(self.b, "chatlage")[-1]["ausgeblendet"], [dict(id=self.f["Amelie"], name="Amelie")])
        self.assertEqual(set(self.sag(anton)), {anton.id, self.c.id})
        self.gruppe(anton, self.b, self.c)
        self.assertEqual(set(self.sag(anton, "Und hier?", "gruppe")), {anton.id, self.c.id})
        self.assertEqual(self.nicht(anton, "gruppeEinladen", ziel=self.b.id), "Bereits eingeladen oder in einer Gruppe.")
        self.w.gruppen.partner.clear()
        self.assertEqual(self.nicht(anton, "gruppeEinladen", ziel=self.b.id), "Gerade nicht verfügbar.")
        self.tu(self.b, "chatAusblenden", figur=self.f["Amelie"], an=False)
        self.assertIn(self.b.id, self.sag(anton, "Wieder da"))
        self.nicht(self.b, "chatAusblenden", figur=self.b.id, an=True)
        self.nicht(self.b, "chatAusblenden", figur=99999, an=True)
        self.nicht(self.b, "chatAusblenden", figur=self.c.id, an=1)

    def test_liste_hat_eine_grenze(self):
        db = self.w.buch.db
        with db:
            db.execute("PRAGMA defer_foreign_keys=ON")
            db.executemany("INSERT INTO akteur(id,name,daten,ticket) SELECT ?,?,daten,? FROM akteur WHERE id=?",
                           ((5000+i, f"zz{i}", f"zz{i}", self.c.id) for i in range(AUSBLENDEN_MAX)))
            db.executemany("INSERT INTO ausgeblendet VALUES(?,?)", ((self.b.id, 5000+i) for i in range(AUSBLENDEN_MAX)))
        self.assertIn("voll", self.nicht(self.b, "chatAusblenden", figur=self.a.id, an=True))

    def test_unsichtbare_leitung(self):
        d = self.im_dienst("moderation")
        self.tu(d, "leitung", was="beobachten", ziel=self.a.id, grund="Hinweis auf Beleidigungen")
        self.nicht(d, "chat", kanal="umgebung", text="Hallo zusammen")
        self.assertEqual(self.sag(self.a)[d.id]["text"], "Hallo zusammen")  # Wer beobachtet, hört mit. Der Absender erfährt es nicht.
        self.assertEqual(self.letzte["nr"], self.a.nr)
        self.tu(self.a, "chatWahl", fluestern="alle")
        self.assertIn("nicht zu erreichen", self.stummer(self.a, "Bist du da?", "fluestern", "Dana"))

    def test_leitung_erreicht_jeden_und_ist_erkennbar(self):
        d = self.im_dienst("moderation")
        self.tu(self.b, "chatWahl", fluestern="niemand")
        self.assertTrue(self.sag(d, "Bitte lass das.", "fluestern", "Bela")[self.b.id]["leitung"])
        self.assertFalse(self.sag(self.b, "Verstanden.")[self.a.id]["leitung"])


class Missbrauch(Chatgrund):
    def test_stumm_auch_mit_zweitfigur(self):
        d = self.im_dienst("moderation")
        self.tu(d, "leitung", was="stumm", ziel=self.a.id, dauer=10, grund="Beleidigungen im Chat")
        self.assertTrue(self.post_an(self.a, "chatlage")[-1]["stumm"])
        self.gruppe(self.a, self.b)
        for k in ("umgebung", "gruppe"): self.assertIn("Beleidigungen im Chat", self.stummer(self.a, kanal=k))
        self.w.weg(self.a)
        self.assertIn("stummgeschaltet", self.stummer(self.komm("Anton")))
        self.spaeter(601)
        self.sag(self.w.held[self.f["Anton"]])

    def test_mengenbremse(self):
        for i in range(5): self.sag(self.a, f"Nachricht {i}")
        self.assertIn("viele", self.stummer(self.a, "Nachricht 5"))
        self.w.heute += 1.6
        self.sag(self.a, "Nachricht 6")
        # Abmelden oder Figur wechseln füllt den Vorrat nicht auf.
        self.w.weg(self.a)
        self.assertIn("viele", self.stummer(self.komm("Anton"), "Nachricht 7"))

    def test_abgelehntes_zaehlt_und_wiederholung(self):
        for _ in range(5): self.stummer(self.a, "www.gold.example", "umgebung")
        self.assertIn("viele", self.stummer(self.a, "Hallo"))
        self.sag(self.b, "Kauft Holz")
        self.assertIn("schon geschrieben", self.stummer(self.b, "KAUFT  holz"))
        self.spaeter(21)
        self.sag(self.b, "Kauft Holz")

    def test_flut_trennt_niemanden(self):
        """Viele Schreibende auf einem Platz: Der Ausgang einer Leitung fasst 64 Pakete, dann wird sie getrennt."""
        viele = []
        for n in (a+b for a in ("Tam", "Kor", "Wul", "Nez", "Pag") for b in ("dra", "gil", "mos", "fur")):
            q = self.w.neu(dict(typ="beitritt", version=1, name=n, rolle="magie", form="w"))[0]
            viele.append(q); q.x, q.z = self.b.x+15, self.b.z  # Der Startplatz selbst fasst nicht so viele.
        self.w.meldungen.clear()
        for i in range(4):
            for q in viele: self.w.tun(q, dict(typ="chat", nr=q.nr+1, kanal="umgebung", text=f"Ruf {i}"))
        an_b = [p for i, p in self.w.meldungen if i==self.b.id and p["typ"]=="chat"]
        self.assertLessEqual(len(an_b), 9); self.assertGreater(len(an_b), 4)
        # Im Protokoll steht nur, was wirklich ankam.
        with self.w.buch.db: self.w.chat.sichern()
        n = self.w.buch.db.execute("SELECT count(*) FROM chat,json_each(chat.an) WHERE value=?", (self.b.id,)).fetchone()[0]
        self.assertEqual(n, len(an_b))

    def test_texte(self):
        for t in ("", "   ", "x"*(LAENGE+1), "a\u202eb", "a\u0000b", "a\u200bb", "Z\u0335\u0336\u0337\u0338", None, 5, ["x"]):
            self.w.heute += 60
            self.stummer(self.a, t)
        self.w.heute += 60
        self.assertEqual(self.sag(self.a, "eins\nzwei\u2028drei")[self.b.id]["text"], "eins zwei drei")
        self.w.heute += 60
        self.assertEqual(self.sag(self.a, "ü"*LAENGE)[self.b.id]["text"], "ü"*LAENGE)
        for t in ("http://x", "schau auf gold-shop.com vorbei", "discord.gg/abc", "ich@post.at", "ruf an 0664 123 45 67", "+43 664 1234567"):
            self.w.heute += 60
            self.assertIn("Links", self.stummer(self.a, t), t)
        for t in ("Ich gebe 100000 Münzen", "Um 20:30 am Altar.Bis dann", "Preis 10-12 Gold", "Stufe 5, 3 Holz, 20 Erz"):
            self.w.heute += 60
            self.assertEqual(self.sag(self.a, t)[self.b.id]["text"], t)

    def test_unbekannte_angaben(self):
        for f in (dict(kanal="welt"), dict(kanal=None), dict(kanal=["umgebung"]), dict(kanal="umgebung", an="Bela"), dict(kanal="fluestern"),
                  dict(kanal="fluestern", an=5), dict(kanal="fluestern", an="Amelie"), dict(kanal="fluestern", an="Niemandsland"), dict(kanal="umgebung", von=self.b.id)):
            self.w.heute += 60
            self.nicht(self.a, "chat", text="Hallo", **f)
            self.assertFalse(self.w.meldungen, f)

    def test_grobes_wird_verdeckt_und_bleibt_im_protokoll(self):
        t = "Du Arsch1och, der Schwanz der Sau ist dick"
        self.assertEqual(self.sag(self.a, t)[self.b.id]["text"], "Du *********, der Schwanz der Sau ist dick")
        self.assertEqual(self.zeilen(), [("umgebung", self.a.id, t)])

    def test_derselbe_befehl_kommt_nur_einmal_an(self):
        self.sag(self.a)
        self.w.meldungen.clear()
        with self.assertRaises(Halt): self.w.tun(self.a, dict(self.letzte))
        self.assertFalse(self.w.meldungen); self.assertEqual(len(self.zeilen()), 1)
        self.tu(self.b, "chatAusblenden", figur=self.a.id, an=True)
        self.assertIn("nichts mehr", self.w.tun(self.b, dict(self.letzte)))


class Melden(Chatgrund):
    def melde(self, h, nr, **f):
        self.tu(h, "chatMelden", nachricht=nr, grund="Beleidigung", **f)
        return self.post_an(h, "ticketNeu")[0]["id"]

    def test_wortlaut_kommt_vom_server(self):
        self.sag(self.b, "Davor"); self.sag(self.c, "Von Cora")
        nr = self.sag(self.a, "Du Wichser")[self.b.id]["id"]
        self.sag(self.a, "Danach")
        t = self.melde(self.b, nr, text="Das geht schon länger so")
        m = self.ok("adminTicket", D, "support", ticket=t)
        self.assertEqual([(z["name"], z["text"], z["anlass"]) for z in m["chat"]], [("Bela", "Davor", False), ("Cora", "Von Cora", False), ("Amelie", "Du Wichser", True)])
        self.assertEqual((m["art"], m["bezug"]), ("Spieler melden", "Amelie")); self.assertIn("länger so", m["verlauf"][0]["text"])
        self.assertNotIn("chat", self.ok("tickets", B)[0])
        self.assertIn("schon gemeldet", self.nicht(self.b, "chatMelden", nachricht=nr, grund="Beleidigung"))
        self.melde(self.c, nr)  # Zwei Personen dürfen dasselbe melden.

    def test_nur_was_man_selbst_gehoert_hat(self):
        self.tu(self.b, "chatWahl", fluestern="alle")
        nr = self.sag(self.a, "Geheimnis", "fluestern", "Bela")[self.b.id]["id"]
        for h, n in ((self.c, nr), (self.a, nr), (self.b, nr+1), (self.b, 0), (self.b, "1")):
            self.assertNotIn("Geheimnis", self.nicht(h, "chatMelden", nachricht=n, grund="Beleidigung"))
        self.nicht(self.b, "chatMelden", nachricht=nr, grund="Weil")
        self.assertEqual(self.ok("adminTickets", D, "support"), [])
        # Beim Flüstern gehören nur Zeilen zwischen diesen beiden dazu, nicht das Gespräch mit einer dritten Person.
        self.tu(self.c, "chatWahl", fluestern="alle")
        self.sag(self.b, "Nur für Cora", "fluestern", "Cora")
        nr = self.sag(self.a, "Noch eins", "fluestern", "Bela")[self.b.id]["id"]
        t = self.melde(self.b, nr)
        self.assertEqual([z["text"] for z in self.ok("adminTicket", D, "support", ticket=t)["chat"]], ["Geheimnis", "Noch eins"])

    def test_gemeldete_leitung_sieht_die_meldung_nicht(self):
        d = self.im_dienst("moderation"); d.x, d.z = self.b.x, self.b.z
        nr = self.sag(d, "Ich sperre dich")[self.b.id]["id"]
        t = self.melde(self.b, nr)
        self.assertEqual(self.ok("adminTickets", D, "moderation"), [])
        for a in ("adminTicket",): self.nein(a, D, "moderation", ticket=t)
        self.nein("leitAntwort", D, "moderation", ticket=t, text="Erledigt", intern=False, stand="erledigt")
        self.nicht(d, "leitTicket", ticket=t); self.nicht(d, "leitAntwort", ticket=t, text="x", intern=False, stand="erledigt")
        self.tu(d, "leitTickets"); self.assertEqual(self.post_an(d, "leitTickets")[0]["tickets"], [])
        self.assertEqual(len(self.ok("adminTickets", C, "support")), 1)

    def test_abbruch_beim_melden_verliert_nichts(self):
        nr = self.sag(self.a)[self.b.id]["id"]
        anlegen, self.w.tickets._zeile = self.w.tickets._zeile, lambda *a:1/0
        with self.assertRaises(ZeroDivisionError): self.tu(self.b, "chatMelden", nachricht=nr, grund="Werbung")
        self.w.tickets._zeile = anlegen
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM ticket").fetchone()[0], 0)
        self.assertEqual(len(self.zeilen()), 1)
        self.melde(self.b, nr)
        self.assertEqual(len(self.zeilen()), 1)


class Protokoll(Chatgrund):
    def test_frist_und_gemeldetes(self):
        nr = self.sag(self.a, "Gemeldet")[self.b.id]["id"]
        self.sag(self.c, "Belanglos")
        self.tu(self.b, "chatMelden", nachricht=nr, grund="Betrug")
        t = self.post_an(self.b, "ticketNeu")[0]["id"]
        self.spaeter(7*TAG-1); self.w.chat.aufraeumen()
        self.assertEqual(len(self.zeilen()), 2)
        self.spaeter(2); self.w.chat.aufraeumen()
        self.assertEqual([z[2] for z in self.zeilen()], ["Gemeldet"])
        self.ok("leitAntwort", D, "support", ticket=t, text="", intern=False, stand="erledigt")
        self.spaeter(7*TAG+1); self.w.chat.aufraeumen()
        self.assertEqual(self.zeilen(), [])
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM chatmeldung").fetchone()[0], 0)
        self.assertNotIn("Belanglos".encode(), self.w.buch.db.serialize())  # Auch nicht in freien Seiten der Datei.

    def test_einsicht_nur_mit_recht_grund_und_eintrag(self):
        self.sag(self.a, "Hallo Bela"); self.sag(self.c, "Hallo ihr")
        f = dict(held=self.b.id, grund="Beschwerde in Ticket 4")
        self.assertIn("Recht", self.nein("adminChat", D, "support", **f))
        self.assertIn("Recht", self.nein("adminChat", D, "spieler", **f))
        self.assertIn("Grund", self.nein("adminChat", D, "moderation", held=self.b.id, grund="kurz"))
        self.assertIn("jemand anderes", self.nein("adminChat", B, "administration", **f))
        r = self.ok("adminChat", D, "moderation", **f)
        self.assertEqual([z["text"] for z in r["zeilen"]], ["Hallo ihr", "Hallo Bela"])
        p = self.protokoll()
        self.assertEqual([e[2] for e in p], ["chat"]*5); self.assertEqual([e[4][:9] for e in p], ["abgelehnt"]*4+["gelesen a"])
        self.assertEqual(self.w.eingriffe.heil(), 0)
        for tabelle in ("webauftrag", "leitprotokoll", "beleg", "antwort"):
            self.assertNotIn("Hallo Bela", str([tuple(z) for z in self.w.buch.db.execute(f"SELECT * FROM {tabelle}")]), tabelle)

    def test_einstellungen(self):
        g = "Vorgabe der Leitung"
        self.assertEqual(self.ok("chatregeln", D, "moderation"), dict(an=1, tage=7, kontakt=0, fremde=0))
        self.nein("chatRegel", D, "moderation", name="tage", wert=30, grund=g)
        for n, w in (("tage", 0), ("tage", 91), ("tage", "7"), ("an", 2), ("sonst", 1), (None, 1)): self.nein("chatRegel", D, "administration", name=n, wert=w, grund=g)
        self.ok("chatRegel", D, "administration", name="fremde", wert=1, grund=g)
        self.sag(self.a, "Hallo Fremder", "fluestern", "Bela")
        self.w.meldungen.clear()
        self.ok("chatRegel", D, "administration", name="tage", wert=30, grund=g)
        self.assertEqual(self.post_an(self.a, "chatlage"), [])  # Diese Figur hat noch keinen Stand bekommen.
        self.w.stand(self.a)
        self.assertEqual(self.post_an(self.a, "chatlage")[0]["tage"], 30)
        self.ok("chatRegel", D, "administration", name="an", wert=0, grund=g)
        self.assertFalse(self.post_an(self.a, "chatlage")[-1]["an"])
        self.w.meldungen.clear()
        self.assertIn("abgeschaltet", self.stummer(self.a, "Noch jemand da?"))
        self.assertEqual([e[4] for e in self.protokoll()], ["0 zu 1", "7 zu 30", "1 zu 0"])

    def test_konto_geloescht(self):
        self.sag(self.a, "Von Amelie"); nr = self.sag(self.a, "Gemeldet")[self.b.id]["id"]; self.sag(self.b, "Von Bela")
        self.tu(self.b, "chatMelden", nachricht=nr, grund="Betrug"); self.tu(self.b, "chatAusblenden", figur=self.a.id, an=True)
        self.w.weg(self.a)
        self.ok("aufloesen", A)
        self.assertEqual([z[2] for z in self.zeilen()], ["Von Amelie", "Gemeldet", "Von Bela"])  # „Von Amelie“ steht im Umfeld der Meldung.
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM ausgeblendet").fetchone()[0], 0)
        self.w.weg(self.b); self.sag(self.c, "Von Cora"); self.w.weg(self.c)
        self.ok("aufloesen", C)
        self.assertNotIn("Von Cora", [z[2] for z in self.zeilen()])

    def test_neustart_und_alte_welt(self):
        self.tu(self.b, "chatAusblenden", figur=self.a.id, an=True); self.tu(self.b, "chatWahl", fluestern="alle")
        nr = self.sag(self.a)[self.a.id]["id"]
        def neustart(ohne=False):
            self.w.sichern()
            alt, neu = self.w.buch.db, Welt.__new__(Welt)
            daten = alt.serialize()
            import sqlite3, tempfile, pathlib
            with tempfile.TemporaryDirectory() as o:
                pfad = pathlib.Path(o, "welt.db")
                q = sqlite3.connect(pfad); m = sqlite3.connect(":memory:"); m.deserialize(daten)
                if ohne:
                    for t in ("chatmeldung", "chat", "ausgeblendet", "chatwahl", "chatregel"): m.execute("DROP TABLE "+t)
                    m.execute("DELETE FROM meta WHERE name='chatnr'"); m.commit()
                m.backup(q); q.close(); m.close()
                neu.__init__(pfad, alles)
                a, b = (neu.neu(dict(typ="beitritt", version=1, ticket=self.ticket[n]))[0] for n in ("Amelie", "Bela"))
                b.x, b.z = a.x, a.z
                neu.stand(b)
                lage = [p for i, p in neu.meldungen if p["typ"]=="chatlage"][0]
                neu.meldungen.clear()
                neu.tun(a, dict(typ="chat", nr=a.nr+1, kanal="umgebung", text="Nach dem Neustart"))
                r = {i:p["id"] for i, p in neu.meldungen}, lage, a.id, b.id
                neu.pause()
                return r
        r, lage, a, b = neustart()
        self.assertEqual(set(r), {a}); self.assertGreater(r[a], nr); self.assertEqual((lage["fluestern"], len(lage["ausgeblendet"])), ("alle", 1))
        r, lage, a, b = neustart(ohne=True)
        self.assertEqual(set(r), {a, b}); self.assertEqual((lage["fluestern"], lage["ausgeblendet"]), ("bekannte", []))

    def test_besitz_bleibt_unberuehrt(self):
        vorher = self.summe()
        self.sag(self.a); self.tu(self.b, "chatWahl", fluestern="alle"); self.tu(self.b, "chatAusblenden", figur=self.a.id, an=True)
        self.assertEqual(vorher, self.summe())


class Leitungen(Chatgrund):
    def test_viele_gleichzeitig(self):
        """Sechs echte Verbindungen reden durcheinander, einige trennen sich mittendrin. Jeder hört jede Zeile höchstens einmal."""
        from websockets.asyncio.client import connect
        from websockets.asyncio.server import serve
        self.w.jetzt = Welt.jetzt
        for h in (self.a, self.b, self.c): self.w.weg(h)
        namen = [a+b for a in ("Tam", "Kor") for b in ("dra", "gil", "mos")]
        async def lauf():
            s = Dienst(self.w)
            uhr = asyncio.create_task(s.uhr())
            async with serve(s.beitritt, "127.0.0.1", 0, origins=[None], max_size=2048) as netz:
                weg = f"ws://127.0.0.1:{netz.sockets[0].getsockname()[1]}/welt"
                async def einer(k, n):
                    hoerte = []
                    async with connect(weg) as ws:
                        await ws.send(json.dumps(dict(typ="beitritt", version=1, name=n, rolle="magie", form="w")))
                        await asyncio.sleep(.5)
                        for i in range(6): await ws.send(json.dumps(dict(typ="chat", nr=i+1, kanal="umgebung", text=f"{n} {i}")))
                        ende = asyncio.get_running_loop().time()+(.2 if k%4==0 else 2.)
                        while (rest := ende-asyncio.get_running_loop().time())>0:
                            try: hoerte.append(json.loads(await asyncio.wait_for(ws.recv(), rest)))
                            except asyncio.TimeoutError: break
                    return hoerte
                r = await asyncio.gather(*(einer(k, n) for k, n in enumerate(namen)))
            s.stop.set(); await uhr
            self.assertFalse(s.fatal)
            return r
        r = asyncio.run(asyncio.wait_for(lauf(), 40))
        self.zeilen()
        db = self.w.buch.db
        zeilen = {z["id"]:z for z in db.execute("SELECT * FROM chat")}
        self.assertGreaterEqual(len(zeilen), 5*len(namen))
        for n, hoerte in zip(namen, r):
            ich = next(p["id"] for p in hoerte if p["typ"]=="willkommen")
            chat = [p for p in hoerte if p["typ"]=="chat"]
            self.assertEqual(len({p["id"] for p in chat}), len(chat))
            self.assertEqual([p["id"] for p in chat], sorted(p["id"] for p in chat))
            for p in chat:
                z = zeilen[p["id"]]
                self.assertEqual((p["text"], p["von"]), (z["inhalt"], z["von"]))
                self.assertTrue(ich==z["von"] or ich in json.loads(z["an"]))
            self.assertLessEqual(sum(p["von"]!=ich for p in chat), 30)
        self.assertGreater(sum(p["typ"]=="fehler" for h in r for p in h), 0)  # Die sechste Nachricht scheitert an der Bremse.


if __name__=="__main__":
    unittest.main()
