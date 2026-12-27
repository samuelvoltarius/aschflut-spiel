"""Laufwege in den Ortshäusern: Tür bis Hausmitte, dann quer zu den Plätzen (Server/karte.py innen). python -X utf8 wegprobe.py [NAMEN]
Meldet jeden Kollisionskörper, der einer Figur mit 0,25 m Halbmesser im Weg steht. Zahlen in Spielachsen, Ursprung Hausmitte."""
import json,math,os,sys,glob
A=os.environ.get('HAEUSER_ARBEIT','D:/Aschflut/Pruefung/haeuser-arbeit');R=.25
namen=sys.argv[1:] or sorted(os.path.basename(p)[5:-5] for p in glob.glob(A+'/haus-ort_*.json'));schlecht=0
for n in namen:
    K=[k for k in json.load(open(f'{A}/haus-{n}.json',encoding='utf-8'))['koll'] if 'mass' in k];treffer={}
    weg=[(0,-2.6+i*.05) for i in range(53)]+[(s*i*.05,0) for s in(-1,1) for i in range(29)]
    for x,z in weg:
        for i,k in enumerate(K):
            m,g=k['mitte'],k['mass']
            if k.get('neigung') or m[2]-g[2]/2>1.75 or m[2]+g[2]/2<.12:continue # über dem Kopf oder Boden
            a=math.radians(k['dreh']);dx,dy=x-m[0],z-m[1];u=abs(dx*math.cos(a)+dy*math.sin(a))-g[0]/2;v=abs(-dx*math.sin(a)+dy*math.cos(a))-g[1]/2;d=math.hypot(max(u,0),max(v,0))+min(max(u,v),0)
            if d<R and d<treffer.get(i,(9,))[0]:treffer[i]=(round(d,3),(round(x,2),round(z,2)),[round(q,2) for q in m],[round(q,2) for q in g])
    print(n,'frei' if not treffer else 'VERSTELLT',*[f'\n   Abstand {t[0]} bei {t[1]}: Körper Mitte {t[2]} Maß {t[3]}' for t in treffer.values()]);schlecht+=bool(treffer)
sys.exit(bool(schlecht))
