"""Handmade architecture modules. +y on this plan is south, +z above ground."""
from stein import *
import math
u=R.uniform
zup=v3(0,0,1)
front=v3(0,1,0)
side=v3(1,0,0)
vaxis=frame(front)
mat("Fahne",(1,1,1),r=.89,tag=8)
mat("Faden",(.38,.206,.11),r=.91,tag=8)
mat("Gravur",(.69,.33,.109),r=.42,metal=.76,tag=8)
mat("Schmiedestahl",(.23,.235,.25),"slate_floor_04",1,.53,metal=.694,ns=.28)
mat("Altmessing",(.92,.571,.213),"rough_plaster_03",1,.48,metal=.634,ns=.28)
mat("Brokat",(.793,.648,.42),"rough_plaster_03",1,1.,ns=.21)
mat("Leinen",(.609,.442,.238),"rough_plaster_03",1,.95,ns=.32)
mat("Tuch",(1,1,1),"rough_plaster_03",1,.971,ns=.32)
mat("Zierwerk",(.479,.199,.067),r=.55,metal=.64,tag=8)
mat("Pech",(.063,.048,.045),"rough_plaster_03",1,.81,ns=.53)
mat("Ziegel",(.62,.324,.213),"mossy_stone_wall",1,.96,ns=1.)
mat("Granit",(.89,.889,.847),"stone_tiles_02",2,.93,ns=.73)
mat("Ruß",(.298,.248,.232),"mossy_stone_wall",1,1.,ns=1.15)
mat("Immergrün",(.063,.138,.102),"rough_plaster_03",1,.718,metal=.26,ns=.26)
mat("Brand",(.33,.077,.025),"roof_09",1,1.08)
mat("Seil",(.675,.51,.34),"bark_brown_02",2,.96,ns=1.04)
def mehr(b,refs):
 for l in refs:
  for m,(p,ix,n,c,k,uv) in l.part.items():
   if k:b.add(m,np.concatenate(p),np.concatenate(ix),np.concatenate(n),np.concatenate(c),np.concatenate(uv))
def schnur(b,m,a,d,r,sag=.08,n=12,col=1):
 a,d=np.array(a),np.array(d)
 prev=a
 for t in np.linspace(0,1,n+1)[1:]:
  q=a*(1-t)+d*t-zup*(4*t*(1-t)*sag)
  b.pole(m,prev,q,r,n=5,col=col,cap=False)
  prev=q
def stern(b,m,at,r,d=0,rot=vaxis):
 # A split diamond, motif of the storm bell founders.
 def put(x,z):return at+rot@v3(r*x,r*z,d)
 pts=[put(0,-1),put(-.58,.04),put(0,1),put(.58,.04)]
 for i in range(4):b.beam(m,pts[i],pts[(i+1)%4],.066*r)
 b.gem("Licht",put(0,.1),.093*r,.162*r,5,rot=rot)
def glocke(b,c,r,schlag=False,alt=False):
 m='Altmessing' if not alt else 'Immergrün'
 b.lathe(m,c,np.array([(.884,.018),(.92,-.011),(.999,0),(1,.053),(.962,.109),(.961,.13),(.802,.239),(.677,.382),(.559,.634),(.516,.975),(.501,1.05),(.504,1.165),(.476,1.23),(.361,1.311),(.183,1.36),(.125,1.392),(.078,1.464),(.001,1.464),(.001,1.29),(.389,1.135),(.442,.664),(.677,.24),(.884,.018)])*r,36 if r<1.6 else 72)
 for w,h0 in [(.94,.105),(.704,.382),(.534,.974),(.516,1.047),(.499,1.162)]:
  b.ring("Kupfer" if alt else "Messing",c+zup*(h0*r),r*w,.016*r,36 if r<1.4 else 60)
 for i in range(10):
  a=i*pi/5
  def dec(da,rho,k):
   return c+v3(rho*cos(a+da),rho*sin(a+da),k)*r
  pts=[dec(0,.658,.47),dec(-.18,.568,.719),dec(0,.547,.92),dec(.18,.568,.719)]
  for i0 in range(4):b.beam("Gravur",pts[i0],pts[(i0+1)%4],.024*r)
  b.gem("Messing",dec(0,.577,.717),.108*r,.016*r)
 for s in (-1,1):
  b.ring("Eisen",c+v3(.134*s,0,1.468)*r,.141*r,.044*r,16,axis=vaxis)
 if schlag:
  b.pole('Eisen',c-zup*.04*r,c+zup*r*1.29,.049*r)
  b.gem('Schmiedestahl',c,.17*r,.114*r)
def laterne(b,c,r=.23):
 # Ribbed lamp with glass inset and crowned cap.
 b.lathe('Eisen',c,np.array([(.08,-1.47),(.394,-1.276),(.665,-1.21),(.665,-.927),(.9,-.85),(.81,-.726),(.01,-.675)])*r,8)
 b.lathe('Licht',c,np.array([(.56,-.88),(.723,-.42),(.714,.575),(.89,.737)])*r,8)
 for j in range(4):
  a=j*pi*.5
  b.beam('Kupfer',c+v3(.662*cos(a),.662*sin(a),-.83)*r,c+v3(.895*cos(a),.895*sin(a),.824)*r,r*.092)
 b.lathe('Kupfer',c,np.array([(.04,.721),(.99,.74),(1.05,.867),(.72,.925),(.45,1.246),(.24,1.321),(.16,1.462),(.001,1.472)])*r,8)
 for k in (-.469,.373):b.ring('Messing',c+zup*k*r,.753*r,.026*r,8)
 b.ring('Eisen',c+zup*1.59*r,.2*r,.052*r,11,axis=vaxis)
def fass(b,c,w=.387,k=.96,holz="Steg"):
 levels=[(.001,.036),(.855,.036),(.903,.14),(.984,.329),(1,.482),(.99,.676),(.881,.941),(.86,1),(.814,1),(.801,.944),(.001,.944)]
 b.lathe(holz,c,np.array(levels)*[w,k],16,sz=1.31)
 for h0,rho in [(.04,.89),(.152,.945),(.674,1.024),(.922,.936)]:
  b.lathe('Eisen',c,[(w*rho,k*h0),(w*rho,k*(h0+.052))],16)
 if w>.28:
  for i in range(12):
   a=i*pi/6
   b.beam('Faden',c+v3(cos(a)*w,sin(a)*w,.34*k),c+v3(cos(a)*w,sin(a)*w,.67*k),.01,.01,.58)
def kiste(b,c,s=(.87,.684,.654),a=0,m="Steg"):
 w,d,q=s
 def p(x,y,z):return c+rotate(a)@v3(x*w,y*d,z*q)
 b.box(m,p(0,0,.5),s,a,.84,1.35)
 for i in (-1,1):
  for j in (-1,1):
   b.box('Balken',p(i*.48,j*.48,.5),(.069,.075,q+.024),a)
   b.box(m,p(0,i*.503,.5+j*.439),(w,.066,.077),a,1,1.45)
   b.box(m,p(i*.498,0,.5+j*.439),(.082,d,.085),a,1,1.47)
  b.beam(m,p(-.418,.52*i,.126),p(.418,.52*i,.868),.084,.062)
def rad(b,c,r,a=0,full=True):
 # Cart wheels lie in x/height plane.
 b.ring("Balken",c,r,.076*r,24,axis=rotate(a)@vaxis)
 b.ring("Eisen",c,r*1.055,.03*r,24,axis=rotate(a)@vaxis)
 ax=rotate(a)@front*r
 b.pole("Balken",c-ax*.233,c+ax*.233,r*.184)
 b.pole("Eisen",c+ax*.218,c+ax*.262,r*.129)
 for i in range(12 if full else 8):
  b.beam("Steg",c,c+rotate(a)@v3(cos(i*pi/6)*r,0,sin(i*pi/6)*r),.061*r,.087*r)
def sache(b,c,r=.256,k=.41):
 b.lathe("Leinen",c,np.array([(.025,.01),(.914,.048),(1.,.276),(.94,.675),(.781,.764),(.273,.914),(.39,1.)])*[r,k],11,sy=.84)
 b.ring("Seil",c+zup*(.911*k),.292*r,.012,10)
def fahne(b,c,w=1.03,l=2.57,a=0,alt=0,torn=0):
 # The trim and the embroidered founder's sign deform with the cloth using identical vertex weights.
 sat=[(.023,.107,.166),(.371,.047,.015),(.053,.21,.205),(.209,.077,.106)][alt]
 gold=(.91,.537,.168)
 rot=rotate(a)
 def point(x,v,off=0):
  rag=torn*(.151*abs(sin(53*x+1.052))**9+.217*abs(sin(22*x-.5))**17)
  return c+rot@v3(w*x,w*(.047*sin(12.51*x+1.421*v)+.122*v*v+.044*sin(v*6.6+x*5))+off,-l*v*(1-.19*abs(x)-rag))
 def line(x,y,f,g,d):
  a,b0,c0,d0=point(x,y,.012),point(f,g,.012),point(f+d,g,.012),point(x+d,y,.012)
  b.quad('Fahne',a,b0,c0,d0,np.array([[*gold,y],[*gold,g],[*gold,g],[*gold,y]]))
 n=18;rows=19
 xs=np.linspace(-.5,.5,n+1)
 ys=np.linspace(0,1,rows+1)
 p=np.array([[point(x,v)for x in xs]for v in ys])
 ns=unit(np.cross(np.gradient(p,axis=0),np.gradient(p,axis=1)))
 t=triang(rows+1,n+1)
 col=np.array([[*sat,y]for y in ys for x in xs]);col[:,:3]*=rng.uniform(.926,1,(len(col),1))
 b.add('Fahne',p,t,ns,col)
 for x in [-.468,.443]:
  for j in range(rows):line(x,ys[j],x,ys[j+1],.026)
 for sign in (-1,1):
  for m,y,f,v in [(0,.157,.29,.357),(.29,.357,0,.684),(.025,.195,.026,.566),(.071,.369,.275,.208),(.063,.455,.237,.308)]:
   for j in range(6):
    xu=lambda q:(m+(f-m)*q/6)*sign-.016
    yu=lambda q:y+(v-y)*q/6
    line(xu(j),yu(j),xu(j+1),yu(j+1),.031)
 b.pole('Messing',c-rot@side*w*.627,c+rot@side*w*.627,.033,n=7)
def feuer(b,c,r=.77):
 b.lathe('Schiefer',c,[(r*.03,.015),(.82*r,.055),(r*.99,.03),(r*1.014,.18),(r*.844,.227),(.784*r,.174),(.713*r,.087)],19)
 b.pole('Glut',c+zup*.087,c+zup*.107,r*.736,n=17)
 for j in range(12):
  a=j*pi/6
  b.box('Quader',c+v3(r*cos(a),r*sin(a),.152),(r*u(.261,.462),r*.484,u(.221,.372)),a,u(.39,.76))
  q=c+v3(.653*r*cos(a),.653*r*sin(a),.177)
  b.pole('Rinde',q,c+v3(.221*r*sin(a),-.151*r*cos(a),u(.416,.76)*r+.157),r*.093,n=6,col=u(.32,.54))
 lamp(c+zup*.32,power=7.1,r=5.5,f=r*.864)
def laternenmast(b,x,z,a=0,hoehe=2.65):
 c=floor(x,z);s=rotate(a)@side
 b.box('Schiefer',c+zup*.103,(.414,.402,.58),a)
 b.pole('Balken',c-zup*.137,c+zup*hoehe,.102,.069,8)
 b.beam('Balken',c-s*.177+zup*(hoehe-.19),c+s*.935+zup*(hoehe-.19),.111)
 b.beam('Balken',c+zup*(hoehe-.916),c+s*.604+zup*(hoehe-.218),.069)
 for k in (-.213,-.34,-1.,-1.08):
  b.ring('Kupfer',c+zup*(hoehe+k),.097,.017,8)
 p=c+s*.708+zup*(hoehe-.794)
 laterne(b,p,.206)
 b.pole('Eisen',p,p+zup*.56,.016)
 lamp(p,power=2.85,r=4.2)
