using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class Personengang {
 public string akteur,grund;public int phase,index,zweck,weideAktion,tierId,brunnenId,siedlungId,speicherId;public bool tierVerkauf; // 1 hin, 2 bestellen, 3 zurück, 4 abgeschlossen
 public float heimX,heimZ,stillstand,wasserStau;public bool versucht,gekauft;public List<Vector2> weg;
 public Vector2 Heim=>new Vector2(heimX,heimZ);
}
public partial class Fahrt {
 public Personengang FeldkraftGastgang=>s.personengang;
 public bool PersonenGangAktiv=>FeldkraftGastgang!=null&&FeldkraftGastgang.phase>=1&&FeldkraftGastgang.phase<=3;
 bool PersonenWeg(Personengang besuch,Vector2 ziel,int phase){
  var d=Wirtschaft;if(d==null)return false;var weg=new List<Vector2>();
  bool ok=g.suche.Finde(d.NpcOrt,ziel,Offen,weg)&&weg.Count>0&&(weg[weg.Count-1]-ziel).sqrMagnitude<=.25f;
  if(!ok){
   // The old path raster can miss a metre-wide doorway. Connect its outside
   // landing to the room by an independently swept, full-radius segment.
   var sied=Wirt==null?null:SiedlungId(Wirt.siedlung);Siedlungsbau haus=null;if(sied?.bauten!=null)foreach(var x in sied.bauten)if(x!=null&&x.id==Wirt.bau&&x.art==6)haus=x;
   if(haus==null)return false;Vector2 draussen=haus.P+Vector2.up*3.1f;
   bool Innen(Vector2 q)=>Mathf.Abs(q.x-haus.x)<2.05f&&Mathf.Abs(q.y-haus.z)<2.15f;
   bool vonInnen=Innen(d.NpcOrt),nachInnen=Innen(ziel);if(vonInnen==nachInnen||!g.Frei(draussen,.34f,Offen,true))return false;
   weg.Clear();var teil=new List<Vector2>();
   if(nachInnen){if(!g.suche.Finde(d.NpcOrt,draussen,Offen,teil)||teil.Count==0||(teil[teil.Count-1]-draussen).sqrMagnitude>.25f||!g.Direkt(draussen,ziel,.34f,Offen))return false;weg.AddRange(teil);weg.Add(draussen);weg.Add(ziel);}
   else{if(!g.Direkt(d.NpcOrt,draussen,.34f,Offen)||!g.suche.Finde(draussen,ziel,Offen,teil)||teil.Count==0||(teil[teil.Count-1]-ziel).sqrMagnitude>.25f)return false;weg.Add(draussen);weg.AddRange(teil);}
  }
  besuch.weg=weg;besuch.index=0;besuch.phase=phase;besuch.stillstand=0;geaendert=true;return true;
 }
 public bool FeldkraftZurSchenke(out string grund){
  grund="";var d=Wirtschaft;var w=d?.buch;
  if(!FeldkraftKontakt()||!PersonenkontoBereit()||Wirt==null||Wirt.status!=0&&Wirt.status!=4||w==null||PersonenGangAktiv||FeldkraftBoteBeschaeftigt||SiedlungsEinzugBeschaeftigt()||AktuelleBaustelle!=null&&(AktuelleBaustelle.status==1||AktuelleBaustelle.status==2||AktuelleBaustelle.status==5)||AktuelleBerufsaktion!=null&&AktuelleBerufsaktion.akteur==FeldPerson&&AktuelleBerufsaktion.phase!=3){grund="Feldkraft oder Schankstube nicht verfügbar.";return false;}
  if(SiedlungsBauGefahr(Wirt.Ort)||w.Frei(WirtPerson.Id,"brot")<1||w.Geld(FeldPerson)<2*w.Preis(0,"brot")){grund="Brot, persönliche Münzen oder Sicherheit fehlen.";return false;}
  var gang=new Personengang{akteur=FeldPerson,heimX=d.npcX,heimZ=d.npcZ};bool gefunden=false;
  for(int i=0;i<16&&!gefunden;i++){float a=i*Mathf.PI/8;var ziel=Wirt.Ort+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*1.15f;
   if(!g.Frei(ziel,.34f,Offen,true)||!g.Direkt(ziel,Wirt.Ort,.1f,Offen))continue;if(PersonenWeg(gang,ziel,1))gefunden=true;
  }
  if(!gefunden){grund="Kein sicherer Fußweg zur Schankstube.";return false;}
  s.personengang=gang;geaendert=true;grund="Die Feldkraft geht zur Schankstube.";return true;
 }
 public bool FeldkraftGastAbbrechen(out string grund){
  grund="";var a=FeldkraftGastgang;var arbeit=AktuelleBerufsaktion;bool laufendeWeide=a!=null&&(a.zweck==1||a.zweck==3)&&a.phase==2&&arbeit!=null&&arbeit.akteur==a.akteur&&arbeit.rolle=="viehbauer"&&arbeit.phase==1;if(a==null||(a.phase!=1&&a.phase!=2)||a.versucht&&!laufendeWeide||!FeldkraftKontakt()){grund="Die Feldkraft unterwegs sicher persönlich ansprechen.";return false;}if(laufendeWeide)BerufsaktionAbbrechen("Weideauftrag abgebrochen");
  a.versucht=true;a.gekauft=false;a.grund=a.zweck!=0?"Weideweg abgebrochen":"Gastweg abgebrochen";if(a.zweck==4){a.phase=2;geaendert=true;grund="Die Feldkraft sucht den Rückweg mit dem vorhandenen Eimer.";return true;}if(!(a.zweck!=0?WeideGangWeg(a,a.Heim,3):PersonenWeg(a,a.Heim,3)))a.phase=2;geaendert=true;grund=a.zweck!=0?"Die Feldkraft kehrt ohne Weidegeschäft zurück.":"Die Feldkraft kehrt ohne Einkauf zurück.";return true;
 }
 void PersonenGangTick(float dt){
  var a=FeldkraftGastgang;var d=Wirtschaft;if(a==null||d==null||dt<=0||!g.Bruch||a.phase==4)return;
  if(a.zweck==1||a.zweck==2||a.zweck==3||a.zweck==4){WeideGangTick(a,dt);return;}
  if(SiedlungsBauGefahr(d.NpcOrt))return;
  if(a.phase==2){
   if(!a.versucht){a.gekauft=SchenkeNpcMahl(FeldPerson,out string text);a.grund=text;a.versucht=true;geaendert=true;}
   if(!PersonenWeg(a,a.Heim,3))a.grund="Rückweg blockiert";return;
  }
  if(a.phase!=1&&a.phase!=3)return;
  while(a.index<a.weg.Count&&(d.NpcOrt-a.weg[a.index]).sqrMagnitude<.04f)a.index++;
  if(a.index>=a.weg.Count){a.phase=a.phase==1?2:4;geaendert=true;return;}
  var ziel=a.weg[a.index];var vor=d.NpcOrt;var delta=ziel-vor;var neu=DorfSchritt(FeldPerson,vor,delta,1.3f*dt);d.npcX=neu.x;d.npcZ=neu.y;
  if((neu-vor).sqrMagnitude<.000001f){a.stillstand+=dt;if(a.stillstand>=3){var ende=a.phase==1?a.weg[a.weg.Count-1]:a.Heim;PersonenWeg(a,ende,a.phase);a.stillstand=0;}}else a.stillstand=0;geaendert=true;
 }
}
}
