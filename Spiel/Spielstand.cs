using UnityEngine;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
namespace Aschflut {
// Store native profiles separately from the legacy game. Each voyage has
// its own parked encounter, while a given item id has one single owner.
public static class Spielstand {
 [Serializable]class Umschlag {public string inhalt,pruefsumme;}
 public static string Ordner=>Path.Combine(Ablauf.Pruefstart?Ablauf.report:Ablauf.DatenOrdner,"Spielstaende");
 public static string Pfad(int hero,bool demo=false)=>Path.Combine(demo&&hero<EigenAb?Path.Combine(Ordner,"Glockenbruch-Demo"):Ordner,"Reise"+hero+".json");
 // Plätze 0..5 sind die sechs Bestandsfiguren, ab 6 stehen selbst erstellte Figuren mit Chronik.platz = Platznummer.
 public const int EigenAb=6,EigenAnzahl=6;
 public static int Vorlage(Chronik s){int p=Reisegesicht.Profil(s.figurenId);return p>=3?p:s.hero;}
 public static int Platz(Chronik s)=>s.platz>=EigenAb?s.platz:Vorlage(s);
 static bool PlatzPasst(Chronik s,int nr){if(nr>=EigenAb)return nr<EigenAb+EigenAnzahl&&s.platz==nr&&s.gestalt!=null&&!string.IsNullOrEmpty(s.gestalt.name);return s.platz==0;}
 static string Pruefen(string text){
    using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
 }
 static void Muss(bool ok,string was){if(!ok)throw new InvalidDataException(was);}
 static bool Zahl(float a)=>!float.IsInfinity(a)&&!float.IsNaN(a);
 static bool Lage(Vector2 v)=>Zahl(v.x)&&Zahl(v.y)&&v.sqrMagnitude<1000000;
 static bool LeereWeide(Weidewirtschaft w)=>w==null||string.IsNullOrEmpty(w.Name)&&w.Takt==0&&w.Folge==0&&w.Rest==0&&w.X==0&&w.Z==0&&!w.Pausiert&&!w.Frost&&!w.WasserNah&&w.BewuchsT==0&&w.BewuchsAnfangT==0&&w.RaufeT==0&&w.TrogT==0&&w.HaufenT==0&&w.DungRestT==0&&w.Duengung==0&&w.Unterstand==0&&w.UeberweidetStd==0&&w.Verendet==0&&w.WachsT==0&&w.WeideGefressenT==0&&w.HeuGeerntetT==0&&w.HeuGeliefertE==0&&w.HeuEntnommenT==0&&w.HeuGefressenT==0&&w.DungErzeugtT==0&&w.DungAusgebrachtT==0&&w.DungVerlorenT==0&&w.MilchErzeugtE==0&&w.MilchGemolkenE==0&&w.MilchGeliefertE==0&&w.MilchVerdorbenE==0&&w.MilchVerworfenE==0&&w.MilchVerlorenE==0&&(w.Tiere==null||w.Tiere.Count==0)&&(w.Ausstehend==null||w.Ausstehend.Count==0)&&(w.Vorfaelle==null||w.Vorfaelle.Count==0);
 static bool LeeresOrtsbild(Ortsbild o)=>o==null||string.IsNullOrEmpty(o.Ortsname)&&o.Takt==0&&o.Tag==0&&o.Kopfzahl==0&&o.Investiert==0&&o.Muenzen==0&&o.RohEinwohner==0&&o.RohWachausruestung==0&&o.RohGebaeudezustand==0&&o.RohWerkzeug==0&&o.RohHaendlerware==0&&o.StufeEinwohner==0&&o.StufeWachausruestung==0&&o.StufeGebaeudezustand==0&&o.StufeWerkzeug==0&&o.StufeHaendlerware==0&&o.GradEinwohner==0&&o.GradWachausruestung==0&&o.GradGebaeudezustand==0&&o.GradWerkzeug==0&&o.GradHaendlerware==0&&(o.Historie==null||o.Historie.Count==0);
 // Nur die Spielerin im erweiterten Glockenbruch darf die ganze Welt nutzen.
 // Für Gegner, Fundstücke und andere Altdaten bleibt die alte Grenze bestehen.
 static bool FigurenLage(Vector2 v,int id)=>id==2?Zahl(v.x)&&Zahl(v.y)&&v.x>=-10000&&v.x<10000&&v.y>=-10000&&v.y<10000:Lage(v);
 public static void Teste(Chronik s,int hero){
    if(s!=null&&hero>=EigenAb){Muss(PlatzPasst(s,hero),"Platz");hero=Vorlage(s);}else Muss(s!=null&&PlatzPasst(s,hero),"Platz");
    Muss(s!=null&&s.format==1&&s.modus>=0&&s.modus<=2&&((hero>=0&&hero<3&&s.hero==hero&&string.IsNullOrEmpty(s.figurenId))||(hero>=3&&hero<=5&&s.hero==1&&hero==Reisegesicht.Profil(s.figurenId))),"Profil");
    Muss(Zahl(s.folgenRest)&&s.folgenRest>=0&&s.folgenRest<2.01f,"Folgenzeit");
    if(s.wegstaemme!=null){Muss(s.wegstaemme.Count<=32,"Wegereignisse");var stammIds=new HashSet<string>();foreach(var st in s.wegstaemme)Muss(st!=null&&!string.IsNullOrEmpty(st.id)&&stammIds.Add(st.id)&&FigurenLage(st.a,2)&&FigurenLage(st.b,2)&&FigurenLage(st.pruefpunkt,2)&&(!st.baumQuelle||FigurenLage(st.baumOrt,2))&&Zahl(st.radius)&&st.radius>=.1f&&st.radius<=1&&Zahl(st.krone)&&st.krone>=0&&st.krone<=1.5f&&Zahl(st.arbeit)&&st.arbeit>=0&&st.arbeit<=12&&st.vorgang>0&&(!st.lohn||!st.aktiv),"Wegereignis");}
    Muss(s.runen.Length==6&&s.gefunden.Length==6&&s.aktiv.Length==6&&s.Punkte>=0,"Verteilung");
    Muss(s.level>=1&&s.level<=20&&s.stil>=0&&s.stil<4&&s.splitter>=0&&s.seed>0&&s.seed<int.MaxValue&&s.weltsaat>=0&&s.weltsaat<int.MaxValue,"Fortschritt");
    Muss(Herkunft.Gueltig(s.herkunft),"Herkunft");Fahrt.HaengestellenPruefen(s);
    foreach(var q in s.reisen)if(q!=null){ // Marken sind reine Merkhilfe: Unbrauchbares wird verworfen, nie der Stand.
      q.marken??=new List<Kartenmarke>();q.marken.RemoveAll(m=>m==null||!Zahl(m.ort.x)||!Zahl(m.ort.y));
      if(q.marken.Count>Fahrt.MaxMarken)q.marken.RemoveRange(Fahrt.MaxMarken,q.marken.Count-Fahrt.MaxMarken);
      if(q.heimort<0||q.heimort>1)q.heimort=0;
    }
    s.splitterlicht=Splitterlicht.Pruefe(s.splitterlicht);
    Muss(Herkunft.ArtGueltig(s.art),"Art");
    if(s.gestalt!=null){if(s.gestalt.Leer)s.gestalt=null;else{string gestaltFehler=s.gestalt.Fehler();Muss(gestaltFehler==null,"Gestalt "+gestaltFehler);}}
    if(s.vorrat==null||s.vorrat.Length==0)s.vorrat=new int[6]; // Vor der Jagdwerkbank
    Muss(s.vorrat.Length==6&&s.wunsch>=0&&s.wunsch<=9,"Materialbeutel");
    foreach(int n in s.vorrat)Muss(n>=0,"Werkstoff");
    if(s.berufsfolge<=0)s.berufsfolge=1;
    if(s.berufskenntnisse!=null){var schluessel=new HashSet<string>();foreach(var e in s.berufskenntnisse){
      Muss(e!=null&&Fahrt.BerufAkteurGueltig(e.akteur)&&Fahrt.BerufIdBekannt(e.berufId)&&e.xp>=0&&e.xp<=Fahrt.BerufMaxXp&&e.letzteBuchung>=0&&e.letzteBuchung<s.berufsfolge&&e.altBis>=0&&e.altBis<=e.letzteBuchung&&schluessel.Add(e.akteur+"|"+e.berufId),"Berufskenntnisse");
      if(e.letzteBuchung>0&&(e.buchungen==null||e.buchungen.Count==0)){e.altBis=e.letzteBuchung;e.buchungen=new List<int>();}
      if(e.buchungen!=null){var berufsIds=new HashSet<int>();foreach(var id in e.buchungen)Muss(id>e.altBis&&id<s.berufsfolge&&id<=e.letzteBuchung&&berufsIds.Add(id),"Berufsbuchungen");}
    }}
    var arbeit=s.berufsvorgang;
    if(arbeit!=null&&arbeit.id==0&&arbeit.phase==0&&string.IsNullOrEmpty(arbeit.akteur)&&string.IsNullOrEmpty(arbeit.aktion)&&arbeit.dauer==0&&!arbeit.gebucht)s.berufsvorgang=arbeit=null;
    if(arbeit!=null){
      Muss(arbeit.id>0&&arbeit.id<s.berufsfolge&&arbeit.phase>=1&&arbeit.phase<=3&&!string.IsNullOrEmpty(arbeit.akteur)&&!string.IsNullOrEmpty(arbeit.ortId)&&!string.IsNullOrEmpty(arbeit.rolle)&&!string.IsNullOrEmpty(arbeit.aktion)&&!string.IsNullOrEmpty(arbeit.werkzeug)&&
        Zahl(arbeit.x)&&Zahl(arbeit.z)&&Math.Abs(arbeit.x)<10000&&Math.Abs(arbeit.z)<10000&&Zahl(arbeit.dauer)&&arbeit.dauer>0&&arbeit.dauer<=3600&&Zahl(arbeit.fortschritt)&&arbeit.fortschritt>=0&&arbeit.fortschritt<=arbeit.dauer&&arbeit.gebucht==(arbeit.phase==3),"Berufsaktion");
    }
    // Auch der optionale Bergdienst kommt als leere Huelle zurueck; nur eine nachweislich leere Huelle wird verworfen.
    if(s.berg!=null&&s.berg.version==0&&string.IsNullOrEmpty(s.berg.grube)&&!s.berg.npcBereit&&(s.berg.arbeiter==null||s.berg.arbeiter.Count==0)&&s.berg.gidFolge==0)s.berg=null;
    if(s.berg!=null){string bergFehler=Bergdienst.Fehler(s.berg,s.berufsfolge);Muss(bergFehler==null,"Bergdienst "+bergFehler);}
    var wd=s.wirtschaftDorf;
    // Unity can materialize optional nested serializable classes as empty
    // objects even in profiles written before this feature. Only discard a
    // provably empty shell, never a partially populated economy.
    if(wd!=null&&string.IsNullOrEmpty(wd.id)&&wd.feld==0&&wd.feldkraftLohnId==0&&wd.personBuchfolge==0&&(wd.feldkraftOffeneLoehne==null||wd.feldkraftOffeneLoehne.Count==0)&&(wd.personenBuch==null||wd.personenBuch.Count==0)&&!wd.sichel&&!wd.schaufel&&!wd.brotschieber&&!wd.npcBereit&&!wd.npcSichel&&wd.npcX==0&&wd.npcZ==0&&
       (wd.x==null||wd.x.Length==0)&&(wd.z==null||wd.z.Length==0)&&
       LeereWeide(wd.weide)&&LeeresOrtsbild(wd.ortsbild)&&
       (wd.buch==null||!wd.buch.Eroeffnet&&!wd.buch.Pausiert&&wd.buch.Takt==0&&wd.buch.Folge==0&&wd.buch.Rest==0&&wd.buch.GeldEingelegt==0&&
        (wd.buch.Orte==null||wd.buch.Orte.Count==0)&&(wd.buch.Akteure==null||wd.buch.Akteure.Count==0)&&
        (wd.buch.Felder==null||wd.buch.Felder.Count==0)&&(wd.buch.Fracht==null||wd.buch.Fracht.Count==0)&&
        (wd.buch.Strecken==null||wd.buch.Strecken.Count==0)&&(wd.buch.Vorfaelle==null||wd.buch.Vorfaelle.Count==0)&&
        (wd.buch.Waagebuch==null||wd.buch.Waagebuch.Count==0)))s.wirtschaftDorf=wd=null;
    if(wd!=null){
      Muss(wd.id=="glockenbruch.dorfwirtschaft"&&wd.feld>0&&wd.buch!=null&&wd.x!=null&&wd.z!=null&&wd.x.Length==3&&wd.z.Length==3,"Dorfwirtschaft");
      for(int i=0;i<3;i++)Muss(Lage(new Vector2(wd.x[i],wd.z[i])),"Wirtschaftsplatz");
      if(wd.npcBereit)Muss(Lage(wd.NpcOrt)&&wd.npcSichel,"Feldkraft");
      Muss(wd.feldkraftLohnId>=0&&wd.feldkraftLohnId<s.berufsfolge&&wd.personBuchfolge>=0,"Personenkonto-Belege");
      if(wd.feldkraftOffeneLoehne!=null){int vorher=wd.feldkraftLohnId;Muss(wd.feldkraftOffeneLoehne.Count<=256,"Zu viele offene Löhne");foreach(int id in wd.feldkraftOffeneLoehne){Muss(id>vorher&&id<s.berufsfolge,"Offener Lohn");vorher=id;}}
      if(wd.personenBuch!=null){int letzte=0;Muss(wd.personenBuch.Count<=128,"Zu viele Personenbelege");foreach(var be in wd.personenBuch){Muss(be!=null&&be.nr>letzte&&be.nr<=wd.personBuchfolge&&be.arbeit>=0&&!string.IsNullOrEmpty(be.art)&&be.ware!=null,"Personenbeleg");letzte=be.nr;}}
      var ow=wd.buch;Muss(ow.Orte!=null&&ow.Orte.Count>=1&&ow.Orte.Count<=2&&ow.Akteure!=null&&ow.Felder!=null&&ow.Fracht!=null&&ow.Fracht.Count<=256&&ow.Akt("spieler")!=null&&ow.Akt("spieler").Spieler&&ow.Akt("spieler").Geld==0&&ow.Akt("dorf.hof")!=null&&ow.Akt("dorf.muehle")!=null&&ow.Akt("dorf.baecker")!=null,"Wirtschaftsakteure");
      if(wd.fachleute!=null&&wd.fachleute.Length>0){Muss(wd.fachleute.Length==2,"Fachpersonen");for(int i=0;i<2;i++){
       var a=wd.fachleute[i];string id=i==0?Fahrt.MuellerPerson:Fahrt.BaeckerPerson,beruf=i==0?"mueller":"baecker",werkzeug=i==0?"mehlschaufel":"brotschieber",betrieb=i==0?"dorf.muehle":"dorf.baecker";
       Muss(a!=null&&a.id==id&&a.beruf==beruf&&a.werkzeug==werkzeug&&a.betrieb==betrieb&&ow.Akt(id)?.Betrieb=="personenkonto"&&ow.Akt(id).Eigentuemer==id&&Lage(a.Ort)&&Lage(a.Arbeitsort)&&Zahl(a.hunger)&&a.hunger>=0&&a.hunger<=100&&Zahl(a.ruhe)&&a.ruhe>=0&&a.ruhe<=300&&Zahl(a.warte)&&a.warte>=0&&Zahl(a.stillstand)&&a.stillstand>=0&&a.phase>=0&&a.phase<=5&&(!a.hpGesetzt||Zahl(a.hp)&&a.hp>=0&&a.hp<=100)&&a.lohnSumme>=0&&a.arbeitZuletzt>=0&&a.arbeitZuletzt<s.berufsfolge,"Fachperson");
       if(a.weg!=null){Muss(a.weg.Count<=2048&&a.wegIndex>=0&&a.wegIndex<=a.weg.Count,"Fachweg");foreach(var q in a.weg)Muss(Lage(q),"Fachwegpunkt");}else Muss(a.phase!=1&&a.phase!=3&&a.phase!=5,"Fachweg fehlt");
       if(a.phase==1)Muss(a.quelle=="essen"||a.quelle==(i==0?"dorf.hof":"dorf.muehle"),"Fachziel");
       if(a.haus==0)Muss(a.siedlung==0&&a.phase!=3&&a.phase!=4&&a.phase!=5,"Fachwohnung fehlt");else{
        Siedlungsbau haus=null;if(s.siedlungen!=null)foreach(var ort in s.siedlungen)if(ort!=null&&ort.id==a.siedlung&&ort.gebiet==2&&ort.bauten!=null)foreach(var h in ort.bauten)if(h!=null&&h.id==a.haus&&Siedlungen.IstWohnung(h.art))haus=h;
        bool belegt=false;if(s.siedlungsZukunft?.orte!=null)foreach(var ort in s.siedlungsZukunft.orte)if(ort!=null&&ort.id==a.siedlung&&ort.gebiet==2&&ort.externe!=null)foreach(var e in ort.externe)if(e!=null&&e.akteur==id&&e.arbeit=="wirtschaft."+beruf&&e.haus==a.haus)belegt=true;
        Muss(haus!=null&&belegt,"Fachwohnung");if(a.phase==4)Muss((a.Ort-Siedlungen.Bett(haus)).sqrMagnitude<.25f,"Fachperson nicht am Bett");
       }
      }}
      if(ow.Orte.Count==2){var kaeufer=ow.Akt("person.bedarf.kohlenwald");var transport=ow.Akt("haendler.agrar.glockenbruch");Muss(!string.IsNullOrEmpty(ow.Orte[1].Name)&&kaeufer!=null&&kaeufer.Ort==1&&kaeufer.Betrieb=="bedarfsmarkt"&&kaeufer.Eigentuemer==kaeufer.Id&&transport!=null&&transport.Ort==0&&transport.Art==5&&transport.Karren==1&&ow.Strecke(0,1)!=null,"Agrarorte");}
      var frachtIds=new HashSet<int>();int aktiveAgrar=0;foreach(var f in ow.Fracht){
       Muss(f!=null&&f.Id>0&&f.Id<=ow.Folge&&frachtIds.Add(f.Id)&&f.Quelle==0&&f.Ziel==1&&f.Menge>=0&&f.Menge<=12&&f.Einzelpreis>=0&&f.Fahrt>=0&&f.Treuhand>=0&&f.Zustand>=1&&f.Zustand<=5&&f.Kaeufer=="person.bedarf.kohlenwald"&&f.Transport=="haendler.agrar.glockenbruch"&&(f.Ware=="getreide"||f.Ware=="mehl"||f.Ware=="brot"||f.Ware=="milch")&&ow.Akt(f.Verkaeufer)!=null&&f.Posten!=null,"Agrarfracht");
       int posten=0;foreach(var x in f.Posten){Muss(x!=null&&x.Ware==f.Ware&&x.Menge>0,"Agrarposten");posten+=x.Menge;}Muss(f.Zustand==1?posten==f.Menge:posten==0,"Agrarmenge");
       if(f.Zustand==1){aktiveAgrar++;bool vorhanden=false;if(s.markt?.routen!=null)foreach(var route in s.markt.routen)if(route!=null&&route.AgrarFracht==f.Id&&route.Menge==f.Menge)vorhanden=true;Muss(vorhanden,"Agrarfracht ohne Händler");}
      }if(ow.Orte.Count==2)Muss(ow.Akt("haendler.agrar.glockenbruch").KarrenBelegt==aktiveAgrar&&aktiveAgrar<=1,"Agrarkarrenbelegung");
      Muss(ow.Bilanz()==null,"Wirtschaftsbilanz");
      if(ow.WeideBelege!=null){var txIds=new HashSet<string>();foreach(var be in ow.WeideBelege)Muss(be!=null&&!string.IsNullOrEmpty(be.tx)&&be.tx.Length<=160&&txIds.Add(be.tx)&&ow.Akt(be.akteur)!=null&&be.menge>0&&be.menge<=Ortswirtschaft.MaxMenge&&(be.zugang?(be.ware=="milch"||be.ware=="heu"):be.ware=="heu"),"Weidebeleg");}
      Muss(wd.ernteMeldungBis>=0&&wd.ernteMeldungBis<=ow.Folge,"Erntemeldungsfolge");var mangel=wd.ernteMangel;if(mangel!=null&&mangel.feld==0&&mangel.status==0&&mangel.schaden==0&&mangel.soll==0&&mangel.offen==0&&mangel.geliefert==0&&mangel.preisVorher==0&&mangel.preisNachher==0&&mangel.letzterBestand==0)wd.ernteMangel=mangel=null;if(mangel!=null)Muss(mangel.feld>0&&mangel.feld<=wd.ernteMeldungBis&&mangel.schaden>0&&mangel.schaden<=100&&mangel.soll==5&&mangel.offen>=0&&mangel.offen<=5&&mangel.geliefert>=0&&mangel.geliefert<=5&&mangel.status>=1&&mangel.status<=3&&(mangel.status==3)==(mangel.offen==0)&&mangel.letzterBestand>=0&&mangel.letzterBestand<=2*Ortswirtschaft.MaxMenge&&mangel.preisVorher>0&&mangel.preisNachher>=0,"Erntemangel");
      if(LeereWeide(wd.weide))wd.weide=null;
      if(wd.weide==null)Muss(ow.WeideBelege==null||ow.WeideBelege.Count==0,"Weidebelege ohne Weide");
        Muss(wd.weideSpielerWasser>=0&&wd.weideSpielerWasser<=4&&wd.weideNpcWasser>=0&&wd.weideNpcWasser<=4&&wd.weideWasserGeschoepft>=0&&wd.weideWasserVerbraucht>=0&&wd.weideWasserVerloren>=0&&(wd.weideSpielerWasser==0||wd.weideNpcWasser==0)&&(long)wd.weideWasserGeschoepft==(long)wd.weideWasserVerbraucht+wd.weideWasserVerloren+wd.weideSpielerWasser+wd.weideNpcWasser&&wd.weideWasserTag>=0&&wd.weideWasserTag<=ow.Tag&&wd.weideWasserHeute>=0&&wd.weideWasserHeute<=40,"Weidewasser");
        Muss(wd.weideNpcWasserVorgang>=0&&wd.weideNpcWasserVorgang<s.berufsfolge&&(wd.weideNpcWasser>0||wd.weideNpcWasserVorgang==0),"Wasserträger");var wasserNot=wd.wasserVorfall;if(wasserNot!=null&&wasserNot.vorgang==0&&wasserNot.status==0&&wasserNot.menge==0&&wasserNot.offen==0&&wasserNot.lohn==0&&wasserNot.ziel==0&&!wasserNot.bezahlt)wd.wasserVorfall=wasserNot=null;if(wasserNot!=null)Muss(wasserNot.vorgang>0&&wasserNot.vorgang<s.berufsfolge&&wasserNot.status>=1&&wasserNot.status<=4&&wasserNot.ziel>=0&&wasserNot.ziel<=1&&wasserNot.menge>=1&&wasserNot.menge<=4&&wasserNot.offen>=0&&wasserNot.offen<=wasserNot.menge&&wasserNot.lohn==5&&(!wasserNot.bezahlt||wasserNot.status==3)&&(wasserNot.status==1?wd.weideNpcWasser==wasserNot.offen: wasserNot.status==2?wd.weideSpielerWasser==wasserNot.offen:wasserNot.offen==0),"Wasservorfall");
      if(wd.weide!=null){
        Muss((string.IsNullOrEmpty(wd.weideEigentuemer)||wd.weideEigentuemer=="dorf.hof")&&(!wd.weideMelkeimer||wd.weideEigentuemer=="dorf.hof"),"Weidebesitz");
        foreach(var kraft in new[]{wd.weideSpielerKraft,wd.weideNpcKraft})if(kraft!=null)Muss(Zahl(kraft.kurz)&&kraft.kurz>=0&&kraft.kurz<=1&&Zahl(kraft.lang)&&kraft.lang>=0&&kraft.lang<=1&&Zahl(kraft.atem)&&kraft.atem>=0&&kraft.atem<=1,"Weidekraft");
        Muss(wd.weide.Name=="weide.glockenbruch.0"&&wd.weide.Takt==ow.Takt&&wd.weide.Rest==0&&wd.weide.Bilanz()==null&&Lage(new Vector2(wd.weide.X,wd.weide.Z)),"Weidewirtschaft");
        foreach(var tier in wd.weide.Tiere){string eig=Fahrt.WeideBesitzer(tier);if(eig!="dorf.hof"){string konto=Ortswirtschaft.WeideKonto(eig);var lager=ow.Akt(konto);Muss((eig=="spieler"||eig=="dorf.feldkraft"&&ow.Akt(eig)!=null)&&lager!=null&&lager.Art==5&&lager.Ort==0&&lager.Betrieb=="weidelager"&&lager.Eigentuemer==eig&&tier.WeideBis<=wd.weide.Tag,"Tierbesitz");}}
        foreach(var post in wd.weide.Ausstehend){if(!string.IsNullOrEmpty(post.Empfaenger)&&post.Empfaenger!="dorf.hof"){string konto=Ortswirtschaft.WeideKonto(post.Empfaenger);var lager=ow.Akt(konto);Muss(lager!=null&&lager.Art==5&&lager.Ort==0&&lager.Betrieb=="weidelager"&&lager.Eigentuemer==post.Empfaenger,"Weide-Eigentumsposten");}}
        long milch=0,heu=0,heuzugang=0;if(ow.WeideBelege!=null)foreach(var be in ow.WeideBelege){if(be.zugang&&be.ware=="milch")milch+=be.menge;else if(be.zugang)heuzugang+=be.menge;else heu+=be.menge;}
        Muss(milch==wd.weide.MilchGeliefertE&&heuzugang==wd.weide.HeuGeliefertE&&heu*Weidewirtschaft.TeilFutter==wd.weide.HeuEntnommenT,"Weideübergabe");
      }
      if(LeeresOrtsbild(wd.ortsbild))wd.ortsbild=null;
      if(wd.ortsbild!=null)Muss(wd.ortsbild.Ort==0&&wd.ortsbild.Takt<=ow.Takt,"Ortsbild");
    }
    var fisch=s.fischdienst;
    if(FischdienstZustand.Leer(fisch))s.fischdienst=null;
    else if(fisch!=null){var fischfehler=Fahrt.FischPruefenZustand(fisch);Muss(fischfehler==null,fischfehler??"Fischdienst");}
    if(s.markt!=null){
       // Unity's inline serializer materializes a null optional class as an empty object.
       var leer=s.markt.siedlungsmarkt;
       if(s.markt.bestand!=null&&(s.markt.bestand.Length==18||s.markt.bestand.Length==30)&&leer!=null&&leer.siedlungId==0&&string.IsNullOrEmpty(leer.name)&&leer.x==0&&leer.z==0)s.markt.siedlungsmarkt=null;
       var aussenLeer=s.markt.aussenmarkt;
       if(aussenLeer!=null&&string.IsNullOrEmpty(aussenLeer.id)&&string.IsNullOrEmpty(aussenLeer.name)&&aussenLeer.x==0&&aussenLeer.z==0&&!aussenLeer.freigegeben)s.markt.aussenmarkt=null;
       bool siedlungsmarkt=s.markt.siedlungsmarkt!=null,aussenmarkt=s.markt.aussenmarkt!=null;
       Muss(s.markt.bestand!=null&&s.markt.bestand.Length==(aussenmarkt?30:siedlungsmarkt?24:18)&&s.markt.muenzen>=0&&s.markt.routen!=null&&s.markt.vorortHeim>=0&&s.markt.vorortHeim<=3,"Markt");
       if(aussenmarkt){var a=s.markt.aussenmarkt;
         Muss(a.id==StauVorort.Id&&a.name==StauVorort.Name&&Zahl(a.x)&&Zahl(a.z)&&Math.Abs(a.x-StauVorort.Markt.x)<.01f&&Math.Abs(a.z-StauVorort.Markt.y)<.01f,"Außenmarkt");
         if(!siedlungsmarkt)for(int j=18;j<24;j++)Muss(s.markt.bestand[j]==0,"Nicht vorhandener Siedlungsmarkt");
         if(!a.freigegeben)for(int j=24;j<30;j++)Muss(s.markt.bestand[j]==0,"Nicht freigegebener Außenbestand");
       }
       if(siedlungsmarkt){var a=s.markt.siedlungsmarkt;bool gefunden=false;
         if(s.siedlungen!=null)foreach(var d in s.siedlungen)if(d!=null&&d.id==a.siedlungId&&d.gebiet==2&&d.name==a.name&&d.x==a.x&&d.z==a.z&&Siedlungen.AnzahlBauten(d,4)>0)gefunden=true;
         Muss(gefunden&&a.name!=null&&Lage(a.P),"Siedlungsmarkt");}
       bool MarktId(int ort)=>ort>=0&&(ort<3||ort==3&&siedlungsmarkt||ort==4&&aussenmarkt&&s.markt.aussenmarkt.freigegeben);
       Muss(MarktId(s.markt.standort)&&(s.markt.richtung==1||s.markt.richtung==-1)&&Zahl(s.markt.wartezeit)&&s.markt.wartezeit>=0&&s.markt.routen.Count<=1,"Handelsreise");
       if(s.markt.naechsteReise<=0)s.markt.naechsteReise=1; // Altstand vor Bedarfsereignissen
       if(s.markt.zieher==null)s.markt.zieher=new Erschoepfung.Zustand();
       var z=s.markt.zieher;
       Muss(Zahl(z.kurz)&&z.kurz>=0&&z.kurz<=1&&Zahl(z.lang)&&z.lang>=0&&z.lang<=1&&Zahl(z.atem)&&z.atem>=0&&z.atem<=1&&Zahl(s.markt.verletzung)&&s.markt.verletzung>=0&&s.markt.verletzung<=100,"Händlerzustand");
       if(s.markt.zugkraft!=null){var tier=s.markt.zugkraft;
         Muss(Zahl(tier.kurz)&&tier.kurz>=0&&tier.kurz<=1&&Zahl(tier.lang)&&tier.lang>=0&&tier.lang<=1&&Zahl(tier.atem)&&tier.atem>=0&&tier.atem<=1,"Zugtierausdauer");}
       var b=s.markt.bedarf;
       // Null optional demand also round-trips through Unity as an empty inline object.
       if(b!=null&&b.Ziel==0&&b.Art==0&&b.Soll==0&&b.Offen==0&&b.Verbraucht==0&&b.Reise==0&&b.Status==0&&b.Ursache==0&&b.Zeit==0&&b.Frist==0&&b.SeitMangel==0&&b.NachbestellOrt==0&&b.Nachbestellt==0&&b.Sichtung==Vector2.zero&&!b.Spur&&!b.Geholfen&&!b.LohnGebucht){s.markt.bedarf=null;b=null;}
       if(b!=null){
         Muss(MarktId(b.Ziel)&&b.Art>=0&&b.Art<6&&b.Soll>0&&b.Soll<=3&&b.Offen>=0&&b.Offen<=b.Soll&&b.Verbraucht>=0&&b.Verbraucht<=b.Soll&&b.Verbraucht+b.Offen<=b.Soll&&b.Reise>0&&b.Reise<s.markt.naechsteReise&&b.Status>=0&&b.Status<=5&&b.Ursache>=0&&b.Ursache<=6&&Zahl(b.Zeit)&&Zahl(b.Frist)&&b.Zeit>=0&&b.Frist>0&&b.Zeit<=b.Frist&&Lage(b.Sichtung)&&Zahl(b.SichtungZeit)&&b.SichtungZeit>=0&&Zahl(b.SpielerSichtungZeit)&&b.SpielerSichtungZeit>=0&&(!b.SpielerHatSichtung||Lage(b.SpielerSichtung)),"Marktbedarf");
         Muss(b.Status==0?(b.Offen==0&&b.Verbraucht==0):b.Status<=3?b.Offen>0:b.Offen==0,"Bedarfsstatus");
         if(b.AgrarFracht>0)Muss(b.Ziel==1&&b.Kaeufer=="person.bedarf.kohlenwald"&&(b.Ware=="getreide"||b.Ware=="mehl"||b.Ware=="brot"||b.Ware=="milch")&&b.Nachbestellt==0&&s.wirtschaftDorf?.buch?.Akt(b.Kaeufer)!=null,"Agrarbedarf");else Muss(string.IsNullOrEmpty(b.Ware)&&string.IsNullOrEmpty(b.Kaeufer),"Jagd- oder Agrarbedarf");
         Muss(!b.LohnGebucht||b.Status==4&&b.Geholfen,"Bedarfslohn");
         Muss(Zahl(b.SeitMangel)&&b.SeitMangel>=0&&b.SeitMangel<=86400&&Zahl(b.NachbestellMeter)&&b.NachbestellMeter>=0&&b.NachbestellMeter<=100000&&b.Nachbestellt>=0&&b.Nachbestellt<=b.Offen&&
           (b.Nachbestellt==0||(b.Status==2||b.Status==3)&&MarktId(b.NachbestellOrt)&&b.NachbestellOrt!=b.Ziel&&b.Nachbestellt<=s.markt.bestand[b.NachbestellOrt*6+b.Art]),"Nachbestellung");
       }
       if(b!=null&&b.AufsuchAktiv){Muss(FigurenLage(b.AufsuchOrt,2)&&b.AufsuchIndex>=0&&(b.AufsuchWeg==null||b.AufsuchWeg.Count<=2048&&b.AufsuchIndex<=b.AufsuchWeg.Count),"Aufsuchweg");if(b.AufsuchWeg!=null)foreach(var punkt in b.AufsuchWeg)Muss(FigurenLage(punkt,2),"Aufsuchpunkt");}
       var bote=s.markt.bote;if(bote!=null&&bote.reise==0&&string.IsNullOrEmpty(bote.id)){s.markt.bote=null;bote=null;}
       if(bote!=null){Muss(!string.IsNullOrEmpty(bote.id)&&bote.reise>0&&bote.reise<s.markt.naechsteReise&&MarktId(bote.ziel)&&bote.phase>=0&&bote.phase<=3&&bote.weg!=null&&bote.weg.Count>=2&&bote.weg.Count<=2048&&bote.index>=-1&&bote.index<=bote.weg.Count&&FigurenLage(bote.ort,2)&&FigurenLage(bote.start,2)&&FigurenLage(bote.sichtung,2)&&(!bote.beobachtet||FigurenLage(bote.beobachtung,2))&&(!bote.spielerHatSichtung||FigurenLage(bote.spielerSichtung,2))&&Zahl(bote.hp)&&bote.hp>=0&&bote.hp<=100&&Zahl(bote.zeit)&&bote.zeit>=0&&Zahl(bote.frist)&&bote.frist>0&&Zahl(bote.winkel)&&Zahl(bote.sichtungZeit)&&bote.sichtungZeit>=0&&Zahl(bote.spielerZeit)&&bote.spielerZeit>=0&&Zahl(bote.beobachtungZeit)&&bote.beobachtungZeit>=0&&bote.angreifer>=0&&bote.rueckIndex>=-1&&bote.rueckIndex<=bote.weg.Count&&(!bote.lohn||bote.gefunden&&bote.phase==3),"Botengang");foreach(var punkt in bote.weg)Muss(FigurenLage(punkt,2),"Botenweg");if(bote.akteur=="dorf.feldkraft"&&bote.phase!=3)Muss(s.wirtschaftDorf!=null&&s.wirtschaftDorf.npcBereit&&(s.wirtschaftDorf.NpcOrt-bote.ort).sqrMagnitude<.0001f,"Botenperson");}
       Muss((!s.markt.ortGesetzt||Lage(s.markt.letzterOrt))&&(!s.markt.wagenGesetzt||Lage(s.markt.letzterWagen)),"Händlerstandort");
       foreach(int n in s.markt.bestand)Muss(n>=0&&n<=9999,"Marktbestand");
       Muss(s.markt.zugFutter>=0&&s.markt.zugFutter<10000&&s.markt.zugWasser>=0&&s.markt.zugWasser<10000&&Zahl(s.markt.zugHunger)&&s.markt.zugHunger>=0&&s.markt.zugHunger<=1&&Zahl(s.markt.zugDurst)&&s.markt.zugDurst>=0&&s.markt.zugDurst<=1,"Zugtier");
       foreach(var r in s.markt.routen){
         if(r!=null&&r.Weg!=null){Muss(r.Weg.Count>=2&&r.Weg.Count<=2048,"Wagenweg");foreach(var q in r.Weg)Muss(Lage(q),"Wegpunkt");}
         Muss(r!=null&&MarktId(r.Start)&&MarktId(r.Ziel)&&(Math.Abs(r.Start-r.Ziel)==1&&r.Start<4&&r.Ziel<4||r.Start<3&&r.Ziel==4||r.Start==4&&r.Ziel<3)&&((r.Start!=4&&r.Ziel!=4)||r.Weg!=null)&&r.Art>=0&&r.Art<6&&r.Menge>=0&&r.Menge<=9999&&Zahl(r.Tempo)&&r.Tempo>=0&&r.Tempo<=2.2f&&Zahl(r.Radweg)&&r.Radweg>=0&&Zahl(r.Festzeit)&&r.Festzeit>=0&&Zahl(r.Hilfe)&&r.Hilfe>=0&&Zahl(r.Feuerschaden)&&r.Feuerschaden>=0&&Zahl(r.UmwegWarte)&&r.UmwegWarte>=0&&r.Umkehr>=0&&r.Umkehr<=2&&Zahl(r.SperreZeit)&&r.SperreZeit>=0&&r.Panne>=0&&r.Panne<=2&&Zahl(r.PanneZeit)&&r.PanneZeit>=0&&Zahl(r.RastZeit)&&r.RastZeit>=0&&Zahl(r.RastSperre)&&r.RastSperre>=0&&r.HandelsNr>=0&&r.GeleitPlan>=-1&&r.GeleitPlan<=3&&r.GeleitStatus>=0&&r.GeleitStatus<=3&&r.UeberfallPhase>=0&&r.UeberfallPhase<=3&&r.Angreifer>=0&&Zahl(r.HaendlerSchaden)&&r.HaendlerSchaden>=0&&r.HaendlerSchaden<=100&&Zahl(r.UeberfallZeit)&&r.UeberfallZeit>=0&&Zahl(r.Fortschritt)&&r.Fortschritt>=0&&r.Fortschritt<=1,"Handelsroute");
         if(r.AgrarFracht>0){var af=s.wirtschaftDorf?.buch?.FrachtDaten(r.AgrarFracht);Muss(af!=null&&af.Quelle==r.Start&&af.Ziel==r.Ziel&&(af.Zustand==1&&af.Menge==r.Menge||af.Zustand==3&&r.Menge==0)&&b!=null&&b.AgrarFracht==af.Id&&b.Reise==r.HandelsNr,"Agrarroute");}
         Muss(r.PannenGrund>=0&&r.PannenGrund<=4&&r.ZugWechsel>=0&&r.ZugWechsel<=2&&Zahl(r.ZugHalt)&&r.ZugHalt>=0&&r.ZugHalt<=10&&Zahl(r.ZugNotzeit)&&r.ZugNotzeit>=0&&r.ZugNotzeit<=5,"Zugtierhalt");
         Muss(Zahl(r.KippSperre)&&r.KippSperre>=0&&r.KippSperre<=12&&Zahl(r.KarrenNeigung)&&Math.Abs(r.KarrenNeigung)<=.5f&&Zahl(r.KippZeit)&&r.KippZeit>=0&&r.KippZeit<=1&&Zahl(r.KarrenBergung)&&r.KarrenBergung>=0&&r.KarrenBergung<=25&&Zahl(r.KippSeite)&&Math.Abs(r.KippSeite)<=1&&Zahl(r.FrachtVersatz)&&Math.Abs(r.FrachtVersatz)<=.55f&&Zahl(r.FrachtTempo)&&Math.Abs(r.FrachtTempo)<=1&&r.FrachtVerloren>=0,"Karrenphysik");}
    }
    Siedlungen.Pruefe(s.siedlungen);
    var zukunft=s.siedlungsZukunft;
    if(zukunft!=null&&zukunft.orte!=null){var ortIds=new HashSet<string>();var bewohnerIds=new HashSet<string>();foreach(var profil in zukunft.orte){
      Muss(profil!=null&&profil.wasserLager>=0&&profil.wasserEin>=0&&profil.wasserAus>=0&&profil.wasserMangelTage>=0&&(long)profil.wasserEin-profil.wasserAus==profil.wasserLager,"Siedlungswasserbilanz");
      Muss(profil!=null&&profil.id>0&&profil.gebiet>=0&&profil.gebiet<3&&profil.gruppe>=0&&profil.hungertage>=0&&profil.lager=="siedlung."+profil.gebiet+"."+profil.id&&ortIds.Add(profil.gebiet+"/"+profil.id),"Siedlungsprofil");
      Siedlung ort=null;if(s.siedlungen!=null)foreach(var x in s.siedlungen)if(x!=null&&x.id==profil.id&&x.gebiet==profil.gebiet)ort=x;Muss(ort!=null,"Siedlungsprofil ohne Ort");
      if(profil.grad==null)profil.grad=new SiedlungsEntwicklungsstand();if(profil.vorgaben==null)profil.vorgaben=new SiedlungsVorgaben();
      Muss(profil.vorgaben.Gueltig()&&profil.grad.grad>=0&&profil.grad.grad<=3&&profil.grad.guteTage>=0&&profil.grad.guteTage<profil.vorgaben.aufstiegTage&&profil.grad.schlechteTage>=0&&profil.grad.schlechteTage<profil.vorgaben.abstiegTage,"Siedlungsentwicklung");
      var bettIds=new HashSet<int>();var arbeitIds=new HashSet<string>();
      var e=profil.einzug;if(e!=null&&string.IsNullOrEmpty(e.akteur)&&e.haus==0&&e.status==0)profil.einzug=e=null;
      if(e!=null){
        Muss(e.akteur=="dorf.feldkraft"&&bewohnerIds.Add(e.akteur)&&bettIds.Add(e.haus)&&arbeitIds.Add("wirtschaft.feldkraft")&&e.haus>0&&e.status>=1&&e.status<=4&&Lage(e.Heim)&&Lage(e.Bett)&&Zahl(e.ruhe)&&e.ruhe>=0&&Zahl(e.stillstand)&&e.stillstand>=0&&e.weg!=null&&e.weg.Count>0&&e.weg.Count<=2048&&e.wegIndex>=0&&e.wegIndex<=e.weg.Count,"Einzug");
        foreach(var q in e.weg)Muss(Lage(q),"Einzugsweg");bool haus=false;if(ort.bauten!=null)foreach(var h in ort.bauten)if(h!=null&&h.id==e.haus&&Siedlungen.IstWohnung(h.art)&&(Siedlungen.Bett(h)-e.Bett).sqrMagnitude<.0001f)haus=true;
        Muss(haus&&s.wirtschaftDorf?.npcBereit==true&&s.wirtschaftDorf.buch.Akt(profil.lager)!=null,"Bett oder Siedlungslager");
        if(e.status==2)Muss((s.wirtschaftDorf.NpcOrt-e.Bett).sqrMagnitude<.25f,"Bewohner nicht am Bett");
        if(e.status<=3&&arbeit!=null&&arbeit.akteur==e.akteur)Muss(arbeit.phase==3,"Bewohner doppelt beschäftigt");
      }
      if(profil.externe!=null)foreach(var x in profil.externe){
        Muss(x!=null&&Fahrt.BerufAkteurGueltig(x.akteur)&&x.akteur!="held"&&x.akteur!="dorf.feldkraft"&&Fahrt.BerufAkteurGueltig(x.arbeit)&&bewohnerIds.Add(x.akteur)&&bettIds.Add(x.haus)&&arbeitIds.Add(x.arbeit),"Externer Bewohner");
        bool haus=false;if(ort.bauten!=null)foreach(var h in ort.bauten)if(h!=null&&h.id==x.haus&&Siedlungen.IstWohnung(h.art))haus=true;
        Muss(haus&&s.wirtschaftDorf?.buch!=null&&s.wirtschaftDorf.buch.Akt(profil.lager)!=null,"Externes Bett oder Lager");
      }
    }}
    var bau=zukunft?.bau;
    if(bau!=null&&bau.id==0&&bau.status==0&&bau.siedlung==0&&bau.splitter==0&&string.IsNullOrEmpty(bau.lager))zukunft.bau=bau=null;
    if(bau!=null){
      Muss(bau.id>0&&bau.id<s.berufsfolge&&bau.siedlung>0&&bau.gebiet>=0&&bau.gebiet<3&&bau.art>=0&&bau.art<Siedlungen.BauAnzahl&&bau.status>=1&&bau.status<=5&&
        Lage(bau.Platz)&&Lage(bau.Stand)&&Lage(bau.Heim)&&Zahl(bau.arbeit)&&Zahl(bau.dauer)&&Zahl(bau.stillstand)&&bau.arbeit>=0&&bau.dauer>0&&bau.dauer<=3600&&bau.arbeit<=bau.dauer&&bau.stillstand>=0&&
        bau.arbeiter=="dorf.feldkraft"&&bau.lager=="baustelle."+bau.siedlung&&bau.weg!=null&&bau.weg.Count>0&&bau.weg.Count<=2048&&bau.wegIndex>=0&&bau.wegIndex<=bau.weg.Count,"Baustelle");
      foreach(var punkt in bau.weg)Muss(Lage(punkt),"Baustellenweg");
      Siedlung ort=null;if(s.siedlungen!=null)foreach(var ortsEintrag in s.siedlungen)if(ortsEintrag!=null&&ortsEintrag.id==bau.siedlung&&ortsEintrag.gebiet==bau.gebiet)ort=ortsEintrag;
      Muss(ort!=null&&s.wirtschaftDorf?.buch!=null&&s.wirtschaftDorf.npcBereit,"Baustellenort");
      Muss(string.IsNullOrEmpty(bau.bewerber)||bau.bewerber=="dorf.feldkraft"||bau.bewerber==SchmiedPerson.Id||bau.bewerber==WirtPerson.Id,"Wohnantrag Person");
      Muss(bau.hausErgebnis>=0&&(bau.hausErgebnis==0||bau.status==3||bau.status==5)&&(!(!string.IsNullOrEmpty(bau.bewerber)&&bau.status==4)),"Wohnantrag Zustand");
      if(bau.hausErgebnis>0){bool ergebnis=false;if(ort.bauten!=null)foreach(var h in ort.bauten)if(h!=null&&h.id==bau.hausErgebnis&&h.art==bau.art&&(h.P-bau.Platz).sqrMagnitude<.0001f)ergebnis=true;Muss(ergebnis,"Wohnantrag Haus");}
      var owBau=s.wirtschaftDorf.buch;var akt=owBau.Akt(bau.lager);Muss(akt!=null&&akt.Betrieb=="baustelle","Baulager");
      Muss(string.IsNullOrEmpty(bau.holzQuelle)||bau.holzQuelle=="spieler"||bau.holzQuelle=="siedlung."+bau.gebiet+"."+bau.siedlung&&owBau.Akt(bau.holzQuelle)?.Betrieb=="siedlungslager","Baumaterialquelle");
      bool offen=bau.status==1||bau.status==2;
      Muss(offen?bau.splitter==Siedlungen.BauKosten[bau.art]&&owBau.Bestand(bau.lager,"holz")==2:bau.splitter==0&&owBau.Bestand(bau.lager,"holz")==0,"Baustellenreservierung");
      if(bau.status==3||bau.status==5){bool gebaut=false;if(ort.bauten!=null)foreach(var haus in ort.bauten)if(haus!=null&&haus.art==bau.art&&(haus.P-bau.Platz).sqrMagnitude<.0001f)gebaut=true;Muss(gebaut,"Fertige Baustelle ohne Bauwerk");}
      if((offen||bau.status==5)&&arbeit!=null&&arbeit.akteur==bau.arbeiter)Muss(arbeit.phase==3,"Feldkraft doppelt belegt");
      if((offen||bau.status==5)&&zukunft.orte!=null)foreach(var profil in zukunft.orte)if(profil?.einzug!=null&&profil.einzug.akteur==bau.arbeiter)Muss(profil.einzug.status==4,"Bewohner doppelt auf Weg");
    }
    var gastgang=s.personengang;if(gastgang!=null&&gastgang.phase==0&&gastgang.index==0&&string.IsNullOrEmpty(gastgang.akteur)&&string.IsNullOrEmpty(gastgang.grund)&&gastgang.heimX==0&&gastgang.heimZ==0&&gastgang.stillstand==0&&!gastgang.versucht&&!gastgang.gekauft&&(gastgang.weg==null||gastgang.weg.Count==0))s.personengang=gastgang=null;
    if(gastgang!=null){
      Muss(gastgang.zweck>=0&&gastgang.zweck<=4&&(gastgang.zweck==0||gastgang.zweck==2&&gastgang.tierId>0||gastgang.zweck==3&&gastgang.brunnenId>0||gastgang.zweck==4&&gastgang.siedlungId>0&&gastgang.speicherId>0||gastgang.zweck==1&&(gastgang.weideAktion>=0&&gastgang.weideAktion<=2||gastgang.weideAktion==5))&&gastgang.akteur=="dorf.feldkraft"&&gastgang.phase>=1&&gastgang.phase<=4&&Lage(gastgang.Heim)&&Zahl(gastgang.stillstand)&&gastgang.stillstand>=0&&Zahl(gastgang.wasserStau)&&gastgang.wasserStau>=0&&gastgang.wasserStau<=300&&gastgang.weg!=null&&gastgang.weg.Count>0&&gastgang.weg.Count<=2048&&gastgang.index>=0&&gastgang.index<=gastgang.weg.Count&&(!gastgang.gekauft||gastgang.versucht)&&s.wirtschaftDorf?.npcBereit==true&&s.wirtschaftDorf.buch.Akt("dorf.feldkraft")?.Betrieb=="personenkonto","Gastgang");
      foreach(var q in gastgang.weg)Muss(Lage(q),"Gastweg");
      if(gastgang.phase<4){if(arbeit!=null&&arbeit.akteur=="dorf.feldkraft")Muss(arbeit.phase==3||(gastgang.zweck==1||gastgang.zweck==3)&&arbeit.rolle=="viehbauer"&&(gastgang.phase==2||arbeit.phase==2&&(gastgang.phase==1||gastgang.phase==3))&&(arbeit.aktion=="melken"||arbeit.aktion=="traenken"||arbeit.aktion=="fuettern"||arbeit.aktion=="maehen"||arbeit.aktion=="wasserholen"),"Gast gleichzeitig bei fremder Arbeit");if(zukunft?.bau!=null)Muss(zukunft.bau.status!=1&&zukunft.bau.status!=2&&zukunft.bau.status!=5,"Gast gleichzeitig am Bau");if(s.markt?.bote!=null&&s.markt.bote.akteur=="dorf.feldkraft")Muss(s.markt.bote.phase==3,"Gast gleichzeitig Bote");if(zukunft?.orte!=null)foreach(var x in zukunft.orte)if(x?.einzug!=null&&x.einzug.akteur=="dorf.feldkraft")Muss(x.einzug.status==4,"Gast gleichzeitig auf Einzugsweg");}
    }
    var feldbote=s.markt?.bote;
    if(feldbote!=null&&feldbote.akteur=="dorf.feldkraft"&&feldbote.phase!=3){
      if(arbeit!=null&&arbeit.akteur=="dorf.feldkraft")Muss(arbeit.phase==3,"Feldkraft zugleich als Bote und Arbeiter");
      if(zukunft?.bau!=null)Muss(zukunft.bau.status!=1&&zukunft.bau.status!=2&&zukunft.bau.status!=5,"Feldkraft zugleich als Bote und Baukraft");
      if(zukunft?.orte!=null)foreach(var x in zukunft.orte)if(x?.einzug!=null&&x.einzug.akteur=="dorf.feldkraft")Muss(x.einzug.status==4,"Feldkraft zugleich als Bote und beim Einzug");
    }
    if(feldbote!=null&&feldbote.phase!=3&&(feldbote.akteur==Fahrt.MuellerPerson||feldbote.akteur==Fahrt.BaeckerPerson)){
      Fachperson person=null;if(s.wirtschaftDorf?.fachleute!=null)foreach(var a in s.wirtschaftDorf.fachleute)if(a!=null&&a.id==feldbote.akteur)person=a;
      Muss(person!=null&&person.phase==0&&(person.Ort-feldbote.ort).sqrMagnitude<.0001f&&(!person.hpGesetzt||Math.Abs(person.hp-feldbote.hp)<.0001f)&&(arbeit==null||arbeit.akteur!=feldbote.akteur||arbeit.phase==3),"Fachperson zugleich Bote");
    }
    var schmied=s.schmiedperson;
    if(schmied!=null&&schmied.status==0&&schmied.haus==0&&schmied.siedlung==0&&schmied.x==0&&schmied.z==0&&schmied.arbeitsX==0&&schmied.arbeitsZ==0&&schmied.arbeitszeit==0)s.schmiedperson=schmied=null;
    if(schmied!=null){
      Muss(Lage(schmied.Ort)&&Lage(schmied.Arbeitsort)&&Zahl(schmied.arbeitszeit)&&schmied.arbeitszeit>=0&&Zahl(schmied.ruhe)&&schmied.ruhe>=0&&Zahl(schmied.stillstand)&&schmied.stillstand>=0&&schmied.status>=0&&schmied.status<=4,"Schmiedperson");
      if(schmied.status==0)Muss(schmied.haus==0&&schmied.siedlung==0,"Schmied ohne Wohnung");
      else{
       Muss(schmied.haus>0&&schmied.siedlung>0&&schmied.weg!=null&&schmied.weg.Count>0&&schmied.weg.Count<=2048&&schmied.wegIndex>=0&&schmied.wegIndex<=schmied.weg.Count,"Schmiedweg");foreach(var q in schmied.weg)Muss(Lage(q),"Schmiedwegpunkt");
       bool zugeordnet=false;Siedlung ort=null;if(s.siedlungen!=null)foreach(var x in s.siedlungen)if(x!=null&&x.id==schmied.siedlung&&x.gebiet==2)ort=x;
       Siedlungsbau haus=null;if(ort?.bauten!=null)foreach(var x in ort.bauten)if(x!=null&&x.id==schmied.haus&&Siedlungen.IstWohnung(x.art))haus=x;
       if(zukunft?.orte!=null)foreach(var x in zukunft.orte)if(x!=null&&x.id==schmied.siedlung&&x.gebiet==2&&x.externe!=null)foreach(var e in x.externe)if(e!=null&&e.akteur==SchmiedPerson.Id&&e.arbeit==SchmiedPerson.ArbeitsId&&e.haus==schmied.haus)zugeordnet=true;
       Muss(haus!=null&&zugeordnet,"Schmiedwohnung");if(schmied.status==2)Muss((schmied.Ort-Siedlungen.Bett(haus)).sqrMagnitude<.25f,"Schmied nicht am Bett");
      }
    }
    var vorortkraft=s.vorortkraft;if(vorortkraft!=null&&vorortkraft.x==0&&vorortkraft.z==0&&vorortkraft.arbeitsX==0&&vorortkraft.arbeitsZ==0)s.vorortkraft=vorortkraft=null;
    var aussbote=s.markt?.bote;if(aussbote!=null&&aussbote.akteur==Vorortkraft.Id&&aussbote.phase!=3)Muss(vorortkraft!=null,"Vorortbote ohne Person");
    if(vorortkraft!=null){
      Muss(Lage(vorortkraft.Ort)&&Lage(vorortkraft.Arbeitsort)&&Zahl(vorortkraft.hp)&&vorortkraft.hp>=0&&vorortkraft.hp<=100&&s.markt?.aussenmarkt!=null&&s.markt.aussenmarkt.freigegeben&&(vorortkraft.Arbeitsort-StauVorort.Markt).sqrMagnitude<=64,"Vorortkraft");
      var vb=s.markt.bote;if(vb!=null&&vb.akteur==Vorortkraft.Id&&vb.phase!=3)Muss((vorortkraft.Ort-vb.ort).sqrMagnitude<.0001f&&Mathf.Abs(vorortkraft.hp-vb.hp)<.0001f,"Botenstand der Vorortkraft");
    }
    var wirt=s.wirtperson;if(wirt!=null&&wirt.gebiet==0&&wirt.siedlung==0&&wirt.bau==0&&wirt.x==0&&wirt.z==0)s.wirtperson=wirt=null;
    if(wirt!=null){
      Muss(wirt.gebiet==2&&wirt.siedlung>0&&wirt.bau>0&&Lage(wirt.Ort)&&s.wirtschaftDorf?.buch!=null,"Wirtperson");
      bool schank=false;Siedlung ort=null;if(s.siedlungen!=null)foreach(var x in s.siedlungen)if(x!=null&&x.id==wirt.siedlung&&x.gebiet==wirt.gebiet){ort=x;if(x.bauten!=null)foreach(var b in x.bauten)if(b!=null&&b.id==wirt.bau&&b.art==6&&(wirt.status==0?(wirt.Ort-b.P).sqrMagnitude<9:(wirt.Arbeitsort-b.P).sqrMagnitude<9))schank=true;}
      Muss(schank&&s.wirtschaftDorf.buch.Akt(WirtPerson.Id)?.Betrieb=="schankstube"&&wirt.status>=0&&wirt.status<=4&&Zahl(wirt.ruhe)&&wirt.ruhe>=0&&Zahl(wirt.stillstand)&&wirt.stillstand>=0,"Wirt oder Schankstube fehlt");
      if(wirt.status==0)Muss(wirt.haus==0,"Wirt ohne Wohnung");else{
       Muss(wirt.haus>0&&Lage(wirt.Arbeitsort)&&wirt.weg!=null&&wirt.weg.Count>0&&wirt.weg.Count<=2048&&wirt.wegIndex>=0&&wirt.wegIndex<=wirt.weg.Count,"Wirtweg");foreach(var q in wirt.weg)Muss(Lage(q),"Wirtwegpunkt");
       Siedlungsbau haus=null;if(ort?.bauten!=null)foreach(var h in ort.bauten)if(h!=null&&h.id==wirt.haus&&Siedlungen.IstWohnung(h.art))haus=h;
       bool zugeordnet=false;if(zukunft?.orte!=null)foreach(var x in zukunft.orte)if(x!=null&&x.id==wirt.siedlung&&x.gebiet==wirt.gebiet&&x.externe!=null)foreach(var e in x.externe)if(e!=null&&e.akteur==WirtPerson.Id&&e.arbeit==WirtPerson.ArbeitsId&&e.haus==wirt.haus)zugeordnet=true;
       Muss(haus!=null&&zugeordnet,"Wirtwohnung");if(wirt.status==2)Muss((wirt.Ort-Siedlungen.Bett(haus)).sqrMagnitude<.25f,"Wirt nicht am Bett");
      }
    }
    if(s.gemeinschaft==null)s.gemeinschaft=new Gemeinschaft(); // Vor der gemeinsamen Welt
    s.gemeinschaft.Pruefe();
    s.kraeuter=KraeuterStand.Bereinige(s.kraeuter,s.spielzeit); // Altstände ohne Feld, nie ablehnen
    foreach(int r in s.runen)Muss(r>=0&&r<=3,"Rune");
    // Altprofile ohne Talentfeld starten leer; kurze, überhöhte oder zur Stufe unpassende Ränge werden repariert.
    s.LehreBereinigen();s.GruppeBereinigen();
    Fahrt.HausbauPruefen(s);Fahrt.WaffenPruefen(s);
    if(s.weltnarben==null)s.weltnarben=new List<Weltnarbe>();if(s.baumbrueche==null)s.baumbrueche=new List<Baumbruch>();
    s.weltnarben.RemoveAll(n=>n==null||!FigurenLage(n.ort,2)||!Zahl(n.r)||n.r<=0||n.r>8||!Zahl(n.winkel)||n.art<0||n.art>2);
    s.baumbrueche.RemoveAll(b=>b==null||!FigurenLage(b.ort,2)||!FigurenLage(b.spitze,2)||Vector2.Distance(b.ort,b.spitze)>12||Vector2.Distance(b.ort,b.spitze)<.3f);
    if(s.weltnarben.Count>Fahrt.NarbenGrenze)s.weltnarben.RemoveRange(0,s.weltnarben.Count-Fahrt.NarbenGrenze);
    if(s.baumbrueche.Count>Fahrt.BaumGrenze)s.baumbrueche.RemoveRange(Fahrt.BaumGrenze,s.baumbrueche.Count-Fahrt.BaumGrenze);
    foreach(var q in s.reisen){if(q==null)continue;foreach(var a in Klassentafel.Alle)a.Werk.Laden(q);if(q.frau!=null&&!(q.frau.klassenstand>=0&&q.frau.klassenstand<=100))q.frau.klassenstand=-1;if(q.fallen==null)q.fallen=new List<Klassenfalle>();q.fallen.RemoveAll(f=>f==null||!Lage(f.ort)||!Zahl(f.rest)||!Zahl(f.scharf));if(q.frau!=null)q.frau.klassenkraft=Zahl(q.frau.klassenkraft)?Mathf.Clamp(q.frau.klassenkraft,0,5):0;}
    Muss(s.TalentKontenPruefen(),"Talente");
    var ids=new HashSet<int>();
    void Pruefe(Fund a){
       Muss(a.id>0&&a.id<s.folge&&ids.Add(a.id)&&a.slot>=0&&a.slot<6&&a.set>=0&&a.set<4,"Gegenstand");
       Muss(a.schmuck==0||a.schmuck>0&&a.schmuck<=9&&(a.schmuck-1)%3==a.slot,"Jagdteil");
       Muss(Startausruestung.Gueltig(a),"Startstück");
       Muss(a.rollenMaske>=0&&a.rollenMaske<=7,"Fundprofil");
       if(!string.IsNullOrEmpty(a.arbeitsBeruf))Muss(a.IstArbeitskleidung()&&Fahrt.BerufIdBekannt(a.arbeitsBeruf),"Arbeitsgewand");
       Muss(a.rank>=0&&a.rank<=5&&a.up>=0&&a.up<=3&&a.level>=1&&a.level<=20&&a.mindestStufe>=0&&a.mindestStufe<=20&&a.gehoben>=0&&a.level+a.gehoben<=Spirale.HoechstStufe,"Rang");
       Muss(a.sig>=-1&&a.sig<6&&a.gift>=-1&&a.gift<10&&((a.sig>=0)==(a.slot==5)),"Zusatz");
       Muss(a.arten.Length==a.basis.Length&&a.basis.Length>0&&a.basis.Length<=4&&a.name!=null,"Fassung");
       for(int i=0;i<a.basis.Length;i++)Muss(a.arten[i]>=0&&a.arten[i]<8&&a.basis[i]>0,"Eigenschaft");
       Muss(Zahl(a.verschleiss)&&a.verschleiss>=0&&a.verschleiss<=1&&a.flicken>=0,"Zustand"); // O139; fehlt in alten Ständen, dann 0 = heil
    }
    Muss(s.wegbrot>=0&&s.wegbrot<=Startausruestung.Brot&&s.wegwasser>=0&&s.wegwasser<=Startausruestung.Wasser,"Wegzehrung");
    if(s.lager==null)s.lager=new List<Fund>();
    if(s.markt!=null&&s.markt.funde==null)s.markt.funde=new List<Fund>();
    Muss(s.tascheAktiv>=0&&s.tascheAktiv<=2&&(s.taschenBesitz&~6)==0&&(s.tascheAktiv==0||(s.taschenBesitz&(1<<s.tascheAktiv))!=0)&&s.wegTaschenWare>=0&&s.wegTaschenWare<=9&&s.wegTaschenMarkt>=0&&s.wegTaschenMarkt<=9&&s.lager.Count<=96&&(s.markt==null||s.markt.funde.Count<=96),"Taschen und Lager");
    Muss(s.fokusflaschen>=0&&s.fokusflaschen<=9&&s.staerkeflaschen>=0&&s.staerkeflaschen<=9&&Zahl(s.staerkung)&&s.staerkung>=0&&s.staerkung<=30,"Trankzustand");
    Muss(Ausruestungsprofile.GueltigOderLeer(s.ausruestungsRolle),"Spielerprofil");
    foreach(var a in s.besitz)Pruefe(a);
    foreach(var a in s.lager)Pruefe(a);
    if(s.npcKleidung==null)s.npcKleidung=new List<NpcKleidung>();
    Muss(s.npcKleidung.Count<=32,"Bewohnerausrüstung");var npcIds=new HashSet<string>();
    foreach(var n in s.npcKleidung){
       Muss(n!=null&&!string.IsNullOrEmpty(n.id)&&n.id.Length<=80&&npcIds.Add(n.id)&&n.angelegt!=null&&n.angelegt.Count<=3,"Bewohner");
       Muss(Ausruestungsprofile.GueltigOderLeer(n.ausruestungsRolle),"Bewohnerprofil");
       Muss(string.IsNullOrEmpty(n.koerper)||n.koerper==VierteFigurRig.FigurenId,"Bewohnerkörper");
       var slots=new HashSet<int>();foreach(var item in n.angelegt){Muss(item!=null&&item.slot>=0&&item.slot<3&&slots.Add(item.slot)&&Ausruestungsprofile.Passt(item.rollenMaske,n.ausruestungsRolle),"Bewohnerslot");Pruefe(item);}
    }
    if(s.markt!=null)foreach(var a in s.markt.funde)Pruefe(a);
    for(int i=0;i<6;i++)Muss(s.aktiv[i]==0||s.Getragen(i)?.slot==i&&Ausruestungsprofile.Passt(s.Getragen(i).rollenMaske,s.ausruestungsRolle),"Ausrüstung");
    s.SpiraleBereinigen();Muss(s.Tasche<=s.TaschenKapazitaet&&s.Reise(s.gebiet)!=null,"Besitz");
    void Kraft(Erschoepfung.Zustand z){
      if(z==null)return;
      Muss(Zahl(z.kurz)&&Zahl(z.lang)&&Zahl(z.atem)&&z.kurz>=0&&z.kurz<=1&&z.lang>=0&&z.lang<=1&&z.atem>=0&&z.atem<=1,"Ausdauer");
    }
    Kraft(s.ausdauer);
    var regionen=new HashSet<int>();
    foreach(var k in s.reisen){
       Muss(k.id>=0&&k.id<=Muehlenwelt.Id&&regionen.Add(k.id)&&k.flut>=0,"Kapitel");
       Muss(k.welt==0||k.id==2&&k.welt==Gebietswechsel.Welt,"Welt");
       int zonen=k.id==2?(k.welt==0?Gebietswechsel.ZonenAlt:Gebietswechsel.ZonenNeu):k.id==0?9:k.id==Muehlenwelt.Id?6:11;
       Muss(k.offen.Length==(k.id==2?25:k.id==0?14:15)&&k.gesehen.Length==zonen&&k.tot.Length==3,"Orte");
       if(k.id==2){
          if(k.nachwuchs==null||k.nachwuchs.Length==0)k.nachwuchs=new float[k.offen.Length];
          Muss(k.nachwuchs.Length==k.offen.Length&&k.entscheidung>=0&&k.entscheidung<=2&&k.vertrag>=0&&k.vertrag<=3,"Glockenbruch");
          foreach(float t in k.nachwuchs)Muss(Zahl(t)&&t>=0,"Neuaufwuchs");
       }
       // An oversized or foreign weather record never invalidates the profile.
       if(k.id!=2||k.bodenwetter!=null&&k.bodenwetter.Length>BodenwetterSpeicher.Grenze)k.bodenwetter=null;
       if(k.id!=2||k.talfauna!=null&&k.talfauna.Length>TalfaunaTal.SpeicherGrenze)k.talfauna=null;
       if(k.wasserluft<0||k.wasserluft>1001)k.wasserluft=0;
       if(k.uferArten<0||k.uferArten>7)k.uferArten=0;
       if(k.id!=2||k.karst!=null&&k.karst.Length>Karstzugang.Grenze)k.karst=null;
       var e=k.erinnerung;
       Muss(e.geloest.Length==3&&e.ringe.Length==3&&e.runde>=0&&e.runde<=2&&e.preis>=-1&&e.preis<3,"Erinnerung");
       if(e.auftrag==null||e.auftrag.Length==0)e.auftrag=new int[3]; // Altstände ohne Auftragsfeld
       Muss(e.auftrag.Length==3,"Auftrag");
       for(int i=0;i<3;i++)Muss(e.auftrag[i]>=0&&e.auftrag[i]<=(i==2?2:1),"Auftragsstufe");
       Muss(FigurenLage(k.frau.ort,k.id)&&Zahl(k.frau.hp)&&Zahl(k.frau.fokus)&&k.frau.cd.Length==7,"Figur");

       Kraft(k.reitKraft);Kraft(k.reitKraft2);
       if(k.sturzAktiv)Muss(Zahl(k.sturzY)&&Zahl(k.sturzStart)&&Zahl(k.sturzV)&&Zahl(k.sturzX)&&Zahl(k.sturzZ)&&
          Mathf.Abs(k.sturzY)<2000&&Mathf.Abs(k.sturzStart)<2000&&k.sturzV>=-100&&k.sturzV<=1&&
          Mathf.Abs(k.sturzX)<40&&Mathf.Abs(k.sturzZ)<40,"Fallzustand");
       foreach(var l in k.beute){Muss(Lage(l.ort),"Ablage");Pruefe(l.teil);}
       var eindeutige=new HashSet<int>();
       foreach(var m in k.gegner){
           Kraft(m.ausdauer);Muss(Zahl(m.ausdauerTakt)&&m.ausdauerTakt>=0&&m.ausdauerTakt<10,"Ausdauertakt");
           Muss(m.k>=0&&m.k<12&&m.zone>=0&&m.zone<zonen&&Lage(m.ort)&&Zahl(m.hp)&&m.max>=1&&eindeutige.Add(m.id),"Gegner");
       }
    }
 }
 // Prüfweg für Spielstände früherer Fassungen: gleicher Leseweg, Profil aus der Datei.
 internal static Chronik LiesDatei(string pfad){
    var roh=JsonUtility.FromJson<Chronik>(JsonUtility.FromJson<Umschlag>(File.ReadAllText(pfad)).inhalt);
    return Lies(pfad,Platz(roh));
 }
 static Chronik Lies(string pfad,int hero){
    var z=JsonUtility.FromJson<Umschlag>(File.ReadAllText(pfad));
    Muss(z?.inhalt!=null&&z.pruefsumme==Pruefen(z.inhalt),"Prüfsumme");
    var s=JsonUtility.FromJson<Chronik>(z.inhalt);Teste(s,hero);return s;
 }
 public static Chronik Lade(int hero,out string fehler,bool demo=false){
    string pfad=Pfad(hero,demo);fehler=null;
    foreach(var path in new[]{pfad,pfad+".bak"}){
       try{
         if(!File.Exists(path))continue;
         var s=Lies(path,hero);if(path!=pfad)fehler="Letzte gültige Sicherung geladen.";return s;
       }catch(Exception e){fehler="Profil nicht lesbar. Die Dateien bleiben erhalten.";Ablauf.Log($"Ladefehler {hero} · {e.Message}");}
    }
    return null;
 }
 public static bool Speichere(Fahrt f,out string fehler){
   fehler=null;
   if(f==null||f.probe)return true;
   if(f.Wasser!=null&&f.k!=null){f.Wasser.InKapitel(f.k);f.EigeneKraft.atem=1f-f.Wasser.LuftAnteil;}
   var s=f.s;int profil=Platz(s);string pfad=Pfad(profil,f.g.Bruch);
   try{
      f.BergSichern();
      f.KraeuterSichern();
      f.FolgenSichern();f.DorfSichern();f.RufSichern();f.AuftragsbuchSichern();f.StoerungSichern();f.WegleuteSichern();f.SchneiderSichern();f.PostSichern();f.MitreiseSichern();f.KetteSichern();f.TiereSichern();Teste(s,profil);Directory.CreateDirectory(Path.GetDirectoryName(pfad));
      s.datum=DateTime.UtcNow.Ticks;
      Schreibe(s,profil,pfad);
      f.geaendert=false;return true;
   }catch(Exception e){
      fehler="Speichern fehlgeschlagen. Die letzte Sicherung bleibt erhalten.";
      Ablauf.Log("Speichern · "+e.Message);return false;
   }
 }
 // Name und Aussehen einer bestehenden Reise ändern, ohne sie zu betreten. Alles andere bleibt unberührt.
 public static bool Umgestalten(int profil,Eigenfigur g,bool demo,out string fehler){
   fehler=null;string pfad=Pfad(profil,demo);
   try{
      var s=Lies(pfad,profil);s.gestalt=g?.Kopie();Teste(s,profil);s.datum=DateTime.UtcNow.Ticks;
      Schreibe(s,profil,pfad);return true;
   }catch(Exception e){
      fehler="Speichern fehlgeschlagen. Die Figur bleibt, wie sie war.";
      Ablauf.Log("Gestalt · "+e.Message);return false;
   }
 }
 static void Schreibe(Chronik s,int profil,string pfad){
      string text=JsonUtility.ToJson(s);
      var paket=new Umschlag{inhalt=text,pruefsumme=Pruefen(text)};
      byte[] raw=Encoding.UTF8.GetBytes(JsonUtility.ToJson(paket));
      string zwischen=pfad+".neu";
      using(var stream=new FileStream(zwischen,FileMode.Create,FileAccess.Write,FileShare.None)){
         stream.Write(raw,0,raw.Length);stream.Flush(true);
      }
      Lies(zwischen,profil);
      if(File.Exists(pfad)){
         string sicher=pfad+".bak";
         Chronik alt=null;
         try{alt=Lies(pfad,profil);}
         catch(Exception){sicher=pfad+".defekt-"+s.datum;}
         // Der Stand von 0.9.0 bleibt erhalten, auch wenn danach mehrfach gespeichert wird.
         string v090=pfad+".v090";
         if(alt!=null&&Gebietswechsel.Unmigriert(alt)&&!Gebietswechsel.Unmigriert(s)&&!File.Exists(v090))File.Copy(pfad,v090,false);
         File.Replace(zwischen,pfad,sicher);
      }else File.Move(zwischen,pfad);
 }
 public static bool Archiv(int hero,out string fehler,bool demo=false){
    fehler=null;
    try{
       string name=Pfad(hero,demo);
       foreach(string path in new[]{name,name+".bak"})if(File.Exists(path)){
          string ziel=path+"."+DateTime.UtcNow.Ticks+".archiv";
          if(hero>=EigenAb)File.Move(path,ziel);else File.Copy(path,ziel,false); // eigene Plätze werden wirklich frei
       }
       return true;
    }catch(Exception e){fehler=e.Message;return false;}
 }
}
}
