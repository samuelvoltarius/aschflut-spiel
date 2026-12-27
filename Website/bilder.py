"""Alle Schaubilder der Website an einer Stelle. Zum Austauschen genügen diese Datei und die Dateien unter statisch/.

Danach die Website neu starten: Die Adressen bekommen eine neue Kennung, kein Browser zeigt mehr das alte Bild.
Gegenstandsbilder liegen in statisch/gegenstand und heißen wie im Spiel (app.dingbild).
"""
from pathlib import Path

STATISCH = Path(__file__).resolve().parent/"statisch"


def _b(datei, breite, hoehe, alt=""):
    return dict(datei=datei, breite=breite, hoehe=hoehe, alt=alt)


# Kopfbild der Startseite, auch ganz oben auf der Seite „Welt“.
KOPF = _b("bild/flut.webp", 1440, 688, "Das Dorf in der Flutnacht: Laternen und Feuerschalen brennen, schwarzes Wasser steigt zwischen den Häusern")
# Bildfolge hinter dem Kopfbild, vom Scrollen geführt: 000.webp, 001.webp und so weiter, die Anzahl wird gezählt.
# Beides baut tools/website/kopffolge.py aus dem Vorspann.
# None: nur das Kopfbild, der Kopf ist dann genau einen Bildschirm hoch.
FOLGE = dict(breit="folge/breit", hoch="folge/hoch")
MARKT = _b("bild/markt-nacht.webp", 1440, 900)
SCHLUSS = _b("bild/glocke.webp", 1440, 688)
# Orte zu jeder Stunde: ein Bild je Ort und Zeit aus inhalte.ORTE und inhalte.ZEITEN.
ORT = "bild/{ort}-{zeit}.webp"
ORT_MASS = (1440, 900)

KLASSEN = {
    "magier":_b("bild/klasse-magier.webp", 600, 766, "Magierin in dunkler Rüstung mit leuchtendem Sternstab"),
    "bogen":_b("bild/klasse-bogen.webp", 600, 766, "Zwergin in blauem Mantel spannt den Mondbogen"),
    "krieger":_b("bild/klasse-krieger.webp", 600, 766, "Krieger im grünen Waffenrock mit Schwert und Schild"),
    # Studiobilder aus Pruefung/Bilder (klassen-K2 bis K6, Reihe „Neu“), zugeschnitten und getönt von tools/website/klassenbilder.py.
    "glockenhueter":_b("bild/klasse-glockenhueter.webp", 600, 766, "Grauhaariger Glockenhüter in goldenem Harnisch mit Glockenhammer und Handglocke"),
    "wildhueter":_b("bild/klasse-wildhueter.webp", 600, 766, "Grauhaariger Wildhüter in Leder und Fell mit Speer und Kräutertasche"),
    "flutrufer":_b("bild/klasse-flutrufer.webp", 600, 766, "Grauhaariger Flutrufer in blaugrünem Gewand mit Schöpfstab und Wasserschale"),
    "schattenklinge":_b("bild/klasse-schattenklinge.webp", 600, 766, "Grauhaarige Schattenklinge in dunkelviolettem Gewand mit Schal und zwei Dolchen"),
    "spielmann":_b("bild/klasse-spielmann.webp", 600, 766, "Grauhaariger Spielmann in weinrotem Wams mit Klinge und Laute auf dem Rücken"),
}
VOELKER = {
    "Menschen":_b("bild/kopf-mensch-w.webp", 320, 320, "Gesicht einer Frau, Mensch"),
    "Zwerge":_b("bild/kopf-zwerg-m.webp", 320, 320, "Gesicht eines Zwergs"),
    "Elfen":_b("bild/kopf-elf-m.webp", 320, 320, "Gesicht eines Elfen"),
}


def gesicht(f):
    """Beispielporträt nach Volk und Körperform. Das eigene Gesicht kennt nur das Spiel."""
    return f"bild/kopf-{(f['volk'] or 'Mensch').lower()}-{f['form']}.webp"


def folge():
    """{form: (Ordner, Anzahl)} oder None, wenn es keine vollständige Folge gibt."""
    if not FOLGE:
        return None
    r = {k:(o, len(list((STATISCH/o).glob("*.webp")))) for k, o in FOLGE.items()}
    return r if all(n>1 for _, n in r.values()) else None
