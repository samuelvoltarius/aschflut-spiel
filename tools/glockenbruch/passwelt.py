"""Heightfield, real routes, eroded rock and far ridges."""
import sys
from pathlib import Path
# ROOT is only defined by gebiet (star-imported below), so the search paths are derived from this file first.
HIER=Path(__file__).resolve().parent
for pfad in (HIER,HIER.parent/'kaskade'):
 if str(pfad) not in sys.path:sys.path.insert(0,str(pfad))
from stein import *
def valley():
 # The path, cliff and leaf litter layers meet in a shader according to slope and a painted edge.
 dy,dx=np.gradient(HGT,1/N)
 normals=unit(np.stack([-dx,-dy,np.ones_like(HGT)],-1))
 upland=smooth(7,15,HGT)
 mix=smooth(-15,38,X)*(.91-.21*upland)
 col=np.stack([TINT*(.63+.14*upland-.28*mix),TINT*(.54+.03*mix+.13*upland),TINT*(.53+.12*mix+.19*upland),DIRT],-1)
 step=104
 grid=np.stack((X,Z,HGT),2)
 uv=np.stack([X*.337,-Z*.337],2)
 idx=triang(step+1,step+1)
 for z in range(0,len(X)-1,step):
  for x in range(0,len(X)-1,step):
   sl=np.s_[z:z+step+1,x:x+step+1]
   ref=mesh("Talgrund",grid[sl],idx,normals[sl],col[sl].reshape(-1,4),uv[sl])
   node('Bergpfad',ref)
 w=Batch()
 w.quad("Lache",(-204,-239,.21), (207,-239,.21), (207,175,.21),(-204,175,.21))
 w.finish(shadow=False)
def ranges():
 # Multi-scale ridges leave a narrow slit of bright sky behind the bell.
 # The rings follow the square world (centre (0,-32), half width 208) so the corners and rim are covered; few low harmonics give sparse, far peaks.
 cz=(ZS+ZE)/2
 for j in range(3):
  n=512;rows=24
  a=np.linspace(0,2*pi,n+1)
  def fract(seed):
   f=np.zeros_like(a);r=np.random.default_rng(seed)
   for k in (2,3,5,8,13,24,49,71,120):
    f+=np.sin(a*k+2*pi*r.random())*(3/k)**.75
   return f
  box=(np.abs(np.cos(a)/(XE-XS)*2)**6+np.abs(np.sin(a)/(ZE-ZS)*2)**6)**(-1/6)
  radius=box*(1.04+.2*j)+28
  elev=(24+16*j)*(.5+smooth(-.4,1.1,fract(302+j)))+.08*radius
  elev*=1-.49*np.exp(-((np.cos(a)+.045)/.32)**2)*smooth(.21,-.65,np.sin(a))
  phase=np.linspace(0,1.08,rows)[:,None]
  r=radius-49+phase*62+10.*fract(70+j)+fract(290+j)*np.cos(phase*6.)*5.6+np.sin(phase*9.3+a*26.6)*.58
  h=-9+np.minimum(phase,1)**1.37*elev+9.3*phase-80*np.maximum(0,phase-1)
  h+=np.cos(a*126+phase*13)*.27+np.sin(a*101+phase*4)*.83
  p=np.stack([np.cos(a)*r,np.sin(a)*r+cz,h],2)
  nrm=unit(np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0)))
  snow=smooth(31,51,h+np.cos(phase*65)*1.3+2.7*fract(59+j))*(.4+.6*smooth(-.52,-.96,nrm[...,2]))
  col=np.stack([.237+.76*snow,.268+.75*snow,.36+.64*snow],2)
  uv=np.stack([a*radius/9+phase*.31,h/10],2)
  for ii in range(4):
   sl=np.s_[:,n*ii//4:n*(ii+1)//4+1]
   ref=mesh("Gipfel",p[sl],triang(rows,n//4+1),nrm[sl],col[sl].reshape(-1,3),uv[sl])
   node("Fernkamm",ref,shadow=False)
def shard(m='Klippe',n=12,fac=.15):
 # Split granite. Sweep angular outlines through a stack of ledges.
 b=Batch()
 u=R.uniform
 angles=np.linspace(0,2*pi,n+1)
 angles[1:-1]+=rng.uniform(-1.5,1.5,n-1)/n
 major=rng.uniform(.78,1.22,n)
 major=np.r_[major,major[0]]
 rings=[];tint=[];ax=u(-.31,.27);az=u(-.16,.19);top=u(-.23,.24)
 for y,thick,c in [(-.37,.94,.33),(.04,1.,.51),(.35,.91,.69),(.54,.844,.76),(.75,.77,.81),(.86,.61,.94),(.927,.44,.865),(.983,.27,.87),(1.,.003,.94)]:
  erode=major*(1+rng.uniform(-fac,fac,n+1))
  erode[-1]=erode[0]
  r=thick*erode;xx=r*(np.cos(angles)+.09*np.cos(angles*3.))
  zz=r*(np.sin(angles)-.18*np.sin(angles*3.))
  high=y+thick*rng.uniform(-.081,.081,n+1)+xx*top*max(0,y)
  high[-1]=high[0]
  rings.append(np.stack([xx+ax*y,zz+az*y,high],1));tint.append(c)
 p=np.stack(rings)
 norm=unit(np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0)))
 norm[:,0]=norm[:,-1]=unit(norm[:,0]+norm[:,-1])
 ts=triang(len(rings),n+1)
 tri=p.reshape(-1,3)[ts]
 nrm=unit(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]))
 nf=unit(norm.reshape(-1,3)[ts]*.44+.56*nrm[:,None,:])
 co=np.repeat(np.asarray(tint),n+1)[ts].reshape(-1,1)*np.array([.78,.845,.96])
 ax=np.argmax(np.abs(nrm),axis=1)
 uv=np.stack((np.where(ax[:,None]==0,tri[:,:,1],tri[:,:,0]),np.where(ax[:,None]==2,tri[:,:,1],tri[:,:,2])),2)
 b.add(m,tri.reshape(-1,3),np.arange(ts.size),nf.reshape(-1,3),co,uv.reshape(-1,2))
 return b.emit()[0]
def cliffs():
 sp=[shard(n=R.randint(9,14))for _ in range(15)]
 placed=[]
 valid=(CLEAR<-.32)&(CLEAR>-9.)&(X<XE-12)&(X>XS+12)&(Z>ZS+12)&(Z<ZE-12)
 idx=rng.permutation(np.flatnonzero(valid))
 u=R.uniform
 # The world is four times larger with half the sampling density: a coarse hash keeps the overlap test cheap.
 cells=defaultdict(list)
 for v in idx[::4]:
  x,z=float(X.flat[v]),float(Z.flat[v]);d=-CLEAR.flat[v]
  if x>17 and z> -22 and z<54 and d>2.8 and R.random()>.15:continue
  if z>10 and abs(x)<7 and z<66:continue
  if imfall(x,z,3):continue
  size=min(u(.92,5.21),max(.49,d+.36))
  cx,cz=int(x//12),int(z//12)
  if any((x-a)**2+(z-b)**2<(rr+size)**2*.81 for i in (cx-1,cx,cx+1) for j in (cz-1,cz,cz+1) for a,b,rr in cells[i,j]):continue
  alt=(.84+smooth(0,8,d)*1.13)*(.69+.31*abs(sin(x*.211+z*.18)))
  if x>14 and z>-23:alt*=.52
  if abs(x)<16 and z>-17:alt*=.61
  low=h(x,z)-size*.39
  tall=u(.66,1.25)*size*alt
  if abs(z+23.5)<3.05 and abs(x)<13.7:continue
  if abs(z-23)<3.6 and abs(x)<40:continue
  if abs(x-3)<16 and z< -190:continue
  if x>22 and z>-19 and z<49 and R.random()>.43:continue
  node('Granit',R.choice(sp),p=(x,z,low),scale=(size,size*u(.68,1.04),tall),yaw=u(0,pi*2))
  placed.append((x,z,size));cells[cx,cz].append((x,z,size))
  if len(placed)>2600:break
 print("granite",len(placed),flush=True)
 for x,z,r in placed[::2]:
  aa=u(0,2*pi)
  x+=cos(aa)*r;z+=sin(aa)*r
  if sample(CLEAR,x,z)>-.19:continue
  s=r*u(.29,.64)
  node('Absatz',R.choice(sp),p=floor(x,z,-s*.2),scale=(s,s*.81,s*u(.54,1.55)),yaw=aa)
 # A hard edge around the path, with the collision hull taken directly from these formations.
 for x,z in [(-7,-23.4),(7,-23.4),(-11,41.8),(11,41.8),(-25,58),(29,56),(-13,6.6),(14,7.3)]:
  node('Hangkante',R.choice(sp),p=floor(x,z,-.75),scale=(2.51,2.4,4.52),yaw=u(0,2*pi))
def main():
 import sys
 valley();ranges()
 print("terrain",len(blob),flush=True)
 if '--block' not in sys.argv:cliffs()
 if '--ort' in sys.argv:
  import bau
  bau.errichten()
 # Two solid rock formations carry the waterfalls; they must exist before the forest is planted.
 import fall
 fall.bauen()
 if '--wald' in sys.argv:
  import wald
  from wiese import wiese
  wiese(wald.pflanzen())
 export()
if __name__=='__main__':main()
