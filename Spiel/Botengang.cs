using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {
// Eine konkrete reisende Person. Zustand und Wissen sind getrennt: Ort und
// Angreifer sind nur die Simulation; die Auftraggeberin kennt nur Sichtung.
[Serializable] public sealed class Botengang {
 public string id,akteur;public int reise,ziel,phase,index,angreifer,rueckIndex; // 0 hin, 1 zurück, 2 verletzt, 3 zurückgekehrt
 public List<Vector2> weg=new List<Vector2>();public Vector2 ort,start,sichtung,beobachtung,spielerSichtung;
 public float zeit,frist,hp=100,winkel,sichtungZeit,spielerZeit,beobachtungZeit;public bool beobachtet,spielerHatSichtung,gesucht,angenommen,gefunden,lohn;
}
public partial class Fahrt {
 float botenWarte,boteZeugenZeit,boteGegnerZeit;
 public string BoteStartGrund {get;private set;}
 bool BoteScheitert(string grund){BoteStartGrund=grund;return false;}
 public Botengang Bote=>s.markt?.bote;
 // Müller und Bäcker zeigt FachleuteBild selbst mit eigener Kleidung; die allgemeine Botengestalt wäre ein Doppel.
 public bool BoteSichtbar=>Bote!=null&&Bote.phase!=3&&WirtschaftFach(Bote.akteur)==null;
 public bool FeldkraftBoteBeschaeftigt=>Bote!=null&&Bote.akteur=="dorf.feldkraft"&&Bote.phase!=3;
 public string BoteAkteur(Botengang bot)=>bot==null?"":string.IsNullOrEmpty(bot.akteur)?bot.id:bot.akteur;
 void BotePosition(Botengang bot,Vector2 ort){bot.ort=ort;if(bot.akteur=="dorf.feldkraft"&&Wirtschaft!=null){Wirtschaft.npcX=ort.x;Wirtschaft.npcZ=ort.y;}if(bot.akteur==Vorortkraft.Id&&VorortPerson!=null){VorortPerson.x=ort.x;VorortPerson.z=ort.y;}var fach=WirtschaftFach(bot.akteur);if(fach!=null){fach.x=ort.x;fach.z=ort.y;}}
 bool BoteFeldkraftFrei(Marktbedarf b){var d=Wirtschaft;var arbeit=AktuelleBerufsaktion;return b!=null&&b.Ziel==0&&d!=null&&d.npcBereit&&WirtschaftNpcSicher()&&!SiedlungsEinzugBeschaeftigt()&&!PersonenGangAktiv&&(AktuelleBaustelle==null||AktuelleBaustelle.status!=1&&AktuelleBaustelle.status!=2&&AktuelleBaustelle.status!=5)&&(arbeit==null||arbeit.akteur!="dorf.feldkraft"||(arbeit.phase!=1&&arbeit.phase!=2));}
 bool BoteGeeignet(Marktbedarf b,out string akteur,out Vector2 ort){
  akteur="";ort=default;if(b==null)return false;
  if(b.Ziel==0&&BoteFeldkraftFrei(b)){akteur="dorf.feldkraft";ort=Wirtschaft.NpcOrt;return true;}
  if(b.Ziel==4&&VorortKraftArbeitet()){akteur=Vorortkraft.Id;ort=VorortPerson.Ort;return true;}
  if(b.Ziel==1&&b.AgrarFracht>0){string[] kandidaten={MuellerPerson,BaeckerPerson};foreach(var id in kandidaten){var person=WirtschaftFach(id);var arbeit=AktuelleBerufsaktion;if(person==null||person.phase!=0||DorfFuehrt(id)||person.hpGesetzt&&person.hp<=0||SiedlungsBauGefahr(person.Ort)||arbeit!=null&&arbeit.akteur==id&&(arbeit.phase==1||arbeit.phase==2))continue;akteur=id;ort=person.Ort;return true;}}
  return false;
 }
 bool BoteKandidat(Marktbedarf b,out string akteur,out Vector2 ort){if(!BoteGeeignet(b,out akteur,out ort)||!BedarfBewohnerVorhanden()||!BedarfKontakt(ort,BedarfBewohnerOrt(),3)){akteur="";return false;}return true;}
 void BoteAufsuchen(Marktbedarf b,float dt){
  if(b==null||b.Status<1||b.Status>3||b.SeitMangel<15||!BoteGeeignet(b,out _,out var ziel)||!BedarfBewohnerSicher())return;
  Vector2 ort=BedarfBewohnerOrt();if(BedarfKontakt(ort,ziel,3))return;
  if(!b.AufsuchAktiv){b.AufsuchAktiv=true;b.AufsuchOrt=ort;geaendert=true;}
  if(b.AufsuchWeg==null||b.AufsuchIndex>=b.AufsuchWeg.Count){if(botenWarte>0)return;botenWarte=5;var weg=new List<Vector2>();if(b.Ziel==4){if(!BedarfDirekt(ort,ziel,.38f))return;weg.Add(ziel);}else if(!g.suche.Finde(ort,ziel,Offen,weg)||weg.Count==0||(weg[weg.Count-1]-ziel).sqrMagnitude>9)return;b.AufsuchWeg=weg;b.AufsuchIndex=0;}
  float rest=1.35f*dt;int n=0;while(rest>0&&n++<64&&b.AufsuchIndex<b.AufsuchWeg.Count){Vector2 delta=b.AufsuchWeg[b.AufsuchIndex]-ort;float d=delta.magnitude;if(d<.1f){b.AufsuchIndex++;continue;}float l=Mathf.Min(d,rest,.18f);var next=ort+delta/d*l;if(!BedarfDirekt(ort,next,.38f)){b.AufsuchWeg=null;break;}Vector2 q=g.Gehe(ort,next-ort,.38f,Offen,b.Ziel==4);float bewegt=Vector2.Distance(ort,q);if(bewegt<.001f){b.AufsuchWeg=null;break;}ort=q;rest-=bewegt;b.AufsuchOrt=q;geaendert=true;if(BedarfKontakt(ort,ziel,3))break;}
 }
 internal bool BotPunkt(Vector2 q)=>g.Frei(q,.34f,Offen,true,true)&&Wasserreise.Tiefe(g,q)<.2f&&!PersonFest(q);
 // Körper, die zu sehen sind, aber in keiner Hindernisliste stehen (Äste, Mühle, Ofen).
 bool PersonFest(Vector2 q)=>KarrenKoerper!=null&&g.Bruch&&(FussFest(q)||FestFuerLeute(q)||AmAusbilder(q)||AmPfosten(q)||FussSperre(q));
 public bool PersonFestProbe(Vector2 q)=>PersonFest(q);
 // Pfosten der Wegtafeln sind auch zu Fuß im Weg.
 Vector2 pfostenOrt;bool pfostenNahe;Action<Vector2> pfostenPruefer;
 bool AmPfosten(Vector2 q){
  if(KarrenPfosten==null)return false;pfostenPruefer??=x=>{if((x-pfostenOrt).sqrMagnitude<.16f)pfostenNahe=true;};
  pfostenOrt=q;pfostenNahe=false;KarrenPfosten(pfostenPruefer);return pfostenNahe;
 }
 bool BotDirekt(Vector2 a,Vector2 b){int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));for(int i=0;i<=n;i++)if(!BotPunkt(Vector2.Lerp(a,b,(float)i/n)))return false;return true;}
 bool BotenStart(Marktbedarf b){
  if(b==null||b.Status<1||b.Status>3||b.SeitMangel<15||Bote!=null||Markt.routen.Count!=1)return BoteScheitert("Bedarf/Zeit/Reise");if(!BedarfBewohnerSicher())return BoteScheitert("Auftraggeber nicht erreichbar");
  var r=Markt.routen[0];if(r.HandelsNr!=b.Reise||r.Weg==null||r.Weg.Count<2)return BoteScheitert("Wagenroute fehlt");
  if(!BoteKandidat(b,out string akteur,out Vector2 start))return BoteScheitert("Kein freier erreichbarer Bewohner");Vector2 ende=r.Weg[r.Weg.Count-1];var weg=new List<Vector2>{start};
  if(b.Ziel==4){if(!BedarfGespraechsplatz(out var neben)||!BotDirekt(start,neben)||!VorortWagenHalt(out var halt)||!BotDirekt(neben,halt)||!BotDirekt(halt,ende))return BoteScheitert("Vorortanschluss versperrt");weg.Add(neben);weg.Add(halt);weg.Add(ende);}
  else{var anschluss=new List<Vector2>();if(!g.suche.Finde(start,ende,Offen,anschluss)||anschluss.Count==0)return BoteScheitert("Innerer Anschluss fehlt");foreach(var q in anschluss)weg.Add(q);if(!BotDirekt(weg[weg.Count-1],ende))return BoteScheitert("Anschlussende versperrt");weg.Add(ende);}
  for(int i=r.Weg.Count-2;i>=1;i--)weg.Add(r.Weg[i]);if(weg.Count>2048)return BoteScheitert("Zu viele Wegpunkte");
  // The booked wagon polyline is the planned route; moving on it still
  // checks the actual ground, water and every dynamic obstruction each step.
  float laenge=0;for(int i=1;i<weg.Count;i++)laenge+=Vector2.Distance(weg[i-1],weg[i]);
  if(laenge<1)return BoteScheitert("Weg zu kurz");BoteStartGrund="";Markt.bote=new Botengang{id="bote."+b.Reise,akteur=akteur,ort=start,start=start,sichtung=start,zeit=0,hp=akteur==Vorortkraft.Id?VorortPerson.hp:WirtschaftFach(akteur)!=null?WirtschaftFach(akteur).hp:100,frist=laenge/1.35f*2+60,reise=b.Reise,ziel=b.Ziel,weg=weg,index=1,sichtungZeit=k.zeit};FolgenBote(Markt.bote,"unterwegs","markt."+b.Ziel,"bereit",ortszeuge:true);geaendert=true;return true;
 }
 void BotenTick(float dt){
  if(dt<=0)return;var b=Markt.bedarf;var bot=Bote;
  if(bot==null){botenWarte-=dt;BoteAufsuchen(b,dt);if(botenWarte<=0){botenWarte=5;if(BotenStart(b))bot=Bote;}if(bot==null)return;}
  if(bot.phase==3)return;bot.zeit=Mathf.Min(10000000,bot.zeit+dt);if(bot.zeit>=bot.frist&&!bot.gesucht){bot.gesucht=true;FolgenBote(bot,"ausgeblieben","markt."+bot.ziel,"erwartet","botenerwartung",true);geaendert=true;}
  boteZeugenZeit-=dt;if(boteZeugenZeit<=0){boteZeugenZeit=1;
   if(p.hp>0&&BedarfSichtbar(p.ort,bot.ort)){bot.spielerSichtung=bot.ort;bot.spielerZeit=k.zeit;bot.spielerHatSichtung=true;geaendert=true;}
   if(b!=null&&b.Reise==bot.reise&&BedarfBewohnerVorhanden()&&BedarfSichtbar(BedarfBewohnerOrt(),bot.ort)){bot.sichtung=bot.ort;bot.sichtungZeit=k.zeit;geaendert=true;}
  }
  if(bot.phase==2){geaendert=true;return;}
  if(bot.angreifer!=0){var w=k.Wacht(bot.angreifer);if(w!=null&&w.hp>0){geaendert=true;return;}bot.angreifer=0;}
  // Existing non-boss adversaries only, never created or inferred at a distance.
  boteGegnerZeit-=dt;if(boteGegnerZeit<=0){boteGegnerZeit=.5f;foreach(var w in k.gegner){if(w==null||w.hp<=0||w.Boss>=0||IstGeleitAngreifer(w)||(p.ort-w.ort).sqrMagnitude<100||(w.ort-bot.ort).sqrMagnitude>36||!BedarfSichtbar(w.ort,bot.ort))continue;bot.angreifer=w.id;geaendert=true;return;}}
  if(bot.phase==0&&Markt.routen.Count==1){var r=Markt.routen[0];if(r.HandelsNr==bot.reise&&BedarfSichtbar(bot.ort,Handelsposition(r))){bot.beobachtet=true;bot.beobachtung=Handelsposition(r);bot.beobachtungZeit=k.zeit;FolgenAngriffBeobachten(r,BoteAkteur(bot),bot.ort);bot.phase=1;bot.index=Mathf.Max(0,bot.index-1);}}
  float rest=1.35f*dt;int schritte=0;
  while(rest>0&&schritte++<128){if(bot.index<0||bot.index>=bot.weg.Count){if(bot.phase==0){bot.phase=1;bot.index=bot.weg.Count-2;continue;}
   // Reaching the old departure point does not deliver a message to an
   // absent or fleeing person. Approach the real recipient if possible.
   if(b==null||b.Reise!=bot.reise||!BedarfBewohnerVorhanden())break;Vector2 empfang=BedarfBewohnerOrt();
   if((bot.ort-empfang).sqrMagnitude>9||!BedarfSichtbar(bot.ort,empfang)){Vector2 empDelta=empfang-bot.ort;float empLaenge=Mathf.Min(empDelta.magnitude,rest,.5f);if(empLaenge<=.001f||!BotDirekt(bot.ort,bot.ort+empDelta.normalized*empLaenge))break;Vector2 empAlt=bot.ort;BotePosition(bot,g.Gehe(bot.ort,empDelta.normalized*empLaenge,.34f,Offen,true));float bewegt=Vector2.Distance(empAlt,bot.ort);if(bewegt<.001f)break;bot.winkel=Winkel(empDelta);rest-=bewegt;geaendert=true;continue;}
   bot.phase=3;var fach=WirtschaftFach(bot.akteur);if(fach!=null){if(!FachWeg(fach,fach.Arbeitsort,2)){fach.phase=2;fach.weg=null;fach.warte=3;fach.grund="Rückweg blockiert";}fachBotenRueck=fach.id;}if(Folgen!=null)Folgen.Begegnung(BoteAkteur(bot),"markt."+bot.ziel,FolgenZeit);FolgenBote(bot,"zurueck","markt."+bot.ziel,bot.gefunden?"gefunden":"unterwegs",ortszeuge:true);if(bot.beobachtet&&bot.beobachtungZeit>b.SichtungZeit){b.Sichtung=bot.beobachtung;b.SichtungZeit=bot.beobachtungZeit;}geaendert=true;break;}
   Vector2 ziel=bot.weg[bot.index],delta=ziel-bot.ort;float d=delta.magnitude;if(d<.05f||d<2.5f&&BoteUmgeht(bot,ziel)){bot.index+=bot.phase==0?1:-1;continue;}
   float l=Mathf.Min(d,rest,.5f);Vector2 q=bot.ort+delta/d*l;if(!BotDirekt(bot.ort,q)){if(s.wegstaemme!=null)foreach(var st in s.wegstaemme)if(st!=null&&st.aktiv&&StammAbstand(bot.ort,st.a,st.b)<=2.2f){StammArbeiten(st.id,BoteAkteur(bot),dt);break;}break;}var alt=bot.ort;BotePosition(bot,DorfSchritt(BoteAkteur(bot),bot.ort,q-bot.ort,l));float moved=Vector2.Distance(alt,bot.ort);if(moved<.001f)break;bot.winkel=Winkel(delta);rest-=moved;geaendert=true;
  }
 }
 // Liegt der nächste Wegpunkt unter dem Wagen oder hinter dem Boten, zählt der übernächste.
 bool BoteUmgeht(Botengang bot,Vector2 ziel){int n=bot.index+(bot.phase==0?1:-1);if(n<0||n>=bot.weg.Count)return false;return KarrenTiefe(ziel,.32f)>0||(bot.weg[n]-bot.ort).sqrMagnitude<(ziel-bot.ort).sqrMagnitude&&BotDirekt(bot.ort,bot.weg[n]);}
 bool BoteGegner(Wache m,float dt){var b=Bote;if(b==null||b.phase==2||b.phase==3||b.angreifer!=m.id||(p.ort-m.ort).sqrMagnitude<100)return false;
  Vector2 delta=b.ort-m.ort;bool sicht=BedarfSichtbar(m.ort,b.ort);m.starr=Mathf.Max(0,m.starr-dt);m.gesang=Mathf.Max(0,m.gesang-dt);m.schlag=Mathf.Max(0,m.schlag-dt);m.warten=Mathf.Max(0,m.warten-dt);m.bewegt=false;
  if(m.starr<=0&&m.gesang<=0){m.winkel=Winkel(delta);if(delta.magnitude>1.3f){var alt=m.ort;Vector2 schritt=Vector2.ClampMagnitude(delta,dt*m.tempo);if(BotDirekt(m.ort,m.ort+schritt))m.ort=g.Gehe(m.ort,schritt,m.r,Offen,true);m.bewegt=(m.ort-alt).sqrMagnitude>.000001f;}else if(m.warten<=0&&sicht){k.zeichen.Add(new Zeichen{wer=m.id,form="disc",art="hit",ort=b.ort,r=1.25f,dauer=.7f,schaden=m.kraft,c=m.farbe});m.gesang=.7f;m.ansage=.7f;m.warten=2.2f;}}
  m.schritt=Mathf.Lerp(m.schritt,m.bewegt?1:0,Mathf.Min(1,dt*12));m.spur+=dt*m.schritt;return true;
 }
 void BoteTreffer(Zeichen a){var b=Bote;if(b==null||b.phase>=2||b.angreifer!=a.wer||!a.Trifft(b.ort,.34f))return;b.hp=Mathf.Max(0,b.hp-Mathf.Max(1,a.schaden));DorfRufen(BoteAkteur(b),"schmerz");if(b.akteur==Vorortkraft.Id&&VorortPerson!=null)VorortPerson.hp=b.hp;var fach=WirtschaftFach(b.akteur);if(fach!=null){fach.hp=b.hp;fach.hpGesetzt=true;}if(b.hp<=0){b.rueckIndex=b.phase==0?b.index-1:b.index;b.phase=2;FolgenBote(b,"verletzt","gegner."+a.wer,"unterwegs");b.angreifer=0;}geaendert=true;}
 public bool BoteAnnehmen(){var b=Bote;if(b==null||!b.gesucht||b.angenommen||b.phase==3||!BedarfNaheBewohner(Markt.bedarf)||p.hp<=0)return false;b.angenommen=true;geaendert=true;return true;}
 public bool BoteKannSprechen(){var bot=Bote;return bot!=null&&bot.phase<2&&(p.ort-bot.ort).sqrMagnitude<=9&&BedarfSichtbar(p.ort,bot.ort);}
 public bool BoteBefragen(){var bot=Bote;var bed=Markt.bedarf;if(bot==null||bot.phase>=2||bed==null||bed.Reise!=bot.reise||(p.ort-bot.ort).sqrMagnitude>9||!BedarfSichtbar(p.ort,bot.ort))return false;if(Folgen!=null)Folgen.Begegnung(BoteAkteur(bot),"spieler",FolgenZeit);if(!bot.beobachtet)return false;bed.SpielerSichtung=bot.beobachtung;bed.SpielerSichtungZeit=bot.beobachtungZeit;bed.SpielerHatSichtung=true;geaendert=true;return true;}
 public bool BoteVorOrt(){var b=Bote;return b!=null&&b.angenommen&&b.phase==2&&(p.ort-b.ort).sqrMagnitude<=9&&BedarfSichtbar(p.ort,b.ort);}
 public bool BoteFinden(){var b=Bote;if(b==null||!b.angenommen||b.phase!=2||(p.ort-b.ort).sqrMagnitude>9||!BedarfSichtbar(p.ort,b.ort)||p.hp<=0||k.gefahr>0)return false;b.gefunden=true;if(Folgen!=null){var verwundet=Folgen.VorgangNachUrsache(b.id+".botenstatus.verletzt");if(verwundet!=null)Folgen.Beobachte(verwundet.id,"spieler",FolgenZeit,"verletzte person vor ort");}FolgenBote(b,"gefunden","spieler","verletzt",ortszeuge:true);b.hp=30;if(b.akteur==Vorortkraft.Id&&VorortPerson!=null)VorortPerson.hp=b.hp;var fach=WirtschaftFach(b.akteur);if(fach!=null){fach.hp=b.hp;fach.hpGesetzt=true;}b.phase=1;b.index=Mathf.Max(0,Mathf.Min(b.rueckIndex,b.weg.Count-1));geaendert=true;return true;}
 public bool BoteSichtungMelden(){var b=Bote;if(b==null||!b.spielerHatSichtung||b.spielerZeit<=b.sichtungZeit||!BedarfNaheBewohner(Markt.bedarf))return false;b.sichtung=b.spielerSichtung;b.sichtungZeit=b.spielerZeit;geaendert=true;return true;}
 public bool BoteLohn(){var b=Bote;if(b==null||b.phase!=3||!b.gefunden||b.lohn||!BedarfNaheBewohner(Markt.bedarf)||p.hp<=0||Markt.muenzen>int.MaxValue-15)return false;var w=Wirtschaft?.buch;var id=BedarfAuftraggeberId();if(w==null||string.IsNullOrEmpty(id)||!w.SpielAuszahlung(id,15,ref Markt.muenzen))return false;b.lohn=true;AuftragEP();geaendert=true;return true;}
}
}
