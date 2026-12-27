using UnityEngine;
using System.Collections.Generic;
using System.Text;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Nur lesend für die Schmiedewacht: derselbe Niederschlag, den auch die Spielerin spürt.
 internal float SchmiedRegen()=>draussen.regen;
}
// Werkroutinen: der Schmied hält bei Gefahr, Regen und Besuch an und löscht sein Werkstück im Kübel ab,
// Vesper trägt ein Bündel zwischen Ablage am Schrein und Kisten an den Rastpunkten und sortiert es dort.
public sealed partial class Schmiedewacht {
 const float KisteHoehe=.78f,KisteAbstand=.5f;
 public float RegenTest=-1;
 float verloren,kuehlTiefe,feuerGewicht;
 bool schHalt,dampfGemacht,hatKuebel,feuerAktiv;
 int kuehlungen,feuergaenge;
 Vector2 kuebel;Mesh kuebelNetz;GameObject kuebelObj;   // Das Netz trägt die Wasserlinie, auch wenn der neue Bottich gezeichnet wird
 // Vesper
 bool ratWerkGeprueft,ratWerkOk,ratWarHeim;
 float? ratBlick;
 float ratAnkunft=-99,ratHandW,sortStart;
 int ratModus,sortierungen;
 Vector3 ratHandP,buendelP;
 Hofstaat hofR;int rHandL,rOberL,rUnterL;
 Material kistenStoff;Mesh kistenNetz,buendelNetz;
 readonly List<GameObject> kisten=new List<GameObject>();
 readonly List<Vector2> kistenOrt=new List<Vector2>();
 readonly List<int> kistenStation=new List<int>();
 readonly List<Vector3> kistenSpot=new List<Vector3>();
 Vector3 ablageSpot;Vector2 ablage;bool ablageOk;
 Transform buendel;
 public bool SchmiedHaelt=>schHalt;
 public int Kuehlungen=>kuehlungen;
 public int RatSortierungen=>sortierungen;
 public bool RatTraegt=>ratModus==1;
 public bool RatSortiert=>ratModus==2;
 public bool RatWerkBereit=>ratWerkOk;
 public Transform BuendelFigur=>buendel;
 float Regen{get{
   if(RegenTest>=0)return RegenTest;
   return (wetter?.Target as Ablauf)?.SchmiedRegen()??0;
 }}
 bool WerkHalt=>f.k.gefahr>0||f.p.hp<=0||Regen>.35f||Vector2.Distance(f.p.ort,amboss)<1.25f;
 // Beim Hammern nie mitten im Schlag anhalten: erst wenn der Hammer oben ruht.
 bool Ruhepunkt{get{
   if(zustand!=3)return true;
   float k=Repeat(zeitImZustand,Hub)/Hub;
   return k<.03f||k>.76f;
 }}
 // Arbeitszeit des Schmieds: steht still, solange er wartet; Zeitsprünge zählen nicht als Wartezeit.
 float Arbeitszeit(float t,float dt,bool erst){
   bool halt=WerkHalt&&Ruhepunkt;
   if(halt&&!erst&&dt<=.4f)verloren+=dt;
   schHalt=halt;
   return Repeat(t-verloren,(float)Spieluhr.BildRunde);
 }
 static Mesh Quader(Vector3 h,Color32 col){
   var v=new List<Vector3>();var n=new List<Vector3>();var c=new List<Color32>();var ix=new List<int>();
   void Seite(Vector3 m,Vector3 u,Vector3 w,Vector3 nn){
     var a=m-u-w;var b=m+u-w;var d=m+u+w;var e=m-u+w;
     if(Vector3.Dot(Vector3.Cross(b-a,d-a),nn)<0){var s=b;b=e;e=s;}
     int i=v.Count;v.Add(a);v.Add(b);v.Add(d);v.Add(e);
     for(int k=0;k<4;k++){n.Add(nn);c.Add(col);}
     ix.Add(i);ix.Add(i+1);ix.Add(i+2);ix.Add(i);ix.Add(i+2);ix.Add(i+3);
   }
   var X=new Vector3(h.x,0,0);var Y=new Vector3(0,h.y,0);var Z=new Vector3(0,0,h.z);
   Seite(X,Y,Z,Vector3.right);Seite(-X,Y,Z,Vector3.left);
   Seite(Y,X,Z,Vector3.up);Seite(-Y,X,Z,Vector3.down);
   Seite(Z,X,Y,Vector3.forward);Seite(-Z,X,Y,Vector3.back);
   var netz=new Mesh{name="Werkstück"};
   netz.SetVertices(v);netz.SetNormals(n);netz.SetColors(c);
   netz.SetUVs(0,new List<Vector2>(new Vector2[v.Count]));
   netz.SetTriangles(ix,0);netz.RecalculateBounds();
   return netz;
 }
 // Kleiner Netzbauer für die Requisiten: Kanten und Hölzer mit leicht gestreuter Farbe statt einer glatten Fläche.
 sealed class Bau{
   readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
   readonly List<Color32> c=new List<Color32>();readonly List<int> ix=new List<int>();
   int zaehl;
   static Color32 Ton(Color32 b,int d)=>new Color32((byte)Clamp(b.r+d,0,255),(byte)Clamp(b.g+d,0,255),(byte)Clamp(b.b+d,0,255),255);
   void Flaeche(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Vector3 nn,Color32 col){
     if(Vector3.Dot(Vector3.Cross(b-a,d-a),nn)<0){var s=b;b=e;e=s;}
     int i=v.Count;v.Add(a);v.Add(b);v.Add(d);v.Add(e);
     for(int k=0;k<4;k++){n.Add(nn);c.Add(col);}
     ix.Add(i);ix.Add(i+1);ix.Add(i+2);ix.Add(i);ix.Add(i+2);ix.Add(i+3);
   }
   public void Box(Vector3 m,Vector3 h,Color32 col){
     col=Ton(col,(zaehl++*7)%13-6);
     var X=new Vector3(h.x,0,0);var Y=new Vector3(0,h.y,0);var Z=new Vector3(0,0,h.z);
     Flaeche(m+X-Y-Z,m+X+Y-Z,m+X+Y+Z,m+X-Y+Z,Vector3.right,Ton(col,-8));
     Flaeche(m-X-Y-Z,m-X+Y-Z,m-X+Y+Z,m-X-Y+Z,Vector3.left,Ton(col,-8));
     Flaeche(m+Y-X-Z,m+Y+X-Z,m+Y+X+Z,m+Y-X+Z,Vector3.up,Ton(col,10));
     Flaeche(m-Y-X-Z,m-Y+X-Z,m-Y+X+Z,m-Y-X+Z,Vector3.down,Ton(col,-20));
     Flaeche(m+Z-X-Y,m+Z+X-Y,m+Z+X+Y,m+Z-X+Y,Vector3.forward,col);
     Flaeche(m-Z-X-Y,m-Z+X-Y,m-Z+X+Y,m-Z-X+Y,Vector3.back,col);
   }
   // Gerades Fass-Stück mit Seiten; oben optional ein Deckel (Wasserfläche).
   public void Rund(Vector3 fuss,float rU,float rO,float hoehe,int seiten,Color32 col,Color32? deckel){
     for(int i=0;i<seiten;i++){
       float a0=i*2*PI/seiten,a1=(i+1)*2*PI/seiten,am=(a0+a1)*.5f;
       Vector3 P(float a,float r,float y)=>fuss+new Vector3(Cos(a)*r,y,Sin(a)*r);
       var nn=new Vector3(Cos(am),(rU-rO)/hoehe,Sin(am)).normalized;
       Flaeche(P(a0,rU,0),P(a1,rU,0),P(a1,rO,hoehe),P(a0,rO,hoehe),nn,Ton(col,(i*9)%17-8));
     }
     if(deckel.HasValue){
       var o=fuss+Vector3.up*hoehe;
       for(int i=0;i<seiten;i++){
         float a0=i*2*PI/seiten,a1=(i+1)*2*PI/seiten;
         Flaeche(o,o+new Vector3(Cos(a0)*rO,0,Sin(a0)*rO),o+new Vector3(Cos(a1)*rO,0,Sin(a1)*rO),o,Vector3.up,deckel.Value);
       }
     }
   }
   public Mesh Fertig(string name){
     var netz=new Mesh{name=name};
     netz.SetVertices(v);netz.SetNormals(n);netz.SetColors(c);
     netz.SetUVs(0,new List<Vector2>(new Vector2[v.Count]));
     netz.SetTriangles(ix,0);netz.RecalculateBounds();
     return netz;
   }
 }
 // Rustikale Kiste: Eckpfosten, senkrechte Bretter, Deckel und zwei Eisenbänder; Mitte = Mitte der Kistenhöhe.
 static Mesh KistenNetz(){
   var b=new Bau();float hh=KisteHoehe*.5f;
   var holz=new Color32(112,84,56,255);var dunkel=new Color32(84,62,40,255);var eisen=new Color32(52,52,56,255);
   foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})b.Box(new Vector3(sx*.185f,0,sz*.185f),new Vector3(.022f,hh,.022f),dunkel);
   for(int i=0;i<4;i++){
     float o=-.15f+i*.1f;
     b.Box(new Vector3(o,-.01f,.19f),new Vector3(.048f,hh-.04f,.012f),holz);
     b.Box(new Vector3(o,-.01f,-.19f),new Vector3(.048f,hh-.04f,.012f),holz);
     b.Box(new Vector3(.19f,-.01f,o),new Vector3(.012f,hh-.04f,.048f),holz);
     b.Box(new Vector3(-.19f,-.01f,o),new Vector3(.012f,hh-.04f,.048f),holz);
   }
   b.Box(new Vector3(0,hh-.02f,0),new Vector3(.21f,.02f,.21f),new Color32(128,98,66,255));
   b.Box(new Vector3(0,-hh+.025f,0),new Vector3(.2f,.025f,.2f),dunkel);
   foreach(float y in new[]{-hh*.55f,hh*.5f})b.Box(new Vector3(0,y,0),new Vector3(.208f,.022f,.208f),eisen);
   return b.Fertig("Sortierkiste");
 }
 // Verschnürtes Stoffbündel; Unterkante liegt auf dem Nullpunkt der Mitte minus .055.
 static Mesh BuendelNetz(){
   var b=new Bau();var tuch=new Color32(150,128,84,255);
   b.Box(new Vector3(0,.055f,0),new Vector3(.14f,.05f,.095f),tuch);
   b.Box(new Vector3(.01f,.1f,0),new Vector3(.115f,.025f,.075f),new Color32(168,146,98,255));
   foreach(float x in new[]{-.05f,.06f})b.Box(new Vector3(x,.06f,0),new Vector3(.011f,.058f,.1f),new Color32(74,54,36,255));
   return b.Fertig("Bündel");
 }
 // Verjüngter Daubeneimer mit zwei Eisenreifen und dunklem Wasser; Mitte = Mitte der Höhe.
 static Mesh KuebelNetz(){
   var b=new Bau();var holz=new Color32(98,72,48,255);var eisen=new Color32(54,54,58,255);
   b.Rund(new Vector3(0,-.2f,0),.16f,.2f,.4f,10,holz,new Color32(36,48,56,255));
   float R(float y)=>.16f+.04f*(y+.2f)/.4f;
   foreach(float y in new[]{-.14f,.1f})b.Rund(new Vector3(0,y,0),R(y)+.008f,R(y+.04f)+.008f,.04f,10,eisen,null);
   return b.Fertig("Löschkübel");
 }
 GameObject Stueck(string name,Mesh netz,Material stoff){
   var o=Daten.Gruppe(name,null);o.layer=28;
   o.AddComponent<MeshFilter>().sharedMesh=netz;
   var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterial=stoff;
   mr.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;mr.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
   mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
   return o;
 }
 Material WerkStoff(){
   if(kistenStoff)return kistenStoff;
   kistenStoff=new Material(Daten.Effekt("Kammer")){name="Schmiedewacht-Werk"};
   kistenStoff.SetVector("_Dye",new Vector4(1,1,1,1));kistenStoff.SetVector("_Param",new Vector4(.6f,.5f,0,0));
   return kistenStoff;
 }
 bool AmWeg(Vector2 p,float r){
   foreach(var q in pfad)if(Vector2.Distance(p,q)<r)return true;
   return false;
 }
 // Kübel links vor dem Schmied, wenn er am Amboss steht; das Abschrecken taucht dort ein.
 void KuebelBauen(){
   var f2=amboss-amb;if(f2.sqrMagnitude<.01f)return;f2.Normalize();
   float k=Fahrt.Winkel(f2);var re=new Vector2(-Cos(k),Sin(k));
   foreach(float seite in new[]{-1f,1f}){
     var p=amb+f2*.3f+re*(.65f*seite);
     if(!g.Frei(p,.25f,true)||Nah(p,.8f)||Vector2.Distance(p,heiz)<.8f)continue;
     kuebel=p;hatKuebel=true;
     kuebelNetz=KuebelNetz();
     kuebelObj=Stueck("Löschkübel",kuebelNetz,WerkStoff());
     kuebelObj.transform.position=g.Szene(p,.2f);
     // Der neue Kübel hat 2 cm Rand über dem Wasser: flacher eintauchen, sonst schneidet das Eisen die Dauben.
     Tauchhub=Dorfgeraet.Statt(kuebelObj,"loeschbottich",-.2f,k*Rad2Deg)?.150f:.195f;
     return;
   }
   notizen.Add("Kein Platz für den Löschkübel, kein Abschrecken");
 }
 public float Tauchhub=.195f;
 // Schmied: Hand zum Kübel beim Abschrecken. Rückgabe = Gewicht der linken Hand.
 float Abkuehlen(int z,float u,out Vector3 ziel){
   ziel=Vector3.zero;
   if(z!=5||!hatKuebel||!kuebelObj||!kuebelNetz){dampfGemacht=false;kuehlTiefe=0;return 0;}
   float d=dauer[5];
   // Eingetaucht wird von 1,4 bis 3,1 s. Der Weg hin und zurück darf die Zeit davor und danach nutzen.
   float w=SmoothStep(0,1,u/1.1f)*(1-SmoothStep(0,1,(u-(d-1.1f))/1.1f));
   kuehlTiefe=SmoothStep(0,1,(u-1.4f)/.4f)*(1-SmoothStep(0,1,(u-2.6f)/.5f));
   // Die Wasserlinie ist der gezeichnete Deckel, unabhängig von der Bodenhöhe.
   // Zuerst über die Öffnung führen, dann bis 80 mm (neuer Kübel 40 mm) unter die Wasserlinie.
   ziel=kuebelObj.transform.TransformPoint(Vector3.up*(kuebelNetz.bounds.max.y+.115f-Tauchhub*kuehlTiefe));
   return w;
 }
 // Schmied am Feuer: die linke Hand hält das Werkstück in die Glut und führt es mit dem Atem des Blasebalgs vor und zurück.
 // Gewicht = 0 außerhalb des Abschnitts «Am Feuer»; der Ein- und Ausstieg läuft über .7 s, damit kein Sprung entsteht.
 float Feuerarbeit(int z,float u,Vector3 fuss,float s,out Vector3 ziel){
   ziel=Vector3.zero;
   if(z!=0){feuerGewicht=0;feuerAktiv=false;return 0;}
   float d=dauer[0];
   float w=SmoothStep(0,1,u/.7f)*(1-SmoothStep(0,1,(u-(d-.7f))/.7f));
   if(w>.5f&&!feuerAktiv){feuerAktiv=true;feuergaenge++;}
   float zug=Sin(2*PI*u/1.7f);
   ziel=fuss+vorn*((.46f+.07f*zug)*s)+Vector3.up*((.94f-.03f*zug)*s)-rechts*(.16f*s);
   feuerGewicht=w;
   return w;
 }
 void Dampf(float t){
   kuehlungen++;
   var p=(hatKuebel?g.Szene(kuebel,.42f):new Vector3(amboss.x,ambossY+.2f,-amboss.y));
   funken.Neu("uebung",p,0x9aa3a8,.3f,.9f,p+Vector3.up*.7f+rechts*.1f);
   funken.Neu("uebung",p,0xaeb6bb,.22f,.7f,p+Vector3.up*.5f-rechts*.12f);
   var wasserpunkt=kuebelObj.transform.TransformPoint(Vector3.up*kuebelNetz.bounds.max.y);
   float fern=Vector2.Distance(f.p.ort,new Vector2(wasserpunkt.x,-wasserpunkt.z));
   float pan=Clamp(Vector3.Dot(cam.transform.right,(wasserpunkt-cam.transform.position).normalized)*.8f,-.8f,.8f);
   ton.Bruch("Abschrecken",Clamp01(.5f/(1+.09f*fern)),1f,pan);
 }
 // ------------------------------------------------------------ Vespers Werk
 void RatWerkAufbau(){
   ratWerkGeprueft=true;
   hofR=rat?.kopf?.hof;
   if(hofR==null||ratSk==null||rast.Count==0)return;
   var nr=ratSk.mass.nr;
   if(!nr.TryGetValue("hand_l",out rHandL)||!nr.TryGetValue("upperarm_l",out rOberL)||!nr.TryGetValue("lowerarm_l",out rUnterL)){
     notizen.Add("Vesper ohne linke Armknochen, kein Sortieren");return;
   }
   kistenNetz=KistenNetz();
   buendelNetz=BuendelNetz();
   var stoff=WerkStoff();
   var richtungen=new List<Vector2>();bool stapel=false;
   for(int i=0;i<rast.Count;i++){
     var aus=rast[i]-heim;if(aus.sqrMagnitude<.01f)continue;aus.Normalize();
     richtungen.Add(aus);
     var p=rast[i]+aus*KisteAbstand;
     if(!g.Frei(p,.25f,true)||Nah(p,.6f)||AmWeg(p,1f))continue;
     kistenOrt.Add(p);kistenStation.Add(i);
     var o=Stueck("Sortierkiste",kistenNetz,stoff);o.transform.position=g.Szene(p,KisteHoehe*.5f);
     if(!stapel&&kistenOrt.Count>=2&&(stapel=Kistenstapel(o,p,aus)))kistenSpot.Add(g.Szene(p-aus*.04f,Dorfgeraet.KistenHoehe+Dorfgeraet.KistenDeckel));
     else{bool fass=Fass(o,p,aus,i);kistenSpot.Add(g.Szene(p-aus*(fass?.04f:.07f),fass?Dorfgeraet.FassDeckel:KisteHoehe+.06f));}
     kisten.Add(o);
   }
   if(kisten.Count==0){notizen.Add("Keine freie Kistenstelle an Vespers Rastpunkten");return;}
   for(int k=0;k<8&&!ablageOk;k++){
     var dir=Fahrt.Richtung(k*PI/4+PI/8);var p=heim+dir*.8f;
     if(!g.Frei(p,.25f,true)||Nah(p,.6f)||AmWeg(p,1f)||Vector2.Distance(p,g.shrines[0].P)<1.2f)continue;
     bool frei=true;
     foreach(var a in richtungen)if(Vector2.Dot(dir,a)>.8f){frei=false;break;}
     foreach(var q in kistenOrt)if(Vector2.Distance(p,q)<.8f){frei=false;break;}
     if(!frei||!g.Direkt(heim,p-dir*.25f,.3f,true))continue;
     ablage=p;ablageOk=true;
     var o=Stueck("Ablagekiste",kistenNetz,stoff);o.transform.position=g.Szene(p,KisteHoehe*.5f);
     bool fass=Fass(o,p,dir,1);ablageSpot=g.Szene(p-dir*(fass?.04f:.07f),fass?Dorfgeraet.FassDeckel:KisteHoehe+.06f);
     kisten.Add(o);
   }
   if(!ablageOk){notizen.Add("Keine freie Ablage am Schrein, Vesper sortiert nicht");return;}
   buendel=Stueck("Bündel",buendelNetz,stoff).transform;
   buendelP=ablageSpot;buendel.position=buendelP;
   ratWerkOk=true;
 }
 // Vespers Ablagen als Fässer. Sie sind 8 cm breiter als die alten Kisten und rücken so weit von ihr ab, dass der Abstand bleibt.
 bool Fass(GameObject o,Vector2 p,Vector2 aus,int nr){
   if(!Dorfgeraet.Statt(o,nr%2==0?"fass":"fass_alt",0,nr*67f))return false;
   var q=p+aus*Dorfgeraet.FassAbstand;o.transform.GetChild(0).position=g.Szene(q);return true;
 }
 // Zwei große Kisten übereinander als Ablage, daneben eine kleine offene. Schauseite zu Vesper, Längsseite quer.
 // Die Kisten sind 83 cm breit; wo seitlich kein Platz ist, bleibt es beim Fass.
 bool Kistenstapel(GameObject o,Vector2 p,Vector2 aus){
   if(Dinge.aus)return false;
   var q=p+aus*.05f;var quer=new Vector2(-aus.y,aus.x);
   foreach(float s in new[]{-.3f,.3f})if(!g.Frei(q+quer*s,.2f,true)||AmWeg(q+quer*s,.8f)){Ablauf.Log($"Kistenstapel: kein Platz bei {q}");return false;}
   Ablauf.Log($"Kistenstapel: Platz bei {q}");
   float winkel=Quaternion.LookRotation(new Vector3(aus.x,0,-aus.y)).eulerAngles.y;
   if(!Dorfgeraet.Statt(o,"kiste_gross",0,winkel+182))return false;
   o.transform.GetChild(0).position=g.Szene(q);
   Dorfgeraet.Statt(o,"kiste_gross",0,winkel-5);o.transform.GetChild(1).position=g.Szene(q,Dorfgeraet.KistenHoehe);
   foreach(float s in new[]{.8f,-.8f}){
     var k=q+quer*s+aus*.06f;if(!g.Frei(k,.3f,true)||Nah(k,.6f)||AmWeg(k,.9f)||Vector2.Distance(k,heim)<1.6f)continue; // Platz für die Ablage am Schrein lassen
     bool eng=false;foreach(var r in rast)if(Vector2.Distance(k,r)<.6f||Vector2.Distance(k,r+(r-heim).normalized*KisteAbstand)<.8f&&Vector2.Distance(p,r)>KisteAbstand+.01f)eng=true;if(eng)continue;
     if(Dorfgeraet.Statt(o,"kiste_klein",0,winkel+s*24))o.transform.GetChild(2).position=g.Szene(k);
     break;
   }
   notizen.Add("Kistenstapel an Rastpunkt "+(kistenOrt.Count-1));return true;
 }
 Vector3 RLokal(Vector3 w)=>hofR.figur.InverseTransformPoint(w)-Vector3.up*ratSk.hoehe;
 // Nach Spiele() der Ratgeberin: die linke Hand trägt und sortiert das Bündel, die Laterne bleibt rechts.
 void RatArbeit(float t,float dt){
   if(ratSk==null||!ratBereit)return;
   if(!ratWerkGeprueft)RatWerkAufbau();
   if(!ratWerkOk)return;
   bool steht=ratV<=.05f;
   bool amHeim=Vector2.Distance(ratOrt,heim)<.04f;
   int station=-1;
   for(int i=0;i<kistenStation.Count;i++)if(Vector2.Distance(ratOrt,rast[kistenStation[i]])<.04f){station=i;break;}
   bool halt=Gespraech(f.geselle,t);
   if(steht&&amHeim&&!ratWarHeim)ratAnkunft=t;
   ratWarHeim=steht&&amHeim;
   int modus;
   if(!steht||ratZiel>=0||(!amHeim&&station<0))modus=1;
   else if(station>=0)modus=2;
   else if(!halt&&t-ratAnkunft<2.4f&&t-ratAnkunft>=0)modus=3;
   else modus=0;
   if(modus==2&&ratModus!=2){sortierungen++;sortStart=t;}
   ratModus=modus;
   ratBlick=modus==3?Fahrt.Winkel(ablage-ratOrt):(float?)null;
   var fuss=g.Szene(ratOrt);var U=Vector3.up;float s=ratSkala;
   var vo=new Vector3(Sin(ratKurs),0,-Cos(ratKurs));var re=new Vector3(-Cos(ratKurs),0,-Sin(ratKurs));
   Vector3 hand=ratHandP,buendelZiel;
   switch(modus){
     case 1:hand=fuss-re*(.2f*s)+U*(.95f*s)+vo*(.28f*s);buendelZiel=hand-U*.07f+vo*.03f;break;
     case 2:{var sp=kistenSpot[station];hand=sp+U*(.09f+.03f*Sin((t-sortStart)*5.3f))+re*(.09f*Sin((t-sortStart)*3.1f));buendelZiel=sp+re*(.04f*Sin((t-sortStart)*3.1f));break;}
     case 3:hand=ablageSpot+U*.1f;buendelZiel=ablageSpot;break;
     default:buendelZiel=ablageSpot;break;
   }
   ratHandW=Lerp(ratHandW,modus==0?0:1,1-Exp(-dt*6));
   ratHandP=ratHandW<.05f||dt>.4f?hand:Vector3.Lerp(ratHandP,hand,1-Exp(-dt*9));
   if(modus==0)ratHandP=hand;
   buendelP=dt>.4f?buendelZiel:Vector3.Lerp(buendelP,buendelZiel,1-Exp(-dt*(modus==1?20:10)));
   if(ratHandW>.02f){
     ratSk.Kette(rOberL,rUnterL,rHandL,RLokal(ratHandP),RLokal(ratHandP-re*.35f-U*.25f-vo*.35f),ratHandW);
     ratSk.Anwenden();
   }
   float gier=-ratKurs*Rad2Deg+(modus==2?12*Sin((t-sortStart)*3.1f):0);
   buendel.SetPositionAndRotation(buendelP,Quaternion.Euler(0,gier,0));
 }
 string WerkBefund{get{
   var sb=new StringBuilder();
   if(schmiedBereit)sb.Append("Werk Schmied: ").Append(schHalt?"wartet":"arbeitet").Append(", Feuerarbeit ").Append(feuergaenge).Append("x, Abschrecken ").Append(kuehlungen).Append("x, Kübel ").Append(hatKuebel?"da":"fehlt").Append(", Wartezeit ").Append(verloren.ToString("F1")).Append(" s\n");
   sb.Append("Werk Vesper: ").Append(ratWerkOk?"Modus "+ratModus+", sortiert "+sortierungen+"x, "+kistenStation.Count+" Kisten":"aus").Append('\n');
   return sb.ToString();
 }}
 void WerkAufraeumen(){
   foreach(var o in kisten)if(o)Daten.Entferne(o);
   kisten.Clear();
   if(buendel)Daten.Entferne(buendel.gameObject);
   if(kuebelObj)Daten.Entferne(kuebelObj);
   Daten.Entferne(kistenNetz);Daten.Entferne(buendelNetz);Daten.Entferne(kuebelNetz);Daten.Entferne(kistenStoff);
   ratWerkOk=false;
 }
}
}
