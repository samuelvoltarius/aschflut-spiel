"""Ferne Stufen der Hafenhäuser ohne zerdrückte Quader (O163). Blenders Decimate drückt Sockel, Eckquader, Gesimse und Rahmen in die Wand;
dahinter liegt der dunkel gebackene Abdruck, das Haus wird braun. Hier wird jeder Quader der vollen Stufe zum schlichten Kasten mit seinen eigenen Bildkoordinaten,
alles andere (Dach, Bögen, Kugeln) kommt weiter aus der bisherigen Stufe. Karten bleiben unverändert.
python -X utf8 steinkanten.py ZIEL hafenhaus-1 ...   schreibt ZIEL/hafenhaus-1/netz.bytes"""
import sys,os,numpy as np
import fernstufen as F
Q=os.path.abspath(os.path.dirname(os.path.abspath(__file__))+'/../../Resources/Dinge')
def gruppen(v,f):
    """Nummer des zusammenhängenden Teils je Dreieck, Ecken nach Lage verschmolzen."""
    _,i=np.unique(np.round(v[:,:3],4),axis=0,return_inverse=True);t=i.reshape(-1)[f];l=np.arange(t.max()+1)
    while True:
        m=l[t].min(1);q=l.copy();np.minimum.at(q,t.reshape(-1),m.repeat(3));q=q[q]
        if (q==l).all():break
        l=q
    return np.unique(l[t[:,0]],return_inverse=True)[1].reshape(-1)
def kaesten(v,f,g):
    """Je Teil die geraden Hauptflächen als Vierecke auf voller Kastengröße: Liste (Teil, Fläche m², Vorsprung, 4 Ecken)."""
    P=v[f];co=P[...,:3];n=np.cross(co[:,1]-co[:,0],co[:,2]-co[:,0]);a=np.linalg.norm(n,axis=1)/2;n/=np.maximum(2*a,1e-12)[:,None]
    s=np.sign((n*P[...,3:6].mean(1)).sum(1));n*=s[:,None];aus={};reihe=np.argsort(g,kind='stable');gr=np.searchsorted(g[reihe],np.arange(g.max()+2))
    for k in range(g.max()+1):
        i=reihe[gr[k]:gr[k+1]];C=co[i].reshape(-1,3);lo,hi=C.min(0),C.max(0);d=hi-lo
        if len(i)<8 or d.min()<.02 or len(i)>60:continue
        fl=[]
        for ax in range(3):
            for r in(-1,1):
                j=i[n[i,ax]*r>.999]
                if len(j)==0:continue
                e=[x for x in range(3) if x!=ax];c=co[j].reshape(-1,3);l,h=c.min(0)[e],c.max(0)[e]
                if ((h-l)<.55*d[e]).any() or a[j].sum()<.97*np.prod(h-l):continue
                fl.append((ax,r,j,e,l,h))
        # Kasten nur, wenn gerade Flächen den Großteil ausmachen und Vorderseite samt Nachbarn da ist
        if len(fl)<4 or sum(a[q[2]].sum() for q in fl)<.6*a[i].sum():continue
        L=[]
        for ax,r,j,e,l,h in fl:
            W=P[j].reshape(-1,v.shape[1]);A=np.c_[W[:,e],np.ones(len(W))];M=np.linalg.lstsq(A,W[:,10:12],rcond=None)[0];q=np.repeat(W[:1],4,0).copy();q[:,3:]=W[:,3:].mean(0)
            for m,(x,y) in enumerate(((0,0),(1,0),(1,1),(0,1))):
                u=(h if x else l)[0],(h if y else l)[1];q[m,10:12]=np.array([u[0],u[1],1])@M # Bild der echten Fläche, auf die ganze Kastenseite gezogen
                q[m,e[0]]=(hi if x else lo)[e[0]];q[m,e[1]]=(hi if y else lo)[e[1]];q[m,ax]=(hi if r>0 else lo)[ax]
            q[:,3:6]=0;q[:,3+ax]=r;L.append((float(np.prod(d[e])),float(d[e].min()),ax,r,q))
        aus[k]=(L,lo,hi)
    return aus
def keile(v,f,g,K):
    """Bogensteine und Giebelchen: wenige Dreiecke, gerade Schauseite."""
    aus={};reihe=np.argsort(g,kind='stable');gr=np.searchsorted(g[reihe],np.arange(g.max()+2));c=v[f][...,:3];a=np.linalg.norm(np.cross(c[:,1]-c[:,0],c[:,2]-c[:,0]),axis=1)/2
    for k in range(g.max()+1):
        i=reihe[gr[k]:gr[k+1]]
        if k not in K and 3<=len(i)<=12 and 2>a[i].max()>.02:aus[k]=i
    return aus
def rastern(v,f,g,n=1024):
    """Karte: welches Teil liegt an welcher Stelle der Textur."""
    B=np.full((n,n),-1,np.int32);U=v[f][...,10:12]*n
    for t,k in zip(U,g):
        lo=np.floor(t.min(0)).astype(int).clip(0,n-1);hi=np.ceil(t.max(0)).astype(int).clip(0,n-1);X,Y=np.meshgrid(np.arange(lo[0],hi[0]+1),np.arange(lo[1],hi[1]+1));a,b,c=t;D=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
        if abs(D)<1e-9:continue
        p,q=X+.5,Y+.5;w1=((p-a[0])*(c[1]-a[1])-(q-a[1])*(c[0]-a[0]))/D;w2=((b[0]-a[0])*(q-a[1])-(b[1]-a[1])*(p-a[0]))/D;m=(w1>=-.05)&(w2>=-.05)&(w1+w2<=1.05);B[Y[m],X[m]]=k
    return B
def drehsinn(q,f):
    """Reihenfolge der Ecken wie im übrigen Netz: gleiche Seite wie die Normale."""
    c=q[:,:3];return f if np.cross(c[1]-c[0],c[2]-c[0])@q[0,3:6]*SINN>0 else f[:,::-1]
def neu(v0,f0,vk,fk,mind,schmal,tief):
    """mind: kleinste Kastenseite in m², schmal: kleinste Breite in m, tief: Seitenflächen nur an Kästen, die mindestens so weit vorstehen."""
    global SINN;g=gruppen(v0,f0);P=v0[f0];SINN=np.sign(np.median((np.cross(P[:,1,:3]-P[:,0,:3],P[:,2,:3]-P[:,0,:3])*P[:,0,3:6]).sum(1)));K=kaesten(v0,f0,g);B=rastern(v0,f0,g)
    p=(vk[fk][...,10:12].mean(1)*1024).astype(int).clip(0,1023);w=B[p[:,1],p[:,0]];kl=keile(v0,f0,g,K);rest=fk[~np.isin(w,[*K,*kl])];nr,i=np.unique(rest,return_inverse=True);V=[vk[nr]];I=[i.reshape(-1,3)];n=len(nr);weg=0
    for k,(L,lo,hi) in K.items():
        d=np.sort(hi-lo);groesste=max(L,key=lambda q:q[0])
        if groesste[0]<mind or groesste[1]<schmal:weg+=1;continue
        for fl,_,ax,r,q in L:
            if d[0]<tief and fl<groesste[0]*.6:continue
            V.append(q);I.append(drehsinn(q,np.array([[0,1,2],[0,2,3]]))+n);n+=4
    for i in kl.values():
        P=v0[f0[i]];c=np.cross(P[:,1,:3]-P[:,0,:3],P[:,2,:3]-P[:,0,:3]);a=np.linalg.norm(c,axis=1);n0=c[a.argmax()]/a.max();i=i[(c/np.maximum(a,1e-9)[:,None])@n0>.99] # nur die Schauseite
        q,r=np.unique(f0[i],return_inverse=True);V.append(v0[q]);I.append(r.reshape(-1,3)+n);n+=len(q)
    return np.concatenate(V).astype(np.float32),np.concatenate(I).astype(np.int32),len(K),weg
if __name__=='__main__':
    for name in sys.argv[2:]:
        T,k=F.lies(f'{Q}/{name}/netz.bytes');S=[[(n,'',v,f)] for _,n,v,f in T];v0,f0=T[0][2:]
        for j,mind,schmal,tief in((2,.05,.05,.085),(3,.06,.10,.15)):
            v,f,zahl,weg=neu(v0,f0,T[j][2],T[j][3],mind,schmal,tief);S[j]=[(T[j][1],'',v,f)];print(name,'Stufe',j,'vorher',len(T[j][3]),'jetzt',len(f),'| Kästen',zahl,'davon zu klein',weg)
        F.dinge(f'{sys.argv[1]}/{name}/netz.bytes',{a:b for a,b in k.items() if a!='stufen'},S)
