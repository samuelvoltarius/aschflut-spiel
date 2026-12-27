# python speernetz.py ZIELORDNER   Platzhalterspeer im Netzformat der Klassenwaffen, bis der echte gebaut ist. Ursprung = hintere Hand, +y zur Spitze.
import sys,os,json,struct,numpy as np
from PIL import Image
Z=sys.argv[1];os.makedirs(Z,exist_ok=True);V=[];T=[]
def rohr(P,u0,u1,n=20): # P: Liste (y, Breite x, Dicke z)
    a=len(V);P=np.array(P,float)
    for i,(y,b,d) in enumerate(P):
        k,l=P[max(i-1,0)],P[min(i+1,len(P)-1)];st=(l[1]-k[1])/max(l[0]-k[0],1e-6)
        for j in range(n+1):
            w=2*np.pi*j/n;c,s=np.cos(w),np.sin(w);q=np.array([c*d,-st*min(b,d),s*b]);q/=np.linalg.norm(q)+1e-9
            V.append([c*b,y,s*d,*q,-s,0,c,1,u0+(u1-u0)*j/n,y*.8,0,0,0])
    for i in range(len(P)-1):
        for j in range(n):p=a+i*(n+1)+j;T.extend([[p,p+n+1,p+1],[p+1,p+n+1,p+n+2]])
rohr([(-.55,.002,.002),(-.548,.012,.012),(-.50,.0145,.0145)],.55,.95)
rohr([(-.50,.0155,.0155),(0,.0165,.0165),(.5,.016,.016),(1.08,.0145,.0145)],.03,.47)
rohr([(1.0,.019,.019),(1.08,.0185,.0185),(1.14,.014,.012),(1.17,.022,.009),(1.23,.034,.008),(1.30,.029,.007),(1.38,.016,.005),(1.45,.001,.001)],.55,.95,24)
v=np.array(V,'<f4');t=np.array(T,'<i4')
teil=dict(name='speer',textur='',ecken=len(v),dreiecke=len(t),versatz=0)
k=json.dumps(dict(name='speer-muster',griffe=[dict(name='haupthand',ort=[0,0,0],achse=[0,1,0]),dict(name='zweithand',ort=[0,.45,0],achse=[0,1,0])],stufen=[dict(teile=[teil])]*4)).encode()
open(Z+'/netz.bytes','wb').write(struct.pack('<i',len(k))+k+v.tobytes()+t.tobytes())
r=np.random.default_rng(3);h=np.zeros((512,512,3))
f=np.cumsum(r.normal(0,1,(1,256)),1);f=(f-f.min())/(np.ptp(f));h[:,:256]=np.array([104,72,44])*(.72+.4*f[...,None]);h[:,256:]=np.array([148,150,152])*(.9+.1*r.random((512,256,1)))
Image.fromarray(h.clip(0,255).astype('u1')).save(Z+'/farbe.png');Image.new('RGB',(64,64),(128,128,255)).save(Z+'/relief.png')
