"""Klassenwege am Server: Wahl, Rollenkünste, Klassenkünste und alles, was sie bewirken.

Der Server rechnet Fokus, Pausen, Schaden, Heilung, Schutz und Bedrohung; das Spiel zeigt nur an. Alle Zahlen
stehen in klassen.py. Hier steht keine Klasse beim Namen.

Ein Kampffeld (kampf.Kampf für die offene Welt) stellt die Gegner:
  menge {id:Gegner}, hat(h), frei(h,v), gerade(a,b), treffen(h,v,n), brechen(v), halten(v,s), locken(h,v), geholfen(h,p,n), stark(v), dick(v)
Wirkungen laufen ab und werden nicht gespeichert. Fokus und Pausen bleiben beim Abmelden stehen, damit
Ab- und Anmelden nichts auflädt. Dauerhaft ist nur der gewählte Weg (Held.weg).
"""
from __future__ import annotations
from dataclasses import dataclass, field
import math

import klassen
from begleiter import Gefaehrten
from besitz import Buchung
from haltbarkeit import WAFFE, waffenkraft
from kern import START, VOLL, abstand, mass, pruefe, zahl
from klassen import KRAFT, LEBEN, HEILER, MAGIE, STUETZE, TANK
from zielwarnung import Zielwarnung

KAMPFPAUSE = 5.      # so lange nach dem letzten Schlag gilt eine Figur als im Kampf
LEHRPLATZ = 9.48     # Kreis am Feuer der Zuflucht, in dem die Ausbilder stehen (Fahrt.Daheim)
ZWANG, NAEHER, HASS_TANK, HASS_HEILUNG = 4., 1.1, 4, .5
ZWANG_VORSPRUNG = 1.1  # So weit bleibt der Rufende während des Rufs vor allen anderen (Fahrt.ZwangVorsprung).
SICHTWEITE = 20.


@dataclass
class Lage:
    """Laufende Wirkungen auf einer Figur."""
    schild: int = 0
    schild_bis: float = 0.
    macht: float = 0.
    macht_bis: float = 0.
    beistand: float = 0.
    beistand_bis: float = 0.
    huete_bis: float = 0.
    deckt: int = 0
    deckt_bis: float = 0.
    nebel_bis: float = 0.
    vorbei: float = 0.   # Zähler: Bei 1 geht der nächste Schlag ins Leere


@dataclass
class Vorrat:
    """Fokus und Pausen einer Figur, auch wenn sie gerade abgemeldet ist."""
    fokus: float = klassen.FOKUS
    seit: float = 0.
    rolle: list = field(default_factory=lambda:[0.]*4)
    kunst: list = field(default_factory=lambda:[0.]*4)
    schritt: float = 0.
    stand: float = -1.      # Klassenkraft; unter 0 heißt Ruhelage
    kampf_bis: float = 0.
    schwall: int = 0


@dataclass
class Gift:
    stufen: int = 0
    bis: float = 0.
    schub_bis: float = 0.
    takt: float = 1.
    rest: float = 0.     # Bruchteil eines Lebenspunktes


@dataclass
class Bann:
    """Laufende Wirkungen auf einem Gegner."""
    bloesse: float = 0.
    bloesse_bis: float = 0.
    schwaeche: float = 0.
    schwaeche_bis: float = 0.
    spur: float = 0.
    spur_bis: float = 0.
    langsam_bis: float = 0.
    nass: dict = field(default_factory=dict)  # Figur: bis wann ihre Treffer den Zuschlag bekommen
    rein: dict = field(default_factory=dict)  # Figur: (Stufen, bis wann) ihrer Läuterung
    gift: dict = field(default_factory=dict)  # Figur: Gift
    fessel_bis: float = 0.  # löst sich beim ersten Treffer
    zwang: int = 0
    zwang_bis: float = 0.
    opfer: int = 0
    hass: dict = field(default_factory=dict)


class Wege:
    def __init__(self, w, kampf):
        self.w, self.felder = w, [kampf]
        self.lage, self.vorrat, self.bann = {}, {}, {}
        self.fallen, self.spaet, self.becken, self.nachheilen = [], [], [], []
        self.offen = False    # Der laufende Treffer kommt von einer großen Kunst ab der oberen Marke.
        self.still = False    # Der laufende Treffer ist Gift und vergiftet nicht noch einmal.
        self.trostrest = {}   # (Figur, Geheilter): Bruchteil eines Lebenspunktes
        self.naechste, self.zuletzt = 0., w.heute
        self.tiere = Gefaehrten(w, self)
        self.warnung = Zielwarnung(self)
        w.wege = self
        w.module.append(self)
        w.aktionen.update(wege=self.zeigen, wegWaehlen=self.waehlen, rollenkunst=self.rollenkunst,
                          klassenkunst=self.klassenkunst, ausweichen=self.ausweichen)

    def figuren(self): return {}
    def sichern(self): pass
    def beitritt(self, h): pass

    def abgang(self, h):
        self.loeschen(h.id)
        for b in self.bann.values():
            b.hass.pop(h.id, None)
        self.warnung.abgang(h.id)

    def loeschen(self, i):
        """Alles, was eine Figur gerade an Wirkungen trägt oder ausgelegt hat."""
        self.lage.pop(i, None)
        self.fallen[:] = [f for f in self.fallen if f["von"]!=i]
        self.spaet[:] = [s for s in self.spaet if s[1]!=i]
        self.becken[:] = [b for b in self.becken if b["von"]!=i]
        for b in self.bann.values():
            b.nass.pop(i, None)
            b.rein.pop(i, None)
            b.gift.pop(i, None)
        self.nachheilen[:] = [x for x in self.nachheilen if x[1]!=i]
        self.trostrest = {k:x for k, x in self.trostrest.items() if i not in k}

    # ---- Stand
    def stand(self, h):
        if h.weg or h.id in self.vorrat or h.id in self.lage:
            self.melden(h)

    def melden(self, h):
        jetzt, v, l = self.w.heute, self.voll(h), self.lage.get(h.id) or Lage()
        rest = lambda bis:round(max(0., bis-jetzt), 2)
        self.w.sag(h, "wegstand", weg=h.weg, fokus=round(v.fokus, 1), fokusMax=klassen.FOKUS, fluss=klassen.FLUSS,
                   rolle=[rest(z) for z in v.rolle], kunst=[rest(z) for z in v.kunst], schritt=rest(v.schritt),
                   schild=l.schild if l.schild_bis>jetzt else 0, schildRest=rest(l.schild_bis),
                   machtRest=rest(l.macht_bis), beistandRest=rest(l.beistand_bis), deckt=l.deckt if l.deckt_bis>jetzt else 0,
                   decktRest=rest(l.deckt_bis),
                   **({"stand":round(v.stand, 1), "ruhend":v.kampf_bis<=jetzt} if (s := klassen.KLASSEN[h.rolle].stand) else {}),
                   **({"schlag":round(s.schlag-jetzt%s.schlag, 3)} if s and s.schlag else {}),
                   **({"nebel":rest(l.nebel_bis)} if klassen.weg(h).nebel else {}))

    def zeigen(self, h, d=None):
        k = klassen.KLASSEN[h.rolle]
        w = klassen.weg(h)
        self.w.sag(h, "wege", klasse=h.rolle, weg=h.weg, abStufe=klassen.AB_STUFE, rolle=klassen.rolle(h),
                   rollenname=klassen.ROLLENNAME[klassen.rolle(h)],
                   wege=[dict(nr=n, name=x.name, text=x.text, rolle=x.rolle, rollenname=klassen.ROLLENNAME[x.rolle], reihe=x.reihe)
                         for n, x in enumerate(k.wege, 1)],
                   rollenkuenste=[dict(name=q.name, text=q.text, fokus=q.fokus, pause=q.pause, weite=q.weite, freund=q.freund)
                                  for q in klassen.kuenste(h)],
                   **({"wurf":w.wurf[0]} if w.wurf else {}),   # So weit reicht der Grundangriff dann im Spiel
                   klassenkuenste=[dict(name=klassen.FALLE["name"] if w.falle and n==0 else q.name,
                                        text=klassen.FALLE["text"] if w.falle and n==0 else q.text,
                                        fokus=klassen.KUNSTFOKUS[n], pause=klassen.KUNSTPAUSE[n]) for n, q in enumerate(k.kuenste)],
                   **({"tiere":[dict(art=a.kennung, name=a.name, leben=round(klassen.LEBEN*a.leben), biss=round(klassen.KRAFT*a.kraft*w.tierkraft),
                                      pause=a.pause, lauf=a.lauf) for a in k.gefaehrte.arten]} if k.gefaehrte else {}),
                   **({"kraft":dict(name=k.stand.name, text=k.stand.text, lagen=list(k.stand.lagen), marken=[k.stand.tief, k.stand.hoch],
                                    ruhe=k.stand.ruhe, ruecklauf=k.stand.ruecklauf,
                                    **({"verbrauch":k.stand.verbrauch, "rest":k.stand.rest} if k.stand.verbrauch else {}),
                                    **(dict(schlag=k.stand.schlag, fenster=k.stand.fenster, sinken=list(k.stand.sinken)) if k.stand.schlag else {}))}
                      if k.stand else {}))
        self.melden(h)
        return "Wege übermittelt."

    def ereignis(self, h, art, ziel=0, ort=None, wert=0, dauer=0., r=0.):
        """Bestätigte Wirkung für alle in Sichtweite. `ort` ist der Punkt, an dem sie zu sehen ist."""
        x, z = ort or (h.x, h.z)
        felder = dict(von=h.id, art=art, ziel=ziel, x=round(h.x, 2), z=round(h.z, 2), ex=round(x, 2), ez=round(z, 2),
                      wert=wert, dauer=round(dauer, 2), r=round(r, 2))
        nah = sorted((p for p in self.w.held.values() if p is not h and p.id!=ziel and abs(p.x-h.x)<=SICHTWEITE and abstand(p, h)<=SICHTWEITE),
                     key=lambda p:abstand(p, h))[:8]
        for p in (h, *([self.w.held[ziel]] if ziel in self.w.held and ziel!=h.id else ()), *nah):
            self.w.sag(p, "wegwirkung", **felder)

    def gegnerstand(self, h, v):
        b, jetzt = self.bann[v.id], self.w.heute
        rest = lambda bis:round(max(0., bis-jetzt), 2)
        felder = dict(quelle=v.id, bloesse=rest(b.bloesse_bis), schwaeche=rest(b.schwaeche_bis), spur=rest(b.spur_bis),
                      langsam=rest(b.langsam_bis), fessel=rest(b.fessel_bis), zwang=b.zwang if b.zwang_bis>jetzt else 0)
        for i in self.trupp(h):
            self.w.sag(self.w.held[i], "gegnerlage", **felder, **({"nass":rest(b.nass[i])} if i in b.nass else {}),
                       **({"rein":b.rein[i][0], "reinRest":rest(b.rein[i][1])} if i in b.rein and b.rein[i][1]>jetzt else {}),
                       **({"gift":b.gift[i].stufen, "giftRest":rest(b.gift[i].bis)} if i in b.gift else {}))

    # ---- Grundlagen
    def feld(self, h):
        return next(f for f in reversed(self.felder) if f.hat(h))

    def trupp(self, h):
        mit = self.w.gruppen.partner.get(h.id, ()) if hasattr(self.w, "gruppen") else ()
        return tuple(i for i in mit if i in self.w.held) or (h.id,)

    def voll(self, h):
        """Der Vorrat mit dem Fokus von jetzt."""
        v = self.vorrat.get(h.id)
        if v is None:
            v = self.vorrat[h.id] = Vorrat(seit=self.w.heute)
        v.fokus = min(klassen.FOKUS, v.fokus+max(0., self.w.heute-v.seit)*klassen.FLUSS)
        s = klassen.KLASSEN[h.rolle].stand
        if s and s.sinken:
            kampf = max(0., min(self.w.heute, v.kampf_bis)-v.seit)
            ruhig = max(0., self.w.heute-v.seit)-kampf
            schnell = min(kampf, max(0., v.stand-s.tief)/s.sinken[1])
            v.stand = max(0., v.stand-schnell*s.sinken[1]-(kampf-schnell)*s.sinken[0]-ruhig*s.ruecklauf)
        elif s:
            weit = max(0., self.w.heute-max(v.seit, v.kampf_bis))*s.ruecklauf
            v.stand = s.ruhe if v.stand<0 or abs(v.stand-s.ruhe)<=weit else v.stand+math.copysign(weit, s.ruhe-v.stand)
        v.seit = self.w.heute
        return v

    def gestalt(self, h):
        return self.lage.setdefault(h.id, Lage())

    def zeichen(self, v):
        return self.bann.setdefault(v.id, Bann())

    def bereit(self, h):
        pruefe(h.hp>0, "Dafür musst du auf den Beinen sein.")
        pruefe(not h.duel, "Im Duell gelten nur Angriff und Klassenfähigkeit.")
        pruefe(h.getragen&8, "Zuerst die Klassenwaffe anlegen.")
        k = self.w.kampf
        pruefe(self.w.heute>=h.bereit and h.id not in k.anlauf, "Noch nicht bereit.")

    def verbrauch(self, h, liste, i, fokus, pause):
        v = self.voll(h)
        v.fokus -= fokus
        liste[i] = self.w.heute+pause
        h.bereit = self.w.heute+.4
        self.w.kampf.sperre[h.id] = h.bereit
        h.aktion = 2
        self.w.kampf.zeiten[h.id] = self.w.heute+.4
        self.melden(h)

    # ---- Klassenkraft
    def kaempft(self, h):
        """Merkt sich einen gegebenen oder erlittenen Schlag. Solange läuft die Klassenkraft nicht zur Ruhelage zurück."""
        if klassen.KLASSEN[h.rolle].stand or klassen.KLASSEN[h.rolle].gefaehrte:
            self.voll(h).kampf_bis = self.w.heute+KAMPFPAUSE

    def bewegen(self, h, hub):
        """Hebt oder senkt die Klassenkraft. (Faktor der auslösenden Kunst, ob eine fallende Kunst hohen Stand nutzt)."""
        s, w = klassen.KLASSEN[h.rolle].stand, klassen.weg(h)
        if not s or not hub:
            return 1., False
        v = self.voll(h)
        vor = s.lage(v.stand)
        hoch = hub<0 and vor>0
        faktor = (w.kraft_hoch or s.kraft_hoch) if hoch else s.kraft_tief if hub>0 and vor<0 else 1.
        v.stand = max(0., min(100., v.stand+hub))
        nach = s.lage(v.stand)
        if nach!=vor and nach:
            self.ereignis(h, "flutHoch" if nach>0 else "flutTief", dauer=1.6)
            if w.wechsel and v.kampf_bis>self.w.heute:
                self.kippen(h, nach)
        return faktor, hoch

    def klingen(self, h, was, mindestens=0., deckel=False):
        """Sammelt Klassenkraft. `was` nennt den Anlass in Stand.sammelt.

        Mit `verbrauch` fällt sie bei 100 auf `rest` zurück; `deckel` hält sie vorher an."""
        s = klassen.KLASSEN[h.rolle].stand
        if not s or not s.sammelt:
            return
        menge = was=="block" and klassen.weg(h).block or s.sammelt.get(was, 0.)
        if not menge:
            return
        v = self.voll(h)
        vor = self.marken(s, v.stand)
        alt, v.stand = v.stand, min(100., v.stand+max(menge, mindestens))
        if s.verbrauch and v.stand>=100:
            v.stand = max(alt, 90.) if deckel else s.rest
            if not deckel:
                self.ereignis(h, "gesehen")
        if self.marken(s, v.stand)>vor:
            self.ereignis(h, "takt" if s.schlag else "schatten" if s.verbrauch else "klang", wert=self.marken(s, v.stand))
        self.melden(h)

    @staticmethod
    def marken(s, wert):
        return (wert>=s.tief)+(wert>=s.hoch)

    def anschlagen(self, h, hoechstens=2):
        """Verbraucht gesammelte Klassenkraft bis zur erreichten Marke. Zahl der Nachhalle."""
        s = klassen.KLASSEN[h.rolle].stand
        if not s or not s.sammelt or s.schlag or s.verbrauch:
            return 0
        v = self.voll(h)
        n = min(hoechstens, self.marken(s, v.stand))
        v.stand -= (0., s.tief, s.hoch)[n]
        return n

    def einsetzen(self, h, hub, gross=False):
        """Eine Klassenkunst wird ausgelöst: wie `bewegen`, dazu zählt, ob sie auf den Schlag fällt. Daneben geht nichts verloren.

        `gross` ist jede angreifende Kunst 2 bis 5. Der dritte Wert sagt, ob sie aus dem offenen Fenster kam."""
        s = klassen.KLASSEN[h.rolle].stand
        f, hoch = self.bewegen(h, hub)
        if s and s.schlag:
            r = self.w.heute%s.schlag
            drauf = min(r, s.schlag-r)<=s.fenster+1e-6
            if drauf:
                f *= s.kraft_schlag
                self.ereignis(h, "imTakt")
            self.klingen(h, "getroffen" if drauf else "kunst")
        offen = False
        if s and s.grosse and gross:
            if s.verbrauch:
                v = self.voll(h)
                offen = v.stand>=s.hoch
                v.stand -= s.verbrauch if offen else 0.
                f *= (klassen.weg(h).kraft_hoch or s.grosse[1]) if offen else s.grosse[0]
            else:
                f *= s.grosse[hoch]
        return f, hoch, offen

    def schlagen(self, h, s):
        """Ein Schlag im Kampf: Ab der ersten Marke trägt er die Eigenart des Weges."""
        lage, w, jetzt = self.marken(s, self.voll(h).stand), klassen.weg(h), self.w.heute
        eigen = w.schlagmacht or w.schlagheilung or w.schlaghieb
        if not lage or not eigen:
            return
        weite, wert = eigen[0], eigen[lage-3]
        self.ereignis(h, "schlagtakt", wert=lage, r=weite)
        if w.schlagmacht:
            for p in self.gefaehrten(h, h, weite):
                l = self.gestalt(p)
                if l.macht_bis>jetzt+.4 and l.macht>wert:   # Eine stärkere Wirkung bleibt, wie sie ist.
                    continue
                l.macht, l.macht_bis = wert, max(l.macht_bis if l.macht==wert else 0., jetzt+w.schlagmacht[1])
                if p is not h:
                    self.melden(p)
            self.melden(h)
        elif w.schlagheilung:
            for p in self.gefaehrten(h, h, weite):
                k = h.id, p.id
                if p.hp>=LEBEN:
                    self.trostrest.pop(k, None)
                    continue
                menge = self.trostrest.get(k, 0.)+LEBEN*wert
                self.trostrest[k] = menge-int(menge+1e-6)
                self.troesten(h, p, int(menge+1e-6))
        else:
            feld = self.feld(h)
            for x in list(self.im_kreis(feld, h, (h.x, h.z), weite)):
                if x.id in feld.menge:
                    feld.treffen(h, x, self.schaden(h, x, max(1, round(wert*KRAFT*klassen.TIERBISS))))

    def nachhallen(self, h, q, ort, faktor):
        """Reiht die Nachhalle einer großen Kunst ein. Ohne `ort` laufen sie mit der Figur."""
        if not q.hall:
            return
        beginn, r, kraft = q.hall
        for n in range(1, self.anschlagen(h)+1):
            self.spaet.append((self.w.heute+beginn+klassen.HALL["nach"]*n, h.id, q, ort,
                               kraft*faktor*klassen.HALL["kraft"]*klassen.weg(h).hallkraft, r, True, False, 0))

    def verhallen(self, h, q, ort, kraft, r):
        """Ein Nachhall ertönt: Er trifft noch einmal und trägt die Eigenart des Weges."""
        feld, w, jetzt, n = self.feld(h), klassen.weg(h), self.w.heute, 0
        self.ereignis(h, "nachhall", ort=ort, r=r)
        for x in list(self.im_kreis(feld, h, ort or (h.x, h.z), r)):
            if x.id not in feld.menge:
                continue
            n += 1
            feld.treffen(h, x, self.schaden(h, x, max(1, round(kraft))))
            if x.id not in feld.menge:
                continue
            b = self.zeichen(x)
            if w.hallschirm:
                self.hassen(h, x, KRAFT*klassen.HALL["hass"])
                feld.locken(h, x)
            if w.laeutert:
                stufen, bis = b.rein.get(h.id, (0, 0.))
                b.rein[h.id] = min(klassen.HALL["stufen"], stufen+1 if bis>jetzt else 1), jetzt+klassen.HALL["laeuterung"]
                self.gegnerstand(h, x)
        if q.schirm:
            self.nachlegen(h, *q.schirm)
        if w.hallschirm and n:
            self.nachlegen(h, w.hallschirm[0]*min(5, n), w.hallschirm[1])
        if w.hallheilung:
            for p in self.gefaehrten(h, h, klassen.HALL["weite"]):
                self.troesten(h, p, LEBEN*w.hallheilung)

    def nachlegen(self, h, anteil, hoechstens):
        """Legt auf den eigenen Schild nach. Ein stärkerer Schild bleibt, wie er ist."""
        l, jetzt, grenze = self.gestalt(h), self.w.heute, LEBEN*hoechstens
        alt = l.schild if l.schild_bis>jetzt else 0
        if alt<grenze:
            l.schild = round(min(grenze, alt+LEBEN*anteil))
            l.schild_bis = max(l.schild_bis, jetzt+klassen.HALL["dauer"])
        self.melden(h)

    def troesten(self, h, p, menge):
        n = self.heilen(p, menge)
        if n:
            self.helfen(h, p, n)
            self.ereignis(h, "heilung", p.id, (p.x, p.z), n)

    def kippen(self, h, lage):
        q, jetzt, feld = klassen.WECHSEL, self.w.heute, self.feld(h)
        if lage>0:
            for p in self.gefaehrten(h, h, q["weite"]):
                l = self.gestalt(p)
                l.macht, l.macht_bis = max(q["macht"], l.macht if l.macht_bis>jetzt else 0.), max(l.macht_bis, jetzt+q["dauer"])
                if p is not h:
                    self.melden(p)
            return
        for x in list(feld.menge.values()):
            if self.zeichen_hass(x) and abstand(h, x)<=q["weite"] and feld.frei(h, x):
                b = self.zeichen(x)
                b.schwaeche, b.schwaeche_bis = max(q["schwaeche"], b.schwaeche if b.schwaeche_bis>jetzt else 0.), max(b.schwaeche_bis, jetzt+q["dauer"])
                self.gegnerstand(h, x)

    def gefaehrten(self, h, um, weite):
        """Lebende aus der eigenen Gruppe im selben Kampffeld, du selbst eingeschlossen."""
        feld = self.feld(h)
        return [p for p in (self.w.held[i] for i in self.trupp(h))
                if p.hp>0 and not p.duel and self.feld(p) is feld and abstand(p, um)<=weite]

    def ansetzen(self, h, kunst, wert, wurf=False):
        """Grundangriff oder Klassenfähigkeit gegen einen Gegner: Klassenkraft, dritter Schlag, Eigenart des Weges. Ein Wurf zählt nicht als Schlag."""
        k, w = klassen.KLASSEN[h.rolle], klassen.weg(h)
        f = w.kraft
        if not (kunst or wurf) and k.schwall!=1.:
            v = self.voll(h)
            v.schwall = (v.schwall+1)%3
            f *= 1. if v.schwall else k.schwall
        if k.stand:
            f *= (self.einsetzen if kunst else self.bewegen)(h, k.stand.hub[int(kunst)])[0]
            self.melden(h)
        return wert if f==1. and not wurf else max(1, round(wert*f))

    def nachlauf(self, h, v, wert, feld):
        """Eine Fähigkeit mit `durch` trifft alles auf ihrer Bahn, mit `faecher` alles vor dir, `langsam` bremst jeden Getroffenen."""
        k = klassen.KLASSEN[h.rolle]
        if "satz" in k.faehigkeit:
            self.nachsetzen(h, v, min(k.faehigkeit["satz"], abstand(h, v)-feld.dick(v)-.8))
        durch, langsam = k.faehigkeit.get("durch"), k.faehigkeit.get("langsam")
        bahn = [v]
        if durch:
            d = abstand(h, v) or 1.
            ende = h.x+(v.x-h.x)/d*k.weite, h.z+(v.z-h.z)/d*k.weite
            bahn += [x for x in feld.menge.values() if x is not v and strecke(x, (h.x, h.z), ende)<=durch+.24+feld.dick(x)*.5
                     and feld.frei(h, x) and feld.gerade(h, x)]
        if "faecher" in k.faehigkeit:
            weite, bogen = k.faehigkeit["faecher"]
            grund = math.atan2(v.z-h.z, v.x-h.x)
            for x in feld.menge.values():
                a = math.atan2(x.z-h.z, x.x-h.x)-grund
                if x is not v and abstand(h, x)<=weite+feld.dick(x) and abs(math.remainder(a, math.tau))<=bogen and feld.frei(h, x) and feld.gerade(h, x):
                    bahn.append(x)
        if "schirm" in k.faehigkeit:
            leben, kraft, dauer = k.faehigkeit["schirm"]
            self.schuetzen(h, round(LEBEN*leben+KRAFT*kraft), dauer)
        self.klingen(h, "faehigkeit")
        def treffen(x, *mehr):
            feld.treffen(h, x, self.schaden(h, x, wert), *mehr)
            if "fest" in k.faehigkeit and x.id in feld.menge and feld.stark(x)<2:
                feld.halten(x, k.faehigkeit["fest"])
            if langsam and x.id in feld.menge:
                b = self.zeichen(x)
                b.langsam_bis = max(b.langsam_bis, self.w.heute+langsam)
                self.gegnerstand(h, x)
        return bahn, treffen

    # ---- Wahl
    def waehlen(self, h, d):
        nr = zahl(d.get("weg"), 1, len(klassen.KLASSEN[h.rolle].wege))
        k = self.w.kampf
        pruefe(h.stufe>=klassen.AB_STUFE, f"Einen Weg wählst du ab Stufe {klassen.AB_STUFE}.")
        pruefe(math.dist(START, (h.x, h.z))<=LEHRPLATZ and h.hp>0, "Einen Weg wählst du bei deinem Ausbilder am Feuer der Zuflucht.")
        pruefe(not h.duel and h.id not in k.anlauf and self.w.heute>=max(h.bereit, self.voll(h).kampf_bis), "Erst nach dem Kampf.")
        pruefe(nr!=h.weg, "Diesen Weg gehst du schon.")
        alt = h.weg
        name = klassen.KLASSEN[h.rolle].wege[nr-1].name
        antwort = f"Du gehst jetzt den Weg {name}."
        def fertig():
            h.weg = nr
            self.loeschen(h.id)
            v = self.voll(h)
            # Der Wechsel lädt nichts auf: Laufende Pausen bleiben, jede Rollenkunst wartet mindestens drei Sekunden.
            v.rolle = [max(z, self.w.heute+3.) for z in v.rolle]
            self.zeigen(h)
        with Buchung(self.w) as b:
            b.held(h.id).weg = nr
            b.erledigt.append(fertig)
            beleg = b.beleg(h.id, "wegWaehlen", dict(alt=alt, neu=nr), {}, nr=d["nr"])
            self.w.buch.quittieren(beleg, [(h.id, d, antwort)], {})
        return antwort

    # ---- Rechnung
    def schaden(self, h, v, wert, grundangriff=False):
        """Was ein Treffer dieser Figur an diesem Gegner wirklich anrichtet."""
        w, jetzt = klassen.weg(h), self.w.heute
        f = w.grund if grundangriff else 1.
        if not self.tiere.ohne_waffe:
            f *= waffenkraft(h.zustand[WAFFE])/VOLL
        if grundangriff and self.tiere.allein(h):
            f *= klassen.KLASSEN[h.rolle].gefaehrte.allein
        if w.fernblick:
            d = abstand(h, v)
            f *= 1.2 if d>=7 else .9 if d<3 else 1.
        l = self.lage.get(h.id)
        if l and l.macht_bis>jetzt:
            f *= 1+l.macht
        f *= 1+max((klassen.weg(p).banner for p in (self.w.held[i] for i in self.trupp(h)) if p.hp>0 and abstand(p, h)<=klassen.BANNERWEITE), default=0.)
        b = self.bann.get(v.id)
        if b:
            f *= (1+b.bloesse if b.bloesse_bis>jetzt else 1)*(1+b.spur if b.spur_bis>jetzt else 1)
            if b.nass.get(h.id, 0.)>jetzt:
                f *= 1+w.nass
            stufen, bis = b.rein.get(h.id, (0, 0.))
            if bis>jetzt:
                f *= 1+w.laeutert*stufen
        return wert if f==1. else max(1, round(wert*f))

    def getroffen(self, h, v, wert, grundangriff=False):
        """Nach jedem Treffer: Bedrohung, Spur, gelöste Fessel, Fokus aus Grundangriffen."""
        w, b = klassen.weg(h), self.zeichen(v)
        self.kaempft(h)
        self.hassen(h, v, wert)
        self.tiere.angriff(h, v)
        if not self.tiere.ohne_waffe:
            self.w.haltbarkeit.waffe(h)
        if b.fessel_bis>self.w.heute:
            b.fessel_bis = 0.
            self.feld(h).halten(v, 0.)
        if w.gift and not self.still:
            g, jetzt, q = b.gift.setdefault(h.id, Gift()), self.w.heute, klassen.GIFT
            zeigen = g.stufen<q["stufen"] or g.bis-jetzt<q["dauer"]/2
            g.stufen, g.bis = min(q["stufen"], g.stufen+1), jetzt+q["dauer"]
            if self.offen:
                g.schub_bis = jetzt+q["schubdauer"]
            if zeigen and v.hp:
                self.gegnerstand(h, v)
        if w.spur:
            b.spur, b.spur_bis = max(b.spur if b.spur_bis>self.w.heute else 0., w.spur), self.w.heute+klassen.SPURDAUER
        if grundangriff:
            f = self.voll(h)
            f.fokus = min(klassen.FOKUS, f.fokus+klassen.TREFFERFOKUS+klassen.KLASSEN[h.rolle].trefferfokus)
            self.klingen(h, "treffer" if f.schwall else "dritter")
            if h.weg:
                self.melden(h)

    def leiden(self, f, wert, v=None):
        """Was von einem Schlag bei der Figur ankommt. Schwäche, Beistand, Deckung, dann Schild."""
        jetzt, l = self.w.heute, self.lage.get(f.id)
        self.kaempft(f)
        if l and l.huete_bis>jetzt:
            return 0
        if v is not None and klassen.weg(f).nebel and self.verfehlt(f, v):   # dauerhaftem Schaden weicht niemand aus
            return 0
        faktor = 1.
        b = self.bann.get(v.id) if v is not None else None
        if b and b.schwaeche_bis>jetzt:
            faktor *= 1-b.schwaeche
        if l and l.beistand_bis>jetzt:
            faktor *= 1-l.beistand
        if self.tiere.allein(f):
            faktor *= klassen.KLASSEN[f.rolle].gefaehrte.allein_schutz
        if faktor!=1.:
            wert = round(wert*faktor)
        for i in self.trupp(f):
            s, sl = self.w.held[i], self.lage.get(i)
            if i!=f.id and sl and sl.deckt==f.id and sl.deckt_bis>jetzt and s.hp>0 and abstand(s, f)<=14:
                teil = wert//2
                wert -= teil
                # Der umgelenkte Teil tötet den Beschützer nicht und löst keine weitere Teilung aus.
                kommt = min(s.hp-1, self.schildab(s, round(teil*.7)))
                s.hp -= kommt
                self.w.haltbarkeit.treffer(s, kommt)
                self.w.aenderung.add(i)
                self.ereignis(s, "deckung", f.id, (f.x, f.z), teil)
                break
        rest = self.schildab(f, wert)
        if rest<wert:
            self.klingen(f, "block")
            self.w.haltbarkeit.waffe(f)
        return rest

    # ---- Nebel und Gift
    def verfehlt(self, f, v):
        """Zählt die Schläge mit. True, wenn dieser ins Leere geht."""
        q, l, jetzt = klassen.NEBEL, self.gestalt(f), self.w.heute
        l.vorbei += q["vorbei"][l.nebel_bis>jetzt]
        if l.vorbei<1-1e-9:
            return False
        l.vorbei -= 1
        self.heilen(f, LEBEN*q["heilung"])
        self.klingen(f, "vorbei", deckel=True)
        self.hassen(f, v, KRAFT*q["hass"])
        self.ereignis(f, "vorbei")
        return True

    def vernebeln(self, h, was):
        if klassen.weg(h).nebel:
            l, jetzt = self.gestalt(h), self.w.heute
            if l.nebel_bis<=jetzt:
                self.ereignis(h, "nebel", dauer=klassen.NEBEL[was], r=1.4)
            l.nebel_bis = max(l.nebel_bis, jetzt+klassen.NEBEL[was])

    def vergiften(self, spanne):
        """Gift wirkt je Sekunde und nur, solange die Figur im selben Kampffeld auf den Beinen ist."""
        q, jetzt = klassen.GIFT, self.w.heute
        for i, b in list(self.bann.items()):
            for j, g in list(b.gift.items()):
                h = self.w.held.get(j)
                feld = self.feld(h) if h is not None else None
                v = feld.menge.get(i) if feld else None
                if v is None or h.hp<=0 or h.duel or g.bis<=jetzt or not feld.frei(h, v):
                    b.gift.pop(j, None)
                    continue
                g.takt -= spanne*(q["schub"] if g.schub_bis>jetzt else 1.)
                while g.takt<=1e-8:
                    g.takt += 1
                    g.rest += self.schaden(h, v, 1000)/1000*KRAFT*klassen.TIERBISS*q["kraft"]*g.stufen
                n = int(g.rest+1e-6)
                if n:
                    g.rest -= n
                    self.still = True
                    try:
                        feld.treffen(h, v, n)
                    finally:
                        self.still = False
                    self.ereignis(h, "gift", i, (v.x, v.z), n)

    # ---- Schritte, die eine Kunst mitbringt
    def schreiten(self, h, x, z):
        """Geht gerade auf einen Punkt zu. Die Schritte, wenn der ganze Weg frei ist, sonst bleibt die Figur stehen."""
        von, weg = (h.x, h.z), []
        n = max(1, math.ceil(math.dist(von, (x, z))/.425))
        for k in range(1, n+1):
            q = von[0]+(x-von[0])*k/n, von[1]+(z-von[1])*k/n
            if self.w.beschraenke(h, *q)!=q:
                break
            h.x, h.z = q
            weg.append(q)
        if len(weg)<n or any(p is not h and p.hp>0 and p.id not in self.w.unsichtbar and abstand(p, h)<.7 for p in self.w.held.values()):
            h.x, h.z = von
            return []
        return weg

    def angekommen(self, h, von, weg):
        h.zugang = ((getattr(h, "zugang", None) or [von])+weg)[-52:]
        h.vx = h.vz = 0.
        self.w.uebergabe(h)
        self.w.aenderung.add(h.id)

    def beladen(self, h):
        return self.w.buch.db.execute("SELECT 1 FROM begleitung WHERE held=? AND art IN ('tier','wagen')", (h.id,)).fetchone()

    def nachsetzen(self, h, v, weit):
        """Ein kurzer Satz auf den Gegner zu. Ist kein Platz, bleibt die Figur stehen und sticht trotzdem."""
        if weit<=.1 or self.beladen(h):
            return
        von, d = (h.x, h.z), abstand(h, v)
        weg = self.schreiten(h, h.x+(v.x-h.x)/d*weit, h.z+(v.z-h.z)/d*weit)
        if weg:
            self.angekommen(h, von, weg)

    def springen(self, h, v, feld):
        """Hinter das Ziel, wenn dort Platz ist, sonst davor. Der Weg dorthin muss frei sein, also nie durch Tore, Wände oder ins Wasser."""
        von, d, ab = (h.x, h.z), abstand(h, v), feld.dick(v)+.85
        if d<.05:
            return
        dx, dz = (v.x-h.x)/d, (v.z-h.z)/d
        weg = self.schreiten(h, v.x+dx*ab, v.z+dz*ab) or d>ab+.4 and self.schreiten(h, v.x-dx*ab, v.z-dz*ab)
        if weg:
            self.angekommen(h, von, weg)
            self.ereignis(h, "sprung", v.id, von)

    def schildab(self, f, wert):
        l = self.lage.get(f.id)
        if not l or l.schild<=0 or l.schild_bis<=self.w.heute:
            return wert
        n = min(wert, l.schild)
        l.schild -= n
        self.melden(f)
        return wert-n

    # ---- Bedrohung
    def hassen(self, h, v, menge):
        b = self.zeichen(v)
        b.hass[h.id] = b.hass.get(h.id, 0.)+menge*(HASS_TANK if klassen.rolle(h)==TANK else 1)
        self.vorsprung(b)

    def helfen(self, h, p, menge):
        """Heilung und Schutz: zählen als Beitrag zum Kampf der Person und ziehen Bedrohung auf sich."""
        if menge<=0:
            return
        feld = self.feld(h)
        kampf = [v for v in feld.menge.values() if p.id in self.zeichen_hass(v) and abstand(h, v)<=30]
        if kampf:
            self.kaempft(h)
        for v in kampf:
            self.hassen(h, v, menge*HASS_HEILUNG/len(kampf))
        feld.geholfen(h, p, menge)

    def zeichen_hass(self, v):
        b = self.bann.get(v.id)
        return b.hass if b else ()

    def vorsprung(self, b):
        """Solange ein Ruf wirkt, behält der Rufende einen Vorsprung, sonst dreht der Gegner am Ende sofort um (O172).

        Liefert den Rufenden, wenn der Ruf noch wirkt. Fällt er oder geht er fort, ist der Ruf vorbei."""
        if b.zwang_bis<=self.w.heute:
            return None
        h = self.w.held.get(b.zwang)
        if h is None or h.hp<=0:
            b.zwang_bis = 0.
            return None
        b.hass[h.id] = max(b.hass.get(h.id, 0.), ZWANG_VORSPRUNG*max((n for i, n in b.hass.items() if i!=h.id), default=0.))
        return h

    def ziele(self, v, nah):
        """Reihenfolge, in der ein Gegner seine Ziele prüft. `nah` kommt nach Entfernung sortiert.

        Geht niemand von ihnen einen Weg, bleibt es bei der Entfernung wie bisher."""
        b = self.bann.get(v.id)
        if not b:
            return nah
        rufer = self.vorsprung(b)
        if rufer in nah:
            return sorted(nah, key=lambda f:f is not rufer)
        if not any(f.weg for f in nah):
            return nah
        return sorted(nah, key=lambda f:-b.hass.get(f.id, 0.)*(NAEHER if f.id==b.opfer else 1.))

    def herausfordern(self, h, v):
        b = self.zeichen(v)
        b.hass[h.id] = max(b.hass.get(h.id, 0.), max(b.hass.values(), default=0.)*1.05+1)
        b.zwang, b.zwang_bis, b.opfer = h.id, self.w.heute+ZWANG, h.id
        self.vorsprung(b)
        self.feld(h).locken(h, v)
        self.tiere.binden(h, v, ZWANG, True)
        self.ereignis(h, "herausgefordert", v.id, (v.x, v.z), dauer=ZWANG)
        self.gegnerstand(h, v)

    # ---- Rollenkünste
    def freund(self, h, ziel, weite):
        """Du selbst (0) oder jemand aus deiner Gruppe. Fremden drängt niemand eine Wirkung auf."""
        if ziel in (0, h.id):
            return h
        p = self.w.held.get(ziel)
        pruefe(p is not None and ziel in self.trupp(h) and self.feld(p) is self.feld(h), "Das geht nur bei dir oder deiner Gruppe.")
        pruefe(abstand(h, p)<=weite, p.name+" ist zu weit weg.")
        pruefe(self.feld(h).gerade(h, p), p.name+" ist verdeckt.")
        return p

    def gegner(self, h, ziel, weite):
        feld = self.feld(h)
        v = feld.menge.get(ziel)
        pruefe(v is not None, "Kein Gegner gewählt.")
        pruefe(feld.frei(h, v), "Kein Angriff aus geschütztem Gebiet.")
        pruefe(abstand(h, v)<=weite+.45+feld.dick(v) and feld.gerade(h, v), "Ziel ist zu weit weg oder verdeckt.")
        return v

    def rollenkunst(self, h, d):
        i, ziel = zahl(d.get("platz"), 0, 3), zahl(d.get("ziel"), 0)
        self.bereit(h)
        q, rolle, v, feld = klassen.kuenste(h)[i], klassen.rolle(h), self.voll(h), self.feld(h)
        pruefe(self.w.heute>=v.rolle[i], q.name+" lädt noch.")
        pruefe(v.fokus>=q.fokus, "Zu wenig Fokus.")
        jetzt, w = self.w.heute, klassen.weg(h)
        if i==3:
            retten = getattr(feld, "retten", None)
            pruefe(retten, "Niemand braucht Hilfe beim Aufstehen.")
            return retten(h, ziel, q, rolle==HEILER)
        if q.freund:
            p = self.freund(h, ziel, q.weite)
            pruefe(p.hp>0, p.name+" ist gefallen.")
            pruefe(not p.duel, "Nicht während eines Duells.")
            l = self.gestalt(p)
            if rolle==TANK:
                pruefe(p is not h, "Wähle zuerst einen Gefährten.")
                e = self.gestalt(h)
                e.deckt, e.deckt_bis = p.id, jetzt+6
                self.helfen(h, p, LEBEN*.1)
                self.ereignis(h, "deckt", p.id, (p.x, p.z), dauer=6)
            elif rolle==STUETZE:
                l.beistand, l.beistand_bis = max(q.beistand, l.beistand if l.beistand_bis>jetzt else 0.), max(l.beistand_bis, jetzt+q.dauer)
                if q.fokus2:
                    f = self.voll(p)
                    f.fokus = min(klassen.FOKUS, f.fokus+q.fokus2)
                self.helfen(h, p, LEBEN*.08)
                self.ereignis(h, "beistand", p.id, (p.x, p.z), dauer=q.dauer)
            elif i==0:
                pruefe(p.hp<LEBEN, "Du bist unverletzt." if p is h else p.name+" ist unverletzt.")
                f, hoch = self.bewegen(h, w.rollenhub[0])
                menge = (LEBEN*.2+KRAFT*1.1)*w.heilkraft*f
                n = self.heilen(p, menge)
                self.helfen(h, p, n)
                self.ereignis(h, "heilung", p.id, (p.x, p.z), n)
                if w.nachheilung and self.anschlagen(h, 1):
                    self.nachheilen.append((jetzt+klassen.HALL["nach"], h.id, p.id, menge*w.nachheilung))
                else:
                    self.klingen(h, "heilung")
                if hoch and w.ueberlauf:
                    self.ueberlaufen(h, p, menge*w.ueberlauf)
            elif i==1:
                n = round((LEBEN*.16+KRAFT*.7)*self.bewegen(h, w.rollenhub[1])[0])
                self.schuetzen(p, n, 8.)
                self.klingen(h, "heilung")
                self.helfen(h, p, n*.5)
                self.ereignis(h, "schutzlicht", p.id, (p.x, p.z), n, 8.)
            else:
                reinigen = getattr(feld, "reinigen", None)
                pruefe(reinigen and reinigen(p), "Es gibt nichts zu reinigen.")
                self.helfen(h, p, LEBEN*.1)
                self.ereignis(h, "gereinigt", p.id, (p.x, p.z))
            if p is not h:
                self.melden(p)
        elif rolle==TANK and i==1:
            um = [x for x in feld.menge.values() if self.zeichen_hass(x) and abstand(h, x)<=q.weite+.45+feld.dick(x) and feld.frei(h, x) and feld.gerade(h, x)]
            pruefe(um, "Kein kämpfender Gegner in der Nähe.")
            for x in um:
                self.herausfordern(h, x)
        elif rolle==STUETZE and i==1:
            for p in (self.w.held[j] for j in self.trupp(h)):
                if p.hp>0 and not p.duel and self.feld(p) is feld and abstand(h, p)<=q.weite:
                    l = self.gestalt(p)
                    l.macht, l.macht_bis = max(q.macht, l.macht if l.macht_bis>jetzt else 0.), max(l.macht_bis, jetzt+q.dauer)
                    self.helfen(h, p, LEBEN*.05)
                    if p is not h:
                        self.melden(p)
            self.ereignis(h, "ansporn", dauer=q.dauer, r=q.weite)
        elif i==2:
            um = [b for b in self.bann.values() if b.hass.get(h.id)]
            pruefe(len(self.trupp(h))>1 and um, "Allein greift dich ohnehin jeder Gegner an." if len(self.trupp(h))<2 else "Kein Gegner hat es auf dich abgesehen.")
            for b in um:
                b.hass[h.id] *= .4
            self.ereignis(h, "ruhig")
        else:
            x = self.gegner(h, ziel, q.weite)
            b = self.zeichen(x)
            if rolle==TANK:
                self.herausfordern(h, x)
            elif rolle==STUETZE:
                b.bloesse, b.bloesse_bis = max(q.bloesse, b.bloesse if b.bloesse_bis>jetzt else 0.), jetzt+q.dauer
                b.schwaeche, b.schwaeche_bis = max(q.schwaeche, b.schwaeche if b.schwaeche_bis>jetzt else 0.), jetzt+q.dauer
                self.hassen(h, x, KRAFT*.5)
                feld.locken(h, x)
                self.ereignis(h, "bloesse", x.id, (x.x, x.z), dauer=q.dauer)
            elif i==0:
                pruefe(feld.brechen(x), "Der Gegner holt gerade nicht aus.")
                feld.halten(x, 1.2 if feld.stark(x)>1 else .8)
                self.hassen(h, x, KRAFT)
                self.ereignis(h, "unterbrochen", x.id, (x.x, x.z))
            else:
                self.festhalten(h, x, rolle, feld)
            self.gegnerstand(h, x)
            h.blick = round(math.degrees(math.atan2(h.x-x.x, x.z-h.z)))%360
        if rolle!=HEILER:
            self.bewegen(h, w.rollenhub[i])
        self.verbrauch(h, v.rolle, i, q.fokus, q.pause)
        return q.name+" gewirkt."

    def ueberlaufen(self, h, p, menge):
        """Der am schwersten Verletzte neben dem Ziel bekommt den Überlauf."""
        zweiter = min((x for x in self.gefaehrten(h, p, klassen.UEBERLAUFWEITE) if x is not p and x.hp<LEBEN*.97), key=lambda x:x.hp, default=None)
        if zweiter is not None:
            n = self.heilen(zweiter, menge)
            self.helfen(h, zweiter, n)
            self.ereignis(h, "heilung", zweiter.id, (zweiter.x, zweiter.z), n)

    def festhalten(self, h, x, rolle, feld):
        b, jetzt, stark = self.zeichen(x), self.w.heute, feld.stark(x)
        if rolle==MAGIE:
            pruefe(stark<2, "Auf diesen Gegner wirkt das nicht.")
            feld.brechen(x)
            feld.halten(x, 6.)
            b.fessel_bis = jetzt+6
        else:
            b.langsam_bis = max(b.langsam_bis, jetzt+5)
            if stark<2:
                feld.brechen(x)
                feld.halten(x, .8 if rolle!=klassen.FERN else 1.5 if stark else 2.5)
        self.hassen(h, x, KRAFT*.5)
        feld.locken(h, x)
        self.ereignis(h, "fessel", x.id, (x.x, x.z), dauer=6 if rolle==MAGIE else 5)

    def heilen(self, p, wert):
        n = min(round(wert), LEBEN-p.hp)
        p.hp += n
        self.w.aenderung.add(p.id)
        return n

    def schuetzen(self, p, n, dauer):
        """Schilde stapeln sich nicht; der stärkere gilt."""
        l, jetzt = self.gestalt(p), self.w.heute
        l.schild = max(n, l.schild if l.schild_bis>jetzt else 0)
        l.schild_bis = max(l.schild_bis, jetzt+dauer)

    # ---- Klassenkünste 2 bis 5
    def klassenkunst(self, h, d):
        i, ziel = zahl(d.get("platz"), 2, 5)-2, zahl(d.get("ziel"), 0)
        self.bereit(h)
        q, w, v, feld = klassen.KLASSEN[h.rolle].kuenste[i], klassen.weg(h), self.voll(h), self.feld(h)
        name = klassen.FALLE["name"] if w.falle and i==0 else q.name
        pruefe(self.w.heute>=v.kunst[i], name+" lädt noch.")
        pruefe(v.fokus>=klassen.KUNSTFOKUS[i], "Zu wenig Fokus.")
        jetzt, faktor = self.w.heute, KRAFT*w.kraft*(w.frostkraft if q.frost else 1.)*(w.ruf if q.ruf else 1.)
        s = klassen.KLASSEN[h.rolle].stand
        hub = s.hub[i+2] if s else 0.
        if w.falle and i==0:
            self.auslegen(h, ziel, feld)
        elif q.art=="schutz":
            n = round((LEBEN*q.schutz+KRAFT*.32)*w.schutz*self.einsetzen(h, hub)[0])
            self.schuetzen(h, n, klassen.HUELLE)
            if q.huete:
                self.gestalt(h).huete_bis = jetzt+q.huete
            self.tiere.schuetzen(h, n*(w.tierschild or q.tierschild), klassen.TIERHUELLE)
            if w.rundheilung:
                self.rundheilen(h, *w.rundheilung)
            if w.huellenheilung:
                self.helfen(h, h, self.heilen(h, LEBEN*w.huellenheilung))
            if q.qualm:
                for x in self.im_kreis(feld, h, (h.x, h.z), q.qualm[0]):
                    b = self.zeichen(x)
                    b.langsam_bis = max(b.langsam_bis, jetzt+q.qualm[1])
                    self.gegnerstand(h, x)
            self.vernebeln(h, "huelle")
            self.ereignis(h, "schutz", h.id, wert=n, dauer=klassen.HUELLE)
            self.nachhallen(h, q, None, faktor)
        elif q.tier=="sprung":
            weite = q.wurf or klassen.KLASSEN[h.rolle].weite
            x = self.gegner(h, ziel, max(weite, self.tiere.lehre(h).leine if self.tiere.bei(h) else 0.))
            springt = self.tiere.kann_springen(h, x)
            pruefe(springt or abstand(h, x)<=weite+.45+feld.dick(x), "Ziel ist zu weit weg oder verdeckt.")
            f = q.kraft*faktor*self.einsetzen(h, hub)[0]
            if springt:
                self.tiere.springen(h, x, f)
            else:
                feld.treffen(h, x, self.schaden(h, x, max(1, round(f*q.ohne_tier))))
            self.ereignis(h, "kunst"+str(i+2), ziel, (x.x, x.z), dauer=q.verzug)
        else:
            if q.tier=="ruf":
                t = self.tiere.bei(h)
                pruefe(w.wellenheilung or any(self.im_kreis(feld, h, (t.x, t.z) if t else (h.x, h.z), q.radius)), "Kein Gegner in Reichweite.")
                ort = None
                for x in self.im_kreis(feld, h, (t.x, t.z), klassen.TIERRUFWEITE) if t else ():
                    if self.zeichen_hass(x):      # Ruhende Gegner weckt der Ruf nicht.
                        self.tiere.binden(h, x, klassen.TIERRUF)
            elif q.art=="kreis":
                # Im Kampf hält auch eine Kunst ins Leere den Takt.
                pruefe(q.becken and w.becken or w.hallheilung and self.marken(s, v.stand) or s and s.schlag and v.kampf_bis>jetzt or any(self.im_kreis(feld, h, (h.x, h.z), q.radius)), "Kein Gegner in Reichweite.")
                ort = None
            else:
                x = self.gegner(h, ziel, q.sprung or klassen.KLASSEN[h.rolle].weite)
                ort = (x.x, x.z)
                if q.sprung:
                    pruefe(not self.beladen(h), "Mit Tier oder Wagen geht das nicht.")
                    self.springen(h, x, feld)
                if q.griff and abstand(h, x)>q.griff:
                    t = q.griff/abstand(h, x)
                    ort = h.x+(x.x-h.x)*t, h.z+(x.z-h.z)*t
                h.blick = round(math.degrees(math.atan2(h.x-x.x, x.z-h.z)))%360
            f, hoch, offen = self.einsetzen(h, hub, True)
            weit = q.radius*(s.weite_hoch if hoch else 1.)
            for verzug, kraft, r in q.stoesse or [(q.verzug+n*q.takt, q.kraft, 1.) for n in range(q.wellen)]:
                self.spaet.append((jetzt+verzug, h.id, q, ort, kraft*faktor*f, weit*r, False, offen, ziel if ort else 0))
            self.nachhallen(h, q, ort, faktor)
            if q.becken and w.becken:
                b = klassen.BECKEN
                self.becken[:] = [x for x in self.becken if x["von"]!=h.id]
                self.becken.append(dict(von=h.id, x=h.x, z=h.z, kraft=s.kraft_hoch if hoch else 1., bis=jetzt+b["dauer"], takt=jetzt+1, rest={}))
                self.ereignis(h, "quellbecken", ort=(h.x, h.z), dauer=b["dauer"], r=b["radius"])
            self.ereignis(h, "kunst"+str(i+2), ziel if ort else 0, ort, dauer=q.verzug, r=q.radius)
        self.verbrauch(h, v.kunst, i, klassen.KUNSTFOKUS[i], klassen.KUNSTPAUSE[i])
        return name+" gewirkt."

    def im_kreis(self, feld, h, ort, r):
        for v in list(feld.menge.values()):
            if math.hypot(v.x-ort[0], v.z-ort[1])<=r+.2+feld.dick(v)*.5 and feld.frei(h, v) and feld.gerade(h, v):
                yield v

    def quellen(self, b, h):
        """Ein Quellbecken heilt je Sekunde einen Bruchteil. Reste sammeln sich, bis ein ganzer Punkt voll ist. True, wenn es versiegt ist."""
        jetzt = self.w.heute
        while b["takt"]<=min(jetzt, b["bis"])+1e-8:
            schluss = b["takt"]+1>b["bis"]+1e-8
            b["takt"] += 1
            for p in self.gefaehrten(h, type("Punkt", (), b), klassen.BECKEN["radius"]):
                if p.hp>=LEBEN:
                    b["rest"].pop(p.id, None)
                    continue
                menge = b["rest"].get(p.id, 0.)+LEBEN*klassen.BECKEN["heilung"]*b["kraft"]
                n = round(menge) if schluss else int(menge+1e-6)
                b["rest"][p.id] = menge-n
                if n:
                    n = self.heilen(p, n)
                    self.helfen(h, p, n)
                    self.ereignis(h, "heilung", p.id, (p.x, p.z), n)
        return jetzt>=b["bis"]-1e-8

    def rundheilen(self, h, anteil, weite):
        self.tiere.heilen(h, anteil)
        for p in self.gefaehrten(h, h, weite):
            self.troesten(h, p, LEBEN*anteil)

    def entladen(self, h, q, ort, kraft, r, offen=False, ziel=0):
        self.offen = offen
        try:
            n = self.einschlagen(h, q, ort, kraft, r, ziel)
        finally:
            self.offen = False
        if offen and (n or q.sprung):
            self.vernebeln(h, "offen")
            self.melden(h)

    def einschlagen(self, h, q, ort, kraft, r, ziel):
        """Eine Welle, ein Schlag oder ein Fächer trifft. Zahl der Getroffenen."""
        feld, w, zahl_ = self.feld(h), klassen.weg(h), 0
        haupt = feld.menge.get(ziel) if q.sprung else None
        if haupt is not None:
            ort = haupt.x, haupt.z
        if q.tier=="ruf":
            t = self.tiere.bei(h)
            ort = (t.x, t.z) if t else (h.x, h.z)
            self.ereignis(h, "woge", ort=ort, r=r)
            if w.wellenheilung:
                self.rundheilen(h, *w.wellenheilung)
        if q.art=="pfeile":
            grund = math.atan2(ort[1]-h.z, ort[0]-h.x)
            for a in q.winkel:
                dx, dz = math.cos(grund+a), math.sin(grund+a)
                bahn = []
                for v in list(feld.menge.values()):
                    t = (v.x-h.x)*dx+(v.z-h.z)*dz
                    if 0<t<=q.radius+.45+feld.dick(v) and abs((v.x-h.x)*dz-(v.z-h.z)*dx)<=.45+.24+feld.dick(v)*.5 and feld.frei(h, v) and feld.gerade(h, v):
                        bahn.append((t, v.id, v))
                for _, _, v in sorted(bahn)[:None if q.durch else 1]:
                    if v.id not in feld.menge:   # Fällt der Mühlwächter, verschwinden seine Helfer noch in derselben Bahn.
                        continue
                    feld.treffen(h, v, self.schaden(h, v, round(kraft)))
                    zahl_ += 1
            return zahl_
        if q.stoesse:
            self.ereignis(h, "strudel" if q.sog else "schlag" if q.hall else "woge", ort=ort, r=r)
        for v in list(self.im_kreis(feld, h, ort or (h.x, h.z), r)):
            if v.id not in feld.menge or v is haupt and abstand(h, v)>klassen.STOSSWEITE+feld.dick(v):
                continue
            zahl_ += 1
            feld.treffen(h, v, self.schaden(h, v, round(kraft if haupt is None or v is haupt else kraft*q.neben)))
            if q.stoesse and v.id in feld.menge:
                b = self.zeichen(v)
                if w.nass and q.naesst:
                    b.nass[h.id] = self.w.heute+klassen.NASSDAUER
                b.langsam_bis = max(b.langsam_bis, self.w.heute+q.bremse if q.bremse else 0.)
                if q.stoert and not feld.stark(v):
                    feld.brechen(v)
                    if q.fest:
                        feld.halten(v, q.fest)
                if q.sog and hasattr(feld, "ziehen"):
                    feld.ziehen(v, h)
                self.gegnerstand(h, v)
            if q.frost and v.id in feld.menge:
                b = self.zeichen(v)
                b.langsam_bis = max(b.langsam_bis, self.w.heute+klassen.FROST[1]*w.frostdauer)
                if not feld.stark(v):
                    feld.brechen(v)
                    feld.halten(v, klassen.FROST[0]*w.frostdauer)
                self.gegnerstand(h, v)
        return zahl_

    # ---- Dornfallen
    def auslegen(self, h, ziel, feld):
        f = klassen.FALLE
        if ziel:
            v = self.gegner(h, ziel, f["weite"])
            d = abstand(h, v) or 1.
            t = max(0., d-.6)/d
            x, z = h.x+(v.x-h.x)*t, h.z+(v.z-h.z)*t
        else:
            a = math.radians(h.blick)
            x, z = self.w.beschraenke(h, h.x-math.sin(a)*1.3, h.z+math.cos(a)*1.3)
        pruefe(not self.w.kampf.geschuetzt(type("Punkt", (), dict(x=x, z=z))), "Im Schutzgebiet liegen keine Fallen.")
        eigene = [q for q in self.fallen if q["von"]==h.id]
        for q in eigene[:max(0, len(eigene)-f["hoechstens"]+1)]:
            self.fallen.remove(q)
            self.ereignis(h, "falleWeg", ort=(q["x"], q["z"]))
        self.fallen.append(dict(von=h.id, x=x, z=z, scharf=self.w.heute+f["scharf"], bis=self.w.heute+f["dauer"]))
        self.ereignis(h, "falle", ort=(x, z), dauer=f["dauer"], r=f["radius"])

    def falle_pruefen(self, f, h):
        """True, wenn die Falle weg ist."""
        jetzt, k = self.w.heute, klassen.FALLE
        if jetzt>=f["bis"]:
            return True
        if jetzt<f["scharf"]:
            return False
        feld = self.feld(h)
        for v in list(feld.menge.values()):
            if math.hypot(v.x-f["x"], v.z-f["z"])<=k["radius"]+.45 and feld.frei(h, v):
                feld.treffen(h, v, self.schaden(h, v, round(k["kraft"]*KRAFT)))
                if v.id in feld.menge:
                    b = self.zeichen(v)
                    b.langsam_bis = max(b.langsam_bis, jetzt+k["langsam"])
                    if feld.stark(v)<2:
                        feld.brechen(v)
                        feld.halten(v, k["fest"][1 if feld.stark(v) else 0])
                    self.gegnerstand(h, v)
                self.ereignis(h, "falleZu", v.id, (f["x"], f["z"]))
                return True
        return False

    # ---- Ausweichen
    def warnzeit(self, h):
        """Sekunden bis zum angesagten Schlag an dieser Stelle. Kampffelder ohne Bodenflächen kennen keinen."""
        frage = getattr(self.feld(h), "warnzeit", None)
        return frage(h) if frage else None

    def ausweichen(self, h, d):
        """Ein Satz in eine Richtung. Der Server geht den Weg selbst und hält vor jedem Hindernis und jeder Figur."""
        x, z = mass(d.get("x")), mass(d.get("z"))
        l = math.hypot(x, z)
        pruefe(l>.1, "Richtung fehlt.")
        pruefe(h.hp>0 and not h.duel, "Gerade nicht möglich.")
        pruefe(h.id not in self.w.kampf.anlauf, "Noch nicht bereit.")
        v = self.voll(h)
        pruefe(self.w.heute>=v.schritt, "Noch nicht bereit.")
        pruefe(not self.beladen(h), "Mit Tier oder Wagen geht das nicht.")
        gefahr = self.warnzeit(h)
        von, n = (h.x, h.z), round(klassen.AUSWEICHEN["weite"]/.425)
        andere = [p for p in self.w.held.values() if p is not h and p.hp>0 and p.id not in self.w.unsichtbar and abstand(p, h)<=6]
        weg = []
        for _ in range(n):
            q = h.x+x/l*.425, h.z+z/l*.425
            if self.w.beschraenke(h, *q)!=q or any(math.hypot(p.x-q[0], p.z-q[1])<.7 for p in andere):
                break
            h.x, h.z = q
            weg.append(q)
        pruefe(weg, "Kein Platz.")
        self.angekommen(h, von, weg)
        v.schritt = self.w.heute+klassen.AUSWEICHEN["pause"]
        self.gestalt(h).huete_bis = self.w.heute+klassen.AUSWEICHEN["huete"]
        self.ereignis(h, "ausweichen", ort=von)
        if gefahr is not None:
            s = klassen.KLASSEN[h.rolle].stand
            knapp = gefahr<=klassen.KNAPP
            self.klingen(h, "ausweichen", s.hoch-v.stand if s and knapp else 0., True)
            self.vernebeln(h, "knapp" if knapp else "sonst")
        w, feld = klassen.weg(h), self.feld(h)
        if w.vorstoss and h.getragen&8:
            r = klassen.VORSTOSS["radius"]
            for e in list(feld.menge.values()):
                if strecke(e, von, (h.x, h.z))<=r+.25 and feld.frei(h, e) and feld.gerade(h, e):
                    feld.treffen(h, e, self.schaden(h, e, round(klassen.VORSTOSS["kraft"]*KRAFT)))
        self.melden(h)
        return "Ausgewichen."

    # ---- Takt
    def tick(self, dt):
        jetzt, zuletzt = self.w.heute, self.zuletzt
        self.zuletzt = jetzt
        if self.spaet:
            faellig = sorted((s for s in self.spaet if s[0]<=jetzt+1e-8), key=lambda s:s[0])
            self.spaet = [s for s in self.spaet if s[0]>jetzt+1e-8]
            for _, i, q, ort, kraft, r, hall, offen, ziel in faellig:
                h = self.w.held.get(i)
                if h is not None and h.hp>0 and not h.duel and h.getragen&8:
                    self.verhallen(h, q, ort, kraft, r) if hall else self.entladen(h, q, ort, kraft, r, offen, ziel)
        for f in list(self.fallen):
            h = self.w.held.get(f["von"])
            if h is None or self.falle_pruefen(f, h):
                if f in self.fallen:
                    self.fallen.remove(f)
        for x in [x for x in self.nachheilen if x[0]<=jetzt+1e-8]:
            self.nachheilen.remove(x)
            h, p = self.w.held.get(x[1]), self.w.held.get(x[2])
            if h is not None and p is not None and p in self.gefaehrten(h, p, 1.):
                self.ereignis(h, "nachhall", p.id, (p.x, p.z), r=1.4)
                self.troesten(h, p, x[3])
        self.vergiften(jetzt-zuletzt)
        for h in list(self.w.held.values()):
            s = klassen.KLASSEN[h.rolle].stand
            v = s and s.schlag and self.vorrat.get(h.id)
            if v and v.kampf_bis>jetzt and int(jetzt/s.schlag+1e-6)!=int(zuletzt/s.schlag+1e-6) and h.hp>0 and not h.duel and h.getragen&8:
                self.schlagen(h, s)
        for b in list(self.becken):
            h = self.w.held.get(b["von"])
            if (h is None or self.quellen(b, h)) and b in self.becken:
                self.becken.remove(b)
        self.warnung.tick()
        if jetzt<self.naechste:
            return
        self.naechste = jetzt+5
        da = {i for f in self.felder for i in f.menge}
        self.bann = {i:b for i, b in self.bann.items() if i in da}
        # Wer lange weg ist und alles wieder voll hätte, braucht keinen Eintrag.
        self.vorrat = {i:v for i, v in self.vorrat.items() if i in self.w.held or jetzt-v.seit<60}


def strecke(p, a, b):
    """Abstand eines Punktes von der Strecke a-b."""
    dx, dz = b[0]-a[0], b[1]-a[1]
    t = max(0., min(1., ((p.x-a[0])*dx+(p.z-a[1])*dz)/((dx*dx+dz*dz) or 1.)))
    return math.hypot(p.x-a[0]-dx*t, p.z-a[1]-dz*t)
