# Liest eine Ausfuhr aus Austausch-menschen und stellt jedes Teil in die Haltung eines Bildes.
# python lies.py ORDNER BILD ZIEL.npz
import struct,sys,os,numpy as np
HAUT=np.dtype([('i','<i2',4),('w','<f4',4)])
class Datei:
    def __init__(s,p):s.b=open(p,'rb').read();s.o=0
    def i(s):return int(s.a(1,'<i4')[0])
    def t(s):s.o+=1;return s.b[s.o-1]
    def a(s,n,d):v=np.frombuffer(s.b,d,n,s.o);s.o+=v.nbytes;return v
    def s(s):
        n=k=0
        while True:
            c=s.t();n|=(c&127)<<k;k+=7
            if c<128:break
        s.o+=n;return s.b[s.o-n:s.o].decode('utf8')
def netz(p):
    r=Datei(p);assert r.i()==0x31534e4d;n=r.i();m=dict(n=n,p=r.a(3*n,'<f4').reshape(-1,3))
    m['nor']=r.a(3*n,'<f4').reshape(-1,3) if r.t() else None
    m['uv']=[r.a(4*n,'<f4').reshape(-1,4) if r.t() else None for _ in range(4)]
    m['farbe']=r.a(4*n,'<f4').reshape(-1,4) if r.t() else None
    m['haut']=None
    if r.t():
        w=r.a(n,HAUT);m['haut']=(w['i'].astype(int),w['w']);k=r.i();m['bind']=r.a(12*k,'<f4').reshape(k,3,4)
    m['tri']=[r.a(r.i(),'<i4').reshape(-1,3) for _ in range(r.i())]
    m['form']=[]
    for _ in range(r.i()):
        name=r.s();d=np.zeros((n,3),'f4');z=r.a(r.i(),np.dtype([('i','<i4'),('p','<f4',3),('n','<f4',3)]));d[z['i']]=z['p'];m['form'].append((name,d))
    return m
class Mensch:
    def __init__(s,ordner):
        s.ordner=ordner;t=open(ordner+'/mensch.txt',encoding='utf8').read().splitlines();s.teile=[];s.gelenk=[];s.zeilen=t
        for z in t:
            if z.startswith('bilder '):s.anzahl=int(z.split()[1])
            elif z.startswith('gelenk '):s.gelenk.append(z.split(' ',2)[2])
            elif z.startswith('teil '):f=z.split(' | ');s.teile.append(dict(name=f[3],haut=f[1]=='haut',folge=f[2]=='folge',punkte=int(f[-1]),stoff=[]))
            elif z.startswith('knochen '):q=z.split();s.teile[int(q[1])]['knochen']=[int(x) for x in q[2:]]
            elif z.startswith('stoff '):f=z.split(' | ');s.teile[int(z.split()[1])]['stoff'].append(f[1])
        s.b=np.memmap(ordner+'/bilder.bin','u1','r');s.l=len(s.b)//s.anzahl
        for i,x in enumerate(s.teile):x['netz']=netz(ordner+'/netz-%02d.bin'%i)
    def bild(s,k):
        r=Datei.__new__(Datei);r.b=s.b[k*s.l:(k+1)*s.l].tobytes();r.o=8;g=len(s.gelenk)
        G=np.tile(np.eye(4),(g,1,1));G[:,:3]=r.a(12*g,'<f4').reshape(g,3,4);form=[]
        for t in s.teile:
            r.t();form.append(r.a(len(t['netz']['form']),'<f4'))
            if t['folge']:r.o+=24+6*t['punkte'] # bewegter Stoff als Punkte, hier nicht gebraucht
        return G,form
    def matrizen(s,t,G):
        "je Punkt eine 4x4: Netzraum in Welt"
        m=t['netz']
        if m['haut'] is None:return np.broadcast_to(G[t['knochen'][0]],(m['n'],4,4))
        B=np.tile(np.eye(4),(len(m['bind']),1,1));B[:,:3]=m['bind'];K=np.stack([G[k] if k>=0 else np.eye(4) for k in t['knochen']])@B
        i,w=m['haut'];return np.einsum('nk,nkij->nij',w,K[i])
    def stelle(s,t,G,form):
        p=t['netz']['p'].astype(float).copy()
        for (n,d),w in zip(t['netz']['form'],form):p+=d*(w/100)
        M=s.matrizen(t,G);return np.einsum('nij,nj->ni',M[:,:3,:3],p)+M[:,:3,3],M
if __name__=='__main__':
    e=Mensch(sys.argv[1]);G,F=e.bild(int(sys.argv[2]));o={}
    for i,t in enumerate(e.teile):
        p,_=e.stelle(t,G,F[i]);o['p%d'%i]=p.astype('f4')
        for k,x in enumerate(t['netz']['tri']):o['t%d_%d'%(i,k)]=x
        if t['netz']['uv'][0] is not None:o['u%d'%i]=t['netz']['uv'][0][:,:2]
        print(i,t['name'],'Punkte',len(p),'Dreiecke',[len(x) for x in t['netz']['tri']],t['stoff'],p.min(0).round(2),p.max(0).round(2))
    # Gewichte der Kleidung, Punkt mal Gelenk
    for i,t in enumerate(e.teile):
        if t['netz']['haut'] is None or t['netz']['n']>30000:continue
        b,w=t['netz']['haut'];x=np.zeros((t['netz']['n'],len(e.gelenk)),'f4');k=np.array(t['knochen'])
        for j in range(4):np.add.at(x,(np.arange(len(x)),k[b[:,j]]),w[:,j])
        o['w%d'%i]=x
    o['gelenk']=G[:,:3,3];o['namen']=np.array(e.gelenk);np.savez(sys.argv[3],**o)
