"""Parametrische Jagdtiere. Einheiten sind Meter, Blick in Richtung -Z.
Keine Vorlagen oder fremden Geometrien. Die Farbverläufe und Masken bleiben im
Binderaum, auch wenn die Knochen aus Jagdtier.cs die Form verändern.
"""
from pathlib import Path
from math import sin, cos, pi, sqrt, radians
from functools import lru_cache
import struct
import numpy as np
from scipy.interpolate import CubicHermiteSpline
from numba import njit

HERE=Path(__file__).resolve().parent
DATA=HERE.parents[1]/'Unity/Assets/StreamingAssets/Spielraum'
X=np.array([1.,0,0]);Y=np.array([0.,1,0]);Z=np.array([0.,0,1])
SEITEN=((-1,'L'),(1,'R'))
ALLE,NAH,FERN,SCHWER,BOSS,ELITE=31,1,2,4,8,16
IMMER,HEIL,BRUCH=0,1,2
HAUT,PLATTE,FEDER,FELL,HORN,KRISTALL,AUGE,MOOS=range(8)
# Metallanteil und Rauheit
STOFF=[(.17,.61),(.74,.37),(.29,.48),(.03,.78),(.48,.44),(.38,.24),(.08,.14),(.02,.84)]
def v(*a):return np.array(a,float)
def unit(d):
    return d/np.maximum(np.linalg.norm(d,axis=-1,keepdims=True),1.e-10)
def mix(a,b,x):return np.asarray(a)*(1-x)+np.asarray(b)*x
def c(hexwert,licht=0):
    if isinstance(hexwert,(list,tuple,np.ndarray)):
        return np.array(hexwert,float)
    return v((hexwert>>16)&255,(hexwert>>8)&255,hexwert&255,licht*255)
def tint(farb,faktor):return c(farb)*v(faktor,faktor,faktor,1)
def smooth(t):
    t=np.clip(t,0,1)
    return t*t*(3-2*t)
def stufen(q,a):return np.stack([np.interp(q,np.linspace(0,1,len(a)),x) for x in np.asarray(a).T],axis=-1)
def paare(d,u):return np.clip(np.interp(u,*zip(*d)),0,1)

@lru_cache(maxsize=256)
def mantelflaeche(n,l):
    i=np.arange(n*(l-1),dtype=np.int32)
    b=(i//n)*n+(i+1)%n
    j=np.arange(n,dtype=np.int32);k=(j+1)%n
    return np.concatenate([np.stack(f,axis=1) for f in (
        (i,b,i+n),(b,b+n,i+n),
        (j*0+n*l,k,j),(j*0+n*l+1,j+n*(l-1),k+n*(l-1)))])
def querschnitt(werte,fein):
    if fein==1:return werte
    n=len(werte)
    linie=np.r_[0,np.cumsum(np.linalg.norm(np.diff(werte[:,:3],axis=0),axis=1))]
    dif=np.diff(werte,axis=0)/np.diff(linie)[:,None]
    ableitung=np.vstack([dif[0],(dif[1:]+dif[:-1])*.5,dif[-1]])
    u=np.interp(np.linspace(0,n-1,(n-1)*fein+1),np.arange(n),linie)
    return CubicHermiteSpline(linie,werte,ableitung)(u)
class Modell:
    def __init__(self,typ,klein=False):
        self.typ=typ
        self.klein=klein
        self.knochen={}
        self.gruppen={}
        self.rng=np.random.default_rng(74460+typ)
        self.nutze()
    def gelenk(self,name,p):
        assert name not in self.knochen
        self.knochen[name]=np.asarray(p,float)
        return name
    def achse(self,name,*punkte):
        return [self.gelenk(name+str(i),punkt) for i,punkt in enumerate(punkte)]
    def nutze(self,art=ALLE,zustand=IMMER):self.gruppe=(art,zustand)
    def vorderseite(self,knochen=None):
        # Projektion auf die bisherige Haut, damit die Deckfedern weder an den
        # Flanken schweben noch beim Aufrichten in der Brust verschwinden.
        index=list(self.knochen).index(knochen) if knochen is not None else -1
        dreiecke=np.concatenate([p[i] for p,*_,g,i in self.gruppen[self.gruppe]
                              if index<0 or int(g[len(g)//2,0])==index])
        a,b,d=dreiecke.transpose(1,0,2)
        e=b-a;f=d-a
        nenner=e[:,0]*f[:,1]-e[:,1]*f[:,0]
        nenner[abs(nenner)<1.e-10]=np.nan
        def punkt(x,y,h):
            u=((x-a[:,0])*f[:,1]-(y-a[:,1])*f[:,0])/nenner
            z=(e[:,0]*(y-a[:,1])-e[:,1]*(x-a[:,0]))/nenner
            w=(u>=0)&(z>=0)&(u+z<=1)
            if not w.any():return None
            return v(x,y,min((a[:,2]+u*e[:,2]+z*f[:,2])[w])-h)
        return punkt
    def gewichte(self,b,u):
        # Starre Teile oder Mischung zwischen aufeinander folgenden Gelenken
        n=len(u)
        keys=list(self.knochen)
        if isinstance(b,str):b=(b,b,0)
        if isinstance(b,list):
            names=[a[0] for a in b]
            r=np.interp(u,[a[1] for a in b],np.arange(len(b)))
            i=np.minimum(len(b)-2,np.floor(r).astype(int))
            mix=r-i
            ids=np.array([keys.index(name) for name in names])
            a,b=ids[i],ids[i+1]
        else:
            a,b,mix=b
            a,b=keys.index(a),keys.index(b)
            if callable(mix):mix=mix(u)
        return np.stack(np.broadcast_arrays(a,b,np.clip(mix,0,1),np.zeros(n))[:3],axis=1)
    def rohr(self,b,punkte,farbe,art=HAUT,*,n=10,fein=2,quer=X,form=1,ader=0,rippen=0,
             verlauf=None,licht=None,falte=None,glanz=None,rau=None,uv=1,wulst=0,sohle=False):
        """Gezogene, entlang eines Bogens parallel transportierte Querschnitte.
        Erster Radius in Breitenrichtung, zweiter quer dazu, Farbe in sRGB.
        """
        if self.klein:
            fein=min(fein,2 if n>14 else 1)
            n=max(5,int(n*.67))
        p=querschnitt(np.array([(*r[:3],r[3],r[4] if len(r)>4 else r[3]) for r in punkte]),fein)
        l=len(p)
        pos=p[:,:3]
        uvw=np.linspace(0,1,l)
        d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pos,axis=0),axis=1))]
        richtung=unit(np.gradient(pos,axis=0))
        if sohle:richtung[-2:]=-Y
        breite=np.empty_like(pos);k=np.asarray(quer)
        if abs(np.dot(unit(k),richtung[0]))>.965:
            k=Y if abs(richtung[0,1])<.85 else Z
        for i,t in enumerate(richtung):
            k=k-np.dot(k,t)*t
            k=k/max(1e-8,np.linalg.norm(k));breite[i]=k
        hoehe=np.cross(richtung,breite)
        a=np.arange(n)*2*pi/n
        def pot(t):return np.sign(t)*abs(t)**form
        x=pot(np.cos(a))[None,:];y=pot(np.sin(a))[None,:]
        s=uvw[:,None]
        fal=1.-rippen*(.5-.5*np.cos(a*max(3,n//3)+s*2.7))
        px=x*fal
        py=y*fal*(1.+ader*np.maximum(0,1.-abs(x)*3.2))
        if wulst: py+=wulst*(1.-x*x)
        if falte: px,py=falte(s,a[None,:],px,py)
        ax,ay=np.maximum(p[:,3:].T,.00041)
        xyz=(pos[:,None]+(breite*ax[:,None])[:,None]*px[...,None]+(hoehe*ay[:,None])[:,None]*py[...,None])
        xyz=np.vstack([xyz.reshape(-1,3),pos[0],pos[-1]])
        # Metrische Koordinaten für Haut, Horn, Federkiel und Fell.
        tex=np.stack([np.broadcast_to(z,(l,n)) for z in (x*ax[:,None],d[:,None])],axis=-1)*uv
        farbe=np.broadcast_to(c(farbe),(l,n,4)).copy()
        if verlauf is not None:
            farbe[:]=stufen(uvw,[c(f) for f in verlauf])[:,None]
        hell=1.+(.05*y+.022*np.sin(3*a[None,:]+2.7*s))
        if licht is not None:hell*=licht(s,x,y)
        farbe[:,:,:3]*=hell[...,None]
        def caps(q):return np.vstack([q.reshape(-1,q.shape[-1]),q[0].mean(0),q[-1].mean(0)])
        a0=STOFF[art]
        zusatz=np.tile(v(art,glanz if glanz is not None else a0[0],rau if rau is not None else a0[1],1.),(len(xyz),1))
        b=self.gewichte(b,uvw);sk=np.vstack([b.repeat(n,0),b[0],b[-1]])
        self.gruppen.setdefault(self.gruppe,[]).append((xyz,caps(farbe),caps(tex),zusatz,sk,mantelflaeche(n,l)))
    def ei(self,b,p,r,farbe,art=HAUT,*,richtung=Z,quer=X,n=12,lat=7,**kw):
        d=unit(np.asarray(richtung))
        t=np.linspace(-pi/2+.065,pi/2-.065,lat)
        self.rohr(b,[(*np.add(p,d*r[2]*sin(a)),r[0]*cos(a),r[1]*cos(a)) for a in t],
                  farbe,art,n=n,fein=1,quer=quer,**kw)
    def zahn(self,b,p,q,h,r,farbe,art=HORN,*,n=8,spitze=None,fein=1,**kw):
        p,q,h=map(np.asarray,(p,q,h))
        self.rohr(b,[(*p,r*.88),(*mix(p,q,.32),r),(*q,r*.67),(*mix(q,h,.61),r*.29),(*h,r*.024)],
                  farbe,art,n=n,fein=fein,verlauf=[farbe,farbe,spitze if spitze is not None else tint(farbe,1.57)],**kw)
    def blatt(self,b,p,q,h,r,d,farbe,art=FEDER,*,n=8,spitze=None,fein=1,quer=X,**kw):
        p,q,h=map(np.asarray,(p,q,h))
        knoten=[(*p,r*.29,d*.46),(*mix(p,q,.39),r*.87,d*.87),(*q,r,d),(*mix(q,h,.58),r*.57,d*.54),(*h,r*.023,d*.048)]
        self.rohr(b,knoten,farbe,art,n=n,fein=fein,quer=quer,
                  verlauf=[tint(farbe,.64),farbe,spitze if spitze is not None else tint(farbe,1.16)],**kw)
    def strich(self,b,punkte,r,farbe,art=KRISTALL,*,n=6,fein=1,**kw):
        if self.klein and r<.016 and art!=AUGE:return
        self.rohr(b,[(*q,r*f) for q,f in zip(punkte,np.interp(np.linspace(0,1,len(punkte)),[0,.23,.74,1],[.21,1,.91,.14]))],
                  farbe,art,n=n,fein=fein,**kw)
    def daten(self):
        for key,teile in self.gruppen.items():
            pos,farb,tex,kanal,w,k=zip(*teile)
            p=np.vstack(pos)
            ix=np.vstack([i+offset for i,offset in zip(k,np.r_[0,np.cumsum([len(x) for x in pos])])]).astype(np.int32)
            n=np.zeros_like(p)
            a,b,d=p[ix].transpose(1,0,2)
            fn=unit(np.cross(b-a,d-a))
            for j in range(3):np.add.at(n,ix[:,j],fn)
            n=unit(n)
            assert np.isfinite(p).all() and np.min(np.linalg.norm(n,axis=1))>.99,key
            yield key,(p,n,np.vstack(farb),np.vstack(tex),np.vstack(kanal),np.vstack(w),ix)
    def formen(self,licht=True):
        self.netze=dict(self.daten())
        if licht:
            # Sichtbarkeit je Gruppe nur mit passender Silhouette berechnen.
            basis=[k for k in self.netze if (k[0]&BOSS) and k[1]!=BRUCH]
            paare=list(basis)+[k for k in self.netze if k not in basis]
            p,n,_,_,_,_,ix=self.vereinigt(paare)
            lichtwert=ao(p,n,ix[:sum(len(self.netze[k][-1]) for k in basis)])
            j=0
            for key in paare:
                f=self.netze[key][4];f[:,3]=lichtwert[j:j+len(f)];j+=len(f)
        return self
    def vereinigt(self,namen):
        daten=list(zip(*(self.netze[k] for k in namen)))
        ix=np.vstack([i+j for i,j in zip(daten[-1],np.r_[0,np.cumsum([len(q) for q in daten[0]])])]).astype(np.int32)
        return tuple(np.vstack(d) for d in daten[:-1])+(ix,)
    def auswahl(self,art=BOSS,kaputt=False):
        return self.vereinigt([k for k in self.netze if (k[0]&art) and k[1]!=(HEIL if kaputt else BRUCH)])
    def schreibe(self,klein=None):
        import io
        stream=io.BytesIO()
        out=stream.write
        netze=self.netze
        if klein is not None:
            assert list(self.knochen)==list(klein.knochen)
            assert all(np.allclose(self.knochen[k],klein.knochen[k]) for k in self.knochen)
            netze={}
            for m,mask in [(self,BOSS),(klein,ALLE^BOSS)]:
                gruppen={}
                for art,flag in m.netze:
                    if art&mask:gruppen.setdefault((art&mask,flag),[]).append((art,flag))
                for schluessel,namen in gruppen.items():
                    netze[schluessel]=m.vereinigt(namen)
        out(struct.pack('<4sii',b'AWD3',len(self.knochen),len(netze)))
        for k,pos in self.knochen.items():
            s=k.encode('ascii');out(bytes([len(s)]));out(s);out(struct.pack('<fff',*pos))
        def bytes8(a):return np.rint(a).clip(0,255).astype('u1').tobytes()
        for (art,flag),(p,n,f,t,u,g,i) in netze.items():
            out(struct.pack('<4i',art,flag,len(p),i.size))
            out(p.astype('<f4').tobytes());out(np.rint(n*32767).astype('<i2').tobytes())
            out(bytes8(f));out(t.astype('<f4').tobytes())
            out(bytes8(u*v(1,255,255,255)));out(bytes8(g*v(1,1,255)))
            out(i.astype('<i4').tobytes())
        datei=DATA/f'Wild{self.typ}.bin'
        datei.write_bytes(stream.getvalue())
        p,*_,ix=self.auswahl()
        print(datei.name, len(p),'Punkte',len(ix),'Dreiecke',len(self.knochen),'Knochen',len(stream.getvalue()),'Byte')
        for art in [NAH,FERN,SCHWER,SCHWER|ELITE,BOSS]:
            p,*_,ix=(self if art==BOSS or klein is None else klein).auswahl(art)
            print(f'  Variante {art}   {len(ix):6} Dreiecke   {p.min(0).round(3)} / {p.max(0).round(3)}')
        return datei


@njit(cache=True)
def zbild(bild,xyz,ind,anteil,farbige_pixel):
    """Orthographischer Z-Puffer, auch für unabhängige Formprüfungen."""
    h,w=bild.shape
    for nr in range(len(ind)):
        i,j,k=ind[nr];x0,y0,z0=xyz[i];x1,y1,z1=xyz[j];x2,y2,z2=xyz[k]
        xA=x1-x0;yA=y1-y0;xB=x2-x0;yB=y2-y0
        det=xA*yB-yA*xB
        if abs(det)<.00001:continue
        for y in range(max(0,int(np.ceil(min(y0,y1,y2)))),min(h,1+int(max(y0,y1,y2)))):
            for x in range(max(0,int(np.ceil(min(x0,x1,x2)))),min(w,1+int(max(x0,x1,x2)))):
                u=((x-x0)*yB-(y-y0)*xB)/det;v=((y-y0)*xA-(x-x0)*yA)/det
                if u<0 or v<0 or u+v>1:continue
                z=z0+u*(z1-z0)+v*(z2-z0)
                if z>bild[y,x]:
                    bild[y,x]=z
                    if farbige_pixel:
                        anteil[y,x,0]=nr;anteil[y,x,1]=u;anteil[y,x,2]=v
def ao(p,n,ix,zahl=46):
    # Halbkugelintegral mit Vogel-Spirale über die ganze Einheitskugel.
    summe=np.zeros(len(p));faktoren=np.zeros(len(p));w=690
    for i in range(zahl):
        a=i*pi*(3-sqrt(5));h=(2*i+1)/zahl-1
        licht=v(cos(a)*sqrt(1-h*h),h,sin(a)*sqrt(1-h*h))
        links=unit(np.cross(Y,licht));oben=np.cross(licht,links)
        q=p@np.stack([links,oben,licht]).T
        a0=q[:,:2].min(0);a1=q[:,:2].max(0)
        q[:,:2]=2+(q[:,:2]-a0)/(a1-a0)*(w-5)
        z=np.full((w,w),-100.)
        zbild(z,q,ix,np.empty((1,1,1)),False)
        x,y=np.rint(q[:,:2]).astype(int).T
        abstand=z[y,x]-q[:,2]
        mu=np.maximum(0,n@licht)
        gewicht=mu*(.75+.25*h)
        summe+=gewicht*smooth((abstand-.007-.02*(1-mu))/.042)
        faktoren+=gewicht
    return np.clip(1.-.84*summe/np.maximum(.001,faktoren),.2,1.)

