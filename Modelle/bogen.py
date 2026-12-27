"""Übersicht der Taschenbilder und Texturen: python Modelle/bogen.py ZIEL.jpg kennung ... """
import sys,os
from PIL import Image,ImageDraw
Z=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'Resources','Dinge')
n=sys.argv[2:];g=320;W=Image.new('RGB',(g*4,g*len(n)),(24,22,26))
for i,k in enumerate(n):
    for j,d in enumerate(('bild','farbe','relief','werk')):
        im=Image.open(os.path.join(Z,k,d+'.png'));m=im if d=='bild' else None;im=im.convert('RGBA') if d=='bild' else im.convert('RGB');im=im.resize((g,g),Image.LANCZOS)
        W.paste(im.convert('RGB'),(j*g,i*g),im if m else None)
W.save(sys.argv[1],quality=90)
