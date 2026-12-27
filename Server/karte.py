"""Beim Prüflauf aus Gebiet.Frei exportierte 0,5-m-Messung, z ist Karten-Süd."""
from __future__ import annotations
import math, struct
from functools import lru_cache
from weltraster import Weltraster, zelle, gebiet

@lru_cache(maxsize=1)
def welt():
    return Weltraster()

@lru_cache(maxsize=2)
def bodenzeilen(raster):
    # Eine Eins je nicht bebaubarer Halbmetermessung. Nur der feste Boden
    # wird geteilt. Bestehende Gebäude werden je Welt getrennt geprüft.
    unbrauchbar=bytes(1 if (v&13)!=1 else 0 for v in range(256))
    flags=raster.kern[::3].translate(unbrauchbar)
    zeilen=[]
    for j in range(832):
        k=104*j
        sperre=int.from_bytes(raster.weg[k:k+104],"little")|int.from_bytes(raster.bau[k:k+104],"little")
        zeilen.append(sperre|int(flags[j*832:(j+1)*832][::-1].translate(b"01"+bytes(254)),2))
    return tuple(zeilen)

class Land:
    def __init__(self,raster=None):
        self.raster=raster or welt()
        self.b=self.raster.kern
        self.bauten={}
        self.sperre=bodenzeilen(self.raster)

    @staticmethod
    def index(x,z):
        if not (-208.<=x<208. and -240.<=z<176.):return -1
        j=math.floor((x+208.)*2)
        k=math.floor((z+240.)*2)
        return (k*832+j)*3 if 0<=j<832 and 0<=k<832 else -1

    def boden_frei(self,x,z,breit=False):
        i=self.index(x,z)
        if i>=0:
            flags=self.b[i]
            if not flags & (2 if breit else 1) or flags & 12:return False
        else:
            p=self.raster.draussen(x,z)
            if p is None or p[0]!=1 or breit and not p[5]:return False
        return True

    def fuss(self,x,z,breit=False):
        if not self.boden_frei(x,z,breit):return False
        if not self.bauten:return True
        for p,bau in self.bauten.get((math.floor(x/4),math.floor(z/4)),()):
            if not self.durchlass(p,bau,x,z):return False
        return True

    @staticmethod
    def aussen(p,bau,x,z):
        dx,dz=x-p["x"],z-p["z"]
        if "winkel" not in p:return math.hypot(dx,dz)>=1.78
        if bau=="brunnen":return math.hypot(dx,dz)>=1.35
        hx,hz=(1.8,1.4) if bau=="markt" else (2.1,2.2)
        if p["winkel"]%180:hx,hz=hz,hx
        return abs(dx)>hx+.43 or abs(dz)>hz+.43

    @staticmethod
    def durchlass(p,bau,x,z):
        dx,dz=x-p["x"],z-p["z"]
        if "winkel" not in p:return dx*dx+dz*dz>=1.6**2
        if bau=="brunnen":return dx*dx+dz*dz>=1.18**2
        # Körperradius 30 cm, Wand und Sicherheitszugabe insgesamt 10 cm.
        # Vor dem offenen Markt gibt es keine vierte Wand.
        xx,zz=((dx,dz),(dz,-dx),(-dx,-dz),(-dz,dx))[p["winkel"]//90]
        hx,hz=(1.8,1.4) if bau=="markt" else (2.1,2.2)
        a=abs(xx)
        if a>hx+.4 or abs(zz)>hz+.4:return True
        # Der 62 cm tiefe Verkaufstisch steht hinter dem Mittelgang. Abstand
        # zur Vorderkante 34 cm, davon brauchen die Figuren 30 cm.
        if bau=="markt" and zz<-.035:return False
        if a>=hx-.4 or zz<=-hz+.4:return False
        return zz<hz-.4 or bau=="markt" or a<=.20

    def haus(self,p,bau):
        x,z=p["x"],p["z"]
        for i in range(math.floor((x-2.7)/4),math.floor((x+2.7)/4)+1):
            for j in range(math.floor((z-2.7)/4),math.floor((z+2.7)/4)+1):
                self.bauten.setdefault((i,j),[]).append((p,bau))

    def abriss(self,p,bau):
        for feld in [k for k,liste in self.bauten.items() if (p,bau) in liste]:
            self.bauten[feld].remove((p,bau))
            if not self.bauten[feld]:del self.bauten[feld]

    @staticmethod
    def innen(p,nr=0):
        if "winkel" not in p:return p["tuer"]
        # Null ist der geradlinige Weg in die Hausmitte, unabhängig von der Türseite.
        # 3 und 4 gehören zum aufgesetzten Stockwerk und stehen neben den ersten beiden.
        seitlich=(0.,-.76,.76,-1.4,1.4)[nr%10]
        x,z=((seitlich,0.),(0.,seitlich),(-seitlich,0.),(0.,-seitlich))[p["winkel"]//90]
        return [round(p["x"]+x,2),round(p["z"]+z,2)]

    def grund(self,x,z):
        i=self.index(x,z)
        if i>=0:return struct.unpack_from("<h",self.b,i+1)[0]*.01
        p=self.raster.draussen(x,z)
        return None if p is None else p[1]

    def bauland(self,x,z):
        i=self.index(x,z)
        if i>=0:return not self.raster.bausperre(i) and self.fuss(x,z)
        p=self.raster.draussen(x,z)
        return p is not None and p[0]==1 and p[4]==.5 and p[2]==0 and p[3]==0 and self.fuss(x,z)

    def hausflaeche(self,u,v):
        # Zentren sämtlicher Halbmeterraster, die die Hülle berührt,
        # auch an nicht rasterbündigen Ecken und am Unterschnitt.
        xl=math.floor(2*(u-2.25));xr=math.floor(2*(u+2.25))
        zl=math.floor(2*(v-2.25));zr=math.floor(2*(v+2.25))
        if -416<=xl<=xr<416 and -480<=zl<=zr<352:
            maske=((1<<(1+xr-xl))-1)<<(xl+416)
            for s in range(zl+480,zr+481):
                if self.sperre[s]&maske:return False
            if not self.bauten or not any((bx,bz) in self.bauten for bx in range(xl//8,xr//8+1)
                                            for bz in range(zl//8,zr//8+1)):return True
        for x in range(xl,xr+1):
            for z in range(zl,zr+1):
                if not self.bauland(x*.5+.25,z*.5+.25):return False
        return True

    def gerade(self,x,z,u,v):
        n=max(1,math.ceil(math.hypot(u-x,v-z)/.22))
        return all(self.fuss(x+(u-x)*i/n,z+(v-z)*i/n) for i in range(1,n+1))

    def gehe(self,h,x,z):
        # Weg über Zwischenpunkte absichern, bei Randkontakt am Hindernis entlang.
        if self.gerade(h.x,h.z,x,z):return x,z
        if x!=h.x and self.gerade(h.x,h.z,x,h.z):return x,h.z
        if z!=h.z and self.gerade(h.x,h.z,h.x,z):return h.x,z
        return h.x,h.z

    def bebaut(self,x,z):
        return [(p,bau) for p,bau in self.bauten.get((math.floor(x/4),math.floor(z/4)),())
                if not self.aussen(p,bau,x,z)]

    def unterkunft(self,x,z):
        bauten=self.bebaut(x,z)
        if len(bauten)!=1 or not self.fuss(x,z):return []
        p,bau=bauten[0]
        return [p["x"],p["z"],bau,p.get("winkel")]

    # Nur für die Wiederanmeldung. Die normale Bewegung und die Bauprüfung behalten ihre Regeln.
    richtungen=((1,0),(0,1),(-1,0),(0,-1))

    def ausgang(self,x,z,breit):
        # Ein freier Einzelpunkt hinter einer Wand reicht nicht. Mindestens eine aktuell
        # begehbare Gasse von 4 m muss aus der Landestelle herausführen.
        if self.bebaut(x,z) or not self.fuss(x,z,breit):return False
        for dx,dz in self.richtungen:
            if all(self.fuss(x+dx*i/8,z+dz*i/8,breit) and not self.bebaut(x+dx*i/8,z+dz*i/8)
                   for i in range(1,33)):
                return True
        return False

    def nachbar(self,ort,breit,frei):
        # Dynamische Belegung allein rechtfertigt keinen Sprung an ein fremdes
        # Ufer. Nur kurze, durchgehend freie Wege vom selben Punkt aus prüfen.
        x,z=ort
        if not self.ausgang(x,z,breit):return None
        if frei(ort):return ort
        diagonal=math.sqrt(.5)
        wege=self.richtungen+tuple((a*diagonal,b*diagonal) for a in (-1,1) for b in (-1,1))
        for meter in range(1,6):
            wege=sorted(wege,key=lambda d:gebiet(x+d[0]*meter,z+d[1]*meter)!=gebiet(x,z))
            for a,b in wege:
                ziel=(x+a*meter,z+b*meter)
                if not frei(ort,ziel) or not self.ausgang(*ziel,breit):continue
                if all(self.fuss(x+a*i/8,z+b*i/8,breit) and not self.bebaut(x+a*i/8,z+b*i/8)
                       for i in range(1,meter*8+1)):
                    return ziel
        return None

    def umkreis(self,ort,breit,frei,weit=120):
        """Nächster freier Platz auf begehbar verbundenem Boden rund um den Altar, auch hinter stehenden Figuren.

        Zuerst nur jeder zweite Meter, damit zwischen Wartenden Gassen bleiben und niemand eingesperrt wird.
        """
        x,z=ort
        gut=lambda i,j:self.fuss(x+i,z+j,breit) and not self.bebaut(x+i,z+j)
        reihe=[(0,0)]
        if not gut(0,0):
            # Der Altar selbst ist verstellt. Vom nächsten begehbaren Punkt mit Ausgang aus weiter.
            ringe=((i,j) for r in range(1,31) for i in range(-r,r+1) for j in range(-r,r+1) if max(abs(i),abs(j))==r)
            reihe=[p for p in ringe if self.ausgang(x+p[0],z+p[1],breit)][:1]
        gesehen,eng=set(reihe),None
        for i,j in reihe:
            ziel=(x+i,z+j)
            gasse=i%2==0 and j%2==0
            if (gasse or eng is None) and frei(ziel) and self.ausgang(*ziel,breit):
                if gasse:return ziel
                eng=ziel
            for a,b in self.richtungen:
                n=(i+a,j+b)
                if n not in gesehen and n[0]**2+n[1]**2<=weit**2 and gut(*n) and self.gerade(*ziel,x+n[0],z+n[1]):
                    gesehen.add(n)
                    reihe.append(n)
        return eng

    def _ufer(self,ort,spur,breit,frei):
        # Nur eine zusammenhängende, seit der Abmeldung überflutete Spur rückwärts
        # bis zum eigenen Ufer verfolgen. Nie über das Wasser zu einem nahen Fremdufer suchen.
        def wasser(x,z):
            i=self.index(x,z)
            if i>=0:return bool(self.b[i]&4)
            q=self.raster.draussen(x,z)
            # Außen-Code 2 kann auch ein fester Sperrgrund sein. Nur Code 3 ist eindeutig.
            return q is not None and q[0]==3

        if not wasser(*ort):return None
        vorher=ort
        weg=[ort]
        an_land=False
        for punkt in reversed(spur[-52:]):
            if math.dist(vorher,punkt)>.9:return None
            x,z=vorher
            for i in range(1,10):
                u=x+(punkt[0]-x)*i/9
                v=z+(punkt[1]-z)*i/9
                if self.bebaut(u,v):return None
                if not an_land and wasser(u,v):continue
                if not self.fuss(u,v,breit):return None
                an_land=True
            weg.append(punkt)
            if an_land and self.ausgang(*punkt,breit) and frei(*weg):return tuple(punkt)
            vorher=punkt
        return None

    def _neubau(self,ort,p,bau,breit,frei):
        x,z=ort
        dx,dz=x-p["x"],z-p["z"]
        if "winkel" in p and bau!="brunnen":
            # Innenräume über die tatsächliche Öffnung verlassen. Die Wand darf auch
            # beim Versetzen nicht zwischen Innenraum und Ziel liegen.
            if self.durchlass(p,bau,x,z):
                mitte=(p["x"],p["z"])
                a,b=((0,1),(-1,0),(0,-1),(1,0))[p["winkel"]//90]
                tuer=p.get("tuer",(p["x"]+2.88*a,p["z"]+2.88*b))
                if (self.gerade(x,z,*mitte) and self.gerade(*mitte,*tuer)
                        and self.ausgang(*tuer,breit) and frei(ort,mitte,tuer)):
                    return tuple(tuer)
                return None
            # In der neuen Außenwand steckt die Figur auf genau einer Fassadenseite.
            # Nur die Außennormale dieser Seite ist zulässig, nie ein Weg quer durchs Haus.
            hx,hz=(1.8,1.4) if bau=="markt" else (2.1,2.2)
            if p["winkel"]%180:hx,hz=hz,hx
            wege=[(a,b) for a,b in self.richtungen if a*dx+b*dz>=(hx if a else hz)-.4]
        else:
            # Beim runden Brunnen die Figur nur radial nach außen versetzen.
            wege=[(a,b) for a,b in self.richtungen if a*dx+b*dz>=0]
        # Zweimeterabstand lässt auch am neuen Brunnen Platz für die Reisegruppe.
        wege.sort(key=lambda d: (gebiet(x+d[0]*2,z+d[1]*2)!=gebiet(x,z),-dx*d[0]-dz*d[1]))
        for a,b in wege:
            for i in range(1,17):
                u,v=x+a*i/8,z+b*i/8
                if not self.boden_frei(u,v,breit):break
                if any(q is not p for q,_ in self.bebaut(u,v)):break
            else:
                if self.ausgang(u,v,breit) and frei(ort,(u,v)):return u,v
        return None

    def rueckkehr(self,h,breit=False,frei=lambda *weg:True):
        ort=h.x,h.z
        bauten=self.bebaut(*ort)
        if not bauten and self.fuss(*ort,breit):
            return ort if frei(ort) else self.nachbar(ort,breit,frei)
        if not self.boden_frei(*ort):
            return self._ufer(ort,h.rueckweg,breit,frei)
        if len(bauten)==1:
            ziel=self._neubau(ort,*bauten[0],breit,frei)
            # Ein bekannter Raum bleibt erhalten, sofern sein Ausgang noch erreichbar ist.
            if ziel and h.unterkunft and h.unterkunft==self.unterkunft(*ort) and frei(ort):
                return ort
            return ziel
        return None

    def bauplaetze(self,x,z,zugang=None):
        # Radiale Gassen führen von jedem Eingang zum offenen Platz. Die
        # Planungsbreite lässt neben 4,4 m Haus noch Platz für zwei Personen.
        kandidaten=[]
        if not self.bauland(x,z):return []
        for i in range(96):
            a=math.tau*i/96
            # Erst runden, dann vergleichen. Diagonalen dürfen nicht durch
            # Unterschiede der Sinusfunktion eine andere Türseite erhalten.
            vx,vz=round(math.cos(a),10),round(math.sin(a),10)
            dx,dz=(-1 if vx>0 else 1,0) if abs(vx)>abs(vz) else (0,-1 if vz>0 else 1)
            winkel={(0,1):0,(-1,0):90,(0,-1):180,(1,0):270}[(dx,dz)]
            for r in ((14.,12.5,15.75,10.,8.,6.4) if not i%2 else (13.25,9.)):
                u,v=round(x+vx*r,2),round(z+vz*r,2)
                if not self.fuss(u,v,True):continue
                if zugang and any(max(abs(px-u),abs(pz-v))<2.77 for px,pz in zugang):continue
                if not self.hausflaeche(u,v):continue
                tue=[round(u+dx*2.88,2),round(v+dz*2.88,2)]
                if not self.gerade(x,z,*tue) or not self.gerade(*tue,u,v):continue
                eck=[(u+xx,v+zz) for xx in (-2.2,0.,2.2) for zz in (-2.2,0.,2.2)]
                if not all(self.fuss(*p) for p in eck):continue
                hh=[self.grund(*p) for p in eck]
                if max(hh)-min(hh)>.78 or max(hh)-self.grund(*tue)>.50:continue
                kandidaten.append(dict(x=u,z=v,tuer=tue,winkel=winkel,boden=round(max(hh)+.08,2),
                                       id=0))
        def passt(q,p):
            if abs(q["x"]-p["x"])<5.55 and abs(q["z"]-p["z"])<5.55:return False
            for quer,ziel in ((p,q),(q,p)):
                ax,az=ziel["tuer"][0]-x,ziel["tuer"][1]-z
                dx,dz=quer["x"]-x,quer["z"]-z
                t=max(0.,min(1.,(dx*ax+dz*az)/(ax*ax+az*az)))
                d=math.hypot(dx-ax*t,dz-az*t)
                if d<3.42:return False
                if d<3.65:
                    # Hausecken reichen 3,6 m weit. Nur dann dieselben Schritte wie beim Laufen prüfen.
                    n=max(1,math.ceil(math.hypot(ax,az)/.22))
                    if not all(self.durchlass(quer,"werkstatt",x+ax*i/n,z+az*i/n) for i in range(1,n+1)):return False
            return True
        if len(kandidaten)<8:return []
        # Die Verträglichkeit der radialen Wege nur einmal je Paar berechnen.
        # Der Aufwand bleibt auch an freien Hängen begrenzt.
        kandidaten.sort(key=lambda p:(abs(abs(p["x"]-x)-abs(p["z"]-z))>.001,abs(round(math.hypot(p["x"]-x,p["z"]-z),2)-12.5),
                                      p["winkel"],p["x"],p["z"]))
        n=len(kandidaten)
        kanten=[0]*n
        for i,p in enumerate(kandidaten):
            for j in range(i+1,n):
                if passt(kandidaten[j],p):
                    kanten[i]|=1<<j
                    kanten[j]|=1<<i
        beste=[]
        budget=1024
        def versuch(frei,liste):
            nonlocal beste,budget
            if len(liste)>len(beste):beste=liste[:]
            if len(beste)>=10 or len(liste)+frei.bit_count()<=len(beste) or budget<=0:return
            budget-=1
            rest=frei;wahl=[];lab=[]
            while rest:
                f=rest
                stufe=(lab[-1] if lab else 0)+1
                while f:
                    i=f.bit_length()-1
                    wahl.append(i);lab.append(stufe)
                    rest^=1<<i
                    f&=rest & ~kanten[i]
            for i,b in zip(reversed(wahl),reversed(lab)):
                if len(liste)+b<=len(beste) or len(beste)>=10 or budget<=0:return
                versuch(frei&kanten[i],liste+[i])
                frei^=1<<i
        versuch((1<<n)-1,[])
        beste=sorted((kandidaten[q]for q in beste),key=lambda p:(round(math.dist((x,z),p["tuer"]),3),p["x"],p["z"]))
        for i,p in enumerate(beste,1):p['id']=i
        return beste
