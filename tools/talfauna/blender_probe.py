from pathlib import Path
import bpy,struct
import numpy as np
REIHE=('Kolkrabe','Feldhase','Hochlandfalter')
ORT=Path(__file__).resolve().parent
szene=bpy.context.scene
assert szene.frame_end==540 and szene.render.fps==30
for o in bpy.data.objects:
    if ' · Fern' in o.name:o.hide_set(False)
with open(ORT/'vergleich.bin','wb') as datei:
    for frame in (1,43,66,69,74,79,85,91,97,104,121,138,169,174,177,181,190,195,280,431,467,539):
        szene.frame_set(frame)
        graph=bpy.context.evaluated_depsgraph_get()
        for i,k in enumerate(REIHE):
            for fern in range(1 if i==2 else 2):
                objekt=bpy.data.objects[k+(' · Fern' if fern else ' · Nah')]
                o=objekt.evaluated_get(graph)
                me=o.to_mesh()
                p=np.empty(len(me.vertices)*3,dtype='f4')
                me.vertices.foreach_get('co',p)
                datei.write(struct.pack('<4i',i,fern,frame,len(me.vertices)))
                datei.write(p.tobytes());o.to_mesh_clear()
szene.frame_set(1)
szene.render.filepath=str(ORT/'Atelier.png')
bpy.ops.render.render(write_still=True)
