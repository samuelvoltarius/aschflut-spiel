"""Bodenkarte haus_platz (4 x 4 m, 4096²): obere Hälfte Kopfsteinpflaster in Segmentbögen, untere Hälfte Steinplatten.
Beide Hälften kacheln in x alle 4 m und in y alle 2 m. python platzatlas.py"""
import numpy as np,os
from scipy.spatial import cKDTree
from PIL import Image
import atlas as A
from atlas import nz,ss,mi,F,weich,PX,W,AUS,CC0
H=2048
def zellen(P,wx=1.,wy=1.):
    """Abstand zur Zellgrenze (m) und Zellnummer, kachelnd in 4 x 2 m."""
    Q=np.concatenate([P+np.array([a*4,b*2]) for a in(-1,0,1) for b in(-1,0,1)]);n=len(P);T=cKDTree(Q*[wx,wy]);y,x=np.mgrid[:H,:W].astype(np.float32)/PX;k=np.stack([x.ravel()+.5/PX,y.ravel()+.5/PX],1)
    st=[]
    for i in range(0,len(k),1<<20):
        d,j=T.query(k[i:i+(1<<20)]*[wx,wy],k=3);a,b,c=(Q[j[:,q]]*[wx,wy] for q in range(3));p=k[i:i+(1<<20)]*[wx,wy];f=lambda u:((u+a)/2-p);g=lambda u:np.abs((f(u)*(u-a)).sum(1))/np.maximum(np.linalg.norm(u-a,axis=1),1e-6);g1,g2=g(b),g(c);m=np.minimum(g1,g2)-.35*np.exp(-np.abs(g1-g2)/.006)*.006;st.append(np.stack([m,j[:,0]%n],1))
    st=np.concatenate(st).astype(np.float32);return st[:,0].reshape(H,W),st[:,1].reshape(H,W).astype(int)
def karte(P,wx,wy,fuge,wolb,farben,saat,rauh):
    d,z=zellen(P,wx,wy);r=np.random.default_rng(saat);n=len(P);d=d+.0035*nz(H,W,.02,.02,saat+1,2.2)
    st=ss(fuge*.45,fuge*1.5,d);dom=1-np.exp(-np.maximum(d-fuge*.5,0)/wolb);kipp=r.normal(0,.0016,(n,2));y,x=np.mgrid[:H,:W].astype(np.float32)/PX
    px,py=P[z,0],P[z,1];dx=(x-px+2)%4-2;dy=(y-py+1)%2-1;hoch=r.normal(0,.0022,n)[z]
    fein=nz(H,W,.004,.004,saat+2,1.9);mittel=nz(H,W,.03,.03,saat+3,2.4)
    h=st*(.013*dom+hoch+(kipp[z,0]*dx+kipp[z,1]*dy)*8+rauh*(.0009*mittel+.00035*fein))-(1-st)*(.010+.0015*fein)
    k=r.integers(0,len(farben),n);C=np.array([F(*f) for f in farben],np.float32)[k]*r.uniform(.80,1.14,n)[:,None].astype(np.float32);c=C[z]*(1+.07*mittel+.05*fein)[...,None]*(1+.06*nz(H,W,.35,.35,saat+4,2.6))[...,None]
    c=c*(1+.16*(dom-.6)*st)[...,None] # Kuppen blank gelaufen
    c=mi(c,F(66,56,43)*(1+.12*fein[...,None]),1-st);m=ss(.75,1.7,nz(H,W,.22,.22,saat+5,2.5)+.5*mittel)*(ss(fuge*3.2,fuge*.4,d)*.95+.05);c=mi(c,F(72,78,36)*(1+.16*fein[...,None]),np.clip(m,0,1)*.85)
    gl=np.clip(.26+.20*dom*st+.05*mittel-.16*(1-st)-.10*m,.05,.7);ao=np.clip(.42+.58*ss(-.2*fuge,fuge*2.6,d),0,1);return c,h,gl,ao
def kopfstein(saat=3):
    r=np.random.default_rng(saat);P=[];zeil=20;dz=2/zeil
    for i in range(zeil):
        for k in range(4): # Bögen von 1 m Breite
            m=10
            for j in range(m):x=(j+.5+(.5 if i%2 else 0))/m;P.append((k+(x%1.)+r.normal(0,.008),(i*dz-.21*(1-(2*(x%1.)-1)**2)+r.normal(0,.006))%2))
    return karte(np.array(P),1.,1.,.0075,.014,[(132,124,110),(116,110,100),(146,134,112),(104,102,98),(136,116,94)],saat,1.)
def platten(saat=11):
    r=np.random.default_rng(saat);y,x=np.mgrid[:H,:W].astype(np.float32)/PX;hs=[.42,.36,.46,.38,.38];d=np.full((H,W),9.,np.float32);z=np.zeros((H,W),int);n=0;P=[];y0=0;wel=.006*nz(H,W,.12,.12,saat,2.6)
    for h in hs:
        ws=r.uniform(.42,.86,7);ws*=4/ws.sum();x0=r.uniform(0,4)
        for w in ws:
            dx=np.abs((x+wel-x0-w/2+2)%4-2);dy=np.abs((y+wel*.7-y0-h/2+1)%2-1);e=np.minimum(w/2-dx,h/2-dy);m=e>0;d=np.where(m,e,d);z=np.where(m,n,z);P.append(((x0+w/2)%4,y0+h/2));n+=1;x0+=w
        y0+=h
    d=np.where(d>8,0,d);global zellen;alt=zellen;zellen=lambda *a:(d,z)
    try:return karte(np.array(P),1,1,.007,.012,[(150,140,122),(136,128,114),(160,148,124),(126,120,110)],saat,1.7)
    finally:zellen=alt
if __name__=='__main__':
    a,b=kopfstein(),platten();c,h,g,ao=(np.concatenate(q) for q in zip(a,b));gy,gx=np.empty_like(h),(np.roll(h,-1,1)-np.roll(h,1,1))*PX/2
    for q in(slice(0,H),slice(H,2*H)):gy[q]=(np.roll(h[q],-1,0)-np.roll(h[q],1,0))*PX/2
    n=np.stack([-gx,gy,np.ones_like(h)],-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    im=lambda q:Image.fromarray(np.clip(q*255+.5,0,255).astype(np.uint8));im(c).save(AUS+'/haus_platz_c.jpg',quality=93);im(n*.5+.5).save(AUS+'/haus_platz_n.jpg',quality=94)
    hn=(h-h.min())/(h.max()-h.min());im(np.stack([0*h,ao,hn,g],-1)).save(AUS+'/haus_platz_m.png');np.save(os.path.join(os.path.dirname(AUS.rstrip('/')),'..','..','..','Pruefung','haeuser-arbeit','platz_h.npy'),h[::8,::8].astype(np.float32));print('PLATZ',h.min(),h.max(),c.mean((0,1)))
