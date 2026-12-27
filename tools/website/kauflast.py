"""Wiederholt den Kauftest unter Last und zeichnet jede einzelne Anfrage auf (O85).

python -X utf8 -B tools/website/kauflast.py --laeufe 100 --last 20 [--platten 4] [--schlange 0.45] [--quelle <anderer Stand>]

Je Lauf 16 gleichzeitige Käufe desselben Angebots, sechs davon mit derselben Einmal-Kennung, wie in test_website.Handel.
--last      so viele Vorgänge rechnen nebenher ohne Pause
--platten   so viele Vorgänge schreiben nebenher und erzwingen das Festschreiben
--schlange  jede Anfrage an den Spielserver wartet so viele Sekunden, eine nach der anderen, wie bei einer Platte, die so lange schreibt
--quelle    Ordner mit Server/ und Website/ eines anderen Standes, zum Vergleich
Eigene Testwelt im Zwischenordner, nur 127.0.0.1. Kennwörter und Kontodaten werden nie ausgegeben.
"""
import argparse
import asyncio
import collections
import logging
import os
import secrets
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

p = argparse.ArgumentParser()
p.add_argument("--quelle", default=str(Path(__file__).resolve().parents[2]))
p.add_argument("--laeufe", type=int, default=20)
p.add_argument("--last", type=int, default=0)
p.add_argument("--platten", type=int, default=0)
p.add_argument("--schlange", type=float, default=0.)
A = p.parse_args()
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(A.quelle).resolve()/"Website"))

import test_website as t            # noqa: E402
import konten                       # noqa: E402
import weltdienst                   # noqa: E402

JE_WELT = 12     # Danach eine frische Testwelt, damit Münzen und Ware reichen.
RECHNEN = "while 1: sum(i*i for i in range(20000))"
SCHREIBEN = "import os,sys\nf=open(sys.argv[1],'wb')\nwhile 1:\n f.seek(0);f.write(os.urandom(2**20));f.flush();os.fsync(f.fileno())"

logging.disable(logging.WARNING)     # unittest meldet sonst jeden langsamen Schritt.
rot, fehler, dauern, einzeln, kontozeit, stillstand = [], collections.Counter(), [], [], [], []
echt = weltdienst.Weltdienst._einmal


async def beobachtet(self, d):
    ab = time.perf_counter()
    try:
        return await echt(self, d)
    except weltdienst.Ablehnung:
        raise
    except BaseException as e:
        fehler[f"{d['aktion']}: {type(e).__name__} nach {time.perf_counter()-ab:.0f} s"] += 1
        raise
    finally:
        if d["aktion"]=="kaufen":
            einzeln.append(time.perf_counter()-ab)


weltdienst.Weltdienst._einmal = beobachtet


def gemessen(f):
    """Zeit, in der die Website an ihrer eigenen Kontendatei schreibt. Solange steht sie für alle still."""
    def g(*a):
        ab = time.perf_counter()
        try:
            return f(*a)
        finally:
            kontozeit[-1:] = [(kontozeit or [0])[-1]+time.perf_counter()-ab]
    return g


konten.Konten.tu = gemessen(konten.Konten.tu)
konten.Konten._Block.__exit__ = gemessen(konten.Konten._Block.__exit__)


async def puls():
    """Merkt sich die längste Zeit, in der die Website nichts anderes tun konnte."""
    zuletzt = time.perf_counter()
    while True:
        await asyncio.sleep(.02)
        jetzt = time.perf_counter()
        stillstand[-1] = max(stillstand[-1], jetzt-zuletzt)
        zuletzt = jetzt


class Lauf(t.Handel):
    async def schlange(self):
        """Leitung, die wie ein buchender Spielserver eine Anfrage nach der anderen bearbeitet, auch wenn niemand mehr zuhört."""
        dran = asyncio.Lock()

        async def neu(r, s):
            try:
                zeile = await r.readline()
                async with dran:
                    await asyncio.sleep(A.schlange)
                    zr, zs = await asyncio.open_connection("127.0.0.1", t.W.port, limit=2**22)
                    zs.write(zeile)
                    antwort = await zr.readline()
                    zs.close()
                s.write(antwort)
            finally:
                s.close()
        leitung = await asyncio.start_server(neu, "127.0.0.1", 0, limit=2**22)
        self.addCleanup(leitung.close)
        return leitung.sockets[0].getsockname()[1]

    async def runTest(self):
        l, z = await self.rein("spieler1"), await self.rein("spieler2")
        m = await l.marke()
        port = await self.schlange() if A.schlange else t.W.port
        for _ in range(min(JE_WELT, A.laeufe-len(dauern))):
            self.dt += 120       # Sonst greift nach 60 Aktionen je Minute die Bremse der Website.
            a = await self.angebot(1, 2, b=z)
            vorher, gold = await self.summe(), await self.gold("spieler1", "Amelie")
            k = secrets.token_urlsafe(18)
            self.app.state.welt.port = port
            kontozeit.append(0.)
            stillstand.append(0.)
            schlag = asyncio.create_task(puls())
            ab = time.perf_counter()
            r = await asyncio.gather(*(l.schick(f"/auktion/{a}/kaufen", _marke=m, preis=2, kennung=k if i<6 else secrets.token_urlsafe(18)) for i in range(16)))
            dauern.append(time.perf_counter()-ab)
            schlag.cancel()
            self.app.state.welt.port = t.W.port
            schlecht = collections.Counter(x.status_code for x in r if x.status_code!=303)
            if schlecht:
                rot.append((len(dauern), dict(schlecht), round(dauern[-1], 1)))
                await asyncio.sleep(A.schlange*40)          # Was noch ansteht, abarbeiten lassen.
            # Kam gar keine Anfrage an, wurde auch nichts gekauft. Sonst genau einmal.
            nach = await self.gold("spieler1", "Amelie")
            self.assertEqual(await self.summe(), vorher, "Bilanz")
            self.assertIn(nach, (gold, gold-2) if sum(schlecht.values())==16 else (gold-2,), "Preis")


def main():
    with tempfile.TemporaryDirectory(prefix="aschflut-last-", ignore_cleanup_errors=True) as o:
        neben = [subprocess.Popen([sys.executable, "-c", RECHNEN]) for _ in range(A.last)]
        neben += [subprocess.Popen([sys.executable, "-c", SCHREIBEN, os.path.join(o, str(i))]) for i in range(A.platten)]
        try:
            while len(dauern)<A.laeufe:
                t.setUpModule()
                try:
                    e = unittest.TestResult()
                    Lauf().run(e)
                finally:
                    t.tearDownModule()
                for _, text in e.errors+e.failures:
                    print(text[-1500:])
                    return 2
        finally:
            for n in neben:
                n.kill()
            for n in neben:
                n.wait()
            d, x = sorted(dauern) or [0], sorted(einzeln) or [0]
            print(f"{len(dauern)} Läufe, {len(rot)} rot. 16 Käufe zusammen: Mitte {d[len(d)//2]:.2f} s, längste {d[-1]:.2f} s. "
                  f"Einzelne Anfrage: Mitte {x[len(x)//2]:.2f} s, längste {x[-1]:.2f} s, {len(x)} Anfragen für {len(dauern)*16} Käufe")
            k, s = sorted(kontozeit) or [0], sorted(stillstand) or [0]
            print(f"  Schreiben an der Kontendatei je Runde: Mitte {k[len(k)//2]:.2f} s, längste {k[-1]:.2f} s. Website steht am Stück: Mitte {s[len(s)//2]:.2f} s, längste {s[-1]:.2f} s")
            for q in rot[:12]:
                print("  rot im Lauf %d: %s nach %s s" % q)
            for q, n in fehler.most_common(8):
                print(f"  {n}× {q}")
    return 0


if __name__=="__main__":
    sys.exit(main())
