"""Füllt einen leeren Datenordner mit Testfiguren, Testkonten und einigen Angeboten.

python Website/testwelt.py            zwei Spielerkonten
python Website/testwelt.py --rollen   dazu Support, Moderation und Administration mit fertiger zweiter Stufe

Zufallskennwörter stehen danach in daten/testkonten.txt. Git ignoriert den Ordner.
"""
import argparse
import base64
import json
import secrets
import sys
from pathlib import Path
HIER = Path(__file__).resolve().parent
sys.path[:0] = [str(HIER), str(HIER.parent/"Server")]


def fuelle(ordner, rollen=False):
    from testdienst import karte_bereit
    karte_bereit()
    from dienst import spielregeln
    from webzugang import Webzugang
    from welt import Welt
    from konten import Konten, verschluesseln
    ordner = Path(ordner)
    if (ordner/"welt.db").exists():
        raise SystemExit("In diesem Ordner liegt schon eine Welt. Es wurde nichts geändert.")
    k = Konten(ordner)
    w = Welt(ordner/"welt.db", spielregeln)
    z = Webzugang(w, b"nur hier im Vorgang, ohne Leitung")
    ids, zeilen, tickets = {}, [], {}

    def ruf(aktion, konto, rolle=None, **f):
        r = z.tun(dict(aktion=aktion, konto=konto, rolle=rolle, kennung=secrets.token_urlsafe(16), felder=f))
        if not r["ok"]:
            raise RuntimeError(f"{aktion}: {r['grund']}")
        return r["daten"]

    def konto(name, rolle="spieler"):
        i, pw, mail = secrets.token_hex(16), secrets.token_urlsafe(15), f"{name}@aschflut.test"
        k.tu("INSERT INTO konto(id,mail,kennwort,bestaetigt,angelegt) VALUES(?,?,?,1,?)", i, mail, verschluesseln(pw), k.jetzt())
        zeile = dict(mail=mail, kennwort=pw, rolle=rolle)
        if rolle!="spieler":
            k.tu("INSERT INTO recht VALUES(?,?,?,'testwelt')", i, rolle, k.jetzt())
            g = secrets.token_bytes(20)
            k.tu("INSERT INTO zweitfaktor(konto,geheim,aktiv) VALUES(?,?,1)", i, k.tresor.encrypt(g))
            zeile["geheim"] = base64.b32encode(g).decode()
        zeilen.append(zeile); ids[name] = i
        return i

    eins, zwei = konto("spieler1"), konto("spieler2")
    if rollen:
        for n, r in (("support", "support"), ("moderation", "moderation"), ("leitung", "administration")):
            konto(n, r)
    figuren = {}
    for wem, name, klasse, form, volk, herkunft in ((eins, "Amelie", "magie", "w", 0, 1), (eins, "Bruna", "krieger", "w", 1, 3), (zwei, "Cassian", "bogen", "m", 2, 2),
                                                    (zwei, "Dorin", "krieger", "m", 1, 1)):
        h, tickets[name] = w.neu(dict(typ="beitritt", version=1, name=name, rolle=klasse, form=form, herkunft=herkunft))
        if hasattr(h, "gestalt"):
            h.gestalt = {**(h.gestalt or {}), "volk":volk}
        ruf("verbinden", wem, code=w.tun(h, dict(typ="webcode", nr=1)).split()[-1])
        figuren[name] = h.id
        w.weg(h)
    if rollen:  # Eine Dienstfigur mit leerer Tasche, damit sich die Verwaltung im Spiel ausprobieren lässt.
        h, tickets["Marlen"] = w.neu(dict(typ="beitritt", version=1, name="Marlen", rolle="magie", form="w", herkunft=3))
        ruf("verbinden", ids["moderation"], code=w.tun(h, dict(typ="webcode", nr=1)).split()[-1])
        figuren["Marlen"] = h.id
        w.weg(h)
        for ware, n in list(w.buch._konto(h.id).beutel.items()):
            ruf("raeumen", ids["moderation"], held=h.id, nach="lager", ware=ware, menge=n)
    leitung = secrets.token_hex(16)
    for name, gaben in (("Amelie", [("satz1_platz0", 2, 6), ("satz1_platz4", 1, 5)]), ("Bruna", [("satz0_platz2", 1, 4)]),
                        ("Cassian", [("satz2_platz3", 4, 10), ("satz3_platz1", 3, 8), ("satz0_platz3", 0, 2)]), ("Dorin", [("satz3_platz4", 2, 7)])):
        ruf("admin", leitung, "administration", was="korrektur", held=figuren[name], grund="Startbestand der Testwelt", gold=900)
        for v, g, s in gaben:
            ruf("admin", leitung, "administration", was="korrektur", held=figuren[name], grund="Startbestand der Testwelt", vorlage=v, guete=g, stufe=s)
    for wem, name in ((eins, "Amelie"), (eins, "Bruna"), (zwei, "Cassian"), (zwei, "Dorin")):
        for s in ruf("postfach", wem, held=figuren[name])["sendungen"][1 if name=="Amelie" else 0:]:
            if not s["abgeholt"] and (s["gold"] or s["stuecke"] or s["waren"]):
                ruf("holen", wem, held=figuren[name], sendung=s["id"], ziel="lager")
    for wem, name, preis, sofort in ((zwei, "Cassian", 120, 400), (zwei, "Dorin", 60, None), (eins, "Bruna", 25, 70)):
        st = ruf("figur", wem, held=figuren[name])["stuecke"]
        for i, s in enumerate(st[:2]):
            ruf("einstellen", wem, held=figuren[name], stueck=s["id"], quelle="lager", start=preis+i*35, sofort=sofort, stunden=24 if i else 48)
    ruf("einstellen", zwei, held=figuren["Dorin"], ware="holz", menge=6, quelle="tasche", start=12, sofort=30, stunden=12)
    offen = ruf("suche", eins, sort="preis")["angebote"]
    ruf("bieten", eins, auktion=next(a["id"] for a in offen if not a["eigen"] and a["stueck"]), betrag=95)
    ruf("senden", zwei, held=figuren["Cassian"], an="Amelie", betreff="Vom Ufer", text="Die Glocke klang heute anders. Hast du es auch gehört?")
    w.pause()
    (ordner/"testkonten.json").write_text(json.dumps(dict(konten=zeilen, figuren=figuren, tickets=tickets), indent=1), encoding="utf8")
    (ordner/"testkonten.txt").write_text("\n".join(f"{z_['rolle']}: {z_['mail']}  {z_['kennwort']}"+(f"  Code-App: {z_['geheim']}" if "geheim" in z_ else "") for z_ in zeilen)+"\n", encoding="utf8")
    return ids


if __name__=="__main__":
    a = argparse.ArgumentParser()
    a.add_argument("--daten", type=Path, default=HIER/"daten")
    a.add_argument("--rollen", action="store_true")
    p = a.parse_args()
    fuelle(p.daten, p.rollen)
    print("Fertig. Die Zugänge stehen in", p.daten/"testkonten.txt")
