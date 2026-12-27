"""Einrichtung der Versunkenen Mühle (O158). Ein gemeinsamer Kartensatz, je Stück drei Stufen, Format Buehne/Dinge.cs.
KERNE=8 bash lauf.sh muehle.py [--vorschau]   schreibt nach MUEHLZIEL (Probeordner), danach muehlheute.py.
Meter, oben z, Schauseite -y; Ursprünge wie die alten Knoten in Spiel/Muehlenwelt.cs, Maße siehe Doku/Wo-ist-was/muehle-einrichtung.md."""
import sys,os
HIER=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HIER,HIER+'/../../Modelle']
from dorfgeraet import *
import ding
ARB=Z+'/Pruefung/haeuser-arbeit';ZIELORT=os.environ.get('MUEHLZIEL',ARB+'/muehle-neu')
STUECKE=dict(mahlstein=(7500,2200,700),muehlrad=(9500,2800,900),radwelle=(3800,1300,450),radlager=(2600,900,300),drehkreuz_fuss=(3200,1000,320),drehkreuz=(3200,1000,320),muehltruhe=(7500,2200,700),muehltruhe_deckel=(5500,1600,500),wandstaender=(2400,800,260))
PLATZ={n:i*7. for i,n in enumerate(STUECKE)}
def ort(k,welt,n):return k.streck(welt,(1,1,1),(-PLATZ[n],0,0))
def oben(k):return k.n('SeparateXYZ',[k.n('NewGeometry').outputs['Normal']]).outputs[2]
# ---------------------------------------------------------------- Stoffe
def algen(k,c,R,p,staerke):
    m=k.mal(staerke,k.stufe(k.rausch(p,7,5,.62),.40,.60));c=k.misch(k.mal(m,.85),c,(.030,.048,.012));c=k.misch(k.mal(m,k.mal(k.stufe(k.rausch(p,46,3,.6),.48,.64),.6)),c,(.085,.110,.030));return c,k.plus(R,k.mal(m,.16))
def nassrad(k,c,R,h,lage,welt): # Algen und Schlamm sitzen außen am Rad, innen ist es nur feucht
    p=ort(k,welt,'muehlrad');r=k.n('VectorMath',[k.streck(p,(0,1,1))],operation='LENGTH').outputs['Value'];w=k.rausch(p,2.6,4,.6)
    c=k.misch(k.mal(k.stufe(w,.42,.62),.55),c,(.030,.021,.014));R=k.r('SUBTRACT',R,k.mal(k.stufe(k.rausch(p,4,3),.45,.60),.22));c,R=algen(k,c,R,p,k.stufe(k.plus(r,k.mal(k.plus(w,-.5),.7)),1.62,2.12))
    kalk=k.mal(k.stufe(k.rausch(p,13,5,.65),.60,.70),k.stufe(r,1.7,2.0));return k.misch(k.mal(kalk,.42),c,(.24,.225,.19)),R,h
def nassfuss(n,hoch):
    """Schlamm und Algen unten, heller Rand auf Fluthöhe, Läufer darüber."""
    def f(k,c,R,h,lage,welt):
        p=ort(k,welt,n);z=teilen(k,p)[2];w=k.plus(k.rausch(p,5,4,.6),-.5);z1=k.plus(z,k.mal(w,.16))
        c=k.misch(k.mal(k.stufe(k.rausch(p,3.4,4,.55),.42,.62),.5),c,(.040,.030,.021));nass_=k.stufe(z1,hoch+.02,hoch-.10);c=k.misch(k.mal(nass_,.68),c,(.030,.024,.016));R=k.r('SUBTRACT',R,k.mal(nass_,.20))
        c=k.misch(k.mal(k.mal(k.stufe(z1,hoch-.015,hoch+.005),k.stufe(z1,hoch+.050,hoch+.015)),k.mal(k.stufe(k.rausch(p,11,5,.65),.36,.54),.62)),c,(.24,.215,.165))
        c,R=algen(k,c,R,p,k.stufe(z1,hoch*.75,hoch*.10));return c,R,h
    return f
def mehlstein(k,c,R,h,lage,welt):
    p=ort(k,welt,'mahlstein');z=teilen(k,p)[2];o=oben(k);c=k.misch(k.mal(k.stufe(k.rausch(p,5,5,.6),.44,.64),.5),c,(.115,.098,.078))
    por=k.stufe(k.rausch(p,38,4,.6),.60,.68);c=k.misch(k.mal(por,.55),c,(.050,.043,.035));h=k.r('SUBTRACT',h,k.mal(por,.55))
    mehl=k.mal(k.stufe(o,.35,.95),k.stufe(k.rausch(p,6.5,5,.62),.36,.60));spur=k.mal(k.mal(k.stufe(k.rausch(k.streck(p,(16,16,1.4)),1,4,.6),.52,.70),k.stufe(z,.42,.62)),.42)
    c=k.misch(k.mal(k.r('MAXIMUM',mehl,spur),.80),c,(.52,.48,.40));z1=k.plus(z,k.mal(k.plus(k.rausch(p,6,4,.6),-.5),.14));c=k.misch(k.mal(k.stufe(z1,.40,.18),.70),c,(.042,.036,.026));c,R=algen(k,c,R,p,k.mal(k.stufe(z1,.26,.02),.9));return c,R,h
def rostig(n):
    def f(k,c,R,h,lage,welt):
        p=ort(k,welt,n);r=k.stufe(k.rausch(p,11,6,.65),.42,.60);c=k.misch(k.mal(r,.72),c,(.135,.044,.016));c=k.misch(k.mal(k.stufe(k.rausch(p,24,4,.6),.58,.70),.5),c,(.26,.095,.030));return c,k.plus(R,k.mal(r,.28)),h
    return f
def griffig(k,c,R,h,lage,welt): # die Hände haben die Enden blank gerieben
    p=ort(k,welt,'drehkreuz');r=k.n('VectorMath',[k.streck(p,(1,1,0))],operation='LENGTH').outputs['Value'];g=k.mal(k.stufe(k.plus(r,k.mal(k.plus(k.rausch(p,9,3),-.5),.2)),.50,.68),.55);return k.misch(g,c,(.30,.19,.105)),k.r('SUBTRACT',R,k.mal(g,.45)),h
def truhalt(n):
    def f(k,c,R,h,lage,welt):
        p=ort(k,welt,n);c=k.misch(k.mal(k.stufe(k.rausch(p,4.5,5,.6),.42,.62),.55),c,(.050,.032,.020));z1=k.plus(teilen(k,p)[2],k.mal(k.plus(k.rausch(p,8,4,.6),-.5),.12))
        if n=='muehltruhe':c=k.misch(k.mal(k.stufe(z1,.20,.02),.75),c,(.036,.029,.019));c,R=algen(k,c,R,p,k.mal(k.stufe(z1,.16,.0),.8))
        return c,R,h
    return f
# Zeichnung aus den eigenen Material-Maker-Karten (muehlstoffe.py): Farbe als Verhältnis zum Mittel, damit die Töne unten gelten bleiben.
KARTEN=os.environ.get('MMKARTEN',ARB+'/mm');_karte={}
def karte(n):
    if n not in _karte:
        def lade(k):
            im=bpy.data.images.load(f'{KARTEN}/muehle_{n}_{k}.png');im.colorspace_settings.name='Non-Color';a=np.empty(im.size[0]*im.size[1]*4,np.float32);im.pixels.foreach_get(a);a=a.reshape(im.size[1],im.size[0],4);bpy.data.images.remove(im);return a
        f=lade('albedo')[...,:3]**2.2;f=np.clip(f/f.mean((0,1)),0,4);w=np.ones_like(f);h=lade('height')[...,0];r=1-lade('maskmap')[...,3];w[...,0]=h-h.mean()+.5;w[...,1]=r-r.mean()+.5;_karte[n]=[]
        for s,d in(('Farbe',f/4),('Werk',w)):
            g=d.shape[0];im=bpy.data.images.new(f'mm {n} {s}',g,g,float_buffer=True,is_data=True);a=np.ones((g,g,4),np.float32);a[...,:3]=d;im.pixels.foreach_set(a.ravel());im.update();_karte[n].append(im)
    return _karte[n]
def mitkarte(n,kachel,stark,tiefe,zusatz):
    def f(k,c,R,h,lage,welt):
        x,y,z=teilen(k,lage);t=k.attr('ton').outputs['Fac'];v=k.n('CombineXYZ',[k.plus(k.mal(x,1/kachel),k.mal(t,7.31)),k.plus(k.mal(k.plus(y,z),1/kachel),k.mal(t,3.77)),0.]).outputs[0];A,B=karte(n)
        q=lambda im:k.n('TexImage',[v],image=im,extension='REPEAT',interpolation='Cubic').outputs[0];c=k.misch(stark,c,k.n('VectorMath',[k.n('VectorMath',[c,q(A)],operation='MULTIPLY').outputs[0],(4,4,4)],operation='MULTIPLY').outputs[0])
        w=k.n('SeparateColor',[q(B)]).outputs;h=k.plus(k.mal(h,.45),k.mal(k.plus(w[0],-.275),tiefe));R=k.plus(R,k.mal(k.plus(w[1],-.5),.7));return zusatz(k,c,R,h,lage,welt) if zusatz else (c,R,h)
    return f
_stoff=stoff
def stoff(name,grund,zweit,art,*a,zusatz=None,**e):
    w=dict(holz=('altholz',1.,.85,1.),metall=('eisen',.5,.75,1.2),stein=('muehlstein',.8,.9,1.1)).get(art)
    _stoff(name,grund,zweit,art,*a,zusatz=mitkarte(*w,zusatz) if w and 'ohne' not in KARTEN else zusatz,**e)
MS=512;_y,_x=np.mgrid[0:MS,0:MS];_x=(_x+.5)/MS*1.4-.7;_y=(_y+.5)/MS*1.4-.7;_r=np.hypot(_x,_y);_a=np.arctan2(_y,_x);feld=np.zeros((MS,MS))
for j in range(10): # Haue: zehn Viertel mit je vier Furchen, wie ein geschärfter Läufer
    m=(j+.5)*2*PI/10;d=np.angle(np.exp(1j*(_a-m)));q=np.abs(d)<PI/10+.002;quer=_r*np.sin(d+PI/10)
    for f in(.010,.095,.180,.265):feld=np.maximum(feld,q*np.exp(-((quer-f)/.0095)**2))
feld*=np.clip((_r-.13)/.03,0,1)*np.clip((.665-_r)/.04,0,1)
stoff('Mahlstein',lin(0x9a9284),lin(0x686153),'stein',.93,0,kante=lin(0xb9b1a0),kante_k=.5,schmutz_k=.75,relief=.0070,rund=.007,ton=.12,weite=.06,zusatz=mehlstein)
stoff('Mahlflaeche',lin(0xa29a8b),lin(0x736b5d),'stein',.93,0,kante=lin(0xb9b1a0),kante_k=.4,schmutz_k=.85,relief=.0050,rund=.006,ton=.1,weite=.04,zusatz=mehlstein,muster=(feld,(-.7,-.7,.7,.7),-.013,lin(0x453e33),None))
stoff('Radholz',lin(0x6d5640),lin(0x35281c),'holz',.62,0,kante=lin(0x8d7356),kante_k=.5,schmutz=(.012,.009,.006),schmutz_k=.9,relief=.0036,rund=.005,ton=.42,weite=.07,zusatz=nassrad)
for n,h_ in(('radlager',1.0),('drehkreuz_fuss',.62),('wandstaender',.45)):stoff('Holz '+n,lin(0x7d6349),lin(0x3f3022),'holz',.74,0,kante=lin(0xa58763),kante_k=.65,schmutz=(.014,.010,.006),schmutz_k=.85,relief=.0040,rund=.006,ton=.25,weite=.06,zusatz=nassfuss(n,h_));stoff('Sockel '+n,lin(0x85807a),lin(0x514d48),'stein',.9,0,kante=lin(0xa39d92),kante_k=.5,schmutz_k=.8,relief=.0080,rund=.010,ton=.2,weite=.06,zusatz=nassfuss(n,h_))
stoff('Wellenholz',lin(0x725a43),lin(0x382b1f),'holz',.66,0,kante=lin(0x94795a),kante_k=.5,schmutz_k=.9,relief=.0040,rund=.006,ton=.2,weite=.06)
stoff('Griffholz',lin(0x86684a),lin(0x4a3625),'holz',.70,0,kante=lin(0xb08d63),kante_k=.6,schmutz_k=.85,relief=.0024,rund=.005,ton=.25,weite=.05,zusatz=griffig)
stoff('Spindelholz',lin(0x86694b),lin(0x4b3726),'holz',.78,0,kante=lin(0xb39672),kante_k=.6,schmutz_k=.8,relief=.0030,rund=.006,ton=.2,weite=.05)
for n in('muehltruhe','muehltruhe_deckel'):stoff('Bohle '+n,lin(0x754f33),lin(0x3b2618),'holz',.66,0,kante=lin(0xa97f55),kante_k=.75,schmutz=(.012,.008,.005),schmutz_k=.9,relief=.0024,rund=.004,ton=.30,weite=.045,zusatz=truhalt(n))
for n in STUECKE:stoff('Eisen '+n,lin(0x57504b),lin(0x322d2a),'metall',.52,.86,kante=lin(0xa39a90),kante_k=.6,schmutz=(.045,.018,.008),schmutz_k=.75,relief=.0018,mass=.7,rund=.003,ton=.18,weite=.03,zusatz=rostig(n))
# ---------------------------------------------------------------- Bauteile
def scheibe(b,r,z0,z1,st,oben_,saat,loch=.0,n=40,rauh=.010):
    """Behauener Stein: unrunder Mantel, gebrochene Kante mit Ausbrüchen, Oberseite eigener Stoff."""
    def rr(a,z):x,y=math.cos(a),math.sin(a);aus=max(0,nn(x*3.1+saat,y*3.1,z*7)-.22)*.085;return r+rauh*nn(x*2.3,y*2.3,z*4+saat)+rauh*.5*nn(x*8,y*8,z*11+saat)-aus
    H=z1-z0;K=[(0,-.010),(.04,0),(.25,0),(.5,.003),(.75,0),(.93,0),(1,-.016)]
    def mantel(u,v):t,d=K[round(v*6)];a=u*2*PI;return kreis(rr(a,z0+H*t)+d,a,z0+H*t)
    b.flaeche(mantel,n,6,st,lage=lambda u,v:(u*2*PI*r,v*H+saat,0),ton=.5)
    def deck(u,v):a=u*2*PI;q=(rr(a,z1)-.016)*(1-v)+loch*v;return kreis(q,a,z1+(0 if v==0 else .004*nn(q*math.cos(a)*5,q*math.sin(a)*5,saat)))
    b.flaeche(deck,n,6,oben_,lage=lambda u,v:(deck(u,v)[0],deck(u,v)[1],0),ton=.5)
    if loch:b.flaeche(lambda u,v:kreis(loch,u*2*PI,z1-.16*v),n//2,1,st,lage=lambda u,v:(u*.5,v*.2,3),ton=.4)
    return rr
def ringum(b,rr,r,z,br,st,naht,d=.012):
    """Eisenring, der dem unrunden Stein folgt; nur tiefe Ausbrüche überspannt er."""
    P=[(0,-.006),(.06,d),(.94,d),(1,-.006)];n=40;R=lambda a:max([r-.02]+[rr(a+k*PI/40,z+j*br) for k in(-1,0,1) for j in(-1,0,1)])
    b.flaeche(lambda u,v:kreis(R(u*2*PI)+P[round(v*3)][1],u*2*PI,z-br/2+br*P[round(v*3)][0]),n,3,st,lage=lambda u,v:(u*4.2,v*br+naht,0),ton=.5)
    b.flaeche(lambda u,v:kreis(R(naht+(u-.5)*.16)+(d*1.9 if v in(1/3,2/3) or .2<v<.8 else 0),naht+(u-.5)*.16,z-br/2+.004+(br-.008)*P[round(v*3)][0]),6,3,st,lage=lambda u,v:(u*.11,v*br+naht+2,0),ton=.6)
    for s in(-1,1):a=naht+s*.045;nagel(b,kreis(R(a)+d*1.9,a,z),kreis(1,a,0),.010,st)
def ring(b,r,z,br,st,naht=0,d=.007):fassreif(b,lambda q:r,z,br,st,d,naht)
def mahlstein():
    b=neu('mahlstein');E='Eisen mahlstein';u=scheibe(b,.665,-.05,.50,'Mahlstein','Mahlstein',2.);o=scheibe(b,.645,.540,.90,'Mahlstein','Mahlflaeche',9.,.125);b.flaeche(lambda u,v:kreis(.60,u*2*PI,.49+.07*v),32,1,'Mahlstein',lage=lambda u,v:(u*3.9,v*.07,5),ton=.1)
    ringum(b,o,.645,.80,.055,E,4.3);ringum(b,o,.645,.625,.050,E,1.2);ringum(b,u,.665,.36,.050,E,5.2)
    # Haue: Eisenkreuz über dem Auge, darin die Spindel
    for a in(.4,.4+PI/2):d=Vector((math.cos(a),math.sin(a),0));brett(b,-d*.24+O_*.913,d*.24+O_*.913,.050,.022,E,n=2,stoss=0,krumm=0);[nagel(b,d*(s*.21)+O_*.924,(0,0,1),.011,E) for s in(-1,1)]
    brett(b,(0,0,.86),(0,0,4.02),.150,.150,'Spindelholz',oben=(0,1,0),n=9,stoss=.004,krumm=.010,fase=.026)
    for z,h in((.99,.055),(1.50,.04),(3.72,.055)):
        q=.080;P=[(-q+.02,-q),(q-.02,-q),(q,-q+.02),(q,q-.02),(q-.02,q),(-q+.02,q),(-q,q-.02),(-q,-q+.02)];v=[(x*s,y*s,z+dz) for dz,s in((-h/2,.97),(-h/2,1.06),(h/2,1.06),(h/2,.97)) for x,y in P];b.netz(v,[[j*8+k,j*8+(k+1)%8,(j+1)*8+(k+1)%8,(j+1)*8+k] for j in range(3) for k in range(8)],E)
    # Warze und Hebeöse am Läufer
    for a in(1.9,1.9+PI):d=Vector((math.cos(a),math.sin(a),0));w=O_;b.rohr([d*.47+d*(.045*math.cos(t))+w*(.905+.050*math.sin(t)) for t in np.linspace(-.25,PI+.25,11)],.010,E,7)
    return b
def radpunkt(x,r,a):return Vector((x,math.sin(a)*r,math.cos(a)*r))
def felge(b,x,a0,a1,r0,r1,d,st):
    m=7;f=.008;P=[(r0+f,-d),(r1-f,-d),(r1,-d+f),(r1,d-f),(r1-f,d),(r0+f,d),(r0,d-f),(r0,-d+f)];sa=b.r.random()*40;v=[];lg=[]
    for i in range(m+1):
        a=a0+(a1-a0)*i/m+(.002 if i==0 else -.002 if i==m else 0)
        for k in range(9):r,q=P[k%8];v.append(radpunkt(x+q+.003*nn(i*.8,k%8,sa),r+.006*nn(i*.7,sa,k%8*.6),a));lg.append((a*2+sa,k*.045,0))
    t=b.r.random();b.netz(v,[[i*9+k,i*9+k+1,(i+1)*9+k+1,(i+1)*9+k][::-1] for i in range(m) for k in range(8)],st,lg,t,True)
    for i in(0,m):b.netz([v[i*9+k] for k in range(8)],[list(range(8))[::-1 if i else 1]],st,None,t)
def muehlrad():
    """Ein Drittel des Rades um die x-Achse, Ursprung in der Achse; das Spiel stellt es dreimal auf."""
    b=neu('muehlrad');H='Radholz';E='Eisen muehlrad';g=PI/180
    for s in(-1,1):
        x=s*.70
        for i in range(4):
            a=(15+30*i)*g;t=Vector((0,math.cos(a),-math.sin(a)));brett(b,radpunkt(x,.20,a),radpunkt(x,1.93,a),.135,.078,H,oben=(1,0,0),n=5,stoss=0,krumm=.007,fase=.009)
            brett(b,radpunkt(x,2.09,a),radpunkt(x,2.150,a),.080,.045,H,oben=(1,0,0),n=1,stoss=.004);nagel(b,radpunkt(x+s*.056,1.93,a)+t*.03,(s,0,0),.015,E);nagel(b,radpunkt(x+s*.056,2.03,a)-t*.03,(s,0,0),.015,E)
            felge(b,x,a-15*g,a+15*g,1.85,2.11,.052,H)
            # Eisenlasche über dem Stoß der Felgen
            c=a+15*g;tt=Vector((0,math.cos(c),-math.sin(c)));q=radpunkt(x+s*.056,1.98,c);brett(b,q-tt*.17,q+tt*.17,.062,.012,E,oben=(s,0,0),n=1,stoss=0,krumm=0,fase=.003)
            for k in(-.13,-.05,.05,.13):nagel(b,q+tt*k+Vector((s*.006,0,0)),(s,0,0),.013,E)
    for i in range(8):
        a=(7.5+15*i)*g;t=Vector((0,math.cos(a),-math.sin(a)))
        for r,w in((2.025,.20),(2.245,.225)):
            if i==5 and r>2.1:brett(b,radpunkt(-.78,r,a)+t*.0,radpunkt(.33,r,a),w,.036,H,oben=t,n=3,stoss=.06,krumm=.006);continue # eine Schaufel ist abgebrochen
            brett(b,radpunkt(-.78,r,a),radpunkt(.78,r,a),w,.036,H,oben=t,n=4,stoss=.016,krumm=.007)
        c=a+7.5*g;tc=Vector((0,math.cos(c),-math.sin(c)));brett(b,radpunkt(-.645,1.835,c),radpunkt(.645,1.835,c),.455,.030,H,oben=radpunkt(0,1,c),n=3,stoss=.008,krumm=.006)
        for x in(-.62,.62):brett(b,radpunkt(x,2.13,a)+t*.030,radpunkt(x,2.33,a)+t*.030,.050,.022,E,oben=t,n=1,stoss=0,krumm=0,fase=.003);[nagel(b,radpunkt(x,r,a)+t*.042,t,.011,E) for r in(2.17,2.29)]
    return b
def radwelle():
    b=neu('radwelle');H='Wellenholz';E='Eisen radwelle'
    alt=b.M;b.M=Matrix.Rotation(PI/2,4,'Y') # z der Teile liegt auf der Radachse x
    def walze(r,z0,z1,st,n=12,rau=.006,m=8):
        def fn(u,v):a=u*2*PI;f=.012 if v in(0,1) else 0;x,y=math.cos(a),math.sin(a);return kreis(r-f+rau*nn(x*2,y*2,z0+v*3),a,z0+(z1-z0)*v)
        b.flaeche(fn,n,m,st,lage=lambda u,v:(v*(z1-z0),u*2*PI*r,0),ton=.5)
        for z,u in((z0,-1),(z1,1)):b.netz([kreis(r-.012,i/n*2*PI,z) for i in range(n)],[list(range(n))[::u]],st,None,.4)
    walze(.20,-1.10,1.14,H,14)
    for s in(-1,1):
        walze(.33,s*.70-.10,s*.70+.10,H,24,.004,2)
        for z in(s*.70-.075,s*.70+.075):ring(b,.330,z,.034,E,1+z)
        for i in range(8):a=i*PI/4+.2;nagel(b,kreis(.255,a,s*.80 if s>0 else -.80),(0,0,s),.018,E)
    for z in(-1.02,-.35,.35,1.06):ring(b,.200,z,.045,E,z*3)
    walze(.062,1.10,1.50,E,16,.001,2);walze(.062,-1.24,-1.06,E,16,.001,2);b.M=alt;return b
def radlager():
    """Bock vor dem Rad, Achse auf 2,35 m; Ursprung am Boden."""
    b=neu('radlager');H='Holz radlager';E='Eisen radlager';S='Sockel radlager';b.kasten((0,0,.05),(.52,.62,.26),S,fase=.03,seg=2,wellig=.008)
    brett(b,(0,0,.15),(0,0,2.20),.30,.30,H,oben=(0,1,0),n=7,stoss=0,krumm=.008,fase=.022)
    for s in(-1,1):brett(b,(0,s*.40,.10),(0,s*.10,1.28),.13,.11,H,oben=(1,0,0),n=3,stoss=.01,krumm=.006,fase=.010)
    brett(b,(0,-.30,2.235),(0,.30,2.235),.28,.13,H,n=2,stoss=.012,fase=.014) # Lagerbalken
    b.rohr([Vector((0,.085*math.cos(t),2.35+.085*math.sin(t))) for t in np.linspace(-PI*.02,PI*1.02,13)],.030,E,8,flach=2.2);b.kasten((0,0,2.312),(.20,.20,.030),E,fase=.006)
    for s in(-1,1):brett(b,(0,s*.08,2.318),(0,s*.24,2.318),.085,.018,E,n=1,stoss=0,krumm=0);[nagel(b,(x,s*.19,2.328),(0,0,1),.015,E) for x in(-.022,.022)]
    for z in(.42,1.36,2.02):b.kasten((0,0,z),(.322,.322,.05),E,fase=.006);[nagel(b,(s*.162,.07*u,z),(s,0,0),.012,E) for s in(-1,1) for u in(-1,1)]
    return b
def drehkreuz_fuss():
    b=neu('drehkreuz_fuss');H='Holz drehkreuz_fuss';E='Eisen drehkreuz_fuss';R=lambda z:.292-.075*min(1,max(0,z/.9))
    scheibe(b,.40,-.10,.085,'Sockel drehkreuz_fuss','Sockel drehkreuz_fuss',4.,n=22,rauh=.016)
    n=8
    for i in range(n): # Ständer aus acht Bohlen
        a0,a1=i/n*2*PI,(i+1)/n*2*PI;t=b.r.random();o=b.r.uniform(0,4);W=[(a0,-.010),(a0+.05,0),((a0+a1)/2,.003),(a1-.05,0),(a1,-.010)];m=6;v=[kreis(R(.07+.87*j/m)+d+.004*nn(i*3,j),a,.07+.87*j/m) for j in range(m+1) for a,d in W]
        b.netz(v,[[j*5+k,j*5+k+1,(j+1)*5+k+1,(j+1)*5+k] for j in range(m) for k in range(4)],H,[(.87*j/m+o,(a-a0)*.25+t*9,0) for j in range(m+1) for a,d in W],t,True)
    fassreif(b,lambda z:R(z)+.002,.20,.050,E,.007,1.);fassreif(b,lambda z:R(z)+.002,.66,.045,E,.007,3.7)
    b.dreh([(.02,1.022),(.255,1.022),(.268,1.010),(.268,.905),(.255,.895),(.20,.895)][::-1],E,28);[nagel(b,kreis(.268,i*PI/4,.955),kreis(1,i*PI/4,0),.014,E) for i in range(8)];return b
def drehkreuz():
    b=neu('drehkreuz');H='Griffholz';E='Eisen drehkreuz';b.dreh([(.17,-.028),(.198,-.020),(.202,.03),(.198,.125),(.182,.150),(.075,.156)],H,24);ring(b,.202,.112,.034,E,.9);ring(b,.202,-.004,.026,E,3.)
    b.dreh([(.085,.150),(.085,.166),(.074,.174),(.040,.176),(.040,.205),(.030,.212),(.0005,.213)],E,16)
    for i in range(4):
        d=Vector(kreis(1,i*PI/2+PI/2,0));q=Vector((-d.y,d.x,0));sa=i*7.;b.rohr([d*r+O_*(.052+.006*nn(r*3,sa))+q*(.010*nn(r*2.2,sa+4)) for r in np.linspace(.12,.945,9)],lambda t:.053-.013*min(1,t*1.3),H,12);b.kugel(d*.948+O_*(.052+.006*nn(.948*3,sa))+q*(.010*nn(.948*2.2,sa+4)),.054,H,12,(.9,.9,.95))
        b.rohr([d*r+O_*.052 for r in(.205,.250)],.060,E,12);b.rohr([d*r+O_*.052 for r in(.800,.822)],.049,E,12)
    return b
def lasche(b,pts,br,st,d,niet,quer,E):
    """Eisenband entlang von Punkten mit Nieten."""
    band(b,pts,quer,br,st,d,max(4,len(pts)*3))
def muehltruhe():
    b=neu('muehltruhe');H='Bohle muehltruhe';E='Eisen muehltruhe';w,t,h=.60,.38,.62
    for z in(.118,.322,.526):
        for s in(-1,1):brett(b,(-w,s*(t-.018),z),(w,s*(t-.018),z),.202,.036,H,oben=(0,s,0),n=5,stoss=.003,krumm=.003);brett(b,(s*(w-.018),-t+.036,z),(s*(w-.018),t-.036,z),.202,.036,H,oben=(s,0,0),n=3,stoss=0,krumm=.002)
    for y in(-.23,0,.23):brett(b,(-w+.03,y,.040),(w-.03,y,.040),.232,.026,H,n=2,stoss=0)
    for y in(-.255,-.085,.085,.255):brett(b,(-w+.036,y,.485),(w-.036,y,.485),.166,.016,H,n=3,stoss=0) # Einlegeboden über der höchsten Flut (0,43 m)
    for x in(-.50,.50):brett(b,(x,-t-.005,.004),(x,t+.005,.004),.10,.034,H,n=1)
    Y=t+.004
    for x in(-.45,.45):
        for s in(-1,1):brett(b,(x,s*Y,.012),(x,s*Y,.612),.092,.010,E,oben=(0,s,0),n=2,stoss=0,krumm=0,fase=.003);[nagel(b,(x+u*.028,s*(Y+.005),z),(0,s,0),.011,E) for z in(.07,.21,.41,.56) for u in(-1,1)]
    for sx in(-1,1): # Eckwinkel und Tragringe
        for sy in(-1,1):
            for z in(.075,.560):brett(b,(sx*(w+.004),sy*Y,z),(sx*(w-.115),sy*Y,z),.070,.009,E,oben=(0,sy,0),n=1,stoss=0,krumm=0,fase=.002);brett(b,(sx*(w+.004),sy*(Y+.004),z),(sx*(w+.004),sy*(Y-.115),z),.070,.009,E,oben=(sx,0,0),n=1,stoss=0,krumm=0,fase=.002);nagel(b,(sx*(w-.085),sy*(Y+.005),z),(0,sy,0),.010,E);nagel(b,(sx*(w+.009),sy*(Y-.085),z),(sx,0,0),.010,E)
        p=Vector((sx*(w+.012),0,.40));brett(b,p+Vector((0,-.10,0)),p+Vector((0,.10,0)),.055,.012,E,oben=(sx,0,0),n=1,stoss=0,krumm=0);b.rohr([p+Vector((sx*(.012+.020*math.sin(q)),.070*math.cos(q),-.075*math.sin(q))) for q in np.linspace(-.15,PI+.15,17)],.009,E,8)
    # Schloss mit Schlüsselloch
    b.kasten((0,-Y-.003,.500),(.190,.014,.200),E,fase=.004);b.dreh([(.0005,0),(.030,0),(.034,.006),(.022,.010),(.021,.004),(.0005,.004)][::-1],'Messing',20) if 0 else None
    alt=b.M;b.M=Matrix.Translation((0,-Y-.010,.470))@Matrix.Rotation(PI/2,4,'X');b.dreh([(.040,-.002),(.040,.005),(.034,.008),(.013,.008),(.010,.003),(.0005,.003)],'Messing',20);b.kasten((0,-.022,.007),(.011,.030,.004),'Kohle',fase=0);b.M=alt
    [nagel(b,(x,-Y-.010,z),(0,-1,0),.011,E) for x in(-.075,.075) for z in(.42,.58)];return b
def muehltruhe_deckel():
    """Ursprung in der Scharnierachse hinten oben; geschlossen reicht er bis y=-0,82."""
    b=neu('muehltruhe_deckel');H='Bohle muehltruhe_deckel';E='Eisen muehltruhe_deckel';R=lambda q:Vector((0,-.40-.415*math.cos(q),.000+.180*math.sin(q)));n=6
    for i in range(n):
        q0,q1=PI*i/n,PI*(i+1)/n;p,c=R(q0),R(q1);m=(p+c)/2;d=(c-p);nrm=Vector((0,-d.z,d.y)).normalized();nrm=nrm if nrm.z>0 or abs(nrm.y)>.9 else -nrm;brett(b,m+Vector((-.630,0,0)),m+Vector((.630,0,0)),d.length+.002,.034,H,oben=nrm if nrm.dot(m-Vector((0,-.4,0)))>0 else -nrm,n=5,stoss=.004,krumm=.003)
    for s in(-1,1): # Stirnbretter
        P=[R(PI*i/12)*1 for i in range(13)];P=[Vector((0,-.4+(p.y+.4)*.965,max(-.012,p.z-.012))) for p in P];a=[Vector((s*.600,p.y,p.z)) for p in P];c=[Vector((s*.572,p.y,p.z)) for p in P];lg=[(p.y,p.z,0) for p in P];b.netz(a,[list(range(13))[::-s]],H,lg,.3);b.netz(c,[list(range(13))[::s]],H,lg,.3)
    b.netz([(-.6,-.79,-.010),(.6,-.79,-.010),(.6,-.01,-.010),(-.6,-.01,-.010)],[[3,2,1,0]],H,[(x,y,0) for x,y in((-.6,-.79),(.6,-.79),(.6,-.01),(-.6,-.01))],.2)
    for x in(-.45,.45):
        L=[Vector((x,-.40-.436*math.cos(q),.000+.200*math.sin(q))) for q in np.linspace(0,PI,11)];L=[Vector((x,L[0].y,-.014))]+L+[Vector((x,L[-1].y,-.014))];band(b,L,lambda t:Vector((0,-math.cos(PI*t),math.sin(PI*t)+.01)),.092,E,.010,24)
        for q in np.linspace(.12,PI-.12,7):p=Vector((0,-math.cos(q)*.442,math.sin(q)*.206));[nagel(b,Vector((x+u*.028,-.40+p.y,p.z)),(0,p.y*.4,p.z),.011,E) for u in(-1,1)]
        b.rohr([(x-.05,.030,.0),(x+.05,.030,.0)],.016,E,10)
    band(b,[(0,-.60,.176),(0,-.72,.130),(0,-.80,.072),(0,-.838,.015),(0,-.845,-.040),(0,-.845,-.085)],lambda t:Vector((0,-.9,.45*(1-t))),.075,E,.011,14);b.rohr([Vector((.026*math.cos(q),-.856,-.055+.026*math.sin(q))) for q in np.linspace(0,2*PI,17)],.006,E,7,rund=True);return b
def wandstaender():
    """Ständer vor der Wand, Rückseite auf y=0, mit Kopfband unter dem Deckenbalken; 4,55 m hoch, das Spiel streckt ihn auf die Raumhöhe."""
    b=neu('wandstaender');H='Holz wandstaender';E='Eisen wandstaender';b.kasten((0,-.12,.09),(.40,.30,.36),'Sockel wandstaender',fase=.03,seg=2,wellig=.010)
    brett(b,(0,-.115,.24),(0,-.115,4.55),.25,.21,H,oben=(0,1,0),n=9,stoss=0,krumm=.010,fase=.018);brett(b,(0,-.20,3.62),(0,-.86,4.50),.15,.13,H,oben=(1,0,0),n=3,stoss=.01,krumm=.006,fase=.012)
    for z in(.62,3.60):b.kasten((0,-.115,z),(.268,.228,.055),E,fase=.006);[nagel(b,(x,-.230,z),(0,-1,0),.013,E) for x in(-.07,.07)]
    return b
# ---------------------------------------------------------------- Zusammenbau
if __name__=='__main__':
    KERN=int(os.environ.get('KERNE','8'));alt=ding.zyklen
    def zyklen(spp):s=alt(spp);s.render.threads=KERN;return s
    ding.zyklen=zyklen;ding.ZIEL=ZIELORT;os.makedirs(ZIELORT+'/muehle',exist_ok=True);bpy.ops.wm.read_factory_settings(use_empty=True);obs=[]
    for i,n in enumerate(STUECKE):
        o=globals()[n]().objekt(n);roh=len(o.data.polygons);o.data.set_sharp_from_angle(angle=math.radians(42));o.data.polygons.foreach_set('use_smooth',[True]*roh)
        if roh>STUECKE[n][0]*1.05:p=stufe(o,n+'0',STUECKE[n][0]);bpy.data.objects.remove(o);o=p
        flaechenstueck(o,i);o.location.x=PLATZ[n];obs.append(o);print('TEIL',n,'gebaut',roh,'genommen',len(o.data.polygons),flush=True)
    nur(*obs);bpy.ops.object.transform_apply(location=True);bpy.ops.object.join();A=bpy.context.view_layer.objects.active;A.name='Satz'
    A.data.uv_layers.new(name='UV');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=0,area_weight=.3,correct_aspect=True,scale_to_bounds=False);bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(rotate=True,margin_method='FRACTION',margin=.0008,shape_method='CONCAVE');bpy.ops.object.mode_set(mode='OBJECT')
    print('BILD UV fertig',flush=True);backe(A,None,GR,'muehle')
    for a in list(A.data.attributes):
        if a.name=='art':a.data.foreach_set('value',np.zeros(len(a.data),np.float32))
    q=np.empty(len(A.data.polygons),np.int32);A.data.attributes['stueck'].data.foreach_get('value',q);J=[]
    def loeschen(o,wahl):
        bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=wahl(bm),context='FACES');return bm
    def kopie(o,n):w=o.copy();w.data=o.data.copy();w.name=n;bpy.context.collection.objects.link(w);return w
    def kleinkram(bm):
        zu=set();weg=[]
        for f in bm.faces:
            if f in zu:continue
            insel=[f];zu.add(f)
            for g in insel:
                for v in g.verts:
                    for h in v.link_faces:
                        if h not in zu:zu.add(h);insel.append(h)
            if np.ptp(np.array([v.co for g in insel for v in g.verts]),0).max()<.05:weg+=insel
        return weg
    for i,n in enumerate(STUECKE):
        o=kopie(A,n+' nah');bm=loeschen(o,lambda bm:[f for f,k in zip(bm.faces,q) if k!=i])
        for v in bm.verts:v.co.x-=PLATZ[n]
        bm.to_mesh(o.data);bm.free();w=kopie(o,n+' w');bm=loeschen(w,kleinkram);bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-4);bm.to_mesh(w.data);bm.free();S=[o]
        for k,z in enumerate(STUECKE[n][1:],1):
            p=stufe(w,f'{n} {k}',z);S.append(p);c=np.array([v.co for v in o.data.vertices]);u=np.array([v.co for v in p.data.vertices]).clip(c.min(0),c.max(0));p.data.vertices.foreach_set('co',u.astype(np.float32).ravel());p.data.update()
        for p in S:p.data.set_sharp_from_angle(angle=math.radians(42 if p is o else 60))
        os.makedirs(f'{ZIELORT}/{n}',exist_ok=True);ding.schreibe(n,[[('Körper',p,'')] for p in S],dict(name=n,art='klein',texturen=[''],karten='muehle'))
        P=np.array([v.co for v in o.data.vertices]);J.append(dict(name=n,dreiecke=[len(p.data.polygons) for p in S],min=P.min(0).round(3).tolist(),max=P.max(0).round(3).tolist()));print('TEIL',n,J[-1]['dreiecke'],J[-1]['min'],J[-1]['max'],flush=True)
        bpy.data.objects.remove(w)
    json.dump(J,open(ZIELORT+'/teile.json','w',encoding='utf-8'),indent=1);bpy.data.objects.remove(A);bpy.ops.wm.save_as_mainfile(filepath=ARB+'/muehle.blend',compress=True);print('BILD gebacken',GR,flush=True)
