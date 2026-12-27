"""Startet Spielserver und Website auf diesem Rechner: python Website/start.py

Beide hören nur auf 127.0.0.1. Strg+C beendet beide, der Spielserver sichert vorher die Welt.
"""
import argparse
import asyncio
import contextlib
import logging
import secrets
import subprocess
import sys
import time
from pathlib import Path

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER))


def schluessel(ordner):
    ordner.mkdir(parents=True, exist_ok=True)
    f = ordner/"web.schluessel"
    if not f.exists():
        f.write_text(secrets.token_hex(32))
    return f


async def warte(welt, spiel, dauer=60):
    """Wartet, bis der Spielserver wirklich antwortet. False: Er ist beendet oder braucht zu lange."""
    from weltdienst import Ablehnung, Fern
    ende = time.monotonic()+dauer
    while time.monotonic()<ende and spiel.poll() is None:
        try:
            await welt.frage("lage")
            return True
        except Ablehnung:
            return True
        except Fern:
            await asyncio.sleep(.25)
    return False


async def lauf(p):
    import uvicorn
    from app import ADRESSE, baue
    f, stopp = schluessel(p.daten), p.daten/"stopp"
    stopp.unlink(missing_ok=True)
    spiel = None
    if not p.ohne_spielserver:
        with open(p.daten/"spielserver.log", "a", encoding="utf8") as log:
            spiel = subprocess.Popen([sys.executable, "-X", "utf8", "-B", str(HIER/"testdienst.py"), "--db", str(p.daten/"welt.db"), "--port", str(p.port+1), "--web", str(p.port+2),
                                      "--webschluessel", str(f), "--stopdatei", str(stopp)], cwd=HIER.parent/"Server", stdout=log, stderr=log,
                                     creationflags=getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0))
    try:
        app = baue(p.daten, p.port+2, f.read_bytes().strip(), ADRESSE, p.testbetrieb)
        if spiel:
            print("Der Spielserver startet.", flush=True)
            if not await warte(app.state.welt, spiel):
                print(f"Der Spielserver antwortet noch nicht. Die Website startet trotzdem. Näheres in {p.daten/'spielserver.log'}", flush=True)
        if p.testbetrieb:
            print("Testbetrieb: Bestätigungslinks stehen direkt auf der Seite.", flush=True)
        print(f"Website:     http://127.0.0.1:{p.port}\nSpielserver: ws://127.0.0.1:{p.port+1}\nDaten:       {p.daten}\nBeenden mit Strg+C.", flush=True)
        await uvicorn.Server(uvicorn.Config(app, host=ADRESSE, port=p.port, log_level="warning", server_header=False, proxy_headers=False)).serve()
    finally:
        if spiel and spiel.poll() is None:
            stopp.write_text("stopp")
            try:
                spiel.wait(20)
            except subprocess.TimeoutExpired:
                print("Der Spielserver hat sich nicht rechtzeitig beendet und läuft vielleicht noch. Siehe spielserver.log.")
        stopp.unlink(missing_ok=True)


if __name__=="__main__":
    a = argparse.ArgumentParser()
    a.add_argument("--daten", type=Path, default=HIER/"daten")
    a.add_argument("--port", type=int, default=28780)
    a.add_argument("--ohne-spielserver", action="store_true")
    a.add_argument("--testbetrieb", action="store_true", help="Bestätigungslinks auf der Seite zeigen, weil keine E-Mail verschickt wird")
    p = a.parse_args()
    p.daten = p.daten.resolve()
    logging.basicConfig(level=logging.WARNING, format="%(asctime)s %(name)s %(message)s")
    with contextlib.suppress(KeyboardInterrupt):
        asyncio.run(lauf(p))
