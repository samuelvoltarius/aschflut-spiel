"""Feldhase mit langem Sprunggelenk, hellen Augenringen und schwarzen Ohrspitzen."""
from formen import *
ocker=0x9e7756
rost=0x98603f
ruecken=0x735b43
torf=0x675246
sand=0xba926b
licht=0xe6d5bd
weiss=0xe9dfce
schwarz=0x312826

def hase(m,stufe):
    m.gelenk('rumpf',(0,.159,.059))
    m.gelenk('hals',(0,.211,-.105))
    m.gelenk('kopf',(0,.261,-.162))
    m.gelenk('nase',(0,.232,-.262))
    m.gelenk('blume',(0,.134,.218))
    for s,k in SEITEN:
        m.gelenk('ohr'+k,(s*.025,.305,-.153))
        m.achse('vor'+k,(s*.055,.168,-.112),(s*.058,.105,-.054),
            (s*.054,.029,-.139),(s*.056,.015,-.162))
        m.achse('hinter'+k,(s*.065,.154,.135),(s*.079,.091,.028),
            (s*.081,.034,.169),(s*.083,.018,.126))
    # Bauch, schmale Lenden, gewölbte Kruppe und helles Unterhaar.
    m.rohr('rumpf',[(0,.186,-.177,.031,.048),(0,.17,-.144,.059,.079),(0,.166,-.098,.076,.098),
         (0,.157,-.023,.081,.099),(0,.16,.046,.09,.112),(0,.16,.116,.094,.123),
         (0,.152,.192,.086,.099),(0,.141,.227,.051,.056),(0,.125,.246,.027,.02)],
         ocker,FELL,n=24,fein=3,quer=X,verlauf=[0xc0a284,sand,0x9b7856,0x856545,ruecken,0x7e6248,0x8e704f,torf],
         licht=lambda t,x,y:1.-.172*y-.04*np.sin(6*x+t*2))
    m.rohr('rumpf',[(0,.152,-.165,.019,.016),(0,.131,-.139,.048,.042),
            (0,.107,-.063,.054,.044),(0,.103,.022,.066,.045),(0,.11,.102,.069,.056),
            (0,.102,.167,.046,.037)],licht,FELL,n=16,quer=X,fein=2,verlauf=[0xd9bf9f,weiss,licht,0xd1ae8d,sand])
    m.rohr([('rumpf',.042),('hals',.462),('kopf',.92)],
         [(0,.157,-.096,.063,.071),(0,.194,-.121,.069,.066),(0,.224,-.139,.061,.061),
          (0,.256,-.149,.054,.057),(0,.277,-.17,.041,.046)],ocker,FELL,n=18,quer=X,fein=3,
          verlauf=[0xb89267,0x977154,0x937154,0x8c6c4a,torf],licht=lambda t,x,y:1.-.139*y)
    # Rückenschattierung aus einzelnen, teils aufliegenden Deckhaaren.
    if not m.fern:
        for j in range(13):
            z=-.083+j*.021
            h=np.interp(z,[-.084,-.023,.047,.118,.181],[.262,.256,.272,.282,.258])
            for i in range(-4,5):
                x=(i+.246*(j%2))*.014
                x+=m.rng.uniform(-.005,.005)
                p=v(x*.842,h-x*x*7.7-.016,z-.035)
                q=v(x,h-x*x*8.15-.003,z)
                d=v(x*1.12,h-x*x*9.5+(m.rng.uniform(.001,.008) if 4<j<9 else -.016),z+m.rng.uniform(.013,.029))
                m.haar('rumpf',p,q,d,.0058,.0018,tint(ruecken,m.rng.uniform(.781,1.128)),X)
    m.rohr('blume',[(0,.132,.197,.012,.014),(0,.121,.226,.029,.031),
               (0,.118,.256,.03,.046),(0,.139,.278,.021,.029),(0,.151,.291,.007,.008)],
               weiss,FELL,n=13,fein=2,quer=X,verlauf=[sand,licht,weiss,0xf4eee2])
    m.rohr('blume',[(0,.168,.209,.011,.012),(0,.159,.244,.019,.01),(0,.166,.273,.012,.009),
                   (0,.157,.287,.005,.006)],0x564138,FELL,n=11,quer=X,fein=2)
    kopf(m)
    for s,k in SEITEN:
        ohr(m,s,k)
        bein(m,s,k)

def kopf(m):
    m.rohr('kopf',[(0,.224,-.291,.013,.012),(0,.23,-.264,.032,.029),(0,.249,-.234,.043,.044),
        (0,.258,-.206,.054,.049),(0,.264,-.171,.057,.055),(0,.26,-.134,.05,.05),(0,.248,-.121,.035,.035)],
        ocker,FELL,n=24,quer=X,fein=3,verlauf=[sand,0xae7950,0x926142,0x86664d,0x926d4b,0x886147,rost],
        licht=lambda u,x,y:1.-.112*y+.068*x*x)
    m.rohr('kopf',[(0,.205,-.276,.011,.006),(0,.203,-.255,.03,.014),
        (0,.209,-.227,.034,.019),(0,.227,-.191,.046,.028)],licht,FELL,n=14,quer=X,fein=2,
        verlauf=[weiss,licht,0xe5ccab,sand])
    m.rohr('nase',[(0,.228,-.293,.004,.003),(0,.229,-.288,.013,.008),
          (0,.23,-.281,.013,.006),(0,.237,-.269,.014,.006)],0x5c3c39,HAUT,n=12,fein=2,
          quer=X,verlauf=[schwarz,0x76504a,0x624841,sand])
    m.faden('nase',(0,.227,-.29),(0,.218,-.285),(0,.212,-.28),.00121,schwarz)
    for s,k in SEITEN:
        m.ei('nase',(s*.015,.217,-.265),(.017,.015,.022),0xd6bb9b,FELL,n=15,lat=8,richtung=(s*.28,0,1))
        m.faden('nase',(s*.004,.228,-.291),(s*.008,.23,-.29),(s*.012,.233,-.286),.0013,schwarz)
        m.faden('nase',(0,.212,-.28),(s*.009,.207,-.277),(s*.022,.205,-.267),.0008,0x705048)
        m.rohr('kopf',[(s*.028,.258,-.251,.006,.003),(s*.041,.262,-.23,.014,.006),
            (s*.048,.269,-.211,.016,.006),(s*.052,.271,-.186,.016,.005),(s*.049,.266,-.163,.006,.003)],
            sand,FELL,n=11,fein=2,quer=Y,verlauf=[ocker,0xceae8a,0xd4b995,0xb39067,ocker])
        m.auge('kopf',v(s*.052,.27,-.211),v(s,.068,-.404),.0118,0x392920,0x67422c,0x141317)
        m.faden('kopf',(s*.042,.27,-.23),(s*.052,.282,-.212),(s*.051,.279,-.187),.0025,0x845939,FELL,n=7)
        if not m.fern:
            m.faden('kopf',(s*.032,.241,-.251),(s*.048,.243,-.22),(s*.051,.239,-.188),.0021,0xae835b,FELL,n=7)
            for i in range(5):
                p=v(s*(.021+i*.001),.225-i*.0021,-.277+i*.004)
                q=p+v(s*.031,-.003+.003*i,-.005+.008*i)
                h=p+v(s*(.069+.011*sin(3*i)),-.008+.007*i,.002+.014*i)
                m.faden('nase',p,q,h,.00045,0xa28463,FELL)

def ohr(m,s,k):
    b='ohr'+k
    p=m.knochen[b]
    h=v(s*.073,.488,-.061)
    quer=unit(v(1,0,s*.369))
    m.rohr(b,[(*p-Y*.007,.013,.012),(*p+Y*.018,.017,.014),(*mix(p,h,.338)-Z*.011,.019,.011),
        (*mix(p,h,.64)-Z*.012,.025,.009),(*mix(p,h,.836)-Z*.008,.018,.007),(*h,.003,.003)],
        ocker,FELL,n=17,fein=3,quer=quer,form=.891,verlauf=[0x72482f,rost,sand,0xa37e59,ruecken,schwarz,0x231e21])
    m.rohr(b,[(*p+Y*.006-Z*.012,.006,.003),
           (*mix(p,h,.196)-Z*.018,.012,.004),(*mix(p,h,.379)-Z*.022,.015,.003),
           (*mix(p,h,.61)-Z*.021,.02,.004),(*mix(p,h,.792)-Z*.015,.014,.003),
           (*mix(p,h,.937)-Z*.011,.004,.002)],
        0xd6957d,FELL,n=11,quer=quer,fein=2,verlauf=[sand,0x9d5c45,0xc17a68,0xd89984,0x996c5e,torf],
        licht=lambda u,x,y:.948+.142*x*x)
    for i in (-1,1):
        m.rohr(b,[(*p+Y*.006-Z*.007+quer*.011*i,.005),(*mix(p,h,.353)-Z*.019+quer*.016*i,.004),
            (*mix(p,h,.602)-Z*.018+quer*.022*i,.004),(*mix(p,h,.839)-Z*.011+quer*.015*i,.003),
            (*h,.0015)],licht,FELL,n=8,fein=2,quer=quer,verlauf=[sand,licht,0xd3ad86,ruecken,schwarz])

def bein(m,s,k):
    namen=['vor'+k+str(j) for j in range(4)]
    a,b,d,e=namen
    p,q,h,l=[m.knochen[j] for j in namen]
    m.rohr([(a,.017),(a,.377),(b,.647),(b,1)],[
        (*p+Y*.031,.026,.031),(*p,.032,.047),(*mix(p,q,.52)-Z*.013,.029,.041),
        (*q,.023,.023),(*mix(q,h,.498),.017,.018),(*h,.013,.014)],ocker,FELL,n=13,fein=2,quer=X,
        verlauf=[torf,ocker,0xb1855d,sand,0xd4ac7f])
    m.rohr([ (d,.068),(e,.358) ],[(*h+Y*.008,.013,.013),(*l+Y*.001,.019,.014),
          (*l-Z*.023,.022,.014),(*l-Z*.041-Y*.002,.013,.01)],sand,FELL,n=12,fein=2,quer=X,verlauf=[sand,licht,0xddb995])
    for j in (-1,0,1):
        a1=l+v(j*.011,-.0046,-.032)
        m.ei(e,a1,(.0089,.0085,.017),0xd7b897,FELL,n=9,lat=6)
        if not m.fern:
            m.faden(e,a1-Z*.012,a1-Z*.017,a1-Z*.022-Y*.003,.0019,0x604e3c)
    namen=['hinter'+k+str(j) for j in range(4)]
    a,b,d,e=namen
    p,q,h,l=[m.knochen[j] for j in namen]
    m.rohr([(a,0),(a,.632),(b,.965)],[
        (*p+v(-s*.019,.017,.067),.013,.028),(*p+Z*.039,.043,.065),
        (*p,.057,.086),(*mix(p,q,.536),.057,.076),(*q,.043,.042),
        (*q-Y*.008-Z*.021,.014,.017)],ocker,FELL,n=19,fein=3,quer=X,
        verlauf=[ruecken,0x74573f,0x806248,0x8f6f53,0x967250,0xb18968],
        licht=lambda t,x,y:1.+.101*y)
    m.rohr(b,[(*q,.032,.037),(*mix(q,h,.421)+Y*.004,.034,.036),
         (*mix(q,h,.778),.021,.025),(*h,.016,.018)],sand,FELL,n=12,fein=2,quer=X,verlauf=[torf,ocker,sand,licht])
    m.rohr([(d,.068),(e,.327)],[(*h+Z*.014,.014,.016),(*h,.021,.022),(*l+Y*.006,.022,.022),
        (*l-Z*.035,.024,.017),(*l-Z*.068,.027,.016),(*l-Z*.089,.013,.01)],sand,FELL,n=15,fein=2,quer=X,
        verlauf=[licht,licht,ocker,0xc9996c,0xdbc2a4])
    for j in (-1,0,1):
        a1=l+v(j*.013,-.006,-.079)
        m.ei(e,a1,(.011,.0102,.021),0xd2ac83,FELL,n=9,lat=6)
        if not m.fern:m.faden(e,a1-Z*.016,a1-Z*.02,a1-Z*.026-Y*.004,.0019,0x604e3c)

