"""Zählt, wie oft neben oder hinter einem Bauplatz gegründeter Orte Platz für einen Anbau ist (40 zufällige Orte, echte Karte).
python -B -X utf8 platzprobe.py ORDNER, darin Server/ mit welt.zip daneben (Doku/Wo-ist-was/gemeinsame-welt.md)."""
import sys,math,random;sys.path.insert(0,sys.argv[1]+'/Server')
from karte import Land;import ortsregeln as R
from types import SimpleNamespace as S
from collections import Counter
L=Land();r=random.Random(5);C=Counter();orte=0;ab=[];T=0
# Tiefe des Anbaus je Seite; Streifen im Hausmaß: links/rechts/hinten
while orte<40 and T<6000:
    T+=1;x,z=round(r.uniform(-200,200),1),round(r.uniform(-230,170),1)
    try:P=L.bauplaetze(x,z)
    except Exception:continue
    if len(P)<8:continue
    orte+=1
    for i,p in enumerate(P):p['id']=i+1
    try:alle=P+R.umland(L,S(x=x,z=z,plaetze=P,bauten=[]),20,lambda a,b:False)
    except Exception as e:alle=P;C['umlandfehler '+type(e).__name__]+=1
    for i,p in enumerate(alle):
        art='kern' if i<len(P) else 'umland';C[art]+=1;w=p['winkel']//90
        ab.append((art,min(max(abs(p['x']-q['x']),abs(p['z']-q['z'])) for q in alle if q is not p)))
        for tief in(1.5,2.0,3.0,4.0):
            gut=[]
            for s,(m,n,hx,hz) in dict(links=(-2.1-tief/2,0,tief/2,2.2),rechts=(2.1+tief/2,0,tief/2,2.2),hinten=(0,2.2+tief/2,2.1,tief/2)).items():
                # örtlich: Tür bei -z; Welt: Türrichtung d, rechts daneben
                dx,dz=(p['tuer'][0]-p['x'])/2.88,(p['tuer'][1]-p['z'])/2.88;rx,rz=-dz,dx
                f=lambda a,b:(p['x']+rx*a-dx*b,p['z']+rz*a-dz*b)
                pk=[f(m+a*hx*k/4,n+b*hz*k/4) for a in(-1,1) for b in(-1,1) for k in range(5)]+[f(m+hx*a,n+hz*b) for a in(-1,-.5,0,.5,1) for b in(-1,-.5,0,.5,1)]
                if not all(L.bauland(*q) for q in pk):continue
                h=[L.grund(*q) for q in pk]
                if max(h)-min(h)>1. or max(h)>p['boden']+.3:continue
                rand=.8 # Gasse zum Nachbarhaus und zu allen Türwegen
                def in_(q,d):
                    ux,uz=q[0]-p['x'],q[1]-p['z'];a=ux*rx+uz*rz;b=-(ux*dx+uz*dz);return abs(a-m)<hx+d and abs(b-n)<hz+d
                if any(in_((q['x']+a,q['z']+b),rand) for q in alle if q is not p for a in(-2.2,-1.1,0,1.1,2.2) for b in(-2.2,-1.1,0,1.1,2.2)):continue
                if any(in_((x+(q['tuer'][0]-x)*k/60,z+(q['tuer'][1]-z)*k/60),.5) for q in P for k in range(61)):continue
                if any(in_(q['tuer'],.8) for q in alle):continue
                gut.append(s)
            for s in gut:C[art,tief,s]+=1
            if 'links' in gut or 'rechts' in gut:C[art,tief,'eine Seite']+=1
            if gut:C[art,tief,'irgendwo']+=1
            if i<len(P) and ('links' in gut or 'rechts' in gut):C.setdefault(('o',tief),set());C[('o',tief)].add(orte)
print('Orte',orte,'Versuche',T)
for k,v in C.items():
    if isinstance(v,set):print(k,'Orte mit mind. einem Kernplatz mit Seitenstreifen',len(v))
    elif isinstance(k,tuple):print(k,v,f'{100*v/C[k[0]]:.0f}%')
    else:print(k,v)
for a in('kern','umland'):
    q=sorted(d for t,d in ab if t==a)
    if q:print(a,'Abstand min',round(q[0],2),'Mitte',round(q[len(q)//2],2),'unter 5.9 m:',sum(d<5.9 for d in q))
