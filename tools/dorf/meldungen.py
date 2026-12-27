"""Schreibt echte Servermeldungen eines Orts als Lager, Siedlung, Stadt und enge Stadt nach tools/dorf/*.json.

Futter für: --oberflaechenprobe --teil dorf --dorfdaten <dieser Ordner>. Aufruf: python -X utf8 -B tools/dorf/meldungen.py
"""
import json, pathlib, sys
hier = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(hier.parent.parent/"Server"))
import test_eigenes_dorf as t
import ortsregeln

d = t.Dorf("test_rechte")
d.setUp()
o, land = d.o, d.w.land

def schreibe(name):
    (hier/f"{name}.json").write_text(json.dumps(land.standort(o), ensure_ascii=False)+"\n", encoding="utf-8", newline="\n")

schreibe("lager")
d.siedlung()
d.dazu(d.d, d.e)
d.setze("brunnen", "hof")
d.tun(d.b, "heimbau", stil=1, dach=2, farbe=2)
d.laufen(40)
d.b.beutel.update(holz=20, stein=20)
d.tun(d.a, "ortRang", figur=d.b.id, rang="verwalter")
d.tun(d.a, "ortRang", figur=d.c.id, rang="bau")
for _ in range(3):
    while o.baustelle: d.laufen(5)
    if (land.heim(o, d.b.id) or {}).get("stufe", 3)<3: d.tun(d.b, "heimAusbau"); d.laufen(45)
while o.baustelle: d.laufen(5)
d.tun(d.a, "heimbau", stil=0, dach=0, farbe=4)
d.laufen(12)
schreibe("siedlung")
o.kasse.update(holz=60, stein=40, korn=90, gold=300)
while o.stufe<3 or not (o.zahl("imkerei") and o.zahl("gerberei") and o.kammer.get("leder")):
    d.laufen(180)
o.wechsel = dict(an=d.b.id, ab=d.w.zeit+5*86400*10**6)
schreibe("stadt")
print({b["bau"] for b in o.bauten}, len(o.bauten))
d.tearDown()

# Enger Ort: zu wenig Plätze, also zweite Stockwerke.
ortsregeln.PLAETZE = (0, 14, 14)
d = t.Dorf("test_rechte")
d.setUp()
o, land = d.o, d.w.land
d.siedlung()
d.setze("brunnen", "hof")
while o.stufe<3:
    d.laufen(180)
schreibe("enge_stadt")
print([(b["bau"], b.get("stufe", 1)) for b in o.bauten])
d.tearDown()
