"""Prüft jede ausgelieferte Stufe von außen, wie der Shader sie zeigt (Rückseiten unsichtbar): Sehstrahlen auf das Haus, Vergleich mit dem ungekürzten Haus.
Fehler = der Strahl läuft mehr als 0,35 m weiter als beim vollen Haus. blender -b -t 1 -P sichtprobe.py -- NAME ..."""
import sys,os,struct,collections;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *
def lies(p):
    b=open(p,'rb').read();n=struct.unpack('<i',b[:4])[0];C=[];T=[];G=[];M=[];o=0
    for t in json.loads(b[4:4+n])['teile']:
        s=4+n+t['versatz'];a=np.frombuffer(b,np.float32,t['ecken']*12,s).reshape(-1,12);i=np.frombuffer(b,np.int32,t['dreiecke']*3,s+t['ecken']*48).reshape(-1,3);C.append(a[:,[0,2,1]]);T.append(i[:,[0,2,1]]+o);M+=[t['stoff']]*len(i);o+=len(a)
    return np.concatenate(C),np.concatenate(T),np.array(M)
class Sicht:
    def __init__(s,co,tri,mat):
        P=co[tri];g=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);s.g=g;s.mat=mat;s.t=BVHTree.FromPolygons(co.tolist(),tri.tolist())
    def weit(s,p,d):
        """Entfernung bis zur ersten Vorderseite; haus_klein ist beidseitig."""
        q=Vector(p);ges=0.
        for _ in range(60):
            h=s.t.ray_cast(q,d,200-ges)
            if h[0] is None:return 999.,-1
            ges+=h[3]+.0004
            if s.g[h[2]]@np.array(d)<0 or s.mat[h[2]]=='haus_klein':return ges,h[2]
            q=h[0]+d*.0004
        return 999.,-1
def strahlen(co,n=9000,saat=5):
    R=np.random.default_rng(saat);lo,hi=co.min(0),co.max(0);m=(lo+hi)/2
    for _ in range(n):
        z=R.uniform(lo,hi);z[2]=max(z[2],.05);a=R.uniform(0,6.283);r=35.;p=np.array([m[0]+r*math.cos(a),m[1]+r*math.sin(a),R.uniform(1.6,9.)]);d=Vector(z-p).normalized();yield p,d
def pruefe(n,stufen=('huelle','nah','mitte','weit','fern')):
    import haeuser as H,spieler,dorf,stadt
    h=H.fertigen(n);aus={}
    for l,ss in((0,stufen),): # Maßstab für alle Stufen ist das volle feine Haus
        if not ss:continue
        V=H.biege(h.netz(l),h.saat,h.durchhang);voll=Sicht(V.co,V.tri,np.array([MAT[i] for i in V.mat]));S={}
        for s in ss:
            if s=='nah':a,b=(lies(f'{ZIEL}/Haeuser/{n}-{k}.netz.bytes') for k in('huelle','innen'));S[s]=Sicht(np.concatenate([a[0],b[0]]),np.concatenate([a[1],b[1]+len(a[0])]),np.concatenate([a[2],b[2]]))
            else:S[s]=Sicht(*lies(f'{ZIEL}/Haeuser/{n}-{s}.netz.bytes'))
        z={s:[0,[]] for s in ss};ges=0
        for p,d in strahlen(V.co):
            e,i=voll.weit(p,d)
            if e>900:continue
            ges+=1
            for s in ss:
                w=S[s].weit(p,d)[0]
                if w>e+.35:z[s][0]+=1;z[s][1].append(np.round(np.array(p)+np.array(d)*e,1).tolist()+[str(voll.mat[i])])
        for s in ss:
            c=collections.Counter((round(q[0]),round(q[1]),round(q[2]),q[3]) for q in z[s][1]);aus[s]=z[s][0]/ges;print('SICHT',n,s,'Strahlen',ges,'Löcher',z[s][0],f'{100*z[s][0]/ges:.2f} %',c.most_common(4),flush=True)
    return aus
if __name__=='__main__':
    import collections
    for n in sys.argv[sys.argv.index('--')+1:]:pruefe(n)
