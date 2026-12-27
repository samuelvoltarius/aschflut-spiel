using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Z57/Z58: neue Reise, Einweisung mit echten Tasten, Überspringen und Nachholen, Ortsdienste, Marken, Heimkehr, Speichern.
 IEnumerator Einstiegprobe(){
   Bereit();ZumTitel();Bildgang();
   Check(Path.GetFullPath(Spielstand.Ordner).StartsWith(Path.GetFullPath(report),StringComparison.OrdinalIgnoreCase),"Prüfordner");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste(KeyCode.Alpha1);Bildgang();Prueftaste(KeyCode.Return);Bildgang();
   var f=fahrt;var g=f.g;var s=f.s;var e=f.Einweisung;
   Check(g.Bruch&&Frei,"Reise bereit");
   void Ruhe(){f.Heile(f.fx.hp);foreach(var m in f.k.gegner){m.alarm=0;m.reiz=false;}}
   IEnumerator Gehe(int n){for(int i=0;i<n;i++){Bildgang(.022f);Ruhe();if(i%12==11)yield return null;}}
   yield return Gehe(60);

   // 1) Angebot, dann alle sieben Lektionen durch wirkliche Handlungen.
   Check(Einweisung.Angebot(s)&&!e.Laeuft,"Angebot offen");
   yield return Beleg("Einstieg_Angebot");
   Prueftaste(KeyCode.Return);Check(e.lektion==0&&!Einweisung.Angebot(s),"Einweisung beginnt");
   yield return Beleg("Einstieg_Kamera");
   for(int i=0;i<20;i++){spielWinkel+=.06f;Bildgang(.022f);} // Mausbewegung ist im Test gesperrt
   Check(e.Erstes&&!e.Zweites,"Umsehen allein reicht nicht");
   Prueftaste(KeyCode.V);Bildgang();Bildgang();Check(Einweisung.Erledigt(s,0),"Lektion Kamera");
   IEnumerator Naechste(int nr){for(int i=0;i<140&&e.lektion!=nr;i++){Bildgang(.022f);Ruhe();if(i%12==11)yield return null;}Check(e.lektion==nr,"Lektion folgt "+nr+" statt "+e.lektion);}
   if(!Schulter)Prueftaste(KeyCode.V);
   yield return Naechste(1);
   var daheim=g.shrines[8].P;
   for(int runde=0;runde<4&&!e.Erstes;runde++){f.Weg(g.shrines[runde%2==0?6:1].P);for(int i=0;i<150&&f.route.Count>0;i++){Bildgang(.022f);Ruhe();if(i%12==11)yield return null;}}
   Log("Einstieg Laufstrecke · Umwege "+f.Umwege+" · Ort "+f.p.ort+" · Weg "+f.route.Count);
   Check(e.Erstes,"Laufstrecke");
   Prueftaste(KeyCode.Space);yield return Gehe(90);
   Check(Einweisung.Erledigt(s,1),"Lektion Bewegung");yield return Naechste(2);
   IEnumerator Zu(Vector2 q,int id){Check(f.Weg(q),"Weg zu "+id);for(int i=0;i<400&&f.route.Count>0&&Vector2.Distance(f.p.ort,q)>1.6f;i++){Bildgang(.022f);Ruhe();if(i%12==11)yield return null;}f.Stopp();Bildgang();}
   yield return Zu(daheim,8);Check(f.Interaktion(8),"Vesper antwortet "+Vector2.Distance(f.p.ort,daheim));Bildgang();
   Check(Einweisung.Erledigt(s,2),"Lektion Ansprechen");yield return Beleg("Einstieg_Vesper");yield return Naechste(3);
   Prueftaste(KeyCode.Alpha1);yield return Gehe(40);
   if(!e.Erstes){f.Fokus(1000);Prueftaste(KeyCode.Alpha2);yield return Gehe(40);}
   Check(e.Erstes,"Angriff erkannt");
   Prueftaste(KeyCode.LeftControl);yield return Gehe(10);
   Check(Einweisung.Erledigt(s,3),"Lektion Kampf");yield return Naechste(4);
   yield return Zu(g.shrines[5].P,5);if(!f.k.offen[5])f.Interaktion(5);yield return Gehe(5);
   Check(Einweisung.Erledigt(s,4),"Lektion Sammeln");yield return Naechste(5);
   Prueftaste(KeyCode.M);Check(fenster=="karte","Karte offen");Prueftaste(KeyCode.DownArrow);Bildgang();
   Check(Einweisung.Erledigt(s,5),"Lektion Karte");Fortfahren();yield return Naechste(6);
   Prueftaste(KeyCode.F1);Bildgang();Check(hilfe&&Einweisung.Erledigt(s,6),"Lektion Hilfe");
   yield return Beleg("Einstieg_Hilfe");
   hilfe=false;for(int i=0;i<140&&e.Laeuft;i++)Bildgang(.022f);
   Check(!e.Laeuft&&(s.einweisung&Einweisung.Alle)==Einweisung.Alle,"Einweisung vollständig");
   Log("Einstieg OK Einweisung mit 7 Lektionen");

   // 2) Einzeln nachholen und überspringen, ohne den Fortschritt zu fälschen.
   s.einweisung=Einweisung.Entschieden;e.Beginne(f,3,true,spielWinkel);Bildgang();
   Prueftaste(KeyCode.Backspace);Check(!e.Laeuft&&!Einweisung.Erledigt(s,3),"Einzelne Lektion übersprungen");
   s.einweisung=0;Bildgang();Prueftaste(KeyCode.Backspace);
   Check(!Einweisung.Angebot(s)&&!e.Laeuft,"Angebot abgelehnt");yield return Gehe(30);Check(!e.Laeuft,"Fragt nicht erneut");
   var alt=new Chronik{level=3};Einweisung.Altstand(alt);Check(!Einweisung.Angebot(alt),"Altstand wird nicht gefragt");
   Log("Einstieg OK Überspringen, Nachholen, Altstand");

   // 3) Ortsdienste: zehn Einträge, Orte erreichbar, Nacht ändert Wirt und Schmied nur nach ihrem Zustand.
   var d=f.Ortsdienste();Check(d.Count==10,"Zehn Dienste");
   foreach(var x in d){Log("Dienst "+x.name+" · "+x.wer+" · "+x.stand+" · offen "+x.offen+" · Ort "+x.ort.HasValue);
      if(x.offen&&x.ort.HasValue)Check(g.suche.Finde(f.p.ort,x.ort.Value,f.Offen,kartenWeg),"Dienst erreichbar "+x.name);}
   if(f.Schmied!=null){int st=f.Schmied.status;f.Schmied.status=2;var n=f.Ortsdienste()[3];Check(!n.offen&&n.stand.Contains("Morgen"),"Schläfer hat geschlossen");f.Schmied.status=st;}
   Prueftaste(KeyCode.M);Prueftaste(KeyCode.U);dienstAnsicht=true;yield return Beleg("Einstieg_Dienste");
   Fortfahren();Check(fenster=="","Karte zu");
   Prueftaste(KeyCode.M);Check(!dienstAnsicht&&!auftragsAnsicht,"Karte öffnet ohne Blatt");

   // 4) Marken: setzen, benennen, entfernen, Obergrenze; Wege nur bekannt zeichnen.
   Prueftaste(KeyCode.DownArrow);Prueftaste(KeyCode.DownArrow);Prueftaste(KeyCode.Space);
   Check(f.k.marken.Count==1&&f.k.marken[0].name.StartsWith("Marke bei "),"Marke gesetzt "+f.k.marken.Count);
   Prueftaste(KeyCode.Space);Check(f.k.marken.Count==0,"Marke entfernt");Prueftaste(KeyCode.Space);
   yield return Beleg("Einstieg_Karte");
   Fortfahren();
   for(int i=0;f.k.marken.Count<Fahrt.MaxMarken&&i<40;i++)f.MarkeUmschalten(g.zones[i%g.zones.Length].P+new Vector2(3*(i/g.zones.Length),2),out _);
   Check(f.k.marken.Count==Fahrt.MaxMarken&&!f.MarkeUmschalten(new Vector2(500,500),out _),"Obergrenze der Marken");
   f.k.marken.RemoveRange(1,Fahrt.MaxMarken-1);
   var abzweig=f.ErsterAbzweig(g.zones[4].P);
   Log("Abzweig zu "+g.zones[4].name+" ·"+abzweig+" · Zone0 "+g.zones[0].P+" Zone6 "+g.zones[6].P);
   Check(abzweig.Length>0&&g.zones[6].P.y<g.zones[0].P.y,"Erster Abzweig und Himmelsrichtung");
   yield return Beleg("Einstieg_Kompass");

   // 5) Speichern und Laden behalten Einweisung, Marke und Heimort; kaputte Marken kippen den Stand nicht.
   f.k.heimort=1;var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));
   var kk=kopie.Reise(g.id);Check(kopie.einweisung==s.einweisung&&kk.marken.Count==1&&kk.heimort==1&&kk.marken[0].name==f.k.marken[0].name,"Speicherstand");
   kk.marken.Add(new Kartenmarke{ort=new Vector2(float.NaN,0)});kk.heimort=9;Spielstand.Teste(kopie,s.hero);
   Check(kk.marken.Count==1&&kk.heimort==0,"Kaputte Marke verworfen");

   // 6) Heimkehr: Altar, Herberge, Sperre bei begleiteter Fracht.
   IEnumerator Heimreise(string wo,Vector2 soll,float weit){
      var fern=g.zones[1].P;f.p.ort=g.Nahe(fern,.44f,f.Offen,fern);Bildgang();f.k.gefahr=0;f.p.hueter=20; // Treffer bricht die Heimkehr zu Recht ab
      Check(f.Heim(),"Heimkehr beginnt "+wo);
      for(int i=0;i<160&&f.k.heimkehr>0;i++){Bildgang(.022f);f.k.gefahr=0;Ruhe();if(i%12==11)yield return null;}
      Log("Heimkehr "+wo+" · Rest "+f.k.heimkehr+" · Sturz "+f.k.sturzAktiv+" · Leben "+f.p.hp+" · Abstand "+Vector2.Distance(f.p.ort,soll).ToString("F2"));
      Check(Vector2.Distance(f.p.ort,soll)<weit&&g.Frei(f.p.ort,.34f,f.Offen),"Heimkehr "+wo);
   }
   f.k.heimort=0;yield return Heimreise("Altar",g.altar.P,3);
   if(f.HerbergeMoeglich){Check(f.HeimortWaehlen(true),"Heimort Herberge");yield return Heimreise("Herberge",f.Wirt.Arbeitsort,6);}
   else{f.HeimortWaehlen(true);Check(f.k.heimort==0,"Ohne Herberge kein Heimort");
      f.k.heimort=1;yield return Heimreise("fehlende Herberge",g.altar.P,3);f.k.heimort=0;Log("Heimkehr · Ort hat noch keine Herberge, Ersatz ist der Altar");}
   Check(f.s.markt!=null&&f.s.markt.routen!=null,"Markt vorhanden");
   if(f.s.markt.routen.Count>0){
      var r=f.s.markt.routen[0];int vor=r.GeleitStatus;var fern=g.zones[1].P;f.p.ort=g.Nahe(fern,.44f,f.Offen,fern);f.k.gefahr=0;f.k.heimkehr=0;
      r.GeleitStatus=1;f.Heim();Check(f.k.heimkehr==0,"Geleit sperrt Heimkehr");r.GeleitStatus=vor;
      Log("Heimkehr OK Geleit sperrt");
   }else Log("Heimkehr OFFEN keine Handelsroute zum Prüfen");
   // 7) Hängenbleiben nennt den Grund (D00.13): in viele Richtungen gegen die Grenze laufen.
   f.k.heimkehr=0;var gruende=new System.Collections.Generic.HashSet<string>();int haengt=0;
   for(int i=0;i<16;i++){
      f.p.ort=g.altar.P;f.Stopp();f.p.ort=g.Nahe(g.zones[i%3].P,.44f,f.Offen,g.altar.P);f.k.gefahr=0;
      f.k.zeit+=Fahrt.SperrPause;var dir=Fahrt.Richtung(i*PI/8);int still=0;var alt2=f.p.ort;
      for(int n=0;n<1100&&still<30;n++){f.k.gefahr=0;Ruhe();f.Reisetick(Fahrt.Takt,dir,false,false,false,f.p.ort,0);
         still=Vector2.Distance(alt2,f.p.ort)<.002f?still+1:0;alt2=f.p.ort;if(n%200==199)yield return null;}
      if(still<30)continue;
      haengt++;f.k.gefahr=0;f.k.zeit+=Fahrt.SperrPause;
      for(int n=0;n<60;n++){f.k.gefahr=0;f.Reisetick(Fahrt.Takt,dir,false,false,false,f.p.ort,0);}
      Check(f.SperrGrund!=null,"Sperrgrund fehlt "+i);gruende.Add(f.SperrGrund);Log("Sperre "+i+" · "+f.p.ort+" · "+f.SperrGrund);Bildgang();
   }
   Check(haengt>0,"Keine Grenze erreicht");
   Check(!gruende.Contains("Hier geht es nicht weiter.")||gruende.Count>1,"Sperrgrund bleibt unbestimmt");
   // 8) Herberge: Wirt und Siedlung nachgestellt, weil im neuen Stand noch keine Schankstube steht.
   if(!f.HerbergeMoeglich){
      var platz=g.Nahe(g.zones[3].P,.44f,f.Offen,g.zones[3].P);
      s.siedlungen??=new System.Collections.Generic.List<Siedlung>();s.siedlungen.Add(new Siedlung{id=1,gebiet=g.id,name="Probe",x=platz.x,z=platz.y});
      s.wirtperson=new WirtPerson{gebiet=g.id,siedlung=1,x=platz.x,z=platz.y,arbeitsX=platz.x,arbeitsZ=platz.y,status=4};
      foreach(var m in f.k.gegner)if((m.ort-platz).sqrMagnitude<100)m.hp=0;
      f.k.gefahr=0;Check(f.HeimortWaehlen(true)&&f.HerbergeAlsHeim,"Heimort Herberge");
      Check(f.Ortsdienste()[1].offen,"Herberge offen");
      yield return Heimreise("Herberge",platz,4.6f);Check(Vector2.Distance(f.p.ort,g.altar.P)>10,"Nicht am Altar");
      s.wirtperson.status=2;Check(!f.Ortsdienste()[1].offen,"Wirt schläft");
      f.Zurueck();Check(f.Daheim,"Tod führt weiter zum Altar");
   }
   Log("Einstiegprobe OK");Application.Quit(0);
 }
}
}
