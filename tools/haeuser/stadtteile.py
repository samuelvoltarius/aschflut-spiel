"""Bauteile der Hafenstadt (O33): Putz- und Ziegelfassaden, Brandwände, Giebel, Erker, Ladenfronten, Arkade, Kaimauer, Kran, Platz, Brunnen, Leuchtturm.
Raster und Ursprünge wie teile.py. Nachbarhäuser teilen sich die Grenzlinie: jede Brandwand ist nur 0,15 m dick und liegt ganz auf dem eigenen Grund.
blender -b -P stadtteile.py -- [Namen oder Anfang*] [--teil i/n]"""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import teile;from teile import *
_alt=set(TEILE)
FARBEN=dict(ocker=(1.04,.80,.50),rot=(.92,.55,.42),blau=(.60,.71,.77))
SAND=(1,1,1)
def vz(stoff,z):
    """Texturhöhe zu einer Wandhöhe. Ziegel laufen durch, Putz und Sandstein spiegeln sich an jedem Bandende."""
    if stoff=='ziegel':k=math.floor(z[0]/2+1e-6);return [2-(q-2*k) for q in z]
    h=dict(putz=1.0).get(stoff,ATLAS[stoff]['hoehe']/DICHTE-.03);k=math.floor((sum(z)/2)/h+1e-6);return [.015+((q-k*h) if k%2 else (h-(q-k*h))) for q in z]
def wand(b,x0,x1,z0,z1,y,s=-1,stoff='putz',ton=(1,1,1),loch=(),oben=None,unten=None,teil=None,welle=None,achse='x'):
    """Lotrechte Wandfläche mit Rechtecklöchern und gekrümmter Ober- oder Unterkante. s=-1 schaut nach -y. achse='y': Fläche längs y bei x=y."""
    t=teil or(.34,.7,9)[b.lod];h=2. if stoff=='ziegel' else dict(putz=1.0).get(stoff,ATLAS[stoff]['hoehe']/DICHTE-.03);u0=b.r.choice((0,2)) if stoff in('ziegel','kalk') else b.U(0,4);w=(.010 if stoff in('putz','kalk') and b.lod<2 else 0) if welle is None else welle;sa=b.r.random()*50
    def teiler(a,c,fest,t):
        f=sorted({round(q,5) for q in [a,c,*fest] if a-1e-6<=q<=c+1e-6});r=[f[0]]
        for p,q in zip(f,f[1:]):n=max(1,math.ceil((q-p)/t-.01));r+=[p+(q-p)*(i+1)/n for i in range(n)]
        return r
    xs=teiler(x0,x1,[q for o in loch for q in o[:2]],t if not(oben or unten) else min(t,(.125,.25,.5)[b.lod]));zs=teiler(z0,z1,[q for o in loch for q in o[2:]]+[k*h for k in range(-4,20)],t);v=[];f=[];uv=[]
    p3=(lambda x,z,d:(x,y+d,z)) if achse=='x' else(lambda x,z,d:(y+d,x,z))
    for a,c in zip(xs,xs[1:]):
        ha,hc=(oben(a),oben(c)) if oben else (z1,z1);ua,uc=(unten(a),unten(c)) if unten else(z0,z0)
        for l,o in zip(zs,zs[1:]):
            m=(a+c)/2,(l+o)/2
            if any(q[0]<m[0]<q[1] and q[2]<m[1]<q[3] for q in loch) or (l>=ha-1e-6 and l>=hc-1e-6) or(o<=ua+1e-6 and o<=uc+1e-6):continue
            P=[(a,min(o,max(l,ua))),(c,min(o,max(l,uc))),(c,max(l,min(o,hc))),(a,max(l,min(o,ha)))];Q=[]
            for q in P:
                if not Q or math.dist(q,Q[-1])>1e-5:Q.append(q)
            if math.dist(Q[0],Q[-1])<1e-5:Q.pop()
            if len(Q)<3:continue
            A_,B_=vz(stoff,(l,o));vv=lambda z:A_+(B_-A_)*(z-l)/(o-l);k=len(v)
            for x,z in Q:r_=min(1,max(0,min(x-x0,x1-x,z-z0,z1-z))/.3);v.append(p3(x,z,w*r_*nn(x*1.7+sa,z*1.7)))
            i=list(range(k,k+len(Q)));l_=[(u0+x,vv(z)) for x,z in Q];d=(s<0)==(achse=='x');f.append(i if d else i[::-1]);uv.append(l_ if d else l_[::-1])
    if f:b.netz(v,f,uv,stoff,ton)
def block(b,x0,x1,y0,y1,z0,z1,stoff,ton=(1,1,1),ohne='',teil=9):
    """Rechteckiger Körper mit Texturen in Weltlage."""
    if 'v' not in ohne:wand(b,x0,x1,z0,z1,y0,-1,stoff,ton,teil=teil,welle=0)
    if 'h' not in ohne:wand(b,x0,x1,z0,z1,y1,1,stoff,ton,teil=teil,welle=0)
    if 'l' not in ohne:wand(b,y0,y1,z0,z1,x0,-1,stoff,ton,teil=teil,welle=0,achse='y')
    if 'r' not in ohne:wand(b,y0,y1,z0,z1,x1,1,stoff,ton,teil=teil,welle=0,achse='y')
    if 'o' not in ohne:b.tafel([(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],stoff,0,ton)
    if 'u' not in ohne:b.tafel([(x0,y1,z0),(x1,y1,z0),(x1,y0,z0),(x0,y0,z0)],stoff,0,ton)
def profil(b,x0,x1,P,stoff='sand',ton=SAND,enden=True,teil=1.):
    """Gesims: Linie P aus (y,z) von unten nach oben, Vorderseite -y."""
    n=max(1,round((x1-x0)/teil)) if b.lod<2 else 1;L=[0]
    for p,q in zip(P,P[1:]):L.append(L[-1]+math.dist(p,q))
    g=min(1,(ATLAS[stoff]['hoehe']/DICHTE-.03)/L[-1]);u0=b.U(0,3);v=[(x0+(x1-x0)*i/n,p[0],p[1]) for i in range(n+1) for p in P];m=len(P);l=[(u0+(x1-x0)*i/n,.01+(L[-1]-q)*g) for i in range(n+1) for q in L];f=[[i*m+j,(i+1)*m+j,(i+1)*m+j+1,i*m+j+1] for i in range(n) for j in range(m-1)];b.netz(v,f,[[l[k] for k in q] for q in f],stoff,ton)
    if enden:
        for x,um in((x0,1),(x1,0)):Q=[(x,p[0],p[1]) for p in P];b.netz(Q,[list(range(m))[::-1] if um else list(range(m))],[[(u0+p[0],.2-p[1]*.5+P[0][1]*.5) for p in (P[::-1] if um else P)]],stoff,ton)
def quader(b,x,y,z,bx,by,bz,ton=None,ohne=('+y',),ab=0,stoff='sand',rund=.05):b.stein((x,y,z),(bx,by,bz),rund=rund,n=3,stoff=stoff,ohne=ohne,ton=ton or b.U(.90,1.08),beule=.03,ab=ab)
def einfassung(b,o,y=-.15,bogen=False):
    """Sandsteinrahmen um eine Öffnung."""
    if b.lod==2:
        for a,c,u,q in((o[0]-.14,o[0]+.02,o[2],o[3]),(o[1]-.02,o[1]+.14,o[2],o[3]),(o[0]-.14,o[1]+.14,o[3]-.02,o[3]+.2)):block(b,a,c,y-.03,y+.02,u,q,'sand',ohne='hu')
        if o[2]>.1:block(b,o[0]-.18,o[1]+.18,y-.09,y+.02,o[2]-.12,o[2]+.02,'sand',ohne='h')
        return
    for x,s in((o[0],-1),(o[1],1)):
        z=o[2];i=0
        while z<o[3]-.01:h=min(o[3]-z,b.U(.26,.36));h=o[3]-z if o[3]-z-h<.14 else h;w=.21 if i%2 else .14;quader(b,x+s*(w/2-.015),y+.02,z+h/2,w,.11,h-.006);z+=h;i+=1
    w=o[1]-o[0]+.34
    for i in range(5):a=-w/2+w*i/5;quader(b,(o[0]+o[1])/2+a+w/10,y+.02-(.02 if i==2 else 0),o[3]+.105+(.03 if i==2 else 0),w/5-.006,.11,.23+(.07 if i==2 else 0))
    if o[2]>.1:quader(b,(o[0]+o[1])/2,y-.01,o[2]-.05,o[1]-o[0]+.36,.24,.12)
def massiv(b,stoff,ton,o=None,x1=2.):
    """Wandfeld ohne Knoten, reicht von Rasterpunkt zu Rasterpunkt."""
    l=(o,) if o else ();wand(b,0,x1,0,S,-.15,-1,stoff,ton,l);wand(b,0,x1,0,S,.15,1,'putz',(1,1,1),l);b.tafel([(0,-.15,S),(x1,-.15,S),(x1,.15,S),(0,.15,S)],'fels')
    if o:
        laibung(b,o,.148,'sand' if stoff=='kalk' else 'balken');b.kasten_koll((o[0]/2,0,S/2),(o[0],.3,S));b.kasten_koll(((o[1]+x1)/2,0,S/2),(x1-o[1],.3,S));b.kasten_koll(((o[0]+o[1])/2,0,(o[3]+S)/2),(o[1]-o[0],.3,S-o[3]))
        if o[2]>.1:b.kasten_koll(((o[0]+o[1])/2,0,o[2]/2),(o[1]-o[0],.3,o[2]))
        else:b.balken((o[0],0,.02),(o[1],0,.02),.32,.05,'diele',n=2,krumm=0,enden=(0,0))
    else:b.kasten_koll((x1/2,0,S/2),(x1,.3,S))
for fa,to in FARBEN.items():
    for art,o in(('voll',None),('fenster',FO),('tuer',TO)):
        @teil(f'putz_{art}_{fa}','wandfeld',(2,.34,3),dict(stein=8,lehm=4),text='Stadtfassade, farbiger Putz mit Sandstein; ohne Pfosten, an Hausecken ecke_quader',oeffnung=o)
        def _(b,o=o,to=to):
            massiv(b,'kalk',to,o)
            if o:einfassung(b,o)
    @teil(f'putz_halb_{fa}','wandfeld_halb',(1,.3,3),dict(stein=4,lehm=2),text='1 m breit')
    def _(b,to=to):massiv(b,'kalk',to,None,1.)
@teil('ziegel_halb','wandfeld_halb',(1,.3,3),dict(ziegel=5,lehm=2),text='1 m breit')
def _(b):massiv(b,'ziegel',(1,1,1),None,1.)
def sturz(b,o,y=-.15):
    """Flachbogen aus stehenden Ziegeln."""
    c=(o[0]+o[1])/2;w=(o[1]-o[0])/2+.12;n=max(7,round(2*w/.095))
    if b.lod==2:return
    for i in range(n):t=((i+.5)/n*2-1);x=c+t*w;b.stein((x,y+.012,o[3]+.125+.055*(1-t*t)),(2*w/n-.012,.07,.25),rund=.05,n=2,stoff='biber',ohne=('+y',),ton=b.U(.62,1.02),beule=.04)
for art,o in(('voll',None),('fenster',FO),('tuer',TO),('tor',TOR)):
    @teil(f'ziegel_{art}','wandfeld',(2,.32,3),dict(ziegel=10,lehm=3),text='Ziegelverband; ohne Pfosten, an Hausecken ecke_quader',oeffnung=o)
    def _(b,o=o):
        massiv(b,'ziegel',(1,1,1),o)
        if o:
            sturz(b,o)
            if o[2]>.1:quader(b,1,-.16,o[2]-.05,1.24,.24,.11)
            for x in(o[0],o[1]) if o[1]-o[0]>1.3 else():b.balken((x,-.13,0),(x,-.13,o[3]),.10,.10,'balken',oben=(0,-1,0),n=3,krumm=0,ab=2)
@teil('ecke_quader','ecke',(.45,.34,3),dict(stein=4),text='Sandsteinecke für putz_* und ziegel_*, linke Hausecke; rechts gespiegelt')
def _(b):
    if b.lod==2:block(b,0,.36,-.175,.15,0,S,'sand',ohne='hrou');return
    z=0;i=0
    while z<S-.01:h=S/9;w=.44 if i%2 else .27;b.stein((w/2,-.02,z+h/2),(w,.31+b.U(0,.01),h-.008),rund=.045,n=3,stoff='sand',ohne=('+y',),ton=b.U(.88,1.08),beule=.03);z+=h;i+=1
@teil('ecke_holz','ecke',(.15,.3,3),dict(balken=1),text='halber Pfosten an der Grundstücksgrenze, linke Ecke; rechts gespiegelt')
def _(b):b.balken((.075,0,0),(.075,0,S),.15,.30,oben=(0,-1,0),n=5,krumm=0,fase=.05,enden=(0,1));b.kasten_koll((.075,0,S/2),(.15,.3,S))
@teil('ecke_knagge','ecke',(.2,.6,.9),dict(balken=1),text='geschnitzte Knagge unter vorstehenden Hölzern')
def _(b):b.bogen([Vector((.09,-.14-.34*t,-.85+.80*t**.7)) for t in np.linspace(0,1,8)],.15,.16,oben=(1,0,0));b.kugel((.09,-.17,-.86),.09,'balken1',10)
# ================================================================ Brandwände
BW=(.90,.84,.80)
@teil('brand_feld','wandfeld',(2,.15,3),dict(ziegel=6,lehm=2),text='halbe gemeinsame Wand: Ursprung auf der Grenzlinie, ganz auf eigenem Grund (y=0 bis 0,15)')
def _(b):wand(b,0,2,0,S,.012,-1,'ziegel',BW);wand(b,0,2,0,S,.15,1,'putz');b.tafel([(0,.012,S),(2,.012,S),(2,.15,S),(0,.15,S)],'fels');b.kasten_koll((1,.08,S/2),(2,.14,S))
@teil('brand_fuss','sockelfeld',(2,.15,.8),dict(stein=3),text='Fundamentstreifen unter brand_feld')
def _(b):wand(b,0,2,-.8,0,.012,-1,'fels',(.8,.78,.72));b.kasten_koll((1,.08,-.4),(2,.14,.8))
@teil('sockel_stadt','sockelfeld',(2,.4,.8),dict(stein=5),text='niedriger Quadersockel an Straßenseite und Hof, Oberkante z=0')
def _(b):
    if b.lod==2:block(b,0,2,-.21,.15,-.8,-.004,'sand',(.75,)*3,'hu')
    else:
        x=0
        while x<1.99:w=b.U(.45,.8);w=2-x if 2-x-w<.35 else w;b.stein((x+w/2,-.02,-.305),(w-.008,.40,.60),rund=.05,n=3,stoff='sand',ton=b.U(.62,.82),beule=.04);x+=w
    b.kasten_koll((1,-.02,-.4),(2,.4,.8))
def brandgiebel(b,T):
    top=lambda x:ZG+min(x,T-x)*STEIG+.38;top2=lambda x:ZG+min(x,T-x)*STEIG;d=.16
    wand(b,0,T,0,top(T/2),.012,-1,'ziegel',BW,oben=top);wand(b,0,T,0,top(T/2),d,1,'putz',(1,1,1),oben=top2);wand(b,0,T,.2,top(T/2),d,1,'ziegel',BW,oben=top,unten=top2)
    for s in(0,1): # Ohr vor der Traufe, Abdeckplatten
        f=(lambda x:x) if not s else(lambda x:T-x);a,c=sorted((f(-.86),f(0)));ho=lambda x:.38+ZG-.50+.50*(1-abs(x-f(0))/.86)*1.;hu=lambda x:-.62+.55*(abs(x-f(0))/.86)**2.2
        wand(b,a,c,-.7,ZG+.4,.012,-1,'ziegel',BW,oben=ho,unten=hu);wand(b,a,c,-.7,ZG+.4,d,1,'ziegel',BW,oben=ho,unten=hu)
        n=6 if b.lod<2 else 2;X_=[f(0)+(f(-.86)-f(0))*i/n for i in range(n+1)]
        for p,q in zip(X_,X_[1:]):v=[(p,.012,hu(p)),(q,.012,hu(q)),(q,d,hu(q)),(p,d,hu(p))];b.tafel(v if s else v[::-1],'biber',0,(.8,.8,.8))
        p=f(-.86);v=[(p,.012,hu(p)),(p,d,hu(p)),(p,d,ho(p)),(p,.012,ho(p))];b.tafel(v[::-1] if not s else v,'biber',0,(.8,.8,.8))
        P=[(f(-.90),ho(f(-.86))+.03),(f(0),ho(f(0))+.03),(T/2,top(T/2)+.03)]
        for (x0,z0),(x1,z1) in zip(P,P[1:]):
            L=math.dist((x0,z0),(x1,z1));n=max(1,round(L/.62)) if b.lod<2 else 1
            for i in range(n):t0,t1=(i+.02)/n,(i+.98)/n;b.balken((x0+(x1-x0)*t0,.085,z0+(z1-z0)*t0+b.U(0,.008)),(x0+(x1-x0)*t1,.085,z0+(z1-z0)*t1),.17,.075,'sand',n=1,krumm=0,ton=b.U(.8,1.05))
    n=int(T)
    for i in range(n):x=(i+.5)*T/n;h=top2(x);b.kasten_koll((x,.08,h/2),(T/n,.14,h))
for T in(6,8):
    @teil(f'brand_giebel_{T}','giebel',(T,.16,T/2*STEIG+.8),dict(ziegel=T*2),text=f'Brandwand über dem Dach für {T} m tiefe Häuser mit Traufe zur Straße, mit Überstand und Abdeckplatten')
    def _(b,T=T):brandgiebel(b,T)
# ================================================================ Giebel zur Straße
def blende(b,x,z0,z1,y=-.15,w=.17,stoff='ziegel',ton=(1,1,1)):block(b,x-w/2,x+w/2,y-.055,y+.01,z0,z1,stoff,ton,'hu')
def giebelloch(T):return (T/2-.45,T/2+.45,.75,1.95)
@teil('winde','ladebaum',(.4,1.7,2.1),dict(balken=2,eisen=1),text='Windenbalken mit Rolle, Seil und Haken im Giebel; Ursprung auf der Wandachse')
def _(b):
    b.balken((0,.9,0),(0,-1.35,0),.17,.21,n=5,krumm=0,enden=(1,1));b.bogen([Vector((0,-.14-.72*t,-.72+.62*t**.75)) for t in np.linspace(0,1,8)],.12,.12,oben=(1,0,0))
    for s in(-1,1):b.balken((s*.05,-1.14,-.36),(s*.05,-1.14,-.08),.13,.012,'eisen',oben=(1,0,0),n=1,krumm=0)
    b.dreh((-.035,-1.14,-.27),[(.02,0),(.11,0),(.09,.02),(.09,.05),(.11,.07),(.02,.07)],'balken0',14,achse=(1,0,0));b.rohr([(0,-1.235,-.27),(.01,-1.23,-.9),(0,-1.235,-1.75)],.014,'korb',6);b.rohr([(0,-1.05,-.27),(0,-.80,-1.2),(0,-.36,-2.0)],.013,'korb',6);b.rohr([(0,-1.235+.075*math.sin(a),-1.83+.075*math.cos(a)) for a in np.linspace(0,4.4,11)],lambda q:.015*(1-.5*q),'eisen',6)
def stufengiebel(b,T):
    n=8;w=T/n;o=giebelloch(T);lo=[o];c=T/2
    if T==8:lo+=[(c-1.95,c-1.25,.95,1.85),(c+1.25,c+1.95,.95,1.85),(c-.35,c+.35,2.95,3.85)]
    H=[ZG+(min(i,n-1-i)+1)*w*STEIG+.34 for i in range(n)];H[3]=H[4]=H[3]+.16;linie=lambda x:ZG+min(x,T-x)*STEIG
    for i in range(n):
        x0,x1=i*w,(i+1)*w;l=[(max(a,x0),min(c_,x1),u,q) for a,c_,u,q in lo if c_>x0+.01 and a<x1-.01];wand(b,x0,x1,0,H[i],-.15,-1,'ziegel',(1,1,1),l);wand(b,x0,x1,0,H[i],.15,1,'ziegel',BW,oben=None,unten=lambda x:linie(x)-.05)
        l2=[(max(a,x0),min(c_,x1),u,q) for a,c_,u,q in lo if c_>x0+.01 and a<x1-.01];wand(b,x0,x1,0,linie(c),.15,1,'putz',(1,1,1),l2,oben=linie)
        for s in(-1,1): # senkrechte Stufenseiten
            j=i+s;h=H[j] if 0<=j<n else 0
            if h<H[i]-.01:wand(b,-.15,.15,h,H[i],x0 if s<0 else x1,s,'ziegel',BW,achse='y',welle=0)
        if i!=4:
            q0,q1=(x0,x1) if i!=3 else (x0,x1+w)
            if b.lod<2:quader(b,(q0+q1)/2,0,H[i]+.045,q1-q0+.09,.44,.10,ohne=())
            else:block(b,q0-.04,q1+.04,-.21,.21,H[i],H[i]+.09,'sand')
        if b.lod<2 and 0<i<7:
            if 1:
                xx=x0 if i<4 else x1
                if not any(a-.12<xx<c_+.12 for a,c_,u,q in lo):blende(b,xx,.12,min(H[i],H[i-1] if i<4 else H[i+1])-.12)
    for a,c_,u,q in lo:
        if (a,c_,u,q)==o:M=b.M;b.M=M@Matrix.Translation((c-1,0,o[2]-FO[2]));laibung(b,FO,.148,'balken');sturz(b,FO);quader(b,1,-.16,FO[2]-.05,1.24,.24,.11);b.M=M
        else:
            laibung(b,(a,c_,u,q),.148,'balken');sturz(b,(a,c_,u,q));quader(b,(a+c_)/2,-.16,u-.05,c_-a+.24,.22,.10);m=(a+c_)/2
            fluegel(b,a+.03,m-.005,u+.04,q-.035,.02);fluegel(b,m+.005,c_-.03,u+.04,q-.035,.02)
    if b.lod<2:profil(b,0,T,[(-.15,.0),(-.20,.03),(-.215,.09),(-.15,.12)],'sand',enden=False)
    if b.lod<2: # Maueranker, Rundblende in der Krone
        for s in(-1,1):
            for q in(.30,.62):x=c+s*q*c;y=ZG+(c-abs(x-c))*STEIG-.45;y>.5 and not any(a-.3<x<c_+.3 and u-.3<y<q_+.4 for a,c_,u,q_ in lo) and [b.balken((x-.13*v,-.165,y-.17),(x+.13*v,-.165,y+.17),.035,.02,'eisen',oben=(0,-1,0),n=1,krumm=0) for v in(-1,1)]
        if T>4:
            z=H[3]-.62;b.dreh((c,-.14,z),[(1e-4,.0),(.24,0),(.24,.04),(.34,.055),(.36,0)],'biber',18,(.8,.8,.8),achse=(0,-1,0))
            for i in range(6):a=i*PI/3;b.dreh((c+.125*math.cos(a),-.142,z+.125*math.sin(a)),[(1e-4,.0),(.05,0),(.065,.02),(.075,0)],'sand',8,achse=(0,-1,0))
    # Kugel und Wetterfahne auf der Krone
    z=H[3]+.09;b.dreh((c,0,z),[(.13,0),(.13,.04),(.06,.08),(.06,.13),(.15,.20),(.17,.30),(.12,.41),(1e-4,.45)],'sand',14)
    for i in range(n):
        x=(i+.5)*w;h=H[i]
        if o[0]<x<o[1]:b.kasten_koll((x,0,o[2]/2),(w,.3,o[2]));b.kasten_koll((x,0,(o[3]+h)/2),(w,.3,h-o[3]))
        else:b.kasten_koll((x,0,h/2),(w,.3,h))
for T in(4,6,8):
    @teil(f'giebel_stufen_{T}','giebel',(T,.45,T/2*STEIG+1.2),dict(ziegel=T*4,stein=4),text=f'Treppengiebel aus Ziegel über {T} m, ragt über das Dach; ersetzt den Ortgang',oeffnung=giebelloch(T))
    def _(b,T=T):stufengiebel(b,T)
def schweifgiebel(b,T,ton):
    c=T/2;o=giebelloch(T);linie=lambda x:ZG+min(x,T-x)*STEIG
    def h(x):
        d=abs(x-c);u=d/c;r=ZG+(c-d)*STEIG+.30
        if d<.62:return ZG+c*STEIG+.42+math.sqrt(max(0,.62**2-d*d))*.62
        q=(u-.62/c)/(1-.62/c);k=(q*2)%1 if q<1 else 1;return r+.34*math.sin(PI*min(1,max(0,k)))**1.2+(.10 if q<.5 else 0)
    hm=h(c);wand(b,0,T,0,hm,-.15,-1,'kalk',ton,(o,),oben=h);wand(b,0,T,0,hm,.15,1,'putz',(1,1,1),(o,),oben=linie);wand(b,0,T,0,hm,.15,1,'kalk',ton,oben=h,unten=lambda x:linie(x)-.05)
    n=(int(T*9),int(T*4),12)[b.lod];X_=[T*i/n for i in range(n+1)]
    for s in(-1,1): # Abdeckung folgt dem Schwung
        P=[(c+s*(c-q),h(c+s*(c-q))+.03) for q in np.linspace(0,c,n//2+1)]
        for i,(p,q) in enumerate(zip(P,P[1:])):b.balken((p[0],-.01,p[1]),(q[0]+(q[0]-p[0])*.06,-.01,q[1]+(q[1]-p[1])*.06),.42,.085,'sand',n=1,krumm=0,enden=(0,0),fase=.2,ton=.97+.05*((i//3)%2))
        for x,z,r in((c-.17,h(c+s*(c-.02))-.02,.20),((c+.62)/2+.02,h(c+s*((c+.62)/2+.02))+.02,.17)):b.dreh((c+s*x,.21,z+.10),[(1e-4,0),(r,0),(r+.02,.03),(r+.02,.41),(r,.44),(r*.62,.44),(r*.55,.40),(r*.30,.40),(r*.26,.46),(1e-4,.47)],'sand',18,achse=(0,-1,0))
    M=b.M;b.M=M@Matrix.Translation((c-1,0,o[2]-FO[2]));laibung(b,FO,.148,'sand');einfassung(b,FO);b.M=M;profil(b,0,T,[(-.15,.0),(-.21,.03),(-.23,.10),(-.15,.14)],'sand',enden=False)
    if b.lod<2:
        b.dreh((c,-.13,hm-.50),[(1e-4,0),(.20,0),(.23,.03),(.19,.055),(.17,.03),(1e-4,.03)],'sand',20,achse=(0,-1,0)) # Rundstein mit Rosette
        for i in range(8):a=i*PI/4;b.kugel((c+.10*math.cos(a),-.165,hm-.50+.10*math.sin(a)),.042,'sand',8,.8)
        b.kugel((c,-.17,hm-.50),.04,'sand',8)
    b.dreh((c,0,hm+.06),[(.11,0),(.11,.05),(.05,.09),(.05,.14),(.13,.22),(.14,.31),(.09,.40),(1e-4,.44)],'sand',14);m=int(T*2)
    for i in range(m):
        x=(i+.5)*T/m;t=h(x)
        if o[0]<x<o[1]:b.kasten_koll((x,0,o[2]/2),(T/m,.3,o[2]));b.kasten_koll((x,0,(o[3]+t)/2),(T/m,.3,t-o[3]))
        else:b.kasten_koll((x,0,t/2),(T/m,.3,t))
for T,fa in((4,'rot'),(6,'ocker'),(6,'blau')):
    @teil(f'giebel_schweif_{T}_{fa}','giebel',(T,.45,T/2*STEIG+1.3),dict(stein=T*3,lehm=T),text=f'Schweifgiebel, Putz mit Sandstein, über {T} m; ersetzt den Ortgang',oeffnung=giebelloch(T))
    def _(b,T=T,fa=fa):schweifgiebel(b,T,FARBEN[fa])
# ================================================================ Dachränder an der Grenze
for art in('schindel','schiefer','biber'):
    for va in 'ab':
        @teil(f'dach_{art}_kehle_{va}','dachtraufe',(2,1,1.2),DS[art],text='unterstes Dachfeld ohne Überstand mit Bleikehle, wo zwei Giebelhäuser aneinanderstoßen')
        def _(b,art=art):
            decke(b,art,.13,SL,7,0,G);schalung(b,0,G,.06,SL);sparren(b,.5,.05,SL);sparren(b,1.5,.05,SL);b.balken((0,.10,.05),(2,.10,.05),.18,.16,n=3,krumm=0,enden=(0,0))
            b.balken((0,.005,.20),(2,.005,.20),.03,.24,'kupfer',n=1,krumm=0,enden=(0,0));b.tafel([(0,-.01,.32),(2,-.01,.32),(2,.16,.36),(0,.16,.36)],'kupfer');dkoll(b,0,G,0,SL)
    for sg,se in((1,'l'),(-1,'r')):
        @teil(f'dach_{art}_ortgang_kehle_{se}','dachortgang',(.6,1,1.2),dict(bretter=2,balken=1),text='Ortgang neben der Kehle, ohne Traufüberstand')
        def _(b,art=art,sg=sg):
            b.M=Matrix() if sg>0 else MIR;seiten(b,art,sg,.13,SL,7);b.balken((-.52,.5,.62),(.1,.5,.62),.14,.16,n=2,krumm=0,enden=(1,0));b.balken((-.6,.02,.20),(0,.02,.20),.04,.26,'balken',n=1,krumm=0,enden=(1,0));b.balken((-.52,.12,.06),(.0,.12,.06),.18,.17,n=2,krumm=0,enden=(1,0))
# ================================================================ Gesimse, Ladenfronten, Markisen
@teil('gesims_sand','gesims',(2,.2,.25),dict(stein=2),text='Stockwerksgesims; Ursprung wie Wandfeld auf Höhe der Decke')
def _(b):
    profil(b,0,2,[(-.15,-.13),(-.18,-.11),(-.185,-.03),(-.235,.0),(-.25,.05),(-.25,.09),(-.15,.125)],enden=True)
    if b.lod==0:
        for i in range(12):x=(i+.5)/6;block(b,x-.045,x+.045,-.215,-.17,-.105,-.035,'sand',ohne='ho')
@teil('gesims_holz','gesims',(2,.35,.35),dict(balken=2),text='Balkenköpfe mit geschnitzter Schwelle über dem Erdgeschoss')
def _(b):
    for i in range(4):x=.25+.5*i;b.balken((x,-.10,-.14),(x,-.36,-.14),.15,.17,n=1,krumm=0,enden=(0,1),fase=.25)
    b.balken((0,-.245,.03),(2,-.245,.03),.25,.15,n=5,krumm=0,enden=(1,1));b.balken((0,-.165,-.14),(2,-.165,-.14),.09,.15,'brett',n=3,krumm=0,enden=(1,1),ton=.6)
    if b.lod==0:
        for i in range(16):x=(i+.5)/8;b.dreh((x,-.368,.03),[(1e-4,0),(.047,0),(.040,.012),(.018,.014),(1e-4,.02)],'balken3',10,achse=(0,-1,0)) # Rosettenfries
def kassette(b,x0,x1,z0,z1,y,st):
    b.tafel([(x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1)],st,1);b.tafel([(x1,y+.05,z0),(x0,y+.05,z0),(x0,y+.05,z1),(x1,y+.05,z1)],'brett0',1)
    for x in(x0+.03,x1-.03):b.balken((x,y-.012,z0),(x,y-.012,z1),.065,.03,st,oben=(0,-1,0),n=1,krumm=0,ton=.95)
    for z in(z0+.03,z1-.03):b.balken((x0+.05,y-.012,z),(x1-.05,y-.012,z),.03,.065,st,n=1,krumm=0,ton=1.)
def ladenrahmen(b,st,tuer=False):
    for x in(.105,1.895): # Rauheit einrechnen, sonst sticht der Pfosten durch eine freie Brandwand
        b.balken((x,-.07,0),(x,-.07,2.62),.165,.24,st,oben=(0,-1,0),n=3,krumm=0,enden=(0,0));b.balken((x,-.205,.02),(x,-.205,.30),.17,.04,st,oben=(0,-1,0),n=1,krumm=0,ab=2);b.balken((x,-.205,2.42),(x,-.205,2.56),.17,.05,st,oben=(0,-1,0),n=1,krumm=0,ab=2)
        for d in(-.045,0,.045):b.balken((x+d,-.198,.34),(x+d,-.198,2.38),.022,.022,st,oben=(0,-1,0),n=1,krumm=0,ab=1)
    b.balken((.02,-.04,2.80),(1.98,-.04,2.80),.22,.40,'balken',n=3,krumm=0,enden=(0,0));b.balken((.02,-.175,2.79),(1.98,-.175,2.79),.05,.30,st,n=1,krumm=0,enden=(1,1),ton=.85);profil(b,0,2,[(-.15,2.62),(-.20,2.63),(-.21,2.66),(-.17,2.67)],st);profil(b,0,2,[(-.15,2.93),(-.24,2.94),(-.27,2.98),(-.15,3.0)],st)
    for x in(.25,1.75):b.bogen([Vector((x,-.17-.0*t,2.66)) if 0 else Vector((x+(.10*math.cos(q))*(1 if x<1 else -1),-.204,2.79+.075*math.sin(q))) for q in np.linspace(.6,5.6,12)],.018,.018,'messing',oben=(0,-1,0)) if b.lod==0 else None
for fa in('gruen','rot'):
    @teil(f'laden_fenster_{fa}','wandfeld',(2,.5,3),dict(balken=3,bretter=4,glas=5),text='Ladenfront mit Schaufenster und Auslage; ohne Pfosten, x=0 bis 2',platz=[[.5,.12,.80],[1.0,.12,.80],[1.5,.12,.80]])
    def _(b,st=fa):
        ladenrahmen(b,st);[kassette(b,x,x+.54,.08,.70,-.10,st) for x in(.19,.73,1.27)];b.balken((.18,-.09,.05),(1.82,-.09,.05),.12,.10,st,n=1,krumm=0,enden=(0,0));b.balken((.16,.02,.755),(1.84,.02,.755),.48,.06,'diele',n=2,krumm=0,enden=(0,0));b.balken((.16,-.18,.765),(1.84,-.18,.765),.12,.07,st,n=2,krumm=0)
        for i in range(3):x=.18+i*.5467;fluegel(b,x+.012,x+.5347,.80,2.10,-.11,.05);fluegel(b,x+.012,x+.5347,2.16,2.60,-.11,.05)
        b.balken((.18,-.11,2.13),(1.82,-.11,2.13),.12,.07,st,n=2,krumm=0,enden=(0,0));[b.balken((x,-.11,.76),(x,-.11,2.62),.05,.09,st,oben=(0,-1,0),n=2,krumm=0,enden=(0,0)) for x in(.7267,1.2733)];b.kasten_koll((1,0,1.5),(2,.3,3))
    @teil(f'laden_theke_{fa}','wandfeld',(2,1.1,3),dict(balken=3,bretter=6,eisen=1),text='offener Verkaufsladen: Klappe unten als Theke, oben als Dach; x=0 bis 2',platz=[[.5,-.42,1.02],[1.0,-.42,1.02],[1.5,-.42,1.02]])
    def _(b,st=fa):
        ladenrahmen(b,st);[kassette(b,x,x+.54,.08,.90,-.10,st) for x in(.19,.73,1.27)];b.balken((.18,-.09,.05),(1.82,-.09,.05),.12,.10,st,n=1,krumm=0,enden=(0,0))
        b.balken((.16,.10,.96),(1.84,.10,.96),.46,.07,'diele',n=2,krumm=0);b.balken((.18,.0,2.55),(1.82,.0,2.55),.12,.14,st,n=2,krumm=0,enden=(0,0))
        for i in range(3):b.balken((.18,-.22-.19*i,.975+b.U(-.003,.003)),(1.82,-.22-.19*i,.975),.182,.04,'diele',n=2,krumm=0)
        for i in range(3):q=lambda s:(-.20-s*.86,2.50+s*.24);y0,z0=q(.2*i+.02);y1,z1=q(.2*i+.2);n=(0,-.24,.86);b.balken((.18,(y0+y1)/2,(z0+z1)/2),(1.82,(y0+y1)/2,(z0+z1)/2),.185,.035,st,oben=(0,.27,.96),n=2,krumm=0)
        for x in(.34,1.66):b.balken((x,-.14,2.49),(x,-.72,2.63),.05,.05,'balken',n=1,krumm=0);b.rohr([(x,-.18,1.75),(x,-.68,1.0)],.008,'eisen',5);b.rohr([(x,-.18,1.9),(x,-.62,2.6)],.010,'eisen',5);b.bogen([Vector((x,-.14-.42*t,.55+.38*t**.7)) for t in np.linspace(0,1,6)],.07,.08,oben=(1,0,0))
        b.kasten_koll((1,0,.5),(2,.3,1));b.kasten_koll((1,-.4,.97),(1.7,.6,.08));b.kasten_koll((1,0,2.75),(2,.3,.5));b.kasten_koll((.09,0,1.5),(.18,.3,3));b.kasten_koll((1.91,0,1.5),(.18,.3,3))
    @teil(f'laden_tuer_{fa}','wandfeld',(2,.35,3),dict(balken=4,bretter=3,glas=2),text='Ladentür mit Oberlicht; x=0 bis 2',oeffnung=TO)
    def _(b,st=fa):
        ladenrahmen(b,st)
        for x in(.315,1.685):b.balken((x,-.02,0),(x,-.02,2.62),.27,.12,st,oben=(0,-1,0),n=2,krumm=0,enden=(0,0));kassette(b,x-.12,x+.12,.1,1.0,-.10,st);kassette(b,x-.12,x+.12,1.05,2.2,-.10,st)
        b.balken((.2,-.02,2.25),(1.8,-.02,2.25),.16,.10,st,n=2,krumm=0,enden=(0,0));fluegel(b,.46,.995,2.31,2.60,-.05);fluegel(b,1.005,1.54,2.31,2.60,-.05);laibung(b,TO,.10);b.balken((TO[0],-.075,2.17),(TO[1],-.075,2.17),.05,.09,st,n=1,krumm=0,enden=(0,0));[b.balken((x,-.075,0),(x,-.075,2.2),.07,.05,st,oben=(0,-1,0),n=1,krumm=0,enden=(0,0)) for x in(TO[0]+.01,TO[1]-.01)];b.balken((TO[0],-.04,.02),(TO[1],-.04,.02),.34,.05,'diele',n=2,krumm=0);um_oeff(b,TO,.3,2.)
for fa in('rot','blau'):
    @teil(f'markise_{fa}','markise',(2,1.3,.8),dict(tuch=3,eisen=1,balken=1),text='Tuchdach über dem Laden; Ursprung wie Wandfeld im Erdgeschoss')
    def _(b,st='tuch_'+fa):
        P=lambda x,t:Vector((x,-.20-1.22*t,2.60-.50*t-.055*math.sin(PI*t)*(1-.6*abs(math.cos(PI*x)))));nx,ny=(16,6) if b.lod==0 else(8,3) if b.lod==1 else(2,1);u0=b.r.choice((0,.5,1,1.5))
        for um in(0,1):
            v=[P(2*i/nx,j/ny)-Vector((0,0,.006*um)) for j in range(ny+1) for i in range(nx+1)];l=[(u0+2*i/nx,.01+.235*j/ny) for j in range(ny+1) for i in range(nx+1)];f=[[j*(nx+1)+i,(j+1)*(nx+1)+i,(j+1)*(nx+1)+i+1,j*(nx+1)+i+1] for j in range(ny) for i in range(nx)];f=f if not um else[q[::-1] for q in f];k=1 if not um else .72;b.netz(v,f,[[l[q] for q in w] for w in f],st,(k,k,k))
            n=8 if b.lod<2 else 1
            for i in range(n): # Bogenkante
                a,c=2*i/n,2*(i+1)/n;m=5 if b.lod==0 else 3 if b.lod==1 else 1;y=-1.425-.004*(1 if not um else -1);O_=[(a+(c-a)*q/m,y+.012*math.sin(i+q),2.10-(.13+.07*math.sin(PI*q/m))) for q in range(m+1)];T_=[(c,y,2.105),(a,y,2.105)];Q=O_+T_;w=[(u0+p[0],.02+(2.105-p[2])) for p in Q];o=list(range(len(Q)));o=o if not um else o[::-1];b.netz(Q,[o],[[w[q] for q in o]],st,(.96*k,)*3)
        b.rohr([(0,-1.41,2.095),(2,-1.41,2.095)],.02,'balken0',6)
        for x in(.04,1.96):b.rohr([(x,-.15,1.72),(x,-.75,1.96),(x,-1.41,2.09)],.012,'eisen',5);b.rohr([(x,-.18,2.6),(x,-1.41,2.10)],.011,'eisen',5)
# ================================================================ Erker
EK=[(.13,-.10),(.46,-.92),(1.54,-.92),(1.87,-.10)]
def erkerseite(b,p,q):
    a=math.atan2(q[1]-p[1],q[0]-p[0]);return Matrix.Translation((p[0],p[1],0))@Matrix.Rotation(a,4,'Z'),math.dist(p,q)
@teil('erker_feld','wandfeld',(2,1.1,3),dict(balken=6,bretter=6,glas=5),text='Erkergeschoss, ersetzt ein Wandfeld zwischen Knoten; stapelbar, unten erker_fuss, oben erker_dach')
def _(b):
    for x in(A+.05,E-.05):b.balken((x,0,0),(x,0,2.78),.125,.24,oben=(0,-1,0),n=4,krumm=0,enden=(0,0))
    b.balken((A-.012,0,2.89),(E+.012,0,2.89),.24,.22,n=4,krumm=0,enden=(0,0));b.balken((A-.012,-.02,.0),(E+.012,-.02,.0),.24,.05,'diele',n=2,krumm=0,enden=(0,0))
    I=[(x*.96+.04,y+.05) for x,y in EK];b.tafel([(x,y,.012) for x,y in EK],'diele0');b.tafel([(x,y,2.78) for x,y in EK[::-1]],'brett0');b.tafel([(x,y,2.99) for x,y in EK],'brett0');b.tafel([(x,y,-.02) for x,y in EK[::-1]],'brett0')
    for x,y in EK:b.balken((x,y,-.02),(x,y,3.0),.13,.13,oben=(0,-1,0),n=4,krumm=0,enden=(0,1))
    for p,q in zip(EK,EK[1:]):
        M=b.M;R,L=erkerseite(b,p,q);b.M=M@R;b.balken((0,0,.06),(L,0,.06),.15,.14,n=2,krumm=0,enden=(0,0));b.balken((0,-.02,.95),(L,-.02,.95),.19,.09,n=2,krumm=0,enden=(0,0));b.balken((0,0,2.32),(L,0,2.32),.14,.12,n=2,krumm=0,enden=(0,0));b.balken((0,-.01,2.92),(L,-.01,2.92),.18,.17,n=2,krumm=0,enden=(0,0))
        for z0,z1 in((.12,.92),(2.36,2.86)):
            b.tafel([(0,-.035,z0),(L,-.035,z0),(L,-.035,z1),(0,-.035,z1)],'brett1',1,(.85,.8,.72));b.tafel([(L,.035,z0),(0,.035,z0),(0,.035,z1),(L,.035,z1)],'brett0',1)
            if b.lod<2: # geschnitzte Füllungen
                n=max(1,round(L/.55));w=(L-.12)/n
                for i in range(n):
                    x=.06+w*(i+.5);h=(z0+z1)/2;r=min(w,z1-z0)*.40
                    if z0<1:
                        for q in range(8):d=Vector((math.cos(q*PI/4),0,math.sin(q*PI/4)));m_=Vector((x,-.045,h));b.balken(m_+d*.045,m_+d*r*.95,.028,.03,'balken',oben=(0,-1,0),n=1,krumm=0,fase=.3,keil=-1.2) # Fächerrosette
                        b.dreh((x,-.045,h),[(1e-4,0),(.055,0),(.045,.03),(1e-4,.045)],'balken2',12,achse=(0,-1,0));b.dreh((x,-.035,h),[(r*1.02,0),(r*1.03,.02),(r*1.12,.02),(r*1.14,0)],'balken2',20,achse=(0,-1,0))
                    else:b.bogen([Vector((x+r*1.05*math.cos(t),-.05,z0+.08+r*1.3*math.sin(t))) for t in np.linspace(0,PI,9)],.045,.035,'balken',oben=(0,-1,0))
        m=2 if L>1 else 1
        for i in range(m):fluegel(b,.06+(L-.12)*i/m+.004,.06+(L-.12)*(i+1)/m-.004,1.0,2.26,0)
        b.M=M
    b.kasten_koll((1,-.92,1.5),(1.2,.12,3));b.kasten_koll((1,-.5,-.05),(1.5,.85,.1));b.kasten_koll((1,0,2.89),(1.7,.24,.22))
    for s,x in((1,.29),(-1,1.71)):b.kasten_koll((x,-.51,1.5),(.88,.12,3),-s*68)
def ring_(k,z,off=0):return [((x-1)*k*(1+off)+1,min(-.10,(y+.10)*k*(1+off)-.10),z) for x,y in EK]
def lagen(b,L,stoff,tonfn):
    """Geschichteter Körper aus Erkergrundrissen: L Liste (Maß, z)."""
    for i,((k0,z0),(k1,z1)) in enumerate(zip(L,L[1:])):
        P,Q=ring_(k0,z0),ring_(k1,z1)
        for j in range(3):v=[P[j],P[j+1],Q[j+1],Q[j]];v=[Vector(q) for q in v];(v[1]-v[0]).length>1e-3 and b.tafel(v,stoff,0,tonfn(i),b.r.random()*3)
@teil('erker_fuss','erker',(1.8,.95,1.1),dict(balken=3),text='geschnitzter Träger unter dem Erker, reicht 1,05 m unter die Decke')
def _(b):
    lagen(b,[(.10,-1.05),(.16,-1.0),(.20,-.90),(.18,-.88),(.42,-.62),(.44,-.55),(.40,-.53),(.70,-.30),(.74,-.23),(.70,-.21),(.98,-.08),(1.05,-.02),(1.05,.02)] if b.lod<2 else [(.1,-1.05),(.42,-.6),(.72,-.28),(1.05,0)],'balken2',lambda i:(.95-.10*(i%3),)*3)
    b.tafel(ring_(1.05,.02)[::1],'brett0')
@teil('erker_dach','erker',(2.1,1.2,1.2),dict(kupfer=3,balken=1),text='Kupferhaube auf dem obersten Erkergeschoss')
def _(b):
    lagen(b,[(1.04,-.02),(1.12,.02),(1.14,.08),(1.10,.10)],'balken1',lambda i:(.9,)*3);b.tafel(ring_(1.1,.05)[::-1],'brett0')
    n=7 if b.lod<2 else 3;pr=[(1.15*(1-t)**.75+.02+.10*math.sin(PI*t)*(1-t),.10+1.0*t**1.25) for t in np.linspace(0,1,n)];lagen(b,pr,'kupfer',lambda i:(1.,)*3)
    if b.lod<2:
        for j in range(4):b.rohr([Vector(ring_(k,z)[j])+Vector((0,-.01,.008)) for k,z in pr],.018,'kupfer',6)
        for j,t in((1,.33),(1,.67)):b.rohr([Vector(ring_(k,z)[1]).lerp(Vector(ring_(k,z)[2]),t)+Vector((0,-.01,.006)) for k,z in pr],.012,'kupfer',5)
    b.dreh((1,-.16,1.05),[(.06,0),(.03,.06),(.07,.13),(.02,.22),(1e-4,.42)],'kupfer',10)
# ================================================================ Arkade
@teil('arkade_feld','wandfeld',(2,.5,3),dict(stein=8,ziegel=4),text='Laubengang zur Straße: halber Pfeiler links und rechts, Rundbogen 1,5 m; dahinter ein Feld Tiefe frei lassen')
def _(b):
    r=.74;zs=1.72;bo=lambda x:zs+math.sqrt(max(0,r*r-(x-1)**2)) if abs(x-1)<r else 0;ya,yb=-.15,.27
    wand(b,.0,2,zs,S,ya,-1,'ziegel',(1,1,1),unten=lambda x:max(zs,bo(x)));wand(b,.0,2,zs,S,yb,1,'putz',(1,1,1),unten=lambda x:max(zs,bo(x)));b.tafel([(0,ya,S),(2,ya,S),(2,yb,S),(0,yb,S)],'fels')
    n=(16,8,5)[b.lod]
    for i in range(n):p,q=(1+r*math.cos(PI*i/n),zs+r*math.sin(PI*i/n)),(1+r*math.cos(PI*(i+1)/n),zs+r*math.sin(PI*(i+1)/n));b.tafel([(p[0],ya,p[1]),(p[0],yb,p[1]),(q[0],yb,q[1]),(q[0],ya,q[1])],'sand',0,(.85,)*3)
    for s in(0,1):
        x=.125 if not s else 1.875
        if b.lod==2:block(b,x-.125,x+.125,ya-.02,yb,0,zs,'sand',ohne='ou'+('l' if not s else 'r'));continue
        for i in range(5):quader(b,x,(ya+yb)/2,.12+.172+(zs-.24)/5*i-.02,.27,yb-ya+.03,(zs-.24)/5-.006,ohne=())
        quader(b,x,(ya+yb)/2,.07,.34,yb-ya+.13,.14,ohne=());quader(b,x,(ya+yb)/2,zs-.055,.34,yb-ya+.13,.12,ohne=())
    if b.lod<2:
        for i in range(11):t=PI*(i+.5)/11;M=b.M;b.M=M@Matrix.Translation((1+(r+.10)*math.cos(t),ya+.03,zs+(r+.10)*math.sin(t)))@Matrix.Rotation(PI/2-t,4,'Y');b.stein((0,0,0),(.225,.13,.23 if i!=5 else .34),rund=.04,n=2,stoff='sand',ohne=('+y',),ton=b.U(.88,1.08),beule=.03);b.M=M
    for x in(.125,1.875):b.kasten_koll((x,.06,S/2),(.25,.42,S))
    b.kasten_koll((1,.06,2.75),(2,.42,.5))
# ================================================================ Kaimauer: Ursprung an der Kante, Wasser liegt bei -y, Oberkante z=0, Wasserspiegel um z=-1,5
KT=3.4
def kaistoff(z):return ('tang',.95) if z<-1.75 else ('tang',1.15) if z<-1.05 else ('felsmoos',.85) if z<-.75 else ('fels',.95)
def kaiwand(b,x0,x1,zu=-KT,y=0.):
    if b.lod==2:
        for u,o,s,t in((zu,-1.05,'tang',1.),(-1.05,-.24,'fels',.9)):
            if o>u:b.netz([(x0,y-.05*-u-.08,u),(x1,y-.05*-u-.08,u),(x1,y-.05*-o-.06,o),(x0,y-.05*-o-.06,o)],[[0,1,2,3]],[[(x0,.01+(.23 if s=='tang' else .47)),(x1,.01+(.23 if s=='tang' else .47)),(x1,.01),(x0,.01)]],s,(t*.9,)*3)
        return
    b.tafel([(x0,y+.12,zu),(x1,y+.12,zu),(x1,y+.12,-.1),(x0,y+.12,-.1)],'fels',0,(.18,.17,.15));z=-.24
    while z>zu+.02:
        h=b.U(.34,.50);h=z-zu if z-zu-h<.25 else h;x=x0;m=z-h/2;st,t=kaistoff(m)
        while x<x1-.01:
            w=b.U(.55,1.05);w=x1-x if x1-x-w<.45 else w;b.stein((x+w/2,y+.10-.05*-m+b.U(-.02,.015),m),(w-.018,.36,h-.018),rund=.10,n=4,stoff=st,ohne=('+y',),ton=t*b.U(.8,1.1),beule=.09);x+=w
        z-=h
def kaikante(b,x0,x1,y=0.):
    x=x0
    while x<x1-.01:w=b.U(.8,1.15);w=x1-x if x1-x-w<.6 else w;b.stein((x+w/2,y+.21,-.12),(w-.012,.66,.25),rund=.07,n=4,stoff='sand',ton=b.U(.66,.86),beule=.04);x+=w
def kaikoll(b,x0,x1):b.kasten_koll(((x0+x1)/2,.22,-KT/2),(x1-x0,.6,KT))
@teil('kai_feld','hafen',(2,.7,3.4),dict(stein=14),text='Kaimauer 2 m; Oberkante z=0 bündig zum Platz, Wasser bei -y, Wasserspiegel etwa z=-1,5')
def _(b):kaiwand(b,0,2);kaikante(b,0,2);kaikoll(b,0,2)
@teil('kai_feld_ring','hafen',(2,.8,3.4),dict(stein=14,eisen=2,balken=2),text='Kaimauer mit Reibhölzern und Festmacherring')
def _(b):
    kaiwand(b,0,2);kaikante(b,0,2);kaikoll(b,0,2)
    for x in(.35,1.65):
        for u,o,st,t in((-2.9,-1.1,'moos',.45),(-1.1,-.06,'balken',.75)):b.balken((x,-.10-.05*-u-.02,u),(x,-.10-.05*-o-.02,o),.24,.22,st,oben=(0,-1,0),n=4,krumm=0,ton=t)
        for z in(-.5,-1.6):b.kugel((x,-.24-.05*-z,z),.035,'eisen',8,ab=1)
    b.kugel((1,-.16,-.62),.06,'eisen',8);b.rohr([(1+.16*math.sin(t),-.20-.03*math.sin(t*.5),-.78+.16*math.cos(t)) for t in np.linspace(0,2*PI,19)],.022,'eisen',7)
@teil('kai_feld_leiter','hafen',(2,.8,3.4),dict(stein=14,eisen=4),text='Kaimauer mit eiserner Steigleiter')
def _(b):
    kaiwand(b,0,2);kaikante(b,0,2);kaikoll(b,0,2)
    for x in(.78,1.22):b.rohr([(x,.30,.02),(x,.28,.34),(x,.10,.55),(x,-.18,.50),(x,-.27,.2),(x,-.27,-.6),(x,-.35,-2.6)],.022,'eisen',7)
    for i in range(9):z=.05-.29*i;b.rohr([(.78,-.27-.04*max(0,-z-.6),z),(1.22,-.27-.04*max(0,-z-.6),z)],.016,'eisen',6)
@teil('kai_ecke','hafen',(.9,.9,3.4),dict(stein=8),text='Außenecke der Kaimauer, Wasser bei -y und -x; Ursprung am Rasterpunkt')
def _(b):
    if b.lod==2:
        for u,o,s in((-KT,-1.05,'tang'),(-1.05,-.24,'fels')):d,e=.05*-u+.12,.05*-o+.10;b.netz([(.4,-d,u),(-d,-d,u),(-d,.4,u),(.4,-e,o),(-e,-e,o),(-e,.4,o)],[[1,0,3,4],[2,1,4,5]],[[(0,.22),(.5,.22),(.5,.01),(0,.01)]]*2,s,(.9,)*3)
        block(b,-.14,.5,-.14,.5,-.24,.01,'sand',(.78,)*3,'u');b.kasten_koll((.15,.15,-KT/2),(.6,.6,KT));return
    z=-.24;i=0
    while z>-KT+.02:h=min(.45,z+KT);m=z-h/2;st,t=kaistoff(m);d=.05*-m;a,c=(.98,.62) if i%2 else(.62,.98);b.stein((a/2-.12-d,c/2-.12-d,m),(a,c,h-.016),rund=.09,n=4,stoff=st,ton=t*b.U(.85,1.1),beule=.07);z-=h;i+=1
    b.stein((.18,.18,-.115),(.74,.74,.26),rund=.08,n=4,stoff='sand',ton=.8,beule=.04);b.kasten_koll((.15,.15,-KT/2),(.6,.6,KT))
@teil('kai_treppe','hafen',(4,2,3.4),dict(stein=30),text='Wassertreppe im Kai: 4 m lang, 2 m tief ins Land; neun Stufen von z=0 (x=0) bis z=-1,8 (x=4). Boden darüber aussparen')
def _(b):
    n=9
    for i in range(n):
        z=-.2*(i+1);x0=.0+.37*i;x1=x0+.37 if i<n-1 else 4.;st,t=('sand',.72) if z>-.9 else ('felsmoos',.8) if z>-1.3 else('tang',1.05)
        if b.lod==2:block(b,x0,x1,.0,1.75,z-.2 if i<n-1 else -KT,z,st,(t,)*3,'hu'+'l')
        else:
            q=0
            while q<1.74:w=b.U(.55,.85);w=1.75-q if 1.75-q-w<.4 else w;b.stein(((x0+x1)/2+.01,q+w/2,z-.14),(x1-x0+.04,w-.01,.28),rund=.05,n=3 if i<n-1 else 4,stoff=st,ton=t*b.U(.85,1.08),beule=.04);q+=w
        b.kasten_koll(((x0+x1)/2,.9,(z-KT)/2),(x1-x0,1.8,z+KT))
    M=b.M;tie=lambda x:min(1.8,.2+x/.37*.2) # Stirnseite unter den Stufen zum Wasser
    if b.lod==2:wand(b,0,4,-KT,0,-.02,-1,'fels',(.6,.62,.5),oben=lambda x:-tie(x)-.1)
    else:
        z=-.36
        while z>-KT+.02:
            h=min(.42,z+KT);x=max(0,((-z-.2)/.2-1)*.37+.3) if z>-1.95 else 0;x=0 if z<=-1.95 else x;x_=0
            ende=min(4,max(.45,((-z)/.2-1)*.37+.0)) if z>-1.98 else 4;st,t=kaistoff(z-h/2)
            while x_<ende-.01:w=b.U(.55,.95);w=ende-x_ if ende-x_-w<.4 else w;b.stein((x_+w/2,.10-.02*-z,z-h/2),(w-.015,.34,h-.015),rund=.10,n=3,stoff=st,ohne=('+y',),ton=t*b.U(.8,1.1),beule=.08);x_+=w
            z-=h
        b.tafel([(0,.14,-KT),(4,.14,-KT),(4,.14,-1.9),(0,.14,-.2)],'fels',0,(.2,.2,.17))
    b.M=M@Matrix.Translation((0,1.9,0));kaiwand(b,0,4,-2.2);kaikante(b,0,4);b.M=M@Matrix.Translation((4.1,2.0,0))@Matrix.Rotation(-PI/2,4,'Z');kaiwand(b,0,2.,-2.6);kaikante(b,0,2.1);b.M=M
    b.kasten_koll((2,2.1,-KT/2),(4,.6,KT));b.kasten_koll((4.3,1.0,-KT/2),(.6,2,KT))
@teil('kai_poller','hafen',(.5,.5,.8),dict(stein=2),text='Steinpoller mit Tauspuren')
def _(b):b.dreh((0,0,-.05),[(.25,0),(.25,.08),(.19,.13),(.165,.40),(.155,.52),(.21,.62),(.225,.70),(.19,.78),(1e-4,.81)],'sand',16,(.72,.72,.72));[b.rohr([(.185*math.cos(t),.185*math.sin(t),z+.03*t/6.28) for t in np.linspace(0,2*PI,13)],.025,'korb',6,ab=2) for z in(.26,.32,.38)];b.kasten_koll((0,0,.38),(.4,.4,.76))
# ================================================================ Kran
@teil('kran_fuss','hafen',(3.6,3.6,6.6),dict(stein=16,balken=6),text='steht fest am Kai: Steinsockel, Kaiserstiel mit Streben; Drehpunkt des Oberteils = Ursprung')
def _(b):
    for z,r,h in((0,1.72,.32),(.30,1.55,.32)):
        n=12
        for i in range(n):a=(i+.5*(z>0))/n*2*PI;M=b.M;b.M=M@Matrix.Rotation(a,4,'Z');b.stein((r-.32,0,z+h/2),(.70,2*r*math.tan(PI/n)*.97,h),rund=.06,n=3,moos=.3,beule=.05);b.M=M
    b.dreh((0,0,.50),[(1.35,0),(1.3,.10),(1e-4,.11)],'fels',12);b.balken((0,0,.4),(0,0,6.6),.46,.46,oben=(0,-1,0),n=8,krumm=0,fase=.22)
    for i in range(4):a=i*PI/2+PI/4;d=Vector((math.cos(a),math.sin(a),0));b.balken(d*1.28+O*.62,d*.18+O*2.5,.20,.22,oben=(-d.y,d.x,0),n=3,krumm=0);b.balken(d*.1+O*.72,d*1.45+O*.72,.24,.20,n=2,krumm=0)
    for z in(2.45,5.6):b.dreh((0,0,z),[(.33,0),(.345,.01),(.345,.10),(.33,.11)],'eisen',12)
    b.kasten_koll((0,0,.31),(3.0,3.0,.62));b.kasten_koll((0,0,3.5),(.46,.46,6))
@teil('kran_oben','hafen',(3.4,10,8.4),dict(balken=26,bretter=30,eisen=5),text='drehbares Oberteil: Tretrad, Ausleger nach -y (7 m Ausladung), Schindelhaube, Seil mit Haken',beweglich='dreh_z')
def _(b):
    zb=2.75;zt=5.4
    for s in(-1,1): # zwei Rahmen links und rechts des Stiels
        x=s*.62;b.balken((x,2.9,zb),(x,-1.0,zb),.22,.26,n=6,krumm=0);b.balken((x,2.9,zt),(x,-1.0,zt),.20,.24,n=6,krumm=0)
        for y in(2.72,.42,-.80):b.balken((x,y,zb),(x,y,zt),.20,.20,oben=(0,-1,0),n=4,krumm=0)
        b.balken((x,.42,zb+.1),(x,2.62,zt-.1),.12,.16,oben=(1,0,0),n=3,krumm=0,ab=2)
        b.balken((x*.9,-.55,zb+.05),(x*.32,-6.9,8.0),.20,.26,oben=(0,.6,.8),n=9,krumm=0);b.balken((x,2.75,zt),(x*.35,-6.2,7.62),.10,.13,n=7,krumm=0);b.balken((x*.95,-.8,zt),(x*.62,-3.6,5.42),.13,.15,n=3,krumm=0)
    for y,z in((-.8,zb),(2.72,zb),(-.8,zt),(2.72,zt),(.42,zt)):b.balken((-.80,y,z+.22),(.80,y,z+.22),.18,.18,n=2,krumm=0)
    for t in(.25,.5,.75):y=-.55-6.35*t;z=zb+.05+5.2*t;b.balken((-.66*(1-.6*t),y,z),(.66*(1-.6*t),y,z),.12,.12,n=1,krumm=0)
    # Tretrad quer zum Rahmen, begehbar
    R=1.28;cy,cz=1.62,zb+1.42
    for x in(-.44,.44):
        m=16 if b.lod<2 else 8
        for i in range(m):a,c=2*PI*i/m-.01,2*PI*(i+1)/m+.01;b.balken((x,cy+R*math.cos(a),cz+R*math.sin(a)),(x,cy+R*math.cos(c),cz+R*math.sin(c)),.06,.20,'balken',oben=(0,math.cos((a+c)/2),math.sin((a+c)/2)),n=1,krumm=0,enden=(0,0))
        for i in range(4):a=i*PI/4+.2;d=Vector((0,math.cos(a),math.sin(a)))*R;c=Vector((x*1.02,cy,cz));b.balken(c-d,c+d,.05,.11,'balken',oben=(0,-math.sin(a),math.cos(a)),n=2,krumm=0)
    n=28 if b.lod==0 else 14 if b.lod==1 else 8
    for i in range(n):a=2*PI*i/n;b.balken((-.42,cy+(R-.05)*math.cos(a),cz+(R-.05)*math.sin(a)),(.42,cy+(R-.05)*math.cos(a),cz+(R-.05)*math.sin(a)),2*PI*R/n-.02,.03,'brett',oben=(0,math.cos(a),math.sin(a)),n=1,krumm=0,ton=b.U(.8,1.1))
    b.dreh((-.95,cy,cz),[(1e-4,0),(.13,0),(.13,1.9),(1e-4,1.9)],'balken2',12,achse=(1,0,0));b.dreh((.50,cy,cz),[(.14,0),(.165,.01),(.165,.24),(.14,.25)],'korb',14,achse=(1,0,0))
    # Haube
    zf=zt+1.75;L=math.hypot(1.25,zf-zt-.3)
    for s in(-1,1):
        PF=lambda y,q,h,s=s:Vector((s*(1.25-q*1.25/L)+s*h*(zf-zt-.3)/L,(y if s>0 else 2.3-y)+.0,zt+.3+q*(zf-zt-.3)/L+h*1.25/L));decke(b,'schindel',-.18,L,8,-.95,3.25,0,0,PF=PF,hb=.03);v=[PF(-.95,-.15,.02),PF(3.25,-.15,.02),PF(3.25,L,.02),PF(-.95,L,.02)];b.tafel(v,'brett0',0,(.5,.46,.4));b.tafel([q-Vector((s*.012,0,.012)) for q in v[::-1]],'brett0',0,(.8,.75,.68))
    b.balken((0,-1.0,zf+.09),(0,3.3,zf+.09),.26,.06,'moos',n=5,krumm=0)
    for y,u in((-.92,0),(3.2,1)):
        v=[(-1.22,y,zt+.3),(1.22,y,zt+.3),(0,y,zf)];b.tafel(v,'brett1',0,(.8,.75,.68));b.tafel([(p[0],p[1]+.02,p[2]) for p in v[::-1]],'brett1',0,(.6,.56,.5));[b.balken((s*1.32,y-(.03 if not u else -.05),zt+.16),(0,y-(.03 if not u else -.05),zf+.06),.045,.17,'balken',oben=(0,0,1),n=2,krumm=0) for s in(-1,1)]
    # Rollen und Seil
    for y,z in((-6.75,8.02),(-.75,zt+.42)):b.dreh((-.05,y,z),[(.03,0),(.22,0),(.18,.03),(.18,.07),(.22,.10),(.03,.10)],'balken0',18,achse=(1,0,0));[b.balken((s*.09,y,z-.3),(s*.09,y,z+.12),.14,.02,'eisen',oben=(1,0,0),n=1,krumm=0,ab=2) for s in(-1,1)]
    b.rohr([(.0,cy-.16,cz+.1),(0,-.75,zt+.64),(0,-6.75,8.23)],.022,'korb',6);b.rohr([(0,-6.96,8.0),(.02,-6.95,5.2),(0,-6.96,2.35)],.022,'korb',6);b.kugel((0,-6.96,2.28),.09,'eisen',10,1.3);b.rohr([(0,-6.96+.15*math.sin(a),2.02+.15*math.cos(a)) for a in np.linspace(0,4.5,12)],lambda q:.028*(1-.5*q),'eisen',7)
    b.kasten_koll((0,1.0,4.1),(1.6,4.0,2.9));b.koll.append(dict(mitte=[0,-3.7,5.4],mass=[.9,8.2,.35],dreh=0,neigung=-39.3,art='fest'))
# ================================================================ Hafenkram
@teil('reusen','kleinteil',(1.6,1.0,1.0),dict(bretter=1,tuch=2),text='gestapelte Reusen aus Weide mit Netz')
def _(b):
    for x,y,z,w in((-.42,0,0,4),(.42,.05,0,-6),(.02,.0,.42,3)):
        M=b.M;b.M=M@Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(w),4,'Z')
        for yy in(-.36,0,.36):b.rohr([(.36*math.cos(t),yy,.40*math.sin(t)+.02) for t in np.linspace(0,PI,9)],.016,'korb',5)
        for i in range(9 if b.lod==0 else 5):t=PI*(i+.0)/(8 if b.lod==0 else 4);b.rohr([(.36*math.cos(t),-.40,.40*math.sin(t)+.03),(.36*math.cos(t),.40,.40*math.sin(t)+.03)],.010,'korb',4)
        for s in(-.3,0,.3):b.balken((s,-.40,.015),(s,.40,.015),.09,.022,'brett',n=1,krumm=0)
        if b.lod<2:
            for i in range(10):t=PI*(i+.5)/10;b.rohr([(.355*math.cos(t+.12*q),-.38+.19*q,.395*math.sin(max(0,min(PI,t+.12*q)))+.03) for q in range(5)],.004,'korb',3,ab=1)
        b.M=M
    b.kasten_koll((0,0,.42),(1.5,.8,.84))
@teil('fischkisten','kleinteil',(1.5,.8,.6),dict(bretter=4),text='flache Kisten mit Fang auf Eis und Tang')
def _(b):
    for x,y,z,w,fi in((-.38,0,0,3,0),(.40,.03,0,-5,1),(-.36,.02,.21,7,1)):
        M=b.M;b.M=M@Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(w),4,'Z')
        for s in(-1,1):b.balken((-.34,s*.25,.10),(.34,s*.25,.10),.022,.19,'brett',n=1,krumm=0);b.balken((s*.34,-.25,.10),(s*.34,.25,.10),.022,.19,'brett',n=1,krumm=0);b.balken((s*.30,-.27,.0),(s*.30,-.27,.2),.05,.02,'balken',oben=(0,-1,0),n=1,krumm=0,ab=2)
        b.tafel([(-.33,-.24,.02),(.33,-.24,.02),(.33,.24,.02),(-.33,.24,.02)],'brett0')
        if fi:
            b.tafel([(-.32,-.23,.11),(.32,-.23,.11),(.32,.23,.11),(-.32,.23,.11)],'wolle',0,(1.1,1.15,1.2))
            for i in range(9 if b.lod<2 else 3):
                fx=-.24+.06*i*(1 if b.lod<2 else 3);fw=b.U(-.18,.18);q=Matrix.Translation((fx,b.U(-.02,.02),.135))@Matrix.Rotation(fw,4,'Z');b.rohr([q@Vector((0,-.18+.36*t,.012*math.sin(t*3))) for t in np.linspace(0,1,8)],lambda t:.004+.026*math.sin(PI*min(1,t*1.12))**.8*(1-.55*t),'messing',7,(.75,.98,1.45));b.netz([q@Vector(p) for p in((0,.15,.01),(-.035,.215,.012),(.035,.215,.012))],[[0,2,1]],[[(0,.02),(.03,.06),(.05,.02)]],'leder',(.8,.9,1.1))
        b.M=M
    b.kasten_koll((0,0,.2),(1.5,.6,.4))
@teil('anker','kleinteil',(1.3,.5,1.9),dict(eisen=6),text='alter Stockanker, an eine Wand gelehnt; Rückseite +y')
def _(b):
    P=lambda x,z:Vector((x,-.42+.36*z/1.8,z+.04));b.rohr([P(0,.12),P(0,1.0),P(0,1.72)],lambda q:.05-.012*q,'eisen',8);b.rohr([P(.62*math.sin(t),.50-.42*math.cos(t)) for t in np.linspace(-1.25,1.25,15)],lambda q:.045-.02*abs(q-.5),'eisen',8);b.balken(P(-.52,1.50),P(.52,1.50),.10,.11,n=3,krumm=0)
    for s in(-1,1):b.netz([P(s*.59,.37),P(s*.50,.60),P(s*.72,.52)],[[0,1,2] if s>0 else[0,2,1],[2,1,0] if s>0 else[1,2,0]],[[(0,.02),(.1,.1),(.2,.02)]]*2,'eisen')
    b.rohr([P(.10*math.sin(t),1.82+.10*math.cos(t)) for t in np.linspace(0,2*PI,13)],.018,'eisen',6);b.kasten_koll((0,-.24,.9),(1.1,.4,1.8))
@teil('laternenpfahl','kleinteil',(.9,.5,3.4),dict(balken=1,eisen=2,glas=1),text='Straßenlaterne; Licht bei (0,55, 0, 2,72)')
def _(b):
    import kleinteile
    b.stein((0,0,.10),(.46,.46,.36),rund=.12,n=3,stoff='sand',ton=.8,beule=.05);b.balken((0,0,.2),(0,0,3.25),.17,.17,oben=(0,-1,0),n=5,krumm=.02,fase=.22);b.kugel((0,0,3.33),.10,'balken1',10);b.balken((-.18,0,3.02),(.72,0,3.02),.09,.10,n=3,krumm=0);b.bogen([Vector((.08+.40*t,0,2.58+.38*t**.6)) for t in np.linspace(0,1,7)],.07,.07,oben=(0,-1,0));b.rohr([(.55,0,2.98),(.55,0,2.90)],.008,'eisen',5);kleinteile.laterne(b,.55,0,2.60);b.kasten_koll((0,0,1.7),(.24,.24,3.3))
@teil('waescheleine','kleinteil',(6,.1,1.2),dict(tuch=3),text='quer über die Gasse, 6 m; Ursprung linkes Seilende')
def _(b):
    se=lambda x:-.55*(1-((x-3)/3)**2);b.rohr([(x,0,se(x)) for x in np.linspace(0,6,17)],.008,'korb',5);x=.55
    while x<5.1:
        w=b.U(.45,.85);h=b.U(.55,1.0);st='leinen';to=b.r.choice(((1.45,1.42,1.35),(1.4,1.38,1.3),(1.3,.80,.60),(.70,.95,1.20),(1.3,1.1,.75)));ph=b.U(0,6);n=(8,8) if b.lod==0 else(4,3) if b.lod==1 else(1,1);v=[];l=[]
        for j in range(n[1]+1):
            for i in range(n[0]+1):a,c=i/n[0],j/n[1];v.append((x+w*a+.03*math.sin(ph+a*5)*c,.10*math.sin(ph+a*7)*c+.05*c,se(x+w*a)-h*c*(1+.04*math.sin(a*9+ph))));l.append((a*w,.02+c*min(h,.46)))
        k=n[0]+1;f=[[j*k+i,(j+1)*k+i,(j+1)*k+i+1,j*k+i+1] for j in range(n[1]) for i in range(n[0])];b.netz(v,f,[[l[q] for q in w_] for w_ in f],st,to);x+=w+b.U(.08,.4)
# ================================================================ Straße und Platz: Oberkante z=0, unten 0,3 m tief
def belag(b,B,T,stoff,rinne=False,x0=0,y0=0,schuerze=True):
    """Belag, dessen Muster an der 4-m-Kachel bzw. am 2-m-Feld weiterläuft."""
    n=(12,5,1)[b.lod];nx,ny=int(n*B/2),int(n*T/2);w=lambda x,y:.010*nn(math.cos(x*PI/2)*1.6,math.sin(x*PI/2)*1.6,math.cos(y*PI)*1.3)+.008*nn(math.cos(x*PI)*2,math.sin(y*PI)*2,math.sin(x*PI)*2)
    if b.lod==2:w=lambda x,y:0
    ri=(lambda y:-.055*max(0,1-abs(y-1)/.24)**.7) if rinne else(lambda y:0);ys=[T*j/ny for j in range(ny+1)] if not rinne else sorted({*[T*j/ny for j in range(ny+1)],.76,.88,1.,1.12,1.24});v=[];f=[];uv=[]
    for j in range(len(ys)-1):
        k=math.floor(ys[j]/2+1e-6)
        for i in range(nx):
            X_=[(B*i/nx,ys[j]),(B*(i+1)/nx,ys[j]),(B*(i+1)/nx,ys[j+1]),(B*i/nx,ys[j+1])];o=len(v);v+=[(x0+x,y0+y,w(x,y)+ri(y)) for x,y in X_];f.append([o,o+1,o+2,o+3]);uv.append([(x,2-(y-2*k)) for x,y in X_])
    b.netz(v,f,uv,stoff);b.kasten_koll((x0+B/2,y0+T/2,-.15),(B,T,.3))
    if schuerze:
        for p,q in(((0,0),(B,0)),((B,0),(B,T)),((B,T),(0,T)),((0,T),(0,0))):b.tafel([(x0+p[0],y0+p[1],-.3),(x0+q[0],y0+q[1],-.3),(x0+q[0],y0+q[1],0.),(x0+p[0],y0+p[1],0.)],'fels',0,(.7,.68,.62))
@teil('platz_kopf','boden',(4,4,.3),dict(stein=12),text='Kopfsteinpflaster in Segmentbögen, 4 × 4 m, reiht sich ohne sichtbaren Stoß')
def _(b):belag(b,4,4,'kopf')
@teil('platz_kopf_klein','boden',(2,2,.3),dict(stein=3),text='Kopfsteinpflaster 2 × 2 m für Ränder')
def _(b):belag(b,2,2,'kopf')
@teil('platz_platten','boden',(4,2,.3),dict(stein=6),text='Steinplatten 4 × 2 m, für Kai, Marktmitte und Gehwege')
def _(b):belag(b,4,2,'platten')
@teil('platz_rinne','boden',(4,2,.3),dict(stein=6),text='Kopfsteinpflaster mit Wasserrinne längs x in der Mitte')
def _(b):
    belag(b,4,2,'kopf',True);x=0
    while x<3.99 and b.lod<2:w=b.U(.36,.6);w=4-x if 4-x-w<.3 else w;b.stein((x+w/2,1,-.085),(w-.01,.30,.10),rund=.06,n=2,stoff='sand',ton=b.U(.55,.75),beule=.05,ohne=('-z',));x+=w
def stufe(b,x0,x1,y,z,t=.42,h=.15):
    x=x0
    while x<x1-.01:
        w=b.U(.75,1.15);w=x1-x if x1-x-w<.55 else w
        if b.lod==2:w=x1-x;block(b,x,x1,y-t,y+.05,z-h-.1,z,'sand',(.80,)*3,'hu')
        else:b.stein((x+w/2,y-t/2+.02,z-(h+.12)/2),(w-.010,t+.06,h+.12),rund=.055,n=4,stoff='sand',ton=b.U(.70,.92),beule=.035)
        x+=w
@teil('platz_stufen','aussentreppe',(2,1.26,.45),dict(stein=8),text='drei breite Stufen; Ursprung an der oberen Kante z=0, steigen von -y her an, unten z=-0,45')
def _(b):
    for i in range(3):stufe(b,0,2,-.42*i,-.15*i);b.kasten_koll((1,-.42*i-.21,-.15*i-.3),(2,.42,.6))
@teil('platz_stufen_ecke','aussentreppe',(1.3,1.3,.45),dict(stein=8),text='Außenecke zu platz_stufen; Ursprung an der oberen Ecke, Stufen nach -x und -y')
def _(b):
    for i in range(3):
        a=.42*(i+1);z=-.15*i
        if b.lod==2:block(b,-a,.05,-a,.05,z-.25,z,'sand',(.8,)*3,'uhr')
        else:
            b.stein((-a+.26,-a+.26,z-.135),(.52,.52,.27),rund=.06,n=4,stoff='sand',ton=b.U(.72,.9),beule=.03);l=a-.52+.0
            if l>.05:b.stein((-l/2,-a+.23,z-.135),(l-.008,.48,.27),rund=.05,n=3,stoff='sand',ton=b.U(.72,.9),beule=.03);b.stein((-a+.23,-l/2,z-.135),(.48,l-.008,.27),rund=.05,n=3,stoff='sand',ton=b.U(.72,.9),beule=.03)
            if a>.6:b.tafel([(-a+.4,-a+.4,z-.01),(0,-a+.4,z-.01),(0,0,z-.01),(-a+.4,0,z-.01)],'sand',0,(.6,)*3)
        b.kasten_koll((-a/2,-a/2,z-.3),(a,a,.6))
@teil('platz_schwelle','aussentreppe',(2,.5,.4),dict(stein=1),text='ausgetretene Stufe vor der Haustür, Oberkante 5 cm unter dem Boden')
def _(b):
    if b.lod==2:block(b,.2,1.8,-.62,-.15,-.5,-.05,'sand',(.8,)*3,'hu')
    else:b.stein((1,-.38,-.24),(1.6,.52,.38),rund=.07,n=5,stoff='sand',ton=.82,beule=.05)
    b.kasten_koll((1,-.38,-.25),(1.6,.5,.4))
# ================================================================ Brunnen
@teil('brunnen','platz',(6.4,6.4,4.6),dict(stein=40,kupfer=4,eisen=1),text='Marktbrunnen: Achteck mit zwei Stufen, Säule, Schale und springendem Fisch. Wasser: Ring r=0,45 bis 1,95 bei z=0,92 und Scheibe r=0,68 bei z=2,16; vier Strahlen von r=0,85 z=1,55',wasser=[dict(r0=.45,r1=1.95,z=.92),dict(r0=0,r1=.68,z=2.16)])
def _(b):
    n=8;ra=lambda r:r/math.cos(PI/n)
    def ringsum(r,f):
        for i in range(n):M=b.M;b.M=M@Matrix.Rotation(2*PI*i/n,4,'Z')@Matrix.Translation((0,-r,0));f(2*r*math.tan(PI/n),i);b.M=M
    for k,(r,z) in enumerate(((3.1,.16),(2.68,.32))): # Stufen auf Gehrung
        def f(L,i,r=r,z=z):
            q=.60*math.tan(PI/n);m=2
            if b.lod==2:b.netz([(-L/2,0,z-.2),(L/2,0,z-.2),(L/2,0,z),(-L/2,0,z),(L/2-q,.6,z),(-L/2+q,.6,z)],[[0,1,2,3],[3,2,4,5]],[[(0,.2),(L,.2),(L,.02),(0,.02)],[(0,.45),(L,.45),(L-q,.02),(q,.02)]],'sand',(.82,)*3);return
            for j in range(m):
                a,c=-L/2+L*j/m,-L/2+L*(j+1)/m;a2,c2=a+(q if j==0 else 0),c-(q if j==m-1 else 0);t=b.U(.74,.90);fa=.03;e=.005;P=[(a+e,0,z-.22),(c-e,0,z-.22),(c-e,0,z-fa),(a+e,0,z-fa),(c-e,fa,z),(a+e,fa,z),(c2-e,.6,z+b.U(-.004,.004)),(a2+e,.6,z)];b.netz(P,[[0,1,2,3],[3,2,4,5],[5,4,6,7]],[[(a,.22),(c,.22),(c,.03),(a,.03)],[(a,.03),(c,.03),(c,.0),(a,.0)],[(a,.46),(c,.46),(c2,.01),(a2,.01)]],'sand',(t,)*3)
        ringsum(r,f)
        M=b.M
        for i in range(4):b.kasten_koll((0,0,z/2),(2*r,2*r*math.tan(PI/n),z),i*45)
    def becken(L,i): # Wand mit gerahmter Füllung und Muschel, Rand mit Wulst
        for y,s,l in((0,-1,L),(.26,1,L-.52*math.tan(PI/n))):
            v=[(-l/2,y,.30),(l/2,y,.30),(l/2,y,1.0),(-l/2,y,1.0)];w=[(i*1.9,.49),(i*1.9+l,.49),(i*1.9+l,.02),(i*1.9,.02)];b.netz(v if s<0 else v[::-1],[[0,1,2,3]],[w if s<0 else w[::-1]],'sand' if s<0 else 'tang',(.92,)*3 if s<0 else (.8,.95,.9))
        P=[(.0,.98),(-.05,1.0),(-.09,1.05),(-.09,1.11),(-.05,1.15),(.02,1.16),(.28,1.16),(.33,1.12),(.33,1.04),(.26,.99)];P=P if b.lod<2 else[(.0,.98),(-.09,1.05),(-.05,1.15),(.30,1.16),(.26,.99)];k=lambda y:L/2-y*math.tan(PI/n);v=[];l=[];d=0
        for j,(y,z) in enumerate(P):d+=0 if not j else math.dist(P[j-1],P[j]);v+=[(-k(y),y,z),(k(y),y,z)];l+=[(i*1.7-k(y),.47-d*.55),(i*1.7+k(y),.47-d*.55)]
        b.netz(v,[[2*j,2*j+1,2*j+3,2*j+2] for j in range(len(P)-1)],[[l[2*j],l[2*j+1],l[2*j+3],l[2*j+2]] for j in range(len(P)-1)],'sand',(.96,)*3)
        if b.lod<2:
            b.stein((-L/2,.02,.66),(.20,.16,.74),rund=.10,n=3,stoff='sand',ton=.95,beule=.03)
            for z in(.40,.92):b.balken((-L/2+.12,-.012,z),(L/2-.12,-.012,z),.035,.06,'sand',n=1,krumm=0)
            for x in(-L/2+.15,L/2-.15):b.balken((x,-.012,.40),(x,-.012,.92),.06,.035,'sand',oben=(0,-1,0),n=1,krumm=0)
            for j in range(9 if b.lod==0 else 5):t=PI*(j+.5)/(9 if b.lod==0 else 5);e=Vector((.27*math.cos(t),-.02,.54+.27*math.sin(t)));b.balken((.02*math.cos(t),-.01,.52),e,.075 if b.lod==0 else .13,.05,'sand',oben=(0,-1,0),n=1,krumm=0,fase=.3,keil=-.9)
            b.stein((0,-.02,.51),(.20,.09,.08),rund=.3,n=3,stoff='sand',beule=.03,ton=1.)
        b.kasten_koll((0,.13,.65),(L,.3,1.05))
    ringsum(2.25,becken);b.dreh((0,0,.33),[(2.05,0),(1e-4,.01)][::1],'tang',16,(.55,.7,.65))
    b.dreh((0,0,.3),[(.52,0),(.52,.45),(.46,.50),(.44,.62),(.30,.74),(.27,.80),(.24,1.30),(.27,1.38),(.36,1.42),(.36,1.50),(.30,1.54),(.34,1.60),(.60,1.72),(.80,1.84),(.86,1.94),(.84,1.99),(.76,1.99),(.70,1.90),(.40,1.80),(1e-4,1.78)],'sand',28,(.98,)*3)
    if b.lod==0:
        for i in range(12):a=i*PI/6;b.rohr([(.26*math.cos(a),.26*math.sin(a),1.16),(.245*math.cos(a),.245*math.sin(a),1.56)],.028,'sand',6) # Kanneluren
        for i in range(24):a=i*PI/12;b.kugel((.855*math.cos(a),.855*math.sin(a),2.20),.034,'sand',7)
    for i in range(4): # wasserspeiende Fischköpfe
        M=b.M;b.M=M@Matrix.Rotation(i*PI/2+PI/8,4,'Z');b.rohr([(0,-.22,1.42),(0,-.40,1.50),(0,-.58,1.60),(0,-.74,1.60),(0,-.84,1.55)],lambda t:.10-.055*t+(.02 if t>.9 else 0),'kupfer',10)
        for s in(-1,1):b.kugel((s*.055,-.60,1.645),.022,'kupfer',7,ab=1);b.netz([(s*.07,-.42,1.50),(s*.19,-.36,1.60),(s*.16,-.28,1.46)],[[0,1,2],[2,1,0]],[[(0,.02),(.1,.1),(.1,.02)],[(.1,.02),(.1,.1),(0,.02)]],'kupfer')
        b.M=M
    # Springender Fisch auf einer Woge
    b.dreh((0,0,2.05),[(.24,0),(.26,.10),(.18,.22),(.22,.30),(.14,.42),(.10,.50)],'sand',16);kur=lambda t:Vector((.42*math.sin(t*3.6-.5)*(1-.35*t),.10*math.sin(t*5),2.62+1.55*t));dick=lambda t:max(.02,.235*math.sin(PI*min(1,(t+.10)*.93))**.75*(1-.50*t));N=22 if b.lod==0 else 12 if b.lod==1 else 6;P=[kur(t) for t in np.linspace(0,1,N)];b.rohr(P,dick,'kupfer',18 if b.lod==0 else 10,(1,1,1),0,True)
    hin=lambda t,seite,vor,hoch:kur(t)+Vector((hoch*math.cos(t*3.6-.5),seite,vor))
    for V in([(.16,.0,-.05,.0),(.12,.42,-.18,.0),(.30,.30,.10,.0),(.34,.05,.05,.0)],[(.16,.0,-.05,.0),(.12,-.42,-.18,.0),(.30,-.30,.10,.0),(.34,-.05,.05,.0)],[(.25,.0,.0,-.18),(.32,.0,.1,-.42),(.52,.0,.15,-.38),(.70,.0,.0,-.12)],[(.93,.0,.0,.0),(1.,.10,.30,.34),(1.,.02,.14,.06),(1.,-.02,.42,-.30),(.97,.0,.0,-.05)]):
        Q=[hin(*q) for q in V];l=[(i*.12,.02+.1*(i%2)) for i in range(len(Q))];o=list(range(len(Q)));b.netz(Q,[o,o[::-1]],[l,l[::-1]],'kupfer',(.92,1,.98))
    if b.lod<2:
        for s in(-1,1):b.kugel(kur(.07)+Vector((-.03,s*.165,.02)),.045,'messing',10)
        b.rohr([kur(.0)+Vector((.13*math.cos(t),.17*math.sin(t),-.02)) for t in np.linspace(0,2*PI,15)],.035,'kupfer',7) # Maul
        if b.lod==0: # Schuppenreihen
            for i in range(9):
                t=.18+.075*i;m=max(5,int(dick(t)*2*PI/.085));tn=(kur(t+.01)-kur(t-.01)).normalized();u=tn.orthogonal().normalized();w=tn.cross(u)
                for j in range(m):a=(j+.5*(i%2))/m*2*PI;d=u*math.cos(a)+w*math.sin(a);p=kur(t)+d*(dick(t)-.006);b.dreh(p,[(.047,0),(.030,.012),(1e-4,.016)],'kupfer',6,(1.05,1.05,1.05),achse=d)
    b.kasten_koll((0,0,1.6),(.7,.7,2.6));b.kasten_koll((0,0,2.15),(1.5,1.5,.3))
# ================================================================ Leuchtturm: Achse = Ursprung, Tür nach -y, fünf Geschosse zu 3 m
TN=32;RI=1.80;RT=lambda z:3.30-.078*z
def turmring(b,k,oeff):
    """Geschoss k, z läuft von 0 bis 3. oeff: Liste (erstes Segment, Segmentzahl, z0, z1)."""
    n=TN;W={i:-PI/2+2*PI*i/n for i in range(-2,n+3)};zs=[.482*q for q in range(7)]+[3] if b.lod else [0,.5,1,1.5,2,2.5,3];zs=sorted({*zs,*[q for o in oeff for q in o[2:]]});hell=(1.12,1.10,1.04)
    for aussen_ in(1,0):
        v=[];f=[];uv=[];st='kalk' if aussen_ else 'putz';u_=(20. if aussen_ else 12.)/n
        for i in range(0,n,1):
            for l,o in zip(zs,zs[1:]):
                m=(l+o)/2
                if any((i-q[0])%n<q[1] and q[2]<m<q[3] for q in oeff):continue
                a,c=vz(st,(l,o));R=(lambda z:RT(z+3*k)) if aussen_ else(lambda z:RI);P=[(R(z)*math.cos(W[j]),R(z)*math.sin(W[j]),z) for j,z in((i,l),(i+1,l),(i+1,o),(i,o))];q=len(v);v+=P;g=[(i*u_,a),((i+1)*u_,a),((i+1)*u_,c),(i*u_,c)];f.append([q,q+1,q+2,q+3] if aussen_ else[q+3,q+2,q+1,q]);uv.append(g if aussen_ else g[::-1])
        b.netz(v,f,uv,st,hell if aussen_ else(1,1,1))
    for s0,m,u,o in oeff:
        wm=(W[s0]+W[s0+m])/2;za,zc=u,o;p=lambda j,z,R:Vector((R*math.cos(W[j]),R*math.sin(W[j]),z));R=lambda z:RT(z+3*k)+.01
        for v in([p(s0,u,R(u)),p(s0,u,RI),p(s0,o,RI),p(s0,o,R(o))][::-1],[p(s0+m,u,R(u)),p(s0+m,u,RI),p(s0+m,o,RI),p(s0+m,o,R(o))],[p(s0,o,R(o)),p(s0,o,RI),p(s0+m,o,RI),p(s0+m,o,R(o))][::-1],[p(s0,u,R(u)),p(s0,u,RI),p(s0+m,u,RI),p(s0+m,u,R(u))]):b.tafel(v,'sand',0,(.9,)*3)
        M=b.M;r=R((u+o)/2)*math.cos(PI*m/n);br=2*R((u+o)/2)*math.sin(PI*m/n);b.M=M@Matrix.Rotation(wm+PI/2,4,'Z')@Matrix.Translation((0,-r,0));einfassung(b,(-br/2,br/2,u,o),y=.0)
        if u>.1:fluegel(b,-br/2+.02,-.004,u+.02,o-.02,.22);fluegel(b,.004,br/2-.02,u+.02,o-.02,.22)
        b.M=M
    if b.lod<2: # Quaderfuß und Stellen, an denen der Kalk vom Bruchstein gefallen ist
        frei=lambda a,z:not any(abs(math.remainder(a-(W[q[0]]+W[q[0]+q[1]])/2,2*PI))<PI*q[1]/n+.24 and q[2]-.45<z<q[3]+.45 for q in oeff)
        def stein_(a,z,w,h,st,ton,vor):
            r=RT(z+3*k)+vor;M=b.M;b.M=M@Matrix.Rotation(a+PI/2,4,'Z')@Matrix.Translation((0,-r+.10,z))@Matrix.Rotation(-.078,4,'X');b.stein((0,0,0),(w,.20,h),rund=.10,n=3 if b.lod==0 else 2,stoff=st,ohne=('+y',),ton=ton,beule=.07);b.M=M
        if k==0:
            for j in range(3):
                m=24;h=.36
                for i in range(m):
                    a=(i+.5*(j%2))/m*2*PI
                    if abs(math.remainder(a+PI/2,2*PI))>.33:stein_(a,.18+j*h,2*PI*RT(j*h)/m-.015,h-.014,'sand' if (i*7+j*3)%5 else 'felsmoos',b.U(.70,.98),.035)
        for c in range(5 if k<3 else 3):
            a0,z0=b.U(0,6.28),b.U(1.45 if k==0 else .45,2.45);gr=b.U(.45,1.)
            for j in range(-2,3):
                x=-gr*math.sqrt(max(0,1-(j/2.6)**2))*b.U(.6,1.05);e=-x*b.U(.6,1.05)
                while x<e:
                    w=b.U(.22,.42);z=z0+j*.20;a=a0+(x+w/2+(.1 if j%2 else 0))/RT(z+3*k)
                    if .15<z<2.68 and (k or z>1.25) and frei(a,z):stein_(a,z,w-.02,.185,'fels',b.U(.85,1.15),.012)
                    x+=w
    if b.lod<2: # Sandsteinband an der Decke
        PR=[(0,2.80),(.05,2.82),(.06,2.92),(.02,2.97)];v=[];l=[]
        for j,(d,z) in enumerate(PR):
            for i in range(n+1):r=RT(z+3*k)*1.0+d;v.append((r*math.cos(W[i]),r*math.sin(W[i]),z));l.append((i*.625,.3-j*.07))
        b.netz(v,[[j*(n+1)+i,j*(n+1)+i+1,(j+1)*(n+1)+i+1,(j+1)*(n+1)+i] for j in range(3) for i in range(n)],[[l[j*(n+1)+i],l[j*(n+1)+i+1],l[(j+1)*(n+1)+i+1],l[(j+1)*(n+1)+i]] for j in range(3) for i in range(n)],'sand')
    for i in range(16):
        a=W[0]+2*PI*(i+.5)/16;o=[q for q in oeff if (2*i-q[0])%n<q[1] or(2*i+1-q[0])%n<q[1]];r=(RI+RT(1.5+3*k))/2;d=RT(1.5+3*k)-RI
        for u,q in([(0,3)] if not o else [(z0,z1) for z0,z1 in((0,o[0][2]),(o[0][3],3)) if z1-z0>.05]):b.kasten_koll((r*math.cos(a),r*math.sin(a),(u+q)/2),(2*r*math.sin(PI/16)+.02,d,q-u),math.degrees(a)+90)
for k,oe in enumerate(([(31,2,0,2.25)],[(8,1,1.1,2.3)],[(19,1,1.1,2.3)],[(1,1,1.1,2.3)],[(13,1,1.0,2.2)])):
    @teil(f'turm_ring_{k}','turm',(6.6-.47*k,6.6-.47*k,3),dict(stein=30-3*k,lehm=8),text=f'Leuchtturm Geschoss {k}, gekalkt, innen r=1,80'+('; Tür nach -y 1,29 × 2,25 m' if not k else ''))
    def _(b,k=k,oe=oe):turmring(b,k,[((q[0])%TN if q[0]!=31 else 31,*q[1:]) for q in oe] if k else [(-1,2,0,2.25)])
@teil('turm_sockel','turm',(8.4,8.4,1.6),dict(stein=60),text='Fuß aus Felsquadern, Oberkante z=0 (Türschwelle), reicht bis z=-1,6; Stufen vor der Tür im Bild stufen_stein')
def _(b):
    if b.lod==2:b.dreh((0,0,-1.6),[(4.24,0),(3.94,1.6),(1e-4,1.61)],'fels',32,(.8,)*3);b.kasten_koll((0,0,-.8),(7,7,1.6));return
    b.dreh((0,0,-1.6),[(3.85,0),(3.55,1.57)],'fels',32,(.25,)*3);z=-1.6;k=0
    while z<-.05:
        h=.40;R=4.15-.10*k;m=int(2*PI*R/.78)
        for i in range(m):a=(i+.5*(k%2)+b.U(-.08,.08))/m*2*PI;M=b.M;b.M=M@Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-R+.25,z+h/2));b.stein((0,0,0),(2*PI*R/m-.03,.6,h-.015),rund=.12,n=3,moos=.7 if k<2 else .2,ohne=('+y',),beule=.10);b.M=M
        z+=h;k+=1
    for i in range(-7,7):
        for j in range(-7,7):
            if max(math.hypot(x,y) for x in(i*.5,i*.5+.5) for y in(j*.5,j*.5+.5))<4.0:x,y=i*.5,j*.5;v0=(y+8)%2;b.netz([(x,y,-.012),(x+.5,y,-.012),(x+.5,y+.5,-.012),(x,y+.5,-.012)],[[0,1,2,3]],[[(x,2-v0),(x+.5,2-v0),(x+.5,1.5-v0),(x,1.5-v0)]],'platten')
    for i in range(8):b.kasten_koll((0,0,-.8),(7.6,3.1,1.6),i*22.5)
@teil('turm_treppe','turm',(3.5,3.5,3),dict(balken=3,bretter=8),text='Wendeltreppe, ein Umlauf je Geschoss, 15 Stufen, beginnt links der Tür; stapelbar')
def _(b):
    b.balken((0,0,0),(0,0,S),.30,.30,oben=(0,-1,0),n=4,krumm=0,fase=.25,enden=(0,0));n=15;da=2*PI/n
    for i in range(n):
        a=-PI/2+.55+da*i;z=.2*(i+1);r0,r1=.12,1.74;W=[a-.03,a+da+.05];P=[(r0*math.cos(W[0]),r0*math.sin(W[0])),(r1*math.cos(W[0]),r1*math.sin(W[0])),(r1*math.cos(sum(W)/2),r1*math.sin(sum(W)/2)),(r1*math.cos(W[1]),r1*math.sin(W[1])),(r0*math.cos(W[1]),r0*math.sin(W[1]))];t=b.U(.85,1.08);b.tafel([(x,y,z) for x,y in P],'diele0',0,(t,)*3,i*.31);b.tafel([(x,y,z-.055) for x,y in P[::-1]],'diele1',0,(t*.8,)*3)
        for p,q in zip(P,P[1:]+P[:1]):b.lod<2 and b.tafel([(p[0],p[1],z-.055),(q[0],q[1],z-.055),(q[0],q[1],z),(p[0],p[1],z)],'diele1',0,(t,)*3)
        m=a+da/2;b.kasten_koll((.95*math.cos(m),.95*math.sin(m),z-.09),(1.6,.52,.18),math.degrees(m));b.rohr([(.55*math.cos(a+.05),.55*math.sin(a+.05),z),(.55*math.cos(a+.05),.55*math.sin(a+.05),z+.92)],.014,'eisen',5,ab=2) if i%2 else None
    b.rohr([(.55*math.cos(-PI/2+.6+2*PI*t),.55*math.sin(-PI/2+.6+2*PI*t),1.12+3*t) for t in np.linspace(0,1,25)],.022,'balken1',6)
def ringplatte(b,r0,r1,z0,z1,n,stoff,ton=(1,1,1),a0=0,a1=2*PI,boden=True):
    W=[a0+(a1-a0)*i/n for i in range(n+1)];P=lambda r,w,z:(r*math.cos(w),r*math.sin(w),z)
    for w,x in zip(W,W[1:]):
        b.tafel([P(r1,w,z1),P(r1,x,z1),P(r0,x,z1),P(r0,w,z1)],stoff,0,ton);b.tafel([P(r1,w,z0),P(r1,x,z0),P(r1,x,z1),P(r1,w,z1)],stoff,0,ton)
        if boden:b.tafel([P(r0,w,z0),P(r0,x,z0),P(r1,x,z0),P(r1,w,z0)],stoff,0,tuple(c*.8 for c in ton))
@teil('turm_galerie','turm',(6.8,6.8,1.3),dict(stein=24,eisen=8,bretter=4),text='Umgang auf Kragsteinen mit Eisengeländer und Bodenstück am Treppenaustritt; z=0 Lauffläche')
def _(b):
    ra=3.28;ringplatte(b,1.7,ra,-.16,0,32 if b.lod<2 else 16,'sand',(.82,)*3);R=RT(15)
    for i in range(16 if b.lod<2 else 0):
        a=2*PI*(i+.5)/16;d=Vector((math.cos(a),math.sin(a),0));M=b.M;b.M=M@Matrix.Rotation(a+PI/2,4,'Z')
        for k in range(3):b.stein((0,-(R-.1+.17*k+.12),-.24-.17*(2-k)),(.24,.36+.32*k,.17),rund=.10,n=2,stoff='sand',ton=b.U(.8,.95),beule=.03)
        b.M=M
    m=24 if b.lod<2 else 12
    for z in(.10,.55,1.02):b.rohr([((ra-.10)*math.cos(t),(ra-.10)*math.sin(t),z) for t in np.linspace(0,2*PI,m*2+1)],.02 if z<1 else .028,'eisen',6)
    for i in range(m):a=2*PI*i/m;b.rohr([((ra-.10)*math.cos(a),(ra-.10)*math.sin(a),0),((ra-.10)*math.cos(a),(ra-.10)*math.sin(a),1.02)],.018,'eisen',6);i%2==0 and b.kugel(((ra-.10)*math.cos(a),(ra-.10)*math.sin(a),1.07),.045,'eisen',8,ab=2)
    a0=-PI/2+.55;ringplatte(b,.12,1.8,-.08,0,8,'diele0',(1,)*3,a0-.05,a0+1.40)
    for i in range(16):a=2*PI*(i+.5)/16;r=2.5;b.kasten_koll((r*math.cos(a),r*math.sin(a),-.08),(1.3,1.6,.16),math.degrees(a));b.kasten_koll((3.18*math.cos(a),3.18*math.sin(a),.52),(.08,1.27,1.04),math.degrees(a))
    for i in range(3):a=a0+.2+.5*i;b.kasten_koll((.98*math.cos(a),.98*math.sin(a),-.08),(1.65,.80,.16),math.degrees(a))
@teil('turm_laterne','turm',(3.9,3.9,2.7),dict(eisen=10,glas=14,balken=3),text='Laternenhaus mit Feuerkorb; eine Seite offen (nach +y) zum Umgang. Licht bei z=1,55')
def _(b):
    n=8;R=1.86;W=[PI/2+PI/8+2*PI*i/n for i in range(n+1)]
    for i in range(n):
        p,q=[(R*math.cos(w),R*math.sin(w)) for w in(W[i],W[i+1])];M=b.M;Q,L=erkerseite(b,p,q);b.M=M@Q;b.balken((0,0,0),(0,0,2.6),.14,.16,'balken',oben=(0,-1,0),n=2,krumm=0,enden=(0,0));b.balken((0,0,2.52),(L,0,2.52),.16,.18,n=1,krumm=0)
        if i!=n-1:
            b.balken((0,0,.06),(L,0,.06),.14,.12,n=1,krumm=0);b.balken((0,-.0,.66),(L,0,.66),.15,.08,n=1,krumm=0);kassette(b,.06,L-.06,.12,.62,-.03,'brett0')
            for j in range(2):fluegel(b,.07+(L-.14)*j/2,.07+(L-.14)*(j+1)/2,.70,1.56,0);fluegel(b,.07+(L-.14)*j/2,.07+(L-.14)*(j+1)/2,1.60,2.43,0)
            b.kasten_koll((L/2,0,1.3),(L,.14,2.6))
        b.M=M
    b.balken((0,0,0),(0,0,.95),.26,.26,oben=(0,-1,0),n=2,krumm=0);b.dreh((0,0,.92),[(.12,0),(.16,.06),(.42,.20),(.56,.34),(.58,.36),(.52,.36),(.36,.24),(1e-4,.20)],'eisen',18)
    for i in range(12):a=i*PI/6;b.rohr([(.50*math.cos(a),.50*math.sin(a),1.26),(.60*math.cos(a),.60*math.sin(a),1.42),(.56*math.cos(a),.56*math.sin(a),1.60)],.014,'eisen',5,ab=2)
    b.rohr([(.57*math.cos(t),.57*math.sin(t),1.59) for t in np.linspace(0,2*PI,21)],.016,'eisen',6);b.dreh((0,0,1.18),[(.50,0),(.46,.10),(.30,.20),(1e-4,.26)],'glut',16)
    for i in range(8):a=b.U(0,6.28);d=Vector((math.cos(a),math.sin(a),0));b.rohr([d*.40+O*1.26,d*-.06+O*b.U(1.60,1.78)],.05,'kohle',7,ab=2)
    b.kasten_koll((0,0,.8),(.9,.9,1.6))
@teil('turm_dach','turm',(4.6,4.6,2.9),dict(kupfer=10,balken=4),text='Kupferhaube mit Rauchabzug, Kugel und Wetterfahne')
def _(b):
    b.dreh((0,0,-.04),[(1.70,0),(2.22,.02),(2.26,.07),(2.14,.12)],'balken1',8 if b.lod==2 else 24,(.9,)*3);b.dreh((0,0,-.03),[(2.2,0),(1e-4,.02)][::-1],'brett0',8 if b.lod==2 else 24,(.8,)*3)
    PR=[(2.14,.08),(1.72,.42),(1.42,.80),(1.05,1.12),(.62,1.34),(.46,1.40)];b.dreh((0,0,0),PR,'kupfer',8 if b.lod==2 else 24)
    if b.lod<2:
        for i in range(16):a=2*PI*i/16;b.rohr([((r+.004)*math.cos(a),(r+.004)*math.sin(a),z) for r,z in PR],.020,'kupfer',5)
    for i in range(6):a=i*PI/3;b.balken((.40*math.cos(a),.40*math.sin(a),1.36),(.40*math.cos(a),.40*math.sin(a),1.74),.06,.06,'eisen',oben=(0,-1,0),n=1,krumm=0,ab=2)
    b.dreh((0,0,1.36),[(.36,0),(.36,.38)],'kohle',10,(.6,)*3);b.dreh((0,0,1.70),[(1e-4,-.0),(.62,.0),(.64,.03),(.40,.22),(.16,.40),(.07,.52),(.05,.62),(.15,.72),(.16,.82),(.09,.93),(.02,.97),(.018,1.55),(1e-4,1.56)],'kupfer',18)
    for s in(1,-1):v=[(-.42,0,2.98),(-.16,0,3.06),(.10,0,2.98),(.30,0,3.03),(.44,0,2.93),(.40,0,3.12),(.46,0,3.27),(.28,0,3.17),(.06,0,3.27),(-.2,0,3.23)];b.netz(v,[list(range(10))[::s]],[[(p[0],.02+(p[2]-2.93)*.6) for p in v][::s]],'eisen')
ST={n:d for n,d in TEILE.items() if n not in _alt}
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True);baue(wahl({**ST,**{n:d for n,d in TEILE.items() if n.startswith('dach_biber')}}))
