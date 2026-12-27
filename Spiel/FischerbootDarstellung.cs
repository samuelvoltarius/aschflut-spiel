using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aschflut {
// Reine Darstellung: prozedurales Holzboot aus Klinkerplanken, Spanten, Baenken,
// Rudern mit Drehung um die Dolle, Netz, Korb sowie Sitz- und Handankern.
// Die Simulation kennt diese Klasse nicht; sie liest nur den Fischerboot-Zustand.
public sealed partial class FischerbootDarstellung : IDisposable {
 const float Boden=-.32f;
 static readonly float[] ZS={-2.10f,-1.72f,-1.05f,-.25f,.55f,1.30f,1.82f,2.10f};
 static readonly float[] OBEN={.055f,.30f,.56f,.72f,.75f,.72f,.66f,.58f};
 static readonly float[] UNTEN={.015f,.10f,.27f,.40f,.42f,.40f,.37f,.34f};
 static readonly float[] BANKZ={-.85f,.70f,1.35f};
 static readonly float[] BANKBREIT={.480f,.625f,.597f};

 readonly Fischerboot boot;
 readonly GameObject wurzel;
 GameObject netzWelt,gerolltesNetz,korb,korbFuellung;
 readonly Transform[] ruder=new Transform[2];
 readonly Transform[] handanker=new Transform[2];
 readonly Transform[] schaft=new Transform[2],blatt=new Transform[2],griff=new Transform[2];
 const float DollenOrt=-.310f;
 readonly Transform[] dolle=new Transform[2],halter=new Transform[2];
 Transform ersteBank;
 internal Transform Ruderbank {get;private set;}
 internal Transform FussSpant {get;private set;}
 internal Vector3 FussSpantRuhe=>new Vector3(0f,Boden+.035f,.100f);
 internal Transform Griff(int i)=>griff[i];
 internal bool FischerBesetzt;
 internal float Schlagphase=>boot.RuderPhase;
 internal float Schlaganteil {get;private set;}
 float letzteZeit=-1f,antrieb,letztePhase;bool rudertVonHand;
 bool warBesetzt;
 readonly Transform sitzAnker;
 readonly Material rumpf,planke,holz,dunkel,netzStoff,korbStoff,eisen;
 readonly List<UnityEngine.Object> besitz=new List<UnityEngine.Object>();
 bool disposed;

 public int SpantAnzahl{get;private set;}
 public int KlinkerplankenAnzahl{get;private set;}
 public int BaenkeAnzahl{get;private set;}
 public int RuderAnzahl{get;private set;}
 public float RuderDrehung{get;private set;}
 public GameObject Wurzel=>wurzel;
 public Transform SitzAnker=>sitzAnker;
 public Transform HandAnkerLinks=>handanker[0];
 public Transform HandAnkerRechts=>handanker[1];
 public Vector3 Sitzposition=>sitzAnker!=null?sitzAnker.position:Vector3.zero;
 public Vector3 HandpositionLinks=>handanker[0]!=null?handanker[0].position:Vector3.zero;
 public Vector3 HandpositionRechts=>handanker[1]!=null?handanker[1].position:Vector3.zero;
 public bool NetzSichtbar=>netzWelt!=null&&netzWelt.activeSelf;
 public bool GerolltesNetzSichtbar=>gerolltesNetz!=null&&gerolltesNetz.activeSelf;
 public bool KorbSichtbar=>korb!=null&&korb.activeInHierarchy;

 public FischerbootDarstellung(Fischerboot boot,Transform eltern=null,Material rumpfVorlage=null,
   Material holzVorlage=null,Material netzVorlage=null){
  if(boot==null)throw new ArgumentNullException(nameof(boot));
  this.boot=boot;
  rumpf=Stoff("Fischerboot · dunkler Rumpf",new Color(.09f,.055f,.032f),rumpfVorlage);
  planke=Stoff("Fischerboot · Klinkerplanke",new Color(.184f,.087f,.038f),holzVorlage);
  holz=Stoff("Fischerboot · Sitzholz",new Color(.290f,.148f,.061f),holzVorlage);
  dunkel=Stoff("Fischerboot · Spant",new Color(.063f,.032f,.015f),holzVorlage);
  netzStoff=Stoff("Fischerboot · Netz",new Color(.051f,.096f,.078f),netzVorlage);
  korbStoff=Stoff("Fischerboot · Korb",new Color(.400f,.227f,.092f),holzVorlage);
  eisen=Stoff("Fischerboot · Dolle",new Color(.12f,.12f,.13f),null);

  wurzel=new GameObject("Fischerboot");wurzel.layer=28;
  if(eltern!=null)wurzel.transform.SetParent(eltern,false);
  besitz.Add(wurzel);

  BaueRumpf();
  Plankennahte();
  BaueSpanten();
  BaueBaenke();
  BaueRuder();
  BaueNetzUndKorb();
  sitzAnker=Leer("Sitzanker",wurzel.transform,new Vector3(0f,.175f,.70f)).transform;
  Aktualisieren();
 }

 Material Stoff(string name,Color farbe,Material vorlage){
  Material m=null;
  if(vorlage!=null){m=new Material(vorlage);m.name=name;}
  else if(name!="Fischerboot · Dolle"){
   m=new Material(Daten.Effekt("WegHolz"));
   m.SetVector("_Dye",new Vector4(farbe.r,farbe.g,farbe.b,1));
  }else{
   Shader sh=Shader.Find("Standard");
   if(sh==null)sh=Shader.Find("Unlit/Color");
   if(sh==null)sh=Shader.Find("Sprites/Default");
   if(sh==null){try{sh=Daten.Effekt("Kammer");}catch(Exception){}}
   if(sh!=null)m=new Material(sh);
  }
  if(m!=null){
   m.name=name;
   if(m.HasProperty("_Color"))m.color=farbe;
   besitz.Add(m);
  }
  return m;
 }

 GameObject Teil(string name,PrimitiveType typ,Transform parent,Vector3 pos,Vector3 skala,Material mat,Vector3? drehung=null){
  var go=GameObject.CreatePrimitive(typ);go.name=name;go.layer=28;go.transform.SetParent(parent,false);
  go.transform.localPosition=pos;go.transform.localScale=skala;
  if(drehung.HasValue)go.transform.localRotation=Quaternion.Euler(drehung.Value);
  var r=go.GetComponent<Renderer>();if(r!=null&&mat!=null)r.sharedMaterial=mat;
  var c=go.GetComponent<Collider>();if(c!=null)Daten.Entferne(c);
  return go;
 }

 GameObject Leer(string name,Transform parent,Vector3 pos){
  var go=new GameObject(name);go.layer=28;
  if(parent!=null)go.transform.SetParent(parent,false);
  go.transform.localPosition=pos;
  return go;
 }

 GameObject NetzTeil(string name,Transform parent,Mesh mesh,Material mat){
  var go=new GameObject(name);go.layer=28;go.transform.SetParent(parent,false);
  go.AddComponent<MeshFilter>().sharedMesh=mesh;
  var mr=go.AddComponent<MeshRenderer>();if(mat!=null)mr.sharedMaterial=mat;
  return go;
 }

 // Pro Fläche eigene Normale und Holzrichtung. Kein zweites, rückwärts
 // auf dieselben Punkte gezeichnetes Dreieck. Außen- und Innenhaut besitzen
 // getrennte Kanten und treffen an den massiven oberen Stirnflächen zusammen.
 void BaueRumpf(){
  var innen=holz;var zwischen=planke;var boden=planke;
  var v=new List<Vector3>();var ix=new List<int>();var uv=new List<Vector2>();
  int ende=ZS.Length-1;
  Vector3 Punkt(int n,int s,float anteil,bool innenSeite){
   float z=ZS[n];
   float x=Mathf.Lerp(UNTEN[n],OBEN[n],anteil);
   if(innenSeite){
    x=Mathf.Max(.006f,x-.024f);
    if(n==0)z+=.026f;else if(n==ende)z-=.026f;
   }
   return new Vector3(s*x,Mathf.Lerp(innenSeite?Boden:Boden-.028f,.26f,anteil),z);
  }
  void Brett(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool umkehren){
   int i=v.Count;
   v.Add(a);v.Add(b);v.Add(c);v.Add(d);
   float quer=(a-b).magnitude*2.7f,lang=(d-a).magnitude*1.8f;
   float start=a.z*1.8f,faser=a.y*1.32f+a.x*.33f;
   uv.Add(new Vector2(start,faser));uv.Add(new Vector2(start,faser+quer));
   uv.Add(new Vector2(start+lang,faser+quer));uv.Add(new Vector2(start+lang,faser));
   ix.Add(i);ix.Add(umkehren?i+2:i+1);ix.Add(umkehren?i+1:i+2);
   ix.Add(i);ix.Add(umkehren?i+3:i+2);ix.Add(umkehren?i+2:i+3);
  }
  GameObject Fertig(string text,Material stoff){
   var m=new Mesh{name=text};
   m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateBounds();
   besitz.Add(m);v.Clear();uv.Clear();ix.Clear();
   return NetzTeil(text,wurzel.transform,m,stoff);
  }
  // Außen- und Innenbretter, Boden sowie Heck und Bug teilen exakt
  // dieselben Querschnitte. So entsteht auch in den Ecken kein Spalt.
  for(int seite=0;seite<2;seite++){
   bool innerhalb=seite==1;
   for(int i=0;i<4;i++){
    float u=.25f*i,o=.25f*(i+1);
    for(int s=-1;s<=1;s+=2){
     for(int j=0;j<ende;j++)
      Brett(Punkt(j,s,u,innerhalb),Punkt(j,s,o,innerhalb),
            Punkt(j+1,s,o,innerhalb),Punkt(j+1,s,u,innerhalb),(s<0)!=innerhalb);
     int n=s<0?0:ende;
     Brett(Punkt(n,-1,u,innerhalb),Punkt(n,1,u,innerhalb),
           Punkt(n,1,o,innerhalb),Punkt(n,-1,o,innerhalb),(s<0)!=innerhalb);
    }
    if(innerhalb)Fertig("Innenplanke "+(i+1),i%2==0?innen:zwischen);
    else {Fertig("Klinkerplanke "+(i+1),i<2?rumpf:planke);KlinkerplankenAnzahl++;}
   }
   for(int j=0;j<ende;j++)
    Brett(Punkt(j,-1,0,innerhalb),Punkt(j,1,0,innerhalb),
          Punkt(j+1,1,0,innerhalb),Punkt(j+1,-1,0,innerhalb),innerhalb);
   Fertig(innerhalb?"Innenboden":"Rumpf dunkel",innerhalb?boden:rumpf);
  }
  for(int s=-1;s<=1;s+=2){
   for(int j=0;j<ende;j++)
    Brett(Punkt(j,s,1,false),Punkt(j,s,1,true),Punkt(j+1,s,1,true),Punkt(j+1,s,1,false),s<0);
   int n=s<0?0:ende;
   Brett(Punkt(n,-1,1,false),Punkt(n,1,1,false),Punkt(n,1,1,true),Punkt(n,-1,1,true),s<0);
  }
  Fertig("Bordkante",innen);
  Teil("Kiel",PrimitiveType.Cube,wurzel.transform,new Vector3(0f,Boden-.02f,0f),new Vector3(.045f,.06f,4.15f),dunkel);
  Teil("Steven",PrimitiveType.Cube,wurzel.transform,new Vector3(0f,.02f,-2.06f),new Vector3(.07f,.58f,.10f),dunkel,new Vector3(-12f,0f,0f));
  for(int s=-1;s<=1;s+=2)for(int j=0;j<ende;j++){
   var a=Punkt(j,s,1,false);var b=Punkt(j+1,s,1,false);
   var p=(a+b)*.5f+new Vector3(-s*.011f,.013f,0);
   var schiene=Teil("Decksrand "+(s<0?"Backbord ":"Steuerbord ")+j,PrimitiveType.Cube,wurzel.transform,
      p,new Vector3(.053f,.045f,(b-a).magnitude+.012f),dunkel);
   schiene.transform.localRotation=Quaternion.LookRotation(b-a,Vector3.up);
  }
  // Der See ist eine durchgehende Fläche. Nach dem undurchsichtigen
  // Innenraum, unmittelbar vor Uferglas (2780), nur die Tiefe schreiben.
  // Das Wasser bleibt so draußen. Kein Farbauftrag, Schatten oder Collider.
  for(int j=0;j<ende;j++)
   Brett(Punkt(j,-1,.925f,true),Punkt(j,1,.925f,true),
         Punkt(j+1,1,.925f,true),Punkt(j+1,-1,.925f,true),true);
  var sperre=new Material(Daten.Effekt("Figur")){name="Fischerboot · Wassertiefe",renderQueue=2779};
  sperre.SetInt("_Art",12);
  sperre.SetInt("_Src",(int)UnityEngine.Rendering.BlendMode.Zero);
  sperre.SetInt("_Dst",(int)UnityEngine.Rendering.BlendMode.One);
  sperre.SetFloat("_ZWrite",1f);besitz.Add(sperre);
  var deckung=Fertig("Wassergrenze innen",sperre).GetComponent<MeshRenderer>();
  deckung.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;deckung.receiveShadows=false;
 }
 void BaueSpanten(){
  for(int n=1;n<ZS.Length-1;n++){
   float z=ZS[n],u=UNTEN[n],o=OBEN[n];
   Teil("Spant "+n+" Boden",PrimitiveType.Cube,wurzel.transform,new Vector3(0f,Boden+.035f,z),new Vector3(Mathf.Max(.12f,2f*u*.92f),.04f,.075f),dunkel);
   for(int s=-1;s<=1;s+=2){
    var a=new Vector3(s*(u-.036f),Boden+.030f,z);
    var b=new Vector3(s*(o-.051f),.244f,z);
    var ribbe=Teil("Spant "+n+(s<0?" Backbord":" Steuerbord"),PrimitiveType.Cube,wurzel.transform,
       (a+b)*.5f,new Vector3(.043f,(b-a).magnitude,.069f),dunkel);
    ribbe.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
   }
   SpantAnzahl++;
  }
 }
 void BaueBaenke(){
  FussSpant=Teil("Fischer Fußbrett",PrimitiveType.Cube,wurzel.transform,
    FussSpantRuhe,new Vector3(.740f,.040f,.075f),dunkel).transform;
  FussSpant.gameObject.SetActive(false);
  for(int i=0;i<3;i++){
   var bank=Teil("Bank "+(i+1),PrimitiveType.Cube,wurzel.transform,new Vector3(0f,.115f,BANKZ[i]),
      new Vector3(BANKBREIT[i]*2f,.055f,.28f),holz);
   if(i==0)ersteBank=bank.transform;
   if(i==1)Ruderbank=bank.transform;
   BaenkeAnzahl++;
  }
 }

 void BaueRuder(){
  for(int i=0;i<2;i++){
   int seite=i==0?-1:1;
   string sn=seite<0?"Backbord":"Steuerbord";
   // Zwei gedrechselte Holzpflöcke im Eisenschuh, dazwischen liegt der Riemen.
   dolle[i]=Leer("Dolle "+sn,wurzel.transform,new Vector3(seite*.80f,.31f,.15f)).transform;
   Teil("Dollenschuh",PrimitiveType.Cube,dolle[i],new Vector3(0,-.012f,0),new Vector3(.052f,.012f,.165f),eisen);
   for(int k=-1;k<=1;k+=2){Teil("Dollenpflock",PrimitiveType.Cylinder,dolle[i],new Vector3(0,.052f,k*.052f),new Vector3(.030f,.076f,.030f),holz);Teil("Dollenkopf",PrimitiveType.Sphere,dolle[i],new Vector3(0,.128f,k*.052f),new Vector3(.037f,.024f,.037f),holz);}
   halter[i]=Teil("Dollenfuß "+sn,PrimitiveType.Cube,wurzel.transform,new Vector3(seite*.75f,.279f,DollenOrt),new Vector3(.168f,.040f,.156f),dunkel).transform;
   halter[i].gameObject.SetActive(false);
   var pivot=Leer("Ruder "+sn,wurzel.transform,new Vector3(seite*.80f,.33f,.15f));
   schaft[i]=Teil("Ruderschaft",PrimitiveType.Cube,pivot.transform,new Vector3(seite*.55f,0f,0f),new Vector3(2.0f,.055f,.065f),holz).transform;
   blatt[i]=Teil("Ruderblatt",PrimitiveType.Cube,pivot.transform,new Vector3(seite*1.36f,0f,0f),new Vector3(.52f,.03f,.17f),planke).transform;
   griff[i]=Teil("Rudergriff",PrimitiveType.Cylinder,pivot.transform,new Vector3(-seite*.34f,0f,0f),new Vector3(.075f,.13f,.075f),dunkel,new Vector3(0f,0f,90f)).transform;
   handanker[i]=Leer("Handanker "+(seite<0?"links":"rechts"),pivot.transform,new Vector3(-seite*.42f,0f,0f)).transform;
   ruder[i]=pivot.transform;
   RuderAnzahl++;
  }
  SetzeRuder(0f,0f);
 }

 // Alle statischen Kleinteile einer Baugruppe teilen ein Netz. Je
 // verwendeter Oberfläche entsteht ein Teilnetz statt eines Objekts pro Faden.
 sealed class Handarbeit {
  readonly List<Vector3> punkte=new List<Vector3>();
  readonly List<Vector2> uv=new List<Vector2>();
  readonly List<Material> stoff=new List<Material>();
  readonly List<List<int>> flaechen=new List<List<int>>();
  List<int> Fach(Material m){
   int i=stoff.IndexOf(m);if(i>=0)return flaechen[i];
   stoff.Add(m);var neu=new List<int>();flaechen.Add(neu);return neu;
  }
  static void Feld(List<int> f,int a,int b,int c,int d){
   f.Add(a);f.Add(b);f.Add(c);f.Add(a);f.Add(c);f.Add(d);
  }
  public void Brett(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
   int i=punkte.Count;
   punkte.Add(a);punkte.Add(b);punkte.Add(c);punkte.Add(d);
   float quer=(a-b).magnitude,lang=(a-d).magnitude;
   uv.Add(Vector2.zero);uv.Add(new Vector2(0,quer));
   uv.Add(new Vector2(lang,quer));uv.Add(new Vector2(lang,0));
   Feld(Fach(m),i,i+1,i+2,i+3);
  }
  public void Rund(Material m,int reihen,int n,Func<int,float,Vector3> punkt,bool geschlossen=false){
   var f=Fach(m);int anfang=punkte.Count;
   for(int j=0;j<reihen;j++)for(int k=0;k<n;k++){
    float u=k/(float)n;
    punkte.Add(punkt(j,2*Mathf.PI*u));
    uv.Add(new Vector2(j*.037f,u*.062f));
   }
   for(int j=0;j<(geschlossen?reihen:reihen-1);j++){
    int a=anfang+j*n,b=anfang+(j+1)%reihen*n;
    for(int k=0;k<n;k++){
     int l=(k+1)%n;Feld(f,a+k,b+k,b+l,a+l);
    }
   }
  }
  public void Schnur(Material m,int n,int kanten,float radius,Func<float,Vector3> lauf,Vector3 bezug,bool ring=false){
   var mitte=new Vector3[n];var x=new Vector3[n];var z=new Vector3[n];
   for(int j=0;j<n;j++)mitte[j]=lauf(j/(float)(ring?n:n-1));
   for(int j=0;j<n;j++){
    int a=ring?(j+n-1)%n:Mathf.Max(0,j-1);
    int b=ring?(j+1)%n:Mathf.Min(n-1,j+1);
    var d=(mitte[b]-mitte[a]).normalized;
    x[j]=Vector3.Cross(d,bezug);
    if(x[j].sqrMagnitude<.0001f)x[j]=Vector3.Cross(d,Vector3.forward);
    x[j]=x[j].normalized;z[j]=Vector3.Cross(x[j],d);
   }
   Rund(m,n,kanten,(j,w)=>mitte[j]+radius*(x[j]*Mathf.Cos(w)+z[j]*Mathf.Sin(w)),ring);
  }
  public GameObject Bauen(FischerbootDarstellung schiff,string name,Transform eltern){
   var m=new Mesh{name=name};schiff.besitz.Add(m);
   m.SetVertices(punkte);m.SetUVs(0,uv);m.subMeshCount=stoff.Count;
   for(int i=0;i<stoff.Count;i++)m.SetTriangles(flaechen[i],i,false);
   m.RecalculateNormals();m.RecalculateBounds();
   var go=schiff.NetzTeil(name,eltern,m,stoff[0]);
   go.GetComponent<MeshRenderer>().sharedMaterials=stoff.ToArray();return go;
  }
 }

 void Plankennahte(){
  var details=new Handarbeit();
  // Sieben schmale Bodenfugen folgen dem sich verjüngenden Kielraum.
  for(int n=-3;n<=3;n++)for(int j=2;j<ZS.Length-1;j++){
   Vector3 Bodenpunkt(int i,float d)=>new Vector3(n*(UNTEN[i]-.033f)*.244f+d,Boden+.0008f,ZS[i]);
   details.Brett(dunkel,Bodenpunkt(j-1,-.002f),Bodenpunkt(j,-.002f),
      Bodenpunkt(j,.002f),Bodenpunkt(j-1,.002f));
  }
  // Innen wie außen sitzen die Schattenfugen auf der vorhandenen Schale.
  for(int s=-1;s<=1;s+=2)for(int lage=1;lage<4;lage++)for(int k=0;k<2;k++){
   bool innen=k==1;float t=lage*.25f;
   Vector3 P(int j,float schritt){
    float u=t+schritt;
    float x=Mathf.Lerp(UNTEN[j],OBEN[j],u)+(innen?-.0258f:.0018f);
    float y=Mathf.Lerp(innen?Boden:Boden-.028f,.26f,u);
    return new Vector3(s*x,y,ZS[j]);
   }
   for(int j=1;j<ZS.Length-2;j++){
    var a=P(j,-.006f);var b=P(j,.006f);var c=P(j+1,.006f);var d=P(j+1,-.006f);
    if((s<0)!=innen)details.Brett(dunkel,d,c,b,a);else details.Brett(dunkel,a,b,c,d);
   }
  }
  // Holzdübel auf den Enden der Sitzbretter, außerhalb der Sitzfläche.
  for(int j=0;j<3;j++)for(int s=-1;s<=1;s+=2)for(int h=-1;h<=1;h+=2){
   var mitte=new Vector3(s*(BANKBREIT[j]-.052f),.1429f,BANKZ[j]+h*.076f);
   details.Rund(dunkel,2,7,(i,w)=>mitte+(i==0?.009f:.0006f)*new Vector3(Mathf.Cos(w),0,Mathf.Sin(w)));
  }
  details.Bauen(this,"Kalfaterung und Holzdübel",wurzel.transform);
 }

 void BaueFlechtkorb(){
  var k=new Handarbeit();
  // Ovale Grundplatte und zurückgesetzter Innenrand hinter den Ruten.
  k.Rund(dunkel,5,24,(j,w)=>{
   float h=j==0?.007f:j==1?.009f:j==2?.207f:j==3?.020f:.019f;
   float x=j==0||j==4?.001f:j==2?.182f:j==3?.143f:.148f;
   return new Vector3(x*Mathf.Cos(w),h,x*.73f*Mathf.Sin(w));
  });
  Vector3 Rippe(float w,float y,float flecht){
   float p=Mathf.Clamp01(y/.21f);
   return new Vector3((.150f+p*.039f+flecht)*Mathf.Cos(w),y,(.110f+p*.029f+flecht)*Mathf.Sin(w));
  }
  for(int j=0;j<16;j++){
   float w=j*2*Mathf.PI/16f;
   k.Schnur(holz,4,4,.006f,u=>Rippe(w,.008f+u*.205f,.004f),Vector3.right);
  }
  for(int i=0;i<10;i++){
   float y=.020f+.019f*i;float wechsel=(i&1)==0?1f:-1f;
   k.Schnur(i%3==0?holz:korbStoff,32,4,.0084f,u=>{
    float w=2*Mathf.PI*u;
    return Rippe(w,y+.0018f*Mathf.Sin(3*w),.005f+wechsel*.006f*Mathf.Cos(8*w));
   },Vector3.up,true);
  }
  for(int i=0;i<2;i++){
   float y=.204f+.013f*i;
   k.Schnur(i==0?planke:korbStoff,32,5,.0085f,u=>Rippe(2*Mathf.PI*u,y,.005f),Vector3.up,true);
  }
  for(int h=-1;h<=1;h+=2){
   float v=h*.0051f;
   k.Schnur(h<0?planke:korbStoff,19,5,.0067f,u=>new Vector3(-.193f*Mathf.Cos(Mathf.PI*u),
       .195f+.123f*Mathf.Sin(Mathf.PI*u),v+.017f*Mathf.Sin(Mathf.PI*u)),Vector3.forward);
  }
  korb=k.Bauen(this,"Korb",wurzel.transform);
  korb.transform.localPosition=new Vector3(-.249f,.1425f,BANKZ[1]);
  // Die Füllung erscheint nur bei echtem Fang im vorhandenen Bootszustand.
  var fang=new Handarbeit();
  for(int i=0;i<3;i++){
   int s=(i&1)==0?1:-1;float z=(i-1)*.059f;
   fang.Rund(i==1?eisen:netzStoff,8,7,(j,w)=>{
    float t=j/7f;
    float r=.002f+.027f*Mathf.Pow(Mathf.Max(0f,Mathf.Sin(Mathf.PI*t)),.73f);
    return new Vector3((t-.5f)*.213f,.023f*i+r*Mathf.Cos(w),z-r*.75f*Mathf.Sin(w));
   });
   var a=new Vector3(s*.100f,i*.023f,z);
   fang.Brett(netzStoff,a+new Vector3(0,.009f,0),a+new Vector3(s*.045f,.021f,0),
      a+new Vector3(s*.045f,-.020f,0),a+new Vector3(0,-.009f,0));
  }
  korbFuellung=fang.Bauen(this,"Korbfuellung",korb.transform);
  korbFuellung.SetActive(false);
 }
 void Schwimmer(Handarbeit netz,Vector3 mitte,float mass){
  // Korkspindel mit eingeschnürten Enden und zwei sichtbaren Bindungen.
  netz.Rund(korbStoff,7,8,(i,w)=>{
   float u=i/6f;
   float r=mass*(.005f+.027f*Mathf.Sin(Mathf.PI*u));
   return mitte+new Vector3((u-.5f)*mass*.119f,r*Mathf.Cos(w),-r*Mathf.Sin(w));
  });
  for(int s=-1;s<=1;s+=2){
   float x=s*.029f*mass;
   netz.Schnur(dunkel,8,4,.0032f*mass,u=>{
    float w=u*2*Mathf.PI;
    return mitte+new Vector3(x,.024f*mass*Mathf.Cos(w),.024f*mass*Mathf.Sin(w));
   },Vector3.right,true);
  }
 }

 void BaueNetzUndKorb(){
  BaueFlechtkorb();
  var rolle=new Handarbeit();
  // Netzrolle mit gekreuzten Maschen und zwei äußeren Tauwicklungen.
  Vector3 Wicklung(float x,float w,float r)=>new Vector3(x,.063f+r*Mathf.Cos(w),.067f+r*Mathf.Sin(w));
  rolle.Rund(netzStoff,8,14,(j,w)=>{
   float t=j/7f;
   return Wicklung((t-.5f)*.359f,-w,j==0||j==7?.015f:.054f+.003f*Mathf.Sin(Mathf.PI*t));
  });
  for(int j=0;j<4;j++)for(int s=-1;s<=1;s+=2){
   float start=j*Mathf.PI*.5f,steigung=s*4f*Mathf.PI;
   rolle.Schnur(dunkel,27,3,.0021f,u=>Wicklung((u-.5f)*.274f,start+u*steigung,.057f),Vector3.right);
  }
  for(int h=-1;h<=1;h+=2){
   float x=h*.121f;
   rolle.Schnur(korbStoff,28,5,.0051f,u=>Wicklung(x+.018f*(u-.5f),u*4*Mathf.PI,.061f),Vector3.right);
  }
  // Ein einziges Tau steigt in fünf Windungen an und endet am vorderen Rand.
  rolle.Schnur(korbStoff,106,5,.0071f,u=>{
    float w=10*Mathf.PI*u;
    return new Vector3((.157f-.075f*u)*Mathf.Cos(w),.009f+.057f*u,
       -.070f+(.054f-.026f*u)*Mathf.Sin(w));
  },Vector3.up);
  rolle.Schnur(holz,15,5,.0067f,u=>new Vector3(.157f+.036f*Mathf.Sin(3.75f*u),
    .009f-.088f*Mathf.SmoothStep(0,1,(u-.45f)/.55f),-.070f-.118f*Mathf.Sin(u*1.6f)),Vector3.right);
  rolle.Schnur(planke,9,4,.0038f,u=>new Vector3(.334f*(u-.5f),.124f,.043f),Vector3.up);
  for(int j=0;j<4;j++)Schwimmer(rolle,new Vector3((j-1.5f)*.085f,.124f,.043f),.625f);
  gerolltesNetz=rolle.Bauen(this,"Netz gerollt",wurzel.transform);
  gerolltesNetz.transform.localPosition=new Vector3(.231f,.1425f,BANKZ[2]);

  // Die ausgelegte Leine bleibt in der vorhandenen weltfesten Netzgruppe.
  // Zwischen den Schwimmern hängt das Netz bogenförmig durch.
  netzWelt=Leer("Fischerboot Netz",null,Vector3.zero);besitz.Add(netzWelt);
  var netz=new Handarbeit();
  Vector3 Knoten(float x,int reihe){
   float spann=Mathf.Sin(Mathf.PI*(x+1.44f)/.72f);
   float tiefe=.017f-.089f*reihe-.027f*spann*spann;
   return new Vector3(x,tiefe,.019f*Mathf.Sin(x*3.1f)*reihe);
  }
  for(int j=0;j<5;j++)Schwimmer(netz,Knoten(-1.44f+.72f*j,0),1.1f);
  netz.Schnur(korbStoff,41,5,.0071f,u=>Knoten(2.88f*u-1.44f,0),Vector3.up);
  netz.Schnur(netzStoff,21,4,.0052f,u=>Knoten(2.88f*u-1.44f,4),Vector3.up);
  for(int j=0;j<16;j++)for(int s=-1;s<=1;s+=2){
   float x=(j-7.5f)*.18f;int seite=s;
   netz.Schnur(netzStoff,5,3,.0033f,u=>{
    int i=Mathf.RoundToInt(4*u);
    return Knoten(x+seite*((i&1)==0?-.09f:.09f),i);
   },Vector3.forward);
  }
  netz.Bauen(this,"Gewirktes Fangnetz",netzWelt.transform);
  netzWelt.SetActive(false);
 }

 // Eigenes Riemenpaar nur für den Fischer im Fischdienst. Kein Einfluss auf
 // Fahrt, Schlagzeit, Spielerboot oder die anderweitig verwendete Darstellung.
 void Ruderplatz(bool fischer){
  // Bank 2 steht beim Skullen an der vorderen Bankposition. Die beiden
  // vorhandenen Sitze behalten an jeder Stelle die zum Rumpf passende Breite.
  int a=fischer?1:0,b=1-a;
  ersteBank.localPosition=new Vector3(0f,.115f,BANKZ[a]);
  ersteBank.localScale=new Vector3(BANKBREIT[a]*2f,.055f,.28f);
  Ruderbank.localPosition=new Vector3(0f,.115f,BANKZ[b]);
  Ruderbank.localScale=new Vector3(BANKBREIT[b]*2f,.055f,.28f);
  sitzAnker.localPosition=new Vector3(0f,.175f,BANKZ[b]);
  FussSpant.gameObject.SetActive(fischer);FussSpant.localPosition=FussSpantRuhe;
  for(int i=0;i<2;i++){
   halter[i].gameObject.SetActive(fischer);
   dolle[i].localPosition=new Vector3(i==0?-.8f:.8f,.31f,fischer?DollenOrt:.15f);
  }
 }
 void FischerRiemen(float phase,float stand){
  if(!warBesetzt)Ruderplatz(true);
  float t=boot.Zeit;
  // Die Spielfigur rudert von Hand: dort zählt die laufende Schlagphase.
  bool vonHand=boot.AktiverAkteur==0&&Mathf.Abs(Mathf.DeltaAngle(phase*Mathf.Rad2Deg,letztePhase*Mathf.Rad2Deg))>.0001f;
  if(boot.AktiverAkteur==0&&t<=letzteZeit)vonHand=rudertVonHand;rudertVonHand=vonHand;letztePhase=phase;
  float ziel=(boot.Autofahrt||vonHand)&&!boot.NetzImWasser&&!boot.Angelegt&&!HoltEin?1f:0f;
  if(!warBesetzt||t<letzteZeit||t-letzteZeit>.45f)antrieb=ziel;
  else antrieb=Mathf.MoveTowards(antrieb,ziel,(t-letzteZeit)/.46f);
  letzteZeit=t;warBesetzt=true;
  float k=Schlaganteil=Mathf.SmoothStep(0f,1f,antrieb);
  // Bei der Ablage gleiten die gleich langen Riemen auswärts durch die
  // Dollen. Die Griffe liegen immer nebeneinander, je Hand ein Riemen, 5 cm Luft dazwischen.
  const float laenge=2.570f; // Griffmitte bis Blattmitte, in Metern
  float innen=Mathf.Lerp(.610f,.690f,k),aussen=laenge-innen;
  // Lokales +Z zeigt zum Heck. Zunehmender Sinus zieht die Griffe
  // zum Körper (-Z) und streicht die Blätter nach achtern (+Z).
  float tempo=Mathf.Cos(phase);
  float zug=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-.26f,.26f,tempo));
  var rahmen=wurzel.transform;
  float pegel=(stand-rahmen.TransformPoint(new Vector3(0,0,DollenOrt)).y)
               /Mathf.Max(.8f,rahmen.up.y);
  // Bei voller Fahrt im Durchzug die Blattmitte 175 mm unter den Pegel
  // stellen, auf dem Rückweg 175 mm darüber. Pitch, Hub und Tiefgang gehen
  // am Mittelquerschnitt ein, die Reserven decken die seitliche Rollhöhe.
  float blattY=pegel+Mathf.Lerp(.175f,-.175f,zug);
  float hub=k*Mathf.Clamp((.370f-blattY)*innen/aussen,.015f,.340f);
  RuderDrehung=15f*k*Mathf.Sin(phase);
  for(int i=0;i<2;i++){
   float s=i==0?-1f:1f;
   float schlag=15f*k*Mathf.Sin(phase+s*.065f);
   float senk=Mathf.Asin(hub/innen)*Mathf.Rad2Deg;
   var d=ruder[i];
   d.localPosition=new Vector3(s*.8f,.370f,DollenOrt);
   d.localRotation=Quaternion.Euler(0f,-s*schlag,-s*senk);
   // Riemen aufdrehen und beim Ausheben wieder flach stellen. Der runde
   // Griff liegt bei jeder Drehung um die Längsachse an der gleichen Stelle.
   var rollen=Quaternion.AngleAxis(s*90f*k*zug,Vector3.right);
   schaft[i].localRotation=blatt[i].localRotation=rollen;
   griff[i].localRotation=rollen*Quaternion.Euler(0,0,90f);
   schaft[i].localPosition=new Vector3(s*(1.410f-innen),0,0);
   schaft[i].localScale=new Vector3(2.66f,.045f,.045f);
   blatt[i].localPosition=new Vector3(s*aussen,0,0);
   griff[i].localPosition=handanker[i].localPosition=new Vector3(-s*innen,0,0);
   griff[i].localScale=new Vector3(.0262f,.083f,.0262f);
  }
 }
 void StandardRiemen(){
  if(!warBesetzt)return;
  Ruderplatz(false);
  warBesetzt=false;letzteZeit=-1;Schlaganteil=0;
  for(int i=0;i<2;i++){
   float s=i==0?-1f:1f;
   ruder[i].localPosition=new Vector3(s*.80f,.33f,.15f);
   schaft[i].localRotation=blatt[i].localRotation=Quaternion.identity;
   griff[i].localRotation=Quaternion.Euler(0,0,90f);
   schaft[i].localPosition=new Vector3(s*.55f,0,0);
   schaft[i].localScale=new Vector3(2f,.055f,.065f);
   blatt[i].localPosition=new Vector3(s*1.36f,0,0);
   griff[i].localPosition=new Vector3(-s*.34f,0,0);
   griff[i].localScale=new Vector3(.075f,.13f,.075f);
   handanker[i].localPosition=new Vector3(-s*.42f,0,0);
  }
 }
 void SetzeRuder(float phase,float aktiv,float stand=0f){
  if(FischerBesetzt){FischerRiemen(phase,stand);return;}
  StandardRiemen();
  float hub=Mathf.Sin(phase)*32f*aktiv;
  float senk=8f*(.4f+.6f*aktiv);
  RuderDrehung=hub;
  if(ruder[0]!=null)ruder[0].localRotation=Quaternion.Euler(0f,-hub,senk);
  if(ruder[1]!=null)ruder[1].localRotation=Quaternion.Euler(0f,hub,-senk);
 }

 public void Aktualisieren(){
  if(disposed||wurzel==null||boot==null)return;
  bool sicht=boot.Schwimmt;
  if(wurzel.activeSelf!=sicht)wurzel.SetActive(sicht);
  if(!sicht){
   if(netzWelt!=null&&netzWelt.activeSelf)netzWelt.SetActive(false);
   return;
  }
  var g=boot.GewaesserJetzt;
  float bob=Mathf.Sin(boot.Zeit*1.9f+boot.Ort.x*.7f)*.012f*Mathf.Max(.2f,boot.Wellen);
  float y=g.stand-Boden-boot.Tiefgang+bob;
  float roll=Mathf.Sin(boot.Zeit*1.3f)*1.8f*Mathf.Clamp01(boot.Wellen);
  float pitch=Mathf.Sin(boot.Zeit*1.1f+.5f)*1.1f*Mathf.Clamp01(boot.Wellen);
  wurzel.transform.SetPositionAndRotation(new Vector3(boot.Ort.x,y,-boot.Ort.y),
    Quaternion.Euler(pitch,-boot.Kurs*Mathf.Rad2Deg,roll));

  NetzTakt();
  float aktiv=Mathf.Clamp01(Mathf.Abs(boot.Geschwindigkeit)/.5f);
  if(boot.Autofahrt)aktiv=Mathf.Max(aktiv,.35f);
  SetzeRuder(boot.RuderPhase,aktiv,g.stand);

  NetzZeigen(g.stand);
  if(korbFuellung!=null){
   int ladung=boot.Korb+boot.Fracht;
   // Beim Einholen liegt der Fang erst im Korb, wenn das Netz fast an Bord ist.
   bool voll=ladung>0&&!(HoltEin&&netzDraussen>.35f);
   if(korbFuellung.activeSelf!=voll)korbFuellung.SetActive(voll);
   if(voll){
    float s=Mathf.Clamp01(ladung/12f);
    korbFuellung.transform.localPosition=Vector3.up*(.117f+.049f*s);
   }
  }
 }

 public void Dispose(){
  if(disposed)return;
  disposed=true;
  for(int i=besitz.Count-1;i>=0;i--){
   var o=besitz[i];if(o!=null)Daten.Entferne(o);
  }
  besitz.Clear();
 }
}
}
