"""Setzt Häuser aus Teilen zusammen. Alles liegt auf dem Raster; Drehungen nur in 90-Grad-Schritten."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from baukasten import *
_c={}
def hol_teil(n):
    if n not in _c:_c[n]=laden(n)
    return _c[n]
class Haus:
    def __init__(s,name):s.name=name;s.l=[];s.innen=None
    def setze(s,n,x,y,z=0.,dreh=0.,spiegel=False,sx=1.):s.l.append((n,x,y,z,dreh,spiegel,sx));return s
    def seite(s,wer,B,T):return dict(vorn=(0,0,0),rechts=(B,0,90),hinten=(B,T,180),links=(0,T,-90))[wer]
    def auf(s,ort,B,T,wer,i,vor=0.):
        """Ort auf einer Hausseite: i Meter vom linken Knoten, vor Meter nach außen."""
        x,y,d=s.seite(wer,B,T);a=math.radians(d);return ort[0]+x+math.cos(a)*i+math.sin(a)*vor,ort[1]+y+math.sin(a)*i-math.cos(a)*vor,d
    def wand(s,ort,B,T,z,wer,felder,laden_=None,tuer='tuer_bohlen',auf_=0):
        i=0
        for f in felder:
            w=1 if f and f.endswith('halb') else 2
            if f:
                x,y,d=s.auf(ort,B,T,wer,i);s.setze(f,x,y,z,d)
                if 'fenster' in f:
                    x,y,d=s.auf(ort,B,T,wer,i+1);s.setze('fenster',x,y,z+1.05,d)
                    if laden_:x,y,d=s.auf(ort,B,T,wer,i+1,.075 if 'stein' in f else 0);s.setze(laden_,x,y,z+1.05,d)
                if f.endswith('tuer') and tuer:x,y,d=s.auf(ort,B,T,wer,i+.49);s.setze(tuer,x,y,z,d+auf_)
                if f.endswith('tor'):
                    x,y,d=s.auf(ort,B,T,wer,i+.26,.12);s.setze('tor_fluegel',x,y,z,d-100);x,y,d=s.auf(ort,B,T,wer,i+1.74,.12);s.setze('tor_fluegel',x,y,z,d+100,True)
            i+=w
    def knoten(s,ort,B,T,z,art,innen=()):
        for x in np.arange(0,B+.1,2):
            for y in np.arange(0,T+.1,2):
                if x in(0,B) or y in(0,T):
                    d=0 if art!='pfosten_stein' else(0 if y==0 and x<B else 90 if x==B and y<T else 180 if y==T and x>0 else -90);s.setze(art,ort[0]+x,ort[1]+y,z,d)
        for x,y in innen:s.setze(art,ort[0]+x,ort[1]+y,z)
    def sockel(s,ort,B,T,z=0.,ohne=()):
        s.knoten(ort,B,T,z,'sockel_knoten')
        for w,L in(('vorn',B),('rechts',T),('hinten',B),('links',T)):
            for i in range(0,int(L),2):x,y,d=s.auf(ort,B,T,w,i);s.setze('sockel_feld',x,y,z,d)
    def boden(s,ort,B,T,z,art,loch=()):
        for x in range(0,int(B),2):
            for y in range(0,int(T),2):
                if (x,y) not in loch:s.setze(art,ort[0]+x,ort[1]+y,z)
    def dach(s,ort,B,T,z,art,gauben=(),giebel='fachwerk',fenster=True,laden_=None,enden=(1,1),hinten=(),gaube_reihe=0):
        """First längs x. gauben: x-Felder vorn, hinten: x-Felder auf der Rückseite."""
        ox,oy=ort;n=int(T/2);a=f'dach_{art}_'
        for x in range(0,int(B),2):
            for sg,ga in((0,gauben),(1,hinten)):
                P=(lambda i:(ox+x,oy+i,z+i*STEIG,0)) if not sg else(lambda i:(ox+x+2,oy+T-i,z+i*STEIG,180));q=P(0);s.setze(a+'traufe',*q);i=0
                while i<n:
                    if x//2 in ga and i==gaube_reihe:s.setze(a+'gaube',*P(i));i+=2;continue
                    s.setze(a+'feld_'+'ab'[(x//2*3+i*5+sg+(x//2*i)%3)%2],*P(i));i+=1
            s.setze(a+'first',ox+x,oy+T/2,z+n*STEIG)
        for e,(xx,se,ge) in enumerate(((0,'l','r'),(B,'r','l'))):
            if not enden[e]:continue
            s.setze(a+'ortgang_traufe_'+se,ox+xx,oy,z);s.setze(a+'ortgang_traufe_'+ge,ox+xx,oy+T,z,180)
            for i in range(n):s.setze(a+'ortgang_'+se,ox+xx,oy+i,z+i*STEIG);s.setze(a+'ortgang_'+ge,ox+xx,oy+T-i,z+i*STEIG,180)
            s.setze(a+'first_ende_'+se,ox+xx,oy+T/2,z+n*STEIG)
            if giebel:
                x,y,d=s.auf(ort,B,T,'links' if not e else 'rechts',0);s.setze(f'giebel_{giebel}_{int(T)}',x,y,z,d)
                if fenster and T>4:
                    x,y,d=s.auf(ort,B,T,'links' if not e else 'rechts',T/2);s.setze('fenster',x,y,z+.75,d)
                    if laden_:s.setze(laden_,x,y,z+.75,d)
    def matrix(s,q):
        n,x,y,z,d,sp,sx=q;return Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(d),4,'Z')@Matrix.Diagonal((-sx if sp else sx,1,1,1))
    def netz(s,lod=0,ohne=()):
        if getattr(s,'art',None) is None:return fuege([(hol_teil(q[0])[0][lod],s.matrix(q)) for q in s.l if not any(q[0].startswith(o) for o in ohne)])
        import leben;return fuege([(leben.je_stueck(hol_teil(q[0])[0][lod],q,s),s.matrix(q)) for q in s.l if not q[0].startswith(('spur_',*ohne))])
    def koll(s):
        r=[]
        for q in s.l:
            M=s.matrix(q)
            for k in hol_teil(q[0])[1]:
                k=dict(k);k['mitte']=list(M@Vector(k['mitte']))
                k['dreh']=k['dreh']+q[4];r.append(k)
        return r
