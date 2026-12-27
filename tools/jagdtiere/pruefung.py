"""Abstände am verformten, aus dem Spiel-Binärformat geladenen Netz."""
from form import *
from ansicht import bild
from scipy.spatial.transform import Rotation
from scipy.spatial import ConvexHull
from PIL import Image,ImageDraw
from collections import defaultdict
import argparse

class Daten:
    def __init__(self,typ):
        self.typ=typ
        with open(DATA/f'Wild{typ}.bin','rb') as f:
            def lese(fmt):
                return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
            sig,n,ng=lese('4sii')
            assert sig==b'AWD3'
            self.namen=[];p=[]
            for j in range(n):
                self.namen.append(f.read(lese('B')[0]).decode('ascii'))
                p.append(lese('3f'))
            self.bind=np.asarray(p)
            self.netze={}
            for j in range(ng):
                art,z,n,k=lese('4i')
                def daten(dt,r,zahl=n):return np.frombuffer(f.read(np.dtype(dt).itemsize*r*zahl),dtype=dt).reshape(-1,r)
                p=daten('<f4',3)
                norm=daten('<i2',3)/32767.
                farbe=daten('u1',4)
                uv=daten('<f4',2)
                mat=daten('u1',4)/v(1,255,255,255)
                gew=daten('u1',3)/v(1,1,255)
                idx=daten('<i4',3,k//3)
                assert idx.min()>=0 and idx.max()<len(p) and np.isfinite(p).all()
                self.netze[art,z]=p,norm,farbe,uv,mat,gew,idx
            assert not f.read(1)
    def auswahl(self,art,bruch=False):
        namen=[k for k in self.netze if (k[0]&art) and k[1]!=(HEIL if bruch else BRUCH)]
        return Modell.vereinigt(self,namen)

class Lauf:
    def __init__(self,daten,k,hz,hang=False,elite=False,muster=0):
        self.d=daten;self.k=k;self.hz=hz;self.hang=hang
        self.maske=BOSS if k>=9 else (1<<(k%3))+(ELITE if elite else 0)
        self.n=daten.namen
        datei='gang'+str(k)+'_'+str(hz)+('_hang' if hang else '')+('_elite' if elite else '')+('_aktion'+str(muster) if muster else '')+'.bin'
        with open(HERE/datei,'rb') as f:
            n,m,self.skala=struct.unpack('<iif',f.read(12))
            rohdaten=np.fromfile(f,'<f4').reshape(m,9+7*n)
        self.t=rohdaten[:,0];self.ort=rohdaten[:,1:4];self.winkel=rohdaten[:,4];self.licht=rohdaten[:,5:9]
        self.p=rohdaten[:,9:].reshape(m,n,7)[:,:,:3]
        self.dreh=Rotation.from_quat(rohdaten[:,9:].reshape(m,n,7)[:,:,3:].reshape(-1,4)).as_matrix().reshape(m,n,3,3)
        self.welt=Rotation.from_euler('y',-self.winkel).as_matrix()
    def form(self,zeit):
        i=int(round(zeit*self.hz))
        pos,norm,f,t,u,g,idx=self.d.auswahl(self.maske,zeit>=5.7)
        a,b=g[:,:2].astype(int).T
        w=g[:,2:3]
        def sk(k):
            d=self.dreh[i,k]
            return self.p[i,k]+np.einsum('ijk,ik->ij',d,pos-self.d.bind[k]),np.einsum('ijk,ik->ij',d,norm)
        ap,an=sk(a);bp,bn=sk(b)
        return mix(ap,bp,w),unit(mix(an,bn,w)),f,t,u,g,idx
    def zeige(self,probe,breite=420,hoehe=399,name=None):
        out=Image.new('RGB',(breite*len(probe),hoehe*2))
        for j,t in enumerate(probe):
            netz=self.form(t)
            for i,w in enumerate([20,74]):
                out.paste(bild(netz,w,7,breite,hoehe),(j*breite,i*hoehe))
        out.save(HERE/((name or 'pose'+str(self.k))+'.png'))
    def boden(self,p):
        if self.hang:return .199*np.sin(.77*p[...,0]-.76*p[...,2])
        return np.zeros(p.shape[:-1])
    def messen(self,bericht=False):
        pos,_,_,_,_,g,_=self.d.auswahl(self.maske)
        id1=np.where(g[:,2]>.5,g[:,1],g[:,0]).astype(int)
        tief={};vorher={};namen=self.n
        for j,name in enumerate(namen):
            teil=pos[id1==j]
            if len(teil)<4:continue
            hull=ConvexHull(teil)
            p=teil[hull.vertices]-self.d.bind[j]
            y=self.p[:,j,None]+p@self.dreh[:,j].transpose(0,2,1)
            welt=y@self.welt.transpose(0,2,1)*self.skala+self.ort[:,None]
            tief[name]=(welt[:,:,1]-self.boden(welt)).min(1)
            if name.endswith('3') and name.startswith(('vor','hinter')):
                fuss=self.p[:,j]-self.dreh[:,j,:,1]*self.d.bind[j,1]
                vorher[name]=np.einsum('ijk,ik->ij',self.welt,fuss)*self.skala+self.ort
        lauf=(self.t>=1.35)&(self.t<2.87)
        leben=self.t<5.7
        gleiten=[];abstand=[];werte=[]
        for name,f in vorher.items():
            aktiv=lauf&(tief[name]<.009)
            x=np.linalg.norm(np.diff(f[:,[0,2]],axis=0),axis=1)
            gleiten.extend(x[aktiv[1:]&aktiv[:-1]])
            abstand.extend(tief[name][aktiv])
            werte.append(tief[name])
        bodenfehler=np.min(abstand)
        schweben=np.min(werte,axis=0)[lauf].max()
        tiefe=[(a[leben].min(),k,self.t[np.argmin(a[leben])]) for k,a in tief.items() if not k.startswith(('hinter','vor'))]
        unten=min(tiefe)
        maxschritt=max(gleiten)
        if bericht:
            print(self.k,'Hz',self.hz,'Unterkante ohne Beine',unten,'Fuß Y',round(bodenfehler,4),'Schweben',round(schweben,4),'Rutschen 95%',round(np.percentile(gleiten,95),5),'max',round(maxschritt,5))
            for name in sorted(tief):
                if not name.startswith(('vor','hinter')):
                    print(name, ' '.join(f'{tief[name][(self.t>=a)&(self.t<b)].min():.3f}' for a,b in [(0,1),(1,3),(3,4),(4,5),(5,5.7),(5.7,7),(7,8)]))
        return unten,bodenfehler,schweben,np.percentile(gleiten,95),maxschritt

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--alle',action='store_true');parser.add_argument('--bild',action='store_true')
    parser.add_argument('--detail',action='store_true');parser.add_argument('--hang',action='store_true')
    parser.add_argument('--art',nargs='+',type=int,default=[9,10,11])
    a=parser.parse_args()
    dinge=[Daten(k) for k in range(3)]
    for k in range(12) if a.alle else a.art:
        an=dinge[k-9 if k>=9 else k//3]
        for hz in ([30,60,120] if a.alle and not a.hang else [60]):
            lauf=Lauf(an,k,hz,hang=a.hang)
            if a.bild and hz==60:lauf.zeige([.27,1.51,3.8,4.12,6.1])
            mn,b,s,g,x=lauf.messen(a.detail)
            print(f'{k:2}  {hz:3} Hz    min {mn[0]:.4f} m {mn[1]:12} bei {mn[2]:.2f}s    Stand {b:.4f} m    Flug {s:.4f} m    Rutschen {g:.5f}/{x:.5f} m')

