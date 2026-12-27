# python schlagfrei.py AUSFUHR ZIEL.json HAMMER.bytes   Entwurf aus hammer.py, Zwischenbilder dazu, Hammer aus dem Körper geschoben
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));from hammer import *
ZW={'schlag1':(.72,.84),'schlag2':(.72,.86),'schlag3':(.62,.9),'hammerfall':(.46,.9),'verstauen':()}
if STANGE:ZW={n:() for n in('schoepfen1','schoepfen2','unterstroemung','wassermantel','springflut','speerstoss1','speerstoss2')}
T={}
for n,(f,e,K) in SCHLAG.items():
    K=[[float(x) for x in z] for z in K]
    for u in ZW.get(n,()):K.append([u]+[float(x) for x in kurve(K,u)]);K.sort(key=lambda z:z[0])
    if n in ZW:K=[[float(x) for x in z] for z in bessern(K,n,(1,1.12,2) if n=='hammerfall' else (1,2) if n=='verstauen' else (0,2))]
    T[n]=[f,e,K]
json.dump(T,open(sys.argv[2],'w'))
