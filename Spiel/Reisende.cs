using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 Fahrt fahrt;
 readonly Dictionary<Wache,Jagdtier> tiere=new Dictionary<Wache,Jagdtier>();
 Jagdruestung jagdruestung;FalkSatz falkSatz;FalkRangzeichen falkRang;
 Hain hain;
 WeltStream weltstream;WeltPflanzen weltpflanzen;
 Brandstoff brandstoff;
 Talfauna talfauna;
 Uferleben uferleben; Uferinsekten uferinsekten; Ufersaum umwuchs;
 Klanglaub klanglaub;Dorfstimmen dorfstimmen;
 Dictionary<Wache,Gestalt> leute=new Dictionary<Wache,Gestalt>();
 Gestalt ratgeber;
 Gestalt markthaendler,bedarfBewohner,feldkraft,wirt,botenGestalt,vorortGestalt;
 Berufsbild feldkraftArbeitsbild;Warensack warensack;WegstammBild stammBild;NpcKleidSicht feldkraftKleidung;
 readonly Gestalt[] fachGestalt=new Gestalt[2];readonly Berufsbild[] fachBild=new Berufsbild[2];readonly NpcKleidSicht[] fachKleidung=new NpcKleidSicht[2];readonly BerufspersonAnsicht[] fachHero=new BerufspersonAnsicht[2];readonly bool[] fachFehlt=new bool[2];
 Spielerin feldkraftHero;Jagdruestung feldkraftPanzer;FalkBild feldkraftFalk;FalkSatz feldkraftFalkSatz;FalkRangzeichen feldkraftFalkRang;bool feldkraftIstFalk;readonly int[] feldkraftHeroIds=new int[3];
 Handelskarren handelskarren;Haendlerbild haendlerbild;
 Berufstracht nachbarTracht,botenTracht,feldkraftTracht,wirtTracht,vorortTracht;readonly Berufstracht[] fachTracht=new Berufstracht[2];
 Siedlungsansicht siedlungsansicht;AussenSiedlung aussenSiedlung;Wirtschaftsansicht wirtschaftsansicht;
 Handelsroute spurRoute;float spurRadweg;
 Schwarm schwarm;
 Nahtstand schneiderei;
 Begleitstoff saumkontakt;
 Fund gewand;
 string fenster="";
 bool duelNah,standbild;
 float spielTakt,spielZoom,spielWinkel,spielNeigung,spielWeite,gesichert;
 Vector3 spielMitte;
 bool trennt;
 bool Speichern(bool ansage=false){
   if(fahrt==null||fahrt.probe||trennt)return true;
   if(weltprobeTemporaer){if(ansage)Melde("Privater Weltversuch wird nicht gespeichert.");return true;}
   StoffMerken();
   if(bodenfeld!=null)fahrt.k.bodenwetter=bodenfeld.Speichern();
   if(fahrt.g.karst!=null)fahrt.k.karst=fahrt.g.karst.Speichern();
   if(fahrt.AussenBiotop!=null)fahrt.k.aussenbiotop=fahrt.AussenBiotop.Speichern();
   if(fahrt.Gebirgsseen!=null&&fahrt.SeeSpeicherOk)fahrt.k.gebirgsseen=fahrt.Gebirgsseen.Speichern();
   talfauna?.Sichern(fahrt);
   if(held!=null)fahrt.s.haut=held.hautbild.Stand();
   if(fahrt.Wasser!=null&&fahrt.k!=null)fahrt.Wasser.InKapitel(fahrt.k);
   if(!Spielstand.Speichere(fahrt,out string problem)){Melde(problem,5);return false;}
   gesichert=fahrt.s.spielzeit;
   if(ansage)Melde("Reise gespeichert");
   return true;
 }
 void OnApplicationQuit(){
   if(!Test){if(ort==Ort.Atelier)SchrankSichern();Speichern();Einstellen();}
 }
 void OnApplicationFocus(bool fokus){
   if(!Test&&!fokus&&ort==Ort.Atelier)SchrankSichern();
   if(!fokus)FangMaus(false);
   if(!Test&&!fokus&&fahrt!=null&&ort==Ort.Reise){
      if(fenster==""&&!standbild)fenster="pause";
      fahrt.Sprung.Vergessen();
      Speichern();
   }
 }
 void StoffMerken(){
   if(held==null||schneiderei==null)return;
   schneiderei.Merken(held);
   // Auch ohne gefundenes Gewand trägt die Figur ihr Grundkleid; dessen Schäden stehen in der Chronik.
   if(gewand!=null)gewand.stoff=JsonUtility.ToJson(schneiderei);else fahrt.s.stoffOhne=JsonUtility.ToJson(schneiderei);
 }
 // The forge changes the worn Fund in place; refresh its appearance on that
 // actual event as well as on a wear event, without rebuilding for bag items.
 void KleidungsImpuls(Fahrt.Impuls impuls){
   if(impuls.art=="wear"||(impuls.art=="craft"&&impuls.id>0&&Array.IndexOf(fahrt.s.aktiv,impuls.id)>=0))Einkleiden();
 }
 void Einkleiden(){
    var a=fahrt.s.Getragen(0);
    if(fahrt.IstFalk){jagdruestung?.Anlegen(null,null,null);falkSatz?.Anlegen(a,fahrt.s.Getragen(1),fahrt.s.Getragen(2));falkRang?.Anlegen(a);}
    else jagdruestung?.Anlegen(a,fahrt.s.Getragen(1),fahrt.s.Getragen(2));
    for(int i=0;i<5;i++)held.kombination[i]=fahrt.s.Getragen(i)?.set??-1;
    held.startmuster=Startausruestung.Muster(a);held.Beize(fahrt.KraeuterBeizfarbe(a));
    if(gewand==a&&schneiderei!=null){held.Satzfarbe();return;}
    StoffMerken();
    var neu=schneiderei!=null;gewand=a;string alt=a!=null?a.stoff:fahrt.s.stoffOhne;
    var person=neu?new Traegerin(held):null;
    held.farbe=a==null||a.rank<1?(fahrt.s.gestalt?.tracht??0)>0?fahrt.s.gestalt.tracht-1:held.id:a.set==0?3:a.set==1?5:a.set==2?2:6;
    if(neu)held.pflege.Neu();
    schneiderei=string.IsNullOrEmpty(alt)?new Nahtstand():JsonUtility.FromJson<Nahtstand>(alt);
    schneiderei.Laden(held);
    if(neu)person.Anlegen(held,schneiderei.id!=held.id);else held.Anziehen();
    saumkontakt?.Wechsel();
 }
 void Einschiffen(Fahrt f){if(ErstLadebild(f))return;NahblickAnmelden();Vorwaermen.Starten();
    if(weltprobeTemporaer)NetzProfilVorbereiten(f);
    if(ort==Ort.Reise||ort==Ort.Erstellung)ReiseSchluss();
    fahrt=f;ort=Ort.Reise;
versteckt=hilfe=still=standbild=langsam=false;
    fenster="";trennt=false;FrischerStart();
    cam.fieldOfView=29;cam.farClipPlane=148;cam.nearClipPlane=.065f;
    film.atelier=false;film.vordergrund=false;film.iris=0;film.belichtung=1;
    SetzeWelt(f.g.id);f.g.SetzeFeuer(welt.satz.fires);f.WeideFeuerSicher=(q,r)=>{
      if(welt?.satz?.fires==null)return false;foreach(var e in welt.satz.fires){if(e==null||e.size<.25f)continue;float abstand=r+Mathf.Clamp(e.size,.25f,1.5f);if((q-new Vector2(e.x,e.z)).sqrMagnitude<abstand*abstand)return false;}return true;
    };siedlungsansicht=new Siedlungsansicht(f,welt,(b,parent)=>NetzGebaeude(0,b.P,0,f.g.SoloHausBoden(b),parent,true));siedlungsansicht.SichtGeaendert=NetzSichtSoloErneuern;NetzSichtSoloErneuern();aussenSiedlung=f.g.Bruch?new AussenSiedlung(f,siedlungsansicht):null;funkeln=new Lichtschrift();licht.zauber=funkeln;auflage=new Topografie(f.g);
    f.ReitBoden=ReitUmwelt;f.ReitLuft=ReitLuftAm;f.KraftTemperatur=q=>draussen.temperatur;
    f.ReitWassertiefe=q=>Wasserreise.Tiefe(f.g,q);
    f.FischWetterQuelle=FischWetterAm;
    f.DorfWetter=()=>new Vector4(draussen.regen,draussen.temperatur,Shader.GetGlobalFloat("_Gewitter"),draussen.wind);
    f.DorfHimmel=q=>auflage==null?1:auflage.Offen(f.g.Szene(q,1.75f),.2f);
    // Die Truhe, ein Geländer oder eine vorbeilaufende Wache dürfen die Anprobe nicht verdecken.
    foreach(var r in bau.ort.GetComponentsInChildren<Renderer>(true))r.gameObject.layer=27;
    funkeln.Ebene(28);
    if(f.g.Bruch){
       hain=new Hain(f,welt);
       if(f.s.wegstaemme!=null)foreach(var st in f.s.wegstaemme)if(st!=null&&st.baumQuelle)hain.BaumFaellen(st.baumOrt);
       foreach(var b in f.Baumbrueche)if(b.gebiet==f.g.id)hain.BaumFaellen(b.ort);f.KetteWald(q=>hain.BaumFaellen(q));
       f.KraeuterArtNahe=(q,id,r)=>hain!=null&&hain.ArtNahe(q,id,r);
       f.KraeuterBeruehrung=q=>{var d=Fahrt.Richtung(f.p.winkel);hain?.LaubKontakt(f.g.Szene(q,.5f),new Vector3(d.x,0,-d.y)*.65f,.7f);};
       klanglaub=new Klanglaub(bau.ort);dorfstimmen=new Dorfstimmen(bau.ort);
       uferleben=new Uferleben(f,bau.ort,hain); uferinsekten=new Uferinsekten(f,bau.ort,uferleben); umwuchs=new Ufersaum(f,bau.ort,hain);
       f.UferArtNahe=(q,id,r)=>uferleben!=null&&uferleben.ArtNahe(q,id,r);
       f.UferErnteSicher=q=>uferleben!=null&&uferleben.ErnteSicher(q);
       f.UferBeruehrung=(q,id)=>uferleben?.Beruehre(q,id);
       if(!weltprobeTemporaer){
          talfauna=new Talfauna(f,bau.ort);
          talfauna.Schatten(spiegel);
          talfauna.Baeume=(q,r,ziel)=>hain?.SammleBaeume(q,r,ziel,12);talfauna.Lampen=Lichtorte;
          f.WetterBlick=WetterAussicht;fundlicht=new Fundortlicht();erinnerungslicht=new Erinnerungslicht();
          talfauna.Ruf=p=>{if(!KlangStille)klanglaub?.Streif(p,.691f,3);};
          talfauna.Spur=(id,welt,dt,art,skala)=>bodenfeld?.Spur(id,welt,dt,art,skala);
       }
       hausbruch=new Hausbruch(f,bau,funkeln){Ton=HausTon};
       brandstoff=new Brandstoff(f,hain);hain.LaubHitze=LaubWaerme;
       brandstoff.HausSchaden=(a,b,kraft)=>{f.DorfStossquelle="brand";f.Hausstoss(a,b,kraft,true,brandstoff.Schlagziel);};
       f.DorfHitze=q=>brandstoff!=null?brandstoff.HitzeAm(q):0;f.DorfBrandNahe=(q,r)=>brandstoff?.Naechster(q,r);f.DorfLoeschen=(q,r)=>brandstoff?.Loesche(q,r);
       brandstoff.BaumGefallen=(a,b)=>{if(!hain.BaumFaellen(a,true))return;string id="brand."+a.x.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"."+a.y.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);if(!f.StammSetzen(id,a,b,"brand")){f.BaumFaellt(a,Vector2.Distance(a,b)/.62f,Fahrt.Winkel(b-a),"brand",false);return;}var st=f.Stamm(id);if(st!=null){st.baumQuelle=true;st.baumOrt=a;hain.BaumFaellen(a);}};
       f.BaumSuchen=(q,r)=>{var l=new List<Hain.Baumstelle>();hain?.SammleBaeume(q,r,l,1);return l.Count==0?(Vector3?)null:new Vector3(l[0].ort.x,l[0].ort.y,l[0].hoehe);};
       f.BaeumeSuchen=(q,r)=>{var l=new List<Hain.Baumstelle>();hain?.SammleBaeume(q,r,l,int.MaxValue);return l.ConvertAll(b=>new Vector3(b.ort.x,b.ort.y,b.hoehe));};
       f.BaumEntfernen=q=>hain?.BaumFaellen(q);
       f.Luftstoss=(q,v)=>hain?.LaubKontakt(f.g.Szene(q,.6f),new Vector3(v.x,.35f,-v.y),3.2f);
       f.Faehrtenbild=(id,art,hoch,weg)=>{bodenfeld?.Wildspur(id,art,hoch,weg);weltnarbenbild?.Faehrte(id,art,hoch,weg);};
       weltnarbenbild=new Weltnarbenbild(f,bau);
       f.Brandfunke=(q,r,kraft)=>brandstoff?.Zuende(q,r,Clamp01(kraft)*.85f);
       if(!f.probe){
          bodenfeld=new Bodenwetter(f,auflage,welt);
          bodenfeld.Laden(f.k.bodenwetter);
          // The waterfall needs shipped data. Without it the chapter still loads.
          if(Resources.Load<TextAsset>("Shader/KaskadeFluss")!=null)kaskade=new Kaskade(f,bau.ort);
          else Log("Kaskade übersprungen · Shader/KaskadeFluss fehlt");
       }
    }
    else if(!weltprobeTemporaer){talfauna=new Talfauna(f,bau.ort);talfauna.Schatten(spiegel);}
    if(weltprobeTemporaer)NetzTierbildAnlegen(f);
    if(f.g.Bruch&&f.g.weltmodell!=null){weltpflanzen=new WeltPflanzen(f.g.weltmodell,hain,f.s.weltsaat,f.g.strasse);weltstream=new WeltStream(f.g.weltmodell,bau.ort,welt,weltpflanzen,f.g.strasse);weltstream.Tick(f.p.ort);
       f.g.WagenGeometrie=(p,r)=>{
          if(!weltstream.Geladen(p)){if(weltstream.SichereWagenKachel(p))Physics.SyncTransforms();if(!weltstream.Geladen(p))return false;}
          var fuss=f.g.Szene(p);float radius=Mathf.Max(.01f,r-.04f);
          var a=fuss+Vector3.up*(radius+.12f);var b=fuss+Vector3.up*(radius+1.35f);
          return !Physics.CheckCapsule(a,b,radius,1<<27,QueryTriggerInteraction.Ignore);
       };
    }
    KarstAufbauen(f);
    // Nach dem Laden des Bodenwetters sind Wärme und gespeicherte Nässe verfügbar.
    if(!weltprobeTemporaer)f.ReitOrtSichern();
    spielMask=cam.cullingMask;spielFarbe=cam.backgroundColor;
    Besetze(f.s.hero,false);held.Gestalten(f.s.gestalt,cam);held.ort.localScale=Vector3.one*(groesse*(f.s.gestalt?.Mass??1));held.gewebe.niveau=Auftritt.Grund;
    held.gewebe.boden=Aussenkontakt;saumkontakt=new Begleitstoff(held,f);
    held.pflege.Weltboden=(x,z,decke)=>auflage.Grund(x,z,decke);
    jagdruestung=new Jagdruestung(held);jagdruestung.Schatten(spiegel);
    Bodenraster stiefelRaster=null;Gebiet stiefelGebiet=null;Func<Vector2,float> stiefelHoehe=punkt=>{if(stiefelGebiet!=fahrt.g)stiefelRaster=new Bodenraster(stiefelGebiet=fahrt.g);return stiefelRaster.Hoehe(punkt);};
    held.oberhaltung=dt=>{TrittHaltung(dt);AufstiegHaltung(dt);};f.GeroellAm=q=>hain!=null&&hain.FelsNahe(q,.12f);
    held.tritt.gelaende=punkt=>{
       var a=fahrt;
       if(a==null||a.g==null||a.Reitet||a.FaehrtMit||a.FischSpielerImBoot||a.SturzSichtbar||a.Sprung.Aktiv||a.Wasser.Mischung>0||a.Wasser.TiefeAktuell>0)return float.NaN;
       var w=held.ort.TransformPoint(punkt);
       return (a.g.HoeheSpieler(new Vector2(w.x,-w.z))-held.ort.position.y-Auftritt.Grund*groesse)/groesse;
    };
    held.tritt.stiefelBoden=seite=>{
       var aktuell=fahrt;
       if(aktuell==null||aktuell.IstFalk||aktuell.Reitet||aktuell.FaehrtMit||aktuell.FischSpielerImBoot||aktuell.SturzSichtbar||aktuell.Sprung.InLuft||(aktuell.Wasser.Mischung>0f||aktuell.Wasser.TiefeAktuell>0f)||aktuell.g==null)return null;
       return jagdruestung?.SchuhBodenabstand(seite,stiefelHoehe);
    };
    Einkleiden();held.hautbild.Laden(f.s.haut);
    if(f.IstFalk){falkBild=new FalkBild(held);falkBild.Profil(Reisegesicht.Profil(f.s.figurenId));falkBild.Gestalten(f.s.gestalt);falkSatz=new FalkSatz(held,falkBild);falkSatz.Tracht(f.s.gestalt?.tracht??0);falkSatz.Anlegen(f.s.Getragen(0),f.s.Getragen(1),f.s.Getragen(2));if(held.haar!=null)held.haar.pruefmaske=0;if(held.flaum!=null)held.flaum.aktiv=false;falkBild.Tick();falkRang=new FalkRangzeichen(held,falkBild);falkRang.Anlegen(f.s.Getragen(0));}
    f.Sprung.Beenden("Start",true);f.Sprung.klip=held.rig.Clip("sprung").Laenge;
    // Ein im Becken geladener Stand beginnt am Pegel statt unter dem Boden.
    f.Wasser.Reset();f.Wasser.Abbinden();f.Wasser.Tick(f.g,f.p.ort,1f,false,false);
    f.Wasser.Anbinden(f);f.Wasser.AusKapitel(f.k);f.EigeneKraft.atem=1f-f.Wasser.LuftAnteil;
    hubKamera=0;hubAusgleich=Vector3.zero;hubNr=f.Sprung.anzahl;
    f.WagenFestboden=q=>f.g.strasse!=null&&f.g.strasse.Fahrbahn(q,.85f)&&f.g.WagenStrassenGeometrie(q,.85f,f.Offen)||KarrenFestboden(f,q);
    f.WagenTemperatur=q=>draussen.temperatur;
    f.WagenTiefe=q=>f.BrueckeTraegt(q)?0:Mathf.Max(Wasserreise.Tiefe(f.g,q)*1000,bodenfeld!=null?bodenfeld.Strom(new Vector3(q.x,0,-q.y)).x:0); // der Abfluss braucht keine Höhe, und die ist an der Trasse teuer (O07)
    f.WagenBoden=q=>{
       if(f.BrueckeTraegt(q))return Vector4.zero;
       if(bodenfeld!=null&&BodenwetterFeld.Index(q.x,-q.y)>=0)return bodenfeld.Nasse(f.g.Szene(q));
       if(f.AussenBiotop!=null){var b=f.AussenBiotop.Ort(q.x,q.y);return new Vector4(0,b.Feuchte,0,0);}
       return Vector4.zero;
    };
    f.WagenHitze=q=>Mathf.Max(brandstoff!=null?brandstoff.HitzeAm(q):0,Mathf.Max(0,(draussen.temperatur-40)*.05f));
    f.Quelle=HandQuelle;
    KarrenraumAufbauen(f);
    WegtafelnAufbauen(f);
    if(!weltprobeTemporaer&&f.g.Bruch&&f.Wirtschaft!=null){f.WirtschaftNpcVorbereiten();f.WirtschaftVerbinden();wirtschaftsansicht=new Wirtschaftsansicht(f,bau.ort);}
    if(!weltprobeTemporaer){f.KarrenNachLaden();f.ErstschrittVorbereiten();}
    if(!f.probe&&!weltprobeTemporaer){
       f.PlatzAnzeigen+=PlatzFiguren;
       ratgeber=GastImSpiel(f.g.Meer?4:3);
       if(f.g.Meer)schwarm=new Schwarm(f,GastImSpiel,auflage);
       else schmiedewacht=new Schmiedewacht(f,welt,bau,ratgeber,GastImSpiel,Gastwetter,ton,funkeln,cam);
    }
    spielTakt=0;gesichert=f.s.spielzeit;letzteKunst=zeichenNr=-1;
    StartKamera(f.probe);
    FeuerleuteVorladen();
    InsBild(.29f,true);
    ton.Wechsel(f.probe?2:0,f.g.id);ton.Ruhe();
    if(!f.probe)Speichern();
 }
 Gestalt GastImSpiel(int nr){
    var o=Darsteller(nr).Setze();
    foreach(var r in o.netze)r.gameObject.layer=28;
    o.Schatten(spiegel);
    o.kopf?.Binde(spiegel,false);
    return o;
 }
 FalkBild falkBild;
 partial void ReiseSchluss(){
   SzeneAufraeumen();
   botenHaltung.Ende();
   if(fahrt!=null)fahrt.PlatzAnzeigen-=PlatzFiguren;
   WeideEimerSchliessen();WeidenSchliessen();if(fahrt!=null)fahrt.WeideFeuerSicher=null;
   if(!netzUmzug)WeltprobeEnde();
   falkRang?.Dispose();falkRang=null;falkSatz?.Dispose();falkSatz=null;falkBild?.Dispose();falkBild=null;
   DorfmaennerEnde();
   for(int i=0;i<2;i++){fachBild[i]?.Dispose();fachBild[i]=null;fachKleidung[i]?.Dispose();fachKleidung[i]=null;fachHero[i]?.Dispose();fachHero[i]=null;fachFehlt[i]=false;fachTracht[i]?.Dispose();fachTracht[i]=null;Weg(fachGestalt[i]);fachGestalt[i]=null;}
   warensack?.Dispose();warensack=null;feldkraftArbeitsbild?.Dispose();feldkraftArbeitsbild=null;feldkraftKleidung?.Dispose();feldkraftKleidung=null;
   FeldkraftHeroEntfernen();
   feldkraftTracht?.Dispose();feldkraftTracht=null;Weg(feldkraft);feldkraft=null;
   wirtTracht?.Dispose();wirtTracht=null;Weg(wirt);wirt=null;
   wirtschaftsansicht?.Dispose();wirtschaftsansicht=null;KettenBildEnde();WegleuteBildEnde();
   FischEnde();
   WegtafelnAbbauen();
   if(fahrt==null)return;
   if(held?.pflege!=null)held.pflege.Weltboden=null;
   Pflege.Umgebung=0;
   FangMaus(false);Inventarlicht(false);KarteWeg();
   ReitEnde();fahrt.ReitBoden=null;fahrt.ReitLuft=null;fahrt.KraftTemperatur=null;
   talfauna?.Dispose();talfauna=null;fundlicht?.Dispose();fundlicht=null;erinnerungslicht?.Dispose();erinnerungslicht=null;fahrt.WetterBlick=null;klanglaub?.Dispose();klanglaub=null;dorfstimmen?.Dispose();dorfstimmen=null;KlangweltEnde();
   if(fahrt.g!=null)fahrt.g.WagenGeometrie=null;
   weltstream?.Dispose();weltstream=null;weltpflanzen=null;
   fahrt.UferArtNahe=null;fahrt.UferErnteSicher=null;fahrt.UferBeruehrung=null;
   umwuchs?.Dispose();umwuchs=null; uferinsekten?.Dispose();uferinsekten=null; uferleben?.Dispose();uferleben=null;
   fahrt.KraeuterArtNahe=null;fahrt.KraeuterBeruehrung=null;
   hain?.Dispose();hain=null;
    hausbruch?.Dispose();hausbruch=null;weltnarbenbild?.Dispose();weltnarbenbild=null;BauhelferEnde();GefaehrtenBildEnde();MuehlenBildEnde();brandstoff=null;
   kaskade?.Dispose();kaskade=null;bodenfeld?.Dispose();bodenfeld=null;
   DingeSchluss();jagdruestung?.Dispose();jagdruestung=null;
   foreach(var tier in tiere.Values)tier.Dispose();tiere.Clear();
   licht.PassEnde();
   Abtrocknen();auflage?.Dispose();auflage=null;
   funkeln?.Dispose();funkeln=null;fahrt.Quelle=null;
   spiegel?.Dispose();spiegel=null;glut?.Dispose();glut=null;
   spielArbeitsbild?.Dispose();spielArbeitsbild=null;
   if(held!=null){held.Dispose();held=null;}
   void Weg(Gestalt g){if(g!=null){g.Zeige(false);g.Dispose();}}
   schmiedewacht?.Dispose();schmiedewacht=null;
   foreach(var p in leute.Values)Weg(p);
   leute.Clear();Weg(ratgeber);ratgeber=null;schwarm?.Dispose();schwarm=null;
   aussenSiedlung?.Dispose();aussenSiedlung=null;
   siedlungsansicht?.Dispose();siedlungsansicht=null;NetzSichtLeeren();
   nachbarTracht?.Dispose();nachbarTracht=null;botenTracht?.Dispose();botenTracht=null;Weg(bedarfBewohner);bedarfBewohner=null;Weg(botenGestalt);botenGestalt=null;vorortTracht?.Dispose();vorortTracht=null;Weg(vorortGestalt);vorortGestalt=null;stammBild?.Dispose();stammBild=null;
   haendlerbild?.Dispose();haendlerbild=null;Weg(markthaendler);markthaendler=null;handelskarren?.Dispose();handelskarren=null;HaendlerWagen.Aus();ZugEnde();spurRoute=null;spurRadweg=0;
   Weg(bau);bau=null;welt?.Dispose();welt=null;
   gebiet=-1;gewand=null;schneiderei=null;saumkontakt=null;
   fahrt.ReitBoden=null;fahrt.ReitWassertiefe=null;
   fahrt.Wasser.Abbinden();
   Shader.SetGlobalVector("_Schwimmlinie",Vector4.zero);
   fahrt=null;ton.Ruhe();film.atelier=false;film.belichtung=1;
 }
 void StartKamera(bool nah=false){
    sperrziel=0;
    if(Schulter){
       spielWinkel=Fahrt.Abstand(0,fahrt.p.winkel+PI);spielNeigung=.169f;
       spielZoom=spielWeite=4.31f*groesse;schwenk=0;return;
    }
    duelNah=nah;spielWinkel=nah?-.652f:.22f;spielNeigung=nah?.459f:.932f;spielZoom=spielWeite=nah?17.87f:23.1f;
 }
 void Szenenblick(float dt,bool direkt){
   cam.clearFlags=!taschenBlick?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
   if(standbild){AufnahmeLinse();return;}
   if(szene!=null){SzenenKamera();return;}
   Inventarlicht(taschenBlick);
   if(Schulter){
      Jagdblick(dt,direkt);
      if(taschenBlick){cam.fieldOfView=29;TaschenKamera();}
      return;
   }
   cam.fieldOfView=29;
   var f=fahrt;var at=f.g.SzeneSpieler(f.p.ort,Lerp(.897f,.30f,f.Wasser.Mischung)+hubKamera*.5f+f.Wasser.Hub);
   float abstand=spielZoom;
   if(f.probe&&duelNah&&f.k.gegner[0].hp>0){
     var w=f.k.gegner[0];var z=f.g.Szene(w.ort,.944f);at=Vector3.Lerp(at,z,.479f);at.y+=.234f;
     abstand=Max(abstand,Vector3.Distance(at,z)*3.72f+4.4f);
   }
   float mix=direkt?1:1-Exp(-dt*12.61f);
   spielWeite=Lerp(spielWeite,abstand,mix);
   spielMitte=Vector3.Lerp(spielMitte,at,mix);
   var blickMitte=spielMitte+Kamerabewegung();
   var delta=new Vector3(Sin(spielWinkel)*Cos(spielNeigung),Sin(spielNeigung),-Cos(spielWinkel)*Cos(spielNeigung));
   float frei=FreieLaenge(blickMitte,delta*spielWeite);
   if(frei<spielWeite)spielWeite=frei;
   Blick(blickMitte,spielNeigung,spielWinkel,spielWeite);
   if(taschenBlick)TaschenKamera();
 }
 void VorortKraftBild(float dt){
   var f=fahrt;var v=f?.VorortPerson;bool sicht=v!=null&&(v.Ort-f.p.ort).sqrMagnitude<1600;
   if(vorortGestalt==null&&sicht){vorortGestalt=GastImSpiel(3);vorortGestalt.ort.name="Lagerkraft Stauweg";vorortTracht=Berufstracht.Versuche(vorortGestalt,Berufstracht.Lagermeister);}
   if(vorortGestalt==null)return;bool erst=!vorortGestalt.ort.gameObject.activeSelf;vorortGestalt.Zeige(sicht);if(!sicht)return;
   var bot=f.Bote;bool reist=bot!=null&&bot.akteur==Vorortkraft.Id&&bot.phase!=3;Vector2 blick=reist?Fahrt.Richtung(botenHaltung.Blick):v.Arbeitsort-v.Ort;if(!reist&&f.DorfFuehrt(Vorortkraft.Id))f.DorfGeht(Vorortkraft.Id,out blick);
   if(blick.sqrMagnitude<.01f)blick=f.p.ort-v.Ort;
   vorortGestalt.ort.SetPositionAndRotation(f.g.Szene(v.Ort),Quaternion.Euler(0,-Fahrt.Winkel(blick)*Rad2Deg,0));Gastwetter(vorortGestalt);
   botenHaltung.Gast(vorortGestalt,reist);
   bool gefuehrt=!reist&&f.DorfFuehrt(Vorortkraft.Id);bool geht=reist?botenHaltung.Geht:gefuehrt?f.DorfGeht(Vorortkraft.Id,out _):(v.Ort-v.Arbeitsort).sqrMagnitude>.04f;
   vorortGestalt.Spiele(v.hp<=0||reist&&bot.phase==2?"react":gefuehrt?f.DorfPose(Vorortkraft.Id):geht?"move":"idle",f.k.Bild,erst?1:dt);
   vorortTracht?.Nachpose(false,reist);DorfmannBild(Vorortkraft.Id,vorortGestalt,vorortTracht,erst?1:dt,reist);
 }
 void WirtBild(float dt){
   var f=fahrt;var w=f?.Wirt;bool sichtbar=w!=null&&f.g.id==w.gebiet&&(f.p.ort-w.Ort).sqrMagnitude<1600;
   if(wirt==null&&sichtbar){wirt=GastImSpiel(3);wirt.ort.name="Wirt";wirtTracht=Berufstracht.Versuche(wirt,Berufstracht.Wirt);}
   if(wirt==null)return;bool erst=!wirt.ort.gameObject.activeSelf;wirt.Zeige(sichtbar);if(!sichtbar)return;
   Vector2 ziel=(w.status==1||w.status==3)&&w.weg!=null&&w.wegIndex<w.weg.Count?w.weg[w.wegIndex]:f.p.ort;bool wirtGeht=(w.status==1||w.status==3)&&w.stillstand<=0;if(f.DorfFuehrt(WirtPerson.Id)){wirtGeht=f.DorfGeht(WirtPerson.Id,out var wohin);ziel=w.Ort+wohin;}float richtung=Fahrt.Winkel(ziel-w.Ort);wirt.ort.SetPositionAndRotation(f.g.Szene(w.Ort),Quaternion.Euler(0,-richtung*Rad2Deg,0));Gastwetter(wirt);wirt.Spiele(f.DorfFuehrt(WirtPerson.Id)?f.DorfPose(WirtPerson.Id):wirtGeht?"move":"idle",f.k.Bild,erst?1:dt);if(f.SiedlungsLiegepose(WirtPerson.Id,out var liegeOrt,out var liegeDrehung))wirt.ort.SetPositionAndRotation(liegeOrt,liegeDrehung);
   wirtTracht?.Nachpose(false,false);DorfmannBild(WirtPerson.Id,wirt,wirtTracht,erst?1:dt,false);
 }
 void FachleuteBild(float dt){
  var f=fahrt;string[] ids={Fahrt.MuellerPerson,Fahrt.BaeckerPerson};
  for(int i=0;i<2;i++){
   var a=f?.WirtschaftFach(ids[i]);bool liegen=a!=null&&f.SiedlungsLiegepose(ids[i],out _,out _);
   bool sichtbar=a!=null&&(a.Ort-f.p.ort).sqrMagnitude<1600&&(liegen||f.g.Frei(a.Ort,.34f,f.Offen,true));
   if(!sichtbar){if(fachGestalt[i]!=null)fachGestalt[i].Zeige(false);fachBild[i]?.Verstecke();fachHero[i]?.Sichtbar(false);continue;}
   var kleid=f.NpcKleidungVon(a.id);bool mann=f.NpcKoerperVon(a.id)==VierteFigurRig.FigurenId;
   bool heldenRig=mann||NpcVollpanzer(kleid);
   var bote=f.Bote;
   bool reist=bote!=null&&bote.akteur==a.id&&bote.phase!=3;
   bool laeuft=reist?botenHaltung.Geht:(a.phase==1||a.phase==2||a.phase==3||a.phase==5)&&a.weg!=null&&a.wegIndex<a.weg.Count;
   var ziel=reist?a.Ort+Fahrt.Richtung(botenHaltung.Blick):laeuft?a.weg[a.wegIndex]:a.Arbeitsort;
   bool gefuehrt=!reist&&f.DorfFuehrt(a.id);if(gefuehrt){laeuft=f.DorfGeht(a.id,out var wohin);ziel=a.Ort+wohin;}
   // Nach der Ankunft steht er höchstens 20 cm neben dem Wegpunkt.
   // Zum Mahlwerk schauen, statt diesen letzten Schritt anzustarren.
   if(i==0&&mann&&!reist&&!gefuehrt&&!laeuft&&!liegen&&a.phase==0&&(a.Ort-a.Arbeitsort).sqrMagnitude<.09f)
    ziel=f.Wirtschaft.Platz(1);
   float richtung=Fahrt.Winkel(ziel-a.Ort);
   var v=f.KornVorgang(a.id)??f.AktuelleBerufsaktion;
   if(heldenRig){
    if(fachGestalt[i]!=null)fachGestalt[i].Zeige(false);fachBild[i]?.Verstecke();fachKleidung[i]?.Dispose();fachKleidung[i]=null;
    if(fachHero[i]!=null&&fachHero[i].IstFalk!=mann){formplaetze.Weg(a.id);fachHero[i].Dispose();fachHero[i]=null;fachFehlt[i]=false;}
    if(fachHero[i]==null&&!fachFehlt[i]){
      if(mann&&!FalkBild.Verfuegbar(out string grund)){fachFehlt[i]=true;Melde(grund);continue;}
      fachHero[i]=new BerufspersonAnsicht(mann,cam,spiegel,groesse);fachHero[i].Falk?.Profil(i==0?5:3);
    }
    if(fachHero[i]==null)continue;
    var pos=f.g.Szene(a.Ort,-Auftritt.Grund*groesse);var rot=Quaternion.Euler(0,180-richtung*Rad2Deg,0);
    if(liegen&&f.SiedlungsLiegepose(a.id,out var liegeOrt,out var liegeDrehung)){pos=liegeOrt;rot=liegeDrehung;}
    fachHero[i].Arbeit.IstDorfmueller=i==0&&mann&&!reist&&!gefuehrt&&!laeuft&&!liegen&&a.phase==0;
    fachHero[i].Tick(a.id,kleid,pos,rot,laeuft,v,v!=null?f.g.Szene(v.Anker):pos,f.k.Bild,dt,reist?(Action<Skelett>)botenHaltung.Haupt:null);if(i==0&&mann)MuellerBild(fachHero[i]);continue;
   }
   fachHero[i]?.Sichtbar(false);fachFehlt[i]=false;
   if(fachGestalt[i]==null){fachGestalt[i]=GastImSpiel(3);fachGestalt[i].ort.name=i==0?"Müller":"Bäcker";if(i==1)fachTracht[i]=Berufstracht.Versuche(fachGestalt[i],Berufstracht.Baecker);}
   var figur=fachGestalt[i];bool erst=!figur.ort.gameObject.activeSelf;figur.Zeige(true);
   botenHaltung.Gast(figur,reist);
   figur.ort.SetPositionAndRotation(f.g.Szene(a.Ort),Quaternion.Euler(0,-richtung*Rad2Deg,0));Gastwetter(figur);figur.Spiele(gefuehrt?f.DorfPose(a.id):laeuft?"move":"idle",f.k.Bild,erst?1:dt);
   if(liegen&&f.SiedlungsLiegepose(a.id,out var ort,out var dreh))figur.ort.SetPositionAndRotation(ort,dreh);
   var rig=figur.kopf?.hof?.r;if(rig!=null){if(fachKleidung[i]==null)fachKleidung[i]=new NpcKleidSicht(figur.kopf.hof);fachKleidung[i].Aktualisiere(kleid);}
   if(rig!=null&&v!=null&&v.akteur==a.id&&v.phase==1){if(fachBild[i]==null)fachBild[i]=new Berufsbild();fachBild[i].Zeige(rig,v,a.id,f.g.Szene(v.Anker));rig.Anwenden();}else fachBild[i]?.Verstecke();
   bool schafft=rig!=null&&v!=null&&v.akteur==a.id&&v.phase==1;fachTracht[i]?.Nachpose(schafft,reist);if(fachTracht[i]!=null)DorfmannBild(a.id,figur,fachTracht[i],erst?1:dt,schafft||reist,liegen);
  }
 }
 void FeldkraftBild(float dt){
   var f=fahrt;var d=f?.Wirtschaft;
   if(d==null||!d.npcBereit){if(feldkraft!=null)feldkraft.Zeige(false);if(feldkraftHero!=null)feldkraftHero.ort.gameObject.SetActive(false);feldkraftArbeitsbild?.Verstecke();return;}
   Vector2 pos=d.NpcOrt;bool liegt=f.SiedlungsLiegepose("dorf.feldkraft",out _,out _);
   bool sichtbar=(pos-f.p.ort).sqrMagnitude<1600&&(liegt||f.g.Frei(pos,.34f,f.Offen,true));
   var kleid=f.NpcKleidungVon("dorf.feldkraft");
   if(kleid?.koerper==VierteFigurRig.FigurenId||NpcVollpanzer(kleid)){
     if(feldkraft!=null)feldkraft.Zeige(false);feldkraftKleidung?.Dispose();feldkraftKleidung=null;
     FeldkraftHeroBild(f,d,kleid,sichtbar,dt);return;
   }
   if(feldkraftHero!=null)feldkraftHero.ort.gameObject.SetActive(false);
   if(feldkraft==null&&sichtbar){feldkraft=GastImSpiel(3);feldkraft.ort.name="Feldkraft";feldkraftTracht=Berufstracht.Versuche(feldkraft,Berufstracht.Ackerbauer);}
   if(feldkraft==null)return;bool erst=!feldkraft.ort.gameObject.activeSelf;feldkraft.Zeige(sichtbar);
   if(!sichtbar){feldkraftArbeitsbild?.Verstecke();return;}
   var bot=f.Bote;bool reist=bot!=null&&bot.akteur=="dorf.feldkraft"&&bot.phase!=3;
   var bau=f.AktuelleBaustelle;bool baut=bau!=null&&(bau.status==1||bau.status==2||bau.status==5)&&bau.arbeiter=="dorf.feldkraft";
   var einzug=f.SiedlungsEinzugFeldkraft();bool zieht=einzug!=null&&(einzug.status==1||einzug.status==3);
   var gast=f.FeldkraftGastgang;bool besucht=f.PersonenGangAktiv;
   Vector2 ziel=baut?((bau.status==1||bau.status==5)&&bau.weg!=null&&bau.wegIndex<bau.weg.Count?bau.weg[bau.wegIndex]:bau.Platz):zieht&&einzug.weg!=null&&einzug.wegIndex<einzug.weg.Count?einzug.weg[einzug.wegIndex]:besucht&&gast.weg!=null&&gast.index<gast.weg.Count?gast.weg[gast.index]:besucht&&gast.zweck!=0&&f.WirtschaftWeide!=null?new Vector2(f.WirtschaftWeide.X,f.WirtschaftWeide.Z):besucht&&f.Wirt!=null?f.Wirt.Ort:d.Platz(0);
   var aktuelleArbeit=f.AktuelleBerufsaktion;if(aktuelleArbeit!=null&&aktuelleArbeit.phase==1&&aktuelleArbeit.akteur=="dorf.feldkraft"&&aktuelleArbeit.aktion=="melken"){var tierOrt=f.WeideTierEuterOrt(aktuelleArbeit.zielTier);if(tierOrt.HasValue)ziel=tierOrt.Value;}
   botenHaltung.Gast(feldkraft,reist);
   bool gefuehrt=!reist&&f.DorfFuehrt("dorf.feldkraft");bool dorfGeht=false;if(gefuehrt){dorfGeht=f.DorfGeht("dorf.feldkraft",out var wohin);ziel=pos+wohin;}
   Vector2 blick=reist?Fahrt.Richtung(botenHaltung.Blick):ziel-pos;feldkraft.ort.SetPositionAndRotation(f.g.Szene(pos),Quaternion.Euler(0,-Fahrt.Winkel(blick)*Rad2Deg,0));
   Gastwetter(feldkraft);feldkraft.Spiele(reist?(bot.phase==2?"react":botenHaltung.Geht?"move":"idle"):gefuehrt?f.DorfPose("dorf.feldkraft"):baut?(bau.status==2?"action":"move"):zieht||besucht&&gast.phase!=2?"move":f.AktuelleBerufsaktion!=null&&f.AktuelleBerufsaktion.akteur=="dorf.feldkraft"&&f.AktuelleBerufsaktion.phase==1&&f.AktuelleBerufsaktion.aktion=="melken"?"action":"idle",f.k.Bild,erst?1:dt);
   if(!reist&&!baut&&!besucht&&f.SiedlungsLiegepose("dorf.feldkraft",out var liegeOrt,out var liegeDrehung))feldkraft.ort.SetPositionAndRotation(liegeOrt,liegeDrehung);
   var rig=feldkraft.kopf?.hof?.r;var v=f.BildAktion("dorf.feldkraft");
   if(rig!=null){if(feldkraftKleidung==null)feldkraftKleidung=new NpcKleidSicht(feldkraft.kopf.hof);feldkraftKleidung.Aktualisiere(f.NpcKleidungVon("dorf.feldkraft"));}
   if(!reist&&rig!=null&&v!=null&&v.akteur=="dorf.feldkraft"&&v.phase==1){
     if(feldkraftArbeitsbild==null)feldkraftArbeitsbild=new Berufsbild();
     if(v.aktion=="melken"){if(WeideEuterZiele(v,out var el,out var er))feldkraftArbeitsbild.Zeige(rig,v,"dorf.feldkraft",f.g.Szene(v.Anker),el,er);else feldkraftArbeitsbild.Verstecke();}else feldkraftArbeitsbild.Zeige(rig,v,"dorf.feldkraft",f.g.Szene(v.Anker));rig.Anwenden();
   }else feldkraftArbeitsbild?.Verstecke();
   bool schafft=!reist&&rig!=null&&v!=null&&v.akteur=="dorf.feldkraft"&&v.phase==1;feldkraftTracht?.Nachpose(schafft,reist);DorfmannBild("dorf.feldkraft",feldkraft,feldkraftTracht,erst?1:dt,schafft||reist||baut,liegt);
 }
 static bool NpcVollpanzer(NpcKleidung n){
   if(n==null)return false;var a=n.Stueck(0);var b=n.Stueck(1);var c=n.Stueck(2);
   return a!=null&&b!=null&&c!=null&&a.schmuck>0&&b.schmuck>0&&c.schmuck>0&&
          (a.schmuck-1)/3==(b.schmuck-1)/3&&(a.schmuck-1)/3==(c.schmuck-1)/3;
 }
 void FeldkraftHeroEntfernen(){
   feldkraftFalkRang?.Dispose();feldkraftFalkRang=null;feldkraftFalkSatz?.Dispose();feldkraftFalkSatz=null;feldkraftFalk?.Dispose();feldkraftFalk=null;
   feldkraftPanzer?.Dispose();feldkraftPanzer=null;Array.Clear(feldkraftHeroIds,0,feldkraftHeroIds.Length);
   if(feldkraftHero!=null){spiegel?.Vergiss(feldkraftHero);feldkraftHero.Dispose();feldkraftHero=null;}feldkraftIstFalk=false;
 }
 void FeldkraftHeroBild(Fahrt f,WirtschaftsDorf d,NpcKleidung kleid,bool sichtbar,float dt){
   if(!sichtbar){if(feldkraftHero!=null)feldkraftHero.ort.gameObject.SetActive(false);feldkraftArbeitsbild?.Verstecke();return;}
   bool mann=kleid?.koerper==VierteFigurRig.FigurenId;
   if(feldkraftHero!=null&&feldkraftIstFalk!=mann)FeldkraftHeroEntfernen();
   if(feldkraftHero==null){
      feldkraftHero=new Spielerin(0,false);feldkraftHero.ort.name="Feldkraft · Arbeitsrig";feldkraftIstFalk=mann;
      if(!mann)feldkraftHero.Frisieren(cam,0);else if(feldkraftHero.flaum!=null)feldkraftHero.flaum.aktiv=false;
      feldkraftHero.ort.localScale=Vector3.one*groesse;feldkraftHero.gewebe.niveau=Auftritt.Grund;
      foreach(var render in feldkraftHero.ort.GetComponentsInChildren<Renderer>(true))render.gameObject.layer=28;
      spiegel?.Person(feldkraftHero);
      if(mann){feldkraftFalk=new FalkBild(feldkraftHero);feldkraftFalk.Profil(4);feldkraftFalkSatz=new FalkSatz(feldkraftHero,feldkraftFalk);feldkraftFalkRang=new FalkRangzeichen(feldkraftHero,feldkraftFalk);}
      else{feldkraftPanzer=new Jagdruestung(feldkraftHero,true);feldkraftPanzer.Schatten(spiegel);}
   }
   feldkraftHero.ort.gameObject.SetActive(true);
   var bot=f.Bote;bool reist=bot!=null&&bot.akteur=="dorf.feldkraft"&&bot.phase!=3;
   var bau=f.AktuelleBaustelle;bool baut=bau!=null&&(bau.status==1||bau.status==2||bau.status==5)&&bau.arbeiter=="dorf.feldkraft";
   var einzug=f.SiedlungsEinzugFeldkraft();bool zieht=einzug!=null&&(einzug.status==1||einzug.status==3);
   var gast=f.FeldkraftGastgang;bool besucht=f.PersonenGangAktiv;
   Vector2 ziel=baut?((bau.status==1||bau.status==5)&&bau.weg!=null&&bau.wegIndex<bau.weg.Count?bau.weg[bau.wegIndex]:bau.Platz):zieht&&einzug.weg!=null&&einzug.wegIndex<einzug.weg.Count?einzug.weg[einzug.wegIndex]:besucht&&gast.weg!=null&&gast.index<gast.weg.Count?gast.weg[gast.index]:besucht&&f.Wirt!=null?f.Wirt.Ort:d.Platz(0);
   bool gefuehrt=!reist&&f.DorfFuehrt("dorf.feldkraft");bool dorfGeht=false;if(gefuehrt){dorfGeht=f.DorfGeht("dorf.feldkraft",out var wohin);ziel=d.NpcOrt+wohin;}
   Vector2 blick=reist?Fahrt.Richtung(botenHaltung.Blick):ziel-d.NpcOrt;float winkel=Fahrt.Winkel(blick);
   bool unterwegs=reist?botenHaltung.Geht:gefuehrt?dorfGeht:baut?bau.status!=2:zieht||besucht&&gast.phase!=2;
   feldkraftHero.ort.SetPositionAndRotation(f.g.Szene(d.NpcOrt,-Auftritt.Grund*groesse),Quaternion.Euler(0,180-winkel*Rad2Deg,0));
   if(!reist&&!baut&&!besucht&&f.SiedlungsLiegepose("dorf.feldkraft",out var liegeOrt,out var liegeDrehung))feldkraftHero.ort.SetPositionAndRotation(liegeOrt,liegeDrehung);
   bool neu=false;for(int i=0;i<3;i++){var a=kleid.Stueck(i);if(feldkraftHeroIds[i]!=(a?.id??0)){feldkraftHeroIds[i]=a?.id??0;if(a!=null)feldkraftHero.kombination[i]=a.set;neu=true;}}
   if(neu)feldkraftHero.Anziehen();
   var v=f.BildAktion("dorf.feldkraft");
   bool arbeitet=v!=null&&v.akteur=="dorf.feldkraft"&&v.phase==1;
   feldkraftHero.stil=Ausruestungsprofile.Stil(kleid.ausruestungsRolle);
   feldkraftHero.zeichen.arbeitVerwahrt=MoveTowards(feldkraftHero.zeichen.arbeitVerwahrt,arbeitet?1f:0f,Max(0,dt)*4f);
   feldkraftHero.Pose(unterwegs?"gehen":"ruhe",f.k.Bild,dt,true,.15f,unterwegs?.39f:0);
   if(reist)botenHaltung.Haupt(feldkraftHero.rig);
   if(v!=null&&v.akteur=="dorf.feldkraft"&&v.phase==1){
     if(feldkraftArbeitsbild==null)feldkraftArbeitsbild=new Berufsbild();
     feldkraftArbeitsbild.Zeige(feldkraftHero.rig,v,"dorf.feldkraft",f.g.Szene(v.Anker));feldkraftHero.rig.Anwenden();
   }else feldkraftArbeitsbild?.Verstecke();
   if(mann){feldkraftFalk.Tick();feldkraftFalkSatz.Anlegen(kleid.Stueck(0),kleid.Stueck(1),kleid.Stueck(2));feldkraftFalkRang.Anlegen(kleid.Stueck(0));}
   else feldkraftPanzer.Anlegen(kleid.Stueck(0),kleid.Stueck(1),kleid.Stueck(2));
 }
 readonly Botenhaltung botenHaltung=new Botenhaltung();
 Weltnarbenbild weltnarbenbild;
 void Mitspieler(float dt){
   if(cam)Leben.Kamera=cam;
   if(weltprobeTemporaer)return; // Netzfiguren kommen ausschließlich aus Netzbild.
   long z=Figurzeit.Los();WeidenBild(dt);z=Figurzeit.Bis("B Weidetiere",z);
   var f=fahrt;float t=f.k.Bild;DorfmaennerBeginn();
   if(f.g.Bruch&&!f.probe){
     Zunfttuch.Quelle=f;
     botenHaltung.Tick(f,dt);z=Figurzeit.Bis("B Botenhaltung",z);
     FeldkraftBild(dt);z=Figurzeit.Bis("B Feldkraft",z);WirtBild(dt);z=Figurzeit.Bis("B Wirt",z);VorortKraftBild(dt);z=Figurzeit.Bis("B Vorortkraft",z);FachleuteBild(dt);z=Figurzeit.Bis("B Fachleute",z);KettenBild(dt);z=Figurzeit.Bis("B Handwerker",z);WegleuteBild(dt);z=Figurzeit.Bis("B Wegleute",z);
     if(stammBild==null)stammBild=new WegstammBild(bau.ort){Netz=weltnarbenbild==null?null:weltnarbenbild.Wegbaum,Holz=weltnarbenbild?.Holz};stammBild.Tick(f);
     var bedarf=f.Markt.bedarf;
     bool bedarfAktiv=bedarf!=null&&(bedarf.Status>=0&&bedarf.Status<=3||bedarf.Status==4&&(bedarf.Geholfen&&!bedarf.LohnGebucht||f.Bote!=null&&(!f.Bote.lohn||f.Bote.phase!=3)));
     if(bedarfAktiv)f.BedarfBewohnerTick(dt);
     Vector2 bedarfOrt=bedarfAktiv?f.BedarfBewohnerOrt():f.p.ort;
     bool bedarfSicht=bedarfAktiv&&f.BedarfBewohnerVorhanden()&&(bedarfOrt-f.p.ort).sqrMagnitude<1600&&f.BedarfPunktFrei(bedarfOrt,.34f);
     if(bedarfBewohner==null&&bedarfSicht){bedarfBewohner=GastImSpiel(3);nachbarTracht=Berufstracht.Versuche(bedarfBewohner,Berufstracht.Nachbar);}
     if(bedarfBewohner!=null){
       bool erst=!bedarfBewohner.ort.gameObject.activeSelf;bedarfBewohner.Zeige(bedarfSicht);
       if(bedarfSicht){bedarfBewohner.ort.SetPositionAndRotation(f.g.Szene(bedarfOrt),Quaternion.Euler(0,-Fahrt.Winkel(f.p.ort-bedarfOrt)*Rad2Deg,0));Gastwetter(bedarfBewohner);NachbarBlick(bedarfOrt);bedarfBewohner.Spiele("idle",t,erst?1:dt);nachbarTracht?.Nachpose(false,false);DorfmannBild(Dorfpersonen.Nachbar,bedarfBewohner,nachbarTracht,erst?1:dt,false);}
     }
     var bot=f.Bote;bool botSicht=f.BoteSichtbar&&bot.akteur!="dorf.feldkraft"&&bot.akteur!=Vorortkraft.Id&&(bot.ort-f.p.ort).sqrMagnitude<1600;
     if(botenGestalt==null&&botSicht){botenGestalt=GastImSpiel(3);botenTracht=Berufstracht.Versuche(botenGestalt,Berufstracht.Bote);}
     if(botenGestalt!=null){bool erst=!botenGestalt.ort.gameObject.activeSelf;botenGestalt.Zeige(botSicht);if(botSicht){botenHaltung.Gast(botenGestalt,true);botenGestalt.ort.SetPositionAndRotation(f.g.Szene(bot.ort),Quaternion.Euler(0,-botenHaltung.Blick*Rad2Deg,0));Gastwetter(botenGestalt);botenGestalt.Spiele(bot.phase==2?"react":botenHaltung.Geht?"move":"idle",t,erst?1:dt);botenTracht?.Nachpose(false,true);DorfmannBild(Dorfpersonen.Bote,botenGestalt,botenTracht,erst?1:dt,bot.phase!=2);}}
     z=Figurzeit.Bis("B Nachbar und Bote",z);
     var m=f.Markt;var reise=m.routen.Count>0?m.routen[0]:null;
     Vector2 pos=reise!=null?f.Handelsposition(reise):f.HaendlerStandort();
     Vector2 kamera=cam?new Vector2(cam.transform.position.x,-cam.transform.position.z):f.p.ort;
     bool sichtbar=reise!=null?f.HandelsreiseNah(reise,kamera):(pos-kamera).sqrMagnitude<40*40;
     if(markthaendler==null&&sichtbar){markthaendler=GastImSpiel(3);handelskarren=new Handelskarren();haendlerbild=Haendlerbild.Versuche(markthaendler);if(haendlerbild!=null)haendlerbild.Zusatz=pannenhaltung.Pose;}
     if(markthaendler!=null){
       bool erst=!markthaendler.ort.gameObject.activeSelf;
       markthaendler.Zeige(sichtbar);handelskarren?.Zeige(sichtbar);
       if(!sichtbar&&zugBild!=null)zugBild.Zeige(false);if(!sichtbar)HaendlerWagenLesen(f,reise,false,dt);
       if(sichtbar){
         Vector2 vor=reise!=null?f.HandelspositionBei(reise,Mathf.Min(1,reise.Fortschritt+.002f)):pos;
         Vector2 wagen;if(reise!=null&&reise.Weg!=null&&reise.Weg.Count>1){f.KarrenStellung(reise,out wagen,out pos);vor=pos+(pos-wagen);}else wagen=f.HaendlerWagenStandort();
         float richtung=(vor-pos).sqrMagnitude>.00001f?Fahrt.Winkel(vor-pos):0;
         Vector2 vorwaerts=Fahrt.Richtung(richtung);
         if(reise!=null&&(reise.Weg==null||reise.Weg.Count<2))wagen=pos-vorwaerts*1.35f;
         if((pos-wagen).sqrMagnitude>.0001f){richtung=Fahrt.Winkel(pos-wagen);vorwaerts=Fahrt.Richtung(richtung);}
         var seite=new Vector2(vorwaerts.y,-vorwaerts.x)*.78f;
         float boden=f.g.Hoehe(wagen);
         bool kippt=reise!=null&&reise.KarrenBergung>0;if(handelskarren!=null)handelskarren.RadBruch=reise!=null&&reise.Panne==1;handelskarren?.Setze(f.g.Szene(wagen),richtung,f.HandelsFrachtMenge(reise),f.g.Hoehe(wagen-seite)-boden,f.g.Hoehe(wagen+seite)-boden,
            reise==null?0:reise.KarrenBergung>0?reise.KippSeite*1.15f*Mathf.Clamp01(reise.KarrenBergung/3f):reise.KarrenNeigung,reise?.FrachtVersatz??0,f.HandelsFrachtArt(reise),kippt,kippt?0:Atan2(f.g.Hoehe(pos)-(f.g.Hoehe(wagen-seite)+f.g.Hoehe(wagen+seite))*.5f,1.35f),reise?.Tempo??0,erst?0:dt);
         bool tier=reise!=null&&m.zugtier;Vector2 tierOrt=tier?f.HandelspositionBei(reise,Mathf.Min(1,reise.Fortschritt+ZugVoraus/f.HandelswegLaenge(reise))):pos;
         Vector2 tierZiel=tier?f.HandelspositionBei(reise,Mathf.Min(1,reise.Fortschritt+(ZugVoraus+.7f)/f.HandelswegLaenge(reise))):tierOrt;
         Vector2 tierVor=(tierZiel-tierOrt).sqrMagnitude>.0001f?(tierZiel-tierOrt).normalized:vorwaerts;
         float tierWinkel=Fahrt.Winkel(tierVor);if(tier&&reise.Wende!=0){tierOrt=pos+vorwaerts*ZugVoraus;tierVor=vorwaerts;tierWinkel=richtung;}
         // In engen Bögen hält die Deichsel das Tier auf Abstand zum Kasten.
         if(tier){const float weit=1.35f+ZugVoraus-.12f;var ab=tierOrt-wagen;if(ab.sqrMagnitude<weit*weit){tierOrt=wagen+(ab.sqrMagnitude>1f?ab.normalized:vorwaerts)*weit;if((tierZiel-tierOrt).sqrMagnitude<.25f)tierWinkel=Fahrt.Winkel(tierVor=ab.sqrMagnitude>1f?ab.normalized:vorwaerts);}}
         handelskarren?.Anspannen(tier);ZugZeige(f,reise,tierOrt,tierWinkel,t,dt,true);HaendlerWagenLesen(f,reise,true,erst?0:dt);
         if(tier)f.KarrenBegleiten(reise,dt);Vector2 mensch=tier?f.KarrenBegleiter(wagen,vorwaerts):pos+vorwaerts*.45f;
         if(!tier&&reise!=null&&!kippt&&handelskarren!=null&&haendlerbild!=null&&f.g.Bruch){
           var mitteGriff=(handelskarren.Griffhalt(0)+handelskarren.Griffhalt(1))*.5f;
           mensch=Karrenfuss.Standort(f.g,f.Offen,mensch,vorwaerts,new Vector2(mitteGriff.x,-mitteGriff.z));
         }
         float mannBlick=richtung;pannenhaltung.Schritt(f,reise,wagen,vorwaerts,tier,haendlerbild?.Greifanteil??0,ref mensch,ref mannBlick,erst,dt);
         markthaendler.ort.SetPositionAndRotation(f.g.Szene(mensch),Quaternion.Euler(0,-mannBlick*Rad2Deg,0));
         if(reise!=spurRoute){spurRoute=reise;spurRadweg=reise?.Radweg??0;}
         float radDelta=reise!=null?Mathf.Max(0,reise.Radweg-spurRadweg):0;
         if(reise!=null)spurRadweg=reise.Radweg;
         if(radDelta>.001f&&bodenfeld!=null){
           var seit=new Vector2(vorwaerts.y,-vorwaerts.x)*.78f;
           bodenfeld.Spur(1210,f.g.Szene(wagen+seit),radDelta/2.2f,3,1);
           bodenfeld.Spur(1211,f.g.Szene(wagen-seit),radDelta/2.2f,3,1);
         }
         Gastwetter(markthaendler);bool getroffen=reise!=null&&reise.UeberfallPhase==2&&reise.HaendlerSchaden>0&&(f.k.Wacht(reise.Angreifer)?.schlag??0)>0;
         markthaendler.Spiele(getroffen?"react":pannenhaltung.Aktiv?pannenhaltung.Unterwegs?"move":"idle":reise!=null&&(reise.Festgefahren||reise.Bergung||f.HaendlerTut.StartsWith("Flickt")||f.HaendlerTut.StartsWith("Versorgt")||f.HaendlerTut.StartsWith("Zerrt"))?"action":reise!=null&&reise.Tempo>.05f?"move":"idle",t,erst?1:dt);
         haendlerbild?.Nachpose(handelskarren,!tier&&reise!=null&&!getroffen&&!pannenhaltung.Aktiv&&reise.Panne==0,erst,dt);if(haendlerbild!=null)DorfmannBild(Dorfpersonen.Haendler,markthaendler,null,erst?1:dt,reise!=null&&!getroffen);
         if(markthaendler.kopf?.hof!=null&&handelskarren!=null){
           var hof=markthaendler.kopf.hof;var sk=hof.r;
           if(sk.mass.nr.TryGetValue("hand_r",out int hr)&&sk.mass.nr.TryGetValue("hand_l",out int hl)){
             var rechts=hof.figur.TransformPoint(sk.stelle[hr]+sk.drehung[hr]*Hofstaat.Punkt+Vector3.up*sk.hoehe);
             var links=hof.figur.TransformPoint(sk.stelle[hl]+sk.drehung[hl]*Hofstaat.Punkt+Vector3.up*sk.hoehe);
             if(tier){
               var ga=ZugGriff(0);var gb=ZugGriff(1);if((ga-handelskarren.Ansatz(0)).sqrMagnitude>(gb-handelskarren.Ansatz(0)).sqrMagnitude)(ga,gb)=(gb,ga);
               handelskarren.Griffe(ga,gb);
             }else if(haendlerbild!=null)handelskarren.Griffe(haendlerbild.Griff(0),haendlerbild.Griff(1));
             else handelskarren.Griffe(rechts,links);
           }
         }
       }
     }
   }
   z=Figurzeit.Bis("B Haendler",z);DorfmaennerSchluss();z=Figurzeit.Bis("B Koerperformen",z);WeideEimerBilder();Fallenbilder();weltnarbenbild?.Tick();Bauhelferbild(dt);z=Figurzeit.Bis("B Bauhelfer, Fallen",z);
   foreach(var m in f.k.gegner){
      if(f.g.Bruch){
         tiere.TryGetValue(m,out var tier);
         float weit=m.Boss>=0?78f:40f;
         if((m.ort-f.p.ort).sqrMagnitude>weit*weit||m.hp<=0&&m.tot>1.19f){tier?.Zeige(false);continue;}
         bool anfang=tier==null||!tier.ort.gameObject.activeSelf;
         if(tier==null){
            tier=new Jagdtier(m){boden=f.g.Hoehe};tier.Schatten(spiegel);tiere[m]=tier;
         }
         tier.Zeige(true);
         tier.ort.SetPositionAndRotation(f.g.Szene(m.ort),Quaternion.Euler(0,-m.winkel*Rad2Deg,0));
         float sinken=SmoothStep(0,1,InverseLerp(.116f,1.19f,m.tot));
         tier.ort.localScale=Vector3.one*((m.elite?1.19f:1)*Max(.003f,1-sinken*sinken));
         tier.Tick(t,dt,anfang);continue;
      }
      leute.TryGetValue(m,out var a);
      bool fern=Vector2.Distance(m.ort,f.p.ort)>Max(22,spielWeite*1.04f)+m.r||m.hp<=0&&m.tot>1.19f;
      if(fern){a?.Zeige(false);continue;}
      if(a==null){a=GastImSpiel(m.elite?(f.g.Meer||f.g.Muehle?33:18)+m.k/3:(f.g.Meer||f.g.Muehle?21:6)+m.k);leute[m]=a;}
      bool erst=!a.ort.gameObject.activeSelf;
      a.Zeige(true);
      var p=f.g.Szene(m.ort);
      float fall=SmoothStep(0,1,InverseLerp(.116f,1.19f,m.tot));
      float skalierung=(m.elite?1.19f:1)*Max(.003f,1-fall*fall);
      var q=Quaternion.Euler(-fall*78,-m.winkel*Rad2Deg,fall*29);
      a.ort.SetPositionAndRotation(p,q);a.ort.localScale=Vector3.one*skalierung;
      bool treffer=m.treffer>0||m.starr>0||m.tot>0;
      bool aktiv=m.gesang>0||m.schlag>0||m.ritt>0;
      string key=treffer?"react":aktiv?"action":m.bewegt?"move":"idle";
      float zeitpunkt=treffer?.35f+m.tot+Max(0,.177f-m.treffer):aktiv&&m.ansage>0?.23f+1.04f*Clamp01(1-m.gesang/m.ansage)+.94f*Clamp01(1-m.schlag/.327f)*(m.gesang>0?0:1):m.bewegt?m.spur:t+m.id*.717f;
      Gastwetter(a);a.Spiele(key,zeitpunkt,erst?1:dt,!treffer);if(m.Boss<0)a.Haltung(Gegnerlage(f,m),t+m.id*.717f,erst?1:dt);
   }
   if(!f.probe){
     z=Figurzeit.Bis("B Gegner",z);var r=f.geselle;var at=f.g.Szene(f.g.shrines[8].P,f.g.Meer?1.049f:0);
     var kurs=Quaternion.Euler(0,-r.winkel*Rad2Deg,0);
     string art=r.art=="watch"?"idle":r.art=="point"||r.art=="warn"?"signal":"greet";
     float spiel=Max(0,f.k.Seit(r.start));
     if(szene==null)schmiedewacht?.Ratgeberin(f.k.zeit,dt,ref at,ref kurs,ref art,ref spiel); // in Szenen steht sie ruhig an ihrem Platz
     else{schmiedewacht?.RatgeberinHeim();art="idle";spiel=t;}
     ratgeber.ort.SetPositionAndRotation(at,kurs);
     Gastwetter(ratgeber);ratgeber.Spiele(art,spiel,dt);z=Figurzeit.Bis("B Ratgeberin",z);
     schmiedewacht?.Schmied(t,dt);z=Figurzeit.Bis("B Schmied",z);
     schwarm?.Tick(f,dt);z=Figurzeit.Bis("B Schwarm",z);
   }
 }
 void TragWaren(){
   var w=fahrt?.Wirtschaft?.buch;if(warensack==null&&w!=null&&(w.Bestand("spieler","getreide")>0||w.Bestand("spieler","mehl")>0))warensack=new Warensack(held.ort);
   warensack?.Tick(fahrt);
 }
 void InsBild(float dt,bool direkt=false){
   wirtschaftsansicht?.Tick();
   var f=fahrt;
   siedlungsansicht?.Aktualisieren();
   if((f.s.markt==null||f.s.markt.routen.Count==0)&&!f.KarrenSucht)weltstream?.WagenKachelnFreigeben();
   weltstream?.Tick(f.p.ort);
   WegtafelnPflegen(f.k.zeit);
   var uferKurs=Fahrt.Richtung(f.p.winkel);
   Shader.SetGlobalVector("_Schwimmlinie",new Vector4(f.p.ort.x,-f.p.ort.y,f.Wasser.Tauchtiefe,f.Wasser.Mischung*(1f-Mathf.SmoothStep(0f,1f,f.Wasser.Tauchtiefe))));
   Shader.SetGlobalVector("_Schwimmkurs",new Vector4(uferKurs.x,-uferKurs.y,f.Wasser.Phase,f.Wasser.Gleiten));
   zeit=f.k.Bild;
   if(direkt)held.gewebe.Versetzen();
   long w0=Figurzeit.Los();if(dt>0||direkt){if(!weltprobeTemporaer){long z=Figurzeit.Los();if(szene==null)FischSicht(dt,direkt);else FischBildVerstecken();z=Figurzeit.Bis("A Fischer",z);ReitBild(dt,direkt);z=Figurzeit.Bis("A Reiten",z);TragWaren();z=Figurzeit.Bis("A Tragwaren",z);Mitspieler(dt);z=Figurzeit.Bis("A Mitspieler",z);ReitZuegel();GefaehrtenBild(dt);z=Figurzeit.Bis("A Ausbilder und Gruppe",z);MuehlenBild(dt);foreach(var a in Klassentafel.Alle)a.Werk.Bild(this,dt);z=Figurzeit.Bis("A Muehle und Klassen",z);}else MuehlenBild(dt);long y=Figurzeit.Los();Figurzeit.Bis("Alle Figuren",w0);w0=Figurzeit.Los();held.zeichen.klasse.Setze(f.AktiveKampfklasse,Klassenwaffen.Stufe(f.s.Getragen(0)?.rank??1));held.zeichen.Zustand(f.Waffe?.Zustand??1);ZeigHeldin(dt);EigeneLage(dt);Figurzeit.Bis("A Spielfigur",y);}
   jagdruestung?.Tick(f.k.Bild);
   if(!weltprobeTemporaer)DingeTick();
   falkBild?.Tick();falkSatz?.Tick();
   Szenenblick(dt,direkt);
   BlickUebergang(dt,direkt);
   bau.Sicht(spielMitte,cam.transform.position,f.g.Meer,Truhe,f.Offen,direkt?3:dt,zeit,f.e.ringe,f.k.gewonnen,Schulter&&!standbild);
   hausbruch?.Tick(direkt?0:dt,direkt);
   licht.Tick(zeit,spielMitte);Wetterfeld(direkt?0:dt);Bodentick(direkt?0:dt);
   if(!direkt&&dt>0&&f.g.Bruch&&f.AussenBiotop!=null&&szene==null){
      f.AussenBiotop.Tick(dt,bodenRegen,draussen.sonne,draussen.temperatur,draussen.wind);
      f.Gebirgsseen?.Tick(dt,bodenRegen,draussen.sonne);
      if(f.p.unterwegs&&!f.g.weltmodell.GrundOrt(f.p.ort.x,f.p.ort.y).ImBestand)
         f.AussenBiotop.Stoere(f.p.ort.x,f.p.ort.y,dt*(f.Reitet?.08f:.025f));
   }
    if(hain!=null&&f.g.Bruch&&!direkt&&dt>0){
      // Beim Reiten liefert die Heldin schon die Bewegung an der Sattelposition.
      // Freie Tiere haben ihren eigenen Kontakt, auch während der Flucht.
      if(f.k.reittierBekannt&&!f.Reitet&&f.ReitFreiTempo1.sqrMagnitude>.0001f)
         hain.LaubKontakt(f.g.Szene(f.k.reittierOrt),new Vector3(f.ReitFreiTempo1.x,0,-f.ReitFreiTempo1.y),f.k.reittierArt==0?.58f:.66f);
      if(f.k.reittierZweiBekannt&&f.ReitFreiTempo2.sqrMagnitude>.0001f)
         hain.LaubKontakt(f.g.Szene(f.k.reittierOrt2),new Vector3(f.ReitFreiTempo2.x,0,-f.ReitFreiTempo2.y),f.k.reittierArt==0?.66f:.58f);
    }
    hain?.Tick(direkt?0:dt,draussen.wind,bodenRegen,cam);
    brandstoff?.Tick(direkt?0:dt,draussen.wind,draussen.regen,draussen.feuchte,zeit);
   w0=Figurzeit.Bis("A Welt zwischen Figuren und Fauna",w0);talfauna?.Klima(bodenRegen,draussen.wind,draussen.temperatur,draussen.sonne,Wettervorzeichen(45));
   talfauna?.Tick(f,cam,direkt?0:dt);if(szene==null){fundlicht?.Tick(f,cam);erinnerungslicht?.Tick(f,cam);}w0=Figurzeit.Bis("A Fauna",w0);long r0=w0;
   uferleben?.Tick(direkt?0:dt,cam); uferinsekten?.Tick(direkt?0:dt,cam); umwuchs?.Tick(direkt?0:dt,cam);r0=Figurzeit.Bis("R Ufer und Umwuchs",r0);
   klanglaub?.Tick(cam,direkt?0:dt,ton.stumm?0:ton.geraeusch,draussen.wind,bodenRegen);
   dorfstimmen?.Tick(f,cam.transform,dt,ton.stumm?0:ton.dorf,ton.text!=null);
   KlangweltTick(f,direkt?0:dt);r0=Figurzeit.Bis("R Klang",r0);
   if(!Test)hain?.Sicht(cam);
   weltpflanzen?.Sicht(cam);r0=Figurzeit.Bis("R Pflanzen sichten",r0);
   spiegel.Tick();Figurzeit.Bis("R Spiegel",r0);Figurzeit.Bis("A Rest",w0);
 }
 bool Truhe(int i)=>i>=0&&i<fahrt.k.offen.Length&&fahrt.k.offen[i];
}
}
