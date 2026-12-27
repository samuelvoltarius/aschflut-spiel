"""Stellt Dinge her: blender --background --factory-startup --python Modelle/herstellen.py -- [--nur-bild|--vorschau] kennung ...
Schreibt Resources/Dinge/KENNUNG: netz.bytes (alle Stufen), farbe/relief/werk.png je Texturstufe, bild.png."""
import sys,os,time
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from ding import *
import kleinteile,hafenhaus
kleinteile.KLEIN.update(hafenhaus.HAEUSER)
try:import wohnhaus
except ImportError:wohnhaus=None
arg=sys.argv[sys.argv.index('--')+1:];vorschau='--vorschau' in arg;arg=[a for a in arg if a[0]!='-']
for name in arg:
    t=time.time();bpy.ops.wm.read_factory_settings(use_empty=True)
    if name in kleinteile.KLEIN:
        o,gr,ziele,blick,rolle=kleinteile.KLEIN[name]()
        roh=len(o.data.polygons);n0=ziele[0]
        if roh>n0*1.15:p=stufe(o,'s0',n0);bpy.data.objects.remove(o);o=p
        abwickeln(o);backe(o,None,gr//4 if vorschau else gr,name)
        st=[o]+[stufe(o,f's{i}',z) for i,z in enumerate(ziele[1:],1)]
        schreibe(name,[[('Körper',q,'')] for q in st],dict(name=name,art='klein',texturen=['']))
        m=fertigstoff(name);o.data.materials.clear();o.data.materials.append(m);o.data.polygons.foreach_set('material_index',[0]*len(o.data.polygons))
        taschenbild(name,[o],blick,rolle)
    else:wohnhaus.herstellen(name,vorschau)
    print('FERTIG',name,round(time.time()-t),'s',flush=True)
import metadaten;metadaten.schreiben()
