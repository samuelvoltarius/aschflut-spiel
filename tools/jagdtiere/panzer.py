"""Glutpanzer. Der Rücken trägt überlappende, hohl gewölbte Schichten."""
from form import *

haut=0x493733
schwarz=0x24232b
eisen=0x515263
grat=0x85756b
bronze=0xad6441
gold=0xe6a45e
lavamund=0x4d1820
naht=c(0xf6500b,.47)
glut=c(0xff7c0e,.85)
feuer=c(0xffaf22,.96)
asche=c(0xa63713,.123)
kupfer=c(0xda6831,.084)
elfen=0xf5c794

def panzer(klein=False):
    m=Modell(0,klein)
    m.gelenk('rumpf',(0,1.05,.54))
    m.gelenk('brust',(0,1.18,-.513))
    m.gelenk('hals',(0,1.217,-.745))
    m.gelenk('kopf',(0,1.268,-1.03))
    m.gelenk('kiefer',(0,1.038,-1.126))
    schwanz=[(0,1.03,.878),(.008,.956,1.435),(.022,.769,1.958),(.069,.726,2.529),(.16,.937,3.012)]
    m.achse('schweif',*schwanz)
    for s,k in SEITEN:
        m.gelenk('ohr'+k,(s*.388,1.327,-1.12))
        m.achse('vor'+k,(s*.556,1.241,-.63),(s*.941,.84,-.396),(s*.995,.45,-.805),(s*1.014,.182,-.879))
        m.achse('hinter'+k,(s*.547,1.069,.696),(s*.963,.833,.387),(s*.924,.441,.895),(s*.916,.171,.874))
    m.rohr([('rumpf',.285),('brust',.704)],[(0,1.,1.372,.084,.085),(0,1.047,1.277,.347,.319),
        (0,1.098,1.046,.59,.488),(0,1.102,.749,.691,.592),(0,1.131,.35,.756,.649),
        (0,1.142,.022,.787,.687),(0,1.163,-.413,.809,.683),(0,1.173,-.684,.711,.603),
        (0,1.202,-.878,.498,.451),(0,1.219,-1.04,.251,.264)],haut,HAUT,n=24,fein=3,
        form=.881,verlauf=[schwarz,0x56332d,0x4a2d2b,0x552c26,schwarz],
        licht=lambda u,x,y:.96+.12*y+.18*np.sin(u*48))
    m.rohr([('brust',.18),('hals',.51),('kopf',.92)],[(0,1.142,-.521,.605,.593),
        (0,1.163,-.713,.592,.571),(0,1.176,-.891,.471,.472),(0,1.198,-1.019,.367,.454),
        (0,1.193,-1.251,.379,.326)],haut,HAUT,n=18,fein=2,verlauf=[schwarz,0x72352e,asche,0x6a2f28])
    for s,k in SEITEN:
        lauf(m,s,k,True)
        lauf(m,s,k,False)
        kehle(m,s,k)
    schuppen(m)
    maul(m)
    schwanzkeule(m,schwanz)
    risse(m)
    return m

def risse(m):
    # Verzweigte Glutbänder auf der Front der Schilde. Die Kurven werden am
    # zugehörigen Knochen projiziert, damit sie auch im Lauf auf der Platte liegen.
    for s,k in SEITEN:
        def zeichne(punkte,staerke,farbe=glut):
            gang=[]
            def fertig():
                if len(gang)>2:m.strich(knochen,gang,staerke,farbe,n=6)
            for h,(x,y) in enumerate(punkte):
                if not h:continue
                a,b=punkte[h-1]
                for t in ((0,.25,.5,.75,1) if h==1 else (.25,.5,.75,1)):
                    p=punkt(s*(a*(1-t)+x*t),b*(1-t)+y*t,.003)
                    if p is None or gang and abs(p[2]-gang[-1][2])>.125:
                        fertig();gang=[]
                    if p is not None:gang.append(p)
            fertig()
        knochen='vor'+k+'0'
        punkt=m.vorderseite(knochen)
        zeichne([(.659,1.368),(.774,1.308),(.881,1.267),(.932,1.277),(1.107,1.216)],.023,feuer)
        zeichne([(.709,1.189),(.819,1.124),(.887,1.11),(.95,1.064),(1.178,1.019)],.026)
        zeichne([(.873,1.112),(.894,1.168),(.973,1.213)],.013,naht)
        zeichne([(.846,.919),(.948,.881),(1.066,.876),(1.126,.817)],.019)
        knochen='vor'+k+'1'
        punkt=m.vorderseite(knochen)
        zeichne([(.942,.751),(1.029,.714),(1.129,.714),(1.22,.753)],.018)
        zeichne([(.937,.531),(.995,.522),(1.034,.497),(1.171,.513)],.014,naht)
        knochen='kopf'
        punkt=m.vorderseite(knochen)
        zeichne([(.095,1.329),(.157,1.357),(.184,1.417),(.267,1.461),(.418,1.558)],.016,feuer)
        zeichne([(.18,1.416),(.131,1.508),(.079,1.523),(.042,1.694)],.012,glut)
        zeichne([(.313,1.319),(.434,1.281),(.418,1.219),(.447,1.16)],.016)
        # Schmale, nach außen gerichtete Schwefelsporne am stumpfen Rand.
        m.nutze(BOSS|ELITE)
        m.rohr('vor'+k+'0',[(.731*s,1.365,-.889,.047,.061),(.853*s,1.352,-.922,.054,.047),
               (1.049*s,1.321,-.963,.035,.038),(1.271*s,1.309,-.922,.002,.003)],
                bronze,HORN,quer=Y,n=10,fein=2,verlauf=[bronze,glut,feuer,0xf5c794])
        m.nutze()

def schild(m,b,p,q,h,quer,r,d,farbe=eisen,*,breit=True,fein=1,rand=bronze,glueht=False):
    # Die Oberseite wölbt sich flach von der Handkante zum Grat.
    farbe=c(farbe)
    p,q,h,quer=map(np.asarray,(p,q,h,quer))
    normal=unit(np.cross(unit(h-p),quer))
    if breit:
        liste=[(*p,r*.53,d*.38),(*mix(p,q,.44),r*.874,d*.85),(*q,r,d),
               (*mix(q,h,.68),r*.738,d*.746),(*mix(q,h,.86),r*.385,d*.457),(*h,r*.046,d*.07)]
    else:
        liste=[(*p,r*.57,d*.46),(*q,r,d),(*mix(q,h,.588),r*.561,d*.72),(*h,r*.021,d*.049)]
    m.rohr(b,liste,farbe,PLATTE,quer=quer,n=10 if breit else 8,fein=fein,form=.75,ader=.289,wulst=.194,
        verlauf=[schwarz,tint(farbe,.738),farbe,tint(farbe,1.127),rand],
        licht=lambda u,x,y:.861+.163*y+.136*abs(x)**4)
    if glueht:
        # Der Rand läuft um beide unteren Ecken.
        for s in (-1,1):
            m.strich(b,[p,q+quer*s*r*.982+normal*d*.21,mix(q,h,.661)+quer*s*r*.69+normal*d*.17,h],
                d*.18,glut,KRISTALL,n=5)
def schuppen(m):
    # Um den Rumpf gezogene Schuppen. Die breiten, glatten Flächen lassen die
    # darunter liegenden Schlackefugen und die abstehenden Grate lesbar.
    def basis(z):
        xs=[-.978,-.666,-.336,.02,.401,.74,1.09,1.346]
        return stufen(np.interp(z,xs,np.linspace(0,1,len(xs))),[
            (1.213,.487,.434),(1.159,.73,.604),(1.163,.818,.695),(1.146,.799,.69),
            (1.132,.757,.632),(1.107,.688,.591),(1.078,.545,.462),(1.016,.36,.33)])
    def flaeche(z,a,d=0):
        y,r,h=basis(z)
        return v((r+d)*sin(a),y+(h+d)*cos(a),z)
    def gewicht(z):return ('brust','rumpf',smooth((z+.36)/.932))
    for j in range(7):
        z=-.817+j*.307
        b=gewicht(z)
        m.strich(b,[flaeche(z+.067,a,.031) for a in np.linspace(-1.78,1.78,17)],.051 if j<5 else .039,naht,n=7)
        for i in range(-2,3):
            a=.57*i
            qx=v(cos(a),-sin(a),0)
            qy=v(sin(a),cos(a),0)
            r=(.29 if i==0 else .266) * (1.-.096*max(0,j-3))
            p=flaeche(z-.208,a,-.061)
            q=flaeche(z+.005,a,.072)
            h=flaeche(z+.344,a,.167 if i else .24)
            h+=qy*(.03*cos(7*z+i))
            farbe=[0x5d5c6e,0x565466,0x464657][abs(i)]
            schild(m,b,p,q,h,qx,r,.132 if i==0 else .107,farbe,fein=2 if i==0 else 1,rand=0xa2694b,glueht=i!=0 and (j+abs(i))%2==0)
            if i==0:
                grat=m.gelenk('grat'+str(j-1),q) if j in (1,2,3) else b
                m.nutze(BOSS|ELITE|SCHWER,HEIL if j in (1,2,3) else IMMER)
                hoch=(.381,.674,.774,.603,.417,.289,.218)[j]
                spitze=q+v(0,hoch,.16+.309*hoch)
                m.blatt(grat,p+Y*.09,q+v(0,.162,.09),spitze,.159,.137,0x434251,PLATTE,
                    n=9,fein=2,form=.761,ader=.48,spitze=kupfer)
                for s in (-1,1):
                    m.strich(grat,[p+Y*.079,q+v(s*.129,.151,.02),mix(q,spitze,.519)+X*s*.098,spitze],
                       .021,glut,fein=2)
                if j in (1,2,3):
                    m.nutze(BOSS|ELITE|SCHWER,BRUCH)
                    m.blatt(b,p,q+Y*.156,q+v(.072,.286,.118),.129,.134,asche,PLATTE,spitze=feuer,n=7)
                m.nutze(NAH|FERN,HEIL if j in (1,2,3) else IMMER)
                m.zahn(grat,q,mix(q,h,.71)+Y*.111,h+v(0,.174,.144),.108,eisen,PLATTE,spitze=bronze)
                m.nutze()
            elif abs(i)==1:
                m.nutze(BOSS|ELITE|FERN)
                s=np.sign(i)
                d=h+qy*(.194 if j<4 else .076)+v(.05*s,0,.097)
                m.blatt(b,p,q+qy*.117,d,.112,.079,0x676371,PLATTE,n=8,spitze=bronze,quer=qx,fein=2)
                m.strich(b,[p,q+qy*.178,d],.021,naht,n=5)
                m.nutze()
    for s,k in SEITEN:
        for i in range(7):
            z=-.67+.27*i
            b=gewicht(z)
            a=s*1.55
            p=flaeche(z-.12,a,.003)
            q=flaeche(z,a,.086)
            d=flaeche(z+.286,a+.16*s,.117)
            schild(m,b,p,q,d,-Y*s,.157,.093,0x634844,breit=False,rand=bronze)
            m.strich(b,[p,q+v(.083*s,-.112,0),d],.028,naht,n=5)
        for i in range(6):
            z=-.639+i*.292
            b=gewicht(z)
            p=flaeche(z-.129,s*1.894,-.014)
            q=flaeche(z,s*1.972,.04)
            h=flaeche(z+.22,s*2.166,.084)
            schild(m,b,p,q,h,-Y*s,.135,.071,0x4b3938,breit=False,rand=0x895244)
def kehle(m,s,k):
    for i in range(5):
        h=i/4
        p=mix(v(.063*s,.894,-1.116),v(.075*s,.588,-.675),h)
        q=p+v(.143*s,.004,-.026)
        d=q+v(.241*s,.105,.061)
        b=('hals','brust',smooth(h+.02))
        m.blatt(b,p,q,d,.081,.068,0x723c32,HORN,quer=Y,n=8,spitze=kupfer,form=.716)
        m.strich(b,[p-v(0,.057,0),q-v(0,.055,.02),d],.026,glut,n=6)
    for j in range(4):
        p=v(.38*s,1.183-j*.094,-1.081)
        q=p+v(s*.124,.028,.044)
        d=p+v(.238*s,.123,.208)
        schild(m,'hals',p,q,d,-Y*s,.106,.066,0x65525a,breit=False,rand=bronze)
def lauf(m,s,k,vorn):
    basis=('vor' if vorn else 'hinter')+k
    a,b,d,e=[basis+str(i) for i in range(4)]
    w,x,y,z=[m.knochen[key] for key in (a,b,d,e)]
    g='brust' if vorn else 'rumpf'
    h=.332 if vorn else .349
    m.rohr([(g,.056),(a,.254),(a,.369),(b,.531),(b,.683),(d,.801),(e,1.)],[
        (*np.add(w,(-s*.166,.328,.017)),h*.44,h*.49),(*np.add(w,(-s*.068,.2,0)),h*.861,h*.88),
        (*w,h,h*.992),(*mix(w,x,.53),h*.931,h*.931),(*x,h*.774,h*.873),
        (*mix(x,y,.442),h*.741,h*.84),(*mix(x,y,.825),.177,.198),(*y,.172,.181),
        (*mix(y,z,.606),.155,.162),(*z,.185,.168),(*np.add(z,(0,-.077,-.026)),.151,.113)],
        haut,HAUT,quer=X,n=15,fein=2,form=.866,
        verlauf=[schwarz,0x67423b,0x503839,0x58312e,0x473135,schwarz])
    # Schulterplatten schützen den Ansatz, bleiben beim Abstoßen aber auf dem Oberarm.
    for i in range(4):
        t=i/3
        p=mix(w,x,.14+.61*t)+v(.041*s,.132,-.118)
        q=p+v(s*(.161-.051*t),.105-.121*t,.126)
        l=q+v(s*(.18-.053*t),.191-.117*t,.296-.07*t)
        schild(m,a,p,q,l,v(.54,-s*.839,0),.267-.057*t,.134,0x5d565e,fein=2,rand=kupfer,glueht=i<3)
        if i<2 and vorn:
            m.nutze(BOSS|ELITE|SCHWER)
            m.zahn(a,q,q+v(.174*s,.163,.008),q+v(.353*s,.333-.096*i,.156),
                   .124,eisen,PLATTE,n=9,fein=2,spitze=bronze)
            m.nutze()
    # Nach vorn gewandte Schilde mit versetzten glühenden Kanälen. Sie drehen
    # am Oberarm mit, statt beim Stemmen am Brustkorb haften zu bleiben.
    for j in range(4):
        t=j/3
        h0=mix(w,x,.197+.732*t)
        p=h0+v(-.057*s,.106,-.193)
        q=h0+v(.095*s,.026,-.289+.032*t)
        l=h0+v((.388-.056*t)*s,.079-.178*t,-.161)
        schild(m,a,p,q,l,Y*(-s),.139-.036*t,.088,0x534c54,fein=2,rand=kupfer)
        m.strich(a,[p-v(0,.039,0),q-v(.021*s,.089,.059),l+v(-.016*s,-.057,-.039)],.022,glut,fein=2)
    if vorn:
        m.blatt(a,w+v(0,.183,-.192),w+v(.247*s,.165,-.268),x+v(.383*s,.476,-.299),.116,.079,
                0x66505a,PLATTE,quer=Y,n=9,fein=2,spitze=kupfer,ader=.38)
    for i in range(3):
        q=mix(x,y,.24+.26*i)+v(s*(.196-.021*i),0,-.08)
        schild(m,b,q+v(-s*.092,.124,-.151),q,q+v(.137*s,.046,.183),-Y*s,.133,.079,0x51474c,breit=False,
               rand=bronze)
    for i in range(2):
        p=mix(y,z,.097+i*.43)+v(0,.039,-.111)
        m.blatt(d,p,p+v(0,-.063,-.076),p+v(0,-.176,-.085),.147,.062,eisen,PLATTE,n=10,spitze=bronze)
    # Zehenballen und drei frei geformte Krallen samt seitlichem Sporn.
    m.rohr(e,[(*np.add(z,(0,.032,0)),.141,.135),(*np.add(z,(0,-.013,-.064)),.217,.22),
             (*np.add(z,(0,-.104,-.082)),.237,.227),(z[0],.002,z[2]-.083,.186,.192)],
            haut,HAUT,n=13,fein=1,sohle=True,form=.82)
    for i in (-1,0,1):
        p=z+v(.117*i,-.039,-.125)
        q=z+v(.172*i,-.069,-.261+.043*abs(i))
        h=z+v(.194*i,.013-z[1],-.49+.078*abs(i))
        m.rohr(e,[(*p,.083,.061),(*q,.094,.069),(*mix(q,h,.492),.076,.042),(*mix(q,h,.813),.032,.023),
                  (*h,.004,.004)],0x795044,HORN,n=10,fein=2,verlauf=[0x533536,0x463539,0xa47555,elfen])
        m.strich(e,[p+Y*.052,q+Y*.062,mix(q,h,.511)+Y*.034],.013,naht,n=5)
    m.zahn(e,z+v(s*.12,0,.068),z+v(s*.224,-.025,.107),z+v(s*.32,-.13,.089),.054,bronze,n=7)


def maul(m):
    m.rohr('kopf',[(0,1.289,-.912,.357,.309),(0,1.324,-1.041,.46,.39),
            (0,1.327,-1.196,.476,.346),(0,1.279,-1.352,.441,.288),
            (0,1.221,-1.503,.356,.226),(0,1.193,-1.621,.314,.204),
            (0,1.147,-1.741,.29,.162),(0,1.095,-1.811,.214,.112),(0,1.048,-1.857,.092,.081)],
           eisen,HAUT,n=21,fein=3,form=.75,verlauf=[schwarz,0x6a4940,0x653d35,0x493031,0x382934])
    m.rohr('kiefer',[(0,1.115,-1.029,.251,.13),(0,1.029,-1.203,.387,.166),
            (0,.933,-1.413,.369,.135),(0,.882,-1.633,.286,.111),(0,.886,-1.755,.199,.085),
            (0,.919,-1.805,.091,.052)],haut,HAUT,n=16,fein=2,form=.742,verlauf=[schwarz,0x704237,0x663425,schwarz])
    m.rohr('kiefer',[(0,1.114,-1.123,.262,.074),(0,1.071,-1.267,.359,.079),(0,1.022,-1.413,.34,.051),
               (0,.974,-1.637,.271,.031),(0,.949,-1.788,.197,.028)],naht,KRISTALL,n=15,fein=2,
               verlauf=[glut,naht,0x6e171c,0x491821])
    m.rohr('kopf',[(0,1.138,-1.122,.284,.064),(0,1.082,-1.341,.37,.031),
               (0,1.042,-1.477,.311,.043),(0,.998,-1.641,.278,.021),(0,.979,-1.789,.189,.029)],
           asche,KRISTALL,n=12,fein=2,verlauf=[glut,0x943124,0x371525])
    m.ei('kopf',(0,1.119,-1.134),(.27,.196,.181),naht,KRISTALL,n=13)
    m.rohr('kiefer',[(0,1.091,-1.217,.107,.041),(0,1.102,-1.337,.142,.043),
                 (0,1.045,-1.509,.091,.029),(0,1.01,-1.687,.036,.012)],0x7f2426,HAUT,n=10,
           verlauf=[naht,0x921e26,0x59302d],fein=2)
    for j in range(-2,3):
        p=v(j*.069,.991+.009*abs(j),-1.812+.018*abs(j))
        m.zahn('kopf',p,p+v(0,-.034,-.012),p+v(0,-.074,.015),.026,bronze,HORN,n=7,spitze=elfen)
    for s,k in SEITEN:
        # Oberkiefer mit längstem Fangzahn hinter dem Nasenrücken.
        for j in range(6):
            t=j/5
            p=mix(v(.373*s,1.102,-1.24),v(.234*s,1.033,-1.778),t)
            p+=v(.035*s*sin(pi*t),0,0)
            q=p+v(.021*s,-.073,-.026)
            h=p+v(.02*s,-.139-.095*(j==4),.012)
            m.zahn('kopf',p,q,h,.039+.011*(j==4),bronze,HORN,n=7,spitze=elfen)
        p=v(.256*s,.901,-1.701)
        m.zahn('kiefer',p,p+v(.069*s,.119,-.061),p+v(.057*s,.236,-.12),.071,bronze,HORN,n=8,spitze=elfen,fein=2)
        m.strich('kiefer',[v(.383*s,1.021,-1.181),v(.366*s,.993,-1.373),v(.316*s,.939,-1.563),
                  v(.24*s,.941,-1.75),v(.085*s,.938,-1.795)],.033,glut,fein=2)
        p=v(.344*s,1.386,-1.478);richtung=unit(v(s*.642,.061,-1))
        m.ei('kopf',p,(.137,.085,.081),0x24151b,HAUT,richtung=richtung,n=15,lat=7)
        q=p+richtung*.052
        m.ei('kopf',q,(.105,.043,.049),feuer,AUGE,richtung=richtung,n=14,lat=7)
        m.ei('kopf',q+richtung*.044,(.013,.044,.008),0x481917,AUGE,richtung=richtung,n=8,lat=6)
        m.ei('kopf',q+richtung*.054+v(-.018*s,.014,0),(.009,.009,.006),c(0xffffef,1),AUGE,n=6,lat=4)
        m.rohr('kopf',[(.137*s,1.387,-1.603,.061,.041),(.288*s,1.461,-1.52,.109,.094),
                  (.435*s,1.507,-1.405,.137,.103),(.49*s,1.529,-1.245,.108,.122),
                  (.544*s,1.605,-1.102,.021,.031)],eisen,PLATTE,form=.698,n=11,fein=2,
               verlauf=[bronze,0x6c5453,0x655867,0x9f6a4f])
        m.strich('kopf',[v(.223*s,1.403,-1.587),v(.301*s,1.427,-1.576),v(.408*s,1.479,-1.499),
              v(.519*s,1.467,-1.354)],.019,glut,fein=2)
        nase=v(.157*s,1.173,-1.859)
        luft=unit(v(.38*s,.304,-1))
        m.ei('kopf',nase,(.079,.043,.027),0x543837,HAUT,richtung=luft,quer=v(1,s*.56,0),n=12,lat=7,rau=.35)
        m.ei('kopf',nase+luft*.022,(.058,.019,.017),0x170e19,HAUT,richtung=luft,quer=v(1,s*.56,0),n=11,lat=6)
        m.strich('kopf',[nase+v(-.009*s,-.014,-.035),nase+v(.025*s,-.001,-.034),
                  nase+v(.054*s,.023,-.019)],.008,asche,n=5)
        m.strich('kopf',[v(.071*s,1.111,-1.896),v(.152*s,1.114,-1.874),v(.257*s,1.142,-1.81),
                  v(.349*s,1.223,-1.546)],.012,kupfer,n=6,fein=2)
        for j in range(4):
            t=j/3
            p=mix(v(.341*s,1.281,-1.476),v(.247*s,1.125,-1.686),t)
            q=p+v(.085*s,-.041,.12)
            h=q+v(.077*s,.064-.061*t,.184)
            schild(m,'kopf',p,q,h,-Y*s,.081,.049,0x674841,breit=False,rand=bronze)
        for j in range(4):
            t=j/3
            p=mix(v(.364*s,1.416,-1.368),v(.353*s,1.066,-1.286),t)
            q=p+v((.187-.038*t)*s,.049,.142)
            h=q+v((.246-.092*t)*s,.218-.315*t,.212+.111*t)
            schild(m,'ohr'+k,p,q,h,-Y*s,.139-.038*t,.102,0x595664,fein=2,rand=bronze)
            m.strich('ohr'+k,[p,q+v(.021*s,-.084,-.057),
                   mix(q,h,.547)+v(.047*s,-.061,-.044),h],.017,naht,n=6,fein=2)
        for j in range(3):
            p=v(s*(.19-.04*j),.829,-1.49-.097*j)
            m.blatt('kiefer',p,p+v(s*.021,-.078,.034),p+v(s*.009,-.196-.034*j,.093),
                .07,.054,0x8e503d,HORN,n=7,spitze=kupfer)
        m.nutze(BOSS|ELITE|SCHWER)
        m.rohr('kopf',[(s*.295,1.491,-1.311,.121),(s*.401,1.594,-1.286,.155),
                (s*.464,1.72,-1.199,.132),(s*.583,1.825,-1.048,.09),
                (s*.673,1.972,-.932,.043),(s*.738,2.139,-.891,.004)],
               eisen,HORN,quer=Z,n=11,fein=2,form=.776,verlauf=[schwarz,0x7d5646,0xb47c51,0xe6b079])
        m.strich('kopf',[v(.314*s,1.552,-1.387),v(.461*s,1.673,-1.327),v(.534*s,1.803,-1.213),
                   v(.683*s,1.971,-.968)],.026,glut,fein=2)
        m.nutze()
    for j in range(4):
        t=j/3
        p=mix(v(0,1.153,-1.836),v(0,1.578,-1.241),t)
        q=p+v(0,.141,.095)
        h=p+v(0,.286+.056*t,.303)
        schild(m,'kopf',p,q,h,X,.151+.083*t,.107,eisen,fein=2,rand=bronze,glueht=True)
    m.nutze(BOSS|FERN|ELITE)
    m.zahn('kopf',v(0,1.273,-1.652),v(0,1.45,-1.783),v(0,1.691,-1.831),.11,eisen,HORN,
            n=11,spitze=kupfer,fein=2)
    m.nutze()

def schwanzkeule(m,knoten):
    achse=['schweif'+str(i) for i in range(len(knoten))]
    m.rohr([('rumpf',0),(achse[0],.124),(achse[1],.352),(achse[2],.548),(achse[3],.765),(achse[4],.94)],[
        (0,1.082,.679,.514,.473),(0,1.031,.978,.467,.388),(0,1.013,1.202,.383,.333),
        (.008,.953,1.434,.316,.291),(.02,.848,1.688,.275,.24),(.023,.769,1.952,.231,.206),
        (.04,.72,2.223,.184,.174),(.069,.726,2.529,.154,.139),(.1,.799,2.773,.122,.126),
        (.16,.937,3.012,.108,.124),(.205,1.014,3.231,.04,.063)],haut,HAUT,n=15,fein=2,
        verlauf=[schwarz,0x754334,0x4d302c,asche,0x5a3833])
    for j in range(9):
        u=(j+.21)/9
        q=stufen(u,knoten)
        t=u*4;k=int(t)
        b=(achse[k],achse[k+1],t-k)
        r=.371-.247*u
        for s in (-1,0,1):
            a=s*1.168
            d=v(sin(a),cos(a),0)
            p=q+d*r*.674-Z*.087
            z=q+d*r*1.035
            h=q+d*r*1.286+v(0,.058+.142*max(0,u-.53),.293-.052*u)
            schild(m,b,p,z,h,v(cos(a),-sin(a),0),r*.784,r*.308,0x60545b,breit=False,rand=bronze)
            if s==0:
                m.zahn(b,z,z+v(0,r*.474,.116),h+v(0,r*.366,.014),r*.327,0x7b5548,PLATTE,n=7,spitze=kupfer)
        m.strich(b,[q+v(r*sin(a),r*cos(a),.088) for a in np.linspace(-1.831,1.831,9)],r*.106,naht,n=5)
    b=achse[-1]
    m.nutze(BOSS|ELITE|SCHWER)
    for j in range(6):
        a=j*pi/3
        p=v(.153,.927,2.971)
        q=p+v(.119*sin(a),.147*cos(a)+.082,.151)
        d=q+v(.214*sin(a),.207*cos(a)+.079,.243)
        m.blatt(b,p,q,d,.119,.101,0x674d4a,PLATTE,n=9,fein=2,quer=v(cos(a),-sin(a),0),spitze=bronze)
        m.strich(b,[p,q+v(.107*sin(a),.093*cos(a),0),d],.024,glut,fein=2)
    m.nutze()
    m.zahn(b,v(.147,.922,2.961),v(.212,1.078,3.222),v(.27,1.438,3.607),.143,0x954c39,HORN,
        n=10,fein=2,spitze=kupfer)

