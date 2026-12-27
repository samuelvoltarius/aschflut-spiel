using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Die Standfläche liegt vor der Drehung im XZ-Raum. Erst beim Abtasten des
// Bodens und an der Wurzel wird der auf der Karte gespiegelte Z-Wert umgesetzt.
sealed class TalfaunaPose {
 public readonly Vector3[] p;
 public readonly Quaternion[] q;
 public Quaternion dreh;
 public float offen;
 public Vector3 schnabel;
 readonly int art,rumpf,hals,kopf,kiefer,schwanz;
 readonly int[] flug,bein,ohr;
 readonly Vector3[] bind;
 Gebiet grund;
 TalfaunaTier tier;
 float y0;
 float regRumpf,regFluegel,regOhren,regWarn;
 public TalfaunaPose(int art,Dictionary<string,int> nr,Vector3[] bind){
    this.art=art;this.bind=bind;p=new Vector3[bind.Length];q=new Quaternion[bind.Length];
    rumpf=nr["rumpf"];
    if(art==2){flug=new[]{nr["flugL"],nr["flugR"]};return;}
    hals=nr["hals"];kopf=nr["kopf"];
    if(art==0){
       kiefer=nr["kiefer"];schwanz=nr["schwanz"];
       flug=new[]{nr["flugL0"],nr["flugR0"]};
       bein=new[]{nr["beinL0"],nr["beinR0"]};
    }else{
       kiefer=nr["nase"];schwanz=nr["blume"];
       ohr=new[]{nr["ohrL"],nr["ohrR"]};
       bein=new[]{nr["vorL0"],nr["vorR0"],nr["hinterL0"],nr["hinterR0"]};
    }
 }
 static float S(float a,float b,float t){
    float u=Clamp01((t-a)/(b-a));return u*u*(3-2*u);
 }
 static Quaternion D(float x,float y,float z){
    float k=PI/360;
    x*=k;y*=k;z*=k;
    float a=Sin(x),b=Cos(x),c=Sin(y),d=Cos(y),e=Sin(z),f=Cos(z);
    return new Quaternion(d*a*f+c*b*e,c*b*f-d*a*e,d*b*e-c*a*f,d*b*f+c*a*e);
 }
 static Quaternion Zu(Vector3 a,Vector3 b){
    var v=Vector3.Cross(a,b);
    float s=Sqrt(a.sqrMagnitude*b.sqrMagnitude)+Vector3.Dot(a,b);
    float t=Sqrt(v.sqrMagnitude+s*s);
    return t<.0000001f?Quaternion.identity:new Quaternion(v.x/t,v.y/t,v.z/t,s/t);
 }
 Vector3 Punkt(int i,Vector3 punkt)=>p[i]+q[i]*(punkt-bind[i]);
 void Gelenk(int kind,int vater,Quaternion d){
    p[kind]=Punkt(vater,bind[kind]);q[kind]=q[vater]*d;
 }
 float Boden(Vector3 local){
    var ort=dreh*(local*tier.mass);
    return (grund.Hoehe(tier.ort+new Vector2(ort.x,-ort.z))-y0)/tier.mass;
 }
 Quaternion Hang(){
    float starr=1-S(.027f,.174f,tier.hoch/tier.mass);
    if(starr==0)return Quaternion.identity;
    float laengs=Boden(Vector3.back*.187f)-Boden(Vector3.forward*.187f);
    float quer=Boden(Vector3.right*.106f)-Boden(Vector3.left*.106f);
    float x=Clamp(Atan(laengs/.374f)*Rad2Deg,-28,28);
    float z=Clamp(Atan(quer/.212f)*Rad2Deg,-29,29);
    p[rumpf].y+=starr*(Boden(bind[rumpf])+.021f*S(7,25,Max(Abs(x),Abs(z))));
    return D(x*starr,0,z*starr);
 }
 public void Stelle(TalfaunaTier t,Gebiet g){
    Stelle(t,g,default(WildspurRegung));
 }
 public void Stelle(TalfaunaTier t,Gebiet g,WildspurRegung r){
    regRumpf=Clamp01(r.rumpf);regFluegel=Clamp01(r.fluegel);regOhren=Clamp01(r.ohren);regWarn=Clamp01(r.warnung);
    tier=t;grund=g;dreh=D(0,-t.winkel*Rad2Deg,0);y0=g.Hoehe(t.ort);
    if(art==0)Rabe(t);
    else if(art==1)Hase(t);
    else Falter(t);
 }
 void Rabe(TalfaunaTier t){
    float zeit=t.zeit,pick=t.folgend,atem=Sin(zeit*3.911f);
    float ruf=Sin(PI*Clamp01(t.ruf/.34f));
    float luft=t.hoch/t.mass,zug=t.fliegt?S(0,.38f,luft):0;
    float huepf=t.unterwegs&&!t.fliegt?Sin(PI*t.schritt):0;
    float glatt=t.gleiten,flug=t.flattern*(1-glatt);
    float landen=Max(S(0,.19f,t.aufsetzen),t.fliegt&&t.unterwegs?S(.861f,1,t.schritt):0);
    float schauen=t.blick*(1-.833f*pick)*(1-zug);
    float rollen=(1-zug)*1.44f*Sin(2.42f*zeit)+glatt*5.87f*Sin(zeit*3);
    float sprung=t.knick*.022f+landen*.019f;
    float flach=zug*Sin(PI*t.schritt);
    p[rumpf]=bind[rumpf]+new Vector3(.0036f*Sin(zeit*2.7f)+.0026f*regRumpf*Sin(zeit*1.61f),
        .0024f*atem-.024f*pick-.014f*flug*zug-sprung+.006f*t.heben+.0034f*regRumpf*Sin(zeit*2.3f)-.0042f*regWarn,
        -.015f*pick-.021f*huepf+.007f*ruf+.002f*regWarn);
    q[rumpf]=Hang()*D(.74f*atem-18.2f*pick+3.46f*ruf+6.5f*zug-12.31f*flach+landen*8.74f
                +1.9f*regRumpf*Sin(zeit*1.73f)-2.6f*regWarn,
                schauen*3.25f+2.2f*regRumpf*Sin(zeit*1.27f),rollen);
    Gelenk(hals,rumpf,D(-44.1f*pick+5.88f*t.heben+9.1f*ruf-14.4f*flach,
                       12.21f*schauen+4.1f*Sin(zeit)*zug,schauen*3.13f));
    Gelenk(kopf,hals,D(-18.88f*pick-1.42f*atem+4.26f*ruf+8.84f*flach
               +Sin(zeit*2.71f)*3.1f*(1-pick)*(1-zug)-3*t.heben,
               39.73f*schauen,-.61f*rollen+8.31f*schauen));
    Gelenk(kiefer,kopf,D(-14.37f*ruf-2.67f*pick,0,0));
    schnabel=Punkt(kopf,new Vector3(0,.278f,-.293f));
    if(pick>.56f){
       // Erst dicht am Boden den letzten Zentimeter an den Untergrund anpassen.
       float ziel=Boden(schnabel)+.0023f;
       float hub=Clamp(ziel-schnabel.y,-.034f,.062f)*S(.76f,.986f,pick);
       var delta=Vector3.up*hub;
       p[rumpf]+=delta;p[hals]+=delta;p[kopf]+=delta;p[kiefer]+=delta;schnabel+=delta;
    }
    Gelenk(schwanz,rumpf,D(-3.19f*Sin(zeit*3.84f)+3.27f*pick-12.16f*zug+2.63f*flug-11.3f*landen,
                       2.71f*Sin(zeit*1.52f)-4*schauen,-.86f*rollen));
    if(luft<.08f){
       var ende=Punkt(schwanz,new Vector3(0,.103f,.388f));
       float an=Max(0,Boden(ende)+.023f-ende.y-luft);
       if(an>.0001f)q[schwanz]=D(-Atan(an/.202f)*Rad2Deg,0,0)*q[schwanz];
    }
    offen=t.ausbreiten;
    float abflug=1-S(.053f,.32f,luft);
    float kraft=offen*offen;
    for(int j=0;j<2;j++){
       int i=this.flug[j];float s=j==0?-1:1;
       float hebung=Lerp(6.7f+31.71f*flug,33.2f,abflug)+landen*7.7f;
       float nachlauf=Sin(t.fluegel-.79f)*(1-glatt);
       float schau=regFluegel*(1-zug)*(1-kraft)*(.55f+.45f*Sin(zeit*1.83f+j*.9f));
       float alarm=regWarn*(1-zug)*(1-kraft);
       Gelenk(i,rumpf,D(-5.3f*flug*kraft+3.2f*schau,
                 s*((-4.31f*flug+6.9f*glatt)*kraft-7.4f*schau-5.2f*alarm),
                s*(hebung*kraft+(.29f*atem)*(1-offen)+15.5f*schau+8.6f*alarm)));
       Gelenk(i+1,i,D((2.2f-5.73f*flug)*kraft+2.4f*schau,
                s*((4.16f-8.77f*flug)*kraft-3.1f*schau),
               s*(6.37f*nachlauf-3.23f*glatt)*kraft+7.2f*schau+4.4f*alarm));
       Gelenk(i+2,i+1,D(-5.44f*flug*kraft-2.1f*schau,
                 s*((6.78f*nachlauf+2.2f)*kraft+4.6f*schau),
                s*(11.17f*nachlauf+2.01f*glatt)*kraft+9.3f*schau+5.4f*alarm));
       // Die Zehen verlassen den Boden erst nach dem Abdruck und greifen
       // beim Aufsetzen zuerst nach vorn, dann schließen die Armschwingen.
       int a=bein[j],d=a+2;
       var ziel=bind[d]+new Vector3(.014f*s*zug,.119f*zug+.031f*huepf,.174f*zug-.026f*huepf);
       Sohle(d,ziel,-91*zug-16*huepf,zug+huepf);
       Beuge(a,p[d]);
    }
 }

 void Hase(TalfaunaTier t){
    float zeit=t.zeit,atem=Sin(zeit*4.74f),fressen=t.folgend;
    float horchen=t.heben;
    float sprung=t.unterwegs?Clamp01((t.schritt-.097f)/.812f):0;
    float flug=Sin(PI*sprung);
    float vorn=S(.33f,.78f,sprung);
    float stoss=t.unterwegs?Sin(2*PI*sprung):0;
    float druck=.021f*t.knick+.018f*S(0,.14f,t.aufsetzen);
    float decken=flug*(t.flieht?1:.644f);
    float blick=t.blick*(1-.886f*fressen);
    p[rumpf]=bind[rumpf]+new Vector3(.0031f*Sin(2.84f*zeit)+.0024f*regRumpf*Sin(zeit*1.61f),
                    .0029f*atem-.011f*fressen-druck+.012f*horchen+.0032f*regRumpf*Sin(zeit*2.05f)-.0036f*regWarn,
                    .018f*t.knick-.015f*fressen);
    q[rumpf]=Hang()*D(.841f*atem-14.92f*fressen+5.73f*horchen+10.14f*stoss
                +1.4f*regRumpf*Sin(zeit*1.9f)-1.8f*regWarn,
                .89f*blick+2.1f*regRumpf*Sin(zeit*1.23f),-4.21f*decken*Sin(8*zeit));
    Gelenk(hals,rumpf,D(-32.71f*fressen+4.57f*horchen-11.56f*flug-.67f*atem,
                        11.76f*blick,1.31f*blick));
    Gelenk(kopf,hals,D(-8.43f*fressen-5.31f*horchen+4.86f*flug-5.74f*stoss
          +1.94f*Sin(2.47f*zeit)*(1-fressen)+2.53f*Sin(11.13f*zeit)*fressen,
          24.38f*blick+2.52f*Sin(zeit*3.1f)*fressen,5.47f*blick));
    Gelenk(kiefer,kopf,D(5.1f*Sin(38.1f*zeit),0,0));
    if(fressen>.77f){
       var nase=Punkt(kiefer,new Vector3(0,.217f,-.292f));
       float hebung=Clamp(Boden(nase)+.011f-nase.y,-.064f,.078f)*S(.801f,.985f,fressen);
       var delta=Vector3.up*hebung;
       p[rumpf]+=delta*.1f;p[hals]+=delta*.52f;p[kopf]+=delta;p[kiefer]+=delta;
    }
    Gelenk(schwanz,rumpf,D(-4.81f*atem-17.26f*horchen-28.36f*flug,6.17f*Sin(zeit*4.84f),.51f*stoss));
    for(int j=0;j<2;j++){
       float s=j==0?-1:1;
       float zucken=Pow(Max(0,Cos(zeit*2.479f+j*3.922f)),13)*Sin(zeit*26.73f);
       float ohrSchau=regOhren*(.6f+.4f*Sin(zeit*1.71f+j*1.37f));
       Gelenk(ohr[j],kopf,D(4.3f*Sin(2.51f*zeit+j)+46.1f*fressen-21.1f*horchen+51*decken
                   +6.37f*stoss+8*zucken+12.5f*ohrSchau-17.5f*regWarn,
                   s*(16.84f*blick+12.48f*Sin(zeit*1.234f+1.94f*j)+9.76f*zucken+11.5f*ohrSchau),
                   s*(5.32f*horchen-5.18f*fressen-4.57f*Sin(1.37f*zeit+3*j)+7.34f*zucken+8.6f*ohrSchau-6.5f*regWarn)));
    }
    for(int j=0;j<4;j++){
       int a=bein[j],d=a+2,e=a+3;
       bool vor=j<2;
       float s=j%2==0?-1:1;
       var ziel=bind[e];
       float land=vor?.5f*s*stoss*.027f:s*stoss*.018f;
       float vorgriff=vor?Lerp(.081f,-.119f,vorn):Lerp(.147f,-.121f,vorn);
       ziel+=new Vector3((vor?.009f:.024f)*s*flug,(vor?.047f:.073f)*flug,vorgriff*flug+land);
       float wink=vor?-48.8f*flug*(1-vorn):(-46*flug+26.2f*vorn*flug);
       Sohle(e,ziel,wink,flug);
       q[d]=D((vor?-26.5f:29.17f)*flug+7.13f*stoss,0,0)*q[e];
       p[d]=p[e]+q[d]*(bind[d]-bind[e]);
       Beuge(a,p[d]);
    }
 }
 void Sohle(int i,Vector3 ziel,float winkel,float luft){
    float schritt=art==0?.041f:.053f;
    float x=0,z=0;
    if(luft<.996f){
       float boden=Boden(ziel);
       float vor=Boden(ziel-Vector3.forward*schritt),zur=Boden(ziel+Vector3.forward*schritt);
       float links=Boden(ziel-Vector3.right*.023f),rechts=Boden(ziel+Vector3.right*.023f);
       x=Clamp(Atan((vor-zur)/(.0001f+2*schritt))*Rad2Deg,-24,24)*(1-luft);
       z=Clamp(Atan((rechts-links)/.046f)*Rad2Deg,-22,22)*(1-luft);
       ziel.y+=Clamp(boden,-.147f,.147f)*(1-luft);
    }
    var q1=q[i]=D(x+winkel,0,z);
    p[i]=ziel+(q1*Vector3.up-Vector3.up)*bind[i].y;
 }
 void Beuge(int a,Vector3 ziel){
    int b=a+1;
    var start=p[a]=Punkt(rumpf,bind[a]);
    var achse=ziel-start;float laenge=Max(.001f,achse.magnitude);achse/=laenge;
    var oben=bind[b]-bind[a];var unten=bind[b+1]-bind[b];
    var normal=Vector3.Cross(oben,unten);
    var pol=Vector3.Cross(achse,normal).normalized;
    float l=oben.magnitude,r=unten.magnitude;
    float reich=Clamp(laenge,Abs(l-r)+.001f,l+r-.0008f);
    float x=(l*l-r*r+reich*reich)/(2*reich);
    var mitte=p[b]=start+achse*(x+(laenge-reich)*.5f)+pol*Sqrt(Max(.000001f,l*l-x*x));
    q[a]=Zu(oben,mitte-start);q[b]=Zu(unten,ziel-mitte);
 }
 void Falter(TalfaunaTier t){
    float z=t.zeit;
    float reg=regRumpf,schau=regFluegel*(.6f+.4f*Sin(z*1.57f));
    p[rumpf]=bind[rumpf]+new Vector3(.0022f*reg*Sin(z*2.3f),.0028f*reg*Sin(z*3.1f)-.0012f*regWarn,0);
    q[rumpf]=D(14+11*Cos(3.1f*z)+2.6f*reg*Sin(z*1.87f)-2.2f*regWarn,
               5*Sin(z*4.8f)+3.4f*reg*Sin(z*1.3f),14*Sin(z*2.39f));
    float schlag=17+44.6f*t.flattern+12.61f*Cos(z*1.981f)+26f*schau+9f*regWarn*Sin(z*7.3f);
    Gelenk(flug[0],rumpf,D(0,-4*Sin(z*3.2f)-2.5f*schau,-schlag));
    Gelenk(flug[1],rumpf,D(0,4*Sin(z*3.2f)+2.5f*schau,schlag));
 }
}
}

