# python kleidersuche.py NETZORDNER ALT x HAMMER.bytes KEYS.json  Rückt Schlüsselbilder, bis Hand und Waffe frei von der weiten Kleidung sind
import sys,copy,itertools;sys.path.insert(0,'tools/mann');NEU=sys.argv.pop(1)
from hammer import *
from scipy.spatial import cKDTree
T=json.load(open(sys.argv[4]));n=Mensch(NEU);nr=[I.get(g,-1) for g in n.gelenk];TE={t['name']:t for t in n.teile}
b=open(sys.argv[3],'rb').read();q=struct.unpack_from('<i',b)[0];t=json.loads(b[4:4+q])['stufen'][0]['teile'][0];hp=np.frombuffer(b,'<f4',15*t['ecken'],4+q+t['versatz']).reshape(-1,15)[::3,:3].astype(float)
f=TE['hand'];ha=f['netz']['p'];LI=None
def nor(p,f):
    m=np.cross(p[f[:,1]]-p[f[:,0]],p[f[:,2]]-p[f[:,0]]);r=np.zeros_like(p);[np.add.at(r,f[:,k],m) for k in range(3)];return r/np.maximum(np.linalg.norm(r,axis=1,keepdims=True),1e-12)
def tief(q,p,N,rand=.035):
    a,j=cKDTree(p).query(q,distance_upper_bound=rand);ok=np.isfinite(a);s=np.einsum('ij,ij->i',q[ok]-p[j[ok]],N[j[ok]]);return 100*max(0,-s.min()) if len(s) else 0
kn=[k for k,x in enumerate(TE['hand']['knochen']) if x>=0 and n.gelenk[x].endswith('_l')]
hi,hw=TE['hand']['netz']['haut'];LI=(np.isin(hi,kn)*hw).sum(1)>.5
h=TE['hemd'];hm,hg=h['netz']['haut'];AERM=np.array([n.gelenk[h['knochen'][hm[i,hg[i].argmax()]]].startswith('lowerarm') for i in range(len(hm))])
def mess(K,name,us):
    o=[]
    for u in us:
        F,H,B,*r=pose(K,u,name);G=np.tile(np.eye(4),(len(nr),1,1))
        for k,i in enumerate(nr):
            if i>=0:G[k,:3,:3]=F.R[i];G[k,:3,3]=F.p[i]
        P={k:n.stelle(TE[k],G,np.zeros(len(TE[k]['netz']['form'])))[0] for k in('hose','hemd','hand')};No={k:nor(P[k],np.concatenate(TE[k]['netz']['tri'])) for k in('hose','hemd')};w=hp@B.T+H
        P['hemd']=P['hemd'][~AERM];No['hemd']=No['hemd'][~AERM] # Manschette an der greifenden Hand zaehlt nicht
        o.append([tief(P['hand'][LI],P['hose'],No['hose']),tief(P['hand'][~LI],P['hose'],No['hose']),tief(w,P['hose'],No['hose']),tief(w,P['hemd'],No['hemd'])])
    return np.array(o)
def suche(name,us,K,treff,raster):
    best=None
    for d in itertools.product(*[r[1] for r in raster]):
        X=copy.deepcopy(K)
        for (sp,_),v in zip(raster,d):
            for z in X:
                if z[0] in treff:z[sp]+=v
        m=mess(X,name,us);c=m.max()*1+m.sum()*.1+3*np.abs(d).sum()
        if best is None or c<best[0]:best=(c,d,m,X)
    print(name,'vorher',mess(K,name,us).max(0).round(2),'nachher',best[2].max(0).round(2),'(li Hand/Hose, re Hand/Hose, Waffe/Hose, Waffe/Hemd) Versatz',best[1],flush=True);return best[3]
if __name__=='__main__':
    T['hammerfall'][2]=suche('hammerfall',(.9,1,1.2,1.42,1.6),T['hammerfall'][2],(1,1.12,1.42),[(19,(0,.03,.06)),(17,(0,.03)),(9,(0,-.03,-.06)),(18,(0,.03))])
    # Bodenkontakt im Treffer bleibt: Hoehe nur im Ausklang
    print('schlag2 u',[z[0] for z in T['schlag2'][2]],'verstauen u',[z[0] for z in SCHLAG['verstauen'][2]])
    m2=[z[0] for z in T['schlag2'][2] if .3<z[0]<1]
    T['schlag2'][2]=suche('schlag2',(.3,.5,.65,.75,.85,1,1.2,1.5),T['schlag2'][2],m2,[(19,(0,.03,.06,.09)),(17,(0,.03,.06,-.03))])
    T['schlag2'][2]=suche('schlag2',(.75,.85,1,1.2,1.35,1.5),T['schlag2'][2],[z[0] for z in T['schlag2'][2] if 1<=z[0]<1.8],[(19,(0,.02,.04)),(17,(0,.02,.04))])
    V=[SCHLAG['verstauen'][0],SCHLAG['verstauen'][1],[[float(x) for x in z] for z in SCHLAG['verstauen'][2]]]
    V[2]=suche('verstauen',(.45,.55,.63,.7,.74,.78,.86,.94),V[2],(.63,.82),[(17,(0,.04,.08)),(19,(0,-.04,.04)),(20,(0,.15,.3)),(22,(0,-.15,.15))]);T['verstauen']=V
    json.dump(T,open(sys.argv[4].replace('-fertig','').replace('.json','-neu.json'),'w'))
