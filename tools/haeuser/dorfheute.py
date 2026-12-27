"""Legt die Stücke, die das heutige Spiel braucht, mit einem gemeinsamen Kartensatz in Resources/Dinge ab. python -X utf8 dorfheute.py [--netze: Karten nicht neu schreiben]"""
import json,os,struct,sys
from PIL import Image
Image.MAX_IMAGE_PIXELS=None
W=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))));H=os.environ.get('DORFZIEL','D:/Aschflut/Unity-hdrp/Modelle/dorfgeraet')+'/heute/';R=W+'/Resources/Dinge/'
SATZ='dorfgeraet';STUECKE='fass','fass_alt','loeschbottich','hackklotz','jaegertasche','kiste_gross','kiste_klein','sack';KANTE=2048
os.makedirs(R+SATZ,exist_ok=True)
# Kanäle einzeln verkleinern: RGBA am Stück rechnet Pillow mit der Glut im Alpha vor und löscht den Rest
for k in() if '--netze' in sys.argv else('farbe','relief','werk'):
    b=Image.open(H+k+'.png');b=Image.merge(b.mode,[x.resize((KANTE,KANTE),Image.LANCZOS) for x in b.split()]) if b.width>KANTE else b;b.save(R+f'{SATZ}/{k}.png',optimize=True)
for n in STUECKE:
    b=open(H+n+'.bytes','rb').read();l=struct.unpack('<i',b[:4])[0];h=json.loads(b[4:4+l]);h['karten']=SATZ;t=json.dumps(h).encode();t+=b' '*(-len(t)%4)
    os.makedirs(R+n,exist_ok=True);open(R+n+'/netz.bytes','wb').write(struct.pack('<i',len(t))+t+b[4+l:])
sys.path.insert(0,W+'/Modelle');import metadaten;metadaten.schreiben()
print(sum(os.path.getsize(os.path.join(p,f)) for n in STUECKE+(SATZ,) for p,_,F in os.walk(R+n) for f in F)//1024,'KB')
