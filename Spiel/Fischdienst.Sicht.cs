using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// D34: Sichtbarer Uebergang des Fischereidienstes. Das Boot kommt aus der
// vorhandenen FischerbootDarstellung; Kisten und Fischerfigur sind reine
// Anzeige und aendern weder Kollision noch Schwimmregeln oder Weltdaten.
public partial class Ablauf {
 FischerbootDarstellung fischerbootBild;
 Fischerboot fischerbootLive;
 Gestalt fischerNpc;
 Fischerhaltung fischerHaltung;
 bool koepfeGeladen; // Gesichter der Dorffrauen kommen vorab von der Platte
 GameObject fischPostenBild;Rudersitz rudersitz;Skelett rudersitzVon;
 // 0 = am Ufer, 1 = auf der Bank. Dazwischen watet der Fischer zum Boot, steigt über die Bordwand und setzt sich.
 float fischGang=-1;
 // Abschnitte des Einstiegs (6,3 s): rund 6 m Weg im Schritttempo, 1,3 s über die Bordwand, dann setzen.
 internal const float FischBord=.66f,FischImBoot=.86f;
 // Der Fangkorb geht mit: voll vom Boot ans Ufer, leer zurück.
 bool fischKorbLand,fischKorbVoll;
 void FischKorb(FischerbootDarstellung b,Fischerboot boot){
  if(boot.AktiverAkteur==0||fischGang<0){fischKorbLand=fischKorbVoll=false;b.KorbInsBoot();return;}
  bool hin=boot.AktiverAkteur==1;
  if(hin&&fischGang>=1)fischKorbVoll=boot.Korb+boot.Fracht>0;
  if(!hin&&fischGang<1&&fischGang>0)fischKorbLand=true;
  if(hin)fischKorbVoll=fischKorbVoll&&fischGang>=1;
  if(!fischKorbLand||fischGang>=FischImBoot){if(hin&&fischGang>=FischImBoot)fischKorbLand=false;b.KorbInsBoot();return;}
  // Aus dem Boot heben, tragen, neben sich absetzen; auf dem Rückweg umgekehrt.
  var boden=fischerNpc.ort.position-fischerNpc.ort.right*.46f;boden.y=fahrt.g.Szene(new Vector2(boden.x,-boden.z)).y+FischerbootDarstellung.Buegel;
  var q=fischerHaltung.Tragerichtung;var hand=fischGang>0?fischerHaltung.Tragepunkt:boden;
  float heben=SmoothStep(0,1,InverseLerp(FischImBoot,FischBord+.02f,fischGang)),ab=SmoothStep(0,1,InverseLerp(.07f,0,fischGang));
  var p=Vector3.Lerp(Vector3.Lerp(b.KorbBuegel,hand,heben),boden,ab);
  b.KorbTragen(p,Quaternion.Slerp(b.Wurzel.transform.rotation,q,heben),fischKorbVoll&&fischGang>0);
 }
 readonly GameObject[] fischKisten=new GameObject[4];
 Material fischKistenStoff;
 static readonly Vector3[] FischKistenPos={
  new Vector3(-.72f,.18f,-.32f),new Vector3(0f,.18f,-.32f),new Vector3(.72f,.18f,-.32f),new Vector3(-.36f,.50f,-.32f)
 };
 FischerbootWetter FischWetterAm(Vector2 q){
  float offen=auflage!=null?auflage.Offen(fahrt.g.Szene(q,2f),.2f):1f;
  float wind=draussen.wind*Lerp(.25f,1f,offen);
  var tw=Shader.GetGlobalVector("_Talwind");
  Vector2 dir=tw.x*tw.x+tw.y*tw.y>.0001f?new Vector2(tw.x,tw.y).normalized:new Vector2(1f,0f);
  float regen=draussen.regen*offen,temp=draussen.temperatur;
  if(float.IsNaN(regen)||float.IsInfinity(regen))regen=0f;
  if(float.IsNaN(temp)||float.IsInfinity(temp))temp=14f;
  if(float.IsNaN(wind)||float.IsInfinity(wind))wind=1f;
  return new FischerbootWetter{regen=Clamp01(regen),sturm=Clamp01((wind-1.8f)/5f),temperatur=temp,wind=dir*(wind*.7f)};
 }
 Material FischStoff(){
  if(fischKistenStoff==null)fischKistenStoff=new Material(Daten.Effekt("WegHolz")){name="Fischkisten"};
  if(fischKistenStoff.HasProperty("_Dye"))fischKistenStoff.SetVector("_Dye",new Vector4(.42f,.27f,.12f,1));
  return fischKistenStoff;
 }
 GameObject FischKiste(string name,Transform parent,Vector3 pos,Vector3 mass){
  var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.layer=28;o.transform.SetParent(parent,false);
  o.transform.localPosition=pos;o.transform.localScale=mass;
  var r=o.GetComponent<Renderer>();if(r!=null)r.sharedMaterial=FischStoff();
  var c=o.GetComponent<Collider>();if(c!=null)Daten.Entferne(c);
  return o;
 }
 void FischPostenBauen(FischdienstZustand d){
  fischPostenBild=Daten.Gruppe("Fischposten Wehrbecken");
  Vector2 zu=d.Npc-d.Land;if(zu.sqrMagnitude<.01f)zu=new Vector2(0f,1f);
  zu.Normalize();Vector2 seit=new Vector2(zu.y,-zu.x);
  Vector2 ort=d.Land+zu*1.45f;
  fischPostenBild.transform.position=fahrt.g.Szene(ort);
  fischPostenBild.transform.rotation=Quaternion.Euler(0f,-Fahrt.Winkel(zu)*Rad2Deg,0f);
  for(int i=0;i<4;i++){
   fischKisten[i]=FischKiste("Fischkiste "+(i+1),fischPostenBild.transform,FischKistenPos[i],new Vector3(.62f,.34f,.50f));
   fischKisten[i].SetActive(false);
  }
  var theke=FischKiste("Fischtheke",fischPostenBild.transform,new Vector3(1.18f,.26f,.02f),new Vector3(.34f,.52f,1.42f));
  theke.name="Fischtheke";
 }
 void FischBildVerstecken(){
  if(fischerbootBild!=null&&fischerbootBild.Wurzel!=null&&fischerbootBild.Wurzel.activeSelf)fischerbootBild.Wurzel.SetActive(false);
  if(fischerNpc!=null)fischerNpc.Zeige(false);
  if(fischPostenBild!=null&&fischPostenBild.activeSelf)fischPostenBild.SetActive(false);
 }
 public void FischSicht(float dt,bool direkt){
  var f=fahrt;if(f==null||f.g==null||!f.g.Bruch)return;
  if(!koepfeGeladen){koepfeGeladen=true;Kopfdatei.Vorladen();}
  if(!f.FischSichtVorbereiten()){FischBildVerstecken();return;}
  var d=f.FischZustand;var boot=f.FischBootJetzt;if(d==null||boot==null)return;
  if(fischerbootBild==null||fischerbootLive!=boot){
   fischerbootBild?.Dispose();fischerbootBild=new FischerbootDarstellung(boot);fischerbootLive=boot;
  }
  fischerbootBild.FischerBesetzt=boot.AktiverAkteur>=0||fischGang>FischBord;
  fischerbootBild.Aktualisieren();
  if(fischPostenBild==null)FischPostenBauen(d);
  bool postenNah=(f.p.ort-d.Land).sqrMagnitude<70f*70f;
  if(fischPostenBild!=null&&fischPostenBild.activeSelf!=postenNah)fischPostenBild.SetActive(postenNah);
  if(postenNah){
   int lager=f.FischLagerMenge();
   for(int i=0;i<4;i++)if(fischKisten[i]!=null)fischKisten[i].SetActive(i<Min(4,lager));
  }
  bool npcAktiv=boot.AktiverAkteur==1;
  bool npcNah=(f.p.ort-d.Npc).sqrMagnitude<60f*60f;
  if(fischerNpc==null&&npcNah){
   fischerNpc=GastImSpiel(3);fischerNpc.ort.name="Fischer";
   fischerNpc.kopf.Persoenlich(Dorfpersonen.Von(Dorfpersonen.Fischerin));
   fischerHaltung=new Fischerhaltung(fischerNpc.kopf);
  }
  if(fischerNpc!=null){
   bool warAktiv=fischerNpc.ort!=null&&fischerNpc.ort.gameObject.activeInHierarchy;
   fischerNpc.Zeige(npcNah);
   if(npcNah){
    Vector3 pos;Quaternion rot;
    bool anBord=npcAktiv&&fischerbootBild.Wurzel!=null&&fischerbootBild.Wurzel.activeInHierarchy;
    if(fischGang<0||!warAktiv||dt>.5f)fischGang=anBord?1:0;
    // Während die Spielfigur im Boot sitzt, gibt es dort keinen Platz für einen Übergang.
    else fischGang=boot.AktiverAkteur==0?0:MoveTowards(fischGang,anBord?1:0,Max(0,dt)/(Fahrt.FischEinstieg-.3f));
    bool unterwegs=fischGang>0&&fischGang<1&&fischerbootBild.Wurzel.activeInHierarchy;
    fischerHaltung.Boot(anBord&&!unterwegs?fischerbootBild:null);
    if(unterwegs)FischEinstiegsweg(f,d,out pos,out rot);
    else if(anBord){
     var rumpf=fischerbootBild.Wurzel.transform;
     // Die Simulation fährt zum Bug (lokal -Z). Der Gastkopf bringt
     // selbst 180° mit. Der Fischer blickt auf der Bank zum Heck (+Z).
     pos=rumpf.position;rot=rumpf.rotation*Quaternion.Euler(0f,180f,0f);
    }else{
     Vector2 np=d.Npc;pos=f.g.Szene(np);
     Vector2 blick=(boot.AktiverAkteur==0?boot.Ort:d.Anker)-np;
     rot=Quaternion.Euler(0f,-(blick.sqrMagnitude>.01f?Fahrt.Winkel(blick):0f)*Rad2Deg,0f);
    }
    fischerNpc.ort.SetPositionAndRotation(pos,rot);
    fischerHaltung.Ausrichten();
    fischerHaltung.Last=(fischKorbLand||!npcAktiv&&fischGang>0)&&fischGang>0?SmoothStep(0,1,InverseLerp(FischImBoot,FischBord+.02f,fischGang))*SmoothStep(0,1,InverseLerp(0,.07f,fischGang)):0;
    Gastwetter(fischerNpc);
    string clip=npcAktiv&&(boot.NetzImWasser||boot.Autofahrt)?"action":"idle";
    fischerNpc.Spiele(clip,f.k.Bild,warAktiv?dt:1f);
    fischerHaltung.Nachgang();FischKorb(fischerbootBild,boot);
   }
  }
 }
 void FischEinstiegsweg(Fahrt f,FischdienstZustand d,out Vector3 pos,out Quaternion rot){
  const float amBord=FischBord,imBoot=FischImBoot;var rumpf=fischerbootBild.Wurzel.transform;
  var ufer=f.g.Szene(d.Npc);var platz=rumpf.TransformPoint(new Vector3(0,-.285f,-.52f));
  // Über die Bordwand auf der Uferseite, neben den Dollen.
  float seite=rumpf.InverseTransformPoint(ufer).x<0?-1:1;var wand=rumpf.TransformPoint(new Vector3(seite*1.02f,0,-.62f));
  Vector2 w=new Vector2(wand.x,-wand.z);wand.y=f.g.Szene(w).y;
  float weg=Clamp01(fischGang/amBord),ueber=Clamp01((fischGang-amBord)/(imBoot-amBord)),setzen=Clamp01((fischGang-imBoot)/(1-imBoot));
  var sitzRot=rumpf.rotation;
  if(ueber<=0){
   pos=Vector3.Lerp(ufer,wand,weg);pos.y=f.g.Szene(new Vector2(pos.x,-pos.z)).y;
  }else{pos=Vector3.Lerp(wand,platz,SmoothStep(0,1,ueber));pos.y+=.34f*Sin(PI*ueber);}
  bool hin=fahrt.FischBootJetzt.AktiverAkteur==1;var blick=Vector3.ProjectOnPlane((ueber>0?platz:wand)-ufer,Vector3.up)*(hin?1:-1);
  var gang=blick.sqrMagnitude>.001f?Quaternion.LookRotation(blick)*Quaternion.Euler(0,180,0):sitzRot*Quaternion.Euler(0,180,0);
  rot=Quaternion.Slerp(gang,sitzRot*Quaternion.Euler(0,180,0),setzen>0?1:SmoothStep(0,1,ueber));
  if(setzen>0){pos=Vector3.Lerp(platz,rumpf.position,SmoothStep(0,1,setzen));}
  fischerHaltung.Boot(setzen>0?fischerbootBild:null,setzen,setzen<=0);
 }
 public void FischEnde(){
  rudersitz=null;rudersitzVon=null;fischGang=-1;fischKorbLand=fischKorbVoll=false;
  fischerbootBild?.Dispose();fischerbootBild=null;fischerbootLive=null;
  fischerHaltung?.Dispose();fischerHaltung=null;
  if(fischerNpc!=null){fischerNpc.Zeige(false);fischerNpc.Dispose();fischerNpc=null;}
  if(fischPostenBild!=null){Daten.Entferne(fischPostenBild);fischPostenBild=null;}
  for(int i=0;i<4;i++)fischKisten[i]=null;
  if(fischKistenStoff!=null){Daten.Entferne(fischKistenStoff);fischKistenStoff=null;}
 }
 bool FischPose(float dt,bool marke){
  var f=fahrt;if(fischerbootBild==null||fischerbootBild.Wurzel==null||!fischerbootBild.Wurzel.activeInHierarchy)return false;
  var r=held.rig;
  Vector3 pos=fischerbootBild.Wurzel.transform.position+Vector3.up*.02f;
  held.ort.SetPositionAndRotation(pos,Quaternion.Euler(0f,-f.FischKurs*Rad2Deg,0f));
  r.laufAnteil=0f;r.schwimmAnteil=0f;held.zeichen.arbeitVerwahrt=1f;held.stil=f.s.stil;
  if(!marke&&fischerbootBild.FischerBesetzt&&fischerbootBild.FussSpant.gameObject.activeSelf){
   // Auf der Bank, Blick zum Heck; der Bug zeigt in Fahrtrichtung.
   if(rudersitz==null||rudersitzVon!=r){rudersitz=new Rudersitz(r);rudersitzVon=r;}
   held.ort.SetPositionAndRotation(fischerbootBild.Wurzel.transform.position,fischerbootBild.Wurzel.transform.rotation);
   VorDemSchritt();held.nachhaltung=()=>rudersitz.Setze(held.ort,fischerbootBild,f.k.Bild);
   try{held.Pose("ruhe",f.k.Bild,dt,true,.15f,.2f*fischerbootBild.Schlaganteil);}finally{held.nachhaltung=null;}
   return true;
  }
  string key=Fahrt.Stellungen[f.s.stil];
  if(marke){
   r.Probe(key,.25f,0f,false,0f);r.Anwenden();held.zeichen.Tick(key,.25f,f.s.stil,0);return true;
  }
  VorDemSchritt();
  held.Pose(key,.25f,dt,false,.15f,0f);
  return true;
 }
}
}
