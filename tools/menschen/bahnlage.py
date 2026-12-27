"""bahnlage.py ORDNER [ORDNER ...]   Lage der bewegten Stoffbahnen über die Zeit, von der Hüfte aus gesehen (Meter; +x = rechts der Figur, +z = vorn). Nur Messung."""
import numpy as np,sys,os
from lesen import netz,kopf
for A in sys.argv[1:]:
    GL,TE,TAKT,NB=kopf(A);NG=len(GL);b=np.memmap(A+'/bilder.bin','u1','r').reshape(NB,-1);p=8+48*NG;ort={}
    for k,x in enumerate(TE):
        q=p+1+4*len(netz(A+'/netz-%02d.bin'%k)['form']);ort[k]=(p,q);p=q+(24+6*x['punkte'] if x['folge'] else 0)
    print(A,'Rest',b.shape[1]-p)
    if b.shape[1]!=p:continue
    for f in [x for x in [0,3,15,29,30,60,90,120,150,200,240,300,360,420,480,540,599] if x<NB]:
        J=b[f,8:8+48*NG].copy().view('<f4').reshape(NG,3,4);l,r=J[GL.index('thigh_l'),:,3],J[GL.index('thigh_r'),:,3]
        q=r-l;q[1]=0;q/=np.linalg.norm(q);v=np.cross(q,[0,1,0]);m=(l+r)/2;z='%5.1f s'%(f*TAKT)
        for n in('trainr','trainl','front'):
            k=next((i for i,x in enumerate(TE) if x['folge'] and x['name'].endswith(n)),None)
            if k is None:continue
            o=ort[k][1];g=b[f,o:o+24].copy().view('<f4').reshape(2,3);w=b[f,o+24:o+24+6*TE[k]['punkte']].copy().view('<u2').reshape(-1,3)/65535.*(g[1]-g[0])+g[0]
            M=J[TE[k]['kn'][0]];w=w@M[:,:3].T+M[:,3]-m;x=w@q;t=w@v
            z+=' | %s x %+.2f..%+.2f z %+.2f..%+.2f y %+.2f'%(n,x.min(),x.max(),t.min(),t.max(),w[:,1].min())
        print(z)
