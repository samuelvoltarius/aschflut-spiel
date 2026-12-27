"""Meldet fehlende, doppelte, umgefärbte und geteilte Texturen.
python -X utf8 Modelle/texturpruefung.py [--liste TEXTURLISTE.md] [--streng]
Geprüft wird: 1. jedes Ding in Resources/Dinge hat Netz, Texturen je Stufe, mindestens drei Stufen und ein Taschenbild;
2. keine zwei Dinge haben dasselbe oder nur umgefärbte Bild; 3. was laut Liste noch kein eigenes Bild hat.
--streng: auch offene Einträge der Liste geben Rückgabewert 1."""
import sys,os,json,struct,hashlib,glob,re
import numpy as np
from PIL import Image
W=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));Z=os.path.join(W,'Resources','Dinge');fehler=[];hinweis=[]
def grau(p,flaeche=None):
    im=Image.open(p).convert('RGBA').resize((96,96),Image.BOX);a=np.asarray(im,np.float32);g=a[...,:3]@np.array([.3,.59,.11],np.float32)
    if flaeche is not None:g=np.where(a[...,3]>128,g,np.nan)
    return g
def aehnlich(a,b):
    """Übereinstimmung der Muster ohne Farbe und Helligkeit: 1 heißt gleiche Zeichnung, nur anders gefärbt."""
    k=~(np.isnan(a)|np.isnan(b))
    if k.sum()<400:return 0
    x,y=a[k]-a[k].mean(),b[k]-b[k].mean();n=float(np.sqrt((x*x).sum()*(y*y).sum()));return float((x*y).sum())/n if n>1e-3 else 0
def main():
    dinge=sorted(d for d in os.listdir(Z) if os.path.isdir(os.path.join(Z,d))) if os.path.isdir(Z) else []
    summe={};bild={};farbe={}
    # Ordner mit geteilten Karten (Kopf "karten"): kein eigenes Netz, kein Taschenbild
    def kopf(d):
        n=os.path.join(Z,d,'netz.bytes')
        if not os.path.exists(n):return {}
        r=open(n,'rb').read();return json.loads(r[4:4+struct.unpack('<i',r[:4])[0]])
    geteilt={kopf(d).get('karten') for d in dinge}-{None,''}
    for d in dinge:
        o=os.path.join(Z,d);n=os.path.join(o,'netz.bytes')
        if d in geteilt:continue # die Karten prüft das erste Stück, das sie nennt
        if not os.path.exists(n):fehler.append(f'{d}: Netz fehlt');continue
        r=open(n,'rb').read();l=struct.unpack('<i',r[:4])[0];k=json.loads(r[4:4+l]);st=[sum(t['dreiecke'] for t in s['teile']) for s in k['stufen']]
        if len(st)<3:fehler.append(f'{d}: nur {len(st)} Detailstufen')
        if any(b>=a*.7 for a,b in zip(st,st[1:])):fehler.append(f'{d}: Stufen werden kaum einfacher {st}')
        for t in k['texturen']:
            for f in('farbe','relief','werk'):
                p=os.path.join(Z,k.get('karten') or d,f+t+'.png')
                if not os.path.exists(p):fehler.append(f'{d}: {f}{t}.png fehlt');continue
                a=np.asarray(Image.open(p).convert('RGB').resize((64,64)))
                if f=='farbe' and a.std()<4:fehler.append(f'{d}: {f}{t}.png ist einfarbig')
        if k.get('karten'):pass # Dorfgerät liegt nie in der Tasche
        elif not os.path.exists(os.path.join(o,'bild.png')):fehler.append(f'{d}: Taschenbild fehlt')
        else:bild[d]=grau(os.path.join(o,'bild.png'),1)
        for p in glob.glob(o+'/*.png'):summe.setdefault(hashlib.md5(open(p,'rb').read()).hexdigest(),[]).append(d+'/'+os.path.basename(p))
        if os.path.exists(o+'/farbe.png'):farbe[d]=grau(o+'/farbe.png')
        print(f'{d}: {len(st)} Stufen {st}, {len(k["texturen"])*3} Texturen')
    for v in summe.values():
        if len(v)>1:fehler.append('gleiche Datei: '+', '.join(v))
    for was,m in(('Taschenbild',bild),('Farbtextur',farbe)):
        n=sorted(m)
        for i,a in enumerate(n):
            for b in n[i+1:]:
                q=aehnlich(m[a],m[b])
                if q>.93:fehler.append(f'{was} nur umgefärbt: {a} und {b} ({q:.2f})')
                elif q>.8:hinweis.append(f'{was} ähnlich: {a} und {b} ({q:.2f})')
    offen={}
    if '--liste' in sys.argv:
        for z in open(sys.argv[sys.argv.index('--liste')+1],encoding='utf-8'):
            s=[x.strip() for x in z.strip().strip('|').split('|')]
            if len(s)<4 or s[0]in('Art','---'):continue
            m=re.search(r'Dinge/([\w-]+)',z)
            if s[2].startswith('eigen') and m and m.group(1) not in dinge:fehler.append(f'Liste nennt {s[1]} eigen, Dinge/{m.group(1)} fehlt')
            if not s[2].startswith('eigen'):offen.setdefault(s[2],[]).append(s[1])
        for k,v in offen.items():print(f'Liste {k}: {len(v)} Einträge, z. B. {", ".join(v[:4])}')
    for h in hinweis:print('Hinweis',h)
    for f in fehler:print('FEHLER',f)
    print(f'{len(dinge)} Dinge, {len(fehler)} Fehler, {sum(map(len,offen.values()))} offene Einträge in der Liste')
    return 1 if fehler or('--streng' in sys.argv and offen) else 0
sys.exit(main())
