"""schaubild.py FIGUR/stufeN BILDER.bin ZIEL.png bild,bild,... [grad,grad,...] [ausschnitt: ganz|oben|unten|handl|handr]   Prüfbild mit geschlossenen Flächen (menschen).
Farbe je Teil, Rückseiten rötlich, Glut als Punkt 1,30 m vor der Figur auf 0,56 m. Meldet, wie weit Hände in Hemd, Hose und Schürze stecken."""
import numpy as np,sys
from PIL import Image
from numba import njit
from scipy.spatial import cKDTree
from lesen import netz,kopf
O,B,ZI,BS=sys.argv[1:5];GR=[float(x) for x in (sys.argv[5] if len(sys.argv)>5 else '0,45,90,180').split(',')];AU=sys.argv[6] if len(sys.argv)>6 else 'ganz'
GL,TE,TAKT,NB=kopf(O);NG=len(GL);b=np.memmap(B,'u1','r').reshape(NB,-1)
FA={'hand':(222,160,125),'Gesicht_und_Haende':(222,160,125),'hemd':(190,186,165),'hose':(84,92,120),'guertel':(110,60,30),'stiefel':(90,66,50),'tuch':(150,60,50),'schuerze':(120,95,70),'stab':(150,110,60),'hut':(95,80,60),'weste':(95,75,60),'Wams_Hose_Stiefel':(60,95,110),'Fahrtarm_Wicklung':(150,120,85),'Fahrtbein_Wanderstiefel':(110,75,45),'Stiefel_Laufsohle':(60,40,25),'Wickelkragen':(150,60,50),'Nachbar · Wanderstab':(150,110,60),'Nachbar · Filzhut':(95,80,60),'Haar_Kinnbart':(90,75,62),'Haar_Kurzschnitt':(90,75,62)}
AL=[(x,netz(O+'/netz-%02d.bin'%i)) for i,x in enumerate(TE)]
@njit(cache=False)
def male(P,T,c,L,ti,bi):
    H,W=ti.shape
    for t in range(len(T)):
        a,b_,d=P[T[t,0]],P[T[t,1]],P[T[t,2]]
        x0=max(0,int(np.floor(min(a[0],b_[0],d[0]))));x1=min(W-1,int(np.ceil(max(a[0],b_[0],d[0]))));y0=max(0,int(np.floor(min(a[1],b_[1],d[1]))));y1=min(H-1,int(np.ceil(max(a[1],b_[1],d[1]))))
        D=(b_[0]-a[0])*(d[1]-a[1])-(d[0]-a[0])*(b_[1]-a[1])
        if D==0 or x1<x0 or y1<y0:continue
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                u=((b_[0]-x)*(d[1]-y)-(d[0]-x)*(b_[1]-y))/D;v=((d[0]-x)*(a[1]-y)-(a[0]-x)*(d[1]-y))/D;w=1-u-v
                if u<0 or v<0 or w<0:continue
                z=u*a[2]+v*b_[2]+w*d[2]
                if z<ti[y,x]:
                    ti[y,x]=z;l=L[t]
                    for k in range(3):bi[y,x,k]=min(255,c[k]*l)
W,H=420,640;zeilen=[]
for f in [int(x) for x in BS.split(',')]:
    M=np.tile(np.eye(4),(NG,1,1));M[:,:3]=b[f,8:8+NG*48].copy().view('<f4').reshape(NG,3,4);wolke={};N=[]
    po=8+NG*48
    for x,d in AL:
        an=b[f,po];po+=1+4*len(d['form'])
        if not an:continue
        if 'bind' not in d: # festes Teil an einem Gelenk
            K=M[x['kn'][0]];P=d['p']@K[:3,:3].T+K[:3,3];n=d['n']@K[:3,:3].T;n/=np.linalg.norm(n,axis=1)[:,None]+1e-9;wolke[x['name']]=(P,n);N.append((x['name'],P,n,np.concatenate(d['tri'])));continue
        BI=np.tile(np.eye(4),(len(d['bind']),1,1));BI[:,:3]=d['bind'];K=M[x['kn']]@BI;mm=np.einsum('na,naij->nij',d['gw'],K[d['gi']]);P=np.einsum('nij,nj->ni',mm[:,:3,:3],d['p'])+mm[:,:3,3]
        n=np.einsum('nij,nj->ni',mm[:,:3,:3],d['n']);n/=np.linalg.norm(n,axis=1)[:,None]+1e-9;wolke[x['name']]=(P,n);N.append((x['name'],P,n,np.concatenate(d['tri'])))
    if f==int(BS.split(',')[0]):
        print('Teile',list(wolke),'| Boden %.3f m (Sohle)'%wolke.get('stiefel',wolke.get('Stiefel_Laufsohle'))[0][:,1].min())
        for z,v in(('links',-1),('rechts',1)):
            h=wolke.get('hand',wolke['Gesicht_und_Haende'])[0];mi=M[GL.index('hand_l' if v<0 else 'hand_r')][:3,3];hv=h[np.linalg.norm(h-mi,axis=1)<.24]
            for t in('hemd','hose','schuerze','weste'):
                if t in wolke:
                    P,n=wolke[t];l,i=cKDTree(P).query(hv,k=5);g=np.median(np.einsum('nkj,nkj->nk',hv[:,None]-P[i],n[i]),1);g=np.where(l[:,0]<.04,-g,0);print('  Hand',z,'in',t,'%.0f mm, %.1f %% der Punkte'%(1000*max(0,g.max()),100*(g>.004).mean()))
    ma,mitte=(1.0,.92) if AU=='ganz' else (.52,1.28) if AU=='oben' else (.55,.5);reihe=[];quer=np.zeros(3)
    if AU in('handl','handr'):quer=M[GL.index('hand_l' if AU=='handl' else 'hand_r')][:3,3].copy();mitte=quer[1];ma=.21
    for gr in GR:
        w=np.radians(gr);re=np.array([-np.cos(w),0,np.sin(w)]);zu=np.array([np.sin(w),0,np.cos(w)]);s=H/(2*ma);ti=np.full((H,W),1e9);bi=np.full((H,W,3),232.)
        bi[int(H/2+mitte*s):]=(205,200,190) if AU!='oben' else 232
        for nm,P,n,T in N:
            Q=np.stack([W/2+((P-quer)@re)*s,H/2-(P[:,1]-mitte)*s,-(P@zu)],1);A=P[T];nn=np.cross(A[:,1]-A[:,0],A[:,2]-A[:,0]);nn/=np.linalg.norm(nn,axis=1)[:,None]+1e-12;nn*=np.sign(np.einsum('ij,ij->i',nn,n[T].mean(1)))[:,None]
            L=.42+.58*np.clip(nn@(zu*.75+np.array([0,.55,0])+re*.35),0,1);male(Q,T.astype(np.int64),np.array(FA.get(nm,(235,235,235)),float),L,ti,bi)
        x,y=int(W/2+(np.array([0,0,1.3])@re)*s),int(H/2-(.56-mitte)*s)
        if 4<x<W-4 and 4<y<H-4 and gr%180:bi[y-4:y+4,x-4:x+4]=(240,120,20)
        reihe.append(bi)
    zeilen.append(np.concatenate(reihe,1))
Image.fromarray(np.concatenate(zeilen,0).astype('u1')).save(ZI)
