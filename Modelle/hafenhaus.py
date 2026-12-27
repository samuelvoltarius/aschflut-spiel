"""Fünf Bürgerhäuser für die ferne Häuserzeile am Hafen. Ursprung: Mitte der Grundfläche auf Platzhöhe, Schauseite −y.
Tiefe 7,36 m wie die alten Blöcke; Breite und Höhe stehen in MASSE und auch in Buehne/Hafenzeile.cs."""
from ding import *
T=7.36
#            Breite Traufe Geschosse Achsen Dach     Putz hell/dunkel      Läden
MASSE={1:(5.6,13.4,4,2,'giebel',(0xd9a46a,0xb57c48),(0x3f6a62,0x274840)),
       2:(7.3,10.6,3,3,'walm',(0xd7c49c,0xb09a70),(0x5a6f86,0x3a4a5e)),
       3:(9.6,13.6,4,4,'balustrade',(0xc98263,0x9c5b42),(0x4c5f44,0x32412d)),
       4:(6.4,7.2,2,2,'walm',(0xc9b9a6,0x9b8a76),(0x8a4a34,0x5c2e20)),
       5:(9.2,11.0,3,3,'kuppel',(0xe0d2b4,0xb8a67f),(0x4f7078,0x334c54))}
def haus(nr):
    w,H,gesch,achsen,dach,putz,laden=MASSE[nr];r=random.Random(40+nr);hw,ht=w/2,T/2
    def wetter(k,c,R,h,lage,welt):
        z=k.n('SeparateXYZ',[welt]).outputs[2];lauf=k.rausch(k.streck(welt,(3.2,3.2,.22)),1,5,.62)
        c=k.misch(k.mal(k.stufe(lauf,.50,.72),.42),c,lin(0x6b5a45));c=k.misch(k.mal(k.stufe(z,4.2,3.2),k.stufe(k.rausch(welt,1.1,5,.6),.35,.62)),c,lin(0x7a6a54))
        ab=k.stufe(k.plus(k.rausch(welt,.62,7,.66),k.stufe(z,6,2,0,.05)),.655,.668);zg=k.n('TexBrick',{'Vector':k.n('CombineXYZ',[k.plus(k.n('SeparateXYZ',[welt]).outputs[0],k.n('SeparateXYZ',[welt]).outputs[1]),z,0]).outputs[0],'Scale':1.,'Color1':lin(0xa05c40),'Color2':lin(0x7a4230),'Mortar':lin(0x9c8c76),'Mortar Size':.012,'Brick Width':.26,'Row Height':.085}).outputs[0]
        return k.misch(ab,c,zg),R,k.r('SUBTRACT',h,k.mal(ab,1.3))
    stoff('Putz',lin(putz[0]),lin(putz[1]),'putz',.9,0,schmutz=lin(0x54442f),schmutz_k=.75,relief=.012,mass=.6,rund=.02,ton=.04,weite=.55,zusatz=wetter)
    stoff('Haustein',lin(0xb9ab92),lin(0x8d7f69),'stein',.86,0,kante=lin(0xd9cdb6),kante_k=.45,schmutz=lin(0x3a3022),schmutz_k=.85,relief=.010,mass=.5,rund=.025,ton=.22,weite=.30)
    stoff('Laden',lin(laden[0]),lin(laden[1]),'holz',.7,0,kante=lin(0xa39a84),kante_k=.5,schmutz_k=.6,relief=.004,rund=.01,ton=.15,weite=.12)
    stoff('Rahmen',lin(0xcfc4ae),lin(0xa39880),'holz',.6,0,schmutz_k=.6,relief=.002,rund=.01,ton=.08,weite=.12)
    stoff('Tür',lin(0x5a3a22),lin(0x35200f),'holz',.6,0,kante=lin(0x9a7046),kante_k=.4,relief=.005,rund=.012,ton=.2,weite=.2)
    stoff('Ziegel',lin(0xb8694a),lin(0x84402b),'stein',.85,0,kante=lin(0xd59a78),kante_k=.35,schmutz=lin(0x2b1a12),schmutz_k=.9,relief=.006,rund=.02,ton=.5,weite=.18,alter=(lin(0x8b7a5e),.4))
    stoff('Eisen',lin(0x24262a),lin(0x15171a),'metall',.5,.7,relief=.001,rund=.006,ton=.05,weite=.05)
    stoff('Kupferdach',lin(0x5e9a86),lin(0x3c6f62),'stein',.6,.1,kante=lin(0x9cc7b0),kante_k=.4,schmutz=lin(0x1c2f28),schmutz_k=.7,relief=.004,mass=.6,rund=.02,ton=.12,weite=.3)
    voll=np.full((8,8),1.);b_=(-99,-99,99,99)
    stoff('Dunkelglas',lin(0x141c24),lin(0x0a1016),'glatt',.12,0,relief=0,rund=.002,schmutz_k=.3)
    stoff('Warmglas',lin(0xffb860),lin(0xf08a34),'glatt',.3,0,relief=0,rund=.002,schmutz_k=.35,ton=.35,muster=(voll*.8,b_,0,None,None),glut=1)
    stoff('Schwachglas',lin(0xc77a3a),lin(0x8a4a20),'glatt',.3,0,relief=0,rund=.002,schmutz_k=.4,ton=.35,muster=(voll*.35,b_,0,None,None),glut=1)
    stoff('Blume',lin(0xc23a4a),lin(0x4c7a34),'stein',.9,0,relief=.01,mass=3,rund=.02,ton=.9,weite=.1)
    b=Bau(700+nr);EG=3.45;g=(H-EG-.45)/(gesch-1);kl=dict(fase=0)
    b.kasten((0,0,(H-2.1)/2),(w,T,H+2.1),'Putz',fase=0,ohne=('+z','-z'))
    seiten=[(Matrix(),w,achsen),(Matrix.Rotation(PI/2,4,'Z'),T,3),(Matrix.Rotation(-PI/2,4,'Z'),T,3)]
    def fenster(x,z,fb,fh,ab,vorn,form):
        """ab: Abstand der Wand von der Mitte. form 0 gerade, 1 Giebelchen, 2 Rundbogen."""
        y=-ab;p=r.random();glas='Warmglas' if p<.24 else 'Schwachglas' if p<.40 else 'Dunkelglas'
        b.netz([(x-fb/2,y-.012,z),(x+fb/2,y-.012,z),(x+fb/2,y-.012,z+fh),(x-fb/2,y-.012,z+fh)],[[0,1,2,3]],glas)
        for s in(-1,1):b.kasten((x+s*(fb/2+.07),y-.05,z+fh/2),(.15,.13,fh+.02),'Haustein',ohne=('+y',),fase=.012)
        b.kasten((x,y-.09,z-.07),(fb+.46,.24,.13),'Haustein',ohne=('+y',),fase=.015)
        if form==2:
            n=10;o=[(x+fb/2*math.cos(a),y-.012,z+fh+fb/2*math.sin(a)) for a in np.linspace(0,PI,n+1)];b.netz(o,[list(range(n+1))],glas)
            for a0,a1 in zip(np.linspace(0,PI,n+1),np.linspace(0,PI,n+1)[1:]):
                i,q=fb/2,fb/2+.17;P=[(i,a0),(q,a0),(q,a1),(i,a1)]
                b.netz([(x+l*math.cos(a),y-.11,z+fh+l*math.sin(a)) for l,a in P]+[(x+l*math.cos(a),y,z+fh+l*math.sin(a)) for l,a in P],[[0,1,2,3],[1,5,6,2],[4,0,3,7]],'Haustein',ton=.5)
            b.kasten((x,y-.09,z+fh+fb/2+.10),(.22,.22,.34),'Haustein',ohne=('+y',),fase=.015)
        else:
            b.kasten((x,y-.07,z+fh+.08),(fb+.36,.18,.17),'Haustein',ohne=('+y',),fase=.012)
            if form==1:
                q=fb/2+.30;zz=z+fh+.19;P=[(-q,0),(q,0),(0,.42)];b.netz([(x+a,y-.20,zz+c) for a,c in P]+[(x+a,y,zz+c) for a,c in P],[[0,1,2],[0,2,5,3],[1,4,5,2],[0,3,4,1]],'Haustein')
        b.kasten((x,y-.035,z+fh/2),(.055,.05,fh),'Rahmen',ohne=('+y',),**kl)
        for t in(.36,.70):b.kasten((x,y-.033,z+fh*t),(fb,.045,.045),'Rahmen',ohne=('+y',),**kl)
        if form!=2:
            zu=r.random()<.18 and glas=='Dunkelglas'
            for s in(-1,1):
                lb=fb*.5;lx=x+s*(lb/2 if zu else fb/2+.15+lb/2+.01);ty=ton=r.random()
                b.kasten((lx,y-(.10 if zu else .035),z+fh/2),(lb-.02,.05,fh-.02),'Laden',ohne=('+y',),fase=.008,ton=ty)
                if vorn:
                    for i in range(7):b.kasten((lx,y-(.10 if zu else .035)-.03,z+fh*(i+.7)/7.4),(lb-.14,.03,.07),'Laden',Matrix.Rotation(-.5,3,'X').to_quaternion(),ohne=('+y',),ton=ty,**kl)
    for M,breit,n in seiten:
        b.M=M;ab=ht if breit==w else hw;vorn=breit==w;b2=breit/2
        # Sockel aus Quadern, Gesimse je Geschoss, Hauptgesims mit Zahnschnitt
        b.kasten((0,-ab-.05,-.85),(breit+.12,.12,2.5),'Haustein',ohne=('+y','-z'),fase=.02)
        if vorn:
            tueren=[(-b2+(i+.5)*breit/n-.86,-b2+(i+.5)*breit/n+.86) for i in range(n)]
            frei=[];x=-b2
            for u,v in tueren+[(b2,b2)]:
                if u-x>.12:frei.append((x,u))
                x=max(x,v)
            for reihe in range(int((EG-.35-.45)/.39)+1):
                z=.45+reihe*.39
                for u,v in frei:   # Fugen je Reihe versetzt, kein Quader doppelt
                    x=u;erst=True
                    while x<v-.01:
                        e=min(v,x+(.45 if erst and reihe%2 else .9));e=v if v-e<.2 else e;erst=False
                        b.kasten(((x+e)/2,-ab-.03,z+.19),(e-x-.03,.09,.36),'Haustein',ohne=('+y',),fase=.018);x=e
        for i in range(gesch):
            z=EG+i*g if i<gesch-1 else H
            if i<gesch-1:b.kasten((0,-ab-.07,z),(breit+.16,.18,.20),'Haustein',ohne=('+y',),fase=.03)
        b.kasten((0,-ab-.05,H-.42),(breit+.10,.12,.22),'Haustein',ohne=('+y',),fase=.02)
        b.kasten((0,-ab-.22,H-.06),(breit+.64,.46,.17),'Haustein',ohne=('+y',),fase=.035)
        if vorn:
            m=int(breit/.36)
            for i in range(m):b.kasten((-b2+(i+.5)*breit/m,-ab-.14,H-.22),(.16,.26,.15),'Haustein',ohne=('+y','+z'),**kl)
        # Eckquader
        z=EG+.2;i=0
        while z<H-.65:
            q=.62 if i%2 else .40
            for s in(-1,1):b.kasten((s*(b2-q/2+.03),-ab-.02,z+.17),(q,.08,.33),'Haustein',ohne=('+y',),fase=.015)
            z+=.36;i+=1
        for i in range(n):
            x=-b2+(i+.5)*breit/n
            for e in range(1,gesch):fenster(x,EG+(e-1)*g+.78,.86 if vorn else .78,1.45 if e<gesch-1 or gesch==2 else 1.15,ab,vorn,1 if vorn and e==1 else 0)
            if vorn:
                if i==(n-1)//2:   # Haustür mit Oberlicht
                    b.netz([(x+a,-ab-.012,c) for a,c in((-.58,.05),(.58,.05),(.58,2.3),(-.58,2.3))],[[0,1,2,3]],'Tür')
                    for s in(-1,1):
                        for zz,hh in((.75,.9),(1.72,.7)):b.kasten((x+s*.28,-ab-.03,zz),(.40,.05,hh),'Tür',ohne=('+y',),fase=.02)
                    fenster(x,2.32,1.16,.05,ab,False,2);b.kasten((x,-ab-.35,-.02),(1.7,.75,.16),'Haustein',fase=.03)
                    for s in(-1,1):b.kasten((x+s*.66,-ab-.05,1.2),(.17,.13,2.4),'Haustein',ohne=('+y',),fase=.012)
                else:fenster(x,1.0,1.1,1.45,ab,True,2)
            else:fenster(x,1.35,.8,1.2,ab,False,0)
        if vorn and nr!=4:   # Balkon im ersten Obergeschoss mit Gitter und Blumen
            bw=min(breit*.52,3.4);x0=0 if n%2 else breit/n/2*(-1 if nr==1 else 0);bw=1.9 if nr==1 else bw;z=EG+.42
            b.kasten((x0,-ab-.52,z),(bw,1.0,.13),'Haustein',fase=.03)
            for s in(-1,1):b.kasten((x0+s*bw*.36,-ab-.32,z-.24),(.18,.55,.34),'Haustein',ohne=('+y',),fase=.05,keil=None)
            for (ax,ay),(cx,cy) in(((x0-bw/2+.05,-ab-.97),(x0+bw/2-.05,-ab-.97)),((x0-bw/2+.05,-ab-.97),(x0-bw/2+.05,-ab-.05)),((x0+bw/2-.05,-ab-.97),(x0+bw/2-.05,-ab-.05))):
                b.balken((ax,ay,z+.98),(cx,cy,z+.98),.06,.05,'Eisen',**kl);m=max(3,int(math.dist((ax,ay),(cx,cy))/.17))
                for i in range(m+1):q=i/m;b.balken((ax+(cx-ax)*q,ay+(cy-ay)*q,z+.06),(ax+(cx-ax)*q,ay+(cy-ay)*q,z+.97),.024,.024,'Eisen',oben=(1,0,0),**kl)
            for i in range(9):b.kugel((x0-bw/2+.2+(bw-.4)*i/8,-ab-.93,z+1.03+r.uniform(-.03,.05)),r.uniform(.11,.17),'Blume',6,(1,.8,.8))
    b.M=Matrix()
    def ziegelflaeche(a,c,d,e,reihen):
        """Viereck a-c unten, e-d oben; gewellte Ziegel mit gestuften Reihen."""
        a,c,d,e=map(Vector,(a,c,d,e));N=(c-a).cross(e-a).normalized();n=max(6,int((c-a).length/.24));
        for i in range(reihen):
            u0,u1=i/reihen,min(1,(i+1.14)/reihen)
            def fn(u,v):
                t=u0+(u1-u0)*v;p=(a+(c-a)*u).lerp(e+(d-e)*u,t);return p+N*(.024*(1-t+t*(d-e).length/(c-a).length)*abs(math.sin(u*n*PI))+.075*(1-v))
            b.flaeche(fn,n*2,1,'Ziegel',lage=lambda u,v:(u*(c-a).length,v*.4+i,0),ton=r.random())
        return N
    X,Y=hw+.34,ht+.34
    if dach=='giebel':
        F=H+2.5;b.netz([(-hw,-ht,H),(hw,-ht,H),(0,-ht,F-.18)],[[0,1,2]],'Putz');b.netz([(-hw,ht,H),(hw,ht,H),(0,ht,F-.18)],[[2,1,0]],'Putz')
        fenster(0,H+.45,.62,.7,ht,False,2)
        ziegelflaeche((X,-Y,H),(X,Y,H),(0,Y,F),(0,-Y,F),9);ziegelflaeche((-X,Y,H),(-X,-Y,H),(0,-Y,F),(0,Y,F),9)
        b.rohr([(0,-Y,F+.03),(0,Y,F+.03)],.12,'Ziegel',8)
        for s in(-1,1):b.balken((s*X,-Y-.02,H+.02),(0,-Y-.02,F+.04),.12,.24,'Haustein',fase=.02)
    elif dach=='walm':
        F=H+min(hw,ht)*.62;k=min(hw,ht)*.96;fx,fy=(max(0,X-k-.34),max(0,Y-k-.34))
        P=[(-X,-Y,H),(X,-Y,H),(X,Y,H),(-X,Y,H)];O=[(-fx,-fy,F),(fx,-fy,F),(fx,fy,F),(-fx,fy,F)]
        for i in range(4):j=(i+1)%4;ziegelflaeche(P[i],P[j],O[j],O[i],9)
        for i in range(4):b.rohr([Vector(P[i])+Vector((0,0,.06)),Vector(O[i])+Vector((0,0,.07))],.10,'Ziegel',7)
        for a,c in((O[0],O[1]),(O[1],O[2]),(O[2],O[3]),(O[3],O[0])):
            if math.dist(a,c)>.1:b.rohr([Vector(a)+Vector((0,0,.06)),Vector(c)+Vector((0,0,.06))],.12,'Ziegel',7)
    else:
        b.kasten((0,0,H-.02),(w,T,.1),'Haustein',fase=0,ohne=('-z',))
        for M,br in((Matrix(),w),(Matrix.Rotation(PI/2,4,'Z'),T),(Matrix.Rotation(-PI/2,4,'Z'),T)):
            b.M=M;ab=ht if br==w else hw;b.kasten((0,-ab-.02,H+.98),(br+.2,.32,.14),'Haustein',fase=.03);b.kasten((0,-ab-.02,H+.12),(br+.14,.28,.18),'Haustein',fase=.02);m=int(br/.34)
            for i in range(m+1):
                x=-br/2+br*i/m
                if i%6==0 or i==m:b.kasten((x,-ab-.02,H+.55),(.30,.30,.78),'Haustein',fase=.02);b.kugel((x,-ab-.02,H+1.22),.17,'Haustein',10)
                else:b.M=M@Matrix.Translation((x,-ab-.02,0));b.dreh([(.06,H+.20),(.105,H+.38),(.05,H+.60),(.075,H+.80),(.09,H+.92)],'Haustein',7);b.M=M
        b.M=Matrix()
        if dach=='kuppel':
            b.M=Matrix.Translation((0,.3,0));b.dreh([(2.35,H),(2.35,H+1.5),(2.62,H+1.56),(2.62,H+1.74),(2.4,H+1.8)],'Haustein',24)
            b.dreh([(2.4*math.cos(a),H+1.8+2.5*math.sin(a)) for a in np.linspace(0,PI/2-.09,11)],'Kupferdach',24)
            for i in range(12):a=i*PI/6;b.rohr([(2.43*math.cos(q)*math.cos(a),2.43*math.cos(q)*math.sin(a),H+1.8+2.53*math.sin(q)) for q in np.linspace(0,PI/2-.1,9)],.055,'Kupferdach',5)
            b.dreh([(.42,H+4.25),(.42,H+4.95),(.52,H+5.0),(.30,H+5.3),(.06,H+5.5),(.04,H+6.1),(.001,H+6.15)],'Haustein',12);b.M=Matrix()
        else:   # flaches Zeltdach hinter der Brüstung
            F=H+1.9;P=[(-hw+.5,-ht+.6,H+.25),(hw-.5,-ht+.6,H+.25),(hw-.5,ht-.3,H+.25),(-hw+.5,ht-.3,H+.25)];O=[(-2,0,F),(2,0,F),(2,.1,F),(-2,.1,F)]
            for i in range(4):ziegelflaeche(P[i],P[(i+1)%4],O[(i+1)%4],O[i],7)
    if dach!='kuppel':
        for s,y in((1,1.2),(-1,2.2)):
            x=s*hw*.55;o=H+(3.0 if dach!='balustrade' else 2.9);b.kasten((x,y,(H+o)/2),(.62,.62,o-H),'Putz',fase=.01);b.kasten((x,y,o),(.82,.82,.14),'Haustein',fase=.02)
            for q in(-.15,.15):b.dreh([(.10,o),(.09,o+.35),(.12,o+.38)],'Ziegel',8,M=Matrix.Translation((x+q,y,0)))
    o=b.objekt('hafenhaus');n=len(o.data.polygons);print('Hafenhaus',nr,'roh',n,flush=True)
    return o,1024,(n,int(n*.45),int(n*.17),int(n*.05)),(.45,-1,.18),0
HAEUSER={f'hafenhaus-{i}':(lambda i=i:haus(i)) for i in MASSE}
