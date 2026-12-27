using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
namespace Aschflut {
// Beidhändige Hammerbewegungen des Glockenhüters (O70). Handarbeit, entworfen mit tools/mann/hammer.py.
// Die Hüfte führt, der Rumpf folgt, der Hammer kommt zuletzt. Beide Hände liegen wirklich am Stiel.
//   u = 0 Beginn, 1 = Treffer (p.frei), 2 = Ende (p.ausklang). Die Zeiten gibt der Kampf vor, nicht diese Datei.
//   Stützstellen: u | Becken xyz | Becken Gier, Nick | Rumpf Gier, Nick, Roll | Fuß links x z Gier Hub | Fuß rechts ebenso
//                 | rechte Hand am Stiel xyz | Stielrichtung zum Kopf xyz | Schlagseite xyz.  Meter und Grad, +z vorn.
public sealed partial class Hammerkampf {
 public const float Zweithand=.098f;          // Hammer; am Stab greift die Linke 35 cm vor, am Speer 45 cm vor der Rechten
 enum Waffe {Hammer,Stab,Speer}
 static Waffe Was(string art)=>art switch{"speerstoss1" or "speerstoss2" or "speerwurf" or "tierzeichen"=>Waffe.Speer,"schoepfen1" or "schoepfen2" or "schoepfen3" or "unterstroemung" or "strudel" or "sturzwelle" or "wassermantel" or "springflut"=>Waffe.Stab,_=>Waffe.Hammer};
 public const float SpeerVersatz=.33f;            // das Speermodell sitzt so weit über Ort (entlang der Stange), dann liegen beide Hände unter den Widerhaken
 public bool Fliegt=>art=="speerwurf"&&u>1;   // der Speer hat die Hand verlassen; von u 1,6 bis 1,9 schließt sie sich wieder um ihn
 public float gewicht;                       // 0 = Grundbewegung, 1 = ganz im Kampfgriff
 public bool beidhaendig=>gewicht>0&&(Was(art)!=Waffe.Hammer||Neben(art)==null); // die Linke soll an den Stiel: Was sie sonst hält, muss vorher weg
 public int Platz=>Was(art)==Waffe.Hammer?2:0;  // Nummer der geführten Waffe in Insignien (Stab 0, Hammer 2)
 public float beine=1;                       // 0 = Beine und Becken bleiben bei der Grundbewegung (Schlag im Lauf oder Sprung)
 public string art="schlag1";public float u;
 public V Ort{get;private set;}public Q Lage{get;private set;}=Q.identity; // Hammer im Figurenraum: +y zum Kopf, +x Schlagseite
 public float Fehlt{get;private set;}          // wie weit eine Hand den Griff verfehlt, in Metern
 public Action vorBild;                      // Waffe an Ort und Lage setzen
 public V GlockeOrt{get;private set;}public Q GlockeLage{get;private set;}=Q.identity; // Glocke in der linken Hand, +y zur Mündung
 // Ablage am Rücken, Maße aus dem Halter der Klassenmodelle (spine_03): Hammerkopf hinter der rechten Schulter, Glocke quer am Gurt.
 public static readonly V HammerAblage=new V(-.075f,.06f,-.15f),GlockeAblage=new V(-.085f,-.098f,-.1778f);
 public static readonly V Krempe=new V(.5736f,.8192f,0)*-.10f; // wer einen breiten Hut trägt, hängt den Hammer am Stiel 10 cm tiefer
 public static readonly Q HammerRuht=Q.LookRotation(V.Cross(new V(.8192f,-.5736f,0),new V(.5736f,.8192f,0)),new V(.5736f,.8192f,0)),GlockeRuht=Q.LookRotation(V.Cross(V.up,V.right),V.right);
 public static void Ruecken(Skelett s,V ort,Q lage,out V o,out Q q){int j=s.mass.nr["spine_03"];var b=s.drehung[j]*Q.Inverse(Daten.Q(s.mass.refPose,j*7+3));o=s.stelle[j]+V.up*s.hoehe+b*ort;q=b*lage;}
 public static float U(float t,float frei,float ende)=>t<frei?Clamp01(t/Max(.001f,frei)):1+Clamp01((t-frei)/Max(.001f,ende-frei));
 // Monoton, damit zwischen den Stützstellen nichts überschwingt.
 static void Kurve(float[] k,float u,float[] r){
  int B=r.Length+1;int n=k.Length/B;u=Clamp(u,k[0],k[(n-1)*B]);int i=0;while(i<n-2&&u>=k[(i+1)*B])i++;
  float X(int a)=>k[a*B];float h=X(i+1)-X(i),t=(u-X(i))/h;
  float Steig(int a,int c){if(a<=0||a>=n-1)return 0;float h0=X(a)-X(a-1),h1=X(a+1)-X(a),d0=(k[a*B+c]-k[(a-1)*B+c])/h0,d1=(k[(a+1)*B+c]-k[a*B+c])/h1;if(d0*d1<=0)return 0;float w1=2*h1+h0,w2=h1+2*h0;return (w1+w2)/(w1/d0+w2/d1);}
  for(int c=1;c<B;c++)r[c-1]=(1+2*t)*(1-t)*(1-t)*k[i*B+c]+t*(1-t)*(1-t)*h*Steig(i,c)+t*t*(3-2*t)*k[(i+1)*B+c]+t*t*(t-1)*h*Steig(i+1,c);
 }
 readonly float[] c=new float[25],be=new float[25],ru=new float[25],nb=new float[8];
 V[] altP;Q[] altQ;Skelett r;int becken,s1,s2,s3,hals,kopf;readonly int[][] arm=new int[2][],bein=new int[2][],finger=new int[2][],daumen=new int[2][];
 void Binde(Skelett s){
  if(r==s)return;r=s;int N(string n)=>s.mass.nr[n];altP=new V[s.stelle.Length];altQ=new Q[altP.Length];becken=s.becken;s1=N("spine_01");s2=N("spine_02");s3=N("spine_03");hals=N("neck_01");kopf=s.kopf;
  for(int h=0;h<2;h++){string e=h==0?"_l":"_r";arm[h]=new[]{N("clavicle"+e),N("upperarm"+e),N("lowerarm"+e),N("hand"+e)};bein[h]=new[]{N("thigh"+e),N("calf"+e),N("foot"+e),N("ball"+e)};
   var f=new int[12];int k=0;foreach(var n in new[]{"index","middle","ring","pinky"})for(int g=1;g<4;g++)f[k++]=N(n+"_0"+g+e);finger[h]=f;daumen[h]=new[]{N("thumb_01"+e),N("thumb_02"+e),N("thumb_03"+e)};}
 }
 static float Winkel2(float a,float b)=>Atan2(a,b)*Rad2Deg;
 void Glieder(int a,int b,int e,V ziel,V pol){
  V A=r.stelle[a],D=ziel-A;float l1=(r.stelle[b]-A).magnitude,l2=(r.stelle[e]-r.stelle[b]).magnitude,l=Min(D.magnitude,(l1+l2)*.9985f);D.Normalize();var z=A+D*l;
  float x=(l1*l1-l2*l2+l*l)/(2*l),h=Sqrt(Max(0,l1*l1-x*x));var q=V.ProjectOnPlane(pol-A,D).normalized;
  r.DreheUm(a,Q.FromToRotation(r.stelle[b]-A,D*x+q*h));r.DreheUm(b,Q.FromToRotation(r.stelle[e]-r.stelle[b],z-r.stelle[b]));
 }
 // Griff um einen Stiel von 2,05 cm Halbmesser, gerechnet mit tools/mann/griffsuche.py: jedes Glied liegt mit der Haut an.
 static readonly float[] Beugung={55.4f,53.1f,24.7f,65.3f,54.1f,24.4f,61.3f,50.6f,19.2f,47.8f,46.2f,18.2f};
 V Hand(int s,V griff,V a,V pol,float duenn=0,float leer=0,float zeig=0){ // duenn 1 = Glockengriff, 1,58 cm Halbmesser; leer 1 = Hand hält nichts; zeig 1 = Zeigefinger gestreckt
  int o=arm[s][1],e=arm[s][2],h=arm[s][3];var f=finger[s];var lang=(griff-r.stelle[o]).normalized;V l=lang,innen=a;
  for(int i=0;i<4;i++){l=(V.ProjectOnPlane(lang,a)+a*.22f).normalized;innen=(V.Cross(a,l)*(s==0?1:-1)).normalized;Glieder(o,e,h,griff-l*.0716f*mass-innen*(.039f-.0045f*duenn)*mass,r.stelle[o]+pol);lang=(r.stelle[h]-r.stelle[e]).normalized;}
  var rest=griff-l*.0716f*mass-innen*(.039f-.0045f*duenn)*mass-r.stelle[h];Fehlt=Max(Fehlt,rest.magnitude);
  V L=r.stelle[f[3]]-r.stelle[h],K=r.stelle[f[0]]-r.stelle[f[9]];
  // Die Drehung um die Längsachse nimmt vor allem der Unterarm auf, sonst schnürt sich das Handgelenk ein.
  var D=Q.LookRotation(l,a)*Q.Inverse(Q.LookRotation(L,K));var af=(r.stelle[h]-r.stelle[e]).normalized;float dr=DeltaAngle(0,2*Atan2(V.Dot(new V(D.x,D.y,D.z),af),D.w)*Rad2Deg);r.DreheUm(e,Q.AngleAxis(dr*.7f,af));
  L=r.stelle[f[3]]-r.stelle[h];K=r.stelle[f[0]]-r.stelle[f[9]];r.DreheUm(h,Q.LookRotation(l,a)*Q.Inverse(Q.LookRotation(L,K)));
  L=(r.stelle[f[3]]-r.stelle[h]).normalized;var ach=(r.stelle[f[0]]-r.stelle[f[9]]).normalized;if(V.Dot(V.Cross(ach,L),innen)<0)ach=-ach;
  // Winkel absolut, gleich welche Haltung die Finger vorher hatten; das Endglied hat kein Kind und nimmt die Längsachse des Mittelglieds.
  for(int i=0;i<12;i+=3){
   var ende=Q.Inverse(r.drehung[f[i+1]])*(r.stelle[f[i+2]]-r.stelle[f[i+1]]).normalized;float g=0;
   for(int j=0;j<3;j++){int n=f[i+j];g+=Beugung[i+j]*(1+.12f*duenn)*(1-.6f*leer)*(i==0?1-.85f*zeig:1);r.DreheUm(n,Q.FromToRotation(j<2?r.stelle[f[i+j+1]]-r.stelle[n]:r.drehung[n]*ende,Q.AngleAxis(g,ach)*L));}
  }
  // Der Daumen legt sich von der anderen Seite über den Stiel.
  Q Greif(V von,V nach)=>Q.Slerp(Q.identity,Q.FromToRotation(von,nach),1-leer);
  var dm=daumen[s];r.DreheUm(dm[0],Greif(r.stelle[dm[1]]-r.stelle[dm[0]],innen*.206f+l*.669f+a*.476f));r.DreheUm(dm[1],Greif(r.stelle[dm[2]]-r.stelle[dm[1]],innen*-.229f+l*.449f+a*.677f));
  r.DreheUm(dm[2],Greif(l,l*.728f-innen*.648f));return rest;
 }
 // Anstrengung: Beim Ausholen Lippen zu und Augen schmal, im Treffer Atemstoß. Der Blick hält das Ziel, auch wenn der Kopf mitgeht.
 public float Ziel=2.2f,Zielhoehe=1.25f; // Entfernung vor den Füßen und Höhe in Metern
 void Gesicht(Skelett s,float w){
  var l=s.leben;if(l==null)return;bool ruhig=art is "glockeholen" or "verstauen",still=art is "tierzeichen" or "wassermantel";float kraft=art=="handglocke"?.55f:ruhig||still?.25f:art is "hammerfall" or "schlag3" or "schoepfen3" or "sturzwelle" or "springflut" or "speerwurf"?1:.85f;
  float an=SmoothStep(0,1,u/.45f)*(1-SmoothStep(0,1,(u-1.15f)/.7f)),stoss=ruhig||still?0:SmoothStep(0,1,(u-.80f)/.18f)*(1-SmoothStep(0,1,(u-1.05f)/.45f));
  l.Muehe=kraft*an*w;l.Stoss=kraft*stoss*w;
  float tief=art=="hammerfall"?SmoothStep(0,1,(u-.6f)/.4f)*(1-SmoothStep(0,1,(u-1.4f)/.5f)):0;
  var hin=new V(0,Lerp(Zielhoehe,.05f,tief)*mass-s.hoehe,Lerp(Ziel,1.15f,tief)*mass)-s.stelle[kopf];var e=Q.Inverse(s.drehung[kopf]*Q.Inverse(Daten.Q(s.mass.refPose,kopf*7+3)))*hin;
  l.ZielX=Clamp(Atan2(e.x,e.z)*Rad2Deg,-24,24);l.ZielY=Clamp(Atan2(e.y,new Vector2(e.x,e.z).magnitude)*Rad2Deg,-15,13);l.Zielblick=ruhig?0:w;
 }
 void Zurueck(Skelett s,int j)=>s.DreheUm(j,Q.Slerp(Q.identity,altQ[j]*Q.Inverse(s.drehung[j]),1-beine));
 V fertigR,fertigL;Q fertigF;
 float mass=1; // Körpergröße gegen das Entwurfsskelett (Becken .97 m)
 // Nach allen anderen Schichten, vor dem Setzen der Gelenke.
 public void Nach(Skelett s){
  if(gewicht<=.001f){if(s.leben!=null)s.leben.Muehe=s.leben.Stoss=s.leben.Zielblick=0;vorBild?.Invoke();return;}Binde(s);
  // Manche Trachten setzen die Gelenke zweimal je Bild. Auf der fertigen Haltung nicht noch einmal rechnen.
  if(s.stelle[arm[1][3]]==fertigR&&s.stelle[arm[0][3]]==fertigL&&s.drehung[finger[1][5]]==fertigF)return;
  Array.Copy(s.stelle,altP,altP.Length);Array.Copy(s.drehung,altQ,altQ.Length);
  float w=SmoothStep(0,1,gewicht);var was=Was(art);var k=was==Waffe.Hammer?Tafel(art):Stangen(art);float vor=Sin(PI*Min(u,2)/2);Kurve(k,u,c);Kurve(k,u+.10f*vor,be);Kurve(k,u+.05f*vor,ru);Waffenstand(s,was);
  float lb=(s.stelle[bein[1][1]]-s.stelle[bein[1][0]]).magnitude+(s.stelle[bein[1][2]]-s.stelle[bein[1][1]]).magnitude;mass=lb/Beinlaenge;
  var ziel=new V(be[0],BeckenHoch+be[1],be[2])*mass-V.up*s.hoehe;var ab=(ziel-s.stelle[becken])*beine;for(int i=0;i<s.stelle.Length;i++)s.stelle[i]+=ab;
  V quer=s.stelle[bein[1][0]]-s.stelle[bein[0][0]];s.DreheUm(becken,Q.AngleAxis(-Winkel2(-quer.z,quer.x),V.up));quer=s.stelle[bein[1][0]]-s.stelle[bein[0][0]];s.DreheUm(becken,Q.AngleAxis(-Winkel2(quer.y,quer.x),V.forward));
  s.DreheUm(becken,Q.Euler(be[4]*.5f,be[3],0));if(beine<1)Zurueck(s,becken);
  s.DreheUm(s1,Q.FromToRotation(s.stelle[hals]-s.stelle[becken],Q.Euler(be[4]*.5f,0,0)*new V(0,1,.03f)));
  quer=s.stelle[arm[1][1]]-s.stelle[arm[0][1]];s.DreheUm(s2,Q.AngleAxis(DeltaAngle(Winkel2(-quer.z,quer.x),be[3]),V.up));
  s.DreheUm(s1,Q.Euler(ru[6]*.3f,ru[5]*.3f,ru[7]*.3f));s.DreheUm(s2,Q.Euler(ru[6]*.35f,ru[5]*.35f,ru[7]*.35f));s.DreheUm(s3,Q.Euler(ru[6]*.35f,ru[5]*.35f,ru[7]*.35f));
  // Der Blick bleibt beim Ziel, auch wenn sich die Schultern wegdrehen.
  s.DreheUm(hals,Q.Euler(-(ru[6]+be[4]*.5f)*.40f,-(be[3]+ru[5])*.45f,0));s.DreheUm(kopf,Q.Euler(-(ru[6]+be[4]*.5f)*.32f,-(be[3]+ru[5])*.40f,0));
  // Hub über null hebt den ganzen Fuß, unter null nur die Ferse: Der Ballen bleibt am Boden stehen.
  for(int h=0;h<2;h++){var b=bein[h];int o=h==0?8:12;float gier=c[o+2],hub=Max(0,c[o+3]),fe=Min(Max(0,-c[o+3]),.056f);var Y=Q.Euler(0,gier,0);float vorn=.115f-Sqrt(.115f*.115f-fe*fe-.136f*fe);
   var knie=Q.Euler(0,gier*.9f,0)*new V(0,-.25f,1);if(beine<1)knie=V.Lerp((altP[b[1]]-(altP[b[0]]+altP[b[2]])*.5f).normalized,knie,beine);
   Glieder(b[0],b[1],b[2],V.Lerp(altP[b[2]],(new V(c[o],.095f+hub+fe,c[o+1])+Y*new V(0,0,vorn))*mass-V.up*s.hoehe,beine),s.stelle[b[0]]+knie);
   s.DreheUm(b[2],Q.FromToRotation(s.stelle[b[3]]-s.stelle[b[2]],Y*new V(0,-.068f-.25f*hub-fe,.115f-vorn)));
   if(fe>0)s.DreheUm(b[3],Q.FromToRotation(Y*new V(0,-.068f-fe,.115f-vorn),Y*new V(0,-.068f,.115f)));
   if(beine<1){Zurueck(s,b[2]);Zurueck(s,b[3]);}}
  var H=new V(c[16],c[17],c[18])*mass-V.up*s.hoehe;var a=new V(c[19],c[20],c[21]).normalized;var seite=V.ProjectOnPlane(new V(c[22],c[23],c[24]),a).normalized;
  // Nebenbahn: Die Rechte gleitet am Stiel, die Linke löst sich vom Hammer und führt die Glocke.
  var neben=was==Waffe.Hammer?Neben(art):StangenNeben(art);float zweit=was==Waffe.Hammer?Zweithand:was==Waffe.Stab?-.35f:-.45f,duenn=was==Waffe.Hammer?0:was==Waffe.Stab?.55f:1;if(neben!=null)Kurve(neben,u,nb);else{Array.Clear(nb,0,8);nb[1]=1;nb[6]=1;}
  var R=H+a*nb[0]*mass;var L=V.Lerp(new V(nb[2],nb[3],nb[4])*mass-V.up*s.hoehe,H-a*zweit*mass,nb[1]);var la=V.Lerp(new V(nb[5],nb[6],nb[7]).normalized,a,nb[1]).normalized;float hinten=Clamp01((.12f-L.z/mass)/.2f);
  for(int h=1;h>=0;h--){int sb=arm[h][0];var x=h==1?R:L;var hin=x-s.stelle[sb];var ist=s.stelle[arm[h][1]]-s.stelle[sb];s.DreheUm(sb,Q.AngleAxis(Min(16,.28f*V.Angle(ist,hin)),V.Cross(ist,hin)));}
  var D=Q.Euler(ru[6]*.6f,be[3]+ru[5],0);
  float ueber=art=="verstauen"?Clamp01((u-.32f)/.25f):0; // über der Schulter zeigt der Ellbogen nach oben vorn
  Fehlt=0;
  // Reicht der rechte Arm nicht, bleibt der Stiel in der Hand und rückt um den Rest nach. Die Linke geht mit.
  var rest=Hand(1,R,a,D*V.Lerp(new V(.30f,-.32f,-.12f),new V(.34f,.16f,.30f),ueber),duenn,art=="speerwurf"?SmoothStep(0,1,(u-.96f)/.12f)*(1-SmoothStep(0,1,(u-1.6f)/.3f)):0);H-=rest;L-=rest*nb[1];Hand(0,L,la,D*V.Lerp(new V(-.30f,-.32f,-.12f),new V(-.35f,-.30f,-.50f),hinten),Max(1-nb[1],duenn),art is "verstauen" or "springflut" or "speerwurf" or "tierzeichen"?1-nb[1]:0,art=="tierzeichen"?SmoothStep(0,1,(u-.5f)/.4f)*(1-nb[1]):0);
  GlockeOrt=L+V.up*s.hoehe;GlockeLage=Q.FromToRotation(V.up,la);
  Ort=H+V.up*s.hoehe;Lage=Q.LookRotation(V.Cross(seite,a),a);
  Gesicht(s,w);
  if(w<1)for(int i=0;i<altP.Length;i++){s.stelle[i]=V.LerpUnclamped(altP[i],s.stelle[i],w);s.drehung[i]=Q.SlerpUnclamped(altQ[i],s.drehung[i],w);}
  vorBild?.Invoke();
  fertigR=s.stelle[arm[1][3]];fertigL=s.stelle[arm[0][3]];fertigF=s.drehung[finger[1][5]];
 }
}
}
