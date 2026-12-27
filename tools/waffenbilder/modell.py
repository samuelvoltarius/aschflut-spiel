"""Taschenbilder der Klassenwaffen aus den fertigen Modellen, je Klasse und Stufe eines. Freigestellt, 512 px roh (Stangen 1024); Zuschnitt macht waffenbild_schnitt.py.
blender -b -t 6 --factory-startup --python Modelle/klassen/waffenbild.py -- ZIELORDNER [KLASSE...]"""
import sys,os
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from klassenbild import *
# je Waffe: Ding, Drehung in der Bildebene, Gier um die eigene Achse, Größe, Mitte
WAFFE=dict(
 glockenhueter=(('hammer',-45,20,1.25,(0,0,0)),('glocke',180,25,.62,(.16,-.20,.26))),
 wildhueter=(('speer',-45,0,1.25,(0,0,0)),),
 flutrufer=(('stab',-45,0,1.25,(0,0,0)),),
 schattenklinge=(('dolch',-40,0,1.05,(0,0,0)),('dolch',40,180,1.05,(0,0,.10))),
 spielmann=(('klinge',-45,0,1.2,(0,0,0)),('laute',25,0,1.02,(0,0,.18))))
if __name__=='__main__':
    ziel,*kl=sys.argv[sys.argv.index('--')+1:]
    quelle=ding.ZIEL
    for k in kl or WAFFE:
        for st in(1,2,3):
            bpy.ops.wm.read_factory_settings(use_empty=True);ding.ZIEL=quelle
            for n,*lage in WAFFE[k]:setze(f'{k}-{n}-{st}',*lage)
            stange=len(WAFFE[k])==1 # nur der Kopf wird gebraucht: doppelt so fein, nur die obere linke Ecke
            r=bpy.context.scene.render;r.use_border=stange;r.border_min_x,r.border_max_x,r.border_min_y,r.border_max_y=0,.55,.45,1
            ding.ZIEL=ziel;bpy.context.view_layer.update()
            ding.taschenbild('',[o for o in bpy.data.objects if o.type=='MESH'],(0,1,0),0,groesse=1024 if stange else 512,name=f'waffe_{k}_{st}',fuell=1.03);print('FERTIG',k,st)
