"""Privater Endpunkt für Aschflut. Nur Loopback, nie öffentlich binden."""
from __future__ import annotations
import argparse, asyncio, logging, signal, time, sys
from pathlib import Path
from collections import defaultdict,deque
from math import floor
from websockets.asyncio.server import serve,unix_serve
from websockets.exceptions import ConnectionClosed
if __name__=="__main__":sys.path.insert(0,str(Path(__file__).resolve().parent))
from kern import Halt, pruefe, lade, text, KACHEL, SICHT
from welt import Welt

TAKT=.10
# Beim Laden der Welt rechnet das Spiel so viel, dass seine Anmeldung viele Sekunden stocken kann (O94).
ANMELDEFRIST=15.


class Leitung:
    def __init__(self,ws,h,stand=lambda:0):
        self.h=h
        self.stand=stand        # letzte Buchung, die auf der Platte steht
        self.ws=ws
        self.fifo=deque()
        self.gehalten=deque()   # (Buchung, Text): wartet samt allem Späteren, bis die Buchung auf der Platte steht
        self.begruesst=False    # Vor dem Willkommen geht nichts anderes hinaus.
        self.gefaehrten={}
        self.weck=asyncio.Event()
        self.raum=None
        self.takt=None
        self.wartet=None
        self.teilbild=False
        self.verpasst=0
        self.budget=42.
        self.zuletzt=time.monotonic()
        self.gesendet=0
        self.langsam=False

    def buchen(self):
        jetzt=time.monotonic()
        self.budget=min(42.,self.budget+24.*(jetzt-self.zuletzt))
        self.zuletzt=jetzt
        if self.budget<1:
            return False
        self.budget-=1
        return True

    def wichtig(self,paket,fest=0,frei=False):
        """`frei`: Fremder Chat hängt an keiner Buchung und darf wartende Antworten überholen, nur nicht das Willkommen."""
        if fest or self.gehalten and not (frei and self.begruesst):
            # Die Reihenfolge bleibt. Auch die Antwort auf einen späteren Schritt überholt keine Buchung.
            if len(self.gehalten)>=1024:self.langsam=True
            else:self.gehalten.append((fest,text(paket)))
        elif len(self.fifo)>=64:
            self.langsam=True
        else:
            self.fifo.append(text(paket))
        self.weck.set()

    def freigeben(self,fest):
        while self.gehalten and self.gehalten[0][0]<=fest:
            yield self.gehalten.popleft()[1]

    def laufend(self,paket):
        """Von jedem Gefährten zählt nur das neueste Bild. Eine langsame Leitung staut so nichts an."""
        if paket["typ"]=="gefaehrteFort":
            self.gefaehrten.pop(paket["id"],None)
            self.wichtig(paket)
        else:
            self.gefaehrten[paket["id"]]=text(paket)
            self.weck.set()

    def bewegung(self,bild,takt):
        if bild is not None:self.raum=bild
        if self.takt:self.verpasst+=1
        self.takt=takt
        self.weck.set()

    async def schreiber(self):
        try:
            while True:
                await self.weck.wait()
                self.weck.clear()
                if self.langsam:
                    await self.ws.close(1013,"Langsamer Empfang")
                    return
                pakete=list(self.freigeben(self.stand()))
                if not self.begruesst:
                    if not pakete and not self.fifo:continue
                    if not pakete and self.gehalten:continue
                    self.begruesst=True
                pakete+=self.fifo
                self.fifo.clear()
                pakete+=self.gefaehrten.values()
                self.gefaehrten.clear()
                if self.raum:pakete.append(self.raum);self.raum=None
                if self.takt:pakete.append(self.takt);self.takt=None
                for p in pakete:
                    if self.ws.transport.get_write_buffer_size()>262144:
                        await self.ws.close(1013,"Empfang zu langsam")
                        return
                    await self.ws.send(p)
                    self.gesendet+=len(p)
        except (ConnectionClosed,asyncio.TimeoutError):
            await self.ws.close()


class Dienst:
    def __init__(self,welt,grenze=512):
        self.w=welt
        self.limit=grenze
        self.kanal={}
        self.stop=asyncio.Event()
        self.zyklen=deque(maxlen=14400)
        self.raster=deque(maxlen=14400)
        self.last=0
        self.fatal=False
        self.fragende=0

    async def beitritt(self,ws):
        if ws.request.path!="/welt" or len(self.kanal)>=self.limit:
            await ws.close(1008,"Falscher Pfad." if ws.request.path!="/welt" else "Die Welt ist gerade voll.")
            return
        h=task=None
        try:
            d=await self.namensfragen(ws)
            pruefe(d["typ"]=="beitritt","Anmeldung erwartet.")
            pruefe(len(self.kanal)<self.limit,"Welt voll.")
            h,ticket=self.w.neu(d)
            l=self.kanal[h.id]=Leitung(ws,h,lambda:self.w.buch.fest)
            l.teilbild=d.get("teilbild")==1
            l.wichtig(dict(typ="willkommen",id=h.id,ticket=ticket,stand=h.nr,version=1),self.offen(self.w.buch.wichtig))
            self.w.stand(h)
            self.w.schritt(True)
            task=asyncio.create_task(l.schreiber())
            async for paket in ws:
                if self.fatal or self.w.gesperrt:break
                if not l.buchen():
                    await ws.close(1008,"Befehlsrate überschritten")
                    break
                pruefe(isinstance(paket,str),"Text erwartet.")
                z=lade(paket)
                alt=h.nr
                try:
                    nachricht=self.w.tun(h,z)
                    fest=self.w.schritt()
                    # Eine Wiederholung bekommt die gespeicherte Antwort. Auch die muss erst auf der Platte stehen.
                    if z["nr"]<=alt:fest=self.w.buch.wichtig
                    l.wichtig(dict(typ="ok",nr=z["nr"],text=nachricht),self.offen(fest))
                except Halt as e:
                    nr=z.get("nr")
                    l.wichtig(dict(typ="fehler",nr=nr if type(nr) is int and 0<nr<=2147483647 else 0,
                                    stand=h.nr,text=str(e)),self.offen(self.w.schritt()))
        except (asyncio.TimeoutError,ConnectionClosed):
            pass
        except (ValueError,TypeError,RecursionError,OverflowError) as e:
            if h is None:
                try:
                    await ws.send(text(dict(typ="fehler",nr=0,text=str(e) if isinstance(e,Halt) else "Ungültige Anmeldung.")))
                except ConnectionClosed:
                    pass
            await ws.close(1008,"Anfrage abgelehnt")
        except Exception as e:
            self.anhalten(e)
        finally:
            if getattr(ws,"fragt",False):self.fragende-=1
            if task:
                task.cancel()
                self.kanal.pop(h.id,None)
                if not self.fatal:self.w.weg(h)
                await asyncio.gather(task,return_exceptions=True)

    async def namensfragen(self,ws):
        """Vor dem Beitritt darf der Client Namen prüfen. Liefert die erste andere Nachricht."""
        frist=ANMELDEFRIST
        for _ in range(61):
            paket=await asyncio.wait_for(ws.recv(),frist)
            pruefe(isinstance(paket,str),"Text erwartet.")
            d=lade(paket)
            if d.get("typ")!="namefrei":return d
            pruefe(d.keys()<={"typ","name","art"} and hasattr(self.w,"namensfrage"),"Unbekannte Anfrage.")
            pruefe(self.fragende<64 or frist>ANMELDEFRIST,"Gerade fragen sehr viele. Bitte gleich noch einmal versuchen.")
            name=d.get("name")
            pruefe(type(name) is str and len(name)<=60,"Name fehlt.")
            if frist==ANMELDEFRIST:
                self.fragende+=1
                ws.fragt=True
                frist=120.
            await ws.send(text(dict(typ="namefrei",name=name,**self.w.namensfrage(name,d.get("art","figur")))))
            await asyncio.sleep(.25)
        raise Halt("Zu viele Namensfragen. Bitte neu verbinden.")

    def offen(self,fest):
        return fest if fest>self.w.buch.fest else 0

    def gespeichert(self):
        """Der Schreibstrang ist eine Buchung weiter oder gescheitert. Läuft im Strang des Netzes."""
        if self.w.buch.fehler:
            # Was wartet, wird nie bestätigt. Nach dem Neustart gilt der Stand der Datei.
            self.w.gesperrt=self.fatal=True
            self.stop.set()
            return
        for l in self.kanal.values():
            if l.gehalten:l.weck.set()

    def anhalten(self,e):
        """Nicht zu behebender Fehler. Die Welt sperrt sich, die Ursache steht genau einmal im Protokoll."""
        if self.w.buch.fehler:logging.error("Die Welt hält an, das Speichern ist gescheitert.")
        elif not self.fatal:logging.error("Die Welt hält an: %s",type(e).__name__,exc_info=e)
        self.w.gesperrt=self.fatal=True
        self.stop.set()

    def figur(self,i,h):
        g=self.w.schild.get(i)
        return text(dict(h.figur(),gilde=g) if g else h.figur())

    def versende(self):
        for i,ns in self.w.meldungen:
            if i in self.kanal:
                l=self.kanal[i]
                if ns["typ"] in ("gefaehrte","gefaehrteFort"):l.laufend(ns)
                else:l.wichtig(ns,self.offen(getattr(ns,"fest",0) or 0),ns["typ"]=="chat")
        self.w.meldungen.clear()
        if not self.kanal:
            return
        # Gemeinsame 12-Meter-Felder. Bei normalen Laufgeschwindigkeiten bleibt
        # das äußere Sichtband (90 + halbe Diagonale + zwei Takte) unter 100 m.
        # Auf 100 m gelangt ein Beobachter nie an spielrelevante Berechtigungen.
        uhr=self.w.takt
        figuren=dict(self.w.held)
        for modul in self.w.module:figuren.update(modul.figuren())
        teile={i:f"{i},{round(h.x*100)},{round(h.z*100)},{h.blick},{h.hp},{h.aktion}" for i,h in figuren.items()}
        # Der interne Schlüssel ändert sich auch beim Kleidungswechsel.
        merkmale={i:(i,h.rolle,(h.stufe*16+getattr(h,"getragen",0),self.w.schild.get(i,""),getattr(h,"gegen",0))) for i,h in figuren.items()}
        signatur=(*(merkmale[i] for i in sorted(figuren)),tuple(sorted(self.w.unsichtbar)))
        if uhr%3==0 or signatur!=getattr(self,"personal",None):
            self.gebiete={}
            self.personal=signatur
            self.akteure=defaultdict(list)
            for i,h in sorted(figuren.items()):
                if i in self.w.unsichtbar:continue
                self.akteure[floor(h.x/KACHEL),floor(h.z/KACHEL)].append((i,h.x,h.z))
        takt0='{"typ":"takt","takt":'+str(uhr)+',"werte":['
        bild0='{"typ":"bild","takt":'+str(uhr)+',"figuren":['
        stapel={};daten={};wechsel={}
        for i,l in self.kanal.items():
            if not l.begruesst and l.gehalten:continue  # Sein Beitritt steht noch nicht auf der Platte.
            h=l.h
            ort=(floor(h.x/12),floor(h.z/12))
            if ort not in self.gebiete:
                x,z=ort[0]*12+6,ort[1]*12+6
                ids=[]
                for u in range(floor((x-90)/KACHEL),1+floor((x+90)/KACHEL)):
                    for v in range(floor((z-90)/KACHEL),1+floor((z+90)/KACHEL)):
                        for j,bx,bz in self.akteure.get((u,v),()):
                            if (bx-x)*(bx-x)+(bz-z)*(bz-z)<=8100:ids.append(j)
                ids.sort()
                self.gebiete[ort]=tuple(ids),tuple(merkmale[j] for j in ids),set(ids)
            ids,sig,einwohner=self.gebiete[ort]
            schluessel=ort
            if i not in einwohner:
                # Zum Beispiel nach Rückkehr zum Altar.
                schluessel=(i,)
                ids=ids+(i,)
                sig=sig+(merkmale[i],)
            if schluessel not in stapel:
                abstand=max(1,min(5,(len(ids)+96)//97))
                welle={j for j in ids if j%abstand==uhr%abstand or figuren[j].aktion==2 or j>=1000000}
                worte=",".join(teile[j] for j in ids if j in welle)
                stapel[schluessel]=[welle,worte,None]
            paket=stapel[schluessel]
            bild=None
            if l.wartet is not sig:
                vor=l.wartet
                if vor is not None and vor!=sig and l.teilbild:
                    paar=(id(vor),schluessel)
                    if paar not in wechsel:
                        alt=set(vor)
                        neu=[j for j,rolle,stufe in sig if (j,rolle,stufe) not in alt]
                        verbleiben=set(ids)
                        loeschen=[j for j,_,_ in vor if j not in verbleiben]
                        for j in neu:
                            if j not in daten:daten[j]=self.figur(j,figuren[j])
                        delta=('{"typ":"wechsel","takt":'+str(uhr)+',"entfernt":'+text(loeschen)+
                               ',"neu":['+",".join(daten[j] for j in neu)+"]}")
                        wechsel[paar]=(vor,delta)
                    # Ein ungesendetes Vollbild und die neue Änderung bilden
                    # eine geordnete Folge. Nur Bewegungswerte dürfen verfallen.
                    if l.raum:l.fifo.append(l.raum);l.raum=None
                    if len(l.fifo)<64:l.fifo.append(wechsel[paar][1])
                    else:l.langsam=True
                elif vor!=sig:
                    if not paket[2]:
                        for j in ids:
                            if j not in daten:daten[j]=self.figur(j,figuren[j])
                        paket[2]=bild0+",".join(daten[j] for j in ids)+"]}"
                    bild=paket[2]
                l.wartet=sig
            werte=paket[1]
            if i not in paket[0]:werte+=("," if werte else "")+teile[i]
            if h.duel and h.duel in teile and h.duel not in paket[0]:werte+=","+teile[h.duel]
            l.bewegung(bild,takt0+werte+"]}")

    async def uhr(self,stopdatei=None):
        if self.w.buch.getrennt:
            schleife=asyncio.get_running_loop()
            self.w.buch.db.rufe.append(lambda:schleife.call_soon_threadsafe(self.gespeichert))
        letzter=time.monotonic();ziel=letzter
        while not self.stop.is_set():
            ziel+=TAKT
            await asyncio.sleep(max(0.,ziel-time.monotonic()))
            if self.fatal:break  # Der Schreiber ist in der Pause gescheitert.
            t=time.monotonic()
            try:
                self.w.tick(t-letzter,t)
                self.versende()
            except Exception as e:
                self.anhalten(e)
                break
            for i in [i for i in getattr(self.w,"hinaus",()) if i in self.kanal]:
                asyncio.ensure_future(self.kanal[i].ws.close(1008,"Zugang gesperrt"))
            if hasattr(self.w,"hinaus"):self.w.hinaus.clear()
            self.last=max(self.last,len(self.kanal))
            self.zyklen.append(1000*(time.monotonic()-t))
            self.raster.append(1000*(t-letzter))
            letzter=t
            if t-ziel>TAKT:ziel=t
            if stopdatei and self.w.takt%5==0 and stopdatei.exists():
                self.stop.set()
        return True

    async def laufen(self,port,stoppfad=None,sockel=None):
        loop=asyncio.get_running_loop()
        for sig in (signal.SIGTERM,signal.SIGINT):
            try:loop.add_signal_handler(sig,self.stop.set)
            except NotImplementedError:pass
        parameter=dict(origins=[None],compression=None,server_header=None,open_timeout=ANMELDEFRIST,
                       close_timeout=2.,max_size=2048,max_queue=8,ping_interval=20.,
                       ping_timeout=10.,write_limit=65536,backlog=128)
        if sockel:
            if sockel.is_socket() and not sockel.is_symlink():sockel.unlink()
            netz=unix_serve(self.beitritt,str(sockel),**parameter)
        else:
            netz=serve(self.beitritt,"127.0.0.1",port,**parameter)
        async with netz as server:
            if sockel:sockel.chmod(0o600)
            print("Welt v1 bereit",sockel if sockel else server.sockets[0].getsockname()[1],"Grenze",self.limit,flush=True)
            await self.uhr(stoppfad)
            if self.fatal:
                await asyncio.gather(*(l.ws.close(1011,"Die Welt musste anhalten") for l in list(self.kanal.values())),return_exceptions=True)
        if self.fatal:
            try:self.w.buch.db.close()
            except Exception:pass  # Was nicht gespeichert ist, wurde auch nie bestätigt.
            # Ende mit Fehlernummer 1, damit eine Aufsicht neu starten kann. Dann gilt der Stand der Datei.
            raise SystemExit("Welt angehalten. Es gilt der zuletzt gespeicherte Stand.")
        self.w.pause()


def spielregeln(w):
    from orte import Landrecht
    from kampf import Kampf
    from markt import Markt
    ort=Landrecht(w)
    markt=Markt(w,ort)
    Kampf(w,ort)
    from gruppen import Gruppen
    gruppen=Gruppen(w)
    w.land=ort
    from muehle import Muehle
    Muehle(w)
    from lieferketten import Lieferketten
    Lieferketten(w)
    from geschichte import Geschichte
    Geschichte(w)
    from post import Post
    from auktion import Auktion
    from verwaltung import Verwaltung
    from tickets import Tickets
    from eingriffe import Eingriffe
    post=Post(w,markt)
    auktion=Auktion(w,post)
    v=Verwaltung(w,post,auktion,ort)
    t=Tickets(w,post,v)
    e=Eingriffe(w,v,post,auktion,t)
    from chat import Chat
    chat=Chat(w,post,v,e,t)
    from freunde import Freunde
    freunde=Freunde(w,post,chat)
    from gilden import Gilden
    Gilden(w,post,v,chat,freunde)
    from gruppensuche import Gruppensuche
    Gruppensuche(w,gruppen,chat)


async def haupt():
    parser=argparse.ArgumentParser()
    parser.add_argument("--sockel",type=Path,help="Privater Unix-Socket des eigenen Dienstes")
    parser.add_argument("--db",type=Path,required=True)
    parser.add_argument("--port",type=int,default=28761)
    parser.add_argument("--plaetze",type=int,choices=range(2,601),metavar="2-600",default=128,help="Figuren zugleich (O76: 60 kommen am ersten Abend im selben Augenblick)")
    parser.add_argument("--stopdatei",type=Path)
    parser.add_argument("--web",type=int,help="Loopback-Port für die Website")
    parser.add_argument("--webschluessel",type=Path)
    p=parser.parse_args()
    if p.sockel:
        from karte import welt
        if welt().probe:raise RuntimeError("Die Karte hat nur einen Prüfstatus.")
    from besitz import vorher_sichern
    kopie=vorher_sichern(p.db)
    if kopie:print("Welt vor der Umstellung gesichert:",kopie,flush=True)
    w=Welt(p.db,spielregeln,getrennt=True)
    w.buch.db.fertig()
    s=Dienst(w,p.plaetze)
    if p.web:
        from webzugang import Webzugang
        netz=await Webzugang(w,p.webschluessel.read_bytes().strip()).dienst(p.web)
        print("Webzugang bereit",p.web,flush=True)
    await s.laufen(p.port,p.stopdatei,p.sockel)
    print("Ordentlich beendet. Spitze",s.last,flush=True)


if __name__=="__main__":
    asyncio.run(haupt())
