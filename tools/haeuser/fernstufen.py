"""Fernstufen mit gltfpack (meshoptimizer) statt Blenders Decimate, zum Vergleich (O162).
python -X utf8 fernstufen.py NETZ.bytes ZIELORDNER [ANTEIL ...]   liest beide Netzformate (Dinge.cs und Dorf), Standard .5 .2 .05
Alle Werte je Ecke bleiben unverändert erhalten; geschrieben wird eine GLB je Stufe und zahlen.json."""
import sys,os,json,math,struct,subprocess,numpy as np
HIER=os.path.dirname(os.path.abspath(__file__))
Z=next(p for p in(os.path.abspath(HIER+'/../../'+'../'*i) for i in range(7)) if os.path.isdir(p+'/Fremdwerkzeug'))
PACK=Z+'/Fremdwerkzeug/gltfpack/gltfpack.exe'
def lies(pfad):
    """[(Stufe,Name,Ecken n×b,Dreiecke)] und Kopf."""
    d=open(pfad,'rb').read();n=struct.unpack('<i',d[:4])[0];k=json.loads(d[4:4+n]);o=4+n;aus=[]
    for j,s in enumerate(k.get('stufen') or [k]):
        for t in s['teile']:
            b=k.get('breite',15);q=o+t['versatz'];v=np.frombuffer(d,np.float32,t['ecken']*b,q).reshape(-1,b);aus.append((j,t.get('name',t.get('stoff')),v,np.frombuffer(d,np.int32,t['dreiecke']*3,q+v.nbytes).reshape(-1,3)))
    return aus,k
def glb(pfad,teile):
    """teile: (Name,Ecken,Dreiecke)."""
    dat=b'';sicht=[];zug=[];netze=[];knoten=[]
    def feld(a,typ,art,ziel):
        nonlocal dat;dat+=b'\0'*(-len(dat)%4);sicht.append(dict(buffer=0,byteOffset=len(dat),byteLength=a.nbytes,target=ziel));z=dict(bufferView=len(sicht)-1,componentType=art,count=len(a),type=typ)
        if typ=='VEC3':z.update(min=a.min(0).tolist(),max=a.max(0).tolist())
        dat+=a.tobytes();zug.append(z);return len(zug)-1
    for i,(name,v,f) in enumerate(teile):
        v=np.ascontiguousarray(v,np.float32);no=v[:,3:6]/np.maximum(np.linalg.norm(v[:,3:6],axis=1,keepdims=True),1e-6);uvs=6 if v.shape[1]==14 else 10
        at=dict(POSITION=feld(np.ascontiguousarray(v[:,:3]),'VEC3',5126,34962),NORMAL=feld(np.ascontiguousarray(no),'VEC3',5126,34962),TEXCOORD_0=feld(np.ascontiguousarray(v[:,uvs:uvs+2]),'VEC2',5126,34962))
        netze.append(dict(name=name,primitives=[dict(attributes=at,indices=feld(np.ascontiguousarray(f.reshape(-1).astype(np.uint32)),'SCALAR',5125,34963),material=i)]));knoten.append(dict(name=name,mesh=i))
    dat+=b'\0'*(-len(dat)%4);j=dict(asset=dict(version='2.0'),buffers=[dict(byteLength=len(dat))],bufferViews=sicht,accessors=zug,meshes=netze,nodes=knoten,materials=[dict(name=t[0],doubleSided=True) for t in teile],scenes=[dict(nodes=list(range(len(knoten))))],scene=0)
    j=json.dumps(j).encode();j+=b' '*(-len(j)%4);open(pfad,'wb').write(struct.pack('<4sIIII',b'glTF',2,28+len(j)+len(dat),len(j),0x4E4F534A)+j+struct.pack('<II',len(dat),0x004E4942)+dat)
def liesglb(pfad,voll):
    """gltfpack behält eine Teilmenge der alten Ecken; über Lage, Normale und Bildkoordinate kommen alle übrigen Werte zurück."""
    d=open(pfad,'rb').read();n=struct.unpack('<I',d[12:16])[0];g=json.loads(d[20:20+n]);bin_=d[28+n:];aus={}
    def feld(i):
        a=g['accessors'][i];s=g['bufferViews'][a['bufferView']];t={5126:np.float32,5125:np.uint32,5123:np.uint16,5121:np.uint8}[a['componentType']];k={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        q=s.get('byteOffset',0)+a.get('byteOffset',0);w=s.get('byteStride',0) or k*t().nbytes;r=np.frombuffer(bin_,np.uint8,(a['count']-1)*w+k*t().nbytes,q);r=np.lib.stride_tricks.as_strided(r,(a['count'],k*t().nbytes),(w,1));return np.ascontiguousarray(r).view(t).reshape(-1,k)
    for m in g['meshes']:
        for p in m['primitives']:
            A=p['attributes'];n=g['materials'][p['material']]['name'];w=voll[n];uvs=6 if w.shape[1]==14 else 10;no=w[:,3:6]/np.maximum(np.linalg.norm(w[:,3:6],axis=1,keepdims=True),1e-6)
            sch=lambda P,N,U:np.concatenate([np.round(P,4),np.round(N,3),np.round(U,4)],1).astype(np.float32)+0.;alt={s.tobytes():i for i,s in enumerate(sch(w[:,:3],no,w[:,uvs:uvs+2]))}
            neu=sch(feld(A['POSITION']),feld(A['NORMAL']),feld(A['TEXCOORD_0']));nr=[alt.get(s.tobytes(),-1) for s in neu];fehlt=nr.count(-1)
            if fehlt:raise SystemExit(f'{pfad}: {n}: {fehlt} von {len(nr)} Ecken nicht wiedergefunden')
            v0,f0=aus.get(n,(w[:0],np.zeros((0,3),np.int32)));aus[n]=(np.concatenate([v0,w[nr]]),np.concatenate([f0,feld(p['indices']).reshape(-1,3).astype(np.int32)+len(v0)])) # große Netze kommen in mehreren Stücken
    return aus
def weniger(ein,aus,anteil,voll,zusatz=()):
    r=subprocess.run([PACK,'-i',ein,'-o',aus,'-si',str(anteil),'-noq','-kv','-km','-kn','-v',*zusatz],capture_output=True,text=True)
    if r.returncode:raise SystemExit(r.stdout+r.stderr)
    return liesglb(aus,voll)
def umriss(teile,achse,mi,g,n=400):
    """Schattenriss längs einer Achse als Feld n×n, aus dicht gestreuten Punkten."""
    B=np.zeros((n,n),bool);ax=[i for i in range(3) if i!=achse]
    for v,f in teile:
        P=(v[:,:3][f][:,:,ax]-mi[ax])/g*(n-1);kante=np.abs(P-np.roll(P,1,1)).max((1,2));
        for s in(4,16,64,400):
            w=P[(kante<=s)&(kante>{4:-1,16:4,64:16,400:64}[s])]
            if not len(w):continue
            u=np.arange(s+1)/s;a,b=[x.ravel() for x in np.meshgrid(u,u)];k=a+b<=1.0001;a,b=a[k],b[k]
            for h in np.array_split(w,max(1,len(w)*len(a)//4000000+1)):
                q=np.round(h[:,None,0]*(1-a-b)[None,:,None]+h[:,None,1]*a[None,:,None]+h[:,None,2]*b[None,:,None]).astype(int).reshape(-1,2);q=q[((q>=0)&(q<n)).all(1)];B[q[:,1],q[:,0]]=True
    return B
def mass(ref,neu):
    """Oberfläche in Prozent der vollen Form und Umrissfehler (falsche Bildpunkte je Umrissfläche, Mittel aus Vorder- und Seitenansicht)."""
    fl=lambda T:sum(float(np.linalg.norm(np.cross(v[f[:,1],:3]-v[f[:,0],:3],v[f[:,2],:3]-v[f[:,0],:3]),axis=1).sum()/2) for v,f in T)
    al=np.concatenate([v[:,:3] for v,_ in ref]);mi=al.min(0);g=(al.max(0)-mi).max();e=[]
    for a in(0,2):A,B=umriss(ref,a,mi,g),umriss(neu,a,mi,g);e.append((A^B).sum()/A.sum())
    return dict(flaeche=round(fl(neu)/fl(ref)*100,1),umrissfehler=round(float(np.mean(e))*100,2))
def dinge(pfad,kopf,stufen):
    """Schreibt das Format von Buehne/Dinge.cs; stufen: je Stufe [(Name,Textur,Ecken,Dreiecke)]."""
    dat=b'';L=[]
    for s in stufen:
        T=[]
        for n,x,v,f in s:T.append(dict(name=n,textur=x,ecken=len(v),dreiecke=len(f),versatz=len(dat)));dat+=v.astype(np.float32).tobytes()+f.astype(np.int32).tobytes()
        L.append(dict(teile=T))
    j=json.dumps(dict(kopf,stufen=L),ensure_ascii=False).encode();j+=b' '*(-len(j)%4);os.makedirs(os.path.dirname(pfad),exist_ok=True);open(pfad,'wb').write(struct.pack('<i',len(j))+j+dat)
def fehltreffer(f,n=16):
    """Eckenberechnungen je Dreieck bei einem Zwischenspeicher von n Ecken (0,5 ideal, 3 schlechtester Fall)."""
    q=[];z=0
    for i in f.reshape(-1).tolist():
        if i not in q:
            z+=1;q.append(i)
            if len(q)>n:q.pop(0)
    return round(z/len(f),2)
def geordnet(v,f,ordner):
    """Gleiche Dreiecke, nur in günstiger Reihenfolge."""
    glb(ordner+'/o.glb',[('t',v,f)]);return weniger(ordner+'/o.glb',ordner+'/o2.glb',1,{'t':v})['t']
if __name__=='__main__':
    ein,ziel,*a=sys.argv[1:];anteile=[float(x) for x in a] or [.5,.2,.05];os.makedirs(ziel,exist_ok=True);T,k=lies(ein);b=k.get('breite',15)
    T0=[(n,v,f) for j,n,v,f in T if j==0];glb(ziel+'/voll.glb',T0);zahl=dict(quelle=os.path.basename(ein),heute={},gltfpack={})
    for j,n,v,f in T:zahl['heute'].setdefault(str(j),{})[n]=[len(v),len(f)]
    voll={n:v for n,v,f in T0};ref=[(v,f) for n,v,f in T0];zahl['mass']={}
    for j in sorted({j for j,*_ in T}):zahl['mass'][f'heute {j}']=mass(ref,[(v,f) for i,n,v,f in T if i==j])
    # Fehlergrenze so eng wie möglich: weiter offen löscht gltfpack ganze Bretter und Zweige.
    for q in anteile:
        soll=sum(len(f) for _,_,f in T0)*q;best=None
        for se in(.005,.01,.02,.025,.03,.035,.04,.05,.1,.3,1):
            r=weniger(ziel+'/voll.glb',f'{ziel}/t.glb',q,voll,['-se',str(se)]);n=sum(len(f) for v,f in r.values());m=(abs(math.log(n/soll)),se)
            if best is None or m[0]<best[0]-.03:best=(*m,r);os.replace(f'{ziel}/t.glb',f'{ziel}/{round(q*100):02d}.glb')
        r=best[2];w=f'{round(q*100)} %, se {best[1]}';zahl['gltfpack'][w]={n:[len(v),len(f)] for n,(v,f) in r.items()};zahl['mass']['gltfpack '+w]=mass(ref,list(r.values()))
    json.dump(zahl,open(ziel+'/zahlen.json','w',encoding='utf8'),indent=1,ensure_ascii=False)
    for w in('heute','gltfpack'):
        for s,x in zahl[w].items():print(f'{w:9}{s:14}',{n:f'{y[1]} Dreiecke, {y[0]} Ecken' for n,y in x.items()},zahl['mass'][w+' '+s])
