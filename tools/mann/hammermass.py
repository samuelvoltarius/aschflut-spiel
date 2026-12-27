# python hammermass.py POSEN.npz HAMMER.bytes   Bodenabstand des Hammers und Eindringen in den Koerper (cm), je Pose
import sys,json,struct,numpy as np
d=np.load(sys.argv[1]);b=open(sys.argv[2],'rb').read();n=struct.unpack_from('<i',b)[0];t=json.loads(b[4:4+n])['stufen'][1]['teile'][0];o=4+n+t['versatz']
hp=np.frombuffer(b,'<f4',15*t['ecken'],o).reshape(-1,15)[:,:3].astype(float);print('Hammer min/max',hp.min(0).round(3),hp.max(0).round(3))
T={k[1:]:d[k] for k in d.files if k[0]=='p'}
for i,na in enumerate(d['namen']):
    M=d['hammer'][i];w=hp@M[:,:3].T+M[:,3];z=[f"{na:16s} Boden {w[:,1].min()*100:6.1f}"]
    for k in('Wams_Hose_Stiefel','Gesicht_und_Haende','Wickelkragen'):
        q=(T[k][i]-M[:,3])@M[:,:3]                      # Koerper im Hammerraum
        if k=='Gesicht_und_Haende':q=q[T[k][i][:,1]>T['Wickelkragen'][i][:,1].mean()+.03] if 1 else q;q=q[np.linalg.norm(q-[0,-.05,0],axis=1)>.22]
        s=(q[:,1]>-.2)&(q[:,1]<.47);r=np.hypot(q[s,0],q[s,2]);kopf=((q>hp[hp[:,1]>.47].min(0))&(q<hp.max(0))).all(1).sum()
        z.append(f"{k[:7]} Achse {r.min()*100 if s.any() else 99:5.1f} im Kopf {kopf}")
    print(' | '.join(z))
