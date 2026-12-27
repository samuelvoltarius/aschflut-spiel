"""Z79. Rein lokale Gegenproben mit SQLite im Speicher, ohne Dienst oder Datei-Spielstände.

Aufruf im Ordner Server mit python -B -m unittest test_weltzustand.
Nur die Kartengeometrie ist synthetisch. Anmeldung, Belege und Spielregeln sind die Laufzeitpfade.
"""
from dataclasses import replace
import json
from pathlib import Path
import sqlite3
import unittest
from unittest.mock import patch

from kampf import Kampf
from karte import Land
from kern import GEGNER_AB, Halt, TRACHT, TRAGLAST, TAG_US, ladung, WAREN
from markt import Markt
from orte import Landrecht, Ort, TAG
import stufen
from welt import Welt, FELDER
from weltraster import gebiet


class Ebene:
    kern=bytes((3,0,0))*(832*832)
    weg=bau=bytes(832*832//8)

    def bausperre(self,i):return False

    def draussen(self,x,z):
        # Ein Wasserstreifen außerhalb des Ostkorridors.
        return (3 if z>150 else 1,0.,0,0,.5,True)


RASTER=Ebene()


def regeln(w):
    with patch("orte.Land",lambda:Land(RASTER)):
        w.land=Landrecht(w)
    w.markt=Markt(w,w.land)
    w.kampf=Kampf(w,w.land)


class Weltzustand(unittest.TestCase):
    def setUp(self):
        self.w=Welt(":memory:",regeln)
        self.a,self.ta=self.neu("Amelie","magie")
        self.b,self.tb=self.neu("Bela","bogen")

    def tearDown(self):
        self.w.pause()

    def neu(self,name,rolle):
        return self.w.neu(dict(typ="beitritt",version=1,name=name,rolle=rolle,form="w"))

    def erneut(self,ticket):
        return self.w.neu(dict(typ="beitritt",version=1,ticket=ticket))[0]

    def tun(self,h,typ,**felder):
        d=dict(typ=typ,nr=h.nr+1,**felder)
        return d,self.w.tun(h,d)

    def schritt(self,dt):
        self.w.tick(dt,self.w.heute+dt)

    def ort(self):
        plaetze=[dict(id=i,x=x,z=z,tuer=[x,z+2.9],winkel=0,boden=0.)
                 for i,(x,z) in enumerate(((8.,52.),(-8.,52.),(0.,47.),(8.,61.)),1)]
        o=Ort(1,"Feld",self.a.id,0.,58.,[self.a.id],plaetze,
              kasse=dict(holz=8,stein=6,korn=9,gold=12),zeit=self.w.zeit)
        self.a.ort=1
        self.w.land.orte[o.id]=o
        self.w.sichern()
        return o

    def anfrage(self):
        self.tun(self.a,"anbieten",ziel=self.b.id)
        handel=self.w.handel[self.a.id].id
        self.tun(self.a,"gebot",handel=handel,revision=0,ware="holz",menge=1,gold=0)
        self.tun(self.b,"gebot",handel=handel,revision=1,ware="korn",menge=0,gold=5)
        return self.tun(self.a,"bestaetigen",handel=handel,revision=2)

    def test_trennung_vor_zustimmung(self):
        self.anfrage()
        self.w.weg(self.a)
        self.w.weg(self.b)
        a,b=self.erneut(self.ta),self.erneut(self.tb)
        self.assertEqual((a.gold,b.gold,a.beutel["holz"],b.beutel["holz"]),(40,40,16,16))
        self.assertFalse(self.w.handel)
        self.assertIsNone(self.w.buch.zuletzt(a.id))
        self.assertIsNone(self.w.buch.zuletzt(b.id))

    def test_alte_zustimmung_nach_neustart(self):
        alt,_=self.anfrage()
        s=self.w.welt_sichern()
        self.w.pause()
        self.w=Welt(":memory:",regeln,s)
        self.a,self.b=self.erneut(self.ta),self.erneut(self.tb)
        neu,_=self.anfrage()
        self.assertNotEqual(alt["handel"],neu["handel"])
        with self.assertRaises(Halt):
            self.tun(self.b,"bestaetigen",handel=alt["handel"],revision=2)
        self.assertEqual((self.a.gold,self.b.gold),(40,40))
        self.assertEqual(self.w.buch.db.execute("SELECT COUNT(*) FROM beleg").fetchone()[0],0)

    def test_trennung_nach_zustimmung_und_neustart(self):
        d1,r1=self.anfrage()
        d2,r2=self.tun(self.b,"bestaetigen",handel=d1["handel"],revision=2)
        self.tun(self.b,"stand")
        stand=self.b.nr
        self.assertEqual(self.w.tun(self.b,d2),r2)
        self.assertEqual(stand,self.b.nr)
        with self.assertRaises(Halt):self.w.tun(self.b,dict(d2,revision=3))
        sicherung=self.w.welt_sichern()
        self.w.pause()
        self.w=Welt(":memory:",regeln,sicherung)
        a,b=self.erneut(self.ta),self.erneut(self.tb)
        self.assertEqual((self.w.tun(a,d1),self.w.tun(b,d2)),(r1,r2))
        self.assertEqual((a.gold,b.gold,a.beutel["holz"],b.beutel["holz"]),(45,35,15,17))
        self.assertEqual(self.w.buch.db.execute("SELECT COUNT(*) FROM beleg").fetchone()[0],1)
        for h in (a,b):
            self.w.stand(h)
            anzeigen=[m for i,m in self.w.meldungen if i==h.id and m["typ"]=="stand"]
            self.assertIn("Beleg 1",anzeigen[-1]["belegtext"])
            self.assertIn("Tausch",anzeigen[-1]["belegtext"])

    def test_zeit_abstand_besitz_und_rechte(self):
        o=self.ort()
        vorher=self.w.buch.pruefsumme()
        for d in (dict(typ="lagern",ware="holz",menge=1,held=self.b.id),
                  dict(typ="lagern",ware="holz",menge=1,beutel={"holz":99}),
                  dict(typ="bauen",bau="haus",leitung=self.b.id),
                  dict(typ="anbieten",ziel=self.b.id,zeit=0),
                  dict(typ="kaufen",angebot=1,menge=1,x=0,z=57)):
            with self.assertRaises(Halt):self.w.tun(self.a,dict(d,nr=self.a.nr+1))
        with self.assertRaises(Halt):self.tun(self.b,"bauen",bau="haus")
        with self.assertRaises(Halt):self.tun(self.a,"lagern",ware="holz",menge=99)
        self.b.x=6.
        with self.assertRaises(Halt):self.tun(self.a,"anbieten",ziel=self.b.id)
        self.assertEqual(self.w.buch.pruefsumme(),vorher)
        self.b.x=0.
        d,_=self.anfrage()
        vorher=self.w.buch.pruefsumme()
        self.w.heute+=46
        with self.assertRaises(Halt):self.tun(self.b,"bestaetigen",handel=d["handel"],revision=2)
        self.assertEqual(self.w.buch.pruefsumme(),vorher)
        self.assertEqual((self.a.gold,self.b.gold,o.kasse["holz"]),(40,40,8))
        self.w.weg(self.a)
        with self.assertRaises(Halt):self.tun(self.a,"lagern",ware="holz",menge=1)

    def test_bau_nur_einmal(self):
        o=self.ort()
        d,r=self.tun(self.a,"bauen",bau="brunnen")
        self.assertEqual(self.w.tun(self.a,d),r)
        self.w.weg(self.a)
        a=self.erneut(self.ta)
        self.assertEqual(self.w.tun(a,d),r)
        self.assertEqual((o.kasse["holz"],o.kasse["stein"],o.kasse["gold"]),(7,4,6))
        self.schritt(35.)
        self.assertEqual(o.zahl("brunnen"),1)
        self.assertEqual(o.verbraucht["stein"],2)
        self.assertEqual(self.w.tun(a,d),r)
        self.assertFalse(o.baustelle)

    def test_jagd_verzoegert(self):
        ziel=self.w.kampf.menge[GEGNER_AB]
        self.a.x,self.a.z=ziel.x+2,ziel.z
        ziel.hp=10
        d,r=self.tun(self.a,"schlag",ziel=ziel.id)
        self.assertEqual(self.w.tun(self.a,d),r)
        self.tun(self.a,"stand")
        self.schritt(.6)
        self.w.weg(self.a)
        a=self.erneut(self.ta)
        self.assertEqual(self.w.tun(a,d),r)
        self.assertEqual((a.gold,a.xp,a.beutel["erz"]),(44,32,1))
        self.assertEqual(self.w.buch.db.execute("SELECT nr FROM beleg WHERE typ='jagd'").fetchone()[0],d["nr"])
        self.assertFalse(self.w.buch.grund("gegner",type(ziel))[ziel.id].beitraege)

    def test_rollback_vor_beleg(self):
        o=self.ort()
        vorher=self.w.buch.pruefsumme()
        with patch.object(self.w.buch,"quittieren",side_effect=sqlite3.OperationalError("Probe")):
            with self.assertRaises(sqlite3.OperationalError):self.tun(self.a,"bauen",bau="brunnen")
        self.w.weg(self.a)
        with self.assertRaises(Halt):self.w.sichern()
        self.assertEqual(self.w.buch.pruefsumme(),vorher)
        self.assertFalse(self.w.buch.grund("ort",Ort)[o.id].baustelle)

    def test_solo_und_online(self):
        # Abgleich der Quellen beider Regelwerke, kein Ersatz für die Unity-Spielprobe.
        def solo(name):
            return (Path(__file__).parent.parent/"Spiel"/(name+".cs")).read_text(encoding="utf-8-sig")
        talente=solo("Talentpfade")
        self.assertIn('Klassen={"Magie","Bogen","Krieger"}',talente)
        self.assertEqual(set(TRACHT),{"magie","bogen","krieger","flutrufer","glockenhueter","wildhueter","spielmann","schattenklinge"})
        # Die kurze Online-Jagd gibt feste 32 EP. Solo gibt es variable Fundstufen und steigende Kosten.
        self.assertIn("MaxStufe=20",talente)
        # O60: eine Tabelle für beide, Zahl für Zahl
        self.assertIn("Grenze=>Stufentempo.Grenze(level)",solo("Funde"))
        self.assertIn("Bedarf={"+",".join(map(str,stufen.BEDARF))+"}",solo("Stufentempo"))
        self.assertEqual((self.w.kampf.stufe(599),self.w.kampf.stufe(600)),(1,2))
        self.assertEqual((self.w.kampf.stufe(152799),self.w.kampf.stufe(152800)),(19,20))
        # Fundplätze sind nicht mit Warengewicht tauschbar. Mitgewogene Rohstoffe haben keine Solo-ID.
        self.assertIn("tascheAktiv==2?96:tascheAktiv==1?80:72",solo("Funde"))
        self.assertEqual((TRAGLAST,ladung({"erz":24}),WAREN["stein"]),(72,72,2))
        # Die private Welt unterstützt Werkstattbau, aber keine lokalen Schneiderstufen oder Splitter.
        self.assertIn('BerufZulaessig("schneider",1)',solo("Taschenwerk"))
        self.assertIn("s.splitter<12",solo("Taschenwerk"))
        self.assertNotIn("wegTaschenWare",WAREN)
        self.assertNotIn("fertigen",FELDER)
        # 24 Stunden je Tag. Der private Bauversuch ist auf kürzere Wachstumszyklen ausgelegt.
        self.assertIn("StundenTag=24",solo("Ortswirtschaft"))
        self.assertIn("TagLaenge=300f",solo("TalfaunaLeben"))
        self.assertIn("24f*3600f/TalfaunaTal.TagLaenge",solo("Wirtschaftsdorf"))
        self.assertEqual(TAG,180.)
        self.assertEqual(TAG_US,180_000_000)
        # Solo simuliert Schwimmen. Das Online-Fußraster hat keine Atemsimulation und sperrt Wasser.
        self.assertIn("tiefe>.78f:tiefe>1.08f",solo("Wasserreise"))
        self.assertIn("Grenze=10000",solo("Weltmodell"))
        self.assertTrue(self.w.land.land.fuss(209.,93.))
        self.assertFalse(self.w.land.land.fuss(209.,151.))
        with self.assertRaises(Halt):self.w.neu(dict(version=1,ticket=self.ta,beutel={"erz":100}))
        with self.assertRaises(Halt):self.w.neu(dict(version=1,name="Fake",rolle="bogen",form="w",gold=100))
        self.w.weg(self.a)
        self.assertNotIn("erz",self.erneut(self.ta).beutel)

    def test_reiseverbund_und_gebietsgrenze(self):
        a=self.a
        a.x,a.z=207.9,93.
        for typ in ("tier","wagen","auftrag"):
            self.w.begleiten(a,typ,7,5_000_000)
            with self.assertRaises(Halt):self.w.begleiten(self.b,typ,7)
        wasser=self.w.wassergebiet(209.,151.)
        self.assertFalse(self.w.land.land.fuss(209.,151.))
        self.assertEqual(gebiet(a.x,a.z),"kern")
        self.assertNotEqual(gebiet(208.,93.),"kern")
        self.assertIsNone(gebiet(10000.,93.))
        self.tun(a,"lauf",x=1,z=0)
        self.schritt(.1)
        self.assertGreater(a.x,208.)
        # Die Übergabe ist bereits vor der Abmeldung und vor dem 5-s-Speicherlauf dauerhaft.
        self.assertEqual(self.w.buch._konto(a.id).x,a.x)
        self.w.weg(a)
        for art in ("tier","wagen","auftrag"):
            self.assertEqual(self.w.verantwortung(art,7),(a.id,gebiet(a.x,a.z)))
        wieder=self.erneut(self.ta)
        stand=self.w.reise(wieder)
        self.assertEqual((wieder.x,wieder.z,wieder.beutel),(a.x,a.z,a.beutel))
        self.assertEqual(stand["wassergebiet"],gebiet(wieder.x,wieder.z))
        self.assertEqual([x["art"] for x in stand["begleitung"]],["auftrag","tier","wagen"])
        self.assertTrue(all(x["gebiet"]==stand["gebiet"] for x in stand["begleitung"]))
        self.assertFalse(self.w.reise(self.b)["begleitung"])
        self.tun(wieder,"lauf",x=-1,z=0)
        self.schritt(.1)
        self.assertEqual(self.w.reise(wieder)["gebiet"],"kern")
        self.assertEqual(self.w.reise(wieder)["begleitung"][0]["rest"],4_800_000)
        self.assertEqual(self.w.wassergebiet(209.,151.),wasser)
        self.assertNotEqual(wasser,self.w.reise(wieder)["gebiet"])
        with self.assertRaises(Halt):self.w.abspannen(self.b,"wagen",7)
        self.w.abspannen(wieder,"wagen",7)
        self.w.begleiten(self.b,"wagen",7)
        self.assertEqual(self.w.verantwortung("wagen",7)[0],self.b.id)

    def test_ostgrenze_mit_gestautem_takt(self):
        def lauf(schritte):
            a=self.a
            a.x,a.z=207.,93.
            self.tun(a,"lauf",x=1,z=0)
            for dt in schritte:self.schritt(dt)
            self.tun(a,"lauf",x=0,z=0)
            self.schritt(.1)
            self.w.weg(a)
            self.a=self.erneut(self.ta)
            return self.a.x,self.w.reise(self.a)["gebiet"]
        einzeln=lauf([.1]*3)
        gestaut=lauf([.3])
        self.assertEqual(gestaut,einzeln)
        self.assertAlmostEqual(einzeln[0],208.35)
        self.assertEqual(einzeln[1],"39:39")
        # Eine einzelne Richtungsangabe trägt höchstens 550 ms, auch bei verzögertem Takt.
        self.assertEqual(lauf([.9]),lauf([.1]*9))
        self.assertAlmostEqual(self.a.x,207.+.55*4.5)

    def test_tag_mit_unrunden_zeitschritten(self):
        self.ort()
        self.w.begleiten(self.a,"auftrag",42,TAG_US)
        s=self.w.welt_sichern()
        self.w.pause()
        def lauf(schritte):
            self.w=Welt(":memory:",regeln,s)
            a=self.erneut(self.ta)
            for dt in schritte:self.schritt(dt)
            o=self.w.land.orte[1]
            return self.w.zeit,o.tag,o.sek,self.w.wetter(),self.w.reise(a)["begleitung"][0]["rest"]
        gerade=lauf([.1]*1800)
        self.w.pause()
        # Jede Dreiergruppe dauert zusammen genau 300 ms. Einzelrundung verliert 1 µs pro Gruppe.
        versetzt=lauf([.100000333,.100000333,.099999334]*600)
        self.assertEqual(versetzt,gerade)
        self.assertEqual(gerade,(TAG_US,1,0.,"klar",0))

    def test_zeitrest_ueber_wiederherstellung(self):
        self.schritt(.100000333)
        s=self.w.welt_sichern()
        self.w.pause()
        self.w=Welt(":memory:",regeln,s)
        self.schritt(.100000333)
        self.assertEqual(self.w.zeit,200_001)
        self.schritt(.099999334)
        self.assertEqual(self.w.zeit,300_000)

    def test_alte_jagdfrist_einmal_umrechnen(self):
        e=self.w.kampf.leben[GEGNER_AB]
        e.hp=0
        e.zurueck=1_800_000_045
        s=self.w.welt_sichern()
        self.w.pause()
        with patch("kampf.time.time",return_value=1_800_000_000):
            self.w=Welt(":memory:",regeln,s)
            e=self.w.kampf.leben[GEGNER_AB]
            self.assertEqual((e.zurueck,e.zurueck_us),(0,45_000_000))
            s=self.w.welt_sichern()
            self.w.pause()
        with patch("kampf.time.time",return_value=1_800_000_181):
            self.w=Welt(":memory:",regeln,s)
            self.schritt(44.)
            self.assertEqual(self.w.kampf.leben[GEGNER_AB].hp,0)
            self.schritt(1.)
            self.assertEqual(self.w.kampf.leben[GEGNER_AB].hp,122)

    def test_jagd_wartet_auf_weltzeit(self):
        ziel=self.w.kampf.menge[GEGNER_AB]
        self.a.x,self.a.z=ziel.x+2,ziel.z
        ziel.hp=10
        with patch("kampf.time.time",return_value=1_800_000_000):
            self.tun(self.a,"schlag",ziel=ziel.id)
            self.schritt(.6)
            self.assertEqual(ziel.hp,0)
            s=self.w.welt_sichern()
            self.w.pause()
        with patch("kampf.time.time",return_value=1_800_000_181):
            self.w=Welt(":memory:",regeln,s)
            ziel=self.w.kampf.leben[GEGNER_AB]
            self.schritt(0.)
            self.assertEqual(ziel.hp,0)
            self.schritt(179.999999)
            self.assertEqual(ziel.hp,0)
            self.schritt(.000001)
            self.assertEqual(ziel.hp,122)
            self.assertEqual(self.w.buch.db.execute("SELECT COUNT(*) FROM beleg WHERE typ='jagd'").fetchone()[0],1)

    def test_ferner_ort(self):
        o=self.ort()
        o.bauten=[{"platz":1,"bau":"haus"},{"platz":2,"bau":"hof"}]
        o.bewohner=[dict(job=21,bett=11,name="Ada",form="w",x=0.,z=58.)]
        self.w.land.personal(o)
        self.w.begleiten(self.a,"auftrag",95,800_000_000)
        sicherung=self.w.welt_sichern()
        self.w.pause()
        def lauf(schritte,sichtbar):
            self.w=Welt(":memory:",regeln,sicherung)
            if sichtbar:h=self.erneut(self.ta)
            for dt in schritte:self.schritt(dt)
            if not sichtbar:h=self.erneut(self.ta)
            stand=self.w.reise(h)
            o=self.w.land.orte[1]
            return o.tag,o.sek,o.kasse["korn"],o.verbraucht["korn"],stand["wetter"],stand["begleitung"]
        fern=lauf([612.],False)
        self.w.pause()
        nah=lauf([.1]*6120,True)
        self.assertEqual(fern,nah)
        self.assertEqual(fern[:4],(3,72.,10,3))
        self.assertEqual(fern[5][0]["rest"],188_000_000)

    def test_konto_wiederherstellen_nach_marktverkauf(self):
        o=self.ort()
        o.bauten=[{"platz":1,"bau":"markt"}]
        konto=self.w.buch.konto_sichern(self.a.id)
        self.tun(self.a,"verkaufen",ware="holz",menge=1,preis=7)
        self.w.weg(self.a)
        alt=self.w.entfernen(self.a.id)
        with self.assertRaises(Halt):self.erneut(self.ta)
        d,r=self.tun(self.b,"kaufen",angebot=1,menge=1)
        self.assertEqual(self.w.tun(self.b,d),r)
        summen=self.w.buch.besitzsummen()
        with self.assertRaises(Halt):self.w.wiederherstellen(self.a.id,replace(konto,summe="falsch"))
        with self.assertRaises(Halt):self.w.wiederherstellen(self.a.id,self.w.buch.konto_sichern(self.b.id))
        neu=self.w.wiederherstellen(self.a.id,konto)
        with self.assertRaises(Halt):self.w.wiederherstellen(self.a.id,konto)
        a=self.erneut(self.ta)
        self.assertEqual(self.w.buch.konto_sichern(a.id).summe,konto.summe)
        self.assertEqual(self.w.buch.besitzsummen(),summen)
        self.assertEqual((a.gold,self.b.gold,a.beutel["holz"],self.b.beutel["holz"]),(47,33,15,17))
        self.assertFalse(self.w.markt.offen)
        zeile=self.w.buch.db.execute("SELECT inhalt FROM beleg WHERE id=?",(neu,)).fetchone()
        self.assertEqual(json.loads(zeile[0])["gegenbeleg"],alt)

    def test_getrennte_weltsicherung(self):
        self.ort()
        self.tun(self.a,"bauen",bau="brunnen")
        s=self.w.welt_sichern()
        for fehler in (replace(s,summe="falsch"),replace(s,besitz=()),replace(s,daten=s.daten[:-1])):
            with self.assertRaises(Halt):Welt(":memory:",regeln,fehler)
        self.w.pause()
        self.w=Welt(":memory:",regeln,s)
        self.assertEqual((self.w.buch.pruefsumme(),self.w.buch.besitzsummen()),(s.summe,s.besitz))
        self.assertEqual(self.w.land.orte[1].baustelle["bau"],"brunnen")
        self.assertEqual(self.erneut(self.ta).ort,1)


if __name__=="__main__":
    unittest.main()
