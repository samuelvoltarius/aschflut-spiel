using System.Collections;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Aufruf: in Pruefen() "--auftragsprobe" auf Auftragsprobe() abbilden (Ablauf.cs gehört nicht zu diesem Zweig).
 IEnumerator Auftragsprobe(){
   Bereit();ZumTitel();yield return null;
   var f=new Fahrt(0,0,2,157721);
   Check(f.g.Bruch&&f.g.shrines.Length>12,"Glockenbruch erwartet");
   var e=f.e;var s=f.s;
   void Hin(int id){f.p.ort=f.g.shrines[id].P;f.k.gefahr=0;f.p.hp=f.fx.hp;}
   int Teile()=>s.besitz.Count;
   int[] Beutel()=>(int[])s.vorrat.Clone();
   bool Gleich(int[] a,int[] b){for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return a.Length==b.Length;}

   // Erst die Jägertasche öffnen (Wegweiser zeigt davor die Schmiedewacht), dann ist der Hauptweg frei
   Hin(5);Check(f.Interaktion(5)&&f.k.offen[5],"Jägertasche öffnen");
   Check(f.AuftragStufen.Length==3&&f.e.verfolge==-1&&!f.AuftragVesper(),"Start ohne Verfolgung");
   // Normaler Weg: Hauptweg bleibt frei, Aufträge sind optional
   Check(f.k.Schluessel==0&&!f.Offen&&f.Wegweiser(true).titel.Contains("Jagd im Bruch"),"Hauptweg ohne Aufträge");
   for(int i=0;i<3;i++)Check(f.Spur(i)!=null&&f.AuftragStufe(i)==0,"Auftrag "+i+" nicht frei");

   // Auftrag 0: Lesen, Fehlversuch, Ablegen am Fundort, einmalig
   Hin(9);
   Check(f.Interaktion(9)&&f.AuftragStufe(0)==1&&e.verfolge==0,"Spur lesen");
   Check(f.Wegweiser().titel.Contains("Glühende Fährte")&&f.Wegweiser(true).titel.Contains("Jagd im Bruch"),"Verfolgung und Hauptweg");
   var vb=Beutel();
   Check(!f.Interaktion(9)&&Gleich(vb,s.vorrat)&&f.AuftragStufe(0)==1,"Ohne Schuppen keine Wirkung");
   s.vorrat[0]=4;
   Check(f.Interaktion(9)&&e.geloest[0]&&s.vorrat[0]==1&&s.vorrat[1]==3,"Ablegen am Fundort");
   vb=Beutel();int n=Teile(),sp=s.splitter;
   Check(!f.Interaktion(9)&&Gleich(vb,s.vorrat)&&Teile()==n&&s.splitter==sp,"Doppelte Belohnung 0");
   Check(!f.AuftragVesper()&&e.verfolge==-1,"Vesper ohne offenen Auftrag");

   // Auftrag 1: Wahl bei Vesper, Fläschchen nötig
   Hin(10);Check(f.Interaktion(10)&&f.AuftragStufe(1)==1,"Schwinge lesen");
   s.vorrat[2]=2;f.p.traenke=0;Hin(8);n=Teile();
   Check(!f.AuftragVesper()&&!e.geloest[1]&&Teile()==n,"Ohne Fläschchen");
   f.p.traenke=3;
   // Erstes E bietet nur an (Preis in der Meldung), nichts wird abgebucht; zweites E nimmt an
   vb=Beutel();
   Check(f.AuftragBereit(1)&&f.Interaktion(8)&&f.VesperWartet(1)&&!e.geloest[1]&&Teile()==n&&f.p.traenke==3&&Gleich(vb,s.vorrat),"Angebot ohne Abbuchung");
   Check(Fahrt.VesperPreis(1).Contains("Fläschchen")&&Fahrt.VesperLohn(1).Contains("Stiefel"),"Preis und Lohn genannt");
   Check(f.Interaktion(8)&&e.geloest[1]&&s.vorrat[2]==0&&f.p.traenke==2&&Teile()==n+1,"Stiefel bei Vesper");
   Check(s.besitz[s.besitz.Count-1].name=="Windfeder · Stiefel","Name Stiefel");
   n=Teile();vb=Beutel();
   Check(!f.AuftragVesper()&&Teile()==n&&Gleich(vb,s.vorrat),"Doppelte Belohnung 1");
   Hin(10);Check(!f.Interaktion(10),"Fundort 1 erledigt");

   // Auftrag 2: Lesen, bei Vesper richten, am Tor einhängen
   Hin(11);Check(f.Interaktion(11),"Klöppel lesen");
   Check(f.AuftragStufe(2)==1,"Stufe Klöppel");
   Hin(11);Check(!f.Interaktion(11)&&!e.geloest[2],"Tor vor dem Richten");
   s.vorrat[4]=2;Hin(8);
   Check(f.Interaktion(8)&&f.AuftragStufe(2)==2&&s.vorrat[4]==0,"Klöppel richten");
   n=Teile();Hin(11);
   Check(f.Interaktion(11)&&e.geloest[2]&&s.vorrat[5]==2&&Teile()==n+1,"Klöppel einhängen");
   Check(e.Anzahl==3&&e.verfolge==3,"Alle drei, Hauptweg bleibt");
   n=Teile();vb=Beutel();Hin(11);
   Check(!f.Interaktion(11)&&Teile()==n&&Gleich(vb,s.vorrat),"Doppelte Belohnung 2");

   // Speichern und Laden (im Speicher): Stufen und Einmaligkeit bleiben
   var s2=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));
   var f2=new Fahrt(0,0,2,stand:s2);
   Check(f2.e.geloest[0]&&f2.e.geloest[1]&&f2.e.geloest[2],"Laden: geborgen");
   n=s2.besitz.Count;vb=(int[])s2.vorrat.Clone();
   f2.p.ort=f2.g.shrines[9].P;f2.k.gefahr=0;
   Check(!f2.Interaktion(9)&&!f2.AuftragVesper()&&s2.besitz.Count==n&&Gleich(vb,s2.vorrat),"Laden: keine zweite Belohnung");

   // Alter Stand: ohne Auftragsfeld, Spur schon geborgen
   var alt=new Fahrt(0,0,2,157721);
   alt.e.auftrag=null;alt.e.geloest[0]=true;alt.k.offen[9]=true;
   Check(alt.AuftragStufe(0)==3&&alt.AuftragStufe(1)==0&&alt.AuftragStufen.Length==3,"Altstand lesbar");
   alt.p.ort=alt.g.shrines[9].P;alt.s.vorrat[0]=5;vb=(int[])alt.s.vorrat.Clone();
   Check(!alt.Interaktion(9)&&Gleich(vb,alt.s.vorrat),"Altstand: kein Lohn");
   alt.p.ort=alt.g.shrines[10].P;
   Check(alt.Interaktion(10)&&alt.AuftragStufe(1)==1,"Altstand: neuer Auftrag beginnt");

   // Alternative Wege in frischem Stand: Armreif nur bei Verfolgung + zweitem E, Ablauf, Priorität, Fundort-Weg
   var b=new Fahrt(0,0,2,157721);var bs=b.s;
   void Dort(int id){b.p.ort=b.g.shrines[id].P;b.k.gefahr=0;}
   Dort(5);b.Interaktion(5);Dort(9);Check(b.Interaktion(9)&&b.e.verfolge==0,"B: Spur lesen");
   bs.vorrat[0]=3;b.e.verfolge=-1;Dort(8);int bn=bs.besitz.Count;vb=(int[])bs.vorrat.Clone();
   Check(!b.AuftragVesper()&&bs.besitz.Count==bn&&Gleich(vb,bs.vorrat),"B: ohne Verfolgung kein Angebot");
   Check(b.AuftragVerfolgen(0)&&b.AuftragVesper()&&!b.e.geloest[0]&&bs.vorrat[0]==3,"B: Angebot ohne Abbuchung");
   Check(b.AuftragVerfolgen(0)==false&&!b.VesperWartet(0),"B: Verfolgung lösen verwirft Angebot");
   b.AuftragVerfolgen(0);b.AuftragVesper();b.k.zeit+=7;
   Check(!b.VesperWartet(0)&&bs.vorrat[0]==3,"B: Angebot verfällt");
   Check(b.AuftragVesper()&&b.AuftragVesper()&&b.e.geloest[0]&&bs.vorrat[0]==0&&bs.vorrat[1]==0&&bs.besitz.Count==bn+1,"B: Armreif nach zweitem E");
   Check(bs.besitz[bs.besitz.Count-1].name=="Köhlerglut · Armreif"&&!b.AuftragVesper(),"B: Armreif einmalig");
   // Priorität: verfolgter Auftrag vor Klöppel nicht nötig – Klöppel (Pflichtstufe) läuft ohne Rückfrage, wenn nichts anderes verfolgt wird
   Dort(11);b.Interaktion(11);bs.vorrat[4]=2;Dort(8);vb=(int[])bs.vorrat.Clone();
   Check(b.AuftragVesper()&&b.AuftragStufe(2)==2&&bs.vorrat[4]==0,"B: Klöppel ohne Rückfrage");
   // Fundort-Weg für Auftrag 1 kostet Fläschchen genau einmal
   Dort(10);Check(b.Interaktion(10),"B: Schwinge lesen");bs.vorrat[2]=2;b.p.traenke=1;
   Check(b.Interaktion(10)&&b.e.geloest[1]&&b.p.traenke==0&&bs.vorrat[2]==0,"B: Fundortweg");
   vb=(int[])bs.vorrat.Clone();Dort(8);
   Check(!b.AuftragVesper()&&Gleich(vb,bs.vorrat),"B: nichts doppelt");

   Log("Auftragsprobe OK");Application.Quit(0);
 }
}
}
