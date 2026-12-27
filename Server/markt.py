"""Angebote vertreten den tatsächlich hinterlegten Warenbestand."""
from __future__ import annotations
from dataclasses import dataclass
import json
from kern import Held,Halt,abstand,pruefe,zahl,ladung,WAREN,TRAGLAST
from welt import ware,kosten,gib

@dataclass
class Posten:
    id:int
    ort:int
    von:int
    ware:str
    menge:int
    preis:int


class Markt:
    def __init__(self,w,land):
        self.w=w
        self.land=land
        land.auslage=self.auslage
        self.buch=w.buch
        self.offen=self.buch.grund("eintrag",Posten)
        self.nr=max([0,*self.offen.keys(),*[
            r[0] for r in self.buch.db.execute("SELECT wert FROM meta WHERE name='angebot'")]])
        w.module.append(self)
        w.aktionen.update({k:self.handeln for k in ("verkaufen","kaufen","zurueck")})
        self.nahe={}

    def auslage(self,ort):
        """Nur die hinterlegte, noch verkäufliche Ware. Keine Rückschlüsse auf Besitzer."""
        ware=dict.fromkeys(("holz","stein","korn","erz","trank","fell"),0)
        for x in self.offen.values():
            if x.ort==ort and x.ware in ware:
                ware[x.ware]=min(6,ware[x.ware]+max(0,x.menge))
        return list(ware.values())

    def figuren(self):return {}
    def sichern(self):pass
    def beitritt(self,h):pass
    def abgang(self,h):self.nahe.pop(h.id,None)

    def ort(self,h):
        for o in self.land.orte.values():
            if abstand(h,o)<o.weite and o.zahl("markt"):return o.id
        return 0

    def stand(self,h):
        ort=self.ort(h)
        self.nahe[h.id]=ort
        self.w.sag(h,"markt",ort=ort,angebote=[dict(angebot=x.id,von=x.von,ware=x.ware,menge=x.menge,
                   preis=x.preis) for x in self.offen.values() if x.ort==ort])

    def tick(self,dt):
        if self.w.takt%10==0:
            for h in self.w.held.values():
                if self.nahe.get(h.id)!=self.ort(h):self.stand(h)

    def buchen(self,x):
        if x.menge>0:
            self.buch.speichern("eintrag",[x])
            self.buch.db.execute("INSERT OR REPLACE INTO meta(name,wert) VALUES('angebot',?)",(self.nr,))
        else:
            del self.offen[x.id]
            self.buch.db.execute("DELETE FROM eintrag WHERE id=?",(x.id,))

    def handeln(self,h,d):
        ort=self.ort(h)
        pruefe(ort,"Ein Marktstand in der Nähe ist nötig.")
        pruefe(not h.duel,"Kein Handel im Duell.")
        typ=d["typ"]
        personen=[h]
        if typ=="verkaufen":
            w=ware(d)
            n,g=zahl(d.get("menge"),1,TRAGLAST),zahl(d.get("preis"),1,10000)
            pruefe(sum(1 for x in self.offen.values() if x.ort==ort)<80,"Alle Plätze sind belegt.")
            pruefe(sum(1 for x in self.offen.values() if x.von==h.id)<8,"Du hast zu viele Angebote.")
            kosten(h,w,n,0)
            self.nr+=1
            x=Posten(self.nr,ort,h.id,w,n,g)
            gib(h,w,-n,0)
            self.offen[x.id]=x
        else:
            x=self.offen.get(zahl(d.get("angebot")))
            pruefe(x and x.ort==ort,"Angebot ist hier nicht verfügbar.")
            n=x.menge if typ=="zurueck" else zahl(d.get("menge"),1,x.menge)
            pruefe(ladung(h.beutel)+WAREN[x.ware]*n<=TRAGLAST,"Kein Platz in der Tasche.")
            if typ=="zurueck":
                pruefe(x.von==h.id,"Das ist nicht dein Angebot.")
                gib(h,x.ware,n,0)
            else:
                pruefe(x.von!=h.id,"Eigenes Angebot zurücknehmen.")
                pruefe(h.gold>=n*x.preis,"Nicht genug Münzen.")
                v=self.w.held.get(x.von)
                if v is None:
                    r=self.buch.db.execute("SELECT daten FROM akteur WHERE id=?",(x.von,)).fetchone()
                    pruefe(r,"Verkäufer fehlt.")
                    v=Held(**json.loads(r[0]))
                personen.append(v)
                v.gold+=n*x.preis
                gib(h,x.ware,n,-n*x.preis)
            x.menge-=n
        antwort="Marktgeschäft verbucht."
        vorgang={"verkaufen":"Hinterlegt","zurueck":"Zurückgenommen","kaufen":"Gekauft"}[typ]
        meldungen={h.id:f"{vorgang} · {n} {x.ware} zu je {x.preis} Münzen."}
        if typ=="kaufen":meldungen[x.von]=f"Verkauft · {n} {x.ware} für {n*x.preis} Münzen."
        self.w.buchen(h,typ,dict(angebot=x.id,ort=ort,ware=x.ware,von=x.von,
                                  menge=n,preis=x.preis),personen,d,antwort,lambda:self.buchen(x),
                                  meldungen=meldungen)
        self.land.senden.add(ort)
        for p in self.w.held.values():
            if self.ort(p)==ort:self.stand(p)
        return antwort
