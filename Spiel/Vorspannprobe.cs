using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // --teil 4: neue eigene Figur. Flutnacht ohne eigene Figur, dann Erstellung, dann Rückblick bis Ruf, dann freie Reise.
 IEnumerator Vorspannweg(){
   Bereit();ZumTitel();yield return null;ErBeginne();for(int i=0;i<8&&szene==null;i++){Bildgang(.03f);yield return null;}
   Check(szene!=null&&ort==Ort.Erstellung&&Szenenbild.teil=="Flutnacht","Vorspann vor der Erstellung");
   bool ohne=true;foreach(var e in szene.bilder)ohne&=e.ohneFigur;Check(ohne,"Eigene Figur ist vor der Erstellung nie im Bild");
   for(int i=0;i<30;i++)Bildgang(.05f);yield return Beleg("Weg_1_Flutnacht");
   szenenNr=szene.bilder.Count-1;EinstellungBeginnen();float w=0;while(szene!=null&&w<20){w+=.095f;Bildgang(.095f);if(Mathf.Abs(w-7)<.05f)yield return Beleg("Weg_2_Erwachen");}
   Check(szene==null&&ort==Ort.Erstellung&&er!=null&&statisten.Count==0,"Danach beginnt die Erstellung");for(int i=0;i<20;i++){Bildgang(.03f);if(i%5==4)yield return null;}yield return Beleg("Weg_3_Erstellung");
   er.g.volk=1;er.herkunft=2;er.klasse=2;er.g.name="Brynja";ErGeaendert();ErBuehneWechsel();ErGehe(9);for(int i=0;i<12;i++){Bildgang(.03f);yield return null;}yield return Beleg("Weg_4_Uebersicht");
   ErStarte();for(int i=0;i<8&&szene==null;i++){Bildgang(.03f);yield return null;}
   Check(szene!=null&&ort==Ort.Reise&&Szenenbild.teil=="Rückblick"&&fahrt.s.gestalt.volk==1&&fahrt.FigurenName=="Brynja","Rückblick nach der Erstellung");
   for(int i=0;i<40;i++)Bildgang(.05f);yield return Beleg("Weg_5_Rueckblick");
   szenenNr=szene.bilder.Count-1;EinstellungBeginnen();w=0;while(szene!=null&&w<12){w+=.095f;Bildgang(.095f);}
   Check(szene==null&&Frei&&fahrt.p.hp>0,"Danach freie Reise");for(int i=0;i<30;i++){Bildgang(.03f);if(i%8==7)yield return null;}yield return Beleg("Weg_6_Reise");
   Check(File.Exists(Spielstand.Pfad(fahrt.s.platz)),"Spielstand der neuen Figur liegt vor");
   // Ein angefangener Entwurf setzt ohne Vorspann fort
   ZumTitel();ErBeginne();for(int i=0;i<8;i++){Bildgang(.03f);yield return null;}Check(szene!=null,"Zweite neue Figur sieht die Flutnacht");Prueftaste(KeyCode.Escape);Prueftaste(KeyCode.Return);Bildgang();Check(szene==null&&ort==Ort.Erstellung,"Alles überspringen führt zur Erstellung");
   ErSichern();ZumTitel();ErBeginne();for(int i=0;i<8;i++){Bildgang(.03f);yield return null;}Check(szene==null&&ort==Ort.Erstellung,"Entwurf geht ohne Vorspann weiter");ErVerwerfen();
   Log("Vorspann OK Weg über die Erstellung");Application.Quit(0);
 }
 // Z91: Vorspann aus einer neuen Reise, komplett in Spielzeit, danach Einweisung. --teil 1 erste Hälfte, 2 Bedienung, 3 zweite Hälfte bis in die Einweisung. Die Hälften überlappen in einer Einstellung.
 IEnumerator Vorspannprobe(){
   string teil=Arg("--teil","1");if(teil=="4"){yield return Vorspannweg();yield break;}Bereit();ZumTitel();Bildgang();
   Prueftaste(KeyCode.Return);Bildgang();Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste(KeyCode.Alpha1);Bildgang();
   stilwahl=2;artwahl=1;volkwahl=2;gestaltNeu[AktuellesProfil]=null;
   Prueftaste(KeyCode.Return);var f=fahrt;
   Check(f!=null&&f.s.stil==2&&f.s.art==1&&f.s.herkunft==2,"Zwerg, Glockenhirten, Schwert und Schild");
   Check(szene!=null&&fenster=="szene"&&!Frei,"Vorspann beginnt mit der neuen Reise");
   string Stand()=>JsonUtility.ToJson(f.s)+"|"+f.p.ort+f.p.winkel+f.p.hp+f.p.schritt+"|"+f.k.zeit+"|"+f.k.gegner.Count+f.k.beute.Count+"|"+wetterModus;
   // Nennt bei einer Abweichung die Stelle, statt nur rot zu werden.
   int abweichung=0;
   bool Gleich(string a,string b,string wo){
     if(a==b)return true;abweichung++;if(abweichung>6)return true;int i=0;while(i<a.Length&&i<b.Length&&a[i]==b[i])i++;
     string T(string x)=>x.Substring(Max(0,i-160),Min(240,x.Length-Max(0,i-160)));Log("Abweichung "+wo+" · vorher …"+T(a));Log("Abweichung "+wo+" · jetzt …"+T(b));return false;
   }
   bool Kopf(string a,string b,string wo)=>Gleich(a.Split('|')[0],b.Split('|')[0],wo);
   string vorher=Stand();var auge=reiseAuge;float summe=szene.Laenge;
   Check(summe>=60&&summe<=95,"Länge "+summe.ToString("F1")+" s");
   if(teil=="1"||teil=="3"){
     const int Naht=6;bool hinten=teil=="3";if(hinten){szenenNr=Naht;EinstellungBeginnen();}
     summe=0;for(int i=0;i<szene.bilder.Count;i++)if(hinten?i>=Naht:i<=Naht)summe+=szene.bilder[i].dauer;
     var uhrBild=new System.Diagnostics.Stopwatch();var ganz=System.Diagnostics.Stopwatch.StartNew();
     int nr=-1,bilder=0,gaeste=0;float sprung=0,naechstes=0,uhr=0;var letzte=Vector3.zero;string wo="";
     for(int i=0;i<2200&&szene!=null&&(hinten||szenenNr<=Naht);i++){
       bool neu=nr!=szenenNr;nr=szenenNr;uhrBild.Start();Bildgang(.095f);uhrBild.Stop();uhr+=.095f;if(szene==null)break;
       // Der Vergleich gilt immer gegen den Anfang, deshalb genügt jedes zehnte Bild.
       if((neu||i%10==9)&&!Gleich(vorher,Stand(),Szenenbild.name))vorher=Stand();Check(Weltzeit.Szenenphase<0,"Uhr der Reise zurück");
       if(!neu&&nr==szenenNr&&!string.IsNullOrEmpty(Szenenbild.clip)&&held.stil!=3)Check(held.zeichen.verwahrt<.1f,$"Waffe in der Hand in {Szenenbild.name} · verstaut {held.zeichen.verwahrt:F2}");
       if(!neu&&nr==szenenNr&&Szenenbild.leer){int da=0;foreach(var o in f.NetzKoerper()){var t=o.transform;gaeste++;if(t.position.y>f.g.Hoehe(Karte(t.position))-20)da++;}Check(da==0,$"Niemand steht noch im geflohenen Dorf in {Szenenbild.name} · {da}");}
       if(!neu&&nr==szenenNr){float d=(cam.transform.position-letzte).magnitude;if(d>sprung){sprung=d;wo=Szenenbild.name;}}
       letzte=cam.transform.position;
       if(uhr>=naechstes){Foto($"Folge-{(hinten?50:0)+bilder:00}-{Szenenbild.name}",bQA,hQA);bilder++;naechstes+=3.2f;}
       if(i%100==99)Log($"Tempo Bild {i+1} · Bildgang {uhrBild.ElapsedMilliseconds/(i+1f):F1} ms · gesamt {ganz.ElapsedMilliseconds/(i+1f):F1} ms je Bild");
       if(i%12==11)yield return null;
     }
     Check(abweichung==0,"Spielstand in jedem Bild unverändert");
     Check(gaeste>0,"Die Probe hat Dorfleute zum Prüfen gefunden");
     Check((hinten?szene==null:szenenNr==Naht+1)&&Abs(uhr-summe)<1.5f,$"Läuft in Spielzeit durch · {uhr:F1} s");Log($"Spielzeit {uhr:F1} s von {summe:F1} s · größter Kameraschritt {sprung:F3} m in {wo}");
     Check(sprung<.6f,$"Kamera ohne Sprung · {sprung:F3} m in {wo}");
     if(!hinten){Log($"Vorspann OK erste Hälfte · {bilder} Bilder");Application.Quit(0);yield break;}
     Check((letzte-auge).magnitude<.25f,$"Übergang in die Spielkamera · {(letzte-auge).magnitude:F3} m");
     Check(Kopf(vorher,Stand(),"Ende"),"Spielstand nach dem Vorspann gleich");
     Check(Frei&&fenster==""&&Einweisung.Angebot(f.s),"Danach frei, Einweisung wird angeboten");
     for(int i=0;i<40;i++){Bildgang(.03f);if(i%8==7)yield return null;}yield return Beleg("Vorspann_Danach");
     Prueftaste(KeyCode.Return);Check(f.Einweisung.lektion==0,"Einweisung beginnt nach dem Vorspann");
     Log($"Vorspann OK zweite Hälfte · {bilder} Bilder");Application.Quit(0);yield break;
   }
   // Bedienung: Der zweite Druck überspringt den laufenden Teil, nach dem letzten Teil endet die Szene
   for(int i=0;i<30;i++)Bildgang(.05f);
   Prueftaste(KeyCode.Return);Check(szene!=null&&szenenHinweis>uiZeit,"Erster Druck zeigt nur den Hinweis");yield return Beleg("Vorspann_Hinweis");
   string ersterTeil=Szenenbild.teil;Prueftaste(KeyCode.Return);Check(szene!=null&&Szenenbild.teil!=ersterTeil&&szenenZeit<.2f,"Zweiter Druck überspringt den Teil");
   var teile=new System.Collections.Generic.List<string>{ersterTeil};for(int i=0;i<12&&szene!=null;i++){teile.Add(Szenenbild.teil);for(int j=0;j<4;j++)Bildgang(.05f);Prueftaste(KeyCode.Return);}
   Log("Teile · "+string.Join(" · ",teile));Check(szene==null&&Frei&&fenster==""&&teile.Count==5,"Jeder Teil einzeln übersprungen · "+teile.Count);
   Check(Kopf(vorher,Stand(),"Ende"),"Überspringen ändert nichts am Spielstand");Check(statisten.Count==0&&szenenTiere.Count==0,"Nichts bleibt zurück");
   for(int i=0;i<30;i++)Bildgang(.03f);Check(szenenBlende==null,"Blende freigegeben");yield return Beleg("Vorspann_Uebersprungen");
   Prueftaste(KeyCode.Backspace);Log("Vorspann OK Überspringen");
   // Wiederansehen im Auftragsblatt mit echtem Klick
   for(int i=0;i<20;i++){f.Heile(f.fx.hp);Bildgang(.03f);}
   Prueftaste(KeyCode.M);Prueftaste(KeyCode.U);Bildgang();Check(auftragsAnsicht,"Auftragsblatt offen");yield return Beleg("Vorspann_Tagebuch");
   Speichern();vorher=Stand();VorspannAnsehen();Check(szene!=null,"Vorspann erneut angesehen");
   // Pause hält Bild und Uhr an
   for(int i=0;i<60;i++)Bildgang(.05f);Prueftaste(KeyCode.Escape);float halt=szenenZeit;var steht=cam.transform.position;
   for(int i=0;i<20;i++)Bildgang(.05f);Check(szenenPause&&szenenZeit==halt&&(cam.transform.position-steht).magnitude<.001f,"Pause hält an");
   yield return Beleg("Vorspann_Pause");Prueftaste(KeyCode.Escape);Bildgang(.05f);Check(!szenenPause&&szenenZeit>halt,"Weiter nach der Pause");
   // Untertitel in allen Stufen, samt größter allgemeiner Schrift
   var alt=u.textSkala;
   for(int s=0;s<4;s++){untertitelStufe=s;Bildgang(.01f);Foto("Vorspann_Untertitel"+s,bQA,hQA);}
   untertitelAus=true;Bildgang(.01f);Foto("Vorspann_UntertitelAus",bQA,hQA);untertitelAus=false;untertitelStufe=1;yield return null;
   // Bewegungsarm: die Kamera steht, nur die letzte Einstellung endet in der Spielkamera
   bewegungAus=true;szenenNr=0;EinstellungBeginnen();Bildgang(.05f);var fest=cam.transform.position;
   for(int i=0;i<40;i++)Bildgang(.05f);Check(szenenNr==0&&(cam.transform.position-fest).magnitude<.001f,"Bewegungsarm: Kamera steht");bewegungAus=false;
   // Abbruch in jeder Einstellung und Verlassen mitten in der Szene
   int zahl=szene.bilder.Count;SzeneEnde();
   for(int n=0;n<zahl;n+=2){SzeneBeginnen(Vorspann());szenenNr=n;EinstellungBeginnen();for(int i=0;i<4;i++)Bildgang(.05f);Prueftaste(KeyCode.Escape);Prueftaste(KeyCode.Return);
     Check(szene==null&&Frei&&Kopf(vorher,Stand(),"Ende")&&statisten.Count==0,"Abbruch in Einstellung "+n);yield return null;}
   // Alle Verbindungen aus Volk, Herkunft und Klasse haben einen vollständigen Ablauf vom Anfang bis zum Ruf
   Check(Vorspanndaten.Luecke()==null,"Vorspanndaten vollständig · "+Vorspanndaten.Luecke());
   var stimmen=new HashSet<string>();
   foreach(var kl in Erstellwahl.Klassen)for(int a=0;a<Erstellwahl.Voelker.Length;a++)for(int h=0;h<Herkunft.Anzahl;h++){int k=kl.stil;f.s.art=a;f.s.herkunft=h;f.s.stil=k;var sz=Vorspann();Erzaehlung.Pruefen(sz,stimmen);var namen=sz.bilder.ConvertAll(e=>e.name);
     Check(VorspannVorhanden&&namen.Contains("erwachen")&&namen.Contains("ruf")&&sz.bilder.Exists(e=>e.teil=="Rückblick")&&sz.bilder.Exists(e=>e.teil=="Auftritt")&&sz.bilder[sz.bilder.Count-1].zurReise&&sz.Laenge<=95,$"Vorspann {a}{h}{k}");}
   // Klassengeschichten: eigener Auftritt nur für die Klasse, die ihn hat; wer dieselbe Grundform führt, behält den alten
   Check(Klassengeschichten.Luecke()==null,"Klassengeschichten vollständig · "+Klassengeschichten.Luecke());string rolle=f.s.ausruestungsRolle;
   foreach(var a in Klassentafel.Alle){if(!a.Fertig)continue;f.s.ausruestungsRolle=a.Kennung;f.s.stil=a.Stil;f.s.art=1;f.s.herkunft=2;var sz=Vorspann();Erzaehlung.Pruefen(sz,stimmen);
     bool eigen=Klassengeschichten.Auftritt.TryGetValue(a.Nr,out var soll);if(!eigen)soll=Vorspanndaten.Auftritt[a.Stil];
     Check(sz.bilder.Exists(e=>e.name==soll[0].name)&&sz.bilder.FindAll(e=>e.teil=="Auftritt").Count==soll.Length&&sz.Laenge<=95,$"Auftritt für {a.Name}{(eigen?", eigener":"")} · {sz.Laenge:F1} s");}
   // Der Lehrer: erst die Einweisung, bei der nächsten Frage die Flutnacht, danach wieder die Einweisung; nachts nicht
   foreach(int nr in Klassengeschichten.Auftritt.Keys)foreach(int schritt in new[]{0,4,7}){
     var q=KpNeu(nr).f;KpHeim(q);q.AktiveLehre.schritt=schritt;var orte=q.AusbilderOrt(nr,out var hin);q.p.ort=orte+hin*1.2f;bool nachts=false;
     string Frage(){q.ausgabe.Clear();q.k.zeit+=1;q.AusbilderTat();var x=q.ausgabe.Find(z=>z.text!=null);return x.text??"";}
     q.AusbilderStand(nr,out nachts,out _,out _,out _);string s1=Frage(),s2=Frage(),s3=Frage(),satz=Klassengeschichten.Lehrersatz(nr,schritt);
     Check(!nachts&&!s1.Contains(satz)&&s2.Contains(satz)&&!s3.Contains(satz),$"Lehrer {Klassentafel.Alle[nr].Ausbilder.Name} erzählt in Schritt {schritt} von der Flutnacht · {s2}");}
   f.s.ausruestungsRolle=rolle;
   foreach(var m in stimmen)Log("ERZAEHLERIN | "+m);Check(stimmen.Count==0,"Erzählerin vollständig, Mängel "+stimmen.Count);
   f.s.art=1;f.s.herkunft=2;f.s.stil=2;
   SzeneBeginnen(Vorspann());for(int i=0;i<6;i++)Bildgang(.05f);ZumTitel();Bildgang();Check(ort==Ort.Titel&&szene==null&&fenster!="szene","Verlassen mitten in der Szene");
   Log("Vorspann OK Bedienung");Application.Quit(0);
 }
 // Rechenzeit je Einstellung bei 60 Bildern je Sekunde Spielzeit, dazu eine Vergleichszahl aus der freien Reise.
 IEnumerator Szenentempo(){
   Bereit();var f=new Fahrt(0,0,2,6088227);f.s.stil=2;f.s.art=0;f.s.herkunft=0;Einschiffen(f);yield return null;
   var uhr=new System.Diagnostics.Stopwatch();
   for(int i=0;i<20;i++)Bildgang(1/60f);uhr.Restart();for(int i=0;i<40;i++)Bildgang(1/60f);Log($"Tempo Reise · {uhr.ElapsedMilliseconds/40f:F1} ms");
   uhr.Restart();SzeneBeginnen(Vorspann());Log($"Tempo Anfang der Szene · {uhr.ElapsedMilliseconds} ms");
   for(int i=0;i<szene.bilder.Count;i++){
     szenenNr=i;uhr.Restart();EinstellungBeginnen();long start=uhr.ElapsedMilliseconds;szenenZeit=1;for(int j=0;j<6;j++)Bildgang(1/60f);
     szenenMessung.Reset();uhr.Restart();for(int j=0;j<40;j++)Bildgang(1/60f);
     Log($"Tempo {Szenenbild.name} · Beginn {start} ms · Bild {uhr.ElapsedMilliseconds/40f:F1} ms · davon Statisten {szenenMessung.ElapsedMilliseconds/40f:F1} ms");yield return null;
   }
   Log("Szenentempo OK");Application.Quit(0);
 }
 // Figur für Bilder und Film. Vorgabe ist das Muster Zwerg, Glockenhirten, Schwert und Schild; --art, --herkunft, --stil, --mann 3..5 ändern sie.
 static int Szenenzahl(string n,int v)=>int.Parse(Arg(n,v.ToString()));
 Fahrt Szenenfigur()=>Szenenfigur(Szenenzahl("--mann",Szenenzahl("--frau",0)),Szenenzahl("--art",1),Szenenzahl("--herkunft",2),Szenenzahl("--stil",2));
 Fahrt Szenenfigur(int profil,int art,int herkunft,int stil){
   var f=new Fahrt(profil>=3?1:profil,0,2,6088227);f.s.figurenId=Reisegesicht.Id(profil);f.s.stil=stil;f.s.art=art;f.s.herkunft=herkunft;if(stil>=10)f.RolleWaehlen(Klassentafel.Alle[stil-10].Kennung); // ab 10: neue Klasse, Nummer in Klassentafel + 10
   f.s.gestalt=new Eigenfigur{version=Eigenfigur.Version,volk=art,name="Brynja"};if(profil>=3){f.s.gestalt.name="Torvald";f.s.gestalt.bart=art==1?3:0;}return f;
 }
 // Einzelbilder für ein Video, 15 je Sekunde. --teil 1 bis vor Einstellung 6, --teil 2 ab dort.
 IEnumerator Szenenfilm(){
   Bereit();var f=Szenenfigur();Einschiffen(f);yield return null;
   const int Naht=6;bool hinten=Arg("--teil","1")=="2";SzeneBeginnen(Vorspann());
   if(hinten){szenenNr=Naht-1;EinstellungBeginnen();szenenZeit=Szenenbild.dauer-.01f;szenenUhr=20;}
   for(int i=0;szene!=null&&(hinten||szenenNr<Naht);i++){Bildgang(1/15f);if(szene==null||!hinten&&szenenNr>=Naht)break;Foto($"film-{(hinten?5000:0)+i:0000}",bQA,hQA);if(i%6==5)yield return null;}
   Log("Szenenfilm OK");Application.Quit(0);
 }
 // Bildfolge: je Einstellung drei Bilder (Anfang, Mitte, Ende) in schnellen Schritten. --nur name,name begrenzt, --mann 3 bis 5 nimmt eine männliche Figur.
 // --reihe profil/volk/herkunft/klasse,... geht mehrere Figuren in einem Spielstart durch, je Figur nur Rückblick, Auftritt und Ruf.
 IEnumerator Szenenbilder(){
   Bereit();string liste=Arg("--reihe");
   if(liste!=null){
     foreach(string wer in liste.Split(',')){
       int[] z=Array.ConvertAll(wer.Split('/'),int.Parse);ZumTitel();yield return null;Einschiffen(Szenenfigur(z[0],z[1],z[2],z[3]));yield return null;
       var s=new Szene{id="vorspann",name="Vorspann"};SzenenErinnerung(s);SzeneBeginnen(s);Check(szene!=null,"Szene für "+wer);yield return Bilderfolge(wer.Replace("/","")+"-");SzeneEnde();
     }
     Log("Szenenbilder OK");Application.Quit(0);yield break;
   }
   var f=Szenenfigur();Einschiffen(f);yield return null;
   Log("Vorspann vorhanden "+VorspannVorhanden);
   szenenDanach=null;SzeneBeginnen(Vorspann());Log($"Szene {szene.name} {szene.Laenge:F1} s · {szene.bilder.Count} Einstellungen");
   yield return Bilderfolge("");Log("Szenenbilder OK");Application.Quit(0);
 }
 IEnumerator Bilderfolge(string vorn){
   string nur=Arg("--nur");
   for(int i=0;i<szene.bilder.Count;i++){
     var e=szene.bilder[i];if(nur!=null&&Array.IndexOf(nur.Split(','),e.name)<0)continue;
     szenenNr=i;blendeRest=0;EinstellungBeginnen();yield return null;
     foreach(float t in new[]{.16f,.5f,.86f}){
       // Vorspulen mit groben Schritten, die letzten Bilder fein, damit Stoff und Haltung stimmen
       float soll=e.dauer*t;while(szenenZeit<soll-.02f){float dt=szenenZeit<soll-.4f?.19f:.035f;szenenZeit+=dt;szenenUhr+=dt;SzenenAufbau(dt,false);}
       yield return null;u.Anfang(bQA,hQA,true);SzenenHud();Foto($"{vorn}{i+1:00}-{e.name}-{(int)(t*100)}",bQA,hQA);if(!e.ohneFigur){var r=held.rig;Log($"Lider {e.name} {t:F2} | {r.name} {szenenZeit:F2}s | zu {r.formen[0]:F2}/{r.formen[6]:F2} Wange {r.formen[2]:F2}/{r.formen[11]:F2} Mund {r.formen[1]:F2} Blick {r.werte[3]:F4}/{r.werte[4]:F4} Nick {r.oberkoerperNick:F1}");}
     }
   }
 }
 // Hilfe beim Einrichten von Szenen: --szenenorte legt je Ort vier Blickrichtungen, --szenenposen die Körperhaltungen als Bilder ab.
 IEnumerator Szenenorte(){
   Bereit();var f=new Fahrt(0,0,2,6088227);f.s.stil=2;Einschiffen(f);versteckt=true;yield return null;f.k.gegner.Clear();
   var g=f.g;var orte=new System.Collections.Generic.List<(string,Vector2)>();
   string nur=Arg("--orte");
   foreach(int i in new[]{2,7,8})orte.Add(("schrein"+i,g.shrines[i].P));
   foreach(int i in new[]{4,6,8,10,12,16,21,22,28,29,31})orte.Add(("zone"+i,g.zones[i].P));
   if(welt.satz.fires.Length>2)for(int i=0;i<Min(8,welt.satz.fires.Length);i++){var w=welt.satz.fires[i];Log($"Feuer {i} · {w.Ort} · Größe {w.size:F2}");}
   orte.Add(("schale",new Vector2(welt.satz.fires[2].Ort.x,-welt.satz.fires[2].Ort.z)));
   if(Arg("--punkte")!=null)foreach(var x in Arg("--punkte").Split(';')){var z=x.Split(',');orte.Add(("punkt"+x.Replace(',','_'),new Vector2(float.Parse(z[0]),float.Parse(z[1]))));}
   foreach(var o in orte){
     if(Arg("--punkte")!=null&&!o.Item1.StartsWith("punkt"))continue;
     if(nur!=null&&Array.IndexOf(nur.Split(','),o.Item1)<0)continue;
     f.p.ort=g.Nahe(o.Item2+new Vector2(.8f,.8f),.35f,true,o.Item2);f.k.zeit=695;wetterModus=1;Log($"Ort {o.Item1} {o.Item2} Höhe {g.Hoehe(o.Item2):F2}");
     StartKamera();VorDemSchritt();InsBild(.27f,true);for(int i=0;i<12;i++){f.k.zeit+=1/30f;VorDemSchritt();InsBild(1/30f);Effekte(1/30f);yield return null;}
     for(int a=0;a<4;a++){
       var q=o.Item2+Fahrt.Richtung(a*PI/2)*11;cam.transform.position=new Vector3(q.x,Max(g.Hoehe(q)+2.2f,g.Hoehe(o.Item2)+2.6f),-q.y);cam.transform.LookAt(g.Szene(o.Item2,1.8f));cam.fieldOfView=50;
       u.Anfang(960,600,true);Foto(o.Item1+"-"+a,960,600);
     }
   }
   Log("Szenenorte OK");Application.Quit(0);
 }
 IEnumerator Szenenposen(){
   Bereit();var f=new Fahrt(0,0,2,6088227);f.s.stil=2;f.s.art=0;f.s.herkunft=0;Einschiffen(f);versteckt=true;yield return null;f.k.gegner.Clear();f.k.zeit=630;wetterModus=1;
   f.p.ort=f.g.Nahe(new Vector2(3,60),.35f,true,new Vector2(3,60));StartKamera();VorDemSchritt();InsBild(.27f,true);
   foreach(var c in Array.ConvertAll(Arg("--haltungen","ruhe:5,klinge:12,arm:3,huft:3,studie:5,richten:3,hand:6").Split(','),x=>(x.Split(':')[0],int.Parse(x.Split(':')[1]))))for(int i=0;i<c.Item2;i++){
     var clip=held.rig.Clip(c.Item1);float t=clip.duration*(i+.3f)/c.Item2;held.rig.laufAnteil=0;held.stil=2;
     for(int n=0;n<8;n++)held.Pose(c.Item1,t,.06f,false,.05f,.1f);
     var m=held.ort.position+Vector3.up*1f;cam.transform.position=m+held.ort.forward*3.4f+held.ort.right*1.4f+Vector3.up*.3f;cam.transform.LookAt(m);cam.fieldOfView=42;licht.Tick(f.k.zeit,m);
     u.Anfang(480,600,true);Foto($"{c.Item1}-{t:F2}",480,600);yield return null;
   }
   Log("Szenenposen OK");Application.Quit(0);
 }
}
}
