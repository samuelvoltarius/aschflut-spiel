"""Compare outer armour against raw unposed bind-space samples and action clips."""
from Sichtprobe import *
def harnisch(p,taille=False):
    pts=np.fromfile(k/f'Teint{p.id}.bin',np.float32).reshape(-1,8)[:,:3]
    skin=(pts-p.rest[p.names.index('spine_02' if taille else 'spine_03')])*1000
    v,c,t=parts[p.id,0,0,6 if taille else 0]
    low,high=(-48,74) if taille else (7,188)
    for s in (-1,1):
        # A rectangular sample of the covered area excludes the open
        # neckline and arm holes, which intentionally have no armour.
        inside=(np.abs(skin[:,0])<120)&(skin[:,1]>low)&(skin[:,1]<high)&((skin[:,2]-30)*s>0)
        x,y,z=skin[inside].T
        bild=np.zeros((800,800,3));depth=np.full((800,800),-10000.)
        zeichne(v*[2,2,s]+[400,200,0],t,c[t[:,0]],bild,depth)
        d=depth[(y*2+200).round().astype(int),(x*2+400).round().astype(int)]
        margin=d-z*s
        e=(d>-9999)&(margin<1)
        assert not e.any(),(p.id,'waist' if taille else 'chest',s,e.sum(),margin[e].min())
        print(p.id,'waist' if taille else 'chest',s,'sample margin',round(margin[d>-9999].min(),2))
def serie(p):
    for j in [2,3,4]:
        if j==2:cloud=np.fromfile(k/f'Teint{p.id}.bin',np.float32).reshape(-1,8)[:,:3]
        else:cloud=np.fromfile(k/f'Beinlicht{p.id}.bin',np.float32).reshape(-1,5)[:,:3]
        cloud=cloud[cloud[:,0]>.06]
        v,c,t=parts[p.id,0,0,j]
        w=p.clip('ruhe')[:1].copy()
        w[:,:,:3]=p.rest;w[:,:,3:]=[0.,0.,0.,1.]
        off,q=p.rahmen(w,j,1)
        skin=q.inv().apply(cloud*1000-off)
        x,y,z=skin.T
        for s in [-1,1]:
            if j<4:
                x,y,z=skin.T
                center=np.array([200,550,0])
                pro=[2,1.0,s]
                use=(abs(x)<65)&(abs(z)<99)&(y<-80)&(y>(-201 if j==2 else -473))
            else:
                x,y,z=skin[:,[0,2,1]].T
                center=np.array([200,200,0])
                pro=[2,2,s]
                use=(abs(x)<70)&(y>59)&(y<181)&(z<-17)
                if s<0:continue
            depth=np.full((700,500),-10000.)
            bk=np.zeros((700,500,3))
            zeichne((v if j<4 else v[:,[0,2,1]])*pro+center,t,c[t[:,0]],bk,depth)
            z=z[use];x=x[use];y=y[use]
            d=depth[(y*pro[1]+center[1]).round().astype(int),(x*2+200).round().astype(int)]
            margin=d-z*s
            e=(d>-9999)&(margin<1.)
            assert not e.any(),(p.id,j,s,e.sum(),margin[e].min())
            print(p.id,j,s,'sample margin',round(margin[d>-9999].min(),2))
if __name__=='__main__':
    read()
    for i in range(3):
        p=Probe(i)
        harnisch(p);harnisch(p,True);serie(p)
