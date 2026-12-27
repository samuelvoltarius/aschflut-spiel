using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 [System.NonSerialized] public readonly float[] ReitKontaktAbstand=new float[4], ReitHufHoehe=new float[4];
 [System.NonSerialized] public float ReitSitzAbstand;
 [System.NonSerialized] public readonly float[] ReitSohlenHoehe=new float[4];
 [System.NonSerialized] public readonly bool[] ReitSohlenStuetze=new bool[4];
 [System.NonSerialized] public float ReitRumpfNeigung;
 float reitSohlenZeit; readonly Vector3[] reitHandLokal=new Vector3[2]; readonly bool[] reitHandDa=new bool[2];
 Jagdtier reitBild,reitBild2; Wache reitFigur,reitFigur2; int reitBildArt=-1; Quaternion reitRumpfBasis=Quaternion.identity; bool reitBasisDa; Transform reitSattel; Material reitLeder; LineRenderer[] reitZuegel; Buegelpaar reitBuegel,reitBuegel2; readonly Vector3[] reitZug=new Vector3[13];
 // Abstand des gezeigten Fußes vom Steigbügel und der gezeigten Hand vom Zügel, für alle Gestalten gleich gemessen.
 [System.NonSerialized] public readonly float[] ReitBuegelAbstand=new float[2];readonly Vector3[] reitBallen=new Vector3[2];
 // Der Steigbügelriemen ist auf die Beine der Figur verschnallt: kurze Beine, kurzer Riemen. Ergebnis ist der Ort des Fußgelenks.
 Vector3 ReitBuegelOrt(Vector3 seit,Vector3 vor){
   float k=(held.form?.Bein??1)*held.ort.localScale.y/groesse,kurz=Max(0,1-k);
   return reitSattel.position+seit*((reitBild.Zahmheit==Zahm.Reitlaeufer?.43f:.37f)-.05f*kurz)+Vector3.down*(.68f*k-.12f*kurz)-vor*.02f;
 }
 Vector4 ReitUmwelt(Vector2 q){
   var b=Bodenkontakt(fahrt.g.Szene(q)); // snow, wet, pooled water, ice
   float hitze=0;var fires=welt?.satz.fires;
   if(fires!=null){var p=fahrt.g.Szene(q);foreach(var fire in fires){
     if(!FeuerWirksam(fire))continue;
     float d=Vector3.Distance(p,fire.Ort);hitze=Max(hitze,Clamp01(fire.size*2.2f/(1+d*d*.28f)));
   }}
   return new Vector4(Max(b.y,b.z),b.x,b.w,hitze);
 }
 Vector2 ReitLuftAm(Vector2 q){float offen=auflage!=null?auflage.Offen(fahrt.g.Szene(q,2),.2f):1;return new Vector2(draussen.wind,draussen.regen*offen);}
 void ReitEnde(){
   reitBild?.Dispose();reitBild2?.Dispose();reitBild=null;reitBild2=null;reitFigur=null;reitFigur2=null;reitSattel=null;reitBildArt=-1;reitBasisDa=false;reitHubDa=false;
   if(reitLeder)Daten.Entferne(reitLeder);reitLeder=null;reitZuegel=null;reitBuegel=null;reitBuegel2=null;
 }
 void ReitBild(float dt,bool direkt){
   var f=fahrt;if(!f.g.Bruch||f.probe)return;
   f.ReitOrtSichern();
   if(!f.k.reittierBekannt)return;
   if(reitBild!=null&&(reitBildArt!=f.k.reittierArt||reitBild2==null&&f.k.reittierZweiBekannt))ReitEnde();
   if(reitBild==null){
     reitBildArt=f.k.reittierArt;
     reitFigur=new Wache{k=reitBildArt==0?11:0,hp=1,max=1,hoch=reitBildArt==0?2.8f:2.55f,tempo=4,name=reitBildArt==0?"Aschhirsch":"Glutläufer"};
     reitBild=new Jagdtier(reitFigur,reitBildArt==0?Zahm.Reithirsch:Zahm.Reitlaeufer){boden=new Bodenraster(f.g).Hoehe,Bodensohle=true};reitBild.Schatten(spiegel);
     if(f.k.reittierZweiBekannt){
       reitFigur2=new Wache{k=reitBildArt==0?0:11,hp=1,max=1,hoch=reitBildArt==0?2.55f:2.8f,tempo=4,name=reitBildArt==0?"Glutläufer":"Aschhirsch"};
       reitBild2=new Jagdtier(reitFigur2,reitBildArt==0?Zahm.Reitlaeufer:Zahm.Reithirsch){boden=new Bodenraster(f.g).Hoehe,Bodensohle=true};reitBild2.Schatten(spiegel);
     }
     // Sattel, Decke, Gurt und Zaumzeug gehören zum Netz des Tieres; hier nur Sitzpunkt, Bügel und Zügel.
     reitSattel=Daten.Gruppe("Sattel · Sitz",reitBild.ort).transform;
     reitLeder=new Material(Daten.Effekt("Kammer")){name="Zügel"};
     reitLeder.SetVector("_Dye",new Vector4(.11f,.055f,.030f,1));reitLeder.SetVector("_Param",new Vector4(0,.7f,0,0));
     if(reitBild.Zahmheit!=Zahm.Nein)reitBuegel=new Buegelpaar(reitBild);
     if(reitBild2!=null&&reitBild2.Zahmheit!=Zahm.Nein)reitBuegel2=new Buegelpaar(reitBild2);
     reitZuegel=new LineRenderer[3];
     for(int i=0;i<3;i++){
       var o=Daten.Gruppe("Zügel "+i,reitBild.ort);o.layer=28;
       var l=reitZuegel[i]=o.AddComponent<LineRenderer>();l.positionCount=reitZug.Length;l.startWidth=l.endWidth=.016f;l.numCornerVertices=3;l.sharedMaterial=reitLeder;l.useWorldSpace=true;
     }
   }
   if(cam)Jagdtier.Auge=cam.transform.position;
   reitFigur.ort=f.k.reittierOrt;reitFigur.winkel=f.k.reittierWinkel;
   var tempo=f.Reitet?f.ReitTempo:f.ReitFreiTempo1;
   reitFigur.bewegt=tempo.sqrMagnitude>.02f;reitFigur.tempo=tempo.magnitude;reitFigur.spur=f.ReitPhase;
   reitBild.ort.SetPositionAndRotation(f.g.Szene(f.k.reittierOrt),Quaternion.Euler(0,-f.k.reittierWinkel*Rad2Deg,0));
   reitBild.Tick(f.k.Bild,dt,direkt);reitSattel.position=reitBild.SitzOrt;
   if(!reitBasisDa){reitRumpfBasis=reitBild.Rumpf.localRotation;reitBasisDa=true;}
   if(reitBild2!=null){
     reitFigur2.ort=f.k.reittierOrt2;reitFigur2.winkel=f.k.reittierWinkel2;reitFigur2.bewegt=f.ReitFreiTempo2.sqrMagnitude>.02f;reitFigur2.tempo=f.ReitFreiTempo2.magnitude;
     reitBild2.ort.SetPositionAndRotation(f.g.Szene(f.k.reittierOrt2),Quaternion.Euler(0,-f.k.reittierWinkel2*Rad2Deg,0));
     reitBild2.Tick(f.k.Bild,dt,direkt);
     if(reitBuegel2!=null)for(int i=0;i<2;i++)reitBuegel2.Setze(i,reitBuegel2.Haengt(i,.42f),-reitBild2.ort.forward,1);
   }
 }
 bool ReitPose(float dt,bool marke){
   if(reitSattel==null)return false;
   var f=fahrt;var r=held.rig;
   held.ort.SetPositionAndRotation(f.g.Szene(f.k.reittierOrt,-Auftritt.Grund*groesse),Quaternion.Euler(0,180-f.p.winkel*Rad2Deg,0));
   r.laufAnteil=0;r.schwimmAnteil=0;held.stil=f.s.stil;
   VorDemSchritt();
   // Sitz und Griffe gehören in die Pose, bevor Strümpfe, Bahnen und Bänder rechnen.
   held.nachhaltung=()=>ReitSitz(dt,marke);if(held.gewebe!=null){held.gewebe.mitte=1;held.gewebe.tierZahl=reitBild.Leib(held.gewebe.tier);}
   // Im Sattel gehört die Waffe an den Rückengurt, beide Hände führen die Zügel.
   held.zeichen.arbeitVerwahrt=SmoothStep(0,1,InverseLerp(.01f,.16f,f.ReitBlend));
   try{held.Pose("ruhe",f.k.Bild,dt,true,.2f,0);}finally{held.nachhaltung=null;if(held.gewebe!=null){held.gewebe.mitte=0;held.gewebe.tierZahl=0;}}
   return true;
 }
 void ReitSitz(float dt,bool marke){
   var f=fahrt;var r=held.rig;
   // Seat follows the animal's animated trunk, rather than a fixed height above terrain.
   float t=f.ReitBlend;
   float rise=SmoothStep(0,1,InverseLerp(.16f,.69f,t));
   float across=SmoothStep(0,1,InverseLerp(.43f,.84f,t));
   float sit=SmoothStep(0,1,InverseLerp(.78f,1,t));
   float blend=SmoothStep(0,1,t);
   if(held.form!=null){held.form.sitz=rise;held.form.werk=sit;}
   Vector3 einstieg=new Vector3(f.ReitEinstieg.x,0,-f.ReitEinstieg.y);
   Vector3 zuSitz=reitSattel.position-r.Welt("pelvis");
   held.ort.position+=new Vector3(zuSitz.x*across,zuSitz.y*rise,zuSitz.z*across)+einstieg*(1-across)+Vector3.up*(.18f*Sin(PI*rise));
   // Bend towards the neck while loading the stirrup, then straighten on settling.
   float lehne=SmoothStep(0,1,InverseLerp(0,.18f,t))*(1-sit);
   if(r.mass.nr.TryGetValue("spine_01",out int ruecken))r.DreheUm(ruecken,Quaternion.Euler(24*lehne,0,0));
   // Follow trunk pitch/roll at the pelvis, with a smaller counter-motion above.
   var lokal=Quaternion.Inverse(reitRumpfBasis)*reitBild.Rumpf.localRotation;
   float pitch=Clamp(DeltaAngle(0,lokal.eulerAngles.x),-12,12)*sit;
   float roll=Clamp(DeltaAngle(0,lokal.eulerAngles.z),-10,10)*sit;
   // Die Hüfte federt im Trab mit: Sie hebt sich leicht und kippt nach vorn, der Rücken gleicht aus.
   float hub=reitSattel.position.y-reitBild.ort.position.y;if(!reitHubDa||marke){reitHubMittel=hub;reitHubDa=true;}else reitHubMittel=Lerp(reitHubMittel,hub,1-Exp(-Max(0,dt)*2.5f));
   float trab=sit*SmoothStep(0,1,InverseLerp(1.2f,3.5f,f.ReitTempo.magnitude)),feder=Clamp((hub-reitHubMittel)*35,-1,1)*trab;
   held.ort.position+=Vector3.up*(.012f*(feder+trab));pitch+=3*trab+4*feder;
   r.DreheUm(r.becken,Quaternion.Euler(pitch,0,roll));
   if(r.mass.nr.TryGetValue("spine_03",out int brust))r.DreheUm(brust,Quaternion.Euler(-pitch*.45f,0,-roll*.45f));
   r.DreheUm(r.kopf,Quaternion.Euler(-pitch*.4f,0,-roll*.4f));
   Vector3[] enden=new Vector3[4];
   Vector3 zielLokal(Vector3 world)=>held.ort.InverseTransformPoint(world)-Vector3.up*r.hoehe;
   for(int side=0;side<2;side++){
     string suf=side==0?"_l":"_r";float sign=side==0?-1:1;
     Vector3 sitz=reitSattel.position, seit=held.ort.right*sign, vor=held.ort.forward;
     int a=r.mass.nr["thigh"+suf],b=r.mass.nr["calf"+suf],c=r.mass.nr["foot"+suf];
     float schwung=Sin(PI*SmoothStep(0,1,InverseLerp(.34f,.85f,t)));
     var buegel=ReitBuegelOrt(seit,vor);var foot=buegel;
     if(held.form!=null&&held.form.aktiv){Vector3 W(int n)=>held.ort.TransformPoint(r.stelle[n]+Vector3.up*r.hoehe);var becken=W(r.becken);foot=held.form.Fussziel(buegel,W(a),becken,W(r.mass.nr["spine_02"])-becken);}
     float einstiegsseite=Vector3.Dot(einstieg,held.ort.right)<0?-1:1;
     bool innen=sign==einstiegsseite;
     if(!innen)foot+=Vector3.up*(.8f*schwung)-seit*(.65f*schwung)-vor*(.45f*schwung);
     enden[side]=foot;
     float bein=innen?SmoothStep(0,1,InverseLerp(.06f,.28f,t)):SmoothStep(0,1,InverseLerp(.32f,.62f,t));
     // Das Knie liegt am Sattelblatt: Der Beugewinkel richtet sich nach dessen Breite, nicht nach außen.
     Vector3 fz=zielLokal(foot),hz=r.stelle[a],achse=(fz-hz).normalized,vorn=Vector3.ProjectOnPlane(Vector3.forward,achse).normalized,quer=Vector3.ProjectOnPlane(Vector3.right*sign,achse).normalized;
     float ober=(r.stelle[b]-hz).magnitude,halb=(fz-hz).magnitude*.5f,beuge=Sqrt(Max(.0004f,ober*ober-halb*halb)),mitteX=sign*(hz.x+fz.x)*.5f;
     float aussen=Clamp((reitBild.Zahmheit==Zahm.Reitlaeufer?.385f:.31f)-mitteX,0,beuge*.8f)/beuge;
     r.Kette(a,b,c,fz,(hz+fz)*.5f+vorn*Sqrt(1-aussen*aussen)+quer*aussen,bein);
     // Der Fuß steht mit dem Ballen flach auf der Trittfläche, Spitze leicht nach außen.
     float tritt=SmoothStep(0,1,InverseLerp(.5f,1,bein));var flach=Quaternion.Euler(-4,sign*9,0);
     r.DreheUm(c,Quaternion.Slerp(Quaternion.identity,flach*Quaternion.Inverse(r.drehung[c]),tritt));
     if(r.mass.nr.TryGetValue("ball"+suf,out int zeh))r.DreheUm(zeh,Quaternion.Slerp(Quaternion.identity,flach*Quaternion.Inverse(r.drehung[zeh]),tritt));
     a=r.mass.nr["upperarm"+suf];b=r.mass.nr["lowerarm"+suf];c=r.mass.nr["hand"+suf];
     var sattelHand=sitz+seit*.25f+Vector3.up*.08f+vor*.26f;
     // Oberarm am Körper, Unterarm in Linie mit dem Zügel, Hände dicht beieinander über dem Widerrist.
     Vector3 sch=held.ort.TransformPoint(r.stelle[a]+Vector3.up*r.hoehe);float mg=held.ort.lossyScale.y,oa=(r.stelle[b]-r.stelle[a]).magnitude*mg,ua=(r.stelle[c]-r.stelle[b]).magnitude*mg;
     var ell=sch+(Vector3.down+vor*.34f+seit*.10f).normalized*oa;
     var zug=(reitBild.Zahmheit==Zahm.Reitlaeufer?reitBild.HalsOrt(side):reitBild.TrenseOrt(side))-ell;
     float vorAnteil=Max(.05f,Vector3.Dot(zug,vor)),hoch=Clamp(zug.y/vorAnteil,-.45f,.25f);
     var weg=vor+Vector3.up*hoch;float schulterQuer=Vector3.Dot(ell-sitz,seit),innenWeg=Clamp((.085f*mg-schulterQuer)/ua,-.7f,.2f);
     var zuegelHand=ell+(weg.normalized*Sqrt(1-innenWeg*innenWeg)+seit*innenWeg)*ua;
     zuegelHand+=Vector3.up*Max(0,sitz.y+.17f*mg-zuegelHand.y);
     var hand=Vector3.Lerp(sattelHand,zuegelHand,sit);
     var zielHand=zielLokal(hand);var schulter=r.stelle[a];
     float reich=(r.stelle[b]-schulter).magnitude+(r.stelle[c]-r.stelle[b]).magnitude;
     zielHand=schulter+Vector3.ClampMagnitude(zielHand-schulter,Max(.01f,reich*.96f));
     if(t<.02f)reitHandDa[side]=false;
     if(!reitHandDa[side]||marke){reitHandLokal[side]=zielHand;reitHandDa[side]=true;}
     else reitHandLokal[side]=Vector3.MoveTowards(reitHandLokal[side],zielHand,Max(0,dt)*3.5f);
     reitHandLokal[side]=schulter+Vector3.ClampMagnitude(reitHandLokal[side]-schulter,Max(.01f,reich*.98f));
     enden[side+2]=held.ort.TransformPoint(reitHandLokal[side]+Vector3.up*r.hoehe);
     float griff=SmoothStep(0,1,InverseLerp(.02f,.2f,t));
     r.Kette(a,b,c,reitHandLokal[side],Vector3.Lerp(r.stelle[b]+new Vector3(sign*.2f,-.2f,.15f),zielLokal(ell),sit),griff);
     ReitFaust(side,sit,griff);
   }
   r.Anwenden();
   ReitSitzAbstand=Vector3.Distance(r.Welt("pelvis"),reitSattel.position);
   for(int i=0;i<2;i++){
     string suf=i==0?"_l":"_r";
     ReitKontaktAbstand[i]=Vector3.Distance(r.Welt("foot"+suf),enden[i]);
     ReitKontaktAbstand[i+2]=Vector3.Distance(r.Welt("hand"+suf),enden[i+2]);
     var fuss=r.Welt("foot"+suf);var ballen=r.Welt("ball"+suf);if(held.form!=null){fuss=held.form.Punkt(fuss);ballen=held.form.Punkt(ballen);}
     ReitBuegelAbstand[i]=Vector3.Distance(fuss,ReitBuegelOrt(held.ort.right*(i==0?-1:1),held.ort.forward));reitBallen[i]=ballen;
   }
   for(int i=0;i<4;i++){var h=reitBild.Huf(i).position;ReitHufHoehe[i]=h.y-f.g.Hoehe(new Vector2(h.x,-h.z));}
   if(Test&&f.k.zeit>=reitSohlenZeit){
     reitSohlenZeit=f.k.zeit+1f/30;reitBild.SohleMessen(ReitSohlenHoehe);
     ReitRumpfNeigung=Vector3.Angle((Quaternion.Inverse(reitRumpfBasis)*reitBild.Rumpf.localRotation)*Vector3.up,Vector3.up);
     for(int i=0;i<4;i++)ReitSohlenStuetze[i]=reitBild.SohleStuetzt(i);
   }
   ReitZuegel();
 }
 sealed class Faust {public int[] finger;public Quaternion[] winkel;public Vector3 lang,oben;}
 Faust[] reitFaust;Skelett reitFaustVon;float reitHubMittel;bool reitHubDa;
 // Der aufgezeichnete Stabgriff der rechten Hand, für links gespiegelt.
 Faust FaustBauen(Skelett r,int side){
   string e=side==0?"_l":"_r";float g=side==0?-1:1;int hand=r.mass.nr["hand"+e];var liste=new System.Collections.Generic.List<int>();
   foreach(int i in r.mass.folge){int p=r.mass.parent[i];while(p>=0&&p!=hand)p=r.mass.parent[p];if(p==hand)liste.Add(i);}
   Vector3 Ort(string n)=>Daten.V(r.mass.rest,3*r.mass.nr[n+e]);
   var f=new Faust{finger=liste.ToArray(),winkel=new Quaternion[liste.Count],lang=(Ort("middle_01")-Ort("hand")).normalized};f.oben=Vector3.ProjectOnPlane(Ort("index_01")-Ort("pinky_01"),f.lang).normalized;
   int off=r.Clip("stab").offset;
   for(int k=0;k<f.finger.Length;k++){var name=r.mass.names[f.finger[k]];var q=Daten.Q(r.mass.daten,off+7*r.mass.nr[name.Substring(0,name.Length-2)+"_r"]+3);f.winkel[k]=new Quaternion(q.x,g*q.y,g*q.z,q.w);}
   return f;
 }
 // Handrücken in Linie mit dem Unterarm, Daumen oben und leicht nach innen, Finger geschlossen.
 void ReitFaust(int side,float sit,float griff){
   var r=held.rig;if(reitFaustVon!=r){reitFaustVon=r;reitFaust=new[]{FaustBauen(r,0),FaustBauen(r,1)};}
   var f=reitFaust[side];string e=side==0?"_l":"_r";int h=r.mass.nr["hand"+e],u=r.mass.nr["lowerarm"+e];float sign=side==0?-1:1;
   var arm=(r.stelle[h]-r.stelle[u]).normalized;var auf=Vector3.ProjectOnPlane(Vector3.up-Vector3.right*sign*.45f,arm);
   var ziel=Quaternion.LookRotation(arm,auf)*Quaternion.Inverse(Quaternion.LookRotation(f.lang,f.oben));
   var alt=r.drehung[h];var neu=Quaternion.Slerp(alt,ziel,sit);var diff=neu*Quaternion.Inverse(alt);
   // Der halbe Drall gehört in den Unterarm, sonst schnürt das Handgelenk ein.
   if(r.mass.nr.TryGetValue("fore_twist"+e,out int drall)){float w=2*Atan2(Vector3.Dot(new Vector3(diff.x,diff.y,diff.z),arm),diff.w)*Rad2Deg;r.DreheUm(drall,Quaternion.AngleAxis(.5f*DeltaAngle(0,w),arm));}
   r.DreheUm(h,neu*Quaternion.Inverse(r.drehung[h]));
   for(int k=0;k<f.finger.Length;k++){int z=f.finger[k];var q=Quaternion.Slerp(r.drehung[z],r.drehung[r.mass.parent[z]]*f.winkel[k],griff);r.DreheUm(z,q*Quaternion.Inverse(r.drehung[z]));}
 }
 void ReitZuegel(){
   if(reitZuegel==null)return;
   for(int i=0;i<2;i++){
      float sign=i==0?-1:1;
      Vector3 seit=Quaternion.Euler(0,180-fahrt.k.reittierWinkel*Rad2Deg,0)*Vector3.right*sign;
      Vector3 vor=Vector3.Cross(seit*sign,Vector3.up);
      // Leer hängt der Bügel dort, wo der Fuß ankommen wird; sitzt der Fuß darin, trägt er den Ballen.
      float m=held.ort.localScale.y/groesse,dick=held.form!=null&&held.form.aktiv?held.form.mass.fuss:1;Vector3 tritt=ReitBuegelOrt(seit,vor)+vor*.10f+Vector3.down*.11f;
      if(fahrt.Reitet){var am=reitBallen[i]+Vector3.down*(.023f*dick*m);tritt=Vector3.Lerp(am,tritt,SmoothStep(0,1,InverseLerp(.12f,.35f,Vector3.Distance(am,tritt))));}
      // Frei hängt der Bügel am Bauch; beim Aufsitzen schwingt er dorthin, wo der Fuß ankommt.
      if(reitBuegel!=null){
        float halb=fahrt.Reitet?SmoothStep(0,1,InverseLerp(0,.10f,fahrt.ReitBlend)):0;
        reitBuegel.Setze(i,Vector3.Lerp(reitBuegel.Haengt(i,.42f),tritt,halb),vor,Lerp(1,1.1f*dick*m,halb));
      }
      var l=reitZuegel[i];l.enabled=fahrt.Reitet&&fahrt.ReitBlend>.8f;if(!l.enabled)continue;
      Vector3 hand=held.zeichen.Handpunkt(i==0?1:0);if(held.form!=null)hand=held.form.Punkt(hand);
      // Leicht durchhängend, außen am Hals vorbei.
      Vector3 mund=reitBild.TrenseOrt(i);bool tief=reitBild.Zahmheit==Zahm.Reitlaeufer;const float h=.6f;
      // Der Glutläufer trägt den Kopf tief: Der Bogen geht durch den Punkt am Hals, sonst schneidet er das Ohr.
      Vector3 zug=tief?(reitBild.HalsOrt(i)-hand*((1-h)*(1-h))-mund*(h*h))/(2*h*(1-h)):Vector3.zero;
      for(int k=0;k<reitZug.Length;k++){float w=k/(reitZug.Length-1f),b=4*w*(1-w);reitZug[k]=tief?hand*((1-w)*(1-w))+zug*(2*w*(1-w))+mund*(w*w):Vector3.Lerp(hand,mund,w)+seit*(.11f*b)+Vector3.down*(.10f*b);}
      l.SetPositions(reitZug);
   }
   // Das Zügelende läuft durch beide Fäuste und hängt dazwischen locker durch.
   var e=reitZuegel[2];e.enabled=reitZuegel[0].enabled;if(!e.enabled)return;
   Vector3 lh=held.zeichen.Handpunkt(1),rh=held.zeichen.Handpunkt(0);if(held.form!=null){lh=held.form.Punkt(lh);rh=held.form.Punkt(rh);}
   for(int k=0;k<reitZug.Length;k++){float w=k/(reitZug.Length-1f),b=4*w*(1-w);reitZug[k]=Vector3.Lerp(lh,rh,w)+Vector3.down*(.11f*b)+held.ort.forward*(.035f*b);}
   e.SetPositions(reitZug);
 }
}
}
