"""Autoritative Welt. Die lokale Spielfigur liefert Richtung, niemals Ort, Gold oder Treffer."""
from __future__ import annotations
from contextlib import nullcontext
from dataclasses import dataclass, field
import time, math, json, sqlite3
from kern import (Held, Halt, Speicher, WAREN, TRACHT, name_von, pruefe, zahl, mass,
                 ladung, text, abstand, KARTE, KACHEL, SICHT, START, GEGNER_AB, NPC_AB,
                 TAG_US, TRAGLAST, auftragsinhalt)
from vorbei import Vorbei
from weltraster import gebiet

# Ausschließlich Absichten. Zustand, Uhr, Berechtigungen und Kontokennung kennt die Welt.
FELDER={
    "lauf":("x","z","blick"),"tragen":("slot","an"),"stand":(),
    "anbieten":("ziel",),"gebot":("handel","revision","ware","menge","gold"),
    "bestaetigen":("handel","revision"),"abbrechen":("handel",),
    "verkaufen":("ware","menge","preis"),"kaufen":("angebot","menge"),"zurueck":("angebot",),
    "gruenden":("name",),"einladen":("ziel",),"beitreten":("ort",),"lagern":("ware","menge"),
    "ortRang":("figur","rang"),"ortEntlassen":("figur",),"ortVerlassen":(),"anwerben":("beruf",),"heimbau":("stil","dach","farbe"),"heimAusbau":(),
    "bauen":("bau",),"baustopp":(),"duell":("ziel",),"aufgeben":(),"heilen":(),
    "helfen":("ziel",),"schlag":("ziel",),"kunst":("ziel",),
    "wege":(),"wegWaehlen":("weg",),"rollenkunst":("platz","ziel"),"klassenkunst":("platz","ziel"),"ausweichen":("x","z"),"tierRufen":("art",),"tierGehen":(),
    "muehleTafel":(),"muehleBetreten":("grad","neu"),"muehleVerlassen":(),"muehleHalten":("rad",),"muehleKeil":(),"muehleAufstehen":(),
    "geschichte":(),"geschichteTun":("schritt","weg"),"geschichteTor":(),
    "ketten":(),"kettenLiefern":("auftrag","menge"),"kettenHelfen":("stoerung","menge"),"dorfKaufen":("betrieb","ware","menge","preis"),
    "gruppeEinladen":("ziel",),"gruppeAnnehmen":("einladung",),"gruppeAblehnen":("einladung",),
    "gruppeVerlassen":(),"gruppeBeute":("art",),"beuteWahl":("los","wahl"),
    "chat":("kanal","an","text"),"chatLage":(),"chatWahl":("fluestern",),"chatAusblenden":("figur","an"),"chatMelden":("nachricht","grund","text"),
    "suche":("zweck","passend","ab","je","rolle","grad"),"sucheAushang":("zweck","grad","rolle","rollen","klassen","ab","bis"),"sucheEnde":(),"sucheBewerben":("gesuch","rolle"),"sucheZurueck":("gesuch",),
    "sucheAntwort":("figur","ja"),
    "gilde":(),"gildeGruenden":("name",),"gildeEinladen":("name",),"gildeAntwort":("gilde","ja"),"gildeVerlassen":(),"gildeEntlassen":("figur",),
    "gildeRang":("figur","rang"),"gildeAufloesen":("name",),
    "freunde":(),"freundAnfragen":("name",),"freundAntwort":("figur","ja"),"freundZurueck":("figur",),"freundEnde":("figur",),
    "schmiede":(),"schmiedeHeben":("stueck","stufe"),"schmiedeZerlegen":("stueck",),"schmiedeStaub":("menge",),"schmiedeKern":(),"flickstand":(),"flicken":("platz","stueck","lohn","behelf"),
    "post":(),"postLesen":("sendung",),"postHolen":("sendung",),"postZurueck":("sendung",),"postLoeschen":("sendung",),
    "postSenden":("an","betreff","text","ware","menge","gold","waren","mengen","stuecke"),"webcode":(),"namefrei":("name","art"),
    "tickets":(),"ticket":("ticket",),"ticketNeu":("art","bezug","text","version"),"ticketAntwort":("ticket","text"),
    "ticketBild":("ticket","teil","teile","daten"),"ticketBildLesen":("ticket","teil"),
    "leitSuche":("text","ab"),"leitTickets":("alle",),"leitTicket":("ticket",),"leitAntwort":("ticket","text","intern","stand"),
    "leitung":("was","grund","ziel","dauer","name","ort","gold","ware","menge","stueck","vorlage","guete","stufe")
}


# Läuft auch weiter, wenn die Platte schon lange stockt.
OHNE_BUCHUNG=frozenset(("stand","chat","abbrechen","schlag","kunst","rollenkunst","klassenkunst","ausweichen","aufgeben"))


@dataclass
class Handel:
    id:int
    a:int
    b:int
    frist:float
    revision:int=0
    angebote:dict=field(default_factory=dict)
    ok:dict=field(default_factory=dict)


def kosten(h,ware,n,gold):
    pruefe(h.gold>=gold,"Nicht genug Münzen.")
    pruefe(h.beutel.get(ware,0)>=n,"Zu wenig Ware.")


def gib(h,ware,n,gold):
    h.gold+=gold
    h.beutel[ware]=h.beutel.get(ware,0)+n
    if not h.beutel[ware]:
        del h.beutel[ware]


def ware(d):
    w=d.get("ware")
    pruefe(type(w) is str and w in WAREN, "Unbekannte Ware.")
    return w


class Nachricht(dict):
    """An eine Figur. `fest`: erst senden, wenn diese Buchung auf der Platte steht. None: Der Schritt läuft noch."""
    fest=None


class Welt:
    def __init__(self,db,fach=None,sicherung=None,getrennt=False):
        self.buch=Speicher(db,sicherung,getrennt)
        self.gesehen=self.buch.wichtig
        uhr=dict(self.buch.db.execute("SELECT name,wert FROM meta WHERE name IN ('weltzeit','zeitrest_fs')"))
        self.zeit=uhr.get("weltzeit",0)
        self.zeitrest=uhr.get("zeitrest_fs",0)/1_000_000_000  # Bruchteil einer Mikrosekunde
        self.gesperrt=False
        self.ausstehend={}
        self.held={}
        self.heute=time.monotonic()
        self.takt=0
        self.fach=fach
        self.meldungen=[]
        self.handel={}
        self.wurf=self.buch.db.execute("SELECT coalesce(max(wert),0) FROM meta WHERE name='tausch'").fetchone()[0]
        self.aenderung=set()
        self.bewegte=set()
        self.letztsichern=self.heute
        self.module=[]
        self.aktionen={}
        self.unsichtbar=frozenset()  # Beobachtende im Dienst; andere sehen und berühren sie nicht.
        self.beobachter=frozenset()
        self.schild={}  # Figur -> Gildenname, für alle sichtbar. Steht nicht in den Daten der Figur.
        self.startabbild=0
        self.beschraenke=lambda h,x,z:(x,z)
        self.vorbei=Vorbei()
        if fach is not None:
            fach(self)
            for m in self.module:
                if hasattr(m,"aufholen"):m.aufholen()

    def neu(self,d):
        pruefe(not self.gesperrt,"Wiederanlauf erforderlich.")
        self.buch.zu_langsam()
        h=None
        try:
            # Auch eine neue Figur erst nach erfolgreicher Platzprüfung festschreiben.
            with self.buch.db:
                h,ticket=self.buch.verbinde(d,mit_beitritt=True)
                pruefe(h.id not in self.held,"Figur bereits verbunden.")
                self.held[h.id]=h
                h.zugang=[]
                alt=h.x,h.z
                for m in self.module:
                    m.beitritt(h)
                if alt!=(h.x,h.z):
                    # Korrekturen innerhalb derselben Zelle ebenfalls dauerhaft übernehmen.
                    self.uhr_sichern()
                    self.buch.sichern([h])
        except Exception:
            if h is not None and self.held.get(h.id) is h:
                self.held.pop(h.id,None)
                self.meldungen[:]=[(i,p) for i,p in self.meldungen if i!=h.id]
            raise
        letzter=self.buch.zuletzt(h.id)
        if letzter:
            self.sag(h,"meldung",text=f"Beleg {letzter[0]} · {letzter[1]}")
        return h,ticket

    def weg(self,h):
        if self.gesperrt or self.held.get(h.id) is not h:
            return
        self.ausstehend.pop(h.id,None)
        self.abbruch(h)
        for m in self.module:
            m.abgang(h)
        self.uebergabe(h)
        self.held.pop(h.id,None)
        self.meldungen[:]=[(i,p) for i,p in self.meldungen if i!=h.id]
        self.bewegte.discard(h.id)
        self.aenderung.discard(h.id)

    def pause(self):
        if not self.gesperrt:
            self.sichern()
            for h in list(self.held.values()):
                self.weg(h)
        self.buch.db.close()

    def sichern(self):
        pruefe(not self.gesperrt,"Wiederanlauf erforderlich.")
        with self.buch.nebenbei(),self.buch.db:
            self.uhr_sichern()
            self.buch.sichern(self.held.values())
            for m in self.module:m.sichern()
            self.buch.protokollieren()

    def welt_sichern(self):
        self.sichern()
        return self.buch.welt_sichern()

    def entfernen(self,held):
        pruefe(not self.gesperrt and held not in self.held,"Figur zuerst abmelden.")
        return self.buch.entfernen(held)

    def wiederherstellen(self,held,sicherung):
        pruefe(not self.gesperrt and held not in self.held,"Figur zuerst abmelden.")
        return self.buch.konto_wiederherstellen(held,sicherung)

    def uhr_sichern(self):
        self.buch.db.executemany("INSERT OR REPLACE INTO meta(name,wert) VALUES(?,?)",
                                 (("weltzeit",self.zeit),("zeitrest_fs",round(self.zeitrest*1_000_000_000))))

    def uebergabe(self,h):
        # Eine Position für den ganzen Verbund. Kein zweiter Bestand in einer Sichtkachel.
        pruefe(not self.gesperrt and self.held.get(h.id) is h,"Sitzung beendet.")
        try:
            with self.buch.nebenbei(),self.buch.db:
                self.uhr_sichern()
                self.buch.sichern([h])
        except Exception:
            self.gesperrt=True
            raise

    def begleiten(self,h,art,kennung=None,dauer_us=0):
        """Nur Weltlogik. Eine aktive Zuordnung kann kein anderer Reiseverbund übernehmen."""
        pruefe(not self.gesperrt and self.held.get(h.id) is h,"Sitzung beendet.")
        pruefe(art in ("tier","wagen","auftrag"),"Unbekannte Begleitung.")
        ende=self.zeit+zahl(dauer_us,0,2**53) if dauer_us else 0
        db=self.buch.db
        # Eine laufende Buchung (etwa bauen) darf hier niemals vorzeitig abschließen.
        eingebettet=db.in_transaction
        with nullcontext() if eingebettet else db:
            if not eingebettet:
                self.uhr_sichern()
                self.buch.sichern([h])
            if art=="auftrag" and kennung is None:
                # Bereits vergebene und inzwischen erledigte Aufträge nicht neu belegen.
                kennung=db.execute("""SELECT 1+max(
                    coalesce((SELECT max(kennung) FROM begleitung WHERE art='auftrag'),0),
                    coalesce((SELECT wert FROM meta WHERE name='bauauftrag'),0))""").fetchone()[0]
                db.execute("INSERT OR REPLACE INTO meta(name,wert) VALUES('bauauftrag',?)",(kennung,))
            neu=db.execute("INSERT OR IGNORE INTO begleitung VALUES(?,?,?,?)",
                           (art,zahl(kennung),h.id,ende))
            pruefe(neu.rowcount==1,"Bereits zugeordnet.")
            return kennung

    def verantwortung(self,art,kennung):
        # Die Zuordnung bleibt auch mit ausgeloggter Figur gültig. Keine zweiten Positionsdaten.
        zeile=self.buch.db.execute("SELECT held FROM begleitung WHERE art=? AND kennung=?",
                                   (art,zahl(kennung))).fetchone()
        pruefe(zeile,"Keine aktive Begleitung.")
        h=self.held.get(zeile[0]) or self.buch._konto(zeile[0])
        return h.id,gebiet(h.x,h.z)

    def _loesen(self,held,art,kennung):
        # Auch eine abgemeldete Leitung kann einen fertiggestellten Bauauftrag haben.
        a=self.buch.db.execute("DELETE FROM begleitung WHERE held=? AND art=? AND kennung=?",
                               (held,art,zahl(kennung)))
        pruefe(a.rowcount==1,"Gehört nicht zu diesem Reiseverbund.")
        if held in self.held:self.aenderung.add(held)

    def abspannen(self,h,art,kennung):
        pruefe(not self.gesperrt and self.held.get(h.id) is h,"Sitzung beendet.")
        with self.buch.db:
            self._loesen(h.id,art,kennung)
            self.uhr_sichern()
            self.buch.sichern([h])

    def wassergebiet(self,x,z):
        # Gewässer gehören der gemessenen Zelle, nicht dem letzten Besucher.
        ort=gebiet(x,z)
        pruefe(ort is not None,"Außerhalb der Welt.")
        return ort

    def reise(self,h):
        pruefe(not self.gesperrt and self.held.get(h.id) is h,"Sitzung beendet.")
        ort=gebiet(h.x,h.z)
        teile=self.buch.db.execute("SELECT art,kennung,bis FROM begleitung WHERE held=? ORDER BY art,kennung",(h.id,))
        return dict(gebiet=ort,weltzeit=self.zeit,wetter=self.wetter(),
                    wassergebiet=self.wassergebiet(h.x,h.z),begleitung=[dict(art=art,id=i,gebiet=ort,rest=max(0,bis-self.zeit))
                                                for art,i,bis in teile])

    def wetter(self):
        # Bereichsübergreifende Wetterphase. Zuschauer haben keinen Einfluss auf die Uhr.
        return ("klar","bewölkt","regen","bewölkt")[self.zeit*4//TAG_US%4]

    def sag(self,h,typ,**felder):
        self.meldungen.append((h.id,Nachricht(typ=typ,**felder)))

    def schritt(self,alles=False):
        """Ende eines Befehls oder eines Moduls im Takt. Alles seither Gemeldete hängt an den Buchungen dieses Schritts.

        `alles`: Es kann auch von früheren Buchungen erzählen, etwa der neue Bestand einer Figur.
        Gibt die Buchung zurück, die dafür auf der Platte stehen muss, sonst 0.
        """
        fest=self.buch.wichtig if alles or self.buch.wichtig!=self.gesehen else 0
        self.gesehen=self.buch.wichtig
        for _,p in reversed(self.meldungen):
            if p.fest is not None:break
            p.fest=fest
        return fest

    def stand(self,h):
        letzter=self.buch.zuletzt(h.id)
        belegtext=f"Beleg {letzter[0]} · {letzter[1]}" if letzter else ""
        self.sag(h,**h.stand(),**self.reise(h),belegtext=belegtext)
        for m in self.module:
            m.stand(h)

    def beteiligte(self,h):
        x=self.handel.get(h.id)
        pruefe(x is not None,"Kein laufender Tausch.")
        return x,self.held[x.a],self.held[x.b]

    def abbruch(self,h,grund="Tausch beendet."):
        if h.id in self.handel:
            x,a,b=self.beteiligte(h)
            for person in (a,b):
                self.handel.pop(person.id)
                self.sag(person,"tauschende",handel=x.id,text=grund)

    def nah(self,a,ziel,dist=5.):
        b=self.held.get(zahl(ziel))
        pruefe(b is not None and b is not a and b.id not in self.unsichtbar, "Spieler nicht verfügbar.")
        pruefe(abstand(a,b)<=dist,"Zu weit entfernt.")
        return b

    def versende(self,x):
        for kennung,partner in ((x.a,x.b),(x.b,x.a)):
            self.sag(self.held[kennung],"tausch",handel=x.id,revision=x.revision,partner=partner,
                     angebote=[dict(von=i,ware=p[0],menge=p[1],gold=p[2],bereit=i in x.ok)
                               for i,p in x.angebote.items()])

    def buchen(self,h,typ,details,helden,anfrage,antwort,zusatz=None,*,vorher=(),meldungen=None):
        # Alles erfolgt ohne yield. Auch Antwort und Leserechte sind Teil derselben Buchung.
        personen={p.id:p for p in (*helden,h)}
        try:
            with self.buch.db:
                self.uhr_sichern()
                self.buch.sichern(personen.values())
                if zusatz:zusatz()
                b=self.buch.belegen(h,typ,details,anfrage["nr"])
                self.buch.quittieren(b,[(h.id,anfrage,antwort),*vorher],
                                       meldungen if meldungen is not None else dict.fromkeys(personen,antwort))
        except Exception:
            # SQLite hat zurückgerollt. Veränderte Arbeitsspeicherwerte dürfen auch beim Abmelden
            # oder einem periodischen Speicherlauf niemals nachträglich geschrieben werden.
            self.gesperrt=True
            raise
        self.aenderung.update(personen)
        return b

    def tausch(self,h,d):
        typ=d["typ"]
        if typ=="anbieten":
            b=self.nah(h,d.get("ziel"))
            pruefe(h.id not in self.handel and b.id not in self.handel,"Ein Tausch ist bereits offen.")
            pruefe(not h.duel and not b.duel,"Kein Handel im Duell.")
            # Auch ein nie bestätigter Tausch darf nach Neustart keine alte Zustimmung erben.
            self.wurf+=1
            with self.buch.db:
                self.buch.db.execute("INSERT OR REPLACE INTO meta(name,wert) VALUES('tausch',?)",(self.wurf,))
            x=Handel(self.wurf,h.id,b.id,self.heute+45)
            self.handel[h.id]=self.handel[b.id]=x
            self.versende(x)
            return "Anfrage übergeben."
        x,a,b=self.beteiligte(h)
        pruefe(zahl(d.get("handel"))==x.id,"Tausch abgelaufen.")
        if typ=="abbrechen":
            self.abbruch(h)
            return "Abgebrochen."
        pruefe(x.frist>self.heute and abstand(a,b)<=5,"Tausch unterbrochen.")
        pruefe(zahl(d.get("revision"),0)==x.revision,"Das Angebot hat sich geändert.")
        if typ=="gebot":
            w=ware(d)
            n,g=zahl(d.get("menge"),0,TRAGLAST),zahl(d.get("gold"),0,100000)
            kosten(h,w,n,g)
            x.angebote[h.id]=(w,n,g)
            x.revision+=1
            x.ok.clear()
            self.versende(x)
            return "Neu zu bestätigen."
        pruefe(len(x.angebote)==2,"Beide Angebote fehlen noch oder sind unvollständig.")
        pruefe(not a.duel and not b.duel and a.hp>0 and b.hp>0,"Tausch nicht mehr möglich.")
        if not x.ok or h.id in x.ok:
            x.ok[h.id]=dict(d)
            self.versende(x)
            return "Zweite Zustimmung ausstehend."
        wa,na,ga=x.angebote[a.id]
        wb,nb,gb=x.angebote[b.id]
        vorher=[(i,q,"Zweite Zustimmung ausstehend.") for i,q in x.ok.items()]
        x.ok.clear()
        pruefe(na+nb+ga+gb>0,"Leerer Tausch.")
        for p,q in ((a,b),(b,a)):
            w,n,g=x.angebote[p.id]
            w2,n2,_=x.angebote[q.id]
            kosten(p,w,n,g)
            pruefe(ladung(p.beutel)-n*WAREN[w]+n2*WAREN[w2]<=TRAGLAST,"Zu schwer für eine Tasche.")
        gib(a,wa,-na,-ga);gib(b,wb,-nb,-gb)
        gib(a,wb,nb,gb);gib(b,wa,na,ga)
        antwort="Tausch abgeschlossen."
        meldungen={p.id:f"Tausch mit {q.name} · −{x.angebote[p.id][1]} {x.angebote[p.id][0]}, "+
                        f"+{x.angebote[q.id][1]} {x.angebote[q.id][0]}, {x.angebote[q.id][2]-x.angebote[p.id][2]:+d} Münzen."
                   for p,q in ((a,b),(b,a))}
        beleg=self.buchen(h,"tausch",x.angebote,[a,b],d,antwort,vorher=vorher,meldungen=meldungen)
        self.abbruch(h,"Abgeschlossen. Beleg "+str(beleg))
        return antwort

    def tun(self,h,d):
        pruefe(not self.gesperrt and self.held.get(h.id) is h,"Sitzung beendet.")
        n=zahl(d.get("nr"))
        typ=d["typ"]
        pruefe(typ in FELDER and d.keys() <= {"typ","nr",*FELDER[typ]},"Unbekannte Handlung oder fremde Zustandsdaten.")
        if n<=h.nr:
            offen=self.ausstehend.get(h.id)
            if offen and offen[0]==n and offen[1]==auftragsinhalt(d):return offen[2]
            tausch=self.handel.get(h.id)
            if tausch and h.id in tausch.ok and auftragsinhalt(tausch.ok[h.id])==auftragsinhalt(d):
                return "Zweite Zustimmung ausstehend."
            return self.buch.antwort(h.id,d)
        pruefe(n==h.nr+1,"Befehl außerhalb der Reihenfolge.")
        h.nr=n
        pruefe(h.id not in self.unsichtbar or typ in self.beobachter,"Beim Beobachten geht das nicht. Erst wieder auftauchen.")
        if typ=="lauf":
            x=mass(d.get("x"));z=mass(d.get("z"))
            blick=int(mass(d.get("blick",h.blick),-3600.,3600.))%360
            l=max(1.,math.hypot(x,z))
            h.vx=x/l;h.vz=z/l;h.blick=blick;h.bis=self.zeit+550_000
            self.bewegte.add(h.id)
            return "Richtung übernommen."
        if typ not in OHNE_BUCHUNG:self.buch.zu_langsam()
        if typ=="tragen":
            slot=zahl(d.get("slot"),0,3);an=d.get("an")
            pruefe(type(an) is bool,"Anlegen oder ablegen wählen.")
            pruefe(not h.duel and self.heute>=h.bereit,"Ausrüstung erst nach dem Kampf wechseln.")
            pruefe(self.heute>=h.kleidung_ab,"Einen Augenblick bis zum nächsten Wechsel warten.")
            pruefe(bool(h.getragen&(1<<slot))!=an,"Gegenstand ist bereits so eingestellt.")
            h.getragen^=1<<slot
            h.kleidung_ab=self.heute+.28
            antwort="Angelegt." if an else "Abgelegt."
            self.buchen(h,typ,dict(slot=slot,an=an),[h],d,antwort)
            return antwort
        if typ=="stand":
            self.stand(h)
            return "Stand übermittelt."
        if typ in ("anbieten","gebot","bestaetigen","abbrechen"):
            return self.tausch(h,d)
        if typ in self.aktionen:
            return self.aktionen[typ](h,d)
        raise Halt("Unbekannte Handlung.")

    def _radien(self):
        # Nur aktive Figuren. Ohne eigene Serverpose umfasst die Hülle auch die
        # mögliche Tier- bzw. Wagenposition in jeder Richtung (Reisende, Markt).
        r={i:.341 for i,h in self.held.items() if h.hp>0 and i not in self.unsichtbar}
        if len(r)>1:
            for i,art in self.buch.db.execute("SELECT held,art FROM begleitung WHERE art IN ('tier','wagen')"):
                if i in r:r[i]=max(r[i],(.65 if art=="tier" else 1.35)+.85)
        return r

    def _abstand(self,ziele,radien):
        # Das derzeitige Gebiet ist keine Kollisionsgrenze. Bei höchstens
        # 0,45 m je Schritt und 2,20 m Radius genügen 6 m breite Nachbarfelder.
        if len(radien)<2:return
        felder={}
        for i in radien:
            h=self.held[i]
            felder.setdefault((math.floor(h.x/6),math.floor(h.z/6)),[]).append(i)
        paare=[]
        for i in ziele:
            if i not in radien:continue
            a=self.held[i]
            ix,iz=math.floor(a.x/6),math.floor(a.z/6)
            for x in range(ix-1,ix+2):
                for z in range(iz-1,iz+2):
                    for j in felder.get((x,z),()):
                        if i==j or j in ziele and j<i:continue
                        b=self.held[j]
                        dx,dz=a.x-b.x,a.z-b.z
                        r=radien[i]+radien[j]
                        if dx*dx+dz*dz<(r+.901)**2:paare.append((i,j,dx,dz,r))
        nachbarn={}
        for nr,p in enumerate(paare):
            for i in p[:2]:nachbarn.setdefault(i,[]).append(nr)
        kuerzungen={}
        offen=range(len(paare))
        while offen:
            kuerzen={}
            for nr in offen:
                i,j,dx,dz,r=paare[nr]
                if self.vorbei.frei(i,j):continue
                a,b=self.held[i],self.held[j]
                ax,az=ziele.get(i,(a.x,a.z))
                bx,bz=ziele.get(j,(b.x,b.z))
                vx,vz=(ax-a.x)-(bx-b.x),(az-a.z)-(bz-b.z)
                annaeherung=-(dx*vx+dz*vz)
                # Auch ein überlappender alter Start darf sich sofort entflechten.
                if annaeherung<=1e-12:continue
                t=min(1.,annaeherung/(vx*vx+vz*vz))
                if (dx+vx*t)**2+(dz+vz*t)**2>=r*r-1e-10:continue
                # Nur Schritte auf den Gegenverkehr zu verkürzen. Wer den Weg räumt,
                # darf sofort weiterlaufen, auch wenn dahinter jemand nachrückt.
                dist=math.hypot(dx,dz)
                u=-(dx*(ax-a.x)+dz*(az-a.z))/dist
                v= (dx*(bx-b.x)+dz*(bz-b.z))/dist
                platz=max(0.,dist-r)-min(u,0.)-min(v,0.)
                anteil=min(1.,platz/(max(u,0.)+max(v,0.)))
                for k,s,g,vor in ((i,u,-1.,j),(j,v,1.,i)):
                    if s<=0:continue
                    self.vorbei.haelt(k,vor,r)
                    kuerzen[k]=max(kuerzen.get(k,(0.,0.,0.)),(s*(1.-anteil),g*dx/dist,g*dz/dist))
            if not kuerzen:return
            for i,(zuviel,nx,nz) in kuerzen.items():
                h=self.held[i]
                x,z=ziele[i]
                # Nur der Anteil auf den anderen zu entfällt, seitlich geht es weiter.
                # Danach gelten Wände und alle Nachbarn von neuem.
                q=self.beschraenke(h,x-nx*zuviel,z-nz*zuviel)
                kuerzungen[i]=kuerzungen.get(i,0)+1
                # Bei dichtem Gedränge im Zweifel anhalten, ebenso statt rückwärts zu laufen.
                if kuerzungen[i]>6 or (q[0]-h.x)*h.vx+(q[1]-h.z)*h.vz<-1e-9:q=(h.x,h.z)
                ziele[i]=q
            # Eine abgebremste Figur kann jetzt eine weitere Figur aufhalten.
            offen={nr for i in kuerzen for nr in nachbarn[i]}

    def bewegen(self,von):
        if not self.bewegte:return
        unterwegs=[self.held[i] for i in sorted(self.bewegte)]
        alt={h.id:gebiet(h.x,h.z) for h in unterwegs}
        radien=self._radien()
        # Erst alle begehbaren Ziele derselben Zeitspanne ermitteln. Kein Spieler
        # sieht bereits die künftige Position eines anderen oder einen alten Platz.
        while von<self.zeit:
            aktiv=[h for h in unterwegs if h.bis>von and (h.vx or h.vz)]
            if not aktiv:break
            bis=min(self.zeit,von+100_000,min(h.bis for h in aktiv))
            schritt=4.5*(bis-von)/1_000_000
            ziele={}
            for h in aktiv:
                vx,vz=self.vorbei.richtung(self,h)
                x=max(-KARTE+.1,min(KARTE-.1,h.x+vx*schritt))
                z=max(-KARTE+.1,min(KARTE-.1,h.z+vz*schritt))
                ziele[h.id]=self.beschraenke(h,x,z)
            self.vorbei.vor.clear()
            self._abstand(ziele,radien)
            for h in aktiv:
                x,z=ziele[h.id]
                h.aktion=1 if (x,z)!=(h.x,h.z) else 0
                if not h.zugang or math.dist(h.zugang[-1],(h.x,h.z))>.9:
                    h.zugang=[(h.x,h.z)]
                if math.dist(h.zugang[-1],(x,z))>.44:
                    h.zugang.append((x,z))
                    if len(h.zugang)>52:h.zugang.pop(0)
                dx,dz=x-h.x,z-h.z
                h.x,h.z=x,z
                self.vorbei.gelaufen(self.held,h,dx,dz,schritt,bis-von)
            von=bis
        for h in unterwegs:
            if h.bis<=self.zeit or not (h.vx or h.vz):
                h.vx=h.vz=0.
                self.bewegte.discard(h.id)
                h.aktion=0
            if gebiet(h.x,h.z)!=alt[h.id]:
                self.uebergabe(h)
                self.aenderung.add(h.id)
        self.vorbei.aufraeumen(self.held,radien,self.bewegte)

    def tick(self,dt,jetzt):
        pruefe(not self.gesperrt,"Wiederanlauf erforderlich.")
        # Nur die Summe runden. Der Rest bleibt auch über eine Sicherung hinweg erhalten.
        vorher=self.zeit
        mikrosekunden=max(0.,dt)*1_000_000+self.zeitrest
        delta=round(mikrosekunden)
        self.zeitrest=mikrosekunden-delta
        self.zeit+=delta
        # Sitzungsfristen und kurzfristige Kampfaktionen nutzen die monotone Prozessuhr.
        self.heute=jetzt
        self.takt+=1
        self.bewegen(vorher)
        self.schritt()
        for i,x in list(self.handel.items()):
            if i==x.a and (x.frist<=jetzt or abstand(self.held[x.a],self.held[x.b])>5):
                self.abbruch(self.held[x.a],"Tausch abgelaufen oder außer Reichweite.")
        for m in self.module:
            m.tick(dt)
            self.schritt()
        for i in self.aenderung:
            if i in self.held:
                self.stand(self.held[i])
        self.aenderung.clear()
        self.schritt(True)
        if jetzt-self.letztsichern>=5 and not self.buch.stockt():
            self.sichern()
            self.letztsichern=jetzt
