"""Einziger Weg der Website in die Welt. Nur Loopback, jede Anfrage und jede Antwort signiert.

Eine Zeile Anfrage, eine Zeile Antwort: <HMAC-SHA256> <JSON>. Schreibende Aktionen tragen eine Einmal-Kennung.
"""
from __future__ import annotations
import asyncio
import hashlib
import hmac
import json
import logging
import re
import sqlite3
import time
from kern import Halt, pruefe, text, zahl
from besitz import Buchung, einmal, ruhig
from eingriffe import ortsziel
from post import schrift

FENSTER = 60
# Stockt der Server selbst, läuft diese Frist mit ab, obwohl die Anfrage längst da ist. Darum nicht knapp (O85).
FRIST = 15
# So lange wartet eine Buchung auf die Platte. Danach bleibt die Antwort aus: Die Website sagt dann „unklar“ und fragt mit derselben
# Einmal-Kennung nach. Muss unter ihrer eigenen Frist fürs Buchen bleiben (25 s).
SPEICHERFRIST = 20
KENNUNG = re.compile(r"[A-Za-z0-9_-]{16,64}")
KONTO = re.compile(r"[0-9a-f]{32}")


def siegel(schluessel, daten):
    return hmac.new(schluessel, daten, hashlib.sha256).hexdigest()


class Webzugang:
    def __init__(self, w, schluessel, uhr=time.time):
        assert len(schluessel)>=32
        self.w, self.schluessel, self.uhr = w, schluessel, uhr
        self.v, self.p, self.a, self.t, self.e = w.verwaltung, w.post, w.auktion, w.tickets, w.eingriffe
        self.gesehen = {}

    # Transport
    async def dienst(self, port):
        return await asyncio.start_server(self.verbindung, "127.0.0.1", port, limit=2**19)

    async def verbindung(self, r, s):
        try:
            zeile = await asyncio.wait_for(r.readline(), FRIST)
            vorher = self.w.buch.wichtig
            antwort = self.annehmen(zeile)
            self.w.schritt()
            # Auch eine Wiederholung schreibt die Uhr fort und wartet deshalb auf alles, was vor ihr gebucht wurde.
            if antwort and self.w.buch.wichtig!=vorher and not await self.gespeichert(self.w.buch.wichtig):
                antwort = None
            if self.w.buch.fehler:
                antwort = None  # Ob ein früherer Versuch noch gespeichert wurde, weiß erst der Neustart.
            if antwort:
                s.write(antwort)
                await asyncio.wait_for(s.drain(), FRIST)
        except (asyncio.TimeoutError, ConnectionError, ValueError):
            pass
        finally:
            s.close()

    async def gespeichert(self, folge):
        ende = time.monotonic()+SPEICHERFRIST
        while self.w.buch.fest<folge:
            if self.w.buch.fehler or time.monotonic()>ende:
                return False
            await asyncio.sleep(.01)
        return True

    def annehmen(self, zeile):
        marke, _, inhalt = zeile.strip().partition(b" ")
        if not hmac.compare_digest(marke, siegel(self.schluessel, inhalt).encode()):
            return None  # Ohne gültiges Siegel keine Auskunft.
        d = json.loads(inhalt)
        jetzt = self.uhr()
        self.gesehen = {k:t for k, t in self.gesehen.items() if t>jetzt-2*FENSTER} if len(self.gesehen)>2000 else self.gesehen
        if abs(jetzt-d["zeit"])>FENSTER or d["marke"] in self.gesehen:
            return None
        self.gesehen[d["marke"]] = jetzt
        aus = text(dict(self.tun(d), marke=d["marke"])).encode()
        return siegel(self.schluessel, aus).encode()+b" "+aus+b"\n"

    def tun(self, d):
        try:
            pruefe(not self.w.gesperrt, "Die Welt wird gerade geprüft. Bitte später erneut versuchen.")
            f = d.get("felder") or {}
            pruefe(type(f) is dict and type(d.get("aktion")) is str, "Unbekannte Anfrage.")
            if d["aktion"] in self.LESEN:
                return dict(ok=True, daten=self.LESEN[d["aktion"]](self, d, **f))
            pruefe(d["aktion"] in self.SCHREIBEN, "Unbekannte Anfrage.")
            return dict(ok=True, daten=self.schreibe(d, f))
        except Halt as e:
            return dict(ok=False, grund=str(e))
        except TypeError:
            return dict(ok=False, grund="Unvollständige oder unbekannte Angaben.")
        except Exception as e:
            logging.exception("Webzugang %s", type(e).__name__)
            return dict(ok=False, grund="Der Spielserver konnte das nicht verbuchen. Es wurde nichts verändert.", fehler=True)

    def schreibe(self, d, f):
        kennung, konto = d.get("kennung"), d.get("konto")
        pruefe(type(kennung) is str and KENNUNG.fullmatch(kennung), "Die Bestätigung fehlt. Bitte die Seite neu laden.")
        pruefe(type(konto) is str and KONTO.fullmatch(konto), "Konto fehlt.")
        try:
            with Buchung(self.w) as b:
                def tu():
                    self.w.buch.zu_langsam()  # Nur für Neues. Eine Wiederholung bekommt immer ihre gespeicherte Antwort.
                    return self.SCHREIBEN[d["aktion"]](self, b, d, **f)
                return einmal(b, kennung, konto, [d["aktion"], f, d.get("rolle")], tu)
        except Halt as e:
            if d["aktion"]=="admin":
                self.e.abgelehnt(konto, d.get("rolle"), "web", f.get("was"), f.get("zielkonto") or f.get("auktion") or f.get("held") or ortsziel(f.get("ort"), f.get("gilde")), f.get("grund"), str(e))
            raise

    # Lesen
    def lage(self, d):
        db = self.w.buch.db
        return dict(haenger=[dict(id=r[0], held=r[1], zeit=r[2], x=r[3], z=r[4], grund=r[5]) for r in self.w.buch.db.execute(
                        "SELECT id,held,zeit,x,z,grund FROM befreiung ORDER BY id DESC LIMIT 20")], online=len(self.w.held), weltzeit=self.w.zeit, wetter=self.w.wetter(), takt=self.w.takt,
                    orte=[dict(id=o.id, name=o.name) for o in self.v.land.orte.values()] if self.v.land else [],
                    auktionen=db.execute("SELECT count(*) FROM auktion WHERE stand='offen'").fetchone()[0])

    def innen(self, d):
        self.v.darf("belege", d.get("rolle"))
        db = self.w.buch.db
        n = lambda q:db.execute(q).fetchone()[0]
        return dict(self.lage(d), speichern=self.w.buch.messwerte(), besitz=dict(self.w.buch.besitzsummen()), dorf=self.w.ketten.eigenes() if hasattr(self.w, "ketten") else {}, figuren=n("SELECT count(*) FROM akteur"),
                    belege=n("SELECT count(*) FROM beleg"), angehalten=n("SELECT count(*) FROM auktion WHERE stand='angehalten'"),
                    sendungen=n("SELECT count(*) FROM sendung WHERE abgeholt=0 AND weg=0"), stuecke=n("SELECT count(*) FROM stueck WHERE ort!='entnommen'"),
                    tickets=self.t.offen(), ortsnamen=self.v.ortsmaengel(), kassen=dict(db.execute("SELECT name,gold FROM kasse").fetchall()),
                    korrekturen=[dict(zip(("beleg", "held", "gold", "ware", "menge", "stueck", "grund"), r)) for r in
                                 db.execute("SELECT beleg,held,gold,ware,menge,stueck,grund FROM korrektur ORDER BY beleg DESC LIMIT 10")])

    def uebersicht(self, d):
        return [self.v.kurz(i) for i in self.v.meine(d["konto"])]

    def figur(self, d, held):
        pruefe(zahl(held) in self.v.meine(d["konto"]), "Diese Figur gehört nicht zu deinem Konto.")
        return self.v.ganz(held)

    def postfach(self, d, held, ab=0):
        pruefe(zahl(held) in self.v.meine(d["konto"]), "Diese Figur gehört nicht zu deinem Konto.")
        return dict(sendungen=self.p.liste(held, zahl(ab, 0)), unterwegs=self.p.unterwegs(held))

    def suche(self, d, **f):
        return self.a.suche(self.v.meine(d["konto"]) if d.get("konto") else (), **{k:f[k] for k in f if k in ("text", "art", "fach", "guete", "hoechstens", "sort", "ab")})

    def auktion(self, d, auktion):
        a = self.w.buch.db.execute("SELECT * FROM auktion WHERE id=?", (zahl(auktion),)).fetchone()
        pruefe(a, "Dieses Angebot gibt es nicht.")
        ich = self.v.meine(d["konto"]) if d.get("konto") else ()
        r = self.a.bild(a, ich)
        r["verlauf"] = [dict(betrag=g, zeit=z, ich=h in ich) for h, g, z in self.w.buch.db.execute(
            "SELECT held,betrag,zeit FROM gebot WHERE auktion=? ORDER BY id DESC LIMIT 20", (auktion,))]
        r["umsaetze"] = self.a.umsaetze(a)
        return r

    def meineAuktionen(self, d):
        ich = self.v.meine(d["konto"])
        return self.a.eigene(ich) if ich else dict(angebote=[], gebote=[])

    def adminFiguren(self, d, q="", ab=0):
        self.v.darf("figuren", d.get("rolle"))
        return self.v.suchen(q, ab)

    def adminFigur(self, d, held):
        self.v.darf("figuren", d.get("rolle"))
        return dict(self.v.ganz(zahl(held)), belege=self.v.belege(held), sendungen=len(self.p.liste(held)))

    def adminKonto(self, d, zielkonto):
        self.v.darf("figuren", d.get("rolle"))
        return [self.v.kurz(r[0]) for r in self.w.buch.db.execute("SELECT held FROM zuordnung WHERE konto=? ORDER BY held", (zielkonto,)).fetchall()]

    def adminKontotickets(self, d, zielkonto):
        self.v.darf("tickets", d.get("rolle"))
        return self.t.liste(zielkonto, zahl_=10)

    def adminAuktionen(self, d, ab=0):
        self.v.darf("figuren", d.get("rolle"))
        return self.a.suche(ab=ab, stand=("angehalten", "offen"), sort="neu")

    def namefrei(self, d, name, art="figur", ort=0):
        self.v.darf("umbenennen", d.get("rolle"))
        return self.v.namensfrage(name, art, ort)

    def adminOrte(self, d):
        self.v.darf("ortUmbenennen", d.get("rolle"))
        return self.v.ortsliste()

    def adminGilden(self, d):
        self.v.darf("gildeUmbenennen", d.get("rolle"))
        return self.w.gilden.uebersicht()

    def tickets(self, d):
        return [self.t.ganz(self.t.irgendeines(x["id"])) for x in self.t.liste(d["konto"], zahl_=30)]

    def ticketbild(self, d, ticket, team=False):
        if team:
            self.v.darf("tickets", d.get("rolle"))
        return self.t.bilddaten(self.t.fuers_team(ticket, d["konto"]) if team else self.t.mein(ticket, d["konto"]))

    def adminTickets(self, d, alle=False, ab=0):
        self.v.darf("tickets", d.get("rolle"))
        return self.t.alle(alle, 50, ab, d["konto"])

    def adminTicket(self, d, ticket):
        self.v.darf("tickets", d.get("rolle"))
        t = self.t.fuers_team(ticket, d["konto"])
        return dict(self.t.ganz(t, True), konto=t["konto"])

    def adminProtokoll(self, d, q="", ab=0):
        self.v.darf("protokoll", d.get("rolle"))
        return self.e.eintraege(q, ab)

    def adminChat(self, d, held, grund, ab=0):
        """Schreibt nur ins Protokoll. Kein Auftrag mit Einmal-Kennung, sonst bliebe der Wortlaut dort für immer liegen."""
        return self.w.chat.einsicht(d["konto"], d.get("rolle"), held, grund, ab)

    def chatregeln(self, d):
        self.v.darf("chat", d.get("rolle"))
        return self.w.chat.regeln()

    def dienstlage(self, d):
        return dict(jetzt=self.e.passlage(d["konto"]), figuren=self.uebersicht(d))

    LESEN = dict(adminChat=adminChat, chatregeln=chatregeln, namefrei=namefrei, adminOrte=adminOrte, adminGilden=adminGilden, tickets=tickets, ticketbild=ticketbild, adminTickets=adminTickets, adminTicket=adminTicket, adminProtokoll=adminProtokoll, dienstlage=dienstlage,
                 lage=lage, innen=innen, uebersicht=uebersicht, figur=figur, postfach=postfach, suche=suche, auktion=auktion, meineAuktionen=meineAuktionen,
                 adminFiguren=adminFiguren, adminFigur=adminFigur, adminKonto=adminKonto, adminKontotickets=adminKontotickets, adminAuktionen=adminAuktionen)

    # Schreiben
    def verbinden(self, b, d, code):
        r = self.v.verbinden(b, d["konto"], code)
        b.beleg(r["held"], "webverbindung", dict(held=r["held"]))
        return r

    def haupt(self, b, d, held):
        r = self.v.hauptwechsel(b, d["konto"], held)
        b.beleg(held, "hauptfigur", r)
        return r

    def raeumen(self, b, d, held, **f):
        r = self.v.raeumen(b, self.v.eigen(d["konto"], held), **f)
        return dict(r, beleg=b.beleg(held, "raeumen", r))

    def befreien(self, b, d, held, grund):
        grund = schrift(grund, 200)
        pruefe(len(grund)>=5, "Schreib kurz dazu, wo die Figur hängt.")
        r = self.v.befreien(b, self.v.eigen(d["konto"], held), grund)
        return dict(r, beleg=b.beleg(held, "befreien", r))

    def sperren(self, b, d, held, **f):
        r = self.v.sperren(b, self.v.eigen(d["konto"], held), **f)
        b.beleg(held, "merken", r)
        return r

    def senden(self, b, d, held, an, betreff, text, ware=None, menge=0, stueck=None, gold=0, quelle="tasche"):
        von = self.v.eigen(d["konto"], held)
        pruefe(quelle in ("tasche", "lager"), "Unbekannter Lagerort.")
        zahl(menge, 0, 72)
        i, r = self.p.senden(b, von, self.p.empfaenger(an), betreff, text, waren=[(ware, menge)] if menge else (),
                             stuecke=[zahl(stueck)] if stueck is not None else (), gold=gold, quelle=quelle)
        return dict(r, beleg=b.beleg(von, "postSenden", r))

    def holen(self, b, d, held, sendung, ziel="lager"):
        pruefe(ziel in ("tasche", "lager"), "Unbekannter Lagerort.")
        r = self.p.holen(b, self.v.eigen(d["konto"], held), sendung, ziel)
        return dict(r, beleg=b.beleg(held, "postHolen", r))

    def gelesen(self, b, d, held, sendung):
        self.p._meine(b, self.v.eigen(d["konto"], held), sendung)
        b.db.execute("UPDATE sendung SET gelesen=1 WHERE id=?", (sendung,))
        return {}

    def ablehnen(self, b, d, held, sendung):
        r = self.p.ablehnen(b, self.v.eigen(d["konto"], held), sendung)
        return dict(r, beleg=b.beleg(held, "postZurueck", r))

    def wegwerfen(self, b, d, held, sendung):
        self.p.loeschen(b, self.v.eigen(d["konto"], held), sendung)
        return {}

    def einstellen(self, b, d, held, **f):
        r = self.a.einstellen(b, self.v.eigen(d["konto"], held), **f)
        return dict(r, beleg=b.beleg(held, "auktionNeu", r))

    def bieten(self, b, d, auktion, betrag):
        h = self.v.haupt(d["konto"])
        r = self.a.bieten(b, h, auktion, betrag)
        return dict(r, name=b.held(h).name, gold=b.held(h).gold, beleg=b.beleg(h, "auktionGebot", r))

    def kaufen(self, b, d, auktion, preis):
        h = self.v.haupt(d["konto"])
        r = self.a.kaufen(b, h, auktion, zahl(preis))
        return dict(r, name=b.held(h).name, gold=b.held(h).gold, beleg=b.beleg(h, "auktionKauf", r))

    def zurueckziehen(self, b, d, auktion):
        a = self.w.buch.db.execute("SELECT von FROM auktion WHERE id=?", (zahl(auktion),)).fetchone()
        pruefe(a, "Dieses Angebot gibt es nicht.")
        r = self.a.zurueckziehen(b, self.v.eigen(d["konto"], a[0]), auktion)
        return dict(r, beleg=b.beleg(a[0], "auktionZurueck", r))

    def aufloesen(self, b, d):
        return self.v.aufloesen(b, d["konto"])

    def dienstAn(self, b, d, held):
        return self.e.antreten(b, d["konto"], d.get("rolle"), held)

    def dienstAus(self, b, d):
        return self.e.abtreten(b, d["konto"])

    def ticketNeu(self, b, d, art, bezug, text, held=None, bild=None):
        i = self.t.anlegen(b, d["konto"], None if held is None else self.v.meins(d["konto"], held), art, bezug, text, "Website")
        if bild:
            self.t.anhaengen(b, self.t.irgendeines(i), bild)
        return dict(ticket=i)

    def ticketAntwort(self, b, d, ticket, text):
        self.t.nachricht(b, self.t.mein(ticket, d["konto"]), text)
        return {}

    def ticketGelesen(self, b, d):
        for x in self.t.liste(d["konto"], zahl_=30):
            if x["neu"]:
                self.t.gelesen(b, self.t.irgendeines(x["id"]))
        return {}

    def leitAntwort(self, b, d, ticket, text, intern, stand):
        return self.e.ticketantwort(b, d["konto"], d.get("rolle"), "web", ticket, text, intern, stand)

    def chatRegel(self, b, d, name, wert, grund):
        return self.w.chat.regel_setzen(b, d["konto"], d.get("rolle"), name, wert, grund)

    def admin(self, b, d, was, grund, **f):
        pruefe("ich" not in f and "platz" not in f and "wer" not in f, "Unbekannte Angaben.")
        return self.e.tun(b, d["konto"], d.get("rolle"), "web", was, grund, **f)

    SCHREIBEN = dict(chatRegel=chatRegel, verbinden=verbinden, haupt=haupt, raeumen=raeumen, befreien=befreien, sperren=sperren, senden=senden, holen=holen, gelesen=gelesen, ablehnen=ablehnen,
                     wegwerfen=wegwerfen, einstellen=einstellen, bieten=bieten, kaufen=kaufen, zurueckziehen=zurueckziehen, aufloesen=aufloesen, admin=admin,
                     dienstAn=dienstAn, dienstAus=dienstAus, ticketNeu=ticketNeu, ticketAntwort=ticketAntwort, ticketGelesen=ticketGelesen, leitAntwort=leitAntwort)
