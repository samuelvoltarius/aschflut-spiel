"""Z86.3. Reine Testfiguren, SQLite im Speicher, kein Dienst."""
import asyncio
import json
import math
import unittest
from itertools import combinations
from unittest.mock import patch

from dienst import Dienst
from kern import Held, Halt, START, digest, text
from karte import Land
from orte import Landrecht, Ort
from welt import Welt
from weltraster import gebiet


class Karte:
    kern=bytes((3,0,0))*(832*832)
    weg=bau=bytes(832*832//8)

    def __init__(self):
        self.wasser=lambda x,z:False
        self.sperre=lambda x,z:False
        self.schmal=lambda x,z:False

    def draussen(self,x,z):
        art=3 if self.wasser(x,z) else 2 if self.sperre(x,z) else 1
        return art,0.,0,0,.5,not self.schmal(x,z)


def gleichzeitig(w,n):
    """n Beitritte im selben Augenblick über echte Verbindungen: Antworten, Sekunden bis zur letzten, Dauer der Takte."""
    from websockets.asyncio.client import connect
    from websockets.asyncio.server import serve
    async def lauf():
        s=Dienst(w)
        uhr=asyncio.create_task(s.uhr())
        zeit=asyncio.get_running_loop().time
        da,ende,tor,fertig=[],[],asyncio.Event(),asyncio.Event()
        async with serve(s.beitritt,"127.0.0.1",0,origins=[None],max_size=2048,backlog=128) as netz:
            async def einer(i):
                async with connect(f"ws://127.0.0.1:{netz.sockets[0].getsockname()[1]}/welt") as ws:
                    da.append(i)
                    if len(da)==n:tor.set()
                    await tor.wait()
                    start=zeit()
                    name="Neu"+"bcdfghjklm"[i//10%10]+"aeioubdfgk"[i%10]+"ro"+"nst"[i//100]
                    await ws.send(json.dumps(dict(typ="beitritt",version=1,name=name,rolle="bogen",form="w")))
                    p=json.loads(await ws.recv())
                    ende.append(zeit()-start)
                    if len(ende)==n:fertig.set()
                    async def lesen():
                        async for _ in ws:pass
                    lese=asyncio.create_task(lesen())  # Alle bleiben, bis der Letzte seine Antwort hat.
                    await fertig.wait()
                    await asyncio.sleep(1)
                    lese.cancel()
                    return p
            r=await asyncio.gather(*(einer(i) for i in range(n)))
        s.stop.set();await uhr
        assert not s.fatal
        return r,max(ende),list(s.zyklen)
    return asyncio.run(asyncio.wait_for(lauf(),90))


class Rueckkehr(unittest.TestCase):
    def welt(self,sicherung=None):
        def fach(w):
            with patch("orte.Land",return_value=Land(self.karte)):
                w.land=Landrecht(w)
        w=Welt(":memory:",fach,sicherung)
        self.addCleanup(w.buch.db.close)
        self.assertEqual(w.buch.db.execute("PRAGMA database_list").fetchone()[2],"")
        return w

    def setUp(self):
        self.karte=Karte()
        self.w=self.welt()
        h=Held(1,"Probe","bogen","w",x=240.,z=93.,gold=29,beutel={"holz":2,"erz":3},getragen=13)
        self.ticket="nur-in-dieser-pruefung"
        with self.w.buch.db:
            self.w.buch.db.execute("INSERT INTO akteur VALUES(?,?,?,?)",(1,"probe",digest(self.ticket),text(h.daten())))
        self.h=self.beitritt()
        for art in ("tier","wagen","auftrag"):
            self.w.begleiten(self.h,art,7,90_000_000)

    def beitritt(self):
        return self.w.neu(dict(typ="beitritt",version=1,ticket=self.ticket))[0]

    def bau(self,art="brunnen",x=240.,z=93.,winkel=0):
        i=len(self.w.land.orte)+1
        a,b=((0,1),(-1,0),(0,-1),(1,0))[winkel//90]
        p=dict(id=1,x=x,z=z,winkel=winkel,tuer=[x+2.88*a,z+2.88*b],boden=0.)
        o=Ort(i,"Hausprobe",1,x+6,z+6,[1],[p],zeit=self.w.zeit,bauten=[dict(bau=art,platz=1,auto=False)])
        self.w.land.orte[i]=o
        self.w.land.land.haus(p,art)

    def lade(self):
        self.w=self.welt(self.w.welt_sichern())
        return self.w.land.land

    def pruefe(self,h,ziel):
        self.assertAlmostEqual(h.x,ziel[0])
        self.assertAlmostEqual(h.z,ziel[1])
        self.assertEqual((h.beutel,h.gold,h.getragen),({"holz":2,"erz":3},29,13))
        self.assertEqual(set(self.w.held),{1})
        in_db=self.w.buch._konto(1)
        self.assertEqual((in_db.x,in_db.z),(h.x,h.z))
        self.assertEqual((in_db.beutel,in_db.gold,in_db.getragen),(h.beutel,h.gold,h.getragen))
        self.assertEqual(self.w.buch.db.execute("SELECT COUNT(*) FROM akteur").fetchone()[0],1)
        self.assertEqual(self.w.buch.db.execute("SELECT COUNT(*) FROM beleg").fetchone()[0],0)
        gruppe=self.w.reise(h)["begleitung"]
        self.assertEqual([(t["art"],t["id"]) for t in gruppe],[("auftrag",7),("tier",7),("wagen",7)])
        for t in gruppe:
            self.assertEqual(t["rest"],90_000_000-self.w.zeit)
            self.assertEqual(self.w.verantwortung(t["art"],7),(1,gebiet(h.x,h.z)))

    def test_brunnen_und_zweite_anmeldung(self):
        self.w.weg(self.h)
        self.bau()
        land=self.lade()
        self.assertFalse(land.fuss(240,93))
        self.assertTrue(land.ausgang(242,93,True))
        h=self.beitritt()
        self.pruefe(h,(242,93))
        with self.assertRaises(Halt):self.beitritt()
        self.w.weg(h)
        self.lade()
        self.pruefe(self.beitritt(),(242,93))

    def test_neues_haus_verlassen_durch_tuer(self):
        self.w.weg(self.h)
        self.bau("haus",winkel=270)
        land=self.lade()
        ziel=(242.88,93.)
        self.assertTrue(land.gerade(240.,93.,*ziel))
        self.assertFalse(land.gerade(240.,93.,240.,96.))
        self.pruefe(self.beitritt(),ziel)

    def test_bekannte_unterkunft_erhalten(self):
        self.bau("haus")
        self.w.weg(self.h)
        self.lade()
        self.pruefe(self.beitritt(),(240,93))

    def test_bekannte_unterkunft_jetzt_verbarrikadiert(self):
        self.bau("haus")
        self.w.weg(self.h)
        self.karte.sperre=lambda x,z:95.1<z<95.6
        land=self.lade()
        self.assertTrue(land.fuss(240,93))
        self.assertFalse(land.gerade(240.,93.,240.,95.88))
        self.pruefe(self.beitritt(),START)

    def test_neue_wand_nur_nach_aussen(self):
        self.w.weg(self.h)
        self.bau("haus",x=238.)
        land=self.lade()
        self.assertFalse(land.fuss(240.,93.))
        self.pruefe(self.beitritt(),(242,93))

    def test_andere_mauer_vor_freier_stelle(self):
        self.w.weg(self.h)
        self.bau()
        self.karte.sperre=lambda x,z:240.6<x<241.1
        land=self.lade()
        self.assertTrue(land.fuss(242,93))
        self.pruefe(self.beitritt(),(240,95))

    def test_kein_versetzen_in_eine_tasche(self):
        self.w.weg(self.h)
        self.bau()
        self.karte.sperre=lambda x,z:0.2<max(abs(x-242),abs(z-93))<0.7
        land=self.lade()
        self.assertTrue(land.fuss(242,93))
        self.assertFalse(land.ausgang(242,93,True))
        self.pruefe(self.beitritt(),(240,95))

    def test_freie_stelle_zu_schmal_fuer_wagen(self):
        self.w.weg(self.h)
        self.bau()
        self.karte.schmal=lambda x,z:x>241.
        land=self.lade()
        self.assertTrue(land.fuss(242,93))
        self.assertFalse(land.fuss(242,93,True))
        self.pruefe(self.beitritt(),(240,95))

    def gehe(self,x,richtung):
        self.h.x=x
        for _ in range(10):
            self.w.tun(self.h,dict(typ="lauf",nr=self.h.nr+1,x=richtung,z=0.))
            self.w.tick(.1,self.w.heute+.1)
        self.w.weg(self.h)

    def test_bruecke_weg_am_eigenen_westufer_bleiben(self):
        self.gehe(236.1,1.)
        self.assertAlmostEqual(self.h.x,240.6)
        self.karte.wasser=lambda x,z:238.5<=x<241.
        land=self.lade()
        self.assertTrue(land.fuss(241.,93.))  # Das nähere Ostufer war nie Teil des Weges.
        self.pruefe(self.beitritt(),(238.35,93.))

    def test_bruecke_weg_am_eigenen_ostufer_bleiben(self):
        self.gehe(244.,-1.)
        self.assertAlmostEqual(self.h.x,239.5)
        self.karte.wasser=lambda x,z:239.25<=x<241.5
        land=self.lade()
        self.assertTrue(land.fuss(239.,93.))
        self.pruefe(self.beitritt(),(241.75,93.))

    def test_gesperrter_rueckweg_gepruefter_altar(self):
        self.gehe(236.1,1.)
        self.karte.wasser=lambda x,z:239.5<=x<241.
        self.karte.sperre=lambda x,z:238.5<=x<239.5
        land=self.lade()
        self.assertTrue(land.ausgang(*START,True))
        self.pruefe(self.beitritt(),START)
        self.assertTrue(any("Altar" in m.get("text","") for _,m in self.w.meldungen))

    def test_vor_tuer_mauer_verhindert_abkuerzung(self):
        self.w.weg(self.h)
        self.bau("haus")
        self.karte.sperre=lambda x,z:95.1<z<95.6
        land=self.lade()
        self.assertTrue(land.fuss(240,95.88))
        self.assertFalse(land.gerade(240.,93.,240.,95.88))
        self.pruefe(self.beitritt(),START)

    def test_ohne_spur_und_ohne_sicheren_altar(self):
        self.w.weg(self.h)
        self.karte.wasser=lambda x,z:239.5<=x<241.
        self.karte.kern=bytes(832*832*3)
        self.lade()
        vorher=self.w.buch.pruefsumme()
        with self.assertRaisesRegex(Halt,"Kein sicherer Rückkehrort"):self.beitritt()
        self.assertEqual(self.w.held,{})
        self.assertEqual(self.w.buch.pruefsumme(),vorher)
        self.karte.wasser=lambda x,z:False
        self.pruefe(self.beitritt(),(240,93))


    def test_besetzte_brunnenseite_und_erneutes_freigeben(self):
        self.w.weg(self.h)
        self.bau()
        self.lade()
        b,_=self.w.neu(dict(typ="beitritt",version=1,name="Andere",rolle="bogen",form="w"))
        b.x,b.z=242.,93.
        a=self.beitritt()
        self.assertEqual((a.x,a.z),(240.,95.))
        self.assertEqual((self.w.buch._konto(a.id).x,self.w.buch._konto(a.id).z),(240.,95.))
        self.assertEqual((a.beutel,a.gold,a.getragen),({"holz":2,"erz":3},29,13))
        self.assertEqual(len(self.w.reise(a)["begleitung"]),3)
        self.assertEqual((b.x,b.z),(242.,93.))
        self.w.weg(b)
        self.w.weg(a)
        wieder=self.beitritt()
        self.assertEqual((wieder.x,wieder.z),(240.,95.))

    def test_rueckkehr_neben_gespann_keine_abkuerzung(self):
        self.w.weg(self.h)
        b,_=self.w.neu(dict(typ="beitritt",version=1,name="Andere",rolle="bogen",form="w"))
        b.x,b.z=240.,93.
        self.w.begleiten(b,"wagen",42)
        self.karte.sperre=lambda x,z:240.3<x<240.8
        h=self.beitritt()
        self.assertAlmostEqual(h.x,240.)
        self.assertAlmostEqual(h.z,98.)
        self.assertEqual(self.w.verantwortung("wagen",42)[0],b.id)
        self.assertEqual(self.w.verantwortung("wagen",7)[0],h.id)

    def test_keine_neue_figur_bei_gesperrtem_start(self):
        self.karte.kern=bytes(832*832*3)
        self.w.weg(self.h)
        self.lade()
        vorher=self.w.buch.pruefsumme()
        neu=dict(typ="beitritt",version=1,name="Frei",rolle="bogen",form="w")
        with self.assertRaisesRegex(Halt,"Kein sicherer Rückkehrort"):self.w.neu(neu)
        self.assertFalse(self.w.held)
        self.assertEqual(self.w.buch.pruefsumme(),vorher)
        self.karte.kern=bytes((3,0,0))*(832*832)
        self.lade()
        self.assertEqual(self.w.neu(neu)[0].name,"Frei")

    def neue(self,n,**f):
        return [self.w.neu(dict(typ="beitritt",version=1,name="Neu"+"bcdfghjklm"[i//10]+"aeioubdfgk"[i%10]+"ro",rolle="bogen",form="w",**f))[0] for i in range(n)]

    def test_neue_figuren_werden_nie_abgewiesen(self):
        """O76: Früher war der Altar nach neun stehenden Figuren voll."""
        alle=self.neue(60)
        self.assertEqual((alle[0].x,alle[0].z),START)
        orte=[(h.x,h.z) for h in alle]
        self.assertGreaterEqual(min(math.dist(a,b) for a,b in combinations(orte,2)),2.)  # Gassen für alle dazwischen
        self.assertLess(max(math.dist(a,START) for a in orte),12.)
        self.assertTrue(any("nächsten freien" in m.get("text","") for i,m in self.w.meldungen if i==alle[1].id))
        for h in alle:self.assertEqual((self.w.buch._konto(h.id).x,self.w.buch._konto(h.id).z),(h.x,h.z))
        mitte=alle[30].x,alle[30].z
        self.w.weg(alle[30])
        spaet=self.w.neu(dict(typ="beitritt",version=1,name="Spaeter",rolle="bogen",form="w"))[0]
        self.assertEqual((spaet.x,spaet.z),mitte)  # Frei gewordene Plätze zuerst

    def test_sechzig_gleichzeitige_verbindungen(self):
        """O76: Alle sind verbunden und schicken den Beitritt dann im selben Augenblick."""
        self.w.weg(self.h)
        r,laenge,_=gleichzeitig(self.w,60)
        self.assertEqual([p for p in r if p["typ"]!="willkommen"],[])
        self.assertEqual(len({p["id"] for p in r}),60)
        orte=[(h.x,h.z) for h in (self.w.buch._konto(p["id"]) for p in r)]
        self.assertGreaterEqual(min(math.dist(a,b) for a,b in combinations(orte,2)),2.)
        self.assertLess(max(math.dist(a,START) for a in orte),12.)
        self.assertLess(laenge,20)

    def test_platzsuche_nie_ueber_wasser_oder_mauer(self):
        # Eine Insel von 5 mal 5 m, erst danach käme wieder Land. Auf ihr wird es eng, hinüber geht es nie.
        k=bytearray(self.karte.kern)
        for i in range(832):
            for j in range(832):
                x,z=j/2-208+.25,i/2-240+.25
                if 5<max(abs(x-START[0]),abs(z-START[1]))<7:k[(i*832+j)*3]=0
        self.karte.kern=bytes(k)
        self.w.weg(self.h);self.lade()
        orte=[(h.x,h.z) for h in self.neue(40)]
        self.assertLessEqual(max(max(abs(x-START[0]),abs(z-START[1])) for x,z in orte),5.)
        self.assertGreaterEqual(min(math.dist(a,b) for a,b in combinations(orte,2)),.68)

    def test_altar_selbst_verstellt(self):
        self.w.weg(self.h)
        self.bau("haus",*START)
        land=self.lade()
        a,b=self.neue(2)
        for h in (a,b):
            self.assertTrue(land.ausgang(h.x,h.z,False));self.assertLess(math.dist((h.x,h.z),START),8.)
        self.assertNotEqual((a.x,a.z),(b.x,b.z))

    def test_rueckkehr_zum_vollen_altar_mit_gespann(self):
        self.w.weg(self.h)
        alle=self.neue(30)
        self.karte.wasser=lambda x,z:239.5<=x<241.
        h=self.beitritt()  # Der alte Ort ist weg, der Altar voll. Das Gespann braucht mehr Platz.
        self.assertGreaterEqual(min(math.dist((h.x,h.z),(q.x,q.z)) for q in alle),2.54)
        self.assertEqual((h.beutel,h.gold),({"holz":2,"erz":3},29))

if __name__=="__main__":
    unittest.main()
