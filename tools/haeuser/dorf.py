"""Dorfbauten aus dem Baukasten: Mühle, Kapelle, Bootshaus, Dorftor mit Mauer. blender -b -P dorf.py -- NAME ..."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import haeuser as H
from haeuser import *
import dorfteile
GR=-.6
@haus('muehle','Wassermühle: Bruchstein unten, Fachwerk oben, Schindeldach, Rad an der rechten Giebelseite, Zulauf auf Böcken')
def _(h):
    O_=(0,0);B,T=8,6;la='laden_offen_gruen'
    h.sockel2(O_,B,T);h.boden(O_,B,T,0,'boden_stein');h.ring(O_,B,T,0,'pfosten_stein');h.ring(O_,B,T,3,'pfosten_holz')
    h.wand(O_,B,T,0,'vorn',['stein_fenster','stein_tuer','stein_voll','stein_fenster'],la,'tuer_bohlen');h.wand(O_,B,T,0,'rechts',['stein_voll','stein_voll_b','stein_voll']);h.wand(O_,B,T,0,'hinten',['stein_voll_b','stein_fenster','stein_voll','stein_voll_b']);h.wand(O_,B,T,0,'links',['stein_voll','stein_fenster','stein_voll_b'],la)
    h.wand(O_,B,T,3,'vorn',['fachwerk_fenster','fachwerk_a','bohlen_tor','fachwerk_fenster'],la);h.wand(O_,B,T,3,'rechts',['fachwerk_mann','fachwerk_kreuz','fachwerk_b']);h.wand(O_,B,T,3,'hinten',['fachwerk_a','fachwerk_fenster','fachwerk_mann','fachwerk_b']);h.wand(O_,B,T,3,'links',['fachwerk_a','fachwerk_fenster','fachwerk_b'],la)
    h.boden(O_,B,T,3,'boden_dielen',((0,4),(2,4)));h.setze('boden_loch',0,4,3);h.setze('treppe',0,4,0)
    h.boden(O_,B,T,6,'boden_dielen');h.dach(O_,B,T,6,'schindel',gauben=(2,),hinten=(1,),giebel='bretter',gaube_reihe=1);h.setze('ladebaum',5,0,5.95)
    h.setze('mahlgang',6.92,3.0,0,-90);h.setze('muehlrad',8.72,3.0,.9,90)
    h.setze('gerinne_ende',8.72,3.12,2.98,90)
    for i in range(3):h.setze('gerinne',8.72,5.12+2*i,2.98,90)
    for x,y in((4,2),(4,4)):h.setze('pfosten_holz',x,y,0);h.setze('pfosten_holz',x,y,3)
    h.lampe(4.9,1.6,2.1,1.4);h.lampe(2.0,2.4,2.1,1.);h.lampe(3,2.4,5.0,.8)
    for x,y,d in((4.8,5.45,0),(5.3,5.3,60),(4.95,4.95,130),(5.9,5.45,20)):h.setze('sack',x,y,0,d)
    h.setze('sack',5.05,5.3,.45,40) if 0 else None;h.setze('tisch',1.6,1.4,0);h.setze('hocker',1.5,2.1,0);h.setze('standlaterne',1.2,1.3,.77);h.setze('korb_brot',2.0,1.4,.77);h.setze('besen',.18,2.35,0,90);h.setze('wandhaken',4.9,.18,1.65,180);h.setze('schuhe',4.6,.5,0,170);h.setze('eimer',3.5,3.1,0);h.setze('fass',7.3,.7,0)
    for x,y,d in((6.6,.9,0),(7.1,1.0,70),(6.85,1.35,130),(7.3,4.9,0),(6.8,5.3,50),(1.1,.8,10),(1.6,.75,80)):h.setze('sack',x,y,3,d)
    h.setze('kiste',4.6,5.3,3,5);h.setze('kiste',5.6,5.35,3,-4);h.setze('besen',7.87,3.4,3,-90);h.setze('seilrolle',5.0,2.6,3)
    h.setze('stufen_stein',2,0);h.an(O_,B,T,'vorn','laterne',3.75,2.05,.17);h.lampe(3.75,-.55,1.95,.35);h.setze('schild_aehre',2,-.18,2.95) if 0 else h.setze('schild_aehre',4,-.21,2.2)
    h.setze('sack',4.75,-.55,GR,20);h.setze('sack',5.25,-.5,GR,100);h.setze('karren',6.6,-1.5,GR,100);h.setze('holzstapel',-.18,4.9,GR,-90);h.setze('fass',.6,-.7,GR);h.setze('efeu',1.1,6.19,GR,180);h.setze('trog',-.8,1.2,GR,90);h.an(O_,B,T,'vorn','blumenkasten_weiss',7,4.02)
@haus('kapelle','Kapelle aus Bruchstein mit Spitzbogenfenstern, Schieferdach, Glockenstuhl auf dem First, Vorhalle')
def _(h):
    s=Werk('s');s.saat=h.saat;O_=(0,0);B,T=10,6;f='stein_spitzfenster'
    s.sockel(O_,B,T);s.boden(O_,B,T,0,'boden_stein');s.ring(O_,B,T,0,'pfosten_stein')
    s.wand(O_,B,T,0,'links',['stein_voll','stein_tuer','stein_voll_b'],None,'tuer_rot');s.wand(O_,B,T,0,'vorn',['stein_voll_b',f,f,f,'stein_voll']);s.wand(O_,B,T,0,'hinten',['stein_voll',f,f,f,'stein_voll_b']);s.wand(O_,B,T,0,'rechts',['stein_voll',f,'stein_voll_b'])
    s.dach(O_,B,T,3,'schiefer',giebel='stein');s.setze('dachreiter',2,3,3+3*STEIG);s.setze('glocke',2,3,3+3*STEIG+1.86)
    for x in(2,4,6,8):s.setze('dachbinder',x,0,3)
    for x in(2.3,3.5,4.7,5.9):
        for y in(1.45,4.55):s.setze('kirchenbank',x,y,0,-90)
    s.setze('altar',9.0,3,0,-90);s.setze('teppich',7.7,3,0);s.setze('teppich',5.55,3,0) ;s.setze('standlaterne',9.3,1.0,0);s.setze('standlaterne',9.3,5.0,0);s.lampe(8.4,3,1.6,1.3);s.lampe(9.2,1.0,.5,.4);s.lampe(9.2,5.0,.5,.4);s.lampe(3.,3,2.4,.9);s.setze('blumentopf',8.75,1.75,0);s.setze('blumentopf',8.75,4.25,0,60);s.setze('besen',.18,4.9,0,90)
    s.setze('vordach_feld',0,4,0,-90);s.setze('vordach_ende_l',0,4,0,-90);s.setze('vordach_ende_r',0,2,0,-90);s.setze('stuetze_rand',-2,4,0,-90);s.setze('stuetze_rand',-2,2,0,-90,True);s.setze('laube_boden',0,4,0,-90);s.setze('stufen_stein',-2,4,0,-90)
    h.rein(s,T,0,90)
    h.setze('bank',5.0,-.60,GR);h.setze('efeu',-.19,6.8,GR,-90);h.setze('efeu',6.19,3.2,GR,90);h.setze('blumentopf',1.5,-.6,GR);h.setze('blumentopf',4.35,-.62,GR,50);h.an((0,0),6,10,'vorn','laterne',1.9,2.05,.2) if 0 else None
@haus('bootshaus','Bootshaus auf Pfählen: offene Wasserseite, Liegeplatz innen, Netze, Steg; Wasser bei z=-1,0')
def _(h):
    s=Werk('s');O_=(0,0);B,T=8,6
    s.ring(O_,B,T,0,'pfosten_holz')
    for x in range(0,B+1,2):
        for y in(0,T):s.setze('pfahl',x,y,0)
    for x in(0,2,4,6):
        s.setze('pfahl_schwelle',x,0,0);s.setze('pfahl_schwelle',x+2,T,0,180)
    for y in(2,4):
        for x in(0,2,4,6,8):s.setze('pfahl',x,y,0)
    s.setze('pfahl_schwelle',8,0,0,90);s.setze('pfahl_schwelle',8,2,0,90);s.setze('pfahl_schwelle',8,4,0,90)
    for x in(2,4,6):s.setze('pfosten_holz',x,2,0) if 0 else None
    s.wand(O_,B,T,0,'vorn',['bohlen_voll','bohlen_fenster','bohlen_voll','bohlen_fenster'],'laden_offen_rot');s.wand(O_,B,T,0,'hinten',['bohlen_voll','bohlen_fenster','bohlen_voll','bohlen_voll']);s.wand(O_,B,T,0,'rechts',['bohlen_voll','bohlen_tor','bohlen_voll']);s.wand(O_,B,T,0,'links',['feld_offen','feld_offen','feld_offen'])
    for x in(0,2,4,6):s.setze('boden_dielen',x,0,0);s.setze('boden_dielen',x,4,0)
    s.setze('boden_dielen',6,2,0);s.dach(O_,B,T,3,'schindel',giebel='bretter');s.boden((4,0),4,T,3,'boden_dielen')
    for y in(2,4):s.setze('pfosten_holz',4,y,0) if 0 else None
    for x in(2,4,6):s.setze('dachbinder',x,0,3)
    s.setze('boot',2.95,3.0,-1.25,-90);s.setze('netzgestell',2.6,.62,0,180);s.setze('seilrolle',5.2,.8,0);s.setze('fass',7.3,5.3,0);s.setze('fass',6.6,5.35,0,50);s.setze('kiste',5.6,5.35,0,4);s.setze('tisch',6.3,.62,0) if 0 else s.setze('kiste',6.6,.62,0,-3);s.setze('werkzeugwand',4.6,5.86,1.4);s.setze('eimer',1.0,5.2,0);s.setze('sack',3.2,5.4,0);s.setze('wandhaken',7.87,1.0,1.65,-90);s.setze('schuhe',7.5,1.35,0,-80);s.setze('besen',7.87,4.75,0,-90);s.setze('leiter',3.72,1.55,0,90);s.lampe(6.8,3,2.2,1.2);s.lampe(2.0,.9,2.2,.7)
    h.rein(s,T,0,90)
    for x in(0,2,4):h.setze('steg_feld',x,-2,0) if x!=2 else None
    for k in range(3):h.setze('steg_feld',4,-4-2*k,0)
    h.setze('steg_feld',2,-8,0)
    for x,y in((4.1,-8.1),(6.0,-5.9),(2.1,-6.1),(.1,-1.9)):h.setze('poller',x,y,0)
    h.setze('fass',5.4,-.8,0);h.setze('kiste',4.6,-2.6,0,12);h.setze('seilrolle',5.4,-4.4,0,40);h.setze('eimer',.9,-.8,0);h.setze('boot',6.95,-6.3,-1.25,8);h.setze('laterne',4,-.15,2.05);h.lampe(4,-.5,1.95,.5)
    for x in(0,2,4):h.setze('stufen_stein',x,8,0,180) if x==4 else None
@haus('dorftor','Torhaus mit 4 m breiter Durchfahrt, zwei Steinkammern, Wachstube oben, anschließender Dorfmauer mit Wehrgang')
def _(h):
    O_=(0,0);B,T=8,4;la='laden_offen_rot'
    for x in(0,6):
        A_=(x,0);h.sockel2(A_,2,T);h.boden(A_,2,T,0,'boden_stein');h.ring(A_,2,T,0,'pfosten_stein')
        h.wand(A_,2,T,0,'vorn',['stein_voll']);h.wand(A_,2,T,0,'hinten',['stein_tuer' if x==6 else 'stein_fenster']);h.wand(A_,2,T,0,'links',['stein_voll','stein_voll_b']);h.wand(A_,2,T,0,'rechts',['stein_voll_b','stein_voll'] if x else ['stein_tuer','stein_voll'])
    h.setze('torbogen',2,0,0);h.setze('torbogen',2,4,0)
    h.setze('tor_gross',2.27,-.0,-.55,-82);h.setze('tor_gross',5.73,-.0,-.55,82,True)
    h.ring(O_,B,T,3,'pfosten_holz');h.wand(O_,B,T,3,'vorn',['fachwerk_fenster','fachwerk_mann','fachwerk_kreuz','fachwerk_fenster'],la);h.wand(O_,B,T,3,'hinten',['fachwerk_b','fachwerk_fenster','fachwerk_fenster','fachwerk_a'],la);h.wand(O_,B,T,3,'links',['fachwerk_a','fachwerk_fenster']);h.wand(O_,B,T,3,'rechts',['fachwerk_fenster','fachwerk_b'])
    h.boden(O_,B,T,3,'boden_dielen',((6,0),(6,2)));h.setze('boden_loch',8,0,3,90);h.setze('treppe',8,0,0,90);h.boden(O_,B,T,6,'boden_dielen');h.dach(O_,B,T,6,'schindel',gauben=(1,2),giebel='fachwerk')
    [h.setze('pflaster',x,y,GR) for x in(2,4) for y in(-2,0,2,4)];h.setze('stufen_stein',2,0,0,90);h.setze('stufen_stein',8,4,0,180)
    h.setze('tisch',2.6,1.0,3);h.setze('bank',2.6,1.72,3);h.setze('hocker',2.2,.45,3) if 0 else None;h.setze('kerze',2.9,1.0,3.77);h.setze('geschirr',2.3,1.0,3.77);h.lampe(2.9,1.0,4.4,1.);h.setze('bett',.85,2.7,3);h.setze('truhe',2.3,3.5,3);h.setze('teppich',4.4,2.4,3,90);h.setze('schuhe',1.75,3.2,3,90);h.setze('wandhaken',4.9,.13,4.65,180);h.setze('fell',1.7,2.0,3,90);h.setze('besen',.13,1.0,3,90);h.lampe(1.0,2,2.2,.8);h.lampe(7,3.4,2.2,.6);h.setze('fass',.6,.6,0);h.setze('kiste',1.0,3.3,0,85)
    h.setze('schild_anker',2,-.2,3.0) if 0 else None;h.setze('laterne',2,-.23,2.1);h.setze('laterne',6,-.23,2.1);h.lampe(2,-.6,2.0,.4);h.lampe(6,-.6,2.0,.4);h.setze('fass',6.9,-.65,GR);h.setze('kiste',1.0,-.7,GR,6)
    for s,x0 in((-1,0),(1,8)): # Mauer schließt an die Turmmitte an
        for i in range(3):
            x=x0+s*(.12+2*i)-(2 if s<0 else 0);h.setze('mauer_feld' if not(s>0 and i==2) else 'mauer_bruch',x,2,GR);(i<2) and h.setze('wehrgang',x,2,GR)
        h.setze('mauer_pfeiler',x0+s*(.12+4),2,GR);(s<0) and h.setze('mauer_pfeiler',x0+s*6.12,2,GR)
    h.setze('wehrgang_treppe',-6.12,2,GR);h.setze('wehrgang_treppe',14.12,2,GR,0,True);h.setze('efeu',-2.2,1.72,GR);h.setze('efeu',11.4,1.72,GR);h.setze('holzstapel',13.0,2.9,GR,180) if 0 else None;h.setze('karren',10.4,-.6,GR,70)
KAM3={'muehle':dict(a=[((17.5,-9.5,1.7),(6.2,2,3.6),27),((-5,-13,1.7),(4.4,1.5,3.9),28),((19,11,3.0),(8.5,3.5,2.6),30)],i=[((1.0,.6,2.2),(6.6,3.6,1.5),17),((.6,.7,5.3),(6.,3.,4.),17)]),
 'kapelle':dict(a=[((-6.5,-12.5,1.7),(3.2,3,4.3),25),((15.5,-9,1.7),(3.5,4.5,4.2),26)],i=[((3.0,.55,2.1),(3.0,9.,1.7),17),((1.0,8.9,2.2),(3.8,1.0,2.6),17)]),
 'bootshaus':dict(a=[((-7.5,-13,1.9),(3.6,-1,1.7),26),((16.5,-10.5,2.2),(3.8,-.5,1.6),27)],i=[((4.9,7.2,2.2),(2.2,1.0,.3),17)]),
 'dorftor':dict(a=[((-5.5,-13.5,1.7),(3.6,1.5,3.4),25),((16.5,-11,1.7),(5,1.5,3.1),26),((-6,12.5,2.2),(1.5,2,2.4),26)],i=[((7.4,.6,5.3),(1.2,3.,3.9),17)])}
if __name__=='__main__':
    import teile;bpy.ops.wm.read_factory_settings(use_empty=True)
    for n in teile.wahl({k:v for k,v in HAEUSER.items() if k in KAM3}):H.baue(n)
    for n in H.DREH: # bewegte Teile zusätzlich einzeln als Netz
        for N,e in zip(hol_teil(n)[0],('nah','mitte','weit')):netzdatei(f'{ZIEL}/Haeuser/{n}-{e}.netz.bytes',N)
