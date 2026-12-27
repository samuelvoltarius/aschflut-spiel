"""Kolkrabe. Einzelne Hand- und Armschwingen überlappen sich beim Anlegen."""
from formen import *
tinte=0x202431
russ=0x171b22
korn=0x2a3039
stahl=0x384051
flaum=0x323441
blau=0x33394d
grau=0x414348
schnabel=0x28272b
krallen=0x2d2926

def rabe(m,stufe):
    # Schulter, Elle und Hand liegen in der Bindepose am ausgebreiteten Flügel.
    m.gelenk('rumpf',(0,.203,0))
    m.gelenk('hals',(0,.23,-.074))
    m.gelenk('kopf',(0,.302,-.146))
    m.gelenk('kiefer',(0,.296,-.189))
    m.gelenk('schwanz',(0,.187,.119))
    for s,k in SEITEN:
        m.achse('flug'+k,(s*.062,.236,-.063),(s*.208,.238,.023),(s*.414,.219,-.091))
        m.achse('bein'+k,(s*.04,.179,.037),(s*.049,.101,.078),(s*.055,.012,.007))
    m.rohr('rumpf',[(0,.251,-.147,.038,.045),(0,.224,-.111,.068,.081),
           (0,.213,-.052,.083,.093),(0,.207,.007,.084,.085),(0,.203,.065,.069,.061),
           (0,.189,.124,.05,.04),(0,.161,.179,.019,.016)],russ,FEDER,quer=X,n=22,fein=3,
           verlauf=[korn,tinte,0x272935,russ,tinte,0x262a34],licht=lambda t,x,y:.901+.172*y)
    m.rohr([('rumpf',.088),('hals',.484),('kopf',.978)],
        [(0,.224,-.077,.072,.076),(0,.243,-.108,.066,.071),(0,.277,-.127,.059,.069),
         (0,.31,-.141,.053,.054),(0,.338,-.163,.031,.033)],tinte,FEDER,n=17,fein=3,quer=X,
        verlauf=[0x272934,0x272a34,blau,tinte])
    if not m.fern:
        # Zottige Kehlfedern und ein unregelmäßiger Kragen.
        for j in range(3):
            for i in range(-4,5):
                x=.0121*(i+.33*(j%2));a=abs(x/.064)
                p=v(x*.782,.299-.019*j-.016*a,-.173+.037*a*a)
                q=v(x,.269-.019*j-.012*a,-.185+.041*a*a+.005*j)
                h=v(x*1.173,.235-.019*j-.016*a-m.rng.uniform(0,.019),-.177+.045*a*a+.007*j+m.rng.uniform(-.005,.003))
                m.haar(('hals','rumpf',.142+j*.245),p,q,h,.0161,.0082,tint(korn,m.rng.uniform(.79,1.033)),X,FEDER)
        for s,k in SEITEN:
            for j in range(8):
                t=j/7
                p=v(s*(.052+.017*t),.308-.074*t,-.147+.021*t)
                q=p+v(.008*s,-.011,.032)
                h=q+v(.001*s,-.012+.006*sin(4*j),.045)
                m.haar(('hals','rumpf',t*.364),p,q,h,.0116,.0063,tint(blau,.837-.119*t),Y,FEDER)
        # Sanft über den Rücken streichende Deckfedern statt glatter Fläche.
        for j in range(7):
            za=-.076+j*.026
            for i in range(-3,4):
                x=.0167*(i+.33*(j%2))+m.rng.uniform(-.0038,.0038)
                def ruecken(z,dh):
                    h=np.interp(z,[-.11,-.052,.007,.065,.124,.179],[.305,.306,.292,.264,.229,.177])
                    return v(x,h-x*x*8.15+dh,z)
                p=ruecken(za-.021,-.009)
                q=ruecken(za,-.001)
                h=ruecken(za+m.rng.uniform(.031,.048),m.rng.uniform(-.004,.0035))
                m.haar(('rumpf','hals',smooth((-za-.014)*12)*.44),p,q,h,.0131,.0027,
                       tint(korn,m.rng.uniform(.863,1.072)),X,FEDER)
    kopf(m)
    schwanz(m)
    for s,k in SEITEN:
        fluegel(m,s,k,stufe)
        bein(m,s,k)

def kopf(m):
    m.rohr('kopf',[(0,.304,-.217,.019,.021),(0,.319,-.202,.037,.036),(0,.321,-.18,.051,.05),
        (0,.318,-.145,.054,.052),(0,.312,-.109,.047,.043),(0,.299,-.086,.027,.024)],
        korn,FEDER,n=22,fein=3,quer=X,verlauf=[0x1d1b20,russ,0x272b34,0x2e333f,blau])
    m.rohr('kopf',[(0,.312,-.186,.027,.02),(0,.31,-.201,.029,.022),
        (0,.309,-.229,.021,.017),(0,.306,-.253,.015,.013),(0,.299,-.276,.011,.009),
        (0,.29,-.29,.006,.007),(0,.278,-.293,.001,.001)],schnabel,HORN,n=16,quer=X,fein=3,form=.75,
        verlauf=[0x19181d,0x28282d,0x38353a,0x2b2d33,0x2f2e32,0x1d1d24],glanz=.25,rau=.37)
    m.rohr('kiefer',[(0,.299,-.179,.027,.015),(0,.292,-.207,.024,.011),(0,.289,-.232,.018,.009),
        (0,.288,-.26,.012,.006),(0,.286,-.284,.003,.0015)],0x24222a,HORN,n=12,quer=X,fein=2,
        verlauf=[russ,0x312c30,0x484248,0x2b292a],form=.81,glanz=.176)
    for s,k in SEITEN:
        m.auge('kopf',v(s*.0463,.327,-.183),v(s,.09,-.45),.0096,0x16161b,0x574036,0x090c13)
        m.faden('kopf',(s*.048,.34,-.16),(s*.048,.34,-.181),(s*.032,.334,-.201),.0032,korn,FEDER,n=7)
        m.faden('kopf',(s*.031,.298,-.193),(s*.0214,.296,-.229),(s*.0088,.288,-.281),.0014,0x0b0b10,HAUT)
        if not m.fern:
            m.ei('kopf',(s*.0216,.316,-.223),(.0038,.0018,.005),0x111016,HORN,
                 richtung=(.28*s,.09,.96),quer=Y,n=7,lat=6)
            for i in range(5):
                x=s*(.0042*i+.002)
                p=v(x,.342-.00071*i,-.192)
                q=v(x*1.071,.332-.001*i,-.206)
                h=v(x*.8,.324-.0014*i,-.225-.0061*sin(4*i))
                m.haar('kopf',p,q,h,.0038,.0027,korn,X,FEDER)
    m.faden('kopf',(0,.329,-.216),(0,.321,-.255),(0,.302,-.281),.0013,0x55515b,HORN)
    if not m.fern:
        for j in range(3):
            for i in range(-4,5):
                x=.0095*(i+.13*(j%2))
                z=-.181+j*.027
                p=v(x*.93,.353-x*x*8.2,z-.009)
                q=v(x,.37-x*x*10.4-.0041*j,z+.014)
                h=v(x*1.07,.361-x*x*10.5-.0115*j+m.rng.uniform(-.004,.003),z+m.rng.uniform(.035,.058))
                m.haar('kopf',p,q,h,.0077,.00204,tint(korn,m.rng.uniform(.877,1.074)),X,FEDER)

def schwanz(m):
    n=3 if m.fern else 5
    for j in range(-n,n+1):
        a=j/n
        p=v(.021*a,.194,.113)
        q=v(.051*a,.171-.009*abs(a),.228-.019*a*a)
        h=v(.081*a,.106-.007*abs(a),.388-.056*abs(a))
        m.feder('schwanz',p,q,h,.137/n,.0062,tint(tinte,1.36-.245*abs(a)),X,spitze=0x393844,fein=2)
        if not m.fern:m.faden('schwanz',p,q+Y*.0066,h,.00116,0x47434e,FEDER)
    m.rohr(('rumpf','schwanz',.66),[(0,.202,.085,.044,.032),(0,.187,.142,.052,.026),
            (0,.173,.187,.049,.015),(0,.146,.232,.012,.005)],korn,FEDER,n=13,fein=2)

def fluegel(m,s,k,f):
    a,b,d=['flug'+k+str(j) for j in range(3)]
    def pt(zu,auf):
        return mix(v(*zu),v(*auf),f)*v(s,1,1)
    def quer(t):
        return unit(mix(v(0,-s,.05),v(1-t+.026,0,-s*t),f))
    p=m.knochen[a]
    q=pt((.081,.226,.083),(.208,.238,.023))
    h=pt((.092,.195,-.062),(.414,.219,-.091))
    knauf=pt((.09,.157,.048),(.538,.207,-.093))
    m.rohr([('rumpf',0),(a,.24),(b,.445),(b,.73),(d,.92)],
        [(*p,.025,.02),(*mix(p,q,.47)+Y*.018,.028,.017),(*q,.024,.016),
         (*mix(q,h,.288)+Y*.008,.021,.015),(*mix(q,h,.716),.021,.014),
         (*h,.018,.012),(*mix(h,knauf,.49),.014,.01),(*knauf,.008,.004)],
        korn,FEDER,quer=Y,n=13,fein=2,verlauf=[tinte,korn,korn,blau,korn,tinte])
    # Lange, getrennte Finger der Handschwingen.
    n=7 if m.fern else 10
    for j in range(n):
        t=j/(n-1)
        ursprung=mix(h,knauf,.13+.84*t)
        bogen=pt((.108-.033*t,.181-.051*t,.103+.073*t),
                 (.422+.204*t,.217-.032*t,.06-.123*t))
        breite=.021+.012*(1-t)
        z=.214-.294*t-.047*pow(t,3)
        ende=pt((.076-.032*t,.168-.047*t,.236+.115*t),
                (.435+.331*sin(1.47*t),.204+.068*t*t,z))
        farbe=tint([tinte,blau,korn,russ][j%4],1.076-.097*t)
        m.feder(d,ursprung,bogen,ende,breite*(1.34 if m.fern else 1),.00496,farbe,quer(.15+.774*t),fein=2)
        if not m.fern:
            m.faden(d,ursprung,bogen+mix(X*.005*s,Y*.005,f),ende,.00102,0x44404a,FEDER)
    # Armschwingen und zwei kürzere, ungleichmäßige Reihen der Deckfedern.
    for j in range(7 if m.fern else 10):
        t=j/(6 if m.fern else 9)
        wurzel=mix(q,h,t)
        bogen=pt((.091+.023*t,.231-.074*t,.148-.039*t),
                 (.158+.253*t,.240-.02*t,.129-.059*t))
        ende=pt((.046+.041*t,.196-.047*t,.234-.019*t),
                (.098+.309*t,.198-.027*sin(pi*t),.281-.057*t))
        m.feder(b,wurzel,bogen,ende,.037 if m.fern else .028,.00591,
                tint(korn,.86+.137*sin(3.92*j)),quer(.022+.133*t),spitze=0x333642,fein=2)
    for j in range(6 if m.fern else 10):
        t=j/(5 if m.fern else 9)
        wurzel=pt((.08+.019*t,.251-.058*t,.049-.118*t),
                  (.109+.319*t,.252-.022*t,.017-.103*t))
        bogen=pt((.097+.031*t-.013*t*t,.239-.081*t,.109-.055*t),
                 (.128+.319*t,.261-.029*t,.087-.088*t))
        ende=pt((.064+.048*t,.209-.072*t,.219-.089*t),
                (.131+.359*t,.239-.031*t,.179-.094*t))
        m.feder(b,wurzel,bogen,ende,.042 if m.fern else .029,.0083,tint(blau,.899+.132*sin(3.1*j)),quer(.001+.257*t),
                spitze=0x383942)
    if not m.fern:
        for j in range(8):
            t=j/7
            wurzel=pt((.055+.013*t,.25,.033-.113*t),(.055+.322*t,.25,.002-.086*t))
            bogen=pt((.087+.021*t,.251-.029*t,.096-.107*t),(.079+.32*t,.257-.025*t,.07-.087*t))
            ende=pt((.069+.055*t,.229-.046*t,.169-.081*t),(.127+.288*t,.254-.023*t,.112-.072*t))
            m.feder((a,b,smooth(t*1.52)),wurzel,bogen,ende,.033,.011,
                    tint(korn,.941+.1*sin(3.13*j)),quer(.079+.256*t),spitze=0x404552)
    # Kleine Schulterdecke mit weichem Übergang zum Rücken.
    m.rohr(('rumpf',a,.571),[(*p-Y*.007,.017,.021),
           (*pt((.071,.238,-.016),(.107,.246,-.05)),.036,.039),
           (*pt((.076,.234,.051),(.138,.253,.01)),.034,.03),
           (*pt((.054,.211,.119),(.142,.245,.097)),.02,.018)],
           blau,FEDER,n=12,fein=2,quer=X,verlauf=[russ,blau,korn,tinte])
def bein(m,s,k):
    a,b,d=['bein'+k+str(j) for j in range(3)]
    p,q,h=[m.knochen[i] for i in (a,b,d)]
    m.rohr(a,[(*p,.029,.03),(*mix(p,q,.39)-Z*.034,.034,.035),
                (*mix(p,q,.66)-Z*.007,.026,.023),(*q,.007,.008)],tinte,FEDER,n=11,quer=X,fein=2)
    m.rohr(b,[(*q+Y*.006,.0074,.009),(*q,.0091,.01),(*mix(q,h,.242),.006,.0058),
           (*mix(q,h,.791),.0062,.0061),(*h,.008,.009)],korn,HORN,quer=X,n=9,fein=2,
           verlauf=[0x4c494a,0x2a292c,0x484343,0x393336],rippen=.082)
    if not m.fern:
        for j in range(6):
            w=mix(q,h,.22+.113*j)
            m.faden(b,w-v(.006,0,.001),w+v(0,.002,-.0069),w+v(.006,0,0),.0014,0x5d5651)
    for j in (-1,0,1,2):
        x=j*.033 if j!=2 else s*.008
        z=-.054+abs(j)*.013 if j!=2 else .036
        e=v(x+h[0],.005,z+h[2])
        l=mix(h,e,.51);l[1]=.0048
        m.rohr(d,[(*h,.0067,.0074),(*l,.0047,.004),(*mix(l,e,.686),.0037,.0034),
               (*e,.003,.0034)],0x403936,HORN,quer=Y,n=7,fein=1,verlauf=[0x494442,0x363032,0x554d49])
        m.zahn(d,e,e+v(.076*x,.001,.109*z),e+v(.151*x,-.004,.243*z),.0027,krallen,n=5)

