"""Dorfgerät (O148): Fass, Wasserfass, zwei Kisten, Korb, Sack, Feuerschale. Ein gemeinsamer Kartensatz, je Stück drei Stufen.
KERNE=8 bash lauf.sh dorfgeraet.py [--vorschau]   danach: python dorfkarten.py
Eigene Stoffe aus Modelle/ding.py werden auf die Modelle gebacken: Ruß, Wasserrand und Abrieb sitzen je Stück an der richtigen Stelle.
Meter, oben z, Schauseite -y. Ursprung: Mitte am Boden."""
import sys,os
HIER=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HIER,HIER+'/../../Modelle']
import ding
from ding import *
from mathutils import noise
Z='D:/Aschflut';AUS=os.environ.get('DORFZIEL',Z+'/Unity-hdrp/Modelle/dorfgeraet')
VOR='--vorschau' in sys.argv;GR=int(os.environ.get('KARTE','1024' if VOR else '4096'))
nn=lambda x,y=0,z=0:noise.noise(Vector((x,y,z)))
NAMEN=['fass','wasserfass','kiste_gross','kiste_klein','korb','sack','feuerschale','fass_alt','hackklotz','jaegertasche','loeschbottich'];ORT={n:i*4. for i,n in enumerate(NAMEN)}
# ---------------------------------------------------------------- Stoffe
def teilen(k,v):return k.n('SeparateXYZ',[v]).outputs
def lokal(k,welt,n):return k.streck(welt,(1,1,1),(-ORT[n],0,0))
def nass(n,hoch=.11,rost=(),innen=None,wetter=(.090,.074,.056),trocken=1.,kalk=.72):
    """Feuchter Fuß mit hellem Wasserrand, Rostläufer unter den Reifen, große Flecken."""
    def f(k,c,R,h,lage,welt):
        p=lokal(k,welt,n);z=teilen(k,p)[2];w=k.rausch(p,7,4,.6);z1=k.plus(z,k.mal(k.plus(w,-.5),.10))
        c=k.misch(k.mal(k.stufe(k.rausch(p,3.1,4,.55),.42,.62),.60+.25*(1-trocken)),c,wetter) # Witterung
        c=k.misch(k.mal(k.stufe(k.rausch(p,13,5,.65),.54,.70),.40*trocken),c,(.040,.028,.018))
        c=k.misch(k.mal(k.stufe(k.rausch(k.streck(p,(24,24,1.6)),1,4,.6),.47,.68),.25+.25*trocken),c,(.026,.018,.012)) # Läufer
        fu=k.stufe(z1,hoch+.02,hoch*.35);c=k.misch(k.mal(fu,.80*trocken),c,(.020,.015,.010));R=k.r('SUBTRACT',R,k.mal(fu,.22))
        c=k.misch(k.mal(k.mal(k.stufe(z1,hoch+.002,hoch+.016),k.stufe(z1,hoch+.046,hoch+.018)),k.mal(k.stufe(k.rausch(p,10,5,.65),.36,.54),kalk)),c,(.33,.29,.23)) # Kalkrand
        c=k.misch(k.mal(k.mal(k.stufe(z1,.075,.0),k.stufe(k.rausch(p,16,4,.6),.50,.64)),.75*trocken),c,(.045,.062,.016)) # Algen
        for zr in rost:
            q=k.mal(k.stufe(z,zr-.13,zr-.005),k.stufe(z,zr+.004,zr-.004));c=k.misch(k.mal(k.mal(q,k.stufe(k.rausch(k.streck(p,(38,38,1.2)),1,3,.6),.47,.70)),.80),c,(.135,.040,.012))
        if innen is not None:
            r=k.n('VectorMath',[k.streck(p,(1,1,0))],operation='LENGTH').outputs['Value'];i=k.mal(k.stufe(r,innen+.004,innen-.004),k.stufe(z,.06,.10));c=k.misch(k.mal(i,.72),c,(.018,.016,.011));R=k.r('SUBTRACT',R,k.mal(i,.30))
        return c,R,h
    return f
def kistenalter(n,fuss=.07):
    def f(k,c,R,h,lage,welt):
        p=lokal(k,welt,n);z=teilen(k,p)[2];w=k.rausch(p,9,4,.6);z1=k.plus(z,k.mal(k.plus(w,-.5),.08))
        c=k.misch(k.mal(k.stufe(k.rausch(p,4.2,5,.6),.42,.62),.68),c,(.118,.104,.084)) # vergraut
        c=k.misch(k.mal(k.stufe(k.rausch(p,15,5,.65),.54,.68),.45),c,(.042,.030,.020))
        c=k.misch(k.mal(k.stufe(k.rausch(k.streck(p,(3,3,26)),1,4,.6),.56,.74),.30),c,(.035,.024,.015))
        c=k.misch(k.mal(k.stufe(z1,fuss+.03,.0),.72),c,(.030,.022,.014));return c,R,h
    return f
def fussrost(k,c,R,h,lage,welt):
    p=lokal(k,welt,'feuerschale');z=teilen(k,p)[2];rost=k.stufe(k.rausch(p,13,6,.65),.48,.66);c=k.misch(k.mal(rost,.60),c,(.150,.048,.018));R=k.plus(R,k.mal(rost,.25))
    c=k.misch(k.mal(k.stufe(k.plus(z,k.mal(k.plus(k.rausch(p,11,4,.6),-.5),.12)),.58,.66),.75),c,(.012,.011,.010));c=k.misch(k.mal(k.stufe(k.plus(z,k.mal(k.rausch(p,17,3),.05)),.075,.02),.7),c,(.070,.050,.033));return c,R,h
def russ(k,c,R,h,lage,welt):
    p=lokal(k,welt,'feuerschale');x,y,z=teilen(k,p);w=k.rausch(k.streck(p,(9,9,2.2)),1,5,.62)
    r=k.n('VectorMath',[k.streck(p,(1,1,0))],operation='LENGTH').outputs['Value']
    rost=k.stufe(k.rausch(p,11,6,.65),.50,.68);c=k.misch(k.mal(rost,.42),c,(.150,.048,.018));R=k.plus(R,k.mal(rost,.25))
    aussen=k.stufe(k.attr('ton').outputs['Fac'],.44,.47) # Innenseite 0,40, außen 0,50, Rand 0,60
    ru=k.n('Mix',{0:aussen,2:k.stufe(k.plus(z,k.mal(k.plus(w,-.5),.26)),.44,.52),3:k.stufe(k.plus(z,k.mal(k.plus(w,-.5),.22)),.60,.67)}).outputs[0]
    ru=k.r('ADD',ru,k.mal(k.mal(aussen,k.stufe(k.rausch(k.streck(p,(20,20,1.8)),1,4,.6),.50,.64)),.62),klemm=True);c=k.misch(k.mal(ru,.975),c,(.010,.009,.008));R=k.r('ADD',R,k.mal(ru,.30),klemm=True)
    an=k.mal(k.stufe(k.plus(z,k.mal(k.plus(w,-.5),.10)),.41,.45),k.stufe(k.plus(z,k.mal(k.plus(w,-.5),.10)),.52,.47));c=k.misch(k.mal(an,.30),c,(.085,.050,.080)) # Anlauffarbe
    c=k.misch(k.mal(k.stufe(z,.05,.0),.6),c,(.060,.042,.028));return c,R,h
def sackalter(k,c,R,h,lage,welt):
    p=lokal(k,welt,'sack');z=teilen(k,p)[2];z1=k.plus(z,k.mal(k.plus(k.rausch(p,8,4,.6),-.5),.14))
    c=k.misch(k.mal(k.stufe(z1,.13,.0),.72),c,(.055,.040,.024));c=k.misch(k.mal(k.stufe(k.rausch(p,6.5,4,.6),.50,.66),.50),c,(.135,.095,.055));return c,R,h
E='metall'
stoff('Daube',lin(0x8f7150),lin(0x4f3a28),'holz',.76,0,kante=lin(0xc4a680),kante_k=.80,schmutz_k=.85,relief=.0017,rund=.003,ton=.42,weite=.04,zusatz=nass('fass',rost=(.055,.235,.545,.725)))
stoff('Daube grau',lin(0x8f887d),lin(0x57514a),'holz',.88,0,kante=lin(0xc9c2b4),kante_k=.75,schmutz_k=.75,relief=.0026,rund=.003,ton=.40,weite=.04,zusatz=nass('fass_alt',.07,rost=(.055,.235,.545,.725),wetter=(.215,.200,.178),trocken=.25))
def hirn(k,c,R,h,lage,welt): # Jahresringe und Beilspuren
    p=lokal(k,welt,'hackklotz');q=k.n('VectorMath',[k.streck(p,(1,1,0)),(.02,-.015,0)],operation='ADD').outputs[0];r=k.plus(k.n('VectorMath',[q],operation='LENGTH').outputs['Value'],k.mal(k.rausch(p,5,3),.022));ring=k.r('ABSOLUTE',k.r('SINE',k.mal(r,420)))
    kerbe=k.stufe(k.rausch(k.streck(p,(7,70,7)),1,2,.5),.62,.70);c=k.misch(k.mal(ring,.45),c,(.075,.045,.024));c=k.misch(k.mal(kerbe,.7),c,(.045,.028,.016));return c,R,k.r('SUBTRACT',k.mal(ring,.35),k.mal(kerbe,.8))
def rindenmoos(k,c,R,h,lage,welt):
    p=lokal(k,welt,'hackklotz');z=teilen(k,p)[2];m=k.mal(k.stufe(k.plus(z,k.mal(k.plus(k.rausch(p,6,4),-.5),.35)),.20,.04),k.stufe(k.rausch(p,34,4,.6),.42,.58));return k.misch(k.mal(m,.85),c,(.060,.080,.018)),R,h
def fett(k,c,R,h,lage,welt):return k.misch(k.mal(k.stufe(k.rausch(k.streck(lage,(9,70,9)),1,3,.6),.62,.74),.40),c,(.30,.17,.09)),R,h
stoff('Rinde',lin(0x6a5c4c),lin(0x2b241d),'holz',.92,0,kante=lin(0x8c7a64),kante_k=.5,relief=.0070,rund=.004,ton=.2,weite=.04,zusatz=rindenmoos)
stoff('Pfosten',lin(0x85745f),lin(0x4a3d30),'holz',.86,0,kante=lin(0xb09a7c),kante_k=.6,relief=.0024,rund=.003,ton=.2)
stoff('Hirnholz',lin(0xa88a62),lin(0x7c603f),'stein',.86,0,relief=.0014,rund=.004,ton=.1,zusatz=hirn)
def lederalter(k,c,R,h,lage,welt): # Kratzer, Wasserflecken, Knautschfalten
    kr=k.stufe(k.rausch(k.streck(lage,(9,120,9)),1,3,.6,.8),.64,.72);c=k.misch(k.mal(kr,.45),c,(.27,.15,.075));f=k.rausch(lage,8,4,.6,1.2);c=k.misch(k.mal(k.stufe(f,.55,.68),.40),c,(.050,.026,.014));fa=k.stufe(k.r('ABSOLUTE',k.plus(k.rausch(lage,11,3,.55,1.5),-.5)),.035,.0);return k.misch(k.mal(fa,.20),c,(.035,.017,.009)),R,k.r('SUBTRACT',h,k.mal(fa,.30))
stoff('Taschenleder',lin(0x7a492c),lin(0x3d2314),'leder',.66,0,kante=lin(0xc49a6c),kante_k=.90,schmutz=(.018,.009,.005),schmutz_k=.9,relief=.0022,rund=.005,ton=.15,weite=.035,alter=((.055,.028,.015),.70),zusatz=lederalter)
stoff('Riemenleder',lin(0x4a2c1a),lin(0x24140b),'leder',.55,0,kante=lin(0x96683e),kante_k=.8,schmutz_k=.8,relief=.0008,rund=.002,ton=.2,weite=.02)
stoff('Messing',lin(0xa07c40),lin(0x5c4424),E,.44,1.,kante=lin(0xd8b878),kante_k=.6,schmutz=(.05,.028,.010),schmutz_k=.8,relief=.0004,rund=.001,ton=.1,weite=.012)
def decke(k,c,R,h,lage,welt): # gewebte Streifen an beiden Enden
    y=k.r('ABSOLUTE',k.plus(teilen(k,lage)[1],-.185));s=k.r('MAXIMUM',k.mal(k.stufe(y,.040,.043),k.stufe(y,.052,.049)),k.mal(k.stufe(y,.158,.161),k.stufe(y,.168,.165)));r=k.mal(k.stufe(y,.112,.115),k.stufe(y,.152,.149))
    c=k.misch(k.mal(s,.85),c,(.055,.095,.080));c=k.misch(k.mal(r,.88),c,(.34,.045,.022));return k.misch(k.mal(k.stufe(k.rausch(lage,14,5,.65),.52,.72),.45),c,(.060,.052,.038)),R,k.plus(h,k.mal(k.rausch(lage,60,5,.7),.8))
stoff('Merktuch',lin(0xa83a26),lin(0x6e2015),'tuch',.92,0,kante=lin(0xc8705a),kante_k=.45,schmutz=(.05,.014,.008),schmutz_k=.8,relief=.0010,mass=.6,rund=.002,ton=.15,weite=.03)
stoff('Decke',lin(0xcdbd98),lin(0x9c8a66),'tuch',.97,0,kante=lin(0xe4d9bc),kante_k=.45,schmutz_k=.8,relief=.0032,mass=.36,rund=.004,ton=.1,weite=.03,zusatz=decke)
stoff('Doerrfleisch',lin(0x5a2c1c),lin(0x24110b),'leder',.62,0,kante=lin(0x8c5636),kante_k=.6,relief=.0030,rund=.002,ton=.45,weite=.02,zusatz=fett)
stoff('Buendeltuch',lin(0xcfc2a6),lin(0xa08e6c),'tuch',.92,0,kante=lin(0xe6dcc4),kante_k=.4,schmutz=(.05,.036,.02),schmutz_k=.8,relief=.0012,mass=.55,rund=.002,ton=.1,weite=.04)
stoff('Daube nass',lin(0x7c644b),lin(0x453425),'holz',.70,0,kante=lin(0xb0936c),kante_k=.75,schmutz_k=.85,relief=.0017,rund=.003,ton=.42,weite=.05,zusatz=nass('wasserfass',.16,rost=(.055,.22,.50,.665),innen=.222))
stoff('Daube Bottich',lin(0x70583f),lin(0x3a2b1f),'holz',.70,0,kante=lin(0xab8e68),kante_k=.75,schmutz_k=.85,relief=.0021,rund=.003,ton=.42,weite=.05,zusatz=nass('loeschbottich',.13,rost=(.058,.313),innen=.187,kalk=.26))
stoff('Spund',lin(0xb08a58),lin(0x7d5c38),'holz',.7,0,kante=lin(0xcfae7c),kante_k=.6,relief=.0006,rund=.002,ton=.2)
stoff('Reifeisen',lin(0x4a4644),lin(0x2c2826),E,.52,.85,kante=lin(0x9c958c),kante_k=.55,schmutz=(.055,.020,.008),schmutz_k=.85,relief=.0011,mass=.75,rund=.0014,ton=.25,weite=.02,alter=((.125,.046,.018),.62))
stoff('Kistenbrett',lin(0x967650),lin(0x5a4430),'holz',.80,0,kante=lin(0xc8a878),kante_k=.75,schmutz_k=.85,relief=.0021,rund=.0045,ton=.46,weite=.05,zusatz=kistenalter('kiste_gross'))
stoff('Lattenholz',lin(0xa58763),lin(0x6a5238),'holz',.82,0,kante=lin(0xd6bb90),kante_k=.75,schmutz_k=.85,relief=.0021,rund=.004,ton=.50,weite=.04,zusatz=kistenalter('kiste_klein',.05))
stoff('Seil',lin(0xa58a5c),lin(0x6a5434),'leinen',.92,0,kante=lin(0xc9b182),kante_k=.4,schmutz_k=.8,relief=.0012,rund=.002,ton=.1,weite=.02)
stoff('Weide',lin(0xa07440),lin(0x5e3d1e),'holz',.66,0,kante=lin(0xcba066),kante_k=.65,schmutz=(.014,.008,.004),schmutz_k=.95,relief=.0008,rund=.0022,ton=.50,weite=.022)
stoff('Sackleinen',lin(0xa48a66),lin(0x745e42),'tuch',.93,0,kante=lin(0xcdb68a),kante_k=.35,schmutz=(.050,.034,.018),schmutz_k=.80,relief=.0016,mass=.42,rund=.003,ton=.10,weite=.05,zusatz=sackalter)
stoff('Flicken',lin(0x7c5f49),lin(0x57402f),'tuch',.93,0,relief=.0016,mass=.42,rund=.002,ton=.1,weite=.03)
stoff('Schaleneisen',lin(0x8c8580),lin(0x5c5653),E,.40,.88,kante=lin(0x8f8880),kante_k=.5,schmutz=(.05,.02,.009),schmutz_k=.6,relief=.0100,mass=.36,rund=.002,ton=.12,weite=.03,zusatz=russ)
stoff('Schmiedeeisen',lin(0x4b4644),lin(0x2d2928),E,.52,.86,kante=lin(0x9c948a),kante_k=.62,schmutz=(.05,.02,.009),schmutz_k=.7,relief=.0016,mass=.7,rund=.0022,ton=.2,weite=.025,zusatz=fussrost)
stoff('Apfel',lin(0xa8341c),lin(0xb0762a),'glatt',.34,0,relief=.0004,mass=1.6,rund=.002,ton=.5,schmutz_k=.75,weite=.03)
def wasserzusatz(k,c,R,h,lage,welt):
    p=lokal(k,welt,'wasserfass');c=k.misch(k.stufe(k.rausch(p,9,4,.6),.5,.7),(.010,.016,.013),(.022,.028,.018));return c,.045,k.mal(k.rausch(p,7,2,.4),.8)
stoff('Fasswasser',lin(0x10201c),lin(0x182820),'glatt',.045,0,relief=.0012,rund=.0001,ton=0,schmutz_k=.0,zusatz=wasserzusatz)
stoff('Asche',lin(0x6f6862),lin(0x2c2826),'stein',.95,0,relief=.004,rund=.002,ton=.1,schmutz_k=.5)
def kohlenasche(k,c,R,h,lage,welt):
    p=lokal(k,welt,'feuerschale');oben=k.n('SeparateXYZ',[k.n('NewGeometry').outputs['Normal']]).outputs[2];return k.misch(k.mal(k.mal(k.stufe(oben,.35,.95),k.stufe(k.rausch(p,24,5,.6),.40,.60)),.70),c,(.150,.138,.126)),R,h
stoff('Kohle',lin(0x2a2523),lin(0x0e0c0b),'stein',.9,0,relief=.004,mass=1.5,rund=.002,ton=.3,schmutz=(.004,.003,.003),schmutz_k=.4,weite=.02,zusatz=kohlenasche)
stoff('Scheit',lin(0x2e211a),lin(0x0d0a08),'holz',.88,0,kante=lin(0x4a4039),kante_k=.30,relief=.0050,rund=.003,ton=.4,schmutz=(.005,.004,.003),schmutz_k=.9,weite=.05)
def gluehen(name,was):
    """Glut im Alpha der Werk-Karte; dort, wo es glüht, ist auch die Farbe orange."""
    alt=STOFFE[name]
    def neu():
        m=alt()
        if m.get('glut'):return m
        m['glut']=1;k=K(m.node_tree);N=m.node_tree.nodes;g=was(k,lokal(k,k.n('TexCoord').outputs['Object'],'feuerschale'),k.attr('ton').outputs['Fac'])
        c=N['Farbe'].inputs[0].links[0].from_socket;heiss=k.misch(k.stufe(g,.20,.95),(.42,.030,.002),(.95,.235,.022));c=k.misch(k.stufe(g,.02,.42),c,heiss)
        N['Farbe'].inputs[0].links and m.node_tree.links.new(c,N['Farbe'].inputs[0]);m.node_tree.links.new(c,N['Voll'].inputs['Base Color']);m.node_tree.links.new(k.n('CombineColor',[g]*3).outputs[0],N['Glut'].inputs[0]);return m
    STOFFE[name]=neu
def risse(k,p,s):return k.n('TexVoronoi',{'Vector':k.n('VectorMath',[p,k.n('VectorMath',[k.n('TexNoise',{'Vector':p,'Scale':22,'Detail':3}).outputs[1],(.05,)*3],operation='MULTIPLY').outputs[0]],operation='ADD').outputs[0],'Scale':s},feature='DISTANCE_TO_EDGE').outputs[0]
def kohleglut(k,p,t):
    # weicher Verlauf: tief unten orange, nach oben dunkelrot, dann Kohle mit Asche
    z=teilen(k,p)[2];ao=k.n('AmbientOcclusion',{'Distance':.07},samples=16).outputs['AO'];n=k.rausch(p,30,5,.60);r=k.n('VectorMath',[k.streck(p,(1,1,0))],operation='LENGTH').outputs['Value']
    oben=k.n('SeparateXYZ',[k.n('NewGeometry').outputs['Normal']]).outputs[2];tief=k.plus(k.mal(k.stufe(ao,.95,.25),.62),k.mal(k.stufe(oben,1.,-.7),.34));mitte=k.stufe(r,.30,.06,.45,1.)
    return k.mal(k.mal(k.stufe(k.plus(tief,k.mal(k.plus(n,-.5),.55)),.30,.98),mitte),k.plus(.70,k.mal(t,.30)))
def scheitglut(k,p,t):
    # nur die Mitte glüht: Querrisse und angefressene Kanten
    r=k.n('VectorMath',[k.streck(p,(1,1,0))],operation='LENGTH').outputs['Value'];mitte=k.stufe(k.plus(r,k.mal(k.plus(k.rausch(p,14,4),-.5),.22)),.155,.035);unten=k.stufe(k.n('SeparateXYZ',[k.n('NewGeometry').outputs['Normal']]).outputs[2],.5,-.5)
    ri=k.mal(k.stufe(risse(k,p,64),.040,.0),k.stufe(k.rausch(p,19,4,.6),.46,.60));return k.mal(mitte,k.r('MAXIMUM',k.mal(ri,.8),k.mal(unten,k.stufe(k.rausch(p,30,5,.6),.36,.62))))
gluehen('Kohle',kohleglut);gluehen('Asche',lambda k,p,t:k.mal(k.stufe(k.rausch(p,26,5,.62),.54,.72),.6));gluehen('Scheit',scheitglut)
# ---------------------------------------------------------------- Bauteile
def neu(n):b=Bau(sum(map(ord,n)));b.n=n;return b
def kreis(r,a,z):return(r*math.cos(a),r*math.sin(a),z)
def brett(b,a,c,br,h,st,oben=(0,0,1),n=3,stoss=.013,krumm=.002,fase=.004,ton=None):
    """Brett mit gebrochenen Kanten und bestoßenen Enden."""
    r=b.r;a,c=Vector(a),Vector(c);d=c-a;L=d.length;x=d/L;u=Vector(oben);y=u.cross(x).normalized();z=x.cross(y);P,Q=br/2,h/2;f=min(fase,Q*.7);sa=r.random()*50;o=r.uniform(0,3)
    ring=[(-P+f,-Q),(P-f,-Q),(P,-Q+f),(P,Q-f),(P-f,Q),(-P+f,Q),(-P,Q-f),(-P,-Q+f)];U=[0]
    for i in range(8):U.append(U[-1]+math.dist(ring[i],ring[(i+1)%8]))
    e=min(.022,L*.15);T=[0,e]+[e+(L-2*e)*i/n for i in range(1,n)]+[L-e,L];v=[];lg=[]
    ab={q:(r.uniform(0,stoss),r.uniform(0,stoss),r.uniform(0,stoss*2.4) if r.random()<.4 else 0) for q in(0,len(T)-1)}
    kerb=[[(r.uniform(.002,.0065) if r.random()<.16 else r.uniform(0,.0012)) for _ in range(8)] for _ in T]
    for i,t in enumerate(T):
        s=krumm*nn(t*2.3,sa);w=krumm*nn(t*2.3,sa+9)
        for j in range(9):
            p,q=ring[j%8];tt=t;k=1.
            if i in ab:
                A,B,C=ab[i];links=p<0;zug=(A if links else B)+(C if links and q>0 else 0);tt=t+zug if i==0 else t-zug;k=.965
            elif st!='Reifeisen':p*=1-kerb[i][j%8]/P;q*=1-kerb[i][j%8]/Q*.5
            v.append(a+x*tt+y*(p*k+s)+z*(q*k+w));lg.append((tt+o,U[j]+sa,0))
    f_=[[i*9+j,i*9+j+1,(i+1)*9+j+1,(i+1)*9+j] for i in range(len(T)-1) for j in range(8)];to=r.random() if ton is None else ton
    b.netz(v,f_,st,lg,to,True)
    for i in(0,len(T)-1):q=[v[i*9+j] for j in range(8)];b.netz(q,[list(range(8))[::1 if i else -1]],st,[(p_[0]*.08+o,p_[0]*2+sa,p_[1]*2) for p_ in ring],to)
def nagel(b,p,n,r=.0052,st='Reifeisen'):
    q=Vector(n).normalized().to_track_quat('Z','Y').to_matrix().to_4x4();M=Matrix.Translation(Vector(p)+Vector((b.r.uniform(-.004,.004) if abs(n[0])<.5 else 0,b.r.uniform(-.004,.004) if abs(n[1])<.5 else 0,b.r.uniform(-.004,.004) if abs(n[2])<.5 else 0)))@q
    v=[(r*math.cos(i*PI/3),r*math.sin(i*PI/3),-.001) for i in range(6)]+[(r*.6*math.cos(i*PI/3),r*.6*math.sin(i*PI/3),.0024) for i in range(6)];b.netz(v,[[i,(i+1)%6,6+(i+1)%6,6+i] for i in range(6)]+[[6,7,8,9,10,11]],st,None,None,True,1,M)
def fassform(b,H,re,rm,dau,st,offen=0,n=17,R=None):
    """Dauben mit Fuge, oben Kimme. offen: Tiefe bis zum Wasser."""
    R=R or(lambda z:re+(rm-re)*(1-(2*z/H-1)**2));r=b.r;w=[r.uniform(.78,1.22) for _ in range(n)];s=sum(w);a=0;m=10
    for i in range(n):
        a1=a+w[i]/s*2*PI;am=(a+a1)/2;g=.0058/rm;of=r.uniform(-.0011,.0016);ho=r.uniform(-.0035,.003);t=r.random();o=r.uniform(0,3)
        W=[(a,-.0048,0),(a+g,of,1),(am,of+.0007,1),(a1-g,of,1),(a1,-.0048,0)];v=[];lg=[]
        for j in range(m+1):
            z=H*j/m
            for q,d,k in W:v.append(kreis(R(z)+d,q,z+(ho*k if j==m else 0)));lg.append((z+o,(q-am)*rm+t*9,0))
        b.netz(v,[[j*5+k,j*5+k+1,(j+1)*5+k+1,(j+1)*5+k] for j in range(m) for k in range(4)],st,lg,t,True)
        # Kimme und Innenseite, unten schließt der Boden
        tief=offen+.02 if offen else .055;zs=[H+ho,H+ho-.006,H-tief];ri=[re-.002,re-dau,R(H-tief)-dau];v=[];lg=[]
        for z,q in((H+ho,re-.004),(H+ho-.004,re-dau+.004),(H+ho-.012,re-dau),(H-tief,R(H-tief)-dau)):
            for k in(a,am,a1):v.append(kreis(q,k,z if k==am else z-ho));lg.append((z+o+(re-q),(k-am)*rm+t*9,0))
        v[0]=kreis(re-.0048,a,H);v[2]=kreis(re-.0048,a1,H);b.netz(v,[[j*3+k,j*3+k+1,(j+1)*3+k+1,(j+1)*3+k] for j in range(3) for k in range(2)],st,lg,t,True);a=a1
    b.netz([kreis(R(0)-.004,i/24*2*PI,.004) for i in range(24)],[list(range(24))[::-1]],st)
    return R
def fassreif(b,R,z,br,st='Reifeisen',d=.0042,naht=None):
    n=44;r=b.r;sa=r.random()*30;t=r.random();na=r.uniform(0,2*PI) if naht is None else naht;P=[(0,-.0025),(.001,d),(1-.001,d),(1,-.0025)]
    def fn(u,v):
        k,dd=P[round(v*3)];zz=z-br/2+br*k+.0022*nn(math.cos(u*2*PI)*1.4,math.sin(u*2*PI)*1.4,sa);return kreis(R(zz)+.0016+dd+.0013*nn(math.cos(u*2*PI)*3,math.sin(u*2*PI)*3,sa+5),u*2*PI,zz)
    b.flaeche(fn,n,3,st,lage=lambda u,v:(u*1.7,v*br+sa,0),ton=t)
    # Überlappung mit zwei Nieten
    def lasche(u,v):
        k=P[round(v*3)];rand=.0004 if u in(0,1) else 1;zz=z-br/2+.002+(br-.004)*k[0];return kreis(R(zz)+.0016+d+(k[1]*.75 if rand==1 else -.001),na+(u-.5)*.075/R(z),zz)
    b.flaeche(lasche,6,3,st,lage=lambda u,v:(u*.07,v*br+sa+3,0),ton=t)
    for s in(-1,1):q=na+s*.018/R(z);p=kreis(R(z)+.0016+d*1.75,q,z);nagel(b,p,kreis(1,q,0),.0062)
def fassdeckel(b,z,r,st,n=5):
    x=-r;w=[b.r.uniform(.8,1.2) for _ in range(n)];s=sum(w)
    for i in range(n):
        x1=x+w[i]/s*2*r;g=.004;t=b.r.random();o=b.r.uniform(0,3);dz=b.r.uniform(-.0015,.0015);X=[(x,-.005),(x+g,dz)]+[(x+(x1-x)*q,dz) for q in(.25,.5,.75)]+[(x1-g,dz),(x1,-.005)];v=[];lg=[]
        for j in range(3):
            for q,d in X:y=math.sqrt(max(0,r*r-q*q))*(j-1);v.append((q,y,z+d));lg.append((y+o,q+t*9,0))
        b.netz(v,[[j*7+k,j*7+k+1,(j+1)*7+k+1,(j+1)*7+k] for j in range(2) for k in range(6)],st,lg,t,True);x=x1
def pflock(b,ort,achse,r,l,st='Spund'):
    alt=b.M;b.M=alt@Matrix.Translation(ort)@Vector(achse).to_track_quat('Z','Y').to_matrix().to_4x4();b.dreh([(r*1.06,-.012),(r,l*.8),(r*.86,l),(.0002,l+.001)],st,14);b.M=alt
def drall(b,pts,r,st,seile=3,dreh=26.,n=5,ton=None):
    """Gedrehtes Seil oder Weidenzopf aus einzelnen Strängen."""
    P=[Vector(p) for p in pts];L=[0]
    for a,c in zip(P,P[1:]):L.append(L[-1]+(c-a).length)
    for s in range(seile):
        q=(P[1]-P[0]).orthogonal().normalized();v=[]
        for i,p in enumerate(P):t=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized();q=(q-t*q.dot(t)).normalized();w=L[i]*dreh+s*2*PI/seile;v.append(p+(q*math.cos(w)+t.cross(q)*math.sin(w))*r*.52)
        b.rohr(v,r*.60,st,n,ton=ton)
def weiche_kohle(o):
    """Kohlen bleiben rund schattiert, sonst wirkt jede Fläche wie eine Scherbe."""
    k=[i for i,m in enumerate(o.data.materials) if m.name=='Kohle']
    if not k:return
    bm=bmesh.new();bm.from_mesh(o.data)
    for f in bm.faces:
        if f.material_index==k[0]:
            f.smooth=True
            for e in f.edges:e.smooth=True
    bm.to_mesh(o.data);bm.free()
def haut(b,fn,nu,nv,dick,st,lage,ton=None,rund=1):
    """Leder- oder Stoffstück mit Dicke; fn(u,v) ist die Mittelfläche."""
    P=np.array([[tuple(fn(i/nu,j/nv)) for i in range(nu+1)] for j in range(nv+1)],float);n=np.cross(np.gradient(P,axis=1),np.gradient(P,axis=0));n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-9);w=nu+1;m=w*(nv+1);I=lambda i,j:j*w+i
    A,B=(P+n*dick/2).reshape(-1,3),(P-n*dick/2).reshape(-1,3);f=[]
    for j in range(nv):
        for i in range(nu):q=[I(i,j),I(i+1,j),I(i+1,j+1),I(i,j+1)];f+=[q,[m+x for x in q[::-1]]]
    rand=[I(i,0) for i in range(nu)]+[I(nu,j) for j in range(nv)]+[I(i,nv) for i in range(nu,0,-1)]+[I(0,j) for j in range(nv,0,-1)]
    for a,c in zip(rand,rand[1:]+rand[:1]):f.append([c,a,m+a,m+c])
    L=[tuple(lage(i/nu,j/nv)) for j in range(nv+1) for i in range(nu+1)];b.netz([tuple(p) for p in A]+[tuple(p) for p in B],f,st,L+[(x+3,y,z) for x,y,z in L],ton,True)
def band(b,pts,aussen,br,st,dick=.0045,n=30,ton=None,quer=2):
    """Riemen entlang von Punkten; aussen(t) zeigt von der Unterlage weg."""
    Q=[Vector(p) for p in pts];L=[0]
    for a,c in zip(Q,Q[1:]):L.append(L[-1]+(c-a).length)
    def ort(s): # weiche Kurve durch die Punkte
        s=min(max(s,0),1)*L[-1];i=min(max(int(np.searchsorted(L,s))-1,0),len(Q)-2);t=(s-L[i])/(L[i+1]-L[i]);p0,p1,p2,p3=Q[max(i-1,0)],Q[i],Q[i+1],Q[min(i+2,len(Q)-1)]
        return .5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3)
    def fn(u,v):t=(ort(v+.01)-ort(v-.01)).normalized();q=t.cross(Vector(aussen(v))).normalized();return ort(v)+q*(u-.5)*br
    haut(b,fn,quer,n,dick,st,lambda u,v:(v*L[-1],u*br,0),ton)
def klumpen(b,ort,gr,st,ton=None):
    bm=bmesh.new();bmesh.ops.create_icosphere(bm,subdivisions=2 if gr[0]>.03 else 1,radius=1);sa=b.r.random()*60
    for q in bm.verts:p=q.co;q.co=Vector((p.x*gr[0],p.y*gr[1],p.z*gr[2]))*(1+.34*nn(p.x*1.3+sa,p.y*1.3,p.z*1.3)+.14*nn(p.x*3.4,p.y*3.4+sa,p.z*3.4))
    v=[q.co.copy() for q in bm.verts];f=[[q.index for q in a.verts] for a in bm.faces];bm.free();b.netz(v,f,st,None,ton,False,0,Matrix.Translation(ort)@Matrix.Rotation(b.r.uniform(0,6),4,'Z')@Matrix.Rotation(b.r.uniform(-.5,.5),4,'X'))
# ---------------------------------------------------------------- Stücke
def fass(n='fass',st='Daube'):
    b=neu(n);H=.78;R=fassform(b,H,.235,.290,.020,st);fassdeckel(b,H-.034,.219,st)
    for i,(z,br) in enumerate(((.036,.042),(.215,.036),(.565,.036),(.744,.042))):fassreif(b,R,z,br,naht=1.9+i*.13 if i%2 else 4.4+i*.2)
    pflock(b,(0,-R(.39)+.001,.39),(0,-1,0),.027,.016);pflock(b,(.085,-.105,H-.034),(0,0,1),.021,.012)
    return b,dict(text='Geschlossenes Fass; Deckel auf 0,746, Oberkante 0,78 wie die alte Sortierkiste',ablage=.746)
def wasserfass():
    b=neu('wasserfass');H=.72;w=.098;R=fassform(b,H,.235,.282,.021,'Daube nass',offen=w,n=16)
    for i,(z,br) in enumerate(((.036,.042),(.205,.036),(.520,.036),(.684,.042))):fassreif(b,R,z,br,naht=5.1-i*.3 if i%2 else 2.7+i*.1)
    q=R(H-w)-.0195;n=28;b.netz([(0,0,H-w)]+[kreis(q,i/n*2*PI,H-w) for i in range(n)],[[0,1+i,1+(i+1)%n] for i in range(n)],'Fasswasser',None,.5,True)
    # Schöpfkelle, hängt mit dem Haken über dem Rand
    b.rohr([(.10,-.110,H-w-.015),(.135,-.146,H-.02),(.165,-.176,H+.045),(.178,-.190,H+.075),(.193,-.205,H+.080),(.205,-.218,H+.060)],lambda t:.0085*(1-.25*t),'Spund',7,ton=.3)
    return b,dict(text='Offenes Wasserfass mit Schöpfkelle; ersetzt den Löschkübel',wasser=dict(hoehe=round(H-w,3),radius=round(q,3)))
def loeschbottich():
    b=neu('loeschbottich');H=.420;w=.020;R=fassform(b,H,.206,.206,.016,'Daube Bottich',offen=w,n=14,R=lambda z:.166+.040*z/.42) # Grundfläche wie der alte Kübel: links der Ambossblock, rechts der Schmied
    for i,(z,br) in enumerate(((.075,.034),(.330,.034))):fassreif(b,R,z,br,naht=5.0-i*2.2)
    q=R(H-w)-.0150;n=28;b.netz([(0,0,H-w)]+[kreis(q,i/n*2*PI,H-w) for i in range(n)],[[0,1+i,1+(i+1)%n] for i in range(n)],'Fasswasser',None,.5,True)
    return b,dict(text='Löschkübel des Schmieds, Grundfläche wie der alte; Wasser wie beim alten Löschkübel auf 0,40',wasser=dict(hoehe=round(H-w,3),radius=round(q,3)))
def fass_alt():b,e=fass('fass_alt','Daube grau');return b,dict(e,text='Wie fass, grau und trocken')
def kiste_gross():
    b=neu('kiste_gross');w,t,h=.74,.52,.44;d=.020;S='Kistenbrett';r=b.r
    for sx in(-1,1):
        for sy in(-1,1):brett(b,(sx*(w/2-.045),sy*(t/2-.045),.022),(sx*(w/2-.045),sy*(t/2-.045),h-.03),.045,.045,S,oben=(0,1,0),n=1)
    for k in range(3):
        H=(h-.045)/3;z=.022+H*(k+.5)
        for s in(-1,1):brett(b,(-w/2+r.uniform(0,.006),s*(t/2-d/2),z+r.uniform(-.002,.002)),(w/2-r.uniform(0,.006),s*(t/2-d/2),z+r.uniform(-.002,.002)),H-r.uniform(.006,.011),d,S,oben=(0,s,0));brett(b,(s*(w/2-d/2),-t/2+d+.002,z),(s*(w/2-d/2),t/2-d-.002,z+r.uniform(-.002,.002)),H-r.uniform(.006,.011),d,S,oben=(s,0,0))
    for y in(-.15,.0,.15):brett(b,(-w/2+.02,y,.030),(w/2-.02,y,.030),.140,.016,S)
    for x in(-w/2+.09,w/2-.09):brett(b,(x,-t/2+.005,.011),(x,t/2-.005,.011),.06,.022,S)
    # Deckel aus vier Brettern, eines sitzt schief
    ys=[-t/2-.004+(t+.008)*(i+.5)/4 for i in range(4)]
    for i,y in enumerate(ys):s=.008 if i==2 else 0;brett(b,(-w/2-.010+r.uniform(0,.008),y-s,h-.011+s*.3),(w/2+.010-r.uniform(0,.008),y+s*.4,h-.011),(t+.008)/4-r.uniform(.004,.009),.020,S,stoss=.010)
    for x in(-w/2+.115,w/2-.115):
        brett(b,(x,-t/2+.02,h+.007),(x,t/2-.02,h+.007),.052,.017,S)
        for y in ys:
            for e in(-1,1):nagel(b,(x+e*.014,y+e*.022,h+.0155),(0,0,1))
    for s in(-1,1):
        for x in(-w/2+.045,w/2-.045):
            for k in range(3):
                z=.022+(h-.045)/3*(k+.5)
                for e in(-1,1):nagel(b,(x+e*.006,s*t/2,z+e*.034),(0,s,0))
    # Eisenwinkel an den Schauecken
    for sx in(-1,1):
        for sy in(-1,1):
            for z in(.075,h-.075):
                brett(b,(sx*(w/2+.0015),sy*(t/2+.003),z),(sx*(w/2-.105),sy*(t/2+.0015),z),.034,.0036,'Reifeisen',oben=(0,sy,0),n=1,stoss=.002,krumm=.0006,fase=.0012,ton=.5);brett(b,(sx*(w/2+.0015),sy*(t/2+.003),z),(sx*(w/2+.0015),sy*(t/2-.105),z),.034,.0036,'Reifeisen',oben=(sx,0,0),n=1,stoss=.002,krumm=.0006,fase=.0012,ton=.5)
                nagel(b,(sx*(w/2-.080),sy*(t/2+.0035),z),(0,sy,0),.0065);nagel(b,(sx*(w/2+.0035),sy*(t/2-.080),z),(sx,0,0),.0065)
    for s in(-1,1): # Seilgriffe
        P=[(s*(w/2-.004+.040*math.sin(q)**.8 if 0<q<PI else w/2-.010),-.085*math.cos(q),.265-.085*math.sin(q)) for q in np.linspace(0,PI,13)];P=[(s*abs(p[0]),p[1],p[2]) for p in P];drall(b,P,.0095,'Seil',3,70)
        for y in(-.085,.085):b.kugel((s*(w/2+.006),y,.270),.0155,'Seil',8)
    return b,dict(text='Vernagelte Kiste mit Eisenwinkeln und Seilgriffen',ablage=.456)
def kiste_klein():
    b=neu('kiste_klein');w,t,h=.50,.38,.32;d=.014;S='Lattenholz';r=b.r
    for sx in(-1,1):
        for sy in(-1,1):brett(b,(sx*(w/2-.032),sy*(t/2-.032),.0),(sx*(w/2-.032),sy*(t/2-.032),h+.018),.036,.036,S,oben=(0,1,0),n=1,stoss=.005)
    for k in range(3):
        z=.045+k*.112
        for s in(-1,1):
            x0,x1=-w/2+r.uniform(0,.008),w/2-r.uniform(0,.008)
            if k==2 and s<0:x1-=.055 # Latte vorn oben ist ausgebrochen
            brett(b,(x0,s*(t/2-d/2),z+r.uniform(-.004,.004)),(x1,s*(t/2-d/2),z+r.uniform(-.004,.004)),.074+r.uniform(-.005,.005),d,S,oben=(0,s,0),stoss=.018 if k==2 and s<0 else .008)
            brett(b,(s*(w/2-d/2),-t/2+d+.002,z),(s*(w/2-d/2),t/2-d-.002,z+r.uniform(-.004,.004)),.074,d,S,oben=(s,0,0))
            for x in(-w/2+.032,w/2-.032):
                if not(k==2 and s<0 and x>0):
                    for e in(-1,1):nagel(b,(x+e*.004,s*t/2,z+e*.020),(0,s,0),.0045)
                for e in(-1,1):nagel(b,(s*w/2,math.copysign(t/2-.032,x)+e*.003,z+e*.020),(s,0,0),.0045)
    for i in range(4):y=-t/2+.05+(t-.10)*i/3;brett(b,(-w/2+.016,y,.022),(w/2-.016,y,.022),.078,.012,S)
    return b,dict(text='Offene Lattenkiste, leer, passt auf die große Kiste',ablage=.028)
def korb():
    b=neu('korb');H=.27;R=lambda t:.150+.062*t+.020*math.sin(t*PI)-.004*(t>.97);n=22;W=16
    def flecht(innen):
        def fn(u,v):
            a=u*2*PI;z=.012+(H-.012)*v;reihe=v*W;q=math.cos(a*n/2+PI*math.floor(min(reihe,W-.01)));dick=abs(math.sin(reihe*PI))**.6;return kreis(R(v)+(.0045*q*dick-.0052*(1-dick))*(1 if not innen else -1)-(.012 if innen else 0),a if not innen else -a,z)
        return fn
    b.flaeche(flecht(0),n*3,W*2,'Weide',lage=lambda u,v:(u*1.3+math.floor(v*W-.001)*.37,v*W*.05,math.floor(v*W-.001)*1.7),ton=.5);b.flaeche(flecht(1),n*2,W,'Weide',lage=lambda u,v:(u*1.2,v*.8,3),ton=.3)
    b.netz([kreis(.150,i/24*2*PI,.013) for i in range(24)],[list(range(24))[::-1]],'Weide');b.netz([kreis(.140,i/24*2*PI,.022) for i in range(24)],[list(range(24))],'Weide')
    for z,r,q in((H+.003,R(1)-.004,.0135),(.012,.151,.010)):drall(b,[kreis(r,i/60*2*PI,z+.002*nn(math.cos(i/60*2*PI)*2,math.sin(i/60*2*PI)*2,z)) for i in range(61)],q,'Weide',3,34,5)
    P=[((R(1)-.004)*math.cos(q),.010*math.sin(q*2),H-.03+.215*math.sin(q)**.85) for q in np.linspace(.0,PI,25)];drall(b,P,.0125,'Weide',3,36,5)
    for s in(-1,1): # Umwicklung am Henkelfuß
        for i in range(4):b.rohr([(s*(R(1)-.004)+.0155*math.cos(q),.0155*math.sin(q)*1.15,H+.010+i*.0085+.003*math.sin(q)) for q in np.linspace(0,2*PI,9)],.0040,'Weide',4)
    lage=[(0,0,.205)]+[(.094*math.cos(q),.094*math.sin(q),.190) for q in np.linspace(.3,.3+2*PI,7)[:-1]]+[(.045,.030,.262),(-.050,.022,.258),(.004,-.056,.256)]
    for x,y,z in lage:
        g=b.r.uniform(.037,.043);M=Matrix.Translation((x*b.r.uniform(.96,1.04),y,z))@Matrix.Rotation(b.r.uniform(-.8,.8),4,'X')@Matrix.Rotation(b.r.uniform(-.8,.8),4,'Y');alt=b.M;b.M=alt@M
        b.dreh([(.0003,-.80*g),(.32*g,-.86*g),(.80*g,-.52*g),(1.0*g,.05*g),(.90*g,.52*g),(.52*g,.86*g),(.20*g,.82*g),(.0003,.60*g)],'Apfel',12);b.rohr([(0,0,.6*g),(.002,.001,1.0*g),(.007,.002,1.28*g)],.0018,'Scheit',4,detail=1);b.M=alt
    b.netz([kreis(.150,i/16*2*PI,.165) for i in range(16)],[list(range(16))],'Weide',None,.05)
    return b,dict(text='Weidenkorb mit Äpfeln')
def sack():
    b=neu('sack');H=.62
    def form(u,v,d=0):
        a=u*2*PI;x,y=math.cos(a),math.sin(a);z=H*v
        if v<.76:t=v/.76;q=.205*(min(1,.50+t*3.6)**.55)*(1-.15*t**1.5)+.012*math.exp(-((t-.13)/.10)**2)
        elif v<.89:t=(v-.76)/.13;q=.174*(1-t)**1.25+.052*t+.020*math.sin(t*PI)
        else:t=(v-.89)/.11;q=.052+.052*t**.8
        eng=weich(.12,.86,v);falte=(.5+.5*math.sin(a*11+2.2*nn(x*1.5,y*1.5,3)))**1.6
        q*=1-.20*eng*falte*(1 if v<.89 else 1.2)-.055*eng*math.sin(a*5+1+v*2)
        q+=.030*nn(x*1.5,y*1.5,v*2.6)*(1-.6*eng)+.0150*math.sin(v*38+7*nn(x*1.3,y*1.3,8)+a*2)*weich(.0,.08,v)*(1-weich(.34,.62,v))*max(0,nn(x*1.1+4,y*1.1,v*2)+.40)
        schief=.055*v*v;return((q-d)*x*1.08+schief,(q-d)*y*.92-.018*v*v,z*(1-.02*x)-(.012*(1-x*y) if v>.97 else 0)+.004)
    b.flaeche(form,66,46,'Sackleinen',lage=lambda u,v:(u*1.25,v*.72,0),ton=.5);b.flaeche(lambda u,v:form(1-u,1-.10*v,.006+.010*v),33,3,'Sackleinen',lage=lambda u,v:(u*.6,v*.07,0),ton=.3)
    b.netz([form(i/22,0) for i in range(22)],[list(range(22))[::-1]],'Sackleinen')
    for k in range(3):drall(b,[Vector(form(q,.885+.012*k+.004*math.sin(q*9)))+Vector((math.cos(q*2*PI),math.sin(q*2*PI),0))*.0058 for q in np.linspace(0,1,37)],.0062,'Seil',2,60,4)
    for s,l in((1,.15),(.4,.11)):
        p=Vector(form(.735,.89));drall(b,[p+Vector((s*.05*t+.012*math.sin(t*5),-.012-.028*math.sin(min(1,t*1.4)*PI*.5)-.034*t,-l*t)) for t in np.linspace(0,1,12)],.0055,'Seil',2,60,4)
    # Flicken mit Heftstichen, liegt auf der Form
    U=lambda q:.69+.105*q;V=lambda q:.22+.20*q;b.flaeche(lambda u,v:Vector(form(U(u)+.004*math.sin(v*9),V(v)+.006*math.sin(u*8)))+Vector((math.cos(U(u)*2*PI),math.sin(U(u)*2*PI),0))*(.0030 if 0<u<1 and 0<v<1 else -.001),9,9,'Flicken',lage=lambda u,v:(u*.13+5,v*.13,0),ton=.5)
    for i in range(28):
        s,q=divmod(i,7);q=(q+.5)/7;u,v=((q,.05),(.95,q),(q,.95),(.05,q))[s];du,dv=((0,.05),(.05,0),(0,.05),(.05,0))[s];N=lambda u,v,h:Vector(form(U(u),V(v)))+Vector((math.cos(U(u)*2*PI),math.sin(U(u)*2*PI),0))*h
        b.rohr([N(u-du,v-dv,.001),N(u,v,.0062),N(u+du,v+dv,.001)],.0014,'Seil',4,detail=1)
    return b,dict(text='Zugebundener Kornsack, geflickt')
FLAMME=dict(ort=[0,.585,0],durchmesser=.50,hoehe=1.4,frei=dict(hoehe=1.5,radius=.5),glutbett=.56,licht=[0,.95,0]) # Werte von grafik, 24.12.
def jaegerplatz(was):
    """Vorratsplatz des Hauptwegs: Tasche mit Fellrolle auf einem Hackklotz, dahinter Pfosten mit Dörrfleisch und Bündel."""
    b=K1=neu('hackklotz');r=b.r;HK=.40
    def rinde(u,v):a=u*2*PI;x,y=math.cos(a),math.sin(a);q=.222+.030*(1-v)**3+.014*nn(x*1.6,y*1.6,1)+.010*abs(nn(x*7,y*7,v*1.2))+.006*nn(x*13,y*13,v*3);return kreis(q,a,(HK-.004)*v+(.010*nn(x*2,y*2,4) if v==1 else 0))
    b.flaeche(rinde,48,7,'Rinde',lage=lambda u,v:(v*HK,u*1.45,0),ton=.5)
    ob=[rinde(i/48,1) for i in range(48)];ri=lambda f,z:[(x*f,y*f,(z0 if f>.97 else z)) for x,y,z0 in ob];v=ri(1,0)+ri(.955,HK+.002)+ri(.5,HK+.003)+[(0,0,HK+.001)]
    b.netz(v,[[k*48+i,k*48+(i+1)%48,(k+1)*48+(i+1)%48,(k+1)*48+i] for k in(0,1) for i in range(48)]+[[96+i,96+(i+1)%48,144] for i in range(48)],'Hirnholz',None,.5,True)
    # Pfosten mit Querholz
    PF=lambda z:Vector((.035+.018*z+.010*math.sin(z*4),.275-.020*z,z));b.rohr([PF(z) for z in np.linspace(-.01,1.27,10)],lambda t:.036*(1-.18*t)+.003*math.sin(t*23),'Pfosten',9,ton=.4);p=PF(1.268);b.kugel(p,.0295,'Hirnholz',9,(1,1,.35),ton=.6)
    ZQ=1.10;QH=lambda x:Vector((x,.215+.012*math.sin(x*6),ZQ+.030*x+.007*math.sin(x*11)));b.rohr([QH(x) for x in np.linspace(-.315,.335,9)],lambda t:.0165*(1.1-.3*t),'Pfosten',8,ton=.7)
    for x in(-.315,.335):b.kugel(QH(x),.0150,'Hirnholz',8,(.35,1,1),ton=.6)
    for s in(-1,1): # Kreuzbund
        c=(PF(ZQ)+QH(.06))/2
        for k in(-1,0,1):b.rohr([c+Vector((.045*math.cos(q)+.010*k,.066*math.sin(q),s*.040*math.cos(q)+.010*k*s)) for q in np.linspace(0,2*PI,15)],.0048,'Seil',5,rund=True)
    b=neu('jaegertasche');r=b.r # ab hier alles, was beim Nehmen verschwindet
    # rotes Tuch oben am Pfosten: Zeichen für „hier liegt etwas“
    T0=PF(1.205)
    for k in(0,1,2):b.rohr([T0+Vector((.041*math.cos(q),.041*math.sin(q),.013*(k-1)+.005*math.sin(q*2+k*2))) for q in np.linspace(0,2*PI,17)],.0100,'Merktuch',6,rund=True,ton=.5)
    b.kugel(T0+Vector((.012,-.047,0)),.019,'Merktuch',9,(1,.8,1),ton=.4)
    for l,br,sx,sa in((.270,.085,.060,3.),(.200,.075,-.075,11.)):
        haut(b,lambda u,v,l=l,br=br,sx=sx,sa=sa:T0+Vector((.012+sx*v+(u-.5)*br*(.25+.75*weich(0,.55,v)),-.058-.080*min(1,v*2.2)+.016*math.sin(u*7+v*3+sa)*weich(0,.4,v),-.004-l*v*(1-.16*abs(u-.5)*(1 if sx>0 else -1))+.02*nn(u*2,v*2,sa))),8,10,.003,'Merktuch',lambda u,v,l=l,br=br:(v*l,u*br,0),.5)
    # Dörrfleisch: gewellte Streifen an Schnüren
    for i,x in enumerate((-.285,-.225,-.170,-.115,-.055)):
        o=QH(x);l=(.235,.300,.255,.315,.215)[i];w=(.046,.040,.050,.042,.044)[i];sa=i*7.3;dr=r.uniform(-.5,.5)
        b.rohr([o+Vector((.0*q,.019*math.cos(q),.019*math.sin(q))) for q in np.linspace(0,2*PI,9)],.0032,'Seil',4,rund=True);b.rohr([o+Vector((0,-.018,-.004)),o+Vector((0,-.020,-.055))],.0028,'Seil',4)
        def fl(u,v,o=o,l=l,w=w,sa=sa,dr=dr):
            a=dr+.7*nn(v*2,sa);q=(u-.5)*w*(.35+.75*math.sin(PI*min(1,v*.86+.10))**.6)*(1+.35*nn(v*5,u*2,sa));return o+Vector((q*math.cos(a)+.010*nn(v*3,sa,2),-.020+q*math.sin(a)+.012*nn(v*4,sa+3)+.010*math.sin(u*PI),-.045-l*v))
        haut(b,fl,4,12,.0075,'Doerrfleisch',lambda u,v,l=l,w=w:(v*l,u*w,0),r.random())
    # Leinenbündel am Querholz
    o=QH(.215)+Vector((0,-.012,-.215))
    def bu(u,v):
        # hängt am Hals: unten schwer und breit, darüber lange Zugfalten
        a=u*2*PI;x,y=math.cos(a),math.sin(a);z=-.170+.300*v;s=min(1,v/.78);eng=weich(.12,.80,s)
        q=float(np.interp(s,(0,.05,.12,.22,.34,.48,.62,.76,.88,1),(.022,.046,.063,.074,.074,.063,.047,.033,.023,.018))) if v<=.78 else .018+.040*((v-.78)/.22)**.8
        beule=.013*nn(x*1.7,y*1.7,s*2.2)*(1-eng)+.006*nn(x*3.4,y*3.4,s*4+3)*(1-eng);falte=(.5+.5*math.sin(a*8+nn(x,y,2)*4+s*.8))**1.5;zug=.13*eng*math.sin(a*3+1.3)
        q=max((q+beule)*(1-.34*eng*falte-zug*(1-s*.6)),.0125);return o+Vector((x*q+.010*(1-s)**1.5,y*q*.90-.006*(1-s),z+.010*nn(x*1.4,y*1.4,7)*(1-eng)))
    b.flaeche(bu,54,26,'Buendeltuch',lage=lambda u,v:(u*.45,v*.36,0),ton=.6);b.netz([bu(i/54,0) for i in range(54)],[list(range(54))[::-1]],'Buendeltuch',None,.6);b.flaeche(lambda u,v:bu(1-u,1-.16*v)-Vector((0,0,.003*v)),18,2,'Buendeltuch',lage=lambda u,v:(u*.5,v*.05,1),ton=.2)
    for k in(0,1):drall(b,[o+Vector((.021*math.cos(q),.020*math.sin(q),.066+.008*k)) for q in np.linspace(0,2*PI,13)],.0048,'Seil',2,60,4)
    b.rohr([o+Vector((.018,0,.070)),o+Vector((.012,.004,.150)),o+Vector((0,.012,.232))],.0040,'Seil',5);b.rohr([QH(.215)+Vector((0,.020*math.cos(q),.020*math.sin(q))) for q in np.linspace(0,2*PI,9)],.0040,'Seil',4,rund=True)
    # Tasche: lehnt leicht zurück
    alt=b.M;b.M=Matrix.Translation((-.015,-.045,HK+.003))@Matrix.Rotation(math.radians(9),4,'Z')@Matrix.Rotation(math.radians(-5),4,'X')
    B_,T_,H_=.178,.070,.265;se=lambda c:math.copysign(abs(c)**.62,c)
    def leib(u,v):
        a=u*2*PI;x,y=math.cos(a),math.sin(a);bauch=math.sin(PI*min(1,.12+v*.86))**.5;q=(.90+.10*bauch)*(1-.05*v)
        return Vector((B_*se(x)*q+.008*nn(x*3,y*3,v*3),T_*se(y)*(.62+.55*bauch)*(1-.12*v)+.013*nn(x*2.4,v*4,y*2),H_*v+.004+.006*nn(x*2,y*2)*(1 if v>.9 else 0)-(.012*(1-abs(x)) if v==1 else 0)))
    b.flaeche(leib,44,12,'Taschenleder',lage=lambda u,v:(u*.95,v*.27,0),ton=.45)
    for v_,g in((0,-1),(1,1)):b.netz([leib(i/44,v_) for i in range(44)],[list(range(44))[::g]],'Taschenleder',None,.3)
    vorn=lambda x,z:min(leib(.5+.25+.25*q,max(0,min(1,z/H_))).y for q in(0,)) # Bauchlinie vorn
    PL=[(T_*.92,.185),(T_*.80,.245),(T_*.35,.279),(-T_*.35,.283),(-T_*.88,.258)]+[(None,z) for z in(.225,.185,.145,.105,.072)]
    KL=[Vector((0,(y if y is not None else vorn(0,z)-.0075),z)) for y,z in PL];LL=[0]
    for a,c in zip(KL,KL[1:]):LL.append(LL[-1]+(c-a).length)
    def pfad(s):s=max(0,s)*LL[-1];i=min(max(int(np.searchsorted(LL,s))-1,0),len(KL)-2);return KL[i].lerp(KL[i+1],(s-LL[i])/(LL[i+1]-LL[i]))
    def klappe(u,v,h=0):
        x=2*u-1;s=v*(1-.17*abs(x)**3.2-.02*math.cos(x*9));p=pfad(s);aus=weich(.45,.62,s);y=p.y+(.012*x*x*aus if p.y<0 else -.006*x*x)-h*aus;return Vector((x*(B_+.004)*(1-.03*v),y-.004+.007*nn(x*2.2,s*5,3),p.z-.007*x*x*(1-aus)+h*(1-aus)+.002*nn(x*3,s*3)))
    haut(b,lambda u,v:klappe(u,v),18,20,.0055,'Taschenleder',lambda u,v:(u*.36+2,v*LL[-1],0),.62)
    for i in range(30): # Naht an der Klappe
        u=.035+.93*(i+.5)/30;x=2*u-1;b.rohr([klappe(u+d,.955,.0032+e) for d,e in((-.010,-.001),(0,.0018),(.010,-.001))],.0013,'Seil',4,detail=1)
    for s in(-1,1): # Schließriemen mit Schnalle
        u=.5+s*.235;P_=[klappe(u,v,.0055) for v in np.linspace(.30,.99,10)]+[klappe(u,.99,.0055)+Vector((0,.004,-.022)),klappe(u,.99,.004)+Vector((s*.002,.004,-.048))];band(b,P_,lambda t:(0,-1,.35) if t>.3 else(0,-.3,1),.026,'Riemenleder',.0042,26)
        c=klappe(u,.80,.0105);w,h=.0205,.0165;b.rohr([c+Vector((w*math.copysign(min(1,abs(1.25*math.cos(q))),math.cos(q)),-.002,h*math.copysign(min(1,abs(1.25*math.sin(q))),math.sin(q)))) for q in np.linspace(.2,.2+2*PI,17)],.0030,'Messing',6,rund=True);b.rohr([c+Vector((0,-.001,h)),c+Vector((0,-.0055,0)),c+Vector((0,-.002,-h-.003))],.0022,'Messing',5)
        for v in(.36,.42):nagel(b,klappe(u,v,.0085),(0,-.5,1) if v<.4 else(0,-1,.6),.0048,'Messing')
        c=Vector((s*(B_-.002),.004,.215));b.rohr([c+Vector((s*(.004+.012*math.sin(q)**2),.017*math.cos(q),.017*math.sin(q)+.004)) for q in np.linspace(0,2*PI,13)],.0034,'Messing',6,rund=True);band(b,[c+Vector((s*.000,0,-.070)),c+Vector((s*.004,0,-.035)),c+Vector((s*.008,0,-.005)),c+Vector((s*.003,0,.010))],lambda t:(s,0,.1),.028,'Riemenleder',.004,8)
    # Fellrolle auf der Klappe, mit zwei Riemen gebunden
    RZ=.283+.055;RX=.186
    def rolle(u,v):a=u*2*PI;x=RX*(2*v-1)+(.006*nn(math.cos(a)*2,math.sin(a)*2,v) if v in(0,1) else 0);q=.057+.006*nn(x*9,math.cos(a)*1.6,math.sin(a)*1.6)+.0022*nn(x*26,math.cos(a)*4,math.sin(a)*4)-.010*sum(math.exp(-((x-c)/.012)**2) for c in(-.095,.095))+.005*(u if u<.999 else 0);return(x,.004+q*math.cos(a),RZ+q*.93*math.sin(a))
    b.flaeche(rolle,30,24,'Decke',lage=lambda u,v:(u*.35,v*.37,0),ton=.5)
    for s in(-1,1): # Schneckenende
        q=[(s*RX,)+rolle(i/30,1 if s>0 else 0)[1:] for i in range(30)];M_=(s*RX,.004,RZ);nz=lambda f,d:[(M_[0]-s*d,M_[1]+(y-M_[1])*f,M_[2]+(z-M_[2])*f) for _,y,z in q];ringe=[nz(1,0),nz(.86,-.003),nz(.74,.006),nz(.60,-.001),nz(.46,.007),nz(.32,.0),nz(.14,.006)];v=[p for k in ringe for p in k];f=[[k*30+i,k*30+(i+1)%30,(k+1)*30+(i+1)%30,(k+1)*30+i] for k in range(6) for i in range(30)]+[[180+i for i in range(30)]];b.netz(v,[x[::s] for x in f],'Decke',[(p[1]*3,p[2]*3,k_) for k_,p in enumerate(v)],.75,True)
    for c in(-.095,.095):band(b,[(c+.002*math.sin(q*3),.004+.0550*math.cos(q),RZ+.0525*math.sin(q)) for q in np.linspace(-PI*.5,PI*1.5,25)],lambda t:(0,math.cos(-PI*.5+t*2*PI),math.sin(-PI*.5+t*2*PI)),.017,'Riemenleder',.0038,30,quer=1);b.rohr([(c+.011*math.cos(q),-.018+.004*math.sin(q),RZ+.0535+.009*math.sin(q)) for q in np.linspace(0,2*PI,11)],.0022,'Messing',5,rund=True)
    # Schulterriemen hängt vorn über den Klotz
    b.M=alt;K_=[(-.190,-.020,HK+.222),(-.212,-.060,HK+.150),(-.222,-.110,HK+.060),(-.212,-.165,HK-.020),(-.165,-.232,HK-.120),(-.080,-.268,HK-.205),(.020,-.274,HK-.215),(.110,-.258,HK-.150),(.180,-.205,HK-.050),(.205,-.140,HK+.035),(.196,-.070,HK+.120),(.166,.012,HK+.222)]
    band(b,K_,lambda t:Vector((-math.cos(t*PI)*.95,-math.sin(t*PI)*1.1,.12)),.030,'Riemenleder',.0045,54)
    if was=='hackklotz':return K1,dict(text='Hackklotz und Pfosten mit Querholz; bleibt stehen, wenn die Tasche genommen ist',halbmesser=.36)
    return b,dict(text='Jägertasche mit Deckenrolle, Dörrfleisch, Bündel und rotem Tuch; gleicher Ursprung wie hackklotz, verschwindet beim Nehmen',auf='hackklotz')
def feuerschale():
    b=neu('feuerschale');r0,zr=.365,.640;S='Schaleneisen';beule=lambda x,y,z:.0055*nn(x*9,y*9,z*9)+.0025*nn(x*21,y*21,z*21)
    prof=[(math.sin(q)*r0/math.sin(1.18),zr-.215*(math.cos(q)-math.cos(1.18))/(1-math.cos(1.18))) for q in np.linspace(0.02,1.18,13)]
    def aus(u,v):r,z=prof[round(v*12)];x,y,_=kreis(1,u*2*PI,0);d=beule(x*r*2,y*r*2,z*2);return kreis(r+d,u*2*PI,z+d*.5)
    def inn(u,v):r,z=prof[12-round(v*12)];x,y,_=kreis(1,u*2*PI,0);d=beule(x*r*2,y*r*2,z*2);return kreis(max(.001,r-.010+d),u*2*PI,z+.006+d*.5)
    b.flaeche(aus,52,12,S,lage=lambda u,v:(u*2.2,v*.45,0),ton=.5);b.flaeche(inn,40,8 if 0 else 12,S,lage=lambda u,v:(u*2.2,v*.45,4),ton=.4)
    b.rohr([Vector(kreis(r0+.002+.0035*nn(math.cos(q)*2.4,math.sin(q)*2.4),q,zr+.002+.004*nn(math.cos(q)*1.8,math.sin(q)*1.8,7))) for q in np.linspace(0,2*PI,53)],.0125,S,8,ton=.6,rund=True)
    # drei geschmiedete Füße, oben um den Rand gerollt, unten breit geschlagen
    for i in range(3):
        a=PI/2+PI+.0+i*2*PI/3+.52;x=Vector((math.cos(a),math.sin(a),0));q=Vector((-x.y,x.x,0));L=[(r0+.024,zr+.006,.034,.010),(r0+.0215,zr-.026,.038,.012),(.341,zr-.075,.038,.014),(.283,zr-.135,.035,.016),(.254,.400,.032,.017),(.258,.215,.030,.018),(.292,.100,.031,.017),(.345,.030,.036,.013),(.385,.009,.050,.010),(.425,.008,.044,.008)];v=[];lg=[]
        for j,(r,z,br,di) in enumerate(L):
            t=Vector((L[min(j+1,9)][0]-L[max(j-1,0)][0],0,L[min(j+1,9)][1]-L[max(j-1,0)][1])).normalized();n=Vector((-t.z,0,t.x));f=.0035
            for k,(p,w) in enumerate(((-1,-1),(-1,-1),(1,-1),(1,-1),(1,1),(1,1),(-1,1),(-1,1),(-1,-1))):
                p_=p*(br/2-(f if k in(1,2,5,6) else 0));w_=w*(di/2-(f if k in(0,3,4,7,8) else 0));s_=1+.06*nn(j*1.7,k*.9,i*5.);v.append(x*(r+n.x*w_*s_)+q*p_*s_+O_*(z+n.z*w_));lg.append((j*.08+i,k*.012,0))
        b.netz(v,[[j*9+k,j*9+k+1,(j+1)*9+k+1,(j+1)*9+k] for j in range(9) for k in range(8)],'Schmiedeeisen',lg,None,True)
        for j,u in((0,-1),(9,1)):b.netz([v[j*9+k] for k in range(8)],[list(range(8))[::u]],'Schmiedeeisen')
        # Ring als Tragegriff zwischen den Füßen
        for r_,z in((.361,zr-.060),(.308,zr-.120)):p=x*r_+O_*z;nagel(b,p,x+O_*(-.75),.0105,'Schmiedeeisen')
        if i<2:
            a2=a+PI/3;y=Vector((math.cos(a2),math.sin(a2),0));w=Vector((-y.y,y.x,0));m=y*(r0+.012)+O_*(zr-.050);b.rohr([m+w*(.050*math.cos(c))+O_*(.050*math.sin(c)-.018)+y*(.006-.010*math.sin(c)) for c in np.linspace(0,2*PI,25)],.0062,'Schmiedeeisen',7,rund=True);b.rohr([m-w*.020+O_*.022-y*.02,m-w*.018+O_*.030+y*.012,m+w*.018+O_*.030+y*.012,m+w*.020+O_*.022-y*.02],.0075,'Schmiedeeisen',6)
    b.rohr([kreis(.256+.002*nn(math.cos(q)*3,math.sin(q)*3),q,.235+.003*nn(math.cos(q)*2,math.sin(q)*2,4)) for q in np.linspace(0,2*PI,43)],.0085,'Schmiedeeisen',7,rund=True)
    # Asche, Glutbett, Scheite
    b.flaeche(lambda u,v:((1-v)*.280*math.cos(u*2*PI),(1-v)*.280*math.sin(u*2*PI),.542+.030*v+.012*nn(math.cos(u*2*PI)*(1-v)*4,math.sin(u*2*PI)*(1-v)*4,2)*(1 if v>0 else 0)),36,8,'Asche',lage=lambda u,v:((1-v)*.280*math.cos(u*2*PI),(1-v)*.280*math.sin(u*2*PI),0),ton=.5)
    k=0
    for ring,n,gr in((.055,6,.036),(.135,12,.034),(.200,16,.028),(.250,15,.019)):
        for i in range(n):a=(i+b.r.uniform(-.25,.25))/n*2*PI+ring*9;g=gr*b.r.uniform(.75,1.2);klumpen(b,(ring*math.cos(a),ring*math.sin(a),.572-.09*ring+b.r.uniform(-.004,.008)),(g*1.15,g*.9,g*.72),'Kohle')
    for a,l0,l1,z0,z1,g in((.35,-.245,.165,.600,.648,.036),(2.35,-.225,.190,.604,.655,.034),(4.45,-.215,.200,.606,.668,.033),(1.35,-.150,.235,.650,.690,.028)):
        d=Vector((math.cos(a),math.sin(a),0));q=Vector((-d.y,d.x,0));sa=b.r.random()*40;ring=[(-1,-.45),(-.62,-.80),(0,-.95),(.62,-.80),(1,-.45),(.42,.42),(.05,.95),(-.45,.36)];v=[];lg=[];o=b.r.uniform(-.03,.03)
        for j in range(7):
            t=j/6;p=d*(l0+(l1-l0)*t)+q*(o+.012*nn(t*2.2,sa))+O_*(z0+(z1-z0)*t);s_=(.62 if j in(0,6) else .92 if j in(1,5) else 1)
            for k in range(9):x_,y_=ring[k%8];e=s_*g*.92*(1+.42*nn(t*5,k%8*.9,sa));v.append(p+q*x_*e+O_*y_*e+d*(.012*nn(k%8*1.3,sa,j) if j in(0,6) else 0));lg.append((t*(l1-l0)+sa,k*.022,0))
        t_=b.r.random();b.netz(v,[[j*9+k,j*9+k+1,(j+1)*9+k+1,(j+1)*9+k] for j in range(6) for k in range(8)],'Scheit',lg,t_,True)
        for j,u in((0,-1),(6,1)):b.netz([v[j*9+k] for k in range(8)],[list(range(8))[::u]],'Scheit',None,t_)
    return b,dict(text='Feuerschale aus gehämmertem Eisen; die Flamme setzt das Spiel',flamme=FLAMME)
O_=Vector((0,0,1))
# ---------------------------------------------------------------- Zusammenbau
ZIELE=dict(fass=(3400,1250,640),wasserfass=(3600,1300,680),kiste_gross=(5200,1400,420),kiste_klein=(3000,900,320),korb=(6500,1700,700),sack=(4600,1200,520),feuerschale=(7500,1900,760),fass_alt=(3400,1250,640),hackklotz=(2600,1100,520),jaegertasche=(8500,2600,950),loeschbottich=(3000,1100,600))
def flaechenstueck(o,i):a=o.data.attributes.new('stueck','INT','FACE');a.data.foreach_set('value',[i]*len(o.data.polygons))
if __name__=='__main__':
    KERN=int(os.environ.get('KERNE','8'));alt=ding.zyklen
    def zyklen(spp):s=alt(spp);s.render.threads=KERN;return s
    ding.zyklen=zyklen;ding.ZIEL=AUS;bpy.ops.wm.read_factory_settings(use_empty=True)
    for n in('Teile','Texturen','heute'):os.makedirs(f'{AUS}/{n}',exist_ok=True)
    G=dict(fass=fass,wasserfass=wasserfass,kiste_gross=kiste_gross,kiste_klein=kiste_klein,korb=korb,sack=sack,feuerschale=feuerschale,fass_alt=fass_alt,hackklotz=lambda:jaegerplatz('hackklotz'),jaegertasche=lambda:jaegerplatz('jaegertasche'),loeschbottich=loeschbottich);info={};obs=[]
    for i,n in enumerate(NAMEN):
        b,e=G[n]();o=b.objekt(n);roh=len(o.data.polygons);o.data.set_sharp_from_angle(angle=math.radians(42));o.data.polygons.foreach_set('use_smooth',[True]*roh);weiche_kohle(o)
        if roh>ZIELE[n][0]*1.05:p=stufe(o,n+'0',ZIELE[n][0]);bpy.data.objects.remove(o);o=p
        flaechenstueck(o,i);o.location.x=ORT[n];info[n]=e;obs.append(o);print('TEIL',n,'gebaut',roh,'genommen',len(o.data.polygons),flush=True)
    nur(*obs);bpy.ops.object.transform_apply(location=True);bpy.ops.object.join();A=bpy.context.view_layer.objects.active;A.name='Satz'
    A.data.uv_layers.new(name='UV');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=0,area_weight=.3,correct_aspect=True,scale_to_bounds=False);bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(rotate=True,margin_method='FRACTION',margin=.0008,shape_method='CONCAVE');bpy.ops.object.mode_set(mode='OBJECT')
    me=A.data;uv=np.empty(len(me.loops)*2,np.float32);me.uv_layers[0].data.foreach_get('uv',uv);uv=uv.reshape(-1,3,2);co=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('co',co);vi=np.empty(len(me.loops),np.int32);me.loops.foreach_get('vertex_index',vi);P=co.reshape(-1,3)[vi].reshape(-1,3,3)
    fu=np.abs(np.cross(uv[:,1]-uv[:,0],uv[:,2]-uv[:,0])).sum()/2;fw=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1).sum()/2;print('TEIL Karte belegt',round(float(fu),3),'Fläche m²',round(float(fw),2),'Pixel je Meter',round(math.sqrt(fu/fw)*4096),flush=True)
    os.makedirs(AUS+'/heute',exist_ok=True);backe(A,None,GR,'heute');np.save(Z+'/Pruefung/haeuser-arbeit/dorfgeraet-info.npy',np.array([json.dumps(info)]))
    bpy.ops.wm.save_as_mainfile(filepath=Z+'/Pruefung/haeuser-arbeit/dorfgeraet.blend',compress=True);print('BILD gebacken',GR,flush=True)
