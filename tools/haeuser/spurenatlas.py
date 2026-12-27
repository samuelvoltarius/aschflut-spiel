"""Atlas haus_spuren: acht Fensterscheiben, Wandbild, Putzreste, Ziegelflicken, Pfützen, Laub, Möwenkleckse.
Farbe mit Ausschnitt im Alpha, Normale, Mask-Map, Leuchtkarte (nur Scheiben). python spurenatlas.py
Felder in Pixeln: FELD[name]=(x,y,Breite,Höhe). Bauteile greifen mit uv(name,a,c) darauf zu (a nach rechts, c nach oben, je 0..1)."""
import numpy as np,json
N_=4096;FELD={f'scheibe{i}':(512*i,0,512,1536) for i in range(8)}
FELD.update(wandbild=(0,1536,1024,1024),putz_a=(1024,1536,1024,1024),putz_b=(2048,1536,1024,1024),ziegel_a=(3072,1536,1024,1024),pfuetze_a=(0,2560,1024,1024),pfuetze_b=(1024,2560,1024,1024),ziegel_b=(2048,2560,1024,1024),laub=(3072,2560,1024,1024),**{f'blatt{i}':(256*i,3584,256,256) for i in range(16)},**{f'klecks{i}':(512*i,3840,512,256) for i in range(8)})
def uv(n,a,c,rand=2.):x,y,w,h=FELD[n];return ((x+rand+(w-2*rand)*a)/N_,1-(y+h-rand-(h-2*rand)*c)/N_)
if __name__=='__main__':
    from atlas import nz,ss,mi,F,AUS,nd
    from PIL import Image,ImageDraw
    C=np.zeros((N_,N_,4),np.float32);NO=np.zeros((N_,N_,3),np.float32);NO[...,2]=1;M=np.zeros((N_,N_,4),np.float32);M[...,1]=1;M[...,3]=.2;E=np.zeros((N_,N_,3),np.float32)
    def rausch(h,w,l,s,p=2.4):
        """l in Pixeln"""
        r=np.random.default_rng(s);k=np.hypot(np.fft.rfftfreq(w)[None],np.fft.fftfreq(h)[:,None])*2*np.pi;f=np.fft.rfft2(r.standard_normal((h,w)))*(1+(k*l)**2)**(-p/2);f[0,0]=0;a=np.fft.irfft2(f,(h,w)).astype(np.float32);return a/a.std()
    def setze(n,c,a=1.,ho=None,glatt=.2,metall=0.,leucht=None,no=None,ao=1.):
        x,y,w,h=FELD[n];q=np.s_[y:y+h,x:x+w];C[q][...,:3]=c;C[q][...,3]=a;M[q][...,0]=metall;M[q][...,1]=ao;M[q][...,3]=glatt
        if ho is not None:gy,gx=np.gradient(ho);no=np.dstack([-gx,gy,np.ones_like(gx)])
        if no is not None:NO[q]=no/np.linalg.norm(no,axis=2,keepdims=True)
        if leucht is not None:E[q]=leucht
    def fuell(c,a):
        """Farbe unter den Rand ziehen, damit ferne Mip-Stufen keinen Saum zeigen."""
        w=(a>.5).astype(np.float32);z=c*w[...,None];g=w;m=c.reshape(-1,3)[w.ravel()>0].mean(0);b=np.dstack([nd.gaussian_filter(z[...,i],18) for i in range(3)])/np.maximum(nd.gaussian_filter(g,18),1e-3)[...,None];k=np.clip(nd.gaussian_filter(g,18)*20,0,1)[...,None];return np.where(w[...,None]>0,c,b*k+m*(1-k))
    # ---------------------------------------------------------------- Scheiben
    h,w=1536,512;y,x=np.mgrid[:h,:w].astype(np.float32);x/=w;y=1-y/h # y nach oben
    a=x*4+y*8;b=x*4-y*8;f=np.maximum(np.abs(a%1-.5),np.abs(b%1-.5));blei=ss(.448,.468,f);i=(np.floor(a)*7+np.floor(b)*13).astype(int)%97
    def falten(s,n=7):r=np.random.default_rng(s).random(4)*6;return .5+.5*np.sin(x*n*6.28+r[0]+.9*np.sin(y*5+r[1])+.5*np.sin(x*9+r[2]))
    warm=F(255,170,86);rot=F(232,120,48)
    for k in range(8):
        r=np.random.default_rng(40+k);t=r.random((97,3))-.5;wel=rausch(h,w,26,50+k);ra=np.minimum(np.minimum(x,1-x)*1.0,np.minimum(y,1-y)*3);st=ss(.16,0,ra)*.8+.35*ss(.4,2,rausch(h,w,60,60+k));q=1+.30*t[i,0]
        c=np.dstack([.060+.03*t[i,0],.074+.03*t[i,1],.076+.03*t[i,2]]);e=np.zeros((h,w,3),np.float32);gl=.93-.22*st
        lampe=lambda x0,y0,br:np.exp(-((x-x0)**2+((y-y0)*2.2)**2)/br)
        moebel=ss(.02,-.02,y-.20-.05*np.sin(x*5+k)) # dunkler Schatten der Brüstung und Möbel
        if k==0:e=warm*(.52+.48*lampe(.6,.55,.7))[...,None]*q[...,None]*(1-.55*moebel)[...,None]
        if k==1:e=rot*(.10+.34*lampe(.9,.35,.45))[...,None]*q[...,None]*(1-.6*moebel)[...,None]
        if k in(2,5):
            fa=falten(k);tu=F(150,132,102)*(.42+.40*fa)[...,None] if k==2 else F(126,122,108)*(.30+.42*fa)[...,None];c=mi(c,tu,.86*np.ones_like(x));saum=ss(.05,.03,y);c=mi(c,c*.5,saum)
            if k==2:e=mi(np.broadcast_to(rot,(h,w,3)),warm,fa)*(.13+.26*fa*(.5+.5*lampe(.5,.45,.9)))[...,None]*q[...,None]
        if k==3:
            ka=.62-.42*np.exp(-((y-.42)/.22)**2)-.10*ss(.42,.0,y);v=ss(.012,-.012,x-ka);fa=falten(3,9);e=mi(warm*(.42+.40*lampe(.75,.5,.5))[...,None]*(1-.5*moebel)[...,None],rot*(.07+.16*fa)[...,None],v)*q[...,None];c=mi(c,F(150,132,102)*(.35+.42*fa)[...,None],v*.85)
        if k==4:c=c*(.75+.5*y)[...,None]
        if k==6:
            for j,fb in((11,F(104,78,50)),(37,F(20,18,16)),(64,F(120,108,84)),(82,F(86,64,42))):
                m=(i==j)*(blei<.5);c=mi(c,fb*(1+.16*np.sin(x*160+j))[...,None],m*1.);gl=np.where(m,.25,gl)
            st=np.clip(st*1.5+.18,0,1)
        if k==7:l=lampe(.42,.30,.055);e=(warm*l[...,None]+rot*(.055+.12*lampe(.42,.32,.3))[...,None])*q[...,None]*(1-.75*moebel)[...,None]
        c=mi(c,F(120,110,90),np.clip(st*.42,0,1));e=e*(1-.45*np.clip(st,0,1))[...,None];c=mi(c,F(52,52,54),blei);e=mi(e,0*e,blei);hw=wel*2.2*(k!=99)+blei*3*np.sqrt(np.clip(1-((f-.5)/.05)**2,0,1));gy,gx=np.gradient(hw);no=np.dstack([-gx*.35+t[i,0]*.11*(1-blei),gy*.35+t[i,1]*.11*(1-blei),np.ones_like(x)])
        setze(f'scheibe{k}',c,1.,None,np.where(blei>.5,.42,gl),blei*.6,e,no,1-.4*blei)
    # ---------------------------------------------------------------- Wandflecken
    n=1024;y,x=np.mgrid[:n,:n].astype(np.float32)/n;y=1-y;R=np.hypot((x-.5),(y-.5))
    def putzfarbe(s):f_=rausch(n,n,2,s,1.7);g=rausch(n,n,90,s+1);l=nd.gaussian_filter1d(np.random.default_rng(s+2).standard_normal((n,n)),160,axis=0);l=nd.gaussian_filter1d(l,5,axis=1);l/=l.std();c=mi(np.broadcast_to(F(196,184,158),(n,n,3)),F(142,130,110),ss(-1.4,2.2,g+.5*l))*(1+.04*f_)[...,None];return c,f_,g
    def riss(s):return ss(.035,.008,np.abs(rausch(n,n,70,s,3.2)+.05*rausch(n,n,5,s+1)))*ss(.2,1.2,rausch(n,n,120,s+2))
    for q,s,fx,fy in(('putz_a',10,1.0,1.25),('putz_b',20,1.35,.85)):
        c,f_,g=putzfarbe(s);d=.36-np.hypot((x-.5)*fx,(y-.5)*fy)+.060*rausch(n,n,90,s+3,3)+.016*rausch(n,n,14,s+4,2.6)+.004*f_;loch=rausch(n,n,46,s+6,3.4)+.18*rausch(n,n,8,s+7);d=np.minimum(d,(1.55-loch)*.12);rand=np.minimum(np.minimum(x,1-x),np.minimum(y,1-y));d=np.minimum(d,(rand-.01));a=(d>0)*1.;c=mi(c,F(108,92,72)*(1+.1*f_)[...,None],ss(.022,.004,d)*.85);ri=riss(s+8);c=mi(c,F(84,74,60),ri*.7);setze(q,fuell(c,a),a,ss(0,.012,d)*5+.5*f_-ri*2,.16)
    # Zunftbild: Fisch über gekreuzten Rudern in einem Kranz, verblasst, ohne Schrift
    k=3;B=Image.new('RGB',(n*k,n*k),(196,184,158));D=ImageDraw.Draw(B);P=lambda *z:[(n*k*a_,n*k*(1-c_)) for a_,c_ in z];kr=lambda r,fa:D.ellipse([n*k*(.5-r),n*k*(.5-r),n*k*(.5+r),n*k*(.5+r)],fill=fa)
    kr(.425,(120,58,40));kr(.408,(206,168,92));kr(.372,(120,58,40));kr(.362,(62,98,108))
    for j in range(36): # Blattkranz im gelben Ring
        t=j/36*2*np.pi;r0=.39;c0=np.array([.5+r0*np.cos(t),.5+r0*np.sin(t)]);u=np.array([-np.sin(t),np.cos(t)]);v=np.array([np.cos(t),np.sin(t)])
        for sg in(-1,1):D.polygon(P(*[tuple(c0+u*.036*a_+v*sg*(.003+.012*np.sin(np.pi*a_)+.006*a_)) for a_ in np.linspace(0,1,9)],tuple(c0+v*sg*.001)),fill=(84,96,52))
    for j in range(5): # Wellen
        yy=.225+.032*j;D.line(P(*[(x_,yy+.010*np.sin(x_*42+j*1.7)) for x_ in np.linspace(.5-np.sqrt(max(0,.35**2-(.5-yy)**2)),.5+np.sqrt(max(0,.35**2-(.5-yy)**2)),90)]),fill=(150,176,168),width=int(n*k*.007))
    for sg in(-1,1): # Ruder
        u=np.array([sg*np.cos(1.02),np.sin(1.02)]);v=np.array([-u[1],u[0]]);m0=np.array([.5,.50]);Q=lambda s_,b_:tuple(m0+u*s_+v*b_);D.polygon(P(Q(-.31,-.009),Q(.17,-.009),Q(.17,.009),Q(-.31,.009)),fill=(176,128,72));D.polygon(P(Q(.15,-.010),Q(.20,-.032),Q(.31,-.034),Q(.325,0),Q(.31,.034),Q(.20,.032),Q(.15,.010)),fill=(190,142,82));D.line(P(Q(.19,0),Q(.31,0)),fill=(120,78,44),width=int(n*k*.004))
    ax=lambda t:np.array([.22+.52*t,.47+.10*np.sin(t*3.0)]);di=lambda t:.105*np.sin(np.pi*min(1,t*1.02+.02))**.72*(1-.42*t);T=np.linspace(0,1,40);ob=[tuple(ax(t)+(0,di(t))) for t in T];un=[tuple(ax(t)-(0,di(t)*.92)) for t in T]
    D.polygon(P(tuple(ax(.97)),(.83,.60),(.795,.49),(.84,.385)),fill=(170,84,50));D.polygon(P(tuple(ax(.32)+(0,.07)),tuple(ax(.45)+(0,.165)),tuple(ax(.70)+(0,.09)),tuple(ax(.72)+(0,.04))),fill=(170,84,50));D.polygon(P(*ob,*un[::-1]),fill=(212,204,178));D.polygon(P(*[tuple(ax(t)+(0,di(t)*.05)) for t in T],*un[::-1]),fill=(226,214,182))
    for j in range(4,17): # Schuppen
        for g_ in range(-3,4):
            t=j/18+.02*(g_%2);p_=ax(t)+(0,g_*.30*di(t));r_=.017
            if abs(g_*.30)<.86:D.arc([n*k*(p_[0]-r_),n*k*(1-p_[1]-r_),n*k*(p_[0]+r_),n*k*(1-p_[1]+r_)],100,260,fill=(96,112,112),width=int(n*k*.0032))
    D.line(P(*[tuple(ax(.20)+(.018*np.cos(t),.085*np.sin(t))) for t in np.linspace(-1.4,1.4,20)]),fill=(80,84,80),width=int(n*k*.006));p_=ax(.09)+(0,.022);D.ellipse([n*k*(p_[0]-.013),n*k*(1-p_[1]-.013),n*k*(p_[0]+.013),n*k*(1-p_[1]+.013)],fill=(44,40,36))
    bi=np.asarray(B.resize((n,n),Image.LANCZOS)).astype(np.float32)/255;c,f_,g=putzfarbe(30);ver=np.clip(.34+.16*rausch(n,n,110,33)+.10*rausch(n,n,16,34),.10,.88);ab=ss(.95,1.25,rausch(n,n,50,35,3.2)+.35*rausch(n,n,6,36));lum=bi.mean(2,keepdims=True);c=mi(c,mi(bi,np.broadcast_to(lum,bi.shape),np.full((n,n),.18))*.88*(1+.05*f_)[...,None],(1-ver)*(1-.92*ab));ri=riss(38)
    d=.47-np.maximum(np.abs(x-.5),np.abs(y-.5))+.018*rausch(n,n,70,39,3)+.008*rausch(n,n,10,41);loch=rausch(n,n,60,42,3.4)+.2*rausch(n,n,9,43);d=np.minimum(d,(1.85-loch)*.10+.4*ss(.36,.25,R)*.12);d=np.minimum(d,np.minimum(np.minimum(x,1-x),np.minimum(y,1-y))-.004);a=(d>0)*1.;c=mi(c,F(108,92,72),ss(.014,.003,d)*.8);c=mi(c,F(84,74,60),ri*.6);setze('wandbild',fuell(c,a),a,ss(0,.010,d)*4+.4*f_-ri*2,.17)
    # Ziegelflicken: 20 Lagen hoch und breit gleich 1,5385 m, passt in den Verband der Wand
    me=40/26;X_=x*me;Y_=y*me;l=2/26
    for q,s,far,fug in(('ziegel_a',50,[(184,122,82),(172,108,74),(196,138,98),(160,96,66)],(206,196,176)),('ziegel_b',60,[(104,60,48),(92,54,46),(118,70,54),(80,50,44)],(120,112,100))):
        r=np.random.default_rng(s);j=np.floor(Y_/l+1e-5).astype(int);br=np.where(j%2==0,.25,.125);ve=np.where(j%2==0,np.where(j%4==0,0,.125),.0625);u=X_+ve;ii=np.floor(u/br+1e-5).astype(int);dx=np.minimum(u-ii*br,(ii+1)*br-u);dy=np.minimum(Y_-j*l,(j+1)*l-Y_);d=np.minimum(dx,dy)+.0010*rausch(n,n,6,s+1);cx=np.clip((ii+.5)*br-ve,0,me);cy=(j+.5)*l;ph=r.random(6)*6.28
        bl=.60-np.hypot((cx-me/2)*(1.0 if s==50 else .82),(cy-me/2)*(.92 if s==50 else 1.15))+.11*np.sin(cx*5+ph[0]+cy*3)+.08*np.sin(cy*7+ph[1]);a=((bl>0)&(cx>.10)&(cx<me-.10))*1.;t=r.random((40,40,3))[np.clip(j,0,39),np.clip(ii,0,39)];f_=rausch(n,n,2,s+2,1.7);mi_=rausch(n,n,12,s+3);c=np.array(far,np.float32)[(t[...,0]*3.99).astype(int)]/255*(.88+.24*t[...,1:2])*(1+.06*f_+.07*mi_)[...,None];sst=ss(.0035,.0075,d);c=mi(F(*fug)*(1+.07*f_)[...,None],c,sst);setze(q,fuell(c,a),a,sst*3.2+.5*mi_*sst,.17,ao=.75+.25*sst)
    # ---------------------------------------------------------------- Boden
    for q,s,fx,fy in(('pfuetze_a',70,1.,1.12),('pfuetze_b',80,.92,2.1)):
        d=.33-np.hypot((x-.5)*fx,(y-.5)*fy)+.055*rausch(n,n,90,s,3)+.012*rausch(n,n,12,s+1,2.6);d=np.minimum(d,np.minimum(np.minimum(x,1-x),np.minimum(y,1-y))-.01);a=(d>0)*1.;c=mi(np.broadcast_to(F(62,54,42),(n,n,3)),F(30,28,25),ss(0,.09,d));setze(q,c,a,.10*rausch(n,n,40,s+2,3.5),.965-.12*ss(.02,0,d))
    laubf=[(146,86,34),(122,62,28),(168,120,46),(98,64,36),(134,104,48),(110,46,28)]
    def blatt(g,s,art):
        """Ein Blatt aufrecht im Quadrat g; liefert Farbe, Alpha, Höhe."""
        yy,xx=np.mgrid[:g,:g].astype(np.float32)/g;yy=1-yy;xx=xx-.5-.05*np.sin(yy*4+s);t=np.clip((yy-.16)/.78,0,1);br={0:.30*np.sin(np.pi*t**.8)**.9,1:.20*np.sin(np.pi*t**.7),2:.33*np.sin(np.pi*t**.85)**.7*(.74+.26*np.abs(np.cos(t*np.pi*3.4)))}[art];a=((np.abs(xx)<br)&(yy>.16)&(yy<.94))|((np.abs(xx)<.018)&(yy>.03)&(yy<=.2));ad=np.minimum(np.abs(xx),np.abs(((yy-np.abs(xx)*.9)*7)%1-.5)/7*.8+.012*(np.abs(xx)<.0));ad=ss(.014,.004,ad);r=np.random.default_rng(s);c=F(*laubf[s%6])*(1+.10*rausch(g,g,g/14,s+90))[...,None]*(.80+.4*r.random());c=mi(c,c*.55,ss(.3,1.6,rausch(g,g,g/9,s+91)));c=mi(c,c*.6+.05,ad*.7);return c,a*1.,ad*1.2+.6*np.abs(xx)*g/40
    for i_ in range(16):c,a,ho=blatt(256,i_,i_%3);setze(f'blatt{i_}',fuell(c,a),a,ho,.28)
    c=np.zeros((n,n,3),np.float32);c[:]=F(110,70,34);a=np.zeros((n,n),np.float32);ho=a.copy();r=np.random.default_rng(5) # verwehtes Laub, liegt flach auf dem Boden (1,2 m)
    for q in range(230):
        g=int(r.integers(64,104));cb,ab_,hb=blatt(g,int(r.integers(1000)),q%3);w_=r.uniform(0,360);ro=lambda z,o:nd.rotate(z,w_,reshape=False,order=o,mode='constant',cval=0);ab_=ro(ab_,1);hb=ro(hb,1);cb=np.dstack([ro(cb[...,z],1) for z in range(3)]);rr=abs(r.normal(0,.20));t=r.uniform(0,6.28);px=int(n*(.5+rr*np.cos(t)*1.05)-g/2);py=int(n*(.5+rr*np.sin(t)*.7)-g/2)
        if min(px,py)<4 or max(px,py)+g>n-4:continue
        z=np.s_[py:py+g,px:px+g];m=ab_>.5;c[z][m]=cb[m]/np.maximum(ab_[m],.5)[:,None];a[z][m]=1;ho[z][m]=hb[m]+q*.0
    setze('laub',fuell(c,a),a,ho,.26)
    for i_ in range(8):
        r=np.random.default_rng(300+i_);y2,x2=np.mgrid[:256,:512].astype(np.float32)/256;d=np.full(x2.shape,-1.,np.float32)
        for q in range(int(r.integers(5,12))):px,py=r.uniform(.15,1.85),r.uniform(.15,.85);ra=r.uniform(.018,.085)*(1 if q else 1.3);d=np.maximum(d,ra-np.hypot((x2-px)*r.uniform(.6,1),(y2-py)*r.uniform(.6,1)));[d.__iadd__(0)]
        d=d+.012*rausch(256,512,7,310+i_);a=(d>0)*1.;c=mi(np.broadcast_to(F(206,202,188),(256,512,3)),F(96,92,78),ss(.05,.085,d));setze(f'klecks{i_}',fuell(c,a),a,ss(0,.02,d)*2,.3)
    u=lambda q:(np.clip(q,0,1)*255+.5).astype(np.uint8);Image.fromarray(u(C)).save(AUS+'/haus_spuren_c.png');Image.fromarray(u(NO*.5+.5)).save(AUS+'/haus_spuren_n.jpg',quality=95,subsampling=0);Image.fromarray(u(M),'RGBA').save(AUS+'/haus_spuren_m.png');Image.fromarray(u(E)).resize((2048,2048),Image.BOX).save(AUS+'/haus_spuren_e.jpg',quality=93)
    p=AUS+'/atlas.json';J=json.load(open(p));J['spur']=dict(atlas='haus_spuren',oben=0,hoehe=N_);json.dump(J,open(p,'w'),indent=1);v=np.where(C[...,3:]>.5,C[...,:3]+E*.8,F(255,0,255)*.5);Image.fromarray(u(v)).resize((1400,1400),Image.BOX).save(AUS.replace('Unity-hdrp/Modelle/haeuser/Texturen','Pruefung/haeuser-arbeit')+'/spuren-vorschau.jpg',quality=90);print('SPUREN fertig')
