"""Prüfbilder eines Hauses. blender -b -P hausbild.py -- NAME außen|innen|fern [k]"""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from haeuser import *;from bild import *
a=sys.argv[sys.argv.index('--')+1:];n,wer=a[:2];k=int(a[2]) if len(a)>2 else 0
from spieler import KAM2
from dorf import KAM3
from stadt import KAMS
Q=float(os.environ.get('GUETE','1'));gr=lambda *g:tuple(int(v*(Q+1)/2) for v in g) # GUETE=.5: schnelle Probe
KAM={**KAM2,**KAM3,**KAMS, # Standort, Ziel, Brennweite
 'wohnhaus_gross':dict(a=[((-6.5,-13.5,1.75),(4.6,1.5,4.3),29),((17.5,-9,1.75),(6.5,2.5,3.9),29)],i=[((7.5,4.6,2.25),(1.4,2.4,1.5),18),((3.7,5.4,5.2),(1.4,.4,4.3),17)]),
 'scheune':dict(a=[((-4.5,-9.5,1.7),(3.6,1.5,2.9),29),((14.5,-7.5,1.7),(4,2.5,2.6),29)],i=[((3,.5,2.2),(3.2,5.8,2.0),17)]),
 'wohnhaus_klein':dict(a=[((-3.8,-8.6,1.7),(3.1,1,2.5),29),((11.5,-7,1.7),(3.3,1.2,2.4),29)],i=[((5.6,.45,2.3),(1.,2.6,1.3),17)]),
 'gasthaus':dict(a=[((-6.,-15.5,1.75),(7.6,1.5,4.2),27),((23,-13,1.75),(8.5,2,4.),27)],i=[((11.4,.5,2.3),(2.5,5.6,1.4),17),((2.4,.5,2.3),(9.,7.2,1.3),17)]),
 'schmiede':dict(a=[((-4.5,-11,1.7),(5.4,1.5,2.6),28),((16.5,-8.5,1.7),(6.6,2.5,2.4),28)],i=[((9.6,.4,2.2),(6.4,4.6,1.5),18),((5.6,1.6,2.2),(1.2,4.6,1.2),17)]),
 'lagerhaus':dict(a=[((-7.0,-15.5,1.75),(3.4,1,5.9),26),((16.5,-11,1.75),(3.,2.5,5.6),24)],i=[((3.,.6,2.2),(2.6,7.5,1.5),17),((.6,1.,5.2),(4.,7,4.3),17)])}[n]
bpy.ops.wm.read_factory_settings(use_empty=True);d=np.load(f'{ARBEIT}/ganz-{n}.npz');q=2 if wer=='fern' else 0;N=Netz(*(d[f'{f}{q}'] for f in('co','tri','no','uv','fa','mat')));N=Netz(*(np.load(f'{ARBEIT}/fern-{n}.npz')[f] for f in('co','tri','no','uv','fa','mat'))) if wer=='fern' and os.path.exists(f'{ARBEIT}/fern-{n}.npz') else N;objekt(N,n);J=json.load(open(f'{ARBEIT}/haus-{n}.json'));lo,hi=N.co.min(0),N.co.max(0)
szene(lambda x,y:lo[0]+.3<x<hi[0]-.3 and lo[1]+1.2<y<hi[1]-.3 or lo[0]<x<hi[0] and lo[1]-1.5<y<0,grasn=7000 if wer!='innen' else 0,z0=0.,sonne=(-38,10) if wer!='innen' else (24,34));zi=f'{ARBEIT}/{n}-{wer}{k}.jpg'
if wer=='innen':bpy.data.worlds['H'].node_tree.nodes['Background'].inputs[1].default_value=.55;bpy.data.lights['Sonne'].energy=7;bpy.data.lights['Sonne'].color=(1,.86,.68)
for l in J['licht']:
    x,z,y=l['ort'];s=l['staerke']
    if wer=='innen' or s<.5:lampe((x,y,z),(10 if wer=='innen' else 26)*s,(1,.56,.24),.06)
if wer=='innen':v,t,b=KAM['i'][k];bild(zi,v,t,b,gr(1000,640),max(16,int(40*Q)),hell=float(os.environ.get('HELL','2.6')))
else:v,t,b=KAM['a'][k];bild(zi,v,t,b,gr(1100,720),max(14,int(28*Q)))
