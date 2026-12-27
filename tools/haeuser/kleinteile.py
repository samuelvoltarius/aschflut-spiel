"""Kleinteile rund ums Haus. blender -b -P kleinteile.py -- [Namen] [--teil i/n]. Ursprung: Bodenmitte, Wandstücke auf der Wandfläche (Rückseite y=0, nach außen -y)."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from stuecke import *
KLEIN={};teil=register(KLEIN,gruppe='kleinteil')
def fass(b,h=.92,rm=.36,re=.29):
    R=dauben(b,(0,0,0),h,re,rm,re,18);b.dreh((0,0,h-.045),[(re-.016,-.0),(re-.016,.045),(re,.045)],'brett0',18,(.8,)*3)
    scheibe(b,(0,0,h-.04),re-.012)
    for t in(.06,.24,.76,.94):reif(b,(0,0,0),R,h,t,n=20)
    return R
@teil('fass',(.72,.72,.92),dict(bretter=2,eisen=1))
def _(b):fass(b);b.kasten_koll((0,0,.46),(.6,.6,.92))
@teil('fass_liegend',(1.0,.8,.95),dict(bretter=2,eisen=1,balken=1),'auf Lager, mit Zapfhahn nach außen')
def _(b):
    M=b.M;b.M=M@Matrix.Translation((0,.46,.55))@Matrix.Rotation(PI/2,4,'X');fass(b);b.M=M
    for y in(-.22,.22):b.balken((-.40,y,.09),(.40,y,.09),.12,.18,n=3,krumm=0);[b.balken((s*.27,y,.17),(s*.36,y,.34),.12,.10,n=1,krumm=0) for s in(-1,1)]
    b.dreh((0,-.42,.38),[(.022,0),(.022,.10),(.016,.10),(1e-4,.10)],'brett0',8,achse=(0,-1,0),ab=2);hebel(b,(0,-.49,.36),(0,-.49,.45),.010,'brett0',6,2);b.kasten_koll((0,0,.47),(.75,.95,.94))
@teil('kiste',(.8,.6,.55),dict(bretter=3,eisen=1))
def _(b):
    w,t,h=.8,.6,.55
    for k in range(3):
        z=h*(k+.5)/3
        for s in(-1,1):b.balken((-w/2,s*(t/2-.012),z),(w/2,s*(t/2-.012),z),.024,h/3-.006,'brett',n=2,krumm=0);b.balken((s*(w/2-.012),-t/2+.02,z),(s*(w/2-.012),t/2-.02,z),.024,h/3-.006,'brett',n=2,krumm=0)
    for k in range(4):y=-t/2+t*(k+.5)/4;b.balken((-w/2-.01,y,h-.012+b.U(0,.004)),(w/2+.01,y,h-.012),t/4-.006,.026,'brett',n=2,krumm=0)
    for sx in(-1,1):
        for sy in(-1,1):b.balken((sx*(w/2-.05),sy*(t/2+.012),0),(sx*(w/2-.05),sy*(t/2+.012),h-.03),.075,.026,'brett',oben=(0,1,0),n=1,krumm=0,ab=2)
    if b.lod<2:b.balken((-w/2+.09,-t/2-.012,.06),(w/2-.09,-t/2-.012,h-.08),.026,.07,'brett',oben=(0,0,1),n=1,krumm=0)
    b.kasten_koll((0,0,h/2),(w,t,h))
@teil('sack',(.48,.42,.72),dict(tuch=1))
def _(b):
    r=b.eigen()
    def fn(a,c):
        w=a*2*PI;z=c*.70;q=(.21*min(1,(c/.12+.35))**.5*(1-.10*c) if c<.80 else .19*(1-(c-.80)/.10*.70) if c<.90 else .057+.055*(c-.90)/.10);q*=1+.10*nn(math.cos(w)*1.5,math.sin(w)*1.5,c*3)+(.10*math.sin(w*9) if c>.8 else 0);return(q*math.cos(w)*1.12,q*math.sin(w),z)
    b.flaeche(fn,22,16,'leinen',lambda a,c:(a*1.5,.02+(1-c)*.45),(.92,.84,.70));b.dreh((0,0,.625),[(.058,0),(.070,.008),(.070,.02),(.058,.028)],'korb',12,ab=2);b.kasten_koll((0,0,.33),(.42,.40,.66))
@teil('korb_brot',(.5,.5,.42),dict(bretter=1),'Weidenkorb mit Broten')
def _(b):
    b.dreh((0,0,0),[(.15,0),(.185,.05),(.215,.15),(.225,.235),(.24,.25),(.225,.262),(.205,.24),(.19,.12),(.02,.10)],'korb',20);b.rohr([(.215*math.cos(t),0,.24+.20*math.sin(t)) for t in np.linspace(0,PI,11)],.012,'korb',6)
    for x,y,z,w in((-.06,-.07,.21,.4),(.08,.04,.22,1.9),(-.03,.09,.25,2.9)):M=b.M;b.M=M@Matrix.Translation((x,y,z))@Matrix.Rotation(w,4,'Z');polster(b,(0,0,0),(.24,.13,.11),'brot',.75,(1.05,)*3,12,8);b.M=M
    b.kasten_koll((0,0,.13),(.42,.42,.26))
@teil('eimer',(.34,.34,.36),dict(bretter=1,eisen=1))
def _(b):
    R=dauben(b,(0,0,0),.32,.125,.142,.16,12,innen=True);reif(b,(0,0,0),R,.32,.2,.025,n=14);reif(b,(0,0,0),R,.32,.8,.025,n=14);b.rohr([(.158*math.cos(t),0,.28+.20*math.sin(t)) for t in np.linspace(0,PI,11)],.007,'eisen',6,ab=2);b.dreh((0,0,.20),[(.12,0),(1e-4,0)],'haus' if 0 else 'eisen',12,(.25,.32,.36),ab=2)
@teil('holzstapel',(2.0,.55,1.3),dict(holz=8),'Brennholz unter Dachbrettern, lehnt an der Wand')
def _(b):
    for x in(-.94,.94):
        for y in(-.46,-.10):b.balken((x,y,0),(x,y,1.22 if y>-.2 else 1.12),.08,.08,oben=(0,-1,0),n=2,krumm=0)
    for y in(-.42,-.14):b.balken((-.98,y,.06),(.98,y,.06),.09,.09,n=2,krumm=0)
    if b.lod<2:
        r=b.r;q=.125 if b.lod==0 else .24;z=.17 if b.lod==0 else .22;k=0
        while z<1.05:
            x=-.84+(k%2)*q/2
            while x<.86:s=q*.55*r.uniform(.82,1.08);dy=r.uniform(-.03,.03);scheit(b,(x,-.51+dy,z+r.uniform(-.012,.012)),(x+r.uniform(-.02,.02),-.05+dy,z),s);x+=q
            z+=q*.88;k+=1
        b.tafel([(.86,-.30,.1),(-.86,-.30,.1),(-.86,-.30,1.05),(.86,-.30,1.05)][::-1],'kohle')
    else:b.kasten=0;b.feld((-.9,-.48,.1),X,O,1.8,.98,'rinde',ton=(1.1,1,.85));b.feld((.9,-.04,.1),-X,O,1.8,.98,'rinde')
    for i,(y,z) in enumerate(((-.60,1.10),(-.42,1.145),(-.24,1.19),(-.06,1.235))):b.balken((-1.06,y+.04,z+.03),(1.06,y+.04,z+.03),.20,.026,'moos',oben=(0,-.25,1),n=3,krumm=.012)
    b.kasten_koll((0,-.29,.62),(2.0,.5,1.24))
@teil('hackklotz',(.9,.6,.95),dict(holz=2,eisen=1),'Hackklotz mit Axt und Scheiten')
def _(b):
    b.dreh((0,0,0),[(.27,0),(.25,.08),(.235,.30),(.24,.46)],'rinde',16);e=.125;n=16 if b.lod==0 else 8;b.netz([(.24*math.cos(i/n*2*PI),.24*math.sin(i/n*2*PI),.46) for i in range(n)],[list(range(n))],[[(e+.115*math.cos(i/n*2*PI),.125+.115*math.sin(i/n*2*PI)) for i in range(n)]],'hirn')
    b.bogen([(.05,0,.50),(.18,.02,.66),(.33,.03,.80),(.47,.04,.90)],.034,.045,'diele',oben=(0,-1,0));b.netz([(-.02,-.018,.44),(.14,-.018,.57),(.10,-.018,.63),(-.08,-.004,.53),(-.02,.022,.44),(.14,.022,.57),(.10,.022,.63),(-.08,.006,.53)],[[0,1,2,3],[7,6,5,4],[1,5,6,2],[2,6,7,3],[0,4,5,1],[3,7,4,0]],[[(0,.02),(.1,.02),(.1,.08),(0,.08)]]*6,'eisen',(1.4,)*3)
    for p,q,r in(((-.44,-.20,.05),(-.10,-.36,.05),.075),((.30,-.32,.05),(.42,.02,.05),.07),((-.42,.10,.05),(-.34,.40,.05),.065)):scheit(b,p,q,r)
    b.kasten_koll((0,0,.23),(.46,.46,.46))
@teil('blumenkasten_rot',(1.0,.24,.45),dict(bretter=1),'hängt unter dem Fenster; Ursprung Oberkante Kasten an der Wand')
def _(b):kasten(b,4)
@teil('blumenkasten_weiss',(1.0,.24,.45),dict(bretter=1),'hängt unter dem Fenster; Ursprung Oberkante Kasten an der Wand')
def _(b):kasten(b,8)
def kasten(b,bl):
    for y in(-.23,-.03):b.balken((-.48,y,-.09),(.48,y,-.09),.022,.18,'moos',n=4,krumm=.006)
    for x in(-.47,.47):b.balken((x,-.22,-.09),(x,-.04,-.09),.022,.175,'brett',n=1,krumm=0)
    b.tafel([(-.46,-.04,-.17),(.46,-.04,-.17),(.46,-.22,-.17),(-.46,-.22,-.17)],'brett0');b.tafel([(-.46,-.22,-.03),(.46,-.22,-.03),(.46,-.04,-.03),(-.46,-.04,-.03)],'kohle',ton=(1.5,1.2,.9))
    for x in(-.33,.33):b.balken((x,-.01,-.36),(x,-.20,-.19),.04,.04,n=1,krumm=0,ab=2)
    n=(30,13,5)[b.lod];g=(1,1.25,1.9)[b.lod]
    for i in range(n):
        x=-.44+.88*(i+.5)/n;w=b.U(-.7,.7);k=b.U(.75,1.15)
        blatt(b,(x,b.U(-.19,-.07),-.05),w,(b.r.randrange(4) if i%3==0 else bl+b.r.randrange(4)),.26*k*g,b.U(.72,1.),(k,k,k*.95))
        if i%4==1:blatt(b,(x,-.22,.02),b.U(-.3,.3)+PI,b.r.randrange(4),-.26*g if 0 else .24*g,b.U(-.45,-.2) if 0 else .55,(.9,.95,.85))
@teil('blumentopf',(.3,.3,.5),dict(ton=1))
def _(b):
    b.dreh((0,0,0),[(.09,0),(.125,.12),(.14,.20),(.155,.205),(.155,.24),(.135,.24),(.13,.20),(1e-4,.20)],'ton',16)
    for i in range((9,5,2)[b.lod]):blatt(b,(b.U(-.06,.06),b.U(-.06,.06),.19),b.U(0,6.28),(0,1,4,5,6)[i%5],.30,b.U(.8,1.))
def schild(b,i):
    b.rohr([(0,.02,.62),(0,-.30,.62),(0,-1.12,.62),(0,-1.20,.655),(0,-1.17,.70),(0,-1.11,.69)],.016,'eisen',8);b.rohr([(0,.0,.16),(0,-.10,.18),(0,-.34,.34),(0,-.52,.60)],.012,'eisen',6);b.rohr([(0,-.12+.09*math.cos(t)*(1-t/9),.44+.09*math.sin(t)*(1-t/9)) for t in np.linspace(0,6,16)],.008,'eisen',5,ab=2)
    b.balken((0,-.015,.05),(0,-.015,.75),.07,.03,'eisen',oben=(0,1,0),n=1,krumm=0)
    for y in(-.38,-.92):b.rohr([(0,y,.61),(0,y,.50)],.007,'eisen',5,ab=2)
    y0,y1,z0,z1,d=-1.05,-.25,-.31,.49,.022
    for s in(1,-1):
        P=[(s*d,y0,z0),(s*d,y1,z0),(s*d,y1,z1),(s*d,y0,z1)];W=[(i+.0,1.),(i+1.,1.),(i+1.,0.),(i,0.)]
        if s<0:P=[P[1],P[0],P[3],P[2]]
        b.netz(P,[[0,1,2,3]],[W],'schild')
    for a,c in(((0,y0,z0),(0,y1,z0)),((0,y0,z1),(0,y1,z1)),((0,y0,z0),(0,y0,z1)),((0,y1,z0),(0,y1,z1))):b.balken(a,c,.062,.035,'brett',oben=(0,0,1) if a[2]==c[2] else(0,1,0),n=1,krumm=0) if a[2]==c[2] else b.balken(a,c,.062,.035,'brett',oben=(0,1,0),n=1,krumm=0)
for i,n in enumerate(('kessel','amboss','anker','aehre')):
    @teil(f'schild_{n}',(.08,1.2,1.1),dict(bretter=1,eisen=2),'Wandarm mit gemalter Tafel, beidseitig; Ursprung an der Wand')
    def _(b,i=i):schild(b,i)
@teil('laterne',(.3,.5,.6),dict(eisen=2,glas=1),'Wandlaterne; Ursprung an der Wand, Licht bei (0,-0,36,-0,05)')
def _(b):
    b.balken((0,-.012,-.10),(0,-.012,.30),.06,.024,'eisen',oben=(0,1,0),n=1,krumm=0);b.rohr([(0,0,.24),(0,-.14,.30),(0,-.30,.28),(0,-.36,.20)],.012,'eisen',6);laterne(b,0,-.36,-.17)
def laterne(b,x,y,z):
    b.dreh((x,y,z),[(1e-4,-.0),(.085,0),(.095,.012),(.095,.03),(.078,.035)],'eisen',6);r=.078
    for i in range(6):
        a,c=(i)*PI/3,(i+1)*PI/3;p,q=(x+r*math.cos(a),y+r*math.sin(a)),(x+r*math.cos(c),y+r*math.sin(c));b.netz([(*p,z+.035),(*q,z+.035),(*q,z+.215),(*p,z+.215)],[[0,1,2,3]],[[(.3,.3),(.42,.3),(.42,.55),(.3,.55)]],'glas');b.rohr([(*p,z+.03),(*p,z+.22)],.007,'eisen',5,ab=1)
    b.dreh((x,y,z+.21),[(.082,0),(.112,.0),(.10,.02),(.045,.085),(.030,.09),(.030,.11),(.04,.115),(1e-4,.14)],'eisen',6);b.rohr([(x+.028*math.cos(t),y,z+.365+.028*math.sin(t)) for t in np.linspace(0,2*PI,9)],.005,'eisen',5,ab=1)
@teil('standlaterne',(.3,.3,.4),dict(eisen=1,glas=1),'steht oder hängt; Licht bei z=0,12')
def _(b):laterne(b,0,0,0)
@teil('leiter',(.55,.12,3.4),dict(balken=1),'Leiter, senkrecht gebaut; anlehnen durch Neigen')
def _(b):
    for x in(-.22,.22):b.balken((x,0,0),(x*.86,0,3.4),.06,.075,'balken',oben=(0,-1,0),n=6,krumm=.012)
    for i in range(11):z=.28+.29*i;w=.23-.03*z/3.4;b.balken((-w,0,z),(w,0,z),.035,.045,'brett',n=1,krumm=0)
    b.kasten_koll((0,0,1.7),(.5,.12,3.4))
@teil('amboss',(.75,.45,.95),dict(eisen=6,holz=2),'auf Eichenklotz')
def _(b):
    b.dreh((0,0,0),[(.25,0),(.235,.1),(.225,.52)],'rinde',16);n=16 if b.lod==0 else 8;b.netz([(.225*math.cos(i/n*2*PI),.225*math.sin(i/n*2*PI),.52) for i in range(n)],[list(range(n))],[[(.375+.11*math.cos(i/n*2*PI),.125+.11*math.sin(i/n*2*PI)) for i in range(n)]],'hirn');reif(b,(0,0,0),lambda t:.232,.52,.85,.04)
    L=[(.52,.15,.13),(.56,.15,.13),(.60,.085,.075),(.68,.075,.065),(.73,.17,.075),(.76,.19,.08),(.86,.19,.08)];v=[(sx*w,sy*t,z) for z,w,t in L for sx,sy in((-1,-1),(1,-1),(1,1),(-1,1))];f=[[k*4+i,k*4+(i+1)%4,(k+1)*4+(i+1)%4,(k+1)*4+i] for k in range(len(L)-1) for i in range(4)]+[[len(L)*4-4+i for i in range(4)]];b.netz(v,f,[[(.1,.02),(.35,.02),(.35,.10),(.1,.10)]]*len(f),'eisen',(1.5,1.5,1.55))
    b.dreh((.17,0,.80),[(.078,0),(.072,.09),(.052,.20),(.02,.30),(1e-4,.32)],'eisen',12,(1.5,1.5,1.55),achse=(1,0,.12));b.balken((-.08,.02,.885),(-.02,-.34,.90),.032,.03,'diele',n=2,krumm=0);b.balken((-.16,.02,.90),(.0,.045,.90),.06,.06,'eisen',n=1,krumm=0,ton=1.3);b.kasten_koll((0,0,.43),(.5,.45,.86))
@teil('esse',(1.7,1.15,3.0),dict(stein=14,lehm=3,eisen=2),'Schmiedeesse mit Rauchfang; Rückseite an der Wand, passt vor schornstein_schaft; Glut bei (0,-0,6,0,95)')
def _(b):
    r=b.r
    if b.lod<2:
        for k in range(4):
            z=.105+.205*k;x=-.8
            while x<.79:w=min(r.uniform(.26,.44),.8-x);w=.8-x if .8-x-w<.14 else w;b.stein((x+w/2,-1.0,z),(w-.012,.20,.195),rund=.13,n=3,moos=.05,ohne=('+y',));x+=w
            for s in(-1,1):
                y=-.92
                while y<-.02:w=min(r.uniform(.26,.4),-y);w=-y if -y-w<.12 else w;b.stein((s*.72,y+w/2,z),(.2,w-.012,.195),rund=.13,n=3,moos=.05,ohne=('-x' if s>0 else '+x',));y+=w
        b.balken((0,-.06,0),(0,-.06,.80),1.42,.1,'lehm',oben=(0,1,0),n=1,krumm=0,fase=0);b.balken((0,-1.0,.40),(0,0,.40),1.5,.76,'lehm',n=1,krumm=0,fase=0)
    else:b.balken((0,-1.09,.41),(0,0,.41),1.62,.82,'fels',n=1,krumm=0)
    for x in(-.55,0,.55):b.stein((x,-1.0,.87),(.54,.24,.12),rund=.07,n=3,moos=0,beule=.05)
    for s in(-1,1):b.stein((s*.72,-.45,.87),(.22,.88,.12),rund=.07,n=3,moos=0,beule=.05)
    b.feld((-.62,-.9,.86),X,Y,1.24,.9,'kohle',teil=.07,beule=.05,ton=(1,1,1));glut(b,0,-.55,.90,.34,.26)
    H=[(.80,-1.08,1.95),(.80,-1.08,2.10),(.44,-.72,2.62),(.40,-.66,3.0)]
    for (w0,y0,z0),(w1,y1,z1) in zip(H,H[1:]):
        h=math.dist((y0,z0),(y1,z1));b.netz([(-w0,y0,z0),(w0,y0,z0),(w1,y1,z1),(-w1,y1,z1),(w0,0,z0),(w1,0,z1),(-w0,0,z0),(-w1,0,z1)],[[0,1,2,3],[1,4,5,2],[6,0,3,7]],[[(0,1-z0/3),(2*w0,1-z0/3),(w0+w1,1-z1/3),(w0-w1,1-z1/3)],[(0,1-z0/3),(-y0,1-z0/3),(-y1,1-z1/3),(0,1-z1/3)],[(0,1-z0/3),(-y0,1-z0/3),(-y1,1-z1/3),(0,1-z1/3)]],'putz',(.62,.56,.50));b.netz([(-w0+.03,y0+.03,z0),(w0-.03,y0+.03,z0),(w1-.03,y1+.03,z1),(-w1+.03,y1+.03,z1)],[[3,2,1,0]],[[(0,.02),(1,.02),(1,.2),(0,.2)]],'kohle')
    b.balken((-.84,-1.08,1.98),(.84,-1.08,1.98),.10,.14,'balken',n=4,krumm=0)
    for s in(-1,1):b.balken((s*.80,-1.1,1.98),(s*.80,0,1.98),.10,.14,'balken',n=2,krumm=0);b.balken((s*.80,-1.06,.92),(s*.80,-1.06,1.93),.06,.06,'eisen',oben=(0,1,0),n=1,krumm=0)
    b.kasten_koll((0,-.54,.46),(1.65,1.08,.92));b.kasten_koll((0,-.5,2.45),(1.3,.95,1.0))
@teil('blasebalg',(.6,1.3,.9),dict(leder=2,bretter=2),'neben der Esse')
def _(b):
    for z,k in((.42,0),(.74,.16)):
        P=[(-.06,-.62),(.06,-.62),(.20,-.35),(.27,0),(.25,.35),(.12,.55),(-.12,.55),(-.25,.35),(-.27,0),(-.20,-.35)];h=lambda y:z+k*(y+.62)/1.2
        for s,d in((1,.015),(-1,-.015)):q=[(x,y,h(y)+d) for x,y in P];b.tafel(q if s>0 else q[::-1],'brett0',1)
        n=len(P);b.netz([(x,y,h(y)+d) for d in(-.015,.015) for x,y in P],[[i,(i+1)%n,n+(i+1)%n,n+i] for i in range(n)],[[(0,.02),(.2,.02),(.2,.05),(0,.05)]]*n,'brett0')
    def fn(a,c):
        i=a*10;P=[(.06,-.62),(.20,-.35),(.27,0),(.25,.35),(.12,.55),(-.12,.55),(-.25,.35),(-.27,0),(-.20,-.35),(-.06,-.62),(.06,-.62)];k=min(9,int(i));f=i-k;x,y=(P[k][q]*(1-f)+P[k+1][q]*f for q in(0,1));u=.42+.015;o=.74+.16*(y+.62)/1.2-.015;g=.94-.10*abs(math.sin(c*PI*3));return(x*g,y*g,u+(o-u)*c)
    b.flaeche(fn,30,12,'leder',lambda a,c:(a*1.6,.01+c*.2),(1.1,)*3);b.dreh((0,-.60,.46),[(.055,0),(.035,.10),(.025,.34),(1e-4,.34)],'eisen',10,achse=(0,-1,.1))
    for y in(-.42,.40):
        for s in(-1,1):b.balken((s*.24,y,0),(s*.24,y,.44),.07,.07,oben=(0,-1,0),n=1,krumm=0)
        b.balken((-.27,y,.36),(.27,y,.36),.07,.08,n=1,krumm=0)
    b.kasten_koll((0,0,.45),(.55,1.2,.9))
@teil('werkzeugwand',(1.6,.14,.9),dict(bretter=1,eisen=3),'Hämmer, Zangen, Hufeisen; Ursprung an der Wand')
def _(b):
    b.balken((-.8,-.02,.45),(.8,-.02,.45),.03,.14,'brett',n=3,krumm=0)
    for i in range(7):
        x=-.68+.225*i;b.rohr([(x,-.03,.47),(x,-.09,.48)],.008,'eisen',5,ab=2)
        if i%3==0:b.balken((x,-.08,.50),(x+.02,-.08,.06),.028,.03,'diele',oben=(0,1,0),n=2,krumm=0);b.balken((x-.07,-.08,.51),(x+.07,-.08,.51),.055,.06,'eisen',n=1,krumm=0,ton=1.3)
        elif i%3==1:
            for s in(-1,1):b.rohr([(x-s*.035,-.07+s*.006,.60),(x-s*.03,-.07+s*.006,.52),(x+s*.0,-.07+s*.006,.46),(x+s*.035,-.07+s*.006,.10)],.009,'eisen',6,(1.3,)*3)
        else:b.rohr([(x+.062*math.sin(t),-.07,.40-.085*math.cos(t)*-1) for t in np.linspace(-2.5,2.5,11)],.011,'eisen',6,(1.3,)*3)
@teil('schleifstein',(1.0,.7,1.05),dict(stein=2,balken=1,eisen=1))
def _(b):
    b.dreh((-.05,0,.66),[(1e-4,0),(.33,0),(.345,.012),(.345,.088),(.33,.10),(1e-4,.10)],'fels',22,(1.05,1.02,.95),achse=(1,0,0))
    for y in(-.40,.40):
        for x in(-.17,.17):b.balken((x*1.2,y,0),(x,y*.86,.70),.075,.075,oben=(1,0,0),n=1,krumm=0)
    for x in(-.17,.17):b.balken((x,-.48,.66),(x,.48,.66),.08,.09,n=2,krumm=0)
    hebel(b,(-.24,0,.66),(.34,0,.66),.017);hebel(b,(.33,0,.66),(.33,0,.48),.012,ab=2);hebel(b,(.32,0,.49),(.45,0,.49),.02,'brett0',ab=2);b.kasten_koll((0,0,.5),(.5,.9,1.0))
@teil('trog',(1.4,.55,.55),dict(balken=2),'ausgehöhlter Stamm mit Wasser')
def _(b):
    n=14;v=[]
    for x,q in((-.70,1),(.70,1)):v+=[(x,.26*math.cos(a),.36+.30*math.sin(a)) for a in np.linspace(PI,2*PI,n+1)]
    m=n+1;b.netz(v,[[i,i+1,m+i+1,m+i][::-1] for i in range(n)],[[(0,.02+.015*i),(0,.035+.015*i),(1.4,.035+.015*i),(1.4,.02+.015*i)][::-1] for i in range(n)],'rinde')
    v=[(x,.205*math.cos(a),.36+.22*math.sin(a)) for x in(-.62,.62) for a in np.linspace(PI,2*PI,n+1)];b.netz(v,[[i,i+1,m+i+1,m+i] for i in range(n)],[[(0,.02),(0,.03),(1.2,.03),(1.2,.02)]]*n,'brett0',(.7,.65,.6))
    for y in(-1,1):b.netz([(-.70,y*.26,.36),(.70,y*.26,.36),(.70,y*.205,.36),(-.70,y*.205,.36)],[[0,1,2,3][::-y]],[[(0,.05),(1.4,.05),(1.4,.10),(0,.10)][::-y]],'diele1')
    for s in(-1,1):b.netz([(s*.70,.26*math.cos(a),.36+.30*math.sin(a)) for a in np.linspace(PI,2*PI,9)],[list(range(9))[::-s]],[[(.125+.11*math.cos(a),.125+.11*math.sin(a)) for a in np.linspace(PI,2*PI,9)][::-s]],'hirn');b.netz([(s*.62,.205*math.cos(a),.36+.22*math.sin(a)) for a in np.linspace(PI,2*PI,9)],[list(range(9))[::s]],[[(.125+.10*math.cos(a),.125+.10*math.sin(a)) for a in np.linspace(PI,2*PI,9)][::s]],'hirn',(.6,)*3);b.netz([(s*.70,-.26,.36),(s*.70,.26,.36),(s*.62,.205,.36),(s*.62,-.205,.36)],[[0,1,2,3][::s]],[[(0,.02),(.5,.02),(.5,.08),(0,.08)][::s]],'hirn')
    b.tafel([(-.62,-.19,.31),(.62,-.19,.31),(.62,.19,.31),(-.62,.19,.31)],'eisen',ton=(.30,.42,.48))
    for x in(-.45,.45):b.balken((x,-.26,.07),(x,.26,.07),.14,.14,n=1,krumm=0)
    b.kasten_koll((0,0,.2),(1.4,.52,.4))
@teil('seilrolle',(.6,.6,.25),dict(seil=2),'aufgeschossenes Tau')
def _(b):
    for k in range(4 if b.lod<2 else 1):
        for j,r in enumerate((.26,.205)):b.rohr([((r+.01*nn(k,j,t))*math.cos(t),(r+.01*nn(k,j,t+9))*math.sin(t),.03+.052*k) for t in np.linspace(0,2*PI,(19,13,9)[b.lod])],.028 if b.lod<2 else .09,'korb',7,(1.05,1.,.92))
    b.rohr([(.26,0,.19),(.30,-.16,.10),(.38,-.30,.03),(.30,-.42,.028)],.026,'korb',7,ab=2)
@teil('poller',(.35,.35,1.2),dict(balken=2),'Festmacherpfahl mit Tau')
def _(b):
    b.rohr([(0,0,-1),(.01,0,-.4),(.0,.01,.2),(-.01,0,.8),(0,0,1.0),(0,0,1.08),(0,0,1.13)],lambda q:.155 if q<.7 else .15-.06*max(0,q-.8)/.2,'rinde',14,(.8,.74,.66),0,True)
    for z in(.38,.44,.50):b.rohr([(.17*math.cos(t),.17*math.sin(t),z+.03*t/6.28) for t in np.linspace(0,2*PI,13)],.026,'korb',6,ab=2)
    b.kasten_koll((0,0,.55),(.3,.3,1.1))
@teil('efeu',(2.2,.2,3.0),dict(),'Efeu, wurzelt am Boden und fächert nach oben unregelmäßig auf; Ursprung unten Mitte an der Wand')
def _(b):
    r=b.r;g=(1,1.9,3.4)[b.lod];R=[]
    def ranke(p,w,L,dick,tiefe=0):
        P=[p];l=0
        while l<L:
            w+=r.gauss(0,.20)+.10*(PI/2-w)+(.45*(P[-1].x/abs(P[-1].x)) if abs(P[-1].x)>.75 else 0);s=r.uniform(.13,.22);P.append(P[-1]+Vector((math.cos(w)*s,0,math.sin(w)*s)));l+=s
            if tiefe<2 and l>.35 and r.random()<(.34 if tiefe==0 else .16):ranke(P[-1],w+r.choice((-1,1))*r.uniform(.45,.95),(L-l)*r.uniform(.35,.8)+.15,dick*.6,tiefe+1)
        R.append((P,L,tiefe))
        if b.lod<2 or tiefe==0:b.rohr(P,lambda q:dick*(1-.75*q),'rinde',5 if b.lod==0 else 3)
    for k in range(5):ranke(Vector((r.gauss(0,.10),-.03,-.12)),PI/2+(k-2)*.24+r.gauss(0,.06),r.uniform(1.5,3.0) if k!=2 else 2.9,.022)
    dichte=(74,19,5)[b.lod]
    for P,L,ti in R:
        lang=sum((q-p).length for p,q in zip(P,P[1:]));n=max(1,int(lang*dichte*(1 if ti==0 else .72)))
        for i in range(n):
            q=r.random()**.9;s=q*(len(P)-1);k=min(len(P)-2,int(s));p=P[k].lerp(P[k+1],s-k);br=.15*(1-q)**.7+.018 # zur Spitze laufen die Triebe einzeln aus
            x=p.x+r.gauss(0,br);z=p.z+r.gauss(0,br*.8);k=r.uniform(.5,1.1);jung=.25*q
            if abs(x)>1.12:continue
            blatt(b,(x,-r.uniform(.03,.06+.11*(1-q)),max(.02,z)),r.uniform(-.8,.8),r.randrange(4),.19*g*r.uniform(.62,1.1)*(1-.42*q),r.uniform(.72,1.),(k*(.60+jung),k*(.78+jung*.6),k*.50))
@teil('kraeuter',(1.4,.2,.5),dict(),'Stange mit Kräuterbündeln, hängt an der Wand oder Decke')
def _(b):
    b.balken((-.7,-.10,0),(.7,-.10,0),.03,.03,'brett',n=2,krumm=.02)
    for i in range(7 if b.lod<2 else 3):
        x=-.58+.19*i*(1 if b.lod<2 else 2.6);c=12+b.r.randrange(4);z=c*.25;k=b.U(.75,1.1)
        for w in(.3,1.9):a=w+b.U(-.4,.4);d=Vector((math.cos(a),math.sin(a),0))*.13;p=Vector((x,-.10,-.02));q=p-O*b.U(.30,.40);b.netz([p-d,p+d,q+d,q-d][::-1],[[0,1,2,3]],[[(z+.004,.004),(z+.246,.004),(z+.246,.248),(z+.004,.248)]],'laub',(k,k,k))
@teil('heuhaufen',(2.4,1.8,1.3),dict(stroh=6))
def _(b):
    def fn(a,c):
        w=a*2*PI;x,y=math.cos(w),math.sin(w);k=c*PI/2;q=math.cos(k)**.75*(1+.16*nn(x*1.6,y*1.6,c*2)+.05*nn(x*5,y*5,c*7));return(1.2*x*q,.9*y*q,1.12*math.sin(k)**.9*(1+.12*nn(x*1.2,y*1.2,3)))
    b.flaeche(fn,40,16,'stroh',lambda a,c:(a*4,.02+(1-c)*.95),(1.1,1.05,.95))
    if b.lod==0:
        for i in range(26):a=b.U(0,6.28);r_=b.U(.9,1.15);p=Vector((1.2*math.cos(a)*r_,.9*math.sin(a)*r_,.02+b.U(0,.05)));b.tafel([p,p+Vector((b.U(-.3,.3),b.U(-.3,.3),.02)),p+Vector((b.U(-.1,.1),b.U(-.1,.1),.05))],'stroh',ton=(1.1,1.05,.95))
    b.kasten_koll((0,0,.45),(1.9,1.4,.9))
@teil('heugabel',(.3,.1,1.7),dict(balken=1),'lehnt an der Wand; Ursprung am Boden')
def _(b):
    b.bogen([(0,-.02-.28*(1-t),1.15*t+.45) if 0 else (0,-.30*(1-t),1.3*t) for t in np.linspace(0,1,6)],.03,.032,'diele',oben=(1,0,0))
    for s in(-1,0,1):b.rohr([(0,.0,1.28),(s*.09,-.01,1.40),(s*.11,-.03,1.68)],lambda t:.012*(1-.6*t),'diele0',6)
@teil('karren',(1.1,2.4,1.1),dict(bretter=4,balken=2,eisen=2),'zweirädriger Handkarren')
def _(b):
    for i in range(5):b.balken((-.42,-.75+.0,.62),(.42,-.75,.62),.01,.01,'brett',n=1) if 0 else b.balken((-.40+.20*i,-.75,.60),(-.40+.20*i,.75,.60),.19,.03,'brett',oben=(0,0,1),n=3,krumm=0)
    for s in(-1,1):
        b.balken((s*.42,-1.55,.52),(s*.46,.80,.55),.07,.08,n=5,krumm=.01)
        for k in range(2):b.balken((s*(.50+.03*k),-.75,.70+.17*k),(s*(.50+.03*k),.75,.70+.17*k),.025,.16,'brett',n=3,krumm=0)
        for y in(-.65,.65):b.balken((s*.475,y,.52),(s*.52,y,.98),.05,.05,oben=(0,1,0),n=1,krumm=0)
        M=b.M;b.M=M@Matrix.Translation((s*.66,.05,.44))@Matrix.Rotation(PI/2,4,'Y');b.dreh((0,0,-.03),[(.36,0),(.44,0),(.445,.005),(.445,.055),(.44,.06),(.36,.06),(.36,0)],'balken1',24);b.dreh((0,0,-.09),[(.02,0),(.055,0),(.075,.05),(.075,.13),(.055,.18),(.02,.18)],'balken0',12)
        for i in range(10 if b.lod<2 else 0):a=i/10*2*PI;b.balken((.06*math.cos(a),.06*math.sin(a),0),(.37*math.cos(a),.37*math.sin(a),0),.04,.035,'balken',n=1,krumm=0)
        b.M=M
    b.balken((-.70,.05,.44),(.70,.05,.44),.08,.08,n=2,krumm=0);b.balken((-.46,.76,.80),(.46,.76,.80),.03,.34,'brett',n=2,krumm=0);b.balken((-.40,-1.50,.53),(.40,-1.50,.53),.045,.045,n=2,krumm=0);b.balken((0,-.72,.50),(0,-.72,.02),.05,.05,oben=(0,1,0),n=1,krumm=0)
    b.kasten_koll((0,0,.6),(1.4,1.6,.8))
@teil('geschirr',(.7,.4,.3),dict(ton=2),'Krug, Becher, Schalen auf dem Tisch')
def _(b):
    K=lambda x,y,h,r:b.dreh((x,y,0),[(r*.6,0),(r,h*.35),(r*.92,h*.55),(r*.5,h*.8),(r*.58,h),(r*.5,h),(r*.42,h*.8),(1e-4,h*.78)],'ton',14)
    K(-.2,.05,.27,.085);b.rohr([(-.125,.05,.23),(-.075,.05,.20),(-.07,.05,.13),(-.115,.05,.085)],.011,'ton',6,ab=2)
    for x,y in((.0,-.10),(.10,.10),(.27,-.06)):b.dreh((x,y,0),[(.032,0),(.04,.10),(.034,.10),(.03,.02),(1e-4,.02)],'ton',10,(.9,.95,1.05),ab=2)
    b.dreh((.22,.13,0),[(.04,0),(.09,.03),(.12,.07),(.112,.07),(.08,.035),(1e-4,.02)],'ton',14)
@teil('kerze',(.12,.12,.25),dict(wachs=1),'Licht bei z=0,24')
def _(b):b.dreh((0,0,0),[(1e-4,.0),(.055,0),(.06,.01),(.045,.018),(.02,.02),(.022,.05),(.02,.05)],'messing',12);b.dreh((0,0,.03),[(.017,0),(.018,.12),(.012,.165),(1e-4,.16)],'wachs',10);b.dreh((0,0,.19),[(1e-4,0),(.008,.012),(.006,.03),(1e-4,.055)],'glas',6,(1.5,1.1,.5))
@teil('theke',(3.0,.7,1.1),dict(bretter=5,balken=3),'Ausschank im Gasthaus; Gäste stehen bei -y')
def _(b):
    for i in range(3):b.balken((-1.55,-.24+.24*i,1.07),(1.55,-.24+.24*i,1.07),.236,.06,'diele',n=5,krumm=.004)
    for i in range(14):x=-1.43+.22*i;b.balken((x,-.24,.04),(x,-.24,1.04),.215,.03,'balken',oben=(0,1,0),n=2,krumm=0)
    for x in(-1.5,-.5,.5,1.5):b.balken((x,-.27,0),(x,-.27,1.04),.09,.07,oben=(0,-1,0),n=2,krumm=0);b.balken((x,.24,0),(x,.24,1.04),.07,.07,oben=(0,-1,0),n=2,krumm=0)
    b.balken((-1.5,-.29,.14),(1.5,-.29,.14),.05,.10,n=4,krumm=0);b.balken((-1.45,.02,.5),(1.45,.02,.5),.5,.03,'brett',n=3,krumm=0);b.kasten_koll((0,0,.55),(3.1,.7,1.1))
# ---------------------------------------------------------------- Spuren des Lebens
def matte(b,w,l,stoff,ton,umfang=1.,fransen=True,d=.011):
    """Gewebter Teppich, flach mit kleinen Wellen; Fransen an den Schmalseiten (±x)."""
    r=b.eigen();sa=r.random()*40;ra=lambda x,y:min(1,6*min(.5-abs(x)/w,.5-abs(y)/l));h=lambda x,y:d+ra(x,y)*(.007*max(0,nn(x*1.6+sa,y*1.6))+.010*max(0,nn(x*.9,y*.9+sa)-.25));P=lambda a,c:((a-.5)*w+.012*nn(c*3,sa),(c-.5)*l+.010*nn(a*4,sa+3),h((a-.5)*w,(c-.5)*l))
    b.flaeche(P,18,12,stoff,lambda a,c:(a*w,.006+c*.488),ton)
    if b.lod<2:
        for a0,a1,c0,c1 in((0,1,0,0),(1,1,0,1),(1,0,1,1),(0,0,1,0)):b.flaeche(lambda a,c:(lambda p:(p[0],p[1],p[2]*c))(P(a0+(a1-a0)*a,c0+(c1-c0)*a)),18 if a0!=a1 else 12,1,stoff,lambda a,c:(a*w,.02+.01*c),tuple(.7*q for q in ton))
    if fransen and b.lod==0:
        n=int(l/.028)
        for s in(0,1):
            for i in range(n):
                p=P(s,(i+.5)/n);q=(1 if s else -1);dx=r.uniform(.045,.075);dy=r.uniform(-.014,.014);b.netz([(p[0],p[1]-.008,.010),(p[0],p[1]+.008,.010),(p[0]+q*dx,p[1]+dy+.005,.004),(p[0]+q*dx,p[1]+dy-.005,.004)],[[0,3,2,1] if s else [0,1,2,3]],[[(0,.1),(0,.11),(.06,.11),(.06,.1)]],'leinen',(1.1,1.02,.88))
@teil('teppich',(2.1,1.35,.03),dict(tuch=4),'gewebter Teppich, liegt flach; ohne Kollision')
def _(b):matte(b,2.0,1.35,'wolle',(1.,1.,1.))
@teil('laeufer',(1.0,.42,.02),dict(tuch=1),'Leinenläufer für den Tisch; Ursprung auf der Tischplatte')
def _(b):matte(b,.95,.42,'leinen',(1.12,1.06,.95),d=.006)
@teil('fell',(1.15,.8,.05),dict(tuch=2),'Schaffell vor Herd oder Bett; ohne Kollision')
def _(b):
    r=b.eigen();sa=r.random()*30
    def R(w):
        q=.40+.05*nn(math.cos(w)*2,math.sin(w)*2,sa)
        for z,g,s in((.62,.17,.20),(2.52,.17,.20),(3.76,.16,.20),(5.66,.16,.20),(0,.12,.25)):d=(w-z+PI)%(2*PI)-PI;q+=g*math.exp(-(d/s)**2)
        return q
    def fn(a,c):
        w=a*2*PI;q=R(w)*c;return(q*math.cos(w)*1.15,q*math.sin(w)*.78,.036*(1-c**5)+.004+.010*nn(q*math.cos(w)*16,q*math.sin(w)*16,sa)*(1-c**4)+.006*nn(q*math.cos(w)*40,q*math.sin(w)*40))
    b.flaeche(fn,44,12,'leinen',lambda a,c:(.6*c*math.cos(a*2*PI),.25+.2*c*math.sin(a*2*PI)),(1.25,1.2,1.10))
    for i in range(1900 if b.lod==0 else 0): # Locken
        a=r.random();c=math.sqrt(r.random())*.99;p=Vector(fn(a,c));w=a*2*PI+r.uniform(-1.1,1.1);d=Vector((math.cos(w),math.sin(w),0));q=Vector((-d.y,d.x,0))*r.uniform(.005,.010);L=r.uniform(.045,.08);t=r.uniform(1.05,1.45);u=r.uniform(0,4);b.netz([p-q,p+q,p+d*L*.6+q*.8+O*r.uniform(.008,.016),p+d*L*.6-q*.8+O*.010,p+d*L+O*.003],[[0,3,2,1],[3,4,2]],[[(u,.1),(u,.13),(u+.03,.13),(u+.03,.1)],[(u,.13),(u+.01,.15),(u+.03,.13)]],'leinen',(t,t*.98,t*.92))
@teil('besen',(.4,.3,1.5),dict(balken=1,stroh=1),'Reisigbesen, lehnt an der Wand (Rückseite y=0)')
def _(b):
    r=b.r;u,o=Vector((0,-.24,.30)),Vector((.03,-.03,1.48));b.balken(u,o,.028,.028,'diele',n=4,krumm=.02);k=(o-u).normalized()
    n=70 if b.lod==0 else 16 if b.lod==1 else 6
    for i in range(n):
        w=r.uniform(0,6.28);q=math.sqrt(r.random());a=u+k*.10+Vector((math.cos(w)*.022,math.sin(w)*.022,0));c=u-k*r.uniform(.24,.31)+Vector((math.cos(w)*.12*q,math.sin(w)*.055*q,0));c.z=max(c.z,.004);d=(.007 if b.lod==0 else .02);b.balken(a,c,d,d,'rinde',n=1,krumm=0,fase=0,enden=(0,1),ton=r.uniform(1.,1.5))
    for t in(-.02,.05):
        p=u+k*t;b.rohr([p+Vector((.034*math.cos(q),.034*math.sin(q),0)) for q in np.linspace(0,2*PI,9)],.007,'korb',5,ab=2)
@teil('schuhe',(.32,.34,.16),dict(leder=1),'ein Paar Stiefel, nachlässig hingestellt')
def _(b):
    M=b.M
    for s,(x,y,w) in enumerate(((-.085,.0,.10),(.09,.03,-.22))):
        b.M=M@Matrix.Translation((x,y,0))@Matrix.Rotation(w,4,'Z')
        def fn(a,c):
            w=a*2*PI;cx,cy=math.cos(w),math.sin(w)
            if c<.5: # Fuß: Sohle bis Rist
                t=c*2;vorn=cy<0;L=.165 if vorn else .085;z=.10*t if not vorn else .075*math.sin(t*PI/2);q=(1-.10*t) if not vorn else math.cos(t*PI/2*.72);return(.046*cx*(1-.18*t)*(1.08 if vorn else 1),cy*L*q+(.0 if not vorn else 0),z+.004)
            t=(c-.5)*2;y0=(-.052 if cy<0 else .0765);return(.040*cx*(1+.18*t),(cy*abs(y0))*(1+.06*t)+.012*t,.09+.105*t-.012*cy*t+.004*nn(w,t*3,s)-(.018*(1-t) if cy<0 else 0))
        b.flaeche(fn,18,10,'leder',lambda a,c:(a*.32,.02+.2*(1-c)),(.80,.74,.70));b.flaeche(lambda a,c:(lambda p:(p[0]*(1-.14*c),p[1]*(1-.14*c)+.0016,p[2]-.11*c))(fn(a,1)),14,2,'leder',lambda a,c:(a*.3,.05+.1*c),(.34,.30,.28),True)
        b.balken((0,-.158,.007),(0,.082,.007),.088,.014,'leder',n=1,krumm=0,fase=0,ton=.5)
    b.M=M
@teil('wandhaken',(.95,.3,1.25),dict(bretter=1,tuch=2,leder=1),'Hakenbrett mit Umhang, Hut und Tasche; Ursprung an der Wand in Höhe der Haken, setzen bei 1,65 m')
def _(b):
    b.balken((-.46,-.014,0),(.46,-.014,0),.028,.10,'brett',n=2,krumm=0)
    for x in(-.34,-.06,.30):b.balken((x,-.02,-.01),(x,-.115,.025),.022,.022,'diele',oben=(1,0,0),n=1,krumm=0)
    r=b.eigen();sa=r.random()*20
    def um(a,c): # Umhang: hängt am Haken zusammen, unten weit in Falten
        w=PI*(1+a);B=.035+.17*c**.55;f=1+.20*math.sin(a*PI*7+1)*c**.7;return(-.34+B*math.cos(w)*1.0+.02*nn(c*2,sa),-.03+(.075+.09*c**.6)*math.sin(w)*f,.03-1.08*c+.03*math.sin(a*PI*3)*c)
    b.flaeche(um,34,14,'wolle',lambda a,c:(a*.9,.30+.17*c),(.62,.72,.80));b.flaeche(um,34,14,'wolle',lambda a,c:(a*.9,.30+.17*c),(.3,.33,.36),True)
    def ta(a,c):
        w=a*2*PI;e=lambda v,p:math.copysign(abs(v)**p,v);k=math.sin(max(.02,min(.98,c))*PI)**.35;return(.30+.12*e(math.cos(w),.5)*k,-.068+.045*e(math.sin(w),.6)*k,-.60+.23*c)
    b.flaeche(ta,18,8,'leder',lambda a,c:(a*.6,.02+.2*(1-c)),(1.1,1.02,.95));b.balken((.18,-.115,-.44),(.42,-.115,-.44),.10,.008,'leder',oben=(0,1,.12),n=2,krumm=0,fase=0,ton=.85) if 0 else None
    for s in(-1,1):b.rohr([(.30+s*.10,-.06,-.39),(.30+s*.05,-.075,-.18),(.30,-.10,.035)],.008,'leder',5)
    M=b.M;b.M=M@Matrix.Translation((-.06,-.075,-.03))@Matrix.Rotation(math.radians(74),4,'X');b.dreh((0,0,0),[(.165,.0),(.168,.008),(.10,.014),(.088,.03),(.078,.09),(.045,.115),(1e-4,.118)],'leder',22,(.95,.84,.66));b.M=M
@teil('vorrat',(.8,.25,.75),dict(balken=1,korb=1),'Stange mit Zwiebelzopf, Schinken und Würsten; Ursprung an der Wand in Höhe der Stange, setzen bei 1,95 m')
def _(b):
    r=b.r
    for x in(-.36,.36):b.balken((x,0,-.02),(x,-.17,.01),.03,.04,'diele',oben=(1,0,0),n=1,krumm=0)
    b.balken((-.42,-.14,.02),(.42,-.14,.02),.028,.028,'diele',n=2,krumm=0)
    for x in(-.27,-.17):
        b.rohr([(x,-.14,.02),(x,-.13,-.52)],.008,'korb',5,ab=2)
        for i in range(12 if b.lod==0 else 6):
            z=-.09-.036*i*(1 if b.lod==0 else 2);w=i*2.4;g=r.uniform(.028,.036);b.dreh((x+.030*math.cos(w),-.135+.030*math.sin(w),z),[(1e-4,-g*.9),(g*.75,-g*.6),(g,0),(g*.7,g*.65),(g*.22,g*1.05),(1e-4,g*1.5)],'brot',9,(1.0,.72,.42))
    b.rohr([(.06,-.14,.02),(.06,-.14,-.12)],.005,'korb',5,ab=2);b.dreh((.06,-.135,-.54),[(1e-4,0),(.055,.02),(.088,.09),(.092,.17),(.066,.27),(.032,.36),(.022,.41),(.026,.43),(1e-4,.435)],'brot',14,(.62,.34,.25))
    for x in(.20,.27,.34):b.rohr([(x-.012,-.14,.03),(x-.02,-.135,-.12),(x-.006,-.13,-.25),(x+.018,-.135,-.12),(x+.012,-.14,.03)],.014,'brot',8,(.60,.30,.22))
@teil('holzkorb',(.6,.45,.45),dict(korb=1,holz=1),'Weidenkorb mit Scheiten für den Herd')
def _(b):
    b.dreh((0,0,0),[(.19,0),(.215,.05),(.235,.17),(.24,.25),(.228,.262),(.21,.24),(.20,.12),(.02,.05)],'korb',18)
    for x,y,z,w in((-.10,.0,.25,.2),(.0,.04,.24,-.1),(.10,-.02,.25,.15),(-.05,-.05,.33,-.25),(.06,.03,.34,.3)):scheit(b,(x+.23*math.sin(w),y-.24*math.cos(w),z),(x-.23*math.sin(w),y+.24*math.cos(w),z+.02),.05)
    b.kasten_koll((0,0,.17),(.44,.44,.34))
if __name__=='__main__':
    import teile;bpy.ops.wm.read_factory_settings(use_empty=True);teile.baue(teile.wahl(KLEIN),'Kleinteile',KLEIN)
