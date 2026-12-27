"""Sichere lokale Renderer-Grenzen aus allen Gelenkhüllen einer Probe."""
from pruefung import *

def pruefe(art):
    d=Daten(art)
    # Bei der linearen Mischung liegt der verformte Punkt zwischen den beiden
    # Einzeltransformationen. Ihre Hüllen genügen zur konservativen Abschätzung.
    index=[]
    for i in range(len(d.namen)):
        teile=[]
        for p,_,_,_,_,g,_ in d.netze.values():
            maske=((g[:,0]==i)&(g[:,2]<1))|((g[:,1]==i)&(g[:,2]>0))
            if np.any(maske):teile.append(p[maske])
        if not teile:continue
        pos=np.vstack(teile)-d.bind[i]
        hull=ConvexHull(pos)
        index.append((i,pos[hull.vertices]))
    typ=[(3*art+j,60,False,False,0) for j in range(3)]
    typ.extend((9+art,60,False,False,j) for j in range(5))
    typ.extend((3*art+j if j<3 else 9+art,60,True,False,0) for j in range(4))
    typ.append((3*art+2,60,False,True,0))
    mini=np.full(3,np.inf);maxi=-mini
    for args in typ:
        lauf=Lauf(d,*args)
        for i,p in index:
            pos=lauf.p[:,i,None]+p@lauf.dreh[:,i].transpose(0,2,1)
            mini=np.minimum(mini,pos.min((0,1)))
            maxi=np.maximum(maxi,pos.max((0,1)))
    print(art,'Min',mini.round(3),'Max',maxi.round(3),'Mitte',((maxi+mini)*.5).round(3),'Spanne',(maxi-mini).round(3))
if __name__=='__main__':
    for typ in range(3):pruefe(typ)
