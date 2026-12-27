"""Gebrauch und Alter für die Hafenstadt (O33): offenes Fenster, Blendfenster, Maueranker, Schuppen, Netze, Körbe, Laub, Pfützen, Karrenspuren, Wandflecken.
Wandflecken (spur_*) liegen auf der Fläche y=0 auf, Außenseite -y. blender -b -P spurteile.py -- [Namen oder Anfang*]"""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from stadtteile import *
import stadtteile,spurenatlas
_alt=set(TEILE)
def auf(b,n,a0,b0,w,h,y=0.,ton=(1,1,1),nx=4,nz=4,flach=0,dreh=0.,z=None):
    """Feld n des Spurenatlas an der Wand (flach=0) oder am Boden (flach=1); a0,b0 linke untere Ecke."""
    k=1 if b.lod==2 else 1 if flach and b.lod else (nx if b.lod==0 else max(1,nx//2));l=1 if b.lod==2 or flach and b.lod else (nz if b.lod==0 else max(1,nz//2));v=[];t=[]
    for j in range(l+1):
        for i in range(k+1):
            p,q=i/k,j/l;cx,cy=a0+w/2,b0+h/2;dx,dy=(p-.5)*w,(q-.5)*h;c,s=math.cos(dreh),math.sin(dreh);dx,dy=dx*c-dy*s,dx*s+dy*c;v.append((cx+dx,y,cy+dy) if not flach else(cx+dx,cy+dy,y if z is None else z(cx+dx,cy+dy)));t.append(spurenatlas.uv(n,p,q))
    f=[[j*(k+1)+i,j*(k+1)+i+1,(j+1)*(k+1)+i+1,(j+1)*(k+1)+i] for j in range(l) for i in range(k)];b.netz(v,f,[[t[i] for i in q] for q in f],'spur',ton)
LT=40/26
for n in('ziegel_a','ziegel_b','putz_a','putz_b'):
    @teil('spur_'+n,'wandfleck',(LT,.02,LT),dict(),text=('ausgebesserte Ziegel; z in Schritten von 4/13 m, x von 0,25 m setzen, dann stimmt der Verband' if n[0]=='z' else 'Rest von altem Kalkputz')+'; Ursprung links unten auf der Wandfläche')
    def _(b,n=n):auf(b,n,0,0,LT,LT,-.011)
@teil('spur_wandbild','wandfleck',(3.2,.02,3.2),dict(lehm=2),text='verblasstes Zunftbild der Fischer auf Putz, ohne Schrift; Ursprung unten Mitte auf der Wandfläche')
def _(b):auf(b,'wandbild',-1.6,0,3.2,3.2,-.013,nx=8,nz=8)
@teil('fenster_offen','fenster',(.9,1.0,1.2),dict(balken=1,glas=2,eisen=1,tuch=1),text='wie fenster, Flügel nach innen aufgeschlagen, Leinenvorhang weht heraus',passt='oeffnung 0,90 × 1,20')
def _(b):
    for z in(.05,1.14):b.balken((-.435,-.02,z),(.435,-.02,z),.13,.08,n=2,krumm=0,enden=(0,0))
    for x in(-.395,.395):b.balken((x,-.02,.05),(x,-.02,1.14),.078,.125,oben=(0,-1,0),n=2,krumm=0,enden=(0,0))
    M=b.M
    for s,w in((-1,68),(1,-97)):
        b.M=M@Matrix.Translation((s*.365,.05,0))@Matrix.Rotation(math.radians(w),4,'Z');fluegel(b,*((0,.347) if s<0 else(-.347,0)),.085,1.11)
    b.M=M;b.balken((-.56,-.17,-.02),(.56,-.17,-.02),.17,.055,'balken',n=4,krumm=.006);b.balken((-.48,.15,.0),(.48,.15,.0),.20,.04,'diele',n=2,krumm=0);b.rohr([(-.36,.09,1.07),(.36,.09,1.07)],.008,'eisen',5)
    raus=lambda c:-.30*math.sin(min(1,c*1.05)*PI*.62)**1.5
    for um in(0,1):b.flaeche(lambda a,c:(-.35+(.30+.10*c)*a+.05*c,.085+raus(c)+.025*math.sin(a*17+c*3)*(.4+.6*c)-(.004 if um else 0),1.07-.90*c+.10*c*c+.03*math.sin(a*8)*c),12,10,'leinen',lambda a,c:(a*.5,.02+c*.45),(1.18,1.14,1.02),bool(um)==False)
    b.kasten_koll((0,-.02,.03),(.9,.1,.1))
@teil('blendfenster','wandfleck',(1.2,.2,1.6),dict(stein=4,ziegel=2),text='zugemauertes Fenster mit Sandsteinrahmen, liegt auf der Wand auf; Ursprung Mitte Unterkante')
def _(b):o=(-.45,.45,0.12,1.32);einfassung(b,o,y=.0);wand(b,o[0]-.02,o[1]+.02,o[2]-.02,o[3]+.02,-.012,-1,'ziegel',(.70,.72,.74))
@teil('maueranker','wandfleck',(.45,.06,.8),dict(eisen=1),text='geschmiedeter Maueranker, Stab mit gespaltenen Enden; Ursprung Mitte auf der Wandfläche, auf Höhe der Decke setzen')
def _(b):
    for s in(-1,1): # Stab mit gespaltenen, eingerollten Enden, kein Buchstabe
        b.rohr([(0,-.03,0),(0,-.034,s*.17),(0,-.03,s*.30)],.021,'eisen',6,(.8,.7,.62))
        for v in(-1,1):b.rohr([(v*(.004+.085*math.sin(t*.9)),-.03,s*(.29+.10*math.sin(t*.55)-.035*max(0,t-1.8))) for t in np.linspace(0,3.0,8)],lambda q:.017-.009*q,'eisen',6,(.8,.7,.62))
    b.balken((-.085,-.032,0),(.085,-.032,0),.045,.03,'eisen',n=1,krumm=0);b.kugel((0,-.055,0),.034,'eisen',8,.7)
@teil('schuppen','anbau',(4.3,2.3,3.4),dict(balken=5,bretter=18),text='Bretterschuppen mit Pultdach, lehnt an einer freien Mauer (Rückseite y=0); steht auf z=0')
def _(b):
    T=1.95;dz=lambda y:3.15+(.95/T)*y # Dachunterkante über y=-T..0
    for x in(.08,1.45,2.55,3.92):b.balken((x,-T,0),(x,-T,dz(-T)),.13,.13,oben=(0,-1,0),n=4,krumm=.015)
    for x in(.08,3.92):b.balken((x,-.10,0),(x,-.10,dz(-.10)),.12,.12,oben=(0,-1,0),n=3,krumm=.01);b.balken((x,-T-.32,dz(-T-.32)+.05),(x,0,dz(0)+.05),.10,.13,n=3,krumm=.01)
    for x in(1.45,2.55):b.balken((x,-T-.32,dz(-T-.32)+.05),(x,0,dz(0)+.05),.10,.13,n=3,krumm=.01,ab=2)
    b.balken((-.05,-T,dz(-T)-.05),(4.05,-T,dz(-T)-.05),.14,.13,n=6,krumm=.02)
    def bretter(x0,x1,z1,ab=0):
        x=x0
        while x<x1-.03:w=min(b.U(.17,.26),x1-x);w=x1-x if x1-x-w<.07 else w;b.balken((x+w/2,-T-.075-b.U(0,.012),b.U(.03,.10)),(x+w/2+b.U(-.01,.01),-T-.075,z1),w-.008,.026,'moos' if b.r.random()<.35 else 'brett',oben=(0,-1,0),n=4,krumm=.006,ton=b.U(.70,1.06));x+=w
    bretter(0,1.40,dz(-T)-.02);bretter(2.60,4.0,dz(-T)-.02)
    for s in(0,1): # Seitenwände
        y=-T
        while y<-.02:w=min(b.U(.18,.26),-y);x=-.0 if not s else 4.0;b.balken((x,y+w/2,b.U(.03,.10)),(x,y+w/2,dz(y)+.02),w-.008,.026,'brett',oben=(-1 if not s else 1,0,0),n=4,krumm=.006,ton=b.U(.70,1.04));y+=w
    b.tafel([(1.5,-.05,0),(2.5,-.05,0),(2.5,-.05,2.3),(1.5,-.05,2.3)],'kohle')
    M=b.M;b.M=M@Matrix.Translation((1.50,-T-.05,0))@Matrix.Rotation(math.radians(-38),4,'Z') # Tor steht offen
    for i in range(5):b.balken((.10+.20*i,0,.06),(.10+.20*i,0,2.02),.192,.03,'brett',oben=(0,-1,0),n=3,krumm=.004,ton=b.U(.75,1.05))
    for z in(.42,1.66):b.balken((.02,-.032,z),(.99,-.032,z),.03,.13,'balken',n=2,krumm=0)
    b.balken((.10,-.033,.48),(.92,-.033,1.60),.03,.12,'balken',n=2,krumm=0,ab=2);b.M=M
    for i in range(9): # Dachbretter mit Deckleisten, Moos
        x=-.16+4.32*i/9;w=4.32/9;b.balken((x+w/2,-T-.42-b.U(0,.06),dz(-T-.42)+.13),(x+w/2,-.01,dz(-.01)+.13),w-.006,.03,'moos',n=5,krumm=.008,ton=b.U(.72,1.02))
        if i:b.balken((x,-T-.40-b.U(0,.05),dz(-T-.40)+.16),(x,-.01,dz(-.01)+.16),.075,.026,'brett',n=4,krumm=.004,ab=2)
    b.balken((-.18,-.03,dz(0)+.19),(4.18,-.03,dz(0)+.19),.10,.05,'blei' if 'blei' in ATLAS else 'balken',n=5,krumm=.01)
    b.kasten_koll((.72,-T,1.1),(1.45,.16,2.2));b.kasten_koll((3.28,-T,1.1),(1.45,.16,2.2));b.kasten_koll((0,-T/2,1.2),(.1,T,2.4));b.kasten_koll((4,-T/2,1.2),(.1,T,2.4));b.kasten_koll((2,-T/2,2.75),(4.3,2.3,.3))
def netzstueck(b,P,n,m,g):
    for i in range(n+1):b.rohr([P(i/n,j/8) for j in range(9)],g,'korb',3,(.72,.80,.70))
    for j in range(1,m+1):b.rohr([P(i/12,j/m) for i in range(13)],g,'korb',3,(.72,.80,.70))
@teil('netz_wand','kleinteil',(3.0,.3,1.9),dict(tuch=3,bretter=1),text='Fischernetz zum Trocknen an der Wand; Ursprung Mitte auf der Wandfläche, Haken bei z=0')
def _(b):
    ha=[(-1.4,0),(-.5,.06),(.45,-.02),(1.4,.05)];n,m,g=((30,20,.0045) if b.lod==0 else(10,7,.008) if b.lod==1 else(5,3,.013))
    def rand(x):
        for(a,p),(c,q) in zip(ha,ha[1:]):
            if a<=x<=c+1e-6:t=(x-a)/(c-a);return p+(q-p)*t-.26*4*t*(1-t)*.8
        return 0
    netzstueck(b,lambda a,c:Vector((-1.4+2.8*a+.05*math.sin(c*7+a*9),-.035-.05*abs(math.sin(a*14+c*2))*c-.03*c,rand(-1.4+2.8*a)-(1.25+.28*math.sin(a*7+1))*c)),n,m,g);b.rohr([(-1.4+2.8*i/24,-.03,rand(-1.4+2.8*i/24)) for i in range(25)],.012,'korb',5)
    for x,z in ha:b.rohr([(x,.02,z+.02),(x,-.07,z+.02),(x,-.08,z+.06)],.010,'eisen',5)
    for i in range(8):a=(i+.5)/8;b.kugel((-1.4+2.8*a,-.09,rand(-1.4+2.8*a)-(1.25+.28*math.sin(a*7+1))),.05,'brett0',8,.8,(1.,.72,.45),2)
@teil('netzhaufen','kleinteil',(1.7,1.3,.5),dict(tuch=3),text='abgelegtes Netz mit Korkschwimmern und Tau')
def _(b):
    H_=lambda x,y:.40*max(0,1-(x/.80)**2-(y/.60)**2)**.75*(1+.25*nn(x*3,y*3,2))+.015;b.flaeche(lambda a,c:((.80*c*math.cos(a*2*PI)*(1+.08*nn(a*6,1))),.60*c*math.sin(a*2*PI),H_(.80*c*math.cos(a*2*PI),.60*c*math.sin(a*2*PI))-.02),22,5,'korb',lambda a,c:(a*4,.02+c*.2),(.40,.42,.36),True)
    for i in range((64,22,0)[b.lod]):
        w=b.U(0,6.28);r=b.U(0,.55);x,y=r*math.cos(w),r*.7*math.sin(w);u=b.U(0,6.28);P=[]
        for k in range(10):P.append((x,y,H_(x,y)+b.U(.0,.022)));u+=b.U(-.75,.75);x+=.085*math.cos(u);y+=.075*math.sin(u);q=math.hypot(x/.84,y/.64);x,y=(x/q,y/q) if q>1 else(x,y)
        b.rohr(P,b.U(.005,.010),'korb',4,(b.U(.6,.95),b.U(.72,.95),b.U(.6,.8)))
    for i in range(9):w=i*.71;r=.35+.25*(i%3)/2;x,y=r*math.cos(w),.75*r*math.sin(w);b.kugel((x,y,H_(x,y)+.03),.052,'brett0',8,.8,(1.,.72,.45),2)
    b.rohr([(.55+.18*math.cos(t)+.03*t,-.35+.16*math.sin(t),.03+.012*t) for t in np.linspace(0,11,30)],.018,'korb',6,(1.05,1,.9),1);b.kasten_koll((0,0,.15),(1.3,.9,.3))
@teil('koerbe','kleinteil',(1.3,.9,.9),dict(tuch=1,bretter=1),text='Weidenkörbe, zwei gestapelt, einer umgefallen')
def _(b):
    def korb_(M_,r,h):
        M=b.M;b.M=M@M_;n=26 if b.lod==0 else 12
        pr=[(1e-4,.01),(r*.72,.01),(r*.80,h*.3),(r*.95,h*.75),(r,h),(r*.95,h),(r*.89,h*.75),(r*.74,h*.3),(r*.66,.03),(1e-4,.03)];b.dreh((0,0,0),pr,'korb',n,(b.U(.85,1.05),b.U(.8,.95),.78))
        for z,k in((.99,1.0),(.52,.885),(.06,.75)):b.rohr([(r*k*math.cos(t),r*k*math.sin(t),h*z) for t in np.linspace(0,2*PI,17)],.016,'korb',5,(.9,.82,.7),2)
        for i in range(14 if b.lod==0 else 0):t=i/14*2*PI;b.rohr([(r*(.74+.27*q)*math.cos(t+.05*(-1)**i),r*(.74+.27*q)*math.sin(t+.05*(-1)**i),h*q) for q in(.02,.35,.7,1)],.008,'korb',4,(.8,.7,.55))
        b.M=M
    korb_(Matrix.Translation((-.30,.05,0)),.30,.40);korb_(Matrix.Translation((-.27,.06,.16))@Matrix.Rotation(.10,4,'X'),.30,.40);korb_(Matrix.Translation((.32,-.02,.27))@Matrix.Rotation(1.78,4,'X')@Matrix.Rotation(.5,4,'Z'),.27,.38);b.kasten_koll((-.3,.05,.28),(.6,.6,.56));b.kasten_koll((.34,.1,.25),(.55,.5,.5))
def laub_(b,z0,anzahl,rx,ry,wand_=False):
    r=b.eigen()
    for i in range(anzahl if b.lod==0 else anzahl//3 if b.lod==1 else 0):
        x,y=r.gauss(0,rx),(r.gauss(0,ry) if not wand_ else -.07-abs(r.gauss(0,ry)));g=r.uniform(.07,.12);w=r.uniform(0,6.28);c,s=math.cos(w),math.sin(w);k=r.uniform(.1,.55);h=r.uniform(.004,.02);n=f'blatt{r.randrange(16)}';v=[];q=lambda a,d,e:(x+c*a-s*d,y+s*a+c*d,z0+h+e)
        v=[q(-g/2,-g/2,k*g*.4),q(0,-g/2,0),q(g/2,-g/2,k*g*.5),q(g/2,g/2,k*g*.9),q(0,g/2,k*g*.3),q(-g/2,g/2,k*g*.7)];U_=lambda a,c_:spurenatlas.uv(n,a,c_);f=[[0,1,4,5],[1,2,3,4]];l=[U_(0,0),U_(.5,0),U_(1,0),U_(1,1),U_(.5,1),U_(0,1)];b.netz(v,f,[[l[p] for p in o] for o in f],'spur',(r.uniform(.8,1.1),)*3)
@teil('laub','bodenfleck',(1.7,1.4,.1),dict(),text='zusammengewehtes Laub auf dem Pflaster')
def _(b):auf(b,'laub',-.8,-.8,1.6,1.6,.016,flach=1,nx=4,nz=4);laub_(b,.012,34,.42,.30)
@teil('laub_rand','bodenfleck',(3,.7,.1),dict(),text='Laubstreifen entlang einer Mauer; Rückseite +y')
def _(b):
    for i in range(3):auf(b,'laub',-1.55+.95*i,-.62,1.2,.62,.014+.003*i,flach=1,nx=3,nz=2,ton=(b.U(.85,1.05),)*3)
    laub_(b,.012,44,.75,.30,True)
@teil('moewenspuren','bodenfleck',(1.6,.8,.02),dict(),text='Möwenkleckse für Kaikanten, Stege und Dächer')
def _(b):
    for i,(x,y,w) in enumerate(((-.7,-.3,.3),(.1,-.05,2.2),(-.2,-.38,1.1),(.35,-.4,4.0))):auf(b,f'klecks{(i*3+1)%8}',x,y,.62,.31,.013+.001*i,flach=1,dreh=w,nx=2,nz=1)
@teil('pfuetze','bodenfleck',(1.7,.9,.02),dict(),text='flache Pfütze zum Auflegen, z. B. in der Rinne')
def _(b):auf(b,'pfuetze_b',-.95,-.95,1.9,1.9,.012,flach=1,nx=1,nz=1)
# ---------------------------------------------------------------- Pflaster mit Spuren, passt an platz_kopf
def pflaster(b,B,T,tief,ton,ys=(),xs=()):
    n=(12,5,1)[b.lod];w=lambda x,y:.010*nn(math.cos(x*PI/2)*1.6,math.sin(x*PI/2)*1.6,math.cos(y*PI)*1.3)+.008*nn(math.cos(x*PI)*2,math.sin(y*PI)*2,math.sin(x*PI)*2);f0=(lambda v:v) if b.lod==0 else(lambda v:())
    X_=sorted({round(B*i/int(n*B/2),4) for i in range(int(n*B/2)+1)}|set(f0(xs)));Y_=sorted({round(T*j/int(n*T/2),4) for j in range(int(n*T/2)+1)}|set(f0(ys))|({2.} if T>2 else set()));v=[];f=[];uv=[];to=[]
    for c,d in zip(Y_,Y_[1:]):
        k=math.floor(c/2+1e-6)
        for a,e in zip(X_,X_[1:]):o=len(v);Q=[(a,c),(e,c),(e,d),(a,d)];v+=[(x,y,(w(x,y)-tief(x,y)) if b.lod<2 else 0) for x,y in Q];f.append([o,o+1,o+2,o+3]);uv.append([(x,2-(y-2*k)) for x,y in Q]);to.append([ton(x,y) for x,y in Q])
    b.netz(v,f,uv,'kopf');b.t[-len(f):]=to;b.kasten_koll((B/2,T/2,-.15),(B,T,.3))
    for p,q in(((0,0),(B,0)),((B,0),(B,T)),((B,T),(0,T)),((0,T),(0,0))):b.tafel([(p[0],p[1],-.3),(q[0],q[1],-.3),(q[0],q[1],0.),(p[0],p[1],0.)],'fels',0,(.7,.68,.62))
@teil('platz_spur','boden',(4,2,.3),dict(stein=6),text='Kopfsteinpflaster mit zwei ausgefahrenen Karrenspuren längs x, reiht sich endlos')
def _(b):
    A_=(.36,1.62);m=lambda x,y,br:sum(math.exp(-((y-a-.025*math.sin(x*PI/2+a*3))/br)**2) for a in A_)
    def ton(x,y):k=min(1,m(x,y,.17))*(.80+.25*math.sin(x*PI+y*5));mi=math.exp(-((y-1)/.30)**2);q=1-.60*k;return (q*(1-.10*mi),q*(1-.13*mi),q*(1-.20*mi))
    pflaster(b,4,2,lambda x,y:.052*m(x,y,.095)*(1+.2*math.sin(x*PI)),ton,[round(a+d,3) for a in A_ for d in(-.30,-.20,-.14,-.09,-.04,0,.04,.09,.14,.20,.30)])
def senke(b,B,T,cx,cy,rx,ry,tiefe,n,br,wx,wy,z):
    r=lambda x,y:math.hypot((x-cx)/rx,(y-cy)/ry);s=lambda t:(lambda t:t*t*(3-2*t))(max(0,min(1,t)));ton=lambda x,y:(lambda k:(1-.50*k,1-.50*k,1-.46*k))(s((1.08-r(x,y))/.42));L=[round(cx+rx*q,3) for q in(-1.05,-.85,-.65,.65,.85,1.05)];pflaster(b,B,T,lambda x,y:tiefe*s((1.05-r(x,y))/.8),ton,xs=[q for q in L if 0<q<B]);auf(b,n,cx-br/2+wx,cy-br/2+wy,br,br,z if b.lod<2 else .012,flach=1,nx=1,nz=1)
@teil('platz_pfuetze','boden',(4,4,.3),dict(stein=12),text='Kopfsteinpflaster 4 × 4 m mit Senke, darin steht Wasser')
def _(b):senke(b,4,4,2.0,1.95,1.45,1.25,.075,'pfuetze_a',3.0,.0,.0,-.026)
@teil('platz_pfuetze_klein','boden',(2,2,.3),dict(stein=3),text='Kopfsteinpflaster 2 × 2 m mit kleiner Pfütze')
def _(b):senke(b,2,2,1.0,1.0,.86,.55,.060,'pfuetze_b',1.95,.0,.0,-.020)
@teil('waescheleine_hemden','kleinteil',(6,.2,1.3),dict(tuch=3),text='quer über die Gasse, 6 m, mit Hemden, Hosen und Tüchern; Ursprung linkes Seilende')
def _(b):
    se=lambda x:-.62*(1-((x-3)/3)**2);b.rohr([(x,0,se(x)) for x in np.linspace(0,6,17)],.008,'korb',5);r=b.r
    def stueck(U_,to,ph):
        """U_: Liste (links, rechts, Tiefe) je Zeile, Meter vom Aufhängepunkt."""
        k=(8,4,2)[b.lod];v=[];l=[];w=k+1
        for a,c,t in U_:
            for i in range(w):x=a+(c-a)*i/k;v.append((x+.02*math.sin(ph+t*6),.09*math.sin(ph+x*8)*t+.07*t*math.sin(ph),se(x)*(1 if t<.03 else 1)-t));l.append((x,.02+min(t,1.)*.44))
        for um in(0,1):f=[[j*w+i,(j+1)*w+i,(j+1)*w+i+1,j*w+i+1][::-1 if um else 1] for j in range(len(U_)-1) for i in range(k)];b.netz([(p[0],p[1]+.003*um,p[2]) for p in v],f,[[l[q] for q in o] for o in f],'leinen',to)
    x=.5
    for art in('hemd','tuch','hose','hemd','socke','socke','tuch','hemd'):
        to=r.choice(((1.45,1.42,1.35),(.55,.72,.95),(1.15,.62,.42),(1.2,1.05,.75),(.80,.84,.62)));ph=r.uniform(0,6)
        if art=='hemd':
            w=.50;stueck([(x+.14,x+.14+w,0),(x+.13,x+.15+w,.12),(x+.15,x+.13+w,.40),(x+.12,x+.16+w,.80)],to,ph)
            for s in(0,1):a=x+.15 if not s else x+.13+w;d=-1 if not s else 1;stueck([tuple(sorted((a,a+d*.10)))+(.01,),tuple(sorted((a+d*.02,a+d*.14)))+(.25,),tuple(sorted((a+d*.05,a+d*.15)))+(.56,)],to,ph+s)
            x+=.92
        elif art=='hose':stueck([(x,x+.42,0),(x-.01,x+.43,.30)],to,ph);stueck([(x-.01,x+.205,.30),(x+.0,x+.18,.62),(x+.01,x+.17,.92)],to,ph);stueck([(x+.215,x+.43,.30),(x+.24,x+.42,.62),(x+.25,x+.41,.90)],to,ph+.5);x+=.60
        elif art=='tuch':h=r.uniform(.5,.95);w=r.uniform(.45,.75);stueck([(x,x+w,0),(x,x+w,h*.4),(x+.01,x+w-.01,h*.75),(x,x+w,h)],to,ph);x+=w+.18
        else:stueck([(x,x+.10,0),(x,x+.10,.24),(x+.01,x+.17,.34)],to,ph);x+=.17
SPT={n:d for n,d in TEILE.items() if n not in _alt}
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True);baue(wahl(SPT))
