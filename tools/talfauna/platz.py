"""Freiheit und Bildschirmmaß an der Schmiedewacht, rein aus den Spielkoordinaten."""
from pathlib import Path
import gzip, struct, json, math
import numpy as np
from scipy.ndimage import map_coordinates
D=Path(__file__).resolve().parents[2]/'Unity/Assets/StreamingAssets/Spielraum'
welt=json.loads((D/'Weg2.json').read_text('utf-8-sig'))
def feld(datei,zeichen):
    with gzip.open(D/datei,'rb') as f:
        _,w,h,n,x,z=struct.unpack('<4i'+zeichen,f.read(24))
        a=np.frombuffer(f.read(),'<i2').reshape((h,w))
    def wert(ort):
        p=np.asarray(ort);u=(p[...,0]-x)*n;v=(p[...,1]*(1 if zeichen=='ii' else -1)-z)*n
        x1=np.minimum(np.maximum(u.astype(int),0),w-2)
        z1=np.minimum(np.maximum(v.astype(int),0),h-2)
        u-=x1;v-=z1
        i,j,k,l=a[z1,x1],a[z1,x1+1],a[z1+1,x1],a[z1+1,x1+1]
        if zeichen=='ii':
            return np.where(u+v<=1,i*(1-u-v)+j*u+k*v,l*(u+v-1)+k*(1-u)+j*(1-v))*.001
        return ((1-v)*(i*(1-u)+j*u)+v*(k*(1-u)+l*u))*.001
    return wert
frei=feld('Abstand2.gz','ff')
hang=feld('Hang2.gz','ii')
def bild(ort):
    x,z=ort
    c,s=math.cos(.164),math.sin(.164)
    f=450/math.tan(24.1*math.pi/180)
    h=hang(ort)-7.17;z=61.91-z
    return round(720+f*(x-.694)/(z*c-h*s)),round(450-f*(z*s+h*c)/(z*c-h*s)),round(.39*f/(z*c-h*s))
if __name__=='__main__':
    for z in np.arange(59,38,-.75):
        zeile=[]
        for x in np.arange(-8,8,.4):
            q=frei((x,z))
            zeile.append('#' if q<=0 else '|' if q<.38 else '.' if q<.88 else ' ' if q<2 else '+')
        print('%6.2f  '%z+''.join(zeile))
    for p in [(.65,55.02),(1.485,53.79),(.067,52.61),(-2.2,49),(-3.2,45.21),(3.36,44.82),(-1.6,45.7)]:
        print(p,'am Schirm',bild(p),'frei',round(frei(p),3),'Hang',round(float(hang(p)),3))
