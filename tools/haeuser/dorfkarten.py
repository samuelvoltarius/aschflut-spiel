"""Macht aus dem gebackenen Satz (heute/farbe, relief, werk) die Karten für HDRP. python -X utf8 dorfkarten.py"""
import json,os
import numpy as np
from PIL import Image
Image.MAX_IMAGE_PIXELS=None
A=os.environ.get('DORFZIEL','D:/Aschflut/Unity-hdrp/Modelle/dorfgeraet');H=A+'/heute/';T=A+'/Texturen/dorfgeraet_'
c=np.array(Image.open(H+'farbe.png').convert('RGB'));w=np.array(Image.open(H+'werk.png').convert('RGBA'));n=Image.open(H+'relief.png').convert('RGB')
g=w[...,3:].astype(np.float32)/255;Image.fromarray((c*(1-.6*g)).astype(np.uint8)).save(T+'c.jpg',quality=95,subsampling=0);n.save(T+'n.jpg',quality=95,subsampling=0)
hoehe=np.array(Image.fromarray(c).convert('L'))
Image.fromarray(np.dstack([w[...,2],w[...,0],hoehe,255-w[...,1]])).save(T+'m.png') # R Metall, G Verdeckung, B Höhe, A Glätte
Image.fromarray((c*g).astype(np.uint8)).resize((c.shape[1]//2,)*2,Image.LANCZOS).save(T+'e.jpg',quality=93,subsampling=0)
s=dict(dorfgeraet=dict(textur='dorfgeraet',name='dorfgeraet',art='fest',texturen=['dorfgeraet_c','dorfgeraet_n','dorfgeraet_m'],relief=1.0,leuchten='dorfgeraet_e',dateien=['dorfgeraet_c.jpg','dorfgeraet_n.jpg','dorfgeraet_m.png','dorfgeraet_e.jpg']))
json.dump(s,open(A+'/stoffe.json','w',encoding='utf-8'),ensure_ascii=False,indent=1)
print('KARTEN',c.shape,'Glut',round(float((g>.2).mean()),4),'Metall',round(float((w[...,2]>128).mean()),3))
