"""Musterbogen für die Freigabe: python Modelle/musterbogen.py DINGPROBE-ORDNER ZIELORDNER
Muster-1-Gegenstaende.jpg (Taschenbild, vorher, nachher) und Muster-2-Haus.jpg (Nähe und alle Fernstufen)."""
import sys,os
from PIL import Image,ImageDraw,ImageFont
D,Z=sys.argv[1:3];W0=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
F=ImageFont.truetype('arial.ttf',24);G=ImageFont.truetype('arialbd.ttf',30);GR=(28,30,35)
# Ausschnitte auf das Ding, gemessen im Bild 1440 x 900.
TEIL={'schiene':(240,250,880,650),'ring':(400,200,960,550),'beute':(560,240,1040,540),'trank':(560,170,1360,670)}
def bild(a,k,b,h):
    q=Image.open(os.path.join(D,f'{a}-{k}.png')).convert('RGB');return(q.crop(TEIL[k]) if k in TEIL else q).resize((b,h),Image.LANCZOS)
def text(m,x,y,t,f=F):m.text((x,y),t,fill='white',font=f,stroke_width=2,stroke_fill='black')
DINGE=[('Schwert der Krieger','schwert-krieger','schwert'),('Armschiene · Schmiedegold','schmiedegold','schiene'),('Siegelring · magisch (als Beute)','siegelring-glut-magisch','beute'),
       ('Siegelring · legendär (am Finger)','siegelring-glut-legendaer','ring'),('Kornsack','kornsack','kornsack'),('Rubintrank','rubintrank','trank')]
b,h,t=720,450,450;B=Image.new('RGB',(t+2*b,60+h*len(DINGE)),GR);m=ImageDraw.Draw(B)
for x,s in((0,'Taschenbild (aus dem Modell)'),(t,'vorher im Spiel'),(t+b,'nachher im Spiel')):text(m,x+14,14,s,G)
for i,(n,id_,k) in enumerate(DINGE):
    y=60+i*h;p=Image.open(os.path.join(W0,'Resources','Dinge',id_,'bild.png')).convert('RGBA').resize((360,360),Image.LANCZOS);B.paste(p,(45,y+60),p)
    B.paste(bild('alt',k,b,h),(t,y));B.paste(bild('neu',k,b,h),(t+b,y));text(m,14,y+12,n)
B.save(os.path.join(Z,'Muster-1-Gegenstaende.jpg'),quality=90)
H=[('6 m','haus-6m'),('Haustür','haus-tuer'),('Fenster','haus-fenster'),('14 m','haus-14m'),('34 m','haus-34m'),('75 m','haus-75m'),('34 m, vergrößert','haus-lupe-34m'),('75 m, vergrößert','haus-lupe-75m')]
b,h=800,500;B=Image.new('RGB',(2*b,60+h*len(H)),GR);m=ImageDraw.Draw(B);text(m,14,14,'Wohnhaus vorher',G);text(m,b+14,14,'Wohnhaus nachher',G)
for i,(n,k) in enumerate(H):
    for j,a in enumerate(('alt','neu')):B.paste(bild(a,k,b,h),(j*b,60+i*h))
    text(m,14,70+i*h,n)
B.save(os.path.join(Z,'Muster-2-Haus.jpg'),quality=88)
