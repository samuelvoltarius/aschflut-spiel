# Misst die Schneiden der Klingen für Atelier/Waffenzustand.cs. Aufruf im Quellordner: python -X utf8 tools/waffen/schneide.py
# Je Klinge 24 Schnitte quer zur Länge, davon die halbe Breite. Nach einem neuen Modell neu laufen lassen und die Zeilen ersetzen.
import struct,json,re,numpy as np
AB={'schwert-krieger':.20,'spielmann-klinge-1':.115,'spielmann-klinge-2':.115,'spielmann-klinge-3':.125}
aus=[]
for b,von in AB.items():
  f=open(f'Resources/Dinge/{b}/netz.bytes','rb').read();n=struct.unpack('<i',f[:4])[0];k=json.loads(f[4:4+n]);t=k['stufen'][0]['teile'][0]
  P=np.frombuffer(f,'<f4',t['ecken']*15,4+n+t['versatz']).reshape(-1,15)[:,:3];ix=np.frombuffer(f,'<i4',t['dreiecke']*3,4+n+t['versatz']+t['ecken']*60).reshape(-1,3)
  bis=float(P[:,1].max())-.004;w=[]
  for y in np.linspace(von,bis,24):
    h=0
    for a,c in((0,1),(1,2),(2,0)):
      A,B=P[ix[:,a]],P[ix[:,c]];m=(A[:,1]-y)*(B[:,1]-y)<0
      if m.any():s=(y-A[m,1])/(B[m,1]-A[m,1]);h=max(h,float(np.abs(A[m,0]+(B[m,0]-A[m,0])*s).max()))
    w.append(h)
  aus.append('  {"'+b+'",new Schneide{von='+f'{von:.3f}'.lstrip('0')+'f,bis='+f'{bis:.4f}'.lstrip('0')+'f,breite=new[]{'+','.join(f'{x:.4f}'.lstrip('0')+'f' for x in w)+'}}},')
p='Atelier/Waffenzustand.cs';t=open(p,encoding='utf8').read()
t=re.sub(r'(new Dictionary<string,Schneide>\{\n).*?( \};)',lambda m:m[1]+'\n'.join(aus)+'\n'+m[2],t,count=1,flags=re.S);open(p,'w',encoding='utf8',newline='\n').write(t);print('\n'.join(aus))
