"""Blender 5, im Hintergrund. Liest das Spielnetz und die echten lokalen Proben."""
from pathlib import Path
import math, struct
from collections import defaultdict
import bpy
import numpy as np
from mathutils import Matrix, Vector, Quaternion

HERE=Path(__file__).resolve().parent
DATA=HERE.parents[1]/'Unity/Assets/StreamingAssets/Spielraum'
TITEL=('Kolkrabe','Feldhase','Hochlandfalter')
STOFF=('Haut','Hornplatte','Feder','Fell','Horn','Flügelmembran','Auge','Moos')
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
szene=bpy.context.scene
szene.name='Glockenbruch · Talfauna'
szene.render.fps=30
szene.frame_start=1
szene.frame_end=540
szene.unit_settings.system='METRIC'
szene.unit_settings.scale_length=1
szene.render.resolution_x=1440
szene.render.resolution_y=900
szene.render.resolution_percentage=100
szene.render.engine='CYCLES'
szene.cycles.samples=20
szene.cycles.use_denoising=True
szene.cycles.max_bounces=4
szene.world=bpy.data.worlds.new('Wolkiger Mittag')
szene.world.color=(.258,.302,.366)
szene.render.image_settings.file_format='PNG'
szene.view_settings.look='AgX - Medium High Contrast'

def v(x):
    return Vector((float(x[0]),-float(x[2]),float(x[1])))
def q(x):
    return Quaternion((float(x[3]),float(x[0]),-float(x[2]),float(x[1]))).normalized()
def xyz(werte):
    return np.ascontiguousarray(werte[:,[0,2,1]]*np.array([1,-1,1]),dtype='f4')

def lade():
    satz={}
    with open(DATA/'Talfauna.bin','rb') as f:
        assert struct.unpack('<4si',f.read(8))==(b'AFV1',5)
        for k in range(5):
            art,fern,ng,nf,n,ni=struct.unpack('<6i',f.read(24))
            bind={}
            for i in range(ng):
                name=f.read(f.read(1)[0]).decode('ascii')
                bind[name]=v(struct.unpack('<3f',f.read(12)))
            def feld(r,dt):
                return np.frombuffer(f.read(n*r*np.dtype(dt).itemsize),dt).reshape(-1,r)
            p=feld(3,'<f4');normal=feld(3,'<i2')/32767.
            farbe=feld(4,'u1')/255.
            uv=feld(2,'<f4');stoff=feld(4,'u1')/np.array([1,255,255,255]);gewicht=feld(3,'u1')/np.array([1,1,255])
            ix=np.frombuffer(f.read(ni*2),'<u2').reshape(-1,3)
            formen=[xyz(p)]
            for j in range(nf):
                formen.append(xyz(p+feld(3,'<i2')/32767.))
                feld(3,'<i2')
            satz[art,fern]=(bind,formen,farbe,uv,stoff,gewicht,ix)
        assert f.read()==b''
    probe=defaultdict(list)
    with open(HERE/'aufnahme.bin','rb') as f:
        while b:=f.read(56):
            nr,art,*info=struct.unpack('<2i12f',b)
            n=len(satz[art,0][0])
            gelenk=np.frombuffer(f.read(28*n),'<f4').reshape(n,7)
            if nr in (0,12,24):probe[art].append((info,gelenk))
    return satz,probe

def objekt(name,data,sammlung):
    o=bpy.data.objects.new(name,data)
    sammlung.objects.link(o)
    return o
def gruppe(name,parent=None):
    g=bpy.data.collections.new(name)
    (parent or szene.collection).children.link(g)
    return g
def vater(name):
    if name=='rumpf':return None
    if name in ('ohrL','ohrR','kiefer','nase'):return 'kopf'
    if name=='kopf':return 'hals'
    if name[-1].isdigit() and name[-1]!='0':return name[:-1]+str(int(name[-1])-1)
    return 'rumpf'

def ende(name,bind,typ):
    if name[-1].isdigit():
        folge=name[:-1]+str(int(name[-1])+1)
        if folge in bind:return bind[folge]
    if name=='rumpf' and 'hals' in bind:return bind['hals']
    if name=='hals':return bind['kopf']
    if name=='kopf':return bind['nase' if typ==1 else 'kiefer']
    s=-1 if 'L' in name else 1
    d=(0,.021,0)
    if name=='rumpf':d=(0,.01,0)
    elif name.startswith('ohr'):d=(s*.046,-.091,.184)
    elif name.startswith('flug'):d=(s*.312 if typ==0 else s*.035,.001,.004)
    elif name=='schwanz':d=(0,-.241,-.067)
    elif name=='blume':d=(0,-.061,.014)
    elif name=='kiefer':d=(0,.094,-.01)
    elif name=='nase':d=(0,.03,.004)
    elif name.startswith('hinter'):d=(0,.073,-.005)
    elif name.startswith(('bein','vor')):d=(0,.049,-.004)
    return bind[name]+Vector(d)

def skelett(art,bind,sammlung):
    name=TITEL[art]
    daten=bpy.data.armatures.new(name+' · Skelett')
    rig=objekt(name+' · Gelenke',daten,sammlung)
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for n,ort in bind.items():
        b=daten.edit_bones.new(n)
        b.head=ort;b.tail=ende(n,bind,art)
        parent=vater(n)
        if parent:b.parent=daten.edit_bones[parent]
        b.use_connect=False
        b.align_roll(Vector((0,0,1)))
    bpy.ops.object.mode_set(mode='OBJECT')
    daten.display_type='STICK'
    rig.show_in_front=False
    rig.select_set(False)
    return rig

def material(art,id):
    name=TITEL[art]+' · '+STOFF[id]
    if name in bpy.data.materials:return bpy.data.materials[name]
    mat=bpy.data.materials.new(name)
    if not mat.use_nodes:mat.use_nodes=True
    nd=mat.node_tree.nodes;ver=mat.node_tree.links.new
    bs=nd.get('Principled BSDF')
    bs.location=(350,100)
    nd.get('Material Output').location=(690,100)
    farbe=nd.new('ShaderNodeVertexColor');farbe.layer_name='Farbverlauf';farbe.location=(-430,170)
    bo=nd.new('ShaderNodeVertexColor');bo.layer_name='Oberfläche';bo.location=(-430,-94)
    splitter=nd.new('ShaderNodeSeparateColor');splitter.location=(-178,-97)
    ver(bo.outputs[0],splitter.inputs[0])
    ao=nd.new('ShaderNodeMixRGB');ao.blend_type='MULTIPLY';ao.inputs[0].default_value=.79;ao.location=(65,160)
    ver(farbe.outputs[0],ao.inputs[1]);ver(splitter.outputs[2],ao.inputs[2])
    ver(ao.outputs[0],bs.inputs['Base Color'])
    ver(splitter.outputs[0],bs.inputs['Metallic'])
    ver(splitter.outputs[1],bs.inputs['Roughness'])
    if id in (2,3):
        uv=nd.new('ShaderNodeTexCoord');uv.location=(-964,-394)
        skala=nd.new('ShaderNodeVectorMath');skala.operation='MULTIPLY'
        skala.inputs[1].default_value=(621,104,1);skala.location=(-718,-395)
        textur=nd.new('ShaderNodeTexNoise');textur.location=(-458,-402)
        textur.inputs['Scale'].default_value=1
        textur.inputs['Detail'].default_value=2.1
        relief=nd.new('ShaderNodeBump');relief.location=(64,-293)
        relief.inputs['Strength'].default_value=.37
        relief.inputs['Distance'].default_value=.00139
        ver(uv.outputs['UV'],skala.inputs[0]);ver(skala.outputs[0],textur.inputs['Vector'])
        ver(textur.outputs['Fac'],relief.inputs['Height']);ver(relief.outputs[0],bs.inputs['Normal'])
        # Längs ausgerichtete Deckhaare und heller werdende Federränder.
        ramp=nd.new('ShaderNodeValToRGB');ramp.location=(-164,-496)
        ramp.label='Fellwechsel' if id==3 else 'Federäste'
        e=ramp.color_ramp.elements;e[0].position=.327;e[1].position=.661
        e[0].color=(.271,.236,.227,1) if id==3 else (.612,.659,.698,1)
        e[1].color=(1.61,1.52,1.27,1) if id==3 else (1.24,1.22,1.17,1)
        ver(textur.outputs['Fac'],ramp.inputs['Fac'])
        haar=nd.new('ShaderNodeMixRGB');haar.blend_type='MULTIPLY';haar.location=(314,373)
        haar.inputs[0].default_value=.81 if id==3 else .66
        ver(ao.outputs[0],haar.inputs[1]);ver(ramp.outputs[0],haar.inputs[2])
        ver(haar.outputs[0],bs.inputs['Base Color'])
        bs.location=(577,79);nd.get('Material Output').location=(915,98)
        if id==2:bs.inputs['Specular IOR Level'].default_value=.34
    return mat

def netz(art,fern,werte,rig,sammlung):
    bind,formen,farbe,uv,stoff,gewicht,ix=werte
    name=TITEL[art]+(' · Fern' if fern else ' · Nah')
    me=bpy.data.meshes.new(name)
    me.from_pydata(formen[0].tolist(),[],ix.tolist());me.update()
    assert not me.validate(verbose=False)
    me.shade_smooth()
    o=objekt(name,me,sammlung);o.parent=rig
    namen=list(bind)
    gruppen=[o.vertex_groups.new(name=n) for n in namen]
    for j,(a,b,w) in enumerate(gewicht):
        a,b=int(a),int(b)
        if a==b:gruppen[a].add([j],1,'REPLACE')
        else:
            if w<1:gruppen[a].add([j],float(1-w),'REPLACE')
            if w>0:gruppen[b].add([j],float(w),'REPLACE')
    layer=me.uv_layers.new(name='Flächenverlauf')
    layer.data.foreach_set('uv',np.ascontiguousarray(uv[ix.ravel()],dtype='f4').ravel())
    def farb(name,daten):
        attr=me.color_attributes.new(name=name,type='FLOAT_COLOR',domain='POINT')
        attr.data.foreach_set('color',np.ascontiguousarray(daten,dtype='f4').ravel())
    farb('Farbverlauf',np.column_stack([farbe[:,:3]**2,np.ones(len(farbe))]))
    farb('Oberfläche',np.column_stack([stoff[:,1:],farbe[:,3]]))
    me.color_attributes.active_color_index=0
    typen=stoff[ix[:,0],0].astype(int)
    index={}
    for id in np.unique(typen):
        index[id]=len(me.materials)
        me.materials.append(material(art,id))
    me.polygons.foreach_set('material_index',np.array([index[k] for k in typen],dtype='i4'))
    if len(formen)>1:
        o.shape_key_add(name='Angelegt')
        for titel,p in zip(('Öffnung','Ausgebreitet'),formen[1:]):
            key=o.shape_key_add(name=titel,from_mix=False)
            key.data.foreach_set('co',p.ravel())
    mod=o.modifiers.new('Bindung','ARMATURE');mod.object=rig
    if fern:
        o.hide_render=True
        o.hide_set(True)
    return o

def animation(art,rig,anker,bahn,teile,serie):
    ruhe={b.name:b.matrix_local.copy() for b in rig.data.bones}
    namen=list(ruhe)
    vorige={}
    for frame,(info,pose) in enumerate(serie,1):
        zeit,x,y,z,w,mass,hoch,offen,frisst,schritt,ruf,phase=info
        anker.location.z=hoch
        anker.keyframe_insert(data_path='location',index=2,frame=frame,group='Bodenabstand')
        anker.scale=(mass,)*3
        bahn.location=v((x,y,z))
        bahn.rotation_euler.z=-w
        bahn.scale=(mass,)*3
        bahn.keyframe_insert(data_path='location',frame=frame,group='Position')
        bahn.keyframe_insert(data_path='rotation_euler',index=2,frame=frame,group='Blickrichtung')
        matrizen={}
        for n,g in zip(spiel[art,0][0],pose):
            b=rig.pose.bones[n]
            ziel=Matrix.Translation(v(g[:3]))@q(g[3:]).to_matrix().to_4x4()@ruhe[n].to_3x3().to_4x4()
            basis=ruhe[n]
            if b.parent:
                vater=b.parent.name
                basis=matrizen[vater]@ruhe[vater].inverted()@ruhe[n]
            matrizen[n]=ziel
            ort,rot,skala=(basis.inverted()@ziel).decompose()
            if n in vorige:rot.make_compatible(vorige[n])
            vorige[n]=rot.copy()
            b.rotation_mode='QUATERNION'
            b.location=ort;b.rotation_quaternion=rot
            b.keyframe_insert(data_path='location',frame=frame,group=n)
            b.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=n)
        if art==0:
            for o in teile:
                key=o.data.shape_keys.key_blocks
                key[1].value=max(0,min(offen/.51,(1-offen)/.49))
                key[2].value=max(0,(offen-.51)/.49)
                for j in (1,2):key[j].keyframe_insert(data_path='value',frame=frame,group='Flügelfaltung')
    rig.animation_data.action.name=TITEL[art]+' · Bewegungsprobe'
    anker.animation_data.action.name=TITEL[art]+' · Sprung und Flug'
    bahn.animation_data.action.name=TITEL[art]+' · Weg in Glockenbruch'
    for o in teile:
        if o.data.shape_keys:o.data.shape_keys.animation_data.action.name=o.name+' · Flügelfaltung'

spiel,proben=lade()
objekte={}
for i,name in enumerate(TITEL):
    sammlung=gruppe(f'{i+1:02d} · {name}')
    anker=objekt(name,None,sammlung)
    anker.empty_display_size=.073
    anker.location.x=(.54,-.48,.029)[i]
    anker.location.y=(0,.08,.23)[i]
    anker.rotation_euler.z=math.radians((62,-48,-16)[i])
    bahn=objekt(name+' · Route',None,sammlung)
    bahn.empty_display_size=.12;bahn.hide_set(True)
    einsatz=anker.constraints.new('COPY_TRANSFORMS')
    einsatz.name='Spielweg bei Einfluss 1,0'
    einsatz.target=bahn;einsatz.influence=0
    rig=skelett(i,spiel[i,0][0],sammlung);rig.parent=anker
    teile=[netz(i,j,spiel[i,j],rig,sammlung) for j in range(1 if i==2 else 2)]
    objekte[i]=teile
    animation(i,rig,anker,bahn,teile,proben[i])
    print('Fertig',name,len(rig.pose.bones),'Gelenke',len(proben[i]),'Posen')

studio=gruppe('04 · Atelier')
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.004))
boden=bpy.context.object;boden.name='Leinwand · Boden'
for c in list(boden.users_collection):c.objects.unlink(boden)
studio.objects.link(boden)
mat=bpy.data.materials.new('Schiefer')
mat.diffuse_color=(.079,.091,.102,1)
if not mat.use_nodes:mat.use_nodes=True
bs=mat.node_tree.nodes.get('Principled BSDF')
bs.inputs['Base Color'].default_value=(.057,.069,.083,1)
bs.inputs['Roughness'].default_value=.81
boden.data.materials.append(mat)
def licht(name,p,farbe,strom,groesse):
    daten=bpy.data.lights.new(name,'AREA')
    o=objekt(name,daten,studio)
    daten.energy=strom;daten.color=farbe;daten.shape='DISK';daten.size=groesse
    o.location=p;o.rotation_euler=(Vector((0,0,.2))-o.location).to_track_quat('-Z','Y').to_euler()
licht('Fenster',(1.83,1.98,3.54),(1,.884,.697),166,1.92)
licht('Himmelslicht',(-1.28,-2.14,2.79),(.62,.789,1.),194,1.38)
licht('Reflektor',(-2.,1.24,1.44),(.732,.813,.91),38,2.1)
kamera=objekt('Ansicht · Talfauna',bpy.data.cameras.new('Studio'),studio)
szene.camera=kamera;kamera.data.lens=61
z=np.array([p[0][6] for p in proben[0]])
for frame in range(1,541,5):
    h=np.max(z[max(0,frame-14):frame+13])
    kamera.location=(.024,3.44+1.96*h,.96+1.11*h)
    kamera.rotation_euler=(Vector((0,0,.311+h*.45))-kamera.location).to_track_quat('-Z','Y').to_euler()
    kamera.keyframe_insert(data_path='location',frame=frame)
    kamera.keyframe_insert(data_path='rotation_euler',frame=frame)
for j,titel in [(1,'Lager'),(63,'Rabe · Abflug'),(84,'Gleiten'),(99,'Aufsetzen'),(170,'Feldhase · Flucht'),(451,'Rückkehr')]:
    szene.timeline_markers.new(titel,frame=j)
hilfe=bpy.data.texts.new('Liesmich')
hilfe.write("""Aschflut · Glockenbruch
Die Tiere tragen dieselben lokalen Posen und Gelenkgewichte wie im Spiel.
Die ersten drei Sammlungen enthalten je ein Skelett und ein Nahmodell.
Die ausgeblendeten Fernmodelle von Kolkrabe und Feldhase nutzen dasselbe Skelett.
Beim Raben beginnen die Flügel angelegt. Zwei Formschlüssel bilden die Öffnung ab.
Die Zeitleiste umfasst 18 Sekunden mit 30 Bildern pro Sekunde.
Die drei Tiere stehen zunächst im Atelier. Für den originalen Laufweg den Einfluss
der Transformationseinschränkung am übergeordneten Leerobjekt auf 1 setzen.
Die Spielkoordinaten liegen dann außerhalb der Studiokamera.
Für die Spielbeleuchtung und Materialdetails ist der Unity-Shader Talfauna maßgeblich.
Das Spiel lädt Talfauna.bin. Diese Datei ist eine separat editierbare Arbeitsfassung.
""")
szene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active=objekte[0][0]
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            a=area.spaces.active
            a.overlay.show_overlays=False
            a.shading.type='SOLID';a.shading.color_type='VERTEX';a.shading.show_cavity=True
            a.region_3d.view_perspective='CAMERA'
            a.region_3d.view_camera_zoom=11
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'Talfauna.blend'),compress=True)

