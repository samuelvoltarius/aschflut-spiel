"""Rechnet Lippenspuren (100 Hz, 11 Spalten wie Lautspur.bin) fuer Resources/Audio/stimme-*.wav.
Aufruf aus dem Zweig: python tools/charakter/lautspur.py  ->  StreamingAssets/Kleider/Lautspur-eigen.bin"""
import wave,struct,glob,os
import numpy as np
aus=[]
for f in sorted(glob.glob('Resources/Audio/stimme-*.wav')):
    w=wave.open(f);r=w.getframerate();d=np.frombuffer(w.readframes(-1),'<i2').astype(float)/32768;d=d[::w.getnchannels()] if w.getnchannels()>1 else d
    k=r//100;n=len(d)//k;q=d[:n*k].reshape(n,k);laut=np.sqrt((q**2).mean(1));hell=np.abs(np.diff(q,axis=1)).mean(1)/(laut+5e-4);a=np.clip(laut/laut.max()*1.5,0,1)
    s=np.zeros((n,11),'<f4');o=u=0
    for i in range(n):
        o+=(a[i]-o)*.42;u+=(np.clip(.6-hell[i]*1.6*r/44100,0,1)*a[i]-u)*.2
        s[i,0]=.72*o*(1-.4*u);s[i,1]=.3*o*(1-u);s[i,2]=.55*u;s[i,3]=.7 if 4<i<n-8 and a[i]<.09 else 0
    aus.append((os.path.basename(f)[:-4],s));print(aus[-1][0],n,'Zeilen, Kiefer max',round(float(s[:,0].max()),2))
with open('StreamingAssets/Kleider/Lautspur-eigen.bin','wb') as b:
    b.write(struct.pack('<3i',len(aus),11,100))
    for n,s in aus:b.write(bytes([len(n)])+n.encode()+struct.pack('<i',len(s))+s.tobytes())
