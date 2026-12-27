"""Eigene Gestalt einer Figur: Fassung, Grenzen und reservierte Namen.

Nur Aussehen. Kein Wert hier erreicht Reichweite, Trefferfläche, Tempo oder Handwerk
(kampf.py und welt.py lesen ihn nicht); extreme Regler geben also keinen Vorteil.
Die Grenzen entsprechen Spiel/Eigenfigur.cs und Spiel/Figurform.cs.
"""
import math

FASSUNG = 3
REGLER = 40
VOELKER = ("Mensch", "Zwerg", "Elf") # Stelle = Nummer im Spielstand; neue nur hinten, wie Menues/Erstellwahl.cs
AUSWAHL = {"haut":7, "haar":7, "auge":7, "frisur":4, "volk":len(VOELKER), "bart":4, "narbe":5, "tracht":8, "stimme":3,
           "zeichen":7, "zeichenton":5, "merkmal":4, "ohr":5, "stirn":4, "metall":4, "haltung":5}
AB_DREI = frozenset(("zeichen", "zeichenton", "merkmal", "ohr", "stirn", "metall", "haltung"))  # Spiel/Merkmale.cs
MASSE = {"sprossen":(0.,1.), "groesse":(-1.,1.), "stimmlage":(-1.,1.)}
RESERVIERT = frozenset(("seraphine", "lyra", "aurelia", "falk", "jorin", "bram", "system", "server", "admin",
                        "administrator", "aschflut", "moderator", "spielleitung"))


def reserviert(name):
    return name.lower().replace("ß", "ss") in RESERVIERT


def _zahl(v, lo, hi):
    if type(v) not in (int, float) or not math.isfinite(v) or not lo<=v<=hi:
        raise ValueError("Gestalt außerhalb der Grenzen.")
    return round(float(v), 3)


def lies(d):
    """Geprüfte Kopie oder None für die Vorlage. Wirft ValueError; unbekannte Felder werden abgelehnt."""
    if d is None:
        return None
    if type(d) is not dict or d.keys()-AUSWAHL.keys()-MASSE.keys()-{"version", "name", "form"}:
        raise ValueError("Unbekannte Angaben zur Gestalt.")
    v = d.get("version", 0)
    if type(v) is not int or not 0<=v<=FASSUNG:
        raise ValueError("Unbekannte Fassung der Gestalt.")
    if v==0:
        return None
    g = {"version":v}
    for k, n in AUSWAHL.items():
        w = d.get(k, 0)
        if type(w) is not int or not 0<=w<n:
            raise ValueError("Unbekannte Auswahl der Gestalt.")
        if w:
            g[k] = w
    for k, (lo, hi) in MASSE.items():
        w = _zahl(d.get(k, 0), lo, hi)
        if w:
            g[k] = w
    f = d.get("form") or []
    if type(f) is not list or len(f)>REGLER:
        raise ValueError("Zu viele Regler.")
    f = [_zahl(w, -1., 1.) for w in f]
    if any(f):
        g["form"] = f
    if v==1 and (g.keys()&{"volk", "bart", "narbe", "tracht", "stimme", "stimmlage", "form"}):
        raise ValueError("Fassung 1 kennt diese Angaben nicht.")
    if v<3 and g.keys()&AB_DREI:
        raise ValueError("Diese Angaben gibt es erst ab Fassung 3.")
    return g
