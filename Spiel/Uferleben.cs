using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Local visible pond life. Coordinates are map x/z, with the existing water
// surface and terrain as sole height sources. No colliders or gameplay rewards.
public sealed partial class Uferleben:IDisposable {
 public struct Standort { public string Id;public int Art;public Vector2 Ort;public float Tiefe,Fels,Licht,Neigung; }
 sealed class Pflanze {public Transform tr;public Standort ort;public float phase,regung,vorrat=1,groesse=1;}
 sealed class Fisch {
  public GameObject obj;public Transform schwanz,stiel;public Rotfedern.Teile teile;
  public Vector2 ort,tempo,ziel,kurs,heim;public float versteckt,phase,futterZeit;
  public bool flieht,hatDeckung;public Pflanze nahrung;
  public int gruppe,tarn;public uint saat;
  public float laenge,sicht=1f,deckphase,tauchtY,tiefe,tiefeZiel,y,letzteY;
  public float peil,roll,neig,takt,heimRadius,zielZeit,fluchtPause;
 }
 sealed class Schwarm {public Vector2 mitte;public float radius;public int anzahl;}
 readonly Fahrt f;readonly GameObject root;readonly List<Pflanze> pflanzen=new List<Pflanze>();readonly List<Vector2> deckung=new List<Vector2>();readonly List<Vector2> deckorte=new List<Vector2>();readonly List<Fisch> fische=new List<Fisch>();readonly List<Schwarm> schwaerme=new List<Schwarm>();
 readonly List<Mesh> meshe=new List<Mesh>();readonly List<Material> material=new List<Material>();readonly Rotfedern rotfedern;float zeit;bool beendet;
 public int Schilf{get;private set;} public int Seggen{get;private set;} public int Blaetter{get;private set;} public int Unterwasser{get;private set;}
 public int Fische=>fische.Count;public int FluchtReaktionen{get;private set;} public int Verstecke{get;private set;}
 public int StromReaktionen{get;private set;} public int Beruehrungen{get;private set;} public int Fressvorgaenge{get;private set;}
 public int Schwarmgruppen=>schwaerme.Count;
 public float FischLaenge(int i)=>i>=0&&i<fische.Count?fische[i].laenge:0f;
 public float FischTiefe(int i)=>i>=0&&i<fische.Count?fische[i].tiefe:0f;
 public int FischGruppe(int i)=>i>=0&&i<fische.Count?fische[i].gruppe:-1;
 public Func<Vector2,Vector4> Wasserzustand;float beobachtung;
 public static float Aktivitaet(float tag){tag=Mathf.Repeat(tag,1);return tag>.65f||tag<.02f?.35f:1f;}
 public readonly List<Standort> Standorte=new List<Standort>();
 public Vector2 FischOrt(int i)=>i>=0&&i<fische.Count?fische[i].ort:default;
 public bool FischSichtbar(int i)=>i>=0&&i<fische.Count&&fische[i].obj.activeSelf;
 public Uferleben(Fahrt f,Transform parent,Hain hain){
   this.f=f;Wasserzustand=q=>Bodenwetter.AbflussAmOrt(f.g.Szene(q));root=new GameObject("Sturmweiher · Uferleben");root.layer=28;root.transform.SetParent(parent,false);
   // Plant materials: opaque, brighter than before for 5-10 m oblique views, dark sheath base.
   var basis=PMat(new Color(.13f,.18f,.07f));var herbst=PMat(new Color(.62f,.50f,.18f));
   var mSchilf=new[]{PMat(new Color(.40f,.52f,.20f)),PMat(new Color(.62f,.45f,.12f)),basis,herbst};
   var mSegge=new[]{PMat(new Color(.26f,.46f,.16f)),PMat(new Color(.50f,.36f,.14f)),basis,PMat(new Color(.55f,.45f,.17f))};
   var mBlatt=new[]{PMat(new Color(.20f,.47f,.18f)),PMat(new Color(.95f,.92f,.78f)),PMat(new Color(.95f,.78f,.12f))};
   var mHorn=new[]{PMat(new Color(.18f,.46f,.26f))};
   var fisch=Mat(new Color(.48f,.49f,.31f));var flosse=Mat(new Color(.58f,.12f,.09f));
   var schilfForm=new[]{SchilfForm(0),SchilfForm(1),SchilfForm(2),SchilfForm(3)};var seggenForm=new[]{SeggenForm(0),SeggenForm(1),SeggenForm(2)};
   var blattForm=new[]{SchwimmForm(0,false),SchwimmForm(1,false),SchwimmForm(2,false),SchwimmForm(3,true)};var hornForm=new[]{HornForm(0),HornForm(1),HornForm(2)};
   var flossenMesh=Flosse();
   for(int iz=0;iz<36;iz++)for(int ix=0;ix<36;ix++){
     float x=58+ix*.95f,z=47+iz*.95f;var q=new Vector2(x,z);
     if(!Uferprobe(q,hain,out float tiefe,out var v,out float neigung))continue;
     int hash=(ix*73856093)^(iz*19349663);float j=(hash&1023)/1023f;int form=(hash>>4)&255;float gr=.85f+.5f*(((hash>>12)&255)/255f);
     Vector3 position=new Vector3(q.x,f.g.GrundHoehe(q)-.015f,-q.y);
     if(tiefe<=.48f&&j<.42f&&Schilf<22){Setze(schilfForm[form%schilfForm.Length],mSchilf,position,q,0,"pflanze.phragmites_australis",tiefe,v,neigung,j,gr);Schilf++;}
     else if(tiefe<=.35f&&j>.48f&&j<.91f&&Seggen<18){Setze(seggenForm[form%seggenForm.Length],mSegge,position,q,1,"pflanze.carex",tiefe,v,neigung,j,gr);Seggen++;}
     if(tiefe>=.50f&&tiefe<=1.35f&&j>.48f&&j<.53f&&Unterwasser<16){
       Setze(hornForm[form%hornForm.Length],mHorn,position,q,3,null,tiefe,v,neigung,j,Mathf.Clamp(tiefe*.9f/.7f,.7f,1.5f));deckung.Add(q);Unterwasser++;
     }
     float strom=f.Wasser.StromAmOrt(q).magnitude;
     if(tiefe>=.35f&&tiefe<=1.15f&&v.Licht>.35f&&strom<.3f&&j>.28f&&j<.31f&&Blaetter<10){
       Setze(blattForm[form%blattForm.Length],mBlatt,new Vector3(q.x,Wasserreise.Stand(f.g,q)+.014f,-q.y),q,2,null,tiefe,v,neigung,j,gr);Blaetter++;
     }
   }
   Zweitlauf(hain,schilfForm,seggenForm,blattForm,hornForm,mSchilf,mSegge,mBlatt,mHorn);
   // A real catalog key, but explicitly a stylised procedural model. Only
   // spawn where submerged vegetation offers an actual refuge.
   rotfedern=new Rotfedern();
    if(Artenbuch.Suche("tier.scardinius_erythrophthalmus",out _))FischeAnsiedeln();

 }
 Material Mat(Color c){var shader=Shader.Find("Standard")??Shader.Find("Unlit/Color");var m=new Material(shader){color=c};material.Add(m);return m;}
 GameObject Objekt(string name,Mesh mesh,Material mat,Transform parent){var o=new GameObject(name);o.layer=28;o.transform.SetParent(parent,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;return o;}
 void Setze(Mesh mesh,Material[] mats,Vector3 position,Vector2 q,int art,string id,float tiefe,LebensraumWert v,float neigung,float phase,float groesse=1f){
   var o=Objekt(id??(art==2?"Schwimmblatt · Art nicht bestimmt":"Wasserpflanze · Art nicht bestimmt"),mesh,mats[0],root.transform);o.transform.position=position;o.transform.rotation=Quaternion.Euler(0,phase*360,0);
   o.GetComponent<MeshRenderer>().sharedMaterials=mats;o.transform.localScale=Vector3.one*groesse;
   var st=new Standort{Id=id,Art=art,Ort=q,Tiefe=tiefe,Fels=v.Fels,Licht=v.Licht,Neigung=neigung};Standorte.Add(st);pflanzen.Add(new Pflanze{tr=o.transform,ort=st,phase=phase*6.28f,groesse=groesse});
 }
 Mesh Flosse(){var m=new Mesh{name="Fischflosse"};m.vertices=new[]{Vector3.zero,new Vector3(-.085f,.06f,-.11f),new Vector3(.085f,-.06f,-.11f)};m.triangles=new[]{0,1,2,2,1,0};m.RecalculateNormals();meshe.Add(m);return m;}
 static float FischLos(ref uint saat){saat=unchecked(saat*1664525u+1013904223u);return (saat>>8)*(1f/16777216f);}
 bool FischSicher(Vector2 q){
   float tiefe=Wasserreise.Tiefe(f.g,q);
   return tiefe>=.50f&&Wasserreise.Stand(f.g,q)-f.g.GrundHoehe(q)>=.50f&&f.g.Frei(q,.10f,f.Offen,true);
 }
 float FischHoehe(Vector2 q,float wunsch,float laenge,out float tiefe){
   float wasser=Wasserreise.Stand(f.g,q),grund=f.g.GrundHoehe(q);
   float oben=wasser-(laenge*.21f+.008f),unten=grund+laenge*.18f+.012f;
   if(unten>oben)unten=oben=(wasser+grund)*.5f;
   float y=Mathf.Clamp(wasser-wunsch,unten,oben);tiefe=wasser-y;return y;
 }
 bool DeckungNahe(Vector2 q,float radius){
   float r2=radius*radius;for(int i=0;i<deckung.Count;i++)if((deckung[i]-q).sqrMagnitude<=r2)return true;return false;
 }
 bool PflanzNahe(Vector2 q,float radius){
   float r2=radius*radius;for(int i=0;i<pflanzen.Count;i++)if((pflanzen[i].ort.Ort-q).sqrMagnitude<=r2)return true;return false;
 }
 bool AnkerFuerPflanze(Vector2 p,out Vector2 anker){
   anker=p;if(FischSicher(p)&&Wasserreise.Tiefe(f.g,p)>=.54f&&Wasserreise.Tiefe(f.g,p)<=1.65f)return true;
   float basis=(p.x*1.31f+p.y*.77f);
   for(int ring=0;ring<5;ring++){
     float rad=.22f+.18f*ring;
     for(int k=0;k<12;k++){
       Vector2 q=p+Fahrt.Richtung(basis+k*.5236f+ring*.71f)*rad;
       if(!FischSicher(q))continue;
       float ti=Wasserreise.Tiefe(f.g,q);if(ti>=.54f&&ti<=1.65f){anker=q;return true;}
     }
   }
   return false;
 }
 bool AbstandFrei(Vector2 q,int ausnahme,float laenge,float faktor){
   for(int j=0;j<fische.Count;j++){
     if(j==ausnahme)continue;var b=fische[j];if(b.tarn==1||b.tarn==2)continue;
     float min=(laenge+b.laenge)*faktor;if((q-b.ort).sqrMagnitude<min*min)return false;
   }
   return true;
 }
 void FischeAnsiedeln(){
   if(pflanzen.Count==0)return;
   var staende=new List<Vector2>();var anker=new List<Vector2>();
   for(int i=0;i<deckung.Count;i++){Vector2 q=deckung[i];if(FischSicher(q)&&Wasserreise.Tiefe(f.g,q)>=.54f)deckorte.Add(q);}
   for(int i=0;i<pflanzen.Count;i++){
     Vector2 pp=pflanzen[i].ort.Ort;Vector2 a;
     if(!AnkerFuerPflanze(pp,out a))continue;
     staende.Add(pp);anker.Add(a);
     bool schon=false;for(int k=0;k<deckorte.Count;k++)if((deckorte[k]-a).sqrMagnitude<.01f){schon=true;break;}
     if(!schon)deckorte.Add(a);
   }
   if(staende.Count==0)return;
   int wunsch=staende.Count>=20?4:staende.Count>=12?3:2;if(wunsch>anker.Count)wunsch=anker.Count;
   var zentren=new List<Vector2>();
   int start=0;for(int i=1;i<anker.Count;i++)if(anker[i].x<anker[start].x)start=i;
   zentren.Add(anker[start]);
   while(zentren.Count<wunsch){
     float best=-1f;int bi=-1;
     for(int i=0;i<anker.Count;i++){
       float min=float.PositiveInfinity;
       for(int c=0;c<zentren.Count;c++){float d=(anker[i]-zentren[c]).sqrMagnitude;if(d<min)min=d;}
       if(min>best){best=min;bi=i;}
     }
     if(bi<0)break;
     if(zentren.Count>=2&&best<2.25f)break;
     if(zentren.Count==1&&best<.25f)break;
     bool neu=true;for(int c=0;c<zentren.Count;c++)if((zentren[c]-anker[bi]).sqrMagnitude<.04f)neu=false;
     if(!neu)break;
     zentren.Add(anker[bi]);
   }
   if(zentren.Count==0)return;
   int gAnz=zentren.Count;
   var pflanzenJeGruppe=new List<Vector2>[gAnz];
   for(int g=0;g<gAnz;g++)pflanzenJeGruppe[g]=new List<Vector2>();
   for(int i=0;i<staende.Count;i++){
     int beste=0;float bd=float.PositiveInfinity;
     for(int g=0;g<gAnz;g++){float d=(anker[i]-zentren[g]).sqrMagnitude;if(d<bd){bd=d;beste=g;}}
     pflanzenJeGruppe[beste].Add(staende[i]);
   }
   for(int g=0;g<gAnz;g++){Vector2 z=zentren[g];pflanzenJeGruppe[g].Sort((a,b)=>(a-z).sqrMagnitude.CompareTo((b-z).sqrMagnitude));}
   for(int g=0;g<gAnz;g++){
     float radius=1.15f;
     for(int h=0;h<gAnz;h++)if(h!=g){float d=(zentren[g]-zentren[h]).magnitude;float grenze=Mathf.Max(.62f,d*.42f);if(grenze<radius)radius=grenze;}
     schwaerme.Add(new Schwarm{mitte=zentren[g],radius=radius});
   }
   int ziel=staende.Count>=6?Mathf.Clamp(Mathf.RoundToInt(staende.Count*.55f),14,26):Mathf.Min(staende.Count*2,10);
   if(ziel<=0)return;
   int[] soll=new int[gAnz];int verteilt=0;
   for(int g=0;g<gAnz;g++){soll[g]=Mathf.Max(1,ziel/gAnz);verteilt+=soll[g];}
   while(verteilt<ziel){
     int beste=0;float wbest=-1f;
     for(int g=0;g<gAnz;g++){float w=(pflanzenJeGruppe[g].Count+.25f)/(soll[g]+.5f);if(w>wbest){wbest=w;beste=g;}}
     soll[beste]++;verteilt++;
   }
   int[] ist=new int[gAnz];
   for(int g=0;g<gAnz;g++)for(int k=0;k<soll[g];k++){if(!SetzeFisch(g,k,pflanzenJeGruppe[g]))break;ist[g]++;}
   int gesamt=0;for(int g=0;g<gAnz;g++)gesamt+=ist[g];
   if(gesamt<ziel){
     for(int g=0;g<gAnz&&gesamt<ziel;g++)for(int k=ist[g];k<ist[g]+6&&gesamt<ziel;k++){
       if(SetzeFisch(g,k,pflanzenJeGruppe[g])){ist[g]++;gesamt++;}else break;
     }
   }
 }
 bool FindeFischPlatz(int g,int k,List<Vector2> gp,float laenge,out Vector2 ort){
   ort=default;if(gp==null||gp.Count==0||g<0||g>=schwaerme.Count)return false;
   for(int versuch=0;versuch<156;versuch++){
     Vector2 basis;float winkel=k*2.399963f+versuch*1.31f+g*.77f;float radius;
     if(versuch<96){basis=gp[(k+versuch/24)%gp.Count];radius=.11f+.04f*(versuch%24);}
     else{basis=schwaerme[g].mitte;radius=.12f+.045f*((versuch-96)%20);}
     Vector2 q=basis+Fahrt.Richtung(winkel)*radius;
     if(!FischSicher(q))continue;
     float tiefe=Wasserreise.Tiefe(f.g,q);if(tiefe<.54f||tiefe>1.65f)continue;
     if(!PflanzNahe(q,1.10f))continue;
     float gr=schwaerme[g].radius;if((q-schwaerme[g].mitte).sqrMagnitude>(gr+.08f)*(gr+.08f))continue;
     bool frei=true;
     for(int j=0;j<fische.Count;j++){var b=fische[j];float min=(laenge+b.laenge)*.40f+.015f;if((q-b.ort).sqrMagnitude<min*min){frei=false;break;}}
     if(!frei)continue;
     ort=q;return true;
   }
   return false;
 }
 bool SetzeFisch(int g,int k,List<Vector2> gp){
   uint saat=unchecked((uint)(0x9E3779B9u*(fische.Count+1)+0x85EBCA6Bu)^(uint)(g*73856093)^(uint)(k*19349663));
   float laenge=Mathf.Lerp(.105f,.19f,FischLos(ref saat));
   int variante=Mathf.Clamp((int)(FischLos(ref saat)*2.999f),0,2);
   Vector2 ort;if(!FindeFischPlatz(g,k,gp,laenge,out ort))return false;
   var teile=rotfedern.Erzeuge("Rotfeder · Spielmodell",root.transform,variante,laenge);
   float peil=FischLos(ref saat)*6.2831853f;Vector2 kurs=Fahrt.Richtung(peil);
   float tiefeZiel=.085f+.065f*(fische.Count%4)+(FischLos(ref saat)-.5f)*.025f;
   float tiefe;float y=FischHoehe(ort,tiefeZiel,laenge,out tiefe);
   var tr=teile.wurzel.transform;tr.position=new Vector3(ort.x,y,-ort.y);
   tr.rotation=Quaternion.LookRotation(new Vector3(kurs.x,0f,-kurs.y),Vector3.up);
   var a=new Fisch{obj=teile.wurzel,schwanz=teile.schwanzT,stiel=teile.stielT,teile=teile,ort=ort,tempo=kurs*(.04f+.05f*FischLos(ref saat)),ziel=ort,kurs=kurs,heim=schwaerme[g].mitte,laenge=laenge,phase=FischLos(ref saat)*6.2831853f,futterZeit=.4f+FischLos(ref saat)*2.4f,gruppe=g,tarn=0,saat=saat,sicht=1f,tiefe=tiefe,tiefeZiel=tiefeZiel,y=y,letzteY=y,peil=peil,takt=4.2f+FischLos(ref saat)*5f,heimRadius=Mathf.Max(.5f,schwaerme[g].radius*.95f),zielZeit=zeit+2f+FischLos(ref saat)*4f};
   fische.Add(a);schwaerme[g].anzahl++;return true;
 }
 void NeuesZiel(Fisch a){
   float r=Mathf.Max(.35f,a.heimRadius);
   for(int v=0;v<14;v++){
     float winkel=FischLos(ref a.saat)*6.2831853f;float rad=r*Mathf.Sqrt(FischLos(ref a.saat));
     Vector2 q=a.heim+Fahrt.Richtung(winkel)*rad;
     if(FischSicher(q)&&Wasserreise.Tiefe(f.g,q)>=.54f){a.ziel=q;a.zielZeit=zeit+3f+7f*FischLos(ref a.saat);return;}
   }
   if(FischSicher(a.ort)){a.ziel=a.ort;a.zielZeit=zeit+1.5f;return;}
   if(FischSicher(a.heim)){a.ziel=a.heim;a.zielZeit=zeit+2f;return;}
   a.ziel=a.ort;a.zielZeit=zeit+1f;
 }
 public bool ArtNahe(Vector2 punkt,string id,float radius){
   if(radius<=0||string.IsNullOrEmpty(id))return false;float r2=radius*radius;
   foreach(var p in pflanzen)if(p.ort.Id==id&&(p.ort.Ort-punkt).sqrMagnitude<=r2)return true;return false;
 }
 public bool ErnteSicher(Vector2 q){
   var w=Wasserzustand!=null?Wasserzustand(q):Vector4.zero;
   return float.IsFinite(w.x)&&float.IsFinite(w.y)&&float.IsFinite(w.z)&&w.x<40f&&new Vector2(w.y,w.z).magnitude<.6f&&Wasserreise.Tiefe(f.g,q)<.78f;
 }
 public void Beruehre(Vector2 q,string id){
   Pflanze ziel=null;float best=1.6f*1.6f;foreach(var p in pflanzen)if(p.ort.Id==id){float d=(p.ort.Ort-q).sqrMagnitude;if(d<best){best=d;ziel=p;}}
   if(ziel!=null){ziel.regung=1;Beruehrungen++;}
 }
 Pflanze NaechsteNahrung(Vector2 q){
   Pflanze ziel=null;float best=49f;foreach(var p in pflanzen)if(p.ort.Art==3&&p.vorrat>.1f){float d=(p.ort.Ort-q).sqrMagnitude;if(d<best&&FischSicher(p.ort.Ort)){best=d;ziel=p;}}return ziel;
 }
 bool Sicher(Vector2 q){return Wasserreise.Tiefe(f.g,q)>.48f&&f.g.Frei(q,.10f,f.Offen,true);}
 bool Schutz(Vector2 p,out Vector2 ziel){float best=float.PositiveInfinity;ziel=p;for(int i=0;i<deckorte.Count;i++){Vector2 q=deckorte[i];float d=(q-p).sqrMagnitude;if(d>.2025f&&d<best&&d<64f&&FischSicher(q)){best=d;ziel=q;}}return !float.IsPositiveInfinity(best);}
 public void Tick(float dt,Camera cam=null){
   if(beendet||dt<=0||!float.IsFinite(dt))return;dt=Mathf.Min(dt,.1f);zeit+=dt;
   float aktiv=Aktivitaet(TalfaunaTal.Tagphase(f));
   foreach(var p in pflanzen)if(p.tr){
     p.regung=Mathf.Max(0,p.regung-dt*1.2f);p.vorrat=Mathf.Min(1,p.vorrat+dt/300f);
     var wasser=Wasserzustand!=null?Wasserzustand(p.ort.Ort):Vector4.zero;
     Vector2 strom=new Vector2(wasser.y,-wasser.z);float druck=Mathf.Clamp(strom.magnitude*8+Mathf.Max(0,wasser.x)*.04f,0,18);
     // Wind sway with a faster flutter; floating leaves stay almost flat so they never sink.
     float schwenk=(Mathf.Sin(zeit*1.2f+p.phase)*2.2f+Mathf.Sin(zeit*2.7f+p.phase*1.7f)*.9f)*(p.ort.Art==2?.3f:1f)+(p.ort.Art==2?.25f:1f)*(p.regung*14+druck);
     float yaw=strom.sqrMagnitude>.0001f?Mathf.Atan2(strom.x,strom.y)*Mathf.Rad2Deg:p.phase*Mathf.Rad2Deg;
     p.tr.localRotation=Quaternion.Euler(schwenk,yaw,schwenk*.6f);
     if(p.ort.Art==3)p.tr.localScale=Vector3.one*p.groesse*(.72f+.28f*p.vorrat);
   }
   bool beobachtet=false;
   for(int fi=0;fi<fische.Count;fi++){
     var a=fische[fi];
     if(a.tarn==2){
       a.versteckt=Mathf.Max(0f,a.versteckt-dt);
       if(a.versteckt<=0f){
         if((f.p.ort-a.ort).sqrMagnitude>9f&&AbstandFrei(a.ort,fi,a.laenge,.30f)){
           a.obj.SetActive(true);a.tarn=3;a.deckphase=1f;a.sicht=Mathf.Lerp(1f,.24f,a.deckphase);
           var trR=a.obj.transform;trR.localScale=Vector3.one*(a.laenge*a.sicht);trR.position=new Vector3(a.ort.x,a.y,-a.ort.y);
           a.tempo=Vector2.zero;a.ziel=a.ort;a.flieht=false;a.nahrung=null;a.fluchtPause=1.5f;
           if(a.teile!=null)a.teile.Sicht(true);
         }else a.versteckt=.5f;
       }
       continue;
     }
     if(a.tarn==1){
       a.deckphase=Mathf.Min(1f,a.deckphase+dt/.38f);a.sicht=Mathf.Lerp(1f,.24f,a.deckphase);
       float zielY=Mathf.Max(f.g.GrundHoehe(a.ort)+a.laenge*.05f,a.tauchtY-a.laenge*.42f);
       a.y=Mathf.Lerp(a.tauchtY,zielY,a.deckphase);a.tiefe=Wasserreise.Stand(f.g,a.ort)-a.y;
       var trH=a.obj.transform;trH.position=new Vector3(a.ort.x,a.y,-a.ort.y);trH.localScale=Vector3.one*(a.laenge*a.sicht);
       a.tempo=Vector2.zero;a.schwanz.localRotation=Quaternion.Euler(0f,Mathf.Sin(zeit*a.takt*1.4f+a.phase)*(10f+12f*(1f-a.deckphase)),0f);
       if(a.deckphase>=1f){trH.gameObject.SetActive(false);a.tarn=2;a.versteckt=3f;a.tauchtY=a.y;Verstecke++;}
       continue;
     }
     if(a.tarn==3){
       a.deckphase=Mathf.Max(0f,a.deckphase-dt/.5f);a.sicht=Mathf.Lerp(1f,.24f,a.deckphase);
       float t3;float zielY=FischHoehe(a.ort,a.tiefeZiel,a.laenge,out t3);
       a.y=Mathf.Lerp(zielY,a.tauchtY,a.deckphase);a.tiefe=Wasserreise.Stand(f.g,a.ort)-a.y;
       var trW=a.obj.transform;trW.position=new Vector3(a.ort.x,a.y,-a.ort.y);trW.localScale=Vector3.one*(a.laenge*a.sicht);
       a.letzteY=a.y;a.tempo=a.kurs*.05f;
       if(a.deckphase<=0f){a.sicht=1f;a.tarn=0;a.obj.transform.localScale=Vector3.one*a.laenge;NeuesZiel(a);}
       continue;
     }
     float abstand=(f.p.ort-a.ort).magnitude;
     Vector4 zustand=Wasserzustand!=null?Wasserzustand(a.ort):Vector4.zero;
     if(!float.IsFinite(zustand.x)||!float.IsFinite(zustand.y)||!float.IsFinite(zustand.z))zustand=Vector4.zero;
     Vector2 rohStrom=Vector2.ClampMagnitude(f.Wasser.StromAmOrt(a.ort),1f);
     Vector2 abfluss=new Vector2(zustand.y,-zustand.z);if(abfluss.sqrMagnitude>1.5625f)abfluss=Vector2.ClampMagnitude(abfluss,1.25f);
     Vector2 stroemung=rohStrom.sqrMagnitude>=abfluss.sqrMagnitude?rohStrom:abfluss;
     bool hoch=zustand.x>=40f||rohStrom.magnitude>.55f||abfluss.magnitude>.55f;
     a.fluchtPause=Mathf.Max(0f,a.fluchtPause-dt);
     if(!a.flieht&&a.fluchtPause<=0f&&(f.Wasser.Schwimmt&&abstand<2.8f||hoch)){
       a.flieht=true;a.nahrung=null;a.hatDeckung=Schutz(a.ort,out a.ziel);
       if(!a.hatDeckung){
         Vector2 weg=hoch?-stroemung:a.ort-f.p.ort;if(weg.sqrMagnitude<=.0001f)weg=Fahrt.Richtung(a.phase+1f);
         weg=weg.normalized;float basis=Fahrt.Winkel(weg);a.ziel=a.ort;
         for(int versuch=0;versuch<12;versuch++){
           int schritt=(versuch+1)/2;float abw=schritt*.55f*(versuch%2==1?1f:-1f);
           Vector2 kandidat=a.ort+Fahrt.Richtung(basis+abw)*1.2f;
           if(FischSicher(kandidat)&&Wasserreise.Tiefe(f.g,kandidat)>=.52f){a.ziel=kandidat;break;}
         }
       }
       if(hoch)StromReaktionen++;else FluchtReaktionen++;
     }
     a.futterZeit=Mathf.Max(0f,a.futterZeit-dt);
     if(!a.flieht){
       if(a.nahrung==null&&a.futterZeit<=0f){a.nahrung=NaechsteNahrung(a.ort);if(a.nahrung==null)a.futterZeit=3f+1.5f*(.5f+.5f*Mathf.Sin(a.phase*2f));}
       if(a.nahrung!=null&&a.nahrung.vorrat<=.1f){a.nahrung=null;a.futterZeit=2f;}
     }
     if(!a.flieht){
       a.phase+=dt*.45f*aktiv;
       Vector2 zi=a.nahrung!=null?a.nahrung.ort.Ort:a.ziel;Vector2 dz=zi-a.ort;
       if(a.nahrung==null&&(dz.sqrMagnitude<.015f||zeit>=a.zielZeit||!FischSicher(zi)||(a.ort-a.heim).sqrMagnitude>(a.heimRadius+.35f)*(a.heimRadius+.35f)))NeuesZiel(a);
     }
     Vector2 zielJetzt=a.nahrung!=null?a.nahrung.ort.Ort:a.ziel;
     Vector2 d=zielJetzt-a.ort;float dist=d.magnitude;Vector2 richt=dist>.0005f?d/dist:Vector2.zero;
     Vector2 trenn=Vector2.zero;
     for(int fj=0;fj<fische.Count;fj++){
       if(fj==fi)continue;var b=fische[fj];if(b.tarn==1||b.tarn==2)continue;
       Vector2 diff=a.ort-b.ort;float d2=diff.sqrMagnitude;float min=(a.laenge+b.laenge)*.40f;
       if(d2<min*min){
         if(d2>.0000001f){float dd=Mathf.Sqrt(d2);trenn+=diff*((min-dd)/(dd*min));}
         else trenn+=Fahrt.Richtung(fi*1.7f+fj*2.3f);
       }
     }
     float tempoFaktor=1f+.10f*Mathf.Sin(a.takt*1.7f+a.phase);
     float spitz=a.flieht?.74f:.23f*aktiv;
     if(!a.flieht&&a.nahrung!=null&&dist<.35f)spitz*=.45f;
     Vector2 wunsch=richt*(spitz*tempoFaktor)+stroemung*.12f+Vector2.ClampMagnitude(trenn,1.2f)*(a.flieht?.55f:.38f);
     wunsch=Vector2.ClampMagnitude(wunsch,a.flieht?.95f:.46f);
     Vector2 v=Vector2.MoveTowards(a.tempo,wunsch,dt*(a.flieht?2.4f:1.25f));
     Vector2 q=a.ort+v*dt;
     bool sicher=FischSicher(q)&&FischSicher((q+a.ort)*.5f)&&AbstandFrei(q,fi,a.laenge,.30f);
     if(!sicher){
       Vector2 seite=new Vector2(-v.y,v.x);Vector2 qs=a.ort+seite*dt;
       if(FischSicher(qs)&&FischSicher((qs+a.ort)*.5f)&&AbstandFrei(qs,fi,a.laenge,.30f)){q=qs;v=seite;sicher=true;}
       else{
         qs=a.ort-seite*dt;
         if(FischSicher(qs)&&FischSicher((qs+a.ort)*.5f)&&AbstandFrei(qs,fi,a.laenge,.30f)){q=qs;v=-seite;sicher=true;}
       }
     }
     if(!sicher){
       q=a.ort;v=Vector2.zero;
       if(a.flieht){
         if(a.hatDeckung){a.hatDeckung=Schutz(a.ort,out a.ziel);if(!a.hatDeckung){a.flieht=false;a.fluchtPause=1.2f;}}
         else{a.flieht=false;a.fluchtPause=1.2f;}
       }
       if(!a.flieht)a.futterZeit=Mathf.Max(a.futterZeit,1.5f);
     }
     if(v.sqrMagnitude>.00002f){
       float zielPeil=Fahrt.Winkel(v);
       float diff=Mathf.DeltaAngle(a.peil*Mathf.Rad2Deg,zielPeil*Mathf.Rad2Deg)*Mathf.Deg2Rad;
       float grenze=(a.flieht?6.5f:3.6f)*dt;
       float wende=Mathf.Clamp(diff*(1f-Mathf.Exp(-dt*(a.flieht?10f:5.5f))),-grenze,grenze);
       a.peil=Mathf.Repeat(a.peil+wende,6.2831853f);a.kurs=Fahrt.Richtung(a.peil);
       float dreh=wende/Mathf.Max(dt,.0001f);a.roll=Mathf.Lerp(a.roll,Mathf.Clamp(-dreh*14f,-24f,24f),1f-Mathf.Exp(-dt*7f));
     }else{
       a.kurs=Fahrt.Richtung(a.peil);a.roll=Mathf.Lerp(a.roll,0f,1f-Mathf.Exp(-dt*5f));
     }
     a.tempo=v;a.ort=q;
     float wunschTiefe=a.tiefeZiel+Mathf.Sin(zeit*a.takt*.17f+a.phase)*.018f;
     float istTiefe;float y=FischHoehe(a.ort,wunschTiefe,a.laenge,out istTiefe);
     float dy=y-a.y;
     a.neig=Mathf.Lerp(a.neig,Mathf.Clamp(-dy/Mathf.Max(dt,.001f)*14f,-10f,10f),1f-Mathf.Exp(-dt*6f));
     a.tiefe=istTiefe;a.y=y;a.letzteY=y;
     var tr=a.obj.transform;tr.position=new Vector3(a.ort.x,y,-a.ort.y);
     tr.rotation=Quaternion.LookRotation(new Vector3(a.kurs.x,0f,-a.kurs.y),Vector3.up)*Quaternion.Euler(a.neig,0f,a.roll+Mathf.Sin(zeit*a.takt*.9f+a.phase)*1.8f);
     float takt=zeit*a.takt*(a.flieht?1.9f:1f)+a.phase;
     float amplitude=a.flieht?34f:(12f+6f*Mathf.Clamp01(a.tempo.magnitude/.25f))*Mathf.Lerp(.65f,1f,aktiv);
     float schwenk=Mathf.Sin(takt)*amplitude;
     a.stiel.localRotation=Quaternion.Euler(0f,Mathf.Sin(takt-.55f)*amplitude*.32f,0f);
     a.schwanz.localRotation=Quaternion.Euler(Mathf.Sin(takt+1.1f)*3f,schwenk,0f);
     if(a.teile!=null){
       float kam2=cam!=null?(cam.transform.position-tr.position).sqrMagnitude:(4f+(f.p.ort-a.ort).sqrMagnitude);
       bool nah=kam2<=56f;a.teile.Sicht(nah);
       if(nah){
         float fl=Mathf.Sin(takt*.85f+1.3f)*16f*(a.flieht?1.5f:1f)*Mathf.Lerp(.5f,1f,aktiv);
         a.teile.brustL.localRotation=a.teile.brustRuheL*Quaternion.Euler(0f,fl,fl*.3f);
         a.teile.brustR.localRotation=a.teile.brustRuheR*Quaternion.Euler(0f,-fl,fl*.3f);
         float bf=Mathf.Sin(takt*.7f+.5f)*7f*Mathf.Lerp(.5f,1f,aktiv);
         a.teile.beckenL.localRotation=a.teile.beckenRuheL*Quaternion.Euler(0f,bf,0f);
         a.teile.beckenR.localRotation=a.teile.beckenRuheR*Quaternion.Euler(0f,-bf,0f);
       }
     }
     if(!a.flieht&&a.nahrung!=null&&d.magnitude<.20f){a.nahrung.vorrat=Mathf.Max(0f,a.nahrung.vorrat-.04f);a.nahrung.regung=.4f;a.nahrung=null;a.futterZeit=8f;Fressvorgaenge++;}
     if(a.flieht&&d.magnitude<.20f){
       a.flieht=false;a.nahrung=null;
       if(a.hatDeckung){a.hatDeckung=false;a.tarn=1;a.deckphase=0f;a.tauchtY=a.y;a.tempo=Vector2.zero;a.ziel=a.ort;a.sicht=1f;}
       else{a.futterZeit=2f;a.fluchtPause=.8f;a.zielZeit=0f;}
     }
     if(cam!=null&&a.obj.activeSelf&&abstand<=6f&&!a.flieht&&a.tempo.sqrMagnitude>.0025f){var vp=cam.WorldToViewportPoint(tr.position);if(vp.z>0&&vp.x>=0&&vp.x<=1&&vp.y>=0&&vp.y<=1&&!Physics.Linecast(cam.transform.position,tr.position,1<<27,QueryTriggerInteraction.Ignore))beobachtet=true;}
   }
   if(beobachtet&&f.p.hp>0&&f.k.gefahr<=0&&!f.p.unterwegs){beobachtung+=dt;if(beobachtung>=2)f.UferNachweis("tier.scardinius_erythrophthalmus");}
   else beobachtung=0;
 }
 public void Dispose(){if(beendet)return;beendet=true;Daten.Entferne(root);rotfedern?.Dispose();foreach(var m in meshe)Daten.Entferne(m);foreach(var m in material)Daten.Entferne(m);}
 }
public partial class Fahrt {
 static int UferBit(string id)=>id=="pflanze.phragmites_australis"?1:id=="pflanze.carex"?2:id=="tier.scardinius_erythrophthalmus"?4:0;
 public bool UferNachgewiesen(string id){int bit=UferBit(id);return bit!=0&&k!=null&&(k.uferArten&bit)!=0;}
 public int UferNachweise=>k==null?0:((k.uferArten&1)!=0?1:0)+((k.uferArten&2)!=0?1:0)+((k.uferArten&4)!=0?1:0);
 public bool UferNachweis(string id){
   int bit=UferBit(id);
   if(bit==0||k==null||(k.uferArten&bit)!=0||!Artenbuch.Suche(id,out var art))return false;
   k.uferArten|=bit;geaendert=true;Anstoss("info",p.ort,text:"Artenbuch · "+art.Name+" am Weiher nachgewiesen.");return true;
 }
}
}
