using System;using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 public Weltfolgen Folgen {get;private set;}public bool FolgenSpeicherOk {get;private set;}
 void FolgenLaden(){FolgenSpeicherOk=true;if(string.IsNullOrEmpty(s.weltfolgen)){Folgen=new Weltfolgen();return;}try{Folgen=Weltfolgen.AusJson(s.weltfolgen);if(Folgen==null)FolgenSpeicherOk=false;}catch(Exception){Folgen=null;FolgenSpeicherOk=false;}if(!FolgenSpeicherOk)Ablauf.Log("Weltfolgen nicht lesbar; gespeicherte Daten bleiben erhalten.");}
 public void FolgenSichern(){if(FolgenSpeicherOk&&Folgen!=null)s.weltfolgen=Folgen.ZuJson();}
 void FolgenSchritt(float dt){if(Folgen==null||dt<=0)return;s.folgenRest+=dt;if(s.folgenRest>=2){Folgen.Tick(s.folgenRest);s.folgenRest=0;geaendert=true;}}
 float FolgenZeit=>Folgen==null?0:Folgen.zeit+s.folgenRest;
 public float FolgenZeitpunkt=>FolgenZeit;
 // Adapter accepts observations of changes already performed by their owner.
 // It never books stock, moves an actor, removes a barrier or pays money.
 public int FolgenMeldeExterne(string ursache,string sender,Vector2 ort,string objekt,string eigenschaft,string alt,string neu,string schluessel,string verantwortlich=""){
  if(Folgen==null||!FolgenSpeicherOk)return 0;var m=Folgen.Melde(ursache,sender,ort,objekt,eigenschaft,alt,neu,FolgenZeit,30,"",verantwortlich,"spiel",schluessel);if(m==null)return 0;geaendert=true;return m.vorgangId;
 }
 void FolgenMangel(Marktbedarf b){if(b==null||b.WeltfolgeId>0||Folgen==null)return;string id="lieferung."+b.Reise;Vector2 ort=MarktPosition(b.Ziel);int v=FolgenMeldeExterne(id+".verzug","markt."+b.Ziel,ort,id,"lieferung","erwartet","ausgeblieben",id+".verzug");if(v>0){b.WeltfolgeId=v;Folgen.Beobachte(v,"markt."+b.Ziel,FolgenZeit,"lokale erwartung");}}
 void FolgenLieferung(Marktbedarf b,string akteur){if(b==null||b.WeltfolgeId<=0||Folgen==null)return;string id="lieferung."+b.Reise;int v=FolgenMeldeExterne(id+".gedeckt",akteur,MarktPosition(b.Ziel),id,"lieferung","ausgeblieben","eingetroffen",id+".gedeckt");if(v>0)Folgen.Beobachte(v,"markt."+b.Ziel,FolgenZeit,"annahme vor ort");}
 public int FolgenGespraechMarkt(){var b=Markt.bedarf;if(b==null||Folgen==null||p.hp<=0||!BedarfNaheBewohner(b))return 0;int n=Folgen.Begegnung("spieler","markt."+b.Ziel,FolgenZeit);if(n>0)geaendert=true;return n;}
 void FolgenAngriff(Handelsroute r,bool aktiv){if(r==null||Folgen==null)return;string id="handelsangriff."+r.HandelsNr;string zustand=aktiv?"angriff":"beendet";FolgenMeldeExterne(id+"."+zustand,aktiv?"gegner."+r.Angreifer:"system",Handelsposition(r),id,"gefahr",aktiv?"sicher":"angriff",zustand,id+"."+zustand);}
 void FolgenAngriffBeobachten(Handelsroute r,string akteur,Vector2 ort){if(r==null||Folgen==null||r.UeberfallPhase!=2)return;var gegner=k.Wacht(r.Angreifer);if(gegner==null||gegner.hp<=0||!BedarfSichtbar(ort,Handelsposition(r))||!BedarfSichtbar(ort,gegner.ort))return;var v=Folgen.VorgangNachUrsache("handelsangriff."+r.HandelsNr+".angriff");if(v!=null)Folgen.Beobachte(v.id,akteur,FolgenZeit,"angriff vor ort");}
 void FolgenBote(Botengang bot,string zustand,string akteur,string alt,string eigenschaft="botenstatus",bool ortszeuge=false){if(bot==null||Folgen==null)return;string ursache=bot.id+"."+eigenschaft+"."+zustand;Vector2 ereignisOrt=eigenschaft=="botenerwartung"?bot.start:bot.ort;int v=FolgenMeldeExterne(ursache,akteur,ereignisOrt,bot.id,eigenschaft,alt,zustand,ursache);if(v>0&&ortszeuge)Folgen.Beobachte(v,akteur,FolgenZeit,"vor ort");}
}
}
