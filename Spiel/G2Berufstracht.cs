using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Voneinander unabhängige Darsteller mit dem echten importierten Körper.
// Nur die Ansicht wechselt. Handel, Arbeit und gespeicherter Fortschritt bleiben in Fahrt.
internal abstract partial class G2Berufstracht:IDisposable {
 protected abstract int Profil{get;}
 protected abstract float Massstab{get;}
 protected abstract string Name{get;}
 protected virtual bool Bart=>Profil!=4;
 protected virtual float Jorin=>Profil==4?100:0;
 protected virtual float Bram=>Profil==3?32:0;
 protected virtual bool Reisegurt=>true;
 // Hautton und Augenfarbe je Person, aus derselben Reihe wie in der Charaktererstellung.
 protected virtual int Hautton=>0;
 protected virtual int Augen=>0;
 protected virtual float Sprossen=>0;
 // Körperbau und Haltung je Person: Breite der Statur, Neigung des Rückens in Grad, eigener Takt.
 protected virtual float Breite=>1;
 protected virtual float Ruecken=>1.6f;
 protected virtual float Takt=>0;
 internal Dorfperson person; // gesetzt von Dorfmann: Haltung und Takt dieser Person
 // Muster für O44: eigene Haltung, Blick und Mimik. Übertragung auf alle erst nach der Abnahme.
 protected virtual bool Lebendig=>false;internal static bool AlleLebendig; // nur Prüfbilder (--regungalle), bis das Muster freigegeben ist
 protected virtual bool Hut=>true;
 protected virtual float Schwere=>1;
 protected virtual float Alter=>0;   // 0..1, Form des Gesichts (Atelier/Altersform.cs)
 internal Leben Regung=>sk.leben;
 internal readonly Freiruhe freiruhe=new Freiruhe();
 protected float Ganganteil=>SmoothStep(0,1,gehen);
 protected abstract int Faerben(string material);
 protected abstract void Anlegen();
 protected abstract Vector3 Handort(float zeit,bool geht);
 protected virtual float Griffneigung(float winkel)=>0;
 protected virtual void Stoffbewegung(float zeit,bool geht){}
 protected readonly Skelett sk;
 protected readonly Hofstaat hof;
 readonly Gastkopf gast;
 readonly List<GameObject> zubehoer=new List<GameObject>();
 readonly List<Material> farben=new List<Material>();
 readonly List<Mesh> flaechen=new List<Mesh>();
 readonly List<int> finger=new List<int>();
 readonly List<Vector3> punkte=new List<Vector3>();
 readonly List<Quaternion> drehungen=new List<Quaternion>();
 FalkMaterial stoff;
 FalkBlick blick;
 VierteFigurRig rig;
 GameObject wurzel;
 Renderer[] vorher;
 bool[] aktiv;
 Vector3 vorherMass,vorherOrt,lichtMass;
 Vector4 licht;
 bool alterGang,alterMantel,sitzt,beendet;
 int haarmaske,oben,unten,hand,drall;
 float t,bindewinkel,gehen,halten;
 bool warReise,erstePose=true;
 string verb;
 Quaternion achsen;
 Vector3 punkt;
 protected Transform werkzeug;
 public int Teile{get;private set;}
 internal Vector3 Griffmitte=>werkzeug?werkzeug.position:Vector3.zero;
 protected G2Berufstracht(Gestalt g){gast=g.kopf;hof=gast.hof;sk=hof.r;}
 public static G2Berufstracht Versuche(Gestalt g,int beruf,bool selbst=true){
  if(g?.kopf?.hof==null||!g.kopf.hof.mantel||!g.kopf.haut||g.kopf.Berufspose!=null)return null;
  if(beruf==Berufstracht.Baecker||beruf==Berufstracht.Lagermeister)return null;
  var quelle=Resources.Load<GameObject>("Besetzung/VierteFigur");if(!quelle)return null;
  G2Berufstracht a=beruf==Berufstracht.Wegmacher?new G2Wegmacher(g):beruf==Berufstracht.Brueckenbauer?new G2Brueckenbauer(g):beruf==Berufstracht.Schneider?new G2Schneider(g):beruf==Berufstracht.Nachbar||beruf==Berufstracht.Bote?new G2Nachbar(g,beruf==Berufstracht.Bote,selbst):beruf==Berufstracht.Wirt?(G2Berufstracht)new G2Wirt(g):new G2Ackerbauer(g);
  return Ankleiden(a,quelle);
 }
 protected static T Ankleiden<T>(T a,GameObject quelle) where T:G2Berufstracht {
  try{a.Richten(quelle);return a;}
  catch(Exception e){
   a.Dispose();
   Debug.LogWarning("Berufstracht · "+a.Name+" · Grundkleidung nach "+e.GetType().Name+" · "+e.Message);
   return null;
  }
 }
 void Richten(GameObject quelle){
  wurzel=new GameObject(Name+" · Arbeitskleidung");wurzel.SetActive(false);
  var modell=UnityEngine.Object.Instantiate(quelle,wurzel.transform);
  foreach(var a in modell.GetComponentsInChildren<Animator>(true))a.enabled=false;
  rig=new VierteFigurRig(wurzel.transform,Mass.Lade(1));
  stoff=new FalkMaterial(modell);
  if(Leben.An&&(Lebendig||AlleLebendig)){sk.leben=new Leben{rechtsFrei=false,kinn=5,hut=Hut,stuetze=.6f,schwere=Schwere};if(FalkMund.Erweitern(modell,wurzel.transform)&&Alter>0)Altern(modell);}
  blick=new FalkBlick(modell);
  stoff.Profil(Profil);stoff.Eigen(new Eigenfigur{haut=Hautton,auge=Augen,sprossen=Sprossen});
  bool haut=false,wams=false,haar=false,bart=false;int jorin=0,bram=0;
  SkinnedMeshRenderer bartnetz=null,gesicht=null;
  foreach(var r in modell.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
   r.gameObject.layer=28;
   if(r.name=="Haar_Kinnbart")r.enabled=Bart;
   if(r.name=="Fahrtleib_Reisegurt"&&!Reisegurt)r.enabled=false;
   if(!r.sharedMesh)throw new InvalidOperationException("Teilnetz "+r.name);
   for(int i=0;i<r.sharedMesh.blendShapeCount;i++){
    string n=r.sharedMesh.GetBlendShapeName(i);
    if(n=="Jorin"||n.EndsWith(".Jorin",StringComparison.Ordinal)){r.SetBlendShapeWeight(i,Jorin);jorin++;}
    if(n=="Bram"||n.EndsWith(".Bram",StringComparison.Ordinal)){r.SetBlendShapeWeight(i,Bram);bram++;}
   }
   if(!r.enabled)continue;
   haut|=r.name=="Gesicht_und_Haende";wams|=r.name=="Wams_Hose_Stiefel";haar|=r.name=="Haar_Kurzschnitt";
   if(r.name=="Haar_Kinnbart"){bart=true;bartnetz=r;}if(r.name=="Gesicht_und_Haende")gesicht=r;
   r.quality=SkinQuality.Bone4;r.updateWhenOffscreen=true;
   foreach(var m in r.sharedMaterials){
    if(!m)throw new InvalidOperationException("Material "+r.name);
    int f=Faerben(m.name);
    if(f>0)m.SetColor("_Farbe",Daten.Farbe(f).linear);
   }
   Teile++;
  }
  // Erst wenn alle Kopfformen gesetzt sind, liegt die Haut unter dem Bart fest.
  if(bartnetz){var kurz=Berufsbart.Stutzen(bartnetz,wurzel.transform,rig.Gelenk("head"),sk.leben!=null?gesicht:null);if(kurz){flaechen.Add(kurz);if(sk.leben!=null)blick.Bart(FalkMund.Bart(rig.Gelenk("head").Find(bartnetz.name)?.gameObject,wurzel.transform));}}
  stoff.Stiefel(modell,Faerben("Stiefel_Leder"));
  if(!haut||!wams||!haar||bart!=Bart||jorin!=7||bram!=7)throw new InvalidOperationException("Netze oder Kopfvarianten fehlen");
  var nr=sk.mass.nr;
  oben=nr["upperarm_r"];unten=nr["lowerarm_r"];hand=nr["hand_r"];drall=nr["fore_twist_r"];
  var stab=sk.Clip("stab");
  foreach(int i in sk.mass.folge){
   int p=sk.mass.parent[i];while(p>=0&&p!=hand)p=sk.mass.parent[p];
   if(p!=hand)continue;
   int n=stab.offset+7*i;
   finger.Add(i);punkte.Add(Daten.V(sk.mass.daten,n));drehungen.Add(Daten.Q(sk.mass.daten,n+3));
  }
  // Senkrechter Griff mit derselben Achse, Hautauflage und Fingerpose wie
  // an der vermessenen Deichsel. Der Daumen liegt über dem kleinen Finger.
  var achse=new Vector3(-.36015f,.37583f,1).normalized;
  punkt=Hofstaat.Punkt;
  var auf=-Vector3.ProjectOnPlane(punkt,achse).normalized;
  var aus=Vector3.Cross(auf,achse);
  punkt+=-.0042f*aus+.008f*auf;
  achse=(achse+.05f*aus+.025f*auf).normalized;
  var arm=Daten.V(sk.mass.rest,3*hand)-Daten.V(sk.mass.rest,3*unten);
  achsen=Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(arm,achse),achse));
  bindewinkel=Asin(Clamp(Vector3.Dot(arm.normalized,achse),-1,1))*Rad2Deg;
  Anlegen();
  if(!werkzeug)throw new InvalidOperationException("Werkstück fehlt");
  wurzel.transform.SetParent(hof.figur,false);
  wurzel.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
  wurzel.transform.localScale=Vector3.one;
  vorher=gast.hals.GetComponentsInChildren<Renderer>(true);
  aktiv=Array.ConvertAll(vorher,r=>r.enabled);
  haarmaske=gast.haar?.pruefmaske??0;alterGang=hof.NetzGang;alterMantel=hof.mantel.enabled;
  vorherMass=hof.figur.localScale;vorherOrt=hof.figur.localPosition;
  lichtMass=hof.Laterne.localScale;
  // _Laterne ist in Figur eine Uniform ohne Properties-Eintrag. Der frühere
  // Lichtpunkt folgt derselben Berechnung wie in Hofstaat.Lampe.
  licht=hof.Laterne.TransformPoint(Vector3.down*.283f);
  sitzt=true;
  hof.figur.localScale=new Vector3(Massstab*Breite,Massstab,Massstab*Breite);hof.figur.localPosition=Vector3.down*.013f;
  foreach(var r in vorher)r.enabled=false;
  if(gast.haar!=null)gast.haar.pruefmaske=0;
  hof.mantel.enabled=false;hof.NetzGang=true;LampeAus();
  gast.Berufspose=Pose;
  wurzel.SetActive(true);
 }
 void LampeAus(){
  hof.Laterne.localScale=Vector3.one*.0001f;
  hof.mat.SetVector("_Laterne",new Vector4(0,-100000,0,0));
 }
 void Pose(string art,float zeit,float dt){
  zeit+=person?.takt??Takt;t=zeit;verb=art;
  var leben=sk.leben;float zahm=leben==null?1:1-Clamp01(leben.Angst*2.2f); // In Angst gilt die Bewegung aus Leben, nicht die Ruhehaltung
  bool rennt=art=="run"&&leben!=null;
  sk.Probe(rennt?"laufen":art=="move"?"gehen":"ruhe",leben==null?zeit:rennt?leben.Laufzeit:art=="move"?leben.Gangzeit:leben.Ruhezeit,dt,true,dt>.25f?0:leben!=null?.42f:.215f);
  float beugung=person?.ruecken??Ruecken;
  sk.DreheUm(sk.mass.nr["spine_01"],Quaternion.Euler(art=="react"?-7:beugung+(leben==null?.54f*Sin(t*2.03f):0),0,0));
  if(person!=null){
   // Gebeugte tragen den Kopf vor den Schultern und heben das Gesicht wieder an.
   float vor=Asin(Clamp(person.kopfvor*.01f/.13f,-.6f,.6f))*Rad2Deg;
   sk.DreheUm(sk.mass.nr["neck_01"],Quaternion.Euler(vor,0,0));sk.DreheUm(sk.kopf,Quaternion.Euler(-vor-.78f*Max(0,beugung),0,0));
   if(art!="move"&&art!="react"&&!rennt)Ruhehaltung.Beine(sk,person,(1-Ganganteil)*zahm*(hof.Werkhaltung==null&&art!="action"?1:.0f),t);
  }
  if(leben==null)sk.DreheUm(sk.mass.nr["neck_01"],Quaternion.Euler(Profil==4?3.2f:-1.6f,4.7f*Sin(t*.91f+Profil),.96f*Cos(t*1.65f)));
  // Das Berufsbild bekommt dieselbe Ausgangshaltung wie im letzten ruhigen
  // Bild. Es löst seine eigene Armkette danach mit dem tatsächlichen Gewicht.
  // Nur im Leerlauf ohne aktive Arbeitsgeste werden die Finger geschlossen.
  float schritt=erstePose||dt>.25f?1:Max(0,dt)/.23f;
  bool tragen=person?.leereHand!=true&&art!="react"&&art!="action"&&!warReise&&hof.Werkhaltung==null&&!Losgelassen&&sk.schlag==null;
  if(leben!=null)leben.rechtsFrei=Losgelassen;
  gehen=MoveTowards(gehen,art=="move"||rennt?1:0,schritt);
  halten=MoveTowards(halten,tragen?1:0,schritt);
  erstePose=false;
  if(art!="react"&&art!="action"){float frei=(1-Ganganteil)*(hof.Werkhaltung==null?1:0);Ruhehaltung.Arm(sk,-1,Armruhe.Haengt,frei,t,person);if(person!=null&&person.links!=Armruhe.Haengt)Ruhehaltung.Arm(sk,-1,person.links,frei*zahm,t);if(person?.leereHand==true)Ruhehaltung.Arm(sk,1,person.rechts,frei*zahm,t,person);}
  leben?.Geste(sk,0);
  if(halten>0)Tragearm(SmoothStep(0,1,halten));
  leben?.Flutarme(sk);
  freiruhe.Tick(sk,person,Takt,art!="move"&&art!="react"&&art!="action"&&!rennt&&!warReise&&hof.Werkhaltung==null&&sk.schlag==null&&Ganganteil<.05f,person?.leereHand==true||Losgelassen,dt);
  sk.FreiNach();
  sk.Anwenden();
  if(leben!=null)blick.Fuehren(leben);else blick.Tick(zeit);
 }
 void Tragearm(float gewicht){
   var ziel=Vector3.Lerp(Handort(t,false),Handort(t,true),SmoothStep(0,1,gehen));
   var pol=Vector3.Lerp(sk.stelle[unten],new Vector3(.43f,1.115f,-.21f),gewicht);
   sk.Kette(oben,unten,hand,ziel,pol,gewicht);
   var a=(sk.stelle[hand]-sk.stelle[unten]).normalized;
   var vor=Vector3.ProjectOnPlane(a,Vector3.up);
   if(vor.sqrMagnitude<.01f)vor=Vector3.forward;
   var rahmen=Quaternion.LookRotation(vor.normalized,Vector3.up);
   // Der Henkel einer gefüllten Kanne bleibt senkrecht. Ein Werkzeug
   // darf sich der gemessenen Beugung des Unterarms annähern.
   float winkel=bindewinkel-Asin(Clamp(a.y,-1,1))*Rad2Deg;
   var zieldrehung=rahmen*Quaternion.AngleAxis(Griffneigung(winkel),Vector3.right)*achsen;
   var q=Quaternion.Slerp(sk.drehung[hand],zieldrehung,gewicht);
   var d=q*Quaternion.Inverse(sk.drehung[unten]);
   float twist=2*Atan2(Vector3.Dot(new Vector3(d.x,d.y,d.z),a),d.w)*Rad2Deg;
   sk.DreheUm(drall,Quaternion.AngleAxis(.56f*gewicht*DeltaAngle(0,twist),a));
   sk.DreheUm(hand,q*Quaternion.Inverse(sk.drehung[hand]));
 }
 Zunftstand tuch;
 public void Zunft(Zunftstand z){if(beendet||z.Gleich(tuch))return;tuch=z;stoff.Zunft(z);foreach(var m in farben)if(m&&m.shader.name.EndsWith("Figur"))Zunfttuch.Setze(m,z);}
 public void Nachpose(bool arbeit,bool reist){
  if(!sitzt||beendet)return;
  warReise=reist;
  bool geht=verb=="move";
  // Die SiedlungsLiegepose dreht die gesamte Gestalt vor dem Nachlauf um 90 Grad.
  bool steht=Vector3.Dot(hof.figur.up,Vector3.up)>.5f;
  bool frei=steht&&!arbeit&&!reist&&verb!="action"&&verb!="react"&&person?.leereHand!=true&&!Losgelassen&&sk.schlag==null;
  Stabfall();
  if(werkzeug.gameObject.activeSelf!=frei)werkzeug.gameObject.SetActive(frei);
  // Die Arbeitshaltung wurde zwischen der Körperpose und diesem Aufruf
  // von Berufsbild gelöst. Keinen Arm des aktiven Werkzeugs nachträglich lösen.
  if(reist)hof.Werkhaltung?.Invoke();
  if(frei){
   for(int i=0;i<finger.Count;i++){
    int j=finger[i],p=sk.mass.parent[j];
    sk.DreheUm(j,sk.drehung[p]*drehungen[i]*Quaternion.Inverse(sk.drehung[j]));
    sk.stelle[j]=sk.stelle[p]+sk.drehung[p]*punkte[i];
   }
   // Das Werkstück ist ein Kind des tatsächlichen Handgelenks.
   werkzeug.localPosition=Quaternion.Inverse(sk.achsen[hand])*punkt;
   werkzeug.localRotation=Quaternion.Inverse(sk.achsen[hand])*Quaternion.Inverse(achsen);
  }
  sk.Anwenden();
  var qKopf=sk.drehung[sk.kopf];
  gast.hals.SetLocalPositionAndRotation(sk.stelle[sk.kopf]+Vector3.up*sk.hoehe-qKopf*Daten.V(sk.mass.rest,3*sk.kopf),qKopf);
  rig.Folge(sk);
  Stoffbewegung(t,geht);
  LampeAus();
 }
 protected Material Farbe(string name,int farbe,float metall=0,float rau=.76f){
  var m=new Material(Daten.Effekt("Kammer")){name=Name+" · "+name};farben.Add(m);
  m.SetVector("_Dye",Daten.Farbe(farbe).linear);m.SetVector("_Param",new Vector4(metall,rau,0,0));
  return m;
 }
 protected Transform Teil(string name,int gelenk,Netz netz,params Material[] stoffe){
  var o=Daten.Gruppe(Name+" · "+name,sk.gelenke[gelenk]);
  o.layer=28;zubehoer.Add(o);
  var m=new Mesh{name=o.name};flaechen.Add(m);netz.Anwenden(m,stoffe.Length);
  o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterials=stoffe;Teile++;
  return o.transform;
 }
 protected int Hand=>hand;
 protected sealed class Netz {
  public readonly List<Vector3> v=new List<Vector3>();
  readonly List<Vector2> uv=new List<Vector2>();
  readonly List<int>[] tri=new List<int>[8];
  public Netz(){for(int i=0;i<tri.Length;i++)tri[i]=new List<int>();}
  public void Punkt(Vector3 p,float x,float y){v.Add(p);uv.Add(new Vector2(x,y));}
  public void Flaeche(int k,int a,int b,int c){
   if(Vector3.Cross(v[b]-v[a],v[c]-v[a]).sqrMagnitude<1e-19f)return;
   tri[k].Add(a);tri[k].Add(b);tri[k].Add(c);
  }
  public void Steg(int k,int a,int b,int c,int d){Flaeche(k,a,b,c);Flaeche(k,c,d,a);}
  // Geschlossene Profilfolgen für gebogene Werkstücke und Kopfbedeckungen.
  public void Ring(int n,int gruppe,Func<float,Vector3> punkt,bool anfang=false){
   int j=v.Count;
   for(int i=0;i<n;i++)Punkt(punkt(i*2*PI/n),i/(float)n,j/(float)n);
   if(anfang)return;
   for(int i=0;i<n;i++){
    int a=j+i,b=j+(i+1)%n;
    Steg(gruppe,a-n,b-n,b,a);
   }
  }
  public void Abschluss(int n,int gruppe,Vector3 mitte){
   int j=v.Count;Punkt(mitte,.5f,.5f);
   for(int i=0;i<n;i++)Flaeche(gruppe,j-n+i,j-n+(i+1)%n,j);
  }
  public void Anwenden(Mesh m,int anzahl){
   m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=anzahl;
   for(int i=0;i<anzahl;i++)m.SetTriangles(tri[i],i,false);
   m.RecalculateNormals();m.RecalculateBounds();
  }
 }
 public void Dispose(){
  if(beendet)return;
  beendet=true;
  if(sitzt){
   if(gast.Berufspose==Pose)gast.Berufspose=null;
   if(gast.haar!=null)gast.haar.pruefmaske=haarmaske;
   if(hof.figur){hof.figur.localScale=vorherMass;hof.figur.localPosition=vorherOrt;}
   if(hof.mantel)hof.mantel.enabled=alterMantel;
   if(hof.Laterne)hof.Laterne.localScale=lichtMass;
   if(hof.mat)hof.mat.SetVector("_Laterne",licht);
   hof.NetzGang=alterGang;
   for(int i=0;i<vorher.Length;i++)if(vorher[i])vorher[i].enabled=aktiv[i];
  }
  if(liegt)UnityEngine.Object.Destroy(liegt);
  if(wurzel){wurzel.SetActive(false);UnityEngine.Object.Destroy(wurzel);}
  foreach(var o in zubehoer)if(o){o.SetActive(false);UnityEngine.Object.Destroy(o);}
  foreach(var m in flaechen)if(m)UnityEngine.Object.Destroy(m);
  foreach(var m in farben)if(m)UnityEngine.Object.Destroy(m);
  stoff?.Dispose();
 }
}
}
