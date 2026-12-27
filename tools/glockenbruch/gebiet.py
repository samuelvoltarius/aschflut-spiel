"""Definition of the pass. x east, z south as on the field map. Distances in metres."""
import json, gzip, struct
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates
ROOT=Path(__file__).resolve().parents[2]
D=ROOT/'Unity'/'Assets'/'StreamingAssets'/'Spielraum'
Q=ROOT/'qa'/'Bruch'
N=2
XS,XE,ZS,ZE=-208,208,-240,176
def point(x,z): return dict(x=x,z=z)
def record(path,obj):path.write_text(json.dumps(obj,ensure_ascii=False,indent=1,allow_nan=False),encoding='utf8')
# Camp, aqueduct (z 24), gate (z -23.5) and the approach 12->5 keep their old places. Bosses: west (-126,-25), east (126,-25), final (3,-177).
# Indices 0..19 are the old areas, 20..31 are new scenic detours (dead ends or alternate links, no bosses).
zones=[dict(id=i,name=name,detail=kind,r=r,h=h,**point(x,z)) for i,(name,kind,x,z,r,h) in enumerate([
 ("Die Schmiedewacht","Zuflucht",0,54,14,5.25),
 ("Kohlenwald","Westweg",-32,31,14,7.40),
 ("Der rote Kessel","Schmelzwerk",-126,-25,16.3,10.45),
 ("Wisperhain","Ostweg",33,32,14.4,2.4),
 ("Sturmweiher","Nistplatz",126,-25,16,1.10),
 ("Pilgerstieg","Hochweg",0,-39,11,10.4),
 ("Krone des Bruchs","Glockenwarte",3,-177,17.4,15.85),
 ("Köhlerlager","Versteck",-96,52,10.3,8.52),
 ("Das versunkene Wehr","Versteck",96,62,11.4,1.02),
 ("Schwarzer Hammer","Erzpfad",-78,12,12,8.47),
 ("Windmühle","Uferpfad",80,14,12,2.03),
 ("Bogenlicht","Aquädukt",0,24,12,4.35),
 ("Das stumme Tor","Pass",0,-8,11.1,6.64),
 ("Hundewacht","Steinbruch",-58,-26,9,8.67),
 ("Moosstufen","Quellen",58,-26,9,4.35),
 ("Brandspur","Kehre",-21,51,9.3,6.63),
 ("Die alten Pfähle","Kehre",21,51,9.7,3.54),
 ("Scherbenfurt","Unterführung",0,6,8.3,4.35),
 ("Wolfszahn","Westgrat",-55,-105,7.5,12.95),
 ("Der hohe Bogen","Ostgrat",61,-110,7.6,12.82),
 ("Rußkamm","Grat",-130,22,8.5,12.2),
 ("Aschenkanzel","Aussicht",-132,72,7,13.6),
 ("Kohlenmeiler","Brandplatz",-60,88,8,6.4),
 ("Nebelsteg","Seeweg",48,10,7.5,1.9),
 ("Reiherinsel","Furt",96,-6,8,1.45),
 ("Schilfhain","Ufer",128,92,8,1.2),
 ("Stauwerk","Ruine",40,82,8,3.1),
 ("Mittlere Klamm","Schlucht",2,-108,8,12.6),
 ("Nordwindkanzel","Aussicht",-95,-145,7.5,15.2),
 ("Glutgrat","Grat",-45,-148,8,14.2),
 ("Spaltenbrücke","Brücke",60,-150,8,14.6),
 ("Fernblick","Aussicht",106,-135,7,16.5)
])]
roads=[{'from':x,'to':y,'r':r} for x,y,r in [
 (0,15,7),(15,1,6.5),(1,7,5.1),(7,9,4.25),(1,9,6.3),(9,2,6.8),(2,13,4.95),(9,13,7.3),(13,12,5.1),(1,11,4.75),
 (0,16,7),(16,3,6.45),(3,8,4.6),(8,10,4.25),(3,10,6.65),(10,4,6.38),(4,14,4.81),(10,14,6.5),(14,12,4.8),(3,11,4.84),
 (0,11,6),(11,17,5.1),(17,12,5.1),(12,5,4.62),(5,18,4.73),(5,19,4.5),(18,6,4.8),(19,6,4.7),
 # West crest detour (kiln -> ridge -> kettle), kiln lookout and charcoal clearing.
 (7,20,4.4),(20,2,4.2),(7,21,3.8),(15,22,4.2),
 # Low misty route: aqueduct ford -> tarn causeway -> heron island -> sturm tarn.
 (17,23,4.6),(3,23,4.5),(23,10,4.8),(10,24,4.2),(24,4,4.2),(8,25,4.2),(16,26,4.2),
 # Beyond the gate only: central gorge, west ember ridge, east split bridge.
 (5,27,4.6),(27,6,4.6),(18,29,4.4),(29,6,4.6),(18,28,3.8),(19,30,4.4),(30,6,4.6),(30,31,3.8)
]]
shrines=[dict(id=i,name=name,action=act,**point(x,z)) for i,(name,act,x,z) in enumerate([
 ("Funkenamboss","Schmieden",-4.65,52.26),
 ("Quellstein","Vorräte auffüllen",4.84,53.42),
 ("Das stumme Tor","Inschrift lesen",0,-20.88),
 ("Köhlertruhe","Öffnen",-97.25,50.64),
 ("Wehrtruhe","Öffnen",96.24,60.94),
 ("Jägertasche","Vorräte nehmen",1.82,55.25),
 ("Runenstein","Runen verteilen",7.36,48.37),
 ("Flutglocke","Jagd wiederholen",-7.42,48.16),
 ("Vesper","Sprechen",-1.56,53.48),
 ("Glühende Fährte","Spur lesen",-24.8,43.68),
 ("Gebrochene Schwinge","Spur lesen",24.84,43.35),
 ("Der verbogene Klöppel","Untersuchen",.86,-14.5),
 ("Sterneneisen","Erz lösen",-31.27,34.61),
 ("Honigharz","Fäden sammeln",31.27,34.61),
 ("Sterneneisen","Erz lösen",-81.88,9.88),
 ("Honigharz","Fäden sammeln",78.62,11.41),
 ("Honigharz","Fäden sammeln",-89.84,50.11),
 ("Sterneneisen","Erz lösen",91.2,60.43),
 ("Sterneneisen","Erz lösen",-3.82,24.07),
 ("Honigharz","Fäden sammeln",3.82,24.07),
 ("Sterneneisen","Erz lösen",-58.3,-104.4),
 ("Honigharz","Fäden sammeln",63.41,-109.93),
 ("Hangseil West","Zur Schmiedewacht",-116.83,-30.8),
 ("Hangseil Ost","Zur Schmiedewacht",116.43,-30.41),
 ("Gipfelseil","Zur Schmiedewacht",5.44,-188.7)
])]
bosses=[dict(id=i,zone=2*i+2,name=a,title=b,lore=c,c=d) for i,(a,b,c,d) in enumerate([
 ("Glutpanzer","Der schwarze Schmelzer","Unter seinen Schuppen glüht das Erz der alten Öfen. Vor dem Ansturm hebt er den Kamm.",0xff813e),
 ("Nebelflügel","Stimme der Gischt","Die Schwingen ziehen Wasser aus dem See. Das Auge des Wirbels bleibt ruhig.",0x5bddf3),
 ("Kronenhirsch","Hüter der gebrochenen Glocke","Seit der Klöppel fehlt, ruft die Glocke mit seiner Stimme. Im Geweih glimmen die Funken der Gießerei.",0xffc963)
])]
monsters=[dict(k=i,name=name,c=c,hp=hp,damage=power,speed=v,radius=r,top=h) for i,(name,c,hp,power,v,r,h) in enumerate([
 ("Funkenmolch",0xff8c41,53,10,3.1,.42,.90),
 ("Glutspeier",0xff5d2f,60,13,2.05,.47,1.08),
 ("Kammwache",0xdc6129,112,16,1.83,.69,1.43),
 ("Nebelgleiter",0x6fe7eb,46,9,3.8,.46,1.11),
 ("Regenfalk",0x6edaff,62,12,2.45,.49,1.26),
 ("Wogenreiher",0x50c5ec,109,15,2.06,.72,1.75),
 ("Sichelbock",0xffad43,71,13,3.34,.51,1.67),
 ("Glanzhorn",0xffd069,85,14,2.83,.55,1.86),
 ("Gratwächter",0xffbd66,138,20,2.47,.74,2.34),
 ("Glutpanzer",0xff813e,415,19,2.45,1.35,2.7),
 ("Nebelflügel",0x5bddf3,387,17,2.87,1.30,3.0),
 ("Kronenhirsch",0xffc963,1036,22,3.09,1.55,4.8)
])]
spawn=[]
for i,parts in enumerate([
 [],[(0,1.2,2),(0,-1.7,-2.16),(1,3.6,-4.8),(2,-6.8,.8)],[(9,-1,-1.8)],
 [(3,-2,3.6),(3,2.66,-1.26),(4,-4.8,-3.3),(5,6.8,2)],[(10,2,-1)],
 [(6,-1.6,1),(7,3.2,-4)],[(11,0,-2.6)],[(2,0,1,1),(1,3.63,-3.54)],[(5,0,0,1),(4,-2,5)],
 [(0,2.11,4),(1,-3.52,-2),(2,4.64,-2.8)],[(3,-2.12,3),(4,3.36,-2.1),(5,-1.88,-3.54)],[],[],
 [(0,1.8,1.7),(1,-1,-3.45)],[(3,0,0),(4,-1.88,3.54)],[],[],[(6,2.,-2.),(7,-2.61,1.33)],[(8,0,.68,1)],[(6,1.,1.),(7,-2.41,-2)],
 # Appended for the new detours (zones 20..31), non-boss only, matched to the habitat.
 [(2,1.5,1,1),(1,-2.6,-1.2)],[(8,0,.8,1),(7,-2.4,-1.8)],[(0,1.8,1.2),(0,-2,-1.6),(1,0,3)],
 [(3,-2,1.5),(3,2.5,-1.5),(4,0,3.4)],[(5,0,0,1),(4,2.5,-2)],[(3,1.5,1.5),(4,-2,-2),(5,3,.5)],[(0,1,-1.5),(4,-2,2.5)],
 [(7,-2,1),(6,2.8,-2),(7,0,3.2)],[(8,0,.8,1),(6,2.5,-2)],[(2,0,1.2),(1,-2.6,-1.5),(0,2.8,-2)],
 [(7,1.5,2),(6,-2.4,-1.4),(7,0,-3.2)],[(6,1.2,1),(7,-2,-1.2)]
]):
 for k,x,z,*elite in parts:
  spawn.append(dict(k=k,zone=i,elite=bool(elite),**point(round(zones[i]['x']+x,2),round(zones[i]['z']+z,2))))
g=dict(zones=zones,roads=roads,obstacles=[],shrines=shrines,bosses=bosses,monsters=monsters,spawn=spawn,altar=point(0,57.66),elites=['Schlackenfürst','Die weiße Flut','Hüter des Grats'])
# Two waterfalls (index 0 = Wehrfall, 1 = Sturmfall) shared by terrain (here) and rock meshes (tools/kaskade/fall.py).
# mitte = old centre + new zone offset (zone 8 at (96,62): old offset (-15.3,16.3); zone 4 at (126,-25): old offset (30.5,4.5)).
# vor = downstream (x,z). s = distance along vor, t = ground height just below each shelf, wand = (inner,outer,height) of the gorge walls.
FAELLE=[
 dict(name="Wehrfall",mitte=(80.7,78.3),vor=(-.26,-.9656),s=[-16,-8,-5,-4.3,.1,.9,3.1,3.9,5.8,6.2,7.5,9,14],t=[12.5,11.5,8,7.8,7.8,4.6,4.6,1.3,1.3,.6,.4,-.7,-1.2],wand=(3.5,7.5,4.5)),
 dict(name="Sturmfall",mitte=(156.5,-20.5),vor=(-.872,.49),s=[-16,-9,-6.5,0,.9,3.2,3.9,6.3,6.9,8.5,10.5,13,18],t=[23,21.5,16.6,16.5,9.3,9.1,5.0,4.8,1.6,1.4,.9,-.8,-1.2],wand=(5.5,10,6))
]
def smooth(a,b,t):
 t=np.clip((t-a)/(b-a),0,1);return t*t*(3-2*t)
def fallkoord(f,x,z):
 # Local (s,b) like Rinne.ort: s downstream, b across (quer = (-vor_z,vor_x)).
 vx,vz=f['vor'];l=np.hypot(vx,vz);vx/=l;vz/=l
 dx,dz=x-f['mitte'][0],z-f['mitte'][1]
 return dx*vx+dz*vz,-dx*vz+dz*vx
def imfall(x,z,rand=0):
 for f in FAELLE:
  s,b=fallkoord(f,x,z)
  if -10-rand<s<14+rand and abs(b)<14+rand:return True
 return False
def layout():
 z,x=np.mgrid[ZS:ZE+.01:1/N,XS:XE+.01:1/N].astype('f')
 def noise(n,k=0):
  a=np.random.default_rng(9981+n+k).normal(0,.71,(n+2,n+2)).astype('f')
  return map_coordinates(a,[(z-ZS)/(ZE-ZS)*n,(x-XS)/(XE-XS)*n],order=3)
 hx=np.zeros_like(x);mass=hx.copy()
 clear=np.full_like(x,-200);path=-clear.copy()
 def blend(d,h):
  nonlocal hx,mass,clear
  f=(1+np.maximum(0,-d/3.6)**2)**-1.6
  hx+=h*f;mass+=f
  clear=np.maximum(clear,d)
 for a in zones:
  radius=np.hypot(z-a['z'],x-a['x'])
  blend(a['r']-radius,a['h'])
 for i,road in enumerate(roads):
  a=zones[road['from']];b=zones[road['to']]
  dx,dz=b['x']-a['x'],b['z']-a['z']
  u=np.clip(((x-a['x'])*dx+(z-a['z'])*dz)/(dx*dx+dz*dz),0,1)
  gap=np.hypot(x-a['x']-u*dx,z-a['z']-u*dz)
  height=a['h']+(b['h']-a['h'])*smooth(.14,.86,u)
  blend(road['r']-gap,height)
  path=np.minimum(path,gap-(1.55 if road['r']>6 else 1.18))
 h=gaussian_filter(hx/mass,2.5)
 # Keep the camp foundation level and let the outlying terrain rise in layered terraces. Noise counts are doubled for the doubled extent (same metres per feature).
 h+=.24*noise(34)+.067*noise(102)+.018*noise(118)
 for i in [0,2,4,6,7,8,11,12,*range(20,len(zones))]:
  q=zones[i]
  d=np.hypot(x-q['x'],z-q['z'])
  h+=(q['h']-h)*smooth(q['r'],q['r']*(.85 if i==0 else .44),d)
 h+=(7.2-h)*smooth(8,5,np.abs(z+23.5))*smooth(10,6,np.abs(x))
 n=noise(44)+.38*noise(86)+.13*noise(114)
 outer=smooth(.6,-7.2,clear+.34*noise(104))
 # Three low waters: the misty tarn beside the aqueduct ford, the storm tarn at the east boss and the weir pool. Roads and clearings stay dry as causeways.
 def teich(cx,cz,rx,rz):return smooth(1,.55,np.hypot((x-cx)/rx,(z-cz)/rz))
 lake=np.maximum(np.maximum(teich(55,8,38,36),teich(140,-8,30,26)),teich(74,62,26,22))
 rock=smooth(-4,-21,clear)*(7+12*np.clip(noise(26),-.2,1.5))
 h+=outer*(2.9+1.62*n+rock)*(1-lake)-outer*lake*(h+.8+.49*n)
 h+=outer*smooth(-45,-200,z)*(6+8*noise(24))
 # A closed rampart behind the gate: nothing but the gate corridor (12->5) joins the pilgrim side to the camp side.
 h+=outer*smooth(12,6,np.abs(z+28))*smooth(8,16,np.abs(x))*smooth(110,98,np.abs(x))*(1-smooth(-3,1,clear))*(10+3*noise(20))
 # The world rim climbs into the far ranges so no terrain edge shows.
 rim=np.minimum(np.minimum(x-XS,XE-x),np.minimum(z-ZS,ZE-z))
 h+=outer*smooth(40,2,rim)*(9+6*noise(16))
 # Waterfall cliffs: a high feeding massif, stepped ground under each shelf and gorge walls. Clearings stay untouched.
 for f in FAELLE:
  s,b=fallkoord(f,x,z)
  top=np.interp(s,f['s'],f['t'])+f['wand'][2]*smooth(f['wand'][0],f['wand'][1],np.abs(b))*smooth(-9,-5,s)*smooth(11,7,s)
  wgt=smooth(30,19,np.abs(b))*smooth(-22,-15,s)*smooth(15,10,s)*smooth(1,-4,clear)
  h+=(top-h)*wgt
 # Keep the pilgrim tower distinct against the sky rather than burying it in a slope.
 h=16.09+(h-16.09)*(1-smooth(-190,-195,z)*smooth(17,11,np.abs(x-3)))
 h+=(noise(144)*.375+noise(142)*.167+noise(232)*.084)*smooth(0,-5,clear)
 h=-4.+np.maximum(0,h+4)
 h=np.where(h>25,25+6.84*np.tanh((h-25.)/6.84),h)
 h=np.clip(h,-4,32.6)
 tint=np.clip(.76+noise(48)*.17+noise(156)*.1+noise(190)*.08,.24,1.03)
 dirt=smooth(.81,-.6,path+.46*noise(124)+.2*noise(182))
 grid=(h*1000).round().astype('<i2')
 D.mkdir(parents=True,exist_ok=True);Q.mkdir(parents=True,exist_ok=True)
 with gzip.open(D/'Hang2.gz','wb',compresslevel=5) as f:
  f.write(struct.pack('<6i',0x31474E48,grid.shape[1],grid.shape[0],N,XS,ZS)+grid.tobytes())
 np.savez_compressed(Q/'Grund.npz',x=x,z=z,h=grid.astype('f')*.001,clear=clear,dirt=dirt,path=path,tint=tint)
 record(D/'Weg2.json',g)
 record(D/'Anbau2.json',dict(obstacles=[]))
 geschichten=json.loads(Path(__file__).with_name('auftraege.json').read_text(encoding='utf-8'))
 assert len(geschichten.get('records',[]))==3 and [r['id'] for r in geschichten['records']]==[9,10,11] and 'lines' in geschichten
 record(D/'Geschichten2.json',geschichten)
 print(grid.shape,'landmarks',len(shrines),'animals',len(spawn),'areas',len(zones),'paths',len(roads),flush=True)
if __name__=='__main__':layout()
