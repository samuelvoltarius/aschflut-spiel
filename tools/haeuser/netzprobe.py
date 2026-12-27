"""Prüft alle .netz.bytes auf Format, Stoffe, Normalen und Umlauf. python netzprobe.py [--flicken] ersetzt Normalen der Länge null durch die Flächennormale."""
import struct,json,glob,os,sys,numpy as np
Z='D:/Aschflut/Unity-hdrp/Modelle/haeuser/';S=set(json.load(open(Z+'stoffe.json',encoding='utf-8')));schlecht=0
for p in sorted(glob.glob(Z+'Haeuser/**/*.netz.bytes',recursive=True)):
    b=bytearray(open(p,'rb').read());n=struct.unpack('<i',b[:4])[0];h=json.loads(bytes(b[4:4+n]));o=4+n;w=[];ges=0
    for t in h['teile']:
        a=np.frombuffer(b,np.float32,t['ecken']*12,o+t['versatz']).reshape(-1,12);i=np.frombuffer(b,np.int32,t['dreiecke']*3,o+t['versatz']+t['ecken']*48).reshape(-1,3);ges+=len(i);l=np.linalg.norm(a[:,3:6],axis=1);k=np.nonzero(abs(l-1)>.01)[0]
        P=a[i][:,:,:3];g=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);m=np.linalg.norm(g,axis=1)
        if len(k) and '--flicken' in sys.argv:
            for e in k:
                d=g[(i==e).any(1)].sum(0);q=np.linalg.norm(d);a[e,3:6]=d/q if q>1e-9 else (0,1,0)
        elif len(k):w.append(f"{t['stoff']}: {len(k)} Normalen, Länge {l[k].min():.2f}")
        u=((g*a[i][:,:,3:6].mean(1)).sum(1)[m>1e-6]>0).mean()
        if u<.96:w.append(f"{t['stoff']}: Umlauf {u:.3f}")
        if t['stoff'] not in S or not np.isfinite(a).all() or i.max()>=len(a):w.append(t['stoff']+': Daten')
    if p.endswith('-fern.netz.bytes') and ges>2000:w.append('zu groß')
    if '--flicken' in sys.argv:open(p,'wb').write(b)
    schlecht+=bool(w)
    if w:print(os.path.basename(p),w)
print('NETZE schlecht',schlecht)
