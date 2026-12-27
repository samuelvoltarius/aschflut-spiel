# python hammertafel.py AUSFUHR SCHLUESSEL.json HAMMER.bytes   schreibt Atelier/Hammerkampf.Tafel.cs
import sys,json,os
_a=sys.argv;q=_a[2];sys.argv=[_a[0],_a[1],q,_a[3]]
from hammer import *
T=json.load(open(q)) if os.path.exists(q) else {n:[f,e,[[float(x) for x in z] for z in K]] for n,(f,e,K) in SCHLAG.items()} # ohne Datei: Entwurf aus hammer.py
sch={}
for n,(f,e,K) in T.items():
    t=0;a=0
    for u in np.linspace(0,2,121):
        F,H,B,fe,fa,*_=pose(K,u,n);t=max(t,eindringen(F,H,B)[0]);a=max(a,*[x[0] for x in fa])
    print(n,'eindringen cm',round(t*100,2),'Arm fehlt cm',round(a*100,2))
F,A,o=grund(100);P=F.p;L=lambda a,b:np.linalg.norm(P[I[a]]-P[I[b]]);bl=L('thigh_r','calf_r')+L('calf_r','foot_r')
z=['namespace Aschflut {','// Erzeugt mit tools/mann/hammertafel.py. Nicht von Hand ändern.','public sealed partial class Hammerkampf {',f' const float BeckenHoch={P[I["pelvis"]][1]:.4f}f,Beinlaenge={bl:.4f}f;',' static float[] Tafel(string art)=>art switch{']
for n in T:z.append(f'  "{n}"=>_{n},')
z+=['  _=>_schlag1};',' // Nebenbahn: u | rechte Hand gleitet am Stiel | linke Hand am Hammer 1..0 | linke Hand xyz | Achse der Glocke xyz',' static float[] Neben(string art)=>art switch{']+[f'  "{n}"=>n_{n},' for n in NEBEN]+['  _=>null};']+[f' static readonly float[] n_{n}={{'+','.join(f'{float(x):.3f}f' for y in v for x in y)+'};' for n,v in NEBEN.items()]
json.dump(T,open(q[:-5].replace('-fertig','')+'-fertig.json','w'))
for n,(f,e,K) in T.items():z.append(f' static readonly float[] _{n}={{');z+=['  '+','.join(f'{x:.3f}'.rstrip('0').rstrip('.').replace('-0.','-.').replace('0.','.',1)  +'f' if x else '0' for x in k_)+',' for k_ in K];z.append(' };')
z+=['}','}','']
s='\n'.join(z)
import re
s=re.sub(r'(?<![\d.])-?0f','0',s).replace('-f','0');open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Atelier/Hammerkampf.Tafel.cs'),'w',encoding='utf8').write(s)
