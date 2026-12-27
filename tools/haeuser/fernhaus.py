"""Fernstufe eines Hauses (höchstens 2.000 Dreiecke), aus den groben Bauteilen neu zusammengesetzt und immer geschlossen:
nur Vorderseiten, hinter jedem Wandfeld und Giebel eine Fläche, Gauben als Prisma. blender -b -P fernhaus.py -- NAME ... schreibt nur die Probe fern-NAME.npz."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *;import leben
VOR=(('turm_',12.),('laden',20.),('tuer_',20.),('fenster',30.),('gelaender',6.),('schornstein',4.),('moebel',.1)) # Vorrang beim Sparen
WAND=('fachwerk_','stein_','bohlen_');_f={}
def richtung(N):
    P=N.co[N.tri];g=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);return g/(np.linalg.norm(g,axis=1,keepdims=True)+1e-12)
def gerade(N,k):
    """Ausgleich z = a + b*u über die Ecken der Dreiecke k."""
    return N.co[np.unique(N.tri[k])]
def teil(n):
    n='fenster' if n=='fenster_offen' else n
    if n in _f:return _f[n]
    N=hol_teil(n)[0][2];b=Bau('fern'+n,2);g=richtung(N);kn=None
    if n.startswith(WAND):
        w=1. if n.endswith('_halb') else 2.;s={'f':'putz','s':'mauerfern','b':'brett1'}[n[0]]
        if n.endswith('_tor'):b.tafel([(0,.10,0),(w,.10,0),(w,.10,3),(0,.10,3)],'kohle')
        elif n[0]=='b':
            for i in range(6):b.tafel([(0,.06,i*.5),(w,.06,i*.5),(w,.06,i*.5+.5),(0,.06,i*.5+.5)],f'balken{i}',0,[1.,.86,.95,1.05,.9,.98][i:i+1]*3,i*.37)
        else:
            for z in(0,1.5):b.tafel([(0,.10,z),(w,.10,z),(w,.10,z+1.5),(0,.10,z+1.5)],s,0,(.9,.88,.85))
        kn=g[:,1]<-.5
        if n[0]=='b':kn=kn&(N.co[N.tri][...,1].min(1)<-.1)
    elif n.startswith(('ziegel_','putz_','brand_feld')):
        w=1. if '_halb' in n else 2.;y=.012 if n[0]=='b' else .10;to={'ocker':(1.04,.80,.50),'rot':(.92,.55,.42),'blau':(.60,.71,.77)}.get(n.split('_')[-1],(.90,.84,.80) if n[0]=='b' else (1,1,1));P=N.co[N.tri];fl=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1)*.5
        for z0,z1 in(((0,2),(2,3)) if n[0]!='p' else ((0,3),)):
            v=lambda z:(2-(z-z0)) if n[0]!='p' else .44-.42*z/3
            b.netz([(0,y,z0),(w,y,z0),(w,y,z1),(0,y,z1)],[[0,1,2,3]],[[(0,v(z0)),(w,v(z0)),(w,v(z1)),(0,v(z1))]],'kalk' if n[0]=='p' else 'ziegel',to)
        kn=(P[...,1].max(1)<-.12)&(fl>.012)&(g[:,1]<-.5) if n[0]!='b' else np.zeros(len(N),bool)
        if n.endswith('_tor'):b.tafel([(.25,.09,0),(1.75,.09,0),(1.75,.09,2.5),(.25,.09,2.5)],'kohle')
    elif n.startswith('turm_ring'):
        k=int(n[-1]);r=lambda z:3.30-.078*(z+3*k);m=16;p=lambda i,z:(r(z)*math.cos(2*PI*i/m),r(z)*math.sin(2*PI*i/m),z)
        for i in range(m):b.netz([p(i,0),p(i+1,0),p(i+1,3),p(i,3)],[[0,1,2,3]],[[(i*1.2,.44),(i*1.2+1.2,.44),(i*1.2+1.2,.02),(i*1.2,.02)]],'kalk',(1.0,.97,.9))
        kn=N.mat==3
    elif n.startswith('turm_treppe'):kn=np.zeros(len(N),bool);b.tafel([(0,0,0),(.01,0,0),(0,0,.01)],'kohle')
    elif n.startswith(('laden_fenster','laden_tuer','laden_theke','giebel_stufen','giebel_schweif','erker_feld')):
        P=N.co[N.tri];kn=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1)*.5>(.035 if n.startswith(('laden','erker')) else .012)
    elif n.startswith('giebel_'):
        T=float(n[-1]);b.tafel([(0,.10,0),(T,.10,0),(T/2,.10,T/2*STEIG)],'putz' if 'fachwerk' in n else 'fels' if 'stein' in n else 'brett0',0,(.9,.88,.85));kn=g[:,1]<-.5
    elif n.startswith('dach_') and n.endswith('_gaube'):
        art=n.split('_')[1];dm=4 if art=='biber' else 1;dt=(1.02,.86,.74) if art=='biber' else (1,1,1);s={'schindel':'schindelfern','schiefer':'schieferfern','biber':'ziegel'}.get(art,'brett1');D=[hol_teil(f'dach_{art}_feld_{q}')[0][2] for q in 'ab'];h=D[0];k=(h.mat==dm);e=gerade(h,k);c0=np.max(e[:,2]-STEIG*e[:,1])
        seite=(np.abs(g[:,0])>.3)&(g[:,2]>.3);A=[]
        for v in(-1,1):e=gerade(N,seite&(g[:,0]*v>0));u=np.abs(e[:,0]-1);A.append((u,e))
        u=np.concatenate([a[0] for a in A]);e=np.concatenate([a[1] for a in A]);m,z0=np.polyfit(u,e[:,2],1);r=e[:,2]-(z0+m*u);z0+=np.percentile(r,90);wb=u.max();y0=e[:,1].min();yb=lambda q:(z0+m*q-c0)/STEIG+.05
        b.tafel([(1+wb,y0,z0+m*wb),(1+wb,max(y0+.1,yb(wb)),z0+m*wb),(1,yb(0),z0),(1,y0,z0)],s,0,dt);b.tafel([(1-wb,max(y0+.1,yb(wb)),z0+m*wb),(1-wb,y0,z0+m*wb),(1,y0,z0),(1,yb(0),z0)],s,0,dt)
        yf=N.co[N.tri[N.mat==3]][...,1].min()+.06;wf=wb-.18;zu=c0+STEIG*yf-.1;b.tafel([(1-wf,yf,zu),(1+wf,yf,zu),(1+wf,yf,z0+m*wf-.03),(1,yf,z0-.05),(1-wf,yf,z0+m*wf-.03)],'brett1')
        for v in(-1,1):
            q=[(1+v*wf,yf,zu),(1+v*wf,yb(wf),z0+m*wf),(1+v*wf,yf,z0+m*wf)];b.tafel(q if v>0 else [q[0],q[2],q[1]],'brett1')
        Q=[(auswahl(d,(d.mat==dm)&(richtung(d)[:,2]>.3)),Matrix.Translation((0,i,i*STEIG))) for i,d in enumerate(D)];kn=(N.mat==3)|((N.mat==0)&(g[:,1]<-.5));_f[n]=fuege([(auswahl(N,kn),Matrix()),(b.fertig(),Matrix()),*Q]);return _f[n]
    elif n.startswith('dach_') and '_feld' in n:kn=(N.mat==(4 if 'biber' in n else 1))&(g[:,2]>-.2)
    elif n.startswith(('fenster','tuer_','laden')):
        # je Farbe und Seite eine Fläche: Glasflügel, Laden, Türblatt
        P=N.co[N.tri];a=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1);v=g[:,1]<-.5;c=N.co[:,0];mi=0 if not n.startswith('laden') else None;L=[]
        ma=3 if n.startswith('fenster') else 0;Q=v&(N.mat==ma);X=P[Q]
        gr=[Q] if n.startswith(('fenster','tuer_')) else [Q&(P[...,0].mean(1)<X[...,0].mean()),Q&(P[...,0].mean(1)>=X[...,0].mean())]
        for q in gr:
            i=np.nonzero(q)[0];j=i[np.argmax(a[i])];p,uv=P[j],N.uv[j];x0,x1=P[q][...,0].min(),P[q][...,0].max();z0,z1=P[q][...,2].min(),P[q][...,2].max();y=P[q][...,1].min();
            k=[(x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1)];lo,hi=uv.min(0),uv.max(0);uv=np.array([[lo[0],lo[1]],[lo[0],hi[1]],[hi[0],hi[1]],[hi[0],lo[1]]]) # Faser senkrecht, im Farbband bleiben
            if n.startswith('fenster'):uv=np.array([N.uv[q].reshape(-1,2).min(0),N.uv[q].reshape(-1,2).max(0)]);uv=np.array([[uv[0,0],uv[1,1]],[uv[1,0],uv[1,1]],[uv[1,0],uv[0,1]],[uv[0,0],uv[0,1]]])
            t=np.array([[0,1,2],[0,2,3]]);L.append((Netz(np.array(k,np.float32),t,np.tile(np.array([0,-1,0],np.float32),(2,3,1)),uv[t].astype(np.float32),np.tile(N.fa[q].mean((0,1)),(2,3,1)).astype(np.float32),np.full(2,ma)),Matrix()))
        _f[n]=fuege(L);return _f[n]
    if kn is None:_f[n]=N
    else:N=auswahl(N,kn);_f[n]=fuege([(N,Matrix()),(b.fertig(),Matrix())]) if b.f else N
    return _f[n]
def stuecke(N):
    t=N.tri;_,i=np.unique(np.round(N.co,3),axis=0,return_inverse=True);i=i.reshape(-1);t=i[t];l=np.arange(i.max()+1)
    while True:
        m=l[t].min(1);q=l.copy();np.minimum.at(q,t.reshape(-1),m.repeat(3));q=q[q]
        if (q==l).all():return l[t[:,0]]
        l=q
def bau(h,wandel,grenze=2000):
    h=type('F',(),dict(l=[q for q in h.l if not q[0].startswith(('muehlrad','glocke','spur_putz','spur_ziegel'))],matrix=h.matrix,name=h.name,art=getattr(h,'art',None)))
    W=np.concatenate([np.full(len(teil(q[0])),next((g for s,g in VOR if q[0].startswith(s)),1.)) for q in h.l]);N=wandel(fuege([(leben.je_stueck(teil(q[0]),q,h) if h.art is not None else teil(q[0]),h.matrix(q)) for q in h.l]));W[(N.mat==3)|(N.mat==6)]*=30;m=aussen(N,60,0.,-.05);N=auswahl(N,m);W=W[m];N=verdeckung(N,16,2.0,0.,.35,raster=.04);N.fa[...,3]=np.clip(N.fa[...,3],.3,None)
    k=stuecke(N);P=N.co[N.tri];a=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1)/2;A=np.bincount(k,a);Z_=np.bincount(k);f=A/np.maximum(Z_,1);H=np.full(len(A),-9.);np.maximum.at(H,k,P[...,2].max(1));f*=np.bincount(k,W)/np.maximum(Z_,1);f*=np.where(H>H.max()-2.6,4,1);o=np.argsort(-f);o=o[Z_[o]>0];w=o[np.cumsum(Z_[o])<=grenze];print('FERN',h.name if hasattr(h,'name') else '',len(N),'->',int(Z_[w].sum()),flush=True);return auswahl(N,np.isin(k,w))
if __name__=='__main__':
    import haeuser as H,spieler,dorf,stadt
    for n in sys.argv[sys.argv.index('--')+1:]:
        h=H.fertigen(n);N=bau(h,lambda N:H.altere(H.biege(N,h.saat,h.durchhang),h.saat));N=leben.altern(N,h,3)[0] if getattr(h,'fein',0) else N;np.savez(f'{ARBEIT}/fern-{n}.npz',**{k:getattr(N,k) for k in('co','tri','no','uv','fa','mat')})
