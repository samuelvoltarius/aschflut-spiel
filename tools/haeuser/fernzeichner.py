"""Bildvergleich der Fernstufen ohne Spiel und ohne Blender: kleiner Zeichner in numpy, ein Kern, Blattkarten mit Ausschnitt, Sonne und Himmelslicht, 3x3 Unterpunkte.
python -X utf8 fernzeichner.py haus|baum ZIEL.png   Spalten: Entfernung. Zeilen: voll, heute, gltfpack im Spielmaßstab (40 Grad, 900 Zeilen), danach dieselben drei formatfüllend."""
import sys,os,json,struct,math,numpy as np
from PIL import Image,ImageDraw
import fernstufen as F
Z=F.Z;D=Z+'/Pruefung/haeuser-arbeit/fern/dinge/';U=3
def dinge(p):
    b=open(p,'rb').read();n=struct.unpack('<i',b[:4])[0];k=json.loads(b[4:4+n]);q=lambda t:(t['name'],np.frombuffer(b,np.float32,t['ecken']*15,4+n+t['versatz']).reshape(-1,15),np.frombuffer(b,np.int32,t['dreiecke']*3,4+n+t['versatz']+t['ecken']*60).reshape(-1,3));return [[q(t) for t in s['teile']] for s in k['stufen']]
_k={}
def karte(n,haus):
    """Farbe mit Verkleinerungsstufen, Deckung getrennt"""
    if n not in _k:
        f=os.path.dirname(os.path.abspath(__file__))+'/../../Resources/Dinge/hafenhaus-3/farbe.png' if haus else f'{Z}/Unity-hdrp/Assets/Dorf/Texturen/n-{n}_c.png'
        im=Image.open(f).convert('RGBA');im=im.reduce(im.width//1024) if im.width>1024 else im;a=np.asarray(im,np.float32)/255;a=np.concatenate([a[...,:3]**2.2,np.ones_like(a[...,:1]) if haus or 'rinde' in n else a[...,3:]],2);L=[a]
        while min(L[-1].shape[:2])>4:q=L[-1];L.append((q[::2,::2]+q[1::2,::2]+q[::2,1::2]+q[1::2,1::2])/4)
        _k[n]=L
    return _k[n]
SONNE=np.array([-.45,.62,-.64]);SONNE/=np.linalg.norm(SONNE)
def zeichne(teile,von,nach,brenn,K,haus):
    N=K*U;t=np.full((N,N),1e9,np.float32);y=np.linspace(0,1,N)[:,None,None];B=np.broadcast_to((np.array([.30,.42,.62])*(1-y)+np.array([.62,.68,.72])*y),(N,N,3)).astype(np.float32).copy()
    v=nach-von;v/=np.linalg.norm(v);r=np.cross([0,1,0],v);r/=np.linalg.norm(r);o=np.cross(v,r);g=0
    for n,V,I in teile:
        L=karte(n,haus);p=V[:,:3]-von;tz=p@v;x=N/2+(p@r)/tz*brenn*U;yy=N/2-(p@o)/tz*brenn*U;P=np.stack([x,yy],1)[I];zz=tz[I];uv=V[:,10:12][I];nn=V[:,3:6][I]
        a,b,c=P[:,0],P[:,1],P[:,2];fl=(b[:,0]-a[:,0])*(c[:,1]-a[:,1])-(b[:,1]-a[:,1])*(c[:,0]-a[:,0]);lo=np.floor(P.min(1)-.5).astype(int).clip(0,N);hi=(np.ceil(P.max(1)+.5).astype(int)).clip(0,N)
        fu=np.abs((uv[:,1,0]-uv[:,0,0])*(uv[:,2,1]-uv[:,0,1])-(uv[:,1,1]-uv[:,0,1])*(uv[:,2,0]-uv[:,0,0]))*L[0].shape[0]*L[0].shape[1];st=np.clip(np.round(.5*np.log2(np.maximum(fu/np.maximum(np.abs(fl),1e-6),1))),0,len(L)-1).astype(int)
        for i in np.nonzero((np.abs(fl)>1e-6)&(hi>lo).all(1)&(zz.min(1)>.1))[0]:
            x0,y0=lo[i];x1,y1=hi[i];X=np.arange(x0,x1)+.5;Y=(np.arange(y0,y1)+.5)[:,None];A,Bq,C=P[i]
            w1=((X-A[0])*(C[1]-A[1])-(Y-A[1])*(C[0]-A[0]))/fl[i];w2=((Bq[0]-A[0])*(Y-A[1])-(Bq[1]-A[1])*(X-A[0]))/fl[i];w0=1-w1-w2;m=(w0>=0)&(w1>=0)&(w2>=0)
            if not m.any():continue
            j,k=np.nonzero(m);W=np.stack([w0[j,k],w1[j,k],w2[j,k]],1)/zz[i];d=1/W.sum(1);W*=d[:,None];j=j+y0;k=k+x0;s=d<t[j,k]
            if not s.any():continue
            j,k,W,d=j[s],k[s],W[s],d[s];q=W@uv[i];T=L[st[i]];h,w_=T.shape[:2];f=T[np.floor((1-q[:,1]%1)*h).astype(int)%h,np.floor(q[:,0]%1*w_).astype(int)%w_];s=f[:,3]>.35
            if not s.any():continue
            j,k=j[s],k[s];no=W[s]@nn[i];no/=np.linalg.norm(no,axis=1,keepdims=True)+1e-6;l=no@SONNE;l=np.maximum(l,0) if haus or 'rinde' in n else np.maximum(l,0)*.7+.3*np.abs(l);t[j,k]=d[s];B[j,k]=f[s,:3]*(2.6*l[:,None]+np.array([.55,.65,.8])*(.6+.4*no[:,1:2]))
    B=B.reshape(K,U,K,U,3).mean((1,3));M=(t<1e8).reshape(K,U,K,U).mean((1,3));return np.clip(B/(1+.25*B),0,1)**(1/2.2),M
if __name__=='__main__':
    was,ziel=sys.argv[1:3];haus=was=='haus';A,G=dinge(D+f'probe{was}-heute/netz.bytes'),dinge(D+f'probe{was}-gltfpack/netz.bytes');al=np.concatenate([v[:,:3] for _,v,_ in A[0]]);mi=(al.max(0)+al.min(0))/2;h=np.ptp(al,0).max();K=300
    # Stufenwechsel wie im Betrieb: Haus nach Bildhöhe (Dinge.cs), Baum nach BaumWeit 30/70/150 m. Kurz hinter jedem Wechsel fällt ein Sprung am meisten auf.
    if haus:g=[h/(x*2*math.tan(math.radians(20))) for x in(.2,.075,.028)];S=[(g[0]*1.03,1),(g[1]*1.03,2),(g[2]*1.03,3)]
    else:S=[(31,1),(72,2),(155,3)]
    bild=Image.new('RGB',(170+3*K,6*K+30),'white');z=ImageDraw.Draw(bild);zahl=[]
    for j,(m,s) in enumerate(S):
        z.text((180+j*K,8),f'{m:.0f} m, Stufe {s}','black');von=mi+np.array([-.55,.12,-.83])*m/np.linalg.norm([-.55,.12,-.83])
        for art in(0,1):
            br=450/math.tan(math.radians(20)) if art==0 else K*.9*m/h;R=None
            for i,q in enumerate((A[0],A[s],G[s])):
                b,M=zeichne(q,von,mi,br,K,haus);bild.paste(Image.fromarray((b*255).astype(np.uint8)),(170+j*K,30+(i+3*art)*K))
                if i==0:R=(b,M)
                elif art==0:zahl.append(dict(meter=round(m),fassung=('','heute','gltfpack')[i],dreiecke=sum(len(f) for _,_,f in q),bildfehler_promille=round(1000*float((np.abs(b-R[0]).mean(2)).sum()/R[1].sum()),1),bedeckt_prozent=round(100*float(M.sum()/R[1].sum()),1)));print(zahl[-1],flush=True)
    for i,n in enumerate(('voll','heute','gltfpack')*2):z.text((8,40+i*K),n+('\nim Spiel 40°\n(Bildpunkte 1:1)' if i<3 else '\nformatfüllend'),'black')
    bild.save(ziel);json.dump(zahl,open(ziel[:-4]+'.json','w'),indent=1)
