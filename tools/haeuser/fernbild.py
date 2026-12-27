"""Bild zum Fernstufenvergleich des Baums: Zeilen volle Auflösung, heutige Stufe, gltfpack; Spalten Spielentfernungen. Der heutige Zeichner kennt keine Blattkarten, deshalb hier in Blender.
KERNE=8 bash lauf.sh fernbild.py ZIEL.jpg   liest Pruefung/haeuser-arbeit/fern/dinge/probebaum-*"""
import bpy,sys,os,json,struct,math,numpy as np
Z='D:/Aschflut';D=Z+'/Pruefung/haeuser-arbeit/fern/dinge/';T=Z+'/Unity-hdrp/Assets/Dorf/Texturen/';ZIEL=sys.argv[sys.argv.index('--')+1]
def lies(p):
    b=open(p,'rb').read();n=struct.unpack('<i',b[:4])[0];k=json.loads(b[4:4+n]);q=lambda t:(t['name'],np.frombuffer(b,np.float32,t['ecken']*15,4+n+t['versatz']).reshape(-1,15),np.frombuffer(b,np.int32,t['dreiecke']*3,4+n+t['versatz']+t['ecken']*60).reshape(-1,3));return [[q(t) for t in s['teile']] for s in k['stufen']]
stoffe={}
def stoff(n):
    if n in stoffe:return stoffe[n]
    m=bpy.data.materials.new(n);m.use_nodes=True;nt=m.node_tree;b=nt.nodes['Principled BSDF'];i=nt.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(T+'n-'+n+'_c.png',check_existing=True);nt.links.new(i.outputs[0],b.inputs['Base Color']);b.inputs['Roughness'].default_value=.8
    if 'rinde' not in n:
        g=nt.nodes.new('ShaderNodeMath');g.operation='GREATER_THAN';g.inputs[1].default_value=.35;nt.links.new(i.outputs[1],g.inputs[0]);nt.links.new(g.outputs[0],b.inputs['Alpha'])
    stoffe[n]=m;return m
def stelle(teile):
    os_=[]
    for n,v,f in teile:
        me=bpy.data.meshes.new(n);me.from_pydata(v[:,[0,2,1]].tolist(),[],f[:,[0,2,1]].tolist());uv=me.uv_layers.new();ix=np.empty(len(me.loops),np.int32);me.loops.foreach_get('vertex_index',ix);uv.data.foreach_set('uv',v[ix][:,10:12].astype(np.float32).ravel());me.normals_split_custom_set_from_vertices(v[:,[3,5,4]].tolist());me.materials.append(stoff(n));o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);os_.append(o)
    return os_
bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=24;s.cycles.transparent_max_bounces=32;s.cycles.use_denoising=False;s.view_settings.view_transform='AgX'
w=bpy.data.worlds.new('W');s.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.52,.66,1);w.node_tree.nodes['Background'].inputs[1].default_value=.9
l=bpy.data.objects.new('S',bpy.data.lights.new('S','SUN'));l.data.energy=3.4;l.data.angle=.02;l.rotation_euler=(.8,.15,.6);bpy.context.collection.objects.link(l)
c=bpy.data.objects.new('K',bpy.data.cameras.new('K'));bpy.context.collection.objects.link(c);s.camera=c;A=lies(D+'probebaum-heute/netz.bytes');B=lies(D+'probebaum-gltfpack/netz.bytes');h=max(v[:,1].max() for _,v,_ in A[0]);K=300;s.render.resolution_x=s.render.resolution_y=K
SPALTEN=(20,0),(40,1),(90,2),(180,3);bild=np.zeros((6*K,4*K,3),np.float32)
for j,(m,st) in enumerate(SPALTEN):
    for i,q in enumerate((A[0],A[st],B[st])):
        os_=stelle(q);c.location=(-.55*m,-.83*m,1.7);r=(__import__('mathutils').Vector((0,0,h*.5))-c.location);c.rotation_euler=r.to_track_quat('-Z','Y').to_euler();c.data.clip_end=900
        for art in(0,1): # 0: wie im Spiel bei 40 Grad und 900 Zeilen, Ausschnitt 300 x 300 Bildpunkte; 1: gleich groß
            c.data.angle=2*math.atan(math.tan(math.radians(20))/3) if art==0 else 2*math.atan(h*.6/m);f=os.environ['TEMP']+'/fernbild.png';s.render.filepath=f;bpy.ops.render.render(write_still=True);im=bpy.data.images.load(f);a=np.empty(K*K*4,np.float32);im.pixels.foreach_get(a);bpy.data.images.remove(im);y=(i+3*art)*K;bild[y:y+K,j*K:(j+1)*K]=a.reshape(K,K,4)[::-1,:,:3]
        for o in os_:bpy.data.objects.remove(o)
        print('BILD',m,i,flush=True)
im=bpy.data.images.new('B',4*K,6*K);p=np.ones((6*K,4*K,4),np.float32);p[...,:3]=bild[::-1];im.pixels.foreach_set(p.ravel());im.filepath_raw=ZIEL;im.file_format='JPEG';im.save();print('BILD fertig',ZIEL)
