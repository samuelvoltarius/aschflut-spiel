"""Private Serverregeln für freiwillige Duelle und gemeinsame Jagd."""
from __future__ import annotations
from dataclasses import dataclass,field
import math,time
from kern import (Held, Halt, pruefe, zahl, abstand, VOLL, WAREN, START, GEGNER_AB, AKTION, auftragsinhalt)
from welt import gib
from beute import Beute
import stufen
from klassen import KLASSEN, weg
from wege import Wege
from haltbarkeit import WAFFE,Haltbarkeit,waffenkraft

@dataclass(frozen=True)
class Art:
    """Was eine Gegnerart ausmacht. Der Schlackenwächter ist die Vorgabe."""
    name:str="Schlackenwächter"
    x:float=0.
    z:float=0.
    hp:int=122
    stufe:int=2
    wucht:int=9
    takt:float=1.9      # Sekunden von Schlag zu Schlag
    radius:float=1.55
    stark:int=0         # 0 gewöhnlich, 1 Elite, 2 Boss
    dick:float=0.       # Zugabe zur Reichweite
    mal:int=1           # Vielfaches von EP und Münzen
    tier:str=""         # Modell im Spiel; alte Programme zeigen den Wächter
    folge:tuple=()      # Reihenfolge der Angriffe als Schlüssel in ANGRIFFE, "" ist der einfache Schlag
    wild:tuple=()       # dasselbe unter halbem Leben
    tempo:float=2.47    # Meter je Sekunde, wie Gratwächter und Leittiere in Weg2.json

@dataclass(frozen=True)
class Angriff:
    """Ein angesagter Angriff aus mehreren Bodenflächen. Jede Fläche ist ein Kreis oder ein Ring und trifft nach ihrer eigenen Zeit.

    wo="alle"   ein Kreis unter jeder Person, die mitkämpft, die nächsten zuerst
    wo="bahn"   Kreise vom Tier zum Ziel und darüber hinaus, einer nach dem anderen
    wo="tier"   um das Tier herum, je Eintrag (innen, außen)
    """
    name:str
    wo:str
    kraft:float         # Vielfaches der Wucht
    zeit:float          # Ansage bis zum ersten Einschlag
    radius:float=2.
    abstand:float=0.    # Zeit von Fläche zu Fläche
    ringe:tuple=()
    zahl:int=5

ANGRIFFE={
    "glutregen":Angriff("Glutregen","alle",1.4,1.5,2.4),
    "panzersturm":Angriff("Panzersturm","bahn",1.6,1.2,1.9,.25,zahl=4),
    "windauge":Angriff("Auge des Windes","tier",1.5,1.9,ringe=((2.8,7.8),)),
    "federfall":Angriff("Federfall","bahn",1.3,1.,1.7,.3,zahl=4),
    "kronenschlag":Angriff("Kronenschlag","tier",1.8,1.7,ringe=((0.,4.2),)),
    "dreiklang":Angriff("Dreiklang","tier",1.3,1.4,abstand=.8,ringe=((0.,2.8),(2.8,5.2),(5.2,7.8))),
    "geweihbahn":Angriff("Geweihbahn","bahn",1.5,1.2,2.,.22,zahl=5),
}

GEWOEHNLICH=Art()
# Die drei Leittiere der Hauptgeschichte (geschichte.py), Plätze wie in Weg2.json. Sie sind auch allein zu schaffen.
LEITTIERE={
    GEGNER_AB+100:Art("Glutpanzer",-126.,-25.,560,4,15,2.3,2.2,2,1.2,3,"glutpanzer",("","","glutregen","","panzersturm"),("glutregen","","panzersturm",""),2.45),
    GEGNER_AB+101:Art("Nebelflügel",126.,-39.,600,4,12,1.8,1.9,2,1.2,3,"nebelfluegel",("","","federfall","","windauge"),("federfall","","windauge",""),2.87),
    GEGNER_AB+102:Art("Kronenhirsch",3.,-177.,720,5,17,2.2,2.4,2,1.4,3,"kronenhirsch",("","","kronenschlag","","geweihbahn"),("dreiklang","","kronenschlag","geweihbahn"),3.09),
}

# Je weitere Person, die gerade mitkämpft: mehr Leben, etwas mehr Wucht. Allein bleibt alles wie in der Tafel.
MEHRLEBEN,MEHRWUCHT,GEZAEHLT=.8,.06,10
KAMPFWEITE=25.      # So nah zählt jemand zum Kampf gegen ein Leittier

# Verfolgung. Leine, Bremse, Geduld, Heimweg und Heilung wie in Spiel/Begegnungen.cs (test_verfolgung vergleicht sie).
LEINE,LEITLEINE=13.33,17.59     # So weit vom Startplatz darf ein Ziel sein.
BREMSE=.442         # Verlangsamte laufen so viel langsamer, schlagen aber gleich oft.
GEDULD,HEIMWEG,HEILUNG=5.8,1.48,.164    # Sekunden ohne Ziel, Tempo zurück, Anteil des Lebens je Sekunde
NACHSETZEN=4.5*1.06 # Weglaufen allein hilft nicht, wie in der Mühle.
SCHLAGWEITE,SCHUSSWEITE=2.4,13. # Schlag aus der Nähe, angesagte Flächen der Leittiere auch aus der Ferne
STECKT=1.5          # Versperren Wasser oder Wände so lange den Weg, schlägt er wie früher bis SCHUSSWEITE zu.
VERIRRT=15.         # Kommt er in dieser Zeit nicht heim, steht er wieder an seinem Platz.

@dataclass
class Feind:
    id:int
    x:float
    z:float
    hp:int=122
    aktion:int=0
    blick:int=0
    stufe:int=2
    rolle:str="krieger"
    beitraege:dict=field(default_factory=dict)
    zurueck:int=0  # Altstand mit Unix-Sekunden. Beim ersten Laden umrechnen.
    runde:int=0
    zurueck_us:int=0
    gegen:int=1    # So viele Kämpfende sind in hp eingerechnet.

    @property
    def art(self):return LEITTIERE.get(self.id,GEWOEHNLICH)
    @property
    def maxhp(self):return round(self.art.hp*(1+MEHRLEBEN*(self.gegen-1)))
    @property
    def wucht(self):return self.art.wucht*(1+MEHRWUCHT*(self.gegen-1))

    def figur(self):
        return dict(id=self.id,name=self.art.name,**({"tier":self.art.tier} if self.art.tier else {}),form="m",art="gegner",rolle=self.rolle,zeug="platte",
                    hp=self.hp,maxhp=self.maxhp,stufe=self.stufe,aktion=AKTION[self.aktion],blick=self.blick,x=self.x,z=self.z)

class Kampf:
    def __init__(self,w,land):
        self.w=w
        self.land=land
        self.forderung={}
        self.zeiten={}
        self.hiebe={}
        self.schlagziel={}
        self.flaechen={}    # Leittier: angesagte Flächen (Einschlag, x, z, innen, radius, Angriff, schon Getroffene)
        self.statt={}       # Gegner: Tier, dem sein angesagter Schlag statt der Figur gilt
        self.zug={}         # Leittier: Nummer des nächsten Angriffs
        self.messen=0.
        self.fall={}
        self.sperre={}
        self.kunstzeit={}
        self.eisen={}
        self.fessel={}
        self.anlauf={}
        self.stau={}        # Gegner: (x, z, Sekunden), so lange kommt er von dieser Stelle nicht fort
        self.weg={}         # Gegner unterwegs: seit wann ohne Ziel, seit wann auf dem Heimweg (sonst 0)
        self.leben=w.buch.grund("gegner",Feind)
        for e in self.leben.values():
            if e.zurueck:
                rest=max(0,min(180,e.zurueck-int(time.time())))
                e.zurueck_us=w.zeit+rest*1_000_000
                e.zurueck=0
        self.platz={i:(a.x,a.z) for i,a in LEITTIERE.items()}    # Startplatz. Nur er zählt für Orte und Schutzgebiete.
        for k,pos in enumerate(((-44.25,19.75),(72.75,12.75),(-96.25,.75),(124.75,-26.25),(-1.25,-12.25))):
            i=GEGNER_AB+k
            self.platz[i]=pos
            if i not in self.leben:
                self.leben[i]=Feind(i,*pos)
        for i,a in LEITTIERE.items():
            if i not in self.leben:self.leben[i]=Feind(i,a.x,a.z,a.hp,stufe=a.stufe)
        # Eine Verfolgung überlebt keinen Neustart: Jeder beginnt an seinem Platz.
        for i,e in self.leben.items():e.x,e.z=self.platz.setdefault(i,(e.x,e.z))
        with self.w.buch.db:self.sichern()
        self.menge={i:m for i,m in self.leben.items() if m.hp>0}
        self.beute=Beute(w,self)
        self.beute.neustart()
        self.naechste=0.
        w.kampf=self
        w.module.append(self)
        self.haltbarkeit=Haltbarkeit(w)
        self.wege=Wege(w,self)
        w.aktionen.update({k:self.tun for k in ("duell","aufgeben","schlag","kunst","heilen","helfen")})

    def abgang(self,h):
        self.beenden(h,"Duell durch Abgang beendet.")
        self.loesen(h,"Duellanfrage durch Abgang erledigt.")
        self.haltbarkeit.abgang(h)
        self.zeiten.pop(h.id,None)
        self.eisen.pop(h.id,None)
        self.anlauf.pop(h.id,None)
        for i,k in list(self.schlagziel.items()):
            if k[1]==h.id:self.schlagziel.pop(i)

    def beitritt(self,h):
        h.bereit=self.sperre.get(h.id,0.)

    def sichern(self):self.w.buch.speichern("gegner",self.leben.values())
    def stand(self,h):
        if h.id in self.kunstzeit or h.id in self.eisen:self.anzeige(h)

    def anzeige(self,h):
        self.w.sag(h,"kunststand",rest=round(max(0.,self.kunstzeit.get(h.id,0.)-self.w.heute),3),
                   deckung=round(max(0.,self.eisen.get(h.id,0.)-self.w.heute),3))

    def abwehr(self,h,wert):
        if self.eisen.pop(h.id,0.)<=self.w.heute:return wert
        if not h.duel and wert:self.haltbarkeit.waffe(h)
        self.anzeige(h)
        self.w.sag(h,"meldung",text="Eisenwacht hat den Treffer abgewehrt.")
        return 0

    def wirkung(self,h,v,kunst,monster):
        # Nur bestätigte Schläge. Beide Beteiligten erhalten das Ereignis auch bei voller Zuschauerliste.
        felder=dict(von=h.id,ziel=v.id,rolle=KLASSEN[h.rolle].nr,
                    variante=int(kunst),x=round(h.x,3),z=round(h.z,3),ex=round(v.x,3),ez=round(v.z,3))
        self.w.sag(h,"wirkung",**felder)
        if not monster:self.w.sag(v,"wirkung",**felder)
        zahl=0
        for p in self.w.held.values():
            if p is h or p is v or abs(p.x-h.x)>20 or abs(p.z-h.z)>20:continue
            if abstand(h,p)>20.:continue
            self.w.sag(p,"wirkung",**felder)
            zahl+=1
            if zahl>=8:break

    def kunst(self,h,v,monster):
        jetzt=self.w.heute
        pruefe(jetzt>=self.kunstzeit.get(h.id,0.),"Die Klassenfähigkeit lädt noch.")
        k=KLASSEN[h.rolle].faehigkeit
        wert=k["schaden"]
        if "fern" in k and abstand(h,v)>=k["fern"][0]:wert+=k["fern"][1]
        if "wacht" in k:self.eisen[h.id]=jetzt+k["wacht"]
        self.kunstzeit[h.id]=jetzt+k["pause"]
        self.anzeige(h)
        return k["name"],wert

    # ---- Kampffeld für wege.py
    def hat(self,h):return True
    def gerade(self,a,b):return self.land.land.gerade(a.x,a.z,b.x,b.z)
    def laufen(self,v,f,weit):
        """Ein Schritt durch die offene Welt, am Hindernis entlang."""
        d=abstand(v,f)
        if d>1e-6:v.x,v.z=self.land.land.gehe(v,v.x+(f.x-v.x)/d*min(weit,d),v.z+(f.z-v.z)/d*min(weit,d))
    def ziehen(self,v,h):
        """Ein Sog holt laufende Gegner bis zu einen Meter heran. Leittiere stehen fest."""
        weit=abstand(v,h)-SCHLAGWEITE-self.dick(v)
        if v.art.stark<2 and weit>0:self.laufen(v,h,min(1.,weit))
    def stark(self,v):return v.art.stark  # 0 gewöhnlich, 1 Elite, 2 Boss
    def dick(self,v):return getattr(v,"art",GEWOEHNLICH).dick  # Zugabe zur Reichweite bei großen Gegnern

    def brechen(self,v):
        """Bricht den angesagten Schlag. False, wenn der Gegner gerade nicht ausholt."""
        schlag=self.schlagziel.pop(v.id,None)
        if schlag and schlag[1] in self.w.held:self.w.sag(self.w.held[schlag[1]],"unterbrochen",quelle=v.id)
        flaechen=self.flaechen.pop(v.id,None)
        if flaechen:
            for f in self.kaempfer(v):self.w.sag(f,"unterbrochen",quelle=v.id)
        return bool(schlag or flaechen)

    def halten(self,v,s):
        """So lange handelt der Gegner nicht; 0 löst ihn wieder."""
        jetzt=self.w.heute
        self.fessel[v.id]=max(self.fessel.get(v.id,0.),jetzt+s) if s else jetzt
        if s:self.hiebe[v.id]=max(self.hiebe.get(v.id,0.),jetzt+s)
        else:self.hiebe[v.id]=min(self.hiebe.get(v.id,0.),jetzt+.5)
        v.aktion=0

    def locken(self,h,v):
        v.beitraege.setdefault(str(h.id),1)

    def geholfen(self,h,p,n):
        """Heilung und Schutz zählen zum Sieg, wenn die Person dort kämpft."""
        if p is h:return
        for m in self.menge.values():
            if str(p.id) in m.beitraege and abstand(h,m)<=18:
                m.beitraege[str(h.id)]=m.beitraege.get(str(h.id),0)+int(n)//2

    def treffen(self,h,v,schaden,anfrage=None,antwort="",grundangriff=False):
        """Ein bestätigter Treffer an einem Gegner. Hier fällt er auch, und zwar genau einmal."""
        if v.id not in self.menge:return
        v.beitraege[str(h.id)]=v.beitraege.get(str(h.id),0)+min(schaden,v.hp)
        v.hp=max(0,v.hp-schaden)
        self.wege.getroffen(h,v,schaden,grundangriff)
        if v.hp or self.menge.pop(v.id,None) is None:return
        v.zurueck_us=self.w.zeit+180_000_000
        v.runde+=1
        self.hiebe.pop(v.id,None)
        self.fessel.pop(v.id,None)
        self.schlagziel.pop(v.id,None)
        self.flaechen.pop(v.id,None)
        self.zug.pop(v.id,None)
        self.weg.pop(v.id,None)
        self.stau.pop(v.id,None)
        self.wege.bann.pop(v.id,None)
        self.fall[v.id]=self.w.heute+1.6
        v.aktion=0
        self.beute.jagd(h,v,anfrage,antwort)

    def figuren(self):
        if not self.fall:return self.menge
        return {**self.menge,**{i:self.leben[i] for i in self.fall}}

    def gefahram(self,o):
        # Leittiere gehören zur Geschichte aller. Neben ihnen entsteht kein Schutzgebiet, auch wenn sie gerade fort sind.
        # Es zählt der Startplatz: Wer einen Gegner weglockt, gewinnt kein Bauland.
        return (any(math.dist(self.platz[i],(o.x,o.z))<16. for i in self.menge)
                or any(math.dist(self.platz[i],(o.x,o.z))<45. for i in LEITTIERE))

    def ortsgrenze(self,o):
        # Ein gewachsener Ort schützt mehr als 20 m. Bis zum Leittier bleiben trotzdem 25 m, wie bei 45 m Abstand zur Mitte.
        return min(math.dist(self.platz[i],(o.x,o.z)) for i in LEITTIERE)-30.

    def geschuetzt(self,h):
        return self.schutz(h.x,h.z)

    def schutz(self,x,z):
        return math.dist(START,(x,z))<=24. or any(math.dist((x,z),(o.x,o.z))<=o.weite+1 for o in self.land.orte.values())

    def frei(self,a,b):
        return not self.geschuetzt(a) and not self.geschuetzt(b)

    def beenden(self,h,t):
        if not h.duel:return
        b=self.w.held.get(h.duel)
        for p in (h,b):
            if p is None:continue
            self.w.sag(p,"duellende",gegen=p.duel)
            p.duel=0
            self.anlauf.pop(p.id,None)
            self.w.ausstehend.pop(p.id,None)
            if self.eisen.pop(p.id,None) is not None:self.anzeige(p)
            self.w.aenderung.add(p.id)
            self.w.sag(p,"meldung",text=t)

    def loesen(self,h,grund=None):
        for ziel,(von,bis) in tuple(self.forderung.items()):
            if h.id not in (ziel,von):continue
            self.forderung.pop(ziel)
            beschluss="zurückgezogen" if von==h.id else "abgelehnt"
            nachricht=grund or f"{h.name} hat die Duellanfrage {beschluss}."
            for ich,andere in ((ziel,von),(von,ziel)):
                p=self.w.held.get(ich)
                if p is None:continue
                self.w.sag(p,"duellende",gegen=andere)
                if grund or ich!=h.id:self.w.sag(p,"meldung",text=nachricht)
            return grund or "Duellanfrage "+beschluss+"."
        return ""

    def erledigt(self):
        for ziel,(von,bis) in tuple(self.forderung.items()):
            a,b=self.w.held.get(von),self.w.held.get(ziel)
            if a is None or b is None:
                self.forderung.pop(ziel)
            elif bis<=self.w.heute:
                self.loesen(a,"Duellanfrage abgelaufen.")
            elif (abstand(a,b)>8. or not self.frei(a,b) or self.w.gruppen.zusammen(a,b)
                  or a.id in self.w.handel or b.id in self.w.handel):
                self.loesen(a,"Duellanfrage wegen der geänderten Situation erledigt.")

    def duell(self,h,d):
        self.erledigt()
        b=self.w.nah(h,d.get("ziel"),8.)
        pruefe(not self.w.gruppen.zusammen(h,b),"Kein Duell innerhalb einer Gruppe.")
        pruefe(not h.duel and not b.duel and self.frei(h,b),"Kein Duell in Wohn- und Schutzgebieten.")
        pruefe(h.id not in self.w.handel and b.id not in self.w.handel,"Zuerst den Tausch beenden.")
        if self.forderung.get(h.id,(0,0))[0]==b.id and self.forderung[h.id][1]>self.w.heute:
            self.forderung.pop(h.id)
            h.duel=b.id;b.duel=h.id
            self.w.aenderung.update((h.id,b.id))
            self.w.sag(b,"meldung",text=h.name+" hat dem Duell zugestimmt.")
            return "Beide haben zugestimmt."
        pruefe(not any(h.id in (k,v[0]) or b.id in (k,v[0]) for k,v in self.forderung.items()),
               "Bereits eine offene Duellanfrage.")
        self.forderung[b.id]=(h.id,self.w.heute+20.)
        self.w.sag(b,"forderung",von=h.id,name=h.name)
        return "Duellanfrage gesendet."

    def tun(self,h,d):
        typ=d["typ"]
        if typ=="duell":return self.duell(h,d)
        if typ=="aufgeben":
            self.erledigt()
            if not h.duel:return self.loesen(h) or "Kein Duell aktiv."
            self.beenden(h,"Duell beendet.")
            return "Duell beendet."
        jetzt=self.w.heute
        pruefe(h.hp>0,"Dafür musst du auf den Beinen sein.")
        pruefe(jetzt>=h.bereit and h.id not in self.anlauf,"Noch nicht bereit.")
        if typ in ("heilen","helfen"):
            p=h if typ=="heilen" else self.w.nah(h,d.get("ziel"),5.)
            pruefe(not p.duel and not h.duel and 0<p.hp<100,"Keine Heilung möglich.")
            pruefe(h.beutel.get("trank",0)>0,"Kein Heiltrank.")
            gab=min(45,100-p.hp)
            gib(h,"trank",-1,0);p.hp+=gab
            h.bereit=jetzt+1.35
            self.sperre[h.id]=h.bereit
            if p is not h:
                for m in self.menge.values():
                    if str(p.id) in m.beitraege and abstand(h,m)<=12:
                        m.beitraege[str(h.id)]=m.beitraege.get(str(h.id),0)+gab//2
            antwort="Heiltrank verbraucht."
            self.w.buchen(h,typ,dict(heilung=gab,ziel=p.id),[h] if p is h else [h,p],d,antwort,self.sichern)
            return antwort
        ziel=zahl(d.get("ziel"))
        feld=self.wege.feld(h)
        monster=ziel in feld.menge
        pruefe(h.getragen&8,"Zuerst die Klassenwaffe anlegen.")
        art=KLASSEN[h.rolle]
        reichweite,schaden,warte,wurf=art.weite,art.schaden,art.pause,()
        if monster:
            v=feld.menge[ziel]
            if typ=="kunst":reichweite+=art.faehigkeit.get("satz",0.)
            elif abstand(h,v)>reichweite+feld.dick(v):
                wurf=weg(h).wurf    # Wer zu weit weg steht, wirft, wenn sein Weg das kann (O137)
                if wurf:reichweite=wurf[0]
            pruefe(not h.duel and feld.frei(h,v),"Kein Angriff aus geschütztem Gebiet oder im Duell.")
        else:
            v=self.w.held.get(ziel)
            pruefe(v and v is not h and v.duel==h.id and h.duel==v.id and self.frei(h,v),"Keine gegenseitige Zustimmung.")
        pruefe(abstand(h,v)<=reichweite+feld.dick(v) and feld.gerade(h,v),
               "Ziel ist zu weit weg oder verdeckt.")
        titel="Angriff"
        if wurf:schaden*=wurf[1]
        if typ=="kunst":titel,schaden=self.kunst(h,v,monster)
        if monster:schaden=self.wege.ansetzen(h,typ=="kunst",schaden,bool(wurf))
        self.wirkung(h,v,typ=="kunst",monster)
        # Blickrichtung im gleichen Raum wie der Bewegungsvektor des Unity-Clients.
        blick=round(math.degrees(math.atan2(h.x-v.x,v.z-h.z)))%360
        h.blick=blick
        h.bereit=jetzt+warte
        self.sperre[h.id]=h.bereit
        self.zeiten[h.id]=jetzt+min(.68,warte)
        h.aktion=2
        dauer=art.ansatz
        antwort=titel+" angesetzt."
        self.anlauf[h.id]=(jetzt+dauer,v.id,monster,titel,schaden,reichweite,dict(d),blick)
        self.w.ausstehend[h.id]=(h.nr,auftragsinhalt(d),antwort)
        return antwort

    @staticmethod
    def stufe(xp):
        return stufen.stufe(xp)

    def aufloesen(self,h,folge):
        jetzt=self.w.heute
        _,ziel,monster,titel,schaden,reichweite,anfrage,blick=folge
        self.w.ausstehend.pop(h.id,None)
        feld=self.wege.feld(h)
        v=feld.menge.get(ziel) if monster else self.w.held.get(ziel)
        if not v or not feld.frei(h,v) or (monster and h.duel) or not h.getragen&8:return
        if not monster and (h.duel!=ziel or v.duel!=h.id):return
        if abstand(h,v)>reichweite+feld.dick(v) or not feld.gerade(h,v):
            self.w.sag(h,"meldung",text="Ziel ist ausgewichen oder in Deckung.")
            return
        k=KLASSEN[h.rolle].faehigkeit
        if titel==k["name"] and "fessel" in k:
            if monster:
                if not feld.stark(v):    # Eliten und Bosse lähmt sie nicht, wie der Frostkreis im Spiel (O135)
                    feld.brechen(v)
                    feld.halten(v,k["fessel"])
            else:
                v.bereit=max(v.bereit,jetzt+k["stoeren"])
                self.sperre[v.id]=v.bereit
        if not monster:
            v.hp=max(1,v.hp-self.abwehr(v,round(schaden*waffenkraft(h.zustand[WAFFE])/VOLL)+v.offen()))
            if v.hp==1:self.beenden(h,h.name+" gewinnt das Duell.")
            self.w.aenderung.add(v.id)
            return
        grund=titel=="Angriff"
        if grund or not ("durch" in k or "langsam" in k):
            feld.treffen(h,v,self.wege.schaden(h,v,schaden,grund),anfrage,titel+" angesetzt.",grund)
            return
        bahn,treffen=self.wege.nachlauf(h,v,schaden,feld)
        treffen(v,anfrage,titel+" angesetzt.")
        for x in bahn[1:]:
            if x.id in feld.menge:treffen(x)

    # ---- Leittiere
    def kaempfer(self,e):
        """Wer gegen dieses Tier kämpft und dabei ist. Unbeteiligte trifft kein Angriff."""
        return [h for h in (self.w.held.get(int(i)) for i in e.beitraege) if h is not None and h.hp>0 and not h.duel
                and h.id not in self.w.unsichtbar and abstand(e,h)<=KAMPFWEITE and not self.geschuetzt(h) and self.wege.feld(h) is self]

    def anpassen(self,e):
        """Leben und Wucht folgen der Zahl der Kämpfenden. Der Anteil des Lebens bleibt gleich, Kommen und Gehen bringt nichts."""
        n=max(1,min(GEZAEHLT,len(self.kaempfer(e))))
        if n==e.gegen:return
        teil=e.hp/e.maxhp
        e.gegen=n
        e.hp=max(1,math.ceil(teil*e.maxhp-1e-9))

    def einschlag(self,e,f,wucht):
        n=self.wege.leiden(f,self.abwehr(f,round(wucht)+f.offen()),e)
        f.hp-=n
        self.haltbarkeit.treffer(f,n)
        # Wer Schläge auf sich zieht, trägt zum Sieg bei wie Schaden oder Heilung.
        if str(f.id) in e.beitraege:e.beitraege[str(f.id)]+=round(wucht)
        self.w.aenderung.add(f.id)
        if f.hp<=0:
            self.haltbarkeit.niederlage(f)
            f.hp=70;text=self.land.erwachen(f)
            self.w.uebergabe(f)
            self.w.abbruch(f)
            self.w.sag(f,"meldung",text=text)
            for feind in self.menge.values():feind.beitraege.pop(str(f.id),None)
            self.wege.abgang(f)

    def ansagen(self,e,f,k):
        """Legt die Flächen fest und sagt sie allen an, die mitkämpfen. Ab hier wandert keine mehr mit."""
        a,jetzt=ANGRIFFE[k],self.w.heute
        leute=sorted(self.kaempfer(e),key=lambda h:(h is not f,abstand(e,h)))
        if a.wo=="alle":orte=[(h.x,h.z,0.,a.radius) for h in leute[:a.zahl]]
        elif a.wo=="tier":orte=[(e.x,e.z,*ring) for ring in a.ringe]
        else:
            d=max(.1,math.dist((e.x,e.z),(f.x,f.z)))
            schritt=max(a.radius*1.3,(d+a.radius)/a.zahl)
            orte=[(e.x+(f.x-e.x)/d*schritt*(n+1),e.z+(f.z-e.z)/d*schritt*(n+1),0.,a.radius) for n in range(a.zahl)]
        getroffen=set()  # Ein Angriff trifft jede Person höchstens einmal.
        self.flaechen[e.id]=[(jetzt+a.zeit+a.abstand*n,*o,a,getroffen) for n,o in enumerate(orte)]
        for h in leute:
            # Alte Programme zeigen je Gegner nur eine Fläche: Die gefährlichste kommt deshalb zuerst.
            def naehe(n):
                x,z,innen,aussen=orte[n]
                d=math.dist((h.x,h.z),(x,z))
                return max(innen-d,d-aussen,0.),d,n
            for n in sorted(range(len(orte)),key=naehe):
                x,z,innen,aussen=orte[n]
                self.w.sag(h,"warnung",quelle=e.id,takt=self.w.takt,x=round(x,2),z=round(z,2),radius=aussen,dauer=round(a.zeit+a.abstand*n,2),
                           nr=n,innen=innen,name=a.name)
        return a.zeit+a.abstand*(len(orte)-1)

    def einschlaege(self,e):
        jetzt=self.w.heute
        offen=[]
        for s in self.flaechen.pop(e.id):
            if jetzt<s[0]:
                offen.append(s)
                continue
            _,x,z,innen,aussen,a,getroffen=s
            for f in self.kaempfer(e):
                tier=self.wege.tiere.bei(f)
                if tier and tier.id not in getroffen and innen<=math.dist((tier.x,tier.z),(x,z))<=aussen and self.land.land.gerade(e.x,e.z,tier.x,tier.z):
                    getroffen.add(tier.id)
                    self.wege.tiere.leiden(tier,e.wucht*a.kraft,e)
                if f.id in getroffen or not innen<=math.dist((f.x,f.z),(x,z))<=aussen or not self.land.land.gerade(e.x,e.z,f.x,f.z):continue
                getroffen.add(f.id)
                self.einschlag(e,f,e.wucht*a.kraft)
        if offen:self.flaechen[e.id]=offen

    def droht(self,x,z,vor):
        """Schlägt hier in den nächsten `vor` Sekunden eine angesagte Fläche ein?"""
        bis=self.w.heute+vor
        return any(s[0]<=bis and s[3]-.4<=math.dist((x,z),s[1:3])<=s[4]+.4 for q in self.flaechen.values() for s in q)

    def warnzeit(self,h):
        """Sekunden, bis hier ein angesagter Schlag diese Figur trifft; None ohne Gefahr."""
        rest=[s[0] for e,q in self.flaechen.items() if e in self.menge and h in self.kaempfer(self.menge[e])
              for s in q if h.id not in s[6] and s[3]<=math.dist((h.x,h.z),s[1:3])<=s[4]]
        rest+=[s[0] for e,s in self.schlagziel.items() if s[1]==h.id and e in self.menge and e not in self.statt
               and math.dist((h.x,h.z),s[2:])<=self.menge[e].art.radius]
        return max(0.,min(rest)-self.w.heute) if rest else None

    def tick(self,dt):
        jetzt=self.w.heute
        if jetzt>=self.messen:
            self.messen=jetzt+1.
            for i in LEITTIERE:
                if i in self.menge:self.anpassen(self.menge[i])
        for i in list(self.fall):
            if jetzt>=self.fall[i]:del self.fall[i]
        if self.forderung:self.erledigt()
        if jetzt>=self.naechste:
            self.sperre={i:z for i,z in self.sperre.items() if z>jetzt}
            self.kunstzeit={i:z for i,z in self.kunstzeit.items() if z>jetzt}
            self.eisen={i:z for i,z in self.eisen.items() if z>jetzt}
            self.naechste=jetzt+4.
        # Der Viersekundentakt für Sitzungsdaten darf die Wiederkehr nicht verschieben.
        for e in self.leben.values():
            if e.hp==0 and self.w.zeit>=e.zurueck_us and not self.schutz(*self.platz[e.id]):
                e.x,e.z=self.platz[e.id]
                self.fall.pop(e.id,None)
                e.gegen=1
                e.hp=e.maxhp;e.zurueck_us=0;e.aktion=0;e.beitraege.clear()
                self.menge[e.id]=e
        for i in list(self.zeiten):
            h=self.w.held.get(i)
            if h is None or jetzt>=self.zeiten[i]:
                if h and h.aktion==2:h.aktion=0
                del self.zeiten[i]
            else:h.aktion=2
        for h in self.w.held.values():
            if h.duel:
                f=self.w.held.get(h.duel)
                if not f or abstand(h,f)>30 or not self.frei(h,f):
                    self.beenden(h,"Duell endet an der Gebietsgrenze.")
        for i,k in tuple(self.anlauf.items()):
            # Ein beendetes Duell kann in diesem Takt weitere Ansätze verworfen haben.
            if i not in self.anlauf:continue
            h=self.w.held.get(i)
            if h is None:
                self.anlauf.pop(i)
                continue
            h.blick=k[-1]
            if jetzt+1e-8>=k[0]:
                self.anlauf.pop(i)
                self.aufloesen(h,k)
        for e in self.menge.values():
            schlag=self.schlagziel.get(e.id)
            if schlag and jetzt>=schlag[0]:
                # Der Schlag ist ab Ansatz auf einen Bodenpunkt festgelegt.
                # Ausweichen, Deckung, Abgang und Schutzgrenze unterbrechen den Treffer.
                del self.schlagziel[e.id]
                _,opfer,x,z=schlag
                f=self.w.held.get(opfer)
                tier=self.statt.pop(e.id,None)
                if tier is not None:
                    if f is not None and self.wege.tiere.bei(f) is tier and math.hypot(tier.x-x,tier.z-z)<=e.art.radius:
                        self.wege.tiere.leiden(tier,e.wucht,e)
                        if str(f.id) in e.beitraege:e.beitraege[str(f.id)]+=round(e.wucht)
                elif (f is not None and not f.duel and not self.geschuetzt(f) and not self.geschuetzt(e)
                        and abstand(e,f)<=13. and math.hypot(f.x-x,f.z-z)<=e.art.radius
                        and self.land.land.gerade(e.x,e.z,f.x,f.z)):
                    self.einschlag(e,f,e.wucht)
            if e.id in self.flaechen:self.einschlaege(e)
            if jetzt<self.fessel.get(e.id,0.):
                e.aktion=0
                continue
            self.fessel.pop(e.id,None)
            self.handeln(e,dt)

    # ---- Verfolgen, schlagen, heimkehren
    def opfer(self,e):
        """Wen dieser Gegner verfolgen darf, der Wichtigste zuerst. Die Leine misst vom Startplatz zum Ziel."""
        platz,leine=self.platz[e.id],LEITLEINE if e.art.stark==2 else LEINE
        da=[]
        for i in e.beitraege:
            h=self.w.held.get(int(i))
            if h is None or h.hp<=0 or h.duel or h.id in self.w.unsichtbar or math.dist(platz,(h.x,h.z))>leine+e.art.dick or self.geschuetzt(h):continue
            da.append(h)
        return self.wege.ziele(e,sorted(da,key=lambda h:abstand(e,h)))

    def handeln(self,e,dt):
        jetzt=self.w.heute
        grenze=self.hiebe.get(e.id,0.)
        e.aktion=2 if grenze-jetzt>.55 else 0
        if e.id in self.schlagziel or e.id in self.flaechen:return  # Er holt aus und steht dabei.
        if not e.beitraege and e.id not in self.weg:return           # Niemand hat ihn gereizt.
        ziele=self.opfer(e)
        sicht=self.land.land.gerade
        f=next((h for h in ziele if sicht(e.x,e.z,h.x,h.z)),None)
        seit,heim=self.weg.get(e.id,(jetzt,0.))
        if f is None and (heim or not ziele or jetzt-seit>=GEDULD):
            self.heimkehren(e,dt,heim or jetzt)
            return
        if e.id not in self.weg:grenze=self.hiebe[e.id]=max(grenze,jetzt)  # Ab hier zählt, wie lange er schon herankommen will.
        self.weg[e.id]=(jetzt if f is not None else seit,0.)
        verdeckt=f is None
        if verdeckt:f=ziele[0]
        tier=None if verdeckt else self.wege.tiere.vertreter(f,e)
        ort=tier or f
        weit=abstand(e,ort)
        reicht=SCHLAGWEITE+e.art.dick
        b=self.wege.bann.get(e.id)
        if b:
            vorher,b.opfer=b.opfer,f.id
            self.wege.warnung.pruefen(e,vorher,f,ziele)
        nah=weit<=reicht or weit<=SCHUSSWEITE and self.stau.get(e.id,(0,0,0.))[2]>=STECKT
        if jetzt>=grenze and not verdeckt and self.angreifen(e,f,tier,ort,nah,weit<=SCHUSSWEITE,jetzt-grenze):return
        if weit<=reicht and not verdeckt:
            if e.aktion==0:self.blicken(e,ort.x,ort.z)
            self.stau.pop(e.id,None)
            return
        langsam=b is not None and b.langsam_bis>jetzt
        tempo=max(e.art.tempo,NACHSETZEN) if weit>reicht+.3 else e.art.tempo
        self.schreiten(e,ort.x,ort.z,min(tempo*(BREMSE if langsam else 1)*dt,weit if verdeckt else weit-reicht+.2))
        x,z,stau=self.stau.get(e.id,(e.x,e.z,0.))
        self.stau[e.id]=(x,z,stau+dt) if math.dist((x,z),(e.x,e.z))<.5 else (e.x,e.z,0.)

    def angreifen(self,e,f,tier,ort,nah,fern,wartet):
        """Beginnt den nächsten Schlag oder Angriff. False, wenn er dafür erst näher heran muss."""
        jetzt=self.w.heute
        folge=e.art.wild if 2*e.hp<=e.maxhp else e.art.folge
        zug=self.zug.get(e.id,-1)+1
        k=folge[zug%len(folge)] if folge else ""
        if not k and not nah and folge and fern and wartet>=e.art.takt:
            # Er kommt nicht heran: Der Schlag fällt aus, der nächste angesagte Angriff folgt.
            while not folge[zug%len(folge)]:zug+=1
            k=folge[zug%len(folge)]
        if not (fern if k else nah):return False
        self.blicken(e,ort.x,ort.z)
        e.aktion=2
        if folge:self.zug[e.id]=zug
        # Verlangsamen bremst wie im Spiel nur das Laufen, nicht die Hiebe.
        self.hiebe[e.id]=jetzt+e.art.takt
        if k:
            # Nach dem letzten Einschlag bleibt Zeit zum Zuschlagen.
            self.hiebe[e.id]=jetzt+max(e.art.takt,self.ansagen(e,f,k)+.9)
            return True
        self.schlagziel[e.id]=(jetzt+.8,f.id,ort.x,ort.z)
        self.statt.pop(e.id,None)
        if tier:self.statt[e.id]=tier
        self.w.sag(f,"warnung",quelle=e.id,takt=self.w.takt,x=ort.x,z=ort.z,radius=e.art.radius,dauer=.80)
        return True

    @staticmethod
    def blicken(e,x,z):
        e.blick=round(math.degrees(math.atan2(x-e.x,e.z-z)))%360

    def schreiten(self,e,x,z,weit):
        """Ein Schritt am Hindernis entlang, nie in ein Schutzgebiet. True, wenn er vorankam."""
        d=math.dist((e.x,e.z),(x,z))
        if weit<=1e-6 or d<=1e-6:return False
        a,b=(x-e.x)/d,(z-e.z)/d
        von=e.x,e.z
        ziel=self.land.land.gehe(e,e.x+a*weit,e.z+b*weit)
        if math.dist(von,ziel)<weit*.42:
            # Ausweichschritt wie im Spiel: fast quer, je Gegner immer zur selben Seite.
            w=(1 if e.id%2 else -1)*math.pi*.48
            c,s=math.cos(w),math.sin(w)
            ziel=self.land.land.gehe(e,e.x+(a*c-b*s)*weit,e.z+(a*s+b*c)*weit)
        if ziel==von or self.schutz(*ziel) and not self.schutz(*von):return False
        self.blicken(e,*ziel)
        e.x,e.z=ziel
        e.aktion=1
        return True

    def heimkehren(self,e,dt,seit):
        """Zurück an den Startplatz. Unterwegs und dort heilt er; erst ganz gesund vergisst er, wer ihn verletzt hat."""
        x,z=self.platz[e.id]
        self.weg[e.id]=(seit,seit)
        self.stau.pop(e.id,None)
        self.zug.pop(e.id,None)
        e.hp=min(e.maxhp,e.hp+max(1,math.ceil(e.maxhp*HEILUNG*dt)))
        weit=math.dist((e.x,e.z),(x,z))
        if weit>.14:
            b=self.wege.bann.get(e.id)
            langsam=b is not None and b.langsam_bis>self.w.heute
            if self.w.heute-seit>=VERIRRT:e.x,e.z=x,z
            else:self.schreiten(e,x,z,min(weit,e.art.tempo*HEIMWEG*(BREMSE if langsam else 1)*dt))
        elif e.hp>=e.maxhp:
            self.weg.pop(e.id)
            e.beitraege.clear()
            self.wege.bann.pop(e.id,None)
            e.aktion=0
