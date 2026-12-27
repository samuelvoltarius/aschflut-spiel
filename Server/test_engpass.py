"""Z86.2. Bewegungsfälle im RAM, zusätzlich reale LRU-Prüfung mit lokalem Kartenexport."""
import hashlib
from itertools import combinations
import math
from pathlib import Path
import random
import unittest
from unittest.mock import patch

KARTE=Path(__file__).with_name("welt.zip")
HASH = "1e2a8f053a1b5be410407befc758b6ee671c386bacbcf2ca46dc180d0c42d5a3"
from karte import Land
from orte import Landrecht
from welt import Welt
from weltraster import Weltraster, gebiet

X, MITTE, HALB = 15., 175.55, 3.15
GESPANN = (("tier", 41), ("wagen", 42))


def pruefe(ok, grund):
    if not ok:
        raise AssertionError(grund)


def karte_pruefen():
    if not KARTE.is_file():
        raise FileNotFoundError("Für die Kachelprobe wird der lokale Kartenexport 0.9.2 benötigt")
    pruefe(hashlib.sha256(KARTE.read_bytes()).hexdigest()==HASH, "Unerwartete Karte")


def regeln(w):
    # Dieselbe Begrenzung Landrecht -> Land.gehe wie in der Kopie.
    with patch("orte.Land", return_value=Land(Weltraster(KARTE))):
        w.land = Landrecht(w)


def entladen(w):
    # Nur die Kapazität herabsetzen. Der echte LRU-Algorithmus verdrängt 39:39.
    r = w.land.land.raster
    alt = ("k05", 39, 39)
    with patch("weltraster.KACHELSPEICHER", 851968):
        vorher = r.seite(alt)
        # Ein Treffer im Puffer würde trotz kleinerem Budget nichts verdrängen.
        neu = next(k for k in sorted(r.seiten) if k[0] == "k05" and k not in r.puffer)
        r.seite(neu)
        pruefe(list(r.puffer) == [neu] and r.bytes == len(r.puffer[neu]), "Kachel nicht entladen")
        pruefe(w.land.land.fuss(X, 178., True), "Wagenweg beim Neuladen verloren")
        pruefe(list(r.puffer) == [alt] and r.puffer[alt] == vorher and r.puffer[alt] is not vorher,
               "Keine echte Neuladung der unveränderten Geometrie")


def durchgang(w, a, richtung, b=None, versatz=0., kachel=False):
    # Das Setzen der Startaufstellung ist Testvorbereitung, der Lauf erfolgt über Welt.tun.
    a.x, a.z = X, MITTE - richtung * HALB
    if b:
        b.x, b.z = X, MITTE + richtung * (HALB + versatz)
    spur = []
    for i in range(14):
        if kachel and i == 6:
            entladen(w)
        for h, vor in ((a, richtung), (b, -richtung)):
            if h:
                w.tun(h, dict(typ="lauf", nr=h.nr+1, x=0, z=vor, blick=0 if vor < 0 else 180))
        w.tick(.1, w.heute + .1)
        pruefe(a.x == X and (not b or b.x == X), "Seitliches Ausweichen gesondert beurteilen")
        spur.append((a.z, b.z if b else None))
    if kachel:
        pruefe(("k05", 39, 39) in w.land.land.raster.puffer, "Kachel nicht neu geladen")
    return spur


def frei(w, a, richtung, phase):
    end = durchgang(w, a, richtung)[-1][0]
    pruefe(abs(end - (MITTE + richtung * HALB)) < 1e-6, "Unerwartete Sperre " + phase)
    print(f"  {phase} frei bis z={end:.2f} ({gebiet(X, end)})")


def belegung(w, a, b, richtung, phase, gespann=True, kachel=False):
    # Nur a und b haben Koordinaten. Der Tiervorlauf von 0,65 m aus Reisende.cs
    # ist ein Vergleichswert auf der Geraden, keine separate Serverposition.
    offset = .65 if gespann else 0.
    spur = durchgang(w, a, richtung, b, offset, kachel)
    if gespann:
        for art, nr in GESPANN:
            pruefe(w.verantwortung(art, nr) == (b.id, gebiet(b.x, b.z)), "Zuständigkeit fehlt")
    abstand = [richtung * (zb-za) for za, zb in spur]
    vorbei = min(abstand) <= 1e-6
    # Ohne separate Serverpose ist max(0,65 + 0,85, 1,35 + 0,85) die Hülle des Gespanns.
    mindest = .341 + (2.20 if gespann else .341)
    fehler = min(abstand) < mindest - 1e-8 or min(abstand) > mindest + .900001
    za, zb = spur[6]
    print(f"  {phase} nach 0,7 s z={za:.2f}/{zb:.2f}, " +
          (f"Tier rechnerisch {zb-richtung*offset:.2f}, " if gespann else "") +
          f"Seitenwechsel={vorbei}, kleinster Abstand={min(abstand):.3f}, Soll ab {mindest:.3f} m")
    return fehler


def probe(richtung):
    w = Welt(":memory:", regeln)
    try:
        land = w.land.land
        r = land.raster
        pruefe(not r.probe and [X,176.] in r.routen["bestand.markt2.stauvorort"], "Falsche Route")
        pruefe(all(land.fuss(X, 170+i*.05, breit) for i in range(221) for breit in (False,True)),
               "Statische Blockade auf der Mittellinie")
        pruefe(all(land.fuss(x/2,MITTE,True) == (27 <= x < 33) for x in range(25,36)),
               "Andere Engstelle als erwartet")
        a, ta = w.neu(dict(typ="beitritt", version=1, name="Laufprobe", rolle="bogen", form="w"))
        b, tb = w.neu(dict(typ="beitritt", version=1, name="Zugprobe", rolle="bogen", form="w"))
        print("Zunehmendes Karten-z" if richtung > 0 else "Abnehmendes Karten-z")
        w.weg(b)
        frei(w, a, richtung, "anfangs")
        b = w.neu(dict(typ="beitritt", version=1, ticket=tb))[0]
        fehler = int(belegung(w, a, b, richtung, "zwei Figuren", False))
        for art, nr in GESPANN:
            w.begleiten(b, art, nr)
        fehler += belegung(w, a, b, richtung, "mit Gespann")
        fehler += belegung(w, a, b, richtung, "mit Gespann und Kachelwechsel", kachel=True)
        a.x, a.z = X, MITTE - richtung*HALB
        b.x, b.z = X, MITTE + richtung*(HALB+.65)
        positionen = [(h.x, h.z) for h in (a, b)]
        sicherung = w.welt_sichern()
        w.pause()
        w = Welt(":memory:", regeln, sicherung)
        a, b = [w.neu(dict(typ="beitritt", version=1, ticket=t))[0] for t in (ta,tb)]
        pruefe([(h.x, h.z) for h in (a, b)] == positionen, "Startaufstellung nach Neuladen verändert")
        pruefe(len(w.reise(b)["begleitung"]) == 2, "Begleitung nicht eindeutig wiederhergestellt")
        fehler += belegung(w, a, b, richtung, "wieder geladenes Gespann")
        for art, nr in GESPANN:
            w.abspannen(b, art, nr)
        pruefe(not w.reise(b)["begleitung"], "Begleitung nicht gelöst")
        w.weg(b)
        frei(w, a, richtung, "nach Abspannen und Abgang")
        entladen(w)
        frei(w, a, richtung, "nach erneutem Kachelwechsel")
        # Nur ein isoliertes Prüfhindernis, kein genehmigter Bau auf der Straße.
        w.land.land.haus(dict(x=X,z=MITTE), "haus")
        ende = durchgang(w, a, richtung)[-1][0]
        pruefe(1.6-1e-6 <= richtung*(MITTE-ende) < 2.05, "Prüfhindernis falsch erkannt")
        entladen(w)
        neu = durchgang(w, a, richtung)[-1][0]
        pruefe(abs(ende-neu)<1e-6, "Prüfhindernis nach Kachelwechsel verändert")
        print(f"  Statisches Prüfhindernis hält bei z={ende:.2f}")
        return fehler
    finally:
        w.pause()


class KartenEngpass(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        if not KARTE.is_file():
            raise unittest.SkipTest("Für diese beiden Fälle bitte die lokale 0.9.2-Karte bereitstellen")
        karte_pruefen()

    def test_suedwaerts(self):
        self.assertEqual(probe(1),0)

    def test_nordwaerts(self):
        self.assertEqual(probe(-1),0)


class Abstand(unittest.TestCase):
    def setUp(self):
        # Alle Bewegungsprüfungen sind auch ohne den optionalen Kartenexport nutzbar.
        if KARTE.is_file():
            karte_pruefen()
            fach=regeln
        else:
            from test_rueckkehr import Karte
            def fach(w):
                with patch("orte.Land",return_value=Land(Karte())):
                    w.land=Landrecht(w)
        self.w = Welt(":memory:", fach)
        self.addCleanup(self.w.pause)
        self.a, self.b = self.neu(), self.neu()

    def neu(self):
        return self.w.neu(dict(typ="beitritt", version=1, name=f"Probe{len(self.w.held)}",
                               rolle="bogen", form="w"))[0]

    def laufen(self, h, z, x=0.):
        self.w.tun(h, dict(typ="lauf",nr=h.nr+1,x=x,z=z))

    def tick(self, dt=.1):
        self.w.tick(dt,self.w.heute+dt)

    def test_voller_start_und_erneuter_beitritt(self):
        # Auch hinter einer dicht belegten Stelle findet sich ein Platz. Niemand wird abgewiesen (O76).
        ring=[self.neu() for _ in range(7)]
        erste,_=self.w.neu(dict(typ="beitritt",version=1,name="Vorzug",rolle="bogen",form="w"))
        for q in self.w.held.values():
            if q is not erste:self.assertGreaterEqual(math.hypot(q.x-erste.x,q.z-erste.z),.682-1e-8)
        neu=dict(typ="beitritt",version=1,name="Nachzug",rolle="bogen",form="w")
        frei=ring.pop()
        self.w.weg(frei)
        h,_=self.w.neu(neu)
        self.assertAlmostEqual(h.x,frei.x)
        self.assertAlmostEqual(h.z,frei.z)
        for q in self.w.held.values():
            if q is not h:self.assertGreaterEqual(math.hypot(q.x-h.x,q.z-h.z),.682-1e-8)

    def test_schlusslicht_einer_reihe(self):
        leute = [self.a,self.b]+[self.neu() for _ in range(4)]
        for vor in (1,-1):
            for i,h in enumerate(leute):
                h.x,h.z = X, MITTE+vor*(i-2)*.682
                self.laufen(h,vor if i<len(leute)-1 else 0)
            vorher = [h.z for h in leute]
            self.tick()
            for h,z in zip(leute,vorher):self.assertAlmostEqual(h.z,z)
            self.laufen(leute[-1],vor)
            self.tick()
            for h,z in zip(leute,vorher):self.assertAlmostEqual(h.z,z+vor*.45)

    def test_ausweichen_und_nachruecken(self):
        for vor in (1,-1):
            for a,b in ((self.a,self.b),(self.b,self.a)):
                a.x=b.x=X
                a.z,b.z=MITTE,MITTE+vor*.682
                self.laufen(a,vor)
                self.laufen(b,0)
                self.tick()
                self.assertAlmostEqual(a.z,MITTE)
                self.laufen(b,vor)
                self.tick()
                self.assertAlmostEqual(a.z,MITTE+vor*.45)
                self.assertAlmostEqual(b.z,a.z+vor*.682)
                # Quer zur Spur ausweichen, eigentliche Spur sofort wieder nutzbar.
                self.laufen(b,0,1)
                self.tick(.2)
                self.assertAlmostEqual(b.x,X+.9)
                stand=a.z
                self.tick()
                self.assertAlmostEqual(a.z,stand+vor*.45)

    def test_entladen_abspannen_abgang(self):
        a,b = self.a,self.b
        for art,nr in GESPANN:self.w.begleiten(b,art,nr)
        a.x=b.x=X
        a.z,b.z=MITTE-2.,MITTE+1.
        self.laufen(a,1)
        self.tick(.3)
        self.assertAlmostEqual(b.z-a.z,2.541)
        if KARTE.is_file():entladen(self.w)
        self.tick()
        self.assertAlmostEqual(b.z-a.z,2.541)
        self.w.abspannen(b,"wagen",42)
        self.laufen(a,1)
        self.tick()
        self.assertAlmostEqual(b.z-a.z,2.541-.45)
        self.tick()
        self.assertAlmostEqual(b.z-a.z,1.841)
        self.w.abspannen(b,"tier",41)
        self.tick(.3)
        self.assertAlmostEqual(b.z-a.z,.682)
        stand = a.z
        self.w.weg(b)
        self.laufen(a,1)
        self.tick()
        self.assertAlmostEqual(a.z,stand+.45)

    def test_ausgeloggtes_gespann_blockiert_nicht(self):
        a,b = self.a,self.b
        a.x=b.x=X
        a.z,b.z=175.,177.541
        for art,nr in GESPANN:self.w.begleiten(b,art,nr)
        self.laufen(a,1)
        self.tick()
        self.assertAlmostEqual(a.z,175.)
        self.w.weg(b)
        self.tick()
        self.assertAlmostEqual(a.z,175.45)
        for art,nr in GESPANN:
            self.assertEqual(self.w.verantwortung(art,nr),(b.id,gebiet(b.x,b.z)))

    def test_freigabe_beim_ausweichen_des_gespanns(self):
        a,b=self.a,self.b
        for art,nr in GESPANN:self.w.begleiten(b,art,nr)
        for vor in (1,-1):
            a.x=b.x=X
            a.z,b.z=MITTE-vor*1.1, MITTE+vor*1.441
            self.laufen(a,vor)
            self.laufen(b,-vor)
            self.tick()
            self.assertAlmostEqual((b.z-a.z)*vor,2.541)
            alt=a.z,b.z
            if KARTE.is_file():entladen(self.w)
            self.laufen(b,vor)
            self.tick()
            self.assertAlmostEqual(a.z,alt[0]+vor*.45)
            self.assertAlmostEqual(b.z,alt[1]+vor*.45)

    def test_auftrag_ohne_zusaetzliche_sperre(self):
        a,b=self.a,self.b
        a.x=b.x=X
        a.z,b.z=MITTE-1,MITTE+1
        self.w.begleiten(b,"auftrag",31)
        self.laufen(a,1)
        self.laufen(b,-1)
        self.tick(.4)
        self.assertAlmostEqual(b.z-a.z,.682)

    def test_gestauter_takt_und_halbe_schritte(self):
        a,b=self.a,self.b
        def versuch(schritte):
            a.x=b.x=X
            a.z,b.z=174.,177.
            self.laufen(a,1)
            self.laufen(b,-1)
            for dt in schritte:self.tick(dt)
            return a.z,b.z
        referenz=versuch([.5])
        self.assertAlmostEqual(referenz[1]-referenz[0],.682)
        for folge in ([.1]*5,[.05]*10,[.02]*25):
            for a1,b1 in zip(versuch(folge),referenz):self.assertAlmostEqual(a1,b1)

    def test_kreuzung_trotz_freier_endpunkte(self):
        # Bei 0,65 m Querabstand sind beide Endpunkte frei, die Mitte wäre besetzt.
        a,b=self.a,self.b
        a.x,a.z=X-.225,MITTE
        b.x,b.z=X+.225,MITTE+.65
        self.laufen(a,0,1)
        self.laufen(b,0,-1)
        self.tick(.1)
        # Seit O155 gleiten sie aneinander vorbei, aber auf dem ganzen Weg nie näher als erlaubt.
        p=complex(-.45,-.65);d=complex(a.x-b.x,a.z-b.z)-p
        t=min(1.,max(0.,-(p/d).real)) if d else 0.
        self.assertGreaterEqual(abs(p+t*d),min(.682,abs(p))-1e-8)
        self.assertGreater(b.z-a.z,.65)

    def test_startueberlappung_loest_sich(self):
        a,b=self.a,self.b
        a.x=b.x=X
        a.z=b.z=MITTE
        self.laufen(a,-1)
        self.laufen(b,1)
        self.tick()
        self.assertAlmostEqual(b.z-a.z,.9)

    def test_zeitliche_abstaende_im_gedraenge(self):
        rng=random.Random(862)
        leute=[self.a,self.b]+[self.neu() for _ in range(7)]
        for _ in range(100):
            for i,h in enumerate(leute):
                h.x,h.z=14.26+.73*(i%3),173.+.73*(i//3)
                winkel=rng.random()*math.tau
                self.laufen(h,math.sin(winkel),math.cos(winkel))
            alt=[(h.x,h.z) for h in leute]
            self.tick()
            # Unabhängige Messung des engsten Punktes auf jedem relativen Schritt.
            for i,j in combinations(range(len(leute)),2):
                a,b=leute[i],leute[j]
                p=complex(*alt[i])-complex(*alt[j])
                d=complex(a.x-b.x,a.z-b.z)-p
                t=min(1.,max(0.,-(p/d).real)) if d else 0.
                self.assertGreaterEqual(abs(p+t*d),.682-1e-8)


if __name__ == "__main__":
    unittest.main()
