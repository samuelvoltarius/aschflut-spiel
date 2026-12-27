"""Website gegen einen echten Spielserver im eigenen Vorgang, mit eigener Testwelt im Temp-Ordner.

python -X utf8 -B -m unittest test_website        (im Ordner Website)
"""
import asyncio
import hashlib
import json
import html
import re
import secrets
import shutil
import socket
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path
from unittest import mock
import httpx

HIER = Path(__file__).resolve().parent
sys.path[:0] = [str(HIER), str(HIER.parent/"Server")]
import app as website  # noqa: E402
import bilder  # noqa: E402
import start  # noqa: E402
import besitz  # noqa: E402
import inhalte  # noqa: E402
import konten  # noqa: E402
import tickets  # noqa: E402
import verwaltung  # noqa: E402
from testwelt import fuelle  # noqa: E402

konten._SCRYPT["n"] = 2**12  # Nur im Test: gleicher Weg, weniger Rechenzeit.
konten._SCRYPT["p"] = 1


def freier_port():
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


class Welt:
    """Spielserver als eigener Vorgang, damit ein Absturz ein echter Absturz ist."""
    def __init__(self, ordner):
        self.ordner, self.port, self.spiel = ordner, freier_port(), freier_port()
        (ordner/"web.schluessel").write_text(secrets.token_hex(32))
        self.an()

    def an(self):
        (self.ordner/"stopp").unlink(missing_ok=True)
        self.log = open(self.ordner/"server.log", "a", encoding="utf8")
        self.p = subprocess.Popen([sys.executable, "-X", "utf8", "-B", str(HIER/"testdienst.py"), "--db", str(self.ordner/"welt.db"), "--port", str(self.spiel),
                                   "--web", str(self.port), "--webschluessel", str(self.ordner/"web.schluessel"), "--stopdatei", str(self.ordner/"stopp")],
                                  cwd=HIER.parent/"Server", stdout=self.log, stderr=self.log)
        ende = time.time()+20
        while time.time()<ende:
            try:
                socket.create_connection(("127.0.0.1", self.port), .2).close()
                return
            except OSError:
                time.sleep(.05)
        raise RuntimeError((self.ordner/"server.log").read_text("utf8"))

    def absturz(self):
        self.p.kill(); self.p.wait(); self.log.close()

    def aus(self):
        (self.ordner/"stopp").write_text("x")
        try:
            self.p.wait(10)
        except subprocess.TimeoutExpired:
            self.p.kill()
        self.p.wait(); self.log.close()


def setUpModule():
    global T, W, D
    T = Path(tempfile.mkdtemp(prefix="aschflut-test-"))
    fuelle(T, rollen=True)
    D = json.loads((T/"testkonten.json").read_text("utf8"))
    W = Welt(T)


def tearDownModule():
    W.aus()
    shutil.rmtree(T, ignore_errors=True)


class Browser:
    """Folgt nicht von selbst weiter, merkt sich Kekse und schickt Formulare wie ein Browser."""
    def __init__(self, test, ip="127.0.0.1"):
        self.c = httpx.AsyncClient(transport=httpx.ASGITransport(app=test.app, client=(ip, 1), raise_app_exceptions=True), base_url="http://127.0.0.1")
        test.addAsyncCleanup(self.c.aclose)

    async def hol(self, pfad, status=200):
        r = await self.c.get(pfad)
        assert r.status_code==status, (pfad, r.status_code, r.headers.get("location"))
        return r.text

    async def marke(self, pfad="/hilfe"):
        t = await self.hol(pfad)
        m = re.search(r'name="marke" value="([^"]+)"', t)
        return m[1] if m else re.search(r'name="marke" value="([^"]+)"', await self.hol("/anmelden"))[1]

    async def schick(self, pfad, _marke=None, _kopf=None, **f):
        f.setdefault("kennung", secrets.token_urlsafe(18))
        return await self.c.post(pfad, data=dict(f, marke=_marke or await self.marke()), headers=_kopf or {"Origin":"http://127.0.0.1"})

    async def tu(self, pfad, **f):
        """Aktion ausführen und den Hinweis der nächsten Seite lesen: (gut, Text)."""
        r = await self.schick(pfad, **f)
        assert r.status_code==303, (pfad, r.status_code)
        t = await self.hol(r.headers["location"].split("#")[0])
        m = re.search(r'class="meldung (gut|schlecht)" role="\w+">.*?<p>(.*?)</p>', t, re.S)
        assert m, (pfad, r.headers["location"], t[-900:])
        return m[1]=="gut", m[2]


class Grund(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.ordner = Path(tempfile.mkdtemp(dir=T))
        shutil.copy(T/"website.schluessel", self.ordner)
        q, z = konten.sqlite3.connect(T/"konten.db"), konten.sqlite3.connect(self.ordner/"konten.db")
        q.backup(z); q.close(); z.close()
        self.app = website.baue(self.ordner, W.port, (T/"web.schluessel").read_bytes().strip())
        self.k = self.app.state.konten
        self.dt = 0
        self.k.uhr = lambda:time.time()+self.dt
        self.f = D["figuren"]
        self.addCleanup(self.k.db.close)

    def zugang(self, name):
        return next(x for x in D["konten"] if x["mail"].startswith(name))

    def id(self, name):
        return self.k.eins("SELECT id FROM konto WHERE mail=?", self.zugang(name)["mail"])[0]

    def code(self, name, versatz=0):
        import base64
        return konten.totp(base64.b32decode(self.zugang(name)["geheim"]), self.k.jetzt()//30+versatz)

    async def rein(self, name, ip="127.0.0.1"):
        b, z = Browser(self, ip), self.zugang(name)
        r = await b.schick("/anmelden", mail=z["mail"], kennwort=z["kennwort"])
        self.assertEqual(r.status_code, 303, r.text[-500:])
        if "geheim" in z:
            self.assertIn("/anmelden/code", r.headers["location"])
            r = await b.schick("/anmelden/code", _marke=await b.marke("/anmelden/code"), code=self.code(name))
            self.assertEqual(r.status_code, 303)
        return b

    async def innen(self):
        return await self.app.state.welt.frage("innen", rolle="administration", konto="f"*32)

    async def summe(self):
        d = await self.innen()   # Das Dorf fördert, verbraucht und verkauft nebenher selbst (Server/lieferketten.py).
        return {k:n-d["dorf"].get(k, 0) for k, n in d["besitz"].items()}

    def brief(self):
        return max((self.ordner/"briefe").glob("*.txt"), key=lambda p:p.stat().st_mtime_ns).read_text("utf8")

    async def gold(self, konto, name):
        return next(x["gold"] for x in await self.app.state.welt.frage("uebersicht", konto=self.id(konto)) if x["name"]==name)

    async def angebot(self, preis=10, sofort=20, menge=1, b=None):
        b = b or await self.rein("spieler2")
        r = await b.schick(f"/konto/figur/{self.f['Cassian']}/verkaufen", ware="holz", menge=menge, quelle="tasche", start=preis, sofort=sofort, stunden=24)
        self.assertRegex(r.headers["location"], r"/auktion/\d+")
        return int(r.headers["location"].split("/")[-1])


class Anmeldung(Grund):
    async def test_registrieren_bestaetigen_anmelden_abmelden(self):
        b, pw = Browser(self), secrets.token_urlsafe(14)
        r = await b.schick("/registrieren", mail="Neu@Aschflut.test", kennwort=pw)
        self.assertIn("Sieh in dein Postfach", r.text)
        self.assertEqual((await b.schick("/anmelden", mail="neu@aschflut.test", kennwort=pw)).status_code, 422)  # noch nicht bestätigt
        weg = re.search(r"/bestaetigen/\S+", self.brief())[0]
        self.assertIn("Ein Klick fehlt noch", await b.hol(weg))
        self.assertIn("Ein Klick fehlt noch", await b.hol(weg))  # Ansehen verbraucht nichts
        self.assertIn("bestätigt", (await b.schick(weg)).text)
        self.assertEqual((await b.schick(weg)).status_code, 422)  # nur einmal
        r = await b.schick("/anmelden", mail="neu@aschflut.test", kennwort=pw)
        self.assertEqual(r.status_code, 303)
        self.assertIn("httponly", r.headers["set-cookie"].lower()); self.assertIn("samesite=lax", r.headers["set-cookie"].lower())
        keks = b.c.cookies["af_sitzung"]
        self.assertIn("Meine Figuren", await b.hol("/konto"))
        await b.schick("/abmelden")
        b.c.cookies.set("af_sitzung", keks)
        await b.hol("/konto", 303)  # Die alte Marke ist auf dem Server tot.

    async def test_testbetrieb_zeigt_den_link(self):
        for adresse in (None, "0.0.0.0", "192.168.0.5", "::", "localhost"):
            with self.assertRaises(ValueError):
                website.baue(self.ordner, W.port, b"x"*32, adresse, True)
        self.assertFalse(self.app.state.testbetrieb)  # Ohne ausdrückliche Angabe aus.
        app = website.baue(self.ordner, W.port, (T/"web.schluessel").read_bytes().strip(), "127.0.0.1", True)
        self.addCleanup(app.state.konten.db.close)
        aus, self.app = self.app, app
        b, pw = Browser(self), secrets.token_urlsafe(14)
        t = (await b.schick("/registrieren", mail="probe@aschflut.test", kennwort=pw)).text
        self.assertIn("Es kommt keine E-Mail", t); self.assertNotIn("Postfach", t)
        weg = re.search(r'href="(/bestaetigen/[^"]+)"', t)[1]
        self.assertIn(weg, self.brief())
        self.assertIn("Ein Klick fehlt noch", await b.hol(weg))
        self.assertIn("bestätigt", (await b.schick(weg)).text)
        self.assertEqual((await b.schick("/anmelden", mail="probe@aschflut.test", kennwort=pw)).status_code, 303)
        c = Browser(self)
        self.assertIn("gibt es schon", (await c.schick("/registrieren", mail="probe@aschflut.test", kennwort=pw)).text)
        t = (await c.schick("/vergessen", mail="probe@aschflut.test")).text
        self.assertIn("Es kommt keine E-Mail", t); self.assertNotRegex(t, r"/neu/[\w-]{20}")  # Kein Weg in fremde Konten über die Seite.
        # Weitergeleitet, von einem anderen Rechner oder ohne Testbetrieb: nie ein Link.
        z = dict(kennwort=pw)
        antworten = [await c.schick("/registrieren", mail=f"a{i}@aschflut.test", _kopf={"Origin":"http://127.0.0.1", k:"1.2.3.4"}, **z) for i, k in enumerate(("X-Forwarded-For", "Forwarded", "Via", "X-Real-IP"))]
        antworten.append(await Browser(self, "10.0.0.9").schick("/registrieren", mail="b@aschflut.test", **z))
        self.app = aus
        antworten.append(await Browser(self).schick("/registrieren", mail="c@aschflut.test", **z))
        for r in antworten:
            self.assertEqual(r.status_code, 200); self.assertIn("Sieh in dein Postfach", r.text); self.assertNotIn("/bestaetigen/", r.text)

    async def test_startbilder_sind_austauschbar(self):
        alle = [bilder.KOPF, bilder.MARKT, bilder.SCHLUSS, *bilder.KLASSEN.values(), *bilder.VOELKER.values()]
        dateien = [m["datei"] for m in alle]+[bilder.ORT.format(ort=o, zeit=z) for o, _ in inhalte.ORTE for z, _ in inhalte.ZEITEN]
        dateien += [bilder.gesicht(dict(volk=v, form=f)) for v in ("Mensch", "Zwerg", "Elf") for f in "mw"]
        dateien += [f"{o}/{i:03}.webp" for o, n in bilder.folge().values() for i in range(n)]
        self.assertEqual([d for d in dateien if not (bilder.STATISCH/d).is_file()], [])
        self.assertEqual({k["id"] for k in inhalte.KLASSEN}, set(bilder.KLASSEN)); self.assertEqual({v["name"] for v in inhalte.VOELKER}, set(bilder.VOELKER))
        b, alt = Browser(self), (bilder.KOPF, bilder.FOLGE)
        t = await b.hol("/")
        self.assertIn(f'data-breit-zahl="{bilder.folge()["breit"][1]}"', t); self.assertNotIn("data-warte", t)
        try:
            bilder.KOPF, bilder.FOLGE = dict(alt[0], datei="bild/neu.webp"), None
            t = await b.hol("/")
            self.assertIn("/statisch/bild/neu.webp?", t); self.assertIn("flutnacht still", t); self.assertNotIn("data-breit", t); self.assertNotIn("flut.webp", t)
            self.assertIn("/statisch/bild/neu.webp?", await b.hol("/welt"))
        finally:
            bilder.KOPF, bilder.FOLGE = alt

    async def test_antworten_verraten_kein_konto(self):
        b, alt = Browser(self), self.zugang("spieler1")["mail"]
        texte = [re.sub(r'value="[^"]*"', "", (await b.schick(p, mail=m, kennwort="vier ruhige Wellen")).text)
                 for p in ("/registrieren", "/vergessen") for m in (alt, "niemand@aschflut.test")]
        self.assertEqual(texte[0], texte[1]); self.assertEqual(texte[2], texte[3])
        a = await b.schick("/anmelden", mail=alt, kennwort="falsch falsch falsch"); c = await b.schick("/anmelden", mail="niemand@aschflut.test", kennwort="falsch falsch falsch")
        f = lambda r:re.search(r'feldfehler" role="alert">(.*?)<', r.text)[1]
        self.assertEqual(f(a), f(c))

    async def test_fehlversuche_werden_begrenzt(self):
        b, z = Browser(self), self.zugang("spieler1")
        for _ in range(6):
            await b.schick("/anmelden", mail=z["mail"], kennwort="ganz sicher falsch")
        r = await b.schick("/anmelden", mail=z["mail"], kennwort=z["kennwort"])
        self.assertEqual(r.status_code, 422); self.assertIn("zu viele Versuche", r.text)
        self.dt = 901
        self.assertEqual((await b.schick("/anmelden", mail=z["mail"], kennwort=z["kennwort"])).status_code, 303)

    async def test_kennwort_zuruecksetzen_meldet_alle_ab(self):
        alt, b, z = await self.rein("spieler1"), Browser(self), self.zugang("spieler1")
        await b.schick("/vergessen", mail=z["mail"])
        weg = re.search(r"/neu/\S+", self.brief())[0]
        self.assertEqual((await b.schick(weg, kennwort="kurz")).status_code, 422)  # Link bleibt gültig
        self.assertIn("neue Kennwort gilt", (await b.schick(weg, kennwort="Asche treibt obenauf")).text)
        self.assertEqual((await b.schick(weg, kennwort="Noch ein anderes Wort")).status_code, 422)
        await alt.hol("/konto", 303)
        self.assertEqual((await b.schick("/anmelden", mail=z["mail"], kennwort=z["kennwort"])).status_code, 422)
        self.assertEqual((await b.schick("/anmelden", mail=z["mail"], kennwort="Asche treibt obenauf")).status_code, 303)
        await b.schick("/vergessen", mail=z["mail"]); weg = re.search(r"/neu/\S+", self.brief())[0]
        self.dt = 1801
        self.assertIn("abgelaufen", await b.hol(weg))

    async def test_formularschutz(self):
        b = await self.rein("spieler1")
        for kopf, marke in (({"Origin":"http://127.0.0.1"}, "falsch"), ({"Origin":"https://fremd.example"}, await b.marke()), ({"Origin":"null"}, await b.marke()),
                            ({"Sec-Fetch-Site":"cross-site"}, await b.marke())):
            r = await b.schick("/konto/haupt", _marke=marke, _kopf=kopf, held=self.f["Bruna"])
            self.assertEqual(r.headers["location"], "/fehler/formular")
        self.assertIn("haupt-figur", (await b.hol("/konto")).split("Bruna")[0])
        r = await Browser(self).c.get("/", headers={"Host":"fremd.example"})
        self.assertEqual(r.status_code, 400)

    async def test_kopfzeilen_und_weiterleitung(self):
        r = await Browser(self).c.get("/anmelden?weiter=https://fremd.example")
        self.assertIn("script-src 'self'", r.headers["content-security-policy"]); self.assertNotIn("unsafe", r.headers["content-security-policy"])
        self.assertIn('name="weiter" value="/konto"', r.text)
        self.assertEqual(website.innen("//fremd.example"), "/konto")

    async def test_geraete_und_kennwortwechsel(self):
        a, b = await self.rein("spieler1"), await self.rein("spieler1")
        self.assertTrue((await a.tu("/konto/sicherheit/geraete", zurueck="/konto/sicherheit"))[0])
        await b.hol("/konto", 303); await a.hol("/konto")
        b = await self.rein("spieler1")
        self.assertFalse((await a.tu("/konto/sicherheit/kennwort", alt="falsch", kennwort="Drei leise Glocken"))[0])
        self.assertTrue((await a.tu("/konto/sicherheit/kennwort", alt=self.zugang("spieler1")["kennwort"], kennwort="Drei leise Glocken"))[0])
        await b.hol("/konto", 303); await a.hol("/konto")

    async def test_kennwort_steht_nirgends_im_klartext(self):
        w = self.k.eins("SELECT kennwort FROM konto LIMIT 1")[0]
        self.assertTrue(w.startswith("scrypt$"))
        roh = b"".join(p.read_bytes() for p in self.ordner.glob("konten.db*"))
        for z in D["konten"]:
            self.assertNotIn(z["kennwort"].encode(), roh)

    async def test_daten_und_loeschen(self):
        b, z = Browser(self), "geht@aschflut.test"
        await b.schick("/registrieren", mail=z, kennwort="Vier ferne Lichter"); await b.schick(re.search(r"/bestaetigen/\S+", self.brief())[0])
        await b.schick("/anmelden", mail=z, kennwort="Vier ferne Lichter")
        d = (await b.schick("/konto/daten/laden")).json()
        self.assertEqual(d["konto"]["mail"], z); self.assertNotIn("kennwort", json.dumps(d))
        self.assertTrue((await b.tu("/konto/daten/loeschen", alt="Vier ferne Lichter"))[0])
        self.assertEqual(self.k.faellig(), [])
        self.assertIn("bleibt", (await b.tu("/konto/daten/loeschen", was="abbrechen"))[1])
        await b.tu("/konto/daten/loeschen", alt="Vier ferne Lichter")
        self.dt = konten.LOESCHFRIST+1
        k = self.k.faellig()
        self.assertEqual(len(k), 1)
        t = asyncio.create_task(website.fristen(self.app)); await asyncio.sleep(.5); t.cancel()
        self.assertIsNone(self.k.eins("SELECT 1 FROM konto WHERE mail=?", z))


ACHT = {"Krieger", "Bogenschütze", "Magier", "Glockenhüter", "Flutrufer", "Wildhüter", "Schattenklinge", "Spielmann"}


class Klassenseite(Grund):
    async def test_klassen_wie_im_netzspiel_sechs_voelker(self):
        t = await Browser(self).hol("/klassen")
        haupt = t[t.index("<main"):t.index("</main>")]
        da = {k["name"] for k in inhalte.KLASSEN}
        voelker, kommen = {v["name"] for v in inhalte.VOELKER}, {v["name"] for v in inhalte.VOELKER_IN_ARBEIT}
        self.assertEqual(voelker|kommen, {"Menschen", "Zwerge", "Elfen", "Orks", "Gratvolk", "Flutgeborene"})
        # Die Seite zeigt genau die Klassen, die das Netzspiel anbietet.
        titel = (Path(__file__).resolve().parent.parent/"Spiel/Netzklassen.cs").read_text("utf-8-sig")
        self.assertEqual(da, {verwaltung.KLASSE[k] for k in re.findall(r'new Netzklasse\{Kennung="(\w+)"', titel)})
        for seite in (t, await Browser(self).hol("/")):
            for n in ACHT-da: self.assertNotIn(n, seite)
            self.assertNotRegex(seite, r"(?i)klassen in arbeit|(weitere|acht) klassen")
        self.assertEqual(len(voelker), len(verwaltung.VOLK))
        self.assertEqual(set(re.findall(r"<h3>(.*?)</h3>", haupt)), da|voelker|kommen)
        marke = '<span class="inarbeit">In Arbeit</span>'
        for n in kommen: self.assertIn(marke+f"<h3>{n}</h3>", haupt)
        for n in da|voelker: self.assertNotIn(marke+f"<h3>{n}</h3>", haupt)
        for k in inhalte.KLASSEN:
            self.assertEqual(len(k["wege"]), 3)
            self.assertTrue((website.HIER/"statisch"/website.bilder.KLASSEN[k["id"]]["datei"]).is_file(), k["id"])
            for n, _, text, stand in k["wege"]:
                self.assertEqual(f"<strong>{n}</strong> {marke}" in haupt, not stand, n)
                self.assertEqual(bool(text), bool(stand), n)  # Wirkungen nur nennen, wenn es sie im Spiel gibt.


class Rechte(Grund):
    async def test_seiten_je_rolle(self):
        b = Browser(self)
        for p in ("/konto", "/konto/post", "/konto/sicherheit", "/auktion/meine", "/verwaltung"):
            self.assertIn("/anmelden", (await b.c.get(p)).headers["location"])
        erlaubt = {"spieler1":(), "support":("", "/konten", "/figuren", "/meldungen", "/dienst"), "moderation":("", "/konten", "/figuren", "/meldungen", "/dienst", "/auktionen"),
                   "leitung":("", "/konten", "/figuren", "/meldungen", "/dienst", "/auktionen", "/neuigkeiten", "/protokoll")}
        for name, ja in erlaubt.items():
            b = await self.rein(name)
            for p in erlaubt["leitung"]:
                r = await b.c.get("/verwaltung"+p)
                self.assertEqual(r.status_code, 200 if p in ja else 303, (name, p))

    async def test_fremde_figur_bleibt_zu(self):
        b = await self.rein("spieler1")
        self.assertEqual((await b.c.get(f"/konto/figur/{self.f['Cassian']}")).headers["location"], "/fehler/nichts")
        vorher = await self.summe()
        for tat, f in (("raeumen", dict(ware="holz", menge=1, nach="lager")), ("verkaufen", dict(ware="holz", menge=1, quelle="tasche", start=1)), ("senden", dict(an="Amelie", betreff="Her damit", gold=100))):
            self.assertFalse((await b.tu(f"/konto/figur/{self.f['Cassian']}/{tat}", zurueck="/konto", **f))[0])
        self.assertEqual(await self.summe(), vorher)

    async def test_ohne_zweite_stufe_keine_verwaltung(self):
        b, z = Browser(self), self.zugang("leitung")
        await b.schick("/anmelden", mail=z["mail"], kennwort=z["kennwort"])
        self.assertEqual((await b.c.get("/verwaltung")).headers["location"], "/anmelden/code")
        self.assertEqual((await b.c.get("/konto")).headers["location"], "/anmelden/code")
        self.k.tu("DELETE FROM zweitfaktor WHERE konto=?", self.id("leitung"))
        self.assertIn("/konto/sicherheit", (await b.c.get("/verwaltung")).headers["location"])
        r = await b.schick(f"/verwaltung/konten/{self.id('spieler1')}/sperren", dauer="1", grund="Ohne zweite Stufe")
        self.assertIn("/konto/sicherheit", r.headers["location"])
        self.assertEqual(self.k.eins("SELECT gesperrt FROM konto WHERE id=?", self.id("spieler1"))[0], 0)

    async def test_code_gilt_einmal_und_notcode_auch(self):
        uhr = self.k.jetzt()  # Wechselt das 30-Sekunden-Fenster mittendrin, wäre der zweite Code neu und gültig.
        halt = mock.patch.object(self.k, "jetzt", lambda: uhr); halt.start(); self.addCleanup(halt.stop)
        await self.rein("support")
        b, z = Browser(self), self.zugang("support")
        await b.schick("/anmelden", mail=z["mail"], kennwort=z["kennwort"])
        m = await b.marke("/anmelden/code")
        self.assertEqual((await b.schick("/anmelden/code", _marke=m, code=self.code("support"))).status_code, 422)
        p = await self.rein("spieler1")
        r = await p.schick("/konto/zwei/einrichten", alt=self.zugang("spieler1")["kennwort"])
        g = re.search(r'class="code">([A-Z2-7 ]+)<', r.text)[1].replace(" ", "")
        import base64
        r = await p.schick("/konto/zwei/einschalten", code=konten.totp(base64.b32decode(g), self.k.jetzt()//30))
        c = re.findall(r"([0-9a-f]{5}-[0-9a-f]{5})<br>", r.text)
        self.assertEqual(len(c), 8)
        i = self.id("spieler1")
        self.assertTrue(self.k.zwei_pruefen(i, c[0]))
        with self.assertRaises(konten.Nein):
            self.k.zwei_pruefen(i, c[0])

    async def test_sperre_wirkt_ueberall_und_steht_im_protokoll(self):
        s, m, i = await self.rein("spieler2"), await self.rein("moderation"), self.id("spieler2")
        weg = f"/verwaltung/konten/{i}"
        self.assertFalse((await m.tu(weg+"/sperren", dauer="3", grund="kurz", zurueck=weg))[0])
        try:
            self.assertTrue((await m.tu(weg+"/sperren", dauer="3", grund="Beleidigung im Markt", zurueck=weg))[0])
            await s.hol("/konto", 303)
            z = self.zugang("spieler2"); r = await Browser(self).schick("/anmelden", mail=z["mail"], kennwort=z["kennwort"])
            self.assertEqual(r.status_code, 422); self.assertIn("Beleidigung im Markt", r.text)
            with self.assertRaises(website.Ablehnung):  # Auch am Spielserver vorbei an der Website
                await self.app.state.welt.frage("bieten", konto=i, kennung=secrets.token_urlsafe(18), auktion=1, betrag=999)
        finally:
            self.assertTrue((await m.tu(weg+"/entsperren", grund="Test ist vorbei", zurueck=weg))[0])
        await self.rein("spieler2")
        e = [(x["was"], x["ergebnis"].split()[0]) for x in self.k.alle("SELECT * FROM protokoll WHERE ziel=? ORDER BY id", i)]
        self.assertEqual(e, [("sperren", "abgelehnt:"), ("sperren", "begonnen"), ("sperren", "erledigt"), ("entsperren", "begonnen"), ("entsperren", "erledigt")])

    async def test_support_darf_nicht_mehr_als_support(self):
        b, i, held = await self.rein("support"), self.id("spieler1"), self.f["Amelie"]
        vorher = await self.summe()
        for p, f in ((f"/verwaltung/konten/{i}/sperren", dict(dauer="1")), (f"/verwaltung/konten/{i}/rolle", dict(rolle="moderation")),
                     (f"/verwaltung/figuren/{held}/korrektur", dict(sache="gold", anzahl=500)), (f"/verwaltung/figuren/{held}/entfernen", {}),
                     (f"/verwaltung/figuren/{held}/umbenennen", dict(name="Neuer")), ("/verwaltung/auktionen/1/beenden", {})):
            self.assertEqual(await b.tu(p, grund="Ich versuche es einmal", zurueck="/verwaltung", **f), (False, "Dafür fehlt dir das Recht."), p)
        self.assertEqual(await self.summe(), vorher)
        t = await b.hol(f"/verwaltung/konten/{i}")
        self.assertNotIn(self.zugang("spieler1")["mail"], t); self.assertIn("sp…@", t)

    async def test_korrektur_braucht_frischen_code_und_bleibt_sichtbar(self):
        b, held = await self.rein("leitung"), self.f["Bruna"]
        weg, vorher = f"/verwaltung/figuren/{held}", await self.summe()
        f = dict(richtung="hin", sache="gold", anzahl="25", grund="Ersatz für verlorene Münzen", zurueck=weg)
        self.assertFalse((await b.tu(weg+"/korrektur", **f))[0]); self.assertFalse((await b.tu(weg+"/korrektur", code="000000", **f))[0])
        self.assertEqual(await self.summe(), vorher)
        self.dt = 31
        k = secrets.token_urlsafe(18)
        for _ in range(3):  # Dreimal dasselbe Formular: eine Buchung.
            self.assertTrue((await b.tu(weg+"/korrektur", code=self.code("leitung"), kennung=k, **f))[0])
        nachher = await self.summe()
        self.assertEqual(sum(nachher.values())-sum(vorher.values()), 25)
        self.assertIn("Ersatz für verlorene Münzen", (await self.innen())["korrekturen"][0]["grund"])

    async def test_rollen(self):
        b, i, ich = await self.rein("leitung"), self.id("spieler1"), self.id("leitung")
        self.dt = 31
        self.assertFalse((await b.tu(f"/verwaltung/konten/{ich}/rolle", rolle="spieler", grund="Ich will nicht mehr", code=self.code("leitung"), zurueck="/verwaltung"))[0])
        s = await self.rein("spieler1")
        self.assertTrue((await b.tu(f"/verwaltung/konten/{i}/rolle", rolle="support", grund="Hilft ab heute mit", zurueck="/verwaltung"))[0])
        await s.hol("/konto", 303)  # neue Rolle, neue Anmeldung
        with self.assertRaises(konten.Nein):
            self.k.rolle_setzen(ich, "spieler", "x"*32)  # letzte Administration

    async def test_protokoll_ist_fest(self):
        i = self.k.protokollieren("x", "administration", "probe", "ziel", "Grund der Probe", "erledigt")
        for sql in ("UPDATE protokoll SET grund='anders'", "DELETE FROM protokoll"):
            with self.assertRaises(konten.sqlite3.IntegrityError):
                self.k.db.execute(sql)
        self.k.protokollieren("x", "administration", "probe", "ziel", "Grund der Probe", "erledigt")
        self.assertEqual(self.k.protokoll_heil(), 0)
        self.k.db.execute("DROP TRIGGER protokoll_fest"); self.k.db.execute("UPDATE protokoll SET grund='anders' WHERE id=?", (i,))
        self.assertEqual(self.k.protokoll_heil(), i)  # Wer die Datei selbst ändert, fällt auf.

    async def test_ticket_mit_interner_notiz_und_bild(self):
        import base64
        from test_leitung import jpeg
        s, h, weg = await self.rein("spieler1"), await self.rein("support"), "/konto/meldungen"
        alt = {t["id"] for t in await self.app.state.welt.frage("tickets", konto=self.id("spieler1"))}
        bild = base64.b64encode(jpeg()).decode()
        for f in (dict(inhalt="kurz"), dict(inhalt="Das hier ist lang genug für uns.", art="Quatsch"), dict(inhalt="Das hier ist lang genug für uns.", figur=self.f["Cassian"]),
                  dict(inhalt="Das hier ist lang genug für uns.", bild="AAAA")):
            self.assertEqual((await s.schick(weg, **{"art":"Sonstiges", **f})).status_code, 422, f)
        r = await s.schick(weg, art="Sonstiges", figur=self.f["Amelie"], bezug="Angebot 1", bild=bild, inhalt="<script>alert(1)</script> Das Angebot klemmt seit gestern.")
        self.assertEqual(r.status_code, 303)
        t, = [t for t in await self.app.state.welt.frage("tickets", konto=self.id("spieler1")) if t["id"] not in alt]
        i, w = t["id"], f"/verwaltung/meldungen/{t['id']}"
        self.assertEqual((t["name"], t["bild"], t["version"]), ("Amelie", True, "Website"))
        x = await h.hol(w)
        self.assertNotIn("<script>alert", x); self.assertIn("Amelie", x)
        for b, p in ((s, f"{weg}/{i}/bild"), (h, w+"/bild")):
            r = await b.c.get(p)
            self.assertEqual((r.headers["content-type"], r.headers["x-content-type-options"]), ("image/jpeg", "nosniff")); self.assertNotIn(b"GEHEIMER ORT", r.content)
        await h.tu(w, inhalt="Nur fuer uns gedacht", intern="1", stand="in Arbeit")
        self.assertIn("Brief", (await h.tu(w, inhalt="Wir sehen es uns an.", stand="erledigt"))[1])
        t = await s.hol(weg)
        self.assertIn("Wir sehen es uns an.", t); self.assertIn("neue Antwort", t); self.assertNotIn("Nur fuer uns gedacht", t)
        self.assertNotIn("neue Antwort", await s.hol(weg))
        await s.tu(weg, nr=i, inhalt="Es klemmt immer noch.")
        self.assertIn("neu, seit", await h.hol(w))
        fremd = await self.rein("spieler2")
        self.assertFalse((await fremd.tu(weg, nr=i, inhalt="Ich rede mit."))[0])
        self.assertEqual((await fremd.c.get(f"{weg}/{i}/bild")).headers["location"], "/fehler/nichts")
        self.assertEqual((await fremd.c.get(w+"/bild")).headers["location"], "/fehler/nichts")
        self.assertFalse((await fremd.tu(f"/konto/figur/{self.f['Amelie']}/befreien", grund="Hinter dem Felsen", zurueck="/konto"))[0])

    async def test_entwurf_bleibt_geheim(self):
        s, l = await self.rein("spieler1"), await self.rein("leitung")
        await l.tu("/verwaltung/neuigkeiten", titel="Noch geheim", inhalt="Text")
        self.assertNotIn("Noch geheim", await s.hol("/neuigkeiten"))

    async def test_stoerung_der_weltdatei_steht_unter_lage(self):
        l, frage = await self.rein("leitung"), self.app.state.welt.frage
        self.assertNotIn("nicht an seine Weltdatei", await l.hol("/verwaltung"))
        async def gestoert(aktion, **f):
            r = await frage(aktion, **f)
            return dict(r, speichern=dict(r["speichern"], stoerungen=2, stoerung=dict(seit=3.5, art="SQLITE_CANTOPEN", versuche=7, geduld=60.),
                                          gestoert=[dict(zeit=1_766_500_000, dauer=1.25, versuche=5, art="SQLITE_IOERR_DELETE")])) if aktion=="innen" else r
        self.app.state.welt.frage = gestoert
        t = await l.hol("/verwaltung")
        self.assertIn("seit 3,5 Sekunden nicht an seine Weltdatei (SQLITE_CANTOPEN, 7 Versuche)", t); self.assertIn("Nach 60 Sekunden hält er an", t)
        self.assertIn("SQLITE_IOERR_DELETE", t); self.assertIn("1,25 s", t)

    async def test_alte_ortsnamen_stehen_unter_lage(self):
        l, m, frage = await self.rein("leitung"), await self.rein("moderation"), self.app.state.welt.frage
        t = await l.hol("/verwaltung")
        self.assertNotIn("Unzulässige Ortsnamen", t); self.assertIn("<h2>Speichern</h2>", t)
        self.assertGreater((await self.innen())["speichern"]["anzahl"], 0)
        async def mit_altort(aktion, **f):
            r = await frage(aktion, **f)
            return dict(r, ortsnamen=[dict(id=3, name="<b>Alt</b>", leitung=self.f["Dorin"], grund="Dieser Name ist nicht erlaubt.")]) if aktion=="innen" else r
        self.app.state.welt.frage = mit_altort
        t = await l.hol("/verwaltung")
        self.assertIn("Unzulässige Ortsnamen", t); self.assertIn("&lt;b&gt;Alt", t); self.assertIn(f"/verwaltung/figuren/{self.f['Dorin']}", t)
        await m.hol("/verwaltung")

    async def test_orte_umbenennen(self):
        m, s, frage, gesehen = await self.rein("moderation"), await self.rein("support"), self.app.state.welt.frage, []
        self.assertIn("Noch hat niemand einen Ort gegründet.", await m.hol("/verwaltung/orte"))
        self.assertEqual((await s.c.get("/verwaltung/orte")).status_code, 303)
        self.assertNotIn("/verwaltung/orte", await s.hol("/verwaltung"))
        async def mit_ort(aktion, **f):
            if aktion=="adminOrte":
                return [dict(id=3, name="<b>Alt</b>", grad="Dorf", bewohner=2, leitung=self.f["Dorin"], leitname="Dorin", konto=None, mangel="Dieser Name ist nicht erlaubt.",
                             lager=False, abSpieler=3, einwohner=5, arbeit="Brunnen", gestoppt=["Markt"], neueLeitung="<i>Amelie</i>", neueLeitungTage=1,
                             mitglieder=[dict(id=self.f["Dorin"], name="Dorin", rang="leitung"), dict(id=self.f["Amelie"], name="<i>Amelie</i>", rang="bau")]),
                        dict(id=4, name="Kleinlager", grad="Lager", bewohner=0, leitung=self.f["Dorin"], leitname="Dorin", konto=None, mangel="",
                             lager=True, abSpieler=3, einwohner=0, arbeit="", gestoppt=[], neueLeitung="", neueLeitungTage=0,
                             mitglieder=[dict(id=self.f["Dorin"], name="Dorin", rang="leitung")])]
            if aktion=="namefrei": gesehen.append(f)
            return await frage(aktion, **f)
        self.app.state.welt.frage = mit_ort
        t = await m.hol("/verwaltung/orte")
        self.assertIn("&lt;b&gt;Alt", t); self.assertIn("/verwaltung/orte/3/umbenennen", t); self.assertIn("heute unzulässig", t)
        for x in ("Einwohner: 5", "Spieler: 1 von 3 für eine Siedlung", "Dorin war lange nicht da. Ohne Rückkehr übernimmt &lt;i&gt;Amelie&lt;/i&gt; die Leitung morgen", "Im Bau: Brunnen", "gestoppt: Markt", "&lt;i&gt;Amelie&lt;/i&gt;</a>, Bauleute"):
            self.assertIn(x, t)
        self.assertNotIn("<i>Amelie", t)
        r = await m.c.get("/verwaltung/name", params=dict(name="Amelie", ort="3"))  # Unter Orten ist der Name einer Figur frei.
        self.assertTrue(r.json()["frei"]); self.assertEqual((gesehen[-1]["art"], gesehen[-1]["ort"]), ("ort", 3))
        gut, text = await m.tu("/verwaltung/orte/3/umbenennen", name="Neuau", grund="Der alte Name ist unzulässig", zurueck="/verwaltung/orte")
        self.assertEqual((gut, text), (False, "Diesen Ort gibt es nicht."))

    async def test_gilde_umbenennen(self):
        from websockets.asyncio.client import connect
        m, s, z = await self.rein("moderation"), await self.rein("support"), "/verwaltung/orte"
        self.assertIn("Noch hat niemand eine Gilde gegründet.", await m.hol(z))
        async with connect(f"ws://127.0.0.1:{W.spiel}/welt") as ws:
            async def bis(typ):
                while True:
                    p = json.loads(await asyncio.wait_for(ws.recv(), 5))
                    if p["typ"]==typ: return p
            await ws.send(json.dumps(dict(typ="beitritt", version=1, ticket=D["tickets"]["Dorin"])))
            nr = (await bis("willkommen"))["stand"]
            await ws.send(json.dumps(dict(typ="gildeGruenden", nr=nr+1, name="Flutwacht")))
            await bis("ok")
            g = (await bis("gilde"))
            while not g["id"]: g = await bis("gilde")
            t = await m.hol(z); weg = f"/verwaltung/gilden/{g['id']}/umbenennen"
            self.assertIn("Flutwacht", t); self.assertIn(weg, t)
            self.assertFalse((await m.c.get("/verwaltung/name", params=dict(name="Flut-Wacht", gilde="1"))).json()["frei"])
            f = dict(grund="Der Name stört andere", zurueck=z)
            await s.schick(weg, name="Glockenwacht", **f); self.assertNotIn("Glockenwacht", await m.hol(z)); self.assertFalse((await m.tu(weg, name="Admin", **f))[0])
            self.assertTrue((await m.tu(weg, name="Glockenwacht", **f))[0])
            self.assertEqual((await bis("gilde"))["name"], "Glockenwacht"); self.assertIn("Glockenwacht", await m.hol(z))
            await ws.send(json.dumps(dict(typ="gildeAufloesen", nr=nr+2, name="Glockenwacht")))
            await bis("ok")

    async def test_name_frei_stumm_und_weltprotokoll(self):
        m, l, s, held = await self.rein("moderation"), await self.rein("leitung"), await self.rein("support"), self.f["Dorin"]
        frei = lambda b, n:b.c.get("/verwaltung/name", params={"name":n})
        self.assertFalse((await frei(m, "ameIie")).json()["frei"]); self.assertTrue((await frei(m, "Lina")).json()["frei"])
        self.assertEqual((await frei(s, "Lina")).status_code, 303)
        weg = f"/verwaltung/figuren/{held}"
        self.assertTrue((await m.tu(weg+"/stumm", dauer="1", grund="Beleidigende Briefe", zurueck=weg))[0])
        self.assertIn("Stumm bis", await m.hol(weg))
        z = await self.rein("spieler2")
        brief = lambda:z.tu(f"/konto/figur/{held}/senden", an="Amelie", betreff="Gruß", text="Bis morgen.", zurueck="/konto/post")
        gut, grund = await brief()
        self.assertFalse(gut); self.assertRegex(grund, "nichts verschicken")
        self.assertEqual((await z.schick(f"/konto/post/{held}/irgendwas", sendung=1)).headers["location"], "/fehler/nichts")
        self.assertTrue((await m.tu(weg+"/stummEnde", grund="Hat sich entschuldigt", zurueck=weg))[0])
        self.assertTrue((await brief())[0])
        t = await l.hol(f"/verwaltung/protokoll?von=welt&q={held}")
        self.assertIn("Beleidigende Briefe", t); self.assertIn("lückenlos", t)


class Handel(Grund):
    async def test_gleichzeitige_kaeufe_und_doppelklick(self):
        a, l = await self.angebot(10, 20), await self.rein("spieler1")
        offen = lambda p:{s["id"] for s in p["sendungen"] if s["art"]=="auktion" and s["waren"] and not s["abgeholt"]}
        post = lambda:self.app.state.welt.frage("postfach", konto=self.id("spieler1"), held=self.f["Amelie"])
        holz = lambda d:sum(w["menge"] for w in d["waren"] if w["ort"]=="lager" and w["ware"]=="holz")
        figur = lambda:self.app.state.welt.frage("figur", konto=self.id("spieler1"), held=self.f["Amelie"])
        alt, holz_alt = offen(await post()), holz(await figur())
        vorher, gold = await self.summe(), await self.gold("spieler1", "Amelie")
        m = await l.marke()
        k = secrets.token_urlsafe(18)
        antworten = await asyncio.gather(*(l.schick(f"/auktion/{a}/kaufen", _marke=m, preis=20, kennung=k if i<6 else secrets.token_urlsafe(18)) for i in range(16)))
        self.assertEqual([(r.status_code, r.text[-300:]) for r in antworten if r.status_code!=303], [])
        self.assertEqual(await self.gold("spieler1", "Amelie"), gold-20)
        self.assertEqual(await self.summe(), vorher)
        neu = offen(await post())-alt
        self.assertEqual(len(neu), 1)
        await asyncio.gather(*(l.schick(f"/konto/post/{self.f['Amelie']}/holen", _marke=m, sendung=min(neu), ziel="lager") for _ in range(8)))
        self.assertEqual(await self.summe(), vorher)
        self.assertEqual(holz(await figur()), holz_alt+1)

    async def zwischen(self, tun):
        """Leitung zwischen Website und Spielserver. `tun` bekommt Nummer und Antwort und liefert, was ankommt."""
        gezaehlt = []
        async def neu(r, s):
            gezaehlt.append(1)
            nr = len(gezaehlt)
            zr, zs = await asyncio.open_connection("127.0.0.1", W.port, limit=2**22)
            zs.write(await r.readline())
            s.write(await tun(nr, await zr.readline()))
            zs.close(); s.close()
        leitung = await asyncio.start_server(neu, "127.0.0.1", 0, limit=2**22)
        self.addCleanup(leitung.close)
        self.app.state.welt.port = leitung.sockets[0].getsockname()[1]
        return gezaehlt

    async def test_langsamer_spielserver(self):
        """O85: Braucht er länger, wird gewartet. Früher fragte jede Anfrage nach 6 s noch einmal und gab nach 12 s auf."""
        a, l = await self.angebot(10, 20), await self.rein("spieler1")
        vorher, gold, m = await self.summe(), await self.gold("spieler1", "Amelie"), await l.marke()
        async def spaet(nr, antwort):
            await asyncio.sleep(6.5)
            return antwort
        gezaehlt = await self.zwischen(spaet)
        r = await asyncio.gather(*(l.schick(f"/auktion/{a}/kaufen", _marke=m, preis=20) for _ in range(16)))
        self.assertEqual([x.status_code for x in r], [303]*16)
        self.assertEqual(len(gezaehlt), 16)
        self.app.state.welt.port = W.port
        self.assertEqual((await self.summe(), await self.gold("spieler1", "Amelie")), (vorher, gold-20))

    async def test_website_steht_selbst(self):
        """O85, die Ursache: Schreibt die Website lange an ihrer Kontendatei, liefen ihre eigenen Fristen ab, obwohl der Spielserver
        längst geantwortet hatte. Jede Wiederholung verlängerte die Schlange."""
        a, l = await self.angebot(10, 20), await self.rein("spieler1")
        vorher, gold, m = await self.summe(), await self.gold("spieler1", "Amelie"), await l.marke()
        async def gleich(nr, antwort): return antwort
        gezaehlt = await self.zwischen(gleich)
        echt = self.k.bremse
        def traege(*w):
            time.sleep(.4)
            return echt(*w)
        self.k.bremse = traege
        r = await asyncio.gather(*(l.schick(f"/auktion/{a}/kaufen", _marke=m, preis=20) for _ in range(16)))
        self.assertEqual(([x.status_code for x in r], len(gezaehlt)), ([303]*16, 16))
        self.app.state.welt.port = W.port
        self.assertEqual((await self.summe(), await self.gold("spieler1", "Amelie")), (vorher, gold-20))

    async def test_nur_zaehler_warten_nicht_auf_die_platte(self):
        stufe = lambda:self.k.eins("PRAGMA synchronous")[0]
        gesehen = []
        echt = self.k.block
        self.k.block = lambda:(gesehen.append(stufe()), echt())[1]
        self.k.bremse("probe", "x", 3, 60)
        self.k.link(self.id("spieler1"), "kennwort")
        self.assertEqual((gesehen, stufe()), ([1, 2], 2))   # 1 NORMAL, 2 FULL
        with self.assertRaises(ZeroDivisionError), self.k.leicht():
            1/0
        self.assertEqual(stufe(), 2)
        # Ein zweites Programm sieht den Zähler sofort, er überlebt also auch einen Absturz der Website.
        q = konten.sqlite3.connect(self.ordner/"konten.db")
        self.addCleanup(q.close)
        self.assertGreater(q.execute("SELECT count(*) FROM versuch").fetchone()[0], 0)

    async def test_geloeschtes_konto_ist_auch_aus_der_mitschrift_weg(self):
        i = self.id("spieler1")
        self.k.loeschen(i)
        self.assertEqual((self.ordner/"konten.db-wal").stat().st_size, 0)

    async def test_noch_einmal_abschicken_bucht_nur_einmal(self):
        """Gebucht, aber die Antwort ging verloren: Der Knopf der Fehlerseite trägt dieselbe Einmal-Kennung."""
        l = await self.rein("spieler1")
        vorher, gold, held = await self.summe(), await self.gold("spieler1", "Amelie"), self.f["Amelie"]
        async def weg(nr, antwort): return b""
        gezaehlt = await self.zwischen(weg)
        r = await l.schick(f"/konto/figur/{held}/senden", an="Cassian", betreff='Für "dich" & <mich>', text="Wie besprochen.", gold=30, zurueck="/konto/post", code="123456")
        self.assertEqual((r.status_code, len(gezaehlt)), (503, 2))
        f = re.search(r'<form method="post" action="([^"]+)">((?:<input type="hidden"[^>]*>)+)<button class="knopf">Noch einmal', r.text)
        self.assertTrue(f, r.text[-900:])
        felder = {k:html.unescape(v) for k, v in re.findall(r'name="([^"]+)" value="([^"]*)"', f[2])}
        self.assertNotIn("code", felder)
        self.assertEqual(felder["betreff"], 'Für "dich" & <mich>')
        self.app.state.welt.port = W.port
        nach = await self.gold("spieler1", "Amelie")
        self.assertLess(nach, gold-29)  # Schon beim ersten Mal gebucht.
        r = await l.c.post(f[1], data=felder, headers={"Origin":"http://127.0.0.1"})
        self.assertEqual(r.status_code, 303)
        self.assertIn("Verschickt.", await l.hol(r.headers["location"].split("#")[0]))
        self.assertEqual(await self.gold("spieler1", "Amelie"), nach)
        self.assertEqual({**await self.summe(), "gold":0}, {**vorher, "gold":0})

    async def test_ueberbieten_gibt_zurueck(self):
        l = await self.rein("spieler1")
        r = await l.schick(f"/konto/figur/{self.f['Bruna']}/verkaufen", ware="korn", menge=2, quelle="tasche", start=10, stunden=24)
        a, z = r.headers["location"], await self.rein("spieler2")
        self.assertFalse((await l.tu(a+"/bieten", betrag=10, zurueck=a))[0])  # nicht auf eigene Angebote
        vorher, gold = await self.summe(), await self.gold("spieler2", "Cassian")
        self.assertTrue((await z.tu(a+"/bieten", betrag=10, zurueck=a))[0])
        self.assertEqual(await self.gold("spieler2", "Cassian"), gold-10)
        self.assertFalse((await z.tu(a+"/bieten", betrag=10, zurueck=a))[0])
        self.assertEqual(await self.summe(), vorher)

    async def test_frist_und_gegenstandsstufe(self):
        """Die Seite sagt, was nach der Frist geschieht, und zeigt die Zahl des Servers."""
        l, frage = await self.rein("spieler1"), self.app.state.welt.frage
        stueck = dict(besitz.stueckbild(dict(id=7, vorlage="satz0_platz4", guete=3, stufe=5, ort="post", gesperrt=0, zustand=437)))
        self.assertEqual(stueck["gegenstandsstufe"], 50)
        for art, danach, satz in (("beute", "lager", "danach zieht alles in dein Lager"), ("paket", "zurueck", "sonst geht es zurück")):
            async def mit_post(aktion, **f):
                if aktion!="postfach": return await frage(aktion, **f)
                return dict(unterwegs=[], sendungen=[dict(id=900, art=art, von=0, vonName="Aschflut", an=f["held"], betreff="Deine Beute", text="", waren=[], stuecke=[stueck],
                    gold=0, bezug=0, nachnahme=0, zustellung=1_000_000, frist=2_000_000_000, danach=danach, gelesen=True, abgeholt=False)])
            self.app.state.welt.frage = mit_post
            t = await l.hol(f"/konto/post?figur={self.f['Amelie']}&brief=900")
            self.assertIn(satz, t); self.assertIn("Gegenstandsstufe 50, Zustand 43&nbsp;%", t)
            self.assertEqual("Annahme ablehnen" in t, art=="paket")
        self.app.state.welt.frage = frage
        t = await l.hol("/auktion?art=stueck")   # Vor dem Kauf in der Liste und beim Stück selbst zu sehen.
        self.assertIn("Zustand 100&nbsp;%", t)
        self.assertIn("Zustand 100&nbsp;%. Satz", await l.hol(re.search(r'href="(/auktion/\d+)"', t)[1]))
        t = await l.hol(f"/konto/figur/{self.f['Amelie']}")
        self.assertEqual(t.count('</dt><dd>'), 4); self.assertEqual(t.count(', Zustand <span class="zahl">100&nbsp;%</span>'), 4)
        async def alt(aktion, **f):              # Zerschlissenes und Beschädigtes steht mit Erklärung da.
            r = await frage(aktion, **f)
            if aktion=="figur": r = r|dict(stuecke=[stueck|dict(id=7+i, zustand=z, ort="tasche") for i, z in enumerate((0, 29, 30))], start=[a|dict(zustand=0) for a in r["start"]])
            return r
        self.app.state.welt.frage = alt
        try:
            t = await l.hol(f"/konto/figur/{self.f['Amelie']}?ding=stueck-7")
            self.assertEqual((t.count("0&nbsp;% (zerschlissen)"), t.count("29&nbsp;% (beschädigt)"), t.count("30&nbsp;%</small>")), (1, 1, 1))
            self.assertIn("Verloren geht es nicht.", t); self.assertIn("Verloren geht es nie.", t)
        finally: self.app.state.welt.frage = frage
        await l.hol("/auktion?sort=stufe"); await l.hol(f"/konto/figur/{self.f['Amelie']}?sort=stufe")

    async def test_sperren_schuetzt_und_lager(self):
        l, w = await self.rein("spieler1"), f"/konto/figur/{self.f['Bruna']}"
        self.assertTrue((await l.tu(w+"/merken", ware="stein", an="1", zurueck=w))[0])
        self.assertFalse((await l.tu(w+"/verkaufen", ware="stein", menge=1, quelle="tasche", start=5, stunden=12, zurueck=w))[0])
        self.assertTrue((await l.tu(w+"/raeumen", ware="stein", menge=2, nach="lager", zurueck=w))[0])
        self.assertTrue((await l.tu(w+"/merken", ware="stein", an="0", zurueck=w))[0])
        self.assertFalse((await l.tu(w+"/raeumen", ware="stein", menge=-3, nach="lager", zurueck=w))[0])
        self.assertFalse((await l.tu(w+"/raeumen", ware="stein", menge=999, nach="lager", zurueck=w))[0])

    async def test_alle_seiten_antworten(self):
        b = await self.rein("leitung")
        for p in ("/", "/welt", "/klassen", "/hilfe", "/status", "/download", "/impressum", "/datenschutz", "/neuigkeiten", "/auktion?text=ring&guete=2&sort=teuer", "/auktion?ab=30&hoechstens=x",
                  "/auktion/1", "/konto", "/konto/post", "/konto/daten", "/konto/meldungen", "/konto/sicherheit", f"/verwaltung/figuren/{self.f['Amelie']}", f"/verwaltung/konten/{self.id('spieler1')}"):
            await b.hol(p)
        await b.hol("/gibt/es/nicht", 404)

    def test_warenlisten_stimmen_mit_dem_spielserver(self):
        self.assertEqual(website.MELDEARTEN, tickets.ARTEN)
        self.assertLessEqual(set(besitz.VORLAGEN), website.GEGENSTAENDE)  # Jedes Einzelstück hat sein Bild aus dem Spiel.
        self.assertEqual((website.dingbild("holz", None), website.dingbild(None, dict(vorlage="satz0_platz4", guete=3))), (None, "satz0_platz4"))
        self.assertEqual(inhalte.WAREN, besitz.WARENNAME)
        self.assertEqual(set(inhalte.VORLAGEN), set(besitz.VORLAGEN))
        self.assertEqual((inhalte.FAECHER, inhalte.GUETE), (besitz.FAECHER, besitz.SELTENHEIT))


class ImSpiel(Grund):
    async def test_sperre_trennt_laufende_figur(self):
        """Figur ist wirklich im Spiel: Die Website darf räumen, eine Sperre beendet die Spielsitzung und hält sie draußen."""
        from websockets.asyncio.client import connect
        from websockets.exceptions import ConnectionClosed
        weg, held = f"ws://127.0.0.1:{W.spiel}/welt", self.f["Bruna"]
        an = json.dumps(dict(typ="beitritt", version=1, name="Bruna", rolle="krieger", form="w", ticket=D["tickets"]["Bruna"]))
        l, m, ziel = await self.rein("spieler1"), await self.rein("moderation"), f"/verwaltung/figuren/{held}"
        async with connect(weg) as ws:
            await ws.send(an)
            self.assertEqual(json.loads(await asyncio.wait_for(ws.recv(), 5))["typ"], "willkommen")
            self.assertIn('class="leise">im Spiel<', await l.hol(f"/konto/figur/{held}"))
            vorher = await self.summe()
            await l.schick(f"/konto/figur/{held}/raeumen", ware="holz", menge=1, nach="lager")
            self.assertEqual(await self.summe(), vorher)
            self.assertTrue((await m.tu(ziel+"/figurSperren", dauer="1", grund="Test der Trennung", zurueck=ziel))[0])
            with self.assertRaises(ConnectionClosed):
                while True:
                    await asyncio.wait_for(ws.recv(), 5)
        async with connect(weg) as ws:
            await ws.send(an)
            r = json.loads(await asyncio.wait_for(ws.recv(), 5))
            self.assertEqual(r["typ"], "fehler"); self.assertIn("gesperrt", r["text"])
        self.assertTrue((await m.tu(ziel+"/figurEntsperren", grund="Test ist vorbei", zurueck=ziel))[0])
        async with connect(weg) as ws:
            await ws.send(an)
            self.assertEqual(json.loads(await asyncio.wait_for(ws.recv(), 5))["typ"], "willkommen")

    async def test_dienst_im_spiel_nur_mit_frischem_code(self):
        """Die Website stellt den Dienst aus, der Client bekommt ihn nur vom Server und verliert ihn mit der Rolle."""
        from websockets.asyncio.client import connect
        m, l, d = await self.rein("moderation"), await self.rein("leitung"), "/verwaltung/dienst"
        async with connect(f"ws://127.0.0.1:{W.spiel}/welt") as ws:
            nr = 0
            async def bis(typ):
                while True:
                    p = json.loads(await asyncio.wait_for(ws.recv(), 5))
                    if p["typ"]==typ: return p
            async def tu(typ, antwort="ok", **f):
                nonlocal nr
                nr += 1
                await ws.send(json.dumps(dict(typ=typ, nr=nr, **f)))
                return await bis(antwort)
            await ws.send(json.dumps(dict(typ="beitritt", version=1, ticket=D["tickets"]["Marlen"])))
            nr = (await bis("willkommen"))["stand"]
            self.assertIn("Recht", (await tu("leitTickets", "fehler"))["text"])
            f = dict(held=self.f["Marlen"], grund="Abendschicht im Spiel", zurueck=d)
            self.dt = 700
            self.assertFalse((await m.tu(d+"/antreten", **f))[0]); self.assertFalse((await m.tu(d+"/antreten", code="000000", **f))[0])
            self.assertTrue((await m.tu(d+"/antreten", code=self.code("moderation"), **f))[0])
            p = await bis("dienst")
            self.assertEqual(p["rolle"], "moderation"); self.assertNotIn("korrektur", p["rechte"])
            self.assertIn("Marlen", await m.hol(d))
            self.assertEqual((await tu("leitSuche", "leitSuche", text="Cassian"))["figuren"][0]["name"], "Cassian")
            self.assertTrue((await l.tu(d+"/durchsage", grund="Gleich startet der Server neu.", zurueck=d))[0])
            self.assertEqual((await bis("durchsage"))["text"], "Gleich startet der Server neu.")
            i = self.id("moderation"); weg = f"/verwaltung/konten/{i}"
            self.assertTrue((await l.tu(weg+"/sitzungen", grund="Schicht ist zu Ende", zurueck=weg))[0])
            self.assertEqual((await bis("dienst"))["rolle"], "")
            self.assertIn("Recht", (await tu("leitTickets", "fehler"))["text"])

    async def test_chat_melden_lesen_einstellen(self):
        from websockets.asyncio.client import connect
        m, l, s = await self.rein("moderation"), await self.rein("leitung"), await self.rein("support")
        async def bis(ws, typ):
            while True:
                p = json.loads(await asyncio.wait_for(ws.recv(), 5))
                if p["typ"]==typ: return p
        weg = f"ws://127.0.0.1:{W.spiel}/welt"
        async with connect(weg) as x, connect(weg) as y:
            nr = {}
            for ws, n in ((x, "Amelie"), (y, "Cassian")):
                await ws.send(json.dumps(dict(typ="beitritt", version=1, ticket=D["tickets"][n])))
                nr[n] = (await bis(ws, "willkommen"))["stand"]
                self.assertEqual((await bis(ws, "chatlage"))["tage"], 7)
            await x.send(json.dumps(dict(typ="chat", nr=nr["Amelie"]+1, kanal="umgebung", text="<b>Du Wichser</b>")))
            p = await bis(y, "chat")
            self.assertEqual(p["text"], "<b>Du *******</b>")
            await y.send(json.dumps(dict(typ="chatMelden", nr=nr["Cassian"]+1, nachricht=p["id"], grund="Beleidigung")))
            t = (await bis(y, "ticketNeu"))["id"]
            await s.hol("/verwaltung"); r = await s.hol(f"/verwaltung/meldungen/{t}")
            self.assertIn("&lt;b&gt;Du Wichser&lt;/b&gt;", r); self.assertIn("gemeldet", r)
            figur = f"/verwaltung/figuren/{self.f['Amelie']}"
            self.assertIn(figur+"/chat", await m.hol(figur)); self.assertNotIn(figur+"/chat", await s.hol(figur))
            r = await m.schick(figur+"/chat", grund="Beschwerde im Ticket")
            self.assertEqual(r.status_code, 200); self.assertIn("&lt;b&gt;Du Wichser", r.text); self.assertNotIn("Beschwerde", str(r.url))
            self.assertEqual((await m.schick(figur+"/chat", grund="kurz")).status_code, 303)
            self.assertEqual((await s.schick(figur+"/chat", grund="Beschwerde im Ticket")).status_code, 303)
            self.assertIn("Beschwerde im Ticket", await l.hol("/verwaltung/protokoll?von=welt&q=chat"))
            z = "/verwaltung/chat"
            self.assertNotIn(z+"/tage", await m.hol(z)); self.assertIn(z+"/tage", await l.hol(z))
            self.assertFalse((await m.tu(z+"/tage", wert=30, grund="Mehr Zeit für Fälle", zurueck=z))[0])
            self.assertFalse((await l.tu(z+"/tage", wert=0, grund="Mehr Zeit für Fälle", zurueck=z))[0])
            self.assertTrue((await l.tu(z+"/tage", wert=30, grund="Mehr Zeit für Fälle", zurueck=z))[0])
            self.assertEqual((await bis(x, "chatlage"))["tage"], 30); self.assertIn("30 Tage", await l.hol(z))
            self.assertTrue((await l.tu(z+"/tage", wert=7, grund="Zurück zum Anfang", zurueck=z))[0])

    def test_chattexte_passen_zum_spielserver(self):
        import chat
        self.assertEqual((set(inhalte.KANAL), set(inhalte.CHATREGEL)), (set(chat.KANAELE), set(chat.REGELN)))

    def test_erstes_adminkonto(self):
        import contextlib, io, runpy
        o = Path(tempfile.mkdtemp(dir=T)); pw = secrets.token_urlsafe(14)
        def lauf():
            with mock.patch("sys.argv", ["admin_anlegen.py", "--daten", str(o)]), mock.patch("builtins.input", return_value="chef@aschflut.test"), \
                    mock.patch("getpass.getpass", return_value=pw), contextlib.redirect_stdout(io.StringIO()) as aus:
                runpy.run_path(str(HIER/"admin_anlegen.py"))
            return aus.getvalue()
        self.assertNotIn(pw, lauf())
        k = konten.Konten(o)
        self.addCleanup(k.db.close)
        self.assertEqual(k.eins("SELECT rolle FROM recht")[0], "administration")
        with self.assertRaises(SystemExit):
            lauf()


class Absturz(Grund):
    async def test_start_wartet_auf_den_spielserver(self):
        welt, b = self.app.state.welt, Browser(self)
        await asyncio.to_thread(W.absturz)
        try:
            self.assertFalse(await start.warte(welt, W.p, 30))  # Beendeter Vorgang: kein sinnloses Warten.
            self.assertIn("data-warte", await b.hol("/"))
        finally:
            await asyncio.to_thread(W.an)
        self.assertTrue(await start.warte(welt, W.p, 30))
        self.assertNotIn("data-warte", await b.hol("/"))

    async def test_absturz_beim_kauf(self):
        """Der Spielserver stirbt mitten im Kauf. Dasselbe Formular noch einmal: genau ein Kauf, die Bilanz stimmt."""
        z = await self.rein("spieler2"); l = await self.rein("spieler1")
        for warte in (0, .002, .01):
            a = await self.angebot(5, 7, b=z)
            vorher, gold = await self.summe(), await self.gold("spieler1", "Amelie")
            k, m = secrets.token_urlsafe(18), await l.marke()
            t = asyncio.create_task(l.schick(f"/auktion/{a}/kaufen", _marke=m, preis=7, kennung=k))
            await asyncio.sleep(warte)
            await asyncio.to_thread(W.absturz)
            r = await t
            self.assertIn(r.status_code, (303, 503))
            self.assertIn("antwortet nicht", (await l.c.get("/konto")).text)
            await asyncio.to_thread(W.an)
            self.assertTrue((await l.tu(f"/auktion/{a}/kaufen", preis=7, kennung=k, zurueck=f"/auktion/{a}"))[0])
            self.assertEqual(await self.gold("spieler1", "Amelie"), gold-7)
            self.assertEqual(await self.summe(), vorher)


if __name__=="__main__":
    unittest.main()
