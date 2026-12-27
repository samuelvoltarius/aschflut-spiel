"""Atlas haus_stadt für die Hafenstadt: Ziegelverband, Biberschwanz, Sandstein, Markisentuch, Grünspankupfer, Algenstein.
Trägt auch die Hälften von haus_platz (platzatlas.py) in atlas.json ein. python stadtatlas.py"""
import json,numpy as np
import atlas as A
from atlas import nz,ss,mi,F,gitter,W,PX,AUS,baender
STADT=[('ziegel',2048),('biber',448),('sand',448),('kalk',512),('tuch_rot',128),('tuch_blau',128),('kupfer',192),('tang',192)]
def ziegel(h,s):
    """Blockverband, 26 Lagen auf 2 m, wiederholt sich nach 4 m in x und 2 m in y."""
    r=np.random.default_rng(s);y,x=gitter(h,W);l=2/26;j=np.floor(y/l).astype(int);bl=np.where(j%2==0,.25,.125);ver=np.where(j%2==0,np.where(j%4==0,0,.125),.0625)
    wel=.0014*nz(h,W,.03,.03,s,2.4);xx=(x+ver+wel)%4;i=np.floor(xx/bl).astype(int);dx=np.minimum(xx-i*bl,(i+1)*bl-xx);dy=np.minimum(y+wel-j*l,(j+1)*l-y-wel);d=np.minimum(dx,dy);d=d+.0010*nz(h,W,.008,.008,s+1,2.2);T=r.random((26,33,4));t=T[np.clip(j,0,25),i%33]
    st=ss(.0035,.0075,d);fein=nz(h,W,.003,.003,s+2,1.8);mit=nz(h,W,.02,.02,s+3,2.4);aus=ss(1.5,2.0,mit+.4*fein)
    far=np.array([F(150,78,54),F(134,64,46),F(166,94,64),F(120,62,50),F(146,86,66),F(98,58,52)],np.float32);c=far[(t[...,0]*5.99).astype(int)]*(.84+.32*t[...,1:2])*(1+.07*fein+.09*mit)[...,None]
    c=mi(c,F(196,170,142),np.clip(ss(1.1,2.1,nz(h,W,.35,.25,s+4,2.6)+.35*fein),0,1)*.45) # Kalkschleier
    fu=F(168,156,136)*(1+.08*fein)[...,None];tief=ss(.6,1.6,nz(h,W,.25,.2,s+5,2.6));c=mi(mi(c,c*.62,aus),mi(fu,fu*.62,tief),1-st)
    ho=st*(.0055+.0032*(t[...,2]-.5)+.0009*mit+.0003*fein-.0025*aus)-(1-st)*(.002+.005*tief);return dict(c=c,h=ho,s=.16+.05*st,m=0*ho)
def biber(h,s):
    f=nz(h,W,.004,.004,s,1.8);g=nz(h,W,.09,.05,s+1,2.5);l=nz(h,W,.02,.2,s+2,2.4);c=mi(np.broadcast_to(F(158,82,54),(h,W,3)),F(112,62,48),ss(-1.2,1.8,g+.4*l))*(1+.06*f)[...,None]
    fl=ss(1.0,1.6,.7*nz(h,W,.03,.03,s+3,2.6)+.6*nz(h,W,.005,.005,s+4,2));c=mi(c,F(132,132,104),fl*.75);mo=ss(1.5,2.1,nz(h,W,.06,.06,s+5,2.5)+.4*f);c=mi(c,F(70,76,36),mo*.9)
    return dict(c=c,h=.0004*f+.0010*l+.0008*fl+.0016*mo,s=.22-.08*fl,m=0*f)
def sand(h,s):
    """Gebeilter Sandstein: feine schräge Hiebe, dunkle Wasserläufe."""
    y,x=gitter(h,W);f=nz(h,W,.0022,.0022,s,1.6);m=nz(h,W,.05,.03,s+1,2.6);q=np.sin((x*.55+y)*2*np.pi*72+2.2*nz(h,W,.05,.05,s+2,2.5));hieb=ss(.2,1,q)*ss(-.6,.8,nz(h,W,.06,.06,s+3,2.4))
    c=mi(np.broadcast_to(F(182,160,124),(h,W,3)),F(150,134,110),ss(-1.4,1.5,m+.6*nz(h,W,.4,.2,s+4,2.6)))*(1+.05*f-.05*hieb)[...,None];r=ss(.9,2.2,nz(h,W,.03,.35,s+5,2.4));c=mi(c,F(84,78,68),r*.20);g=ss(1.6,2.1,.8*nz(h,W,.02,.02,s+6,2.6)+.5*f);c=mi(c,F(166,160,120),g*.5)
    return dict(c=c,h=.0018*m-.0008*hieb+.0003*f-.002*ss(2.0,2.6,nz(h,W,.01,.01,s+7,2.2)),s=.19+.03*f,m=0*f)
def kalk(h,s):
    """Geglätteter Kalkputz: flache Kellenzüge, kaum Merkmale, weil sich alles alle 0,5 m wiederholt; Regenspuren kommen je Haus aus altere()."""
    W=globals()['W']//2;rand=np.clip(np.minimum(np.arange(h),np.arange(h)[::-1])/90.,0,1)[:,None].astype(np.float32) # alle 2 m gleich, an den Spiegelkanten ruhig
    f=nz(h,W,.0024,.0024,s,1.6);k=nz(h,W,.16,.06,s+1,3);w=nz(h,W,.5,.3,s+2,2.8);c=mi(np.broadcast_to(F(204,194,174),(h,W,3)),F(170,160,142),ss(-2.2,2.6,.6*w+.5*k))*(1+.035*f)[...,None];ra=ss(1.0,2.4,nz(h,W,.02,.5,s+3,2.4));c=mi(c,F(124,114,98),ra*.05)
    ris=ss(.030,.006,np.abs(nz(h,W,.20,.20,s+4,3.2)+.05*nz(h,W,.012,.012,s+5,2.6)))*ss(.9,1.7,nz(h,W,.3,.3,s+6,3))*rand*.22;ab=0*rand*ss(2.75,2.9,.75*nz(h,W,.10,.08,s+7,2.8)+.6*nz(h,W,.016,.016,s+8,2.5));c=mi(c,F(126,96,74)*(1+.10*f[...,None]),ab);c=mi(c,F(88,78,64),ris*.6)
    z=lambda a:np.concatenate([a,a],1);return dict(c=z(c),h=z(.0016*k+.00018*f-.0010*ris-.0055*ab),s=z(.17+.02*f-.05*ab),m=z(0*f))
def tuch(h,s,a):
    y,x=gitter(h,W);k=.0016;w=np.sin(x*2*np.pi/k)*np.sin(y*2*np.pi/k);t=np.abs(((x+.0015*nz(h,W,.05,.2,s,2.4))%.5)-.25);st=ss(.123,.127,t);bl=nz(h,W,.3,.12,s+1,2.6);c=mi(np.broadcast_to(F(206,192,160),(h,W,3)),F(*a),st)*(1+.05*w+.05*nz(h,W,.01,.01,s+2,2))[...,None]
    c=mi(c,F(196,184,156),np.clip(.18+.14*bl,0,.5));c=mi(c,F(104,92,70),ss(1.0,2.4,nz(h,W,.2,.1,s+3,2.6))*.5);return dict(c=c,h=.00022*w+.0025*nz(h,W,.12,.2,s+4,3),s=.10+0*w,m=0*w)
def kupfer(h,s):
    f=nz(h,W,.004,.004,s,1.8);g=nz(h,W,.06,.12,s+1,2.5);l=nz(h,W,.015,.3,s+2,2.4);c=mi(np.broadcast_to(F(96,142,122),(h,W,3)),F(62,104,94),ss(-1,1.4,g))*(1+.06*f)[...,None];b=ss(.9,1.8,l+.5*g);c=mi(c,F(92,64,42),b*.32);c=mi(c,F(150,178,156),ss(1.2,2.2,-g+.5*f)*.6);return dict(c=c,h=.0006*g+.0002*f,s=.30+.10*b,m=.55*b+.12)
def tang(h,s):
    b=A.fels(h,s,False);f=nz(h,W,.003,.012,s+1,1.8);n=nz(h,W,.05,.09,s+2,2.4);m=ss(-.9,.5,n+.3*f);c=mi(b['c']*.42,mi(np.broadcast_to(F(40,48,20),(h,W,3)),F(78,84,34),ss(-1,1.6,f+.6*nz(h,W,.03,.05,s+3))),m*.92);p=ss(1.5,1.9,nz(h,W,.007,.007,s+4,2.6))*(1-m*.6);c=mi(c,F(160,154,134),p*.8)
    return dict(c=c,h=b['h']+m*(.0030+.0012*f)+p*.003,s=.42+.12*m,m=0*f)
def mach(b):
    n,h=b;s=900+31*[q[0] for q in STADT].index(n)
    return dict(ziegel=lambda:ziegel(h,s),biber=lambda:biber(h,s),kalk=lambda:kalk(h,s),sand=lambda:sand(h,s),tuch_rot=lambda:tuch(h,s,(146,44,34)),tuch_blau=lambda:tuch(h,s,(44,74,98)),kupfer=lambda:kupfer(h,s),tang=lambda:tang(h,s))[n]()
class Reihum:map=staticmethod(map)
if __name__=='__main__':
    A.mach=mach;B=A.baue('haus_stadt',STADT,Reihum);p=AUS+'/atlas.json';J=json.load(open(p));J.update({k:dict(atlas='haus_stadt',oben=y,hoehe=h) for k,(y,h) in B.items()});J.update(kopf=dict(atlas='haus_platz',oben=0,hoehe=2048),platten=dict(atlas='haus_platz',oben=2048,hoehe=2048));json.dump(J,open(p,'w'),indent=1)
