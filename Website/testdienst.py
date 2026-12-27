"""Spielserver mit der echten Karte, falls Server/welt.zip da ist. Sonst mit der flachen Prüfkarte der Servertests.

Die Prüfkarte reicht für Konten, Besitz, Post und Handel. Zum Spielen taugt sie nicht.
"""
import asyncio
import sys
from pathlib import Path

SERVER = Path(__file__).resolve().parent.parent/"Server"
if str(SERVER) not in sys.path:
    sys.path.insert(0, str(SERVER))


def karte_bereit():
    """True: echte Karte. False: Die Prüfkarte ist eingesetzt."""
    if (SERVER/"welt.zip").is_file():
        return True
    import karte
    import orte
    from test_weltzustand import RASTER
    orte.Land = lambda:karte.Land(RASTER)
    return False


if __name__=="__main__":
    print("Karte:", "welt.zip" if karte_bereit() else "flache Prüfkarte, welt.zip fehlt", flush=True)
    import dienst
    asyncio.run(dienst.haupt())
