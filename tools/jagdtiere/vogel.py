"""Nebelflügel. Bodengebundener Hochgebirgsgreif mit weit ausladenden Handschwingen."""
from form import *

schwarz=0x172535
nacht=0x1d3852
tinte=0x25445d
blau=0x295a7f
jade=0x36838a
petrol=0x345d68
eis=0x9ec8d4
silber=0xd6e0df
silbergrau=0x96a7b3
elfen=0xf5dfb2
schnabel=0xb9a68a
horn=0x514b53
flosse=c(0x359dcd,.178)
blitz=c(0x42dfff,.85)
fluss=c(0x37bcec,.495)
kern=c(0xbcffff,.94)

def vogel(klein=False):
    m=Modell(1,klein)
    m.gelenk('rumpf',(0,1.228,.294))
    m.gelenk('brust',(0,1.641,-.281))
    m.gelenk('hals',(0,1.849,-.477))
    m.gelenk('kopf',(0,2.208,-.787))
    m.gelenk('kiefer',(0,2.041,-.926))
    m.achse('schweif',(0,1.338,.63),(0,1.04,1.382))
    for s,k in SEITEN:
        m.gelenk('ohr'+k,(s*.243,2.328,-.789))
        m.achse('hinter'+k,(s*.279,1.353,.292),(s*.394,1.014,-.263),(s*.426,.617,.355),(s*.489,.164,-.131))
        m.achse('fluegel'+k,(s*.463,1.721,-.29),(s*.923,1.728,.278),(s*1.387,2.061,-.168))
    m.rohr([('rumpf',.191),('brust',.696),('hals',.947)],[
        (0,1.178,.99,.186,.193),(0,1.211,.738,.364,.326),(0,1.252,.457,.465,.472),
        (0,1.316,.171,.537,.602),(0,1.422,-.139,.601,.627),(0,1.514,-.384,.536,.556),
        (0,1.622,-.577,.438,.453),(0,1.818,-.738,.343,.315),(0,1.949,-.783,.221,.208)],
        tinte,FEDER,form=.93,n=20,fein=3,verlauf=[nacht,0x334458,0x2e4a5a,0x538792,0x9baeb0])
    m.rohr([('brust',.06),('hals',.51),('kopf',.92)],[(0,1.578,-.289,.445,.507),(0,1.728,-.419,.48,.483),
          (0,1.893,-.557,.427,.414),(0,2.056,-.689,.343,.392),(0,2.212,-.794,.321,.337),
          (0,2.364,-.838,.249,.239)],petrol,FEDER,n=17,fein=2,verlauf=[tinte,0x528490,eis,silber])
    federkleid(m)
    for s,k in SEITEN:
        lauf(m,s,k)
        fluegel(m,s,k)
    stoss(m)
    kopf(m)
    return m

def feder(m,b,p,q,h,r,d,farbe,spitze=None,quer=X,lang=False,grat=None,fein=1,plume=False):
    p,q,h,quer=map(np.asarray,(p,q,h,quer))
    if not lang:
        m.blatt(b,p,q,h,r,d,farbe,FEDER,n=7,spitze=spitze,fein=fein,quer=quer,ader=.41,wulst=.14)
        return
    knoten=[(*p,r*.209,d*.54),(*mix(p,q,.38),r*.884,d*.954),(*q,r,d),
           (*mix(q,h,.496),r*.812,d*.864),(*mix(q,h,.84),r*.454,d*.62),(*h,r*.036,d*.081)]
    farbe=c(farbe);spitze=c(spitze) if spitze is not None else tint(farbe,1.28)
    m.rohr(b,knoten,farbe,FEDER,n=10,quer=quer,fein=fein,ader=.673,wulst=.16,form=.815,
        verlauf=[tint(farbe,.584),farbe,tint(farbe,1.121),tint(farbe,.782),spitze if plume else farbe,spitze],
        licht=lambda u,x,y:.927+.117*(1.-abs(x))+.048*y)
    if grat is not None:
        normal=unit(np.cross(unit(h-p),quer))
        m.strich(b,[p,mix(p,q,.44)+normal*d*1.68,q+normal*d*1.72,mix(q,h,.68)+normal*d*1.523,h],
            d*.209,grat,n=5,fein=fein)
def federkleid(m):
    # Längliche tropfenförmige Brustfedern und ein unterbrochenes Brustband.
    r=m.rng
    punkt=m.vorderseite()
    for j in range(8):
        t=j/7
        for i in range(-4,5):
            x=(i+.28*(j%2))*.095+r.uniform(-.013,.011)
            y=1.987-.124*j+.271*abs(x)+r.uniform(-.022,.022)
            p=punkt(x,y,-.041)
            q=punkt(x*.936,y-.116,.051+.012*(j%2))
            d=punkt(x*.791,y-r.uniform(.23,.317),.095)
            if p is None or q is None or d is None:continue
            b=('brust','rumpf',smooth((t-.62)*2.12)) if y<1.8 else ('hals','brust',.43)
            farbe=[silber,0xb3cad2,0x74a7b2,tinte,0x64899b,0x436075,petrol,tinte][j]
            spitze=[eis,jade,tinte,flosse,eis,petrol,blau,nacht][j]
            feder(m,b,p,q,d,.085-.014*t,.036,tint(farbe,r.uniform(.83,1.144)),spitze=spitze,
                quer=unit(v(1,0,1.83*x)))
    for s,k in SEITEN:
        for i in range(8):
            t=i/7
            p=mix(v(s*.164,1.898,-.786),v(s*.373,1.546,-.527),t)
            q=p+v(.073*s,-.171,-.101)
            d=q+v(s*.176,-.137,.034)
            feder(
                m,'brust',p,q,d,.089,.056,tinte,flosse if i%2==0 else eis,quer=Z)
        for i in range(8):
            t=i/7
            p=mix(v(.182*s,2.258,-.817),v(.352*s,1.819,-.596),t)
            q=p+v(s*.141,-.139,.012)
            d=p+v(s*(.19+.079*t),-.349-.04*sin(i),.193+.23*t)
            b=('hals','kopf',smooth(.92-t))
            feder(m,b,p,q,d,.098,.067,tint(silber,1.-.216*t),jade,quer=Z,lang=True,fein=2)
        for i in range(5):
            p=v(s*(.25+.038*i),2.088-.09*i,-.495+.057*i)
            q=p+v(.133*s,.04,.18)
            d=q+v(.126*s,-.031,.333-.02*i)
            feder(m,'hals',p,q,d,.114,.068,0x6da2ab,nacht,quer=Y,lang=True,grat=flosse)
    # Kleiner durchscheinender Kiel am Brustbein.
    for j in range(3):
        y=1.891-.138*j
        m.blatt('brust',punkt(0,y,.041),punkt(0,y-.139,.132),punkt(0,y-.31,.14),.073-.012*j,.051,
           flosse,KRISTALL,n=9,fein=2,spitze=blitz,ader=.36)

def lauf(m,s,k):
    basis='hinter'+k
    a,b,d,e=[basis+str(i) for i in range(4)]
    w,x,y,z=[m.knochen[key] for key in (a,b,d,e)]
    # Breite befiederte Schenkel, zurückgesetztes Fersengelenk, schmaler Lauf.
    m.rohr([('rumpf',.035),(a,.247),(a,.369),(b,.492),(b,.656),(d,.763),(d,.912),(e,1.)],[
        (*np.add(w,(-s*.083,.251,.04)),.193,.233),(*w,.303,.326),(*mix(w,x,.411),.297,.338),
        (*mix(w,x,.772),.246,.254),(*x,.212,.226),(*mix(x,y,.321),.173,.187),
        (*mix(x,y,.73),.128,.134),(*y,.116,.127),(*mix(y,z,.228),.097,.094),
        (*mix(y,z,.661),.083,.095),(*z,.098,.105)],tinte,FEDER,quer=X,n=14,fein=2,
        verlauf=[nacht,0x406471,0x385568,petrol,0x4d464d,0x5e5557])
    for i in range(7):
        a0=(i-2)*.49
        p=mix(w,x,.539)+v(.216*s*sin(a0),.049,-.229*cos(a0))
        q=p+v(.076*s*sin(a0),-.184,-.011)
        h=q+v(.038*s,-.206,.189)
        feder(m,a,p,q,h,.107,.048,tinte,petrol,quer=v(cos(a0),0,s*sin(a0)))
    for i in range(6):
        t=i/6
        p=mix(y,z,t)+v(0,0,-.047)
        q=p+v(0,-.045,-.091)
        m.blatt(d,p,q,q+v(0,-.11,-.041),.109-.018*t,.042,0x847465,HORN,n=8,spitze=0x363845)
    # Drei Vorderzehen, ein Gegenzeh und gebogene Fänge.
    m.rohr(e,[(*np.add(z,(0,.037,.036)),.082,.071),(*z,.119,.149),(*np.add(z,(0,-.084,-.068)),.16,.172),
              (z[0],.006,z[2]-.056,.128,.145)],0x756760,HORN,n=11,fein=1,sohle=True)
    for j in [-1,0,1,2]:
        hinten=j==2
        p=z+v(.058*j if not hinten else -.036*s,-.046,-.016 if not hinten else .071)
        q=v(z[0]+(.136*j if not hinten else -.069*s),.079,z[2]+(-.223+.041*abs(j) if not hinten else .156))
        h=v(z[0]+(.227*j if not hinten else -.136*s),.086,z[2]+(-.444+.109*abs(j) if not hinten else .262))
        m.rohr(e,[(*p,.083,.086),(*q,.068,.071),(*mix(q,h,.61),.065,.054),(*h,.074,.071)],
           0x937961,HORN,n=9,fein=2,verlauf=[horn,0x776052,0xb09d78,0x674c44],rippen=.078)
        ende=h+unit(h-q)*.18
        m.rohr(e,[(*h,.067,.067),(*mix(h,ende,.38)+v(0,.012,0),.056,.059),
               (*mix(h,ende,.833)-v(0,.022,0),.032,.039),(ende[0],.012,ende[2],.004,.003)],
            0x343646,HORN,n=9,fein=2,verlauf=[schwarz,0x484658,0x9da1ad],rau=.24)
        m.strich(e,[p+Y*.082,q+Y*.069,h+Y*.068],.011,flosse,n=5)


def fluegel(m,s,k):
    basis='fluegel'+k
    a,b,d=[basis+str(i) for i in range(3)]
    p,q,h=[m.knochen[key] for key in (a,b,d)]
    kiel=m.gelenk('kiel'+k,h+v(.34*s,.09,.401))
    hand=[(d,.212),(kiel,.864)]
    # Oberarm und Elle bilden die Vorderkante, die überlappenden Reihen
    # darunter gleiten beim Öffnen gegeneinander.
    m.rohr([('brust',0),(a,.226),(a,.446),(b,.608),(b,.827),(d,1)],[
        (*p,.209,.211),(*mix(p,q,.454),.22,.242),(*q,.177,.192),(*mix(q,h,.461),.153,.209),
        (*mix(q,h,.79),.146,.182),(*h,.114,.156)],petrol,FEDER,n=13,fein=3,quer=Y,
        verlauf=[nacht,jade,eis,tinte,petrol])
    m.rohr(d,[(*h,.108,.13),(*h+v(.231*s,.058,.154),.14,.149),
             (*h+v(.516*s,.106,.461),.118,.114),(*h+v(.785*s,.193,.735),.032,.04)],
            0x537486,FEDER,n=12,fein=2,quer=Y)
    m.nutze(ALLE,HEIL if s==1 else IMMER)
    # Ausgefächerte Handschwingen mit einer azurblauen Sichel als Abschluss.
    for j in range(9):
        t=j/8
        wurzel=h+v(s*(.012+.52*t),.013+.071*t,.122+.452*t)
        bogen=wurzel+v(s*(.133+.568*t),-.659+.738*t,.68+.107*t)
        ende=v(s*(1.409+1.754*t),.566+1.606*t*t,1.744+.447*sin(t*pi)+.067*t)
        breite=.191-.039*t
        quer=unit(v(s*(1.-t),.246+t*.72,-.167))
        feder(m,hand,wurzel,bogen,ende,breite,.041+.019*t,
              [petrol,tinte,blau,nacht,tinte,jade,blau,nacht,petrol][j],
              flosse if j%3!=1 else silbergrau,quer=quer,lang=True,fein=3,grat=eis if j%2==1 else jade,plume=True)
        if j>1:
            w=mix(bogen,ende,.38)
            m.strich(hand,[wurzel,bogen+v(.023*s,0,-.041),w+v(.022*s,0,-.047),
                        mix(bogen,ende,.771)+v(.013*s,0,-.031),ende],.013,flosse,n=5,fein=2)
    m.nutze(BOSS|ELITE|FERN,HEIL if s==1 else IMMER)
    m.rohr(d,[(*h+v(.12*s,.082,.043),.11,.1),(*h+v(.51*s,.244,.384),.127,.106),
        (*h+v(.955*s,.31,.627),.105,.084),(*h+v(1.37*s,.387,.756),.074,.042),
        (*h+v(1.621*s,.536,.872),.043,.031),(*h+v(1.861*s,.837,.907),.003,.003)],
        flosse,KRISTALL,n=10,fein=3,quer=Y,form=.803,ader=.38,
        verlauf=[nacht,0x457289,0x47b0bd,fluss,blitz])
    m.strich(d,[h+v(.175*s,.084,-.014),h+v(.501*s,.206,.268),h+v(.906*s,.258,.529),
           h+v(1.391*s,.342,.721),h+v(1.751*s,.68,.886)],.023,blitz,n=6,fein=3)
    for j in range(3):
        t=j/2
        wurzel=h+v(s*(.267+.108*t),.093+.056*t,.148+.088*t)
        bogen=wurzel+v(.593*s,.138+.085*t,.392)
        ende=bogen+v((.704-.276*t)*s,.357+.156*t,.332)
        feder(m,d,wurzel,bogen,ende,.104,.051,jade,fluss,quer=Y,lang=True,fein=2,grat=flosse)
    if s==1:
        m.nutze(ALLE,BRUCH)
        for j in range(6):
            t=j/5
            wurzel=h+v(s*(.024+.511*t),.008+.063*t,.122+.431*t)
            bogen=wurzel+v(s*(.067+.173*t),-.281+.319*t,.341)
            ende=bogen+v(.183*s,.068-.191*t,.181+.11*cos(j*4))
            feder(m,d,wurzel,bogen,ende,.121,.046,nacht,blitz,quer=Y,lang=True,fein=2)
    m.nutze()
    # Armschwingen gleiten von der Elle bis zur Hand.
    for j in range(10):
        t=j/9
        b1=(a,b,smooth(t*2.7))
        wurzel=mix(q,h,t)
        bogen=mix(v(.754*s,1.209,.806),v(s*1.537,1.345,.567),t)
        ende=v(s*(.521+.787*t),.467+.069*t+.047*sin(9*t)**2,1.285+.523*t+.084*sin(4*t))
        feder(m,b1,wurzel,bogen,ende,.163,.052,0x3e6574,flosse if j%3==2 else eis,quer=-X,lang=True,fein=2,grat=tinte)
    for j in range(9):
        t=j/8
        b1=(a,b,smooth(t*2.61))
        wurzel=mix(q,h,t)+v(0,.044,-.111)
        bogen=wurzel+v((.011+.067*t)*s,-.29-.132*sin(pi*t),.136)
        ende=mix(v(.661*s,.879,.991),v(s*1.563,1.416,.852),t)
        ende+=v(.055*s*sin(t*4),-.196*sin(pi*t)+.079*cos(17*t),.087*sin(t*9))
        farbe=[petrol,0x6896a2,0x4c8795,tinte,jade,0x4c8795,petrol,tinte,0x6896a2][j]
        feder(m,b1,wurzel,bogen,ende,.118,.043,farbe,eis if j%3==2 else nacht,quer=-X,lang=True,fein=2,
              grat=flosse if j%3==2 else blau)
    for j in range(7):
        t=j/6
        anker=h+v(.58*s*t,.118*t,.51*t)
        q1=anker+v(s*(.11+.247*t),-.319+.36*t,.18)
        d1=q1+v(s*(.136+.436*t),-.407+.524*t,.342)
        feder(m,d,anker-v(0,0,.114),q1,d1,.152,.073,0x6393a4,eis if j%2==1 else flosse,
            quer=v(s*(1.-t),.372+.34*t,-.082),lang=True,fein=2,grat=blau)
    # Kurze Deckfedern und dunkler Saum an der Vorderkante.
    for j in range(8):
        t=j/7
        b1=(a,b,smooth(t*1.49))
        wurzel=mix(p,h,t)+v(0,.082,-.053)
        q1=wurzel+v(.056*s,-.181,-.034)
        d1=q1+v((.111+.096*t)*s,-.172-.23*t+.047*cos(t*21),.296+.139*t)
        farbe=[petrol,jade,0x779cac,tinte,petrol,0x7d99a2,0x9abdc7,petrol][j]
        feder(m,b1,wurzel,q1,d1,.159-.027*t,.074,farbe,nacht,lang=True,fein=2)
    for j in range(6):
        t=j/5
        b1=(a,b,smooth(t*1.47))
        wurzel=mix(p,h,t)+v(0,.044,-.067)
        q1=wurzel+v(.131*s,.026,-.074)
        d1=q1+v((.251-.042*t)*s,.007+.148*t,.064)
        feder(m,b1,wurzel,q1,d1,.103-.018*t,.056,eis if j%2==1 else silber,flosse if j==4 else jade,
              lang=True,fein=2,quer=Y,grat=flosse)
    for j in range(3):
        w0=mix(p,h,.19+.088*j)+v(0,.063,-.133)
        q1=w0+v(.226*s,.131,-.011)
        d1=q1+v((.462-.042*j)*s,.173+.098*j,.139)
        feder(m,(a,b,.59),w0,q1,d1,.071,.036,blau,fluss,quer=Y,lang=True,fein=2,grat=blitz)
    m.nutze(BOSS|ELITE|SCHWER)
    for j in range(3):
        t=j/2
        wurzel=mix(p,h,.19+.194*t)
        q1=wurzel+v(s*.169,.296+.157*t,.026)
        d1=q1+v(.206*s,.284+.119*t,.222)
        feder(m,a,wurzel,q1,d1,.117,.071,eis,flosse,quer=X,lang=True,fein=2,grat=fluss)
    m.nutze()
    # Größere Handklaue, hintere Zusatzsichel.
    m.rohr(d,[(*h,.109,.081),(*h+v(s*.147,.062,-.104),.1,.091),
        (*h+v(s*.236,.167,-.134),.072,.061),(*h+v(s*.269,.336,-.181),.033,.031),
        (*h+v(s*.293,.446,-.234),.002,.003)],0xb1bbbf,HORN,n=10,quer=Z,fein=2,
        verlauf=[nacht,0x7499a5,eis,blitz])

def stoss(m):
    # Steuerfedern. Die langen Mittelspitzen schwingen verzögert nach.
    b=[('schweif0',.18),('schweif1',.69)]
    for j in range(-6,7):
        t=j/6
        p=v(.163*t,1.338,.652)
        q=v(.416*t,1.009+.117*t*t,1.344)
        h=v(.763*t,.659+.17*t*t,2.351-.53*t*t)
        feder(m,b,p,q,h,.156-.046*t*t,.06,tinte if j%2==0 else blau,flosse,lang=True,fein=3,grat=eis)
    for j in range(-4,5):
        t=j/4
        p=v(.188*t,1.448,.604)
        q=v(.352*t,1.219+.117*t*t,1.094)
        h=v(.56*t,.969+.109*t*t,1.706-.33*t*t)
        feder(m,b,p,q,h,.126,.069,jade,eis,lang=True,fein=2)
    m.nutze(BOSS|ELITE|FERN)
    for s,k in SEITEN:
        m.rohr(b,[(s*.066,1.372,.723,.049,.043),(s*.124,1.162,1.379,.112,.051),
               (s*.291,1.079,1.976,.095,.037),(s*.542,1.068,2.464,.071,.036),
               (s*.744,1.172,2.748,.038,.023),(s*.912,1.337,2.911,.004,.004)],
               jade,KRISTALL,n=10,fein=3,ader=.351,verlauf=[tinte,blau,jade,flosse,blitz])
    m.nutze()


def kopf(m):
    m.rohr('kopf',[(0,2.218,-.523,.187,.209),(0,2.281,-.647,.349,.32),
            (0,2.287,-.852,.382,.372),(0,2.267,-1.036,.363,.313),
            (0,2.233,-1.147,.261,.254),(0,2.168,-1.217,.129,.124)],
            silber,FEDER,n=20,fein=3,form=.91,verlauf=[0x8db0b4,0xc3dad9,silber,eis,petrol])
    # Stark gebogener Oberschnabel und freier, kürzerer Unterschnabel
    m.rohr('kopf',[(0,2.201,-1.016,.136,.088),(0,2.184,-1.134,.212,.133),
          (0,2.168,-1.259,.184,.146),(0,2.134,-1.394,.129,.132),(0,2.044,-1.49,.088,.086),
          (0,1.948,-1.519,.048,.042),(0,1.838,-1.486,.007,.008)],schnabel,HORN,n=16,fein=3,
          form=.794,ader=.196,verlauf=[0x807d75,0xdac592,0xbfb28e,0x514f54,schwarz])
    m.rohr('kiefer',[(0,2.049,-1.016,.175,.064),(0,2.018,-1.189,.161,.071),
           (0,1.993,-1.34,.113,.053),(0,2.009,-1.413,.054,.037),(0,2.028,-1.45,.019,.016)],
           horn,HORN,n=12,fein=2,verlauf=[schwarz,0x7d736a,0xafa38a,schwarz])
    m.rohr('kiefer',[(0,2.099,-1.009,.143,.031),(0,2.068,-1.154,.154,.038),(0,2.044,-1.253,.129,.014),
          (0,2.051,-1.394,.054,.012)],flosse,KRISTALL,n=10,fein=2,verlauf=[fluss,flosse,nacht])
    for s,k in SEITEN:
        b='ohr'+k
        m.ei('kopf',(.134*s,2.218,-1.307),(.049,.021,.027),0x43383c,HAUT,richtung=(s*.697,.31,-.86),n=10,lat=6)
        p=v(.219*s,2.33,-1.172)
        d=unit(v(s*.513,.007,-1))
        m.ei('kopf',p,(.151,.105,.086),nacht,HAUT,richtung=d,n=15,lat=8)
        m.ei('kopf',p+d*.036,(.119,.067,.07),schwarz,AUGE,richtung=d,n=15,lat=8)
        m.ei('kopf',p+d*.071,(.093,.043,.053),blitz,AUGE,richtung=d,n=14,lat=8)
        m.ei('kopf',p+d*.117,(.021,.034,.017),0x0d1526,AUGE,richtung=d,n=12,lat=7)
        m.ei('kopf',p+d*.134+v(.013*s,.014,0),(.012,.009,.006),c(0xf8ffff,1),AUGE,n=8,lat=5)
        m.rohr('kopf',[(.077*s,2.293,-1.287,.014),(.166*s,2.328,-1.292,.038,.049),
            (.244*s,2.368,-1.257,.038,.059),(.351*s,2.416,-1.191,.037,.052),
            (.441*s,2.481,-1.049,.011,.021)],nacht,FEDER,quer=Y,n=11,fein=2,verlauf=[schwarz,nacht,petrol])
        m.rohr('kopf',[(.054*s,2.324,-1.254,.043),(.136*s,2.356,-1.258,.071,.079),
                   (.242*s,2.415,-1.216,.098,.086),(.352*s,2.483,-1.131,.087,.051),
                   (.467*s,2.514,-.918,.031,.041),(.569*s,2.563,-.774,.003,.006)],
               silber,FEDER,quer=Y,n=11,fein=2,verlauf=[petrol,silber,silbergrau,jade])
        m.strich('kopf',[v(.116*s,2.343,-1.333),v(.214*s,2.398,-1.305),v(.342*s,2.458,-1.203),
              v(.449*s,2.516,-1.024)],.013,flosse,n=6,fein=2)
        m.strich('kopf',[v(.125*s,2.298,-1.259),v(.218*s,2.253,-1.237),v(.294*s,2.258,-1.223),
             v(.369*s,2.339,-1.126)],.018,fluss,n=6,fein=2)
        for j in range(5):
            t=j/4
            p=mix(v(.169*s,2.237,-1.211),v(.129*s,2.067,-1.081),t)
            q=p+v((.139+.027*t)*s,-.035,.111)
            h=q+v(.115*s,-.171-.069*t,.113)
            feder(m,'kopf',p,q,h,.07,.058,0x406474 if j<2 else eis,0x193751 if j<2 else jade,
                quer=Y,lang=True,fein=2,grat=flosse if j==1 else None)
        for j in range(6):
            t=j/5
            p=mix(v(.261*s,2.413,-1.047),v(.232*s,2.147,-.914),t)
            q=p+v((.132-.05*t)*s,.046-.097*t,.188)
            d=q+v((.163-.099*t)*s,.041-.248*t,.32+.219*t)
            feder(m,b,p,q,d,.081,.055,eis if j%2==0 else silber,flosse if j%2==1 else jade,quer=Y,lang=True,fein=2)
        # Schlanke obere Schläfensicheln, die beim Schrei nach außen drehen.
        m.rohr(b,[(s*.272,2.417,-.911,.071,.059),(s*.441,2.494,-.867,.076,.064),
            (s*.609,2.629,-.726,.064,.056),(s*.696,2.769,-.554,.045,.033),
            (s*.724,2.923,-.386,.006,.003)],jade,KRISTALL,n=10,fein=3,quer=Z,
            verlauf=[nacht,jade,flosse,fluss,blitz])
    for j in range(-2,3):
        t=j/2
        p=v(.108*t,2.407,-1.109)
        q=v(.188*t,2.611-.049*t*t,-.831)
        d=v(.316*t,2.832-.151*t*t,-.32)
        feder(m,'kopf',p,q,d,.117,.078,petrol,jade,lang=True,fein=2,grat=eis)
    m.nutze(BOSS|ELITE|SCHWER)
    m.rohr('kopf',[(0,2.419,-1.117,.076,.055),(0,2.539,-1.073,.115,.084),
           (0,2.738,-.987,.095,.105),(0,2.931,-.753,.041,.067),(0,3.012,-.503,.003,.004)],
           jade,KRISTALL,n=11,fein=3,verlauf=[tinte,jade,flosse,blitz],ader=.447)
    m.strich('kopf',[v(0,2.441,-1.17),v(0,2.573,-1.148),v(0,2.789,-1.074),v(0,2.961,-.766)],.024,kern,fein=2)
    m.nutze()

