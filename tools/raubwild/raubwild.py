"""Wolf und Braunbär als nahtlose Körper mit Gelenken und drei Detailstufen. Eigene Formen, keine Vorlage.
Aufruf: blender --background --python tools/raubwild/raubwild.py -- ZIEL.bin [BILDORDNER]
Raum wie in Unity: Ursprung am Boden, Nase in -Z, y oben. Blender-Raum = (x,z,y)."""
import bpy,sys,struct,math
import numpy as np
import openvdb
arg=sys.argv[sys.argv.index('--')+1:];ZIEL=arg[0];BILD=arg[1] if len(arg)>1 else None
rng=np.random.default_rng(93)
def c(h):return np.array([(h>>16)&255,(h>>8)&255,h&255],float)
def glatt(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def rausch(p,f,s=0):
    q=p*f+s;return (np.sin(q[:,0]*1.7+1.3*np.sin(q[:,1]*2.1))+np.sin(q[:,1]*2.3+q[:,2]*1.1)+np.sin(q[:,2]*1.9+1.7*np.sin(q[:,0]*1.3)))/3
class Form:
    """Kegelstümpfe mit ovalem Querschnitt: (Gelenk, a, b, ra, rb, (sx,sy) Streckung quer/hoch)."""
    def __init__(s,name):s.name=name;s.g={};s.k=[];s.ordnung=[]
    def gelenk(s,n,p):s.g[n]=np.array(p,float);s.ordnung.append(n)
    def kap(s,b,a,e,ra,re,quer=1.,k=.035):s.k.append((b,np.array(a,float),np.array(e,float),ra,re,quer,k))
    def kette(s,b,punkte,quer=1.,k=.035):
        for (p,r),(q,t) in zip(punkte,punkte[1:]):s.kap(b,p,q,r,t,quer,k)
    def spiegel(s,f):
        for v,n in((-1,'L'),(1,'R')):f(v,n)
def abstand(k,P):
    b,a,e,ra,re,quer,_=k;m=np.array([1/quer,1,1]);A=a*m;E=e*m;Q=P*m
    d=E-A;l=max(1e-9,d@d);t=np.clip((Q-A)@d/l,0,1);x=np.linalg.norm(Q-A-t[:,None]*d,axis=1)
    return (x-(ra+(re-ra)*t))*min(1,quer)
def feld(f,P):
    D=None
    for k in f.k:
        d=abstand(k,P)
        if D is None:D=d;continue
        w=k[6];h=np.clip(.5+.5*(D-d)/w,0,1);D=D*(1-h)+d*h-w*h*(1-h)
    return D
def gewichte(f,P):
    n=len(f.ordnung);W=np.zeros((len(P),n))
    for k in f.k:
        i=f.ordnung.index(k[0]);W[:,i]=np.maximum(W[:,i],np.exp(-np.maximum(abstand(k,P),-.01)/.018))
    o=np.argsort(-W,axis=1)[:,:2];a=np.take_along_axis(W,o,1);return o,a[:,1]/(a.sum(1)+1e-12)
def huelle(f,h):
    lo=np.min([np.minimum(k[1],k[2])-max(k[3],k[4])*max(1,k[5])-.05 for k in f.k],0);hi=np.max([np.maximum(k[1],k[2])+max(k[3],k[4])*max(1,k[5])+.05 for k in f.k],0)
    n=np.ceil((hi-lo)/h).astype(int)+1;ax=[lo[i]+h*np.arange(n[i]) for i in range(3)]
    P=np.stack(np.meshgrid(*ax,indexing='ij'),-1).reshape(-1,3);D=np.concatenate([feld(f,q) for q in np.array_split(P,40)]).reshape(n)
    g=openvdb.FloatGrid();g.background=.5;g.copyFromArray(np.asarray(D,np.float32));v,q=g.convertToQuads(0.)
    return lo+v*h,q
def netz(f,h,ziel):
    v,q=huelle(f,h);m=bpy.data.meshes.new(f.name);m.from_pydata(np.stack([v[:,0],v[:,2],v[:,1]],1).tolist(),[],[list(map(int,x)) for x in q]);m.update()
    o=bpy.data.objects.new(f.name,m);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o
    s=o.modifiers.new('s','SMOOTH');s.factor=.5;s.iterations=2
    t=o.modifiers.new('t','TRIANGULATE');d=o.modifiers.new('d','DECIMATE');d.ratio=min(1,ziel/(2*len(q)))
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();p=np.array([x.co for x in e.vertices]);i=np.array([x.vertices for x in e.polygons]).reshape(-1,3)
    p=p[:,[0,2,1]];bpy.data.objects.remove(o)
    # Außenseite prüfen: Fläche muss in Unity im Uhrzeigersinn laufen, also Kreuzprodukt im gespiegelten Raum nach außen.
    n=np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]]);mi=p[i].mean(1);e=np.linalg.norm(n,axis=1);aus=feld(f,mi+n/(e[:,None]+1e-12)*.01)>feld(f,mi)
    # Unity: Vorderseite im Uhrzeigersinn; mit linkshändigem Raum zeigt Kreuz(b-a,c-a) dann nach außen.
    if aus.mean()<.5:i=i[:,::-1]
    return p,i
def normale(f,P,e=.006):
    n=np.stack([feld(f,P+np.eye(3)[j]*e)-feld(f,P-np.eye(3)[j]*e) for j in range(3)],1);return n/(np.linalg.norm(n,axis=1)[:,None]+1e-12)
class Satz:
    def __init__(s):s.t=[]
    def dazu(s,p,n,col,uv,stoff,g,i):s.t.append((p,n,col,uv,stoff,g,i))
    def fertig(s):
        o=[[] for _ in range(7)];b=0
        for t in s.t:
            for j in range(6):o[j].append(t[j])
            o[6].append(t[6]+b);b+=len(t[0])
        return [np.concatenate(x) for x in o]
def kugel(s,f,b,m,r,farbe,art,rau,n=8):
    u,w=np.meshgrid(np.linspace(0,2*np.pi,n+1),np.linspace(0,np.pi,n//2+1));d=np.stack([np.sin(w)*np.cos(u),np.cos(w),np.sin(w)*np.sin(u)],-1).reshape(-1,3)
    p=np.array(m)+d*np.array(r);z=n+1;i=[]
    for y in range(n//2):
        for x in range(n):a=y*z+x;i+=[(a,a+1,a+z),(a+1,a+z+1,a+z)]
    i=np.array(i);k=np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]]);
    if ((k*(p[i].mean(1)-m)).sum(1)).sum()<0:i=i[:,::-1]
    j=f.ordnung.index(b);N=len(p);nn=d/np.array(r);nn/=np.linalg.norm(nn,axis=1)[:,None]
    s.dazu(p,nn,np.tile(np.append(c(farbe),0),(N,1)),np.stack([u.ravel()*.02,w.ravel()*.02],1),np.tile([art,.02,rau,1.],(N,1)),np.tile([j,j,0.],(N,1)),i)
def haut(f,y,z,tief=0.):
    """Halbe Breite des Kopfes auf Höhe y, Tiefe z: dort sitzt das Auge auf der Haut."""
    x=np.linspace(0,.3,1200);d=feld(f,np.stack([x,np.full(1200,y),np.full(1200,z)],1));return float(x[np.argmax(d>-tief)])
def koerper(s,f,h,ziel,farbe,stufe,zotte):
    p,i=netz(f,h,ziel);n=normale(f,p);o,w=gewichte(f,p)
    ao=np.clip(.42+.58*np.clip(feld(f,p+n*.09)/.09,0,1),0,1)
    bein=np.array([x.startswith(('vor','hinter')) for x in f.ordnung])[o[:,0]]
    uv=np.where(bein[:,None],np.stack([np.arctan2(n[:,0],n[:,2])*.05,p[:,1]],1),np.stack([np.arctan2(n[:,0],n[:,1])*.16,p[:,2]],1))
    # Naht der Winkelkoordinate: Dreiecke über den Sprung bekommen eigene Punkte.
    mass=np.where(bein,.05,.16);u=uv[:,0]/mass;P=[p];N=[n];O=[o];W=[w];A=[ao];U=[uv];i=i.copy();neu=len(p)
    for t in np.where(u[i].max(1)-u[i].min(1)>np.pi)[0]:
        for e in range(3):
            j=i[t,e]
            if u[j]<0:
                P.append(p[j:j+1]);N.append(n[j:j+1]);O.append(o[j:j+1]);W.append(w[j:j+1]);A.append(ao[j:j+1]);U.append(uv[j:j+1]+[[2*np.pi*mass[j],0]]);i[t,e]=neu;neu+=1
    p,n,o,w,ao,uv=[np.concatenate(x) for x in(P,N,O,W,A,U)]
    col=np.clip(farbe(p,n,o[:,0]),0,255);stoff=np.stack([np.full(len(p),3.),np.full(len(p),.02),np.full(len(p),.86),ao],1)
    s.dazu(p,n,np.concatenate([col,np.zeros((len(p),1))],1),uv,stoff,np.concatenate([o,w[:,None]],1),i)
    if stufe>1:return
    # Zotteln: schmale Haarbüschel entlang des Fellstrichs, vor allem für den Umriss.
    fl=np.linalg.norm(np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]]),axis=1);mi=p[i].mean(1);l=zotte(mi,o[i[:,0],0]);g=fl*(l>0)
    t=rng.choice(len(i),size=8600 if stufe==0 else 1900,p=g/g.sum());b=rng.dirichlet((1,1,1),len(t));m=(p[i[t]]*b[:,:,None]).sum(1);nn=n[i[t,0]];len_=l[t]*rng.uniform(.7,1.3,len(t))*(1 if stufe==0 else 1.3)
    strich=np.tile([0,-.35,1.],(len(t),1));be=bein_=np.array([x.startswith(('vor','hinter')) for x in f.ordnung])[o[i[t,0],0]];strich[be]=[0,-1,.25]
    strich-=nn*(strich*nn).sum(1)[:,None];strich/=np.linalg.norm(strich,axis=1)[:,None]+1e-9
    r=(strich+nn*rng.uniform(.12,.34,(len(t),1)));r/=np.linalg.norm(r,axis=1)[:,None];q=np.cross(r,nn);q/=np.linalg.norm(q,axis=1)[:,None]+1e-9
    br=(len_*(.05 if stufe==0 else .11))[:,None];a=m-nn*.006;L=len_[:,None]
    pp=np.stack([a-q*br,a+q*br,a+r*L*.55+q*br*.7,a+r*L*.55-q*br*.7,a+r*L-nn*L*.12],1);M=len(t)
    fa=farbe(m,nn,o[i[t,0],0])*rng.uniform(.95,1.05,(M,1));fa=np.stack([fa*.95,fa*.95,fa,fa,fa*1.05],1).reshape(-1,3)
    base=(np.arange(M)*5)[:,None,None];tri=np.array([[0,1,2],[0,2,3],[3,2,4]]);vorn=(base+tri).reshape(-1,3);P5=pp.reshape(-1,3);N5=np.repeat(nn,5,0)
    k=np.cross(P5[vorn[:,1]]-P5[vorn[:,0]],P5[vorn[:,2]]-P5[vorn[:,0]]);
    if (k*N5[vorn[:,0]]).sum()<0:vorn=vorn[:,::-1]
    tris=np.concatenate([vorn,vorn[:,::-1]]);uu=np.stack([np.tile([-.004,.004,.003,-.003,0],M),np.tile([0,0,.55,.55,1],M)*np.repeat(len_,5)],1)
    # Jedes Büschel übernimmt das Haarmuster der Haut unter ihm. Eine zufällige Stelle macht es als Ganzes heller oder dunkler als die Nachbarn: Das sieht wie Schuppen aus.
    hier=(uv[i[t]]*b[:,:,None]).sum(1)+np.random.default_rng(M).uniform(-.003,.003,(M,2));uu+=np.repeat(hier,5,0)
    oo=np.repeat(o[i[t,0]],5,0);ww=np.repeat(w[i[t,0]],5);aa=np.repeat(ao[i[t,0]],5)*np.tile([.84,.84,.96,.96,1],M)
    s.dazu(P5,N5,np.concatenate([np.clip(fa,0,255),np.zeros((5*M,1))],1),uu,np.stack([np.full(5*M,3.),np.full(5*M,.02),np.full(5*M,.84),aa],1),np.concatenate([oo,ww[:,None]],1),tris)
def ohr(f,v,n,fuss,spitze,r,k=.012,rund=.22):
    f.gelenk('ohr'+n,(v*fuss[0],fuss[1],fuss[2]));f.kap('ohr'+n,(v*fuss[0],fuss[1]-.01,fuss[2]),(v*spitze[0],spitze[1],spitze[2]),r,r*rund,1.,k)
# --- Wolf: Schulter rund 0,80 m, schmale Brust, lange Läufe, buschige Rute ---
def wolf(stufe):
    f=Form('Wolf');K=.05
    f.gelenk('rumpf',(0,.60,.10));f.gelenk('brust',(0,.62,-.22));f.gelenk('hals',(0,.70,-.40));f.gelenk('kopf',(0,.86,-.60));f.gelenk('kiefer',(0,.80,-.66));f.gelenk('rute0',(0,.62,.47));f.gelenk('rute1',(0,.45,.62))
    f.kette('rumpf',[((0,.62,.42),.095),((0,.635,.26),.128),((0,.625,.06),.125)],.86,K);f.kap('rumpf',(0,.56,.10),(0,.55,-.06),.115,.13,.86,K)
    f.kette('brust',[((0,.625,.04),.135),((0,.61,-.14),.158),((0,.615,-.31),.142)],.84,K);f.kap('brust',(0,.52,-.12),(0,.53,-.30),.112,.105,.84,K);f.kap('brust',(0,.72,-.22),(0,.70,-.05),.075,.07,.9,K)
    f.kette('hals',[((0,.66,-.30),.142),((0,.74,-.42),.128),((0,.82,-.53),.108)],.9,K);f.kap('hals',(0,.62,-.37),(0,.73,-.50),.095,.085,.9,K)
    f.kap('kopf',(0,.865,-.575),(0,.868,-.65),.092,.082,1.02,.03);f.kap('kopf',(0,.845,-.67),(0,.815,-.845),.056,.034,.95,.03);f.kap('kopf',(0,.80,-.852),(0,.808,-.862),.029,.022,1.,.012)
    f.kap('kiefer',(0,.80,-.66),(0,.776,-.81),.040,.022,.95,.018)
    f.spiegel(lambda v,n:(f.kap('kopf',(v*.055,.83,-.60),(v*.05,.82,-.655),.052,.036,1,.03),f.kap('kopf',(v*.032,.885,-.665),(v*.026,.868,-.70),.026,.018,1,.02)))
    f.spiegel(lambda v,n:ohr(f,v,n,(.055,.93,-.585),(.080,1.035,-.565),.045,rund=.2))
    f.kette('rute0',[((0,.655,.44),.05),((0,.60,.53),.056),((0,.48,.605),.066)],1,.03);f.kette('rute1',[((0,.48,.605),.066),((0,.36,.645),.064),((0,.235,.655),.022)],1,.02)
    def lauf(v,n):
        q=v*.088
        for j,p in enumerate([(q,.56,-.24),(q,.40,-.17),(q,.13,-.205),(q,.045,-.22)]):f.gelenk('vor'+n+str(j),p)
        f.kette('vor'+n+'0',[((q,.62,-.22),.085),((q,.52,-.22),.075),((q,.40,-.17),.048)],.75,.04);f.kette('vor'+n+'1',[((q,.40,-.17),.047),((q,.28,-.18),.034),((q,.13,-.205),.027)],.95,.02)
        f.kap('vor'+n+'2',(q,.13,-.205),(q,.05,-.222),.028,.030,1,.015);f.kap('vor'+n+'3',(q,.036,-.215),(q,.030,-.272),.036,.030,1.15,.015)
        q=v*.092
        for j,p in enumerate([(q,.56,.36),(q,.40,.265),(q,.215,.43),(q,.045,.40)]):f.gelenk('hinter'+n+str(j),p)
        f.kette('hinter'+n+'0',[((q*.9,.60,.38),.105),((q,.50,.33),.10),((q,.40,.265),.062)],.72,.04);f.kette('hinter'+n+'1',[((q,.40,.265),.060),((q,.31,.34),.045),((q,.215,.43),.028)],.9,.02)
        f.kette('hinter'+n+'2',[((q,.215,.435),.029),((q,.12,.415),.025),((q,.05,.40),.029)],.95,.015);f.kap('hinter'+n+'3',(q,.035,.40),(q,.030,.338),.034,.029,1.15,.015)
    f.spiegel(lauf)
    def farbe(p,n,b):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];namen=np.array(f.ordnung)[b];r=rausch(p,19)*.5+rausch(p,47,3)*.5
        hoch=glatt(-.55,.75,n[:,1]+.16*r);a=c(0xc9b79c)+(c(0x8d7f70)-c(0xc9b79c))*glatt(.0,.55,hoch)[:,None];a=a+(c(0x4a443f)-a)*(glatt(.62,1,hoch)*(.75+.25*r))[:,None]
        bei=np.array([k.startswith(('vor','hinter')) for k in namen]);unt=glatt(.50,.30,y)*bei;a=a+(c(0xc4ab88)-a)*unt[:,None]
        ko=np.isin(namen,['kopf','kiefer']);sch=ko*glatt(-.66,-.76,z);a=a+(c(0x9a7b5c)-a)*(sch*glatt(.80,.845,y))[:,None]
        hell=ko*np.maximum(glatt(.835,.80,y+.02*r),glatt(.05,.085,x)*glatt(.89,.84,y));a=a+(c(0xe4d9c6)-a)*hell[:,None]
        a=a+(c(0x3a332f)-a)*(ko*np.exp(-((x-.042)**2+(y-.876)**2+(z+.70)**2)/.0008)*.8)[:,None]
        a=a+(c(0x211d1d)-a)*(ko*glatt(-.838,-.852,z))[:,None];a=a+(c(0x2b2422)-a)*(ko*np.exp(-((y-.800-(.845+z)*-.02)/.0055)**2)*glatt(-.69,-.74,z)*.85)[:,None]
        oh=np.isin(namen,['ohrL','ohrR']);a=a+(c(0x3d3632)-a)*(oh*glatt(.985,1.04,y))[:,None];a=a+(c(0xb99a83)-a)*(oh*glatt(.2,.75,-n[:,2])*.8)[:,None]
        ru=np.isin(namen,['rute0','rute1']);a=a+(c(0x2c2826)-a)*(ru*glatt(.36,.27,y))[:,None];pf=glatt(.03,.008,y)*bei;a=a+(c(0x35302e)-a)*pf[:,None]
        return a*(1+.09*r)[:,None]
    def zotte(p,b):
        na=np.array(f.ordnung)[b];l=np.zeros(len(p));
        for k,w in(('rumpf',.05),('brust',.062),('hals',.085),('rute0',.075),('rute1',.085)):l[na==k]=w
        l[(na=='rumpf')&(p[:,1]<.5)]=.045;o=np.isin(na,['hinterL0','hinterR0','vorL0','vorR0']);l[o]=.035;return l
    s=Satz();koerper(s,f,.0125 if stufe==0 else .016 if stufe==1 else .024,(15000,4200,1100)[stufe],farbe,stufe,zotte)
    if stufe<2:
        def auge(v,n):
            x=haut(f,.876,-.700)-.004;kugel(s,f,'kopf',(v*(x-.009),.876,-.700),(.0135,.0115,.0150),0x1a1412,6,.3,12);kugel(s,f,'kopf',(v*(x-.0065),.8765,-.7015),(.0122,.0092,.0118),0xc9912f,6,.18,12);kugel(s,f,'kopf',(v*(x-.0005),.877,-.7035),(.0068,.0056,.0058),0x0d0a09,6,.12,10)
            for t,(z,y,q) in enumerate(((-.283,.03,.088),)):
                for e in(-1.5,-.5,.5,1.5):kugel(s,f,'vor'+n+'3',(v*q+e*.016,.022,-.296+.006*abs(e)),(.005,.006,.013),0x26211f,4,.4,6)
            for e in(-1.5,-.5,.5,1.5):kugel(s,f,'hinter'+n+'3',(v*.092+e*.015,.021,.315+.005*abs(e)),(.005,.006,.012),0x26211f,4,.4,6)
        f.spiegel(auge)
    return f,s
# --- Braunbär: Schulter rund 1,05 m, Buckel, breiter Kopf, Sohlengang ---
def baer(stufe):
    f=Form('Braunbär');K=.09
    f.gelenk('rumpf',(0,.72,.22));f.gelenk('brust',(0,.74,-.26));f.gelenk('hals',(0,.80,-.56));f.gelenk('kopf',(0,.86,-.82));f.gelenk('kiefer',(0,.775,-.88));f.gelenk('rute0',(0,.80,.74));f.gelenk('rute1',(0,.74,.80))
    f.kette('rumpf',[((0,.72,.56),.235),((0,.73,.34),.285),((0,.70,.08),.29)],.96,K);f.kap('rumpf',(0,.58,.30),(0,.56,.02),.22,.235,1.05,K)
    f.kette('brust',[((0,.70,.05),.285),((0,.72,-.18),.285),((0,.72,-.40),.245)],.92,K);f.kap('brust',(0,.93,-.30),(0,.88,-.08),.14,.12,1.,K);f.kap('brust',(0,.58,-.20),(0,.60,-.42),.20,.17,.95,K)
    f.kette('hals',[((0,.80,-.42),.215),((0,.83,-.60),.185),((0,.85,-.73),.160)],1.,K);f.kap('hals',(0,.70,-.48),(0,.76,-.68),.15,.125,1.,K)
    f.kap('kopf',(0,.875,-.78),(0,.880,-.88),.150,.128,1.08,.05);f.kap('kopf',(0,.835,-.93),(0,.800,-1.095),.078,.055,1.,.045);f.kap('kopf',(0,.803,-1.105),(0,.808,-1.128),.046,.034,1.05,.015)
    f.kap('kiefer',(0,.775,-.89),(0,.748,-1.05),.066,.040,1.,.025);f.spiegel(lambda v,n:f.kap('kopf',(v*.085,.83,-.80),(v*.07,.82,-.885),.085,.06,1,.05))
    f.spiegel(lambda v,n:ohr(f,v,n,(.105,.975,-.775),(.122,1.015,-.768),.055,.02,.9));f.kap('rute0',(0,.80,.70),(0,.75,.79),.075,.055,1,.05);f.kap('rute1',(0,.75,.79),(0,.70,.82),.05,.025,1,.03)
    def lauf(v,n):
        q=v*.185
        for j,p in enumerate([(q,.66,-.30),(q,.42,-.22),(q,.14,-.28),(q,.055,-.30)]):f.gelenk('vor'+n+str(j),p)
        f.kette('vor'+n+'0',[((q*.9,.74,-.27),.17),((q,.58,-.27),.15),((q,.42,-.22),.112)],.8,.07);f.kette('vor'+n+'1',[((q,.42,-.22),.112),((q,.27,-.25),.092),((q,.14,-.28),.078)],1,.03)
        f.kap('vor'+n+'2',(q,.14,-.28),(q,.07,-.30),.078,.078,1.05,.03);f.kap('vor'+n+'3',(q,.062,-.29),(q,.05,-.40),.074,.056,1.2,.03)
        q=v*.19
        for j,p in enumerate([(q,.62,.50),(q,.40,.40),(q,.15,.56),(q,.06,.53)]):f.gelenk('hinter'+n+str(j),p)
        f.kette('hinter'+n+'0',[((q*.85,.68,.50),.205),((q,.54,.46),.175),((q,.40,.40),.125)],.8,.07);f.kette('hinter'+n+'1',[((q,.40,.40),.122),((q,.27,.49),.095),((q,.15,.56),.076)],1,.03)
        f.kap('hinter'+n+'2',(q,.15,.56),(q,.075,.545),.076,.075,1.05,.03);f.kap('hinter'+n+'3',(q,.06,.555),(q,.05,.385),.070,.054,1.2,.03)
    f.spiegel(lauf)
    def farbe(p,n,b):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];na=np.array(f.ordnung)[b];r=rausch(p,13)*.5+rausch(p,37,5)*.5
        a=c(0x59402c)+(c(0x7f5f40)-c(0x59402c))*glatt(-.2,.9,n[:,1]+.3*r)[:,None]
        bei=np.array([k.startswith(('vor','hinter')) for k in na]);a=a+(c(0x33251c)-a)*(bei*glatt(.55,.2,y))[:,None];a=a+(c(0x9a7a55)-a)*(np.isin(na,['brust','hals'])*glatt(.82,1.05,y)*(.5+.3*r))[:,None]
        ko=np.isin(na,['kopf','kiefer']);a=a+(c(0xa98660)-a)*(ko*glatt(-.92,-1.02,z)*.85)[:,None];a=a+(c(0x6b4c33)-a)*(ko*glatt(-.95,-.84,z)*.6)[:,None]
        a=a+(c(0x1f1918)-a)*(ko*glatt(-1.108,-1.122,z))[:,None];a=a+(c(0x2a1f1a)-a)*(ko*np.exp(-((y-.777)/.008)**2)*glatt(-.95,-1.01,z)*.85)[:,None]
        a=a+(c(0x2c211b)-a)*(ko*np.exp(-((x-.066)**2+(y-.896)**2+(z+.972)**2)/.0009)*.8)[:,None]
        oh=np.isin(na,['ohrL','ohrR']);a=a+(c(0x3b2a20)-a)*(oh*.55)[:,None];a=a+(c(0x8f7058)-a)*(oh*glatt(.3,.8,-n[:,2])*.7)[:,None]
        return a*(1+.12*r)[:,None]
    def zotte(p,b):
        na=np.array(f.ordnung)[b];l=np.zeros(len(p))
        for k,w in(('rumpf',.085),('brust',.095),('hals',.10),('rute0',.06),('rute1',.05)):l[na==k]=w
        l[np.isin(na,['hinterL0','hinterR0','vorL0','vorR0'])]=.075;l[np.isin(na,['hinterL1','hinterR1','vorL1','vorR1'])]=.05;l[(na=='kopf')&(p[:,2]>-.86)]=.045;return l
    s=Satz();koerper(s,f,.019 if stufe==0 else .024 if stufe==1 else .036,(16000,4400,1200)[stufe],farbe,stufe,zotte)
    if stufe<2:
        def auge(v,n):
            x=haut(f,.897,-.955)-.005;kugel(s,f,'kopf',(v*(x-.010),.897,-.955),(.0165,.0150,.0185),0x1c1410,6,.3,12);kugel(s,f,'kopf',(v*(x-.006),.898,-.957),(.0140,.0118,.0140),0x4a2c16,6,.14,12);kugel(s,f,'kopf',(v*(x+.001),.899,-.959),(.0080,.0072,.0075),0x0a0807,6,.1,10)
            for e in(-2,-1,0,1,2):
                kugel(s,f,'vor'+n+'3',(v*.185+e*.027,.034,-.447+.013*abs(e)),(.0075,.0095,.034),0x4a3f36,4,.42,6);kugel(s,f,'hinter'+n+'3',(v*.19+e*.025,.028,.338+.011*abs(e)),(.007,.008,.022),0x4a3f36,4,.42,6)
        f.spiegel(auge)
    return f,s
def b8(a):return np.rint(a).clip(0,255).astype('u1').tobytes()
def schreiben():
    with open(ZIEL,'wb') as o:
        o.write(struct.pack('<4si',b'ARW1',6));daten={}
        for art,bau in enumerate((wolf,baer)):
            for stufe in range(3):
                f,s=bau(stufe);p,n,col,uv,st,g,i=s.fertig();assert len(p)<65000 and np.isfinite(p).all() and np.isfinite(n).all()
                o.write(struct.pack('<5i',art,stufe,len(f.ordnung),len(p),i.size))
                for k in f.ordnung:b=k.encode();o.write(bytes([len(b)])+b+struct.pack('<3f',*f.g[k]))
                o.write(p.astype('<f4').tobytes());o.write(np.rint(n*32767).clip(-32767,32767).astype('<i2').tobytes());o.write(b8(col));o.write(uv.astype('<f4').tobytes());o.write(b8(st*[1,255,255,255]));o.write(b8(g*[1,1,255]));o.write(i.astype('<u2').tobytes())
                print('RAUBWILD',f.name,'Stufe',stufe,len(p),'Punkte',len(i),'Dreiecke, Höhe %.2f Länge %.2f tiefster %.3f'%(p[:,1].max(),np.ptp(p[:,2]),p[:,1].min()),flush=True)
                daten[art,stufe]=(p,col,i,n)
    return daten
def bilder(daten):
    sc=bpy.context.scene
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    for(art,st),(p,col,i,n) in daten.items():
        m=bpy.data.meshes.new('b');_,einzig=np.unique(np.sort(i,1),axis=0,return_index=True);i=i[np.sort(einzig)][:,::-1];m.from_pydata(p[:,[0,2,1]].tolist(),[],i.tolist());m.update();a=m.color_attributes.new('F','FLOAT_COLOR','POINT');a.data.foreach_set('color',np.concatenate([(col[:,:3]/255)**2.2,np.ones((len(col),1))],1).astype('f').ravel())
        m.polygons.foreach_set('use_smooth',[True]*len(m.polygons));m.normals_split_custom_set_from_vertices(n[:,[0,2,1]].tolist())
        ob=bpy.data.objects.new('b%d%d'%(art,st),m);bpy.context.collection.objects.link(ob);ob.rotation_euler=(0,0,math.radians(-58+0));ob.location=(st*2.1-2.1,0,-art*1.6)
        ma=bpy.data.materials.new('m');ma.use_nodes=True;nt=ma.node_tree;v=nt.nodes.new('ShaderNodeVertexColor');v.layer_name='F';bs=nt.nodes['Principled BSDF'];bs.inputs['Roughness'].default_value=.85;nt.links.new(v.outputs[0],bs.inputs['Base Color']);m.materials.append(ma)
    l=bpy.data.lights.new('s','SUN');l.energy=2.2;sc.view_settings.view_transform='Standard';o=bpy.data.objects.new('s',l);o.rotation_euler=(.8,.3,.4);bpy.context.collection.objects.link(o)
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;nt=w.node_tree;hg=next((n for n in nt.nodes if n.type=='BACKGROUND'),None) or nt.nodes.new('ShaderNodeBackground');aus=next((n for n in nt.nodes if n.type=='OUTPUT_WORLD'),None) or nt.nodes.new('ShaderNodeOutputWorld');nt.links.new(hg.outputs[0],aus.inputs[0]);hg.inputs[0].default_value=(.36,.4,.45,1)
    ca=bpy.data.cameras.new('k');ca.type='ORTHO';ca.ortho_scale=6.4;k=bpy.data.objects.new('k',ca);k.location=(0,-9,.55);k.rotation_euler=(math.radians(84),0,0);bpy.context.collection.objects.link(k);sc.camera=k
    sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=False;sc.render.threads_mode='FIXED';sc.render.threads=6;sc.render.resolution_x=1800;sc.render.resolution_y=1000;sc.render.filepath=BILD+'/Raubwild.png';bpy.ops.render.render(write_still=True)
    for ob in bpy.data.objects:
        if ob.name[0]=='b':ob.hide_render=ob.name[2]!='0';ob.location=((0,0,0) if ob.name[1]=='0' else (1.15,0,0));ob.rotation_euler=(0,0,math.radians(-38))
    ca.ortho_scale=1.9;k.location=(.1,-9,1.75);sc.render.filepath=BILD+'/Koepfe.png';bpy.ops.render.render(write_still=True)
d=schreiben()
if BILD:bilder(d)
