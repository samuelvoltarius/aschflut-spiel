"""Zeichnet die sechs vermessenen Koepfe (--formmassprobe) mit Millimeterraster, von vorn und von der Seite.
Aufruf: python tools/charakter/kopfpunkte.py ORDNER ZIEL.png"""
import struct,sys
import numpy as np
from PIL import Image,ImageDraw
def lies(p):
    b=open(p,'rb').read();o=0;t=[]
    while o<len(b):
        n=s=0
        while True:
            c=b[o];o+=1;n|=(c&127)<<s;s+=7
            if c<128:break
        name=b[o:o+n].decode();o+=n;k=struct.unpack_from('<i',b,o)[0];o+=4
        t.append((name,np.frombuffer(b,'<f4',k*3,o).reshape(-1,3)));o+=k*12
    return t
def bild(q,achse,S=4,B=145,H0=-120,H1=155):
    # achse 0: von vorn (x rechts), 1: Seite (z rechts); mm
    W=2*B*S;H=(H1-H0)*S;z=np.full((H,W),-1e9);im=np.zeros((H,W))
    t=q.reshape(-1,3,3)*1000;n=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);n/=np.linalg.norm(n,axis=1)[:,None]+1e-9
    # Punkte dicht auf den Dreiecken
    N=6 if len(t)>50000 else 28
    for u,v in [(i/N,j/N) for i in range(N+1) for j in range(N+1-i)]:
        p=t[:,0]*(1-u-v)+t[:,1]*u+t[:,2]*v
        h,d=(p[:,0],p[:,2]) if achse==0 else (p[:,2],p[:,0])
        X=((h+B)*S).astype(int);Y=((H1-p[:,1])*S).astype(int);ok=(X>=0)&(X<W)&(Y>=0)&(Y<H)
        X,Y,d2=X[ok],Y[ok],d[ok];ord=np.argsort(d2);X,Y,d2=X[ord],Y[ord],d2[ord]
        L=n if achse==0 else n[:,[2,1,0]];l=np.abs(L[ok][ord]@np.array([.45,.45,.77]));m=d2>z[Y,X];z[Y[m],X[m]]=d2[m];im[Y[m],X[m]]=.15+.85*l[m]
    return im
if __name__=='__main__':
    reihe=[]
    for k in range(6):
        t=lies(f'{sys.argv[1]}/kopf{k}.bin')
        haut=[q for n,q in t if n.split('|')[2] in('0','1','3','50','51','52')]
        if k==0 or k==3:print(k,[(n,len(q)) for n,q in t if n.split('|')[2] in('0','1','2','3','4','5','6','7','50','51','52','53')])
        q=np.concatenate(haut);z=[]
        for a in(0,1):
            im=Image.fromarray((bild(q,a)*255).astype('uint8')).convert('RGB');d=ImageDraw.Draw(im)
            for m in range(-140,141,10):d.line([((m+145)*4,0),((m+145)*4,im.height)],fill=(255,80,80) if m%50==0 else (70,70,110));d.text(((m+145)*4+1,1),str(m),fill=(255,255,0))
            for m in range(-120,151,10):d.line([(0,(155-m)*4),(im.width,(155-m)*4)],fill=(255,80,80) if m%50==0 else (70,70,110));d.text((1,(155-m)*4),str(m),fill=(255,255,0))
            z.append(np.array(im))
        reihe.append(np.concatenate(z,1))
        for n,p in t:
            if 'Iris' in n or n.split('|')[2]=='3':
                for s in(-1,1):
                    c=p[p[:,0]*s>0]*1000
                    if len(c):print(k,n,s,'Mitte',((c.min(0)+c.max(0))/2).round(1),'max z',c[:,2].max().round(1))
    Image.fromarray(np.concatenate([np.concatenate(reihe[:3],0),np.concatenate(reihe[3:],0)],1)).save(sys.argv[2])
