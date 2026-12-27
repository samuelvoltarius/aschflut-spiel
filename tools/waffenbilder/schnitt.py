"""Schneidet die rohen Waffenbilder zu und legt sie als Gegenstandsbild ab: schnitt.py ROHORDNER ZIELORDNER
Speer und Schöpfstab sind im Raster nur ein Strich, deshalb zeigen sie Kopf und oberen Schaft."""
import sys,glob,os
import numpy as np
from PIL import Image
AUSSCHNITT=dict(wildhueter=.34,flutrufer=.27) # Anteil der langen Seite, von oben links
G,RAND=256,12
def grund():
    # warmer Schein in der Mitte, damit auch schwarze Klingen lesbar bleiben
    y,x=np.mgrid[0:G,0:G]/(G-1)*2-1;t=np.clip(1-np.hypot(x,y)/1.35,0,1)[...,None]**1.2
    f=np.array([24,18,18])*(1-t)+np.array([116,92,76])*t
    return Image.fromarray(np.dstack([f,np.full((G,G),255)]).astype('uint8'),'RGBA')
def schnitt(p,ziel):
    a=Image.open(p).convert('RGBA');k=os.path.basename(p).split('_')[1];b=grund();a=a.crop(a.getbbox())
    if k in AUSSCHNITT: # Kopf oben links, der Schaft läuft unten rechts aus dem Bild
        n=round(1024*AUSSCHNITT[k]);a=a.crop((0,0,n,n)).resize((G-RAND,G-RAND),Image.LANCZOS);b.alpha_composite(a,(RAND,RAND))
    else:
        f=(G-16)/max(a.size);a=a.resize((round(a.width*f),round(a.height*f)),Image.LANCZOS);b.alpha_composite(a,((G-a.width)//2,(G-a.height)//2))
    b.convert('RGB').save(os.path.join(ziel,os.path.basename(p)),optimize=True)
if __name__=='__main__':
    for p in sorted(glob.glob(sys.argv[1]+'/waffe_*.png')):schnitt(p,sys.argv[2])
