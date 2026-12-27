"""Klassenwege: Tafel wie im Spiel, Wahl, Wirkung, Missbrauch, Gleichzeitigkeit. Aufruf im Ordner Server: python -B -m unittest test_wege"""
import json
import pathlib
import re
import tempfile
import unittest
from dataclasses import replace
from unittest.mock import patch

import klassen
import wege
from kern import GEGNER_AB, START, Halt, Held
from klassen import KLASSEN, KRAFT
from test_besitz import alles
from test_freunde import NAMEN, verbunden
from welt import Welt

SPIEL = pathlib.Path(__file__).resolve().parent.parent/"Spiel"


class Tafel(unittest.TestCase):
    """Server und Spiel nennen dieselben Zahlen."""
    @staticmethod
    def felder(s):
        r = {}
        for name, wert in re.findall(r"(\w+)=(true|[\d.]+f?|\.\d+f?)", s):
            r[name.lower()] = True if wert=="true" else float(wert.rstrip("f"))
        return r

    # Der Server weicht hier mit Absicht vom Einzelspiel ab (O137): Spiel -> Server
    NUR_SERVER = (("dein Tier an. Ein ahnungsloser", "dein Tier an. Einen Wächter hält dein Tier nur 1 s, danach greift er dich an. Ein ahnungsloser"),
                  ("8 m greifen 4 s lang dich und dein Tier an.", "8 m greifen 4 s lang dich und dein Tier an. Einen Wächter hält dein Tier nur 1 s."), ("12 m um 10 % des Lebens", "12 m um 3 % des Lebens"))

    def amserver(self, text):
        for spiel, server in self.NUR_SERVER:
            text = text.replace(spiel, server)
        return text

    def kunst(self, q, m):
        name, text, fokus, pause, weite, freund, mehr = m
        self.assertEqual((q.name, q.text, q.fokus, q.pause, q.weite, q.freund),
                         (name, self.amserver(text), float(fokus.rstrip("f")), float(pause.rstrip("f")), float(weite.rstrip("f")), bool(freund)))
        f = self.felder(mehr)
        self.assertEqual({k:getattr(q, k) for k in ("bloesse", "schwaeche", "macht", "beistand", "fokus2", "dauer")},
                         {k:f.get(k, 0.) for k in ("bloesse", "schwaeche", "macht", "beistand", "fokus2", "dauer")}, name)

    KUNST = r'new Rollenkunst\("([^"]+)",("[^"]+"|\w+),([\d.f]+),([\d.f]+),([\d.f]+)(,true)?\)(?:\{([^}]*)\})?'

    def test_wege_wie_im_spiel(self):
        s = (SPIEL/"Klassenwege.cs").read_text(encoding="utf-8")
        tafel = s[s.index("Grundklassen={"):s.index("Alle=Bauen()")]
        arten = re.split(r'new Klassenart\(', tafel)[1:]
        grund = [k for k in KLASSEN.values() if k.kennung not in self.eigene_datei()]
        self.assertEqual([re.match(r'"(\w+)",Rolle\.(\w+)', a).groups() for a in arten], [(k.kennung, k.grundrolle) for k in grund])
        for a, k in zip(arten, grund):
            wege = re.split(r'new Klassenweg\(', a)[1:]
            self.assertEqual(len(wege), len(k.wege))
            for x, w in zip(wege, k.wege):
                kopf = re.match(r'(\d+),"([^"]+)",Rolle\.(\w+),"([^"]+)"\)', x)
                self.assertEqual((int(kopf[1]), kopf[2], kopf[3], kopf[4]), (w.reihe, w.name, w.rolle, w.text))
                f = self.felder(x[kopf.end():].split("Kuenste")[0])
                neutral = klassen.OHNE
                for n in ("grund", "schutz", "frostkraft", "frostdauer", "ruf", "huellenheilung", "banner", "spur", "falle", "vorstoss", "fernblick"):
                    self.assertEqual(getattr(w, n), f.get(n, getattr(neutral, n)), (w.name, n))
                eigen = [tuple(t.strip('"') for t in m) for m in re.findall(self.KUNST, x)]
                self.assertEqual(len(eigen), len(w.kuenste))
                for q, m in zip(w.kuenste, eigen):
                    self.kunst(q, m)

    # Im Spiel fertig, am Server noch nicht gebaut. Wer eine Klasse am Server baut, streicht sie hier und vergleicht ihre Zahlen.
    NOCH_NICHT_GEBAUT = {}

    @staticmethod
    def eigene_datei():
        """Klassen mit eigener Datei, {Kennung: im Spiel fertig}."""
        s = (SPIEL/"Klassenwege.cs").read_text(encoding="utf-8")
        plaetze = re.findall(r'a=new Klassenart\("(\w+)",[^;]*;(\w+)\(ref a\);', s)
        quellen = "".join(re.sub(r"//.*", "", q.read_text(encoding="utf-8")) for q in SPIEL.glob("*.cs"))
        return {kennung:bool(re.search(rf"partial void {name}\(ref Klassenart a\)\s*\{{", quellen)) for kennung, name in plaetze}

    def test_keine_fertige_klasse_fehlt_still(self):
        eigen = self.eigene_datei()
        self.assertGreaterEqual(set(eigen), set(self.NOCH_NICHT_GEBAUT))
        self.assertEqual({k for k, fertig in eigen.items() if fertig}-set(KLASSEN), set(self.NOCH_NICHT_GEBAUT))
        self.assertEqual({k for k, fertig in eigen.items() if not fertig}&set(KLASSEN), set())

    def test_rollenkuenste_wie_im_spiel(self):
        s = (SPIEL/"Rollen.cs").read_text(encoding="utf-8")
        texte = {n:re.search(rf'{n}="([^"]+)"', s)[1] for n in ("hilf", "ruhig")}
        alle = re.findall(self.KUNST, s[s.index("Kunst={"):s.index("public partial class Fahrt")])
        self.assertEqual(len(alle), 24)
        for i, m in enumerate(alle):
            m = (m[0], texte.get(m[1], m[1].strip('"')), *m[2:])
            self.kunst(klassen.KUNST[klassen.ROLLEN[i//4]][i%4], m)

    def test_klassenkuenste_heissen_wie_im_spiel(self):
        s = (SPIEL/"Klassenkunst.cs").read_text(encoding="utf-8")
        for feld, wert in (("KlassenKunstNamen", "name"), ("KlassenKunstTexte", "text")):
            teil = s[s.index(feld+"={"):]
            self.assertEqual(re.findall(r'"([^"]+)"', teil[:teil.index("};")]), [getattr(q, wert) for k in KLASSEN.values() if k.kennung not in self.eigene_datei() for q in k.kuenste])
        buch = json.loads((SPIEL.parent/"StreamingAssets/Spielraum/Buch.json").read_text(encoding="utf-8"))["spells"][2:6]
        self.assertEqual([(q["cost"], q["cd"]) for q in buch], list(zip(klassen.KUNSTFOKUS, klassen.KUNSTPAUSE)))

    def test_flutrufer_wie_im_spiel(self):
        s = (SPIEL/"Flutrufer.cs").read_text(encoding="utf-8")
        k = KLASSEN["flutrufer"]
        z = {n:float(w.rstrip("f")) for n, w in re.findall(r"[ ,](\w+)=(-?[\d.]+f?)(?=[,;])", s)}
        liste = lambda n:[float(x.rstrip("f")) for x in re.search(n+r"=\{([-\d.,f]+)\}", s)[1].split(",")]
        texte = lambda n:re.findall(r'"([^"]+)"', re.search(n+r"=\{(.*?)\};", s, re.S)[1])
        q = k.stand
        self.assertEqual((q.ruhe, q.tief, q.hoch, q.ruecklauf, list(q.hub[1:]), q.kraft_tief, q.kraft_hoch, q.weite_hoch, list(q.lagen)),
                         (z["Ruhe"], z["Ebbe"], z["Flut"], z["Ruecklauf"], liste("Hub")[1:], z["EbbeKraft"], z["FlutKraft"], z["FlutWeite"], texte("Lagename")))
        self.assertEqual(q.hub[0], round(liste("Hub")[0]*k.pause/z["Grundtakt"]))  # je Sekunde gleich viel
        self.assertIn(f'Kraftname="{q.name}"', s)
        self.assertIn(f'Krafttext=>"{q.text}"', s)
        self.assertIn(f'Name="{k.name}",Waffe="{k.startteile[1]}"', s)
        namen, saetze = texte("Kunstname"), texte("Kunsttext")
        self.assertEqual([k.faehigkeit["name"], *(x.name for x in k.kuenste)], namen[1:])
        self.assertEqual([x.text for x in k.kuenste], saetze[2:])
        strudel, sturz, mantel, spring = k.kuenste
        zug = lambda x:[(round(t-.3, 3), kraft) for t, kraft, _ in x.stoesse]  # .3 s Ansatz
        self.assertEqual((zug(strudel), strudel.bremse), ([(0, z["Strudelkraft"])], z["StrudelBremse"]))
        self.assertEqual((zug(sturz), sturz.radius), ([(z["WelleNach"], z["Wellenkraft"]), (round(z["WelleNach"]+z["RueckNach"], 3), z["Rueckkraft"])], z["Wellenweite"]))
        self.assertEqual(mantel.schutz, z["Mantel"])
        self.assertEqual((zug(spring), spring.radius), ([(round(.06+z["SpringTakt"]*j, 3), z["Springkraft"]) for j in range(4)], z["Springweite"]))
        self.assertEqual([x[2] for x in spring.stoesse], [round(.55+.45*j/3, 3) for j in range(4)])
        self.assertEqual((k.schwall, k.trefferfokus, k.faehigkeit["schaden"], k.faehigkeit["durch"], k.faehigkeit["langsam"]),
                         (z["Schwallkraft"]/z["Grundkraft"], z["GrundFokus"], round(z["Stroemung"]*KRAFT), z["StroemungBreite"], z["StroemungBremse"]))
        self.assertEqual(q.grosse, (z["Trocken"], z["Brandung"]))
        # Je Sekunde zum Magier wie im Spiel: Sternenfunke 1,206 Kraft alle ,396 s (Magie.cs).
        m = KLASSEN["magie"]
        spiel = (2*z["Grundkraft"]+z["Schwallkraft"])/3/z["Grundtakt"]/(1.206/.396)
        self.assertAlmostEqual(k.schaden*(2+k.schwall)/3/k.pause/(m.schaden/m.pause), spiel, delta=.02)
        self.assertEqual((klassen.BECKEN, klassen.UEBERLAUFWEITE, klassen.NASSDAUER),
                         (dict(radius=z["Beckenweite"], dauer=z["Beckendauer"], heilung=z["Beckenheilung"]), z["UeberlaufWeite"], z["Nassdauer"]))
        self.assertEqual(klassen.WECHSEL, dict(macht=z["WechselMacht"], schwaeche=z["WechselSchwaeche"], dauer=z["WechselDauer"], weite=z["WechselWeite"]))
        quell, sturzflut, gezeiten = k.wege
        self.assertEqual((quell.kraft, quell.heilkraft, quell.ueberlauf, quell.rollenhub),
                         (z["QuellSchaden"], z["QuellHeilung"], z["Ueberlauf"], (z["HeilHub"], z["SchutzHub"], 0, 0)))
        self.assertEqual((sturzflut.kraft_hoch, sturzflut.nass), (z["FlutKraftSturz"], z["Naesse"]))
        self.assertEqual(gezeiten.rollenhub, (-z["GruppenHub"], z["GruppenHub"], z["GruppenHub"], 0))
        # Wege, ihre Texte und Rollenkünste
        koepfe = re.findall(r'new Klassenweg\((\d),"(\w+)",Rolle\.(\w+),Wegtext\[(\d)\]\)\{([^}]*)\}', s)
        self.assertEqual([(int(r), n, x, texte("Wegtext")[int(t)]) for r, n, x, t, _ in koepfe], [(w.reihe, w.name, w.rolle, w.text) for w in k.wege])
        self.assertEqual([self.felder(m).get("grund", 1.) for *_, m in koepfe], [w.grund for w in k.wege])
        hilf = re.search(r'const string hilf="([^"]+)"', s)[1]
        alle = re.findall(self.KUNST, s[s.index("Rollenkuenste(int weg)"):s.index("Baumnamen={")])
        self.assertEqual(len(alle), 12)
        for i, m in enumerate(alle):
            self.kunst(k.wege[i//4].kuenste[i%4], (m[0], hilf if m[1]=="hilf" else m[1].strip('"'), *m[2:]))

    def test_glockenhueter_wie_im_spiel(self):
        s = (SPIEL/"Glockenhueter.cs").read_text(encoding="utf-8")
        k = KLASSEN["glockenhueter"]
        z = {n:float(w.rstrip("f")) for n, w in re.findall(r"[ ,](\w+)=(-?[\d.]+f?)(?=[,;])", s)}
        texte = lambda n:re.findall(r'"([^"]+)"', re.search(n+r"=\{(.*?)\};", s, re.S)[1])
        q = k.stand
        self.assertEqual((q.ruhe, q.tief, q.hoch, q.ruecklauf, list(q.lagen), set(q.hub)), (0, z["Anklang"], z["Vollklang"], z["Verklingen"], texte("Lagename"), {0.}))
        je = k.pause/z["Grundtakt"]  # je Sekunde gleich viel Klang
        self.assertEqual(q.sammelt, dict(treffer=round(z["KlangTreffer"]*je), dritter=round(z["KlangDritter"]*je), faehigkeit=z["KlangHandglocke"],
                                         block=z["KlangBlock"], heilung=z["KlangHeilung"]))
        self.assertIn(f'Kraftname="{q.name}"', s)
        self.assertIn(f'Krafttext=>"{q.text}"', s)
        self.assertIn(f'Name="{k.name}",Waffe="{k.startteile[1]}"', s)
        self.assertEqual([k.faehigkeit["name"], *(x.name for x in k.kuenste)], texte("Kunstname")[1:])
        self.assertEqual([x.text for x in k.kuenste], texte("Kunsttext")[2:])
        self.assertEqual((k.faehigkeit["schaden"], k.faehigkeit["faecher"], k.faehigkeit["langsam"], k.faehigkeit["schirm"]),
                         (round(z["Handkraft"]*KRAFT), (z["Handweite"], z["Handbogen"]), z["Handbremse"], (z["Handschirm"], .3, 1.67)))
        schlag, fall, wand, sturm = k.kuenste
        zug = lambda x:[(round(t-.3, 3), kraft) for t, kraft, _ in x.stoesse]  # .3 s Ansatz
        self.assertEqual((zug(schlag), zug(fall), fall.radius, fall.griff, wand.schutz),
                         ([(0, z["Schlagkraft"])], [(0, z["Hammerkraft"])], z["Hammerweite"], z["Hammergriff"], z["Wand"]))
        self.assertEqual(zug(sturm), [(round(.02+z["SturmTakt"]*j, 3), z["Sturmkraft"]) for j in range(int(z["Sturmringe"]))])
        self.assertEqual([round(x[2]*sturm.radius, 3) for x in sturm.stoesse], [round(z["Sturmweite"]*(1+.3*j), 3) for j in range(3)])
        weit, ende = z["NachhallWeite"], .3+z["SturmTakt"]*2
        for x, soll in ((schlag, (.3, schlag.radius*weit, z["Schlagkraft"])), (fall, (.3, z["Hammerweite"]*weit, z["Hammerkraft"])),
                        (wand, (0, 2.8, 1.6)), (sturm, (ende, z["Sturmweite"]*1.6, z["Sturmkraft"]*1.9))):
            for a, b in zip(x.hall, soll): self.assertAlmostEqual(a, b, 6, x.name)
        self.assertEqual(wand.schirm[0], z["NachhallWand"])
        self.assertEqual(klassen.HALL, dict(nach=z["NachhallNach"], kraft=z["NachhallKraft"], weite=z["SegenWeite"], dauer=3, hass=z["BollwerkHass"],
                                            stufen=z["LaeuterungHoechst"], laeuterung=z["LaeuterungDauer"]))
        bollwerk, segen, rein = k.wege
        self.assertEqual((bollwerk.hallschirm, bollwerk.block), ((z["BollwerkSchirm"], z["BollwerkHoechst"]), z["KlangBlockBollwerk"]))
        self.assertEqual((segen.hallheilung, segen.heilkraft, segen.nachheilung), (z["SegenHeilung"], z["SegenHeilkraft"], z["SegenNachheilung"]))
        self.assertEqual((rein.hallkraft, rein.laeutert), (z["LaeuterungNachhall"], z["LaeuterungStufe"]))
        # Je Sekunde zum Krieger wie im Spiel: 1,844, 1,844 und 2,668 Kraft alle ,508 s (Magie.cs).
        m = KLASSEN["krieger"]
        spiel = (2*z["Grundkraft"]+z["Drittkraft"])/3/z["Grundtakt"]/((2*1.844+2.668)/3/.508)
        self.assertAlmostEqual(k.schaden*(2+k.schwall)/3/k.pause/(m.schaden/m.pause), spiel, delta=.02)
        self.assertEqual(k.schwall, z["Drittkraft"]/z["Grundkraft"])
        koepfe = re.findall(r'new Klassenweg\((\d),"(\w+)",Rolle\.(\w+),Wegtext\[(\d)\]\)\{([^}]*)\}', s)
        self.assertEqual([(int(r), n, x, texte("Wegtext")[int(t)]) for r, n, x, t, _ in koepfe], [(w.reihe, w.name, w.rolle, w.text) for w in k.wege])
        f = [self.felder(m) for *_, m in koepfe]
        self.assertEqual([(x.get("grund", 1.), x.get("schutz", 1.)) for x in f], [(w.grund, w.schutz) for w in k.wege])
        hilf = re.search(r'const string hilf="([^"]+)"', s)[1]
        alle = re.findall(self.KUNST, s[s.index("Rollenkuenste(int weg)"):s.index("Baumnamen={")])
        self.assertEqual(len(alle), 12)
        for i, m in enumerate(alle):
            self.kunst(k.wege[i//4].kuenste[i%4], (m[0], hilf if m[1]=="hilf" else m[1].strip('"'), *m[2:]))

    def test_spielmann_wie_im_spiel(self):
        s = (SPIEL/"Spielmann.cs").read_text(encoding="utf-8")
        regeln = (SPIEL/"SpielmannKuenste.cs").read_text(encoding="utf-8")
        k = KLASSEN["spielmann"]
        z = {n:float(w.rstrip("f")) for n, w in re.findall(r"[ ,](\w+)=(-?[\d.]+f?)(?=[,;])", s)}
        texte = lambda n:re.findall(r'"([^"]+)"', re.search(n+r"=\{(.*?)\};", s, re.S)[1])
        q = k.stand
        self.assertEqual((q.ruhe, q.tief, q.hoch, q.ruecklauf, q.sinken, list(q.lagen), set(q.hub)),
                         (0, z["Refrain"], z["Tusch"], z["SinkenRuhe"], (z["Sinken"], z["SinkenOben"]), texte("Lagename"), {0.}))
        self.assertEqual((q.schlag, q.fenster, q.kraft_schlag), (z["Schlag"], z["Fenster"], z["ImTaktKraft"]))
        je = k.pause/z["Grundtakt"]  # je Sekunde gleich viel Takt
        self.assertEqual(q.sammelt, dict(treffer=round(z["TaktTreffer"]*je, 1), dritter=round(z["TaktDritter"]*je, 1), kunst=z["TaktKunst"],
                                         getroffen=z["TaktGetroffen"], heilung=z["TaktHeilung"]))
        self.assertIn(f'Kraftname="{q.name}"', s)
        self.assertIn(f'Krafttext=>"{q.text}"', s)
        self.assertIn(f'Name="{k.name}",Waffe="{k.startteile[1]}"', s)
        self.assertEqual([k.faehigkeit["name"], *(x.name for x in k.kuenste)], texte("Kunstname")[1:])
        self.assertEqual([x.text for x in k.kuenste], texte("Kunsttext")[2:])
        self.assertEqual((k.faehigkeit["schaden"], k.faehigkeit["faecher"], k.faehigkeit["langsam"], k.faehigkeit["schirm"]),
                         (round(z["Tonkraft"]*KRAFT), (z["Tonweite"], z["Tonbogen"]), z["Tonbremse"], (z["Tonschild"], .3, 1.67)))
        tanz, stoss, weise, finale = k.kuenste
        zug = lambda x:[(round(t-.3, 3), kraft) for t, kraft, _ in x.stoesse]  # .3 s Ansatz
        self.assertEqual((zug(tanz), zug(stoss), stoss.radius, stoss.griff, weise.schutz),
                         ([(0, z["Wirbelkraft"])], [(0, z["Stosskraft"])], z["Stossweite"], z["Stossgriff"], z["Weise"]))
        self.assertIn(f"m.starr=Max(m.starr,kunst==3?{stoss.fest:g}f:{tanz.fest:g}f)".replace("0.", "."), regeln)
        self.assertEqual(zug(finale), [(round(.02+z["Schlag"]/3*j, 3), z["Finalkraft"]) for j in range(int(z["Finalringe"]))])
        self.assertEqual([round(x[2]*finale.radius, 3) for x in finale.stoesse], [round(z["Finalweite"]*(1+.3*j), 3) for j in range(3)])
        geber, trost, klinge = k.wege
        self.assertEqual(geber.schlagmacht, (z["GeberWeite"], z["GeberDauer"], z["GeberMacht"], z["GeberTusch"]))
        self.assertEqual((trost.schlagheilung, trost.heilkraft), ((z["TrostWeite"], z["TrostHeilung"], z["TrostTusch"]), z["TrostHeilkraft"]))
        self.assertEqual(klinge.schlaghieb, (z["TanzWeite"], z["TanzKraft"], z["TanzTusch"]))
        # Je Sekunde zum Krieger wie im Spiel: 1,844, 1,844 und 2,668 Kraft alle ,508 s (Magie.cs).
        m = KLASSEN["krieger"]
        spiel = (2*z["Grundkraft"]+z["Drittkraft"])/3/z["Grundtakt"]/((2*1.844+2.668)/3/.508)
        self.assertAlmostEqual(k.schaden*(2+k.schwall)/3/k.pause/(m.schaden/m.pause), spiel, delta=.02)
        self.assertEqual(k.schwall, z["Drittkraft"]/z["Grundkraft"])
        koepfe = re.findall(r'new Klassenweg\((\d),"(\w+)",Rolle\.(\w+),Wegtext\[(\d)\]\)\{([^}]*)\}', s)
        self.assertEqual([(int(r), n, x, texte("Wegtext")[int(t)]) for r, n, x, t, _ in koepfe], [(w.reihe, w.name, w.rolle, w.text) for w in k.wege])
        f = [self.felder(m) for *_, m in koepfe]
        self.assertEqual([(x.get("grund", 1.), x.get("schutz", 1.)) for x in f], [(w.grund, w.schutz) for w in k.wege])
        hilf = re.search(r'const string hilf="([^"]+)"', s)[1]
        alle = re.findall(self.KUNST, s[s.index("Rollenkuenste(int weg)"):s.index("Baumnamen={")])
        self.assertEqual(len(alle), 12)
        for i, m in enumerate(alle):
            self.kunst(k.wege[i//4].kuenste[i%4], (m[0], hilf if m[1]=="hilf" else m[1].strip('"'), *m[2:]))

    def test_schattenklinge_wie_im_spiel(self):
        s = (SPIEL/"Schattenklinge.cs").read_text(encoding="utf-8")
        regeln = (SPIEL/"SchattenklingeKuenste.cs").read_text(encoding="utf-8")
        k = KLASSEN["schattenklinge"]
        z = {n:float(w.rstrip("f")) for n, w in re.findall(r"[ ,;](\w+)=(-?[\d.]+f?)(?=[,;])", s)}
        texte = lambda n:re.findall(r'"([^"]+)"', re.search(n+r"=\{(.*?)\};", s, re.S)[1])
        q = k.stand
        self.assertEqual((q.ruhe, q.tief, q.hoch, q.ruecklauf, q.rest, q.verbrauch, q.grosse, list(q.lagen), set(q.hub)),
                         (0, z["Zwielicht"], z["Fenster"], z["Verfliegen"], z["Rest"], z["Verbrauch"], (z["Ohne"], z["FensterKraft"]), texte("Lagename"), {0.}))
        je = k.pause/z["Grundtakt"]  # je Sekunde gleich viel Schatten
        self.assertEqual(q.sammelt, dict(treffer=round(z["Stich"]*je, 1), dritter=round(z["Doppelstich"]*je, 1), faehigkeit=z["Nachsatz"],
                                         ausweichen=z["Ausweichen"], vorbei=z["VorbeiSchatten"]))
        self.assertIn(f'Kraftname="{q.name}"', s)
        self.assertIn(f'Krafttext=>"{q.text}"', s)
        self.assertIn(f'Name="{k.name}",Waffe="{k.startteile[1]}"', s)
        self.assertEqual([k.faehigkeit["name"], *(x.name for x in k.kuenste)], texte("Kunstname")[1:])
        self.assertEqual([x.text for x in k.kuenste], texte("Kunsttext")[2:])
        self.assertEqual((k.faehigkeit["schaden"], k.faehigkeit["satz"], k.faehigkeit["langsam"]),
                         (round(z["Nachkraft"]*KRAFT), z["Nachschritt"], z["Nachbremse"]))
        faecher, stoss, rauch, sturm = k.kuenste
        zug = lambda x:[(round(t-.3, 3), kraft) for t, kraft, _ in x.stoesse]  # .3 s Ansatz
        self.assertEqual((zug(faecher), zug(stoss), stoss.radius, stoss.neben, rauch.schutz, rauch.qualm[1]),
                         ([(0, z["Faecherkraft"])], [(0, z["Stosskraft"])], z["Stossweite"], z["StossNeben"], z["Huelle"], z["Huellenbremse"]))
        self.assertEqual((zug(sturm), sturm.radius), ([(round(.01+z["SturmTakt"]*n, 3), z["Sturmkraft"]) for n in range(int(z["Sturmschnitte"]))], z["Sturmweite"]))
        for stelle in ("fx.radius*.8f,kraft=TK(2)", "SkUnterbrechen(m,.7f)", "SkUnterbrechen(q,.9f)", "<3.4f*TR(4)+q.r", ">q.r+2.6f)continue"): self.assertIn(stelle, regeln)
        self.assertEqual((faecher.radius, faecher.fest, stoss.fest, rauch.qualm[0], klassen.STOSSWEITE), (3.88*.8, .7, .9, 3.4, 2.6))
        self.assertIn(f"stil==1?14:{stoss.sprung:g}f", (SPIEL/"Magie.cs").read_text(encoding="utf-8"))
        self.assertEqual(klassen.GIFT, dict(kraft=z["Giftkraft"], stufen=z["Giftstufen"], dauer=z["Giftdauer"], schub=z["Giftschub"], schubdauer=z["Schubdauer"]))
        self.assertEqual((klassen.NEBEL, klassen.KNAPP),
                         (dict(vorbei=(z["Vorbei"], z["VorbeiNebel"]), heilung=z["VorbeiHeilung"], hass=z["VorbeiHass"], knapp=z["NebelKnapp"],
                               sonst=z["NebelSonst"], offen=z["NebelFenster"], huelle=z["NebelHuelle"]), z["Knapp"]))
        hinterhalt, gift, nebel = k.wege
        self.assertEqual((hinterhalt.kraft_hoch, gift.gift, nebel.nebel, [w.gift for w in k.wege], [w.nebel for w in k.wege]),
                         (z["FensterHinterhalt"], True, True, [False, True, False], [False, False, True]))
        # Je Sekunde zum Krieger wie im Spiel: 1,844, 1,844 und 2,668 Kraft alle ,508 s (Magie.cs).
        m = KLASSEN["krieger"]
        spiel = (2*z["Grundkraft"]+z["Drittkraft"])/3/z["Grundtakt"]/((2*1.844+2.668)/3/.508)
        self.assertAlmostEqual(k.schaden*(2+k.schwall)/3/k.pause/(m.schaden/m.pause), spiel, delta=.02)
        self.assertEqual(k.schwall, z["Drittkraft"]/z["Grundkraft"])
        koepfe = re.findall(r'new Klassenweg\((\d),"(\w+)",Rolle\.(\w+),Wegtext\[(\d)\]\)\{([^}]*)\}', s)
        self.assertEqual([(int(r), n, x, texte("Wegtext")[int(t)]) for r, n, x, t, _ in koepfe], [(w.reihe, w.name, w.rolle, w.text) for w in k.wege])
        f = [self.felder(m) for *_, m in koepfe]
        self.assertEqual([(x.get("grund", 1.), x.get("schutz", 1.)) for x in f], [(w.grund, w.schutz) for w in k.wege])
        hilf = re.search(r'const string hilf="([^"]+)"', s)[1]
        alle = re.findall(self.KUNST, s[s.index("Rollenkuenste(int weg)"):s.index("Baumnamen={")])
        self.assertEqual(len(alle), 8)                   # erst der Tank, dann die beiden Schadenswege gemeinsam
        for w, stelle in ((nebel, 0), (hinterhalt, 4), (gift, 4)):
            for x, m in zip(w.kuenste, alle[stelle:stelle+4]):
                self.kunst(x, (m[0], hilf if m[1]=="hilf" else m[1].strip('"'), *m[2:]))

    def test_wildhueter_wie_im_spiel(self):
        lies = lambda n:(SPIEL/(n+".cs")).read_text(encoding="utf-8")
        s, t = lies("Wildhueter"), lies("WildhueterKampf")
        zahl = lambda x:float(x.rstrip("f"))
        z = {n:zahl(w) for n, w in re.findall(r"[ ,](Wh\w+)=(-?[\d.]+f?)(?=[,;])", t)}
        liste = lambda n:[zahl(x) for x in re.search(n+r"=\{([\d.,f]+)\}", t)[1].split(",")]
        texte = lambda n:re.findall(r'"([^"]+)"', re.search(n+r"=\{(.*?)\}[,;]", s, re.S)[1])
        finde = lambda muster, q=t:tuple(zahl(x) for x in re.search(muster, q).groups())
        N = r"([\d.]+f?)"
        k, g = KLASSEN["wildhueter"], KLASSEN["wildhueter"].gefaehrte
        self.assertIn(f'Name="{k.name}"', s)
        self.assertIn(f'Waffe="{k.startteile[1]}"', s)
        self.assertEqual(([x.name for x in k.kuenste], [x.text for x in k.kuenste]), (texte("Kunstnamen"), texte("Kunsttexte")))
        self.assertNotRegex(s, r"\bGrundtakt=|Haupt=|Zusatz=")     # Grundangriff und Taste 1 der Grundform
        krieger = KLASSEN["krieger"]
        for f in ("weite", "schaden", "pause", "ansatz", "faehigkeit", "nr", "grundrolle"):
            self.assertEqual(getattr(k, f), getattr(krieger, f), f)
        self.assertEqual((g.leine, g.rueckzug, g.wieder_da, g.erholung, g.allein, g.allein_schutz),
                         (z["WhLeine"], z["WhRueckzug"], z["WhWiederDa"], z["WhErholung"], z["WhAlleinKraft"], z["WhAlleinSchutz"]))
        tiere = lies("Tiergefaehrten")
        self.assertRegex(tiere, r"ohnmacht=60f?\b")
        self.assertRegex(tiere, r"t\.leben=Max\(t\.leben,\.35f\)")
        self.assertRegex(tiere, r"t\.leben\+dt/90\)")
        self.assertEqual((g.ohnmacht, g.erwacht, g.ruhe), (60, .35, 1/90))
        # Tiere: Leben, Lauf und Reichweite aus den Tierdaten, der Biss im Verhältnis der Grundangriffe umgerechnet
        self.assertAlmostEqual(klassen.TIERBISS, krieger.schaden/KRAFT/krieger.pause/((2*1.844+2.668)/3/.508), 3)
        baer_leben, wolf_leben = finde(rf"Tierart\.Baer\?{N}:t\.Art==Tierart\.Wolf\?{N}:", tiere)
        baer_kraft, = finde(rf"Tierart\.Baer\?{N}:1\)\s*;")
        baer_pause, wolf_pause, baer_hieb, wolf_hieb = finde(rf"whPause=baer\?{N}:{N};whHieb=baer\?{N}:{N}")
        wolf_sprung, = finde(rf"Tierart\.Wolf\?{N}:1\)")
        grund, werte = liste("WhTierkraft"), lies("Tierarten")
        for a, art, mal, soll in ((g.arten[0], "Wolf", 1, (wolf_pause, wolf_hieb, wolf_leben, wolf_sprung)), (g.arten[1], "Baer", baer_kraft, (baer_pause, baer_hieb, baer_leben, 1))):
            m = re.search(rf'art=Tierart\.{art},name="([^"]+)".*?,r={N},geh={N},lauf={N}', werte)
            self.assertEqual((a.name, a.lauf), (m[1], zahl(m[4])))
            self.assertAlmostEqual(a.weite, zahl(m[2])+.55)
            self.assertAlmostEqual(a.kraft, grund[0]*mal*klassen.TIERBISS)
            self.assertEqual((a.pause, a.ansatz, a.leben, a.sprung), soll)
        # Wege
        koepfe = re.findall(r'new Klassenweg\((\d),"([^"]+)",Rolle\.(\w+),"([^"]+)"\)\{(.*?)Kuenste=', s)
        self.assertEqual([(int(r), n, x, self.amserver(y)) for r, n, x, y, _ in koepfe], [(w.reihe, w.name, w.rolle, w.text) for w in k.wege])
        for n, (w, m) in enumerate(zip(k.wege, koepfe), 1):
            self.assertEqual((w.schutz, w.grund, w.tierschutz), (self.felder(m[4]).get("schutz", 1.), liste("WhGrund")[n], liste("WhTierschutz")[n]))
            self.assertAlmostEqual(w.tierkraft, liste("WhTierkraft")[n]/grund[0])
        alle = re.findall(self.KUNST, s)
        self.assertEqual(len(alle), 12)
        for i, m in enumerate(alle):
            self.kunst(k.wege[i//4].kuenste[i%4], (m[0], m[1].strip('"'), *m[2:]))
        baer, kraut, wolf = k.wege
        self.assertEqual((baer.tierhaelt, kraut.tierhaelt, wolf.tierhaelt), (True, False, False))
        # Künste
        ranke, hetze, rinde, ruf = k.kuenste
        self.assertEqual(((ranke.kraft,), (ranke.bremse,), (ranke.fest,)), (finde(rf"kraft={N}\*TK\(2\)"), finde(rf"verlangsamt,{N}\)"), finde(rf"m\.starr,{N}\)")))
        self.assertEqual(((hetze.kraft,), (hetze.ohne_tier,), (hetze.wurf,)), (finde(rf"kraft={N}\*TK\(3\)"), finde(rf"Treffer\(m,kraft\*{N},"), finde(rf"Naechster\(ziel,3\.2f,{N}\)")))
        self.assertEqual((rinde.schutz, .32), finde(rf"fx\.hp\*{N}\+fx\.kraft\*{N}\)\*TK\(4\)"))
        self.assertEqual((baer.tierschild, rinde.tierschild, klassen.HUELLE, klassen.TIERHUELLE),
                         (*finde(rf"WegBaer\?{N}:{N}\)"), *finde(rf"p\.huelle={N};"), *finde(rf"whSchildzeit={N};")))
        self.assertEqual((.1, 12.)+kraut.wellenheilung, finde(rf"WhHeilen\({N},{N}\*TR\(4\)\)")+finde(rf"WhHeilen\({N},{N}\);"))
        self.assertEqual((kraut.rundheilung, baer.bosshalt), ((.03, 12.), 1.))   # nur Server, O137
        self.assertEqual([w.wurf for w in k.wege], [()]*3)   # Speerwurf vorbereitet, aber aus: Zahl erst nach Bestätigung (O137)
        nach, takt, r, kraft = finde(rf"nach={N}\+{N}\*j,r={N}\*TR\(5\),kraft={N}\*TK\(5\)")
        self.assertEqual(([(round(a-.3, 3), b) for a, b, _ in ruf.stoesse], ruf.radius), ([(round(nach+takt*j, 3), kraft) for j in range(4)], r))
        weite, dauer = finde(rf"beiMir\.ort\)<{N}\+q\.r\)WhBinden\(q,{N}\)")
        self.assertEqual((klassen.TIERRUFWEITE, klassen.TIERRUF), (weite, dauer))
        zahl3, um, haelt = finde(rf"n<{N}&&Vector2\.Distance\(q\.ort,b\.ort\)<{N}\+q\.r&&!whAmTier\.ContainsKey\(q\.id\)\)\{{WhBinden\(q,{N}\)")
        self.assertEqual(baer.grollen, (*finde(rf"whGrollen={N};"), zahl3, um, haelt))

    def test_neue_klasse_braucht_nur_daten(self):
        """Kein Regelmodul nennt eine Klasse beim Namen."""
        for n in ("kampf", "wege", "begleiter", "kern", "gruppen", "gruppensuche", "verwaltung", "welt"):
            s = (pathlib.Path(__file__).parent/(n+".py")).read_text(encoding="utf-8")
            s = s.replace('rolle:str="krieger"', "")  # Aussehen der Schlackenwächter
            for k in KLASSEN:
                self.assertNotIn(f'"{k}"', s, n)


class Wegegrund(unittest.TestCase):
    def setUp(self):
        Welt.jetzt = 1_000_000
        self.w = Welt(":memory:", alles)
        self.h = {}
        for n, r in (("Amelie", "magie"), ("Bela", "bogen"), ("Cora", "krieger"), ("Dario", "krieger")):
            self.h[n] = self.w.neu(dict(typ="beitritt", version=1, name=n, rolle=r, form="w"))[0]
        self.a, self.b, self.c, self.d = self.h.values()
        self.z = self.w.kampf.menge[GEGNER_AB]
        self.g = self.w.wege

    def tearDown(self):
        self.w.pause()

    def tu(self, h, typ, **f):
        return self.w.tun(h, dict(typ=typ, nr=h.nr+1, **f))

    def nein(self, grund, h, typ, **f):
        with self.assertRaisesRegex(Halt, grund):
            self.tu(h, typ, **f)

    def takt(self, s=.1):
        for _ in range(round(s*10)):
            self.w.tick(.1, self.w.heute+.1)

    def weg(self, h, nr):
        h.weg = nr

    def hin(self, *wer, d=2.):
        """Alle an den Gegner, mit etwas Abstand voneinander."""
        for i, h in enumerate(wer):
            h.x, h.z = self.z.x+d, self.z.z+i*.8

    def trupp(self, *wer):
        for h in wer:
            self.w.gruppen.partner[h.id] = tuple(q.id for q in wer)
            self.w.gruppen.regel[h.id] = "persoenlich"

    def ruhe(self):
        """Der Gegner schlägt nicht zu, solange nur gerechnet wird."""
        self.w.kampf.halten(self.z, 60)

    def fuss(self, h):
        """Fokus voll, Pausen vorbei."""
        self.g.vorrat.pop(h.id, None)
        h.bereit = 0

    def schaden(self, h, typ="schlag", warten=.7, **f):
        vor = self.z.hp = 122
        self.fuss(h)
        self.tu(h, typ, **f)
        self.takt(warten)
        return vor-self.z.hp

    def post(self, h, typ):
        return [d for i, d in self.w.meldungen if i==h.id and d["typ"]==typ]


class Wahl(Wegegrund):
    def test_tiere_stehen_in_den_wegen(self):
        f = self.w.neu(dict(typ="beitritt", version=1, name="Gerold", rolle="wildhueter", form="m"))[0]
        self.tu(f, "wege")
        wolf, baer = self.post(f, "wege")[-1]["tiere"]
        self.assertEqual((wolf["art"], wolf["name"], baer["art"], baer["name"]), ("wolf", "Wolf", "baer", "Braunbär"))
        self.assertGreater(baer["leben"], wolf["leben"])
        self.assertGreater(baer["biss"], wolf["biss"])
        f.weg = 3
        self.tu(f, "wege")
        self.assertGreater(self.post(f, "wege")[-1]["tiere"][0]["biss"], wolf["biss"])     # Der Weg zählt mit.
        self.tu(self.a, "wege")
        self.assertNotIn("tiere", self.post(self.a, "wege")[-1])

    def test_wahl_und_neustart(self):
        self.a.stufe = 3
        self.assertIn("Glut", self.tu(self.a, "wegWaehlen", weg=3))
        self.assertEqual((self.a.weg, self.w.buch._konto(self.a.id).weg), (3, 3))
        w = self.post(self.a, "wege")[-1]
        self.assertEqual((w["weg"], w["rolle"], [x["name"] for x in w["wege"]]), (3, "Magie", ["Licht", "Frost", "Glut"]))
        self.assertEqual(self.w.buch.db.execute("SELECT typ,inhalt FROM beleg ORDER BY id DESC").fetchone()[0], "wegWaehlen")

    def test_wechsel_nur_wo_und_wann_es_geht(self):
        self.nein("ab Stufe 3", self.a, "wegWaehlen", weg=1)
        self.a.stufe = 3
        for falsch in (0, 4, -1, True, "1", None, 1.0):
            self.nein("Ungültig", self.a, "wegWaehlen", weg=falsch)
        self.a.x += wege.LEHRPLATZ+.1
        self.nein("Ausbilder", self.a, "wegWaehlen", weg=1)
        self.a.x, self.a.z = START
        self.g.voll(self.a).kampf_bis = self.w.heute+3
        self.nein("nach dem Kampf", self.a, "wegWaehlen", weg=1)
        self.g.voll(self.a).kampf_bis = 0.
        self.a.duel = self.b.id
        self.nein("nach dem Kampf", self.a, "wegWaehlen", weg=1)
        self.a.duel = 0
        self.tu(self.a, "wegWaehlen", weg=1)
        self.nein("schon", self.a, "wegWaehlen", weg=1)

    def test_lehrplatz_wie_im_spiel(self):
        spiel = open(SPIEL/"Funde.cs", encoding="utf-8-sig").read()
        self.assertIn(f"public bool Daheim=>(p.ort-g.altar.P).sqrMagnitude<{wege.LEHRPLATZ}f*{wege.LEHRPLATZ}f;", spiel)

    def test_wechsel_laedt_nichts_auf(self):
        self.a.stufe = 3
        v = self.g.voll(self.a)
        v.fokus, v.rolle[0], v.kunst[1] = 4., self.w.heute+30, self.w.heute+6
        self.g.schuetzen(self.a, 50, 20)
        self.tu(self.a, "wegWaehlen", weg=2)
        v = self.g.voll(self.a)
        self.assertEqual((v.fokus, v.rolle[0]-self.w.heute, v.kunst[1]-self.w.heute), (4., 30, 6))
        self.assertGreaterEqual(min(v.rolle), self.w.heute+3)
        self.assertNotIn(self.a.id, self.g.lage)

    def test_wiederholter_befehl_bucht_einmal(self):
        self.a.stufe = 3
        d = dict(typ="wegWaehlen", nr=self.a.nr+1, weg=2)
        eins = self.w.tun(self.a, d)
        self.assertEqual(self.w.tun(self.a, d), eins)
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM beleg WHERE typ='wegWaehlen'").fetchone()[0], 1)

    def test_abbruch_beim_schreiben(self):
        self.a.stufe = 3
        with patch.object(self.w.buch, "quittieren", side_effect=RuntimeError):
            with self.assertRaises(RuntimeError):
                self.tu(self.a, "wegWaehlen", weg=2)
        self.assertEqual((self.a.weg, self.w.buch._konto(self.a.id).weg), (0, 0))

    def test_alte_figuren_laden(self):
        d = self.a.daten()
        del d["weg"]
        d.pop("rueckweg", None)
        self.assertEqual(Held(**d).weg, 0)
        self.a.weg = 9  # ein Weg, den es (noch) nicht gibt
        self.assertEqual((klassen.weg(self.a), klassen.rolle(self.a)), (klassen.OHNE, "Magie"))


class Wirkung(Wegegrund):
    def test_wurf_auf_abstand(self):
        """O137: Die Regel für einen Weg mit Wurf. In den Daten hat ihn noch keiner, die Zahlen hier sind nur Prüfwerte."""
        h, k = self.c, KLASSEN["krieger"]
        self.ruhe()
        h.weg = 1
        self.hin(h, d=8.)
        self.nein("zu weit weg", h, "schlag", ziel=self.z.id)
        wege = (replace(k.wege[0], wurf=(11., .5)), *k.wege[1:])
        with patch.dict(KLASSEN, krieger=replace(k, wege=wege)):
            self.hin(h, d=2.)
            nah = self.schaden(h, ziel=self.z.id)
            self.hin(h, d=8.)
            fern = self.schaden(h, ziel=self.z.id)
            v = self.g.voll(h)
            v.fokus, schwall = 0., v.schwall
            h.bereit = 0
            self.tu(h, "schlag", ziel=self.z.id)
            self.takt(.4)
            self.assertGreater(nah, 10)
            self.assertAlmostEqual(fern, nah/2, delta=1)
            self.assertGreaterEqual(v.fokus, klassen.TREFFERFOKUS)    # so viel wie ein Stoß
            self.assertEqual(v.schwall, schwall)                      # zählt nicht zum dritten Schlag
            self.takt(1.)
            self.hin(h, d=11.+self.w.kampf.dick(self.z)+.5)
            self.nein("zu weit weg", h, "schlag", ziel=self.z.id)
            self.hin(h, d=8.)
            self.nein("zu weit weg", h, "kunst", ziel=self.z.id)      # Nur der Grundangriff fliegt.
        self.nein("zu weit weg", h, "schlag", ziel=self.z.id)

    def test_ohne_weg_wie_bisher(self):
        self.ruhe()
        for h, n in ((self.a, 19), (self.b, 14), (self.c, 27)):
            self.hin(h)
            self.assertEqual(self.schaden(h, ziel=self.z.id), n)

    def test_grundangriff_je_weg(self):
        self.ruhe()
        self.hin(self.c)
        for nr, n in ((1, round(27*.9)), (2, 27), (3, round(27*.88*1.05))):
            self.weg(self.c, nr)
            self.assertEqual(self.schaden(self.c, ziel=self.z.id), n, nr)

    def test_praezision_nach_entfernung(self):
        self.ruhe()
        self.weg(self.b, 1)
        for d, n in ((2., round(14*.9)), (5., 14), (8., round(14*1.2))):
            self.hin(self.b, d=d)
            self.assertEqual(self.schaden(self.b, ziel=self.z.id), n, d)

    def test_spaeher_legt_eine_spur_fuer_alle(self):
        self.ruhe()
        self.weg(self.b, 3)
        self.hin(self.b, self.a)
        self.schaden(self.b, ziel=self.z.id)
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), round(19*1.05))
        self.takt(4.5)
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), 19)

    def test_banner_gilt_nur_der_gruppe_in_der_naehe(self):
        self.ruhe()
        self.weg(self.c, 3)
        self.hin(self.a, self.c)
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), 19)
        self.trupp(self.a, self.c)
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), round(19*1.05))
        self.c.x += 20
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), 19)

    def test_frostkreis_je_weg(self):
        self.hin(self.a)
        for nr, n, halt in ((0, 1., 1.52), (1, .85, 1.52), (2, 1., 3.04)):
            self.weg(self.a, nr)
            self.w.kampf.fessel.clear()
            self.assertEqual(self.schaden(self.a, "klassenkunst", .4, platz=2, ziel=0), round(1.89*KRAFT*n), nr)
            self.assertAlmostEqual(self.w.kampf.fessel[self.z.id]-self.w.heute, halt, delta=.15)

    def test_sturmfessel_laehmt_weder_elite_noch_boss(self):
        """O135: Im Spiel nimmt der Frostkreis Eliten und Bosse aus."""
        self.assertIn("if(m.Boss<0&&!m.elite){m.starr=", (SPIEL/"Magie.cs").read_text(encoding="utf-8"))
        k = self.w.kampf
        for stark in (0, 1, 2):
            with patch.object(k, "stark", return_value=stark):
                self.fuss(self.a); self.hin(self.a)
                k.fessel.clear(); k.hiebe.clear(); k.kunstzeit.clear()
                k.schlagziel[self.z.id] = (self.w.heute+9, self.a.id, self.a.x, self.a.z)
                self.assertEqual(self.schaden(self.a, "kunst", ziel=self.z.id), 30)      # Der Schaden bleibt immer.
                self.assertEqual((self.z.id in k.schlagziel, k.fessel.get(self.z.id, 0)>self.w.heute), (stark>0, stark==0), stark)

    def test_sternenfall_je_weg(self):
        self.ruhe()
        self.hin(self.a, d=7)
        for nr, f in ((0, 1), (2, .9), (3, 1.2)):
            self.weg(self.a, nr)
            self.assertEqual(self.schaden(self.a, "klassenkunst", 1.3, platz=3, ziel=self.z.id), 3*round(1.85*KRAFT*f), nr)

    def test_schutz_je_weg(self):
        for nr, f in ((0, 1.), (1, 1.3), (2, .8)):
            self.weg(self.c, nr)
            self.fuss(self.c)
            self.g.lage.clear()
            self.tu(self.c, "klassenkunst", platz=4, ziel=0)
            self.assertEqual(self.g.lage[self.c.id].schild, round((48+KRAFT*.32)*f))
        self.weg(self.a, 1)
        self.a.hp = 50
        self.tu(self.a, "klassenkunst", platz=4, ziel=0)
        self.assertEqual(self.a.hp, 66)

    def test_schild_faengt_ab_und_laeuft_ab(self):
        self.g.schuetzen(self.a, 12, 2.)
        self.assertEqual((self.g.leiden(self.a, 9), self.g.leiden(self.a, 9), self.g.leiden(self.a, 9)), (0, 6, 9))
        self.g.schuetzen(self.a, 12, 2.)
        self.g.schuetzen(self.a, 5, 2.)
        self.assertEqual(self.g.lage[self.a.id].schild, 12)  # stapelt nicht, schwächer ersetzt nicht
        self.takt(2.2)
        self.assertEqual(self.g.leiden(self.a, 9), 9)

    def test_faecher_und_durchschuss(self):
        self.ruhe()
        e = self.w.kampf.menge[GEGNER_AB+1]
        self.hin(self.b, d=2)
        e.x, e.z = self.z.x-3, self.z.z
        self.w.kampf.halten(e, 60)
        self.fuss(self.b)
        self.tu(self.b, "klassenkunst", platz=3, ziel=self.z.id)
        self.takt(.5)
        self.assertEqual((self.z.hp, e.hp), (122-round(1.85*1.35*KRAFT),)*2)
        self.assertEqual(self.schaden(self.b, "klassenkunst", .5, platz=2, ziel=self.z.id), 3*round(1.89*.56*KRAFT))

    def test_dornfallen(self):
        self.weg(self.b, 2)
        self.hin(self.b, d=5)
        self.assertEqual(self.schaden(self.b, "klassenkunst", .8, platz=2, ziel=self.z.id), round(1.89*1.3*KRAFT))
        self.assertGreater(self.w.kampf.fessel[self.z.id], self.w.heute+1)
        self.assertEqual(self.g.fallen, [])
        self.b.x += 9
        for _ in range(5):
            self.fuss(self.b)
            self.tu(self.b, "klassenkunst", platz=2, ziel=0)
        self.assertEqual(len(self.g.fallen), 3)
        self.w.weg(self.b)
        self.assertEqual(self.g.fallen, [])

    def test_falle_faellt_ohne_eigenen_befehl_und_teilt_beute(self):
        self.weg(self.b, 2)
        self.hin(self.b, d=5)
        self.z.hp = 10
        self.tu(self.b, "klassenkunst", platz=2, ziel=self.z.id)
        self.tu(self.b, "stand")
        self.takt(.8)
        self.assertEqual((self.z.hp, self.w.gesperrt), (0, False))
        self.assertGreater(self.b.gold, 40)
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM beleg WHERE typ='jagd'").fetchone()[0], 1)

    def test_vorstoss_trifft_auf_dem_weg(self):
        self.ruhe()
        self.hin(self.c, d=2)
        self.c.z += .9
        for nr, n in ((1, 0), (2, round(1.1*KRAFT))):
            self.weg(self.c, nr)
            self.c.x = self.z.x+2
            self.assertEqual(self.schaden(self.c, "ausweichen", .1, x=-1, z=0), n, nr)

    def test_ausweichen_grenzen(self):
        x = self.a.x
        self.tu(self.a, "ausweichen", x=1, z=0)
        self.assertLessEqual(abs(self.a.x-x), 4.26)
        self.assertEqual(self.g.leiden(self.a, 9), 0)
        self.nein("Noch nicht", self.a, "ausweichen", x=1, z=0)
        self.nein("Richtung", self.b, "ausweichen", x=0, z=0)
        self.nein("Grenzen", self.b, "ausweichen", x=50, z=0)
        # Niemand springt in eine andere Figur.
        self.b.x, self.b.z, self.c.x, self.c.z = 0., 40., 1.6, 40.
        self.a.x = self.d.x = -20.
        self.tu(self.b, "ausweichen", x=1, z=0)
        self.assertGreaterEqual(self.c.x-self.b.x, .7)


class Flutrufer(Wegegrund):
    def setUp(self):
        super().setUp()
        self.f = self.w.neu(dict(typ="beitritt", version=1, name="Finja", rolle="flutrufer", form="w"))[0]
        self.hin(self.f)
        self.ruhe()

    def pegel(self, wert=None):
        v = self.g.voll(self.f)
        if wert is not None:
            v.stand, v.kampf_bis = float(wert), self.w.heute+99
        return v.stand

    def kunst(self, platz, stand, warten=1.6, ziel=None):
        self.fuss(self.f)
        self.pegel(stand)
        vor = self.z.hp = 122
        self.tu(self.f, "klassenkunst", platz=platz, ziel=self.z.id if ziel is None else ziel)
        self.takt(warten)
        return vor-self.z.hp

    def test_alte_programme_sehen_eine_bekannte_grundform(self):
        self.assertIn(KLASSEN["flutrufer"].nr, (0, 1, 2))
        self.assertEqual((self.f.figur()["waffe"], self.f.figur()["zeug"]), ("stab", "robe"))
        for k in ("magie", "bogen", "krieger"):
            self.assertIsNone(KLASSEN[k].stand)
        self.w.meldungen.clear()
        self.tu(self.a, "wege")
        self.assertNotIn("kraft", self.post(self.a, "wege")[0])
        self.assertNotIn("stand", self.post(self.a, "wegstand")[0])

    def test_grundangriff_hebt_und_jeder_dritte_trifft_schwerer(self):
        self.pegel(35)
        werte = []
        for _ in range(3):
            vor = self.z.hp = 122
            self.f.bereit = 0
            self.tu(self.f, "schlag", ziel=self.z.id)
            self.takt(.7)
            werte.append(vor-self.z.hp)
        self.assertEqual(werte, [17, 17, round(17*2.08/1.1)])
        self.assertEqual(self.pegel(), 89)

    def test_ebbe_und_flut(self):
        k = KRAFT*2.3
        self.assertEqual([self.kunst(2, s, .5, 0) for s in (50, 79, 80, 100, 10)],
                         [round(k*.65), round(k*.65), round(k*1.25*1.06), round(k*1.25*1.06), round(k*.65)])
        self.assertEqual(self.pegel(), 0)          # nie unter 0
        self.fuss(self.f); self.pegel(30)
        self.z.hp = 122
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.takt(.7)
        self.assertEqual(122-self.z.hp, round(17*1.2))
        self.pegel(95); self.f.bereit = 0
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.assertEqual(self.pegel(), 100)        # nie über 100

    def test_abgelehnte_kunst_bewegt_nichts(self):
        self.pegel(80)
        self.f.x += 40
        self.nein("Reichweite", self.f, "klassenkunst", platz=2, ziel=0)
        self.nein("weit weg", self.f, "klassenkunst", platz=3, ziel=self.z.id)
        self.nein("weit weg", self.f, "schlag", ziel=self.z.id)
        self.weg(self.f, 1)
        self.nein("unverletzt", self.f, "rollenkunst", platz=0, ziel=0)
        self.g.voll(self.f).fokus = 0
        self.nein("Fokus", self.f, "klassenkunst", platz=4, ziel=0)
        self.assertEqual(self.pegel(), 80)

    def test_ruhelage_nur_ausserhalb_des_kampfes(self):
        v = self.g.voll(self.f)
        v.stand, v.kampf_bis = 80., self.w.heute+5
        self.takt(5)
        self.assertAlmostEqual(self.pegel(), 80, delta=.7)
        self.takt(2)
        self.assertAlmostEqual(self.pegel(), 68, delta=.7)
        self.takt(10)
        self.assertEqual(self.pegel(), 50)

    def test_abmelden_laedt_nichts(self):
        self.pegel(95)
        self.w.weg(self.f)
        self.assertEqual(self.g.vorrat[self.f.id].stand, 95)

    def test_sturzwelle_trifft_zweimal_und_unterbricht(self):
        self.w.kampf.schlagziel[self.z.id] = (self.w.heute+9, self.f.id, self.f.x, self.f.z)
        self.assertEqual(self.kunst(3, 50), round(4.4*KRAFT*.65)+round(2.4*KRAFT*.65))
        self.assertNotIn(self.z.id, self.w.kampf.schlagziel)

    def test_sturzflut_durchnaesst_nur_fuer_sich(self):
        self.weg(self.f, 2)
        self.assertEqual(self.kunst(3, 50), round(4.4*KRAFT*.65)+round(round(2.4*KRAFT*.65)*1.08))
        self.hin(self.a)
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), 19)
        self.takt(6)
        self.assertEqual(self.kunst(2, 80, .5, 0), round(2.3*KRAFT*1.35*1.06))

    def test_springflut_laeuft_mit_und_wird_weiter(self):
        self.hin(self.f, d=5)
        # Erste Welle 3,1 m, zweite 3,9 m, dritte 4,8 m, vierte 5,6 m; bei Flut ein Zehntel weiter.
        self.assertEqual(self.kunst(5, 50, 1.7, 0), 1*round(2.6*KRAFT*.65))
        self.assertEqual(self.kunst(5, 85, 1.7, 0), 2*round(2.6*KRAFT*1.25*1.06))
        self.fuss(self.f); self.pegel(50); self.z.hp = 122
        self.tu(self.f, "klassenkunst", platz=5, ziel=0)
        self.f.x -= 3
        self.takt(1.7)
        self.assertEqual(122-self.z.hp, min(122, 4*round(2.6*KRAFT*.65)))

    def test_wassermantel(self):
        for s, f in ((50, 1), (80, 1.25)):
            self.g.lage.clear()
            self.kunst(4, s, 0, 0)
            self.assertEqual(self.g.lage[self.f.id].schild, round((37+KRAFT*.32)*f))

    def test_verlangsamte_schlagen_gleich_oft(self):
        """O102: Wie im Spiel bremst die Verlangsamung nur das Laufen."""
        zahl = []
        for langsam in (0, 1000):
            self.z.beitraege[str(self.f.id)] = 5
            self.w.kampf.hiebe.pop(self.z.id, None)
            self.w.kampf.fessel.pop(self.z.id, None)
            self.g.zeichen(self.z).langsam_bis = self.w.heute+langsam
            self.w.meldungen.clear()
            for _ in range(200):
                self.f.hp = 100
                self.takt()
            zahl.append(sum(i==self.f.id and d["typ"]=="warnung" for i, d in self.w.meldungen))
        self.assertGreater(zahl[0], 4)
        self.assertEqual(zahl[0], zahl[1])

    def test_unterstroemung_trifft_alle_auf_der_bahn(self):
        e, daneben = self.w.kampf.menge[GEGNER_AB+1], self.w.kampf.menge[GEGNER_AB+2]
        e.x, e.z, daneben.x, daneben.z = self.z.x-3, self.z.z, self.z.x-2, self.z.z+2
        for v in (e, daneben): self.w.kampf.halten(v, 60)
        self.pegel(50)
        self.tu(self.f, "kunst", ziel=self.z.id)
        self.takt(.7)
        self.assertEqual((self.z.hp, e.hp, daneben.hp), (91, 91, 122))
        self.assertEqual(self.pegel(), 65)
        self.assertGreater(self.g.bann[e.id].langsam_bis, self.w.heute+1)

    def test_unterstroemung_toetet_zwei_mit_einem_befehl(self):
        e = self.w.kampf.menge[GEGNER_AB+1]
        e.x, e.z, e.hp, self.z.hp = self.z.x-3, self.z.z, 5, 5
        d = dict(typ="kunst", nr=self.f.nr+1, ziel=self.z.id)
        self.w.tun(self.f, d)
        self.takt(.7)
        self.assertEqual((self.z.hp, e.hp, self.w.gesperrt), (0, 0, False))
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM beleg WHERE typ='jagd'").fetchone()[0], 2)
        gold = self.f.gold
        self.w.tun(self.f, d)
        self.takt(.7)
        self.assertEqual(self.f.gold, gold)
        self.assertEqual(self.w.buch._konto(self.f.id).gold, gold)

    def test_im_duell_bleibt_das_wasser_ruhig(self):
        self.pegel(50)
        self.w.kampf.frei = lambda a, b:True
        self.a.x, self.a.z = self.f.x+2, self.f.z
        self.a.duel, self.f.duel = self.f.id, self.a.id
        self.tu(self.f, "schlag", ziel=self.a.id)
        self.assertEqual(self.pegel(), 50)
        self.takt(.7)
        self.assertEqual(100-self.a.hp, 17+self.a.offen())

    def quell(self):
        self.weg(self.f, 1)
        self.trupp(self.f, self.a, self.c)
        for h in (self.a, self.c): h.x, h.z = self.f.x+1, self.f.z

    def test_quell_heilt_und_laeuft_ueber(self):
        self.quell()
        voll = 20+1.1*KRAFT
        for stand, erster, zweiter in ((50, round(voll*.88), 0), (80, round(voll*.88*1.25), round(voll*.88*1.25*.15))):
            self.a.hp, self.c.hp = 30, 40
            self.fuss(self.f); self.pegel(stand)
            self.tu(self.f, "rollenkunst", platz=0, ziel=self.a.id)
            self.assertEqual((self.a.hp-30, self.c.hp-40, self.pegel()), (erster, zweiter, stand-12))
        self.b.hp = 10                                   # nicht in der Gruppe
        self.b.x, self.b.z = self.f.x, self.f.z+1
        self.a.hp, self.c.hp = 30, 100
        self.fuss(self.f); self.pegel(70)
        self.tu(self.f, "rollenkunst", platz=0, ziel=self.a.id)
        self.assertEqual(self.b.hp, 10)

    def test_quellbecken(self):
        self.quell()
        self.b.x, self.b.z = self.f.x, self.f.z+1
        for stand, heil in ((50, 5), (80, 6)):
            self.a.hp, self.b.hp, self.c.hp = 50, 50, 98
            self.fuss(self.f); self.pegel(stand)
            self.tu(self.f, "klassenkunst", platz=2, ziel=0)
            self.assertEqual(len(self.g.becken), 1)
            self.takt(6.5)
            self.assertEqual((self.a.hp, self.b.hp, self.c.hp), (50+heil, 50, 100))
            self.assertEqual(self.g.becken, [])
        # Höchstens eines je Figur, und es geht mit ihr.
        for _ in range(3):
            self.fuss(self.f)
            self.tu(self.f, "klassenkunst", platz=2, ziel=0)
        self.assertEqual(len(self.g.becken), 1)
        self.w.weg(self.f)
        self.assertEqual(self.g.becken, [])

    def test_gezeiten_staerken_und_schwaechen(self):
        self.weg(self.f, 3)
        self.trupp(self.f, self.a)
        self.hin(self.f, self.a)
        self.schaden(self.a, ziel=self.z.id)
        self.pegel(65); self.f.bereit = 0
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.assertEqual(self.g.lage[self.a.id].macht, .05)
        self.takt(.7)
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), round(19*1.05))
        self.fuss(self.f); self.pegel(35)
        self.tu(self.f, "rollenkunst", platz=1, ziel=0)   # senkt um 20
        self.assertEqual(self.pegel(), 15)
        self.assertEqual(self.g.leiden(self.a, 100, self.z), 92)
        self.fuss(self.f); self.pegel(50)
        self.tu(self.f, "rollenkunst", platz=0, ziel=self.z.id)
        self.assertEqual(self.pegel(), 70)

    def test_ausserhalb_des_kampfes_kippt_nur_das_wasser(self):
        self.weg(self.f, 3)
        self.g.voll(self.f).stand = 65.
        self.f.bereit = 0
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.assertNotIn(self.f.id, self.g.lage)

    def test_anzeige(self):
        self.w.meldungen.clear()
        self.tu(self.f, "wege")
        w = self.post(self.f, "wege")[0]
        self.assertEqual((w["kraft"]["lagen"], w["kraft"]["marken"]), (["Ebbe", "Stillwasser", "Flut"], [30, 80]))
        self.assertEqual((self.post(self.f, "wegstand")[0]["stand"], self.post(self.f, "wegstand")[0]["ruhend"]), (50, True))
        for mehr in ("stand", "kraft", "flutstand"):
            self.nein("fremde Zustandsdaten", self.f, "klassenkunst", platz=2, ziel=0, **{mehr:100})


class Glockenhueter(Wegegrund):
    def setUp(self):
        super().setUp()
        self.f = self.w.neu(dict(typ="beitritt", version=1, name="Gorm", rolle="glockenhueter", form="m"))[0]
        self.hin(self.f)
        self.ruhe()

    def klang(self, wert=None):
        v = self.g.voll(self.f)
        if wert is not None:
            v.stand, v.kampf_bis = float(wert), self.w.heute+99
        return v.stand

    def kunst(self, platz, klang, warten=2.6, hp=500):
        self.fuss(self.f)
        self.klang(klang)
        self.z.hp = hp
        self.tu(self.f, "klassenkunst", platz=platz, ziel=self.z.id if platz==3 else 0)
        self.takt(warten)
        return hp-self.z.hp

    def test_hammer_sammelt_klang_nur_bei_treffern(self):
        werte = []
        for _ in range(3):
            self.z.hp, self.f.bereit = 122, 0
            self.tu(self.f, "schlag", ziel=self.z.id)
            self.takt(.4)
            werte.append((122-self.z.hp, self.klang()))
        self.assertEqual([w for w, _ in werte], [30, 30, round(30*3.45/2.35)])
        self.assertEqual([k for _, k in werte], [18, 36, 67])
        self.f.bereit = 0
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.f.x += 9                                    # ausgewichen, kein Treffer
        self.takt(.4)
        self.assertEqual(self.klang(), 67)
        self.klang(95); self.hin(self.f); self.f.bereit = 0
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.takt(.4)
        self.assertEqual(self.klang(), 100)

    def test_nachhall_verbraucht_bis_zur_marke(self):
        k = lambda x:round(x*KRAFT)
        for klang, halle, rest in ((39, 0, 39), (40, 1, 0), (79, 1, 39), (80, 2, 0), (100, 2, 20)):
            self.assertEqual(self.kunst(2, klang), k(2)+halle*k(2*.35), klang)
            self.assertEqual(self.klang(), rest)
        self.assertEqual(self.kunst(3, 80), k(3.1)+2*k(3.1*.35))
        self.assertEqual(self.kunst(5, 80, 3.), 3*k(1.05)+2*k(1.05*1.9*.35))

    def test_doppelte_kunst_bekommt_keinen_zweiten_nachhall(self):
        self.klang(80)
        d = dict(typ="klassenkunst", nr=self.f.nr+1, platz=2, ziel=0)
        self.w.tun(self.f, d)
        with self.assertRaisesRegex(Halt, "anderen oder abgelaufenen"):
            self.w.tun(self.f, dict(d))
        self.assertEqual(len(self.g.spaet), 3)
        self.nein("Noch nicht|lädt", self.f, "klassenkunst", platz=2, ziel=0)
        self.assertEqual((self.klang(), len(self.g.spaet)), (0, 3))

    def test_abgelehnte_kunst_kostet_keinen_klang(self):
        self.klang(80)
        self.f.x += 40
        self.nein("Reichweite", self.f, "klassenkunst", platz=2, ziel=0)
        self.nein("weit weg", self.f, "klassenkunst", platz=3, ziel=self.z.id)
        self.g.voll(self.f).fokus = 0
        self.nein("Fokus", self.f, "klassenkunst", platz=4, ziel=0)
        self.assertEqual(self.klang(), 80)

    def test_klang_verklingt_nur_ausserhalb_des_kampfes(self):
        v = self.g.voll(self.f)
        v.stand, v.kampf_bis = 80., self.w.heute+5
        self.takt(5)
        self.assertAlmostEqual(self.klang(), 80, delta=.9)
        self.takt(5)
        self.assertAlmostEqual(self.klang(), 40, delta=.9)
        self.takt(9)
        self.assertEqual(self.klang(), 0)

    def test_hammerfall_reicht_nur_so_weit_der_arm(self):
        self.z.x, self.z.z = self.f.x-3.2, self.f.z
        self.assertGreater(self.kunst(3, 0), 0)
        _, _, _, ort, *_ = (self.g.spaet or [(0, 0, 0, None)])[0]
        self.fuss(self.f)
        self.tu(self.f, "klassenkunst", platz=3, ziel=self.z.id)
        self.assertAlmostEqual(self.f.x-self.g.spaet[0][3][0], 2.4, 3)

    def test_erster_schlag_unterbricht_der_nachhall_nicht(self):
        self.w.kampf.schlagziel[self.z.id] = (self.w.heute+9, self.f.id, self.f.x, self.f.z)
        self.kunst(2, 40, .4)
        self.assertNotIn(self.z.id, self.w.kampf.schlagziel)
        self.w.kampf.schlagziel[self.z.id] = (self.w.heute+9, self.f.id, self.f.x, self.f.z)
        self.takt(1.5)
        self.assertIn(self.z.id, self.w.kampf.schlagziel)

    def test_klangwand_und_ihr_nachhall(self):
        for nr, f in ((0, 1.), (1, 1.15), (3, .85)):
            self.weg(self.f, nr)
            self.g.lage.clear()
            self.kunst(4, 0, 0)
            self.assertEqual(self.g.lage[self.f.id].schild, round((44+KRAFT*.32)*f))
        self.weg(self.f, 0)
        self.g.lage.clear()
        self.f.x += 40                                   # Auch ohne Gegner legt der Nachhall nach.
        self.kunst(4, 80, 0)
        self.assertEqual(self.g.leiden(self.f, 38), 0)
        self.klang(0)
        self.takt(1.8)
        self.assertEqual(self.g.lage[self.f.id].schild, 48-38+9+9)
        self.g.lage[self.f.id].schild = 60
        self.g.nachlegen(self.f, .09, .62)
        self.assertEqual(self.g.lage[self.f.id].schild, 62)
        self.g.lage[self.f.id].schild = 70
        self.g.nachlegen(self.f, .09, .62)
        self.assertEqual(self.g.lage[self.f.id].schild, 70)

    def test_blocken_bringt_klang(self):
        for nr, n in ((0, 5), (1, 9)):
            self.weg(self.f, nr)
            self.klang(0)
            self.assertEqual(self.g.leiden(self.f, 9), 9)
            self.assertEqual(self.klang(), 0)            # Ohne Schild kein Block.
            self.g.schuetzen(self.f, 50, 5)
            self.g.leiden(self.f, 9)
            self.assertEqual(self.klang(), n)
            self.g.lage.clear()

    def test_bollwerk(self):
        self.weg(self.f, 1)
        self.trupp(self.f, self.a)
        e = self.w.kampf.menge[GEGNER_AB+1]
        e.x, e.z = self.z.x, self.z.z+1
        self.w.kampf.halten(e, 60)
        self.kunst(2, 40)
        self.assertEqual(self.g.lage[self.f.id].schild, 5)
        for _ in range(8): self.g.nachlegen(self.f, .05, .3)
        self.assertEqual(self.g.lage[self.f.id].schild, 30)
        ohne = round(2*KRAFT)+round(2*.35*KRAFT)
        self.assertAlmostEqual(self.g.bann[self.z.id].hass[self.f.id], 4*(ohne+KRAFT*1.5), delta=1)

    def test_segen(self):
        self.weg(self.f, 2)
        self.trupp(self.f, self.a, self.c)
        for h in (self.a, self.b, self.c): h.x, h.z = self.f.x+1, self.f.z
        menge = (20+1.1*KRAFT)*.9
        self.a.hp = 20
        self.klang(0)
        self.tu(self.f, "rollenkunst", platz=0, ziel=self.a.id)
        self.assertEqual((self.a.hp, self.klang()), (20+round(menge), 7))
        self.fuss(self.f); self.klang(90); self.a.hp = 20
        self.tu(self.f, "rollenkunst", platz=0, ziel=self.a.id)
        self.assertEqual(self.klang(), 50)               # höchstens ein Nachhall je Heilung
        self.takt(1.)
        self.assertEqual(self.a.hp, 20+round(menge)+round(menge*.35))
        self.fuss(self.f); self.klang(0)
        self.tu(self.f, "rollenkunst", platz=1, ziel=self.a.id)
        self.assertEqual((self.g.lage[self.a.id].schild, self.klang()), (round(16+.7*KRAFT), 7))
        self.a.hp = self.b.hp = 50; self.c.hp = 98
        self.kunst(2, 80)
        self.assertEqual((self.a.hp, self.b.hp, self.c.hp), (58, 50, 100))  # Bela gehört nicht dazu.

    def test_segen_laeutet_auch_ohne_gegner_in_der_naehe(self):
        self.weg(self.f, 2)
        self.f.x += 40
        self.klang(39)
        self.nein("Reichweite", self.f, "klassenkunst", platz=2, ziel=0)
        self.f.hp = 50
        self.kunst(2, 40)
        self.assertEqual(self.f.hp, 54)

    def test_nachheilung_endet_mit_der_figur(self):
        self.weg(self.f, 2)
        self.trupp(self.f, self.a)
        self.a.x, self.a.z, self.a.hp = self.f.x+1, self.f.z, 20
        for wer in (self.a, self.f):
            self.fuss(self.f); self.klang(40)
            self.tu(self.f, "rollenkunst", platz=0, ziel=self.a.id)
            self.assertEqual(len(self.g.nachheilen), 1)
            hp = self.a.hp
            self.w.weg(wer)
            self.takt(1.)
            self.assertEqual((self.a.hp, self.g.nachheilen, self.w.gesperrt), (hp, [], False))
            if wer is self.a:
                self.a = self.w.neu(dict(typ="beitritt", version=1, name="Finja", rolle="magie", form="w"))[0]
                self.trupp(self.f, self.a)
                self.a.x, self.a.z, self.a.hp = self.f.x+1, self.f.z, 20

    def test_laeuterung_dreimal_nur_fuer_sich(self):
        self.weg(self.f, 3)
        self.hin(self.f, self.a)
        nh = round(2*.35*1.3*KRAFT)
        self.assertEqual(self.kunst(2, 80, 2.1), round(2*KRAFT)+nh+round(nh*1.04))
        self.assertEqual(self.g.bann[self.z.id].rein[self.f.id][0], 2)
        self.kunst(2, 80, 2.1)
        self.assertEqual(self.g.bann[self.z.id].rein[self.f.id][0], 3)
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), 19)
        self.g.vorrat.pop(self.f.id)
        self.assertEqual(self.schaden(self.f, warten=.4, ziel=self.z.id), round(30*.83*1.12))
        self.takt(7.5)
        self.assertEqual(self.schaden(self.f, warten=.4, ziel=self.z.id), round(30*.83))

    def test_handglocke_trifft_nur_nach_vorn(self):
        k = self.w.kampf
        e, hinten = k.menge[GEGNER_AB+1], k.menge[GEGNER_AB+2]
        e.x, e.z, hinten.x, hinten.z = self.z.x-1, self.z.z+.5, self.f.x+1, self.f.z
        for v in (e, hinten): k.halten(v, 60)
        self.tu(self.f, "kunst", ziel=self.z.id)
        self.takt(.4)
        self.assertEqual((self.z.hp, e.hp, hinten.hp, self.klang()), (103, 103, 122, 15))
        self.assertEqual(self.g.lage[self.f.id].schild, round(10+.3*KRAFT))
        self.assertGreater(self.g.bann[e.id].langsam_bis, self.w.heute+2)

    def test_im_duell_kein_klang(self):
        self.w.kampf.frei = lambda a, b:True
        self.a.x, self.a.z = self.f.x+2, self.f.z
        self.a.duel, self.f.duel = self.f.id, self.a.id
        for typ in ("schlag", "kunst"):
            self.f.bereit = 0
            self.tu(self.f, typ, ziel=self.a.id)
            self.takt(.4)
        self.assertEqual((self.klang(), self.g.lage.get(self.f.id)), (0, None))

    def test_wegwechsel_loescht_nachhalle(self):
        self.klang(80)
        self.tu(self.f, "klassenkunst", platz=2, ziel=0)
        self.g.loeschen(self.f.id)
        self.assertEqual(self.g.spaet, [])


class Spielmann(Wegegrund):
    """Der Schlag fällt bei jedem Vielfachen von 1,2 s der Serveruhr."""
    def setUp(self):
        super().setUp()
        self.f = self.w.neu(dict(typ="beitritt", version=1, name="Gorm", rolle="spielmann", form="m"))[0]
        self.hin(self.f)
        self.ruhe()
        self.auf(.6)

    def auf(self, seit):
        """Stellt die Uhr auf `seit` Sekunden nach einem Schlag."""
        rest = (seit-self.w.heute)%1.2
        if rest>1e-6 and 1.2-rest>1e-6:
            self.w.tick(rest, self.w.heute+rest)

    def hoehe(self, wert=None, kampf=99):
        v = self.g.voll(self.f)
        if wert is not None:
            v.stand, v.kampf_bis = float(wert), self.w.heute+kampf
        return v.stand

    def kunst(self, platz, takt, seit=.6, warten=1.6, hp=500):
        self.auf(seit)
        self.fuss(self.f)
        self.hoehe(takt)
        self.z.hp = hp
        self.tu(self.f, "klassenkunst", platz=platz, ziel=self.z.id if platz==3 else 0)
        nach = self.hoehe()
        self.takt(warten)
        return hp-self.z.hp, nach

    def test_nur_treffer_heben_den_takt(self):
        werte = []
        for _ in range(3):
            self.hoehe(0)
            self.z.hp, self.f.bereit = 122, 0
            self.tu(self.f, "schlag", ziel=self.z.id)
            self.takt(.3)
            werte.append((122-self.z.hp, self.hoehe()))
        self.assertEqual([w for w, _ in werte], [26, 26, round(26*3/2.05)])
        for (_, k), soll in zip(werte, (7.3, 7.3, 12.1)): self.assertAlmostEqual(k, soll, delta=.01)
        self.hoehe(0); self.f.bereit = 0
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.f.x += 9                                    # ausgewichen, kein Treffer
        self.takt(.4)
        self.assertEqual(self.hoehe(), 0)

    def test_takt_sinkt_oben_schneller_und_nach_dem_kampf(self):
        v = self.g.voll(self.f)
        def nach(stand, kampf, s):
            v.stand, v.seit, v.kampf_bis = float(stand), self.w.heute, self.w.heute+kampf
            self.w.heute += s
            return round(self.g.voll(self.f).stand, 3)
        self.assertEqual(nach(50, 99, 2), 40)
        self.assertEqual(nach(100, 99, 2), 72)
        self.assertEqual(nach(74, 99, 3), 50)            # 1 s zu 14, 2 s zu 5
        self.assertEqual(nach(50, 1, 2), 31)             # 1 s zu 5, dann 1 s Ruhe zu 14
        self.assertEqual(nach(50, -3, 2), 22)
        self.assertEqual(nach(10, 99, 60), 0)

    def test_auf_den_schlag_doppelter_takt_und_mehr_kraft(self):
        daneben = round(1.95*KRAFT), 12
        drauf = round(1.95*KRAFT*1.15), 26
        for seit, soll in ((.6, daneben), (0, drauf), (.15, drauf), (1.05, drauf), (.25, daneben), (.95, daneben)):
            self.assertEqual(self.kunst(2, 0, seit), soll, seit)
        self.assertEqual(self.kunst(3, 0)[0], round(3*KRAFT))
        self.assertEqual(self.kunst(3, 0, 0)[0], round(3*KRAFT*1.15))
        self.assertEqual(self.kunst(5, 0, 0)[0], 3*round(1.05*KRAFT*1.15))
        self.assertEqual(self.kunst(5, 100)[1], 100)     # nichts wird verbraucht
        for nr, seit, f in ((0, .6, 1.), (0, 0, 1.15), (3, .6, .9)):
            self.weg(self.f, nr); self.g.lage.clear()
            self.kunst(4, 0, seit, 0)
            self.assertEqual(self.g.lage[self.f.id].schild, round((44+KRAFT*.32)*f))

    def test_abgelehnte_und_doppelte_kunst_hebt_nichts(self):
        self.fuss(self.f); self.hoehe(0)
        self.f.x += 40
        self.g.voll(self.f).kampf_bis = 0
        self.nein("Reichweite", self.f, "klassenkunst", platz=2, ziel=0)
        self.assertEqual(self.hoehe(), 0)
        self.hoehe(0)                                    # im Kampf geht es ins Leere
        auftrag = dict(typ="klassenkunst", platz=2, ziel=0, nr=self.f.nr+1)
        self.w.tun(self.f, dict(auftrag))
        with self.assertRaises(Halt): self.w.tun(self.f, dict(auftrag))
        self.assertEqual(self.hoehe(), 12)
        self.nein("Noch nicht|lädt", self.f, "klassenkunst", platz=2, ziel=0)
        self.assertEqual(self.hoehe(), 12)

    def test_schriller_ton(self):
        k = self.w.kampf
        e, hinten = k.menge[GEGNER_AB+1], k.menge[GEGNER_AB+2]
        e.x, e.z, hinten.x, hinten.z = self.z.x-1, self.z.z+.5, self.f.x+1, self.f.z
        for v in (e, hinten): k.halten(v, 60)
        for seit, schaden, takt in ((.6, 18, 12), (0, round(18*1.15), 26)):
            self.auf(seit); self.fuss(self.f); self.hoehe(0); self.g.lage.clear(); k.kunstzeit.clear()
            self.z.hp = e.hp = hinten.hp = 122
            self.tu(self.f, "kunst", ziel=self.z.id)
            self.assertEqual(self.hoehe(), takt)
            self.takt(.3)
            self.assertEqual((122-self.z.hp, 122-e.hp, 122-hinten.hp), (schaden, schaden, 0))
            self.assertEqual(self.g.lage[self.f.id].schild, round(8+.3*KRAFT))

    def schlag(self, takt):
        """Ein einziger Schlag bei dieser Takthöhe."""
        self.auf(1.1)
        self.hoehe(takt)
        self.w.meldungen.clear()
        self.takt(.2)

    def test_taktgeber(self):
        self.weg(self.f, 1)
        self.trupp(self.f, self.a, self.c)
        for h, d in ((self.a, 13), (self.b, 1), (self.c, 15)): h.x, h.z = self.f.x+d, self.f.z
        macht = lambda h:self.g.lage[h.id].macht if h.id in self.g.lage and self.g.lage[h.id].macht_bis>self.w.heute else 0
        for takt, soll in ((50, 0), (75, .05), (100, .08)):
            self.g.lage.clear()
            self.schlag(takt)
            self.assertEqual([macht(h) for h in (self.f, self.a, self.b, self.c)], [soll, soll, 0, 0], takt)
        self.takt(1.5)                                   # der nächste Schlag hält die Wirkung
        self.assertGreater(macht(self.f), 0)
        self.hoehe(0); self.takt(1.7)
        self.assertEqual(macht(self.f), 0)
        l = self.g.gestalt(self.a)                       # Marschlied und Bannerruf bleiben unberührt
        l.macht, l.macht_bis = .1, self.w.heute+5
        bis = l.macht_bis
        self.schlag(100)
        self.assertEqual((l.macht, l.macht_bis), (.1, bis))

    def test_trostlied(self):
        self.weg(self.f, 2)
        self.trupp(self.f, self.a, self.c)
        for h, d in ((self.a, 8), (self.b, 1), (self.c, 10)): h.x, h.z, h.hp = self.f.x+d, self.f.z, 50
        for _ in range(10): self.schlag(75)
        self.assertEqual((self.a.hp, self.b.hp, self.c.hp, self.f.hp), (58, 50, 50, 100))   # 10 mal 0,8
        for _ in range(10): self.schlag(100)
        self.assertEqual(self.a.hp, 70)                  # 10 mal 1,2
        for _ in range(3): self.schlag(50)
        self.assertEqual(self.a.hp, 70)
        self.fuss(self.f); self.hoehe(0); self.a.hp = 20
        self.tu(self.f, "rollenkunst", platz=0, ziel=self.a.id)
        self.assertEqual((self.a.hp, self.hoehe()), (20+round((20+1.1*KRAFT)*.9), 8))
        self.fuss(self.f); self.hoehe(0)
        self.tu(self.f, "rollenkunst", platz=1, ziel=self.a.id)
        self.assertEqual((self.g.lage[self.a.id].schild, self.hoehe()), (round(16+.7*KRAFT), 8))
        self.a.hp = 99
        for _ in range(3): self.schlag(100)
        self.assertEqual(self.a.hp, 100)
        self.g.loeschen(self.a.id)
        self.assertFalse([k for k in self.g.trostrest if self.a.id in k])

    def test_klingentanz(self):
        self.weg(self.f, 3)
        fern = self.w.kampf.menge[GEGNER_AB+1]
        fern.x, fern.z = self.f.x-6, self.f.z
        self.w.kampf.halten(fern, 60)
        for takt, soll in ((50, 0), (75, round(.42*KRAFT*klassen.TIERBISS)), (100, round(.68*KRAFT*klassen.TIERBISS))):
            self.z.hp = fern.hp = 122
            self.schlag(takt)
            self.assertEqual((122-self.z.hp, 122-fern.hp), (soll, 0), takt)
            self.assertLess(self.hoehe(), takt)          # Der Schlag selbst hebt den Takt nicht.

    def test_ohne_kampf_ohne_waffe_im_duell_kein_schlag(self):
        self.weg(self.f, 3)
        for stoeren in ("ruhe", "waffe", "duell", "tot"):
            getragen, self.z.hp = self.f.getragen, 122
            self.auf(1.1); self.hoehe(100, 0 if stoeren=="ruhe" else 99)
            if stoeren=="waffe": self.f.getragen &= ~8
            if stoeren=="duell": self.f.duel = self.a.id
            if stoeren=="tot": self.f.hp = 0
            with patch.object(self.w.kampf, "treffen", side_effect=AssertionError(stoeren)):
                self.g.tick(.1)
                self.w.heute += .2
                self.g.tick(.2)
            self.f.getragen, self.f.duel, self.f.hp = getragen, 0, 100

    def test_schlag_faellt_auch_bei_stockendem_takt_einmal(self):
        self.weg(self.f, 3)
        for dt in (.05, .1, .37, 1.):
            self.auf(.6); self.hoehe(75); self.z.hp = 500
            n, bis = 0, self.w.heute+12
            while self.w.heute<bis-1e-6:
                self.g.voll(self.f).stand = 75.
                vor = self.z.hp
                self.w.tick(min(dt, .1), self.w.heute+dt)   # Der Server kürzt lange Takte, die Uhr läuft weiter.
                n += self.z.hp<vor
            self.assertIn(n, (10, 11), dt)

    def test_meldung_nennt_den_naechsten_schlag(self):
        self.auf(.9)
        self.w.meldungen.clear()
        self.g.zeigen(self.f)
        self.assertAlmostEqual(self.post(self.f, "wegstand")[-1]["schlag"], .3, 2)
        kraft = self.post(self.f, "wege")[-1]["kraft"]
        self.assertEqual((kraft["schlag"], kraft["fenster"], kraft["sinken"], kraft["marken"]), (1.2, .2, [5, 14], [60, 90]))
        self.g.zeigen(self.c)
        self.assertNotIn("schlag", self.post(self.c, "wegstand")[-1])


class Schattenklinge(Wegegrund):
    def setUp(self):
        super().setUp()
        self.f = self.w.neu(dict(typ="beitritt", version=1, name="Gorm", rolle="schattenklinge", form="m"))[0]
        self.hin(self.f)
        self.ruhe()

    def hoehe(self, wert=None):
        v = self.g.voll(self.f)
        if wert is not None:
            v.stand, v.kampf_bis = float(wert), self.w.heute+99
        return v.stand

    def kunst(self, platz, schatten, warten=1.6, hp=2000):
        self.fuss(self.f)
        self.hoehe(schatten)
        self.z.hp = hp
        self.tu(self.f, "klassenkunst", platz=platz, ziel=self.z.id if platz==3 else 0)
        nach = self.hoehe()
        self.takt(warten)
        return hp-self.z.hp, nach

    def stich(self, schatten=None):
        if schatten is not None: self.hoehe(schatten)
        self.z.hp, self.f.bereit = 500, 0
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.takt(.3)
        return 500-self.z.hp, round(self.hoehe(), 1)

    def nebel(self): return self.g.gestalt(self.f).nebel_bis>self.w.heute

    def test_stiche_sammeln_und_verraten(self):
        self.assertEqual([self.stich() for _ in range(3)], [(15, 12.8), (15, 25.6), (round(15*2.1/1.2), 48.)])
        self.w.meldungen.clear()
        self.assertEqual(self.stich(95)[1], 30)          # Wer das Fenster verpasst, wird gesehen.
        self.assertIn("gesehen", [d["art"] for d in self.post(self.f, "wegwirkung")])
        self.hoehe(50); self.f.bereit = 0
        self.tu(self.f, "schlag", ziel=self.z.id)
        self.f.x += 9
        self.takt(.4)
        self.assertEqual(self.hoehe(), 50)

    def test_schatten_verfliegt_nur_in_ruhe(self):
        v = self.g.voll(self.f)
        v.stand, v.kampf_bis = 60., self.w.heute+2
        self.takt(2)
        self.assertAlmostEqual(self.hoehe(), 60, delta=1.1)
        self.takt(3)
        self.assertAlmostEqual(self.hoehe(), 30, delta=1.1)
        self.takt(5)
        self.assertEqual(self.hoehe(), 0)

    def test_fenster_oeffnet_verbraucht_und_trifft_haerter(self):
        for nr, offen in ((0, 1.5), (1, 1.65), (2, 1.5)):
            self.weg(self.f, nr)
            for platz, kraft, zahl in ((2, 2.6, 1), (5, 1.35, 5)):
                self.g.bann.clear()
                self.assertEqual(self.kunst(platz, 69, 1.4 if nr==2 else 1.6)[1], 69)
                if nr!=2:
                    self.assertEqual(self.kunst(platz, 69), (zahl*round(kraft*KRAFT*.8), 69))
                    self.assertEqual(self.kunst(platz, 70), (zahl*round(kraft*KRAFT*offen), 30))
        self.weg(self.f, 0)
        self.assertEqual(self.kunst(4, 80, 0)[1], 80)    # Die Rauchhülle verbraucht nichts.

    def test_abgelehnte_kunst_kostet_nichts(self):
        self.fuss(self.f); self.hoehe(80)
        self.f.x += 40
        von = self.f.x, self.f.z
        self.nein("Reichweite", self.f, "klassenkunst", platz=2, ziel=0)
        self.nein("weit weg", self.f, "klassenkunst", platz=3, ziel=self.z.id)
        self.assertEqual((self.hoehe(), self.f.x, self.f.z), (80, *von))

    def test_schattenstoss_springt_hinter_das_ziel(self):
        k = self.w.kampf
        neben, fern = k.menge[GEGNER_AB+1], k.menge[GEGNER_AB+2]
        neben.x, neben.z, fern.x, fern.z = self.z.x, self.z.z+1, self.z.x, self.z.z+6
        for x in (neben, fern): k.halten(x, 60)
        self.f.x, self.f.z = self.z.x+8, self.z.z
        neben.hp = fern.hp = 500
        self.assertEqual(self.kunst(3, 0, .5)[0], round(8*KRAFT*.8))
        self.assertEqual((500-neben.hp, 500-fern.hp), (round(8*KRAFT*.8*.4), 0))
        self.assertAlmostEqual(self.f.x, self.z.x-.85-k.dick(self.z), 3)
        self.assertLessEqual(len(self.f.zugang), 52)
        # Hinten steht jemand: davor. Auch davor kein Platz: stehen bleiben, der Stoß geht ins Leere.
        ab = .85+k.dick(self.z)
        self.c.x, self.c.z = self.z.x-ab, self.z.z
        self.f.x, self.f.z = self.z.x+8, self.z.z
        self.assertGreater(self.kunst(3, 0, .5)[0], 0)
        self.assertAlmostEqual(self.f.x, self.z.x+ab, 3)
        self.d.x, self.d.z = self.z.x+ab, self.z.z
        self.f.x, self.f.z = self.z.x+8, self.z.z
        self.assertEqual(self.kunst(3, 0, .5)[0], 0)
        self.assertEqual(self.f.x, self.z.x+8)

    def test_sprung_nie_durch_ein_hindernis(self):
        wand = self.z.x+4
        alt = self.w.beschraenke
        self.w.beschraenke = lambda h, x, z:(h.x, h.z) if (h.x-wand)*(x-wand)<=0 else (x, z)
        self.addCleanup(setattr, self.w, "beschraenke", alt)
        self.f.x, self.f.z = self.z.x+8, self.z.z
        self.kunst(3, 0, .1)
        self.assertEqual((self.f.x, self.f.z), (self.z.x+8, self.z.z))
        self.w.beschraenke = lambda h, x, z:(h.x, h.z) if x<self.z.x-.2 else (x, z)     # nur hinter dem Ziel zu
        self.kunst(3, 0, .1)
        self.assertGreater(self.f.x, self.z.x)
        self.assertLess(self.f.x, self.z.x+3)

    def test_mit_wagen_kein_sprung_und_kein_satz(self):
        with patch.object(self.g, "beladen", return_value=True):
            self.fuss(self.f)
            self.nein("Wagen", self.f, "klassenkunst", platz=3, ziel=self.z.id)
            x = self.f.x = self.z.x+3.4
            self.tu(self.f, "kunst", ziel=self.z.id)
            self.takt(.3)
            self.assertEqual(self.f.x, x)

    def test_nachsetzen(self):
        self.hoehe(0); self.z.hp = 122
        self.f.x = self.z.x+2.7+1+self.w.kampf.dick(self.z)
        self.nein("weit weg", self.f, "schlag", ziel=self.z.id)
        vorher = self.f.x
        self.tu(self.f, "kunst", ziel=self.z.id)
        self.takt(.3)
        self.assertEqual((122-self.z.hp, self.hoehe()), (21, 10))
        self.assertAlmostEqual(vorher-self.f.x, 1.1, 3)
        self.assertGreater(self.g.bann[self.z.id].langsam_bis, self.w.heute+1)

    def test_gift(self):
        self.weg(self.f, 2)
        self.hin(self.f, self.a)
        je = KRAFT*klassen.TIERBISS*.095
        for n in range(7): self.stich()
        g = self.g.bann[self.z.id].gift[self.f.id]
        self.assertEqual(g.stufen, 5)
        self.z.hp, g.takt, g.rest, g.bis = 500, 1., 0., self.w.heute+99
        self.takt(10)
        self.assertAlmostEqual(500-self.z.hp, 10*5*je, delta=1.01)
        self.z.hp, g.takt, g.rest, g.schub_bis = 500, 1., 0., self.w.heute+99
        self.takt(10)
        self.assertAlmostEqual(500-self.z.hp, 20*5*je, delta=1.01)
        self.assertEqual(g.stufen, 5)
        g.bis = self.w.heute+99                          # Gift vergiftet nicht und verlängert sich nicht
        bis = g.bis
        self.takt(3)
        self.assertEqual(g.bis, bis)
        self.assertEqual(set(self.g.bann[self.z.id].gift), {self.f.id})
        g.bis = self.w.heute+.05
        self.takt(.2)
        self.assertEqual(self.g.bann[self.z.id].gift, {})
        self.kunst(2, 70, .5)
        self.assertGreater(self.g.bann[self.z.id].gift[self.f.id].schub_bis, self.w.heute+3)
        self.g.bann.clear()
        self.kunst(2, 69, .5)
        self.assertEqual(self.g.bann[self.z.id].gift[self.f.id].schub_bis, 0)

    def test_gift_endet_mit_der_figur_und_dem_gegner(self):
        self.weg(self.f, 2)
        self.stich()
        self.f.hp = 0
        self.takt(.1)
        self.assertEqual(self.g.bann[self.z.id].gift, {})
        self.f.hp = 100
        self.stich()
        self.w.weg(self.f)
        self.assertEqual(self.g.bann[self.z.id].gift, {})
        self.f = self.w.neu(dict(typ="beitritt", version=1, name="Wenzel", rolle="schattenklinge", form="m"))[0]
        self.weg(self.f, 2); self.hin(self.f)
        self.stich()
        g = self.g.bann[self.z.id].gift[self.f.id]
        self.z.hp, g.rest, g.takt = 1, 1., .05
        gold = self.w.buch._konto(self.f.id).gold
        self.takt(.2)                                    # Gift tötet und zählt wie ein Hieb, genau einmal.
        self.assertNotIn(self.z.id, self.w.kampf.menge)
        self.assertNotIn(self.z.id, self.g.bann)
        runde = self.w.kampf.leben[self.z.id].runde
        nach = self.w.buch._konto(self.f.id).gold
        self.takt(2)
        self.assertEqual((self.w.kampf.leben[self.z.id].runde, self.w.buch._konto(self.f.id).gold, self.w.gesperrt), (runde, nach, False))
        self.assertGreaterEqual(nach, gold)

    def test_nebeltanz_zaehlt_statt_zu_wuerfeln(self):
        self.weg(self.f, 3)
        self.hoehe(0)
        self.f.hp = 50
        schlaege = [self.g.leiden(self.f, 10, self.z) for _ in range(10)]
        self.assertEqual((schlaege.count(0), schlaege.count(10)), (1, 9))
        self.assertEqual((self.f.hp, self.hoehe()), (51, 6))
        self.assertAlmostEqual(self.g.bann[self.z.id].hass[self.f.id], KRAFT*2.5*4)
        self.g.gestalt(self.f).nebel_bis = self.w.heute+9
        self.assertEqual([self.g.leiden(self.f, 10, self.z) for _ in range(12)].count(0), 3)
        self.hoehe(97)
        for _ in range(3): self.g.leiden(self.f, 10, self.z)
        self.assertEqual(self.hoehe(), 97)               # verrät nie
        self.assertEqual([self.g.leiden(self.f, 10) for _ in range(10)], [10]*10)   # Gift und Brand treffen immer
        self.weg(self.f, 1)
        self.assertEqual([self.g.leiden(self.f, 10, self.z) for _ in range(10)], [10]*10)

    def test_nebel_entsteht(self):
        self.weg(self.f, 3)
        self.kunst(2, 69, .5); self.assertFalse(self.nebel())
        self.kunst(2, 70, .5); self.assertTrue(self.nebel())
        self.takt(2.5); self.assertFalse(self.nebel())
        self.f.x += 40
        self.kunst(4, 0, 3.8); self.assertTrue(self.nebel())
        self.takt(.4); self.assertFalse(self.nebel())
        self.weg(self.f, 1); self.hin(self.f)
        self.kunst(2, 70, .5); self.assertFalse(self.nebel())

    def test_rauchhuelle(self):
        for nr, f in ((0, 1.), (3, 1.15)):
            self.weg(self.f, nr); self.g.lage.clear(); self.g.bann.clear()
            self.kunst(4, 0, 0)
            self.assertEqual(self.g.lage[self.f.id].schild, round((30+KRAFT*.32)*f))
            self.assertGreater(self.g.bann[self.z.id].langsam_bis, self.w.heute+1.9)

    def test_ausweichen_aus_der_warnflaeche(self):
        for rest, vorher, nachher, nebel in ((.3, 10, 70, True), (.3, 60, 80, True), (.7, 10, 30, True), (None, 10, 10, False), (.3, 95, 95, True)):
            self.weg(self.f, 3); self.hin(self.f); self.g.lage.clear(); self.fuss(self.f)
            self.hoehe(vorher)
            self.w.kampf.schlagziel.clear()
            if rest: self.w.kampf.schlagziel[self.z.id] = (self.w.heute+rest, self.f.id, self.f.x, self.f.z)
            self.tu(self.f, "ausweichen", x=1, z=0)
            self.assertEqual((self.hoehe(), self.nebel()), (nachher, nebel), rest)
        self.fuss(self.a)                                # Anderen Klassen bringt es nichts.
        self.hin(self.a)
        self.w.kampf.schlagziel[self.z.id] = (self.w.heute+.3, self.a.id, self.a.x, self.a.z)
        self.tu(self.a, "ausweichen", x=1, z=0)

    def test_im_duell_kein_schatten_kein_gift(self):
        self.weg(self.f, 2)
        self.w.kampf.frei = lambda a, b:True
        self.a.x, self.a.z = self.f.x+2, self.f.z
        self.a.duel, self.f.duel = self.f.id, self.a.id
        for typ in ("schlag", "kunst"):
            self.f.bereit = 0
            self.tu(self.f, typ, ziel=self.a.id)
            self.takt(.4)
        self.assertEqual((self.hoehe(), self.g.bann.get(self.a.id)), (0, None))

    def test_anzeige(self):
        self.weg(self.f, 3)
        self.w.meldungen.clear()
        self.g.zeigen(self.f)
        self.assertEqual(self.post(self.f, "wegstand")[-1]["nebel"], 0)
        kraft = self.post(self.f, "wege")[-1]["kraft"]
        self.assertEqual((kraft["marken"], kraft["verbrauch"], kraft["rest"]), ([35, 70], 40, 30))
        self.weg(self.f, 2)
        self.w.meldungen.clear()
        self.stich()
        self.assertEqual(self.post(self.f, "gegnerlage")[-1]["gift"], 1)


class Rollen(Wegegrund):
    def test_heiler(self):
        self.weg(self.a, 1)
        self.nein("unverletzt", self.a, "rollenkunst", platz=0, ziel=0)
        self.c.hp = 40
        self.nein("deiner Gruppe", self.a, "rollenkunst", platz=0, ziel=self.c.id)
        self.trupp(self.a, self.c)
        self.tu(self.a, "rollenkunst", platz=0, ziel=self.c.id)
        self.assertEqual(self.c.hp, 40+round(20+1.1*KRAFT))
        self.nein("Noch nicht", self.a, "rollenkunst", platz=0, ziel=self.c.id)
        self.takt(.5)
        self.nein("lädt", self.a, "rollenkunst", platz=0, ziel=self.c.id)
        self.tu(self.a, "rollenkunst", platz=1, ziel=self.c.id)
        self.assertEqual(self.g.lage[self.c.id].schild, round(16+.7*KRAFT))
        self.takt(.5)
        self.nein("nichts zu reinigen", self.a, "rollenkunst", platz=2, ziel=self.c.id)

    def test_heilung_geht_nie_ueber_das_volle_leben(self):
        self.weg(self.a, 1)
        self.a.hp = 95
        self.tu(self.a, "rollenkunst", platz=0, ziel=0)
        self.assertEqual(self.a.hp, 100)

    def test_heilen_zaehlt_als_beitrag(self):
        self.weg(self.a, 1)
        self.trupp(self.a, self.c)
        self.hin(self.c, self.a)
        self.ruhe()
        self.schaden(self.c, ziel=self.z.id)
        self.c.hp = 50
        self.fuss(self.a)
        self.tu(self.a, "rollenkunst", platz=0, ziel=self.c.id)
        self.assertGreaterEqual(self.z.beitraege[str(self.a.id)], 6)

    def test_tank_zieht_den_gegner(self):
        self.weg(self.c, 1)
        self.trupp(self.a, self.c)
        self.hin(self.a, self.c)
        self.c.z += 4  # der Heiler oder Zauberer steht näher
        self.schaden(self.a, ziel=self.z.id)
        self.takt(2.)
        self.w.meldungen.clear()
        self.w.kampf.hiebe.clear()
        self.fuss(self.c)
        self.tu(self.c, "rollenkunst", platz=0, ziel=self.z.id)
        self.w.kampf.schlagziel.clear()
        self.takt(.7)  # Er läuft erst zu ihm hin.
        self.assertEqual(self.w.kampf.schlagziel[self.z.id][1], self.c.id)

    def gerufen(self):
        """Die Kriegerin c ruft, a hat danach viel mehr Bedrohung. Liefert den Bann des Gegners."""
        self.weg(self.a, 1)
        self.weg(self.c, 1)
        self.trupp(self.a, self.c)
        self.hin(self.a, self.c)
        self.schaden(self.a, ziel=self.z.id)
        self.fuss(self.c)
        self.tu(self.c, "rollenkunst", platz=0, ziel=self.z.id)
        self.g.hassen(self.a, self.z, 1000)
        return self.g.bann[self.z.id]

    def test_ruf_haelt_den_vorsprung(self):
        b = self.gerufen()
        self.assertAlmostEqual(b.hass[self.c.id], 1.1*b.hass[self.a.id])
        b.hass[self.c.id] = 1.
        self.assertIs(self.g.ziele(self.z, [self.a, self.c])[0], self.c)
        self.assertAlmostEqual(b.hass[self.c.id], 1.1*b.hass[self.a.id])
        # Wer schon weiter vorn liegt, bekommt nichts dazu.
        b.hass[self.c.id] = 5000.
        self.g.ziele(self.z, [self.a, self.c])
        self.assertEqual(b.hass[self.c.id], 5000)

    def test_nach_dem_ruf_bleibt_er_dran_und_kann_ueberholt_werden(self):
        b = self.gerufen()
        self.w.heute = b.zwang_bis
        self.assertIs(self.g.ziele(self.z, [self.a, self.c])[0], self.c)
        vor = b.hass[self.c.id]
        self.g.hassen(self.a, self.z, vor)
        self.assertEqual(b.hass[self.c.id], vor)
        self.assertIs(self.g.ziele(self.z, [self.a, self.c])[0], self.a)

    def test_ruf_endet_mit_dem_fall_des_rufenden(self):
        b = self.gerufen()
        vor, self.c.hp = b.hass[self.c.id], 0
        self.g.hassen(self.a, self.z, 1000)
        self.assertEqual(b.hass[self.c.id], vor)
        self.g.hassen(self.b, self.z, 9000)
        self.assertEqual(self.g.ziele(self.z, [self.a, self.b]), [self.b, self.a])  # Nach Bedrohung, nicht nach Entfernung.
        self.c.hp = 50
        self.assertIs(self.g.ziele(self.z, [self.a, self.b, self.c])[0], self.b)
        self.assertEqual(b.hass[self.c.id], vor)

    def test_ruf_endet_beim_abmelden(self):
        b = self.gerufen()
        self.w.weg(self.c)
        self.g.hassen(self.a, self.z, 10)
        self.assertNotIn(self.c.id, b.hass)

    def test_deckung_teilt_den_schaden(self):
        self.weg(self.c, 1)
        self.nein("Wähle zuerst", self.c, "rollenkunst", platz=2, ziel=0)
        self.trupp(self.a, self.c)
        self.tu(self.c, "rollenkunst", platz=2, ziel=self.a.id)
        self.assertEqual((self.g.leiden(self.a, 20), self.c.hp), (10, 93))
        self.c.hp = 2
        self.g.leiden(self.a, 90)
        self.assertEqual(self.c.hp, 1)
        self.takt(6.2)
        self.assertEqual(self.g.leiden(self.a, 20), 20)

    def test_unterstuetzung(self):
        self.ruhe()
        self.weg(self.c, 3)
        self.weg(self.d, 3)
        self.trupp(self.a, self.c, self.d)
        self.hin(self.a, self.c, self.d)
        self.tu(self.c, "rollenkunst", platz=1, ziel=0)
        self.fuss(self.d)
        self.tu(self.d, "rollenkunst", platz=1, ziel=0)
        self.assertEqual(self.g.lage[self.a.id].macht, .1)  # zwei gleiche Wirkungen stapeln nicht
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), round(19*1.1*1.05))
        self.fuss(self.c)
        self.tu(self.c, "rollenkunst", platz=0, ziel=self.z.id)
        self.assertEqual(self.schaden(self.a, ziel=self.z.id), round(19*1.1*1.05*1.08))
        self.assertEqual(self.g.leiden(self.a, 100, self.z), 88)
        self.fuss(self.c)
        self.g.voll(self.a).fokus = 10
        self.tu(self.c, "rollenkunst", platz=2, ziel=self.a.id)
        self.assertEqual(self.g.leiden(self.a, 100), 80)
        self.assertEqual(round(self.g.voll(self.a).fokus), 35)

    def test_spaeher_hat_eigene_kuenste(self):
        self.weg(self.b, 3)
        self.assertEqual([q.name for q in klassen.kuenste(self.b)], ["Zielmarke", "Rückenwind", "Rauchschleier", "Aufhelfen"])

    def test_unterbrechen_und_festhalten(self):
        self.hin(self.b, d=5)
        self.nein("holt gerade nicht aus", self.b, "rollenkunst", platz=0, ziel=self.z.id)
        self.w.kampf.schlagziel[self.z.id] = (self.w.heute+.8, self.b.id, self.b.x, self.b.z)
        self.tu(self.b, "rollenkunst", platz=0, ziel=self.z.id)
        self.assertNotIn(self.z.id, self.w.kampf.schlagziel)
        self.assertTrue(self.post(self.b, "unterbrochen"))
        self.takt(.5)
        self.tu(self.b, "rollenkunst", platz=1, ziel=self.z.id)
        self.assertAlmostEqual(self.w.kampf.fessel[self.z.id]-self.w.heute, 2.5, delta=.1)

    def test_sternfessel_loest_sich_beim_treffer(self):
        self.hin(self.a, d=5)
        self.tu(self.a, "rollenkunst", platz=1, ziel=self.z.id)
        self.takt(1.)
        self.assertGreater(self.w.kampf.fessel[self.z.id], self.w.heute+4)
        self.tu(self.a, "schlag", ziel=self.z.id)
        self.takt(.7)
        self.assertLess(self.w.kampf.fessel.get(self.z.id, 0), self.w.heute+.1)

    def test_zuruecknehmen(self):
        self.ruhe()
        self.hin(self.a, self.c)
        self.nein("Allein", self.a, "rollenkunst", platz=2, ziel=0)
        self.trupp(self.a, self.c)
        self.schaden(self.a, ziel=self.z.id)
        vor = self.g.bann[self.z.id].hass[self.a.id]
        self.takt(.2)
        self.tu(self.a, "rollenkunst", platz=2, ziel=0)
        self.assertAlmostEqual(self.g.bann[self.z.id].hass[self.a.id], vor*.4)


class Missbrauch(Wegegrund):
    def test_erfundene_angaben(self):
        for f in (dict(platz=4, ziel=0), dict(platz=-1, ziel=0), dict(platz="0", ziel=0), dict(platz=0, ziel=-5), dict(platz=True, ziel=0), dict(ziel=0)):
            self.nein("Ungültig", self.a, "rollenkunst", **f)
        self.nein("Ungültig", self.a, "klassenkunst", platz=1, ziel=0)
        for mehr in ("schaden", "fokus", "rolle", "weg"):
            self.nein("fremde Zustandsdaten", self.a, "klassenkunst", platz=2, ziel=0, **{mehr:1})
        self.nein("Kein Gegner", self.a, "klassenkunst", platz=3, ziel=self.b.id)  # keine Kunst gegen Mitspieler

    def test_abgelehnte_kunst_kostet_nichts(self):
        vor = self.g.voll(self.a).fokus
        self.nein("Kein Gegner in Reichweite", self.a, "klassenkunst", platz=2, ziel=0)
        v = self.g.voll(self.a)
        self.assertEqual((v.fokus, v.kunst), (vor, [0.]*4))

    def test_nicht_aus_dem_schutzgebiet_und_nicht_im_duell(self):
        self.z.x, self.z.z = START[0]+26, START[1]
        self.a.x, self.a.z = START[0]+22, START[1]
        self.nein("geschütztem Gebiet", self.a, "rollenkunst", platz=1, ziel=self.z.id)
        self.nein("Kein Gegner in Reichweite", self.a, "klassenkunst", platz=5, ziel=0)
        self.hin(self.a)
        self.a.duel = self.b.id
        for typ in ("rollenkunst", "klassenkunst"):
            self.nein("Duell", self.a, typ, platz=2, ziel=0)

    def test_duell_kennt_keine_wege(self):
        self.weg(self.c, 1)
        self.a.x, self.a.z, self.c.x, self.c.z = 0., 0., 2., 0.
        self.a.duel, self.c.duel = self.c.id, self.a.id
        self.g.schuetzen(self.a, 90, 30)
        self.tu(self.c, "schlag", ziel=self.a.id)
        self.w.kampf.tick(0)
        self.w.heute += .4
        self.w.kampf.tick(.4)
        self.assertEqual(self.a.hp, 73)

    def test_abmelden_laedt_nichts_auf(self):
        self.weg(self.a, 1)
        self.a.hp = 10
        self.tu(self.a, "rollenkunst", platz=0, ziel=0)
        v = self.g.vorrat[self.a.id]
        self.w.weg(self.a)
        self.takt(1.)
        self.assertIs(self.g.vorrat[self.a.id], v)
        self.assertGreater(v.rolle[0], self.w.heute)

    def test_ohne_waffe_keine_kunst(self):
        self.a.getragen = 7
        self.nein("Klassenwaffe", self.a, "klassenkunst", platz=4, ziel=0)

    def test_gestorben_verliert_wirkungen(self):
        self.hin(self.a)
        self.a.hp = 5
        self.z.beitraege = {str(self.a.id):9}
        self.g.gestalt(self.a).macht_bis = self.w.heute+99
        self.w.kampf.schlagziel[self.z.id] = (self.w.heute, self.a.id, self.a.x, self.a.z)
        self.takt(.1)
        self.assertEqual((self.a.hp, self.a.id in self.g.lage), (70, False))


class Gleichzeitig(unittest.TestCase):
    def test_alle_waehlen_und_wirken_zugleich(self):
        Welt.jetzt = 1_000_000
        with tempfile.TemporaryDirectory() as ordner:
            w = Welt(str(pathlib.Path(ordner)/"welt.db"), alles)
            async def einer(tu, bis, name, i):
                w.held[i].stufe = 3
                r = [await tu("wegWaehlen", weg=1), await tu("wegWaehlen", weg=1), await tu("klassenkunst", platz=4, ziel=0), await tu("klassenkunst", platz=4, ziel=0)]
                return [p["typ"] for p in r]
            erg = verbunden(w, NAMEN, einer)
            erg = list(erg.values()) if isinstance(erg, dict) else erg
            self.assertEqual(erg, [["ok", "fehler", "ok", "fehler"]]*len(NAMEN))
            w.pause()
            w = Welt(str(pathlib.Path(ordner)/"welt.db"), alles)
            self.assertEqual([w.buch.db.execute("SELECT count(*) FROM beleg WHERE typ='wegWaehlen'").fetchone()[0]], [len(NAMEN)])
            w.pause()


if __name__=="__main__":
    unittest.main()
