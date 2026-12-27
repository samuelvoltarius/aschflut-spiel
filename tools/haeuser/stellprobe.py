"""Sucht Kleinteile und Möbel, die ineinander oder in Bauteilen stecken (Kollisionskörper aus teile.json). python stellprobe.py"""
import json,math,itertools
Z=r'D:/Aschflut/Unity-hdrp/Modelle/haeuser/teile.json'
J=json.load(open(Z,encoding='utf-8'));T={e['name']:(e,g) for g in('teile','moebel','kleinteile') for e in J[g]}
def boxen(t):
    e,g=T[t['teil']];a=math.radians(t['dreh_y']);c,s=math.cos(a),math.sin(a);r=[]
    for k in e['kollision']:
        if k['art']=='rampe':continue
        x,y,z=k['mitte'];w=a+math.radians(k.get('dreh_y',0));r.append((t['ort'][0]+c*x+s*z,t['ort'][1]+y,t['ort'][2]-s*x+c*z,w,[m/2 for m in k['mass']]))
    return r
def tiefe(p,q):
    h=min(p[1]+p[4][1],q[1]+q[4][1])-max(p[1]-p[4][1],q[1]-q[4][1]);m=h
    for w in(p[3],p[3]+math.pi/2,q[3],q[3]+math.pi/2):
        ax,az=math.cos(w),-math.sin(w);f=lambda b:sum(b[4][i]*abs(v) for i,v in((0,math.cos(b[3])*ax-math.sin(b[3])*az),(2,math.sin(b[3])*ax+math.cos(b[3])*az)));m=min(m,f(p)+f(q)-abs((p[0]-q[0])*ax+(p[2]-q[2])*az))
    return m
for h in J['haeuser']:
    L=[(t,T[t['teil']][1],boxen(t)) for t in h['bauplan']];aus=[]
    for (a,ga,A),(b,gb,B) in itertools.combinations(L,2):
        if ga==gb=='teile':continue
        d=max([tiefe(p,q) for p in A for q in B],default=0)
        if d>.04:aus.append((round(d,2),a['teil'],a['ort'],b['teil'],b['ort']))
    print('STELL',h['name'],len(aus));[print('   ',*x) for x in sorted(aus,key=lambda x:-x[0])]
