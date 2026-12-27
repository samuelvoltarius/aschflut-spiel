"""HDRP-Satz der Zug- und Reittiere aus Wild3.bin und Wild4.bin: Netze (.netz.bytes, Grundhaltung) und die Stoffe Leder, Filz, Horn.
Aufruf: python tools/reittiere/hdrp_satz.py SPIELRAUM ZIELORDNER    (ZIELORDNER = Unity-hdrp/Modelle/tiere)
Format wie in hdrp-uebergabe.md: int32 Kopflänge, JSON, je Teil Ecken (Ort, Normale, uv, Farbe) als float32 und Dreiecke als int32."""
import sys,json,struct,os
import numpy as np
from PIL import Image
raum,ziel=sys.argv[1:3];tex=ziel+'/Texturen';os.makedirs(tex,exist_ok=True);N=1024
MASS={3:.583,4:.62};HAAR=np.array([2.4,1.5]) # wie HAAR in reittiere.py
def lies(art):
    b=open(f'{raum}/Wild{art}.bin','rb').read();o=12;assert b[:4]==b'AWD3';g,t=struct.unpack('<2i',b[4:12]);aus={}
    for _ in range(g):o+=1+b[o]+12
    def feld(typ,n,k):
        nonlocal o;a=np.frombuffer(b,typ,n*k,o).reshape(n,k);o+=a.nbytes;return a
    for _ in range(t):
        maske,bruch,n,i=struct.unpack('<4i',b[o:o+16]);o+=16
        p=feld('<f4',n,3)*(MASS[art] if maske<64 else 1);nn=feld('<i2',n,3)/32767;f=feld('u1',n,4)/255;uv=feld('<f4',n,2);st=feld('u1',n,4)*[1,1/255,1/255,1/255];uv=np.where(st[:,:1]==3,uv/HAAR,uv);feld('u1',n,3);aus[5 if maske==4 and bruch==0 else maske]=(p,nn,f,uv,st,feld('<i4',i//3,3))
    assert o==len(b);return aus
STOFFE=dict(fell=.24,leder=.30,filz=.25,horn=.30,eisen=.25,auge=1.)
def stoff(st,zeug):
    a=st[:,0];r=st[:,2];s=np.full(len(a),'leder',dtype='U6');s[a==3]='fell';s[a==4]='horn';s[(a==4)&zeug&(r<.50)]='eisen';s[(a==0)&(r>.84)]='filz';s[a==6]='auge';return s
def satz(teile,falb=False):
    aus={}
    for p,n,f,uv,st,ix in teile:
        # Fellbüschel sind doppelt da, je Seite einmal; der Stoff braucht deshalb kein beidseitiges Zeichnen.
        zeug=len(np.unique(st[:,0]))>0 and not (st[:,0]==3).any();s=stoff(st,zeug)[ix[:,0]]
        farbe=f[:,:3]**2
        if falb:q=(st[:,0]==3)[:,None];farbe=np.where(q,(np.minimum(1,f[:,:3]*[1.10,1.22,1.22]+np.array([22,24,20])/255))**2,farbe)
        for name in np.unique(s):
            i=ix[s==name];k=STOFFE[name]
            if name=='fell':u,wo=np.unique(i,return_inverse=True);U=uv[u]/k
            else:
                # Kästchenabwicklung je Dreieck, damit Leder an steilen Seiten nicht verzieht.
                w=np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]]);ax=np.abs(w).argmax(1);key=(i*3+ax[:,None]).ravel();kk,wo=np.unique(key,return_inverse=True);u,a=kk//3,kk%3;U=np.where((a==0)[:,None],p[u][:,[2,1]],np.where((a==1)[:,None],p[u][:,[0,2]],p[u][:,[0,1]]))/k
            E=np.concatenate([p[u],n[u],U,farbe[u]/(1. if name=='auge' else .72),st[u][:,3:4]],1);d=wo.reshape(-1,3)
            aus.setdefault(name,[]).append((E,d))
    return aus
def schreibe(name,teile,**kw):
    kopf=dict(breite=12,teile=[]);roh=b'';ges=0
    for st,l in satz(teile,**kw).items():
        b=0;E=[];D=[]
        for e,d in l:E.append(e);D.append(d+b);b+=len(e)
        E=np.concatenate(E).astype('<f4');D=np.concatenate(D).astype('<i4');assert np.isfinite(E).all() and D.max()<len(E)
        kopf['teile'].append(dict(stoff=st,ecken=len(E),dreiecke=len(D),versatz=len(roh)));roh+=E.tobytes()+D.tobytes();ges+=len(D)
    k=json.dumps(kopf).encode();open(f'{ziel}/{name}.netz.bytes','wb').write(struct.pack('<i',len(k))+k+roh);print(name,ges,'Dreiecke',[t['stoff'] for t in kopf['teile']])
def welle(k,saat,n=14):
    r=np.random.default_rng(saat);a=np.zeros((N,N));y,x=np.mgrid[0:N,0:N]*2*np.pi/N
    for _ in range(n):a+=np.cos(r.integers(-k,k+1)*x+r.integers(-k,k+1)*y+r.uniform(0,6.28))
    return a/3.7
def weich(a,r):
    f=np.fft.rfft2(a);ky=np.fft.fftfreq(N)[:,None];kx=np.fft.rfftfreq(N)[None];return np.fft.irfft2(f*np.exp(-2*(np.pi*r)**2*(kx**2+ky**2)),(N,N))
def zellen(n,saat):
    """Abstand zum nächsten und übernächsten Punkt, kachelbar."""
    from scipy.spatial import cKDTree
    r=np.random.default_rng(saat);q=r.uniform(0,N,(n,2));alle=np.concatenate([q+[i*N,j*N] for i in(-1,0,1) for j in(-1,0,1)]);y,x=np.mgrid[0:N,0:N]+.5;d,_=cKDTree(alle).query(np.stack([x.ravel(),y.ravel()],1),2);return d.reshape(N,N,2)
def ab(name,farbe,h,ao,glatt,staerke,metall=0.):
    nx=(np.roll(h,1,1)-np.roll(h,-1,1))*staerke;ny=(np.roll(h,-1,0)-np.roll(h,1,0))*staerke;l=np.sqrt(nx*nx+ny*ny+1);b8=lambda a:np.rint(a*255).clip(0,255).astype('u1');hh=(h-h.min())/np.ptp(h)
    Image.fromarray(b8(farbe)).save(f'{tex}/{name}_c.png');Image.fromarray(b8(np.stack([nx/l,ny/l,1/l],-1)*.5+.5)).save(f'{tex}/{name}_n.png');Image.fromarray(b8(np.stack([np.full((N,N),metall),ao,hh,glatt],-1).clip(0,1))).save(f'{tex}/{name}_m.png')
grau=lambda a,w=0.:np.stack([a*(1+w),a,a*(1-w)],-1).clip(0,1)
d=zellen(9000,3);narbe=np.clip((d[...,1]-d[...,0])/5,0,1)**.7;gross=welle(4,5);kratz=np.zeros((N,N));r=np.random.default_rng(8)
for _ in range(90):
    x,y,a,l=r.uniform(0,N),r.uniform(0,N),r.uniform(0,6.28),r.uniform(30,170);t=np.arange(l);kratz[((y+np.sin(a)*t+4*np.sin(t/40))%N).astype(int),((x+np.cos(a)*t)%N).astype(int)]=r.uniform(.3,1)
kratz=weich(kratz,1.1)*2.2;h=weich(.8*narbe,.8)+.10*gross-.5*kratz
ab('leder',grau(.70+.10*narbe+.05*gross+.10*kratz,.02),h,.62+.38*narbe,.34+.10*narbe+.05*gross-.12*kratz,1.3)
y,x=np.mgrid[0:N,0:N];faden=64;s=np.sin(2*np.pi*x*faden/N)*np.sin(2*np.pi*y*faden/N);flor=weich(np.random.default_rng(6).normal(0,1,(N,N)),1.2);flor/=flor.std();h=.5+.28*s+.10*flor;ab('filz',grau(.70+.10*s+.05*flor+.04*welle(5,9)),h,np.clip(.80+.2*s,.5,1),np.full((N,N),.10)+.02*flor,3.)
rille=weich(np.random.default_rng(12).normal(0,1,(N,N)),2.);f=np.fft.rfft2(np.random.default_rng(13).normal(0,1,(N,N)));ky=np.fft.fftfreq(N)[:,None];kx=np.fft.rfftfreq(N)[None];rille=np.fft.irfft2(f*np.exp(-2*np.pi**2*((kx*2.2)**2+(ky*46)**2)),(N,N));rille/=rille.std();ab('horn',grau(.70+.06*rille+.05*welle(3,4),.02),.5+.12*rille,np.clip(.86+.07*rille,.5,1),.40+.05*rille,2.2)
j=json.load(open(ziel+'/stoffe.json','r'));hin={'leder':('Meter, Kästchen je Dreieck','neutral, mal Eckfarbe'),'filz':('Meter, Kästchen je Dreieck, Fäden waagrecht und senkrecht','neutral, mal Eckfarbe'),'horn':('Meter, Kästchen je Dreieck','neutral, mal Eckfarbe; Geweih, Hörner, Hufe')}
for k,(u,f) in hin.items():j[k]=dict(name=k,texturen=[k+'_c',k+'_n',k+'_m'],art='fest',kachel_m=STOFFE[k],uv=u,farbe=f)
j['auge']=dict(name='auge',texturen=[],art='fest',glaette=.88,farbe='nur Eckfarbe, keine Textur')
j['fell'].pop('beidseitig',None)
json.dump(j,open(ziel+'/stoffe.json','w',encoding='utf-8'),indent=1,ensure_ascii=False)
H,O=lies(3),lies(4)
schreibe('aschhirsch',[H[1],H[16]]);schreibe('aschhirsch-gesattelt',[H[1],H[4]]);schreibe('aschhirsch-fern',[H[2]])
schreibe('glutlaeufer-gesattelt',[O[1],O[5],O[4]]);schreibe('glutlaeufer-fern',[O[2]]);schreibe('zugtier',[O[1],O[16],O[8]],falb=True);schreibe('zugtier-fern',[O[2]],falb=True);schreibe('steigbuegel',[H[64]]);schreibe('buegelriemen',[H[128]])
