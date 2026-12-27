"""Marktstände und Waren. blender -b -P markt.py -- [Namen]. Ursprung Bodenmitte, Verkaufsseite nach -y."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from stuecke import *
MARKT={};teil=register(MARKT,gruppe='kleinteil')
def stand(b,streifen,W=2.5):
    """Gestell, Tisch, Plane aus Bahnen."""
    x0=W/2-.06
    for s in(-1,1):
        b.balken((s*x0,-.62,0),(s*x0,-.62,2.02),.075,.075,oben=(0,-1,0),n=4,krumm=.008);b.balken((s*x0,.78,0),(s*x0,.78,2.52),.08,.08,oben=(0,-1,0),n=4,krumm=.008);b.balken((s*x0,-.70,1.98),(s*x0,.86,2.50),.06,.07,n=3,krumm=0);b.balken((s*x0,-.60,.74),(s*x0,.76,.74),.05,.07,n=2,krumm=0)
        b.balken((s*x0,.76,1.7),(s*(x0-.42),.78,2.42),.05,.06,oben=(0,-1,0),n=2,krumm=0)
    b.balken((-W/2-.08,-.68,1.98),(W/2+.08,-.68,1.98),.06,.06,n=4,krumm=.012);b.balken((-W/2-.08,.80,2.50),(W/2+.08,.80,2.50),.07,.07,n=4,krumm=.012)
    for i in range(4):b.balken((-W/2,-.70+.205*i,.80),(W/2,-.70+.205*i,.80),.198,.035,'diele',n=4,krumm=.004)
    b.balken((-W/2+.1,-.0,.74),(W/2-.1,-.0,.74),.06,.07,n=2,krumm=0);b.balken((-x0,.76,.42),(x0,.76,.42),.05,.10,'brett',n=2,krumm=0)
    n=len(streifen);w=(W+.30)/n;sa=b.r.random()*20;P0,P1=Vector((0,.92,2.64)),Vector((0,-1.10,1.95));L=(P0-P1).length
    def dach(x,c): # hängt zwischen den Stangen leicht durch, vorn schlägt sie um
        p=P0.lerp(P1,c);d=.035*math.sin(PI*min(1,c/.8))+.018*math.sin(x*5+sa)*c+.03*(x/W*2)**2*0;return Vector((x,p.y,p.z-d))
    for i,(st,to) in enumerate(streifen):
        X0=-W/2-.15+w*i;uv=lambda a,c:(c*L,.012+a*min(w,.47));f=lambda a,c:dach(X0+w*a,c)
        b.flaeche(f,4,10,st,uv,to,True);b.flaeche(lambda a,c:f(a,c)-Vector((0,0,.006)),4,10,st,uv,tuple(q*.72 for q in to))
        vz=lambda a,c:f(a,1)+Vector((0,-.018*c-.012*math.sin(a*6+i),-c*(.15+.075*math.sin(a*PI))));b.flaeche(vz,6,2,st,lambda a,c:(c*.2+L,.012+a*min(w,.47)),to,True);b.flaeche(lambda a,c:vz(a,c)+Vector((0,.006,0)),6,2,st,lambda a,c:(c*.2+L,.012+a*min(w,.47)),tuple(q*.7 for q in to))
    for s in(-1,1):b.rohr([(s*x0,-.68,2.0),(s*(x0+.35),-1.25,.02)],.010,'korb',5,ab=2);b.balken((s*(x0+.35),-1.22,-.05),(s*(x0+.38),-1.32,.18),.03,.03,'balken',oben=(1,0,0),n=1,krumm=0,ab=2)
    b.kasten_koll((0,-.40,.42),(W,.80,.84))
    for s in(-1,1):b.kasten_koll((s*x0,.78,1.25),(.09,.09,2.5));b.kasten_koll((s*x0,-.62,1.0),(.08,.08,2.0))
def schuerze(b,W,ton):
    r=b.eigen();sa=r.random()*9;f=lambda a,c:((a-.5)*W,-.815-.018*math.sin(a*40+sa)*c-.02*c,.82-.66*c);n=max(1,round(W/.47))
    for i in range(n):g=lambda a,c,i=i:f((i+a)/n,c);b.flaeche(g,6,4,'leinen',lambda a,c:(c*.7,.012+a*.46),ton,True)
KISTE=dict(w=.52,t=.40,h=.17)
def steige(b,x,y,z,dreh=0.,neig=.22):
    """Flache Holzkiste, schräg zum Käufer; gibt die Matrix der Füllhöhe zurück."""
    M=b.M;b.M=M@Matrix.Translation((x,y,z))@Matrix.Rotation(dreh,4,'Z')@Matrix.Rotation(neig,4,'X');w,t,h=KISTE['w'],KISTE['t'],KISTE['h']
    for s in(-1,1):
        for k in range(2):b.balken((-w/2,s*t/2,.05+.085*k),(w/2,s*t/2,.05+.085*k),.014,.075,'brett',n=1,krumm=0);b.balken((s*w/2,-t/2,.05+.085*k),(s*w/2,t/2,.05+.085*k),.014,.075,'brett',n=1,krumm=0)
    b.tafel([(-w/2,-t/2,.02),(w/2,-t/2,.02),(w/2,t/2,.02),(-w/2,t/2,.02)],'brett0',0,(.7,.66,.6));R=b.M;b.M=M;return R
def fuell(b,x,y,z,frucht,dreh=0.,g=.036,neig=.22):
    R=steige(b,x,y,z,dreh,neig);M=b.M;b.M=R;w,t=KISTE['w']-.05,KISTE['t']-.05;r=b.r
    if b.lod==2:b.flaeche(lambda a,c:((a-.5)*w,(c-.5)*t,.13+.04*math.sin(a*PI)*math.sin(c*PI)),4,4,frucht[0],lambda a,c:(a*.4,.02+c*.1),frucht[1][0])
    else:
        nx,ny=int(w/g/2.05),int(t/g/2.05);n=8 if b.lod==0 else 5
        b.tafel([(-w/2,-t/2,.11),(w/2,-t/2,.11),(w/2,t/2,.11),(-w/2,t/2,.11)],frucht[0],0,tuple(.45*q for q in frucht[1][0]))
        for lage in range(2 if b.lod==0 else 1):
            for i in range(nx-lage):
                for j in range(ny-lage):
                    px=-w/2+g+(i+lage*.5)*(w-2*g)/max(1,nx-1);py=-t/2+g+(j+lage*.5)*(t-2*g)/max(1,ny-1);to=r.choice(frucht[1]);q=r.uniform(.86,1.10);k=r.uniform(.8,1.15);b.dreh((px+r.uniform(-.005,.005),py+r.uniform(-.005,.005),.125+lage*g*1.35+r.uniform(-.004,.006)),[(1e-4,-g*frucht[2]*q),(g*.80*q,-g*.55*frucht[2]*q),(g*q,.05*g),(g*.74*q,g*.66*frucht[2]*q),(g*.18,g*.90*frucht[2]*q),(1e-4,g*.84*frucht[2]*q)],frucht[0],n,tuple(c*k for c in to),achse=(r.uniform(-.7,.7),r.uniform(-.7,.7),1))
    b.M=M
APFEL=('wachs',[(.62,.14,.08),(.72,.24,.09),(.60,.42,.10)],.92);BIRNE=('wachs',[(.62,.58,.18),(.55,.55,.16)],1.35);RUEBE=('wachs',[(.80,.36,.10),(.76,.30,.08)],1.5);KOHL=('laub',[(.62,.95,.55),(.75,1.05,.62)],.95);PFLAUME=('wachs',[(.20,.12,.26),(.26,.13,.24)],1.12)
def kohl(b,x,y,z,g=.10):
    if b.lod==2:b.kugel((x,y,z+g*.8),g,'moos0',8,.85,(.9,1.25,.7));return
    b.kugel((x,y,z+g*.85),g*.92,'gruen',12,.88,(1.5,1.75,1.05))
    r=b.r
    for i in range(7 if b.lod==0 else 4):
        w=i*2.4+r.random();c,s=math.cos(w),math.sin(w);q=lambda a,k:Vector((x,y,z+g*.06))+Vector((c*(.55+.62*k),s*(.55+.62*k),0))*g*(1.0)+Vector((-s,c,0))*(a-.5)*g*1.7*math.sin(PI*(.18+.72*k))+Vector((0,0,g*1.35*k**1.1-.35*g*(a-.5)**2*4*k));b.flaeche(q,4,4,'gruen',lambda a,k:(a*.15,.02+k*.12),(1.25,1.6,.9));b.flaeche(q,4,4,'gruen',lambda a,k:(a*.15,.02+k*.12),(1.0,1.3,.75),True)
@teil('stand_gemuese',(2.8,2.2,2.6),dict(balken=3,bretter=4,tuch=6),'Marktstand mit rot-heller Plane, Obst und Gemüse; Händler steht bei y=0,5')
def _(b):
    R,H=('leinen',(.95,.26,.17)),('leinen',(1.22,1.14,.98));stand(b,[R,H,R,H,R,H,R]);schuerze(b,2.42,(1.05,.96,.80))
    for x,f,g in((-.93,APFEL,.036),(-.36,BIRNE,.032),(.22,RUEBE,.030),(.80,PFLAUME,.024)):b.balken((x-.2,-.20,.86),(x+.2,-.20,.86),.06,.08,'brett',n=1,krumm=0,ab=1);fuell(b,x,-.46,.84,f,b.U(-.05,.05),g)
    for x,y in((-.95,.02),(-.72,.06),(-.84,-.0)):kohl(b,x+.1,y+.02,.82+(.13 if y==0 else 0),.10)
    for i in range(3):polster(b,(.9-.17*i,.02,.875),(.15,.24,.11),'brot',.7,(1.05,)*3,10,6)
    for x,y,w in((-1.0,-1.12,.3),(-.42,-1.16,-.2)):fuell(b,x,y,.0,KOHL if x<-.6 else APFEL,w,.075 if x<-.6 else .038,.05)
    b.kasten_koll((-.72,-1.14,.12),(1.2,.5,.24))
@teil('stand_fisch',(2.8,2.2,2.6),dict(balken=3,bretter=4,tuch=6),'Marktstand mit blaugrauer Plane, Fisch auf nassen Brettern, Fässer; für den Hafen')
def _(b):
    R,H=('leinen',(.42,.56,.66)),('leinen',(1.14,1.12,1.04));stand(b,[R,H,R,H,R,H,R]);r=b.r
    def fisch(x,y,z,l,w,to):
        M=b.M;b.M=M@Matrix.Translation((x,y,z))@Matrix.Rotation(w,4,'Z')@Matrix.Rotation(.25,4,'Y');n=(10,12) if b.lod==0 else(6,6)
        def f(a,c):
            t=c;q=(math.sin(min(1,t*1.12)*PI)**.62 if t<.86 else .30*(1-(t-.86)*1.2));q=max(.03,q);k=a*2*PI;h=.115*l*2.0*q*.5;b_=.055*l*2*q*.5
            if t>.90:h+=.35*l*(t-.90)*2.2;b_*=.35
            return(b_*math.cos(k),(t-.5)*l,h*math.sin(k)+.06*l)
        
        for q,(o,u) in enumerate(((0,.5),(.5,1))):b.flaeche(lambda a,c:f(o+(u-o)*a,c),n[0]//2,n[1],'wachs',lambda a,c:(c*l,.01+.10*a),tuple(v*(.42 if q==0 else 1.) for v in to)) # dunkler Rücken, heller Bauch
        b.M=M
    b.stein((-.30,-.40,.845),(1.75,.62,.05),rund=.02,n=3,moos=0,ton=.62,beule=.02,stoff='schiefer')
    for i in range(9 if b.lod<2 else 5):fisch(-1.02+.185*i*(1 if b.lod<2 else 1.8),-.42+r.uniform(-.03,.03),.88,r.uniform(.40,.52),r.uniform(-.12,.12),((.62,.72,.82),(.70,.74,.72),(.80,.62,.52))[i%3])
    for i in range(4 if b.lod<2 else 0):fisch(-.75+.30*i,-.16,.885,.30,1.45+r.uniform(-.1,.1),(.72,.78,.84))
    M=b.M
    for x,y,s in((.92,-.42,.52),(-1.05,.38,1.),(.85,.42,1.)):
        z=.82 if s<1 else 0;h=.40 if s<1 else .62;q=dauben(b,(x,y,z),h,.17 if s<1 else .24,.18 if s<1 else .27,.19 if s<1 else .25,14,innen=True);reif(b,(x,y,z),q,h,.2,n=14);reif(b,(x,y,z),q,h,.82,n=14);b.dreh((x,y,z+h*.86),[(.17 if s<1 else .23,0),(1e-4,.02)],'messing',12,(.5,.6,.62))
        for k in range(5 if b.lod==0 else 0):w=k*1.3;b.M=M@Matrix.Translation((x+.08*math.cos(w),y+.08*math.sin(w),z+h*.90));fisch(0,0,0,.24,w,(.6,.7,.8));b.M=M
    for i in range(5 if b.lod<2 else 3):
        x=-.95+.42*i;b.rohr([(x,-.72,1.96),(x,-.72,1.78)],.004,'korb',4,ab=1);b.M=M@Matrix.Translation((x,-.74,1.58))@Matrix.Rotation(PI/2,4,'X');fisch(0,0,-.02,.38,0,(.72,.58,.40));b.M=M
    for x in(-1.05,.85):b.kasten_koll((x,.40,.31),(.5,.5,.62))
@teil('stand_toepfer',(2.8,2.2,2.6),dict(balken=3,bretter=4,tuch=6),'Marktstand mit grüner Plane: Krüge, Schalen, Körbe, Stoffballen')
def _(b):
    R,H=('leinen',(.42,.56,.34)),('leinen',(1.16,1.06,.84));stand(b,[R,R,H,R,H,R,R]);r=b.r
    def krug(x,y,z,g,to,art=0):
        P=[[(.040,0),(.062,.05),(.068,.10),(.045,.17),(.036,.20),(.046,.225),(.038,.222),(.028,.19)],[(.05,0),(.095,.05),(.105,.075),(.098,.074),(.04,.02)],[(.05,0),(.085,.07),(.09,.13),(.06,.19),(.066,.21),(.055,.20)]][art];b.dreh((x,y,z),[(p*g,h*g) for p,h in P],'ton',16,to)
        if art!=1:b.rohr([(x+.045*g,y,z+.20*g),(x+.10*g,y,z+.17*g),(x+.068*g,y,z+.09*g)],.008*g,'ton',6,to,ab=2)
    T=((1,1,1),(1.35,1.1,.82),(.62,.72,.74),(.8,.62,.5))
    for i in range(6):krug(-1.05+.21*i,-.56+r.uniform(-.03,.03),.82,r.uniform(.9,1.15),T[i%4],i%3)
    for i in range(5):krug(-1.0+.25*i,-.22+r.uniform(-.03,.03),.82,r.uniform(1.2,1.55),T[(i*3+1)%4],(i*2)%3)
    for i in range(4):krug(-.88+.02*i,-.40,.82+.022*i,.95,T[i%2],1)
    for k,(st,to) in enumerate((('wolle',(1,1,1)),('leinen',(1.1,1.0,.82)),('leinen',(.40,.52,.62)),('leinen',(.80,.36,.22)),('leinen',(.52,.62,.36)))):
        y=-.56+.105*(k%3)+(.05 if k>2 else 0);z=.875+(.095 if k>2 else 0);b.dreh((.36,y+.10*(k//3)*0,z),[(1e-4,0),(.052,0),(.052,.80),(1e-4,.80)],st,12,to,achse=(1,0,0))
    b.flaeche(lambda a,c:(.42+.55*a,-.61-.03*math.sin(c*PI/2)-.10*(c<.0),.93-.0*c) if c<.01 else (.42+.55*a,-.60-.11-.015*math.sin(a*20)*c-.13*min(1,c*4)*0-.09,.90-.52*c),10,6,'wolle',lambda a,c:(a*.55,.02+.46*c),(1,1,1),True)
    for x,y,g in((-.95,-1.1,1.),(-.45,-1.18,.8)):b.dreh((x,y,0),[(.15*g,0),(.19*g,.08*g),(.22*g,.24*g),(.235*g,.27*g),(.20*g,.25*g),(.16*g,.05*g)],'korb',18)
    for x,y in((.62,-1.12),(.98,-1.2)):krug(x,y,0,2.4,T[int(x*10)%4],0)
    b.kasten_koll((-.70,-1.14,.14),(.95,.45,.28));b.kasten_koll((.80,-1.16,.25),(.65,.35,.5))
@teil('stand_leer',(2.8,2.2,2.6),dict(balken=3,bretter=3,tuch=5),'leerer Marktstand zum Selbstbestücken',platz=[[-.8,-.4,.82],[0,-.4,.82],[.8,-.4,.82]])
def _(b):
    R,H=('leinen',(1.18,1.08,.88)),('leinen',(1.05,.96,.78));stand(b,[H,R,H,R,H,R,H])
if __name__=='__main__':
    import teile;bpy.ops.wm.read_factory_settings(use_empty=True);teile.baue(teile.wahl(MARKT),'Kleinteile',MARKT)
