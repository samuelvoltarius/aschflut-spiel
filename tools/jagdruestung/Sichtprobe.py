"""Project the authored armour on the game's stored keyframes, outside the Unity editor."""
import json, math, sys
from pathlib import Path
import numpy as np
from numba import njit
from scipy.spatial.transform import Rotation
from PIL import Image

root=Path(__file__).resolve().parents[2]
out=Path(__file__).resolve().parent/'ausgabe'
k=root/'Unity/Assets/StreamingAssets/Kleider'
parts={}
def read():
    with (out/'Teile.bin').open('rb') as f:
        for i in range(3):
            for familie in range(3):
                for rang in range(4):
                    for j in range(9):
                        n,d=np.fromfile(f,'<i4',2)
                        v=np.fromfile(f,'<f4',n*3).reshape((-1,3))
                        c=np.fromfile(f,'u1',n*4).reshape((-1,4))
                        t=np.fromfile(f,'<i4',d).reshape((-1,3))
                        parts[i,familie,rang,j]=(v,c[:,:3].astype(float)/255,t)
        assert not f.read(1)
def einheit(v):
    return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-8)
def maske(a,b,x):
    t=np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)
class Probe:
    def __init__(self,id):
        self.id=id
        self.person=json.loads((k/f'Person{id}.json').read_text('utf8'))
        self.names=self.person['names']
        self.rest=np.array(self.person['rest']).reshape(-1,3)
        self.tanz=np.fromfile(k/f'Tanz{id}.bin',np.float32)
    def clip(self,key):
        c=next(x for x in self.person['clips'] if x['name']==key)
        return self.tanz[c['offset']:c['offset']+c['count']*c['length']].reshape(c['count'],c['length'])[:,:7*len(self.names)].reshape(c['count'],-1,7)
    def rahmen(self,p,j,s):
        aufsatz=j==5
        if j==5:j=1
        names=self.names
        brust=names.index('spine_03')
        tor=Rotation.from_quat(p[:,brust,3:])
        slot=['spine_03','upperarm','lowerarm','calf','foot','','spine_02','pelvis','pelvis'][j]
        end=['','lowerarm','hand','foot','','','','',''][j]
        suffix=('' if j in [0,6,7,8] else '_r' if s==1 else '_l')
        ix=names.index(slot+suffix)
        x=p[:,ix,:3]*1000
        q=Rotation.from_quat(p[:,ix,3:])
        if end:
            ziel=names.index(end+suffix)
            y=einheit(self.rest[ix]-self.rest[ziel])
            l=einheit(np.cross(y,[0.,0.,1.]))
            z=np.cross(l,y)
            q=q*Rotation.from_matrix(np.column_stack([l,y,z]))
        if j==1:
            d=tor.inv().apply(einheit(p[:,ziel,:3]-p[:,ix,:3]))
            winkel=np.arccos((-d[:,1]).clip(-1,1))
            heben=maske(.16,1.97,winkel)
            kippen=np.maximum(winkel-np.deg2rad(24)*(1-.4*abs(d[:,2])),0.)
            axis=einheit(np.cross([0.,-1.,0.],d))
            q=tor*Rotation.from_rotvec(kippen[:,None]*axis)
            x+=tor.apply(np.column_stack([s*(4+17*heben),6+18*heben,-2+0*heben]))
            if aufsatz:
                w=maske(.43,1.97,winkel);hoch=maske(1.95,2.50,winkel)
                x+=q.apply(np.column_stack([(65+59*w+6*hoch)*s,35-68*w-33*hoch,-6+0*w]))
                q=q*Rotation.from_euler('z',-(79*w+8*hoch)*s,degrees=True)
                x-=q.apply([s*65,35,-6])
        if j==8:
            # Quasi-static hinge angle. Runtime uses a damped return.
            side='_r' if s>0 else '_l'
            d=q.inv().apply(einheit(p[:,names.index('calf'+side),:3]-p[:,names.index('thigh'+side),:3]))
            hand=q.inv().apply(p[:,names.index('hand'+side),:3]*1000-x)
            arm=maske(-6,-89,hand[:,2])*maske(170,70,hand[:,1])*maske(339,249,abs(hand[:,0]))
            twist=np.maximum(arm*(6+8*self.id),(14+4*self.id)*maske(.05,.70,d[:,1]))
            angle=np.maximum(0,-d[:,2]*32)+4*np.maximum(0,d[:,0]*s-.12)+4.7*np.maximum(0,d[:,2]-.13)
            x+=q.apply([s*129,76,-130])
            q=q*Rotation.from_euler('x',angle,degrees=True)
            x-=q.apply([s*129,76,-130])
            q=q*Rotation.from_euler('y',s*twist,degrees=True)
        return x,q
    def bild(self,fam,key,t,ansicht,proj=0,stufe=0,bild=0):
        p=self.clip(key)[t:t+1]
        brust=self.names.index('spine_03')
        basis=Rotation.from_quat(p[:,brust,3:]).inv()
        rot=Rotation.from_euler('yx',[ansicht,proj],degrees=True)*basis
        center=p[:,brust,:3]*1000
        if bild==0:w,h,scale,shift=950,690,1.08,-133
        elif bild==1:w,h,scale,shift=850,1250,.69,406
        else:w,h,scale,shift=760,1010,1.26,1010
        bild=np.full((h,w,3),[27.,25.,28.])
        tief=np.full((h,w),-10000.)
        for j in range(9):
            for s in ([1] if j in [0,6,7] else [1,-1]):
                v,c,t=parts[self.id,fam,stufe,j]
                x,q=self.rahmen(p,j,s)
                v=(rot*q).apply(v*[s,1,1])+rot.apply(x-center)
                v[:,1]+=shift
                v=v*[scale,-scale,1]+[w/2,h/2,0]
                normal=einheit(np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]))
                normal*=np.where(normal[:,2:3]<0,-1.,1.)
                diff=np.maximum(0,(normal@einheit(np.array([.47,-.74,.56]))))
                spec=np.maximum(0,(normal@einheit(np.array([.47,-.74,1.43]))))**29.
                edge=(1.-normal[:,2])**3.
                col=np.mean(c[t],axis=1)
                light=np.max(col,axis=1)
                emission=(light>.99)*(np.min(col,axis=1)<.45)
                col=np.clip(col*(.53+.47*diff+.5*edge+.7*emission)[:,None]+.59*spec[:,None],0,1)
                zeichne(v,t,col*255,bild,tief)
        return bild.astype(np.uint8)
@njit
def zeichne(v,t,col,bild,tief):
    h,w=tief.shape
    for index in range(len(t)):
        p,q,r=t[index]
        x,y,z=v[p]
        xb,yb,zb=v[q]
        xc,yc,zc=v[r]
        det=(yb-yc)*(x-xc)+(xc-xb)*(y-yc)
        if abs(det)<.00001:continue
        for j in range(max(0,math.ceil(min(y,yb,yc))),min(h,math.ceil(max(y,yb,yc)))):
            for i in range(max(0,math.ceil(min(x,xb,xc))),min(w,math.ceil(max(x,xb,xc)))):
                a=((yb-yc)*(i-xc)+(xc-xb)*(j-yc))/det
                b=((yc-y)*(i-xc)+(x-xc)*(j-yc))/det
                c=1-a-b
                if min(a,b,c)<0:continue
                dist=z*a+zb*b+zc*c
                if dist<=tief[j,i]:continue
                tief[j,i]=dist
                bild[j,i,:]=col[index]
if __name__=='__main__':
    read()
    p=Probe(int(sys.argv[1]) if len(sys.argv)>1 else 1)
    for k in range(3):
        v=np.vstack([np.hstack([p.bild(k,'stab',0,u,a) for u in (180,0)]) for a in [0,19]])
        Image.fromarray(v).save(out/f'Ansicht{k}.png')
    v=np.hstack([p.bild(k,'stab',0,15,4,0,1) for k in range(3)])
    Image.fromarray(v).save(out/'Ganz.png')
