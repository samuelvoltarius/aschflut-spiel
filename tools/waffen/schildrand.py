# Misst den Rand des Schilds (StreamingAssets/Spielraum/Zeichen-guard) für Atelier/Waffenzustand.cs. Aufruf im Quellordner: python -X utf8 tools/waffen/schildrand.py ORDNER
# ORDNER = StreamingAssets/Spielraum eines gebauten Spiels, denn die .bin-Datei liegt nicht im Git.
# Im Spiel geht das nicht: Buehne/Raum.cs gibt die Netze an die Grafikkarte ab, danach sind sie nicht mehr lesbar.
# Gesehen wird senkrecht auf die Schildebene; dafür dreht der Shader die Lage um die Hochachse (dreh). 96 Richtungen, je der Abstand des Rands von der Mitte.
import json,re,sys,numpy as np
q=sys.argv[1]+'/Zeichen-guard';j=json.load(open(q+'.json',encoding='utf8'))
b=open(q+'.bin','rb').read()
P=[];E=[];n=0
for o in j['objects']:
  assert o['v']==[0,0,0,0,0,0,1,1,1,1],'Schildteil ist verschoben, das kennt der Shader nicht'
  if o['mesh']<0:continue
  g=j['geos'][o['mesh']];v=np.frombuffer(b,'<f4',g['count']*9,g['offset']).reshape(-1,9)[:,:3];i=np.frombuffer(b,'<i4',g['indices'],g['offset']+g['count']*36).reshape(-1,3)
  P.append(v);E+=[i[:,[0,1]]+n,i[:,[1,2]]+n,i[:,[2,0]]+n];n+=len(v)
P=np.concatenate(P).astype(float);E=np.concatenate(E)
w,V=np.linalg.eigh(np.cov(P.T));nor=V[:,0]*np.sign(V[2,0]);dreh=float(np.arctan2(-nor[0],nor[2]))
print('Normale',nor.round(3),'Drehung',round(np.degrees(dreh),1),'Grad')
u=np.c_[P[:,0]*np.cos(dreh)+P[:,2]*np.sin(dreh),P[:,1]];m=(u.min(0)+u.max(0))/2;u=u-m;A,B=u[E[:,0]],u[E[:,1]];rand=[]
for k in range(96):
  a=(k/96-.5)*2*np.pi;d=np.array([np.cos(a),np.sin(a)]);s=d[0]*A[:,1]-d[1]*A[:,0];e=d[0]*B[:,1]-d[1]*B[:,0];x=(s*e<=0)&(s!=e);t=(s[x]/(s[x]-e[x]))[:,None];rand.append(float(((A[x]*(1-t)+B[x]*t)@d).max()))
z=lambda x:re.sub(r'^(-?)0\.',r'\1.',f'{x:.4f}')+'f'
zeile=' public static readonly Schneide Schildrand=new Schneide{rand=true,von='+z(m[0])+',bis='+z(m[1])+',dreh='+z(dreh)+',breite=new[]{'+','.join(map(z,rand))+'}};'
p='Atelier/Waffenzustand.cs';t=open(p,encoding='utf8',newline='').read()
t2=re.sub(r' public static readonly Schneide Schildrand=.*?;(?=\r?\n)',lambda _:zeile,t,count=1);print(zeile[:300]);open(p,'w',encoding='utf8',newline='').write(t2)
