"""Häuser der gegründeten Orte (O41): je Haus drei Ausbaustufen auf demselben Platz von 4,20 x 4,40 m.
blender -b -P ortshaus.py -- [Namen] [--teil i/n]    baut; ortshaus.py -- bild HAUS k,WER,FASSUNG ...   Prüfbilder, WER = stufen oder 1..3 (dann die drei Fassungen dieser Stufe); ortshaus.py -- innen NAME
Raster 4 x 4 m, Hausmitte im Raster = (2,2). Die Dateien haben ihren Ursprung in der Hausmitte auf dem Fußboden. Sockel reicht 1 m tiefer.
Frei bleiben: 1,2 m vor der Tür bis zur Hausmitte und der Querweg zu den Plätzen bei x = +-0,76 und +-1,40 (Server/karte.py innen)."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bauen,fernhaus,haeuser as H
from haeuser import *
UEBER=.65 # Dachüberstand ab Achse: 0,45 m vorn und 0,55 m seitlich über den Grundriss, dazu kommt bis 4 cm Verzug. Grenze von wirtschaft: 0,55 und 0,60 m, im Ortskern stehen Häuser ab 5,56 m
def masse(alt,neu,sx=1.,sy=1.,sz=1.):
    """Teil in eigener Größe unter eigenem Namen."""
    st,ko,ex=hol_teil(alt);S=np.array([sx,sy,sz],np.float32);st=[Netz(N.co*S,N.tri,N.no,N.uv,N.fa,N.mat) for N in st] # gekürzte Traufen bleiben gekürzt
    for N in st:n=N.no/S;N.no=n/np.maximum(np.linalg.norm(n,axis=-1,keepdims=True),1e-6)
    K_=[]
    for k in ko:k=dict(k);k['mitte']=[a*b for a,b in zip(k['mitte'],S.tolist())];q=round(k.get('dreh',0))%180==90;k['mass']=[a*b for a,b in zip(k['mass'],(sy,sx,sz) if q else (sx,sy,sz))] if 'mass' in k else k.get('mass');K_.append(k)
    bauen._c[neu]=(st,K_,ex)
def kuerzen(n):
    """Traufe entlang der Dachneigung einkürzen, die Neigung bleibt."""
    st,ko,ex=laden(n);r=np.array([0,1,STEIG])/SL;k=1.
    while min(float((N.co[:,1]+np.where(N.co@r<0,(N.co@r)*(k-1),0)*r[1]).min()) for N in st)<-UEBER:k-=.01 # die Dicke zählt mit
    for N in st:t=N.co@r;N.co=(N.co+np.where(t<0,t*(k-1),0)[:,None]*r).astype(np.float32)
    bauen._c[n]=(st,ko,ex)
def leine(L):
    st,ko,ex=laden('waescheleine_hemden');aus=[]
    for N in st:
        k=fernhaus.stuecke(N);x=N.co[N.tri][...,0];m=np.zeros(len(N),bool)
        for i in np.unique(k):
            q=k==i;a,b=x[q].min(),x[q].max()
            if b-a>3 or b<L-.05:m|=q
        N=auswahl(N,m);N.co[:,0]=np.minimum(N.co[:,0],L);aus.append(N)
    bauen._c['leine_kurz']=(aus,[],ex)
def vorbereiten():
    for a in('stroh','schindel','schiefer'):
        for t in('traufe','ortgang_traufe_l','ortgang_traufe_r'):kuerzen(f'dach_{a}_{t}')
    for a in('stroh','schindel','schiefer'):
        for t in('l','r'):
            st,ko,ex=hol_teil(f'dach_{a}_first_ende_{t}') # Firstenden ragten am weitesten über den Giebel
            for N in st:N.co[:,0]=np.where(N.co[:,0]*(-1 if t=='l' else 1)>0,N.co[:,0]*.93,N.co[:,0])
    for t in('krug','hammer','honig','schuh','brezel','wache','blatt'):masse('zunft_'+t,'zunft_'+t,.72,.72,.72)
    masse('bett','bett_schmal',.83,.81);masse('bett','bett_breit',1.31,.81);masse('herd','herd',.80);masse('tisch','tisch_klein',.80,.86);masse('bank','bank_kurz',.75)
    for t in('schaft','stueck','kopf'):masse('schornstein_'+t,'schornstein_'+t,.72,.72)
    masse('stuetze_kurz','leinenpfahl',.7,.7,1.95);leine(3.1)
    masse('hobelbank','hobelbank_kurz',.92);masse('theke','theke_kurz',.62,.92);masse('karren','karren_klein',.72,.78,.85);masse('glocke','wachglocke');masse('kraeuter','kraeuter_kurz',.72,1,.85)
    for t in('leer','gemuese','toepfer'):masse('stand_'+t,'markt_'+t,1.27,1.24,1.)
SEITE_FREI=False
BEIWERK={} # Dinge draußen, stehen auf dem Gelände und gehören nicht ins Hausnetz
def haelfte(h,z,front,tuer,seite,hinten,knoten,la,blatt):
    """Ein Erdgeschoss mit Tür genau in der Mitte: halbes Feld, Türfeld, halbes Feld."""
    O_=(0,0);h.ring(O_,4,4,z,knoten,((2,0),))
    for x in(1,3):h.setze(knoten,x,0,z)
    h.wand(O_,4,4,z,'vorn',[front,tuer,front],None,blatt);h.wand(O_,4,4,z,'rechts',seite[0],la);h.wand(O_,4,4,z,'links',seite[1],la);h.wand(O_,4,4,z,'hinten',hinten)
def wohnen(h,breit):
    """Vorn rechts Herd, vorn links Tisch, hinten Betten; Mittelgang und Querweg frei."""
    h.setze('herd',3.86,.84,0,-90);h.lampe(2.7,.84,.9,1.5)
    h.setze('tisch_klein',.53,.93,0,90);h.setze('hocker',1.12,.75,0,70);h.setze('geschirr',.52,1.05,.77,80);h.setze('kerze',.55,.55,.77);h.lampe(.6,.55,1.35)
    for s in(-1,1):h.setze('bett_breit' if breit else 'bett_schmal',2+s*(1.11 if breit else .76),2.98,0)
    if not breit:h.setze('truhe',3.55,3.25,0,-90);h.setze('regal',.33,3.2,0,90)
    h.setze('wandhaken',2.02,3.86,1.75);h.setze('schuhe',2.0,3.6,0,170)
def flach(art,f,giebel=None):
    """Dachteile und Giebel mit geringerer Neigung (Anteil f), entstehen beim ersten Gebrauch. Liefert den neuen Artnamen."""
    if giebel:
        a,n=f'giebel_{giebel}_4',f'giebel_{giebel}f{round(f*100)}_4'
        if n not in bauen._c:masse(a,n,1,1,f);N=fernhaus.teil(a);fernhaus._f[n]=Netz(N.co*np.array([1,1,f],np.float32),N.tri,N.no,N.uv,N.fa,N.mat)
        return f'{giebel}f{round(f*100)}'
    z=f'{art}f{round(f*100)}'
    for t in('traufe','first','feld_a','feld_b','ortgang_l','ortgang_r','ortgang_traufe_l','ortgang_traufe_r','first_ende_l','first_ende_r'):
        if f'dach_{z}_{t}' not in bauen._c:masse(f'dach_{art}_{t}',f'dach_{z}_{t}',1,1,f)
    return z
def dach_(h,z,art,f=1.,quer=False,giebel='fachwerk',gauben=()):
    """Dach über 4 x 4 m. f<1 flacher, quer: Giebel zur Schauseite."""
    if f<1:giebel=flach(art,f,giebel);art=flach(art,f)
    s=Haus('dach');s.dach((0,0),4,4,z,art,gauben=gauben,giebel=giebel);s.licht=[]
    s.l=[(q[0],q[1],q[2],z+(q[3]-z)*f,*q[4:]) for q in s.l];h.rein(s,4 if quer else 0,0,90 if quer else 0)
def kleb(h,art,wer,z,f=.66):
    """Schmales Klebdach vor einer Hausseite, macht den Baukörper breiter."""
    if SEITE_FREI and wer in('links','rechts'):return
    a=f'dach_{flach(art,f) if f<1 else art}_'
    for i in(0,2):x,y,d=h.auf((0,0),4,4,wer,i);h.setze(a+'traufe',x,y,z,d)
    for i,s in((0,'l'),(4,'r')):x,y,d=h.auf((0,0),4,4,wer,i);h.setze(a+'ortgang_traufe_'+s,x,y,z,d)
    for i in((.02,3.98) if wer=='vorn' else(.02,2,3.98)):x,y,d=h.auf((0,0),4,4,wer,i);h.setze('klebknagge',x,y,z-.03,d) # vorn sitzt in der Mitte die Tür
def schlot(h,x,y,z,bis,schaft=0):
    for i in range(schaft):h.setze('schornstein_schaft',x,y,z);z+=3
    i=0
    while z<bis-.3:h.setze('schornstein_stueck',x,y,z,90*(i%2));z+=1;i+=1
    h.setze('schornstein_kopf',x,y,z)
LEINE=[('leinenpfahl',-.62,4.0,0),('leinenpfahl',-.62,.85,0),('leine_kurz',-.62,4.0,-90,2.12)]
def draussen(h,a,b=None,c=None):
    """Dinge am Haus je Fassung a, b, c. Rechts neben der Tür bleibt der Ablageplatz frei."""
    BEIWERK[h.name]=dict(a=a,b=b if b is not None else a,c=c if c is not None else a)
def unten(h,w,tuer='tuer_bohlen',la=None,vorn=None,hinten=None,seite=None,offen=False,boden='boden_dielen',pf=None):
    """Sockel, Boden und Wände des Erdgeschosses in der Bauweise w."""
    O_=(0,0);h.sockel2(O_,4,4);h.boden(O_,4,4,0,boden);pf=pf or('pfosten_stein' if w=='stein' else 'pfosten_holz')
    sei=seite or {'bohlen':(['bohlen_voll','bohlen_fenster'],['bohlen_voll','bohlen_fenster']),'fachwerk':(['fachwerk_a','fachwerk_fenster'],['fachwerk_b','fachwerk_fenster']),'stein':(['stein_voll','stein_fenster'],['stein_voll_b','stein_fenster'])}[w]
    hin=hinten or {'bohlen':['bohlen_voll']*2,'fachwerk':['fachwerk_a','fachwerk_b'],'stein':['stein_voll','stein_voll_b']}[w]
    if offen:
        h.ring(O_,4,4,0,pf,((2,0),));h.setze('front_offen',0,0,0);h.wand(O_,4,4,0,'rechts',sei[0],la);h.wand(O_,4,4,0,'links',sei[1],la);h.wand(O_,4,4,0,'hinten',hin)
    else:haelfte(h,0,vorn or w+'_luke_halb',w+'_tuer',sei,hin,pf,la,tuer)
def oben(h,vorn,seite,la,hinten=('fachwerk_a','fachwerk_b')):
    O_=(0,0);h.boden(O_,4,4,3,'boden_dielen');h.ring(O_,4,4,3,'pfosten_holz');h.wand(O_,4,4,3,'vorn',vorn,la);h.wand(O_,4,4,3,'rechts',seite,la);h.wand(O_,4,4,3,'links',seite[::-1],la);h.wand(O_,4,4,3,'hinten',list(hinten))
def licht_vorn(h,x=.55,z=2.0,vor=.125,n='laterne'):h.an((0,0),4,4,'vorn',n,x,z,vor);h.lampe(x,-vor-.3,z-.1,.35)
G='laden_offen_gruen'
# ---------------------------------------------------------------- Wohnhaus: schmal und hoch, Traufe vorn
HACK=[('hackklotz',5.35,1.2,25)];BANK=[('bank_kurz',.72,-.52,0)];HOLZ=[('holzstapel',4.30,2.9,90)]
@haus('ort_wohnhaus_1','Wohnhaus Stufe 1: Bohlenhaus, Strohdach, zwei Betten')
def _(h):
    unten(h,'bohlen');dach_(h,3,'stroh',giebel='bretter');wohnen(h,False);schlot(h,3.38,.84,2.95,5)
    draussen(h,BANK+HOLZ+LEINE+HACK+[('eimer',1.5,-.42,40)],BANK+LEINE+[('fass',4.45,.35,0),('heugabel',4.17,1.6,90)],HOLZ+[('fass',-.55,.4,0),('korb_brot',.75,-.45,0),('leiter',-.17,2.6,-90),('besen',4.17,.6,90)])
@haus('ort_wohnhaus_2','Wohnhaus Stufe 2: Fachwerk mit Stockwerk, Schindeldach, vier Schlafplätze')
def _(h):
    unten(h,'fachwerk',la=G);oben(h,['fachwerk_fenster']*2,['fachwerk_mann','fachwerk_fenster'],G);dach_(h,6,'schindel');schlot(h,3.38,.84,2.95,8,1);wohnen(h,True);h.setze('kraeuter',.75,.2,2.6,180);licht_vorn(h,1.18,2.15)
    draussen(h,BANK+HOLZ+LEINE+HACK+[('eimer',1.5,-.42,40),('fass',-.62,.2,15)],BANK+LEINE+[('fass',4.45,.35,0),('blumentopf',1.3,-.42,0),('schleifstein',4.75,2.2,90)],HOLZ+[('fass',-.55,.4,0),('blumentopf',.35,-.45,0),('kiste',.95,-.5,5),('leiter',-.17,2.6,-90)])
@haus('ort_wohnhaus_3','Wohnhaus Stufe 3: unten Bruchstein, Klebdach über der Tür, Schieferdach mit Gaube, Blumen')
def _(h):
    O_=(0,0);unten(h,'stein','tuer_rot',G);oben(h,['fachwerk_fenster']*2,['fachwerk_kreuz','fachwerk_fenster'],G);dach_(h,6,'schiefer',gauben=(0,));schlot(h,3.38,.84,2.95,8,1);kleb(h,'schiefer','vorn',2.70,1.)
    for x in(1,3):h.an(O_,4,4,'vorn','blumenkasten_rot',x,4.02)
    wohnen(h,True);h.setze('teppich',2.0,1.15,0,90);h.setze('kraeuter',.75,.24,2.6,180);licht_vorn(h,1.18,1.95,.17);h.setze('efeu',-.19,1.9,-.55,-90)
    draussen(h,BANK+HOLZ+LEINE+[('eimer',1.5,-.45,40),('fass',-.62,.2,15),('blumentopf',-.05,-.5,0),('blumentopf',4.35,-.35,50)],BANK+LEINE+[('blumentopf',1.32,-.45,0),('fass',4.5,.35,0),('kiste',4.62,1.4,90)],HOLZ+[('blumentopf',.30,-.45,0),('blumentopf',.66,-.5,40),('blumentopf',1.0,-.44,80),('standlaterne',1.32,-.45,0),('leiter',-.22,3.3,-90)])
# ---------------------------------------------------------------- Werkstatt: ein Geschoss, offene Front, flaches breites Dach
def schmieden(h):
    """Esse und Amboss links, Hobelbank rechts, Werkzeug hinten."""
    h.setze('esse',1.05,3.27,0);h.lampe(1.05,2.85,1.35,2.2);h.setze('amboss',.85,.98,0,200)
    h.setze('hobelbank_kurz',3.50,.95,0,-90);h.setze('werkzeugwand',2.95,3.86,1.35);h.setze('schleifstein',3.10,3.10,0,20);h.setze('eimer',2.18,3.55,0)
    h.lampe(3.2,1.0,2.2,.8)
KOHLE=[('kiste',4.62,2.6,90),('fass',4.47,.5,0)]
@haus('ort_werkstatt_1','Werkstatt Stufe 1: offener Bohlenschuppen, Esse und Hobelbank, Schindeldach')
def _(h):
    unten(h,'bohlen',offen=True,seite=(['bohlen_voll','bohlen_fenster'],['bohlen_voll']*2),boden='boden_stein');dach_(h,3,'schindel',.62,giebel='bretter');schlot(h,1.05,3.66,2.95,4.6);schmieden(h)
    draussen(h,KOHLE+[('hackklotz',5.3,1.6,25),('eimer',.35,-.45,0),('holzstapel',-.42,2.6,90)],KOHLE+[('trog',.75,-.5,0),('leiter',-.17,2.8,-90)],HOLZ+[('fass',-.55,.6,0),('kiste',.6,-.5,8)])
@haus('ort_werkstatt_2','Werkstatt Stufe 2: Fachwerk, seitliche Klebdächer, Zunftschild')
def _(h):
    unten(h,'fachwerk',la='laden_offen_rot',offen=True,seite=(['fachwerk_a','fachwerk_fenster'],['fachwerk_b','fachwerk_mann']),boden='boden_stein');dach_(h,3,'schindel',.62);kleb(h,'schindel','links',2.25);kleb(h,'schindel','rechts',2.25);schlot(h,1.05,3.66,2.95,4.6);schmieden(h);h.setze('zunft_hammer',.0,-.15,2.35);licht_vorn(h,4.0,2.1,.15)
    draussen(h,KOHLE+[('holzstapel',-.42,2.6,90),('eimer',.35,-.45,0),('trog',4.55,1.6,90)],KOHLE+[('trog',.75,-.5,0),('holzstapel',-.42,2.6,90)],HOLZ+[('fass',-.55,.6,0),('fass',-.55,1.4,40),('kiste',.6,-.5,8)])
@haus('ort_werkstatt_3','Werkstatt Stufe 3: Bruchstein, Schieferdach, Klebdach ringsum, Zunftschild und Laternen')
def _(h):
    unten(h,'stein',la='laden_offen_rot',offen=True,boden='boden_stein',seite=(['stein_voll','stein_fenster'],['stein_fenster','stein_voll_b']));dach_(h,3,'schiefer',.70);kleb(h,'schiefer','links',2.35);kleb(h,'schiefer','rechts',2.35);schlot(h,1.05,3.66,2.95,5.0);schmieden(h);h.setze('zunft_hammer',.0,-.20,2.35);licht_vorn(h,4.0,2.1,.2)
    draussen(h,KOHLE+[('holzstapel',-.45,2.6,90),('trog',4.60,1.6,90),('blumentopf',-.05,-.5,0)],KOHLE+[('trog',.75,-.5,0),('holzstapel',-.45,2.6,90)],HOLZ+[('fass',-.55,.6,0),('fass',-.55,1.4,40),('kiste',.6,-.5,8)])
# ---------------------------------------------------------------- Ackerhof: ein Geschoss, breit und niedrig
def hofleben(h):
    h.setze('handmuehle',.68,3.25,0,0);h.setze('sack',1.45,3.55,0,20);h.setze('garben',3.35,3.40,0,0);h.setze('kiste',2.45,3.50,0,3);h.setze('sack',2.45,3.52,.55,60)
    h.setze('tisch_klein',.53,.93,0,90);h.setze('hocker',1.12,.75,0,70);h.setze('geschirr',.52,1.05,.77,80);h.setze('kerze',.55,.55,.77);h.lampe(.6,.55,1.35);h.setze('herd',3.86,.84,0,-90);h.lampe(2.7,.84,.9,1.5)
KARREN=[('karren_klein',-.72,2.3,0)];GARBEN=[('garben',4.60,2.9,90),('garben',4.62,1.9,60)]
@haus('ort_hof_1','Ackerhof Stufe 1: niedriges Bohlenhaus unter Stroh, Garben, Karren')
def _(h):
    unten(h,'bohlen');dach_(h,3,'stroh',.78,giebel='bretter');schlot(h,3.38,.84,2.95,4.7);hofleben(h)
    draussen(h,KARREN+GARBEN+[('heugabel',.75,-.14,0),('trog',.75,-.62,0)],KARREN+GARBEN[:1]+[('sack',.45,-.42,0),('sack',.92,-.45,50),('heugabel',4.17,1.2,90)],GARBEN+[('fass',-.5,.5,0),('holzstapel',-.42,2.6,90),('korb_brot',.7,-.45,0)])
@haus('ort_hof_2','Ackerhof Stufe 2: Fachwerk unter Stroh, Schleppdächer an beiden Seiten')
def _(h):
    unten(h,'fachwerk',la=G);dach_(h,3,'stroh',.78);kleb(h,'stroh','links',2.25);kleb(h,'stroh','rechts',2.25);schlot(h,3.38,.84,2.95,4.7);hofleben(h);licht_vorn(h,1.18,2.15)
    draussen(h,KARREN+GARBEN+[('heugabel',.75,-.14,0),('trog',.75,-.62,0)],KARREN+GARBEN[:1]+[('sack',.45,-.42,0),('sack',.92,-.45,50),('fass',4.5,.5,0)],GARBEN+[('fass',-.5,.5,0),('holzstapel',-.42,2.6,90),('korb_brot',.7,-.45,0)])
@haus('ort_hof_3','Ackerhof Stufe 3: Bruchstein, Schindeldach mit Heugiebel zur Schauseite, Ladebaum')
def _(h):
    unten(h,'stein','tuer_rot',G);dach_(h,3,'schindel',.86,quer=True,giebel='bretter');schlot(h,3.38,.84,2.95,5.0);hofleben(h);licht_vorn(h,1.18,2.1,.17);h.setze('efeu',4.19,2.1,-.55,90)
    draussen(h,KARREN+GARBEN[:1]+[('heugabel',.75,-.19,0),('trog',.75,-.66,0),('blumentopf',4.35,-.4,0)],KARREN+[('sack',.45,-.45,0),('sack',.92,-.48,50),('garben',4.7,1.2,0)],GARBEN[:1]+[('fass',-.55,.5,0),('holzstapel',-.45,2.6,90),('korb_brot',.7,-.5,0)])
# ---------------------------------------------------------------- Gasthaus: ein Geschoss unter großem Dach
def gastraum(h):
    h.setze('theke_kurz',1.95,3.32,0);h.setze('fass_liegend',.58,3.25,0,90);h.setze('regal',3.67,3.25,0,-90);h.setze('geschirr',1.6,3.3,1.10);h.setze('kerze',2.55,3.3,1.10);h.lampe(2.5,3.1,1.7,1.2)
    h.setze('tisch_klein',.53,.93,0,90);h.setze('hocker',1.12,.75,0,70);h.setze('geschirr',.52,1.05,.77,80);h.setze('kerze',.55,.55,.77);h.lampe(.6,.55,1.35,1.2);h.setze('herd',3.86,.84,0,-90);h.lampe(2.7,.84,.9,1.6)
WIRT=[('bank_kurz',.72,-.52,0),('fass',-.55,.35,0),('fass',-.52,1.15,40)]
@haus('ort_gasthaus_1','Gasthaus Stufe 1: Bohlenhaus unter hohem Stroh, Krugschild, Bank')
def _(h):
    unten(h,'bohlen');dach_(h,3,'stroh',quer=True,giebel='bretter');schlot(h,3.38,.84,2.95,5);gastraum(h);h.setze('zunft_krug',1.12,-.13,2.45);licht_vorn(h,2.85,2.15)
    draussen(h,WIRT+HOLZ,WIRT[:1]+[('fass',4.5,.4,0),('kiste',4.62,1.4,90),('standlaterne',1.35,-.4,0)],[('fass',.35,-.5,0),('fass',1.05,-.5,30),('holzstapel',-.42,2.4,90),('blumentopf',4.35,-.3,0)])
@haus('ort_gasthaus_2','Gasthaus Stufe 2: Fachwerk unter Schindeln, zwei Gauben, Klebdächer')
def _(h):
    unten(h,'fachwerk',la='laden_offen_rot');dach_(h,3,'schindel',gauben=(0,1));kleb(h,'schindel','links',2.25);kleb(h,'schindel','rechts',2.25);schlot(h,3.38,.84,2.95,5);gastraum(h);h.setze('zunft_krug',1.12,-.13,2.45);licht_vorn(h,2.85,2.15);h.lampe(1,1.6,3.9,1.);h.lampe(3,1.9,3.9,1.)
    draussen(h,WIRT+HOLZ,WIRT[:1]+[('fass',4.5,.4,0),('kiste',4.62,1.4,90),('blumentopf',1.35,-.42,0)],[('fass',.35,-.5,0),('fass',1.05,-.5,30),('holzstapel',-.42,2.4,90),('blumentopf',4.35,-.3,0)])
@haus('ort_gasthaus_3','Gasthaus Stufe 3: Bruchstein unter Schiefer, zwei Gauben, Klebdach ringsum, Laternen')
def _(h):
    unten(h,'stein','tuer_rot','laden_offen_rot');dach_(h,3,'schiefer',gauben=(0,1));kleb(h,'schiefer','links',2.35);kleb(h,'schiefer','rechts',2.35);schlot(h,3.38,.84,2.95,5);gastraum(h);h.setze('teppich',2.0,1.15,0,90);h.setze('zunft_krug',1.12,-.17,2.45);licht_vorn(h,2.85,2.1,.17);h.lampe(1,1.6,3.9,1.);h.lampe(3,1.9,3.9,1.)
    draussen(h,WIRT+HOLZ+[('blumentopf',4.35,-.35,0)],WIRT[:1]+[('fass',4.5,.4,0),('kiste',4.62,1.4,90),('blumentopf',1.35,-.45,0),('blumentopf',.05,-.45,0)],[('fass',.35,-.55,0),('fass',1.05,-.55,30),('holzstapel',-.45,2.4,90),('blumentopf',4.35,-.35,0)])
# ---------------------------------------------------------------- Heim: Giebel zur Schauseite, Tuch in der Farbe des Besitzers (eigenes Netz)
def heimleben(h):
    h.setze('herd',3.86,.84,0,-90);h.lampe(2.7,.84,.9,1.5);h.setze('tisch_klein',.53,.93,0,90);h.setze('hocker',1.12,.75,0,70);h.setze('geschirr',.52,1.05,.77,80);h.setze('kerze',.55,.55,.77);h.lampe(.6,.55,1.35)
    h.setze('bett_breit',3.05,2.98,0);h.setze('truhe',.62,3.52,0);h.setze('regal',1.62,3.67,0);h.setze('fell',2.0,1.2,0,90)
TUCH=[('banner',1.20,-.13,0,'haus',2.35)]
@haus('ort_heim_1','Heim Stufe 1: Bohlenhaus mit Giebel zur Schauseite, Schindeldach, Tuch neben der Tür')
def _(h):
    unten(h,'bohlen');dach_(h,3,'schindel',quer=True,giebel='bretter');schlot(h,3.38,.84,2.95,5);heimleben(h)
    draussen(h,TUCH+HOLZ+[('bank_kurz',.60,-.52,0),('eimer',-.4,.5,0)],TUCH+[('fass',4.47,.4,0),('blumentopf',.45,-.42,0),('leiter',-.17,2.6,-90)],TUCH+[('kiste',.55,-.5,5),('holzstapel',-.42,2.4,90),('besen',4.17,.6,90)])
@haus('ort_heim_2','Heim Stufe 2: Fachwerk mit Stockwerk, Giebel zur Schauseite')
def _(h):
    unten(h,'fachwerk',la=G);oben(h,['fachwerk_fenster']*2,['fachwerk_a','fachwerk_fenster'],G);dach_(h,6,'schindel',.86,quer=True);schlot(h,3.38,.84,2.95,8,1);heimleben(h);licht_vorn(h,2.85,2.15)
    draussen(h,TUCH+HOLZ+[('bank_kurz',.60,-.52,0),('fass',-.55,.4,0)],TUCH+[('fass',4.47,.4,0),('blumentopf',.45,-.42,0),('blumentopf',.8,-.46,40)]+LEINE,TUCH+[('kiste',.55,-.5,5),('holzstapel',-.42,2.4,90),('schleifstein',4.75,2.2,90)])
@haus('ort_heim_3','Heim Stufe 3: Bruchstein und Fachwerk, Schiefergiebel, Blumen, Efeu')
def _(h):
    unten(h,'stein','tuer_rot',G);oben(h,['fachwerk_fenster']*2,['fachwerk_mann','fachwerk_fenster'],G);dach_(h,6,'schiefer',quer=True);schlot(h,3.38,.84,2.95,8,1);kleb(h,'schiefer','links',2.75);heimleben(h);licht_vorn(h,2.85,2.1,.17);h.setze('efeu',4.19,1.9,-.55,90)
    for x in(1,3):h.an((0,0),4,4,'vorn','blumenkasten_weiss',x,4.02)
    T3=[('banner',1.20,-.17,0,'haus',2.35)];draussen(h,T3+HOLZ+[('bank_kurz',.60,-.55,0),('fass',-.55,.4,0)],T3+[('fass',4.5,.4,0),('blumentopf',.45,-.46,0),('blumentopf',.8,-.5,40)],T3+[('blumentopf',.2,-.46,0),('holzstapel',-.45,2.4,90),('blumentopf',4.35,-.4,40)])
# ---------------------------------------------------------------- Imkerei: niedrig unter Stroh, Klotzbeuten an der Seite
def imkern(h):
    h.setze('kerzengestell',.52,3.10,0,90);h.setze('herd',3.86,.84,0,-90);h.lampe(2.7,.84,.9,1.4);h.setze('honigbrett',1.55,3.86,1.35);h.setze('honigbrett',2.65,3.86,1.35);h.setze('tisch_klein',2.95,3.40,0,0);h.setze('kerze',2.6,3.4,.77);h.setze('geschirr',3.1,3.4,.77);h.lampe(2.6,3.3,1.3)
    h.setze('truhe',.45,.95,0,90);h.setze('fass',1.45,3.45,0);h.setze('kraeuter',.75,.2,2.6,180)
BEUTEN=[('klotzbeuten',4.68,2.6,90)]
@haus('ort_imkerei_1','Imkerei Stufe 1: Bohlenhaus unter flachem Stroh, Klotzbeuten an der Sonnenseite')
def _(h):
    unten(h,'bohlen');dach_(h,3,'stroh',.78,giebel='bretter');schlot(h,3.38,.84,2.95,4.7);imkern(h);h.setze('zunft_honig',1.12,-.13,2.45)
    draussen(h,BEUTEN+[('kerzengestell',.70,-.40,0),('eimer',-.4,.6,0)],BEUTEN+[('bank_kurz',.72,-.52,0),('korb_brot',-.45,1.0,0)],BEUTEN+[('holzstapel',-.42,2.4,90),('kerzengestell',.70,-.40,0)])
@haus('ort_imkerei_2','Imkerei Stufe 2: Fachwerk unter Stroh, Schleppdach über den Beuten, Honigbrett')
def _(h):
    unten(h,'fachwerk',la=G,seite=(['fachwerk_fenster','fachwerk_a'],['fachwerk_b','fachwerk_fenster']));dach_(h,3,'stroh',.78);kleb(h,'stroh','rechts',2.25);schlot(h,3.38,.84,2.95,4.7);imkern(h);h.setze('zunft_honig',1.12,-.13,2.45);licht_vorn(h,2.85,2.15)
    draussen(h,BEUTEN+[('kerzengestell',.70,-.40,0),('blumentopf',4.35,-.3,0)],BEUTEN+[('bank_kurz',.72,-.52,0),('fass',-.55,.5,0)],BEUTEN+[('holzstapel',-.42,2.4,90),('kerzengestell',.70,-.40,0)])
@haus('ort_imkerei_3','Imkerei Stufe 3: Bruchstein, Strohdach mit Giebel zur Schauseite, Blumen')
def _(h):
    unten(h,'stein',la=G,seite=(['stein_fenster','stein_voll'],['stein_voll_b','stein_fenster']));dach_(h,3,'stroh',.92,quer=True);kleb(h,'stroh','rechts',2.30);schlot(h,3.38,.84,2.95,5.);imkern(h);h.setze('zunft_honig',1.12,-.17,2.45);licht_vorn(h,2.85,2.1,.17)
    draussen(h,BEUTEN+[('kerzengestell',.70,-.45,0),('blumentopf',4.35,-.35,0),('blumentopf',-.35,.1,30)],BEUTEN+[('bank_kurz',.72,-.55,0),('blumentopf',-.35,.4,0),('blumentopf',-.38,.8,50)],BEUTEN+[('holzstapel',-.45,2.4,90),('blumentopf',.4,-.45,0),('blumentopf',.8,-.48,40)])
# ---------------------------------------------------------------- Gerberei: offene Front, Häute im Rahmen, Lohgrube
def gerben(h):
    h.setze('schusterbank',3.52,.95,0,-90);h.setze('hautrahmen',.42,1.0,0,90);h.setze('lohgrube',1.0,3.15,0);h.setze('rindenstapel',2.45,3.55,0);h.setze('regal',3.67,3.05,0,-90);h.setze('fell',2.0,1.15,0,90);h.lampe(3.2,1.0,2.1,1.);h.lampe(1.,2.9,2.2,.9)
HAUT=[('hautrahmen',4.62,1.1,-90),('hautrahmen',4.62,2.75,-90)]
@haus('ort_gerberei_1','Gerberei Stufe 1: offener Bohlenschuppen unter flachen Schindeln, Häute im Rahmen')
def _(h):
    unten(h,'bohlen',offen=True,seite=(['bohlen_voll']*2,['bohlen_fenster','bohlen_voll']),boden='boden_stein');dach_(h,3,'schindel',.56,giebel='bretter');gerben(h);h.setze('zunft_schuh',.0,-.15,2.35)
    draussen(h,HAUT+[('rindenstapel',-.50,2.5,90),('fass',-.55,1.1,0)],HAUT[:1]+[('rindenstapel',4.55,3.0,90),('trog',.75,-.5,0),('holzstapel',-.42,2.5,90)],HAUT+[('fass',-.55,.6,0),('fass',-.55,1.4,40),('kiste',.6,-.5,6)])
@haus('ort_gerberei_2','Gerberei Stufe 2: Fachwerk, Schleppdach über den Rahmen, Zunftschild')
def _(h):
    unten(h,'fachwerk',la='laden_offen_rot',offen=True,boden='boden_stein');dach_(h,3,'schindel',.60);kleb(h,'schindel','rechts',2.35);schlot(h,3.38,3.6,2.95,4.6);gerben(h);h.setze('zunft_schuh',.0,-.15,2.35);licht_vorn(h,4.0,2.1,.15)
    draussen(h,HAUT+[('rindenstapel',-.50,2.5,90),('fass',-.55,1.1,0)],HAUT[:1]+[('rindenstapel',4.55,3.0,90),('trog',.75,-.5,0),('holzstapel',-.42,2.5,90)],HAUT+[('fass',-.55,.6,0),('fass',-.55,1.4,40),('kiste',.6,-.5,6)])
@haus('ort_gerberei_3','Gerberei Stufe 3: Bruchstein mit Trockenboden aus Bohlen darüber, Schieferdach')
def _(h):
    unten(h,'stein',la='laden_offen_rot',offen=True,boden='boden_stein');h.boden((0,0),4,4,3,'boden_dielen');h.ring((0,0),4,4,3,'pfosten_holz')
    for w in('vorn','rechts','hinten','links'):h.wand((0,0),4,4,3,w,['bohlen_fenster','bohlen_voll'] if w!='hinten' else ['bohlen_voll']*2,'laden_offen_rot' if w=='vorn' else None)
    dach_(h,6,'schiefer',.62,giebel='bretter');schlot(h,3.38,3.6,2.95,7.6);gerben(h);h.setze('zunft_schuh',.0,-.20,2.35);licht_vorn(h,4.0,2.1,.2)
    draussen(h,HAUT+[('rindenstapel',-.52,2.5,90),('fass',-.58,1.1,0)],HAUT[:1]+[('rindenstapel',4.58,3.0,90),('trog',.75,-.5,0),('holzstapel',-.45,2.5,90)],HAUT+[('fass',-.58,.6,0),('fass',-.58,1.4,40),('kiste',.6,-.5,6)])
# ---------------------------------------------------------------- Backhaus: Ofen hinten links mit starkem Schlot, Brot an der Wand
def backen(h):
    h.setze('backofen',1.02,3.18,0);h.lampe(1.02,2.35,1.05,2.2);h.setze('tisch_klein',3.42,3.10,0,90);h.setze('korb_brot',3.4,3.35,.77);h.setze('sack',2.35,3.55,0,10);h.setze('sack',2.32,3.50,.45,70);h.setze('regal',3.67,1.05,0,-90);h.setze('vorrat',.17,1.0,1.4,90);h.setze('sack',.42,.45,0,0);h.setze('sack',.45,.95,0,60);h.setze('holzkorb',2.0,3.55,0,0);h.lampe(3.2,2.8,1.6,1.)
BROT=[('brotauslage',.66,-.16,0),('brotschieber',1.30,-.16,0)]
@haus('ort_backhaus_1','Backhaus Stufe 1: Fachwerk unter Stroh, Backofen mit Schlot, Brotauslage')
def _(h):
    unten(h,'fachwerk',vorn='fachwerk_halb');dach_(h,3,'stroh',.80,giebel='bretter');schlot(h,1.02,3.54,2.95,5.0);backen(h);h.setze('zunft_brezel',2.85,-.13,2.45)
    draussen(h,BROT+[('holzstapel',4.42,2.6,90),('holzstapel',-.42,2.6,90)],BROT+[('holzstapel',4.42,2.6,90),('fass',-.55,.5,0),('sack',-.45,1.2,40)],BROT+[('holzstapel',-.42,2.6,90),('hackklotz',5.2,1.4,25),('eimer',4.4,.4,0)])
@haus('ort_backhaus_2','Backhaus Stufe 2: Bruchstein unter Schindeln, Klebdach über der Auslage')
def _(h):
    unten(h,'stein',vorn='stein_halb',la='laden_offen_rot');dach_(h,3,'schindel',.80);kleb(h,'schindel','vorn',2.62,.60);schlot(h,1.02,3.54,2.95,5.0);backen(h);h.setze('zunft_brezel',4.0,-.22,2.25);licht_vorn(h,2.80,1.95,.17);B2=[(q[0],q[1],-.20,q[3]) for q in BROT]
    draussen(h,B2+[('holzstapel',4.45,2.6,90),('holzstapel',-.45,2.6,90)],B2+[('holzstapel',4.45,2.6,90),('fass',-.58,.5,0),('sack',-.48,1.2,40)],B2+[('holzstapel',-.45,2.6,90),('hackklotz',5.2,1.4,25),('blumentopf',4.35,-.35,0)])
@haus('ort_backhaus_3','Backhaus Stufe 3: Bruchstein, Mehlboden im Fachwerk darüber, Schieferdach, breiter Schlot')
def _(h):
    unten(h,'stein','tuer_rot',vorn='stein_halb',la='laden_offen_rot');oben(h,['fachwerk_fenster']*2,['fachwerk_a','fachwerk_fenster'],'laden_offen_rot');dach_(h,6,'schiefer',.70);kleb(h,'schiefer','vorn',2.66,.80);schlot(h,1.02,3.54,2.95,7.8,1);backen(h);h.setze('zunft_brezel',4.0,-.22,2.25);licht_vorn(h,2.80,1.95,.17);B2=[(q[0],q[1],-.20,q[3]) for q in BROT]
    draussen(h,B2+[('holzstapel',4.45,2.6,90),('blumentopf',4.35,-.35,0),('holzstapel',-.45,2.6,90)],B2+[('holzstapel',4.45,2.6,90),('fass',-.58,.5,0),('sack',-.48,1.2,40)],B2+[('holzstapel',-.45,2.6,90),('blumentopf',4.35,-.35,0),('blumentopf',-.35,-.1,40)])
# ---------------------------------------------------------------- Wachhaus: Turm mit offenem Ausguck und Glocke
def wachen(h):
    h.setze('bett_schmal',.76,2.98,0);h.setze('truhe',2.3,3.52,0);h.setze('tisch_klein',.53,.93,0,90);h.setze('hocker',1.12,.75,0,70);h.setze('kerze',.55,.55,.77);h.lampe(.6,.55,1.35);h.setze('herd',3.86,.84,0,-90);h.lampe(2.7,.84,.9,1.5);h.setze('leiter',3.4,3.78,0);h.setze('wandhaken',.17,1.9,1.75,90)
def ausguck(h,z,art,f,giebel='bretter'):
    O_=(0,0);h.boden(O_,4,4,z,'boden_dielen');h.ring(O_,4,4,z,'pfosten_holz')
    for w in('vorn','rechts','hinten','links'):
        h.wand(O_,4,4,z,w,['feld_offen']*2)
        for i in(0,2):x,y,d=h.auf(O_,4,4,w,i);h.setze('gelaender',x,y,z,d)
    dach_(h,z+3,art,f,giebel=giebel);h.setze('wachglocke',2,.55,z+2.72);h.lampe(3.2,1.,z+2.0,.8);h.setze('laterne',3.86,1.0,z+2.0,-90)
FAHNE=[('banner',1.20,-.13,0,'haus',2.35)]
@haus('ort_wachhaus_1','Wachhaus Stufe 1: Bohlenturm mit offenem Ausguck, Glocke, Tuch')
def _(h):
    unten(h,'bohlen');ausguck(h,3,'schindel',.66);wachen(h);h.setze('zunft_wache',2.85,-.13,2.45)
    draussen(h,FAHNE+[('holzstapel',4.30,2.9,90),('fass',-.55,.5,0)],FAHNE+[('kiste',4.62,1.0,90),('kiste',4.62,1.9,85),('hackklotz',-.9,1.4,0)],FAHNE+[('holzstapel',-.42,2.4,90),('fass',4.47,.5,0),('schleifstein',4.75,2.2,90)])
@haus('ort_wachhaus_2','Wachhaus Stufe 2: unten Bruchstein, darüber der offene Ausguck unter Schindeln')
def _(h):
    unten(h,'stein',la=G);ausguck(h,3,'schindel',.80);wachen(h);h.setze('zunft_wache',2.85,-.17,2.45);F2=[('banner',1.20,-.17,0,'haus',2.35)]
    draussen(h,F2+[('holzstapel',4.42,2.9,90),('fass',-.58,.5,0)],F2+[('kiste',4.65,1.0,90),('kiste',4.65,1.9,85),('hackklotz',-.9,1.4,0)],F2+[('holzstapel',-.45,2.4,90),('fass',4.5,.5,0),('schleifstein',4.8,2.2,90)])
@haus('ort_wachhaus_3','Wachhaus Stufe 3: drei Geschosse, Bruchstein, Fachwerk, Ausguck unter Schiefer')
def _(h):
    unten(h,'stein','tuer_rot',G);oben(h,['fachwerk_fenster']*2,['fachwerk_mann','fachwerk_fenster'],G,('fachwerk_kreuz','fachwerk_kreuz'));ausguck(h,6,'schiefer',.80);wachen(h);h.setze('zunft_wache',2.85,-.17,2.45);F2=[('banner',1.20,-.17,0,'haus',2.35)]
    draussen(h,F2+[('holzstapel',4.42,2.9,90),('fass',-.58,.5,0),('standlaterne',4.35,-.35,0)],F2+[('kiste',4.65,1.0,90),('kiste',4.65,1.9,85),('hackklotz',-.9,1.4,0)],F2+[('holzstapel',-.45,2.4,90),('fass',4.5,.5,0),('schleifstein',4.8,2.2,90)])
# ---------------------------------------------------------------- Heilhaus: Kräuter unter der Traufe, grüner Zweig, grüne Tür
def heilen(h):
    h.setze('heiltisch',.50,1.0,0,90);h.setze('kerze',.5,.45,.80);h.lampe(.6,.6,1.4,1.1);h.setze('bett_schmal',.76,2.98,0);h.setze('regal',1.75,3.67,0);h.setze('regal',2.95,3.67,0);h.setze('herd',3.86,.84,0,-90);h.lampe(2.7,.84,.9,1.4)
    for x in(1.0,2.9):h.setze('kraeuter',x,.22,2.6,180)
    h.setze('kraeuter',2.6,3.80,2.6);h.setze('eimer',3.6,3.0,0)
def buendel(h,v=.12):
    for x in(.62,3.38):h.an((0,0),4,4,'vorn','kraeuter_kurz',x,2.62,v)
KRAUT=[('blumentopf',.30,-.42,0),('blumentopf',.66,-.46,40),('blumentopf',1.02,-.42,80)]
@haus('ort_heilhaus_1','Heilhaus Stufe 1: Bohlenhaus unter Stroh, Kräuterbündel, grüner Zweig')
def _(h):
    unten(h,'bohlen','tuer_gruen');dach_(h,3,'stroh',.90,quer=True,giebel='bretter');schlot(h,3.38,.84,2.95,5);heilen(h);buendel(h);h.setze('zunft_blatt',1.12,-.13,2.40)
    draussen(h,KRAUT+HOLZ,KRAUT[:1]+[('bank_kurz',.80,-.52,0),('fass',4.47,.5,0),('trog',4.55,1.6,90)],KRAUT[1:]+[('korb_brot',-.45,.6,0),('holzstapel',-.42,2.4,90)])
@haus('ort_heilhaus_2','Heilhaus Stufe 2: Fachwerk unter Schindeln, Klebdach über den Kräutern')
def _(h):
    unten(h,'fachwerk','tuer_gruen',G);dach_(h,3,'schindel',gauben=(1,));schlot(h,3.38,.84,2.95,5);heilen(h);buendel(h);kleb(h,'schindel','links',2.25);h.setze('zunft_blatt',1.12,-.13,2.40);licht_vorn(h,2.85,2.0);h.lampe(3,1.6,3.9,.8)
    draussen(h,KRAUT+HOLZ,KRAUT[:1]+[('bank_kurz',.80,-.52,0),('fass',4.47,.5,0),('trog',4.55,1.6,90)],KRAUT[1:]+[('korb_brot',-.45,.6,0),('holzstapel',-.42,2.4,90)])
@haus('ort_heilhaus_3','Heilhaus Stufe 3: Bruchstein und Fachwerk, Schiefergiebel zur Schauseite, Efeu')
def _(h):
    unten(h,'stein','tuer_gruen',G);oben(h,['fachwerk_fenster']*2,['fachwerk_kreuz','fachwerk_fenster'],G);dach_(h,6,'schiefer',.92,quer=True);schlot(h,3.38,.84,2.95,8,1);heilen(h);buendel(h,.17);h.setze('zunft_blatt',1.12,-.17,2.40);licht_vorn(h,2.85,2.0,.17);h.setze('efeu',-.19,1.9,-.55,-90)
    for x in(1,3):h.an((0,0),4,4,'vorn','blumenkasten_weiss',x,4.02)
    draussen(h,KRAUT+HOLZ,KRAUT[:1]+[('bank_kurz',.80,-.55,0),('fass',4.5,.5,0),('trog',4.6,1.6,90)],KRAUT[1:]+[('korb_brot',4.5,.6,0),('blumentopf',4.35,-.4,0)])
# ---------------------------------------------------------------- Markt 3,60 x 2,80 und Brunnen (Halbmesser 0,85), ohne Sockel
def frei(h):h.hub=0.;h.durchhang=0.
@haus('ort_markt_1','Marktstand Stufe 1: leere Bude mit Tischen und Plane')
def _(h):frei(h);h.setze('markt_leer',2,2,0);draussen(h,[('kiste',.9,3.2,5),('sack',3.2,3.2,20)],[('fass',.8,3.2,0),('korb_brot',3.2,3.2,0)],[('sack',.8,3.1,0),('sack',1.2,3.3,50)])
@haus('ort_markt_2','Marktstand Stufe 2: Obst und Gemüse unter der Plane')
def _(h):frei(h);h.setze('markt_gemuese',2,2,0);draussen(h,[('kiste',.9,3.2,5),('sack',3.2,3.2,20)],[('fass',.8,3.2,0),('korb_brot',3.2,3.2,0)],[('sack',.8,3.1,0),('sack',1.2,3.3,50)])
@haus('ort_markt_3','Marktstand Stufe 3: Krüge, Körbe und Stoffe, Laternen')
def _(h):frei(h);h.setze('markt_toepfer',2,2,0);draussen(h,[('kiste',.9,3.2,5),('truhe',3.0,3.25,0),('standlaterne',.35,.9,0)],[('fass',.8,3.2,0),('korb_brot',3.2,3.2,0),('standlaterne',.35,.9,0)],[('kiste',.8,3.2,0),('kiste',.82,3.2,5,.55),('standlaterne',3.65,.9,0)])
for i,t in enumerate(('Bohlenkranz und Haspel','Feldstein, Schindeldach','Quader, Schieferdach, Wetterhahn'),1):
    def f(h,i=i):frei(h);h.setze(f'ortsbrunnen_{i}',2,2,0);draussen(h,[('eimer',1.15,1.35,0)],[('eimer',2.85,1.35,0),('eimer',3.05,1.6,40)],[('trog',2,3.25,0)])
    haus(f'ort_brunnen_{i}',f'Brunnen Stufe {i}: {t}')(f)
# ---------------------------------------------------------------- Anbauten: rechts vom Haus, 4,4 m tief, 4 oder 2 m breit, Ursprung bleibt die Hausmitte; links = gespiegelt
SEITENFREI=('ort_gasthaus_2','ort_gasthaus_3','ort_hof_2','ort_hof_3') # Häuser, deren Klebdächer oder Efeu dem Anbau im Weg sind: eigene Netze NAME_frei
def adach(h,oy,B,T_,z,art,f=.8,giebel='fachwerk',quer=False):
    """Dach des Anbaus, First läuft in die Hauswand; quer: Giebel zur Schauseite."""
    giebel=flach_giebel(giebel,f,B if quer else T_);art=flach(art,f) if f<1 else art
    s=Haus('dach');s.dach((0,0),T_ if quer else B,B if quer else T_,0,art,giebel=giebel,enden=(1,1) if quer else(0,1));s.licht=[]
    if quer:s.l=[q for q in s.l if not('traufe' in q[0] and q[2]>B-.01)] # zur Hauswand hin keine Traufe
    s.l=[(q[0],q[1],q[2],z+q[3]*f,*q[4:]) for q in s.l];h.rein(s,4+B if quer else 4,oy,90 if quer else 0)
def flach_giebel(g,f,T_):
    if f>=1:return g
    a,n=f'giebel_{g}_{T_}',f'giebel_{g}f{round(f*100)}_{T_}'
    if n not in bauen._c:masse(a,n,1,1,f);N=fernhaus.teil(a);fernhaus._f[n]=Netz(N.co*np.array([1,1,f],np.float32),N.tri,N.no,N.uv,N.fa,N.mat)
    return f'{g}f{round(f*100)}'
def zusatz():
    if 'sockel_halb' in bauen._c:return
    masse('sockel_feld','sockel_halb',.5);masse('bohlen_tor','stalltor_feld');masse('tor_fluegel','stallblatt');masse('front_offen','front_offen_2',.5);masse('tuer_rot','anbau_tuer');masse('tisch','laubentisch',.92,.92);masse('bank','laubenbank',.62)
def terrasse(h,B):
    """Steinsockel der Laube mit eingelassenen Tritten vorn am Haus."""
    zusatz();h.setze('laubentritt',4,0,0);h.setze('sockel_feld',4,1,0);h.setze('boden_dielen_halb',4,1,0);h.setze('boden_dielen',4,2,0);e=4+B
    if B==4:h.setze('boden_dielen',6,0,0);h.setze('boden_dielen',6,2,0);h.setze('sockel_feld',6,0,0);h.setze('sockel_halb',6,1,0,-90);h.setze('sockel_knoten',6,0,0);h.setze('sockel_knoten',6,1,0);h.setze('sockel_feld',e,0,0,90)
    else:h.setze('sockel_halb',e,1,0,90);h.setze('sockel_knoten',e,1,0)
    h.setze('sockel_knoten',e,0,0);h.setze('sockel_feld',e,2,0,90);h.setze('sockel_knoten',e,2,0);h.setze('sockel_knoten',e,4,0)
    for x in range(4,e,2):h.setze('sockel_feld',x+2,4,0,180);h.setze('sockel_knoten',x,4,0)
def zecher(h,x,y,d=0,bank=True):
    """Tisch mit zwei Bänken, Krügen und Kerze."""
    a=math.radians(d);p=lambda u,v:(x+u*math.cos(a)-v*math.sin(a),y+u*math.sin(a)+v*math.cos(a))
    h.setze('laubentisch',x,y,0,d);h.setze('geschirr',*p(-.25,.05),.77,d+15);h.setze('kerze',*p(.35,0),.77)
    for s in((-1,1) if bank else(1,)):h.setze('laubenbank',*p(0,s*.58),0,d+(0 if s>0 else 180))
    h.lampe(x,y,1.35,.8)
AZ=-.45 # Dach des Anbaus sitzt unter dem Giebelüberstand des Hauses
def laube(h,B,w,art,f=.8):
    """Offene Laube: Rückwand geschlossen, vorn und an der Seite Brüstung, Kopfbänder."""
    e=4+B;terrasse(h,B)
    for x,y in((e,0),(e,2),(e,4)):h.setze('pfosten_holz',x,y,AZ)
    h.setze('front_offen' if B==4 else 'front_offen_2',4,0,AZ);h.setze('front_offen',e,0,AZ,90)
    h.wand((4,0),B,4,0 if w=='bohlen' else AZ,'hinten',([w+'_fenster',w+'_a'] if w=='fachwerk' else [w+'_voll']*2)[:B//2])
    h.setze('gelaender',e,0 if B==4 else 1,0,90) if B==4 else h.setze('gelaender_halb',e,1,0,90)
    h.setze('gelaender',e,2,0,90)
    if B==4:h.setze('pfosten_holz',6,4,AZ);h.setze('gelaender',6,0,0);h.setze('gelaender_halb',6,0,0,90)
    adach(h,0,B,4,3+AZ,art,f)
def laubenlicht(h,x,y,z=2.05):h.setze('laterne',x,y,z,0);h.lampe(x,y-.3,z-.1,.6)
def gasthaus_anbau(st,B):
    def f(h):
        h.durchhang=.5;e=4+B
        if st==2 or B==2:
            laube(h,B,'fachwerk','schindel' if st==2 else 'schiefer')
            if B==4:zecher(h,6.9,1.15,90);zecher(h,5.55,2.95,0);h.setze('fass_liegend',7.35,3.35,0,0);laubenlicht(h,6.0,3.86)
            else:zecher(h,5.0,2.7,90)
            if B==2:laubenlicht(h,5.0,3.86)
        else:
            terrasse(h,4);h.setze('front_offen',4,0,AZ);h.setze('front_offen_2',e,0,AZ,90)
            for x,y in((8,0),(8,2),(8,4),(6,4),(6,2)):h.setze('pfosten_holz' if y<2 else 'pfosten_stein',x,y,AZ)
            h.wand((4,2),4,2,AZ,'vorn',['stein_fenster','stein_voll'],'laden_offen_rot');h.wand((4,2),4,2,AZ,'rechts',['stein_fenster'],'laden_offen_rot');h.wand((4,2),4,2,AZ,'hinten',['stein_fenster','stein_voll_b'],'laden_offen_rot')
            h.setze('gelaender',6,0,0);h.setze('gelaender_halb',6,0,0,90);h.setze('gelaender',8,0,0,90)
            adach(h,0,4,4,3+AZ,'schiefer',.9,quer=True);zecher(h,7.0,1.05,90);h.setze('fass',5.0,1.6,0);h.setze('blumentopf',4.45,1.35,0);laubenlicht(h,6.0,1.80);h.lampe(6,3,1.4,1.2)
    return f
HOFEN=-.30 # Stallboden liegt tiefer als der Hausboden
def hof_anbau(st,B):
    def f(h):
        zusatz();h.durchhang=.5;e=4+B;W=HOFEN-(.6 if st<3 else .25);O_=(4,2);ab={1:'bohlen',2:'fachwerk',3:'stein'}[st];art={1:'stroh',2:'stroh',3:'schindel'}[st]
        h.sockel2(O_,B,2,HOFEN,((0,0),(0,2)),('vorn','rechts','hinten'))
        for x in range(4,e,2):h.setze('boden_stein',x,2,HOFEN)
        pf='pfosten_stein' if st==3 else 'pfosten_holz'
        for x,y in[(x,y) for x in range(6,e+1,2) for y in(2,4)]:h.setze('pfosten_holz' if y==2 and x<e else pf,x,y,W)
        voll={'bohlen':'bohlen_voll','fachwerk':'fachwerk_a','stein':'stein_voll'}[ab];h.wand(O_,B,2,W,'rechts',[voll]);h.wand(O_,B,2,W,'hinten',[voll]*(B//2))
        def tor(x):
            h.setze('stalltor_feld',x,2,W);h.setze('stallblatt',x+.26,1.88,HOFEN,-100)
        if st==1:h.setze('front_offen' if B==4 else 'front_offen_2',4,2,W)
        else:tor(4)
        if B==4 and st>1:h.wand((6,2),2,2,W,'vorn',[{'fachwerk':'fachwerk_b','stein':'stein_voll_b'}[ab]])
        adach(h,2,B,2,W+3,art,.78,'bretter')
        h.setze('raufe',5.1,3.86,HOFEN)
        if B==4:h.setze('garben',7.2,3.3,HOFEN,20);h.setze('sack',6.4,3.5,HOFEN,30)
        zaun=[('hofgatter',4.12,-.02,0)]+([('hofzaun',5.95,-.02,0)] if B==4 else [])+[('hofpfosten',e-.06,-.02,0),('hofzaun',e-.06,0.,90)]
        a=zaun+([('trog',7.4,.52,90),('garben',6.6,1.35,30),('hackklotz',5.6,1.0,15),('eimer',7.0,.35,0)] if B==4 else [('trog',5.6,.95,90),('eimer',5.1,1.4,0)])
        c=zaun+([('karren_klein',6.85,.95,90),('fass',5.55,1.35,0),('sack',6.15,1.45,40)] if B==4 else [('garben',5.4,.9,60)])
        draussen(h,a,c,a)
    return f
for st in(2,3):
    for B in(4,2):haus(f'ort_anbau_gasthaus_{st}_{B}',f'Anbau zum Gasthaus Stufe {st}, {B} m breit: '+('Seitenflügel mit Laube davor' if st==3 and B==4 else 'überdachte Laube mit Tischen'))(gasthaus_anbau(st,B))
for st in(1,2,3):
    for B in(4,2):haus(f'ort_anbau_hof_{st}_{B}',f'Anbau zum Ackerhof Stufe {st}, {B} m breit: '+{1:'offener Schuppen',2:'Stall',3:'Scheune'}[st]+' und eingezäunter Hof')(hof_anbau(st,B))
def frei_(n):
    def f(h):
        global SEITE_FREI
        h.saat=Werk(n).saat;SEITE_FREI=True
        try:HAEUSER[n]['roh'](h)
        finally:SEITE_FREI=False
        h.l=[q for q in h.l if q[0]!='efeu']
    haus(n+'_frei',HAEUSER[n]['text']+', Seiten frei für einen Anbau')(f)
for n in SEITENFREI:HAEUSER[n]['roh']=HAEUSER[n]['f'];frei_(n)
# ---------------------------------------------------------------- Bauzustände, ein gemeinsamer Satz für alle Häuser auf 4,20 x 4,40 m
def bauring(h):
    h.ring((0,0),4,4,0,'pfosten_holz',((2,0),))
    for x in(1,3):h.setze('pfosten_holz',x,0,0)
def geruest(h,*seiten):
    for w in seiten:x,y,d=h.auf((0,0),4,4,w,0);h.setze('bau_geruest',x,y,0,d)
@haus('ort_bau_1','Baustelle Zustand 1: Sockel, Lagerhölzer, halber Dielenboden, Fluchtschnur')
def _(h):
    h.durchhang=0.;h.sockel2((0,0),4,4);h.setze('roh_boden',0,0,0);h.setze('boden_dielen',0,2,0);h.setze('boden_dielen_halb',2,3,0);h.setze('bau_schnur',0,0,0)
    h.setze('bau_saegebock',1.25,2.95,0,8);h.setze('bau_moertel',3.2,3.45,0,-12)
@haus('ort_bau_2','Baustelle Zustand 2: Fachwerk gerichtet, Dachstuhl offen, Baugerüst links und hinten')
def _(h):
    h.durchhang=0.;O_=(0,0);h.sockel2(O_,4,4);h.boden(O_,4,4,0,'boden_dielen');bauring(h)
    h.wand(O_,4,4,0,'vorn',['roh_halb','roh_tuer','roh_halb'],None,None);h.wand(O_,4,4,0,'rechts',['roh_flecht','roh_wand']);h.wand(O_,4,4,0,'links',['roh_wand','roh_flecht']);h.wand(O_,4,4,0,'hinten',['roh_wand','roh_wand'])
    h.setze('roh_dachstuhl',0,0,3);h.setze('roh_dachstuhl',4,4,3,180);geruest(h,'links','hinten');h.setze('bau_moertel',3.35,3.2,0,80);h.setze('bau_balken_halb',1.05,3.35,0,3)
@haus('ort_bau_3','Baustelle Zustand 3: gedeckt und verputzt, ohne Tür, Scheiben und Läden; Baugerüst links')
def _(h):
    h.durchhang=.4;O_=(0,0);h.sockel2(O_,4,4);h.boden(O_,4,4,0,'boden_dielen');bauring(h)
    h.wand(O_,4,4,0,'vorn',['fachwerk_halb','roh_tuerputz','fachwerk_halb'],None,None);h.wand(O_,4,4,0,'rechts',['fachwerk_a','roh_oeffnung']);h.wand(O_,4,4,0,'links',['roh_oeffnung','roh_flecht']);h.wand(O_,4,4,0,'hinten',['fachwerk_a','fachwerk_b'])
    dach_(h,3,'schindel',giebel='bretter');geruest(h,'links');h.setze('bau_saegebock',2.7,3.2,0,4);h.setze('bau_moertel',.75,3.3,0,84)
H.DREH=H.BEW # Türblätter nicht im Hausnetz: Bewohner gehen hinein, das Spiel öffnet sie. Netze in ortshaus-dinge, Lage unter tueren
_h=dict(HAEUSER);ORT={k:v for k,v in HAEUSER.items() if k.startswith('ort_')}
HUB=1.0 # tief stehender Sockel: so bleibt er bis zur Unterkante ganz
def werk(n):
    f=HAEUSER[n]['f']
    def g(h):h.hub=HUB;H.FRISCH=n.startswith('ort_bau_');f(h) # frei() setzt für Markt und Brunnen 0
    HAEUSER[n]['f']=g
for n in ORT:werk(n)
# Ausgabe mit der Hausmitte auf x = z = 0 und dem Fußboden auf y = 0, so wie der Server das Haus setzt
_fbx,_netz=H.fbx,H.netzdatei;VERSATZ=np.array([-2,-2,-HUB],np.float32)
def hub(n):return 0. if n.startswith(('ort_markt','ort_brunnen')) else HUB
def _schieb(N):return Netz(N.co+VERSATZ,N.tri,N.no,N.uv,N.fa,N.mat)
def _koll(K_):return [dict(k,mitte=[float(a+b) for a,b in zip(k['mitte'],VERSATZ)]) for k in K_]
H.fbx=lambda pfad,name,st,K_:_fbx(pfad,name,[_schieb(N) for N in st],_koll(K_))
H.netzdatei=lambda pfad,N:_netz(pfad,_schieb(N))
def ausrichten(n):
    p=f'{ARBEIT}/haus-{n}.json';J=json.load(open(p,encoding='utf-8'));v=lambda o:[round(o[0]-2,3),round(o[1]-hub(n),3),round(o[2]-2,3)]
    for k in('min','max'):J['grenzen'][k]=v(J['grenzen'][k])
    for k in('licht','fenster','tueren','bauplan'):
        for q in J.get(k,()):q['ort']=v(q['ort'])
    J['feuer']=[v(o) for o in J.get('feuer',())]
    J['koll']=_koll(J['koll']);J['hub']=0.;J['ursprung']='Hausmitte, Fußboden';json.dump(J,open(p,'w',encoding='utf-8'),ensure_ascii=False)
    print('HAUS',n,'im Spiel von',J['grenzen']['min'],'bis',J['grenzen']['max'],flush=True)
# ---------------------------------------------------------------- Fassungen: gleiche Netze, andere Farben, gespiegelter Grundriss, andere Dinge am Haus
def _band(n):a=ATLAS[n];return a['atlas'],1-(a['oben']+a['hoehe'])/4096,1-a['oben']/4096
def _regel(band,farbe=(1,1,1),nach=None):
    m,v0,v1=_band(band);return dict(stoff=m,v0=round(v0,6),v1=round(v1,6),dv=round((ATLAS[band]['oben']-ATLAS[nach]['oben'])/4096,6) if nach else 0.,farbe=list(farbe))
FASSUNG=dict(
    a=dict(spiegeln=False,text='Läden grün, Putz sandfarben',regeln=[]),
    b=dict(spiegeln=True,text='gespiegelt, Läden rot, Türen grün, Putz ocker, Dach frisch gedeckt',regeln=[_regel('gruen',nach='rot'),_regel('rot',nach='gruen'),_regel('putz',(1.10,.93,.74)),_regel('stroh',(1.22,1.14,.98)),_regel('schindelfern',(1.08,1.,.92)),_regel('schiefer',(1.0,.93,.90))]),
    c=dict(spiegeln=False,text='Läden blaugrau, Türen Naturholz, Putz gekalkt, Dach verwittert',regeln=[_regel('gruen',(.92,.92,1.42)),_regel('rot',(.80,.72,.62),'diele0'),_regel('putz',(1.20,1.24,1.36)),_regel('stroh',(.86,.90,.98)),_regel('schiefer',(.90,.97,1.06)),_regel('schindelfern',(.86,.90,.96))]))
def faerbe(N,f):
    """Genau die Rechnung, die auch das Spiel macht: Dreiecke eines Bandes im Atlas verschieben und die Eckenfarbe vervielfachen."""
    uv,fa=N.uv.copy(),N.fa.copy();v=N.uv[...,1].mean(1)
    for r in FASSUNG[f]['regeln']:m=(N.mat==MAT.index(r['stoff']))&(v>r['v0'])&(v<r['v1']);uv[m,:,1]+=r['dv'];fa[m,:,:3]*=np.array(r['farbe'],np.float32)
    return Netz(N.co,N.tri,N.no,uv,fa,N.mat)
_alt=H.altere;H.FRISCH=False;FRISCHFERN=(.645,.85,1.18)
def _altere(N,saat,feuer=()):
    """Baustelle: frisch geschlagenes Holz hell, noch kein Moos auf Brettern und Schindeln."""
    N=_alt(N,saat,feuer)
    if H.FRISCH:
        v=N.uv[...,1].mean(1)
        for r in(_regel('moos0',nach='brett0'),_regel('moos1',nach='brett1')):N.uv[(N.mat==0)&(v>r['v0'])&(v<r['v1']),:,1]+=r['dv']
        v=N.uv[...,1].mean(1)
        r=_regel('schindelfern');w=N.uv[...,1].mean(1);m=(N.mat==MAT.index('haus_stein'))&(w>r['v0'])&(w<r['v1']) # fernes Schindelband trägt Moos: ruhiger Streifen der Dielen, gestaucht auf Schindelgröße
        N.uv[m,:,1]=1-2988/4096+(N.uv[m,:,1]-r['v0'])*(48/4096)/(r['v1']-r['v0']);N.uv[m,:,0]*=20;N.mat[m]=0;N.fa[m,:,:3]*=np.array(FRISCHFERN,np.float32);v=N.uv[...,1].mean(1)
        for b,f in [(f'balken{i}',(1.70,1.50,1.24)) for i in range(6)]+[(b,(1.42,1.30,1.12)) for b in('brett0','brett1','diele0','diele1')]:r=_regel(b);N.fa[(N.mat==0)&(v>r['v0'])&(v<r['v1']),:,:3]*=np.array(f,np.float32)
    return N
H.altere=_altere
GRUND=-.50 # Gelände unter dem Fußboden, nur im Bild
def lage(q,g=GRUND):return g if len(q)==4 else q[5] if q[4]=='haus' else g+q[4]
def beistellen(n,f='a',M=Matrix()):
    for q in BEIWERK.get(n,{}).get(f,()):
        N=hol_teil(q[0])[0][0]
        if q[0]=='banner':N=Netz(N.co,N.tri,N.no,N.uv,N.fa*np.where(N.mat==2,1,0)[:,None,None]*np.array([*dict(a=(.22,.42,1.0),b=(1.15,.24,.14),c=(.38,.72,.18))[f],1],np.float32)+N.fa*np.where(N.mat==2,0,1)[:,None,None],N.mat)
        o=objekt(N,q[0]);o.matrix_world=M@Matrix.Translation((q[1],q[2],lage(q,GRUND if hub(n) else 0.)))@Matrix.Rotation(math.radians(q[3]),4,'Z')
def stelle(n,f,x):
    from bild import lampe
    if not os.path.exists(f'{ARBEIT}/ganz-{n}.npz'):return
    H.fertigen(n);d=np.load(f'{ARBEIT}/ganz-{n}.npz');N=faerbe(Netz(*(d[k+'0'] for k in KEYS)),f);sp=FASSUNG[f]['spiegeln'];M=Matrix.Translation((x+(4 if sp else 0),0,0 if hub(n) else GRUND))@Matrix.Diagonal((-1 if sp else 1,1,1,1));o=objekt(N,n);o.matrix_world=M@Matrix.Translation((0,0,-hub(n)));beistellen(n,f,M)
    if any(q[0].startswith('sockel') for q in H.fertigen(n).l):s=objekt(hol_teil('stufen_stein')[0][0],'stufen');s.location=(x+1,0,0)
    for l in json.load(open(f'{ARBEIT}/haus-{n}.json',encoding='utf-8'))['licht']:p=M@Vector((l['ort'][0]+2,l['ort'][2]+2,l['ort'][1]));lampe(tuple(p),26*l['staerke'],(1,.56,.24),.06)
def bild_(haus_,k,wer='stufen',fassung='a'):
    """wer='stufen': drei Stufen in einer Fassung; wer=1..3: eine Stufe in den drei Fassungen."""
    from bild import szene,bild
    Q=float(os.environ.get('GUETE','.5'));bpy.ops.wm.read_factory_settings(use_empty=True);W=8.
    szene(lambda x,y:any(i*W-1.6<x<i*W+6 and -2.2<y<4.8 for i in range(3)),grasn=6000,z0=GRUND,sonne=(-38,14))
    for i in range(3):stelle(*((f'{haus_}_{i+1}',fassung) if wer=='stufen' else (f'{haus_}_{wer}','abc'[i])),i*W)
    v,t,b=[((3.,-22.,1.9),(10.,1.,2.9),33),((27.,-15.,2.4),(9.5,2.,2.8),33),((-9.,-13.,1.9),(5.5,1.5,2.8),30)][k]
    bild(f'{ARBEIT}/{haus_}-{wer}{fassung if wer=="stufen" and fassung!="a" else ""}{k}.jpg',v,t,b,(int(1700*(Q+1)/2),int(850*(Q+1)/2)),max(16,int(40*Q)))
def anbau_bild(art,k=0):
    """Häuser mit Anbau: oben Stufen mit 4 m rechts, dahinter dieselben mit 2 m links. k = Blick."""
    from bild import szene,bild,lampe
    Q=float(os.environ.get('GUETE','.5'));bpy.ops.wm.read_factory_settings(use_empty=True);W=13.;st=(2,3) if art=='gasthaus' else (1,2,3);P=[(s_,4,'rechts',i*W,0) for i,s_ in enumerate(st)]+([(s_,2,'links',i*W+(1 if art=='hof' else 0),16) for i,s_ in enumerate(st)] if k in(2,3) else [])
    szene(lambda x,y:any(px-3.5<x<px+9.5 and py-2.4<y<py+5 for *_,px,py in P),grasn=6000,z0=GRUND,sonne=(-38,14))
    for s_,B,wo,px,py in P:
        n=f'ort_{art}_{s_}';haus_=n+'_frei' if n in SEITENFREI else n
        for m,sp in((haus_,False),(f'ort_anbau_{art}_{s_}_{B}',wo=='links')):
            H.fertigen(m);d=np.load(f'{ARBEIT}/ganz-{m}.npz');N=Netz(*(d[q+'0'] for q in KEYS));M=Matrix.Translation((px+(4 if sp else 0),py,0))@Matrix.Diagonal((-1 if sp else 1,1,1,1));o=objekt(N,m);o.matrix_world=M@Matrix.Translation((0,0,-HUB))
            alt=BEIWERK.get(m,{}).get('a',[]);BEIWERK['_']=dict(a=alt if m.startswith('ort_anbau') else [q for q in alt if (q[1]<3.9 if wo=='rechts' else q[1]>.1)]);beistellen('_','a',M)
            for l in json.load(open(f'{ARBEIT}/haus-{m}.json',encoding='utf-8'))['licht']:p=M@Vector((l['ort'][0]+2,l['ort'][2]+2,l['ort'][1]));lampe(tuple(p),26*l['staerke'],(1,.56,.24),.06)
        o=objekt(hol_teil('stufen_stein')[0][0],'stufen');o.location=(px+1,py,0);o=objekt(hol_teil('tuer_bohlen')[0][0],'tuer');o.location=(px+1.49,py,0)
    e=(len(st)-1)*W;v,t,b=[((e/2+3,-25,2.2),(e/2+4,1,2.4),30 if len(st)>2 else 38),((e+13,-12,4.5),(e/2+4.5,2,1.6),30),((e/2+3,-6,5.5),(e/2+3,18,1.5),30),((-8,5,3.5),(4,18,1.5),32)][k]
    bild(f'{ARBEIT}/anbau-{art}{k}.jpg',v,t,b,(int(1700*(Q+1)/2),int(800*(Q+1)/2)),max(16,int(40*Q)))
def dinge_(ziel,namen):
    """Prüfbild einzelner Teile nebeneinander, fünf je Reihe."""
    from bild import szene,bild
    Q=float(os.environ.get('GUETE','.5'));bpy.ops.wm.read_factory_settings(use_empty=True);szene(grasn=0,z0=0,sonne=(-38,34));r=(len(namen)-1)//5+1
    for i,n in enumerate(namen):N=hol_teil(n)[0][0];o=objekt(N,n);d=float(-90 if n.startswith('zunft_') else 0);o.rotation_euler=(0,0,math.radians(d+20));o.location=((i%5)*1.9,(i//5)*2.6,1.1 if n.startswith(('zunft_','honigbrett')) else 1.6 if n=='banner' else 0)
    bild(f'{ARBEIT}/{ziel}.jpg',(3.8,-9.,2.6+r*.9),(3.8,(r-1)*1.3,.75),38,(int(1700*(Q+1)/2),int((620+260*r)*(Q+1)/2)),max(16,int(40*Q)))
def innen_(n):
    from bild import szene,bild,lampe
    Q=float(os.environ.get('GUETE','.5'));bpy.ops.wm.read_factory_settings(use_empty=True);szene(grasn=0,z0=GRUND,sonne=(24,34));H.fertigen(n);d=np.load(f'{ARBEIT}/ganz-{n}.npz');o=objekt(Netz(*(d[f+'0'] for f in KEYS)),n);o.location=(0,0,-HUB)
    bpy.data.worlds['H'].node_tree.nodes['Background'].inputs[1].default_value=.55
    for l in json.load(open(f'{ARBEIT}/haus-{n}.json',encoding='utf-8'))['licht']:x,z,y=l['ort'];lampe((x+2,y+2,z),12*l['staerke'],(1,.56,.24),.06)
    for k,(v,t) in enumerate([((2.0,.32,2.35),(2.,3.2,.6)),((3.5,3.6,2.4),(1.2,.6,.8))]):bild(f'{ARBEIT}/{n}-innen{k}.jpg',v,t,15,(int(900*(Q+1)/2),int(620*(Q+1)/2)),max(16,int(40*Q)),hell=2.6)
def sichten(namen):
    """Alle Lieferstufen mit Sehstrahlen von außen, zurückgeschoben auf den Baukasten-Ursprung."""
    import sichtprobe as S;alt=S.lies;S.lies=lambda p:(lambda c,t_,m:(c-VERSATZ,t_,m))(*alt(p))
    for n in namen:VERSATZ[2]=-hub(n);S.pruefe(n)
def pruefkopie(namen):
    """Für pruefhaus.py: Haus im Baukasten-Ursprung mit drei Tritten statt der Rampe des Spiels, in ARBEIT/ortspruefung."""
    import shutil;o=ARBEIT+'/ortspruefung';os.makedirs(o,exist_ok=True);r=lambda q:[q[0]+2,q[1]+hub(n),q[2]+2]
    for n in namen:
        J=json.load(open(f'{ARBEIT}/haus-{n}.json',encoding='utf-8'));J['koll']=[dict(k,mitte=[a-float(b) for a,b in zip(k['mitte'],VERSATZ)]) for k in J['koll']]+[dict(art='fest',mitte=[2.,-.35-.35*(2-i),.15*(i+1)],mass=[1.2,.36,.3*(i+1)],dreh=0.) for i in range(3)]
        for k in('min','max'):J['grenzen'][k]=r(J['grenzen'][k])
        for l in J['licht']:l['ort']=r(l['ort'])
        json.dump(J,open(f'{o}/haus-{n}.json','w'));shutil.copyfile(f'{ARBEIT}/ganz-{n}.npz',f'{o}/ganz-{n}.npz')
    print('PRUEFKOPIE',len(namen))
def beiwerk_schreiben():
    """Fassungen, Dinge am Haus und deren Netze (nah, mitte, weit) in Haeuser/ortshaus-dinge/."""
    for n in ORT:h=Werk(n);_h[n]['f'](h)
    def u(q,n):
        r=dict(teil=q[0],x=round(q[1]-2,3),z=round(q[2]-2,3),dreh_y=round(-q[3]%360,1));r.update(dict(bezug='haus',y=q[5]) if len(q)>5 else dict(bezug='grund',y=q[4] if len(q)>4 else 0))
        c=hol_teil(q[0])[0][0].co;w=math.radians(q[3]);X=q[1]-2+c[:,0]*math.cos(w)-c[:,1]*math.sin(w);Y=q[2]-2+c[:,0]*math.sin(w)+c[:,1]*math.cos(w)
        x0,x1=(2.1,2.1+int(n[-1])) if n.startswith('ort_anbau') else (-2.1,2.1);r['rand']=round(max(0,x0-float(X.min()),float(X.max())-x1,float(np.abs(Y).max())-2.2),2);return r # so weit ragt das Ding über den Grundriss
    o=ZIEL+'/Haeuser/';json.dump({n:{f:[u(q,n) for q in l] for f,l in d.items()} for n,d in BEIWERK.items()},open(o+'ortshaus-beiwerk.json','w',encoding='utf-8'),ensure_ascii=False,indent=1)
    json.dump(dict(auswahl='Fassung = Hausnummer modulo 3 (a, b, c). Erst Farbregeln auf die Netze, dann bei spiegeln das ganze Haus samt Dingen und Kollision an x=0 spiegeln.',fassungen=FASSUNG),open(o+'ortshaus-fassungen.json','w',encoding='utf-8'),ensure_ascii=False,indent=1)
    A={}
    for n in ORT:
        p=f'{ARBEIT}/haus-{n}.json'
        if os.path.exists(p):J=json.load(open(p,encoding='utf-8'));A[n]={k:J[k] for k in('grenzen','dreiecke','koll','licht','fenster','feuer','tueren')};A[n]['text']=HAEUSER[n]['text']
    json.dump(A,open(o+'ortshaus-angaben.json','w',encoding='utf-8'),ensure_ascii=False)
    T_={q[0] for d in BEIWERK.values() for l in d.values() for q in l}|{'tuer_bohlen','tuer_rot','tuer_gruen','bau_balken_halb','bau_balken_voll','bau_steine_halb','bau_steine_voll','bau_moertel','sack'};os.makedirs(o+'ortshaus-dinge',exist_ok=True)
    for t in sorted(T_):
        for l,e in enumerate(('nah','mitte','weit')):_netz(f'{o}ortshaus-dinge/{t}-{e}.netz.bytes',hol_teil(t)[0][l])
    print('HAUS Beiwerk',len(T_),'Dinge',flush=True)
if __name__=='__main__':
    import teile;a=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [];bpy.ops.wm.read_factory_settings(use_empty=True);vorbereiten()
    if a[:1]==['bild']:[bild_(a[1],int(q[0]),*(int(w) if w.isdigit() else w for w in q[1:])) for q in [z.split(',') for z in a[2:] or ['0']]]
    elif a[:1]==['anbau']:[anbau_bild(a[1],int(k)) for k in a[2:] or ['0']]
    elif a[:1]==['dinge']:dinge_(a[1],a[2:])
    elif a[:1]==['angaben']:beiwerk_schreiben()
    elif a[:1]==['innen']:innen_(a[1])
    elif a[:1]==['sicht']:sichten(a[1:])
    elif a[:1]==['pruefkopie']:pruefkopie(a[1:])
    else:
        for n in teile.wahl(ORT):VERSATZ[2]=-hub(n);H.baue(n);ausrichten(n)
        if '--teil' not in a:beiwerk_schreiben()
