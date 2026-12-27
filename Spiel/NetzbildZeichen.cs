using UnityEngine;
namespace Aschflut { public partial class Fahrt {
 // Halbe Breite, halbe Tiefe und Höhe der Mütze je Männerkopf. Jorins Haar trägt weiter auf (gemessen mit --hutprobe --muetzen).
 void NetzZeichenWeg(NetzBildEintrag e){
  e.hut?.Dispose();e.hut=null;e.schuerze?.Dispose();e.schuerze=null;
  if(e.kopfsitz){e.kopfsitz.gameObject.SetActive(false);Daten.Entferne(e.kopfsitz.gameObject);}e.kopfsitz=null;
  if(e.hueftgurt){e.hueftgurt.gameObject.SetActive(false);Daten.Entferne(e.hueftgurt.gameObject);}e.hueftgurt=null;
  e.werk?.Dispose();e.werk=null;e.siegel?.Dispose();e.siegel=null;
  if(e.abzeichen){e.abzeichen.gameObject.SetActive(false);Daten.Entferne(e.abzeichen.gameObject);}
  e.abzeichen=null;
 }
 void NetzZeichenAnlegen(NetzBildEintrag e,NetzFigur n){
  bool werk=n.art=="bewohner"&&!string.IsNullOrEmpty(n.beruf);
  if(Feuerleute.Von(n) is Feuerperson fp&&!fp.gurt)return;
  if(!werk&&(n.art!="held"||n.herkunft<1||n.herkunft>3))return;
  var r=e.person?.kopf?.hof?.r??e.spielfigur?.rig;if(r==null)return;
  // Drehbasis vom Becken übernehmen. Bei der Rückgabe in den Pool geht der Halter zuerst.
  int j=r.becken;var p=r.gelenke[j];if(!p)return;
  var ort=e.abzeichen=Daten.Gruppe(werk?"Werkzeuggurt":"Herkunftsspange",p).transform;
  bool mann=n.form=="m";
  var inverse=Quaternion.Inverse(r.achsen[j]);
  var rel=werk?(mann?new Vector3(.107f,.016f,.166f):new Vector3(.111f,.103f,.137f)):
    mann?new Vector3(-.099f,.017f,.166f):new Vector3(-.106f,.085f,.146f);
  ort.localPosition=inverse*rel;
  ort.localRotation=inverse*Quaternion.Euler(0,werk?29:-31,0);
  // Ein kleiner Herkunftsanhänger darf der fremden Kleidung keinen neuen Schnitt aufprägen.
  try{
   if(werk){
    var stoff=NetzMaterial(false);var metall=NetzMaterial(true);
    e.werk=new Werkzeichen(ort,n.beruf,stoff,metall);
    if(!mann)return; // Die Schürze wird in Reisekleid.Saum direkt mitgenäht.
    e.hueftgurt=Daten.Gruppe("Schürzenband",p).transform;
    e.hueftgurt.localRotation=inverse*Quaternion.Euler(-4.5f,0,0); // unten etwas nach vorn, sonst sticht der Rocksaum durch die Schürze
    e.hueftgurt.localPosition=inverse*(mann?new Vector3(0,.045f,.017f):new Vector3(0,.131f,.011f));
    e.schuerze=new Werkschurz(e.hueftgurt,n.beruf,stoff,metall,mann?.184f:.163f,mann?.146f:.124f,mann?.067f:.09f);
    if(mann&&n.beruf!="schreiber"&&n.beruf!="handel"&&n.beruf!="bau"){
     int kopf=r.kopf;var bind=Quaternion.Inverse(r.achsen[kopf]);
     e.kopfsitz=Daten.Gruppe("Stirnring",r.gelenke[kopf]).transform;
     e.kopfsitz.localRotation=bind;
     e.kopfsitz.localPosition=bind*(new Vector3(0,1.749f,.043f)-Daten.V(r.mass.rest,kopf*3));
     e.hut=new Werkmuetze(e.kopfsitz,n.beruf,stoff,metall,e.falk!=null?e.falk.Kopf:3);
    }
   }
   else{ort.localScale=Vector3.one*.64f;e.siegel=new Herkunftszeichen(ort,n.herkunft-1,NetzMaterial(true),NetzMaterial(false));}
  }catch(System.ArgumentException){NetzZeichenWeg(e);}
 }
}}
