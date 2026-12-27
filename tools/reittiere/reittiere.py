"""Aschhirsch und Glutläufer (Auerochse, auch Zugtier) mit Fell, Sattel, Zaumzeug und Zuggeschirr.
Aufruf: blender --background --python tools/reittiere/reittiere.py -- ZIELORDNER [BILDORDNER]
Schreibt Wild3.bin und Wild4.bin im Format AWD3 (Spiel/Jagdtier.cs). Körper und Fell wie Wolf und Bär (tools/raubwild/raubwild.py).
Raum: Meter, Ursprung am Boden, Nase in -Z. In der Datei durch MASS geteilt, damit Wildgang.cs seine Schritte in Hirschgröße rechnet.
Teile (maske, bruch): Körper nah (1,0) · Büschel unter dem Sattel (16,0) · Körper fern (2,1) · Sattelzeug (4,2) · Zuggeschirr (8,2) · Steigbügel (64) · Riemen (128)."""
import sys,os,struct,math
from pathlib import Path
QUELLE=(Path(__file__).resolve().parents[1]/'raubwild/raubwild.py').read_text('utf-8').split('# --- Wolf')[0]
A=QUELLE.index("    uv=np.where(bein[:,None]");B=QUELLE.index("    col=np.clip(farbe(p,n,o[:,0])")
# Haarmuster: je Dreieck eine Richtung (Rumpf nach hinten, Läufe nach unten, Hals den Hals hinab), in Metern. Punkte an Übergängen doppelt, sonst verschmiert das Muster zu Marmor.
QUELLE=QUELLE[:A]+"""    nam=np.array(f.ordnung)[o[:,0]];hals=nam=='hals';k=np.abs(n[i].mean(1));quer_=k[:,0]>np.where(bein[i[:,0]],k[:,2],k[:,1]);ka=np.where(bein[i[:,0]],0,np.where(hals[i[:,0]],4,2))+~quer_
    key,wo=np.unique((i*6+ka[:,None]).ravel(),return_inverse=True);alt,ka=key//6,key%6;i=wo.reshape(-1,3);p,n,o,w,ao=p[alt],n[alt],o[alt],w[alt],ao[alt];nam=nam[alt];bein=bein[alt];h_=HALS/np.linalg.norm(HALS);laengs=p@h_;neben=p[:,1]*h_[2]-p[:,2]*h_[1]
    uv=np.stack([np.choose(ka,[p[:,2],p[:,0],p[:,1],p[:,0],neben,p[:,0]]),np.choose(ka,[-p[:,1],-p[:,1],p[:,2],p[:,2],laengs,laengs])],1)
"""+QUELLE[B:]
QUELLE=QUELLE.replace('strich[be]=[0,-1,.25]',"strich[be]=[0,-1,.25];strich[nam[i[t,0]]=='hals']=HALS").replace('8600 if stufe==0 else 1900','BUESCHEL if stufe==0 else BUESCHEL//5')
QUELLE=QUELLE.replace('a=m-nn*.006','a=m-nn*(len_*.07)[:,None]').replace('a+r*L-nn*L*.12','a+r*L-nn*L*.05')
assert 'len_*.07' in QUELLE and 'L*.05]' in QUELLE and '=HALS' in QUELLE and QUELLE.count('BUESCHEL')==2
BUESCHEL=12500
exec(QUELLE)
HALS=np.array([0,-.86,.50])
LEDER,DUNKEL,SCHWARZ,NAHT,EISEN,MESSING=0x59351f,0x3d2417,0x2c1d15,0xc9a877,0x6d6a66,0xb08a4a
def b8(a):return np.rint(a).clip(0,255).astype('u1').tobytes()
def norm(a):return a/(np.linalg.norm(a,axis=-1,keepdims=True)+1e-12)
def spline(p,n):
    """Weicher Zug durch die Punkte (Catmull-Rom), n gleichmäßige Stellen."""
    p=np.asarray(p,float);q=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]);o=[]
    for i in range(len(p)-1):
        t=np.linspace(0,1,24,endpoint=False)[:,None];a,b,d,e=q[i:i+4];o.append(.5*(2*b+(d-a)*t+(2*a-5*b+4*d-e)*t*t+(3*b-a-3*d+e)*t**3))
    o=np.vstack(o+[p[-1:]]);l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(o,axis=0),axis=1))];u=np.linspace(0,l[-1],n);return np.stack([np.interp(u,l,o[:,j]) for j in range(3)],1)
def lauffell(p,na,l,oben):
    """Fell an den Läufen: oben so lang wie am Rumpf, zum Gelenk hin auslaufend. Gleich lange Büschel bis zur Kante wirken aufgeklebt."""
    for b in('hinterL0','hinterR0','vorL0','vorR0'):
        k=na==b
        if k.any():y=p[k,1];t=(y-y.min())/(np.ptp(y)+1e-9);l[k]=np.interp(t,[0,.25,.6,1],[.006,.012,.018,oben])
    return l
def teilform(f,*namen):
    g=Form(f.name);g.g=f.g;g.ordnung=f.ordnung;g.k=[k for k in f.k if k[0] in namen];return g
def grad(f,P,e=.004):return norm(np.stack([feld(f,P+np.eye(3)[j]*e)-feld(f,P-np.eye(3)[j]*e) for j in range(3)],1))
def auf(f,P,n=9):
    """Punkte auf die Haut ziehen; liefert Ort und Normale."""
    P=np.array(P,float)
    for _ in range(n):P=P-grad(f,P)*np.clip(feld(f,P),-.05,.05)[:,None]
    return P,grad(f,P)
class Zeug:
    """Lederzeug. Gewichte wie die Haut darunter, aber nur an den genannten Gelenken, damit es dem Rücken folgt und nicht den Beinen."""
    def __init__(z,f,s,*gelenke):z.f=f;z.s=s;z.h=teilform(f,*gelenke)
    def netz(z,p,i,farbe,rau,art=0,ao=1.,n=None):
        p=np.asarray(p,float);N=len(p);i=np.asarray(i)
        if n is None:
            n=np.zeros((N,3));k=np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]])
            for j in range(3):np.add.at(n,i[:,j],k)
            n=norm(n)
        farbe=c(farbe) if isinstance(farbe,int) else np.asarray(farbe,float);farbe=np.broadcast_to(farbe,(N,3))
        o,w=gewichte(z.h,p);z.s.dazu(p,n,np.concatenate([np.clip(farbe,0,255),np.zeros((N,1))],1),p[:,[0,2]]*1.,np.stack([np.full(N,float(art)),np.full(N,.02),np.broadcast_to(rau,(N,)),np.broadcast_to(ao,(N,))],1),np.concatenate([o,w[:,None]],1),i)
    def gitter(z,P,aussen,farbe,rau,ao=1.,art=0,ring=False):
        a,b=P.shape[:2];i=[]
        idx=np.arange(a*b).reshape(a,b);A=idx[:-1,:-1].ravel();B=idx[1:,:-1].ravel();C=idx[1:,1:].ravel();D=idx[:-1,1:].ravel()
        i=np.concatenate([np.stack([A,B,C],1),np.stack([A,C,D],1)])
        if ring:E,F=idx[-1,:],idx[0,:];i=np.concatenate([i,np.stack([E[:-1],F[:-1],F[1:]],1),np.stack([E[:-1],F[1:],E[1:]],1)])
        p=P.reshape(-1,3);k=np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]])
        if (k*aussen.reshape(-1,3)[i[:,0]]).sum()<0:i=i[:,::-1]
        f=lambda x:x if np.isscalar(x) else np.asarray(x).reshape((-1,3) if np.ndim(x)==3 else -1)
        z.netz(p,i,f(farbe),f(rau),art,f(ao))
    def riemen(z,punkte,breit,dick,farbe=LEDER,feld_=None,hoch=0.,rau=.52,n=None,ring=False,rund=False,quer=None,fest=False,art=0,abrieb=0.,weich=0,eng=False):
        """Riemen auf der Haut: Mitte wird aufgelegt, Ränder ebenso, Kanten abgerundet und heller gerieben."""
        f=feld_ or z.h;p=np.asarray(punkte,float)
        if ring:p=np.vstack([p,p[:1]])
        n=n or max(8,int(np.linalg.norm(np.diff(p,axis=0),axis=1).sum()/.014));m=spline(p,n)
        if ring:m=m[:-1]
        aussen=lambda q:q+grad(f,q)*np.maximum(0,-feld(f,q))[:,None]
        if fest:N=None
        else:
            m,_=auf(f,m)
            for _ in range(0 if ring else 14):m[1:-1]=(m[:-2]+2*m[1:-1]+m[2:])/4;m=aussen(m)
            for _ in range(weich):m=(np.roll(m,1,0)+2*m+np.roll(m,-1,0))/4;m=auf(f,m)[0] if eng else aussen(m)
            N=grad(f,m,.06 if weich else .02)
        hoehe=hoch(m) if callable(hoch) else np.full(len(m),float(hoch))
        T=norm(np.roll(m,-1,0)-np.roll(m,1,0)) if ring else norm(np.gradient(m,axis=0))
        if fest:N=norm(np.cross(T,np.cross(np.broadcast_to(quer,T.shape),T)))
        S=norm(np.cross(N,T))
        for _ in range(3):N=norm(N+np.roll(N,1,0)+np.roll(N,-1,0)) if ring else norm(np.vstack([N[:1]*2+N[1:2],N[:-2]+N[1:-1]+N[2:],N[-1:]*2+N[-2:-1]]))
        w=np.linspace(-1,1,13);h=np.maximum(0,1-np.abs(w)**(2. if rund else 9))**.5;h[[0,-1]]=-.25/max(.2,1)
        R=[]
        for a,b in zip(w,h):
            q=m+S*(a*breit*.5)
            if eng:q=auf(f,q)[0]
            elif not fest:q=aussen(aussen(q))
            R.append(q+N*(hoehe+dick*b)[:,None])
        P=np.stack(R,1);l=np.arange(len(m));rei=rausch(P.reshape(-1,3),33)
        kante=np.abs(w)**6;C=c(farbe)*(1+.10*rei[:,None])*(1+.38*np.tile(kante,len(m)))[:,None]
        if abrieb:
            # Blank geriebene, helle Stellen: unregelmäßig, vor allem auf der Wölbung und an den Flanken.
            q=P.reshape(-1,3);ab=np.clip(rausch(q,11)*1.1+.5*rausch(q,47)+.25,0,1)*np.clip(np.abs(q[:,0])/.35,.35,1)*abrieb;C=C*(1-ab[:,None])+np.array(c(0x8f7a60),float)*ab[:,None]
        AO=np.where(np.abs(w)>.97,.45,1.)
        z.gitter(P,np.repeat(N[:,None],13,1),C.reshape(P.shape),np.clip(rau+.1*rei,.3,.9).reshape(P.shape[:2]),np.broadcast_to(AO,P.shape[:2]),art,ring)
        return m+N*(hoehe+dick*1.02)[:,None],N,S,T
    def rohr(z,punkte,r,farbe,art=0,rau=.5,n=8,zu=True,ring=False,stufen=None,glatt_=True):
        p=np.asarray(punkte,float);r=np.broadcast_to(r,(len(p),)).astype(float)
        if glatt_ and not ring:
            k=stufen or len(p)*5;l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))];m=spline(p,k);r=np.interp(np.linspace(0,l[-1],k),l,r);p=m
        T=norm(np.roll(p,-1,0)-np.roll(p,1,0)) if ring else norm(np.gradient(p,axis=0))
        k=np.array([1.,0,0]) if abs(T[0,0])<.8 else np.array([0,0,1.]);K=[]
        for t in T:k=norm(k-(k@t)*t);K.append(k)
        K=np.array(K);L=np.cross(T,K);a=np.linspace(0,2*np.pi,n+1)
        O=np.cos(a)[None,:,None]*K[:,None]+np.sin(a)[None,:,None]*L[:,None];P=p[:,None]+O*r[:,None,None]
        farbe=np.asarray(farbe,float) if not isinstance(farbe,int) else c(farbe);C=np.broadcast_to(farbe if farbe.ndim==1 else np.stack([np.interp(np.linspace(0,1,len(p)),np.linspace(0,1,len(farbe)),farbe[:,j]) for j in range(3)],1)[:,None],P.shape)
        z.gitter(P,O,C,rau,1.,art,ring)
    def kreis(z,m,achse,R,r,farbe=MESSING,rau=.34,n=20):
        achse=norm(np.array(achse,float));u=norm(np.cross(achse,[0,1,.01]));w=np.cross(achse,u);a=np.linspace(0,2*np.pi,n,endpoint=False)[:,None];z.rohr(np.array(m)+(np.cos(a)*u+np.sin(a)*w)*R,r,farbe,4,rau,8,ring=True)
    def schnalle(z,m,N,T,b=.028,h=.022):
        S=norm(np.cross(N,T));e=[m+N*.012+S*x*b+T*y*h for x,y in((-1,-1),(1,-1),(1,1),(-1,1))];q=np.vstack([np.linspace(e[i],e[(i+1)%4],5)[:-1] for i in range(4)]);z.rohr(q,.0036,MESSING,4,.32,6,ring=True);z.rohr([m+N*.013-T*h,m+N*.016,m+N*.013+T*h],.0024,MESSING,4,.32,6)
    def naht(z,m,N,T,seit,schritt=.011):
        """Heller Faden: kurze erhabene Stiche längs einer Linie."""
        l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(m,axis=0),axis=1))];k=np.arange(schritt,l[-1]-schritt,schritt);I=lambda x:np.stack([np.interp(k,l,x[:,j]) for j in range(3)],1)
        M,n_,t,s=I(m),norm(I(N)),norm(I(T)),norm(I(seit));e=[M-t*.0033-s*.0011,M-t*.0033+s*.0011,M+t*.0033+s*.0011,M+t*.0033-s*.0011];P=np.stack([x+n_*.0012 for x in e]+[M+n_*.0026],1);N_=len(k)
        tri=np.array([[0,1,4],[1,2,4],[2,3,4],[3,0,4]]);i=(np.arange(N_)*5)[:,None,None]+tri;i=i.reshape(-1,3);p=P.reshape(-1,3);nn=np.repeat(n_,5,0);k_=np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]])
        if (k_*nn[i[:,0]]).sum()<0:i=i[:,::-1]
        z.netz(p,i,NAHT,.8,0,1.,nn)
def ruecken(f,s,z):
    """Punkt der Rückenhaut in Bogenlänge s neben der Mitte bei Tiefe z (beides Felder gleicher Form)."""
    form=s.shape;s=s.ravel();z=z.ravel();zz=np.linspace(z.min(),z.max(),48);th=np.linspace(0,2.35,140);T,Z=np.meshgrid(th,zz,indexing='ij');lo=np.zeros(T.size);hi=np.full(T.size,.9);d=np.stack([np.sin(T).ravel(),np.cos(T).ravel(),np.zeros(T.size)],1);o=np.stack([np.zeros(T.size),np.full(T.size,f.mitte),Z.ravel()],1)
    for _ in range(22):m=(lo+hi)/2;x=feld(f,o+d*m[:,None])<0;lo=np.where(x,m,lo);hi=np.where(x,hi,m)
    P=(o+d*lo[:,None]).reshape(*T.shape,3);L=np.concatenate([np.zeros((1,48)),np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=2),0)])
    j=np.interp(z,zz,np.arange(48));j0=np.minimum(46,j.astype(int));t=j-j0;aus=np.zeros((len(s),3))
    for u in range(48):
        for q,g in((j0==u,1-t),(j0+1==u,t)):
            if q.any():aus[q]+=np.stack([np.interp(np.abs(s[q]),L[:,u],P[:,u,k]) for k in range(3)],1)*g[q][:,None]
    aus[:,0]*=np.sign(s);n=grad(f,aus,.008);return aus.reshape(*form,3),n.reshape(*form,3)
def rand(n,fein=.02):
    """Teilung -1..1, an den Enden dicht, damit der Rand rund abfällt."""
    e=np.array([0,.25,.6,1.])*fein;return np.r_[-1+e,np.linspace(-1+fein*2.2,1-fein*2.2,n),(1-e)[::-1]]
def abfall(e,d):return np.sqrt(np.clip(1-(1-np.clip(e/d,0,1))**2,0,1))
def sattel(z,f,m):
    """m: z0 Sitzmitte, Decke (vorn, hinten, tief), Blatt (vorn, hinten, tief), Farben. Alles ist ein Höhenfeld über der Rückenhaut und biegt sich deshalb mit ihr."""
    h=teilform(f,'rumpf','brust','vorL0','vorR0','hinterL0','hinterR0');h.mitte=f.mitte;z0=m['z0']
    # Decke: Filz mit Webstreifen, unten frei fallend und leicht gewellt
    a,b=rand(120),rand(90,.03);A,B=np.meshgrid(a,b,indexing='ij');v,hi,tief=m['decke'];Z=(v+hi)/2+B*(hi-v)/2;ecke=np.clip((np.abs(B)-.72)/.28,0,1);L=tief*(1-.16*ecke**2.4)*(1+.012*np.sin(Z*31));S=A*L
    P,N=ruecken(h,S,Z);e=np.minimum((1-np.abs(A))*L,(1-np.abs(B))*(hi-v)/2);u=np.clip((np.abs(S)-.18)/(tief-.18),0,1)
    H=.020+.013*u**2*(1+np.sin(Z*46+1.7*np.sin(Z*17)+np.sign(S)))+.002*np.sin(S*90+Z*23)*u;D=np.where((np.abs(S)>.12)[...,None],norm(N+np.array([0,-.25,0])*u[...,None]),N)
    weit=np.maximum.accumulate(np.abs(P[len(a)//2:,:,0]),0);P[len(a)//2:,:,0]=weit;P[:len(a)//2+len(a)%2][::-1][:,:,0]=-weit[:len(a)//2+len(a)%2]
    grund,streif,saum=c(m['tuch'][0]),c(m['tuch'][1]),c(m['tuch'][2]);C=np.tile(grund,(*S.shape,1));kan=np.minimum((1-np.abs(A))*tief,(1-np.abs(B))*(hi-v)/2)
    for x,br,fa in((.055,.013,streif),(.080,.004,saum),(.030,.004,saum)):C=np.where((np.abs(kan-x)<br*.5+.001)[...,None],fa,C)
    C=np.where((kan<.012)[...,None],saum,C)
    web=.94+.06*np.sin(S*900)*np.sin(Z*900)+.05*rausch(P.reshape(-1,3),21).reshape(S.shape);z.gitter(P+D*(H*abfall(e,.012)-.004*(e<=0))[...,None],N,C*web[...,None],.88,.55+.45*abfall(e,.03))
    oben=lambda s_,z_:.022+.0*s_
    # Sattelblätter: Leder, vorn für das Knie vorgezogen
    v,hi,tief=m['blatt'];a,b=rand(96,.016),rand(104,.03);A,B=np.meshgrid(a,b,indexing='ij');Z=(v+hi)/2+B*(hi-v)/2;L=.13+(tief-.13)*(1-np.abs(B)**2.7)**(1/2.1);S=A*L;Z=Z-.055*np.clip(np.abs(S)/tief,0,1)**1.5;P,N=ruecken(h,S,Z);e=np.minimum((1-np.abs(A))*L,(1-np.abs(B))*(hi-v)/2)
    falte=np.zeros(S.shape)
    for q,(sm,zm,ri,la) in enumerate(((.20,z0-.075,.5,.07),(.225,z0-.05,.55,.08),(.25,z0-.02,.35,.06),(.21,z0+.045,-.4,.06),(.24,z0+.07,-.5,.07),(.31,z0-.04,.15,.09),(.335,z0+.03,-.2,.08))):
        dz=(Z-zm)-ri*(np.abs(S)-sm);falte+=np.exp(-(dz/.0075)**2-((np.abs(S)-sm)/la)**2*2)-.55*np.exp(-((dz-.013)/.009)**2-((np.abs(S)-sm)/la)**2*2)
    u=np.clip((np.abs(S)-.18)/(tief-.18),0,1);Hb=.024+.013*u**2+.012*u+.0085*abfall(e,.009)-.0042*falte;ab=.5+.5*rausch(P.reshape(-1,3),17).reshape(S.shape)
    C=c(m['leder'])*(1+.16*(ab-.5)-.16*np.clip(falte,-.3,1)+.34*np.exp(-(e/.008)**2)+.20*np.exp(-((np.abs(S)-.24)/.07)**2-((Z-z0+.02)/.09)**2))[...,None];D=P+N*Hb[...,None];z.gitter(D,N,C,np.clip(.50-.13*np.exp(-((np.abs(S)-.24)/.08)**2)+.14*np.clip(falte,0,1),.3,.8),.5+.5*abfall(e,.02)-.25*np.clip(falte,0,1))
    for se in(-1,1):
        t=np.linspace(-.97,.97,90);l=.13+(tief-.13)*(1-np.abs(t)**2.7)**(1/2.1)-.017;zz=(v+hi)/2+t*(hi-v)/2*.94-.055*np.clip(l/tief,0,1)**1.5;q,n=ruecken(h,se*l,zz);uu=np.clip((l-.18)/(tief-.18),0,1);q=q+n*(.0325+.013*uu**2+.012*uu)[:,None];T=norm(np.gradient(q,axis=0));z.naht(q,n,T,np.cross(n,T))
    # Bügelriemen: liegt vom Sitzrand bis zur Unterkante auf dem Blatt, erst ab der Schlaufe hängt er frei (Reitmass.Riemen).
    for se in(-1,1):
        w=np.linspace(.13,tief+.004,14);uu=np.clip((w-.18)/(tief-.18),0,1);q,n=ruecken(h,se*w,np.full(14,z0-.005)-0*w);z.riemen(q+n*(.0365+.013*uu**2+.012*uu)[:,None],.030,.007,DUNKEL,n=26,fest=True,quer=n.mean(0))
        k=q[-2]+n[-2]*.069;z.schnalle(k,n[-2],norm(q[-1]-q[-2]),.020,.014)
        if se>0:f.riemen=q[-1]+n[-1]*.0615
    # Sitz: Vorderzwiesel, Mulde und Hinterzwiesel aus einem Stück, Keder rundum
    v,hi=z0-.215,z0+.235;a,b=rand(64,.03),rand(96,.02);A,B=np.meshgrid(a,b,indexing='ij');br=lambda t:(.118+.075*glatt(-.55,.55,t))*(1-np.abs(t)**3.2)**.42+.012
    Z=(v+hi)/2+B*(hi-v)/2;L=br(B);S=A*L;Z=Z+.10*B.clip(0,1)*(-(S/.19)**2)*.9;P,N=ruecken(h,S,Z);t=Z-z0;hub=.030+.088*np.exp(-((t+.168)/.040)**2)*np.exp(-(S/.085)**2)+.050*np.exp(-((t+.15)/.07)**2)+.112*np.exp(-((B-.78)/.17)**2)*(1-.55*(S/.2)**2)
    quer=(1-np.abs(A)**3.4)**.62*abfall((1-np.abs(B))*(hi-v)/2,.034);fa=np.zeros(S.shape)
    for k in range(6):fa+=np.exp(-((t+.085-.017*k-.30*np.abs(S)*(1 if k<3 else -1))/.0042)**2)*np.exp(-((np.abs(S)-.095)/.040)**2)
    for k in range(5):fa+=.8*np.exp(-((np.abs(S)-.022-.028*k-.25*(t-.10).clip(0,1))/.0036)**2)*np.exp(-((t-.115)/.030)**2)
    U=norm(.45*N+np.array([0,.55,0]));Hs=.036+hub*quer-.0034*fa*quer;glanz=np.exp(-(S/.10)**2-(t/.10)**2);ab=rausch(P.reshape(-1,3),19).reshape(S.shape);C=c(m['sitz'])*(1+.07*ab-.17*np.clip(fa,0,1)+.17*glanz+.24*np.exp(-((t+.178)/.03)**2-(S/.05)**2))[...,None]
    O=P+U*Hs[...,None];z.gitter(O,np.broadcast_to(np.array([0,1.,0]),O.shape),C,np.clip(.47-.12*glanz+.1*fa,.28,.8),.62+.38*np.clip(quer,0,1)-.2*np.clip(fa,0,1));f.sitz=float(O[len(a)//2,np.argmin(np.abs(Z[len(a)//2]-z0)),1])
    w=np.linspace(0,2*np.pi,96,endpoint=False);t=np.sign(np.sin(w))*np.abs(np.sin(w))**.8;l=br(np.clip(t,-.995,.995))*np.sign(np.cos(w));lz=(v+hi)/2+t*(hi-v)/2;lz=lz-.09*t.clip(0,1)*(l/.19)**2;q,n=ruecken(h,l,lz);q=q+norm(.45*n+np.array([0,.55,0]))*.038;q=(np.roll(q,1,0)+2*q+np.roll(q,-1,0))/4;z.rohr(q,.0062,m['blattrand'],0,.45,7,ring=True)
    # Gurt mit Schnallen, Vorderzeug
    v_=m['blatt'][0]
    zg=m['gurt'];hz=teilform(f,'rumpf','brust');q,_=ruecken(h,np.array([tief+.035,m['decke'][2]]),np.full(2,zg));w0=math.degrees(math.atan2(q[0,0],q[0,1]-f.mitte));saum=q[1,1];ueber=lambda p:.006+.044*glatt(saum-.06,saum+.02,p[:,1])
    ang=np.radians(np.linspace(w0,360-w0,33));P=np.stack([np.sin(ang)*.42,f.mitte+np.cos(ang)*.42,np.full(33,zg)],1);z.riemen(P,.085,.010,DUNKEL,hz,ueber,.66);z.riemen(P,.030,.009,m['leder'],hz,lambda p:ueber(p)+.009,.5)
    for se in(-1,1):
        q,n=ruecken(h,np.array([se*(tief-.05)]*2),np.array([zg,zg+.01]));
        for dz in(-.024,.024):
            t=np.linspace(-.075,.05,8);q,n=ruecken(h,se*(tief+t),np.full(8,zg+dz));z.riemen(q+n*.05,.022,.006,m['leder'],n=16,fest=True,quer=n.mean(0));z.schnalle(q[5]+n[5]*.052,n[5],norm(q[6]-q[5]),.016,.013)
    for se in(-1,1):
        w=m['brust'];q,n=ruecken(h,np.array([se*.27]),np.array([v_+.035]));z.kreis(q[0]+n[0]*.046,n[0],.020,.004);p=[q[0]]+[(se*x,y,q_) for x,y,q_ in w];M,n,S_,T=z.riemen(p,.036,.009,m['leder'],teilform(f,'brust','hals','vorL0','vorR0','rumpf'),lambda p:.012+.030*glatt(m['decke'][0]-.07,m['decke'][0],p[:,2]),.5);z.naht(M+S_*.013,n,T,S_);z.naht(M-S_*.013,n,T,S_)
    q,n=auf(teilform(f,'brust','hals'),np.array([[0,*w[-1][1:]]]));z.kreis(q[0]+n[0]*.022,n[0],.030,.0055);kugel(z.s,f,'brust',q[0]+n[0]*.020,(.024,.024,.012),MESSING,4,.34,14)
    if m.get('rolle'):
        q,n=ruecken(h,np.zeros(1),np.array([m['rolle']]));y=q[0,1]+.082;x=np.r_[-.2405,-.240,np.linspace(-.236,.236,25),.240,.2405];r=.066*(1-.10*np.abs(np.sin(x*21)))*np.where(np.abs(x)>.2402,.0,np.where(np.abs(x)>.238,.9,1));Y=y-.30*x**2
        z.rohr(np.stack([x,Y,np.full(29,m['rolle'])],1),r,m['rollfarbe'],0,.9,16,glatt_=False)
        for se in(-1,1):
            w=np.linspace(0,1,7)[:,None];sp=np.concatenate([[(se*.24,y-.30*.24**2,m['rolle'])]*1]);aa=np.linspace(0,4.2*np.pi,60);rr=.062*(1-aa/(4.6*np.pi));z.rohr(np.stack([np.full(60,se*.241),y-.0173+np.cos(aa)*rr,m['rolle']+np.sin(aa)*rr],1),.0036,m['tuch'][2],0,.9,6,glatt_=False)
            kr=np.linspace(0,2*np.pi,28,endpoint=False);z.rohr(np.stack([np.full(28,se*.13),y-.005+np.cos(kr)*.070,m['rolle']+np.sin(kr)*.070],1),.0065,m['leder'],0,.5,6,ring=True)
def zaum(z,f,m):
    """Zaumzeug: Nasenriemen, Backenstücke, Genickstück mit Kehlriemen, Stirnriemen, Trensenringe."""
    k=teilform(f,'kopf','kiefer');z=Zeug(f,z.s,'kopf');l=m['leder']
    def ring(mi,achse,R,br,di,**w):
        achse=norm(np.array(achse,float));u=np.array([1.,0,0]);v=np.cross(achse,u);a=np.linspace(0,2*np.pi,28,endpoint=False)[:,None];return z.riemen(np.array(mi)+(np.cos(a)*u+np.sin(a)*v)*R,br,di,l,k,.004,.5,n=72,ring=True,**w)
    g=m['kopf'];ring(*g['nase'],g['R'][0],.026,.007);ring(*g['kehle'],g['R'][1],.020,.007)
    for se in(-1,1):
        p=[(se*x,y,q) for x,y,q in g['backe']];M,n,S_,T=z.riemen(p,.022,.007,l,k,.006,.5);z.schnalle(M[len(M)//2]-n[len(M)//2]*.008,n[len(M)//2],T[len(M)//2],.015,.012)
        q,n=auf(k,np.array([[se*g['trense'][0],*g['trense'][1:]]]));f.trense=(abs(float(q[0,0]+n[0,0]*.014)),float(q[0,1]),float(q[0,2]));z.kreis(q[0]+n[0]*.014,n[0],g.get('ring',.026),.0042,EISEN,.3)
    p=[(-g['stirn'][0][0],*g['stirn'][0][1:]),*[(x,y,q) for x,y,q in g['stirn'][1:]],g['stirn'][0]];M,n,S_,T=z.riemen(p,.019,.007,l,k,.005,.5)
    for i in np.linspace(3,len(M)-4,5).astype(int):kugel(z.s,f,'kopf',M[i],(.007,.008,.006),MESSING,4,.32,8)
def geschirr(z,f,m):
    """Zuggeschirr: gepolstertes Kummet vor dem Bug, Bauch- und Rückengurt, Hintergeschirr, Stränge und Zugringe."""
    k=teilform(f,'rumpf','brust','hals');z=Zeug(f,z.s,'rumpf','brust')
    HAKEN={}
    def reif(mi,achse,R,br,di,fa=LEDER,**w):
        achse=norm(np.array(achse,float));u=np.array([1.,0,0]);v=np.cross(achse,u);a=np.linspace(0,2*np.pi,36,endpoint=False)[:,None];return z.riemen(np.array(mi)+(np.cos(a)*u+np.sin(a)*v)*R,br,di,fa,w.pop('form',k),w.pop('hoch',.012),w.pop('rau',.62),n=110,ring=True,**w)
    # Das Kummet steht quer zum Hals am Halsansatz. Filzpolster liegt auf der Haut, darüber der stumpfe Lederwulst, außen die Kumthölzer aus Eisen und Holz.
    ks=teilform(f,'rumpf','brust','hals');kr=dict(mi=(0,1.15,-.555),achse=(0,-.16,1),R=.34,form=ks,weich=6,eng=True,rund=True)
    reif(br=.205,di=.034,fa=0x6f604a,hoch=.002,rau=.95,**kr)
    M,n,S_,T=reif(br=.120,di=.052,fa=0x33231a,hoch=.022,rau=.86,abrieb=.42,**kr)
    for g in(-1,1):z.naht(M+S_*g*.048-n*.024,n,T,S_,.016)
    holz=M+S_*.012*np.sign(S_[:,2:3])
    for se in(-1,1):
        k_=np.where((M[:,0]*se>.05))[0];k_=k_[np.argsort(-M[k_,1])];z.rohr(holz[k_]+n[k_]*.006,np.interp(np.linspace(0,1,len(k_)),[0,.03,.97,1],[.002,.0125,.0125,.002]),np.array([c(0x4a3220),c(0x6b4a2c),c(0x6b4a2c),c(0x4a3220)]),0,.72,8,stufen=60)
        o=k_[np.argmin(np.abs(M[k_,1]-1.03))];HAKEN[se]=holz[o]+n[o]*.024;z.kreis(HAKEN[se],n[o],.026,.0065,EISEN,.4)
    M,n,S_,T=reif((0,1.05,.10),(0,0,1),.44,.10,.013);z.naht(M+S_*.040,n,T,S_);z.naht(M-S_*.040,n,T,S_);reif((0,1.05,.10),(0,0,1),.44,.034,.010,DUNKEL,hoch=.024)
    kv=teilform(f,'rumpf','brust','hals','vorL0','vorR0','hinterL0','hinterR0');f.zug=[]
    for se in(-1,1):
        q,n=auf(kv,np.array([[se*.5,.98,.10]]));r=q[0]+n[0]*.055;f.zug.append(r);z.kreis(r,n[0],.042,.0085,EISEN,.36);z.kreis(q[0]+n[0]*.038,n[0],.016,.007,EISEN,.36)
        h0=HAKEN[se];z.riemen([tuple(h0),(se*.43,1.015,-.36),(se*.45,1.00,-.18),(se*.46,.985,.08)],.052,.013,DUNKEL,kv,lambda m:.020+.055*glatt(-.34,h0[2],m[:,2]),.6)
        z.riemen([(se*.46,.985,.12),(se*.45,1.00,.42),(se*.42,1.01,.72),(se*.30,1.02,.98),(0,1.03,1.08)],.055,.012,LEDER,kv,.014,.55);z.riemen([(0,1.50,.62),(se*.20,1.42,.64),(se*.34,1.22,.68),(se*.40,1.02,.74)],.032,.009,LEDER,kv,.012,.55);q,n=auf(kv,np.array([[se*.42,1.02,.735]]));z.kreis(q[0]+n[0]*.032,n[0],.026,.006,MESSING)
    z.riemen([(0,1.60,-.42),(0,1.58,-.15),(0,1.52,.12),(0,1.48,.40),(0,1.48,.64)],.042,.010,LEDER,k,.014,.55)
def buegel(f):
    """Steigbügel um den Nullpunkt: Trittfläche auf Höhe 0, Öse oben. Halbe Weite .062, Höhe .135 wie in Reitansicht.cs."""
    s=Satz();z=Zeug(f,s,'rumpf');w=np.linspace(0,np.pi,15);p=[(-.060,.002,0),(-.063,.030,0)]+[(-.062*math.cos(t)*(1-.35*math.sin(t)**6),.045+.074*math.sin(t),0) for t in w]+[(.063,.030,0),(.060,.002,0)];z.rohr(p,.0062,EISEN,4,.34,8,stufen=46)
    a,b=rand(20,.05),rand(8,.12);A,B=np.meshgrid(a,b,indexing='ij');X=A*.064;Zt=B*(.031-.008*A**2)
    for o in(1,-1):P=np.stack([X,o*(.0045*abfall(np.minimum((1-np.abs(A))*.064,(1-np.abs(B))*.03),.004)+.0009*(np.sin(X*420)>.2)*(o>0)),Zt],2);z.gitter(P,np.broadcast_to(np.array([0,float(o),0]),P.shape),c(EISEN)*.9,.45,1.,4)
    z.rohr([(-.017,.121,0),(-.017,.139,0),(.017,.139,0),(.017,.121,0)],.0042,EISEN,4,.34,6,stufen=20);return s
def strippe(f,m):
    """Bügelriemen, ein Meter lang, von 0 nach unten; das Spiel streckt ihn auf die Länge des Beins."""
    s=Satz();z=Zeug(f,s,'rumpf');y=np.linspace(0,-1,14);a=np.linspace(0,2*np.pi,17);P=np.stack([np.stack([np.sign(np.sin(a))*np.abs(np.sin(a))**.35*.0045,np.full(17,q),np.sign(np.cos(a))*np.abs(np.cos(a))**.35*.0145],1) for q in y]);O=np.stack([np.sin(a),0*a,np.cos(a)*.3],1);z.gitter(P,np.broadcast_to(O,P.shape),c(DUNKEL)*(1+.25*np.abs(np.cos(a))**8)[None,:,None]*np.ones((14,1,1)),.5);return s
def huf(s,f,b,q,z,r,lang,farbe):
    for e in(-1,1):
        zz=Zeug(f,s,b);p=np.array([(q+e*r*.52,.070,z+.004),(q+e*r*.56,.050,z-.010),(q+e*r*.60,.022,z-lang*.40),(q+e*r*.60,.003,z-lang*.45)]);t=np.linspace(0,2*np.pi,15);R=[]
        for (x,y,zc),w,l in zip(p,(.30,.50,.60,.62),(.34,.60,.86,.90)):
            R.append(np.stack([x+np.cos(t)*r*w,np.full(15,y),zc+np.sin(t)*lang*l*.62*np.where(np.sin(t)<0,1.12,.8)],1))
        R.append(np.tile([[q+e*r*.6,.002,z-lang*.45]],(15,1)));P=np.stack(R);mi=P.mean(1,keepdims=True);O=P-mi;O[-1]=[0,-1,0];zz.gitter(P,O,np.stack([np.tile(c(farbe)*k,(15,1)) for k in(1.25,1.05,.95,.75,.6)]),.42,1.,4)
def hirsch(stufe):
    f=Form('Aschhirsch');K=.075;f.mitte=1.05
    for n,p in(('rumpf',(0,1.06,.30)),('brust',(0,1.10,-.27)),('hals',(0,1.18,-.44)),('kopf',(0,1.70,-.76)),('kiefer',(0,1.655,-.85)),('schweif0',(0,1.20,.66)),('schweif1',(0,1.10,.74))):f.gelenk(n,p)
    f.kette('rumpf',[((0,1.085,.55),.185),((0,1.095,.33),.225),((0,1.075,.08),.235)],.94,K);f.kap('rumpf',(0,.985,.22),(0,.965,-.02),.185,.205,.95,K)
    f.kette('brust',[((0,1.075,.05),.24),((0,1.07,-.18),.258),((0,1.10,-.40),.222)],.90,K);f.kap('brust',(0,.92,-.16),(0,.96,-.42),.19,.165,.86,K);f.kap('brust',(0,1.25,-.28),(0,1.22,-.06),.098,.10,.9,K)
    f.kette('hals',[((0,1.12,-.36),.205),((0,1.32,-.53),.158),((0,1.52,-.655),.122),((0,1.67,-.735),.104)],.88,.06);f.kap('hals',(0,1.03,-.48),(0,1.30,-.64),.145,.105,.86,.06)
    f.kap('kopf',(0,1.735,-.755),(0,1.745,-.87),.104,.090,.95,.035);f.kap('kopf',(0,1.715,-.89),(0,1.622,-1.145),.066,.043,.92,.03);f.kap('kopf',(0,1.612,-1.15),(0,1.612,-1.175),.042,.034,1.08,.012);f.kap('kiefer',(0,1.660,-.85),(0,1.575,-1.09),.050,.028,.9,.02)
    f.spiegel(lambda v,n:(f.kap('kopf',(v*.052,1.69,-.80),(v*.040,1.665,-.90),.058,.042,1,.03),f.kap('kopf',(v*.050,1.785,-.845),(v*.040,1.765,-.905),.030,.020,1,.02)))
    f.spiegel(lambda v,n:ohr(f,v,n,(.088,1.795,-.735),(.235,1.865,-.690),.048,rund=.24))
    f.kap('schweif0',(0,1.19,.65),(0,1.10,.745),.055,.055,1,.03);f.kap('schweif1',(0,1.10,.745),(0,.99,.765),.052,.022,1,.02)
    def lauf(v,n):
        q=v*.165
        for j,p in enumerate([(q,1.10,-.37),(q,.80,-.19),(q,.47,-.355),(q,.115,-.385)]):f.gelenk('vor'+n+str(j),p)
        f.kette('vor'+n+'0',[((q*.82,1.16,-.33),.135),((q,.98,-.29),.125),((q,.80,-.20),.080)],.78,.06);f.kette('vor'+n+'1',[((q,.80,-.20),.078),((q,.64,-.27),.056),((q,.47,-.355),.043)],.92,.03)
        f.kette('vor'+n+'2',[((q,.47,-.355),.043),((q,.30,-.370),.030),((q,.125,-.385),.035)],.95,.02);f.kap('vor'+n+'3',(q,.115,-.388),(q,.070,-.408),.034,.036,1.05,.015)
        q=v*.170
        for j,p in enumerate([(q,1.06,.44),(q,.73,.26),(q,.45,.57),(q,.115,.52)]):f.gelenk('hinter'+n+str(j),p)
        f.kette('hinter'+n+'0',[((q*.78,1.10,.46),.178),((q,.92,.40),.155),((q,.74,.29),.100)],.74,.07);f.kette('hinter'+n+'1',[((q,.74,.285),.098),((q,.60,.42),.068),((q,.45,.565),.042)],.88,.03)
        f.kette('hinter'+n+'2',[((q,.455,.572),.043),((q,.28,.545),.032),((q,.125,.520),.036)],.92,.02);f.kap('hinter'+n+'3',(q,.115,.518),(q,.070,.498),.035,.037,1.05,.015)
    f.spiegel(lauf)
    def farbe(p,n,b):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];na=np.array(f.ordnung)[b];r=rausch(p,11)*.5+rausch(p,31,3)*.5;bei=np.array([k.startswith(('vor','hinter')) for k in na])
        a=c(0x82644b)+(c(0x5e4636)-c(0x82644b))*glatt(-.45,.7,n[:,1]+.25*r)[:,None];a=a+(c(0x3d2e26)-a)*(glatt(.75,1.,n[:,1]+.1*r)*np.isin(na,['rumpf','brust'])*.7)[:,None]
        ma=np.isin(na,['hals'])*1.+np.isin(na,['brust'])*glatt(-.30,-.46,z);a=a+(c(0x3f2f27)-a)*(ma*(.66+.12*r))[:,None];a=a+(c(0x33271f)-a)*(bei*glatt(.62,.36,y)*.75)[:,None]
        sp=np.isin(na,['rumpf','hinterL0','hinterR0'])*glatt(.60,.70,z)*glatt(.80,.95,y);a=a+(c(0xb59a74)-a)*(sp*.75)[:,None];sw=np.isin(na,['schweif0','schweif1']);a=a+(c(0x5b4a3d)-a)*(sw*.6)[:,None]
        a=a+(c(0x927659)-a)*(np.isin(na,['rumpf','brust'])*glatt(-.55,-.9,n[:,1])*.6)[:,None]
        ko=np.isin(na,['kopf','kiefer']);a=a+(c(0x6e543f)-a)*(ko*.75)[:,None];a=a+(c(0x57473c)-a)*(ko*glatt(.55,.95,n[:,1])*glatt(1.70,1.62,y+.0*x)*.0)[:,None];a=a+(c(0x4f4138)-a)*(ko*glatt(.05,.02,x)*glatt(-.86,-.95,z)*glatt(.1,.6,n[:,1])*.8)[:,None]
        a=a+(c(0xa88d6d)-a)*(ko*np.maximum(glatt(-1.03,-1.10,z)*.5,glatt(1.63,1.595,y+.35*(-1.0-z).clip(-.1,.12))*.6))[:,None];a=a+(c(0xa38b6c)-a)*(ko*np.exp(-((x-.085)**2+(y-1.775)**2+(z+.885)**2)/.0009)*.55)[:,None]
        a=a+(c(0x1f1a19)-a)*(ko*glatt(-1.148,-1.166,z)*glatt(1.585,1.60,y))[:,None];a=a+(c(0x2c2321)-a)*(ko*np.exp(-((y-1.602-(z+1.09)*-.12)/.006)**2)*glatt(-1.00,-1.05,z)*.85)[:,None]
        oh=np.isin(na,['ohrL','ohrR']);a=a+(c(0x5a4534)-a)*(oh*.8)[:,None];a=a+(c(0xa98c70)-a)*(oh*glatt(.2,.75,-n[:,2])*.75)[:,None];return a*(1+.05*r)[:,None]
    def zotte(p,b):
        na=np.array(f.ordnung)[b];l=np.zeros(len(p))
        for k,w in(('rumpf',.042),('brust',.050),('hals',.098),('schweif0',.07),('schweif1',.085)):l[na==k]=w
        l[(na=='brust')&(p[:,2]<-.36)]=.095;lauffell(p,na,l,.034);l[(na=='kopf')&(p[:,2]>-.80)]=.030;return l
    s=Satz();koerper(s,f,.0165 if stufe==0 else .023,(19000,4600)[stufe],farbe,stufe,zotte);z=Zeug(f,s,'kopf');gn=11 if stufe==0 else 6
    def ast(v,p,r,st):
        q=spline([(v*x,y,q_) for x,y,q_ in p],st);t=np.linspace(0,1,st);rr=np.interp(t,np.linspace(0,1,len(r)),r)*(1+(.07*np.sin(t*61+v)+.05*np.sin(t*97))*(1-t));z.rohr(q,rr,np.array([c(0x3d2c22),c(0x5d4532),c(0x7b6045),c(0xcdb995)]),4,.60,gn,glatt_=False)
    for v in(-1,1):
        d=.012*v;ast(v,[(.050,1.80,-.785),(.105,1.90,-.755),(.235,2.05,-.660),(.345,2.24,-.575),(.375,2.44,-.565),(.335,2.62,-.620)],[.037,.031,.028,.025,.019,.005],44 if stufe==0 else 14)
        for p in([(.078,1.855,-.775),(.110,1.87,-.90),(.135,1.95,-1.01),(.140,2.06,-1.06)],[(.115,1.915,-.745),(.165,1.945,-.86),(.200,2.03,-.945),(.205,2.12,-.975)],[(.270,2.10,-.632),(.345,2.13,-.74),(.375,2.22,-.82),(.360,2.32+d,-.85)],[(.350,2.27,-.570),(.440,2.33,-.52),(.490,2.44,-.52),(.485,2.55-d,-.555)],[(.374,2.40,-.565),(.325,2.50,-.50),(.270,2.60,-.49),(.235,2.68+d,-.52)]):ast(v,p,[.021,.018,.013,.003],18 if stufe==0 else 7)
        kugel(s,f,'kopf',(v*.055,1.815,-.783),(.047,.020,.047),0x4a372a,4,.7,14 if stufe==0 else 6)
        for b,q,zz in(('vor',.165,-.408),('hinter',.170,.498)):huf(s,f,b+('L' if v<0 else 'R')+'3',v*q,zz,.047,.085,0x2f2825)
        if stufe==0:
            y,zz=1.772,-.893;x=haut(f,y,zz);kugel(s,f,'kopf',(v*(x-.013),y,zz),(0.0240,0.0205,0.0263),0x1c1513,6,.3,14);kugel(s,f,'kopf',(v*(x-.0085),y+.0005,zz-.001),(0.0216,0.0175,0.0222),0x3b2314,6,.12,14);kugel(s,f,'kopf',(v*(x+.0035),y+.001,zz-.003),(.0070,.0055,.0085),0x090707,6,.10,10);kugel(s,f,'kopf',(v*(x+.0085),y+.007,zz-.007),(.0028,.0026,.0028),0xf2efe6,6,.1,8)
            kugel(s,f,'kopf',(v*.023,1.618,-1.190),(.010,.007,.011),0x0b0909,6,.35,10)
    m=dict(z0=.085,decke=(-.175,.47,.44),blatt=(-.085,.27,.385),gurt=-.03,tuch=(0x5b2f2a,0xb08d55,0x2b2624),leder=LEDER,sitz=0x4f2c19,blattrand=DUNKEL,rolle=.395,rollfarbe=0x7d7059,brust=[(.258,1.08,-.27),(.200,1.03,-.47),(.09,1.02,-.585),(0,1.015,-.615)],
        kopf=dict(R=(.13,.17),nase=((0,1.655,-1.02),(0,-.34,-1)),kehle=((0,1.71,-.805),(0,.42,-1.)),backe=[(.10,1.655,-1.015),(.12,1.70,-.93),(.14,1.755,-.83),(.12,1.80,-.775)],trense=(.09,1.612,-1.055),stirn=[(.108,1.765,-.800),(.080,1.815,-.862),(0,1.835,-.900),(-.080,1.815,-.862)]))
    return f,s,m
def ochse(stufe):
    f=Form('Glutläufer');K=.10;f.mitte=1.08
    for n,p in(('rumpf',(0,1.06,.40)),('brust',(0,1.12,-.28)),('hals',(0,1.20,-.60)),('kopf',(0,1.27,-.98)),('kiefer',(0,1.16,-1.05)),('schweif0',(0,1.36,.86)),('schweif1',(0,.98,1.00))):f.gelenk(n,p)
    f.kette('rumpf',[((0,1.13,.68),.255),((0,1.13,.42),.315),((0,1.09,.10),.345)],.92,K);f.kap('rumpf',(0,1.00,.35),(0,.98,.02),.27,.29,1.,K);f.spiegel(lambda v,n:f.kap('rumpf',(v*.14,1.32,.56),(v*.11,1.34,.70),.095,.08,1,.08))
    f.kette('brust',[((0,1.09,.06),.35),((0,1.10,-.22),.345),((0,1.12,-.50),.285)],.90,K);f.kap('brust',(0,1.40,-.36),(0,1.34,-.06),.175,.14,.85,K);f.kap('brust',(0,.86,-.28),(0,.92,-.58),.205,.165,.85,K)
    f.kette('hals',[((0,1.16,-.52),.275),((0,1.22,-.74),.225),((0,1.28,-.92),.185)],.88,.08);f.kap('hals',(0,.94,-.60),(0,1.06,-.88),.105,.080,.7,.08)
    f.kap('kopf',(0,1.295,-.96),(0,1.285,-1.08),.150,.134,1.,.05);f.kap('kopf',(0,1.235,-1.13),(0,1.045,-1.345),.106,.080,.98,.05);f.kap('kopf',(0,1.030,-1.355),(0,1.025,-1.378),.078,.064,1.14,.02);f.kap('kiefer',(0,1.15,-1.05),(0,.985,-1.29),.078,.052,.95,.03)
    f.spiegel(lambda v,n:(f.kap('kopf',(v*.080,1.21,-1.02),(v*.060,1.16,-1.13),.080,.058,1,.04),f.kap('kopf',(v*.085,1.315,-1.085),(v*.072,1.285,-1.135),.036,.026,1,.03)))
    f.spiegel(lambda v,n:ohr(f,v,n,(.135,1.325,-.955),(.315,1.290,-.915),.056,rund=.26))
    f.kette('schweif0',[((0,1.36,.84),.055),((0,1.20,.96),.042),((0,.98,1.00),.034)],1,.04);f.kette('schweif1',[((0,.98,1.00),.034),((0,.80,1.01),.032),((0,.68,1.01),.055),((0,.56,1.00),.018)],1,.02)
    def lauf(v,n):
        q=v*.225
        for j,p in enumerate([(q,1.06,-.36),(q,.77,-.18),(q,.44,-.345),(q,.118,-.375)]):f.gelenk('vor'+n+str(j),p)
        f.kette('vor'+n+'0',[((q*.85,1.14,-.33),.200),((q,.95,-.28),.175),((q,.77,-.19),.118)],.80,.08);f.kette('vor'+n+'1',[((q,.77,-.19),.115),((q,.60,-.265),.086),((q,.44,-.345),.066)],.95,.04)
        f.kette('vor'+n+'2',[((q,.44,-.345),.067),((q,.28,-.36),.050),((q,.13,-.375),.057)],1.,.02);f.kap('vor'+n+'3',(q,.118,-.378),(q,.075,-.400),.056,.058,1.05,.02)
        q=v*.225
        for j,p in enumerate([(q,1.02,.62),(q,.72,.42),(q,.46,.75),(q,.118,.695)]):f.gelenk('hinter'+n+str(j),p)
        f.kette('hinter'+n+'0',[((q*.80,1.10,.62),.235),((q,.92,.57),.205),((q,.73,.45),.135)],.80,.09);f.kette('hinter'+n+'1',[((q,.73,.445),.132),((q,.60,.59),.095),((q,.46,.74),.066)],.90,.04)
        f.kette('hinter'+n+'2',[((q,.465,.752),.067),((q,.29,.722),.051),((q,.13,.695),.058)],.95,.02);f.kap('hinter'+n+'3',(q,.118,.692),(q,.075,.670),.057,.059,1.05,.02)
    f.spiegel(lauf)
    def farbe(p,n,b):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];na=np.array(f.ordnung)[b];r=rausch(p,9)*.5+rausch(p,27,5)*.5;bei=np.array([k.startswith(('vor','hinter')) for k in na])
        a=c(0x5f3a26)+(c(0x7d4a2c)-c(0x5f3a26))*glatt(-.3,.8,n[:,1]+.3*r)[:,None];a=a+(c(0xb37f52)-a)*(np.isin(na,['rumpf','brust'])*np.exp(-(x/.055)**2)*glatt(.5,.9,n[:,1])*.6)[:,None]
        vo=np.isin(na,['hals'])*1.+np.isin(na,['brust'])*glatt(-.16,-.50,z);a=a+(c(0x35221a)-a)*(vo*(.66+.12*r))[:,None];a=a+(c(0x2b1e19)-a)*(bei*glatt(.66,.40,y)*.8)[:,None]
        ko=np.isin(na,['kopf','kiefer']);a=a+(c(0x41291e)-a)*(ko*.85)[:,None];lo=ko*glatt(1.32,1.40,y)*glatt(-1.12,-1.02,z);a=a+(c(0x6b3d25)-a)*(lo*.7)[:,None];a=a+(c(0xbfa988)-a)*(ko*glatt(-1.285,-1.34,z)*.7)[:,None]
        a=a+(c(0x241b1a)-a)*(ko*glatt(-1.375,-1.40,z+.10*(y-1.03).clip(-.05,.05)))[:,None];a=a+(c(0x33251f)-a)*(ko*np.exp(-((y-1.000-(z+1.28)*-.62)/.008)**2)*glatt(-1.20,-1.25,z)*.8)[:,None]
        oh=np.isin(na,['ohrL','ohrR']);a=a+(c(0x4a2f22)-a)*(oh*.8)[:,None];a=a+(c(0xa5836a)-a)*(oh*glatt(.2,.75,-n[:,2])*.7)[:,None];sw=(na=='schweif1')*glatt(.80,.70,y);a=a+(c(0x241814)-a)*sw[:,None];return a*(1+.05*r)[:,None]
    def zotte(p,b):
        na=np.array(f.ordnung)[b];l=np.zeros(len(p))
        for k,w in(('rumpf',.046),('brust',.060),('hals',.095),('schweif1',.09)):l[na==k]=w
        l[(na=='brust')&(p[:,2]<-.30)]=.085;l[(na=='schweif1')&(p[:,1]>.78)]=.025;l[na=='schweif0']=.03;lauffell(p,na,l,.038);l[(na=='kopf')&(p[:,1]>1.36)]=.085;l[(na=='kopf')&(p[:,1]<=1.36)&(p[:,2]>-1.02)]=.035;return l
    s=Satz();koerper(s,f,.0195 if stufe==0 else .028,(18000,4600)[stufe],farbe,stufe,zotte);z=Zeug(f,s,'kopf')
    for v in(-1,1):
        z.rohr([(v*.100,1.385,-1.000),(v*.200,1.415,-1.005),(v*.320,1.410,-1.060),(v*.390,1.440,-1.170),(v*.390,1.530,-1.265),(v*.345,1.630,-1.300)],[.050,.048,.042,.034,.022,.004],np.array([c(0x6f6152),c(0xb5a68c),c(0xc9bca2),c(0x8d7c68),c(0x3a302b),c(0x231d1b)]),4,.46,14 if stufe==0 else 7,stufen=40 if stufe==0 else 12)
        for b,q,zz in(('vor',.225,-.400),('hinter',.225,.670)):huf(s,f,b+('L' if v<0 else 'R')+'3',v*q,zz,.070,.105,0x2c2420)
        if stufe==0:
            y,zz=1.285,-1.118;x=haut(f,y,zz);kugel(s,f,'kopf',(v*(x-.013),y,zz),(.0215,.0185,.0235),0x1a1210,6,.3,14);kugel(s,f,'kopf',(v*(x-.0085),y+.0005,zz-.001),(.0195,.0160,.0200),0x3a2013,6,.12,14);kugel(s,f,'kopf',(v*(x+.0045),y+.001,zz-.003),(.0070,.0055,.0090),0x080606,6,.10,10);kugel(s,f,'kopf',(v*(x+.0095),y+.007,zz-.007),(.0028,.0026,.0028),0xf2efe6,6,.1,8)
            kugel(s,f,'kopf',(v*.040,1.043,-1.424),(.016,.011,.012),0x0b0808,6,.35,10)
    m=dict(z0=.14,decke=(-.12,.52,.52),blatt=(-.03,.33,.43),gurt=.02,tuch=(0x2f4750,0xb98b4a,0x221e1d),leder=0x54301c,sitz=0x452616,blattrand=SCHWARZ,rolle=.455,rollfarbe=0x6f5a4a,brust=[(.345,1.12,-.24),(.270,1.04,-.52),(.120,1.00,-.70),(0,.985,-.735)],
        kopf=dict(R=(.20,.26),nase=((0,1.13,-1.24),(0,-.88,-1)),kehle=((0,1.24,-1.00),(0,.45,-1.)),backe=[(.13,1.13,-1.235),(.16,1.19,-1.14),(.18,1.27,-1.04),(.16,1.35,-.985)],trense=(.10,1.035,-1.275),ring=.032,stirn=[(.155,1.345,-1.02),(.10,1.365,-1.095),(0,1.36,-1.13),(-.10,1.365,-1.095)]))
    return f,s,m
MASS=(.583,.62)
# Haarmuster des Shaders feiner stellen: quer 2,4-fach, längs 1,5-fach. Mit 1 stehen dort Flecken von 2 bis 3,5 cm, das sieht wie Tarnmuster aus.
HAAR=np.array([2.4,1.5])
def schreibe():
    aus={}
    for art,bau in enumerate((hirsch,ochse)):
        global HALS;HALS=np.array(((0,-.86,.50),(0,-.55,.80))[art]);M=MASS[art];teile=[];f,s,m=bau(0)
        # Büschel unter Decke und Bauchgurt abtrennen: Sie stechen sonst durch den Stoff und fehlen beim gesattelten Tier.
        p,n,col,uv,st,g,i=s.t[1];q=p.reshape(-1,5,3);v,hi,_=m['decke'];mi=q[:,0];namen=np.array(f.ordnung)[g.reshape(-1,5,3)[:,0,0].astype(int)];unter=np.isin(namen,['rumpf','brust','vorL0','vorR0','hinterL0','hinterR0'])&((mi[:,2]>v-.03)&(mi[:,2]<hi)&(mi[:,1]>f.mitte-(.10 if art==0 else .02))|(np.abs(mi[:,2]-m['gurt'])<.06)&(mi[:,1]<f.mitte))
        def nur(w):
            k=np.where(w)[0];neu=np.full(len(w),-1);neu[k]=np.arange(len(k));pw=np.repeat(w,5);j=i[w[i[:,0]//5]];return tuple(x[pw] for x in(p,n,col,uv,st,g))+(neu[j//5]*5+j%5,)
        # Unter dem Kummet ist das Fell plattgedrückt: Diese Büschel trägt nur das Reittier (Maske 4), nicht das Zugtier.
        druck=np.zeros(len(mi),bool)
        if art==1:druck=(np.abs((mi-np.array([0,1.15,-.555]))@norm(np.array([0,-.16,1.])))<.095)&np.isin(namen,['brust','hals'])&~unter
        a=Satz();a.t=[s.t[0],nur(~unter&~druck)]+s.t[2:];b=Satz();b.t=[nur(unter)];teile+=[(1,0,a),(16,0,b)]
        if druck.any():b=Satz();b.t=[nur(druck)];teile.append((4,0,b))
        f1,s1,_=bau(1);teile.append((2,1,s1))
        r=Satz();z=Zeug(f,r,'rumpf','brust');sattel(z,f,m);zaum(z,f,m);teile.append((4,2,r))
        if art==1:e=Satz();geschirr(Zeug(f,e,'rumpf','brust'),f,m);zaum(Zeug(f,e,'rumpf','brust'),f,m);teile.append((8,2,e))
        teile+=[(64,0,buegel(f)),(128,0,strippe(f,m))]
        with open(os.path.join(ZIEL,'Wild%d.bin'%(3+art)),'wb') as o:
            o.write(struct.pack('<4sii',b'AWD3',len(f.ordnung),len(teile)))
            for k in f.ordnung:b_=k.encode();o.write(bytes([len(b_)])+b_+struct.pack('<3f',*(f.g[k]/M)))
            for maske,bruch,t in teile:
                p,n,col,uv,st,g,i=t.fertig();n=norm(n);assert np.isfinite(p).all() and np.isfinite(n).all() and len(p)<100000 and i.size<600000
                assert {1,2,4}<={x[0] for x in teile},'Teil fehlt'
                if maske<64:p=p/M
                uv=np.where(st[:,:1]==3,uv*HAAR,uv)
                o.write(struct.pack('<4i',maske,bruch,len(p),i.size));o.write(p.astype('<f4').tobytes()+np.rint(n*32767).astype('<i2').tobytes()+b8(col)+uv.astype('<f4').tobytes()+b8(st*[1,255,255,255])+b8(g*[1,1,255])+i.astype('<i4').tobytes());print('REITTIER',f.name,'Teil',maske,bruch,len(p),'Punkte',len(i),'Dreiecke',flush=True)
                aus[art,maske]=(p*(M if maske<64 else 1),col,i,n);RIEMEN[art]=f.riemen
        print('REITTIER',f.name,'Sitzhöhe %.3f bei z %.3f'%(f.sitz,m['z0']),'Riemen',np.round(f.riemen,3),'Trense',np.round(f.trense,3),'Zugringe',[np.round(x,3).tolist() for x in getattr(f,'zug',[])],flush=True)
    return aus
RIEMEN={}
def bilder(d):
    sc=bpy.context.scene
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    ob={}
    for (art,ma),(p,col,i,n) in d.items():
        if ma in(2,):continue
        _,u=np.unique(np.sort(i,1),axis=0,return_index=True);i=i[np.sort(u)][:,::-1];me=bpy.data.meshes.new('b');me.from_pydata(p[:,[0,2,1]].tolist(),[],i.tolist());me.update();a=me.color_attributes.new('F','FLOAT_COLOR','POINT');a.data.foreach_set('color',np.concatenate([(col[:,:3]/255)**2,np.ones((len(p),1))],1).ravel());me.polygons.foreach_set('use_smooth',[True]*len(me.polygons));me.normals_split_custom_set_from_vertices(n[:,[0,2,1]].tolist())
        x=bpy.data.objects.new('b',me);bpy.context.collection.objects.link(x);ob[art,ma]=x;mt=bpy.data.materials.new('m');mt.use_nodes=True;nt=mt.node_tree;v=nt.nodes.new('ShaderNodeVertexColor');v.layer_name='F';bs=nt.nodes['Principled BSDF'];bs.inputs['Roughness'].default_value=.8 if ma in(1,16) else .5;nt.links.new(v.outputs[0],bs.inputs['Base Color']);me.materials.append(mt)
        if ma==64:r=RIEMEN[art];x.location=(r[0]+.01,r[2],r[1]-.40)
        if ma==128:r=RIEMEN[art];x.location=(r[0],r[2],r[1]);x.scale=(1,1,.265)
    l=bpy.data.lights.new('s','SUN');l.energy=3;l.angle=.1;o=bpy.data.objects.new('s',l);o.rotation_euler=(.7,.5,.3);bpy.context.collection.objects.link(o);w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True
    hg=next((n for n in w.node_tree.nodes if n.type=='BACKGROUND'),None)
    if hg:hg.inputs[0].default_value=(.5,.56,.65,1);hg.inputs[1].default_value=.7
    sc.view_settings.view_transform='Standard';ca=bpy.data.cameras.new('k');k=bpy.data.objects.new('k',ca);bpy.context.collection.objects.link(k);sc.camera=k;sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=False;sc.render.threads_mode='FIXED';sc.render.threads=6;sc.render.resolution_x=1200;sc.render.resolution_y=900
    from mathutils import Vector
    def schuss(name,sicht,von,nach,weit):
        for s,x in ob.items():x.hide_render=s not in sicht
        k.location=von;k.rotation_euler=(Vector(nach)-Vector(von)).to_track_quat('-Z','Y').to_euler();ca.lens=weit;sc.render.filepath=os.path.join(BILD,name+'.png');bpy.ops.render.render(write_still=True)
    H=[(0,1),(0,4),(0,64),(0,128)];O=[(1,1),(1,4),(1,64),(1,128)];G=[(1,1),(1,16),(1,8)]
    schuss('hirsch-seite',H,(5.6,-.2,1.5),(0,-.15,1.25),50);schuss('hirsch-schraeg',H,(3.2,-3.6,2.0),(0,-.2,1.25),50);schuss('hirsch-sattel',H,(1.9,-.45,2.05),(0,.13,1.22),50);schuss('hirsch-kopf',H,(1.0,-1.9,1.85),(0,-.93,1.72),60)
    schuss('laeufer-seite',O,(5.6,-.1,1.4),(0,-.1,1.0),50);schuss('laeufer-schraeg',O,(3.2,-3.6,1.9),(0,-.2,1.05),50);schuss('laeufer-sattel',O,(2.1,-.4,2.3),(0,.2,1.3),50);schuss('zug-schraeg',G,(3.4,-3.2,1.9),(0,-.1,1.0),50)
d=schreibe()
if BILD:bilder(d)
