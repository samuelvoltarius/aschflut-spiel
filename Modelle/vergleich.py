"""Vergleichsbogen aus einer Dingprobe: python Modelle/vergleich.py ORDNER ZIEL.jpg name ... (links alt, rechts neu)"""
import sys,os
from PIL import Image,ImageDraw,ImageFont
D,Z,n=sys.argv[1],sys.argv[2],sys.argv[3:];b,h=800,500;W=Image.new('RGB',(2*b,h*len(n)));m=ImageDraw.Draw(W);F=ImageFont.truetype('arial.ttf',22)
for i,k in enumerate(n):
    for j,a in enumerate(('alt','neu')):
        W.paste(Image.open(os.path.join(D,f'{a}-{k}.png')).convert('RGB').resize((b,h),Image.LANCZOS),(j*b,i*h));m.text((j*b+12,i*h+8),('vorher ' if j==0 else 'nachher ')+k,fill='white',font=F,stroke_width=2,stroke_fill='black')
W.save(Z,quality=88)
