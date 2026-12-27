"""Eigene Materialien der Mühle in Material Maker 1.8 (O162). Schreibt je Stoff eine .ptex, exportiert sie und legt die Karten so ab, wie Spiel und Backlauf sie lesen.
python -X utf8 muehlstoffe.py [quader bruchstein putzmauer muehlstein altholz eisen] [--nur-ptex] [--klein]
Die .ptex lassen sich im Programmfenster öffnen und weiterbearbeiten. Alle Knoten kommen ohne Puffer aus: Mit Puffern bleibt der Export
über die Kommandozeile in 1.8 beim Laden der ersten Karte stehen, ohne Meldung. Normale und Verdeckung rechnet deshalb relief() aus der Höhe."""
import sys,os,json,math,subprocess,time,numpy as np
from PIL import Image
HIER=os.path.dirname(os.path.abspath(__file__));Z=next(p for p in(os.path.abspath(HIER+'/../../'+'../'*i) for i in range(7)) if os.path.isdir(p+'/Fremdwerkzeug'))
MM=Z+'/Fremdwerkzeug/material-maker/material_maker_1_8_windows/material_maker.exe';PTEX=HIER+'/stoffe-mm';ROH=Z+'/Pruefung/haeuser-arbeit/mm'
RELIEF={}
class Aus: # Ausgang eines Knotens
    def __init__(s,g,n,p=0,t='f'):s.g,s.n,s.p,s.t=g,n,p,t
    def nr(s,p,t='f'):return Aus(s.g,s.n,p,t)
class Graph:
    def __init__(s,name):s.name=name;s.k=[];s.v=[];s.i=0
    def knoten(s,typ,par=None,ein=(),t='f',modell=None,titel=None):
        s.i+=1;n=f'{titel or typ}_{s.i}';d=dict(name=n,type=typ,node_position=dict(x=(s.i%9)*260-2600,y=(s.i//9)*260),parameters=par or {},seed_int=s.i*7919,seed=0)
        if modell:d['shader_model']=modell
        s.k.append(d)
        for j,e in enumerate(ein):
            if e is not None:s.v.append({'from':e.n,'from_port':e.p,'to':n,'to_port':j})
        return Aus(s,n,0,t)
    # Bausteine aus der Bibliothek
    def fbm(s,x,y,okt=5,p=.55,art=1):return s.knoten('fbm2',dict(noise=art,scale_x=x,scale_y=y,folds=0,iterations=okt,persistence=p,offset=0))
    def faser(s,x,y):return s.knoten('noise_anisotropic',dict(scale_x=x,scale_y=y,smoothness=1,interpolation=1))
    def zellen(s,x,y,zufall=.85):return s.knoten('voronoi2',dict(scale_x=x,scale_y=y,stretch_x=1,stretch_y=1,intensity=1,randomness=zufall))
    def quader(s,reihen,fuge,fase,rund,mini=.3):return s.knoten('bricks_uneven3',dict(rows=reihen,iterations=8,min_size=mini,mortar=fuge,bevel=fase,round=rund,corner=.1))
    def zufall(s,fuell):return s.knoten('fill_to_random_grey2',dict(edgecolor=.5),[fuell])
    # Eigene Knoten
    def los(s,q):
        """Zufallswert je Stein aus dem RGBA-Ausgang von bricks_uneven3 (die Zufallsknoten der Bibliothek nehmen nur „fill“)."""
        return s.knoten('shader',{},[q],'f',dict(name='Los',code='vec2 $(name_uv)_o = $q($uv).xy;\n',**{'global':'','instance':''},inputs=[dict(name='q',type='rgba',label='Steine',default='vec4(0.0)')],outputs=[dict(type='f',f='rand($(name_uv)_o+vec2(0.137,0.731))')],parameters=[]),'los')
    def formel(selbst,text,titel='Formel',t_='f',/,**ein):
        """Rechnung in GLSL; Eingänge a, b, c ... heißen im Text $a, $b ..."""
        ein_=[dict(name=k,type=v.t,label=k,default='0.0' if v.t=='f' else 'vec3(0.0)') for k,v in ein.items()];code=''.join(f"{'float' if v.t=='f' else 'vec3'} $(name_uv)_{k} = ${k}($uv);\n" for k,v in ein.items())
        for k in ein:text=text.replace('$'+k,f'$(name_uv)_{k}')
        return selbst.knoten('shader',{},ein.values(),t_,dict(name=titel,code=code,**{'global':'','instance':''},inputs=ein_,outputs=[{'type':t_,t_:text}],parameters=[]),titel.lower())
    def biegen(s,q,wx,wy,k):
        """Verschiebt das Bild q um k mal Rauschen, damit Kanten nicht gerade laufen."""
        e=lambda n,l:dict(name=n,type='f',label=l,default='0.5')
        return s.knoten('shader',{},[q,wx,wy],'f',dict(name='Biegen',code='',**{'global':'','instance':''},inputs=[e('q','Bild'),e('x','x'),e('y','y')],outputs=[dict(type='f',f=f'$q(fract($uv+{k}*(vec2($x($uv),$y($uv))-0.5)))')],parameters=[]),'biegen')
    def fertig(s,farbe,rau,h,tiefe,metall=None,weite=.012):
        """tiefe: Höhenspanne geteilt durch Kachelbreite; weite: Reichweite der Verdeckung in Kacheln. Die Höhe geht mit 16 Bit hinaus (oberes Byte im Höhenbild, unteres im Verdeckungskanal), relief() rechnet daraus Normale und Verdeckung."""
        RELIEF[s.name]=tiefe,weite;p=dict(albedo_color=dict(type='Color',r=1,g=1,b=1,a=1),metallic=1 if metall else 0,roughness=1,emission_energy=1,normal=1,ao=1,depth_scale=.5,flags_transparent=False,sss=0,size=11)
        s.k.append(dict(name='Material',type='material',node_position=dict(x=0,y=0),parameters=p,seed_int=0))
        for j,q in((0,farbe),(1,metall),(2,rau),(5,s.formel('fract(clamp($a,0.0,0.9999)*255.0)','Unteres Byte',a=h)),(6,s.formel('1.0-floor(clamp($a,0.0,0.9999)*255.0)/255.0','Oberes Byte',a=h))):
            if q:s.v.append({'from':q.n,'from_port':q.p,'to':'Material','to_port':j})
    def schreibe(s):
        os.makedirs(PTEX,exist_ok=True);f=f'{PTEX}/{s.name}.ptex';json.dump(dict(name=s.name,label=s.name,type='graph',node_position=dict(x=0,y=0),parameters={},seed_int=0,longdesc='',shortdesc='',nodes=s.k,connections=s.v),open(f,'w',encoding='utf8',newline='\n'),indent=1,ensure_ascii=False);return f
def c(h):return 'vec3(%.3f,%.3f,%.3f)'%tuple(int(h[i:i+2],16)/255 for i in(0,2,4))
# ---------------------------------------------------------------- Stoffe
def quader():
    """Behauener Quader in unruhigen Lagen: bestoßene Kanten, Hiebspuren, tief ausgewaschene Fugen, Moos in den Fugen. Kachel 2,4 m."""
    g=Graph('muehle_quader');x,y=g.fbm(4,4,6,.62),g.fbm(5,4,6,.62);q=g.quader(7,.05,.16,.16,.15);st=g.biegen(q,x,y,.05);ton=g.biegen(g.los(q.nr(1,'rgba')),x,y,.05)
    grob,fein,korn=g.fbm(7,7,5),g.fbm(34,34,5,.6),g.fbm(110,110,3,.6);hieb=g.faser(26,120);poren=g.zellen(56,56,1);moos=g.fbm(9,9,6,.62)
    ist=g.formel('smoothstep(0.02,0.62,$a+($b-0.5)*0.55)','Steinform',a=st,b=fein)
    h=g.formel('clamp($s*(0.60+0.16*($t-0.5)+0.26*($g-0.5)+0.10*($f-0.5)+0.045*($i-0.5))-0.10*smoothstep(0.16,0.02,$p)*$s*smoothstep(0.45,0.65,$g)+(1.0-$s)*(0.13+0.10*$f)+0.03*($k-0.5),0.0,1.0)','Höhe',s=ist,t=ton,g=grob,f=fein,i=hieb,p=poren,k=korn)
    f=g.formel(f"mix(mix({c('5c5244')},{c('857a68')},clamp(0.5*$t+0.9*($g-0.25),0.0,1.0)),{c('6f5a44')},smoothstep(0.62,0.9,$t)*0.7)*(0.78+0.44*$f)",'Steinton','rgb',t=ton,g=grob,f=fein)
    f=g.formel(f"mix({c('564b3c')}*(0.7+0.6*$f),$c*(0.93+0.14*$k),smoothstep(0.15,0.75,$s))",'Fuge','rgb',f=fein,c=f,k=korn,s=ist)
    f=g.formel(f"mix($c,mix({c('2c3318')},{c('5b6330')},$f),smoothstep(0.50,0.64,$m+0.16*(1.0-$s))*0.62)",'Moos','rgb',c=f,f=fein,m=moos,s=ist)
    g.fertig(f,g.formel('clamp(0.80+0.16*$f-0.10*$g,0.0,1.0)','Rauheit',f=fein,g=grob),h,.023);return g
def bruchstein():
    """Bruchstein aus Findlingen: gewölbte, ungleich große Steine in dunklem Mörtel. Kachel 2,8 m."""
    g=Graph('muehle_bruchstein');x,y=g.fbm(4,4,4),g.fbm(5,5,4);z=g.zellen(6,9,.9);rand=g.biegen(z.nr(1),x,y,.055);ton=g.biegen(g.zufall(z.nr(2,'fill')),x,y,.055);zwick=g.biegen(g.zellen(23,27,.9).nr(1),x,y,.03)
    grob,fein,korn=g.fbm(8,8,5),g.fbm(38,38,5,.6),g.fbm(120,120,3,.6);riss=g.fbm(6,14,5,.6);nass=g.fbm(3,5,5,.6)
    ist=g.formel('smoothstep(0.012,0.085,$a+($b-0.5)*0.05)','Steinform',a=rand,b=fein);wolb=g.formel('sqrt(clamp($a*2.6,0.0,1.0))','Wölbung',a=rand)
    h=g.formel('clamp($s*(0.40+0.26*$w+0.18*($t-0.5)+0.20*($g-0.5)+0.10*($f-0.5)-0.05*smoothstep(0.018,0.0,abs($r-0.5)))+(1.0-$s)*(0.22+0.13*smoothstep(0.02,0.16,$z)+0.07*$f)+0.03*($k-0.5),0.0,1.0)','Höhe',s=ist,w=wolb,t=ton,g=grob,f=fein,r=riss,z=zwick,k=korn)
    f=g.formel(f"mix(mix({c('4f4a42')},{c('8d8069')},clamp($t*0.85+0.5*($g-0.4),0.0,1.0)),{c('74543c')},smoothstep(0.72,0.95,$t)*0.65)*(0.76+0.48*$f)",'Steinton','rgb',t=ton,g=grob,f=fein)
    f=g.formel(f"mix(mix({c('4a4136')},{c('6b5f4d')},$f),$c*(0.92+0.16*$k),$s)",'Mörtel','rgb',f=fein,c=f,k=korn,s=ist);f=g.formel('$c*(1.0-0.34*smoothstep(0.48,0.66,$n))','Feuchte','rgb',c=f,n=nass)
    g.fertig(f,g.formel('clamp(0.88+0.10*$f-0.30*smoothstep(0.48,0.66,$n),0.0,1.0)','Rauheit',f=fein,n=nass),h,.026,weite=.010);return g
def putzmauer():
    """Alter Kalkputz, in Schollen abgeplatzt, darunter flache Lagersteine. Kachel 2,5 m."""
    g=Graph('muehle_putzmauer');x,y=g.fbm(5,5,4),g.fbm(7,7,4);q=g.quader(14,.05,.14,.14,.12);st=g.biegen(q,x,y,.026);ton=g.biegen(g.los(q.nr(1,'rgba')),x,y,.026);grob,fein,korn=g.fbm(6,6,5),g.fbm(30,30,5,.6),g.fbm(120,120,3,.6)
    platz=g.fbm(3,3,6,.52);netz=g.biegen(g.zellen(7,7,1).nr(1),x,y,.05);fleck=g.fbm(4,7,5,.6);ist=g.formel('smoothstep(0.02,0.6,$a+($b-0.5)*0.5)','Steinform',a=st,b=fein)
    p=g.formel('smoothstep(0.500,0.512,$a+0.05*($b-0.5))','Putzrest',a=platz,b=fein);duenn=g.formel('smoothstep(0.47,0.60,$a+0.05*($b-0.5))','Putzdicke',a=platz,b=fein);r=g.formel('smoothstep(0.016,0.0,$a)*smoothstep(0.42,0.60,$b)','Haarriss',a=netz,b=grob)
    h=g.formel('clamp(mix($s*(0.40+0.16*($t-0.5)+0.12*($f-0.5))+(1.0-$s)*(0.14+0.08*$f),0.58+0.16*$d+0.10*($g-0.5)+0.05*($f-0.5)-0.10*$r,$p)+0.02*($k-0.5),0.0,1.0)','Höhe',s=ist,t=ton,f=fein,d=duenn,g=grob,r=r,p=p,k=korn)
    f=g.formel(f"mix(mix({c('31291f')},{c('473c30')},$f),mix({c('5a4b3c')},{c('7f6d58')},$t)*(0.76+0.48*$f),$s)",'Lagerstein','rgb',f=fein,t=ton,s=ist)
    w=g.formel(f"mix({c('8a7d68')},{c('a89c86')},clamp($g*1.5-0.25,0.0,1.0))*(0.86+0.28*$f)*(1.0-0.40*smoothstep(0.46,0.70,$n))*(1.0-0.45*$r)",'Kalkputz','rgb',g=grob,f=fein,n=fleck,r=r)
    g.fertig(g.formel('mix($a,$b*mix(0.72,1.0,$d),$p)','Farbe','rgb',a=f,b=w,d=duenn,p=p),g.formel('clamp(0.90-0.14*smoothstep(0.46,0.70,$n)+0.08*($f-0.5),0.0,1.0)','Rauheit',n=fleck,f=fein),h,.026);return g
def muehlstein():
    """Süßwasserquarz: heller Stein mit offenen Poren und Adern. Kachel 0,8 m."""
    g=Graph('muehle_muehlstein');x,y=g.fbm(6,6,4),g.fbm(5,5,4);grob,fein,korn=g.fbm(5,5,5),g.fbm(26,26,5,.6),g.fbm(100,100,3,.6);loch=g.biegen(g.zellen(22,22,1),x,y,.05);loch2=g.biegen(g.zellen(60,60,1),x,y,.02);wo=g.fbm(6,6,4);ader=g.fbm(3,7,5,.55);hieb=g.faser(14,90)
    l=g.formel('max(smoothstep(0.20,0.06,$a+0.10*($f-0.5))*smoothstep(0.46,0.60,$w),0.45*smoothstep(0.17,0.05,$b+0.35*abs($f-0.5))*smoothstep(0.54,0.46,$f))','Poren',a=loch,b=loch2,w=wo,f=fein)
    h=g.formel('clamp(0.66+0.20*($g-0.5)+0.16*($f-0.5)+0.05*($i-0.5)+0.05*($k-0.5)-0.42*$l,0.0,1.0)','Höhe',g=grob,f=fein,i=hieb,k=korn,l=l)
    f=g.formel(f"mix(mix({c('867d6c')},{c('b0a690')},clamp($g*1.6-0.3,0.0,1.0)),{c('94765a')},smoothstep(0.045,0.0,abs($a-0.5))*0.55)*(0.80+0.40*$f)*(1.0-0.58*$l)",'Farbe','rgb',g=grob,a=ader,f=fein,l=l)
    g.fertig(f,g.formel('clamp(0.90+0.08*($f-0.5)+0.06*$l,0.0,1.0)','Rauheit',f=fein,l=l),h,.018,weite=.02);return g
def altholz():
    """Altes, nass gewordenes Eichenholz ohne Dielenfugen; Faser längs x. Kachel 1,0 m."""
    g=Graph('muehle_altholz');x,y=g.fbm(2,7,4),g.fbm(2,9,4);fa=g.biegen(g.faser(5,150),x,y,.022);fb=g.biegen(g.faser(9,420),x,y,.012);jahr=g.biegen(g.fbm(1,13,3,.5),x,y,.05);riss=g.biegen(g.fbm(2,46,3,.5),x,y,.022);wo=g.fbm(3,9,4);fleck=g.fbm(3,5,5,.6);wurm=g.zellen(40,40,1)
    r=g.formel('smoothstep(0.36,0.29,$a)*smoothstep(0.44,0.58,$b)','Trockenriss',a=riss,b=wo);w=g.formel('smoothstep(0.075,0.045,$a)*smoothstep(0.64,0.72,$b)','Wurmloch',a=wurm,b=fleck)
    h=g.formel('clamp(0.62+0.24*($a-0.5)+0.12*($b-0.5)+0.22*($j-0.5)-0.46*$r-0.40*$w,0.0,1.0)','Höhe',a=fa,b=fb,j=jahr,r=r,w=w)
    f=g.formel(f"mix(mix({c('4b3727')},{c('8a6a4a')},clamp($j*1.3-0.15+0.40*($a-0.5),0.0,1.0)),{c('6d6455')},smoothstep(0.52,0.70,$f)*0.45)*(0.84+0.32*$b)*(1.0-0.72*max($r,$w))",'Farbe','rgb',j=jahr,a=fa,f=fleck,b=fb,r=r,w=w)
    g.fertig(f,g.formel('clamp(0.70+0.14*$a+0.12*$r,0.0,1.0)','Rauheit',a=fa,r=r),h,.010,weite=.008);return g
def eisen():
    """Geschmiedetes Eisen: Hammerspuren, Zunder, Rostnarben. Kachel 0,5 m."""
    g=Graph('muehle_eisen');x,y=g.fbm(6,6,4),g.fbm(7,7,4);schlag=g.biegen(g.zellen(13,13,.9),x,y,.04);grob,fein,korn=g.fbm(5,5,6,.6),g.fbm(24,24,5,.62),g.fbm(90,90,3,.6);narbe=g.biegen(g.zellen(46,46,1),x,y,.02)
    ro=g.formel('smoothstep(0.44,0.66,$a+0.45*($b-0.5))','Rost',a=grob,b=fein);na=g.formel('smoothstep(0.30,0.05,$a+0.5*abs($f-0.42))*$b*0.8','Narben',a=narbe,b=ro,f=fein)
    h=g.formel('clamp(0.52+0.30*(clamp($a,0.0,1.0)-0.5)+0.10*$r*$f+0.05*($k-0.5)-0.30*$n,0.0,1.0)','Höhe',a=schlag,r=ro,f=fein,k=korn,n=na)
    f=g.formel(f"mix({c('4a4643')}*(0.78+0.44*$f),mix({c('35211a')},{c('6e4128')},clamp($f*1.5-0.3,0.0,1.0))*(0.85+0.30*$k)*(1.0-0.45*$n),$r)",'Farbe','rgb',f=fein,k=korn,n=na,r=ro)
    g.fertig(f,g.formel('clamp(mix(0.44+0.20*$f,0.90,$r),0.0,1.0)','Rauheit',f=fein,r=ro),h,.010,g.formel('0.90*(1.0-0.88*$r)','Metall',r=ro));return g
STOFFE=dict(quader=quader,bruchstein=bruchstein,putzmauer=putzmauer,muehlstein=muehlstein,altholz=altholz,eisen=eisen)
def platz():
    """Kurzer Werkzeuglauf, kein Spielplatz nötig (Koordination, 24.12.2026): mindestens 6 GB frei, keine Messpause, kein Bau in Unity-schmiede."""
    import ctypes;sys.path.insert(0,Z+'/Werkzeug');import messpause
    class M(ctypes.Structure):_fields_=[('l',ctypes.c_ulong),('p',ctypes.c_ulong)]+[(x,ctypes.c_ulonglong) for x in 'abcdefg']
    m=M();m.l=ctypes.sizeof(M);ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m))
    if messpause.aktiv() or m.b/2**30<6:return False
    o=subprocess.run(['powershell','-NoProfile','-Command',"$ErrorActionPreference='Stop'; Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | ForEach-Object { $_.CommandLine }; 'abfrage-vollstaendig'"],capture_output=True,text=True,errors='replace').stdout.lower()
    return 'abfrage-vollstaendig' in o and 'unity-schmiede' not in o
def exportiere(dateien,groesse,zeit=120):
    """Ein Graph nach dem anderen, jeder mit eigener Zeitgrenze. Gibt die Namen zurück, bei denen es nicht ging."""
    os.makedirs(ROH,exist_ok=True);fehlt=[]
    for f in dateien:
        n=os.path.splitext(os.path.basename(f))[0]
        if not platz():print(n,'kein Platz, nicht gestartet');fehlt.append(n);continue
        for k in('albedo','maskmap','height'):
            if os.path.exists(f'{ROH}/{n}_{k}.png'):os.remove(f'{ROH}/{n}_{k}.png')
        t0=time.time();log=f'{ROH}/{n}.log'
        p=subprocess.Popen([MM,'--export-material','--size',str(groesse),'--target','Unity/HDRP','-o',ROH.replace(os.sep,'/'),f.replace(os.sep,'/')],stdout=open(log,'w'),stderr=subprocess.STDOUT)
        try:p.wait(zeit);was=f'Code {p.returncode}'
        except subprocess.TimeoutExpired:p.kill();p.wait();was=f'nach {zeit} s abgebrochen'
        da=all(os.path.exists(f'{ROH}/{n}_{k}.png') for k in('albedo','maskmap','height'));print(n,was,f'{time.time()-t0:.0f} s','Karten da' if da else 'KARTEN FEHLEN, siehe '+log,flush=True)
        if not da:fehlt.append(n)
    return fehlt
# Heutiges Mittel der Wandbilder, die ersetzt werden (linear): Wand bleibt im Schnitt so hell wie bisher, das Licht der Mühle ist darauf abgestimmt.
WAND=dict(quader=.0656,bruchstein=.1004,putzmauer=.2416)
def ablegen(namen,kante=1024):
    """Wandkarten nach Resources/Material und Resources/Linear (der Importer richtet sich nach dem Ordner): Farbe, Normale y oben, Verdeckung/Rauheit/Metall."""
    R=os.path.abspath(HIER+'/../../Resources');zu=0
    for n in namen:
        if n not in WAND:continue
        lade=lambda k,m:np.asarray(Image.open(f'{ROH}/muehle_{n}_{k}.png').convert(m),np.float32)/255
        f=lade('albedo','RGB')**2.2;f*=WAND[n]/(f@np.array([.2126,.7152,.0722])).mean();f=np.clip(f.reshape(kante,-1,kante,f.shape[1]//kante,3).mean((1,3)),0,1)**(1/2.2);m=lade('maskmap','RGBA');nn=lade('normal','RGB')
        for d,k,a in(('Material','diff',f),('Linear','nor_gl',None),('Linear','arm',None)):
            if k=='nor_gl':a=nn.reshape(kante,-1,kante,nn.shape[1]//kante,3).mean((1,3))*2-1;a=a/np.linalg.norm(a,axis=2,keepdims=True)*.5+.5
            if k=='arm':a=np.stack([m[...,1],1-m[...,3],m[...,0]],2).reshape(kante,-1,kante,m.shape[1]//kante,3).mean((1,3))
            os.makedirs(f'{R}/{d}',exist_ok=True);z=f'{R}/{d}/muehle_{n}_{k}_1k.jpg';Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)).save(z,quality=94,subsampling=0);zu+=os.path.getsize(z)
    print('Wandkarten',zu//1024,'KB')
def relief(namen):
    """Höhe aus zwei Bytes zusammensetzen, Normale (y oben) und Verdeckung rechnen, beides über den Rand hinweg gekachelt. Schreibt _normal, _height (16 Bit) und die Verdeckung in _maskmap."""
    for n in namen:
        f=f'{ROH}/muehle_{n}';hi=np.asarray(Image.open(f+'_height.png').convert('L'),np.float32);m=np.asarray(Image.open(f+'_maskmap.png').convert('RGBA'),np.float32)/255;h=(hi+m[...,1])/255;N=h.shape[0];tiefe,weite=RELIEF['muehle_'+n]
        w=np.zeros_like(h) # leicht glätten, das obere Byte kann an seiner Stufe um eins springen
        for a,b in((0,4),(1,2),(-1,2)):
            for c_,d in((0,4),(1,2),(-1,2)):w+=np.roll(h,(a,c_),(0,1))*b*d/64
        med=np.abs(h-w)>.9/255*.5;h=np.where(med&(np.abs(np.abs(h-w)-1/255)<.6/255),w,h);k=tiefe*N/2
        nn=np.stack([(np.roll(h,1,1)-np.roll(h,-1,1))*k,(np.roll(h,-1,0)-np.roll(h,1,0))*k,np.ones_like(h)],2);nn/=np.linalg.norm(nn,axis=2,keepdims=True);s=np.zeros_like(h)
        for i in range(24):
            w_,r=i*2.39996,weite*math.sqrt((i+.5)/24)*N;s+=np.clip((np.roll(h,(-round(r*math.sin(w_)),-round(r*math.cos(w_))),(0,1))-h)*tiefe/max(r/N,.0015),0,1.5)
        m[...,1]=np.clip(1-s/24*1.15,.12,1);Image.fromarray((nn*127.5+128).clip(0,255).astype(np.uint8)).save(f+'_normal.png');Image.fromarray((m*255+.5).astype(np.uint8)).save(f+'_maskmap.png');Image.fromarray((h*65535).clip(0,65535).astype(np.uint16)).save(f+'_hoehe16.png')
def tafel(namen):
    """Übersicht: je Stoff viermal gekachelt beleuchtet, dazu Farbe, Normale und Höhe."""
    B=Image.new('RGB',(1600,400*len(namen)))
    for j,n in enumerate(namen):
        q=lambda k:np.asarray(Image.open(f'{ROH}/muehle_{n}_{k}.png').convert('RGB').resize((400,400),Image.LANCZOS),np.float32)/255
        a,nn,m=q('albedo')**2.2,q('normal')*2-1,np.asarray(Image.open(f'{ROH}/muehle_{n}_maskmap.png').convert('RGBA').resize((400,400)),np.float32)/255;L=np.array([-.55,.5,.67]);L/=np.linalg.norm(L);nn/=np.linalg.norm(nn,axis=2,keepdims=True)+1e-6
        l=a*(np.clip(nn@L,0,1)[...,None]*1.9+.22)*m[...,1:2];l=np.clip(l,0,1)**(1/2.2);t=np.tile(l[::2,::2],(2,2,1))
        for i,x in enumerate((l,t,q('normal'),q('height'))):B.paste(Image.fromarray((x*255).astype(np.uint8)),(i*400,j*400))
    B.save(ROH+'/tafel.jpg',quality=90);print(ROH+'/tafel.jpg')
if __name__=='__main__':
    a=[x for x in sys.argv[1:] if x[0]!='-'] or list(STOFFE);d=[STOFFE[n]().schreibe() for n in a];print(len(d),'ptex')
    if '--nur-ptex' in sys.argv:raise SystemExit
    if '--warten' in sys.argv:
        t0=time.time()
        while not platz():
            if time.time()-t0>10800:raise SystemExit('Nach 3 h kein Platz')
            time.sleep(60)
    x=exportiere(d,1024 if '--klein' in sys.argv else 2048);a=[n for n in a if 'muehle_'+n not in x]
    if a:relief(a);tafel(a)
    if a and '--klein' not in sys.argv:ablegen(a)
    if x:raise SystemExit('Ohne Karten: '+', '.join(x))
