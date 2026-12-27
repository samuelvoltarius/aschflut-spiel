"""Bildprobe der Weltstufen ohne Spiel: voll und drei Stufen, dazu der Bildfehler an der Stelle, an der das Spiel wechselt.
KARTEN=.../Resources/Material python -X utf8 weltstufenbild.py ORDNER_SPIELRAUM ZIEL.png   (die Kai-Karten liegen nur im Unity-Projekt)"""
import sys,json,struct,math,numpy as np
from PIL import Image,ImageDraw
import fernzeichner as Z,os
W=os.path.dirname(os.path.abspath(__file__))+'/../..';A,ziel=sys.argv[1:];D=np.dtype([('p','<f4',3),('n','<f4',3),('c','u1',4),('u','<f4',2)]);GRENZEN=(.30,.12,.04) # wie Buehne/Weltstufen.cs
k=json.load(open(A+'/Welt1.json',encoding='utf8'));roh=open(A+'/Welt1.bin','rb');b=open(W+'/Resources/Weltstufen/Welt1.bytes','rb').read();n=struct.unpack('<i',b[:4])[0];T=json.loads(b[4:4+n])['teile'];o=4+n;K=300;T=[t for t in T if os.environ.get('NUR','') in t['name']]
def breit(v):
    r=np.zeros((len(v),15),np.float32);r[:,:3]=v['p'];r[:,3:6]=v['n'];r[:,10]=v['u'][:,0];r[:,11]=1-v['u'][:,1];return r
bild=Image.new('RGB',(4*K,len(T)*(K+16)),'white');z=ImageDraw.Draw(bild)
for r,t in enumerate(T):
    g=k['geos'][t['netz']];roh.seek(g['offset']);v=np.frombuffer(roh.read(g['count']*36),D);S=[(v,np.frombuffer(roh.read(g['indices']*4),'<i4').reshape(-1,3))]
    for s in t['stufen']:v=np.frombuffer(b,D,s['ecken'],o+s['versatz']);S.append((v,np.frombuffer(b,'<i4',s['dreiecke']*3,o+s['versatz']+v.nbytes).reshape(-1,3)))
    m=k['materials'][next(q['mat'] for q in k['objects'] if q.get('mesh')==t['netz'])];a=np.asarray(Image.open((os.environ.get('KARTEN') or W+'/Resources/Material')+'/'+m['map']).convert('RGB').resize((1024,1024)),np.float32)/255;L=[np.concatenate([a**2.2,np.ones_like(a[...,:1])],2)]
    while min(L[-1].shape[:2])>4:q=L[-1];L.append((q[::2,::2]+q[1::2,::2]+q[::2,1::2]+q[1::2,1::2])/4)
    Z._k['x']=L;p=S[0][0]['p'];mi=(p.max(0)+p.min(0))/2;h=float(np.ptp(p,0).max());ri=np.array([-.55,.25,-.80]);ri/=np.linalg.norm(ri);txt=[]
    for i,(v,f) in enumerate(S):
        q=[('x',breit(v),f)];B,_=Z.zeichne(q,mi+ri*4*h,mi,K*3.2,K,True);bild.paste(Image.fromarray((B*255).astype(np.uint8)),(i*K,r*(K+16)+16));e=''
        if i: # im Spiel 40 Grad, 900 Zeilen
            m_=h/(GRENZEN[i-1]*2*math.tan(math.radians(20)));P=min(300,int(900*GRENZEN[i-1]*1.3)+8);br=450/math.tan(math.radians(20));X,M=Z.zeichne([('x',breit(S[0][0]),S[0][1])],mi+ri*m_,mi,br,P,True);Y,_=Z.zeichne(q,mi+ri*m_,mi,br,P,True);e=f', ab {m_:.0f} m, Fehler {1000*np.abs(X-Y).mean(2).sum()/M.sum():.0f} Promille';txt.append(e[2:])
        z.text((i*K+4,r*(K+16)+2),f'{len(f)} Dreiecke{e}','black')
    print(t['name'],round(h,2),'m',txt,flush=True)
bild.save(ziel)
