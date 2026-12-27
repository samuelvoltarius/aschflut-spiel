"""umordnen.py NEU BESTAND ZIEL   Schreibt nur bilder.bin einer neuen Ausfuhr in Gelenk- und Teilfolge eines Bestandsordners (die Folge wechselt von Lauf zu Lauf).
Bricht ab, sobald Gelenke, Teile, Netzpunkte, Dreiecke, Bindung oder Formen nicht gleich sind. Netze, Karten und mensch.txt des Bestands bleiben damit gültig."""
import numpy as np,sys,os,shutil
from collections import defaultdict
from lesen import netz,kopf
N,B,Z=sys.argv[1:4];g,t,tk,nb=kopf(N);G,T,TK,NB=kopf(B);assert nb==NB and abs(tk-TK)<1e-6 and len(g)==len(G) and len(t)==len(T)
def marken(l):
    z=defaultdict(int);o=[]
    for x in l:o.append((x,z[x]));z[x]+=1
    return o
gm={x:i for i,x in enumerate(marken(g))};ziel=marken(G);assert set(gm)==set(ziel),set(gm)^set(ziel);gn=[gm[x] for x in ziel]
doppelt=[x for x in set(G) if G.count(x)>1]
schl=lambda l:marken([(x['name'],x['netz'],x['punkte'],x['folge'],x['haut']) for x in l]);tm={x:i for i,x in enumerate(schl(t))};assert set(tm)==set(schl(T)),set(tm)^set(schl(T))
b=np.memmap(N+'/bilder.bin','u1','r').reshape(nb,-1);pos=8+len(g)*48;ab=[];an=[]
for i,x in enumerate(t):
    d=netz(N+'/netz-%02d.bin'%i);l=1+4*len(d['form'])+(24+6*x['punkte'] if x['folge'] else 0);ab.append((pos,l));pos+=l;an.append(d)
assert pos==b.shape[1],(pos,b.shape)
# Mehrfach vergebene Gelenknamen ordnen die Teile zu, die daran hängen.
for j,(x,s) in enumerate(zip(T,schl(T))):
    for k,m in zip(x['kn'],t[tm[s]]['kn']):
        if k>=0 and gn[k]!=m:q=gn.index(m);gn[k],gn[q]=gn[q],gn[k]
cols=[np.arange(8)]+[8+48*k+np.arange(48) for k in gn];weit=0
for j,(x,s) in enumerate(zip(T,schl(T))):
    i=tm[s];D=netz(B+'/netz-%02d.bin'%j);d=an[i];assert list(D['form'])==list(d['form']),x['name']
    if not x['folge']:
        m=np.abs(D['p']-d['p']).max();weit=max(weit,m);assert m<1e-3,(x['name'],m)
    assert all(np.array_equal(p,q) for p,q in zip(D['tri'],d['tri'])),x['name']
    assert G==[g[k] for k in gn] and [gn[k] if k>=0 else -1 for k in x['kn']]==list(t[i]['kn']),x['name']
    if 'bind' in D:assert np.abs(D['bind']-d['bind']).max()<1e-3,x['name']
    cols.append(ab[i][0]+np.arange(ab[i][1]))
c=np.concatenate(cols);assert len(c)==b.shape[1];os.makedirs(Z,exist_ok=True)
with open(Z+'/bilder.bin','wb') as f:
    for k in range(nb):f.write(b[k][c].tobytes())
for n in('spur.csv','muskeln.csv'):
    if os.path.exists(N+'/'+n):shutil.copy(N+'/'+n,Z)
print(N.split('/')[-1],'geordnet |',len(T),'Teile | größte Netzabweichung %.6f m'%weit,'| gleiche Größe',os.path.getsize(Z+'/bilder.bin')==os.path.getsize(B+'/bilder.bin'),'| doppelte Gelenknamen',doppelt)
