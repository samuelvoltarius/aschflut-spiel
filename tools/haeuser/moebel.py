"""Möbel. blender -b -P moebel.py -- [Namen] [--teil i/n]. Ursprung: Bodenmitte; Bett, Regal, Truhe und Herd mit der Rückseite nach +y."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from stuecke import *
MOEBEL={};teil=register(MOEBEL,gruppe='moebel')
@teil('bett',(1.1,2.1,1.15),dict(balken=2,bretter=4,tuch=3,stroh=2),'Kopfende bei +y',platz=[[0,.62,.5]])
def _(b):
    W,L=.52,1.02
    for sx in(-1,1):
        for y,h in((-L,.74),(L,1.12)):b.balken((sx*W,y,0),(sx*W,y,h),.10,.10,oben=(0,-1,0),n=4,krumm=0);b.kugel((sx*W,y,h+.035),.048,'balken1',10,.9)
        b.balken((sx*W,-L,.34),(sx*W,L,.34),.06,.20,'balken',n=5,krumm=.0)
    for k in range(3):b.balken((-W,L,.56+.17*k),(W,L,.56+.17*k),.035,.166,'diele',n=3,krumm=0)
    b.bogen([(-W+W*2*t,L,1.01+.13*math.sin(PI*t)) for t in np.linspace(0,1,9)],.05,.09,'balken')
    for k in range(2):b.balken((-W,-L,.40+.17*k),(W,-L,.40+.17*k),.035,.166,'diele',n=3,krumm=0)
    b.balken((-W,-L,.70),(W,-L,.70),.06,.07,n=3,krumm=.006);b.tafel([(-W,L,.36),(W,L,.36),(W,-L,.36),(-W,-L,.36)][::-1],'brett0')
    polster(b,(0,0,.45),(2*W-.05,2*L-.10,.22),'leinen',.22,(.95,.90,.80),18,8);polster(b,(-.02,.76,.60),(.74,.40,.17),'leinen',.45,(1.05,1.02,.97),14,8,.03)
    tuch(b,(0,-.27,.562),2*W-.06,1.42,.3,'wolle',.010,14,14,(.13,.02),uvm=1.35);b.bogen([(-W+.0+(2*W)*t,.44,.585+.012*math.sin(PI*t)) for t in np.linspace(.02,.98,7)],.17,.045,'balken') if 0 else polster(b,(0,.45,.585),(2*W+.0,.20,.06),'leinen',.35,(1.0,.97,.9),16,8)
    b.kasten_koll((0,0,.32),(1.12,2.1,.64));b.kasten_koll((0,1.02,.85),(1.12,.08,.45))
@teil('tisch',(1.8,.85,.77),dict(balken=2,bretter=3),platz=[[0,0,.77]])
def _(b):
    for i in range(4):b.balken((-.9+b.U(-.008,.008),-.32+.213*i,.745),(.9+b.U(-.008,.008),-.32+.213*i,.745),.208,.05,'diele',n=5,krumm=.004)
    for s in(-1,1):b.balken((s*.86,-.42,.745),(s*.86,.42,.745),.09,.052,'diele',n=2,krumm=0)
    for x in(-.62,.62):
        b.balken((x,-.36,.05),(x,.36,.05),.10,.10,n=3,krumm=0);b.balken((x,-.34,.675),(x,.34,.675),.09,.09,n=3,krumm=0)
        for s in(-1,1):b.bogen([(x,s*(.27-.17*math.sin(PI*t)),.09+.55*t) for t in np.linspace(0,1,8)],.075,.085,oben=(1,0,0))
    b.balken((-.78,0,.36),(.78,0,.36),.05,.11,n=4,krumm=0)
    for s in(-1,1):b.balken((s*.70,0,.28),(s*.70,0,.45),.03,.03,'brett',oben=(0,1,0),n=1,krumm=0,ab=2)
    b.kasten_koll((0,0,.385),(1.8,.85,.77))
@teil('bank',(1.7,.34,.46),dict(balken=1,bretter=1),platz=[[-.45,0,.46],[.45,0,.46]])
def _(b):
    b.balken((-.85,0,.435),(.85,0,.435),.33,.055,'diele',n=6,krumm=.006)
    for x in(-.62,.62):
        for s in(-1,1):b.balken((x+s*0+(.05 if x>0 else -.05),s*.155,0),(x,s*.09,.42),.055,.055,oben=(1,0,0),n=2,krumm=0)
        b.balken((x*1.04,-.12,.17),(x*1.04,.12,.17),.04,.05,n=1,krumm=0)
    b.balken((-.63,0,.18),(.63,0,.18),.045,.05,n=3,krumm=0);b.kasten_koll((0,0,.23),(1.7,.33,.46))
@teil('hocker',(.38,.38,.46),dict(balken=1),platz=[[0,0,.46]])
def _(b):
    r=.185;b.dreh((0,0,.41),[(r-.02,0),(r,.012),(r,.038),(r-.012,.05)],'diele0',16);scheibe(b,(0,0,.46),r-.012,3,'diele')
    b.tafel([((r-.02)*math.cos(-a),(r-.02)*math.sin(-a),.41) for a in np.linspace(0,2*PI,9)[:-1]],'brett0')
    for i in range(3):a=i*2.094+.5;b.balken((.20*math.cos(a),.20*math.sin(a),0),(.11*math.cos(a),.11*math.sin(a),.42),.045,.045,oben=(0,0,1),n=2,krumm=0)
    b.kasten_koll((0,0,.23),(.36,.36,.46))
@teil('truhe',(1.1,.56,.64),dict(bretter=4,eisen=3),'öffnet nach -y')
def _(b):
    w,t=.55,.27
    for k in range(2):
        z=.16+.19*k
        for s in(-1,1):b.balken((-w,s*(t-.015),z),(w,s*(t-.015),z),.03,.186,'diele',n=4,krumm=0,ton=.72)
        for s in(-1,1):b.balken((s*(w-.015),-t+.03,z),(s*(w-.015),t-.03,z),.03,.186,'diele',n=2,krumm=0,ton=.72)
    b.tafel([(-w,-t,.07),(w,-t,.07),(w,t,.07),(-w,t,.07)][::-1],'brett0')
    for sx in(-1,1):
        for sy in(-1,1):b.balken((sx*(w-.05),sy*(t-.05),0),(sx*(w-.05),sy*(t-.05),.08),.09,.09,oben=(0,-1,0),n=1,krumm=0)
    n=7;P=[(-(t+.008)*math.cos(PI*i/n),.455+.17*math.sin(PI*i/n)) for i in range(n+1)]
    for i in range(n):
        a,c=P[i],P[i+1];y,z=(a[0]+c[0])/2,(a[1]+c[1])/2;N=Vector((0,y*.17/t**1,(z-.455)*1.6+.02)).normalized();b.balken((-w-.012,y,z),(w+.012,y,z),math.dist(a,c)+.004,.026,'diele',oben=N,n=4,krumm=0,ton=b.U(.62,.8))
    for s in(-1,1):Q=[(s*(w-.012),y,z-.006) for y,z in P];b.tafel(Q[::-s],'diele1',ton=(.7,.68,.62))
    for x in(-.36,.36):
        b.bogen([(x,p[0]*1.055,.455+(p[1]-.455)*1.10) for p in P],.05,.008,'eisen',oben=(0,0,1)) if 0 else [b.netz([(x+sx*.028,P[i+k][0]*1.07,.452+(P[i+k][1]-.455)*1.115) for k in(0,1) for sx in(-1,1)],[[0,1,3,2]],[[(0,.02),(0,.07),(.08,.07),(.08,.02)]],'eisen',(1.3,)*3) for i in range(n)]
        for s in(-1,1):b.balken((x,s*(t+.004),.075),(x,s*(t+.004),.452),.055,.009,'eisen',oben=(0,s,0),n=1,krumm=0,ton=1.3)
    for sx in(-1,1):b.balken((sx*(w-.02),-t-.003,.075),(sx*(w-.02),-t-.003,.452),.06,.009,'eisen',oben=(0,-1,0),n=1,krumm=0,ton=1.3)
    b.balken((0,-t-.008,.33),(0,-t-.008,.47),.12,.014,'eisen',oben=(0,-1,0),n=1,krumm=0,ton=1.4);b.rohr([(.045*math.sin(a),-t-.022,.385-.045*math.cos(a)) for a in np.linspace(0,2*PI,11)],.008,'messing',6,ab=2);b.kasten_koll((0,0,.31),(1.12,.56,.62))
@teil('regal',(1.2,.36,1.95),dict(bretter=5,ton=2),'mit Krügen, Schalen, Korb und Brot',platz=[[0,0,.48],[0,0,.93],[0,0,1.38]])
def _(b):
    w,t=.58,.17
    for s in(-1,1):b.balken((s*w,0,0),(s*w,0,1.90),.045,2*t,'diele',oben=(0,1,0),n=5,krumm=0,ton=.8) if 0 else [b.balken((s*w,y,0),(s*w,y,1.90),.045,.165,'diele',oben=(0,1,0),n=4,krumm=0,ton=.8) for y in(-.085,.085)]
    for i in range(6):b.balken((-w+.1+.193*i,t-.008,.08),(-w+.1+.193*i,t-.008,1.86),.19,.016,'brett',oben=(0,1,0),n=1,krumm=0,ton=b.U(.6,.75))
    for z in(.10,.46,.91,1.36,1.84):b.balken((-w+.02,-.01,z),(w-.02,-.01,z),2*t-.02,.032,'diele',n=4,krumm=.004,ton=.9)
    b.balken((-w-.06,-.02,1.92),(w+.06,-.02,1.92),2*t+.06,.04,'balken',n=3,krumm=0)
    for z in(.925,1.375):b.balken((-w,-t+.004,z+.03),(w,-t+.004,z+.03),.016,.03,'balken',n=2,krumm=0,ab=2)
    K=lambda x,z,h,r,s='ton',to=(1,1,1):b.dreh((x,.01,z),[(r*.65,0),(r,h*.35),(r*.95,h*.6),(r*.55,h*.86),(r*.65,h),(r*.5,h),(r*.45,h*.85),(1e-4,h*.8)],s,10,to)
    K(-.40,.476,.30,.12);K(-.13,.476,.24,.10,to=(.8,.85,.9));K(.36,.476,.34,.13,to=(1.1,1,.9));K(-.44,1.376,.20,.075,to=(.85,.9,1.));K(-.27,1.376,.16,.065);K(.45,1.376,.24,.085)
    for i in range(4):b.dreh((-.36,0,.926+.035*i),[(.05,0),(.11,.03),(.13,.05),(.12,.05),(1e-4,.03)],'ton',14,(1-.06*i,)*3,ab=2 if i else 0)
    b.dreh((.02,0,.926),[(.10,0),(.13,.06),(.14,.15),(.13,.155),(.12,.10),(1e-4,.09)],'korb',16);polster(b,(.02,0,1.06),(.20,.15,.11),'brot',.75,nu=12,nv=8);polster(b,(.36,0,.985),(.28,.17,.12),'brot',.7,(.95,)*3,14,8)
    for i in range(5):b.dreh((.02+.07*i,.02,1.376),[(.028,0),(.034,.09),(.028,.09),(1e-4,.02)],'messing' if i%2 else 'ton',10,ab=2)
    K(-.30,.116,.26,.13,to=(.7,.7,.72));b.dreh((.25,0,.116),[(.13,0),(.16,.12),(.17,.24),(.155,.24),(.14,.12),(1e-4,.05)],'korb',16);b.kasten_koll((0,0,.97),(1.24,.36,1.94))
@teil('herd',(1.5,1.0,2.95),dict(stein=12,lehm=3,eisen=2),'gemauerte Feuerstelle mit Kessel und Rauchfang; Rückseite an der Wand oder am Schornstein; Glut bei (0,-0,48,0,45)',platz=[])
def _(b):
    r=b.r
    def lage(x0,x1,y,z,h,t=.18,ax=0):
        p=x0
        while p<x1-.01:
            w=min(r.uniform(.20,.36),x1-p);w=x1-p if x1-p-w<.12 else w;b.stein((p+w/2,y,z+h/2) if not ax else(y,p+w/2,z+h/2),(w-.010,t,h-.010) if not ax else(t,w-.010,h-.010),rund=.12,n=3,moos=0,beule=.10);p+=w
    if b.lod<2:
        for k in range(2):lage(-.74,.74,-.88,.17*k,.17);lage(-.79,-.02,-.65,.17*k,.17,.18,1);lage(-.79,-.02,.65,.17*k,.17,.18,1)
        for k in range(5):
            for s in(-1,1):lage(-.62,-.02,s*.63,.40+.20*k,.20,.22,1);b.stein((s*.63,-.60,.50+.20*k),(.23,.16,.19),rund=.12,n=3,moos=0)
        b.balken((0,-.80,.16),(0,0,.16),1.2,.32,'lehm',n=1,krumm=0,fase=0)
        for s in(-1,1):b.balken((s*.63,-.58,.9),(s*.63,0,.9),.15,1.0,'lehm',n=1,krumm=0,fase=0)
    else:
        b.balken((0,-.97,.17),(0,0,.17),1.5,.34,'fels',n=1,krumm=0)
        for s in(-1,1):b.balken((s*.63,-.68,.87),(s*.63,0,.87),.23,1.06,'fels',n=1,krumm=0)
    for x in(-.5,0,.5):b.stein((x,-.84,.37),(.49,.27,.09),rund=.05,n=3,moos=0,beule=.04)
    for x in(-.5,0,.5):b.stein((x,-.36,.37),(.49,.68,.09),rund=.05,n=3,moos=0,beule=.03)
    b.feld((.54,-.03,.40),-X,O,1.08,1.05,'putz',teil=.2,beule=.02,ton=(.16,.14,.12))
    H=[(.76,-.80,1.42),(.76,-.80,1.56),(.45,-.50,2.25),(.42,-.46,2.95)]
    for (w0,y0,z0),(w1,y1,z1) in zip(H,H[1:]):V=lambda z:.03+(3-z)*.6;b.netz([(-w0,y0,z0),(w0,y0,z0),(w1,y1,z1),(-w1,y1,z1),(w0,0,z0),(w1,0,z1),(-w0,0,z0),(-w1,0,z1)],[[0,1,2,3],[1,4,5,2],[6,0,3,7]],[[(0,V(z0)),(2*w0,V(z0)),(w0+w1,V(z1)),(w0-w1,V(z1))],[(0,V(z0)),(-y0,V(z0)),(-y1,V(z1)),(0,V(z1))],[(0,V(z0)),(-y0,V(z0)),(-y1,V(z1)),(0,V(z1))][::1]],'putz',(.80,.74,.66));b.netz([(-w0+.03,y0+.03,z0),(w0-.03,y0+.03,z0),(w1-.03,y1+.03,z1),(-w1+.03,y1+.03,z1)],[[3,2,1,0]],[[(0,.02),(1,.02),(1,.2),(0,.2)]],'kohle')
    b.balken((-.84,-.80,1.45),(.84,-.80,1.45),.16,.17,'balken',n=5,krumm=.0)
    for s in(-1,1):b.balken((s*.76,-.80,1.45),(s*.76,0,1.45),.10,.15,'balken',n=2,krumm=0);b.balken((s*.63,-.72,.42),(s*.63,-.72,1.37),.12,.12,'balken',oben=(0,1,0),n=3,krumm=0) if 0 else None
    glut(b,0,-.42,.42,.30,.22)
    for i,(a,w) in enumerate(((.2,.24),(1.3,.26),(2.4,.23),(3.3,.25),(4.4,.24),(5.4,.26))):scheit(b,(w*math.cos(a),-.42+w*.8*math.sin(a),.44),(.05*math.cos(a),-.42+.05*math.sin(a),.52),.045,.55)
    b.rohr([(0,-.42,1.60),(0,-.42,1.02)],.008,'eisen',6);R=.155;b.dreh((0,-.42,.70),[(1e-4,0),(R*.6,.012),(R*.95,.07),(R,.13),(R*.86,.20),(R*.92,.215),(R*.84,.215),(R*.8,.19),(1e-4,.17)],'eisen',18,(.75,)*3);b.rohr([(R*.88*math.cos(t),-.42,.90+.15*math.sin(t)) for t in np.linspace(0,PI,9)],.008,'eisen',6,ab=2)
    if b.lod<2:
        for x,k in((-.52,0),(-.36,1),(.42,0)):b.dreh((x,-.84,1.535),[(.045,0),(.06,.06),(.035,.13),(.042,.15),(.03,.15),(1e-4,.12)],'ton' if k==0 else 'messing',12)
    b.kasten_koll((0,-.45,.21),(1.5,.95,.42));b.kasten_koll((-.63,-.33,.9),(.24,.68,1.05));b.kasten_koll((.63,-.33,.9),(.24,.68,1.05));b.kasten_koll((0,-.35,2.2),(1.3,.75,1.5))
if __name__=='__main__':
    import teile;bpy.ops.wm.read_factory_settings(use_empty=True);teile.baue(teile.wahl(MOEBEL),'Moebel',MOEBEL)
