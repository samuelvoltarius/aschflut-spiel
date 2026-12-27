"""Handgezeichnete Schnitte der Kleintiere. Ursprung auf dem Boden, Nase in -Z."""
from pathlib import Path
import sys, os, io, struct
HERE=Path(__file__).resolve().parent
sys.dont_write_bytecode=True
os.environ['NUMBA_CACHE_DIR']=str(HERE)
sys.path.insert(0,str(HERE.parent/'jagdtiere'))
from form import Modell, v, X, Y, Z, SEITEN, unit, mix, c, tint, smooth, ao, DATA, HAUT, PLATTE, FEDER, FELL, HORN, KRISTALL, AUGE, MOOS
import numpy as np
from math import pi, cos, sin, sqrt
from ansicht import bild
from PIL import Image,ImageDraw

class Tier(Modell):
    def __init__(self,typ,fern):
        super().__init__(typ,fern)
        self.fern=fern
    def haut(self,licht):
        self.formen(False)
        p,n,f,t,u,g,i=self.auswahl()
        assert len(p)<65000
        assert np.isfinite(p).all() and np.isfinite(n).all()
        assert np.max(np.abs(p))<1.2
        if licht:u[:,3]=ao(p*(8 if self.typ!=2 else 35),n,i,zahl=30 if self.fern else 50)
        return p,n,f,t,u,g,i
    def faden(self,b,p,q,h,r,farbe,art=HORN,n=5):
        self.rohr(b,[(*p,r*.64),(*q,r),(*h,r*.27)],farbe,art,n=n,fein=2)
    def feder(self,b,p,q,h,r,d,farbe,quer,spitze=None,fein=1,volumen=1):
        p,q,h=map(np.asarray,(p,q,h))
        knoten=[(*p,r*.22,d*.731),(*mix(p,q,.493),r*.78,d*.94),
                (*q,r,d),(*mix(q,h,.565),r*.901,d*.61),(*mix(q,h,.87),r*.55,d*.43),(*h,.00053,.00056)]
        spitze=spitze or tint(farbe,1.14)
        self.rohr(b,knoten,farbe,FEDER,n=8,quer=quer,fein=fein,form=.87,ader=.55,wulst=.11,
                  verlauf=[tint(farbe,.64),farbe,tint(farbe,1.054),spitze],
                  licht=lambda u,x,y:.947+.073*(-abs(x)+.9)*volumen+.051*y)
    def haar(self,b,p,q,h,r,d,farbe,quer,art=FELL):
        self.blatt(b,p,q,h,r,d,farbe,art,quer=quer,n=6,fein=1,spitze=tint(farbe,1.13),form=.82)
    def auge(self,b,p,normal,r,ring,iris,schwarz):
        norm=unit(np.asarray(normal));p=np.asarray(p)
        self.ei(b,p-norm*r*.38,(r*1.12,r*1.4,r*.869),ring,FELL,richtung=norm,quer=Y,n=13,lat=7)
        self.ei(b,p,(r*.85,r*1.014,r*.784),iris,AUGE,richtung=norm,quer=Y,n=15,lat=9)
        self.ei(b,p+norm*r*.414,(r*.624,r*.708,r*.451),schwarz,AUGE,richtung=norm,quer=Y,n=15,lat=7)
        if not self.fern:self.ei(b,p+norm*r*.792+Y*r*.296-Z*r*.26,(r*.121,r*.109,r*.108),c(0xc9d1cb,.07),AUGE,n=7,lat=5)

def variante(art,fern,stufe=0):
    from rabe import rabe
    from hase import hase
    from falter import falter
    m=Tier(art,fern)
    [rabe,hase,falter][art](m,stufe)
    return m

def gruppen(art,fern,licht=True):
    formen=[];daten=[]
    for stufe in ((0,.51,1) if art==0 else (0,)):
        m=variante(art,fern,stufe)
        formen.append(m)
        daten.append(m.haut(licht and stufe==0))
    return formen,daten

def schreiben():
    stream=io.BytesIO()
    out=stream.write
    out(struct.pack('<4si',b'AFV1',5))
    def b8(a):return np.rint(a).clip(0,255).astype('u1').tobytes()
    def b16(a):return np.rint(a).clip(-32767,32767).astype('<i2').tobytes()
    for art,fern in ((0,False),(0,True),(1,False),(1,True),(2,False)):
        formen,daten=gruppen(art,fern)
        m=formen[0]
        p,n,f,t,u,g,i=daten[0]
        out(struct.pack('<6i',art,int(fern),len(m.knochen),len(daten)-1,len(p),i.size))
        for name,ort in m.knochen.items():
            b=name.encode('ascii')
            out(bytes([len(b)]));out(b);out(struct.pack('<3f',*ort))
        out(p.astype('<f4').tobytes());out(b16(n*32767));out(b8(f));out(t.astype('<f4').tobytes())
        out(b8(u*v(1,255,255,255)));out(b8(g*v(1,1,255)));out(i.astype('<u2').tobytes())
        for idx,(p1,n1,f1,t1,u1,g1,i1) in enumerate(daten[1:]):
            assert list(m.knochen)==list(formen[1+idx].knochen)
            assert np.array_equal(i1,i) and np.array_equal(g1,g)
            assert np.max(np.abs(p1-p))<1
            out(b16((p1-p)*32767));out(b16((n1-n)*16383))
        print(art,'fern' if fern else 'nah',len(m.knochen),'Gelenke',len(p),'Punkte',len(i),'Dreiecke')
    pfad=DATA/'Talfauna.bin'
    pfad.write_bytes(stream.getvalue());print(pfad.name,pfad.stat().st_size,'Byte')

def tafel(art,fern=False,gross=False,licht=True):
    formen,daten=gruppen(art,fern,licht)
    w=450 if not gross else 671
    h=353 if not gross else 551
    tafel=Image.new('RGB',(3*w,h*len(daten)))
    for i,netz in enumerate(daten):
        for j,(a,b) in enumerate(((-73,9),(-26,12),(104,48))):
            if art==2:a,b=((-26,48),(10,81),(107,25))[j]
            im=bild(netz,a,b,w,h,False,1.11 if art==0 else .937)
            tafel.paste(im,(j*w,i*h))
    tafel.save(HERE/('tier'+str(art)+('fern' if fern else '')+'.png'))
if __name__=='__main__':
    if len(sys.argv)==1:schreiben()
    else:tafel(int(sys.argv[1]),'fern' in sys.argv,'gross' in sys.argv,'schnell' not in sys.argv)
