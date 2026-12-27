"""Gegenüber für die Fenster Freunde und Gilde (O66): echter Weltdienst auf 127.0.0.1, dazu Amelie, Cora und Dario über echte Verbindungen.

Aufruf: python -X utf8 -B miteinanderprobe.py DATENORDNER PORT [KARTE] [trocken]
KARTE ist die gemessene welt.zip (Doku/Wo-ist-was/gemeinsame-welt.md), ohne sie rechnet der Dienst das Gelände minutenlang selbst.
Schreibt karte.txt (Name=Weltkonto); das Spiel übernimmt Bela. Von selbst tut hier niemand etwas.

Zeichen: leere Datei FIGUR-TAT im Datenordner, etwa „amelie-fragt“. Die Antwort steht in FIGUR-TAT.fertig: „ok …“ oder „FALSCH …“ mit dem Satz des Servers.
Mehrmals dieselbe Tat: eine Nummer anhängen, „cora-ja.2“ ergibt „cora-ja.2.fertig“. TATEN und LAGEN unten zählen alles auf. Ende mit „stop“.
„trocken“ spielt auch Bela hier und geht alle Taten einmal durch, ganz ohne Spiel. Rückgabe 1 bei einer Abweichung.
"""
import asyncio
import json
import sys
import time
from pathlib import Path

from websockets.asyncio.client import connect

import karte as landkarte
from dienst import Dienst, spielregeln
from welt import Welt
from weltraster import Weltraster

SPIEL = "Bela"
WER = (("Bela", "bogen"), ("Amelie", "magie"), ("Cora", "krieger"), ("Dario", "wildhueter"), ("Gerda", "magie"))
FERN = "Gerda"             # meldet sich nie an
TAG = 86400
GEDULD = 10.


class Figur:
    """Weiß nur, was der Server ihr schickt, und handelt nur über Befehle."""
    def __init__(self, port, name, rolle, ticket):
        self.port, self.name, self.rolle, self.ticket = port, name, rolle, ticket
        self.ws = self.leser = None

    async def kommt(self):
        assert self.ws is None, "ist schon da"
        self.freunde, self.gilde, self.antwort = {}, {}, {}
        self.meldungen = []
        self.ws = await connect(f"ws://127.0.0.1:{self.port}/welt", proxy=None, compression=None, max_size=None)
        await self.ws.send(json.dumps(dict(typ="beitritt", version=1, teilbild=1, name=self.name, rolle=self.rolle, form="w", ticket=self.ticket)))
        while (p := json.loads(await self.ws.recv()))["typ"]!="willkommen":
            assert p["typ"]!="fehler", p.get("text")
        self.id, self.nr = p["id"], p["stand"]
        self.leser = asyncio.create_task(self.lesen())
        await self.warte(lambda:self.freunde and self.gilde, "Listen vom Server")
        return "ist da"

    async def lesen(self):
        async for paket in self.ws:
            p = json.loads(paket)
            if p["typ"]=="freunde": self.freunde = p
            elif p["typ"]=="gilde": self.gilde = p
            elif p["typ"] in ("ok", "fehler"): self.antwort[p["nr"]] = p
            elif p["typ"] in ("freund", "gildenmitglied", "meldung", "chat"): self.meldungen.append(p)

    async def geht(self):
        assert self.ws, "ist gar nicht da"
        await self.ws.close()
        self.leser.cancel()
        self.ws = None
        return "ist weg"

    async def warte(self, da, was):
        ende = time.monotonic()+GEDULD
        while not (r := da()):
            assert self.ws and not (self.leser and self.leser.done()), f"{self.name} ist nicht verbunden"
            assert time.monotonic()<ende, f"{self.name} wartet vergeblich: {was}"
            await asyncio.sleep(.05)
        return r

    async def tu(self, typ, **f):
        assert self.ws, "ist nicht da"
        self.nr += 1
        n = self.nr
        await self.ws.send(json.dumps(dict(typ=typ, nr=n, **f)))
        await self.warte(lambda:n in self.antwort, "Antwort auf "+typ)
        p = self.antwort.pop(n)
        assert p["typ"]=="ok", p["text"]
        return p["text"]

    async def in_liste(self, bild, feld, name):
        """Nummer der genannten Figur aus der eigenen Liste, so wie ein Spieler sie anklickt."""
        return (await self.warte(lambda:next((p for p in getattr(self, bild).get(feld, ()) if p["name"]==name), None), f"{name} in {feld}"))["id"]

    async def ruf(self, von):
        return (await self.warte(lambda:next((r for r in self.gilde["einladungen"] if r["vonName"]==von), None), f"Einladung von {von}"))["gilde"]


async def _freundantwort(p, wen, ja): return await p.tu("freundAntwort", figur=await p.in_liste("freunde", "anfragen", wen), ja=ja)
async def _gildenantwort(p, wen, ja): return await p.tu("gildeAntwort", gilde=await p.ruf(wen), ja=ja)
async def _rang(p, wen, rang): return await p.tu("gildeRang", figur=await p.in_liste("gilde", "mitglieder", wen), rang=rang)
async def _zurueck(p, wen): return await p.tu("freundZurueck", figur=await p.in_liste("freunde", "gefragt", wen))
async def _trennt(p, wen): return await p.tu("freundEnde", figur=await p.in_liste("freunde", "freunde", wen))
async def _entlaesst(p, wen): return await p.tu("gildeEntlassen", figur=await p.in_liste("gilde", "mitglieder", wen))

GILDEN = dict(Amelie="Morgenwacht", Cora="Uferbund", Dario="Steinkreis", Bela="Abendwacht")
# Jede Tat gilt Bela; die Probe unten richtet sie auch gegen andere.
TATEN = {
    "kommt":lambda p, wen:p.kommt(),
    "geht":lambda p, wen:p.geht(),
    "fragt":lambda p, wen:p.tu("freundAnfragen", name=wen),
    "ja":lambda p, wen:_freundantwort(p, wen, True),
    "nein":lambda p, wen:_freundantwort(p, wen, False),
    "zurueck":_zurueck,
    "trennt":_trennt,
    "gruendet":lambda p, wen:p.tu("gildeGruenden", name=GILDEN[p.name]),
    "laedt":lambda p, wen:p.tu("gildeEinladen", name=wen),
    "beitritt":lambda p, wen:_gildenantwort(p, wen, True),
    "lehntab":lambda p, wen:_gildenantwort(p, wen, False),
    "verlaesst":lambda p, wen:p.tu("gildeVerlassen"),
    "befoerdert":lambda p, wen:_rang(p, wen, "vertretung"),
    "stuftzurueck":lambda p, wen:_rang(p, wen, "mitglied"),
    "uebergibt":lambda p, wen:_rang(p, wen, "leitung"),
    "entlaesst":_entlaesst,
    "redet":lambda p, wen:p.tu("chat", kanal="umgebung", an="", text=f"Hier ist {p.name}. Ist noch jemand auf dem Weg zur Mühle?"),
    "loestauf":lambda p, wen:p.tu("gildeAufloesen", name=p.gilde["name"]),
}


def lage(w):
    """Was wirklich in der Weltdatenbank steht, auch das, was der Server einem Spieler nicht verrät."""
    name = w.chat.name
    db, t = w.buch.db, w.post.jetzt()
    return dict(
        freunde=sorted("+".join(sorted((name(a), name(b)))) for a, b in db.execute("SELECT held,mit FROM freund WHERE held<mit")),
        anfragen=[f"{name(a)}>{name(b)}:{s}" for a, b, s in db.execute("SELECT von,an,stand FROM freundanfrage WHERE bis>? ORDER BY von,an", (t,))],
        gilden={g:{name(h):("mitglied", "vertretung", "leitung")[r] for h, r in db.execute("SELECT held,rang FROM gildenmitglied WHERE gilde=? ORDER BY rang DESC,held", (i,))}
                for i, g in db.execute("SELECT id,name FROM gilde ORDER BY id").fetchall()},
        einladungen=[f"{g}>{name(h)}:{'offen' if o else 'abgelehnt'}" for g, h, o in db.execute(
            "SELECT g.name,r.held,r.offen FROM gildenruf r JOIN gilde g ON g.id=r.gilde WHERE r.bis>? ORDER BY r.gilde,r.held", (t,))])


def fehler(w):
    """Was nie vorkommen darf."""
    db = w.buch.db
    return [satz for satz, frage in (
        ("Freundschaft nur auf einer Seite", "SELECT 1 FROM freund a WHERE NOT EXISTS (SELECT 1 FROM freund b WHERE b.held=a.mit AND b.mit=a.held)"),
        ("Gilde ohne genau eine Leitung", "SELECT 1 FROM gilde g WHERE (SELECT count(*) FROM gildenmitglied WHERE gilde=g.id AND rang=2)!=1"),
        ("Mitglied ohne Gilde", "SELECT 1 FROM gildenmitglied WHERE gilde NOT IN (SELECT id FROM gilde)"),
        ("Einladung ohne Gilde", "SELECT 1 FROM gildenruf WHERE gilde NOT IN (SELECT id FROM gilde)")) if db.execute(frage).fetchone()]


async def trocken(figuren, zeichen):
    """Alle Taten einmal, mit Bela als vierter echter Verbindung."""
    falsch, gemacht = [], set()
    b = figuren[SPIEL]
    async def soll(da, was):
        try: await b.warte(da, was)
        except AssertionError as e: falsch.append(was); print("ABWEICHUNG", was, "|", e, flush=True)
        else: print("ok", was, flush=True)
    async def tat(name, wie="ok"):
        gemacht.add(name.split("-")[1].split(".")[0] if "-" in name else name)
        r = await zeichen(name)
        print(f"{name}: {r}", flush=True)
        if not r.startswith(wie): falsch.append(name)
        return r
    async def bela(name, wen, wie="ok"):
        try: r = "ok "+await TATEN[name](b, wen)
        except AssertionError as e: r = f"FALSCH {e}"
        print(f"  Bela {name} {wen}: {r}", flush=True)
        if not r.startswith(wie): falsch.append("Bela "+name)
    freund = lambda n:next((p for p in b.freunde["freunde"] if p["name"]==n), None)
    glied = lambda n:next((p for p in b.gilde["mitglieder"] if p["name"]==n), {})
    fragt = lambda n:any(p["name"]==n for p in b.freunde["anfragen"])
    wartet = lambda n:any(p["name"]==n for p in b.freunde["gefragt"])
    steht = lambda feld, was:was in json.loads(json.dumps(lage(W)))[feld]
    W = zeichen.w
    # Freunde
    await bela("fragt", "Amelie"); await tat("amelie-ja"); await soll(lambda:freund("Amelie"), "Amelie nimmt an")
    await bela("fragt", "Cora"); await tat("cora-nein"); await soll(lambda:wartet("Cora"), "Ablehnung bleibt für Bela offen")
    await soll(lambda:steht("anfragen", "Bela>Cora:abgelehnt"), "am Server steht sie als abgelehnt")
    await tat("dario-fragt"); await soll(lambda:fragt("Dario"), "Dario fragt"); await tat("dario-zurueck"); await soll(lambda:not fragt("Dario"), "Dario zieht zurück")
    await tat("dario-fragt.2", "FALSCH"); await tat("tag"); await tat("dario-fragt.3"); await soll(lambda:fragt("Dario"), "nach einem Tag geht es wieder")
    await bela("nein", "Dario"); await bela("fragt", "Dario"); await soll(lambda:freund("Dario"), "wer selbst fragt, nimmt damit an")
    await tat("dario-trennt"); await soll(lambda:not freund("Dario"), "Dario beendet die Freundschaft")
    await tat("amelie-geht"); await soll(lambda:not freund("Amelie")["da"] or any(m["typ"]=="freund" and not m["da"] for m in b.meldungen), "Amelie geht")
    await tat("amelie-ja.2", "FALSCH"); await tat("amelie-kommt"); await soll(lambda:any(m["typ"]=="freund" and m["da"] for m in b.meldungen), "Amelie kommt")
    await bela("fragt", FERN); await soll(lambda:wartet(FERN), "Anfrage an eine Abgemeldete")
    await tat("cora-redet"); await soll(lambda:any(m["typ"]=="chat" and m["name"]=="Cora" and m["kanal"]=="umgebung" for m in b.meldungen), "Bela hört Cora")
    # Gilde, Bela leitet
    await bela("gruendet", ""); await soll(lambda:b.gilde["rang"]=="leitung", "Bela leitet")
    for n in ("Amelie", "Cora", "Dario", FERN): await bela("laedt", n)
    await tat("amelie-beitritt"); await tat("dario-beitritt"); await soll(lambda:glied("Amelie") and glied("Dario"), "zwei sind beigetreten")
    await tat("cora-lehntab"); await soll(lambda:any(p["name"]=="Cora" for p in b.gilde["eingeladen"]), "Ablehnung bleibt für die Gilde offen")
    await bela("befoerdert", "Amelie"); await tat("amelie-entlaesst", "FALSCH"); await bela("entlaesst", "Dario"); await soll(lambda:not glied("Dario"), "Dario ist entlassen")
    await bela("verlaesst", "", "FALSCH"); await bela("uebergibt", "Amelie"); await soll(lambda:glied("Amelie").get("rang")=="leitung" and b.gilde["rang"]=="vertretung", "Amelie leitet, Bela vertritt")
    await tat("amelie-stuftzurueck"); await soll(lambda:b.gilde["rang"]=="mitglied" and not b.gilde["eingeladen"], "Bela ist einfaches Mitglied")
    await tat("amelie-befoerdert"); await tat("amelie-uebergibt"); await soll(lambda:b.gilde["rang"]=="leitung", "Bela leitet wieder")
    await tat("amelie-verlaesst"); await soll(lambda:len(b.gilde["mitglieder"])==1, "Amelie ist gegangen")
    await bela("verlaesst", ""); await soll(lambda:not b.gilde["id"], "mit Bela endet die Gilde")
    # Gilde, jemand anders leitet
    await tat("cora-gruendet"); await tat("cora-laedt"); await bela("beitritt", "Cora"); await soll(lambda:b.gilde["name"]=="Uferbund", "Bela ist beigetreten")
    await tat("cora-entlaesst"); await soll(lambda:not b.gilde["id"], "Bela ist entlassen")
    await tat("cora-laedt.2"); await bela("beitritt", "Cora"); await tat("cora-loestauf"); await soll(lambda:not b.gilde["id"] and any(m["typ"]=="meldung" and "aufgelöst" in m["text"] for m in b.meldungen), "Uferbund ist aufgelöst")
    await tat("lage")
    fehlt = (set(TATEN)|{"tag", "lage"})-gemacht
    if fehlt: falsch.append(f"nicht geprüft: {fehlt}")
    print("Ergebnis:", "alles wie erwartet" if not falsch else f"ABWEICHUNGEN {falsch}", flush=True)
    return bool(falsch)


async def haupt():
    ordner, port, rest = Path(sys.argv[1]), int(sys.argv[2]), [a for a in sys.argv[3:] if a!="trocken"]
    ordner.mkdir(parents=True, exist_ok=True)
    if rest:
        landkarte.welt = lambda:Weltraster(rest[0])
    w = Welt(ordner/"welt.db", spielregeln, getrennt=True)
    vor = [0]
    w.post.uhr = lambda:time.time()+vor[0]
    karte = {}
    for i, (name, rolle) in enumerate(WER):
        h, karte[name] = w.neu(dict(typ="beitritt", version=1, name=name, rolle=rolle, form="w", figurenId=i%3, herkunft=1))
        w.weg(h)
    s = Dienst(w, 16)
    dienst = asyncio.create_task(s.laufen(port, ordner/"stop", None))
    await asyncio.sleep(1)
    figuren = {n:Figur(port, n, r, karte[n]) for n, r in WER if n!=FERN}
    for n, p in figuren.items():
        if n!=SPIEL or "trocken" in sys.argv: await p.kommt()

    def tag(): vor[0] += TAG+5; return "einen Tag weiter"
    LAGEN = {"tag":tag, "lage":lambda:json.dumps(lage(w), ensure_ascii=False)}
    gegenueber = {n.lower():p for n, p in figuren.items() if n!=SPIEL}

    async def zeichen(name):
        """Führt FIGUR-TAT aus. Danach muss die Datenbank immer stimmen."""
        wer, _, was = name.split(".")[0].partition("-")
        if wer not in LAGEN and was not in TATEN: return "FALSCH Diese Tat gibt es nicht: "+", ".join(TATEN)
        try: text = LAGEN[wer]() if wer in LAGEN else await TATEN[was](gegenueber[wer], SPIEL)
        except AssertionError as e: return f"FALSCH {e}"
        except Exception as e: return f"FALSCH {type(e).__name__} {e}"
        schlimm = fehler(w)
        return f"FALSCH {schlimm}" if schlimm else f"ok {text}"
    zeichen.w = w
    (ordner/"karte.txt").write_text("\n".join(f"{k}={v}" for k, v in karte.items()), "utf8")
    ergebnis = 0
    if "trocken" in sys.argv:
        ergebnis = await trocken(figuren, zeichen)
        (ordner/"stop").touch()
    while not dienst.done():
        for f in sorted(ordner.iterdir(), key=lambda f:f.name):
            wer = f.name.split(".")[0].partition("-")[0]
            if (wer in LAGEN or wer in gegenueber) and not f.name.endswith((".fertig", ".neu")):
                try: f.unlink()
                except PermissionError: continue        # Das Spiel schreibt die Datei gerade noch.
                r = await zeichen(f.name)
                print(f"{f.name}: {r}", flush=True)
                neu = ordner/(f.name+".neu")
                neu.write_text(r, "utf8")
                neu.replace(ordner/(f.name+".fertig"))
        await asyncio.sleep(.1)
    await dienst
    print("Dienst", "FEHLER" if s.fatal else "ordentlich beendet", flush=True)
    return int(ergebnis or s.fatal)

if __name__=="__main__":
    sys.exit(asyncio.run(haupt()))
