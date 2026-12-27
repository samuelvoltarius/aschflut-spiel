# Kleidung des Manns mit Hut: weites Hemd, Weste, Hose. Blender 5, Stoffrechnung in der Standhaltung.
# blender -b --factory-startup -P stoff.py -- HALTUNG.npz ZIEL.npz
import bpy,bmesh,sys,math,numpy as np,time
from mathutils import Vector
from mathutils.bvhtree import BVHTree
a=sys.argv[sys.argv.index('--')+1:];d=np.load(a[0]);rng=np.random.default_rng(7)
nam=list(d['namen']);J=d['gelenk'];c0=d['p13'].mean(0)*[1,0,1]
q=J[nam.index('thigh_r')]-J[nam.index('thigh_l')];q[1]=0;q/=np.linalg.norm(q)
# Achsen: x = rechts der Figur, y = nach hinten, z = oben (Blender)
vorn=np.cross(q,[0,1,0]);
kopf=J[nam.index('ball_l')]+J[nam.index('ball_r')]-J[nam.index('foot_l')]-J[nam.index('foot_r')]
if vorn@kopf<0:vorn=-vorn
A=np.stack([q,-vorn,[0,1,0]]);hin=lambda p:(p-c0)@A.T;her=lambda p:p@A+c0
print('Haendig',np.linalg.det(A))
bpy.ops.wm.read_factory_settings(use_empty=True);S=bpy.context.scene
G={n:hin(J[i]) for i,n in enumerate(nam)}
def netz(name,p,f,ob=True):
    m=bpy.data.meshes.new(name);m.from_pydata([tuple(x) for x in p],[],[tuple(int(k) for k in x) for x in f]);m.validate();o=bpy.data.objects.new(name,m);S.collection.objects.link(o);return o
P=hin(d['p13']);T=[d['t13_%d'%i] for i in range(3)]
W=d['w13'] # Punkt x Gelenk
def teil(name,tri,sub):
    k=np.unique(tri);neu=np.full(len(P),-1);neu[k]=np.arange(len(k));o=netz(name,P[k],neu[tri])
    bm=bmesh.new();bm.from_mesh(o.data);l=bm.verts.layers.int.new('alt')
    for v,i in zip(bm.verts,k):v[l]=int(i)
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0004);bmesh.ops.join_triangles(bm,faces=bm.faces,angle_face_threshold=.7,angle_shape_threshold=.9)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(o.data);bm.free();return o
def np_v(o):v=np.empty(len(o.data.vertices)*3,'f4');o.data.vertices.foreach_get('co',v);return v.reshape(-1,3).astype(float)
def np_n(o):v=np.empty(len(o.data.vertices)*3,'f4');o.data.vertices.foreach_get('normal',v);return v.reshape(-1,3).astype(float)
def setze(o,p):o.data.vertices.foreach_set('co',np.asarray(p,'f4').ravel());o.data.update()
def kanten(o):e=np.empty(len(o.data.edges)*2,'i4');o.data.edges.foreach_get('vertices',e);return e.reshape(-1,2)
def glatt(o,x,n,fest=None):
    e=kanten(o);z=np.bincount(e.ravel(),minlength=len(x)).astype(float);y=x.copy()
    for _ in range(n):
        s=np.zeros_like(y);np.add.at(s,e[:,0],y[e[:,1]]);np.add.at(s,e[:,1],y[e[:,0]]);t=s/np.maximum(z,1).reshape((-1,)+(1,)*(y.ndim-1));y=.5*y+.5*t
        if fest is not None:y[fest]=x[fest]
    return y
def fein(o,n):
    bpy.context.view_layer.objects.active=o;m=o.modifiers.new('s','SUBSURF');m.levels=n;m.boundary_smooth='PRESERVE_CORNERS';bpy.ops.object.modifier_apply(modifier='s')
koerper=teil('koerper',np.concatenate(T),0);bpy.context.view_layer.update()
KB=BVHTree.FromObject(koerper,bpy.context.evaluated_depsgraph_get())
def nach_aussen(p,ab,baum=KB):
    # haelt Punkte mindestens ab vor der Haut
    r=p.copy()
    for i,x in enumerate(p):
        o,n,f,s=baum.find_nearest(Vector(x))
        if o is None:continue
        k=(Vector(x)-o).dot(n);
        if k<ab:r[i]=np.array(o)+np.array(n)*ab
    return r
def rechne(o,pin,bilder,stoffe,wuchs,kollider,masse=.25,biegung=.4,zug=12,selbst=True):
    g=o.vertex_groups.new(name='pin')
    for i in np.nonzero(pin>0)[0]:g.add([int(i)],float(pin[i]),'REPLACE')
    for k,dicke in kollider:
        if not k.collision or not any(m.type=='COLLISION' for m in k.modifiers):k.modifiers.new('k','COLLISION')
        k.collision.thickness_outer=dicke;k.collision.thickness_inner=.02;k.collision.cloth_friction=14;k.collision.damping=.4
    m=o.modifiers.new('c','CLOTH');s=m.settings;s.vertex_group_mass='pin';s.quality=9;s.mass=masse;s.air_damping=2.5
    s.tension_stiffness=s.compression_stiffness=zug;s.shear_stiffness=zug*.35;s.bending_stiffness=biegung;s.tension_damping=s.compression_damping=6;s.bending_damping=.6;s.shrink_min=-wuchs;s.shrink_max=-wuchs
    c=m.collision_settings;c.collision_quality=4;c.distance_min=.003;c.use_self_collision=selbst;c.self_distance_min=.003;c.self_friction=6
    m.point_cache.frame_start=1;m.point_cache.frame_end=bilder;S.frame_end=bilder;t=time.time()
    for f in range(1,bilder+1):S.frame_set(f)
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());v=np.empty(len(e.data.vertices)*3,'f4');e.data.vertices.foreach_get('co',v);v=v.reshape(-1,3).astype(float)
    o.modifiers.remove(m);S.frame_set(1);print(o.name,'Punkte',len(v),'gerechnet %.0f s'%(time.time()-t),'groesster Weg %.3f'%np.linalg.norm(v-np_v(o),axis=1).max(),flush=True);setze(o,v)
    for k,_ in kollider:
        for x in [x for x in k.modifiers if x.type=='COLLISION']:k.modifiers.remove(x)
def rand(o):
    bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table();offen=[e for e in bm.edges if len(e.link_faces)==1];nb={}
    for e in offen:
        x,y=e.verts[0].index,e.verts[1].index;nb.setdefault(x,[]).append(y);nb.setdefault(y,[]).append(x)
    rest=set(nb);l=[]
    while rest:
        r=[rest.pop()]
        while True:
            w=[x for x in nb[r[-1]] if x in rest]
            if not w:break
            r.append(w[0]);rest.discard(w[0])
        l.append(r)
    bm.free();return l
# Gelenkgewichte als Vertexgruppen, damit das Verfeinern sie mitnimmt
def gewichte(o,X):
    for i,n in enumerate(nam):
        k=np.nonzero(X[:,i]>1e-4)[0]
        if len(k):
            g=o.vertex_groups.new(name='J'+n)
            for v in k:g.add([int(v)],float(X[v,i]),'REPLACE')
def lies_gewichte(o):
    X=np.zeros((len(o.data.vertices),len(nam)));k={g.index:nam.index(g.name[1:]) for g in o.vertex_groups if g.name[0]=='J'}
    for v in o.data.vertices:
        for g in v.groups:
            if g.group in k:X[v.index,k[g.group]]=g.weight
    return X/np.maximum(X.sum(1,keepdims=True),1e-6)
def alt(o):
    x=np.empty(len(o.data.vertices),'i4');o.data.attributes['alt'].data.foreach_get('value',x);return x
def naechste(p,k,n=4):
    "Gewichte der naechsten Koerperpunkte k"
    D=((p[:,None]-P[k][None])**2).sum(2);i=np.argpartition(D,n,1)[:,:n];w=1/(np.take_along_axis(D,i,1)+1e-5);w/=w.sum(1,keepdims=True);return (W[k][i]*w[:,:,None]).sum(1)
MX,MY=0.,.045
def huelle(th,z):
    "Abstand der Koerperoberflaeche von der Mitte in Richtung th auf Hoehe z"
    r=Vector((math.cos(th),math.sin(th),0));o,n,f,s=KB.ray_cast(Vector((MX,MY,z))+r*.6,-r,.6);return .6-s if o else 0
armg=[i for i,n in enumerate(nam) if any(n.startswith(x) for x in('upperarm','lowerarm','hand','fore_twist','arm_twist','thumb','index'))]
def sl(a,b,x):t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def schoss(o,ring,tiefe,reihen,luft,weit):
    "haengt an den unteren Rand einen Schoss, der ueber die Huefte faellt"
    bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table();r=[bm.verts[i] for i in ring];z0=np.mean([v.co.z for v in r]);neu=[]
    th=[math.atan2(v.co.y-MY,v.co.x-MX) for v in r];h=[0]*len(r);vor=r
    for k in range(1,reihen+1):
        f=k/reihen;nr=[]
        for i,v in enumerate(r):
            z=v.co.z+(z0-tiefe-v.co.z)*f;h[i]=max(h[i],huelle(th[i],z),huelle(th[i],z+.02))
        g=[max(h[(i+j)%len(h)] for j in(-1,0,1)) for i in range(len(h))];g=[(g[i-1]+2*g[i]+g[(i+1)%len(g)])/4 for i in range(len(g))]
        for i,v in enumerate(r):
            z=v.co.z+(z0-tiefe-v.co.z)*f;R=max(g[i]+luft+weit*f,math.hypot(v.co.x-MX,v.co.y-MY));nr.append(bm.verts.new((MX+R*math.cos(th[i]),MY+R*math.sin(th[i]),z)))
        for i in range(len(r)):j=(i+1)%len(r);bm.faces.new((vor[i],vor[j],nr[j],nr[i]))
        vor=nr
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(o.data);bm.free()
GURT=1.005
aus={}
def sichern(o,name,uv):
    m=o.data;f=[list(x.vertices) for x in m.polygons];aus[name+'_p']=np_v(o);aus[name+'_f']=np.array([x+[-1]*(4-len(x)) for x in f],'i4');aus[name+'_w']=lies_gewichte(o).astype('f4');aus[name+'_uv']=uv.astype('f4')
    np.savez(a[1]+'-stoff.npz',**aus)
wahl=a[2].split(',') if len(a)>2 else ['hose','hemd','weste']
# --- Hose: weit, im Bund gehalten, im Stiefelschaft eingesteckt ---
hose=teil('hose',np.concatenate([T[2],T[0]]),0);v=np_v(hose);bm=bmesh.new();bm.from_mesh(hose.data)
bmesh.ops.delete(bm,geom=[x for x in bm.verts if x.co.z<.20],context='VERTS');bm.to_mesh(hose.data);bm.free()
gewichte(hose,W[alt(hose)]);fein(hose,3);v=np_v(hose);X=lies_gewichte(hose);n=np_n(hose);z=v[:,2]
bein=sl(.30,.42,z);v0=v.copy();v=glatt(hose,v,6);v=v+n*(.003+.022*bein*(1-.35*sl(.80,.97,z)))[:,None];setze(hose,v)
pin=np.maximum(1-sl(.30,.37,z),sl(.945,.965,z));uvh=np.stack([np.arctan2(v0[:,1]-np.where(v0[:,0]<0,-.0,.03),v0[:,0]-np.where(v0[:,0]<0,-.12,.11))*.075,v0[:,2],(v0[:,0]>0)*1.],1)
if 'hose' in wahl:
    rechne(hose,pin,55,1,.085,[(koerper,.004)],masse=.32,biegung=1.1,zug=14)
sichern(hose,'hose',uvh)
# --- Hemd: weit, Schoss bis zum Oberschenkel, am Guertel gehalten, Aermel in der Armschiene ---
hemd=teil('hemd',T[1],0);R=sorted(rand(hemd),key=len,reverse=True);X=W[alt(hemd)];n0=len(X);schoss(hemd,R[0],.25,11,.016,.035);v=np_v(hemd)
k=np.unique(T[2]);X=np.concatenate([X,naechste(v[n0:],k,6)]);gewichte(hemd,X);fein(hemd,2);v=np_v(hemd);X=lies_gewichte(hemd);z=v[:,2];armw=X[:,armg].sum(1)
Y=glatt(hemd,X,60,np.nonzero(z>1.0)[0]);X=Y/Y.sum(1,keepdims=True)
for g in list(hemd.vertex_groups):hemd.vertex_groups.remove(g)
gewichte(hemd,X)
uvm=np.zeros((len(v),3));th=np.arctan2(v[:,1]-MY,v[:,0]-MX);uvm[:,0]=th*.17;uvm[:,1]=v[:,2]
pin=np.exp(-((z-GURT)/.016)**2)*(armw<.4);pin[pin<.12]=0;hals=G['neck_01'];pin=np.maximum(pin,(1-sl(.085,.115,np.linalg.norm((v-hals)*[1,1,.8],axis=1)))*(z>1.38))
weit=.010+.012*(armw>.5)
for s in 'lr':
    ob,el,ha=G['upperarm_'+s],G['lowerarm_'+s],G['hand_'+s];l1=np.linalg.norm(el-ob);l2=np.linalg.norm(ha-el);u1=(el-ob)/l1;u2=(ha-el)/l2
    seit=(armw>.5)&((v[:,0]>0)==(s=='r'));t=np.where((v-el)@u2>0,l1+(v-el)@u2,(v-ob)@u1);mitte=np.where((t>l1)[:,None],el+u2*(t-l1)[:,None],ob+u1*t[:,None]);e1=np.cross(u1,[0,1.,0]);e1/=np.linalg.norm(e1);e2=np.cross(u1,e1);w=v-mitte
    uvm[seit]=np.stack([np.arctan2(w@e2,w@e1)*.055,t,np.full(len(v),1. if s=='l' else 2.)],1)[seit];ende=seit&(t>l1+.30*l2);pin=np.maximum(pin,seit*sl(l1+.26*l2,l1+.42*l2,t));weit=np.where(seit,.012+.016*(1-sl(l1,l1+.3*l2,t)),weit)
v0=v.copy();n=np_n(hemd);v=v+n*(weit*(1-pin)+.0045*pin)[:,None];setze(hemd,v)
if 'hemd' in wahl:rechne(hemd,pin,70,1,.105,[(koerper,.004)],masse=.18,biegung=.35,zug=10)
sichern(hemd,'hemd',uvm)
bpy.ops.wm.save_as_mainfile(filepath=a[1]+'.blend')
