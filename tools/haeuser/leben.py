"""Leben für die Stadthäuser (O33): jedes Fenster bekommt eine eigene Scheibe, Mauern verwittern mit dem Haus statt mit der Kachel.
stadtleben(h) verteilt die Fenster, je_stueck(N,q,h) ändert ein eingesetztes Teil, altern(N,h,lod,nr) färbt das fertige Haus.
Scheiben: 0 hell, 1 Glut, 2 Vorhang zu, 3 Vorhang halb, 4 dunkel, 5 dunkel mit Vorhang, 6 geflickt, 7 Kerze (Felder in spurenatlas.py)."""
import numpy as np,hashlib,math
from baukasten import Netz,ATLAS,MAT,fuege
import spurenatlas
STADT,SPUR=MAT.index('haus_stadt'),MAT.index('haus_spuren')
LICHT=(1.,.4,.6,.85,0,0,0,.3)
QUOTE=(4,0,2,5,7,0,'offen',3,1,6,0,4) # je zwölf Fenster: vier dunkel, eins offen
def zahl(*a):return int(hashlib.md5('|'.join(map(str,a)).encode()).hexdigest()[:8],16)
def ort(q):return q[0].split('_offen')[0],round(q[1],1),round(q[2],1),round(q[3],1),round(q[4])%360
def stadtleben(h):
    h.art={};F=sorted([i for i,q in enumerate(h.l) if q[0]=='fenster'],key=lambda i:(round(h.l[i][4])%360!=0,zahl(h.name,*ort(h.l[i]))));s=zahl(h.name)%5+2 # so liegt das offene Fenster vorn
    for k,i in enumerate(F):
        a=QUOTE[(k+s)%12]
        if a=='offen':h.l[i]=('fenster_offen',*h.l[i][1:]);a=4
        h.art[ort(h.l[i])]=a
    for q in h.l:
        z=zahl(h.name,'x',*ort(q))
        if q[0].startswith('laden_'):h.art[ort(q)]=(0,1,3)[(z+int(q[1]))%3]
        elif q[0]=='erker_feld':h.art[ort(q)]=(3,0,1)[z%3]
        elif q[0].endswith('_gaube'):h.art[ort(q)]=(4,6,7,5,1)[z%5]
def bereich(N,n):v=1-N.uv[...,1].mean(1);a=ATLAS[n];return (N.mat==STADT)&(v>a['oben']/4096)&(v<(a['oben']+a['hoehe'])/4096)
def je_stueck(N,q,h):
    n=q[0];a=h.art.get(ort(q));m=N.mat==3
    if a is not None and m.any():
        N=Netz(N.co,N.tri,N.no,N.uv.copy(),N.fa,N.mat.copy());u,v=N.uv[m][...,0],N.uv[m][...,1];u=np.clip(u,0,1)
        if n.startswith('fenster'):x=N.co[N.tri[m]][...,0].mean(1)>0;u=np.where(x[:,None],1-u,u)
        g=max(2.5,float(v.max()));x,y,w,H=spurenatlas.FELD[f'scheibe{a}'];N.uv[m]=np.stack([(x+3+u*(w-6))/4096,1-(y+H-3-np.clip(v/g,0,1)*(H-6))/4096],-1);N.mat[m]=SPUR
    if n.startswith(('ziegel_','brand_','giebel_stufen')):
        k=bereich(N,'ziegel')
        if k.any():N=Netz(N.co,N.tri,N.no,N.uv.copy(),N.fa,N.mat);N.uv[k,:,0]+=.25*(zahl(h.name,round((q[3])//3),round(q[4]))%4) # Verband je Geschoss versetzt
    return N
def spuren(h,lod):
    l=[q for q in h.l if q[0].startswith('spur_')]
    if not l:return None
    from bauen import hol_teil
    r=[]
    for q in l:
        N=hol_teil(q[0])[0][lod];N=Netz(N.co,N.tri,N.no,N.uv,N.fa.copy(),N.mat);N.fa[...,:3]*=.92 if 'bild' in q[0] else .56 if 'putz' in q[0] else np.array(getattr(h,'ziegelton',(1,1,1)))*.60;r.append((N,h.matrix(q)))
    return fuege(r)
# ---------------------------------------------------------------- Rauschen und feineres Netz
_T=np.random.default_rng(12).random((64,64,64)).astype(np.float32)*2-1
def rausch(P,f,s=0):
    p=P*f+s*7.31+100;i=np.floor(p).astype(int);t=p-i;t=t*t*(3-2*t);r=0
    for a in(0,1):
        for b in(0,1):
            for c in(0,1):r=r+_T[(i[...,0]+a)%64,(i[...,1]+b)%64,(i[...,2]+c)%64]*(t[...,0] if a else 1-t[...,0])*(t[...,1] if b else 1-t[...,1])*(t[...,2] if c else 1-t[...,2])
    return r
def ss(a,b,x):t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def baenke(h):
    """Fenster als (Ort, längs, hinaus)."""
    r=[]
    for q in h.l:
        if q[0].startswith('fenster'):d=math.radians(q[4]);r.append((np.array(q[1:4]),np.array([math.cos(d),math.sin(d),0]),np.array([math.sin(d),-math.cos(d),0])))
    return r
def bank_nah(P,B):
    m=np.zeros(P.shape[:-1],bool)
    for o,t,n in B:d=P-o;m|=(np.abs(d@t)<.72)&(np.abs(d@n-.1)<.25)&(d[...,2]<.06)&(d[...,2]>-1.35)
    return m
def verfeinern(N,maske,ziel,B):
    """Teilt lange Kanten nahe den Fensterbänken; Nachbarn teilen dieselbe Kante, deshalb ohne Risse. Gibt (Netz, Herkunft)."""
    A=np.concatenate([N.co[N.tri],N.no,N.uv,N.fa],-1);H=np.arange(len(A));M=N.mat.copy();fertig=[]
    ruht=~maske;fertig.append((A[ruht],H[ruht]));A,H=A[maske],H[maske]
    for _ in range(4):
        if not len(A):break
        P=A[...,:3];Q=np.roll(P,-1,1);mi=(P+Q)/2;lang=(np.linalg.norm(Q-P,axis=-1)>ziel)&bank_nah(np.round(mi,4),B);n=lang.sum(1);fertig.append((A[n==0],H[n==0]));neu=[];nh=[];mm=(A+np.roll(A,-1,1))/2
        for k in range(3):
            i=np.nonzero((n==1)&lang[:,k])[0] # eine Kante
            if len(i):a,b,c=A[i,k],A[i,(k+1)%3],A[i,(k+2)%3];m=mm[i,k];neu+=[np.stack([a,m,c],1),np.stack([m,b,c],1)];nh+=[H[i],H[i]]
            i=np.nonzero((n==2)&~lang[:,k])[0] # alle außer Kante k
            if len(i):a,b,c=A[i,k],A[i,(k+1)%3],A[i,(k+2)%3];m1,m2=mm[i,(k+1)%3],mm[i,(k+2)%3];neu+=[np.stack([a,b,m1],1),np.stack([a,m1,m2],1),np.stack([m2,m1,c],1)];nh+=[H[i]]*3
        i=np.nonzero(n==3)[0]
        if len(i):a,b,c=A[i,0],A[i,1],A[i,2];x,y,z=mm[i,0],mm[i,1],mm[i,2];neu+=[np.stack(q,1) for q in((a,x,z),(x,b,y),(z,y,c),(x,y,z))];nh+=[H[i]]*4
        A=np.concatenate(neu) if neu else A[:0];H=np.concatenate(nh) if nh else H[:0]
    fertig.append((A,H));A=np.concatenate([a for a,_ in fertig]);H=np.concatenate([b for _,b in fertig]);o=np.argsort(H,kind='stable');A,H=A[o],H[o]
    co,t=np.unique(np.round(A[...,:3].reshape(-1,3),5),axis=0,return_inverse=True);return Netz(co.astype(np.float32),t.reshape(-1,3).astype(np.int32),A[...,3:6].astype(np.float32),A[...,6:8].astype(np.float32),A[...,8:].astype(np.float32),M[H]),H
def altern(N,h,lod):
    B=baenke(h);her=np.arange(len(N))
    if lod<2 and B:N,her=verfeinern(N,bereich(N,'ziegel')|bereich(N,'kalk'),(.13,.26)[lod],B)
    P=N.co[N.tri].astype(np.float64);x,y,z=P[...,0],P[...,1],P[...,2];s=h.saat%50;zi=bereich(N,'ziegel')[:,None];ka=bereich(N,'kalk')[:,None];st=(N.mat==STADT)[:,None];g=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);g/=np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-9);auf=(g[:,2]>.25)[:,None];f=np.ones((*z.shape,3))
    n1,n2,n3,n4,n5=(rausch(P*[1,1,k],q,s+i) for i,(q,k) in enumerate(((.38,1.),(.95,.8),(.30,.6),(.62,1.3),(2.3,.5))))
    # Ziegel: große Brände, kalkige Schleier, rußige Felder statt überall gleich bunt
    hell=1+.34*n1+.17*n2+.06*n5;w=np.clip(.5+1.1*n3,0,1)[...,None];to=np.array(getattr(h,'ziegelton',(1.,1.,1.)));q=hell[...,None]*to*(np.array([1.06,.98,.88])*w+np.array([.86,.96,1.06])*(1-w));bl=(ss(.12,.55,n4+.35*n5))[...,None];q=q*(1+bl*np.array([.10,.36,.52]));du=ss(.10,.60,-n4+.4*n2)[...,None];q=q*(1-du*np.array([.34,.32,.26]));f=np.where((zi)[...,None],q,f)
    q=(1+.10*n1+.07*n2)[...,None]*(1-ss(.15,.6,n4)[...,None]*np.array([.10,.13,.20]));f=np.where(ka[...,None],q,f)
    # Feuchte und Algen am Fuß, darüber ein heller Salzrand
    ho=.72+.50*n4+.34*n2+.12*n5;fe=ss(.55,-.25,z-ho)*(z>-1.4);al=np.clip(.55+1.3*n2+.5*n5,0,1);k=(st|((N.mat==1)[:,None]&(z<.25)))*fe;f*=1-np.clip(k*1.15,0,1)[...,None]*(np.array([.46,.44,.44])*(1-al[...,None])+np.array([.60,.40,.68])*al[...,None]);sa=np.exp(-((z-ho-.62)/.16)**2)*(zi|ka)*np.clip(.5+n5,0,1);f*=1+.22*sa[...,None]*np.array([.6,.9,1.])
    # Wasserläufe unter den Bänken
    if lod<2:
        for i,(o,t,n) in enumerate(B):
            d=P-o;a=d@t;tief=-d[...,2];m=(np.abs(a)<.70)&(np.abs(d@n-.1)<.25)&(tief>-.04)&(tief<1.35)&st
            if not m.any():continue
            u=np.stack([a*8.5+i*3.7,0*a,tief*.35+i],-1);r=rausch(u,1.,i);kante=np.exp(-((np.abs(a)-.55)/.065)**2)*np.clip(.75+r,.2,1.2)*np.exp(-np.clip(tief,0,9)/.85);k=np.clip(ss(-.22,.42,r)*np.exp(-np.clip(tief,0,9)/.85)*.85*ss(.64,.52,np.abs(a))+kante*.85,0,.95)*ss(1.33,.9,tief)*m;f*=(1-(k*.80)[...,None]*np.array([.94,.92,.88]))**1.7 # Eckfarbe wirkt linear, das Auge nicht
    # Ruß um die Schornsteine, mit dem Regen das Dach hinunter
    for q in h.l:
        if q[0]!='schornstein_kopf':continue
        dx,dy=x-q[1],y-q[2];zk=q[3];r=np.hypot(dx,dy);fahne=np.exp(-(np.minimum(np.abs(dy),np.abs(dx))/.42)**2)*np.exp(-r/1.9)*(.65+.6*n5);k=np.clip(.80*np.exp(-(r/.85)**2)+.75*fahne,0,.9)*(auf|(zi&(z>zk-3.6)))*(z<zk+.3);k=np.maximum(k,.72*ss(zk-1.3,zk+.55,z+.25*n5)*(r<.62));f*=1-(k*.80)[...,None]*np.array([.93,.96,1.])
    N.fa=N.fa.copy();N.fa[...,:3]*=np.clip(f,.10,1.75).astype(np.float32);return N,her
