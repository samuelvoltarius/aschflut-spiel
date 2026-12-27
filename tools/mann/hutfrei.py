# python hutfrei.py AUSFUHR KEYS.json WAFFE.bytes ZIEL.json ART[,ART]   rückt die Waffe vor, bis sie eine Hutkrempe mit 8 mm Luft passiert
import sys,json
from hammer import *
hut=[t for t in m.teile if 'hut' in t['name'].lower()];T=json.load(open(sys.argv[2]))
def luft(K,u,n):
    F,H,B,fe,fa,*_=pose(K,u,n);G=np.tile(np.eye(4),(len(N),1,1));G[:,:3,:3]=F.R;G[:,:3,3]=F.p
    P=np.concatenate([np.einsum('nij,nj->ni',(M:=m.matrizen(t,G))[:,:3,:3],t['netz']['p'])+M[:,:3,3] for t in hut]);d,_=cKDTree(P).query(PR@B.T+H);return (d-RAD).min(),max(x[0] for x in fa)
for n in sys.argv[5].split(','):
    K=T[n][2];x=np.array([z[0] for z in K]);US=np.linspace(.2,.95,46)
    for lauf in range(30):
        L=[luft(K,u,n) for u in US];sch=min(l for l,_ in L)
        if sch>=.008:break
        V=np.zeros(len(K))
        for u,(l,_) in zip(US,L):
            if l>=.008:continue
            i=min(max(np.searchsorted(x,u)-1,0),len(K)-2);f=(u-x[i])/(x[i+1]-x[i]);V[i]=max(V[i],(1-f)*.012);V[i+1]=max(V[i+1],f*.012)
        for i in range(1,len(K)):
            if K[i][0]<.95:K[i][19]+=V[i]
    print(n,'Laeufe',lauf,'Luft cm',round(100*sch,2),'Arm fehlt cm',round(100*max(a for _,a in L),1),flush=True)
json.dump(T,open(sys.argv[4],'w'))
