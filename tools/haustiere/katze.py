# Dorfkatze: Schulter 0,25 m, kurzes dichtes Fell, graubraun getigert mit weißem Latz und Socken, grüne Augen.
def katze(ziel=26000,h=.0010,menge=1.):
    f=Form('Katze');f.weich=.009;f.langab=.016;f.fuelle=.27;f.karteab=.0088;f.lid=1.07
    for n,p,v in(('rumpf',(0,.202,.06),None),('becken',(0,.206,.10),'rumpf'),('brust',(0,.200,-.03),'rumpf'),('hals',(0,.222,-.108),'brust'),('kopf',(0,.272,-.160),'hals'),('kiefer',(0,.268,-.190),'kopf')):f.gelenk(n,p,v)
    rp=[((0,.212,.160),.0135),((0,.196,.205),.0115),((0,.178,.252),.0105),((0,.176,.300),.0100),((0,.198,.342),.0095),((0,.234,.360),.0070)]
    for j in range(5):f.gelenk('rute%d'%j,rp[j][0],'rute%d'%(j-1) if j else 'becken');f.kap('rute%d'%j,rp[j][0],rp[j+1][0],rp[j][1],rp[j+1][1],1,.008)
    f.kap('becken',(0,.208,.132),(0,.210,.068),.036,.044,.84,.02);f.kap('rumpf',(0,.210,.068),(0,.203,.0),.044,.049,.84,.02);f.kap('rumpf',(0,.184,.06),(0,.181,-.04),.037,.042,.84,.02)
    f.kette('brust',[((0,.199,.01),.0515),((0,.194,-.055),.054),((0,.203,-.105),.045)],.78,.02);f.kap('brust',(0,.172,-.02),(0,.186,-.120),.034,.029,.82,.02);f.kap('brust',(0,.239,-.080),(0,.229,.005),.017,.018,.9,.02)
    f.kette('hals',[((0,.213,-.092),.039),((0,.245,-.132),.0325),((0,.268,-.158),.0305)],.94,.02)
    k='kopf';f.kap(k,(0,.2865,-.172),(0,.2875,-.192),.0375,.0355,1.08,.015);f.kap(k,(0,.2975,-.198),(0,.2935,-.210),.0270,.0230,1.12,.012);f.kap(k,(0,.2830,-.208),(0,.2790,-.2275),.0180,.0125,1.05,.010);f.kap(k,(0,.2965,-.214),(0,.2855,-.2345),.0100,.0058,1.05,.009);f.kap(k,(0,.2838,-.2365),(0,.2832,-.2385),.0046,.0040,1.25,.0030)
    def seite(v):
        f.kap(k,(v*.0215,.2795,-.184),(v*.0165,.2755,-.206),.0190,.0140,1,.012);f.kap(k,(v*.0074,.2742,-.2325),(v*.0125,.2730,-.2240),.0094,.0100,1,.0032);f.kap(k,(v*.0165,.3075,-.202),(v*.0190,.3055,-.208),.0085,.0060,1,.010);f.kap(k,(v*.0245,.3080,-.178),(v*.0265,.3170,-.177),.0125,.0095,1,.010)
        a=norm(V3(v*.44,.05,-.90));u=norm(np.cross(V3(0,1,0),a))*v;w=np.cross(a,u);f.augen.append(dict(ort=V3(v*.0178,.2925,-.2125),r=.0095,a=a,u=u,v=w*np.sign(w[1]),breit=.90,auf=.62,ab=.50,schraeg=.40,iris=.84,blick=V3(v*.345,.04,-.94)))
    for v in(-1,1):seite(v)
    f.kap('kiefer',(0,.2655,-.200),(0,.2640,-.2255),.0125,.0078,1.05,.0040);f.kap('kiefer',(0,.262,-.180),(0,.265,-.205),.016,.013,1,.012)
    lippe=lambda x:.2695-.0022*np.sin(np.clip(np.abs(x)/.013,0,1)*np.pi)+.002*np.maximum(0,np.abs(x)-.012)
    def maul(P):
        x,y,z=np.abs(P[:,0]),P[:,1],P[:,2];nah_=(z<-.205)&(y>.255)&(y<.30);return np.where(nah_,.0024*np.exp(-((y-lippe(x))/.0010)**2)*glatt(-.213,-.220,z)*glatt(.0165,.0125,x)+.0022*np.exp(-(x/.0009)**2)*glatt(.2815,.2795,y)*glatt(.267,.270,y)+.0026*np.exp(-((x-.0034)**2/.0000012+(y-.2828)**2/.0000016+(z+.2415)**2/.00002)),0)
    f.dellen.append(maul);kr=[]
    def laeufe(v):
        n='LR'[v>0];q=v*.031;b='vor'+n
        for j,p in enumerate([(v*.032,.190,-.112),(v*.034,.142,-.074),(q,.052,-.088),(q,.016,-.094)]):f.gelenk(b+str(j),p,b+str(j-1) if j else 'brust')
        f.kap(b+'0',(v*.021,.226,-.070),(v*.033,.186,-.116),.019,.024,.62,.016);f.kette(b+'0',[((v*.034,.186,-.113),.0235),((v*.035,.143,-.077),.0185)],.8,.014);f.kap(b+'0',(v*.031,.198,-.066),(v*.034,.148,-.069),.0225,.0140,.62,.014)
        f.kette(b+'1',[((v*.034,.143,-.076),.0150),((v*.033,.100,-.082),.0112),((q,.055,-.088),.0086)],.92,.009);f.kette(b+'2',[((q,.055,-.088),.0092),((q,.026,-.093),.0088)],1,.007);pfote(f,b+'3',q,-.096,.56,[])
        b='hinter'+n;q=v*.032
        for j,p in enumerate([(v*.026,.196,.112),(v*.036,.136,.078),(q,.072,.154),(q,.016,.138)]):f.gelenk(b+str(j),p,b+str(j-1) if j else 'becken')
        f.kap(b+'0',(v*.019,.212,.100),(v*.023,.200,.146),.0270,.0245,.8,.016);f.kette(b+'0',[((v*.023,.194,.112),.0425),((v*.033,.158,.094),.0315),((v*.036,.137,.081),.0195)],.64,.016);f.kap(b+'0',(v*.027,.186,.142),(v*.034,.132,.122),.0265,.0150,.64,.016)
        f.kette(b+'1',[((v*.036,.137,.081),.0165),((v*.034,.105,.118),.0124),((q,.076,.148),.0084)],.86,.010);f.kap(b+'2',(q,.079,.159),(q,.071,.154),.0078,.0096,.95,.007);f.kette(b+'2',[((q,.073,.153),.0086),((q,.026,.139),.0082)],1,.007);pfote(f,b+'3',q,.133,.55,[])
    for v in(-1,1):laeufe(v)
    for n,v in(('L',-1),('R',1)):f.gelenk('ohr'+n+'0',(v*.0255,.316,-.177),'kopf');f.gelenk('ohr'+n+'1',(v*.033,.338,-.177),'ohr'+n+'0')
    def nah(P):return np.min([np.linalg.norm(P-a['ort'],axis=1) for a in f.augen],0)
    def wichtig(P):
        kopf=glatt(-.155,-.18,P[:,2])*glatt(.235,.25,P[:,1]);g=.16+.40*kopf;g=np.maximum(g,np.exp(-(nah(P)/.0155)**2));g=np.maximum(g,.9*glatt(-.206,-.215,P[:,2])*glatt(.300,.292,P[:,1])*(P[:,1]>.25));return np.maximum(g,.72*glatt(.032,.022,P[:,1]))
    GRUND,STREIF,HELL,WEISS=0x8a7459,0x2b221b,0xb59b78,0xeae4da
    def farbe(P,n):
        x,y,z=np.abs(P[:,0]),P[:,1],P[:,2];s=np.sign(P[:,0]);r=rausch(P,48);r2=rausch(P,140,2.);a=np.tile(c(GRUND),(len(P),1));a=misch(a,HELL,glatt(.20,.16,y+.006*r)*.6);a=misch(a,0x5d4a38,glatt(.225,.245,y)*(z>-.14)*.6)
        # Streifen: am Rumpf senkrecht, leicht gebogen und zur Schulter hin enger; Aalstrich auf dem Rücken
        rumpf=(z>-.135)&(z<.175)&(y>.10);q0=np.stack([s*.4,y*0,z],1);w=np.sin((z+.10*(y-.20)-.55*np.maximum(0,y-.205)+.004*r+.0065*rausch(P,31,2.))*2*np.pi/.0300+1.4*np.sin(z*23+.8*s)+1.9*rausch(P,15,1.));st=glatt(.05,.70,w-.12+.45*r2+1.15*rausch(P,29,4.))*glatt(.150,.175,y+.006*r)*rumpf;a=misch(a,STREIF,st*.86);a=misch(a,STREIF,glatt(.0120,.0040,x+.0035*r)*(y>.225)*(z>-.12)*(z<.17)*.85)
        bein=(y<.155)&(z<.17);wb=np.sin((y+.12*z+.003*r)*2*np.pi/.0245);a=misch(a,STREIF,glatt(.15,.95,wb+.75*rausch(P,44,7.))*bein*glatt(.045,.07,y)*.42)
        schw=(z>.165);ws=np.sin((z+.6*np.maximum(0,y-.176)*(z>.30))*2*np.pi/.031);a=misch(a,STREIF,schw*np.maximum(glatt(.0,.5,ws)*.85,glatt(.205,.222,y)*(z>.3)))
        k=(z<-.150)&(y>.245);hals=(z<-.10)&(z>-.170)&(y>.19)&(y<.29);a=misch(a,STREIF,hals*glatt(.35,.8,np.sin((y-.9*z)*2*np.pi/.030))*.7)
        # Kopf: Stirnstreifen (M), Augenstrich, Wangenbänder, helle Brillen
        a=misch(a,HELL,k*np.exp(-((x-.018)**2+(y-.281)**2+(z+.215)**2)/.00006)*.8);a=misch(a,0xd9c6a4,k*np.exp(-((x-.0165)**2/.00004+(y-.3075)**2/.000012+(z+.214)**2/.0001))*.85)
        a=misch(a,STREIF,k*glatt(.3035,.3085,y+.0012*r2)*glatt(.35,.8,np.cos((x+.0010*r2)*2*np.pi/.0118))*glatt(.024,.018,x)*.85);a=misch(a,STREIF,k*glatt(.022,.027,x)*glatt(.20,.65,np.sin((y+.55*z+.0008*r2)*2*np.pi/.0165+.6))*glatt(-.212,-.200,z)*.8)
        a=misch(a,0x8f6a4c,k*glatt(.0060,.0025,x)*glatt(-.216,-.228,z)*(y>.283)*.5);mund=k*glatt(-.2125,-.2205,z+.0010*r2)*glatt(.2835,.2795,y);a=misch(a,WEISS,mund);a=misch(a,WEISS,k*glatt(.272,.267,y));a=misch(a,WEISS,glatt(-.098,-.116,z+.004*r)*glatt(.248,.228,y+.004*r)*glatt(.026,.018,x)*(y>.12))
        a=misch(a,WEISS,glatt(.140,.130,y+.004*r)*glatt(.020,.012,x));a=misch(a,WEISS,(z<.0)*glatt(.044,.036,y+.003*r));a=misch(a,WEISS,(z>.0)*glatt(.060,.050,y+.004*r)*(z<.18));return a*(1+.05*r+.06*r2)[:,None]
    p,n,i=netz(f,h,ziel,wichtig);o,w=gewichte(f,p);haut=Teil('Haut',p,n,farbe(p,n),np.stack([p[:,2],p[:,1]],1),o,w,i)
    def malen(p,n,pm):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];ko=(y>.25)&(z<-.18);lang=wuchs(leit,p,.0105)[1];col=farbe(pm,n)*(.80-.14*glatt(.008,.018,lang))[:,None]
        na=ko*glatt(-.2378,-.2388,z)*glatt(.2798,.2808,y)*glatt(.0054,.0045,x)*glatt(.2890,.2872,y);rand=ko*np.exp(-((y-lippe(x))/.0010)**2)*glatt(-.216,-.222,z)*glatt(.0165,.0115,x)*.8;col=misch(col,0x8a625b,na);col=misch(col,0x2a1512,na*(maul(p)>.0011));col=misch(col,0x3a2420,rand);lid=0*x
        for a in f.augen:
            q=p-a['ort'];s=q@a['a'];d=np.hypot(q@a['u']/.98,(q@a['v']-a['schraeg']*(q@a['u']))/.80);lid=np.maximum(lid,(s>0)*glatt(.0095,.0088,d))
        col=misch(col,0x17110f,lid);sohle=glatt(.0045,.0025,y);col=misch(col,0xa8766c,sohle);nackt=np.clip(na+rand+lid+sohle,0,1);return col,.88+(.55-.88)*nackt,nackt
    teile=[haut]
    for a in f.augen:teile.append(augapfel(f,a,(0x6f7438,0x9a9450,0x15150b,0x4a3d33),(.34,.80)))
    def ohrfarbe(P,u,w_,inn):a=np.tile(c(0x5a4635),(len(P),1));return misch(a,0xb58a7c,inn*glatt(1.02,.55,w_)*glatt(1.,.55,u)*.9)
    ohren=[]
    for m,v in(('L',-1),('R',1)):t=ohr(f,v,'ohr'+m,(.0245,.3105,-.177),.043,.039,(.34,.94,.06),(.42,.05,-.9),1.15,.0,ohrfarbe,.0011,.80);ohren.append(t);teile.append(t)
    leit=[(0,.290,-.236,(0,.6,.9),.0030,.10),(0,.305,-.220,(.05,.9,.5),.0045,.10),(.010,.276,-.236,(.8,-.1,.7),.0050,.14),(0,.262,-.230,(.1,-.8,.6),.0065,.16),(.018,.306,-.213,(.25,.9,.5),.0045,.10),(.030,.292,-.203,(.6,.1,.9),.0065,.12),(.022,.278,-.216,(.7,-.45,.7),.0065,.14),(0,.327,-.190,(.05,.25,1),.0085,.12),(.038,.284,-.180,(.35,-.7,.8),.0140,.18),(.030,.262,-.180,(.3,-1,.4),.0170,.2),(0,.250,-.190,(.05,-1,.3),.0170,.2),
     (0,.310,-.150,(0,-.3,1),.0125,.09),(0,.265,-.110,(0,-.4,1),.0145,.09),(.035,.24,-.13,(.1,-.8,.7),.015,.10),(0,.21,-.150,(.05,-1,.1),.018,.14),(0,.165,-.135,(.05,-1,.3),.017,.13),(0,.248,-.05,(.1,-.1,1),.0135,.07),(0,.250,.06,(.1,-.05,1),.0135,.07),(0,.243,.14,(.1,-.2,1),.0145,.08),(.045,.205,-.05,(0,-.45,1),.0135,.07),(.045,.205,.05,(0,-.45,1),.0140,.07),(0,.140,-.02,(.1,-.3,1),.017,.12),(0,.142,.07,(.1,-.4,1),.019,.13),
     (.045,.18,-.10,(0,-1,.35),.014,.11),(.045,.14,-.08,(0,-1,.3),.0105,.11),(.034,.09,-.09,(0,-1,.1),.0080,.10),(.031,.04,-.10,(0,-1,0),.0068,.11),(.031,.018,-.115,(0,-.3,-1),.0060,.12),(.045,.19,.11,(0,-.75,.8),.0165,.12),(.045,.145,.09,(0,-1,.4),.0125,.11),(.034,.16,.155,(0,-1,.3),.020,.17),(.036,.11,.12,(0,-.9,.6),.0100,.11),(.032,.07,.165,(0,-1,.1),.0080,.11),(.032,.04,.14,(0,-1,-.1),.0068,.11),(.032,.018,.115,(0,-.3,-1),.0060,.12),
     (0,.215,.18,(.0,-.4,1),.019,.16),(0,.185,.23,(.0,-.35,1),.021,.2),(0,.175,.28,(0,-.05,1),.021,.2),(0,.19,.33,(0,.6,.8),.021,.2),(0,.23,.36,(0,1,.35),.019,.2)]
    LUPE=lambda q:q+(q-V3(0,.28,-.21))*(1.0*glatt(-.13,-.18,q[:,2])*glatt(.22,.25,q[:,1]))[:,None]
    teile[0]=backen(f,haut,malen,leit,.0105,LUPE,4096,.00026,ORDNER,'katze')
    def frei(P):
        x,y,z=np.abs(P[:,0]),P[:,1],P[:,2];g=glatt(.0098,.0122,nah(P));g*=1-(z<-.2365)*(y>.2795)*(x<.0075);g*=np.where((z<-.213)&(y>.255),1-.9*np.exp(-((y-lippe(x))/.0012)**2),1);return g*glatt(.002,.006,y)
    teile+=fell(f,haut,leit,farbe,.0105,frei,8.5,(.0030,.0055),menge,.5)
    for t in ohren:
        A=t.p;fl=.5*np.linalg.norm(np.cross(A[t.i[:,1]]-A[t.i[:,0]],A[t.i[:,2]]-A[t.i[:,0]]),axis=1);inn=t.innen[t.i[:,0]];u=t.u[t.i].mean(1);wq=t.quer[t.i].mean(1);g=fl*np.where(inn>0,.42*glatt(.75,.1,u)*(np.abs(wq)>.35),1.);M=int(1700*menge);s=rng.choice(len(t.i),M,p=g/g.sum());b=rng.dirichlet((1,1,1),M);q=(A[t.i[s]]*b[:,:,None]).sum(1);nn=norm((t.n[t.i[s]]*b[:,:,None]).sum(1));U_,W_=u[s],wq[s];d=norm(np.gradient(A[:300].reshape(20,15,3),axis=0)).reshape(-1,3)
        innen=inn[s]>0;r=d[t.i[s,0]%300]-np.where(innen,1.1*np.sign(W_),0)[:,None]*t.q*.8;l=np.where(innen,.013*(1-U_)+.004,.0050+.004*(1-U_))*rng.uniform(.75,1.25,M);cc=misch(np.tile(c(0x7a644c),(M,1)),STREIF,glatt(.70,.98,U_)*.7);cc=np.where(innen[:,None],c(0xd8cbb8),cc);teile.append(karten(f,q,nn,r,l,np.where(innen,.25,.08),np.clip(l*.30,.0016,.0030),cc,t.o[t.i[s,0]],t.w[t.i[s,0]],l>0,2,np.full(M,.2)))
    def setz(w0):
        P=np.array(w0,float)[None]
        for _ in range(6):P=P-grad(f,P)*feld(f,P)[:,None]
        return P[0]
    for v in(-1,1):
        for j in range(12):
            a=setz((v*(.0085+.0016*(j%4)),.2775-.0022*(j//4),-.2375+.0022*(j%4)));teile.append(tasthaar(f,'kopf',a,a+V3(v*(.044+.008*(j%4)),.012-.011*(j//4)+.002*(j%4),.004+.010*(j%4)),.00020,0xf0ebe2))
        for j in range(4):a=setz((v*(.012+.004*j),.3085,-.212));teile.append(tasthaar(f,'kopf',a,a+V3(v*(.008+.006*j),.026-.002*j,-.004+.006*j),.00016,0xf0ebe2,.25))
    f.hoch=lambda P:wuchs(leit,P,.0105)[1]
    return f,teile
