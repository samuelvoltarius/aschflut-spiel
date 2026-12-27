using UnityEngine;
using System;
using System.IO;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int reisenderProfil=3,schwester=1,schwere,kapitelWahl,stilwahl,volkwahl,artwahl;
 Chronik[] profile;
 readonly string[] ladefehler=new string[6];
 static readonly string[] reiseNamen={"Gezeitenkloster","Sonnenhafen","Glockenbruch","Versunkene Mühle"};
 bool ersetzen,neueFigur;
 partial void AbenteuerFreigegeben(ref bool verfuegbar){verfuegbar=true;startNr=0;}
 void Profile(){
    profile=new Chronik[6];ersetzen=false;
    for(int i=0;i<profile.Length;i++)profile[i]=Spielstand.Lade(i,out ladefehler[i],bruchDemo);
    Waehle(bruchDemo?AktuellesProfil:schwester);
 }
 void Waehle(int i){
    int anzahl=bruchDemo?6:3;
    int slot=((i%anzahl)+anzahl)%anzahl;
    neueFigur=slot>=3;if(neueFigur)reisenderProfil=slot;schwester=neueFigur?1:slot;ersetzen=false;
    var s=profile[slot];schwere=s?.modus??0;
    kapitelWahl=bruchDemo?(s?.gebiet==Muehlenwelt.Id?Muehlenwelt.Id:2):uebung?1:s?.gebiet??0;stilwahl=!string.IsNullOrEmpty(s?.ausruestungsRolle)?Ausruestungsprofile.Stil(s.ausruestungsRolle):s?.stil??0;
    volkwahl=Clamp(s?.herkunft??0,0,Herkunft.Anzahl-1);artwahl=Clamp(s?.art??(bruchDemo?0:-1),-1,Herkunft.ArtAnzahl-1);stilwahl=Clamp(stilwahl,0,3);
 }
 // Startpfad der Reisewahl (Knopf und Eingabetaste): eine neue Reise braucht eine gewählte Art. Eintritt bleibt für Proben und Altstände ungeprüft.
 void Starte(bool fortsetzen){
    if(!fortsetzen&&!uebung&&!Herkunft.ArtGewaehlt(artwahl)){Melde("Wähle zuerst Mensch, Zwerg oder Elf.");return;}
    Eintritt(fortsetzen);
 }
 void Eintritt(bool fortsetzen){
    int profil=AktuellesProfil;
    if(neueFigur&&!FalkBild.Verfuegbar(out string figurFehler)){Melde(figurFehler);return;}
    var s=profile[profil];bool neu=!fortsetzen&&!uebung;
    if(neu&&(s!=null||ladefehler[profil]!=null)){
       if(!ersetzen){ersetzen=true;return;}
       if(!Spielstand.Archiv(profil,out string fehler,bruchDemo)){Melde("Archivierung fehlgeschlagen. "+fehler);return;}
    }
    int seed=(int)((DateTime.UtcNow.Ticks%2147483645)+1);
    var f=new Fahrt(schwester,schwere,kapitelWahl,seed,fortsetzen?s:null,uebung);
    if(!fortsetzen)f.s.modus=schwere;
    f.s.stil=stilwahl;
    if(neueFigur)f.s.figurenId=Reisegesicht.Id(profil);
    if(neu&&gestaltNeu[profil]!=null)f.s.gestalt=gestaltNeu[profil].Kopie();
    if(neu){
      f.s.herkunft=volkwahl;f.s.art=artwahl;
      if(stilwahl<3){
        string[] rollen={Ausruestungsprofile.Magie,Ausruestungsprofile.Bogen,Ausruestungsprofile.Krieger};
        if(!f.RolleWaehlen(rollen[stilwahl])){Melde("Das gewählte Profil konnte nicht angelegt werden.");return;}
      }
      f.Werte(true);f.Sage(Herkunft.Begruessung(volkwahl));
    }
    profile=null;
    Einschiffen(f);if(neu)EntwurfVerwerfen(profil);
    if(neu&&!bruchDemo)Fenster("intro");else if(neu)VorspannZurReise();
 }
 void BruchWahl(){
   float x=(u.w-1264)*.5f,y=(u.h-800)*.5f,rechts=x+800,links=rechts+25;
   var w=Wissen.Buch;
   u.Motiv("vesper",0,0,u.w,u.h,.48f,.5f,1,0x645052);
   u.Verlauf(0,0,u.w,u.h,0x0b0709,.49f,.95f,true);
   u.Stern(x+20,y+28,17);
   u.Rubrik("Glockenbruch     /     Einzelspieler",x+56,y+28);
   u.Wort("Wähle deine Figur",x,y+90,49,Elfen,4);
   u.Wort("Jede Figur hat einen eigenen Spielstand.",x,y+132,16,Text);
   if(u.Knopf("Zurück",x+1128,y+7,136,42)||Gedrueckt(KeyCode.Escape)){
    if(ersetzen)Waehle(AktuellesProfil);else Plan(ZumTitel);return;
   }
   if(Gedrueckt(KeyCode.LeftArrow))Waehle(AktuellesProfil-1);
   if(Gedrueckt(KeyCode.RightArrow))Waehle(AktuellesProfil+1);
   for(int i=0;i<6;i++){
    var p=profile[i];
    int stil=p==null||i==AktuellesProfil?stilwahl:!string.IsNullOrEmpty(p.ausruestungsRolle)?Ausruestungsprofile.Stil(p.ausruestungsRolle):p.stil;
    string status=p!=null?"Stufe "+p.level:ladefehler[i]!=null?"Bitte prüfen":"Neue Reise";
    if(ReiseKarte(i,stil,x+i%3*262,y+164+i/3*183,246,167,i==AktuellesProfil,PlatzName(i),status)||Gedrueckt((KeyCode)((int)KeyCode.Alpha1+i))){
     // Erneuter Klick auf die gewählte Figur setzt Art, Volk und Kampfstil nicht zurück.
     if(i!=AktuellesProfil){Waehle(i);ton.Effekt("tap");}
    }
   }
   int profil=AktuellesProfil;var a=profile[profil];
   bool laden=a!=null&&!ersetzen;
   int volk=laden?a.herkunft:volkwahl;
   string name=PlatzName(profil);
   u.Grund(x,y+534,771,1,Linie,.62f);
   u.Rubrik("Herkunft",x,y+568);
   if(volk>=0)u.Wort(Herkunft.Beiwert(volk),x+175,y+568,16,Gold,0,0,0,1,593);
   else u.Wort("Älterer Spielstand ohne Herkunft",x+175,y+568,16,Grau);
   for(int i=0;i<Herkunft.Anzahl;i++)if(u.Knopf(Herkunft.Namen[i],x+i*262,y+593,246,43,volk==i,!laden||volk==i,1,16))volkwahl=i;
   int art=laden?a.art:artwahl;
   string geschichte=Herkunft.Geschichte(art,volk,stilwahl);
   string gabe=Herkunft.Beiwert(volk);if(gabe.Length>0)geschichte=geschichte.Replace(gabe+".","").Trim();
   // Die Vorgeschichte nennt Art, Volk und Kampfstil und darf die Artknöpfe darunter (ab y+716) nicht berühren.
   int gs=17;while(gs>9&&u.Zeilen(geschichte,766,gs)*gs*1.3f*u.textSkala>56)gs--;
   u.Absatz(geschichte,x,y+652,766,gs,Text,0,1.3f);
   u.Grund(x,y+710,771,1,Linie,.46f);
   for(int i=0;i<Herkunft.ArtAnzahl;i++)if(u.Knopf(Herkunft.Arten[i],x+i*262,y+716,246,36,art==i,!laden||art==i,1,15))artwahl=i;
   string z=ersetzen?"Dein alter Spielstand wird vor dem Start archiviert.":ladefehler[profil]??(laden?$"{name}     ·     Stufe {a.level}     ·     {a.siege} Siege     ·     {a.spielzeit/60:0} Min.":"Mit den Pfeiltasten oder 1 bis 6 die Figur wechseln.");
   u.Wort(z,x,y+774,16,ersetzen||ladefehler[profil]!=null?Rot:Text,0,0,.06f,1,768);
   u.Tafel(rechts,y+84,464,624,.91f);
   u.Rubrik("Kampfstil",links,y+121);
   u.Wort(name,links,y+164,36,Elfen,4,0,0,1,238);
   if(u.Knopf(laden?"Name und Aussehen":"Figur gestalten",links+250,y+143,164,41,gestaltNeu[profil]!=null&&!laden,true,1,14)){int platz=profil;Plan(()=>GestaltOeffnen(platz));return;}
   for(int i=0;i<4;i++){
    bool frei=!laden||string.IsNullOrEmpty(a.ausruestungsRolle)||Ausruestungsprofile.Stil(a.ausruestungsRolle)==i;
    if(ReiseKlassenZeile(i,stilwahl,links,y+201+i*65,414,frei))stilwahl=i;
   }
   string ausblick=stilwahl<3?"Bildvorschau der herstellbaren Rüstung „"+ReiseSetNamen[stilwahl]+"“":"Ohne Vorschau einer Klassenrüstung";
   u.Wort(ausblick,links,y+484,14,Gold,0,0,0,1,414);
   u.Grund(links,y+508,414,1,Linie,.5f);
   u.Rubrik("Schwierigkeit",links,y+541);
   for(int i=0;i<3;i++)if(u.Knopf(w.modes[i].name,links+i*141,y+566,132,44,i==schwere,!laden||schwere==i,1,14))schwere=i;
   u.Absatz(laden?"Deine Reise behält die gewählte Schwierigkeit.":w.modes[schwere].note,links,y+636,409,15,Grau);
   if(laden&&u.Knopf("Neu beginnen",rechts,y+737,186,55)){ersetzen=true;return;}
   if(ersetzen&&u.Knopf("Abbrechen",rechts,y+737,186,55)){Waehle(profil);return;}
   bool alt=ersetzen||laden;
   if(u.Knopf(ersetzen?"Archivieren und starten":laden?"Fortsetzen":"Jagd beginnen",rechts+(alt?200:0),y+737,alt?264:464,55,true,true,4,22)||Gedrueckt(KeyCode.Return))Plan(()=>Starte(laden));
 }
 partial void Wahl(float dt){
   if(eigeneListe){EigeneSeite();return;}
   if(profile==null)Profile();
   if(bruchDemo){BruchWahl();return;}
   var w=Wissen.Buch;
   bool esc=Gedrueckt(KeyCode.Escape);
   if(Gedrueckt(KeyCode.LeftArrow))Waehle(schwester-1);
   if(Gedrueckt(KeyCode.RightArrow))Waehle(schwester+1);
   int profil=AktuellesProfil;var a=profile[profil];var figur=w.cast[schwester];bool laden=a!=null&&!uebung&&!ersetzen;
   float x=(u.w-1264)*.5f,y=(u.h-800)*.5f,mitte=u.w*.5f;
   u.Motiv(kapitelWahl==1?"sunrise":"vesper",0,0,u.w,u.h,.48f,.5f,1,0x584348);
   u.Verlauf(0,0,u.w,u.h,0x0b0709,.52f,.96f,true);
   u.Stern(x+24,y+31,22);
   u.Rubrik(bruchDemo?"Glockenbruch    /    Demo":uebung?"Zollkai    /    Kampfprobe":"Aschflut    /    Die Schwestern",x+72,y+31);
   if(u.Knopf("Zurück",x+1134,y+11,130,40)||esc){
     if(ersetzen)Waehle(schwester);else Plan(ZumTitel);
   }
   u.Wort("Wähle deine Figur",x,y+90,45,Elfen,4);
   for(int i=0;i<3;i++){
     var c=w.cast[i];int farbe=Convert.ToInt32(c.color.Substring(1),16);
     float l=x+i*252,t=y+128;const float b=233,h=541;
     bool aktiv=!neueFigur&&schwester==i,hover=u.Bereich(l,t,b,h);
     var p=profile[i];
     float verschub=aktiv?0:8;
     t+=verschub;
     u.Grund(l-3,t-3,b+6,h+6,Dunkel,.93f);
     u.Ausschnitt(u.Bild("heroines"),l,t,b,b*2,new Rect((i+.006f)/3,.005f,.988f/3,.99f),aktiv?1:hover?.87f:.58f);
     u.Verlauf(l,t+215,b,h-215,0x0b090f,0,.98f,true);
     u.Grund(l,t+435,b,h-435,0x0b090f,.94f);
     u.Verlauf(l,t+307,b,128,0x0b090f,0,.86f,true);
     u.Rahmen(l,t,b,h,aktiv?Gold:hover?Elfen:Linie,aktiv?1:.6f,aktiv?1.7f:1);
     float m=l+b*.5f;
     if(aktiv){u.Stern(m,t,17,Gold);u.Rahmen(l-6,t-6,b+12,h+12,Gold,.43f);}
     u.Wort(c.name,m,t+406,31,aktiv?Elfen:Text,3,1,1.08f,1,b-12);
     u.Wort(c.title,m,t+441,20,farbe,4,1);
     u.Grund(m-52,t+472,104,1,Linie,.67f);u.Raute(m,t+472,3,Gold,1,true);
     u.Rubrik(uebung?"Probe":p==null?"Neue Reise":"Stufe "+p.level,m,t+505,aktiv?Gold:Grau,1,1.68f);
     if(u.Taste(l,t,b,h)||Gedrueckt((KeyCode)((int)KeyCode.Alpha1+i))){if(neueFigur||schwester!=i){Waehle(i);ton.Effekt("tap");}}
   }
   float rechts=x+797,links=rechts+25;
   u.Tafel(rechts,y+128,467,549,.86f);
   u.Rubrik(neueFigur?Reisegesicht.Name(profil)+"   /   Reisender":figur.crystal+"   /   "+figur.trait,links,y+162);
   u.Absatz(neueFigur?Reisegesicht.Chronik(profil):figur.desc,links,y+202,407,17,Elfen);
   u.Grund(links,y+277,416,1,Linie,.56f);
   u.Rubrik(bruchDemo?"Jagdgebiet":uebung?"Gegner":"Kapitel",links,y+306);
   if(bruchDemo){
      u.Wort("Glockenbruch",links,y+345,26,Elfen,4);
      u.Wort("Drei Bestien    ·    Einzelspieler    ·    Eigener Spielstand",links,y+373,14,Grau);
   }else if(uebung)u.Wort("Die Goldschere",links,y+358,26,Elfen,4);
   else for(int i=0;i<2;i++)if(u.Knopf(reiseNamen[i],links+i*214,y+333,201,41,kapitelWahl==i))kapitelWahl=i;
   u.Rubrik("Schwierigkeit",links,y+408);
   for(int i=0;i<3;i++)if(u.Knopf(w.modes[i].name,links+i*141,y+431,134,40,i==schwere,!laden||schwere==i,1,14))schwere=i;
   u.Wort(laden?"Das Profil behält seine Schwierigkeit.":w.modes[schwere].note,links,y+496,14,Grau,0,0,0,1,413);
   u.Rubrik("Kampfstil",links,y+534);
   for(int i=0;i<4;i++)if(u.Knopf(Fahrt.Stile[i],links+(i%2)*214,y+555+(i/2)*49,201,41,stilwahl==i,!laden||string.IsNullOrEmpty(a.ausruestungsRolle)||Ausruestungsprofile.Stil(a.ausruestungsRolle)==i))stilwahl=i;
   // Geladene Profile zeigen nur ihr gespeichertes Volk; Altstände ohne Herkunft (-1) markieren keines.
   int volkAnzeige=laden?a.herkunft:volkwahl;
   if(!uebung)for(int i=0;i<Herkunft.Anzahl;i++)if(u.Knopf(Herkunft.Namen[i],x+i*252,y+690,233,36,volkAnzeige==i,!laden||volkAnzeige==i,1,16))volkwahl=i;
   int artAnzeige=laden?a.art:artwahl;
   if(!uebung)for(int i=0;i<Herkunft.ArtAnzahl;i++)if(u.Knopf(Herkunft.Arten[i],rechts+i*158,y+690,151,36,artAnzeige==i,!laden||artAnzeige==i,1,14))artwahl=i;
   string zeile=ersetzen?"Das bisherige Profil wird archiviert. Eine neue Reise beginnt.":uebung?"Die Probe verändert deine Spielstände nicht.":ladefehler[profil]??(laden?$"{(neueFigur?Reisegesicht.Name(profil):figur.name)}    ·    Stufe {a.level}    ·    {a.siege} Siege    ·    {a.spielzeit/60:0} Min.":"Jede Figur hat einen eigenen Spielstand.");
   if(!uebung&&!ersetzen&&!laden&&ladefehler[profil]==null&&(!laden||a.herkunft>=0))zeile=Herkunft.Geschichte(artAnzeige,volkAnzeige,stilwahl);
   // Die Zeile bricht mehrzeilig um (statt per Wort(limit) zu schrumpfen) und bleibt unter den Volkknöpfen (bis y+726) und neben dem Startknopf (ab x+797).
   int zg=16;while(zg>12&&u.Zeilen(zeile,736,zg)*zg*1.2f>44)zg--;
   u.Absatz(zeile,x,y+744,736,zg,ersetzen?Rot:Text,0,1.2f);
   if(laden&&u.Knopf("Neu beginnen",rechts,y+737,186,55))ersetzen=true;
   if(ersetzen&&u.Knopf("Abbrechen",rechts,y+737,186,55))Waehle(schwester);
   if(u.Knopf(ersetzen?"Archivieren und starten":laden?"Fortsetzen":bruchDemo?"Jagd beginnen":uebung?"An den Zollkai":"Reise beginnen",rechts+201,y+737,266,55,true,true,4,22)||Gedrueckt(KeyCode.Return)){
     Plan(()=>Starte(laden));
   }
 }
}
}
