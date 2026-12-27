"""Gemeinsame Materialatlanten des Häuserbaukastens. Aufruf: python -X utf8 atlas.py [holz stein klein glas]

Jeder Atlas besteht aus waagrechten Bändern, die in U nahtlos kacheln. 1024 Bildpunkte = 1 m, ein Band ist 4 m lang.
Ausgabe je Atlas: _c.jpg Farbe, _n.jpg Normal (OpenGL, +Y oben), _m.png Mask-Map (R Metall, G Verdeckung, B Höhe, A Glätte).
Holz, Schiefer, Putz, Stroh, Eisen, Stoffe, Leder und Schilder sind gerechnet. Fels und Rinde nutzen als Feinstruktur
die CC0-Karten rock_face_03 und bark_brown_02 (Poly Haven), die schon im Spiel liegen.
BAND nennt je Stoff die Lage im Atlas; teile lesen es aus atlas.json."""
import sys,os,json,math,numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from scipy import ndimage as nd
Z='D:/Aschflut';AUS=os.environ.get('HAEUSER_AUS',Z+'/Unity-hdrp/Modelle/haeuser')+'/Texturen'
CC0=Z+'/Unity-hdrp/Assets/Dorf/Texturen';W=4096;PX=1024.
# Name: (Höhe in Bildpunkten, Art, Einstellungen)
HOLZ=[(f'balken{i}',288) for i in range(6)]+[('brett0',224),('brett1',224),('moos0',224),('moos1',224),('diele0',224),('diele1',224),('gruen',160),('rot',160),('hirn',256),('eisen',128),('rinde',256)]
STEIN=[('putz',1120),('fels',512),('felsmoos',512),('schiefer',400),('stroh',1024),('lehm',80),('schindelfern',149),('schieferfern',149),('mauerfern',149)]
FERN=('schindelfern','schieferfern','mauerfern') # aus den feinen Teilen gebacken (fern.py), 4096 Punkte = 32 m, Bandhöhe = 1,562 m Dachschräge bzw. 1,5 m Mauer
KLEIN=[('leinen',512),('wolle',512),('leder',256),('ton',256),('korb',256),('schild',1024),('laub',512),('messing',128),('wachs',128),('brot',256),('kohle',128),('glut',128)]
def baender(l):
    y=0;r={}
    for n,h in l:r[n]=(y,h);y+=h
    assert y<=W,y;return r
def nz(h,w,lx,ly,saat,p=2.2):
    """Kachelndes Rauschen, Mittel 0, Streuung 1. lx, ly: Korrelationslänge in Metern."""
    r=np.random.default_rng(saat);kx=np.fft.rfftfreq(w)*PX*2*np.pi;ky=np.fft.fftfreq(h)*PX*2*np.pi
    f=np.fft.rfft2(r.standard_normal((h,w)).astype(np.float32));f*=(1+(kx[None]*lx)**2+(ky[:,None]*ly)**2)**(-p/2);f[0,0]=0
    a=np.fft.irfft2(f,(h,w)).astype(np.float32);return a/a.std()
def ss(a,b,x):t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def mi(a,b,t):t=np.asarray(t)[...,None] if np.ndim(t)==2 else t;return a*(1-t)+np.asarray(b,np.float32)*t
def F(*c):return np.array(c,np.float32)/255
def weich(a,s):return nd.gaussian_filter(a,s,mode=('nearest','wrap'))
def gitter(h,w):return np.mgrid[:h,:w].astype(np.float32)/PX

def holz(h,saat,hell,dunkel,grau,wie=1.,risse=9,aeste=3,beil=0.,dichte=230,grauanteil=.5):
    r=np.random.default_rng(saat);y,x=gitter(h,W);H=h/PX
    zieh=nz(1,W,.5,1,saat+1,3)[0]*.018;tief=.012+.02*np.abs(nz(1,W,.8,1,saat+2,3)[0])
    yy=y-H*r.uniform(-.25,1.25)-zieh[None]+nz(h,W,.35,.02,saat+3,3)*.0035;ast=np.zeros((h,W),np.float32);kern=ast.copy()
    for _ in range(aeste):
        xk,yk,g=r.uniform(0,4),r.uniform(.15,.85)*H,r.uniform(.008,.019);dx=(x-xk+2)%4-2;dy=y-yk
        yy+=np.sign(dy)*g*1.5*np.exp(-(dx/(g*5))**2-(dy/(g*2.2))**2);d=np.sqrt((dx/1.35)**2+dy**2)/g;kern=np.maximum(kern,ss(1.25,.8,d));ast=np.where(d<1.25,d,ast)
    q=np.sqrt(yy**2+tief[None]**2)*dichte*(1+.12*nz(1,W,1,1,saat+4,3)[0][None])+nz(h,W,.25,.01,saat+5,3)*.35
    p=q%1;spaet=ss(.35,.93,p)*(1-ss(.94,1.,p));jahr=.5+.5*np.sin(np.floor(q)*2.399)
    faser=nz(h,W,.10,.0009,saat+6,1.7);grob=nz(h,W,.45,.012,saat+7,2.2);pore=ss(1.3,2.3,nz(h,W,.012,.0005,saat+8,1.8))
    riss=np.zeros((h,W),np.float32)
    for _ in range(risse):
        L=r.uniform(.25,1.5);x0=r.uniform(0,4);y0=r.uniform(.04,.96)*H;b=r.uniform(.0007,.0024)
        t=((x[0]-x0)%4)/L;m=t<1;prof=np.where(m,np.abs(np.sin(np.pi*np.clip(t,0,1)))**.6,0)*b;mitte=y0+(zieh-zieh[int(x0*PX)%W])*.9+nz(1,W,.03,1,int(r.integers(1e6)),2.4)[0]*.0012
        riss=np.maximum(riss,ss(1.,.25,np.abs(y-mitte[None])/(prof[None]+1e-5))*(prof[None]>0))
    ho=-.00055*(1-spaet)*wie+.00022*faser*wie-.0004*pore-.0045*riss+.0006*grob*wie
    ho-=kern*.0004
    if beil:ho+=beil*(np.abs(nz(h,W,.05,.05,saat+20,3))*-.0011)+beil*.0009*nz(h,W,.14,.09,saat+21,3)
    c=mi(np.broadcast_to(F(*hell),(h,W,3)),F(*dunkel),np.clip(.18+.40*spaet+.16*jahr-.13*faser+.12*grob,0,1))
    al=np.clip(grauanteil+.25*nz(h,W,.5,.06,saat+9,2.4)-.25*spaet+.10*faser,0,1);c=mi(c,F(*grau)*(1-.22*spaet[...,None]),al)
    c=mi(c,F(*dunkel)*.45,np.clip(kern*(.50+.10*np.sin(ast*11)),0,1));c=mi(c,F(18,13,9),np.clip(riss*.9+pore*.25,0,1))
    c=c*(1+.05*nz(h,W,.02,.004,saat+10,1.6)[...,None])*(1+.09*nz(h,W,.7,.2,saat+11,3)[...,None])
    return dict(c=c,h=ho,s=np.clip(.24+.08*spaet-.05*faser-.15*riss,0,1),m=0*ho)
def moos(b,saat,menge=.0,flechte=True):
    h=b['h'].shape[0];n=.62*nz(h,W,.14,.09,saat,2.6)+.38*nz(h,W,.012,.012,saat+1,2)+menge;m=ss(.35,1.0,n);fein=nz(h,W,.0022,.0022,saat+2,1.6)
    g=mi(np.broadcast_to(F(62,66,30),(h,W,3)),F(112,112,52),ss(-1.2,1.4,fein+.5*nz(h,W,.05,.05,saat+3)));g=mi(g,F(96,84,44),ss(.6,1.8,nz(h,W,.09,.09,saat+4)))
    c=mi(b['c'],g,m*.93);ho=b['h']+m*(.0022+.0007*fein)
    if flechte:
        f=ss(1.45,1.9,.8*nz(h,W,.02,.02,saat+5,3)+.6*nz(h,W,.004,.004,saat+6,2))*(1-m);c=mi(c,F(158,160,140),f*.7);ho=ho+f*.0004
    return dict(c=c,h=ho,s=b['s']*(1-.6*m),m=b['m'])
def farbig(b,saat,farbe,ab=.75):
    h=b['h'].shape[0];n=.5*nz(h,W,.16,.012,saat,2.2)+.5*nz(h,W,.012,.004,saat+1,2);weg=ss(ab,ab+.22,n-b['h']*350);v=F(*farbe)*(1+.10*nz(h,W,.3,.05,saat+2)[...,None]+.05*nz(h,W,.004,.002,saat+3)[...,None])
    v=mi(v,F(150,150,132),ss(.4,2.4,nz(h,W,.4,.1,saat+4))*.30);return dict(c=mi(v,b['c']*.95,weg),h=b['h']*.55+.0005*(1-weg),s=.34*(1-weg)+b['s']*weg,m=b['m'])
def hirn(h,saat):
    r=np.random.default_rng(saat);n=W//h;c=np.zeros((h,W,3),np.float32);ho=np.zeros((h,W),np.float32);y,x=np.mgrid[:h,:h].astype(np.float32)/h-.5
    for i in range(n):
        ox,oy=r.uniform(-.3,.3,2);wx=nd.gaussian_filter(r.standard_normal((h,h)),18)*.35;d=np.hypot(x-ox+wx,(y-oy)*1.06);a=np.arctan2(y-oy,x-ox);p=(d*r.uniform(26,40)+.2*nd.gaussian_filter(r.standard_normal((h,h)),6)*6)%1
        sp=ss(.3,.95,p)*(1-ss(.95,1,p));ri=np.zeros((h,h),np.float32)
        for _ in range(6):
            w=r.uniform(-np.pi,np.pi);dw=np.abs((a-w+.06*np.sin(d*30+w)+np.pi)%(2*np.pi)-np.pi)*d;L=r.uniform(.2,.6);ri=np.maximum(ri,ss(1,.2,dw/(.010*np.clip(1-d/L,0,1)+1e-5))*(d<L))
        g=r.uniform(.72,1.1);k=nd.gaussian_filter(r.standard_normal((h,h)),1.1);k/=k.std()
        c[:,i*h:(i+1)*h]=mi(mi(np.broadcast_to(F(128,98,68)*g,(h,h,3)),F(72,52,36)*g,sp*.7),F(20,14,10),ri*.95)*(1+.08*k[...,None]);ho[:,i*h:(i+1)*h]=-.0007*(1-sp)-.005*ri+.00025*k
    return dict(c=c,h=ho,s=.18+0*ho,m=0*ho)
def eisen(h,saat):
    a=nz(h,W,.012,.012,saat,3);rost=ss(.5,1.5,.7*nz(h,W,.06,.04,saat+1)+.6*nz(h,W,.004,.004,saat+2));c=mi(np.broadcast_to(F(66,63,61),(h,W,3)),F(38,36,36),ss(-1,1,nz(h,W,.03,.03,saat+3)));c=mi(c,F(104,58,32),rost*.85)*(1+.06*nz(h,W,.002,.002,saat+4)[...,None])
    return dict(c=c,h=.0005*a+.0001*nz(h,W,.0015,.0015,saat+5)+rost*.0002*nz(h,W,.002,.002,saat+6),s=.48-.32*rost+.04*a,m=.85*(1-rost))
def karte(n,h,w,ox=0,oy=0,quer=False):
    """Ausschnitt einer CC0-Karte, in U über die Naht geblendet."""
    def lies(d,k):
        i=Image.open(f'{CC0}/{n}_{d}');i=i.rotate(90,expand=True) if quer else i;a=np.asarray(i,np.float32)/255
        a=a[...,k] if k is not None else a[...,:3];return np.take(np.take(a,(np.arange(h)+oy)%a.shape[0],0),(np.arange(w)+ox)%a.shape[1],1)
    return lies('c.jpg',None),lies('m.png',2)
def fels(h,saat,mitmoos):
    f,q=karte('stein',h,W,saat*311,saat*197);g=f.mean(2,keepdims=True);g=g/g.mean();warm=ss(-1.4,1.4,nz(h,W,.35,.25,saat,3))
    c=mi(np.broadcast_to(F(112,108,102),(h,W,3)),F(134,122,104),warm)*(.42+.58*g)*(1+.05*nz(h,W,.003,.003,saat+1,1.6)[...,None])
    fl=ss(1.35,1.75,.75*nz(h,W,.022,.022,saat+2,3)+.6*nz(h,W,.004,.004,saat+3,2));c=mi(c,F(168,166,150),fl*.6);fl2=ss(1.9,2.2,.8*nz(h,W,.016,.016,saat+4,3)+.6*nz(h,W,.003,.003,saat+5,2));c=mi(c,F(176,120,48),fl2*.6)
    b=dict(c=c,h=(q-.5)*.010+.00022*nz(h,W,.0025,.0025,saat+6,1.7),s=.20+.06*g[...,0],m=0*q)
    return moos(b,saat+40,.35,False) if mitmoos else b
def putz(h,saat):
    y,x=gitter(h,W);gross=nz(h,W,.45,.35,saat,3);kelle=nz(h,W,.11,.035,saat+1,3)+.7*nz(h,W,.05,.09,saat+2,3);korn=nz(h,W,.0016,.0016,saat+3,1.5)
    ho=.0040*kelle+.0020*nz(h,W,.02,.02,saat+4,2.6)+.00022*korn
    ab=ss(2.55,2.80,.75*gross+.65*nz(h,W,.05,.05,saat+5,2.6)+.3*nz(h,W,.008,.008,saat+6,2)) # abgeplatzt: Lehm mit Häcksel
    k=np.abs(nz(h,W,.22,.22,saat+7,3.4)+.045*nz(h,W,.012,.012,saat+8,2.6));maske=ss(.9,1.7,nz(h,W,.5,.5,saat+9,3));ris=ss(.022,.004,k)*maske
    stroh=np.zeros((h,W),np.float32);im=Image.new('L',(W,h),0);d=ImageDraw.Draw(im);r=np.random.default_rng(saat)
    for _ in range(9000):
        a,b,l,w=r.uniform(0,W),r.uniform(0,h),r.uniform(12,42),r.uniform(0,np.pi);d.line([(a,b),(a+l*math.cos(w),b+l*math.sin(w)*.6)],fill=int(r.uniform(90,255)),width=2)
    stroh=np.asarray(im,np.float32)/255
    c=mi(np.broadcast_to(F(186,164,126),(h,W,3)),F(214,198,164),ss(-1.6,1.6,gross*.18+kelle*.30+nz(h,W,.02,.015,saat+10)*.65));c=mi(c,F(160,136,100),ss(.4,2.4,nz(h,W,.06,.08,saat+11,2.4))*.16);c=c*(1-.07*ss(.2,-1.6,kelle))[...,None];c=mi(c,F(150,130,102),ss(1.,2.6,nz(h,W,.010,.22,saat+14,2.2))*.16)
    c=c*(1+.025*korn[...,None]);lehm=mi(np.broadcast_to(F(146,112,76),(h,W,3))*(1+.08*nz(h,W,.006,.006,saat+12)[...,None]),F(196,166,104),stroh*.7);c=mi(c,lehm,ab);c=mi(c,F(96,80,60),ris*.75)
    ho=ho-ab*(.0075-.0012*stroh-.0012*nz(h,W,.01,.01,saat+13,2.4))-ris*.0022;return dict(c=c,h=ho,s=.13+0*ho,m=0*ho)
def schiefer(h,saat):
    lag=nz(h,W,.12,.05,saat,2.6)+.5*nz(h,W,.015,.01,saat+1,2.2);st=np.floor(lag*2.2);k=lag*2.2-st;fein=nz(h,W,.006,.003,saat+2,2)
    ho=.0009*st*.8+.0006*ss(0,.12,k)+.00020*fein;c=mi(np.broadcast_to(F(76,82,90),(h,W,3)),F(104,108,112),ss(-1.4,1.4,nz(h,W,.3,.15,saat+3)));c=mi(c,F(112,100,88),ss(.7,2,nz(h,W,.16,.10,saat+4))*.6)
    c=c*(1+.05*fein[...,None])*(1-.25*(1-ss(0,.1,k))[...,None]);b=dict(c=c,h=ho,s=.34+.05*fein,m=0*ho);f=ss(1.5,1.9,.8*nz(h,W,.02,.02,saat+5,3)+.6*nz(h,W,.004,.004,saat+6,2));b['c']=mi(b['c'],F(164,168,150),f*.7);return moos(b,saat+30,-.45,False)
def stroh(h,saat):
    """Reet: 90000 einzelne Halme, von unten nach oben gelegt. V läuft vom First (oben) zur Traufe."""
    r=np.random.default_rng(saat);q=2;w2,h2=W//q*1,h//q;n=34000;im=Image.new('RGB',(W,h),(58,44,28));ti=Image.new('F',(W,h),0.);d=ImageDraw.Draw(im);t=ImageDraw.Draw(ti)
    zug=nz(1,W,.25,1,saat,3)[0]*.10
    for i in range(n):
        z=i/n;x=r.uniform(0,W);y=r.uniform(-120,h+20);l=r.uniform(120,380);w=r.normal(0,.055)+zug[int(x)%W];g=r.uniform(.62,1.12)*(.45+.55*z);k=r.random()
        f=np.array((186,152,94) if k<.55 else (150,130,98) if k<.85 else (206,178,120))*g;f=tuple(int(v) for v in np.clip(f,0,255));b=int(r.choice((2,3,3,4)));x1=x+math.sin(w)*l;xm=(x+x1)/2+r.normal(0,3)
        for o in(-W,0,W):
            if -60<min(x,x1)+o<W+60:P=[(x+o,y),(xm+o,y+l/2),(x1+o,y+l)];d.line(P,fill=f,width=b);t.line(P,fill=.002+z*.009+r.uniform(0,.0025),width=b)
    c=np.asarray(im,np.float32)/255;ho=np.asarray(ti,np.float32);ho=weich(ho,.7);tief=np.clip((ho-weich(ho,9))/.004+.62,.25,1.15);c=c*tief[...,None]
    grau=ss(-1,1.6,nz(h,W,.5,.4,saat+2,2.6));g=c.mean(2,keepdims=True);c=mi(c,g*F(236,226,206),grau*.55);return moos(dict(c=c,h=ho,s=.20+0*ho,m=0*ho),saat+50,-.55,False)
def lehm(h,saat):
    ho=.0020*nz(h,W,.05,.05,saat,3)+.0004*nz(h,W,.003,.003,saat+1,1.7);c=np.broadcast_to(F(120,108,92),(h,W,3))*(1+.07*nz(h,W,.02,.02,saat+2)[...,None]+.05*nz(h,W,.002,.002,saat+3)[...,None]);return dict(c=c,h=ho,s=.1+0*ho,m=0*ho)
def rinde(h,saat):
    c,q=karte('rinde',h,W,0,300,True);g=c.mean(2,keepdims=True);return dict(c=mi(c,g*F(220,190,165),.7)*.85,h=(q-.5)*.012,s=.12+0*q,m=0*q)
def gewebe(h,saat,a,b,faden,streifen=()):
    y,x=gitter(h,W);n=nz(h,W,.02,.02,saat,3)*.0004;kx=np.round(4/faden/2)*2;ph=(x+n)/4*kx*np.pi;pv=(y+n)*np.pi/faden;s1=np.abs(np.sin(ph));s2=np.abs(np.sin(pv));ueber=((np.floor(ph/np.pi)+np.floor(pv/np.pi))%2)
    ho=faden*.35*np.where(ueber>0,s1*(.6+.4*s2),s2*(.6+.4*s1))+.0018*nz(h,W,.09,.06,saat+1,3);c=mi(np.broadcast_to(F(*a),(h,W,3)),F(*b),ss(-1.5,1.5,nz(h,W,.05,.0015,saat+2)+nz(h,W,.0015,.05,saat+3)))
    for lo,hi,f in streifen:c=mi(c,F(*f)*(1+.1*nz(h,W,.05,.002,saat+4)[...,None]),((y*PX/h>lo)&(y*PX/h<hi)).astype(np.float32)*.9)
    return dict(c=c*(.62+.38*np.where(ueber>0,s1,s2))[...,None],h=ho,s=.10+0*ho,m=0*ho)
def leder(h,s):
    na=np.abs(nz(h,W,.004,.004,s,2.6));f=nz(h,W,.12,.08,s+1);return dict(c=mi(np.broadcast_to(F(104,66,38),(h,W,3)),F(62,38,22),ss(-1,1.4,f))*(1-.25*ss(.3,0,na))[...,None],h=-.0006*ss(.35,0,na)+.0006*nz(h,W,.03,.03,s+2,3),s=.38+.06*f,m=0*f)
def ton(h,s):
    y,x=gitter(h,W);ri=np.sin(y*2*np.pi/.006+nz(h,W,.3,.02,s))*.5;g=nz(h,W,.1,.05,s+1);gl=ss(.35,.30,y*PX/h+.03*nz(1,W,.05,1,s+2)[0][None]);c=mi(np.broadcast_to(F(156,98,66),(h,W,3)),F(120,72,48),ss(-1.3,1.3,g));c=mi(c,F(70,84,62),gl*.9)*(1+.04*nz(h,W,.002,.002,s+3)[...,None]);return dict(c=c,h=.00025*ri*(1-gl)+.0004*g,s=.16+.55*gl,m=0*g)
def korb(h,s):
    y,x=gitter(h,W);k=round(4/.032);a=x/4*k*2*np.pi;z=np.floor(y/.012);b=(y/.012)%1;we=.5+.5*np.cos(a+z*np.pi);pr=np.sin(np.pi*b);ho=.004*pr*(.35+.65*we);r=np.random.default_rng(s);t=r.uniform(.75,1.15,int(z.max())+1)[z.astype(int)];return dict(c=np.broadcast_to(F(158,118,70),(h,W,3))*(t*(.35+.65*pr*(.4+.6*we)))[...,None]*(1+.10*nz(h,W,.05,.001,s+1)[...,None]),h=ho,s=.28+0*ho,m=0*ho)
def einfach(h,s,a,b,sm,me=0.,rau=.0006,l=.02):
    n=nz(h,W,l,l,s,2.6);f=nz(h,W,.002,.002,s+1,1.7);return dict(c=mi(np.broadcast_to(F(*a),(h,W,3)),F(*b),ss(-1.2,1.2,n))*(1+.05*f[...,None]),h=rau*n+rau*.15*f,s=np.clip(sm+.05*n,0,1),m=me+0*n)
def laub(h,saat):
    """Zellen 256: Blätter und Blüten für Blumenkästen, freigestellt über den Alphakanal der Farbkarte. Zelle 0-3 Blatt, 4-7 Blüte rot, 8-11 weiß, 12-15 Ähre. Untere Reihe: Kräuterbund, Moospolster."""
    r=np.random.default_rng(saat);S=2;im=Image.new('RGBA',(W*S,h*S),(50,62,28,0));ho=Image.new('L',(W*S,h*S),0);d=ImageDraw.Draw(im);k=ImageDraw.Draw(ho);z=256*S
    def blatt(cx,cy,w,l,b,f,hell):
        ux,uy=math.cos(w),math.sin(w);P=[]
        for sg in(1,-1):
            for t in(np.linspace(0,1,9) if sg>0 else np.linspace(1,0,9)):q=b*math.sin(math.pi*t**.8)*(1+.12*math.sin(t*30));P.append((cx+ux*l*t-uy*sg*q,cy+uy*l*t+ux*sg*q))
        d.polygon(P,fill=tuple(int(v) for v in np.clip(np.array(f)*hell,0,255))+(255,));k.polygon(P,fill=int(90+120*hell/1.3));d.line([(cx,cy),(cx+ux*l*.95,cy+uy*l*.95)],fill=tuple(int(v*hell*1.25) for v in f)+(255,),width=4)
    for i in range(16):
        ox=i*z+z/2;oy=z
        if i<4:
            d.line([(ox,oy),(ox,oy-z*.7)],fill=(74,84,40,255),width=8)
            for j in range(13):t=j/13;w=-math.pi/2+(1 if j%2 else -1)*(1.15-.8*t);blatt(ox,oy-z*(.12+.62*t),w,z*r.uniform(.24,.36)*(1.15-.5*t),z*.055,(86,108,46),r.uniform(.75,1.25))
        elif i<12:
            f=(186,44,34) if i<8 else (232,224,204);d.line([(ox,oy),(ox+r.uniform(-20,20),oy-z*.55)],fill=(74,92,40,255),width=7)
            for j in range(4):blatt(ox,oy-z*r.uniform(.05,.35),-math.pi/2+r.uniform(-1.2,1.2),z*.28,z*.05,(82,106,46),r.uniform(.8,1.2))
            for j in range(26):
                a=r.uniform(0,6.28);q=z*.20*math.sqrt(r.random());X,Y=ox+math.cos(a)*q,oy-z*.70+math.sin(a)*q*.8
                for p in range(5):blatt(X,Y,p*1.257+a,z*.062,z*.022,f,r.uniform(.68,1.18))
                d.ellipse([X-6,Y-6,X+6,Y+6],fill=(214,170,60,255))
        else:
            for j in range(9):
                a=r.normal(0,.22);x1,y1=ox+math.sin(a)*z*.8,oy-z*.86*math.cos(a);d.line([(ox,oy),(x1,y1)],fill=(150,132,72,255),width=5)
                for q in range(9):blatt(ox+(x1-ox)*(.62+.38*q/9),oy+(y1-oy)*(.62+.38*q/9),-math.pi/2+a+(.5 if q%2 else -.5),z*.085,z*.018,(128,104,158) if i<14 else (196,164,88),r.uniform(.75,1.2))
    im=im.resize((W,h),Image.LANCZOS);ho=np.asarray(ho.resize((W,h),Image.LANCZOS),np.float32)/255;a=np.asarray(im,np.float32)/255;al=a[...,3]
    # Farbe unter den Rand ziehen, sonst entstehen dunkle Säume
    voll=al>.5;i2=nd.distance_transform_edt(~voll,return_distances=False,return_indices=True);c=a[...,:3][i2[0],i2[1]];return dict(c=c*(1+.07*nz(h,W,.003,.003,saat)[...,None]),h=ho*.004,s=.30+0*ho,m=0*ho,a=al)
def glutbett(h,saat):
    """Holzkohle mit weißer Asche; in den Rissen glimmt es. Kanal e geht in haus_klein_e."""
    a=nz(h,W,.030,.030,saat,2.6);k=np.abs(nz(h,W,.022,.022,saat+1,2.4)+.25*nz(h,W,.004,.004,saat+2,2.));riss=ss(.30,.02,k);warm=ss(-.9,1.1,nz(h,W,.05,.05,saat+3,2.6));asche=ss(-.1,1.2,a+.4*nz(h,W,.003,.003,saat+4,1.8))*(1-riss)
    c=mi(mi(F(20,17,16)[None,None]*np.ones((h,W,1)),F(148,140,130),asche*.75),F(120,34,10),riss*.8);g=np.clip(riss*(.25+.95*warm)+.30*warm*(1-asche)*ss(-.2,1,a),0,1);e=np.dstack([g**.8,g**1.7*.42,g**3.2*.10])
    return dict(c=c.astype(np.float32),h=.003*a-.004*riss,s=.12+0*a,m=0*a,e=e.astype(np.float32))
def schilder(h,saat):
    """Vier geschnitzte und bemalte Tafeln je 1 m: Kessel (Gasthaus), Amboss (Schmiede), Anker (Hafenlager), Ähre (Wohnhaus). Nur Bilder, keine Schrift."""
    r=np.random.default_rng(saat);b=[holz(224,saat+i*50,(140,108,74),(84,60,40),(134,124,110),1.,6,1,.4) for i in range(5)];n=h//5+1
    g={k:np.concatenate([q[k][8:8+n] for q in b])[:h].copy() for k in 'chsm'}
    y=np.arange(h)%n;f=ss(5,1,np.minimum(y,n-y).astype(np.float32))[:,None];g['h']-=f*.005;g['c']*=(1-.75*f)[...,None]
    S=2;m=Image.new('L',(W*S,h*S),0);d=ImageDraw.Draw(m);far=Image.new('RGB',(W,h),(0,0,0));fd=ImageDraw.Draw(far);q=1024*S
    def P(i,l):return[((i+.5+x)*q,(.5-y)*q) for x,y in l]
    def kreis(i,x,y,a,b,f=255):d.ellipse([((i+.5+x-a)*q),((.5-y-b)*q),((i+.5+x+a)*q),((.5-y+b)*q)],fill=f)
    # Kessel mit Dampf
    kreis(0,0,-.10,.27,.23);d.polygon(P(0,[(-.27,.02),(.27,.02),(.27,.08),(-.27,.08)]),fill=255);d.polygon(P(0,[(-.31,.055),(.31,.055),(.31,.105),(-.31,.105)]),fill=255)
    for x in(-.16,0,.16):d.polygon(P(0,[(x-.03,-.30),(x+.03,-.30),(x+.05*np.sign(x+.001),-.40)]),fill=255)
    for x in(-.13,.02,.16):d.line(P(0,[(x+.035*math.sin(t*7),.15+t*.24) for t in np.linspace(0,1,30)]),fill=255,width=44,joint='curve')
    # Amboss mit Hammer
    d.polygon(P(1,[(-.38,.10),(-.20,.03),(-.14,-.02),(-.08,-.12),(-.20,-.24),(-.20,-.30),(.20,-.30),(.20,-.24),(.08,-.12),(.12,-.02),(.27,.0),(.27,.12),(-.20,.12)]),fill=255)
    d.line(P(1,[(-.24,.17),(.12,.29)]),fill=255,width=56);d.polygon(P(1,[(.06,.36),(.13,.18),(.27,.23),(.20,.41)]),fill=255)
    # Anker mit Tau
    d.line(P(2,[(0,-.33),(0,.24)]),fill=255,width=80);d.line(P(2,[(-.17,.13),(.17,.13)]),fill=255,width=62);d.line(P(2,[(.33*math.sin(a),-.06-.29*math.cos(a)) for a in np.linspace(-1.35,1.35,40)]),fill=255,width=74,joint='curve')
    for s in(-1,1):d.polygon(P(2,[(s*.40,-.18),(s*.24,-.13),(s*.34,.06)]),fill=255)
    kreis(2,0,.31,.085,.085);kreis(2,0,.31,.042,.042,0)
    # Ähre im Kranz
    d.line(P(3,[(0,-.36),(.01,.1)]),fill=255,width=32)
    for j in range(7):
        for s in(-1,1):
            y0=-.02+j*.055;d.polygon(P(3,[(0,y0),(s*.075,y0+.035),(s*.085,y0+.115),(s*.02,y0+.07)]),fill=255)
    d.polygon(P(3,[(0,.36),(.035,.43),(0,.50),(-.035,.43)]),fill=0)
    for s in(-1,1):
        for j in range(8):a=.35+j*.27;x,y0=s*.36*math.sin(a),-.36*math.cos(a);w=a*s+(1.57 if s>0 else 1.57);d.polygon(P(3,[(x,y0),(x+s*.10*math.cos(a+.6),y0+.10*math.sin(a+.6)),(x+s*.14*math.cos(a),y0+.14*math.sin(a)),(x+s*.07*math.cos(a-.4),y0+.07*math.sin(a-.4))]),fill=255)
    M=np.asarray(m.resize((W,h),Image.LANCZOS),np.float32)/255
    yy,xx=np.mgrid[:h,:W].astype(np.float32);ver=[nd.gaussian_filter(r.standard_normal((h,W)),s) for s in(26,26,7,7)];ver=[v/v.std() for v in ver];M=nd.map_coordinates(M,[yy+ver[0]*3.5+ver[2]*1.3,xx+ver[1]*3.5+ver[3]*1.3],order=1,mode='nearest')
    kante=ss(.15,.5,M)*ss(.85,.5,M);ein=nd.gaussian_filter(M,3.5);g['h']+=-.007*(1-ein)*0+.0055*nd.gaussian_filter(M,2.2)-.004*np.clip(nd.gaussian_filter(M,14)-M,0,1)
    grund=[F(58,74,70),F(96,44,32),F(44,62,82),F(70,78,44)];bild=[F(214,150,62),F(196,186,164),F(222,208,172),F(224,180,84)]
    for i in range(4):
        s=slice(i*1024,(i+1)*1024);ab=ss(.55,.95,.55*nz(h,W,.12,.02,saat+70+i)[:,s]+.5*nz(h,W,.01,.004,saat+80+i)[:,s]-g['h'][:,s]*60);v=mi(np.broadcast_to(grund[i],(h,1024,3)),bild[i],M[:,s])*(1+.08*nz(h,W,.02,.02,saat+90+i)[:,s,None]);v=mi(v,F(26,18,12),kante[:,s]*.45)
        x=(np.arange(1024)/1024)[None];yb=(np.arange(h)/h)[:,None];ra=np.minimum(np.minimum(x,1-x),np.minimum(yb,1-yb));lei=(ss(.052,.058,ra)*ss(.085,.079,ra));v=mi(v,bild[i]*.8,lei);g['h'][:,s]+=lei*.0015
        g['c'][:,s]=mi(v,g['c'][:,s],ab*.92);g['s'][:,s]=np.where(ab<.5,.33,g['s'][:,s])
    return g
def mach(b):
    n,h=b;s=sum(map(ord,n))*7
    eiche=((98,71,49),(50,35,24),(98,88,77));wett=((128,108,86),(80,66,52),(142,136,126));bod=((150,116,80),(98,70,46),(142,128,110))
    if n.startswith('balken'):i=int(n[-1]);k=(.86,1.,1.12,.94,1.05,.8)[i];return holz(h,100+i*37,*[tuple(v*k for v in f) for f in eiche],1.25,12,3,1.,210+i*14,.36+.05*i)
    if n[:5]=='brett':i=int(n[-1]);return holz(h,400+i*37,*wett,1.5,10,3,.2,230,.68+.1*i)
    if n[:4]=='moos':i=int(n[-1]);return moos(holz(h,500+i*37,*wett,1.5,10,2,.2,230,.6),540+i,.25+.45*i)
    if n[:5]=='diele':i=int(n[-1]);return holz(h,600+i*37,*bod,.7,5,3,.1,200,.22+.1*i)
    if n=='gruen':return farbig(holz(h,700,*wett,1.,6,2,0,230,.7),720,(66,92,74),.8)
    if n=='rot':return farbig(holz(h,740,*wett,1.,6,2,0,230,.7),760,(126,52,38),.7)
    return dict(hirn=lambda:hirn(h,5),eisen=lambda:eisen(h,s),rinde=lambda:rinde(h,s),putz=lambda:putz(h,31),fels=lambda:fels(h,3,False),felsmoos=lambda:fels(h,8,True),schiefer=lambda:schiefer(h,77),stroh=lambda:stroh(h,88),lehm=lambda:lehm(h,s),
      leinen=lambda:gewebe(h,s,(196,182,154),(168,152,124),.0022),wolle=lambda:gewebe(h,s,(132,48,38),(100,34,30),.0042,((.12,.2,(204,186,150)),(.24,.27,(52,66,78)),(.73,.76,(52,66,78)),(.80,.88,(204,186,150)))),
      leder=lambda:leder(h,s),ton=lambda:ton(h,s),korb=lambda:korb(h,s),schild=lambda:schilder(h,900),laub=lambda:laub(h,s),messing=lambda:einfach(h,s,(190,140,72),(132,92,48),.58,.95),wachs=lambda:einfach(h,s,(226,206,160),(206,180,128),.45),brot=lambda:einfach(h,s,(176,112,54),(222,176,112),.2,0,.002,.012),glut=lambda:glutbett(h,s),kohle=lambda:einfach(h,s,(24,22,22),(48,44,42),.2,0,.004,.02))[n]()
def fertig(b):
    n,h=b
    if n in FERN:
        if os.path.exists(f'{AUS}/{n}.npz'):q=np.load(f'{AUS}/{n}.npz');return n,q['c'],q['n'],q['m'],None
        return n,np.full((h,W,3),100,np.uint8),np.full((h,W,3),(128,128,255),np.uint8),np.full((h,W,4),(0,255,128,50),np.uint8),None
    q=mach(b);H=q['h'].astype(np.float32);gy,gx=nd.sobel(H,0,mode='nearest')/8*PX,nd.sobel(H,1,mode='wrap')/8*PX
    N=np.dstack([-gx,gy,np.ones_like(H)]);N/=np.linalg.norm(N,axis=2,keepdims=True)
    ao=np.ones_like(H)
    for s,t in((3,.0012),(9,.0025),(28,.006)):ao*=1-.55*np.clip((weich(H,s)-H)/t,0,1)
    lo,hi=np.percentile(H,[1,99]);h8=np.clip((H-lo)/(hi-lo+1e-9),0,1);c=np.clip(q['c'],0.004,1)
    A=q.get('a');M=np.dstack([np.broadcast_to(q['m'],H.shape),ao,h8,np.broadcast_to(q['s'],H.shape)])
    u=lambda a:(np.clip(a,0,1)*255+.5).astype(np.uint8);print(n,'Farbe',(c.mean((0,1))*255).round().astype(int).tolist(),flush=True);
    if 'e' in q:Image.fromarray(u(q['e'])).save(AUS+'/glut_e.png')
    return n,u(c),u(N*.5+.5),u(M),None if A is None else u(A)
def baue(name,liste,pool):
    B=baender(liste);C=np.full((W,W,3),90,np.uint8);N=np.full((W,W,3),(128,128,255),np.uint8);M=np.zeros((W,W,4),np.uint8);M[...,1]=255;al=None
    for n,c,no,m,a in pool.map(fertig,liste):
        y,h=B[n];C[y:y+h],N[y:y+h],M[y:y+h]=c,no,m
        if a is not None:
            if al is None:al=np.full((W,W),255,np.uint8)
            al[y:y+h]=a
    if al is None:Image.fromarray(C).save(f'{AUS}/{name}_c.jpg',quality=94,subsampling=0)
    else:Image.fromarray(np.dstack([C,al])).save(f'{AUS}/{name}_c.png')
    Image.fromarray(N).save(f'{AUS}/{name}_n.jpg',quality=95,subsampling=0);Image.fromarray(M,'RGBA').save(f'{AUS}/{name}_m.png');return B
def glas():
    """Eine Scheibe 0..1: Bleirauten, gewellte Butzen, Staub am Rand; Alphakanal der Farbe = Durchsicht."""
    n=1024;y,x=np.mgrid[:n,:n].astype(np.float32)/n;r=np.random.default_rng(6);a=x*4+y*3.2;b=x*4-y*3.2;f=np.maximum(np.abs(a%1-.5),np.abs(b%1-.5));blei=ss(.452,.470,f);i=(np.floor(a)*7+np.floor(b)*13).astype(int)%97;t=r.random((97,3))-.5
    wel=nd.gaussian_filter(r.standard_normal((n,n)),22);wel/=wel.std();ra=np.minimum(x,1-x);st=.5*ss(.10,0,ra)+.10*ss(0,2,nd.gaussian_filter(r.standard_normal((n,n)),40)*100)
    c=np.dstack([.16+.05*t[i,0],.19+.05*t[i,1],.16+.05*t[i,2]]);c=mi(c,F(150,138,112),np.clip(st*.45,0,1));c=mi(c,F(58,58,60),blei);H=wel*.0003+blei*.0025*np.sqrt(np.clip(1-((f-.5)/.048)**2,0,1));gy,gx=np.gradient(H*n);N=np.dstack([-gx+t[i,0]*.018*(1-blei),gy+t[i,1]*.018*(1-blei),np.ones_like(H)]);N/=np.linalg.norm(N,axis=2,keepdims=True);u=lambda q:(np.clip(q,0,1)*255+.5).astype(np.uint8)
    Image.fromarray(u(np.dstack([c,np.clip(.42+.5*st*.6+blei,0,1)]))).save(AUS+'/haus_glas_c.png');Image.fromarray(u(N*.5+.5)).save(AUS+'/haus_glas_n.jpg',quality=95);Image.fromarray(u(np.dstack([blei*.6,1-.5*blei,1-blei,.80-.4*blei-.25*np.clip(st,0,1)])),'RGBA').save(AUS+'/haus_glas_m.png')
    Image.fromarray(u(mi(np.broadcast_to(F(255,168,84),(n,n,3))*((.30+.70*ss(.62,.05,np.abs(x-.5)))*(1+.10*t[i,0]))[...,None],F(0,0,0),blei))).save(AUS+'/haus_glas_e.jpg',quality=92)
if __name__=='__main__':
    os.makedirs(AUS,exist_ok=True);was=sys.argv[1:] or ['holz','stein','klein','glas'];J={k:dict(atlas='haus_'+n,oben=y,hoehe=h) for n,l in(('holz',HOLZ),('stein',STEIN),('klein',KLEIN)) for k,(y,h) in baender(l).items()}
    with ProcessPoolExecutor(2) as pool:
        for n,l in(('holz',HOLZ),('stein',STEIN),('klein',KLEIN)):
            if n in was:
                baue('haus_'+n,l,pool)
    if 'klein' in was: # Leuchtkarte: nur das Glutband ist nicht schwarz
        y0,h=baender(KLEIN)['glut'];e=np.zeros((W,W,3),np.uint8);e[y0:y0+h]=np.asarray(Image.open(AUS+'/glut_e.png'));Image.fromarray(e).resize((2048,2048),Image.BOX).save(AUS+'/haus_klein_e.jpg',quality=93);os.remove(AUS+'/glut_e.png')
    if 'glas' in was:glas()
    J['glas']=dict(atlas='haus_glas',oben=0,hoehe=W);p=AUS+'/atlas.json';J.update({k:v for k,v in(json.load(open(p)) if os.path.exists(p) else {}).items() if v['atlas'] in('haus_stadt','haus_platz','haus_spuren')});json.dump(J,open(AUS+'/atlas.json','w'),indent=1)
