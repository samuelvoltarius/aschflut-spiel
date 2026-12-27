# python uebertragen.py KLEIDER M2M_ORDNER ZIEL   legt freie Bewegungen (CC0, Mesh2Motion; nur Gelenkdrehungen) auf unser Skelett.
# Ergebnis Frei1.json/Frei'+ID+'.bin im Aufbau von Pflege1 (787 Werte je Bild, 102 Gelenke x 7, 64 Formen, 9 Werte).
import json,sys,os,numpy as np
from scipy.spatial.transform import Rotation as R,Slerp
P,Q,ZIEL=sys.argv[1:4];ID=sys.argv[4] if len(sys.argv)>4 else "0" # Dorfleute rechnen ihre Pose auf Skelett 0
m=json.load(open(P+'/Person'+ID+'.json',encoding='utf-8-sig'));N=m['names'];nr={n:i for i,n in enumerate(N)};el=[nr.get(p,-1) for p in m['parents']]
rest=np.array(m['rest'],float).reshape(-1,3);tanz=np.fromfile(P+'/Tanz'+ID+'.bin','<f4')
def tiefe(i):return 0 if el[i]<0 else 1+tiefe(el[i])
folge=sorted(range(len(N)),key=tiefe)
def clip(n):c=next(c for c in m['clips'] if c['name']==n);return tanz[c['offset']:c['offset']+c['count']*c['length']].reshape(c['count'],c['length']).astype(float),c
U=np.array([[-1,0,0],[0,0,1],[0,-1,0]],float) # Blender (Nase -y, links +x) nach Unity (Nase +z, links -x)
def rahmen(d,s):d=d/np.linalg.norm(d);s=s-d*(s@d);s/=np.linalg.norm(s);return np.stack([d,s,np.cross(d,s)],1)
def kurz(a,b):
    a=a/np.linalg.norm(a);b=b/np.linalg.norm(b);x=np.cross(a,b);s=np.linalg.norm(x);w=np.arctan2(s,a@b);return R.from_rotvec(x/s*w if s>1e-9 else x)
ruhe,_=clip('ruhe')
def fk(D,becken):
    p=np.zeros((len(N),3));p[nr['Root']]=rest[nr['Root']]
    for i in folge:
        if N[i]=='pelvis':p[i]=becken
        elif el[i]>=0:p[i]=p[el[i]]+D[el[i]].apply(rest[i]-rest[el[i]])
    return p
def lade(n):
    q=json.load(open(f'{Q}/{n}.json'));G=q['gelenke'];g={x:i for i,x in enumerate(G)}
    r0=np.array([x[0] for x in q['rest']])@U.T;M0=np.array([x[1] for x in q['rest']])
    p=np.array([[y[0] for y in b] for b in q['bilder']])@U.T;M=np.array([[y[1] for y in b] for b in q['bilder']])
    D=np.einsum('ab,tnbc,ndc,de->tnae',U,M,M0,U.T);return g,r0,p,D
def uebertrage(n):
    g,r0,p,D=lade(n);A={}
    def o(x):return rest[nr[x]]
    def s(x):return r0[g[x]]
    for x in('pelvis','spine_01','spine_02','spine_03','neck_01','head','clavicle_l','clavicle_r'):A[x]=R.identity()
    for z in'lr':
        v=np.array([0,0,1.]);u=o('lowerarm_'+z)-o('upperarm_'+z);f=o('hand_'+z)-o('lowerarm_'+z);nn=np.cross(u,f)
        su=s('lowerarm_'+z)-s('upperarm_'+z);sf=s('hand_'+z)-s('lowerarm_'+z)
        A['upperarm_'+z]=R.from_matrix(rahmen(su,np.cross(su,v))@rahmen(u,nn).T);A['lowerarm_'+z]=R.from_matrix(rahmen(sf,np.cross(sf,v))@rahmen(f,nn).T)
        h=lambda F:rahmen(F('middle_01_'+z)-F('hand_'+z),F('pinky_01_'+z)-F('index_01_'+z));A['hand_'+z]=R.from_matrix(h(s)@h(o).T)
        for k in('thumb','index','middle','ring','pinky'):
            for j in(1,2,3):
                a,b=(j,j+1) if j<3 else(2,3);na,nb=f'{k}_0{a}_{z}',f'{k}_0{b}_{z}';A[f'{k}_0{j}_{z}']=kurz(A['hand_'+z].apply(o(nb)-o(na)),s(nb)-s(na))*A['hand_'+z]
        for a,b in(('thigh_','calf_'),('calf_','foot_')):A[a+z]=R.from_matrix(rahmen(s(b+z)-s(a+z),v)@rahmen(o(b+z)-o(a+z),v).T)
        # Fuß: Unser Ruhemaß steht auf Zehen. Flach heißt hier: so, wie der Fuß im Ruheclip steht, gerade nach vorn gedreht.
        F=R.from_quat(ruhe[0,7*nr['foot_'+z]+3:7*nr['foot_'+z]+7]);d=F.apply(o('ball_'+z)-o('foot_'+z));sd=s('ball_'+z)-s('foot_'+z)
        A['foot_'+z]=R.from_rotvec([0,np.arctan2(sd[0],sd[2])-np.arctan2(d[0],d[2]),0])*F
        B=R.from_quat(ruhe[0,7*nr['ball_'+z]+3:7*nr['ball_'+z]+7]);A['ball_'+z]=R.from_rotvec([0,np.arctan2(sd[0],sd[2])-np.arctan2(d[0],d[2]),0])*B
    lang=lambda F:np.linalg.norm(F('calf_l')-F('thigh_l'))+np.linalg.norm(F('foot_l')-F('calf_l'));mass=lang(o)/lang(s)
    T=len(p);DD=np.zeros((T,len(N),4));PP=np.zeros((T,len(N),3))
    for t in range(T):
        d=[R.identity()]*len(N)
        for i in folge:
            x=N[i]
            if x in A:d[i]=R.from_matrix(D[t,g[x]])*A[x]
            elif el[i]>=0:d[i]=d[el[i]]
        for z in'lr':
            i,h=nr['fore_twist_'+z],nr['hand_'+z];ua=nr['lowerarm_'+z];ax=d[ua].apply(rest[h]-rest[ua]);ax/=np.linalg.norm(ax);q=(d[h]*d[ua].inv()).as_quat();w=2*np.arctan2(q[:3]@ax,q[3]);w=(w+np.pi)%(2*np.pi)-np.pi;d[i]=R.from_rotvec(ax*w*.56)*d[ua]
        b=o('pelvis')+(p[t,g['pelvis']]-s('pelvis'))*mass;
        if n=='walk-carry':my=o('pelvis')[1]+(p[:-1,g['pelvis'],1].mean()-s('pelvis')[1])*mass;b[1]=my+.4*(b[1]-my) # die Vorlage wippt 12 cm
        PP[t]=fk(d,b);DD[t]=[x.as_quat() for x in d]
    return PP,DD,p,g,mass
def zwei(P,D,z,ziel,dreh):
    """Zwei-Knochen-Löser für ein Bein eines Bildes: Knöchel auf ziel, Knie bleibt in seiner Ebene, Fuß behält dreh."""
    a,b,c=nr['thigh_'+z],nr['calf_'+z],nr['foot_'+z];l1=np.linalg.norm(rest[b]-rest[a]);l2=np.linalg.norm(rest[c]-rest[b]);v=ziel-P[a];d=min(np.linalg.norm(v),(l1+l2)*.9995);v/=np.linalg.norm(v)
    k=P[b]-P[a];k-=v*(k@v);k/=np.linalg.norm(k);x=(l1*l1-l2*l2+d*d)/(2*d);h=np.sqrt(max(0,l1*l1-x*x));kn=P[a]+v*x+k*h;fu=P[a]+v*d
    o1=kurz(P[b]-P[a],kn-P[a])*R.from_quat(D[a]);o2=kurz(P[c]-P[b],fu-kn)*R.from_quat(D[b]);return o1,o2
STRECK={'walk-relaxed':.978,'walk-carry':.955}
GRUND=-.0513;FERSE=np.array([0,-.0513-.075,-.045]) # Höhe des Ballengelenks im flachen Stand; Fersenpunkt ab Knöchel im flachen Fuß
def boden(PP,DD,n,takt,gang):
    """Füße: Berührpunkt liegt auf dem Boden und steht still (im Stand) oder wandert mit fester Geschwindigkeit nach hinten (Gang). Gibt die Geschwindigkeit in m/s."""
    T=len(PP)-1;ruhF={};KP={}
    for z in'lr':
        F=R.from_quat(DD[:,nr['foot_'+z]]);Fflach=R.from_quat(ruhe[0,7*nr['foot_'+z]+3:7*nr['foot_'+z]+7]);d=Fflach.apply(rest[nr['ball_'+z]]-rest[nr['foot_'+z]]);g=np.arctan2(d[0],d[2])
        fers=F.apply((Fflach.inv()*R.from_rotvec([0,g,0])).apply(FERSE));KP[z]=(PP[:,nr['ball_'+z]],PP[:,nr['foot_'+z]]+fers)
    tief={z:np.minimum(KP[z][0][:,1],KP[z][1][:,1])-GRUND for z in'lr'};off=min(t.min() for t in tief.values())
    steht={z:(tief[z]-off)<(.035 if gang else 9) for z in'lr'}
    if gang: # tiefster Fuß trägt; Doppelstand nur, wenn beide fast am Boden sind
        for z in'lr':steht[z]=(tief[z]-off)<.028
    V=[]
    for z in'lr':
        for t in range(T):
            if steht[z][t] and steht[z][t+1]:
                b=0 if KP[z][0][t,1]+KP[z][0][t+1,1]<=KP[z][1][t,1]+KP[z][1][t+1,1] else 1;V.append((KP[z][b][t+1]-KP[z][b][t])[2])
    v=np.median(V) if gang else 0;rutsch0=np.abs(np.array(V)-v).max()
    CC={}
    for z in'lr':
        c=np.zeros((T,3));ok=steht[z][:T];
        start=next((t for t in range(T) if ok[t] and not ok[t-1]),0);s_=np.zeros(3);seg=[]
        for k in range(T):
            t=(start+k)%T
            if not ok[t]:break
            c[t]=s_;seg.append(t);u=t+1;b=0 if KP[z][0][t,1]+KP[z][0][u,1]<=KP[z][1][t,1]+KP[z][1][u,1] else 1;w=KP[z][b][u]-KP[z][b][t];s_=s_-np.array([w[0],0,w[2]-v])
        # Fehler mittig verteilen, im Schwung weich zurück
        m_=c[seg].mean(0);c[seg]-=m_
        for t in seg:c[t,1]=-tief[z][t]
        L=T-len(seg);a,e=c[seg[-1]].copy(),c[seg[0]].copy()
        for k in range(L):
            t=(seg[-1]+1+k)%T;x=(k+1)/(L+1);x=x*x*(3-2*x);c[t]=a*(1-x)+e*x
        CC[z]=np.vstack([c,c[:1]])
    # Die Vorlage schleicht mit weichen Knien. Das Becken steigt über dem Standbein, bis es fast gestreckt ist; die Fußziele bleiben.
    ZF={z:PP[:,nr['foot_'+z]]+CC[z] for z in'lr'}
    if gang:
        L=np.full(T,np.nan)
        for z in'lr':
            a,b,c_=nr['thigh_'+z],nr['calf_'+z],nr['foot_'+z];l=(np.linalg.norm(rest[b]-rest[a])+np.linalg.norm(rest[c_]-rest[b]))*STRECK[n]
            for t in range(T):
                if steht[z][t]:d=ZF[z][t]-PP[t,a];h=d[1]+np.sqrt(max(0,l*l-d[0]**2-d[2]**2));L[t]=np.nanmin([L[t],h])
        i=np.flatnonzero(~np.isnan(L));L=np.interp(np.arange(T),np.r_[i-T,i,i+T],np.r_[L[i],L[i],L[i]]);L=np.maximum(L,-.01)
        w=np.exp(-np.arange(-6,7)**2/(2*2.2**2));w/=w.sum();L=sum(w[k+6]*np.roll(L,k) for k in range(-6,7));PP[:,:,1]+=np.r_[L,L[:1]][:,None];print(n,'Becken gehoben %.3f..%.3f m'%(L.min(),L.max()))
    for z in'lr':
        for t in range(T+1):
            i_=nr['foot_'+z];ziel=ZF[z][t];o1,o2=zwei(PP[t],DD[t],z,ziel,None)
            alt={x:R.from_quat(DD[t,nr[x+'_'+z]]) for x in('thigh','calf')};fuss=R.from_quat(DD[t,i_])
            for j in range(len(N)):
                if N[j] in('thigh_'+z,'thigh_twist_'+z,'fold_'+z):DD[t,j]=o1.as_quat()
                elif N[j] in('calf_'+z,'calf_twist_'+z):DD[t,j]=o2.as_quat()
    for t in range(T+1):PP[t]=fk([R.from_quat(q) for q in DD[t]],PP[t,nr['pelvis']])
    return -v*24,rutsch0,steht
# Hammer in der rechten Hand, gleiche Maße wie in Spiel/Freihammer.cs: Kopfmitte .27 m über der Griffmitte, Bahn .055 m davor.
KOPF,BAHN=.27,.055;SCHLAG=np.array([.02,.92,.60]);TREFFER=15
ruhkopf=ruhe[0,7*nr['head']+3:7*nr['head']+7];SCHAEDEL,SCHAEDELR=np.array([0,.105,.015]),np.array([.080,.125,.102])
def abstand(p,kopf,kd):
    """Abstand der nächsten Hammerkopfecke vom Schädel (Ellipsoid) in m, grob über die Normale."""
    q=kd.inv().apply(p-kopf)-SCHAEDEL;l=np.linalg.norm(q/SCHAEDELR,axis=-1);return (np.linalg.norm(q,axis=-1)*(1-1/l)).min()
def haemmern(PP,DD):
    """Ein Schlag je Durchlauf, 48 Bilder: Bahn trifft flach auf das Werkstück, kurzer Rückprall, Ausholen seitlich am Kopf vorbei. Linke Faust hält die Stange."""
    n0=len(PP)-1;T=2*n0;P=np.zeros((T+1,len(N),3));D=np.zeros((T+1,len(N),4))
    for k in range(T+1):
        i=min(k//2,n0-1);f=k/2-i;a,b=DD[i],DD[i+1];b=np.where((a*b).sum(1,keepdims=True)<0,-b,b);d=a*(1-f)+b*f;D[k]=d/np.linalg.norm(d,axis=1,keepdims=True);P[k]=PP[i]*(1-f)+PP[i+1]*f
    def griff(k,z):
        a=P[k,nr['index_01_'+z]]-P[k,nr['pinky_01_'+z]];a/=np.linalg.norm(a);m=P[k,nr['middle_01_'+z]];l=m-P[k,nr['hand_'+z]];l-=a*(l@a);l/=np.linalg.norm(l)
        return (m+P[k,nr['middle_02_'+z]]+P[k,nr['middle_03_'+z]]+P[k,nr['thumb_02_'+z]])/4,R.from_matrix(np.stack([np.cross(a,l),a,l],1))
    inv=[R.from_quat(D[0,nr['hand_'+z]]).inv() for z in'rl'];g=[griff(0,z) for z in'rl'];op=[inv[i].apply(g[i][0]-P[0,nr['hand_'+z]]) for i,z in enumerate('rl')];oq=[inv[i]*g[i][1] for i in(0,1)]
    H=nr['hand_r'];hq=[R.from_quat(D[k,H])*oq[0] for k in range(T+1)];hp=np.array([P[k,H]+R.from_quat(D[k,H]).apply(op[0])+hq[k].apply([0,KOPF,0]) for k in range(T+1)]) # Kopfmitte
    weich=lambda x:(lambda x:x*x*(3-2*x))(np.clip(x,0,1))
    stiel=np.array([-.22,.05,1.]);stiel/=np.linalg.norm(stiel);ab=np.array([0,-1,0.]);ab-=stiel*(stiel@ab);ab/=np.linalg.norm(ab);sq=R.from_matrix(np.stack([np.cross(stiel,ab),stiel,ab],1));sp=SCHLAG-sq.apply([0,0,BAHN])
    ruck=lambda t:.050*np.sin(np.pi*min(t/.19,1)*.5)if t<.095 else .050-.022*weich((t-.095)/.10)
    seit=np.zeros(T+1)
    for lauf in range(40): # Ausholen so weit zur Seite, dass der Hammerkopf 12 cm vom Schädel bleibt
        zp=[];zq=[]
        for k in range(T+1):
            kk=k%T;h=weich((hp[kk,1]-1.20)/.35);p=hp[kk]+np.array([seit[kk]*h,0,0])
            if kk<=TREFFER:w=np.clip((kk-8)/(TREFFER-8.),0,1)**2;p=p*(1-w)+sp*w;q=R.from_quat([hq[kk].as_quat(),sq.as_quat()])
            else:
                w=1-weich((kk-24)/12.);p=p*(1-w)+(sp+np.array([0,ruck((kk-TREFFER)/48*1.15),0]))*w;q=R.from_quat([hq[kk].as_quat(),sq.as_quat()])
            q=R.from_rotvec((q[1]*q[0].inv()).as_rotvec()*w)*q[0];zp.append(p);zq.append(q)
        eck=np.array([[x,y,z] for x in(-.021,.021) for y in(-.021,.021) for z in(-.055,.055)]);nah=np.array([abstand(zp[k]+zq[k].apply(eck),P[k,nr['head']],R.from_quat(D[k,nr['head']])*R.from_quat(ruhkopf).inv()) for k in range(T+1)])
        if nah.min()>=.12:break
        for k in np.flatnonzero(nah<.125):x=np.abs((np.arange(T+1)-k+T//2)%T-T//2);seit=np.maximum(seit,(seit[k]+.010)*np.exp(-(x/11.)**2))
    # Linke Faust an der Stange, die Stange liegt auf der Bahn des Ambosses.
    st=np.array([.42,-.035,.90]);st/=np.linalg.norm(st);lp=SCHLAG-st*.36-np.array([0,.014,0])
    unter=[[],[]]
    for s_,z in enumerate('rl'):
        for j in range(len(N)):
            i=j;w=None
            while i>=0 and w is None:w={'hand_'+z:2,'lowerarm_'+z:1,'upperarm_'+z:0}.get(N[i]);i=el[i]
            unter[s_].append(w)
    fehl=0;Pn=P.copy()
    for k in range(T+1):
        for s_,z in enumerate('rl'):
            a,b,c=(nr[x+z] for x in('upperarm_','lowerarm_','hand_'))
            if s_==0:hd=zq[k]*oq[0].inv();ziel=zp[k]-zq[k].apply([0,KOPF,0])-hd.apply(op[0])
            else:
                q0=R.from_quat(D[k,c])*oq[1];hd=kurz(q0.apply([0,1,0]),st)*R.from_quat(D[k,c]);ziel=lp-hd.apply(op[1])
            v=ziel-P[k,a];l1=np.linalg.norm(rest[b]-rest[a]);l2=np.linalg.norm(rest[c]-rest[b]);r_=np.linalg.norm(v);d=min(r_,(l1+l2)*.995);fehl=max(fehl,r_-d);v/=r_
            q=P[k,b]-P[k,a];q-=v*(q@v);q/=np.linalg.norm(q);x=(l1*l1-l2*l2+d*d)/(2*d);kn=P[k,a]+v*x+q*np.sqrt(max(0,l1*l1-x*x));ha=P[k,a]+v*d
            o=[kurz(P[k,b]-P[k,a],kn-P[k,a]),kurz(P[k,c]-P[k,b],ha-kn),hd*R.from_quat(D[k,c]).inv()];alt=D[k].copy()
            for j in range(len(N)):
                if unter[s_][j] is not None:D[k,j]=(o[unter[s_][j]]*R.from_quat(alt[j])).as_quat()
            ax=(ha-kn)/np.linalg.norm(ha-kn);q=(R.from_quat(D[k,c])*R.from_quat(D[k,b]).inv()).as_quat();w=2*np.arctan2(q[:3]@ax,q[3]);w=(w+np.pi)%(2*np.pi)-np.pi;D[k,nr['fore_twist_'+z]]=(R.from_rotvec(ax*w*.56)*R.from_quat(D[k,b])).as_quat()
        Pn[k]=fk([R.from_quat(q) for q in D[k]],P[k,nr['pelvis']])
    kopf=np.array(zp);bahn=np.array([zp[k]+zq[k].apply([0,0,BAHN]) for k in range(T+1)])
    print('Hammer: Bahn trifft Bild',int(bahn[:-1,1].argmin()),np.round(bahn[TREFFER],3),'Schädelabstand %.3f m'%nah.min(),'Armlänge fehlt %.1f mm'%(1000*fehl),'seitlich %.2f'%seit.max(),'Höhe',np.round(bahn[8:30,1],3))
    return Pn,D
if __name__=='__main__':
    GANG={'walk-relaxed':1,'walk-carry':1};clips=[];roh=[];ab=0;kopfform=ruhe[:,714:].mean(0);kopfform[64:]=0
    for n in['idle-foldarms','idle-talking','idle-listening','walk-relaxed','walk-carry','hammering']:
        PP,DD,p,g,mass=uebertrage(n);tempo,r0,st=boden(PP,DD,n,24,n in GANG);T=len(PP)
        if n=='hammering':PP,DD=haemmern(PP,DD);T=len(PP);st={z:np.ones(T,bool) for z in'lr'}
        # Kontrolle nach dem Lösen
        rest_=[]
        for z in'lr':
            b=PP[:,nr['ball_'+z]]
            for t in range(T-1):
                if st[z][t] and st[z][t+1] and max(b[t,1],b[t+1,1])<GRUND+.004:rest_.append(np.hypot(b[t+1,0]-b[t,0],b[t+1,2]-b[t,2]+tempo/24))
        dauer=1.15 if n=='hammering' else (T-1)/24;
        if n in GANG:dauer*=tempo/1.18 # Gangzeit läuft bei 1,18 m/s in Echtzeit
        h=PP[:,nr['hand_r']]-PP[:,nr['hand_l']];print(n,'Bilder',T,'Tempo %.2f m/s'%tempo,'Dauer %.2f'%dauer,'Rutschen vorher %.1f mm, Ballen nachher %.1f mm je Bild'%(1000*r0,1000*max(rest_)if rest_ else -1),'Becken y %.3f..%.3f'%(PP[:,nr['pelvis'],1].min(),PP[:,nr['pelvis'],1].max()),'Handabstand %.3f..%.3f'%(np.linalg.norm(h,axis=1).min(),np.linalg.norm(h,axis=1).max()),'endlich',np.isfinite(PP).all()and np.isfinite(DD).all())
        x=np.zeros((T,787),'<f4');x[:,:714]=np.concatenate([PP,DD],2).reshape(T,-1);x[:,714:]=kopfform
        clips.append(dict(name='frei_'+n,count=T,length=787,offset=ab,duration=dauer));ab+=x.size;roh.append(x)
    json.dump(dict(pads=[],clips=clips),open(ZIEL+'/Frei'+ID+'.json','w'));np.concatenate(roh).tofile(ZIEL+'/Frei'+ID+'.bin');print('Datei',ab*4,'Byte')
