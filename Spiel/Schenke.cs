using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class WirtPerson {
 public const string Id="glockenbruch.wirt",Beruf="wirt",ArbeitsId="wirtschaft.wirt";
 public int gebiet,siedlung,bau,haus,status,wegIndex;public float x,z,arbeitsX,arbeitsZ,ruhe,stillstand;public List<Vector2> weg;public Vector2 Ort=>new Vector2(x,z);public Vector2 Arbeitsort=>new Vector2(arbeitsX,arbeitsZ);
}
public partial class Fahrt {
 public WirtPerson Wirt=>s.wirtperson;
 // A later NPC authority may explicitly bind an existing person to an existing
 // OW account; no wallet or person is created by the purchasing operation.
 public Func<string,string> SchenkeNpcKonto;
 void SchenkeTick(){
  if(!g.Bruch||probe||Wirtschaft?.buch==null||s.wirtperson!=null)return;
  var sied=Siedlungen.FuerGebiet(s,g.id);if(sied?.bauten==null)return;Siedlungsbau haus=null;
  foreach(var b in sied.bauten)if(b!=null&&b.art==6){haus=b;break;}if(haus==null)return;
  var w=Wirtschaft.buch;var stand=haus.P+new Vector2(-1f,-1f);if(!g.Frei(stand,.30f,Offen,true))return;
  var akt=w.Akt(WirtPerson.Id);if(akt==null&&!w.Akteur(WirtPerson.Id,4,0,1,"schankstube",WirtPerson.Id))return;
  if(w.Akt(WirtPerson.Id)?.Betrieb!="schankstube")return;
  s.wirtperson=new WirtPerson{gebiet=g.id,siedlung=sied.id,bau=haus.id,x=stand.x,z=stand.y};geaendert=true;
 }
 bool SchenkeNah(out string grund){
  grund="";if(Wirt==null||Wirt.status!=0&&Wirt.status!=4||Wirtschaft?.buch==null||p.hp<=0||k.gefahr>0||SiedlungsBauGefahr(Wirt.Ort)||Siedlungen.NaheBau(this,6)==null||(p.ort-Wirt.Ort).sqrMagnitude>16||!g.Direkt(p.ort,Wirt.Ort,.1f,Offen)){grund="Die besetzte Schankstube sicher aufsuchen.";return false;}return true;
 }
 public bool SchenkeLiefern(string ware,int menge,out string grund){
  if(!SchenkeNah(out grund))return false;if(ware!="brot"&&ware!="milch"||menge<=0){grund="Nur vorhandenes Brot oder Milch abgeben.";return false;}
  if(!SiedlungDarf(Wirt.siedlung,"held","einlagern")){grund="Einlagerungsrecht fehlt.";return false;}
  if(!Wirtschaft.buch.Uebertragen("spieler",WirtPerson.Id,ware,menge,0)){grund="Nicht genug Ware im Beutel.";return false;}
  geaendert=true;grund=menge+" "+KetteWort(ware)+" an den Wirt abgegeben.";return true;
 }
 public bool SchenkeMahl(string ware,out string grund){
  if(!SchenkeNah(out grund))return false;if(ware!="brot"&&ware!="milch"){grund="Diese Ware wird nicht angeboten.";return false;}
  var w=Wirtschaft.buch;if(!w.SpielKauf("spieler",WirtPerson.Id,ware,1,ref Markt.muenzen,2)){grund="Ware oder Münzen fehlen.";return false;}
  if(!w.Verbrauchen("spieler",ware,1))throw new InvalidOperationException("Schankware nach Kauf nicht im gemeinsamen Bestand");
  geaendert=true;grund=ware+" gekauft und verzehrt.";return true;
 }
 public bool SchenkeNpcMahl(string akteur,out string grund){
  grund="";var d=Wirtschaft;if(Wirt==null||Wirt.status!=0&&Wirt.status!=4||d?.buch==null||akteur!="dorf.feldkraft"||!d.npcBereit||(d.NpcOrt-Wirt.Ort).sqrMagnitude>4||(d.NpcOrt-Wirt.Ort).sqrMagnitude<.36f||!g.Direkt(d.NpcOrt,Wirt.Ort,.1f,Offen)||SiedlungsBauGefahr(d.NpcOrt)||SiedlungsEinzugBeschaeftigt()||FeldkraftBoteBeschaeftigt||AktuelleBaustelle!=null&&(AktuelleBaustelle.status==1||AktuelleBaustelle.status==2||AktuelleBaustelle.status==5)||AktuelleBerufsaktion!=null&&AktuelleBerufsaktion.akteur==akteur&&AktuelleBerufsaktion.phase!=3){grund="Person ist nicht frei und persönlich anwesend.";return false;}
  var konto=SchenkeNpcKonto?.Invoke(akteur);if(string.IsNullOrEmpty(konto)){grund="Kein bestätigtes persönliches Konto.";return false;}
  if(akteur=="dorf.feldkraft"&&!PersonenBuchbar){grund="Personenbuch ist voll.";return false;}
  int preis=2*d.buch.Preis(0,"brot");if(!d.buch.Gastmahl(konto,WirtPerson.Id)){grund="Kein Brot oder keine Münzen.";return false;}
  if(akteur=="dorf.feldkraft")PersonenNotiere("gastmahl",0,-preis,"brot",-1);geaendert=true;grund="Der Gast kauft und isst Brot.";return true;
 }
}
}
