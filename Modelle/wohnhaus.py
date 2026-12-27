"""Wohnhaus 4,20 x 4,40 m in den Maßen von Spiel/Netzgebaeude.cs (Ursprung: Mitte des Fertigbodens, Tür bei y=-2,2).
Boden, Fundament, Treppe und Einrichtung baut weiterhin das Spiel. Stufe 0 bis 3 sind eigene Formen mit eigenen, kleineren Texturen."""
from ding import *
HX,HZ=2.1,2.2;WX,WZ=HX-.02,HZ-.02;SO,TR,FI=.68,2.72,1.38   # Sockel, Traufe, Firsthöhe darüber
NEIG=math.atan2(FI,WX)
def stoffe():
    def moos(st,ab):
        def fn(k,c,R,h,lage,welt):
            z=k.n('SeparateXYZ',[k.n('NewGeometry').outputs['Normal']]).outputs[2];p=k.n('SeparateXYZ',[welt]).outputs
            wo=k.mal(k.stufe(k.rausch(welt,2.1,5,.62),.50,.66),k.stufe(z,.25,.8));wo=k.mal(wo,k.plus(ab,k.stufe(p[0],-.6,1.9,0,.8)))
            m=k.misch(k.stufe(k.rausch(welt,38,4),.35,.65),lin(0x4c5a22),lin(0x7d8638));return k.misch(k.mal(wo,st),c,m),k.r('ADD',R,k.mal(wo,.1),klemm=True),k.plus(h,k.mal(wo,.5))
        return fn
    def wetter(k,c,R,h,lage,welt):
        """Putz: Spritzwasser unten, Laufspuren unter Traufe und Fenstern, abgeplatzte Stellen mit Lehm."""
        p=k.n('SeparateXYZ',[welt]).outputs;lauf=k.rausch(k.streck(welt,(9,9,.55)),1,4,.6)
        unten=k.mal(k.stufe(p[2],1.35,.66),k.stufe(k.rausch(welt,3.4,5,.6),.36,.62));c=k.misch(k.mal(unten,.62),c,lin(0x6a5638))
        oben=k.mal(k.stufe(p[2],1.7,2.72),k.stufe(lauf,.50,.68));c=k.misch(k.mal(oben,.45),c,lin(0x756a55))
        ab=k.stufe(k.plus(k.rausch(welt,1.9,6,.66),k.stufe(p[2],1.5,.6,0,.09)),.655,.672)
        c=k.misch(ab,c,k.misch(k.stufe(k.rausch(k.streck(welt,(24,24,90)),1,3),.4,.6),lin(0x8b6a43),lin(0x6a4c2d)))
        riss=k.stufe(k.n('TexVoronoi',{'Vector':k.streck(welt,(1,1,1)),'Scale':1.7},feature='DISTANCE_TO_EDGE').outputs[0],.010,.002)
        riss=k.mal(riss,k.stufe(k.rausch(welt,1.3,2),.5,.6));return k.misch(k.mal(riss,.6),c,lin(0x4c4030)),R,k.r('SUBTRACT',h,k.plus(k.mal(ab,1.2),k.mal(riss,.6)))
    stoff('Bruchstein',lin(0x988a74),lin(0x69604f),'stein',.90,0,kante=lin(0xb9b1a2),kante_k=.4,schmutz=lin(0x2b241b),schmutz_k=.8,relief=.010,rund=.014,ton=.55,weite=.10,zusatz=moos(.55,.35),alter=(lin(0x86704e),.45))
    stoff('Mörtel',lin(0x8a7f6b),lin(0x5f5647),'stein',.96,0,schmutz=lin(0x2b241b),schmutz_k=.7,relief=.008,rund=.004,ton=.1,weite=.12)
    stoff('Kalkputz',lin(0xdcc69a),lin(0xb99c6e),'putz',.92,0,schmutz=lin(0x5a4730),schmutz_k=.6,relief=.006,rund=.010,ton=.05,weite=.16,zusatz=wetter)
    stoff('Eiche',lin(0x6e4c2e),lin(0x3a2616),'holz',.82,0,kante=lin(0x9a7a54),kante_k=.5,schmutz=lin(0x17100a),schmutz_k=.75,relief=.0035,rund=.008,ton=.35,weite=.07,alter=(lin(0x6d655a),.45))
    stoff('Läden',lin(0x66785c),lin(0x465640),'holz',.78,0,kante=lin(0x9a8462),kante_k=.75,schmutz=lin(0x17140e),schmutz_k=.7,relief=.0025,rund=.005,ton=.22,weite=.05,alter=(lin(0x8a9384),.4))
    stoff('Türholz',lin(0x7a4a28),lin(0x482a15),'holz',.72,0,kante=lin(0xb08254),kante_k=.5,schmutz=lin(0x17100a),schmutz_k=.75,relief=.003,rund=.005,ton=.25,weite=.05)
    stoff('Schindel',lin(0xa06a45),lin(0x64402a),'holz',.88,0,kante=lin(0xa99072),kante_k=.35,schmutz=lin(0x1c140e),schmutz_k=.85,relief=.004,rund=.005,ton=.60,weite=.06,zusatz=moos(.9,.25),alter=(lin(0x86776a),.6))
    stoff('Schmiedeeisen',lin(0x4a4642),lin(0x2c2927),'metall',.55,.85,kante=lin(0x8a847c),kante_k=.5,schmutz=lin(0x3c1e10),schmutz_k=.7,relief=.0006,rund=.002,ton=.1,weite=.02)
    stoff('Dunkel',lin(0x17110c),lin(0x0c0907),'putz',.95,0,relief=0,rund=.001,ton=0)
    stoff('Ruß',lin(0x2a2522),lin(0x151211),'stein',.96,0,relief=.004,rund=.01,ton=.2)
HOLZ,STEIN,PUTZ,DACH=1,2,3,4   # Kennung der Detailebene im Shader
FRONT=[(-1.28,.56,1.12,2.02),(1.28,.56,1.12,2.02)];SEITE=[(-.45,.64,1.12,2.02)]
def bau(st):
    """st 0 nah, 1 mittel, 2 fern. Rückgabe: Hülle und Türflügel."""
    b=Bau(97);r=b.r;fein=st==0;tex=dict(fase=.012 if fein else 0,wellig=.004 if fein else 0)
    def wand(entlangx,achse,dicke,u0,u1,z0,z1,stoffname,loch,det):
        s=sorted({u0,u1}|{x for o in loch for x in(o[0]-o[1]/2,o[0]+o[1]/2)})
        def stk(a,c,y0,y1):
            if c-a<.002 or y1-y0<.002:return
            nu,nz=max(1,round((c-a)/.18)) if fein else 1,max(1,round((y1-y0)/.18)) if fein else 1
            for seite in(-1,1):   # beide Wandseiten leicht uneben, Ränder bleiben auf Maß
                def fn(u,v):
                    x=a+(c-a)*(u if (seite>0)!=entlangx else 1-u);y=y0+(y1-y0)*v;from_=achse+seite*dicke/2
                    if fein and 0<u<1 and 0<v<1:from_+=seite*.007*math.sin(x*4.1+y*2.3+seite)*math.sin(y*5.3-x*1.7)
                    return(x,from_,y) if entlangx else(from_,x,y)
                b.flaeche(fn,nu,nz,stoffname,lage=lambda u,v:fn(u,v),detail=det,ton=.5)
        for a,c in zip(s,s[1:]):
            m=(a+c)/2;o=next((o for o in loch if abs(m-o[0])<o[1]/2),None)
            if o is None:stk(a,c,z0,z1)
            else:stk(a,c,z0,min(o[2],z1));stk(a,c,max(o[3],z0),z1)
    tuer=(0,1.,0,2.10)
    # Sockel: Mörtelkern mit einzeln versetzten Bruchsteinen
    for y,l in((-HZ+.095,[tuer]),(HZ-.095,[])):wand(True,y,.15,-HX+.02,HX-.02,0,SO,'Mörtel',l,STEIN)
    for s in(-1,1):wand(False,s*(HX-.095),.15,-HZ+.02,HZ-.02,0,SO,'Mörtel',[],STEIN)
    def steine(entlangx,achse,aus,u0,u1):
        z=-.02
        for reihe,h in enumerate((.25,.24,.23) if st<2 else (.72,)):
            u=u0;
            while u<u1-.02:
                w=min(u1-u,r.uniform(.24,.52) if st<2 else 9)
                if u1-u-w<.12:w=u1-u
                t=r.uniform(.06,.10);p=(u+w/2,achse+aus*(.028 if fein else .03),z+h/2);m=(w-.022,t+.05,h-.022)
                if entlangx:b.kasten(p,m,'Bruchstein',fase=.03 if fein else 0,seg=2,wellig=.007 if fein else 0,detail=STEIN)
                else:b.kasten((p[1],p[0],p[2]),(m[1],m[0],m[2]),'Bruchstein',fase=.03 if fein else 0,seg=2,wellig=.007 if fein else 0,detail=STEIN)
                u+=w
            z+=h
    steine(True,-HZ+.02,-1,-HX-.02,-.60);steine(True,-HZ+.02,-1,.60,HX+.02);steine(True,HZ-.02,1,-HX-.02,HX+.02)
    for s in(-1,1):steine(False,s*(HX-.02),s,-HZ+.02,HZ-.02)
    # Putzwände und Giebel
    wand(True,-WZ+.08,.16,-WX,WX,SO,TR,'Kalkputz',[tuer]+FRONT,PUTZ);wand(True,WZ-.08,.16,-WX,WX,SO,TR,'Kalkputz',[],PUTZ)
    for s in(-1,1):wand(False,s*(WX-.08),.16,-WZ+.16,WZ-.16,SO,TR,'Kalkputz',SEITE,PUTZ)
    for y0,s in((-WZ,-1),(-WZ+.16,1),(WZ,1),(WZ-.16,-1)):
        n=12 if fein else 1
        def gi(u,v):
            x=WX*(2*u-1)*(-s);return(x*(1-v*.9999),y0,TR+FI*v)
        b.flaeche(gi,n if fein else 2,n if fein else 1,'Kalkputz',lage=gi,detail=PUTZ,ton=.5)
    # Fachwerk
    E=dict(detail=HOLZ,**tex)
    def h(m,g,**k):b.kasten(m,g,'Eiche',**{**E,**k})
    for sx in(-1,1):
        for sy in(-1,1):h((sx*(WX-.055),sy*(WZ-.055),(SO+TR)/2),(.18,.18,TR-SO+.02))
    for sy in(-1,1):
        y=sy*(WZ+.022);h((0,y,TR-.03),(2*WX+.16,.09,.15));h((0,y,TR+FI*.45),(2*WX*.57,.08,.12))
        h((0,y,TR+FI*.23),(.13,.08,FI*.45-.10));h((0,y,TR+FI*.70),(.13,.08,FI*.5-.10))
        for s in(-1,1):b.balken((s*WX*.80,y,TR+.03),(s*WX*.28,y,TR+FI*.41),.11,.07,'Eiche',(0,1,0),**E)
        for x0,x1 in(((-WX+.10,-.70),(.70,WX-.10)) if sy<0 else ((-WX+.10,WX-.10),)):h(((x0+x1)/2,y,SO+.06),(x1-x0,.09,.14))
    for sx in(-1,1):
        x=sx*(WX+.022);h((x,0,SO+.06),(.09,2*WZ-.2,.14));h((x,0,TR-.03),(.09,2*WZ+.10,.15))
        for y in(.30,1.18):h((x,y,(SO+TR)/2),(.08,.12,TR-SO-.24))
        for a,c in(((1.10,TR-.12),(.38,SO+.16)),((1.28,SO+.16),(2.0,TR-.12)),((-1.0,TR-.12),(-1.98,SO+.16))):b.balken((x,a[0],a[1]),(x,c[0],c[1]),.10,.065,'Eiche',(1,0,0),**E)
        h((x,-.90,(SO+TR)/2),(.08,.10,TR-SO-.24))
    y=WZ+.022
    for x in(-.72,.72):h((x,y,(SO+TR)/2),(.12,.08,TR-SO-.24))
    for s in(-1,1):b.balken((s*1.95,y,SO+.15),(s*.84,y,TR-.13),.10,.065,'Eiche',(0,1,0),**E)
    b.balken((-.62,y,TR-.13),(.62,y,SO+.15),.10,.065,'Eiche',(0,1,0),**E)
    y=-WZ-.022
    for x in(-.94,.94,-1.63,1.63):h((x,y,(SO+TR)/2),(.10,.08,TR-SO-.24))
    # Türrahmen mit geschnitztem Sturz
    for s in(-1,1):h((s*.565,-HZ+.075,1.09),(.13,.27,2.20))
    h((0,-HZ+.065,2.20),(1.46,.30,.18),fase=.02 if fein else 0)
    if fein:
        for i in range(9):b.kasten((-.56+.14*i,-HZ-.092,2.20),(.07,.02,.07),'Eiche',Quaternion((0,1,0),PI/4),fase=.008,detail=HOLZ)
    # Vordächlein über der Tür
    for s in(-1,1):b.balken((s*.66,-HZ-.02,2.12),(s*.66,-HZ-.52,2.42),.07,.08,'Eiche',(1,0,0),**E)
    q=Quaternion((1,0,0),.42)
    if st<2:
        for i in range(8 if fein else 1):
            br=1.60/(8 if fein else 1)
            for k in range(2):b.kasten((-.80+br*(i+.5)+(.03 if k else 0),-HZ-.10-.31*k,2.645-.135*k),(br-.008,.40,.028),'Schindel',q@Quaternion((0,0,1),r.uniform(-.02,.02) if fein else 0),detail=DACH,fase=.006 if fein else 0)
    else:b.kasten((0,-HZ-.26,2.58),(1.60,.70,.04),'Schindel',q,fase=0,detail=DACH)
    # Fenster mit Laibung, Kreuz und Läden
    def fenster(entlangx,achse,seite,u,br,zu,zo):
        def P(a,z,q):return(a,q,z) if entlangx else(q,a,z)
        def G(a,z,q):return(a,q,z) if entlangx else(q,a,z)
        aussen=achse+seite*.08
        def k(a,z,q,sa,sz,sq,sto='Eiche',**x):b.kasten(P(a,z,q),G(sa,sz,sq),sto,**{**E,**x})
        k(u,zo+.045,achse+seite*.012,br+.24,.11,.22);k(u,zu-.045,aussen+seite*.03,br+.30,.08,.25)
        for s in(-1,1):k(u+s*(br/2+.045),(zu+zo)/2,achse+seite*.012,.10,zo-zu,.21)
        if st<2:
            k(u,(zu+zo)/2,aussen-seite*.06,.045,zo-zu,.05);k(u,zu+(zo-zu)*.56,aussen-seite*.06,br,.045,.05)
            for s in(-1,1):
                lb=br*.5;lu=u+s*(br/2+lb/2+.075);q=aussen+seite*.062
                for i in range(3 if fein else 1):
                    w=lb/(3 if fein else 1);b.kasten(P(lu-lb/2+w*(i+.5),(zu+zo)/2,q),G(w-.006,zo-zu+.06+(r.uniform(-.008,.008) if fein else 0),.034),'Läden',detail=HOLZ,fase=.005 if fein else 0)
                if fein:
                    for z in(zu+.12,zo-.12):
                        b.kasten(P(lu,z,q+seite*.028),G(lb*.94,.07,.026),'Läden',detail=HOLZ,fase=.006)
                        b.kasten(P(lu-s*lb*.22,z,q+seite*.045),G(lb*.62,.026,.008),'Schmiedeeisen',fase=.002);b.kugel(P(u+s*(br/2+.065),z,q+seite*.03),.017,'Schmiedeeisen',8)
        else:
            for s in(-1,1):b.kasten(P(u+s*(br*.75+.075),(zu+zo)/2,aussen+seite*.062),G(br*.5,zo-zu+.06,.04),'Läden',detail=HOLZ,fase=0)
            b.kasten(P(u,(zu+zo)/2,achse),G(br,zo-zu,.03),'Dunkel',fase=0)
    for o in FRONT:fenster(True,-WZ+.08,-1,*o)
    for s in(-1,1):fenster(False,s*(WX-.08),s,*SEITE[0])
    # Dach: Schalung, einzelne Schindeln in versetzten Reihen, Ortgang, First
    first=TR+FI;sp=WX+.30;L=2*(WZ+.34);hang=sp/math.cos(NEIG)
    for s in(-1,1):
        q=Quaternion((0,1,0),s*NEIG);ab=Vector((s*math.cos(NEIG),0,-math.sin(NEIG)));auf=q@Vector((0,0,1));O=Vector((0,0,first))
        b.kasten(O+ab*hang/2-auf*.06,(hang+.04,L,.10),'Eiche',q,fase=0,detail=HOLZ,ton=.4)
        if st<2:
            reihen=11;sch=hang/reihen
            for i in range(reihen):
                y=-L/2-.04;wd=(i%2)*.09
                while y<L/2+.03:
                    w=min((r.uniform(.15,.26) if fein else 9)-wd,L/2+.04-y);wd=0
                    if w<.05:break
                    lg=sch*1.42+(r.uniform(-.018,.018) if fein else 0);kip=.055
                    p=O+ab*(sch*(i+.62)+.02)+auf*(.022+(r.uniform(0,.006) if fein else 0))+Vector((0,y+w/2,0))
                    b.kasten(p,(lg,w-.006,.024),'Schindel',q@Quaternion((0,1,0),-s*0-kip*s)@Quaternion((0,0,1),r.uniform(-.018,.018) if fein else 0) if s>0 else q@Quaternion((0,1,0),kip)@Quaternion((0,0,1),r.uniform(-.018,.018) if fein else 0),
                             fase=.005 if fein else 0,detail=DACH,ohne=('-z','-x' if s>0 else '+x') if fein else ());y+=w
        else:b.kasten(O+ab*hang/2+auf*.02,(hang+.08,L+.08,.07),'Schindel',q,fase=0,detail=DACH)
        for e in(-1,1):b.balken(O+Vector((0,e*(L/2-.02),-.07)),O+ab*(hang+.04)+Vector((0,e*(L/2-.02),-.07)),.055,.17,'Eiche',**E)
        if st<2:
            for y in np.arange(-L/2+.35,L/2-.2,.62):b.balken(O+ab*(hang-.55)+Vector((0,y,-.10)),O+ab*(hang+.02)+Vector((0,y,-.10)),.09,.11,'Eiche',**E)
    n=10 if fein else 1
    for i in range(n):b.kasten((0,-L/2+L*(i+.5)/n,first+.052),(.20,L/n+.02,.05),'Schindel',Quaternion((0,1,0),r.uniform(-.03,.03) if fein else 0),fase=.012 if fein else 0,detail=DACH)
    # Schornstein über dem Herd
    sx,sy=1.56,-1.17
    if fein:
        z=2.55;i=0
        while z<4.28:
            for k in range(4):
                a=(k+.0)*PI/2;q=Quaternion((0,0,1),a);w=.29 if k%2==0 else .24
                for t in(-1,1):b.kasten(Vector((sx,sy,z+.075))+q@Vector((t*w/2+(.03 if i%2 else -.03)*(k%2*2-1),-(.31 if k%2==0 else .26)+.05,0)),(w-.014,.13,.138),'Bruchstein',q,fase=.016,seg=1,wellig=.006,detail=STEIN)
            z+=.15;i+=1
    else:b.kasten((sx,sy,3.42),(.54,.62,1.74),'Bruchstein',fase=0,detail=STEIN)
    b.kasten((sx,sy,3.40),(.44,.52,1.72),'Mörtel',fase=0,detail=STEIN);b.kasten((sx,sy,4.33),(.68,.76,.09),'Bruchstein',fase=.02 if fein else 0,detail=STEIN,wellig=.006 if fein else 0)
    b.kasten((sx,sy,4.40),(.36,.44,.09),'Ruß',fase=.01 if fein else 0)
    huelle=b.objekt('Haus');t=Bau(5)
    # Türflügel, geöffnet vor der Fassade, Drehachse an der Bandseite
    x=.585;br=.88
    for i in range(5 if fein else 1):
        w=br/(5 if fein else 1);t.kasten((x,-HZ-.04-w*(i+.5),1.04),(.05,w-.005,2.04),'Türholz',fase=.006 if fein else 0,wellig=.001 if fein else 0,detail=HOLZ)
    if st<2:
        for z in(.30,1.04,1.72):t.kasten((x-.038,-HZ-.48,z),(.026,.82,.10),'Türholz',fase=.006 if fein else 0,detail=HOLZ)
    if fein:
        for z in(.30,1.72):
            for s in(-1,1):t.kasten((x+s*.032-(.022 if s<0 else 0),-HZ-.36,z),(.010,.62,.045),'Schmiedeeisen',fase=.002)
            for i in range(4):t.kugel((x+.038,-HZ-.12-.15*i,z),.011,'Schmiedeeisen',8)
        t.rohr([(x+.055+.012*math.cos(a),-HZ-.80+.045*math.sin(a),1.02+.045*math.cos(a)) for a in np.linspace(0,2*PI,21)],.007,'Schmiedeeisen',7,rund=True);t.kugel((x+.040,-HZ-.80,1.065),.020,'Schmiedeeisen',10)
    return huelle,t.objekt('Tür')
def grob():
    """Ferndarstellung: geschlossene Hülle, alles Übrige steckt in der Textur."""
    b=Bau(1);z=.0
    b.kasten((0,0,TR/2-.02),(2*WX+.10,2*WZ+.10,TR+.04),'Kalkputz',fase=0,ohne=('+z','-z'),detail=PUTZ)
    y=WZ+.05
    for s in(-1,1):b.netz([(-s*-WX,s*y,TR),(-s*WX,s*y,TR),(0,s*y,TR+FI)],[[0,1,2]],'Kalkputz',detail=PUTZ)
    first=TR+FI;sp=WX+.30;L=2*(WZ+.36);hang=sp/math.cos(NEIG)
    for s in(-1,1):
        q=Quaternion((0,1,0),s*NEIG);ab=Vector((s*math.cos(NEIG),0,-math.sin(NEIG)));auf=q@Vector((0,0,1));b.kasten(Vector((0,0,first))+ab*hang/2+auf*0,(hang+.08,L,.13),'Schindel',q,fase=0,detail=DACH)
    b.kasten((1.56,-1.17,3.60),(.60,.68,1.6),'Bruchstein',fase=0,ohne=('-z',),detail=STEIN);b.kasten((0,-HZ-.27,2.57),(1.6,.70,.06),'Schindel',Quaternion((1,0,0),.42),fase=0,detail=DACH)
    return b.objekt('Haus')
def zusammen(teile,name):
    k=[]
    for o in teile:
        q=o.copy();q.data=o.data.copy();bpy.context.collection.objects.link(q);k.append(q)
    nur(*k);bpy.ops.object.join();k[-1].name=name;return k[-1]
def herstellen(name,vorschau):
    stoffe();g=(512,256,128,128) if vorschau else (2048,1024,512,256)
    h0,t0=bau(0);print('Dreiecke nah',len(h0.data.polygons),len(t0.data.polygons),flush=True)
    # Hülle und Tür teilen eine Textur: gemeinsam abwickeln und backen, danach trennen
    ganz=zusammen([h0,t0],'Nah');n=len(h0.data.polygons)
    h0.hide_render=t0.hide_render=True   # liegt deckungsgleich, würde alles verschatten
    abwickeln(ganz,.0012,66);backe(ganz,None,g[0],name)
    feine=[h0,t0];stufen=[]
    def trenne(o,erste):
        aus=[]
        for teil in(0,1):
            q=o.copy();q.data=o.data.copy();bpy.context.collection.objects.link(q);bm=bmesh.new();bm.from_mesh(q.data);bm.faces.ensure_lookup_table()
            bmesh.ops.delete(bm,geom=[f for f in bm.faces if (f.index<erste)==(teil==1)],context='FACES');bm.to_mesh(q.data);bm.free();aus.append(q)
        return aus
    a,c=trenne(ganz,n);stufen.append([('Hülle',a,''),('Tür',c,'')])
    ganz.hide_render=True
    for st in(1,2,3):
        if st<3:h,t=bau(st);n=len(h.data.polygons);o=zusammen([h,t],f'Stufe{st}');bpy.data.objects.remove(h);bpy.data.objects.remove(t)
        else:o=grob();n=len(o.data.polygons)
        abwickeln(o,(.003,.006,.012)[st-1],66)
        for x in bpy.data.objects:x.hide_render=x not in feine+[o]
        backe(o,feine,g[st],name,str(st))   # Fugen, Steine und Bretter des nahen Hauses
        q=trenne(o,n) if st<3 else [o];stufen.append([(('Hülle','Tür')[i],x,str(st)) for i,x in enumerate(q)])
    schreibe(name,stufen,dict(name=name,art='haus',texturen=['','1','2','3']))
    m=fertigstoff(name)
    for x in(a,c):x.data.materials.clear();x.data.materials.append(m);x.data.polygons.foreach_set('material_index',[0]*len(x.data.polygons))
    taschenbild(name,[a,c],(-.62,-1,.42),0)
