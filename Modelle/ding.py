"""Werkzeugkasten für eigene Modelle (läuft in Blender 5). Ein Ding = Modell, eigene Texturen, Detailstufen, Taschenbild.
Maße in Metern. Blender (x,y,z) wird im Spiel zu (x,z,y): oben ist z, die Schauseite zeigt nach -y.
Alles entsteht aus Formeln in diesem Ordner, es gibt keine fremden Vorlagen."""
import bpy,bmesh,math,json,struct,os,random,hashlib
import numpy as np
from mathutils import Vector,Matrix,Quaternion
WURZEL=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ZIEL=os.path.join(WURZEL,'Resources','Dinge')
PI=math.pi
def lin(h):
    c=[((h>>s)&255)/255 for s in(16,8,0)]
    return tuple(x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4 for x in c)
def weich(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)

# ---------------------------------------------------------------- Formen
class Bau:
    """Sammelt Teile. Jede Ecke trägt lage (Meter im Teil, x längs der Faser) und ton (Zufallswert je Teil)."""
    def __init__(s,saat=1):s.v=[];s.f=[];s.m=[];s.glatt=[];s.lage=[];s.ton=[];s.art=[];s.stoffe=[];s.r=random.Random(saat);s.M=Matrix()
    def stoff(s,n):
        if n not in s.stoffe:s.stoffe.append(n)
        return s.stoffe.index(n)
    def netz(s,v,f,stoff,lage=None,ton=None,glatt=False,detail=0,M=None):
        o=len(s.v);M=s.M@(M or Matrix());t=s.r.random() if ton is None else ton
        s.v+=[M@Vector(p) for p in v];s.lage+=[tuple(p) for p in(lage if lage is not None else v)]
        s.ton+=[t]*len(v);s.art+=[detail]*len(v);k=s.stoff(stoff)
        s.f+=[[i+o for i in q] for q in f];s.m+=[k]*len(f);s.glatt+=[glatt]*len(f)
    def kasten(s,mitte,mass,stoff,dreh=None,fase=.006,seg=1,ton=None,detail=0,ohne=(),wellig=0,keil=None):
        """ohne: weggelassene Seiten, z. B. '-z'. keil: Breitenfaktor (y) am +x-Ende. wellig: unruhige Kanten in Metern."""
        bm=bmesh.new();bmesh.ops.create_cube(bm,size=1)
        for q in bm.verts:q.co=Vector((q.co.x*mass[0],q.co.y*mass[1],q.co.z*mass[2]))
        weg=[f for f in bm.faces if any(f.normal['xyz'.index(o[1])]*(1 if o[0]=='+' else -1)>.9 for o in ohne)]
        if weg:bmesh.ops.delete(bm,geom=weg,context='FACES_ONLY')
        if fase>0:bmesh.ops.bevel(bm,geom=[e for e in bm.edges if not e.is_boundary],offset=min(fase,min(mass)*.45),segments=seg,affect='EDGES',profile=.6)
        if wellig>0:
            for q in bm.verts:q.co+=Vector([s.r.uniform(-1,1)*wellig for _ in range(3)])
        if keil:
            for q in bm.verts:q.co.y*=1+(keil-1)*(q.co.x/mass[0]+.5)
        bm.verts.index_update();v=[q.co.copy() for q in bm.verts];f=[[q.index for q in a.verts] for a in bm.faces];bm.free()
        ax=int(np.argmax(mass));tausch=[(0,1,2),(1,0,2),(2,0,1)][ax]
        lage=[(p[tausch[0]],p[tausch[1]],p[tausch[2]]) for p in v]
        M=Matrix.Translation(mitte)@((dreh.to_matrix().to_4x4()) if dreh else Matrix())
        s.netz(v,f,stoff,lage,ton,seg>1,detail,M)
    def balken(s,a,b,breite,hoehe,stoff,oben=(0,0,1),**k):
        a,b=Vector(a),Vector(b);d=b-a;x=d.normalized();u=Vector(oben);y=u.cross(x)
        if y.length<1e-4:y=Vector((0,1,0)).cross(x)
        y.normalize();z=x.cross(y)
        s.kasten((a+b)/2,(d.length,breite,hoehe),stoff,Matrix((x,y,z)).transposed().to_quaternion(),**k)
    def flaeche(s,fn,nu,nv,stoff,rund=False,lage=None,glatt=True,**k):
        """fn(u,v) mit u,v in 0..1. rund: u schließt sich. Die Naht behält eigene Lagewerte."""
        v=[fn(i/nu,j/nv) for j in range(nv+1) for i in range(nu+1)]
        lg=[lage(i/nu,j/nv) if lage else (i/nu,j/nv,0) for j in range(nv+1) for i in range(nu+1)]
        w=nu+1;f=[[j*w+i,j*w+i+1,(j+1)*w+i+1,(j+1)*w+i] for j in range(nv) for i in range(nu)]
        s.netz(v,f,stoff,lg,glatt=glatt,**k)
    def dreh(s,profil,stoff,n=32,**k):
        L=[0]
        for a,b in zip(profil,profil[1:]):L.append(L[-1]+math.dist(a,b))
        m=len(profil)-1
        def fn(u,v):
            r,z=profil[round(v*m)];a=u*2*PI;return(r*math.cos(a),r*math.sin(a),z)
        rm=max(p[0] for p in profil)
        s.flaeche(fn,n,m,stoff,lage=lambda u,v:(u*2*PI*rm,L[round(v*m)],0),**k)
    def rohr(s,punkte,radius,stoff,n=8,rund=False,flach=1,**k):
        P=[Vector(p) for p in punkte];m=len(P)-1;R=radius if callable(radius) else(lambda t:radius)
        T=[((P[(i+1)%m] if rund and i>=m else P[min(i+1,m)])-(P[i-1] if i else(P[m-1] if rund else P[0]))).normalized() for i in range(m+1)]
        q=T[0].orthogonal().normalized();rahmen=[]
        for t in T:q=(q-t*q.dot(t)).normalized();rahmen.append((q.copy(),t.cross(q)))
        L=sum((P[i+1]-P[i]).length for i in range(m))
        def fn(u,v):
            i=round(v*m);a=u*2*PI;x,y=rahmen[i];r=R(i/m);return P[i]+x*math.cos(a)*r+y*math.sin(a)*r*flach
        s.flaeche(fn,n,m,stoff,lage=lambda u,v:(v*L,u*2*PI*R(.5),0),**k)
    def kugel(s,mitte,r,stoff,n=12,stauch=(1,1,1),**k):
        def fn(u,v):
            a,b=u*2*PI,(v-.5)*PI;return(mitte[0]+r*stauch[0]*math.cos(b)*math.cos(a),mitte[1]+r*stauch[1]*math.cos(b)*math.sin(a),mitte[2]+r*stauch[2]*math.sin(b))
        s.flaeche(fn,n,max(4,n//2),stoff,lage=lambda u,v:(u*r*6,v*r*3,0),**k)
    def objekt(s,name):
        me=bpy.data.meshes.new(name);me.from_pydata([tuple(p) for p in s.v],[],s.f);me.update()
        for n,typ,w in(('lage','FLOAT_VECTOR',s.lage),('ton','FLOAT',s.ton),('art','FLOAT',s.art)):
            a=me.attributes.new(n,typ,'POINT');a.data.foreach_set('vector' if typ=='FLOAT_VECTOR' else 'value',np.array(w,dtype=np.float32).ravel())
        for n in s.stoffe:me.materials.append(STOFFE[n]())
        me.polygons.foreach_set('material_index',s.m);me.polygons.foreach_set('use_smooth',s.glatt)
        bm=bmesh.new();bm.from_mesh(me)
        bmesh.ops.dissolve_degenerate(bm,dist=1e-6,edges=bm.edges)
        # Normalen je zusammenhängendem Teil nach außen, offene Flächen behalten ihre Richtung
        zu=set()
        for f in bm.faces:
            if f in zu:continue
            insel=[f];zu.add(f)
            for g in insel:
                for e in g.edges:
                    for h in e.link_faces:
                        if h not in zu:zu.add(h);insel.append(h)
            if all(len(e.link_faces)==2 for g in insel for e in g.edges):bmesh.ops.recalc_face_normals(bm,faces=insel)
        bmesh.ops.triangulate(bm,faces=bm.faces,quad_method='SHORT_EDGE');bm.to_mesh(me);bm.free()
        o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);return o

# ---------------------------------------------------------------- Stoffe
class K:
    """Knappe Schreibweise für Knotenbäume. Rechenwerte sind Buchsen oder Zahlen."""
    def __init__(s,nt):s.nt=nt;s.l=nt.links
    def n(s,typ,ein=(),**eig):
        k=s.nt.nodes.new('ShaderNode'+typ)
        for a,b in eig.items():setattr(k,a,b)
        for i,w in(ein.items() if isinstance(ein,dict) else enumerate(ein)):
            if w is None:continue
            b=k.inputs[i]
            if isinstance(w,bpy.types.NodeSocket):s.l.new(w,b)
            elif isinstance(w,(tuple,list)) and b.type=='RGBA' and len(w)==3:b.default_value=(*w,1)
            else:b.default_value=w
        return k
    def r(s,op,a,b=None,c=None,klemm=False):return s.n('Math',[a,b,c],operation=op,use_clamp=klemm).outputs[0]
    def mal(s,a,b):return s.r('MULTIPLY',a,b)
    def plus(s,a,b):return s.r('ADD',a,b)
    def stufe(s,x,a,b,c=0,d=1):
        k=s.n('MapRange',{0:x,1:a,2:b,3:c,4:d},interpolation_type='SMOOTHSTEP');return k.outputs[0]
    def misch(s,f,a,b,art='MIX'):
        k=s.nt.nodes.new('ShaderNodeMix');k.data_type='RGBA';k.blend_type=art
        for i,w in((0,f),(6,a),(7,b)):
            if isinstance(w,bpy.types.NodeSocket):s.l.new(w,k.inputs[i])
            else:k.inputs[i].default_value=(*w,1) if isinstance(w,(tuple,list)) and len(w)==3 else w
        return k.outputs[2]
    def rausch(s,p,skala,det=4,rau=.55,verz=0):return s.n('TexNoise',{'Vector':p,'Scale':skala,'Detail':det,'Roughness':rau,'Distortion':verz}).outputs[0]
    def streck(s,p,f,ver=None):
        q=s.n('VectorMath',[p,f],operation='MULTIPLY').outputs[0]
        return s.n('VectorMath',[q,ver],operation='ADD').outputs[0] if ver is not None else q
    def attr(s,n):return s.n('Attribute',attribute_name=n)
STOFFE={}
def bild_aus(name,feld):
    """Gezeichnetes Relief (0..1) als Bild, Zeile 0 liegt unten."""
    h,w=feld.shape;im=bpy.data.images.new(name,w,h,float_buffer=True,is_data=True)
    a=np.ones((h,w,4),np.float32);a[...,:3]=feld[...,None];im.pixels.foreach_set(a.ravel());im.update();return im
def stoff(name,grund,zweit,art,rau=.8,metall=0.,kante=None,kante_k=.5,schmutz=(.02,.014,.01),schmutz_k=.6,relief=.001,
          mass=1.,rund=.004,ton=.25,muster=None,glut=None,zusatz=None,weite=.05,alter=None):
    """art: holz stein putz metall leder leinen tuch glatt. muster=(Feld,Bereich(x0,y0,x1,y1),Tiefe m,Farbe|None,Metall|None).
    glut: Farbe, wo das Muster leuchtet. zusatz(k,farbe,rau,hoehe,lage,welt)->(farbe,rau,hoehe). alter: (Farbe,Stärke) großflächig."""
    def neu():
        m=bpy.data.materials.get(name)
        if m:return m
        m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();k=K(nt)
        lage=k.attr('lage').outputs['Vector'];t=k.attr('ton').outputs['Fac'];welt=k.n('TexCoord').outputs['Object']
        ver=k.n('CombineXYZ',[k.mal(t,17.3),k.mal(t,9.1),k.mal(t,5.7)]).outputs[0]
        L=k.streck(lage,(mass,)*3,ver);W=k.streck(welt,(mass,)*3)
        h=0.5;f=0.5;R=rau;M=metall
        if art=='holz':
            fas=k.rausch(k.streck(L,(3,90,90)),1,6,.62,.3);ring=k.rausch(k.streck(L,(1.1,26,26)),1,3,.5,1.4)
            riss=k.stufe(k.rausch(k.streck(L,(2.2,60,60)),1,2,.4),.33,.27)
            f=k.plus(k.mal(fas,.55),k.mal(ring,.5));h=k.r('SUBTRACT',f,k.mal(riss,.9));f=k.r('SUBTRACT',f,k.mal(riss,.45))
        elif art=='stein':
            a=k.rausch(L,9,8,.62);b=k.rausch(L,55,5,.6);f=k.plus(k.mal(a,.65),k.mal(b,.35));h=k.plus(k.mal(a,.7),k.mal(b,.3))
        elif art=='putz':
            a=k.rausch(W,1.6,6,.6);b=k.rausch(W,34,5,.6);z=k.rausch(k.streck(W,(1,1,.35)),7,4,.5)
            f=k.plus(k.mal(a,.6),k.mal(b,.4));h=k.plus(k.mal(z,.7),k.mal(b,.3))
        elif art=='metall':
            z=k.n('TexVoronoi',{'Vector':L,'Scale':70},feature='SMOOTH_F1').outputs[0]
            kr=k.rausch(k.streck(L,(40,900,900)),1,3,.6);a=k.rausch(L,30,5,.6)
            f=k.plus(k.mal(a,.7),k.mal(kr,.3));h=k.plus(k.mal(z,.8),k.mal(kr,.08));R=k.plus(rau-.11,k.mal(f,.22))
        elif art=='leder':
            z=k.n('TexVoronoi',{'Vector':L,'Scale':420},feature='F1').outputs[0];a=k.rausch(L,22,6,.6,.6)
            f=k.plus(k.mal(a,.8),k.mal(z,.25));h=k.plus(k.mal(z,.4),k.mal(a,.7));R=k.plus(rau-.14,k.mal(a,.28))
        elif art=='leinen':
            s=k.n('SeparateXYZ',[L]).outputs
            def faden(x,y):
                w=k.rausch(k.streck(L,(9,160,9) if x is s[0] else(160,9,9)),1,2,.5)
                return k.mal(k.r('ABSOLUTE',k.r('SINE',k.plus(k.mal(x,900),k.mal(w,3)))),k.plus(.45,w))
            wb=k.r('MAXIMUM',faden(s[0],s[1]),faden(s[1],s[0]));a=k.rausch(L,7,5,.6)
            f=k.plus(k.mal(wb,.45),k.mal(a,.5));h=k.plus(k.mal(wb,.35),k.mal(a,.5))
        elif art=='tuch': # Leinen ohne Fadenraster: Fäden unter 4 Pixeln werden beim Backen zu Punkten. Nur ungleiche Garne in beiden Richtungen, Knötchen, Falten; feine Bindung kommt aus der Feinkarte
            q=k.streck(lage,(1,1,1),ver);kette=k.rausch(k.streck(q,(7,120,7)),1,3,.55);schuss=k.rausch(k.streck(q,(120,7,7),(3.7,1.3,0)),1,3,.55)
            a=k.rausch(q,7,5,.6);knoten=k.stufe(k.rausch(k.streck(q,(30,110,30),(8,2,0)),1,2,.5),.66,.76);knitter=k.stufe(k.r('ABSOLUTE',k.plus(k.rausch(q,9,3,.5,1.2),-.5)),.05,.0)
            g=k.plus(k.mal(kette,.5),k.mal(schuss,.5));f=k.plus(k.plus(k.mal(g,.55),k.mal(a,.45)),k.mal(knoten,.10));h=k.r('SUBTRACT',k.plus(k.plus(k.mal(g,.45),k.mal(a,.5)),k.mal(knoten,.18)),k.mal(knitter,.22))
        elif art=='glatt':
            a=k.rausch(L,12,3,.5);f=a;h=k.mal(a,.1)
        c=k.misch(k.stufe(f,.28,.72),grund,zweit)
        c=k.misch(1,c,k.n('CombineColor',[k.plus(1-ton/2,k.mal(t,ton))]*3).outputs[0],'MULTIPLY')
        if alter:c=k.misch(k.mal(k.stufe(k.rausch(W,2.3/mass,5,.6),.46,.68),alter[1]),c,alter[0])
        if zusatz:c,R,h=zusatz(k,c,R,h,lage,welt)
        tief=k.mal(h,relief);E=None
        if muster:
            feld,(x0,y0,x1,y1),mt,mf,mm=muster
            tex=k.n('TexImage',[k.streck(lage,(1/(x1-x0),1/(y1-y0),0),(-x0/(x1-x0),-y0/(y1-y0),0))],image=bild_aus(name+' Muster',feld),extension='EXTEND',interpolation='Cubic').outputs[0]
            g=k.n('SeparateColor',[tex]).outputs[0];tief=k.plus(tief,k.mal(g,mt))
            if mf:c=k.misch(g,c,mf)
            if mm is not None:M=k.plus(k.mal(g,mm),k.mal(k.r('SUBTRACT',1,g),metall))
            if glut:E=g
        N=k.n('NewGeometry').outputs['Normal'];kant=k.n('Bevel',{0:rund},samples=6).outputs[0]
        ab=k.stufe(k.n('VectorMath',[N,kant],operation='DOT_PRODUCT').outputs['Value'],.985,.80)
        ao=k.n('AmbientOcclusion',{'Distance':weite},samples=8).outputs['AO']
        dreck=k.mal(k.stufe(k.r('SUBTRACT',ao,k.mal(f,.25)),.72,.18),schmutz_k)
        c=k.misch(dreck,c,schmutz);R=k.r('ADD',R,k.mal(dreck,.25),klemm=True)
        if kante:
            e=k.mal(k.r('MULTIPLY',ab,k.stufe(f,.2,.6)),kante_k);c=k.misch(e,c,kante);R=k.r('SUBTRACT',R,k.mal(e,.12 if metall>.3 else 0),klemm=True)
        if metall>.3:M=k.r('SUBTRACT',M,k.mal(dreck,.55),klemm=True)
        bump=k.n('Bump',{'Strength':1,'Distance':1,'Height':tief,'Normal':kant}).outputs[0]
        bs=k.n('BsdfPrincipled',{'Base Color':c,'Roughness':R,'Metallic':M,'Normal':bump})
        aus=k.n('OutputMaterial',[bs.outputs[0]]);aus.name='Aus'
        ef=k.n('Emission',{'Color':c});ef.name='Farbe'
        if E is None:E=0.
        ew=k.n('Emission',{'Color':k.n('CombineColor',[ao,R,M]).outputs[0]});ew.name='Werk'
        eg=k.n('Emission',{'Color':k.n('CombineColor',[E,E,E]).outputs[0]});eg.name='Glut'
        bs.name='Voll';return m
    STOFFE[name]=neu
def schalte(was):
    for m in bpy.data.materials:
        if m.node_tree and 'Aus' in m.node_tree.nodes and was in m.node_tree.nodes:m.node_tree.links.new(m.node_tree.nodes[was].outputs[0],m.node_tree.nodes['Aus'].inputs[0])

# ---------------------------------------------------------------- Backen, Stufen, Ausgabe
def nur(*os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_:o.select_set(True)
    bpy.context.view_layer.objects.active=os_[-1]
def abwickeln(o,rand=.004,winkel=60):
    nur(o);o.data.uv_layers.new(name='UV');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(winkel),island_margin=rand,area_weight=.2,correct_aspect=True,scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
def zyklen(spp):
    s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=spp;s.cycles.use_denoising=False
    s.render.threads_mode='FIXED';s.render.threads=max(4,(os.cpu_count() or 8)//2);return s
def backe(ziel,quellen,groesse,ordner,zusatz=''):
    """quellen None: Stoffe des Ziels selbst, sonst Strahlen auf die feinen Modelle."""
    out={};s=zyklen(8);s.render.bake.margin=max(4,groesse//128);s.render.bake.use_clear=True
    eigen=quellen is None
    if not eigen:
        m=bpy.data.materials.new('Backziel '+ziel.name);m.use_nodes=True;ziel.data.materials.clear();ziel.data.materials.append(m)
        ziel.data.polygons.foreach_set('material_index',[0]*len(ziel.data.polygons))
    s.render.bake.use_selected_to_active=not eigen;s.render.bake.cage_extrusion=.10;s.render.bake.max_ray_distance=.45
    for was,typ,spp in(('Farbe','EMIT',8),('Voll','NORMAL',8),('Werk','EMIT',24),('Glut','EMIT',4)):
        im=bpy.data.images.new(f'{ziel.name} {was}',groesse,groesse,alpha=False,is_data=was!='Farbe')
        for m in ziel.data.materials:
            n=m.node_tree.nodes.get('Bild') or m.node_tree.nodes.new('ShaderNodeTexImage');n.name='Bild';n.image=im;m.node_tree.nodes.active=n
        schalte(was);s.cycles.samples=spp;nur(*([] if eigen else quellen),ziel);bpy.ops.object.bake(type=typ);
        a=np.empty(groesse*groesse*4,np.float32);im.pixels.foreach_get(a);out[was]=a.reshape(groesse,groesse,4)
    schalte('Voll')
    out['Werk'][...,3]=out['Glut'][...,0]
    ist=out['Werk'][...,0]
    d=os.path.join(ZIEL,ordner);os.makedirs(d,exist_ok=True)
    for was,datei in(('Farbe','farbe'),('Voll','relief'),('Werk','werk')):sichere(out[was],os.path.join(d,datei+zusatz+'.png'),was=='Farbe',was=='Werk')
    print('gebacken',ordner+zusatz,groesse,'AO',round(float(ist.mean()),3),flush=True)
def sichere(a,pfad,srgb,alpha):
    h,w=a.shape[:2];im=bpy.data.images.new('Ausgabe',w,h,alpha=True,is_data=not srgb);im.alpha_mode='CHANNEL_PACKED'
    b=a.copy()
    if not alpha:b[...,3]=1
    im.pixels.foreach_set(b.ravel());im.file_format='PNG';im.filepath_raw=pfad
    s=bpy.context.scene;im.save();bpy.data.images.remove(im)
def stufe(o,name,dreiecke):
    q=o.copy();q.data=o.data.copy();q.name=name;bpy.context.collection.objects.link(q)
    n=len(q.data.polygons);md=q.modifiers.new('Weniger','DECIMATE');md.ratio=min(1,dreiecke/n);md.use_collapse_triangulate=True
    dg=bpy.context.evaluated_depsgraph_get();me=bpy.data.meshes.new_from_object(q.evaluated_get(dg));q.modifiers.clear();q.data=me;return q
def packe(o):
    """Netz eines Objekts als Puffer im Achsenkreuz des Spiels."""
    me=o.data;me.calc_tangents(uvmap=me.uv_layers[0].name);n=len(me.loops)
    def hol(q,a,k,d=np.float32):
        x=np.empty(len(q)*k,d);q.foreach_get(a,x);return x.reshape(-1,k)
    ecke=hol(me.loops,'vertex_index',1,np.int32)[:,0];M=np.array(o.matrix_world)[:3]
    co=hol(me.vertices,'co',3);co=(co@M[:,:3].T+M[:,3])[ecke];no=hol(me.corner_normals,'vector',3);ta=hol(me.loops,'tangent',3);vz=hol(me.loops,'bitangent_sign',1)
    uv=hol(me.uv_layers[0].data,'uv',2);t=hol(me.attributes['lage'].data,'vector',3)[ecke] if 'lage' in me.attributes else co*0
    art=hol(me.attributes['art'].data,'value',1)[ecke] if 'art' in me.attributes else vz*0
    f=[0,2,1];alles=np.concatenate([co[:,f],no[:,f],ta[:,f],-vz,uv,t[:,:2],art],1).astype(np.float32)
    ein,idx=np.unique(np.round(alles,5),axis=0,return_inverse=True);idx=idx.reshape(-1,3)[:,[0,2,1]].astype(np.int32)
    return ein.astype(np.float32),idx
def schreibe(ordner,stufen,kopf):
    """stufen: Liste je Stufe von (Teilname, Objekt, Texturzusatz). Format: Länge, JSON, Puffer (15 Werte je Ecke, dann Dreiecke)."""
    daten=b'';liste=[]
    for st in stufen:
        teile=[]
        for name,o,tex in st:
            v,i=packe(o);p=v[:,:3]
            teile.append(dict(name=name,textur=tex,ecken=len(v),dreiecke=len(i),versatz=len(daten)));daten+=v.tobytes()+i.tobytes()
        liste.append(dict(teile=teile))
    alle=np.concatenate([packe(o)[0][:,:3] for _,o,_ in stufen[0]]);kopf=dict(kopf,stufen=liste,min=alle.min(0).tolist(),max=alle.max(0).tolist())
    j=json.dumps(kopf,ensure_ascii=False).encode();j+=b' '*(-len(j)%4)
    open(os.path.join(ZIEL,ordner,'netz.bytes'),'wb').write(struct.pack('<i',len(j))+j+daten)
    print('Netz',ordner,[sum(t['dreiecke'] for t in s['teile']) for s in liste],'Dreiecke',[round(b-a,3) for a,b in zip(kopf['min'],kopf['max'])],flush=True)
def fertigstoff(ordner,zusatz=''):
    """Der gebackene Stoff, mit dem auch das Taschenbild entsteht: genau die Texturen des Spiels."""
    m=bpy.data.materials.new('Fertig '+ordner+zusatz);m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();k=K(nt);d=os.path.join(ZIEL,ordner)
    def tex(n,daten):
        im=bpy.data.images.load(os.path.join(d,n+zusatz+'.png'),check_existing=False);im.alpha_mode='CHANNEL_PACKED'
        if daten:im.colorspace_settings.name='Non-Color'
        return k.n('TexImage',image=im)
    f=tex('farbe',False).outputs[0];w=tex('werk',True);s=k.n('SeparateColor',[w.outputs[0]]).outputs
    b=k.n('BsdfPrincipled',{'Base Color':k.misch(.6,f,k.n('CombineColor',[s[0]]*3).outputs[0],'MULTIPLY'),'Roughness':s[1],'Metallic':s[2],'Normal':k.n('NormalMap',{'Color':tex('relief',True).outputs[0]}).outputs[0],
      'Emission Color':f,'Emission Strength':k.mal(w.outputs[1],3)})
    k.n('OutputMaterial',[b.outputs[0]]);return m
def taschenbild(ordner,objekte,blick,rolle=0,groesse=256,name='bild',hell=1.,fuell=1.12):
    """Freigestelltes Bild des fertigen Modells. blick: Richtung vom Ding zur Kamera."""
    s=zyklen(96);s.cycles.use_denoising=True;s.render.film_transparent=True;s.render.resolution_x=s.render.resolution_y=groesse*2;s.render.resolution_percentage=100
    s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
    for o in bpy.data.objects:o.hide_render=o not in objekte
    P=np.concatenate([np.array([o.matrix_world@v.co for v in o.data.vertices]) for o in objekte]);mitte=(P.min(0)+P.max(0))/2
    r=Vector(blick).normalized();q=r.to_track_quat('Z','Y')@Quaternion((0,0,1),rolle);X,Y=q@Vector((1,0,0)),q@Vector((0,1,0))
    a,b=P@np.array(X),P@np.array(Y);mitte=Vector(mitte);g=max(np.ptp(a),np.ptp(b));mitte+=X*((a.min()+a.max())/2-mitte.dot(X))+Y*((b.min()+b.max())/2-mitte.dot(Y))
    c=bpy.data.cameras.new('Bild');c.type='ORTHO';c.ortho_scale=g*fuell;c.clip_start=g*.01;c.clip_end=g*20
    co=bpy.data.objects.new('Bild',c);bpy.context.collection.objects.link(co);co.location=mitte+r*g*4;co.rotation_mode='QUATERNION';co.rotation_quaternion=q;s.camera=co
    lampen=[]
    for lage,kraft,farbe,gr in(((-1.6,1.9,2.2),30,(1,.90,.76),1.3),((2.2,.3,1.2),11,(.62,.76,1),1.8),((.6,-1.5,-1.6),20,(1,.62,.36),1.),((.2,2.4,-.6),16,(.9,.95,1),1.)):
        l=bpy.data.lights.new('L','AREA');l.energy=kraft*g*g*hell;l.color=farbe;l.size=g*gr;lo=bpy.data.objects.new('L',l);bpy.context.collection.objects.link(lo)
        p=X*lage[0]+Y*lage[1]+r*lage[2];lo.location=mitte+p*g;lo.rotation_mode='QUATERNION';lo.rotation_quaternion=p.to_track_quat('Z','Y');lampen.append(lo)
    # Umgebung zum Spiegeln: heller Himmel, warmer Horizont, dunkler Boden (im Blickfeld des Bildes ausgerichtet)
    w=bpy.data.worlds.new('Umgebung');s.world=w;w.use_nodes=True;w.node_tree.nodes.clear();k=K(w.node_tree)
    z=k.n('VectorMath',[k.n('TexCoord').outputs['Generated'],tuple(Y)],operation='DOT_PRODUCT').outputs['Value']
    c1=k.misch(k.stufe(z,-.7,-.12),(.07,.055,.045),(.62,.47,.34));c1=k.misch(k.stufe(z,.08,.75),c1,(.60,.72,.92))
    k.n('OutputWorld',[k.n('Background',{0:c1,1:.95*hell}).outputs[0]]);s.view_settings.exposure=.55
    roh=os.path.join(bpy.app.tempdir,'bild.png');s.render.filepath=roh;s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA';bpy.ops.render.render(write_still=True)
    im=bpy.data.images.load(roh);im.scale(groesse,groesse);im.filepath_raw=os.path.join(ZIEL,ordner,name+'.png');im.file_format='PNG';im.save()
    for o in lampen+[co]:bpy.data.objects.remove(o)
    for o in bpy.data.objects:o.hide_render=False
