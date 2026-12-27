"""Werkplätze der Dorfkette. Eigene Modelle, keine fremden Vorlagen. Maße in Metern, z oben.
Aufruf: blender --background --python tools/wirtschaft/werkstatt.py -- ZIELDATEI [BILDORDNER]
Schreibt je Teil drei Detailstufen in eine Datei (Aufbau siehe schreibe())."""
import bpy,bmesh,math,random,struct,sys
from mathutils import Vector as V,Matrix,noise
args=sys.argv[sys.argv.index('--')+1:];ZIEL=args[0];BILD=args[1] if len(args)>1 else None
HELL,DUNKEL,EISEN,STEIN,LEHM,KOHLE,ERZ,GLUT,LEDER,RINDE,SODE,SCHWARZ,GARBE,BLATT,SILBER,BORKE=range(16)
FARBE=[(.40,.25,.12),(.24,.145,.07),(.16,.16,.17),(.36,.35,.33),(.33,.22,.14),(.035,.033,.035),(.34,.15,.075),(1,.25,.04),(.42,.33,.21),(.17,.12,.08),(.17,.20,.08),(.01,.01,.012),(.62,.45,.17),(.22,.34,.09),(.42,.46,.48),(.45,.345,.24)]
R=random.Random(20261222);teile={}
class Teil:
    def __init__(s,name):s.name=name;s.bm=bmesh.new();s.uv=s.bm.loops.layers.uv.new('uv');teile[name]=s
    def ring(s,punkte):return [s.bm.verts.new(p) for p in punkte]
    def flaeche(s,vs,stoff,uvs=None,glatt=True):
        try:f=s.bm.faces.new(vs)
        except ValueError:return None
        f.material_index=stoff;f.smooth=glatt
        for i,l in enumerate(f.loops):l[s.uv].uv=uvs[i] if uvs else (l.vert.co.x,l.vert.co.y)
        return f
    # Rundholz: leicht krumm, Rinde außen, helle Schnittflächen mit eigener Kante
    def holz(s,a,b,r,r2=None,stoff=RINDE,stirn=HELL,seg=12,laengs=6,krumm=.02,rauh=.07):
        a,b=V(a),V(b);r2=r if r2 is None else r2;d=(b-a);L=d.length;d.normalize();q=d.orthogonal().normalized();p=d.cross(q);sa=R.random()*99
        ringe=[];lauf=[]
        for i in range(laengs+1):
            t=i/laengs;m=a.lerp(b,t)+(q*(noise.noise((t*2+sa,0,0)))+p*noise.noise((0,t*2+sa,3)))*krumm*(1 if 0<t<1 else .4)
            rr=r+(r2-r)*t;ringe.append(s.ring([m+(q*math.cos(w)+p*math.sin(w))*rr*(1+rauh*noise.noise((math.cos(w)*2+sa,math.sin(w)*2,t*L*3))) for w in [j*2*math.pi/seg for j in range(seg)]]))
            lauf.append(t*L)
        for i in range(laengs):
            for j in range(seg):
                k=(j+1)%seg;u=j/seg*2*math.pi*r;v=(j+1)/seg*2*math.pi*r
                s.flaeche([ringe[i][j],ringe[i][k],ringe[i+1][k],ringe[i+1][j]],stoff,[(lauf[i],u),(lauf[i],v),(lauf[i+1],v),(lauf[i+1],u)])
        for e,(rg,m,vor) in enumerate(((ringe[0],a,-1),(ringe[-1],b,1))):
            innen=s.ring([m+(x.co-m)*.86+d*vor*.008 for x in rg]);mi=s.bm.verts.new(m+d*vor*.009)
            for j in range(seg):
                k=(j+1)%seg;o=[rg[k],rg[j],innen[j],innen[k]] if vor<0 else [rg[j],rg[k],innen[k],innen[j]]
                s.flaeche(o,stoff);o=[innen[k],innen[j],mi] if vor<0 else [innen[j],innen[k],mi]
                s.flaeche(o,stirn,[(x.co-m).dot(q) is not None and ((x.co-m).dot(q),(x.co-m).dot(p)) for x in o],False)
    # Stamm mit lesbarer Borke: Platten zwischen dunklen, wandernden Längsrissen, helle Schnittflächen
    def stamm(s,a,b,r,platten=12,laengs=22):
        a,b=V(a),V(b);d=(b-a);L=d.length;d.normalize();q=d.orthogonal().normalized();p=d.cross(q);sa=R.random()*99;ringe=[];n=platten*4
        prof=[-.105,.012,.030,.008] # Riss, Plattenrand, Rücken, Plattenrand
        for i in range(laengs+1):
            t=i/laengs;m=a.lerp(b,t)+(q*noise.noise((t*2+sa,0,0))+p*noise.noise((0,t*2+sa,3)))*.012;pts=[]
            for j in range(n):
                k=j//4;zug=.21*noise.noise((k*3.1+sa,t*L*7.5,0))
                w=(j+(0 if j%4==0 else (.55-.5*(j%4-1)*.55)*(-1 if j%4==1 else 0 if j%4==2 else 1)))*2*math.pi/n+zug
                tief=prof[j%4]
                if j%4==0:tief*=.55+.9*abs(noise.noise((k*1.7+sa,t*L*6,5)))
                else:tief+=.055*noise.noise((k*2.3+sa,t*L*9,j%4*.4)) # Platten brechen quer
                pts.append(m+(q*math.cos(w)+p*math.sin(w))*r*(1+tief))
            ringe.append(s.ring(pts))
        for i in range(laengs):
            for j in range(n):
                k=(j+1)%n;st=RINDE if j%4 in(0,3) and noise.noise(((j+1)//4%platten*2.7+sa,i*.55,8))>-.08 else BORKE;u=j/n*2*math.pi*r;v=(j+1)/n*2*math.pi*r
                s.flaeche([ringe[i][j],ringe[i][k],ringe[i+1][k],ringe[i+1][j]],st,[(i/laengs*L,u),(i/laengs*L,v),((i+1)/laengs*L,v),((i+1)/laengs*L,u)],False)
        for rg,m,vor in ((ringe[0],a,-1),(ringe[-1],b,1)):
            innen=s.ring([m+(x.co-m)*.88+d*vor*.006 for x in rg]);mi=s.bm.verts.new(m+d*vor*.007)
            for j in range(n):
                k=(j+1)%n;o=[rg[k],rg[j],innen[j],innen[k]] if vor<0 else [rg[j],rg[k],innen[k],innen[j]];s.flaeche(o,RINDE,None,False)
                o=[innen[k],innen[j],mi] if vor<0 else [innen[j],innen[k],mi];s.flaeche(o,HELL,[((x.co-m).dot(q),(x.co-m).dot(p)) for x in o],False)
    # Scheit: gespaltenes Rundholz mit zwei hellen Spaltflächen
    def scheit(s,a,b,r,dreh):
        a,b=V(a),V(b);d=(b-a).normalized();L=(b-a).length;q=d.orthogonal().normalized();p=d.cross(q);prof=[(0,0)]+[(math.cos(w),math.sin(w)) for w in [i*math.pi/2/5 for i in range(6)]]
        rot=lambda x,y:(x*math.cos(dreh)-y*math.sin(dreh),x*math.sin(dreh)+y*math.cos(dreh));rr=[]
        for t in (0,.33,.67,1):
            m=a.lerp(b,t);f=1+.09*noise.noise((t*5+a.x*7,a.y*9,a.z*5));rr.append(s.ring([m+(q*rot(x-.4,y-.4)[0]+p*rot(x-.4,y-.4)[1])*r*f for x,y in prof]))
        n=len(prof)
        for i in range(3):
            for j in range(n):
                k=(j+1)%n;s.flaeche([rr[i][j],rr[i][k],rr[i+1][k],rr[i+1][j]],HELL if j in(0,n-1) else RINDE,[(i*L/3,j*.03),(i*L/3,j*.03+.03),(i*L/3+L/3,j*.03+.03),(i*L/3+L/3,j*.03)],False)
        s.flaeche(rr[0][::-1],HELL,None,False);s.flaeche(rr[-1],HELL,None,False)
    # Balken mit gefasten Kanten
    def balken(s,a,b,breit,hoch,stoff=DUNKEL,quer=None,fase=.008):
        a,b=V(a),V(b);d=(b-a).normalized();L=(b-a).length;q=V(quer) if quer else (d.cross(V((0,0,1))) if abs(d.z)<.95 else V((1,0,0)));q=(q-d*q.dot(d)).normalized();p=q.cross(d)
        x,y=breit/2,hoch/2;f=min(fase,x*.4,y*.4);pr=[(-x+f,-y),(x-f,-y),(x,-y+f),(x,y-f),(x-f,y),(-x+f,y),(-x,y-f),(-x,-y+f)];rr=[]
        for m,k in ((a,.93),(a+d*f,1),(b-d*f,1),(b,.93)):rr.append(s.ring([m+q*u*k+p*v*k for u,v in pr]))
        lauf=[0,f,L-f,L]
        for i in range(3):
            for j in range(8):
                k=(j+1)%8;s.flaeche([rr[i][j],rr[i][k],rr[i+1][k],rr[i+1][j]],stoff,[(lauf[i],j*.05),(lauf[i],j*.05+.05),(lauf[i+1],j*.05+.05),(lauf[i+1],j*.05)],False)
        s.flaeche(rr[0][::-1],stoff,None,False);s.flaeche(rr[-1],stoff,None,False)
    # Drehkörper mit unruhiger Oberfläche; profil: (radius,höhe,stoff)
    def dreh(s,mitte,profil,seg=28,rauh=.0,fein=3,luecke=None):
        m=V(mitte);sa=R.random()*50;rr=[]
        for r,h,_ in profil:
            pts=[]
            for j in range(seg):
                w=j*2*math.pi/seg;c=V((math.cos(w)*r,math.sin(w)*r,h));u=1+rauh*noise.fractal(c*fein+V((sa,0,0)),.6,2,3) if r>.001 else 1
                pts.append(m+V((c.x*u,c.y*u,c.z+(rauh*.35*noise.noise(c*fein*1.7+V((0,sa,0))) if h>.02 else 0))))
            rr.append(s.ring(pts) if r>.001 else [s.bm.verts.new(m+V((0,0,h)))])
        weg=0
        for i in range(len(rr)-1):
            l=math.hypot(profil[i+1][0]-profil[i][0],profil[i+1][1]-profil[i][1])
            for j in range(seg):
                if luecke and luecke(i,(j+.5)*2*math.pi/seg):continue
                k=(j+1)%seg;A,B=rr[i],rr[i+1];u,v=j/seg*6,(j+1)/seg*6;st=profil[i][2]
                if len(A)==1:s.flaeche([A[0],B[k],B[j]],st)
                elif len(B)==1:s.flaeche([A[j],A[k],B[0]],st)
                else:s.flaeche([A[j],A[k],B[k],B[j]],st,[(u,weg),(v,weg),(v,weg+l),(u,weg+l)])
            weg+=l
    # Brocken: verformte Kugel mit flachen Bruchflächen
    def brocken(s,m,r,stoff,flach=.75,eck=.32,unter=1):
        bm=bmesh.new();bmesh.ops.create_icosphere(bm,subdivisions=unter,radius=1);sa=V((R.random()*50,R.random()*50,0));rot=Matrix.Rotation(R.random()*6.28,3,'Z');nr={}
        for v in bm.verts:
            c=v.co*(1+eck*noise.noise(v.co*1.6+sa));c=V((c.x,c.y,c.z*flach));nr[v]=s.bm.verts.new(V(m)+rot@c*r)
        for f in bm.faces:s.flaeche([nr[v] for v in f.verts],stoff,None,False)
        bm.free()
    def haufen(s,m,r,h,n,stoff,gr,extra=None):
        m=V(m);s.dreh(m,[(r,.0,stoff),(r*.72,h*.42,stoff),(r*.38,h*.78,stoff),(0,h,stoff)],18,.22,5)
        for _ in range(n):
            w=R.random()*6.28;t=math.sqrt(R.random());hh=h*(1-t)*.95;s.brocken(m+V((math.cos(w)*r*t,math.sin(w)*r*t,hh+gr*.25)),gr*R.uniform(.6,1.25),extra if extra is not None and R.random()<.3 else stoff)
    def seil(s,pts,r,stoff=LEDER):
        for a,b in zip(pts,pts[1:]):s.holz(a,b,r,stoff=stoff,stirn=stoff,seg=6,laengs=1,krumm=0,rauh=0)
    def reif(s,m,achse,r,dick,breit,stoff=EISEN,seg=28):
        m=V(m);d=V(achse).normalized();q=d.orthogonal().normalized();p=d.cross(q);rr=[]
        for rad,off in ((r,-breit/2),(r+dick,-breit/2),(r+dick,breit/2),(r,breit/2)):rr.append(s.ring([m+(q*math.cos(w)+p*math.sin(w))*rad+d*off for w in [j*2*math.pi/seg for j in range(seg)]]))
        for i in range(4):
            for j in range(seg):k=(j+1)%seg;s.flaeche([rr[i][j],rr[i][k],rr[(i+1)%4][k],rr[(i+1)%4][j]],stoff,[(j*.1,i*.02),(j*.1+.1,i*.02),(j*.1+.1,i*.02+.02),(j*.1,i*.02+.02)])

# ---------------------------------------------------------------- Holzplatz (Radius 1,5)
t=Teil('holz_bock')
for y in(-.42,.42):t.holz((-1.25,y,.07),(1.25,y,.07),.07)
for x in(-1.12,1.12):
    for y in(-.40,.40):t.holz((x,y,.0),(x*1.04,y,1.22),.045,.038)
t.holz((-.05,1.02,0),(-.03,1.0,.42),.21,.20,seg=18,laengs=5) # Hackklotz
t.holz((.18,1.1,.40),(-.12,.93,.86),.017,.015,HELL,HELL,8,4,.01,.02)
t.balken((-.075,1.03,.445),(.045,.965,.415),.016,.12,EISEN,(0,.2,1))
for i in range(26):w=R.random()*6.28;d=.28+R.random()*.5;t.brocken((-.05+math.cos(w)*d,1.02+math.sin(w)*d*.6,.012),R.uniform(.02,.045),HELL,.3)
n=0
for lage in range(6): # sechs Lagen, jede ist ein eigener Zustand
    t=Teil(f'holz_lage{lage}');z=.14+.075+lage*.158
    for i in range(6-(lage%2)):
        y=-.36+i*.144+(.072 if lage%2 else 0);t.holz((-1.0-R.random()*.12,y,z+R.uniform(-.006,.006)),(1.0+R.random()*.12,y+R.uniform(-.01,.01),z),R.uniform(.066,.076),R.uniform(.062,.072))
# ---------------------------------------------------------------- Meiler (Radius 1,75)
t=Teil('meiler_platz')
t.dreh((0,0,0),[(1.72,.012,LEHM),(1.45,.045,KOHLE),(.8,.055,KOHLE),(0,.06,KOHLE)],40,.05,4)
for i in range(40):w=R.random()*6.28;d=1.0+R.random()*.62;t.brocken((math.cos(w)*d,math.sin(w)*d,.05),R.uniform(.02,.05),KOHLE,.6)
t=Teil('meiler_holz') # aufgeschichtet, noch ohne Decke
for r,h,m in((1.18,.86,30),(.82,1.02,22),(.44,1.16,12)):
    for i in range(m):
        w=i*2*math.pi/m+R.uniform(-.04,.04);k=r*.70;t.scheit((math.cos(w)*r,math.sin(w)*r,.05),(math.cos(w)*k,math.sin(w)*k,h+R.uniform(-.05,.05)),R.uniform(.085,.115),R.random()*6)
for i in range(16):
    w=i*2*math.pi/16;r=.60 if i%2 else .30;t.scheit((math.cos(w)*r,math.sin(w)*r,.92),(math.cos(w)*r*.35,math.sin(w)*r*.35,1.45),.085,R.random()*6)
t=Teil('meiler_decke') # Erdmantel mit Grassoden und Zuglöchern
pr=[(1.42,.02,SODE),(1.38,.22,SODE),(1.29,.48,LEHM),(1.14,.78,LEHM),(.92,1.07,LEHM),(.64,1.30,LEHM),(.36,1.46,LEHM),(.17,1.53,KOHLE),(.13,1.44,SCHWARZ),(0,1.38,SCHWARZ)]
t.dreh((0,0,0),pr,48,.075,3.2)
for i in range(9):
    w=i*2*math.pi/9+.2;r,h=1.335,.42;c=V((math.cos(w)*r,math.sin(w)*r,h));t.holz(c-V((math.cos(w),math.sin(w),0))*.06,c+V((math.cos(w),math.sin(w),.1))*.02,.05,.045,LEHM,SCHWARZ,10,1,0,.1)
for i in range(70):
    w=R.random()*6.28;h=R.uniform(.02,.2);t.brocken((math.cos(w)*(1.40+R.random()*.08),math.sin(w)*(1.40+R.random()*.08),h),R.uniform(.05,.10),SODE if R.random()<.6 else LEHM,.55)
for i in range(3): # Stangen zum Zustopfen
    w=2.5+i*.1;t.holz((math.cos(w)*1.62,math.sin(w)*1.62,.03),(math.cos(w)*1.02,math.sin(w)*1.02,1.12),.02,.016,HELL,HELL,7,5,.03)
for i in range(4):
    t=Teil(f'kohle_haufen{i}');w=-1.0+i*.42;t.haufen((math.cos(w)*1.62,math.sin(w)*1.62,0),.24,.24,26,KOHLE,.05)
# ---------------------------------------------------------------- Erzgrube: Haspelschacht mit Scheidebank (Radius 2,1)
t=Teil('grube_bau')
for lage in range(4):
    z=.09+lage*.165
    for s in(-1,1):
        t.holz((-1.02,s*.80,z),(1.02,s*.80,z),.082,.078,DUNKEL,HELL);t.holz((s*.80,-1.02,z+.08),(s*.80,1.02,z+.08),.082,.078,DUNKEL,HELL)
t.balken((-.74,0,.04),(.74,0,.04),1.48,.03,SCHWARZ)
for x in(-1.0,1.0):
    for s in(-1,1):t.holz((x,s*.62,.0),(x,s*.03,1.62),.062,.055,DUNKEL,HELL)
    t.balken((x-.02,-.30,.98),(x+.02,.30,.98),.06,.08,DUNKEL)
w0=[(math.cos(i*6.28/40)*r,math.sin(i*6.28/40)*r) for i,r in((i,R.uniform(1.45,2.0)) for i in range(40))]
for x,y in w0:
    if y<1.0:t.brocken((x,y,.03),R.uniform(.06,.17),STEIN if R.random()<.6 else LEHM,.6)
t.haufen((-1.45,-.95,0),.62,.42,40,LEHM,.09,STEIN)
t.balken((-.55,1.62,.52),(.55,1.62,.52),.42,.09,DUNKEL,(0,1,0))
for x in(-.46,.46):
    for y in(1.48,1.76):t.holz((x*1.05,y,0),(x,y,.50),.035)
t.brocken((.10,1.62,.62),.09,ERZ,.7);t.brocken((-.22,1.66,.61),.07,ERZ,.7)
t=Teil('grube_haspel') # Achse in x, Drehpunkt (0,0,1.56)
t.holz((-1.12,0,0),(1.12,0,0),.085,.085,DUNKEL,HELL,16,4,0,.03)
for s in(-1,1):t.balken((s*1.13,0,-.02),(s*1.13,0,.34),.045,.05,EISEN);t.holz((s*1.13,0,.32),(s*1.40,0,.32),.02,.02,HELL,HELL,10,1,0,.02)
for i in range(15):t.reif((-.21+i*.03,0,0),(1,0,0),.083,.022,.028,LEDER,18)
t=Teil('grube_kuebel') # hängt an der Achse
t.dreh((0,0,0),[(0,.0,DUNKEL),(.145,.0,DUNKEL),(.185,.32,DUNKEL),(.165,.32,SCHWARZ),(.13,.06,SCHWARZ),(0,.05,SCHWARZ)],20)
for h,r in((.06,.155),(.25,.178)):t.reif((0,0,h),(0,0,1),r,.008,.03)
t.seil([(-.175,0,.30),(-.10,0,.47),(0,0,.53),(.10,0,.47),(.175,0,.30)],.009,EISEN)
t=Teil('grube_wasser');t.dreh((0,0,0),[(1.0,0,EISEN),(0,0,EISEN)],4)
for i in range(4):
    t=Teil(f'erz_haufen{i}');t.haufen((.75+.34*(i%2)+.1*(i//2),1.05+.42*(i//2)-.1*(i%2),0),.27,.22,20,ERZ,.075,STEIN)
# ---------------------------------------------------------------- Rennofen (Radius 1,0)
t=Teil('ofen_bau')
def tor(i,w):return i in(1,2) and abs((w-4.712+math.pi)%(2*math.pi)-math.pi)<.36
t.dreh((0,0,0),[(.60,.0,STEIN),(.56,.12,LEHM),(.525,.30,LEHM),(.49,.46,LEHM),(.43,.78,LEHM),(.375,1.10,LEHM),(.35,1.36,LEHM),(.355,1.46,LEHM),(.25,1.475,KOHLE),(.235,1.30,SCHWARZ),(.26,.6,SCHWARZ),(.30,.03,SCHWARZ),(0,.03,SCHWARZ)],36,.035,4,tor)
for i in range(22):
    w=i*2*math.pi/22
    if abs((w-4.712+math.pi)%(2*math.pi)-math.pi)>.42:t.brocken((math.cos(w)*.62,math.sin(w)*.62,.07),R.uniform(.09,.13),STEIN,.8)
for s in(-1,1):t.brocken((s*.27,-.56,.13),.13,STEIN,1.3);t.brocken((s*.25,-.53,.33),.11,STEIN,1.1)
t.balken((-.32,-.545,.485),(.32,-.545,.485),.15,.11,STEIN)
for h in(.62,1.18):t.reif((0,0,h),(0,0,1),.462 if h<1 else .366,.012,.045)
t.holz((.42,.0,.34),(.72,.0,.36),.05,.06,LEHM,SCHWARZ,12,2,0,.05)
for i in range(16):w=-1.57+R.uniform(-.5,.5);d=R.uniform(.72,.98);t.brocken((math.cos(w)*d,math.sin(w)*d,.02),R.uniform(.04,.10),KOHLE if i%2 else EISEN,.45)
t.holz((-.72,.45,0),(-.70,.44,.33),.17,.16,seg=16,laengs=3)
t=Teil('ofen_glut');t.brocken((0,-.40,.12),.17,GLUT,.5);t.brocken((.09,-.45,.09),.09,GLUT,.6);t.brocken((-.10,-.45,.09),.08,GLUT,.6);t.dreh((0,0,1.36),[(.235,0,GLUT),(0,.05,GLUT)],16,.1,6)
t=Teil('ofen_balg_fuss');t.balken((.72,-.24,.24),(.72,.24,.24),.07,.07);t.balken((1.42,-.2,.2),(1.42,.2,.2),.07,.07)
for x in(.72,1.42):
    for y in(-.2,.2):t.balken((x,y,0),(x,y,.24),.06,.06)
def birne(t,z,dick):
    pts=[(-.0,.05),(.12,.13),(.30,.21),(.52,.23),(.68,.19),(.74,.08)];rand=[(x,y) for x,y in pts]+[(x,-y) for x,y in pts[::-1]]
    a=t.ring([(x,y,z-dick/2) for x,y in rand]);b=t.ring([(x,y,z+dick/2) for x,y in rand]);n=len(rand)
    t.flaeche(a[::-1],DUNKEL,None,False);t.flaeche(b,DUNKEL,None,False)
    for i in range(n):k=(i+1)%n;t.flaeche([a[i],a[k],b[k],b[i]],DUNKEL,None,False)
    return rand
t=Teil('ofen_balg_unten');birne(t,0,.03);t.holz((-.24,0,.0),(.02,0,.03),.028,.045,EISEN,SCHWARZ,12,2,0,0)
t=Teil('ofen_balg_oben');birne(t,0,.03);t.holz((.70,0,.01),(1.10,0,.24),.022,.02,HELL,HELL,10,2,.004)
t=Teil('ofen_balg_leder') # Einheitshöhe 1, wird mit dem Hub gestreckt
rand=[(0,.045),(.12,.12),(.30,.20),(.52,.22),(.68,.18),(.73,.07)];rand=rand+[(x,-y) for x,y in rand[::-1]];ringe=[]
for i in range(9):
    h=i/8;f=1-.10*(i%2);ringe.append(t.ring([(x*(.97 if i%2 else 1),y*f,h*(.12+.88*x/.74)) for x,y in rand]))
for i in range(8):
    for j in range(len(rand)):k=(j+1)%len(rand);t.flaeche([ringe[i][j],ringe[i][k],ringe[i+1][k],ringe[i+1][j]],LEDER,[(j*.1,i*.05),(j*.1+.1,i*.05),(j*.1+.1,i*.05+.05),(j*.1,i*.05+.05)])
def barren(t,m,dreh=0,lang=.30):
    c,s=math.cos(dreh),math.sin(dreh);m=V(m);d=V((c,s,0));t.balken(m-d*lang/2,m+d*lang/2,.075,.045,EISEN,(-s,c,0),.012)
for i in range(6):t=Teil(f'eisen_barren{i}');barren(t,(-.62+.09*(i%3) if i<3 else -.62+.09*(i%3),-.42,.03+.047*(i//3)),1.57)
# ---------------------------------------------------------------- Gestell an der Schmiede (Radius 0,8)
t=Teil('gestell')
for x in(-.62,.62):
    t.balken((x,-.22,0),(x,-.20,1.55),.07,.07);t.balken((x,.24,0),(x,-.12,1.45),.05,.06)
for z,b in((.30,.42),(.78,.30)):t.balken((-.70,-.02,z),(.70,-.02,z),b,.035,HELL,(0,1,0));t.balken((-.66,-.2,z-.03),(.66,-.2,z-.03),.03,.05)
t.balken((-.68,-.22,1.42),(.68,-.22,1.42),.05,.07)
for i in range(7):x=-.54+i*.18;t.holz((x,-.24,1.42),(x,-.34,1.45),.010,.008,EISEN,EISEN,8,1,0,0)
for i in range(6):t=Teil(f'gestell_eisen{i}');barren(t,(-.45+.17*(i%3)+.02*(i//3),-.02,.342+.047*(i//3)),1.57+R.uniform(-.08,.08),.32)
for i in range(3):
    t=Teil(f'gestell_werkzeug{i}');x=-.54+i*.18
    t.holz((x,-.29,1.43),(x,-.27,.86),.015,.017,HELL,HELL,8,3,.004)
    if i==0:t.balken((x-.02,-.29,1.38),(x+.13,-.29,1.36),.03,.09,EISEN,(0,1,0))
    elif i==1:t.balken((x-.12,-.29,1.39),(x+.12,-.29,1.39),.03,.035,EISEN,(0,1,0))
    else:t.balken((x-.07,-.29,1.38),(x+.07,-.29,1.38),.05,.06,EISEN,(0,1,0))
t=Teil('gestell_waffe');x=.36;t.balken((x,-.30,1.30),(x,-.30,.42),.052,.010,EISEN,(1,0,0),.004);t.balken((x-.11,-.30,1.31),(x+.11,-.30,1.31),.028,.022,EISEN);t.holz((x,-.30,1.32),(x,-.30,1.46),.014,.013,LEDER,EISEN,10,3,0,.02);t.brocken((x,-.30,1.475),.026,EISEN,1,.05,2)
# ---------------------------------------------------------------- Schubkarre: vorn +y, Radachse (0,.62,.28)
# Gezeichnet in angehobener Lage: Kasten waagrecht, Fäuste am Holm bei (±.30,-.90,.755). Abgestellt dreht sie sich um die Achse zurück, bis die Stützen stehen.
# Dieselben Maße stehen in Spiel/Karrengang.cs. Eigene Zufallsfolge, damit alle übrigen Teile Byte für Byte gleich bleiben.
R_rest=R;R=random.Random(20261223);HOLM=[(.095,.70,.285),(.135,.42,.335),(.185,.10,.385),(.235,-.20,.435),(.262,-.44,.490),(.282,-.60,.590),(.296,-.74,.700),(.300,-.84,.745),(.300,-.90,.755),(.300,-1.02,.762)]
def lauf(p,u): # Catmull-Rom durch die Stützpunkte
    u=min(max(u,0),len(p)-1-1e-6);i=int(u);f=u-i;q=[V(p[min(max(i+k,0),len(p)-1)]) for k in(-1,0,1,2)]
    return .5*(2*q[1]+(q[2]-q[0])*f+(2*q[0]-5*q[1]+4*q[2]-q[3])*f*f+(3*q[1]-q[0]-3*q[2]+q[3])*f*f*f)
def holm(t,s,seg=12,n=36):
    p=[(s*x,y,z) for x,y,z in HOLM];rr=[];weg=0;alt=None
    for i in range(n+1):
        u=(len(p)-1)*i/n;m=lauf(p,u);d=(lauf(p,u+.02)-lauf(p,u-.02)).normalized();q=V((1,0,0));q=(q-d*q.dot(d)).normalized();h=q.cross(d);weg+=(m-alt).length if alt else 0;alt=m
        g=min(1,max(0,(u-5.6)/1.6));rb=.026+(.0165-.026)*g;rh=.030+(.0165-.030)*g;e=.9 if i in(0,n) else 1 # vorn kantig und kräftig, am Griff rund und schlank
        rr.append((t.ring([m+(q*rb*math.copysign(abs(math.cos(w))**(.6+.4*g),math.cos(w))+h*rh*math.copysign(abs(math.sin(w))**(.6+.4*g),math.sin(w)))*e for w in [j*2*math.pi/seg for j in range(seg)]]),weg))
    for i in range(n):
        for j in range(seg):k=(j+1)%seg;t.flaeche([rr[i][0][j],rr[i][0][k],rr[i+1][0][k],rr[i+1][0][j]],HELL,[(rr[i][1],j*.012),(rr[i][1],j*.012+.012),(rr[i+1][1],j*.012+.012),(rr[i+1][1],j*.012)])
    t.flaeche(rr[0][0][::-1],HELL,None,False);t.flaeche(rr[-1][0],HELL,None,False)
t=Teil('karre')
for s in(-1,1):
    holm(t,s);t.balken((s*.243,-.36,.52),(s*.270,-.43,.145),.042,.048);t.balken((s*.262,-.415,.24),(s*.225,-.10,.40),.026,.034);t.balken((s*.098,.62,.345),(s*.098,.62,.235),.018,.05,EISEN)
t.balken((-.262,-.415,.245),(.262,-.415,.245),.032,.042);t.balken((-.255,-.43,.470),(.255,-.43,.470),.05,.045);t.balken((-.175,.24,.385),(.175,.24,.385),.05,.050);t.balken((-.175,.24,.432),(.175,.24,.432),.05,.050)
def wand(a,b,c,d,st):
    a,b,c,d=map(V,(a,b,c,d));n=(b-a).cross(d-a).normalized()*.011;o=t.ring([a+n,b+n,c+n,d+n]);u=t.ring([a-n,b-n,c-n,d-n]);uv=[(0,0),((b-a).length,0),((b-a).length,(d-a).length),(0,(d-a).length)]
    t.flaeche(o,st,uv,False);t.flaeche(u[::-1],st,uv[::-1],False)
    for i in range(4):k=(i+1)%4;t.flaeche([u[i],u[k],o[k],o[i]],DUNKEL,None,False)
def h(y):return .487 # waagrecht, wenn die Griffe auf Hüfthöhe liegen
for s in(-1,1):
    for i in range(2):
        z=.02+i*.115;wand((s*(.20+i*.045),-.44,h(-.44)+z),(s*(.18+i*.045),.27,h(.27)+z),(s*(.225+i*.045),.29,h(.29)+z+.11),(s*(.245+i*.045),-.46,h(-.46)+z+.11),HELL if i else DUNKEL)
wand((-.21,-.44,h(-.44)+.02),(.21,-.44,h(-.44)+.02),(.255,-.455,h(-.46)+.175),(-.255,-.455,h(-.46)+.175),HELL);wand((-.19,.27,h(.27)+.02),(.19,.27,h(.27)+.02),(.24,.285,h(.28)+.175),(-.24,.285,h(.28)+.175),HELL)
wand((-.21,-.44,h(-.44)+.02),(-.19,.27,h(.27)+.02),(.19,.27,h(.27)+.02),(.21,-.44,h(-.44)+.02),DUNKEL)
t=Teil('karre_rad') # Achse in x
t.reif((0,0,0),(1,0,0),.222,.050,.045,DUNKEL,36);t.reif((0,0,0),(1,0,0),.271,.009,.05,EISEN,36);t.holz((-.105,0,0),(.105,0,0),.042,.042,DUNKEL,EISEN,14,2,0,0)
for i in range(8):w=i*math.pi/4;t.balken((0,math.cos(w)*.03,math.sin(w)*.03),(0,math.cos(w)*.205,math.sin(w)*.205),.026,.022,HELL,(1,0,0))
t=Teil('last_holz') # liegt auf den Stirnbrettern
for i,(x,z) in enumerate(((-.13,0),(0,.0),(.13,0),(-.19,.115),(-.065,.115),(.065,.115),(.19,.115),(-.12,.23),(.01,.235),(.13,.23))):t.stamm((x,-.60+R.random()*.05,.732+z),(x+R.uniform(-.01,.01),.50+R.random()*.06,.728+z),R.uniform(.055,.063))
for n,st,ex in(('last_kohle',KOHLE,None),('last_erz',ERZ,STEIN)):
    t=Teil(n);t.dreh((0,-.09,.655),[(.17,-.05,st),(.15,.05,st),(.09,.10,st),(0,.12,st)],14,.1,6)
    for i in range(58):w=R.random()*6.28;d=math.sqrt(R.random());t.brocken((math.cos(w)*d*.18,-.09+math.sin(w)*d*.31,.65+.12*(1-d)-.02*math.sin(w)*d),R.uniform(.03,.06),ex if ex is not None and R.random()<.25 else st)
t=Teil('last_eisen')
for i in range(4):barren(t,(-.10+.2*(i%2),-.12+.05*(i//2),.545+.05*(i//2)),1.57,.34)
t=Teil('last_ware');t.balken((-.16,-.34,.555),(-.12,.22,.53),.05,.05,HELL);t.balken((-.18,.16,.56),(-.02,.19,.56),.03,.09,EISEN);t.balken((.08,-.40,.545),(.10,.24,.515),.05,.01,EISEN)
R=R_rest
for i in range(653):R.random() # so viele Zahlen verbrauchte die frühere Karre
# ---------------------------------------------------------------- Köte: Stangenhütte, Eingang nach -y, Radius 1,1
t=Teil('huette')
def offen(w):return abs((w-4.712+math.pi)%(2*math.pi)-math.pi)<.42
for i in range(20):
    w=i*2*math.pi/20
    if not offen(w):t.holz((math.cos(w)*1.12,math.sin(w)*1.12,0),(-math.cos(w)*.10,-math.sin(w)*.10,2.42+R.uniform(-.08,.12)),.036,.024,krumm=.05,seg=8)
def decke(i,w):return offen(w) and i<5
t.dreh((0,0,0),[(1.13,.0,SODE),(1.03,.26,SODE),(.93,.50,RINDE),(.82,.76,RINDE),(.70,1.04,RINDE),(.56,1.34,RINDE),(.40,1.70,RINDE),(.17,2.12,RINDE)],40,.045,5,decke)
t.dreh((0,0,0),[(1.02,.015,SCHWARZ),(.66,1.0,SCHWARZ),(.2,2.0,SCHWARZ)],20,0,1,lambda i,w:offen(w) and i<1)
for s in(-1,1):t.holz((s*.44,-1.06,0),(s*.20,-.62,1.46),.04,.035)
t.holz((-.30,-.66,1.36),(.30,-.66,1.36),.035)
for i in range(60):
    w=R.random()*6.28;h0=R.uniform(.05,1.7)
    if not offen(w) or h0>1.45:r=1.13-h0*.44;t.balken((math.cos(w)*r,math.sin(w)*r,h0),(math.cos(w)*(r-.13),math.sin(w)*(r-.13),h0+.32),R.uniform(.12,.22),.014,RINDE,(-math.sin(w),math.cos(w),0),.003)
# Baumstumpf und liegender Stamm am Schlag
t=Teil('stumpf');t.dreh((0,0,0),[(.34,-.05,RINDE),(.25,.10,RINDE),(.215,.30,RINDE),(.205,.345,HELL),(0,.36,HELL)],22,.10,5)
for i in range(18):w=R.random()*6.28;d=.32+R.random()*.4;t.brocken((math.cos(w)*d,math.sin(w)*d,.012),R.uniform(.02,.05),HELL,.3)

# Handwerkzeug: Stiel entlang z (im Spiel +Y), Schneide nach +y (im Spiel +Z), Griffmitte bei z=-.22
t=Teil('axt');t.holz((0,0,-.44),(0,.012,.40),.017,.015,HELL,HELL,10,6,.006,.02);t.balken((0,-.045,.335),(0,.075,.335),.034,.055,EISEN,(1,0,0),.006);t.balken((0,.07,.335),(0,.135,.332),.014,.105,EISEN,(1,0,0),.005)
t=Teil('hammer');t.holz((0,0,-.30),(0,.006,.16),.015,.014,HELL,HELL,10,4,.004,.02);t.balken((0,-.055,.13),(0,.06,.13),.036,.036,EISEN,(1,0,0),.006);t.balken((0,.06,.13),(0,.085,.13),.026,.026,EISEN,(1,0,0),.005)
t=Teil('kohlrechen');t.holz((0,0,-.62),(0,0,.86),.016,.015,HELL,HELL,10,6,.006,.02);t.balken((-.20,.02,.86),(.20,.02,.86),.035,.05,DUNKEL)
for i in range(7):t.holz((-.18+i*.06,.03,.86),(-.18+i*.06,.13,.86),.009,.006,DUNKEL,DUNKEL,6,1,0,0)
t=Teil('scheitlast')
for i,(y,z) in enumerate(((-.06,0),(.06,0),(0,.09))):t.scheit((-.34,y,z),(.34,y,z),.085,1.2+i*1.7)

# ---------------------------------------------------------------- Acker: fünf Streifen quer (y), je 0,82 breit, 4,2 lang
t=Teil('acker_erde')
for f in range(3):
    y=-.27+f*.27;pr=[(-.13,.0),(-.07,.055),(0,.085),(.07,.055),(.13,.0)];rr=[]
    for i in range(29):
        x=-2.1+i*.15;rr.append(t.ring([(x+R.uniform(-.02,.02),y+yy+R.uniform(-.015,.015),z+R.uniform(-.012,.02) if z>0 else -.03) for yy,z in pr]))
    for i in range(28):
        for j in range(4):t.flaeche([rr[i][j],rr[i+1][j],rr[i+1][j+1],rr[i][j+1]],LEHM)
for i in range(60):t.brocken((R.uniform(-2.1,2.1),R.uniform(-.38,.38),.05),R.uniform(.02,.05),LEHM,.7)
def halm(t,x,y,h,reif):
    w=R.random()*6.28;n=R.uniform(.04,.13)*h;sp=V((x+math.cos(w)*n,y+math.sin(w)*n,h));b=.009;q=V((math.cos(w+1.57),math.sin(w+1.57),0))*b;m=V((x,y,0)).lerp(sp,.55)+V((0,0,.05*h))
    st=GARBE if reif else BLATT
    vs=t.ring([V((x,y,0))-q,V((x,y,0))+q,m+q,m-q,sp+q*.6,sp-q*.6]);t.flaeche([vs[0],vs[1],vs[2],vs[3]],st);t.flaeche([vs[3],vs[2],vs[4],vs[5]],st)
    for s in(-1,1):
        d=V((math.cos(w+s*1.2),math.sin(w+s*1.2),0));o=t.ring([m*.6+V((x,y,0))*.4,m*.6+V((x,y,0))*.4+V((0,0,.035)),m+d*.13*h+V((0,0,.02))]);t.flaeche(o,st)
    if reif:
        d=(sp-m).normalized();e=sp+d*.10+V((math.cos(w),math.sin(w),-.6))*.02;p=d.orthogonal().normalized()*.014;r=d.cross(p)
        o=t.ring([sp,sp.lerp(e,.4)+p,sp.lerp(e,.4)+r,sp.lerp(e,.4)-p,sp.lerp(e,.4)-r,e])
        for i in range(4):k=1+(i+1)%4;t.flaeche([o[0],o[1+i],o[k]],GARBE);t.flaeche([o[5],o[k],o[1+i]],GARBE)
for name,reif in(('acker_gruen',False),('acker_reif',True)): # Einheitshöhe 1, das Spiel streckt mit dem Wachstum
    t=Teil(name)
    for f in range(3):
        for i in range(105):halm(t,-2.05+i*.0394+R.uniform(-.015,.015),-.27+f*.27+R.uniform(-.05,.05),R.uniform(.82,1.0),reif)
t=Teil('acker_garbe') # aufgestellte Garbe
for i in range(70):
    w=i*2.4;r=.16*math.sqrt(i/70);t.balken((math.cos(w)*r,math.sin(w)*r,0),(math.cos(w)*r*.35,math.sin(w)*r*.35,.52),.012,.012,GARBE,None,.002);t.balken((math.cos(w)*r*.35,math.sin(w)*r*.35,.50),(math.cos(w)*r*1.25,math.sin(w)*r*1.25,.80),.020,.014,GARBE,None,.003)
t.reif((0,0,.47),(0,0,1),.055,.018,.035,LEDER,12)
# ---------------------------------------------------------------- Fischplatz: Trockengestell und Korb; Wasser liegt bei +y
t=Teil('fisch_gestell')
for x in(-.75,.75):
    for s in(-1,1):t.holz((x,s*.30,0),(x,-s*.05,1.55),.028,.022,DUNKEL,HELL,8,4)
t.holz((-.95,0,1.46),(.95,0,1.46),.026,.024,DUNKEL,HELL,9,5);t.holz((-.8,.16,.62),(.8,.16,.62),.018,.017,DUNKEL,HELL,8,3)
t.dreh((1.15,.05,0),[(0,.01,LEDER),(.17,.0,LEDER),(.215,.16,LEDER),(.205,.30,LEDER),(.185,.30,DUNKEL),(.15,.05,DUNKEL),(0,.04,DUNKEL)],18,.03,9)
for i in range(8):
    t=Teil(f'fisch{i}');x=-.66+i*.19;t.seil([(x,0,1.47),(x,-.012,1.36)],.004)
    pr=[(0,1.36,.0),(.018,1.33,.012),(.040,1.24,.019),(.036,1.14,.016),(.014,1.04,.007),(.045,.975,.004)];rr=[]
    for b,z,d in pr:rr.append(t.ring([(x+b,0,z),(x,-d,z),(x-b,0,z),(x,d,z)]) if b>0 else [t.bm.verts.new((x,0,z))])
    for i2 in range(len(rr)-1):
        for j in range(4):
            k=(j+1)%4
            if len(rr[i2])==1:t.flaeche([rr[0][0],rr[1][k],rr[1][j]],SILBER)
            else:t.flaeche([rr[i2][j],rr[i2][k],rr[i2+1][k],rr[i2+1][j]],SILBER)
t=Teil('angel');t.holz((0,0,-.62),(0,.05,2.0),.014,.004,HELL,HELL,8,10,.02,.02);t.seil([(0,.05,2.0),(0,.72,1.35)],.0022)
t=Teil('sense');t.holz((0,0,-.62),(0,.02,.86),.016,.015,HELL,HELL,10,6,.03,.02)
rr=[]
for i in range(11):
    u=i/10;y=.04+u*.62;z=.86+.10*math.sin(u*2.2)-.10*u;b=.055*(1-u*.85);rr.append(t.ring([(0,y,z+.004),(.006,y,z),(0,y,z-b),(-.006,y,z)]))
for i in range(10):
    for j in range(4):k=(j+1)%4;t.flaeche([rr[i][j],rr[i][k],rr[i+1][k],rr[i+1][j]],EISEN,None,False)
t=Teil('last_korn')
for i in range(3):t.dreh((-.13+.13*i*1.0,-.28+.19*i,.525-.012*i),[(0,0,LEDER),(.12,.0,LEDER),(.155,.12,LEDER),(.13,.27,LEDER),(.05,.33,LEDER),(.07,.39,LEDER),(0,.38,LEDER)],14,.06,7)
t=Teil('last_fisch')
for i in range(9):t.brocken((R.uniform(-.14,.14),R.uniform(-.28,.18)-.03,.585+R.uniform(0,.05)),R.uniform(.06,.09),SILBER,.35,.2)

# ---------------------------------------------------------------- Zeidelstand (O41): drei Klotzbeuten auf einem Lager, Dach aus Schwarten; der Imker steht bei +y
t=Teil('zeidel_stand')
for y in(-.20,.26):t.holz((-1.25,y,.16),(1.25,y,.16),.06,.055)
for x in(-1.05,0,1.05):t.brocken((x,-.20,.05),.13,STEIN,.6);t.brocken((x,.26,.05),.13,STEIN,.6)
for i,x in enumerate((-.80,0,.80)):
    r=.235+.012*(i%2);t.stamm((x,.03,.22),(x+.01,.03,1.20+.05*(i%2)),r,11,14)
    t.balken((x,.03+r*1.05,.40),(x,.03+r*1.05,1.06),.17,.045,HELL,(1,0,0))                       # Beutenbrett vor dem Spalt
    for z in(.52,.94):t.balken((x-.10,.03+r*1.12,z),(x+.10,.03+r*1.12,z),.030,.028,DUNKEL)
    t.balken((x-.035,.03+r*1.12,.735),(x+.035,.03+r*1.12,.735),.016,.012,SCHWARZ,None,.002)     # Flugloch
    t.balken((x-.07,.03+r*1.20,.705),(x+.07,.03+r*1.20,.705),.05,.014,HELL)                    # Anflugbrett
for x in(-1.16,1.16):
    for y in(-.34,.30):t.holz((x,y,0),(x,y,1.42 if y>0 else 1.62),.04,.036)
for y,z in((-.34,1.62),(.30,1.42)):t.holz((-1.34,y,z),(1.34,y,z),.042,.038)
for i in range(11):x=-1.28+i*.256;z=.018*(i%2);t.balken((x,-.66,1.735+z),(x+R.uniform(-.015,.015),.60,1.365+z),.285,.026,DUNKEL if i%3==1 else HELL,(1,0,0))
t=Teil('zeidel_bank')
for x in(-.24,.24):t.balken((1.62+x,.45,0),(1.62+x,.45,.40),.24,.045,DUNKEL,(0,1,0))
t.balken((1.27,.45,.42),(1.97,.45,.42),.30,.045,HELL,(0,1,0))
for i in range(4):
    t=Teil(f'honig_topf{i}');x=1.36+i*.17;y=.40+.09*(i%2)
    t.dreh((x,y,.443),[(0,0,LEHM),(.055,0,LEHM),(.082,.055,LEHM),(.080,.115,LEHM),(.058,.150,LEHM),(.066,.168,LEHM),(.070,.172,LEDER),(.060,.186,LEDER),(0,.196,LEDER)],18,.02,9);t.reif((x,y,.150+.443),(0,0,1),.058,.006,.010,DUNKEL,14)
for i in range(3):
    t=Teil(f'wachs_scheibe{i}');t.dreh((1.44+.20*(i%2),.60-.02*i,.005+.075*(i//2)),[(0,0,GARBE),(.105,0,GARBE),(.115,.02,GARBE),(.105,.066,GARBE),(0,.070,GARBE)],20,.02,8)
t=Teil('wabenmesser');t.holz((0,0,-.30),(0,0,-.02),.017,.015,DUNKEL,HELL,10,4,.006,.02)
t.balken((0,0,-.03),(0,0,.24),.030,.006,EISEN,(0,1,0),.002);t.balken((0,-.012,.235),(0,.065,.250),.022,.006,EISEN,(0,0,1),.002)
t=Teil('biene')
for m,r,st in(((0,.006,0),.0050,DUNKEL),((0,0,0),.0060,GARBE),((0,-.007,0),.0058,DUNKEL)):t.brocken(m,r,st,.85,0)
# ---------------------------------------------------------------- Gerberei (O41): Lohgrube mit Bohlenrand, Schabebaum, Trockengestell; der Gerber steht bei +y
t=Teil('gerb_grube')
for s in(-1,1):
    t.balken((-1.02,s*.62,.10),(1.02,s*.62,.10),.11,.20,DUNKEL,(0,1,0));t.balken((s*.96,-.57,.10),(s*.96,.57,.10),.11,.20,DUNKEL,(1,0,0))
    t.balken((-.98,s*.62,.235),(.98,s*.62,.235),.17,.05,HELL,(0,1,0));t.balken((s*.96,-.70,.236),(s*.96,.70,.236),.17,.052,HELL,(1,0,0))
t.balken((-.91,0,.055),(.91,0,.055),1.13,.09,LEHM,(0,1,0))
t=Teil('gerb_lohe');n=9;g=[]
for i in range(n):g.append(t.ring([(-.90+i*1.8/(n-1),-.56+j*1.12/6,.150+.004*noise.noise((i*.7,j*.8,2))) for j in range(7)]))
for i in range(n-1):
    for j in range(6):t.flaeche([g[i][j],g[i+1][j],g[i+1][j+1],g[i][j+1]],RINDE)
for i in range(70):t.brocken((R.uniform(-.84,.84),R.uniform(-.50,.50),.157),R.uniform(.012,.034),BORKE if i%3 else RINDE,.28)
def haut(t,m,lang,breit,stoff,senkrecht,welle=.03,saat=0):
    # Rohe Haut mit vier Beinlappen und Halsstück, rundum geschlossen
    m=V(m);N=32;um=[]
    for j in range(N):
        w=j*2*math.pi/N;b=.86+.50*max(0,math.cos(4*(w-math.pi/4)))**3+.20*max(0,math.sin(w))**14-.06*math.cos(2*w)+.05*noise.noise((w*2,saat,1));um.append((math.cos(w)*breit*b*.5,math.sin(w)*lang*b*.5))
    def P(x,y,d):
        z=welle*noise.noise((x*3+saat,y*3,saat));return m+(V((x,z+d,y)) if senkrecht else V((x,y,z+d)))
    lagen=[]
    for d in(-.004,.004):lagen.append(([t.bm.verts.new(P(0,0,d))],*[t.ring([P(x*k,y*k,d) for x,y in um]) for k in(.36,.70,1)]))
    for li,l in enumerate(lagen):
        for a in range(3):
            for j in range(N):
                k=(j+1)%N;o=[l[0][0],l[1][j],l[1][k]] if a==0 else [l[a][j],l[a+1][j],l[a+1][k],l[a][k]]
                t.flaeche(o if li else o[::-1],stoff,[(v.co.x,v.co.y+v.co.z) for v in (o if li else o[::-1])])
    for j in range(N):k=(j+1)%N;t.flaeche([lagen[0][3][j],lagen[0][3][k],lagen[1][3][k],lagen[1][3][j]],stoff)
for i,(x,y) in enumerate(((-.42,.05),(.10,-.08),(.50,.10))):t=Teil(f'gerb_haut{i}');haut(t,(x,y,.172+.010*i),.78,.62,LEHM if i%2 else LEDER,False,.05,i+3)
t=Teil('gerb_baum')
for x in(-.17,.17):t.holz((1.55+x*1.3,.62,0),(1.55+x*.6,.40,.84),.036,.032,DUNKEL,HELL,9,4)
t.stamm((1.55,.44,.88),(1.55,-.86,.10),.145,11,12)
haut(t,(1.55,.02,.80),.02,.02,LEDER,False,.0,9)
t=Teil('gerb_gestell')
for x in(-1.02,1.02):
    for s in(-1,1):t.holz((x,-1.05+s*.30,0),(x,-1.05-s*.05,1.62),.032,.026,DUNKEL,HELL,9,5)
t.holz((-1.22,-1.05,1.54),(1.22,-1.05,1.54),.030,.027,DUNKEL,HELL,10,6);t.holz((-1.10,-1.05,.42),(1.10,-1.05,.42),.022,.020,DUNKEL,HELL,9,5)
for i in range(3):
    t=Teil(f'gerb_leder{i}');x=-.68+i*.68;haut(t,(x,-1.02,1.00),.80,.56,LEHM if i==1 else LEDER,True,.07,i+20)
    for s in(-.16,.16):t.seil([(x+s,-1.02,1.36),(x+s*.95,-1.05,1.555)],.005,DUNKEL)
for i in range(3):
    t=Teil(f'gerb_rinde{i}')
    for j in range(7):
        x=-1.55+R.uniform(-.05,.05);y=.34-i*.02+R.uniform(-.03,.03);z=.03+i*.085+.012*j;b=.055+.02*R.random();k=(j-3)*.095;pr=[]
        for q in range(7):w=math.pi*(q/6);pr.append((math.cos(w)*b,math.sin(w)*b*.55))
        a=[t.ring([(x-.36,y+k+u,z+v) for u,v in pr]),t.ring([(x+.36,y+k+u*1.05,z+v) for u,v in pr])];c=[t.ring([(x-.36,y+k+u*.82,z+v-.010) for u,v in pr]),t.ring([(x+.36,y+k+u*.86,z+v-.010) for u,v in pr])]
        for q in range(6):t.flaeche([a[0][q],a[1][q],a[1][q+1],a[0][q+1]],BORKE,None,False);t.flaeche([c[0][q+1],c[1][q+1],c[1][q],c[0][q]],HELL,None,False)
        for e in(0,1):
            for q in range(6):t.flaeche([a[e][q],a[e][q+1],c[e][q+1],c[e][q]],HELL,None,False)

# ---------------------------------------------------------------- Ausgabe
def netz(bm):
    me=bpy.data.meshes.new('x');bm.to_mesh(me);return me
def stufen(teil):
    bm=teil.bm;bmesh.ops.recalc_face_normals(bm,faces=bm.faces);aus=[]
    for ziel in(1,.42,.14):
        me=netz(bm);ob=bpy.data.objects.new(teil.name,me);bpy.context.collection.objects.link(ob)
        for f in FARBE:me.materials.append(None)
        if ziel<1:
            m=ob.modifiers.new('d','DECIMATE');m.ratio=max(ziel,min(1,24/max(1,len(me.polygons))));
        tri=ob.modifiers.new('t','TRIANGULATE');dg=bpy.context.evaluated_depsgraph_get();e=ob.evaluated_get(dg);m2=bpy.data.meshes.new_from_object(e)
        aus.append(m2);bpy.data.objects.remove(ob)
    return aus
def schreibe(f,me):
    me.calc_loop_triangles();uv=me.uv_layers[0].data;nr={};vs=[];ix={}
    norm=me.corner_normals
    for t in me.loop_triangles:
        for li in t.loops:
            l=me.loops[li];p=me.vertices[l.vertex_index].co;n=norm[li].vector;u=uv[li].uv
            # Unity: x, z oben, y nach vorn. Der Tausch zweier Achsen dreht die Händigkeit, daher Dreiecke umdrehen.
            key=(round(p.x,5),round(p.z,5),round(p.y,5),round(n.x,3),round(n.z,3),round(n.y,3),round(u[0],4),round(u[1],4))
            if key not in nr:nr[key]=len(vs);vs.append(key)
            ix.setdefault(t.material_index,[]).append(nr[key])
    f.write(struct.pack('<ii',len(vs),len(ix)))
    for v in vs:f.write(struct.pack('<8f',*v))
    for st,l in sorted(ix.items()):
        l=[x for i in range(0,len(l),3) for x in(l[i],l[i+2],l[i+1])];f.write(struct.pack('<ii',st,len(l)));f.write(struct.pack(f'<{len(l)}i',*l))
    return sum(map(len,ix.values()))//3
for o in list(bpy.data.objects):bpy.data.objects.remove(o)
lod={n:stufen(t) for n,t in teile.items()}
with open(ZIEL,'wb') as f:
    f.write(b'ASWK');f.write(struct.pack('<ii',1,len(lod)))
    for n,ms in lod.items():
        b=n.encode();f.write(struct.pack('<i',len(b)));f.write(b);z=[schreibe(f,m) for m in ms];print('TEIL',n,z)
if BILD:
    sc=bpy.context.scene;mats=[]
    for i,c in enumerate(FARBE):
        m=bpy.data.materials.new(f's{i}');m.use_nodes=True;b=m.node_tree.nodes['Principled BSDF'];b.inputs['Base Color'].default_value=(*c,1);b.inputs['Roughness'].default_value=.45 if i==EISEN else .85;b.inputs['Metallic'].default_value=.8 if i==EISEN else 0
        if i==GLUT:b.inputs['Emission Color'].default_value=(1,.3,.05,1);b.inputs['Emission Strength'].default_value=4
        mats.append(m)
    def setze(n,ort=(0,0,0),dreh=0,mass=None):
        o=bpy.data.objects.new(n,lod[n][0]);bpy.context.collection.objects.link(o);o.location=ort;o.rotation_euler=(0,0,dreh)
        if mass:o.scale=mass
        for i,m in enumerate(mats):o.data.materials[i]=m
    def gruppe(p,namen):
        for n in namen:setze(n,p)
    gruppe((0,0,0),['holz_bock']+[f'holz_lage{i}' for i in range(4)]);gruppe((4.2,0,0),['meiler_platz','meiler_decke']+[f'kohle_haufen{i}' for i in range(4)]);gruppe((8.4,0,0),['meiler_platz','meiler_holz'])
    gruppe((0,-5,0),['grube_bau']+[f'erz_haufen{i}' for i in range(4)]);setze('grube_haspel',(0,-5,1.56));setze('grube_kuebel',(0,-5,.75))
    gruppe((4.2,-5,0),['ofen_bau','ofen_glut','ofen_balg_fuss']+[f'eisen_barren{i}' for i in range(6)]);setze('ofen_balg_unten',(4.9,-5,.29));setze('ofen_balg_oben',(4.9,-5,.50));setze('ofen_balg_leder',(4.9,-5,.29),0,(1,1,.21))
    gruppe((8.4,-5,0),['gestell','gestell_waffe']+[f'gestell_eisen{i}' for i in range(6)]+[f'gestell_werkzeug{i}' for i in range(3)])
    for i,l in enumerate(('last_holz','last_erz','last_kohle','last_eisen')):p=(-.5+i*2,-9,0);gruppe(p,['karre',l]);setze('karre_rad',(p[0],p[1]+.62,.28))
    [setze('acker_erde',(16,-9+i*1.02,0)) for i in range(5)];[setze('acker_reif',(16,-9+i*1.02,.04),0,(1,1,.95)) for i in range(2)];[setze('acker_gruen',(16,-9+i*1.02,.04),0,(1,1,.4)) for i in(2,3)];setze('acker_garbe',(16,-4.9,0));gruppe((16,-12,0),['fisch_gestell']+[f'fisch{i}' for i in range(5)]);setze('angel',(18.2,-12,.7));setze('sense',(18.6,-12,.7));gruppe((9,-9,0),['huette']);gruppe((11.5,-8,0),['stumpf'])
    gruppe((24,0,0),['zeidel_stand','zeidel_bank']+[f'honig_topf{i}' for i in range(4)]+[f'wachs_scheibe{i}' for i in range(3)]);gruppe((29,0,0),['gerb_grube','gerb_lohe','gerb_baum','gerb_gestell']+[f'gerb_haut{i}' for i in range(3)]+[f'gerb_leder{i}' for i in range(3)]+[f'gerb_rinde{i}' for i in range(3)]);setze('wabenmesser',(26.4,1.2,.6))
    bpy.ops.mesh.primitive_plane_add(size=60,location=(4,-4,0));g=bpy.context.object;m=bpy.data.materials.new('g');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.13,.15,.07,1);g.data.materials.append(m)
    s=bpy.data.lights.new('s','SUN');s.energy=4;so=bpy.data.objects.new('s',s);so.rotation_euler=(.8,.25,.5);bpy.context.collection.objects.link(so)
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;nt=w.node_tree;nt.nodes.clear();bg=nt.nodes.new('ShaderNodeBackground');bg.inputs[0].default_value=(.45,.55,.7,1);bg.inputs[1].default_value=.7;nt.links.new(bg.outputs[0],nt.nodes.new('ShaderNodeOutputWorld').inputs[0])
    sc.render.engine='BLENDER_EEVEE';sc.render.resolution_x=1600;sc.render.resolution_y=900
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));bpy.context.collection.objects.link(cam);sc.camera=cam
    for nr,(ort,ziel,lin) in enumerate((((4.2,-10.5,4.6),(4.2,-.6,.5),32),((4.2,-10.8,3.2),(4.2,-5,.6),34),((4.6,-14.2,3.2),(4.6,-8.8,.5),34),((16.5,-16,3.6),(16.5,-9.5,.4),34),((24.4,4.6,2.0),(24.2,0,.7),38),((29.3,4.8,2.6),(29,-.2,.5),36))):
        cam.location=ort;cam.rotation_euler=(V(ziel)-V(ort)).to_track_quat('-Z','Y').to_euler();cam.data.lens=lin;sc.render.filepath=f'{BILD}/werkstatt{nr}.png';bpy.ops.render.render(write_still=True)
