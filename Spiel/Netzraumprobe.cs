using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Teil von --oberflaechenprobe --teil netzwelt: Raum der Versunkenen Mühle im Netzspiel mit Ruf, Bodenwarnung, Künsten, Keil, am Boden, Rad und Sieg.
public partial class Ablauf {
 IEnumerable Netzraumseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll,NetzFigur ich,Weltleitung netz,Action<Vector2> Hin){
  var r=fahrt;netzAusstehend="";hilfeAus.Clear();hilfeOffen=null;NetzBestandProbe(0,1);
  NetzFigur Held(int id,string name,string rolle,Vector2 o,int hp)=>new NetzFigur{id=id,name=name,art="held",rolle=rolle,form=id%2==0?"m":"w",hp=hp,maxhp=110,raum=0,aktion="ruhe",x=o.x,z=o.y};
  var leute=new[]{ich,Held(8,"Bertram","glockenhueter",new Vector2(4,2),96),Held(9,"Mira","spielmann",new Vector2(-2,6),70)};
  var quell=new NetzFigur{id=901,name="Hornbläserin Quell",art="gegner",wesen=1,stark=1,hp=300,maxhp=400,raum=0,aktion="ruhe",x=6.5f,z=1.2f};
  void Stelle(Vector2 o,params NetzFigur[] mehr){r.p.ort=o;ich.x=o.x;ich.z=o.y;var alle=new List<NetzFigur>(leute);alle.AddRange(mehr);netz.Pruefbild(alle.ToArray());}
  string Lage(string mehr)=>"{\"typ\":\"muehle\",\"drin\":true,\"grad\":1,\"titel\":\"Schwer\",\"dauer\":95,\"hebel\":0,"+mehr+",\"leute\":[{\"id\":7,\"hp\":"+ich.hp+",\"name\":\"Runa\"},{\"id\":8,\"hp\":96,\"name\":\"Bertram\"},{\"id\":9,\"hp\":70,\"name\":\"Mira\"}]}";
  int hp=ich.hp;ich.raum=0;NetzMeldung(Lage("\"wehr\":0,\"wasser\":0,\"rad\":0,\"kampf\":true"));NetzUmziehen(Muehlenwelt.Id);Soll(ImNetzraum,"im Raum");
  string K(string n,int f,bool freund=false)=>"{\"name\":\""+n+"\",\"text\":\"\",\"fokus\":"+f+",\"pause\":10,\"weite\":12,\"freund\":"+(freund?"true":"false")+"}";
  NetzMeldung("{\"typ\":\"wege\",\"klasse\":\"flutrufer\",\"rolle\":\"Heiler\",\"rollenname\":\"Heiler\",\"klassenkuenste\":["+K("Quellwelle",18)+","+K("Strudel",22)+","+K("Flutwall",26)+","+K("",0)+"],\"rollenkuenste\":["+K("Heilung",14,true)+","+K("Reinigen",10,true)+","+K("Rundheilung",28)+","+K("Aufhelfen",20,true)+"]}");
  NetzMeldung("{\"typ\":\"wegstand\",\"fokus\":64,\"fokusMax\":100,\"fluss\":0,\"schild\":0,\"rolle\":[0,6,0,0],\"kunst\":[0,0,9,0]}");
  // Belegung wie im Einzelspiel: 1 bis 4 Klassenkünste, 5 bis 8 Rollenkünste; leere Plätze tun nichts
  int Raus(string soll){int n=0;while(netz.Pruefausgang(out var s))if(s.Contains(soll))n++;return n;}
  var tasten="";for(int i=0;i<8;i++)tasten+=NetzKunstTaste(i)+" ";Soll(padAnzeige||tasten=="1 2 3 4 5 6 7 8 ","Kappen: "+tasten);
  Stelle(new Vector2(3,4),quell);Raus("");netzAusstehend="";netzZiel=901;Prueftaste(KeyCode.Alpha1);Soll(Raus("\"platz\":2")==1,"Taste 1 wirkt die erste Klassenkunst");
  netzAusstehend="";Prueftaste(KeyCode.Alpha4);Soll(Raus("klassenkunst")==0,"leerer Platz auf Taste 4 tut nichts");
  netzAusstehend="";Prueftaste(KeyCode.Alpha5);Soll(Raus("\"platz\":0")==1,"Taste 5 wirkt die erste Rollenkunst");netzAusstehend="";netzHinweis="";
  void Ruf(){NetzMeldung("{\"typ\":\"muehleAnsage\",\"quelle\":901,\"titel\":\"Hornruf\",\"dauer\":4}");netzWarnungen[0]=new BodenWarnung{quelle=901,x=r.p.ort.x,z=r.p.ort.y,radius=2.6f,dauer=3,takt=netz.Takt,ab=Time.unscaledTime+30,name="Quellschlag"};rufAb+=30;} // hält still, bis das Bild fertig ist
  yield return Seite("raum_ruf",()=>{for(int i=0;i<30;i++)Bildgang(.016f);Ruf();},null);
  Soll(netzGefahrDa&&NetzRufRest>0,"Hornruf und „Ausweichen“ stehen untereinander");
  yield return Seite("raum_leiste",()=>{rufQuelle=0;netzWarnungen[0]=null;},null);
  leute[1].x=-1;leute[1].z=-16;leute[2].x=2;leute[2].z=-18;
  yield return Seite("raum_keil_fehlt",()=>{NetzMeldung(Lage("\"wehr\":0,\"wasser\":0,\"rad\":0,\"kampf\":false"));Stelle(Muehlenwelt.Keilkiste+new Vector2(1,0));for(int i=0;i<30;i++)Bildgang(.016f);},null);
  Soll(NetzraumHinweis()==Muehlenwort.KeilFehlt(4,1),"Keil nennt, was fehlt: "+NetzraumHinweis());NetzBestandProbe(5,2);Soll(NetzraumHinweis()==Muehlenwort.Keil(4,2),"mit Vorrat: "+NetzraumHinweis());
  yield return Seite("raum_rad",()=>{NetzMeldung(Lage("\"wehr\":40,\"wasser\":0,\"rad\":8,\"kampf\":true"));leute[1].x=-6.3f;leute[1].z=-20;Stelle(new Vector2(-3.4f,-19));r.p.winkel=netzBlick=Fahrt.Winkel(new Vector2(-1,-.1f));StartKamera();for(int i=0;i<40;i++)Bildgang(.016f);},null);
  yield return Seite("raum_boden",()=>{ich.hp=0;NetzMeldung(Lage("\"wehr\":40,\"wasser\":0,\"rad\":8,\"kampf\":false"));Stelle(Muehlenwelt.Keilkiste+new Vector2(1,0));for(int i=0;i<30;i++)Bildgang(.016f);},null);
  Soll(NetzraumHinweis()==Muehlenwort.Aufstehen,"am Boden gilt nur Aufstehen: "+NetzraumHinweis());Raus("");netzAusstehend="";Prueftaste(KeyCode.Alpha1);Soll(Raus("kunst")==0,"am Boden wirkt keine Kunst");
  Prueftaste(KeyCode.E);Soll(Raus("muehleAufstehen")==1,"E steht auf");ich.hp=hp;netzAusstehend="";netzHinweis="";
  leute[1].x=-3;leute[1].z=-58;leute[2].x=2;leute[2].z=-60;
  yield return Seite("raum_sieg",()=>{NetzMeldung(Lage("\"wehr\":100,\"wasser\":0,\"rad\":0,\"kampf\":false,\"offen\":true,\"gewonnen\":true"));Stelle(new Vector2(0,-50));r.p.winkel=netzBlick=Fahrt.Winkel(new Vector2(0,-1));StartKamera();for(int i=0;i<40;i++)Bildgang(.016f);},null);
  NetzKuensteLoeschen();NetzraumLoeschen();ich.raum=-1;NetzUmziehen(2);netz.Pruefbild(ich);NetzBestandProbe(0,0);Soll(!ImNetzraum&&fahrt.g.Bruch,"wieder draußen");
 }
 void NetzBestandProbe(int holz,int erz)=>NetzMeldung("{\"typ\":\"stand\",\"id\":7,\"ort\":0,\"gold\":40,\"bestand\":[{\"ware\":\"holz\",\"menge\":"+holz+"},{\"ware\":\"erz\",\"menge\":"+erz+"}]}");
}
}
