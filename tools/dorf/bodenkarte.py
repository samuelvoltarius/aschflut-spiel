"""Trägt die gemessene bodenkarte.bin (Spiel/Gehboden.cs, Lauf --sperrprobe) in eine Kopie der Serverkarte ein.

Aufruf: python -X utf8 -B tools/dorf/bodenkarte.py <alte welt.zip> <bodenkarte.bin> <neue welt.zip>
Die alte Datei bleibt unverändert, das Ziel darf noch nicht existieren.
"""
import hashlib, json, sys, zipfile
from pathlib import Path

N = 832

def main(alt, karte, neu):
    b = Path(karte).read_bytes()
    assert len(b) == N*N, "bodenkarte.bin hat die falsche Größe"
    with zipfile.ZipFile(alt) as q:
        kern, bau = bytearray(q.read("kern05.bin")), bytearray(q.read("kern05_bauverbot.bin"))
        frei = zu = 0
        for i, v in enumerate(b):
            if v == 1 and not kern[3*i] & 5:      # neu begehbar, kein Wasser: zu Fuß frei, aber kein Bauland
                kern[3*i] = kern[3*i] & ~8 | 1
                bau[i >> 3] |= 1 << (i & 7)
                frei += 1
            elif v == 2 and kern[3*i] & 1:        # Gerät füllt die ganze Zelle
                kern[3*i] &= ~3
                zu += 1
        meta = json.loads(q.read("index.json"))
        for name, inhalt in (("kern05.bin", kern), ("kern05_bauverbot.bin", bau)):
            meta["daten"][name] = [len(inhalt), hashlib.sha256(inhalt).hexdigest()]
        with zipfile.ZipFile(neu, "x") as z:
            for info in q.infolist():
                inhalt = {"kern05.bin": bytes(kern), "kern05_bauverbot.bin": bytes(bau)}.get(info.filename)
                if info.filename == "index.json":
                    inhalt = json.dumps(meta, sort_keys=True, separators=(",", ":")).encode()
                z.writestr(zipfile.ZipInfo(info.filename), q.read(info.filename) if inhalt is None else inhalt,
                           compress_type=zipfile.ZIP_DEFLATED, compresslevel=5)
    sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"Server"))
    from weltraster import Weltraster
    Weltraster(neu)                               # prüft Größen und Prüfsummen
    print(f"{frei} Zellen neu begehbar, {zu} Zellen durch Gerät versperrt: {neu}")

if __name__ == "__main__":
    main(*sys.argv[1:4])
