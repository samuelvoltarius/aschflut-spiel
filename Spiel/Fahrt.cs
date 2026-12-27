using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
[Serializable]public sealed class Wanderin {
 public Vector2 ort,ziel,folgeziel;
 public float puffer;public int signal;
 public float winkel=-.22f,richtung,schritt,tempo,schmerz,schub,ausweg,
   lebenZeit,schild,klassenkraft,huelle,trankzeit,blick,hueter,aktion,bereit,frei,ausklang,insVisier;
 public float hp=1,fokus=1;
 // A committed shield response is saved independently of later class changes.
 public int talentSchildAnzahl;public float talentSchildRadius,talentSchildKraft;public string talentSchildArt;
 public float[] cd=new float[7];
 public int traenke=3,folge,kunst=-1,zielId,stufe,seite=1,danach=-1,wechsel=-1;
 public bool unterwegs,langsam,gesendet;
 // Gruppenrollen (Rollen.cs, Zielwahl.cs). Nur die Abklingzeiten überstehen das Speichern.
 public float[] rollencd=new float[4];
 public float klassenstand=-1; // eigener Vorrat einer Klasse, 0 bis 100; -1 = noch nicht begonnen
 [NonSerialized]public int schuetzling,deckt,rettet=-1,angebotvon;[NonSerialized]public float decktzeit,rettzeit,angebot,angebotzeit;[NonSerialized]public Staerkung staerkung;
 public bool aufgegeben;[NonSerialized]public string sturz;[NonSerialized]public List<Leid> leid;
}
[Serializable]public sealed class Wache {
 public int id,k,zone,farbe,combo,phase,bruch;
 public Erschoepfung.Zustand ausdauer; public float ausdauerTakt;
 public float kerbe;
 public string name;
 public Vector2 ort,heim;
 public float hp,max,kraft,tempo,r,hoch,winkel,alarm,warten,gesang,verlangsamt,starr,
      stoss,rueck,schlag,treffer,schritt,spur,ritt,sprint,schwung,impuls,tot,locken;
 public bool elite,ruf,bewegt,gestuermt,reiz,gebucht;public float ansage;public string titel;
 // Letzter bestätigter Reiz (Sicht, Treffer, Geräusch); fehlt in alten Ständen, dann gilt die Spielfigur selbst.
 public Vector2 reizort;public bool kennt;
 // Aufgegeben bzw. verschont bleibt über das Speichern erhalten; in alten Ständen falsch.
 public bool ergeben,verschont;
 public int stufe; // Stufe nach einer Wiederkehr (Stufentempo.cs), 0 = Stufe der Reise
 // Wanderzug ins Nachbarrevier: "heim" zieht mit, "urheim" bleibt das eigene Revier.
 public bool gast;public Vector2 urheim;
 [NonSerialized]public List<Vector2> zug;[NonSerialized]public bool heimzug,plaetze;[NonSerialized]public Vector2 ruheort,futterort;
 [NonSerialized]public float gastzeit,zugstau,absetzen,droht,weicht;
 [NonSerialized]public Tat tat;[NonSerialized]public Vector2 tatziel;[NonSerialized]public uint los;[NonSerialized]public int seite;
 [NonSerialized]public float tatzeit,verdacht,rufzeit,flucht,scheu,wut,schutz,fest,abwehr,abwehrpause,enge,gnade;
 [NonSerialized]public bool geflohen,angeschlagen;
 // Zielwahl nach Bedrohung (Zielwahl.cs): Platz 0 Spielfigur, 1 bis 4 Gefährten.
 [NonSerialized]public float[] hass;[NonSerialized]public int opfer,zwang;[NonSerialized]public float zwangzeit,fessel,leidpause;[NonSerialized]public float bloesse,bloesszeit,schwaeche,schwachzeit,faehrte,faehrtezeit;
 // Gruppengegner (Gruppengegner.cs): 0 gewöhnlich, 1 Helfer, 2 Anführer; fehlt in alten Ständen und ist dann 0.
 public int gruppe;public float wucht;public bool horn;[NonSerialized]public float kampfzeit,hiebzeit,wogezeit,urteilzeit;[NonSerialized]public bool brechbar,urteil;
 // Zahl der Tätigkeiten seit der letzten Mahlzeit und der letzten Rast.
 [NonSerialized]public int ohneFutter,ohneRast;
 public int Boss=>k-9;
}
[Serializable]public class Zeichen {
 public int wer,c;
 public string form,art;
 public Vector2 ort;
 public float zeit,dauer,schaden,r=1,innen,winkel,breit=1,lang=5,bogen=1,tempo,flug,takt;
 public bool flut;
 public bool Trifft(Vector2 p,float radius=0){
    var d=p-ort;float a=Vector2.Dot(d,Fahrt.Richtung(winkel));
    if(form=="line")return a>=-radius&&a<=lang+radius&&Abs(d.x*Cos(winkel)-d.y*Sin(winkel))<=breit+radius;
    float l=d.magnitude;
    if(l>r+radius||l<innen-radius)return false;
    return form!="arc"||l<=radius||a>l*Cos(Min(PI,bogen+radius/Max(.35f,l)));
 }
}
[Serializable]public class Funke {
 public Vector2 ort,richtung,quelle;
 public float flug,ziel;public bool pfeil;
 public float kraft,tempo,hoehe,anfang,alter,ende,r;
 public int c,wer,dritte,von; // von: Platz des Gefährten, 0 = Spielfigur
 public bool feind,teil,durch;
 public List<int> getroffen=new List<int>();
}
[Serializable]public class Ruf {
 public Vector2 ort;
 public string art;
 public float nach,r,kraft;public bool ende;
}
[Serializable]public class Erinnerung {
 public bool[] geloest=new bool[3];
 public int runde,samen,preis=-1,verfolge=-1,besuche,erkannt;
 public int[] A,B,ringe;
 // Stufen der drei Glockenbruch-Aufträge; fehlt in alten Profilen (dann nullgefüllt).
 public int[] auftrag=new int[3];
 public List<int> folge=new List<int>();
 public int Anzahl=>(geloest[0]?1:0)+(geloest[1]?1:0)+(geloest[2]?1:0);
 public int[] Melodie=>runde==0?A:B;
 public void Beginn(int flut,int held,bool meer){
   long seed=47598+held*6152+flut*1247;
   int Wurf(int n)=>(int)(((seed=seed*16807%2147483647)/2147483647.0)*n);
   A=new[]{0,1,2};
   for(int i=2;i>=1;i--){int j=Wurf(i+1);int v=A[i];A[i]=A[j];A[j]=v;}
   B=new[]{A[0],A[2],A[1],A[1],A[0]};
   int b=Wurf(3)+1,c=Wurf(3)+1,d=Wurf(3)+1;ringe=new[]{b,(b+c)%4,(c+d)%4};
   if(meer){A=new[]{7+flut%2};B=new[]{11+flut%2};ringe=new[]{1,1,0};}
 }
}
[Serializable]public sealed partial class Kapitel {
 public int id,flut,anfang,blick,anker,nummer=1;
 public float zeit,best,gefahr,finale,heimkehr;
 public bool[] offen,tot=new bool[3],gesehen;
 public bool gewonnen;
 public int vertrag,entscheidung,lesezeichen;
 // Z58: eigene Kartenmarken und gewählter Heimort (0 Altar, 1 Herberge). Fehlen in alten Profilen.
 public List<Kartenmarke> marken=new List<Kartenmarke>();public int heimort;
 public float[] nachwuchs;
 public float[] hausschaeden=new float[3];
 public int fundorte; // Bitmaske, siehe Fundorte.cs; fehlt in alten Profilen
 public int ernten,werk,uferArten; // bits: Schilf, Segge, Rotfeder
 // 0 = Glockenbruch bis 0.9.0 (20 Zonen), 1 = erweitertes Gelände (32 Zonen). Fehlt in alten Profilen.
 // Fall state persists across pause/save; absence in old profiles means grounded.
 public bool sturzAktiv; public float sturzY,sturzV,sturzStart,sturzX,sturzZ;
 public int welt;
 // Position des eigenen Reittiers; bei alten Ständen wird sie einmal angelegt.
 public Erschoepfung.Zustand reitKraft, reitKraft2;
 public bool reittierBekannt, reittierBesetzt, reittierZweiBekannt; public Vector2 reittierOrt, reittierOrt2; public float reittierWinkel, reittierWinkel2, reittierNass, reittierNass2, reittierErschoepfung, reittierErschoepfung2; public int reittierArt;
 [NonSerialized]public bool umgezogen;
 // Packed ground weather of the Glockenbruch. Absent in older profiles.
 public string bodenwetter,aussenbiotop,gebirgsseen,karst;
 // Kompakter Tierstand der Talfauna je stabiler Kennung (TalfaunaStand.cs). Fehlt in alten Profilen.
 public string talfauna;
 // 0: Altstand/voll, 1..1001: gespeicherter Luftanteil.
 public int wasserluft; public bool wassererschoepft;
 public Erinnerung erinnerung=new Erinnerung();
 public Wanderin frau;
 public List<Wache> gegner=new List<Wache>();
 public List<Lose> beute=new List<Lose>();
 public List<Zeichen> zeichen=new List<Zeichen>(),reste=new List<Zeichen>();
 public List<Funke> strahlen=new List<Funke>();
 public List<Ruf> warten=new List<Ruf>();
 public int Schluessel=>(tot[0]?1:0)+(tot[1]?1:0);
 public Wache Wacht(int nummer){foreach(var q in gegner)if(q.id==nummer)return q;return null;}
 public Wache Boss{get{foreach(var m in gegner)if(m.Boss>=0&&m.alarm>0&&m.hp>0)return m;return null;}}
}
public partial class Fahrt {
 public struct Impuls {
   public string art,text;public int c,id;
   public Vector2 p,q;public float r,hoehe,trefflage;
 }
 public readonly List<Impuls> ausgabe=new List<Impuls>(32);
 public readonly List<Vector2> route=new List<Vector2>();
 public int schritt=-1;
 public Action<Vector2,float,float> Brandfunke;
 public float letzteMeldung=-10;
 public static Vector2 Richtung(float a)=>new Vector2(Sin(a),Cos(a));
 public static float Winkel(Vector2 v)=>Atan2(v.x,v.y);
 public static float Abstand(float a,float b)=>Atan2(Sin(b-a),Cos(b-a));
  public void Anstoss(string art,Vector2 punkt,int c=0xffd385,int id=0,string text=null,float r=1,Vector2? ziel=null,float hoehe=0,float trefflage=0){
     // Jagdwerkbank: jeder besiegte Gegner im Bruch bucht seine Artwerkstoffe.
     if(art=="warp")SturzAbbruch();
     if(art=="kill"&&g!=null&&g.Bruch)JagdBeute(id);
     ausgabe.Add(new Impuls{art=art,p=punkt,c=c,id=id,r=r,q=ziel??punkt,text=text,hoehe=hoehe,trefflage=trefflage});
  }
 public bool Sage(string text){
   if(k.zeit-letzteMeldung>.46f){Anstoss("info",p.ort,text:text);letzteMeldung=k.zeit;}return false;
 }
 public WeltBiotop AussenBiotop {get;private set;}
 public WeltSeen Gebirgsseen {get;private set;}
 public bool SeeSpeicherOk {get;private set;}
 public Fahrt(int hero,int modus,int gebiet,int seed=63533777,Chronik stand=null,bool duell=false){
   probe=duell;
   s=stand??new Chronik{hero=hero,modus=modus,seed=Clamp(seed,1,2147483646)};Stufentempo.Anpassen(s);
   FolgenLaden();FolgenStammRegeln();
   if(s.wegstaemme==null)s.wegstaemme=new List<Wegstamm>();
   if(s.weltsaat<=0)s.weltsaat=s.seed;
   if(s.gemeinschaft==null)s.gemeinschaft=new Gemeinschaft();
   s.gemeinschaft.Sicher();s.gemeinschaft.SpielerAnlegen(s.hero,"Reisende "+(s.hero+1));
   Reise(gebiet);
   if(stand==null)foreach(int i in new[]{0,2}){
     var a=Wuerfle(i,0,s.hero);s.besitz.Add(a);s.aktiv[i]=a.id;
   }
   if(probe)Duell();
   Werte(stand==null);WirtschaftVerbinden();
   Wasser.Anbinden(this);
 }
 public Wache Stelle(int nummer,Vector2 position,int zone,bool elite=false,bool ruf=false){
   var d=g.monsters[nummer];int boss=nummer-9;
   double mod=(1+.168*k.anfang)*(1+.48*k.flut+.024*k.flut*k.flut)*(elite?2.45:1)*(ruf?.66:1)*Modus.vitality;
   double faktor=boss==2?7.34:boss>=0?6.31:elite?3.47:zone==5||zone==6?4.14:ruf?2.36:2.61;
   int hp=Fund.Rund(d.hp*mod*faktor);
   float mass=elite?1.19f:1;
   position=g.Nahe(position,d.radius*mass+.003f,true,g.zones[zone].P);
   var m=new Wache{id=k.nummer++,k=nummer,name=elite?g.elites[nummer/3]:d.name,zone=zone,elite=elite,ruf=ruf,
     r=d.radius*mass,hoch=d.top*mass,farbe=d.c,hp=hp,max=hp,heim=position,ort=position,winkel=Winkel(p.ort-position),
     kraft=(float)(d.damage*(1+.106*k.anfang)*(boss>=0?1.57:1.04)*(1+.226*k.flut)*(elite?1.29:1)*Modus.damage),
     tempo=d.speed*(elite?1.12f:1),warten=.32f+s.Los()*.58f};
   k.gegner.Add(m);return m;
 }
 void Neu(int flut,int anfang,float best){
    k=new Kapitel{id=g.id,flut=flut,anfang=anfang,best=best,offen=new bool[g.shrines.Length],
       gesehen=new bool[g.zones.Length],frau=new Wanderin{ort=g.altar.P,winkel=g.Bruch?PI:PI+.22f},nachwuchs=g.Bruch?new float[g.shrines.Length]:null,
       welt=g.Bruch&&g.zones.Length>=Gebietswechsel.ZonenNeu?Gebietswechsel.Welt:0};
    g.Fangnetze(k.offen);k.gesehen[0]=true;k.erinnerung.Beginn(flut,s.hero,g.Meer);
    foreach(var a in g.spawn)Stelle(a.k,a.P,a.zone,a.elite);
    if(g.Muehle)MuehleBesetzen();
    s.reisen.Add(k);Werte(true);
 }
 partial void Ankunft();
 public void Reise(int id){
   bool hatteReise=k!=null;float vorherigeTranksperre=hatteReise?p.trankzeit:0;
   if(k!=null&&s.gebiet!=id)SturzAbbruch();
   if(probe)id=1;
   s.gebiet=id;g=Gebiet.Lade(id);g.bruecke=null;WegleuteSichern();wegleute=null;SchneiderSichern();schneider=null;if(g.Bruch){g.wegstaemme=s.wegstaemme;g.baumbrueche=s.baumbrueche;g.hausbau=s.hausbau!=null&&s.hausbau.Count==HausAnzahl?s.hausbau:null;}if(g.Bruch){if(s.weltsaat<=0)s.weltsaat=s.seed;g.strasse=new Strassenbau();g.weltmodell=new Weltmodell(g,s.weltsaat,Biotop);var trasse=g.strasse;g.weltmodell.TerrainAnpassung=(x,z,h)=>trasse.Hoehe(new Vector2((float)x,(float)z),(float)h);}Siedlungen.Anwenden(this);Karstzugang.Anbinden(g,s.weltsaat);buch=Daten.Lese<Geschichten>("Geschichten"+id);
   // Bereits die Wiederherstellung eines besetzten Reittiers braucht den Pegel.
   ReitWassertiefe=q=>Wasserreise.Tiefe(g,q);
   if(g.Muehle)g.hochwasser=MuehleHochwasser;
   k=s.Reise(id);Gebirgsseen=null;SeeSpeicherOk=true;if(g.Bruch){var seen=new WeltSeen(g.weltmodell,s.weltsaat);g.weltmodell.Seen=seen;var baeche=new WeltBaeche(g.weltmodell,seen);SeeSpeicherOk=k==null||seen.Laden(k.gebirgsseen);if(SeeSpeicherOk){Gebirgsseen=seen;g.weltmodell.Baeche=baeche;}else{g.weltmodell.Seen=null;Ablauf.Log("Gebirgsseen nicht lesbar; gespeicherte Daten bleiben erhalten.");}}ausgabe.Clear();Stopp();Sprung.Beenden("Gebiet",true);letzteMeldung=-10;
   bool neuReise=k==null;
   if(neuReise)Neu(0,Max(0,s.level-1),0);
   if(hatteReise)p.trankzeit=vorherigeTranksperre;
   if(!neuReise){
     // Alte Glockenbruch-Stände ziehen erst um, wenn das erweiterte Gelände wirklich geladen ist.
     if(g.Bruch&&g.zones.Length>=Gebietswechsel.ZonenNeu)Gebietswechsel.Umziehen(s);
     g.Fangnetze(k.offen);p.unterwegs=false;p.hueter=Max(p.hueter,1);
     if(!g.Frei(p.ort,.34f,Offen,true)){
        p.ort=g.Nahe(p.ort,.342f,Offen,g.altar.P,wasser:true);
        if(!g.Frei(p.ort,.34f,Offen,true))p.ort=g.altar.P;
     }
     if(g.Bruch&&k.reittierBesetzt){
       if(!ReitAbsteigen()){
          var ufer=g.Nahe(k.reittierOrt+Richtung(k.reittierWinkel+PI*.5f)*1.8f,.36f,Offen,g.altar.P);
          p.ort=g.Frei(ufer,.36f,Offen)&&ReitWassertiefe(ufer)<=.25f?ufer:g.altar.P;
       }
       k.reittierBesetzt=false;
     }
     foreach(var m in k.gegner){
       m.heim=g.Nahe(m.heim,m.r,true,g.zones[m.zone].P);
       if(m.hp>0)m.ort=g.Nahe(m.ort,m.r,true,m.heim);
     }
     foreach(var fund in k.beute)fund.ort=g.Nahe(fund.ort,.243f,true,p.ort);
     Gebietswechsel.Absichern(this);
     if(p.hp<=0)ImLiegenGeladen();else Werte();
   }
   AussenBiotop=null;
   if(g.Bruch){
     var bio=new WeltBiotop();
     if(string.IsNullOrEmpty(k.aussenbiotop)||bio.Laden(k.aussenbiotop)){AussenBiotop=bio;g.weltmodell.Dynamik=bio;}
     else Ablauf.Log("Außenbiotop nicht lesbar; gespeicherte Daten bleiben erhalten.");
   }
   Ankunft();FischNachReise();GruppeSammeln(false);
   Wasser.AusKapitel(k);
   EigeneKraft.atem=1f-Wasser.LuftAnteil;
 }
 public void Duell(){
   var z=g.zones[2];s.level=5;
   k.gegner.Clear();k.beute.Clear();k.strahlen.Clear();k.warten.Clear();k.zeichen.Clear();k.reste.Clear();
   k.frau=new Wanderin{ort=z.P+new Vector2(-1,4.15f),winkel=PI,hueter=1};
   var a=Stelle(9,z.P+new Vector2(.48f,-3.48f),2);a.alarm=4;a.warten=1.22f;
   k.anker=2;k.gesehen[2]=true;k.tot=new bool[3];k.zeit=0;k.gefahr=0;
   Stopp();Sprung.Beenden("Duell",true);Werte(true);
 }
 public void Zurueck(Vector2? ziel=null){
    k.frau=new Wanderin{ort=ziel??g.altar.P,hueter=2.33f};
    k.zeichen.Clear();k.warten.Clear();k.strahlen.Clear();k.reste.Clear();
    Stopp();Sprung.Beenden("Warp",true);k.gefahr=k.heimkehr=0;Werte(true);GruppeSammeln(true);
    foreach(var m in k.gegner)if(m.hp>0){
      if(m.ruf){m.hp=0;continue;}
      m.ort=m.heim;m.hp=m.max;m.alarm=m.starr=m.verlangsamt=m.stoss=m.treffer=m.ritt=m.gesang=0;m.kennt=false;
      m.combo=m.phase=0;m.warten=.51f;m.hass=null;m.opfer=0;m.zwangzeit=m.fessel=0;m.bloesse=m.bloesszeit=m.schwaeche=m.schwachzeit=m.faehrte=m.faehrtezeit=0;m.urteil=m.brechbar=false;
    }
    Anstoss("warp",p.ort);
 }
 public bool Naechste(){
    if(!k.gewonnen||probe)return false;
    foreach(var l in k.beute)if(l.teil.rank>=4)return Sage("Nimm zuerst die legendäre Beute mit.");
    s.reisen.Remove(k);Stopp();Sprung.Beenden("Warp",true);Neu(k.flut+1,k.anfang,k.best);
    p.hueter=1.7f;letzteMeldung=-10;Ankunft();Anstoss("warp",p.ort);return true;
 }
 public void Stopp(){route.Clear();schritt=-1;}
 public bool Weg(Vector2 ziel,int auftrag=-1){
    Stopp();
    if(!g.suche.Finde(p.ort,ziel,Offen,route))return Sage("Kein freier Weg. Prüfe die Karte mit "+TasteKarte+".");
    schritt=auftrag;Anstoss("path",route[route.Count-1],r:.54f);return true;
 }
}
}
