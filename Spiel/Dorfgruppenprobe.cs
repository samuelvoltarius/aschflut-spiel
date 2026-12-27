using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --dorfgruppenprobe: prüft die Daten der zwölf Dorfleute und stellt sie nebeneinander, Gruppe und zwölf Köpfe bei fester Kamera.
public partial class Ablauf {
 internal static string Kopfordner;
 IEnumerator Dorfgruppenprobe(){
  Kopfordner=System.IO.Path.Combine(report,"koepfe");
  var alle=Dorfpersonen.Alle;Check(alle.Length==12,"Zwölf Personen");
  var maenner=new List<Dorfperson>();foreach(var p in alle)if(p.mann)maenner.Add(p);maenner.AddRange(Dorfpersonen.Handwerker);
  var gleich="";for(int i=0;i<maenner.Count;i++){Check(maenner[i].gestalt.Fehler()==null&&Dorfpersonen.Von(maenner[i].id)==maenner[i],maenner[i].name+" gültig");for(int j=i+1;j<maenner.Count;j++){int n=Dorfpersonen.Unterschiede(maenner[i],maenner[j]);if(n<5)gleich+=$" {maenner[i].name}/{maenner[j].name} {n}";}}Check(gleich=="","Männer zu ähnlich:"+gleich);
  // Nicht alle wie Schablonen: höchstens zwei mit der Hand an der Hüfte, kaum ein Kopf geradeaus.
  int hand=0,gerade=0;foreach(var p in maenner){if(p.links==Armruhe.Huefte||p.leereHand&&p.rechts==Armruhe.Huefte)hand++;if(Abs(p.kopfdreh)<5)gerade++;}Check(hand<=2&&gerade<=2,$"{hand} mit Hand an der Hüfte, {gerade} schauen geradeaus");
  if(Flag("--handwerker")){alle=(Dorfperson[])alle.Clone();int z=0;for(int i=0;i<12&&z<Dorfpersonen.Handwerker.Length;i++)if(alle[i].mann)alle[i]=Dorfpersonen.Handwerker[z++];}
  int wenig=99;string paar="",zuNah="";
  for(int i=0;i<12;i++){
   var a=alle[i];Check(a.gestalt.Fehler()==null,a.name+": "+a.gestalt.Fehler());Check(Dorfpersonen.Von(a.id)==a,a.name+" auffindbar");Check(a.jahre>=18,a.name+" erwachsen");
   for(int j=i+1;j<12;j++){int n=Dorfpersonen.Unterschiede(a,alle[j]);if(n<wenig){wenig=n;paar=a.name+"/"+alle[j].name;}if(n<5)zuNah+=$" {a.name}/{alle[j].name} {n}";}
  }
  Check(zuNah=="","Zu ähnlich, weniger als 5 von 11 Merkmalen verschieden:"+zuNah);
  Log($"Dorfgruppe | 12 Personen, ähnlichstes Paar {paar} mit {wenig} von 11 verschiedenen Merkmalen");
  Bereit();bQA=1920;hQA=800;er=new Erstellentwurf{schritt=9,weit=9,mann=true,klasse=0};er.g.name="Mirane";ErSichern();ErBeginne();yield return ErWarte();EKlick("weiter");yield return ErWarte();
  var f=fahrt;Check(ort==Ort.Reise&&!f.probe,"Reise");versteckt=true;for(int i=0;i<40;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%6==5)yield return null;}var (weitSpiel,fovSpiel)=Spielblick();
  // Freie, ebene Reihe mit Platz für die Kamera davor.
  const float Abstand=.92f;Vector2 mitte=f.p.ort,quer=Vector2.right;float gut=1e9f;var pfosten=new List<Vector2>();f.KarrenPfosten?.Invoke(pfosten.Add);
  for(int i=1;i<2600;i++){var q=f.p.ort+Fahrt.Richtung(i*2.39996f)*(.6f*Sqrt(i)+2);for(int r=0;r<16;r++){var d=Fahrt.Richtung(r*PI/8);var v=new Vector2(-d.y,d.x);bool frei=true;foreach(var x in pfosten){float l=Vector2.Dot(x-q,v);if(l>-2.5f&&l<11&&Abs(Vector2.Dot(x-q,d))<7.5f){frei=false;break;}}if(!frei)continue;float lo=1e9f,hi=-1e9f;
   for(int a=-8;a<=8&&frei;a++)for(int b=0;b<=9&&frei;b++){if(b>1&&Abs(a)>8-b*.7f)continue;var p=q+d*(a*.7f)+v*b;frei=f.BedarfPunktFrei(p,.34f);float h=f.g.Hoehe(p);lo=Min(lo,h);hi=Max(hi,h);}
   float w=(hi-lo)*30+(q-f.p.ort).magnitude*.3f;if(frei&&w<gut){gut=w;mitte=q;quer=d;}}if(i%100==99)yield return null;}
  Check(gut<1e9f,"Freier Platz für zwölf");var vor=new Vector2(-quer.y,quer.x);
  f.p.ort=mitte-vor*6;for(int a=-7;a<=7;a++)for(int b=0;b<=9;b++)hain?.ArbeitsplatzFreistellen(mitte+quer*(a*.9f)+vor*b,1.1f);var blickwinkel=-Fahrt.Winkel(vor)*Rad2Deg;
  bool vorher=Flag("--vorher");var frauen=new List<(string name,Gastkopf k)>();var takte=new List<Action<float,float>>();var enden=new List<Action>();var formen=new List<Action>();Vector3 Kopfort(Vector3 v,Formfeld feld)=>feld!=null&&feld.aktiv?feld.Punkt(v):v;var koepfe=new Func<Vector3>[12];
  float wende=0;string gang="idle";var rigs=new List<(Dorfperson p,Skelett r)>();
  for(int i=0;i<12;i++){
   var person=alle[i];var p=mitte+quer*((i-5.5f)*Abstand);var ort=f.g.Szene(p);var dreh=Quaternion.Euler(0,blickwinkel,0);
   if(person.id==Fahrt.MuellerPerson&&FalkBild.Verfuegbar(out _)){
    var b=new BerufspersonAnsicht(true,cam,spiegel,groesse);b.Falk.Profil(5);takte.Add((t,dt)=>b.Tick(person.id,null,f.g.Szene(p,-Auftritt.Grund*groesse),Quaternion.Euler(0,blickwinkel+180+wende,0),false,null,ort,t,dt));rigs.Add((person,b.Person.rig));koepfe[i]=()=>Kopfort(b.Person.rig.Kopf,vorher?null:b.Person.form);if(!vorher)formen.Add(()=>{b.Kleiden(person);b.Formen(person);});enden.Add(b.Dispose);continue;
   }
   Gestalt g;Fischerhaltung fischer=null;
   g=GastImSpiel(3);
   if(!person.mann){if(!vorher)g.kopf.Persoenlich(person);frauen.Add((person.name,g.kopf));if(person.id==Dorfpersonen.Fischerin)fischer=new Fischerhaltung(g.kopf);}
   rigs.Add((person,g.kopf.hof.r));g.ort.name="Gruppe "+person.name;g.ort.SetPositionAndRotation(ort,dreh);Dorfmann mann=null;koepfe[i]=()=>Kopfort(g.kopf.hof.r.Kopf,mann?.Feld);
   int beruf=person.id==WirtPerson.Id?Berufstracht.Wirt:person.id==Fahrt.BaeckerPerson?Berufstracht.Baecker:person.id==Fahrt.FeldPerson?Berufstracht.Ackerbauer:person.id==Vorortkraft.Id?Berufstracht.Lagermeister:person.id==Dorfpersonen.Bote?Berufstracht.Bote:person.id==KettenRegel.PBauer?Berufstracht.Ackerbauer:person.id==KettenRegel.PHauer?Berufstracht.Lagermeister:person.mann?Berufstracht.Nachbar:-1;
   Berufstracht tracht=null;Haendlerbild haendler=null;Schmiedin schmiedin=null;
   if(person.id==Dorfpersonen.Haendler)haendler=Haendlerbild.Versuche(g);else if(beruf>=0){tracht=Berufstracht.Versuche(g,beruf,person.id==Dorfpersonen.Nachbar);Check(tracht!=null,"Tracht "+person.name);}
   else if(person.id==SchmiedPerson.Id){schmiedin=new Schmiedin(g.kopf);if(!vorher)g.kopf.hof.figur.localScale=Vector3.one*person.gestalt.Mass;}
   if(person.mann&&!vorher)formen.Add(()=>{mann=new Dorfmann(g,tracht,person);mann.Formen();Check(mann.Geformt,"Form "+person.name);});
   takte.Add((t,dt)=>{fischer?.Ausrichten();Gastwetter(g);g.ort.rotation=Quaternion.Euler(0,blickwinkel+wende,0);g.Spiele(gang,t,dt);fischer?.Nachgang();tracht?.Nachpose(false,false);haendler?.Nachpose(null,false,false,dt);});
   enden.Add(()=>{mann?.Dispose();tracht?.Dispose();haendler?.Dispose();schmiedin?.Dispose();fischer?.Dispose();g.Zeige(false);});
  }
  float zeit=0;for(int i=0;i<72;i++){zeit+=1/30f;f.k.gegner.Clear();Bildgang(1/30f);foreach(var t in takte)t(zeit,i==0?1:1/30f);if(i==8)foreach(var x in formen){x();yield return null;}if(i%4==3)yield return null;}
  meldung=null;held.ort.gameObject.SetActive(false);foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))if(c.enabled){c.enabled=false;enden.Add(()=>{if(c)c.enabled=true;});}
  var hin=f.g.Szene(mitte+vor)-f.g.Szene(mitte);hin.y=0;hin.Normalize();
  void Bild(string n,Vector3 ziel,float weit,float fov,float hoch,int b,int h){cam.fieldOfView=fov;cam.transform.position=ziel+hin*weit+Vector3.up*hoch;cam.transform.LookAt(ziel);spiegel.Tick();versteckt=true;meldung=null;meldungBis=0;f.ausgabe.Clear();Foto(n,b,h);}
  for(int i=0;i<frauen.Count;i++)for(int j=i+1;j<frauen.Count;j++){float mm=frauen[i].k.Abstand(frauen[j].k);Log($"Dorfgruppe | Gesicht {frauen[i].name}/{frauen[j].name}: größter Abstand {mm:0.0} mm");Check(vorher||mm>4,"Gesichter verschieden");}
  Bild("gruppe",f.g.Szene(mitte,.95f),10,25,.45f,2400,760);
  // Standhaltung: Füße nah beieinander, das Becken deutlich über dem Standfuß, dessen Bein fast gestreckt, das andere gebeugt.
  string steif="";if(!vorher)foreach(var (p,r) in rigs){
   var nr=r.mass.nr;Vector3 S(string n)=>r.stelle[nr[n]];float Knie(string e)=>180-Vector3.Angle(S("calf"+e)-S("thigh"+e),S("foot"+e)-S("calf"+e));
   float Zeh(string e,int s){var z=S("ball"+e)-S("foot"+e);return Atan2(s*z.x,z.z)*Rad2Deg;}
   string a=Ruhehaltung.Last(p)>0?"_r":"_l",b=a=="_r"?"_l":"_r";float breit=Abs(S("foot_r").x-S("foot_l").x),anteil=(S("pelvis").x-(S(a=="_r"?"foot_l":"foot_r").x))/(S("foot"+a).x-S("foot"+b).x),sohle=S("foot_l").y-S("foot_r").y;
   var h=S("thigh_r")-S("thigh_l");var u=S("upperarm_r")-S("upperarm_l");float hueft=Atan2(h.y,Abs(h.x))*Rad2Deg,schulter=Atan2(u.y,Abs(u.x))*Rad2Deg;
   string e=$"{p.name}: Knöchel {breit*100:0} cm auseinander, Becken {anteil*100:0} % zum Standfuß{a}, Knie Stand {Knie(a):0}° frei {Knie(b):0}°, Hüfte {hueft:0.0}° Schultern {schulter:0.0}°, Knöchelhöhe {sohle*100:0.0} cm, Fußspitzen {Zeh("_l",-1):0}° und {Zeh("_r",1):0}° nach außen";
   Log("Dorfgruppe | Stand | "+e);if(p.mann&&(breit>.26f||anteil<.58f||Knie(a)<=Knie(b)||Knie(a)<162||hueft*Ruhehaltung.Last(p)<=0||schulter*Ruhehaltung.Last(p)>=0))steif+=" | "+e;
  }
  if(steif!="")Log("ABWEICHUNG | Dorfgruppe | Standhaltung"+steif);
  for(int i=0;i<12;i++){if(i%4==0)Bild("spielblick-"+(i/4+1),f.g.Szene(mitte+quer*((i-4)*Abstand),1),weitSpiel,fovSpiel,.5f,1920,1080);Bild($"ganz-{i+1:00}-{alle[i].name}",f.g.Szene(mitte+quer*((i-5.5f)*Abstand),.95f),weitSpiel,2*Atan(1.12f/weitSpiel)*Rad2Deg,.35f,400,900);}
  for(int i=0;i<12;i++)Bild($"kopf-{i+1:00}-{alle[i].name}",koepfe[i]()+Vector3.up*.05f,1.5f,19,.03f,560,680);
  for(int i=0;i<12;i++)if(!alle[i].mann)Bild("halb-"+alle[i].name,koepfe[i]()-Vector3.up*.33f,3,24,.12f,760,900);
  // Von der Seite und von hinten: Haar, Kapuze, Rückennaht.
  var vorn=hin;foreach(var (n,w) in new[]{("seite",80f),("hinten",165f)}){hin=Quaternion.Euler(0,w,0)*vorn;for(int i=0;i<12;i++)if(!alle[i].mann){foreach(var g in frauen)g.k.hof.figur.parent.gameObject.SetActive(g.name==alle[i].name);Bild(n+"-"+alle[i].name,koepfe[i]()-Vector3.up*.05f,1.5f,26,.1f,560,680);}}
  hin=vorn;foreach(var g in frauen)g.k.hof.figur.parent.gameObject.SetActive(true);
  // Lidschluss an der eigenen Kopfform: alle Lider zu (Lidschlag.Zu).
  Lidschlag.Zu=true;foreach(var t in takte)t(1.09f,1/30f);foreach(var t in takte)t(1.117f,1/30f);
  for(int i=0;i<12;i++)if(!alle[i].mann)Bild("blinzeln-"+alle[i].name,koepfe[i]()+Vector3.up*.05f,1.5f,13,.03f,560,680);
  Lidschlag.Zu=false;
  // Dieselbe Reihe von hinten, von der Seite und im Gehen: Kleidung darf nirgends durchdringen.
  foreach(var (n,w,g) in new[]{("gruppe-hinten",165f,"idle"),("gruppe-seite",70f,"idle"),("gruppe-gehen",35f,"move"),("gruppe-gehen2",35f,"move")}){
   wende=w;gang=g;for(int i=0;i<(n=="gruppe-gehen2"?9:36);i++){zeit+=1/30f;f.k.gegner.Clear();Bildgang(1/30f);foreach(var t in takte)t(zeit,1/30f);if(i%4==3)yield return null;}
   Bild(n,f.g.Szene(mitte,.95f),10,25,.45f,2400,760);}
  held.ort.gameObject.SetActive(true);foreach(var e in enden)e();
  // Die Fischerin am Ufer und rudernd im Boot, so wie sie im Spiel steht und sitzt.
  f.p.ort=Wasserreise.Becken;f.FischSichtVorbereiten();var fz=f.FischZustand;var kahn=f.FischBootJetzt;Check(fz!=null&&kahn!=null,"Fischdienst");
  void Fischbild(string n,float w){Check(fischerNpc!=null&&fischerNpc.ort.gameObject.activeInHierarchy,"Fischerin sichtbar");var ziel=fischerNpc.kopf.hof.r.Kopf-Vector3.up*.45f;var nach=Quaternion.Euler(0,w,0)*fischerNpc.kopf.hof.figur.forward;hin=nach;Bild(n,ziel,3.4f,30,.5f,900,900);}
  f.p.ort=fz.Land+(fz.Land-fz.Anker).normalized*3;held.ort.gameObject.SetActive(false);
  for(int i=0;i<40;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%4==3)yield return null;}Fischbild("ufer",20);
  int warte=0;for(;warte<9000&&!(kahn.AktiverAkteur==1&&!kahn.Angelegt);warte++){f.k.gegner.Clear();Bildgang(1/10f);if(warte%20==19)yield return null;}
  Check(kahn.AktiverAkteur==1,"Fischerin fährt");for(int i=0;i<60;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%4==3)yield return null;}
  Fischbild("boot-vorn",25);Fischbild("boot-seite",90);Fischbild("boot-seite2",-80);held.ort.gameObject.SetActive(true);
  versteckt=false;ZumTitel();yield return null;Check(steif=="","Standhaltung"+steif);Log("Dorfgruppenprobe OK");Application.Quit(0);
 }
}
}
