"""Prüfserver für den Weg in die Versunkene Mühle (O66): echter Weltdienst auf 127.0.0.1, dazu Mitspieler über echte Verbindungen.

Aufruf: python -B muehlenprobe.py DATENORDNER PORT ganz|abbruch|suche|weg|stau|tier|freunde KARTE [trocken]
KARTE ist die gemessene welt.zip (Doku/Wo-ist-was/gemeinsame-welt.md).
„ganz“: volle Gruppe, das Spiel übernimmt Bela. „abbruch“: nur Bela und Amelie, dazu Hochwasser.
„tier“: Bela und Gerold sind Wildhüter und stehen bei einem Wächter, der hier viel aushält.
Die Mitspieler entscheiden wie in test_muehle.Spieler. Sehen dürfen sie den Weltstand, handeln nur über Nachrichten; laufen müssen sie selbst.
„stau“: Bela und Amelie; das Spiel steht 15 s, währenddessen fällt ein Gegner (O166).
„trocken“ spielt auch Bela hier, ganz ohne Spiel.
Schreibt karte.txt (Name=Weltkonto), trennt Bela mit der Datei „trenne“, endet mit „stop“. Mühlenzahlen bleiben unberührt.
"""
import asyncio
import json
import math
import random
import sqlite3
import sys
import threading
import time
from pathlib import Path

from websockets.sync.client import connect

import karte as landkarte
from begleiter import Punkt
from dienst import Dienst, spielregeln
from kern import GEGNER_AB, Halt
from muehle import TOR
from test_muehle import Spieler
from welt import Welt
from weltraster import Weltraster

D, PORT, TEIL = Path(sys.argv[1]), int(sys.argv[2]), sys.argv[3]
SPIEL = "Bela"
GRUPPE = (("Bela", "bogen", 1), ("Amelie", "magie", 1), ("Cora", "krieger", 1), ("Gerda", "magie", 3), ("Dario", "krieger", 2))
WER = GRUPPE if TEIL=="ganz" else (("Bela", "bogen", 0),) if TEIL=="weg" else (("Bela", "wildhueter", 3), ("Gerold", "wildhueter", 1)) if TEIL=="tier" else GRUPPE[:3] if TEIL=="freunde" else GRUPPE[:2]
GEGNER = GEGNER_AB+4       # der Wächter südlich des Feuers, nur für „tier“
START = time.monotonic()


def sag(*was): print(f"{time.monotonic()-START:7.1f}", *was, flush=True)


class Mitspieler(threading.Thread):
    """Eine Verbindung. Gibt sich gegenüber Spieler als dessen Prüfumgebung aus (w, wuerfel, tu)."""
    def __init__(self, w, name, rolle, ticket, samen):
        super().__init__(daemon=True, name=name)
        self.w, self.rolle, self.ticket, self.wuerfel = w, rolle, ticket, random.Random(samen)
        self.richtung, self.gesagt, self.frei_ab = (0., 0.), None, 0.
        self.lauf_ab = 0.
        self.stand, self.stand_ab, self.seit_bis, self.seite, self.zuletzt = (0., 0.), 0., 0., 1, 0.

    def sende(self, typ, **f):
        time.sleep(max(0., self.frei_ab-time.monotonic()))
        self.frei_ab = max(time.monotonic(), self.frei_ab)+.045     # unter der Befehlsrate bleiben
        self.nr += 1
        self.ws.send(json.dumps(dict(typ=typ, nr=self.nr, **f)))
        while True:
            p = json.loads(self.ws.recv(15))
            if p["typ"] in ("ok", "fehler") and p.get("nr")==self.nr:
                return p

    def leeren(self):
        """Gelesenes wegwerfen. Staut es sich, kommt auch kein Lebenszeichen mehr an."""
        try:
            while True: self.ws.recv(0)
        except TimeoutError: pass

    def tu(self, h, typ, **f):
        jetzt = self.w.heute
        if typ in ("klassenkunst", "rollenkunst") and h.id in self.w.wege.vorrat:
            v = self.w.wege.vorrat[h.id]
            if (v.kunst[f["platz"]-2] if typ=="klassenkunst" else v.rolle[f["platz"]])>jetzt: raise Halt("lädt noch")
        if jetzt<h.bereit: raise Halt("Noch nicht bereit.")
        p = self.sende(typ, **f)
        if p["typ"]=="fehler": raise Halt(p["text"])

    def lenken(self):
        jetzt = time.monotonic()
        if self.richtung!=self.gesagt or self.richtung!=(0., 0.) and jetzt>self.lauf_ab:
            x, z = self.richtung
            self.sende("lauf", x=x, z=z, blick=round(math.degrees(math.atan2(-x, z)))%360 if x or z else self.h.blick)
            self.gesagt, self.lauf_ab = self.richtung, jetzt+.25

    def run(self):
        while not (D/"stop").exists():
            try:
                with connect(f"ws://127.0.0.1:{PORT}/welt", proxy=None, compression=None, max_size=None) as self.ws:
                    self.ws.send(json.dumps(dict(typ="beitritt", version=1, teilbild=1, name=self.name, rolle=self.rolle, form="w", ticket=self.ticket)))
                    while (p := json.loads(self.ws.recv(15)))["typ"] not in ("willkommen", "fehler"): pass
                    if p["typ"]=="fehler": raise Halt(p["text"])
                    self.nr, self.h = p["stand"], self.w.held[p["id"]]
                    sag(self.name, "da, Weg", self.h.weg, "Stufe", self.h.stufe)
                    self.spielen()
            except Exception as e:
                sag(self.name, "getrennt:", type(e).__name__, e)
                time.sleep(1)

    def suchen(self):
        """Teil „suche“: hängt aus und nimmt auf; nach der Datei „bewirb“ bewirbt sie sich selbst bei Bela."""
        w, h = self.w, self.h
        g, s = w.gruppen, w.gruppensuche
        if not (D/"bewirb").exists():
            sag(self.name, self.sende("sucheAushang", zweck="Mühle", grad=1, rolle=1, rollen=[0, 2], klassen=["bogen", "magie"], ab=1, bis=20)["text"])
        while not (D/"stop").exists():
            time.sleep(.2)
            self.leeren()
            for i, j in list(s.bewerber):
                if j==h.id: sag(self.name, self.sende("sucheAntwort", figur=i, ja=True)["text"])
            if (D/"bewirb").exists() and h.id not in g.partner:
                if h.id in s.gesuch: self.sende("sucheEnde")
                for i in list(s.gesuch):
                    if i!=h.id and (h.id, i) not in s.bewerber: sag(self.name, self.sende("sucheBewerben", gesuch=i, rolle=1)["text"])

    def begleiten(self):
        """Teil „tier“: ruft den Bären und bleibt stehen."""
        sag(self.name, self.sende("tierRufen", art="baer")["text"])
        while not (D/"stop").exists():
            time.sleep(.1)
            self.leeren()

    def gesellig(self):
        """Teil „freunde“: nimmt an, was von Bela kommt. Cora schreibt nach der Datei „rede“ eine Zeile in den Chat der Umgebung und geht nach „geh“, Amelie gründet nach „ruf“ eine eigene Gilde."""
        bela = 0
        gefragt = gerufen = False
        while not (D/"stop").exists():
            time.sleep(.7)
            self.leeren()
            bela = bela or next((p.id for p in list(self.w.held.values()) if p.name==SPIEL), 0)
            if not bela: continue
            if self.name=="Cora":
                if (D/"geh").exists():
                    self.ws.close()
                    sag("Cora geht")
                    while not (D/"stop").exists(): time.sleep(.5)
                    return
                if (D/"rede").exists():
                    (D/"rede").unlink()
                    sag("Cora schreibt:", self.sende("chat", kanal="umgebung", an="", text="Ist hier noch jemand auf dem Weg zur Mühle?")["text"])
                self.sende("freundAntwort", figur=bela, ja=True)
                continue
            if not gefragt: gefragt = True; sag("Amelie", self.sende("freundAnfragen", name=SPIEL)["text"])
            if not (D/"ruf").exists(): self.sende("gildeAntwort", gilde=1, ja=True)
            elif not gerufen:
                gerufen = True
                sag("Amelie", self.sende("gildeGruenden", name="Morgenwacht")["text"])
                sag("Amelie", self.sende("gildeEinladen", name=SPIEL)["text"])

    def spielen(self):
        if TEIL=="suche": return self.suchen()
        if TEIL=="tier": return self.begleiten()
        if TEIL=="freunde": return self.gesellig()
        w, h, g = self.w, self.h, self.w.gruppen
        hirn = lauf = fertig = None
        gestorben = False
        while not (D/"stop").exists():
            time.sleep(.09)
            self.leeren()
            alle = {p.name:p for p in list(w.held.values())}
            bela, mit = alle.get(SPIEL), g.partner.get(h.id, ())
            if self.name=="Amelie" and bela and (not mit or mit[0]==h.id):
                for n, _, _ in WER:
                    p = alle.get(n)
                    if p and p is not h and p.id not in g.partner and p.id not in g.post and len(mit)<5 and w.heute>=g.warte.get(h.id, 0) and math.dist((p.x, p.z), (h.x, h.z))<14:
                        a = self.sende("gruppeEinladen", ziel=p.id)
                        sag("Einladung an", n, a["text"])
                        time.sleep(1)
                        break
            if h.id in g.post:
                sag(self.name, self.sende("gruppeAnnehmen", einladung=g.post[h.id][0])["text"])
            l = w.muehle.lauf(h)
            if l is None:
                da = w.muehle.der_gruppe(h) if h.id in g.partner else None
                if da and bela and bela.id in da.drin and not da.gewonnen and not da.kampf():
                    sag(self.name, "tritt ein:", self.sende("muehleBetreten", grad=da.grad)["text"])
                elif self.name==SPIEL and not da and len(mit)==len(WER) and math.dist(TOR, (h.x, h.z))<14 and not fertig:
                    sag(self.name, "beginnt:", self.sende("muehleBetreten", grad=0)["text"])
                continue
            if l is not lauf:
                lauf, hirn = l, Spieler(self, l, h)
                hirn.geh = lambda x, z, nah=.3, dt=.1:self.geh(l, x, z, nah)
            if (h.hp<=0)!=gestorben:
                gestorben = h.hp<=0
                sag(self.name, "liegt" if gestorben else "steht wieder")
            if l.gewonnen:
                fertig = fertig or time.monotonic()
                if time.monotonic()-fertig>25:
                    sag(self.name, self.sende("muehleVerlassen")["text"])
                    time.sleep(3)
                    if self.name==SPIEL: (D/"stop").touch()
                continue
            self.richtung = (0., 0.)
            # Ohne Bela geht niemand weiter; wer angegriffen wird, wehrt sich. Vor dem ersten Kampf wartet die Gruppe auf alle.
            if l.kampf() or bela and bela.id in l.drin and len(l.drin)==len(WER) and not (D/"warte").exists():
                try: hirn.tick()
                except RuntimeError: pass          # Der Dienst hat die Liste gerade geändert.
            self.lenken()

    def geh(self, l, x, z, nah):
        h = self.h
        if math.dist((h.x, h.z), (x, z))<=nah or h.id in self.w.kampf.anlauf: return
        q = l.raum.naechster(h.x-l.ox, h.z-l.oz, x-l.ox, z-l.oz)
        if q is None: return
        dx, dz = q[0]+l.ox-h.x, q[1]+l.oz-h.z
        d = math.hypot(dx, dz) or 1
        dx, dz = dx/d, dz/d
        # Figuren sind fest: Wer nicht vorankommt, weicht seitlich aus.
        t = time.monotonic()
        if t-self.zuletzt>.6 or math.dist(self.stand, (h.x, h.z))>.35: self.stand, self.stand_ab = (h.x, h.z), t
        self.zuletzt = t
        if t-self.stand_ab>.9: self.stand_ab, self.seit_bis, self.seite = t+.7, t+.7, -self.seite
        if t<self.seit_bis:
            # Über 90 Grad: Wer jemanden berührt, kommt nur ganz ohne Anteil zu ihm hin frei, am anderen entlang gleitet niemand.
            c, s = math.cos(1.9), math.sin(1.9)*self.seite
            dx, dz = dx*c-dz*s, dx*s+dz*c
        self.richtung = round(dx, 2), round(dz, 2)


def stauen(w, s):
    """Teil „stau“ (O166): Niemand fällt. Nach der Datei „stau“ stirbt sofort ein Gegner; „sicht“ nennt, wen Belas Spiel kennen muss."""
    for l in list(w.muehle.laeufe.values()):
        bela = next((h for h in l.leute() if h.name==SPIEL), None)
        for h in l.leute(): h.hp = 100
        wach = [v for v in l.menge.values() if v.wach]
        if bela and any(v.stark==1 for v in wach) and any(v.stark==0 for v in wach): (D/"bereit").touch()
        if bela and (D/"stau").exists() and not (D/"gefallen").exists():
            v = min((v for v in l.menge.values() if v.zone==1), key=lambda v:(v.stark, v.hp))
            l.treffen(bela, v, v.hp)
            sag("Gefallen:", v.name, v.id)
            (D/"gefallen").write_text(str(v.id), "utf8")
    for i, k in list(s.kanal.items()):
        if k.h.name==SPIEL and k.wartet:
            (D/"sicht.neu").write_text(",".join(map(str, sorted(m[0] for m in k.wartet))), "utf8")
            try: (D/"sicht.neu").replace(D/"sicht")
            except PermissionError: pass       # Das Spiel liest gerade; gleich noch einmal.


async def haupt():
    D.mkdir(parents=True, exist_ok=True)
    landkarte.welt = lambda:Weltraster(sys.argv[4])
    w = Welt(D/"welt.db", spielregeln, getrennt=True)
    w.muehle.tag = lambda:100 if TEIL=="ganz" else 103      # 103: Hochwasser
    karte = {}
    for i, (name, rolle, weg) in enumerate(WER):
        h, karte[name] = w.neu(dict(typ="beitritt", version=1, name=name, rolle=rolle, form="w", figurenId=i%3, herkunft=1))
        h.weg = weg
        if TEIL=="weg": h.stufe = 2      # bleibt am Feuer der Zuflucht
        elif TEIL=="tier":
            v = w.kampf.menge[GEGNER]
            orte = [Punkt(v.x+math.sin(a*math.pi/12)*r, v.z+math.cos(a*math.pi/12)*r) for r in (9, 10, 11, 12) for a in range(24)]
            orte = [q for q in orte if w.wege.feld(h).gerade(q, v)]
            h.x, h.z = (lambda q:(q.x, q.z))(orte[i*2])
        else: w.muehle.hinaus(h)
        sag(name, "steht bei", round(h.x, 1), round(h.z, 1))
        h.beutel["holz"], h.beutel["erz"] = 4, 2
    w.sichern()
    for h in list(w.held.values()): w.weg(h)
    s = Dienst(w, 16)
    dienst = asyncio.create_task(s.laufen(PORT, D/"stop", None))
    await asyncio.sleep(1)
    (D/"karte.txt").write_text("\n".join(f"{k}={v}" for k, v in karte.items()), "utf8")
    for i, (name, rolle, _) in enumerate(WER):
        if name!=SPIEL or "trocken" in sys.argv: Mitspieler(w, name, rolle, karte[name], 7+i).start()
    alt = None
    while not dienst.done():
        await asyncio.sleep(.25)
        if (D/"trenne").exists():
            (D/"trenne").unlink()
            for i, l in list(s.kanal.items()):
                if l.h.name==SPIEL: sag("Leitung von", SPIEL, "gekappt"); l.ws.transport.abort()
        if TEIL=="stau": stauen(w, s)
        for h in list(w.held.values()):
            if (D/"stufe").exists(): (D/"stufe").unlink(); h.stufe = 3; w.stand(h); sag(h.name, "ist Stufe 3")
            t = w.wege.tiere.da.get(h.id) if h.name==SPIEL else None
            if t and (D/"wunde").exists(): (D/"wunde").unlink(); t.leben = .21; sag("Tier verletzt")
            if t and (D/"ohnmacht").exists(): (D/"ohnmacht").unlink(); t.schild = 0; w.wege.tiere.leiden(t, 1e6); sag("Tier ohnmächtig")
            if h.name==SPIEL and (D/"tor").exists(): (D/"tor").unlink(); w.muehle.hinaus(h); sag(h.name, "steht am Eingang")
            if (D/"kampf").exists(): (D/"kampf").unlink(); w.wege.voll(h).kampf_bis = w.heute+6; sag(h.name, "ist im Kampf")
        if TEIL=="tier" and (v := w.kampf.menge.get(GEGNER)) and 0<v.hp<70: v.hp = v.maxhp
        for l in list(w.muehle.laeufe.values()):
            lage = l.platz, l.offen, l.gewonnen, l.kampf(), l.geflutet, len(l.drin), l.rad[0] if l.rad else None
            if lage!=alt:
                alt = lage
                sag("Raum", l.platz, "offen" if l.offen else "zu", "gewonnen" if l.gewonnen else "", "Kampf" if l.kampf() else "ruhig", "geflutet" if l.geflutet else "",
                    "Rad" if l.rad and l.rad[0]==0 else "Hebel" if l.rad else "", [(p.name, p.hp) for p in l.leute()], [(v.name, v.hp) for v in l.menge.values() if v.wach])
    db = sqlite3.connect(D/"welt.db")
    for r in db.execute("SELECT s.held,s.grad,s.siege,s.best,t.siege FROM muehlensieg s LEFT JOIN muehlentag t ON t.held=s.held"): sag("Sieg gebucht", r)
    sag("Dienst", "FEHLER" if s.fatal else "ordentlich beendet")

if __name__=="__main__":
    asyncio.run(haupt())
