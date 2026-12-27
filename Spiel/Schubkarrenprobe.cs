using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --schubkarrenprobe [--film] [--satz ORDNER]: O116. Kleinster und größter Mann und der neue Mann an der Schubkarre, leer und beladen, eben, bergauf und bergab.
// Misst Hände, Arme, Kasten, Rad und Füße, danach die Wege der echten Fuhren im Dorf. --film schreibt zusätzlich die Einzelbilder.
public partial class Ablauf {
 IEnumerator Schubkarrenprobe(){
  int wo=Array.IndexOf(args,"--satz");string satz=wo>=0&&wo+1<args.Length?args[wo+1]:Path.GetFullPath(Path.Combine(Application.dataPath,"../../Austausch-menschen/nachbar-neu"));Check(File.Exists(Path.Combine(satz,"stoffe.txt")),"Satz "+satz);
  var de=CultureInfo.InvariantCulture;int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"KARRE | ok | ":"ABWEICHUNG | KARRE | ")+t);}string Z(float x,int n=1)=>x.ToString("F"+n,de);
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);versteckt=true;
  void Welt(float dt){f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;f.Tick(dt);}
  for(int i=0;i<900&&f.Dorfkette==null;i++)Welt(.1f);Check(f.Dorfkette!=null,"Dorfkette");for(int i=0;i<2400&&(Weltzeit.Stunde(f.k.zeit)<11.8f||Weltzeit.Stunde(f.k.zeit)>12.6f);i++)Welt(.1f);
  // Drei gerade Strecken von 15 m: eben, bergauf, bergab
  var markt=f.MarktPosition(0);const float lang=15;var strecke=new (Vector2 a,Vector2 d,float grad)[3];var gut=new[]{1e9f,1e9f,1e9f};
  for(int i=1;i<5200;i++){var q=markt+Fahrt.Richtung(i*2.39996f)*(1.05f*Sqrt(i)+4);for(int r=0;r<12;r++){var d=Fahrt.Richtung(r*PI/6);float h0=f.g.Hoehe(q),h1=f.g.Hoehe(q+d*lang),grad=Atan((h1-h0)/lang)*Rad2Deg,krumm=0;for(int n=1;n<10;n++)krumm=Max(krumm,Abs(f.g.Hoehe(q+d*(lang*n/10f))-Lerp(h0,h1,n/10f)));
    for(int s=0;s<3;s++){float w=Abs(grad-(s==0?0:s==1?8:-8))*2+krumm*(s==0?14:4)+((q-markt).magnitude<30?50:0)+(q-markt).magnitude*.03f;if(w>=gut[s])continue;bool frei=true;for(float x=-.6f;x<=lang+2.2f&&frei;x+=.45f)frei=f.BedarfPunktFrei(q+d*x,.55f)&&(s>0||f.BedarfPunktFrei(q+d*x+new Vector2(-d.y,d.x)*1.6f,.3f)&&f.BedarfPunktFrei(q+d*x+new Vector2(-d.y,d.x)*3.2f,.3f));if(!frei)break;gut[s]=w;strecke[s]=(q,d,grad);}}if(i%60==0)yield return null;}
  string[] name={"eben","bergauf","bergab"};for(int s=0;s<3;s++){Check(gut[s]<1e8f,"Strecke "+name[s]);Log("KARRE | Strecke "+name[s]+" "+Z(strecke[s].grad)+" Grad bei "+strecke[s].a);}
  Dorfperson klein=null,gross=null;foreach(var p in Dorfpersonen.Alle)if(p.mann){if(klein==null||p.gestalt.Mass<klein.gestalt.Mass)klein=p;if(gross==null||p.gestalt.Mass>gross.gestalt.Mass)gross=p;}foreach(var p in Dorfpersonen.Handwerker){if(p.gestalt.Mass<klein.gestalt.Mass)klein=p;if(p.gestalt.Mass>gross.gestalt.Mass)gross=p;}
  foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))c.enabled=false;held.ort.gameObject.SetActive(false);var netze=new Werkstattnetze();
  GameObject.Find("Wildtiere · Glockenbruch")?.SetActive(false);int bilder=0;
  IEnumerator Fahre(string wer,Dorfperson person,bool neuer,int s,int art,bool film){
   var (a,d,_)=strecke[s];f.p.ort=a+d*7-new Vector2(-d.y,d.x)*5.5f;for(int n=0;n<6;n++){Bildgang(1/30f);}for(float x=-3;x<=lang+4;x+=.8f)for(int q=-5;q<=4;q++)hain?.ArbeitsplatzFreistellen(a+d*x+new Vector2(-d.y,d.x)*(q*.9f),1.1f);
   // Bodenringe von Aufträgen gehören nicht ins Prüfbild.
   foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)){var b=r.bounds;if(!r.enabled||b.size.y>.8f||b.size.x<1.2f||b.size.x>4.5f||!r.sharedMaterial||r.sharedMaterial.renderQueue<2800||(b.center-f.g.Szene(a+d*6)).magnitude>12)continue;Log("KARRE | Bodenzeichen ausgeblendet: "+r.name);r.enabled=false;}
   var g=GastImSpiel(3);g.ort.name="Karrenmann";var t=Berufstracht.Versuche(g,Berufstracht.Nachbar,false);g.ort.SetPositionAndRotation(f.g.Szene(a),Quaternion.Euler(0,-Fahrt.Winkel(d)*Rad2Deg,0));
   Dorfmann form=null;NeuerMann neu=null;if(neuer)neu=new NeuerMann(satz,g.kopf.hof.figur,true);else{form=new Dorfmann(g,t,person);form.Formen();for(int n=0;n<30;n++)Bildgang(1/30f);}
   var o=new GameObject("Karre");o.layer=28;o.transform.SetParent(bau.ort,false);var kasten=new Werkteil(netze,"karre",o.transform);var rad=new Werkteil(netze,"karre_rad",o.transform);Werkteil last=art>=0?new Werkteil(netze,kettenLast[art],o.transform):null;foreach(var w in new[]{kasten,rad,last})w?.Stufe(0);
   var k=new Karrengang(o.transform,rad.Ort);float dt=film?1/25f:1/30f,weg=0,zeit=0,tempo=0,w0=0,soll=art>=0?1.1f:1.3f;var vorn=new Vector3(d.x,0,-d.y).normalized;var quer=Vector3.Cross(Vector3.up,vorn);
   float hand=0,gelenk=0,ellMin=180,ellMax=0,kMin=99,kMax=-99,radF=0,rutsch=0,schief=0,rumpf=0;int gemessen=0,foto=0;string kurz=wer+"-"+(art<0?"leer":"beladen")+"-"+name[s];float sinkt=0;bool absetzen=false;
   for(int n=0;n<900;n++){
    zeit+=dt;bool los=zeit>1.5f&&!absetzen;if(weg>lang-3)absetzen=true;tempo=MoveTowards(tempo,los?soll:0,dt*2.2f);float ds=tempo*dt;weg+=ds;var ort=a+d*weg;
    if(absetzen)sinkt+=dt;w0=MoveTowards(w0,sinkt>1.3f?0:1,dt*3.5f);f.k.gegner.Clear();
    g.ort.position=f.g.Szene(ort);Gastwetter(g);g.Spiele("action",zeit,n==0?1:dt);var rig=g.kopf.hof.r;
    k.Pose(rig,g.ort.position,vorn,ds,dt,art>=0?1:0,zeit>.5f&&(!absetzen||tempo>0)?1:0,SmoothStep(0,1,w0),p=>f.g.Szene(new Vector2(p.x,-p.z)).y);rig.Anwenden();t.Nachpose(true,false);form?.Tick(dt,true,false);
    if(n%3==0||film)Bildgang(film?dt:.001f);neu?.Tick(zeit,3);
    if(k.Hub>=1&&tempo>=soll-.01f&&w0>=1){gemessen++;hand=Max(hand,k.HandFehler);gelenk=Max(gelenk,k.Handgelenk);ellMin=Min(ellMin,k.Ellbogen);ellMax=Max(ellMax,k.Ellbogen);kMin=Min(kMin,k.Kasten);kMax=Max(kMax,k.Kasten);radF=Max(radF,Abs(k.RadFehler));rutsch=Max(rutsch,k.Fussrutsch);schief=Max(schief,Abs(k.Schulterschief));rumpf=k.Rumpf;}
    void Sicht(string bild,Vector3 ziel,Vector3 von,float fov,int bw,int bh){cam.fieldOfView=fov;cam.transform.position=von;float boden=f.g.Szene(new Vector2(von.x,-von.z)).y+.35f;if(cam.transform.position.y<boden)cam.transform.position=new Vector3(von.x,boden,von.z);cam.transform.LookAt(ziel);spiegel.Tick();meldung=null;meldungBis=0;f.ausgabe.Clear();Foto(bild,bw,bh);bilder++;}
    var mitte=g.ort.position+vorn*.75f+Vector3.up*.88f;
    if(film&&n%1==0){Sicht("film/seite-"+n.ToString("D4"),mitte,mitte+quer*4.0f+Vector3.up*.45f,34,960,720);Sicht("film/vorn-"+n.ToString("D4"),mitte-vorn*.2f,mitte+vorn*4.3f+quer*1.3f+Vector3.up*.6f,30,960,720);}
    else if(!film&&(foto==0&&zeit>.45f||foto==1&&k.Hub>=1&&weg>4||foto==2&&weg>4.55f||foto==3&&sinkt>.9f)){
     Sicht(kurz+"-seite"+foto,mitte,mitte+quer*3.6f+Vector3.up*.35f,34,960,720);if(foto==1){Sicht(kurz+"-vorn",mitte-vorn*.2f,mitte+vorn*4.0f+quer*1.2f+Vector3.up*.6f,30,960,720);var h=k.Karre.TransformPoint(new Vector3(.3f,.755f,-.9f));Sicht(kurz+"-hand",h,h+quer*.75f+vorn*.35f+Vector3.up*.18f,26,960,720);Sicht(kurz+"-hinten",mitte-vorn*.6f,mitte-vorn*4.2f+quer*1.0f+Vector3.up*.6f,30,960,720);}foto++;}
    if(n%6==5)yield return null;if(sinkt>2.2f)break;
   }
   string m=kurz+" | Hand am Holm "+Z(hand*100,2)+" cm, Handgelenk "+Z(gelenk)+"°, Ellbogen "+Z(ellMin)+" bis "+Z(ellMax)+"°, Rumpf "+Z(rumpf)+"°, Kasten "+Z(kMin)+" bis "+Z(kMax)+"° zum Rad hin, Rad "+Z(radF*100,2)+" cm, Fuß rutscht "+Z(rutsch*100,2)+" cm je Bild, Schultern "+Z(schief*100)+" cm, "+gemessen+" Bilder";
   if(!film)Soll(gemessen>60&&hand<.01f&&gelenk<25&&ellMin>145&&ellMax<176&&radF<.01f&&rutsch<.006f&&(s==0?kMin>-6&&kMax<8:true),m);else Log("KARRE | Film | "+m);
   form?.Dispose();neu?.Dispose();t.Dispose();g.Zeige(false);Daten.Entferne(o);yield return null;
  }
  // Schreine und Brunnen: So nah lässt die Wegsuche einen Menschen heran, so breit ist das gezeichnete Netz.
  foreach(var s0 in f.g.shrines)if(s0!=null&&(s0.P-markt).magnitude<45){float nah=9;for(int r=0;r<24;r++){var d=Fahrt.Richtung(r*PI/12);for(float x=0;x<4;x+=.05f)if(f.BotPunktProbe(s0.P+d*x)){nah=Min(nah,x);break;}}
   string netz="";foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)){var b=r.bounds;if(b.size.x>6||b.size.x<.5f||b.size.y<.3f||b.size.y>6||(new Vector2(b.center.x,-b.center.z)-s0.P).magnitude>.6f)continue;netz+=r.name+" "+Z(b.size.x,2)+"x"+Z(b.size.z,2)+"x"+Z(b.size.y,2)+(r.GetComponent<Collider>()?" fest":"")+"; ";}
   Log("KARRE | Schrein "+s0.name+" bei "+s0.P+", Mensch bis "+Z(nah,2)+" m, Netze "+netz);}
  if(Flag("--wege")){yield return Wege();Log("KARRE | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);yield break;}
  Weltzeit.Szenenphase=.26f; // Mittagslicht, ohne Auftragsringe der Wildhüter
  if(!Flag("--film")){
   Log("KARRE | klein "+klein.name+" "+Z(klein.gestalt.Mass,3)+", groß "+gross.name+" "+Z(gross.gestalt.Mass,3));
   for(int s=0;s<3;s++){yield return Fahre("neu",null,true,s,0,false);yield return Fahre("klein",klein,false,s,s==0?-1:2,false);yield return Fahre("gross",gross,false,s,s==0?0:1,false);}yield return Fahre("neu",null,true,0,-1,false);
   Weltzeit.Szenenphase=-1;yield return Wege();
  }else{Directory.CreateDirectory(Path.Combine(report,"film"));yield return Fahre("neu",null,true,0,0,true);}
  netze.Dispose();Log("KARRE | Ende, Abweichungen "+fehler+", Bilder "+bilder);Application.Quit(fehler==0?0:2);

  // Echte Fuhren: Liegen Kasten und Rad auf freiem Grund? Gemessen am Weg des Mannes und an der Richtung der Karre.
  IEnumerator Wege(){
   int proben=0,frei=0,fuhren=0;var eng=new Dictionary<string,int>();var stoss=new Dictionary<string,int>();var quell=markt;foreach(var s0 in f.g.shrines)if(s0!=null&&s0.name=="Quellstein")quell=s0.P;var war=new HashSet<string>();var kd=f.Dorfkette;float ende=f.k.zeit+TalfaunaTal.TagLaenge*1.5f;int n=0;
   while(f.k.zeit<ende){Welt(.1f);foreach(var a in kd.leute){bool faehrt=a.karre&&a.stufe==1&&a.weg.Count>a.index&&a.gangZeit>.2f;if(!faehrt){war.Remove(a.id);continue;}if(war.Add(a.id))fuhren++;if(!f.KetteLaeuft(a)||n%3!=0)continue;
     var v=f.KarrenBlick(a);if(v.sqrMagnitude<.2f)continue;v.Normalize();proben++;bool ok=true;foreach(float x in new[]{.55f,.95f,1.3f,1.7f})ok&=f.KarrenProbePunkt(a.Ort+v*x);
     // Dasselbe gegen die gezeichneten Netze: Rad, Vorder- und Hinterkante des Kastens.
     foreach(var (teil,x,halb) in new[]{("Rad",Karrengang.Lang,.06f),("Kasten",.75f,.24f),("Kasten",1.2f,.24f)}){var p=a.Ort+v*x;int n2=Physics.OverlapBoxNonAlloc(f.g.Szene(p)+Vector3.up*.55f,new Vector3(halb,.2f,teil=="Rad"?.24f:halb),karrenTreffer,Quaternion.LookRotation(new Vector3(v.x,0,-v.y)),1<<27,QueryTriggerInteraction.Ignore);
      if(n2>0){string wo2=teil+" an "+karrenTreffer[0].name+" bei "+Z(Round(p.x*2)/2)+"/"+Z(Round(p.y*2)/2)+(f.KarrenProbePunkt(p)?" (Wegsuche: frei)":"");stoss.TryGetValue(wo2,out int e2);stoss[wo2]=e2+1;}}
     // Der Brunnen hat keinen Körper in der Szene: Sockel 1,22 m, Radhalbmesser .28 m.
     float brunnen=(a.Ort+v*Karrengang.Lang-quell).magnitude;if(brunnen<1.5f){string wo3="Rad am Brunnen, Achse "+Z(brunnen)+" m von der Mitte";stoss.TryGetValue(wo3,out int e3);stoss[wo3]=e3+1;}
     if(ok)frei++;else{string ortName=KettenRegel.Ortsname[a.platz]+" "+(a.tat==KettenTat.Liefern?"hin":"zurück")+" bei "+RoundToInt(a.Ort.x/2)*2+"/"+RoundToInt(a.Ort.y/2)*2;eng.TryGetValue(ortName,out int e);eng[ortName]=e+1;}}
    if(++n%200==0)yield return null;}
   var l=new List<KeyValuePair<string,int>>(eng);l.Sort((x,y)=>y.Value.CompareTo(x.Value));for(int i=0;i<Min(10,l.Count);i++)Log("KARRE | eng | "+l[i].Key+" | "+l[i].Value+" Proben");
   var k2=new List<KeyValuePair<string,int>>(stoss);k2.Sort((x,y)=>y.Value.CompareTo(x.Value));int stoesse=0;foreach(var e in k2)stoesse+=e.Value;for(int i=0;i<Min(24,k2.Count);i++)Log("KARRE | stößt an | "+k2[i].Key+" | "+k2[i].Value);
   Soll(proben>100&&stoesse<=proben*.01f,"Rad und Kasten berühren kein sichtbares Bauwerk: "+stoesse+" Treffer in "+proben+" Proben");
   Soll(proben>100&&frei>=proben*.97f,"Karre auf freiem Grund: "+frei+" von "+proben+" Proben, "+fuhren+" Fuhren");
  }
 }
}
public partial class Fahrt {
 public bool BotPunktProbe(Vector2 q)=>BotPunkt(q);
 public bool KarrenProbePunkt(Vector2 q)=>g.Frei(q,.24f,Offen,true)&&!PersonFest(q);
}
}
