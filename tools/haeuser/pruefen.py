"""Anschlüsse prüfen. blender -b -P pruefen.py -- schindel fachwerk|...  oder  --haus NAME
1. Lichtdicht: Strahlen aus dem Innenraum dürfen nirgends entkommen. 2. Deckungsgleiche Flächen verschiedener Teile (Flackern)."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *
def baum(N):return BVHTree.FromPolygons(N.co.tolist(),N.tri.tolist())
def dicht(N,punkte,strahlen=14000,saat=1):
    t=baum(N);R=np.random.default_rng(saat);weg=[]
    for p in punkte:
        d=R.normal(size=(strahlen,3));d/=np.linalg.norm(d,axis=1,keepdims=True)
        for q in d.tolist():
            h=t.ray_cast(Vector(p),Vector(q),200)
            if h[0] is None and q[2]>-.02:weg.append((p,q)) # nach unten schließt das Gelände
    return weg
def ort(p,q,B,T,H=3):
    """Austrittspunkt grob: Schnitt mit dem Hauskörper."""
    p,q=np.array(p),np.array(q);s=[(((g-p[a])/q[a])) for a,g in((0,0),(0,B),(1,0),(1,T),(2,0)) if abs(q[a])>1e-6];s=min(x for x in s if x>0);r=p+q*s;return tuple((np.round(r*4)/4).tolist())
def flackern(liste,tol=.0006):
    """Paare gleich gerichteter, deckungsgleicher Dreiecke aus verschiedenen Teilen."""
    co=[];tr=[];we=[];o=0
    for i,(N,M) in enumerate(liste):M=np.array(M);co.append(N.co@M[:3,:3].T+M[:3,3]);t=N.tri[:,::-1] if np.linalg.det(M[:3,:3])<0 else N.tri;tr.append(t+o);we+=[i]*len(t);o+=len(N.co)
    co=np.concatenate(co);tr=np.concatenate(tr);we=np.array(we);P=co[tr];n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);a=np.linalg.norm(n,axis=1)/2;n=n/(2*a[:,None]+1e-12);t=BVHTree.FromPolygons(co.tolist(),tr.tolist());c=P.mean(1);f=collections.Counter();fl=0.
    for i in np.nonzero(a>4e-4)[0]:
        for q,m,j,d in t.find_nearest_range(Vector(c[i]),tol):
            if we[j]!=we[i] and m.dot(Vector(n[i]))>.9995:f[tuple(sorted((int(we[i]),int(we[j]))))]+=a[i];fl+=a[i];break
    return f,fl
import collections
def melde(name,N,liste,punkte,B,T,namen):
    w=dicht(N,punkte);c=collections.Counter(ort(p,q,B,T) for p,q in w);f,fl=flackern(liste);g=collections.Counter()
    for (i,j),a in f.items():g[' + '.join(sorted((namen[i],namen[j])))]+=a
    print('PRUEF',name,'Strahlen',14000*len(punkte),'entkommen',len(w),c.most_common(8),'| deckungsgleich m²',round(fl,4),[(k,round(v,4)) for k,v in g.most_common(8)],flush=True)
def muster(art,wand,gi):
    h=Haus('m');B,T=6,6;h.sockel((0,0),B,T);h.boden((0,0),B,T,0,'boden_stein' if wand=='stein' else 'boden_dielen');h.knoten((0,0),B,T,0,'pfosten_stein' if wand=='stein' else 'pfosten_holz');v={'fachwerk':['fachwerk_a','fachwerk_b','fachwerk_mann','fachwerk_kreuz'],'stein':['stein_voll','stein_voll_b']*2,'bohlen':['bohlen_voll']*4}[wand];f=wand+'_fenster'
    h.wand((0,0),B,T,0,'vorn',[v[0],wand+'_tuer',f]);h.wand((0,0),B,T,0,'rechts',[v[1],f,v[2]]);h.wand((0,0),B,T,0,'hinten',[v[3],f,v[0]]);h.wand((0,0),B,T,0,'links',[v[2],v[1],v[3]]);h.dach((0,0),B,T,3,art,gauben=(1,),giebel=gi);return h,B,T
def breit(art,wand,T,l):
    """Andere Hausbreite, zwei Geschosse, halbe Felder, Vordach, Tor."""
    h=Haus('b');B=6;f=wand+'_fenster';v=wand+('_a' if wand=='fachwerk' else '_voll');H=wand+'_halb';kn='pfosten_stein' if wand=='stein' else 'pfosten_holz'
    h.sockel((0,0),B,T);h.boden((0,0),B,T,0,'boden_dielen')
    for z in(0,3):
        h.knoten((0,0),B,T,z,kn)
        for y,d,ox in((0,0,0),(T,180,B)):h.setze('pfosten_holz',1,y,z);h.setze(H,0 if not d else 1,y,z,d);h.setze(H,1 if not d else 2,y,z,d)
        h.wand((0,0),B,T,z,'vorn',[None,'bohlen_tor' if not z else f,f]);h.wand((0,0),B,T,z,'hinten',[v,f,None]);h.wand((0,0),B,T,z,'rechts',[v]*(T//2));h.wand((0,0),B,T,z,'links',[v]*(T//2))
    for x in(2,4):h.setze('vordach_feld',x,0)
    h.setze('vordach_ende_l',2,0);h.setze('vordach_ende_r',6,0);h.dach((0,0),B,T,6,art,giebel='fachwerk');return h,B,T
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    for k in a:
        art,wand,gi,l=k.split(',');h,B,T=breit(art,wand,int(gi),l) if gi.isdigit() else muster(art,wand,gi);l=int(l);melde(k,h.netz(l),[(hol_teil(q[0])[0][l],h.matrix(q)) for q in h.l],[(1.2,1.2,1.5),(4.8,T-1.4,1.5),(3,T/2,7. if gi.isdigit() else 4.2)],B,T,[q[0] for q in h.l])
