"""Fertige Häuser prüfen: (1) dicht: Strahlen aus den Räumen, (2) begehbar: Weg einer 1,8 m hohen, 0,5 m breiten Figur von draußen in jeden Raum über die Kollisionskörper.
blender -b -P pruefhaus.py -- NAME ..."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from pruefen import *
from collections import deque
def spalten(k,X_,Y_,r):
    """Höhenbereich eines Kastens über jedem Rasterpunkt, seitlich um r verbreitert."""
    if 'rampe' in k:
        x0,z0,x1,z1=k['rampe'];x,y,z,w=k['lage'];a=math.radians(w);px=(X_-x)*math.cos(a)+(Y_-y)*math.sin(a);py=-(X_-x)*math.sin(a)+(Y_-y)*math.cos(a);h=z+z0+(np.clip(px,x0,x1)-x0)/(x1-x0)*(z1-z0);m=(px>x0-r)&(px<x1+r)&(py>.04-r)&(py<.94+r);return m,h-.25,h
    a=math.radians(k['dreh']);R=np.array([[math.cos(a),-math.sin(a),0],[math.sin(a),math.cos(a),0],[0,0,1]]);n=math.radians(k.get('neigung') or 0);R=R@np.array([[1,0,0],[0,math.cos(n),-math.sin(n)],[0,math.sin(n),math.cos(n)]]);h=np.array(k['mass'])/2+np.array([r,r,0]);d=np.stack([X_-k['mitte'][0],Y_-k['mitte'][1],np.full_like(X_,-k['mitte'][2])],-1)@R;v=R[2];lo=np.full(X_.shape,-1e9);hi=np.full(X_.shape,1e9)
    for i in range(3):
        if abs(v[i])<1e-6:m=np.abs(d[...,i])<=h[i];lo=np.where(m,lo,1e9);hi=np.where(m,hi,-1e9)
        else:a_,b_=(-h[i]-d[...,i])/v[i],(h[i]-d[...,i])/v[i];lo=np.maximum(lo,np.minimum(a_,b_));hi=np.minimum(hi,np.maximum(a_,b_))
    return hi>lo,lo,hi
def begehbar(J,q=.1,r=.25,H=1.8,stufe=.36):
    K=J['koll'];lo,hi=J['grenzen']['min'],J['grenzen']['max'];x=np.arange(lo[0]-1.5,hi[0]+1.5,q);y=np.arange(lo[2]-1.5,hi[2]+1.5,q);X_,Y_=np.meshgrid(x,y,indexing='ij');st=[[(0.)] for _ in range(X_.size)];sp=[[] for _ in range(X_.size)]
    for k in K:
        c=np.array(k['mitte'] if 'rampe' not in k else [*k['lage'][:2],0]);R=np.linalg.norm(k['mass'])/2+r+(4 if 'rampe' in k else 0);i=np.nonzero((np.abs(X_-c[0])<R)&(np.abs(Y_-c[1])<R))
        if not len(i[0]):continue
        for rr,ziel in((.02,st),(r,sp)):
            m,a,b=spalten(k,X_[i],Y_[i],rr);f=np.ravel_multi_index(i,X_.shape)
            for j in np.nonzero(m)[0]:ziel[f[j]].append(float(b[j]) if ziel is st else(float(a[j]),float(b[j])))
    boden=[[z for z in sorted(set(round(h,2) for h in s)) if all(b<=z+stufe or a>=z+H for a,b in sp[i])] for i,s in enumerate(st)];n,m=X_.shape;frei={(0,0.)};w=deque([(0,0.)])
    while w:
        i,z=w.popleft();a,b=divmod(i,m)
        for da,db in((1,0),(-1,0),(0,1),(0,-1)):
            if 0<=a+da<n and 0<=b+db<m:
                j=(a+da)*m+b+db
                for h in boden[j]:
                    if abs(h-z)<=stufe and (j,h) not in frei:frei.add((j,h));w.append((j,h))
    return frei,boden,x,y,m
if __name__=='__main__':
    for n in sys.argv[sys.argv.index('--')+1:]:
        d=np.load(f'{ARBEIT}/ganz-{n}.npz');N=Netz(*(d[f+'0'] for f in('co','tri','no','uv','fa','mat')));J=json.load(open(f'{ARBEIT}/haus-{n}.json'));L=[(l['ort'][0],l['ort'][2],l['ort'][1]) for l in J['licht'] if l['staerke']>=.5];t=baum(N);R=np.random.default_rng(2);weg=collections.Counter();ges=0
        for p in L:
            p=(p[0]+.05,p[1]+.35 if n!='x' else p[1],p[2]+.45);D=R.normal(size=(5000,3));D/=np.linalg.norm(D,axis=1,keepdims=True)
            for q in D[D[:,2]>-.35]:
                ges+=1
                if t.ray_cast(Vector(p),Vector(q),200)[0] is None:weg[(tuple(np.round(p,1).tolist()),tuple((np.round(q*2)/2).tolist()))]+=1
        frei,boden,x,y,m=begehbar(J);erg=[]
        for p in L:
            e=[z for (i,z) in frei if abs(x[i//m]-p[0])<1.3 and abs(y[i%m]-p[1])<1.3 and 0<=p[2]-z<2.7 and z>.1];erg.append((tuple(np.round(p,1).tolist()),len(e)))
        print('PRUEFHAUS',n,'Strahlen',ges,'entkommen',sum(weg.values()),weg.most_common(5),'| Räume',len(erg),'erreicht',sum(c>8 for _,c in erg),'nicht:',[p for p,c in erg if c<=8],'höchster Boden',max(z for _,z in frei),flush=True)
