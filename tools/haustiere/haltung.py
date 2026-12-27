# Haltung über Gelenke (Gewichte wie später im Spiel) und Fernstufen.
def biegen(zug,P,N,e=.0008):
    """Normalen durch eine Verformung mitnehmen."""
    q=np.where(np.abs(N[:,:1])<.8,V3(1,0,0),V3(0,1,0));a=norm(np.cross(N,q));b=np.cross(N,a);da=zug(P+a*e)-zug(P-a*e);db=zug(P+b*e)-zug(P-b*e);n=norm(np.cross(da,db));return n*np.sign((n*N).sum(1,keepdims=True)+1e-9)
def dreh(x,y=0.,z=0.):
    """Grad. x hebt die Nase, y dreht sie nach links (-x), z rollt."""
    x,y,z=np.radians([x,y,z]);cx,sx,cy,sy,cz,sz=np.cos(x),np.sin(x),np.cos(y),np.sin(y),np.cos(z),np.sin(z)
    return np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]])@np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])
def richte(a,b):
    a,b=norm(a),norm(b);v=np.cross(a,b);k=a@b;K=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]);return np.eye(3)+K+K@K/(1+k+1e-9)
def stellen(f,teile,pose):
    """pose: wurzel=(dx,dy,dz), gelenk=(x,y,z), vorL=(Ort der Pfote, Neigung Mittelfuß, Neigung Pfote, Knie nach außen)."""
    R,p={},{}
    for g in f.ordnung:
        v=f.vater[g]
        if g[:-1] in pose and g[-1] in '0123' and g[:3] in('vor','hin'):
            if g[-1]!='0':continue
            b=g[:-1];ziel,m,pf,aussen=pose[b];B=[f.g[b+str(j)] for j in range(4)];p0=R[v]@(B[0]-f.g[v])+p[v];p3=V3(*ziel);p2=p3+dreh(m)@(B[2]-B[3]);l,r=np.linalg.norm(B[1]-B[0]),np.linalg.norm(B[2]-B[1]);d=p2-p0;L=np.linalg.norm(d)
            if L>l+r:print('HALTUNG',b,'zu weit: %.3f statt %.3f'%(L,l+r))
            a=d/L;Lk=np.clip(L,abs(l-r)+1e-4,l+r-1e-4);x=(l*l-r*r+Lk*Lk)/(2*Lk);pol=V3(np.sign(B[0][0])*aussen,.1,1. if b[0]=='v' else -1.);pol=norm(pol-a*(pol@a));p1=p0+a*(x*L/Lk)+pol*np.sqrt(max(0,l*l-x*x))
            for j,(q,rr) in enumerate([(p0,richte(B[1]-B[0],p1-p0)),(p1,richte(B[2]-B[1],p2-p1)),(p2,dreh(m)),(p3,dreh(pf))]):p[b+str(j)],R[b+str(j)]=q,rr
            continue
        d=dreh(*pose.get(g,(0,0,0)))
        if g=='kopf' and 'blick' in pose:d=R[v].T@dreh(*pose['blick']) # Kopf im Raum, damit er nicht mit dem Hals kippt
        if v is None:R[g]=d;p[g]=f.g[g]+V3(*pose.get('wurzel',(0,0,0)))
        else:R[g]=R[v]@d;p[g]=R[v]@(f.g[g]-f.g[v])+p[v]
    M=np.array([R[g] for g in f.ordnung]);T=np.array([p[g]-R[g]@f.g[g] for g in f.ordnung]);aus=[]
    import copy
    for t in teile:
        q=copy.copy(t);q.p=np.zeros_like(t.p);n=np.zeros_like(t.n)
        for k in range(4):w=t.w[:,k:k+1];j=t.o[:,k];q.p+=w*(np.einsum('nij,nj->ni',M[j],t.p)+T[j]);n+=w*np.einsum('nij,nj->ni',M[j],t.n)
        q.n=norm(n);aus.append(q)
    return aus
def stufe(f,teile,nr):
    """Fernstufe aus der Nahstufe: gleiche Bilder und Gelenke, weniger Hautdreiecke, wenige breitere Karten."""
    ziel,jede,breit,seg,schritt=((11000,4,1.9,2,2),(3000,16,3.4,1,4),(1100,0,0,0,0))[nr-1];aus=[];import copy;r=np.random.default_rng(nr)
    for t in teile:
        if t.name=='Haut':
            p,i,u=t.roh;m=bpy.data.meshes.new('f');m.from_pydata(p[:,[0,2,1]].tolist(),[],i[:,::-1].tolist());m.update();l=m.uv_layers.new(name='uv');l.data.foreach_set('uv',u[:,::-1].astype('f').ravel());o=bpy.data.objects.new('f',m);bpy.context.collection.objects.link(o);d=o.modifiers.new('d','DECIMATE');d.ratio=ziel/len(i)
            e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();P=np.array([x.co for x in e.vertices])[:,[0,2,1]];I=np.array([x.vertices for x in e.polygons]).reshape(-1,3)[:,::-1];U=np.empty(len(e.loops)*2,'f');e.uv_layers.active.data.foreach_get('uv',U);U=U.reshape(-1,3,2)[:,::-1].astype(float);bpy.data.objects.remove(o)
            key=np.concatenate([I.reshape(-1,1),np.rint(U.reshape(-1,2)*65535)],1).astype(np.int64);_,erst,neu=np.unique(key,axis=0,return_index=True,return_inverse=True);alt=I.reshape(-1)[erst];q=P[alt];oo,w=gewichte(f,q);n=grad(f,q,.003)
            if nr==3:q=q+n*(f.hoch(q)*.45)[:,None]
            if getattr(f,'zug',None):n=biegen(f.zug,q,n);q=f.zug(q)
            x=Teil('Haut',q,n,np.full((len(q),3),255.),U.reshape(-1,2)[erst],oo,w,neu.reshape(-1,3));x.bild=t.bild;aus.append(x)
        elif t.name=='Fell' and jede:
            K=2*(t.seg+1);M=len(t.p)//K;wahl=np.sort(r.choice(M,max(1,M//jede),False));s=min(seg,t.seg);re=np.rint(np.linspace(0,t.seg,s+1)).astype(int);ix=(wahl[:,None]*K+np.stack([2*re,2*re+1],1).ravel()).ravel();q=t.p[ix].reshape(-1,2,3);mi=q.mean(1,keepdims=True);q=(mi+(q-mi)*breit).reshape(-1,3);k=2*(s+1);tri=np.concatenate([[[2*j,2*j+1,2*j+3],[2*j,2*j+3,2*j+2]] for j in range(s)])
            x=Teil('Fell',q,t.n[ix],t.col[ix],t.uv[ix],t.o[ix],t.w[ix],(np.arange(len(wahl))[:,None,None]*k+tri).reshape(-1,3),t.rau,t.glanz);x.seg=s;aus.append(x)
        elif t.name in('Auge','Ohr') and schritt:
            a,b,seiten=(34,41,1) if t.name=='Auge' else (20,15,2);ra=np.unique(np.r_[np.arange(0,a,schritt),a-1]);rb=np.unique(np.r_[np.arange(0,b,schritt),b-1]);g=np.concatenate([(ra[:,None]*b+rb).ravel()+s*a*b for s in range(seiten)]);tri=gitter(len(ra),len(rb));tri=np.concatenate([tri if s==0 else tri[:,::-1]+s*len(ra)*len(rb) for s in range(seiten)]);x=copy.copy(t);x.p,x.n,x.col,x.uv,x.o,x.w=[v[g] for v in(t.p,t.n,t.col,t.uv,t.o,t.w)];k=np.cross(x.p[tri[:,1]]-x.p[tri[:,0]],x.p[tri[:,2]]-x.p[tri[:,0]]);x.i=tri[:,::-1] if (k*x.n[tri[:,0]]).sum()<0 else tri;aus.append(x)
        elif t.name in('Auge','Ohr'):
            a,b,seiten=(34,41,1) if t.name=='Auge' else (20,15,1);ra=np.array([0,14,25]) if t.name=='Auge' else np.array([0,10,19]);rb=np.arange(0,b,10 if t.name=='Auge' else 7);g=(ra[:,None]*b+rb).ravel();tri=gitter(len(ra),len(rb));tri=np.concatenate([tri,tri[:,::-1]]) if t.name=='Ohr' else tri;x=copy.copy(t);x.p,x.n,x.col,x.uv,x.o,x.w=[v[g] for v in(t.p,t.n,t.col,t.uv,t.o,t.w)];x.i=tri;aus.append(x)
        elif t.name=='Kralle' and nr==1:aus.append(t)
    return aus
HALTUNG={
 'hund':{'laufen':dict(wurzel=(0,-.014,0),rumpf=(1,0,1),becken=(-2,-4,0),brust=(1,4,0),hals=(-4,-10,0),blick=(-5,-30,3),rute0=(-34,8,0),rute1=(-16,6,0),rute2=(-10,4,0),rute3=(-4,4,0),ohrL0=(0,0,0),
   vorL=((-.050,.030,-.290),8,0,.1),vorR=((.052,.125,-.115),-62,-80,.1),hinterL=((-.052,.045,.330),-34,-30,.15),hinterR=((.052,.030,.165),14,0,.15))},
 'katze':{'sitzen':dict(wurzel=(0,-.111,.008),rumpf=(40,0,0),becken=(16,0,0),brust=(8,0,0),hals=(4,-6,0),blick=(2,-22,3),rute0=(-52,20,0),rute1=(-4,40,0),rute2=(2,50,0),rute3=(19,40,0),rute4=(16,26,0),
   vorL=((-.021,.016,-.082),0,0,.1),vorR=((.021,.016,-.076),0,0,.1),hinterL=((-.052,.016,.012),66,0,.55),hinterR=((.052,.016,.012),66,0,.55))}}
