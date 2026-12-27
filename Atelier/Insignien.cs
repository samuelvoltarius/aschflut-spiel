using System;
using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections;
namespace Aschflut {
// The rigs use reflected X and the four scene props reflected Z. Keep the
// original attachment frames in model space, independent of FBX bone roll.
public sealed class Insignien:IDisposable {
 readonly Spielerin h;
 readonly Gestalt[] reihe=new Gestalt[4];
 static readonly string[] quelle={"staff","bow","blade","guard"};
 readonly Hand[] hand=new Hand[2];
 readonly Transform oben,unten,schimmer,kristall;
 readonly Transform[] riemen=new Transform[8],schnalle=new Transform[4];
 // Gemessene Gurtpunkte am vorhandenen Brustgurt (spine_03-Raum, m) und Haltepunkte am Schaft bzw. Griff (Gegenstandsraum, m).
 static readonly Vector3 gurtLinks=new Vector3(-.036f,.0272f,-.0482f),gurtRechts=new Vector3(.036f,.0263f,-.0462f);
 static readonly Vector3[] halt={new Vector3(0,.08f,0),new Vector3(0,0,0),new Vector3(0,.25f,0),new Vector3(0,0,0)};
 // Zusätzliche Rückenstärke der Kleidung unter den Haltegurten (Wams der Männer).
 internal float gurtAuftrag;
 readonly Material leder;
 readonly Renderer[] lederNetze=new Renderer[12];
 public Vector3 punkt,griff,ansatz,kerbe;
 public int form=-1;
 public Quaternion Stabachse=>hand[0].achse; // Lage des Stabs zur rechten Hand
 public float verwahrt{get;private set;}
 public float arbeitVerwahrt;
 public string name;
 public readonly Klassenwaffen klasse; // eigene Modelle der neuen Klassen, siehe Klassenwaffen.cs
 public bool gezogen;
 sealed class Hand {
   public Vector3 sitz,puls;
   public Quaternion achse;
   public int nr,arm,unterarm;
   public Hand(Skelett r,int k){
     string ende=k==0?"_r":"_l";
     int vorzeichen=k==0?1:-1; // reflected rest basis
     var m=r.mass;
     arm=m.nr["upperarm"+ende];unterarm=m.nr["lowerarm"+ende];
     Vector3 Ort(string n)=>Daten.V(m.rest,3*m.nr[n+ende]);
     nr=m.nr["hand"+ende];
     var lang=(Ort("middle_01")-Ort("hand")).normalized;
     var quer=Ort("index_01")-Ort("pinky_01");
     var normal=Vector3.Cross(lang,quer).normalized*vorzeichen;
     var radial=Vector3.Cross(normal,lang).normalized*vorzeichen;
     var oben=(radial+.371f*lang-.020f*normal).normalized;
     achse=Quaternion.LookRotation(Vector3.ProjectOnPlane(-lang,oben),oben);
     sitz=lang*.07508f+normal*.035667f;
     puls=lang*.084f+normal*.057f+radial*.001f;
   }
 }
 public Insignien(Spielerin w){
   h=w;
   for(int i=0;i<2;i++)hand[i]=new Hand(w.rig,i);
   for(int i=0;i<4;i++){reihe[i]=new Raum("Zeichen-"+quelle[i]).Setze(w.ort);reihe[i].Zeige(false);}
   var schwert=Dinge.Setze("schwert-krieger",reihe[2].ort,reihe[2].netze[0].gameObject.layer);if(schwert)foreach(var r in reihe[2].netze)r.forceRenderingOff=true;
   klasse=new Klassenwaffen(w,reihe[2],reihe[3],schwert?schwert.gameObject:null);
   var b=reihe[1];var stoff=b.daten.stoff[0];
   foreach(var m in b.daten.stoff)if(m.GetVector("_Fire").z>.5f)stoff=m;
   Transform Faden(string tag){
     var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=tag;
     var c=go.GetComponent<Collider>();c.enabled=false;Daten.Entferne(c);
     var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=stoff;
     r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     go.transform.SetParent(b.ort,false);return go.transform;
   }
   // Dunkles, nicht leuchtendes Leder für die Haltegurte; ein Material, einmal gebaut.
   leder=new Material(stoff){name="Haltegurt"};
   leder.SetVector("_Fire",Vector4.zero);leder.SetVector("_Dye",new Vector4(.05f,.04f,.035f,1));
   int lederZahl=0;
   Transform Gurt(string tag){
     var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=tag;
     var c=go.GetComponent<Collider>();c.enabled=false;Daten.Entferne(c);
     var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=leder;
     r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     lederNetze[lederZahl++]=r;
     go.transform.SetParent(w.ort,false);go.SetActive(false);return go.transform;
   }
   for(int i=0;i<4;i++){
     riemen[2*i]=Gurt("Haltegurt links "+quelle[i]);riemen[2*i+1]=Gurt("Haltegurt rechts "+quelle[i]);
     schnalle[i]=Gurt("Schlaufe "+quelle[i]);
   }
   oben=Faden("Sehne oben");unten=Faden("Sehne unten");schimmer=Faden("Mondstrahl");kristall=Faden("Kristall");
 }
 public void Schatten(Spiegel glanz){
   foreach(var t in reihe)foreach(var e in t.netze){
    var farbe=e.sharedMaterial.GetVector("_Dye");
    glanz.Objekt(e,new Color(farbe.x,farbe.y,farbe.z));
   }
   // Alle 12 Lederrenderer genau einmal, auch inaktiv (Maske 0, Sichtbarkeit folgt Spiegel.Tick).
   var dye=leder.GetVector("_Dye");
   foreach(var r in lederNetze)if(r&&!glanz.Registriert(r))glanz.Objekt(r,new Color(dye.x,dye.y,dye.z));
 }
 public Transform Waffenort(int i)=>reihe[i].ort;
 // Zustand der geführten Waffe an ihr zeigen: 1 heil, 0 unbrauchbar. Jedes Bild erlaubt, gesetzt wird nur bei einer Änderung.
 float zustandGrad;public float Zustandsgrad=>zustandGrad;string zustandAn;
 public void Zustand(float zustand){
   float grad=Round(Waffenzustand.Sichtbar(zustand)*50)/50;string an=form+" "+klasse.Bericht;if(grad==zustandGrad&&an==zustandAn)return;zustandGrad=grad;zustandAn=an;
   for(int i=0;i<4;i++){
     float g=Min(2,i)==form?grad:0;
     foreach(var e in reihe[i].netze)Waffenzustand.Setze(e,g,null,i==3?Waffenzustand.Schildrand:null);
     foreach(var d in reihe[i].ort.GetComponentsInChildren<Ding>(true))foreach(var r in d.GetComponentsInChildren<Renderer>(true))Waffenzustand.Setze(r,g,d.satz.id);
   }
 }
 public void Ray(bool an){
   foreach(var g in reihe)foreach(var m in g.daten.stoff)if(an)m.EnableKeyword("ASCH_DXR");else m.DisableKeyword("ASCH_DXR");
   if(leder)if(an)leder.EnableKeyword("ASCH_DXR");else leder.DisableKeyword("ASCH_DXR");
 }
 public Vector3 Handpunkt(int seite){
   var d=hand[seite>0?1:0];var r=h.rig;
   return h.ort.TransformPoint(r.stelle[d.nr]+Vector3.up*r.hoehe+r.drehung[d.nr]*d.puls);
 }
 static void Faden(Transform o,Vector3 start,Vector3 ende,float breit){
   var d=ende-start;
   o.localRotation=Quaternion.FromToRotation(Vector3.up,d);
   o.localScale=new Vector3(breit,d.magnitude*.5f,breit);
   o.localPosition=(start+ende)*.5f;
 }
 // Flaches Lederband: schmale Breite quer, dünne Stärke zur Körperaußenseite.
 static void Band(Transform o,Vector3 start,Vector3 ende,Vector3 aussen,float breit,float dick){
   var d=ende-start;
   var q=Vector3.ProjectOnPlane(aussen,d);
   if(q.sqrMagnitude<1e-8f)q=Vector3.Cross(d,Vector3.right);
   o.localRotation=Quaternion.LookRotation(q,d);
   o.localScale=new Vector3(breit,d.magnitude*.5f,dick);
   o.localPosition=(start+ende)*.5f;
 }
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 void Bogen(Transform o,float t,Mass.Markierung m){
   var n=new Vector3(0,0,.123f);
   float phase=0,zug=0;
   if(m!=null&&m.key<2){
     phase=Clamp01((t-m.t)/m.start);
     zug=S(.11f,.974f,phase)*(1-S(0,.154f,(t-m.t-m.start)/(m.end-m.start)));
   }
   if(zug>0){
     var finger=Vector3.Lerp(h.rig.Welt("index_03_r"),h.rig.Welt("middle_02_r"),.318f);
     float kontakt=S(.11f,.219f,phase)*(1-S(0,.154f,(t-m.t-m.start)/(m.end-m.start)));
     n=Vector3.Lerp(n,o.InverseTransformPoint(finger),kontakt);
   }
   kerbe=o.TransformPoint(n);
   Faden(oben,new Vector3(0,.719f,.123f),n,.00262f);
   Faden(unten,new Vector3(0,-.719f,.123f),n,.00262f);
   var p=new Vector3(-.024f,.062f,0);
   gezogen=phase>.219f&&t<m.t+m.start;
   schimmer.gameObject.SetActive(gezogen);kristall.gameObject.SetActive(gezogen);
   p.z=gezogen?-Clamp(.643f-(n-p).magnitude,.094f,.409f):-.122f;
   if(gezogen){Faden(schimmer,n,p,.0092f);Faden(kristall,p-(p-n).normalized*.044f,p,.025f);}
   punkt=o.TransformPoint(p);
 }
 // Waffenwechsel: Die neue Waffe wird vom Rücken in die Hand gezogen, statt zu erscheinen.
 public const float ZiehDauer=.24f;
 public float ziehen{get;private set;}
 const float ZugBeginn=.55f,KontaktRadius=.03f;
 float atem,uLetzt,wasserAktuell;
 bool kontakt=true,wechselTick;
 // Nur ein während voller Arbeit wartender Waffenwechsel braucht diesen Rückweg.
 const float ArbeitsgriffDauer=1f/3f;
 bool arbeitszug,wasserzug;
 float arbeitsrest;
 // Lage je Waffe i im Rumpfraum (spine_03): zuletzt gesetzt (ist), Start der Rückbewegung bzw. Übernahme (start); ueber = Restgewicht der Übernahme beim erneuten Ziehen; rueck0 = Rückenanteil beim Unterbrechen.
 readonly Vector3[] istP=new Vector3[4],startP=new Vector3[4];
 readonly Quaternion[] istR=new Quaternion[4],startR=new Quaternion[4];
 readonly float[] ueber=new float[4],rueck0=new float[3];
 // Messwerte des letzten Wechsels: größter Sprung (m) und Drehsprung (Grad) einer sichtbaren Waffe gegenüber dem Vorbild; 0 außerhalb des Wechselbildes.
 public float sprung{get;private set;}
 public float sprungWinkel{get;private set;}
 readonly Vector3[] weltOrt=new Vector3[4];
 readonly Quaternion[] weltDreh=new Quaternion[4];
 readonly bool[] weltDa=new bool[4];
 // Waffe i hat keinen erreichbaren Rückengriff: sie bleibt auf dem Rücken, statt zu schweben.
 readonly bool[] fehlt=new bool[4];
 // Je Waffenklasse (0 Stab, 1 Bogen, 2 Schwert/Schild): steckt sie gerade zurück, bei welchem Rückenanteil (rueck) sie steht und von wo ein erneutes Ziehen startet (anf).
 readonly bool[] steckt=new bool[3];
 readonly float[] rueck=new float[3],anf={1,1,1};
 public void Tick(string key,float t,int variante=-1,int seite=0,float dt=0){
   int neu=variante>=0?variante:Array.IndexOf(Fahrt.Stellungen,key);
   if(neu!=form){
     arbeitszug=wasserzug=false;arbeitsrest=0;
     bool wechsel=form>=0&&neu>=0&&dt>0;
     ziehen=wechsel?1:0;kontakt=neu>=3;Array.Clear(fehlt,0,4);
     if(wechsel){
       // Die alte Waffe wird sichtbar zurück auf den Rücken gesteckt, ab ihrer aktuellen Lage (auch mitten im Ziehen oder Verwahren). Läuft schon ein Zurückstecken, geht es weiter.
       // Startlage = zuletzt gesetzte Ist-Lage im Rumpfraum (samt Restbogen und Handanteil), nicht nur der lineare Fortschritt.
       if(form<3){
         steckt[form]=true;rueck[form]=rueck0[form]=uLetzt;
         for(int i=0;i<4;i++)if(Min(2,i)==form){startP[i]=istP[i];startR[i]=istR[i];}
       }
       // Kehrt eine noch steckende Waffe zurück, zieht sie von ihrer Lage statt vom Rücken; die Ist-Lage blendet über ueber in die Zugbahn.
       if(neu<3){
         anf[neu]=steckt[neu]?rueck[neu]:1;
         if(steckt[neu])for(int i=0;i<4;i++)if(Min(2,i)==neu){startP[i]=istP[i];startR[i]=istR[i];ueber[i]=1;}
         steckt[neu]=false;
       }
       wechselTick=true;
     }else{
       for(int c=0;c<3;c++){steckt[c]=false;anf[c]=1;}
       Array.Clear(ueber,0,4);
     }
     form=neu;
     for(int i=0;i<4;i++){reihe[i].Zeige(Min(2,i)==form||steckt[Min(2,i)]);riemen[2*i].gameObject.SetActive(false);riemen[2*i+1].gameObject.SetActive(false);schnalle[i].gameObject.SetActive(false);}
   }else if(dt>0){
     // Nach dem Arbeitsgriff auch den Weg mit der Waffe zurück zur normalen Haltung verteilen.
     float schritt=(arbeitszug||wasserzug)&&ziehen<=ZugBeginn?dt*ZugBeginn/ArbeitsgriffDauer:dt/ZiehDauer;
     float rest=Max(0,ziehen-schritt);
     // Die Waffe verlässt den Rücken erst, wenn die Hand sie erreicht hat. Keine Zeitfreigabe: ohne erreichbaren Griff (fehlt) zählt der Kontakt als erledigt und die Waffe bleibt auf dem Rücken.
     if(ziehen>=ZugBeginn&&rest<ZugBeginn&&!kontakt)rest=ZugBeginn;
     ziehen=rest;
   }
   if(dt>0)for(int c=0;c<3;c++)if(steckt[c]){
     rueck[c]=Min(1,rueck[c]+dt/ZiehDauer);
     if(rueck[c]>=1){
       steckt[c]=false;
       // Der Anschlag im Holster ist erreicht: ein hängender Übernahmerest darf das nächste Frischziehen nicht auf alte startP/startR blenden.
       for(int i=0;i<4;i++)if(Min(2,i)==c)ueber[i]=0;
       if(c!=form)for(int i=0;i<4;i++)if(Min(2,i)==c){reihe[i].Zeige(false);GurteAus(i);}
     }
   }
   if(dt>0)atem=Repeat(atem+dt*1.9f,2*PI);
   verwahrt=0;
   if(neu<0)return;
   var pf=h.pflege;
   if(pf!=null&&pf.imFeld&&pf.Beschaeftigt&&!pf.belegt&&key!=Fahrt.Stellungen[form])
     verwahrt=SmoothStep(0,1,InverseLerp(.012f,.352f,pf.t))*(1-SmoothStep(0,1,InverseLerp(pf.dauer-.516f,pf.dauer-.06f,pf.t)));
   verwahrt=Max(verwahrt,Clamp01(arbeitVerwahrt));
   var r=h.rig;
   // Der aktuelle Schwimmanteil gilt auch im Leerlauf; so bleibt die Waffe
    // beim Schwimmen und Tauchen an der Rückenfläche statt über dem Kopf zu schweben.
    float wasser=wasserAktuell=Clamp01(r.schwimmAnteil);
   verwahrt=Max(verwahrt,wasser);
   // Der äußere Arbeitsanteil kann binnen 1/9 s abfallen. Er steuert weiterhin die Ablage,
   // während der Arm für die Strecke zum Griff eine eigene Zeit erhält.
   if(ziehen<=0){arbeitszug=wasserzug=false;arbeitsrest=0;}
   else if(dt>0&&form<3&&ziehen>=ZugBeginn&&arbeitVerwahrt>=1&&wasser<=0){
     arbeitszug=true;wasserzug=false;arbeitsrest=1;
   }else if(arbeitszug&&dt>0)arbeitsrest=Max(verwahrt,MoveTowards(arbeitsrest,0,dt/ArbeitsgriffDauer));
   // Die Richtung der Beugung bleibt vom ersten nassen Zug bis zur Freigabe gleich.
   if(dt>0&&form<3&&ziehen>=ZugBeginn&&wasser>0&&!arbeitszug)wasserzug=true;
   Mass.Markierung m=null;
   if(key==Fahrt.Stellungen[form]){
     foreach(var a in r.Clip(key).marks)if(t>=a.t&&t<=a.t+a.end){m=a;break;}
   }
   name=m?.mark??(form==3?seite>0?"left":"right":quelle[form]);
   bool alle=true;klasse.Tick(m!=null||ziehen>0||r.schlag!=null&&r.schlag.gewicht>0,dt,r.schlag!=null&&r.schlag.beidhaendig);
   for(int i=0;i<4;i++)if(Min(2,i)==form){
     var d=hand[i%2];
     // Die Hand fährt über eine erreichbare Zwischenstelle zum Rückengriff; die Waffe wechselt erst nach Handkontakt in die Hand.
     // Erzwungene Verwahrung (Schwimmen, Arbeit, Pflege) hat Vorrang: die Waffe bleibt am Rücken, die Hand wird nicht hingezogen.
     float ort=form<3&&ziehen>0&&verwahrt<1?Lerp(Hinlangen(i,d),1,verwahrt):1;
     var q=r.drehung[d.nr];var o=reihe[i].ort;
     o.localPosition=r.stelle[d.nr]+Vector3.up*r.hoehe+q*d.sitz;
     o.localRotation=klasse.Haltung(i,q*d.achse);
     if(klasse.Ruht(i)){Ablage(i,1,0);Merke(i);Gurte(i,1);continue;}
     // Klassenbewegung mit eigenem Griff: Die Stange führt, die Hände liegen an ihr.
     if(r.schlag!=null&&i==r.schlag.Platz&&r.schlag.gewicht>0){float g=SmoothStep(0,1,r.schlag.gewicht);o.localPosition=Vector3.Lerp(o.localPosition,r.schlag.Ort,g);o.localRotation=Quaternion.Slerp(o.localRotation,r.schlag.Lage,g);}
     // Bereitschaft: Klinge und Schild federn im Atem leicht nach, nur ohne laufende Fertigkeit.
     if(m==null&&ziehen<=0&&(i==2||i==3))o.localRotation=Quaternion.AngleAxis(1.1f*Sin(atem),q*Vector3.right)*o.localRotation;
     // Beim Ziehen bleibt die Waffe auf dem Rücken, bis die Hand sie erreicht hat; erst dann Lastübernahme ohne Bogenflug.
     if(ziehen>0&&!fehlt[i]&&!klasse.Eigen(i)&&(o.localPosition-Weg(i)).magnitude>KontaktRadius)alle=false;
     float zug=Min(anf[form],SmoothStep(0,1,InverseLerp(0,ZugBeginn,ziehen)));
     if(fehlt[i])zug=1;
     float u=Max(verwahrt,zug);
     uLetzt=u;
     // Führen beide Hände den Stiel, hängt das Zweitstück solange im Halter (O74).
     if(i==3&&klasse.Verstaut>u)u=klasse.Verstaut;
     Ablage(i,u,verwahrt>zug?Sin(PI*u):0,ort);
     if(ueber[i]>0){
       Uebernahme(i,SmoothStep(0,1,ueber[i]));
       if(dt>0)ueber[i]=Max(0,ueber[i]-dt/ZiehDauer);
     }
     Merke(i);Gurte(i,u);
     if(i==1)Bogen(o,t,m);
     if(quelle[i]!=name)continue;
     griff=o.position;
     if(i==0){punkt=o.TransformPoint(Vector3.up*.814f);ansatz=o.TransformPoint(Vector3.up*.54f);}
     if(i==2&&klasse.Eigen(2)){punkt=o.TransformPoint(klasse.Spitze);ansatz=o.TransformPoint(klasse.Spitze*.27f);}
     else if(i==2){punkt=o.TransformPoint(Vector3.up*.913f);ansatz=o.TransformPoint(Vector3.up*.245f);}
     if(i==3){punkt=o.TransformPoint(Quaternion.AngleAxis(-.68f*Rad2Deg,Vector3.up)*new Vector3(0,.002f,-.309f));}
   }
   if(form<3)kontakt=alle&&(!arbeitszug||arbeitsrest<=0||ziehen<ZugBeginn)&&(!wasserzug||wasser<=0||ziehen<ZugBeginn);
   for(int i=0;i<4;i++)if(steckt[Min(2,i)]&&Min(2,i)!=form){
     // Zurückstecken läuft von der Start-Ist-Lage zur Rückenlage, unabhängig davon, wo die Hand inzwischen ist.
     int c=Min(2,i);
     float s=rueck0[c]>=1?1:InverseLerp(rueck0[c],1,rueck[c]);
     int j=r.mass.nr["spine_03"];var rot=r.drehung[j];var o=reihe[i].ort;
     o.localPosition=Vector3.Lerp(r.stelle[j]+Vector3.up*r.hoehe+rot*startP[i],Weg(i),s);
     o.localRotation=Quaternion.Slerp(rot*startR[i],rot*Wahl(i),s);
     Merke(i);Gurte(i,s);
   }
   if(form==3)punkt=griff=Handpunkt(name=="left"?1:-1);
   sprung=sprungWinkel=0;
   for(int i=0;i<4;i++){
     bool da=Min(2,i)==form||steckt[Min(2,i)];var o=reihe[i].ort;
     if(wechselTick&&da&&weltDa[i]){
       sprung=Max(sprung,(o.position-weltOrt[i]).magnitude);
       sprungWinkel=Max(sprungWinkel,Quaternion.Angle(o.rotation,weltDreh[i]));
     }
     weltDa[i]=da;weltOrt[i]=o.position;weltDreh[i]=o.rotation;
   }
   wechselTick=false;
 }
 // Speichert die gesetzte Lage der Waffe i im Rumpfraum, damit ein Wechsel von der Ist-Lage statt von einem Näherungswert ausgeht.
 void Merke(int i){
   var r=h.rig;int j=r.mass.nr["spine_03"];
   var q=Quaternion.Inverse(r.drehung[j]);var o=reihe[i].ort;
   istP[i]=q*(o.localPosition-(r.stelle[j]+Vector3.up*r.hoehe));
   istR[i]=q*o.localRotation;
 }
 // Mischt die Waffe i mit Gewicht w auf die beim Wechsel gemerkte Lage zurück.
 void Uebernahme(int i,float w){
   var r=h.rig;int j=r.mass.nr["spine_03"];
   var q=r.drehung[j];var o=reihe[i].ort;
   o.localPosition=Vector3.Lerp(o.localPosition,r.stelle[j]+Vector3.up*r.hoehe+q*startP[i],w);
   o.localRotation=Quaternion.Slerp(o.localRotation,q*startR[i],w);
 }
 // Sitzt die Figur in einem Wagen, liegt die lange Waffe auf der Ladung statt am Rücken; sonst ragte sie durch das Holz.
 internal void Hinlegen(Vector3 ort,Quaternion lage){
   for(int i=0;i<3;i++)if(Min(2,i)==form||steckt[Min(2,i)]){reihe[i].ort.SetPositionAndRotation(ort,lage);GurteAus(i);}
 }
 Quaternion Wahl(int i){
   if(klasse.Ablage(i,out _,out var eigen))return Quaternion.Inverse(h.rig.drehung[h.rig.mass.nr["spine_03"]])*eigen;
   var land=i==3?Quaternion.Euler(0,39,0):i==2?Quaternion.Euler(9,0,-142):i==1?Quaternion.Euler(12,0,42)*Quaternion.Euler(0,-90,0):Quaternion.Euler(9,0,36);
   var nass=i==3?Quaternion.Euler(0,39,0):Quaternion.Euler(5,i==1?90:0,i==2?153:-25);
   return Quaternion.Slerp(land,nass,wasserAktuell);
 }
 // Mischt die Waffe i von der Handlage (bereits gesetzt) zur Rückenlage; bogen ist der seitliche Ausschlag der Verwahrbewegung.
 Vector3 Weg(int i){
   if(klasse.Ablage(i,out var eigen,out _))return eigen;
   var r=h.rig;
   int j=r.mass.nr["spine_03"];
   var land=i==3?new Vector3(.056f,.064f,-.109f):i==2?new Vector3(-.115f,.268f,-.120f):i==1?new Vector3(.045f,.070f,-.158f):new Vector3(.054f,.040f,-.151f);
   float nah=i==3?-.196f:i==1?-.158f:i==0?-.156f:-.158f;
   var nass=new Vector3(i==3?0:i==2?.155f:-.067f,i==2?.184f:-.034f,nah);
   return r.stelle[j]+Vector3.up*r.hoehe+r.drehung[j]*Vector3.Lerp(land,nass,wasserAktuell);
 }
 // Hinlangen: führt die Hand beim Ziehen in zwei Stufen zum Rückengriff (erst erreichbare Zwischenstelle seitlich vom Körper, dann Griff).
 // Liefert den Positionsanteil der Rückenlage: 1 bis zum Handkontakt, danach blendet die Waffe in die Hand. Ist der Griff außer Reichweite, bleibt die Waffe auf dem Rücken (fehlt).
 float Hinlangen(int i,Hand d){
   if(fehlt[i])return 1;
   var r=h.rig;
   int a=d.arm,b=d.unterarm,c=d.nr;
   var q=r.drehung[c];var schulter=r.stelle[a];
   float reich=(r.stelle[b]-schulter).magnitude+(r.stelle[c]-r.stelle[b]).magnitude-.002f;
   var ziel=Weg(i)-Vector3.up*r.hoehe-q*d.sitz;
   if((ziel-schulter).magnitude>reich)if(klasse.Eigen(i))ziel=schulter+(ziel-schulter).normalized*reich;else if(ziehen>=ZugBeginn){fehlt[i]=true;return 1;}
   int j=r.mass.nr["spine_03"];
   var aussen=Vector3.ProjectOnPlane(schulter-r.stelle[j],r.drehung[j]*Vector3.up);
   var weit=aussen.sqrMagnitude>1e-6f?aussen.normalized*.08f:Vector3.zero;
   var zwischen=schulter+Vector3.ClampMagnitude(Vector3.ClampMagnitude(ziel-schulter,reich*.8f)+weit,reich*.9f);
   // Den Armzug vor dem Anschlag weich an Schwimmen, Arbeit oder Pflege abgeben.
   float w=Min(S(1,.7f,ziehen),S(0,ZugBeginn,ziehen))*(1-SmoothStep(0,1,Max(verwahrt,arbeitsrest)));
   var griffziel=Vector3.Lerp(zwischen,ziel,S(.78f,ZugBeginn,ziehen));
   var armweg=r.stelle[c]-schulter;var griffweg=griffziel-schulter;
   if(wasserzug&&w>0&&armweg.sqrMagnitude>1e-8f&&griffweg.sqrMagnitude>1e-8f){
     // Beim Paddeln kann der gerade Weg zum Rücken durch die Schulter laufen.
     // Trage beide Knochen samt Beugeebene außen herum. Der zweite Schritt
     // passt nur die Reichweite an. Die Hand behält die Orientierung der Pose.
     var seite=r.drehung[j]*new Vector3(i%2==0?.62f:-.62f,-1f,-.12f);
     var hinaus=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(armweg,seite),w);
     var zumGriff=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(seite,griffweg),w);
     r.DreheUm(a,zumGriff*hinaus);
     var richtung=(r.stelle[c]-schulter).normalized;
     var punkt=schulter+richtung*Lerp(armweg.magnitude,griffweg.magnitude,w);
     r.Kette(a,b,c,punkt,r.stelle[b],1);
   }else if(arbeitszug&&w>0&&w<1){
     // Erst das eindeutige Kontaktziel lösen, dann beide Knochen zu ihren Endwinkeln führen.
     // Ein geradlinig gemischtes Handziel kann nahe an der Schulter die Ellbogenseite umkehren.
     var ober=r.drehung[a];var unter=r.drehung[b];
     r.Kette(a,b,c,griffziel,r.stelle[b],1);
     var oben=Quaternion.Slerp(ober,r.drehung[a],w);
     var unten=Quaternion.Slerp(unter,r.drehung[b],w);
     r.DreheUm(a,oben*Quaternion.Inverse(r.drehung[a]));
     r.DreheUm(b,unten*Quaternion.Inverse(r.drehung[b]));
   }else r.Kette(a,b,c,griffziel,r.stelle[b],w);
   r.DreheUm(c,q*Quaternion.Inverse(r.drehung[c]));
   r.Anwenden();
   return S(.4f,ZugBeginn,ziehen);
 }
 void Ablage(int i,float u,float bogen,float ort=1){
   if(u<=0)return;
   var r=h.rig;var o=reihe[i].ort;
   int j=r.mass.nr["spine_03"];
   var rot=r.drehung[j];
   float seiteX=i==0||i==2?1:-1;
   var weg=Weg(i);
   o.localPosition=Vector3.Lerp(o.localPosition,weg,u*ort)+rot*(i==1?new Vector3(-.370f,.240f,-.100f):new Vector3(seiteX*.447f,.112f,0))*bogen;
   o.localRotation=Quaternion.Slerp(o.localRotation,rot*Wahl(i),u);
 }
 // Verschwindet die Waffe i, gehen ihre Riemen und die Schlaufe mit; sonst bleiben sie ohne Gegenstück aktiv.
 void GurteAus(int i){riemen[2*i].gameObject.SetActive(false);riemen[2*i+1].gameObject.SetActive(false);schnalle[i].gameObject.SetActive(false);}
 void Gurte(int i,float u){
   var r=h.rig;var o=reihe[i].ort;int j=r.mass.nr["spine_03"];var rot=r.drehung[j];
   bool fest=u>.98f&&!klasse.Eigen(i); // die neuen Halter bringen ihre Riemen mit
   if(fest){
     var basis=r.stelle[j]+Vector3.up*r.hoehe;var ziel=o.localPosition+o.localRotation*halt[i];
     var auftrag=Vector3.back*gurtAuftrag;var links=basis+rot*(gurtLinks+auftrag);var rechts=basis+rot*(gurtRechts+auftrag);
     float a=(ziel-links).sqrMagnitude,b=(ziel-rechts).sqrMagnitude;
     fest=a>1e-6f&&b>1e-6f&&a<.09f&&b<.09f;
     if(fest){var aussen=rot*Vector3.back;Band(riemen[2*i],links,ziel,aussen,.013f,.004f);Band(riemen[2*i+1],rechts,ziel,aussen,.013f,.004f);var achse=o.localRotation*Vector3.up*.015f;Faden(schnalle[i],ziel-achse,ziel+achse,.03f);}
   }
   riemen[2*i].gameObject.SetActive(fest);riemen[2*i+1].gameObject.SetActive(fest);schnalle[i].gameObject.SetActive(fest);
 }
 public void Dispose(){
  klasse?.Dispose();
  foreach(var t in reihe){t.Dispose();t.daten.Dispose();}
  Daten.Entferne(leder);
 }
}
}
