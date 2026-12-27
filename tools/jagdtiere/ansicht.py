"""Neutrale, unabhängige Formprüfung aus Quellgeometrie. Kein Spielrenderer."""
from form import *
from PIL import Image,ImageDraw
import argparse

def bild(netz,winkel,hoch,w=640,h=720,grau=False,hell=1.):
    p,n,f,t,u,g,i=netz
    winkel=radians(winkel);hoch=radians(hoch)
    blick=v(sin(winkel)*cos(hoch),sin(hoch),-cos(winkel)*cos(hoch))
    rechts=unit(np.cross(blick,Y));oben=np.cross(rechts,blick)
    ort=p@np.stack([rechts,-oben,blick]).T
    rand=np.ptp(ort[:,:2],axis=0)
    ort[:,:2]=(ort[:,:2]-ort[:,:2].max(0)+rand*.5)*min((w-32)/rand[0],(h-34)/rand[1])+v(w,h)/2
    z=np.full((h,w),-100.)
    anteil=np.empty((h,w,3));zbild(z,ort,i,anteil,True)
    y,x=np.nonzero(z>-90)
    t0,b,c=anteil[y,x].T
    vert=i[t0.astype(int)]
    def raster(data):return (data[vert]*np.stack([1-b-c,b,c],axis=1)[:,:,None]).sum(1)
    nn=unit(raster(n));farbe=raster(f).clip(0,255)/255.;base=farbe[:,:3]**2.1
    art,metal,rau,ao=raster(u).T
    if grau:
        base[:]=.37;farbe[:,3]=0.;metal[:]=.16;rau[:]=.55
    def sat(a):return np.clip(a,0,1)
    nv=sat(nn@blick)[:,None]
    warm=unit(v(-.66,.86,-.67));kalt=unit(v(.61,.41,.69))
    key=sat(nn@warm);rand=sat(nn@kalt)
    ton=base*(.24+.17*nn[:,1,None]+1.16*key[:,None]*v(1,.83,.68)+rand[:,None]*v(.67,.84,1.31))
    for L,licht in ((warm,v(1,.83,.65)),(kalt,v(.73,.85,1.12))):
        H=unit(blick+L)
        ton+=((sat(nn@H)**(8.+86*(1.-rau)))[:,None])*licht*(.045+metal[:,None]*base*1.41)
    ton+=(1-nv)**3*(.07*base+.129*v(.69,.75,.91))
    ton*=ao[:,None]
    ton+=farbe[:,3,None]*base*1.89
    ton=ton*hell
    ton=(ton*(2.51*ton+.03))/(ton*(2.43*ton+.59)+.14)
    out=np.tile(np.linspace([45,49,60],[101,106,108],h)[:,None],(1,w,1)).astype(np.uint8)
    out[y,x]=(sat(ton)**(1/2.2)*255).astype('u1')
    return Image.fromarray(out)
def pruefe(m,titel,grau=False,art=BOSS,kaputt=False,detail=False,winkel=(0,43,90)):
    n=m.auswahl(art,kaputt)
    w,h=(960,1056) if detail else (532,602)
    o=Image.new("RGB",(len(winkel)*w,h))
    for j,w1 in enumerate(winkel):
        o.paste(bild(n,w1,5 if j==0 else 12,w,h,grau),(j*w,0))
    o.save(HERE/(titel+'.png'))
if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('tier',choices=['hirsch','panzer','vogel'])
    p.add_argument('--grau',action='store_true');p.add_argument('--detail',action='store_true')
    p.add_argument('--schnell',action='store_true');p.add_argument('--bruch',action='store_true')
    p.add_argument('--schreibe',action='store_true');p.add_argument('--rolle',type=int,default=BOSS)
    p.add_argument('--winkel',nargs='+',type=float,default=[0,43,90])
    a=p.parse_args()
    module=__import__(a.tier);m=getattr(module,a.tier)().formen(not a.schnell)
    if a.schreibe:
        assert not a.schnell
        m.schreibe(getattr(module,a.tier)(True).formen())
    pruefe(m,a.tier+('_grau' if a.grau else '')+('_bruch' if a.bruch else '')+str(a.rolle),
          a.grau,a.rolle,a.bruch,a.detail,a.winkel)

