# Prüfbilder: dieselben Netze und Karten wie im Spiel, keine Blender-Haare.
SONNE=(-.36,-.93)
def boden(sc,nt,bs):
    ra=nt.nodes.new('ShaderNodeTexNoise');ra.inputs['Scale'].default_value=260;ra.inputs['Detail'].default_value=8;f=nt.nodes.new('ShaderNodeValToRGB');f.color_ramp.elements[0].color=(.075,.055,.036,1);f.color_ramp.elements[1].color=(.27,.21,.145,1);nt.links.new(ra.outputs[0],f.inputs[0]);nt.links.new(f.outputs[0],bs.inputs['Base Color']);bu=nt.nodes.new('ShaderNodeBump');bu.inputs['Distance'].default_value=.012;nt.links.new(ra.outputs[0],bu.inputs['Height']);nt.links.new(bu.outputs[0],bs.inputs['Normal'])
    r=np.random.default_rng(3);P=[];I=[];F=[]
    for _ in range(420):
        m=r.uniform(-2.6,2.6,2)
        if np.hypot(m[0]/.40,m[1]/.70)<1:continue
        for _ in range(r.integers(6,22)):
            a=m+r.normal(0,.030,2);h=r.uniform(.03,.11);d=r.normal(0,.35,2)*h;q=norm(np.r_[-d[1],d[0]]+1e-6)*.0014;k=len(P);P+=[(*(a-q),0),(*(a+q),0),(*(a+d*.4+q*.8),h*.6),(*(a+d*.4-q*.8),h*.6),(*(a+d),h)];I+=[(k,k+1,k+2,k+3),(k+3,k+2,k+4)];g=r.uniform(0,1);F+=[tuple((1-g)*np.array([.12,.15,.045])+g*np.array([.36,.27,.12]))+(1,)]*5
    m=bpy.data.meshes.new('gras');m.from_pydata(P,[],I);a=m.color_attributes.new('F','FLOAT_COLOR','POINT');a.data.foreach_set('color',np.array(F,'f').ravel());o=bpy.data.objects.new('gras',m);sc.collection.objects.link(o);ma=bpy.data.materials.new('gras');ma.use_nodes=True;v=ma.node_tree.nodes.new('ShaderNodeVertexColor');v.layer_name='F';ma.node_tree.links.new(v.outputs[0],ma.node_tree.nodes['Principled BSDF'].inputs['Base Color']);m.materials.append(ma)
def blender_szene(licht='tag'):
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.render.threads_mode='FIXED';sc.render.threads=int(os.environ.get("KERNE","2"));sc.cycles.transparent_max_bounces=40;sc.cycles.max_bounces=5;sc.cycles.use_adaptive_sampling=True;sc.cycles.use_denoising=True;sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;nt=w.node_tree;nt.nodes.clear();b=nt.nodes.new('ShaderNodeBackground');a=nt.nodes.new('ShaderNodeOutputWorld');nt.links.new(b.outputs[0],a.inputs[0]);l=bpy.data.lights.new('s','SUN');l.angle=.0096;o=bpy.data.objects.new('s',l);sc.collection.objects.link(o)
    if licht=='abend':
        # Sonne wie am Dorfplatz (Aufbau.cs): 5,2 Grad hoch, von der Seite; dazu der Himmel aus derselben Richtung.
        import mathutils;ri=mathutils.Vector((SONNE[0],SONNE[1],.091)).normalized();o.rotation_euler=ri.to_track_quat('Z','Y').to_euler();l.color=(1,.60,.29);l.energy=6.0;sc.view_settings.exposure=.75;b.inputs[1].default_value=1.
        tc=nt.nodes.new('ShaderNodeTexCoord');sp=nt.nodes.new('ShaderNodeSeparateXYZ');ra=nt.nodes.new('ShaderNodeValToRGB');nt.links.new(tc.outputs['Generated'],sp.inputs[0]);nt.links.new(sp.outputs[2],ra.inputs[0]);nt.links.new(ra.outputs[0],b.inputs[0]);e=ra.color_ramp.elements;e[0].position=0;e[0].color=(.62,.43,.30,1);e[1].position=.75;e[1].color=(.20,.27,.40,1);m=e.new(.16);m.color=(.46,.42,.42,1)
    else:o.rotation_euler=(math.radians(46),0,math.radians(42));l.energy=4.2;l.color=(1,.93,.82);b.inputs[0].default_value=(.52,.60,.72,1);b.inputs[1].default_value=.75
    m=bpy.data.meshes.new('boden');m.from_pydata([(-30,-30,0),(30,-30,0),(30,30,0),(-30,30,0)],[],[(0,1,2,3)]);o=bpy.data.objects.new('boden',m);sc.collection.objects.link(o);ma=bpy.data.materials.new('boden');ma.use_nodes=True;bs=ma.node_tree.nodes['Principled BSDF'];bs.inputs['Base Color'].default_value=(.20,.17,.13,1);bs.inputs['Roughness'].default_value=.95;m.materials.append(ma);boden(sc,ma.node_tree,bs);return sc
def stoff(t,ordner):
    ma=bpy.data.materials.new(t.name);ma.use_nodes=True;nt=ma.node_tree;bs=nt.nodes['Principled BSDF'];v=nt.nodes.new('ShaderNodeVertexColor');v.layer_name='F';bs.inputs['Roughness'].default_value=t.rau;bs.inputs['Specular IOR Level'].default_value=t.glanz;farbe=v.outputs[0]
    if t.name=='Haut':
        def b(k,d):
            x=nt.nodes.new('ShaderNodeTexImage');x.image=bpy.data.images.load(t.bild+'_%s.png'%k);x.image.alpha_mode='CHANNEL_PACKED'
            if d:x.image.colorspace_settings.name='Non-Color'
            return x
        farbe=b('c',0).outputs[0];g=nt.nodes.new('ShaderNodeMath');g.operation='SUBTRACT';g.inputs[0].default_value=1;nt.links.new(b('m',1).outputs[1],g.inputs[1]);nt.links.new(g.outputs[0],bs.inputs['Roughness']);nm=nt.nodes.new('ShaderNodeNormalMap');nm.inputs[0].default_value=.8;nt.links.new(b('n',1).outputs[0],nm.inputs[1]);nt.links.new(nm.outputs[0],bs.inputs['Normal'])
    if t.name=='Auge':bs.inputs['Specular IOR Level'].default_value=.45
    if t.name=='Fell':
        im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(ordner+'/straehnen_c.png',check_existing=True);im.image.alpha_mode='CHANNEL_PACKED';mi=nt.nodes.new('ShaderNodeMix');mi.data_type='RGBA';mi.blend_type='MULTIPLY';mi.inputs[0].default_value=1;nt.links.new(v.outputs[0],mi.inputs[6]);nt.links.new(im.outputs[0],mi.inputs[7])
        hell=nt.nodes.new('ShaderNodeBrightContrast');hsv=nt.nodes.new('ShaderNodeHueSaturation');hsv.inputs['Value'].default_value=1.25;nt.links.new(mi.outputs[2],hsv.inputs['Color']);farbe=hsv.outputs[0];nt.links.new(im.outputs[1],bs.inputs['Alpha'])
        nb=nt.nodes.new('ShaderNodeTexImage');nb.image=bpy.data.images.load(ordner+'/straehnen_n.png',check_existing=True);nb.image.colorspace_settings.name='Non-Color';nm=nt.nodes.new('ShaderNodeNormalMap');nm.inputs[0].default_value=.6;nt.links.new(nb.outputs[0],nm.inputs[1]);nt.links.new(nm.outputs[0],bs.inputs['Normal'])
    nt.links.new(farbe,bs.inputs['Base Color']);return ma
def zeigen(teile,ordner,versatz=(0,0,0)):
    sc=bpy.context.scene;gr={}
    for t in teile:gr.setdefault(t.name,[]).append(t)
    for name,ts in gr.items():
        b=np.cumsum([0]+[len(t.p) for t in ts]);p=np.concatenate([t.p for t in ts]);n=np.concatenate([t.n for t in ts]);i=np.concatenate([t.i+k for t,k in zip(ts,b)]);col=np.concatenate([t.col for t in ts]);uv=np.concatenate([t.uv for t in ts])
        m=bpy.data.meshes.new(name);m.vertices.add(len(p));m.vertices.foreach_set('co',p[:,[0,2,1]].astype('f').ravel());i=i[:,::-1];m.loops.add(i.size);m.loops.foreach_set('vertex_index',i.ravel().astype('i'));m.polygons.add(len(i));m.polygons.foreach_set('loop_start',np.arange(0,i.size,3,dtype='i'));m.update(calc_edges=True);m.validate()
        a=m.color_attributes.new('F','FLOAT_COLOR','POINT');a.data.foreach_set('color',np.concatenate([(col/255)**2.2,np.ones((len(col),1))],1).astype('f').ravel())
        idx=np.empty(len(m.loops),'i');m.loops.foreach_get('vertex_index',idx);u=m.uv_layers.new(name='UV');u.data.foreach_set('uv',uv[idx].astype('f').ravel());m.polygons.foreach_set('use_smooth',[True]*len(m.polygons));m.normals_split_custom_set_from_vertices(n[:,[0,2,1]].tolist());m.materials.append(stoff(ts[0],ordner));o=bpy.data.objects.new(name,m);o.location=versatz;sc.collection.objects.link(o)
def kamera(ziel,winkel,hoch,weit,mm=85):
    sc=bpy.context.scene;ca=bpy.data.cameras.new('k');ca.lens=mm;ca.clip_start=.01;k=bpy.data.objects.new('k',ca);sc.collection.objects.link(k);import mathutils
    z=mathutils.Vector((ziel[0],ziel[2],ziel[1]));w=math.radians(winkel);h=math.radians(hoch);r=mathutils.Vector((math.sin(w)*math.cos(h),-math.cos(w)*math.cos(h),math.sin(h)))*weit;k.location=z+r;k.rotation_euler=(-r).to_track_quat('-Z','Y').to_euler();sc.camera=k
ANSICHT={'hund':{'seite':((0,.36,-.03),90,4,2.6),'schraeg':((0,.36,-.06),38,8,2.6),'kopf':((0,.60,-.40),42,4,.95),'hinten':((0,.36,.02),142,10,2.6),'vorn':((0,.60,-.42),6,3,.90)},
 'katze':{'seite':((0,.19,.05),90,4,1.55),'schraeg':((0,.19,-.02),36,9,1.4),'kopf':((0,.285,-.20),34,4,.50),'hinten':((0,.18,.06),142,12,1.5),'vorn':((0,.285,-.20),4,2,.50)}}
ANSICHT['hund'].update({'l-schraeg':((0,.34,-.03),42,6,2.9),'l-seite':((0,.36,.0),88,4,2.7),'l-kopf':((-.03,.60,-.36),24,3,1.05)})
ANSICHT['katze'].update({'s-schraeg':((.01,.185,.02),36,8,1.55),'s-seite':((0,.185,.04),88,5,1.6),'s-kopf':((-.004,.305,-.06),22,4,.62)})
if len(arg)>1:
    import time,pickle
    w=arg[2];an=arg[3].split(',') if len(arg)>3 and arg[3] else [];proben=int(arg[4]) if len(arg)>4 else 40;licht=arg[5] if len(arg)>5 else 'tag';ort=arg[0]+'/%s.pkl'%w;t0=time.time()
    if os.path.exists(ort):f,teile=Form(w),None;f.__dict__,teile=pickle.load(open(ort,'rb'))
    else:
        f,teile=(hund if w=='hund' else katze)();z=[]
        for nr in range(4):
            q=teile if nr==0 else stufe(f,teile,nr);g={}
            for t in q:g[t.name]=g.get(t.name,0)+len(t.i)
            z.append(q);print('HAUSTIER',f.name,'Stufe',nr,'Dreiecke',sum(g.values()),'Punkte',sum(len(t.p) for t in q),g,flush=True)
        P=np.concatenate([t.p for t in teile]);print('HAUSTIER Höhe %.2f Länge %.2f tiefster %.3f'%(P[:,1].max(),np.ptp(P[:,2]),P[:,1].min()),'%.0f s'%(time.time()-t0),flush=True);teile=z
        pickle.dump(({k:v for k,v in f.__dict__.items() if k in('name','g','vater','ordnung')},teile),open(ort,'wb'))
    sc=blender_szene(licht);sc.cycles.samples=proben;sc.render.resolution_x=1200;sc.render.resolution_y=900
    natur=stellen(f,teile[0],list(HALTUNG[w].values())[0]);letzte=None
    for a in an:
        steht=a[1:2]!='-';fern=int(a[-1]) if a[-1].isdigit() else 0;art=(steht,fern)
        if art!=letzte:
            for n in('Haut','Fell','Auge','Ohr','Kralle','Tasthaar'):
                for o in [o for o in bpy.data.objects if o.name.split('.')[0]==n]:bpy.data.objects.remove(o)
            zeigen(teile[fern] if steht or fern else natur,arg[0]);letzte=art
        kamera(*ANSICHT[w][a.rstrip('0123')]);sc.render.filepath=arg[1]+'/%s-%s.png'%(w,a);t0=time.time();bpy.ops.render.render(write_still=True);print('BILD',w,a,'%.0f s'%(time.time()-t0),flush=True)
