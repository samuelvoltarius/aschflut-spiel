"""O41: ein eigenes Dorf mit mehreren verbundenen Testspielern gegen einen echten lokalen Dienst durchspielen.

Aufruf: python -X utf8 -B tools/dorf/durchspielen.py --karte WELT.ZIP --daten ORDNER [--port 28801] [--spiel NAME]
Der Ordner darf noch keine Welt enthalten: jeder Lauf bekommt eine frische Datenbank.
Die Testspieler sprechen nur über die Leitung (WebSocket) mit dem Dienst und laufen auf eigenen Füßen zum Bauplatz.
Gerafft wird allein die Uhr der Welt. Mit --spiel wartet der Lauf auf ein echtes Spiel mit diesem Figurennamen
(Spiel/Netzdorflauf.cs); nur dieses stellt der Prüfstand an den Bauplatz.
"""
import argparse, asyncio, collections, heapq, json, math, os, socket, sys, time, traceback
from pathlib import Path

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER.parent.parent/"Server"))
import karte, lieferketten
from weltraster import Weltraster
from websockets.asyncio.client import connect

p = argparse.ArgumentParser()
p.add_argument("--karte", type=Path, required=True)
p.add_argument("--daten", type=Path, required=True)
p.add_argument("--port", type=int, default=28801)
p.add_argument("--spiel", default="")
p.add_argument("--voll", action="store_true", help="auch die Wochen der Abwesenheit Schritt für Schritt rechnen (rund 20 Minuten länger)")
A = p.parse_args()
raster = Weltraster(A.karte)
karte.welt = lambda: raster
from dienst import Dienst, spielregeln
from kern import START
from ortsregeln import FORT, FRIST
from welt import Welt

fehler = []


def soll(ok, was, zusatz=""):
    print(("ok    " if ok else "FEHL  ")+was+(f"  [{zusatz}]" if zusatz!="" and not ok else ""), flush=True)
    if not ok:
        fehler.append(was)


class Rafferwelt(Welt):
    """Die echte Welt. Nur die Prozessuhr darf vorgestellt werden, damit sie nach dem Raffen nicht zurückspringt."""
    versatz = 0.

    def tick(self, dt, jetzt):
        super().tick(dt, jetzt+self.versatz)


class Spieler:
    def __init__(self, name, rolle, form):
        self.name, self.rolle, self.form = name, rolle, form
        self.ticket, self.id, self.nr = "", 0, 0
        self.ws = None
        self.warten, self.orte, self.gehoert, self.stand = {}, {}, [], {}

    async def an(self):
        self.ws = await connect(f"ws://127.0.0.1:{A.port}/welt", proxy=None, compression=None, max_size=None)
        d = dict(typ="beitritt", version=1, teilbild=1)
        d.update(dict(ticket=self.ticket) if self.ticket else dict(name=self.name, rolle=self.rolle, form=self.form))
        await self.ws.send(json.dumps(d))
        m = json.loads(await self.ws.recv())
        if m["typ"]!="willkommen":
            raise RuntimeError(f"{self.name}: {m}")
        self.id, self.nr = m["id"], m["stand"]
        self.ticket = m.get("ticket") or self.ticket
        self.hoert = asyncio.create_task(self.hoeren())
        return self

    async def hoeren(self):
        try:
            async for m in self.ws:
                d = json.loads(m)
                t = d.get("typ")
                if t in ("ok", "fehler") and d.get("nr") in self.warten:
                    self.warten.pop(d["nr"]).set_result((t=="ok", d["text"]))
                elif t=="siedlung":
                    self.orte[d["ort"]] = d
                elif t=="ortWeg":
                    self.orte.pop(d["ort"], None)
                elif t=="stand":
                    self.stand = d
                elif t not in ("raum", "takt", "gefaehrte"):
                    self.gehoert.append(d)
        except Exception as e:
            print(self.name, "Leitung", type(e).__name__, flush=True)
        for f in self.warten.values():
            if not f.done():
                f.set_result((False, "Leitung getrennt"))

    async def sende(self, typ, **f):
        self.nr += 1
        w = self.warten[self.nr] = asyncio.get_running_loop().create_future()
        await self.ws.send(json.dumps(dict(typ=typ, nr=self.nr, **f)))
        return w

    async def tu(self, typ, **f):
        return await asyncio.wait_for(await self.sende(typ, **f), 20)

    async def ja(self, typ, **f):
        ok, text = await self.tu(typ, **f)
        soll(ok, f"{self.name}: {typ} {f or ''}", text)
        return text

    async def nein(self, grund, typ, **f):
        ok, text = await self.tu(typ, **f)
        soll(not ok and grund in text, f"{self.name} darf nicht: {typ} {f or ''} ({text})", f"erwartet: {grund}")

    async def ab(self):
        await self.ws.close()
        await self.hoert


class Lauf:
    async def start(self):
        # Ein fremder Dienst auf diesem Port nähme die Testspieler sonst stillschweigend an.
        with socket.socket() as probe:
            probe.settimeout(2)
            if probe.connect_ex(("127.0.0.1", A.port))==0:
                raise SystemExit(f"Auf Port {A.port} läuft schon ein Dienst. Bitte mit --port einen freien wählen.")
        self.w = Rafferwelt(A.daten/"welt.db", spielregeln)
        self.w.versatz = getattr(self, "versatz", 0.)
        self.s = Dienst(self.w, 32)
        self.dienst = asyncio.create_task(self.s.laufen(A.port))
        await asyncio.sleep(.6)

    async def halt(self):
        self.versatz = self.w.versatz
        self.s.stop.set()
        await asyncio.wait_for(self.dienst, 20)

    @property
    def o(self):
        return self.w.land.orte[1]

    async def raffe(self, sekunden, schritt=1., bis=None, ziel=None):
        """Weltzeit vorstellen. Zwischen den Schritten laufen Leitungen und Dienst normal weiter.
        Mit `ziel` endet das Raffen bei dieser Weltzeit: Der Dienst zählt auch die Zeit mit, die das Rechnen selbst braucht."""
        rest = sekunden
        luft = time.monotonic()
        while (rest>0 if ziel is None else self.w.zeit<ziel) and not (bis and bis()):
            self.w.versatz += schritt
            self.w.tick(schritt, time.monotonic())
            rest -= schritt
            if time.monotonic()-luft>.05:
                self.s.versende()
                await asyncio.sleep(.01)
                luft = time.monotonic()
        await asyncio.sleep(.35)
        return bool(bis and bis())

    async def abwesend(self, sekunden, bis=None):
        """Tage der Abwesenheit. Ohne --voll springt die Weltuhr, gerechnet werden nur die letzten zwei Tage der Welt."""
        ziel = self.w.zeit+int(sekunden*1_000_000)
        if not A.voll and sekunden>720:
            sprung = int(sekunden/180-2)*180
            self.w.zeit += sprung*1_000_000
            for o in self.w.land.orte.values():
                o.zeit += sprung*1_000_000
            sekunden -= sprung
        return await self.raffe(sekunden, 180. if A.voll else 10., bis, ziel)

    def weg(self, von, nach, nah=1.2):
        """Kürzester Weg auf dem Meterraster. Der Dienst prüft jeden Schritt trotzdem selbst."""
        land = self.w.land.land
        a = (math.floor(von[0]*2), math.floor(von[1]*2))      # Zellen der Karte, gelaufen wird durch ihre Mitte.
        def ort(q):
            return q[0]/2+.25, q[1]/2+.25
        her, kosten, reihe, ziel = {}, {a:0.}, [(0., a, None)], None
        while reihe and len(her)<250000:
            c, q, vor = heapq.heappop(reihe)
            if q in her:
                continue
            her[q] = vor
            if math.dist(ort(q), nach)<=nah:
                ziel = q
                break
            for dx, dz in ((1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
                n = q[0]+dx, q[1]+dz
                if n in her or not land.gerade(*ort(q), *ort(n)):
                    continue
                k = c+math.hypot(dx, dz)*(1 if land.fuss(*ort(n), True) else 4)   # Mit Abstand zu Kanten gehen.
                if k<kosten.get(n, 1e9):
                    kosten[n] = k
                    heapq.heappush(reihe, (k, n, q))
        weg = []
        while ziel:
            weg.append(ort(ziel))
            ziel = her[ziel]
        return weg[::-1]

    async def geh(self, s, nach, nah=1.2, los=0):
        await asyncio.sleep(los)      # Nacheinander, sonst stehen sie sich am Altar im Weg.
        h = self.w.held[s.id]
        ende = time.monotonic()+90
        for versuch in range(16):
            weg = self.weg((h.x, h.z), nach, nah)
            fest, i = 0, 0
            while i<len(weg) and time.monotonic()<ende and fest<5:
                while i<len(weg) and math.hypot(weg[i][0]-h.x, weg[i][1]-h.z)<.3:
                    i += 1
                if i>=len(weg):
                    break
                x, z = weg[i][0]-h.x, weg[i][1]-h.z
                alt = h.x, h.z
                await s.sende("lauf", x=round(x, 3), z=round(z, 3), blick=int(math.degrees(math.atan2(x, z)))%360)
                await asyncio.sleep(.12)
                fest = fest+1 if math.hypot(h.x-alt[0], h.z-alt[1])<.05 else 0
            if math.hypot(h.x-nach[0], h.z-nach[1])<nah+.6 or time.monotonic()>ende:
                break
            # Hängengeblieben: einen Schritt zur Seite, wie es ein Mensch auch täte.
            await s.sende("lauf", x=math.sin(versuch*2.4), z=math.cos(versuch*2.4), blick=0)
            await asyncio.sleep(.35)
        await s.tu("lauf", x=0, z=0, blick=0)
        return math.hypot(h.x-nach[0], h.z-nach[1])

    def bauplatz(self):
        """Die nächste vom Altar aus erreichbare Stelle mit genug Grund für ein Dorf."""
        land = self.w.land.land
        stellen = sorted((math.dist(START, (x, z)), x, z) for x in range(-100, 101, 4) for z in range(-60, 160, 4) if 36<=math.dist(START, (x, z))<=100)
        for _, x, z in stellen:
            if land.fuss(x+.25, z+.25):
                plaetze = land.bauplaetze(x+.25, z+.25)
                # Einen Schritt daneben muss es auch noch reichen, sonst hängt das Gründen am halben Meter.
                if len(plaetze)>=8 and all(len(land.bauplaetze(x+.25+i, z+.25+j))>=8 for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))) and self.weg(START, (x+.25, z+.25)):
                    return x+.25, z+.25, len(plaetze)
        raise SystemExit("Kein erreichbarer Bauplatz gefunden.")

    def gleich(self, leute, was):
        """Alle verbundenen Mitspieler sehen denselben Ort, und zwar den des Dienstes."""
        soll_ = json.loads(json.dumps(self.w.land.standort(self.o)))
        fluechtig = ("prozent", "hinweis", "weltzeit")
        def kern(d):
            return {k: v for k, v in d.items() if k not in fluechtig}
        for s in leute:
            ist = s.orte.get(1, {})
            anders = [k for k in kern(soll_) if ist.get(k)!=soll_[k]]
            soll(not anders, f"{was}: {s.name} sieht den Stand des Dienstes", [(k, ist.get(k), soll_[k]) for k in anders][:3])

    def gold(self):
        self.w.sichern()
        # Ohne die Kassen des alten Dorfs und seiner Betriebe: Der Verkauf ins Umland schafft dort gewollt Münzen (lieferketten.UMLAND).
        dorf = {lieferketten.KASSE, lieferketten.TREUHAND, lieferketten.LEUTE, *map(lieferketten.konto, lieferketten.BETRIEBE)}
        fremd = sum(gold for name, gold in self.w.buch.db.execute("SELECT name,gold FROM kasse") if name in dorf)
        return dict(self.w.buch.besitzsummen())["gold"]-fremd

    async def haelt(self):
        """Eine kurze Pause in echter Zeit, damit ein mitlaufendes Spiel den Stand zeigen und fotografieren kann."""
        await asyncio.sleep(6 if A.spiel else .3)

    async def alles(self):
        A.daten.mkdir(parents=True, exist_ok=True)
        if (A.daten/"welt.db").exists():
            raise SystemExit("In diesem Ordner liegt schon eine Welt. Jeder Lauf braucht eine frische Datenbank.")
        await self.start()
        x, z, n = self.bauplatz()
        print(f"Bauplatz {x} {z}, {n} Plätze, {math.dist(START, (x, z)):.0f} m vom Altar", flush=True)
        a, b, c, d, e = leute = [Spieler(*t) for t in (("Amelie", "krieger", "w"), ("Bela", "bogen", "m"), ("Cora", "magie", "w"),
                                                      ("Dorin", "krieger", "m"), ("Edwin", "bogen", "m"))]
        for s in leute:
            await s.an()
        soll(len({s.id for s in leute})==5, "Fünf Spieler sind zugleich verbunden")
        start = time.monotonic()
        wege = await asyncio.gather(*(self.geh(s, (x+dx, z+dz), nah=.4, los=i) for i, (s, (dx, dz)) in enumerate(zip(leute, ((0, 0), (1.5, 0), (-1.5, 0), (0, 1.5), (0, -1.5))))))
        soll(max(wege)<4, "Alle laufen vom Altar zum Bauplatz", [(round(w), round(h.x, 1), round(h.z, 1)) for w, h in zip(wege, self.w.held.values())])
        print(f"Weg in {time.monotonic()-start:.0f} s", flush=True)

        print("\n— Gründen", flush=True)
        await a.ja("gruenden", name="Neuhain")
        if not self.w.land.orte:
            raise SystemExit("Ohne Gründung geht es nicht weiter.")
        await asyncio.sleep(1.5)
        await b.nein("Abstand", "gruenden", name="Birkenau")
        await asyncio.sleep(.4)
        self.gleich(leute, "Lager")
        soll(self.o.lager, "Es ist ein Lager")
        await b.nein("eigenen Siedlung", "bauen", bau="brunnen")
        summe = self.gold()
        for ware, menge in (("holz", 16), ("stein", 6), ("korn", 12), ("gold", 30)):
            await a.ja("lagern", ware=ware, menge=menge)
        await a.nein("Ab 3 Spielern", "bauen", bau="haus")
        await a.ja("bauen", bau="brunnen")
        soll(await self.raffe(120, .2, lambda: self.o.zahl("brunnen")==1), "Der Brunnen steht", self.o.notiz)
        await self.raffe(200)
        soll(not self.o.bewohner and not self.o.zug, "In ein Lager zieht niemand")
        await self.haelt()

        print("\n— Mitspieler", flush=True)
        gast = None
        if A.spiel:
            print("Warte auf das Spiel", A.spiel, flush=True)
            for _ in range(5400):
                gast = next((h for h in self.w.held.values() if h.name==A.spiel), None)
                if gast:
                    break
                await asyncio.sleep(1)
            soll(gast is not None, "Das Spiel ist verbunden")
            gast.x, gast.z = x+1.5, z+1.5
            summe += gast.gold
            await asyncio.sleep(4)
        await b.nein("Einladung", "beitreten", ort=1)
        for s in (b, c):
            await a.ja("einladen", ziel=s.id)
            await s.ja("beitreten", ort=1)
        soll(not self.o.lager, "Mit drei Spielern wird aus dem Lager eine Siedlung")
        await b.nein("Verwaltung", "einladen", ziel=d.id)
        await a.ja("ortRang", figur=b.id, rang="verwalter")
        await b.ja("einladen", ziel=d.id)
        await d.ja("beitreten", ort=1)
        await b.ja("einladen", ziel=e.id)
        await e.ja("beitreten", ort=1)
        if gast:
            await a.ja("einladen", ziel=gast.id)
            for _ in range(30):
                if gast.ort:
                    break
                await asyncio.sleep(1)
            soll(gast.ort==1, "Das Spiel nimmt die Einladung an")
        for s in (b, c, d, e):
            for ware, menge in (("holz", 12), ("stein", 4), ("korn", 12), ("gold", 28)):
                await s.ja("lagern", ware=ware, menge=menge)
        await self.raffe(2)
        self.gleich(leute, "Siedlung")

        print("\n— Zwei beauftragen im selben Augenblick", flush=True)
        vor = dict(self.o.kasse)
        paar = await asyncio.gather(a.sende("bauen", bau="hof"), b.sende("bauen", bau="haus"))
        erg = [await asyncio.wait_for(w, 20) for w in paar]
        soll(sorted(ok for ok, _ in erg)==[False, True], "Genau ein Auftrag gilt", erg)
        soll(vor["holz"]-self.o.kasse["holz"]==2, "Das Holz ist nur einmal abgebucht", (vor, self.o.kasse))
        soll(await self.raffe(120, .2, lambda: self.o.zahl("hof")+self.o.zahl("haus")>0), "Der erste Bau ist fertig", self.o.notiz)
        for bau in ("hof", "haus"):
            if not self.o.zahl(bau):
                await self.raffe(30, .2, lambda: not self.o.baustelle)
                await a.ja("bauen", bau=bau)
                await self.raffe(120, .2, lambda: self.o.zahl(bau))
        soll(self.o.zahl("hof")==1 and self.o.zahl("haus")>=1, "Hof und Wohnhaus stehen")

        print("\n— Zuzug", flush=True)
        soll(await self.raffe(180*4, 1., lambda: len(self.o.bewohner)>=2), "Bewohner ziehen von selbst zu", (self.o.bewohner, self.o.notiz))
        print("Bewohner:", [q["name"] for q in self.o.bewohner], flush=True)
        await self.raffe(3)
        self.gleich(leute, "Zuzug")
        await self.haelt()

        print("\n— Werkstatt", flush=True)
        soll(await self.raffe(180*6, 1., lambda: self.o.wunsch.get("bau")=="werkstatt" or self.o.baustelle.get("bau")=="werkstatt"),
             "Die Bewohner wünschen sich eine Werkstatt", (self.o.wunsch, self.o.notiz, self.o.kasse))
        await self.raffe(180*3, 1., lambda: self.o.baustelle.get("bau")=="werkstatt")
        soll(self.o.baustelle.get("bau")=="werkstatt" and self.o.baustelle["auto"], "Sie beginnen selbst damit", (self.o.baustelle, self.o.notiz, self.o.kasse))
        await d.nein("können das", "baustopp")
        await b.ja("baustopp")
        await self.raffe(180)
        soll(self.o.zahl("werkstatt")==0 and "werkstatt" in self.o.gestoppt, "Der Stopp gilt auch am nächsten Tag")
        await self.raffe(60, 1., lambda: not self.o.baustelle)
        await b.ja("bauen", bau="werkstatt")
        await self.raffe(6, .2)

        print("\n— Neustart des Dienstes mitten im Bau", flush=True)
        fort = dict(self.o.baustelle)
        await self.halt()
        await asyncio.gather(*(s.hoert for s in leute))
        await self.start()
        for s in leute:
            s.orte.clear()
            await s.an()
        soll(self.o.baustelle.get("bau")=="werkstatt" and self.o.baustelle["reserviert"]==fort["reserviert"], "Die Baustelle ist noch da", self.o.baustelle)
        soll(await self.raffe(120, .2, lambda: self.o.zahl("werkstatt")==1), "Die Werkstatt wird fertig", self.o.notiz)
        await self.raffe(2)
        self.gleich(leute, "Nach dem Neustart")
        await self.haelt()
        soll(await self.raffe(180*8, 1., lambda: any(q["job"]//10==next(k["platz"] for k in self.o.bauten if k["bau"]=="werkstatt") for q in self.o.bewohner)),
             "In der Werkstatt arbeitet jemand", (self.o.bewohner, self.o.notiz, self.o.kasse))

        print("\n— Leitungswechsel von Hand", flush=True)
        await b.nein("Recht", "ortRang", figur=a.id, rang="bau")
        await a.ja("ortRang", figur=b.id, rang="leitung")
        await asyncio.sleep(.4)
        soll(self.o.leitung==b.id and self.w.land.rang_von(self.o, a.id)=="verwalter", "Bela leitet, Amelie bleibt in der Verwaltung")
        self.gleich(leute, "Nach der Übergabe")
        await self.haelt()

        print("\n— Leitungswechsel nach langer Abwesenheit", flush=True)
        us = 1_000_000
        await b.ab()
        t0 = time.monotonic()
        await self.abwesend(FORT/us-3600)
        soll(not self.o.wechsel and self.o.leitung==b.id, "Kurz vor vierzehn Tagen ändert sich nichts", self.o.wechsel)
        soll(await self.abwesend(7200, lambda: bool(self.o.wechsel)), "Danach wird der Wechsel angekündigt")
        print(f"Vierzehn Tage in {time.monotonic()-t0:.0f} s gerafft", flush=True)
        await self.raffe(1)
        soll(self.o.wechsel.get("an")==a.id and a.orte[1]["neueLeitung"]=="Amelie" and a.orte[1]["neueLeitungTage"]==7, "Alle lesen: in sieben Tagen übernimmt Amelie",
             (self.o.wechsel, a.orte[1]["neueLeitung"], a.orte[1]["neueLeitungTage"]))
        await self.haelt()
        await b.an()
        await self.raffe(360)
        soll(not self.o.wechsel and self.o.leitung==b.id and not a.orte[1]["neueLeitung"], "Bela kommt wieder, die Ankündigung ist weg", self.o.wechsel)
        await b.ab()
        await self.abwesend(FORT/us+400, lambda: bool(self.o.wechsel))
        await self.haelt()
        await self.abwesend(FRIST/us+600, lambda: self.o.leitung!=b.id)
        soll(self.o.leitung==a.id, "Bela bleibt fort, nach 21 Tagen leitet Amelie", (self.o.leitung, self.o.wechsel))
        await b.an()
        await self.raffe(2)
        soll(self.w.land.rang_von(self.o, b.id)=="verwalter", "Bela ist nach der Rückkehr in der Verwaltung")
        briefe = [r[0] for r in self.w.buch.db.execute("SELECT betreff FROM sendung WHERE an=? ORDER BY id", (c.id,))]
        soll("Leitungswechsel angekündigt" in briefe and "Neue Leitung" in briefe, "Alle im Ort haben Post dazu", briefe)

        print("\n— Gasthaus als Rückkehrort", flush=True)
        soll(await self.raffe(180*12, 1., lambda: self.o.zahl("gasthaus")), "Die Bewohner bauen sich ein Gasthaus", (self.o.notiz, self.o.kasse))
        await a.ja("anwerben", beruf="Wirtin")
        soll(await self.raffe(180*12, 1., lambda: self.w.land.gasthaus(self.o)), "Eine Wirtin wohnt im Ort", (self.o.notiz, self.o.bewohner))
        platz, wer = self.w.land.gasthaus(self.o)
        fern = self.w.held[c.id]
        kennt = {s.id: 1 in self.w.held[s.id].gasthaeuser for s in leute}
        print("Kennen es schon:", [s.name for s in leute if kennt[s.id]], flush=True)
        soll(await self.geh(c, platz["tuer"], nah=1.5)<3, "Cora läuft zur Tür des Gasthauses", (fern.x, fern.z, platz))
        await self.raffe(2, .1)
        soll(fern.gasthaeuser==[1], "Cora kennt es jetzt", fern.gasthaeuser)
        soll(kennt[c.id] or any("kennst du jetzt" in m.get("text", "") for m in c.gehoert), "Das wird Cora gesagt")
        raus = math.dist(START, (self.o.x, self.o.z))
        ziel = tuple(m+(m-s)/raus*(self.o.weite+4) for m, s in zip((self.o.x, self.o.z), START))
        hier = min(((x+.25, z+.25) for x in range(int(ziel[0])-15, int(ziel[0])+16) for z in range(int(ziel[1])-15, int(ziel[1])+16)
                    if self.w.land.land.fuss(x+.25, z+.25) and not self.w.kampf.schutz(x+.25, z+.25)), key=lambda q: math.dist(q, ziel), default=None)
        soll(hier, "Vor dem Ort gibt es eine Stelle zum Fallen", ziel)
        fern.x, fern.z = hier           # Gestellt wird nur der Treffer, der Rückweg läuft durch den Dienst.
        besitz = fern.gold, dict(fern.beutel)
        self.w.kampf.einschlag(next(iter(self.w.kampf.menge.values())), fern, 500)
        await self.raffe(1, .1)
        soll(math.dist((fern.x, fern.z), platz["tuer"])<7 and self.w.land.land.ausgang(fern.x, fern.z, False), "Cora erwacht vor dem Gasthaus", (fern.x, fern.z, platz["tuer"]))
        soll(any(wer in m.get("text", "") for m in c.gehoert), "Die Wirtin spricht sie an", [m.get("text") for m in c.gehoert][-3:])
        soll((fern.gold, dict(fern.beutel))==besitz, "Dabei geht nichts verloren")
        soll(await self.geh(c, (self.o.x, self.o.z), nah=2)<4, "Von dort kommt sie zu Fuß zum Dorfplatz", (fern.x, fern.z))
        fern.x, fern.z = START[0]+25, START[1]
        self.w.kampf.einschlag(next(iter(self.w.kampf.menge.values())), fern, 500)
        soll((fern.x, fern.z)==START, "Näher an der Zuflucht bleibt es beim Altar", (fern.x, fern.z))
        await self.geh(c, (self.o.x, self.o.z), nah=3)
        await self.haelt()
        self.gleich(leute, "Am Ende")
        o = self.o
        print("\nEnde: Tag", o.tag, "Stufe", o.stufe, "Bewohner", len(o.bewohner), "Bauten", dict(collections.Counter(k["bau"] for k in o.bauten)), "Kasse", o.kasse, "Lohn", o.lohn, "Notiz", o.notiz)
        print("Münzen bei Spielern und Ort vorher", summe, "nachher", self.gold(), flush=True)
        soll(self.gold()==summe, "Bei Spielern und Ort ist keine Münze entstanden oder verschwunden", (summe, self.gold()))
        await self.haelt()
        for s in leute:
            await s.ab()
        await self.halt()
        print("\nErgebnis:", "alles erfüllt" if not fehler else f"{len(fehler)} Mängel: "+"; ".join(fehler), flush=True)


async def haupt():
    try:
        await asyncio.wait_for(Lauf().alles(), 28800 if A.voll else 9000 if A.spiel else 1500)   # 35 Tage einzeln rechnen dauert rund drei Stunden, auf vollem Rechner länger.
    except BaseException:
        # Sofort hinaus: der Dienst im selben Vorgang wartete sonst weiter auf seine Leitungen.
        traceback.print_exc()
        print("Ergebnis: abgebrochen", flush=True)
        os._exit(2)


asyncio.run(haupt())
sys.exit(bool(fehler))
