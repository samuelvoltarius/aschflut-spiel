"""Verformte Tiernetze mit denselben Geländedreiecken wie Hang.cs vergleichen."""
from pruefung import *
from PIL import ImageFont
import gzip
import json

class Hangprobe:
    def __init__(self):
        with gzip.open(DATA/'Hang2.gz','rb') as f:
            sig,self.w,self.h,self.n,self.x0,self.z0=struct.unpack('<6i',f.read(24))
            assert sig==0x31474E48
            self.bild=np.frombuffer(f.read(),'<i2').reshape((self.h,self.w))/1000.
    def hoehe(self,p):
        u=np.clip((p[:,0]-self.x0)*self.n,0,self.w-1)
        v=np.clip((-p[:,2]-self.z0)*self.n,0,self.h-1)
        x=np.minimum(self.w-2,u.astype(int));z=np.minimum(self.h-2,v.astype(int))
        u-=x;v-=z
        a=self.bild[z,x];b=self.bild[z,x+1];c=self.bild[z+1,x];d=self.bild[z+1,x+1]
        return np.where(u+v<=1,a*(1-u-v)+b*u+c*v,d*(u+v-1)+c*(1-u)+b*(1-v))

def start():
    hang=Hangprobe()
    daten=[Daten(k) for k in range(3)]
    gebiet=json.loads((DATA/'Weg2.json').read_text('utf-8-sig'))
    rollen={}
    werte=[];gesamt=0
    with open(HERE/'auftritt.bin','rb') as f:
        for i,s in enumerate(gebiet['spawn']):
            id,k,n,elite,skala,x,y,z,w=struct.unpack('<4i5f',f.read(36))
            assert k==s['k'] and id==i+1
            g=daten[k-9 if k>=9 else k//3]
            maske=BOSS if k>=9 else (1<<(k%3))+(ELITE if elite else 0)
            ort=v(x,y,z);d=Rotation.from_euler('y',-w).as_matrix()
            for nr in range(4):
                roh=np.frombuffer(f.read(n*7*4),'<f4').reshape(n,7)
                neu=Rotation.from_quat(roh[:,3:]).as_matrix()
                p,norm,farbe,tex,u,gewicht,ix=g.auswahl(maske,bruch=nr==3)
                a,b=gewicht[:,:2].astype(int).T
                def sk(k):
                    return roh[k,:3]+np.einsum('ijk,ik->ij',neu[k],p-g.bind[k]),np.einsum('ijk,ik->ij',neu[k],norm)
                a1,a2=sk(a);b1,b2=sk(b)
                bind=mix(a1,b1,gewicht[:,2:3]);normal=unit(mix(a2,b2,gewicht[:,2:3]))
                welt=bind@d.T*skala+ort
                unten=welt[:,1]-hang.hoehe(welt)
                bone=np.where(gewicht[:,2]>.5,b,a);j=unten.argmin()
                assert np.isfinite(welt).all() and np.isfinite(unten).all()
                geweihe=np.array([name.startswith(('fluegel','kiel','schweif','kopf','kiefer','ohr','harz','grat')) for name in g.namen])[bone]
                wert=(id,k,nr,len(p),len(ix),g.namen[bone[j]],round(float(unten.min()),6),round(float(unten[geweihe].min()),6))
                gesamt+=len(p);werte.append(wert)
                if nr==0 and (k,elite) not in rollen:rollen[k,elite]=(bind,normal,farbe,tex,u,gewicht,ix)
        assert f.read()==b''
    print(len(werte),'Posen und',gesamt,'Punkte. Geringste Höhe',min(w[6] for w in werte),'m. Kopf, Flügel und Schweif',min(w[7] for w in werte),'m.')
    for w in sorted(werte,key=lambda a:a[6])[:6]:print(w)
    with open(HERE/'startpunkte.tsv','w',encoding='utf-8',newline='\n') as f:
        f.write('ID\tTyp\tPose\tPunkte\tDreiecke\tTiefstes Gelenk\tHöhe über Boden [m]\tKopf/Flügel/Schweif [m]\n')
        for w in werte:f.write('\t'.join(map(str,w))+'\n')
    w=335;h=305
    tab=Image.new('RGB',(5*w,3*h),(26,32,41))
    draw=ImageDraw.Draw(tab)
    font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',16)
    for k in range(12):
        if (k,False) not in rollen:
            rollen[k,False]=Lauf(daten[k-9 if k>=9 else k//3],k,60).form(0)
    for (k,elite),netz in rollen.items():
        art=k-9 if k>=9 else k//3
        spalte=4 if k>=9 else 3 if elite else k%3
        titel=gebiet['elites'][art] if elite else gebiet['monsters'][k]['name']
        im=bild(netz,-31,10,w,h-26)
        tab.paste(im,(w*spalte,h*art+26))
        draw.text((w*spalte+10,h*art+1),titel,font=font,fill='#f7d8ab')
    tab.save(HERE/'varianten.png')
    return werte
if __name__=='__main__':start()
