"""Geschichte im Netzspiel (O66): ein echtes Spiel geht Hauptgeschichte und Herkunft durch, gegen einen echten lokalen Dienst.

Aufruf: python -X utf8 -B tools/dorf/geschichtsprobe.py --karte WELT.ZIP --daten ORDNER [--port 28962] [--spiel Runa] [--volk 1 bis 3]
Das Spiel läuft mit --geschichtsprobe (Spiel/Geschichtsprobe.cs). Der Prüfstand stellt die Figur an den nächsten Platz und schreibt
den Fall der drei Leittiere mit der Regel des Dienstes gut (geschichte.sieg). Gekämpft wird hier nicht.
"""
import argparse, asyncio, os, socket, sys, time, traceback
from pathlib import Path

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER.parent.parent/"Server"))
import karte, geschichte as ge
from weltraster import Weltraster

p = argparse.ArgumentParser()
p.add_argument("--karte", type=Path, required=True)
p.add_argument("--daten", type=Path, required=True)
p.add_argument("--port", type=int, default=28962)
p.add_argument("--spiel", default="Runa")
p.add_argument("--volk", type=int, default=3)
A = p.parse_args()
with socket.socket() as probe:
    probe.settimeout(2)
    if probe.connect_ex(("127.0.0.1", A.port))==0:
        raise SystemExit(f"Auf Port {A.port} läuft schon ein Dienst. Bitte mit --port einen freien wählen.")
raster = Weltraster(A.karte)
karte.welt = lambda: raster
from besitz import Buchung
from dienst import Dienst, spielregeln
from welt import Welt

fehler = []


def soll(ok, was, zusatz=""):
    print(("ok    " if ok else "FEHL  ")+was+(f"  [{zusatz}]" if zusatz!="" else ""), flush=True)
    if not ok:
        fehler.append(was)


async def bis(f, sekunden):
    ende = time.monotonic()+sekunden
    while not f() and time.monotonic()<ende:
        await asyncio.sleep(.25)
    return bool(f())


async def lauf():
    A.daten.mkdir(parents=True, exist_ok=True)
    if (A.daten/"welt.db").exists():
        raise SystemExit("In diesem Ordner liegt schon eine Welt. Jeder Lauf braucht eine frische Datenbank.")
    w = Welt(A.daten/"welt.db", spielregeln)
    neu = w.neu
    # Der Startbefehl der Probe kennt keine Herkunft. Glockenhirten geben im zweiten Schritt etwas ab, das prüft am meisten.
    w.neu = lambda p, *r, **k: neu(p|dict(herkunft=A.volk), *r, **k)
    s = Dienst(w, 32)
    dienst = asyncio.create_task(s.laufen(A.port))
    await asyncio.sleep(.6)
    g, db = w.geschichte, w.buch.db
    gast = lambda: next((h for h in w.held.values() if h.name==A.spiel), None)
    print("Warte auf das Spiel", A.spiel, flush=True)
    soll(await bis(gast, 5400), "Das Spiel ist verbunden")
    h = gast()
    def stell(x, z, nahe=3):
        """Die nächste freie Stelle am Platz."""
        land = w.land.land
        plaetze = sorted((dx*dx+dz*dz, x+dx, z+dz) for dx in range(-nahe, nahe+1) for dz in range(-nahe, nahe+1) if land.fuss(x+dx, z+dz))
        soll(bool(plaetze), f"Freier Platz bei {x}, {z}")
        h.x, h.z = map(float, plaetze[0][1:])
        h.vx = h.vz = 0.
    async def schritt(name, weg=0):
        q = ge.SCHRITTE[name].wege[weg]
        stell(q.x, q.z)
        soll(await bis(lambda:name in g.getan(h.id), 420), f"Schritt {name} vom Spiel getan")
    async def faellt(v):
        """Der Fall eines Leittiers, gutgeschrieben wie nach einem Kampf."""
        class Tier: id = v
        with Buchung(w) as b:
            text = g.sieg(b, Tier, [h.id])
        print("Leittier", v, text, flush=True)
    with Buchung(w) as b:
        b.ware(h.id, "tasche", "trank", 2)
    volk = {1:"asche", 2:"gezeiten", 3:"hirten"}.get(h.herkunft)
    soll(bool(volk), "Die Figur hat eine Herkunft", h.herkunft)
    print("Gestartet bei", h.x, h.z, flush=True)
    await asyncio.sleep(25)          # Zeit für die Bilder vom Anfang
    await schritt("ufer")
    await asyncio.sleep(8)
    await schritt(volk+".ort")
    if volk=="gezeiten":
        await schritt(volk+".spur")
    else:
        await schritt(volk+".spur", 1)
    await schritt(volk+".ende")
    stell(*ge.TOR_SUED)
    await asyncio.sleep(20)          # Das Spiel klopft am geschlossenen Tor an.
    soll(h.z>-23, "Vor dem Tor geblieben", (h.x, h.z))
    await faellt(ge.GLUT)
    await asyncio.sleep(1)
    await faellt(ge.NEBEL)
    soll(await bis(lambda:h.z<-24, 120), "Durch das Tor gegangen", (h.x, h.z))
    await asyncio.sleep(8)
    await faellt(ge.KRONE)
    soll(await bis(lambda:h.z>-23, 120), "Wieder zurück", (h.x, h.z))
    await asyncio.sleep(8)           # Das Spiel soll die Figur vor dem Tor stehen sehen, auch unter Last.
    await schritt("flutglocke")
    stueck = db.execute("SELECT guete,ort FROM stueck WHERE besitzer=? AND guete=3", (h.id,)).fetchall()
    soll(len(stueck)==1, "Genau ein Stück als Lohn", [tuple(r) for r in stueck])
    belege = db.execute("SELECT count(*) FROM geschichte WHERE held=?", (h.id,)).fetchone()[0]
    soll(belege==8, "Acht Schritte in der Datenbank", belege)
    soll(await bis(lambda:not gast(), 240), "Das Spiel hat sich abgemeldet")
    s.stop.set()
    await asyncio.wait_for(dienst, 20)
    print("Ergebnis:", "alles erfüllt" if not fehler else f"{len(fehler)} Mängel: "+"; ".join(fehler), flush=True)


async def haupt():
    try:
        await lauf()
    except BaseException:
        traceback.print_exc()
        print("Ergebnis: abgebrochen", flush=True)
        os._exit(2)


asyncio.run(haupt())
sys.exit(bool(fehler))
