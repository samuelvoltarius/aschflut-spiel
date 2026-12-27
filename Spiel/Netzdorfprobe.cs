using System;using System.Collections;using System.IO;using UnityEngine;using static UnityEngine.Mathf;
namespace Aschflut {
// --oberflaechenprobe --teil dorf --dorfdaten ORDNER: Dorffenster und Gebäude der gemeinsamen Welt mit echten Servermeldungen (tools/dorf/meldungen.py).
public partial class Ablauf {
 IEnumerator Dorfseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll){
  string ordner=Arg("--dorfdaten");string Lies(string n)=>File.ReadAllText(Path.Combine(ordner,n+".json"));
  Fenster("");weltprobeTemporaer=true;weltprobeName="Amelie";weltprobeRolle="krieger";var netz=weltprobeLeitung=new Weltleitung();
  var lager=JsonUtility.FromJson<NetzSiedlung>(Lies("lager"));int a=lager.leitung;netz.Pruefstand(a);
  void Leer(){netzAusstehend="";hilfeAus.Clear();hilfeOffen=null;while(netz.Pruefausgang(out _)){}}
  string Aus()=>netz.Pruefausgang(out var s)?s.Replace(",\"nr\":"+netz.LetzteNummer+"}","}"):"";
  void Klick(string taste,string soll){Leer();bool da=ProbeKlick(taste);string ist=Aus();Soll(da&&ist==soll,taste+": "+(da?ist==""?"nichts gesendet":ist:"Taste fehlt"));Leer();}
  void Auf(string daten,int teil){NetzMeldung(daten);NetzMeldung("{\"typ\":\"stand\",\"id\":"+a+",\"ort\":1,\"gold\":40}");Fenster("");Fenster("netz");netzRegister=1;dorfTeil=teil;netzHinweis="";Leer();}
  NetzOrtWegProbe(Soll,Lies("lager"));
  yield return Seite("dorf_gruenden",()=>{Auf(Lies("lager"),0);NetzMeldung("{\"typ\":\"stand\",\"id\":"+a+",\"ort\":0,\"gold\":40}");NetzMeldung("{\"typ\":\"einladung\",\"ort\":1,\"name\":\"Neuhain\",\"von\":2}");Soll(netzSiedlung==null,"Ohne Mitgliedschaft die Gründungsseite");},null);
  yield return Seite("dorf_lager",()=>Auf(Lies("lager"),0),null);
  Soll(netzSiedlung!=null&&netzSiedlung.lager&&netzSiedlung.bauplan.Length==11,"Lager gelesen, Bauplan mit elf Arten");
  dorfBau=0;Bildgang(.016f);Leer();ProbeKlick("Bau beauftragen");Soll(Aus()=="","Lager kann kein Wohnhaus beauftragen");
  while(netzSiedlung.bauplan[dorfBau].bau!="brunnen")dorfBau++;Bildgang(.016f);Klick("Bau beauftragen","{\"typ\":\"bauen\",\"bau\":\"brunnen\"}");
  yield return Seite("dorf_lager_leute",()=>Auf(Lies("lager"),1),null);
  Leer();ProbeKlick("Lager abbrechen");Soll(Aus()=="","Abbrechen fragt erst nach");Bildgang(.016f);Klick("Wirklich abbrechen?","{\"typ\":\"ortVerlassen\"}");
  yield return Seite("dorf_lager_haus",()=>Auf(Lies("lager"),2),null);
  hausStil=hausDach=hausFarbe=0;ProbeKlick("Stil wechseln");ProbeKlick("Farbe wechseln");ProbeKlick("Farbe wechseln");Klick("Mein Haus bauen","{\"typ\":\"heimbau\",\"stil\":1,\"dach\":0,\"farbe\":2}");
  yield return Seite("dorf_siedlung",()=>Auf(Lies("siedlung"),0),null);
  yield return Seite("dorf_siedlung_leute",()=>Auf(Lies("siedlung"),1),null);
  yield return Seite("dorf_siedlung_rechte",()=>ProbeKlick("Cora"),null);
  int c=0;foreach(var m in netzSiedlung.mitglieder)if(m.name=="Cora")c=m.id;
  Klick("Verwaltung","{\"typ\":\"ortRang\",\"figur\":"+c+",\"rang\":\"verwalter\"}");
  Leer();ProbeKlick("Leitung übergeben");Soll(Aus()=="","Übergeben fragt erst nach");ProbeKlick("Entlassen");Soll(Aus()=="","Andere Taste bestätigt nicht mit");Bildgang(.016f);Klick("Wirklich entlassen?","{\"typ\":\"ortEntlassen\",\"figur\":"+c+"}");
  yield return Seite("dorf_siedlung_haus",()=>Auf(Lies("siedlung"),2),null);
  yield return Seite("dorf_stadt",()=>Auf(Lies("stadt"),0),null);
  yield return Seite("dorf_stadt_leute",()=>Auf(Lies("stadt"),1),null);
  yield return Seite("dorf_stadt_haus",()=>Auf(Lies("stadt"),2),null);
  Fenster("");
  // Dasselbe Dorf in der Landschaft: auf der flachsten Stelle der Weltkarte, ohne Server.
  var f=new Fahrt(0,0,2,NetzWeltsaat);f.k.gegner.Clear();f.NetzAuge=cam;f.NetzbildVorbereiten();Einschiffen(f);yield return null;
  Vector2 mitte=default;float gut=1e9f;
  for(int i=-150;i<=150;i+=10)for(int j=-180;j<=120;j+=10){float lo=1e9f,hi=-1e9f;for(int k=0;k<16;k++)for(int r=8;r<=32;r+=8){float h=f.g.Hoehe(new Vector2(i+Cos(k*PI/8)*r,j+Sin(k*PI/8)*r));lo=Min(lo,h);hi=Max(hi,h);}if(hi-lo<gut){gut=hi-lo;mitte=new Vector2(i,j);}}
  Log("Dorfplatz "+mitte+" Höhenunterschied "+gut.ToString("0.0")+" m");
  var bilder=new System.Collections.Generic.HashSet<string>();
  foreach(var name in new[]{"siedlung","stadt","enge_stadt"}){
   netzOrte.Clear();NetzBautenLoeschen();var o=JsonUtility.FromJson<NetzSiedlung>(Lies(name));var weg=mitte-new Vector2(o.x,o.z);o.x+=weg.x;o.z+=weg.y;
   foreach(var p in o.plaetze){p.x+=weg.x;p.z+=weg.y;p.boden=f.g.Hoehe(new Vector2(p.x,p.z))+.1f;}
   if(o.baustelle!=null){o.baustelle.x+=weg.x;o.baustelle.z+=weg.y;o.baustelle.boden=f.g.Hoehe(new Vector2(o.baustelle.x,o.baustelle.z))+.1f;}
   if(name=="enge_stadt")Array.Find(o.plaetze,p=>p.bau=="werkstatt").stufe=2; // im Beispiel stockt sie nicht auf, das Bild wird trotzdem gebraucht
   netzOrte[o.ort]=o;f.p.ort=mitte;netzBauNeu=true;NetzBautenTick(1);
   Soll(netzBauten.Count==o.plaetze.Length,name+": "+netzBauten.Count+" von "+o.plaetze.Length+" Gebäuden stehen");
   int zeichen=0,sollen=0;foreach(var b in netzBauten.Values)if(b.zeichen)zeichen++;foreach(var p in o.plaetze)if(DorfMarke(p)!="")sollen++;Soll(zeichen==sollen&&sollen>0,name+": "+zeichen+" von "+sollen+" Hauszeichen");
   if(name=="siedlung")Soll(netzRohbau.Count==1,"Rohbau des Eigenheims ist zu sehen");
   versteckt=true;for(int i=0;i<20;i++){meldung=null;Bildgang(1/30f);yield return null;}
   void Bild(string n,Vector3 auge,Vector3 ziel,float fov){cam.fieldOfView=fov;cam.transform.position=auge;cam.transform.LookAt(ziel);spiegel.Tick();Foto(n);}
   var m=f.g.Szene(mitte,1);float r2=name!="siedlung"?46:26;
   for(int w=0;w<2;w++)Bild("dorf-"+name+"-"+w,m+Quaternion.Euler(0,40+w*180,0)*Vector3.forward*r2+Vector3.up*r2*.55f,m,42);
   foreach(var kv in netzBauten)if(kv.Value.zeichen&&kv.Value.marke!=null){var z=kv.Value.zeichen.transform;Bild("dorf-"+name+"-zeichen-"+kv.Value.marke.Replace(':','_'),z.position+z.rotation*new Vector3(1.9f,-.5f,-3.4f),z.position+Vector3.down*.4f,42);}
   int hoch=0,hochSoll=0;foreach(var b in netzBauten.Values)if(b.stock){hoch++;string art=b.art==3?"werkstatt":b.art==2?"hof":b.marke==""?"haus":"heim";
     var t=b.objekt.transform;foreach(var (seite,an) in new[]{("vorn",new Vector3(2.4f,2.4f,-8.2f)),("hinten",new Vector3(-7f,9.5f,9f)),("innen",new Vector3(-.3f,1.7f,-1.7f))})if(hoch==1||bilder.Add(art+seite))Bild("stock-"+name+"-"+art+"-"+seite,t.position+t.rotation*an,t.position+t.rotation*(seite=="innen"?new Vector3(.2f,2.1f,1.6f):new Vector3(0,2.9f,0)),seite=="innen"?70:45);bilder.Add(art);}
   foreach(var p in o.plaetze)if(p.stufe>1)hochSoll++;Soll(hoch==hochSoll&&(name=="stadt"||hoch>0),name+": "+hoch+" von "+hochSoll+" Häusern mit zweitem Stockwerk");
   if(name=="enge_stadt"){var q=Array.Find(o.plaetze,p=>p.stufe>1);var alt=netzBauten[o.ort+":"+q.id].objekt;q.stufe=1;NetzBautenMarkieren();NetzBautenTick(1);var b=netzBauten[o.ort+":"+q.id];Soll(!b.stock&&b.objekt!=alt,"Wechsel des Stockwerks baut das Haus neu");}
   versteckt=false;
  }
  NetzBautenLoeschen();netzOrte.Clear();weltprobeLeitung=null;ZumTitel();
 }
 void NetzOrtWegProbe(Action<bool,string> Soll,string daten){
  NetzMeldung(daten);bool da=netzOrte.Count==1;NetzMeldung("{\"typ\":\"ortWeg\",\"ort\":1}");Soll(da&&netzOrte.Count==0,"Abgebrochenes Lager verschwindet");
 }
}}
