"""Gemeinsames für Kleinteile und Möbel: Holzgefäße, Tücher, Polster, Blätter."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from baukasten import *
def register(tab,**fest):
    def teil(name,masse,stoffe,text='',**k):
        def d(f):tab[name]=dict(f=f,masse=masse,baustoffe=stoffe,text=text,**{**fest,**k});return f
        return d
    return teil
def scheibe(b,o,r,n=5,stoff='brett',auf=True,ton=None):
    """Deckel aus Brettern, rund. o Mitte."""
    n=n if b.lod==0 else 1
    if n==1:
        m=8 if b.lod else 14;P=[(o[0]+r*math.cos(i/m*2*PI),o[1]+r*math.sin(i/m*2*PI),o[2]) for i in range(m)];b.tafel(P if auf else P[::-1],REIHEN[stoff][0],0,(.85,)*3);return
    for i in range(n):
        x0,x1=-r+2*r*i/n,-r+2*r*(i+1)/n-.004;A=[(x0+(x1-x0)*q/4,math.sqrt(max(0,r*r-(x0+(x1-x0)*q/4)**2))) for q in range(5)];P=[(o[0]+x,o[1]-y,o[2]) for x,y in A]+[(o[0]+x,o[1]+y,o[2]) for x,y in A[::-1]];Q=[]
        for p in P:
            if not Q or math.dist(p,Q[-1])>1e-4:Q.append(p)
        if math.dist(Q[0],Q[-1])<1e-4:Q.pop()
        t=ton or b.U(.72,1.0);b.tafel(Q if auf else Q[::-1],REIHEN[stoff][i%2],1,(t,t*.97,t*.92),b.U(0,3))
def dauben(b,o,h,ru,rm,ro,n=16,stoff='brett',innen=False,ton=1.):
    """Gefäß aus Dauben, außen mit Fugen; innen auch die Innenwand."""
    n=n if b.lod==0 else 8 if b.lod==1 else 6;m=6 if b.lod==0 else 2;R=lambda t:(ru*(1-t)+ro*t)+(rm-(ru+ro)/2)*4*t*(1-t)
    for i in range(n):
        a0,a1=i/n*2*PI,(i+1)/n*2*PI;g=.05*(a1-a0) if b.lod==0 else 0;to=b.U(.68,1.0)*ton;v=[];l=[];u=b.U(0,3);tief=.006 if b.lod==0 else 0
        for j in range(m+1):
            t=j/m
            for k,(a,d) in enumerate(((a0,-tief),(a0+g,0),(a1-g,0),(a1,-tief)) if b.lod==0 else((a0,0),(a1,0))):r=R(t)+d;v.append((o[0]+r*math.cos(a),o[1]+r*math.sin(a),o[2]+h*t));l.append((u+t*h,.02+(a-a0)*R(t)))
        q=4 if b.lod==0 else 2;f=[[j*q+k,j*q+k+1,(j+1)*q+k+1,(j+1)*q+k] for j in range(m) for k in range(q-1)];b.netz(v,f,[[l[k] for k in w] for w in f],REIHEN[stoff][i%len(REIHEN[stoff])],(to,to*.96,to*.9))
    if innen:b.dreh(o,[(R(1)-.0,h),(R(1)-.022,h),(R(.5)-.022,h*.5),(R(0)-.022,.03)],'brett0',n,(.6*ton,.56*ton,.5*ton))
    return R
def reif(b,o,R,h,t,br=.035,stoff='eisen',n=16):
    if b.lod==2:return
    r0,r1=R(t-br/2/h)+.0,R(t+br/2/h)+.0;b.dreh((o[0],o[1],o[2]+h*t-br/2),[(r0,0),(r0+.007,.002),(r1+.007,br-.002),(r1,br)],stoff,n if b.lod==0 else 8,(1.1,)*3)
def tuch(b,o,w,l,h,stoff='wolle',falten=.012,nu=14,nv=14,hang=(.2,.2),kopf=0.,ton=(1,1,1),uvm=1.):
    """Decke über einer Fläche w × l (Mitte o, Oberkante): hängt an ±x um hang[0], am Fußende -y um hang[1]."""
    r=b.eigen();sa=r.random()*30;W=w+2*hang[0];L=l+hang[1]
    def fn(a,c):
        s=a*W-W/2;t=c*L-hang[1];x=max(-w/2,min(w/2,s));d=abs(s)-w/2;z=0;ox=0
        if d>0:q=min(1,d/.05);z-=d-.012*q;ox=math.copysign(.02*q+.03*d+falten*math.sin(t*17+sa)*min(1,d/.1),s)
        y=-l/2+max(0,t);oy=0
        if t<0:q=min(1,-t/.05);z-=-t-.012*q;oy=-(.02*q+falten*1.2*math.sin(s*15+sa)*min(1,-t/.1))
        z=max(z,-h+.03)+.010*nn(s*4,t*4,sa)+.012*nn(s*1.7,t*1.7,sa+4)
        return (o[0]+x+ox,o[1]+y+oy,o[2]+z+.012)
    uf=lambda a,c:(c*L/uvm,.012+a*W/uvm*.488/max(.488,W/uvm));b.flaeche(fn,nu,nv,stoff,uf,ton)
    if b.lod<1 and max(hang)>.15:b.flaeche(lambda a,c:tuple(p-(.006 if i==2 else 0) for i,p in enumerate(fn(a,c))),nu,nv,stoff,uf,tuple(q*.6 for q in ton),True)
def polster(b,o,m,stoff='leinen',ecke=.35,ton=(1,1,1),nu=16,nv=8,delle=0.):
    """Kissen, Sack, Laib: abgerundeter Quader, o Mitte."""
    r=b.eigen();sa=r.random()*50;P=lambda c,e:math.copysign(abs(c)**e,c)
    def fn(a,c):
        w=a*2*PI;t=-PI/2+c*PI;x,y,z=P(math.cos(w),ecke)*P(math.cos(t),ecke)*m[0]/2,P(math.sin(w),ecke)*P(math.cos(t),ecke)*m[1]/2,P(math.sin(t),max(.55,ecke))*m[2]/2;q=1+.07*nn(math.cos(w)*1.6+sa,math.sin(w)*1.6,t*1.4);z-=delle*math.exp(-((x/m[0]*3)**2+(y/m[1]*3)**2)) if z>0 else 0
        return (o[0]+x*q,o[1]+y*q,o[2]+z*q)
    U=max(.25,round((m[0]+m[1])*2*4)/4);H=ATLAS[stoff]['hoehe']/DICHTE;b.flaeche(fn,nu,nv,stoff,lambda a,c:(a*U,.012+(1-c)*min(H-.024,m[2]+.4*m[1])),ton)
def blatt(b,o,rich,zelle,g=.28,steil=.8,ton=(1,1,1)):
    """Eine Pflanzenkarte aus der Laubreihe; o Fuß, rich Drehwinkel."""
    c,s=math.cos(rich),math.sin(rich);O_=Vector(o);x=Vector((c,s,0))*g/2;n=Vector((-s,c,0));u=(n*(1-steil)+O*steil).normalized()*g;z=zelle*.25
    b.netz([O_-x,O_+x,O_+x+u,O_-x+u],[[0,1,2,3]],[[(z+.004,.248),(z+.246,.248),(z+.246,.004),(z+.004,.004)]],'laub',ton)
def scheit(b,a,c,r,ton=1.):
    """Gespaltenes Holzscheit mit Rinde."""
    a,c=Vector(a),Vector(c);x=(c-a).normalized();y=x.orthogonal().normalized();w=b.U(0,6.28);z=x.cross(y);y,z=y*math.cos(w)+z*math.sin(w),z*math.cos(w)-y*math.sin(w);k=5 if b.lod==0 else 3;of=b.U(1.5,2.6)
    ring=[(0,0)]+[(r*1.15*math.cos(-of/2+of*i/k),r*1.15*math.sin(-of/2+of*i/k)) for i in range(k+1)];m=len(ring);P=[p+y*(q[0]-r*.5)+z*q[1] for p in(a,c) for q in ring];L=(c-a).length;u=b.U(0,3);t=b.U(.8,1.15)*ton
    f=[[i,i+1,m+i+1,m+i] for i in range(1,m-1)];b.netz(P,f,[[(u,.02+.03*i),(u,.05+.03*i),(u+L,.05+.03*i),(u+L,.02+.03*i)] for i in range(1,m-1)],'rinde',(t,)*3)
    b.netz(P,[[0,1,m+1,m],[m-1,0,m,2*m-1]],[[(u,.02),(u,.02+r),(u+L,.02+r),(u+L,.02)]]*2,'diele0',(t*1.05,t,t*.88))
    if b.lod<2:e=b.r.randrange(16)*.25+.125;W=[(e+q[0]*.9,.125+q[1]*.9) for q in ring];b.netz(P,[list(range(m))[::-1],[m+i for i in range(m)]],[W[::-1],W],'hirn',(t*1.1,t,t*.85))
def hebel(b,p,q,r,stoff='eisen',n=8,ab=0,ton=(1,1,1)):b.rohr([Vector(p),Vector(q)],r,stoff,n,ton,ab,True)
def glut(b,x,y,z,rx,ry):
    """Glutbett: dunkle Kohlen, dazwischen leuchtet es."""
    r=b.r;f=lambda k,h:(lambda a,c:(x+k*rx*c*math.cos(a*2*PI)*(1+.10*math.sin(a*19)),y+k*ry*c*math.sin(a*2*PI)*(1+.10*math.sin(a*25)),z+h*(1-c*c)-.004+.008*nn(a*6,c*5,x)))
    b.flaeche(f(1.55,.030),18,4,'fels',lambda a,c:(a*.8,.02+.2*c),(1.05,1.03,1.0),True);b.flaeche(f(.95,.048),16,3,'glut',lambda a,c:(a*.9,.01+.10*c),(1.1,1,1),True)
    for i in range(46 if b.lod==0 else 14 if b.lod==1 else 0):
        a=i*2.39996;q=math.sqrt((i+.5)/(46 if b.lod==0 else 14));g=r.uniform(.05,.085)*(1 if b.lod==0 else 1.5);b.stein((x+rx*q*math.cos(a),y+ry*q*math.sin(a),z+.045*(1-q*q)+.012),(g,g*.9,g*.7),rund=.3,n=1 if b.lod else 2,moos=0,stoff='glut' if q<.72 or r.random()<.35 else 'kohle',ton=r.uniform(.8,1.3))
