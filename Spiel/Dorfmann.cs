using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Macht aus einem Darsteller mit dem Männerkörper die Person aus Dorfpersonen.cs: Kleiderfarben, Haltung und Größe immer,
// Körper- und Gesichtsform (Atelier/Dorfgestalt.cs), solange ein Platz frei ist. Nach der Tracht anlegen, vor ihr freigeben.
internal sealed class Dorfmann:IDisposable {
 public readonly Dorfperson person;readonly Hofstaat hof;readonly G2Berufstracht tracht;readonly Dorfkleid umriss;Dorfgestalt form;float werk;
 public bool Geformt=>form!=null&&form.feld.aktiv;
 public Formfeld Feld=>form?.feld;
 public Hofstaat Hof=>hof;
 public Dorfmann(Gestalt g,Berufstracht kleid,Dorfperson p){
  person=p;hof=g.kopf.hof;tracht=kleid?.Darsteller;if(tracht!=null)tracht.person=p;
  foreach(var r in hof.figur.GetComponentsInChildren<SkinnedMeshRenderer>(true))foreach(var m in r.sharedMaterials)if(m&&m.HasProperty("_Farbe"))Faerben(m,p);
  umriss=new Dorfkleid(hof.figur,p);Grundmass();
 }
 void Grundmass(){if(hof.figur)hof.figur.localScale=Vector3.one*person.gestalt.Mass;}
 // Die Tabelle nennt drei Farben, das Gewand hat sechs Stoffe: Nebenflächen sind Abstufungen davon.
 internal static void Faerben(Material m,Dorfperson p){
  string n=m.name;Color? c=n.Contains("Wams_Leinen")?p.stoff:n.Contains("Wams_Moos")?p.stoff*.74f:n.Contains("Wams_Innen")?p.stoff*.42f:n.Contains("Wams_Krapp")?p.zweit*.66f:
   n.Contains("Tunika_Gewebt")?p.zweit:n.Contains("Stiefel")?p.leder:n.Contains("Sattelleder")?p.leder*.86f:(Color?)null;
  if(c is Color x){x=Erdig(x);m.SetColor("_Farbe",x.linear);}
 }
 // Pflanzenfarben: In der Sonne wirken die Tabellenwerte sonst wie frisch gestrichen.
 internal static Color Erdig(Color c){float g=.3f*c.r+.59f*c.g+.11f*c.b;c=Color.Lerp(c,new Color(g,g*.97f,g*.9f),.36f)*.86f;c.a=1;return c;}
 // Haar, Bart und Brauen dunkler als in der Farbauswahl, wie bei den Frauen (Gastkopf.Haardunkel).
 internal static void Haarton(Transform modell,Dorfperson p){
  if(p.gestalt.haar==0)return;var schon=new HashSet<Material>();
  foreach(var r in modell.GetComponentsInChildren<Renderer>(true))foreach(var m in r.sharedMaterials)if(m&&m.HasProperty("_Art")&&m.GetInt("_Art")==53&&schon.Add(m)){var c=m.GetColor("_Farbe")*.56f;c.a=1;m.SetColor("_Farbe",c);}
 }
 // Die Person muss schon an ihrem Ort stehen: Das Feld merkt sich die Bodenhöhe.
 public void Formen(){
  if(form!=null||!hof.figur)return;hof.figur.localScale=Vector3.one;
  form=new Dorfgestalt(hof,person.gestalt,person.Alter,hof.figur.parent.position.y,person.schnitt,person.fuelle);Haarton(hof.figur,person);
 }
 public void Entformen(){if(form==null)return;form.Dispose();form=null;Grundmass();}
 // arbeit: die Hände liegen an Werkzeug oder Last und müssen dort bleiben. liegt: das Becken bleibt auf dem Bett.
 public void Tick(float dt,bool arbeit,bool liegt){
  werk=MoveTowards(werk,arbeit?1:0,Max(0,dt)/.23f);if(form==null)return;form.feld.werk=SmoothStep(0,1,werk);form.feld.sitz=liegt?1:0;
 }
 public void Dispose(){Entformen();umriss.Dispose();if(tracht!=null)tracht.person=null;}
}
public partial class Ablauf {
 // Alle Dorfmänner auf dem Bildschirm; die nächsten bekommen ihre Körperform, höchstens 14 neben den Spielern.
 readonly Dictionary<string,Dorfmann> dorfmaenner=new Dictionary<string,Dorfmann>(StringComparer.Ordinal);readonly Formplaetze formplaetze=new Formplaetze();
 void DorfmaennerBeginn()=>formplaetze.Beginn();
 // Nach Nachpose der Tracht aufrufen, nur für sichtbare Personen.
 // Spricht die Person gerade? Zwei reden im Wechsel wie in RegungFuehren.
 bool DorfRedet(string id){
  var f=fahrt;var leute=f?.Dorf?.leute;if(leute==null)return false;foreach(var a in leute)if(a.id==id)return a.rede>f.k.zeit&&(string.IsNullOrEmpty(a.partner)||(FloorToInt(f.k.zeit/2.6f)+(string.CompareOrdinal(id,a.partner)<0?1:0))%2==0);return false;
 }
 void DorfmannBild(string id,Gestalt g,Berufstracht kleid,float dt,bool arbeit,bool liegt=false){
  if(g?.kopf?.hof==null)return;var p=Dorfpersonen.Von(id);if(p==null||!p.mann)return;
  var ruhe=kleid?.Darsteller?.freiruhe;if(ruhe!=null)ruhe.Redet=DorfRedet(id);
  if(!dorfmaenner.TryGetValue(id,out var m)||m.Hof!=g.kopf.hof){m?.Dispose();dorfmaenner[id]=m=new Dorfmann(g,kleid,p);}
  m.Tick(dt,arbeit,liegt);formplaetze.Melde(id,Vector3.Distance(g.ort.position,cam?cam.transform.position:held.ort.position),m.Formen,m.Entformen);
 }
 void MuellerBild(BerufspersonAnsicht b){
  var p=Dorfpersonen.Von(Fahrt.MuellerPerson);b.Kleiden(p);
  formplaetze.Melde(p.id,Vector3.Distance(b.Person.ort.position,cam?cam.transform.position:held.ort.position),()=>b.Formen(p),b.Entformen);
 }
 void DorfmaennerSchluss()=>formplaetze.Schluss(Time.time,Max(0,Formfeld.Aktive-formplaetze.Belegt));
 // Vor dem Abbau der Trachten.
 void DorfmaennerEnde(){formplaetze.Leeren();foreach(var m in dorfmaenner.Values)m.Dispose();dorfmaenner.Clear();}
 void DorfmannWeg(string id){if(dorfmaenner.TryGetValue(id,out var m)){formplaetze.Weg(id);m.Dispose();dorfmaenner.Remove(id);}}
}
}
