"""Umfriedung und Kleinteile der gegründeten Orte (O41). blender -b -P umfriedung.py -- teile [Namen] | tore | ausgeben | durchfahrt | bild NAME[,Blick]
Stücke stehen auf dem Gelände (z=0), 2 m lang, Ursprung am linken Ende, Innenseite +y. Füße reichen 0,7 bis 0,85 m tief.
Drei Stufen auf denselben Punkten: flecht (Zaun), pal (Palisade), mauer (Bruchstein). Tore sind 4,5 m lang, licht 3,8 m bei offenen Flügeln."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import ortshaus as OH
from ortshaus import *
from stuecke import register
import teile as T,dorfteile as DO,kleinteile as KL
UM={};teil=register(UM,gruppe='umfriedung')
def pfahl(b,x,y,h,r,fuss=-.8,stoff='rinde',spitz=True,n=11):
    r*=(1,1.12,1.26)[b.lod] # wenige Kanten machen den Stamm sonst schmaler, die Wand bekäme Lücken
    q=b.U(-.015,.015);b.rohr([(x,y,fuss),(x+q,y,h*.5),(x+q,y+b.U(-.01,.01),h-(r*1.6 if spitz else .02)),(x,y,h)],(lambda t:r if t<.9 else .014) if spitz else (lambda t:r if t<.97 else r*.8),stoff,(n,7,5)[b.lod],(b.U(.78,1.02),)*3)
# ---------------------------------------------------------------- Stufe 1: Flechtzaun
FH=1.22;TL=4.5 # Torlänge; licht bleiben 3,8 m bei offenen Flügeln
def geflecht(b,x0,x1,z0,z1,bo=None):
    """Ruten wechselnd vor und hinter den Staken. bo: Oberkante als Funktion von x."""
    if b.lod==2:
        for s in(-1,1):
            t=.36;b.netz([(x0,s*.022,z0),(x1,s*.022,z0),(x1,s*.022,z1),(x0,s*.022,z1)][::-s],[[0,1,2,3]],[[(0,.05),((x1-x0)*.5,.05),((x1-x0)*.5,.95),(0,.95)][::-s]],'korb',(t,t*.98,t*1.05))
        return
    d=.047 if b.lod==0 else .094;k=(x1-x0)/.25;m=int(k*(3 if b.lod==0 else 2))+1
    for j in range(int((z1-z0)/d)):
        z=z0+d*(j+.5);g=1 if j%2 else -1;t=b.U(.72,1.05);a,c=x0+b.U(-.03,.02),x1+b.U(-.02,.03)
        b.rohr([Vector((a+(c-a)*i/(m-1),g*.030*math.cos(PI*k*i/(m-1)),z+.010*nn(i*.7,j*3.1))) for i in range(m)],b.U(.019,.026) if b.lod==0 else .044,'balken%d'%(j%4),4 if b.lod==0 else 3,(t,t*.94,t*.86))
@teil('ort_flecht_feld',(2,.16,1.3),dict(korb=3,balken=1),'Flechtzaun, 1,25 m hoch, 2 m lang')
def _(b):
    for i in range(8 if b.lod<2 else 3):x=(.125+.25*i) if b.lod<2 else .33+.67*i;pfahl(b,x,0,FH+b.U(.02,.12),.024 if b.lod<2 else .035,-.45,spitz=False,n=6)
    geflecht(b,0,2,.05,FH);b.kasten_koll((1,0,.35),(2,.14,1.8))
@teil('ort_flecht_ecke',(.18,.18,1.5),dict(balken=1),'Eckpfosten, nimmt Felder in jedem Winkel auf')
def _(b):pfahl(b,0,0,1.46,.085,spitz=False);b.kasten_koll((0,0,.35),(.17,.17,2.2))
@teil('ort_flecht_ende',(.8,.2,1.5),dict(balken=2),'Endpfosten mit Strebe; der Zaun kommt von links, die Strebe steht rechts')
def _(b):pfahl(b,0,0,1.46,.085,spitz=False);b.rohr([(.62,0,-.35),(.05,0,.98)],.05,'rinde',(9,6,4)[b.lod]);b.kasten_koll((0,0,.35),(.17,.17,2.2));b.kasten_koll((.25,0,.3),(.4,.12,.7))
@teil('ort_flecht_tor',(TL,.24,1.75),dict(balken=2,eisen=1),'zwei starke Torpfosten, oben offen; licht 3,8 m bei offenen Flügeln')
def _(b):
    for x in(.12,TL-.12):
        pfahl(b,x,0,1.72,.125,spitz=False)
        for z in(.30,1.02):b.balken((x+(.12 if x<2 else -.12),-.03,z),(x+(.17 if x<2 else -.17),-.03,z),.03,.05,'eisen',n=1,krumm=0,ab=1)
        b.kasten_koll((x,0,.4),(.26,.26,2.6))
@teil('ort_flecht_fluegel',(2.03,.12,1.25),dict(balken=2,korb=2,eisen=1),'Gatterflügel, Angel bei x=0; rechter Flügel gespiegelt')
def _(b):
    for z in(.20,1.14):b.balken((0,0,z),(2.02,0,z),.06,.08,'balken1',n=3,krumm=.004)
    for x in(.05,1.02,1.98):b.balken((x,0,.12),(x,0,1.24),.07,.07,'balken2',oben=(0,-1,0),n=2,krumm=0)
    geflecht(b,.09,1.94,.26,1.09);b.balken((.08,-.045,.24),(1.94,-.045,1.10),.05,.07,'balken0',oben=(0,-1,0),n=2,krumm=0);b.kasten_koll((1.01,0,.68),(2.02,.10,1.15))
# ---------------------------------------------------------------- Stufe 2: Palisade
@teil('ort_pal_feld',(2,.4,2.9),dict(balken=8),'Palisade aus gespitzten Stämmen, 2 m lang')
def _(b):
    n=9;w=2/n
    for i in range(n):x=w*(i+.5);pfahl(b,x,b.U(-.012,.012),b.U(2.42,2.80),w*.535,-.8)
    for z in(.55,1.85):b.balken((0,.17,z),(2,.17,z),.10,.15,n=4 if b.lod==0 else 1,krumm=0,enden=(0,0))
    b.kasten_koll((1,0,.9),(2,.26,3.4))
@teil('ort_pal_ecke',(.4,.4,3.1),dict(balken=2,eisen=1),'starker Eckstamm mit Eisenband, nimmt Felder in jedem Winkel auf')
def _(b):
    pfahl(b,0,0,3.05,.19,-.85,n=14)
    for z in(.62,2.30):b.dreh((0,0,z),[(.192,0),(.200,.004),(.200,.056),(.192,.06)],'eisen',(14,8,5)[b.lod],ab=2)
    b.kasten_koll((0,0,.9),(.36,.36,3.5))
@teil('ort_pal_ende',(1.0,.4,3.1),dict(balken=3,eisen=1),'Endstamm mit zwei niedrigen Stämmen und Strebe')
def _(b):
    UM['ort_pal_ecke']['f'](b);pfahl(b,.29,0,1.72,.12);pfahl(b,.52,0,1.12,.115);b.kasten_koll((.40,0,.4),(.46,.24,2.2))
@teil('ort_pal_tragwerk',(TL,2.2,4.3),dict(balken=6),'Torstämme, Querhölzer und Knaggen unter dem Schindeldach')
def _(b):
    for x in(.13,TL-.13):
        pfahl(b,x,0,3.75,.165,-.9,spitz=False,n=14);b.balken((x,-1.02,3.52),(x,1.02,3.52),.16,.18,n=4,krumm=0)
        for s in(-1,1):b.bogen([Vector((x,s*(.14+.72*t),2.72+.72*t**.75)) for t in np.linspace(0,1,8)],.11,.12,oben=(1,0,0))
        b.kasten_koll((x,0,1.4),(.34,.34,4.6))
    b.balken((TL/2,-1.02,3.52),(TL/2,1.02,3.52),.14,.16,n=4,krumm=0)
@teil('ort_pal_fluegel',(2.01,.2,2.9),dict(balken=5,eisen=2),'Torflügel aus gespaltenen Stämmen, Angel bei x=0; rechter Flügel gespiegelt')
def _(b):
    for i in range(9):x=.112+.2225*i;b.balken((x,0,.08),(x,0,2.86+b.U(-.05,.03)),.216,.085,'balken%d'%b.r.randrange(6),oben=(0,-1,0),n=4 if b.lod==0 else 1,krumm=.004)
    for z in(.45,1.45,2.45):b.balken((.02,.075,z),(1.99,.075,z),.06,.15,'balken2',n=2,krumm=0)
    b.balken((.10,.08,.52),(1.90,.08,2.40),.05,.13,'balken1',oben=(0,1,0),n=2,krumm=0)
    for z in(.45,2.45):b.balken((-.02,-.052,z),(1.60,-.052,z),.014,.075,'eisen',n=1,krumm=0,ab=2)
    b.kasten_koll((1.0,0,1.45),(1.99,.14,2.8))
# ---------------------------------------------------------------- Stufe 3: Bruchsteinmauer
@teil('ort_mauer_feld',(2,.72,2.5),dict(stein=18,lehm=5),'Bruchsteinmauer mit Deckplatten, 2 m lang')
def _(b):DO.TEILE['mauer_feld']['f'](b)
@teil('ort_mauer_ecke',(.9,.9,3.1),dict(stein=12,lehm=2),'Eckpfeiler, nimmt Felder in jedem Winkel auf')
def _(b):DO.TEILE['mauer_pfeiler']['f'](b)
@teil('ort_mauer_ecke_licht',(.9,.9,3.5),dict(stein=12,lehm=2,eisen=2,glas=1),'Eckpfeiler mit Laterne; Licht bei z=3,27')
def _(b):
    DO.TEILE['mauer_pfeiler']['f'](b);b.dreh((0,0,2.98),[(.10,0),(.10,.12),(.07,.15),(1e-4,.15)],'fels',(12,8,5)[b.lod]);M=b.M;b.M=M@Matrix.Translation((0,0,3.12))@Matrix.Scale(1.35,4);KL.laterne(b,0,0,0);b.M=M
@teil('ort_mauer_ende',(1.5,.9,3.1),dict(stein=15,lehm=3),'Endpfeiler mit Strebepfeiler; die Mauer kommt von links')
def _(b):
    DO.TEILE['mauer_pfeiler']['f'](b)
    for i,(l,h0,h1) in enumerate(((.62,-.8,.55),(.46,.55,1.15),(.28,1.15,1.62))):
        z=h0
        while z<h1-.02:h=min(b.U(.26,.34),h1-z);h=h1-z if h1-z-h<.12 else h;b.stein((.40+l/2,0,z+h/2),(l,.56-b.U(0,.03),h-.012),rund=.12,n=3,moos=.45,beule=.08);z+=h
    b.kasten_koll((.70,0,0),(.60,.56,1.6))
@teil('ort_mauer_fluegel',(2.01,.16,3.04),dict(bretter=9,eisen=4),'Torflügel des Torhauses, Angel bei x=0; rechter Flügel gespiegelt')
def _(b):
    T.blatt(b,2.0,3.04,'balken')
    for z in(.42,.62,.72):T.band(b,-.015,1.70,3.04*z,-.027)
    b.balken((.10,.045,.42),(1.90,.045,2.62),.035,.14,'balken',n=2,krumm=0)
    for z in np.arange(.25,2.95,.36):
        for x in np.arange(.12,1.95,.25):b.kugel((x,-.03,z),.016,'eisen',6,ab=1)
# ---------------------------------------------------------------- Kleinteile für den Ortskern
@teil('ortsschild',(1.9,.3,2.5),dict(balken=2,bretter=2,eisen=1),'Ortsschild am Tor; Schriftfeld 1,36 x 0,40 m bleibt leer, Schrift setzt das Spiel')
def _(b):
    for x in(-.80,.80):
        b.balken((x,0,-.7),(x+b.U(-.01,.01),0,2.28),.13,.13,'balken%d'%b.r.randrange(4),oben=(0,-1,0),n=5,krumm=.008);b.stein((x,0,.02),(.34,.34,.20),rund=.2,n=3,moos=.7);b.kasten_koll((x,0,.8),(.16,.16,3.0))
    b.balken((-.98,0,2.16),(.98,0,2.16),.12,.13,'balken2',n=5,krumm=.012)
    for s in(-1,1):b.bogen([Vector((s*(.74-.34*t**1.3),0,1.98+.12*t**.6)) for t in np.linspace(0,1,6)],.06,.07,oben=(0,-1,0)) if b.lod<2 else None
    n=14 if b.lod==0 else 6 if b.lod==1 else 2;x0,x1=-.74,.74;o=lambda x:1.93+.045*math.cos(x*4.2);u=lambda x:1.42-.035*math.cos(x*4.2);v=[];l=[]
    for i in range(n+1):
        x=x0+(x1-x0)*i/n
        for y,z in((-.03,u(x)),(-.03,o(x)),(.03,o(x)),(.03,u(x))):v.append((x,y,z));l.append((x*.8+.7,z-1.38))
    f=[[i*4+j,(i+1)*4+j,(i+1)*4+(j+1)%4,i*4+(j+1)%4] for i in range(n) for j in range(4)];b.netz(v,f,[[l[k] for k in q] for q in f],'diele0',(1.08,1.0,.88));e=len(v)-4;b.netz(v[:4],[[0,1,2,3]],[l[:4]],'diele0');b.netz(v[e:],[[3,2,1,0]],[l[e:][::-1]],'diele0')
    for x in(-.52,.52):b.rohr([(x,0,2.10),(x,0,1.94)],.010,'eisen',5,ab=2)
    for x in(-.68,.68):b.balken((x,-.036,1.44),(x,-.036,1.90),.035,.012,'eisen',oben=(0,-1,0),n=1,krumm=0,ab=2)
@teil('ortsbank',(1.7,.6,.9),dict(balken=2,stein=2),'Bank aus halbem Stamm auf zwei Steinen, mit Lehne')
def _(b):
    for x in(-.56,.56):b.stein((x,.02,.13),(.26,.40,.52),rund=.16,n=3,moos=.6,beule=.1);b.balken((x*1.05,.23,.0),(x*1.05,.33,.90),.07,.08,'balken1',oben=(1,0,0),n=2,krumm=0)
    m=9;v=[];l=[]
    for x in(-.82,.82):
        for a in np.linspace(PI,2*PI,m):v.append((x,.215*math.cos(a),.445+.13*math.sin(a)));l.append((x*.6+.6,.02+.9*(a-PI)/PI))
    b.netz(v,[[i,i+1,m+i+1,m+i][::-1] for i in range(m-1)],[[l[k] for k in(i,i+1,m+i+1,m+i)][::-1] for i in range(m-1)],'rinde');b.netz(v[:m],[list(range(m))[::-1]],[[(p[1]+.3,p[2]) for p in v[:m]][::-1]],'hirn');b.netz(v[m:],[list(range(m))],[[(p[1]+.3,p[2]) for p in v[m:]]],'hirn')
    b.balken((-.82,0,.452),(.82,0,.452),.43,.03,'diele1',n=5,krumm=.004);b.balken((-.78,.285,.76),(.78,.285,.76),.045,.17,'brett0',oben=(0,.1,1),n=4,krumm=.01);b.kasten_koll((0,.08,.38),(1.64,.55,.78))
@teil('wegstein',(.5,.35,.95),dict(stein=2),'Wegstein mit glatter Vorderseite für ein Zeichen; Feld 0,24 x 0,24 m bei z=0,62')
def _(b):
    n=(20,12,6)[b.lod];R=((-.5,.25,.17),(.0,.25,.17),(.35,.235,.155),(.62,.215,.14),(.76,.18,.12),(.85,.11,.075),(.88,.02,.015));R=R if b.lod<2 else(R[0],R[3],R[5]);v=[];l=[]
    for k,(z,w,d) in enumerate(R):
        for a in range(n+1):
            t=2*PI*a/n;c,q=math.cos(t),math.sin(t);e=lambda u:math.copysign(abs(u)**.62,u);h=1+.055*nn(c*1.7,q*1.7,z*3.1);v.append((w*e(c)*h+.02*z,d*e(q)*(h if q>-.3 else 1),z+.05*c*(k>3)));l.append((z*.75+1,.02+.46*(1-abs(1-2*a/n))))
    m=n+1;f=[[k*m+a,k*m+a+1,(k+1)*m+a+1,(k+1)*m+a] for k in range(len(R)-1) for a in range(n)];b.netz(v,f,[[l[q] for q in g] for g in f],'felsmoos',(.95,.95,.92))
    b.stein((0,0,-.02),(.66,.50,.16),rund=.3,n=3,moos=.9,beule=.12)
    b.stein((.33,-.12,.02),(.20,.17,.14),rund=.3,n=2,moos=.8,ab=2);b.kasten_koll((0,0,.3),(.46,.32,1.1))
@teil('lattenrost',(2,1.3,.14),dict(balken=2,bretter=3),'Lattenrost für nasse Wege, 2 m lang, 1,3 m breit; Lauffläche bei z=0,10')
def _(b):
    for y in(-.42,.42):b.balken((0,y,-.03),(2,y,-.03),.12,.17,'balken%d'%b.r.randrange(4),n=4,krumm=.01)
    n=11 if b.lod<2 else 6;w=2/n
    for i in range(n):q=b.U(-.03,.03);b.balken((w*(i+.5),-.63+q,.075),(w*(i+.5)+b.U(-.02,.02),.63+q,.075),w-b.U(.018,.045),.05,'moos',n=2 if b.lod else 4,krumm=.006)
    b.kasten_koll((1,0,.0),(2,1.26,.20))
def beet(b,arten,hoehe,gross):
    for y in(-.42,.42):b.balken((-.85,y,.10),(.85,y,.10),.055,.30,'moos',n=4,krumm=.008)
    for x in(-.82,.82):b.balken((x,-.40,.10),(x,.40,.10),.055,.29,'brett1',n=2,krumm=0)
    for x in(-.84,.84):
        for y in(-.41,.41):b.balken((x,y,-.35),(x,y,.33),.075,.075,'balken1',oben=(0,-1,0),n=1,krumm=0)
    b.feld((-.80,-.40,.17),X,Y,1.60,.80,'lehm',teil=.14 if b.lod==0 else .4,beule=.025,mass=1.2,ton=(.40,.30,.22))
    reihe=(6,5,3)[b.lod]
    for j in range(3):
        for i in range(reihe):
            x=-.66+1.32*(i+.5*(j%2)*.8)/(reihe-.6);y=-.27+.27*j
            for k in range((5,3,2)[b.lod]):KL.blatt(b,(x+b.U(-.05,.05),y+b.U(-.05,.05),.17),b.U(0,6.28),arten[(i+j*2+k)%len(arten)],gross*b.U(.8,1.15)*(1,1.15,1.4)[b.lod],b.U(.8,1.05))
    b.kasten_koll((0,0,.12),(1.75,.90,.42))
@teil('pflanzbeet_kraut',(1.8,.95,.6),dict(bretter=2,balken=1),'Beet mit Kraut und Gemüse')
def _(b):beet(b,(0,2,1,12,3,0,1),.4,.36)
@teil('pflanzbeet_blumen',(1.8,.95,.7),dict(bretter=2,balken=1),'Beet mit Blumen')
def _(b):beet(b,(4,9,13,0,8,12,5),.45,.38)
# ---------------------------------------------------------------- Tore mit Dach: zusammengesetzt wie Häuser, Ursprung am linken Ende auf dem Gelände
TOR=.55 # der Torbogen rechnet mit Gelände bei -0,55
def strecken(h):
    """Zieht das 4 m lange Tor auf TL. Längs laufende Teile werden gestreckt, Pfosten, Steine, Giebel und Laternen nur versetzt."""
    k=TL/4;fest=('sockel_knoten','pfosten_stein','th_pfosten','laterne','ort_pal_')
    h.l=[(q[0],q[1]*k,*q[2:6],q[6]*(1 if abs(round(q[4]))%180==90 or q[0].startswith(fest) or 'ortgang' in q[0] or 'first_ende' in q[0] else k)) for q in h.l]
def torhaus(h):
    h.durchhang=.5;zusatz()
    for f in('fachwerk_kreuz','fachwerk_fenster','fachwerk_a','pfosten_holz','fenster'):
        if 'th_'+f not in bauen._c:masse(f,'th_'+f,1,1,.8)
    for x in(0,4):
        for y in(0,2):h.setze('sockel_knoten',x,y,TOR);h.setze('sockel_knoten',x,y,-.10);h.setze('pfosten_stein',x,y,TOR)
    for z in(TOR,-.10):h.setze('sockel_feld',0,2,z,-90);h.setze('sockel_feld',4,0,z,90)
    h.wand((0,0),4,2,TOR,'links',['stein_voll']);h.wand((0,0),4,2,TOR,'rechts',['stein_voll_b']);h.setze('torbogen',0,0,TOR);h.setze('torbogen',4,2,TOR,180)
    z=TOR+3;h.boden((0,0),4,2,z,'boden_dielen')
    for x in(0,2,4):
        for y in(0,2):h.setze('th_pfosten_holz',x,y,z)
    for wer,fe in(('vorn',['fenster','fenster']),('hinten',['kreuz','kreuz']),('links',['a']),('rechts',['a'])):
        for i,f in enumerate(fe):
            x,y,d=h.auf((0,0),4,2,wer,i*2);h.setze('th_fachwerk_'+f,x,y,z,d)
            if f=='fenster':x,y,d=h.auf((0,0),4,2,wer,i*2+1);h.setze('th_fenster',x,y,z+.84,d)
    s=Haus('dach');s.dach((0,0),4,2,0,'schiefer',giebel='fachwerk');s.licht=[];s.l=[(q[0],q[1],q[2],z+2.4+q[3],*q[4:]) for q in s.l];h.rein(s,0,0,0)
    for x in(0,4):h.setze('laterne',x,-.19,2.75);h.lampe(x*TL/4,-.6,2.6,.7)
    h.lampe(TL/2,1,5.0,.6);strecken(h)
def palisadentor(h):
    h.durchhang=.4;zusatz();h.setze('ort_pal_tragwerk',0,0,0);h.setze('torbogen',0,0,TOR);a=flach('schindel',.62)
    s=Haus('dach');s.dach((0,0),4,2,0,a,giebel=None);s.licht=[];s.l=[(q[0],q[1],q[2],3.60+q[3]*.62,*q[4:]) for q in s.l];h.rein(s,0,-1,0)
    strecken(h);h.setze('laterne',.13,-.17,2.35);h.lampe(.13,-.6,2.25,.7)
TORE=dict(ort_pal_tor=(palisadentor,'Holztor der Palisade unter kleinem Schindeldach'),ort_mauer_tor=(torhaus,'Torhaus der Bruchsteinmauer: Durchfahrt, Wachstube aus Fachwerk, Schieferdach, zwei Laternen'))
def tore_melden():
    for n,(f,t) in TORE.items():haus(n,t)(lambda h,f=f:(setattr(h,'hub',HUB),f(h)))
def tore_bauen(namen=()):
    global VERSATZ
    tore_melden();OH.VERSATZ[:]=(0,0,-HUB)
    for n in namen or TORE:
        H.FRISCH=False;H.baue(n);p=f'{ARBEIT}/haus-{n}.json';J=json.load(open(p,encoding='utf-8'));v=lambda o:[round(o[0],3),round(o[1]-HUB,3),round(o[2],3)]
        for k in('min','max'):J['grenzen'][k]=v(J['grenzen'][k])
        for k in('licht','fenster','tueren','bauplan'):
            for q in J.get(k,()):q['ort']=v(q['ort'])
        J['koll']=OH._koll(J['koll']);J['hub']=0.;J['ursprung']='linkes Ende auf dem Gelände';json.dump(J,open(p,'w',encoding='utf-8'),ensure_ascii=False);print('TOR',n,J['dreiecke'],J['grenzen'],flush=True)
# Angeln hinter den Pfosten: offen bleiben 3,8 m frei, abgestimmt mit handel-wege und Koordination
FLUEGEL=dict(ort_flecht_tor=('ort_flecht_fluegel',.205,TL-.205,.19),ort_pal_tor=('ort_pal_fluegel',.235,TL-.235,.20),ort_mauer_tor=('ort_mauer_fluegel',.235,TL-.235,.17))
def gelaende(x,y):return .32*math.sin(x*.21+1.1)+.14*math.sin(x*.47+y*.2)
def netz0(n):
    if n in TORE:d=np.load(f'{ARBEIT}/ganz-{n}.npz');return Netz(d['co0']-np.array([0,0,HUB],np.float32),*(d[k+'0'] for k in KEYS[1:]))
    return hol_teil(n)[0][0]
def ziehen(art,y0,auf=float(os.environ.get('AUF','90')),g=gelaende):
    """Ein Stück Umfriedung: Ende, Felder, Knick, Felder, Tor, Felder, Ecke, zwei Felder nach hinten."""
    from bild import lampe
    def setz(n,x,y,d,sp=False,z=None):
        o=objekt(netz0(n),n);o.matrix_world=Matrix.Translation((x,y,g(x,y) if z is None else z))@Matrix.Rotation(math.radians(d),4,'Z')@Matrix.Diagonal((-1 if sp else 1,1,1,1));return o
    def lauf(x,y,d,k):
        for _ in range(k):a=math.radians(d);m=g(x+math.cos(a),y+math.sin(a));setz(f'ort_{art}_feld',x,y,d,z=m);x+=2*math.cos(a);y+=2*math.sin(a)
        return x,y
    x,y=0.,y0;setz(f'ort_{art}_ende',x,y,180);x,y=lauf(x,y,0,3);setz(f'ort_{art}_ecke',x,y,0);x,y=lauf(x,y,-12,2)
    t=f'ort_{art}_tor';z=min(g(x,y),g(x+TL,y));setz(t,x,y,0,z=z);n,a,b,q=FLUEGEL[t];setz(n,x+a,y+q,auf,z=z+.03);setz(n,x+b,y+q,-auf,True,z=z+.03)
    if t in TORE:
        for l in json.load(open(f'{ARBEIT}/haus-{t}.json',encoding='utf-8'))['licht']:lampe((x+l['ort'][0],y+l['ort'][2],z+l['ort'][1]),26*l['staerke'],(1,.56,.24),.06)
    tor=(x,y,z);x+=TL
    x,y=lauf(x,y,12,3);setz(f'ort_{art}_ecke'+('_licht' if art=='mauer' else ''),x,y,0)
    if art=='mauer':lampe((x,y,g(x,y)+3.32),12,(1,.56,.24),.05)
    x,y=lauf(x,y,82,3);setz(f'ort_{art}_ecke',x,y,0);return tor
KLEIN=('ortsschild','ortsbank','wegstein','lattenrost','pflanzbeet_kraut','pflanzbeet_blumen')
def haus_hin(m,x,y,d,g):
    from bild import lampe
    H.fertigen(m);a=np.load(f'{ARBEIT}/ganz-{m}.npz');o=objekt(Netz(*(a[q+'0'] for q in KEYS)),m);M=Matrix.Translation((x,y,g(x,y)))@Matrix.Rotation(math.radians(d),4,'Z')@Matrix.Translation((-2,-2,.0));o.matrix_world=M
    for n,p in(('stufen_stein',(1,0,HUB)),('tuer_bohlen',(1.49,0,HUB))):q=objekt(hol_teil(n)[0][0],n);q.matrix_world=M@Matrix.Translation(p)
    for l in json.load(open(f'{ARBEIT}/haus-{m}.json',encoding='utf-8'))['licht']:lampe(tuple(M@Vector((l['ort'][0]+2,l['ort'][2]+2,l['ort'][1]+HUB))),26*l['staerke'],(1,.56,.24),.06)
def um_bild(wer,k=0):
    from bild import szene,bild
    tore_melden();Q=float(os.environ.get('GUETE','.5'));bpy.ops.wm.read_factory_settings(use_empty=True)
    if wer=='klein':
        szene(grasn=0,z0=0,sonne=(-38,30))
        for i,n in enumerate(KLEIN):o=objekt(hol_teil(n)[0][0],n);o.location=((-.2 if i else 0)+i*2.45-(1 if n=='lattenrost' else 0),0,0);o.rotation_euler=(0,0,math.radians((0,-12,-15,-35,-14,-14)[i]))
        bild(f'{ARBEIT}/umfriedung-klein.jpg',(6,-13,3.6),(6.1,0,.85),30,(int(2200*(Q+1)/2),int(620*(Q+1)/2)),max(16,int(40*Q)));return
    import bild as BI # gilt bis zum Ende des Laufs: „klein“ deshalb einzeln rendern
    BI.boden=lambda x,y,z0=0:gelaende(x,y)+.03*nn(x*.7,y*.7)
    weg=lambda x,y:abs(x-12.3-.10*y)<1.7+.3*nn(x,y*.6)
    szene(lambda x,y:weg(x,y) or abs(y)<.5 or y>4 and abs(x-6)<4,grasn=9000,z0=0,sonne=(-38,17));tor=ziehen(wer,0.);x,y,z=tor;st=dict(flecht=1,pal=2,mauer=3)[wer]
    def d_(n,x,y,w,t=0.):o=objekt(hol_teil(n)[0][0],n);o.location=(x,y,gelaende(x,y)-t);o.rotation_euler=(0,0,math.radians(w))
    d_('ortsschild',x-.75,y-5.2,32);d_('wegstein',x+5.4,y-1.6,-14);d_('ortsbank',x+7.2,4.2,-6);d_('pflanzbeet_blumen',x+8.6,6.4,5)
    for i in range(3):d_('lattenrost',x+1.9+.2*i,y-5.4+2*i-1,84,.06)
    haus_hin(f'ort_wohnhaus_{st}',7.,9.5,12,gelaende);haus_hin(f'ort_werkstatt_{st}',19.,11.,-16,gelaende)
    v,t,b=[((x+4.5,-18,3.4),(x+2.4,2,3.0),29),((x+11,-11,3.6),(x+1,1,1.8),30),((x+2.6,-7,1.7),(x+2.2,3,2.6),24),((x-2,-9,8.),(x+2,1,6.4),34)][k]
    bild(f'{ARBEIT}/umfriedung-{wer}{k}.jpg',v,t,b,(int(1700*(Q+1)/2),int(960*(Q+1)/2)),max(16,int(40*Q)))
def ausgeben():
    """Netze aller Stücke nach Haeuser/ortshaus-umfriedung, dazu die Liste mit Maßen, Kollision, Licht und Torflügeln."""
    tore_melden();o=ZIEL+'/Haeuser/';os.makedirs(o+'ortshaus-umfriedung',exist_ok=True);A={}
    for n in UM:
        if n=='ort_pal_tragwerk':continue
        st,ko=hol_teil(n)[:2];c=st[0].co
        for N,e in zip(st,('nah','mitte','weit')):OH._netz(f'{o}ortshaus-umfriedung/{n}-{e}.netz.bytes',N)
        A[n]=dict(text=(UM.get(n) or T.TEILE.get(n) or {}).get('text',''),dreiecke=[len(N.tri) for N in st],min=[round(float(q),3) for q in c.min(0)],max=[round(float(q),3) for q in c.max(0)],koll=ko)
    A['ort_mauer_ecke_licht']['licht']=[dict(ort=[0,0,3.29],staerke=.6)];A['ortsschild']['schrift']=dict(ort=[0,-.045,1.67],breite=1.28,hoehe=.36,auch_hinten=True);A['wegstein']['zeichen']=dict(ort=[.01,-.17,.50],breite=.26,hoehe=.26)
    for n in TORE:J=json.load(open(f'{ARBEIT}/haus-{n}.json',encoding='utf-8'));A[n]=dict(text=TORE[n][1],achsen='grenzen und licht in Unity-Achsen, koll in Bauachsen',**{k:J[k] for k in('grenzen','dreiecke','koll','licht','fenster')})
    F={t:[dict(netz=n,ort=[a,q,.03]),dict(netz=n,ort=[b,q,.03],gespiegelt=True)] for t,(n,a,b,q) in FLUEGEL.items()}
    json.dump(dict(achsen='x entlang des Stücks, y nach innen, z nach oben; Ursprung links auf dem Gelände (Bauachsen). In Unity: x, z, y.',laenge=2.,tor_laenge=TL,durchfahrt=dict(breite=3.8,hoehe_mitte=3.1,hoehe_gespann=2.84,offen_grad=90),stufen=[{'feld':f'ort_{a}_feld','ecke':f'ort_{a}_ecke','ende':f'ort_{a}_ende','tor':f'ort_{a}_tor'} for a in('flecht','pal','mauer')],teile=A,tore=F),open(o+'ortshaus-umfriedung.json','w',encoding='utf-8'),ensure_ascii=False,indent=1);print('BILD Netze',len(A),flush=True)
def durchfahrt():
    """Kleinste freie Weite des offenen Tors je Höhe, aus dem Nahnetz samt Flügeln bei 90 Grad."""
    tore_melden()
    for t,(n,a,b,q) in FLUEGEL.items():
        def pk(N):return N.co[N.tri].reshape(-1,3,3)
        L=[pk(netz0(t))];f=pk(hol_teil(n)[0][0])
        for x,s in((a,1),(b,-1)):L.append(np.stack([x-s*f[...,1],q+f[...,0],f[...,2]+.03],-1)) # 90 Grad nach innen
        P=np.concatenate(L);w=np.random.default_rng(1).dirichlet((1,1,1),60);Q=np.einsum('kj,tjc->ktc',w,P).reshape(-1,3);Q=np.concatenate([Q,P.reshape(-1,3)]);r=[]
        for z0,z1 in((.05,1),(1,2),(2,2.3),(2.3,2.5),(2.5,2.8),(2.8,3.0),(3.0,3.2)):
            m=Q[(Q[:,2]>z0)&(Q[:,2]<z1)];l=m[m[:,0]<TL/2,0];h=m[m[:,0]>=TL/2,0];r.append(f'{z0}-{z1}: {(h.min() if len(h) else 9)-(l.max() if len(l) else -9):.2f}')
        g=[u for l_ in (.6,1.05,1.7) for u in [round(float(min([*Q[(abs(Q[:,0]-TL/2)<l_)&(Q[:,2]>.05),2],9])),2)]];print('BILD',t,'Weite',r,'freie Höhe bei halber Breite .6/1.05/1.7',g,flush=True)
        K_=json.load(open(f'{ARBEIT}/haus-{t}.json',encoding='utf-8'))['koll'] if t in TORE else hol_teil(t)[1]
        print('BILD   Kollision im Weg (3,7 x 2,1 m):',[k for k in K_ if abs(k['mitte'][0]-TL/2)<1.85+k['mass'][1 if round(k.get('dreh',0))%180==90 else 0]/2 and k['mitte'][2]-k['mass'][2]/2<2.1 and k['mitte'][2]+k['mass'][2]/2>.06],flush=True)
def stufen_bild():
    """Nah, mitte, weit nebeneinander, je Art ein Feld samt Ecke."""
    from bild import szene,bild
    bpy.ops.wm.read_factory_settings(use_empty=True);szene(grasn=0,z0=0,sonne=(-38,22));y=0
    for j,a in enumerate(('flecht','pal','mauer')):
        for l in range(3):
            for n,x in((f'ort_{a}_ecke',0),(f'ort_{a}_feld',0),(f'ort_{a}_feld',2),(f'ort_{a}_ende',4)):o=objekt(hol_teil(n)[0][l],n);o.location=(l*6.2+x,j*5,j*1.6)
    bild(f'{ARBEIT}/umfriedung-stufen.jpg',(9,-16,5.2),(9,3,2.2),30,(1500,800),16)
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [];bpy.ops.wm.read_factory_settings(use_empty=True)
    if a[:1]==['teile']:T.baue([n for n in UM if not a[1:] or n in a[1:]],'Kleinteile',UM)
    else:
        vorbereiten()
        if a[:1]==['tore']:tore_bauen(a[1:])
        elif a[:1]==['ausgeben']:ausgeben()
        elif a[:1]==['stufen']:stufen_bild()
        elif a[:1]==['durchfahrt']:durchfahrt()
        elif a[:1]==['bild']:[um_bild(q.split(',')[0],int((q.split(',')+['0'])[1])) for q in a[1:]]
