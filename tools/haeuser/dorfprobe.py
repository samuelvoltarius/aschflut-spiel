"""Prüft den Satz Dorfgerät: HDRP-Netze (.netz.bytes), Netze für das heutige Spiel (heute/*.bytes), Karten. python -X utf8 dorfprobe.py"""
import struct,json,glob,os,sys,numpy as np
from PIL import Image
Image.MAX_IMAGE_PIXELS=None
Z=os.environ.get('DORFZIEL','D:/Aschflut/Unity-hdrp/Modelle/dorfgeraet')+'/';S=set(json.load(open(Z+'stoffe.json',encoding='utf-8')));schlecht=0
def kopf(p):b=open(p,'rb').read();n=struct.unpack('<i',b[:4])[0];return b,json.loads(b[4:4+n]),4+n
def pruefe(a,i,uv,name):
    w=[]
    if not np.isfinite(a).all():w.append('keine Zahl')
    if i.min()<0 or i.max()>=len(a):return w+['Zeiger außerhalb']
    l=np.linalg.norm(a[:,3:6],axis=1);k=(abs(l-1)>.02).sum();P=a[i][:,:,:3];g=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);m=np.linalg.norm(g,axis=1);u=((g*a[i][:,:,3:6].mean(1)).sum(1)[m>1e-7]>0).mean()
    if k:w.append(f'{k} Normalen')
    if u<.96:w.append(f'Umlauf {u:.3f}')
    if uv.min()<-.001 or uv.max()>1.001:w.append(f'UV {uv.min():.3f} bis {uv.max():.3f}')
    return w
for p in sorted(glob.glob(Z+'Teile/*.netz.bytes')):
    b,h,o=kopf(p);w=[]
    for t in h['teile']:
        a=np.frombuffer(b,np.float32,t['ecken']*12,o+t['versatz']).reshape(-1,12);i=np.frombuffer(b,np.int32,t['dreiecke']*3,o+t['versatz']+t['ecken']*48).reshape(-1,3)
        w+=pruefe(a,i,a[:,10:12],t['stoff']);w+=[] if t['stoff'] in S else ['Stoff '+t['stoff']]
    schlecht+=bool(w);print('HDRP ',os.path.basename(p),len(h['teile']),'Stoff',sum(t['dreiecke'] for t in h['teile']),w or 'gut')
for p in sorted(glob.glob(Z+'heute/*.bytes')):
    b,h,o=kopf(p);w=[];za=[];ende=0
    for st in h['stufen']:
        n=0
        for t in st['teile']:
            a=np.frombuffer(b,np.float32,t['ecken']*15,o+t['versatz']).reshape(-1,15);i=np.frombuffer(b,np.int32,t['dreiecke']*3,o+t['versatz']+t['ecken']*60).reshape(-1,3);ende=max(ende,o+t['versatz']+t['ecken']*60+t['dreiecke']*12);n+=len(i)
            w+=pruefe(a,i,a[:,10:12],'');lo,hi=np.array(h['min'])-.02,np.array(h['max'])+.02
            if (a[:,:3]<lo).any() or (a[:,:3]>hi).any():w.append('außerhalb der Maße')
        za.append(n)
    if ende!=len(b):w.append(f'Länge {len(b)} statt {ende}')
    schlecht+=bool(w);print('HEUTE',os.path.basename(p),h['texturen'],za,w or 'gut')
for p in sorted(glob.glob(Z+'Texturen/*.*g')+glob.glob(Z+'heute/*.png')):b=Image.open(p);print('KARTE',os.path.basename(p),b.size,b.mode)
print('PRUEF schlecht',schlecht)
