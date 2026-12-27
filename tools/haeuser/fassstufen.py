"""Fernstufen der zwei Hafenfässer (O164), aus Dauben, Reifen und Deckel neu aufgebaut; hängt sie an Resources/Weltstufen/Welt1.bytes an (weltstufen.py zuerst).
python -X utf8 fassstufen.py ORDNER_SPIELRAUM"""
import sys,os,json,struct,numpy as np
D=np.dtype([('p','<f4',3),('n','<f4',3),('c','u1',4),('u','<f4',2)])
def teilnr(f,ecke):
    """Nummer des zusammenhängenden Teils je Dreieck; ecke: gemeinsame Nummer je Punkt."""
    t=ecke[f];l=np.arange(t.max()+1)
    while True:
        m=l[t].min(1);q=l.copy();np.minimum.at(q,t.reshape(-1),m.repeat(3));q=q[q]
        if (q==l).all():return np.unique(l[t[:,0]],return_inverse=True)[1].reshape(-1)
        l=q
def fass(v,f,stufe):
    """Dauben und Reifen sind einzelne Teile und zerfallen beim Vereinfachen. Hier wird jede Daube ein Streifen, jeder Reifen ein Band, vom Deckel bleibt die Oberseite."""
    kl=lambda *s:np.unique(np.round(np.concatenate(s,1),4),axis=0,return_inverse=True)[1].reshape(-1)
    g=teilnr(f,kl(v['p']));sinn=np.sign(np.median((np.cross(v['p'][f[:,1]]-v['p'][f[:,0]],v['p'][f[:,2]]-v['p'][f[:,0]])*v['n'][f[:,0]]).sum(1)));V=[];I=[];n=0
    def dazu(w,q):
        nonlocal n;s=(np.cross(w['p'][q[:,1]]-w['p'][q[:,0]],w['p'][q[:,2]]-w['p'][q[:,0]])*w['n'][q].mean(1)).sum(1)*sinn<0;q=q.copy();q[s]=q[s][:,::-1];V.append(w);I.append(q+n);n+=len(w)
    def gitter(a,b):return np.array([[i*b+j,i*b+j+1,i*b+b+j+1,i*b+j,i*b+b+j+1,i*b+b+j] for i in range(a-1) for j in range(b-1)]).reshape(-1,3)
    hr=[];hy=[] # Außenlinie der Dauben über die Höhe
    for k in range(g.max()+1):
        p=v['p'][np.unique(f[g==k])]
        if np.ptp(p[:,1])>.8:
            r=np.hypot(p[:,0],p[:,2])
            for h in np.arange(.0,.875,.03):
                q=np.abs(p[:,1]-h)<.02
                if q.any() and r[q].max()>.3:hy.append(h);hr.append(r[q].max())
    hy=np.array(hy);hr=np.array(hr);ly=np.unique(hy);lr=np.array([np.median(hr[hy==h]) for h in ly])
    for k in range(g.max()+1):
        t=f[g==k];p=v['p'][t].reshape(-1,3);y0,y1=p[:,1].min(),p[:,1].max();r=np.hypot(p[:,0],p[:,2]);no=v['n'][t].mean(1);mi=v['p'][t].mean(1);aus_=(no[:,0]*mi[:,0]+no[:,2]*mi[:,2])/np.maximum(np.hypot(mi[:,0],mi[:,2]),1e-6)>.7
        if y1-y0>.8:                                    # Daube: Außenseite, oben offen verdeckt der Deckel
            i=np.unique(t[aus_]);q=v[i];m=np.arctan2(p[:,2].mean(),p[:,0].mean());a=(np.arctan2(q['p'][:,2],q['p'][:,0])-m+np.pi)%(2*np.pi)-np.pi;K=(25,17,9)[stufe];yo=np.argsort(q['p'][:,1]);yr=np.hypot(q['p'][yo,0],q['p'][yo,2]);w=np.zeros(2*K,D)
            for z in range(K):
                h=y0+(y1-y0)*z/(K-1)
                for s in(0,1):
                    c=np.argmin(np.abs(q['p'][:,1]-h)*4+(a-a.min() if s==0 else a.max()-a)*2);w[2*z+s]=q[c];x=np.interp(h,q['p'][yo,1],yr);u=m+(a.min()-.012 if s==0 else a.max()+.012);w[2*z+s]['p']=(x*np.cos(u),h,x*np.sin(u)) # etwas breiter, damit keine Fugen offen stehen
            dazu(w,gitter(K,2))
        elif y1-y0<.06 and np.ptp(p[:,0])>.6 and r.min()>.29:      # Reifen: äußeres Band
            if stufe==0:q=np.unique(t);dazu(v[q],np.searchsorted(q,t));continue # nah unverändert: Glanz und Kanten sitzen auf der Wölbung
            ta=t[aus_];insel=teilnr(ta,kl(v['p'],v['u']));am=np.arctan2(*v['p'][ta].mean(1)[:,[2,0]].T);M=(0,24,20)[stufe]
            # Querschnitt wie beim vollen Reifen: Anteil der Höhe, Vorstand vor den Dauben, Neigung der Normale
            quer=((0,.002,-.7),(.28,.011,-.3),(.72,.011,.3),(1,.002,.7)) if stufe==1 else ((0,.002,-.7),(.5,.012,0),(1,.002,.7));G=len(quer);w=np.zeros(2*G*M,D)
            for j in range(M):
                d=np.abs((am-(j+.5)*2*np.pi/M+np.pi)%(2*np.pi)-np.pi);nah=v[np.unique(ta[(d<=np.pi/M+.01)&(insel==insel[d.argmin()])])] # nicht über die Bildnaht hinweg
                b=np.arctan2(nah['p'][:,2],nah['p'][:,0]);u0,u1=nah['p'][:,1].min(),nah['p'][:,1].max()
                for s in range(2*G):
                    u=(j+s%2)*2*np.pi/M;an,vor,ny=quer[s//2];h=y0+(y1-y0)*an;c=np.argmin(np.abs((b-u+np.pi)%(2*np.pi)-np.pi)+np.abs(nah['p'][:,1]-(u0+(u1-u0)*an))*20);R=(np.interp(h,ly,lr)+vor)/np.cos(np.pi/M)**.5;e=(1-ny*ny)**.5
                    w[2*G*j+s]=nah[c];w[2*G*j+s]['p']=(R*np.cos(u),h,R*np.sin(u));w[2*G*j+s]['n']=(np.cos(u)*e,ny,np.sin(u)*e)
            dazu(w,(np.array([[a,a+1,a+3] if b==0 else [a,a+3,a+2] for a in range(0,2*G-2,2) for b in(0,1)])[None]+2*G*np.arange(M)[:,None,None]).reshape(-1,3))
        elif y0>.8:                                     # Deckelbretter, Leiste und Griff
            if stufe and p[:,1].max()>.9:continue
            s=t if stufe==0 else t[no[:,1]>.7];i,q=np.unique(s,return_inverse=True);dazu(v[i],q.reshape(-1,3))
    return np.concatenate(V),np.concatenate(I).astype('<i4')
if __name__=='__main__':
    A=sys.argv[1];Z=os.path.dirname(os.path.abspath(__file__))+'/../../Resources/Weltstufen/Welt1.bytes';b=open(Z,'rb').read();n=struct.unpack('<i',b[:4])[0];teile=[];alt=b[4+n:];aus=b''
    for t in json.loads(b[4:4+n])['teile']:
        if 'barrel' in t['name']:continue
        for s in t['stufen']:q=s['ecken']*36+s['dreiecke']*12;d=alt[s['versatz']:s['versatz']+q];s['versatz']=len(aus);aus+=d
        teile.append(t)
    k=json.load(open(A+'/Welt1.json',encoding='utf8'));roh=open(A+'/Welt1.bin','rb')
    for m,name in sorted({(o['mesh'],o['label']) for o in k['objects'] if (o.get('label') or '').startswith('wooden_barrels_01_barrel') and k['geos'][o['mesh']]['indices']>9000}):
        g=k['geos'][m];roh.seek(g['offset']);v=np.frombuffer(roh.read(g['count']*36),D);f=np.frombuffer(roh.read(g['indices']*4),'<i4').reshape(-1,3);L=[]
        for j in range(3):w,t=fass(v,f,j);L.append(dict(ecken=len(w),dreiecke=len(t),versatz=len(aus)));aus+=w.tobytes()+t.tobytes()
        teile.append(dict(netz=m,name=name,punkte=g['count'],stufen=L));print(name,g['indices']//3,'->',[s['dreiecke'] for s in L])
    j=json.dumps(dict(teile=teile)).encode();j+=b' '*(-len(j)%4);open(Z,'wb').write(struct.pack('<i',len(j))+j+aus);print(len(teile),'Netze',len(aus)//1000,'kB')
