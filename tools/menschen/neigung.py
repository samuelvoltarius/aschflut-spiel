"""neigung.py ORDNER [ORDNER…]   Wie weit beugt sich der Rumpf vor (Becken bis Hals gegen die Senkrechte), im Stand und im Lauf? Weg und Tempo aus spur.csv."""
import numpy as np,sys,csv
from lesen import kopf
for o in sys.argv[1:]:
    G,T,takt,nb=kopf(o);b=np.fromfile(o+'/bilder.bin','u1').reshape(nb,-1);J=b[:,8:8+len(G)*48].copy().view('<f4').reshape(nb,-1,3,4)
    d=J[:,G.index('neck_01'),:,3]-J[:,G.index('pelvis'),:,3];q=J[:,G.index('thigh_r'),:,3]-J[:,G.index('thigh_l'),:,3];q[:,1]=0;q/=np.linalg.norm(q,axis=1)[:,None];w=np.degrees(np.arctan2((d*np.cross(q,[0,1,0])).sum(1),d[:,1])) # nur nach vorn, Seitneigung zählt nicht
    s=list(csv.DictReader(open(o+'/spur.csv',encoding='utf-8-sig'),delimiter=';'));v=np.array([float(r['tempo']) for r in s]);x,z=float(s[-1]['x']),float(s[-1]['z'])
    m=lambda k:'%.0f max %.0f (%d Bilder)'%(w[k].mean(),w[k].max(),k.sum()) if k.any() else '-'
    print(o.split('/')[-1],'| Stand',m(v<.1),'| Gang',m((v>=.1)&(v<2)),'| Lauf',m(v>=2),'| Ende %.2f / %.2f'%(x,z))
