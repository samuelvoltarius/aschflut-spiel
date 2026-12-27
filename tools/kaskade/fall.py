"""Two rock gullies at the eastern tarn. Local s points downstream, b across.
This module only appends solid meshes. It never writes the world or edits the heights.
"""
import sys
from pathlib import Path
# The scenery modules live next to tools/glockenbruch; werk.py already adds it, a direct import from passwelt needs it too.
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'glockenbruch'))
from schmuck import *

class Rinne:
    def __init__(self,hoch):
        self.hoch=hoch
        self.r=np.random.default_rng(411777 if hoch else 422687)
        # Centre and flow direction come from gebiet.FAELLE so rock and terrain always agree (0 = Wehrfall, 1 = Sturmfall).
        fall=FAELLE[1 if hoch else 0]
        self.mitte=v3(fall['mitte'][0],fall['mitte'][1],0)
        self.vor=unit(v3(fall['vor'][0],fall['vor'][1],0))
        self.quer=v3(-self.vor[1],self.vor[0],0)
        self.b=Batch()

    def ort(self,s,b,y):
        return self.mitte+np.asarray(s)[...,None]*self.vor+np.asarray(b)[...,None]*self.quer+np.asarray(y)[...,None]*zup

    def schiefer(self,s,b,y,rs,rb,basis=None,dreh=0,stufe=False,feucht=0,neigung=0,n=12):
        """Split granitic shoulder with distinct joint planes, a wet toe and moss on ledges."""
        r=self.r
        def drehen(ds,db):
            return s+ds*cos(dreh)-db*sin(dreh),b+ds*sin(dreh)+db*cos(dreh)
        if stufe:
            # Front of a shelf lies at s+rs. Several shallow watercourses share this lip.
            l=np.linspace(-1,1,13)
            vz=np.r_[l,1.08,1.13,1.02,.37,-.31,-.96,-1.11,-1.08]
            ux=np.r_[1.-.08*abs(l)**6,.69,-.34,-.93,-1.04,-.99,-.92,-.42,.61]
            n=len(vz)
        else:
            t=np.linspace(0,2*pi,n,endpoint=False)+r.uniform(-1.48,1.48,n)/n
            shape=r.uniform(.49,.86)
            ux=np.sign(np.cos(t))*abs(np.cos(t))**shape
            vz=np.sign(np.sin(t))*abs(np.sin(t))**shape
        size=r.uniform(.963,1.033,n) if stufe else r.uniform(.859,1.141,n)
        ux*=size
        vz*=size
        if basis is None:
            ground=self.ort(*drehen(rs*ux,rb*vz),0)
            basis=min(y-.48*min(rs,rb),min(h(x,z) for x,z,_ in ground))-.42
        assert basis<y
        l=y-basis
        amt=min(l*.115,min(rs,rb)*.379)
        lift=ux*r.uniform(-.57,.62)+vz*r.uniform(-.77,.77)
        slip=r.uniform(-.15,.15,2)
        drift=r.uniform(.62,2.4)
        prof=[(0,1.13,.31),(.31,1.05,.48),(.58,.982,.56),(.77,1.018,.63),(.955,1.,.72),(.998,.95,.86),(1,.57,.91)] if stufe else [
             (0,1.058,.36),(.26,1.04,.47),(.47,.947,.59),(.58,.971,.62),
             (.735,.856,.71),(.867,.806,.78),(.956,.612,.825),(1.,.32,.92)]
        rows=[];tint=[]
        for i,(v,k,value) in enumerate(prof):
            rr=k+r.uniform(-1,1,n)*(.011 if stufe else .063)
            dx=rr*ux+(.0 if stufe else v*slip[0])+v*neigung
            db=rr*vz+(.0 if stufe else v*slip[1])
            a,c=drehen(rs*dx,rb*db)
            x=r.uniform(-.95,.95,n)
            wiggle=amt*(x*.4+lift*v)
            if stufe:wiggle=(.018*x+.03*lift) if v>.91 else wiggle*.54
            level=basis+v*l+wiggle
            rows.append(self.ort(a,c,level))
            tint.extend(np.full(n,value))
        centre=self.ort(s+rs*(neigung+(slip[0] if not stufe else 0)),b,y+(.016 if stufe else .027*amt))
        p=np.vstack([*rows,centre])
        # Every triangle has its true bevel normal and a small shared component at joints.
        ts=[]
        for j in range(len(rows)-1):
            for i in range(n):
                a=j*n+i;c=j*n+(i+1)%n
                if (i+j)%2:ts.extend(((a,c,c+n),(a,c+n,a+n)))
                else:ts.extend(((a,c,a+n),(c,c+n,a+n)))
        start=n*(len(rows)-1)
        for i in range(n):ts.append((start+i,start+(i+1)%n,len(p)-1))
        ts=np.array(ts)
        tri=p[ts]
        norm=unit(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]))
        smooth=np.zeros_like(p)
        for k in range(3):np.add.at(smooth,ts[:,k],norm)
        normals=unit(.64*norm[:,None,:]+.36*unit(smooth)[ts])
        a=np.abs(norm).argmax(axis=1)
        # Match the adjoining faces in world-space metres, including camera collision geometry.
        uv=np.stack([np.where(a[:,None]==0,-tri[:,:,1],tri[:,:,0]),np.where(a[:,None]==2,-tri[:,:,1],tri[:,:,2])],-1)*.24
        x,z,e=np.moveaxis(tri,-1,0)
        up=np.clip((normals[:,:,2]-.15)*1.6,0,1)
        stratum=.062*np.sin(e*10.79+x*1.14+z*2.13)+.093*np.sin(e*3.1+x*.22+z*.51)
        lich=np.clip(.24+.54*np.sin(x*2.52+np.sin(2.71*z)+drift)+.37*np.sin(z*1.73-e*2.81),0,1)
        moss=np.clip((up*.86+.174)*lich+.11*feucht,0,.81)[...,None]
        shade=np.r_[tint,.94][ts]*r.uniform(.82,1.07)*(.98+stratum)
        wet=feucht*(1.-up*.27)*(.79+.21*np.sin(4.49*x+3.78*z+e*.53))
        wet=np.maximum(wet,np.clip((1.-e)*.62,0,.83))
        hue=np.array([.88,.914,.94])*(1.-moss)+moss*np.array([.428,.69,.288])
        col=hue*shade[...,None]*(1.-np.array([.57,.44,.28])*wet[...,None])
        self.b.add('Klippe',tri.ravel(),np.arange(ts.size),normals,col.reshape(-1,3),uv)

    def platte(self,a,b,y,ende,breit):
        self.schiefer((a+ende)/2,b,y,(ende-a)/2,breit,stufe=True,feucht=.93)

    def anschluss(self,grund):
        # Extend only into the unwalkable rock face. The downstream end stays in the lake.
        for s,b,y,rs,rb,dreh,neigung,feucht in grund:
            self.schiefer(s,b,y,rs,rb,dreh=dreh,feucht=feucht,neigung=neigung,n=int(self.r.integers(10,16)))

    def kies(self,inseln):
        r=self.r
        for s,b,h0,w in inseln:
            self.schiefer(s,b,h0,w,w*r.uniform(.58,1.44),dreh=r.uniform(-.93,.74),neigung=.069,feucht=.88,n=10)
            for i in range(6):
                a=r.uniform(0,6.283)
                d=w*r.uniform(.65,1.36)
                rr=w*r.uniform(.105,.326)
                ss,bb=s+cos(a)*d,b+sin(a)*d
                q=self.ort(ss,bb,0)
                ht=max(.055,h(q[0],q[1]))+rr*r.uniform(.631,1.33)
                self.schiefer(ss,bb,ht,rr,rr*r.uniform(.56,1.31),dreh=a,feucht=.96,n=7)

    def wehr(self):
        # Three staggered shelves and a broken channel at the old weir.
        self.platte(-4.3,.28,8.805,.092,2.064)
        self.platte(-2.04,.207,5.648,3.126,2.42)
        self.platte(1.23,-.472,2.272,5.806,1.971)
        self.anschluss([
            (-5.58,.5,10.06,2.88,3.32,.078,.12,.43),
            (-2.74,-2.61,11.12,2.41,1.89,-.30,-.14,.58),
            (-2.28,3.72,10.38,2.73,2.23,-.26,-.05,.46),
            (-3.95,6.03,7.36,3.66,2.24,.249,.14,.12),
            (-3.87,-4.81,8.54,3.26,2.08,-.389,.08,.23),
            (-.66,2.29,9.96,1.43,1.19,.06,-.12,.73),
            (-.47,-1.84,9.535,1.63,.992,-.09,.08,.88),
            (.176,-3.65,7.659,2.281,1.93,-.33,.18,.4),
            (1.66,3.873,7.62,2.54,1.49,.182,-.19,.67),
            (2.12,-2.39,6.75,1.716,.89,.16,-.16,.83),
            (3.85,-3.49,4.511,1.471,1.329,-.569,.262,.67),
            (1.62,-1.415,6.374,.679,.41,.13,.062,.938),
            (2.53,2.166,6.5,.92,.598,-.326,.054,1),
            (2.731,.642,6.143,.523,.319,-.427,.077,.985),
            (4.72,-2.224,3.453,.951,.82,-.173,-.11,.96),
            (4.67,.848,3.384,1.126,.723,.39,.117,1),
            (3.36,3.438,4.73,1.863,1.341,-.311,-.059,.71),
            (3.94,5.31,2.878,2.08,1.64,.26,.09,.43),
            (5.023,2.896,2.555,1.18,1.04,.182,.121,.94),
            (4.317,-4.287,2.904,1.35,1.04,.632,.322,.72),
            (5.14,-1.595,2.863,.83,.49,.33,.06,.96),
            (5.233,.445,2.761,.588,.286,-.47,.243,1),
            (6.056,-2.72,1.832,.894,.611,.526,.044,1),
        ])
        self.kies([(6.17,1.87,1.231,.878),(6.37,-1.904,1.005,.777),(7.22,1.178,.629,.495),
                   (7.379,-2.69,.488,.58),(5.428,-3.81,1.53,.843),(7.674,-1.581,.398,.314)])

    def sturm(self):
        # A long open leap above the boss arena and an asymmetric split at the second step.
        self.platte(-6.3,0,17.521,.176,2.941)
        self.platte(-1.81,2.84,10.153,3.022,1.442)
        self.platte(-2,.02,5.797,6.313,4.842)
        self.platte(4.581,1.688,2.412,8.835,2.66)
        self.anschluss([
            (-8.25,1.68,19.93,4.619,5.414,.364,.02,.245),
            (-6.89,6.762,20.585,5.632,5.463,-.129,.15,.231),
            (-5.85,-5.12,16.293,4.633,3.681,.143,-.115,.179),
            (-3.4,11.53,15.389,5.1,3.984,.18,.145,.225),
            (-1.991,-8.541,9.529,4.58,3.889,-.14,-.132,.277),
            (-3.813,3.042,21.477,3.323,1.764,-.28,.117,.473),
            (-1.184,-3.63,19.286,2.714,1.348,-.29,-.2,.494),
            (-.682,4.821,18.37,2.637,2.267,.192,-.168,.534),
            (-.349,2.297,18.621,1.014,.612,-.143,.002,.83),
            (.376,-2.938,17.947,1.494,1.064,.225,-.248,.638),
            (1.76,-5.32,14.991,2.749,2.125,-.349,.234,.763),
            (1.04,6.591,16.221,3.618,2.917,-.305,.131,.553),
            (2.331,4.789,13.23,1.774,1.188,.264,.098,.741),
            (5.348,7.012,10.659,2.461,2.497,.921,-.272,.57),
            (3.384,3.856,10.61,1.268,.748,.193,-.178,.952),
            (3.71,-4.424,10.78,2.543,1.241,.313,-.07,.786),
            (4.29,-6.966,8.44,2.31,2.31,-.24,.17,.537),
            (6.47,-5.514,6.544,2.824,2.324,-.11,-.214,.65),
            (5.414,4.332,7.17,1.591,1.491,-.164,.018,.973),
            (5.61,-.441,6.984,1.389,.878,.164,-.1,.89),
            (4.763,-2.993,6.414,.894,.483,.184,-.065,.99),
            (5.572,2.504,6.417,.786,.32,-.194,-.041,.94),
            (7.921,3.856,4.682,1.971,1.41,.379,-.25,.84),
            (6.24,-3.557,6.54,1.179,.649,-.392,.119,1),
            (7.383,-.541,4.22,1.544,.774,-.367,.062,.972),
            (8.368,2.201,3.16,1.052,.512,.357,.069,.94),
            (8.271,-3.673,3.014,1.894,.895,-.615,.207,.89),
            (8.635,.004,3.18,.74,.503,.122,-.067,.918),
            (7.938,5.029,3.474,1.956,1.883,.187,.178,.57),
            (7.494,-6.277,3.643,1.632,2.49,.573,.352,.772),
        ])
        self.kies([(8.94,-4.475,1.9,1.381),(10.947,-3.445,.543,.584),(9.837,-.537,1.264,.817),
                   (10.13,2.699,.694,.622),(9.336,4.215,1.886,1.27),(10.58,4.755,.991,.833),
                   (11.725,-1.118,.498,.479),(11.252,3.351,.439,.394),(9.661,-5.896,.715,.788)])


def bauen():
    for hoch in (False,True):
        rinne=Rinne(hoch)
        if hoch:rinne.sturm()
        else:rinne.wehr()
        for ref in rinne.b.emit():
            node("Sturmfall" if hoch else "Wehrfall",ref)
