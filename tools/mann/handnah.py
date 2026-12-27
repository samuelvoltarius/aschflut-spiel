# blender -b -P handnah.py -- POSEN.npz HAMMER.bytes ZIEL.png "schlag1 1.00,schlag3 1.00"   Haende am Stiel, je drei Seiten
import sys,os,bpy,numpy as np
from mathutils import Vector
A=sys.argv[sys.argv.index('--')+1:];sys.argv=['x','--',A[0],A[1],A[2]+'_tmp'];d0=np.load(A[0]);WW=A[3].split(',');q={k:(d0[k][[list(d0['namen']).index(x) for x in WW]] if k[0]=='p' or k in('namen','hammer') else d0[k]) for k in d0.files};np.savez(A[2]+'_t.npz',**q);sys.argv[2]=A[2]+'_t.npz'
s=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'hammerbild.py'),encoding='utf8').read().split('for i,na in')[0];exec(s)
c.data.ortho_scale=.42;S.render.resolution_x=S.render.resolution_y=420;S.view_layers[0].update()
for i in range(len(WW)):
    for k in O:O[k].vertices.foreach_set('co',u(d['p'+k][i]).astype('f4').ravel());O[k].update()
    M=d['hammer'][i];H.vertices.foreach_set('co',u(hp@M[:,:3].T+M[:,3]).astype('f4').ravel());H.update()
    m=Vector(u((M[:,3]-M[:,1]*.05)[None])[0])
    for v in range(3):
        g=2.094*v;r=M[:,0]*np.cos(g)+M[:,2]*np.sin(g);e=Vector(u(r[None])[0]);c.location=m+e*.45;c.rotation_euler=(-e).to_track_quat('-Z','Y').to_euler();c.data.clip_start=.01;S.render.filepath=f'{A[2]}-{i}-{v}.png';bpy.ops.render.render(write_still=True)
