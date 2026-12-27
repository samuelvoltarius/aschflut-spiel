"""Compile only the two channels and their spray. No call to the world builder."""
from pathlib import Path
import math
import struct
import sys
import io
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import map_coordinates
ROOT=Path(__file__).resolve().parent
sys.path.insert(0,str(ROOT.parent/'glockenbruch'))
from fall import Rinne,triang,unit,transform,zup


def tile(n=384):
    """Toroidal billows, ridged turbulence, cellular foam, and tiny highlights."""
    pixel=np.arange(n)/n
    x,y=np.meshgrid(pixel,pixel)
    rng=np.random.default_rng(1671240)
    def lattice(scale,u=x,v=y):
        return map_coordinates(rng.normal(0,1,(scale,scale)),(v*scale,u*scale),order=3,mode='grid-wrap')
    def form(scale,u=x,v=y,H=.68,octaves=4):
        return sum(H**i*lattice(scale*2**i,u,v) for i in range(octaves))
    # Flow advects this field twice at different speeds in the surface shader.
    u=x+.018*form(5,H=.53)
    v=y+.018*form(6,H=.56)
    billows=form(6,u,v)
    veins=form(13,u,v,.71)
    w=22
    centres=rng.uniform(.09,.91,(w,w,2))
    ux=np.floor(u*w).astype(int);vy=np.floor(v*w).astype(int)
    a=b=np.full((n,n),100.)
    for i in range(-1,2):
        for j in range(-1,2):
            c=centres[(vy+j)%w,(ux+i)%w]
            dst=np.hypot(u*w-ux-i-c[...,0],v*w-vy-j-c[...,1])
            b=np.minimum(b,np.maximum(a,dst))
            a=np.minimum(a,dst)
    foam=np.exp(-9.*(b-a))
    fine=form(74,u,v,.71,3)
    def pos(t):return np.clip(.5+t/(t.std()*4.16),0,1)
    return np.rint(255*np.stack((pos(billows),pos(veins),foam,pos(fine)),2)).astype('u1')


class Netz:
    def __init__(self):
        self.groups=[]
        self.first=0
    def add(self,p,n,uv,q,indices):
        # The 56-byte stride is mirrored by Kaskade.cs and both shaders.
        v=np.column_stack([transform(p.reshape(-1,3)),transform(n.reshape(-1,3)),
                           np.asarray(uv).reshape(-1,4),np.asarray(q).reshape(-1,4)]).astype('<f4')
        ix=np.asarray(indices,dtype=np.int32).ravel()
        assert len(v)>0 and ix.min()>=0 and ix.max()<len(v)
        assert np.isfinite(v).all() and len(ix)%3==0
        self.groups.append((v,ix+self.first))
        self.first+=len(v)
    def buffers(self):
        v=np.vstack([g[0] for g in self.groups])
        assert len(v)<65535
        i=np.concatenate([g[1] for g in self.groups]).astype('<u2')
        return v,i
    def emit(self):
        v,i=self.buffers()
        return struct.pack('<ii',len(v),len(i))+v.tobytes()+i.tobytes()


class Lauf(Rinne):
    def __init__(self,hoch):
        super().__init__(hoch)
        self.r=np.random.default_rng(40182 if hoch else 82311)
        self.fall,self.dunst=Netz(),Netz()
        self.weger=[]
        self.spritzpunkte=[]
        self.anker=self.ort(9.95,-.31,1.05) if hoch else self.ort(7.43,-.33,.75)
        self.brausen=self.ort(6.6,.64,5.75) if hoch else self.ort(4.23,.32,4.14)

    def tropfen(self,art,ort,velocity,life,rad,alpha):
        # Simulated at the vertex stage. Each particle has a different flight time and phase.
        r=self.r
        p=np.tile(ort,(4,1))
        v=np.tile(velocity,(4,1))
        uv=np.array([[-1,-1,life,0],[1,-1,life,0],[1,1,life,0],[-1,1,life,0]])
        uv[:,3]=r.random()
        q=np.tile([art,rad,alpha,r.random()],(4,1))
        self.dunst.add(p,v,uv,q,(0,1,2,0,2,3))

    def schaum(self,s,b,y,w,d,k,see=False):
        # A directional ellipse on the lake or on a shelf. Its wake trails downstream.
        r=self.r
        z,x=np.mgrid[-1:1:10j,-1:1:12j]
        uv=np.stack([x,z,np.full_like(z,w),np.full_like(z,d)],-1)
        p=self.ort(s+z*d,b+x*w,y+.016)
        basis=np.broadcast_to(self.vor,p.shape)
        shape=np.broadcast_to([1,k,float(see),r.random()],uv.shape)
        self.fall.add(p,basis,uv,shape,triang(*z.shape))
        self.spritzpunkte.append((s,b,y,w,d,k,see))
        for _ in range(round(64*k)):
            vy=r.uniform(1.19,3.98)*math.sqrt(k)
            pos=self.ort(s+r.uniform(-.175,.28),b+w*r.uniform(-.566,.566),y+.009)
            vel=self.vor*r.uniform(-.35,2.52)+self.quer*r.uniform(-2.01,2.01)+zup*vy
            self.tropfen(0,pos,vel,2*vy/9.81,r.uniform(.008,.028),r.uniform(.59,.946))
        for _ in range(round(19*k)):
            pos=self.ort(s+r.uniform(-.15,.22),b+w*r.uniform(-.656,.656),y+r.uniform(.046,.343))
            vel=self.vor*r.uniform(.09,.86)+self.quer*r.uniform(-.41,.4)+zup*r.uniform(.147,.711)
            self.tropfen(1,pos,vel,r.uniform(1.34,3.13),r.uniform(.326,.951)*k,r.uniform(.19,.42))

    def spiegel(self,s,b,weit,hoch):
        # View-dependent wash on the planar lake. All opaque terrain still writes depth.
        x,z=np.meshgrid(np.linspace(-1,1,5),np.linspace(-1,1,6))
        p=self.ort(s+7.82+z*13.2,b+x*17.4,.221)
        n=np.broadcast_to(self.vor,p.shape)
        uv=np.stack([x,z,np.full_like(x,weit),np.full_like(z,hoch)],-1)
        x,h,z=transform(self.ort(s,b,.21))
        shape=np.broadcast_to([2,x,h,z],uv.shape)
        self.fall.add(p,n,uv,shape,triang(*p.shape[:2]))

    def rinne(self,pfad,ziel,k=1.,flaum=.78,quelle=.25):
        """One feed, overhang and ballistic curtain. s,b,y,width in metres."""
        r=self.r
        seed=r.random()*2*np.pi
        anlauf=np.array(pfad)
        s,b,y,w=anlauf[-1]
        s1,b1,y1,w1=ziel
        hoehe=y-y1
        dauer=math.sqrt(2*hoehe/9.81)
        start=anlauf[0,0]
        self.weger.append((pfad,ziel,k))
        breiten=max(w,w1,anlauf[:,3].max())
        n=max(5,math.ceil(breiten/.123)+1)
        n0=max(3,math.ceil((s-start)/.147))
        n1=max(10,math.ceil((hoehe+s1-s)/.199))
        vor=np.linspace(start,s,n0,endpoint=False)
        quer,alt,weite=PchipInterpolator(anlauf[:,0],anlauf[:,1:],axis=0)(vor).T
        zurueck=(s-vor)/(1.31+.46*(s1-s)/dauer)
        t=np.linspace(0,1,n1)
        u=t*(1.145-.145*t)
        # A small vertical component at the brink. The falling profile stretches the
        # advected texture as speed increases, while wider curtains split into strands.
        ss=np.r_[vor,s+(s1-s)*u]
        bb=np.r_[quer,b+(b1-b)*t+.06*np.sin(t*np.pi+seed)*np.sin(t*np.pi)]
        yy=np.r_[alt,y-(hoehe+.064)*(.938*t*t+.062*t)]
        ww=np.r_[weite,w+(w1-w)*t-.293*w*np.sin(np.pi*t)]
        tt=np.r_[-zurueck,t*dauer]
        lift=np.r_[np.zeros(n0),np.sin(np.pi*t)]
        flug=np.r_[np.zeros(n0),np.minimum(t*4.32,1)]
        luft=np.r_[np.linspace(quelle,.126,n0),.126+(.541*flaum)*np.sqrt(t)+.36*(t**7)]
        x=np.linspace(-1,1,n)[None,:]
        m=self.ort(ss,bb,yy)
        normal=unit(np.cross(np.gradient(m,axis=0),self.quer))
        lane=x*(breiten*4.3+.934)
        # Broken, uneven foil edges even from a side view. Each narrow spray thread
        # follows the sheet rather than rotating towards the camera.
        wav=np.sin(1.43*lane+seed+tt[:,None]*2.061)*.6+.4*np.sin(lane*3.4+seed)
        filament=.71*np.cos(2.48*lane+tt[:,None]*1.004)+.37*np.sin(lane*4.754+seed)
        breite=ww[:,None]*(1.+.106*wav*x**4)
        l=breite*x*.5+.023*filament*flug[:,None]
        hub=(.026+lift[:,None]*min(.186,breiten*.153))*(filament-.961*x**4)
        hub+=.018*wav
        p=m[:,None,:]+l[...,None]*self.quer+hub[...,None]*normal[:,None,:]
        norm=unit(np.cross(np.gradient(p,axis=0),np.gradient(p,axis=1)))
        uv=np.stack(np.broadcast_arrays(x,tt[:,None],x*breiten*.5,seed/6.283),axis=2)
        dichte=k*np.minimum((ss-start)/max(.091,min(.46,(s-start)*.42)),1)
        q=np.stack(np.broadcast_arrays(np.zeros_like(l),flug[:,None],luft[:,None],dichte[:,None]),axis=2)
        self.fall.add(p,norm,uv,q,triang(n0+n1,n))
        # Threads peel away from the curtain and keep its local ballistic velocity.
        for j in range(round(12*breiten*dauer*k)):
            seg=int(r.integers(n0+1,n0+int(n1*.696)))
            a=int(r.integers(n))
            pos=p[seg,a]
            vel=(m[seg+1]-m[seg-1])/(tt[seg+1]-tt[seg-1])
            vel=vel+normal[seg]*r.uniform(.21,1.104)+self.quer*r.uniform(-.435,.436)
            time=(vel[2]+np.sqrt(vel[2]**2+2*9.81*max(.025,pos[2]-y1)))/9.81
            self.tropfen(2,pos,vel,time,r.uniform(.008,.024),r.uniform(.43,.88))
        if hoehe>4. and w>.5:
            for j in range(int(.87*w*hoehe)):
                seg=int(r.integers(n0+n1*.42,n0+n1))
                pos=p[seg,int(r.integers(n))]+.199*normal[seg]
                vel=self.vor*.181+.288*self.quer*r.uniform(-1,1)-zup*r.uniform(.347,1.7)
                life=min(r.uniform(1.34,2.13),.71+max(.13,(pos[2]-y1)/max(.327,-vel[2])))
                self.tropfen(1,pos,vel,life,r.uniform(.277,.724),r.uniform(.133,.29))

    def klein(self):
        self.spiegel(6.431,-.21,2.41,8.85)
        self.schaum(1.89,.01,6.014,1.14,.91,.73)
        self.schaum(4.475,-.43,2.717,1.223,.92,.768)
        self.schaum(5.996,1.477,.21,1.28,1.446,.66,True)
        self.schaum(7.354,-.397,.21,2.14,2.25,1.11,True)
        self.schaum(7.244,-1.653,.21,.94,1.394,.409,True)
        self.rinne([(-3.17,.23,9.239,1.179),(-1.07,.38,9.019,1.28),(.141,.235,8.976,1.46)],(1.722,.041,6.019,1.713),1,.617)
        self.rinne([(-.77,-.32,9.06,.312),(.01,-.54,8.95,.328)],(1.37,-.91,6.027,.399),.83,.819)
        self.rinne([(-.9,.61,9.03,.368),(.203,.89,8.952,.28)],(1.934,1.14,6.023,.416),.68)
        self.rinne([(1.14,.237,6.084,1.61),(2.28,-.183,5.952,1.591),(3.187,-.337,5.817,1.317)],(4.636,-.47,2.689,1.596),.96,.935,.91)
        self.rinne([(1.97,-.61,5.999,.429),(2.633,-.888,5.88,.678),(3.14,-1.178,5.812,.309)],(4.451,-1.22,2.724,.476),.703,.838,.79)
        self.rinne([(1.247,.392,6.051,.706),(2.15,.96,5.968,.65),(3.223,1.268,5.812,.812)],(6.031,1.462,.21,1.154),.926,.912,.78)
        self.rinne([(2.63,1.258,5.922,.321),(3.246,1.57,5.79,.258)],(5.698,1.811,.21,.453),.687,.982,.56)
        self.rinne([(4.061,-.491,2.784,1.571),(5.093,-.438,2.588,1.811),(5.891,-.431,2.415,1.975)],(7.42,-.295,.21,2.396),1.013,.92,.986)
        self.rinne([(4.28,-.886,2.733,.469),(5.34,-1.051,2.522,.54),(5.866,-1.316,2.45,.547)],(7.06,-1.679,.21,.603),.864,.967,.691)
        self.rinne([(4.72,.112,2.617,.28),(5.282,.039,2.505,.356),(5.994,.237,2.387,.165)],(7.563,.67,.21,.285),.77,.85,.82)

    def gross(self):
        self.spiegel(7.85,-.125,4.12,17.72)
        self.schaum(3.64,-.018,6.262,2.5,1.726,1.377)
        self.schaum(4.443,2.289,6.195,1.285,1.042,.857)
        self.schaum(7.925,1.192,2.712,1.419,.878,.83)
        self.schaum(9.589,-1.964,.21,3.23,3.58,1.57,True)
        self.schaum(10.633,1.338,.21,2.193,3.06,1.211,True)
        self.schaum(10.313,2.715,.21,1.491,2.101,.753,True)
        self.rinne([(-5.71,.126,18.384,2.241),(-2.193,-.37,17.902,2.548),(.269,-.104,17.716,2.936)],(3.798,-.373,6.211,4.119),1.035,.959)
        self.rinne([(-1.756,-.962,17.906,.84),(.132,-1.587,17.692,.773)],(3.344,-2.523,6.225,1.378),.926,.77)
        self.rinne([(-1.227,-1.526,17.846,.597),(.268,-1.886,17.672,.226)],(2.732,-3.274,6.222,.6),.637,1)
        self.rinne([(-1.41,.518,17.894,.637),(.411,1.072,17.676,.55)],(3.797,1.604,6.225,1.327),.802,.862)
        self.rinne([(-2.36,.598,17.93,1.17),(-.708,1.046,17.803,1.021),(.19,1.631,17.704,.911)],(2.492,2.363,10.431,1.181),.94,.97)
        self.rinne([(1.863,2.229,10.497,1.09),(3.137,2.447,10.303,1.381)],(4.47,2.546,6.157,1.698),.953,.98,.882)
        self.rinne([(2.731,-.766,6.318,2.657),(4.571,-1.44,6.158,2.24),(6.449,-1.969,5.993,2.39)],(9.585,-2.204,.21,3.411),1.064,.95,1)
        self.rinne([(3.718,-2.088,6.285,.812),(5.11,-2.458,6.081,.731),(6.199,-2.806,6.019,.442)],(8.95,-3.077,.21,.856),.832,.856,.82)
        self.rinne([(4.117,-.646,6.22,.917),(5.786,-1.321,6.072,.718),(6.683,-1.074,5.96,.511)],(9.424,-.836,.21,.716),.758,.874,.595)
        self.rinne([(2.927,.517,6.33,2.046),(4.633,1.029,6.15,2.374),(6.447,1.227,5.995,2.252)],(7.979,1.289,2.675,2.889),1.017,.973,.83)
        self.rinne([(3.932,1.917,6.287,1.16),(5.457,2.129,6.086,1.11),(6.429,2.963,5.951,1.017)],(7.81,2.944,2.603,1.021),.78,.945,.93)
        self.rinne([(7.298,1.034,2.773,2.414),(8.031,1.274,2.658,2.363),(8.897,1.061,2.542,1.848)],(10.557,1.214,.21,2.285),1,.861,.95)
        self.rinne([(7.282,2.266,2.81,.895),(8.097,2.631,2.661,1.012),(8.954,2.863,2.586,.99)],(10.45,3.015,.21,1.514),.93,.974,.84)
        self.rinne([(7.331,.313,2.719,.439),(8.766,.316,2.592,.312)],(10.539,.376,.21,.412),.801,.854,.83)

    def emit(self):
        head=np.r_[transform(self.brausen),transform(self.anker)].astype('<f4')
        return head.tobytes()+self.fall.emit()+self.dunst.emit()


def bauen():
    a,b=Lauf(False),Lauf(True)
    a.klein()
    b.gross()
    return a,b


def pack():
    data=io.BytesIO()
    data.write(b'WFR2')
    data.write(tile().tobytes())
    for q in bauen():
        print('Sturmfall' if q.hoch else 'Wehrfall',len(q.weger),'jets',len(q.dunst.groups),'quads',
              q.fall.first+q.dunst.first,'vertices')
        data.write(q.emit())
    return data.getvalue()


if __name__=="__main__":
    data=pack()
    dest=ROOT/"KaskadeFluss.bytes"
    if not dest.exists() or dest.read_bytes()!=data:dest.write_bytes(data)
    print(len(data),"bytes")
