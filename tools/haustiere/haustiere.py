"""Hund und Katze: Körper aus Muskeln und Knochen (Abstandsfeld), Gelenke, Augen mit Lidern, Ohren, Zehen und Haarkarten mit Wuchsrichtung. Eigene Formen, keine Vorlage.
Aufruf: blender -b -t 2 --factory-startup --python tools/haustiere/haustiere.py -- ORDNER_MIT_STRAEHNEN BILDORDNER [hund,katze] [Ansichten] [Proben]
Raum wie in Unity: Meter, Ursprung am Boden, Nase in -Z, y oben. Blender-Raum = (x,z,y)."""
import bpy,sys,math,os
import numpy as np
import openvdb
arg=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
rng=np.random.default_rng(11);V3=lambda *a:np.array(a,float)
def c(h):return np.array([(h>>16)&255,(h>>8)&255,h&255],float)
def norm(a):return a/(np.linalg.norm(a,axis=-1,keepdims=True)+1e-12)
def glatt(a,b,x):t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def rausch(p,f,s=0.):
    q=p*f+s;return (np.sin(q[:,0]*1.7+1.3*np.sin(q[:,1]*2.1))+np.sin(q[:,1]*2.3+q[:,2]*1.1)+np.sin(q[:,2]*1.9+1.7*np.sin(q[:,0]*1.3)))/3
class Form:
    def __init__(s,name):s.name=name;s.g={};s.vater={};s.ordnung=[];s.k=[];s.augen=[];s.dellen=[]
    def gelenk(s,n,p,vater=None):s.g[n]=V3(*p);s.vater[n]=vater;s.ordnung.append(n)
    def kap(s,b,a,e,ra,re,quer=1.,k=.02):s.k.append((b,V3(*a),V3(*e),ra,re,quer,k))
    def kette(s,b,pr,quer=1.,k=.02):
        for(p,r),(q,t) in zip(pr,pr[1:]):s.kap(b,p,q,r,t,quer,k)
def abstand(k,P):
    b,a,e,ra,re,quer,_=k;m=V3(1/quer,1,1);A=a*m;E=e*m;Q=P*m;d=E-A;l=max(1e-9,d@d);t=np.clip((Q-A)@d/l,0,1)
    return (np.linalg.norm(Q-A-t[:,None]*d,axis=1)-(ra+(re-ra)*t))*min(1,quer)
def feld(f,P):
    D=np.full(len(P),9.)
    for k in f.k:
        d=abstand(k,P);w=k[6];h=np.clip(.5+.5*(D-d)/w,0,1);D=D*(1-h)+d*h-w*h*(1-h)
    for a in f.augen:
        q=P-a['ort'];x,y,z=q@a['u'],q@a['v'],q@a['a'];r=a['r']
        nah=np.linalg.norm(q,axis=1)<4*r;kug=np.linalg.norm(q,axis=1)-r*f.lid;w=r*.55;h=np.clip(.5+.5*(D-kug)/w,0,1);D=np.where(nah,D*(1-h)+kug*h-w*h*(1-h),D)
        x_=x/(a['breit']*r);oben=a['auf']*r*np.maximum(0,1-np.abs(x_)**2.2);unten=a['ab']*r*np.maximum(0,1-np.abs(x_)**2.2)
        sp=np.maximum(np.maximum(y-a['schraeg']*x-oben,-(y-a['schraeg']*x)-unten),np.maximum(r*.35-z,(np.abs(x_)-1)*r));w=r*.16;h=np.clip(.5-.5*(D+sp)/w,0,1);D=np.where(nah,D*(1-h)-sp*h+w*h*(1-h),D)
    for g in f.dellen:D=D+g(P)
    return D
def grad(f,P,e=.0015):return norm(np.stack([feld(f,P+np.eye(3)[j]*e)-feld(f,P-np.eye(3)[j]*e) for j in range(3)],1))
def huelle(f,h):
    """Erst grob, dann nur in der Nähe der Haut fein."""
    r=lambda k:max(k[3],k[4])*max(1,k[5])+.02
    lo=np.min([np.minimum(k[1],k[2])-r(k) for k in f.k],0);hi=np.max([np.maximum(k[1],k[2])+r(k) for k in f.k],0);F=6;n=(np.ceil((hi-lo)/(h*F)).astype(int)+1)
    ax=[lo[i]+h*F*(np.arange(n[i])+.5-.5/F) for i in range(3)];G=feld(f,np.stack(np.meshgrid(*ax,indexing='ij'),-1).reshape(-1,3)).reshape(n)
    D=np.repeat(np.repeat(np.repeat(np.sign(G)*h*4,F,0),F,1),F,2).astype(np.float32);nah=np.argwhere(np.abs(G)<h*F*1.6);o=np.stack(np.meshgrid(*[np.arange(F)]*3,indexing='ij'),-1).reshape(-1,3)
    for teil in np.array_split(nah,max(1,len(nah)//1500)):
        j=(teil[:,None]*F+o).reshape(-1,3);D[j[:,0],j[:,1],j[:,2]]=np.clip(feld(f,lo+j*h),-4*h,4*h)
    g=openvdb.FloatGrid();g.background=4*h;g.copyFromArray(D);v,q=g.convertToQuads(0.);return lo+v*h,q
def netz(f,h,ziel,wichtig):
    import hashlib,tempfile
    probe=np.random.default_rng(5).uniform(-1,1,(4000,3))*V3(.12,.36,.55)+V3(0,.36,0);wert=np.concatenate([feld(f,probe*s) for s in(1,.5)]);ort=os.path.join(tempfile.gettempdir(),'haustier_%s.npz'%hashlib.md5(repr([(k[0],k[1].tolist(),k[2].tolist())+k[3:] for k in f.k]).encode()+repr([sorted((a,np.asarray(b).tolist()) for a,b in x.items()) for x in f.augen]).encode()+np.round(wert,6).tobytes()+repr((h,ziel,NETZSTAND)).encode()).hexdigest())
    if os.path.exists(ort):d=np.load(ort);return d['p'],d['n'],d['i']
    r=netz_neu(f,h,ziel,wichtig);np.savez(ort,p=r[0],n=r[1],i=r[2]);return r
NETZSTAND=5 # erhöhen, wenn sich Dellen oder Wichtigkeit ändern
def netz_neu(f,h,ziel,wichtig):
    v,q=huelle(f,h);m=bpy.data.meshes.new(f.name);m.from_pydata(v[:,[0,2,1]].tolist(),[],q.astype(int).tolist());m.update();o=bpy.data.objects.new(f.name,m);bpy.context.collection.objects.link(o)
    vg=o.vertex_groups.new(name='w');w=np.rint(wichtig(v)*8)/8
    for s in np.unique(w):vg.add(np.where(w==s)[0].tolist(),float(s),'REPLACE')
    o.modifiers.new('t','TRIANGULATE');d=o.modifiers.new('d','DECIMATE');d.ratio=min(1,ziel/(2*len(q)));d.vertex_group='w';d.vertex_group_factor=1.;d.invert_vertex_group=True
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();p=np.array([x.co for x in e.vertices])[:,[0,2,1]];i=np.array([x.vertices for x in e.polygons]).reshape(-1,3);bpy.data.objects.remove(o)
    for _ in range(3):p=p-grad(f,p)*np.clip(feld(f,p),-h,h)[:,None]*.8
    n=grad(f,p,.002);k=np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]])
    if (k*n[i[:,0]]).sum()<0:i=i[:,::-1]
    return p,n,i
def gewichte(f,P):
    n=len(f.ordnung);W=np.zeros((len(P),n))
    for k in f.k:j=f.ordnung.index(k[0]);W[:,j]=np.maximum(W[:,j],np.exp(-np.maximum(abstand(k,P),-.01)/f.weich))
    o=np.argsort(-W,axis=1)[:,:4];a=np.take_along_axis(W,o,1);a=np.maximum(0,a-.02*a[:,:1]);return o,a/(a.sum(1,keepdims=True)+1e-12)
class Teil:
    """Ein Netz mit Punkten, Normalen, Farbe (0..255), uv, Gelenk 1, Gelenk 2, Gewicht 2 und Dreiecken."""
    def __init__(s,name,p,n,col,uv,o,w,i,rau=.8,glanz=.3):s.name=name;s.p=p;s.n=n;s.col=np.clip(col,0,255);s.uv=uv;s.o=o;s.w=w;s.i=np.asarray(i);s.rau=rau;s.glanz=glanz;k=np.cross(p[s.i[:,1]]-p[s.i[:,0]],p[s.i[:,2]]-p[s.i[:,0]]);s.i=s.i[:,::-1] if name!='Fell' and (k*n[s.i[:,0]]).sum()<0 else s.i
def fest(f,b,N):j=f.ordnung.index(b);return np.tile([j]*4,(N,1)),np.tile([1.,0,0,0],(N,1))
def gitter(a,b,ring=False):
    x=np.arange(a*b).reshape(a,b);A,B,C,D=x[:-1,:-1].ravel(),x[1:,:-1].ravel(),x[1:,1:].ravel(),x[:-1,1:].ravel();return np.concatenate([np.stack([A,B,C],1),np.stack([A,C,D],1)])
def augapfel(f,a,farben,schlitz):
    """Kugel mit Hornhaut: Iris und Pupille als Eckfarbe auf einem dichten Netz um die Blickachse."""
    nr,nu=34,40;t=np.concatenate([np.linspace(0,.95,26),np.linspace(1.05,2.2,8)]);u=np.linspace(0,2*np.pi,nu+1);T,U=np.meshgrid(t,u,indexing='ij');r=a['r']
    d=np.stack([np.sin(T)*np.cos(U),np.sin(T)*np.sin(U),np.cos(T)],-1).reshape(-1,3);T,U=T.ravel(),U.ravel();R=np.sin(T);iris=a['iris']
    buckel=1+.07*np.clip(1-(R/iris)**2,0,1)*(T<1.5);r=r*1.035;bl=norm(a['blick']);bu=norm(np.cross(V3(0,1,0),bl))*np.sign(bl[0]);bv=np.cross(bl,bu);bv=bv*np.sign(bv[1]);p=a['ort']+r*buckel[:,None]*(d[:,:1]*bu+d[:,1:2]*bv+d[:,2:]*bl);n=norm(p-a['ort'])
    x,y=d[:,0]/iris,d[:,1]/iris;rr=np.hypot(x,y);pup=np.hypot(x/schlitz[0],y/schlitz[1]);aussen,innen,rand,weiss=[c(q) for q in farben]
    faser=.5+.5*np.sin(U*23+3*np.sin(U*7))*.6+.2*np.sin(U*51);col=innen+(aussen-innen)*np.clip(glatt(.35,.95,rr)+.25*(faser-.5),0,1)[:,None];col=col+(rand-col)*glatt(.84,.98,rr)[:,None];col=col+(weiss-col)*glatt(1.0,1.10,rr)[:,None]
    col=col+(c(0x060505)-col)*(1-glatt(.92,1.08,pup))[:,None];col=np.where((T>1.5)[:,None],weiss,col)
    # Schatten unter dem Oberlid
    col=col*(1-.55*glatt(.1,.75,d[:,1]))[:,None]
    o,w=fest(f,'kopf',len(p));return Teil('Auge',p,n,col,np.stack([U,T],1),o,w,gitter(nr,nu+1),.04,.6)
def ohr(f,v,name,fuss,laenge,breite,hoch,aussen,mulde,knick,farbe,dick=.0022,spitz=.7,ab=.52):
    """Ohrmuschel als Schale mit zwei Seiten. hoch = Richtung zur Spitze, aussen = Richtung der Öffnung."""
    h=norm(V3(v*hoch[0],hoch[1],hoch[2]));z=V3(v*aussen[0],aussen[1],aussen[2]);z=norm(z-h*(z@h));q=np.cross(h,z);A,B=20,15;U,W=np.meshgrid(np.linspace(0,1,A),np.linspace(-1,1,B),indexing='ij')
    br=breite*.5*(np.clip(1-U,0,1)**spitz*(1+.55*U)*(.86+.14*np.minimum(1,U*4))+.02);w_=W*mulde;F=V3(v*fuss[0],fuss[1],fuss[2])
    # Knick: Der obere Teil kippt nach vorn über.
    s=np.maximum(0,U-ab)*laenge;wi=glatt(ab-.08,ab+.16,U)*knick;hy=np.minimum(U,ab)*laenge+s*np.cos(wi);vz=s*np.sin(wi)
    basis=F+hy[...,None]*h+(br*np.sin(w_)/max(.2,np.sin(mulde)))[...,None]*q+(br*(1-np.cos(w_))*1.1+vz+.0*U)[...,None]*z
    # Der Ansatz sinkt in den Schädel, sonst steht die äußere Ecke frei.
    fl=basis.reshape(-1,3);tief=feld(f,fl);tief=tief[0] if isinstance(tief,tuple) else tief;an=glatt(.34,.0,U).ravel();fl=fl-grad(f,fl,.003)*(np.maximum(0,tief+.0025)*an)[:,None];basis=fl.reshape(basis.shape)
    du=np.gradient(basis,axis=0);dw=np.gradient(basis,axis=1);n=norm(np.cross(du,dw));n*=np.sign((n*z).sum(-1).mean());d=dick*(np.clip(1-W**4,0,1)*(1-U**6)+.05)[...,None]
    P=np.concatenate([(basis+n*d).reshape(-1,3),(basis-n*d).reshape(-1,3)]);N=np.concatenate([n.reshape(-1,3),-n.reshape(-1,3)]);i=gitter(A,B);k=np.cross(P[i[:,1]]-P[i[:,0]],P[i[:,2]]-P[i[:,0]])
    if (k*N[i[:,0]]).sum()<0:i=i[:,::-1]
    i=np.concatenate([i,i[:,::-1]+A*B]);u=np.tile(U.ravel(),2);w=np.tile(np.abs(W).ravel(),2);inn=np.r_[np.ones(A*B),np.zeros(A*B)];col=farbe(P,u,w,inn)
    j0,j1=f.ordnung.index(name+'0'),f.ordnung.index(name+'1');ge=glatt(ab-.12,ab+.12,u);t=Teil('Ohr',P,N,col,np.stack([u,w],1),np.tile([j0,j1,j0,j0],(len(P),1)),np.stack([1-ge,ge,0*ge,0*ge],1),i);t.u=u;t.quer=np.tile(W.ravel(),2);t.innen=inn;t.h=h;t.q=q;t.z=z;return t
def pfote(f,b,x,z,m,krallen):
    f.kap(b,(x,.024*m,z+.004*m),(x,.020*m,z-.012*m),.0185*m,.017*m,1.05,.008*m);v=np.sign(x)
    for o in(-1.5,-.5,.5,1.5):
        a=abs(o);xx=x+o*.0125*m;vorn=z-(.043-.009*(a>1))*m;f.kap(b,(x+o*.0085*m,.029*m,z-.010*m),(xx,.0205*m,vorn+.012*m),.0100*m,.0098*m,1,.004*m);f.kap(b,(xx,.0205*m,vorn+.012*m),(xx,.0115*m,vorn),.0098*m,.0088*m,1,.003*m)
        krallen.append((b,V3(xx,.0125*m,vorn-.005*m),V3(xx,.0045*m,vorn-.0175*m),.0032*m))
def kegel(f,b,a,e,r,farbe):
    d=norm(e-a);q=norm(np.cross(d,V3(1,0,0)));h=np.cross(d,q);u=np.linspace(0,2*np.pi,9);T=np.linspace(0,1,5);P=[];N=[]
    for t in T:
        rr=r*(1-t**1.6)+.0002;ring=np.cos(u)[:,None]*q+np.sin(u)[:,None]*h;P.append(a+(e-a)*t+V3(0,.18*np.linalg.norm(e-a)*np.sin(np.pi*t),0)+ring*rr);N.append(ring)
    P=np.concatenate(P);o,w=fest(f,b,len(P));return Teil('Kralle',P,np.concatenate(N),np.tile(c(farbe),(len(P),1)),P[:,:2],o,w,gitter(5,9),.35,.4)
# ---------------------------------------------------------------- Fell
def wuchs(leit,P,s):
    """Leitstellen (|x|,y,z,(dx,dy,dz),Länge,Abstand): weich gemischt. Liefert Richtung, Länge und Abheben."""
    G=np.array([l[:3] for l in leit]);R=norm(np.array([l[3] for l in leit],float));L=np.array([l[4] for l in leit]);H=np.array([l[5] for l in leit]);v=np.where(P[:,0]<0,-1.,1.);Q=P*np.stack([v,v*v,v*v],1)
    d=((Q[:,None]-G)**2).sum(2);w=np.exp(-(d-d.min(1,keepdims=True))/(2*s*s));w/=w.sum(1,keepdims=True);r=w@R;r[:,0]*=v;return norm(r),np.exp(w@np.log(L)),w@H
def karten(f,ort,n,richt,lang,heb,breit,col,o,w,art,seg,fall,wirr=.22,dunkel=.62,rollen=.5):
    kurz=glatt(1.1*f.langab,.35*f.langab,lang)[:,None];dunkel=dunkel+(.93-dunkel)*kurz
    """Eine Karte je Punkt: schmaler Streifen mit Strähnenbild, folgt dem Wuchs und fällt mit der Schwere."""
    M=len(ort);r=richt-n*(richt*n).sum(1)[:,None];r=norm(r);q=norm(np.cross(r,n));r=norm(r+q*rng.normal(0,wirr,(M,1)));q=norm(np.cross(r,n));q=norm(q+n*rng.normal(0,rollen,(M,1))*.6*(1-.85*kurz));T=np.linspace(0,1,seg+1);P=[];N=[];C=[];U=[];Q=[]
    sp=rng.integers(0,4,M);zeile=np.where(art,0,1);spiegel=rng.random(M)<.5;ton=rng.normal(1,.085,(M,1))*(1-.6*kurz)+.6*kurz;x=ort-n*(lang*.05+.0006)[:,None];ri=norm(r+n*(heb*2.2)[:,None])
    for j,t in enumerate(T):
        if j:x=x+ri*(lang/seg)[:,None];ri=norm(ri-n*(heb*2.2/seg)[:,None]*1.25+V3(0,-1,0)*(fall*lang/seg*9)[:,None])
        b=(breit*(1-.25*t))[:,None]*.5
        for s in(-1,1):P.append(x+q*b*s);N.append(norm(n+(q*s*.35+ri*.10)*(1-.9*kurz)));l=np.where(spiegel,-s,s)*.5+.5;U.append(np.stack([(sp+.02+.96*l)/4,(1-zeile)*.5+.004+.492*t],1));C.append(col*ton*(dunkel+(1.04-dunkel)*min(1,t*1.7)))
    K=2*(seg+1);P=np.stack(P,1).reshape(-1,3);N=np.stack(N,1).reshape(-1,3);C=np.stack(C,1).reshape(-1,3);U=np.stack(U,1).reshape(-1,2);tri=np.concatenate([[[2*j,2*j+1,2*j+3],[2*j,2*j+3,2*j+2]] for j in range(seg)]);i=(np.arange(M)[:,None,None]*K+tri).reshape(-1,3)
    t=Teil('Fell',P,N,C,U,np.repeat(o,K,0),np.repeat(w,K,0),i,.55,.35);t.seg=seg;return t
def fell(f,haut,leit,farbe,streu,frei,lagen,spanne,menge=1.,fallen=1.):
    p,n,i=haut.p,haut.n,haut.i;mi=p[i].mean(1);_,l,_=wuchs(leit,mi,streu);fl=.5*np.linalg.norm(np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]]),axis=1);br=np.clip(l*f.fuelle,*spanne);g=fl/(l*br)*lagen*glatt(f.karteab,f.karteab*2.4,l)*menge*np.clip(frei(mi),0,1);M=int(g.sum())
    t=rng.choice(len(i),M,p=g/g.sum());b=rng.dirichlet((1,1,1),M);q=(p[i[t]]*b[:,:,None]).sum(1);nn=norm((n[i[t]]*b[:,:,None]).sum(1));r,l,h=wuchs(leit,q,streu);l*=rng.uniform(.72,1.22,M);gut=(frei(q+r*(l*1.05)[:,None]+nn*(l*h)[:,None])*frei(q+r*(l*.5)[:,None])>rng.random(M));q,nn,r,l,h,t=q[gut],nn[gut],r[gut],l[gut],h[gut],t[gut];M=len(q);br=np.clip(l*f.fuelle,*spanne)*rng.uniform(.8,1.25,M);lang=l>.026;art=l>.0095;col=farbe(q+nn*0,nn);o,w=haut.o[i[t,0]],haut.w[i[t,0]];aus=[]
    for m,seg in((lang,4),(~lang,2)):
        if m.any():aus.append(karten(f,q[m],nn[m],r[m],l[m],h[m]*rng.uniform(.6,1.5,m.sum()),br[m],col[m],o[m],w[m],art[m],seg,np.full(m.sum(),fallen)))
    return aus
def tasthaar(f,b,wurzel,ende,r,farbe,durchhang=.12):
    T=np.linspace(0,1,8);d=ende-wurzel;l=np.linalg.norm(d);q=norm(np.cross(d,V3(0,1,0)));h=norm(np.cross(q,d));P=[];N=[]
    for t in T:
        m=wurzel+d*t+V3(0,-durchhang*l*t*t,0)
        for k in range(3):e=np.cos(k*2.094)*q+np.sin(k*2.094)*h;P.append(m+e*r*(1-t*.92));N.append(e)
    i=[[3*a+k,3*a+(k+1)%3,3*a+3+k] for a in range(7) for k in range(3)]+[[3*a+(k+1)%3,3*a+3+(k+1)%3,3*a+3+k] for a in range(7) for k in range(3)];o,w=fest(f,b,24);return Teil('Tasthaar',np.array(P),np.array(N),np.tile(c(farbe),(24,1)),np.zeros((24,2)),o,w,i,.4,.4)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'hautbild.py'),encoding='utf8').read())
ORDNER=arg[0] if arg else '.'
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'haltung.py'),encoding='utf8').read())
def misch(a,h,t):return a+(c(h)-a)*np.clip(t,0,1)[:,None]
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'hund.py'),encoding='utf8').read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'katze.py'),encoding='utf8').read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'schau.py'),encoding='utf8').read())
