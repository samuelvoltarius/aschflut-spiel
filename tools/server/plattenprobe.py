"""Zeigt, ob der Weltserver bei langsamer Platte weiterläuft (O109).

python -X utf8 -B tools/server/plattenprobe.py [--platte 3] [--sekunden 14] [--direkt]

Eigene Welt in einem Zwischenordner, flache Prüfkarte, echte Verbindungen auf 127.0.0.1. Jedes Festschreiben auf der Platte dauert
künstlich `--platte` Sekunden. Sechs Figuren laufen, zwei davon chatten, zwei wechseln Kleidung (eine Buchung mit Beleg), zwei Fremde fragen Namen ab.
`--direkt` schreibt wie früher im selben Strang wie Netz und Takt.
"""
import argparse
import asyncio
import json
import sqlite3
import sys
import tempfile
import time
from collections import defaultdict
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"Server"))
sys.dont_write_bytecode = True

import kern                                                         # noqa: E402
from dienst import Dienst                                           # noqa: E402
from test_besitz import alles                                       # noqa: E402
from welt import Welt                                               # noqa: E402


class Traege(sqlite3.Connection):
    """Schreibt wie sonst, nur dauert jedes Festschreiben einer Änderung `warte` Sekunden."""
    warte = 0.

    def __exit__(self, *f):
        if self.in_transaction and f[0] is None:
            time.sleep(self.warte)
        return super().__exit__(*f)

    def execute(self, sql, *p):
        if sql=="COMMIT":
            time.sleep(self.warte)
        return super().execute(sql, *p)


def oeffne(pfad, direkt):
    Welt.jetzt = 1_000_000
    if not direkt:
        w = Welt(pfad, alles, getrennt=True)
        w.buch.db.fertig()
        return w, lambda s:setattr(w.buch.db, "bremse", (lambda:time.sleep(s)) if s else None)
    echt = sqlite3.connect
    kern.sqlite3.connect = lambda *a, **k:echt(*a, factory=Traege, **k)
    try:
        w = Welt(pfad, alles)
    finally:
        kern.sqlite3.connect = echt
    return w, lambda s:setattr(Traege, "warte", s)


async def probe(w, sekunden, bremse, platte):
    """Die Platte wird erst langsam, wenn alle da sind; sonst käme im alten Stand niemand hinein.

    Antwortzeiten je Art und die längste Pause zwischen zwei Bewegungsbildern."""
    from websockets.asyncio.client import connect
    from websockets.asyncio.server import serve
    s, zeit, dauer = Dienst(w), time.monotonic, defaultdict(list)
    uhr = asyncio.create_task(s.uhr())
    ende, gesagt, da, los = [], {}, [], asyncio.Event()

    async def figur(url, n, name):
        async with connect(url, open_timeout=120, ping_interval=None) as ws:
            await ws.send(json.dumps(dict(typ="beitritt", version=1, name=name, rolle="magie", form="w")))
            offen, bild = {}, [None]
            p = json.loads(await ws.recv())
            assert p["typ"]=="willkommen", p
            da.append(n)
            if len(da)==6:
                bremse(platte)
                los.set()
            nr = p["stand"]

            async def lesen():
                async for roh in ws:
                    p, jetzt = json.loads(roh), zeit()
                    if p["typ"]=="takt":
                        if bild[0]:
                            dauer["Pause zwischen Bewegungsbildern"].append(jetzt-bild[0])
                        bild[0] = jetzt
                    elif p["typ"]=="chat" and p["text"] in gesagt:
                        dauer["Chat bis zum Hörer"].append(jetzt-gesagt[p["text"]])
                    elif p["typ"] in ("ok", "fehler") and p["nr"] in offen:
                        art, seit = offen.pop(p["nr"])
                        dauer[art if p["typ"]=="ok" else "abgelehnt: "+p["text"]].append(jetzt-seit)
            lese = asyncio.create_task(lesen())
            await los.wait()
            an, runde = True, 0
            while not ende:
                await asyncio.sleep(.5)
                was = [("Laufbefehl", dict(typ="lauf", x=1 if an else -1, z=0))]
                runde += 1
                if n<2 and runde%5==1:
                    satz = "Hallo "+name+" "+"abcdefghij"[runde//5%10]*3
                    gesagt[satz] = zeit()
                    was.append(("Chat bestätigt", dict(typ="chat", kanal="umgebung", text=satz)))
                elif 2<=n<4:
                    was.append(("Buchung bestätigt", dict(typ="tragen", slot=0, an=not an)))
                an = not an
                for art, d in was:
                    nr += 1
                    offen[nr] = art, zeit()
                    await ws.send(json.dumps(dict(d, nr=nr)))
            for _ in range(200):
                if not offen:
                    break
                await asyncio.sleep(.1)
            lese.cancel()

    async def frager(url, n):
        async with connect(url, open_timeout=120, ping_interval=None) as ws:
            await los.wait()
            for i in range(50):
                if ende:
                    return
                t = zeit()
                await ws.send(json.dumps(dict(typ="namefrei", name="Fremd"+"abcdefghij"[i%10]+"xy"[n])))
                await ws.recv()
                dauer["Namensfrage"].append(zeit()-t)
                await asyncio.sleep(.3)

    async with serve(s.beitritt, "127.0.0.1", 0, origins=[None], max_size=2048, open_timeout=120, ping_interval=None) as netz:
        url = f"ws://127.0.0.1:{netz.sockets[0].getsockname()[1]}/welt"
        namen = ("Tamdra", "Korgil", "Wulmos", "Nezfur", "Pagdra", "Tamgil")
        alle = [asyncio.create_task(x) for x in (*(figur(url, n, x) for n, x in enumerate(namen)), *(frager(url, n) for n in range(2)))]
        await los.wait()
        await asyncio.sleep(sekunden)
        ende.append(1)
        await asyncio.gather(*alle)
    s.stop.set()
    await uhr
    assert not s.fatal
    return dauer


if __name__=="__main__":
    a = argparse.ArgumentParser()
    a.add_argument("--platte", type=float, default=3.)
    a.add_argument("--sekunden", type=float, default=14.)
    a.add_argument("--direkt", action="store_true")
    p = a.parse_args()
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as o:
        w, bremse = oeffne(Path(o)/"welt.db", p.direkt)
        r = asyncio.run(probe(w, p.sekunden, bremse, p.platte))
        bremse(0)
        w.pause()
    print("im selben Strang" if p.direkt else "getrennt", f"· Platte {p.platte} s je Festschreiben")
    for k, v in sorted(r.items()):
        v.sort()
        print(f"  {k:34}{len(v):4}x  Mitte {v[len(v)//2]:6.2f} s  längste {v[-1]:6.2f} s")
