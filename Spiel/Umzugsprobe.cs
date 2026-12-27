using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
namespace Aschflut {
public partial class Ablauf {
 // Glockenbruch-Demo von 0.9.0 (20 Zonen) in das erweiterte Gelände (32 Zonen): alter Stand wird nur im Prüfordner
 // nachgebaut, zweimal gespeichert und geladen. Erwartet Weg2.json = WegNeu.json. Das Hauptprofil bleibt unberührt.
 IEnumerator Umzugsprobe(){
   Bereit();ZumTitel();Bildgang();
   Check(Test,"Nur im Prüfordner");
   int nr=Mathf.Clamp(int.Parse(Arg("--person","0")),0,2);
   string pfad=Spielstand.Pfad(nr,true),haupt=Spielstand.Pfad(nr);
   string wurzel=Path.GetFullPath(report)+Path.DirectorySeparatorChar;
   Check(Path.GetFullPath(pfad).StartsWith(wurzel,StringComparison.OrdinalIgnoreCase),"Testprofil im Prüfordner");
   Check(!File.Exists(pfad+".v090"),"Prüfordner enthält Reste einer früheren Umzugsprobe");
   string hauptVorher=File.Exists(haupt)?File.ReadAllText(haupt):null;
   var alteHeime=new Dictionary<int,Vector2>();
   int gegnerAlt=0,beuteId=0;
   Vector2 beuteAlt=default;

   Fahrt Altstand(Vector2 standort){
     var f=new Fahrt(nr,0,2,411528);
     Check(f.g.Bruch&&f.g.zones.Length==Gebietswechsel.ZonenNeu&&f.k.welt==Gebietswechsel.Welt,"Erweitertes Gelände geladen (Weg2.json fehlt?)");
     var k=f.k;var s=f.s;
     // Zustand von 0.9.0: 20 Zonen, Weltstand fehlt, Koordinaten im alten Gelände.
     k.welt=0;k.gesehen=new bool[Gebietswechsel.ZonenAlt];k.gesehen[0]=k.gesehen[2]=k.gesehen[5]=true;
     k.gegner.RemoveAll(m=>m.zone>=Gebietswechsel.ZonenAlt);
     alteHeime.Clear();
     foreach(var m in k.gegner){
       m.heim=m.heim-Gebietswechsel.Versatz(m.zone);m.ort=m.heim;alteHeime[m.id]=m.heim;
     }
     gegnerAlt=k.gegner.Count;
     f.p.ort=standort;f.p.ziel=default;f.p.folgeziel=default;
     f.Fall(standort+new Vector2(2,1),0,4);
     var l=k.beute[k.beute.Count-1];
     beuteAlt=standort+new Vector2(2,1);l.ort=beuteAlt;beuteId=l.teil.id;
     s.splitter=1234;s.vorrat[0]=5;s.vorrat[3]=2;
     k.offen[3]=k.offen[8]=true;k.tot[0]=true;k.vertrag=2;k.entscheidung=1;k.ernten=4;
     k.nachwuchs[4]=2.5f;k.hausschaeden[1]=.3f;
     return f;
   }
   int[] aktivVorher=null;int besitzVorher=0,folgeVorher=0,levelVorher=0;
   void Merke(Chronik s){aktivVorher=(int[])s.aktiv.Clone();besitzVorher=s.besitz.Count;folgeVorher=s.folge;levelVorher=s.level;}
   void Bestand(Chronik s,string was){
     var k=s.Reise(2);
     Check(s.splitter==1234&&s.vorrat.Length==6&&s.vorrat[0]==5&&s.vorrat[3]==2,"Guthaben "+was);
     Check(s.besitz.Count==besitzVorher&&s.folge==folgeVorher&&s.level==levelVorher,"Ausrüstung "+was);
     for(int i=0;i<6;i++)Check(s.aktiv[i]==aktivVorher[i],"Getragen "+i+" "+was);
     Check(k.offen.Length==25&&k.offen[3]&&k.offen[8]&&!k.offen[4],"Schreine "+was);
     Check(k.tot.Length==3&&k.tot[0]&&!k.tot[1]&&k.vertrag==2&&k.entscheidung==1&&k.ernten==4,"Fortschritt "+was);
     Check(k.nachwuchs.Length==25&&Mathf.Abs(k.nachwuchs[4]-2.5f)<.0001f&&Mathf.Abs(k.hausschaeden[1]-.3f)<.0001f,"Weltzustand "+was);
     Check(k.gesehen.Length==Gebietswechsel.ZonenNeu&&k.gesehen[0]&&k.gesehen[2]&&k.gesehen[5]&&!k.gesehen[1]&&!k.gesehen[6],"Gesehen alt "+was);
     for(int i=Gebietswechsel.ZonenAlt;i<Gebietswechsel.ZonenNeu;i++)Check(!k.gesehen[i],"Neue Zone unbesucht "+i+" "+was);
     Check(k.welt==Gebietswechsel.Welt&&!Gebietswechsel.Unmigriert(s),"Weltstand "+was);
   }
   // 1) Alter Stand, Standort im Roten Kessel
   var f0=Altstand(new Vector2(-55,-4));Merke(f0.s);
   Check(Spielstand.Speichere(f0,out string meldung),meldung);
   string roh=File.ReadAllText(pfad);long zeit0=File.GetLastWriteTimeUtc(pfad).Ticks;
   Check(!File.Exists(pfad+".v090"),"Kein Umzug beim ersten Speichern");
   var alt=Spielstand.Lade(nr,out meldung,true);Check(alt!=null,meldung);
   var ka=alt.Reise(2);
   Check(ka.welt==0&&ka.gesehen.Length==Gebietswechsel.ZonenAlt&&Gebietswechsel.Unmigriert(alt),"Lesen migriert nicht");
   Check(roh==File.ReadAllText(pfad)&&zeit0==File.GetLastWriteTimeUtc(pfad).Ticks,"Lesen schreibt nichts");

   // 2) Eintritt in das neue Gelände
   var f1=new Fahrt(nr,0,2,stand:alt);var k1=f1.k;
   Check(roh==File.ReadAllText(pfad),"Eintritt schreibt nichts");
   Bestand(f1.s,"nach Umzug");
   int extras=0;foreach(var a in f1.g.spawn)if(a.zone>=Gebietswechsel.ZonenAlt)extras++;
   Check(extras>0&&k1.gegner.Count==gegnerAlt+extras,"Neue Gegner "+k1.gegner.Count+" / "+gegnerAlt+"+"+extras);
   int bosse=0;foreach(var m in k1.gegner)if(m.Boss>=0)bosse++;
   Check(bosse==3&&f1.g.bosses.Length==3,"Drei Bosse");
   foreach(var m in k1.gegner){
     if(!alteHeime.TryGetValue(m.id,out var heimAlt))continue;
     Check(Vector2.Distance(m.heim,heimAlt+Gebietswechsel.Versatz(m.zone))<6&&f1.g.Frei(m.heim,m.r,true),"Gegner "+m.id+" verschoben");
   }
   Check(Vector2.Distance(f1.p.ort,Gebietswechsel.Verschiebe(new Vector2(-55,-4)))<8&&Gebietswechsel.Erreichbar(f1,f1.p.ort),"Standort im neuen Kessel erreichbar");
   Check(f1.g.Bezirk(f1.p.ort)==2,"Standort im Roten Kessel");
   Lose beute=null;foreach(var l in k1.beute)if(l.teil.id==beuteId)beute=l;
   Check(beute!=null&&f1.g.Frei(beute.ort,.243f,true)&&Vector2.Distance(beute.ort,Gebietswechsel.Verschiebe(beuteAlt))<8,"Beute mitgenommen");
   var ort1=f1.p.ort;var heime1=new Dictionary<int,Vector2>();foreach(var m in k1.gegner)heime1[m.id]=m.heim;

   // 3) Erstes Speichern: Stand von 0.9.0 bleibt als Sicherung
   Check(Spielstand.Speichere(f1,out meldung),meldung);
   Check(File.Exists(pfad+".v090")&&File.ReadAllText(pfad+".v090")==roh,"Sicherung von 0.9.0");
   Check(File.ReadAllText(pfad+".bak")==roh,"Letzte Sicherung");
   var z2=Spielstand.Lade(nr,out meldung,true);Check(z2!=null&&meldung==null,meldung);
   Check(z2.Reise(2).welt==1&&z2.Reise(2).gesehen.Length==Gebietswechsel.ZonenNeu,"Format nach Speichern");
   Check(!Gebietswechsel.Umziehen(z2),"Zweiter Umzug ist leer");
   var f2=new Fahrt(nr,0,2,stand:z2);
   Bestand(f2.s,"zweites Laden");
   Check(f2.k.gegner.Count==k1.gegner.Count&&Vector2.Distance(f2.p.ort,ort1)<.01f,"Standort und Gegnerzahl stabil");
   foreach(var m in f2.k.gegner)Check(heime1.TryGetValue(m.id,out var h)&&Vector2.Distance(h,m.heim)<.01f,"Gegner nicht doppelt verschoben "+m.id);
   Check(f2.k.beute.Count==k1.beute.Count&&Vector2.Distance(f2.k.beute[0].ort,k1.beute[0].ort)<.01f,"Beute stabil");

   // 4) Zweites Speichern und drittes Laden
   Check(Spielstand.Speichere(f2,out meldung),meldung);
   Check(File.ReadAllText(pfad+".v090")==roh,"Sicherung von 0.9.0 bleibt");
   var z3=Spielstand.Lade(nr,out meldung,true);Check(z3!=null&&meldung==null,meldung);
   var f3=new Fahrt(nr,0,2,stand:z3);
   Bestand(f3.s,"drittes Laden");
   Check(f3.k.gegner.Count==k1.gegner.Count&&Vector2.Distance(f3.p.ort,ort1)<.01f,"Standort nach zweitem Speichern stabil");
   Check(f3.k.gesehen.Length==32&&f3.k.offen.Length==25&&f3.k.nachwuchs.Length==25&&f3.k.tot.Length==3,"Feldlängen");

   // 5) Prüfung bleibt streng: falsche Längen werden abgelehnt
   var kz=z3.Reise(2);var gesehenSicher=kz.gesehen;
   kz.gesehen=new bool[Gebietswechsel.ZonenAlt];
   bool abgelehnt=false;
   try{Spielstand.Teste(z3,nr);}catch(InvalidDataException){abgelehnt=true;}
   kz.gesehen=gesehenSicher;
   Check(abgelehnt,"Welt 1 mit 20 Zonen wird abgelehnt");
   Spielstand.Teste(z3,nr);

   // 6) Standort hinter dem geschlossenen Tor: erreichbarer Wegpunkt
   var fb=Altstand(new Vector2(3,-72));Merke(fb.s);
   Check(Spielstand.Speichere(fb,out meldung),meldung);
   var zb=Spielstand.Lade(nr,out meldung,true);Check(zb!=null&&Gebietswechsel.Unmigriert(zb),meldung);
   var f4=new Fahrt(nr,0,2,stand:zb);
   Bestand(f4.s,"Rettung");
   Check(Gebietswechsel.Erreichbar(f4,f4.p.ort)&&f4.g.Frei(f4.p.ort,.34f,f4.Offen),"Standort erreichbar");
   var erwartet=Gebietswechsel.Verschiebe(new Vector2(3,-72));
   bool gerettet=Vector2.Distance(f4.p.ort,erwartet)>8;
   if(gerettet){
     float nah=float.MaxValue;
     foreach(var s in f4.g.shrines)nah=Mathf.Min(nah,Vector2.Distance(s.P,f4.p.ort));
     foreach(var z in f4.g.zones)nah=Mathf.Min(nah,Vector2.Distance(z.P,f4.p.ort));
     Check(nah<6,"Wegpunkt nah "+nah);
   }
   Check(Spielstand.Speichere(f4,out meldung),meldung);
   var zc=Spielstand.Lade(nr,out meldung,true);Check(zc!=null,meldung);
   var f5=new Fahrt(nr,0,2,stand:zc);
   Check(Vector2.Distance(f5.p.ort,f4.p.ort)<.01f,"Rettung nur einmal");

   Check(hauptVorher==(File.Exists(haupt)?File.ReadAllText(haupt):null),"Hauptprofil unverändert");
   Log($"Umzugsprobe OK · {gegnerAlt}+{extras} Gegner · Rettung {(gerettet?"ja":"nicht nötig")}");
   yield return null;
   Application.Quit(0);
 }
}
}
