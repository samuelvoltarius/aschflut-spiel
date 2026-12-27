"""Buildings, landmarks, and quest props of the Glockenbruch."""
from schmuck import *
import alltag
def dach(b,c,w,d,hr,m='Dach',r=1,off=.52):
 # Steep, worn tiled ridge and rafters over a stone shell. Gables face N/S.
 s0=v3(0,0,0)
 for s in (-1,1):
  a=c+v3(0,-d*.5-off,hr)
  f=c+v3(s*(w*.5+off),-d*.5-off,-off*hr*2/w)
  t=front*(d+2*off)
  b.quad(m,a,f,f+t,a+t,r,1.88)
  b.quad('Balken',a-zup*.093,f-zup*.093,f+t-zup*.093,a+t-zup*.093,.69,2)
  b.beam('Balken',f,f+t,.188,.186)
  for j in range(13):
   g=t*(j/12.)
   b.beam('Steg',a+g-zup*.092,f+g-zup*.092,.122,.129)
   if j in (0,12):
    b.beam('Kupfer',a+g+zup*.045,f+g+zup*.046,.122,.104)
    b.pole('Balken',a+g+zup*.078,a+g+v3(-s*.387,0,.411),.083,.038)
    b.gem("Messing",a+g+v3(-s*.387,0,.411),.112,.056,6)
  for j in range(1,10):
   g=(a-f)*j/10+zup*.028
   b.beam(m,f+g,f+t+g,.066,.047,.963)
  b.beam('Altmessing',c+front*(d/2+off)*s+zup*hr,c+front*(d/2+off)*s+zup*(hr+.696),.082)
  b.gem('Messing',c+front*(d/2+off)*s+zup*(hr+.81),.245,.067)
 b.pole('Granit',c+v3(0,-d/2-off,hr),c+v3(0,d/2+off,hr),.158,n=9)
def fenster(b,c,w=.66,d=.13,h0=1.09,schatten=False):
 # Front in positive z of the map
 b.box('Pech',c,(w,d,h0))
 b.box('Blau' if schatten else 'Licht',c+front*.018,(w*.826,d,h0*.868))
 for k in (-1,1,0):
  b.box('Balken',c+v3(k*w*.447,d/2,0),(.068,.086,h0))
  b.box('Steg',c+v3(0,d/2,h0*k*.487),(w*1.05,.074,.073))
 b.box("Schiefer",c-zup*h0*.54,(w+.32,.42,.103))
 for dx in (-.208,.208):
  b.beam("Steg",c+v3(dx*w,-.08,-h0*.576),c+v3(dx*w,.159,-h0*.047),.048,.043)
def huette(m='Dach',alt=0):
 b=Batch()
 w=5.1;d=4.31;g=3.12
 b.box('Quader',(0,0,-.8),(w+.21,d+.23,2.7),scale=2.1)
 b.box('Kalk',(0,0,1.816),(w,d,2.57),col=[.765,.816,.868] if alt==1 else 1)
 b.box('Granit',(0,0,.571),(w+.33,d+.36,.213))
 for a in (-1,1):
  for s in (-1,1):
   b.box('Balken',(a*w*.494,s*d*.491,1.85),(.3,.3,2.83))
   b.beam('Balken',(a*w*.48,s*d*.511,1.83),(a*w*.301,s*d*.511,g),.137)
   b.beam('Balken',(a*w*.51,s*d*.477,1.67),(a*w*.51,s*d*.22,g),.156)
  b.box('Balken',(a*w*.497,0,g-.064),(.26,d+.285,.266))
  b.box('Steg',(0,a*d*.513,g-.064),(w+.31,.211,.216))
  for j in range(10):
   hh=2.44*(1-abs(j-4.5)/5.)
   b.box('Steg',(w*(j-4.5)*.1,a*d*.5,g+hh*.5),(.508,.154,hh+.161),col=u(.62,.85))
  b.beam('Balken',(0,a*d*.525,g),(0,a*d*.525,g+2.35),.157)
  for sign in (-1,1):
   b.beam('Balken',(sign*w*.441,a*d*.525,g),(0,a*d*.525,g+1.12),.153)
   b.box('Balken',(sign*w*.397,a*d*.528,g+.21),(.13,.129,.57))
  b.ring('Kupfer',(0,a*d*.538,4.369),.379,.05,16,axis=vaxis)
  stern(b,'Gravur',v3(0,a*d*.538,4.369),.511)
  for j in (-1,1):
   cc=v3(j*1.46,a*d*.516,1.831)
   fenster(b,cc,.748,.267,1.048,a<0 and j<0)
 b.box('Balken',(0,d*.502,1.15),(1.41,.379,2.435))
 b.box('Steg',(0,d*.535,1.14),(1.14,.287,2.221),scale=1.03)
 for i in (-1,1):
  b.box("Eisen",(0,d*.569,1.527+i*.45),(1.17,.071,.089))
  for k in (-1,1):b.gem("Kupfer",(k*.461,d*.583,1.527+i*.45),.048,.043)
 b.ring("Messing",(.317,d*.589,1.203),.097,.021,12,axis=vaxis)
 for j in range(2):b.box("Quader",(0,d*.559+j*.38,.059-j*.126),(1.82+j*.37,.59,.22))
 dach(b,v3(0,0,g),w,d,2.36,m,off=.426)
 b.box('Ziegel',(-1.648,-.91,3.8),(.788,.735,3.019))
 for h0 in (5.18,5.36):b.box('Quader',(-1.648,-.91,h0),(.952,.864,.111))
 b.pole('Ruß',(-1.648,-.91,5.4),(-1.648,-.91,5.684),.283,n=8)
 laterne(b,v3(-.698,d*.64,2),.198)
 return b.emit()
def amboss(b,c):
 b.lathe("Rinde",c,[(.013,-.27),(.571,-.01),(.446,.086),(.377,.48),(.401,.569),(.392,.647),(.001,.647)],13)
 for k in (.176,.539):
  b.ring("Eisen",c+zup*k,.405,.032,17)
 # Anvil forged from a square sole, curving throat, face, heel and pointed horn
 b.box('Schmiedestahl',c+zup*.688,(.633,.473,.082))
 b.box('Eisen',c+zup*.747,(.49,.407,.071))
 b.lathe('Schmiedestahl',c,[(.281,.73),(.153,.826),(.197,.937),(.394,1.029)],8,sx=1.11,sy=.595)
 b.box('Schmiedestahl',c+zup*1.073,(.935,.336,.131))
 b.pole('Schmiedestahl',c+v3(.414,0,1.036),c+v3(.919,0,1.111),.143,.023,12)
 b.box('Glut',c+v3(-.089,.07,1.15),(.443,.068,.025),.2)
 b.beam('Balken',c+v3(-.137,-.047,1.179),c+v3(.226,.436,1.124),.041)
 b.box('Schmiedestahl',c+v3(-.137,-.047,1.214),(.257,.108,.134),-.65)
 lamp(c+zup*1.287,(1,.314,.087),.614,1.6)
def schmiede():
 b=Batch();c=floor(-7.49,53.79)
 def p(x,y,z):return c+v3(x,y,z)
 for k in (-1,1):
  for v in (-1,1):
   b.box('Granit',p(k*2.236,v*2.67,.14),(.616,.592,.537))
   b.box('Balken',p(k*2.236,v*2.67,1.82),(.271,.271,3.43))
   b.beam('Balken',p(k*2.236,v*2.67,2.174),p(k*1.305,v*2.67,3.26),.201)
   b.beam('Balken',p(k*2.236,v*2.67,2.174),p(k*2.236,v*1.522,3.26),.205)
   for h0 in (.469,2.167,2.947):
    b.box('Altmessing',p(k*2.236,v*2.67,h0),(.305,.31,.095))
  b.beam('Steg',p(k*2.236,2.86,3.32),p(k*2.236,-2.86,3.32),.288)
  b.beam('Balken',p(-2.39,k*2.67,3.38),p(2.39,k*2.67,3.38),.249)
  laterne(b,p(2.33,k*2.67,2.013),.212)
  lamp(p(2.52,k*2.67,2.013),power=3.34,r=4.48)
  b.pole('Eisen',p(2.33,k*2.67,2.013),p(2.33,k*2.67,3.3),.015)
 dach(b,p(0,0,3.48),4.61,5.51,2.42)
 for j in range(12):b.box('Steg',p(-2.26,(j-5.5)*.46,1.347),(.16,.439,2.785),col=u(.61,.898))
 for j in (0,1,2):
  b.box('Balken',p(-2.148,0,.42+1.32*j),(.23,5.53,.168))
 # Open horseshoe hearth in front of a massive chimney
 b.box('Ruß',p(-1.62,-.89,3.55),(1.056,1.31,7.44),scale=2.4)
 for j in range(5):b.box('Ziegel',p(-1.62,-.89,6.374+j*.247),(1.246+j*.032,1.464+j*.031,.164))
 b.box('Schiefer',p(-.556,-.89,.38),(1.86,2.295,.931))
 b.box('Ziegel',p(-.676,-.89,.832),(2.123,2.601,.228))
 b.box('Glut',p(-.633,-.87,.951),(1.61,1.682,.041))
 for v in (-1,1):
  b.box('Ziegel',p(-.943,-.89+v*.955,1.663),(1.196,.294,1.728))
  b.pole('Eisen',p(-.438,-.89+v*.878,.942),p(-.438,-.89+v*.878,2.864),.062)
 for j in range(4):b.box("Ruß",p(-.97-j*.05,-.89,2.267+j*.239),(1.651-j*.13,2.359-j*.26,.268))
 for j in range(65):
  b.box("Glut" if j%7==0 else "Pech",p(u(-1.17,.15),u(-1.604,-.106),u(.952,1.02)),(u(.136,.293),u(.13,.273),u(.088,.171)),u(0,pi))
 lamp(p(-.14,-.94,1.132),(1,.251,.04),11.27,5.1,.712)
 lamp(p(-.47,-.02,1.053),(1,.371,.06),3.7,3.4,.431)
 amboss(b,floor(-4.65,52.26))
 b.box('Steg',p(.21,1.822,1.056),(2.104,.882,.113))
 for x in (-.631,.967):
  for k in (-1,1):b.box('Balken',p(x,1.822+.334*k,.56),(.167,.157,1.173))
 for k in range(4):
  b.box('Schmiedestahl',p(k*.256-.53,1.724+u(-.14,.14),1.142),(.088,.644,.058),-.09)
  b.box('Messing',p(k*.256-.54,2.032,1.178),(.177,.055,.05),-.12)
 rad(b,p(1.13,2.566,.589),.594,.2)
 fass(b,p(2.48,1.716,.01));sache(b,p(2.42,.938,0))
 for j in range(3):kiste(b,p(-.31+j*.882,3.407,.033),a=.101*j)
 for j in range(10):
  x=np.sin(j*3.1)
  b.pole("Rinde",p(-2.79+x*.42,j*.047-.557,j*.118+.043),p(-2.74+x*.44,2.46,j*.118+.113),.163,.095,9)
 b.finish()
def zelt(x,z,a=0,w=4.,d=3.24,ht=3.65,farb=(.54,.169,.108)):
 b=Batch();c=floor(x,z);rot=rotate(a)
 def p(x,z,h0=0):return c+rot@v3(x,z,h0)
 def curve(t,i,v):return p(i*t*(w*.5+.197*sin(4*t)),v*(d*.5+.125*t),ht*(1-t**.724)+.278*t+.116*(v*v-1))
 for i in (-1,1):
  b.pole('Balken',p(0,i*d*.519,-.257),p(0,i*d*.519,ht+.35),.089,.052,n=8)
  b.gem('Messing',p(0,i*d*.519,ht+.438),.184,.077)
  b.beam('Steg',p(i*w*.497,-d*.538,.173),p(i*w*.497,d*.541,.178),.082)
  parts=10
  for k in range(parts):
   t=k/parts;t1=(k+1)/parts
   for j in range(8):
    v=j/4-1;v1=v+.25
    b.quad('Tuch',curve(t,i,v),curve(t,i,v1),curve(t1,i,v1),curve(t1,i,v),farb if j in [0,7] else (.914,.73,.407),1.62)
   b.quad('Leinen',curve(t,i,-1),curve(t1,i,-1),p(i*w*t1*.5,-d*.51,.054),p(i*w*t*.5,-d*.51,.054))
   b.quad('Tuch',curve(t,i,1),curve(t1,i,1),p(i*(t1*.48+.02)*w,d*.523,.037),p(i*(t*.48+.02)*w,d*.523,.037),farb)
   for sign in (1,-1):b.pole("Seil",curve(t,i,sign),curve(t1,i,sign),.029,n=5,cap=False)
  for j in range(3):
   q=p(i*(w/2+.781),d*.549*(j-1),.273)
   b.pole("Balken",q-zup*.94,q+zup*.117,.059)
   schnur(b,'Seil',curve(.19,i,j-1),q,.017,.114,8)
 b.beam('Steg',p(0,-d*.533,ht),p(0,d*.533,ht),.112)
 laterne(b,p(.038,d*.604,1.883),.179);lamp(p(.124,d*.681,1.826),power=3.43,r=4.24)
 b.finish()
def brunnen(b,c):
 b.lathe("Granit",c,[(1.133,-.37),(1.144,.083),(1.,.165),(.863,.2),(.876,.543),(.9,.606),(.919,.718),(.783,.75),(.743,.658),(.737,.267)],14)
 b.lathe("Lache",c,[(.001,.602),(.789,.602)],16)
 b.lathe("Schiefer",c,[(.24,.281),(.281,.829),(.294,.89),(.19,.982),(.136,1.132)],8)
 for k in range(7):
  a=k*pi*2/7
  b.box("Altmessing",c+v3(.89*cos(a),.89*sin(a),.436),(.098,.239,.524),a)
  b.gem("Gischt",c+v3(.935*cos(a),.935*sin(a),.434),.136,.056)
 b.gem("Gischt",c+zup*1.292,.32,.11)
 lamp(c+zup*1.47,(.15,.85,1.),2.9,3.54,wave=.021)
def rune(b,c,f=1):
 b.lathe("Quader",c,[(.91,-.6),(.84,.183),(.74,.246),(.556,.274),(.582,.374),(.443,.417),(.363,1.921),(.366,2.035),(.179,2.097)],7)
 for k in (.53,.59,1.71,1.78):b.ring("Kupfer",c+zup*k,.499-.056*k,.033,7)
 for sign in (-1,1):
  stern(b,'Gravur',c+zup*1.13+front*(sign*.441),.534)
 b.lathe("Altmessing",c+zup*2.091,[(.326,-.077),(.3,.112),(.177,.133)],7)
 b.gem("Gischt" if f else "Licht",c+zup*2.423,.411,.17)
 lamp(c+zup*2.846,(.32,.68,1.) if f else (1,.45,.138),2.96,4.62)
def hausglocke(b,c,r=.8):
 for s in (-1,1):
  p=c+side*s*r*1.471
  b.box("Granit",p+zup*.188,(.642,.664,.673))
  b.box("Balken",p+zup*1.539,(.288,.326,3.342))
  for j in (1,-1):b.beam("Steg",p+front*j*.68,p+zup*1.262,.16)
  b.box("Altmessing",p+zup*1.111,(.319,.342,.167))
 b.beam("Steg",c-side*(r*1.84)+zup*2.966,c+side*(r*1.84)+zup*2.966,.29)
 b.pole("Eisen",c+zup*2.914,c+zup*1.871,.065)
 glocke(b,c+zup*1.25,r,True)
 schnur(b,'Seil',c+zup*1.212,c+v3(.024,.68,.863),.033,.212)
 b.ring("Kupfer",c+v3(.024,.68,.826),.108,.027,14,axis=vaxis)
 dach(b,c+zup*3.13,3.04,.816,.636,off=.231)
def pfosten(b,x,z,ht=3.63,a=0,alt=0):
 c=floor(x,z);s=rotate(a)@side
 b.pole('Balken',c-zup*.32,c+zup*ht,.124,.082,n=9)
 b.box('Granit',c+zup*.146,(.468,.462,.621),a)
 b.gem('Messing',c+zup*(ht+.143),.316,.062)
 for hh in (ht-.253,ht-.384,.611,.472):
  b.ring("Altmessing",c+zup*hh,.115,.022,10)
 fahne(b,c+s*.799+zup*(ht-.346),1.35,ht*.652,a,alt)
def uebrige():
 # Palisade behind the starting camp. Leaves the initial boom free, including at maximum zoom.
 b=Batch()
 for j in range(51):
  a=.398+j*.0462
  x=cos(a)*13.77;z=53.785+sin(a)*13.017
  c=floor(x,z)
  ht=u(1.916,2.93)
  b.pole('Rinde',c-zup*.39,c+zup*ht,.31,.248,n=7,col=u(.44,.767))
  b.pole("Balken",c+zup*ht,c+zup*(ht+.466),.253,.008,n=7)
  if j>0:
   for q in (.626,1.715):b.beam("Balken",old+zup*q,c+zup*q,.18)
  old=c
 b.finish()
 b=Batch()
 brunnen(b,floor(4.84,53.42))
 rune(b,floor(7.36,48.37))
 hausglocke(b,floor(-7.42,48.16),.69)
 for x,z,d,a in [(-4.21,46.84,1,1),(4.28,46.84,-1,2),(-10,54,-1,1),(10.1,50,1,2),(-5.4,61.27,1,0),(6,60.9,-1,0)]:
  pfosten(b,x,z,4.16,a=pi if d<0 else 0,alt=a)
 # Narrow hanging cord from two posts over the trail
 for x,z in [(-3.62,48),(3.62,48),(-3.865,57.66),(3.928,58.14)]:
  laternenmast(b,x,z,0 if x<0 else pi,3.05)
 t=floor(-4.21,46.84,3.758);q=floor(4.28,46.84,3.758)
 schnur(b,'Seil',t,q,.022,.719,21)
 for j in (.264,.5,.736):
  a=t*(1-j)+q*j-zup*(4*j*(1-j)*.719+.277)
  laterne(b,a,.151);lamp(a,power=2.1,r=3.1)
 for sign in (-1,1):
  pos=floor(sign*2.438,46.34)
  b.lathe("Quader",pos,[(.52,-.213),(.526,.236),(.364,.317),(.266,.711),(.316,.782),(.403,.833)])
  b.lathe("Eisen",pos,[(.294,.835),(.56,1.106),(.534,1.144),(.421,1.103),(.293,.887)])
  b.ring("Altmessing",pos+zup*1.069,.541,.028,13)
  b.pole("Glut",pos+zup*.94,pos+zup*1.057,.417)
  lamp(pos+zup*1.147,power=7.8,r=5,f=.517)
 feuer(b,floor(5.314,57.796),.743)
 for s in (-1,1):
  b.pole("Rinde",floor(4.04,57.811+s*1.47,.212),floor(6.6,57.713+s*1.47,.211),.229,.234,11)
 for x,z in [(8.639,54.2),(9.05,55.05),(-3.842,59.63),(-4.52,59.48),(-5.14,59.012),(5.38,50.431)]:
  fass(b,floor(x,z),u(.32,.43),u(.61,1.083))
 for x,z in [(-3.83,55.51),(-4.41,47.79),(3.451,50.712),(2.461,56.082),(-3.453,59.712)]:sache(b,floor(x,z))
 for x,z in [(8.24,56.),(-6.991,45.55),(-4.913,60.36),(4.831,60.791),(-8.957,46.573)]:kiste(b,floor(x,z),a=u(-.346,.374))
 for j in range(3):
  b.box('Steg',floor(9.378,53.771,.653+j*.29),(.491,1.904,.111))
 b.finish()
 # Visible prop disappears only with its hand-off.
 b=Batch()
 c=floor(1.82,55.25)
 b.lathe("Leder",c,[(.03,-.019),(.392,.057),(.321,.439),(.211,.52),(.247,.59)],11,sy=.79)
 b.ring("Messing",c+zup*.483,.252,.029,12)
 for v in (-1,1):b.box('Kupfer',c+v3(.146*v,0,.256),(.054,.467,.459))
 b.gem('Spur',c+zup*.57,.117,.086)
 prefab(b.emit(),(0,0,0),label="Jägertasche",kind=8,key=5)
def errichten():
 R.seed(3390)
 schmiede()
 uebrige()
 haus=huette()
 for k,(x,z,a) in enumerate([(13.71,58.774,pi*.582),(-10.2,62.49,-2.496),(9.811,63.31,2.616)]):
  prefab(haus,floor(x,z,-.11),a,1,'Pilgerhaus')
  lamp(floor(x,z,2.)+rotate(a)@v3(-.698,3.194,0),power=4.46,r=4.89)
 zelt(-4.54,64.56,-2.769,w=3.56)
 zelt(4.188,64.47,2.844,w=3.28,farb=(.113,.294,.418))
 alltag.errichten()
