"""Kerbbuchstaben für Holzbretter (Wegweiser): Form EB Garamond aus dem Projekt, von Hand geschnitzt nachgeformt.
Aufruf: kerbschrift.py PFAD/eb-garamond-500.ttf AUSGABE.bytes [VORSCHAU.png]
Inhalt der Ausgabe (gzip): 'KERB', Zelle, Grundlinie, Fassungen, Zahl; je Zeichen Unicode und Laufweite; dann die Tiefen
(0 = Holz, 255 = tiefste Kerbe), je Zeichen alle Fassungen. Gelesen von Spiel/Kerbschrift.cs."""
import sys,gzip,struct,numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy import ndimage as nd
EM,ZELLE,LINKS,GRUND,FASSUNGEN,S=96,144,24,100,2,3
ZEICHEN=[chr(c) for c in list(range(33,127))+list(range(0xc0,0x100)) if c not in(0xd7,0xf7)]+['–','’','„','“','×']
f=ImageFont.truetype(sys.argv[1],EM*S)
vorrat={}
def rausch(r,s):
    # Ein großes Feld je Weite, für jeden Buchstaben an anderer Stelle gelesen
    if s not in vorrat:
        v=nd.gaussian_filter(np.random.default_rng(int(s*100)).standard_normal((ZELLE*S*4,ZELLE*S*4)).astype(np.float32),s*S,mode='wrap');vorrat[s]=v/v.std()
    a,b=r.integers(0,ZELLE*S*3,2);return vorrat[s][a:a+ZELLE*S,b:b+ZELLE*S]
def buchstabe(c,saat):
    r=np.random.default_rng(saat);m=Image.new('L',(ZELLE*S,ZELLE*S),0)
    # Etwas kräftiger als die Druckform: feine Haarstriche hält kein Schnitzmesser
    ImageDraw.Draw(m).text((LINKS*S,GRUND*S),c,fill=255,font=f,anchor='ls',stroke_width=int(3*S),stroke_fill=255)
    a=np.asarray(m,np.float32)/255;yy,xx=np.mgrid[:ZELLE*S,:ZELLE*S].astype(np.float32)
    # Unruhige Hand, dazu kantige Schnitte: die Verschiebung springt in kleinen Stufen
    dx=(rausch(r,11)*1.5+np.round(rausch(r,4.5)*1.3)/1.3*.8)*S;dy=(rausch(r,11)*1.5+np.round(rausch(r,4.5)*1.3)/1.3*.8)*S
    a=nd.map_coordinates(a,[yy+dy,xx+dx],order=1)>.5
    # V-Schnitt: Tiefe wächst mit dem Abstand vom Rand, in der Mitte bleibt ein Grat
    d=nd.distance_transform_edt(a)/S;t=np.clip(d/6.2,0,1)**.8*(1+.06*rausch(r,4))
    # Ausgebrochene Ränder: dort läuft die Kerbe flach aus
    bruch=np.clip((rausch(r,2.2)-1.75)*1.2,0,1);t=np.clip(t*(1-.6*bruch),0,1)*a
    return (np.clip(nd.gaussian_filter(t,.45*S)[S//2::S,S//2::S],0,1)*255+.5).astype(np.uint8)
gut=[c for c in ZEICHEN if f.getmask(c).getbbox()]
kopf=b'KERB'+struct.pack('<5i',ZELLE,EM,LINKS,GRUND,FASSUNGEN)+struct.pack('<i',len(gut))
kopf+=b''.join(struct.pack('<if',ord(c),f.getlength(c)/S) for c in gut)
bild={c:[buchstabe(c,ord(c)*31+i) for i in range(FASSUNGEN)] for c in gut}
daten=kopf+b''.join(b.tobytes() for c in gut for b in bild[c])
open(sys.argv[2],'wb').write(gzip.compress(daten,9,mtime=0));print(len(gut),'Zeichen',len(daten)//1024,'KB roh')
if len(sys.argv)>3:
    Image.fromarray(np.vstack([np.hstack([bild[c][i] for c in w]) for w in('Schmiede','Kohlenwa','rotKesäß','Vorgfübt') for i in range(FASSUNGEN)])).save(sys.argv[3])
