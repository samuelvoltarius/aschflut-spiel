"""haltung.py FIGUR(Ordner mit stufe0..3) HALTUNG ZIEL [bild.png]   Ruhige Haltung auf der Stelle als bilder.bin, ohne Spiel und ohne Blender (menschen, 24.12.2026).
HALTUNG: feuer (Hände zur Glut), arme (verschränkt), hocke (auf den Fersen), stab (auf den Stab gestützt).
600 Bilder mit 30 je Sekunde, geschlossene Schleife von 20 s, Füße im Ursprung, Blick nach +z. Gelenke, Teile und Formen wie im mensch.txt der Figur."""
import numpy as np,sys,os
from lesen import netz,kopf
FI,ART,ZI=sys.argv[1:4];BILD=sys.argv[4] if len(sys.argv)>4 else None
GL,TE,TAKT,NB=kopf(FI+'/stufe0');NG=len(GL);gi={g:i for i,g in reversed(list(enumerate(GL)))}
def nor(v):v=np.asarray(v,float);return v/np.linalg.norm(v)
def achse(a,w):a=nor(a);c,s=np.cos(w),np.sin(w);K=np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]]);return np.eye(3)+s*K+(1-c)*K@K
def euler(x,y,z):x,y,z=np.radians([x,y,z]);return achse([0,1,0],y)@achse([1,0,0],x)@achse([0,0,1],z)
def von(a,b):
    a,b=nor(a),nor(b);k=np.cross(a,b);n=np.linalg.norm(k);return np.eye(3) if n<1e-9 else achse(k,np.arctan2(n,a@b))
# --- Eltern aus den Namen
EL=[-1]*NG
def eltern(g):
    n,s=(g[:-2],g[-2:]) if g[-2:] in('_l','_r') else (g,'')
    fest={'pelvis':'Root','spine_01':'pelvis','spine_02':'spine_01','spine_03':'spine_02','clavicle':'spine_03','upperarm':'clavicle','lowerarm':'upperarm','hand':'lowerarm','fore_twist':'lowerarm','arm_twist':'upperarm','neck_01':'spine_03','head':'neck_01','mandible':'head','drop':'head','thigh':'pelvis','calf':'thigh','foot':'calf','ball':'foot','calf_twist':'calf','thigh_twist':'thigh','fold':'thigh'}
    if n in fest:e=fest[n];return e+s if e+s in gi else e
    if n.startswith('meta'):return 'hand'+s
    if n.startswith('toe'):return n[:-1]+str(int(n[-1])-1)+s if n[-1]!='1' else 'ball'+s
    for f,m in(('thumb',None),('index','meta1'),('middle','meta2'),('ring','meta3'),('pinky','meta4')):
        if n.startswith(f):return n[:-1]+str(int(n[-1])-1)+s if n[-1]!='1' else (m or 'hand')+s
    return None
for i,g in enumerate(GL):
    e=eltern(g) if gi[g]==i else None;EL[i]=gi[e] if e else -1
folge=[];rest=list(range(NG))
while rest:
    for i in rest[:]:
        if EL[i]<0 or EL[i] in folge:folge.append(i);rest.remove(i)
unter={i:[] for i in range(NG)}
for j in range(NG):
    k=j
    while k>=0:unter[k].append(j);k=EL[k]
# --- Ruhestellung aus den Bindungen: Hochachse z, Blick -y, Hundertstel; hier Hochachse y, Blick +z, Meter
BI={}
for i,x in enumerate(TE):
    d=netz(FI+'/stufe0/netz-%02d.bin'%i) if len(BI)<NG else None
    if d is None:break
    if 'bind' not in d:continue
    for j,k in enumerate(x['kn']):
        if k>=0 and k not in BI:M=np.eye(4);M[:3]=d['bind'][j];BI[k]=np.linalg.inv(M)
U=np.array([[1,0,0],[0,0,1],[0,-1,0.]])
R0=np.tile(np.eye(3),(NG,1,1));P0=np.zeros((NG,3))
for k,M in BI.items():R0[k]=U@(M[:3,:3]/np.linalg.norm(M[:3,:3],axis=0));P0[k]=U@M[:3,3]*100
# --- Quelle: Maßstab, Hut, Bart, Ohrringe und Mimik aus dem Bestand
roh=np.fromfile(FI+'/stufe0/bilder.bin','u1').reshape(NB,-1);J=roh[:,8:8+NG*48].copy().view('<f4').reshape(NB,NG,3,4).astype(float)
f0=60;m=J[f0,gi['pelvis'],:,:3]/100;q=m@m.T;S=np.sqrt(np.diag(q));SG=np.diag(S)
def starr(f):
    A=np.linalg.inv(SG)@J[f,:,:,:3]/100;s=np.linalg.norm(A,axis=1)[:,:1];return A/s[:,None,:],s[:,0],(np.linalg.inv(SG)@J[f,:,:,3].T).T
Rq,sk,Pq=starr(f0)
class Pose:
    def __init__(s):s.R=R0.copy();s.P=P0.copy()
    def dreh(s,g,Q):
        k=gi[g];u=unter[k];o=s.P[k].copy();s.P[u]=(s.P[u]-o)@Q.T+o;s.R[u]=Q@s.R[u]
    def schieb(s,v):s.P+=v
    def o(s,g):return s.P[gi[g]]
    def kette(s,a,b,c,ziel,pol):
        A=s.o(a).copy();l1=np.linalg.norm(s.o(b)-A);l2=np.linalg.norm(s.o(c)-s.o(b));v=np.asarray(ziel)-A;d=np.linalg.norm(v)
        if d>(l1+l2)*.998:s.knapp=max(getattr(s,'knapp',0),d-(l1+l2)*.998);d=(l1+l2)*.998
        e=nor(v);p=np.asarray(pol)-A;p=nor(p-(p@e)*e);x=(l1*l1-l2*l2+d*d)/(2*d);h=np.sqrt(max(0,l1*l1-x*x));K=A+e*x+p*h
        s.dreh(a,von(s.o(b)-A,K-A));s.dreh(b,von(s.o(c)-s.o(b),A+e*d-s.o(b)))
    def hand(s,z,lang,flaeche):
        """Finger zeigen nach lang, Handfläche nach flaeche."""
        h=s.o('hand'+z);l=nor(s.o('middle_01'+z)-h);q=s.o('index_01'+z)-s.o('pinky_01'+z);n=np.cross(l,q)*(1 if z=='_l' else -1);n=HS*nor(n);q=np.cross(n,l)
        L=nor(lang);N=np.asarray(flaeche,float);N=nor(N-(N@L)*L);s.dreh('hand'+z,np.stack([L,N,np.cross(N,L)],1)@np.stack([l,n,q],1).T);s.drall(z)
    def drall(s,z):
        """Der Unterarm dreht zur Hälfte mit der Hand."""
        u,h,t=gi['lowerarm'+z],gi['hand'+z],gi['fore_twist'+z];ax=nor(s.P[h]-s.P[u]);soll=s.R[u]@R0[u].T@R0[h];Q=s.R[h]@soll.T
        v=np.array([Q[2,1]-Q[1,2],Q[0,2]-Q[2,0],Q[1,0]-Q[0,1]]);w=np.arccos(np.clip((np.trace(Q)-1)/2,-1,1));n=np.linalg.norm(v);v=v/n if n>1e-9 else ax
        tw=2*np.arctan2(np.sin(w/2)*(v@ax),np.cos(w/2));tw=(tw+np.pi)%(2*np.pi)-np.pi;s.tw=getattr(s,'tw',{});s.tw[z]=np.degrees(tw);s.R[t]=achse(ax,tw*.5)@s.R[u]@R0[u].T@R0[t]
    def finger(s,z,krumm,spreiz=0,daumen=0):
        """Lockere Finger: Ruhestellung, je Glied krumm Grad zur Handfläche hin; kleiner Finger mehr als Zeigefinger."""
        h=s.o('hand'+z);l=nor(s.o('middle_01'+z)-h);q=nor(s.o('index_01'+z)-s.o('pinky_01'+z));n=HS*nor(np.cross(l,q))*(1 if z=='_l' else -1);ax=nor(np.cross(l,n))
        for i,f in enumerate(('index','middle','ring','pinky')):
            for k,g in enumerate((.8,1.15,.75)):s.dreh(f+'_0%d'%(k+1)+z,achse(ax,np.radians(krumm[i]*g)))
            if spreiz:s.dreh(f+'_01'+z,achse(n,np.radians(spreiz*(1.5-i)*(1 if np.cross(n,l)@q>0 else -1))))
        if daumen:s.dreh('thumb_01'+z,achse(l,np.radians(daumen)*(1 if z=='_l' else -1)))
    def fuss(s,z,ziel,aus,ferse=0):
        """Knöchel nach ziel, Fuß um aus Grad nach außen, Ferse um ferse Grad gehoben (Ballen bleibt)."""
        v=-1 if z=='_l' else 1;s.fz=getattr(s,'fz',{});s.fz[z]=(np.asarray(ziel,float),euler(0,v*aus,0)@euler(ferse,0,0))
    def beine(s,knieaus={'_l':0,'_r':0},vor=.5):
        for z,(ziel,Q) in s.fz.items():
            t=np.array(ziel);b0=P0[gi['ball'+z]]-P0[gi['foot'+z]];yaw=Q@np.array([0,0,1.]);flach=euler(0,np.degrees(np.arctan2(yaw[0],yaw[2])),0);t=t+flach@b0-Q@b0
            v=-1 if z=='_l' else 1;R=Q@R0[gi['foot'+z]];s.kette('thigh'+z,'calf'+z,'foot'+z,t,(s.o('thigh'+z)+t)*.5+np.array([v*knieaus[z],.0,vor]));s.dreh('foot'+z,R@s.R[gi['foot'+z]].T)
            s.dreh('ball'+z,flach@R0[gi['ball'+z]]@s.R[gi['ball'+z]].T)
HS=1
_l=nor(P0[gi['middle_01_l']]-P0[gi['hand_l']]);_q=P0[gi['index_01_l']]-P0[gi['pinky_01_l']] # Vorzeichen der Handfläche: gekrümmte Finger und Daumen liegen auf der Innenseite
_n=nor(np.cross(_l,_q));HS=1 if _n@(P0[gi['thumb_03_l']]-P0[gi['middle_01_l']])>0 else -1
KN=P0[gi['foot_l']][1]+.012 # Knöchelhöhe über der Sohle; die Stiefelsohle liegt 12 mm unter der Ruhestellung
def welle(t,n,ph=0):return np.sin(2*np.pi*(n*t/(NB*TAKT)+ph)) # n volle Schwingungen je Schleife
def rumpf(p,nick,roll=0,dreh=0,atem=0):
    p.dreh('spine_01',euler(nick*.35,dreh*.3,roll*.35));p.dreh('spine_02',euler(nick*.35-.35*atem,dreh*.35,roll*.35));p.dreh('spine_03',euler(nick*.3-.8*atem,dreh*.35,roll*.3))
    for z,v in(('_l',-1),('_r',1)):p.dreh('clavicle'+z,euler(0,0,v*1.1*atem))
def blick(p,nick,dreh,neig=0):
    k=gi['head'];Q=euler(nick,dreh,neig)@R0[k]@p.R[k].T;w=np.arccos(np.clip((np.trace(Q)-1)/2,-1,1));v=np.array([Q[2,1]-Q[1,2],Q[0,2]-Q[2,0],Q[1,0]-Q[0,1]])
    if np.linalg.norm(v)>1e-9:p.dreh('neck_01',achse(v,w*.45))
    p.dreh('head',euler(nick,dreh,neig)@R0[k]@p.R[k].T)
def stehen(t,seite,breit,ph,frei=.05):
    """Standbein seite (+1 rechts), Becken darüber, freies Knie locker vor."""
    p=Pose();s=seite*(1+.10*welle(t,1,ph));sw=.006*welle(t,3,ph+.2);sz='_r' if seite>0 else '_l';fz='_l' if seite>0 else '_r';hb=breit/2
    p.schieb(np.array([s*min(hb*.8,.075)+sw,0,.004*welle(t,2,ph)]));p.dreh('pelvis',euler(0,3.5*s,5.5*s))
    v={'_l':-1,'_r':1};p.fuss(sz,[v[sz]*hb,KN,0],9);p.fuss(fz,[v[fz]*hb,KN,frei],17,5)
    st=p.fz[sz][0];h=p.o('thigh'+sz);l=(np.linalg.norm(P0[gi['calf_l']]-P0[gi['thigh_l']])+np.linalg.norm(P0[gi['foot_l']]-P0[gi['calf_l']]))*.994
    p.schieb(np.array([0,st[1]+np.sqrt(l*l-(h[0]-st[0])**2-(h[2]-st[2])**2)-h[1],0]));p.beine({sz:.01,fz:.015});return p,s
def feuer(t):
    p,s=stehen(t,1,.19,.1);a=welle(t,5);rumpf(p,7,-5.5*s,-2*s,a);blick(p,5+1.2*welle(t,2,.3),1.5*welle(t,1,.6))
    # Glut 1,30 m vor ihm auf 0,56 m. Die Handflächen zeigen dorthin.
    for z,v,ort,ph in(('_l',-1,[-.160,1.11,.295],0),('_r',1,[.180,1.16,.270],.37)):
        o=np.array(ort)+[.010*welle(t,2,ph),.012*welle(t,3,ph)+.004*a,.012*welle(t,2,ph+.4)];c=p.o('upperarm'+z)
        p.kette('upperarm'+z,'lowerarm'+z,'hand'+z,o,c+np.array([v*.42,-.6,-.12]));zur=nor(np.array([0,.56,1.30])-o)
        p.hand(z,[v*.10,.62,.62],zur+np.array([v*-.05,0,0]));w=1.5*welle(t,3,ph);p.finger(z,[5+w,7+w,10+w,14+w],3)
    return p
def arme(t):
    p,s=stehen(t,-1,.20,.35);a=welle(t,5,.1);rumpf(p,2,-5.5*s,-2.5*s,a);blick(p,2+1.0*welle(t,2,.1),2.5*welle(t,1,.2))
    b=p.R[gi['spine_03']]@R0[gi['spine_03']].T;m=p.o('spine_03');u=lambda x,y,z:m+b@np.array([x,y,z])+np.array([0,0,.004*a])
    for z,v,o,pol,lang,fl in ARME:
        p.kette('upperarm'+z,'lowerarm'+z,'hand'+z,u(*o),p.o('upperarm'+z)+b@np.array(pol));p.hand(z,b@np.array(lang),b@np.array(fl))
    p.finger('_l',[14,16,18,20],-5,-12);p.finger('_r',[16,18,20,24],-4);return p
# rechter Unterarm liegt vorn, die rechte Hand auf dem linken Oberarm, die linke Hand unter dem rechten
ARME=[('_l',-1,(.095,-.078,.190),(-.45,-.35,.10),(.95,-.02,-.30),(-.25,-.05,-1)),('_r',1,(-.105,-.020,.270),(.45,-.35,.10),(-.88,.30,-.36),(-.35,0,-1))]
def hocke(t):
    p=Pose();a=welle(t,5,.2);y=.335;p.schieb(np.array([.012*welle(t,1),y-P0[gi['pelvis']][1]+.002*a,-.115+.006*welle(t,2,.3)]));p.dreh('pelvis',euler(14,2,1.5*welle(t,1)))
    p.fuss('_l',[-.115,KN,.02],14,38);p.fuss('_r',[.115,KN,-.03],16,42);p.beine({'_l':.20,'_r':.24},.6)
    rumpf(p,26,0,2*welle(t,1,.4),a);blick(p,3+welle(t,2,.5),2*welle(t,1,.1))
    for z,v in(('_l',-1),('_r',1)):
        k=p.o('calf'+z);o=np.array([v*.055,k[1]+.075+.004*a,k[2]+.165]);p.kette('upperarm'+z,'lowerarm'+z,'hand'+z,o,p.o('upperarm'+z)+np.array([v*.5,-.5,.0]));p.hand(z,[-v*.35,-.62,.62],[-v*.25,-.75,-.65]);p.finger(z,[10,13,16,20],2)
    return p
def sitz(t):
    """Sitzt auf einem Klotz (Sitzhöhe rund 0,43 m), Unterarme auf den Schenkeln, Hände hängen locker zwischen den Knien."""
    p=Pose();a=welle(t,5,.2);p.schieb(np.array([.006*welle(t,1),.545-P0[gi['pelvis']][1],-.30]));p.dreh('pelvis',euler(4,1.5,1.0*welle(t,1)))
    p.fuss('_l',[-.125,KN,.13],10);p.fuss('_r',[.12,KN,.05],14);p.beine({'_l':.10,'_r':.12},.6)
    rumpf(p,30+.8*welle(t,2,.2),-1.5*welle(t,1,.4),2,a);blick(p,3+welle(t,2,.5),2*welle(t,1,.1))
    for z,v in(('_l',-1),('_r',1)):
        k=p.o('calf'+z);o=np.array([v*.125,k[1]+(.105 if v<0 else .09)+.003*a,k[2]+(.10 if v<0 else .075)]);p.kette('upperarm'+z,'lowerarm'+z,'hand'+z,o,p.o('upperarm'+z)+np.array([v*.7,-.5,-.1]));p.hand(z,[-v*.22,-.80,.50],[-v*.80,-.25,-.50]);p.finger(z,[10,13,16,20],-4)
    return p
def stab(t):
    p,s=stehen(t,1,.18,.6);a=welle(t,5,.3);rumpf(p,3,-5.5*s,-2*s,a);blick(p,2+welle(t,2,.2),2*welle(t,1,.8))
    z='_r';h=gi['hand_r'];k=0;fr=30;R,_,P=starr(fr);rel=R[h].T@R[k];relp=R[h].T@(P[k]-P[h])
    # Finger genau wie im Bestand um den Stab, Stab fast senkrecht, Fuß fest am Boden
    o=np.array([.300,1.135+.002*a,.255]);p.kette('upperarm_r','lowerarm_r','hand_r',o,p.o('upperarm_r')+np.array([.35,-.6,-.1]))
    lang=R[k][:,1]*(1 if R[k][1,1]>0 else -1);kurs=nor((P[gi['thigh_r']]-P[gi['thigh_l']])*[1,0,1]);D=np.array([kurs,[0,1,0],np.cross(kurs,[0,1,0])]) # Quelle nach +z drehen
    H=D@R[h];l=D@lang;H=von(l,[-.045+.003*welle(t,1),1,-.035])@H;p.dreh('hand_r',H@p.R[h].T)
    for j in unter[h]:
        if j!=h:p.R[j]=p.R[h]@R[h].T@R[j];p.P[j]=p.P[h]+p.R[h]@(R[h].T@(P[j]-P[h]))
    p.drall('_r');p.stab=(p.R[h]@rel,p.P[h]+p.R[h]@relp)
    c=p.o('upperarm_l');o=c+np.array([-.10+.004*welle(t,2),-.465,.10+.006*welle(t,3,.1)]);p.kette('upperarm_l','lowerarm_l','hand_l',o,c+np.array([-.3,-.3,-.6]));p.hand('_l',[.06,-.97,.20],[.85,0,-.45]);p.finger('_l',[13,16,19,23],-5,-8);return p
def knie(t):
    """Kniet auf dem rechten Knie, linker Fuß vorn. Der Oberkörper beugt sich über die Schleife von 0 auf 40 Grad (Stoffprobe)."""
    p=Pose();lo=np.linalg.norm(P0[gi['calf_r']]-P0[gi['thigh_r']]);lu=np.linalg.norm(P0[gi['foot_r']]-P0[gi['calf_r']]);p.dreh('pelvis',euler(4,0,0));ky=.092
    p.schieb(np.array([0,ky+lo*.985-p.o('thigh_r')[1],-p.o('thigh_r')[2]]));p.fuss('_l',[-.12,KN,lo*.95],6);p.fuss('_r',[.11,KN,-lu*.98-.16],4,70);p.beine({'_l':.05,'_r':.0},.6)
    rumpf(p,40*t/(NB*TAKT));blick(p,25,0)
    for z,v in(('_l',-1),('_r',1)):
        c=p.o('upperarm'+z);p.kette('upperarm'+z,'lowerarm'+z,'hand'+z,c+np.array([-v*.03,-.22,.40]),c+np.array([v*.3,-.6,-.1]));p.hand(z,[-v*.2,.1,1],[-v*.8,-.6,0]);p.finger(z,[14,16,18,20],-4)
    return p
def beuge(t):
    """Stoffprobe: steht am Rad, beugt sich über die Schleife von 0 auf 70 Grad (Hüfte und Rücken je zur Hälfte), rechte Hand am Kasten."""
    n=70*t/(NB*TAKT);p=Pose();p.schieb(np.array([0,-.035,-.0022*n]));p.dreh('pelvis',euler(n*.5,0,0));p.fuss('_l',[-.10,KN,.08],8);p.fuss('_r',[.10,KN,-.06],10);p.beine({'_l':.02,'_r':.02});rumpf(p,n*.5);blick(p,min(45,15+n*.5),0)
    for z,v,o in(('_l',-1,(.04,-.42,.22)),('_r',1,(.06,-.12,.45))):
        c=p.o('upperarm'+z);p.kette('upperarm'+z,'lowerarm'+z,'hand'+z,c+np.array(o),c+np.array([v*.4,-.6,-.2]));p.hand(z,[-v*.1,.2 if v>0 else -.8,1],[0,-1,0] if v>0 else [.8,0,-.4]);p.finger(z,[12,14,16,18],-4)
    return p
def wink(t):
    """Stoffprobe: hebt den rechten Arm seitlich vorn von 0 (hängt) auf 170 Grad (senkrecht) über die Schleife; Schlüsselbein geht ab 60 Grad mit."""
    g=170*t/(NB*TAKT);p,s=stehen(0,-1,.19,.2);rumpf(p,0,-5.5*s,0);p.dreh('clavicle_r',euler(0,0,max(0,g-60)*.22));c=p.o('upperarm_r').copy();w=np.radians(g);r=np.array([np.sin(w)*.88,-np.cos(w),np.sin(w)*.47])
    p.kette('upperarm_r','lowerarm_r','hand_r',c+nor(r)*.50,c+np.array([.5,-.3,-.2]));l=nor(p.o('hand_r')-p.o('lowerarm_r'));p.hand('_r',l,[0,0,1] if g>45 else [-1,0,0]);p.finger('_r',[8,9,10,12],3)
    p.kette('upperarm_l','lowerarm_l','hand_l',p.o('upperarm_l')+np.array([-.10,-.465,.08]),p.o('upperarm_l')+np.array([-.3,-.3,-.6]));p.hand('_l',[.06,-.97,.2],[.85,0,-.45]);p.finger('_l',[13,16,19,23],-5);return p
def matrizen(p):
    R,P=p.R.copy(),p.P.copy();k=gi['head']
    for j in range(NG): # Hut, Bart, Ohrringe, Kiefer: Lage am Kopf aus dem Bestand
        if j==0:continue
        if GL[j] in('mandible','drop_l','drop_r') or EL[j]<0 and GL[j] not in('Root',):
            R[j]=p.R[k]@Rq[k].T@Rq[j];P[j]=p.P[k]+p.R[k]@(Rq[k].T@(Pq[j]-Pq[k]))
    if hasattr(p,'stab'):R[0],P[0]=p.stab
    else:R[0],P[0]=np.eye(3),np.array([0,-50,0.])
    r=gi['Root'];R[r]=R0[r];P[r]=0
    M=np.zeros((NG,3,4));M[:,:,:3]=np.einsum('ij,njk->nik',SG,R)*100*sk[:,None,None];M[:,:,3]=P@SG;return M
if __name__=='__main__':
    fn={'feuer':feuer,'arme':arme,'hocke':hocke,'sitz':sitz,'stab':stab,'knie':knie,'beuge':beuge,'wink':wink}[ART];A=np.zeros((NB,NG,3,4),'<f4');tw=[];kn=0
    for f in range(NB):p=fn(f*TAKT);A[f]=matrizen(p);tw.append(list(getattr(p,'tw',{}).values()));kn=max(kn,getattr(p,'knapp',0))
    d=np.linalg.norm(np.diff(np.concatenate([A,A[:1]])[...,3],axis=0),axis=2).max();print(ART,'größter Schritt je Bild samt Schleifenende %.1f mm | Handdrehung %s Grad | nicht erreicht %.1f mm'%(1000*d,np.round(np.max(np.abs(tw),0)),1000*kn))
    x=lambda g:A[...,gi[g],:,3];print('Knöchel quer %.3f längs %.3f m | Knie quer %.3f m'%(abs(x('foot_l')[:,0]-x('foot_r')[:,0]).mean(),abs(x('foot_l')[:,2]-x('foot_r')[:,2]).mean(),abs(x('calf_l')[:,0]-x('calf_r')[:,0]).mean()))
    lid=np.zeros(NB)
    for t in {'feuer':(2.1,5.7,8.4,13.2,17.6),'arme':(1.3,6.2,9.1,14.4,18.3),'sitz':(2.6,6.9,11.1,16.8),'hocke':(3.0,7.3,11.8,16.1),'stab':(1.8,4.9,10.2,15.0,18.8)}.get(ART,()):
        f=np.arange(NB)*TAKT-t;lid=np.maximum(lid,np.clip(np.where(f<0,1+f/.10,1-f/.17),0,1))
    st=[s for s in range(4) if os.path.isdir(FI+'/stufe%d'%s)]
    for s in st:
        g,te,_,nb=kopf(FI+'/stufe%d'%s);assert g==GL and nb==NB;b=np.fromfile(FI+'/stufe%d/bilder.bin'%s,'u1').reshape(NB,-1);o=np.empty_like(b);o[:,:8]=0;o[:,8:8+NG*48]=A.reshape(NB,-1).view('u1');pos=8+NG*48
        for k,x in enumerate(te):
            fo=list(netz(FI+'/stufe%d/netz-%02d.bin'%(s,k))['form']);n=len(fo);o[:,pos]=1;w=b[:,pos+1:pos+1+4*n].copy().view('<f4').reshape(NB,n);v=np.tile(np.median(w[30:120],0),(NB,1)) if n else w
            for j,nm in enumerate(fo):
                if nm.startswith('Lidschluss'):v[:,j]=v[:,j]+(100-v[:,j])*lid
                if nm.startswith(('Kiefer','Mundbreit','Mundrund')):v[:,j]=0
            if n:o[:,pos+1:pos+1+4*n]=v.astype('<f4').copy().view('u1').reshape(NB,-1)
            pos+=1+4*n
        assert pos==b.shape[1];os.makedirs(ZI+'/stufe%d'%s,exist_ok=True);o.tofile(ZI+'/stufe%d/bilder.bin'%s)
    print('geschrieben',st)
