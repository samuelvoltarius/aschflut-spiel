"""Hafenstadt (O33): schmale Häuser mit gemeinsamen Brandwänden, dazu der Leuchtturm. blender -b -P stadt.py -- [Namen] [--teil i/n]
Jedes Haus steht genau auf seinem Grundstück (x von 0 bis Breite); Häuser werden ohne Abstand nebeneinandergesetzt. Straße z=0, Erdgeschoss 0,2 m darüber."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import haeuser as H
from haeuser import *
O_=(0,0);SR=.13
def ruhe(W):
    def f(c):return np.sin(np.pi*np.clip(c[:,0]/W,0,1))*.9 # an den Grenzen bleibt das Haus im Lot
    return f
def anfang(h,W,ton=(1.,1.,1.)):h.hub=.2;h.durchhang=ruhe(W);h.W=W;h.fein=1;h.ziegelton=ton
def firstsack(h,W,T,z,hoch,tief,laengs):
    """Der First hängt zwischen Giebeln und Brandwänden durch, mit einer zweiten, kürzeren Welle über den Sparren."""
    ph=sum(map(ord,h.name))%7
    def sack(c):
        x,y=np.clip(c[:,0]/W,0,1),np.clip(c[:,1]/T,0,1);w=np.clip((c[:,2]-z-h.hub)/hoch,0,1.1);w=w*w*(3-2*np.minimum(w,1));a=y if laengs else x;q=np.clip(np.sin(np.pi*a),0,1)**.85;quer_=np.sin(np.pi*x) if laengs else 1.
        return w*quer_*q*(tief*(1+.22*np.sin(2*np.pi*a+ph))+.028*np.sin(a*(T if laengs else W)*3.1+ph))
    h.durchhang.sack=sack
def fleck(h,n,x,z,wer='vorn',T=8,vor=.15):x,y,d=h.auf(O_,h.W,T,wer,x,vor);h.setze('spur_'+n,x,y,z,d)
def quer(h,n,x,y,z,d=0):
    """Teil über die ganze Hausbreite: endet in der Brandwand statt auf der Grenze."""
    W=h.W;k=(W-2*SR)/W;h.setze(n,SR+x*k,y,z,d,False,k if d in(0,180) else 1.)
def seiten(h,W,T,g,links=True,rechts=True):
    for wer,an in(('links',links),('rechts',rechts)):
        if not an:continue
        for i in range(0,T,2):
            x,y,d=h.auf(O_,W,T,wer,i);h.setze('brand_fuss',x,y,0,d)
            for k in range(g):h.setze('brand_feld',x,y,3*k,d)
def ecken(h,W,T,z,art,wo=('vl','vr','hl','hr')):
    for n,x,y,d,s in(('vl',0,0,0,False),('vr',W,0,0,True),('hl',0,T,180,True),('hr',W,T,180,False)):
        if n in wo:h.setze(art,x,y,z,d,s)
def fassade(h,W,z,felder,lad=None,tuer='tuer_rot',y=0,T=None,wer='vorn',x0=0):
    """Wandfelder nebeneinander; 'halb' ist 1 m breit. Fachwerk bekommt Pfosten dazwischen, an der Grenze halbe."""
    B=W;T=T or 8;i=x0;o=(0,y)
    for k,f in enumerate(felder):
        w=1 if '_halb' in f else 2;x,yy,d=h.auf(o,B,T,wer,i);h.setze(f,x,yy,z,d);holz=f.startswith(('fachwerk','erker'))
        if holz:
            for j,s in((i,False),(i+w,True)):
                nach=felder[k-1] if not s and k else felder[k+1] if s and k+1<len(felder) else '';x,yy,d=h.auf(o,B,T,wer,j)
                if nach.startswith(('fachwerk','erker')):
                    if not s:h.setze('pfosten_holz',x,yy,z)
                else:h.setze('ecke_holz',x,yy,z,d,s)
        if 'fenster' in f and not f.startswith('laden'):
            x,yy,d=h.auf(o,B,T,wer,i+1);h.setze('fenster',x,yy,z+1.05,d)
            if lad:x,yy,d=h.auf(o,B,T,wer,i+1,.085 if not holz else 0);h.setze(lad,x,yy,z+1.05,d)
        if '_tuer' in f and tuer:x,yy,d=h.auf(o,B,T,wer,i+.49);h.setze(tuer,x,yy,z,d)
        if f.endswith('_tor'):
            x,yy,d=h.auf(o,B,T,wer,i+.26,.12);h.setze('tor_fluegel',x,yy,z,d-(100 if z<1 else 8));x,yy,d=h.auf(o,B,T,wer,i+1.74,.12);h.setze('tor_fluegel',x,yy,z,d+(100 if z<1 else 62),True)
        i+=w
def reihe(h,n,W,z,y=0,T=8,wer='vorn'):
    for i in range(0,W,2):x,yy,d=h.auf((0,y),W,T,wer,i);h.setze(n,x,yy,z,d)
def decken(h,W,T,g,treppe=2,oben=True,unten='boden_stein',y0=0):
    """Böden, Treppen rechts an der Brandwand, längs des Hauses."""
    for k in range(g+(1 if oben else 0)):
        loch=k>0 and k<=g-(0 if oben=='auf' else 1)
        for x in range(0,W,2):
            for y in range(0,T,2):
                if loch and x==W-2 and y in(treppe,treppe+2):continue
                quer(h,unten if k==0 else 'boden_dielen',x,y,3*k)
        if loch:h.setze('boden_loch',W-SR,treppe,3*k,90);h.setze('treppe',W-SR-.02,treppe,3*k-3,90)
def giebeldach(h,W,T,z,art,vorn,gauben=(),hinten='bretter',fenster=True,lad=None):
    """First senkrecht zur Straße, Kehlen auf den Grenzen."""
    firstsack(h,W,T,z,W/2*STEIG,.022*T,True);n=W//2;a=f'dach_{art}_';p=lambda lx,ly,lz,d:(W-ly,lx,lz,d+90);L=T
    for x in range(0,L,2):
        for sg in(0,1):
            P=(lambda i:p(x,i,z+i*STEIG,0)) if not sg else(lambda i:p(x+2,W-i,z+i*STEIG,180));h.setze(a+'kehle_'+'ab'[(x//2+sg)%2],*P(0));i=1
            while i<n:
                if (x//2,sg) in gauben and i+2<=n:h.setze(a+'gaube',*P(i));i+=2;continue
                h.setze(a+'feld_'+'ab'[(x//2*3+i*5+sg)%2],*P(i));i+=1
        h.setze(a+'first',*p(x,W/2,z+n*STEIG,0))
    offen=not vorn.startswith(('giebel_stufen','giebel_schweif'))
    for e,(xx,se,ge) in enumerate(((0,'l','r'),(L,'r','l'))):
        if e==0 and not offen:continue
        for i in range(n):q='ortgang_kehle_' if i==0 else 'ortgang_';h.setze(a+q+se,*p(xx,i,z+i*STEIG,0));h.setze(a+q+ge,*p(xx,W-i,z+i*STEIG,180))
        h.setze(a+'first_ende_'+se,*p(xx,W/2,z+n*STEIG,0))
    h.setze(vorn,0,0,z)
    if not offen or W>4:h.setze('fenster',W/2,0,z+.75);(lad and h.setze(lad,W/2,0 if offen else -.085,z+.75))
    h.setze(f'giebel_{hinten}_{W}',W,T,z,180);W>4 and h.setze('fenster',W/2,T,z+.75,180)
def traufdach(h,W,T,z,art,gauben=(),hinten=(),reihe_=0):
    firstsack(h,W,T,z,T/2*STEIG,.026*W,False);l=len(h.l);h.dach(O_,W,T,z,art,gauben=gauben,hinten=hinten,giebel=None,enden=(0,0),gaube_reihe=reihe_);neu=h.l[l:];k=(W-2*SR)/W;h.l[l:]=[(q[0],SR+q[1]*k,q[2],q[3],q[4],q[5],k) for q in neu]
    for wer in('links','rechts'):x,y,d=h.auf(O_,W,T,wer,0);h.setze(f'brand_giebel_{T}',x,y,z,d)
def hof(h,W,T,g,art='ziegel',tuer=0):
    """Rückseite zum Hof."""
    for k in range(g):fassade(h,W,3*k,[f'{art}_tuer' if k==0 and i==tuer else f'{art}_fenster' if (i+k)%2==0 or W==4 else f'{art}_voll' for i in range(W//2)],None,'tuer_bohlen',T=T,wer='hinten');ecken(h,W,T,3*k,'ecke_quader',('hl','hr'))
    reihe(h,'sockel_stadt',W,0,T=T,wer='hinten')
def stube(h,W,T,z,k,y0=0):
    """Wohngeschoss: links Bett und Truhe, Tisch zur Straße. Rechts an der Wand läuft die Treppe."""
    w=.17;h.setze('bett',1.0+w,T-1.5,z);h.setze('truhe',2.35,T-.55,z) if W>4 else None;h.setze('teppich',1.3,T/2-.2,z,90);h.setze('tisch',1.35,y0+1.25,z);h.setze('bank',1.35,y0+1.98,z);h.setze('hocker',1.0,y0+.62,z,30);h.setze('geschirr',1.05,y0+1.25,z+.77,k*40);h.setze('kerze',1.65,y0+1.3,z+.77);h.lampe(1.65,y0+1.3,z+1.35,.8);h.setze('regal',.33,T/2+.2,z,90);h.setze('wandhaken',w,T/2-1.3,z+1.65,90);h.setze('schuhe',1.95,T-2.7,z,80);h.lampe(1.6,T-2.4,z+2.1,.5)
    if W>4:h.setze('fell',3.1,T-2.2,z,20);h.setze('kiste',W-2.6,T-.5,z,8)
def laden_innen(h,W,T,y0=0,theke=True):
    if theke:h.setze('theke',W/2-.35 if W>4 else 1.45,y0+2.6,0)
    h.setze('regal',.33,y0+3.8,0,90);h.setze('regal',.33,y0+5.0,0,90);h.setze('fass',.65,T-.75,0);h.setze('fass',1.35,T-.65,0,60);h.setze('kiste',2.2,T-.6,0,6) if W>4 else None;h.setze('sack',.62,y0+1.6,0,20);h.setze('korb_brot',.6,y0+1.0,0,40);h.setze('kraeuter',1.3,y0+3.2,2.62);h.setze('standlaterne',W/2-.9 if W>4 else 1.0,y0+2.6,1.1);h.lampe(W/2-.9 if W>4 else 1.0,y0+2.5,1.5,1.2);h.lampe(1.6,T-1.8,2.1,.7);h.setze('besen',.17,T-1.7,0,90)
def schwelle(h,x,y=0):h.setze('platz_schwelle',x,y,0)
@haus('stadt_kraemer','4 m schmal, drei Geschosse Fachwerk über rotem Laden, Giebel zur Straße')
def _(h):
    W,T,g=4,8,3;anfang(h,W);seiten(h,W,T,g);reihe(h,'sockel_stadt',W,0);decken(h,W,T,g)
    fassade(h,W,0,['laden_fenster_rot','laden_tuer_rot'],None,'tuer_rot');schwelle(h,2)
    reihe(h,'gesims_holz',W,3);reihe(h,'gesims_holz',W,6);fassade(h,W,3,['fachwerk_fenster','fachwerk_fenster'],'laden_offen_rot');fassade(h,W,6,['fachwerk_fenster','fachwerk_fenster']);hof(h,W,T,g)
    giebeldach(h,W,T,9,'schindel','giebel_fachwerk_4');h.setze('winde',2,0,10.95);h.kamin(.65,5.2,4,0,0);laden_innen(h,W,T);stube(h,W,T,3,1);stube(h,W,T,6,2)
    h.setze('markise_rot',0,0,.0);h.setze('schild_aehre',3.75,-.2,3.5);h.setze('korb_brot',.6,-.62,-.2,20);h.setze('fass',1.45,-.6,-.2);h.setze('blumenkasten_rot',1,0,7.02);h.setze('blumenkasten_weiss',3,0,7.02)
@haus('stadt_backstein','6 m, drei Geschosse Ziegel, Treppengiebel, Ziegeldach')
def _(h):
    W,T,g=6,8,3;anfang(h,W,(1.04,1.03,.92));seiten(h,W,T,g);reihe(h,'sockel_stadt',W,0);decken(h,W,T,g)
    fassade(h,W,0,['ziegel_fenster','ziegel_tuer','ziegel_fenster'],'laden_offen_gruen','tuer_rot');schwelle(h,2)
    for z in(3,6):fassade(h,W,z,['ziegel_fenster']*3,'laden_offen_gruen' if z==3 else None);reihe(h,'gesims_sand',W,z)
    for z in(0,3,6):ecken(h,W,T,z,'ecke_quader',('vl','vr'))
    hof(h,W,T,g);giebeldach(h,W,T,9,'biber','giebel_stufen_6',gauben=((1,0),(2,1)));h.kamin(.66,5.2,4,0,0);laden_innen(h,W,T,theke=False);h.setze('tisch',2.8,1.6,0);h.setze('bank',2.8,.9,0);h.setze('bank',2.8,2.3,0);stube(h,W,T,3,3);stube(h,W,T,6,4)
    h.setze('laterne',2.1,-.16,2.0);h.lampe(2.1,-.52,1.9,.35);h.setze('blumentopf',.45,-.55,-.2);h.setze('blumentopf',5.5,-.5,-.2,60);h.setze('bank',5,-.5,-.2);fleck(h,'ziegel_a',1.25,2.4615);fleck(h,'ziegel_b',3.25,5.4615);fleck(h,'putz_a',4.55,5.35);fleck(h,'putz_b',.15,8.30);fleck(h,'ziegel_a',1.0,4.2308,'hinten');fleck(h,'putz_a',3.1,.5,'hinten')
@haus('stadt_erker','6 m, Traufe zur Straße, ockerfarbener Putz, zweistufiger Erker mit Kupferhaube, grüner Laden mit Markise')
def _(h):
    W,T,g=6,8,3;anfang(h,W);seiten(h,W,T,g);reihe(h,'sockel_stadt',W,0);decken(h,W,T,g)
    fassade(h,W,0,['laden_theke_gruen','laden_tuer_gruen','laden_fenster_gruen'],None,'tuer_bohlen');schwelle(h,2)
    fassade(h,W,3,['putz_fenster_ocker','erker_feld','putz_fenster_ocker'],'laden_offen_gruen');fassade(h,W,6,['putz_fenster_ocker','putz_voll_ocker','putz_fenster_ocker'],'laden_offen_gruen');h.setze('erker_fuss',2,0,3);h.setze('erker_dach',2,0,6)
    for z in(3,6):ecken(h,W,T,z,'ecke_quader',('vl','vr'))
    for x in(0,4):h.setze('gesims_sand',x,0,3)
    reihe(h,'gesims_sand',W,6);hof(h,W,T,g);traufdach(h,W,T,9,'biber',gauben=(0,2),hinten=(1,),reihe_=1);h.kamin(.66,5.2,4,0,1);laden_innen(h,W,T);stube(h,W,T,3,5);stube(h,W,T,6,6)
    h.setze('markise_rot',4,0,0);h.setze('schild_kessel',3.9,-.2,2.75) if 0 else None;h.setze('geschirr',.6,-.42,1.0,20);h.setze('korb_brot',1.3,-.42,1.0,70);h.setze('sack',.5,-.7,-.2);h.setze('blumenkasten_rot',1,-.09,4.02);h.setze('blumenkasten_rot',5,-.09,4.02);fleck(h,'ziegel_a',.25,5.4615);fleck(h,'putz_b',2.4,.6,'hinten')
@haus('stadt_laube','6 m, blauer Putz über einem Laubengang aus Sandstein, Schweifgiebel, Schieferdach')
def _(h):
    W,T,g=6,10,3;anfang(h,W);seiten(h,W,T,g);reihe(h,'sockel_stadt',W,0);decken(h,W,T,g,4)
    reihe(h,'arkade_feld',W,0);fassade(h,W,0,['laden_fenster_gruen','laden_tuer_gruen','laden_fenster_gruen'],None,'tuer_bohlen',y=2);
    for x in(0,2,4):schwelle(h,x)
    for z in(3,6):fassade(h,W,z,['putz_fenster_blau']*3 if z==3 else['putz_fenster_blau','putz_fenster_blau','putz_fenster_blau'],'laden_offen_rot' if z==3 else None);reihe(h,'gesims_sand',W,z);ecken(h,W,T,z,'ecke_quader',('vl','vr'))
    hof(h,W,T,g);giebeldach(h,W,T,9,'schiefer','giebel_schweif_6_blau',gauben=((2,0),(1,1)));h.kamin(.66,7.2,4,0,0);laden_innen(h,W,T,2);stube(h,W,T,3,7);stube(h,W,T,6,8)
    h.setze('standlaterne',3,1.0,2.35) if 0 else None;h.setze('laterne',3.95,1.82,2.05) if 0 else h.setze('laterne',2.05,1.79,1.95);h.lampe(2.05,1.4,1.9,.45);h.setze('kiste',.65,1.5,0,8);h.setze('fass',5.4,1.45,0);h.setze('bank',4.9,1.45,0) if 0 else None
    fleck(h,'ziegel_b',1.25,5.4615,T=T);fleck(h,'ziegel_a',4.25,8.4615,T=T);fleck(h,'putz_a',2.5,3.4,'hinten',T)
@haus('stadt_kontor','8 m breites Handelshaus aus Ziegel, vier Geschosse, Ladetore übereinander, Winde im Treppengiebel')
def _(h):
    W,T,g=8,10,4;anfang(h,W,(.80,.80,.82));seiten(h,W,T,g);reihe(h,'sockel_stadt',W,0);decken(h,W,T,g,4)
    fassade(h,W,0,['ziegel_halb','ziegel_fenster','ziegel_tor','ziegel_tuer','ziegel_halb'],'laden_offen_rot','tuer_rot');schwelle(h,3);schwelle(h,5)
    for z in(3,6,9):fassade(h,W,z,['ziegel_halb','ziegel_fenster','ziegel_tor','ziegel_fenster','ziegel_halb'],'laden_offen_rot' if z<9 else None);reihe(h,'gesims_sand',W,z)
    for z in(0,3,6,9):ecken(h,W,T,z,'ecke_quader',('vl','vr'))
    hof(h,W,T,g);giebeldach(h,W,T,12,'biber','giebel_stufen_8',gauben=((1,0),(3,0),(2,1)));h.setze('winde',4,0,14.62)
    for z in(0,3,6,9):
        for y in(4,6):h.setze('pfosten_holz',4,y,z)
        for x,y,n,d in((.8,8.9,'fass',0),(1.5,9.1,'fass',40),(.8,8.2,'fass',80),(2.6,9.2,'kiste',5),(1.0,4.6,'sack',10),(1.5,4.9,'sack',70),(.9,5.6,'kiste',88),(3.0,6.6,'sack',30)):h.setze(n,x,y,z,d+z*7)
        h.lampe(2.4,3.4,z+2.1,1.)
    h.setze('tisch',1.4,1.6,0,90);h.setze('hocker',2.2,1.6,0);h.setze('regal',.33,2.9,0,90);h.setze('standlaterne',1.4,1.4,.77);h.setze('schild_anker',1.05,-.18,3.4);h.setze('laterne',5.15,-.16,2.0);h.lampe(5.15,-.5,1.9,.35);h.setze('fass',.7,-.6,-.2);h.setze('kiste',7.2,-.6,-.2,8);h.setze('sack',7.2,-.6,.35)
    fleck(h,'ziegel_a',5.25,5.4615,T=T);fleck(h,'ziegel_b',.25,2.4615,T=T);fleck(h,'putz_a',6.35,8.2,T=T);fleck(h,'putz_b',.1,6.9,T=T);fleck(h,'ziegel_a',2.5,7.2308,'hinten',T);fleck(h,'putz_a',4.5,3.6,'hinten',T);fleck(h,'ziegel_b',.25,11.7692,T=T)
@haus('stadt_fischer','4 m, zwei Geschosse roter Putz, Schweifgiebel, offener Fischladen')
def _(h):
    W,T,g=4,8,2;anfang(h,W);seiten(h,W,T,g);reihe(h,'sockel_stadt',W,0);decken(h,W,T,g)
    fassade(h,W,0,['laden_theke_rot','laden_tuer_rot'],None,'tuer_bohlen');schwelle(h,2);fassade(h,W,3,['putz_fenster_rot']*2,'laden_offen_gruen');reihe(h,'gesims_sand',W,3);ecken(h,W,T,3,'ecke_quader',('vl','vr'));hof(h,W,T,g)
    giebeldach(h,W,T,6,'biber','giebel_schweif_4_rot');h.kamin(.65,5.2,3,0,0);laden_innen(h,W,T);stube(h,W,T,3,9);h.setze('fischkisten',1,-.95,-.2,4);h.setze('fischkisten',1,-.42,1.0) if 0 else h.setze('korb_brot',.6,-.42,1.0);h.setze('reusen',3.1,-.62,-.2,90) if 0 else None;h.setze('blumenkasten_weiss',3,-.09,4.02);fleck(h,'ziegel_b',1.25,5.1538);fleck(h,'putz_a',1.3,2.2,'hinten')
@haus('stadt_eckhaus','6 m, Ende der Zeile: links Brandwand, rechts freie Giebelseite mit Fachwerk, Erker über der Tür')
def _(h):
    W,T,g=6,8,2;anfang(h,W);seiten(h,W,T,g,rechts=False);reihe(h,'sockel_stadt',W,0);reihe(h,'sockel_stadt',T,0,T=8,wer='vorn') if 0 else None
    for i in range(0,T,2):x,y,d=h.auf(O_,W,T,'rechts',i);h.setze('sockel_stadt',x,y,0,d)
    decken(h,W,T,g);fassade(h,W,0,['putz_fenster_ocker','putz_tuer_ocker','putz_fenster_ocker'],'laden_offen_rot','tuer_rot');schwelle(h,2);fassade(h,W,3,['fachwerk_fenster','erker_feld','fachwerk_fenster'],'laden_offen_rot');h.setze('erker_fuss',2,0,3);h.setze('erker_dach',2,0,6)
    for z in(0,):ecken(h,W,T,z,'ecke_quader',('vl','vr'))
    fassade(h,W,0,['putz_voll_ocker','putz_fenster_ocker','putz_fenster_ocker','putz_voll_ocker'],'laden_offen_rot',T=T,wer='rechts');fassade(h,W,3,['fachwerk_mann','fachwerk_fenster','fachwerk_fenster','fachwerk_mann'],'laden_offen_rot',T=T,wer='rechts');[h.setze('gesims_holz',*h.auf(O_,W,T,'rechts',i)[:2],3,90) for i in range(0,T,2)];h.setze('gesims_holz',0,0,3);h.setze('gesims_holz',4,0,3);hof(h,W,T,g)
    for x in range(0,W,2):
        for sg in(0,1):
            for i in range(4):
                if x==2 and sg==0 and i in(1,2):
                    if i==1:h.setze('dach_schindel_gaube',x,1,6+STEIG)
                    continue
                n='dach_schindel_feld_'+'ab'[(x//2+i+sg)%2];h.setze(n,*((x,i,6+i*STEIG,0) if not sg else(x+2,T-i,6+i*STEIG,180)))
            h.setze('dach_schindel_traufe',*((x,0,6,0) if not sg else(x+2,T,6,180)))
        h.setze('dach_schindel_first',x,T/2,6+4*STEIG)
    a='dach_schindel_';h.setze(a+'ortgang_traufe_r',W,0,6);h.setze(a+'ortgang_traufe_l',W,T,6,180);[(h.setze(a+'ortgang_r',W,i,6+i*STEIG),h.setze(a+'ortgang_l',W,T-i,6+i*STEIG,180)) for i in range(4)];h.setze(a+'first_ende_r',W,T/2,6+4*STEIG);x,y,d=h.auf(O_,W,T,'rechts',0);h.setze('giebel_fachwerk_8',x,y,6,d);x,y,d=h.auf(O_,W,T,'rechts',4);h.setze('fenster',x,y,6.75,d);x,y,d=h.auf(O_,W,T,'links',0);h.setze('brand_giebel_8',x,y,6,d)
    firstsack(h,W,T,6,T/2*STEIG,.024*W,False);h.kamin(.66,5.2,3,0,1);laden_innen(h,W,T);stube(h,W,T,3,10);h.setze('schild_kessel',3.95,-.3,2.6) if 0 else h.setze('schild_kessel',.35,-.25,2.55);h.setze('laterne',3.9,-.16,2.0);h.lampe(3.9,-.5,1.9,.35);h.setze('tisch',5.0,-1.2,-.2);h.setze('bank',5,-1.9,-.2);h.setze('bank',5,-.5,-.2);h.setze('efeu',6.17,6.6,-.2,90)
@haus('leuchtturm','20 m hoher gekalkter Turm auf Felsfuß, Wendeltreppe bis zum Umgang, Laternenhaus mit Feuerkorb')
def _(h):
    h.hub=.9;h.durchhang=0;h.fein=1;h.setze('turm_sockel',0,0,0)
    for k in range(5):h.setze(f'turm_ring_{k}',0,0,3*k);h.setze('turm_treppe',0,0,3*k)
    h.setze('turm_galerie',0,0,15);h.setze('turm_laterne',0,0,15,-112.5);h.setze('turm_dach',0,0,17.55,-112.5);h.lampe(0,0,16.75,6.);h.lampe(0,-1.2,2.2,.8);h.lampe(1.2,0,8.2,.6)
    h.setze('platz_stufen',-1,-3.75,0);h.setze('platz_stufen',-1,-5.01,-.45)
    h.setze('tuer_bohlen',-.52,-3.18,0,-70);h.setze('laterne',1.05,-3.22,2.1);h.lampe(1.05,-3.6,2.0,.4);h.setze('seilrolle',2.4,-2.75,0,30)
def freiwand(h):h.hub=0.;h.fein=1;h.durchhang=0
def an(h,n,x,z,vor=0.,d=0):h.setze(n,x,.012-vor,z,d)
@haus('seitenwand_10','Vorsatz für eine freie Brandwand, 10 m tief und drei Geschosse hoch: Zunftbild, Blendfenster, Schuppen, Wein, Anker, Netz')
def _(h):
    freiwand(h);h.setze('schuppen',.55,0,0);h.setze('fass',5.15,-.55,0);h.setze('koerbe',6.1,-.6,0,10);h.setze('leiter',7.35,-.12,0) if 1 else None
    h.setze('spur_wandbild',5.0,.012,4.55);[an(h,'blendfenster',x,z) for x,z in((1.7,4.15),(1.7,7.1),(8.35,7.1))];[an(h,'maueranker',x,z) for x,z in((6.95,3.2),(.7,6.2),(3.1,6.2),(6.95,6.2),(9.35,6.2))];h.setze('efeu',8.6,-.01,0);h.setze('efeu',9.3,-.012,.0);h.setze('efeu',8.9,-.015,2.5);an(h,'spur_putz_a',3.0,.9+1.9);an(h,'spur_ziegel_a',6.25,3+4/13);an(h,'spur_putz_b',.1,5.2);an(h,'spur_ziegel_b',2.75,.2+24*1/13+6);h.setze('laub_rand',6.6,-.02,.0)
@haus('seitenwand_8','Vorsatz für eine freie Brandwand, 8 m tief und drei Geschosse hoch: Blendfenster, Anker, Netz zum Trocknen, Wein')
def _(h):
    freiwand(h);[an(h,'blendfenster',x,z) for x,z in((2.0,4.15),(6.0,4.15),(4.0,7.1))];[an(h,'maueranker',x,z) for z in(3.2,6.2) for x in(.7,3.0,5.0,7.3)];an(h,'netz_wand',5.3,2.35);h.setze('efeu',1.2,-.01,0);h.setze('efeu',1.7,-.013,1.9);h.setze('netzhaufen',5.6,-.85,0,20);h.setze('koerbe',3.7,-.6,0,-14);h.setze('laub_rand',2.0,-.02,0);an(h,'spur_ziegel_b',3.25,3+8/13);an(h,'spur_putz_a',5.6,6.5);an(h,'spur_putz_b',.3,6.6);an(h,'spur_ziegel_a',2.5,.0+4/13)
STADT=[n for n in HAEUSER if n.startswith(('stadt_','seitenwand_')) or n=='leuchtturm']
KAMS={n:dict(a=[((-5,-15,1.7),(3.4,1,6.2),25),((14,-12,1.7),(3.4,1,6.0),25),((-7,20,3),(3,6,6),25)],i=[((2.2,.5,2.2),(1.6,7,1.2),17),((2.2,.5,5.2),(1.6,7,4.2),17)]) for n in STADT}
KAMS['leuchtturm']=dict(a=[((-12,-24,1.7),(0,0,9.6),24),((3.5,-7,17.8),(0,0,17.2),24)],i=[((.9,-1.4,1.9),(-.2,.6,3.4),16)])
if __name__=='__main__':
    import teile;bpy.ops.wm.read_factory_settings(use_empty=True)
    for n in teile.wahl({k:v for k,v in HAEUSER.items() if k in STADT}):H.baue(n)
