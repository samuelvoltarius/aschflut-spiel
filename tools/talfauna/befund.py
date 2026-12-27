from kontakt import *
netze,probe=lesen()
for nr,zeit in ((0,7.133),(1,7.3),(12,16.433),(13,12.5),(13,2.2)):
    art,info,g=pose=probe[nr][round(zeit*30)]
    netz=netze[art,0]
    namen,bind,stellung,farbe,uv,stoff,gew,ix=netz
    p,*_=form(netz,pose,True)
    h=hang(p[:,[0,2]]*v(1,-1));rand=p[:,1]-h
    idx=np.where(gew[:,2]>.5,gew[:,1],gew[:,0]).astype(int)
    print(nr,info.round(3))
    for k,j in namen.items():
        a=np.where(idx==j)[0]
        if not len(a):continue
        i=a[rand[a].argmin()]
        if rand[i]>.014:continue
        print(k,'min',round(rand[i],4),'Ort',p[i].round(4),'Bind',stellung[0][0][i].round(4),'Hang',round(h[i],4))
    x,z=info[1],-info[3]
    print('Hang',[(d,round(float(hang((x+d,z))),3),round(float(hang((x,z+d))),3)) for d in (-.26,-.12,0,.12,.26)])
