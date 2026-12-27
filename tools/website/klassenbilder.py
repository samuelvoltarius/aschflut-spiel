"""Schneidet die Studiobilder der Klassen für die Website zu und tönt den hellen Studiogrund dunkel und warm.

python -X utf8 tools/website/klassenbilder.py ORDNER_MIT_BÖGEN [--probe BILD]
Schreibt nur Bilder, die noch fehlen.
Nimmt aus klassen-K2 bis K6 („…-vergleich.jpg“) die vordere Figur der Reihe „Neu“. Die Figur selbst bleibt, wie sie ist:
Eine Maske trennt sie vom Grund, nur der Grund wird verrechnet. Überflüssig, sobald es Aufnahmen aus dem Spiel gibt.
"""
import argparse
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

ZIEL = Path(__file__).resolve().parents[2]/"Website/statisch/bild"
KLASSEN = {"glockenhueter":"K2", "wildhueter":"K3", "flutrufer":"K4", "schattenklinge":"K5", "spielmann":"K6"}
KOPF = 30, 92, 215, 330          # in der Kachel: oben, unten, links, rechts bis zu den Brauen
KACHEL = 2, 884, 518, 1543        # links, oben, rechts, unten in einem Bogen von 2080 x 2230

# Dunkler Stoff vor dunklem Grund: Diese Rechtecke (oben, unten, links, rechts in der Kachel) gehören sicher zur Figur.
KERN = {"schattenklinge":((340, 400, 208, 326), (400, 450, 208, 338), (308, 330, 235, 306), (308, 348, 171, 207), (308, 342, 359, 386))}


def maske(b, kern=()):
    """1 an der Figur, 0 am Grund."""
    h, w = b.shape[:2]
    lab = cv2.cvtColor(b, cv2.COLOR_RGB2LAB).astype(np.float32)
    # Der Grund ist glatt: je Zeile zwischen linkem und rechtem Rand gemittelt. Was davon abweicht, ist Figur.
    li, re = np.median(lab[:, 2:40], 1), np.median(lab[:, -40:-2], 1)
    t = np.linspace(0, 1, w)[None, :, None]
    grund = li[:, None]*(1-t)+re[:, None]*t
    fern = np.linalg.norm(lab-grund, axis=2)
    # Die Kante zwischen Wand und Boden läuft leicht schräg: Dort zählt der ähnlichste Grund einige Zeilen darüber oder darunter.
    kante = int(np.argmax(np.abs(np.diff(li[:, 0]))))
    zone = slice(kante-26, kante+26)
    fern[zone] = np.min([np.linalg.norm(lab[zone]-np.roll(grund, s, 0)[zone], axis=2) for s in range(-26, 27, 2)], axis=0)
    m = np.full((h, w), cv2.GC_PR_BGD, np.uint8)
    m[fern>14] = cv2.GC_PR_FGD
    m[fern>45] = cv2.GC_FGD
    m[fern<4] = cv2.GC_BGD
    m[:, :60] = m[:, -40:] = cv2.GC_BGD
    for oben, unten, links, rechts in kern:
        m[oben:unten, links:rechts] = cv2.GC_FGD
    cv2.grabCut(cv2.cvtColor(b, cv2.COLOR_RGB2BGR), m, None, np.zeros((1, 65)), np.zeros((1, 65)), 6, cv2.GC_INIT_WITH_MASK)
    f = np.isin(m, (cv2.GC_FGD, cv2.GC_PR_FGD)).astype(np.uint8)
    n, teile, werte, _ = cv2.connectedComponentsWithStats(f, connectivity=8)
    f = np.isin(teile, [i for i in range(1, n) if werte[i, cv2.CC_STAT_AREA]>400]).astype(np.uint8)
    loch, teile, werte, _ = cv2.connectedComponentsWithStats(1-f, connectivity=4)
    for i in range(1, loch):      # kleine Löcher in der Figur schließen
        if werte[i, cv2.CC_STAT_AREA]<60:
            f[teile==i] = 1
    luecke = slice(148, 168), slice(296, 326)      # Beim Glockenhüter schaut hinter dem Kragen Wand hindurch.
    f[luecke][lab[luecke][..., 0]>150] = 0
    return f


def schaedel(masken):
    """Graues Haar vor grauer Wand. Alle Bögen zeigen denselben Kopf an derselben Stelle: Es gilt die gemeinsame runde Hülle."""
    y0, y1, x0, x1 = KOPF
    kopf = np.max([f[y0:y1, x0:x1] for f in masken], axis=0)
    cv2.fillConvexPoly(kopf, cv2.convexHull(cv2.findNonZero(kopf)), 1)
    for f in masken:
        f[y0:y1, x0:x1] = kopf


def toenen(b, f):
    m = cv2.GaussianBlur(f.astype(np.float32), (0, 0), .8)
    h, w = b.shape[:2]
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    hell = b.astype(np.float32).mean(2, keepdims=True)/255
    # Glut von unten links, zum Rand hin dunkler. Der Schatten am Boden bleibt über die Helligkeit erhalten.
    schein = np.exp(-(((x/w-.5)/.55)**2+((y/h-.62)/.5)**2))[..., None]
    grund = (.25+.75*hell)*(np.array([26, 19, 17], np.float32)+schein*np.array([74, 45, 29], np.float32))
    return np.clip(b*m[..., None]+grund*(1-m[..., None]), 0, 255).astype(np.uint8)


def haupt():
    a = argparse.ArgumentParser()
    a.add_argument("ordner", type=Path)
    a.add_argument("--probe", type=Path)
    p = a.parse_args()
    boegen, reihe = [], []
    for name, k in KLASSEN.items():
        bogen = Image.open(p.ordner/f"klassen-{k}-{name}-vergleich.jpg").convert("RGB")
        assert bogen.size==(2080, 2230), bogen.size
        boegen.append(np.asarray(bogen.crop(KACHEL)))
    masken = [maske(b, KERN.get(n, ())) for n, b in zip(KLASSEN, boegen)]
    schaedel(masken)
    for name, b, m in zip(KLASSEN, boegen, masken):
        bild = Image.fromarray(toenen(b, m)).resize((600, 766), Image.LANCZOS)
        reihe.append(bild)
        datei = ZIEL/f"klasse-{name}.webp"
        if not p.probe and not datei.exists():
            bild.save(datei, quality=86, method=6)
    if p.probe:
        n = Image.new("RGB", (600*len(reihe), 766))
        for i, b in enumerate(reihe):
            n.paste(b, (i*600, 0))
        n.save(p.probe)


if __name__=="__main__":
    haupt()
