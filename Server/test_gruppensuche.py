"""Gruppensuche: Aushang, Bewerbung, Aufnahme, Missbrauch, gleichzeitige Zusagen. Aufruf im Ordner Server: python -B -m unittest test_gruppensuche"""
import unittest

import gruppensuche
import klassen
from test_freunde import NAMEN, Freundegrund, verbunden

ALLE = list(gruppensuche.KLASSEN)
GUT = dict(zweck="Jagd", klassen=ALLE, ab=1, bis=20, rolle=2, rollen=[0, 1, 2])


class Suchgrund(Freundegrund):
    def aushang(self, h, **f):
        return self.tu(h, "sucheAushang", **(GUT|f))

    def takt(self, s=3.):
        super().takt(s)
        self.w.meldungen.clear()
        self.w.gruppensuche.tick(s)
        self.w.gruppen.tick(s)

    def gesuche(self, h, **f):
        self.tu(h, "suche", **f)
        return self.post_an(h, "suche")[0]["gesuche"]

    def trupp(self, h):
        return self.w.gruppen.partner.get(h.id, ())


class Suche(Suchgrund):
    def test_vom_aushang_zur_gruppe(self):
        self.b.x += 300  # Bewerben geht über jede Entfernung.
        self.aushang(self.a)
        g = self.gesuche(self.b)[0]
        self.assertEqual((g["id"], g["name"], g["zweck"], g["frei"], g["mitglieder"], g["passt"]), (self.a.id, "Amelie", "Jagd", 4, ["magie"], True))
        self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2)
        self.assertEqual([q["name"] for q in self.post_an(self.a, "sucheLage")[0]["bewerbungen"]], ["Bela"])
        self.assertEqual(self.trupp(self.a), ())  # Ohne Zusage passiert nichts.
        self.tu(self.a, "sucheAntwort", figur=self.b.id, ja=True)
        self.assertEqual(self.trupp(self.b), (self.a.id, self.b.id))
        self.assertEqual([q["name"] for q in self.post_an(self.b, "gruppe")[0]["mitglieder"]], ["Amelie", "Bela"])
        self.assertEqual(self.gesuche(self.c)[0]["frei"], 3)  # Das Gesuch bleibt, bis die Gruppe voll ist.
        self.nicht(self.a, "sucheAntwort", figur=self.b.id, ja=True)
        self.assertIn("schon in einer Gruppe", self.nicht(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2))
        self.assertIn("Gruppenleitung", self.nicht(self.b, "sucheAushang", **GUT))

    def test_volle_gruppe_schliesst(self):
        self.aushang(self.a)
        for h in (self.b, self.c): self.tu(h, "sucheBewerben", gesuch=self.a.id, rolle=2)
        self.w.gruppen.limit = 2
        self.tu(self.a, "sucheAntwort", figur=self.b.id, ja=True)
        self.assertIn("voll", self.post_an(self.c, "meldung")[0]["text"])
        self.assertEqual(self.gesuche(self.c), []); self.assertEqual(self.w.gruppensuche.bewerber, {})
        self.nicht(self.a, "sucheAntwort", figur=self.c.id, ja=True)

    def test_absage_frist_und_zurueck(self):
        self.aushang(self.a)
        self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2); self.assertIn("unterwegs", self.nicht(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2))
        self.tu(self.a, "sucheAntwort", figur=self.b.id, ja=False)
        self.assertIn("anders entschieden", self.post_an(self.b, "meldung")[0]["text"])
        self.assertIn("warten", self.nicht(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2))
        self.w.heute += 61
        self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2); self.tu(self.b, "sucheZurueck", gesuch=self.a.id)
        self.assertEqual(self.post_an(self.a, "sucheLage")[-1]["bewerbungen"], [])
        self.nicht(self.a, "sucheAntwort", figur=self.b.id, ja=True); self.assertIn("warten", self.nicht(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2))
        self.w.heute += 61
        self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2); self.takt(121.)
        self.assertIn("keine Antwort", self.post_an(self.b, "meldung")[0]["text"])
        self.takt(1800.)
        self.assertEqual(self.gesuche(self.b), []); self.assertIn("nicht mehr", self.nicht(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2))

    def test_wuensche_gelten(self):
        self.aushang(self.a, klassen=["bogen"], ab=1, bis=1)
        self.assertEqual([g["passt"] for g in self.gesuche(self.c)], [False]); self.assertEqual(self.gesuche(self.c, passend=True), [])
        self.assertIn("andere Klassen", self.nicht(self.c, "sucheBewerben", gesuch=self.a.id, rolle=2))
        self.assertEqual(len(self.gesuche(self.b, passend=True, zweck="Jagd")), 1); self.assertEqual(self.gesuche(self.b, zweck="Handel"), [])
        self.b.stufe = 2
        self.nicht(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2)

    def weg(self, h, rolle):
        """Weg mit dieser Rolle, Klasse je nach Bedarf."""
        for name, k in klassen.KLASSEN.items():
            for n, w in enumerate(k.wege, 1):
                if w.rolle==rolle: h.rolle, h.weg, h.stufe = name, n, 5; return

    def test_rolle_folgt_dem_weg(self):
        h = self.a
        h.rolle, h.weg, h.stufe = "krieger", 0, 5
        self.assertEqual(klassen.platz(h), 2)          # Ohne Weg ist niemand Tank.
        lage = lambda:(self.tu(h, "suche"), self.post_an(h, "sucheLage")[-1])[1]
        self.assertEqual((lage()["platz"], lage()["offenerWeg"]), (2, True))
        self.assertIn("deines Weges", self.nicht(h, "sucheAushang", **(GUT|dict(rolle=0))))
        h.weg = 1
        self.assertEqual((lage()["platz"], lage()["offenerWeg"]), (0, False))
        self.nicht(h, "sucheAushang", **GUT)
        h.weg, h.stufe = 0, 1
        self.assertFalse(lage()["offenerWeg"])         # Unter Stufe 3 gibt es nichts zu wählen.

    def test_umlernen_nach_der_bewerbung(self):
        """Wer als Heiler zugesagt oder beworben war und umlernt, zählt sofort mit der neuen Rolle."""
        self.weg(self.a, klassen.TANK); self.weg(self.b, klassen.HEILER); self.weg(self.c, klassen.HEILER)
        self.aushang(self.a, zweck="Mühle", grad=1, rolle=0, rollen=[1])
        self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=1)
        self.weg(self.b, klassen.FERN)
        self.assertIn("besetzt", self.nicht(self.a, "sucheAntwort", figur=self.b.id, ja=True))
        self.assertNotIn(self.b.id, self.w.gruppen.partner)
        self.takt(); self.assertEqual(self.w.gruppensuche.bewerber, {})
        self.assertIn("nicht mehr gesucht", self.post_an(self.b, "meldung")[-1]["text"])
        self.aushang(self.a, zweck="Mühle", grad=1, rolle=0, rollen=[1, 2])
        self.tu(self.c, "sucheBewerben", gesuch=self.a.id, rolle=1); self.tu(self.a, "sucheAntwort", figur=self.c.id, ja=True)
        self.assertEqual(self.w.gruppensuche.offen(self.a.id), (2,))
        self.weg(self.c, klassen.MAGIE)
        self.assertEqual(self.w.gruppensuche.offen(self.a.id), (1, 2))

    def test_muehle_mit_rollen(self):
        """Tank sucht Heiler und Schaden für die Mühle. Ist der Heiler da, wird nur noch Schaden gesucht."""
        self.weg(self.a, klassen.TANK); self.weg(self.b, klassen.HEILER); self.weg(self.c, klassen.FERN)
        self.aushang(self.a, zweck="Mühle", grad=1, rolle=0, rollen=[1, 2])
        g = self.gesuche(self.b)[0]
        self.assertEqual((g["zweck"], g["grad"], g["sucht"], g["als"], g["passt"]), ("Mühle", 1, [1, 2], 1, True))
        self.assertEqual([len(self.gesuche(self.b, **f)) for f in (dict(zweck="Mühle", grad=1), dict(grad=0), dict(rolle=0), dict(rolle=1), dict(zweck="Jagd"))], [1, 0, 0, 1, 0])
        self.assertIn("Rolle", self.nicht(self.c, "sucheBewerben", gesuch=self.a.id, rolle=1))      # Der Weg heilt nicht.
        self.assertIn("Rolle", self.nicht(self.b, "sucheBewerben", gesuch=self.a.id))
        d = self.im_dienst("support"); self.weg(d, klassen.HEILER)
        for h in (self.b, d): self.tu(h, "sucheBewerben", gesuch=self.a.id, rolle=1)
        self.tu(self.c, "sucheBewerben", gesuch=self.a.id, rolle=2)
        self.assertEqual([q["platz"] for q in self.post_an(self.a, "sucheLage")[-1]["bewerbungen"]], [1, 1, 2])
        self.tu(self.a, "sucheAntwort", figur=self.b.id, ja=True)
        self.assertIn("nicht mehr gesucht", self.post_an(d, "meldung")[-1]["text"])
        self.assertEqual(self.gesuche(self.c)[0]["sucht"], [2])
        self.nicht(self.a, "sucheAntwort", figur=d.id, ja=True)
        self.tu(self.a, "sucheAntwort", figur=self.c.id, ja=True)
        self.assertEqual(self.w.gruppensuche.besetzt(self.a.id), [1, 1, 1])
        # Geht der Heiler, wird wieder einer gesucht.
        self.tu(self.b, "gruppeVerlassen")
        self.assertEqual(self.gesuche(d)[0]["sucht"], [1, 2])

    def test_gefunden_schliesst(self):
        self.weg(self.a, klassen.TANK); self.weg(self.b, klassen.HEILER)
        self.aushang(self.a, zweck="Mühle", grad=0, rolle=0, rollen=[1])
        self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=1); self.tu(self.a, "sucheAntwort", figur=self.b.id, ja=True)
        self.assertEqual(self.w.gruppensuche.gesuch, {})
        self.assertIn("schon besetzt", self.nicht(self.a, "sucheAushang", **(GUT|dict(zweck="Mühle", grad=0, rolle=0, rollen=[0, 1]))))
        # Auch wer auf dem alten Weg dazukommt, besetzt einen Platz.
        self.tu(self.a, "gruppeVerlassen")
        self.aushang(self.a, zweck="Mühle", grad=0, rolle=0, rollen=[1])
        self.w.gruppen.partner = {i:(self.a.id, self.b.id) for i in (self.a.id, self.b.id)}
        self.takt(); self.assertEqual(self.w.gruppensuche.gesuch, {})

    def test_anderes_ziel_loest_bewerbungen(self):
        self.aushang(self.a, zweck="Mühle", grad=0); self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2)
        self.aushang(self.a, zweck="Mühle", grad=0, ab=1, bis=19); self.assertEqual(len(self.w.gruppensuche.bewerber), 1)
        self.aushang(self.a, zweck="Mühle", grad=2)
        self.assertEqual(self.w.gruppensuche.bewerber, {}); self.assertIn("etwas anderes", self.post_an(self.b, "meldung")[-1]["text"])

    def test_ohne_rollen(self):
        """Beim Handel zählt keine Rolle."""
        self.aushang(self.a, zweck="Handel")
        g = self.gesuche(self.b)[0]
        self.assertEqual((g["sucht"], g["als"], g["grad"], g["passt"]), ([], -1, -1, True))
        self.tu(self.b, "sucheBewerben", gesuch=self.a.id); self.assertEqual(self.post_an(self.a, "sucheLage")[-1]["bewerbungen"][0]["platz"], -1)
        self.tu(self.a, "sucheAntwort", figur=self.b.id, ja=True); self.assertEqual(self.trupp(self.a), (self.a.id, self.b.id))

    def test_ausgeblendete_finden_sich_nicht(self):
        self.aushang(self.a)
        nichts = self.nicht(self.c, "sucheBewerben", gesuch=99999, rolle=2)
        self.tu(self.b, "chatAusblenden", figur=self.a.id, an=True)
        self.assertEqual(self.gesuche(self.b), []); self.assertEqual(nichts, self.nicht(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2))
        self.tu(self.b, "chatAusblenden", figur=self.a.id, an=False); self.tu(self.a, "chatAusblenden", figur=self.b.id, an=True)
        self.assertEqual(self.gesuche(self.b), []); self.assertEqual(nichts, self.nicht(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2))
        # Erst nach der Bewerbung ausgeblendet: keine gemeinsame Gruppe.
        self.tu(self.c, "sucheBewerben", gesuch=self.a.id, rolle=2); self.tu(self.c, "chatAusblenden", figur=self.a.id, an=True)
        self.assertEqual(self.nicht(self.a, "sucheAntwort", figur=self.c.id, ja=True), "Gerade nicht verfügbar.")

    def test_weg_ist_weg(self):
        self.aushang(self.a); self.aushang(self.c)
        for h in (self.a, self.c): self.tu(self.b, "sucheBewerben", gesuch=h.id, rolle=2)
        self.w.meldungen.clear(); self.w.weg(self.a)
        self.assertIn("nicht mehr", self.post_an(self.b, "meldung")[0]["text"])
        self.w.weg(self.b)
        self.assertEqual(self.post_an(self.c, "sucheLage")[-1]["bewerbungen"], [])
        self.nicht(self.c, "sucheAntwort", figur=self.b.id, ja=True)
        self.assertEqual((self.w.gruppensuche.bewerber, list(self.w.gruppensuche.gesuch)), ({}, [self.c.id]))

    def test_nur_eine_gruppe(self):
        """Zwei Leitungen sagen derselben Person zu. Die zweite Zusage geht ins Leere."""
        self.aushang(self.a); self.aushang(self.c)
        for h in (self.a, self.c): self.tu(self.b, "sucheBewerben", gesuch=h.id, rolle=2)
        self.tu(self.a, "sucheAntwort", figur=self.b.id, ja=True)
        self.assertIn("nicht mehr", self.nicht(self.c, "sucheAntwort", figur=self.b.id, ja=True))
        self.assertEqual((self.trupp(self.b), self.trupp(self.c)), ((self.a.id, self.b.id), ()))
        # Beitritt auf dem alten Weg beendet Bewerbungen ebenso.
        self.w.heute += 61
        d = self.im_dienst("support"); d.x, d.z = self.c.x, self.c.z
        self.tu(d, "sucheBewerben", gesuch=self.c.id, rolle=2); self.tu(self.a, "gruppeVerlassen"); self.c.x, self.c.z = d.x, d.z
        self.aushang(self.b); self.tu(self.b, "gruppeEinladen", ziel=d.id)
        nr = self.w.gruppen.post[d.id][0]
        self.tu(d, "gruppeAnnehmen", einladung=nr); self.takt()
        self.assertEqual(self.w.gruppensuche.bewerber, {}); self.assertEqual(self.trupp(d), (self.b.id, d.id))
        self.tu(self.b, "gruppeVerlassen"); self.assertEqual(self.trupp(d), ())

    def test_leitung_wechselt(self):
        self.aushang(self.a); self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2)
        self.w.gruppen.partner = {i:(self.c.id, self.a.id) for i in (self.a.id, self.c.id)}
        self.nicht(self.a, "sucheAntwort", figur=self.b.id, ja=True)
        self.takt()
        self.assertEqual(self.w.gruppensuche.gesuch, {}); self.assertEqual(self.post_an(self.a, "sucheLage")[-1]["meins"], None)

    def test_kampf_und_tod(self):
        self.aushang(self.a); self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2)
        self.b.hp = 0
        self.assertIn("verfügbar", self.nicht(self.a, "sucheAntwort", figur=self.b.id, ja=True))
        self.b.hp = 100; self.a.duel = self.c.id
        self.nicht(self.a, "sucheAntwort", figur=self.b.id, ja=True)
        self.a.duel = 0
        self.tu(self.a, "sucheAntwort", figur=self.b.id, ja=True)

    def test_fluestern_nach_bewerbung(self):
        self.stummer(self.a, "Hallo du", "fluestern", "Bela")
        self.aushang(self.a); self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2)
        self.sag(self.a, "Wann hast du Zeit?", "fluestern", "Bela"); self.sag(self.b, "Jetzt", "fluestern", "Amelie")
        self.spaeter(2000)
        self.stummer(self.a, "Und morgen?", "fluestern", "Bela")

    def test_unsichtbare_leitung(self):
        d = self.im_dienst("moderation")
        self.aushang(d); self.tu(self.b, "sucheBewerben", gesuch=d.id, rolle=2)
        self.tu(d, "leitung", was="beobachten", ziel=self.a.id, grund="Hinweis auf Beleidigungen")
        self.assertEqual(self.gesuche(self.b), []); self.nicht(d, "sucheAushang", **GUT)
        self.takt(); self.assertEqual(self.w.gruppensuche.gesuch, {})

    def test_zweitfigur_und_mengen(self):
        self.aushang(self.a)
        anton = self.w.neu(dict(typ="beitritt", version=1, ticket=self.ticket["Anton"]))[0]
        self.assertIn("schon ein Gesuch", self.nicht(anton, "sucheAushang", **GUT))
        self.aushang(self.a, zweck="Handel"); self.assertEqual(self.gesuche(self.b)[0]["zweck"], "Handel")
        alt, gruppensuche.EINGANG = gruppensuche.EINGANG, 1
        self.addCleanup(setattr, gruppensuche, "EINGANG", alt)
        self.tu(self.b, "sucheBewerben", gesuch=self.a.id, rolle=2); self.assertIn("sehr viele", self.nicht(self.c, "sucheBewerben", gesuch=self.a.id, rolle=2))

    def test_falsche_angaben(self):
        gut = GUT
        for f in (dict(zweck="Gold kaufen"), dict(zweck=None), dict(zweck=["Jagd"]), dict(klassen=[]), dict(klassen="magie"), dict(klassen=["dieb"]), dict(klassen=[["magie"]]),
                  dict(klassen=ALLE*5), dict(ab=0), dict(bis=21), dict(ab=5, bis=4), dict(ab="1"), dict(ab=None), dict(text="Frei"), dict(rolle=0), dict(rolle=-1), dict(rolle=None), dict(rolle=True), dict(rollen=[]), dict(rollen=[3]), dict(rollen=[True]), dict(rollen=2),
                  dict(rollen=[2]*9), dict(zweck="Mühle"), dict(zweck="Mühle", grad=3), dict(zweck="Mühle", grad="1"), dict(zweck="Mühle", grad=True)):
            self.nicht(self.a, "sucheAushang", **(gut|f))
        self.assertEqual(self.w.gruppensuche.gesuch, {})
        for f in (dict(zweck="Gold"), dict(zweck=[]), dict(passend=1), dict(ab=-1), dict(ab="0"), dict(rolle=3), dict(rolle=True), dict(grad=9), dict(je=0), dict(je=21)): self.nicht(self.a, "suche", **f)
        self.aushang(self.a)
        for i in (0, "1", None, True, self.a.id, 2**70): self.nicht(self.a, "sucheBewerben", gesuch=i, rolle=2)
        self.nicht(self.a, "sucheAntwort", figur=self.b.id, ja=True); self.nicht(self.b, "sucheEnde"); self.nicht(self.b, "sucheZurueck", gesuch=self.a.id)

    def test_liste_in_seiten(self):
        s = self.w.gruppensuche
        self.aushang(self.a)
        g = s.gesuch.pop(self.a.id)
        viele = []
        for i in range(45):
            h = self.w.neu(dict(typ="beitritt", version=1, name="Q"+"bcdfghjklm"[i%10]+"aeiou"[i//10]+"ro", rolle="magie", form="w"))[0]
            h.x += 30+i; viele.append(h); s.gesuch[h.id] = dict(g, ende=g["ende"]+i)
        self.tu(self.b, "chatAusblenden", figur=viele[-1].id, an=True); self.tu(viele[-2], "chatAusblenden", figur=self.b.id, an=True)
        ids = [q["id"] for ab in (0, 20, 40) for q in self.gesuche(self.b, ab=ab)]
        self.assertEqual(ids, [h.id for h in viele[-3::-1]])
        self.assertEqual([q["id"] for q in self.gesuche(self.b, ab=7, je=7)], ids[7:14])

    def test_gleichzeitig_ueber_echte_verbindungen(self):
        """Zwei Gesuche, vier bewerben sich bei beiden, beide sagen allen zu. Jede Figur landet in genau einer Gruppe."""
        for h in (self.a, self.b, self.c): self.w.weg(h)
        import asyncio
        async def einer(tu, bis, n, i):
            if n in NAMEN[:2]:
                assert (await tu("sucheAushang", **GUT))["typ"]=="ok"
                await asyncio.sleep(.6)
                for j in [k[0] for k in list(self.w.gruppensuche.bewerber) if k[1]==i]:
                    await tu("sucheAntwort", figur=j, ja=True)
            else:
                await asyncio.sleep(.3)
                for g in list(self.w.gruppensuche.gesuch): await tu("sucheBewerben", gesuch=g, rolle=2)
            fertig.append(i)
            while len(fertig)<len(NAMEN): await asyncio.sleep(.02)
            if not stand: stand.update({j:self.w.gruppen.partner.get(j, ()) for j in fertig})  # Ein Augenblick für alle, bevor sich jemand trennt.
            await asyncio.sleep(.2)
        fertig, stand = [], {}
        verbunden(self.w, NAMEN, einer)
        r = list(stand.items())
        for i, trupp in r:
            self.assertTrue(i in trupp and 2<=len(trupp)<=5 or not trupp, r)
        self.assertEqual(sum(map(len, {t for _, t in r})), len([1 for _, t in r if t])); self.assertGreaterEqual(len([1 for _, t in r if t]), 5)


if __name__=="__main__":
    unittest.main()
