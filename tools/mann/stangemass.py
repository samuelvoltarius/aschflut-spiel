# STANGE=stab|speer python stangemass.py AUSFUHR x WAFFE.bytes [KEYS.json]   Eindringen in den Leib und fehlende Reichweite je Bewegung
import sys,json;from hammer import *
T=json.load(open(sys.argv[4])) if len(sys.argv)>4 else SCHLAG
for n,(f,e,K) in T.items():
    z=[]
    for u in np.linspace(0,2,41):
        if n=='speerwurf' and 1<u<1.8:continue # Speer fliegt
        F,H,B,fe,fa,*_=pose(K,u,n);z.append((round(u,2),round(100*float(eindringen(F,H,B)[0]),1),round(100*float(fa[0][0]),1),round(100*float(fa[1][0]),1)))
    print(n,'| Leib',[(a,b) for a,b,*_ in z if b>.3],'| rechts',[(a,c) for a,b,c,d in z if c>.5],'| links',[(a,d) for a,b,c,d in z if d>.5],flush=True)
