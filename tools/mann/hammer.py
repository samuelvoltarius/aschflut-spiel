# Entwurf der Hammerbewegungen des Glockenhueters am echten Skelett, ohne Spiel.
# python hammer.py AUSFUHR ZIEL.npz   Danach hammerbild.py. Achsen riglokal: +x rechts, +y oben, +z vorn, Meter.
# u = 0 Beginn, 1 = Treffer (p.frei), 2 = Ende (p.ausklang)
import sys,os,json,struct,numpy as np
sys.path.insert(0,os.path.dirname(__file__));from lies import Mensch
O='D:/Aschflut/Vorlage/assets/hero1.bin'
b=open(O,'rb').read();J=json.loads(b[4:4+struct.unpack_from('<I',b)[0]])['joints'];eltern={k:p for k,p,_ in J}
m=Mensch(sys.argv[1]);N=m.gelenk;I={n:i for i,n in enumerate(N)}
def kette(k):
    r=[]
    while k:r.append(k);k=eltern.get(k)
    return r
kinder={n:[I[k] for k in N if k in eltern and n in kette(k)] for n in N if n in eltern}
nrm=lambda v:v/np.linalg.norm(v)
def dreh(ax,g):
    a=nrm(np.asarray(ax,float));w=np.radians(g);K=np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]]);return np.eye(3)+np.sin(w)*K+(1-np.cos(w))*K@K
def euler(p,g,r): # Unity: z, x, y; Linkssystem entspricht hier denselben Formeln
    return dreh([0,1,0],g)@dreh([1,0,0],p)@dreh([0,0,1],r)
def vonzu(a,b):
    a,b=nrm(a),nrm(b);c=np.cross(a,b);s=np.linalg.norm(c);return np.eye(3) if s<1e-7 else dreh(c,np.degrees(np.arctan2(s,a@b)))
def basis(z,y):
    z=nrm(z);x=nrm(np.cross(y,z));return np.stack([x,np.cross(z,x),z],1)
class Figur:
    def __init__(s,p,R):s.p=p.copy();s.R=R.copy()
    def um(s,n,D):
        o=s.p[I[n]].copy();k=kinder[n];s.p[k]=(s.p[k]-o)@D.T+o;s.R[k]=D@s.R[k]
    def bein(s,a,b_,c,ziel,pol):
        A,B,C=s.p[I[a]],s.p[I[b_]],s.p[I[c]];l1=np.linalg.norm(B-A);l2=np.linalg.norm(C-B);d=ziel-A;l=min(np.linalg.norm(d),(l1+l2)*.9985);d=nrm(d);z=A+d*l
        x=(l1*l1-l2*l2+l*l)/(2*l);h=np.sqrt(max(0,l1*l1-x*x));q=pol-A;q=nrm(q-d*(q@d));K=A+d*x+q*h
        s.um(a,vonzu(B-A,K-A));s.um(b_,vonzu(s.p[I[c]]-s.p[I[b_]],z-s.p[I[b_]]));return np.linalg.norm(ziel-z)
def grund(k):
    G,_=m.bild(k);p=G[:,:3,3];q=p[I['thigh_r']]-p[I['thigh_l']];q[1]=0;q=nrm(q);v=np.cross(q,[0,1,0]);f=sum(p[I['ball_'+s]]-p[I['foot_'+s]] for s in'lr');v=-v if v@f<0 else v;A=np.stack([q,[0,1,0],v]);o=p[I['pelvis']]*[1,0,1]
    return Figur((p-o)@A.T,A@G[:,:3,:3]),A,o
# Kanaele: Becken x y z | Becken Gier Nick | Rumpf Gier Nick Roll | FussL x z Gier hub | FussR x z Gier hub | H xyz | Stiel xyz | Schlagseite xyz
# Fuss: hub > 0 hebt den ganzen Fuss, hub < 0 nur die Ferse, der Ballen bleibt stehen. kn = Beugung des gestreckteren Knies in Grad, daraus folgt die Beckenhoehe.
L0=(-.19,.25,-14,0);R0=(.20,-.23,42,0);RF=(.20,-.23,34,-.035)
BEREIT=[-.01,-.045,-.01, 16,2, 8,3,0, *L0, *R0, .13,1.13,.28, .42,.86,-.28, .1,.2,1]
KNIE={};ZWEIT={};DUENN=0
def k(u,kn=17,**w):
    v=list(BEREIT);n=dict(b=(0,3),bd=(3,5),r=(5,8),fl=(8,12),fr=(12,16),h=(16,19),a=(19,22),s=(22,25))
    if 'b' in w:w['b']=(w['b'][0],0,w['b'][-1])
    for q,x in w.items():v[n[q][0]:n[q][1]]=x
    z=[u]+v;KNIE[id(z)]=(kn,z);return z
FL3=(-.19,.40,-10,0)
SCHLAG={
 # 1: Gewicht nach hinten rechts, Schulter dreht auf; Huefte loest aus, Hammer faellt schraeg nach links unten
 'schlag1':(.218,.590,[k(0),
  k(.46,16,b=(.075,-.115),bd=(40,-2),r=(26,-4,-5),fl=(-.19,.25,-14,-.02),h=(.29,1.42,.0),a=(.30,.50,-.81),s=(-.25,.75,.60)),
  k(1,20,b=(-.055,.125),bd=(-24,8),r=(-14,14,4),fr=RF,h=(-.09,1.05,.60),a=(-.10,.02,1),s=(-.55,-.83,0)),
  k(1.18,20,b=(-.065,.135),bd=(-32,9),r=(-20,16,5),fr=RF,h=(-.18,.94,.54),a=(-.60,-.38,.70),s=(-.70,-.35,-.6)),
  k(1.55,18,b=(-.055,.08),bd=(-24,5),r=(-16,8,3),fr=(.20,-.23,38,-.018),h=(-.18,1.02,.34),a=(-.80,.25,.52),s=(-.3,.2,-.9)),
  k(2,17,b=(-.035,.02),bd=(-10,3),r=(-10,4,1),h=(-.14,1.17,.28),a=(-.45,.84,-.15),s=(.2,.2,1))]),
 # 2: Rueckschlag von links, waagerecht durch
 'schlag2':(.218,.590,[k(0,17,b=(-.035,.02),bd=(-10,3),r=(-10,4,1),h=(-.14,1.17,.28),a=(-.45,.84,-.15),s=(.2,.2,1)),
  k(.46,16,b=(-.075,.015),bd=(-36,1),r=(-28,0,5),fr=(.20,-.23,38,-.018),h=(-.24,1.27,.17),a=(-.62,.30,-.72),s=(-.7,.1,.7)),
  k(1,20,b=(.045,.10),bd=(2,6),r=(0,11,-3),fr=(.20,-.23,34,-.03),h=(-.08,1.05,.475),a=(.08,.0,1),s=(.98,-.1,-.1)),
  k(1.18,19,b=(.06,.10),bd=(34,5),r=(22,10,-4),fr=(.20,-.23,36,-.022),h=(.18,1.05,.46),a=(.72,.04,.69),s=(.7,0,-.7)),
  k(1.55,17,b=(.055,.03),bd=(34,3),r=(20,6,-2),h=(.25,1.09,.29),a=(.85,.45,.20),s=(.2,.2,-.95)),
  k(2)]),
 # 3: schwerer Schlag, ueber den Kopf, vorderer Fuss tritt vor und stampft auf
 'schlag3':(.282,.590,[k(0),
  k(.50,10,b=(.055,-.12),bd=(22,-6),r=(8,-13,-2),fl=(-.19,.28,-12,.10),h=(.14,1.68,.09),a=(.10,.28,-.95),s=(0,.95,.28)),
  k(.77,20,b=(.01,.05),bd=(4,3),r=(1,4,0),fl=(-.19,.38,-10,.05),fr=(.20,-.23,38,-.018),h=(.08,1.46,.44),a=(.06,.98,-.12),s=(0,.12,.98)),
  k(1,24,b=(-.04,.20),bd=(-8,14),r=(-6,26,0),fl=FL3,fr=(.20,-.23,30,-.046),h=(.0,.84,.76),a=(0,-.16,.98),s=(0,-1,-.16)),
  k(1.14,27,b=(-.04,.21),bd=(-10,16),r=(-7,29,0),fl=FL3,fr=(.20,-.23,30,-.048),h=(.0,.80,.71),a=(0,-.25,.97),s=(0,-1,-.25)),
  k(1.5,20,b=(-.02,.13),bd=(2,8),r=(2,14,0),fl=FL3,fr=(.20,-.23,34,-.03),h=(.05,.95,.49),a=(.14,.45,.88),s=(0,-.8,.5)),
  k(1.75,17,b=(.01,.03),bd=(10,4),r=(6,6,0),fl=(-.19,.32,-12,.035),h=(.10,1.06,.36),a=(.32,.75,.2),s=(0,-.2,.9)),
  k(2)]),
 # Hammerfall (Bodenschlag)
 'hammerfall':(.352,.892,[k(0),
  k(.30,22,b=(.07,-.09),bd=(28,3),r=(14,5,-3),fl=(-.19,.25,-14,-.02),h=(.21,1.05,.17),a=(.5,.55,-.67),s=(.1,.5,.8)),
  k(.62,6,b=(.045,-.07),bd=(10,-7),r=(4,-17,0),fl=(-.19,.31,-10,.15),fr=(.20,-.23,40,-.018),h=(.14,1.74,.10),a=(.08,.22,-.97),s=(0,.97,.22)),
  k(.82,16,b=(.01,.08),bd=(2,5),r=(0,8,0),fl=(-.20,.42,-8,.08),fr=(.20,-.24,36,-.04),h=(.06,1.38,.52),a=(.04,.98,.10),s=(0,-.10,.98)),
  k(1,74,b=(-.03,.25),bd=(-6,28),r=(-4,42,0),fl=(-.22,.48,-10,0),fr=(.20,-.24,28,-.055),h=(.04,.44,.80),a=(0,-.50,.87),s=(0,-.87,-.50)),
  k(1.12,78,b=(-.03,.255),bd=(-6,30),r=(-4,45,0),fl=(-.22,.48,-10,0),fr=(.20,-.24,28,-.055),h=(.04,.44,.78),a=(0,-.51,.86),s=(0,-.86,-.51)),
  k(1.42,58,b=(-.02,.23),bd=(-2,24),r=(-2,34,0),fl=(-.22,.48,-10,0),fr=(.20,-.24,30,-.05),h=(.03,.64,.68),a=(0,-.30,.95),s=(0,-.95,-.3)),
  k(1.72,20,b=(0,.10),bd=(8,8),r=(5,12,0),fl=(-.20,.36,-12,.05),fr=(.20,-.23,38,-.018),h=(.08,.95,.45),a=(.25,.6,.6),s=(0,-.5,.7)),
  k(2)])}
EINHAND=dict(h=(.32,1.16,.30),a=(.40,.88,.22),s=(.1,.0,1))
E0=dict(b=(.0,-.005),bd=(10,2),r=(2,2,0),**EINHAND)
SCHLAG.update({
 # linke Hand geht tief am Guertel entlang zur Glocke (Treffer = Griff), rueckwaerts abgespielt legt sie sie zurueck
 'glockeholen':(.34,.70,[k(0),k(.5,16,b=(.02,-.02),bd=(-2,2),r=(-14,4,-2),h=(.26,1.13,.29),a=(.42,.88,.02),s=(.1,.1,1)),
  k(1,16,b=(.03,-.03),bd=(-14,3),r=(-30,6,7),**EINHAND),k(1.5,16,b=(.01,-.02),bd=(0,2),r=(-8,3,-1),**EINHAND),k(2,**E0)]),
 # Laeuten: Gewicht hinten, Schritt mit dem Koerper in den Schwung, Ausklang
 'handglocke':(.183,.604,[k(0,**E0),
  k(.5,14,b=(.05,-.095),bd=(-8,-2),r=(-20,-5,-4),fl=(-.19,.25,-14,-.02),**EINHAND),
  k(1,18,b=(-.035,.115),bd=(22,5),r=(20,7,3),fr=(.20,-.23,36,-.035),**EINHAND),
  k(1.25,18,b=(-.04,.12),bd=(26,5),r=(23,8,3),fr=(.20,-.23,36,-.035),**EINHAND),
  k(1.6,17,b=(-.015,.05),bd=(16,3),r=(10,4,1),fr=(.20,-.23,40,-.02),**EINHAND),k(2,**E0)]),
 # Hammer im Bogen ueber die rechte Schulter: Kopf faellt nach vorn, das Stielende geht hinter die Schulter, Rumpf dreht auf und zurueck
 'verstauen':(.68,1.12,[k(0),
  k(.30,15,b=(.02,.0),bd=(4,1),r=(-2,2,0),h=(.18,1.10,.33),a=(.25,.93,.25),s=(.8,-.2,.3)),
  k(.41,15,b=(.035,-.01),bd=(10,0),r=(8,-1,-2),h=(.28,1.50,.17),a=(.12,.42,.9),s=(.92,-.15,.1)),
  k(.52,14,b=(.05,-.03),bd=(16,-1),r=(16,-4,-4),h=(.25,1.65,-.05),a=(.05,-.06,1),s=(.96,-.1,.0)),
  k(.72,14,b=(.06,-.05),bd=(26,-2),r=(24,-6,-6),h=(.20,1.48,-.21),a=(.22,.62,.74),s=(.93,-.3,-.05)),
  k(.88,14,b=(.05,-.035),bd=(18,-1),r=(14,-4,-5),h=(.0,1.30,-.23),a=(.48,.82,.30),s=(.86,-.5,.0)),
  k(1,14,b=(.03,-.015),bd=(8,0),r=(6,-1,-3),h=(-.06,1.25,-.20),a=(.574,.819,0),s=(.819,-.574,0)),
  k(2,8,b=(0,0),bd=(2,0),r=(2,1,0),fl=(-.14,.10,-10,0),fr=(.15,-.10,24,0),h=(-.06,1.25,-.20),a=(.574,.819,0),s=(.819,-.574,0))])})
# Nebenbahn: u | rechte Hand gleitet am Stiel | linke Hand am Hammer 1..0 | linke Hand xyz | Achse der Glocke xyz
RUHE_G=[-.27,1.16,.32,-.12,.95,.25]
NEBEN={
 'glockeholen':[[0,0,1,-.1,1.0,.27,.4,.9,-.3],[.35,0,.0,-.31,.97,.13,.35,-.1,.9],[.72,0,0,-.33,.99,-.07,.8,.0,.5],[1,0,0,-.20,1.12,-.20,1,0,0],[1.3,0,0,-.33,1.04,-.09,.9,.0,.35],[1.6,0,0,-.34,1.04,.13,.35,.35,.85],[2,0,0,*RUHE_G]],
 'handglocke':[[0,0,0,*RUHE_G],[.5,0,0,-.30,1.40,.12,-.2,.62,-.75],[1,0,0,-.19,1.33,.54,.1,.25,1],[1.22,0,0,-.19,1.24,.55,.1,-.4,.9],[1.6,0,0,-.24,1.18,.44,-.05,.7,.7],[2,0,0,*RUHE_G]],
 'verstauen':[[0,0,1,-.1,1,.27,.4,.9,-.3],[.30,.20,0,-.26,1.02,.24,.2,.6,.6],[.52,.34,0,-.32,.93,.14,0,.2,1],[1,.36,0,-.30,.88,.06,0,0,1],[2,.36,0,-.27,.85,.05,0,0,1]]}
STANGE=os.environ.get('STANGE') # stab oder speer: Bewegungen aus stangen.py statt der Hammerschlaege
if STANGE:
    import stangen;SCHLAG,NEBEN=stangen.baue(k,RUHE_G);ZWEIT=stangen.ZWEIT;sp={n for n in SCHLAG if n.startswith(('speer','tier'))};SCHLAG={n:v for n,v in SCHLAG.items() if (n in sp)==(STANGE=='speer')};DUENN=.55 if STANGE=='stab' else 1
def kurve(K,u):
    K=np.array(K,float);x,Y=K[:,0],K[:,1:];u=min(max(u,x[0]),x[-1]);h=np.diff(x);d=np.diff(Y,axis=0)/h[:,None];M=np.zeros_like(Y)
    for i in range(1,len(x)-1):
        w1,w2=2*h[i]+h[i-1],h[i]+2*h[i-1];g=d[i-1]*d[i]>0;M[i]=np.where(g,(w1+w2)/(w1/np.where(g,d[i-1],1)+w2/np.where(g,d[i],1)),0)
    i=min(np.searchsorted(x,u,'right')-1,len(h)-1);t=(u-x[i])/h[i];return (1+2*t)*(1-t)**2*Y[i]+t*(1-t)**2*h[i]*M[i]+t*t*(3-2*t)*Y[i+1]+t*t*(t-1)*h[i]*M[i+1]
# Griff um einen Stiel von 2,05 cm Halbmesser, gerechnet: jedes Glied liegt mit der Haut an (altes und neues Netz)
FING=np.array([55.4,53.1,24.7,65.3,54.1,24.4,61.3,50.6,19.2,47.8,46.2,18.2]);TIEF=[.039];LANG=[.0716];POLL=np.array([-.35,-.30,-.50]);DAUM=np.array([[.206,.669,.476],[-.229,.449,.677],[-.648,.728,0]])
def hand(F,s,griff,a,arm_pol,duenn=0):
    # duenn 1 = Glockengriff, 1,58 cm Halbmesser: Handflaeche naeher, Finger enger
    "schliesst die Hand um den Stiel, Zeigefinger Richtung Kopf"
    h,e,o='hand_'+s,'lowerarm_'+s,'upperarm_'+s;lang=nrm(griff-F.p[I[o]]);fehlt=0
    for _ in range(4):
        l=nrm(lang-a*(lang@a)+a*.22);innen=np.cross(a,l)*(1 if s=='l' else -1);innen=nrm(innen) # Handflaeche
        ziel=griff-l*LANG[0]-innen*(TIEF[0]-.0045*duenn);fehlt=F.bein(o,e,h,ziel,F.p[I[o]]+arm_pol);lang=nrm(F.p[I[h]]-F.p[I[e]])
    # vorhandene Hand ausrichten
    L=F.p[I['middle_01_'+s]]-F.p[I[h]];Q=F.p[I['index_01_'+s]]-F.p[I['pinky_01_'+s]];ist=basis(L,Q);soll=basis(l,a);D=soll@ist.T
    # Drehung um die Laengsachse nimmt vor allem der Unterarm auf, sonst schnuert das Handgelenk ein
    f=nrm(F.p[I[h]]-F.p[I[e]]);v=np.array([D[2,1]-D[1,2],D[0,2]-D[2,0],D[1,0]-D[0,1]]);w4=np.sqrt(max(0,1+np.trace(D)))/2;q=v/(4*w4) if w4>1e-3 else f;tw=2*np.degrees(np.arctan2(q@f,w4));tw=(tw+180)%360-180
    F.um(e,dreh(f,tw*.7));F.tw=max(getattr(F,'tw',0),abs(tw))
    L=F.p[I['middle_01_'+s]]-F.p[I[h]];Q=F.p[I['index_01_'+s]]-F.p[I['pinky_01_'+s]];F.um(h,soll@basis(L,Q).T)
    L=nrm(F.p[I['middle_01_'+s]]-F.p[I[h]]);ach=nrm(F.p[I['index_01_'+s]]-F.p[I['pinky_01_'+s]])*(1 if s=='l' else -1)
    probe=np.cross(ach,L);ach=ach if probe@innen>0 else -ach
    for k,f in enumerate(('index','middle','ring','pinky')):
        g=0;q=np.array([F.R[I[f'{f}_02_{s}']].T@nrm(F.p[I[f'{f}_03_{s}']]-F.p[I[f'{f}_02_{s}']])])[0] # Laengsachse des Glieds
        for j in(1,2,3):
            g+=FING[3*k+j-1]*(1+.12*duenn);n=I[f'{f}_0{j}_{s}'];ist=nrm(F.p[I[f'{f}_0{j+1}_{s}']]-F.p[n]) if j<3 else F.R[n]@q
            F.um(f'{f}_0{j}_{s}',vonzu(ist,dreh(ach,g)@L)) # Winkel absolut, gleich welche Haltung vorher war
    for x,y,d in(('01','02',innen*DAUM[0,0]+l*DAUM[0,1]+a*DAUM[0,2]),('02','03',innen*DAUM[1,0]+l*DAUM[1,1]+a*DAUM[1,2])):F.um(f'thumb_{x}_{s}',vonzu(F.p[I[f'thumb_{y}_{s}']]-F.p[I[f'thumb_{x}_{s}']],d))
    F.um(f'thumb_03_{s}',vonzu(l,l*DAUM[2,1]+innen*DAUM[2,0]))
    knick=np.degrees(np.arccos(np.clip(l@nrm(F.p[I[h]]-F.p[I[e]]),-1,1)));return fehlt,knick
def pose(K,u,name=''):
    F,A,o=grund(100);c=kurve(K,u);be=kurve(K,u+.10*np.sin(np.pi*min(u,2)/2));ru=kurve(K,u+.05*np.sin(np.pi*min(u,2)/2)) # Huefte fuehrt, Rumpf folgt, Hammer zuletzt
    ba=F.p[I['pelvis']].copy();ruhe=np.array([0,ba[1],0]);bz=be[:3]+ruhe
    v=F.p[I['head']]-ba;alt=np.degrees(np.arctan2(v[2],v[1]));F.p[list(kinder['Root'])]+=bz-ba
    q=F.p[I['thigh_r']]-F.p[I['thigh_l']];F.um('pelvis',euler(0,-np.degrees(np.arctan2(-q[2],q[0])),0));q=F.p[I['thigh_r']]-F.p[I['thigh_l']];F.um('pelvis',dreh([0,0,1],-np.degrees(np.arctan2(q[1],q[0]))))
    F.um('pelvis',euler(be[4]*.5,be[3],0))
    # Wirbelsaeule aufrichten, dann verteilen
    v=F.p[I['neck_01']]-F.p[I['pelvis']];F.um('spine_01',vonzu(v,euler(be[4]*.5,0,0)@np.array([0,1,.03])))
    S=F.p[I['upperarm_r']]-F.p[I['upperarm_l']];F.um('spine_02',dreh([0,1,0],be[3]-np.degrees(np.arctan2(-S[2],S[0]))))
    for n,t in(('spine_01',.3),('spine_02',.35),('spine_03',.35)):F.um(n,euler(ru[6]*t,ru[5]*t,ru[7]*t))
    # Kopf bleibt beim Ziel
    kf=F.R[I['head']]@np.array([0,0,1.]) if 0 else None
    fehl=[]
    for s,z in(('l',c[8:12]),('r',c[12:16])):
        f='foot_'+s;t='thigh_'+s;hub=max(z[3],0);fe=min(max(-z[3],0),.056);Y=dreh([0,1,0],z[2]);vor=.115-np.sqrt(.115**2-fe*fe-2*.068*fe)
        ziel=np.array([z[0],.095+hub+fe,z[1]])+Y@np.array([0,0,vor]) # Ferse hoch: der Ballen bleibt am Boden stehen
        fehl.append(F.bein(t,'calf_'+s,f,ziel,F.p[I[t]]+dreh([0,1,0],z[2]*.9)@np.array([0,-.25,1])))
        zeh=F.p[I['ball_'+s]]-F.p[I[f]];F.um(f,vonzu(zeh,Y@np.array([0,-.068-.25*hub-fe,.115-vor])))
        if fe>0:F.um('ball_'+s,vonzu(Y@np.array([0,-.068-fe,.115-vor]),Y@np.array([0,-.068,.115])))
    nb=kurve(NEBEN[name],u) if name in NEBEN else np.array([0,1,0,0,0,0,1.,0]);
    H,a,sl=c[16:19],nrm(c[19:22]),c[22:25];sl=nrm(sl-a*(sl@a))
    LO=(H-a*ZWEIT.get(name,.098))*nb[1]+nb[2:5]*(1-nb[1]);la=nrm(a*nb[1]+nrm(nb[5:8])*(1-nb[1]))
    D=euler(ru[6]*.6,be[3]+ru[5],0);kn=[]
    for i in range(2):
        for n,x in(('r',H+a*nb[0]),('l',LO)):
            z=1 if n=='r' else -1;r=x-F.p[I['clavicle_'+n]];S=F.p[I['upperarm_'+n]]-F.p[I['clavicle_'+n]]
            if i==0:F.um('clavicle_'+n,dreh(np.cross(S,r),min(16,.28*np.degrees(np.arccos(np.clip(nrm(S)@nrm(r),-1,1)))))) # Schulter geht mit
    fa=[];ub=np.clip((u-.32)/.25,0,1) if name=='verstauen' else 0
    for n,x,ax in(('r',H+a*nb[0],a),('l',LO,la)):z=1 if n=='r' else -1;hi=np.clip((.12-x[2])/.2,0,1) if n=='l' else 0;fa.append(hand(F,n,x,ax,D@((np.array([z*.30,-.32,-.12])*(1-ub)+np.array([.34,.16,.30])*ub if n=='r' else np.array([z*.30,-.32,-.12]))*(1-hi)+POLL*hi),max(1-nb[1],DUENN) if n=='l' else DUENN))
    # Blick zum Ziel
    ku=basis(F.p[I['head']]-F.p[I['neck_01']],[0,0,1.]);
    F.glocke=(LO,basis(np.cross(nrm(np.cross(la,[0,0,1.])+1e-4),la),la)) if nb[1]<.5 else None
    return F,H,np.stack([sl,a,np.cross(sl,a)],1),fehl,fa,A,o
def knie(F):return [180-float(np.degrees(np.arccos(np.clip(nrm(F.p[I['thigh_'+s]]-F.p[I['calf_'+s]])@nrm(F.p[I['foot_'+s]]-F.p[I['calf_'+s]]),-1,1)))) for s in'lr']
def hoehen():
    "setzt die Beckenhoehe je Schluesselbild so, dass das gestrecktere Knie kn Grad beugt"
    for n,(f,e,K) in SCHLAG.items():
        for z in K:
            kn=KNIE[id(z)][0];lo,hi=-.45,.03
            for _ in range(13):
                y=(lo+hi)/2;z[2]=y;
                if min(knie(pose([[z[0]]+z[1:],[z[0]+9]+z[1:]],z[0],n)[0]))<kn:hi=y
                else:lo=y
hoehen()
from scipy.spatial import cKDTree
ARM=[I[n] for n in N if n in eltern and ('upperarm_r' in kette(n) or 'upperarm_l' in kette(n))]
def teile_koerper():
    r=[]
    for t in m.teile:
        if t['name'] not in('Wams_Hose_Stiefel','Gesicht_und_Haende','Wickelkragen'):continue
        n=t['netz'];b,w=n['haut'];kn=np.array(t['knochen']);a=(np.isin(kn[b],ARM)*w).sum(1)<.35;a&=np.arange(n['n'])%(6 if n['n']>30000 else 2)==0
        r.append((t,np.where(a)[0]))
    return r
KT=teile_koerper()
_b=open(sys.argv[3],'rb').read();_n=struct.unpack_from('<i',_b)[0];_t=json.loads(_b[4:4+_n])['stufen'][2]['teile'][0];_h=np.frombuffer(_b,'<f4',15*_t['ecken'],4+_n+_t['versatz']).reshape(-1,15)[:,:3].astype(float)
STAB=np.stack([[0,y,0] for y in (np.arange(-.2,.46,.03) if not STANGE else np.arange(-.88,.8,.05) if STANGE=='stab' else np.arange(-.52,1.05,.05))]);PR=np.r_[STAB,_h[_h[:,1]>(.45 if not STANGE else .7 if STANGE=='stab' else 1.05)][::4]];RAD=np.r_[np.full(len(STAB),.02),np.zeros(len(PR)-len(STAB))]
def eindringen(F,H,B):
    "groesste Eindringtiefe in m (positiv = im Koerper) und Weg hinaus"
    G=np.tile(np.eye(4),(len(N),1,1));G[:,:3,:3]=F.R;G[:,:3,3]=F.p;P=[];Q=[]
    for t,a in KT:
        M=m.matrizen(t,G)[a];n=t['netz'];P.append(np.einsum('nij,nj->ni',M[:,:3,:3],n['p'][a])+M[:,:3,3]);Q.append(np.einsum('nij,nj->ni',M[:,:3,:3],n['nor'][a]))
    P=np.concatenate(P);Q=np.concatenate(Q);w=PR@B.T+H;d,k=cKDTree(P).query(w,4);v=w[:,None]-P[k];q=Q[k];q/=np.linalg.norm(q,axis=2,keepdims=True)+1e-9;s_=np.einsum('nkj,nkj->nk',v,q).mean(1);nah=d[:,0]
    tief=np.where((s_<0)&(nah<.09),nah+RAD,RAD+.008-nah);j=int(np.argmax(tief));r=q[j].mean(0);return tief[j],nrm(r),PR[j]
SCHRITT=int(os.environ.get("SCHRITT","121"))
def bessern(K,name,fest=()):
    K=[list(z) for z in K];x=np.array([z[0] for z in K])
    for lauf in range(40):
        sch=0;V=np.zeros((len(K),3))
        for u in np.linspace(0,2,SCHRITT):
            F,H,B,*_=pose(K,u,name);t,r,o=eindringen(F,H,B)
            if t<=0:continue
            sch=max(sch,t);r=r*[.4,.35,1];i=min(max(np.searchsorted(x,u)-1,0),len(K)-2);f=(u-x[i])/(x[i+1]-x[i]);f=np.clip(f,0,1)
            for z,g in((i,1-f),(i+1,f)):
                n=r*t*g*.7
                if np.linalg.norm(n)>np.linalg.norm(V[z]):V[z]=n
        if sch<.003:break
        for z in range(len(K)):
            if K[z][0] in fest:continue
            for q in range(3):K[z][17+q]+=V[z][q]
    print(name,'Laeufe',lauf+1,'groesste Eindringtiefe cm',round(sch*100,2));return K
if __name__=='__main__':
    if len(sys.argv)>4 and sys.argv[4].endswith('.json'):SCHLAG.update({k:tuple(v) for k,v in json.load(open(sys.argv[4])).items()})
    elif len(sys.argv)>4:
        for n in [x for x in SCHLAG if x not in NEBEN]:
            f,e,K=SCHLAG[n];K2=bessern(K,n);SCHLAG[n]=(f,e,K2)
            json.dump({k:[f,e,[[float(x) for x in z] for z in K]] for k,(f,e,K) in SCHLAG.items()},open(sys.argv[2][:-4]+'.json','w'))
            for a,b in zip(K,K2):print('   u',a[0],'Hand vorher',np.round(a[17:20],3),'nachher',np.round(b[17:20],3))
    namen=[];lage=[];ham=[];glo=[]
    nur=os.environ.get('NUR','').split(',')
    for n,(frei,ende,K) in SCHLAG.items():
        if nur!=[''] and n not in nur:continue
        for u in(0,.25,.5,.75,.9,1,1.15,1.5,2):
            F,H,B,fe,fa,A,o=pose(K,u,n);namen.append(f'{n} {u:.2f}');G=np.tile(np.eye(4),(len(N),1,1));G[:,:3,:3]=F.R;G[:,:3,3]=F.p;lage.append(G);ham.append(np.c_[B,H]);g=F.glocke;glo.append(np.c_[g[1],g[0]] if g and 'glocke' in n and (n=='handglocke' or u>=1) else np.zeros((3,4)));print(namen[-1],'Bein fehlt cm',np.round(np.array(fe)*100,1),'Arm fehlt cm',[round(x[0]*100,1) for x in fa],'Handknick',[round(x[1]) for x in fa])
    P={}
    for t in m.teile:
        i=t['name'];n=t['netz']
        if i not in('Wams_Hose_Stiefel','Gesicht_und_Haende','Wickelkragen','Fahrtarm_Wicklung','Stiefel_Laufsohle','Fahrtbein_Wanderstiefel'):continue
        P[f't{i}']=np.concatenate(n['tri']);P[f'p{i}']=np.stack([(lambda M:np.einsum('nij,nj->ni',M[:,:3,:3],n['p'])+M[:,:3,3])(m.matrizen(t,G)) for G in lage]).astype('f4')
    np.savez(sys.argv[2],namen=np.array(namen),hammer=np.array(ham),glocke=np.array(glo),**P)
