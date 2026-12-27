"""Prüfbilder in Abendsonne. bildszene(objekte) baut Boden, Gras, Himmel; bild(...) rendert mit Cycles auf dem Prozessor."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from baukasten import *
T=ZIEL+'/Texturen/';BODEN=Z+'/Unity-hdrp/Assets/Dorf/Texturen/'
def bildtex(nt,pfad,daten=False,uv=None):
    n=nt.nodes.new('ShaderNodeTexImage');n.image=bpy.data.images.load(pfad,check_existing=True)
    if daten:n.image.colorspace_settings.name='Non-Color'
    if uv:nt.links.new(uv,n.inputs[0])
    return n
def stoff(name,glut=0.,basis=None,uvmass=None):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    if m.use_nodes and m.get('fertig'):return m
    m.use_nodes=True;m['fertig']=1;nt=m.node_tree;nt.nodes.clear();L=nt.links;N=lambda t:nt.nodes.new('ShaderNode'+t);b=(basis or(os.environ.get('DORFZIEL',Z+'/Unity-hdrp/Modelle/dorfgeraet')+'/Texturen/' if name=='dorfgeraet' else T))+name;uv=None
    if uvmass:g=N('NewGeometry');s=N('VectorMath');s.operation='SCALE';s.inputs[3].default_value=1/uvmass;L.new(g.outputs['Position'],s.inputs[0]);uv=s.outputs[0]
    p=b+'_c.png' if os.path.exists(b+'_c.png') else b+'_c.jpg';c=bildtex(nt,p,uv=uv);n=bildtex(nt,b+'_n.jpg',True,uv);k=bildtex(nt,b+'_m.png',True,uv);k.image.alpha_mode='CHANNEL_PACKED';c.image.alpha_mode='CHANNEL_PACKED'
    s=N('SeparateColor');L.new(k.outputs[0],s.inputs[0]);q=N('BsdfPrincipled');o=N('OutputMaterial');L.new(q.outputs[0],o.inputs[0]);x=N('Mix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1;L.new(c.outputs[0],x.inputs[6]);farbe=x.outputs[2]
    if uvmass:x.inputs[7].default_value=(.62,.56,.48,1)
    else:a=N('Attribute');a.attribute_name='Farbe';L.new(a.outputs[0],x.inputs[7])
    ao=N('Mix');ao.data_type='RGBA';ao.blend_type='MULTIPLY';ao.inputs[0].default_value=.6;L.new(farbe,ao.inputs[6]);L.new(s.outputs[1],ao.inputs[7]);L.new(ao.outputs[2],q.inputs['Base Color']);r=N('Math');r.operation='SUBTRACT';r.inputs[0].default_value=1;L.new(k.outputs[1],r.inputs[1]);L.new(r.outputs[0],q.inputs['Roughness']);L.new(s.outputs[0],q.inputs['Metallic'])
    nm=N('NormalMap');nm.inputs[0].default_value=1.0;L.new(n.outputs[0],nm.inputs[1]);L.new(nm.outputs[0],q.inputs['Normal'])
    if name=='haus_klein':L.new(c.outputs[1],q.inputs['Alpha']);e=bildtex(nt,T+'haus_klein_e.jpg');L.new(e.outputs[0],q.inputs['Emission Color']);q.inputs['Emission Strength'].default_value=3.5
    if name=='haus_spuren':
        gt=N('Math');gt.operation='GREATER_THAN';gt.inputs[1].default_value=.45;L.new(c.outputs[1],gt.inputs[0]);L.new(gt.outputs[0],q.inputs['Alpha']);e=bildtex(nt,T+'haus_spuren_e.jpg');L.new(e.outputs[0],q.inputs['Emission Color']);q.inputs['Emission Strength'].default_value=glut*1.25
    if name=='haus_glas':
        e=bildtex(nt,T+'haus_glas_e.jpg');ga=N('Attribute');ga.attribute_name='Farbe';gm=N('Mix');gm.data_type='RGBA';gm.blend_type='MULTIPLY';gm.inputs[0].default_value=1;L.new(e.outputs[0],gm.inputs[6]);L.new(ga.outputs[0],gm.inputs[7]);L.new(gm.outputs[2],q.inputs['Emission Color']);q.inputs['Emission Strength'].default_value=glut;lp=N('LightPath');mx=N('MixShader');tr=N('BsdfTransparent');tr.inputs[0].default_value=(.97,.95,.90,1);mu=N('Math');mu.operation='MULTIPLY';mu.inputs[1].default_value=.95;mx2=N('Math');mx2.operation='MAXIMUM';L.new(lp.outputs['Is Shadow Ray'],mx2.inputs[0]);L.new(lp.outputs['Is Diffuse Ray'],mx2.inputs[1]);L.new(mx2.outputs[0],mu.inputs[0]);L.new(mu.outputs[0],mx.inputs[0]);L.new(q.outputs[0],mx.inputs[1]);L.new(tr.outputs[0],mx.inputs[2]);L.new(mx.outputs[0],o.inputs[0])
    return m
def gras(r,n,verbot,saat=2,hoehe=.42,z0=-.6):
    R=np.random.default_rng(saat);me=[]
    for k in range(5):
        v=[];f=[];uv=[]
        for i in range(26):
            x,y=R.normal(0,.10,2);w=R.uniform(0,6.28);h=hoehe*R.uniform(.45,1.1);b=.005;kn=R.uniform(.08,.4)*h;dx,dy=math.cos(w),math.sin(w);o=len(v)
            for t,q in((0,1),(.5,.8),(1,.05)):c=(x+dx*kn*t*t,y+dy*kn*t*t,h*t*(1-.2*t));v+=[(c[0]-dy*b*q,c[1]+dx*b*q,c[2]),(c[0]+dy*b*q,c[1]-dx*b*q,c[2])]
            f+=[(o,o+1,o+3,o+2),(o+2,o+3,o+5,o+4)]
        m=bpy.data.meshes.new('Gras');m.from_pydata(v,[],f);m.materials.append(grasstoff());me.append(m)
    i=0
    while i<n:
        x,y=R.uniform(-r,r,2);d=nn(x*.25,y*.25,saat)
        if verbot(x,y) or d<R.uniform(-.75,.25):i+=.3;continue
        o=bpy.data.objects.new('Gras',me[int(R.integers(5))]);o.location=(x,y,boden(x,y,z0)-.01);s=R.uniform(.6,1.25);o.scale=(s,s,s*(1+.5*d));o.rotation_euler=(0,0,R.uniform(0,6.28));bpy.context.collection.objects.link(o);i+=1
def grasstoff():
    m=bpy.data.materials.get('gras')
    if m:return m
    m=bpy.data.materials.new('gras');m.use_nodes=True;nt=m.node_tree;q=nt.nodes['Principled BSDF'];i=nt.nodes.new('ShaderNodeObjectInfo');r=nt.nodes.new('ShaderNodeValToRGB');r.color_ramp.elements[0].color=(.17,.15,.045,1);r.color_ramp.elements[1].color=(.42,.31,.12,1);nt.links.new(i.outputs['Random'],r.inputs[0]);nt.links.new(r.outputs[0],q.inputs['Base Color']);q.inputs['Roughness'].default_value=.7;q.inputs['Transmission Weight'].default_value=0;return m
def boden(x,y,z0=-.6):return z0+.10*nn(x*.12,y*.12,3)+.03*nn(x*.7,y*.7)
def szene(verbot=lambda x,y:False,sonne=(-38,9.),grasn=5000,z0=-.6,glut=1.2):
    s=bpy.context.scene;n=90;r=60.;ko=[math.copysign(abs(q)**1.7,q)*r for q in np.linspace(-1,1,n+1)];v=[(x,y,boden(x,y,z0)) for y in ko for x in ko];f=[(j*(n+1)+i,j*(n+1)+i+1,(j+1)*(n+1)+i+1,(j+1)*(n+1)+i) for j in range(n) for i in range(n)];m=bpy.data.meshes.new('Boden');m.from_pydata(v,[],f);m.polygons.foreach_set('use_smooth',[True]*len(f));m.materials.append(stoff('erde',basis=BODEN,uvmass=2.4));bpy.context.collection.objects.link(bpy.data.objects.new('Boden',m))
    if grasn:gras(17,grasn,verbot,z0=z0)
    for k in MAT:stoff(k,glut)
    w=bpy.data.worlds.new('H');s.world=w;w.use_nodes=True;nt=w.node_tree;bg=nt.nodes['Background'];h=nt.nodes.new('ShaderNodeTexSky');h.sky_type='MULTIPLE_SCATTERING';h.sun_disc=False;h.sun_elevation=math.radians(sonne[1]);h.sun_rotation=math.radians(sonne[0]+180);nt.links.new(h.outputs[0],bg.inputs[0]);bg.inputs[1].default_value=.11
    l=bpy.data.lights.new('Sonne','SUN');l.energy=6.5;l.color=(1,.66,.37);l.angle=math.radians(.8);o=bpy.data.objects.new('Sonne',l);bpy.context.collection.objects.link(o);a,e=math.radians(sonne[0]),math.radians(sonne[1]);d=Vector((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)));o.rotation_mode='QUATERNION';o.rotation_quaternion=d.to_track_quat('Z','Y')
    s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.use_denoising=True;s.cycles.denoiser='OPENIMAGEDENOISE';s.cycles.max_bounces=6;s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast';s.render.image_settings.file_format='JPEG';s.render.image_settings.quality=92;s.render.threads_mode='FIXED';s.render.threads=int(os.environ.get('KERNE','12'))
def lampe(p,w,farbe=(1,.60,.28),r=.12):
    l=bpy.data.lights.new('L','POINT');l.energy=w;l.color=farbe;l.shadow_soft_size=r;o=bpy.data.objects.new('L',l);o.location=p;bpy.context.collection.objects.link(o)
def sperre():
    """Höchstens ein Rendern gleichzeitig, auch über mehrere Blender hinweg."""
    import socket,time
    s=socket.socket()
    while True:
        try:s.bind(('127.0.0.1',47913));return s
        except OSError:time.sleep(1)
def bild(pfad,von,nach,brenn=32,gr=(1280,800),proben=48,hell=0.):
    s=bpy.context.scene;c=bpy.data.cameras.new('K');c.lens=brenn;c.clip_start=.02;o=bpy.data.objects.new('K',c);bpy.context.collection.objects.link(o);o.location=von;o.rotation_mode='QUATERNION';o.rotation_quaternion=(Vector(von)-Vector(nach)).to_track_quat('Z','Y');s.camera=o;s.render.resolution_x,s.render.resolution_y=gr;s.render.resolution_percentage=100;s.cycles.samples=proben;s.view_settings.exposure=hell;s.render.filepath=pfad;z=sperre();bpy.ops.render.render(write_still=True);z.close();print('BILD',pfad,flush=True)
