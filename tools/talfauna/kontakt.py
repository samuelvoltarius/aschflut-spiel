"""Liest die tatsächlichen Gewichte und Posen, inklusive der Flügel-Zwischenstellung."""
from formen import *
from platz import hang, frei
from scipy.spatial.transform import Rotation
from collections import defaultdict
from PIL import ImageFont
def lesen():
    netze={}
    with open(DATA/'Talfauna.bin','rb') as f:
        assert struct.unpack('<4si',f.read(8))==(b'AFV1',5)
        for k in range(5):
            art,fern,ng,nf,n,ni=struct.unpack('<6i',f.read(24))
            gelenke={};ruhe=[]
            for i in range(ng):
                name=f.read(f.read(1)[0]).decode('ascii');gelenke[name]=i
                ruhe.append(struct.unpack('<3f',f.read(12)))
            def feld(r,dt):
                return np.frombuffer(f.read(n*r*np.dtype(dt).itemsize),dt).reshape(-1,r)
            pos=feld(3,'<f4');norm=feld(3,'<i2')/32767.
            farbe=feld(4,'u1');uv=feld(2,'<f4');stoff=feld(4,'u1')/v(1,255,255,255);gew=feld(3,'u1')/v(1,1,255)
            ix=np.frombuffer(f.read(ni*2),'<u2').reshape(-1,3)
            assert ix.max()<n and np.max(gew[:,:2])<ng
            stellung=[(pos,norm)]
            for j in range(nf):
                stellung.append((pos+feld(3,'<i2')/32767.,norm+feld(3,'<i2')/16383.))
            netze[art,fern]=(gelenke,np.array(ruhe),stellung,farbe,uv,stoff,gew,ix)
        assert f.read()==b''
    probe=defaultdict(list)
    with open(HERE/'aufnahme.bin','rb') as f:
        while b:=f.read(56):
            nr,art,*zustand=struct.unpack('<2i12f',b)
            n=len(netze[art,0][0])
            gelenk=np.frombuffer(f.read(28*n),'<f4').reshape(n,7)
            assert np.isfinite(gelenk).all()
            probe[nr].append((art,np.array(zustand),gelenk))
    return netze,probe

def form(netz,aufnahme,welt=False):
    nr,bind,stellung,farbe,uv,stoff,gew,ix=netz
    art,info,g=aufnahme
    zeit,x,y,z,w,mass,hoch,offen,frisst,schritt,ruf,phase=info
    p,n=stellung[0]
    if offen>0:
        k=int(offen>.51)
        t=(offen-.51)/.49 if k else offen/.51
        p,n=[mix(a,b,t) for a,b in zip(stellung[k],stellung[k+1])]
    a,b=gew[:,:2].astype(int).T
    q=Rotation.from_quat(g[:,3:]).as_matrix()
    def sk(k):
        return g[k,:3]+np.einsum('ijk,ik->ij',q[k],p-bind[k]),np.einsum('ijk,ik->ij',q[k],n)
    pa,na=sk(a);pb,nb=sk(b)
    p=mix(pa,pb,gew[:,2:]);n=unit(mix(na,nb,gew[:,2:]))
    if welt:
        d=Rotation.from_euler('y',-w).as_matrix()
        p=p@d.T*mass+v(x,y,z);n=n@d.T
    return p,n,farbe,uv,stoff,gew,ix

def pruefen(netz,serie):
    nr,bind,stellung,farbe,uv,stoff,gew,ix=netz
    idx=np.where(gew[:,2]>.5,gew[:,1],gew[:,0]).astype(int)
    namen=np.array(list(nr.keys()))
    gruppen=[('Füße',('bein','vor','hinter')),('Flügel',('flug',)),('Kopf',('kopf','kiefer','nase')),('Rest',('rumpf','schwanz','hals','ohr','blume'))]
    teile={k:np.array([i.startswith(n) for i in namen])[idx] for k,n in gruppen}
    teile={k:a for k,a in teile.items() if a.any()}
    messung={k:[] for k in teile}
    worst=10
    for pose in serie:
        p,*_=form(netz,pose,True)
        terrain=hang(p[:,[0,2]]*v(1,-1))
        rand=p[:,1]-terrain
        for k,a in teile.items():messung[k].append(rand[a].min())
        if rand.min()<worst:
            worst=min(worst,rand.min())
            knochen=namen[idx[rand.argmin()]]
    t=np.array([s[1] for s in serie])
    print('  Minimum',round(float(worst),6),knochen)
    for k,w in messung.items():
        w=np.array(w);j=w.argmin()
        print('  ',k,round(float(w[j]),6),'bei',round(t[j,0],3),'s, unter 0',sum(w<0),'Bilder, Stand',round(np.max(w[t[:,6]==0]),4))
    return messung

def tafel(netz,serie,proben,winkel,ausgabe):
    w=359;h=263
    tafel=Image.new('RGB',(w*len(proben),h*len(winkel)),(34,37,44))
    zeichnen=ImageDraw.Draw(tafel)
    font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',15)
    for j,k in enumerate(proben):
        pose=serie[int(round(k*30))]
        p=form(netz,pose)
        for i,(yaw,neigung) in enumerate(winkel):
            im=bild(p,yaw,neigung,w,h-24,False,1.14 if pose[0]==0 else .86)
            tafel.paste(im,(j*w,i*h+24))
            zeichnen.text((j*w+9,i*h+2),f'{k:.2f} s   Höhe {pose[1][6]:.2f} m',font=font,fill='#dbc199')
    tafel.save(HERE/ausgabe)
if __name__=='__main__':
    netze,probe=lesen()
    for nr in [0,1,2,12,13]:
        s=probe[nr]
        art=s[0][0]
        zeiten=np.array([e[1] for e in s])
        print(nr,'Ablauf',[(round(t[0],2),round(t[6],2)) for t in zeiten[::5] if t[6]>.02][:12])
        if 'nur' not in sys.argv:pruefen(netze[art,0],s)
    tafel(netze[0,0],probe[0],[0,2.1,2.26,2.42,2.69,3.21],[(-74,5),(-30,19)],'flug.png')
    tafel(netze[0,0],probe[1],[0,.06,.12,.17,.22],[(81,5)],'picken.png')
    zeit=next((x[1][0] for x in probe[12] if x[1][6]>.05),2)
    tafel(netze[1,0],probe[12],[0,zeit-.1,zeit,zeit+.07,zeit+.14,zeit+.21],[(-74,5),(-30,19)],'sprung.png')

