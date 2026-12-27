"""stabfall.py VORLAGE ZIEL HOEHEN.csv   Lässt den Wanderstab nach dem Schreck umfallen und liegen, statt ihn auszublenden (Rechnung wie G2Lebendig.Stabfall).
VORLAGE = Ausfuhr mit spur.csv, ZIEL = Ordner mit stufe0..3/bilder.bin. Unsichtbar erst, wenn 20 cm Wasser darüber stehen. Mehrfach anwendbar."""
import numpy as np,sys
from scipy.interpolate import griddata
from lesen import netz,kopf
V,ZI,HO,FI=sys.argv[1:5];GL,TE,TAKT,NB=kopf(V);NG=len(GL);i=GL.index('Nachbar · Wanderstab');kl=8+NG*48
b=np.fromfile(V+'/bilder.bin','u1').reshape(NB,-1);J=b[:,8:kl].copy().view('<f4').reshape(NB,NG,3,4);p=kl
for k,x in enumerate(TE):
    if 'Wanderstab' in x['name']:sicht=b[:,p].copy()
    p+=1+4*len(netz(V+'/netz-%02d.bin'%k)['form'])
ab=int(np.where(sicht==0)[0][0]);S=np.eye(4);S[:3]=J[ab-1,i]
spur=np.genfromtxt(V+'/spur.csv',delimiter=';',names=True);h=np.genfromtxt(HO,delimiter=';',skip_header=1);hoch=lambda x,z:griddata(h[:,:2],h[:,2],np.c_[x,z])
pegel=lambda t:np.interp(t,[0,4,6,8,11,15,18],[-1.15,-.35,0,.18,.42,.70,.80])
q=J[ab-1,GL.index('thigh_r'),:,3]-J[ab-1,GL.index('thigh_l'),:,3];q[1]=0;q/=np.linalg.norm(q);vor=np.cross(q,[0,1,0]);r=q+vor*.35;r/=np.linalg.norm(r);a=np.cross([0,1,0],r)
gr=np.linalg.norm(S[:3,1]);fuss=S[:3,3]-S[:3,1]/gr*1.16*gr;mann=hoch(spur['x'],spur['z']);K=np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]]);aus=NB
for f in range(ab,NB):
    s=(f-ab+1)*TAKT;w=min(89.4,3+7*np.cosh(min(5,3.6*s))-7);n=s-.92
    if 0<n<.24:w-=7*np.sin(np.pi*n/.24)
    w=np.radians(w);R=np.eye(3)+np.sin(w)*K+(1-np.cos(w))*K@K;M=S.copy();M[:3,:3]=R@S[:3,:3];M[:3,3]=fuss+R@(S[:3,3]-fuss)
    M[1,3]+=.022*np.sin(w)+hoch(fuss[0],fuss[2])[0]-mann[f];J[f,i]=M[:3]
    if aus==NB and pegel(f*TAKT)-hoch(fuss[0],fuss[2])[0]>.2:aus=f
print('fällt ab %.2f s nach'%(ab*TAKT),r.round(2),'liegt von',fuss.round(2),'bis',(M[:3,3]+M[:3,1]*.336).round(2),'unter Wasser ab %.2f s'%(aus*TAKT))
for s in range(4):
    G,T,_,_=kopf(FI+'/stufe%d'%s);o=np.fromfile(ZI+'/stufe%d/bilder.bin'%s,'u1').reshape(NB,-1).copy();o[:,8+i*48:8+i*48+48]=J[:,i].astype('<f4').reshape(NB,12).view('u1');p=kl
    for k,x in enumerate(T):
        if x['name']=='stab':o[:,p]=np.arange(NB)<aus
        p+=1+4*len(netz(FI+'/stufe%d/netz-%02d.bin'%(s,k))['form'])
    assert p==o.shape[1];o.tofile(ZI+'/stufe%d/bilder.bin'%s)
