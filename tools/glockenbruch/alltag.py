"""Alltag: Schmiedehof, Erzmarkt und Wegmarken. Kleine Gruppen am Boden verankert, je Material zu einem Mesh gebündelt."""
from schmuck import *
farben=[(.54,.169,.108),(.113,.294,.418),(.914,.73,.407),(.12,.32,.2)]
def ry(f):
 c,s=cos(f),sin(f)
 return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def lappen(b,m,a,c,d,e,col=1):
 # Stoff ist beidseitig sichtbar: Ecken oben links, oben rechts, unten rechts, unten links.
 b.quad(m,a,c,d,e,col);b.quad(m,e,d,c,a,col)
class Platz:
 # Lokaler Rahmen (Ost, Süd, oben). Der Boden ist der tiefste Punkt der Fläche: nichts schwebt, Hänge schlucken Füße.
 def __init__(s,b,x,z,a=0,r=1.):
  s.b,s.a,s.rot=b,a,rotate(a)
  s.o=v3(x,z,min(h(x+i*r,z+j*r) for i in (-1,0,1) for j in (-1,0,1))-.02)
 def p(s,x,y,up=0):return s.o+s.rot@v3(x,y,up)
 def box(s,m,x,y,up,sx,sy,sz,w=0,col=1,rot=None):s.b.box(m,s.p(x,y,up),(sx,sy,sz),s.a+w,col,rot=rot)
 def beam(s,m,a,c,w,d=None,col=1):s.b.beam(m,s.p(*a),s.p(*c),w,d,col)
 def pole(s,m,a,c,r1,r2=None,n=7,col=1):s.b.pole(m,s.p(*a),s.p(*c),r1,r2,n,col)
def entlang(i,t,off):
 # Punkt am Weg (von,nach) bei t, seitlich versetzt. Drehung: lokal +y zeigt zur Wegachse, bei off=0 entlang des Wegs.
 r=next(k for k in roads if (k['from'],k['to'])==i)
 p,q=zones[r['from']],zones[r['to']]
 dx,dz=q['x']-p['x'],q['z']-p['z'];l=hypot(dx,dz);dx/=l;dz/=l
 s=(off>0)-(off<0)
 tx,tz=(dx,dz) if s==0 else (dz*s,-dx*s)
 return p['x']+(q['x']-p['x'])*t-dz*off,p['z']+(q['z']-p['z'])*t+dx*off,atan2(-tx,tz)
def topf(P,x,y,r=1.,m='Eisen',lieg=0,up=0):
 # Bauchiger Kessel mit Henkelring; liegend ist er umgekippt.
 pr=[(.001,0),(.11*r,0),(.165*r,.08*r),(.175*r,.19*r),(.15*r,.25*r),(.13*r,.235*r),(.09*r,.2*r),(.001,.2*r)]
 if lieg:
  M=P.rot@ry(pi/2)
  P.b.lathe(m,P.p(x,y,.175*r+up)-M@v3(0,0,.12*r),pr,10,rot=M)
 else:
  P.b.lathe(m,P.p(x,y,up),pr,10)
  P.b.ring(m,P.p(x,y,up+.26*r),.15*r,.011,10,axis=P.rot@vaxis)
def seil(P,x,y,r=.3):
 # Aufgeschossenes Seil mit losem Ende.
 for j in range(4):P.b.ring('Seil',P.p(x,y,.04+.052*j),r+u(-.012,.012),.03,10,u(.7,1))
 schnur(P.b,'Seil',P.p(x+r,y,.17),P.p(x+r+.55,y+.22,.03),.014,.05,6)
def holzstapel(P):
 # Scheite zwischen vier Pflöcken, ungleich lang gelegt; Hackklotz mit steckendem Beil.
 for i in (-1,1):
  for j in (-1,1):P.pole('Balken',(i*.84,j*.55,-.2),(i*.84+u(-.03,.03),j*.55,.95),.045,.035)
 for j in range(4):
  n=5-j%2
  for i in range(n):
   y=(i-(n-1)/2)*.205;z=.1+j*.175
   P.pole('Rinde',(-.76+u(-.06,.06),y,z),(.76+u(-.06,.06),y,z),u(.085,.1),u(.08,.1),6,u(.45,.95))
 P.b.lathe('Rinde',P.p(1.35,.25),[(.001,0),(.23,0),(.25,.2),(.24,.42),(.001,.42)],9)
 P.box('Schmiedestahl',1.32,.25,.4,.15,.045,.1,.2)
 P.pole('Balken',(1.37,.25,.42),(1.72,.31,.86),.022,.018)
 for k in range(7):P.box('Steg',u(.6,1.9),u(-.4,.9),.012,u(.05,.14),u(.03,.05),.02,u(0,pi),u(.6,1))
def werkbank(P):
 # Schwere Bank mit Schraubstock; die Werkzeuge liegen dort, wo die Hand sie zuletzt ließ.
 for i in (-1,1):
  for j in (-1,1):P.box('Balken',i*.85,j*.27,.45,.11,.11,.9)
  P.box('Balken',i*.85,0,.25,.08,.5,.07)
 P.box('Balken',0,-.27,.25,1.7,.07,.07)
 P.box('Steg',0,0,.45,1.75,.62,.04)
 sache(P.b,P.p(-.5,0),.22,.36)
 topf(P,.45,0,.5,'Eisen',0,.47)
 for k in (-1,0,1):P.box('Steg',0,k*.235,.93,1.95,.225,.07,u(-.012,.012),u(.7,1))
 P.box('Balken',0,.31,.84,1.9,.05,.14)
 P.box('Ruß',-.55,-.05,.9675,.45,.36,.005,.2)
 P.box('Schmiedestahl',.8,.28,1.045,.15,.2,.16)
 P.box('Eisen',.8,.41,1.03,.13,.05,.11)
 P.pole('Eisen',(.8,.43,1.03),(.8,.65,1.03),.014,.014,6)
 P.beam('Eisen',(.68,.65,1.03),(.92,.65,1.03),.02)
 for i in (-1,1):P.b.gem('Eisen',P.p(.8+i*.12,.65,1.03),.025,.025)
 P.beam('Balken',(-.1,.1,.995),(-.45,.18,.995),.035)
 P.box('Schmiedestahl',-.5,.185,.995,.06,.13,.06,.2)
 P.beam('Eisen',(.05,-.02,.975),(.55,-.12,.975),.022)
 P.beam('Eisen',(.05,-.12,.975),(.55,-.02,.975),.022)
 P.b.gem('Messing',P.p(.3,-.07,.99),.012,.02)
 P.beam('Schmiedestahl',(.15,.18,.975),(.55,.22,.975),.03,.012)
 P.beam('Balken',(.55,.22,.975),(.7,.23,.975),.04)
def werkzeugwand(P):
 # Hängewand mit Schrägstreben: Hämmer, Zangen, Raspel, Kette und Lederschürze an Eisenhaken. Vorderseite = lokal +x.
 for y in (-.95,.95):
  P.pole('Balken',(0,y,-.25),(0,y,1.95),.065,.055)
  P.beam('Balken',(0,y,1.3),(-.75,y,-.05),.07)
 for z in (1.0,1.28,1.56,1.84):P.box('Steg',-.055,0,z,.04,1.9,.2,0,u(.6,.95))
 for y in (-.8,-.55,-.3,-.05,.2,.38,.68):P.pole('Eisen',(0,y,1.78),(.1,y,1.78),.012,.012,5)
 for y,l in ((-.8,.62),(-.55,.5)):
  P.pole('Balken',(.1,y,1.76),(.1,y,1.76-l),.022,.017)
  P.box('Schmiedestahl',.1,y,1.77,.06,.17,.055)
 for y,l in ((-.3,.75),(-.05,.55)):
  for s in (-1,1):P.beam('Eisen',(.1,y+s*.012,1.76),(.12,y+s*.07,1.76-l),.022,.014)
  P.b.gem('Messing',P.p(.1,y,1.7),.02,.02)
 P.beam('Schmiedestahl',(.1,.2,1.75),(.1,.2,1.2),.035,.012)
 P.pole('Balken',(.1,.2,1.2),(.1,.2,1.05),.02,.02)
 schnur(P.b,'Eisen',P.p(.1,.38,1.76),P.p(.1,.38,1.1),.011,0,8)
 P.b.ring('Eisen',P.p(.1,.38,1.08),.04,.01,8,axis=frame(P.rot@v3(1,0,0)))
 q=P.p
 lappen(P.b,'Leder',q(.09,.45,1.74),q(.09,.91,1.74),q(.15,.93,1.35),q(.15,.43,1.35),.9)
 lappen(P.b,'Leder',q(.15,.43,1.35),q(.15,.93,1.35),q(.1,.9,.9),q(.11,.46,.88),.75)
def becken(P):
 # Löschtrog aus Bohlen mit Eisenreifen auf zwei Schwellen, Eimer davor.
 for i in (-1,1):P.box('Balken',i*.4,0,.06,.14,.85,.12)
 P.box('Steg',0,0,.15,1.2,.6,.06)
 for i in (-1,1):
  P.box('Steg',0,i*.3,.39,1.2,.06,.42,0,u(.6,.9))
  P.box('Steg',i*.6,0,.39,.06,.6,.42,0,u(.6,.9))
  for j in (-1,1):P.box('Eisen',j*.3,i*.325,.39,.04,.05,.44)
 P.box('Lache',0,0,.52,1.1,.5,.02)
 c=P.p(0,.85)
 P.b.lathe('Steg',c,[(.001,0),(.15,0),(.2,.3),(.18,.3),(.14,.04),(.001,.04)],10)
 for k,r in ((.1,.17),(.24,.19)):P.b.ring('Eisen',c+zup*k,r,.01,10)
def handelstisch(P):
 # Bocktisch mit Balkenwaage, Gewichten und Schieferproben; Kisten daneben.
 for i in (-1,1):
  for j in (-1,1):P.beam('Balken',(i*.6,j*.3,-.05),(i*.52,0,.86),.07)
  P.beam('Steg',(i*.57,-.185,.3),(i*.57,.185,.3),.05)
 P.beam('Steg',(-.57,-.185,.3),(.57,-.185,.3),.04)
 for k in (-1,1):P.box('Steg',0,k*.155,.885,1.5,.3,.05,0,u(.65,.95))
 P.pole('Eisen',(.1,0,.91),(.1,0,1.4),.02,.015)
 P.beam('Eisen',(-.25,0,1.44),(.45,0,1.36),.02,.014)
 for ex,ez,pz in ((-.25,1.44,1.06),(.45,1.36,.98)):
  P.b.lathe('Messing',P.p(ex,0,pz),[(.001,0),(.09,0),(.13,.03),(.12,.034),(.001,.01)],10)
  for s in (-1,1):P.beam('Faden',(ex,0,ez-.02),(ex,s*.11,pz+.03),.008)
 P.b.gem('Rost',P.p(.45,0,1.025),.04,.06,5)
 P.b.gem('Rost',P.p(.5,.03,1.015),.03,.045,5)
 for s in (-1,1):P.pole('Eisen',(-.25+s*.03,.02,1.09),(-.25+s*.03,.02,1.13),.025,.02,6)
 for k in range(3):
  P.pole('Eisen',(.5+.1*k,-.15,.91),(.5+.1*k,-.15,.95+.01*k),.03,.025,6)
  P.box('Schiefer',-.5,-.12,.92+.02*k,.26,.18,.02,u(-.3,.3),u(.7,1))
 P.box('Kalk',.4,.2,.915,.1,.04,.01,.3)
 kiste(P.b,P.p(1.3,.15),(.87,.684,.654),P.a+.2)
 kiste(P.b,P.p(1.28,.14,.654),(.62,.5,.46),P.a-.15)
def sack(P,x,y,up,r,l,w,col=1):
 # Liegender Sack, Länge entlang x, oben flachgedrückt, an beiden Enden verschnürt.
 M=P.rot@rotate(w)@ry(pi/2)
 c=P.p(x,y,up)-M@v3(0,0,l*.5)
 P.b.lathe('Leinen',c,[(.001,0),(.55*r,.01*l),(r,.12*l),(1.04*r,.4*l),(r,.7*l),(.8*r,.9*l),(.4*r,.97*l),(.001,l)],9,col,rot=M,sx=.85)
 for e,k in ((.12,.92),(.88,.8)):P.b.ring('Seil',c+M@v3(0,0,e*l),k*r,.014,8,axis=M)
def erzlager(P):
 # Sackstapel 3-2-1 zwischen Pflöcken; ein aufgerissener Sack hat Erz verschüttet.
 for x in (-.3,.3):
  for y in (-.85,.85):P.pole('Balken',(x,y,-.2),(x+u(-.02,.02),y,.6),.04,.032)
 for n,up in ((3,.18),(2,.48),(1,.78)):
  for i in range(n):sack(P,u(-.07,.07),(i-(n-1)/2)*.43,up,u(.2,.225),u(.74,.86),u(-.12,.12),u(.65,1))
 sache(P.b,P.p(1.55,.1),.3,.5)
 P.b.gem('Rost',P.p(1.9,.2,.07),.1,.19,6)
 for k in range(10):
  w=u(0,2*pi);d=u(.15,.55)
  P.b.gem('Rost' if k%3 else 'Schmiedestahl',P.p(1.75+cos(w)*d,.15+sin(w)*d*.8,.025),u(.025,.045),u(.04,.07),5)
def karre(P):
 # Geparkte Schieferkarre: Deichseln im Dreck, Ladung geschichtet, Platten lehnen an der Rückwand.
 rr=.52
 for s in (-1,1):
  rad(P.b,P.p(-.1,s*.62,rr),rr,P.a)
  P.beam('Balken',(-.95,s*.38,.58),(1.1,s*.38,.58),.09)
  P.beam('Balken',(1.1,s*.38,.58),(2.35,s*.38,.07),.08)
  P.box('Steg',0,s*.5,.845,1.7,.06,.3,0,u(.6,.9))
 P.beam('Eisen',(-.1,-.72,rr),(-.1,.72,rr),.06)
 P.beam('Balken',(2.2,-.38,.12),(2.2,.38,.12),.07)
 P.box('Steg',0,0,.66,1.7,1.0,.07)
 P.box('Steg',-.82,0,.845,.06,1.0,.3,0,.8)
 for k in range(6):P.box('Schiefer',u(-.05,.05),u(-.03,.03),.73+.05*k,u(1.0,1.2),u(.62,.8),.05,u(-.07,.07),u(.6,.95))
 for k in range(3):P.beam('Schiefer',(-1.4,-.45+.45*k,.03),(-.9,-.45+.45*k,.93),.42,.045,u(.6,.95))
 P.b.box('Balken',P.p(-.55,.62,.06),(.25,.1,.1),col=.8,rot=P.rot@ry(-.45))
 for k in range(8):P.box('Schiefer',u(-1.3,1.8),(1 if k%2 else -1)*u(.9,1.6),.008,u(.05,.14),u(.04,.09),.012,u(0,pi),u(.5,.9))
def gebetspfosten(P):
 # Drei schiefe Pfosten auf einem Steinhaufen, Fahnen verschieden zerrissen, dazwischen Gebetsfetzen; vorn Schale mit Kerzenstumpf.
 P.b.lathe('Quader',P.p(0,0),[(1.0,-.1),(.85,.12),(.5,.28),(.001,.34)],8)
 for k in range(9):
  w=k*2*pi/9+u(-.2,.2);d=u(.7,.95)
  P.box('Quader',cos(w)*d,sin(w)*d,.12,u(.35,.55),u(.3,.45),u(.22,.3),w+u(-.4,.4),u(.6,1))
 oben=[]
 for x,y,ht,lean,w,l,alt in ((-.5,.1,3.3,.06,.9,1.7,1),(.35,-.25,2.55,-.1,.7,1.2,2),(.1,.5,2.9,.04,.8,1.5,0)):
  t=(x+lean*ht,y,ht);oben.append(t)
  P.pole('Balken',(x,y,-.3),t,.11,.07)
  fahne(P.b,P.p(t[0]+.627*w,t[1]+.04,t[2]-.06),w,l,P.a,alt,1)
 s=P.rot@side*.07
 for n,(i,j,sag) in enumerate(((0,2,.5),(2,1,.4))):
  p=P.p(oben[i][0],oben[i][1],oben[i][2]-.35);q=P.p(oben[j][0],oben[j][1],oben[j][2]-.35)
  schnur(P.b,'Seil',p,q,.012,sag,10)
  for k in range(1,7):
   t=k/7;m=p*(1-t)+q*t-zup*(4*t*(1-t)*sag)
   lappen(P.b,'Tuch',m-s,m+s,m+s*.7-zup*u(.25,.45),m-s*.6-zup*u(.15,.35),farben[(k+n)%4])
 P.b.lathe('Schiefer',P.p(1.2,.5),[(.001,0),(.1,0),(.17,.07),(.15,.075),(.001,.03)],9)
 for k in range(3):P.b.gem('Messing',P.p(1.2+u(-.05,.05),.5+u(-.05,.05),.05),.012,.03,5)
 P.pole('Kalk',(.95,.6,0),(.95,.6,.09),.022,.02,6)
 P.b.gem('Licht',P.p(.95,.6,.115),.035,.015,5)
def unterstand(P):
 # Offener Rastplatz: Trockenmauer im Rücken, schiefes Pultdach, Pritsche, Strohlager, kalte Feuerstelle mit Dreibein. Offen = lokal +y.
 for k in range(5):
  x=-1.9;l=(k%2)*.4 or u(.8,1.3)
  while x<1.85:
   l=min(l,1.9-x);P.box('Quader',x+l/2,-1.35,.15+k*.29,l-.03,.5,.28,u(-.03,.03),u(.6,1));x+=l;l=u(.8,1.3)
 for z in (1.62,1.95,2.28):P.box('Balken',0,-1.4,z,3.7,.1,.34,0,u(.6,.9))
 for k in range(3):
  for y in (-.95,-.1):P.box('Quader',-1.85,y+u(-.05,.05),.15+k*.29,.5,u(.8,.95),.28,u(-.05,.05),u(.6,1))
 for x in (-1.7,1.7):P.pole('Balken',(x,.95,-.3),(x,.95,1.9),.1,.085)
 P.beam('Balken',(-1.95,.95,1.9),(1.95,.95,1.9),.14)
 for x in (-1.5,-.75,0,.75,1.5):P.beam('Balken',(x,-1.5,2.52),(x,1.3,1.84),.1)
 P.b.quad('Dach',P.p(-2.1,-1.6,2.65),P.p(2.1,-1.6,2.65),P.p(2.1,1.45,1.92),P.p(-2.1,1.45,1.92),1,1.88)
 P.b.quad('Balken',P.p(-2.1,-1.6,2.43),P.p(-2.1,1.45,1.7),P.p(2.1,1.45,1.7),P.p(2.1,-1.6,2.43),.8,1.7)
 P.beam('Balken',(-2.1,1.45,1.88),(2.1,1.45,1.88),.12)
 P.box('Steg',-.6,-1.05,.5,1.9,.4,.07,0,.8)
 for x in (-1.4,.2):P.box('Quader',x,-1.05,.23,.4,.38,.46,u(-.1,.1))
 P.pole('Karmin',(-1.3,-1.05,.62),(-.8,-1.05,.62),.09,.09,8)
 P.b.lathe('Ziegel',P.p(-.2,-1.05,.535),[(.001,0),(.12,0),(.17,.18),(.12,.3),(.08,.36),(.09,.42)],8)
 for k in range(9):P.box('Getreide',u(.3,1.5),u(-1.1,-.15),.02+.012*(k%3),u(.6,.95),.05,.025,u(-.5,.5),u(.7,1))
 for k in range(9):
  w=k*2*pi/9
  P.box('Quader',cos(w)*.45,2.2+sin(w)*.45,.07,.24,.17,.15,w+pi/2,u(.6,1))
 P.pole('Pech',(0,2.2,0),(0,2.2,.045),.34,.34,12)
 for w in (.5,2.6,4.3):P.pole('Pech',(cos(w)*.05,2.2+sin(w)*.05,.1),(cos(w)*.5,2.2+sin(w)*.5,.07),.065,.05,6)
 for w in (.9,3.0,5.1):P.pole('Balken',(cos(w)*.75,2.2+sin(w)*.75,-.1),(0,2.2,1.5),.04,.032,6)
 schnur(P.b,'Eisen',P.p(0,2.2,1.5),P.p(0,2.2,.8),.011,0,6)
 topf(P,0,2.2,1.4,'Eisen',0,.45)
def bogenstumpf(P):
 # Rest eines uralten Bogens über dem Weg: ein Pfeiler trägt noch vier Wölbsteine, der andere ist Stumpf, der Schlussstein liegt im Gras.
 def pfeiler(x,ht,n):
  q=ht/n
  for k in range(n):P.box('Granit' if k==0 else 'Quader',x+u(-.03,.03),u(-.03,.03),q*(k+.5),1.0+u(-.05,.05)+(.12 if k==0 else 0),.9+u(-.04,.04),q*.97,u(-.05,.05),u(.65,1))
 pfeiler(-1.9,3.0,8);pfeiler(1.9,1.4,4)
 P.b.box('Quader',P.p(1.9,0,1.55),(.7,.6,.28),col=.8,rot=P.rot@rotate(.4)@ry(.25))
 for k in range(4):
  t=pi-.14-.28*k
  P.b.box('Quader',P.p(1.65*cos(t),0,3.0+1.65*sin(t)),(.5,.9,.48),col=u(.7,1),rot=P.rot@ry(-t))
 for x,y,t in ((2.6,.8,.5),(-2.7,-1.4,2.2),(2.3,-1.3,4.0)):
  P.b.box('Quader',P.p(x,y,.3),(.5,.9,.48),col=u(.6,.9),rot=P.rot@rotate(t)@ry(u(.15,.4)))
 P.b.box('Granit',P.p(-3.1,.9,.28),(1.7,.7,.5),col=.85,rot=P.rot@rotate(.3)@ry(.08))
 P.b.gem('Immergrün',P.p(1.9,0,1.42),.06,.5,7)
 for k in range(6):P.b.gem('Immergrün',P.p((1.9 if k%2 else -1.9)+u(-.5,.5),u(-.5,.5),.05),.1,u(.15,.25),6)
 stern(P.b,'Gravur',P.p(-1.9,.47,1.5),.3,rot=P.rot@vaxis)
def steinmann(P,fetzen=0):
 # Wegmarke aus vier Schieferplatten, jede zweite mit Stoffetzen an einem Stock.
 z=0
 for a,b,c in ((.56,.42,.13),(.42,.34,.11),(.3,.25,.1),(.18,.16,.09)):
  P.box('Schiefer',u(-.04,.04),u(-.04,.04),z+c/2,a,b,c,u(-.6,.6),u(.65,1));z+=c*.85
 if fetzen:
  P.pole('Balken',(.1,0,.2),(.14,0,1.15),.025,.018,5)
  a=P.p(.14,0,1.12);s=P.rot@side
  lappen(P.b,'Tuch',a,a+s*.3-zup*.05,a+s*.24-zup*.3,a-zup*.25,farben[int(abs(a[0]))%4])
def errichten():
 # Eigener Zufall: R und rng der übrigen Weltteile bleiben unberührt.
 zustand=R.getstate(),rng.bit_generator.state
 R.seed(4207);rng.bit_generator.state=np.random.default_rng(4207).bit_generator.state
 try:
  b=Batch()
  ort=lambda x,z,a=0,r=1.:Platz(b,x,z,a,r)
  # Schmiedehof nördlich der Glocke, Bank mit dem Rücken zur Hängewand
  werkzeugwand(ort(-8.3,43.3,pi/2,1.1))
  werkbank(ort(-8.3,44.1,0,.9))
  becken(ort(-6.3,44.4,0,.7))
  holzstapel(ort(-10.2,45.2,pi/2,1.))
  for x,z,r,m,l in ((-9.,45.4,1.,'Eisen',0),(-8.65,45.7,.7,'Kupfer',0),(-8.2,45.8,.7,'Eisen',1)):topf(ort(x,z,0,.3),0,0,r,m,l)
  seil(ort(-7.45,45.5,0,.5),0,0)
  b.finish()
  # Erzmarkt nordöstlich der Rune
  b=Batch()
  handelstisch(ort(6.2,43.9,.1,.9))
  erzlager(ort(8.9,43.4,-.1,.8))
  karre(ort(10.3,46.1,pi+.35,1.4))
  b.finish()
  # Fernmarken an den neuen Wegen
  b=Batch()
  x,z,a=entlang((15,22),.42,3.);gebetspfosten(ort(x,z,a,1.5))
  b.finish()
  b=Batch()
  x,z,a=entlang((7,21),.3,-4.);unterstand(ort(x,z,a,2.))
  b.finish()
  b=Batch()
  x,z,a=entlang((16,26),.5,0);bogenstumpf(ort(x,z,a,1.6))
  b.finish()
  b=Batch()
  for i,ts in (((15,22),(.2,.31,.58,.72)),((16,26),(.2,.34,.66,.8)),((7,21),(.5,.68,.85))):
   for k,t in enumerate(ts):
    x,z,a=entlang(i,t,2.4*(-1)**k);steinmann(ort(x,z,a,.4),k%2)
  b.finish()
 finally:
  R.setstate(zustand[0]);rng.bit_generator.state=zustand[1]
