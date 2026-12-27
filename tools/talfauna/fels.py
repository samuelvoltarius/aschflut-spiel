"""Prüft die Flugbahnen mit den echten Transformationsketten und festen Weltdreiecken."""
from kontakt import *
from platz import D,json
from scipy.spatial import cKDTree

def steine():
    w=json.loads((D/'Welt2.json').read_text('utf-8-sig'))
    datei=np.memmap(D/'Welt2.bin',mode='r',dtype='u1')
    mat=[];teile=[];namen=[]
    for o in w['objects']:
        ort=np.array(o['v'])
        m=np.identity(4)
        m[:3,:3]=Rotation.from_quat(ort[3:7]).as_matrix()*ort[7:]
        m[:3,3]=ort[:3]
        if o['parent']>=0:m=mat[o['parent']]@m
        mat.append(m)
        if o['mesh']<0 or w['materials'][o['mat']]['tag'] not in (0,1,5):continue
        g=w['geos'][o['mesh']]
        start=g['offset'];ende=start+36*g['count']
        p=datei[start:ende].view('<f4').reshape(-1,9)[:,:3]
        p=p@m[:3,:3].T+m[:3,3]
        if np.any(p.min(0)>v(15,9,-30)) or np.any(p.max(0)<v(-12,3,-58)):continue
        ix=datei[ende:ende+4*g['indices']].view('<i4').reshape(-1,3)
        dreieck=p[ix]
        nah=~np.any((dreieck.min(1)>v(15,9,-30))|(dreieck.max(1)<v(-12,3,-58)),axis=1)
        teile.append(dreieck[nah]);namen.extend([(o['label'] or w['materials'][o['mat']]['name'])]*int(nah.sum()))
    baum=np.vstack(teile)
    return baum.min(1),baum.max(1),np.array(namen),baum

def kreuzung(tier,fest):
    a,b,c=fest
    r,s,t=tier.transpose(1,0,2)
    e,f,k=b-a,c-b,a-c
    i,j,l=s-r,t-s,r-t
    achsen=[np.broadcast_to(np.cross(e,f),r.shape),np.cross(i,j)]
    achsen.extend(np.cross(x,y) for x in (e,f,k) for y in (i,j,l))
    for achse in achsen:
        ti=(tier*achse[:,None,:]).sum(2)
        fe=achse@fest.T
        getrennt=(ti.max(1)<fe.min(1)-1.e-12)|(fe.max(1)<ti.min(1)-1.e-12)
        if getrennt.all():return False
        forderung=~getrennt if achse is achsen[0] else forderung & ~getrennt
        if not forderung.any():return False
    return forderung.any()

def messen():
    mini,maxi,namen,welt=steine();print(len(namen),'Dreiecke')
    top=defaultdict(list)
    netz,probe=lesen()
    satz=(0,1,2,12,13)
    for nr in satz:
        for i,pose in enumerate(probe[nr]):
            art,info,g=pose
            if info[6]<.005 or art==0 and info[7]<.31:continue
            p,*rest,idx=form(netz[art,0],pose,True)
            a,b=p.min(0),p.max(0)
            d=np.linalg.norm(np.maximum(0,np.maximum(mini-b,a-maxi)),axis=1)
            if d.min()==0.:
                dreiecke=p[idx]
                klein=dreiecke.min(1);gross=dreiecke.max(1)
                for j in np.nonzero(d==0)[0]:
                    mask=~np.any((klein>maxi[j])|(gross<mini[j]),axis=1)
                    if mask.any() and kreuzung(dreiecke[mask],welt[j]):
                        print('Treffer',nr,round(float(info[0]),3),namen[j],welt[j].mean(0).round(2))
                        break
            top[nr].append((round(d.min(),5),round(float(info[0]),3),namen[d.argmin()]))
    for k in top:print(k,'AABB-Minima',sorted(top[k])[:3],len(top[k]),'Posen')
    eng=[]
    for i,pose in enumerate(probe[0]):
        for a,b in [(0,1),(0,2),(1,2)]:
            p0,p1=probe[a][i],probe[b][i]
            if np.linalg.norm(p0[1][1:4]-p1[1][1:4])>1.82 or max(p0[1][7],p1[1][7])<.31:continue
            q=form(netz[0,0],p0,True)[0]
            r=form(netz[0,0],p1,True)[0]
            d=cKDTree(q).query(r,distance_upper_bound=.113)[0]
            eng.append((d.min(),round(float(p0[1][0]),3),a,b))
    print('Kleinste Abstände zwischen Raben',sorted(eng)[:5])
if __name__=='__main__':messen()
