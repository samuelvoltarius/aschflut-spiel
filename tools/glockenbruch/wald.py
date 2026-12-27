"""Plant habitats for Glockenbruch. Procedural geometry, measured in metres.
The asset stores the canopy, its sparse middle distance mesh, and a baked
distant silhouette. Collidable trunks and art-directed contact points share
the same instances, so a detail switch never moves the gameplay obstacle.
"""
from schmuck import *
from pathlib import Path
import cv2
import struct
import gzip

mat("Blatt",tag=8)
mat("RindeFern",tag=8)
mat("KroneFern",tag=8)
prng=np.random.default_rng(6092)
tau=2*pi
def direction(a,e=0):
 return v3(cos(a)*cos(e),sin(a)*cos(e),sin(e))
def vector_angles(a,e):
 return np.stack((np.cos(a)*np.cos(e),np.sin(a)*np.cos(e),np.sin(e)),-1)
def twig(b,points,widths,co=(.108,.049,.024),material="RindeFern",faces=5,wind=.19):
 points=np.asarray(points)
 rad=np.asarray(widths)
 curve=unit(np.gradient(points,axis=0))
 dx=unit(np.cross(curve,frame(curve[0])[:,1]))
 dy=np.cross(curve,dx)
 ci,si=ring(faces)
 normal=dx[:,None,:]*ci[None,:,None]+dy[:,None,:]*si[None,:,None]
 p=points[:,None,:]+rad[:,None,None]*normal
 u=np.linspace(.0,max(.21,rad[0]*pi*1.6),faces+1)
 s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(points,axis=0),axis=1))]
 uv=np.stack((np.broadcast_to(u,p.shape[:2]),np.broadcast_to(s[:,None]*.61,p.shape[:2])),-1)
 light=np.clip(.53+.37*p[:,:,2]*2.,.19,1)*(.795+.205*ci)
 c=np.empty((*p.shape[:2],4));c[:,:,:3]=light[:,:,None]*co
 c[:,:,3]=np.clip(wind*s[:,None]/max(.03,s[-1]),0,1)
 b.add(material,p,triang(len(points),faces+1),normal,c.reshape(-1,4),uv)
def roots(b,radius,albedo,near=True):
 for j in range(7):
  a=j*tau/7+u(-.35,.35)
  dir=direction(a)
  r=radius*u(2.17,4.7)
  off=direction(a+pi*.5)*u(-.62,.62)*radius
  twig(b,[dir*radius*.24+zup*radius*.91,dir*radius*1.48+off,dir*.68*r+off-zup*.04,dir*r-zup*radius*.72],
        np.array([.674,.487,.303,.066])*radius,albedo,'Rinde' if near else 'RindeFern',7,0)
def leaflets(b,center,length,width,axis,tone,bend=None,motion=.62,name='Blatt'):
 # Each folded leaf has a raised midrib, an independently lit tip and a moving stalk.
 center=np.array(center).reshape(-1,3)
 dr=unit(np.broadcast_to(axis,center.shape))
 count=len(center)
 ln=np.broadcast_to(length,(count,))[:,None]
 wd=np.broadcast_to(width,(count,))[:,None]
 across=unit(np.cross(dr,zup+prng.uniform(-.45,.45,center.shape)))
 mid=unit(np.cross(across,dr))
 tip=center+dr*ln
 if bend is None:tip-=mid*ln*prng.uniform(.09,.36,(count,1))
 else:tip+=bend
 ve=center+dr*ln*.476+mid*ln*.061
 left=ve-across*wd-mid*wd*.29
 right=ve+across*wd-mid*wd*.29
 pts=np.stack([center,left,ve,right,tip],axis=1)
 tri=np.arange(count)[:,None,None]*5+np.array([[0,1,2],[0,2,3],[2,1,4],[2,4,3]])[None,:,:]
 n=unit(np.stack((mid+.24*dr,mid-.41*across,mid,mid+.41*across,mid+.36*dr),1))
 c=np.empty((count,5,4))
 tone=np.broadcast_to(tone,center.shape)
 c[:,:,:3]=tone[:,None,:]*np.array([.617,.865,1.083,.932,1.114])[None,:,None]
 c[:,:,3]=np.broadcast_to(motion,(count,))[:,None]*np.array([.46,.75,.73,.75,1.])
 uv=np.tile(np.array([[2.5,0],[2.,.485],[2.5,.485],[3.,.485],[2.5,1.]]),(count,1))
 b.add(name,pts,tri,n,c.reshape(-1,4),uv)
def sprays(b,centers,dims,tone,num,size,wind,thin=1):
 if not len(centers):return
 n=max(1,int(num/thin));cc=np.asarray(centers)
 org=np.repeat(cc,n,axis=0); count=len(org)
 g=prng.uniform
 leaf=unit(prng.normal(0,1,(count,3)))
 delta=leaf*(g(.01,1,(count,1))**.45)*dims
 pos=org+delta
 direction=unit(leaf*.64+vector_angles(g(0,tau,count),g(-.7,.7,count)))
 ln=g(.58,1.4,count)*size*thin**.43
 wd=ln*g(.22,.368,count)
 light=g(.57,1.18,count)*np.clip(.75+.21*leaf[:,2]+.16*leaf[:,1],.32,1.)*np.clip(.37+pos[:,2]*1.33,.35,1)
 color=light[:,None]*np.asarray(tone)*g([.88,.89,.86],[1.21,1.08,1.065],(count,3))
 leaflets(b,pos,ln,wd,direction,color,motion=wind*g(.75,1.34,count))
def nades(b,p,axes,lengths,scale,tone,coarse=False):
 # Four sections follow the upward curve at the tip of a spruce spray.
 axes=unit(np.asarray(axes));k=len(axes)
 d=np.array(lengths)[:,None]
 across=unit(np.cross(axes,prng.uniform(-.38,.38,axes.shape)+zup))
 n=unit(np.cross(across,axes)+.22*axes)
 coords=np.array([[.088,.17,.555,0],[.009,.227,.702,.26],[.004,.24,.842,.65],[.04,.19,.984,1]])
 if coarse:coords=np.array([[.021,.209,.555,0],[.016,.226,.985,1.]])
 t=np.repeat(coords[:,3],2)[None,:,None]
 vv=np.repeat(coords[:,2],2)
 uu=coords[:,:2].reshape(-1)
 weight=.58+(t-.23)*.51
 h=(uu-.116)[None,:,None]*scale*d[:,None,:]*2.33
 positions=np.asarray(p)[:,None,:]+t*d[:,None,:]*axes[:,None,:]+across[:,None,:]*h
 positions+=zup*((.22*t*t-.201*t)*d[:,None,:]-.128*np.abs(h))
 nn=unit(n[:,None,:]+.19*axes[:,None,:]*t-.219*across[:,None,:]*np.sign(h))
 co=np.empty((*positions.shape[:2],4))
 co[:,:,:3]=weight*np.asarray(tone)[:,None,:]
 co[:,:,3]=.14+.72*t[:,:,0]
 tri=triang(len(coords),2)[None,:,:]+np.arange(k)[:,None,None]*len(uu)
 b.add('Nadeln',positions,tri,nn,co.reshape(-1,4),np.tile(np.stack([uu,vv],1),(k,1)))
class Plant:
 def __init__(self,name,kind,rr,lo,mid,far,tone,bump):
  self.name=name;self.kind=kind;self.rr=rr;self.collision=Batch()
  self.near=Batch();self.middle=Batch();self.tone=tone;self.bump=bump
  self.range=(lo,mid,far)
  self.instances=[]
 def place(self,x,z,a,scale,extra=0,solid=False):
  p=floor(x,z,extra)
  if solid:
   for ref in self.rigid:node('Stamm',ref,p=p,yaw=a,scale=scale)
  self.instances.extend([float(v)for v in [*transform(p),a,scale]])
 def done(self):
  self.rigid=self.collision.emit()
  self.refs=self.near.emit(),self.middle.emit()
  return self
def spruce(k):
 alt=k%3
 ht=10.4+alt*1.82+u(-.7,.86)
 r=ht*u(.019,.032)
 green=np.array([.126,.246,.098]) if alt!=2 else np.array([.097,.212,.142])
 tree=Plant("Fichte",0,r,26.,57.,176.,green,.15)
 dx=direction(u(0,tau))*u(.21,1.13)
 def P(t):return zup*(ht*t)+dx*t*t
 bark=np.array([.78,.74,.72])
 trunk=[P(t) for t in [-.112,0,.043,.15,.4,.7,.865,1]]
 widths=np.array([1.62,1.499,1.07,1.,.817,.45,.21,.03])*r
 twig(tree.collision,trunk,widths*1.058,bark,'Rinde',11,0)
 roots(tree.collision,r,bark)
 twig(tree.near,trunk,widths,[.11,.062,.025],'RindeFern',8,.085)
 twig(tree.middle,trunk[::2]+[trunk[-1]],np.r_[widths[::2],widths[-1]],[.117,.067,.039],'RindeFern',5,.06)
 p=[];axes=[];Ls=[];tones=[]
 for j in range(62):
  t=(j+.21)/63;start=.18+.807*t
  aa=2.39786*j+u(-.193,.193)
  pts=P(start)
  length=(1.03-t)**.81*ht*u(.117,.244)*[1.16,.84,1][alt]
  dr=direction(aa)
  c=pts+dr*length*.53+zup*length*(t*.226-.16)
  tip=pts+dr*length+zup*length*(t*.426-.041)
  baseR=r*(1.12-t)**.67*u(.12,.2)
  if t<.69:twig(tree.near,[pts,c,tip],[baseR,.54*baseR,.009],faces=4)
  if j%4==0:twig(tree.middle,[pts,tip],[baseR*1.223,.012],faces=3)
  if start<.263+alt*.068 and R.random()>.142:continue
  for s in [0,-1,1,-1,1]:
   d=.078 if s==0 else (.269 if len(p)%5 in [1,2] else .63)
   az=aa+s*u(.33,.965)
   el=u(-.64,.07)+.627*t
   p.append(pts*(1-d)+tip*d-zup*length*.06)
   axes.append(direction(az,el))
   Ls.append((length*(1.-d)*(.782 if s else 1.17)+u(.391,.778))*(1.16-t*.21))
   tones.append(np.array([.74,.849,.736])*u(.621,1.29)*(.684+t*.416))
 for j in range(8):
  p.append(P(.946+j*.004))
  axes.append(direction(j*2.396,u(.251,1.31)))
  Ls.append(u(.623,1.062));tones.append(v3(.94,1.,.87))
 nades(tree.near,p,axes,Ls,1.28,tones)
 nades(tree.middle,p[::2],axes[::2],np.array(Ls[::2])*1.071,1.69,tones[::2],True)
 return tree.done()
def deciduous(k):
 hues=[(.532,.238,.032),(.225,.278,.046),(.697,.088,.027),(.569,.401,.047),(.202,.305,.132)]
 tint=np.array(hues[k])
 ht=u(6.6,9.3) if k!=2 else u(5.4,6.6)
 radius=ht*u(.032,.045)
 p=Plant(('Goldesche','Eberesche','Kupferahorn','Birke','Erle')[k],1,radius,27.,59.,176.,tint,.94)
 crook=direction(u(0,tau))*ht*u(.116,.238)
 bark=np.array([.88,.84,.766]) if k!=3 else np.array([1.,1.,.98])
 trunkColor=np.array([.117,.067,.039]) if k!=3 else np.array([.395,.356,.298])
 trunk=[zup*f*ht+g*crook for f,g in [(-.139,0),(.0,0),(.072,.04),(.215,.12),(.314,.244),(.484,.26),(.66,.468),(.744,.52),(.863,.751)]]
 sizes=radius*np.array([1.51,1.493,1.03,.916,.851,.64,.423,.318,.118])
 twig(p.collision,trunk[:6],sizes[:6]*1.09,bark,'Rinde',12,0)
 roots(p.collision,radius,bark)
 twig(p.near,trunk,sizes,trunkColor,'RindeFern',9)
 twig(p.middle,trunk[::2],sizes[::2],trunkColor,'RindeFern',6)
 knots=[];tips=[]
 phase=u(0,tau)
 for j in range(12):
  a=j*2.399+phase+u(-.36,.36)
  oi=min(7,3+int(j*.407))
  base=trunk[oi]
  dr=direction(a)
  l=u(.242,.487)*ht*(1-.46*j/12)
  uu=dr*l
  zz=zup*u(.11,.28)*ht
  elbow=base+uu*.426+zz*.395
  end=base+.783*uu+zz*.517+direction(a+1.57)*u(-.07,.04)*ht
  tip=base+uu+zz
  rad=radius*u(.278,.565)*(1-.41*j/12)
  twig(p.near,[base,elbow,end,tip],np.array([rad,.641*rad,.417*rad,.017]),trunkColor,faces=6)
  twig(p.middle,[base,end,tip],[rad,rad*.585,.021],trunkColor,faces=4)
  knots.append(tip)
  for i in range(5):
   angle=a+(1 if i%2 else -1)*u(.61,1.871)
   start=[elbow,elbow,end,end,tip][i]
   to=start+direction(angle)*ht*u(.068,.165)+zup*ht*u(.032,.167)
   mid=start*.472+to*.528-zup*.21
   twig(p.near,[start,mid,to],[rad*.422,rad*.268,.012],trunkColor,faces=4)
   if i%2==0:twig(p.middle,[start,to],[rad*.402,.013],trunkColor,faces=3)
   if i!=0 or j>2:knots.append(to)
   for s in (-1,1):
    out=to+direction(angle+s*u(.268,1.636),u(.12,.59))*u(.28,.92)
    twig(p.near,[mid,out],[.023,.008],trunkColor,faces=3)
    tips.append(out)
 sprinkle=np.asarray(knots+tips)
 sc=ht/8.
 sprays(p.near,sprinkle,sc*v3(.714,.628,.507),tint,28,.191*sc,.788)
 sprays(p.near,knots,sc*v3(.991,.846,.554),tint*.81,20,.242*sc,.624)
 sprays(p.middle,sprinkle,sc*v3(.764,.691,.518),tint,27,.233*sc,.64,4)
 return p.done()
def bramble(k):
 tone=np.array([(.062,.166,.035),(.154,.242,.051),(.341,.058,.017),(.493,.307,.032),(.072,.195,.114)][k])
 q=Plant("Hagebutte" if k==0 else "Hecke",2,.844,13.,39.,65.,tone,.83)
 tops=[];berries=[]
 for j in range(13):
  a=j*2.399+u(-.46,.46)
  d=direction(a)
  origin=d*u(.021,.233)-zup*.135
  l=u(.583,1.261)
  mid=origin+d*u(.11,.357)*l+zup*l*.47
  out=mid+d*l*u(.17,.448)+zup*l*u(.118,.56)
  twig(q.near,[origin,mid,out],[.022,.013,.0047],faces=4,wind=.415)
  if j%2:twig(q.middle,[origin,out],[.027,.006],faces=3)
  tops+=[out,(mid+out)*.5]
  for s in (-1,1):
   tip=mid+direction(a+s*u(.62,1.57))*u(.121,.36)+zup*u(.083,.32)
   twig(q.near,[mid,tip],[.007,.0035],faces=3,wind=.39)
   tops.append(tip)
  if k in (0,1) and R.random()>.43:
   for _ in range(4):berries.append(out+prng.uniform(-.082,.082,3))
 sprays(q.near,tops,v3(.23,.223,.171),tone,15,.118,.384)
 sprays(q.middle,tops,v3(.226,.222,.175),tone,12,.152,.348,4)
 for b in berries:
  q.near.gem('Blatt',b,.025,.02,5,[.727,.031,.007,.32] if k==0 else [.074,.046,.183,.32])
 return q.done()
def fern(k):
 tone=np.array([(.183,.287,.051),(.141,.224,.103),(.11,.198,.027)][k])
 q=Plant("Wurmfarn",3,.529,9.,28.,28.,tone,.24)
 for j in range(10):
  a=2.4*j+u(-.37,.37);l=u(.34,.79);amp=l*u(.344,.752)
  d=direction(a);ac=direction(a+pi*.5)
  xx=np.linspace(0,1,9)
  def point(t):
   return d*(.061+t*t*l*.776)+zup*(-.024+amp*(1.312*sin(t*2.33)-t*.213))
  stem=np.stack([point(x) for x in xx])
  twig(q.near,stem,np.linspace(.006,.001,9),tone*.63,"Blatt",3,.21)
  for b,n in ((q.near,14),(q.middle,5)):
   ts=np.repeat(np.linspace(.216,.987,n),2)
   org=np.stack([point(x) for x in ts])
   wings=np.tile([1,-1],n)
   axis=wings[:,None]*ac+d*(.318+ts[:,None])+zup*(.44-.47*ts[:,None])
   ln=l*(.039+.277*(1.-ts)**.74)*(1. if n>5 else 1.12)
   tint=tone*(.238+ts*.839)[:,None]*u(.91,1.18)
   leaflets(b,org,ln,ln*(.128 if n>5 else .365),axis,tint,motion=ts*.266)
 return q.done()
def blossom(k):
 color=np.array([(.903,.789,.564),(.519,.269,.814),(.903,.406,.011),(.727,.081,.017)][k])
 tone=v3(.105,.175,.057)
 q=Plant(("Sternkraut","Glockenraute","Hahnenfuß","Klatschmohn")[k],4,.314,10.,27.,27.,color,0)
 ns=7 if k!=1 else 5
 for j in range(ns):
  pt=direction(j*2.39)*u(.04,.31)
  mid=pt-zup*.094
  high=pt+zup*(u(.164,.371) if k in (0,2) else u(.355,.592))+direction(j*1.72)*u(.013,.079)
  twig(q.near,[mid,high],[.004,.0024],tone,'Blatt',3,.26)
  ang=j*1.71+np.linspace(.0,tau,4,endpoint=False)
  le=vector_angles(ang,np.array([.13,.53,.44,.28]))
  leaflets(q.near,np.stack([pt*.84+high*.12,pt*.72+high*.24,pt*.58+high*.425,pt*.51+high*.48]),.126,.031,le,tone,motion=.135)
  petals=7 if k==0 else 5
  ptone=color*u(.65,1.079)
  for b in (q.near,q.middle):
   if k==1 and b==q.near:
    for it in range(6):
     pt=high+direction(it*2.399)*.019-zup*.024*it
     b.gem('Blatt',pt,.032,.019,4,[*ptone,.229])
   else:
    angles=j*2.334+np.linspace(0,tau,petals,endpoint=False)
    dr=vector_angles(angles,prng.uniform(.018,.536,petals))
    size=([.04,.052,.034,.059][k])*(1. if b==q.near else 1.39)
    leaflets(b,np.tile(high,(petals,1)),size,size*.46,dr,ptone,motion=.263)
   if b==q.near:b.gem('Blatt',high+zup*.006,.011,.014,5,[.896,.459,.018,.178])
 return q.done()
def shale(k):
 co=v3(.138,.121,.109)*u(.496,1.31)
 q=Plant("Kieselsaum",5,.53,8.,22.,22.,co,0)
 for j in range(15):
  a=j*2.399;dir=direction(a)
  pos=dir*u(.02,.58);size=u(.017,.116)*(1 if j<4 else .61)
  tone=co*prng.uniform(.329,1.023) * prng.uniform(.94,1.044,3)
  sx,sy=u(.62,1.),u(.68,1.32)
  for b in (q.near,q.middle):
   if b==q.middle and j>4:break
   b.lathe("Blatt",pos,[(size*.66,-.057),(size,0),(size*.71,size*.44),(.001,size*.58)],5,[*tone,0],rot=rotate(a),sx=sx,sy=sy)
 return q.done()
def char(k):
 q=Plant("Brandstamm",6,.27,20.,52.,87.,[.073,.052,.04],.03)
 r=u(.219,.343);ht=u(4.136,7.36)
 base=[direction(k*2)*f*f*ht*.21+zup*f*ht for f in [-.15,0,.1,.4,.7,1]]
 rad=r*np.array([1.54,1.426,1.,.823,.771,.364])
 twig(q.collision,base,rad*1.077,[.492,.339,.38],'Rinde',9,0)
 roots(q.collision,r,[.51,.35,.321])
 for b,n in ((q.near,8),(q.middle,5)):
  twig(b,base,rad*.912,(.069,.041,.035),'RindeFern',n,.04)
  for j in range(8):
   start=base[3+j%3]
   d=direction(j*2.39+1.79*k)
   ps=[start,d*.218+start+zup*.421,start+d*(.68+j*.116)+zup*(.36+j*.07),start+1.4*d+zup*(.486+j*.162)]
   twig(b,ps,[r*.42,.072,.036,.012],(.087,.054,.041),faces=4)
 return q.done()
def findling(k):
 # Weathered boulder cluster for outcrop feet and field margins.
 tone=v3(.62,.66,.72)*u(.8,1.14)
 q=Plant("Findling",5,u(.92,1.3),19.,41.,41.,tone,0)
 rs=R.Random(8111+k*197)
 prof=[(.58,-.04),(1.,.19),(.93,.43),(.69,.65),(.35,.81),(.002,.92)]
 for j in range(3 if k!=1 else 4):
  a=j*2.1+k*.87+rs.uniform(-.35,.35)
  spread=rs.uniform(.0,.52)*(j>0)
  off=v3(cos(a)*spread,sin(a)*spread,0.)
  rad=(1. if j==0 else rs.uniform(.34,.64))*rs.uniform(.66,1.02)
  hi=(1. if j==0 else rs.uniform(.42,.72))*rs.uniform(.72,1.32)
  lean=rotate(rs.uniform(-.42,.42))
  sx,sy=rs.uniform(.82,1.2),rs.uniform(.74,1.12)
  # RindeFern ist das validierte Instanzmaterial; der Hain-Shader quadriert die Farbe, Alpha 0 = kein Wind.
  col=[*np.sqrt(np.clip(tone*rs.uniform(.78,1.06),0,1)),0.]
  for b,n in ((q.near,10),(q.middle,6)):
   b.lathe("RindeFern",off+v3(0,0,-.14*hi),[(r0*rad,z0*hi)for r0,z0 in prof],n,col,sz=6.,rot=lean,sx=sx,sy=sy)
 return q.done()
def windwurf(k):
 # Uprooted trunk with root plate and broken limbs; lies still on the forest floor.
 q=Plant("Windwurf",7,u(.5,.72),17.,34.,34.,[.086,.066,.052],.05)
 ang=.47+k*1.31+u(-.22,.22);d=v3(cos(ang),sin(ang),0.);sidev=v3(-sin(ang),cos(ang),0.)
 L=u(3.6,5.4);r=u(.155,.245);bow=u(.25,.85)*(1 if k==0 else -1)
 def spine(t):
  return d*(t*L-L*.5)+sidev*(bow*.19*sin(pi*t))+zup*(.11+.13*sin(pi*t)+.05*t)
 pts=np.stack([spine(t) for t in np.linspace(0,1,8)])
 rad=r*np.array([1.38,1.17,1.02,.9,.77,.61,.44,.24])
 for b,faces in ((q.near,8),(q.middle,5)):
  twig(b,pts,rad,(.1,.073,.056),'RindeFern',faces,.025)
 for j in range(4+k%2):
  t=u(.18,.86);base=spine(t)
  a=u(0,tau);dr=direction(a)*u(.45,1.15)+zup*u(.22,.85)
  ln=u(.46,1.02);bt=r*(1.05-.55*t)
  twig(q.near,[base,base+dr*ln*.55+zup*.04,base+dr*ln],[bt*.72,bt*.46,.024],(.112,.081,.061),'RindeFern',5,.03)
  if j%2==0:twig(q.middle,[base,base+dr*ln],[bt*.66,.03],(.112,.081,.061),'RindeFern',3,.02)
 root=pts[0]
 for j in range(6):
  a=j*tau/6+u(-.38,.38);dr=direction(a)
  ln=r*u(1.5,2.45)
  twig(q.near,[root,root+dr*ln*.5+zup*r*.65,root+dr*ln+zup*r*u(.85,1.55)],[r*.68,r*.48,.02],(.12,.087,.064),'RindeFern',5,.03)
 return q.done()
def impostor(q,index,atlas):
 # Rasterise the source geometry, including its nonuniform crown, into a
 # small distant cutout. The vertices are expanded around the vertical axis
 # by the shader. Position and size are taken from the actual mesh.
 n=256;tile=np.zeros((n,n,4),dtype=np.uint8)
 ny,nx=divmod(index,4)
 parts=q.near.part
 allp=np.concatenate([np.concatenate(ch[0]) for ch in parts.values()])
 hh=max(.43,float(allp[:,2].max())+.075)
 width=float(np.abs(allp[:,:2]).max())+.076
 for m in ['RindeFern','Nadeln','Blatt']:
  if m not in parts:continue
  pp,tt,nn,cc,count,uv=parts[m]
  p=np.concatenate(pp);t=np.concatenate(tt);c=np.concatenate(cc)
  x=128+(p[:,0]*.91+p[:,1]*.287)*121./width
  y=5+p[:,2]*245./hh
  tri=np.stack([x,y],1)[t].round().astype(np.int32)
  col=c[t,:3].mean(axis=1)
  if m=='Nadeln':col*=np.array([.086,.164,.062])
  col*=np.clip(.82+p[t,2].mean(axis=1)[:,None]/hh*.36,0,1.4)
  rgb=np.clip(np.sqrt(col)*255.,0,255).astype('uint8')
  idx=np.argsort(p[t,1].mean(axis=1))
  for k in idx:
   cv2.fillConvexPoly(tile,tri[k],(*map(int,rgb[k]),255))
  if m=='Nadeln':
   # Needle gaps in the far silhouette are deliberately irregular.
   bit=prng.uniform(0.,1.,(n,n))
   tile[:,:,3]=np.where(bit<.125,0,tile[:,:,3])
 canvas=atlas[n*ny:n*(ny+1),n*nx:n*(nx+1)]
 canvas[:]=tile
 b=Batch()
 u0,v0=(nx+1./256)/4,(ny+1./256)/4
 u1,v1=(nx+255./256)/4,(ny+255./256)/4
 b.add("KroneFern",[[-width,0,-.021*hh],[width,0,-.021*hh],[-width,0,1.024*hh],[width,0,1.024*hh]],[[0,1,2],[2,1,3]],[[0,0,1]],[1.,1.,1.,1.],[[u0,v0],[u1,v0],[u0,v1],[u1,v1]])
 return b.emit()
def dump(plants):
 atlas=np.zeros((1024,1024,4),dtype=np.uint8);slot=0
 ob=bytearray(struct.pack('<ii',0x31444c57,len(plants)))
 for q in plants:
  refs=()
  if q.kind<=2 or q.kind==6 and slot<16:
   assert slot<16
   refs=impostor(q,slot,atlas);slot+=1
  points=np.concatenate([np.concatenate(pp[0]) for pp in q.near.part.values()])
  width=float(np.linalg.norm(points[:,:2],axis=1).max())
  height=float(points[:,2].max())
  ob.extend(struct.pack('<i10f',q.kind,q.rr,q.bump,width,height,*q.range,*q.tone))
  for lod in (*q.refs,refs):
   ob.extend(struct.pack('<i',len(lod)))
   for mesh,mat in lod:ob.extend(struct.pack('<2i',mesh,mat))
  ob.extend(struct.pack('<i',len(q.instances)//5))
  ob.extend(np.asarray(q.instances,'<f').tobytes())
 ob.extend(atlas.tobytes())
 tmp=D/'Wald2.gz.tmp'
 with gzip.open(tmp,'wb',compresslevel=5) as f:f.write(ob)
 tmp.replace(D/'Wald2.gz')
 print("Plants",[(k,sum(len(q.instances)//5 for q in plants if q.kind==k)) for k in range(8)],'atlases',slot,flush=True)
def pflanzen():
 R.seed(30945)
 conif=[spruce(k) for k in range(3)]
 autumn=[deciduous(k)for k in range(5)]
 brush=[bramble(k)for k in range(5)]
 ferny=[fern(k)for k in range(2)]
 flowers=[blossom(k)for k in range(4)]
 stones=[shale(k)for k in range(3)]
 black=[char(k)for k in range(3)]
 boulders=[findling(k)for k in range(3)]
 debris=[windwurf(k)for k in range(2)]
 plants=conif+autumn+brush+ferny+flowers+stones+black+boulders+debris
 print("prototypes",len(plants),flush=True)
 from standort import Habitat
 import sys
 def option(key,d):
  return type(d)(sys.argv[sys.argv.index(key)+1]) if key in sys.argv else d
 habitat=Habitat(option('--saat',17429),option('--dichte',1.))
 habitat.forest(conif,autumn,black)
 habitat.undergrowth(brush,ferny,flowers,stones,boulders,debris)
 habitat.save(plants)
 dump(plants)
 return habitat
