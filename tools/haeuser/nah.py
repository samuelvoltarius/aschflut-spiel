"""Ein Teil nah: blender -b -P nah.py -- TEIL ZIEL.jpg vx,vy,vz zx,zy,zz brenn"""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *;from bild import *
a=sys.argv[sys.argv.index('--')+1:];bpy.ops.wm.read_factory_settings(use_empty=True)
if a[0].startswith('haus:'):d=np.load(f'{ARBEIT}/ganz-{a[0][5:]}.npz');N=Netz(*(d[f+'0'] for f in('co','tri','no','uv','fa','mat')))
else:N=hol_teil(a[0])[0][0]
objekt(N,'t');szene(grasn=0,z0=0 if a[0].startswith('haus:') else -1);v=lambda s:tuple(float(x) for x in s.split(','));bild(a[1],v(a[2]),v(a[3]),float(a[4]),(800,560),24,hell=float(a[5]) if len(a)>5 else .6)
