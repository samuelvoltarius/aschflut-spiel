"""Zerlegt den gebackenen Satz in Stücke, rechnet die Stufen und schreibt FBX, .netz.bytes (HDRP) und heute/*.bytes (Format Buehne/Dinge.cs)."""
import sys,os;sys.path[:0]=[os.path.dirname(os.path.abspath(__file__)),os.path.dirname(os.path.abspath(__file__))+'/../../Modelle']
from baukasten import *
import ding,json
from ding import stufe,packe
from dorfgeraet import NAMEN,ORT,ZIELE,AUS,FLAMME,weiche_kohle
KOLL=dict(loeschbottich=[((0,0,.21),(.40,.40,.42))],fass_alt=[((0,0,.39),(.52,.52,.78))],hackklotz=[((0,0,.20),(.44,.44,.40)),((.045,.265,.63),(.09,.09,1.26))],jaegertasche=[((-.015,-.045,.57),(.37,.16,.35))],fass=[((0,0,.39),(.52,.52,.78))],wasserfass=[((0,0,.36),(.50,.50,.72))],kiste_gross=[((0,0,.228),(.76,.54,.456))],kiste_klein=[((0,0,.169),(.50,.38,.338))],korb=[((0,0,.14),(.42,.42,.28))],sack=[((0,0,.31),(.42,.36,.62))],feuerschale=[((0,0,.33),(.74,.74,.66))])
MAT.append('dorfgeraet')
def scheite(me,q,i):
    """Trennt die Scheite von der Schale ab: eigene Nummern ab len(NAMEN), je Scheit die Lage in der Schale (4x4, Blender-Achsen)."""
    bm=bmesh.new();bm.from_mesh(me);bm.faces.ensure_lookup_table();offen={f for f in bm.faces if q[f.index]==i and me.materials[f.material_index].name=='Scheit'};G=[]
    while offen:
        g=[offen.pop()]
        for f in g:
            for v in f.verts:
                for h in v.link_faces:
                    if h in offen:offen.discard(h);g.append(h)
        G.append(g)
    G.sort(key=len,reverse=True);K=[g for g in G if len(g)>20];orte=[np.array([v.co for f in g for v in f.verts]) for g in K]
    for g in G[len(K):]: # Stirnflächen zum nächsten Scheit
        c=np.array(g[0].verts[0].co);K[int(np.argmin([np.linalg.norm(P-c,axis=1).min() for P in orte]))].extend(g)
    L=[]
    for k,g in enumerate(K):
        P=np.array([v.co for f in g for v in f.verts],float);P[:,0]-=ORT['feuerschale'];m=(P.min(0)+P.max(0))/2;x=np.linalg.svd(P-P.mean(0),full_matrices=False)[2][0];x*=np.sign(x[0]) or 1;y=np.cross((0,0,1),x);y/=np.linalg.norm(y);z=np.cross(x,y)
        R=np.stack([x,y,z],1);E=(P-m)@R;m=m+R@((E.min(0)+E.max(0))/2);M=np.eye(4);M[:3,:3]=R;M[:3,3]=m;L.append((M,np.ptp(E,0)))
        for f in g:q[f.index]=len(NAMEN)+k
    bm.free();return L
def unitylage(M):
    T=Matrix([[1,0,0],[0,0,1],[0,1,0]]);a=(T@Matrix(M[:3,:3].tolist())@T).to_quaternion();return dict(ort=[round(float(M[k,3]),4) for k in(0,2,1)],dreh=[round(c,5) for c in(a.x,a.y,a.z,a.w)])
def netz(o):
    me=o.data;bm=bmesh.new();bm.from_mesh(me);bmesh.ops.triangulate(bm,faces=bm.faces);bm.to_mesh(me);bm.free();t=len(me.polygons)
    return Netz(hol(me.vertices,'co',3).copy(),hol(me.loops,'vertex_index',1,np.int32).reshape(-1,3),hol(me.corner_normals,'vector',3).reshape(-1,3,3),hol(me.uv_layers[0].data,'uv',2).reshape(-1,3,2),np.ones((t,3,4),np.float32),np.full(t,MAT.index('dorfgeraet'),np.int32))
if __name__=='__main__':
    bpy.ops.wm.open_mainfile(filepath=ARBEIT+'/dorfgeraet.blend');A=bpy.data.objects['Satz'];info=json.loads(str(np.load(ARBEIT+'/dorfgeraet-info.npy')[0]));J=[];q=np.empty(len(A.data.polygons),np.int32);A.data.attributes['stueck'].data.foreach_get('value',q)
    for a in list(A.data.attributes): # art würde im heutigen Shader als Stoffart gelesen
        if a.name=='art':a.data.foreach_set('value',np.zeros(len(a.data),np.float32))
    LS=scheite(A.data,q,NAMEN.index('feuerschale'));STUECKE=NAMEN+[f'scheit_{k+1}' for k in range(len(LS))];info['feuerschale'].update(scheite=[],flamme=FLAMME)
    for k,(M,g) in enumerate(LS):
        n=f'scheit_{k+1}';ORT[n]=ORT['feuerschale'];ZIELE[n]=(999,64,28);KOLL[n]=[((0,0,0),tuple(round(float(c)*.94,3) for c in g))];info[n]=dict(text='Loses Scheit; Ursprung in der Mitte, längs der x-Achse');info['feuerschale']['scheite'].append(dict(name=n,**unitylage(M)))
    print('TEIL Scheite',len(LS))
    for i,n in enumerate(STUECKE):
        o=A.copy();o.data=A.data.copy();o.name=n;bpy.context.collection.objects.link(o);bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[f for f,k in zip(bm.faces,q) if k!=i],context='FACES')
        for v in bm.verts:v.co.x-=ORT[n]
        if i>=len(NAMEN):bm.transform(Matrix(LS[i-len(NAMEN)][0].tolist()).inverted())
        bm.to_mesh(o.data);bm.free();S=[o]
        w=o.copy();w.data=o.data.copy();bpy.context.collection.objects.link(w);bm=bmesh.new();bm.from_mesh(w.data)
        # Nieten, Nägel, Stiche entfallen ab der zweiten Stufe: kleine lose Teile
        zu=set();klein=[]
        for f in bm.faces:
            if f in zu:continue
            insel=[f];zu.add(f)
            for g in insel:
                for v in g.verts:
                    for h in v.link_faces:
                        if h not in zu:zu.add(h);insel.append(h)
            P=np.array([v.co for g in insel for v in g.verts]);
            if np.ptp(P,0).max()<.03 and i<len(NAMEN):klein+=insel
        bmesh.ops.delete(bm,geom=klein,context='FACES')
        if 'fass' in n or 'bottich' in n: # Reifen etwas weiter, damit beim Ausdünnen keine Daube durchsticht
            eisen={v for f in bm.faces if w.data.materials[f.material_index].name=='Reifeisen' for v in f.verts}
            for v in eisen:q_=math.hypot(v.co.x,v.co.y);v.co.x*=1+.0045/q_;v.co.y*=1+.0045/q_
        bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-4);bm.to_mesh(w.data);bm.free()
        for k,z in enumerate(ZIELE[n][1:],1):
            p=stufe(w,f'{n}{k}',z);S.append(p);c=hol(o.data.vertices,'co',3);u=hol(p.data.vertices,'co',3).clip(c.min(0),c.max(0)) # nie größer als das nahe Stück
            p.data.vertices.foreach_set('co',u.astype(np.float32).ravel());p.data.update()
        for p in S:p.data.set_sharp_from_angle(angle=math.radians(42 if p is o else 60))
        for p in S[:2]:weiche_kohle(p) # weit: zusammengefallene Kohlen hätten sonst Normalen der Länge null
        N=[netz(p) for p in S];koll=[dict(mitte=list(m),mass=list(g),dreh=0,art='fest') for m,g in KOLL[n]]
        for k,x in enumerate(('nah','mitte','weit')):netzdatei(f'{AUS}/Teile/{n}-{x}.netz.bytes',N[k])
        fbx(f'{AUS}/Teile/{n}.fbx',n,N,koll);sichern('dg-'+n,N,koll,dict(info[n],lage=LS[i-len(NAMEN)][0].tolist()) if i>=len(NAMEN) else info[n]);ding.ZIEL=AUS;ding.schreibe('heute',[[('Körper',p,'')] for p in S],dict(name=n,art='klein',texturen=['']));os.replace(f'{AUS}/heute/netz.bytes',f'{AUS}/heute/{n}.bytes')
        lo,hi=N[0].co.min(0),N[0].co.max(0);J.append(dict(name=n,dreiecke=[len(k) for k in N],mass=[round(float(hi[k]-lo[k]),3) for k in(0,2,1)],grenzen=dict(min=[round(float(lo[k]),3) for k in(0,2,1)],max=[round(float(hi[k]),3) for k in(0,2,1)]),kollision=[dict(mitte=[m[0],m[2],m[1]],mass=[g[0],g[2],g[1]]) for m,g in KOLL[n]],stoff='dorfgeraet',**info[n]))
        print('TEIL',n,J[-1]['dreiecke'],J[-1]['mass'],flush=True)
    json.dump(dict(einheit='Meter, Unity-Achsen: x rechts, y oben, z nach hinten; Ursprung Bodenmitte',teile=J),open(AUS+'/teile.json','w',encoding='utf-8'),ensure_ascii=False,indent=1);print('TABELLE',len(J),'Stücke',sum(j['dreiecke'][0] for j in J))
