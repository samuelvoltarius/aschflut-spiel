"""Übersicht der Kleinteile und Möbel. blender -b -P tafel2.py -- moebel|klein ZIEL.jpg"""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *;from bild import *
bpy.ops.wm.read_factory_settings(use_empty=True);wer,ziel=sys.argv[-2:]
SAETZE=dict(markt=[['stand_gemuese','stand_fisch'],['stand_toepfer','stand_leer']],dorf=[['mauer_feld','mauer_bruch','mauer_pfeiler','palisade','tor_gross'],['stein_spitzfenster','giebel_stein_6','dachreiter','glocke'],['muehlrad','mahlgang','altar','kirchenbank'],['boot','netzgestell','steg_feld','torbogen','gerinne_ende']])
R=[q.split(',') for q in wer.split('/')] if ',' in wer or '/' in wer else SAETZE[wer] if wer in SAETZE else [['bett','tisch','bank','hocker'],['truhe','regal','herd']] if wer=='moebel' else [['fass','fass_liegend','kiste','sack','korb_brot','eimer','hackklotz','holzstapel'],['blumenkasten_rot','blumentopf','schild_kessel','schild_amboss','schild_anker','schild_aehre','laterne','standlaterne','kerze','geschirr'],['amboss','blasebalg','esse','werkzeugwand','schleifstein','trog'],['karren','theke','seilrolle','poller','kraeuter','heuhaufen','heugabel','efeu'],['teppich','fell','laeufer','wandhaken','vorrat','besen','holzkorb','schuhe']] if wer!='leben' else [['wandhaken','vorrat','besen','holzkorb','schuhe'],['teppich','fell','laeufer']]
z=0;B=0
for r in R:
    x=0;hh=0
    for n in r:
        N=hol_teil(n)[0][0];w=-62 if 'schild' in n else 28 if n not in('blumenkasten_rot','werkzeugwand','kraeuter','efeu','wandhaken','vorrat') else 14;q=fuege([(N,Matrix.Rotation(math.radians(52 if n in('teppich','fell','laeufer') else 14),4,'X')@Matrix.Rotation(math.radians(w),4,'Z'))]);lo,hi=q.co.min(0),q.co.max(0);q.co=q.co+np.array([x-lo[0],-hi[1],z-hi[2]],np.float32);objekt(q,n);x+=hi[0]-lo[0]+.25;hh=max(hh,hi[2]-lo[2])
    B=max(B,x);z-=hh+.25
szene(grasn=0,sonne=(-40,34),z0=z-60,glut=1.5);bpy.data.objects.remove(bpy.data.objects['Boden']);s=bpy.data.worlds['H'].node_tree;b=s.nodes['Background'];s.links.remove(b.inputs[0].links[0]);b.inputs[0].default_value=(.42,.40,.37,1);b.inputs[1].default_value=.55
h=max(-z*1.02,B*2/3*1.02);bild(ziel,(B/2,-30,z/2),(B/2,0,z/2),36/h*30/1.5*1.0,(1500,1000),32)
