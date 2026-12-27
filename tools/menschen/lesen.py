# Liest die Ausfuhr aus Austausch-menschen (mensch.txt, netz-NN.bin, bilder.bin).
import numpy as np, struct, os, sys
class L:
    def __init__(s,b): s.b=b; s.p=0
    def i(s): v=struct.unpack_from('<i',s.b,s.p)[0]; s.p+=4; return v
    def t(s): v=s.b[s.p]; s.p+=1; return v!=0
    def a(s,typ,n): v=np.frombuffer(s.b,typ,n,s.p); s.p+=v.nbytes; return v
    def s7(s):
        n=k=0
        while 1:
            c=s.b[s.p]; s.p+=1; n|=(c&127)<<k; k+=7
            if c<128: break
        v=s.b[s.p:s.p+n].decode(); s.p+=n; return v
BW=np.dtype([('i','<i2',4),('w','<f4',4)])
def netz(pfad):
    l=L(open(pfad,'rb').read()); assert l.i()==0x31534e4d
    n=l.i(); d={'p':l.a('<f4',n*3).reshape(n,3)}
    if l.t(): d['n']=l.a('<f4',n*3).reshape(n,3)
    for k in range(4):
        if l.t(): d['uv%d'%k]=l.a('<f4',n*4).reshape(n,4)
    if l.t(): d['farbe']=l.a('<f4',n*4).reshape(n,4)
    if l.t():
        w=l.a(BW,n); d['gi']=w['i']; d['gw']=w['w']; m=l.i(); d['bind']=l.a('<f4',m*12).reshape(m,3,4)
    d['tri']=[l.a('<i4',l.i()).reshape(-1,3) for _ in range(l.i())]
    d['form']={}
    for _ in range(l.i()):
        nm=l.s7(); z=l.i(); x=l.a(np.dtype([('k','<i4'),('p','<f4',3),('n','<f4',3)]),z); d['form'][nm]=x
    return d
def kopf(ordner):
    g=[];t=[]
    for r in open(os.path.join(ordner,'mensch.txt'),encoding='utf-8'):
        r=r.rstrip('\n')
        if r.startswith('gelenk '): g.append(r[r.index(' ',7)+1:])
        elif r.startswith('teil '): f=r.split(' | '); t.append(dict(haut=f[1]=='haut',folge=f[2]=='folge',name=f[3],netz=f[4],punkte=int(f[-1]),stoff=[],roh=r))
        elif r.startswith('knochen '): z=r.split(); t[int(z[1])]['kn']=[int(x) for x in z[2:]]
        elif r.startswith('stoff '): z=r.split(' '); t[int(z[1])]['stoff'].append(r.split(' | ')[1])
        elif r.startswith('takt '): takt=float(r.split()[1])
        elif r.startswith('bilder '): nb=int(r.split()[1])
    return g,t,takt,nb
def nummer(t,name): return next(i for i,x in enumerate(t) if x['name'].startswith(name))
if __name__=='__main__':
    o=sys.argv[1]; g,t,takt,nb=kopf(o); print(len(g),'Gelenke',takt,nb)
    for i,x in enumerate(t):
        d=netz(os.path.join(o,'netz-%02d.bin'%i))
        print(i,x['name'],x['netz'],'haut' if x['haut'] else 'fest','folge' if x['folge'] else '',len(d['p']),[len(q) for q in d['tri']],x['stoff'],list(d['form']),'uv',[k for k in d if k[:2]=='uv'],d['p'].min(0).round(3),d['p'].max(0).round(3))
