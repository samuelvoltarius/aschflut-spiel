import sys;sys.path.insert(0,'tools/mann')
NEU=sys.argv.pop(1)
import hammer as h
from hammer import *
from scipy.optimize import least_squares
T=json.load(open(sys.argv[4])) if len(sys.argv)>4 else None
n=Mensch(NEU);nr=[I.get(g,-1) for g in n.gelenk];t=[x for x in n.teile if x['name'] in('hand','Gesicht_und_Haende')];t=[x for x in t if x['name']=='hand'] or t;t=t[0]
RAD_=2.05
def haut():
    F,H,B,*_=pose(T['schlag1'][2],0,'schlag1');G=np.tile(np.eye(4),(len(nr),1,1))
    for k,i in enumerate(nr):
        if i>=0:G[k,:3,:3]=F.R[i];G[k,:3,3]=F.p[i]
    p,_=n.stelle(t,G,np.zeros(len(t['netz']['form'])));return (p-H)@B,F
q0,F=haut()
# Zuordnung je Punkt: naechstes Glied (Mitte zwischen Gelenk und Kind)
def zu(s):
    gl=[]
    for f in('index','middle','ring','pinky','thumb'):
        for j in(1,2,3):gl.append((f'{f}_0{j}_{s}',f,j))
    return gl
H0,B0=[x for x in pose(T['schlag1'][2],0,'schlag1')[1:3]]
def mitten(F,s):
    P=[];
    for g,f,j in zu(s):
        a=F.p[I[g]];b=F.p[I[f'{f}_0{j+1}_{s}']] if j<3 else a+.8*(a-F.p[I[f'{f}_02_{s}']]);P.append((a+b)/2)
    P.append((F.p[I['hand_'+s]]+F.p[I['middle_01_'+s]])/2);return (np.array(P)-H0)@B0
from scipy.spatial import cKDTree
ZU={}
for s in'rl':
    m=mitten(F,s);d,k=cKDTree(m).query(q0);ZU[s]=np.where(d<.06,k,-1)
def rmin(q,s):
    r=100*np.linalg.norm(q[:,[0,2]],axis=1);o=[]
    for k in range(16):
        x=r[ZU[s]==k];o.append(np.percentile(x,2) if len(x)>20 else np.nan)
    return np.array(o)
def setze(x):h.FING[:]=x[:12];h.TIEF[0]=x[12];h.DAUM[:]=x[13:22].reshape(3,3);h.LANG[0]=x[22]
x0=np.r_[np.tile([55,65,40],4),.032,h.DAUM.ravel(),.082];sk=np.r_[np.full(12,30.),.01,np.full(9,.5),.01]
lo=np.r_[np.tile([25,35,15],4),.022,x0[13:22]-.6,.07];hi=np.r_[np.tile([90,105,70],4),.045,x0[13:22]+.6,.095]
welche=np.r_[np.arange(12)%3!=9]
def zeig(n_):
    q,_=haut();print(n_)
    for s in'rl':r=100*np.linalg.norm(q[ZU[s]>=0][:,[0,2]],axis=1);print(' ',s,'Glieder',np.round(rmin(q,s),2),'Punkte tiefer als 3 mm',int((r<RAD_-.3).sum()),'tiefste cm',round(RAD_-r.min(),2))
zeig('vorher')
def res(y):
    setze(x0+y*sk);q,_=haut();e=np.concatenate([np.nan_to_num(rmin(q,s)-(RAD_-.06)) for s in'rl']);e=np.where(e<0,3*e,e);w=(x0+y*sk)[:12].reshape(4,3);return np.r_[e,.08*y,.02*(w[1:]-w[:-1]).ravel()]
G0=np.r_[55.4,53.1,24.7,65.3,54.1,24.4,61.3,50.6,19.2,47.8,46.2,18.2,.039,.206,.669,.476,-.229,.449,.677,-.648,.728,0,.0716]
setze(G0);zeig('Werte vom alten Netz')
import os
if os.environ.get('NURMESSEN'):sys.exit()
x0=G0;lo=np.minimum(lo,x0-1e-3);hi=np.maximum(hi,x0+1e-3)
L=least_squares(res,np.zeros(len(x0)),bounds=((lo-x0)/sk,(hi-x0)/sk),diff_step=.02,max_nfev=16);x=x0+L.x*sk;setze(x);zeig('nachher')
print('FING',np.round(x[:12],1).tolist(),'TIEF',round(x[12],4),'DAUM',np.round(x[13:22],3).tolist(),'LANG',np.round(x[22:],4).tolist())
