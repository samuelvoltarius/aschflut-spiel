# python pruefnetz.py NEU ALT SCHLUESSEL.json HAMMER.bytes ZIEL.npz   Neues Netz in Haltungen, Hammerposen und Gesichtsformen
import sys;a=sys.argv;NEU,ALT,KEY,HAM,ZIEL=a[1:6];sys.argv=[a[0],ALT,ZIEL,HAM]
from hammer import *
T=json.load(open(KEY));n=Mensch(NEU);nr=[I.get(g,-1) for g in n.gelenk];print('Gelenke',len(n.gelenk),'davon im alten Skelett',sum(i>=0 for i in nr),'fehlen',[g for g,i in zip(n.gelenk,nr) if i<0][:8])
ld=[];namen=[];ham=[]
for t in(.5,4,6,7.5,7.9,8.4):
    G,f=n.bild(int(t*30));ld.append((G,f));namen.append(f'{t} s');ham.append(np.zeros((3,4)))
F0,A,o=grund(100);G100,_=n.bild(100)
print('Abstand Gelenke neu/alt Bild 100 cm',round(100*max(np.linalg.norm(((G100[k,:3,3]-o)@A.T)-F0.p[i]) for k,i in enumerate(nr) if i>=0),2))
ruhe=[np.zeros(len(t['netz']['form'])) for t in n.teile]
for w,u in(('schlag1',0),('schlag1',1),('schlag2',1),('schlag3',.77),('schlag3',1),('hammerfall',1),('hammerfall',1.42),('verstauen',.63),('verstauen',.75),('verstauen',.9),('verstauen',1),('handglocke',1)):
    K=T[w][2] if w in T else SCHLAG[w][2];F,H,B,*_=pose(K,u,w);G=np.tile(np.eye(4),(len(nr),1,1))
    for k,i in enumerate(nr):
        if i>=0:G[k,:3,:3]=F.R[i];G[k,:3,3]=F.p[i]
    ld.append((G,ruhe));namen.append(f'{w} {u}');ham.append(np.c_[B,H])
P={};GES=['Gesicht_und_Haende','zahn','Iris_L','Iris_R','hornhaut','feucht','wimpern','Brauen_Augenwinkel','Haar_Kinnbart']
for j,t in enumerate(n.teile):
    print(t['name'],'Formen',[(x,round(float(np.abs(d).max())*1000,1)) for x,d in t['netz']['form']])
    P['t_'+t['name']]=np.concatenate(t['netz']['tri']);v=[]
    for i,(G,f) in enumerate(ld):
        p,_=n.stelle(t,G,f[j])
        if i<6:G1=ld[i][0];q=G1[n.gelenk.index('thigh_r'),:3,3]-G1[n.gelenk.index('thigh_l'),:3,3];q[1]=0;q=nrm(q);vv=np.cross(q,[0,1,0]);z=G1[n.gelenk.index('ball_l'),:3,3]-G1[n.gelenk.index('foot_l'),:3,3];vv=-vv if vv@z<0 else vv;pb=G1[n.gelenk.index('pelvis'),:3,3]*[1,0,1];p=(p-pb)@np.stack([q,[0,1,0],vv]).T
        v.append(p)
    P['p_'+t['name']]=np.array(v,'f4')
MI=[{},{'Lidschluss':100},{'BlickEng':100},{'Laecheln':100},{'Kiefer':100},{'Mundbreit':100},{'Mundrund':100},{'Lippenschluss':100},{'Brauenhoch':100},{'Sorge':100},{'BlickLinks':100},{'BlickHoch':100},{'Kiefer':60,'Laecheln':60,'BlickEng':40},{'Kiefer':80,'Brauenhoch':100,'Sorge':60}]
for j,t in enumerate(n.teile):
    if t['name'] not in GES:continue
    v=[]
    for M in MI:
        f=[M.get(x,0) for x,_ in t['netz']['form']];p,_=n.stelle(t,G100,f);v.append((p-o)@A.T)
    P['m_'+t['name']]=np.array(v,'f4')
kf=(G100[n.gelenk.index('head')][:3,3]-o)@A.T;np.savez(ZIEL,namen=np.array(namen),hammer=np.array(ham),mimik=np.array([' '.join(f'{k}{v}' for k,v in M.items()) or 'Ruhe' for M in MI]),kopf=kf,**P)
