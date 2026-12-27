"""Eigenes Dorf (O41): Lager und Siedlung, Rechte, Eigenheime, Wünsche der Bewohner, neue Bauplätze, Leitungswechsel.

Maßgeblich ist der Abschnitt „Eigenes Dorf gründen“ der Vorgaben. Eingehängt in Landrecht (orte.py).
"""
from __future__ import annotations
from collections import Counter, deque
import math

from kern import Halt, START, TRAGLAST, WAREN, abstand, ladung, pruefe, zahl

AB_SPIELER = 3                       # Ab so vielen Spielern wird aus dem Lager eine Siedlung.
LAGERBAU = ("brunnen", "hof")        # Mehr lohnt allein nicht. Das eigene Haus geht immer.
EINWOHNER = (4, 8, 16)               # Dorf, Markt, Stadt. Bewohner und Spieler mit eigenem Haus zählen gleich.
DIENSTE = (("brunnen", "hof", "haus"), ("markt", "gasthaus"), ("backhaus", "wachhaus", "heilhaus"))
AB_STUFE = {"gasthaus":1, "wachhaus":1, "heilhaus":1}
PLAETZE = (0, 18, 28)                # Bauplätze nach dem Aufstieg zum Dorf und zum Markt
STUFEN = ("bewohner", "bau", "verwalter", "leitung")
RANGNAME = {"bewohner":"Bewohner", "bau":"Bauleute", "verwalter":"Verwaltung", "leitung":"Leitung"}
STIL = dict(stil=3, dach=3, farbe=6)
AUFSTOCKEN = ("haus", "hof", "werkstatt")  # Diese Gebäude bekommen ein zweites Stockwerk, wenn der Platz knapp wird.
HEIM = 3                             # höchste Ausbaustufe eines Eigenheims
KAMMER = dict(honig=20, wachs=10, leder=10)   # Mehr stellen Imkerin und Gerberin nicht her.
KAMMERNAME = dict(honig="Honig", wachs="Wachs", leder="Leder")
HAEUTE, HAUTPREIS = 4, 12            # So viele Häute kauft der Ort höchstens an, und zu diesem Preis (Aufpreis wie bei Aufträgen im Hauptdorf).
WERKSTAETTEN = ("imkerei", "gerberei")
HALDE = 40                           # So viel Holz und Stein beschaffen Bewohner höchstens selbst.
TAG_ECHT = 86400*1_000_000
FORT, FRIST = 14*TAG_ECHT, 7*TAG_ECHT  # Gezählt wird nur, solange der Dienst läuft.


def einwohner(o):
    return len(o.bewohner)+sum(1 for b in o.bauten if b["bau"]=="heim")


def fehlend(o):
    """Was dem Ort bis zum nächsten Rang noch an Gebäuden fehlt."""
    return [k for reihe in DIENSTE[:o.stufe+1] for k in reihe if not o.zahl(k)]


def offen_bis_stadt(o):
    """Alle Dienste, die bis zur Stadt noch einen eigenen Platz brauchen."""
    return [k for k in ("werkstatt", *(k for reihe in DIENSTE for k in reihe)) if not o.zahl(k)]


def umland(land, o, anzahl, gesperrt, weit=36.):
    """Weitere Bauplätze um den bebauten Kern, jeder mit geprüftem Fußweg, auch wenn einmal alles bebaut ist."""
    neu = []
    kandidaten = sorted((math.hypot(i, j), i, j) for i in range(-36, 37, 2) for j in range(-36, 37, 2) if 17<=math.hypot(i, j)<=weit)
    for _, i, j in kandidaten:
        if len(o.plaetze)+len(neu)>=anzahl:
            break
        u, v = round(o.x+i, 2), round(o.z+j, 2)
        if any(max(abs(p["x"]-u), abs(p["z"]-v))<7.4 for p in (*o.plaetze, *neu)) or gesperrt(u, v):
            continue
        dx, dz = (-1 if i>0 else 1, 0) if abs(i)>abs(j) else (0, -1 if j>0 else 1)
        tuer = [round(u+dx*2.88, 2), round(v+dz*2.88, 2)]
        ecken = [(u+a, v+b) for a in (-2.2, 0., 2.2) for b in (-2.2, 0., 2.2)]
        if not land.hausflaeche(u, v) or not land.gerade(*tuer, u, v) or not all(land.fuss(*e) for e in ecken):
            continue
        hoehen = [land.grund(*e) for e in ecken]
        if max(hoehen)-min(hoehen)>.78 or max(hoehen)-land.grund(*tuer)>.5:
            continue
        neu.append(dict(x=u, z=v, tuer=tuer, winkel={(0, 1):0, (-1, 0):90, (0, -1):180, (1, 0):270}[(dx, dz)],
                        boden=round(max(hoehen)+.08, 2), id=0))
    if not neu:
        return []
    probe = type(land)(land.raster)
    probe.bauten = {k:list(v) for k, v in land.bauten.items()}
    steht = {b["platz"] for b in o.bauten}
    for p in (*(p for p in o.plaetze if p["id"] not in steht), *neu):
        probe.haus(p, "werkstatt")
    # Ein Lauf über das Halbmeterraster vom Dorfplatz aus reicht für alle Türen.
    her, reihe, grenze = {(0, 0):None}, deque([(0, 0)]), (2*(weit+5))**2
    while reihe:
        a, b = reihe.popleft()
        for n in ((a+1, b), (a, b+1), (a-1, b), (a, b-1)):
            if n not in her and n[0]**2+n[1]**2<=grenze and probe.fuss(o.x+n[0]*.5, o.z+n[1]*.5):
                her[n] = (a, b)
                reihe.append(n)

    def weg(tuer):
        i, j = round((tuer[0]-o.x)*2), round((tuer[1]-o.z)*2)
        ziel = next((n for n in ((i+a, j+b) for a in (0, 1, -1) for b in (0, 1, -1))
                     if n in her and probe.gerade(o.x+n[0]*.5, o.z+n[1]*.5, *tuer)), None)
        if ziel is None:
            return None
        spur = [tuer]
        while ziel is not None:
            spur.append([o.x+ziel[0]*.5, o.z+ziel[1]*.5])
            ziel = her[ziel]
        spur.reverse()
        ecken, i = [], 0
        while i<len(spur)-1:
            # Weit nach vorn springen, solange die Sicht frei ist, sonst halbieren.
            n = len(spur)-1-i
            while n>1 and not probe.gerade(*spur[i], *spur[i+n]):
                n //= 2
            if not probe.gerade(*spur[i], *spur[i+n]):
                return None
            i += n
            ecken.append(spur[i])
        return ecken[:-1]

    alte = [(p, weg(p["tuer"])) for p in o.plaetze if p.get("weg")]
    if any(w is None for _, w in alte):
        return []
    gut = []
    for p in neu:
        w = weg(p["tuer"])
        if w is not None:
            p["weg"], p["id"] = w, len(o.plaetze)+len(gut)+1
            gut.append(p)
    for p, w in alte:
        p["weg"] = w
    return gut


class Ortsregeln:
    """Teil von Landrecht."""

    def rechte_an(self):
        self.w.aktionen.update({k:self.ordnen for k in ("ortRang", "ortEntlassen", "ortVerlassen", "anwerben", "heimbau", "heimAusbau")})

    @staticmethod
    def rang_von(o, i):
        return "leitung" if i==o.leitung else o.rechte.get(str(i), "bewohner") if i in o.gruppe else ""

    def darf(self, o, h, ab):
        r = self.rang_von(o, h.id)
        return bool(r) and STUFEN.index(r)>=STUFEN.index(ab)

    def bewohnername(self, i):
        h = self.w.held.get(i)
        if h:
            self.namen[i] = h.name
        if i not in self.namen:
            self.namen[i] = self.w.buch._konto(i).name
        return self.namen[i]

    def beigetreten(self, o, h):
        o.gesehen[str(h.id)] = self.w.zeit
        if o.lager and len(o.gruppe)>=AB_SPIELER:
            o.lager = False
            o.notiz = "Aus dem Lager ist eine Siedlung geworden. Bewohner können zuziehen."
            for i in o.gruppe:
                if i in self.w.held:
                    self.w.sag(self.w.held[i], "meldung", text=f"{o.name} ist jetzt eine Siedlung. Bewohner können zuziehen.")

    # Handlungen der Mitglieder

    def ordnen(self, h, d):
        o, typ = self.orte.get(h.ort), d["typ"]
        pruefe(o and h.id in o.gruppe, "Du gehörst zu keinem Ort.")
        return getattr(self, "_"+typ)(h, o, d)

    def fertig(self, h, o, d, antwort, details, helden=(), zusatz=None, meldungen=None):
        def buchen():
            if zusatz:
                zusatz()
            self.speichern(o)
        self.w.buchen(h, d["typ"], dict(ort=o.id, **details), [h, *helden], d, antwort, buchen, meldungen=meldungen or {h.id:o.name+" · "+antwort})
        return antwort

    def mitglied(self, o, d):
        i = zahl(d.get("figur"))
        pruefe(i in o.gruppe, "Diese Figur gehört nicht zum Ort.")
        return i, self.w.held.get(i) or self.w.buch._konto(i)

    def _ortRang(self, h, o, d):
        i, p = self.mitglied(o, d)
        neu = d.get("rang")
        pruefe(type(neu) is str and neu in STUFEN, "Diesen Rang gibt es nicht.")
        alt, mein = self.rang_von(o, i), self.rang_von(o, h.id)
        pruefe(i!=h.id, "Den eigenen Rang kannst du nicht ändern.")
        pruefe(alt!=neu, "Diesen Rang gibt es schon für "+p.name+".")
        # Nur wer über dem alten und dem neuen Rang steht. Die Leitung kann auch sich selbst ablösen lassen.
        pruefe(mein=="leitung" or mein=="verwalter" and STUFEN.index(alt)<2 and STUFEN.index(neu)<2, "Dafür fehlt dir das Recht.")
        if neu=="leitung":
            o.rechte.pop(str(i), None)
            o.rechte[str(h.id)] = "verwalter"
            o.leitung = i
            o.wechsel = {}
        else:
            o.rechte[str(i)] = neu
        text = f"{p.name} · {RANGNAME[neu]}."
        return self.fertig(h, o, d, text, dict(figur=i, alt=alt, rang=neu), [p], meldungen=dict.fromkeys((h.id, i), o.name+" · "+text))

    def raus(self, o, p):
        """Mitgliedschaft endet. Ein Eigenheim bleibt stehen und bleibt Eigentum."""
        o.gruppe.remove(p.id)
        o.rechte.pop(str(p.id), None)
        o.gesehen.pop(str(p.id), None)
        p.ort = 0

    def _ortEntlassen(self, h, o, d):
        i, p = self.mitglied(o, d)
        pruefe(i!=h.id, "Dich selbst kannst du nicht entlassen.")
        pruefe(self.darf(o, h, "verwalter") and STUFEN.index(self.rang_von(o, i))<STUFEN.index(self.rang_von(o, h.id)), "Dafür fehlt dir das Recht.")
        self.raus(o, p)
        return self.fertig(h, o, d, p.name+" gehört nicht mehr zum Ort.", dict(figur=i), [p], meldungen=dict.fromkeys((h.id, i), f"{o.name} · {p.name} gehört nicht mehr zum Ort."))

    def _ortVerlassen(self, h, o, d):
        if h.id!=o.leitung:
            self.raus(o, h)
            return self.fertig(h, o, d, "Du hast den Ort verlassen.", {})
        pruefe(len(o.gruppe)==1, "Übergib zuerst die Leitung.")
        pruefe(o.lager, "Hier wohnen Leute. Der Ort braucht eine Leitung.")
        pruefe(not o.baustelle, "Stoppe zuerst den Bau.")
        pruefe(not any(b["bau"]=="heim" and b["held"]!=h.id for b in o.bauten), "Hier steht noch das Haus eines anderen.")
        ware = {k:n for k, n in o.kasse.items() if n and k!="gold"}
        pruefe(ladung(h.beutel)+sum(WAREN[k]*n for k, n in ware.items())<=TRAGLAST, "Das Lager passt nicht in deine Tasche.")
        for k, n in ware.items():
            h.beutel[k] = h.beutel.get(k, 0)+n
        h.gold += o.kasse["gold"]+o.lohn          # Auch der bezahlte Baulohn: Hier hat ihn niemand ausgegeben.
        h.ort = 0
        for b in o.bauten:
            self.land.abriss(o.platz(b["platz"]), b["bau"])
        del self.orte[o.id]
        self.senden.discard(o.id)
        self.einladungen = {k:v for k, v in self.einladungen.items() if v[1]!=o.id}
        text = "Lager abgebrochen. Vorräte und Münzen sind wieder bei dir."
        def weg():
            self.w.buch.db.execute("DELETE FROM ort WHERE id=?", (o.id,))
            if hasattr(self.w, "verwaltung"): self.w.verwaltung.namen.ort_ruhen(o.id, o.name, weg=True)
        self.w.buchen(h, d["typ"], dict(ort=o.id, name=o.name, waren=ware), [h], d, text, weg)
        for p in self.w.held.values():
            if abstand(p, o)<=100:
                self.w.sag(p, "ortWeg", ort=o.id)
        return text

    def _anwerben(self, h, o, d):
        pruefe(self.darf(o, h, "verwalter"), "Dafür fehlt dir das Recht.")
        pruefe(not o.lager, f"Ein Lager wirbt niemanden an. Ab {AB_SPIELER} Spielern wird es eine Siedlung.")
        beruf = d.get("beruf")
        pruefe(type(beruf) is str and (beruf=="" or beruf in self.alle_berufe()), "Diesen Beruf gibt es nicht.")
        o.sucht = beruf
        return self.fertig(h, o, d, f"Gesucht: {beruf}." if beruf else "Es wird niemand Bestimmtes gesucht.", dict(beruf=beruf))

    def heim(self, o, i):
        return next((b for b in o.bauten if b["bau"]=="heim" and b["held"]==i), None)

    def heimpreis(self, h, stufe):
        from orte import KOSTEN
        a, b, g = (n*stufe for n in KOSTEN["heim"])
        pruefe(h.beutel.get("holz", 0)>=a and h.beutel.get("stein", 0)>=b and h.gold>=g,
               f"Du brauchst {a} Holz, {b} Stein und {g} Münzen aus deiner Tasche.")
        for k, n in (("holz", a), ("stein", b)):
            h.beutel[k] -= n
            if not h.beutel[k]:
                del h.beutel[k]
        h.gold -= g
        return dict(holz=a, stein=b, gold=g)

    def heimstelle(self, h, o, platz, stufe, stil):
        o.baustelle = dict(bau="heim", platz=platz, fort=0., x=o.x, z=o.z, auto=False, held=h.id, von=h.id, stufe=stufe, stil=stil,
                           reserviert=self.heimpreis(h, stufe))
        o.notiz = "Baumeisterin Edda ist unterwegs."
        self.personal(o)

    def _heimbau(self, h, o, d):
        pruefe(abstand(h, o)<o.weite, "Nicht am eigenen Ort.")
        pruefe(not o.baustelle, "Es wird schon gebaut.")
        pruefe(not self.heim(o, h.id), "Dein Haus steht hier schon.")
        stil = {k:zahl(d.get(k, 0), 0, n-1) for k, n in STIL.items()}
        frei = o.frei(self.land)
        if o.erweitert<2:
            pruefe(len(frei)>len([k for k in DIENSTE[0] if not o.zahl(k)]), "Die letzten Plätze braucht der Ort für Brunnen, Hof und Wohnhaus. Beim Aufstieg kommen neue dazu.")
        else:
            pruefe(len(frei)>len(offen_bis_stadt(o)), "Die letzten Plätze braucht der Ort für die Gebäude, die ihm noch fehlen.")
        self.heimstelle(h, o, frei[0]["id"], 1, stil)
        return self.fertig(h, o, d, "Dein Haus wird gebaut.", dict(platz=frei[0]["id"], **stil), zusatz=lambda:self.auftrag(h, o))

    def _heimAusbau(self, h, o, d):
        pruefe(abstand(h, o)<o.weite, "Nicht am eigenen Ort.")
        pruefe(not o.baustelle, "Es wird schon gebaut.")
        b = self.heim(o, h.id)
        pruefe(b, "Du hast hier noch kein Haus.")
        pruefe(b["stufe"]<HEIM, "Größer wird dein Haus nicht.")
        self.heimstelle(h, o, b["platz"], b["stufe"]+1, b["stil"])
        return self.fertig(h, o, d, "Dein Haus wird ausgebaut.", dict(platz=b["platz"], stufe=b["stufe"]+1), zusatz=lambda:self.auftrag(h, o))

    def auftrag(self, h, o):
        # Die Zuständigkeit bleibt bei der Person, die beauftragt hat, auch wenn die Leitung wechselt.
        o.baustelle["von"] = h.id
        o.baustelle["auftrag"] = self.w.begleiten(h, "auftrag")

    # Was der Ort von selbst tut

    def bauplatz(self, o, bau, auto):
        """Platz und Stockwerk für den nächsten Bau. Die letzten freien Plätze bleiben für fehlende Dienste."""
        from orte import BAUTEN
        frei, braucht = o.frei(self.land), offen_bis_stadt(o)
        if frei and (bau in braucht or len(frei)>len(braucht)):
            return frei[0]["id"], 1
        if bau in AUFSTOCKEN:
            for b in o.bauten:
                if b["bau"]==bau and b.get("stufe", 1)<2 and o.offen(self.land, o.platz(b["platz"])):
                    return b["platz"], 2
        pruefe(frei, "Kein erreichbarer Bauplatz.")
        pruefe(not auto, "Die letzten Plätze braucht der Ort für "+" und ".join(BAUTEN[k] for k in braucht)+".")
        return frei[0]["id"], 1

    def leute(self, o):
        stellen = dict(o.stellen())
        return Counter(stellen.get(q["job"], "") for q in o.bewohner)

    def passt(self, o, bau):
        try:
            return bool(self.bauplatz(o, bau, True))
        except Halt:
            return False

    def wunschbau(self, o):
        """Was den Bewohnern am meisten fehlt: zuerst Essen, dann Arbeit, dann die Dienste des nächsten Rangs."""
        n, hof = len(o.bewohner), sum(b.get("stufe", 1) for b in o.bauten if b["bau"]=="hof")
        if 4*hof<self.essen(o, n+1) and self.passt(o, "hof"):
            return "hof"
        for k in ("werkstatt", "markt", *fehlend(o)):
            if not o.zahl(k) and o.stufe>=AB_STUFE.get(k, 0):
                return k
        # Dann nach Bedarf Imkerei und Gerberei, jede einmal, bevor eine zweite Werkstatt entsteht. Eine Stadt holt sie nach.
        for k in WERKSTAETTEN:
            if not o.zahl(k) and k not in o.gestoppt and (o.stufe==3 or einwohner(o)<EINWOHNER[o.stufe]) and self.passt(o, k):
                return k
        if o.stufe<3 and einwohner(o)<EINWOHNER[o.stufe] and self.passt(o, "werkstatt"):
            return "werkstatt"
        return ""

    def wuenschen(self, o):
        """Bewohner sagen einen Tag vorher, was sie bauen wollen. Die Leitung kann vorher selbst bauen oder danach stoppen."""
        bau = self.wunschbau(o)
        if not bau:
            o.wunsch = {}
            return
        if o.wunsch.get("bau")!=bau:
            o.wunsch = dict(bau=bau, tag=o.tag+1)
            with self.w.buch.db:
                self.speichern(o)
        from orte import BAUTEN
        o.notiz = f"Die Bewohner brauchen: {BAUTEN[bau]}."
        if o.bewohner and o.tag>o.wunsch["tag"] and bau not in o.gestoppt:
            self.reservieren(o, bau, True)

    def essen(self, o, n):
        """Mit einer Bäckerin reicht Korn für drei, wo es sonst für zwei reicht."""
        return n-n//3 if self.leute(o)["Bäckerin"] else n

    def nimm(self, o, ware, n):
        """Holt höchstens `n` aus der Kammer."""
        n = max(0, min(n, o.kammer.get(ware, 0)))
        if n:
            o.kammer[ware] -= n
        return n

    def honig_essen(self, o, fehlt):
        """Fehlt Korn, füllt Honig die Lücke."""
        return self.nimm(o, "honig", fehlt)

    def haut_fehlt(self, o):
        return HAEUTE-o.kasse["fell"] if not o.lager and self.gerbt(o) else 0

    def gerbt(self, o):
        leute = self.leute(o)
        return leute["Gerberin"]+leute["Schuhmacher"]

    def haeute_bezahlen(self, h, o, n):
        """Nach dem Einlagern: Was die Gerberei braucht, bezahlt der Ort, soweit seine Kasse reicht. Der Rest ist ein Geschenk."""
        gesucht = max(0, self.haut_fehlt(o)+n)
        lohn = HAUTPREIS*min(n, gesucht, o.kasse["gold"]//HAUTPREIS)
        o.kasse["gold"] -= lohn
        h.gold += lohn
        return lohn

    def handwerk(self, o, leute):
        """Imkerei: aus der Tracht Honig und Wachs, nie im Winter. Gerberei: ein Fell und ein Holz (Rinde) geben zwei Leder."""
        from lieferketten import SCHLINGEN, STUNDE, TRACHTZEIT, jahreszeit
        def rein(ware, n):
            o.kammer[ware] = min(KAMMER[ware], o.kammer.get(ware, 0)+n)
        if TRACHTZEIT[jahreszeit(self.w.zeit//STUNDE)]:
            rein("honig", 2*leute["Imkerin"]+leute["Kerzenzieher"])
            rein("wachs", leute["Imkerin"]+leute["Kerzenzieher"])
        gerber = leute["Gerberin"]+leute["Schuhmacher"]
        if gerber and o.tag%(SCHLINGEN//24)==0 and o.kasse["fell"]<HAEUTE:
            o.kasse["fell"] += 1
        n = min(gerber, o.kasse["fell"], o.kasse["holz"], (KAMMER["leder"]-o.kammer.get("leder", 0))//2)
        for ware in ("fell", "holz"):
            o.kasse[ware] -= n
            o.verbraucht[ware] += n
        if n:
            rein("leder", 2*n)

    def mangel(self, o):
        """Was Imkerei und Gerberei aufhält, in einem Satz."""
        from lieferketten import STUNDE, TRACHTZEIT, jahreszeit
        leute = self.leute(o)
        if self.gerbt(o) and not o.kasse["fell"]:
            return f"Die Gerberei sucht Häute und zahlt {HAUTPREIS} Münzen je Stück." if o.kasse["gold"]>=HAUTPREIS else "Die Gerberei sucht Häute. Die Kasse ist leer."
        if self.gerbt(o) and not o.kasse["holz"]:
            return "Der Gerberei fehlt Holz für Rinde."
        if leute["Imkerin"]+leute["Kerzenzieher"] and not TRACHTZEIT[jahreszeit(self.w.zeit//STUNDE)]:
            return "Im Winter bleibt der Honig den Bienen."
        return ""

    def tagewerk(self, o):
        """Nur wer satt ist, schafft mehr als das Feld. Der Baulohn kommt über die Händlerin zurück in die Kasse."""
        leute = self.leute(o)
        self.handwerk(o, leute)
        for beruf, k, n in (("Tischler", "holz", 2), ("Schmiedin", "stein", 1)):
            # Kerzen verlängern dem Tischler den Tag, Schürze und Handschuhe aus Leder der Schmiedin.
            mehr = self.nimm(o, "wachs" if k=="holz" else "leder", leute[beruf]) if o.kasse[k]<HALDE else 0
            o.kasse[k] += min(n*leute[beruf]+mehr, max(0, HALDE-o.kasse[k]))
        g = min(o.lohn, 4*leute["Händlerin"])
        o.lohn -= g
        o.kasse["gold"] += g

    def erweitern(self, o):
        """Nach dem Aufstieg neue Bauplätze vermessen, einmal je Rang."""
        if o.erweitert>=min(o.stufe, 2):
            return
        o.erweitert = min(o.stufe, 2)
        weit = min([36., *(m.ortsgrenze(o) for m in self.w.module if hasattr(m, "ortsgrenze"))])
        def gesperrt(u, v):
            return math.dist(START, (u, v))<30 or any(q.id!=o.id and math.hypot(q.x-u, q.z-v)<q.weite+6 for q in self.orte.values())
        neu = umland(self.land, o, PLAETZE[o.erweitert], gesperrt, weit)
        o.plaetze.extend(neu)
        if neu:
            o.weite = round(max(o.weite, *(math.hypot(p["x"]-o.x, p["z"]-o.z)+4 for p in neu)), 2)

    def leitung_pruefen(self, o):
        jetzt = self.w.zeit
        for i in o.gruppe:
            if i in self.w.held:
                o.gesehen[str(i)] = jetzt
            else:
                o.gesehen.setdefault(str(i), jetzt)
        if jetzt-o.gesehen[str(o.leitung)]<FORT:
            o.wechsel = {}
            return
        weg = {r[0] for r in self.w.buch.db.execute("SELECT held FROM entfernt")}
        wer = [i for i in o.gruppe if i!=o.leitung and i not in weg and jetzt-o.gesehen[str(i)]<FORT]
        if not wer:
            o.wechsel = {}
            return
        neu = max(wer, key=lambda i:STUFEN.index(self.rang_von(o, i)))   # Bei Gleichstand, wer länger dabei ist.
        if not o.wechsel:
            o.wechsel = dict(an=neu, ab=jetzt+FRIST)
            text = f"Die Leitung von {o.name} war lange nicht da. In {FRIST//TAG_ECHT} Tagen übernimmt {self.bewohnername(neu)}, wenn sie bis dahin nicht wiederkommt. Häuser und Eigentum bleiben, wie sie sind."
            self.briefe(o, "Leitungswechsel angekündigt", text)
        elif jetzt>=o.wechsel["ab"]:
            alt = o.leitung
            o.rechte.pop(str(neu), None)
            o.rechte[str(alt)] = "verwalter"
            o.leitung = neu
            o.wechsel = {}
            self.briefe(o, "Neue Leitung", f"{o.name} wird jetzt von {self.bewohnername(neu)} geleitet. {self.bewohnername(alt)} bleibt in der Verwaltung.")

    def briefe(self, o, betreff, text):
        post = getattr(self.w, "post", None)
        if post is None:
            return
        from besitz import Buchung
        with Buchung(self.w) as b:
            for i in o.gruppe:
                post.einwerfen(b, "brief", i, betreff, text, vonname=o.name, frist=30*86400)

    def ortsstand(self, o):
        """Was Fenster und Verwaltung zusätzlich zeigen."""
        from orte import BAUTEN, KOSTEN
        w = o.wechsel
        return dict(lager=o.lager, spieler=len(o.gruppe), abSpieler=AB_SPIELER, einwohner=einwohner(o), weite=o.weite, freiePlaetze=len(o.plaetze)-len(o.bauten),
                    mitglieder=[dict(id=i, name=self.bewohnername(i), rang=self.rang_von(o, i)) for i in o.gruppe],
                    wunsch=BAUTEN[o.wunsch["bau"]] if o.wunsch else "", sucht=o.sucht,
                    kammer=[dict(ware=k, name=n, menge=o.kammer.get(k, 0)) for k, n in KAMMERNAME.items() if k in o.kammer], mangel=self.mangel(o),
                    offeneBerufe=list(dict.fromkeys(j for n, j in o.stellen() if n not in {q["job"] for q in o.bewohner})), gestoppt=[BAUTEN[k] for k in o.gestoppt],
                    neueLeitung=self.bewohnername(w["an"]) if w else "", neueLeitungTage=max(0, math.ceil((w["ab"]-self.w.zeit)/TAG_ECHT)) if w else 0,
                    bauplan=[dict(bau=k, name=BAUTEN[k], holz=a, stein=b, gold=g, geht=self.baubar(o, k)=="") for k, (a, b, g) in KOSTEN.items() if k!="heim"])

    def baubar(self, o, bau):
        """Leer, wenn der Ort das bauen darf, sonst der Grund. Vorräte und Platz prüft der Auftrag."""
        if o.lager and bau not in LAGERBAU:
            return f"Ein Lager baut nur Brunnen, Hof und dein eigenes Haus. Ab {AB_SPIELER} Spielern wird es eine Siedlung."
        if o.stufe<AB_STUFE.get(bau, 0):
            return "Das kann erst ein Dorf bauen."
        if o.zahl(bau) and bau not in ("haus", "hof", "werkstatt"):
            return "Gebäude bereits vorhanden."
        return ""
