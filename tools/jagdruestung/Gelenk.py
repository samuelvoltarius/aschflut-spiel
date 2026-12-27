"""Kinematic envelopes for shoulder and hip. Cloth and hair are not modelled."""
from Sichtprobe import *
from scipy.spatial import cKDTree
def pruefe(p):
    clips=['stab','klinge','bogen','hand','gehen','laufen','sprung']
    arr=np.vstack([p.clip(key) for key in clips])
    print(p.id,len(arr),'frames, minimum mm: upper arm (approx. surface), head + neck joint')
    for s in [-1,1]:
        def joint(j):return arr[:,p.names.index(j+('_r' if s>0 else '_l')),:3]*1000
        a=joint('upperarm')
        b=joint('lowerarm')-a
        kopf=arr[:,p.names.index('head'),:3]*1000
        nacken=arr[:,p.names.index('neck_01'),:3]*1000
        for j in [1,5]:
            off,q=p.rahmen(arr,j,s)
            x=q.inv().apply(a-off)*[s,1,1]
            d=q.inv().apply(b)*[s,1,1]
            seg=np.linspace(.15,.83,18)
            m=x[:,None,:]+seg[None,:,None]*d[:,None,:]
            for f in ([0] if j==1 else range(3)):
                tree=cKDTree(parts[p.id,f,3,j][0])
                arm=tree.query(m,workers=2)[0]-(55-11*seg)
                head=tree.query(q.inv().apply(kopf-off)*[s,1,1])[0]
                neck=tree.query(q.inv().apply(nacken-off)*[s,1,1])[0]
                print(s,'cap' if j==1 else 'crest',f,np.round([arm.min(),head.min(),neck.min()],2))
                # Check the modelled envelope only. These are geometric
                # regression limits for these particular action samples.
                assert arm.min()>=0 and head.min()>100 and neck.min()>63
        off,q=p.rahmen(arr,8,s)
        def segment(v,w,lo,hi,r1,r2):
            u=np.linspace(lo,hi,16)[None,:,None]
            a=q.inv().apply(joint(v)-off)*[s,1,1]
            b=q.inv().apply(joint(w)-off)*[s,1,1]
            return a[:,None,:]+u*(b-a)[:,None,:],np.linspace(r1,r2,16)
        hand,hr=segment('hand','lowerarm',0,.89,42,61)
        bein,br=segment('thigh','calf',.02,.37,104+8*p.id,96+9*p.id)
        tree=cKDTree(np.vstack([parts[p.id,f,3,8][0] for f in range(3)]))
        arm=(tree.query(hand,workers=2)[0]-hr).min()
        knie=(tree.query(bein,workers=2)[0]-br).min()
        print(s,'hip plate vs forearm and thigh (approx. surfaces)',np.round([arm,knie],2))
        assert arm>=4 and knie>=7
if __name__=='__main__':
    read()
    for i in range(3):pruefe(Probe(i))
