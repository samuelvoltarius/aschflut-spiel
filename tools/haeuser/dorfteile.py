"""Teile fürs Dorf auf demselben Raster: Mauer, Tor, Mühle, Kapelle, Bootshaus. blender -b -P dorfteile.py -- [Namen] [--teil i/n]
Mauerteile stehen frei auf dem Gelände (z=0), alle anderen wie die Hausteile auf Fußbodenhöhe."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import teile
from teile import *
from stuecke import dauben,scheibe,reif,polster
_alt=set(TEILE)
AN['mauer']=lambda t:[((0,0,0),'links','mauer pfeiler'),((t['masse'][0],0,0),'rechts','mauer pfeiler')]
AN['pfeiler']=lambda t:[((0,0,0),s,'mauer') for s in('+x','-x','+y','-y')]
AN['steg']=lambda t:[((0,0,0),'-x','steg boden'),((2,0,0),'+x','steg boden'),((0,0,0),'-y','steg boden'),((0,2,0),'+y','steg boden')]
AN['pfahl']=lambda t:[((0,0,0),'oben','knoten boden')]
AN['torfeld']=lambda t:[((0,0,0),'links','knoten'),((4,0,0),'rechts','knoten'),((2,0,3),'oben','boden wandfeld')]
AN['dachreiter']=lambda t:[((0,0,0),'unten','dachfirst'),((0,0,1.86),'glocke','glocke')]
AN['glocke']=lambda t:[((0,0,0),'oben','dachreiter')]
AN['muehlrad']=lambda t:[((0,0,0),'achse','wandfeld')]
AN['gerinne']=lambda t:[((0,0,0),'-x','gerinne'),((2,0,0),'+x','gerinne')]
# ================================================================ Dorfmauer: 0,56 m stark, beidseitig Bruchstein
WY=.28;WH=2.35
def fuss(b,x0,x1):
    if b.lod==2:b.balken((x0,0,-.36),(x1,0,-.36),2*WY+.14,.86,'fels',n=1,krumm=0,enden=(0,0));return
    b.balken((x0,0,-.36),(x1,0,-.36),2*WY+.02,.80,'fels',n=1,krumm=0,enden=(0,0),fase=0,ton=1.2)
    for s in(-1,1):
        for z,h in((-.62,.42),(-.18,.46)):
            p=x0
            while p<x1-.02:w=b.U(.34,.60);w=x1-p if x1-p-w<.22 else w;b.stein((p+w/2,s*(WY-.02),z),(w-b.U(.008,.03),.24,h-b.U(.01,.03)),rund=.14,n=3,moos=.45,ohne=('+y',) if s<0 else('-y',),beule=.12);p+=w
def krone(b,x0,x1,z):
    """Deckplatten, leicht verrutscht."""
    p=x0
    while p<x1-.02:w=b.U(.36,.58);w=x1-p if x1-p-w<.24 else w;b.stein((p+w/2,b.U(-.015,.015),z+.055),(w-.012,2*WY+.16+b.U(-.03,.03),.13+b.U(-.02,.02)),rund=.10,n=3,moos=.55,beule=.08);p+=w
def beide(b,x0,x1,z0,z1,moos=.18):
    mauer(b,x0,x1,z0,z1,y=-WY+.12,moos=moos)
    if b.lod<2:mauer(b,x0,x1,z0,z1,y=WY-.12,sg=1,moos=moos)
    else:M=b.M;b.M=M@Matrix.Translation((x0+x1,0,0))@Matrix.Rotation(PI,4,'Z');mauer(b,x0,x1,z0,z1,y=-WY+.12,moos=moos);b.M=M # Rückseite
@teil('mauer_feld','mauer',(2,.72,2.5),dict(stein=18,lehm=5),text='Dorfmauer, beidseitig Bruchstein mit Deckplatten; Fundament bis -0,8 m für unebenes Gelände')
def _(b):fuss(b,0,2);beide(b,0,2,0,WH);krone(b,0,2,WH);b.kasten_koll((1,0,(WH+.12-.8)/2),(2,2*WY+.08,WH+.92))
@teil('mauer_halb','mauer',(1,.72,2.5),dict(stein=9,lehm=3),text='1 m breit')
def _(b):fuss(b,0,1);beide(b,0,1,0,WH);krone(b,0,1,WH);b.kasten_koll((.5,0,(WH+.12-.8)/2),(1,2*WY+.08,WH+.92))
@teil('mauer_bruch','mauer',(2,1.3,2.0),dict(stein=9,lehm=2),text='eingefallenes Stück mit Schutt, nach rechts abfallend')
def _(b):
    fuss(b,0,2);T_=((0,.62,1.95),(.62,1.12,1.40),(1.12,1.58,.88),(1.58,2.,.52))
    for i,(x0,x1,h) in enumerate(T_):
        beide(b,x0,x1,0,h,.3);b.balken((x0,0,h/2),(x1,0,h/2),2*WY-.26,h,'fels',n=1,krumm=0,enden=(0,0),fase=0,ton=1.15)
        zn=T_[i+1][2] if i<3 else 0. # Abbruchkante: Kern aus Bruchstein und Mörtel
        b.tafel([(x1-.04,-WY+.12,zn),(x1-.04,WY-.12,zn),(x1-.04,WY-.12,h),(x1-.04,-WY+.12,h)],'fels',0,MOERTEL)
        z=zn+.04
        while z<h-.05:
            g=min(b.U(.13,.22),h-z);y=-WY+.05
            while y<WY-.08:w=min(b.U(.13,.26),WY-.03-y);b.stein((x1-.05+b.U(-.02,.04),y+w/2,z+g/2),(.17,w-.015,g-.015),rund=.22,n=3,moos=.2,beule=.2,ohne=('-x',));y+=w
            z+=g
        p=x0
        while p<x1-.03:w=min(b.U(.2,.34),x1-p);b.stein((p+w/2,b.U(-.05,.05),h+.02),(w-.01,2*WY-.04+b.U(-.06,.02),b.U(.14,.24)),rund=.2,n=3,moos=.6,beule=.2);p+=w
    for i in range(14):x=b.U(.9,2.);y=b.r.choice((-1,1))*b.U(.42,.85);g=b.U(.12,.30);b.stein((x,y,g*.22),(g*1.3,g,g*.7),rund=.25,n=3,moos=.5,beule=.2,ab=0 if i<7 else 2)
    for x0,x1,h in T_:b.kasten_koll(((x0+x1)/2,0,h/2),(x1-x0,2*WY+.06,h))
@teil('mauer_pfeiler','pfeiler',(.9,.9,3.1),dict(stein=12,lehm=2),text='steht auf dem Rasterpunkt, nimmt Mauern von allen vier Seiten auf und gleicht Höhenstufen bis 0,5 m aus')
def _(b):
    z=-.8;i=0;H=2.78
    if b.lod==2:b.balken((0,0,-.8),(0,0,0),.84,.84,'fels',oben=(0,-1,0),n=1,krumm=0);steinkiste(b,.82,0,H)
    else:
        b.balken((0,0,z),(0,0,H),.70,.70,'fels',oben=(0,-1,0),n=1,krumm=0,enden=(0,0),fase=0,ton=1.2)
        while z<H-.02:
            h=b.U(.24,.38);h=H-z if H-z-h<.18 else h
            for a in range(4):
                M=b.M;b.M=M@Matrix.Rotation(a*PI/2,4,'Z');q=b.U(.40,.55);l=i%2
                if not l:x0,x1=-.22,.42
                else:x0,x1=-.42,.22
                m=x0+(x1-x0)*q
                for u,o in((x0,m),(m,x1)):b.stein(((u+o)/2,-.33,z+h/2),(o-u-b.U(.006,.024),.20,h-b.U(.006,.026)),rund=b.U(.10,.18),n=3,moos=.45 if z<.6 else .1,ohne=('+y',),beule=.12)
                b.M=M
            z+=h;i+=1
    b.stein((0,0,H+.06),(1.0,1.0,.15),rund=.06,n=4,moos=1,beule=.05);b.stein((0,0,H+.22),(.66,.66,.24),rund=.30,n=4,moos=1,beule=.10);b.kasten_koll((0,0,(H+.3-.8)/2),(.84,.84,H+1.1))
@teil('wehrgang','mauer',(2,1.5,2.4),dict(bretter=5,balken=4),text='hölzerner Wehrgang hinter der Mauer (y=0,3 bis 1,5), Lauffläche auf 1,35 m; Zugang mit wehrgang_treppe')
def _(b):
    dielen(b,0,2,.32,1.50,'balken',z=1.35,d=.05);b.balken((0,1.36,1.21),(2,1.36,1.21),.14,.18,n=4,krumm=0,enden=(0,0));b.balken((0,.42,1.21),(2,.42,1.21),.14,.18,n=4,krumm=0,enden=(0,0))
    for x in(.0,):b.balken((1,1.36,-.4),(1,1.36,1.12),.16,.16,oben=(0,-1,0),n=4,krumm=0);b.balken((1,.40,-.4),(1,.40,1.12),.14,.14,oben=(0,-1,0),n=3,krumm=0);b.stein((1,1.36,.0),(.36,.36,.2),rund=.14,n=3,moos=.6)
    for s in(-1,1):b.bogen([Vector((1+s*(.06+.6*t),1.36,.52+.6*t**.7)) for t in np.linspace(0,1,8)],.10,.11,oben=(0,-1,0))
    b.balken((1,.42,.35),(1,1.36,1.05),.09,.10,oben=(1,0,0),n=2,krumm=0);b.kasten_koll((1,.91,1.25),(2,1.2,.2));b.kasten_koll((1,1.36,.55),(.16,.16,1.1))
@teil('wehrgang_treppe','mauer',(2,1.3,1.4),dict(bretter=4,balken=2),text='sieben Stufen von x=0 auf den Wehrgang bei x=2')
def _(b):
    for y in(.42,1.38):b.balken((.02,y,.02),(1.98,y,1.24),.07,.22,'balken',n=4,krumm=0)
    for i in range(7):z=.18*(i+1)+.01;x=.14+.27*i;b.balken((x+.02,.36,z),(x+.02,1.44,z),.29,.045,'diele',n=2,krumm=0);b.kasten_koll((x+.02,.9,z/2),(.29,1.05,z))
@teil('palisade','mauer',(2,.4,3.0),dict(balken=8),text='zugespitzte Stämme, für kleine Weiler; Fuß bis -0,7 m')
def _(b):
    n=9
    for i in range(n):
        w=2/n;x=w*(i+.5);h=b.U(2.45,2.85);g=w*.53;b.rohr([(x,0,-.7),(x+b.U(-.01,.01),b.U(-.01,.01),h*.5),(x+b.U(-.02,.02),b.U(-.02,.02),h-.30),(x,0,h)],lambda t,g=g:g if t<.9 else .012,'rinde',11,(b.U(.75,1.05),)*3)
    for z in(.55,1.85):b.balken((0,.17,z),(2,.17,z),.10,.15,'balken',n=4,krumm=0,enden=(0,0))
    b.kasten_koll((1,0,1.0),(2,.26,3.4))
# ================================================================ Tor
@teil('torbogen','torfeld',(4,.34,3),dict(balken=6,eisen=1),text='4 m breite Durchfahrt mit Sturzbalken und Kopfhölzern, lichte Höhe 3,1 m über Gelände bei z=-0,6; zwischen zwei Steinpfosten')
def _(b):
    for y in(-.085,.085):b.balken((K-.02,y,2.78),(4-K+.02,y,2.78),.165,.44,n=9,krumm=0,enden=(0,0))
    for s in(-1,1):
        X0=lambda t:2+s*(1.83-1.25*t**1.25);b.bogen([Vector((X0(t),0,1.62+.95*t**.72)) for t in np.linspace(0,1,8)],.20,.20,oben=(0,-1,0));b.balken((2+s*1.80,0,-.62),(2+s*1.80,0,2.58),.12,.26,oben=(0,-1,0),n=5,krumm=0)
        for z in(2.66,2.90):b.kugel((2+s*1.5,-.175,z),.03,'eisen',8,ab=1)
    b.kasten_koll((2,0,2.78),(3.7,.34,.44));b.kasten_koll((.22,0,1.),(.14,.26,3.2));b.kasten_koll((3.78,0,1.),(.14,.26,3.2))
@teil('tor_gross','tuer',(1.74,.16,3.04),dict(bretter=8,eisen=4),text='Torflügel der Durchfahrt; rechter Flügel gespiegelt',passt='torbogen bei x=0,27, z=-0,55',beweglich='dreh_z')
def _(b):
    blatt(b,1.72,3.04,'balken')
    for z in(.42,.62,.72):band(b,-.015,1.45,3.04*z,-.027)
    b.balken((.10,.045,.42),(1.62,.045,2.62),.035,.14,'balken',n=2,krumm=0)
    for z in np.arange(.25,2.95,.36):
        for x in np.arange(.12,1.7,.25):b.kugel((x,-.03,z),.016,'eisen',6,ab=1)
# ================================================================ Kapelle
SO=(.60,1.40,.80,2.62)
def spitzbogen(b,o,zs):
    """Zwickel über einer hohen Öffnung: außen und innen, dazu die Leibung."""
    c=(o[0]+o[1])/2;w=(o[1]-o[0])/2;n=9 if b.lod==0 else 5 if b.lod==1 else 3;B=[(w*(1-t),zs+(o[3]-zs-.02)*math.sin(math.acos(max(0,1-t)))**1.0) for t in np.linspace(0,1,n)]
    B=[(w*(1-t),zs+(o[3]-.02-zs)*(1-(1-t)**1.9)**.62) for t in np.linspace(0,1,n)]
    for s in(-1,1):
        P=[(c+s*x,z) for x,z in B];e=(c+s*(w+.01),o[3]+.01);u0=.3
        for y,v in((-.165,1),(.157,-1)):
            for p,q in zip(P,P[1:]):T=[(e[0],y,e[1]),(p[0],y,p[1]),(q[0],y,q[1])];T=T if s*v<0 else T[::-1];b.netz(T,[[0,1,2]],[[(a[0]+u0,.4-(a[2]-zs)*.45) for a in T]],'fels',(.98,.96,.92))
        for p,q in zip(P,P[1:]):T=[(p[0],-.165,p[1]),(p[0],.157,p[1]),(q[0],.157,q[1]),(q[0],-.165,q[1])];T=T if s>0 else T[::-1];b.netz(T,[[0,1,2,3]],[[(a[1]+.5,.1+abs(a[2]-zs)*.4) for a in T]],'fels',(.85,.83,.8))
def scheiben(b,o,y=0):
    """Hohe Bleiverglasung mit Sturmeisen."""
    c=(o[0]+o[1])/2;h=(o[3]-o[2])
    for x0,x1 in((o[0],c),(c,o[1])):
        for v in(-1,1):T=[(x0,y+.004*v,o[2]),(x1,y+.004*v,o[2]),(x1,y+.004*v,o[3]),(x0,y+.004*v,o[3])];uv=[(0,0),(1,0),(1,h/(x1-x0)/2.6),(0,h/(x1-x0)/2.6)];b.netz(T if v<0 else T[::-1],[[0,1,2,3]],[uv if v<0 else uv[::-1]],'glas')
    b.balken((c,y,o[2]),(c,y,o[3]),.045,.07,'fels',oben=(0,-1,0),n=1,krumm=0)
    for z in np.linspace(o[2],o[3],5)[1:-1]:b.balken((o[0],y-.02,z),(o[1],y-.02,z),.012,.022,'eisen',n=1,krumm=0,ab=2)
@teil('stein_spitzfenster','wandfeld',(2,.34,3),dict(stein=8,lehm=3,glas=3,eisen=1),text='hohes Spitzbogenfenster, fest verglast',oeffnung=SO)
def _(b):
    mauer(b,A,E,0,S,SO,moos=.3);innenputz(b,A,E,0,S,SO);b.tafel([(A,-.13,S),(E,-.13,S),(E,.15,S),(A,.15,S)],'fels')
    for x,s in((SO[0],1),(SO[1],-1)):b.balken((x+s*.02,0,SO[2]),(x+s*.02,0,SO[3]),.35,.04,'fels',oben=(1,0,0),n=1,krumm=0,enden=(0,0),fase=0)
    b.balken((SO[0]-.10,-.05,SO[2]+.0),(SO[1]+.10,-.05,SO[2]+.0),.42,.08,'fels',n=2,krumm=0);b.balken((SO[0],0,SO[3]),(SO[1],0,SO[3]),.35,.04,'fels',n=1,krumm=0,enden=(0,0),fase=0)
    b.stein((1,-.12,SO[3]+.13),(1.16,.16,.24),rund=.08,n=3,moos=.1,beule=.05);spitzbogen(b,SO,1.95);scheiben(b,SO,.01);FEST(b,A,E,t=.3)
@teil('giebel_stein_6','giebel',(6,.34,3.75),dict(stein=26,lehm=10),text='Bruchsteingiebel mit Fensteröffnung 0,90 × 1,20 m',oeffnung=(2.55,3.45,.75,1.95))
def _(b):
    T=6.;c=3.;top=lambda x:ZG+min(x,T-x)*STEIG;o=(2.55,3.45,.75,1.95)
    for y,s,st in((-.126,1,'lehm'),(.15,-1,'putz')):
        for P in([(0,0),(o[0],0),(o[0],top(o[0])),(0,top(0))],[(o[1],0),(T,0),(T,top(T)),(o[1],top(o[1]))],[(o[0],0),(o[1],0),(o[1],o[2]),(o[0],o[2])],[(o[0],o[3]),(o[1],o[3]),(o[1],top(o[1])),(c,top(c)),(o[0],top(o[0]))]):
            q=[(x,y,z) for x,z in P]
            if st=='lehm' or b.lod==2:b.tafel(q if s>0 else q[::-1],'fels' if b.lod==2 and s>0 else st,0,MOERTEL if st=='lehm' else(1,1,1))
            else: # Innenputz in Streifen, damit das Muster nicht gestreckt wird
                x0,x1=min(p[0] for p in P),max(p[0] for p in P);n=max(1,round((x1-x0)/.75));oben=(lambda x:top(x)) if P[2][1]>o[2]+.01 else(lambda x:o[2])
                for i in range(n):
                    u,w=x0+(x1-x0)*i/n,x0+(x1-x0)*(i+1)/n;z0=min(p[1] for p in P);zm=z0
                    while zm<max(oben(u),oben(w))-.01:
                        zo=zm+1.;Q=[(w,y,zm),(u,y,zm),(u,y,zo),(w,y,zo)]
                        for d in([lambda p:p[2]-ZG-p[0]*STEIG,lambda p:p[2]-ZG-(T-p[0])*STEIG] if P[2][1]>o[2]+.01 else[lambda p:p[2]-o[2]]): # an der Dachschräge abschneiden
                            A=[]
                            for k,p in enumerate(Q):
                                v=Q[k-1];e,g=d(v),d(p)
                                if (e>0)!=(g>0):s=e/(e-g);A.append(tuple(v[j]+(p[j]-v[j])*s for j in range(3)))
                                if g<=0:A.append(p)
                            Q=A
                        Q=[p for k,p in enumerate(Q) if math.dist(p,Q[k-1])>1e-4]
                        if len(Q)>2:b.netz(Q,[list(range(len(Q)))],[[(T-p[0],.03+(zo-p[2])) for p in Q]],'putz')
                        zm=zo
    if b.lod<2:
        z=0.
        while z<top(c)-.12:
            h=b.U(.16,.29);m=z+h/2;rand=max(0,(z+h*.8-ZG)/STEIG);iv=[(rand,T-rand)]
            if o[2]-.02<m<o[3]+.02:iv=[(rand,o[0]),(o[1],T-rand)]
            for a,e in iv:
                p=a
                while p<e-.05:w=min(b.U(.20,.50),e-p);w=e-p if e-p-w<.13 else w;b.stein((p+w/2,-.15+b.U(-.012,.004)+(.115/2-.03),m),(w-b.U(.006,.03),.115,h-b.U(.006,.03)),rund=b.U(.10,.24),n=3,moos=.08,ohne=('+y',),beule=.13);p+=w
            z+=h
    laibung(b,o,.15,'balken');b.balken((o[0]-.17,-.135,o[3]+.09),(o[1]+.17,-.135,o[3]+.09),.13,.20,krumm=.012,n=4);b.kasten_koll((3,0,.9),(6,.3,1.8));b.kasten_koll((3,0,2.6),(2.6,.3,1.6))
@teil('dachreiter','dachreiter',(2.2,2.2,5.6),dict(balken=6,bretter=10,eisen=1),text='Glockenstuhl auf dem First, Ursprung im Firstpunkt wie dach_*_first, Mitte über x=0; Glocke hängt bei z=1,86')
def _(b):
    w=.74;H=2.05
    for a in range(4):
        M=b.M;b.M=M@Matrix.Rotation(a*PI/2,4,'Z')
        b.balken((-w,-w,-.75),(-w,-w,H),.17,.17,oben=(0,-1,0),n=6,krumm=0);n=4 if b.lod<2 else 1
        for i in range(8 if b.lod==0 else 4 if b.lod==1 else 1):m=8 if b.lod==0 else 4 if b.lod==1 else 1;x0=-w+2*w*i/m;x1=x0+2*w/m;b.balken(((x0+x1)/2,-w-.02,-.95),((x0+x1)/2,-w-.02+b.U(-.004,.004),.42),2*w/m-.006,.028,'brett' if b.lod<2 else 'brett',oben=(0,-1,0),n=2,krumm=0,ton=b.U(.62,.9))
        b.balken((-w-.09,-w-.03,.46),(w+.09,-w-.03,.46),.17,.10,n=3,krumm=0);b.balken((-w,-w,H-.06),(w,-w,H-.06),.16,.18,n=3,krumm=0)
        for s in(-1,1):b.bogen([Vector((s*(w-.07-.42*t),-w,1.42+.48*t**.7)) for t in np.linspace(0,1,7)],.09,.10,oben=(0,-1,0))
        # Zeltdach
        e=1.12;D_=2.55;L=math.hypot(e,D_);PF=lambda x,s,h:Vector((x*(1-0*s),-e+s*e/L-h*D_/L,H+.02+s*D_/L+h*e/L));b.tafel([PF(-e,0,0),PF(e,0,0),(0,0,H+.02+D_)],'moos0',0,(.55,.5,.45));b.tafel([(-e,-e,H+.015),(0,0,H+.03),(e,-e,H+.015)],'brett0',0,(.7,.65,.6))
        if b.lod<2:teile.decke(b,'schindel',0,L-.10,11,-e,e,0,0,lambda x,s:abs(x)+.05>e*(1-s/L),PF,hb=-.005)
        b.balken(PF(-e,0,.05),(0,0,H+.06+D_),.10,.05,'moos',oben=(-1,-1,1.2),n=4,krumm=0);b.M=M
    b.balken((-w,0,1.95),(w,0,1.95),.15,.16,n=3,krumm=0);b.tafel([(-w,-w,.44),(w,-w,.44),(w,w,.44),(-w,w,.44)],'brett1',0,(.8,.75,.7));z=H+2.52
    b.rohr([(0,0,z),(0,0,z+.75)],.016,'eisen',6);b.kugel((0,0,z+.12),.06,'messing',12);b.tafel([(-.30,-.006,z+.42),(-.05,-.006,z+.46),(.22,-.006,z+.40),(.30,-.006,z+.62),(.12,-.006,z+.56),(-.02,-.006,z+.66),(-.14,-.006,z+.56)],'eisen');b.tafel([(-.30,.006,z+.42),(-.05,.006,z+.46),(.22,.006,z+.40),(.30,.006,z+.62),(.12,.006,z+.56),(-.02,.006,z+.66),(-.14,.006,z+.56)][::-1],'eisen')
@teil('glocke','glocke',(.7,.7,.8),dict(messing=4,balken=1),text='Bronzeglocke, Ursprung an der Aufhängung',beweglich='dreh_x')
def _(b):
    b.balken((-.30,0,-.02),(.30,0,-.02),.12,.13,'balken',n=2,krumm=0);b.dreh((0,0,-.76),[(.315,0),(.325,.015),(.29,.09),(.225,.20),(.195,.36),(.185,.50),(.155,.575),(.05,.60),(1e-4,.60)],'messing',26,(.62,.58,.50));b.dreh((0,0,-.76),[(.30,.0),(.265,.09),(.205,.2),(.175,.36),(.165,.5),(1e-4,.56)][::-1],'messing',20,(.25,.23,.2))
    for s in(-1,1):b.rohr([(s*.07,0,-.18),(s*.08,0,-.10),(s*.05,0,-.04)],.018,'eisen',6)
    b.rohr([(0,0,-.2),(.01,0,-.6)],.012,'eisen',6);b.kugel((.01,0,-.67),.045,'eisen',10)
@teil('altar','moebel',(1.5,.8,1.9),dict(stein=10,messing=3,tuch=1),text='Steinaltar mit Leinentuch, Leuchtern und geschnitztem Sonnenrad; Rückseite nach +y',platz=[[-.5,-.05,.98],[.5,-.05,.98]])
def _(b):
    for k in range(3):
        x=-.62
        while x<.60:w=min(b.U(.30,.46),.62-x);w=.62-x if .62-x-w<.2 else w;b.stein((x+w/2,-.02,.15+.28*k),(w-.012,.54,.27),rund=.08,n=3,moos=0,beule=.05);x+=w
    b.stein((0,0,.91),(1.46,.72,.13),rund=.04,n=5,moos=0,beule=.03)
    fn=lambda a,c:((a-.5)*.62+.006*math.sin(c*9),-.37-.012*math.sin(a*9)*c-.004,.982-.56*c);b.flaeche(fn,10,6,'leinen',lambda a,c:(c*.6,.02+a*.46),(1.25,1.2,1.1),True);b.flaeche(lambda a,c:((a-.5)*.62,-.374+.70*c,.986),4,4,'leinen',lambda a,c:(c*.7,.02+a*.46),(1.25,1.2,1.1))
    for s in(-1,1):b.dreh((s*.52,-.02,.975),[(.075,0),(.07,.015),(.022,.04),(.028,.10),(.018,.16),(.05,.20),(.05,.215),(.02,.215)],'messing',14);b.dreh((s*.52,-.02,1.18),[(.021,0),(.022,.20),(.010,.235),(1e-4,.23)],'wachs',10,(1.05,)*3)
    b.balken((0,.24,.97),(0,.24,1.22),.12,.10,'balken',oben=(0,-1,0),n=2,krumm=0);R=.34;z=1.56;b.rohr([(R*math.cos(t),.24,z+R*math.sin(t)) for t in np.linspace(0,2*PI,29)],.032,'balken1',8);b.kugel((0,.24,z),.10,'messing',14,.6)
    for i in range(12):t=i*PI/6;b.balken((.09*math.cos(t),.24,z+.09*math.sin(t)),((R+(.13 if i%2==0 else .02))*math.cos(t),.24,z+(R+(.13 if i%2==0 else .02))*math.sin(t)),.035,.045,'balken',oben=(0,-1,0),n=1,krumm=0,keil=.45)
    b.kasten_koll((0,0,.5),(1.46,.72,1.0))
@teil('kirchenbank','moebel',(1.8,.55,.95),dict(balken=2,bretter=3),text='Bank mit Lehne, Blick nach +y',platz=[[-.45,.02,.45],[.45,.02,.45]])
def _(b):
    b.balken((-.9,.03,.43),(.9,.03,.43),.36,.05,'diele',n=4,krumm=.004);b.balken((-.9,-.19,.76),(.9,-.21,.76),.03,.20,'diele',n=4,krumm=.004);b.balken((-.9,-.19,.93),(.9,-.21,.93),.07,.05,'diele',n=4,krumm=0)
    for s in(-1,1):b.balken((s*.86,.0,.0),(s*.86,.0,.41),.42,.055,'balken',oben=(1,0,0),n=2,krumm=0);b.balken((s*.86,-.17,.3),(s*.86,-.215,.98),.08,.055,'balken',oben=(1,0,0),n=2,krumm=0)
    b.kasten_koll((0,0,.23),(1.8,.42,.46));b.kasten_koll((0,-.2,.7),(1.8,.08,.5))
# ================================================================ Mühle
@teil('muehlrad','muehlrad',(3.6,1.0,3.6),dict(balken=8,bretter=24,eisen=3),text='oberschlächtiges Wasserrad; Ursprung in der Radmitte, Achse y, Welle ragt 1,1 m nach +y durch die Wand',beweglich='dreh_y')
def _(b):
    MO=lambda:'moos%d'%b.r.randrange(2);NA=lambda a,c:b.U(a,c)*.62
    R=1.74;n=16;nn_=24 if b.lod<2 else 12;ke=lambda q,r:(r*math.cos(q),r*math.sin(q))
    for y in(-.40,.40):
        for i in range(n if b.lod<2 else 8):
            m=n if b.lod<2 else 8;a0,a1=i/m*2*PI,(i+1)/m*2*PI
            for r,h in((R-.10,.24),(1.05,.12)):
                p,q=ke(a0-.012,r),ke(a1+.012,r);b.balken((p[0],y+b.U(-.002,.002),p[1]),(q[0],y,q[1]),.055,h,MO() if i%5 else 'balken',ton=NA(.7,1.05),oben=((p[0]+q[0]),0,(p[1]+q[1])),n=1,krumm=0,enden=(0,0),ab=0 if r>1.2 else 2)
        for i in range(8):a=i*PI/4+.2;p=ke(a,R-.05);b.balken((0,y,0) if i%2==0 else(.0,y+.055*(1 if y<0 else -1),0),(p[0],y,p[1]),.075,.12,'balken' if i%2 else MO(),oben=(-math.sin(a),0,math.cos(a)),n=2,krumm=0,ton=NA(.8,1.1))
    for i in range(nn_):
        a=i/nn_*2*PI;p,q=ke(a,1.46),ke(a+.10,R+.02);r=ke(a,1.46);b.balken((p[0],-.37,p[1]),(p[0],.37,p[1]),.03,.20,MO(),ton=NA(.7,1.),oben=(-math.sin(a),0,math.cos(a)),n=1,krumm=0,ab=2);c=((p[0]+q[0])/2,(p[1]+q[1])/2);d=(q[0]-p[0],0,q[1]-p[1]);b.balken((c[0],-.38,c[1]),(c[0],.38,c[1]),.026,math.dist(p,q)+.03,MO() if i%4 else 'brett',oben=d,n=1,krumm=0,ton=NA(.65,1.05))
    b.dreh((0,-.62,0),[(1e-4,0),(.15,0),(.16,.03),(.16,1.75),(1e-4,1.75)],'balken2',12,(.60,.58,.54),achse=(0,1,0))
    for y in(-.55,-.22,.22,.52):b.dreh((0,y,0),[(.162,0),(.172,.004),(.172,.05),(.162,.054)],'eisen',12,achse=(0,1,0),ab=2)
    # Algenschleier: außen kräftig grün, zur Nabe hin nur dunkel vor Nässe
    for k,q in enumerate(b.f):
        if b.m[k]!=0:continue
        c=sum((b.v[i] for i in q),Vector())/len(q);r=min(1,math.hypot(c.x,c.z)/R);g=max(0,min(1,(r-.45)*1.6+.5*nn(c.x*2.3,c.y*3,c.z*2.3)));t=b.t[k];b.t[k]=(t[0]*(.86-.34*g),t[1]*(.88+.04*g),t[2]*(.86-.46*g))
@teil('gerinne','gerinne',(2,.9,4.4),dict(bretter=5,balken=4),text='Wasserrinne auf Bock, 2 m; z=0 Rinnenboden, Beine bis -4,0 m; Wasser steht bei z=0,22')
def _(b):
    b.balken((0,0,-.03),(2,0,-.03),.62,.06,'moos',n=3,krumm=0,enden=(1,1))
    for s in(-1,1):b.balken((0,s*.33,.15),(2,s*.33,.15),.05,.40,'moos',n=3,krumm=0,enden=(1,1));b.balken((.3,s*.38,-.12),(.3,s*.38,.38),.07,.07,oben=(1,0,0),n=1,krumm=0);b.balken((1.0,s*.24,-.20),(1.0,s*.41,-4.),.15,.15,oben=(1,0,0),n=6,krumm=.01);b.kasten_koll((1.0,s*.36,-2.6),(.16,.35,2.9))
    b.balken((1,-.55,-.15),(1,.55,-.15),.15,.17,n=2,krumm=0);b.balken((1.08,-.36,-2.6),(1.08,.30,-1.0),.06,.12,'balken',oben=(1,0,0),n=2,krumm=0);b.balken((.92,.36,-2.6),(.92,-.30,-1.0),.06,.12,'balken',oben=(1,0,0),n=2,krumm=0);b.balken((0,0,-.10),(2,0,-.10),.12,.10,n=2,krumm=0);b.balken((.3,-.42,.38),(.3,.42,.38),.06,.06,n=1,krumm=0)
@teil('gerinne_ende','gerinne',(2.3,.9,.6),dict(bretter=5,balken=2),text='letztes Stück über dem Rad, ohne Beine, liegt auf langen Trägern vom nächsten gerinne; Auslauf bei x=0')
def _(b):
    b.balken((0,0,-.03),(2,0,-.03),.62,.06,'moos',n=3,krumm=0,enden=(1,1))
    for s in(-1,1):b.balken((0,s*.33,.15),(2,s*.33,.15),.05,.40,'moos',n=3,krumm=0,enden=(1,1));b.balken((.12,s*.24,-.12),(2.95,s*.24,-.12),.10,.12,n=4,krumm=0);[b.balken((x,s*.38,-.12),(x,s*.38,.38),.07,.07,oben=(1,0,0),n=1,krumm=0) for x in(.3,1.5)]
    for x in(.3,1.5):b.balken((x,-.42,.38),(x,.42,.38),.06,.06,n=1,krumm=0)
@teil('dachbinder','dachfirst',(.2,6,3.6),dict(balken=5),text='offener Dachstuhl für 6 m Tiefe; Ursprung vordere Wandoberkante, spannt nach +y')
def _(b):
    b.balken((0,.0,.13),(0,6,.13),.20,.24,n=9,krumm=0);P=lambda s,h,v:(lambda p:Vector((0,p.y if v>0 else 6-p.y,p.z)))(D(0,s,h))
    for v in(1,-1):b.balken(P(.25,-.07,v),P(3*SL-.10,-.07,v),.16,.17,oben=(P(1,1,v)-P(1,0,v)),n=6,krumm=0);b.bogen([Vector((0,3+v*(.06+1.25*t),.32+1.02*t**.8)) for t in np.linspace(0,1,8)],.11,.12,oben=(1,0,0))
    b.balken((0,3,.2),(0,3,3.42),.17,.17,oben=(0,-1,0),n=6,krumm=0);b.balken((0,1.55,2.05),(0,4.45,2.05),.12,.16,n=5,krumm=0);b.kasten_koll((0,3,.13),(.2,6,.24))
@teil('pflaster','boden',(2,2,.12),dict(stein=5),text='Kopfsteinpflaster auf Gelände, Oberkante z=0,05')
def _(b):
    if b.lod==2:b.tafel([(0,0,.03),(2,0,.03),(2,2,.03),(0,2,.03)],'fels',0,(.8,.78,.72));return
    b.tafel([(0,0,.005),(2,0,.005),(2,2,.005),(0,2,.005)],'lehm',0,(.8,.78,.72));n=11 if b.lod==0 else 7
    for i in range(n):
        y=(i+.5)*2/n;x=0;q=2/n
        while x<1.99:w=min(b.U(.15,.25)*(1 if b.lod==0 else 1.6),2-x);w=2-x if 2-x-w<.10 else w;b.stein((x+w/2,y,-.02+b.U(-.008,.008)),(w-.014,q-.014,.14),rund=.22,n=3 if b.lod==0 else 1,moos=.25,ohne=('-z',),beule=.10);x+=w
    b.kasten_koll((1,1,-.02),(2,2,.14))
@teil('mahlgang','moebel',(2.3,1.9,2.7),dict(balken=8,bretter=8,stein=8,eisen=3),text='Mahlwerk mit Kammrad, Steinen, Zarge und Trichter; Rückseite (+y) an der Wand, Welle kommt bei (0, 0,95, 0,90) an')
def _(b):
    # Kammrad auf der Wasserradwelle
    z=.90;R=.72;y=.62;b.dreh((0,.95,z),[(1e-4,0),(.14,0),(.14,.75),(1e-4,.75)],'balken2',12,achse=(0,-1,0))
    for i in range(12):
        a0,a1=i*PI/6,(i+1)*PI/6;p,q=(R*math.cos(a0),R*math.sin(a0)),(R*math.cos(a1),R*math.sin(a1));b.balken((p[0],y,z+p[1]),(q[0],y,z+q[1]),.09,.17,'balken',oben=(p[0]+q[0],0,p[1]+q[1]),n=1,krumm=0,enden=(0,0))
    for i in range(4):a=i*PI/4;b.balken((-R*math.cos(a),y,z-R*math.sin(a)),(R*math.cos(a),y,z+R*math.sin(a)),.06,.10,'balken',oben=(-math.sin(a),0,math.cos(a)),n=2,krumm=0)
    for i in range(28):a=i/28*2*PI;b.balken((R*math.cos(a),y-.04,z+R*math.sin(a)),(R*math.cos(a),y-.16,z+R*math.sin(a)),.045,.06,'diele',oben=(math.cos(a),0,math.sin(a)),n=1,krumm=0,ab=1)
    # Stockgetriebe und Königswelle
    xk,yk=0,.30;b.rohr([(xk,yk-.0,.08),(xk,yk,1.95)],.045,'eisen',8)
    for h in(1.33,1.70):b.dreh((xk,yk,h),[(1e-4,0),(.20,0),(.20,.05),(1e-4,.05)],'balken1',14)
    for i in range(9):a=i/9*2*PI;b.rohr([(xk+.155*math.cos(a),yk+.155*math.sin(a),1.36),(xk+.155*math.cos(a),yk+.155*math.sin(a),1.72)],.02,'balken3',6,ab=2)
    # Gerüst und Bühne mit Steinen
    for x in(-1.02,1.02):
        for y_ in(-.85,.42):b.balken((x,y_,0),(x,y_,1.86),.16,.16,oben=(0,-1,0),n=4,krumm=0)
        b.balken((x,-.95,1.90),(x,.52,1.90),.17,.17,n=3,krumm=0)
        b.bogen([Vector((x,-.80+.5*t,1.30+.5*t**.7)) for t in np.linspace(0,1,7)],.09,.10,oben=(1,0,0))
    dielen(b,-1.12,1.12,-.98,.55,'balken',z=2.04,d=.06);R2=lambda h:dauben(b,(0,-.20,2.04),h,.60,.60,.58,20);Q=R2(.36);reif(b,(0,-.20,2.04),Q,.36,.2,n=20);reif(b,(0,-.20,2.04),Q,.36,.82,n=20);scheibe(b,(0,-.20,2.40),.585,6)
    b.dreh((0,-.20,2.405),[(.13,0),(.13,.03),(.10,.03)],'fels',12)
    v=[(-.36,-.56,2.98),(.36,-.56,2.98),(.36,.16,2.98),(-.36,.16,2.98)];u=[(-.07,-.27,2.52),(.07,-.27,2.52),(.07,-.13,2.52),(-.07,-.13,2.52)]
    for i in range(4):j=(i+1)%4;b.tafel([u[i],u[j],v[j],v[i]],'brett0',0,(.95,.9,.82));b.tafel([v[i],v[j],u[j],u[i]],'brett1',0,(.6,.56,.5));b.balken(v[i],v[j],.05,.05,'balken',n=1,krumm=0)
    for x in(-.40,.40):b.balken((x,-.60,2.04),(x,-.50,2.96),.05,.06,oben=(1,0,0),n=1,krumm=0);b.balken((x,.20,2.04),(x,.10,2.96),.05,.06,oben=(1,0,0),n=1,krumm=0)
    b.tafel([(-.31,-.51,2.90),(.31,-.51,2.90),(.31,.11,2.90),(-.31,.11,2.90)],'brot',0,(1.35,1.2,.85))
    # Mehlrutsche und Kasten
    b.balken((.55,-.62,2.02),(.62,-1.18,1.02),.20,.03,'diele',oben=(0,-.8,.4),n=2,krumm=0)
    for s in(-1,1):b.balken((.55+s*.11,-.62,2.05),(.62+s*.11,-1.18,1.05),.02,.10,'diele',oben=(0,-.8,.4),n=1,krumm=0)
    for x0,x1,y0,y1 in((.25,1.05,-1.35,-1.32),(.25,1.05,-1.0,-.97)):b.balken((x0,(y0+y1)/2,.30),(x1,(y0+y1)/2,.30),.03,.56,'brett',n=1,krumm=0)
    for x in(.26,1.04):b.balken((x,-1.35,.30),(x,-.97,.30),.03,.56,'brett',n=1,krumm=0)
    b.tafel([(.27,-1.33,.44),(1.03,-1.33,.44),(1.03,-.99,.44),(.27,-.99,.44)],'leinen',0,(1.5,1.46,1.35));b.kasten_koll((0,-.05,1.0),(2.2,1.5,2.0));b.kasten_koll((0,-.2,2.45),(1.2,1.2,.9));b.kasten_koll((.65,-1.16,.29),(.82,.40,.58))
# ================================================================ Wasserkante
@teil('pfahl','pfahl',(.36,.36,2.8),dict(balken=2),text='Rammpfahl unter einem Rasterpunkt, Oberkante z=-0,2')
def _(b):
    b.rohr([(0,0,-2.8),(.01,0,-1.9),(-.01,.01,-1.),(0,0,-.2)],.155,'rinde',12,(.62,.58,.52),0,True);b.kasten_koll((0,0,-1.5),(.3,.3,2.6))
@teil('pfahl_schwelle','pfahl',(2,.3,1.6),dict(balken=3),text='Schwelle zwischen zwei Pfählen mit Kreuzstrebe, für Wände über dem Wasser')
def _(b):
    b.balken((0,0,-.14),(2,0,-.14),.26,.28,n=5,krumm=0,enden=(1,1));b.balken((.12,-.10,-1.55),(1.88,-.10,-.35),.06,.14,oben=(0,-1,0),n=3,krumm=0) if 0 else b.balken((.12,-.13,-1.5),(1.88,-.13,-.36),.14,.055,'moos',oben=(0,-1,0),n=3,krumm=0);b.balken((1.88,.13,-1.5),(.12,.13,-.36),.14,.055,'moos',oben=(0,-1,0),n=3,krumm=0)
    b.kasten_koll((1,0,-.14),(2,.26,.28))
@teil('steg_feld','steg',(2,2,3),dict(bretter=6,balken=4),text='Steg über Wasser, Lauffläche z=0, Pfähle bis -2,8 m; in beide Richtungen reihbar')
def _(b):
    x=0.;ge=[b.U(.8,1.2) for _ in range(9)];su=sum(ge)
    if b.lod==2:b.tafel([(0,0,0),(2,0,0),(2,2,0),(0,2,0)],'balken2');b.tafel([(0,2,-.05),(2,2,-.05),(2,0,-.05),(0,0,-.05)],'balken1')
    else:
        for g in ge:w=2*g/su;b.balken((x+w/2,-.03+b.U(-.05,.02),-.026+b.U(-.004,.004)),(x+w/2,2.02+b.U(-.02,.05),-.026),w-.014,.052,'moos' if b.r.random()<.3 else 'balken',n=3,krumm=.0,ton=b.U(.85,1.2));x+=w
    for y in(.25,1.75):b.balken((0,y,-.16),(2,y,-.16),.16,.20,n=4,krumm=0,enden=(0,0));b.rohr([(1,y,-2.8),(1.01,y,-1.2),(1,y,-.24)],.12,'rinde',10,(.6,.56,.5),0,True)
    b.balken((1.1,.15,-1.3),(1.1,1.85,-.45),.05,.13,'moos',oben=(1,0,0),n=2,krumm=0);b.kasten_koll((1,1,-.12),(2,2,.24))
@teil('boot','moebel',(1.5,4.4,.9),dict(bretter=12,balken=3),text='Ruderboot, Kiel bei z=0, Bug nach -y; im Wasser 0,25 m eintauchen lassen',platz=[[0,.35,.42]])
def _(b):
    L=2.05
    def rumpf(t,q,innen=0): # t -1..1 längs, q 0 Kiel .. 1 Dollbord
        v=abs(t);voll=max(0,1-v**2.7)**.75;heck=.0;w=(.70*voll)*math.sin(min(1,q)*PI/2)**.72;h=.54+.20*v**2.2;kiel=.05+.20*max(0,v-.72)**1.4*2;return Vector((w-innen,t*L+.0,kiel+(h-kiel)*q**1.25))
    ns=6 if b.lod==0 else 4 if b.lod==1 else 2;nl=16 if b.lod==0 else 8 if b.lod==1 else 6
    for s in(-1,1):
        for k in range(ns):
            q0,q1=k/ns,(k+1)/ns
            for inn in(0,1):
                v=[];l=[];u=b.U(0,3)
                for i in range(nl+1):
                    t=-1+2*i/nl
                    for q,d in((q0,.014 if b.lod<2 else 0),(q1,0)):
                        p=rumpf(t,q);p.x=max(0,p.x+(d if not inn else -.022)) if abs(t)<.999 else 0;p.x*=s;v.append(p);l.append((u+i/nl*4.2,.02+(.17 if q==q0 else 0)))
                f=[[2*i,2*i+2,2*i+3,2*i+1] for i in range(nl)];f=f if (s>0)!=bool(inn) else [w[::-1] for w in f];to=b.U(.72,.98)*(.8 if inn else 1);b.netz(v,f,[[l[j] for j in w] for w in f],REIHEN['brett'][k%2] if k<ns-1 else 'gruen',(to,to*.96,to*.9))
        b.bogen([rumpf(t,1.0)*1+Vector((0,0,.015)) if s>0 else Vector((-rumpf(t,1.).x,rumpf(t,1.).y,rumpf(t,1.).z+.015)) for t in np.linspace(-1,1,17)],.055,.045,'balken')
        for y in(-.35,):b.rohr([(s*.70,y-.05,.56),(s*.72,y-.05,.68)],.012,'eisen',6,ab=2);b.rohr([(s*.70,y+.05,.56),(s*.72,y+.05,.68)],.012,'eisen',6,ab=2)
    for e in(-1,1):b.bogen([(0,e*L*(.80+.21*t),.02+.86*t**1.6) for t in np.linspace(0,1,8)],.075,.10,'balken',oben=(1,0,0))
    b.balken((0,-1.7,.03),(0,1.7,.03),.07,.07,'balken',n=5,krumm=0)
    for y in(-1.05,.0,1.05):x=rumpf(y/L,.72).x;b.balken((-x,y,.40),(x,y,.40),.24,.035,'diele',n=2,krumm=0)
    for y in np.linspace(-1.45,1.45,7):
        if b.lod<2:b.bogen([Vector((s_*rumpf(y/L,q).x-.03*s_*(q>0),y,rumpf(y/L,q).z+.02)) for s_,q in((-1,.95),(-1,.6),(-1,.3),(-1,.08),(1,.08),(1,.3),(1,.6),(1,.95))],.045,.03,'balken',oben=(0,1,0))
    for x in(-.16,.0,.16):b.balken((x,-1.2,.10),(x,1.2,.10),.15,.02,'brett',n=2,krumm=0)
    for s in(-1,1):b.rohr([(s*.25,-1.25,.47),(s*.30,.1,.47),(s*.33,1.1,.46)],.02,'diele0',7);b.balken((s*.33,1.1,.46),(s*.36,1.62,.45),.13,.022,'diele',n=2,krumm=0)
    b.kasten_koll((0,0,.36),(1.30,3.4,.62));b.kasten_koll((0,0,.45),(.5,4.1,.6))
@teil('netzgestell','kleinteil',(2.6,.7,1.9),dict(balken=2,tuch=3),text='Trockengestell mit Fischernetz und Schwimmern')
def _(b):
    for x in(-1.2,1.2):
        for s in(-1,1):b.balken((x,s*.32,0),(x-.0,-s*.05,1.85),.07,.07,oben=(1,0,0),n=3,krumm=.01)
    b.balken((-1.32,0,1.72),(1.32,0,1.72),.07,.07,n=4,krumm=.02);P=lambda a,c:Vector((-1.1+2.2*a,-.06-.34*c-.06*math.sin(a*11)*c,1.76-(1.35+.22*math.sin(a*8+1))*c+.04*math.sin(a*23)));n,m=(30,20) if b.lod==0 else (10,7) if b.lod==1 else (4,3);g=.004 if b.lod==0 else .007 if b.lod==1 else .012
    for i in range(n+1):b.rohr([P(i/n,j/8) for j in range(9)],g,'korb',3)
    for j in range(1,m+1):b.rohr([P(i/12,j/m) for i in range(13)],g,'korb',3)
    for i in range(9):b.kugel(P((i+.5)/9,1),.05,'brett0',8,.8,(1.,.75,.5),2)
    b.kasten_koll((0,0,.9),(2.5,.5,1.8))
DT={n:d for n,d in TEILE.items() if n not in _alt}
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True);baue(wahl(DT))
