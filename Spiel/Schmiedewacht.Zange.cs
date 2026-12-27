using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
public sealed partial class Schmiedewacht {
 // Koordinaten der Zange: +Z geht vom Griff zu den Backen, +Y nach oben.
 // Der Blank beginnt an der unteren Kante zwischen beiden Backen.
 const float halbeBreite=.024f,staerke=.018f,laengeEisen=.302f,backenVor=.516f,backenTief=.233f;
 static readonly Vector3 wurzelEisen=new Vector3(0,-backenTief,backenVor);
 static readonly Vector3 griffLinks=new Vector3(-Hofstaat.Punkt.x,Hofstaat.Punkt.y,Hofstaat.Punkt.z);
 static readonly Vector3 achseLinks=new Vector3(.36015f,.37583f,1).normalized;
 static readonly Quaternion fassungLinks=Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(achseLinks,-griffLinks).normalized,
     -Vector3.ProjectOnPlane(griffLinks,achseLinks).normalized));
 Transform zange,rohling;
 bool erstesWerkbild;
 Mesh zangenNetz,eisenNetz;
 Material werkstahl,schwarzstahl,warmstahl,glueheisen;
 int[] linksFinger;
 Vector3[] linksOrt;
 Quaternion[] linksDreh;
 Vector3 glutMitte;
 float bahnHoehe;
 // Kleine, geschlossene Netze. Die Flächen werden separat aufgebaut, damit
 // der Griff, die Schenkel und beide Backen geometrisch prüfbar bleiben.
 sealed class Eisenform {
  readonly List<Vector3> punkte=new List<Vector3>();
  readonly List<Vector3> normalen=new List<Vector3>();
  readonly List<int>[] teile={new List<int>(),new List<int>(),new List<int>()};
  void Dreieck(int gruppe,Vector3 a,Vector3 b,Vector3 c,Vector3 richtung){
   var n=Vector3.Cross(b-a,c-a);
   if(n.sqrMagnitude<1e-16f)return;
   if(Vector3.Dot(n,richtung)<0){var t=b;b=c;c=t;n=-n;}
   n.Normalize();
   int i=punkte.Count;
   punkte.Add(a);punkte.Add(b);punkte.Add(c);
   normalen.Add(n);normalen.Add(n);normalen.Add(n);
   var d=teile[gruppe];d.Add(i);d.Add(i+1);d.Add(i+2);
  }
  public void Rohr(int gruppe,Vector3 a,Vector3 b,float r,float s,int anzahl=8){
   var richtung=(b-a).normalized;
   var x=Vector3.Cross(Abs(richtung.y)>.97f?Vector3.forward:Vector3.up,richtung).normalized;
   var y=Vector3.Cross(richtung,x);
   Vector3 Punkt(int i){float t=2*PI*i/anzahl;return x*Cos(t)+y*Sin(t);}
   for(int i=0;i<anzahl;i++){
    var u=Punkt(i);var v=Punkt((i+1)%anzahl);
    var p=a+r*u;var q=a+r*v;var f=b+s*u;var g=b+s*v;
    Dreieck(gruppe,p,q,f,u+v);Dreieck(gruppe,q,g,f,u+v);
    Dreieck(gruppe,a,q,p,-richtung);Dreieck(gruppe,b,f,g,richtung);
   }
  }
  static Vector3[] Profil(Vector3 fuss,float b,float h,float fase){
   // Achtkant mit zwei planen Arbeitsflächen und stumpfen Kanten.
   return new[]{
    fuss+new Vector3(-b+fase,0,0),fuss+new Vector3(b-fase,0,0),
    fuss+new Vector3(b,fase,0),fuss+new Vector3(b,h-fase,0),
    fuss+new Vector3(b-fase,h,0),fuss+new Vector3(-b+fase,h,0),
    fuss+new Vector3(-b,h-fase,0),fuss+new Vector3(-b,fase,0)};
  }
  public void Band(int gruppe,Vector3 p,float breite,float hoehe,float fase,float laenge,bool hinten=true,bool vorne=true){
   var a=Profil(p,breite,hoehe,fase);
   var b=Profil(p+Vector3.forward*laenge,breite,hoehe,fase);
   var m=p+Vector3.up*(hoehe*.5f);var n=m+Vector3.forward*laenge;
   for(int i=0;i<8;i++){
    int j=(i+1)%8;var seite=(a[i]+a[j])*.5f-m;
    Dreieck(gruppe,a[i],a[j],b[i],seite);Dreieck(gruppe,b[i],a[j],b[j],seite);
    if(hinten)Dreieck(gruppe,m,a[j],a[i],Vector3.back);
    if(vorne)Dreieck(gruppe,n,b[i],b[j],Vector3.forward);
   }
  }
  // Wie Band, aber mit eigener Breite und Dicke an beiden Enden.
  public void Keil(int gruppe,float z0,float b0,float h0,float z1,float b1,float h1,bool hinten,bool vorne){
   var a=Profil(Vector3.forward*z0,b0,h0,Min(b0,h0)*.3f);var b=Profil(Vector3.forward*z1,b1,h1,Min(b1,h1)*.3f);
   var m=new Vector3(0,h0*.5f,z0);var n=new Vector3(0,h1*.5f,z1);
   for(int i=0;i<8;i++){
    int j=(i+1)%8;var seite=(a[i]+a[j])*.5f-m;
    Dreieck(gruppe,a[i],a[j],b[i],seite);Dreieck(gruppe,b[i],a[j],b[j],seite);
    if(hinten)Dreieck(gruppe,m,a[j],a[i],Vector3.back);if(vorne)Dreieck(gruppe,n,b[i],b[j],Vector3.forward);
   }
  }
  public Mesh Fertig(string name){
   var m=new Mesh{name=name};
   m.SetVertices(punkte);m.SetNormals(normalen);m.SetUVs(0,new List<Vector2>(new Vector2[punkte.Count]));
   m.subMeshCount=3;
   for(int i=0;i<3;i++)m.SetTriangles(teile[i],i,false);
   m.RecalculateBounds();return m;
  }
 }
 Mesh BaueZange(){
  var f=new Eisenform();
  // Griffhülse um die gebündelten Enden der beiden Schenkel.
  float r=.01077f*skala;
  f.Rohr(0,Vector3.back*.083f,Vector3.forward*.095f,r,r,16);
  foreach(float z in new[]{-.082f,.089f})f.Rohr(1,Vector3.forward*z,Vector3.forward*(z+.008f),r+.002f,r+.002f,12);
  for(int s=-1;s<=1;s+=2){
   var a=new Vector3(s*.006f,0,.088f);var b=new Vector3(s*.026f,-.027f,.217f);
   var c=new Vector3(s*.005f,-.113f+s*.004f,.353f);
   var d=new Vector3(-s*.041f,-.197f,.471f);
   var e=wurzelEisen+new Vector3(-s*(halbeBreite+.006f),.009f,.009f);
   f.Rohr(1,a,b,.0068f,.0078f);f.Rohr(1,b,c,.0084f,.011f);
   f.Rohr(1,c,d,.012f,.008f);f.Rohr(1,d,e,.008f,.006f);
   f.Band(2,wurzelEisen+new Vector3(-s*(halbeBreite+.006f),.002f,.003f),.006f,.014f,.0012f,.034f);
  }
  var niet=new Vector3(0,-.113f,.353f);
  f.Rohr(1,niet-Vector3.up*.015f,niet+Vector3.up*.015f,.018f,.018f,12);
  f.Rohr(1,niet+Vector3.up*.014f,niet+Vector3.up*.021f,.01f,.008f,12);
  return f.Fertig("Schmiedezange");
 }
 Mesh BaueFlacheisen(){
  var f=new Eisenform();
  // Drei Wärmezonen, durchgehende Bahn. Innen keine doppelten Stirnflächen.
  f.Band(0,Vector3.zero,halbeBreite,staerke,.002f,.045f,true,false);
  f.Band(1,Vector3.forward*.045f,halbeBreite,staerke,.002f,.044f,false,false);
  f.Band(2,Vector3.forward*.089f,halbeBreite,staerke,.002f,laengeEisen-.089f,false,true);
  return f.Fertig("Flacheisen");
 }
 static Material Schmiedemetall(string name,Color farbe){
  var m=new Material(Daten.Effekt("Jagdmetall")){name=name};
  m.SetFloat("_Stueck",1);m.SetFloat("_Metallic",.67f);m.SetFloat("_Glossiness",.37f);
  m.SetColor("_Color",farbe);
  return m;
 }
 Transform Handwerk(string name,Mesh geometrie,Material a,Material b,Material c){
  var o=Stueck(name,geometrie,a);
  o.transform.SetParent(schmied.ort,false);
  o.GetComponent<MeshRenderer>().sharedMaterials=new[]{a,b,c};
  return o.transform;
 }
 void ZangeAnlegen(){
  // Den aufgezeichneten Faustgriff in lokalen Elternachsen spiegeln.
  var liste=new List<int>();var nr=sk.mass.nr;
  foreach(int i in sk.mass.folge){
   int p=sk.mass.parent[i];
   while(p>=0&&p!=handL)p=sk.mass.parent[p];
   if(p==handL)liste.Add(i);
  }
  linksFinger=liste.ToArray();linksOrt=new Vector3[liste.Count];linksDreh=new Quaternion[liste.Count];
  var clip=sk.Clip("stab");
  for(int j=0;j<liste.Count;j++){
   var name=sk.mass.names[liste[j]];
   int k=clip.offset+7*nr[name.Substring(0,name.Length-2)+"_r"];
   var p=Daten.V(sk.mass.daten,k);var q=Daten.Q(sk.mass.daten,k+3);
   linksOrt[j]=new Vector3(-p.x,p.y,p.z);linksDreh[j]=new Quaternion(q.x,-q.y,-q.z,q.w);
  }
  werkstahl=Schmiedemetall("Schmied · Zange",new Color(.119f,.105f,.088f));
  schwarzstahl=Schmiedemetall("Schmied · Backen",new Color(.064f,.059f,.053f));
  warmstahl=Schmiedemetall("Schmied · Anlassfarbe",new Color(.175f,.071f,.031f));
  glueheisen=Schmiedemetall("Schmied · Glut",new Color(.317f,.113f,.039f));
  zangenNetz=BaueZange();eisenNetz=BaueFlacheisen();
  zange=Handwerk("Schmiedezange",zangenNetz,schwarzstahl,werkstahl,schwarzstahl);
  rohling=Handwerk("Rohling",eisenNetz,schwarzstahl,warmstahl,glueheisen);
  bahnHoehe=eisenNetz.bounds.max.y;
  BahnWaehlen();
  glutMitte=g.Szene(feuer,.87f);
  if(welt.satz.fires!=null)foreach(var e in welt.satz.fires){
   var p=e.Ort;
   if((new Vector2(p.x,-p.z)-feuer).sqrMagnitude<.01f){glutMitte=p;break;}
  }
 }
 Vector3 arbeitsVersatz,walzRichtung;
 float schlagGier=36;
 MeshCollider ambossBahn;
 bool Unterlage(Vector3 p,float genau){
  return ambossBahn&&ambossBahn.Raycast(new Ray(p+Vector3.up*.32f,Vector3.down),out var h,.64f)&&
    h.normal.y>.985f&&Abs(h.point.y-p.y)<genau;
 }
 bool bahnFrei;
 void BahnWaehlen(){
  // Den Arbeitsstreifen in den Achsen der festen Ambossplatte suchen. Der
  // zugewiesene Standplatz darf die Längsachse des Eisens nicht mitdrehen.
  bahnFrei=false;arbeitsVersatz=Vector3.zero;ambossBahn=null;
  var pa=new Vector3(amboss.x,ambossY,-amboss.y);
  var zum=new Vector3(amboss.x-amb.x,0,amb.y-amboss.y).normalized;
  if(!Physics.Raycast(pa+Vector3.up*.32f,Vector3.down,out var h,.64f,1<<27,QueryTriggerInteraction.Ignore)||
    !(ambossBahn=h.collider as MeshCollider)){
   notizen.Add("Ambossbahn fehlt, das Eisen bleibt angehoben");return;
  }
  bool Frei(Vector3 ziel,Vector3 laengs){
   var seite=Vector3.Cross(Vector3.up,laengs);
   // Der Vorschub und die Umstellung in der Pause überstreichen zusammen
   // -214 bis +193 mm. Beide Kanten zusätzlich um 3 mm absichern.
   for(int i=0;i<=52;i++)for(int j=-1;j<=1;j++){
    var p=ziel+laengs*Lerp(-.217f,.196f,i/52f)+seite*(j*(halbeBreite+.003f));
    if(!Unterlage(p,.003f))return false;
   }
   // Auch die beidseitigen Backen und Schenkel brauchen freien Durchgang.
   // Sie dürfen über die Kante der Platte hinausreichen.
   for(int i=0;i<=44;i++)for(int j=-2;j<=2;j++){
    var p=ziel-laengs*(.071f+i*.008f)+seite*(j*.026f);
    if(ambossBahn.Raycast(new Ray(p+Vector3.up*.32f,Vector3.down),out var k,.64f)&&k.point.y>p.y+.003f)return false;
   }
   return true;
  }
  bool Pruefen(Vector3 richtung,Vector3 d){
   if(Vector3.Dot(richtung,zum)<.78f||!Frei(pa+d,richtung))return false;
   walzRichtung=richtung;arbeitsVersatz=d;bahnFrei=true;
   notizen.Add("Freie Bahn für Flacheisen, Versatz m "+d.ToString("F4")+", Richtung "+richtung.ToString("F4"));return true;
  }
  // Orientierung der langen Platte in der Schmiedewacht, daneben der
  // Aufsatz. Jeder Vorschlag wird am geladenen Netz verifiziert.
  foreach(float winkel in new[]{42f,41f,40f,43f}){
   var achse=new Vector3(Cos(winkel*Deg2Rad),0,-Sin(winkel*Deg2Rad));
   foreach(float x in new[]{.224f,.218f,.229f,.210f})
    if(Pruefen(achse,new Vector3(x,0,-.007f)))return;
  }
  var quer=Vector3.Cross(Vector3.up,zum);
  foreach(float winkel in new[]{18f,24f,12f,6f,0f}){
   var achse=zum*Cos(winkel*Deg2Rad)+quer*Sin(winkel*Deg2Rad);
   foreach(float vor in new[]{.19f,.15f,.09f,0f})
    if(Pruefen(achse,zum*vor-quer*(vor*.38f)))return;
  }
  notizen.Add("Keine durchgehend freie Fläche für das Flacheisen, kein Schlag");
 }
 bool Eingetaucht(){
  if(!rohling||!rohling.gameObject.activeInHierarchy||!hatKuebel||!kuebelObj||
     !kuebelObj.activeInHierarchy||!kuebelNetz)return false;
  // Die Stirnfläche muss einschließlich oberer Ecken unter Wasser sein.
  // Der Inkreis des zehneckigen Kübels reicht an der Wasserlinie bis 190 mm.
  float y=kuebelNetz.bounds.max.y;
  for(int i=-1;i<=1;i+=2)for(int j=0;j<=1;j++){
   var p=kuebelObj.transform.InverseTransformPoint(rohling.TransformPoint(new Vector3(i*halbeBreite,j*staerke,laengeEisen)));
   if(p.y>y-.012f||p.y<y-.35f||p.x*p.x+p.z*p.z>.156f*.156f)return false;
  }
  return true;
 }
 // Für die Probe: Abstand der Eisenspitze von der Kübelmitte und Höhe über der Wasserlinie.
 public Vector2 EisenSpitze(){
  if(!rohling||!rohling.gameObject.activeInHierarchy||!kuebelObj||!kuebelNetz)return new Vector2(9,9);
  var p=kuebelObj.transform.InverseTransformPoint(rohling.TransformPoint(new Vector3(0,0,laengeEisen)));return new Vector2(Sqrt(p.x*p.x+p.z*p.z),p.y-kuebelNetz.bounds.max.y);
 }
 // Für die Probe: kleinste Höhe des Eisens über der Wasserlinie im Ring zwischen innen und außen; unendlich, wenn es dort nicht ist.
 public float EisenUeberRand(float innen,float aussen){
  float tief=float.PositiveInfinity;if(!rohling||!rohling.gameObject.activeInHierarchy||!kuebelObj||!kuebelNetz)return tief;
  for(int i=-1;i<=1;i++)for(int j=0;j<=48;j++){
   var p=kuebelObj.transform.InverseTransformPoint(rohling.TransformPoint(new Vector3(i*halbeBreite,0,laengeEisen*j/48f)));
   float r=Sqrt(p.x*p.x+p.z*p.z);if(r>innen&&r<aussen)tief=Min(tief,p.y-kuebelNetz.bounds.max.y);
  }
  return tief;
 }
 float tauchbeginn=-1;
 float Schmiedehitze(int z,float u){
  if(z!=5||u<tauchbeginn)tauchbeginn=-1;
  switch(z){
   case 0:return SmoothStep(0,1,(u-.32f)/3.45f);
   case 1:return Lerp(1,.93f,u/dauer[1]);
   case 2:return Lerp(.93f,.9f,u/dauer[2]);
   case 3:return Lerp(.9f,.61f,u/dauer[3]);
   case 4:return Lerp(.61f,.48f,u/dauer[4]);
   case 5:
    // Die Glut erlischt erst bei tatsächlich eingetauchter Stirnseite.
    if(tauchbeginn<0&&Eingetaucht())tauchbeginn=u;
    if(tauchbeginn<0)return Lerp(.48f,0,SmoothStep(0,1,(u-2.7f)/1.9f));
    return .48f*(1-SmoothStep(0,1,(u-tauchbeginn)/.36f));
   default:return 0;
  }
 }
 float Vorschub(int z,float u){
  const float anfang=.214f,schritt=.015f;
  if(z==4)return Lerp(anfang-(Schlaege-1)*schritt,.186f,SmoothStep(0,1,(u-.10f)/.62f));
  if(z!=3)return anfang;
  int i=FloorToInt(u/Hub);
  // Erst bei angehobenem Hammer schieben. Ab 40 % des Hubs ruht die Zange.
  float zug=SmoothStep(0,1,(Repeat(u,Hub)/Hub-.07f)/.33f);
  return anfang-schritt*Max(0,i-1+zug);
 }
 float AmEisen(int z,float u,float wA)=>!bahnFrei?0:z==4?1-SmoothStep(0,1,(u-.83f)/1.07f):wA;
 void Feuerbeuge(float feueranteil,float wasseranteil){
  float w=Max(feueranteil,wasseranteil);
  if(w<=0)return;
  sk.DreheUm(rumpf,Quaternion.Euler(32f*feueranteil+43f*wasseranteil,0,0));
  sk.DreheUm(nacken,Quaternion.Euler(6f*w,0,0));
  var d=new Vector3(0,-.045f*feueranteil-.172f*wasseranteil,.061f*feueranteil+.021f*wasseranteil);
  for(int i=1;i<sk.stelle.Length;i++)sk.stelle[i]+=d;
  Stand(beinL,d);Stand(beinR,d);
 }
 Vector3 Zangenarbeit(int z,float u,Vector3 fuss,Vector3 pa,float wA,float wF,Vector3 handFeuer,float wK,Vector3 wasser){
  var up=Vector3.up;KundenstueckWaehlen(z,u);
  if(!zange.gameObject.activeSelf){zange.gameObject.SetActive(true);rohling.gameObject.SetActive(true);}
  float weg=Vorschub(z,u);
  // Beim Transport bleibt die Unterkante über dem Aufsatz. Zuerst über
  // den geprüften Streifen führen, erst dann senkrecht absetzen. Auf dem
  // Rückweg in umgekehrter Reihenfolge anheben und zum Kübel schwenken.
  float tragen=Max(1.19f*skala,pa.y-fuss.y+backenTief+.203f);
  var tragegriff=fuss+up*tragen-rechts*(.274f*skala)+vorn*(.206f*skala);
  var griff=tragegriff;
  var q=Quaternion.LookRotation(vorn-rechts*.20f+up*.022f,up);
  if(bahnFrei&&(z==1||z==2)){
   // Am Endpunkt steht der vordere Tragpfosten im normalen Schwenkbogen.
   // Auf dem letzten geraden Stück mit der Hand vorausdrehen. Beim Absetzen
   // übernimmt die geprüfte Achse. Die Wegpunkte und Füße bleiben gleich.
   float vorlauf=z==2?1:SmoothStep(0,1,(u-dauer[1]+1.12f)/.77f);
   var zielachse=Quaternion.LookRotation(walzRichtung+up*.022f,up);
   q=Quaternion.Slerp(q,zielachse,.58f*vorlauf);
  }
  float auflage=AmEisen(z,u,wA);
  if(auflage>0){
   var fest=Quaternion.LookRotation(walzRichtung,up);
   var auf=pa-fest*(wurzelEisen+Vector3.forward*weg);
   float quer=SmoothStep(0,1,auflage/.59f);
   float senken=SmoothStep(0,1,(auflage-.59f)/.41f);
   griff=Vector3.Lerp(griff,auf+up*(.203f*(1-senken)),quer);
   q=Quaternion.Slerp(q,fest,quer);
  }else if(wF>0||wK>0){
   bool heizen=wF>0;
   float t=heizen?wF:wK;
   // Nur wenn der freie Kübelplatz auf der gegenüberliegenden Seite
   // liegt, den langen Rohling erst in der Höhe am Aufsatz vorbeischwenken.
   bool quer=!heizen&&Vector3.Dot(wasser-fuss,rechts)>0;
   if(quer){
    float drehen=SmoothStep(0,1,t/.43f);
    q=Quaternion.Slerp(q,Quaternion.LookRotation(vorn*.34f+rechts*.94f+up*.022f,up),drehen);
    griff+=vorn*(.066f*drehen);
    t=SmoothStep(0,1,(t-.43f)/.57f);
    // Der gerade Weg führte die Faust dicht an der linken Schulter vorbei.
    // Bogen vor dem Rumpf, vor dem Eintauchen ist er abgeschlossen.
    float bogen=SmoothStep(0,1,(wK-badZeit.x)/(badZeit.y-badZeit.x))-SmoothStep(0,1,(wK-badZeit.z)/(badZeit.w-badZeit.z));
    griff+=(vorn*badBogen.z+up*badBogen.y-rechts*badBogen.x)*(bogen*skala);
   }
   var ziel=heizen?glutMitte+up*(.093f-.036f*Sin(2*PI*u/1.7f))+vorn*(.065f*Sin(2*PI*u/1.7f)):wasser;
   var ende=wurzelEisen+up*(staerke*.5f)+Vector3.forward*(heizen?laengeEisen-.034f:laengeEisen);
   var richtung=ziel-(heizen?handFeuer:hof.figur.TransformPoint(sk.stelle[oberL]+up*sk.hoehe));
   // Beim Abschrecken ist der Abstand vom Handgelenk zur Spitze relevant.
   // Die Hand greift seitlich unter der Stielachse und dreht sich mit.
   var abHand=ende;
   if(!heizen)abHand+=Quaternion.LookRotation(Vector3.Cross(Vector3.forward,up),up)*fassungLinks*griffLinks*skala;
   var pose=Quaternion.FromToRotation(q*abHand,richtung)*q;
   // Unterarm und Zange lägen sonst in einer Linie und das Handgelenk knickte
   // über 80 Grad ab. Um die ruhende Spitze gedreht greift die Hand weiter vorn.
   if(quer)pose=Quaternion.AngleAxis(badGier*SmoothStep(0,1,(wK-badAb)/(1-badAb)),up)*pose;
   var soll=ziel-pose*ende;
   griff=Vector3.Lerp(griff,soll,t);q=Quaternion.Slerp(q,pose,t);
  }
  var axis=hof.figur.InverseTransformDirection(q*Vector3.forward).normalized;
  var hoch=hof.figur.InverseTransformDirection(q*up).normalized;
  var hand=Quaternion.LookRotation(Vector3.Cross(axis,hoch),hoch)*fassungLinks;
  Griffplan(linksPlan,linksZeit,z,u,out float rolle,out float lage);
  hand=Quaternion.AngleAxis(rolle,axis)*hand;
  var gelenk=Lokal(griff)-hand*griffLinks;
  sk.Kette(oberL,unterL,handL,gelenk,sk.stelle[oberL]+Ellbogen(-1,lage),1);
  sk.DreheUm(handL,hand*Quaternion.Inverse(sk.drehung[handL]));
  for(int j=0;j<linksFinger.Length;j++){
   int i=linksFinger[j],p=sk.mass.parent[i];
   sk.stelle[i]=sk.stelle[p]+sk.drehung[p]*linksOrt[j];
   sk.drehung[i]=sk.drehung[p]*linksDreh[j];
  }
  // Den real gelösten Griff verwenden. Bei zu kurzer Reichweite bleibt die
  // Lücke unter dem Eisen im Prüflauf messbar. Die Zange löst sich nie von der Hand.
  var pin=sk.stelle[handL]+sk.drehung[handL]*griffLinks+up*sk.hoehe;
  zange.SetPositionAndRotation(hof.figur.TransformPoint(pin),q);
  rohling.SetPositionAndRotation(zange.TransformPoint(wurzelEisen),q);
  // Jagdmetall begrenzt die Emission auf .75 pro Kanal. Die Spitze geht
  // von hellem Orange über Rot bis zum dunklen Eisen. Der Zangengriff
  // bleibt kühl, die kurze Übergangszone glimmt deutlich schwächer.
  float hitze=Schmiedehitze(z,u),quadrat=hitze*hitze;
  var glut=new Color(.742f*hitze,.437f*quadrat*hitze+.085f*quadrat,.096f*quadrat*quadrat);
  var kalt=new Color(.064f,.059f,.053f);
  glueheisen.SetColor("_Color",Color.Lerp(kalt,new Color(.42f,.177f,.047f),hitze));
  glueheisen.SetColor("_EmissionColor",glut);
  warmstahl.SetColor("_Color",Color.Lerp(kalt,new Color(.175f,.071f,.031f),hitze));
  warmstahl.SetColor("_EmissionColor",glut*.29f);
  return rohling.TransformPoint(new Vector3(0,bahnHoehe,weg));
 }
 bool Schlagstelle(out Vector3 stelle){
  // Die gezeichnete Schlagplatte muss das obere Flacheisen erreichen. Ein
  // bloßer Termin im Zyklus erzeugt weder Klirren noch Licht.
  stelle=Vector3.zero;
  if(!bahnFrei||!rohling||!rohling.gameObject.activeInHierarchy||!hammer||!hammer.gameObject.activeInHierarchy)return false;
  var punkt=hammer.TransformPoint(new Vector3(0,Stielmass*Hammermass,(Bahnmitte+Bahndicke)*Hammermass));
  var p=rohling.InverseTransformPoint(punkt);
  if(Abs(p.x)>halbeBreite-.002f||p.z<.049f||p.z>laengeEisen||Abs(p.y-bahnHoehe)>.004f)return false;
  if(Vector3.Dot(hammer.forward,rohling.up)>-.995f)return false;
  if(!Unterlage(rohling.TransformPoint(new Vector3(p.x,0,p.z)),.004f))return false;
  // Nach dem Lösen der Ketten auch die Enden wirklich prüfen. Ausweichen
  // oder fehlende Reichweite dürfen keinen Schlag in die Luft auslösen.
  for(int i=0;i<=4;i++)for(int j=-1;j<=1;j+=2){
   if(!Unterlage(rohling.TransformPoint(new Vector3(j*halbeBreite,0,i*(laengeEisen*.25f))),.004f))return false;
  }
  p.y=bahnHoehe;stelle=rohling.TransformPoint(p);
  return true;
 }
 void ZangeWeglegen(){
  if(zange&&zange.gameObject.activeSelf)zange.gameObject.SetActive(false);
  if(rohling&&rohling.gameObject.activeSelf)rohling.gameObject.SetActive(false);
 }
 void ZangeAblegen(){
  ZangeWeglegen();KundenstueckAblegen();
  if(zange)Daten.Entferne(zange.gameObject);
  if(rohling)Daten.Entferne(rohling.gameObject);
  if(zangenNetz)Daten.Entferne(zangenNetz);
  if(eisenNetz)Daten.Entferne(eisenNetz);
  if(werkstahl)Daten.Entferne(werkstahl);
  if(schwarzstahl)Daten.Entferne(schwarzstahl);
  if(warmstahl)Daten.Entferne(warmstahl);
  if(glueheisen)Daten.Entferne(glueheisen);
  zange=rohling=null;zangenNetz=eisenNetz=null;
  werkstahl=schwarzstahl=warmstahl=glueheisen=null;
 }
}
}
