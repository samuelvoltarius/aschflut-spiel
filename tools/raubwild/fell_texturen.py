"""Kachelbare Felltextur für Wolf und Bär als Texturen (HDRP): Farbe, Normal (OpenGL), Maske (R Metall, G Verdeckung, B Höhe, A Glätte).
Aufruf: python tools/raubwild/fell_texturen.py ZIELORDNER
Eine Kachel deckt 0,24 m. Raubwild.bin führt uv in Metern, daher Kachelung 1/0,24. Farbe ist eine neutrale Tönung um 1, die Eckfarbe des Tieres malt mal."""
import sys,json,os
import numpy as np
from PIL import Image
ziel=sys.argv[1];os.makedirs(ziel,exist_ok=True);N=1024;KACHEL=.24;rng=np.random.default_rng(41)
def welle(k,saat):
    """Weiches, kachelbares Rauschen aus ganzzahligen Wellen, etwa -1..1."""
    r=np.random.default_rng(saat);a=np.zeros((N,N));y,x=np.mgrid[0:N,0:N]*2*np.pi/N
    for _ in range(14):a+=np.cos(r.integers(-k,k+1)*x+r.integers(-k,k+1)*y+r.uniform(0,6.28))
    return a/3.7
hoehe=np.zeros(N*N);ton=np.zeros(N*N);biege=welle(3,1);buschel=welle(6,2)
for lage in range(9):
    n=5200;x=rng.uniform(0,N,n);y=rng.uniform(0,N,n);lang=rng.uniform(70,190,n);t0=rng.normal(0,1,n);grund=.25+.075*lage+rng.uniform(-.06,.06,n);breit=rng.uniform(.9,1.9,n);welle_=rng.uniform(-.10,.10,n)
    for s in range(190):
        an=s<lang;u=s/lang;xi=x.astype(int)%N;yi=y.astype(int)%N
        # Büschel laufen zur Spitze zusammen: benachbarte Haare folgen demselben weichen Feld.
        x=x+.20*biege[yi,xi]+.12*buschel[yi,xi]*u+welle_*np.sin(u*5);y=y+1
        h=grund+.22*np.sin(np.pi*np.clip(u,0,1))**.6;b=breit*np.sqrt(np.clip(1-u,0,1))
        for d in(-2,-1,0,1,2):
            q=np.floor(x)+d;rest=np.abs(q+.5-x);m=an&(rest<b+.35);prof=h-.10*(rest/(b+.35))**2
            j=((np.floor(y)%N)*N+q%N).astype(int)[m];w=prof[m];hoch=w>hoehe[j];jj=j[hoch];ww=w[hoch]
            o=np.argsort(ww,kind='stable');hoehe[jj[o]]=ww[o];ton[jj[o]]=(t0+1.1*(u-.35))[m][hoch][o]
# Bildzeile 0 ist v = 1: gespiegelt zeigen die Haarspitzen nach +v, also mit dem Fellstrich.
hoehe=hoehe.reshape(N,N)[::-1];ton=ton.reshape(N,N)[::-1];buschel=buschel[::-1];hoehe=(hoehe-hoehe.min())/np.ptp(hoehe)
def weich(a,r):
    f=np.fft.rfft2(a);ky=np.fft.fftfreq(N)[:,None];kx=np.fft.rfftfreq(N)[None];return np.fft.irfft2(f*np.exp(-2*(np.pi*r)**2*(kx**2+ky**2)),(N,N))
tief=np.clip((weich(hoehe,9)-hoehe)*3,0,1);ao=1-.62*tief
farbe=np.clip(.80+.045*ton+.05*buschel-.30*tief,.25,1);warm=.02*np.clip(ton,-2,2)
rgb=np.stack([farbe*(1+warm),farbe,farbe*(1-warm)],-1).clip(0,1)
h=weich(hoehe,.8);nx=(np.roll(h,1,1)-np.roll(h,-1,1))*7;ny=(np.roll(h,-1,0)-np.roll(h,1,0))*7;l=np.sqrt(nx*nx+ny*ny+1);nrm=np.stack([nx/l,ny/l,1/l],-1)*.5+.5
maske=np.stack([np.zeros((N,N)),ao,hoehe,np.clip(.20+.13*hoehe-.12*tief,0,1)],-1)
b8=lambda a:np.rint(a*255).clip(0,255).astype('u1')
Image.fromarray(b8(rgb)).save(ziel+'/fell_c.png');Image.fromarray(b8(nrm)).save(ziel+'/fell_n.png');Image.fromarray(b8(maske)).save(ziel+'/fell_m.png')
json.dump({'fell':{'name':'fell','texturen':['fell_c','fell_n','fell_m'],'art':'fest','kachel_m':KACHEL,'uv':'Meter, Haarstrich in +v','farbe':'neutral, mal Eckfarbe'}},open(ziel+'/../stoffe.json','w'),indent=1)
naht=max(np.abs(hoehe[0]-hoehe[-1]).mean()/np.abs(np.diff(hoehe,axis=0)).mean(),np.abs(hoehe[:,0]-hoehe[:,-1]).mean()/np.abs(np.diff(hoehe,axis=1)).mean())
print('Naht %.2f (1 = unsichtbar), Farbe %.2f..%.2f, Verdeckung %.2f..1'%(naht,farbe.min(),farbe.max(),ao.min()))
Image.fromarray(np.concatenate([np.tile(b8(rgb),(2,2,1))[256:1280,:1024],b8(nrm)],1)).save(sys.argv[2]) if len(sys.argv)>2 else None
