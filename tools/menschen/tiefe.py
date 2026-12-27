"""tiefe.py ORDNER KLEID [SEITE]   Wann und wie tief steckt die Hand (l/r) in Hemd oder Hose? Nur Messung, gleiche Rechnung wie arme.py."""
import numpy as np,sys
from scipy.spatial import cKDTree
from lesen import netz,kopf,nummer
A,Z=sys.argv[1:3];s=sys.argv[3] if len(sys.argv)>3 else 'l'
GL,TE,TAKT,NB=kopf(A);NG=len(GL);G4=nummer(TE,'Gesicht_und');a=netz(A+'/netz-%02d.bin'%G4);BI=np.tile(np.eye(4),(NG,1,1))
for j,i in enumerate(TE[G4]['kn']):BI[i,:3]=a['bind'][j]
b=np.fromfile(A+'/bilder.bin','u1').reshape(NB,-1);J=np.zeros((NB,NG,4,4));J[...,3,3]=1;J[:,:,:3]=b[:,8:8+NG*48].copy().view('<f4').reshape(NB,NG,3,4);S=np.diag([.01,.01,.01,1.])
def st(d,k,M):
    m=np.einsum('na,naij->nij',d['gw'][k],M[d['gi'][k]]);return np.einsum('nij,nj->ni',m[:,:3,:3],d['p'][k])+m[:,:3,3],np.einsum('nij,nj->ni',m[:,:3,:3],d['n'][k])
D={t:dict(np.load(Z+'/bund-'+t+'.npz')) for t in('hand','hemd','hose')};h=D['hand']
arm=[i for i,g in enumerate(GL) if g.endswith('_'+s) and g.startswith(('hand','thumb','meta','index','middle','ring','pinky'))]
hk=np.where(np.isin(h['gi'][:,0],arm))[0][::7];r=D['hemd']['p'];ho=D['hose']['p'];kk={'hemd':np.where((np.abs(r[:,0])<.27)&(r[:,2]<1.25))[0],'hose':np.where(ho[:,2]>.4)[0]}
for f in range(0,NB,6):
    u=J[f]@BI@S;H,_=st(h,hk,u);z=[]
    for t,k in kk.items():
        P,N=st(D[t],k,u);N/=np.linalg.norm(N,axis=1)[:,None]+1e-9;l,i=cKDTree(P).query(H,k=5);g=np.median(np.einsum('nkj,nkj->nk',H[:,None]-P[i],N[i]),1);e=np.where(l[:,0]<(.03 if t=='hemd' else .07),-g,0)
        if (e>.003).mean()>.002:q=e.argmax();z.append('%s %.0f%% %.0fmm an %s'%(t,100*(e>.003).mean(),1000*e.max(),GL[h['gi'][hk[q],0]]))
    if z:print('%.1f s'%(f*TAKT),'; '.join(z))
