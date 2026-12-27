# STANGE=stab python stangentafel.py AUSFUHR STAB.json STAB.bytes SPEER.json   schreibt Atelier/Hammerkampf.Stangen.cs
import sys,json,os,re
from hammer import *
T={**json.load(open(sys.argv[2])),**json.load(open(sys.argv[4]))}
f3=lambda x:re.sub(r'(?<![\d.])-?0f','0',f'{float(x):.3f}'.rstrip('0').rstrip('.')+'f').replace('-0.','-.').replace('0.','.',1) if abs(x)>=.0005 else '0'
z=['namespace Aschflut {','// Erzeugt mit tools/mann/stangentafel.py. Nicht von Hand ändern. Flutrufer (Schöpfstab) und Wildhüter (Speer).','public sealed partial class Hammerkampf {',' static float[] Stangen(string art)=>art switch{']
z+=[f'  "{n}"=>_{n},' for n in T]+['  _=>_schlag1};',' static float[] StangenNeben(string art)=>art switch{']+[f'  "{n}"=>n_{n},' for n in NEBEN if n in T]+['  _=>null};',' // Treffer und Ende in Sekunden, wie im Kampf',' public static (float frei,float ende) Zeiten(string art)=>art switch{']+[f'  "{n}"=>({f3(v[0])},{f3(v[1])}),' for n,v in T.items()]+['  _=>(.218f,.59f)};']
for n,v in NEBEN.items():
    if n in T:z.append(f' static readonly float[] n_{n}={{'+','.join(f3(x) for y in v for x in y)+'};')
for n,(a,b,K) in T.items():z+=[f' static readonly float[] _{n}={{']+['  '+','.join(f3(x) for x in y)+',' for y in K]+[' };']
z+=['}','}',''];open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Atelier/Hammerkampf.Stangen.cs'),'w',encoding='utf8').write('\n'.join(z))
