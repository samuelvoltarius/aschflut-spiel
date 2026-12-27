import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *;from bild import *
bpy.ops.wm.read_factory_settings(use_empty=True)
art,gi,w=(sys.argv[sys.argv.index('--')+1:]+['schindel','fachwerk','a'])[:3];wer=sys.argv[-1]
h=Haus('probe');B,T=8,6
h.sockel((0,0),B,T);h.boden((0,0),B,T,0,'boden_dielen');h.knoten((0,0),B,T,0,'pfosten_stein' if art=='schiefer' else 'pfosten_holz')
W={'schindel':'fachwerk','schiefer':'stein','stroh':'bohlen'}[art];f=W+'_fenster';v={'fachwerk':['fachwerk_a','fachwerk_b','fachwerk_mann','fachwerk_kreuz'],'stein':['stein_voll','stein_voll_b']*2,'bohlen':['bohlen_voll']*4}[W]
h.wand((0,0),B,T,0,'vorn',[v[0],f,W+'_tuer',v[1]],'laden_offen_gruen');h.wand((0,0),B,T,0,'rechts',[v[3],f,v[2]]);h.wand((0,0),B,T,0,'hinten',[v[0],f,v[2],v[1]]);h.wand((0,0),B,T,0,'links',[v[0],f,v[1]],'laden_offen_rot')
h.dach((0,0),B,T,3,art,gauben=(2,),giebel=gi);h.setze('stufen_stein',4,0);h.setze('schornstein_kopf',2,4,4.9)
for x in(0,2,4):h.setze('boden_dielen',x,0,3);h.setze('boden_dielen',x,2,3)
N=h.netz(0);print('HAUS Dreiecke',[len(h.netz(i)) for i in range(3)]);N=verdeckung(N,10,2.2,-.6);objekt(N,'Haus')
szene(lambda x,y:-.8<x<8.8 and -.9<y<6.8 or 3.8<x<6.4 and y<0,grasn=4000)
A=Z+'/Pruefung/haeuser-arbeit/'
if wer in('aussen','alle') or wer==w:bild(A+f'probe-{art}.jpg',(-4.5,-9.5,1.5),(4.2,1.5,2.5),30,(1000,640),28)
if wer=='nah':bild(A+f'probe-{art}-nah.jpg',(3.4,-3.6,1.2),(3.2,1.,2.1),24,(1000,640),28)
if wer=='innen':lampe((4,3,2.3),60);bild(A+f'probe-{art}-innen.jpg',(7.5,5.4,1.6),(2.5,1.5,1.3),18,(1000,640),36,hell=1.2)
