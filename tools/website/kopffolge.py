"""Baut Bildfolge und Kopfbild der Startseite aus dem Vorspann des Spiels.

python -X utf8 -B tools/website/kopffolge.py VORSPANN.mp4      (Vorspann-Gerufene-stumm.mp4, 1440 x 900, 15 Bilder je Sekunde)

Die Folge beginnt im Dorf mit Laternen und Feuerschalen, das Wasser steigt, am Ende steht die Glocke. Braucht ffmpeg und Pillow.
Ersetzt statisch/folge/breit, statisch/folge/hoch und statisch/bild/flut.webp.
"""
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image

ZIEL = Path(__file__).resolve().parents[2]/"Website/statisch"
AB, BIS, RATE = 13.87, 27., 15
KINO = (0, 106, 1440, 794)                   # Bild ohne die schwarzen Balken und Untertitel
DORF, GLOCKE, WECHSEL = 785, 470, (21.2, 22.6)   # linker Rand des Handyausschnitts, dazwischen schwenkt er mit der Überblendung
KOPFZEIT = 14.4


def zeiten(dicht):
    """Dicht, solange das Wasser steigt, danach sparsamer."""
    t, r = AB, []
    while t<BIS:
        r.append(round(t*RATE)/RATE)
        t += (2 if t<16 else 3 if t<22.6 else 5)/RATE*dicht
    return r


def leeren(ordner):
    ordner.mkdir(parents=True, exist_ok=True)
    for p in ordner.glob("[0-9][0-9][0-9].webp"):
        p.unlink()


if __name__=="__main__":
    with tempfile.TemporaryDirectory() as tmp:
        subprocess.run(["ffmpeg", "-v", "error", "-threads", "2", "-ss", str(AB), "-i", sys.argv[1], "-t", str(BIS-AB+.2), tmp+"/%04d.png"], check=True)
        alle = sorted(Path(tmp).glob("*.png"))

        def bild(t):
            return Image.open(alle[min(len(alle)-1, round((t-AB)*RATE))]).convert("RGB").crop(KINO)
        for name, dicht in (("breit", 1), ("hoch", 1.6)):
            ordner = ZIEL/"folge"/name
            leeren(ordner)
            for n, t in enumerate(zeiten(dicht)):
                i = bild(t)
                if name=="breit":
                    i = i.resize((1280, 612), Image.LANCZOS)
                else:
                    a = min(1, max(0, (t-WECHSEL[0])/(WECHSEL[1]-WECHSEL[0])))
                    x = round(DORF+(GLOCKE-DORF)*a*a*(3-2*a))
                    i = i.crop((x, 0, x+480, 688))
                i.save(ordner/f"{n:03}.webp", quality=72 if name=="breit" else 78, method=6)
            print(name, n+1, "Bilder", sum(p.stat().st_size for p in ordner.glob("*.webp"))//1024, "kB")
        bild(KOPFZEIT).save(ZIEL/"bild/flut.webp", quality=80, method=6)
