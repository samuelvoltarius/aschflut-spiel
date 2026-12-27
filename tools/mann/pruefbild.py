# blender -b -P pruefbild.py -- NEU.npz HAMMER.bytes ZIELORDNER   Bilder zu pruefnetz.py: Haltungen (h-) und Mienen (m-)
import bpy,sys,os,json,struct,numpy as np
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:];d=np.load(a[0]);os.makedirs(a[2],exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);S=bpy.context.scene;u=lambda p:np.stack([p[:,0],p[:,2],p[:,1]],1)
FA={'Gesicht_und_Haende':(.42,.24,.16),'hand':(.42,.24,.16),'zahn':(.8,.76,.66),'Iris_L':(1,1,1),'Iris_R':(1,1,1),'wimpern':(.05,.04,.03),'Brauen_Augenwinkel':(.3,.28,.26),'Haar_Kinnbart':(.6,.58,.55),'Haar_Kurzschnitt':(.5,.48,.46),'hut':(.22,.19,.14),'tuch':(.25,.27,.4),'hemd':(.6,.58,.53),'guertel':(.2,.1,.05),'hose':(.3,.3,.27),'stiefel':(.2,.12,.07),'stab':(.3,.2,.1)}
def netz(n,p,f,c,ecke=None):
    m=bpy.data.meshes.new(n);m.from_pydata(u(p).tolist(),[],f[:,[0,2,1]].tolist());m.shade_smooth();x=bpy.data.objects.new(n,m);S.collection.objects.link(x)
    v=np.ones((len(p),4),'f4');v[:,:3]=c if ecke is None else ecke;m.color_attributes.new('c','FLOAT_COLOR','POINT').data.foreach_set('color',v.ravel());return x
def setz(x,p):x.data.vertices.foreach_set('co',u(p).astype('f4').ravel());x.data.update()
b=open(a[1],'rb').read();n=struct.unpack_from('<i',b)[0];t=json.loads(b[4:4+n])['stufen'][0]['teile'][0];o=4+n+t['versatz'];hp=np.frombuffer(b,'<f4',15*t['ecken'],o).reshape(-1,15)[:,:3].astype(float);HA=netz('hammer',hp,np.frombuffer(b,'<i4',3*t['dreiecke'],o+60*t['ecken']).reshape(-1,3),(.75,.5,.18))
def auge(p):
    c=(p.max(0)+p.min(0))/2;q=p-c;w=np.degrees(np.arccos(np.clip(q[:,2]/np.maximum(np.linalg.norm(q,axis=1),1e-9),-1,1)));e=np.full((len(p),3),.85);e[w<28]=(.2,.12,.05);e[w<11]=0;return e
O={k:netz(k,d['p_'+k][0],d['t_'+k],c,auge(d['m_'+k][0]) if k[:4]=='Iris' else None) for k,c in FA.items()}
S.render.engine='BLENDER_WORKBENCH';s=S.display.shading;s.light='STUDIO';s.color_type='VERTEX';s.show_cavity=True;s.show_shadows=False;S.world=bpy.data.worlds.new('w');S.render.film_transparent=True
c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));S.collection.objects.link(c);S.camera=c;c.data.type='ORTHO';c.data.clip_start=.01
def bild(m,ab,datei,x,y,sc):
    c.data.ortho_scale=sc;m=Vector(m);c.location=m+Vector(ab);c.rotation_euler=(m-c.location).to_track_quat('-Z','Y').to_euler();S.render.resolution_x=x;S.render.resolution_y=y;S.render.filepath=f'{a[2]}/{datei}.png';bpy.ops.render.render(write_still=True)
for i in range(len(d['namen'])):
    for k in O:setz(O[k],d['p_'+k][i])
    M=d['hammer'][i];ham=np.abs(M).sum()>0;HA.hide_render=not ham;O['stab'].hide_render=bool(ham)
    if ham:setz(HA,hp@M[:,:3].T+M[:,3])
    for v,ab in enumerate(((1.2,3.6,.4),(-3.4,-1.8,.4))):bild((0,.1,1.0),ab,f'h-{i:02d}-{v}',420,560,2.35)
HA.hide_render=True
for k in O:O[k].hide_render='m_'+k not in d.files
kf=d['kopf']
for i in range(len(d['mimik'])):
    for k in O:
        if 'm_'+k in d.files:setz(O[k],d['m_'+k][i])
    bild((kf[0],kf[2]+.05,kf[1]+.02),(.35,1.5,.02),f'm-{i:02d}',480,540,.32)
