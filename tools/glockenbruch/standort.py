"""Standortgesteuerte Verteilung. Nimmt beim Weltbau die tatsächlich generierte
Kollisionsgeometrie vor dem ersten Baum, niemals den letzten Backstand. Die
Karte wird in Metern ausgewertet. Kleinere Eingriffe behalten ihre örtliche
Zufallsfolge. Pflanzenwuchs ist eine gestalterische Näherung.
"""
import sys
import hashlib
from stein import *
tau=2*pi
from scipy.ndimage import distance_transform_edt,maximum_filter
sys.path.insert(0,str(ROOT/'tools'))
import freiraum
import regendach

def rt(v):return np.clip(v,0.,1.)
def near(a):return distance_transform_edt(~a).astype('f')/N
def pathwear(trail,shoulder=.78):
 # 0 on the trodden corridor, soft fringe, 1 on undisturbed ground.
 return smooth(.03,shoulder,trail)
def pathshoulder(trail,shoulder=.78):
 # Narrow frayed band just beside the path: short, dry, trampled growth.
 t=np.maximum(trail,0.)
 return np.exp(-((t/(shoulder*.66))-.86)**2)*(trail>0.)
def raised(x,z,r):
 i=max(0,int((z-ZS-r)*N));j=min(len(Z),int((z-ZS+r)*N)+2)
 k=max(0,int((x-XS-r)*N));l=min(len(X[0]),int((x-XS+r)*N)+2)
 it=np.s_[i:j,k:l]
 return it,np.hypot(X[it]-x,Z[it]-z)
def obstacles():
 origin=np.array([XS,-ZE],dtype='d')
 ground=np.ascontiguousarray(HGT[::-1])
 cover=np.full_like(ground,-300.);mask=np.zeros_like(cover,np.uint8)
 mats0=[];materials=list(surf.values())
 for o in objs:
  v=np.asarray(o['v'])
  tr=np.eye(4);tr[:3,:3]=Rotation.from_quat(v[3:7]).as_matrix()*v[7:]
  tr[:3,3]=v[:3]
  if o['parent']>=0:tr=mats0[o['parent']]@tr
  mats0.append(tr)
  if o['mesh']<0 or materials[o['mat']]['tag'] in (3,4,7,8):continue
  geo=geos[o['mesh']]
  p=np.ndarray((geo['count'],3),'<f4',buffer=blob,offset=geo['offset'],strides=(36,4))
  ix=np.frombuffer(blob,'<u4',geo['indices'],geo['offset']+36*len(p))
  xyz=np.ascontiguousarray(p@tr[:3,:3].T+tr[:3,3])
  freiraum.inside(xyz,ix,N,origin,ground,mask)
  regendach.raster(xyz,ix,N,origin,cover,ground,False)
  del ix,xyz,p
 hit=mask[::-1].astype(bool)
 proj=cover[::-1]-HGT
 lock=hit|(proj>.028)
 roof=proj>1.246
 for l in fires:
  v=mats0[l['halter']]@np.array([l['x'],l['y'],-l['z'],1.])
  if v[1]-h(v[0],-v[2])>2.65:continue
  radius=.413+l['size']*1.16
  sl,d=raised(v[0],-v[2],radius);lock[sl]|=d<=radius
 return near(lock),near(roof)
def factor(s,attr,seed):
 # Jittered cell, unrelated to visitation order and neighbouring plants.
 with np.errstate(over='ignore'):
  a=np.asarray(s,dtype=np.uint32)*np.uint32(747796405)+np.uint32(seed%2**32)+np.uint32((attr*145367)%2**32)
  a=((a>>np.uint32(16))^a)*np.uint32(2246822519)
  a=((a>>np.uint32(13))^a)*np.uint32(3266489917)
  a=(a>>np.uint32(16))^a
 return a.astype(np.float64)/4294967296.
class Habitat:
 def __init__(self,key=17429,density=1.):
  self.key=key;self.density=density
  self.space,self.roof=obstacles()
  self.crown=np.zeros_like(X);self.root=np.full_like(X,19.)
  self.occupied=np.zeros_like(X)
  reserved=np.zeros_like(X,dtype=bool)
  for q in [*shrines,*spawn,g['altar']]:
   r=.782
   if 'k' in q:r=monsters[q['k']]['radius']+.813
   if q is g['altar']:r=2.013
   sl,d=raised(q['x'],q['z'],r);reserved[sl]|=d<=r
  self.access=near(reserved)
  def gradient(scale,j):
   n=round((XE-XS)/scale)
   a=np.random.default_rng((key+j)%2**32).normal(.5,.225,(n+3,n+3)).astype('f')
   return rt(map_coordinates(a,[1+(Z-ZS)/(ZE-ZS)*n,1+(X-XS)/(XE-XS)*n],order=3))
  place=gradient(7.5,13)
  small=gradient(1.71,17)
  self.cells=rt(.68*place+.32*small)
  base=gaussian_filter(HGT,N*.434)
  dz,dx=np.gradient(base,1/N)
  self.slope=np.hypot(dx,dz)
  self.shore=near(HGT<=.225)
  self.soil=rt(.12+.43*place+.37*small+.21*smooth(.87,.211,self.slope)-.38*smooth(11.,25.,HGT))
  self.moist=rt(.094+.36*gradient(12.1,19)+.47*smooth(18.,.65,self.shore)
     +.241*rt((gaussian_filter(HGT,N*2.382)-HGT)*.833)+.122*rt(1.-self.slope)
     -.17*rt(self.slope-.19)-.145*rt(HGT*.059))
  # Each region can mark a burnt habitat via activity, independent of coordinates.
  self.soot=np.zeros_like(X);self.court=np.zeros_like(X);self.arena=np.zeros_like(X)
  for p in zones:
   rad=p['r']
   dst=np.hypot(X-p['x'],Z-p['z'])/rad
   if p['detail'] in ('Westweg','Schmelzwerk','Erzpfad','Steinbruch'):
    self.soot=np.maximum(self.soot,smooth(1.89,.421,dst))
   if p['detail']=='Zuflucht':self.court=np.maximum(self.court,smooth(1.313,.79,dst))
   if p['id'] in [q['zone'] for q in bosses]:self.arena=np.maximum(self.arena,smooth(1.116,.733,dst))
  self.soot*=rt(.52+small)
  self.moist*=1.-.453*self.soot
  self.light=rt(.814+.109*dx-.128*dz-.221*rt(self.slope)-.461*smooth(4.05,0.,self.roof))
  self.trail=np.minimum(PATH,np.hypot(X-g['altar']['x'],Z-g['altar']['z'])-1.383)
  # A narrow direct approach between the firepit, vendor and camp exit.
  q=zones[0];a=g['altar']
  l=max(.01,hypot(q['x']-a['x'],q['z']-a['z']))
  t=rt(((X-a['x'])*(q['x']-a['x'])+(Z-a['z'])*(q['z']-a['z']))/(l*l))
  self.trail=np.minimum(self.trail,np.hypot(X-a['x']-t*(q['x']-a['x']),Z-a['z']-t*(q['z']-a['z']))-1.611)
  self.wear=pathwear(self.trail);self.shoulder=pathshoulder(self.trail)
  # Band at the foot of rock outcrops, outside their locked footprint.
  self.rim=smooth(2.7,.45,self.space)*smooth(.1,.5,self.space)
  # Ecology clusters: flowering patches and groves, independent of the base gradient.
  self.patch=rt(gradient(3.71,29)*1.42-.31)
  self.grove=rt(gradient(5.1,31)*1.31-.21)
  self.open=(self.space>.121)&(HGT>.272)&(self.access>.16)&(self.trail>-.025)
  self.bed=(CLEAR> -4.43)&self.open&(self.slope<.786)
  self.trunks=[];self.planted=[]
 def canopy(self,x,z,size,radius,width,k):
  sl,dst=raised(x,z,width*size+1.14)
  self.root[sl]=np.minimum(self.root[sl],dst-size*radius)
  self.crown[sl]=np.maximum(self.crown[sl],smooth(width*size+.23,radius*.32,dst)*(.818 if k!=6 else .14))
  self.trunks.append((x,z,k))
 def cellsFor(self,prob,attr,spacing):
  cy,cx=np.mgrid[0:int((ZE-ZS)/spacing),0:int((XE-XS)/spacing)]
  cid=cx+cy*np.int64(16384)
  u=lambda idx:factor(cid,attr+idx,self.key)
  x=XS+(cx+.07+.86*u(0))*spacing
  z=ZS+(cy+.07+.86*u(1))*spacing
  col=np.rint((x-XS)*N).astype(int);row=np.rint((z-ZS)*N).astype(int)
  idx=np.nonzero(u(2)<rt(prob[row,col]*self.density))
  yieldable=zip(x[idx],z[idx],row[idx],col[idx],cid[idx])
  return yieldable
 def forest(self,conif,autumn,dead):
  ok=(self.space>.969)&(self.roof>1.327)&(self.access>1.33)&(self.trail>1.892)&(HGT>.386)&(HGT<27.4)&(self.slope<1.27)
  # Keep a generous centre in each arena, varied forest edges and clearings.
  clear=smooth(5.29,.223,CLEAR)
  # On the enlarged map the old clearing fringe left outer slopes bare: groves
  # now follow gentle wild ground as well as the valley edge, in clusters.
  wild=smooth(-7.6,-1.,CLEAR)*smooth(.98,.38,self.slope)*smooth(26.,15.,HGT)*(.42+.58*self.grove)
  prob=rt((.168+self.cells*.864)*1.16)*np.maximum(clear,wild)*rt(.31+self.soil)*smooth(1.38,.29,self.slope)
  prob*=.88+.46*self.grove
  prob+=self.court*.323*(self.trail>2.98)*(CLEAR<5.29)
  prob*=ok*(1.-self.arena)*(.673+.492*self.light)
  for x,z,i,j,cid in self.cellsFor(prob,51,2.273):
   a=R.Random(int(cid)+self.key*3079)
   draw=a.random
   large=draw()
   m=self.moist[i,j];high=smooth(7,19,HGT[i,j]);burn=self.soot[i,j]
   if draw()<burn*.89:kind=a.choice(dead)
   elif draw()<max(.074,.676+.493*high-.786*m-.47*self.court[i,j]):kind=a.choice(conif)
   else:
    weights=[.19+.45*self.court[i,j],.391,.166+.462*burn+.213*self.court[i,j],max(.02,m*m-.053),max(.02,1.34*m-.55)]
    kind=a.choices(autumn,weights=weights,k=1)[0]
   size=float((.655+.367*large+.27*self.soil[i,j])*(1.-.279*high))
   distance=size*(1.269 if kind.kind==0 else 1.572)
   if self.occupied[i,j]>.04:continue
   if sample(self.space,x,z)<.957 or sample(self.trail,x,z)<1.852:continue
   r=max(2.8,distance*2.42)
   sl,dd=raised(x,z,r)
   self.occupied[sl]=np.maximum(self.occupied[sl],r-dd)
   kind.place(x,z,a.uniform(0,tau),size,-.084*size,CLEAR[i,j]>-1.1)
   self.canopy(x,z,size,kind.rr,2.63 if kind.kind==0 else 3.714,kind.kind)
  self.light=rt(self.light-.655*self.crown)
  self.moist=rt(self.moist+.173*self.crown)
 def undergrowth(self,brush,ferns,flowers,stones,boulders=(),debris=()):
  open=self.bed&(self.root>.24)&(self.space>.425)&(self.access>.303)&(self.trail>.427)
  self.shrub=np.zeros_like(X)
  # Seed plants around the crown margin and the foot of walls. Feather into patches.
  clear=smooth(6.76,.86,CLEAR-self.court*5.387)
  wild=smooth(-4.8,-.3,CLEAR)*smooth(.94,.36,self.slope)*(.25+.75*self.cells)
  prob=open*rt(.145+.56*self.cells**1.61+.3*self.crown+.24*self.court)*np.maximum(clear,wild)
  prob*=smooth(1.,.04,self.arena)*(1.-self.soot*.58)
  for x,z,i,j,cid in self.cellsFor(prob,77,1.419):
   a=R.Random(int(cid)+self.key*4447)
   m=self.moist[i,j];l=self.light[i,j];b=self.soot[i,j]
   k=a.choices(range(len(brush)),weights=[.34,.16+l*.33,.064+.53*b,.065+l*.134,.035+.65*m*m],k=1)[0]
   size=min(1.313,max(.421,a.uniform(.47,.95)+.339*self.soil[i,j]-.249*self.court[i,j]),self.space[i,j]+.23,self.trail[i,j]+.23)
   if sample(self.space,x,z)<.347 or sample(self.trail,x,z)<.298:continue
   brush[k].place(x,z,a.uniform(0,tau),size,-.029)
   sl,d=raised(x,z,1.431);self.shrub[sl]=np.maximum(self.shrub[sl],smooth(size*1.09,.032,d))
  ok=self.bed&(self.space>.239)&(self.trail>.131)&(self.root>.04)&(self.shrub<.62)&(self.arena<.753)
  shade=(1.-self.light)
  zone=np.maximum(smooth(7.818,1.451,CLEAR-2.94*self.court),smooth(-5.6,-.6,CLEAR)*smooth(.92,.4,self.slope)*.85)
  prob=ok*(.046+.86*self.moist*shade+.127*self.shrub)*(.34+self.cells*1.18)*zone
  prob*=.82+.5*self.grove+.95*self.rim
  for x,z,i,j,cid in self.cellsFor(prob,92,1.091):
   a=R.Random(int(cid)+self.key*3903)
   a.choice(ferns).place(x,z,a.uniform(0,tau),a.uniform(.447,1.01)+.572*self.moist[i,j],-.036)
  # Dense flowering patches: bloom clusters, thicker at outcrop feet.
  prob=ok*(.07+1.38*self.patch+.28*self.rim)*(.121+.451*self.light**2+.192*self.shrub+.176*self.court)*(.43+self.cells*1.22)*(.93-.736*self.soot)
  for x,z,i,j,cid in self.cellsFor(prob,137,1.716):
   a=R.Random(int(cid)+self.key*7373)
   l=self.light[i,j];m=self.moist[i,j]
   k=a.choices([0,1,2,3],weights=[.19+.201*m,.14+.592*m*m,.43*l,.215*l+.29*self.soot[i,j]],k=1)[0]
   angle=a.uniform(0,tau)
   for j0 in range(a.randint(4,9)):
    r=a.uniform(.03,1.12);angle+=2.399
    px,pz=x+cos(angle)*r,z+sin(angle)*r
    if sample(self.space,px,pz)<.209 or sample(self.trail,px,pz)<.02 or h(px,pz)<.255 or sample(self.access,px,pz)<.146 or sample(self.slope,px,pz)>.58:continue
    flowers[k].place(px,pz,angle,a.uniform(.452,1.113)*(.871+.296*m),-.007)
  prob=(self.space>.08)*(CLEAR>-1.455)*(HGT>.241)*(.162+.25*self.soot+.31*smooth(1.21,.1,np.abs(self.trail)))*(.253+.854*self.cells)
  for x,z,i,j,cid in self.cellsFor(prob,251,1.361):
   a=R.Random(int(cid)+self.key*4169)
   a.choice(stones).place(x,z,a.uniform(0,tau),a.uniform(.392,1.133)*(.412+.676*smooth(-.86,.02,self.trail[i,j])))
  if len(boulders):
   okb=(self.space>.62)&(self.access>.5)&(self.trail>.55)&((CLEAR>-3.4)|self.bed)&(self.slope<1.05)
   prob=okb*(.02+.115*self.rim*(.35+.65*self.cells)+.028*self.grove)*(1.-self.court)*(1.-self.arena)*(1.-.55*self.soot)
   for x,z,i,j,cid in self.cellsFor(prob,271,3.37):
    a=R.Random(int(cid)+self.key*5231)
    if sample(self.space,x,z)<.64 or sample(self.trail,x,z)<.58 or sample(self.access,x,z)<.52:continue
    size=min(1.72,max(.44,a.uniform(.56,1.32)+.48*self.soil[i,j]),self.space[i,j]+.35,self.trail[i,j]+.3)
    a.choice(boulders).place(x,z,a.uniform(0,tau),size,-.16*size)
  if len(debris):
   okd=self.bed&(self.space>.92)&(self.access>.62)&(self.trail>.72)
   prob=okd*(.016+.078*self.grove*self.cells+.05*self.crown)*(1.-self.court)*(1.-self.arena)*(.52+.48*self.light)
   for x,z,i,j,cid in self.cellsFor(prob,293,5.13):
    a=R.Random(int(cid)+self.key*6151)
    if sample(self.space,x,z)<.95 or sample(self.trail,x,z)<.76 or sample(self.access,x,z)<.66 or h(x,z)<.3:continue
    a.choice(debris).place(x,z,a.uniform(0,tau),a.uniform(.74,1.22),-.07)
 def save(self,plants):
  counts={q.name:0 for q in plants}
  issues=[];md=hashlib.sha256()
  for q in plants:
   inst=np.asarray(q.instances,'<f').reshape(-1,5);counts[q.name]+=len(inst)
   md.update(q.name.encode('utf8'));md.update(inst.tobytes())
   for x,y,z,a,s in inst:
    if q.kind>2 and q.kind!=6:continue
    if h(x,-z)<.241 or sample(self.space,x,-z)<.287 or sample(self.trail,x,-z)<.27:
     issues.append((q.name,float(x),float(-z)))
  assert not issues,issues[:12]
  report=dict(seed=self.key,density=self.density,standorte=counts,pruefsumme=md.hexdigest(),konflikte=issues)
  record(Q/'Bestand.json',report);print("Standorte",report['pruefsumme'][:16],flush=True)
  return report
