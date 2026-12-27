using System;
using System.IO;
using System.Collections.Generic;
namespace Aschflut {
// Lokaler, autoritativer Entwurf fuer eine gemeinsame Welt. Es gibt keine Netzverbindung,
// keine Server und keine Live-Spieler: alle Teilnehmer sind getrennte lokale Konten.
[Serializable]public sealed class Gemeinschaftsposten {
 public int art,menge;
}
[Serializable]public sealed class Gemeinschaftsteilnehmer {
 public int id,gruppe,muenzen;
 public string name;
 public List<Gemeinschaftsposten> besitz=new List<Gemeinschaftsposten>();
}
[Serializable]public sealed class Gemeinschaftsgruppe {
 public int id,anfuehrer;
 public string name;
 public List<int> mitglieder=new List<int>();
}
[Serializable]public sealed class Gemeinschaftsmarktware {
 public int art,bestand,preis;
}
[Serializable]public sealed class Gemeinschaftssiedlung {
 public int id,kasse,ausbau,konflikt;
 public string name;
 public List<int> buerger=new List<int>();
 public List<Gemeinschaftsmarktware> markt=new List<Gemeinschaftsmarktware>();
}
[Serializable]public sealed class Gemeinschaftsjagd {
 public int id,gruppe,ware,beute;
 public string name,status,quelle;
 public List<int> teilnehmer=new List<int>(),beigetreten=new List<int>(),verteilt=new List<int>();
}
[Serializable]public sealed class Gemeinschaftskarawane {
 public int id,von,nach,ware,menge,belohnung;
 public bool gedeckt; // Alte Fahrten ohne belegten Abgang liefern nicht automatisch.
 public string name,status;
 public List<int> gleitschutz=new List<int>();
}
[Serializable]public sealed class Gemeinschaft {
 public const int BestandGrenze=999999999,GeldGrenze=1000000000;
 public const string Offen="offen",Pausiert="pausiert",Abgebrochen="abgebrochen",Abgeschlossen="abgeschlossen",
   Unterwegs="unterwegs",Angekommen="angekommen",Gepluendert="gepluendert";
 public int naechsteGruppe=1,naechsteJagd=1,naechsteKarawane=1;
 public List<Gemeinschaftsteilnehmer> teilnehmer=new List<Gemeinschaftsteilnehmer>();
 public List<Gemeinschaftsgruppe> gruppen=new List<Gemeinschaftsgruppe>();
 public List<Gemeinschaftssiedlung> siedlungen=new List<Gemeinschaftssiedlung>();
 public List<Gemeinschaftsjagd> jagden=new List<Gemeinschaftsjagd>();
 public List<Gemeinschaftskarawane> karawanen=new List<Gemeinschaftskarawane>();
 // Jedes dauerhaft verbuchte Ereignis steht genau einmal in dieser Liste.
 public List<string> ereignisse=new List<string>();

 // Fehlende Listen in alten oder unvollstaendigen Staenden werden ergaenzt, ohne Werte zu erfinden.
 public void Sicher(){
   if(teilnehmer==null)teilnehmer=new List<Gemeinschaftsteilnehmer>();
   if(gruppen==null)gruppen=new List<Gemeinschaftsgruppe>();
   if(siedlungen==null)siedlungen=new List<Gemeinschaftssiedlung>();
   if(jagden==null)jagden=new List<Gemeinschaftsjagd>();
   if(karawanen==null)karawanen=new List<Gemeinschaftskarawane>();
   if(ereignisse==null)ereignisse=new List<string>();
   foreach(var p in teilnehmer){
     if(p==null)continue;
     if(p.name==null)p.name="";
     if(p.besitz==null)p.besitz=new List<Gemeinschaftsposten>();
     p.besitz.RemoveAll(x=>x==null);
   }
   foreach(var g in gruppen){
     if(g==null)continue;
     if(g.name==null)g.name="";
     if(g.mitglieder==null)g.mitglieder=new List<int>();
   }
   foreach(var d in siedlungen){
     if(d==null)continue;
     if(d.name==null)d.name="";
     if(d.buerger==null)d.buerger=new List<int>();
     if(d.markt==null)d.markt=new List<Gemeinschaftsmarktware>();
     d.markt.RemoveAll(x=>x==null);
   }
   foreach(var j in jagden){
     if(j==null)continue;
     if(j.name==null)j.name="";
     if(j.status==null)j.status="";
     if(j.quelle==null)j.quelle="";
     if(j.teilnehmer==null)j.teilnehmer=new List<int>();
     if(j.beigetreten==null)j.beigetreten=new List<int>();
     if(j.verteilt==null)j.verteilt=new List<int>();
   }
   foreach(var k in karawanen){
     if(k==null)continue;
     if(k.name==null)k.name="";
     if(k.status==null)k.status="";
     if(k.gleitschutz==null)k.gleitschutz=new List<int>();
   }
   if(naechsteGruppe<1)naechsteGruppe=1;
   if(naechsteJagd<1)naechsteJagd=1;
   if(naechsteKarawane<1)naechsteKarawane=1;
   foreach(var g in gruppen)if(g!=null&&g.id>=naechsteGruppe)naechsteGruppe=g.id+1;
   foreach(var j in jagden)if(j!=null&&j.id>=naechsteJagd)naechsteJagd=j.id+1;
   foreach(var k in karawanen)if(k!=null&&k.id>=naechsteKarawane)naechsteKarawane=k.id+1;
 }

 static string Schluessel(string art,string id)=>string.IsNullOrWhiteSpace(id)?null:art+":"+id.Trim();
 bool Gebucht(string schluessel)=>schluessel!=null&&ereignisse.Contains(schluessel);
 public bool Gebucht(string art,string ereignis){Sicher();return Gebucht(Schluessel(art,ereignis));}
 bool Buche(string schluessel){
   if(schluessel==null||ereignisse.Contains(schluessel))return false;
   ereignisse.Add(schluessel);return true;
 }

 public Gemeinschaftsteilnehmer Spieler(int id){
   Sicher();foreach(var s in teilnehmer)if(s!=null&&s.id==id)return s;return null;
 }
 public Gemeinschaftsteilnehmer SpielerAnlegen(int id,string name,int startmuenzen=0){
   if(id<0)return null;
   Sicher();var s=Spieler(id);if(s!=null)return s;
   if(startmuenzen<0)startmuenzen=0;
   if(startmuenzen>GeldGrenze)startmuenzen=GeldGrenze;
   s=new Gemeinschaftsteilnehmer{id=id,name=string.IsNullOrWhiteSpace(name)?("Spieler "+id):name.Trim(),muenzen=startmuenzen};
   teilnehmer.Add(s);return s;
 }
 Gemeinschaftsposten Posten(Gemeinschaftsteilnehmer s,int art){
   foreach(var p in s.besitz)if(p.art==art)return p;return null;
 }
 int Besitz(Gemeinschaftsteilnehmer s,int art){var p=Posten(s,art);return p==null?0:p.menge;}
 public int Besitzstand(int spielerId,int art){var s=Spieler(spielerId);return s==null?0:Besitz(s,art);}
 public int Muenzen(int spielerId){var s=Spieler(spielerId);return s==null?0:s.muenzen;}
 void GibBesitz(Gemeinschaftsteilnehmer s,int art,int menge){
   if(s==null||art<0||menge<=0)return;
   var p=Posten(s,art);
   if(p==null)s.besitz.Add(new Gemeinschaftsposten{art=art,menge=Math.Min(BestandGrenze,menge)});
   else p.menge=(int)Math.Min(BestandGrenze,(long)p.menge+menge);
 }
 bool NimmBesitz(Gemeinschaftsteilnehmer s,int art,int menge){
   var p=s==null?null:Posten(s,art);
   if(p==null||menge<=0||p.menge<menge)return false;
   p.menge-=menge;if(p.menge==0)s.besitz.Remove(p);return true;
 }

 // Gruppen
 public Gemeinschaftsgruppe Gruppe(int id){
   Sicher();foreach(var g in gruppen)if(g!=null&&g.id==id)return g;return null;
 }
 public int GruppeGruenden(int spielerId,string name){
   Sicher();var s=Spieler(spielerId);if(s==null||s.gruppe!=0)return 0;
   int id=naechsteGruppe++;
   var g=new Gemeinschaftsgruppe{id=id,anfuehrer=spielerId,name=string.IsNullOrWhiteSpace(name)?("Gruppe "+id):name.Trim()};
   g.mitglieder.Add(spielerId);gruppen.Add(g);s.gruppe=id;return id;
 }
 public bool GruppeBeitreten(int spielerId,int gruppeId){
   Sicher();var s=Spieler(spielerId);var g=Gruppe(gruppeId);
   if(s==null||g==null)return false;
   if(s.gruppe==gruppeId){if(!g.mitglieder.Contains(spielerId))g.mitglieder.Add(spielerId);return true;}
   if(s.gruppe!=0)return false;
   if(!g.mitglieder.Contains(spielerId))g.mitglieder.Add(spielerId);
   s.gruppe=gruppeId;return true;
 }
 public bool GruppeVerlassen(int spielerId){
   Sicher();var s=Spieler(spielerId);if(s==null||s.gruppe==0)return false;
   var g=Gruppe(s.gruppe);s.gruppe=0;
   if(g==null)return true;
   g.mitglieder.Remove(spielerId);
   if(g.mitglieder.Count==0)gruppen.Remove(g);
   else if(g.anfuehrer==spielerId)g.anfuehrer=g.mitglieder[0];
   return true;
 }

 // Gemeinsame Jagd: Abschluss, Pause, Abbruch und spaeter Beitritt sind getrennte Uebergaenge.
 public Gemeinschaftsjagd Jagd(int id){
   Sicher();foreach(var j in jagden)if(j!=null&&j.id==id)return j;return null;
 }
 public Gemeinschaftsjagd JagdMitQuelle(string quelle){
   Sicher();if(string.IsNullOrEmpty(quelle))return null;
   foreach(var j in jagden)if(j!=null&&j.quelle==quelle)return j;return null;
 }
 public int JagdStarten(int spielerId,string name,int ware=0){
   Sicher();var s=Spieler(spielerId);if(s==null||ware<0)return 0;
   int id=naechsteJagd++;
   var j=new Gemeinschaftsjagd{id=id,gruppe=s.gruppe,ware=ware,name=string.IsNullOrWhiteSpace(name)?("Jagd "+id):name.Trim(),status=Offen,quelle=""};
   j.teilnehmer.Add(spielerId);jagden.Add(j);return id;
 }
 bool JagdTeilnahme(Gemeinschaftsteilnehmer s,Gemeinschaftsjagd j){
   return j.teilnehmer.Contains(s.id)||j.beigetreten.Contains(s.id)||(j.gruppe!=0&&s.gruppe==j.gruppe);
 }
 public bool JagdBeitreten(int spielerId,int jagdId){
   Sicher();var s=Spieler(spielerId);var j=Jagd(jagdId);
   if(s==null||j==null)return false;
   if(j.status==Abgeschlossen){
     if(!JagdTeilnahme(s,j))return false;
     if(!j.beigetreten.Contains(spielerId))j.beigetreten.Add(spielerId);
     return true;
   }
   if(j.status!=Offen)return false;
   if(j.teilnehmer.Contains(spielerId))return true;
   if(j.gruppe!=0&&s.gruppe!=j.gruppe)return false;
   j.teilnehmer.Add(spielerId);return true;
 }
 public string JagdZustand(int spielerId,int jagdId){
   var s=Spieler(spielerId);var j=Jagd(jagdId);
   if(s==null||j==null||!JagdTeilnahme(s,j))return null;
   return j.status;
 }
 public bool JagdPausieren(int jagdId){
   var j=Jagd(jagdId);if(j==null)return false;
   if(j.status==Pausiert)return true;
   if(j.status!=Offen)return false;
   j.status=Pausiert;return true;
 }
 public bool JagdFortsetzen(int jagdId){
   var j=Jagd(jagdId);if(j==null)return false;
   if(j.status==Offen)return true;
   if(j.status!=Pausiert)return false;
   j.status=Offen;return true;
 }
 public bool JagdAbbrechen(int jagdId,string ereignis){
   Sicher();var j=Jagd(jagdId);var sch=Schluessel("jagd-abbruch",ereignis);
   if(j==null||sch==null)return false;
   if(Gebucht(sch))return j.status==Abgebrochen;
   if(j.status==Abgebrochen){Buche(sch);return true;}
   if(j.status!=Offen&&j.status!=Pausiert)return false;
   j.status=Abgebrochen;Buche(sch);return true;
 }
 public bool JagdAbschliessen(int jagdId,string ereignis,int beute){
   Sicher();var j=Jagd(jagdId);var sch=Schluessel("jagd-abschluss",ereignis);
   if(j==null||sch==null||beute<0||beute>BestandGrenze)return false;
   if(Gebucht(sch))return j.status==Abgeschlossen;
   if(j.status==Abgeschlossen){Buche(sch);return true;}
   if(j.status!=Offen||j.teilnehmer.Count==0)return false;
   // Wer waehrend der Jagd in eine Gruppe wechselt, bindet den Abschluss an diese Gruppe.
   if(j.gruppe==0)foreach(int id in j.teilnehmer){
     var t=Spieler(id);if(t!=null&&t.gruppe!=0){j.gruppe=t.gruppe;break;}
   }
   int n=j.teilnehmer.Count,anteil=beute/n,rest=beute%n;
   for(int i=0;i<n;i++){
     var t=Spieler(j.teilnehmer[i]);
     int menge=anteil+(i<rest?1:0);
     if(t!=null&&menge>0&&(long)Besitz(t,j.ware)+menge>BestandGrenze)return false;
   }
   j.status=Abgeschlossen;j.beute=beute;
   for(int i=0;i<n;i++){
     int id=j.teilnehmer[i];
     if(j.verteilt.Contains(id))continue;
     var t=Spieler(id);
     if(t!=null){
       int menge=anteil+(i<rest?1:0);
       if(menge>0)GibBesitz(t,j.ware,menge);
     }
     j.verteilt.Add(id);
   }
   Buche(sch);return true;
 }

 // Siedlungen und Markt
 public Gemeinschaftssiedlung Siedlung(int id){
   Sicher();foreach(var d in siedlungen)if(d!=null&&d.id==id)return d;return null;
 }
 public Gemeinschaftssiedlung SiedlungAnlegen(int id,string name){
   if(id<=0)return null;
   Sicher();var d=Siedlung(id);if(d!=null)return d;
   d=new Gemeinschaftssiedlung{id=id,name=string.IsNullOrWhiteSpace(name)?("Siedlung "+id):name.Trim()};
   siedlungen.Add(d);return d;
 }
 public bool SiedlungBeitreten(int spielerId,int siedlungId){
   Sicher();var s=Spieler(spielerId);var d=Siedlung(siedlungId);if(s==null||d==null)return false;
   if(!d.buerger.Contains(spielerId))d.buerger.Add(spielerId);return true;
 }
 public bool SiedlungEinzahlen(int spielerId,int siedlungId,int betrag,string ereignis){
   Sicher();var sch=Schluessel("siedlung-einzahlung",ereignis);
   var s=Spieler(spielerId);var d=Siedlung(siedlungId);
   if(sch==null||s==null||d==null)return false;
   if(Gebucht(sch))return true;
   if(betrag<=0||s.muenzen<betrag||(long)d.kasse+betrag>GeldGrenze)return false;
   s.muenzen-=betrag;d.kasse+=betrag;Buche(sch);return true;
 }
 public bool SiedlungAusbauen(int siedlungId,int kosten,string ereignis){
   Sicher();var sch=Schluessel("siedlung-ausbau",ereignis);var d=Siedlung(siedlungId);
   if(sch==null||d==null)return false;
   if(Gebucht(sch))return true;
   if(kosten<=0||d.kasse<kosten||d.ausbau>=1000000)return false;
   d.kasse-=kosten;d.ausbau++;Buche(sch);return true;
 }
 public bool SiedlungKonflikt(int siedlungId,int stufe,string ereignis){
   Sicher();var sch=Schluessel("siedlung-konflikt",ereignis);var d=Siedlung(siedlungId);
   if(sch==null||d==null)return false;
   if(Gebucht(sch))return true;
   if(stufe<=0||(long)d.konflikt+stufe>1000000)return false;
   d.konflikt+=stufe;Buche(sch);return true;
 }
 public bool SiedlungBefrieden(int spielerId,int siedlungId,string ereignis){
   Sicher();var sch=Schluessel("siedlung-befrieden",ereignis);
   var s=Spieler(spielerId);var d=Siedlung(siedlungId);
   if(sch==null||s==null||d==null)return false;
   if(Gebucht(sch))return true;
   var g=Gruppe(s.gruppe);if(g==null||g.mitglieder.Count<2)return false;
   d.konflikt=0;Buche(sch);return true;
 }
 Gemeinschaftsmarktware Marktware(Gemeinschaftssiedlung d,int art){
   foreach(var w in d.markt)if(w.art==art)return w;return null;
 }
 public Gemeinschaftsmarktware Marktware(int siedlungId,int art){
   var d=Siedlung(siedlungId);return d==null?null:Marktware(d,art);
 }
 public bool MarktWareAnlegen(int siedlungId,int ware,int bestand,int preis,string ereignis){
   Sicher();var sch=Schluessel("markt-ware",ereignis);var d=Siedlung(siedlungId);
   if(sch==null||d==null||ware<0||bestand<0||bestand>BestandGrenze||preis<=0||preis>GeldGrenze)return false;
   if(Gebucht(sch))return true;
   if(Marktware(d,ware)!=null)return false;
   d.markt.Add(new Gemeinschaftsmarktware{art=ware,bestand=bestand,preis=preis});Buche(sch);return true;
 }
 public int Marktbestand(int siedlungId,int ware){var w=Marktware(siedlungId,ware);return w==null?0:w.bestand;}
 public bool Handeln(int spielerId,int siedlungId,int ware,int menge,bool kaufen,string ereignis){
   Sicher();var sch=Schluessel("handel",ereignis);
   var s=Spieler(spielerId);var d=Siedlung(siedlungId);
   if(sch==null||s==null||d==null)return false;
   if(Gebucht(sch))return true;
   if(menge<=0)return false;
   var w=Marktware(d,ware);if(w==null||w.preis<=0)return false;
   long kosten=(long)w.preis*menge;
   if(kosten<=0||kosten>GeldGrenze)return false;
   if(kaufen){
     if(w.bestand<menge||s.muenzen<kosten||(long)Besitz(s,ware)+menge>BestandGrenze)return false;
     w.bestand-=menge;s.muenzen-=(int)kosten;GibBesitz(s,ware,menge);Buche(sch);return true;
   }
   if(Besitz(s,ware)<menge||(long)w.bestand+menge>BestandGrenze||(long)s.muenzen+kosten>GeldGrenze)return false;
   if(!NimmBesitz(s,ware,menge))return false;
   w.bestand+=menge;s.muenzen+=(int)kosten;Buche(sch);return true;
 }

 // Handelskarawanen: Ankunft und Marktbestand werden nur einmal je Ereignis gebucht.
 public Gemeinschaftskarawane Karawane(int id){
   Sicher();foreach(var k in karawanen)if(k!=null&&k.id==id)return k;return null;
 }
 public int KarawaneAnlegen(int von,int nach,int ware,int menge,int belohnung,string name=null){
   Sicher();
   if(Siedlung(von)==null||Siedlung(nach)==null||von==nach||ware<0||menge<=0||menge>BestandGrenze||belohnung<0||belohnung>GeldGrenze)return 0;
   // Fracht wird beim Abgang dem Ursprungsmarkt entnommen, nicht bei Ankunft erzeugt.
   var ursprung=Marktware(von,ware);var ziel=Marktware(nach,ware);
   if(ursprung==null||ziel==null||ursprung.bestand<menge)return 0;
   ursprung.bestand-=menge;
   int id=naechsteKarawane++;
   var k=new Gemeinschaftskarawane{id=id,von=von,nach=nach,ware=ware,menge=menge,belohnung=belohnung,gedeckt=true,
     name=string.IsNullOrWhiteSpace(name)?("Karawane "+id):name.Trim(),status=Unterwegs};
   karawanen.Add(k);return id;
 }
 public bool KarawaneBegleiten(int spielerId,int karawaneId){
   Sicher();var s=Spieler(spielerId);var k=Karawane(karawaneId);
   if(s==null||k==null||k.status!=Unterwegs)return false;
   if(!k.gleitschutz.Contains(spielerId))k.gleitschutz.Add(spielerId);return true;
 }
 public bool KarawaneAnkommen(int karawaneId,string ereignis,bool beschuetzt){
   Sicher();var sch=Schluessel("karawane-ankunft",ereignis);var k=Karawane(karawaneId);
   if(sch==null||k==null)return false;
   if(Gebucht(sch))return true;
   if(k.status!=Unterwegs)return k.status==Angekommen;
   if(!k.gedeckt)return false;
   if(beschuetzt&&k.gleitschutz.Count>0){
     var ziel=Siedlung(k.nach);if(ziel==null)return false;
     var w=Marktware(ziel,k.ware);if(w==null)return false;
     if((long)w.bestand+k.menge>BestandGrenze)return false;
     long lohn=(long)k.belohnung*k.gleitschutz.Count;
     if(lohn>ziel.kasse)return false;
     foreach(int id in k.gleitschutz){
       var s=Spieler(id);if(s==null||(long)s.muenzen+k.belohnung>GeldGrenze)return false;
     }
     ziel.kasse-=(int)lohn;w.bestand+=k.menge;
     foreach(int id in k.gleitschutz){var s=Spieler(id);if(s!=null)s.muenzen+=k.belohnung;}
     k.status=Angekommen;Buche(sch);return true;
   }
   k.status=Gepluendert;Buche(sch);return true;
 }

 static void Muss(bool ok,string was){if(!ok)throw new InvalidDataException(was);}
 // Prueft den dauerhaften Weltzustand vor dem Speichern und nach dem Laden.
 public void Pruefe(){
   Sicher();
   var spielerIds=new HashSet<int>();
   foreach(var p in teilnehmer){
     Muss(p!=null&&p.id>=0&&spielerIds.Add(p.id),"Gemeinschaft: Spieler");
     Muss(p.name!=null&&p.gruppe>=0&&p.muenzen>=0&&p.muenzen<=GeldGrenze,"Gemeinschaft: Spielerdaten");
     Muss(p.besitz!=null,"Gemeinschaft: Besitzliste");
     var arten=new HashSet<int>();
     foreach(var b in p.besitz)Muss(b!=null&&b.art>=0&&b.menge>0&&b.menge<=BestandGrenze&&arten.Add(b.art),"Gemeinschaft: Besitz");
   }
   var gruppenIds=new HashSet<int>();
   foreach(var g in gruppen){
     Muss(g!=null&&g.id>0&&gruppenIds.Add(g.id)&&g.name!=null&&g.mitglieder!=null&&g.mitglieder.Count>0,"Gemeinschaft: Gruppe");
     var mitglieder=new HashSet<int>();
     foreach(int id in g.mitglieder){
       var p=Spieler(id);Muss(mitglieder.Add(id)&&p!=null&&p.gruppe==g.id,"Gemeinschaft: Gruppenmitglied");
     }
     Muss(mitglieder.Contains(g.anfuehrer),"Gemeinschaft: Gruppenanfuehrer");
   }
   foreach(var p in teilnehmer)if(p.gruppe!=0){
     var g=Gruppe(p.gruppe);Muss(g!=null&&g.mitglieder.Contains(p.id),"Gemeinschaft: Gruppenzuordnung");
   }
   var siedlungIds=new HashSet<int>();
   foreach(var d in siedlungen){
     Muss(d!=null&&d.id>0&&siedlungIds.Add(d.id)&&d.name!=null&&d.kasse>=0&&d.kasse<=GeldGrenze&&d.ausbau>=0&&d.konflikt>=0,"Gemeinschaft: Siedlung");
     var buerger=new HashSet<int>();
     foreach(int id in d.buerger)Muss(buerger.Add(id)&&Spieler(id)!=null,"Gemeinschaft: Buerger");
     Muss(d.markt!=null,"Gemeinschaft: Markt");
     var waren=new HashSet<int>();
     foreach(var w in d.markt)Muss(w!=null&&w.art>=0&&waren.Add(w.art)&&w.bestand>=0&&w.bestand<=BestandGrenze&&w.preis>0,"Gemeinschaft: Marktware");
   }
   var jagdIds=new HashSet<int>();int maxJagd=0;
   foreach(var j in jagden){
     Muss(j!=null&&j.id>0&&jagdIds.Add(j.id)&&j.name!=null&&j.quelle!=null&&j.gruppe>=0&&j.ware>=0&&j.beute>=0&&j.beute<=BestandGrenze,"Gemeinschaft: Jagd");
     Muss(j.status==Offen||j.status==Pausiert||j.status==Abgebrochen||j.status==Abgeschlossen,"Gemeinschaft: Jagdstatus");
     Muss(j.teilnehmer!=null&&j.teilnehmer.Count>0&&j.beigetreten!=null&&j.verteilt!=null,"Gemeinschaft: Jagdlisten");
     var tn=new HashSet<int>();foreach(int id in j.teilnehmer)Muss(tn.Add(id)&&Spieler(id)!=null,"Gemeinschaft: Jagdteilnehmer");
     var bj=new HashSet<int>();foreach(int id in j.beigetreten)Muss(bj.Add(id)&&Spieler(id)!=null&&j.status==Abgeschlossen,"Gemeinschaft: Jagdbeitritt");
     var vt=new HashSet<int>();foreach(int id in j.verteilt)Muss(vt.Add(id)&&tn.Contains(id),"Gemeinschaft: Jagdverteilung");
     if(j.status==Abgeschlossen)Muss(j.verteilt.Count==tn.Count,"Gemeinschaft: Jagdabschluss");
     else Muss(j.verteilt.Count==0&&j.beute==0,"Gemeinschaft: offene Jagdbeute");
     if(j.id>maxJagd)maxJagd=j.id;
   }
   var karawanenIds=new HashSet<int>();int maxKar=0;
   foreach(var k in karawanen){
     Muss(k!=null&&k.id>0&&karawanenIds.Add(k.id)&&k.name!=null&&k.von>0&&k.nach>0&&k.von!=k.nach&&k.ware>=0&&k.menge>0&&k.menge<=BestandGrenze&&k.belohnung>=0&&k.belohnung<=GeldGrenze,"Gemeinschaft: Karawane");
     Muss(Siedlung(k.von)!=null&&Siedlung(k.nach)!=null,"Gemeinschaft: Karawanenorte");
     Muss(k.status==Unterwegs||k.status==Angekommen||k.status==Gepluendert,"Gemeinschaft: Karawanenstatus");
     Muss(k.gleitschutz!=null,"Gemeinschaft: Geleitschutz");
     var gs=new HashSet<int>();foreach(int id in k.gleitschutz)Muss(gs.Add(id)&&Spieler(id)!=null,"Gemeinschaft: Karawanengeleit");
     if(k.id>maxKar)maxKar=k.id;
   }
   int maxGruppe=0;foreach(var g in gruppen)if(g.id>maxGruppe)maxGruppe=g.id;
   Muss(naechsteGruppe>maxGruppe&&naechsteJagd>maxJagd&&naechsteKarawane>maxKar,"Gemeinschaft: Zaehler");
   var ereignisIds=new HashSet<string>();
   foreach(var e in ereignisse)Muss(!string.IsNullOrEmpty(e)&&ereignisIds.Add(e),"Gemeinschaft: Ereignis");
 }
}

public partial class Fahrt {
 // Spiegel eines abgeschlossenen Kapitels in den dauerhaften lokalen Weltzustand.
 // Der Quelle-Schluessel macht den Abgleich bei Rueckkehr und erneutem Laden idempotent.
 public void GemeinschaftAbgleichen(){
   if(s==null||k==null||!k.gewonnen)return;
   if(s.gemeinschaft==null)s.gemeinschaft=new Gemeinschaft();
   var gm=s.gemeinschaft;gm.Sicher();
   gm.SpielerAnlegen(s.hero,"Reisende "+(s.hero+1));
   string quelle="kapitel:"+s.hero+":"+k.id+":"+k.flut+":"+k.anfang;
   var jagd=gm.JagdMitQuelle(quelle);
   if(jagd==null){
     int id=gm.JagdStarten(s.hero,"Gemeinsame Jagd "+s.hero,0);
     jagd=gm.Jagd(id);
     if(jagd==null)return;
     jagd.quelle=quelle;
   }
   if(jagd.status!=Gemeinschaft.Abgeschlossen)gm.JagdAbschliessen(jagd.id,quelle,1);
 }
}
}
