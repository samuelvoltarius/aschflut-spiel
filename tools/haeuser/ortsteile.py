"""Bauteile und Geräte für die Häuser der gegründeten Orte (O41). blender -b -P ortsteile.py -- [Namen] [--teil i/n]
Ursprung wie in kleinteile.py: Bodenmitte, Wandstücke auf der Wandfläche (nach außen -y), Wandfelder am linken Knoten."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from stuecke import *
import teile as T
from kleinteile import kasten
ORTST={};teil=register(ORTST,gruppe='ortshaus')
# ---------------------------------------------------------------- Wandfelder: halbes Feld mit kleinem Fenster und Klappe
LU=(.27,.73,1.22,1.84) # Öffnung im 1 m breiten Feld
def luke(b,t=.11):
    x0,x1,z0,z1=LU;T.laibung(b,LU,t);T.fluegel(b,x0+.03,x1-.03,z0+.03,z1-.03,-.01,.036)
    b.balken((x0-.06,-t-.05,z0-.03),(x1+.06,-t-.05,z0-.03),.13,.05,'balken',n=2,krumm=.004)
    a=math.radians(62 if t<.15 else 50);w=(x1-x0+.06)/3;o=Vector((0,-t-.03,z1+.05));r=Vector((0,-math.sin(a),-math.cos(a)));nq=Vector((0,-math.cos(a),math.sin(a))) # Klappe, oben angeschlagen, mit Stock aufgestellt
    for i in range(3):x=x0-.03+w*(i+.5);p=o+Vector((x,0,0));b.balken(p,p+r*(z1-z0+b.U(.02,.05)),w-.006,.026,'gruen',oben=nq,n=2,krumm=0,ton=b.U(.88,1.08))
    for q in(.16,.50):p=o+r*q+nq*.022;b.balken(p+Vector((x0,0,0)),p+Vector((x1,0,0)),.07,.022,'gruen',oben=nq,n=1,krumm=0)
    for x in(x0+.05,x1-.05):p=o+nq*.018+Vector((x,0,0));b.balken(p,p+r*.30,.03,.008,'eisen',oben=nq,n=1,krumm=0,ab=2)
    p=o+r*.56;b.rohr([Vector((x1-.05,-t-.06,z0)),Vector((x1-.05,p.y+.01,p.z))],.011,'balken0',6,ab=2)
@teil('bohlen_luke_halb',(1,.24,3),dict(balken=3,glas=1,eisen=1),'1 m breit, kleines Fenster 0,46 x 0,62 mit Klappe')
def _(b):
    x1=1-K;T.rahmen(b,x1);h=(2.785-.215)/10
    for x in(LU[0]-.055,LU[1]+.055):b.balken((x,0,LU[2]-.10),(x,0,LU[3]+.10),.11,.215,oben=(0,-1,0),krumm=.0,n=3,enden=(0,0))
    T.riegel(b,LU[0]-.11,LU[1]+.11,LU[2]-.055,.11);T.riegel(b,LU[0]-.11,LU[1]+.11,LU[3]+.055,.11);o=(LU[0]-.10,LU[1]+.10,LU[2]-.10,LU[3]+.10)
    T.bohlen(b,K,o[0],.215,2.785);T.bohlen(b,o[1],x1,.215,2.785);T.bohlen(b,o[0],o[1],.215,o[2]);T.bohlen(b,o[0],o[1],o[3],2.785);luke(b);T.um_oeff(b,LU,x1=x1)
@teil('fachwerk_luke_halb',(1,.24,3),dict(balken=3,lehm=2,glas=1,eisen=1),'1 m breit, kleines Fenster mit Klappe')
def _(b):
    x1=1-K;T.rahmen(b,x1);T.riegel(b,K,x1,LU[2]-.07,.14);T.riegel(b,K,x1,LU[3]+.07,.14)
    for x in(LU[0]-.055,LU[1]+.055):T.ständer(b,x,LU[2]-.02,LU[3]+.02,.11)
    T.strebe(b,(.24,.24),(.76,LU[2]-.16),.13,.03);T.putzflaechen(b,K,x1,.2,LU[2]-.10);T.putzflaechen(b,K,x1,LU[3]+.10,2.8);T.putzflaechen(b,K,LU[0]-.06,LU[2],LU[3]);T.putzflaechen(b,LU[1]+.06,x1,LU[2],LU[3]);luke(b);T.um_oeff(b,LU,x1=x1)
@teil('stein_luke_halb',(1,.34,3),dict(stein=5,lehm=2,balken=1,glas=1,eisen=1),'1 m breit, kleines Fenster mit Klappe')
def _(b):T.steinwand(b,1-K,LU);luke(b,.17)
@teil('front_offen',(4,.3,3),dict(balken=3),'offene Front über vier Meter: Rähm mit Unterzug und Kopfbändern an den Eckpfosten')
def _(b):
    b.balken((K-.012,0,2.89),(4-K+.012,0,2.89),.24,.22,krumm=.0,enden=(0,0),n=7);b.balken((K-.012,-.02,2.68),(4-K+.012,-.02,2.68),.20,.20,krumm=.0,enden=(0,0),n=7)
    for s,x in((1,K),(-1,4-K)):b.bogen([Vector((x+s*(-.02+.80*t**1.35),0,1.78+.82*t**.8)) for t in np.linspace(0,1,8)],.13,.15,oben=(0,-1,0))
    b.kasten_koll((2,0,2.8),(3.7,.24,.4))
@teil('klebknagge',(.12,.42,.60),dict(balken=1),'Kragholz mit gebogener Strebe unter dem Klebdach; Ursprung auf der Wandachse, Oberkante z=0')
def _(b):b.balken((0,-.08,-.055),(0,-.42,-.055),.10,.11,n=2,krumm=0);b.balken((0,-.145,-.60),(0,-.145,-.10),.10,.06,oben=(0,-1,0),n=2,krumm=0);b.bogen([Vector((0,-.15-.22*t,-.53+.42*t**.7)) for t in np.linspace(0,1,7)],.08,.08,oben=(1,0,0))
# ---------------------------------------------------------------- Baustelle: gemeinsamer Satz für den Grundriss 4 x 4 m
HB=dict(balken=3)
def seil(b,p,r=.09):
    """Strick um einen Gerüstknoten."""
    if b.lod<2:b.rohr([Vector(p)+Vector((r*math.cos(t),r*math.sin(t),.035*math.sin(t*.5))) for t in np.linspace(0,4*PI if b.lod==0 else 2*PI,17 if b.lod==0 else 7)],.013,'korb',5 if b.lod==0 else 3)
@teil('roh_wand',(2,.24,3),HB,'offenes Fachwerk ohne Gefache')
def _(b):T.rahmen(b);T.riegel(b,K,G-K,1.18);T.ständer(b,1.,1.26,2.78);T.strebe(b,(.24,.24),(1.72,1.10));T.FEST(b)
@teil('roh_flecht',(2,.24,3),dict(balken=3,korb=2,lehm=1),'Fachwerk mit Flechtwerk, unten schon mit Lehm beworfen')
def _(b):
    T.rahmen(b);T.riegel(b,K,G-K,1.18);T.ständer(b,1.,1.26,2.78);T.strebe(b,(1.76,.24),(.28,1.10),bauch=-.06);T.putzflaechen(b,K,G-K,.2,1.12)
    n=11 if b.lod==0 else 7 if b.lod==1 else 4
    for x0,x1,o in((K+.02,.92,2.74),(1.08,G-K-.02,2.05)):
        st=np.linspace(x0+.06,x1-.06,5)
        for x in st:b.balken((x,0,1.24),(x,0,2.80),.035,.035,'balken0',n=2,krumm=.006)
        for j in range(int((o-1.27)/.052) if b.lod==0 else int((o-1.27)/.10)): # Ruten laufen abwechselnd vor und hinter den Staken
            z=1.28+j*(.052 if b.lod==0 else .10)+b.U(-.006,.006);g=1 if j%2 else -1;m=(9 if b.lod==0 else 5)
            b.rohr([Vector((x0+(x1-x0)*i/(m-1),g*.030*math.cos(PI*4*i/(m-1)),z+b.U(-.005,.005))) for i in range(m)],b.U(.017,.024) if b.lod==0 else .036,'balken%d'%(j%3),5 if b.lod==0 else 3)
    T.FEST(b)
@teil('roh_oeffnung',(2,.24,3),dict(balken=5,lehm=2),'verputztes Fachwerk, Fensteröffnung noch leer')
def _(b):
    o=T.FO;T.rahmen(b);T.riegel(b,K,G-K,o[2]-.08);T.riegel(b,K,G-K,o[3]+.08)
    for x in(o[0]-.085,o[1]+.085):T.ständer(b,x,.22,2.78)
    T.putzflaechen(b,K,G-K,.2,2.8,o);T.um_oeff(b,o)
@teil('roh_halb',(1,.24,3),HB,'offenes Fachwerk, 1 m breit')
def _(b):T.rahmen(b,1-K);T.riegel(b,K,1-K,1.18,.14);T.strebe(b,(.24,.24),(.76,1.08),.13,.03);T.FEST(b,x1=1-K)
@teil('roh_tuer',(2,.24,3),HB,'offenes Fachwerk mit Türöffnung 1,10 x 2,20 m')
def _(b):
    o=T.TO;T.rahmen(b,oeff=o,schwelle=False);T.riegel(b,K,G-K,o[3]+.08)
    for x in(o[0]-.085,o[1]+.085):T.ständer(b,x,.0,2.78)
    T.um_oeff(b,o)
@teil('roh_tuerputz',(2,.24,3),dict(balken=5,lehm=2),'verputztes Fachwerk, Türöffnung leer; eigener Name, damit die Fernstufe die Öffnung behält')
def _(b):
    o=T.TO;T.rahmen(b,oeff=o,schwelle=False);T.riegel(b,K,G-K,o[3]+.08)
    for x in(o[0]-.085,o[1]+.085):T.ständer(b,x,.0,2.78)
    T.putzflaechen(b,K,G-K,.2,2.8,o);T.um_oeff(b,o)
@teil('roh_dachstuhl',(4,2,2.6),HB,'halber Dachstuhl über 4 x 4 m: Sparren, Pfette, unten erste Latten; zweite Hälfte um 180 Grad gedreht')
def _(b):
    D=T.D
    for i,x in enumerate((.0,.8,1.6,2.4,3.2,4.0)):
        T.sparren(b,x,-.52,2*SL-.02,(1,0))
        if i%2 and b.lod<2:n=D(0,1,1)-D(0,1,0);b.balken(D(x-.09,1.25*SL,.06),D(x-.09,1.25*SL,.06)+Vector((0,1.5,0)),.05,.14,oben=(0,0,1),n=2,krumm=0) # Kehlbalken
    b.balken((-.12,0,.07),(4.12,0,.07),.18,.16,n=5,krumm=0);b.balken((-.12,1.985,2.40),(4.12,1.985,2.40),.07,.20,n=5,krumm=0)
    n=D(0,1,1)-D(0,1,0)
    for j in range(5):s=-.42+j*.27;l=4.06 if j<3 else 4.06-j*.55;b.balken(D(-.06,s,.145),D(l,s,.145),.055,.032,'brett0',oben=n,n=2,krumm=0)
@teil('roh_boden',(4,4,.3),dict(balken=2,lehm=1,stein=1),'Schüttung und Lagerhölzer im Sockel, vor den Dielen')
def _(b):
    b.feld((.12,.12,-.26),X,Y,3.76,3.76,'lehm',teil=.3 if b.lod==0 else .6,beule=.02,mass=1.4,ton=(.52,.44,.36))
    for i in range(6):y=.35+i*.66;b.balken((.05,y,-.13),(3.95,y,-.13),.16,.17,n=4,krumm=.01)
    if b.lod<2:
        for i in range(26 if b.lod==0 else 9):b.stein((b.U(.3,3.7),b.U(.3,3.7),-.23),(b.U(.08,.18),b.U(.08,.16),b.U(.05,.10)),n=2,moos=0)
    b.kasten_koll((2,2,-.1),(4,4,.2))
@teil('bau_schnur',(4.4,4.4,.5),dict(balken=1,korb=1),'Fluchtschnur an vier Pflöcken über dem Sockel')
def _(b):
    e=[(-.30,-.30),(4.30,-.30),(4.30,4.30),(-.30,4.30)]
    for x,y in e:b.balken((x,y,-1.),(x+b.U(-.02,.02),y,.24),.055,.055,'balken0',n=2,krumm=.004)
    for i in range(4):p,q=Vector((*e[i],.17)),Vector((*e[(i+1)%4],.17));b.rohr([p.lerp(q,t)+Vector((0,0,-.05*math.sin(PI*t))) for t in np.linspace(0,1,7 if b.lod==0 else 3)],.007 if b.lod==0 else .010,'leinen',4 if b.lod==0 else 3)
@teil('bau_geruest',(4,.55,4.6),dict(balken=2,bretter=2,korb=1),'Baugerüst vor einer 4 m langen Wand: Stangen, zwei Bretterlagen, Stricke, Leiter; Ursprung am linken Knoten auf der Wandachse')
def _(b):
    y=-.49
    for x in(.12,2.,3.88):b.balken((x,y,-1.),(x+b.U(-.02,.02),y+.01,3.55),.085,.085,'balken%d'%b.r.randrange(3),n=4,krumm=.012)
    for z in(1.42,2.60):
        b.balken((-.10,y+.075,z),(4.10,y+.075,z+b.U(-.02,.02)),.07,.07,'balken1',n=4,krumm=.01)
        for x in(.18,2.06,3.82):b.balken((x,y-.05,z+.065),(x,-.12,z+.065),.065,.06,'balken2',n=2,krumm=0);seil(b,(x-.05,y+.02,z+.01))
        for i,(a,c) in enumerate(((-.05,2.3),(1.9,4.05)) if z<2 else ((.0,2.2),)):
            for q in(.105,.265):b.balken((a+b.U(-.04,.04),y+q,z+.118+.03*i),(c+b.U(-.05,.05),y+q,z+.118+.03*i),.15,.03,'brett%d'%b.r.randrange(2),n=2,krumm=0)
    b.balken((.2,y+.06,-.4),(1.95,y+.06,1.35),.06,.06,'balken0',n=2,krumm=.008);b.balken((-.05,y+.06,3.30),(4.05,y+.06,3.28),.055,.055,'balken0',n=3,krumm=.012)
    for x in(3.05,3.42):b.balken((x,y-.01,-1.),(x,y-.01,3.35),.055,.05,'balken1',n=3,krumm=.004)
    for i in range(15 if b.lod<2 else 7):z=-.72+i*(.28 if b.lod<2 else .56);b.balken((3.03,y-.015,z),(3.44,y-.015,z),.035,.035,'balken0',n=1,krumm=0)
@teil('bau_saegebock',(1.9,.7,.95),dict(balken=2,eisen=1),'zwei Böcke mit angesägtem Balken und Beil')
def _(b):
    for x in(-.55,.55):
        for s in(-1,1):b.balken((x+s*.02,-.30*s,0),(x+s*.02,.17*s,.86),.07,.06,oben=(1,0,0),n=2,krumm=0)
        b.balken((x,-.20,.28),(x,.20,.28),.05,.05,n=1,krumm=0)
    b.balken((-.95,.0,.72),(.95,.02,.72),.17,.17,n=4,krumm=.004)
    b.balken((-.10,-.03,.83),(.32,-.02,1.10),.035,.045,'balken0',n=2,krumm=.004);b.balken((-.17,-.03,.80),(-.02,-.03,.845),.022,.13,'eisen',oben=(.3,0,1),n=1,krumm=0)
    b.kasten_koll((0,0,.4),(1.9,.6,.8))
def balkenstapel(b,reihen):
    for x in(-.5,.5):b.balken((x,-.36,.045),(x,.36,.045),.09,.09,'balken0',n=1,krumm=0)
    z=.09
    for i,k in enumerate(reihen):
        for j in range(k):y=(j-(k-1)/2)*.165;b.balken((-.73+b.U(-.02,.05),y,z+.075),(.73+b.U(-.05,.02),y+b.U(-.01,.01),z+.075),.155,.15,'balken%d'%b.r.randrange(6),n=3 if b.lod<2 else 1,krumm=.004)
        z+=.152
def steinhaufen(b,lagen):
    z=0
    for nx,ny in lagen:
        for i in range(nx):
            for j in range(ny):
                w=1.36/6;b.stein(((i-(nx-1)/2)*w+b.U(-.012,.012),(j-(ny-1)/2)*.215+b.U(-.012,.012),z+.085),(w*b.U(.88,.99),b.U(.18,.21),b.U(.15,.17)),n=3 if b.lod==0 else 2,moos=.06)
        z+=.158
for n_,r_,t_ in(('halb',(4,),'eine Lage'),('voll',(4,4,3),'drei Lagen')):
    @teil('bau_balken_'+n_,(1.5,.75,.6),dict(balken=5),'Balkenstapel für den Ablageplatz, '+t_)
    def _(b,r_=r_):balkenstapel(b,r_)
for n_,r_,t_ in(('halb',((5,3),),'eine Lage'),('voll',((6,4),(5,3),(4,2)),'drei Lagen')):
    @teil('bau_steine_'+n_,(1.4,.9,.5),dict(stein=6),'behauene Steine für den Ablageplatz, '+t_)
    def _(b,r_=r_):steinhaufen(b,r_)
@teil('bau_moertel',(.95,.62,.35),dict(brett=2,lehm=1,balken=1),'Mörteltrog mit Hacke')
def _(b):
    for s in(-1,1):b.balken((-.45,s*.27,.13),(.45,s*.27,.13),.03,.24,'brett0',n=1,krumm=0);b.balken((s*.45,-.27,.13),(s*.45,.27,.13),.03,.24,'brett1',n=1,krumm=0)
    b.balken((-.45,0,.02),(.45,0,.02),.54,.035,'brett0',n=1,krumm=0);b.feld((-.43,-.25,.17),X,Y,.86,.50,'putz',teil=.09 if b.lod==0 else .25,beule=.022,mass=1.6,ton=(.86,.82,.74))
    b.balken((.10,.02,.15),(.62,.20,.95),.032,.032,'balken0',n=3,krumm=.006);b.balken((.02,-.05,.17),(.17,.08,.17),.16,.012,'eisen',n=1,krumm=0)
    b.kasten_koll((0,0,.13),(.93,.58,.26))
# ---------------------------------------------------------------- Anbauten: Laube, Stall, Hofzaun
@teil('laubentritt',(2,1,1),dict(stein=5),'drei Tritte im Grundriss der Laube, Oberkante der Laube z=0 bei y=1; reicht bis z=-1')
def _(b):
    for i in range(3):
        z=-.18*(i+1);y=.83-.33*i;x=.24
        while x<1.75:w=min(b.U(.45,.75),1.76-x);w=1.76-x if 1.76-x-w<.3 else w;b.stein((x+w/2,y,z-.12),(w-.012,.37,.24),rund=.07,n=3,moos=.5,beule=.045);x+=w
        b.balken((.24,y,(z-1.1)/2-.1),(1.76,y,(z-1.1)/2-.1),.33,1-(-z)-.14,'lehm',oben=(0,0,1),n=1,krumm=0,fase=0,enden=(0,0))
    b.kasten_koll((1,.5,-.6),(1.5,1,.7))
for T_ in(2,):
    for art_ in('fachwerk','bretter'):
        @teil(f'giebel_{art_}_{T_}',(T_,.24,T_/2*STEIG+.35),dict(balken=1,bretter=2),'schmaler Giebel für Anbauten von 2 m Tiefe')
        def _(b,T_=T_,art_=art_):T.giebel(b,T_,art_)
def zaunpfosten(b,x,h=1.12):b.balken((x,0,-.85),(x+b.U(-.02,.02),b.U(-.02,.02),h),.12,.12,'balken%d'%b.r.randrange(4),n=4,krumm=.012)
@teil('hofzaun',(2,.16,1.1),dict(balken=3),'Hofzaun mit gespaltenen Stangen, Pfosten reichen 0,85 m in die Erde; Ursprung am linken Pfosten')
def _(b):
    zaunpfosten(b,.0);zaunpfosten(b,1.0,1.06)
    for z in(.26,.60,.94):b.balken((-.05,-.075,z+b.U(-.03,.03)),(2.05,-.075,z+b.U(-.03,.03)),.055,.11,'balken%d'%b.r.randrange(4),n=5,krumm=.02)
    b.kasten_koll((1,0,.5),(2,.14,1.1))
@teil('hofpfosten',(.14,.14,1.2),dict(balken=1),'einzelner Zaunpfosten für Ecke und Ende')
def _(b):zaunpfosten(b,.0,1.16);b.kasten_koll((0,0,.5),(.14,.14,1.1))
@teil('hofgatter',(2,.16,1.3),dict(balken=3,eisen=1),'zweiflügeliges Gatter zwischen zwei Pfosten, geschlossen')
def _(b):
    zaunpfosten(b,.0,1.34);b.balken((-.0,0,-.8),(-.0,0,.1),.15,.15,'balken1',n=1,krumm=0)
    for x0,x1,s in((.09,.985,1),(1.015,1.91,-1)):
        for z in(.24,.60,.96):b.balken((x0,-.02,z),(x1,-.02,z),.04,.10,'brett0',n=2,krumm=.004)
        for x in(x0+.04,x1-.04):b.balken((x,-.05,.14),(x,-.05,1.08),.04,.085,'brett1',oben=(0,-1,0),n=1,krumm=0)
        p,q=((x0+.05,-.055,.24),(x1-.06,-.055,.94)) if s>0 else((x1-.05,-.055,.24),(x0+.06,-.055,.94));b.balken(p,q,.035,.085,'brett0',oben=(0,-1,0),n=1,krumm=0)
    if b.lod<2:b.balken((.86,-.085,.80),(1.14,-.085,.80),.03,.06,'eisen',n=1,krumm=0)
    b.kasten_koll((1,0,.55),(1.9,.14,1.1))
@teil('raufe',(1.5,.55,1.4),dict(balken=3,stroh=2),'Heuraufe an der Wand; Ursprung auf der Wandfläche, Bodenhöhe')
def _(b):
    for z,y in((.62,-.14),(1.18,-.46)):b.balken((-.72,y,z),(.72,y,z),.07,.07,'balken0',n=3,krumm=.01)
    for i in range(10 if b.lod<2 else 5):x=-.66+i*1.32/(9 if b.lod<2 else 4);b.balken((x,-.14,.62),(x,-.46,1.18),.035,.035,'balken1',n=1,krumm=0)
    for s in(-1,1):b.balken((s*.68,-.02,1.18),(s*.68,-.48,1.18),.06,.06,'balken0',n=1,krumm=0)
    n=16 if b.lod==0 else 8;b.flaeche(lambda a,c:(.66*math.cos(a*2*PI)*(1-c*c)**.4*(1+.1*nn(a*9,c*3)),-.27+.19*math.sin(a*2*PI)*(1-c*c)**.4,.72+.68*c+.05*nn(a*6,c*4,2)),n*2,8 if b.lod==0 else 4,'stroh',lambda a,c:(a*2.4,.05+(1-c)*.7),(1.1,1.05,.92))
    b.kasten_koll((0,-.25,.7),(1.44,.5,1.4))
# ---------------------------------------------------------------- geschnitzte Schilder an kurzem Wandarm
def platte(b,pts,d0,d1,stoff,ton=(1,1,1)):
    """Vieleck (y,z), gegen den Uhrzeigersinn von +x gesehen, zwischen x=d0 und x=d1."""
    f=[(d1,y,z) for y,z in pts];h=[(d0,y,z) for y,z in pts];b.tafel(f,stoff,1,ton);b.tafel(h[::-1],stoff,1,ton)
    for i in range(len(pts)):j=(i+1)%len(pts);b.tafel([f[i],h[i],h[j],f[j]],stoff,1,tuple(.86*q for q in ton))
def kreis(cy,cz,r,n=18,ry=None):return [(cy+(ry or r)*math.cos(t),cz+r*math.sin(t)) for t in np.linspace(0,2*PI,n+1)[:-1]]
YS,ZS=-.42,.02
def arm(b):
    b.balken((0,-.015,.10),(0,-.015,.62),.06,.026,'eisen',oben=(0,1,0),n=1,krumm=0);b.rohr([(0,.0,.50),(0,-.30,.50),(0,-.66,.50),(0,-.71,.53),(0,-.68,.57),(0,-.64,.56)],.013,'eisen',8);b.rohr([(0,-.0,.18),(0,-.08,.20),(0,-.22,.31),(0,-.32,.48)],.010,'eisen',6)
    for y in(YS-.16,YS+.16):b.rohr([(0,y,.50),(0,y,ZS+.27)],.006,'eisen',5,ab=2)
def brett_(b,form):platte(b,[(YS+y,ZS+z) for y,z in form],-.018,.018,'diele0',(.62,.58,.55))
def beid(b,pts,stoff,ton=(1,1,1),d=.034):
    q=[(YS+y,ZS+z) for y,z in pts];platte(b,q,.012,d,stoff,ton);platte(b,q,-d,-.012,stoff,ton)
OVAL=kreis(0,0,.27,20,.25)
def zunftschild(name,text):
    def d(f):
        @teil('zunft_'+name,(.08,.72,.95),dict(bretter=1,eisen=1),text+'; geschnitzt, beidseitig, kurzer Wandarm, Ursprung an der Wand')
        def _(b):arm(b);brett_(b,OVAL);[b.rohr([(s*.018,YS+.245*math.cos(t),ZS+.265*math.sin(t)) for t in np.linspace(0,2*PI,21)],.010,'messing',5,ab=2) for s in(-1,1)];f(b)
    return d
@zunftschild('krug','Gasthaus: Bierkrug')
def _(b):
    beid(b,[(-.10,-.16),(.10,-.16),(.115,-.13),(.095,.0),(.105,.09),(-.105,.09),(-.095,.0),(-.115,-.13)],'diele1',(1.15,.95,.72));beid(b,[(-.115,.085),(.115,.085),(.13,.12),(.10,.155),(.05,.145),(.0,.175),(-.05,.15),(-.10,.16),(-.13,.12)],'leinen',(1.35,1.32,1.25),.040)
    for s in(-1,1):b.rohr([(s*.026,YS+y,ZS+z) for y,z in((.095,.06),(.16,.055),(.18,-.01),(.16,-.08),(.10,-.09))],.014,'diele1',7);[b.rohr([(s*.036,YS-.10,ZS+z),(s*.036,YS+.10,ZS+z)],.006,'eisen',5,ab=2) for z in(-.10,.04)]
@zunftschild('hammer','Werkstatt: Hammer und Hobel')
def _(b):
    beid(b,[(-.15,-.17),(-.115,-.19),(.09,.10),(.05,.125)],'diele1',(1.1,.95,.8));beid(b,[(-.03,.13),(.10,.03),(.17,.115),(.145,.16),(.06,.20),(.02,.195)],'eisen',(1.5,1.5,1.5),.044)
    beid(b,[(-.02,-.16),(.17,-.16),(.17,-.085),(.11,-.08),(.09,-.03),(.065,-.03),(.06,-.08),(-.02,-.085)],'brett0',(1.1,.85,.55),.040)
@zunftschild('honig','Imkerei: Bienenkorb')
def _(b):
    for i,(r,z) in enumerate(((.15,-.15),(.155,-.10),(.15,-.05),(.135,.0),(.11,.05),(.075,.095),(.035,.13))):
        for s in(-1,1):b.rohr([(s*.03,YS-r,ZS+z),(s*.045,YS,ZS+z),(s*.03,YS+r,ZS+z)],.027,'wachs',7,(1.0,.78,.40))
    for y,z in((.19,.10),(-.18,.14),(-.19,-.02)):[b.kugel((s*.03,YS+y,ZS+z),.018,'messing',6,1,(1.1,.9,.3),2) for s in(-1,1)]
    beid(b,kreis(0,-.135,.026,8),'kohle',(1,1,1),.075)
@zunftschild('schuh','Gerberei und Schuhmacher: Stiefel')
def _(b):beid(b,[(-.17,-.17),(.10,-.17),(.105,.0),(.10,.17),(-.02,.17),(-.025,.02),(-.06,-.05),(-.15,-.08),(-.185,-.12)],'leder',(1.5,1.35,1.2),.042);beid(b,[(-.18,-.20),(.03,-.20),(.03,-.185),(.05,-.185),(.05,-.205),(.11,-.205),(.11,-.165),(-.18,-.165)],'balken0',(.6,.6,.6),.048);beid(b,[(-.03,.13),(.11,.13),(.11,.18),(-.03,.18)],'leder',(2.,1.7,1.4),.050)
@zunftschild('brezel','Backhaus: Brezel')
def _(b):
    P=[(.05,-.02),(-.06,.05),(-.15,.08),(-.18,-.0),(-.14,-.10),(-.05,-.155),(.0,-.16),(.05,-.155),(.14,-.10),(.18,.0),(.15,.08),(.06,.05),(-.05,-.02)]
    for s in(-1,1):b.rohr([(s*.030,YS+y,ZS-z) for y,z in P],lambda t:.017+.016*math.sin(PI*t),'brot',8,(1.05,.85,.7))
@zunftschild('wache','Wachhaus: Schild mit Schwert')
def _(b):
    F=[(0,-.20),(.09,-.12),(.145,.0),(.15,.16),(.0,.18),(-.15,.16),(-.145,.0),(-.09,-.12)];beid(b,F,'eisen',(1.4,1.4,1.4),.030);beid(b,[(y*.86,z*.86) for y,z in F],'rot',(1.0,.9,.9),.040);beid(b,[(-.014,-.12),(.0,-.15),(.014,-.12),(.014,.06),(-.014,.06)],'messing',(1.2,1.15,1.0),.050);beid(b,[(-.06,.06),(.06,.06),(.06,.08),(-.06,.08)],'messing',(1,1,1),.054);beid(b,[(-.011,.08),(.011,.08),(.011,.13),(-.011,.13)],'leder',(1,1,1),.050)
@zunftschild('blatt','Heilhaus: grüner Zweig über dem Mörser')
def _(b):
    beid(b,[(-.055,-.20),(.055,-.20),(.045,-.175),(.09,-.12),(.11,-.04),(-.11,-.04),(-.09,-.12),(-.045,-.175)],'fels',(1.25,1.25,1.2),.042)
    for s in(-1,1):b.rohr([(s*.034,YS,ZS-.03),(s*.034,YS+.01,ZS+.18)],.006,'gruen',5,(1,1.1,.7))
    for y,z,w in((0,.15,90),(.045,.10,35),(-.045,.09,145),(.05,.035,25),(-.05,.03,155)):
        c,d=math.cos(math.radians(w)),math.sin(math.radians(w));beid(b,[(y+c*p-d*q,z+d*p+c*q) for p,q in((-.05,0),(-.01,-.026),(.03,-.022),(.07,0),(.03,.022),(-.01,.026))],'gruen',(.85,1.35,.60),.040)
# ---------------------------------------------------------------- Werkstatt
@teil('hobelbank',(1.6,.62,1.0),dict(balken=3,bretter=2,eisen=1),'Hobelbank mit Zange, Hobel und Spänen; Rückseite an der Wand')
def _(b):
    for y in(-.18,.05):b.balken((-.8,y,.80),(.8,y,.80),.225,.085,'diele',n=3,krumm=0)
    b.balken((-.8,.24,.79),(.8,.24,.79),.13,.03,'brett',n=2,krumm=0);b.balken((-.8,.30,.83),(.8,.30,.83),.022,.11,'brett',n=2,krumm=0)
    for x in(-.62,.62):
        for y in(-.21,.22):b.balken((x,y,0),(x,y,.76),.09,.08,oben=(0,-1,0),n=2,krumm=0)
        b.balken((x,-.24,.10),(x,.26,.10),.075,.08,n=1,krumm=0);b.balken((x,-.24,.70),(x,.26,.70),.075,.08,n=1,krumm=0)
    b.balken((-.62,0,.16),(.62,0,.16),.05,.10,n=2,krumm=0);b.balken((-.60,0,.22),(.60,0,.22),.40,.022,'brett',n=2,krumm=0)
    b.balken((-.60,-.345,.71),(-.20,-.345,.71),.055,.24,'balken',n=1,krumm=0);b.rohr([(-.40,-.32,.70),(-.40,-.47,.70)],.022,'brett0',8);b.rohr([(-.52,-.45,.70),(-.28,-.45,.70)],.011,'brett0',6,ab=2)
    b.balken((.10,-.12,.875),(.40,-.10,.875),.07,.065,'brett0',n=1,krumm=0);b.tafel([(.24,-.145,.91),(.24,-.08,.91),(.20,-.08,1.0),(.20,-.145,1.0)],'eisen');b.tafel([(.24,-.145,.91),(.20,-.145,1.0),(.20,-.08,1.0),(.24,-.08,.91)],'eisen');b.rohr([(.34,-.11,.90),(.35,-.11,.95),(.38,-.11,.96)],.013,'brett0',6,ab=2)
    b.balken((-.35,.02,.858),(.62,.04,.858),.16,.03,'brett0',n=2,krumm=0,ton=1.15)
    if b.lod<2:
        for i in range(14 if b.lod==0 else 6):
            p=Vector((b.U(-.1,.75),b.U(-.60,-.05),.015));r_=b.U(.025,.045);b.rohr([p+Vector((r_*math.cos(t)*(1-.05*t),.012*t,r_*(1+math.sin(t)*(1-.05*t)))) for t in np.linspace(0,7,9 if b.lod==0 else 5)],.007,'brett0',4,(1.35,1.15,.85))
    b.kasten_koll((0,0,.44),(1.6,.62,.88))
# ---------------------------------------------------------------- Ackerhof
def garbe(b,x,y,h=1.0,dreh=0.,n=None):
    s=b.eigen().random()*9;kx,ky=.05*math.cos(dreh),.05*math.sin(dreh)
    def fn(a,c):
        w=a*2*PI;z=c*h;t=z/h;r=(.17-.10*math.sin(min(1,t/.55)*PI/2) if t<.55 else .07+.13*((t-.55)/.45)**.8)*(1+.13*math.sin(w*9+s)+.05*math.sin(w*17-s));return(x+kx*t*2+r*math.cos(w),y+ky*t*2+r*math.sin(w),z*(1+.025*math.sin(w*11+s) if t>.9 else 1))
    b.flaeche(fn,26,10,'stroh',lambda a,c:(a*.9,.04+(1-c)*.9),(1.75,1.55,1.05));o=[fn(a,1) for a in np.linspace(0,1,27)[:-1]];b.tafel(o,'stroh',ton=(1.5,1.25,.75))
    b.rohr([(x+kx*1.1+.085*math.cos(t),y+ky*1.1+.085*math.sin(t),h*.55) for t in np.linspace(0,2*PI,11)],.016,'stroh',5,(1.3,1.1,.7))
    if b.lod<2: # Ähren
        for i in range(22 if b.lod==0 else 8):
            a=i/(22 if b.lod==0 else 8);p=Vector(fn(a,.97));d=Vector((p.x-x,p.y-y,0))*b.U(.3,.9);q=p+d+O*b.U(.05,.15);b.rohr([p,p+(q-p)*.55,q],lambda t:.013*(1-.75*t)+.002,'stroh',5,(1.9,1.6,.95))
@teil('garben',(1.0,.7,1.15),dict(stroh=2),'drei Korngarben, aneinandergelehnt')
def _(b):garbe(b,-.25,.05,1.0,0);garbe(b,.24,.07,1.04,PI);garbe(b,.0,-.14,.96,PI/2);b.kasten_koll((0,0,.5),(.8,.5,1.))
@teil('handmuehle',(.8,.8,1.05),dict(stein=2,balken=1),'Handmühle: Läufer mit Kurbelstock auf Holzgestell, Mehltrog')
def _(b):
    for a in(45,135,225,315):c,d=math.cos(math.radians(a)),math.sin(math.radians(a));b.balken((c*.36,d*.36,0),(c*.30,d*.30,.60),.09,.09,oben=(1,0,0),n=1,krumm=0)
    b.dreh((0,0,.56),[(1e-4,0),(.42,0),(.42,.09),(.385,.09),(.385,.05),(1e-4,.05)],'brett1',22);b.dreh((0,0,.61),[(1e-4,0),(.33,0),(.335,.02),(.335,.13),(.32,.145),(1e-4,.145)],'fels',22);b.dreh((0,0,.765),[(.05,0),(.32,0),(.33,.02),(.33,.12),(.30,.15),(.10,.165),(.06,.13),(.05,.05),(1e-4,.05)],'fels',22,(1.12,1.1,1.05))
    b.rohr([(.24,0,.88),(.24,0,1.13)],.018,'diele0',7);b.balken((.02,-.37,.50),(.02,-.62,.42),.18,.025,'brett0',n=1,krumm=0);b.dreh((0,-.62,0),[(1e-4,.02),(.15,.0),(.19,.24),(.175,.24),(.14,.17),(1e-4,.17)],'brett0',14);b.dreh((0,-.62,.17),[(.14,0),(.08,.05),(1e-4,.07)],'leinen',10,(1.5,1.48,1.42),ab=2);b.kasten_koll((0,-.1,.45),(.8,.95,.9))
# ---------------------------------------------------------------- Heim
@teil('banner',(.52,.12,1.5),dict(tuch=1,balken=1),'Tuch neben der Tür, Leinen, im Spiel mit der gewählten Farbe zu tönen; Ursprung an der Wand, oben')
def _(b):
    b.rohr([(-.30,-.07,0),(.30,-.07,0)],.016,'diele0',8);[b.kugel((s*.31,-.07,0),.028,'messing',7) for s in(-1,1)]
    for s in(-1,1):b.rohr([(s*.22,0,.03),(s*.22,-.07,.03),(s*.22,-.085,.0)],.008,'eisen',5,ab=2)
    F=lambda a,c:((a-.5)*.50*(1-.03*c),-.085-.012*math.sin(a*11+c*2)*min(1,c*3)-.02*c,-.0-c*(1.32+.12*(abs(a-.5)*2-.5)))
    b.flaeche(F,14,14,'leinen',lambda a,c:(a*.5,.01+.33*c));b.flaeche(lambda a,c:(lambda p:(p[0],p[1]+.006,p[2]))(F(1-a,c)),14,14,'leinen',lambda a,c:(a*.5,.01+.33*c),(.85,)*3)
    for c in(.10,.90):b.flaeche(lambda a,d:(lambda p:(p[0],p[1]-.003,p[2]))(F(a,c+d*.035-.017)),14,1,'leinen',lambda a,d:(a*.5,.4+.02*d),(1.9,1.65,1.1))
# ---------------------------------------------------------------- Imkerei
def klotzbeute(b,x,y,h=1.0,r=.24):
    s=b.eigen().random()*9;b.flaeche(lambda a,c:(x+(r+.012*math.sin(a*6*PI+s))*math.cos(a*2*PI),y+(r+.012*math.sin(a*8*PI+s))*math.sin(a*2*PI),.16+c*h),18,5,'rinde',lambda a,c:(a*1.5,.005+.2*c if 1 else 0),(1.35,1.2,1.0))
    for k in range(3):a=k*2.1+.5;b.stein((x+.15*math.cos(a),y+.15*math.sin(a),.08),(.2,.18,.17),rund=.3,n=2,moos=.2)
    b.dreh((x,y,.16+h),[(r+.09,-.02),(r+.10,.02),(r*.55,.19),(1e-4,.27)],'stroh',16,(1.35,1.2,.85));b.dreh((x,y,.14+h),[(1e-4,0),(r+.09,.0)],'stroh',16,(.6,.55,.45))
    b.balken((x-.085,y-r-.012,.38),(x-.085,y-r-.012,.98),.15,.03,'diele0',oben=(0,-1,0),n=2,krumm=0);b.balken((x+.075,y-r-.006,.38),(x+.075,y-r-.006,.98),.14,.03,'diele1',oben=(0,-1,0),n=2,krumm=0)
    for z in(.50,.62):b.dreh((x,y-r-.032,z),[(.018,0),(.018,.006),(1e-4,.006)],'kohle',8,achse=(0,-1,0),ab=2)
    b.balken((x-.10,y-r-.07,.455),(x+.10,y-r-.07,.455),.09,.018,'brett0',n=1,krumm=0,ab=2)
@teil('klotzbeuten',(1.4,.6,1.45),dict(balken=2,stroh=1),'zwei Klotzbeuten mit Strohhaube auf Steinen, Fluglöcher nach -y')
def _(b):klotzbeute(b,-.36,0,.98);klotzbeute(b,.36,.03,.84,.22);b.kasten_koll((0,0,.6),(1.2,.5,1.2))
@teil('kerzengestell',(1.1,.35,1.45),dict(balken=1,wachs=2),'gezogene Kerzen an Stäben, darunter Wachstrog')
def _(b):
    for s in(-1,1):b.balken((s*.52,-.14,0),(s*.52,.0,1.42),.05,.05,oben=(1,0,0),n=1,krumm=0);b.balken((s*.52,.14,0),(s*.52,.0,1.42),.05,.05,oben=(1,0,0),n=1,krumm=0)
    for z,y in((1.40,0),(1.02,-.0)):
        b.rohr([(-.56,y,z),(.56,y,z)],.016,'diele0',7)
        for i in range(9):x=-.42+.105*i;L=b.U(.20,.27);b.rohr([(x,y,z),(x,y-.018,z-.06)],.003,'leinen',4,ab=2);b.rohr([(x,y-.018,z-.05),(x,y-.018,z-.09),(x,y-.018,z-.06-L)],lambda t:.006+.012*min(1,t*2.2),'wachs',7,(1.05,.95,.72))
    b.balken((-.45,0,.10),(.45,0,.10),.26,.03,'brett',n=1,krumm=0)
    for s in(-1,1):b.balken((-.45,s*.13,.19),(.45,s*.11,.19),.022,.20,'brett',n=1,krumm=0);b.balken((s*.45,-.12,.19),(s*.45,.12,.19),.022,.20,'brett',n=1,krumm=0)
    b.tafel([(-.44,-.11,.22),(.44,-.11,.22),(.44,.11,.22),(-.44,.11,.22)],'wachs',ton=(1.0,.85,.5));b.kasten_koll((0,0,.7),(1.1,.3,1.4))
@teil('honigbrett',(.95,.28,.45),dict(ton=2,bretter=1),'Wandbrett mit Honigtöpfen unter Tuchhauben; Ursprung an der Wand, Brettoberkante')
def _(b):
    b.balken((-.48,-.13,-.016),(.48,-.13,-.016),.25,.032,'diele',n=2,krumm=0)
    for s in(-1,1):b.balken((s*.38,-.01,-.19),(s*.38,-.21,-.04),.04,.045,n=1,krumm=0)
    for i,(x,h,r) in enumerate(((-.34,.24,.085),(-.13,.19,.075),(.08,.26,.09),(.31,.20,.08))):b.dreh((x,-.13,0),[(1e-4,0),(r*.75,0),(r,h*.35),(r*.95,h*.7),(r*.7,h*.88),(r*.75,h)],'ton',14,(1.25,1.05,.8));b.dreh((x,-.13,h),[(r*.98,-.05),(r*.80,.0),(r*.5,.02),(1e-4,.026)],'leinen',12,(1.2,1.1,.9) if i%2 else(1.3,.9,.6));b.rohr([(x+r*.80*math.cos(t),-.13+r*.80*math.sin(t),h-.012) for t in np.linspace(0,2*PI,9)],.006,'korb',4,ab=2)
# ---------------------------------------------------------------- Gerberei
@teil('hautrahmen',(1.25,.5,1.75),dict(balken=1,leder=2),'aufgespannte Haut im Rahmen, leicht angelehnt; Ursprung am Boden')
def _(b):
    M=b.M;b.M=M@Matrix.Rotation(math.radians(-9),4,'X')
    for s in(-1,1):b.balken((s*.55,0,0),(s*.55,0,1.72),.06,.06,oben=(0,-1,0),n=3,krumm=.008);b.balken((-.62,-.01,.86+s*.76),(.62,-.01,.86+s*.76),.055,.055,n=3,krumm=.006)
    U_=lambda t:(lambda q:(q*(.42+.07*math.cos(4*t)-.02*math.sin(3*t))*math.cos(t)*1.05,q*(.62+.09*math.cos(4*t)+.03*math.cos(6*t))*math.sin(t)))(1.)
    for s,to in((-1,(1.9,1.6,1.3)),(1,(1.2,1.0,.85))):b.flaeche(lambda a,c,s=s:(lambda p:(p[0]*c*-s,s*.004-.012*math.sin(p[0]*7)*c*(1-c),.86+p[1]*c))(U_(a*2*PI)),30,6,'leder',lambda a,c:(c*.5+a,.01+.2*c),to)
    for i in range(16 if b.lod<2 else 0):
        t=(i+.5)/16*2*PI;x,z=U_(t);x*=.97;z*=.97;q=max(abs(x)/.53,abs(z)/.74);b.rohr([(x,-.004,.86+z),(x/q,-.02,.86+z/q)],.005,'leinen',4,(1.1,1,.8))
    b.M=M
    for s in(-1,1):b.balken((s*.50,.42,0),(s*.50,.17,1.25),.05,.05,oben=(1,0,0),n=1,krumm=0)
    b.kasten_koll((0,.18,.8),(1.2,.5,1.6))
@teil('lohgrube',(1.15,1.15,.55),dict(balken=2),'Lohgrube: Bohlenkasten mit brauner Brühe, Haut hängt über den Rand')
def _(b):
    for k in range(3):
        z=.09+.17*k
        for s in(-1,1):b.balken((-.56,s*.52,z),(.56,s*.52,z),.075,.168,n=3,krumm=.004);b.balken((s*.52,-.49,z),(s*.52,.49,z),.075,.168,n=3,krumm=.004,enden=(0,0))
    for x in(-1,1):
        for y in(-1,1):b.balken((x*.47,y*.47,0),(x*.47,y*.47,.60),.08,.08,oben=(0,1,0),n=1,krumm=0)
    b.tafel([(-.5,-.5,.40),(.5,-.5,.40),(.5,.5,.40),(-.5,.5,.40)],'leder',ton=(.55,.45,.38))
    b.flaeche(lambda a,c:(-.10+.42*a,(-.30-.23*min(1,c*2) if c<.5 else -.565-.012*math.sin(a*8)),(.42+.13*math.sin(min(1,c*2)*PI/2) if c<.5 else .55-.34*(c-.5)*2*(1+.12*math.sin(a*9)))),8,8,'leder',lambda a,c:(a*.4,.01+.2*c),(1.3,1.1,.9))
    for i in range(12 if b.lod<2 else 0):x,y=b.U(-.42,.42),b.U(-.25,.42);b.stein((x,y,.405),(b.U(.05,.12),b.U(.03,.07),.012),rund=.2,n=1,moos=0,stoff='rinde')
    b.rohr([(.20,.30,.35),(.42,.50,.62),(.62,.72,1.05)],.018,'diele0',7);b.kasten_koll((0,0,.28),(1.15,1.15,.56))
@teil('rindenstapel',(1.3,.5,.75),dict(balken=2),'Eichenrinde zum Gerben, in Rollen gestapelt')
def _(b):
    for r_,(n,z) in enumerate(((5,.10),(4,.27),(3,.44),(2,.60))):
        for i in range(n):
            y=-.0+(i-(n-1)/2)*.0;x=(i-(n-1)/2)*.22;R=b.U(.085,.105);L=b.U(.22,.27);M=b.M;b.M=M@Matrix.Translation((x,0,z))@Matrix.Rotation(b.U(-.05,.05),4,'Z');w=b.U(0,6)
            b.flaeche(lambda a,c:(R*(1-.35*a)*math.cos(w+a*8.2),(c-.5)*2*L,R*(1-.35*a)*math.sin(w+a*8.2)),14,1,'rinde',lambda a,c:(c*.5,.005+.2*(a%1)),(1.5,1.3,1.05));b.flaeche(lambda a,c:((R*(1-.35*a)-.007)*math.cos(w+a*8.2),(.5-c)*2*L,(R*(1-.35*a)-.007)*math.sin(w+a*8.2)),14,1,'balken4',lambda a,c:(c*.5,.01+.2*(a%1)),(1.3,1.0,.75));b.M=M
    for s in(-1,1):b.balken((s*.64,.0,0),(s*.60,.0,.72),.06,.06,oben=(0,1,0),n=1,krumm=0)
    b.kasten_koll((0,0,.33),(1.25,.5,.66))
@teil('schusterbank',(1.1,.5,1.0),dict(balken=2,leder=1,eisen=1),'Schusterbank mit Leisten, Stiefel und Ahle; Rückseite an der Wand')
def _(b):
    for y in(-.12,.12):b.balken((-.55,y,.62),(.55,y,.62),.235,.05,'diele',n=2,krumm=0)
    for x in(-.46,.46):
        for y in(-.17,.17):b.balken((x,y,0),(x,y,.60),.06,.06,oben=(0,-1,0),n=1,krumm=0)
    b.balken((-.52,.21,.99),(.52,.21,.99),.10,.025,'brett',n=1,krumm=0);[b.balken((s*.50,.21,.64),(s*.50,.21,1.0),.05,.025,'brett',oben=(0,-1,0),n=1,krumm=0) for s in(-1,1)]
    def leiste(x,y,z,stoff,to,h=0.):
        F=lambda a,c:(lambda t,w:(x+(.030+.008*math.sin(t*PI*1.6))*math.sin(min(1,t*6,(1-t)*6)*PI/2)*math.cos(w),y-.12+.24*t,z+max(0,(.035+.045*t**1.5)*(1+math.sin(w))*math.sin(min(1,t*5+.1,(1-t)*7+.1)*PI/2))))(c,-a*2*PI)
        b.flaeche(F,10,8,stoff,lambda a,c:(c*.25,.01+.1*a),to)
        if h:b.dreh((x,y+.075,z+.06),[(.036,0),(.040,h*.5),(.047,h),(.041,h),(.034,h*.5),(1e-4,h*.4)],stoff,12,to)
    for i in range(6):leiste(-.40+.16*i,.19,1.005,'brett0',(1.2,1.0,.75))
    leiste(-.10,-.05,.645,'leder',(1.3,1.2,1.1),.24);leiste(.02,-.03,.645,'leder',(1.3,1.2,1.1),.24);b.tafel([(.18,-.20,.648),(.46,-.18,.648),(.44,.05,.648),(.30,.08,.648),(.20,.02,.648)],'leder',ton=(2.,1.7,1.4));b.rohr([(-.34,-.1,.655),(-.28,-.08,.655)],.012,'diele0',6,ab=2);b.rohr([(-.28,-.08,.655),(-.21,-.055,.655)],.003,'eisen',4,ab=2);b.kasten_koll((0,0,.4),(1.1,.48,.8))
# ---------------------------------------------------------------- Backhaus
@teil('backofen',(1.55,1.25,3.0),dict(stein=8,lehm=3,eisen=1),'gemauerter Backofen mit Kuppel und Rauchhals, passt vor schornstein_schaft bei y=+0,42; Öffnung nach -y, Glut bei (0,-0,2,0,95)')
def _(b):
    kasten_=[(-.75,-.60,.75,.60)]
    for z,h in((.0,.27),(.27,.25),(.52,.26)):
        for y in(-.52,):
            x=-.76
            while x<.72:w=min(b.U(.24,.42),.76-x);w=.76-x if .76-x-w<.14 else w;b.stein((x+w/2,y,z+h/2),(w-.02,.20,h-.02),rund=.18,n=3,moos=0,ohne=('+y',));x+=w
        for s in(-1,1):
            y=-.42
            while y<.58:w=min(b.U(.24,.40),.60-y);w=.60-y if .60-y-w<.14 else w;b.stein((s*.67,y+w/2,z+h/2),(.20,w-.02,h-.02),rund=.18,n=3,moos=0);y+=w
    b.balken((0,-.44,.38),(0,.6,.38),1.32,.74,'lehm',n=1,krumm=0,fase=0,enden=(1,1),streifen='lehm');b.balken((-.79,-.03,.815),(.79,-.03,.815),1.22,.07,'fels',n=3,krumm=0,streifen='fels')
    def kup(a,c):
        w=-PI*a;k=c*PI/2;n_=nn(a*5,c*4)*.012;return((.70+n_)*math.cos(w)*math.cos(k)**.8,-.05+0*a+(.52+n_)*math.sin(w)*math.cos(k)**.8,.85+(.62+n_)*math.sin(k)**.9)
    def voll(a,c):
        w=2*PI*a;k=c*PI/2;n_=.012*nn(math.cos(w)*2,math.sin(w)*2,c*4);return((.70+n_)*math.cos(w)*math.cos(k)**.75,.03+(.55+n_)*math.sin(w)*math.cos(k)**.75,.85+(.62+n_)*math.sin(k)**.9)
    b.flaeche(voll,34,12,'putz',lambda a,c:(a*3.2,.03+.9*(1-c)),(.98,.86,.76))
    for t in np.linspace(0,PI,8): # Bogen um das Ofenloch
        b.stein((.285*math.cos(t),-.545,.93+.27*math.sin(t)),(.13,.16,.13),rund=.2,n=2,moos=0,ton=.8)
    b.balken((-.30,-.56,.87),(.30,-.56,.87),.22,.05,'fels',n=1,krumm=0,streifen='fels')
    q=[(.235*math.cos(t),-.585,.92+.235*math.sin(t)) for t in np.linspace(0,PI,10)];b.tafel(q+[(-.235,-.585,.895),(.235,-.585,.895)],'kohle',ton=(.7,.6,.55));b.tafel([(-.17,-.590,.90),(.17,-.590,.90),(.12,-.590,.99),(.02,-.590,1.03),(-.10,-.590,.985)],'glut',ton=(1.5,1.5,1.5))
    b.dreh((0,.36,1.30),[(.30,0),(.25,.35),(.21,.9),(.20,1.68)],'putz',14,(.95,.84,.75))
    b.kasten_koll((0,0,.7),(1.55,1.25,1.4));b.kasten_koll((0,.36,2.2),(.5,.5,1.6))
@teil('brotschieber',(.28,.1,1.9),dict(balken=1),'Brotschieber, lehnt an der Wand; Ursprung am Boden')
def _(b):b.rohr([(0,-.30,0),(0,-.10,1.45)],.016,'diele0',7);b.balken((0,-.11,1.42),(0,-.045,1.88),.25,.018,'brett0',oben=(0,-1,.1),n=1,krumm=0)
@teil('brotauslage',(1.0,.42,1.15),dict(bretter=2),'Auslage mit Broten an der Hauswand, zwei Borde; Rückseite an der Wand')
def _(b):
    for s in(-1,1):b.balken((s*.46,-.02,0),(s*.46,-.02,1.15),.06,.05,oben=(0,-1,0),n=1,krumm=0);b.balken((s*.46,-.36,0),(s*.46,-.36,.62),.055,.05,oben=(0,-1,0),n=1,krumm=0);b.balken((s*.46,-.40,.62),(s*.46,.0,.72),.04,.06,n=1,krumm=0);b.balken((s*.46,-.26,1.0),(s*.46,.0,1.06),.04,.05,n=1,krumm=0)
    for y,z in((-.31,.665),(-.12,.71)):b.balken((-.50,y,z),(.50,y,z),.19,.022,'brett',n=2,krumm=0)
    b.balken((-.50,-.14,1.065),(.50,-.14,1.065),.24,.022,'brett',n=2,krumm=0);b.balken((-.50,-.41,.66),(.50,-.41,.66),.018,.07,'brett',n=1,krumm=0)
    def laib(x,y,z,r,l,w):
        M=b.M;b.M=M@Matrix.Translation((x,y,z))@Matrix.Rotation(w,4,'Z');b.flaeche(lambda a,c:(lambda k,t:(l*math.sin(t),r*math.cos(t)**.7*math.cos(k),r*.62*(1+math.sin(k))*math.cos(t)**.7))(a*2*PI,(c-.5)*PI*.998),12,8,'brot',lambda a,c:(a*.4,.01+.2*c),(1.05,.92,.8));b.M=M
    for i in range(5):laib(-.38+.19*i,-.31,.68,.075,.10 if i%2 else .085,b.U(.9,2.1))
    for i in range(4):laib(-.34+.23*i,-.12,.725,.07,.13,b.U(-.3,.3))
    for i in range(6):laib(-.40+.16*i,-.15,1.08,.055,.075,b.U(0,3))
    b.kasten_koll((0,-.2,.55),(1.0,.42,1.1))
# ---------------------------------------------------------------- Heilhaus
@teil('tuer_gruen',(1.02,.12,2.14),dict(bretter=4,eisen=2),'grün gestrichene Tür; Ursprung = Drehachse unten links',beweglich='dreh_z')
def _(b):T.blatt(b,1.02,2.14,'gruen')
@teil('heiltisch',(1.2,.55,1.35),dict(balken=2,ton=1,messing=1),'Tisch der Heilkundigen: Mörser, Destillierkolben, Fläschchen; Rückseite an der Wand')
def _(b):
    for y in(-.14,.13):b.balken((-.6,y,.77),(.6,y,.77),.265,.05,'diele',n=2,krumm=0)
    for x in(-.5,.5):
        for y in(-.2,.2):b.balken((x,y,0),(x,y,.75),.065,.065,oben=(0,-1,0),n=1,krumm=0)
    b.balken((-.5,.2,.18),(.5,.2,.18),.05,.05,n=1,krumm=0)
    b.dreh((-.38,-.08,.795),[(1e-4,0),(.07,0),(.06,.025),(.085,.07),(.10,.15),(.088,.15),(.07,.07),(1e-4,.05)],'fels',16,(1.4,1.4,1.35));b.rohr([(-.37,-.08,.86),(-.29,-.05,1.02)],lambda t:.022-.010*t,'fels',7,(1.4,1.4,1.35))
    b.dreh((.05,.04,.795),[(.08,0),(.09,.0),(.075,.10),(.06,.10)],'eisen',12);b.dreh((.05,.04,.90),[(1e-4,0),(.07,.01),(.115,.08),(.10,.15),(.04,.20),(.035,.27),(.075,.31),(.06,.37),(1e-4,.40)],'messing',18,(1.05,.75,.5));b.rohr([(.09,.04,1.25),(.24,.02,1.24),(.40,-.02,1.05),(.44,-.03,.96)],lambda t:.020-.012*t,'messing',8,(1.05,.75,.5))
    for x,y,h,to in((.44,-.03,.13,(.9,1.0,.75)),(.30,-.17,.11,(1.1,.8,.6)),(.20,.17,.15,(.75,.95,1.0)),(.52,.14,.12,(1.2,1.1,.8)),(-.12,-.17,.10,(1.0,.6,.45))):b.dreh((x,y,.795),[(1e-4,0),(.036,0),(.04,h*.5),(.016,h*.72),(.015,h),(.021,h),(1e-4,h)],'ton',10,to)
    b.tafel([(-.22,-.02,.798),(-.02,-.06,.798),(.0,-.16,.798),(-.24,-.14,.798)],'leinen',ton=(1.3,1.25,1.1));b.kasten_koll((0,0,.4),(1.2,.55,.8))
# ---------------------------------------------------------------- Brunnen, drei Stufen: Halbmesser 0,85 m
def brunnenring(b,k):
    if k==1:
        for s in(-1,1):
            for z in(.10,.28,.46,.64):b.balken((-.70,s*.62,z),(.70,s*.62,z),.10,.175,n=4,krumm=.006);b.balken((s*.62,-.60,z),(s*.62,.60,z),.10,.175,n=4,krumm=.006,enden=(0,0))
        b.tafel([(-.6,-.6,.30),(.6,-.6,.30),(.6,.6,.30),(-.6,.6,.30)],'kohle',ton=(1.0,1.15,1.25))
    else:
        R=.70;n=11 if k==2 else 9
        for r_ in range(3):
            h=.24 if k==2 else .25
            for i in range(n):
                a=(i+.5*(r_%2))/n*2*PI;w=2*PI*R/n-.018;M=b.M;b.M=M@Matrix.Rotation(a,4,'Z')@Matrix.Translation((R,0,h*r_+h/2-.0));b.stein((0,0,0),(.27,w*1.06,h-.012),rund=.22 if k==2 else .06,n=3,moos=.35 if r_==0 else .1,beule=.13 if k==2 else .04);b.M=M
        b.dreh((0,0,.70 if k==2 else .72),[(.555,0),(.86,0),(.87,.03),(.86,.085),(.56,.085),(.555,0)],'fels',22,(1.06,1.05,1.0));b.dreh((0,0,0),[(.585,.70),(.585,.0)],'fels',20,(.6,.6,.62));b.dreh((0,0,.36),[(.59,0),(1e-4,.0)],'kohle',18,(1.0,1.15,1.25))
def haspel(b,z,x=.62):
    b.rohr([(-x,0,z),(x,0,z)],.045,'balken1',9);b.rohr([(x,0,z),(x+.12,0,z),(x+.12,0,z-.24),(x+.24,0,z-.24)],.014,'eisen',7)
    for i in range(6):b.rohr([(-.10+.035*i+.0175*t/PI,.055*math.cos(t),z+.055*math.sin(t)) for t in np.linspace(0,2*PI,9)],.013,'korb',5,ab=2)
    b.rohr([(.0,-.055,z),(.0,-.055,1.06)],.012,'korb',6);b.rohr([(.0+.12*math.cos(t),-.055,.86+.20*math.sin(t)) for t in np.linspace(0,PI,9)],.007,'eisen',5,ab=2);b.dreh((0,-.055,.62),[(1e-4,.02),(.10,.0),(.135,.25),(.12,.25),(.09,.04),(1e-4,.04)],'brett0',14);[b.dreh((0,-.055,.62+q),[(.105+.032*q/.22,0),(.112+.032*q/.22,.0),(.115+.032*q/.22,.028),(.107+.032*q/.22,.028)],'eisen',14,ab=2) for q in(.03,.19)]
def dachl(b,z,stoff,f,w=.98,t=.62):
    """Satteldach über dem Brunnen, First längs x."""
    h=t*f;n=5;L=math.hypot(t,h);r=Vector((0,-t/L,-h/L))
    for s in(-1,1):
        q=Vector((0,s*r.y*-1,r.z));no=Vector((0,s*h/L,t/L));k=5 if b.lod<2 else 1;m=9 if b.lod==0 else 6 if b.lod==1 else 1
        if stoff=='stroh':b.balken(Vector((0,0,z+h))+no*.05,Vector((0,s*t,z))+no*.05,2*w,.13,'stroh',oben=no,n=4,krumm=0,fase=.03,streifen='stroh',ton=1.15);continue
        for i in range(k):
            for j in range(m):
                x=-w+2*w*(j+.5+(.0 if k==1 else .22*(i%2)-.11))/m;a=(i)/k;e=(i+1.45)/k if k>1 else 1.05;p=Vector((x,0,z+h))+q*L*a+no*(.012);v=Vector((x,0,z+h))+q*L*min(e,1.08)+no*.034;b.balken(p,v,2*w/m-.008,.016,{'schindel':'brett','schiefer':'schiefer'}[stoff],oben=no,n=1,krumm=0,fase=0,streifen=None if stoff=='schindel' else 'schiefer',ton=b.U(.82,1.1))
        b.balken(Vector((-w*.97,s*t*.9,z+h*.1))-no*.03,Vector((w*.97,s*t*.9,z+h*.1))-no*.03,.05,.05,n=2,krumm=0)
        for x in(-.62,.62):b.balken(Vector((x,0,z+h))-no*.045,Vector((x,s*t,z))-no*.045,.07,.07,oben=no,n=2,krumm=0)
    b.balken((-w,0,z+h+.05),(w,0,z+h+.05),.13,.07,n=3,krumm=.004)
@teil('ortsbrunnen_1',(1.7,1.4,1.9),dict(balken=4,eisen=1),'Brunnen Stufe 1: Bohlenkranz und Haspel; Wasser bei z=0,30, 1,2 x 1,2 m')
def _(b):
    brunnenring(b,1)
    for s in(-1,1):b.balken((s*.66,0,0),(s*.66,0,1.62),.13,.13,oben=(0,-1,0),n=3,krumm=.006);b.balken((s*.66,-.34,.70),(s*.66,-.03,1.30),.07,.07,oben=(1,0,0),n=1,krumm=0)
    haspel(b,1.48);b.kasten_koll((0,0,.36),(1.4,1.4,.75))
@teil('ortsbrunnen_2',(1.96,1.75,2.75),dict(stein=8,balken=3,eisen=1),'Brunnen Stufe 2: Feldsteinkranz, Haspel, Schindeldach; Wasser bei z=0,36, Halbmesser 0,58')
def _(b):
    brunnenring(b,2)
    for s in(-1,1):b.balken((s*.70,0,.74),(s*.70,0,2.16),.13,.13,oben=(0,-1,0),n=3,krumm=.006);[b.balken((s*.70,q*.03,1.72),(s*.70,q*.42,2.13),.07,.07,oben=(1,0,0),n=1,krumm=0) for q in(-1,1)]
    haspel(b,1.55,.66);dachl(b,2.10,'schindel',.85);b.kasten_koll((0,0,.40),(1.35,1.35,.80))
@teil('ortsbrunnen_3',(1.96,1.75,2.95),dict(stein=9,balken=3,messing=1,eisen=1),'Brunnen Stufe 3: Quaderkranz, geschnitzte Säulen, Schieferdach mit Wetterhahn; Wasser bei z=0,36')
def _(b):
    brunnenring(b,3)
    for s in(-1,1):
        b.stein((s*.70,0,.86),(.24,.26,.16),rund=.06,n=2,moos=0,beule=.03);b.dreh((s*.70,0,.93),[(.085,0),(.085,.10),(.06,.14),(.075,.30),(.055,.60),(.07,.95),(.09,1.0),(.09,1.24)],'balken2',12);[b.balken((s*.70,q*.03,1.74),(s*.70,q*.42,2.15),.08,.08,oben=(1,0,0),n=1,krumm=0) for q in(-1,1)]
    haspel(b,1.55,.66);dachl(b,2.12,'schiefer',1.05);b.rohr([(0,0,2.80),(0,0,3.10)],.010,'eisen',6);b.M=b.M@Matrix.Translation((0,0,3.12))@Matrix.Rotation(PI/2,4,'Z');platte(b,[(-.17,.05),(-.08,-.02),(.05,-.03),(.10,.03),(.16,.10),(.13,.13),(.08,.09),(.0,.06),(-.08,.09),(-.13,.17),(-.19,.15)],-.006,.006,'messing');b.M=Matrix();b.kasten_koll((0,0,.40),(1.4,1.4,.80))
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True);T.baue(T.wahl(ORTST),'Kleinteile',ORTST)
