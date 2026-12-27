using System;using UnityEngine;
namespace Aschflut {
// One report about one actually harvested field. Inventory and the sole purse stay in Ortswirtschaft/Markt.
[Serializable] public sealed class AgrarErnteMangel {public int feld,schaden,soll,offen,geliefert,status,preisVorher,preisNachher,letzterBestand;}
public partial class Fahrt {
 public AgrarErnteMangel ErnteMangel=>Wirtschaft?.ernteMangel;
 int AgrarKornFrei(){var w=Wirtschaft?.buch;return w==null?0:w.Frei("dorf.hof","getreide")+w.Frei("dorf.muehle","getreide");}
 void AgrarErnteMangelTick(){var d=Wirtschaft;var w=d?.buch;if(w==null||!g.Bruch)return;var m=d.ernteMangel;
  if(m!=null&&(m.status==1||m.status==2)){int bestand=AgrarKornFrei();int zugang=Mathf.Max(0,bestand-m.letzterBestand);if(zugang>0)m.offen=Mathf.Max(0,m.offen-zugang);if(bestand!=m.letzterBestand){m.letzterBestand=bestand;geaendert=true;}if(m.offen==0){m.status=3;geaendert=true;}}
  if(m!=null&&(m.status==1||m.status==2))return;OwFeld feld=null;foreach(var f in w.Felder)if(f!=null&&f.Id>d.ernteMeldungBis&&f.Zustand==1&&f.Schaden>0&&(feld==null||f.Id<feld.Id))feld=f;if(feld==null)return;
  if(!d.npcBereit||PersonenGangAktiv||FeldkraftBoteBeschaeftigt||SiedlungsEinzugBeschaeftigt()||!WirtschaftNpcSicher()||(d.NpcOrt-d.Platz(0)).sqrMagnitude>4||!g.Direkt(d.NpcOrt,d.Platz(0),.1f,Offen))return;
  d.ernteMeldungBis=feld.Id;geaendert=true;if(AgrarKornFrei()>=3)return;int offenStart=Mathf.Max(0,5-AgrarKornFrei());d.ernteMangel=new AgrarErnteMangel{feld=feld.Id,schaden=feld.Schaden,soll=5,offen=offenStart,status=1,letzterBestand=AgrarKornFrei(),preisVorher=w.Preis(0,"getreide")};
 }
 public bool AgrarErnteAnnehmen(out string grund){grund="Die Feldkraft persönlich und sicher am Feld ansprechen.";var d=Wirtschaft;var m=d?.ernteMangel;if(m==null||m.status!=1||!FeldkraftKontakt()||(d.NpcOrt-d.Platz(0)).sqrMagnitude>4)return false;m.status=2;geaendert=true;grund="Nach der beschädigten Ernte fehlt Korn. Bring es zur Müllerperson; bezahlt wird nur tatsächlich gelieferte Ware.";return true;}
 public bool AgrarErnteLiefern(out string grund){grund="Persönlich an der Mühle: eigenes Korn, sichere Müllerperson und zahlungsfähiger Betrieb erforderlich.";var d=Wirtschaft;var w=d?.buch;var m=d?.ernteMangel;var person=WirtschaftFach(MuellerPerson);if(w==null||m==null||m.status!=2||m.offen<=0||p.hp<=0||k.gefahr>0||person==null||person.hp<=0||person.phase!=0||SiedlungsBauGefahr(person.Ort)||(p.ort-person.Ort).sqrMagnitude>16||(person.Ort-d.Platz(1)).sqrMagnitude>4||!g.Direkt(p.ort,person.Ort,.1f,Offen)||(Bote!=null&&Bote.akteur==MuellerPerson&&Bote.phase!=3))return false;
  int vor=Markt.muenzen,preis=w.Preis(0,"getreide");if(!w.SpielVerkauf("spieler","dorf.muehle","getreide",1,ref Markt.muenzen)){grund="Korn oder vorhandene Mühlenkasse fehlen: "+w.Grund;return false;}m.geliefert++;m.offen=Mathf.Max(0,m.offen-1);m.letzterBestand=AgrarKornFrei();m.preisNachher=w.Preis(0,"getreide");if(m.offen==0)m.status=3;geaendert=true;grund="Ein Korn geliefert; "+(Markt.muenzen-vor)+" Münzen aus der Mühlenkasse. Ortskornpreis "+preis+" → "+m.preisNachher+"; offen "+m.offen+".";return true;
 }
}}
