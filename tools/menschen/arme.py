# Kopie aus claude/figurenbau-774e21; Änderung menschen: beim Hemd zählt nur Stoff bis 3 cm Abstand, sonst meldet der offene Saum Tiefe, wo Luft ist.
# Spreizt den linken Arm nur dort ab, wo die Hand in Hose oder Hemd steckt. Die Vorlage bleibt unberührt, es entsteht eine Kopie.
# ALT=Ausfuhr python arme.py ORDNER ZIEL     danach ALT=ZIEL für stellung.py und binden.py ... aus
import numpy as np,sys,os,shutil
from scipy.spatial import cKDTree
from scipy.ndimage import maximum_filter1d,gaussian_filter1d
from lesen import netz,kopf,nummer
Z,ZI=sys.argv[1:3];ALT=os.environ['ALT'];GL,TE,TAKT,NB=kopf(ALT);NG=len(GL);gi=GL.index
G4=nummer(TE,'Gesicht_und');a=netz(ALT+'/netz-%02d.bin'%G4);BI=np.tile(np.eye(4),(NG,1,1))
for j,i in enumerate(TE[G4]['kn']):BI[i,:3]=a['bind'][j]
roh=np.fromfile(ALT+'/bilder.bin','u1').reshape(NB,-1).copy();J=np.zeros((NB,NG,4,4));J[...,3,3]=1;J[:,:,:3]=roh[:,8:8+NG*48].copy().view('<f4').reshape(NB,NG,3,4);S=np.diag([.01,.01,.01,1.])
arm=[i for i,g in enumerate(GL) if g.endswith('_l') and g.startswith(('upperarm','lowerarm','hand','thumb','meta','index','middle','ring','pinky','fore_twist','arm_twist'))]
def stell(d,k,M):m=np.einsum('na,naij->nij',d['gw'][k],M[d['gi'][k]]);return np.einsum('nij,nj->ni',m[:,:3,:3],d['p'][k])+m[:,:3,3],np.einsum('nij,nj->ni',m[:,:3,:3],d['n'][k])
D={t:dict(np.load(Z+'/bund-'+t+'.npz')) for t in('hand','hemd','hose')};h=D['hand'];hk=np.where(np.isin(h['gi'][:,0],arm))[0][::7];r=D['hemd']['p'];ho=D['hose']['p']
kk={'hemd':np.where((np.abs(r[:,0])<.27)&(r[:,2]<1.25))[0],'hose':np.where(ho[:,2]>.4)[0]}
def drehung(ax,w):c,s=np.cos(w),np.sin(w);K=np.array([[0,-ax[2],ax[1]],[ax[2],0,-ax[0]],[-ax[1],ax[0],0]]);return np.eye(3)+s*K+(1-c)*K@K
def um(f,w): # Drehmatrix der Welt um die Schulter, Achse = Blickrichtung des Beckens
    q=J[f,gi('thigh_l'),:3,3]-J[f,gi('thigh_r'),:3,3];q[1]=0;q/=np.linalg.norm(q);ax=np.cross([0,1.,0],q);s=J[f,gi('upperarm_l'),:3,3];R=drehung(ax,w)
    probe=(R@(J[f,gi('hand_l'),:3,3]-s)-(J[f,gi('hand_l'),:3,3]-s))@q
    if probe*w<0 or (w>0 and probe<0):R=drehung(ax,-w)
    T=np.eye(4);T[:3,:3]=R;T[:3,3]=s-R@s;return T
def tief(f,w):
    H,_=stell(h,hk,np.einsum('ij,njk->nik',um(f,w),J[f])@BI@S) if w else stell(h,hk,J[f]@BI@S);b=np.zeros(len(H));u=np.einsum('nij,njk->nik',J[f],BI)@S
    for t,k in kk.items():
        P,N=stell(D[t],k,u);N/=np.linalg.norm(N,axis=1)[:,None]+1e-9;l,i=cKDTree(P).query(H,k=5);g=np.median(np.einsum('nkj,nkj->nk',H[:,None]-P[i],N[i]),1);b=np.maximum(b,np.where(l[:,0]<(.03 if t=='hemd' else .07),-g,0))
    return (b>.003).mean(),b.max()
B=np.arange(0,NB,6);W=np.zeros(len(B));vor=[tief(f,0)[0] for f in B]
for n,f in enumerate(B):
    if vor[n]<.002:continue
    for w in range(1,17):
        W[n]=w
        if tief(f,np.radians(w))[0]<.002:break
w=np.interp(np.arange(NB),B,W);w=gaussian_filter1d(maximum_filter1d(w,25),8);os.makedirs(ZI,exist_ok=True)
for x in os.listdir(ALT):
    if x!='bilder.bin' and os.path.isfile(ALT+'/'+x):shutil.copy(ALT+'/'+x,ZI)
for f in range(NB):
    if w[f]>.02:J[f,arm]=np.einsum('ij,njk->nik',um(f,np.radians(w[f])),J[f,arm])
roh[:,8:8+NG*48]=J[:,:,:3].astype('<f4').reshape(NB,-1).view('u1');roh.tofile(ZI+'/bilder.bin')
nach=[tief(f,0) for f in B];print('Bilder',NB,'davon mit Hand im Stoff vorher %d von %d Stichproben, nachher %d; tiefster Punkt nachher %.0f mm; Winkel bis %.1f Grad, größte Änderung je Bild %.2f Grad'%((np.array(vor)>.002).sum(),len(B),sum(x[0]>.002 for x in nach),1000*max(x[1] for x in nach),w.max(),np.abs(np.diff(w)).max()))
