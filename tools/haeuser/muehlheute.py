"""Legt die Mühleneinrichtung aus dem Probeordner in Resources/Dinge ab, ein Kartensatz für alle. python -X utf8 muehlheute.py [--netze]"""
import json,os,shutil,struct,sys
from PIL import Image
W=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))));H=os.environ.get('MUEHLZIEL','D:/Aschflut/Pruefung/haeuser-arbeit/muehle-neu');R=W+'/Resources/Dinge/'
SATZ='muehle';KANTE=2048;teile=json.load(open(H+'/teile.json',encoding='utf-8'))
os.makedirs(R+SATZ,exist_ok=True)
for k in() if '--netze' in sys.argv else('farbe','relief','werk'):
    b=Image.open(f'{H}/{SATZ}/{k}.png');assert b.width>=KANTE,'nur Vorschau gebacken';b=Image.merge(b.mode,[x.resize((KANTE,KANTE),Image.LANCZOS) for x in b.split()]) if b.width>KANTE else b
    b.save(R+f'{SATZ}/{k}.png',optimize=True)
for t in teile:
    n=t['name'];b=open(f'{H}/{n}/netz.bytes','rb').read();k=json.loads(b[4:4+struct.unpack('<i',b[:4])[0]]);assert k['karten']==SATZ,n
    os.makedirs(R+n,exist_ok=True);shutil.copyfile(f'{H}/{n}/netz.bytes',R+n+'/netz.bytes')
sys.path.insert(0,W+'/Modelle');import metadaten;metadaten.schreiben()
print(len(teile),'Stücke',sum(os.path.getsize(os.path.join(p,f)) for n in [t['name'] for t in teile]+[SATZ] for p,_,F in os.walk(R+n) for f in F)//1024,'KB')
