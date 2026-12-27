"""Zuordnung Konto zu Figur, Lager, Sperren und Eingriffe der Verwaltung.

Rechte werden hier ein zweites Mal geprüft; die Website allein genügt nicht. Jeder Eingriff hat einen Beleg.
"""
from __future__ import annotations
import json
import math
import secrets
import time
from kern import START, TRACHT, WAREN, Halt, Held, TRAGLAST, ladung, prozent, pruefe, text, zahl
import besitz
import schmiede
import stufen
from nachschmieden import STUECK_HOECHST
import klassen
from besitz import WARENNAME, Buchung, ruhig
from post import schrift
from namen import Namen, mangel

ROLLEN = ("spieler", "support", "moderation", "administration")
RECHTE = {"figuren":1, "figurSperren":2, "figurEntsperren":2, "umbenennen":2, "ortUmbenennen":2, "gildeUmbenennen":2, "heimholen":1, "versetzen":2,
          "auktionAnhalten":2, "auktionFortsetzen":2, "auktionBeenden":2, "kontoSperren":2, "kontoEntsperren":2,
          "entfernen":3, "wiederherstellen":3, "korrektur":3, "belege":1, "tickets":1, "protokoll":3,
          "hinreisen":1, "herholen":1, "beobachten":2, "beobachtenEnde":1, "stumm":2, "stummEnde":2, "durchsage":2, "chat":2, "chatRegel":3}
BEFREIPAUSE = 600      # Startwert
FIGUREN_MAX = 6
HERKUNFT = ("", "Aschenvolk", "Gezeitenvolk", "Glockenhirten")
VOLK = ("Mensch", "Zwerg", "Elf")
KLASSE = {k:q.name for k, q in klassen.KLASSEN.items()}
STARTTEILE = {k:q.startteile for k, q in klassen.KLASSEN.items()}

SCHEMA = """
CREATE TABLE IF NOT EXISTS figursperre (held INTEGER PRIMARY KEY REFERENCES akteur(id), bis INTEGER, grund TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS befreiung (id INTEGER PRIMARY KEY, held INTEGER NOT NULL REFERENCES akteur(id), zeit INTEGER NOT NULL,
    x REAL NOT NULL, z REAL NOT NULL, grund TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS kontosperre (konto TEXT PRIMARY KEY, bis INTEGER, grund TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS stumm (held INTEGER PRIMARY KEY REFERENCES akteur(id), bis INTEGER, grund TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS korrektur (
    beleg INTEGER PRIMARY KEY REFERENCES beleg(id), held INTEGER NOT NULL REFERENCES akteur(id), gold INTEGER NOT NULL,
    ware TEXT, menge INTEGER NOT NULL, stueck INTEGER, grund TEXT NOT NULL, wer TEXT NOT NULL);
"""
besitz.TABELLEN += ["befreiung", "figursperre", "kontosperre", "stumm", "korrektur", "name", "ortsruhe"]


class Verwaltung:
    def __init__(self, w, post, auktion, land=None):
        self.w, self.post, self.auktion, self.land = w, post, auktion, land
        self.db = w.buch.db
        besitz.anlegen(self.db, SCHEMA)
        self.namen = Namen(self.db, post.jetzt)
        w.namensfrage = self.namensfrage
        w.buch.namenspruefung = self.namen.pruefen
        w.verwaltung = self
        self.naechste = 0
        w.hinaus = set()  # Der Dienst trennt diese Figuren im nächsten Takt.
        w.module.append(self)
        w.aktionen["webcode"] = self.webcode
        w.aktionen["namefrei"] = self.namefrei

    def figuren(self): return {}
    def sichern(self): pass
    def abgang(self, h): pass
    def stand(self, h): pass

    def tick(self, dt):
        if self.w.heute>=self.naechste:
            self.naechste = self.w.heute+3600
            self.namen.aufraeumen()

    def beitritt(self, h):
        t = self.post.jetzt()
        r = self.db.execute("SELECT bis,grund FROM figursperre WHERE held=? AND (bis IS NULL OR bis>?)", (h.id, t)).fetchone()
        r = r or self.db.execute("""SELECT bis,grund FROM kontosperre WHERE konto=(SELECT konto FROM zuordnung WHERE held=?)
                                    AND (bis IS NULL OR bis>?)""", (h.id, t)).fetchone()
        pruefe(not r, "Der Zugang ist gesperrt. Grund: "+(r[1] if r else ""))
        if not self.namen.hat(h.id):  # Neue Figur: Der Name gehört erst mit dieser Zeile ihr.
            self.namen.belegen(h.name, h.id)

    def stumm(self, held):
        r = self.db.execute("SELECT bis,grund FROM stumm WHERE held=? AND (bis IS NULL OR bis>?)", (held, self.post.jetzt())).fetchone()
        return dict(bis=r[0], grund=r[1]) if r else None

    def namensfrage(self, name, art="figur", ort=0):
        """Beim Tippen. Verbindlich ist erst das Anlegen, das dieselbe Prüfung benutzt."""
        if art!="ort" or not self.land:
            return self.namen.frage(name, art)
        try:
            self.land.name_pruefen(name, ort)
        except Halt as e:
            return dict(frei=False, grund=str(e))
        return dict(frei=True, grund="")

    def namefrei(self, h, d):
        """Im Spiel, für Gilde und Ort. Bucht nichts."""
        name = d.get("name")
        pruefe(type(name) is str and len(name)<=60, "Name fehlt.")
        self.w.sag(h, "namefrei", name=name, **self.namensfrage(name, d.get("art", "figur")))
        return "Name geprüft."

    # Verbindung zwischen Spiel und Konto
    def webcode(self, h, d):
        """Im Spiel angefordert: Wer den Code kennt, hat die Figur vor sich. Zehn Minuten gültig, einmal."""
        with Buchung(self.w) as b:
            pruefe(not b.db.execute("SELECT 1 FROM zuordnung WHERE held=?", (h.id,)).fetchone(), "Diese Figur gehört schon zu einem Konto.")
            code = "".join(secrets.choice("ABCDEFGHJKLMNPQRSTUVWXYZ23456789") for _ in range(10))
            b.db.execute("INSERT OR REPLACE INTO kopplung VALUES(?,?,?)", (code, h.id, self.post.jetzt()+600))
            nr = b.beleg(h.id, "webcode", {}, nr=d["nr"])
            antwort = "Dein Code für die Website: "+code[:5]+"-"+code[5:]
            self.w.buch.quittieren(nr, [(h.id, d, antwort)], {})
        return antwort

    def verbinden(self, b, konto, code):
        pruefe(type(code) is str and len(code)<=20, "Der Code ist ungültig oder abgelaufen.")
        code = code.upper().replace("-", "").replace(" ", "")
        r = b.db.execute("SELECT held FROM kopplung WHERE code=? AND bis>?", (code, self.post.jetzt())).fetchone()
        pruefe(r, "Der Code ist ungültig oder abgelaufen. Fordere im Spiel einen neuen an.")
        n = b.db.execute("SELECT count(*) FROM zuordnung WHERE konto=?", (konto,)).fetchone()[0]
        pruefe(n<FIGUREN_MAX, f"Ein Konto hat höchstens {FIGUREN_MAX} Figuren.")
        b.db.execute("INSERT INTO zuordnung VALUES(?,?,?,?)", (r[0], konto, int(n==0), self.post.jetzt()))
        b.db.execute("DELETE FROM kopplung WHERE held=?", (r[0],))
        return dict(held=r[0], name=b.held(r[0]).name)

    def meine(self, konto):
        return [r[0] for r in self.db.execute("SELECT held FROM zuordnung WHERE konto=? AND held NOT IN (SELECT held FROM entfernt) ORDER BY haupt DESC,held", (konto,))]

    def ortsliste(self):
        """Alle gegründeten Orte, solche mit heute unzulässigem Namen zuerst."""
        r = []
        for o in self.land.orte.values() if self.land else ():
            z = self.db.execute("SELECT konto FROM zuordnung WHERE held=?", (o.leitung,)).fetchone()
            a = o.anzeige()
            s = self.land.ortsstand(o)
            r.append(dict({k:s[k] for k in ("lager", "abSpieler", "einwohner", "mitglieder", "gestoppt", "neueLeitung", "neueLeitungTage")},
                          arbeit=a["arbeit"], id=o.id, name=o.name, grad=a["grad"], bewohner=a["bewohner"], leitung=o.leitung, leitname=self.w.buch._konto(o.leitung).name,
                          konto=z and z[0], mangel=mangel(o.name) or ""))
        return sorted(r, key=lambda o:(not o["mangel"], o["name"].casefold()))

    def ort_umbenennen(self, b, nummer, name, grund, wer):
        """Der Ort behält Nummer, Besitz und Mitglieder. Die Leitung erfährt den Grund per Brief."""
        pruefe(self.land, "Diesen Ort gibt es nicht.")
        alt, neu = self.land.umbenennen(b, nummer, name)
        leitung = self.land.orte[nummer].leitung
        d = dict(was="ortUmbenennen", ort=nummer, alt=alt, neu=neu, grund=grund)
        beleg = b.beleg(leitung, "verwaltung", dict(d, wer=wer))
        if not b.db.execute("SELECT 1 FROM entfernt WHERE held=?", (leitung,)).fetchone():
            self.post.einwerfen(b, "brief", leitung, "Dein Ort hat einen neuen Namen", f"„{alt}“ heißt jetzt „{neu}“. Grund: {grund}",
                                vonname="Spielleitung", frist=30*86400)
        return dict(d, beleg=beleg, name=neu)

    def ortsmaengel(self):
        """Orte von früher, deren Name heute nicht mehr ginge. Nur zur Ansicht, umbenannt wird nichts."""
        return [dict(id=o.id, name=o.name, leitung=o.leitung, grund=g) for o in (self.land.orte.values() if self.land else ()) if (g := mangel(o.name))]

    def meins(self, konto, held):
        pruefe(zahl(held) in self.meine(konto), "Diese Figur gehört nicht zu deinem Konto.")
        return held

    def eigen(self, konto, held):
        self.meins(konto, held)
        r = self.db.execute("SELECT grund FROM figursperre WHERE held=? AND (bis IS NULL OR bis>?)", (held, self.post.jetzt())).fetchone()
        pruefe(not r, "Diese Figur ist gesperrt. Grund: "+(r[0] if r else ""))
        return held

    def haupt(self, konto):
        r = self.db.execute("SELECT held FROM zuordnung WHERE konto=? AND haupt=1 AND held NOT IN (SELECT held FROM entfernt)", (konto,)).fetchone()
        pruefe(r, "Bestimme zuerst eine Hauptfigur. Sie bezahlt und bekommt die Ware.")
        return self.eigen(konto, r[0])

    def hauptwechsel(self, b, konto, held):
        self.eigen(konto, held)
        b.db.execute("UPDATE zuordnung SET haupt=0 WHERE konto=?", (konto,))
        b.db.execute("UPDATE zuordnung SET haupt=1 WHERE konto=? AND held=?", (konto, held))
        return dict(held=held)

    # Ansichten
    def wo(self, h):
        for o in (self.land.orte.values() if self.land else ()):
            if math.hypot(h.x-o.x, h.z-o.z)<40:
                return o.name
        if math.dist((h.x, h.z), START)<40:
            return "Am Altar im Glockenbruch"
        return "Im Glockenbruch" if max(abs(h.x), abs(h.z))<208 else "Im weiten Land"

    def kurz(self, i):
        h = self.w.held.get(i) or self.w.buch._konto(i)
        z = self.db.execute("SELECT haupt,konto FROM zuordnung WHERE held=?", (i,)).fetchone()
        s = self.db.execute("SELECT bis,grund FROM figursperre WHERE held=? AND (bis IS NULL OR bis>?)", (i, self.post.jetzt())).fetchone()
        g = getattr(h, "gestalt", None) or {}
        zustand = "abgemeldet"
        if i in self.w.held:
            try:
                ruhig(self.w, i); zustand = "im Spiel"
            except ValueError:
                zustand = "beschäftigt"
        return dict(id=i, name=h.name, klasse=KLASSE[h.rolle], rolle=h.rolle, form=h.form, figurenId=h.figur()["figurenId"],
                    volk=VOLK[g.get("volk", 0)] if g else "", herkunft=HERKUNFT[h.herkunft], stufe=h.stufe, xp=stufen.rest(h.xp), bedarf=stufen.bedarf(h.stufe),
                    gold=h.gold, wo=self.wo(h), zustand=zustand, haupt=bool(z and z[0]), konto=z[1] if z else None,
                    sperre=dict(bis=s[0], grund=s[1]) if s else None, stumm=self.stumm(i), ungelesen=self.post.ungelesen(i),
                    entfernt=bool(self.db.execute("SELECT 1 FROM entfernt WHERE held=?", (i,)).fetchone()))

    def ganz(self, i):
        h = self.w.held.get(i) or self.w.buch._konto(i)
        zu = {r[0] for r in self.db.execute("SELECT ware FROM warensperre WHERE held=?", (i,))}
        lager = dict(self.db.execute("SELECT ware,menge FROM lager WHERE held=?", (i,)).fetchall())
        waren = [dict(ware=w, name=WARENNAME[w], menge=n, gewicht=WAREN[w], ort=ort, gesperrt=w in zu)
                 for ort, d in (("tasche", h.beutel), ("lager", lager)) for w, n in sorted(d.items()) if n]
        satz, waffe = STARTTEILE[h.rolle]
        an = [dict(name=f"{satz}, {t}", fach=t, an=bool(h.getragen&(1<<j)), zustand=prozent(h.zustand[j])) for j, t in enumerate(("Gewand", "Armteile", "Stiefel"))]
        an.append(dict(name=waffe, fach="Waffe", an=bool(h.getragen&8), zustand=prozent(h.zustand[3])))
        return dict(self.kurz(i), schmiede=schmiede.gut(self.db, i), waren=waren, start=an, last=ladung(h.beutel), traglast=TRAGLAST,
                    lagerlast=besitz.lagerlast(self.db, i), lagermax=besitz.LAGERLAST, plaetze=besitz.TASCHENPLAETZE, lagerplaetze=besitz.LAGERPLAETZE,
                    stuecke=[besitz.stueckbild(s) for s in self.db.execute("SELECT * FROM stueck WHERE besitzer=? AND ort IN ('tasche','angelegt','lager') ORDER BY id", (i,))])

    # Tasche und Lager
    def raeumen(self, b, held, nach, *, ware=None, menge=0, stueck=None):
        pruefe(nach in ("tasche", "lager"), "Unbekannter Lagerort.")
        ruhig(self.w, held)
        self.post.vor_ort(held)
        von = "lager" if nach=="tasche" else "tasche"
        if stueck is not None:
            s = b.stueck(stueck, held, (von,))
            b.legen(stueck, held, nach, gesperrt=s["gesperrt"])
        else:
            zahl(menge, 1, 10000)
            b.ware(held, von, ware, -menge)
            b.ware(held, nach, ware, menge)
        return dict(held=held, nach=nach, ware=ware, menge=menge, stueck=stueck)

    def sperren(self, b, held, an, *, ware=None, stueck=None):
        pruefe(type(an) is bool, "Sperren oder entsperren wählen.")
        if stueck is not None:
            b.stueck(stueck, held)
            b.db.execute("UPDATE stueck SET gesperrt=? WHERE id=?", (int(an), stueck))
        else:
            pruefe(type(ware) is str and ware in WAREN, "Unbekannte Ware.")
            b.db.execute("INSERT OR IGNORE INTO warensperre VALUES(?,?)" if an else "DELETE FROM warensperre WHERE held=? AND ware=?", (held, ware))
        return dict(held=held, ware=ware, stueck=stueck, an=an)

    # Eingriffe
    def darf(self, was, rolle):
        pruefe(rolle in ROLLEN and ROLLEN.index(rolle)>=RECHTE[was], "Dafür fehlt dir das Recht.")

    def suchen(self, q="", ab=0):
        q = q.strip().casefold() if type(q) is str else ""
        muster = "%"+q.replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_")+"%"
        wo = "FROM akteur WHERE name LIKE ? ESCAPE '\\'"
        werte = [muster]
        if q.isdigit():
            wo += " OR id=?"; werte.append(int(q[:15]))
        return dict(gesamt=self.db.execute("SELECT count(*) "+wo, werte).fetchone()[0],
                    figuren=[self.kurz(r[0]) for r in self.db.execute(f"SELECT id {wo} ORDER BY name LIMIT 30 OFFSET ?", (*werte, zahl(ab, 0))).fetchall()])

    def belege(self, held, ab=0):
        return [dict(id=i, zeit=z, typ=t, inhalt=json.loads(x)) for i, z, t, x in self.db.execute(
            "SELECT id,zeit,typ,inhalt FROM beleg WHERE held=? ORDER BY id DESC LIMIT 40 OFFSET ?", (zahl(held), zahl(ab, 0)))]

    def abgemeldet(self, held):
        pruefe(held not in self.w.held, "Die Figur ist gerade im Spiel. Erst sperren oder abmelden lassen.")

    def beweglich(self, b, held):
        """Versetzen nur in Ruhe und ohne Tier oder Wagen: keine Abkürzung mit Handelsladung, kein Entkommen aus einem Kampf."""
        ruhig(self.w, held)
        pruefe(not b.db.execute("SELECT 1 FROM begleitung WHERE held=? AND art!='auftrag'", (held,)).fetchone(),
               "Die Figur führt ein Tier oder einen Wagen. Beides muss erst abgestellt werden.")

    def stelle(self, b, held, x, z):
        """Neuer Ort für eine Figur, ob sie gerade im Spiel ist oder nicht."""
        h = b.held(held)
        h.x, h.z = x, z
        h.zugang, h.rueckweg, h.unterkunft = [], [], []
        def live():
            q = self.w.held.get(held)
            if q is not None:
                q.x, q.z, q.vx, q.vz, q.bis = x, z, 0., 0., 0
                q.zugang, q.rueckweg, q.unterkunft = [(x, z)], [], []
                self.w.bewegte.discard(held)
                self.w.aenderung.add(held)
        b.erledigt.append(live)

    def befreien(self, b, held, grund):
        """„Ich stecke fest“ für abgemeldete Figuren: zum Altar, ohne Verlust. Ort und Grund bleiben für die Fehlersuche stehen."""
        self.abgemeldet(held)
        self.beweglich(b, held)
        h, t = b.held(held), self.post.jetzt()
        r = b.db.execute("SELECT max(zeit) FROM befreiung WHERE held=?", (held,)).fetchone()[0]
        pruefe(r is None or t-r>=BEFREIPAUSE, f"Das geht in {max(1, -(-(BEFREIPAUSE-t+(r or 0))//60))} Minuten wieder.")
        pruefe(abs(h.x-START[0])+abs(h.z-START[1])>2, "Die Figur steht schon am Altar.")
        von = [round(h.x, 2), round(h.z, 2)]
        b.db.execute("INSERT INTO befreiung(held,zeit,x,z,grund) VALUES(?,?,?,?,?)", (held, t, *von, grund))
        self.stelle(b, held, *START)
        return dict(held=held, von=von, nach=list(START), grund=grund)

    def eingriff(self, b, was, held, grund, *, name=None, bis=None, ziel=None, gold=0, ware=None, menge=0, stueck=None, vorlage=None, guete=0, stufe=1, platz=None, wer=""):
        h = b.held(held)
        d = dict(was=was, grund=grund)
        if was=="figurSperren":
            pruefe(bis is None or zahl(bis)>self.post.jetzt(), "Das Ende der Sperre liegt in der Vergangenheit.")
            b.db.execute("INSERT OR REPLACE INTO figursperre VALUES(?,?,?)", (held, bis, grund))
            b.erledigt.append(lambda:self.w.hinaus.add(held))
            d["bis"] = bis
        elif was=="figurEntsperren":
            pruefe(b.db.execute("DELETE FROM figursperre WHERE held=?", (held,)).rowcount, "Diese Figur ist nicht gesperrt.")
        elif was=="umbenennen":
            self.abgemeldet(held)
            alt = h.name
            self.namen.pruefen(name, kennung=held)
            self.namen.ruhen(held)
            h.name = neu = self.namen.belegen(name, held)
            pruefe(not b.db.execute("SELECT 1 FROM akteur WHERE name=? AND id!=?", (neu.casefold(), held)).fetchone(), "Dieser oder ein sehr ähnlicher Name ist schon vergeben.")
            b.db.execute("UPDATE akteur SET name=? WHERE id=?", (neu.casefold(), held))
            d |= dict(alt=alt, neu=neu)
        elif was=="stumm":
            pruefe(bis is None or zahl(bis)>self.post.jetzt(), "Das Ende liegt in der Vergangenheit.")
            b.db.execute("INSERT OR REPLACE INTO stumm VALUES(?,?,?)", (held, bis, grund))
            d["bis"] = bis
        elif was=="stummEnde":
            pruefe(b.db.execute("DELETE FROM stumm WHERE held=?", (held,)).rowcount, "Diese Figur ist nicht stumm.")
        elif was in ("heimholen", "versetzen", "herholen"):
            self.beweglich(b, held)
            d["von"] = [round(h.x, 2), round(h.z, 2)]
            if was=="versetzen":
                o = self.land.orte.get(zahl(ziel)) if self.land else None
                pruefe(o, "Diesen Ort gibt es nicht.")
                platz = o.x, o.z
            self.stelle(b, held, *(platz or START))
            d["nach"] = [round(h.x, 2), round(h.z, 2)]
        elif was=="korrektur":
            zahl(gold, -1000000, 1000000); zahl(menge, -10000, 10000)
            pruefe(bool(gold)+bool(menge)+bool(stueck or vorlage)==1, "Genau eine Sache je Korrektur: Münzen, eine Ware oder ein Stück.")
            if menge:
                pruefe(type(ware) is str and ware in WAREN, "Unbekannte Ware.")
            if vorlage:
                pruefe(vorlage in besitz.VORLAGEN, "Unbekannte Vorlage.")
                stueck = b.db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES(?,?,?,?,'post')",
                                      (vorlage, zahl(guete, 0, 5), zahl(stufe, 1, STUECK_HOECHST), held)).lastrowid
            elif stueck:
                b.stueck(stueck, held)
                b.legen(stueck, held, "entnommen")  # Bleibt als Zeile mit Herkunft erhalten.
            if gold<0:
                b.gold(held, gold)
            if menge<0:
                aus = min(-menge, h.beutel.get(ware, 0))
                if aus:
                    b.ware(held, "tasche", ware, -aus)
                if -menge-aus:
                    b.ware(held, "lager", ware, menge+aus)
            if gold>0 or menge>0 or vorlage:
                pruefe(menge<=0 or menge*WAREN[ware]<=TRAGLAST, "Höchstens eine Taschenladung je Korrektur.")
                self.post.einwerfen(b, "korrektur", held, "Korrektur der Spielleitung", grund, vonname="Spielleitung",
                                    gold=max(0, gold), waren=[(ware, menge)] if menge>0 else [], stuecke=[stueck] if vorlage else [])
            d |= dict(gold=gold, ware=ware if menge else None, menge=menge, stueck=stueck)
        else:
            pruefe(False, "Unbekannter Eingriff.")
        beleg = b.beleg(held, "verwaltung", dict(d, wer=wer))
        if was=="korrektur":
            b.db.execute("INSERT INTO korrektur VALUES(?,?,?,?,?,?,?,?)", (beleg, held, gold, ware if menge else None, menge, stueck, grund, wer))
        return dict(d, beleg=beleg, held=held, name=h.name)

    def entfernung(self, b, was, held, grund, wer):
        """Umkehrbar. Besitz, Belege und für 30 Tage auch der Name bleiben erhalten."""
        weg = b.db.execute("SELECT beleg FROM entfernt WHERE held=?", (held,)).fetchone()
        pruefe(bool(weg)==(was=="wiederherstellen"), "Der Zustand der Figur hat sich geändert. Bitte neu laden.")
        self.abgemeldet(held)
        n = b.beleg(held, was, dict(figur=held, grund=grund, wer=wer, gegenbeleg=weg[0] if weg else None))
        if weg:
            self.namen.belegen(b.held(held).name, held)
            b.db.execute("UPDATE akteur SET name=? WHERE id=?", (b.held(held).name.casefold(), held))
            b.db.execute("DELETE FROM entfernt WHERE held=?", (held,))
        else:
            self.namen.ruhen(held)
            b.db.execute("INSERT INTO entfernt VALUES(?,?)", (held, n))
            if hasattr(self.w, "gilden"):
                self.w.gilden.austreten(b, held)  # Sonst bliebe eine Gilde ohne erreichbare Leitung.
        return dict(held=held, beleg=n, name=b.held(held).name)

    def kontosperre(self, b, konto, bis, grund):
        pruefe(bis is None or zahl(bis)>self.post.jetzt(), "Das Ende der Sperre liegt in der Vergangenheit.")
        b.db.execute("INSERT OR REPLACE INTO kontosperre VALUES(?,?,?)", (konto, bis, grund))
        ids = self.meine(konto)
        b.erledigt.append(lambda:self.w.hinaus.update(ids))
        return dict(konto=konto, bis=bis)

    def aufloesen(self, b, konto):
        """Konto gelöscht: Figuren sind umkehrbar entfernt, die Verbindung zur Person ist weg."""
        ids = self.meine(konto)
        pruefe(not any(i in self.w.held for i in ids), "Eine Figur ist noch im Spiel. Bitte zuerst abmelden.")
        for i in ids:
            n = b.beleg(i, "entfernen", {"figur":i})
            b.db.execute("INSERT INTO entfernt VALUES(?,?)", (i, n))
            self.namen.ruhen(i)
        self.w.tickets.vergessen(b, konto)
        if hasattr(self.w, "chat"):
            alle = [r[0] for r in b.db.execute("SELECT held FROM zuordnung WHERE konto=?", (konto,))]
            self.w.chat.vergessen(b, alle)
            for m in ("freunde", "gilden"):
                if hasattr(self.w, m):
                    getattr(self.w, m).vergessen(b, alle)
        b.db.execute("DELETE FROM zuordnung WHERE konto=?", (konto,))
        b.db.execute("DELETE FROM kontosperre WHERE konto=?", (konto,))
        return dict(figuren=len(ids))
