"""Verbindung zum Spielserver: signierte Anfragen über Loopback. Hier wird nichts entschieden und nichts gebucht."""
from __future__ import annotations
import asyncio
import hashlib
import hmac
import json
import secrets
import time


# So lange darf eine Antwort brauchen. Der Spielserver bucht der Reihe nach; wer gleichzeitig kauft, wartet auf die Käufe davor (O85).
# Für den Verbindungsaufbau gibt es keine eigene Frist: Sie lief auch ab, wenn die Website selbst gerade stand, und jede neue Anfrage
# verlängerte dann nur die Schlange. Ein toter Spielserver lehnt auf 127.0.0.1 sofort ab.
LESEN, BUCHEN = 10., 25.


class Fern(Exception):
    """Der Spielserver antwortet nicht."""


class Ablehnung(ValueError):
    """Begründete Ablehnung durch den Spielserver."""


class Weltdienst:
    def __init__(self, port, schluessel):
        self.port, self.schluessel = port, schluessel

    def _siegel(self, b):
        return hmac.new(self.schluessel, b, hashlib.sha256).hexdigest().encode()

    async def _einmal(self, d):
        d = dict(d, marke=secrets.token_hex(12), zeit=time.time())
        b = json.dumps(d, ensure_ascii=True, separators=(",", ":")).encode()
        if len(b)>450000:
            raise Ablehnung("Das ist zu viel Text auf einmal.")
        r, s = await asyncio.open_connection("127.0.0.1", self.port, limit=4*2**20)
        try:
            s.write(self._siegel(b)+b" "+b+b"\n")
            await s.drain()
            marke, _, inhalt = (await r.readline()).strip().partition(b" ")
            if not inhalt or not hmac.compare_digest(marke, self._siegel(inhalt)):
                raise ConnectionError
            a = json.loads(inhalt)
            if a["marke"]!=d["marke"]:
                raise ConnectionError
            return a
        finally:
            s.close()

    async def frage(self, aktion, konto=None, rolle=None, kennung=None, **felder):
        d = dict(aktion=aktion, konto=konto, rolle=rolle, kennung=kennung, felder=felder)
        try:
            # Auf eine stehende Verbindung wird gewartet und nicht noch einmal gefragt: Die erste Anfrage steht beim Spielserver
            # schon an, jede weitere verlängert nur die Schlange. Neu gefragt wird, wenn die Verbindung abreißt.
            async with asyncio.timeout(BUCHEN if kennung else LESEN):
                for versuch in range(2):
                    # Die Wiederholung ist gefahrlos: Dieselbe Kennung bucht der Spielserver nur einmal.
                    try:
                        a = await self._einmal(d)
                        break
                    except Ablehnung:
                        raise
                    except (OSError, ValueError):
                        if versuch:
                            raise
                        await asyncio.sleep(.2)
        except Ablehnung:
            raise
        except (OSError, ValueError):  # TimeoutError ist ein OSError.
            raise Fern from None
        if not a["ok"]:
            raise Ablehnung(a["grund"])
        return a["daten"]
