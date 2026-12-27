using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Auftritt {
 // Höhe des Knöchels (Riglage samt r.hoehe), bei der die Schuhsohle in dieser Drehung den Boden gerade berührt.
 internal static float Knoechel(Quaternion q){float dy=(q*Vector3.up).y,dz=(q*Vector3.forward).y,gap=100;for(int k=0;k<rand.Length;k+=2)gap=Min(gap,dy*rand[k]+dz*rand[k+1]);return Grund-gap;}
}
// O22: Stolpern und Ausrutschen als Bewegung mit Masse. Es gibt keine fertigen Posen: Der Boden gibt einen Stoß,
// Rumpf, Becken und Arme sind gedämpfte Federn, ein Rettungsschritt fängt das Gewicht. Winkel in Grad, riglokal: +x Neigung nach vorn, +z Fahrtrichtung.
// Läuft nach der Grundpose (und nach Leben), vor dem Fußaufsatz.
public sealed class Fehltrittkoerper {
 struct Feder {
  public float x,v;
  // Halbimplizit in Teilschritten: gleiches Bild bei 30 und 144 Bildern je Sekunde.
  public void Zieh(float ziel,float w,float d,float dt){v+=(w*w*(ziel-x)-2*d*w*v)*dt;x+=v*dt;}
 }
 Feder nick,roll,dreh,tief,vor,armVL,armVR,armSL,armSR,kopf,brust;
 Fahrt.Fehltritt art;float zeit,wucht,anteil,tempo;int fuss;bool neu,gelandet;
 Vector3 haken,ab,zielFuss;float gleit,gleitV,weit=.4f;Vector3 ortAlt;bool ortDa;
 public float Rumpf=>nick.x;public float Tiefe=>tief.x;public int Rettungsfuss=>fuss;public bool Aktiv=>anteil>0||Abs(nick.x)>.05f||tief.x>.001f;
 public Vector3 Handlauf; // für die Probe: Lage des Rettungsfußes in der Welt
 public void Beginne(Fahrt.Fehltritt a,float staerke){art=a;zeit=0;wucht=staerke;neu=true;gelandet=false;gleit=gleitV=0;}
 static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 public void Schritt(Skelett r,Transform wurzel,float dt,bool abbruch){
  if(dt<=0)return;
  var o=wurzel.position;float masse=Max(.2f,wurzel.lossyScale.y);
  float vNeu=ortDa?Vector3.Dot(o-ortAlt,wurzel.forward)/dt/masse:0;ortAlt=o;ortDa=true;if(Abs(vNeu)>9)vNeu=0;tempo=Lerp(tempo,vNeu,1-Exp(-dt*20));
  if(dt>.2f){nick=roll=dreh=tief=vor=armVL=armVR=armSL=armSR=kopf=brust=default;art=Fahrt.Fehltritt.Keiner;anteil=0;return;}
  if(abbruch)art=Fahrt.Fehltritt.Keiner;
  if(art==Fahrt.Fehltritt.Keiner&&!Aktiv)return;
  var n=r.mass.nr;int fl=n["foot_l"],fr=n["foot_r"];
  Vector3 Welt(Vector3 p)=>wurzel.TransformPoint(p+Vector3.up*r.hoehe);
  Vector3 Rig(Vector3 p)=>wurzel.InverseTransformPoint(p)-Vector3.up*r.hoehe;
  if(neu){
   neu=false;
   // Hängen bleibt der Fuß, der gerade nach vorn schwingt. Wegrutschen kann nur der, der vorn aufsetzt.
   bool links=art==Fahrt.Fehltritt.Stolpern?r.stelle[fl].y>r.stelle[fr].y:r.stelle[fl].z>r.stelle[fr].z;fuss=links?0:1;haken=ab=Welt(r.stelle[links?fl:fr]);
  }
  int f=fuss==0?fl:fr;float seite=Sign(r.stelle[n[fuss==0?"thigh_l":"thigh_r"]].x);
  int teile=Max(1,CeilToInt(dt/.0085f));float h=dt/teile;
  for(int i=0;i<teile;i++){
   zeit+=h;float t=zeit;
   if(art==Fahrt.Fehltritt.Stolpern){
    // Der Fuß steht, der Körper läuft weiter: ein kurzer Drehstoß nach vorn und zur Seite des hängenden Fußes.
    if(t<.17f){float g=Sin(PI*t/.17f)*wucht*h/.17f;nick.v+=400*g;roll.v+=70*seite*g;dreh.v+=140*seite*g;}
    if(!gelandet&&t>.36f){gelandet=true;tief.v+=1.25f*wucht;nick.v-=62*wucht;roll.v-=34*seite*wucht;}
   }else if(art==Fahrt.Fehltritt.Rutschen){
    // Der vordere Fuß läuft weg, der Rumpf bleibt zurück, das Becken sackt, danach wirft sich der Oberkörper nach vorn.
    if(t<.16f){float g=Sin(PI*t/.16f)*wucht*h/.16f;nick.v-=300*g;roll.v-=120*seite*g;tief.v+=1.9f*g;gleitV+=3.6f*g;}
    if(t>.24f&&t<.38f)nick.v+=215*wucht*h/.14f;
    gleitV*=Exp(-h*6.5f);gleit+=gleitV*h;
    if(!gelandet&&t>.44f){gelandet=true;tief.v+=.42f*wucht;roll.v+=46*seite*wucht;}
   }
   nick.Zieh(0,6.6f,.52f,h);roll.Zieh(0,7.4f,.42f,h);dreh.Zieh(0,7,.5f,h);tief.Zieh(0,9.5f,.62f,h);
   vor.Zieh(Clamp(nick.x*.0028f,-.05f,.07f),10,.8f,h);
   // Arme reagieren auf das, was der Rumpf tut, und kommen deshalb später an. Die Gegenseite greift weiter aus.
   float faellt=Clamp(nick.x/15,-1.2f,1.4f),kipp=Clamp(roll.x/8,-1,1),wach=art==Fahrt.Fehltritt.Keiner?.5f:1;
   float vorn=Max(0,faellt),hinten=Max(0,-faellt);
   // Rudern: Der Arm gegenüber dem hängenden Fuß greift vor, der andere schwingt seitlich zurück; beim Auffangen tauschen sie halb die Richtung.
   float ruder=art==Fahrt.Fehltritt.Keiner?0:S(.07f,.20f,t)*(1-S(.50f,.95f,t))*wucht,um=1-1.35f*S(.34f,.58f,t);bool st=art==Fahrt.Fehltritt.Stolpern;
   float gv=(st?-44:-26)*ruder*um,nv=(st?34:16)*ruder*um,gs=(st?34:22)*ruder,ns=(st?50:30)*ruder;
   float l=fuss==0?.72f:1.12f,re=fuss==0?1.12f:.72f;
   armVL.Zieh(wach*(-34*vorn*l+20*hinten*re)+(fuss==0?nv:gv),11.5f,.55f,h);armVR.Zieh(wach*(-34*vorn*re+20*hinten*l)+(fuss==0?gv:nv),10.4f,.58f,h);
   armSL.Zieh(wach*(24*vorn+62*hinten*l+26*Max(0,-kipp)+8*Abs(kipp))+(fuss==0?ns:gs),10.6f,.5f,h);armSR.Zieh(wach*(24*vorn+62*hinten*re+26*Max(0,kipp)+8*Abs(kipp))+(fuss==0?gs:ns),11.4f,.5f,h);
   // Der Kopf sucht erst den Boden vor den Füßen und richtet sich dann vor dem Rumpf wieder auf.
   kopf.Zieh(-.62f*nick.x+(art==Fahrt.Fehltritt.Keiner?0:(st?25:19)*wucht*S(.06f,.2f,t)*(1-S(.62f,1f,t))),12,.8f,h);
   // Die Brust hängt dem Becken nach und schwingt über.
   brust.Zieh(nick.x,8.5f,.34f,h);
  }
  if(tief.x<0){tief.x=0;tief.v=Max(0,tief.v);}
  // Der aufgesetzte Fuß löst sich, sobald der Körper über ihn hinweg ist. Sonst reicht das Bein nicht und er schleift.
  float dauer=art==Fahrt.Fehltritt.Stolpern?.36f+Clamp((weit+.17f)/Max(.5f,tempo),.10f,.28f):.74f;
  if(art!=Fahrt.Fehltritt.Keiner&&zeit>1.5f)art=Fahrt.Fehltritt.Keiner;
  anteil=art==Fahrt.Fehltritt.Keiner?MoveTowards(anteil,0,dt*6):S(0,.05f,zeit)*(1-S(dauer,dauer+(art==Fahrt.Fehltritt.Stolpern?.17f:.24f),zeit));
  // --- Füße merken, Rumpf setzen, Füße wieder an ihren Platz: So beugen sich die Knie unter dem Gewicht.
  Vector3 pl=r.stelle[fl],pr=r.stelle[fr];var ql=r.drehung[fl];var qr=r.drehung[fr];int cl=n["calf_l"],cr=n["calf_r"];Vector3 kl=r.stelle[cl],kr=r.stelle[cr];
  if(anteil>0){
   var eigen=fuss==0?pl:pr;var q=fuss==0?ql:qr;Vector3 p;Quaternion lage;var geh=fuss==0?ql:qr;
   var flach=Quaternion.LookRotation(Vector3.ProjectOnPlane(q*Vector3.forward,Vector3.up).normalized,Vector3.up);
   float x0=eigen.x;
   if(art!=Fahrt.Fehltritt.Rutschen){
    if(zeit<.10f){
     // Schuhspitze hängt an der Kante: der Fuß bleibt in der Welt stehen.
     p=Rig(haken);lage=flach*Quaternion.Euler(24*S(0,.08f,zeit),0,0);p.y=Max(p.y,Auftritt.Knoechel(lage)-r.hoehe+.004f);ab=haken;
    }else if(zeit<.36f){
     // Schneller, hoher und weiter Schritt vor den fallenden Körper.
     float s=(zeit-.10f)/.26f,b=s*s*(3-2*s);var a=Rig(ab);
     weit=.27f+.066f*Clamp(tempo,0,4.6f)*wucht;var z=new Vector3(x0*1.12f,0,weit);
     p=Vector3.Lerp(a,z,b);lage=flach*Quaternion.Euler(Lerp(30,-13,S(.1f,.9f,s)),0,0);
     p.y=Auftritt.Knoechel(lage)-r.hoehe+(.055f+.10f*wucht)*Sin(PI*Pow(s,.8f));zielFuss=Welt(p);
    }else{
     // Der Fuß steht und bleibt stehen, der Körper geht darüber hinweg; die Spitze klappt nach der Ferse auf den Boden.
     p=Rig(zielFuss);lage=flach*Quaternion.Euler(-13*(1-S(.36f,.43f,zeit))+Max(0,-p.z-.12f)*70,0,0);p.y=Auftritt.Knoechel(lage)-r.hoehe;
    }
   }else{
    if(zeit<.40f){
     // Gleiten: der Fuß läuft mit dem Körper mit und noch ein Stück voraus, die Ferse trägt.
     p=new Vector3(x0*1.05f,0,Min(eigen.z*(1-S(0,.1f,zeit))+Max(eigen.z,.16f)*S(0,.1f,zeit),.34f)+gleit);p.z=Min(p.z,.60f);lage=flach*Quaternion.Euler(-9*S(0,.12f,zeit),0,0);p.y=Auftritt.Knoechel(lage)-r.hoehe;ab=Welt(p);
    }else{
     // Zurück unter den Körper, flach und vorsichtig aufgesetzt.
     float s=Clamp01((zeit-.40f)/.22f),b=s*s*(3-2*s);var a=Rig(ab);
     if(s<1){p=Vector3.Lerp(new Vector3(a.x,0,a.z),new Vector3(x0*1.25f,0,.10f),b);lage=flach*Quaternion.Euler(-9*(1-b),0,0);p.y=Auftritt.Knoechel(lage)-r.hoehe+.05f*Sin(PI*s);zielFuss=Welt(p);}
     else{p=Rig(zielFuss);lage=flach;p.y=Auftritt.Knoechel(lage)-r.hoehe;}
    }
   }
   p=Vector3.Lerp(eigen,p,anteil);lage=Quaternion.Slerp(geh,lage,anteil);
   if(fuss==0){pl=p;ql=lage;}else{pr=p;qr=lage;}
   Handlauf=Welt(p);
   if(art==Fahrt.Fehltritt.Rutschen){
    // Das andere Bein kommt rasch herunter und trägt gebeugt auf dem Ballen, bis der vordere Fuß wieder steht.
    var e=fuss==0?pr:pl;var qe=fuss==0?qr:ql;float w=anteil*S(.05f,.2f,zeit)*(1-S(.58f,.78f,zeit));
    var fl2=Quaternion.LookRotation(Vector3.ProjectOnPlane(qe*Vector3.forward,Vector3.up).normalized,Vector3.up)*Quaternion.Euler(26,0,0);
    var z=new Vector3(e.x*1.35f,Auftritt.Knoechel(fl2)-r.hoehe,-.16f);
    e=Vector3.Lerp(e,z,w);qe=Quaternion.Slerp(qe,fl2,w);if(fuss==0){pr=e;qr=qe;}else{pl=e;ql=qe;}
   }
  }
  var schub=new Vector3(roll.x*-.0022f,-Min(tief.x,.17f),vor.x-(art==Fahrt.Fehltritt.Rutschen?.15f*anteil*S(.05f,.25f,zeit)*(1-S(.4f,.6f,zeit)):0));
  for(int j=0;j<r.stelle.Length;j++)r.stelle[j]+=schub;
  // Beide Beine müssen reichen, sonst sinkt das Becken weiter.
  float fehlt=0;
  void Reiche(int a,int b,int c,Vector3 z){float l=((r.stelle[b]-r.stelle[a]).magnitude+(r.stelle[c]-r.stelle[b]).magnitude)*.985f;var d=z-r.stelle[a];float y=l*l-d.x*d.x-d.z*d.z;fehlt=Max(fehlt,-d.y-Sqrt(Max(0,y)));}
  int tl=n["thigh_l"],tr=n["thigh_r"];if(anteil>0){Reiche(tl,cl,fl,pl);Reiche(tr,cr,fr,pr);fehlt=Clamp(fehlt,0,.12f)*anteil;if(fehlt>0)for(int j=0;j<r.stelle.Length;j++)r.stelle[j].y-=fehlt;}
  r.DreheUm(r.becken,Quaternion.Euler(nick.x*.30f,dreh.x*.35f,roll.x*.35f));
  Bein(tl,cl,fl,pl,ql,kl);Bein(tr,cr,fr,pr,qr,kr);
  void Bein(int a,int b,int c,Vector3 z,Quaternion q,Vector3 knie){r.Kette(a,b,c,z,(knie+schub+z)*.5f+Vector3.forward*.32f+Vector3.up*.12f,1);r.DreheUm(c,q*Quaternion.Inverse(r.drehung[c]));}
  void D(string k,float x,float y,float z){r.DreheUm(n[k],Quaternion.Euler(x,y,z));}
  D("spine_01",nick.x*.26f,dreh.x*-.25f,roll.x*.2f);float nach=Clamp(brust.x-nick.x,-12,12);D("spine_02",nick.x*.24f+nach*.28f,dreh.x*-.35f,roll.x*.15f);D("spine_03",nick.x*.20f+nach*.34f,dreh.x*-.45f,-roll.x*.25f);
  D("neck_01",kopf.x*.42f-nach*.3f,dreh.x*.3f,-roll.x*.2f);D("head",kopf.x*.6f,dreh.x*.4f,-roll.x*.25f);
 }
 // Arme getrennt: Eine Hand mit Waffe schlägt weniger aus und hält die Waffe aufrecht, sonst kippt der Stab vors Gesicht.
 public void Arme(Skelett r,float links,float rechts){
  if(!Aktiv)return;var n=r.mass.nr;
  void Arm(string e,float v,float s,float g){float x=Sign(r.stelle[n["upperarm"+e]].x);
   r.DreheUm(n["clavicle"+e],Quaternion.Euler(0,0,x*Min(9,s*.16f)*g));r.DreheUm(n["upperarm"+e],Quaternion.Euler(v*g,0,x*s*g));
   r.DreheUm(n["lowerarm"+e],Quaternion.Euler(-(Abs(v)*.42f+s*.34f)*g,0,x*s*.08f*g));r.DreheUm(n["hand"+e],g<1?Quaternion.Euler(-v*.55f*g,0,-x*s*.85f*g):Quaternion.Euler(v*.28f,0,x*s*.22f));}
  Arm("_l",armVL.x,armSL.x,links);Arm("_r",armVR.x,armSR.x,rechts);
 }
}
}
