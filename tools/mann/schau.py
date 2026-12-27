# Graue Ansicht der gerechneten Stoffe: blender -b -P schau.py -- KLEID-stoff.npz HALTUNG.npz ZIEL
import bpy,sys,numpy as np,math
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:];d=np.load(a[0]);h=np.load(a[1]);bpy.ops.wm.read_factory_settings(use_empty=True);S=bpy.context.scene
F=dict(hemd=(.75,.72,.64),hose=(.32,.25,.18),weste=(.22,.25,.2),guertel=(.2,.1,.05))
def netz(n,p,f,c):
    m=bpy.data.meshes.new(n);m.from_pydata(p.tolist(),[],[[int(k) for k in x if k>=0] for x in f]);m.shade_smooth();o=bpy.data.objects.new(n,m);S.collection.objects.link(o);q=bpy.data.materials.new(n);q.diffuse_color=(*c,1);m.materials.append(q)
for k in d.files:
    if k.endswith('_f'):netz(k[:-2],d[k[:-2]+'_p'],d[k],F.get(k[:-2],(.4,.4,.4)))
nam=list(h['namen']);J=h['gelenk'];c0=h['p13'].mean(0)*[1,0,1];q=J[nam.index('thigh_r')]-J[nam.index('thigh_l')];q[1]=0;q/=np.linalg.norm(q);v=np.cross(q,[0,1,0]);k=J[nam.index('ball_l')]+J[nam.index('ball_r')]-J[nam.index('foot_l')]-J[nam.index('foot_r')];v=-v if v@k<0 else v;A=np.stack([q,-v,[0,1,0]])
weg=set(a[3].split(',')) if len(a)>3 else {'13'}
for k in h.files:
    if k[0]=='t' and k[1:].split('_')[0] not in weg and len(h[k]):netz(k,(h['p'+k[1:].split('_')[0]]-c0)@A.T,h[k],(.3,.17,.11) if k[1:].split('_')[0]!='0' else (.35,.27,.2))
S.render.engine='BLENDER_WORKBENCH';S.display.shading.light='STUDIO';S.display.shading.color_type='MATERIAL';S.display.shading.show_cavity=True;S.display.shading.cavity_type='BOTH';S.display.shading.show_shadows=True;S.world=bpy.data.worlds.new('w');S.world.color=(.25,.25,.25);S.render.film_transparent=False
S.render.resolution_x=700;S.render.resolution_y=1150;c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));S.collection.objects.link(c);S.camera=c;c.data.lens=62
for n,w in enumerate((-20,60,170)):
    r=math.radians(w)-math.pi/2;m=Vector((0,0,.93));c.location=m+Vector((math.cos(r),math.sin(r),.04))*3.3;c.rotation_euler=(m-c.location).to_track_quat('-Z','Y').to_euler();S.render.filepath=a[2]+'%d.png'%n;bpy.ops.render.render(write_still=True)
