"""Prüft Doku/Stimmen/rufliste.txt und gibt sie als TSV für Werkzeug/stimmen.py aus (datei, person, beschreibung, text).
Aufruf: python -X utf8 tools/dorfstimmen/rufliste.py [person ...]   (ohne Personen: alle)"""
import pathlib, sys

WURZEL = pathlib.Path(__file__).resolve().parents[2]
PFLICHT = "morgen tag abend regen freund kuehl fremd".split()
ANLAESSE = set(PFLICHT + "beruf reden gefahr hilfe mut sieg schmerz schaden beistand platz".split())


def lese():
    liste, person, stimme = [], None, None
    gesehen = {}
    for nr, zeile in enumerate((WURZEL / "Doku/Stimmen/rufliste.txt").read_text(encoding="utf-8").splitlines(), 1):
        zeile = zeile.strip()
        if not zeile or zeile[0] == "#":
            continue
        if zeile[0] == "[":
            person, stimme = zeile[1:-1], None
            assert person not in gesehen, f"Zeile {nr}: {person} doppelt"
            gesehen[person] = set()
            continue
        art, text = (x.strip() for x in zeile.split(":", 1))
        if art == "stimme":
            stimme = text
            continue
        assert stimme and art in ANLAESSE and art not in gesehen[person], f"Zeile {nr}: {art}"
        gesehen[person].add(art)
        for i, ruf in enumerate(text.split(" / ")):
            assert ruf and len(ruf.split()) <= 8, f"Zeile {nr}: Ruf leer oder zu lang: {ruf}"
            liste.append(dict(datei=f"{person}-{art}-{i}", person=person, anlass=art, stimme=stimme, text=ruf))
    for p, a in gesehen.items():
        assert not set(PFLICHT) - a, f"{p}: es fehlen {set(PFLICHT) - a}"
    return liste


if __name__ == "__main__":
    alle = lese()
    wahl = [x for x in alle if len(sys.argv) < 2 or x["person"] in sys.argv[1:]]
    print("datei", "person", "beschreibung", "text", sep="\t")
    for x in wahl:
        assert "\t" not in x["stimme"] + x["text"]
        print(x["datei"], x["person"], x["stimme"], x["text"], sep="\t")
    print(f"{len(wahl)} Rufe, {len({x['person'] for x in wahl})} Personen", file=sys.stderr)
