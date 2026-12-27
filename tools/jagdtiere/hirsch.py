"""Kronenhirsch. Dunkles Hochwild mit verwachsenen, von Harz durchzogenen Schaufeln."""
from form import *

schwarz=0x20232b
brust=0x35323a
flanke=0x64504a
haar=0x362b2d
bein=0x443738
horn=0x93603d
blech=0xc58a55
moos=0x708052
licht=c(0xff9a27,.88)
harz=c(0xffbc53,.53)
glut=c(0xff7416,.32)
kalt=c(0x794634,.043)

def hirsch(klein=False):
    m=Modell(2,klein)
    m.gelenk('rumpf',(0,1.77,.57))
    m.gelenk('brust',(0,1.93,-.48))
    m.gelenk('hals',(0,2.04,-.73))
    m.gelenk('kopf',(0,2.81,-1.23))
    m.gelenk('kiefer',(0,2.68,-1.38))
    m.achse('schweif',(0,2.,1.06),(0,1.94,1.37))
    for s,k in SEITEN:
        m.gelenk('ohr'+k,(s*.194,2.95,-1.27))
        m.achse('vor'+k,(s*.37,1.93,-.644),(s*.403,1.38,-.338),(s*.407,.841,-.654),(s*.418,.212,-.688))
        m.achse('hinter'+k,(s*.31,1.83,.751),(s*.37,1.22,.415),(s*.412,.749,.984),(s*.417,.213,.895))
    # Straffer Rücken, abgesenkte Leiste, schwere Schulter und tiefer Brustkorb
    m.rohr([('rumpf',.38),('brust',.69)],[
        (0,1.795,1.25,.056,.097),(0,1.81,1.18,.27,.325),(0,1.84,.92,.432,.453),
        (0,1.84,.70,.463,.462),(0,1.85,.41,.437,.405),(0,1.827,.141,.49,.483),
        (0,1.807,-.19,.566,.588),(0,1.817,-.512,.568,.645),(0,1.884,-.782,.492,.588),
        (0,1.979,-.96,.28,.392),(0,1.979,-1.02,.087,.168)],
        flanke,FELL,n=22,fein=3,form=.91,verlauf=[0x947f6d,0x5a473e,0x484042,brust,schwarz],
        licht=lambda u,x,y:.85+.25*(1-y*y)+.16*y)
    m.rohr([('brust',.15),('hals',.58),('kopf',.946)],[
        (0,1.78,-.55,.46,.503),(0,1.997,-.704,.542,.569),(0,2.181,-.801,.474,.479),
        (0,2.384,-.933,.394,.43),(0,2.61,-1.08,.301,.348),(0,2.8,-1.213,.255,.249),
        (0,2.905,-1.294,.169,.154)],brust,FELL,n=20,fein=3,
        verlauf=[schwarz,0x453636,0x30292b,0x5b4745])
    m.rohr([('schweif0',.29),('schweif1',.79)],[(0,2.023,1.036,.084,.093),(0,2.,1.263,.132,.093),
        (0,1.923,1.412,.111,.063),(0,1.814,1.561,.018,.008)],0xc9bca1,FELL,
        verlauf=[brust,0x84604b,0xf3d6a5])
    for s,k in SEITEN:
        lauf(m,s,k,True)
        lauf(m,s,k,False)
        maehne(m,s,k)
    kopf(m)
    geweih(m)
    return m

def lauf(m,s,k,vorn):
    basis=('vor' if vorn else 'hinter')+k
    a,b,d,e=[basis+str(i) for i in range(4)]
    w,x,y,z=[m.knochen[key] for key in (a,b,d,e)]
    # Durchgehende Muskelzüge von der Schulter bzw. Kruppe bis zum Fesselkopf.
    p='brust' if vorn else 'rumpf'
    h=.298 if vorn else .349
    m.rohr([(p,.044),(a,.246),(a,.393),(b,.543),(b,.695),(d,.779),(d,.947),(e,1.)],[
        (*np.add(w,(-s*.129,.377,.055)),h*.239,h*.396),
        (*np.add(w,(-s*.063,.236,0)),h*.65,h*.97),
        (*np.add(w,(-s*.036,.045,0)),h*.871,h*1.17),
        (*mix(w,x,.361),h*.781,h*1.11),
        (*mix(w,x,.728),h*.612,h*.868),
        (*x,.156 if vorn else .161,.186 if vorn else .202),
        (*mix(x,y,.338),.134,.171),
        (*mix(x,y,.765),.092,.109),
        (*y,.097,.127),
        (*mix(y,z,.208),.081,.087),(*mix(y,z,.694),.067,.072),
        (*np.add(z,(0,.043,0)),.091,.107),(*np.add(z,(0,-.061,-.026)),.072,.081)
    ],flanke,FELL,quer=X,n=14,fein=2,verlauf=[0x50403a,0x594946 if vorn else 0x7a6155,
        0x382e2c,0x282630,0x483a35,schwarz,0x242027])
    # Schulterkante, Fesselbehang, Sehnenlicht und Afterklauen
    q=w+v(s*.185,.048,.012)
    m.blatt((p,a,.7),q+v(-s*.083,.22,-.131),q,q+v(-s*.06,-.391,.074),.159,.062,brust,FELL,
         quer=Z,fein=2,n=10)
    m.strich((b,d,.55),x+np.array([[s*.081,-.063,.052],[s*.106,-.119,.043],[s*.095,-.154,.019]]),
          .021,blech,HORN)
    m.strich(d,[y+v(s*.087,.028,0),mix(y,z,.24)+v(s*.07,0,-.035),mix(y,z,.63)+v(s*.064,0,-.021),
                mix(y,z,.9)+v(s*.059,0,-.039)],.015,0x93644b,HORN)
    for i in [-1,1]:
        def H(dx,dy,dz):return z+v(dx*i,dy,dz)
        m.rohr(e,[(*H(.036,.024,.002),.045,.076),(*H(.047,-.044,-.016),.058,.096),
             (*H(.064,-.107,-.048),.064,.127),(*H(.073,-.189,-.079),.071,.153),(*H(.073,-z[1]+.003,-.085),.061,.144)],
             0x49393a,HORN,n=10,fein=1,form=.73,sohle=True,verlauf=[schwarz,0x785349,0x352c2e,0x1d1922])
        m.zahn(e,H(.055,.014,.028),H(.084,-.014,.092),H(.072,-.072,.126),.033,0x805034,n=6)
    for i in range(3):
        q=y+v(s*(.055-.009*i),.08-.067*i,.074)
        m.blatt(d,q,q+v(s*.032,-.078,.058),q+v(s*.017,-.199,.07+i*.018),.043,.017,
                0x534038 if i==0 else brust,FELL,n=6)
    if vorn:
        m.blatt(b,x+v(s*.083,-.021,-.085),mix(x,y,.5)+v(s*.08,0,-.095),
            y+v(s*.06,.039,-.093),.052,.034,0x98603f,HORN,n=8,spitze=glut)
        m.blatt(d,y+v(-s*.029,.055,-.105),y+v(-s*.003,-.044,-.111),
            mix(y,z,.64)+v(0,0,-.068),.076,.031,horn,HORN,spitze=harz)
    else:
        for i in range(5):
            q=w+v(s*(.189-.019*abs(2-i)),.152-.073*i,.126)
            m.blatt(a,q,q+v(s*.057,-.102,.1),q+v(s*.052,-.217,.273),.072,.032,0x755b49,FELL,
                    n=6,quer=Z,spitze=haar)

def maehne(m,s,k):
    # Die einzelnen Haarbüschel folgen dem Schwerpunkt des Halses.
    r=m.rng
    for j in range(4):
        zahl=(9,10,9,7)[j]
        for i in range(zahl):
            h=(i+r.uniform(-.24,.24))/(zahl-1)
            p=mix(v(.21,2.841,-1.18),v(.422,2.024,-.71),h)
            a=(j-1.6)*.693
            p+=v(.064-.107*abs(a),.04*cos(a),.33*sin(a))
            p[0]*=s
            richtung=v(s*(.097+.041*cos(a)),-.297-h*.076,.235+.103*sin(a))
            q=p+richtung*r.uniform(.37,.54)+v(s*.032,0,0)
            hsp=p+richtung*r.uniform(.88,1.17)+v(s*r.uniform(-.017,.041),0,r.uniform(-.043,.043))
            breite=r.uniform(.071,.109)
            farbe=[0x493932,0x3a3230,brust,0x564538][j]
            b=('hals','brust',smooth((h-.42)*2.1))
            m.blatt(b,p,q,hsp,breite,.041,tint(farbe,r.uniform(.79,1.21)),FELL,n=7,
                    quer=Z,spitze=tint(schwarz,r.uniform(1,1.38)),ader=.34)
    for i in range(19):
        h=i/18
        p=mix(v(.068*s,2.683,-1.361),v(.179*s,1.672,-.946),h)
        p+=v(r.uniform(-.083,.095),r.uniform(-.062,.062),r.uniform(-.039,.061))
        q=p+v(-.026*s,-.13,-.085)
        m.blatt(('hals','brust',smooth((h-.42)*2)),p,q,p+v(-s*r.uniform(.047,.137),-r.uniform(.35,.548),-.14),
            r.uniform(.054,.103),r.uniform(.041,.058),0x6a5246 if i<5 else brust,FELL,spitze=0x26202b,n=7)
    for i in range(6):
        p=v(s*(.19-.018*i),2.285-.108*i,-1.201+.042*i)
        m.blatt(('hals','brust',smooth(i/5)),p,p+v(-s*.083,-.115,-.082),p+v(-s*.112,-.21,-.1),
            .034,.022,0xd18c4a,HORN,spitze=harz,n=7)
    # Leuchtende Harzeinschlüsse und eine Sichel am Schulterblatt.
    for j in range(5):
        h=j/4
        p=mix(v(.264*s,2.72,-1.34),v(.444*s,2.23,-.993),h)
        q=p+v(.099*s,-.123,.013)
        e=p+v((.126-.012*h)*s,-.26,.136)
        b=('hals','brust',smooth((h-.58)*1.25))
        m.blatt(b,p,q,e,.047,.022,0xd18c4a,HORN,quer=Z,spitze=glut,n=7)
        m.strich(b,[p+v(s*.017,0,-.036),q+v(s*.025,0,-.038),e],.013,harz,n=5)
    m.nutze(BOSS|ELITE|SCHWER)
    for j in range(4):
        h=j/3
        p=mix(v(.394*s,2.298,-.706),v(.512*s,1.902,-.73),h)
        q=p+v(s*(.161-.04*h),.107-.056*h,.219);d=p+v(s*(.247-.154*h),.069+.242*(1-h),.61-.194*h)
        m.blatt('brust',p,q,d,.125-.036*h,.071,0x6a4834,HORN,quer=Y,n=10,fein=2,spitze=blech,ader=.421)
        m.strich('brust',[p,q+v(.09*s,0,0),d],.013,harz,n=6,fein=2)
    m.nutze(BOSS|ELITE)
    # Moosinseln mit dünnen, nach unten hängenden Flechten.
    for i in range(24):
        h=r.uniform(0,1)
        p=mix(v(s*.235,2.398,-.49),v(s*.464,2.048,-.257),h)+v(s*r.uniform(-.014,.027),r.uniform(-.039,.078),r.uniform(-.08,.19))
        q=p+v(s*.05,-.043,.105)
        e=p+v(s*.067,-r.uniform(.136,.314),.208)
        m.blatt('brust',p,q,e,r.uniform(.033,.107),.04,tint(moos,r.uniform(.61,1.22)),MOOS,quer=Z,n=6,spitze=0x41533d)
    for j in range(3):
        p=v(s*(.525+.042*j),2.182-.074*j,-.29+.082*j)
        m.strich('brust',[p,p+v(.041*s,-.041,.032),p+v(.022*s,-.18,.071),
                   p+v(.056*s,-.284,.118),p+v(.042*s,-.421-.05*j,.086)],.017,0x8c7849,MOOS,n=5)
    m.nutze()
    # Helle Kette kleiner Fellflecken an Rücken und Rippenbogen.
    for j in range(12):
        h=j/11
        p=mix(v(s*.526,1.988,-.217),v(s*.397,1.945,.61),h)
        p+=v(s*(-.011*cos(h*6)),r.uniform(-.072,.083),0)
        m.blatt(('brust','rumpf',smooth(h*1.55)),p-v(.047*s,0,.03),p+v(.021*s,.014,0),
            p+v(-.015*s,-.024,.071),r.uniform(.016,.038),.036,0xc49163,FELL,quer=Y,n=6)


def kopf(m):
    # Der Stirnkeil läuft in einen schmaleren Nasenrücken und den feuchten Spiegel aus.
    m.rohr('kopf',[(0,2.822,-1.118,.15,.182),(0,2.856,-1.237,.264,.217),(0,2.853,-1.364,.277,.236),
            (0,2.817,-1.466,.252,.214),(0,2.764,-1.568,.201,.172),(0,2.706,-1.69,.16,.135),
            (0,2.622,-1.826,.139,.111),(0,2.578,-1.913,.145,.09),(0,2.551,-1.982,.105,.061)],
           brust,FELL,n=20,fein=3,form=.821,verlauf=[0x675143,0x443336,0x65443e,0x74574a,0xb09272])
    m.rohr('kiefer',[(0,2.713,-1.257,.137,.094),(0,2.694,-1.399,.177,.154),
           (0,2.582,-1.565,.151,.093),(0,2.497,-1.79,.138,.06),(0,2.472,-1.929,.113,.044),
           (0,2.49,-1.963,.067,.028)],brust,FELL,n=15,fein=2,verlauf=[schwarz,0x735343,0xb08e71,0x50403a])
    m.ei('kopf',(0,2.60,-1.947),(.142,.075,.082),0x241e24,HAUT,n=16,lat=8,rau=.27)
    for s,k in SEITEN:
        b='ohr'+k
        p,q,d=v(.176*s,2.947,-1.247),v(.403*s,3.015,-1.207),v(s*.692,3.171,-1.101)
        m.blatt(b,p,q,d,.125,.076,0x865d40,FELL,quer=Y,n=11,fein=3,spitze=schwarz)
        m.blatt(b,p+v(.087*s,0,-.045),q+v(.039*s,0,-.065),d+v(-.048*s,-.032,-.044),
                .079,.028,0xd19361,FELL,quer=Y,n=10,fein=2,spitze=0x9a6547)
        m.strich(b,[p+v(.036*s,-.033,-.027),q+v(0,-.092,-.041),d+v(-.108*s,-.058,-.064)],
            .019,0xf5c794,FELL,fein=2)
        m.ei('kopf',(.079*s,2.616,-2.002),(.044,.018,.024),0x100f16,AUGE,richtung=(s*.62,0,-1),n=10,lat=5)
        m.strich('kopf',[v(.023*s,2.521,-1.998),v(.111*s,2.519,-1.963),v(.137*s,2.534,-1.837),
                v(.148*s,2.571,-1.702),v(.155*s,2.596,-1.658)],.012,0x180f19,HAUT,fein=2)
        m.ei('kopf',(.199*s,2.751,-1.422),(.097,.127,.123),0x6a483d,FELL,n=13)
        m.blatt('kopf',v(.129*s,2.782,-1.723),v(.187*s,2.731,-1.58),v(.285*s,2.727,-1.378),
            .034,.018,0xf8c07c,FELL,quer=Y,fein=2)
        # Augenhöhle, mandelförmige Iris, Wulst und bernsteinfarbene Tränenspur.
        axe=v(.68*s,0,-1)
        p=v(.221*s,2.858,-1.523)
        m.ei('kopf',p,(.104,.065,.044),0x1b141d,HAUT,richtung=axe,lat=8)
        m.ei('kopf',p+unit(axe)*.024,(.078,.036,.043),licht,AUGE,richtung=axe,lat=8)
        m.ei('kopf',p+unit(axe)*.064,(.014,.028,.009),0x341e1c,AUGE,richtung=axe,n=9,lat=6)
        m.ei('kopf',p+unit(axe)*.069+v(.011*s,.013,0),(.011,.009,.006),c(0xfffedd,1),AUGE,n=7,lat=5)
        m.blatt('kopf',v(.112*s,2.902,-1.616),v(.235*s,2.938,-1.499),v(.32*s,2.977,-1.312),
            .056,.059,0xae7344,HORN,quer=Y,n=11,fein=2,spitze=0x5b3931)
        m.strich('kopf',[v(.173*s,2.905,-1.588),p+v(.035*s,.054,-.031),v(.292*s,2.951,-1.431)],
                 .013,harz,n=6,fein=2)
        m.strich('kopf',[p+v(.015*s,-.027,-.007),v(.226*s,2.787,-1.557),v(.212*s,2.742,-1.555),
              v(.225*s,2.681,-1.482)],.018,glut,fein=2)
        # Über die Schläfe bis knapp über den Nasenspiegel.
        m.rohr('kopf',[(s*.139,3.079,-1.334,.094,.069),(s*.124,3.015,-1.476,.102,.049),
               (s*.068,2.937,-1.601,.086,.038),(s*.053,2.835,-1.72,.067,.024),
               (s*.023,2.719,-1.849,.012,.014)],horn,HORN,n=10,fein=3,ader=.43,
                verlauf=[horn,0xd39354,0x966147,0x4e3533])
        m.strich('kopf',[v(s*.111,3.064,-1.427),v(s*.066,3.007,-1.552),v(s*.036,2.929,-1.659),v(s*.009,2.822,-1.748)],
              .014,harz,n=6,fein=2)
        for j in range(7):
            t=j/6
            p=v(s*(.147-.097*t),2.681-.179*t,-1.47-.322*t)
            q=p+v(-s*.03,-.103,.081)
            d=p+v(-s*.06,-.264+.15*t+.033*cos(j*2.7),.209-.071*t)
            m.blatt('kiefer',p,q,d,.069-.033*t,.037,0x5e4439 if j<4 else 0x826550,FELL,
                    quer=Z,n=7,spitze=0x2b2428)
        m.strich('hals',[v(s*.173,2.426,-1.284),v(s*.181,2.365,-1.383),v(s*.121,2.295,-1.423),
                       v(s*.041,2.201,-1.49)],.021,blech,HORN,fein=2)
    m.blatt('hals',v(0,2.334,-1.417),v(0,2.206,-1.468),v(0,2.033,-1.426),
            .072,.054,glut,KRISTALL,n=9,fein=2,spitze=harz,ader=.43)
    m.blatt('kopf',v(0,2.882,-1.656),v(0,3.007,-1.558),v(0,3.246,-1.491),.081,.061,
        0x684431,PLATTE,spitze=blech,fein=2,ader=.6)
    m.blatt('kopf',v(0,2.924,-1.667),v(0,3.003,-1.631),v(0,3.123,-1.596),.044,.027,
        licht,KRISTALL,n=7,fein=2,spitze=c(0xffe29c,.95))

def geweih(m):
    bronze=0x89593c
    ende=c(0xffb655,.25)
    for s,k in SEITEN:
        def ast(liste,farb=bronze,ende=ende,n=10,fein=2,rippe=.071):
            p=[(s*x,y,z,r,r*.815) for x,y,z,r in liste]
            m.rohr('kopf',p,farb,HORN,quer=Z,n=n,fein=fein,rippen=rippe,
                   verlauf=[tint(farb,.79),farb,tint(farb,1.27),ende],form=.89)
        def ader(liste,breite=.015,farbe=harz):
            m.strich('kopf',[(s*x,y,z) for x,y,z in liste],breite,farbe,n=5,fein=2)
        # Rosenstöcke und kurze Augsprossen bleiben nach einem Bruch stehen.
        ast([(.136,2.98,-1.342,.094),(.163,3.081,-1.351,.121),(.236,3.236,-1.297,.113),
            (.399,3.36,-1.226,.115),(.53,3.437,-1.172,.093)],ende=0xa3744c,n=14)
        ast([(.187,3.12,-1.377,.075),(.213,3.229,-1.526,.064),(.261,3.328,-1.629,.032),
             (.297,3.453,-1.678,.003)],n=9)
        for j in range(8):
            a=2*pi*j/8
            p=v(s*.191,3.117,-1.335)+v(cos(a)*.095,0,sin(a)*.113)
            m.ei('kopf',p,(.042,.058,.043),blech,HORN,n=6,lat=5)
        ader([(.157,3.119,-1.444),(.148,3.244,-1.383),(.259,3.353,-1.321),(.414,3.419,-1.307),(.499,3.45,-1.254)])
        m.nutze(ALLE,HEIL if s==1 else IMMER)
        ast([(.449,3.387,-1.213,.094),(.676,3.484,-1.125,.094),(.791,3.591,-1.047,.07),(.84,3.814,-.917,.044),
             (.858,4.,-.812,.003)],n=12)
        ast([(.528,3.437,-1.179,.07),(.524,3.592,-1.247,.052),(.457,3.768,-1.253,.032),(.471,3.952,-1.21,.002)])
        m.nutze(NAH|FERN,HEIL if s==1 else IMMER)
        ast([(.706,3.512,-1.076,.071),(.956,3.612,-.997,.059),(1.142,3.771,-.917,.031),
               (1.263,3.987,-.923,.002)],ende=harz,n=10)
        m.nutze(FERN,HEIL if s==1 else IMMER)
        ast([(.834,3.783,-.937,.049),(.872,3.98,-.874,.043),(.795,4.213,-.925,.031),
              (.687,4.409,-.913,.018),(.637,4.679,-.945,.005)],ende=licht)
        m.nutze(BOSS|ELITE|SCHWER,HEIL if s==1 else IMMER)
        ast([(.649,3.483,-1.13,.089),(.896,3.555,-1.068,.108),(1.141,3.694,-.978,.113),
            (1.372,3.875,-.965,.083),(1.594,4.087,-1.012,.063),(1.71,4.348,-1.104,.043),
            (1.752,4.603,-1.183,.003)],n=13,fein=3)
        ast([(.897,3.542,-1.062,.081),(.97,3.654,-1.166,.066),(1.015,3.835,-1.239,.046),
              (1.014,4.041,-1.29,.033),(.961,4.277,-1.36,.002)],n=11)
        ast([(1.114,3.691,-1.025,.071),(1.283,3.804,-1.292,.056),
               (1.349,3.994,-1.513,.037),(1.321,4.256,-1.631,.002)],n=10)
        ast([(1.177,3.728,-.991,.073),(1.428,3.797,-.907,.067),
               (1.724,3.821,-.896,.047),(1.957,3.928,-.873,.022),(2.061,4.087,-.865,.003)],n=10)
        ast([(1.591,4.081,-1.021,.067),(1.539,4.236,-1.066,.054),(1.496,4.391,-1.181,.032),
               (1.521,4.569,-1.253,.002)])
        ader([(.72,3.466,-1.207),(.957,3.525,-1.174),(1.153,3.697,-1.092),(1.389,3.898,-1.052),(1.568,4.151,-1.082)])
        m.nutze(BOSS|ELITE,HEIL if s==1 else IMMER)
        ast([(.786,3.59,-1.05,.081),(.871,3.863,-.905,.066),(.897,4.121,-.734,.049),
               (.782,4.357,-.69,.041),(.656,4.613,-.766,.022),(.662,4.819,-.836,.002)],n=12,fein=3)
        ast([(.888,4.082,-.754,.049),(1.018,4.221,-.686,.042),(1.173,4.311,-.699,.034),
             (1.271,4.48,-.701,.023),(1.292,4.718,-.733,.003)])
        ast([(.539,3.52,-1.22,.056),(.538,3.785,-1.132,.049),(.456,4.043,-1.046,.026),
            (.304,4.213,-1.008,.003)])
        ast([(1.402,3.794,-.923,.048),(1.58,3.798,-.729,.052),(1.832,3.923,-.564,.039),
             (1.971,4.211,-.508,.029),(1.935,4.409,-.539,.003)])
        ast([(1.703,4.332,-1.096,.04),(1.861,4.439,-1.062,.033),
             (1.981,4.556,-1.017,.018),(2.029,4.739,-.969,.002)])
        ast([(1.012,3.782,-1.222,.041),(.973,3.86,-1.399,.038),(.926,3.98,-1.468,.018),(.9,4.132,-1.487,.002)])
        # Etwas asymmetrische Knospen an alten Ästen und Ketten aus Baumharz.
        r=m.rng
        for x,y,z in ((.727,3.489,-1.124),(1.203,3.718,-1.001),(1.648,3.812,-.896),(.89,4.141,-.741)):
            for j in range(5):
                p=v(s*(x+r.uniform(-.087,.076)),y+r.uniform(-.04,.031),z+r.uniform(-.066,.079))
                q=p+v(-.039*s,-.056,-.058)
                d=p+v(r.uniform(-.037,.053),-r.uniform(.12,.23),-.067)
                m.blatt('kopf',p,q,d,.047,.021,tint(moos,r.uniform(.81,1.24)),MOOS,n=6,spitze=0xa99451)
        for j,(x,y,z) in enumerate(((.669,3.467,-1.142),(1.18,3.69,-1.041),(1.795,3.848,-.895))):
            a=r.uniform(.16,.33)
            p=v(s*x,y,z);q=p-v(0,a,0)
            faden=m.gelenk('harz'+k+str(j),p)
            m.strich(faden,[p,p+v(s*.022,-.07,0),q+v(0,.027,0),q],.016 if m.klein else .012,0xa57441,HORN,n=6)
            m.blatt(faden,q+v(0,.023,0),q-v(0,.063,0),q-v(0,.173-.02*j,0),.044,.038,
                licht,KRISTALL,n=7,spitze=c(0xffec94,1))
        if s==1:
            m.nutze(ALLE,BRUCH)
            for x,y,z in ((.592,3.517,-1.16),(.571,3.528,-1.24),(.629,3.454,-1.117),(.523,3.561,-1.184)):
                ast([(.425,3.36,-1.218,.059),(.493,3.417,-1.19,.058),(x,y,z,.007)],ende=licht,n=7)
            m.ei('kopf',(.515,3.44,-1.17),(.076,.056,.084),licht,KRISTALL,richtung=(1,.4,.15),n=10)
        m.nutze()

