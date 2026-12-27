"""Besitz und Wohnungsbau mit belegten Grundstücken, Betten und Arbeitsplätzen."""
from __future__ import annotations
from dataclasses import dataclass,field,replace
import math
from kern import (Held, Halt, pruefe, zahl, abstand, ladung, START, WAREN, NPC_AB, AKTION, TAG_US, TRAGLAST)
from welt import ware
from karte import Land
from namen import aehnlich, zulaessig
from gasthaeuser import Gasthausregel
from ortsregeln import DIENSTE, EINWOHNER, Ortsregeln, einwohner

BAUTEN={"haus":"Wohnhaus","brunnen":"Brunnen","markt":"Marktstand","werkstatt":"Werkstatt","hof":"Ackerhof",
        "backhaus":"Backhaus","gasthaus":"Gasthaus","wachhaus":"Wachhaus","heilhaus":"Heilhaus","heim":"Eigenes Haus",
        "imkerei":"Imkerei","gerberei":"Gerberei"}
ORTSNAME=("Siedlung","Dorf","Markt","Stadt")
TAG=TAG_US/1_000_000
BAUZEIT=20.
RAEUMFRIST=5.  # So lange darf jemand noch selbst aus dem fertigen Bau treten.
# Holz, Stein und Entgelt. Für die kurze Spielprobe unterfüttert ein Hof zwei Beschäftigte.
KOSTEN={"haus":(2,0,10),"brunnen":(1,2,6),"werkstatt":(3,1,6),"markt":(2,0,6),"hof":(2,0,4),
        "backhaus":(3,2,6),"gasthaus":(4,2,8),"wachhaus":(3,3,6),"heilhaus":(3,1,6),"heim":(4,2,10),
        "imkerei":(3,0,5),"gerberei":(3,1,6)}
BERUF={"Schmiedin":"schmied","Tischler":"tischler","Bäuerin":"feld","Müller":"mueller","Händlerin":"handel","Buchhalter":"schreiber",
       "Bäckerin":"baecker","Müllergeselle":"mueller","Wirtin":"wirt","Koch":"koch","Wächterin":"wache","Wächter":"wache",
       "Heilkundige":"heiler","Alchemist":"alchemist","Imkerin":"imker","Kerzenzieher":"imker","Gerberin":"gerber","Schuhmacher":"gerber"}
ARBEIT={"werkstatt":["Schmiedin","Tischler"],"markt":["Händlerin","Buchhalter"],"hof":["Bäuerin","Müller"],
        "backhaus":["Bäckerin","Müllergeselle"],"gasthaus":["Wirtin","Koch"],"wachhaus":["Wächterin","Wächter"],"heilhaus":["Heilkundige","Alchemist"],
        "imkerei":["Imkerin","Kerzenzieher"],"gerberei":["Gerberin","Schuhmacher"]}
VORNAMEN={"w":("Ada","Iva","Devi","Lis","Ri","Sil","Mara","Enna","Tove","Jorid","Hedda","Wiebke","Alma","Runa"),
          "m":("Tam","Ruun","Io","Bero","Len","Veit","Arne","Joris","Kasper","Till","Osk","Hanno","Emil","Falk")}


@dataclass
class Ort:
    id:int
    name:str
    leitung:int
    x:float
    z:float
    gruppe:list
    plaetze:list
    kasse:dict=field(default_factory=lambda:dict(holz=0,stein=0,korn=0,gold=0,fell=0))
    bauten:list=field(default_factory=list)
    bewohner:list=field(default_factory=list)
    baustelle:dict=field(default_factory=dict)
    stufe:int=0
    gut:int=0
    schlecht:int=0
    tag:int=0
    sek:float=0.
    warten:float=0.
    zug:dict=field(default_factory=dict)
    gesuch:dict=field(default_factory=dict)
    lohn:int=0
    verbraucht:dict=field(default_factory=lambda:dict(holz=0,stein=0,korn=0,fell=0))
    notiz:str="Zuerst Brunnen und einen Betrieb errichten."
    gestoppt:list=field(default_factory=list)  # Gestoppte Bauarten. Bewohner bauen sie erst nach dem nächsten eigenen Auftrag wieder selbst.
    lager:bool=False    # Neue Gründungen beginnen als Lager. Orte von früher sind schon Siedlungen.
    rechte:dict=field(default_factory=dict)   # Figur (als Text) -> Rang, ohne Eintrag „bewohner“
    gesehen:dict=field(default_factory=dict)  # Figur (als Text) -> Weltzeit der letzten Anwesenheit
    wechsel:dict=field(default_factory=dict)  # Angekündigter Leitungswechsel
    wunsch:dict=field(default_factory=dict)
    sucht:str=""
    weite:float=19.
    erweitert:int=0
    zeit:int|None=None  # Letzter abgeschlossener Simulationsschritt in Weltmikrosekunden.

    kammer:dict=field(default_factory=dict)  # Honig, Wachs, Leder: Das stellen die Bewohner her und brauchen es selbst.

    def __post_init__(self):
        # Orte von früher kannten noch keine Häute.
        self.kasse.setdefault("fell",0)
        self.verbraucht.setdefault("fell",0)

    def zahl(self,k):
        return sum(1 for b in self.bauten if b["bau"]==k)

    def betten(self):
        return [b["platz"]*10+i for b in self.bauten if b["bau"]=="haus" for i in range(1,2*b.get("stufe",1)+1)]

    def stellen(self):
        return [(b["platz"]*10+i,j) for b in self.bauten for i,j in enumerate(ARBEIT.get(b["bau"],())*b.get("stufe",1),1)]

    def frei(self,land):
        besetzt={b["platz"] for b in self.bauten}
        return [p for p in self.plaetze if p["id"] not in besetzt and
                land.fuss(p["x"],p["z"],True) and self.offen(land,p)]

    def offen(self,land,p):
        """Der Weg vom Dorfplatz bis zur Tür ist frei. Äußere Plätze haben Zwischenpunkte."""
        spur=[(self.x,self.z),*p.get("weg",()),p["tuer"]]
        return all(land.gerade(*a,*b) for a,b in zip(spur,spur[1:]))

    def platz(self,nummer):
        return self.plaetze[nummer-1]

    def naechster(self,land):
        betten=set(self.betten())-{b["bett"] for b in self.bewohner}
        arbeit={j["job"] for j in self.bewohner}
        for nummer,job in sorted(self.stellen(),key=lambda s:s[1]!=self.sucht):
            if nummer not in arbeit and self.offen(land,self.platz(nummer//10)):
                return min(betten,default=0),nummer,job
        return 0,0,""

    def anzeige(self):
        b=self.baustelle
        grad="Lager" if self.lager else ORTSNAME[self.stufe]
        return dict(typ="siedlung",ort=self.id,name=self.name,grad=grad,leitung=self.leitung,
                bewohner=len(self.bewohner),betten=len(self.betten()),**self.kasse,
                arbeit=BAUTEN[b["bau"]] if b else "",prozent=min(100,int(100*b["fort"]/BAUZEIT)) if b else 0,
                hinweis=self.notiz,x=self.x,z=self.z,bauten=[BAUTEN[a["bau"]] for a in self.bauten],
                plaetze=[dict(bau=a["bau"],id=a["platz"],x=self.platz(a["platz"])["x"],
                              z=self.platz(a["platz"])["z"],
                              **{k:a[k] for k in ("held","stufe","stil") if k in a},
                              **{k:self.platz(a["platz"])[k] for k in ("winkel","boden")
                                 if k in self.platz(a["platz"])}) for a in self.bauten])


@dataclass
class Mensch:
    id:int
    name:str
    x:float
    z:float
    form:str
    aktion:int=0
    blick:int=0
    stufe:int=1
    rolle:str="krieger"
    hp:int=100
    beruf:str=""

    def figur(self):
        return dict(id=self.id,name=self.name,x=self.x,z=self.z,form=self.form,art="bewohner",rolle=self.rolle,beruf=self.beruf,
                    aktion=AKTION[self.aktion],blick=self.blick,stufe=1,zeug="reise",hp=100,maxhp=100)


class Landrecht(Ortsregeln, Gasthausregel):
    def __init__(self,w):
        self.w=w
        self.land=Land()
        self.nachpruefung={}
        self.boden_ab=0
        w.beschraenke=self.land.gehe
        w.module.append(self)
        self.orte=w.buch.grund("ort",Ort)
        self.einladungen={}
        self.namen={}
        self.auslage=lambda ort:[0]*6
        self.senden=set()
        self.menschen={}
        self.zuletzt={}
        self.wechsel={}
        for o in self.orte.values():
            if o.zeit is None:o.zeit=w.zeit
            for b in o.bauten:
                p=o.platz(b["platz"])
                self.land.haus(p,b["bau"])
            self.personal(o)
        w.aktionen.update({k:self.tun for k in ("gruenden","einladen","beitreten","lagern","bauen","baustopp")})
        self.rechte_an()

    @staticmethod
    def alle_berufe():
        return BERUF

    def abgang(self,h):
        h.unterkunft=self.land.unterkunft(h.x,h.z)
        self.einladungen={k:v for k,v in self.einladungen.items() if h.id not in (k,v[0])}
        self.zuletzt.pop(h.id,None)

    def _rueckweg_frei(self,h):
        # Dieselben Hüllen wie beim Laufen. Das Ziel muss frei sein. Eine
        # anfängliche Überlappung darf sich nur nach außen auflösen.
        radien=self.w._radien()
        eigen=radien.get(h.id,.341)
        andere=[(self.w.held[i].x,self.w.held[i].z,(eigen+r)**2)
                for i,r in radien.items() if i!=h.id]
        felder={}
        for x,z,r2 in andere:
            for i in range(math.floor((x-r2**.5)/4),math.floor((x+r2**.5)/4)+1):
                for j in range(math.floor((z-r2**.5)/4),math.floor((z+r2**.5)/4)+1):
                    felder.setdefault((i,j),[]).append((x,z,r2))
        def frei(*weg):
            # Ein einzelner Punkt braucht nur die Figuren seines Feldes. Am vollen Altar sind das wenige von Hunderten.
            for x,z,r2 in andere if len(weg)>1 else felder.get((math.floor(weg[0][0]/4),math.floor(weg[0][1]/4)),()):
                if (weg[-1][0]-x)**2+(weg[-1][1]-z)**2<r2-1e-10:return False
                for a,b in zip(weg,weg[1:]):
                    dx,dz=b[0]-a[0],b[1]-a[1]
                    u,v=a[0]-x,a[1]-z
                    innen=-(u*dx+v*dz)
                    if innen<=1e-12:continue
                    t=min(1.,innen/(dx*dx+dz*dz))
                    if (u+dx*t)**2+(v+dz*t)**2<r2-1e-10:return False
            return True
        return frei

    def breit(self,h):
        return self.w.buch.db.execute(
            "SELECT 1 FROM begleitung WHERE held=? AND art IN ('tier','wagen') LIMIT 1",(h.id,)
        ).fetchone() is not None

    def beitritt(self,h):
        breit=self.breit(h)
        frei=self._rueckweg_frei(h)
        am_altar=(h.x,h.z)==START
        # Am Altar kommen alle Neuen an. Dort gleich mit Gassen verteilen.
        ziel=self.land.umkreis(START,breit,frei) if am_altar else self.land.rueckkehr(h,breit,frei)
        if ziel==(h.x,h.z):return
        if ziel is None:
            ziel=self.land.umkreis(START,breit,frei)
            pruefe(ziel is not None,"Kein sicherer Rückkehrort. Bitte später erneut versuchen.")
            meldung="Kein sicherer Ausgang am alten Ort. Rückkehr zum Altar."
        elif am_altar:
            meldung="Am Altar ist gerade kein Platz. Du stehst auf dem nächsten freien."
        else:
            meldung="Dein letzter Standort ist verändert. Du stehst jetzt am nahen freien Weg."
        h.x,h.z=ziel
        h.rueckweg=[]
        h.unterkunft=[]
        self.w.sag(h,"meldung",text=meldung)

    def stand(self,h):
        o=self.orte.get(h.ort)
        if o:self.w.sag(h,**self.standort(o))
        self.umgebung(h,True)

    def umgebung(self,h,immer=False):
        nah=tuple(i for i,o in self.orte.items() if abstand(h,o)<=100)
        if immer or self.zuletzt.get(h.id)!=nah:
            self.zuletzt[h.id]=nah
            for i in nah:
                if i!=h.ort:self.w.sag(h,**self.standort(self.orte[i]))

    def figuren(self):
        return self.menschen

    def speichern(self,o):
        self.w.uhr_sichern()
        self.w.buch.speichern("ort",[o])
        self.senden.add(o.id)

    def sichern(self):
        self.w.buch.speichern("ort",self.orte.values())

    def personal(self,o):
        bid=NPC_AB+o.id*1000
        if o.baustelle:
            b=o.baustelle
            self.menschen[bid]=Mensch(bid,"Baumeisterin Edda",b["x"],b["z"],"w",beruf="bau")
        else:
            self.menschen.pop(bid,None)
        stellen=dict(o.stellen())
        for q in o.bewohner+([o.zug] if o.zug else []):
            i=bid+q["job"]
            if i not in self.menschen:
                self.menschen[i]=Mensch(i,q["name"],q["x"],q["z"],q["form"],beruf=BERUF.get(stellen.get(q["job"]),""))

    def reservieren(self,o,bau,auto):
        pruefe(not o.baustelle,"Es wird schon gebaut.")
        pruefe(type(bau) is str and bau in BAUTEN and bau!="heim","Bauplan fehlt.")
        grund=self.baubar(o,bau)
        pruefe(not grund,grund)
        a,b,g=KOSTEN[bau]
        pruefe(o.kasse["holz"]>=a and o.kasse["stein"]>=b and o.kasse["gold"]>=g,
               f"Es fehlen Vorräte für {BAUTEN[bau]}. Bedarf {a} Holz, {b} Stein, {g} Münzen.")
        ziel,stufe=self.bauplatz(o,bau,auto)
        o.kasse["holz"]-=a
        o.kasse["stein"]-=b
        o.kasse["gold"]-=g
        o.baustelle=dict(bau=bau,platz=ziel,fort=0.,x=o.x,z=o.z,auto=auto,
                         reserviert={"holz":a,"stein":b,"gold":g},**({"stufe":stufe} if stufe>1 else {}))
        o.notiz=(("Wohnraummangel. " if bau=="haus" else "Die Bewohner bauen selbst. ") if auto else "")+"Baumeisterin Edda ist unterwegs."
        self.personal(o)

    def name_pruefen(self,name,ausser=0):
        """Beim Tippen, Gründen und Umbenennen dieselbe Prüfung. `ausser` ist der Ort, der umbenannt wird."""
        name=zulaessig(name)
        pruefe(not any(aehnlich(name,o.name) for o in self.orte.values() if o.id!=ausser),"Ein Ort mit diesem oder einem sehr ähnlichen Namen besteht schon.")
        if hasattr(self.w,"verwaltung"):self.w.verwaltung.namen.ort_frei(name,ausser)
        return name

    def umbenennen(self,b,nummer,name):
        """In der Buchung der Verwaltung. Der Ort im Speicher ändert sich erst nach dem Festschreiben."""
        o=self.orte.get(zahl(nummer))
        pruefe(o,"Diesen Ort gibt es nicht.")
        name=self.name_pruefen(name,o.id)
        pruefe(name!=o.name,"Der Ort heißt schon so.")
        self.w.buch.speichern("ort",[replace(o,name=name)])
        self.w.verwaltung.namen.ort_ruhen(o.id,o.name)
        def fertig():
            o.name=name
            self.senden.add(o.id)
        b.erledigt.append(fertig)
        return o.name,name

    def tun(self,h,d):
        typ=d["typ"]
        if typ=="gruenden":
            pruefe(not h.ort,"Bereits Mitglied.")
            name=self.name_pruefen(d.get("name"))
            pruefe(len(self.orte)<128,"Kein Gelände verfügbar.")
            x,z=round(h.x)+.25,round(h.z)+.25
            pruefe(math.dist(START,(x,z))>=32. and self.land.gerade(h.x,h.z,x,z)
                   and all(math.hypot(o.x-x,o.z-z)>o.weite+19 for o in self.orte.values()),
                   "Mehr Abstand zu bestehenden Orten erforderlich.")
            pruefe(h.gold>=4,"Gründungsbeitrag 4 Münzen.")
            jetzt=self.w.heute
            pruefe(jetzt>=self.nachpruefung.get(h.id,0),"Gelände wird noch vermessen. Bitte kurz warten.")
            pruefe(jetzt>=self.boden_ab,"Anderer Bauplatz wird gerade vermessen. Bitte erneut versuchen.")
            self.nachpruefung={i:t for i,t in self.nachpruefung.items() if t>jetzt}
            self.nachpruefung[h.id]=jetzt+1.25
            self.boden_ab=jetzt+.09
            p=self.land.bauplaetze(x,z,h.zugang)
            pruefe(len(p)>=8,"Mehr erreichbarer Baugrund erforderlich.")
            i=max(self.orte,default=0)+1
            o=Ort(i,name,h.id,x,z,[h.id],p,zeit=self.w.zeit,sek=(self.w.zeit%TAG_US)/1_000_000,
                  lager=True,gesehen={str(h.id):self.w.zeit},notiz="Ein Lager. Ab drei Spielern wird daraus eine Siedlung, zu der Bewohner ziehen.")
            h.ort=i
            h.gold-=4;o.kasse["gold"]+=4
            self.orte[i]=o
        elif typ=="beitreten":
            ein=self.einladungen.get(h.id)
            pruefe(ein and not h.ort and ein[2]>self.w.heute and ein[1]==zahl(d.get("ort")),"Einladung ungültig.")
            o=self.orte[ein[1]]
            pruefe(abstand(h,o)<o.weite and len(o.gruppe)<60,"Komme näher oder wähle einen anderen Ort.")
            pruefe(self.rang_von(o,ein[0]) in ("verwalter","leitung") and h.id not in o.gruppe,"Mitgliedschaft nicht verfügbar.")
            self.einladungen.pop(h.id)
            o.gruppe.append(h.id);h.ort=o.id
            self.beigetreten(o,h)
        else:
            o=self.orte.get(h.ort)
            pruefe(o and h.id in o.gruppe and abstand(h,o)<o.weite,"Nicht an der eigenen Siedlung.")
            if typ=="lagern":
                k=d.get("ware")
                n=zahl(d.get("menge"),1,10000)
                pruefe(isinstance(k,str) and k in o.kasse,"Nicht lagerbar.")
                if k=="gold":
                    pruefe(h.gold>=n,"Münzen fehlen.")
                    h.gold-=n
                else:
                    pruefe(h.beutel.get(k,0)>=n,"Ware fehlt.")
                    h.beutel[k]-=n
                o.kasse[k]+=n
                if k=="fell":lohn=self.haeute_bezahlen(h,o,n)
            else:
                pruefe(self.darf(o,h,"verwalter" if typ=="einladen" else "bewohner" if o.baustelle.get("held")==h.id else "bau"),
                       "Nur die Ortsleitung und ihre "+("Verwaltung" if typ=="einladen" else "Bauleute")+" können das.")
                if typ=="einladen":
                    b=self.w.nah(h,d.get("ziel"))
                    pruefe(not b.ort,"Schon Mitglied einer Siedlung.")
                    self.einladungen[b.id]=(h.id,o.id,self.w.heute+60)
                    self.w.sag(b,"einladung",ort=o.id,name=o.name,von=h.id)
                    return "Einladung für 60 Sekunden gültig."
                if typ=="bauen":
                    self.reservieren(o,d.get("bau"),False)
                    if d["bau"] in o.gestoppt:o.gestoppt.remove(d["bau"])
                if typ=="baustopp":
                    pruefe(o.baustelle,"Keine Baustelle.")
                    auftrag=o.baustelle.get("auftrag")
                    von=o.baustelle.get("von",o.leitung)
                    art=o.baustelle["bau"]
                    zurueck=o.baustelle["reserviert"]
                    if art=="heim":
                        # Bezahlt hat die Person selbst, also bekommt sie es zurück.
                        pruefe(o.baustelle["held"]==h.id,"Das ist ein eigenes Haus. Nur wer es baut, kann stoppen.")
                        pruefe(ladung(h.beutel)+sum(WAREN[k]*n for k,n in zurueck.items() if k!="gold")<=TRAGLAST,"Kein Platz in der Tasche.")
                        h.gold+=zurueck["gold"]
                        for k in ("holz","stein"):h.beutel[k]=h.beutel.get(k,0)+zurueck[k]
                    else:
                        for k,n in zurueck.items():o.kasse[k]+=n
                        if (art=="haus" or o.baustelle["auto"]) and art not in o.gestoppt:o.gestoppt.append(art)
                    o.baustelle={}
                    o.warten=0.
                    o.notiz="Bau gestoppt. Material und Münzen sind zurück."
                    self.personal(o)
        antwort=o.name+" aktualisiert."
        bau=o.baustelle.get("bau","")
        vorgang={"lagern":"Eingelagert","bauen":"Bau beauftragt","baustopp":"Bau gestoppt",
                 "gruenden":"Gegründet","beitreten":"Beigetreten"}[typ]
        meldung=f"{o.name} · {vorgang}"
        if typ=="bauen":meldung+=" · "+BAUTEN[bau]
        if typ=="lagern":meldung+=f" · {n} {k}"+(f", {lohn} Münzen erhalten" if k=="fell" and lohn else "")
        def ort_buchen():
            if typ=="bauen":
                # Der Auftrag folgt seiner Leitung. Die Baustelle bleibt am festen Bauplatz.
                self.auftrag(h,o)
            elif typ=="baustopp" and auftrag is not None:
                self.w._loesen(von,"auftrag",auftrag)
            self.speichern(o)
        self.w.buchen(h,typ,dict(ort=o.id,bau=bau,kasse=o.kasse),[h],d,antwort,
                      ort_buchen,meldungen={h.id:meldung})
        return antwort

    def anbauen(self,o,dt):
        b=o.baustelle
        p=o.platz(b["platz"])
        figur=self.menschen[NPC_AB+o.id*1000]
        spur=[*p.get("weg",()),p["tuer"]]
        schritt=b.get("schritt",0)
        if not self.weg(figur,spur[schritt],dt):
            b["x"],b["z"]=figur.x,figur.z
            return
        if schritt<len(spur)-1:
            b["schritt"]=schritt+1
            b["x"],b["z"]=figur.x,figur.z
            return
        b["x"],b["z"]=p["tuer"]
        figur.aktion=3
        figur.blick=p.get("winkel",0)
        b["fort"]=min(BAUZEIT,b["fort"]+dt)
        o.notiz="Edda errichtet "+BAUTEN[b["bau"]]+"."
        if b["fort"]>=BAUZEIT:
            ausbau=b.get("stufe",1)>1
            im_weg=[] if ausbau else [h for h in self.w.held.values() if not self.land.aussen(p,b["bau"],h.x,h.z)]
            if im_weg:
                o.notiz="Ein Spieler steht im Baubereich."
                if not b.get("raeumt"):
                    for h in im_weg:self.w.sag(h,"meldung",text="Hier steht gleich "+BAUTEN[b["bau"]]+". Bitte zur Seite treten.")
                b["raeumt"]=b.get("raeumt",0.)+dt
                if b["raeumt"]<RAEUMFRIST or not self.raeumen(p,b["bau"],im_weg):return
            if ausbau:next(a for a in o.bauten if a["platz"]==b["platz"])["stufe"]=b["stufe"]
            else:o.bauten.append(dict(bau=b["bau"],platz=b["platz"],auto=b["auto"],**{k:b[k] for k in ("held","stufe","stil") if k in b}))
            o.verbraucht["stein"]+=b["reserviert"]["stein"]
            o.verbraucht["holz"]+=b["reserviert"]["holz"]
            o.lohn+=b["reserviert"]["gold"]
            o.notiz=BAUTEN[b["bau"]]+" ist fertig."
            o.baustelle={}
            # Nach der Abnahme ist die Stelle sofort bekannt. Erst bei
            # erfolglosem Versuch prüft Edda wieder im normalen Takt.
            o.warten=4.
            if not im_weg and not ausbau:self.land.haus(p,b["bau"])
            self.personal(o)
            try:
                # Abnahme und Ende der Zuständigkeit sind auch beim Aufholen unteilbar.
                with self.w.buch.db:
                    if b.get("auftrag") is not None:
                        self.w._loesen(b.get("von",o.leitung),"auftrag",b["auftrag"])
                    self.w.buch.sichern(im_weg)
                    self.speichern(o)
            except Exception:
                self.w.gesperrt=True
                raise

    def raeumen(self,p,bau,leute):
        """Stellt das Haus und dabei alle neben die neue Wand. Findet jemand keinen Platz, bleibt alles, wie es war."""
        alt=[(h,h.x,h.z,h.rueckweg) for h in leute]
        self.land.haus(p,bau)
        for h in leute:
            breit=self.breit(h)
            frei=self._rueckweg_frei(h)
            ziel=self.land._neubau((h.x,h.z),p,bau,breit,frei) or self.land.umkreis(p["tuer"],breit,frei,20)
            if ziel is None:
                self.land.abriss(p,bau)
                for q,x,z,weg in alt:q.x,q.z,q.rueckweg=x,z,weg
                return False
            h.x,h.z=ziel
            h.rueckweg=[]
        for h in leute:self.w.sag(h,"meldung",text=BAUTEN[bau]+" ist fertig. Du stehst jetzt daneben.")
        return True

    def weg(self,f,ziel,dt):
        u,v=ziel
        dx,dz=u-f.x,v-f.z
        r=math.hypot(dx,dz)
        if r<.04:
            f.x,f.z=u,v
            f.aktion=0
            return True
        t=min(1.,dt*1.52/r)
        x,z=self.land.gehe(f,f.x+dx*t,f.z+dz*t)
        f.aktion=1 if (x,z)!=(f.x,f.z) else 0
        f.blick=round(math.degrees(math.atan2(dx,-dz)))%360
        f.x,f.z=x,z
        return False

    def sicher(self,o):
        return not any(getattr(m,"gefahram",lambda o:False)(o) for m in self.w.module)

    def rang(self,o):
        """Die Anzeige prüft die gleichen Zustände wie der Tagesabschluss."""
        n=len(o.bewohner)
        e=einwohner(o)
        k=o.kasse["korn"]
        if o.lager:return 0,[f"Noch {3-len(o.gruppe)} Spieler bis zur Siedlung"]
        zugang=sum(1 for q in o.bewohner if o.offen(self.land,o.platz(q["job"]//10)))
        dienste=lambda i:fehlt.extend(BAUTEN[b]+" bauen" for b in DIENSTE[i] if not o.zahl(b) and b!="brunnen")
        fehlt=[]
        if e<EINWOHNER[0]:fehlt.append(f"Noch {EINWOHNER[0]-e} bis zum Dorf • {EINWOHNER[0]} Einwohner nötig")
        if not o.zahl("brunnen"):fehlt.append("Brunnen bauen")
        if not self.sicher(o):fehlt.append("Gefahr im Umland vertreiben")
        if zugang<n:fehlt.append("Arbeitswege wieder öffnen")
        if k<2*n:fehlt.append(f"{2*n-k} Korn für zwei Tage einlagern")
        if fehlt:return 0,fehlt
        if e<EINWOHNER[1]:fehlt.append(f"Noch {EINWOHNER[1]-e} bis zum Markt • {EINWOHNER[1]} Einwohner nötig")
        dienste(1)
        if k<3*n:fehlt.append(f"{3*n-k} Korn für drei Tage einlagern")
        if fehlt:return 1,fehlt
        if e<EINWOHNER[2]:fehlt.append(f"Noch {EINWOHNER[2]-e} bis zur Stadt • {EINWOHNER[2]} Einwohner nötig")
        dienste(2)
        if len(o.stellen())<2:fehlt.append("Mindestens zwei Stellen schaffen")
        if k<4*n:fehlt.append(f"{4*n-k} Korn für vier Tage einlagern")
        return (2 if fehlt else 3),fehlt

    def standort(self,o):
        erreichbarer_rang,fehlt=self.rang(o)
        hoch=erreichbarer_rang>o.stufe
        if hoch:
            fehlt=[f"Versorgung weitere {3-o.gut} Tage sichern"]
        if erreichbarer_rang<o.stufe:
            fehlt.insert(0,f"Abstieg nach {2-o.schlecht} weiteren Mangeltagen möglich")
        belegt=len(o.bewohner)+int(bool(o.zug))
        frei=max(0,len(o.betten())-belegt)
        suchend=int(bool(o.gesuch) and not frei and not o.zug)
        if suchend:
            wem=o.gesuch["name"]+" sucht ein Bett. "
            hinweis=wem+("Haus im Bau." if o.baustelle.get("bau")=="haus" else o.notiz)
        elif o.zug:
            hinweis=o.zug["name"]+" hat ein Bett reserviert."
        elif frei:
            hinweis=o.notiz
        else:
            hinweis="Alle Betten belegt." if o.betten() else "Noch keine Wohnungen."
        netto=int(100*len(o.gruppe)/3) if o.lager else 100 if o.stufe==3 else int(100*o.gut/3) if hoch else 0
        plan={}
        if o.baustelle:
            pos=o.platz(o.baustelle["platz"])
            plan=dict(id=o.baustelle["platz"],bau=o.baustelle["bau"],x=pos["x"],z=pos["z"],
                      winkel=pos.get("winkel",0),boden=pos.get("boden",0),auto=o.baustelle["auto"])
        return dict(**o.anzeige(),weltzeit=self.w.zeit,wetter=self.w.wetter(),baustelle=plan,auslage=self.auslage(o.id),rang="lager" if o.lager else ORTSNAME[o.stufe].lower(),stufe=o.stufe,**self.ortsstand(o),
                    naechsterRang="siedlung" if o.lager else ORTSNAME[o.stufe+1].lower() if o.stufe<3 else "",
                    rangFortschritt=netto,rangFehlt=fehlt,wohnSuchende=suchend,
                    freieBetten=frei,wohnHinweis=hinweis)

    def umzug(self,o,dt):
        q=o.zug
        f=self.menschen[NPC_AB+o.id*1000+q["job"]]
        vorhanden=o.kasse["korn"]>=2*(len(o.bewohner)+1)
        if not vorhanden or not self.sicher(o):
            f.aktion=0
            o.notiz="Zuzug wartet auf sichere Wege und Korn."
            return
        platz=o.platz(q["bett"]//10)
        ankunft=[*platz.get("weg",()),platz["tuer"],self.land.innen(platz),self.land.innen(platz,q["bett"])]
        schritt=q.get("einzug",0)
        ziel=ankunft[schritt]
        if self.weg(f,ziel,dt):
            if schritt<len(ankunft)-1:
                q["einzug"]=schritt+1
                q["x"],q["z"]=f.x,f.z
                return
            q["ziel"]=q["bett"]
            q["x"],q["z"]=ziel
            q["weg"]=0
            o.bewohner.append(q)
            o.notiz=q["name"]+" hat ein Bett bezogen."
            o.zug={}
            with self.w.buch.db:self.speichern(o)
        else:
            q["x"],q["z"]=f.x,f.z

    def bedarf(self,o):
        try:self._bedarf(o)
        except Halt as e:o.notiz=str(e)

    def _bedarf(self,o):
        if o.lager:
            o.notiz=f"Ein Lager. Noch {3-len(o.gruppe)} Spieler, dann wird es eine Siedlung und Bewohner ziehen zu."
            return
        if not o.zahl("brunnen"):
            o.notiz="Ein Brunnen fehlt."
            return
        bett,stelle,beruf=o.naechster(self.land)
        if not stelle:
            o.notiz="Kein weiterer erreichbarer Arbeitsplatz."
            self.wuenschen(o)
            return
        if not self.sicher(o):
            o.notiz="Gefahr vor dem Ort. Wege sichern."
            return
        if o.kasse["korn"]<2*(len(o.bewohner)+1):
            o.notiz="Vorrat für zwei Tage fehlt."
            if self.wunschbau(o)=="hof":self.wuenschen(o)
            return
        if not bett and "haus" not in o.gestoppt:
            # Kein Platz für Wohnungen darf die fehlenden Dienste nicht aufhalten.
            try:self.bauplatz(o,"haus",True)
            except Halt as e:
                o.notiz=str(e)
                self.wuenschen(o)
                return
        if o.wunsch:o.wunsch={}
        j=len(o.bewohner)
        form="w" if stelle%2 else "m"
        namen=VORNAMEN[form]
        da={q["name"].split(" ")[0] for q in o.bewohner}
        reihe=[namen[(j+3*o.id+i)%len(namen)] for i in range(len(namen))]
        person=next((n for n in reihe if n not in da),reihe[0])
        if not bett:
            if o.gesuch.get("job")!=stelle:
                o.gesuch=dict(job=stelle,name=person+" · "+beruf)
                with self.w.buch.db:self.speichern(o)
            if "haus" in o.gestoppt:
                o.notiz="Hausbau gestoppt. Die Ortsleitung gibt ihn mit einem Wohnhaus wieder frei."
                return
            self.reservieren(o,"haus",True)
            return
        # Bewerber kommt von der Sammelstelle und läuft bis zur Unterkunft.
        o.gesuch.clear()
        o.zug=dict(name=person+" · "+beruf,form=form,
                    bett=bett,job=stelle,x=o.x,z=o.z,weg=0)
        if o.sucht==beruf:o.sucht=""
        o.notiz=person+" kommt als "+beruf+"."
        self.personal(o)

    def tag(self,o):
        o.tag+=1
        n=len(o.bewohner)
        ernte=sum(2 for q in o.bewohner if o.tag>1 and
                  any(b["platz"]==q["job"]//10 and b["bau"]=="hof" for b in o.bauten))
        o.kasse["korn"]+=ernte
        ab=min(self.essen(o,n),o.kasse["korn"])
        if ab+self.honig_essen(o,self.essen(o,n)-ab)==self.essen(o,n):self.tagewerk(o)
        o.kasse["korn"]-=ab
        o.verbraucht["korn"]+=ab
        ziel,_=self.rang(o)
        o.gut=o.gut+1 if ziel>o.stufe else 0
        o.schlecht=o.schlecht+1 if ziel<o.stufe else 0
        if o.gut>=3:o.stufe+=1;o.gut=0
        if o.schlecht>=2:o.stufe-=1;o.schlecht=0
        self.erweitern(o)
        self.leitung_pruefen(o)
        with self.w.buch.db:self.speichern(o)

    def leben(self,o,dt):
        for q in o.bewohner:
            m=self.menschen[NPC_AB+o.id*1000+q["job"]]
            schicht=TAG*.21<=o.sek<TAG*.76
            ziel=q["job"] if schicht else q["bett"]
            # Beim Schichtwechsel die noch offene Route beenden. Am Ziel kann
            # der Wechsel neu geplant werden, ohne durch die Wand abzubiegen.
            if not q.get("punkte") and q.get("ziel")!=ziel:
                punkte=[]
                if q.get("ziel"):
                    alt=o.platz(q["ziel"]//10)
                    punkte.extend([self.land.innen(alt),alt["tuer"],*reversed(alt.get("weg",()))])
                p=o.platz(ziel//10)
                nr=ziel%10-1+2*(ziel%2) if schicht and m.beruf in ("tischler","schmied") else ziel
                punkte.extend([[o.x,o.z],*p.get("weg",()),p["tuer"],self.land.innen(p),self.land.innen(p,nr)])
                q["punkte"]=punkte
                q["ziel"]=ziel
            if q.get("punkte"):
                if self.weg(m,q["punkte"][0],dt):q["punkte"].pop(0)
            else:
                m.aktion=3 if schicht else 0
                winkel=o.platz(ziel//10).get("winkel",0)
                if schicht:
                    if m.beruf=="schmied":winkel+=36
                    elif m.beruf=="tischler":winkel-=82
                else:winkel+=180
                m.blick=winkel%360
            q["x"],q["z"]=m.x,m.z

    def aufholen(self):
        # Dieselben Zehntelsekunden für ein sichtbares und ein länger entladenes Dorf.
        # Die Weltuhr pausiert bei angehaltenem Dienst. Ein Neustart addiert keine Wandzeit.
        dt=.1
        for o in self.orte.values():
            if o.zeit is None:o.zeit=max(0,self.w.zeit-100_000)
            while o.zeit+100_000<=self.w.zeit:
                o.zeit+=100_000
                o.sek=round(o.sek+dt,6)
                self.leben(o,dt)
                if o.sek>=TAG:
                    o.sek-=TAG
                    self.tag(o)
                baut=bool(o.baustelle)
                if baut:self.anbauen(o,dt)
                # Ein wartender Zuzug hält keinen Bau auf. Oft bringt erst der Hof das fehlende Korn.
                if o.zug:self.umzug(o,dt)
                elif not baut:
                    o.warten+=dt
                    if o.warten>=4.:
                        o.warten=0.
                        self.bedarf(o)
                        self.senden.add(o.id)

    def tick(self,dt):
        self.aufholen()
        for o in self.orte.values():
            if o.baustelle and self.w.takt%10==0:self.senden.add(o.id)
        if self.w.takt%10==0:
            for h in self.w.held.values():
                self.umgebung(h)
                self.gasthaus_merken(h)
        for i in self.senden:
            o=self.orte[i]
            empf=[h for h in self.w.held.values() if h.ort==i or abstand(h,o)<=100]
            if empf:
                info=self.standort(o)
                for h in empf:self.w.sag(h,**info)
        self.senden.clear()
