"""Straßenszene aus dem Baukasten: Zeile, Markt, Gasse, Kai und Leuchtturm. blender -b -P stadtbild.py -- gasse|markt|hafen|turm|luft|wand|nah
GUETE=.4 schnelle Probe, STUFE=0 nah, 1 weit, 2 fern (die Mittelstufe liegt nicht als Probe vor)."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from baukasten import *;from bild import *
import baukasten
wer=sys.argv[sys.argv.index('--')+1];Q=float(os.environ.get('GUETE','1'));ST=int(os.environ.get('STUFE','0'));bpy.ops.wm.read_factory_settings(use_empty=True)
CA={};SUM={}
def netz_(n):
    if n in CA:return CA[n]
    if os.path.exists(f'{ARBEIT}/ganz-{n}.npz'):
        d=np.load(f'{ARBEIT}/ganz-{n}.npz');e=str(ST);N=Netz(*(d[k+e] for k in('co','tri','no','uv','fa','mat')));L=json.load(open(f'{ARBEIT}/haus-{n}.json'))['licht']
    else:N=laden(n)[0][min(ST,2)];L=[]
    o=objekt(N,n);bpy.context.collection.objects.unlink(o);CA[n]=(o.data,L,len(N.tri));return CA[n]
def her(n,x,y,z=0,d=0,s=1.,lichter=True):
    me,L,t=netz_(n);o=bpy.data.objects.new(n,me);o.location=(x,y,z);o.rotation_euler=(0,0,math.radians(d));o.scale=(s,)*3;bpy.context.collection.objects.link(o);SUM[n]=SUM.get(n,0)+t;a=math.radians(d)
    if lichter:
        for l in L:
            p,h,q=l['ort'];w=l['staerke'];aussen=w<.5
            if aussen or wer!='luft':lampe((x+p*math.cos(a)-q*math.sin(a),y+p*math.sin(a)+q*math.cos(a),z+h),(30 if aussen else 14)*w,(1,.56,.24),.07)
R=random.Random(7)
# Zeile an der Nordseite, Blick nach -y
x=0
for n,w in(('stadt_kontor',8),('stadt_kraemer',4),('stadt_erker',6),('stadt_backstein',6),('stadt_fischer',4),('stadt_laube',6),('stadt_eckhaus',6)):her(n,x,0);x+=w
# Gegenseite der Gasse, Blick nach +y
x=40
for n,w in(('stadt_backstein',6),('stadt_fischer',4),('stadt_erker',6)):her(n,x,-7,0,180);x-=w
# Westzeile, Blick nach +x
y=-14
for n,w in(('stadt_laube',6),('stadt_kraemer',4),('stadt_erker',6)):her(n,-5,y,0,90);y+=w
KY=-22 # Kaikante
for i in range(-7,17):
    for j in range(-6,1):
        X,Y=i*4,j*4-0.
        if Y+4<=0 and Y>=-20 and not(X>=24 and X<40 and Y+4<=-8 and Y>=-16):
            if Y==-4 and X>=-4:her('platz_rinne',X,Y);her('platz_kopf_klein',X,Y+2);her('platz_pfuetze_klein' if X in(12,32,44) else 'platz_kopf_klein',X+2,Y+2)
            elif Y==-8:her('platz_spur',X,Y+2);her('platz_kopf_klein',X,Y);her('platz_kopf_klein',X+2,Y) # Fahrweg vor der Zeile
            elif Y==-20:her('platz_spur',X,Y);her('platz_pfuetze_klein' if X in(8,28) else 'platz_kopf_klein',X,Y+2);her('platz_kopf_klein',X+2,Y+2) # Weg am Kai
            elif (X,Y) in((16,-16),(0,-12),(44,-12)):her('platz_pfuetze',X,Y)
            else:her('platz_kopf',X,Y)
    her('platz_platten',i*4,-22)
for i in range(-14,34):
    X=i*2
    if X in(16,18):continue
    her('kai_feld_ring' if i%4==1 else 'kai_feld_leiter' if i%11==3 else 'kai_feld',X,KY)
    if i%3==0:her('kai_poller',X+.3,KY+.95)
her('kai_treppe',16,KY-.0)
bx,by=12.,-10.5;her('brunnen',bx,by)
W=bpy.data.materials.new('Wasser');W.use_nodes=True;q=W.node_tree.nodes['Principled BSDF'];q.inputs['Base Color'].default_value=(.018,.045,.05,1);q.inputs['Roughness'].default_value=.06;no=W.node_tree.nodes.new('ShaderNodeTexNoise');no.inputs['Scale'].default_value=1.4;no.inputs['Detail'].default_value=5;co=W.node_tree.nodes.new('ShaderNodeNewGeometry');W.node_tree.links.new(co.outputs['Position'],no.inputs['Vector']);bu=W.node_tree.nodes.new('ShaderNodeBump');bu.inputs['Strength'].default_value=.35;bu.inputs['Distance'].default_value=.12;W.node_tree.links.new(no.outputs[0],bu.inputs['Height']);W.node_tree.links.new(bu.outputs[0],q.inputs['Normal'])
def flaeche(v,mat):m=bpy.data.meshes.new('F');m.from_pydata(v,[],[list(range(len(v)))]);m.materials.append(mat);o=bpy.data.objects.new('F',m);bpy.context.collection.objects.link(o)
flaeche([(-900,-1200,-1.5),(900,-1200,-1.5),(900,KY+.2,-1.5),(-900,KY+.2,-1.5)],W)
for r,z in((1.97,.92),(.69,2.16)):flaeche([(bx+r*math.cos(t),by+r*math.sin(t),z) for t in np.linspace(0,2*PI,33)[:-1]],W)
if wer!='luft' or 1:
    for i in range(4): # Wasserstrahlen nur für das Bild
        a=i*PI/2+PI/8-PI/2;c=bpy.data.curves.new('S','CURVE');c.dimensions='3D';c.bevel_depth=.014;s=c.splines.new('POLY');s.points.add(12)
        for k in range(13):t=k/12;r=.84+.62*t;s.points[k].co=(bx+r*math.cos(a),by+r*math.sin(a),1.55-.1*t-.55*t*t,1)
        c.materials.append(W);bpy.context.collection.objects.link(bpy.data.objects.new('S',c))
her('seitenwand_10',-15,-14.);her('seitenwand_8',40,-15,0,90) # freie Brandwände
for n,X,Y,d in(('laub',3.2,-3.6,20),('laub_rand',10.2,-.55,0),('laub',19.4,-14.2,70),('laub',27.6,-4.7,10),('laub_rand',25.5,-6.3,180),('laub',14.2,-7.0,140),('laub_rand',31.5,-.5,0),('laub',-3.4,-1.2,0),('laub',36.4,-1.5,200),
 ('netzhaufen',13.4,-20.6,10),('netzhaufen',28.7,-20.9,60),('koerbe',22.6,-20.9,20),('koerbe',9.1,-19.0,-30),('koerbe',7.6,-6.9,80),('seilrolle',14.9,-21.0,0),('seilrolle',24.0,-21.1,90),('seilrolle',3.0,-20.9,30),('karren',14.4,-4.7,72),('karren',34.5,-18.4,15),
 ('moewenspuren',5.5,-21.4,0),('moewenspuren',12.3,-21.5,170),('moewenspuren',20.9,-21.4,10),('moewenspuren',33.0,-21.5,0),('moewenspuren',39.2,-21.4,180),('moewenspuren',11.0,-14.2,40)):
    her(n,X,Y,.012 if n.startswith(('laub','moe')) else 0,d)
her('kran_fuss',27,KY+2.6);her('kran_oben',27,KY+2.6,0,-14)
TX,TY=57,-9;her('leuchtturm',TX,TY,0,-90)

for X,Y,n,d in((9,-5.2,'laternenpfahl',20),(17,-5.4,'laternenpfahl',160),(3,-17.5,'laternenpfahl',60),(24.5,-15,'laternenpfahl',200),(43,-3,'laternenpfahl',180),(33,-18.6,'laternenpfahl',90),
 (23.2,-19.4,'fischkisten',12),(21.9,-19.9,'reusen',70),(30.6,-19.6,'reusen',15),(31.9,-20.3,'fass',0),(32.5,-19.7,'fass',40),(32.0,-19.1,'kiste',14),(30.2,-20.7,'sack',10),(10.8,-19.8,'netzgestell',8),(6.2,-20.6,'reusen',-20),(4.7,-20.4,'fischkisten',4),(-2.6,-19.6,'fass',0),(-2.0,-20.2,'fass',50),(1.6,-20.3,'kiste',-12),(1.7,-20.35,'kiste',20),(31.2,-6.6,'fass',0),(30.6,-6.45,'sack',50),(35.5,-.7,'bank',0),(27.4,1.1,'kiste',5),(26.5,-16.6,'anker',90)):
    her(n,X,Y,.62 if n=='kiste' and X==1.7 else 0,d);n=='laternenpfahl' and lampe((X+.55*math.cos(math.radians(d)),Y+.55*math.sin(math.radians(d)),2.70),22,(1,.56,.24),.07)
her('waescheleine_hemden',30.4,-6.75,5.6,80,1.11);her('waescheleine',35.4,-6.75,6.9,97,1.10);her('waescheleine_hemden',38.6,-.1,4.6,-91,1.09)
for X,Y,d in((18.6,-9.5,75),(5.4,-7.2,-15),(6.6,-14.6,200)):
    n=[f for f in(("stand_gemuese","stand_fisch","stand_leer")[int(X)%3],) if os.path.exists(f'{ARBEIT}/{f}.npz') or os.path.exists(f'{ARBEIT}/ganz-{f}.npz')]
    if n:her(n[0],X,Y,0,d)
if os.path.exists(f'{ARBEIT}/boot.npz'):her('boot',13.5,KY-2.2,-1.55,84);her('boot',35,KY-2.6,-1.55,97)
szene(lambda x,y:True,grasn=0,z0=-4.,sonne={'gasse':(-62,24),'markt':(-50,17),'hafen':(-42,13),'turm':(-60,12),'luft':(-45,24),'wand':(-24,28),'nah':(-28,30)}[wer],glut=.9);erde=bpy.data.materials['erde'];flaeche([(-60,KY+.3,-.32),(75,KY+.3,-.32),(75,90,-.32),(-60,90,-.32)],erde)
KA=dict(wand=((-8.2,-30.5,1.9),(-8.6,-14,4.7),25),nah=((21.6,-6.2,1.75),(13.6,0,4.5),30),gasse=((19.0,-4.1,1.65),(46,-3.7,5.3),25),markt=((20.2,-19.6,1.75),(5.8,-3.0,4.9),23),hafen=((44,-36,3.2),(15,-9,4.6),29),turm=((36.,-20.4,1.75),(55.2,-10.5,8.6),27),luft=((44,-50,26),(17,-8,2),30))
v,t,b=KA[wer];print('BILD Dreiecke',sum(SUM.values()),flush=True);bild(f'{ARBEIT}/stadt-{wer}{ST or ""}.jpg',v,t,b,tuple(int(k*(Q+1)/2) for k in(1600,1000)),max(16,int(56*Q)))
