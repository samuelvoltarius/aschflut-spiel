"""Übersicht der Teile als Bild."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *;from bild import *
bpy.ops.wm.read_factory_settings(use_empty=True)
R=[['sockel_knoten','sockel_feld','pfosten_holz','fachwerk_a','fachwerk_mann','fachwerk_kreuz','fachwerk_fenster','fachwerk_tuer','fachwerk_halb','laden_offen_gruen'],['pfosten_stein','stein_voll','stein_fenster','stein_tuer','stein_halb','bohlen_voll','bohlen_fenster','bohlen_tuer','bohlen_tor','laden_zu_rot'],['dach_schindel_feld_a','dach_schindel_gaube','dach_schiefer_feld_a','dach_schiefer_gaube','dach_stroh_feld_a','dach_stroh_gaube','dach_schindel_traufe','dach_stroh_traufe','dach_schindel_ortgang_l','dach_stroh_first'],['giebel_fachwerk_6','giebel_bretter_6','vordach_feld','stuetze','gelaender','treppe','boden_dielen','boden_stein'],['tuer_bohlen','tuer_rot','tor_fluegel','fenster','laube_boden','stufen_stein','schornstein_schaft','schornstein_kopf','boden_loch']]
z=0
for r in R:
    x=0;hh=0
    for n in r:
        N=hol_teil(n)[0][0];lo,hi=N.co.min(0),N.co.max(0);flach=hi[2]-lo[2]<.4 and hi[1]-lo[1]>1.2;M=Matrix.Rotation(math.radians(62),4,'X') if flach else Matrix.Rotation(math.radians(20),4,'Z');q=fuege([(N,M)]);lo,hi=q.co.min(0),q.co.max(0);q.co=q.co+np.array([x-lo[0],-hi[1],z-hi[2]],np.float32);objekt(q,n);x+=hi[0]-lo[0]+.45;hh=max(hh,hi[2]-lo[2])
    z-=hh+.5
szene(grasn=0,sonne=(-40,30),z0=z-60,glut=.6)
bpy.data.objects.remove(bpy.data.objects['Boden']);s=bpy.data.worlds['H'].node_tree;b=s.nodes['Background'];s.links.remove(b.inputs[0].links[0]);b.inputs[0].default_value=(.42,.40,.37,1);b.inputs[1].default_value=.55
bild(sys.argv[-1],(13.6,-36,z/2),(13.6,0,z/2),41,(1800,1200),40)
