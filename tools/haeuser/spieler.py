"""Spielerhaus in drei Ausbaustufen auf demselben Bauplatz: die Hütte bleibt stehen, daneben wächst der Hof.
blender -b -P spieler.py -- [Namen] [--teil i/n]. Ursprung = vordere linke Ecke der Hütte in allen Stufen."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import haeuser as H
from haeuser import *
AB=((4,0),(4,2),(4,4));M_=(4,-2);GR=-.6
def huette(h,stufe):
    O_=(0,0);B=T=4;o=AB if stufe>1 else ();se=('vorn','hinten','links') if stufe>1 else('vorn','rechts','hinten','links');w='bohlen' if stufe<3 else 'stein';v='bohlen_voll' if stufe<3 else 'stein_voll';kn='pfosten_holz' if stufe<3 else 'pfosten_stein'
    h.sockel2(O_,B,T,0,o,se);h.boden(O_,B,T,0,('boden_lehm','boden_dielen','boden_stein')[stufe-1]);h.ring(O_,B,T,0,kn,o)
    h.wand(O_,B,T,0,'vorn',[w+'_fenster',w+'_tuer'],None if stufe==1 else 'laden_offen_gruen');h.wand(O_,B,T,0,'hinten',[w+'_fenster' if stufe>1 else v,v]);h.wand(O_,B,T,0,'links',[v,w+'_fenster'],None if stufe==1 else 'laden_offen_gruen')
    if stufe==1:h.wand(O_,B,T,0,'rechts',[v,v])
    h.dach(O_,B,T,3,('stroh','stroh','schindel')[stufe-1],gauben=(0,) if stufe==3 else (),giebel='bretter',enden=(1,0 if stufe>1 else 1));h.setze('stufen_stein',2,0)
    if stufe>1:h.boden(O_,B,T,3,'boden_dielen')
def leben(h):h.setze('hackklotz',-1.3,-1.0,GR,20);h.setze('eimer',1.75,-.6,GR,30)
@haus('spielerhaus_1','Stufe 1: Hütte aus Bohlen, Lehmboden, Strohdach')
def _(h):
    huette(h,1);leben(h);h.setze('bett',3.2,2.65,0);h.setze('truhe',.55,2.9,0,90);h.setze('tisch',1.55,3.3,0) if 0 else h.setze('hocker',2.2,2.9,0);h.setze('kiste',1.5,3.5,0,4);h.setze('standlaterne',1.5,3.5,.55);h.lampe(1.5,3.4,.9,1.3);h.setze('sack',.6,.6,0);h.setze('korb_brot',.65,1.6,0,40);h.setze('kraeuter',1.4,.18,2.5,180);h.setze('fell',2.3,2.2,0,80);h.setze('schuhe',2.45,1.75,0,95);h.setze('besen',.13,2.25,0,90);h.setze('wandhaken',2.2,3.87,1.65);h.setze('vorrat',.75,3.87,1.95)
    h.setze('holzstapel',-.18,2.9,GR,-90);h.setze('fass',.55,-.62,GR);h.setze('trog',5.6,1.4,GR,80)
def hof(h,stufe):
    B,T=6,8;zwei=stufe==3;u='stein' if zwei else 'fachwerk';V=['stein_voll','stein_voll_b']*2 if zwei else ['fachwerk_a','fachwerk_mann','fachwerk_b','fachwerk_kreuz'];la='laden_offen_gruen';z1=6 if zwei else 3
    h.sockel2(M_,B,T);h.boden(M_,B,T,0,'boden_dielen');h.ring(M_,B,T,0,'pfosten_stein' if zwei else 'pfosten_holz')
    h.wand(M_,B,T,0,'vorn',[u+'_fenster',u+'_tuer',u+'_fenster'],la,'tuer_rot' if zwei else 'tuer_bohlen');h.wand(M_,B,T,0,'rechts',[V[0],u+'_fenster',u+'_fenster',V[1]],la);h.wand(M_,B,T,0,'hinten',[V[2],u+'_fenster',V[3]],la);h.wand(M_,B,T,0,'links',[V[0],V[1],u+'_tuer',u+'_fenster' if not zwei else V[0]])
    if zwei:
        f='fachwerk_';h.ring(M_,B,T,3,'pfosten_holz');h.wand(M_,B,T,3,'vorn',[f+'fenster',f+'kreuz',f+'fenster'],la);h.wand(M_,B,T,3,'rechts',[f+'mann',f+'fenster',f+'fenster',f+'mann'],la);h.wand(M_,B,T,3,'hinten',[f+'a',f+'fenster',f+'b']);h.wand(M_,B,T,3,'links',[f+'fenster',f+'mann',f+'mann',f+'fenster'])
    ox,oy=M_
    for z in((3,6) if zwei else (3,)):
        if z==3:h.boden(M_,B,T,z,'boden_dielen',((0,4),(2,4)));h.setze('boden_loch',ox+4,4,z,180);h.setze('treppe',ox+4,4,z-3,180)
        else:h.boden(M_,B,T,z,'boden_dielen')
    h.dach(M_,B,T,z1,'schiefer' if zwei else 'schindel',gauben=(0,2) if zwei else (1,),hinten=() ,giebel='fachwerk',laden_=la if zwei else None,gaube_reihe=1)
    # Kamin an der rechten Giebelwand
    kx=ox+B-.67;h.kamin(kx,2,z1//3+1,0,2);h.setze('herd',kx-.46,2,0,-90);h.lampe(kx-1.0,2,.9,1.6)
    for y in(2,):h.setze('pfosten_holz',ox+2,y,0);(zwei and h.setze('pfosten_holz',ox+2,y,3))
    h.setze('tisch',6.6,.4,0,0);h.setze('bank',6.6,-.32,0);h.setze('bank',6.6,1.12,0);h.setze('geschirr',6.3,.4,.77);h.setze('kerze',6.95,.45,.77);h.lampe(6.95,.45,1.35);h.setze('regal',5.6,5.66 if not zwei else 5.6,0);h.setze('truhe',4.5,5.0,0,90);h.setze('kraeuter',4.95,5.84 if not zwei else 5.80,2.5);h.setze('korb_brot',5.9,.5,.77);w=.18 if zwei else .13;h.setze('teppich',6.6,.4,0);h.setze('laeufer',6.75,.4,.77);h.setze('fell',7.55,2.05,0,-86);h.setze('holzkorb',9.35,3.45,0,20);h.setze('wandhaken',10-w,-1.15,1.65,-90);h.setze('besen',10-w,-.25,0,-90);h.setze('schuhe',9.55,-1.1,0,-80);h.setze('vorrat',9.1,6-w,1.95);h.setze('teppich',6.3,.2 if zwei else 1.7,3,0 if zwei else 90);h.setze('schuhe',8.1 if zwei else 6.5,-.4 if zwei else .6,3,80)
    # Schlafboden oder Obergeschoss
    if zwei:
        for x in(4,6,8):h.setze(('fachwerk_a','fachwerk_tuer','fachwerk_b')[(x-4)//2],x,2,3)
        h.setze('pfosten_holz',8,2,3);h.setze('tuer_bohlen',6.49,2,3)
    h.setze('bett',8.9 if zwei else 7.3,-.55 if zwei else .9,3,180);h.setze('truhe',5.2 if zwei else 5.2,-1.4 if zwei else .7,3,180);h.setze('standlaterne',5.2 if zwei else 5.2,-1.4 if zwei else .7,3.66);h.lampe(5.2,-1.1 if zwei else 1.0,4.1,1.0)
@haus('spielerhaus_2','Stufe 2: Fachwerkhaus mit Kamin und Schlafboden neben der alten Hütte')
def _(h):
    huette(h,2);hof(h,2);leben(h);h.setze('stufen_stein',6,-2);h.setze('sack',.6,.6,0);h.setze('sack',1.05,.55,0,80);h.setze('kiste',3.2,3.5,0,4);h.setze('fass',.6,3.4,0);h.setze('fass',1.4,3.45,0,60);h.setze('regal',.35,1.9,0,90) if 0 else h.setze('tisch',2.2,2.2,0);h.setze('standlaterne',2.2,2.2,.77);h.lampe(2.2,2.2,1.2,.9)
    h.setze('holzstapel',-.18,2.9,GR,-90);h.setze('fass',.55,-.62,GR);h.an(M_,6,8,'vorn','laterne',3.75,1.95);h.lampe(7.75,-2.5,1.85,.35);h.an(M_,6,8,'vorn','blumenkasten_rot',5,1.02);h.setze('bank',9.1,-2.6,GR);h.setze('trog',11.0,3.6,GR,90)
@haus('spielerhaus_3','Stufe 3: zweigeschossiger Hof, unten Bruchstein, Schieferdach, Laube, Hütte als Steinküche')
def _(h):
    huette(h,3);hof(h,3);leben(h)
    for x in(6,8):h.setze('laube_boden',x,-2);h.setze('vordach_feld',x,-2)
    h.setze('vordach_ende_l',6,-2);h.setze('vordach_ende_r',10,-2);h.setze('stuetze_rand',6,-4);h.setze('stuetze',8,-4);h.setze('stuetze_rand',10,-4,0,0,True);h.setze('stufen_stein',6,-4);h.setze('gelaender',8,-4);h.setze('gelaender_seite',6,-4,0,90);h.setze('gelaender_seite',10,-4,0,90);h.setze('bank',9.1,-2.55,0)
    h.setze('tisch',2.2,2.2,0);h.setze('geschirr',2.4,2.2,.77);h.setze('standlaterne',1.8,2.2,.77);h.lampe(1.8,2.2,1.2,.9);h.setze('regal',.95,3.60,0);h.setze('fass',3.4,3.4,0);h.setze('fass',2.6,3.45,0,60);h.setze('sack',.6,.65,0)
    h.setze('holzstapel',10.24,2.9+.2,GR,90);h.setze('fass',.55,-.62,GR);h.an(M_,6,8,'vorn','laterne',3.75,2.05,.17);h.lampe(7.75,-2.55,1.95,.35);h.an((0,0),4,4,'vorn','blumenkasten_weiss',1,1.02,.2);h.setze('blumentopf',5.6,-4.3+2.0-.5,GR);h.setze('efeu',-.19,1.0,GR,-90)
    for x in(1,5):h.an(M_,6,8,'vorn','blumenkasten_rot',x,4.02)
    h.setze('schild_aehre',10,-2.13,3.2) if 0 else None;h.setze('trog',11.6,.2,GR,90)
KAM2={'spielerhaus_1':dict(a=[((-3.4,-7.5,1.7),(2.1,1,2.1),29),((9,-6,1.7),(2.4,1,2.),29)],i=[((.45,.5,2.3),(3.,3.2,1.1),17)]),
 'spielerhaus_2':dict(a=[((-3.5,-12,1.7),(5.2,.5,3.1),29),((17.5,-9.5,1.7),(6.,1,3.),29)],i=[((4.6,-1.4,2.25),(9.2,3.2,1.3),17),((9.2,.4,5.3),(4.6,2.6,4.0),16)]),
 'spielerhaus_3':dict(a=[((-4.5,-14.5,1.7),(5.2,.5,4.3),29),((19.5,-11.5,1.7),(6.,1,4.1),29)],i=[((4.7,-1.3,2.25),(9.2,3.2,1.3),17)])}
if __name__=='__main__':
    import teile;bpy.ops.wm.read_factory_settings(use_empty=True)
    for n in teile.wahl({k:v for k,v in HAEUSER.items() if k.startswith('spieler')}):H.baue(n)
