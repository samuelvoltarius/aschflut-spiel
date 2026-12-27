"""Alle Bauteile des Baukastens. blender -b -P teile.py -- [Namen oder Anfang*] [--teil i/n]
Ursprung: Wandfelder am linken Knoten, x läuft nach rechts (von außen gesehen), außen ist -y, z=0 Oberkante Fußboden.
Dachfelder: Ursprung an der Unterkante auf der Wandachse, der First liegt in +y."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from baukasten import *
TEILE={}
def teil(name,gruppe,masse,stoffe,passt='',text='',**k):
    def d(f):TEILE[name]=dict(f=f,gruppe=gruppe,masse=masse,baustoffe=stoffe,text=text,passt=passt,**k);return f
    return d
A,E=K,G-K          # lichte Kanten des Wandfelds
# ================================================================ Pfosten und Wände
def pfosten(b,h=S):
    b.balken((0,0,0),(0,0,h),.30,.30,oben=(0,-1,0),n=7,krumm=.0,fase=.09,enden=(0,1));b.kasten_koll((0,0,h/2),(.3,.3,h))
@teil('pfosten_holz','knoten',(.3,.3,3),dict(balken=2))
def _(b):pfosten(b)
@teil('pfosten_halb','knoten',(.3,.3,1.5),dict(balken=1),text='halbe Höhe, für Unterbauten')
def _(b):pfosten(b,1.5)
@teil('pfosten_stein','knoten',(.42,.42,3),dict(stein=6,lehm=1),text='Eckquader, wechselnd verzahnt')
def _(b):
    z=0;i=0
    if b.lod==2:steinkiste(b,.40,0,S);return
    b.balken((0,0,0),(0,0,S),.318,.318,'lehm',oben=(0,-1,0),n=1,krumm=0,enden=(0,1),fase=0,ton=1.22)
    while z<S-.05:
        h=b.U(.17,.33);h=S-z if S-z-h<.15 else h;l=i%2;b.stein((-.02 if l else 0,0 if l else -.02,z+h/2),(.355+.03*l+b.U(-.012,.012),.385-.03*l+b.U(-.012,.012),h-b.U(.004,.022)),rund=b.U(.10,.20),n=4,moos=.25 if z<.8 else .0,beule=.13);z+=h;i+=1
    b.kasten_koll((0,0,S/2),(.36,.36,S))
def rahmen(b,x1=E,oeff=None,schwelle=True):
    """Schwelle, Rähm; oeff=(x0,x1,z0,z1) mit Ständern und Riegeln."""
    T=.012
    if schwelle:b.balken((A-T,0,.11),(x1+T,0,.11),.24,.22,krumm=.008,enden=(0,0),n=5)
    else:
        b.balken((A-T,0,.11),(oeff[0]-.0,0,.11),.24,.22,krumm=.0,enden=(0,0),n=2);b.balken((oeff[1],0,.11),(x1+T,0,.11),.24,.22,krumm=.0,enden=(0,0),n=2)
    b.balken((A-T,0,S-.11),(x1+T,0,S-.11),.24,.22,krumm=.008,enden=(0,0),n=5)
def putzflaechen(b,x0,x1,z0,z1,oeff=None,innen=True):
    """Gefache beidseitig. Mit Öffnung: vier Streifen darum."""
    st=[(x0,x1,z0,z1)] if not oeff else [q for q in((x0,oeff[0],z0,z1),(oeff[1],x1,z0,z1),(oeff[0],oeff[1],z0,oeff[2]),(oeff[0],oeff[1],oeff[3],z1)) if q[1]-q[0]>.02 and q[3]-q[2]>.02]
    for a,c,u,o in st:
        m=max(1.,(o-u)/1.06);b.feld((a,-.078,u),X,O,c-a,o-u,mass=m);b.feld((c,.078,u),-X,O,c-a,o-u,mass=m)
def ständer(b,x,z0,z1,br=.17):b.balken((x,0,z0-.01),(x,0,z1+.01),br,.215,oben=(0,-1,0),krumm=.012,n=5,enden=(0,0))
def riegel(b,x0,x1,z,h=.16):b.balken((x0-.01,0,z),(x1+.01,0,z),.205,h,krumm=.012,n=4,enden=(0,0))
def strebe(b,p,q,br=.16,bauch=.06,tiefe=.195):
    """Gebogene Strebe zwischen zwei Punkten (x,z)."""
    p,q=Vector((p[0],0,p[1])),Vector((q[0],0,q[1]));d=(q-p);n=Vector((-d.z,0,d.x)).normalized();b.bogen([p+d*(i/9)+n*bauch*math.sin(PI*i/9) for i in range(10)],br,tiefe,oben=(0,-1,0))
FEST=lambda b,x0=A,x1=E,z0=0,z1=S,t=.24:b.kasten_koll(((x0+x1)/2,0,(z0+z1)/2),(x1-x0,t,z1-z0))
def um_oeff(b,o,t=.24,x1=E):
    FEST(b,A,o[0],t=t);FEST(b,o[1],x1,t=t);FEST(b,o[0],o[1],o[3],S,t)
    if o[2]>.1:FEST(b,o[0],o[1],0,o[2],t)
HF=dict(balken=3,lehm=3,stroh=1)
@teil('fachwerk_a','wandfeld',(2,.24,3),HF,text='Strebe steigt nach rechts')
def fach_a(b):
    rahmen(b);riegel(b,A,E,1.18);ständer(b,1.,1.26,2.78);strebe(b,(.24,.24),(1.72,1.10));putzflaechen(b,A,E,.2,1.12);putzflaechen(b,A,E,1.24,2.8);FEST(b)
@teil('fachwerk_b','wandfeld',(2,.24,3),HF,text='Strebe steigt nach links')
def _(b):
    rahmen(b);riegel(b,A,E,1.18);ständer(b,1.,1.26,2.78);strebe(b,(1.76,.24),(.28,1.10),bauch=-.06);putzflaechen(b,A,E,.2,1.12);putzflaechen(b,A,E,1.24,2.8);FEST(b)
@teil('fachwerk_mann','wandfeld',(2,.24,3),dict(balken=4,lehm=3,stroh=1),text='Ständer mit zwei Fußstreben und Kopfhölzern')
def _(b):
    rahmen(b);ständer(b,1.,.22,2.78,.20);strebe(b,(.26,.24),(.92,1.72),bauch=.09);strebe(b,(1.74,.24),(1.08,1.72),bauch=-.09);strebe(b,(.93,2.18),(.52,2.76),.13,.03);strebe(b,(1.07,2.18),(1.48,2.76),.13,-.03)
    putzflaechen(b,A,1.,.2,1.5);putzflaechen(b,1.,E,.2,1.5);putzflaechen(b,A,1.,1.5,2.8);putzflaechen(b,1.,E,1.5,2.8);FEST(b)
@teil('fachwerk_kreuz','wandfeld',(2,.24,3),dict(balken=4,lehm=3,stroh=1),text='Brüstung mit Andreaskreuz')
def _(b):
    rahmen(b);riegel(b,A,E,1.02);riegel(b,A,E,2.0)
    for m in(.575,1.425):strebe(b,(m-.36,.25),(m+.36,.92),.13,.03);strebe(b,(m+.36,.25),(m-.36,.92),.13,-.03,.185)
    ständer(b,1.,.22,.95,.15);ständer(b,1.,2.06,2.78,.15);ständer(b,1.,1.08,1.94,.15);putzflaechen(b,A,E,.2,.98);putzflaechen(b,A,E,1.08,1.95);putzflaechen(b,A,E,2.05,2.8);FEST(b)
@teil('fachwerk_halb','wandfeld_halb',(1,.24,3),dict(balken=2,lehm=2),text='1 m breit')
def _(b):
    q=1-K;rahmen(b,q);riegel(b,A,q,1.18);strebe(b,(.22,.24),(.78,1.10),.14,.03);putzflaechen(b,A,q,.2,1.12);putzflaechen(b,A,q,1.24,2.8);FEST(b,A,q)
FO=(.55,1.45,1.05,2.25);TO=(.45,1.55,0,2.2);TOR=(.25,1.75,0,2.5)
def fenster_fach(b):
    rahmen(b);riegel(b,A,E,FO[2]-.08);riegel(b,A,E,FO[3]+.08)
    for x in(FO[0]-.085,FO[1]+.085):ständer(b,x,.22,2.78)
    for m,s in((.98,1),):strebe(b,(FO[0]+.04,.25),(FO[1]-.04,.90),.13,.03);strebe(b,(FO[1]-.04,.25),(FO[0]+.04,.90),.13,-.03,.185)
    putzflaechen(b,A,E,.2,2.8,FO);laibung(b,FO,.11);um_oeff(b,FO)
def anschlag(b,o,y=-.078):
    """Anschlagleisten: die Tür schlägt von innen dagegen, kein Licht am Rand. Sie öffnet nach innen."""
    for x in(o[0]+.05,o[1]-.05):b.balken((x,y,.03),(x,y,o[3]-.02),.07,.035,'balken',oben=(0,-1,0),n=1,krumm=0,enden=(0,0))
    b.balken((o[0]+.02,y,o[3]-.065),(o[1]-.02,y,o[3]-.065),.035,.08,'balken',n=1,krumm=0,enden=(0,0))
def laibung(b,o,t,stoff='brett',zu=True):
    if o[2]<.1:anschlag(b,o)
    """Futterbretter der Öffnung, schließen gegen Licht."""
    d=.03
    for x,s in((o[0],1),(o[1],-1)):b.balken((x+s*d/2,0,o[2]),(x+s*d/2,0,o[3]),2*t,d,stoff,oben=(1,0,0),n=1,krumm=0,enden=(0,0),fase=0)
    b.balken((o[0],0,o[3]-d/2),(o[1],0,o[3]-d/2),2*t,d,stoff,n=1,krumm=0,enden=(0,0),fase=0)
    if o[2]>.1:b.balken((o[0],0,o[2]+d/2),(o[1],0,o[2]+d/2),2*t,d,stoff,n=1,krumm=0,enden=(0,0),fase=0)
@teil('fachwerk_fenster','wandfeld',(2,.24,3),dict(balken=5,lehm=2),text='Öffnung 0,90 × 1,20 m, Brüstung 1,05 m',oeffnung=FO)
def _(b):fenster_fach(b)
@teil('fachwerk_tuer','wandfeld',(2,.24,3),dict(balken=5,lehm=2),text='Öffnung 1,10 × 2,20 m',oeffnung=TO)
def _(b):
    rahmen(b,oeff=TO,schwelle=False);riegel(b,A,E,TO[3]+.08)
    for x in(TO[0]-.085,TO[1]+.085):ständer(b,x,.0,2.78)
    ständer(b,1.,TO[3]+.16,2.78,.14);putzflaechen(b,A,E,.2,2.8,TO);laibung(b,TO,.11);b.balken((TO[0],0,.02),(TO[1],0,.02),.26,.05,'diele',n=2,krumm=0,enden=(0,0));um_oeff(b,TO)
# ---- Bohlen
def bohlen(b,x0,x1,z0,z1,oeff=None):
    z=z0;n=max(1,round((z1-z0)/.245));h=(z1-z0)/n
    for i in range(n):
        st=[(x0,x1)];m=z+h/2
        if oeff and m>oeff[2] and m<oeff[3]:st=[(x0,oeff[0]),(oeff[1],x1)]
        for a,c in st:
            if i and b.lod==0 and c-a>.03:b.balken((a-.01,0,z),(c+.01,0,z),.03,.07,'balken',n=1,krumm=0,rauh=0,fase=0,enden=(0,0)) # Feder in der Fuge
            if c-a>.03:b.balken((a-.01,b.U(-.008,.008),m),(c+.01,b.U(-.008,.008),m),.13,h*1.0,'balken',n=5,krumm=.012,enden=(0,0),fase=.16,rauh=.06)
        z+=h
@teil('bohlen_voll','wandfeld',(2,.24,3),dict(balken=6),text='liegende Bohlen in Nut')
def _(b):rahmen(b);bohlen(b,A,E,.215,2.785);FEST(b)
@teil('bohlen_halb','wandfeld_halb',(1,.24,3),dict(balken=3),text='1 m breit')
def _(b):rahmen(b,1-K);bohlen(b,A,1-K,.215,2.785);FEST(b,A,1-K)
@teil('bohlen_fenster','wandfeld',(2,.24,3),dict(balken=6),oeffnung=FO)
def _(b):
    rahmen(b);h=(2.785-.215)/10
    for x in(FO[0]-.075,FO[1]+.075):ständer(b,x,.22,2.78,.15)
    riegel(b,FO[0],FO[1],FO[2]-.06,.12);riegel(b,FO[0],FO[1],FO[3]+.06,.12);bohlen(b,A,FO[0]-.14,.215,2.785);bohlen(b,FO[1]+.14,E,.215,2.785);bohlen(b,FO[0],FO[1],.215,FO[2]-.11);bohlen(b,FO[0],FO[1],FO[3]+.11,2.785);laibung(b,FO,.11);um_oeff(b,FO)
@teil('bohlen_tuer','wandfeld',(2,.24,3),dict(balken=6),oeffnung=TO)
def _(b):
    rahmen(b,oeff=TO,schwelle=False)
    for x in(TO[0]-.085,TO[1]+.085):ständer(b,x,0,2.78)
    riegel(b,TO[0],TO[1],TO[3]+.07,.14);bohlen(b,A,TO[0]-.16,.215,2.785);bohlen(b,TO[1]+.16,E,.215,2.785);bohlen(b,TO[0],TO[1],TO[3]+.13,2.785);laibung(b,TO,.11);b.balken((TO[0],0,.02),(TO[1],0,.02),.26,.05,'diele',n=2,krumm=0,enden=(0,0));um_oeff(b,TO)
@teil('bohlen_tor','wandfeld',(2,.24,3),dict(balken=5,eisen=1),text='Toröffnung 1,50 × 2,50 m',oeffnung=TOR)
def _(b):
    rahmen(b,oeff=TOR,schwelle=False);riegel(b,A,E,TOR[3]+.09,.18);bohlen(b,A,E,TOR[3]+.17,2.785)
    for x in(A+.05,E-.05):b.balken((x,0,0),(x,0,2.6),.115,.23,oben=(0,-1,0),n=4,krumm=.0,enden=(0,0))
    for s in(-1,1):strebe(b,(1+s*.72,2.08),(1+s*.34,2.48),.12,-s*.03)
    um_oeff(b,TOR)
# ---- Bruchstein
MOERTEL=(1.22,1.24,1.26)
def mauer(b,x0,x1,z0,z1,oeff=None,y=-.15,hinten=False,moos=0,g=1.,sg=-1):
    """Steinverband vor einer Mörtelfläche. Lagen mit springenden Höhen, Zwickel in den Fugen."""
    z=z0;st=[(x0,x1,z0,z1)] if not oeff else [q for q in((x0,oeff[0],z0,z1),(oeff[1],x1,z0,z1),(oeff[0],oeff[1],z0,oeff[2]),(oeff[0],oeff[1],oeff[3],z1)) if q[1]-q[0]>.02 and q[3]-q[2]>.02]
    for a,c,u,o in st:
        if b.lod<2:b.feld((a,y-.004*-sg,u),X,O,c-a,o-u,'lehm',teil=.16,beule=.016,mass=max(1,(o-u)/.07),ton=MOERTEL) if sg<0 else b.feld((c,y+.004,u),-X,O,c-a,o-u,'lehm',teil=.16,beule=.016,mass=max(1,(o-u)/.07),ton=MOERTEL)
        else:
            v=[(a,y-.01,u),(c,y-.01,u),(c,y-.01,o),(a,y-.01,o)];k=lambda x,z:(x/8/4,1-z/1.5 if z<=1.5 else z/1.5-1)
            if o>1.5 and u<1.5:
                for u2,o2 in((u,1.5),(1.5,o)):b.netz([(a,y-.01,u2),(c,y-.01,u2),(c,y-.01,o2),(a,y-.01,o2)],[[0,1,2,3]],[[(a/32,1-u2/1.5 if o2<=1.5 else u2/1.5-1),(c/32,1-u2/1.5 if o2<=1.5 else u2/1.5-1),(c/32,1-o2/1.5 if o2<=1.5 else o2/1.5-1),(a/32,1-o2/1.5 if o2<=1.5 else o2/1.5-1)]],'mauerfern')
            else:b.netz(v,[[0,1,2,3]],[[(x/32,abs(1-abs(zz)/1.5) if zz<=1.5 else zz/1.5-1) for x,_,zz in v]],'mauerfern')
    if b.lod==2:return
    lagen=[]
    while z<z1-.02:
        h=b.U(.15,.30)*g;h=z1-z if z1-z-h<.12 else h
        if oeff:
            for kante in(oeff[2],oeff[3]):
                if kante-.12<z+h<kante+.12 and kante-z>.1:h=kante-z
        lagen.append((z,h));z+=h
    for z,h in lagen:
        iv=[(x0,x1)];m=z+h/2
        if oeff and oeff[2]<m<oeff[3]:iv=[(x0,oeff[0]),(oeff[1],x1)]
        for a,c in iv:
            if c-a<.05:continue
            p=a
            while p<c-.01:
                w=min(b.U(.20,.52)*g,.48);w=c-p if c-p-w<.13 else w
                if w>.49:w/=2
                f=b.U(.006,.034);t=b.U(.10,.13);teil2=h>.24 and w<.3 and b.r.random()<.35;zz=[(z,h)] if not teil2 else [(z,h*.52),(z+h*.52,h*.48)]
                for u,hh in zz:
                    b.stein((p+w/2,y+sg*(b.U(-.004,.014))+-sg*(t/2-.03),u+hh/2),(w-f,t,hh-f),rund=b.U(.10,.24),n=3,moos=moos*(1.5 if m<.7 else .5),ohne=('+y',) if sg<0 else('-y',),beule=.13)
                p+=w
def innenputz(b,x0,x1,z0,z1,oeff=None):
    st=[(x0,x1,z0,z1)] if not oeff else [q for q in((x0,oeff[0],z0,z1),(oeff[1],x1,z0,z1),(oeff[0],oeff[1],z0,oeff[2]),(oeff[0],oeff[1],oeff[3],z1)) if q[1]-q[0]>.02 and q[3]-q[2]>.02]
    for a,c,u,o in st:
        n=max(1,round((o-u)/1.5))
        for i in range(n):b.feld((c,.15,u+(o-u)*i/n),-X,O,c-a,(o-u)/n,teil=.17,beule=.016,mass=max(1.,(o-u)/n/1.06))
HS=dict(stein=10,lehm=3)
def steinwand(b,x1=E,oeff=None):
    mauer(b,A,x1,0,S,oeff,moos=.3);innenputz(b,A,x1,0,S,oeff);b.tafel([(A,-.13,S),(x1,-.13,S),(x1,.15,S),(A,.15,S)],'fels')
    if oeff:
        laibung(b,oeff,.15,'balken');b.balken((oeff[0]-.17,-.135,oeff[3]+.09),(oeff[1]+.17,-.135,oeff[3]+.09),.13,.20,krumm=.012,n=5);b.balken((oeff[0]-.15,.12,oeff[3]+.08),(oeff[1]+.15,.12,oeff[3]+.08),.09,.17,krumm=.008,n=3);um_oeff(b,oeff,.3,x1)
    else:FEST(b,A,x1,t=.3)
@teil('stein_voll','wandfeld',(2,.34,3),HS,text='außen Bruchstein, innen Kalkputz')
def _(b):steinwand(b)
@teil('stein_voll_b','wandfeld',(2,.34,3),HS)
def _(b):steinwand(b)
@teil('stein_halb','wandfeld_halb',(1,.34,3),dict(stein=5,lehm=2),text='1 m breit')
def _(b):steinwand(b,1-K)
@teil('stein_fenster','wandfeld',(2,.34,3),dict(stein=8,lehm=3,balken=1),oeffnung=FO)
def _(b):steinwand(b,E,FO);b.stein((1.,-.17,FO[2]-.055),(1.2,.20,.11),rund=.06,n=4,moos=0,beule=.05)
@teil('stein_tuer','wandfeld',(2,.34,3),dict(stein=8,lehm=3,balken=1),oeffnung=TO)
def _(b):steinwand(b,E,TO);b.balken((TO[0],0,.02),(TO[1],0,.02),.32,.05,'diele',n=2,krumm=0,enden=(0,0))
# ================================================================ Sockel
SH=.6
@teil('sockel_feld','sockelfeld',(2,.5,1),dict(stein=6),text='Oberkante z=0, Gelände bei z=-0,6, reicht bis z=-1')
def _(b):
    mauer(b,.25,1.75,-1.,0,y=-.235,moos=.9,g=1.25);b.feld((1.75,.2,-1),-X,O,1.5,1.,'lehm',teil=.6,beule=0,mass=14);b.tafel([(.25,-.23,-.004),(1.75,-.23,-.004),(1.75,.2,-.004),(.25,.2,-.004)],'fels');b.kasten_koll((1,-.02,-.5),(1.5,.46,1))
@teil('sockel_knoten','sockelknoten',(.52,.52,1),dict(stein=3),text='Eckstein unter jedem Pfosten')
def _(b):
    if b.lod==2:steinkiste(b,.51,-1,-.006);b.kasten_koll((0,0,-.5),(.5,.5,1));return
    b.balken((0,0,-1),(0,0,-.004),.46,.46,'lehm',oben=(0,-1,0),n=1,krumm=0,fase=0,enden=(0,1))
    for z,h in((-1,.34),(-.66,.30),(-.36,.352)):b.stein((0,0,z+h/2),(.51,.51,h),rund=.13,n=3,moos=.7,beule=.06)
    b.kasten_koll((0,0,-.5),(.5,.5,1))
@teil('stufen_stein','aussentreppe',(1.7,1.1,.6),dict(stein=4),text='drei Stufen vor der Tür, Oberkante z=0')
def _(b):
    for i in range(3):
        z=-.2*i;y=-.22-.17-.32*i;x=.15
        while x<1.84:w=min(b.U(.5,.8),1.85-x);w=1.85-x if 1.85-x-w<.3 else w;b.stein((x+w/2,y,z-.13),(w-.012,.36+.02*i,.27),rund=.07,n=3,moos=.5,beule=.045);x+=w
        b.kasten_koll((1,y,z-.3),(1.7,.36,.6))
# ================================================================ Böden, Treppe, Geländer
def dielen(b,x0,x1,y0,y1,stoff='diele',z=0,d=.04):
    y=y0;n=max(1,round((y1-y0)/.2))
    if b.lod==2:b.tafel([(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],'diele0');b.tafel([(x0,y1,z-d),(x1,y1,z-d),(x1,y0,z-d),(x0,y0,z-d)],'diele1');return
    ge=[b.U(.8,1.2) for _ in range(n)];su=sum(ge)
    for g in ge:w=(y1-y0)*g/su;b.balken((x0,y+w/2,z-d/2+b.U(-.002,.002)),(x1,y+w/2,z-d/2+b.U(-.002,.002)),w-.004,d,stoff,n=1,krumm=0,fase=.10,rauh=.0,enden=(1,1),ton=b.U(.93,1.05));y+=w
def lager(b,x0,x1,y0,y1,z=-.04):
    for x in(x0+.25,x0+.75,x0+1.25,x0+1.75):
        if x<x1:b.balken((x,y0,z-.08),(x,y1,z-.08),.12,.16,n=3,krumm=.008,enden=(0,0))
@teil('boden_dielen','boden',(2,2,.2),dict(bretter=5,balken=2),text='Oberkante z=0, Balkenlage darunter; liegt in der Wand auf')
def _(b):dielen(b,0,2,0,2);lager(b,0,2,0,2);b.kasten_koll((1,1,-.1),(2,2,.2))
@teil('boden_dielen_halb','boden',(2,1,.2),dict(bretter=3,balken=1))
def _(b):dielen(b,0,2,0,1);lager(b,0,2,0,1);b.kasten_koll((1,.5,-.1),(2,1,.2))
@teil('boden_stein','boden',(2,2,.1),dict(stein=5),text='Steinplatten im Erdgeschoss')
def _(b):
    b.feld((0,0,-.03),X,Y,2,2,'lehm',teil=.7,beule=0,mass=28);y=0
    if b.lod==2:b.tafel([(0,0,0),(2,0,0),(2,2,0),(0,2,0)],'fels')
    while y<1.99 and b.lod<2:
        h=b.U(.34,.5);h=2-y if 2-y-h<.28 else h;h=min(h,.49);x=0
        while x<1.99:w=b.U(.34,.49);w=2-x if 2-x-w<.28 else w;w=min(w,.6);b.stein((x+w/2,y+h/2,-.03+b.U(-.003,.003)),(w-.012,h-.012,.06),rund=.03,n=2,moos=0,ohne=('-z',),beule=.05,ton=b.U(.62,.86));x+=w
        y+=h
    b.kasten_koll((1,1,-.05),(2,2,.1))
@teil('boden_lehm','boden',(2,2,.1),dict(lehm=3),text='gestampfter Lehm')
def _(b):b.feld((0,0,0),X,Y,2,2,'putz',teil=.2,beule=.012,mass=1.9,ton=(.50,.40,.30));b.kasten_koll((1,1,-.05),(2,2,.1))
@teil('boden_loch','boden',(4,2,.2),dict(bretter=6,balken=4),text='Treppenloch 3,7 × 0,95 m vorn, mit Geländer hinten')
def _(b):
    dielen(b,0,2,1.05,2);dielen(b,2,4,1.05,2);dielen(b,0,.25,0,1.05);
    for x in(.25,.75,1.25,1.75,2.25,2.75,3.25,3.75):b.balken((x,1.05,-.12),(x,2,-.12),.12,.16,n=2,krumm=0,enden=(0,0))
    b.balken((0,1.0,-.10),(4,1.0,-.10),.12,.20,n=5,krumm=.0);b.balken((.25,0,-.10),(.25,1,-.10),.12,.20,n=2,krumm=0)
    for x in(.31,1.6,2.9):b.balken((x,1.03,0),(x,1.03,1.0),.09,.09,oben=(0,-1,0),n=2,krumm=0)
    b.balken((.26,1.03,1.02),(2.98,1.03,1.02),.09,.07,n=5,krumm=.012);b.balken((.3,1.03,.52),(2.9,1.03,.52),.05,.07,n=4,krumm=.012);b.kasten_koll((2,1.5,-.1),(4,1,.2));b.kasten_koll((.125,.5,-.1),(.25,1.05,.2));b.kasten_koll((1.6,1.03,.5),(2.7,.09,1))
@teil('treppe','treppe',(4,1,3),dict(bretter=6,balken=2),text='15 Steigungen zu 20 cm, steigt in +x von x=0,3 bis 3,85, Laufbreite 0,9 m')
def _(b):
    n=15;a=.24;x0=.32
    for y in(.06,.92):b.balken((x0-.12,y,.0),(x0+a*n-.02,y,S-.10),.06,.27,'balken',n=5,krumm=.0,enden=(1,1))
    for i in range(n-1):x=x0+a*i;b.balken((x+.13,.08,.2*(i+1)-.022),(x+.13,.90,.2*(i+1)-.022),.27,.044,'diele',n=2,krumm=0)
    for i in(0,7,14):x=x0+a*i;b.balken((x,.92,.2*i+.05),(x,.92,.2*i+1.05),.08,.08,oben=(0,-1,0),n=2,krumm=0)
    b.balken((x0-.1,.92,.97),(x0+a*14+.1,.92,3.88),.075,.065,n=5,krumm=.0)
    b.kasten_koll((x0+a*7.5-.05,.49,1.42),(4.5,.9,.12),0,'rampe');b.koll[-1]['rampe']=[x0,0,x0+a*n,S]
@teil('gelaender','gelaender',(2,.12,1),dict(balken=1,bretter=1),text='zwischen zwei Stützen')
def gel(b,x0=.1,x1=1.9):
    b.balken((x0-.01,0,.96),(x1+.01,0,.96),.11,.10,n=6,krumm=.018,enden=(0,0));b.balken((x0-.01,0,.16),(x1+.01,0,.16),.09,.09,n=6,krumm=.015,enden=(0,0));n=round((x1-x0)/.19)
    for i in range(1,n):x=x0+(x1-x0)*i/n;b.balken((x,0,.18),(x+b.U(-.015,.015),0,.93),.075,.034,'balken',oben=(0,-1,0),n=2,krumm=.008,enden=(0,0))
    b.kasten_koll(((x0+x1)/2,0,.5),(x1-x0,.1,1))
@teil('gelaender_halb','gelaender',(1,.12,1),dict(balken=1),text='1 m breit')
def _(b):gel(b,.1,.9)
# ================================================================ Fenster, Läden, Türen
GLASFALL=[(1.,1.,1.)]*2+[(.45,.40,.36)]*2 # Licht im Raum steht tief: Scheibe oben dunkler, Eckenfarbe wirkt auch auf das Leuchten
def fluegel(b,x0,x1,z0,z1,y=0,sp=.042):
    for x in(x0+sp/2,x1-sp/2):b.balken((x,y,z0),(x,y,z1),sp,.045,'balken',oben=(0,-1,0),n=1,krumm=0,enden=(0,0))
    for z in(z0+sp/2,z1-sp/2):b.balken((x0+sp,y,z),(x1-sp,y,z),.045,sp,'balken',n=1,krumm=0,enden=(0,0))
    q=[(x0+sp*.8,y,z0+sp*.8),(x1-sp*.8,y,z0+sp*.8),(x1-sp*.8,y,z1-sp*.8),(x0+sp*.8,y,z1-sp*.8)];m=(z1-z0)/(x1-x0)/2.6;b.netz(q,[[0,1,2,3]],[[(0,0),(1,0),(1,m*2.2),(0,m*2.2)]],'glas');b.t[-1]=GLASFALL;q=[(x,yy+.006,z) for x,yy,z in q];b.netz(q[::-1],[[0,1,2,3]],[[(0,m*2.2),(1,m*2.2),(1,0),(0,0)]],'glas');b.t[-1]=GLASFALL[::-1]
@teil('fenster','fenster',(.9,.2,1.2),dict(balken=1,glas=2,eisen=1),text='Bleirauten, zwei Flügel; Ursprung Mitte Unterkante der Öffnung',passt='oeffnung 0,90 × 1,20')
def _(b):
    b.balken((-.435,-.02,.05),(.435,-.02,.05),.13,.08,n=2,krumm=0,enden=(0,0));b.balken((-.435,-.02,1.14),(.435,-.02,1.14),.13,.08,n=2,krumm=0,enden=(0,0))
    for x in(-.395,.395):b.balken((x,-.02,.05),(x,-.02,1.14),.078,.125,oben=(0,-1,0),n=2,krumm=0,enden=(0,0))
    b.balken((0,-.03,.08),(0,-.03,1.12),.06,.10,oben=(0,-1,0),n=2,krumm=0,enden=(0,0))
    fluegel(b,-.375,-.028,.085,1.11);fluegel(b,.028,.375,.085,1.11)
    b.balken((-.56,-.17,-.02),(.56,-.17,-.02),.17,.055,'balken',n=4,krumm=.006);b.balken((-.48,.15,.0),(.48,.15,.0),.20,.04,'diele',n=2,krumm=0)
    b.rohr([(.05,-.05,.52),(.05,-.075,.54),(.05,-.075,.60),(.05,-.05,.62)],.006,n=5,ab=1);b.kasten_koll((0,-.02,.6),(.9,.1,1.2))
def laden(b,x0,x1,h,stoff,y=0,herz=True):
    n=3;w=(x1-x0)/n
    for i in range(n):b.balken((x0+w*(i+.5),y,b.U(-.012,.012)),(x0+w*(i+.5),y,h+b.U(-.015,.015)),w-.006,.028,stoff,oben=(0,-1,0),n=2,krumm=.0,ton=b.U(.85,1.08))
    for z in(.2,.8):b.balken((x0+.015,y-.026,h*z),(x1-.015,y-.026,h*z),.026,.085,stoff,n=1,krumm=0);b.balken((x0+.0,y-.043,h*z),(x0+(x1-x0)*.72,y-.043,h*z),.008,.034,'eisen',n=1,krumm=0,ab=2)
    b.balken((x0+.05,y-.024,h*.24),(x1-.05,y-.024,h*.76),.022,.07,stoff,n=1,krumm=0)
for fa in('gruen','rot'):
    @teil('laden_offen_'+fa,'laden',(1.9,.1,1.2),dict(bretter=2,eisen=1),text='Läden liegen offen an der Wand; Ursprung wie Fenster',passt='fenster')
    def _(b,fa=fa):laden(b,-.93,-.49,1.22,fa,-.165);laden(b,.49,.93,1.22,fa,-.165)
    @teil('laden_zu_'+fa,'laden',(.9,.1,1.2),dict(bretter=2,eisen=1),passt='fenster')
    def _(b,fa=fa):laden(b,-.445,-.004,1.17,fa,-.13);laden(b,.004,.445,1.17,fa,-.13)
def band(b,x0,x1,z,y):
    """Geschmiedetes Langband mit Spitze und Nägeln."""
    b.balken((x0,y,z),(x1-.05,y,z),.010,.05,'eisen',n=1,krumm=0);b.tafel([(x1-.05,y-.005,z-.025),(x1+.02,y-.005,z),(x1-.05,y-.005,z+.025)],'eisen')
    for x in np.linspace(x0+.06,x1-.09,5):b.kugel((x,y-.006,z),.011,ab=1,n=6)
def blatt(b,w,h,stoff,ein=(1,1),y=0):
    n=round(w/.19)
    for i in range(n):b.balken((w*(i+.5)/n,y,.02),(w*(i+.5)/n,y,h),w/n-.005,.045,stoff,oben=(0,-1,0),n=3,krumm=.0)
    for z in(.16,.52,.88):b.balken((.03,y+.04,h*z),(w-.03,y+.04,h*z),.035,.11,stoff,n=1,krumm=0)
    for z in(.16,.88):band(b,-.015,w*.80,h*z,y-.027);b.rohr([(0,y-.02,h*z-.045),(0,y-.02,h*z+.045)],.014,n=6,ab=1)
    b.rohr([(w*.88+.05*math.cos(t),y-.035-.004*math.sin(t),h*.47+.062*math.sin(t)) for t in np.linspace(0,2*PI,13)],.009,n=5,ab=2);b.kugel((w*.88,y-.03,h*.47+.066),.02,ab=1);b.rohr([(w*.88,y+.06,h*.46),(w*.88,y+.10,h*.47),(w*.88,y+.10,h*.55),(w*.88,y+.06,h*.56)],.008,n=5,ab=1)
    b.kasten_koll((w/2,y,h/2),(w,.08,h),0,'beweglich')
@teil('tuer_bohlen','tuer',(1.02,.12,2.14),dict(bretter=4,eisen=2),text='Ursprung = Drehachse unten links, öffnet um z',passt='oeffnung 1,10 × 2,20 bei x=0,49',beweglich='dreh_z')
def _(b):blatt(b,1.02,2.14,'balken')
@teil('tuer_rot','tuer',(1.02,.12,2.14),dict(bretter=4,eisen=2),text='gestrichen',passt='oeffnung 1,10 × 2,20 bei x=0,49',beweglich='dreh_z')
def _(b):blatt(b,1.02,2.14,'rot')
@teil('tor_fluegel','tuer',(.74,.12,2.46),dict(bretter=4,eisen=2),text='linker Flügel; der rechte ist gespiegelt oder um 180° gedreht',passt='bohlen_tor bei x=0,26',beweglich='dreh_z')
def _(b):blatt(b,.735,2.46,'balken');b.balken((.05,.05,.45),(.69,.05,2.1),.03,.10,'balken',n=1,krumm=0)
# ================================================================ Dach
Z0=.15;UW=.12;RK=.75;TA=.875 # Fußhöhe, Neigung und Länge des Aufschieblings (0,70 m Ausladung)
def D(x,s,h):
    """Dachpunkt: s Länge auf der Schräge ab Wandachse, h Abstand über den Sparrenunterkanten."""
    if s>=0:return Vector((x,s/SL-h*STEIG/SL,Z0+s*STEIG/SL+h/SL))
    q=math.hypot(1,RK);f=min(1,-s/.12);n1=Vector((0,-STEIG,1))/SL;n2=Vector((0,-RK,1))/q;return Vector((x,s/q,Z0+s*RK/q))+(n1*(1-f)+n2*f).normalized()*h
def fransen(b,PF,xl,xr,s,h,dichte,lang,vor,weg=None,heb=.010):
    """Einzelne Halmbüschel über einer Kante. s(x) Kante, h(x,s) Höhe der Decke; dichte je Meter."""
    if b.lod==2:return
    r=b.r;v=[];f=[];uv=[];n=int(dichte*(xr-xl)*(1 if b.lod==0 else .22));br=(.007,.016) if b.lod==0 else(.03,.05)
    for i in range(n):
        x=r.uniform(xl+.03,xr-.03);k=s(x);a,c=k+r.uniform(*lang),k-r.uniform(*vor);w=r.uniform(*br);d=r.uniform(-.05,.05);x1=min(max(x+d,xl),xr)
        if weg and(weg(x,a) or weg(x1,c)):continue
        g=heb*r.uniform(.3,1.6);o=len(v);v+=[PF(x-w,a,h(x,a)-.004),PF(x+w,a,h(x,a)-.004),PF(x1+w*.5,c,h(x1,c)+g),PF(x1-w*.5,c,h(x1,c)+g)];f.append([o,o+3,o+2,o+1]);U_,V_=r.uniform(0,4),r.uniform(.05,.55);L=abs(a-c);uv.append([(U_,V_),(U_,V_+L),(U_+2*w,V_+L),(U_+2*w,V_)])
    t=r.uniform(.94,1.06);b.netz(v,f,uv,'stroh',(t,t*.98,t*.94))
VERS=[0,.05,-.04,.07,-.06,.02,-.07]
def decke(b,art,s0,s1,reihen,xl,xr,vl=1,vr=1,weg=None,PF=D,spitze=0,hb=.135):
    """Eindeckung. vl/vr: Ränder springen je Reihe (Verzahnung zum Nachbarn) oder sind gerade."""
    e=(s1-s0)/reihen
    if art=='stroh':
        w=xr-xl;nr=max(1,round((s1-s0)/1.56));e=(s1-s0)/nr
        def ho(x,s,t):
            per=.018*nn(math.cos(x*PI)*1.3,math.sin(x*PI)*1.3,s*2.2)+.010*nn(math.cos(x*PI)*4,math.sin(x*PI)*4,s*6);rand=min(1,max(0,min(x-xl,xr-x))/.3)*min(1,max(0,min(s-s0,s1-s))/.2);return hb+TD+.006*(1-t)+per*2.3+rand*.055*nn(x*2,s*2,b.saat%97)
        for r in range(nr):
            u=s0+r*e;nu=max(2,round(w/.125));nv=14 if e>1 else 8;nu,nv=(nu,nv) if b.lod==0 else(max(2,nu//3),3) if b.lod==1 else(1,1);v=[];l=[];uo=b.r.uniform(0,4)
            rs=lambda x:-.09+.15*nn(math.cos(x*PI)*1.6,math.sin(x*PI)*1.6,r*3+s0)+.05*nn(math.cos(x*PI)*7,math.sin(x*PI)*7,r+s0)
            for j in range(-1,nv+1):
                for i in range(nu+1):
                    x=xl+w*i/nu;t=max(0,j)/nv;s=u+e*t+(rs(x)*(1-t));h=ho(x,s,t)-(.016 if j<0 else 0);v.append(PF(x,s-(0 if j>=0 else -.012),h));l.append((uo+x,.99 if j<0 else .97-t*min(e,.93)))
            m=nu+1;f=[[j*m+i,j*m+i+1,(j+1)*m+i+1,(j+1)*m+i] for j in range(nv+1) for i in range(nu) if not(weg and weg(xl+w*(i+.5)/nu,u+e*max(0,(j-.5))/nv))]
            t=b.U(.98,1.02);b.netz(v,f,[[l[k] for k in q] for q in f],'stroh',(t,t*.985,t*.96))
            fransen(b,PF,xl,xr,lambda x:u+rs(x),lambda x,s:ho(x,min(max(s,s0+.02),s1),max(0,min(1,(s-u)/e))),110 if r or s0<0 else 60,(.10,.30),(.0,.10),weg) # Halme überspielen den Stoß
        fransen(b,PF,xl,xr,lambda x:s0+(s1-s0)*b.r.random(),lambda x,s:ho(x,min(max(s,s0+.02),s1),.5),int(46*(s1-s0)),(.12,.30),(0,.06),weg)
        return
    if b.lod==2:
        nx=1 if not weg else 6;ns=1 if not weg else 6;fe='schindelfern' if art=='schindel' else 'schieferfern'
        for i in range(nx):
            for j in range(ns):
                a,c=xl+(xr-xl)*i/nx,xl+(xr-xl)*(i+1)/nx;u,o=s0+(s1-s0)*j/ns,s0+(s1-s0)*(j+1)/ns
                if weg and weg((a+c)/2,(u+o)/2):continue
                q=lambda s:1-(s-s0)/SL if s1-s0<=SL+.01 else 1-(s-s0)/(s1-s0);b.netz([PF(a,u,hb+.05),PF(c,u,hb+.05),PF(c,o,hb+.05),PF(a,o,hb+.05)],[[0,1,2,3]],[[(a/32,q(u)),(c/32,q(u)),(c/32,q(o)),(a/32,q(o))]] if art!='biber' else [[(a*.5,.95-(z-s0)*.5) for a,z in((a,u),(c,u),(c,o),(a,o))]],fe if art!='biber' else 'ziegel',(.95,)*3 if art!='biber' else (1.02,.86,.74))
        return
    R=b.eigen();bi=art=='biber';sch=bi or art=='schiefer'
    for k in range(reihen):
        s=s0+k*e-.03;a=xl+(VERS[k%7] if vl else 0);c=xr+(VERS[k%7] if vr else 0);p=a
        while p<c-.004:
            w=R.uniform(.165,.185) if bi else R.uniform(.20,.30) if sch else R.uniform(.11,.25);w=c-p if c-p-w<.09 else w;x=p+w/2;lv=.38 if sch else .42;ob=min(s+lv,s1-spitze);an=1-(ob-s)/lv;u=s+R.uniform(-.022,.022)*(0.35 if sch else 1);d=.011 if sch else R.uniform(.014,.026);hu=hb+(.020 if sch else .034)+R.uniform(0,.008 if sch else .020);dr=R.uniform(-.008,.008)*(.5 if sch else 1);ki=R.uniform(-.006,.006);p+=w;ho_=hb+.006+an*(hu+d*.6-hb-.006)
            if weg and weg(x,s+e*.5):continue
            wl=w/2-R.uniform(.001,.006);t=R.uniform(.70,1.12);ro=R.uniform(-.05,.05);to=(t*(1+ro),t,t*(1-ro))
            if bi:st='biber';to=(t*(.94+R.uniform(0,.2)),t*(.92+ro),t*.9)
            elif sch:st='schiefer';bv=R.uniform(.01,.36-.31 if w>.3 else .05)
            else:
                mo=.5+.5*nn(x*.9+(b.saat%13),s*1.1)+R.uniform(-.25,.25);st=('moos1' if mo>.72 else 'moos0' if mo>.55 else R.choice(('brett0','brett1','brett0')))
            L=ob-u;uo=R.uniform(0,4);bh=ATLAS[st]['hoehe']/1024;vo=R.uniform(.008,max(.009,bh-w-.008)) if not sch else R.uniform(.01,max(.011,bh-L-.01))
            U_=(lambda q,g:(uo+g,vo+q)) if not sch else(lambda q,g:(uo+q,vo+min(g,bh-.03)))
            if b.lod==1:
                P=[PF(x-wl,ob,ho_),PF(x-wl+dr,u,hu+d),PF(x+wl+dr,u,hu+d),PF(x+wl,ob,ho_),PF(x-wl+dr,u,hu-.03),PF(x+wl+dr,u,hu-.03)];b.netz(P,[[0,1,2,3],[1,4,5,2]],[[U_(0,0),U_(0,L),U_(w,L),U_(w,0)],[U_(0,L),U_(0,L+.03),U_(w,L+.03),U_(w,L)]],st,to);continue
            if sch:
                fs=min(.05,w*.22) if not bi else w*.30;P=[PF(x-wl,ob,ho_),PF(x-wl+dr,u+fs,hu+d),PF(x-wl+fs+dr,u,hu+d+ki),PF(x+wl-fs+dr,u,hu+d-ki),PF(x+wl+dr,u+fs,hu+d),PF(x+wl,ob,ho_)];lg=[(0,0),(0,L-fs),(fs,L),(w-fs,L),(w,L-fs),(w,0)];un=[PF(x-wl+dr,u+fs,hu),PF(x-wl+fs+dr,u,hu+ki),PF(x+wl-fs+dr,u,hu-ki),PF(x+wl+dr,u+fs,hu)]
                b.netz(P+un,[[0,1,2,3,4,5],[1,6,7,2],[2,7,8,3],[3,8,9,4],[0,6,1],[4,9,5]],[[U_(*q) for q in lg]]+[[U_(0,L),U_(0,L+d),U_(.05,L+d),U_(.05,L)]]*3+[[U_(0,0),U_(.01,L),U_(0,L)],[U_(0,L),U_(.01,L),U_(0,0)]],st,to)
            else:
                mi_=(u+ob)/2;hm=(hu+ho_)/2+R.uniform(-.002,.008);P=[PF(x-wl,ob,ho_),PF(x-wl+dr*.5,mi_,hm+d*.8),PF(x-wl+dr,u,hu+d+ki),PF(x+wl+dr,u+R.uniform(-.012,.012),hu+d-ki),PF(x+wl+dr*.5,mi_,hm+d*.8),PF(x+wl,ob,ho_)];un=[PF(x-wl+dr*.5,mi_,hm-.012),PF(x-wl+dr,u,hu+ki-.006),PF(x+wl+dr,P[3].y*0+u,hu-ki-.006),PF(x+wl+dr*.5,mi_,hm-.012)]
                b.netz(P+un,[[0,1,4,5],[1,2,3,4],[2,7,8,3],[1,6,7,2],[3,8,9,4],[0,6,1],[4,9,5]],[[U_(0,0),U_(0,L/2),U_(w,L/2),U_(w,0)],[U_(0,L/2),U_(0,L),U_(w,L),U_(w,L/2)],[U_(0,L),U_(0,L+.03),U_(w,L+.03),U_(w,L)],[U_(0,L/2),U_(.02,L/2),U_(.02,L),U_(0,L)],[U_(w,L),U_(w-.02,L),U_(w-.02,L/2),U_(w,L/2)],[U_(0,0),U_(.02,L/2),U_(0,L/2)],[U_(w,L/2),U_(w-.02,L/2),U_(w,0)]],st,to)
def schalung(b,x0,x1,s0,s1,h=UW,PF=D):
    """Unterseite: Bretter längs, geschlossen gegen Licht. Oberseite dunkel unter der Eindeckung."""
    n=max(1,round((s1-s0)/.2)) if b.lod==0 else max(1,round((s1-s0)/.4)) if b.lod==1 else 1
    for i in range(n):
        u,o=s0+(s1-s0)*i/n,s0+(s1-s0)*(i+1)/n;t=b.U(.55,.80);dh=0 if b.lod else b.U(0,.006);b.tafel([PF(x1,u,h-dh),PF(x0,u,h-dh),PF(x0,o,h-dh),PF(x1,o,h-dh)],REIHEN['brett'][i%2],0,(t,t*.95,t*.88),b.U(0,4))
    b.tafel([PF(x0,s0,h+.012),PF(x1,s0,h+.012),PF(x1,s1,h+.012),PF(x0,s1,h+.012)],'brett0',0,(.35,.32,.28))
def sparren(b,x,s0,s1,enden=(0,0)):
    if s0<0<s1:sparren(b,x,s0,0,enden);sparren(b,x,0,s1,enden);return
    n=D(0,(s0+s1)/2,1)-D(0,(s0+s1)/2,0);b.balken(D(x,s0,.06),D(x,s1,.06),.11,.12,oben=n,n=2,krumm=0,enden=enden)
def dkoll(b,x0,x1,s0,s1):
    p=D((x0+x1)/2,(s0+s1)/2,.16);b.koll.append(dict(mitte=list(p),mass=[x1-x0,s1-s0,.16],dreh=0,neigung=math.degrees(math.atan(STEIG if s0>=0 else RK)),art='dach'))
TD=.25
DS=dict(schindel=dict(bretter=4,balken=1),schiefer=dict(schiefer=5,bretter=2,balken=1),stroh=dict(stroh=6,balken=1),biber=dict(ziegel=5,bretter=2,balken=1))
MIR=Matrix.Scale(-1,4,(1,0,0))
def ortbrett(b,x,s0,s1,h=.05,br=.25):
    for u,o in(((s0,0),(0,s1)) if s0<0<s1 else((s0,s1),)):n=D(0,(u+o)/2,1)-D(0,(u+o)/2,0);b.balken(D(x,u,h),D(x,o,h),.045,br,'balken',oben=n,n=3,krumm=.0,enden=(1,1))
for art in('schindel','schiefer','stroh','biber'):
    hb=.135
    for va in 'ab':
        @teil(f'dach_{art}_feld_{va}','dachfeld',(2,1,1.2),DS[art],text='1 m Tiefe, 1,20 m Höhe; nach oben mit (0,+1,+1,2) stapeln')
        def _(b,art=art):decke(b,art,0,SL,7,0,G);schalung(b,0,G,0,SL);sparren(b,.5,0,SL);sparren(b,1.5,0,SL);dkoll(b,0,G,0,SL)
    @teil(f'dach_{art}_traufe','dachtraufe',(2,.7,.6),DS[art],text='Überstand 0,70 m mit Aufschiebling, Fußpfette und Füllbrett')
    def _(b,art=art):
        decke(b,art,-TA,0,4,0,G);schalung(b,0,G,-TA+.02,0)
        for x in(.5,1.5):sparren(b,x,-TA+.05,0,(1,0))
        b.balken((0,.0,.07),(2,.0,.07),.20,.16,n=4,krumm=0,enden=(0,0));b.balken((0,-.02,.215),(2,-.02,.215),.04,.21,'brett',n=1,krumm=0,enden=(0,0))
        if art=='stroh':kante(b,0,G)
        else:b.balken((0,D(0,-TA,0).y+.0,D(0,-TA,.075).z),(2,D(0,-TA,0).y,D(0,-TA,.075).z),.03,.13,'balken',n=2,krumm=0,enden=(0,0))
        dkoll(b,0,G,-TA,0)
    @teil(f'dach_{art}_first','dachfirst',(2,.8,.3),dict(DS[art],balken=1),text='Ursprung im Firstpunkt: Wandoberkante + halbe Tiefe × 1,2')
    def _(b,art=art):first(b,art,0,G);b.balken((0,0,-.02),(2,0,-.02),.15,.20,n=4,krumm=0,enden=(0,0))
    for sg,se in((1,'l'),(-1,'r')):
        @teil(f'dach_{art}_ortgang_{se}','dachortgang',(.6,1,1.2),dict(bretter=2,balken=1),text='Giebelüberstand 0,60 m')
        def _(b,art=art,sg=sg):
            b.M=Matrix() if sg>0 else MIR;seiten(b,art,sg,0,SL,7);b.balken((-.52,.5,.62),(.1,.5,.62),.14,.16,n=2,krumm=0,enden=(1,0))
        @teil(f'dach_{art}_ortgang_traufe_{se}','dachortgang',(.6,.7,.6),dict(bretter=1,balken=1))
        def _(b,art=art,sg=sg):
            b.M=Matrix() if sg>0 else MIR;seiten(b,art,sg,-TA,0,4);b.balken((-.50,.0,.07),(0,.0,.07),.20,.16,n=2,krumm=0,enden=(1,0))
            if art=='stroh':kante(b,-.6,0)
            else:b.balken((-.6,D(0,-TA,0).y,D(0,-TA,.075).z),(0,D(0,-TA,0).y,D(0,-TA,.075).z),.03,.13,'balken',n=1,krumm=0,enden=(1,0))
        @teil(f'dach_{art}_first_ende_{se}','dachfirst',(.6,.8,.3),dict(balken=1),text='Firstende über dem Giebel')
        def _(b,art=art,sg=sg):
            b.M=Matrix() if sg>0 else MIR;first(b,art,-.62,0);b.balken((-.68,0,-.02),(0,0,-.02),.15,.20,n=2,krumm=0,enden=(1,0))
            if art!='stroh':
                for s in(-1,1):b.balken((-.625,s*-.30,-.12),(-.625,s*.12,.44),.04,.11,'balken',oben=(-1,0,0),n=3,krumm=0)
def kante(b,x0,x1):
    """Schnittkante des Strohs an der Traufe."""
    fransen(b,D,x0,x1,lambda x:-TA,lambda x,s:.415 if s>-TA else .40+(s+TA)*.5,150,(.06,.22),(.02,.13));fransen(b,D,x0,x1,lambda x:-TA-.03,lambda x,s:.33+(s+TA)*.4,90,(.02,.06),(.02,.09))
    n=(16 if x1-x0>1 else 5) if b.lod==0 else 4 if b.lod==1 else 1;v=[];l=[]
    for i in range(n+1):
        x=x0+(x1-x0)*i/n
        for h,ds in((.415,.0),(.32,-.045),(.12,.07)):v.append(D(x,-TA+ds,h));l.append((x*1.6,.3+h*1.3))
    f=[[i*3+j+1,(i+1)*3+j+1,(i+1)*3+j,i*3+j] for i in range(n) for j in range(2)];b.netz(v,f,[[l[k] for k in q] for q in f],'stroh',(.80,.74,.64))
def seiten(b,art,sg,s0,s1,reihen):
    x0=-.6;global VERS;alt=VERS
    if sg<0:VERS=[-q for q in alt]
    decke(b,art,s0,s1,reihen,x0,0,0,1);VERS=alt;schalung(b,x0+.02,0,s0+(.02 if s0<0 else 0),s1);sparren(b,-.33,s0+(.05 if s0<0 else 0),s1,(1 if s0<0 else 0,0));ortbrett(b,x0+.01,s0,s1)
    if art=='stroh':
        n=8 if b.lod==0 else 3 if b.lod==1 else 1;v=[];l=[]
        for i in range(n+1):
            s=s0+(s1-s0)*i/n
            for h,dx in((.415,.0),(.32,-.045),(.12,.0)):v.append(D(x0+dx,s,h));l.append((s*1.6,.2+h*1.5))
        f=[[i*3+j,(i+1)*3+j,(i+1)*3+j+1,i*3+j+1] for i in range(n) for j in range(2)];b.netz(v,f,[[l[k] for k in q] for q in f],'stroh',(.80,.74,.64))
    dkoll(b,x0 if sg>0 else 0,0 if sg>0 else .6,s0,s1)
def first(b,art,x0,x1):
    zf=Z0+.135*SL # Höhe der Deckfläche im Firstpunkt
    if art=='stroh':
        nu=(16 if x1-x0>1 else 6) if b.lod==0 else 5 if b.lod==1 else 1;pr=[(-.62,.10),(-.60,.20),(-.40,.36),(-.20,.50),(0,.57),(.20,.50),(.40,.36),(.60,.20),(.62,.10)];v=[];l=[]
        for i in range(nu+1):
            x=x0+(x1-x0)*i/nu;L=0
            for j,(y,h) in enumerate(pr):
                w=(.07*abs(math.sin(x*PI*2))+.05*nn(math.cos(x*PI)*3,math.sin(x*PI)*3,j)) if j in(0,1,7,8) else 0;yy=y*(1-w*1.2);z=zf-abs(yy)*STEIG+.40+(h-.10)*.42+(-.10 if j in(0,8) else 0)+.055*nn(math.cos(x*PI)*1.5,math.sin(x*PI)*1.5,j*.35)+.02*nn(math.cos(x*PI)*5,math.sin(x*PI)*5,j);L+=0 if not j else math.dist(pr[j],pr[j-1]);v.append((x,yy,z));l.append((x*1.0,.02+L*.68))
        m=len(pr);f=[[i*m+j,(i+1)*m+j,(i+1)*m+j+1,i*m+j+1] for i in range(nu) for j in range(m-1)];b.netz(v,f,[[l[k] for k in q] for q in f],'stroh',(.90,.86,.78))
        x=x0+.25 if x1-x0>1 else x0+.2
        while x<x1:
            for s in(-1,1):b.balken((x-.12,s*.52,zf-.52*STEIG+.54),(x+.10,-s*.14,zf+.60),.05,.045,'balken',n=2,krumm=.0)
            x+=.5
        for s in(-1,1):b.balken((x0,s*.42,zf-.42*STEIG+.55),(x1,s*.42,zf-.42*STEIG+.55),.035,.035,'balken',n=5,krumm=.05,enden=(1,1))
        for sg in(-1,1):fransen(b,lambda x,s,h,sg=sg:Vector((x,sg*-s,zf+s*STEIG+h)),x0,x1,lambda x:-.58,lambda x,s:.40+(.10+(.62+s)*.0+(.47*max(0,1+s/.62)))*.42-.03*min(1,max(0,(-s-.5)/.1)),70,(.08,.22),(.02,.11),heb=.012)
        if x1-x0<1:
            v=[];l=[]
            for y,h in pr:z=zf-abs(y)*STEIG+.40+(h-.10)*.42;v+=[(x0,y,z),(x0+.01,y,zf-abs(y)*STEIG-.02)];l+=[(y*1.6,.2),(y*1.6,.8)]
            f=[[2*i+2,2*i,2*i+1,2*i+3] for i in range(len(pr)-1)];b.netz(v,f,[[l[k] for k in q] for q in f],'stroh',(.8,.74,.64))
        return
    x=x0
    while x<x1-.01:
        w=min(b.U(.32,.55),x1-x);w=x1-x if x1-x-w<.15 else w
        for s in(-1,1):
            n=Vector((0,s*STEIG,1))/SL;c=Vector((0,s*.13,zf-.13*STEIG+.085+(.012 if s>0 else 0)));b.balken(Vector((x+.002,0,0))+c+n*b.U(0,.008),Vector((x+w-.002,0,0))+c+n*b.U(0,.010),.30,.026,'biber' if art=='biber' else 'moos' if art=='schindel' else 'brett',oben=n,n=2,krumm=0,ton=None if art=='schindel' else b.U(.50,.65))
        x+=w
    if art=='schindel' or True:b.balken((x0,0,zf+.125),(x1,0,zf+.125),.09 if art!='biber' else .17,.06,'moos' if art!='biber' else 'biber',n=3,krumm=0)
# ---- Gaube
def gaube(b,art):
    hw=.66;yv=.35;ze=1.62;zf=2.38;st=(zf-ze)/hw;mz=lambda y:Z0+UW*SL+y*STEIG;zd=lambda x:zf-abs(x-1)*st
    weg=lambda x,s:abs(x-1)<hw+.02 and s/SL>yv-.02 and mz(s/SL)+.03<zd(x)
    decke(b,art,0,SL,7,0,G,weg=weg);decke(b,art,SL,2*SL,7,0,G,weg=weg)
    yh=lambda z:(z-Z0-UW*SL)/STEIG
    # Unterschalung um das Loch
    schalung(b,0,1-hw,0,2*SL);schalung(b,1+hw,G,0,2*SL);schalung(b,1-hw,1+hw,0,(yv+.12)*SL);yo=yh(zf);schalung(b,1-hw,1+hw,(yo-.07)*SL,2*SL)
    for s in(-1,1): # Zwickel zwischen Kehle und Schalung
        x=1+s*hw;v=[D(x,yh(ze)*SL,UW),D(1,yo*SL,UW),D(x,yo*SL,UW)];b.tafel(v if s>0 else v[::-1],'brett0',0,(.6,.55,.5));b.tafel((v if s<0 else v[::-1]),'brett0',0,(.4,.36,.3))
    for x in(.2,1.8):sparren(b,x,0,2*SL)
    # Wangen aus Brettern
    for s in(-1,1):
        x=1+s*hw
        for f,dx in((1,.03),(-1,-.03)):
            v=[(x+s*dx,yv,mz(yv)-.05),(x+s*dx,yh(ze)+.03,ze+.0),(x+s*dx,yv,ze+.0)];b.tafel(v if s*f>0 else v[::-1],'brett0',0,(.8,.75,.68),b.U(0,3))
    # Front: Rahmen, Fenster, Giebelbretter
    u=mz(yv)-.12
    for s in(-1,1):b.balken((1+s*(hw-.04),yv,u),(1+s*(hw-.04),yv,ze+.04),.13,.14,oben=(0,-1,0),n=3,krumm=0)
    b.balken((1-hw,yv,u+.13),(1+hw,yv,u+.13),.16,.12,n=3,krumm=.0);b.balken((1-hw-.05,yv,ze+.0),(1+hw+.05,yv,ze+.0),.16,.13,n=3,krumm=0)
    lo,hi=u+.175,ze-.045;b.balken((1,yv-.01,lo),(1,yv-.01,hi),.055,.10,oben=(0,-1,0),n=1,krumm=0,enden=(0,0));fluegel(b,1-hw+.02,.975,lo,hi,yv);fluegel(b,1.025,1+hw-.02,lo,hi,yv)
    if b.lod<2:
        n=8
        for i in range(n):
            a=1-hw+2*hw*i/n;c=a+2*hw/n;m=(a+c)/2;b.balken((m,yv-.03,ze+.05),(m,yv-.03,max(ze+.08,zd(m)+.02)),c-a-.004,.03,'brett',oben=(0,-1,0),n=1,krumm=0)
    v=[(1-hw,yv,ze),(1+hw,yv,ze),(1,yv,zf)];b.tafel(v,'brett0',0,(.5,.45,.4));b.tafel([(q[0],q[1]+.01,q[2]) for q in v[::-1]],'brett0',0,(.8,.75,.68))
    # Gaubendach: s läuft vom Rand zur Firstlinie, x läuft nach hinten
    L=math.hypot(hw,zf-ze);ue=.17;c_,s_=hw/L,(zf-ze)/L
    for s in(-1,1):
        def PF(t,q,h,s=s):return Vector((1+s*(hw-q*c_)+s*h*s_,(yv-.22+t) if s<0 else(yv-.22+(LB-t)),ze+q*s_+h*c_))
        LB=yo-yv+.22+.12;ym=lambda t:(yv-.22+t) if s<0 else(yv-.22+LB-t)
        w2=lambda t,q,s=s:mz(ym(t))-.02>ze+q*s_+.10
        if art=='stroh':decke(b,art,-ue,L,1,0,LB,0,0,weg=w2,PF=lambda x,q,h,P=PF:P(x,q,h*.55),hb=.05)
        else:decke(b,art,-ue,L,5,0,LB,0,0,weg=w2,PF=PF,hb=.05)
        a,c=PF(0 if s<0 else LB,0,.0),PF(0 if s<0 else LB,L,.0);yl=yh(ze)+.05
        v=[PF(0 if s<0 else LB,-ue,.04),PF(yl-yv+.22 if s<0 else LB-(yl-yv+.22),-ue,.04),PF(yo-yv+.22 if s<0 else LB-(yo-yv+.22),L+.05,.04),PF(0 if s<0 else LB,L+.05,.04)];b.tafel(v if s<0 else v[::-1],'brett1',0,(.4,.36,.3));b.tafel([q-Vector((0,0,.012)) for q in(v[::-1] if s<0 else v)],'brett1',0,(.72,.66,.58),b.U(0,3))
        t0=0 if s<0 else LB;b.balken(PF(t0,-ue-.02,.02),PF(t0,L+.02,.02),.04,.15,'balken',oben=(PF(t0,0,1)-PF(t0,0,0)),n=2,krumm=0)
    b.balken((1,yv-.25,zf+(.16 if art!='stroh' else .24)),(1,yo+.05,zf+(.16 if art!='stroh' else .24)),.16 if art!='stroh' else .30,.05 if art!='stroh' else .10,'moos' if art!='stroh' else 'stroh',n=3,krumm=0)
    dkoll(b,0,1-hw,0,2*SL);dkoll(b,1+hw,G,0,2*SL);b.kasten_koll((1,yv,1.1),(2*hw,.12,1.1));b.kasten_koll((1-hw,.8,1.4),(.08,.9,.5));b.kasten_koll((1+hw,.8,1.4),(.08,.9,.5))
for art in('schindel','schiefer','stroh','biber'):
    @teil(f'dach_{art}_gaube','dachfeld_doppelt',(2,2,2.6),dict(DS[art],balken=2,glas=2),text='ersetzt zwei Dachfelder übereinander, innen offen')
    def _(b,art=art):gaube(b,art)
# ================================================================ Giebel
ZG=Z0+(UW+.012)*SL
def giebel(b,T,art):
    """Quer über die Tiefe T, x läuft wie beim Wandfeld. Oberkante steckt in der Dachschalung."""
    c=T/2;top=lambda x:ZG+min(x,T-x)*STEIG;off=(c-.45,c+.45,.75 if T>4 else .62,1.95 if T>4 else 1.82);loch=T>4
    if art=='fachwerk':
        b.balken((0,0,.10),(T,0,.10),.24,.22,n=8,krumm=.0,enden=(0,0));xs=[x for x in np.arange(1,T,1.) if not(loch and abs(x-c)<.7)]
        if loch:xs=sorted(xs+[c-.535,c+.535])
        for x in xs:b.balken((x,0,.2),(x,0,top(x)-.02),.17,.215,oben=(0,-1,0),n=4,krumm=0,enden=(0,0))
        for s in(-1,1):b.balken((c+s*(c-.02),0,ZG-.10),(c,0,top(c)-.12),.215,.17,oben=(0,0,1),n=6,krumm=0,enden=(0,0))
        zk=(off[3]+.08) if loch else 1.25
        if T<4:zk=.74 # schmaler Giebel: tiefer Kehlbalken, sonst stößt er durch das Dach
        hw=max(0,c-(zk-ZG)/STEIG)+(.17 if T<4 else 0);b.balken((hw+.05,0,zk),(T-hw-.05,0,zk),.205,.17,n=5,krumm=0,enden=(0,0))
        if loch:
            b.balken((c-.5,0,off[2]-.07),(c+.5,0,off[2]-.07),.205,.14,n=2,krumm=0,enden=(0,0))
            for s in(-1,1):
                if T>=8:b.balken((c+s*(c-1.),0,1.02),(c+s*.6,0,1.02),.2,.15,n=3,krumm=0,enden=(0,0))
                strebe(b,(c+s*(c-(1.12 if T<8 else 2.1)),.26),(c+s*.66,1.05 if T<8 else .92),.14,s*-.04)
        else:
            for s in(-1,1) if T>=4 else():strebe(b,(c+s*.95,.26),(c+s*.12,1.12),.14,s*-.04)
        for y,vz in((-.078,1),(.078,-1)):
            for a,e_,u,o in(((0,T,.18,None),) if not loch else((0,off[0],.18,None),(off[1],T,.18,None),(off[0],off[1],.18,off[2]),(off[0],off[1],off[3],None))):
                kn=sorted(set([a,e_]+([c] if a<c<e_ else [])))
                for p,q in zip(kn,kn[1:]):
                    ob=(lambda x,u=u,p=p,q=q,vz=vz:max(.01,top(p+x if vz>0 else q-x)-u)) if o is None else(lambda x,u=u,o=o:o-u);mh=max(ob(0),ob(q-p));b.feld((p if vz>0 else q,y,u),X*vz,O,q-p,mh,teil=.2,oben=ob,mass=max(1,mh/1.06))
        if loch:b.M=Matrix.Translation((c-1,0,off[2]-FO[2]));laibung(b,FO,.11);b.M=Matrix()
    else:
        x=-.12;i=0
        while x<T+.12:
            w=b.U(.17,.25);w=T+.12-x if T+.12-x-w<.1 else w;m=x+w/2;hi=top(min(max(m,0),T))-abs(w/2)*STEIG*.0-.03;u=-.10-b.U(0,.07);tl=[(u,hi)] if not(loch and off[0]-.02<m<off[1]+.02) else [(u,off[2]-.0),(off[3]+.0,hi)]
            for p,q in tl:
                if q-p>.04:b.balken((m,-.135-.012*(i%2),p),(m,-.135-.012*(i%2),q),w-.004,.03,'brett',oben=(0,-1,0),n=3,krumm=.0)
            x+=w;i+=1
        for a,e_,u,o in(((0,T,0,None),) if not loch else((0,off[0],0,None),(off[1],T,0,None),(off[0],off[1],0,off[2]),(off[0],off[1],off[3],None))):
            kn=sorted(set([a,e_]+([c] if a<c<e_ else [])))
            for p,q in zip(kn,kn[1:]):
                P=[(p,u),(q,u),(q,top(q) if o is None else o),(p,top(p) if o is None else o)];b.tafel([(x,.03,z) for x,z in P[::-1]],'brett1',0,(.75,.68,.6),b.U(0,3));b.tafel([(x,-.11,z) for x,z in P],'brett0',0,(.4,.36,.3))
        for x in [q for q in np.arange(1,T,1.) if not(loch and abs(q-c)<.7)]+([c-.52,c+.52] if loch else []):b.balken((x,.09,0),(x,.09,top(x)-.02),.14,.14,oben=(0,-1,0),n=3,krumm=0,enden=(0,0))
        b.balken((0,.06,.08),(T,.06,.08),.18,.16,n=6,krumm=0,enden=(0,0))
        if loch:
            b.M=Matrix.Translation((c-1,0,off[2]-FO[2]));laibung(b,FO,.15);b.M=Matrix()
            for x in(off[0]-.05,off[1]+.05):b.balken((x,-.17,off[2]-.05),(x,-.17,off[3]+.1),.11,.05,oben=(0,-1,0),n=2,krumm=0)
            b.balken((off[0]-.14,-.18,off[3]+.06),(off[1]+.14,-.18,off[3]+.06),.06,.13,n=2,krumm=0)
        else:
            z=1.42;b.tafel([(c-.12,-.164,z-.13),(c+.12,-.164,z-.13),(c+.12,-.164,z+.13),(c-.12,-.164,z+.13)],'kohle') # Eulenloch
            for s in(-1,1):b.balken((c+s*.14,-.176,z-.17),(c+s*.14,-.176,z+.17),.055,.045,'balken',oben=(0,-1,0),n=1,krumm=0);b.balken((c-.19,-.182,z+s*.15),(c+.19,-.182,z+s*.15),.055,.05,'balken',n=1,krumm=0)
    n=int(T*2)
    for i in range(n):
        x=(i+.5)*T/n;h=top(x)-T/n/2*STEIG
        if loch and off[0]<x<off[1]:b.kasten_koll((x,0,off[2]/2),(T/n,.24,off[2]));b.kasten_koll((x,0,(off[3]+h)/2),(T/n,.24,max(.05,h-off[3])))
        else:b.kasten_koll((x,0,h/2),(T/n,.24,h))
for T in(4,6,8):
    for art in('fachwerk','bretter'):
        @teil(f'giebel_{art}_{T}','giebel',(T,.24,T/2*STEIG+.35),dict(balken=T//2,lehm=T//2) if art=='fachwerk' else dict(bretter=T,balken=2),text=f'Hausbreite {T} m'+(', Öffnung für fenster in der Mitte bei z=0,75' if T>4 else ''),oeffnung=(T/2-.45,T/2+.45,.75,1.95) if T>4 else None)
        def _(b,T=T,art=art):giebel(b,T,art)
# ================================================================ Vordach, Laube, Schornstein
def vd(x,s,h):
    n=Vector((0,-.42,1)).normalized();q=math.hypot(1,.42);return Vector((x,-s/q*1.,2.86-s*.42/q))+n*h  # s vom Haus weg nach unten
VL=2.75
def vdeck(b,x0,x1,vl,vr):
    PF=lambda x,s,h:vd(x,VL-s,h);decke(b,'schindel',0,VL,12,x0,x1,vl,vr,PF=PF)
    n=12 if b.lod==0 else 5 if b.lod==1 else 1
    for i in range(n):u,o=VL*i/n,VL*(i+1)/n;t=b.U(.6,.82);b.tafel([PF(x1,u,UW),PF(x0,u,UW),PF(x0,o,UW),PF(x1,o,UW)],REIHEN['brett'][i%2],0,(t,t*.95,t*.88),b.U(0,4))
    b.tafel([PF(x0,0,UW+.012),PF(x1,0,UW+.012),PF(x1,VL,UW+.012),PF(x0,VL,UW+.012)],'brett0',0,(.35,.32,.28))
VN=Vector((0,-.42,1)).normalized()
@teil('vordach_feld','vordach',(2,2.6,1.1),dict(bretter=5,balken=2),text='Pultdach vor der Wand, Ausladung 2,55 m, Rähm auf y=-2; Ursprung wie Wandfeld')
def _(b):
    vdeck(b,0,G,1,1)
    for x in(.5,1.5):b.balken(vd(x,.02,.06),vd(x,VL-.05,.06),.11,.12,oben=VN,n=3,krumm=0,enden=(0,1))
    z=vd(0,2*math.hypot(1,.42),0).z;b.balken((0,-2,z-.10),(2,-2,z-.10),.18,.20,n=5,krumm=.0,enden=(0,0));b.balken((0,-.15,vd(0,.15,0).z-.07),(2,-.15,vd(0,.15,0).z-.07),.07,.16,n=3,krumm=0,enden=(0,0))
    p=vd(1,VL/2,.16);b.koll.append(dict(mitte=list(p),mass=[2,VL,.16],dreh=0,neigung=math.degrees(math.atan(.42)),art='dach'))
for sg,se in((1,'l'),(-1,'r')):
    @teil(f'vordach_ende_{se}','vordach',(.45,2.6,1.1),dict(bretter=1,balken=1))
    def _(b,sg=sg):
        global VERS;b.M=Matrix() if sg>0 else MIR;alt=VERS
        if sg<0:VERS=[-q for q in alt]
        vdeck(b,-.42,0,0,1);VERS=alt;b.balken(vd(-.41,-.0,.05),vd(-.41,VL,.05),.045,.24,oben=VN,n=4,krumm=0);z=vd(0,2*math.hypot(1,.42),0).z;b.balken((-.36,-2,z-.10),(0,-2,z-.10),.18,.20,n=2,krumm=0,enden=(1,0));b.balken((-.36,-.15,vd(0,.15,0).z-.07),(0,-.15,vd(0,.15,0).z-.07),.07,.16,n=2,krumm=0,enden=(1,0))
VZ=vd(0,2*math.hypot(1,.42),0).z-.20
@teil('stuetze','stuetze',(.2,.2,round(VZ,2)),dict(balken=2),text='trägt das Vordach, mit zwei Kopfbändern; Fuß auf z=0')
def _(b):
    b.stein((0,0,.03),(.34,.34,.16),rund=.12,n=3,moos=.4,beule=.05);b.balken((0,0,.08),(0,0,VZ),.19,.19,oben=(0,-1,0),n=6,krumm=0)
    for s in(-1,1):b.bogen([Vector((s*(.06+.58*t),0,VZ-.66+.62*t**.72)) for t in np.linspace(0,1,8)],.11,.12,oben=(0,-1,0))
    b.kasten_koll((0,0,VZ/2),(.2,.2,VZ))
@teil('stuetze_rand','stuetze',(.2,.2,round(VZ,2)),dict(balken=2),text='Ende der Laube, Kopfband nur nach +x')
def _(b):
    b.stein((0,0,.03),(.34,.34,.16),rund=.12,n=3,moos=.4,beule=.05);b.balken((0,0,.08),(0,0,VZ),.19,.19,oben=(0,-1,0),n=6,krumm=0);b.bogen([Vector(((.06+.58*t),0,VZ-.66+.62*t**.72)) for t in np.linspace(0,1,8)],.11,.12,oben=(0,-1,0));b.kasten_koll((0,0,VZ/2),(.2,.2,VZ))
@teil('laube_boden','laube',(2,2.1,.6),dict(bretter=5,balken=2,stein=2),text='Dielen vor der Wand von y=-0,25 bis -2,2 auf Steinen')
def _(b):
    dielen(b,0,2,-2.2,-.25,'balken',z=0,d=.05)
    for y in(-2.05,-.45):b.balken((0,y,-.13),(2,y,-.13),.17,.16,n=4,krumm=0,enden=(1,1))
    for x in(.5,1.5):b.stein((x,-2.05,-.60),(.5,.36,.78),rund=.16,n=4,moos=.8,beule=.10)
    b.kasten_koll((1,-1.22,-.1),(2,1.95,.2))
@teil('schornstein_schaft','schornstein',(.95,.95,3),dict(stein=12,lehm=2),text='ein Geschoss, mittig um den Ursprung, geht durch Decke und Dach')
def _(b):schaft(b,.95,0,S)
@teil('schornstein_stueck','schornstein',(.95,.95,1),dict(stein=4,lehm=1),text='1 m Schaft zum Ausgleich, damit der Kopf über den First ragt')
def _(b):schaft(b,.95,0,1.)
def steinkiste(b,w,z0,z1):
    """Fernstufe: vier Flächen mit gebackenem Mauerbild."""
    r=w/2
    for a in range(4):
        R=Matrix.Rotation(a*PI/2,3,'Z');z=z0
        while z<z1-.01:o=min(z1,z+1.5);b.netz([R@Vector(q) for q in((-r,-r,z),(r,-r,z),(r,-r,o),(-r,-r,o))],[[0,1,2,3]],[[(a*.03,1),(a*.03+w/32,1),(a*.03+w/32,1-(o-z)/1.5),(a*.03,1-(o-z)/1.5)]],'mauerfern');z=o
    b.tafel([(-r,-r,z1),(r,-r,z1),(r,r,z1),(-r,r,z1)],'fels')
def schaft(b,w,z0,z1,moos=.1):
    if b.lod==2:steinkiste(b,w+.03,z0,z1);b.kasten_koll((0,0,(z0+z1)/2),(w,w,z1-z0));return
    b.balken((0,0,z0),(0,0,z1),w-.08,w-.08,'lehm',oben=(0,-1,0),n=1,krumm=0,fase=0,enden=(0,0));z=z0;i=0
    while z<z1-.02:
        h=b.U(.19,.29);h=z1-z if z1-z-h<.12 else h
        for a in range(4):
            q=Matrix.Rotation(a*PI/2,4,'Z');alt=b.M;b.M=alt@q;p=-w/2+(.0 if (i+a)%2 else .16)
            while p<w/2-(.16 if (i+a)%2 else 0)-.02:
                e=w/2-(.16 if (i+a)%2 else 0);l=b.U(.24,.42);l=e-p if e-p-l<.15 else l;b.stein((p+l/2,-w/2+.055,z+h/2),(l-.012,.16,h-.014),rund=b.U(.08,.18),n=3,moos=moos,ohne=('+y',),beule=.10);p+=l
            b.M=alt
        z+=h;i+=1
    b.kasten_koll((0,0,(z0+z1)/2),(w,w,z1-z0))
@teil('schornstein_kopf','schornstein',(1.1,1.1,1.75),dict(stein=8),text='über Dach, Abdeckplatten auf vier Steinen')
def _(b):
    schaft(b,.86,0,1.3,.4)
    for x in(-.25,.25):b.stein((x,0,1.36),(.52,1.08,.12),rund=.06,n=4,moos=.8,beule=.05)
    for x in(-.33,.33):
        for y in(-.33,.33):b.stein((x,y,1.51),(.20,.20,.20),rund=.15,n=2,moos=.2)
    b.stein((0,0,1.65),(1.02,.98,.09),rund=.05,n=5,moos=1,beule=.05);b.tafel([(-.3,-.3,1.425),(.3,-.3,1.425),(.3,.3,1.425),(-.3,.3,1.425)],'kohle')
# ================================================================ Ergänzungen für Hallen, Galerien und Speicher
@teil('feld_offen','wandfeld',(2,.24,3),dict(balken=2),text='offenes Feld mit Rähm und Kopfbändern, für Werkstatt und Unterstand')
def _(b):
    b.balken((A-.012,0,2.89),(E+.012,0,2.89),.24,.22,krumm=.0,enden=(0,0),n=5)
    for s in(-1,1):b.bogen([Vector((1+s*(.86-.62*t**1.35),0,2.10+.70*t**.8)) for t in np.linspace(0,1,8)],.12,.14,oben=(0,-1,0))
    b.kasten_koll((1,0,2.89),(1.7,.24,.22))
@teil('galerie_boden','laube',(2,2.1,.25),dict(bretter=5,balken=3),text='Laubengang im Obergeschoss von y=-0,15 bis -2,2, liegt auf Pfosten bei y=-2')
def _(b):
    dielen(b,0,2,-2.2,-.13,'balken',z=0,d=.05)
    for x in(.25,.75,1.25,1.75):b.balken((x,-2.32,-.11),(x,-.1,-.11),.12,.13,n=3,krumm=0,enden=(1,0))
    b.balken((0,-2,-.27),(2,-2,-.27),.20,.20,n=5,krumm=0,enden=(0,0));b.kasten_koll((1,-1.15,-.1),(2,2.1,.2))
@teil('galerie_pfosten','stuetze',(.22,.22,2.64),dict(balken=2),text='trägt den Laubengang, mit zwei Kopfbändern; Fuß auf z=0')
def _(b):
    b.stein((0,0,.03),(.36,.36,.16),rund=.12,n=3,moos=.4,beule=.05);b.balken((0,0,.08),(0,0,2.64),.21,.21,oben=(0,-1,0),n=7,krumm=0)
    for s in(-1,1):b.bogen([Vector((s*(.07+.56*t),0,1.98+.62*t**.72)) for t in np.linspace(0,1,8)],.12,.13,oben=(0,-1,0))
    b.kasten_koll((0,0,1.32),(.22,.22,2.64))
@teil('stuetze_kurz','stuetze',(.2,.2,1.1),dict(balken=1),text='Geländerpfosten der Galerie')
def _(b):
    b.balken((0,0,-.02),(0,0,1.10),.17,.17,oben=(0,-1,0),n=3,krumm=0,enden=(0,1),fase=.14);b.kasten_koll((0,0,.55),(.17,.17,1.1))
@teil('gelaender_seite','gelaender',(1.8,.12,1),dict(balken=1,bretter=1),text='Schmalseite der Galerie, 1,75 m')
def _(b):gel(b,.1,1.76)
@teil('ladebaum','ladebaum',(.3,2.2,1.6),dict(balken=2,eisen=1),text='Kranbalken über dem Speichertor; Ursprung auf der Wandachse, Seil und Haken hängen bei y=-1,55')
def _(b):
    b.balken((0,1.1,0),(0,-1.85,0),.20,.24,n=7,krumm=.0,enden=(1,1));b.bogen([Vector((0,-.12-1.02*t,-1.05+.95*t**.75)) for t in np.linspace(0,1,8)],.15,.15,oben=(1,0,0));b.balken((0,-.16,-1.3),(0,-.16,.0),.18,.10,oben=(0,-1,0),n=3,krumm=0)
    for s in(-1,1):b.tafel([(s*.045-.012*0,-1.68,-.12),(s*.045,-1.42,-.12),(s*.045,-1.42,-.42),(s*.045,-1.68,-.42)][::s],'eisen')
    b.dreh((-.035,-1.55,-.30),[(.02,0),(.13,0),(.105,.02),(.105,.05),(.13,.07),(.02,.07)],'balken0',14,achse=(1,0,0));P=[(0,-1.66,-.30),(0,-1.66,-1.3)];b.rohr([(0,-1.655+.012*math.sin(q*9),-.30-1.75*q) for q in np.linspace(0,1,7)],.016,'korb',6)
    b.rohr([(0,-1.445,-.30),(0,-1.30,-1.5),(0,-.95,-2.9),(0,-.42,-3.6)],.015,'korb',6);b.rohr([(0,-1.655+.09*math.sin(a),-2.16+.09*math.cos(a)) for a in np.linspace(0,4.4,11)],lambda q:.017*(1-.5*q),'eisen',6)
# ================================================================ Anschlusspunkte je Gruppe (Ort in Blenderachsen, passende Gruppen)
AN=dict(knoten=lambda t:[((0,0,0),'unten','sockelknoten knoten'),((0,0,t['masse'][2]),'oben','knoten dachtraufe'),((K,0,0),'+x','wandfeld wandfeld_halb gelaender'),((-K,0,0),'-x','wandfeld wandfeld_halb gelaender'),((0,K,0),'+y','wandfeld wandfeld_halb gelaender'),((0,-K,0),'-y','wandfeld wandfeld_halb gelaender')],
 wandfeld=lambda t:[((0,0,0),'links','knoten'),((t['masse'][0],0,0),'rechts','knoten'),((t['masse'][0]/2,0,0),'unten','sockelfeld wandfeld boden'),((t['masse'][0]/2,0,3),'oben','wandfeld dachtraufe giebel boden')]+([(((t['oeffnung'][0]+t['oeffnung'][1])/2,0,t['oeffnung'][2]),'oeffnung','fenster laden' if t['oeffnung'][2]>.1 else 'tuer')] if t.get('oeffnung') else []),
 sockelfeld=lambda t:[((0,0,0),'links','sockelknoten'),((2,0,0),'rechts','sockelknoten'),((1,0,0),'oben','wandfeld')],sockelknoten=lambda t:[((0,0,0),'oben','knoten'),((.25,0,0),'+x','sockelfeld'),((-.25,0,0),'-x','sockelfeld'),((0,.25,0),'+y','sockelfeld'),((0,-.25,0),'-y','sockelfeld')],
 boden=lambda t:[((0,0,0),'ecke','boden wandfeld'),((t['masse'][0],0,0),'+x','boden wandfeld'),((0,t['masse'][1],0),'+y','boden wandfeld')],
 dachfeld=lambda t:[((0,0,0),'unten','dachtraufe dachfeld dachfeld_doppelt'),((0,1,1.2),'oben','dachfeld dachfirst dachfeld_doppelt'),((0,0,0),'-x','dachfeld dachortgang'),((2,0,0),'+x','dachfeld dachortgang')],dachfeld_doppelt=lambda t:[((0,0,0),'unten','dachtraufe dachfeld'),((0,2,2.4),'oben','dachfeld dachfirst'),((0,0,0),'-x','dachfeld dachortgang'),((2,0,0),'+x','dachfeld dachortgang')],
 dachtraufe=lambda t:[((1,0,0),'unten','wandfeld'),((0,0,0),'oben','dachfeld dachfeld_doppelt'),((0,0,0),'-x','dachtraufe dachortgang'),((2,0,0),'+x','dachtraufe dachortgang')],dachfirst=lambda t:[((0,0,0),'unten','dachfeld'),((0,0,0),'-x','dachfirst'),((t['masse'][0],0,0),'+x','dachfirst')],dachortgang=lambda t:[((0,0,0),'innen','dachfeld dachtraufe giebel')],
 giebel=lambda t:[((t['masse'][0]/2,0,0),'unten','wandfeld'),((0,0,0),'links','knoten'),((t['masse'][0],0,0),'rechts','knoten')]+([((t['masse'][0]/2,0,t['oeffnung'][2]),'oeffnung','fenster laden')] if t.get('oeffnung') else []),
 vordach=lambda t:[((1,0,0),'wand','wandfeld'),((0,-2,0),'stuetze','stuetze'),((0,0,0),'-x','vordach'),((2,0,0),'+x','vordach')],stuetze=lambda t:[((0,0,0),'unten','laube sockelknoten'),((0,0,t['masse'][2]),'oben','vordach'),((.1,0,0),'+x','gelaender'),((-.1,0,0),'-x','gelaender')],laube=lambda t:[((1,0,0),'wand','sockelfeld wandfeld'),((0,-2,0),'stuetze','stuetze'),((0,0,0),'-x','laube'),((2,0,0),'+x','laube')],
 gelaender=lambda t:[((0,0,0),'links','stuetze knoten'),((t['masse'][0],0,0),'rechts','stuetze knoten')],treppe=lambda t:[((0,0,0),'unten','boden'),((0,0,3),'oben','boden')],aussentreppe=lambda t:[((1,0,0),'oben','sockelfeld laube')],schornstein=lambda t:[((0,0,0),'unten','schornstein boden'),((0,0,t['masse'][2]),'oben','schornstein')],
 fenster=lambda t:[((0,0,0),'oeffnung','wandfeld giebel'),((0,0,0),'laden','laden')],laden=lambda t:[((0,0,0),'fenster','fenster')],tuer=lambda t:[((0,0,0),'drehachse','wandfeld')])
AN['wandfeld_halb']=AN['wandfeld']
def baue(namen,ordner='Teile',tab=TEILE,ao=True,extra=lambda n:{}):
    for n in namen:
        st=[]
        for l in range(3):
            b=Bau(n,l);tab[n]['f'](b);N=b.fertig();st.append(verdeckung(N,16 if l<2 else 10) if ao else N)
            if l==0:koll=b.koll
        sichern(n,st,koll);fbx(f'{ZIEL}/{ordner}/{n}.fbx',n,st,koll);co=st[0].co;print('TEIL',n,[len(q) for q in st],'von',co.min(0).round(2).tolist(),'bis',co.max(0).round(2).tolist(),flush=True)
def wahl(tab):
    a=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [];i,m=0,1
    if '--teil' in a:k=a.index('--teil');i,m=map(int,a[k+1].split('/'));a=a[:k]+a[k+2:]
    return [n for n in tab if not a or any(n==q or(q.endswith('*') and n.startswith(q[:-1])) for q in a)][i::m]
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True);baue(wahl(TEILE))
