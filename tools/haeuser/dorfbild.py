"""Bilder des Dorfgeräts. blender -b -P dorfbild.py -- tag|abend|nah-tag|nah-abend|reihe ZIEL.jpg   STUFE=1|2 zeigt die anderen Stufen."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bild import *
import bild
AUS=os.environ.get('DORFZIEL',Z+'/Unity-hdrp/Modelle/dorfgeraet');MAT.append('dorfgeraet');wer,ziel=sys.argv[-2:];ST=int(os.environ.get('STUFE','0'));GUETE=float(os.environ.get('GUETE','1'))
bpy.ops.wm.read_factory_settings(use_empty=True);tag='tag' in wer
szene(grasn=0,z0=0,sonne=(-52,38) if tag else (-58,11));nachstoff=bpy.data.materials.get('dorfgeraet')
for m in[bpy.data.materials['dorfgeraet']]:
    nt=m.node_tree;q=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');e=bildtex(nt,AUS+'/Texturen/dorfgeraet_e.jpg');nt.links.new(e.outputs[0],q.inputs['Emission Color']);q.inputs['Emission Strength'].default_value=2.4 if tag else 1.1
if tag:
    l=bpy.data.lights['Sonne'];l.color=(1,.93,.82);l.energy=4.2;bpy.data.worlds['H'].node_tree.nodes['Background'].inputs[1].default_value=.10
B=bpy.data.objects['Boden'].data;B.materials[0]=stoff('kopf' if 0 else 'erde',basis=BODEN,uvmass=1.6)
def her(n,x,y,w,z=0.):N=laden('dg-'+n)[0][ST];a=math.radians(w);h=min(boden(x+dx,y+dy,0) for dx in(-.2,.2) for dy in(-.2,.2)) if not z else z;W=Matrix.Translation((x,y,h-.004))@Matrix.Rotation(a,4,'Z');L=[(N,W)]+([(q[0][ST],W@Matrix(q[2]['lage'])) for q in(laden(f'dg-scheit_{k}') for k in(1,2,3,4))] if n=='feuerschale' else []);objekt(fuege(L),n)
if wer.startswith('reihe'):
    for i,n in enumerate(('fass','wasserfass','kiste_gross','kiste_klein','korb','sack','feuerschale')):her(n,(i-3)*.95,0,(20,0,24,-28,15,-160,10)[i])
    K_=((0,-6.4,1.7),(0,0,.36),36)
elif wer.startswith('stapel'): # Vespers Ablagen wie in Schmiedewacht.Werk.cs
    z=boden(0,0,0);her('kiste_gross',0,0,178);her('kiste_gross',0,0,5,z+.456);her('kiste_klein',.8,-.06,-19);her('fass',-1.25,.25,30);her('fass_alt',1.75,.45,67)
    K_=((-.5,-3.5,1.45),(.12,0,.45),34)
else:
    d=np.load(f'{ARBEIT}/ganz-schmiede.npz');H=Netz(*(d[f+'0'] for f in('co','tri','no','uv','fa','mat')));print('BILD Schmiede',H.co.min(0),H.co.max(0));objekt(fuege([(H,Matrix.Translation((-5.2,1.75,-.02)))]),'schmiede')
    her('fass_alt',-1.05,.42,10);her('fass',-1.62,.08,140);her('wasserfass',-.36,.62,-35);her('kiste_gross',.62,.60,-9);g=boden(.62,.60,0);her('kiste_klein',.58,.62,14,g+.456);her('sack',1.32,.42,-120);her('sack',1.62,.78,40);her('korb',.12,-.22,25);her('kiste_klein',-.98,-.52,-24);her('feuerschale',1.30,-.52,12)
    if 'tasche' in wer:her('loeschbottich',-1.62,-.62,30);her('hackklotz',-2.35,-1.0,-6);her('jaegertasche',-2.35,-1.0,-6)
    K_=((-1.85,-3.05,1.28),(-2.33,-.92,.63),42) if wer.startswith('tasche') else((-1.6,-10.9,1.65),(-2.0,-.6,.9),26) if wer.startswith('fern') else((-.75,-5.8,1.62),(.0,.2,.42),38) if 'nah' not in wer else((-1.45,-1.62,1.52),(-.62,.36,.40),31) if wer.startswith('nah1') else((1.05,-1.72,1.12),(1.26,-.52,.47),34) if wer.startswith('nah3') else((.42,-1.42,.66),(1.24,-.55,.47),40) if wer.startswith('nah4') else((.45,-2.05,1.30),(1.15,-.05,.46),34)
if not tag:lampe((1.30,-.52,boden(1.3,-.52,0)+.92),22,(1,.50,.18),.12)
bild.bild(ziel,*K_,(int(1500*GUETE),int(940*GUETE)),int(56*max(.4,GUETE)),hell=.35 if tag else .75)
