"""bild.py AUSFUHR(stufeN mit netz+mensch.txt) BILDER.bin ZIEL.png sek,sek,...  [ganz|hand]   Einfaches Prüfbild ohne Unity/Blender: Farbe je Teil, Blick von vorn und von links."""
import numpy as np,sys
from PIL import Image,ImageDraw
from lesen import netz,kopf
O,B,ZI,T=sys.argv[1:5];art=sys.argv[5] if len(sys.argv)>5 else 'ganz'
GL,TE,TAKT,NB=kopf(O);NG=len(GL);b=np.fromfile(B,'u1').reshape(NB,-1)
FA={'hand':(226,150,110),'Gesicht_und_Haende':(226,150,110),'hemd':(190,190,175),'hose':(70,80,120),'guertel':(110,60,30),'stiefel':(80,55,40),'tuch':(150,60,50),'hut':(90,75,55),'stab':(150,110,60),'Haar_Kinnbart':(120,110,100),'Haar_Kurzschnitt':(120,110,100)}
AL=[(x,netz(O+'/netz-%02d.bin'%i)) for i,x in enumerate(TE)];po=8+NG*48;SI={}
for x,d in AL:SI[x['name']]=b[:,po];po+=1+4*len(d['form'])
N=[(x,d) for x,d in AL if x['name'] in FA]
rng=np.random.default_rng(1);W,H=420,620;zeilen=[]
for t in T.split(','):
    f=min(NB-1,round(float(t)/TAKT));M=np.tile(np.eye(4),(NG,1,1));M[:,:3]=b[f,8:8+NG*48].copy().view('<f4').reshape(NG,3,4)
    pel=M[GL.index('pelvis')][:3,3];q=M[GL.index('thigh_l')][:3,3]-M[GL.index('thigh_r')][:3,3];q[1]=0;q/=np.linalg.norm(q);vor=np.cross(q,[0,1,0])
    if art in('hand','handr'):mitte=M[GL.index('hand_l' if art=='hand' else 'hand_r')][:3,3];m=.30
    else:mitte=pel-[0,.05,0];m=1.02
    if vor@(M[GL.index('head')][:3,3]*0+M[GL.index('ball_l')][:3,3]-M[GL.index('foot_l')][:3,3])<0:vor=-vor
    reihe=[]
    for blick,re in((-vor,q),(-q,-vor)): # von vorn, von der linken Seite
        bi=np.zeros((H,W,3),'u1')+235;ti=np.full(H*W,1e9);c=np.zeros((H*W,3))+235
        for x,d in N:
            if not SI[x['name']][f]:continue
            kn=x['kn'];P=d['p']
            if x['haut']:
                BI=np.tile(np.eye(4),(len(d['bind']),1,1));BI[:,:3]=d['bind'];K=M[kn]@BI;mm=np.einsum('na,naij->nij',d['gw'],K[d['gi']]);P=np.einsum('nij,nj->ni',mm[:,:3,:3],P)+mm[:,:3,3]
            else:P=P@M[kn[0]][:3,:3].T+M[kn[0]][:3,3]
            for tri in d['tri']:
                A=P[tri];n=np.cross(A[:,1]-A[:,0],A[:,2]-A[:,0]);fl=np.linalg.norm(n,axis=1)/2;s=H/(2*m);k=np.clip((fl*s*s*3).astype(int)+1,1,4000);i=np.repeat(np.arange(len(tri)),k);u=rng.random((len(i),2));z=u.sum(1)>1;u[z]=1-u[z];p=A[i,0]+(A[i,1]-A[i,0])*u[:,:1]+(A[i,2]-A[i,0])*u[:,1:]
                r=p-mitte;X=(W/2+(r@re)*s).astype(int);Y=(H/2-r[:,1]*s).astype(int);tief=r@blick;ok=(X>=0)&(X<W)&(Y>=0)&(Y<H);i,X,Y,tief=i[ok],X[ok],Y[ok],tief[ok]
                nn=n[i]/(2*fl[i][:,None]+1e-12);li=.45+.55*np.abs(nn@(-blick*.7+np.array([0,.6,0])+re*.3));o=np.argsort(-tief);j=(Y*W+X)[o];v=tief[o];g=v<ti[j];jj=j[g];ti[jj]=v[g];c[jj]=np.array(FA[x['name']])*np.clip(li[o][g],0,1.1)[:,None]
        reihe.append(np.clip(c,0,255).astype('u1').reshape(H,W,3))
    im=Image.fromarray(np.concatenate(reihe,1));ImageDraw.Draw(im).text((8,8),t+' s',fill=(0,0,0));zeilen.append(np.asarray(im))
sp=2;zeilen+= [np.full_like(zeilen[0],235)]*(-len(zeilen)%sp);Image.fromarray(np.concatenate([np.concatenate(zeilen[i:i+sp],1) for i in range(0,len(zeilen),sp)])).save(ZI)
