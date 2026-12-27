"""An original scenery compiler for the Aschflut renderer. All local vectors are east, south, up."""
from gebiet import *
from math import sin,cos,pi,sqrt,hypot,atan2
from scipy.spatial.transform import Rotation
from functools import lru_cache
import random as R
from collections import defaultdict
R.seed(20571)
rng=np.random.default_rng(128)
v3=lambda x,y,h:np.array((x,y,h),dtype=float)
H=np.load(Q/'Grund.npz')
X,Z,HGT,CLEAR,DIRT,PATH,TINT=[H[k] for k in ('x','z','h','clear','dirt','path','tint')]
def sample(image,x,z):
 x=(x-XS)*N;z=(z-ZS)*N
 ix=max(0,min(int(x),image.shape[1]-2));iz=max(0,min(int(z),image.shape[0]-2))
 x-=ix;z-=iz
 a=image[iz,ix];b=image[iz,ix+1];c=image[iz+1,ix];d=image[iz+1,ix+1]
 if x+z<=1:return float(a*(1-x-z)+b*x+c*z)
 return float(d*(x+z-1)+c*(1-x)+b*(1-z))
def h(x,z):return sample(HGT,x,z)
def floor(x,z,up=0):return v3(x,z,h(x,z)+up)
def unit(v):
 return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),.0000001)
def transform(v):return v[..., [0,2,1]]*[1,1,-1]
def mat(name,pigment=(1.,1.,1.),tex=None,size=1,r=.81,metal=0,e=(0.,0.,0.),tag=1,ns=.7):
 f=lambda what:(tex+'_'+what+'_'+str(size)+'k.jpg') if tex else ''
 surf[name]=dict(name=name,map=f('diff'),normal=f('nor_gl'),mask=f('arm'),tag=tag,c=pigment,e=e,rough=r,metal=metal,opacity=1,ns=ns,tiling=[1,1,0,0],flip=False)
surf={}
mat("Talgrund",(1.,1.,1.),"grass_path_2",2,1,tag=4,ns=.83)
mat("Klippe",(.69,.75,.93),"rock_face_03",2,1.08,ns=1.)
mat("Quader",(.83,.78,.76),"mossy_stone_wall",1,1.1,ns=.91)
mat("Schiefer",(.7,.74,.87),"slate_floor_04")
mat("Pflaster",(.8,.74,.63),"cobblestone_floor_001",2,1.05,ns=.96)
mat("Steg",(.9,.74,.56),"wood_planks",1,.94)
mat("Balken",(.62,.54,.51),"wood_planks",1,1.3,ns=1.2)
mat("Rinde",(.86,.95,1.),"bark_brown_02",2,1.04,ns=1.1)
mat("Dach",(.91,.72,.68),"roof_09",1,1.18)
mat("Kalk",(.92,.86,.74),"rough_plaster_03")
mat("Kupfer",(.66,.32,.115),r=.37,metal=.79)
mat("Eisen",(.135,.15,.167),r=.53,metal=.72)
mat("Messing",(.98,.65,.25),r=.32,metal=.81)
mat("Rost",(.487,.182,.056),r=.65,metal=.54)
mat("Leder",(.205,.083,.045),r=.79)
mat("Blau",(.025,.092,.13),r=.52)
mat("Karmin",(.255,.035,.01),r=.6)
mat("Getreide",(.62,.445,.195),r=.93,tag=8)
mat("Licht",(.97,.64,.27),r=.51,e=(3.8,1.21,.23),tag=3)
mat("Glut",(.93,.19,.026),r=.59,e=(2.91,.37,.025),tag=3)
mat("Gischt",(.157,.68,.67),r=.37,e=(.063,1.56,1.96),tag=3)
mat("Spur",(.93,.70,.38),r=.38,e=(2.81,1.96,.79),tag=3)
mat("Lache",(.043,.165,.191),r=.19,tag=7)
mat("Gipfel",(.86,.8,.93),"rock_face_03",2,1.,tag=8,ns=.9)
mat("Nadeln",(1,1,1),r=.9,tag=8)
mat("Farn",(1,1,1),r=.87,tag=8)
mat("Zweig",(.46,.29,.26),r=.86,tag=8)
mat("Saum",(1,1,1),r=.94,tag=8)
mat("Kies",(1.,1.,1.),"rocky_terrain",1,1.,tag=8)
mats={q:i for i,q in enumerate(surf)}
geos=[];objs=[];lights=[];fires=[]
blob=bytearray();hits=bytearray()
vertex=np.dtype([('pos','<3f4'),('n','<3f4'),('c','4u1'),('uv','<2f4')])
def pack(v):
 v=np.clip(np.round(v*255),0,255).astype('<u4')
 return v[:,0]+(v[:,1]<<8)+(v[:,2]<<16)
def mesh(mat,p,t,n,c,uv):
 p=np.asarray(p,dtype=np.float32).reshape(-1,3)
 t=np.asarray(t,dtype='<u4').reshape(-1,3)
 n=np.asarray(n,dtype=np.float32).reshape(-1,3)
 c=np.asarray(c,dtype=np.float32)
 if len(c.shape)==1:c=np.broadcast_to(c,(len(p),len(c)))
 assert len(t)>0 and t.max()<len(p) and len(n)==len(p) and np.isfinite(p).all()
 geo=dict(count=len(p),indices=t.size,offset=len(blob),alloy=False)
 a=np.empty(len(p),dtype=vertex);a['pos']=transform(p);a['n']=transform(n)
 a['c'][:,:3]=np.clip(np.sqrt(np.clip(c[:,:3],0,1))*255,0,255)
 a['c'][:,3]=np.clip(c[:,3]*255,0,255) if c.shape[1]>3 else 255
 a['uv']=np.asarray(uv).reshape(-1,2)
 blob.extend(a.tobytes());blob.extend(t.tobytes())
 m=surf[mat]
 hit=np.zeros((len(t),2),dtype='<u4')
 co=c[t,:3].mean(axis=1)*m['c']
 if m['map']:co*=.34
 hit[:,0]=pack(np.sqrt(np.maximum(co,0)))+(int(max(m['e'])>0)<<24)+(m['tag']<<25)
 hit[:,1]=pack(unit(a['n'][t].sum(axis=1))*.5+.5)
 hits.extend(hit.tobytes())
 geos.append(geo)
 if mat not in mats:mats[mat]=list(surf).index(mat)
 return (len(geos)-1,mats[mat])
def node(label='',ref=None,par=0,kind=0,key=0,p=(0,0,0),yaw=0,scale=1,cut=None,shadow=True,q=None):
 if q is None:q=[0,sin(yaw/2),0,cos(yaw/2)]
 if np.isscalar(scale):scale=(scale,scale,scale)
 val=[float(e) for e in [p[0],p[2],-p[1],*q,scale[0],scale[2],scale[1]]]
 i,j=ref or (-1,-1)
 item=dict(label=label,parent=par,mesh=i,mat=j,kind=kind,key=key,v=val,casts=shadow)
 if cut is not None:item['cut']=[float(u) for u in cut]
 objs.append(item);return len(objs)-1
node("Glockenbruch",par=-1)
def lamp(p,farbe=(1,.412,.12),power=3.37,r=5,f=0,parent=0,wave=.075):
 info=dict(halter=parent,x=float(p[0]),y=float(p[2]),z=float(p[1]),radius=r,power=power,wave=wave,size=f,c=farbe)
 lights.append(info)
 if f:fires.append(info)
def triang(m,n,flip=False):
 a=np.arange((m-1)*n).reshape(-1,n)[:,:-1].ravel()
 t=np.stack([a,a+1,a+n,a+1,a+n+1,a+n],1).reshape(-1,3)
 return t[:,::-1] if flip else t
@lru_cache(maxsize=60)
def ring(n):
 a=np.linspace(0,2*pi,n+1)
 return np.cos(a),np.sin(a)
def rotate(yaw):
 c,s=cos(yaw),sin(yaw)
 return np.array([[c,-s,0],[s,c,0],[0,0,1.]])
def frame(t):
 v=unit(np.array(t,dtype=float))
 a=unit(np.cross([0,0,1] if abs(v[2])<.9 else [0,1,0],v))
 return np.stack((a,np.cross(v,a),v),1)
eye=np.eye(3)
def vec(p):
 if np.isscalar(p):return np.array([p,p,p])
 return np.asarray(p)
class Batch:
 def __init__(self):self.part={}
 def add(self,m,p,t,n,c=1,uv=None):
  p=np.asarray(p,dtype='f').reshape(-1,3);n=np.broadcast_to(np.asarray(n).reshape(-1,3),p.shape)
  c=vec(c)
  if c.ndim==1:c=np.broadcast_to(c,(len(p),len(c)))
  elif c.ndim==2 and c.shape[1]==1:c=np.broadcast_to(c,p.shape)
  if c.shape[1]==3:c=np.column_stack((c,np.ones(len(p))))
  if uv is None:uv=np.zeros((len(p),2))
  if m not in self.part:self.part[m]=[[],[],[],[],0,[]]
  u,v,w,b,i,r=self.part[m]
  u.append(p);v.append(np.asarray(t).reshape(-1,3)+i);w.append(n);b.append(c);r.append(np.asarray(uv).reshape(-1,2))
  self.part[m][4]+=len(p)
 def quad(self,m,a,b,c,d,shade=1,sz=1,uv=None):
  p=np.array((a,b,c,d))
  if uv is None:
   sx=np.linalg.norm(p[1]-a)/sz;sy=np.linalg.norm(p[3]-a)/sz
   uv=[[0,0],[sx,0],[sx,sy],[0,sy]]
  self.add(m,p,[0,1,2,0,2,3],unit(np.cross(p[1]-a,p[3]-a)),shade,uv)
 def box(self,m,c,sz,a=0,col=1,scale=2.,rot=None):
  # Each face has an unshared edge, allowing independent metre-based texture coordinates.
  if rot is None:rot=rotate(a) if a else eye
  p=bcube*sz
  self.add(m,p@rot.T+c,icube,ncube@rot.T,col,(p*ucube).sum(1).reshape(-1,1)*np.array([1.,0.])/scale+(p*vcube).sum(1).reshape(-1,1)*np.array([0.,1.])/scale)
 def beam(self,m,a,b,w,d=None,col=1,scale=1.7):
  b=np.asarray(b);a=np.asarray(a)
  self.box(m,(a+b)*.5,(w,d or w,np.linalg.norm(b-a)),rot=frame(b-a),col=col,scale=scale)
 def lathe(self,m,c,levels,n=16,col=1,sz=2.,rot=eye,sx=1.,sy=1.):
  # Radius and height profile. A negative step at the lip produces the inside of a bell.
  X,Y=ring(n);L=np.array(levels)
  d=np.gradient(L,axis=0)
  t=triang(len(L),n+1)
  p=np.stack((L[:,0:1]*X*sx,L[:,0:1]*Y*sy,L[:,1:2]+0*X),2).reshape(-1,3)
  normal=unit(np.stack((d[:,1:2]*X/sx,d[:,1:2]*Y/sy,-d[:,0:1]+0*X),2).reshape(-1,3))
  u=np.linspace(0,2*pi*L[:,0].max()/sz,n+1)
  uv=np.stack([u+0*L[:,0:1],L[:,1:2]/sz+0*u],2).reshape(-1,2)
  self.add(m,p@rot.T+c,t,normal@rot.T,col,uv)
 def pole(self,m,a,b,r1,r2=None,n=9,col=1,cap=True):
  d=np.asarray(b)-a;length=np.linalg.norm(d)
  if length<.00001:return
  r2=r1 if r2 is None else r2
  rows=[(r1,0),(r2,length)]
  if cap:rows=[(.0001,0),(r1,0),(r1,.0004),(r2,length-.0004),(r2,length),(.0001,length)]
  self.lathe(m,a,rows,n,col,rot=frame(d))
 def ring(self,m,c,r,w,n=24,col=1,axis=eye):
  self.lathe(m,c,[(r+w*cos(a),w*sin(a))for a in np.linspace(0,2*pi,7)],n,col,rot=axis)
 def gem(self,m,c,rz,rr,n=6,col=1,rot=eye):
  self.lathe(m,c,[(.001,-rz),(.99*rr,-.03*rz),(rr,.11*rz),(.002,rz)],n,col,rot=rot)
 def emit(self):
  return [mesh(m,np.concatenate(p),np.concatenate(ix),np.concatenate(n),np.concatenate(c),np.concatenate(uv))for m,(p,ix,n,c,k,uv) in self.part.items() if k>0]
 def finish(self,par=0,shadow=True):
  for ref in self.emit():node(ref=ref,par=par,shadow=shadow)
bcube=[];ncube=[];icube=[];ucube=[];vcube=[]
for i in range(3):
 for sg in (-1,1):
  a,b,norm=eye[(i+1)%3]*sg,eye[(i+2)%3],eye[i]*sg
  k=len(bcube);icube+=[k,k+1,k+2,k,k+2,k+3]
  for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]:
   bcube.append((norm+x*a+y*b)*.5)
   ncube.append(norm);ucube.append(a);vcube.append(b)
bcube,ncube,ucube,vcube=map(np.asarray,(bcube,ncube,ucube,vcube))
def prefab(refs,p,yaw=0,scale=1,label='',par=0,kind=0,key=0,shadow=True):
 index=node(label,par=par,kind=kind,key=key,p=p,yaw=yaw,scale=scale)
 for ref in refs:node(ref=ref,par=index,shadow=shadow)
 return index
def export():
 assert len(hits)==sum(v['indices']//3 for v in geos)*8
 for t in ('.bin','.hit','.json'):
  path=D/('Welt2'+t);tmp=path.with_name(path.name+'.tmp')  # Atomarer Austausch bleibt auf dem Unity-Laufwerk.
  if t=='.json':
   tmp.write_text(json.dumps(dict(objects=objs,geos=geos,materials=list(surf.values()),lights=lights,fires=fires,clips=[]),separators=(',',':'),ensure_ascii=False,allow_nan=False),encoding='utf-8')
  else:tmp.write_bytes(blob if t=='.bin' else hits)
  tmp.replace(path)
 print(len(geos),'meshes',len(objs),'nodes',len(hits)//8,'tris',len(blob)//1024,'kB',len(lights),'lamps',len(fires),'fires',flush=True)
