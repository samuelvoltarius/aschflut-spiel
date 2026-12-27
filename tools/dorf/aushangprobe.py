"""Aushang der Dorfkette (O105): ein echtes Spiel hilft an einem Schaden und liefert ein Gesuch, gegen einen echten lokalen Dienst.

Aufruf: python -X utf8 -B tools/dorf/aushangprobe.py --karte WELT.ZIP --daten ORDNER [--port 28961] [--spiel Runa]
Das Spiel läuft mit --aushangprobe (Spiel/Aushangprobe.cs). Der Prüfstand stellt die Figur an den nächsten Platz, schenkt ihr 60 Münzen,
legt einen Baum auf den Westweg und lässt der Schmiede das Holz ausgehen. Das Gesuch hängt der Dienst nach seiner eigenen Regel aus.
Ausgeschaltet ist nur, was dazwischenkäme: weitere Schäden, fortgelaufene Katzen, die Selbsthilfe des Dorfs und die Wartezeit vor einem Gesuch.
"""
import argparse, asyncio, os, socket, sys, time, traceback
from pathlib import Path

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER.parent.parent/"Server"))
import karte, lieferketten as lk
from weltraster import Weltraster

p = argparse.ArgumentParser()
p.add_argument("--karte", type=Path, required=True)
p.add_argument("--daten", type=Path, required=True)
p.add_argument("--port", type=int, default=28961)
p.add_argument("--spiel", default="Runa")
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

lk.CHANCE = lk.KATZE_FORT = 0
lk.WARTEZEIT = 0                  # Die Welt ist erst wenige Stunden alt, ein Mangel kann noch keinen Tag dauern.
lk.EIGENHILFE = lk.VORRANG = lk.SELBSTHILFE = 10**6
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
    s = Dienst(w, 32)
    dienst = asyncio.create_task(s.laufen(A.port))
    await asyncio.sleep(.6)
    k, db = w.ketten, w.buch.db
    gast = lambda: next((h for h in w.held.values() if h.name==A.spiel), None)
    print("Warte auf das Spiel", A.spiel, flush=True)
    soll(await bis(gast, 5400), "Das Spiel ist verbunden")
    h = gast()
    def stell(x, z):
        """Die nächste freie Stelle in Reichweite des Platzes."""
        land = w.land.land
        plaetze = sorted(((dx*dx+dz*dz, x+dx, z+dz) for dx in range(-6, 7) for dz in range(-6, 7) if land.fuss(x+dx, z+dz)))
        soll(bool(plaetze), f"Freier Platz bei {x}, {z}")
        h.x, h.z = map(float, plaetze[0][1:])
    with Buchung(w) as b:
        b.gold(h.id, 60)
        b.ware(h.id, "tasche", "holz", -h.beutel.get("holz", 0))   # Neue Figuren haben Holz dabei; hier soll es gekauft werden.
    summe = dict(w.buch.besitzsummen())["gold"]
    forst, baum, schmiede = lk.BETRIEBE["forst"], lk.STOERUNGEN["baum"], lk.BETRIEBE["schmiede"]
    stell(forst.x, forst.z)
    await asyncio.sleep(12)          # Das Spiel hat den ersten Stand; der Schaden kommt danach und muss sich melden.
    t = k.wert("stunde")
    with db:
        k.melden("baum", t)
        db.execute("UPDATE kettenlager SET menge=0 WHERE ort='schmiede' AND ware='holz'")
    offen = lambda tabelle, spalte: db.execute(f"SELECT 1 FROM {tabelle} WHERE {spalte} IS NULL").fetchone()
    gesuch = lambda: db.execute("SELECT * FROM kettenauftrag WHERE ort='schmiede' ORDER BY id").fetchone()
    soll(await bis(gesuch, 60), "Der Dienst hängt das Gesuch der Schmiede selbst aus")
    a = gesuch()
    print("Gesuch:", a["ort"], a["ware"], a["menge"], "Preis", a["preis"], "Grund", a["grund"], flush=True)
    noetig = baum.material[1]+a["menge"]
    soll(await bis(lambda:h.beutel.get("holz", 0)>=noetig, 420), "Holz am Holzplatz gekauft", h.beutel.get("holz", 0))
    # Zuerst die Schmiede: Ist der Baum weg, bringt die Fuhre das Holz, und das Gesuch hat sich erledigt.
    stell(schmiede.x, schmiede.z)
    soll(await bis(lambda:gesuch()["ende"], 420), "Das Gesuch ist erledigt")
    a = gesuch()
    soll((a["ende"], a["geliefert"])==("erfüllt", a["menge"]), "Ganz vom Spiel beliefert", dict(a))
    stell(baum.x, baum.z)
    soll(await bis(lambda:not offen("kettenstoerung", "bis"), 420), "Der Baum ist weg")
    r = db.execute("SELECT * FROM kettenstoerung").fetchone()
    soll((r["ende"], r["geliefert"], r["geleistet"])==("gut", baum.material[1], baum.arbeit), "Gründlich behoben, mit Material und Handgriffen", dict(r))
    imker = lk.BETRIEBE["imkerei"]
    with Buchung(w) as b:
        b.gold(h.id, 40)
        for ware in ("honig", "wachs"):
            b.db.execute("UPDATE kettenlager SET menge=8 WHERE ort='imkerei' AND ware=?", (ware,))
    summe += 40
    stell(imker.x, imker.z)
    soll(await bis(lambda:h.beutel.get("wachs", 0) and h.beutel.get("honig", 0), 420), "Honig und Wachs in der Imkerei gekauft")
    soll(await bis(lambda:not gast(), 240), "Das Spiel hat sich abgemeldet")
    umland = dict(w.buch.besitzsummen())["gold"]
    print("Münzen vorher", summe, "nachher", umland, "Umland", k.wert("umland"), flush=True)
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
