"""Fernstufen für die dichten Fremdnetze der Hafenwelt (O164): Felsen, Statue, Fässer. Gleiches Verfahren wie bei den Dingen (Modelle/ding.py: stufe),
dazu die Normalen der vollen Form, damit das Licht beim Wechsel nicht springt. Welt1.bin bleibt unverändert.
blender -b --factory-startup --disable-autoexec -P weltstufen.py -- ORDNER_SPIELRAUM   schreibt Resources/Weltstufen/Welt1.bytes (Buehne/Weltstufen.cs)
Danach fassstufen.py laufen lassen: Es hängt die Fässer an.
Format: Länge, JSON {teile:[{netz,punkte,stufen:[{ecken,dreiecke,versatz}]}]}, Puffer: je Ecke 36 Byte wie in Welt1.bin, danach Dreiecke als int32."""
import bpy,sys,os,json,struct,numpy as np
W=os.path.abspath(os.path.dirname(os.path.abspath(__file__))+'/../..');A=sys.argv[sys.argv.index('--')+1]
NAMEN=('rock_moss_set_01_rock','gothic_statue');ANTEIL=(.35,.10,.025)
D=np.dtype([('p','<f4',3),('n','<f4',3),('c','u1',4),('u','<f4',2)])
k=json.load(open(A+'/Welt1.json',encoding='utf8'));roh=open(A+'/Welt1.bin','rb');netze={}
for o in k['objects']:
    if o.get('mesh',-1)>=0 and (o.get('label') or '').startswith(NAMEN) and k['geos'][o['mesh']]['indices']>9000:netze[o['mesh']]=o['label']
aus=b'';teile=[]
for m,name in sorted(netze.items()):
    g=k['geos'][m];roh.seek(g['offset']);v=np.frombuffer(roh.read(g['count']*36),D);f=np.frombuffer(roh.read(g['indices']*4),'<i4').reshape(-1,3)
    # Ecken nach Lage verschmelzen, sonst reißt das Netz an jeder Bildnaht auf
    _,e,i=np.unique(np.round(v['p'],5),axis=0,return_index=True,return_inverse=True);i=i.reshape(-1);q=i[f];gut=(q[:,0]!=q[:,1])&(q[:,1]!=q[:,2])&(q[:,0]!=q[:,2]);q=q[gut];fl=f[gut].reshape(-1)
    bpy.ops.wm.read_factory_settings(use_empty=True);me=bpy.data.meshes.new('voll');me.from_pydata(v['p'][e].tolist(),[],q.tolist());assert len(me.loops)==len(fl)
    me.uv_layers.new(name='uv').data.foreach_set('uv',v['u'][fl].reshape(-1));me.color_attributes.new('farbe','FLOAT_COLOR','CORNER').data.foreach_set('color',(v['c'][fl]/255.).astype(np.float32).reshape(-1))
    me.polygons.foreach_set('use_smooth',[True]*len(me.polygons));no=v['n'][fl];no=no/np.maximum(np.linalg.norm(no,axis=1,keepdims=True),1e-9);me.normals_split_custom_set(no.tolist());voll=bpy.data.objects.new('voll',me);bpy.context.collection.objects.link(voll);L=[]
    for a in ANTEIL:
        me=voll.data.copy();me.normals_split_custom_set([(0,0,0)]*len(me.loops));z=bpy.data.objects.new('z',me);bpy.context.collection.objects.link(z);md=z.modifiers.new('W','DECIMATE');md.ratio=a;md.use_collapse_triangulate=True
        n=z.modifiers.new('N','DATA_TRANSFER');n.object=voll;n.use_loop_data=True;n.data_types_loops={'CUSTOM_NORMAL'};n.loop_mapping='POLYINTERP_NEAREST'
        r=bpy.data.meshes.new_from_object(z.evaluated_get(bpy.context.evaluated_depsgraph_get()));r.calc_loop_triangles();n=len(r.loops);w=np.zeros(n,D);h=lambda s,x,b:(s.foreach_get(x,b),b)[1]
        vi=h(r.loops,'vertex_index',np.zeros(n,np.int32));w['p']=h(r.vertices,'co',np.zeros(len(r.vertices)*3,np.float32)).reshape(-1,3)[vi];w['n']=h(r.corner_normals,'vector',np.zeros(n*3,np.float32)).reshape(-1,3)
        w['u']=h(r.uv_layers[0].data,'uv',np.zeros(n*2,np.float32)).reshape(-1,2);w['c']=np.clip(h(r.color_attributes['farbe'].data,'color',np.zeros(n*4,np.float32)).reshape(-1,4)*255+.5,0,255).astype('u1')
        t=h(r.loop_triangles,'loops',np.zeros(len(r.loop_triangles)*3,np.int32));_,e2,i2=np.unique(w.view(np.uint8).reshape(n,36),axis=0,return_index=True,return_inverse=True);w=w[e2];t=i2.reshape(-1)[t].astype('<i4')
        L.append(dict(ecken=len(w),dreiecke=len(t)//3,versatz=len(aus)));aus+=w.tobytes()+t.tobytes()
    teile.append(dict(netz=m,name=name,punkte=g['count'],stufen=L));print('TEIL',m,name,g['indices']//3,'->',[s['dreiecke'] for s in L],flush=True)
j=json.dumps(dict(teile=teile)).encode();j+=b' '*(-len(j)%4);os.makedirs(W+'/Resources/Weltstufen',exist_ok=True);open(W+'/Resources/Weltstufen/Welt1.bytes','wb').write(struct.pack('<i',len(j))+j+aus);print('TEIL fertig',len(aus)//1000,'kB')
