# Kachelbare Oberflaechen fuer die Figuren, alles gerechnet. python gewebe.py ZIELORDNER
# je Stoff: _c Farbe (um Weiss, wird mit der Stofffarbe malgenommen), _n Normale (OpenGL), _m Maske (R Metall, G Verdeckung, B Hoehe, A Glaette)
import numpy as np,sys,os
from PIL import Image
from numpy.fft import fft2,ifft2,fftfreq
Z=sys.argv[1];os.makedirs(Z,exist_ok=True);N=1024;rng=np.random.default_rng(3)
fx,fy=np.meshgrid(fftfreq(N)*N,fftfreq(N)*N);fr=np.hypot(fx,fy)
def band(a,b,rich=None):
    w=np.exp(-(fr/b)**2)*(1-np.exp(-(fr/a)**2))
    if rich is not None:w=w*rich
    x=np.real(ifft2(fft2(rng.standard_normal((N,N)))*w));return x/x.std()
def weich(x,s):return np.real(ifft2(fft2(x)*np.exp(-2*(np.pi*fr*s/N)**2)))
def norm(x,a=1,b=99):l,h=np.percentile(x,(a,b));return np.clip((x-l)/(h-l),0,1)
def schreib(n,h,mm,kachel_mm,farbe,glatt,ao=None):
    "h Hoehe 0..1, mm Tiefe, kachel_mm Kantenlaenge"
    px=kachel_mm/N;gx=(np.roll(h,-1,1)-np.roll(h,1,1))*mm/(2*px);gy=(np.roll(h,-1,0)-np.roll(h,1,0))*mm/(2*px);v=np.stack([-gx,gy,np.ones_like(h)],2);v/=np.linalg.norm(v,axis=2,keepdims=True)
    if ao is None:ao=np.clip(1-1.6*np.maximum(weich(h,9)-h,0),.35,1)
    S=lambda x,f:Image.fromarray((np.clip(x,0,1)*255+.5).astype('u1')).save(f'{Z}/{n}_{f}.png')
    S(farbe if farbe.ndim==3 else np.repeat(farbe[:,:,None],3,2),'c');S(v*.5+.5,'n');S(np.stack([np.zeros_like(h),ao,h,np.clip(glatt,0,1)],2),'m');print(n,kachel_mm,'mm')
y,x=np.mgrid[0:N,0:N]/N
def faden(k,bindung,dick,wirr):
    "Gewebe mit k Faeden; bindung(i,j) = Kette oben"
    wx=x+wirr*band(1,5)/k*.10;wy=y+wirr*band(1,5)/k*.10;i=np.floor(wx*k).astype(int)%k;j=np.floor(wy*k).astype(int)%k;u=(wx*k)%1-.5;v=(wy*k)%1-.5
    sk=1+dick*rng.standard_normal(k)[i];ss=1+dick*rng.standard_normal(k)[j];rk=np.sqrt(np.clip(1-(u/(.5*sk))**2,0,1));rs=np.sqrt(np.clip(1-(v/(.5*ss))**2,0,1))
    ob=bindung(i,j);kette=rk*(np.where(ob,.62+.38*np.cos(v*np.pi),.34*np.ones_like(v)));schuss=rs*(np.where(~ob,.62+.38*np.cos(u*np.pi),.34*np.ones_like(u)));return np.maximum(kette,schuss),np.where(kette>schuss,rng.standard_normal(k)[i],rng.standard_normal(k)[j]),kette>schuss
faser=lambda w,a=.10:band(60,330,np.exp(-((np.abs(np.arctan2(fy,fx))-w)/a)**2))
# Leinen, 72 Faeden auf 60 mm, ungleiche Garnstaerke
h,t,k=faden(72,lambda i,j:(i+j)%2==0,.16,1.);h=norm(h+.05*np.where(k,faser(0),faser(np.pi/2)));kn=norm(band(2,40,np.exp(-(fy/3)**2))+band(2,40,np.exp(-(fx/3)**2)),50,99.7)
schreib('leinen',h,.24,60,np.clip(.82+.018*t+.10*(h-.5)+.02*band(20,200),0,1),.16+.10*h)
# Wolltuch, Koeper 2/2, leicht gewalkt
h,t,k=faden(64,lambda i,j:(i+j)%4<2,.12,1.6);fl=band(50,260);h=norm(weich(h,1.6)+.11*fl)
schreib('wolle',h,.42,64,np.clip(.74+.020*t+.16*(h-.5)+.045*fl,0,1),.08+.06*h)
# Leder: Narben aus Zellen, Knitter, Kratzer
def zellen(n,s=1.):
    p=rng.random((n,2));from scipy.spatial import cKDTree
    q=np.concatenate([p+[a,b] for a in(-1,0,1) for b in(-1,0,1)]);d,_=cKDTree(q).query(np.stack([x.ravel(),y.ravel()],1),k=2);return ((d[:,1]-d[:,0])*np.sqrt(n)).reshape(N,N),(d[:,0]*np.sqrt(n)).reshape(N,N)
g1,_=zellen(5200);g2,_=zellen(900);kn=np.abs(band(2,14));h=norm(np.clip(g1*2.2,0,1)*.42+np.clip(g2*3,0,1)*.24+.30*np.clip(kn*1.8,0,1)+.05*band(8,60));kr=norm(np.abs(band(6,120,np.exp(-((np.abs(np.arctan2(fy,fx))-1.1)/.07)**2))),90,99.9)
schreib('leder',np.clip(h-.10*kr,0,1),.30,90,np.clip(.66+.20*h+.10*band(2,9)*.5+.20*kr,0,1),.30+.22*h-.12*kr+.05*band(3,20))
# Filz: wirre Fasern ohne Richtung
r=np.zeros((N,N))
for w in np.linspace(0,np.pi,9)[:-1]:r=np.maximum(r,np.abs(band(18,220,np.exp(-((np.abs(np.arctan2(fy,fx)-(w-np.pi/2)))/.10)**2))))
h=norm(r);schreib('filz',h,.22,50,np.clip(.74+.12*(h-.5)+.05*band(3,30),0,1),.06+.07*h)
# Haut: Poren und feine Rillen, 30 mm
g1,p1=zellen(2600);g2,_=zellen(600);po=np.exp(-(p1/.20)**2);ri=np.clip(g1*2.4,0,1)*.45+np.clip(g2*3.2,0,1)*.35;h=norm(ri-.75*po+.06*band(20,160),.5,99)
schreib('haut',h,.075,30,np.clip(.94+.06*h-.10*po,0,1),.5+.16*(h-.5)-.22*po+.05*band(3,14))
