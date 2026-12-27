"""Website von Aschflut. Bindet nur an 127.0.0.1; siehe Doku/Wo-ist-was/website.md."""
from __future__ import annotations
import asyncio
import base64
import contextlib
import hmac
import io
import json
import re
import secrets
import time
from pathlib import Path
from urllib.parse import urlencode
from jinja2 import Environment, FileSystemLoader, StrictUndefined
from starlette.applications import Starlette
from starlette.concurrency import run_in_threadpool
from starlette.middleware.trustedhost import TrustedHostMiddleware
from starlette.responses import HTMLResponse, RedirectResponse, Response
from starlette.routing import Mount, Route
from starlette.staticfiles import StaticFiles
import bilder
import inhalte
from konten import FRISCH, ROLLEN, ROLLENNAME, Konten, Nein
from weltdienst import Ablehnung, Fern, Weltdienst

HIER = Path(__file__).resolve().parent
CSP = ("default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self'; "
       "form-action 'self'; base-uri 'none'; frame-ancestors 'none'")
KOPF = {"Content-Security-Policy":CSP, "X-Content-Type-Options":"nosniff", "Referrer-Policy":"same-origin", "X-Frame-Options":"DENY",
        "Permissions-Policy":"camera=(), microphone=(), geolocation=()", "Cross-Origin-Opener-Policy":"same-origin"}
ADRESSE = "127.0.0.1"
MONATE = ("Jänner", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember")


# Darstellung
def muenzen(n):
    return f"{n:,}".replace(",", ".")


def datum(t):
    z = time.localtime(t)
    return f"{z.tm_mday}. {MONATE[z.tm_mon-1]} {z.tm_year}"


def zeitpunkt(t):
    return datum(t)+time.strftime(", %H:%M", time.localtime(t))


def komma(n):
    return f"{n:g}".replace(".", ",")


def spanne(t):
    s = int(t-time.time())
    if s<=0:
        return "endet gerade"
    if s<60:
        return "unter 1 Minute"
    if s<3600:
        return f"{s//60} Min."
    if s<172800:
        return f"{s//3600} Std. {s%3600//60} Min."
    return f"{s//86400} Tage"


def klartext(x):
    """Werte aus Belegen lesbar statt als Python-Schreibweise, leere fallen weg."""
    if isinstance(x, dict):
        return ", ".join(f"{k} {klartext(v)}" for k, v in x.items() if v not in (None, "", 0, [], {})) or "leer"
    if isinstance(x, (list, tuple)):
        return ", ".join(klartext(v) for v in x)
    return "ja" if x is True else "nein" if x is False else str(x)


umgebung = Environment(loader=FileSystemLoader(HIER/"vorlagen"), autoescape=True, undefined=StrictUndefined, trim_blocks=True, lstrip_blocks=True)
umgebung.filters |= dict(klartext=klartext, komma=komma, muenzen=muenzen, datum=datum, zeitpunkt=zeitpunkt, spanne=spanne)
GEGENSTAENDE = {f.stem for f in (HIER/"statisch"/"gegenstand").glob("*.webp")}


def dingbild(ware, stueck):
    """Dieselbe Reihenfolge wie Fundbild im Spiel (Menues/Inventar.cs): Bild je Rang, Bild je Stück, sonst Strichsymbol."""
    k = (f"ware_{ware}",) if ware else (f"{stueck['vorlage']}_rang{stueck['guete']}", stueck["vorlage"])
    return next((x for x in k if x in GEGENSTAENDE), None)


umgebung.globals |= dict(dingbild=dingbild, einmal=lambda:secrets.token_urlsafe(18), ROLLENNAME=ROLLENNAME, inhalte=inhalte, bilder=bilder, url=urlencode)


def stempel():
    """Versionskennung für CSS, JS und Bilder, damit der Browser nach einer Änderung neu lädt."""
    return str(int(max(p.stat().st_mtime for p in (HIER/"statisch").rglob("*.*"))))


class Umleitung(Exception):
    def __init__(self, ziel): self.ziel = ziel


class Seite:
    """Eine Anfrage mit Sitzung, Rechten und Formularprüfung."""
    def __init__(self, req):
        self.req = req
        self.k: Konten = req.app.state.konten
        self.w: Weltdienst = req.app.state.welt
        self.s = self.k.sitzung(req.cookies.get("af_sitzung"))
        self.vorab = req.cookies.get("af_vorab") or ""
        self.neu_vorab = None
        if not re.fullmatch(r"[\w-]{20,60}", self.vorab):
            self.vorab = self.neu_vorab = secrets.token_urlsafe(24)
        self.felder = {}

    @property
    def basis(self):
        return f"{self.req.url.scheme}://{self.req.url.netloc}"

    @property
    def konto(self): return self.s and self.s["konto"]
    @property
    def rolle(self): return self.s["rolle"] if self.s else "spieler"
    @property
    def csrf(self): return self.s["csrf"] if self.s else self.k.zeichen("vorab", self.vorab)
    @property
    def herkunft(self): return self.req.client.host if self.req.client else "?"

    @property
    def testbetrieb(self):
        """Ausdrücklich eingeschaltet und wirklich nur dieser Rechner: beide Enden 127.0.0.1, nichts weitergeleitet."""
        q, z, k = self.req.client, self.req.scope.get("server"), self.req.headers
        return bool(self.req.app.state.testbetrieb and q and z and q.host==z[0]==ADRESSE
                    and not any(x in k for x in ("forwarded", "x-forwarded-for", "x-forwarded-host", "x-real-ip", "via")))

    def geraet(self):
        a = self.req.headers.get("user-agent", "")
        b = next((n for m, n in (("Edg/", "Edge"), ("OPR/", "Opera"), ("Firefox/", "Firefox"), ("Chrome/", "Chrome"), ("Safari/", "Safari")) if m in a), "Browser")
        o = next((n for m, n in (("Windows", "Windows"), ("Android", "Android"), ("iPhone", "iPhone"), ("iPad", "iPad"), ("Mac OS", "Mac"), ("Linux", "Linux")) if m in a), "")
        return f"{b} auf {o}" if o else b

    async def formular(self, hoechstens=65536):
        """Herkunft und Formularmarke prüfen, dann die Felder als Text liefern."""
        o = self.req.headers.get("origin")
        if o is not None and o!=self.basis or self.req.headers.get("sec-fetch-site", "same-origin") not in ("same-origin", "none"):
            raise Umleitung("/fehler/formular")
        if int(self.req.headers.get("content-length") or 0)>hoechstens:
            raise Umleitung("/fehler/formular")
        f = await self.req.form(max_files=0, max_fields=40)
        self.felder = {k:v for k, v in f.items() if type(v) is str and len(v)<=(hoechstens if k=="bild" else 20000)}
        if not hmac.compare_digest(self.felder.get("marke", "").encode(), self.csrf.encode()):
            raise Umleitung("/fehler/formular")
        return self.felder

    def angemeldet(self, voll=True):
        if not self.s:
            raise Umleitung("/anmelden?"+urlencode({"weiter":self.req.url.path}))
        if voll and self.k.zwei_aktiv(self.konto) and not self.s["zwei"]:
            raise Umleitung("/anmelden/code")
        return self.konto

    def verwaltung(self, was="konten"):
        self.angemeldet()
        if self.rolle=="spieler":
            raise Umleitung("/fehler/nichts")  # Spieler erfahren nicht, dass es die Seite gibt.
        if not self.k.zwei_aktiv(self.konto):
            raise Umleitung("/konto/sicherheit?pflicht=1")
        if not self.k.darf(self.rolle, was):
            raise Umleitung("/fehler/recht")
        return self.konto

    def frisch(self):
        """Folgenreiche Eingriffe verlangen einen Code aus den letzten zehn Minuten."""
        if self.k.jetzt()-self.s["frisch"]<=FRISCH:
            return
        self.k.zwei_pruefen(self.konto, self.felder.get("code"))
        self.k.tu("UPDATE sitzung SET frisch=? WHERE marke=?", self.k.jetzt(), self.s["marke"])

    def zeig(self, vorlage, status=200, **werte):
        h = self.k.hinweis_holen(self.s)
        t = umgebung.get_template(vorlage).render(
            s=self, konto=self.konto, rolle=self.rolle, marke=self.csrf, hinweis=h, pfad=self.req.url.path, stempel=self.req.app.state.stempel,
            ist_frisch=bool(self.s and self.k.jetzt()-self.s["frisch"]<=FRISCH),
            darf=lambda was:self.rolle!="spieler" and self.k.darf(self.rolle, was), **werte)
        return self.kekse(HTMLResponse(t, status, headers={"Cache-Control":"no-store"}))

    def geh(self, ziel, art=None, text=None):
        if text and self.s:
            self.k.hinweis(self.s["marke"], art, text)
        return self.kekse(RedirectResponse(ziel, 303))

    def keks(self, r, name, wert, dauer=None):
        r.set_cookie(name, wert, max_age=dauer, httponly=True, samesite="lax", secure=self.req.url.scheme=="https", path="/")

    def kekse(self, r):
        if self.neu_vorab:
            self.keks(r, "af_vorab", self.neu_vorab)
        return r

    async def welt(self, aktion, **f):
        return await self.w.frage(aktion, konto=self.konto, rolle=self.rolle if self.rolle!="spieler" else None, **f)

    async def dienst_aus(self, konto, streng=False):
        """Beendet die Verwaltungsrechte im laufenden Spiel. Streng: Ohne Antwort des Spielservers geht es nicht weiter."""
        try:
            await self.w.frage("dienstAus", konto=konto, kennung=secrets.token_urlsafe(18))
        except Fern:
            if streng:
                raise

    async def buche(self, aktion, **f):
        self.k.bremse("buchen", self.konto, 60, 60)
        return await self.w.frage(aktion, konto=self.konto, rolle=self.rolle if self.rolle!="spieler" else None,
                                  kennung=self.felder.get("kennung", ""), **f)


def seite(f):
    async def lauf(req):
        p = Seite(req)
        try:
            return await f(p)
        except Umleitung as u:
            return p.kekse(RedirectResponse(u.ziel, 303))
        except Fern:
            # Dieselbe Einmal-Kennung geht mit. Beim Zurückgehen lädt der Browser das Formular neu und bekäme eine andere.
            nochmal = {k:v for k, v in p.felder.items() if k not in ("marke", "kennwort") and (k!="code" or p.req.url.path=="/konto/verbinden")} if p.felder.get("kennung") else None
            return p.zeig("fehler.html", 503, titel="Der Spielserver antwortet nicht", nochmal=nochmal,
                          text="Deine Anfrage ist abgeschickt, aber es kam keine Antwort. Schick sie mit dem Knopf hier noch einmal ab: Sie wird nur ein einziges Mal gebucht, auch wenn sie vorhin schon angekommen ist."
                               if nochmal else "Figuren, Auktionshaus und Post brauchen ihn. Versuch es in ein paar Minuten noch einmal.",
                          weg=("/status", "Zum Serverstatus"))
    return lauf


def ganzzahl(s, feld="", leer=None):
    s = (s or "").strip().replace(".", "").replace(" ", "")
    if not s:
        return leer
    if not re.fullmatch(r"\d{1,9}", s):
        raise Nein("Bitte eine ganze Zahl eingeben.", feld)
    return int(s)


def innen(weiter, sonst="/konto"):
    return weiter if re.fullmatch(r"/(?!/)[\w/\-]*", weiter or "") else sonst


# Öffentliche Seiten
async def lage(p):
    try:
        return await p.w.frage("lage")
    except (Fern, Ablehnung):
        return None


@seite
async def start(p):
    l = await lage(p)
    try:
        a = (await p.w.frage("suche", sort="neu"))["angebote"][:4] if l else None
    except (Fern, Ablehnung):
        a = None
    n = p.k.alle("SELECT * FROM neuigkeit WHERE offen=1 ORDER BY zeit DESC LIMIT 3")
    return p.zeig("start.html", lage=l, angebote=a, neues=n)


def fest(vorlage, **werte):
    @seite
    async def f(p): return p.zeig(vorlage, **werte)
    return f


@seite
async def neuigkeiten(p):
    return p.zeig("neuigkeiten.html", neues=p.k.alle("SELECT * FROM neuigkeit WHERE offen=1 ORDER BY zeit DESC LIMIT 50"))


@seite
async def neuigkeit(p):
    n = p.k.eins("SELECT * FROM neuigkeit WHERE id=? AND offen=1", p.req.path_params["nr"])
    if not n:
        raise Umleitung("/fehler/nichts")
    return p.zeig("neuigkeit.html", n=n)


@seite
async def status(p):
    return p.zeig("status.html", lage=await lage(p))


FEHLER = {
    "formular":(400, "Das Formular war zu alt", "Es wurde nichts verschickt und nichts geändert. Geh zurück, lade die Seite neu und versuch es noch einmal.", ("/", "Zur Startseite")),
    "recht":(403, "Dafür fehlt dir das Recht", "Diese Aufgabe gehört zu einer anderen Rolle. Wende dich an jemanden mit Administration.", ("/verwaltung", "Zur Verwaltung")),
    "nichts":(404, "Hier ist nur schwarzes Wasser", "Diese Seite gibt es nicht oder nicht mehr.", ("/", "Zur Startseite")),
}


@seite
async def fehler(p):
    st, t, x, w = FEHLER.get(p.req.path_params["art"], FEHLER["nichts"])
    return p.zeig("fehler.html", st, titel=t, text=x, weg=w)


# Konto: Zugang
@seite
async def registrieren(p):
    f, nein = {}, None
    if p.req.method=="POST":
        f = await p.formular()
        try:
            p.k.bremse("neu", p.herkunft, 10, 3600)
            weg = await run_in_threadpool(p.k.registrieren, f.get("mail"), f.get("kennwort"), p.basis)
            if p.testbetrieb:
                if weg=="/anmelden":
                    return p.zeig("nachricht.html", titel="Dieses Konto gibt es schon", text="Zu dieser Adresse gehört schon ein bestätigtes Konto. Melde dich einfach an.", lokal=False, weg=(weg, "Anmelden"))
                return p.zeig("nachricht.html", titel="Bestätige deine Adresse", text="Es kommt keine E-Mail. Die Website läuft im Testbetrieb auf diesem Rechner und verschickt nichts. Der Link aus der Nachricht steht deshalb gleich hier. Er gilt 24 Stunden.", lokal=False, weg=(weg, "Adresse bestätigen"))
            return p.zeig("nachricht.html", titel="Sieh in dein Postfach", text="Wir haben eine Nachricht an deine Adresse geschrieben. Darin steht, wie es weitergeht. Der Link gilt 24 Stunden.", lokal=True, weg=None)
        except Nein as e:
            nein = e
    return p.zeig("registrieren.html", 422 if nein else 200, f=f, nein=nein)


def linkseite(zweck, vorlage):
    @seite
    async def lauf(p):
        m, nein = p.req.path_params["m"], None
        if p.req.method=="POST":
            f = await p.formular()
            try:
                if zweck=="bestaetigen":
                    p.k.bestaetigen(m)
                    return p.zeig("nachricht.html", titel="Deine Adresse ist bestätigt", text="Das Konto ist bereit. Melde dich an und verbinde deine erste Figur.", lokal=False, weg=("/anmelden", "Anmelden"))
                await run_in_threadpool(p.k.neues_kennwort, m, f.get("kennwort"))
                return p.zeig("nachricht.html", titel="Das neue Kennwort gilt", text="Alle Geräte sind abgemeldet. Melde dich mit dem neuen Kennwort an.", lokal=False, weg=("/anmelden", "Anmelden"))
            except Nein as e:
                nein = e
        # Nur ansehen löst nichts aus. Vorschauprogramme verbrauchen den Link nicht.
        return p.zeig(vorlage, 422 if nein else 200, gueltig=bool(p.k.link_da(m, zweck)), nein=nein)
    return lauf


@seite
async def anmelden(p):
    f, nein = {}, None
    weiter = innen(p.req.query_params.get("weiter"))
    if p.req.method=="POST":
        f = await p.formular()
        weiter = innen(f.get("weiter"))
        try:
            k = await run_in_threadpool(p.k.anmelden, f.get("mail"), f.get("kennwort"), p.herkunft)
            if p.s:
                p.k.tu("DELETE FROM sitzung WHERE marke=?", p.s["marke"])
            m = p.k.sitzung_neu(k["id"], p.geraet())
            r = p.geh("/anmelden/code?"+urlencode({"weiter":weiter}) if p.k.zwei_aktiv(k["id"]) else weiter)
            p.keks(r, "af_sitzung", m, 14*86400)
            return r
        except Nein as e:
            nein = e
    elif p.s:
        raise Umleitung("/konto")
    return p.zeig("anmelden.html", 422 if nein else 200, f=f, nein=nein, weiter=weiter)


@seite
async def code(p):
    p.angemeldet(voll=False)
    nein, weiter = None, innen(p.req.query_params.get("weiter"))
    if p.s["zwei"] or not p.k.zwei_aktiv(p.konto):
        raise Umleitung(weiter)
    if p.req.method=="POST":
        f = await p.formular()
        weiter = innen(f.get("weiter"))
        try:
            p.k.zwei_pruefen(p.konto, f.get("code"))
            # Neue Kennung nach dem Rechtewechsel, die halbe Sitzung verfällt.
            m = p.k.sitzung_neu(p.konto, p.geraet(), 1)
            p.k.tu("DELETE FROM sitzung WHERE marke=?", p.s["marke"])
            r = p.kekse(RedirectResponse(weiter, 303))
            p.keks(r, "af_sitzung", m, 14*86400)
            return r
        except Nein as e:
            nein = e
    return p.zeig("code.html", 422 if nein else 200, nein=nein, weiter=weiter)


@seite
async def abmelden(p):
    await p.formular()
    if p.s:
        p.k.tu("DELETE FROM sitzung WHERE marke=?", p.s["marke"])
    r = RedirectResponse("/", 303)
    r.delete_cookie("af_sitzung", path="/")
    return r


@seite
async def vergessen(p):
    nein = None
    if p.req.method=="POST":
        f = await p.formular()
        try:
            p.k.bremse("vergessenort", p.herkunft, 10, 3600)
            p.k.vergessen(f.get("mail"), p.basis)
            if p.testbetrieb:
                return p.zeig("nachricht.html", titel="Es kommt keine E-Mail", text=f"Die Website läuft im Testbetrieb auf diesem Rechner und verschickt nichts. Gibt es zu dieser Adresse ein Konto, steht der Link für ein neues Kennwort in der neuesten Datei in {p.k.ordner/'briefe'}. Er gilt 30 Minuten.", lokal=False, weg=None)
            return p.zeig("nachricht.html", titel="Sieh in dein Postfach", text="Gibt es zu dieser Adresse ein Konto, liegt dort jetzt ein Link für ein neues Kennwort. Er gilt 30 Minuten.", lokal=True, weg=None)
        except Nein as e:
            nein = e
    return p.zeig("vergessen.html", 422 if nein else 200, nein=nein)


# Konto: Inneres
def handlung(f):
    """POST-Aktion: ausführen, Hinweis merken, zurück zur Seite. Neu laden wiederholt nichts."""
    @seite
    async def lauf(p):
        p.angemeldet()
        await p.formular()
        zurueck = innen(p.felder.get("zurueck"))
        if p.felder.get("suche"):
            zurueck += "?"+p.felder["suche"][:300] if re.fullmatch(r"[\w=&%+.\-]*", p.felder["suche"]) else ""
        try:
            r = await f(p)
            ziel, text = r if type(r) is tuple else (zurueck, r)
            return p.geh(ziel, "gut", text)
        except (Nein, Ablehnung) as e:
            return p.geh(zurueck, "schlecht", str(e))
    return lauf


@seite
async def konto(p):
    p.angemeldet()
    return p.zeig("konto.html", figuren=await p.welt("uebersicht"))


@handlung
async def verbinden(p):
    p.k.bremse("verbinden", p.konto, 8, 900)
    r = await p.buche("verbinden", code=p.felder.get("code", ""))
    return "/konto", f"{r['name']} gehört jetzt zu deinem Konto."


@handlung
async def haupt(p):
    await p.buche("haupt", held=ganzzahl(p.felder.get("held"), leer=0))
    return "Die Hauptfigur ist gewechselt. Sie bezahlt ab jetzt im Auktionshaus und bekommt die Ware."


@seite
async def figur(p):
    p.angemeldet()
    q = p.req.query_params
    try:
        f = await p.welt("figur", held=p.req.path_params["nr"])
    except Ablehnung:
        raise Umleitung("/fehler/nichts") from None
    alle = await p.welt("uebersicht")
    t, ort, sort = q.get("q", "").strip().casefold()[:40], q.get("ort", ""), q.get("sort", "name")
    dinge = [dict(w, art="ware", schluessel=f"ware-{w['ware']}-{w['ort']}", guete=-1, stufe=0) for w in f["waren"]]
    dinge += [dict(s, art="stueck", schluessel=f"stueck-{s['id']}", menge=1, ware=None) for s in f["stuecke"]]
    dinge = [d for d in dinge if (not t or t in d["name"].casefold()) and ort in ("", d["ort"])]
    ordnung = {"name":lambda d:(d["name"], d["ort"]), "menge":lambda d:(-d["menge"], d["name"]), "guete":lambda d:(-d["guete"], -d["stufe"], d["name"]), "stufe":lambda d:(-d.get("gegenstandsstufe", 0), d["name"])}
    dinge.sort(key=ordnung.get(sort, ordnung["name"]))
    offen = next((d for d in dinge if d["schluessel"]==q.get("ding")), None)
    return p.zeig("figur.html", f=f, dinge=dinge, offen=offen, andere=[x for x in alle if x["id"]!=f["id"]], q=q.get("q", "")[:40], ort=ort, sort=sort)


def ding(p):
    """Welche Sache ist gemeint? Eine Ware mit Menge oder genau ein Stück."""
    if p.felder.get("stueck"):
        return dict(stueck=ganzzahl(p.felder["stueck"]))
    return dict(ware=p.felder.get("ware") or None, menge=ganzzahl(p.felder.get("menge"), "menge", 1))


@handlung
async def raeumen(p):
    nach = p.felder.get("nach")
    await p.buche("raeumen", held=p.req.path_params["nr"], nach=nach, **ding(p))
    return "Liegt jetzt im Lager." if nach=="lager" else "Liegt jetzt in der Tasche."


@handlung
async def merken(p):
    d = ding(p); d.pop("menge", None)
    an = p.felder.get("an")=="1"
    await p.buche("sperren", held=p.req.path_params["nr"], an=an, **d)
    return "Gesperrt. Niemand kann das verkaufen oder verschicken, bis du es entsperrst." if an else "Entsperrt."


@handlung
async def befreien(p):
    await p.buche("befreien", held=p.req.path_params["nr"], grund=p.felder.get("grund", ""))
    return "Deine Figur steht wieder am Altar. Verloren hat sie nichts. Danke, wir sehen uns die Stelle an."


@handlung
async def verkaufen(p):
    f = p.felder
    r = await p.buche("einstellen", held=p.req.path_params["nr"], quelle=f.get("quelle"), start=ganzzahl(f.get("start"), leer=0),
                      sofort=ganzzahl(f.get("sofort")), stunden=ganzzahl(f.get("stunden"), leer=24), **ding(p))
    return f"/auktion/{r['auktion']}", f"Dein Angebot steht im Auktionshaus. Einstellgebühr: {r['gebuehr']} Münzen."


@handlung
async def senden(p):
    f = p.felder
    d = ding(p) if f.get("ware") or f.get("stueck") else {}
    r = await p.buche("senden", held=p.req.path_params["nr"], an=f.get("an", ""), betreff=f.get("betreff", ""), text=f.get("text", ""),
                      gold=ganzzahl(f.get("gold"), leer=0), quelle=f.get("quelle") or "tasche", **d)
    return "Verschickt."+(f" Porto: {r['porto']} Münze." if r["porto"] else "")


@seite
async def post(p):
    p.angemeldet()
    figuren = await p.welt("uebersicht")
    held = ganzzahl(p.req.query_params.get("figur")) if re.fullmatch(r"\d{1,9}", p.req.query_params.get("figur", "")) else None
    f = next((x for x in figuren if x["id"]==held), figuren[0] if figuren else None)
    d = await p.welt("postfach", held=f["id"]) if f else dict(sendungen=[], unterwegs=[])
    nr = p.req.query_params.get("brief", "")
    offen = next((s for s in d["sendungen"] if str(s["id"])==nr), None)
    if offen and not offen["gelesen"]:
        with contextlib.suppress(Ablehnung):
            await p.w.frage("gelesen", konto=p.konto, kennung=secrets.token_urlsafe(18), held=f["id"], sendung=offen["id"])
    return p.zeig("post.html", figuren=figuren, f=f, offen=offen, **d)


@handlung
async def postaktion(p):
    held, i, was = p.req.path_params["nr"], ganzzahl(p.felder.get("sendung"), leer=0), p.req.path_params["was"]
    if was=="holen":
        r = await p.buche("holen", held=held, sendung=i, ziel=p.felder.get("ziel", "lager"))
        teile = ([f"{r['gold']} Münzen sind im Beutel."] if r["gold"] else [])+(["Die Ware liegt "+("im Lager." if r["ziel"]=="lager" else "in der Tasche.")] if r["waren"] or r["stuecke"] else [])
        return " ".join(teile)
    if was=="ablehnen":
        await p.buche("ablehnen", held=held, sendung=i)
        return f"/konto/post?figur={held}", "Das Paket geht zurück."
    if was!="wegwerfen":
        raise Umleitung("/fehler/nichts")
    await p.buche("wegwerfen", held=held, sendung=i)
    return f"/konto/post?figur={held}", "Gelöscht."


@seite
async def sicherheit(p):
    p.angemeldet()
    z = p.k.zwei_aktiv(p.konto)
    return p.zeig("sicherheit.html", sitzungen=p.k.sitzungen(p.konto), zwei=z, pflicht=p.rolle!="spieler", nein=None, codes=None, einrichten=None)


@seite
async def zwei(p):
    p.angemeldet()
    await p.formular()
    was, nein, codes, bild = p.req.path_params["was"], None, None, None
    try:
        if was=="einrichten":
            await run_in_threadpool(p.k.kennwort_da, p.konto, p.felder.get("alt"))
            bild = einrichtung(p)
        elif was=="einschalten":
            codes = p.k.zwei_einschalten(p.konto, p.felder.get("code"))
            p.k.tu("UPDATE sitzung SET zwei=1 WHERE marke=?", p.s["marke"])
            p.k.abmelden(p.konto, ausser=p.s["marke"])
        else:
            await run_in_threadpool(p.k.kennwort_da, p.konto, p.felder.get("alt"))
            p.k.zwei_ausschalten(p.konto)
            return p.geh("/konto/sicherheit", "gut", "Die zweite Stufe ist ausgeschaltet.")
    except Nein as e:
        nein = e
        if was=="einschalten" and not p.k.zwei_aktiv(p.konto):
            bild = einrichtung(p)
    return p.zeig("sicherheit.html", 422 if nein else 200, sitzungen=p.k.sitzungen(p.konto), zwei=p.k.zwei_aktiv(p.konto), pflicht=p.rolle!="spieler",
                  nein=nein, codes=codes, einrichten=bild)


def einrichtung(p):
    import qrcode
    from qrcode.image.pure import PyPNGImage
    g, adresse = p.k.zwei_vorbereiten(p.konto, p.s["mail"])
    b = io.BytesIO()
    try:
        qrcode.make(adresse, image_factory=PyPNGImage, box_size=6, border=3).save(b)
    except Exception:
        b = io.BytesIO(); qrcode.make(adresse, box_size=6, border=3).save(b, "PNG")
    return dict(geheim=" ".join(re.findall(".{1,4}", g)), bild="data:image/png;base64,"+base64.b64encode(b.getvalue()).decode())


@handlung
async def geraete(p):
    if p.felder.get("nr"):
        p.k.abmelden(p.konto, nr=p.felder["nr"])
        return "Das Gerät ist abgemeldet."
    n = p.k.abmelden(p.konto, ausser=p.s["marke"])
    await p.dienst_aus(p.konto)
    return f"{n} andere Geräte sind abgemeldet." if n!=1 else "Ein anderes Gerät ist abgemeldet."


@handlung
async def kennwortwechsel(p):
    await run_in_threadpool(p.k.kennwort_wechseln, p.konto, p.felder.get("alt"), p.felder.get("kennwort"), p.s["marke"])
    await p.dienst_aus(p.konto)
    return "Das neue Kennwort gilt. Alle anderen Geräte sind abgemeldet."


@seite
async def daten(p):
    p.angemeldet()
    return p.zeig("daten.html")


@seite
async def ausfuhr(p):
    p.angemeldet()
    await p.formular()
    p.k.bremse("ausfuhr", p.konto, 10, 3600)
    k = p.k.eins("SELECT mail,angelegt,zuletzt,bestaetigt,loeschen_ab FROM konto WHERE id=?", p.konto)
    figuren = await p.welt("uebersicht")
    d = dict(erstellt=zeitpunkt(time.time()), konto=dict(k), rolle=p.rolle,
             sitzungen=[dict(geraet=s["geraet"], seit=s["angelegt"], zuletzt=s["zuletzt"]) for s in p.k.sitzungen(p.konto)],
             tickets=await p.welt("tickets"),
             figuren=[dict(await p.welt("figur", held=f["id"]), post=await p.welt("postfach", held=f["id"])) for f in figuren],
             auktionen=await p.welt("meineAuktionen"))
    return Response(json.dumps(d, ensure_ascii=False, indent=1), media_type="application/json",
                    headers={"Content-Disposition":'attachment; filename="aschflut-meine-daten.json"', "Cache-Control":"no-store"})


@handlung
async def loeschen(p):
    if p.felder.get("was")=="abbrechen":
        p.k.loeschen_abbrechen(p.konto)
        return "Dein Konto bleibt. Die Löschung ist abgebrochen."
    await run_in_threadpool(p.k.kennwort_da, p.konto, p.felder.get("alt"))
    p.k.loeschen_vormerken(p.konto)
    return "Dein Konto wird in 14 Tagen gelöscht. Bis dahin kannst du es dir hier anders überlegen."


MELDEARTEN = ("Feststecken", "Fehler", "Gegenstand verloren", "Spieler melden", "Konto", "Sonstiges")


@seite
async def meldungen(p):
    p.angemeldet()
    nein, f, hier = None, {}, "/konto/meldungen"
    figuren = await p.welt("uebersicht")
    if p.req.method=="POST":
        f = await p.formular(400000)  # Mit Bild. Das Skript verkleinert es vorher.
        try:
            if f.get("nr"):
                await p.buche("ticketAntwort", ticket=ganzzahl(f["nr"], leer=0), text=f.get("inhalt", ""))
                return p.geh(hier, "gut", "Deine Nachricht ist angehängt.")
            held = ganzzahl(f.get("figur"))
            r = await p.buche("ticketNeu", art=f.get("art", ""), bezug=f.get("bezug", ""), text=f.get("inhalt", ""), bild=f.get("bild") or None,
                              **({} if held is None else {"held":held}))
            return p.geh(hier, "gut", f"Danke. Dein Ticket hat die Nummer {r['ticket']}. Die Antwort erscheint hier und im Spiel.")
        except (Nein, Ablehnung) as e:
            if f.get("nr"):
                return p.geh(hier, "schlecht", str(e))
            nein = Nein(str(e), "inhalt" if "Sätzen" in str(e) or "Text" in str(e) else "")
    m = await p.welt("tickets")
    if any(x["neu"] for x in m):
        await p.w.frage("ticketGelesen", konto=p.konto, kennung=secrets.token_urlsafe(18))
    q = p.req.query_params
    return p.zeig("meldungen.html", 422 if nein else 200, tickets=m, arten=MELDEARTEN, figuren=figuren,
                  f=f or {"bezug":q.get("bezug", "")[:120], "art":q.get("art", ""), "figur":q.get("figur", "")}, nein=nein)


def bildantwort(b64):
    return Response(base64.b64decode(b64), media_type="image/jpeg", headers={"Cache-Control":"no-store"})


@seite
async def ticketbild(p):
    p.angemeldet()
    try:
        return bildantwort(await p.welt("ticketbild", ticket=p.req.path_params["nr"]))
    except Ablehnung:
        raise Umleitung("/fehler/nichts") from None


# Auktionshaus. Ansehen geht ohne Konto.
def filter_(q):
    f = {k:q.get(k, "")[:40] for k in ("text", "art", "fach", "guete", "hoechstens", "sort")}
    s = dict(text=f["text"].strip(), art=f["art"], fach=f["fach"], sort=f["sort"] or "ende")
    if re.fullmatch(r"[0-5]", f["guete"]): s["guete"] = int(f["guete"])
    if re.fullmatch(r"[1-9]\d{0,6}", f["hoechstens"]): s["hoechstens"] = min(int(f["hoechstens"]), 1000000)
    return f, s


async def geldbeutel(p):
    if not p.s: return None
    return next((x for x in await p.welt("uebersicht") if x["haupt"]), None)


@seite
async def auktionen(p):
    f, s = filter_(p.req.query_params)
    ab = int(p.req.query_params["ab"]) if re.fullmatch(r"\d{1,6}", p.req.query_params.get("ab", "")) else 0
    r = await p.welt("suche", ab=ab, **s)
    return p.zeig("auktionen.html", f=f, ab=ab, haupt=await geldbeutel(p), gefiltert=any(v for k, v in f.items() if k!="sort"), **r)


@seite
async def auktion(p):
    try:
        a = await p.welt("auktion", auktion=p.req.path_params["nr"])
    except Ablehnung:
        raise Umleitung("/fehler/nichts") from None
    return p.zeig("auktion.html", a=a, haupt=await geldbeutel(p))


@handlung
async def bieten(p):
    r = await p.buche("bieten", auktion=p.req.path_params["nr"], betrag=ganzzahl(p.felder.get("betrag"), leer=0))
    if r.get("gekauft"):
        return f"Gekauft für {r['preis']} Münzen. Die Ware liegt in der Post von {r['name']}."
    return f"Du führst mit {r['gebot']} Münzen. {r['name']} hat noch {muenzen(r['gold'])} Münzen."


@handlung
async def kaufen(p):
    r = await p.buche("kaufen", auktion=p.req.path_params["nr"], preis=ganzzahl(p.felder.get("preis"), leer=0))
    return f"Gekauft für {muenzen(r['preis'])} Münzen. Die Ware liegt in der Post von {r['name']}, dort sind noch {muenzen(r['gold'])} Münzen."


@handlung
async def zurueckziehen(p):
    await p.buche("zurueckziehen", auktion=p.req.path_params["nr"])
    return "Zurückgezogen. Die Ware liegt in der Post."


@seite
async def meine_auktionen(p):
    p.angemeldet()
    return p.zeig("meine_auktionen.html", **await p.welt("meineAuktionen"))


from verwaltung_web import wege as verwaltungswege  # noqa: E402  Braucht die Bausteine oben.


async def nichts(req, exc):
    p = Seite(req)
    st, t, x, w = FEHLER["nichts"]
    return p.zeig("fehler.html", st, titel=t, text=x, weg=w)


async def panne(req, exc):
    nr = secrets.token_hex(3).upper()
    import logging
    logging.getLogger("aschflut").exception("Panne %s", nr, exc_info=exc)
    return Seite(req).zeig("fehler.html", 500, titel="Da ist etwas zersprungen", text=f"Der Fehler liegt bei uns. Melde ihn mit der Nummer {nr}, dann finden wir ihn schnell.", weg=("/hilfe", "Zur Hilfe"))


class Kopfzeilen:
    def __init__(self, app): self.app = app
    async def __call__(self, scope, receive, send):
        async def weiter(m):
            if m["type"]=="http.response.start":
                m["headers"] = list(m["headers"])+[(k.lower().encode(), v.encode()) for k, v in KOPF.items()]
            await send(m)
        await self.app(scope, receive, weiter if scope["type"]=="http" else send)


class Dateien(StaticFiles):
    def file_response(self, *a, **k):
        r = super().file_response(*a, **k)
        r.headers["Cache-Control"] = "public, max-age=31536000, immutable" if "folge" in str(a[0]) or "schrift" in str(a[0]) else "public, max-age=3600"
        return r


async def fristen(app):
    """Vorgemerkte Löschungen. Erst löst der Spielserver die Figuren, dann verschwindet das Konto."""
    while True:
        with contextlib.suppress(Exception):
            app.state.konten.aufraeumen()
            for k in app.state.konten.faellig():
                await app.state.welt.frage("aufloesen", konto=k, kennung="loeschen-"+k)
                app.state.konten.loeschen(k)
        await asyncio.sleep(60)


def baue(ordner, port, schluessel, adresse=None, testbetrieb=False):
    """testbetrieb zeigt Bestätigungslinks auf der Seite und verlangt, dass die Website nur auf 127.0.0.1 hört."""
    if testbetrieb and adresse!=ADRESSE:
        raise ValueError("Den Testbetrieb gibt es nur auf 127.0.0.1.")
    @contextlib.asynccontextmanager
    async def leben(app):
        t = asyncio.create_task(fristen(app))
        yield
        t.cancel()
    P, GP = ["POST"], ["GET", "POST"]
    app = Starlette(lifespan=leben, exception_handlers={404:nichts, 500:panne}, routes=[
        Route("/", start), Route("/welt", fest("welt.html")), Route("/klassen", fest("klassen.html")), Route("/hilfe", fest("hilfe.html")),
        Route("/download", fest("download.html")), Route("/impressum", fest("platzhalter.html", titel="Impressum")),
        Route("/datenschutz", fest("platzhalter.html", titel="Datenschutz")),
        Route("/neuigkeiten", neuigkeiten), Route("/neuigkeiten/{nr:int}", neuigkeit), Route("/status", status), Route("/fehler/{art}", fehler),
        Route("/registrieren", registrieren, methods=GP), Route("/bestaetigen/{m}", linkseite("bestaetigen", "bestaetigen.html"), methods=GP),
        Route("/anmelden", anmelden, methods=GP), Route("/anmelden/code", code, methods=GP), Route("/abmelden", abmelden, methods=P),
        Route("/vergessen", vergessen, methods=GP), Route("/neu/{m}", linkseite("kennwort", "neues_kennwort.html"), methods=GP),
        Route("/konto", konto), Route("/konto/verbinden", verbinden, methods=P), Route("/konto/haupt", haupt, methods=P),
        Route("/konto/figur/{nr:int}", figur), Route("/konto/figur/{nr:int}/raeumen", raeumen, methods=P), Route("/konto/figur/{nr:int}/merken", merken, methods=P),
        Route("/konto/figur/{nr:int}/befreien", befreien, methods=P),
        Route("/konto/figur/{nr:int}/verkaufen", verkaufen, methods=P), Route("/konto/figur/{nr:int}/senden", senden, methods=P),
        Route("/konto/post", post), Route("/konto/post/{nr:int}/{was}", postaktion, methods=P),
        Route("/konto/sicherheit", sicherheit), Route("/konto/sicherheit/geraete", geraete, methods=P), Route("/konto/sicherheit/kennwort", kennwortwechsel, methods=P),
        Route("/konto/zwei/{was}", zwei, methods=P), Route("/konto/daten", daten), Route("/konto/daten/laden", ausfuhr, methods=P),
        Route("/konto/daten/loeschen", loeschen, methods=P), Route("/konto/meldungen", meldungen, methods=GP), Route("/konto/meldungen/{nr:int}/bild", ticketbild),
        Route("/auktion", auktionen), Route("/auktion/meine", meine_auktionen), Route("/auktion/{nr:int}", auktion),
        Route("/auktion/{nr:int}/bieten", bieten, methods=P), Route("/auktion/{nr:int}/kaufen", kaufen, methods=P), Route("/auktion/{nr:int}/zurueck", zurueckziehen, methods=P),
        *verwaltungswege(), Mount("/statisch", Dateien(directory=HIER/"statisch"))])
    app.add_middleware(TrustedHostMiddleware, allowed_hosts=["127.0.0.1", "localhost"])
    app.add_middleware(Kopfzeilen)
    app.state.konten, app.state.welt, app.state.stempel = Konten(ordner), Weltdienst(port, schluessel), stempel()
    app.state.testbetrieb = testbetrieb is True
    return app
