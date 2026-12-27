"""Kleiner Hochlandfalter. Ober- und Unterseiten haben verschiedene Zeichnungen."""
from formen import *
from scipy.interpolate import PchipInterpolator

def falter(m,stufe):
    m.gelenk('rumpf',(0,0,0))
    m.rohr('rumpf',[(0,0,-.013,.0022,.0023),(0,0,-.007,.0031,.0033),(0,0,0,.0027,.0024),
         (0,-.0006,.009,.0018,.0018),(0,-.0012,.017,.0009,.0008)],0x43332a,FELL,n=9,quer=X,fein=2,
         verlauf=[0x302523,0x704638,0x47312c,0x9a6b45,0x613b29])
    for s,k in SEITEN:
        b=m.gelenk('flug'+k,(s*.0017,0,-.002))
        m.ei('rumpf',(s*.0015,.0003,-.0119),(.0011,.0013,.0015),0x241e20,AUGE,n=7,lat=6)
        m.faden('rumpf',(s*.001,.001,-.012),(s*.003,.004,-.016),(s*.007,.005,-.024),.00046,0x2d2018)
        m.ei('rumpf',(s*.007,.005,-.024),(.00054,.00054,.0012),0x8c633e,HORN,n=6,lat=5)
        for j in range(3):
            z=-.008+j*.003
            m.faden('rumpf',(0,0,z),(s*.003,-.002,z+.001),(s*.004,-.004,z+.003),.00036,0x2e211d)
        for hinten in (False,True):
            # Die Koordinaten der Membran folgen der Spannweite und der Flügeltiefe.
            if hinten:
                rand=[(0,-.005,.011),(.34,-.004,.022),(.71,-.002,.021),(.89,.0007,.017),(1,.006,.008)]
                breite=.032
            else:
                rand=[(0,-.009,.004),(.41,-.017,.009),(.7,-.023,.007),(.92,-.023,.004),(1,-.018,-.015)]
                breite=.041
            ort,a,d=np.array(rand).T
            u0,u1=PchipInterpolator(ort,a),PchipInterpolator(ort,d)
            n,l=13,10
            u,t=[q.ravel() for q in np.meshgrid(np.linspace(0,1,n),np.linspace(0,1,l),indexing='ij')]
            x=.00171+u*breite
            z=u0(u)+(u1(u)-u0(u))*t
            z+=.00069*np.sin(23*u)*t**4
            y=.00094*np.sin(t*pi)+.00191*u+.00036*np.sin(u*19)*t**2-(.001 if hinten else 0)
            q=np.arange(n*l).reshape(n,l)[:-1,:-1].ravel()
            tri=np.vstack([np.column_stack([q,q+1,q+l]),np.column_stack([q+1,q+1+l,q+l])])
            for seite in (1,-1):
                p=np.stack([x*s,y+seite*.000077,z],axis=1)
                tex=np.stack([u,t],axis=1)
                fleck=np.clip(.662+u*.415+np.sin(t*7)*.095,0,1)
                rand=np.maximum.reduce([u,1-t*.944,t])
                rot=mix(v(75,41,23),v(209,108,38) if hinten else v(236,137,47),fleck[:,None])
                farbe=mix(rot,v(53,38,33),smooth((rand-.802)/.081)[:,None])
                if seite==-1:farbe=mix(farbe,v(111,88,67),.482)
                f=np.column_stack([farbe,np.full(len(p),255. if hinten else 0.)])
                g=np.tile(v(list(m.knochen).index(b),list(m.knochen).index(b),0.),(len(p),1))
                stoff=np.tile(v(KRISTALL,.043,.66,1.),(len(p),1))
                ix=tri[:,::(1 if s==seite else -1)].copy()
                m.gruppen.setdefault(m.gruppe,[]).append((p,f,tex,stoff,g,ix))

