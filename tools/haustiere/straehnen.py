"""Haarkarten für Hund und Katze: 4 Spalten x 2 Zeilen Strähnen. Obere Bildhälfte lang (Büschel laufen zusammen), untere kurz und dicht.
Aufruf: python tools/haustiere/straehnen.py ZIELORDNER   Schreibt straehnen_c.png (Tönung + Alpha), straehnen_n.png (OpenGL), straehnen_m.png (R Metall, G Verdeckung, B Höhe, A Glätte).
In jeder Zelle wächst das Haar von unten (Wurzel) nach oben (Spitze). Die Farbe des Tieres kommt aus der Eckfarbe."""
import sys,os
import numpy as np
from PIL import Image
ziel=sys.argv[1];os.makedirs(ziel,exist_ok=True);N=1024;S=2;Z=N*S//4;H=N*S//2;rng=np.random.default_rng(7)
def zelle(lang,saat):
    r=np.random.default_rng(saat);A=np.zeros((H,Z));T=np.ones((H,Z));HO=np.zeros((H,Z));Q=np.zeros((H,Z))
    n=150 if lang else 260;yy=np.arange(H);gruppen=r.uniform(.2,.8,6 if lang else 11);bieg=r.uniform(-.10,.10)
    for k in range(n):
        x0=r.uniform(.07,.93) if lang else .06+.88*r.beta(1.7,1.7);z=gruppen[np.argmin(np.abs(gruppen-x0)+r.uniform(0,.12,len(gruppen)))];spitze=r.uniform(.62,.985) if lang else r.uniform(.30,.98)*(1-.9*abs(x0-.5)**1.5);start=0 if r.random()<.8 else r.uniform(0,.3)
        t=np.clip((yy/H-start)/(spitze-start),0,1);an=(yy/H>=start)&(yy/H<spitze)
        zug=r.uniform(.45,.92) if lang else r.uniform(.15,.55);x=x0+(z-x0)*zug*t**1.5+bieg*t*t+.012*np.sin(t*r.uniform(3,8)+r.uniform(0,6))*t
        b=(r.uniform(2.6,4.4) if lang else r.uniform(2.6,4.6))*(1-t**2.2)*np.minimum(1,.55+3*t);hell=r.normal(1,.13)*(.70+.38*t) if lang else r.normal(1,.075)*(.90+.12*t);tiefe=k/n+r.uniform(-.1,.1);xm=np.clip(x,.03,.97)*Z
        for d in range(-6,7):
            xi=np.floor(xm).astype(int)+d;ab=np.abs(xi+.5-xm);deck=np.clip(b*.5+.5-ab,0,1)*an;g=(xi>=0)&(xi<Z)&(deck>0);y,x_=yy[g],xi[g];w=deck[g]
            rund=1-.22*(ab[g]/(b[g]*.5+.5))**2;T[y,x_]=T[y,x_]*(1-w)+hell[g]*rund*w;HO[y,x_]=HO[y,x_]*(1-w)+tiefe*w;Q[y,x_]=Q[y,x_]*(1-w)+np.clip((xi[g]+.5-xm[g])/(b[g]*.5+.5),-1,1)*w;A[y,x_]=1-(1-A[y,x_])*(1-w)
    # Farbe unter durchsichtigen Stellen ausfüllen, sonst entstehen helle Ränder.
    T=np.where(A>0,T,np.nan);T[np.isnan(T).all(1)]=1;m=np.nanmean(T,1,keepdims=True);T=np.where(np.isnan(T),np.where(np.isnan(m),1,m),T);return A[::-1],T[::-1],HO[::-1],Q[::-1]
teile=[np.concatenate(x,1) for lang in(True,False) for x in[list(zip(*[zelle(lang,20*lang+i) for i in range(4)]))[j] for j in range(4)]]
A,T,HO,Q=[np.concatenate([teile[j],teile[4+j]],0) for j in range(4)]
def klein(a):return a.reshape(N,S,N,S).mean((1,3))
a=klein(A);t=klein(T*A)/np.maximum(klein(A),1e-3);t=np.where(a>.01,t,klein(T));h=klein(HO);q=klein(Q);q[N//2:]*=.45
b8=lambda x:np.rint(x*255).clip(0,255).astype('u1')
warm=.03*(t-1);Image.fromarray(b8(np.stack([t*.80+warm,t*.80,t*.80-warm,a],-1))).save(ziel+'/straehnen_c.png')
l=np.sqrt(1+q*q*.8);Image.fromarray(b8(np.stack([.5+.5*q*.9/l,np.full_like(q,.5),.5+.5/l],-1))).save(ziel+'/straehnen_n.png')
v=np.tile((np.arange(N//2)[::-1]/(N//2)),2)[:,None]*np.ones((1,N));Image.fromarray(b8(np.stack([0*h,.45+.55*np.clip(v*1.6,0,1)*(.6+.4*h),h,.34+.12*h],-1))).save(ziel+'/straehnen_m.png')
print('STRAEHNEN Deckung lang %.2f kurz %.2f'%(a[:N//2].mean(),a[N//2:].mean()))
