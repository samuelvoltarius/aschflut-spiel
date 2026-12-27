"""Nachschmieden (O97): Buchungen. Werte und reine Regeln stehen in nachschmieden.py.

Schmiedestaub, Flutstahl und Glockenkern sind Zähler je Figur. Sie wiegen nichts, stehen in keinem Tausch, keiner Post und keiner
Auktion. Jede Änderung läuft in einer Buchung mit Beleg und Befehlsnummer: Ein doppelter Klick zahlt und hebt nur einmal.
"""
from __future__ import annotations
import besitz
import nachschmieden as regel
from besitz import Buchung, FAECHER, VORLAGEN, bezeichnung, ruhig, stueckbild
from kern import pruefe, zahl
from stufen import HOECHST

NAMEN = dict(staub="Schmiedestaub", stahl="Flutstahl", kern="Glockenkern")
SCHEMA = """
CREATE TABLE IF NOT EXISTS schmiedegut (
    held INTEGER PRIMARY KEY REFERENCES akteur(id), staub INTEGER NOT NULL DEFAULT 0 CHECK(staub>=0),
    stahl INTEGER NOT NULL DEFAULT 0 CHECK(stahl>=0), kern INTEGER NOT NULL DEFAULT 0 CHECK(kern>=0));
CREATE TABLE IF NOT EXISTS schmiedehoechste (
    held INTEGER NOT NULL REFERENCES akteur(id), fach INTEGER NOT NULL, stufe INTEGER NOT NULL, PRIMARY KEY(held,fach));
CREATE TABLE IF NOT EXISTS leittiertag (
    held INTEGER NOT NULL REFERENCES akteur(id), gegner INTEGER NOT NULL, tag INTEGER NOT NULL, PRIMARY KEY(held,gegner));
"""
besitz.TABELLEN += ["schmiedegut", "schmiedehoechste", "leittiertag"]


def gut(db, held):
    r = db.execute("SELECT staub,stahl,kern FROM schmiedegut WHERE held=?", (held,)).fetchone()
    return dict(zip(NAMEN, r or (0, 0, 0)))


class Schmiede:
    def __init__(self, w):
        self.w, self.db = w, w.buch.db
        besitz.anlegen(self.db, SCHEMA)
        w.schmiede = self
        w.aktionen.update(schmiede=self.lesen, schmiedeHeben=self.heben, schmiedeZerlegen=self.zerlegen,
                          schmiedeStaub=self.staub, schmiedeKern=self.kern)

    # ---- Zähler und erreichte Stufen, immer in einer laufenden Buchung
    def aendern(self, b, held, **n):
        """Gibt oder nimmt. Zu wenig bricht die ganze Buchung ab."""
        alt = gut(b.db, held)
        for k, m in n.items():
            pruefe(alt[k]+m>=0, f"Es fehlen {-m-alt[k]} {NAMEN[k]}.")
            alt[k] += m
        b.db.execute("INSERT INTO schmiedegut VALUES(?,?,?,?) ON CONFLICT(held) DO UPDATE SET staub=excluded.staub,stahl=excluded.stahl,kern=excluded.kern",
                     (held, *alt.values()))

    def hoechste(self, held):
        r = dict(self.db.execute("SELECT fach,stufe FROM schmiedehoechste WHERE held=?", (held,)).fetchall())
        return [r.get(j, 0) for j in range(len(FAECHER))]

    def erreicht(self, b, held, vorlage, stufe):
        """Selbst erbeutet oder geschmiedet. Fällt nie."""
        b.db.execute("INSERT INTO schmiedehoechste VALUES(?,?,?) ON CONFLICT(held,fach) DO UPDATE SET stufe=max(stufe,excluded.stufe)",
                     (held, VORLAGEN[vorlage][1], stufe))

    def rueckstand(self, figur, hoechste):
        # Die Regel rechnet mit sechs Plätzen. Waffen sind am Server keine Einzelstücke; ihr Platz zählt wie der Schnitt der übrigen.
        return regel.im_rueckstand(figur, [*hoechste, sum(min(HOECHST, x) for x in hoechste)/len(hoechste)])

    # ---- Quellen
    def verlies(self, b, held, grad, stufe):
        """Text zum Lohn. Der Aufrufer zählt die Siege des Tages."""
        if stufe<HOECHST:
            return ""
        staub, stahl = regel.VERLIES_STAUB[grad], regel.VERLIES_STAHL[grad]
        self.aendern(b, held, staub=staub, stahl=stahl)
        b.erledigt.append(lambda:self.zeigen(held))
        return f" Dazu {staub} Schmiedestaub und {stahl} Flutstahl."

    def leittier(self, b, held, gegner, tag, stufe):
        """Je Leittier einmal am Kalendertag. Sie stehen nach drei Minuten wieder auf, ohne Grenze gäbe es Flutstahl ohne Ende."""
        if stufe<HOECHST:
            return ""
        neu = b.db.execute("INSERT INTO leittiertag VALUES(?,?,?) ON CONFLICT(held,gegner) DO UPDATE SET tag=excluded.tag WHERE excluded.tag>tag",
                           (held, gegner, tag)).rowcount
        if not neu:
            return ""
        self.aendern(b, held, stahl=regel.BOSS_STAHL)
        b.erledigt.append(lambda:self.zeigen(held))
        return f" Dazu {regel.BOSS_STAHL} Flutstahl."

    # ---- Befehle
    def aus_der_tasche(self, b, h, i):
        s = b.db.execute("SELECT * FROM stueck WHERE id=?", (zahl(i),)).fetchone()
        pruefe(s and s["besitzer"]==h.id and s["ort"] in ("tasche", "lager"), "Dieses Stück liegt nicht mehr dort.")
        pruefe(s["ort"]=="tasche", "Hol das Stück zuerst aus dem Lager.")
        return s

    def buchen(self, b, h, d, details, antwort):
        nr = b.beleg(h.id, d["typ"], details, nr=d["nr"])
        self.w.buch.quittieren(nr, [(h.id, d, antwort)], {})
        b.erledigt.append(lambda:self.zeigen(h.id))
        return antwort

    def heben(self, h, d):
        """Eine Stufe mehr. `stufe` ist die Stufe, die der Spieler gesehen und deren Preis er bestätigt hat."""
        with Buchung(self.w) as b:
            ruhig(self.w, h.id)
            s = self.aus_der_tasche(b, h, d.get("stueck"))
            pruefe(zahl(d.get("stufe"))==s["stufe"], "Das Stück hat inzwischen eine andere Stufe. Bitte neu ansehen.")
            hoechste, fach = self.hoechste(h.id), VORLAGEN[s["vorlage"]][1]
            preis = regel.kosten(s["stufe"], h.stufe, hoechste[fach], self.rueckstand(h.stufe, hoechste))
            pruefe(preis, "Höher geht es nicht." if s["stufe"]>=regel.STUECK_HOECHST else f"Mit Stufe {h.stufe} hebst du Stücke höchstens auf Stufe {regel.grenze(h.stufe)}.")
            self.aendern(b, h.id, **{k:-n for k, n in zip(NAMEN, preis) if n})
            neu = s["stufe"]+1
            b.db.execute("UPDATE stueck SET stufe=? WHERE id=?", (neu, s["id"]))
            # Wer ein gekauftes Stück hebt, hat die übersprungenen Stufen nicht selbst bezahlt.
            if s["stufe"]<=max(HOECHST, hoechste[fach]):
                self.erreicht(b, h.id, s["vorlage"], neu)
            b.wege.append((s["id"], h.id, s["ort"]))
            return self.buchen(b, h, d, dict(stueck=s["id"], stufe=neu, preis=list(preis)), f"{bezeichnung(s['vorlage'])} ist jetzt Stufe {neu}.")

    def zerlegen(self, h, d):
        with Buchung(self.w) as b:
            ruhig(self.w, h.id)
            s = self.aus_der_tasche(b, h, d.get("stueck"))
            pruefe(not s["gesperrt"], "Das Stück ist gesperrt. Erst entsperren, dann zerlegen.")
            n = regel.zerlegen(s["guete"], self.rueckstand(h.stufe, self.hoechste(h.id)))
            pruefe(n, "Dieses Stück gibt keinen Schmiedestaub.")
            b.legen(s["id"], h.id, "entnommen")     # Bleibt als Zeile mit Herkunft erhalten.
            self.aendern(b, h.id, staub=n)
            return self.buchen(b, h, d, dict(stueck=s["id"], staub=n), f"{bezeichnung(s['vorlage'])} zerlegt: {n} Schmiedestaub.")

    def staub(self, h, d):
        menge = zahl(d.get("menge"), 1, 100)
        with Buchung(self.w) as b:
            ruhig(self.w, h.id)
            b.ware_frei(h.id, "erz")
            b.ware(h.id, "tasche", "erz", -menge)
            n = menge*regel.STAUB_JE_ERZ
            self.aendern(b, h.id, staub=n)
            return self.buchen(b, h, d, dict(erz=menge, staub=n), f"{menge} Erz zu {n} Schmiedestaub zerstoßen.")

    def kern(self, h, d):
        with Buchung(self.w) as b:
            ruhig(self.w, h.id)
            self.aendern(b, h.id, stahl=-regel.KERN_STAHL, kern=1)
            b.gold(h.id, -regel.KERN_LOHN)
            b.kasse("schmied", regel.KERN_LOHN)
            return self.buchen(b, h, d, dict(stahl=regel.KERN_STAHL, gold=regel.KERN_LOHN), "Ein Glockenkern ist gegossen.")

    # ---- Anzeige
    def lesen(self, h, d):
        self.zeigen(h.id)
        return "Schmiede gelesen."

    def zeigen(self, held):
        h = self.w.held.get(held)
        if h is None:
            return
        hoechste = self.hoechste(held)
        zurueck = self.rueckstand(h.stufe, hoechste)
        stuecke = []
        for s in self.db.execute("SELECT * FROM stueck WHERE besitzer=? AND ort='tasche' ORDER BY id", (held,)).fetchall():
            preis = regel.kosten(s["stufe"], h.stufe, hoechste[VORLAGEN[s["vorlage"]][1]], zurueck)
            stuecke.append(dict(stueckbild(s), hebbar=preis is not None, **dict(zip(NAMEN, preis or (0, 0, 0))), zerlegt=regel.zerlegen(s["guete"], zurueck)))
        self.w.sag(h, "schmiede", **gut(self.db, held), grenze=regel.grenze(h.stufe), rueckstand=zurueck, staubJeErz=regel.STAUB_JE_ERZ,
                   kernStahl=regel.KERN_STAHL, kernMuenzen=regel.KERN_LOHN, erreicht=hoechste, stuecke=stuecke)
