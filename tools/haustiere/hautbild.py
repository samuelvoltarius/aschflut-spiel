# Hautbild: eigene Textur je Tier. Jedes kurze Haar folgt der Wuchsrichtung, gerechnet im Raum und deshalb ohne sichtbare Naht.
def gitterrausch(P,saat=0):
    """Weiches Rauschen auf dem ganzzahligen Gitter, 0..1."""
    g=np.floor(P).astype(np.int64);t=(P-g).astype(np.float32);t=t*t*(3-2*t);o=np.zeros(len(P),np.float32)
    for a in(0,1):
        for b in(0,1):
            for d in(0,1):
                h=((g[:,0]+a)*73856093^(g[:,1]+b)*19349663^(g[:,2]+d)*83492791^saat*2654435)&0xffffffff;h=(h*2654435761&0xffffffff);h^=h>>15;h=h*2246822519&0xffffffff;h^=h>>13
                o+=(h&0xffff).astype(np.float32)/65535*(t[:,0] if a else 1-t[:,0])*(t[:,1] if b else 1-t[:,1])*(t[:,2] if d else 1-t[:,2])
    return o
def abwickeln(f,p,i,lupe):
    """uv je Dreiecksecke; der Kopf wird vorher vergrößert und bekommt so mehr Bildpunkte."""
    q=lupe(p);m=bpy.data.meshes.new('uv');m.from_pydata(q[:,[0,2,1]].tolist(),[],i[:,::-1].tolist());m.update();o=bpy.data.objects.new('uv',m);bpy.context.collection.objects.link(o);bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=o;o.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.2,island_margin=0);bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.pack_islands(margin=.001,margin_method='FRACTION');bpy.ops.object.mode_set(mode='OBJECT')
    m=o.data;u=np.empty(len(m.loops)*2,'f');m.uv_layers.active.data.foreach_get('uv',u);u=u.reshape(-1,3,2)[:,::-1];bpy.data.objects.remove(o);return u.astype(float)
def backen(f,haut,malen,leit,streu,lupe,N,strich,ordner,name):
    p,n,i=haut.p,haut.n,haut.i;u=abwickeln(f,p,i,lupe);r,l,_=wuchs(leit,p,streu);r=norm(r-n*(r*n).sum(1)[:,None])
    T=np.full((N,N),-1,np.int32);B=np.zeros((N,N,2),np.float32);X=u*N-.5
    for t,(a,b,d) in enumerate(X):
        lo=np.maximum(0,np.floor(np.minimum(np.minimum(a,b),d)).astype(int)-1);hi=np.minimum(N-1,np.ceil(np.maximum(np.maximum(a,b),d)).astype(int)+1);det=(b[0]-a[0])*(d[1]-a[1])-(d[0]-a[0])*(b[1]-a[1])
        if abs(det)<1e-9:continue
        x=np.arange(lo[0],hi[0]+1)[None];y=np.arange(lo[1],hi[1]+1)[:,None];w1=((x-a[0])*(d[1]-a[1])-(d[0]-a[0])*(y-a[1]))/det;w2=((b[0]-a[0])*(y-a[1])-(x-a[0])*(b[1]-a[1]))/det;g=(w1>-.02)&(w2>-.02)&(w1+w2<1.02);s=T[lo[1]:hi[1]+1,lo[0]:hi[0]+1];s[g]=t;s=B[lo[1]:hi[1]+1,lo[0]:hi[0]+1];s[g]=np.stack([w1+0*w2,w2+0*w1],-1)[g]
    y,x=np.where(T>=0);t=T[y,x];w=B[y,x];w=np.stack([1-w.sum(1),w[:,0],w[:,1]],1);H=np.zeros(len(t),np.float32);F=np.zeros((len(t),3),np.float32);R=np.zeros(len(t),np.float32)
    for s in np.array_split(np.arange(len(t)),max(1,len(t)//250000)):
        j=i[t[s]];W=w[s][:,:,None];P=(p[j]*W).sum(1);Nn=norm((n[j]*W).sum(1));D=norm((r[j]*W).sum(1));L=(l[j]*w[s]).sum(1);h=np.zeros(len(s),np.float32);ge=0
        # Rauschen entlang des Haars verwischen: quer fein, längs lang
        for k in range(-6,7):
            g=1-abs(k)/7.5;Q=P+D*(k*strich*.8);h+=g*(gitterrausch(Q/strich,1)+.7*gitterrausch(Q/(strich*2.6),2));ge+=g*1.7
        h=(h/ge-.5)*3.2;buschel=gitterrausch(P/.011-D*0,3)-.5;col,rau,glatt_=malen(P,Nn,P-D*(L*np.clip(.22+.55*h,-.35,.9))[:,None]);fein=1-glatt_
        poren=gitterrausch(P/(strich*2.2),5)+.6*gitterrausch(P/(strich*1.1),6)-.8;h=np.clip(h,-1,1);H[s]=h*fein+poren*.75*glatt_;F[s]=np.clip(col*(1+(.20*h+.10*buschel)*fein+.10*poren*glatt_)[:,None],0,255);R[s]=np.clip(rau-.06*h*fein,0,1)
    A=np.zeros((N,N,5),np.float32);M=T>=0;A[y,x]=np.concatenate([F/255,H[:,None]*.5+.5,R[:,None]],1)
    for _ in range(8):
        Z=np.zeros_like(A);K=np.zeros((N,N),np.float32)
        for dy,dx in((0,1),(0,-1),(1,0),(-1,0)):m=np.roll(M,(dy,dx),(0,1));Z+=np.roll(A,(dy,dx),(0,1))*m[...,None];K+=m
        neu=~M&(K>0);A[neu]=Z[neu]/K[neu][:,None];M=M|neu
    h=A[...,3];gx=(np.roll(h,-1,1)-np.roll(h,1,1))*2.2;gy=(np.roll(h,-1,0)-np.roll(h,1,0))*2.2;q=np.sqrt(1+gx*gx+gy*gy);nn=np.stack([.5-.5*gx/q,.5-.5*gy/q,.5+.5/q],-1);ao=np.clip(.72+.5*(h-.3),.5,1)
    def bild(teil,a,daten):
        b=bpy.data.images.new(teil,N,N,alpha=True);b.file_format='PNG'
        if daten:b.colorspace_settings.name='Non-Color'
        b.alpha_mode='CHANNEL_PACKED';b.pixels.foreach_set(np.clip(a,0,1).astype(np.float32).ravel());b.filepath_raw=ordner+'/%s_%s.png'%(name,teil);b.save();bpy.data.images.remove(b)
    e=np.ones((N,N,1),np.float32);bild('c',np.concatenate([A[...,:3],e],-1),False);bild('n',np.concatenate([nn,e],-1),True);bild('m',np.stack([0*h,ao,h,1-A[...,4]],-1),True)
    # Ecken an den Bildnähten doppeln
    key=np.concatenate([i.reshape(-1,1),np.rint(u.reshape(-1,2)*65535)],1).astype(np.int64);_,erst,neu=np.unique(key,axis=0,return_index=True,return_inverse=True);alt=i.reshape(-1)[erst]
    t=Teil('Haut',p[alt],n[alt],np.full((len(alt),3),255.),u.reshape(-1,2)[erst],haut.o[alt],haut.w[alt],neu.reshape(-1,3));t.bild=ordner+'/'+name;t.roh=(p,i,u);print('HAUSTIER Hautbild',name,N,'belegt %.2f'%((T>=0).mean()),'Punkte',len(alt),flush=True);return t
