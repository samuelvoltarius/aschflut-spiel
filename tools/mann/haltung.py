# Misst die Haltung einer Ausfuhr: python haltung.py ORDNER t1,t2,...
import sys,numpy as np,os
sys.path.insert(0,os.path.dirname(__file__))
from lies import Mensch
m=Mensch(sys.argv[1]);I={n:i for i,n in enumerate(m.gelenk)}
w=lambda a,b:np.degrees(np.arccos(np.clip(a@b/np.linalg.norm(a)/np.linalg.norm(b),-1,1)))
print('  t   KnieL KnieR | HuefteL HuefteR | Rumpf vor | Becken vor Knoechel cm | Becken seitl. cm (+ = rechts) | Fussabstand quer/laengs cm')
for t in map(float,sys.argv[2].split(',')):
    G,_=m.bild(int(t*30));p=lambda n:G[I[n]][:3,3];q=p('thigh_r')-p('thigh_l');q[1]=0;q/=np.linalg.norm(q);v=np.cross(q,[0,1,0]);f=sum(p('ball_'+s)-p('foot_'+s) for s in'lr');v=-v if v@f<0 else v
    k=[180-w(p('thigh_'+s)-p('calf_'+s),p('foot_'+s)-p('calf_'+s)) for s in'lr'];r=p('neck_01')-(p('thigh_l')+p('thigh_r'))/2;h=[np.degrees(np.arctan2((p('calf_'+s)-p('thigh_'+s))@v,(p('thigh_'+s)-p('calf_'+s))[1])) for s in'lr']
    b=(p('thigh_l')+p('thigh_r'))/2-(p('foot_l')+p('foot_r'))/2;a=p('foot_r')-p('foot_l');print('%4.1f %6.1f %6.1f | %6.1f %6.1f | %6.1f | %6.1f | %6.1f | %5.1f %5.1f'%(t,*k,*h,np.degrees(np.arctan2(r@v,r[1])),100*b@v,100*b@q,100*a@q,100*a@v))
