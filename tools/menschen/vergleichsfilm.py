# vergleichsfilm.py BILDORDNER AUSGABE.mp4   O162: links die heutige, rechts die freie Bewegung, sechs Abschnitte, 25 Bilder/s, ohne Ton.
import sys,subprocess,os
from PIL import Image,ImageDraw,ImageFont
Q,Z=sys.argv[1:3]
T=[('foldarms','Arme verschränkt'),('talking','Reden'),('listening','Zuhören'),('relaxed','Gehen'),('carry','Kiste tragen'),('hammering','Hämmern')]
f=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',38)
p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','1920x1080','-r','25','-i','-','-an','-c:v','libx264','-crf','18','-preset','fast','-pix_fmt','yuv420p','-movflags','+faststart',Z],stdin=subprocess.PIPE)
for s,name in T:
    for n in range(sum(x.startswith(s+'-neu-') for x in os.listdir(Q))):
        o=Image.new('RGB',(1920,1080))
        for i,a in enumerate(('alt','neu')):o.paste(Image.open(f'{Q}/{s}-{a}-{n:04d}.jpg'),(i*960,0))
        d=ImageDraw.Draw(o);d.rectangle((958,0,961,1080),fill=(20,18,16))
        for x,t in ((36,'heute'),(996,'neu')):d.text((x,1010),f'{name} · {t}',font=f,fill=(245,238,225),stroke_width=3,stroke_fill=(20,18,16))
        p.stdin.write(o.tobytes())
p.stdin.close();sys.exit(p.wait())
