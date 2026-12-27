"""bewegung.py VORLAGE FIGUR ZIEL   Neues bilder.bin für die vier Stufen einer Figur von figurenbau aus einer Menschenausfuhr mit denselben Gelenken (menschen).
Gelenke 1:1, Mimik nach Formnamen, Wanderstab nach Sichtbarkeit. Reihenfolge wie im Schreibteil von Figurenbau/binden.py. Netze und Karten werden nicht angefasst."""
import numpy as np,sys,os
from lesen import netz,kopf
ALT,FI,ZI=sys.argv[1:4];GL,TE,TAKT,NB=kopf(ALT);b=np.fromfile(ALT+'/bilder.bin','u1').reshape(NB,-1);kl=8+len(GL)*48;pos=kl;GW={};SI={}
for k,x in enumerate(TE):
    fn=list(netz(ALT+'/netz-%02d.bin'%k)['form']);SI[x['name']]=b[:,pos:pos+1];v=b[:,pos+1:pos+1+4*len(fn)];pos+=1+4*len(fn);assert not x['folge']
    for j,nm in enumerate(fn):GW.setdefault(nm,v[:,4*j:4*j+4])
assert pos==b.shape[1]
for s in range(4):
    g,t,takt,nb=kopf(FI+'/stufe%d'%s);assert g==GL and nb==NB and abs(takt-TAKT)<1e-6
    roh=[b[:,:kl]]
    for k,x in enumerate(t):
        roh.append(SI['Nachbar · Wanderstab'] if x['name']=='stab' else np.ones((NB,1),'u1'))
        for nm in netz(FI+'/stufe%d/netz-%02d.bin'%(s,k))['form']:roh.append(GW[nm])
    o=np.concatenate(roh,1).copy();os.makedirs(ZI+'/stufe%d'%s,exist_ok=True);o.tofile(ZI+'/stufe%d/bilder.bin'%s)
    alt=np.fromfile(FI+'/stufe%d/bilder.bin'%s,'u1');print('stufe',s,o.shape,'gleich groß',alt.size==o.size,'Unterschiede zum Bestand ab Mimik',int((alt.reshape(NB,-1)[:,kl:]!=o[:,kl:]).sum()),'Gelenke',int((alt.reshape(NB,-1)[:,:kl]!=o[:,:kl]).any(1).sum()),'Bilder')
