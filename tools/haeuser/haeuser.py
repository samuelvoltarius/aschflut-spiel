"""Fertige Häuser aus den Bauteilen. blender -b -P haeuser.py -- [Namen] [--teil i/n]
Boden des Geländes auf z=0, Erdgeschoss auf 0,6 m, Schauseite -y (Unity -z), Ursprung vordere linke Hausecke."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *;import leben
HAEUSER={}
DREH=('muehlrad','glocke');BEW=('tuer_','tor_',*DREH) # DREH liegt auch in den Netzdateien nicht bei, sondern einzeln
class Werk(Haus):
    def __init__(s,name):super().__init__(name);s.licht=[];s.saat=int(hashlib.md5(name.encode()).hexdigest()[:4],16)%97;s.durchhang=1.;s.hub=.6
    def rein(s,sub,x,y,dreh,z=0.):
        a=math.radians(dreh);c,d=math.cos(a),math.sin(a);f=lambda p:(x+c*p[0]-d*p[1],y+d*p[0]+c*p[1])
        for n,px,py,pz,w,sp,sx in sub.l:q=f((px,py));s.l.append((n,q[0],q[1],pz+z,w+dreh,sp,sx))
        s.licht+=[(*f(p),p[2]+z,w) for *p,w in sub.licht]
    def ring(s,ort,B,T,z,art,ohne=()):
        """Knoten ringsum, ohne die genannten Rasterpunkte."""
        n=len(s.l);s.knoten(ort,B,T,z,art);s.l[n:]=[q for q in s.l[n:] if (round(q[1]-ort[0]),round(q[2]-ort[1])) not in ohne]
    def sockel2(s,ort,B,T,z=0.,ohne=(),seiten=('vorn','rechts','hinten','links')):
        s.ring(ort,B,T,z,'sockel_knoten',ohne)
        for w in seiten:
            for i in range(0,int(B if w in('vorn','hinten') else T),2):x,y,d=s.auf(ort,B,T,w,i);s.setze('sockel_feld',x,y,z,d)
    def an(s,ort,B,T,wer,n,i,z,vor=.125,dreh=0):x,y,d=s.auf(ort,B,T,wer,i,vor);s.setze(n,x,y,z,d+dreh)
    def kamin(s,x,y,geschosse,z=0.,mehr=0):
        for i in range(geschosse):s.setze('schornstein_schaft',x,y,z+3*i)
        for i in range(mehr):s.setze('schornstein_stueck',x,y,z+3*geschosse+i,90*i)
        s.setze('schornstein_kopf',x,y,z+3*geschosse+mehr)
    def lampe(s,x,y,z,w=1.):s.licht.append((x,y,z,w))
def haus(name,text):
    def d(f):HAEUSER[name]=dict(f=f,text=text);return f
    return d
@haus('wohnhaus_gross','zweigeschossig, unten Bruchstein, oben Fachwerk, Schieferdach mit zwei Gauben, Küchenanbau, Vordach')
def _(h):
    O_=(0,0);B,T=8,6
    h.sockel2(O_,B,T);h.boden(O_,B,T,0,'boden_dielen');h.ring(O_,B,T,0,'pfosten_stein');h.ring(O_,B,T,3,'pfosten_holz')
    h.wand(O_,B,T,0,'vorn',['stein_fenster','stein_tuer','stein_fenster','stein_voll_b'],'laden_offen_gruen','tuer_rot');h.wand(O_,B,T,0,'rechts',['stein_fenster','stein_tuer','stein_voll'],'laden_offen_gruen');h.wand(O_,B,T,0,'hinten',['stein_voll','stein_fenster','stein_voll_b','stein_fenster']);h.wand(O_,B,T,0,'links',['stein_voll','stein_voll_b','stein_fenster'])
    h.wand(O_,B,T,3,'vorn',['fachwerk_fenster','fachwerk_kreuz','fachwerk_fenster','fachwerk_mann'],'laden_offen_gruen');h.wand(O_,B,T,3,'rechts',['fachwerk_mann','fachwerk_fenster','fachwerk_a']);h.wand(O_,B,T,3,'hinten',['fachwerk_a','fachwerk_fenster','fachwerk_kreuz','fachwerk_b']);h.wand(O_,B,T,3,'links',['fachwerk_fenster','fachwerk_mann','fachwerk_b'],'laden_offen_gruen')
    h.boden(O_,B,T,3,'boden_dielen',((4,4),(6,4)));h.setze('boden_loch',8,6,3,180);h.setze('treppe',8,6,0,180);h.boden(O_,B,T,6,'boden_dielen')
    h.dach(O_,B,T,6,'schiefer',gauben=(1,3),hinten=(2,),giebel='fachwerk')
    # Küchenanbau, um ein Feld zurückgesetzt
    A_=(8,2);ab=((0,0),(0,2),(0,4));h.sockel2(A_,4,4,0,ab,('vorn','rechts','hinten'));h.boden(A_,4,4,0,'boden_stein');h.ring(A_,4,4,0,'pfosten_holz',ab)
    h.wand(A_,4,4,0,'vorn',['bohlen_voll','bohlen_fenster'],'laden_offen_gruen');h.wand(A_,4,4,0,'rechts',['bohlen_tuer','bohlen_voll']);h.wand(A_,4,4,0,'hinten',['bohlen_fenster','bohlen_voll']);h.dach(A_,4,4,3,'schindel',enden=(0,1),giebel='bretter');h.boden(A_,4,4,3,'boden_dielen');h.setze('stufen_stein',12,2,0,90)
    # Eingang
    for x in(2,4):h.setze('laube_boden',x,0);h.setze('vordach_feld',x,0)
    h.setze('vordach_ende_l',2,0);h.setze('vordach_ende_r',6,0);h.setze('stuetze_rand',2,-2);h.setze('stuetze',4,-2);h.setze('stuetze_rand',6,-2,0,0,True);h.setze('stufen_stein',2,-2);h.setze('gelaender',4,-2);h.setze('gelaender_seite',2,-2,0,90);h.setze('gelaender_seite',6,-2,0,90)
    h.kamin(.67,3,3);h.setze('herd',1.13,3,0,90);h.lampe(1.6,3,.9,1.5)
    # Trennwand oben
    h.setze('pfosten_holz',4,2,3);h.setze('pfosten_holz',4,4,3);h.setze('fachwerk_a',4,0,3,90);h.setze('fachwerk_tuer',4,2,3,90);h.setze('tuer_bohlen',4,2.49,3,90)
    # Einrichtung
    h.setze('tisch',4.1,2.6,0,90);h.setze('bank',3.35,2.6,0,90);h.setze('bank',4.85,2.6,0,90);h.setze('geschirr',4.1,2.5,.77,30);h.setze('kerze',4.1,3.1,.77);h.lampe(4.1,2.9,1.35);h.setze('regal',3.0,5.62,0);h.setze('truhe',6.7,.6,0,180);h.setze('korb_brot',4.05,2.0,.77,40);h.setze('kraeuter',1.6,5.80,2.4)
    h.setze('teppich',6.35,2.95,0);h.setze('laeufer',4.1,2.95,.77,90);h.setze('fell',2.62,3.05,0,84);h.setze('holzkorb',.62,4.35,0,20);h.setze('besen',.18,1.9,0,90);h.setze('wandhaken',7.82,1.05,1.65,-90);h.setze('schuhe',7.35,1.2,0,-80)
    h.setze('teppich',2.6,3.0,3,90);h.setze('schuhe',1.85,1.05,3,170);h.setze('wandhaken',3.0,.13,4.6,180);h.setze('fell',6.35,1.7,3,95);h.setze('schuhe',6.35,.9,3,10);h.setze('vorrat',9.3,5.86,1.95);h.setze('besen',11.86,4.4,0,-90);h.setze('laeufer',10.2,3.6,.77)
    h.setze('bett',1.0,1.45,3,180);h.setze('truhe',2.7,.5,3,180);h.setze('regal',1.8,5.68,3);h.setze('hocker',2.2,1.9,3);h.setze('bett',7.2,1.45,3,180);h.setze('tisch',5.3,.75,3);h.setze('hocker',5.3,1.5,3);h.setze('standlaterne',5.7,.7,3.77);h.lampe(5.7,.7,4.1,.7);h.lampe(2.4,2.6,4.6,.7)
    h.setze('fass',11.4,5.4,0);h.setze('fass',10.6,5.5,0,50);h.setze('sack',9.8,5.4,0,20);h.setze('sack',9.35,5.2,0,120);h.setze('regal',8.4,4.9,0,90);h.setze('tisch',10.2,3.6,0);h.setze('kraeuter',10.6,2.18,2.45,180);h.lampe(10,3.9,2.0,.8)
    # draußen
    g=-.6;h.setze('holzstapel',10.0,1.76,g);h.setze('hackklotz',11.6,.2,g,25);h.setze('fass',7.55,-.62,g,10);h.setze('eimer',7.0,-.6,g,80);h.an(O_,B,T,'vorn','laterne',3.72,2.0,.17);h.lampe(3.72,-.55,1.9,.35)
    for x in(1,5):h.an(O_,B,T,'vorn','blumenkasten_rot',x,4.02)
    h.setze('bank',5.1,-.55,0);h.setze('efeu',-.19,5,g,-90)
@haus('scheune','kleine Scheune, Tor im Giebel, Heuboden, Holzschuppen an der Seite')
def _(h):
    s=Werk('s');O_=(0,0);B,T=6,6
    s.sockel(O_,B,T);s.boden(O_,B,T,0,'boden_lehm');s.ring(O_,B,T,0,'pfosten_holz')
    s.wand(O_,B,T,0,'links',['bohlen_voll','bohlen_tor','bohlen_voll']);s.wand(O_,B,T,0,'vorn',['bohlen_voll','bohlen_voll','bohlen_fenster']);s.wand(O_,B,T,0,'rechts',['bohlen_voll','bohlen_fenster','bohlen_voll']);s.wand(O_,B,T,0,'hinten',['bohlen_voll','bohlen_tuer','bohlen_voll'])
    s.dach(O_,B,T,3,'schindel',giebel='bretter');s.boden((2,0),4,T,3,'boden_dielen');
    for y in(2,4):
        s.setze('pfosten_holz',2,y,0)
        for x in(4,):s.setze('pfosten_holz',x,y,0)
    for y in(0,2,4):s.setze('feld_offen',2,y,0,90)
    s.setze('gelaender',4,4,0,0);s.setze('gelaender',4,2,0,90) if 0 else s.setze('gelaender',2,4,0,0)
    s.setze('leiter',1.72,1.3,0,90);s.setze('heuhaufen',4.6,1.5,0,20);s.setze('heuhaufen',4.2,3.2,3,75);s.setze('heugabel',3.0,.42,0,180);s.setze('karren',3.7,3.0,0,-90);s.setze('fass',.65,5.3,0);s.setze('sack',1.3,5.35,0,30);s.setze('sack',1.75,5.3,0,100);s.setze('trog',5.0,5.45,0);s.setze('kiste',.8,.6,0,8);s.setze('werkzeugwand',1.0,5.86,1.4)
    s.lampe(1.2,3,2.3,1.4);s.lampe(3.1,4.9,2.2,1.2)
    h.rein(s,T,0,90);h.setze('stufen_stein',2,0);O2=(0,0)
    for y in(0,2,4):h.setze('vordach_feld',6,y,0,90);
    h.setze('vordach_ende_l',6,0,0,90);h.setze('vordach_ende_r',6,6,0,90)
    for y in(0,2,4,6):h.setze('stuetze' if y in(2,4) else 'stuetze_rand',8,y,-.0,90,y==6);h.setze('sockel_knoten',8,y,0)
    g=-.6;h.setze('holzstapel',6.32,1.4,g,90);h.setze('holzstapel',6.32,3.7,g,90);h.setze('hackklotz',7.9,-1.1,g,40);h.setze('fass',.5,-.65,g);h.setze('trog',5.1,-.75,g,4);h.an(O2,6,6,'vorn','laterne',4.6,2.2);h.lampe(4.6,-.5,2.1,.35);h.setze('efeu',-.13,1.0,g,-90)
@haus('wohnhaus_klein','eingeschossiges Fachwerkhaus mit Strohdach, Gaube, Kamin am Giebel, Holzlege')
def _(h):
    O_=(0,0);B,T=6,4
    h.sockel(O_,B,T);h.boden(O_,B,T,0,'boden_dielen');h.ring(O_,B,T,0,'pfosten_holz')
    h.wand(O_,B,T,0,'vorn',['fachwerk_fenster','fachwerk_tuer','fachwerk_fenster'],'laden_offen_rot','tuer_bohlen');h.wand(O_,B,T,0,'rechts',['fachwerk_fenster','fachwerk_b'],'laden_offen_rot');h.wand(O_,B,T,0,'hinten',['fachwerk_a','fachwerk_fenster','fachwerk_b'],'laden_offen_rot');h.wand(O_,B,T,0,'links',['fachwerk_a','fachwerk_b'])
    h.boden(O_,B,T,3,'boden_dielen');h.dach(O_,B,T,3,'stroh',gauben=(1,),giebel='bretter');h.setze('stufen_stein',2,0)
    h.kamin(.64,2,2);h.setze('herd',1.10,2,0,90);h.lampe(1.6,2,.9,1.4)
    h.setze('bett',5.25,2.7,0);h.setze('tisch',3.4,2.0,0);h.setze('bank',3.4,2.72,0);h.setze('hocker',3.0,1.35,0);h.setze('hocker',3.9,1.3,0,50);h.setze('geschirr',3.3,2.0,.77);h.setze('kerze',3.85,2.1,.77);h.lampe(3.85,2.1,1.35);h.setze('truhe',5.2,.5,0,180);h.setze('regal',1.78,3.68,0);h.setze('kraeuter',4.2,3.86,2.4);h.setze('korb_brot',2.8,2.1,.77)
    h.setze('teppich',3.35,1.95,0);h.setze('laeufer',3.6,2.0,.77);h.setze('fell',4.45,2.9,0,90);h.setze('schuhe',4.42,1.75,0,75);h.setze('holzkorb',.62,3.4,0,30);h.setze('wandhaken',.8,3.87,1.65);h.setze('besen',.13,.85,0,90);h.setze('vorrat',.13,.35,1.9,90)
    g=-.6;h.an(O_,B,T,'vorn','blumenkasten_rot',1,1.02);h.an(O_,B,T,'vorn','blumenkasten_weiss',5,1.02);h.an(O_,B,T,'vorn','laterne',3.75,1.95);h.lampe(3.75,-.5,1.85,.35);h.setze('bank',5.1,-.62,g);h.setze('blumentopf',1.85,-.62,g);h.setze('blumentopf',4.0,-.55,g,70);h.setze('holzstapel',6.18,1.6,g,90);h.setze('fass',-.65,-.1,g);h.setze('eimer',-.7,.55,g,30);h.setze('hackklotz',7.6,.3,g);h.setze('efeu',-.13,2.9,g,-90)
@haus('gasthaus','zwei Geschosse, acht Meter tief, Altan über dem Eingang, drei Gauben, Stallanbau, Schild')
def _(h):
    O_=(0,0);B,T=12,8;V=['fachwerk_a','fachwerk_mann','fachwerk_b','fachwerk_kreuz']
    h.sockel2(O_,B,T);h.boden(O_,B,T,0,'boden_dielen');
    for z in(0,3):h.ring(O_,B,T,z,'pfosten_holz')
    h.wand(O_,B,T,0,'vorn',['fachwerk_fenster','fachwerk_fenster','fachwerk_tuer','fachwerk_fenster','fachwerk_mann','fachwerk_fenster'],'laden_offen_gruen','tuer_bohlen');h.wand(O_,B,T,0,'rechts',['fachwerk_fenster','fachwerk_tuer','fachwerk_a','fachwerk_b'],'laden_offen_gruen');h.wand(O_,B,T,0,'hinten',['fachwerk_a','fachwerk_tuer','fachwerk_fenster','fachwerk_kreuz','fachwerk_fenster','fachwerk_b']);h.wand(O_,B,T,0,'links',['stein_fenster','stein_voll','stein_voll_b','stein_fenster'],'laden_offen_gruen')
    h.wand(O_,B,T,3,'vorn',['fachwerk_fenster','fachwerk_kreuz','fachwerk_tuer','fachwerk_kreuz','fachwerk_fenster','fachwerk_kreuz'],'laden_offen_gruen','tuer_bohlen');h.wand(O_,B,T,3,'rechts',['fachwerk_mann','fachwerk_fenster','fachwerk_fenster','fachwerk_mann']);h.wand(O_,B,T,3,'hinten',['fachwerk_fenster','fachwerk_kreuz','fachwerk_fenster','fachwerk_kreuz','fachwerk_fenster','fachwerk_kreuz']);h.wand(O_,B,T,3,'links',['fachwerk_a','fachwerk_mann','fachwerk_mann','fachwerk_b'])
    h.boden(O_,B,T,3,'boden_dielen',((8,6),(10,6)));h.setze('boden_loch',12,8,3,180);h.setze('treppe',12,8,0,180);h.boden(O_,B,T,6,'boden_dielen');h.dach(O_,B,T,6,'schindel',gauben=(0,2,4),hinten=(1,4),giebel='fachwerk',laden_='laden_offen_gruen',gaube_reihe=1)
    # Altan
    for x in(2,4,6):h.setze('galerie_boden',x,0,3);h.setze('gelaender',x,-2,3);h.setze('laube_boden',x,0)
    for x in(2,4,6,8):h.setze('galerie_pfosten',x,-2,0)
    for x in(2,8):h.setze('gelaender_seite',x,-2,3,90);h.setze('gelaender_seite',x,-2,0,90)
    for x in(2,4,6,8):h.setze('stuetze_kurz',x,-2,3)
    h.setze('gelaender',2,-2,0);h.setze('gelaender',6,-2,0);h.setze('stufen_stein',4,-2)
    # Stall
    A_=(12,2);ab=((0,0),(0,2),(0,4),(0,6));h.sockel2(A_,6,6,0,ab,('vorn','rechts','hinten'));h.boden(A_,6,6,0,'boden_lehm');h.ring(A_,6,6,0,'pfosten_holz',ab)
    h.wand(A_,6,6,0,'vorn',['bohlen_voll','bohlen_tor','bohlen_voll']);h.wand(A_,6,6,0,'rechts',['bohlen_voll','bohlen_fenster','bohlen_voll']);h.wand(A_,6,6,0,'hinten',['bohlen_voll','bohlen_fenster','bohlen_voll']);h.dach(A_,6,6,3,'stroh',enden=(0,1),giebel='bretter');h.setze('stufen_stein',14,2)
    h.setze('gelaender',14,6,0,90);h.setze('pfosten_halb',14,6,0);h.setze('pfosten_halb',16,6,0);h.setze('gelaender',16,6,0,90);h.setze('heuhaufen',16.6,4.0,0,30);h.setze('trog',13.1,7.4,0);h.setze('karren',13.4,4.3,0,200);h.lampe(14.5,5,2.2,.7)
    # Gaststube
    h.kamin(.67,4,3,0,2);h.setze('herd',1.13,4,0,90);h.lampe(1.7,4,.9,2.)
    for x,y in((4,4),(8,4)):h.setze('pfosten_holz',x,y,0);h.setze('pfosten_holz',x,y,3)
    h.setze('theke',6.6,5.2,0);h.setze('fass_liegend',5.3,7.2,0);h.setze('fass_liegend',6.35,7.2,0);h.setze('regal',7.5,7.66,0);h.setze('fass',4.4,7.3,0);h.setze('geschirr',5.7,5.2,1.1);h.setze('geschirr',7.3,5.25,1.1,120);h.setze('kerze',6.5,5.1,1.1);h.lampe(6.5,5.1,1.7)
    for x,y,d in((2.6,1.5,0),(2.7,6.5,0),(7.6,1.7,0),(10.2,1.7,0),(10.2,4.0,0)):h.setze('tisch',x,y,0,d);h.setze('bank',x,y-.72,0);h.setze('bank',x,y+.72,0);h.setze('kerze',x+.2,y,.77);h.setze('geschirr',x-.3,y,.77,x*50);h.lampe(x+.2,y,1.35,.8)
    h.setze('fell',2.75,4.05,0,86);h.setze('holzkorb',.6,5.25,0,15);h.setze('besen',.18,2.85,0,90);h.setze('vorrat',9.3,7.87,1.95);h.setze('vorrat',4.6,7.87,1.95);h.setze('wandhaken',9.05,.13,1.65,180);h.setze('laeufer',7.6,1.7,.77);h.setze('laeufer',2.6,1.5,.77);h.setze('teppich',2.3,1.4,3,90);h.setze('teppich',6.0,1.5,3,90);h.setze('teppich',10.0,1.6,3,90);h.setze('schuhe',6.4,2.3,3,80);h.setze('wandhaken',2.0,3.87,4.6) if 0 else h.setze('wandhaken',11.87,1.1,4.6,-90) if 0 else h.setze('wandhaken',1.0,7.87,4.6);h.setze('schuhe',1.0,7.6,3,185)
    # Kammern oben: Flur hinten, drei Zimmer vorn
    for x in(2,4,6,8,10,12):
        if x in(2,6,10):h.setze('pfosten_holz',x,4,3)
    for i,x in enumerate((0,2,4,6,8,10)):h.setze(('fachwerk_a','fachwerk_tuer','fachwerk_tuer','fachwerk_b','fachwerk_tuer','fachwerk_a')[i],x,4,3);(i in(1,2,4)) and h.setze('tuer_bohlen',x+.49,4,3,0)
    for x in(4,8):h.setze('pfosten_holz',x,2,3);h.setze('fachwerk_mann',x,0,3,90);h.setze('fachwerk_b',x,2,3,90)
    for x in(3.3,7.2,11.2):h.setze('bett',x if x>4 else 1.0,2.75 if x>4 else 1.3,3,0 if x>4 else 180);h.setze('truhe',x-1.55,3.5 if x<4 else 3.5,3) if 0 else h.setze('hocker',x-1.2,2.9,3);h.setze('standlaterne',x-1.2,2.9,3.46);h.lampe(x-1.2,2.9,3.8,.6)
    h.setze('truhe',9.0,.6,3,180);h.setze('truhe',3.15,.5,3,180);h.setze('regal',2.2,7.66,3)
    g=-.6;h.setze('schild_kessel',1.98,-.13,3.0+.3) if 0 else h.setze('schild_kessel',10,-.13,3.3);h.an(O_,B,T,'vorn','laterne',4.2,1.95);h.an(O_,B,T,'vorn','laterne',5.8,1.95);h.lampe(4.2,-.5,1.85,.35);h.lampe(5.8,-.5,1.85,.35)
    for x,z in((9,4.02),(1,4.02),(7,1.02)):h.an(O_,B,T,'vorn','blumenkasten_rot' if x!=7 else 'blumenkasten_weiss',x,z)
    h.setze('fass',9.1,-.7,g);h.setze('fass',9.85,-.62,g,40);h.setze('fass',9.45,-1.35,g,90);h.setze('kiste',11.2,-.6,g,5);h.setze('sack',11.2,-.6,g+.55);h.setze('bank',7.0,-.55,0);h.setze('tisch',1.0,-1.6,g);h.setze('bank',1.0,-2.35,g);h.setze('bank',1.0,-.85,g);h.setze('trog',17.0,1.2,g);h.setze('holzstapel',16.9,8.2+.0,g,180);h.setze('efeu',-.19,6,g,-90);h.setze('efeu',-.19,7.2,g,-90)
@haus('schmiede','Bruchsteinhaus mit offener Werkhalle, Esse mit großem Kamin, Schieferdach')
def _(h):
    O_=(0,0);B,T=10,6
    h.sockel(O_,B,T);h.boden(O_,B,T,0,'boden_stein')
    n=len(h.l);h.ring(O_,B,T,0,'pfosten_stein');h.l[n:]=[('pfosten_holz',*q[1:4],0,False,1.) if q[1]>=7.9 else q for q in h.l[n:]]
    h.wand(O_,B,T,0,'vorn',['stein_fenster','stein_tuer','stein_voll','feld_offen','feld_offen'],'laden_offen_rot','tuer_bohlen');h.wand(O_,B,T,0,'rechts',['feld_offen','feld_offen','bohlen_voll']);h.wand(O_,B,T,0,'hinten',['bohlen_fenster','bohlen_voll','stein_fenster','stein_voll','stein_voll_b']);h.wand(O_,B,T,0,'links',['stein_voll_b','stein_fenster','stein_voll'],'laden_offen_rot')
    for y in(2,4):h.setze('pfosten_stein',6,y,0)
    h.setze('stein_tuer',6,0,0,90);h.setze('tuer_bohlen',6,.49,0,90);h.setze('stein_voll',6,2,0,90);h.setze('stein_voll_b',6,4,0,90)
    h.boden(O_,6,T,3,'boden_dielen');h.dach(O_,B,T,3,'schiefer',gauben=(1,),giebel='bretter')
    h.setze('stufen_stein',2,0);h.setze('stufen_stein',6,0);h.setze('stufen_stein',8,0)
    h.setze('esse',6.19,3.7,0,90);h.kamin(6.58,3.7,1,2.93,1);h.lampe(6.95,3.7,1.35,2.5)
    h.setze('amboss',8.3,3.2,0,200);h.setze('blasebalg',6.75,5.35,0,180);h.setze('trog',8.6,5.35,0);h.setze('werkzeugwand',7.0,5.86,1.25);h.setze('schleifstein',9.1,1.1,0,70);h.setze('kiste',9.45,4.6,0,85);h.setze('eimer',7.7,4.6,0);h.an(O_,B,T,'rechts','gelaender',2.0,0,0)
    h.setze('werkzeugwand',6.19,1.0+1.9,1.9,90) if 0 else None
    h.setze('bett',.85,4.75,0);h.setze('tisch',3.6,2.6,0);h.setze('bank',3.6,3.32,0);h.setze('hocker',3.3,1.9,0);h.setze('truhe',2.5,5.5,0);h.setze('regal',4.6,5.60,0);h.setze('kerze',3.8,2.6,.77);h.setze('geschirr',3.2,2.6,.77);h.lampe(3.8,2.6,1.4,1.2);h.setze('kiste',5.3,.62,0);h.setze('fass',.6,.6,0)
    h.setze('teppich',1.75,2.3,0,90);h.setze('laeufer',3.5,2.6,.77);h.setze('fell',1.85,4.6,0,90);h.setze('schuhe',1.65,3.55,0,100);h.setze('wandhaken',3.4,5.83,1.65);h.setze('besen',5.83,2.4,0,-90);h.setze('vorrat',.17,1.1,1.95,90);h.setze('besen',6.18,2.3,0,90);h.setze('holzkorb',7.45,2.3,0,10)
    g=-.6;h.setze('schild_amboss',6,-.18,1.95);h.an(O_,B,T,'vorn','laterne',3.75,2.05,.17);h.lampe(3.75,-.55,1.95,.35);h.setze('holzstapel',5.0,-.24,g);h.setze('fass',.75,-.75,g);h.setze('fass',1.5,-.7,g,60);h.setze('kiste',10.7,2.2,g,95);h.setze('kiste',10.72,2.15,g+.55,80);h.setze('karren',11.7,-.4,g,150);h.setze('efeu',-.19,4.8,g,-90);h.setze('hackklotz',10.8,4.2,g)
@haus('lagerhaus','dreigeschossiger Speicher am Hafen: schmaler Giebel zum Wasser, Ladetore übereinander, Kranbalken, Steg')
def _(h):
    s=Werk('s');O_=(0,0);B,T=8,6
    s.sockel(O_,B,T);s.boden(O_,B,T,0,'boden_stein');s.ring(O_,B,T,0,'pfosten_stein')
    s.wand(O_,B,T,0,'links',['stein_voll','bohlen_tor','stein_voll_b']);s.wand(O_,B,T,0,'vorn',['stein_voll','stein_fenster','stein_voll_b','stein_tuer'],None,'tuer_bohlen');s.wand(O_,B,T,0,'rechts',['stein_voll','stein_voll_b','stein_voll']);s.wand(O_,B,T,0,'hinten',['stein_voll_b','stein_fenster','stein_voll','stein_voll_b'])
    for z in(3,6):
        s.ring(O_,B,T,z,'pfosten_holz');s.wand(O_,B,T,z,'links',['bohlen_fenster','bohlen_tor','bohlen_fenster'],'laden_offen_gruen');s.wand(O_,B,T,z,'vorn',['bohlen_voll','bohlen_fenster','bohlen_voll','bohlen_fenster']);s.wand(O_,B,T,z,'rechts',['bohlen_voll','bohlen_fenster','bohlen_voll']);s.wand(O_,B,T,z,'hinten',['bohlen_fenster','bohlen_voll','bohlen_fenster','bohlen_voll']);s.boden(O_,B,T,z,'boden_dielen',((4,4),(6,4)) if z==3 else((4,0),(6,0)));s.setze('boden_loch',*((8,6,3,180) if z==3 else(4,0,6,0)));s.setze('treppe',*((8,6,0,180) if z==3 else(4,0,3,0)))
        for x,y in((2,2),(4,2),(6,2),(2,4),(4,4)):s.setze('pfosten_holz',x,y,z-3)
        if z==6:
            for x,y in((2,2),(4,2),(6,2),(2,4),(4,4)):s.setze('pfosten_holz',x,y,z)
    s.boden(O_,B,T,9,'boden_dielen');s.dach(O_,B,T,9,'schindel',gauben=(2,),hinten=(2,),giebel='bretter',gaube_reihe=0);s.setze('ladebaum',0,3,12.05,-90)
    # Waren
    for x,y,z,n,d in((.9,.8,0,'fass',0),(1.7,.75,0,'fass',30),(.9,1.55,0,'fass',70),(2.9,.7,0,'kiste',4),(3.75,.72,0,'kiste',-6),(3.3,.7,.55,'kiste',12),(5.0,.7,0,'sack',0),(5.5,.75,0,'sack',60),(5.25,1.15,0,'sack',130),(.8,5.2,0,'kiste',90),(1.6,5.3,0,'fass_liegend',0),(2.8,5.3,0,'fass_liegend',0),(1.2,4.4,0,'seilrolle',0),(1.2,1.0,3,'kiste',10),(1.2,1.0,3.55,'kiste',-8),(2.9,.8,3,'sack',0),(3.3,.8,3,'sack',80),(3.1,1.2,3,'sack',10),(3.1,.95,3.45,'sack',50),(5.,5.3,6,'fass',0),(5.8,5.2,6,'fass',40),(3.,5.2,3,'fass',0),(2.2,5.3,3,'kiste',5),(1.4,1.2,6,'kiste',0),(3.,1.,6,'fass',0),(7.3,5.1,6,'kiste',30),(1.5,5.,6,'sack',0)):s.setze(n,x,y,z,d)
    s.setze('tisch',6.9,3.0,0,90);s.setze('hocker',6.2,3.0,0);s.setze('teppich',6.3,2.9,0,90);s.setze('wandhaken',7.82,1.1,1.65,-90);s.setze('besen',7.82,1.75,0,-90);s.setze('laeufer',6.9,2.9,.77,90);s.setze('standlaterne',6.9,3.4,.77);s.lampe(6.9,3.4,1.1);s.lampe(3,3,2.2,1.2);s.lampe(3,3,5.2,.9);s.lampe(3,3,8.2,.7)
    h.rein(s,T,0,90)
    for x in(0,2,4):h.setze('laube_boden',x,0)
    for x in(0,2,4):h.setze('laube_boden',x,-2.0,0)
    h.setze('stufen_stein',6,7,0,90) if 0 else h.setze('stufen_stein',6,6,0,90);g=-.6
    for x,y in((.1,-4.35),(3.,-4.4),(5.9,-4.35)):h.setze('poller',x,y,0)
    h.setze('fass',.7,-.9,0);h.setze('fass',1.4,-.75,0,60);h.setze('kiste',5.2,-.85,0,10);h.setze('kiste',5.25,-.8,.55,-14);h.setze('kiste',4.3,-.75,0,4);h.setze('seilrolle',1.2,-3.1,0,40);h.setze('sack',4.6,-1.6,0);h.setze('sack',5.1,-1.75,0,60);h.setze('kiste',2.98,-1.62,9.22,20);h.setze('schild_anker',6,-.15,3.4) if 0 else h.setze('schild_anker',2,-.15,3.55);h.setze('laterne',4,-.21,2.05);h.lampe(4,-.6,1.95,.4);h.setze('karren',7.6,-1.2,g,200)
def biege(N,saat,k=1.):
    """Leichtes Setzen: First hängt durch, Wände stehen nicht ganz im Lot. Stetig über alle Teile, deshalb ohne Fugen."""
    c=N.co;w=np.clip((c[:,2]-3.0)/6,0,1);w=w*w*(3-2*w);r=np.random.default_rng(saat);p=r.uniform(0,6.28,6);x,y,z=c.T
    dz=-.055*w*(1+np.sin(x*.72+p[0]))-.02*w*np.sin(x*1.9+p[1]);dx=.045*w*np.sin(z*.45+p[2]);dy=.045*w*np.sin(x*.55+z*.3+p[3]);sa=k.sack(c) if hasattr(k,'sack') else 0;k=k(c)[:,None] if callable(k) else k;N.co=(c+k*np.stack([dx,dy,dz],1)).astype(np.float32);N.co[:,2]-=sa;return N
def altere(N,saat,feuer=()):
    """Erdspritzer und Grünschleier unten, Tönung wandert über das Haus."""
    P=N.co[N.tri];k=np.clip(1-(P[...,2])/(.75+.25*np.sin(P[...,0]*2.1+saat)*np.sin(P[...,1]*1.7)),0,1)**1.3;f=1-k[...,None]*np.array([.42,.36,.55]);v=1+.05*np.sin(P[...,0]*.9+saat)*np.sin(P[...,2]*1.3+P[...,1]*.8);N.fa[...,:3]*=f*v[...,None]
    q=(N.mat==4)[:,None];x,y,z=P[...,0],P[...,1],P[...,2] # Stadt: Regenfahnen, Ausbleichen, Ruß der Schornsteine
    if q.any():
        a=np.sin(x*2.9+y*3.3+saat)+np.sin(x*5.3-y*4.1+saat*2)+.7*np.sin(x*9.1+y*8.3);g=np.sin(x*.8+z*.7+saat)+np.sin(y*.9-z*1.1+saat*3)+.6*np.sin(z*2.1+x*1.3);u=np.clip(((z+.4)%3.)/3.,0,1)**2;w=np.clip(.10+.09*a*u+.07*g,0,.36)*q;N.fa[...,:3]*=1-w[...,None]*np.array([.85,.92,1.05])
    n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9)
    for M,q in feuer: # Ruß: Feuerraum, Stirn und Kehle des Rauchfangs, Decke davor. Sonst bleibt der Raum sauber
        l=(P-np.array(M.translation))@np.array(M.to_3x3());x,y,z=l[...,0],l[...,1],l[...,2]-q;s=lambda a,b,t:(lambda t:t*t*(3-2*t))(np.clip((t-a)/(b-a),0,1));w=1+.35*np.sin(x*9+z*4)*np.sin(z*7-x*3)
        zu=((n[:,None]*(np.array(M@Vector((0,-.6,q+.7)))-P)).sum(-1)>0)
        raum=(np.abs(x)<.66)*(y>-.80)*(y<.12)*s(-.02,.15,z)*s(1.15,.95,z)*(N.mat!=2)[:,None]*zu
        stirn=.62*s(.62,.10,np.abs(x))*s(.80,.95,z)*s(1.75,1.0,z)*(y<-.3)*(y>-1.3)*w
        decke=.55*np.exp(-(x/.95)**2-((y+.75)/.85)**2)*s(1.9,2.35,z)*(z<2.75)*zu*w
        k=np.clip(np.maximum(raum*.74,np.maximum(stirn,decke)),0,.85);N.fa[...,:3]*=1-k[...,None]*np.array([.94,.98,1.])
    return N
def fertigen(n,lod=(0,1,2),strahlen=12):
    h=Werk(n);HAEUSER[n]['f'](h);u=h.hub;h.l=[(q[0],q[1],q[2],q[3]+u,*q[4:]) for q in h.l];h.licht=[(x,y,z+u,w) for x,y,z,w in h.licht];h.feuer=[(h.matrix(q),{'herd':.42,'esse':.90}[q[0]]) for q in h.l if q[0] in('herd','esse')];fein=getattr(h,'fein',0)and leben.stadtleben(h);h.l.sort(key=lambda q:q[0].startswith(BEW)+q[0].startswith(DREH));return h
KEYS=('co','tri','no','uv','fa','mat')
def baue(n):
    import time;t0=time.time();h=fertigen(n);st=[];alles=[];fahr=[];roh_=f'{ARBEIT}/roh-{n}.npz';alt=np.load(roh_) if os.environ.get('NUR_ALTERN') and os.path.exists(roh_) else None;merk={} # NUR_ALTERN=1: nur Verwitterung und Wandflecken neu, in Sekunden
    for l in range(3):
        if alt is not None:N,nr,fest,ruht,roh=Netz(*(alt[f'{k}{l}'] for k in KEYS)),alt[f'nr{l}'],*alt[f'z{l}'].tolist();f=None
        else:
          N=altere(biege(h.netz(l),h.saat,h.durchhang),h.saat,h.feuer);fest=len(h.netz(l,BEW));ruht=len(h.netz(l,DREH)) # Türblätter stehen am Ende der Liste
          N=verdeckung(N,14 if l==0 else 10,2.0,0.,.35,raster=.04);roh=len(N);nr=np.arange(roh);m=N.fa[...,3].max(1)>.045;m|=aussen(N,40,0.,-.6,nur=~m);f=auswahl(N,m&(nr<fest)) # was im Mauerwerk steckt, fällt weg
          N=auswahl(N,m);nr=nr[m]
          if l==2:m=aussen(N,48,0.,-.35);N=auswahl(N,m);nr=nr[m];f=auswahl(N,nr<ruht)
        if getattr(h,'fein',0):
            merk.update({f'{k}{l}':getattr(N,k) for k in KEYS},**{f'nr{l}':nr,f'z{l}':np.array([fest,ruht,roh])})
            N,k=leben.altern(N,h,l);nr=nr[k];sp=leben.spuren(h,l)
            if sp is not None:sp=altere(biege(sp,h.saat,h.durchhang),h.saat);sp.fa[...,3]=.95;nr=np.concatenate([np.full(len(sp),-1),nr]);N=fuege([(sp,np.eye(4)),(N,np.eye(4))])
            f=auswahl(N,nr<(ruht if l==2 else fest))
        fahr.append(auswahl(N,nr<ruht))
        alles.append(N);st.append((roh,len(N),f))
    import fernhaus;fern=Netz(*(alt[f'{k}3'] for k in KEYS)) if alt is not None else fernhaus.bau(h,lambda N:altere(biege(N,h.saat,h.durchhang),h.saat,h.feuer));merk.update({f'{k}3':getattr(fern,k) for k in KEYS});alt is None and getattr(h,'fein',0) and np.savez(roh_,**merk);fern=leben.altern(fern,h,3)[0] if getattr(h,'fein',0) else fern;fx=[q[2] for q in st];sichern(n,fx,h.koll());K=[k for q in h.l if not q[0].startswith(BEW) for k in teilkoll(h,q)]
    fbx(f'{ZIEL}/Haeuser/{n}.fbx',n,[*fx,fern],K)
    for l,e in ((1,'-mitte'),(2,'-weit')):netzdatei(f'{ZIEL}/Haeuser/{n}{e}.netz.bytes',fahr[l])
    mp=f'{ARBEIT}/huelle-{n}.npy';m=np.load(mp) if alt is not None and os.path.exists(mp) else None;m=aussen(fahr[0],70,0.,-.65) if m is None or len(m)!=len(fahr[0]) else m;np.save(mp,m);netzdatei(f'{ZIEL}/Haeuser/{n}-huelle.netz.bytes',auswahl(fahr[0],m));netzdatei(f'{ZIEL}/Haeuser/{n}-innen.netz.bytes',auswahl(fahr[0],~m));print('HUELLE',n,int(m.sum()),'innen',int((~m).sum()),flush=True)
    netzdatei(f'{ZIEL}/Haeuser/{n}-fern.netz.bytes',fern);np.savez(f'{ARBEIT}/ganz-{n}.npz',**{f'{k}{i}':getattr(N,k) for i,N in enumerate((alles[0],alles[2],fern)) for k in('co','tri','no','uv','fa','mat')})
    co=alles[0].co;u=lambda p:[round(float(p[0]),3),round(float(p[2]),3),round(float(p[1]),3)];json.dump(dict(name=n,dreiecke=[len(q) for q in fx]+[len(fern)],hub=h.hub,grenzen=dict(min=u(fx[0].co.min(0)),max=u(fx[0].co.max(0))),koll=K,licht=[dict(ort=u(p),staerke=p[3]) for p in h.licht],fenster=[dict(ort=u(h.matrix(q)@Vector((0,0,.6))),dreh_y=round(-q[4]%360,1),breite=.9,hoehe=1.2,**(dict(licht=leben.LICHT[h.art[leben.ort(q)]],offen=q[0]=='fenster_offen') if getattr(h,'fein',0) else {})) for q in h.l if q[0] in('fenster','fenster_offen')],feuer=[u(M@Vector((0,-.42 if z<.8 else -.55,z+.05))) for M,z in h.feuer],
      tueren=[dict(teil=q[0],ort=u(q[1:4]),dreh_y=round(-q[4]%360,1),**({'gespiegelt':True} if q[5] else {})) for q in h.l if q[0].startswith(BEW)],bauplan=[dict(teil=q[0],ort=u(q[1:4]),dreh_y=round(-q[4]%360,1),**({'gespiegelt':True} if q[5] else {})) for q in h.l]),open(f'{ARBEIT}/haus-{n}.json','w'))
    print('HAUS',n,'Teile',len(h.l),'gebaut',[q[0] for q in st],'nah/mitte/weit/fern',[len(q) for q in alles]+[len(fern)],'Maß',(co.max(0)-co.min(0)).round(1).tolist(),round(time.time()-t0),'s',flush=True)
def teilkoll(h,q):
    M=h.matrix(q);r=[]
    for k in hol_teil(q[0])[1]:
        k=dict(k);k['mitte']=list(M@Vector(k['mitte']));k['dreh']+=q[4]
        if 'rampe' in k:k['lage']=[q[1],q[2],q[3],q[4]]
        r.append(k)
    return r
if __name__=='__main__':
    import teile;bpy.ops.wm.read_factory_settings(use_empty=True)
    for n in teile.wahl(HAEUSER):baue(n)
