"""Werkzeugkasten der Bauteile (läuft in Blender 5). Maße in Metern, z oben, Außenseite -y.
In Unity wird (x,y,z) zu (x,z,y). Raster 2 m, Geschoss 3 m, Knoten (Pfosten) 0,30 m.
Ein Teil wird für jede Detailstufe neu gebaut (b.lod 0,1,2), nicht nachträglich ausgedünnt."""
import bpy,bmesh,math,json,os,random,hashlib,sys
import numpy as np
from mathutils import Vector,Matrix,noise
from mathutils.bvhtree import BVHTree
Z='D:/Aschflut'
ZIEL=os.environ.get('HAEUSER_AUS',Z+'/Unity-hdrp/Modelle/haeuser');ARBEIT=os.environ.get('HAEUSER_ARBEIT',Z+'/Pruefung/haeuser-arbeit')
G,K,S=2.,.15,3.;STEIG=1.2;SL=math.hypot(1,STEIG);PI=math.pi
ATLAS=json.load(open(ZIEL+'/Texturen/atlas.json'));MAT=['haus_holz','haus_stein','haus_klein','haus_glas','haus_stadt','haus_platz','haus_spuren']
REIHEN=dict(balken=['balken%d'%i for i in range(6)],brett=['brett0','brett1'],moos=['moos0','moos1','brett0','brett1'],diele=['diele0','diele1'])
X,Y,O=Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1))
DICHTE=1024.
def nn(x,y=0,z=0):return noise.noise(Vector((x,y,z)))
class Netz:
    """Dreiecke mit Eckwerten: co(V,3) tri(T,3) no(T,3,3) uv(T,3,2) fa(T,3,4) mat(T)."""
    def __init__(s,co,tri,no,uv,fa,mat):s.co,s.tri,s.no,s.uv,s.fa,s.mat=co,tri,no,uv,fa,mat
    def __len__(s):return len(s.tri)
class Bau:
    def __init__(s,name,lod=0):
        s.name=name;s.lod=lod;s.v=[];s.f=[];s.uv=[];s.m=[];s.t=[];s.M=Matrix();s.koll=[];s.nr=0
        s.saat=int(hashlib.md5(name.encode()).hexdigest()[:7],16);s.r=random.Random(s.saat);s.ton=1.
    def U(s,a,b):return s.r.uniform(a,b)
    def eigen(s):s.nr+=1;return random.Random(s.saat*31+s.nr)
    def netz(s,v,f,uv,stoff,ton=(1,1,1)):
        """uv: je Fläche eine Liste (u Meter, v Meter ab Bandoberkante). ton: Farbfaktor des Teils."""
        o=len(s.v);s.v+=[s.M@Vector(p) for p in v];a=ATLAS[stoff];k=MAT.index(a['atlas']);h=a['hoehe']
        if s.M.determinant()<0:f=[q[::-1] for q in f];uv=[q[::-1] for q in uv]
        for q,w in zip(f,uv):
            s.f.append([i+o for i in q]);s.m.append(k);s.t.append(tuple(c*s.ton for c in ton))
            if stoff=='glas' or stoff.endswith('fern'):s.uv.append([(x,1-(a['oben']+y*h)/4096 if stoff!='glas' else y) for x,y in w])
            elif stoff=='spur':s.uv.append([tuple(q) for q in w])
            else:
                r=min(6,h*.05);s.uv.append([(x*DICHTE/4096,1-(a['oben']+min(max(y*DICHTE,r),h-r))/4096) for x,y in w])
    def kasten_koll(s,mitte,mass,dreh=0,art='fest'):
        p=s.M@Vector(mitte);s.koll.append(dict(mitte=[p.x,p.y,p.z],mass=list(mass),dreh=dreh+math.degrees(s.M.to_euler().z),art=art))
    # ---------------------------------------------------------------- Grundformen
    def balken(s,a,b,br,h,stoff='balken',oben=(0,0,1),n=6,krumm=.02,keil=0.,enden=(1,1),fase=.12,ton=None,rauh=.05,streifen=None,ab=0):
        """Gebeilter Balken oder Brett. br quer, h in Richtung oben. ab: ab dieser Stufe weglassen."""
        r=s.eigen()
        if ab and s.lod>=ab:return
        a,b=Vector(a),Vector(b);d=b-a;L=d.length;x=d/L;u=Vector(oben);y=u.cross(x)
        if y.length<1e-3:y=Y.cross(x)
        y.normalize();z=x.cross(y);sa=r.random()*70;R=REIHEN.get(stoff);st=streifen or(R[r.randrange(len(R))] if R else stoff);bh=ATLAS[st]['hoehe']/DICHTE
        t=r.uniform(.84,1.10) if ton is None else ton;w=r.uniform(-.03,.03);to=(t*(1+w),t,t*(1-w))
        n=max(1,min(n,math.ceil(L/.42)) if krumm else min(n,2 if L>1.2 else 1)) if s.lod==0 else max(1,n//3) if s.lod==1 else 1;f=min(br,h)*fase if s.lod==0 and min(br,h)>.022 else 0;P,Q=br/2,h/2
        if f:ring=[(-P+f,-Q),(P-f,-Q),(P,-Q+f),(P,Q-f),(P-f,Q),(-P+f,Q),(-P,Q-f),(-P,-Q+f)];seiten=[(0,1,2),(2,3,4),(4,5,6),(6,7,0)]
        else:ring=[(-P,-Q),(P,-Q),(P,Q),(-P,Q)];seiten=[(0,1),(1,2),(2,3),(3,0)]
        m=len(ring);v=[]
        for i in range(n+1):
            q=i/n;e0=math.sin(PI*q)*.7+.3 if n>1 else 0;by=krumm*nn(q*1.6*max(1,L/2),sa)*e0;bz=krumm*nn(q*1.6*max(1,L/2),0,sa+9)*e0;k=1-keil*q
            for j,(p,c) in enumerate(ring):
                e=1+(rauh*nn(q*L*3.1,j*.9,sa) if s.lod==0 else 0);v.append(a+x*(q*L)+y*(p*k*e+by)+z*(c*k*e+bz))
        fl=[];uv=[];u0=r.uniform(0,4)
        for k,se in enumerate(seiten):
            br_=[0]
            for i,j in zip(se,se[1:]):br_.append(br_[-1]+math.dist(ring[i],ring[j]))
            frei=max(0,bh-br_[-1]-.012);v0=.006+r.random()*frei;mass=min(1,(bh-.012)/br_[-1]);uo=u0+k*1.13
            for i in range(n):
                for j in range(len(se)-1):
                    p,q=se[j],se[j+1];A,B=br_[j]*mass+v0,br_[j+1]*mass+v0;u1,u2=uo+i/n*L,uo+(i+1)/n*L;fl.append([i*m+p,i*m+q,(i+1)*m+q,(i+1)*m+p]);uv.append([(u1,A),(u1,B),(u2,B),(u2,A)])
        s.netz(v,fl,uv,st,to)
        if s.lod<2:
            hs='hirn' if ATLAS[st]['atlas']=='haus_holz' and st not in('eisen','rinde') else st
            for i,an,um in((0,enden[0],True),(n,enden[1],False)):
                if not an:continue
                q=v[i*m:(i+1)*m];ze=r.randrange(16)*.25+.125;g=.21/max(br,h);w=[(ze+c[0]*min(1,g),.125+c[1]*min(1,g)) for c in ring] if hs=='hirn' else [(u0+c[0],bh/2+max(-bh/2,min(bh/2,c[1]))) for c in ring];o=list(range(m))
                s.netz(q,[o[::-1] if um else o],[w[::-1] if um else w],hs,(t*.9,)*3)
    def bogen(s,pts,br,h,stoff='balken',oben=(0,0,1),ton=None,n=None):
        r=s.eigen();pts=[Vector(p) for p in pts]
        if s.lod==1:pts=pts[::3]+([pts[-1]] if (len(pts)-1)%3 else [])
        if s.lod==2:pts=[pts[0],pts[len(pts)//2],pts[-1]]
        N=Vector(oben).normalized();R=REIHEN.get(stoff);st=R[r.randrange(len(R))] if R else stoff;bh=ATLAS[st]['hoehe']/DICHTE;P,Q=br/2,h/2;f=min(br,h)*.12 if s.lod==0 else 0;t=r.uniform(.86,1.08) if ton is None else ton
        if f:ring=[(-P+f,-Q),(P-f,-Q),(P,-Q+f),(P,Q-f),(P-f,Q),(-P+f,Q),(-P,Q-f),(-P,-Q+f)];seiten=[(0,1,2),(2,3,4),(4,5,6),(6,7,0)]
        else:ring=[(-P,-Q),(P,-Q),(P,Q),(-P,Q)];seiten=[(0,1),(1,2),(2,3),(3,0)]
        m=len(ring);v=[];L=[0];sa=r.random()*70
        for i,p in enumerate(pts):
            x=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized();y=N.cross(x).normalized();z=x.cross(y)
            if i:L.append(L[-1]+(p-pts[i-1]).length)
            for j,(a,c) in enumerate(ring):e=1+(.05*nn(L[-1]*3,j*.9,sa) if s.lod==0 else 0);v.append(p+y*a*e+z*c*e)
        fl=[];uv=[];u0=r.uniform(0,4)
        for k,se in enumerate(seiten):
            br_=[0]
            for i,j in zip(se,se[1:]):br_.append(br_[-1]+math.dist(ring[i],ring[j]))
            v0=.006+r.random()*max(0,bh-br_[-1]-.012);g=min(1,(bh-.012)/br_[-1])
            for i in range(len(pts)-1):
                for j in range(len(se)-1):p,q=se[j],se[j+1];A,B=br_[j]*g+v0,br_[j+1]*g+v0;u1,u2=u0+k+L[i],u0+k+L[i+1];fl.append([i*m+p,i*m+q,(i+1)*m+q,(i+1)*m+p]);uv.append([(u1,A),(u1,B),(u2,B),(u2,A)])
        s.netz(v,fl,uv,st,(t,)*3)
        if s.lod<2:
            for i,um in((0,True),(len(pts)-1,False)):
                q=v[i*m:(i+1)*m];o=list(range(m));w=[(.125+c[0],.125+c[1]) for c in ring];s.netz(q,[o[::-1] if um else o],[w[::-1] if um else w],'hirn',(t*.9,)*3)
    def stein(s,mitte,mass,rund=.3,n=3,moos=.35,ohne=(),ton=None,stoff=None,beule=.14,ab=0):
        """Bruchstein aus verbeultem Würfelgitter. ohne: Seiten, die im Mauerwerk liegen, z. B. '+y'."""
        r=s.eigen()
        if ab and s.lod>=ab:return
        st=stoff or('felsmoos' if r.random()<moos else 'fels');sa=r.random()*90;mauer=any('y' in q for q in ohne);n=n if s.lod==0 else max(1,n-2);n=min(n,2) if mauer and max(mass[0],mass[2])<.25 else n;t=ton or r.uniform(.72,1.08);w=r.uniform(-.05,.05)
        if s.lod>0:rund*=.8
        v=[];f=[];uv=[];ub=r.uniform(0,4);bh=ATLAS[st]['hoehe']/DICHTE
        for ax in range(3):
            for sg in(-1,1):
                if ('+' if sg>0 else '-')+'xyz'[ax] in ohne:continue
                o=len(v);i1,i2=(ax+1)%3,(ax+2)%3
                um=i1==2;na,nb=(1 if mauer and i1==1 else n),(1 if mauer and i2==1 else n) # Fugenseiten brauchen kein feines Gitter
                ga,gb=(mass[i2],mass[i1]) if um else(mass[i1],mass[i2]);vo=.01+r.random()*max(0,bh-.02-gb);gm=min(1,(bh-.02)/gb);lg=[]
                for j in range(nb+1):
                    for i in range(na+1):
                        q=[0,0,0];q[ax]=sg;q[i1]=i/na*2-1;q[i2]=(j/nb*2-1)*sg;p=Vector(q);p=p.lerp(p.normalized()*1.18,rund);d=1+beule*nn(p.x*1.3+sa,p.y*1.3,p.z*1.3)+.04*nn(p.x*3.7,p.y*3.7+sa,p.z*3.7)
                        c=Vector((p.x*mass[0]/2*d,p.y*mass[1]/2*d,p.z*mass[2]/2*d));v.append(c+Vector(mitte));a_,b_=(c[i2],c[i1]) if um else(c[i1],c[i2]);lg.append((ub+ax*.7+a_,vo+min(max((b_/gb+.5),0),1)*gb*gm))
                for j in range(nb):
                    for i in range(na):q=[j*(na+1)+i,j*(na+1)+i+1,(j+1)*(na+1)+i+1,(j+1)*(na+1)+i];f.append([o+k for k in q]);uv.append([lg[k] for k in q])
        s.netz(v,f,uv,st,(t*(1+w),t,t*(1-w)))
    def feld(s,P,X_,Y_,w,h,stoff='putz',teil=.14,beule=.012,oben=None,mass=1.,ton=(1,1,1),fest=True,drehuv=False):
        """Fläche als Gitter mit Beulen, Normale X×Y. oben(x): Oberkante über der Breite. Der Rand bleibt eben."""
        r=s.eigen();P,X_,Y_=Vector(P),Vector(X_),Vector(Y_);N=X_.cross(Y_);teil=teil*(1,2.5,99)[s.lod];a,c=max(1,round(w/teil)),max(1,round(h/teil));bh=ATLAS[stoff]['hoehe']/DICHTE
        if oben and a%2:a+=1
        v=[];lg=[];u0=r.uniform(0,4);span=h/mass;g=min(1,(bh-.02)/span);v0=.01+r.random()*max(0,bh-.02-span*g);sa=r.random()*40
        for j in range(c+1):
            for i in range(a+1):
                xx=w*i/a;hh=oben(xx) if oben else h;yy=hh*j/c;rand=min(i,a-i,j,c-j)>0;p=P+X_*xx+Y_*yy;v.append(p+N*((beule*(nn(p.x*1.7+sa,p.y*1.7,p.z*1.7)+.4*nn(p.x*5.1,p.y*5.1,p.z*5.1+sa))) if rand else 0));lg.append((u0+xx/mass,v0+(span-yy/mass)*g))
        w1=a+1;fl=[[j*w1+i,j*w1+i+1,(j+1)*w1+i+1,(j+1)*w1+i] for j in range(c) for i in range(a)];s.netz(v,fl,[[lg[k] for k in q] for q in fl],stoff,ton)
    def tafel(s,v,stoff='brett0',laengs=0,ton=(1,1,1),u0=0.):
        """Einzelne ebene Vielecke, UV nach den ersten Kanten."""
        v=[Vector(p) for p in v];a=(v[1]-v[0]).normalized();N=a.cross(v[-1]-v[0]).normalized();b=N.cross(a);bh=ATLAS[stoff]['hoehe']/DICHTE
        if laengs:a,b=b,-a
        l=[((p-v[0]).dot(a),(p-v[0]).dot(b)) for p in v];lo=min(q[1] for q in l);sp=max(q[1] for q in l)-lo;g=min(1,(bh-.02)/max(sp,1e-6));s.netz(v,[list(range(len(v)))],[[(u0+q[0],.01+(q[1]-lo)*g) for q in l]],stoff,ton)
    def flaeche(s,fn,nu,nv,stoff,uvf,ton=(1,1,1),um=False):
        """fn(a,b) Punkt, uvf(a,b) Meter; a,b in 0..1."""
        if s.lod==1:nu,nv=max(3,nu//2),max(1,nv//2)
        if s.lod==2:nu,nv=max(3,nu//4),max(1,nv//4)
        w=nu+1;v=[fn(i/nu,j/nv) for j in range(nv+1) for i in range(w)];l=[uvf(i/nu,j/nv) for j in range(nv+1) for i in range(w)]
        f=[[j*w+i,j*w+i+1,(j+1)*w+i+1,(j+1)*w+i] for j in range(nv) for i in range(nu)]
        if um:f=[q[::-1] for q in f]
        s.netz(v,f,[[l[k] for k in q] for q in f],stoff,ton)
    def dreh(s,ort,profil,stoff,n=20,ton=(1,1,1),achse=None,ab=0):
        """Drehkörper; Profil von unten nach oben, außen liegend."""
        r=s.eigen()
        if ab and s.lod>=ab:return
        if s.lod and len(profil)>4:profil=profil[::2]+([profil[-1]] if len(profil)%2==0 else [])
        L=[0]
        for a,b in zip(profil,profil[1:]):L.append(L[-1]+math.dist(a,b))
        bh=ATLAS[stoff]['hoehe']/DICHTE;g=min(1,(bh-.02)/L[-1]);R=max(p[0] for p in profil);n=n if s.lod==0 else max(5,n//2) if s.lod==1 else 5 if R<1 else max(8,min(16,n//2));u0=r.uniform(0,4);M=Matrix.Translation(ort)@(Vector(achse).to_track_quat('Z','Y').to_matrix().to_4x4() if achse else Matrix());m=n+1
        v=[M@Vector((p[0]*math.cos(i/n*2*PI),p[0]*math.sin(i/n*2*PI),p[1])) for p in profil for i in range(m)];f=[[j*m+i,j*m+i+1,(j+1)*m+i+1,(j+1)*m+i] for j in range(len(profil)-1) for i in range(n)];um=max(.25,round(2*PI*R*4)/4)
        s.netz(v,f,[[(u0+(k%m)/n*um,.01+(L[-1]-L[k//m])*g) for k in q] for q in f],stoff,ton)
    def rohr(s,pts,radius,stoff='eisen',n=8,ton=(1,1,1),ab=0,zu=False):
        r=s.eigen()
        if ab and s.lod>=ab:return
        P=[Vector(p) for p in pts]
        if s.lod and len(P)>4:P=P[::2]+([P[-1]] if len(P)%2==0 else [])
        n=n if s.lod==0 else max(3,n//2);R=radius if callable(radius) else(lambda t:radius);T=[(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized() for i in range(len(P))];q=T[0].orthogonal().normalized();v=[];l=[];L=0;m=n+1;bh=ATLAS[stoff]['hoehe']/DICHTE;u0=r.uniform(0,4)
        for i,t in enumerate(T):
            q=(q-t*q.dot(t)).normalized();y=t.cross(q);rr=R(i/(len(P)-1))
            if i:L+=(P[i]-P[i-1]).length
            for j in range(m):a=j/n*2*PI;v.append(P[i]+(q*math.cos(a)+y*math.sin(a))*rr);l.append((u0+L,.01+(bh-.02)*min(1,2*PI*rr/(bh-.02))*j/n))
        f=[[i*m+j,i*m+j+1,(i+1)*m+j+1,(i+1)*m+j] for i in range(len(P)-1) for j in range(n)];s.netz(v,f,[[l[k] for k in q] for q in f],stoff,ton)
        if zu:
            for i,u in((0,True),(len(P)-1,False)):o=[i*m+j for j in range(n)];o=o[::-1] if u else o;s.netz([v[k] for k in o],[list(range(n))],[[(u0+math.cos(j)*.02,.05+math.sin(j)*.02) for j in range(n)]],stoff,ton)
    def kugel(s,ort,r,stoff='eisen',n=8,stauch=1.,ton=(1,1,1),ab=0):s.dreh(ort,[(max(1e-4,r*math.sin(PI*i/5)),-r*stauch*math.cos(PI*i/5)) for i in range(6)],stoff,n,ton,ab=ab)
    # ---------------------------------------------------------------- fertigstellen
    def fertig(s,winkel=52):
        me=bpy.data.meshes.new(s.name);me.from_pydata([tuple(p) for p in s.v],[],s.f);uv=me.uv_layers.new(name='UV');uv.data.foreach_set('uv',np.array([c for q in s.uv for c in q],np.float32).ravel());fa=me.attributes.new('Farbe','FLOAT_COLOR','CORNER');fa.data.foreach_set('color',np.array([(*(t[k] if isinstance(t,list) else t),1) for q,t in zip(s.f,s.t) for k in range(len(q))],np.float32).ravel())
        for m in MAT:me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
        me.polygons.foreach_set('material_index',s.m);bm=bmesh.new();bm.from_mesh(me);bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5);bmesh.ops.dissolve_degenerate(bm,dist=1e-6,edges=bm.edges);w=math.radians(winkel)
        for e in bm.edges:e.smooth=len(e.link_faces)==2 and e.calc_face_angle(9)<w
        for f in bm.faces:f.smooth=True
        bmesh.ops.triangulate(bm,faces=bm.faces);bm.to_mesh(me);bm.free();o=bpy.data.objects.new(s.name,me);bpy.context.collection.objects.link(o);md=o.modifiers.new('n','WEIGHTED_NORMAL');md.keep_sharp=True;md.weight=60
        e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();N=lese(e);bpy.data.objects.remove(o);bpy.data.meshes.remove(me);return N
def hol(q,a,k,d=np.float32):x=np.empty(len(q)*k,d);q.foreach_get(a,x);return x.reshape(-1,k)
def lese(me):
    t=hol(me.loops,'vertex_index',1,np.int32).reshape(-1,3);return Netz(hol(me.vertices,'co',3),t,hol(me.corner_normals,'vector',3).reshape(-1,3,3),hol(me.uv_layers[0].data,'uv',2).reshape(-1,3,2),hol(me.attributes['Farbe'].data,'color',4).reshape(-1,3,4),hol(me.polygons,'material_index',1,np.int32)[:,0])
def verdeckung(N,strahlen=18,weite=1.8,boden=None,schmutz=.5,raster=.01):
    """Verdeckung je Ecke in Alpha; Farbe wird in Winkeln leicht dunkler."""
    t=BVHTree.FromPolygons(N.co.tolist(),N.tri.tolist());ri=[]
    for i in range(strahlen):z=1-(i+.5)/strahlen;q=math.sqrt(1-z*z);a=i*2.39996;ri.append(Vector((q*math.cos(a),q*math.sin(a),z)))
    e=N.tri.reshape(-1);no=N.no.reshape(-1,3);k=np.concatenate([np.round(N.co[e]/raster),np.round(no*1.5)],1);_,erst,inv=np.unique(k,axis=0,return_index=True,return_inverse=True);inv=inv.reshape(-1);w=np.empty(len(erst),np.float32)
    # Punkte liegen etwas in der Dreiecksfläche, damit Fugenkanten nicht im Nachbarteil stecken
    mitte=N.co[N.tri].mean(1).repeat(3,0);p=N.co[e]*.94+mitte*.06
    for i,j in enumerate(erst):
        n=Vector(no[j]);q=Vector(p[j])+n*.012;R=n.to_track_quat('Z','Y');su=0.
        for d in ri:
            r=R@d;h=t.ray_cast(q,r,weite)[3]
            if h is None and boden is not None and r.z<0 and q.z>boden and (q.z-boden)/-r.z<weite:h=(q.z-boden)/-r.z
            su+=1 if h is None else min(1,(h/weite)**.7)
        w[i]=su/strahlen
    ao=np.clip(w[inv]*1.08,0,1).reshape(-1,3);N.fa[...,3]=ao;N.fa[...,:3]*=(1-schmutz*(1-ao))[...,None];return N
def fuege(liste):
    """[(Netz, Matrix 4x4)] zu einem Netz."""
    co=[];tri=[];no=[];uv=[];fa=[];mat=[];o=0
    for N,M in liste:
        M=np.array(M,np.float32);co.append(N.co@M[:3,:3].T+M[:3,3]);R=M[:3,:3];spiegel=np.linalg.det(R)<0;t=N.tri+o;q=N.no@R.T;u,f=N.uv,N.fa
        if spiegel:t,q,u,f=t[:,::-1],q[:,::-1],u[:,::-1],f[:,::-1]
        tri.append(t);no.append(q);uv.append(u);fa.append(f);mat.append(N.mat);o+=len(N.co)
    return Netz(np.concatenate(co),np.concatenate(tri),np.concatenate(no),np.concatenate(uv),np.concatenate(fa),np.concatenate(mat))
def objekt(N,name,mats=None):
    me=bpy.data.meshes.new(name);t=len(N.tri);me.vertices.add(len(N.co));me.vertices.foreach_set('co',N.co.astype(np.float32).ravel());me.loops.add(t*3);me.loops.foreach_set('vertex_index',N.tri.astype(np.int32).ravel());me.polygons.add(t);me.polygons.foreach_set('loop_start',np.arange(0,t*3,3,dtype=np.int32))
    benutzt=sorted(set(N.mat.tolist()));tab={k:i for i,k in enumerate(benutzt)}
    for k in benutzt:me.materials.append((mats or{}).get(MAT[k]) or bpy.data.materials.get(MAT[k]) or bpy.data.materials.new(MAT[k]))
    me.polygons.foreach_set('material_index',np.array([tab[k] for k in N.mat.tolist()],np.int32));me.polygons.foreach_set('use_smooth',np.ones(t,bool));me.uv_layers.new(name='UV').data.foreach_set('uv',N.uv.astype(np.float32).ravel());me.color_attributes.new('Farbe','FLOAT_COLOR','CORNER').data.foreach_set('color',np.clip(N.fa,0,1.5).astype(np.float32).ravel())
    me.update(calc_edges=True);n=N.no.reshape(-1,3);n=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-6);me.normals_split_custom_set(n.tolist());o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);return o
def sichern(name,stufen,koll,extra=None):
    os.makedirs(ARBEIT,exist_ok=True);d={}
    for i,N in enumerate(stufen):
        for k in('co','tri','no','uv','fa','mat'):d[f'{k}{i}']=getattr(N,k)
    np.savez(f'{ARBEIT}/{name}.npz',koll=json.dumps(koll),extra=json.dumps(extra or{}),**d)
def laden(name):
    d=np.load(f'{ARBEIT}/{name}.npz');return [Netz(*(d[f'{k}{i}'] for k in('co','tri','no','uv','fa','mat'))) for i in range(3)],json.loads(str(d['koll'])),json.loads(str(d['extra']))
def kollnetz(koll):
    co=[];tri=[]
    for k in koll:
        a=math.radians(k['dreh']);R=np.array([[math.cos(a),-math.sin(a),0],[math.sin(a),math.cos(a),0],[0,0,1]])
        if k.get('neigung'):n=math.radians(k['neigung']);R=R@np.array([[1,0,0],[0,math.cos(n),-math.sin(n)],[0,math.sin(n),math.cos(n)]])
        if 'rampe' in k:
            x0,z0,x1,z1=k['rampe'];o=len(co)*8;co.append(np.array([[x,y,(z0 if x==x0 else z1)-t] for x in(x0,x1) for y in(.04,.94) for t in(.15,0)],float));lx,ly,lz,lw=k.get('lage',(0,0,0,0));lw=math.radians(lw);co[-1]=co[-1]@np.array([[math.cos(lw),math.sin(lw),0],[-math.sin(lw),math.cos(lw),0],[0,0,1]])+np.array([lx,ly,lz]);tri+=[[o+i for i in q] for q in((0,1,3),(0,3,2),(4,6,7),(4,7,5),(0,4,5),(0,5,1),(2,3,7),(2,7,6),(0,2,6),(0,6,4),(1,5,7),(1,7,3))];continue
        w=np.array([[x,y,z] for x in(-.5,.5) for y in(-.5,.5) for z in(-.5,.5)])*np.array(k['mass']);o=len(co)*8;co.append(w@R.T+np.array(k['mitte']))
        tri+=[[o+i for i in q] for q in((0,1,3),(0,3,2),(4,6,7),(4,7,5),(0,4,5),(0,5,1),(2,3,7),(2,7,6),(0,2,6),(0,6,4),(1,5,7),(1,7,3))]
    return np.concatenate(co),np.array(tri)
def fbx(pfad,name,stufen,koll):
    bpy.ops.object.select_all(action='DESELECT');obs=[]
    D=np.array([-1,-1,1],np.float32) # halbe Drehung, damit in Unity (x,z,y) ohne Drehung am Knoten ankommt
    for i,N in enumerate(stufen):obs.append(objekt(Netz(N.co*D,N.tri,N.no*D,N.uv,N.fa,N.mat),f'{name}_LOD{i}'))
    if koll:
        co,tri=kollnetz(koll);co=co*D;me=bpy.data.meshes.new(name+'_Kollision');me.from_pydata(co.tolist(),[],tri.tolist());o=bpy.data.objects.new(name+'_Kollision',me);bpy.context.collection.objects.link(o);obs.append(o)
    for o in obs:o.select_set(True)
    os.makedirs(os.path.dirname(pfad),exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=pfad,use_selection=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='OFF',use_mesh_modifiers=False,use_tspace=False,colors_type='LINEAR',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    for o in obs:m=o.data;bpy.data.objects.remove(o);bpy.data.meshes.remove(m)
def auswahl(N,m):
    """Nur die Dreiecke m behalten, Ecken aufräumen."""
    e,i=np.unique(N.tri[m],return_inverse=True);return Netz(N.co[e],i.reshape(-1,3),N.no[m],N.uv[m],N.fa[m],N.mat[m])
def getroffen(N,t,g,zahl=60000,saat=5):
    """Dreiecke, die Blickstrahlen aus 30 m Umkreis treffen (Rückseiten sind durchsichtig wie im Spiel)."""
    r=np.random.default_rng(saat);lo,hi=N.co.min(0),N.co.max(0);m=np.zeros(len(N.tri),bool);w=r.uniform(0,2*PI,zahl);A=np.stack([(lo[0]+hi[0])/2+30*np.cos(w),(lo[1]+hi[1])/2+30*np.sin(w),r.choice([1.7,4.,9.,18.],zahl)],1);Z_=r.uniform(lo,hi,(zahl,3));Z_[:,2]=np.maximum(Z_[:,2],0);D=Z_-A;D/=np.linalg.norm(D,axis=1,keepdims=True)
    for a,d in zip(A,D):
        o,q=Vector(a),Vector(d)
        for _ in range(8):
            h=t.ray_cast(o,q,90)
            if h[0] is None:break
            i=h[2]
            if g[i]@d<0 or N.mat[i]==2:m[i]=True;break
            o=h[0]+q*.002
    return m
def aussen(N,n=40,boden=0.,unten=.02,nur=None):
    """Maske: Dreiecke, die von irgendwo draußen zu sehen sind."""
    t=BVHTree.FromPolygons(N.co.tolist(),N.tri.tolist());P=N.co[N.tri];c=P.mean(1);g=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);g/=np.linalg.norm(g,axis=1,keepdims=True)+1e-12;ri=[]
    for i in range(n):z=unten+(.95-unten)*((i+.5)/n)**1.4;a=i*2.39996;q=math.sqrt(1-z*z);ri.append((q*math.cos(a),q*math.sin(a),z))
    ri=np.array(ri);D=g@ri.T;m=getroffen(N,t,g) if nur is None else np.zeros(len(c),bool)
    for i in range(len(c)):
        if P[i][:,2].max()<boden-.05 or m[i] or(nur is not None and not nur[i]):continue
        s=max(np.linalg.norm(P[i][0]-P[i][1]),np.linalg.norm(P[i][1]-P[i][2]),np.linalg.norm(P[i][2]-P[i][0]));O=[c[i]]
        if .06<s<=.35:O+=[c[i]*.12+P[i][j]*.88 for j in range(3)]+[c[i]*.1+(P[i][j]+P[i][j-1])*.45 for j in range(3)] # halb verdeckte Schindeln und Platten
        if s>.35: # große Flächen an mehreren Stellen prüfen, sonst verdeckt ein Balken das ganze Feld
            k=min(6,2+int(s/.35));O+=[P[i][0]*(a+.33)/(k+0.)+P[i][1]*(b+.33)/(k+0.)+P[i][2]*(1-(a+b+.66)/(k+0.)) for a in range(k) for b in range(k-a)]
        ro=[j for j in np.argsort(-D[i]) if D[i,j]>=.03]
        for p in O:
            o=Vector(p+g[i]*.004)
            if any(t.ray_cast(o,Vector(ri[j]),80)[0] is None for j in ro):m[i]=True;break
    return m
def netzdatei(pfad,N):
    """Format .netz.bytes von grafik, Breite 12: Ort, Normale, uv, Farbe; Unity-Achsen, Verdeckung im Alpha."""
    import struct
    f=[0,2,1];teile=[];daten=b'';n=N.no.reshape(-1,3).copy();P=N.co[N.tri];g=np.repeat(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),3,0);nl=np.linalg.norm(n,axis=1)<.01;n[nl]=g[nl]+(0,0,1e-9);n=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12);A=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);falsch=(n.reshape(-1,3,3).mean(1)*A).sum(1)<0;n.reshape(-1,3,3)[falsch]=(A/np.maximum(np.linalg.norm(A,axis=1,keepdims=True),1e-12))[falsch][:,None];heil=np.linalg.norm(A,axis=1)>2e-8;al=np.concatenate([N.co[N.tri].reshape(-1,3)[:,f],n[:,f],N.uv.reshape(-1,2),np.clip(N.fa.reshape(-1,4),0,1.5)],1).astype(np.float32)
    for k in sorted(set(N.mat.tolist())):
        q=al[np.repeat((N.mat==k)&heil,3)];e,i=np.unique(np.round(q,4),axis=0,return_inverse=True);i=i.reshape(-1,3)[:,f].astype(np.int32);teile.append(dict(stoff=MAT[k],ecken=len(e),dreiecke=len(i),versatz=len(daten)));daten+=e.astype(np.float32).tobytes()+i.tobytes()
    j=json.dumps(dict(breite=12,teile=teile)).encode();os.makedirs(os.path.dirname(pfad),exist_ok=True);open(pfad,'wb').write(struct.pack('<i',len(j))+j+daten)
