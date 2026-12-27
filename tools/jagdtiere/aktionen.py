"""Alle fünf Aushol- und Schlagbewegungen pro Art an der fertigen Geometrie."""
from pruefung import *
from PIL import Image,ImageDraw, ImageFont
import json

TITEL=[
    ('Kopfstoß','Seitenschlag','Feuerkegel','Glutsteine','Aufstampfen'),
    ('Fächer','Aufwind','Sturzflug','Flügelschlag','Federregen'),
    ('Geweihstoß','Vorderhufe','Ansturm','Glockenruf','Staffel-Hiebe')]
def pruefe(art):
    daten=Daten(art)
    w,h=352,302
    tab=Image.new('RGB',(5*w,3*h),(32,34,41))
    draw=ImageDraw.Draw(tab)
    schrift=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',16)
    for action,titel in enumerate(TITEL[art]):
        g=Lauf(daten,9+art,60,muster=action)
        netz=daten.auswahl(BOSS)
        tief,b,s,l,maxl=g.messen()
        knochen=np.array(daten.namen)
        j=netz[5][:,:2].astype(int)
        idx=j[np.arange(len(j)),(netz[5][:,2]>.5).astype(int)]
        zehen=np.array([name.endswith('3') and name.startswith(('vor','hinter')) for name in knochen])[idx]
        koerper=np.array([not name.startswith(('vor','hinter')) for name in knochen])[idx]
        unten=[];tiefe=[];frei=[]
        for i in range(3*60,283,3):
            p,*rest=g.form(i/60)
            unten.append(p[:,1].min());tiefe.append(p[koerper,1].min());frei.append(p[zehen,1].min())
        print(9+art,action,titel+' | min Körper %.3f, min gesamt %.3f, Max Bodenfreiheit %.3f'%(min(tiefe),min(unten),max(frei)))
        for reihe,(t,richtung) in enumerate([(3.838,-28),(3.838,77),(4.1,-28)]):
            im=bild(g.form(t),richtung,7,w,h-24)
            x=action*w;y=reihe*h
            tab.paste(im,(x,y+24))
            draw.text((x+10,y),titel+(' · Ausholen' if reihe<2 else ' · Wirkung'),font=schrift,fill='#f0e2c6')
    tab.save(HERE/('aktionen'+str(art)+'.png'))
if __name__=='__main__':
    for i in range(3):pruefe(i)
