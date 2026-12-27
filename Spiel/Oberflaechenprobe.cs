using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Öffnet jedes Fenster und jede Anzeige, macht ein Bild und prüft Überlappung, Anschnitt, Ränder und Schriftgröße (Menues/Druckpruefung.cs).
// --oberflaechenprobe [--fassung 1280x720] [--schrift 1.5] [--nur sack,karte] [--ohnebild]
public partial class Ablauf {
 IEnumerator Oberflaechenprobe(){
   var mass=Arg("--fassung","1920x1080").Split('x');bQA=int.Parse(mass[0]);hQA=int.Parse(mass[1]);
   float schrift=float.Parse(Arg("--schrift","1"),System.Globalization.CultureInfo.InvariantCulture);
   var nur=Arg("--nur","");var liste=nur==""?null:new HashSet<string>(nur.Split(','));
   int seiten=0,fehlerSeiten=0,fehlerGesamt=0;string teil=Arg("--teil","");
   Bereit();ton.stumm=true;textGroesse=schrift;LesbarkeitAnwenden();u.merken=true;
   // Gegenstandsbilder: mit --testbilder steht für jede Kennung ein Testbild bereit; dann darf kein Fenster mehr aus den alten Atlanten zeichnen.
   var kennungen=Gegenstandskennungen();int eigene=0;foreach(var k in kennungen)if(u.Bild("Gegenstaende/"+k))eigene++;
   Log("Gegenstandsbilder: "+eigene+" von "+kennungen.Count+" eigen");Texture2D testbild=null;
   if(Flag("--testbilder")){
     testbild=new Texture2D(32,32,TextureFormat.RGBA32,false);
     for(int i=0;i<1024;i++){int px=i%32-16,py=i/32-16;testbild.SetPixel(i%32,i/32,px*px+py*py<220?((px>0)==(py>0)?Color.magenta:Color.cyan):Color.clear);}
     testbild.Apply();foreach(var k in kennungen)u.BildVorgeben("Gegenstaende/"+k,testbild);
   }
   IEnumerator Seite(string name,Action setze,Action danach=null){
     if(liste!=null&&!liste.Contains(name))yield break;
     // Jede Ansicht für sich: ein Absturz in einer Seite soll die übrigen nicht verdecken.
     string bruch=null;try{setze?.Invoke();if(Flag("--mitmeldung")&&fenster!="")Melde("Gefahr auf der Handelsroute · Begleite den Händler",9);Bildgang(.016f);Bildgang(.016f);}catch(Exception e){bruch=e.GetType().Name+" "+e.Message;}
     yield return null;
     if(bruch==null)try{Bildgang(.016f);}catch(Exception e){bruch=e.GetType().Name+" "+e.Message;}
     seiten++;
     if(bruch!=null){fehlerSeiten++;fehlerGesamt++;Log("ABWEICHUNG | OBERFLAECHE | "+name+" | "+bruch);}
     else{
       var f=u.Pruefe();if(FokusErlaubt)f.AddRange(u.FokusLuecken(EigeneListe));var eins=new HashSet<string>(f);
       if(testbild){
         int alt=u.BildAnzahl(u.Bild("loot"))+u.BildAnzahl(u.Bild("sets"));Log("BILDER | "+name+" | über die Bildstelle "+u.BildAnzahl(testbild)+" | alter Atlas "+alt);
         if(alt>0)eins.Add("ALTER ATLAS "+alt+" mal an der Bildstelle vorbei");
       }
       if(eins.Count>0){fehlerSeiten++;fehlerGesamt+=eins.Count;}
       Log((eins.Count==0?"ok":"ABWEICHUNG")+" | OBERFLAECHE | "+name+" | "+eins.Count);
       int n=0;foreach(var z in eins)if(n++<14)Log("   "+name+" · "+z);
       if(!Flag("--ohnebild"))Foto(name,bQA,hQA);
     }
     try{danach?.Invoke();}catch(Exception e){Log("Nachlauf "+name+" "+e.Message);}
     yield return null;
   }
   // Erst alles schließen, dann das Fenster wirklich über Fenster() öffnen.
   void Zu(){hilfe=false;lesbarkeitSeite=belSeite=bildSeite=kameraSeite=false;belFange=belMit=-1;klassenAnsicht=talentAnsicht=ausbildungAnsicht=rollenMenue=taschenVerwaltung=HebenOffen=JagdbankOffen=false;auftragsAnsicht=dienstAnsicht=rufBlatt=false;if(fenster!="")Fenster("");meldungBis=0;}
   void Auf(string name){Zu();Fenster(name);}
   if(teil==""||teil=="titel"){
     ZumTitel();
     yield return Seite("titel",null);
     yield return Seite("titel_optionen",()=>titelUntermenu=1);
     yield return Seite("titel_bild",()=>{titelUntermenu=1;Bildliste();},()=>bildSeite=false);
     yield return Seite("titel_kamera",()=>{titelUntermenu=1;KameraOeffnen();},()=>kameraSeite=false);
     yield return Seite("titel_tasten",()=>{titelUntermenu=1;TastenOeffnen();},()=>belSeite=false);
     yield return Seite("titel_tasten_pad",()=>{titelUntermenu=1;TastenOeffnen();belPad=true;},()=>belSeite=false);
     yield return Seite("titel_lesbarkeit",()=>{titelUntermenu=1;LesbarkeitOeffnen();},()=>lesbarkeitSeite=false);
     yield return Seite("titel_beenden",()=>titelUntermenu=2,()=>titelUntermenu=0);
   }
   if(teil==""||teil=="titel"){
     // Titel der Spieler: ohne Stand „Neues Spiel“ zuerst, mit Stand „Weiterspielen“; Demo, Kampfprobe und Atelier nirgends.
     void Fest(bool gut,string was){Log((gut?"ok":"ABWEICHUNG")+" | SPIELERTITEL | "+was);if(!gut){fehlerSeiten++;fehlerGesamt++;}}
     titelSchau=true;ZumTitel();startNr=0;
     yield return Seite("spielertitel_neu",null);Fest(startNr==1&&!u.Steht("Weiterspielen")&&u.Steht("Neues Spiel")&&u.Steht("Gemeinsame Welt")&&u.Steht("Noch nicht geöffnet"),"ohne Stand");
     Fest(!u.Steht("Demo")&&!u.Steht("Kampfprobe")&&!u.Steht("atelier")&&!u.Steht("Atelier"),"keine Prüfpunkte im Titel");
     Taufe(false,true);Bildgang();Waehle(0);Eintritt(false);Bildgang();Fenster("");string wo=reiseNamen[fahrt.g.id];Speichern();ZumTitel();startNr=0;
     yield return Seite("spielertitel_weiter",null);Fest(startNr==0&&u.Steht("Weiterspielen")&&u.Steht("Stufe 1")&&u.Steht(wo)&&u.Steht("Meine Figuren"),"mit Stand, Ort „"+wo+"“");
     Fest(ProbeKlick("Meine Figuren"),"Klick auf „Meine Figuren“");for(int i=0;i<4;i++)Bildgang();yield return Seite("spielertitel_figuren",null);Fest(u.Steht("Frühere Figuren"),"frühere Stände bleiben erreichbar");
     ZumTitel();startNr=0;Bildgang();Prueftaste(KeyCode.Return);for(int i=0;i<4;i++)Bildgang();Fest(ort==Ort.Reise&&fahrt!=null&&bruchDemo&&reiseNamen[fahrt.g.id]==wo,"Eingabetaste setzt die Reise fort, "+ort);
     titelSchau=false;ZumTitel();startNr=0;if(Test)foreach(string q in new[]{"",".bak"})System.IO.File.Delete(Spielstand.Pfad(0,true)+q); // der Prüfstand; sonst fragt der nächste Reisebeginn nach
   }
   if(teil=="erstellung"){
     // Dateien und Ablauf gehören der Session charakter (Menues/Erstellung.cs); hier werden nur ihre Ansichten geprüft.
     er=new Erstellentwurf();er.g.name="Mirane";ErSichern();ErBeginne();yield return ErWarte();if(szene!=null){Prueftaste(KeyCode.Escape);Prueftaste(KeyCode.Return);yield return ErWarte();}
     for(int n=0;n<ErSchritte;n++){
       int tabs=n==3?4:n==4?6:1;er.weit=Max(er.weit,n);erKlar=-1;if(n>0){EKlick("schritt"+n);yield return ErRuhig(20);}
       for(int t=0;t<tabs;t++){if(tabs>1){EKlick((n==3?"ktab":"gtab")+t);yield return ErRuhig(4);}yield return Seite("erstellung_"+n+"_"+erNamen[n]+(tabs>1?"_"+t:""),null);}
     }
     Log("Oberfläche "+bQA+"x"+hQA+" Schrift "+schrift+" Teil "+teil+": "+seiten+" Ansichten, "+fehlerSeiten+" mit Mängeln, "+fehlerGesamt+" Mängel");Application.Quit(fehlerGesamt>0?1:0);yield break;
   }
   Taufe(false,true);Bildgang();Waehle(0);Eintritt(false);Bildgang();
   if(ort!=Ort.Reise){Log("ABWEICHUNG | OBERFLAECHE | Reise beginnt nicht");Application.Quit(4);yield break;}
   var r=fahrt;var s=r.s;
   void Ruhe(){r.k.gefahr=0;foreach(var m in r.k.gegner){m.alarm=0;m.reiz=false;}}
   for(int i=0;i<40;i++){Bildgang(.022f);Ruhe();}
   if(teil==""||teil=="spiel"){
     nachLage=true;yield return Seite("lage_anfang",()=>{for(int i=0;i<200&&(HudAngebotWartet||i<130);i++){Ruhe();Bildgang(.05f);}});
     {bool gut=HudEinweisung&&!HudAngebotWartet&&hudSicht[(int)Hudteil.Aufgabe]<.05f&&hudSicht[(int)Hudteil.Status]<.05f&&hudSicht[(int)Hudteil.Leiste]<.05f&&!zeiger;Log((gut?"ok":"ABWEICHUNG")+" | LAGE | am Anfang steht nur das Angebot der Einweisung da"+" · Leben "+r.p.hp+"/"+r.fx.hp+" Fokus "+r.p.fokus+"/"+r.fx.fokus+" Gefahr "+r.k.gefahr+" Trank "+r.p.trankzeit+" Kampf "+HudKampf+" Schulter "+Schulter+" Leiste "+hudSicht[(int)Hudteil.Leiste]+" Schild "+r.p.schild+" Kraft "+r.s.staerkung+" Pausen "+string.Join(" ",r.p.cd));if(!gut){fehlerSeiten++;fehlerGesamt++;}}nachLage=false;
     yield return Seite("hud_angebot",null);
     Prueftaste(KeyCode.Return);yield return Seite("hud_einweisung",null);
     s.einweisung=Einweisung.Entschieden|Einweisung.Alle;r.Einweisung.Ablehnen(r);Bildgang();
     yield return Seite("hud",null);
     yield return Seite("hud_rede",()=>r.Sage("Forschungsauftrag des Wildhüters: Beobachte Kolkraben, Feldhasen und Bergfalter aus angemessenem Abstand."));
     yield return Seite("hud_meldung",()=>{Melde("Ein Rubintrank kehrt zurück.",9);Ereignis("Stufe 7","K   Runenpunkt verteilen   ·   I   Talentpunkt frei",0xffd989,9);},()=>{meldungBis=0;neuBis=0;});
     r.WirtschaftAktivieren();
     void Hin(Vector2 p){r.Stopp();r.p.ort=r.g.Nahe(p,.44f,r.Offen,p);r.k.heimkehr=0;Ruhe();for(int i=0;i<6;i++){Bildgang(.022f);Ruhe();}}
     yield return Seite("hud_gruppe",()=>{r.RolleBestaetigen();});
     yield return Seite("hud_gruppe_leer",()=>r.s.gruppe.Clear());
     yield return Seite("hud_markt",()=>Hin(r.MarktPosition(0)));
     if(r.Wirtschaft!=null){
       string[] n={"hud_feld","hud_muehle","hud_backplatz"};
       for(int i=0;i<3;i++){int j=i;yield return Seite(n[i],()=>Hin(r.Wirtschaft.Platz(j)));}
       yield return Seite("hud_feldkraft",()=>Hin(r.Wirtschaft.NpcOrt));
       yield return Seite("profile_feldkraft",()=>{Auf("sack");rollenMenue=true;},()=>Zu());
     }
     yield return Seite("hud_kraeuter",()=>Hin(Wasserreise.Becken+new Vector2(9,0)));
     yield return Seite("hud_beute",()=>{Hin(r.g.zones[0].P);for(int i=0;i<9;i++)r.Fall(r.p.ort+new Vector2(i%3-1,i/3+1)*1.1f,i%5,i%5,i%4);});
     yield return Seite("hud_kampf",()=>{var b=r.g.bosses[0];Hin(r.g.zones[b.zone].P);foreach(var m in r.k.gegner)if(m.Boss==0){r.p.ort=r.g.Nahe(m.ort+new Vector2(4,3),.44f,r.Offen,m.ort);m.alarm=9;r.k.gefahr=5;m.hp=m.max*.6f;}});
     for(int i=1;i<3;i++){int j=i;yield return Seite("hud_farbhilfe"+i,()=>{Druck.farbhilfe=j;r.p.hp=r.fx.hp*.3f;},()=>{Druck.farbhilfe=0;r.p.hp=r.fx.hp;});}
     foreach(var z in Zielwarnseiten(Seite,(gut,was)=>{Log((gut?"ok":"ABWEICHUNG")+" | ZIELWARNUNG | "+was);if(!gut){fehlerSeiten++;fehlerGesamt++;}}))yield return z;
     // Anzeige nach Lage (O68): unterwegs fast nichts, im Kampf nur Kampf, am Anfang nur ein Hinweis zugleich
     void Fest(bool gut,string was){string z="";for(int i=0;i<Hudteile;i++)z+=" "+(Hudteil)i+" "+hudSicht[i].ToString("0.0");Log((gut?"ok":"ABWEICHUNG")+" | LAGE | "+was+" ·"+z);if(!gut){fehlerSeiten++;fehlerGesamt++;}}
     bool An(Hudteil t)=>hudSicht[(int)t]>.9f;bool Weg(Hudteil t)=>hudSicht[(int)t]<.05f;
     void Warten(float sek,bool ruhig=true){for(float t=0;t<sek;t+=.05f){if(ruhig)Ruhe();Bildgang(.05f);}if(ruhig)Ruhe();}
     Ruhe();r.p.hp=r.fx.hp;r.p.fokus=r.fx.fokus;hudBis[0]=0;nachLage=true;hudVorher=false;
     Vector2 frei=r.g.zones[0].P;foreach(var zone in r.g.zones)if((zone.P-r.g.altar.P).sqrMagnitude>(frei-r.g.altar.P).sqrMagnitude)frei=zone.P;
     yield return Seite("lage_banner",()=>{Hin(frei);Warten(.5f);Melde("+12 Splitter",3);Ereignis("Stufe 7",TN(Bel.Runen)+"   Runenpunkt verteilen",0xffd989,2);Warten(1);});Fest(Weg(Hudteil.Aufgabe)&&Weg(Hudteil.Status)&&Weg(Hudteil.Kopf)&&!u.Steht("Splitter"),"ein Banner steht allein");
     Warten(1.5f);Fest(neuBis<=r.k.zeit&&meldungBis>uiZeit+1&&u.Steht("+12 Splitter"),"die wartende Meldung kommt danach in voller Länge");
     neuBis=meldungBis=0;hudVorher=false;yield return Seite("lage_ankunft",()=>{Hin(frei);Warten(1);});Fest(An(Hudteil.Aufgabe)&&An(Hudteil.Ortskarte),"neuer Ort zeigt Aufgabe und Karte kurz");
     yield return Seite("lage_wandern",()=>Warten(15));Fest(Weg(Hudteil.Aufgabe)&&Weg(Hudteil.Leiste)&&Weg(Hudteil.Ortskarte)&&Weg(Hudteil.Kopf)&&Weg(Hudteil.Status)&&Weg(Hudteil.Karte)&&!u.Steht("Beerenstelle")&&uiZeit>=meldungBis,"unterwegs fast nichts");
     {var strasse=r.g.roads[0];foreach(var q in r.g.roads)if((r.g.zones[q.from].P-r.g.zones[q.to].P).sqrMagnitude>(r.g.zones[strasse.from].P-r.g.zones[strasse.to].P).sqrMagnitude)strasse=q;
      yield return Seite("lage_weg",()=>{Hin(Vector2.Lerp(r.g.zones[strasse.from].P,r.g.zones[strasse.to].P,.5f));Warten(20);});Fest(Weg(Hudteil.Aufgabe)&&Weg(Hudteil.Karte)&&Weg(Hudteil.Leiste),"auf dem Weg fast nichts");
      yield return Seite("lage_karte_immer",()=>{karteImmer=true;Warten(1);},()=>karteImmer=false);Fest(An(Hudteil.Karte)&&Weg(Hudteil.Ortskarte),"auf Wunsch bleibt die runde Karte");Warten(1);}
     yield return Seite("lage_verletzt",()=>{r.p.hp=r.fx.hp*.6f;Warten(.5f);r.p.hp=r.fx.hp*.6f;});Fest(An(Hudteil.Leiste),"verletzt: Leben und Künste sichtbar");
     yield return Seite("lage_kampf",()=>{r.k.gefahr=5;for(int i=0;i<20;i++){r.k.gefahr=5;Bildgang(.05f);}r.k.gefahr=5;});Fest(An(Hudteil.Leiste)&&Weg(Hudteil.Aufgabe)&&Weg(Hudteil.Ortskarte)&&Weg(Hudteil.Status)&&Weg(Hudteil.Kopf),"im Kampf nur Kampf");
     yield return Seite("lage_nachkampf",()=>{r.p.hp=r.fx.hp;r.p.fokus=r.fx.fokus;Warten(3.5f);});Fest(An(Hudteil.Aufgabe),"nach dem Kampf steht die Aufgabe wieder da");
     {Wache ziel=null;int nachbarn=-1;foreach(var m in r.k.gegner){if(m.Boss>=0||m.hp<=0)continue;int n=0;foreach(var q in r.k.gegner)if(q.Boss<0&&q.hp>0&&(q.ort-m.ort).sqrMagnitude<64)n++;if(n>nachbarn){nachbarn=n;ziel=m;}}
      if(ziel!=null)yield return Seite("lage_gefecht",()=>{r.k.beute.Clear();Hin(ziel.ort+new Vector2(3.5f,4.5f));var d=ziel.ort-r.p.ort;r.p.winkel=Fahrt.Winkel(d);spielWinkel=r.p.winkel+PI;Warten(10);
        void Lauern(){r.k.gefahr=5;foreach(var m in r.k.gegner)if((m.ort-ziel.ort).sqrMagnitude<144){m.alarm=9;m.hp=m.max*.7f;}r.p.hp=r.fx.hp*.8f;r.p.schmerz=0;}
        for(int i=0;i<14;i++){Lauern();Bildgang(.05f);}Lauern();markiert=ziel.id;zahlen.Clear();trefferZahl=true;
        for(int i=0;i<4;i++)zahlen.Add(new Anzeige{ort=r.g.Szene(ziel.ort,ziel.hoch),ton=0xffe3b0,text=""+(41+i*17),ende=r.k.zeit+.8f,kritisch=i==2});});
      {bool sauber=true;for(int i=0;i<zahlen.Count;i++)for(int j=i+1;j<zahlen.Count;j++)sauber&=!zahlen[i].feld.Overlaps(zahlen[j].feld);Fest(sauber&&zahlen.Count==4&&An(Hudteil.Leiste)&&Weg(Hudteil.Karte)&&Weg(Hudteil.Aufgabe),"Gefecht: vier Zahlen zugleich stehen nebeneinander, "+zahlen.Count);}zahlen.Clear();markiert=0;r.p.hp=r.fx.hp;r.p.fokus=r.fx.fokus;}
     // Vergleich am Boden: Glut eines Gegners (rechts), seine Ansage (Mitte), eigener Zauber (links). Niemand steht darin.
     yield return Seite("lage_glutboden",()=>{Ruhe();var vor=Fahrt.Richtung(r.p.winkel);var quer=new Vector2(vor.y,-vor.x);r.k.gefahr=5;
       r.k.reste.Add(new Zeichen{form="disc",art="pool",wer=-1,ort=r.p.ort+vor*3.2f+quer*2.6f,r=1.55f,zeit=1,dauer=9,takt=99});
       r.k.zeichen.Add(new Zeichen{form="disc",art="smash",wer=-1,ort=r.p.ort+vor*5.4f,r=1.4f,zeit=4.5f,dauer=9});
       r.k.warten.Add(new Ruf{art="meteor",ort=r.p.ort+vor*3.2f-quer*2.6f,nach=.8f,r=1.6f});Bildgang(.02f);});
     Fest(r.k.reste.Exists(q=>q.wer==-1)&&r.k.zeichen.Exists(q=>q.wer==-1),"Glutboden, Ansage und eigener Zauber liegen nebeneinander");r.k.reste.Clear();r.k.zeichen.Clear();r.k.warten.Clear();r.k.gefahr=0;
     yield return Seite("lage_markt",()=>{Hin(r.MarktPosition(0));Warten(1);});Fest(vorOrtZahl>1&&hudHandlungen.Count==vorOrtZahl,"am Markt eine Zeile statt "+vorOrtZahl+" Knöpfen");
     yield return Seite("lage_markt_auswahl",()=>{vorOrt=true;},()=>vorOrt=false);Fest(vorOrtZahl>1&&hudHandlungen.Count==0,"nach „Vor Ort“ stehen "+vorOrtZahl+" Knöpfe da");
     yield return Seite("lage_dorf",()=>{Hin(r.g.zones[0].P);Warten(16);});
     nachLage=false;Bildgang();
     Ruhe();Hin(r.g.altar.P);
   }
   s.level=12;s.splitter=640;r.Markt.muenzen=350;r.Werte(true);
   for(int i=0;i<44;i++)r.Fall(r.p.ort,i%5,i%5,i%4);
   Zu();r.k.gefahr=0;r.p.ort=r.g.Nahe(r.g.altar.P,.44f,r.Offen,r.g.altar.P);
   if(teil==""||teil=="taschen"){
     yield return Seite("sack_leer",()=>{var alt=new List<Lose>(r.k.beute);r.k.beute.Clear();Auf("sack");r.k.beute.AddRange(alt);});
     r.Bergen();
     yield return Seite("sack",()=>{Auf("sack");ausgewaehlt=s.besitz[s.besitz.Count-5].id;});
     yield return Seite("sack_zerlegen",()=>{verarbeiten=ausgewaehlt;},()=>verarbeiten=-1);
     yield return Seite("sack_zerlegen_selten",()=>{ausgewaehlt=verarbeiten=s.besitz.Find(q=>q.rank==4&&s.aktiv[q.slot]!=q.id).id;},()=>verarbeiten=-1);
     yield return Seite("schmiede",()=>Auf("schmiede"));
     yield return Seite("nachschmieden",()=>{Auf("schmiede");HebenOffen=true;});
     // Volle Ausrüstung auf Höchststufe: Flutstahl nötig, ein Stück aus der Tasche, höchste Stufe erreicht
     {int lv=s.level,hs=s.schmiedestaub,hf=s.flutstahl;var an=(int[])s.aktiv.Clone();var neu=new List<Fund>();
       for(int i=0;i<6;i++){var o=new Fund{id=990001+i,slot=i,rank=Min(4,i),set=i%4,level=20,sig=i==5?1:-1,name=i==5?"Kronensplitter der Tiefe":w0(i),gehoben=i==0?3:i==1?6:0,up=i%4};s.besitz.Add(o);neu.Add(o);s.aktiv[i]=o.id;}
       string w0(int i)=>new[]{"Nachtseide","Schmiedegold","Donnerschritt","Saphirstern","Ring der Finsternis"}[i];
       s.level=20;s.schmiedestaub=140;s.flutstahl=2;for(int i=0;i<6;i++)s.teilHoechst[i]=20;
       yield return Seite("nachschmieden_voll",()=>{Auf("schmiede");hebePlatz=990003;HebenOffen=true;});
       yield return Seite("nachschmieden_fehlt",()=>{hebePlatz=990001;});
       yield return Seite("nachschmieden_hoechst",()=>{hebePlatz=990002;});
       foreach(var o in neu)s.besitz.Remove(o);an.CopyTo(s.aktiv,0);s.level=lv;s.schmiedestaub=hs;s.flutstahl=hf;for(int i=0;i<6;i++)s.teilHoechst[i]=0;s.SpiraleBereinigen();hebePlatz=0;}
     yield return Seite("netz_beute",()=>{Auf("netz");NetzBeuteBeispiel(true);},()=>NetzBeuteBeispiel(false));
     yield return Seite("jagdbank",()=>{Auf("schmiede");JagdbankOffen=true;});
     for(int i=0;i<4;i++){int j=i;yield return Seite("taschen_"+i,()=>{Auf("sack");taschenVerwaltung=true;lagerReiter=j;});}
     yield return Seite("lager_voll",()=>{for(int i=0;i<8;i++){var a=s.besitz.Find(q=>s.aktiv[q.slot]!=q.id&&!q.fest);if(a!=null)r.Einlagern(a);}lagerReiter=1;});
     yield return Seite("profile",()=>{Auf("sack");rollenMenue=true;});
     yield return Seite("talente",()=>{Auf("sack");talentAnsicht=true;});
     yield return Seite("ausbildung",()=>{Auf("sack");ausbildungAnsicht=true;});
     // Jede offene Klasse einmal: Fenster, fremder Talentbaum, dann gespielt mit gewähltem Weg und halb gefüllter Klassenkraft.
     string klasseVorher=s.ausruestungsRolle;
     foreach(var k in Klassensicht.Liste()){
       var a=k;yield return Seite("klassen_"+a.Kennung,()=>{Auf("sack");KlassenOeffnen(a.Nr);});
       if(a.Kennung!=klasseVorher)yield return Seite("talente_fremd_"+a.Kennung,()=>{Auf("sack");TalenteOeffnen(a.Nr);});
       void Spiele(){Zu();s.ausruestungsRolle=a.Kennung;s.stil=a.Stil;var l=r.Lehre(a.Nr);l.schritt=Klassenlehre.Schritte;l.weise=Klassentafel.AnStelle(a.Nr,2);r.Werte(true);r.p.klassenkraft=3;}
       yield return Seite("eigen_"+a.Kennung,()=>{Spiele();Auf("sack");KlassenOeffnen();});
       yield return Seite("eigen_"+a.Kennung+"_ausbildung",()=>{Auf("sack");ausbildungAnsicht=true;wegSicht=0;});
       yield return Seite("eigen_"+a.Kennung+"_hud",()=>{Zu();r.p.klassenkraft=3;});
     }
     Zu();s.ausruestungsRolle=klasseVorher;s.stil=Ausruestungsprofile.Stil(klasseVorher)<0?s.stil:Ausruestungsprofile.Stil(klasseVorher);r.Werte(true);
     yield return Seite("gruppe",()=>{r.RolleBestaetigen();Auf("gruppe");});
     yield return Seite("gruppe_heiler",()=>{gruppenWahl=1;Auf("gruppe");});
     yield return Seite("gruppe_langtext",()=>{int lang=Array.FindIndex(Anwaerter.Alle,a=>a.Name=="Levke");r.Entlassen(r.s.gruppe[r.s.gruppe.Count-1].platz);r.Einladen(lang);gruppenWahl=3;Auf("gruppe");},()=>r.RolleBestaetigen());
     yield return Seite("gruppe_kampf",()=>{r.LetzterKampf=new Kampfbericht{dauer=73,ende="Gewonnen"};for(int i=0;i<Fahrt.Gruppenplaetze;i++){r.LetzterKampf.getan[i]=1240+i*317;r.LetzterKampf.geheilt[i]=i*88;r.LetzterKampf.erlitten[i]=420-i*60;}gruppenWahl=3;Auf("gruppe");},()=>r.LetzterKampf=null);
     yield return Seite("gruppe_hud_controller",()=>{Zu();pad.zuletzt=true;},()=>pad.zuletzt=false);
     yield return Seite("muehle",()=>Auf("muehle"));
     yield return Seite("runen",()=>Auf("runen"));
   }
   if(teil==""||teil=="welt"){
     yield return Seite("karte",()=>Auf("karte"));
     yield return Seite("karte_auftraege",()=>{Auf("karte");auftragsAnsicht=true;});
     yield return Seite("karte_ansehen",()=>{Auf("karte");auftragsAnsicht=rufBlatt=true;
       r.RufSichern();for(int i=0;i<6;i++)r.TatMelden("probe.bote"+i,i%2==0?Tatart.Hilfe:Tatart.Schaden,Tatabsicht.Absicht,0,1,"dorf.haushalt",i%2==0?"Boten versorgt":"Fenster eingeworfen",new List<string>{SchmiedPerson.Id},i%2*5);});
     yield return Seite("karte_dienste",()=>{Auf("karte");auftragsAnsicht=dienstAnsicht=true;});
     yield return Seite("siedlung_leer",()=>Auf("siedlung"));
     yield return Seite("siedlung",()=>{var p=r.g.zones[3].P;s.siedlungen??=new List<Siedlung>();s.siedlungen.Add(new Siedlung{id=1,gebiet=r.g.id,name="Probe",x=p.x,z=p.y,stufe=2,bauten=new List<Siedlungsbau>{new Siedlungsbau{id=1,art=2,x=p.x,z=p.y,lager=4}}});r.p.ort=p;Auf("siedlung");siedlungsBauArt=2;});
     s.siedlungen.Clear();
     for(int i=0;i<2;i++){int j=i;yield return Seite("markt"+i,()=>{r.p.ort=r.MarktPosition(j);Ruhe();r.k.gegner.RemoveAll(m=>(m.ort-r.p.ort).sqrMagnitude<900);r.k.gefahr=0;marktOrt=j;Auf("markt");marktMeldung="Kauf gesichert";});}
     // Dieselben Märkte mit laufender Dorfwirtschaft: Brot, Milch, Bauholz und Lebensmittelzeilen
     r.p.ort=r.MarktPosition(0);Ruhe();
     if(r.WirtschaftAktivieren())for(int i=0;i<2;i++){int j=i;yield return Seite("markt_waren"+i,()=>{Zu();r.p.ort=r.MarktPosition(j);Ruhe();r.k.gegner.RemoveAll(m=>(m.ort-r.p.ort).sqrMagnitude<900);r.k.gefahr=0;if(j==1&&!r.AgrarMarktEinrichten())Log("ABWEICHUNG | OBERFLAECHE | Lebensmittelmarkt nicht eingerichtet");marktOrt=j;Auf("markt");marktMeldung=null;});}
     else Log("ABWEICHUNG | OBERFLAECHE | Dorfwirtschaft startet nicht");
     if(r.Markt.routen.Count==0)r.Handelsstart(0,1,0,2);
     if(r.Markt.routen.Count==1)yield return Seite("reisender",()=>{Zu();var weg=r.Markt.routen[0];weg.Angehalten=false;r.p.ort=r.Handelsposition(weg);Ruhe();r.k.gefahr=0;Auf("reisender");});
     else Log("ABWEICHUNG | OBERFLAECHE | reisender | keine Handelsroute");
     yield return Seite("pause",()=>Auf("pause"));
     yield return Seite("optionen",()=>Auf("optionen"));
     yield return Seite("optionen_bild",()=>{Auf("optionen");Bildliste();});
     yield return Seite("optionen_kamera",()=>{Auf("optionen");KameraOeffnen();});
     yield return Seite("optionen_tasten",()=>{Auf("optionen");TastenOeffnen();});
     yield return Seite("optionen_tasten_konflikt",()=>{belFange=1;belMit=2;belNeu=KeyCode.K;});
     // Controllerseite: ohne Gerät, mit Gerät, Aufnahme, doppelte Taste, eigene Belegung
     yield return Seite("optionen_pad_ohne",()=>{Auf("optionen");TastenOeffnen();belPad=true;});
     void Geraet(bool an){pad.da=pad.zuletzt=an;if(!an){padFange=padMit=-1;padBelegung=(int[])padStandard.Clone();}}
     yield return Seite("optionen_pad",()=>{Geraet(true);Auf("optionen");TastenOeffnen();});
     yield return Seite("optionen_pad_fange",()=>PadStart((int)PB.Zauber2));
     yield return Seite("optionen_pad_konflikt",()=>{padMit=(int)PB.Tauchen;padNeu=padStandard[(int)PB.Tauchen];},()=>{padFange=padMit=-1;});
     yield return Seite("optionen_pad_eigen",()=>{padFange=(int)PB.Umschalt;padMit=(int)PB.Krafttrank;padNeu=Steuergeraet.Rechts;PadTausch();PadLeeren((int)PB.Siedlung);});
     yield return Seite("hilfe_pad_eigen",()=>{Zu();hilfe=true;});
     yield return Seite("hud_pad_eigen",()=>Zu(),()=>{Geraet(false);});
     yield return Seite("hilfe_pad",()=>{Geraet(true);Zu();hilfe=true;});
     yield return Seite("hud_pad",()=>Zu(),()=>{Geraet(false);});
     yield return Seite("optionen_lesbarkeit",()=>{Auf("optionen");LesbarkeitOeffnen();});
     yield return Seite("hilfe",()=>{Zu();hilfe=true;hilfeSeite=0;});
     yield return Seite("sieg",()=>Auf("sieg"));
     yield return Seite("flut",()=>Auf("flut"));
     yield return Seite("foto",()=>{Zu();FotoBeginn();},()=>FotoEnde());
     yield return Seite("tod",()=>{Zu();gestorben="Glutpanzer";r.p.hp=0;Fenster("tod");},()=>{Fortfahren();});
   }
   if(teil==""||teil=="kloster"){
     Zu();r.p.hp=r.fx.hp;r.Reise(0);Einschiffen(r);Bildgang();
     yield return Seite("kloster_hud",()=>Zu());
     yield return Seite("kloster_karte",()=>Auf("karte"));
     yield return Seite("kloster_buch",()=>Auf("buch"));
     yield return Seite("kloster_gast",()=>Auf("gast"));
     yield return Seite("kloster_amulett",()=>{for(int i=0;i<3;i++)fahrt.e.geloest[i]=true;Auf("gast");},()=>{for(int i=0;i<3;i++)fahrt.e.geloest[i]=false;});
     yield return Seite("kloster_wechsel",()=>Auf("wechsel"));
     yield return Seite("kloster_vorspann",()=>Auf("intro"));
     yield return Seite("kloster_ton",()=>Auf("ton"));
     yield return Seite("kloster_kompass",()=>Auf("kompass"));
     yield return Seite("kloster_geborgen",()=>{Auf("ton");fahrt.e.geloest[0]=true;},()=>fahrt.e.geloest[0]=false);
     yield return Seite("kloster_meer_ton",()=>{Zu();fahrt.Reise(1);Einschiffen(fahrt);Bildgang();Auf("ton");});
     yield return Seite("kloster_meer_kompass",()=>Auf("kompass"));
     yield return Seite("kloster_meer_karte",()=>Auf("karte"));
     yield return Seite("kloster_netz",()=>Auf("netz"));
     yield return Seite("kloster_atelier",()=>{Zu();ZumAtelier(1);});
   }
   if(teil=="kette"){
     // Dorfkette (O25): jeder Platz, Aufträge, Bestellung, laufende Arbeit, Baum, dazu die Auswahl vor Ort ohne Maus
     Zu();r.p.ort=r.MarktPosition(0);Ruhe();bool da=r.WirtschaftAktivieren();r.p.ort=r.g.altar.P;
     void Schritt(){r.k.gegner.Clear();r.p.hueter=1;r.k.gefahr=0;r.Tick(.1f);}
     for(int i=0;i<900&&da&&r.Dorfkette==null;i++)Schritt();
     if(r.Dorfkette==null){Log("ABWEICHUNG | OBERFLAECHE | keine Dorfkette");fehlerGesamt++;}
     else{
       for(int i=0;i<600;i++)Schritt();r.ausgabe.Clear();Bildgang();
       var k=r.Dorfkette;var w=r.Wirtschaft.buch;r.Markt.muenzen=300;w.Mitbringen("spieler","eisen",3);w.Mitbringen("spieler","holz",9);w.Mitbringen("spieler","holzkohle",3);w.Mitbringen("spieler","werkzeug",1);
       k.auftraege.Add(new KettenAuftrag{id=++k.auftragFolge,geber=KettenRegel.Koehlerei,ware="holz",menge=8,lohn=24,frist=w.Tag+3});
       void Hin(Vector2 p){Zu();vorOrt=false;r.Stopp();r.p.ort=p;r.k.gegner.Clear();r.p.hueter=1;r.k.gefahr=0;meldungBis=neuBis=0;for(int i=0;i<4;i++)Bildgang(.016f);}
       for(int i=0;i<KettenRegel.Anzahl;i++){if(r.KetteFehlt(i))continue;int j=i;yield return Seite("kette_"+i,()=>{if(j==5)k.leute[5].hungerTage=3;Hin(k.Stand(j));},()=>k.leute[5].hungerTage=0);}
       yield return Seite("kette_bestellt",()=>{Hin(k.Stand(4));if(!r.KetteBestellen("werkzeug"))Log("ABWEICHUNG | OBERFLAECHE | Bestellung: "+r.KetteSpielerGrund);});
       // Gebrochenes Gerät, Glockenerz an der Grube, Meisterwaffe beim Schmied
       yield return Seite("kette_schaden",()=>{r.SchadenProbeSetze(Fahrt.GeraetHaspel,0);w.Mitbringen(KettenRegel.Erzgrube,"glockenerz",1);Hin(k.Stand(2));if(r.KetteDefektAm(2)<0||w.Frei(KettenRegel.Erzgrube,"glockenerz")<1)Log("ABWEICHUNG | OBERFLAECHE | Haspel oder Glockenerz fehlt");},()=>r.SchadenProbeSetze(Fahrt.GeraetHaspel,.8f));
       yield return Seite("kette_meister",()=>{w.Mitbringen("spieler","glockenerz",2);Hin(k.Stand(4));if(w.Frei("spieler","glockenerz")<2)Log("ABWEICHUNG | OBERFLAECHE | Glockenerz fehlt");});
       yield return Seite("kette_baum",()=>Hin(k.baeume[1].P+new Vector2(1.3f,0)));
       yield return Seite("kette_arbeit",()=>{Hin(k.Stand(1));if(!r.KetteSpielerStart("holzkohle")&&!r.KetteSpielerStart("faellen"))Log("ABWEICHUNG | OBERFLAECHE | Arbeit: "+r.KetteSpielerGrund);},()=>r.KetteSpielerAbbruch(""));
       yield return Seite("kette_auswahl",()=>{Hin(k.Stand(4));Bildgang(.016f);Prueftaste(KeyCode.Tab);});
       yield return Seite("kette_auswahl_pad",()=>{Hin(k.Stand(4));pad.da=pad.zuletzt=true;Bildgang(.016f);vorOrt=true;},()=>{pad.da=pad.zuletzt=false;vorOrt=false;});
       // Wirkung: Taste öffnet, Zeit steht, A handelt, B schließt
       padProbe=fokusProbe=true;void Soll(bool gut,string name){Log((gut?"ok":"ABWEICHUNG")+" | VORORT | "+name);if(!gut)fehlerGesamt++;}
       void Druck1(int t,int halten=0){pad.Pruefe(t|halten);Bildgang(.022f);pad.Pruefe(halten);Bildgang(.022f);}
       Hin(k.Stand(0));pad.Pruefe(0);Bildgang(.022f);Bildgang(.022f);Druck1(Steuergeraet.Ansicht,Steuergeraet.LB);Soll(vorOrt&&u.fokusAn&&!Frei&&fenster=="","LB und Ansicht öffnen die Auswahl, Fokus steht");
       float zeit=r.k.zeit;for(int i=0;i<10;i++)Bildgang(.022f);Soll(r.k.zeit==zeit,"die Reise steht währenddessen");
       int geld=r.Markt.muenzen,holz=w.Frei("spieler","holz");bool gehandelt=false;
       for(int i=0;i<12&&!gehandelt;i++){Druck1(Steuergeraet.A);gehandelt=w.Frei("spieler","holz")!=holz||r.Markt.muenzen!=geld;if(!gehandelt)Druck1(i%2==0?Steuergeraet.Rechts:Steuergeraet.Runter);}
       Soll(gehandelt&&vorOrt,"A handelt am Holzplatz: Holz "+holz+" zu "+w.Frei("spieler","holz")+", Münzen "+geld+" zu "+r.Markt.muenzen);
       Druck1(Steuergeraet.B);Soll(!vorOrt&&Frei&&fenster=="","B beendet die Auswahl");Bildgang(.022f);Soll(r.k.zeit>zeit,"die Reise läuft weiter");pad.da=pad.zuletzt=false;
       Hin(k.Stand(2));Bildgang(.022f);Bildgang(.022f);Prueftaste(KeyCode.Tab);Soll(vorOrt,"Tab öffnet die Auswahl");Prueftaste(KeyCode.Escape);Soll(!vorOrt&&fenster=="","Esc beendet sie, ohne die Pause zu öffnen");
       Prueftaste(KeyCode.Tab);Prueftaste(KeyCode.W);Soll(!vorOrt,"Loslaufen beendet sie");
       Hin(k.Stand(2));Prueftaste(KeyCode.Tab);k.grubenWasser=.3f;r.KetteSpielerStart("schoepfen");Bildgang(.022f);Soll(r.KetteSpielerRezept!=""&&!vorOrt,"begonnene Arbeit gibt die Zeit wieder frei: "+r.KetteSpielerGrund+" Platz "+r.KetteNahePlatz()+", Wasser "+k.grubenWasser);r.KetteSpielerAbbruch("");
       padProbe=fokusProbe=false;
     }
   }
   if(teil=="hilfe"){var fokusVor=WeltprobeFokus;WeltprobeFokus=()=>true;/* sonst hängt Esc und B am Vordergrund des Prüffensters */yield return Hilfeseiten((n,s2,d)=>Seite(n,s2,d),(gut,name)=>{Log((gut?"ok":"ABWEICHUNG")+" | HILFE | "+name);if(!gut)fehlerGesamt++;});WeltprobeFokus=fokusVor;}
   if(teil=="dorf"){var fokusVor=WeltprobeFokus;WeltprobeFokus=()=>true;yield return Dorfseiten((n,s2,d)=>Seite(n,s2,d),(gut,name)=>{Log((gut?"ok":"ABWEICHUNG")+" | DORF | "+name);if(!gut)fehlerGesamt++;});WeltprobeFokus=fokusVor;}
   if(teil=="netzwelt"){var fokusVor=WeltprobeFokus;WeltprobeFokus=()=>true;yield return Netzweltseiten((n,s2,d)=>Seite(n,s2,d),(gut,name)=>{Log((gut?"ok":"ABWEICHUNG")+" | NETZWELT | "+name);if(!gut)fehlerGesamt++;});WeltprobeFokus=fokusVor;}
   if(teil=="flicken"){var fokusVor=WeltprobeFokus;WeltprobeFokus=()=>true;yield return Flickseiten((n,s2,d)=>Seite(n,s2,d),(gut,name)=>{Log((gut?"ok":"ABWEICHUNG")+" | FLICKEN | "+name);if(!gut)fehlerGesamt++;});WeltprobeFokus=fokusVor;}
   if(teil=="eingabe"){int ab=EingabePruefen();seiten++;fehlerGesamt+=ab;if(ab>0)fehlerSeiten++;}
   Log("Oberfläche "+bQA+"x"+hQA+" Schrift "+schrift+" Teil "+teil+": "+seiten+" Ansichten, "+fehlerSeiten+" mit Mängeln, "+fehlerGesamt+" Mängel");
   Application.Quit(fehlerGesamt>0?1:0);
 }
}
}
