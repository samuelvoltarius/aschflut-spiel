# blender -b -P hammerbild.py -- POSEN.npz HAMMER.bytes ZIELORDNER
import bpy,sys,os,json,struct,math,numpy as np
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:];d=np.load(a[0]);os.makedirs(a[2],exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);S=bpy.context.scene;u=lambda p:np.stack([p[:,0],p[:,2],p[:,1]],1)
def netz(n,p,f,c):
    m=bpy.data.meshes.new(n);m.from_pydata(u(p).tolist(),[],f[:,[0,2,1]].tolist());m.shade_smooth();x=bpy.data.objects.new(n,m);S.collection.objects.link(x);q=bpy.data.materials.new(n);q.diffuse_color=(*c,1);m.materials.append(q);return m
F={'Gesicht_und_Haende':(.42,.24,.16),'Wams_Hose_Stiefel':(.5,.49,.46),'Wickelkragen':(.25,.27,.4),'Fahrtarm_Wicklung':(.3,.18,.09),'Stiefel_Laufsohle':(.15,.09,.05),'Fahrtbein_Wanderstiefel':(.3,.18,.09)}
O={k:netz(k,d['p'+k][0].astype(float),d['t'+k],F[k]) for k in F}
def ding(pf,na,f):
    b=open(pf,'rb').read();n=struct.unpack_from('<i',b)[0];t=json.loads(b[4:4+n])['stufen'][0]['teile'][0];o=4+n+t['versatz'];p=np.frombuffer(b,'<f4',15*t['ecken'],o).reshape(-1,15)[:,:3].astype(float);return p,netz(na,p,np.frombuffer(b,'<i4',3*t['dreiecke'],o+60*t['ecken']).reshape(-1,3),f)
hp,H=ding(a[1],'hammer',(.75,.5,.18))
gp,GL=ding(os.path.join(os.path.dirname(a[0]),'glocke/netz.bytes'),'glocke',(.8,.6,.2)) if 'glocke' in d.files else (None,None)
bpy.ops.mesh.primitive_plane_add(size=6);q=bpy.data.materials.new('b');q.diffuse_color=(.3,.32,.3,1);bpy.context.object.data.materials.append(q)
S.render.engine='BLENDER_WORKBENCH';s=S.display.shading;s.light='STUDIO';s.color_type='MATERIAL';s.show_cavity=True;s.show_shadows=True;S.world=bpy.data.worlds.new('w');S.render.film_transparent=True;S.render.resolution_x=360;S.render.resolution_y=420
c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));S.collection.objects.link(c);S.camera=c;c.data.type='ORTHO';c.data.ortho_scale=float(os.environ.get('WEIT','2.5'))
for i,na in enumerate(d['namen']):
    for k in O:O[k].vertices.foreach_set('co',u(d['p'+k][i]).astype('f4').ravel());O[k].update()
    M=d['hammer'][i];H.vertices.foreach_set('co',u(hp@M[:,:3].T+M[:,3]).astype('f4').ravel());H.update()
    if GL:M=d['glocke'][i];GL.vertices.foreach_set('co',u(gp@M[:,:3].T+M[:,3]).astype('f4').ravel());GL.update()
    for v,(x,y) in enumerate(((4,.6),(2.2,3.4)) if len(a)<4 else ((-3.4,2.2),(2.4,-3.2))):
        m=Vector((0,.3,1.0));c.location=Vector((x,y+.3,1.35));c.rotation_euler=(m-c.location).to_track_quat('-Z','Y').to_euler();S.render.filepath=f'{a[2]}/{i:02d}-{v}.png';bpy.ops.render.render(write_still=True)
