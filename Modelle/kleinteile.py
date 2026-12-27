"""Musterstücke: Schwert, Armschiene, Ring in zwei Seltenheiten, Kornsack, Rubintrank."""
from ding import *
rng=np.random.default_rng
def gitter(w,h,x0,y0,x1,y1):return np.meshgrid(np.linspace(x0,x1,w),np.linspace(y0,y1,h))
def strich(X,Y,p,b):
    """Weicher Linienzug (0..1) um die Punkte p mit Breite b."""
    d=np.full(X.shape,1e9)
    for (ax,ay),(bx,by) in zip(p,p[1:]):
        dx,dy=bx-ax,by-ay;t=np.clip(((X-ax)*dx+(Y-ay)*dy)/(dx*dx+dy*dy+1e-12),0,1);d=np.minimum(d,np.hypot(X-ax-t*dx,Y-ay-t*dy))
    return 1-weich(b*.55,b,d)
def ranke(X,Y,x0,x1,y,hub,wellen,b,saat=0):
    """Wellenranke mit eingerollten Trieben und Blättern."""
    n=wellen*24;xs=np.linspace(x0,x1,n);z=strich(X,Y,[(x,y+hub*.42*math.sin((x-x0)/(x1-x0)*wellen*2*PI)) for x in xs],b)
    schritt=(x1-x0)/wellen/2
    for i in range(wellen*2):
        s=1 if i%2 else -1;cx=x0+(i+.5)*schritt;cy=y+s*hub*.13;r=hub*.36
        p=[(cx+r*(1-t*.78)*math.cos(s*(1.2+t*7.2)),cy+r*(1-t*.78)*math.sin(s*(1.2+t*7.2))) for t in np.linspace(0,1,26)]
        z=np.maximum(z,strich(X,Y,p,b*.85));z=np.maximum(z,1-weich(b*.9,b*1.5,np.hypot(X-p[-1][0],Y-p[-1][1])))
        bx,by=cx+schritt*.42,y+s*hub*.40;z=np.maximum(z,1-weich(.75,1.05,np.hypot((X-bx)/(b*3.1),(Y-by)/(b*1.5))))
    return z

# ------------------------------------------------------------ Schwert
def schwert():
    w,h=256,2048;X,Y=gitter(w,h,-.045,.10,.045,.92)
    runen=np.zeros_like(X);r=random.Random(7);y=.225
    zeichen=[[(0,-1),(0,1),(.7,.4)],[(-.6,-1),(0,1),(.6,-1)],[(0,-1),(0,1)],[(-.6,1),(.6,-1),(0,0),(.6,1)],[(-.5,-1),(-.5,1),(.5,.2),(-.5,-.2)],[(-.5,1),(.5,.3),(-.5,-.3),(.5,-1)],[(-.6,0),(0,1),(.6,0),(0,-1),(-.6,0)]]
    while y<.60:
        z=zeichen[r.randrange(7)];runen=np.maximum(runen,strich(X,Y,[(a*.0062,y+b*.0100) for a,b in z],.0017));y+=.0300
    # Leuchtadern: zwei Linien neben den Runen, die zur Spitze zusammenlaufen
    for s_ in(-1,1):runen=np.maximum(runen,.9*strich(X,Y,[(s_*.0118*(1 if t<.8 else max(0,1-(t-.8)/.2)),.175+.56*t) for t in np.linspace(0,1,40)],.0010))
    stoff('Stahl',lin(0xc3cad0),lin(0xa3adb6),'metall',.20,.97,kante=lin(0xf2f5f7),kante_k=.8,schmutz=lin(0x4a4a50),schmutz_k=.25,relief=.00005,rund=.0006,ton=.03,weite=.006,muster=(runen,(-.045,.10,.045,.92),-.0006,lin(0x55c4f5),.1),glut=1)
    stoff('Schwertgold',lin(0xe0a040),lin(0xc98a34),'metall',.22,.98,kante=lin(0xffe3a0),kante_k=.8,schmutz=lin(0x2a1608),schmutz_k=.85,relief=.00010,mass=2,rund=.0010,ton=.06,weite=.007)
    stoff('Nachtemail',lin(0x16264a),lin(0x0a1430),'glatt',.12,0,kante=lin(0x5c86c8),kante_k=.5,schmutz_k=.2,relief=0,rund=.0006,ton=.05,weite=.006)
    stoff('Griffleder',lin(0x3a2030),lin(0x1c0f18),'leder',.55,0,kante=lin(0x7d5264),kante_k=.5,relief=.0006,rund=.0012,ton=.3,weite=.010)
    stoff('Glutstern',lin(0x7fdcff),lin(0x3aa4e8),'glatt',.08,0,relief=0,rund=.0004,schmutz_k=.1,muster=(np.full((8,8),.75),(-9,-9,9,9),0,None,None),glut=1)
    b=Bau(3);L=[(.120,.0335),(.150,.0400),(.185,.0425),(.23,.0395),(.32,.0350),(.50,.0318),(.68,.0285),(.79,.0250),(.855,.0180),(.893,.0095),(.915,.0006)]
    def quer(br,z):
        k=1 if z<.60 else max(0,1-(z-.60)/.12);d=.0050*min(1,br/.03);t=[]
        for s in(1,-1):t+=[(s*br*x,s*d*y) for x,y in((-1,0),(-.70,.66),(-.46,1),(-.36,1-.50*k),(0,1-.56*k),(.36,1-.50*k),(.46,1),(.70,.66))]
        return t
    zs=[]
    for (a,p),(c,q) in zip(L,L[1:]):
        for i in range(4):zs.append((a+(c-a)*i/4,p+(q-p)*i/4))
    zs.append(L[-1]);v=[];lg=[]
    for z,br in zs:
        u=quer(br,z)
        for x,y in u+[u[0]]:v.append((x,y,z));lg.append((x,z,0))
    n=17;m=len(zs)-1
    for j0,j1 in((0,20),(20,m)):b.netz(v[j0*n:(j1+1)*n],[[j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i] for j in range(j1-j0) for i in range(16)],'Stahl',lg[j0*n:(j1+1)*n],.5)
    # Parierstange aus zwei Schwingen: je drei gestaffelte Federn, die sich zur Klinge biegen
    for s in(-1,1):
        for f,(l,z0,z1,br) in enumerate(((.150,.094,.166,.0135),(.112,.102,.152,.0105),(.076,.110,.150,.0085))):
            def feder(u,v):
                x=.008+l*v;zm=z0-.020*math.sin(v*PI*.9)*(1-.5*v)+(z1-z0)*v**2.4;t=max(0,(1-v))**.42*(1+.35*math.sin(v*PI));t=min(1,t)
                a=u*2*PI;qx,qy=math.cos(a),math.sin(a);dick=(.0078-.0014*f)*t*(1-.35*v)+.00015
                return(s*x-s*br*t*qx*.25*v,dick*math.copysign(abs(qy)**.8,qy),zm+br*t*qx)
            b.flaeche(feder,14,20,'Schwertgold',lage=lambda u,v:(v*.15,u*.05,0))
            # Emailstreifen auf beiden Seiten der Feder
            for y in(-1,1):
                p=[]
                for v in np.linspace(.16,.80,12):
                    o=Vector(feder(.25,v));p.append((o.x,y*(abs(o.y)+.0002),o.z))
                b.rohr(p,lambda t:.0022*math.sin(PI*min(1,max(0,t*.94+.03)))**.6*(1-.4*t),'Nachtemail',6)
    # Mittelstück: Kelch um die Klinge, Stern beidseits
    b.flaeche(lambda u,v:((.0135+.0125*math.sin(v*PI)**.8+.012*v)*math.copysign(abs(math.cos(u*2*PI))**.85,math.cos(u*2*PI)),(.0125+.0050*math.sin(v*PI))*(1-.35*v)*math.sin(u*2*PI),.080+.058*v-.012*v*abs(math.cos(u*2*PI))**3),32,14,'Schwertgold',lage=lambda u,v:(u*.12,v*.06,0))
    for s in(-1,1):
        n=8;c=[(0,s*.0205,.106)]+[((.0125 if i%2==0 else .0058)*math.sin(i*PI/n),s*.0170,.106+(.0165 if i%2==0 else .0066)*math.cos(i*PI/n)) for i in range(2*n)]
        for i in range(2*n):
            t=[c[0],c[1+i],c[1+(i+1)%(2*n)]];b.netz(t if s<0 else t[::-1],[[0,1,2]],'Glutstern')
        b.rohr([(.0142*math.sin(a),s*.0166,.106+.0180*math.cos(a)) for a in np.linspace(0,2*PI,33)],.0013,'Schwertgold',7,rund=True)
    # Griff: gewickeltes Leder mit Golddraht
    ri=lambda v:.0122+.0024*math.sin(v*PI)
    b.flaeche(lambda u,v:((ri(v)+.0010*abs(math.sin((v*13+u)*PI)))*math.cos(u*2*PI),(ri(v)*.80+.0010*abs(math.sin((v*13+u)*PI)))*math.sin(u*2*PI),-.104+.188*v),20,78,'Griffleder',lage=lambda u,v:(u*.08+v*.4,v*.186,0))
    b.rohr([(ri(t)*1.02*math.cos(-t*13*2*PI/2),ri(t)*.82*math.sin(-t*13*2*PI/2),-.098+.176*t) for t in np.linspace(0,1,120)],.0008,'Schwertgold',5)
    for z in(-.104,.080):b.dreh([(.0118,z-.006),(.0150,z-.0045),(.0160,z),(.0150,z+.0045),(.0118,z+.006)],'Schwertgold',24)
    # Knauf: sechs Krallen um einen leuchtenden Stein
    b.dreh([(.0110,-.108),(.0150,-.113),(.0165,-.119),(.0120,-.124),(.0001,-.125)],'Schwertgold',24);b.kugel((0,0,-.139),.0125,'Glutstern',14,(1,1,1.25))
    for i in range(6):
        a=i*PI/3;b.rohr([((.0145+.0030*math.sin(t*PI)-.0120*t**2.5)*math.cos(a),(.0145+.0030*math.sin(t*PI)-.0120*t**2.5)*math.sin(a),-.118-.040*t) for t in np.linspace(0,1,10)],lambda t:.0026*(1-.55*t),'Schwertgold',7)
    b.dreh([(.0001,-.1655),(.0040,-.1630),(.0050,-.1590),(.0030,-.1555)],'Schwertgold',12)
    return b.objekt('schwert'),1024,(9500,2400,560,110),(.30,-1,.12),-.72

# ------------------------------------------------------------ Armschiene "Schmiedegold"
def ort(a,v,ab):
    """Unterarm der Spielfigur (Maße aus Jagdschienen.cs), a Winkel, v von der Hand (0) zum Ellbogen (1), ab Abstand zur Haut in mm."""
    seite,z=math.cos(a),math.sin(a);d=208+(59-13*max(seite,0)-208)*v
    k=max(0,min(1,(209-d)/(209-57)));k=k*k*(3-2*k)
    r=30+15*k;vor=27+13*k;hi=31+13*k
    return((2+seite*(r+ab))/1000,((vor-hi)*.5+z*((vor+hi)*.5+ab))/1000,-d/1000)
def armschiene():
    w,h=1024,512;X,Y=gitter(w,h,0,0,1,1)
    x=(X-.5)*.17;y=(Y-.5)*.052;m=ranke(x,y,-.074,.074,0,.030,3,.0016)
    rand=np.maximum(1-weich(.0010,.0018,np.abs(np.abs(y)-.0205)),((np.abs(y)-.0232)**2+((x*1000)%4.4/1000-.0022)**2<.0011**2)*1.)
    m=np.maximum(m,rand)
    stoff('Goldplatte',lin(0xdc963c),lin(0xb87a30),'metall',.30,.97,kante=lin(0xffd98a),kante_k=.8,schmutz=lin(0x1a0f08),schmutz_k=.95,relief=.0007,rund=.0014,ton=.12,weite=.012,muster=(m,(0,0,1,1),.0011,lin(0xf0b552),.98))
    stoff('Goldrand',lin(0xe2a044),lin(0xc48636),'metall',.26,.97,kante=lin(0xffe09a),kante_k=.8,schmutz=lin(0x1a0f08),schmutz_k=.9,relief=.0003,rund=.001,ton=.1,weite=.01)
    stoff('Schwarzleder',lin(0x3a2019),lin(0x190d0b),'leder',.55,0,kante=lin(0x7c4a32),kante_k=.65,schmutz=(.006,.004,.003),relief=.0009,rund=.002,ton=.12,weite=.02)
    stoff('Riemen',lin(0x5d3420),lin(0x331a10),'leder',.60,0,kante=lin(0xa06a42),kante_k=.7,schmutz=(.006,.004,.003),relief=.0007,rund=.0012,ton=.25,weite=.012)
    stoff('Glutstein',lin(0xd2331a),lin(0x5e0a08),'glatt',.09,0,kante=lin(0xff8a4a),kante_k=.8,schmutz_k=.15,relief=0,rund=.0008,ton=.05)
    stoff('Eisen',lin(0x6b6664),lin(0x3b3634),'metall',.45,.92,kante=lin(0xb9b2aa),kante_k=.6,relief=.0003,rund=.0008,weite=.008)
    b=Bau(11);W=2*PI
    b.flaeche(lambda u,v:ort(u*W,.02+.96*v,2.6+.5*math.sin(u*W*3+v*9)*v),64,26,'Schwarzleder',lage=lambda u,v:(u*.26,v*.15,0))
    b.flaeche(lambda u,v:ort(-u*W,.02+.96*v,.9),48,6,'Schwarzleder',lage=lambda u,v:(u*.26,v*.15,.3))
    for v0 in(.02,.98):b.rohr([ort(a,v0,2.4) for a in np.linspace(0,W,49)],.0019,'Schwarzleder',8,rund=True)
    # Drei übereinandergreifende Platten auf der Außenseite
    hoehen=[(.045,.40),(.325,.69),(.60,.965)]
    for i,(v0,v1) in enumerate(hoehen):
        br=1.18+.10*i;ab=5.4+1.5*i
        def platte(u,v,innen=0):
            a=(u-.5)*2*br;bogen=.055*math.cos((u-.5)*PI*2)*(1 if i<2 else .6)
            q=v0+(v1-v0)*v+(bogen*(v-.0) if v>.5 else -bogen*.5*(1-v));w=ab+3.0*math.cos((u-.5)*PI)**2+1.6*math.exp(-((v-.5)*3.2)**2)-innen
            return ort(a,min(1.02,q),w)
        b.flaeche(platte,40,14,'Goldplatte',lage=lambda u,v:(u,v,0),ton=.3+.2*i)
        b.flaeche(lambda u,v:platte(1-u,v,2.2),20,5,'Eisen',lage=lambda u,v:(u*.1,v*.05,0))
        umriss=[platte(u,0,.6) for u in np.linspace(0,1,25)]+[platte(1,v,.6) for v in np.linspace(.12,1,8)]+[platte(u,1,.6) for u in np.linspace(.96,0,24)]+[platte(0,v,.6) for v in np.linspace(.88,0,8)]
        b.rohr(umriss+[umriss[0]],.00175,'Goldrand',7,rund=True)
        for u in(.07,.93):
            p=Vector(platte(u,.5));b.kugel(p,.0031,'Goldrand',10)
    # Glutstein in Krallenfassung auf der oberen Platte
    p=Vector(ort(0,.80,11.6));q=(Vector(ort(0,.80,20))-p).normalized().to_track_quat('Z','Y').to_matrix().to_4x4();alt=b.M;b.M=Matrix.Translation(p)@q
    b.dreh([(.0128,-.004),(.0142,-.001),(.0136,.0018),(.0108,.0022)],'Goldrand',28)
    def stein(u,v):
        r=.0112*math.cos(v*PI/2);return(r*math.cos(u*W)*1.0,r*math.sin(u*W)*1.12,.0012+.0062*math.sin(v*PI/2))
    b.flaeche(stein,24,8,'Glutstein')
    for i in range(6):
        a=i*PI/3+.3;b.rohr([(.0134*math.cos(a),.0142*math.sin(a),.000),(.0122*math.cos(a),.0130*math.sin(a),.0038),(.0092*math.cos(a),.0100*math.sin(a),.0060)],lambda t:.0014*(1-.35*t),'Goldrand',7)
    b.M=alt
    # Riemen mit Schnallen auf der Innenseite
    for v0 in(.23,.52,.82):
        def band(u,v):
            a=1.1+u*(W-2.2);d=[(-1,2.6),(-.9,4.6),(.9,4.6),(1,2.6)][round(v*3)];return ort(a,v0+d[0]*.040,d[1]+.4*math.sin(u*9))
        b.flaeche(band,40,3,'Riemen',lage=lambda u,v:(u*.18,v*.013,0))
        a=PI+.25;p=Vector(ort(a,v0,6.2));aus=(Vector(ort(a,v0,16))-p).normalized();auf=Vector((0,0,1));quer=aus.cross(auf).normalized();auf=quer.cross(aus)
        eck=[p+quer*x*.0075+auf*y*.0088 for x,y in((-1,-.8),(-.8,-1),(.8,-1),(1,-.8),(1,.8),(.8,1),(-.8,1),(-1,.8),(-1,-.8))]
        b.rohr(eck,.0014,'Goldrand',7,rund=True);b.rohr([p-quer*.0075,p+aus*.0016,p+quer*.0088],.0010,'Goldrand',6)
    return b.objekt('armschiene'),1024,(9000,2400,600,130),(1,-.42,.30),-.42

# ------------------------------------------------------------ Ringe
R0=.0088
def ringstoffe(gold):
    if gold:
        stoff('Ringgold',lin(0xe29c3c),lin(0xc58431),'metall',.24,.98,kante=lin(0xffe2a0),kante_k=.85,schmutz=lin(0x160b05),schmutz_k=1,relief=.00018,mass=5,rund=.0003,ton=.08,weite=.0022)
        stoff('Rubin',lin(0xc4122a),lin(0x52030f),'glatt',.05,0,kante=lin(0xff7a6a),kante_k=.9,schmutz_k=.1,relief=0,rund=.00012,ton=.5)
        stoff('Glutkern',lin(0xff7a22),lin(0xd23a0c),'glatt',.2,0,relief=0,rund=.0002,schmutz_k=0,muster=(np.ones((8,8)),(-9,-9,9,9),0,None,None),glut=1)
    else:
        w=512;X,Y=gitter(w,w,-1,1,1,-1);Y=-Y
        # Siegel: Flamme über Amboss, vertieft geschnitten, Rand mit Perlkranz
        fl=[(0,.62),(.10,.40),(.30,.20),(.30,-.02),(.14,-.18),(-.14,-.18),(-.30,-.02),(-.26,.16),(-.14,.10),(-.12,.34),(0,.62)]
        m=np.maximum(strich(X,Y,fl,.07),strich(X,Y,[(0,.22),(.09,.04),(0,-.08),(-.09,.04),(0,.22)],.06))
        m=np.maximum(m,strich(X,Y,[(-.42,-.30),(.42,-.30),(.20,-.44),(.15,-.58),(.32,-.66),(-.32,-.66),(-.15,-.58),(-.20,-.44),(-.42,-.30)],.07))
        rd=np.hypot(X,Y);a=np.arctan2(Y,X);m=np.maximum(m,np.where(np.abs(rd-.86)<.055,(np.cos(a*30)>-.1)*1.,0))
        stoff('Siegelfläche',lin(0xa9a39a),lin(0x77716b),'metall',.34,.95,kante=lin(0xe8e4da),kante_k=.7,schmutz=lin(0x14100e),schmutz_k=.7,relief=.00008,mass=5,rund=.0003,ton=.05,weite=.002,muster=(m,(-1,-1,1,1),-.0006,lin(0x2a1a16),.6))
        stoff('Ringsilber',lin(0xb4afa8),lin(0x918c86),'metall',.38,.96,kante=lin(0xe6e1d6),kante_k=.75,schmutz=lin(0x14100e),schmutz_k=1,relief=.00014,mass=5,rund=.0003,ton=.08,weite=.0022)
        stoff('Kupferlage',lin(0xb0602f),lin(0x6e3416),'metall',.35,.95,kante=lin(0xe9a070),kante_k=.7,schmutz=lin(0x14100e),schmutz_k=.9,relief=.0001,mass=5,rund=.0002,ton=.08,weite=.0022)
def reif(b,stoffname,breite,dicke,oben=1.,n=64,rippen=0):
    """Reif um die Hochachse, Schauseite bei -y. breite/dicke wachsen zur Schauseite um oben."""
    P=[(-1,0),(-.93,.55),(-.6,.92),(0,1),(.6,.92),(.93,.55),(1,0),(.7,-.12),(0,-.16),(-.7,-.12),(-1,0)]
    def fn(u,v):
        a=u*2*PI-PI/2;s=(.5+.5*math.cos(u*2*PI))**2.2;p=P[round(v*10)];br=breite*(1+(oben-1)*s)/2;d=dicke*(1+(oben-1)*.55*s)
        r=R0+max(0,p[1])*d*(1+rippen*.12*math.cos(u*2*PI*28)*(1-s))+min(0,p[1])*0;return(r*math.cos(a),r*math.sin(a),p[0]*br)
    b.flaeche(fn,n,10,stoffname,lage=lambda u,v:(u*.06,v*.012,0),ton=.5)
def ring_magisch():
    ringstoffe(False);b=Bau(5);reif(b,'Ringsilber',.0046,.0017,1.75)
    for s in(-1,1):b.rohr([((R0+.0012)*math.cos(a),(R0+.0012)*math.sin(a),s*.0017) for a in np.linspace(-PI/2+.85,1.5*PI-.85,40)],.00042,'Kupferlage',6)
    b.M=Matrix.Translation((0,-R0-.0012,0))@Matrix.Rotation(PI/2,4,'X')
    b.dreh([(.0040,-.0022),(.0062,.0001),(.0068,.0010),(.0067,.0019),(.0061,.0022)],'Ringsilber',40)
    b.flaeche(lambda u,v:(.0061*v*math.cos(u*2*PI),.0061*v*math.sin(u*2*PI),.0022+.0001*(1-v)),40,3,'Siegelfläche',lage=lambda u,v:(v*math.cos(u*2*PI),v*math.sin(u*2*PI),0))
    b.rohr([(.0064*math.cos(a),.0064*math.sin(a),.0021) for a in np.linspace(0,2*PI,41)],.00045,'Kupferlage',6,rund=True)
    return b.objekt('ring'),512,(4200,1100,260,70),(.42,-1,.55),-.12
def ring_legendaer():
    ringstoffe(True);b=Bau(8);reif(b,'Ringgold',.0056,.0021,1.9,96,1)
    for s in(-1,1):   # Flammenranken als Schultern
        for q in range(4):
            a0=.62+q*.24;pts=[]
            for t in np.linspace(0,1,14):
                a=-PI/2+s*(a0-.62*t);z=(q%2*2-1)*.0021*(1-.5*t)+.0009*math.sin(t*6+q);r=R0+.0017+.0034*t**1.4+.0007*math.sin(t*5);pts.append((r*math.cos(a),r*math.sin(a),z))
            b.rohr(pts,lambda t:.00105*(1-.82*t)+.00012,'Ringgold',8)
        for q in range(3):
            a=-PI/2+s*(.80+.26*q);r=R0+.0026-.0003*q;b.kugel((r*math.cos(a),r*math.sin(a),0),.00115-.00018*q,'Rubin',8);b.rohr([(r*math.cos(a)+.0012*math.cos(w)*-math.sin(a),r*math.sin(a)+.0012*math.cos(w)*math.cos(a),.0012*math.sin(w)) for w in np.linspace(0,2*PI,17)],.0003,'Ringgold',5,rund=True)
    b.M=Matrix.Translation((0,-R0-.0014,0))@Matrix.Rotation(PI/2,4,'X')
    b.dreh([(.0036,-.0022),(.0054,.0004),(.0061,.0014),(.0058,.0021),(.0050,.0021)],'Ringgold',36)
    b.dreh([(.0001,.0004),(.0040,.0006),(.0048,.0013)],'Glutkern',20)
    # Geschliffener Rubin: Tafel, Kronenfacetten, Rundiste
    n=12;ringe=[(.0052,.0014,.5),(.0053,.0020,0),(.0043,.0034,.5),(.0029,.0042,0)];v=[];f=[]
    for r,z,ph in ringe:v+=[(r*math.cos((i+ph)*2*PI/n),r*1.0*math.sin((i+ph)*2*PI/n),z) for i in range(n)]
    for j in range(3):
        for i in range(n):
            p,q=j*n+i,j*n+(i+1)%n;c,d=p+n,q+n
            f+=[[p,q,d if ringe[j][2]==.5 else c],[p,d,c] if ringe[j][2]==.5 else [q,d,c]]
    v.append((0,0,.0042));f+=[[3*n+i,3*n+(i+1)%n,4*n] for i in range(n)]
    for i in range(0,len(f)):b.netz([v[k] for k in f[i]],[[0,1,2]],'Rubin')
    for i in range(6):
        a=i*PI/3+PI/6;b.rohr([(.0056*math.cos(a),.0056*math.sin(a),.0008),(.0059*math.cos(a),.0059*math.sin(a),.0025),(.0050*math.cos(a),.0050*math.sin(a),.0037),(.0040*math.cos(a),.0040*math.sin(a),.0040)],lambda t:.0009*(1-.45*t),'Ringgold',7)
    return b.objekt('ring'),512,(6500,1700,380,80),(.42,-1,.55),-.12

# ------------------------------------------------------------ Kornsack
def kornsack():
    w=1024;X,Y=gitter(w,w,-1,-1,1,1);m=strich(X,Y,[(0,-.72),(0,.62)],.030)
    for i in range(6):
        for s in(-1,1):
            y=-.05+i*.125;m=np.maximum(m,1-weich(.8,1.05,np.hypot(((X-s*.085)*.80+s*(Y-y)*.60)/.044,((Y-y)*.80-s*(X-s*.085)*.60)/.098)))
            m=np.maximum(m,strich(X,Y,[(s*.10,y+.05),(s*.19,y+.21)],.013))
    m=np.maximum(m,strich(X,Y,[(.88*math.cos(a),.88*math.sin(a)) for a in np.linspace(0,2*PI,60)],.035))
    fleck=sum(np.sin(X*a+c)*np.sin(Y*d+c*2) for a,d,c in((31,27,.3),(57,71,1.1),(13,19,2.2)))/3;m*=np.clip(.62+.7*fleck,.12,.92)
    stoff('Sackleinen',lin(0xa68a5c),lin(0x7a603b),'leinen',.93,0,kante=lin(0xc9b084),kante_k=.35,schmutz=lin(0x2c1e10),schmutz_k=.65,relief=.0016,rund=.004,ton=.08,weite=.05,alter=(lin(0x6b5232),.35),muster=(m,(-.065,-.085,.065,.045),0,lin(0x3a2416),None))
    stoff('Seil',lin(0x8d7347),lin(0x4f3a20),'leinen',.95,0,relief=.0012,rund=.001,ton=.2,weite=.02,schmutz_k=.8)
    stoff('Flicken',lin(0x6f6a55),lin(0x4d4938),'leinen',.95,0,kante=lin(0x9a937a),kante_k=.4,relief=.0016,rund=.002,ton=.1,weite=.03)
    b=Bau(21);from mathutils import noise as nz
    prof=[(0,-.250),(.070,-.249),(.106,-.236),(.124,-.200),(.131,-.140),(.129,-.070),(.122,.0),(.108,.060),(.086,.108),(.058,.142),(.034,.160),(.0265,.172),(.030,.184),(.046,.204),(.060,.224),(.066,.240)]
    z=np.array([p[1] for p in prof]);r=np.array([p[0] for p in prof]);s_=np.concatenate([[0],np.cumsum(np.hypot(np.diff(r),np.diff(z)))]);s_/=s_[-1]
    def form(u,v,ein=0):
        a=u*2*PI;R=float(np.interp(v,s_,r));Z=float(np.interp(v,s_,z));zug=float(weich(.40,.80,v))
        falt=zug*(.17*math.sin(a*9+.7*math.sin(a*2))+.09*math.sin(a*17+1));c=(math.cos(a),math.sin(a))
        be=nz.noise(Vector((c[0]*1.6,c[1]*1.6,Z*9+3)))*.014+nz.noise(Vector((c[0]*4,c[1]*4,Z*22)))*.005
        kissen=.012*max(0,1-v*2)*(abs(c[0])**4+abs(c[1])**4);R=R*(1+falt)+(be*(1-zug)+kissen)*min(1,R/.09)-ein
        if v>.86:Z+=.008*math.sin(a*5+1)
        return(R*c[0]*1.02,R*c[1]*.86,Z+(.006*math.sin(a*3)*(1-zug) if .08<v<.7 else 0))
    b.flaeche(form,96,64,'Sackleinen',lage=lambda u,v:((u-.75)*.80,float(np.interp(v,s_,z)),0))
    b.flaeche(lambda u,v:form(1-u,.80+.20*v,.003),48,8,'Sackleinen',lage=lambda u,v:(u*.3+2,v*.1,0))
    for i in range(3):b.rohr([(.0325*math.cos(a)*(1+.04*math.sin(a*9)),.0285*math.sin(a),.163+i*.0075+.003*math.sin(a+i)) for a in np.linspace(0,2*PI,33)],.0044,'Seil',8,rund=True)
    for s in(-1,1):
        p=[(s*.004+s*.040*t,-.030-.030*math.sin(t*2)-.018*t,.171-.075*t*t-.012*t) for t in np.linspace(0,1,14)];b.rohr(p,.0036,'Seil',7);b.kugel(p[-1],.0062,'Seil',9,(1,1,1.3))
    # Aufgenähter Flicken und Seitennaht
    def fl(u,v):
        q=form(.06+.115*u,.40+.115*v+.01*u);d=Vector((q[0],q[1]*1.3,0)).normalized();e=0 if .02<u<.98 and .02<v<.98 else -.002;return tuple(Vector(q)+d*(.0032+e))
    b.flaeche(fl,12,12,'Flicken',lage=lambda u,v:(u*.09,v*.08,0))
    for i in range(24):
        t=(i%6+.5)/6;u,v=[(t,.03),(.97,t),(t,.97),(.03,t)][i//6];p=Vector(fl(u,v));d=Vector((p.x,p.y*1.3,0)).normalized();q=Vector((.004,0,.006)) if i//6%2==0 else Vector((.002,.004,.004));b.rohr([p-q*.8,p+d*.0022,p+q*.8],.0011,'Seil',5)
    for i in range(26):
        v=.12+i*.024;p=Vector(form(.5,v));d=Vector((p.x,p.y,0)).normalized();b.rohr([p-d*.001+Vector((0,-.0055,-.002)),p+d*.0028,p-d*.001+Vector((0,.0055,.002))],.0012,'Seil',5)
    return b.objekt('kornsack'),1024,(6000,1500,360,80),(.28,-1,.22),0

# ------------------------------------------------------------ Rubintrank
def rubintrank():
    def fluessig(k,c,R,h,lage,welt):
        z=k.n('SeparateXYZ',[welt]).outputs[2];x=k.n('SeparateXYZ',[k.n('NewGeometry').outputs['Normal']]).outputs[2]
        oben=k.stufe(z,.1318,.1330);tiefe=k.stufe(z,.012,.13);wolke=k.rausch(k.streck(welt,(28,28,14)),1,5,.6,1.6)
        rot=k.misch(tiefe,lin(0x4a020c),lin(0xb80f22));rot=k.misch(k.mal(k.stufe(wolke,.52,.74),.75),rot,lin(0xf2502c))
        rand=k.r('MULTIPLY',k.stufe(z,.1262,.1310),k.r('SUBTRACT',1,oben));rot=k.misch(k.mal(rand,.7),rot,lin(0xff9a86))
        return k.misch(oben,rot,lin(0x54645c)),R,h
    stoff('Rubinglas',lin(0x8a0a1a),lin(0xb01424),'glatt',.06,0,kante=None,schmutz_k=.12,relief=.0009,rund=.0008,ton=0,weite=.02,zusatz=fluessig)
    stoff('Fassgold',lin(0xd89c46),lin(0xb57e38),'metall',.32,.96,kante=lin(0xffdc94),kante_k=.8,schmutz=lin(0x1a0f08),schmutz_k=.95,relief=.0002,mass=2,rund=.0006,ton=.12,weite=.008)
    stoff('Kork',lin(0xb58a5a),lin(0x6e4a2a),'stein',.92,0,relief=.0016,mass=6,rund=.0012,ton=.1,weite=.01)
    stoff('Wachs',lin(0xa8202c),lin(0x7c121e),'glatt',.36,0,kante=lin(0xc24a4e),kante_k=.5,relief=.0004,rund=.001,ton=.1,weite=.01)
    stoff('Schild',lin(0xd8c59a),lin(0xb09a6c),'leinen',.9,0,kante=lin(0xeee0bd),kante_k=.4,relief=.0004,rund=.0006,ton=.1,weite=.01,schmutz=lin(0x5c4020),schmutz_k=.6)
    b=Bau(31);prof=[(0,.0035),(.020,.002),(.034,0),(.041,.005),(.050,.022),(.0555,.045),(.0565,.066),(.0540,.090),(.0470,.114),(.0350,.137),(.0245,.154),(.0195,.170),(.0182,.190),(.0195,.204),(.0232,.209),(.0236,.214),(.0215,.2175),(.0165,.2175),(.0160,.206)]
    fein=[]
    for (r0,z0),(r1,z1) in zip(prof,prof[1:]):fein+=[(r0+(r1-r0)*t,z0+(z1-z0)*t) for t in(0,.5)]
    fein.append(prof[-1]);P=np.array(fein);
    for _ in range(2):P[1:-1]=.5*P[1:-1]+.25*(P[:-2]+P[2:])
    b.dreh([tuple(p) for p in P],'Rubinglas',48)
    b.dreh([(.0158,.196),(.0164,.216),(.0172,.232),(.0163,.2385),(.0001,.2395)],'Kork',24)
    # Wachs läuft über Kork und Lippe
    b.flaeche(lambda u,v:((.0176+.0002+.0062*float(weich(.42,.72,v)))*(1 if v>0 else 0)*min(1,v*4)*math.cos(u*2*PI),(.0178+.0062*float(weich(.42,.72,v)))*min(1,v*4)*math.sin(u*2*PI),.2412-.0300*float(weich(.22,.9,v))-v**3*(.007+.006*math.sin(u*2*PI*3+1)+.005*math.sin(u*2*PI*5))),40,14,'Wachs',lage=lambda u,v:(u*.1,v*.04,0))
    ra=lambda z:float(np.interp(z,P[4:-6,1],P[4:-6,0]))
    # Fassung: Fußring, Bauchband und vier gewundene Ranken mit Blättern
    b.dreh([(.0345,-.0005),(.0445,-.0005),(.0465,.0035),(.0440,.0085),(.0415,.0095)],'Fassgold',40)
    b.rohr([((ra(.154)+.0014)*math.cos(a),(ra(.154)+.0014)*math.sin(a),.154) for a in np.linspace(0,2*PI,41)],.0024,'Fassgold',8,rund=True)
    for i in range(4):
        a0=i*PI/2+PI/4;p=[]
        for t in np.linspace(0,1,30):
            z=.008+.146*t;a=a0+.36*math.sin(t*2*PI);r=ra(z)+.0016;p.append((r*math.cos(a),r*math.sin(a),z))
        b.rohr(p,lambda t:.0024-.0008*abs(2*t-1),'Fassgold',8)
        for s,t0 in((1,.28),(-1,.70)):
            q=[]
            for t in np.linspace(0,1,18):
                w=t*5.6;rr=.0150*(1-.80*t);z=.008+.146*t0+rr*math.sin(w)*1.0;a=a0+.36*math.sin(t0*2*PI)+s*(.27-(rr*math.cos(w))/.055);r=ra(min(.15,max(.01,z)))+.0014;q.append((r*math.cos(a),r*math.sin(a),z))
            b.rohr(q,lambda t:.0017*(1-.5*t),'Fassgold',7);b.kugel(q[-1],.0024,'Fassgold',8)
    # Pergamentschild an Schnur
    b.rohr([(.0205*math.cos(a),.0205*math.sin(a),.176+.0012*math.sin(a*2)) for a in np.linspace(0,2*PI,33)],.0012,'Schild',6,rund=True)
    b.rohr([(.004,-.0205,.176),(.012,-.029,.166),(.016,-.0400,.153)],.0009,'Schild',5)
    M=Matrix.Translation((.018,-.0545,.128))@Matrix.Rotation(-.26,4,'X')@Matrix.Rotation(.30,4,'Y');b.M=M;b.kasten((0,0,0),(.022,.0011,.040),'Schild',fase=.0004,wellig=.0004);b.M=Matrix()
    return b.objekt('rubintrank'),1024,(9000,2300,520,100),(.25,-1,.30),0
KLEIN=dict([('schwert-krieger',schwert),('schmiedegold',armschiene),('siegelring-glut-magisch',ring_magisch),('siegelring-glut-legendaer',ring_legendaer),('kornsack',kornsack),('rubintrank',rubintrank)])
