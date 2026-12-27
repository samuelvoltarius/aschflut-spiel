using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Sprung der Reise (Alt links) und weiche Gangwechsel. Der Zustand ist flüchtig, nicht im Spielstand,
// und läuft im 60-Hz-Takt der Fahrt. Ablauf: Ansatz (Hocke) -> Flug (Bahn aus dem Lastpfad) -> Landung
// (schnell bremsen, langsam aufrichten) -> Boden. Die Zeiten stammen aus dem Atelier-Clip "sprung".
public sealed class Sprungreise {
 public enum Stufe {Boden,Ansatz,Flug,Landung}
 // Anfang: Clipzeit, ab der die Hocke beginnt (der Lastpfad rechnet erst ab .154 s).
 // Loesung: früheste Landezeit, zu der Eingabe das Aufrichten abkürzt. Auslauf: Überblendung zurück in den Gang.
 public const float Anfang=.16f,Loesung=.46f,Sperre=.22f,Auslauf=.3f,Puffer=.24f;
 // Fallhöhe gegen den lokalen Boden (Abflug minus Landung) macht die Landung härter: längerer Aufprall, späteres Lösen.
 // Fall ab FallVoll gilt als volle Härte; die Dauer wird getrennt von der Beugung der Pose geführt.
 public const float Aufprall=.24f,FallVoll=1.2f;
 public float fall,hart;
 public float AufprallEnde=>Lerp(Aufprall,.36f,hart);
 public float LoesungEnde=>Lerp(Loesung,.62f,hart);
 public Stufe stufe;
 public float zeit,ansatz,erholung,klip=2.95f,luft,hub,hubMax,strecke,vAbflug,winkel,wunsch,pause,nachlauf;
 public Vector2 v,start,abflug,ende;
 // Gewollter Kurs im Sprung: wie v geführt, aber ohne das Abgleiten an Hindernissen. Nur er dreht den Körper.
 public Vector2 kurs;
 public int anzahl;
 public bool blockiert,neu;
 public string abbruch="",letzte="noch keiner";
 public Kapitel kapitel;
 public Wanderin frau;
 public Vector2 ort;
 public bool bekannt;
 public bool Aktiv=>stufe!=Stufe.Boden;
 public bool InLuft=>stufe==Stufe.Flug;
 // Echtzeit im Clip: Ansatz gerafft von Anfang bis Absprung, danach 1:1 (Flug = Lastpfad.Flug, Landung ab Lastpfad.An).
 public float Posezeit=>stufe==Stufe.Ansatz?Lerp(Anfang,Lastpfad.Ab,Clamp01(zeit/Max(.01f,ansatz))):
                        stufe==Stufe.Flug?Lastpfad.Ab+zeit:Lastpfad.An+zeit;
 // Vom Ansatz bis zum Ende des Aufpralls gilt der Kurs, danach und am Boden wieder die Laufrichtung.
 public float Blick(float bisher,float laufrichtung)=>
    stufe==Stufe.Boden||stufe==Stufe.Landung&&zeit>=AufprallEnde?laufrichtung:
    kurs.sqrMagnitude>.0016f?Fahrt.Winkel(kurs):bisher;
 public void Wunsch(){wunsch=Puffer;}
 public void Vergessen(){wunsch=0;}
 public void Beenden(string grund,bool hart=false){
    if(stufe!=Stufe.Boden){
       abbruch=grund;
       letzte=$"#{anzahl} {grund} · Ansatz {ansatz:F2} s · Luft {luft:F2} s · Hub {hubMax:F2} m · Strecke {strecke:F2} u · Abflug {vAbflug:F2} u/s"+(blockiert?" · Wand":"");
       neu=true;stufe=Stufe.Boden;zeit=0;pause=Sperre;nachlauf=hart?0:Auslauf;hub=0;
       if(Ablauf.Test||Ablauf.Flag("--sprungdiagnose"))Ablauf.Log("Sprung "+letzte);
    }
    if(hart){v=Vector2.zero;wunsch=0;}
 }
 public string Diagnose{get{
    string name=stufe==Stufe.Boden?"Boden":stufe==Stufe.Ansatz?"Ansatz":stufe==Stufe.Flug?"Flug":"Landung";
    return $"Sprung {name} · Phase {zeit:F2} s · Pose {(Aktiv?Posezeit:0):F3} s · Hub {hub:F2}/{hubMax:F2} m · Luft {luft:F2}/{Lastpfad.Flug:F2} s · "+
           $"v {v.magnitude:F2} u/s · Strecke {strecke:F2} u · Wunsch {wunsch:F2} s · Sperre {pause:F2} s · Zähler {anzahl} · letzter: {letzte}";
 }}
}
public partial class Fahrt {
 public readonly Sprungreise Sprung=new Sprungreise();
 const float Grundtempo=6.12f,Gehtempo=1.746f;
 // Ersetzt Tick im Reisetakt. Tick bewegt mit voller Geschwindigkeit entlang "lauf"; hier wird die
 // Geschwindigkeit als Vektor geführt (Anfahren, Bremsen, Wenden, Luft) und Tick bekommt sie als lauf + Tempo.
 // Wegfahrten und Ausweichen laufen unverändert durch Tick, ihr echtes Tempo wird nur mitgemessen.
 public void Reisetick(float dt,Vector2 lauf,bool langsam,bool haupt,bool zweit,Vector2? ziel,int nummer){
   if(dt<=0)return;
   SturzRuhe(dt);
   // Stoßzeit im Reisetakt führen; gilt für jede Bewegungsart, Reiten und Sturz lesen TrefferTempo bewusst nicht.
   if(TrefferFuehren!=null)TrefferTempo=TrefferFuehren(dt,KraftMuede);
   if(FaehrtMit&&MitfahrtSchritt(dt))return;
   if(FischSpielerImBoot){FischSpielerTick(dt,lauf,langsam,haupt,zweit,ziel,nummer);return;}
   var sp=Sprung;
   // Auch Reittakte binden die Sprungreferenz an das aktuelle Kapitel.
   // Sonst verwirft der erste Fußtakt nach dem Absteigen eine neue Alt-Eingabe.
   if(sp.kapitel!=k||sp.frau!=p){sp.Beenden("Gebiet",true);sp.kapitel=k;sp.frau=p;sp.bekannt=false;}
   if(Reitet){KraftFigur(dt,.2f,lauf);SturzAbbruch();ReitSchritt(dt,lauf,langsam);sp.ort=p.ort;sp.bekannt=true;return;}
   if(k.sturzAktiv){KraftFigur(dt,.15f,lauf);SturzSchritt(dt,lauf);sp.ort=p.ort;sp.bekannt=true;return;}
   Wasser.Tick(g,p.ort,dt,TauchEingabe,lauf.sqrMagnitude>.0001f);
   if(Wasser.Schwimmt){
      if(sp.Aktiv)sp.Beenden("Wasser",true);
      sp.wunsch=0;p.schub=0;haupt=zweit=false;
   }
   if(p.hp<=0){sp.Beenden("Tod",true);Tick(dt,lauf,langsam,haupt,zweit,ziel,nummer);return;}
   if(sp.bekannt&&(p.ort-sp.ort).sqrMagnitude>1f)sp.Beenden("Warp",true);
   sp.wunsch=Max(0,sp.wunsch-dt);sp.pause=Max(0,sp.pause-dt);sp.nachlauf=Max(0,sp.nachlauf-dt);
   if(p.schub>0&&sp.Aktiv)sp.Beenden("Ausweichen");
   // Intent against a wall is not travelled effort; the first moving frame is free.
   float akt=p.schub>0?1.4f:(p.unterwegs&&(lauf.sqrMagnitude>.00001f||route.Count>0))?(langsam?.65f:.92f):0;
   KraftFigur(dt,akt,lauf);
   float kraftTempo=Erschoepfung.Tempo(EigeneKraft,k.gefahr>0)*TrefferTempo*TrittTempo;
   float wat=1-.52f*Clamp01((Wasser.TiefeAktuell-.15f)/.8f);
   float vmax=(Wasser.Schwimmt?1.65f:(langsam?Gehtempo:fx.tempo)*wat)*kraftTempo;
   bool manuell=lauf.sqrMagnitude>.00001f;
   if(manuell)Stopp();
   var eingabe=lauf;
   // Die Annäherung des Schwertstils zählt wie Tasteneingabe (gleiche Bedingung wie in Tick).
   if(!manuell&&route.Count==0&&p.schub<=0&&s.stil==2&&(haupt||zweit)&&nummer>0){
     var m=k.Wacht(nummer);
     if(m!=null&&m.hp>0){
       float d=Vector2.Distance(p.ort,m.ort);
       if(d>m.r+1.79f&&d<13)eingabe=m.ort-p.ort;
     }
   }
   bool will=eingabe.sqrMagnitude>.00001f;
   if(!SturzSichtbar&&!Wasser.Schwimmt&&sp.stufe==Sprungreise.Stufe.Boden&&sp.wunsch>0&&sp.pause<=0&&p.schub<=0&&k.finale<=0&&g.Frei(p.ort,.34f,Offen,true)){
      bool ueber=UeberBeginnen(eingabe,will);Absprung(eingabe,will,vmax);
      if(ueber){sp.v=sp.kurs=Vector2.zero;sp.winkel=p.winkel=p.richtung=Winkel(Ueber.ziel-Ueber.von);}
   }
   Phasen(dt,will||route.Count>0||haupt||zweit);
   // Im Sprung gilt kein Klickweg: er würde Schwung und Luftsteuerung überstimmen.
   if(sp.Aktiv&&route.Count>0)Stopp();
   var vor=p.ort;float bodenVor=g.Hoehe(vor);int sturzVersion=SturzAbbruchVersion;
   if(p.schub>0||route.Count>0){
     float basisTempo=fx.tempo;
     try{if(p.schub<=0)fx.tempo=basisTempo*kraftTempo;Tick(dt,lauf,langsam,haupt,zweit,ziel,nummer);}
     finally{fx.tempo=basisTempo;}
     sp.v=p.schub>0?Vector2.zero:Vector2.ClampMagnitude((p.ort-vor)/dt,vmax);
   }else Bewege(dt,eingabe,will,langsam,vmax,haupt,zweit,ziel,nummer);
   UeberSchritt();TrittTakt(dt,vor,langsam);
   if(sp.Aktiv)sp.strecke+=Vector2.Distance(vor,p.ort);
   else if(p.hp>0&&!Wasser.Schwimmt&&sturzVersion==SturzAbbruchVersion)SturzKante(vor,bodenVor,dt);
   sp.ort=p.ort;sp.bekannt=true;
 }
 void Absprung(Vector2 eingabe,bool will,float vmax){
   var sp=Sprung;
   var richtung=will?eingabe:sp.v.sqrMagnitude>.25f?sp.v:Richtung(p.winkel);
   sp.stufe=Sprungreise.Stufe.Ansatz;sp.zeit=0;
   // Aus dem Lauf braucht der Absprung weniger Hocke als aus dem Stand.
   sp.ansatz=Lerp(.38f,.27f,Clamp01(sp.v.magnitude/Max(.1f,vmax)));
   sp.winkel=Winkel(richtung);sp.start=sp.abflug=p.ort;sp.kurs=sp.v;
   sp.luft=sp.hub=sp.hubMax=sp.strecke=sp.vAbflug=sp.fall=sp.hart=0;sp.blockiert=false;sp.abbruch="";
   sp.anzahl++;sp.wunsch=0;
   if(p.blick<=0)p.winkel=p.richtung=sp.winkel;
   k.heimkehr=0;Stopp();
 }
 void Phasen(float dt,bool absicht){
   var sp=Sprung;
   switch(sp.stufe){
     case Sprungreise.Stufe.Ansatz:
       sp.zeit+=dt;
       if(sp.zeit>=sp.ansatz){
         sp.zeit-=sp.ansatz;sp.stufe=Sprungreise.Stufe.Flug;
         sp.vAbflug=sp.v.magnitude;sp.abflug=p.ort;sp.luft=sp.zeit;
       }
       break;
     case Sprungreise.Stufe.Flug:
       sp.zeit+=dt;sp.luft+=dt;
       if(sp.zeit>=Lastpfad.Flug){
         sp.luft-=sp.zeit-Lastpfad.Flug;sp.zeit-=Lastpfad.Flug;
         sp.stufe=Sprungreise.Stufe.Landung;sp.ende=p.ort;
         sp.erholung=Clamp(sp.klip-Lastpfad.An-.06f,.7f,1.15f);
         // Bahn und Kollision laufen im selben Gehe-Raster; das hier fängt nur eine Verdrängung durch Gegner ab.
         if(!g.Frei(p.ort,.34f,Offen,true))p.ort=g.Nahe(p.ort,.342f,Offen,sp.abflug,wasser:true);
         sp.fall=Max(0,g.Hoehe(sp.abflug)-g.Hoehe(p.ort));
         sp.hart=Clamp01(sp.fall/Sprungreise.FallVoll);
         SturzSprungLandung(sp.fall,sp.v);
       }
       break;
     case Sprungreise.Stufe.Landung:
       sp.zeit+=dt;
       if(sp.zeit>=sp.erholung)sp.Beenden("Landung");
       else if(sp.zeit>=sp.LoesungEnde&&(absicht||p.kunst>=0))sp.Beenden("Landung, frühe Lösung");
       break;
   }
 }
 void Bewege(float dt,Vector2 eingabe,bool will,bool langsam,float vmax,bool haupt,bool zweit,Vector2? ziel,int nummer){
   var sp=Sprung;
   Vector2 vz=will?eingabe.normalized*vmax:Vector2.zero;
   float v0=sp.v.magnitude;
   float beschl=Grundtempo/.13f,brems=Grundtempo/.17f,wende=Grundtempo/.1f;
   // Anfahren weich, Bremsen kurz, Umkehr bremst zuerst auf Null (der Vektor läuft durch den Ursprung).
   float Bodenrate(){
     if(vz.sqrMagnitude<.0004f)return brems;
     if(v0>.2f&&Vector2.Dot(sp.v,vz)<0)return wende;
     if(vz.magnitude<v0)return brems;
     return beschl*(.6f+.4f*Clamp01(v0/(.35f*vmax)));
   }
   float rate;
   switch(sp.stufe){
     case Sprungreise.Stufe.Flug:
       // Schwung bleibt; Eingabe lenkt nur träge und höchstens bis zum Abflugtempo.
       vz=will?vz*Lerp(.6f,1,Clamp01(sp.vAbflug/Max(.1f,vmax))):sp.v;
       rate=Grundtempo*1.1f;break;
     case Sprungreise.Stufe.Ansatz:
       // Ohne Eingabe trägt der Lauf in die Hocke hinein; mit Eingabe wird leicht gedrosselt.
       vz=will?vz*.9f:sp.v;rate=Bodenrate();break;
     case Sprungreise.Stufe.Landung:
       if(sp.zeit<sp.AufprallEnde){
         // Aufprall: der Schwung wird in der Hocke gefangen; die Füße bleiben stehen statt über den Boden zu gleiten.
         vz=Vector2.zero;rate=Grundtempo/.12f;
       }else{
         vz*=.8f*SmoothStep(0,1,InverseLerp(sp.AufprallEnde,sp.erholung,sp.zeit));rate=Bodenrate()*.5f;
       }
       break;
     default:rate=Bodenrate()*HaftRate(Haft);break;
   }
   if(Ueber.aktiv&&sp.Aktiv)vz=sp.v=Vector2.zero;
   sp.v=Vector2.MoveTowards(sp.v,vz,rate*dt);
   // Ohne Eingabe trägt der Schwung den Kurs weiter; im Aufprall bleibt er stehen, damit der Körper nicht nachdreht.
   if(will&&sp.Aktiv&&sp.stufe!=Sprungreise.Stufe.Landung)sp.kurs=Vector2.MoveTowards(sp.kurs,vz,rate*dt);
   if(vz.sqrMagnitude<.0004f&&sp.v.sqrMagnitude<.0009f)sp.v=Vector2.zero;
   var vor=p.ort;float schritt0=p.schritt;
   // Tick bewegt mit fx.tempo entlang lauf; das Tempo wird für diesen Takt auf den Betrag der Geschwindigkeit gesetzt.
   var w0=fx;float t0=w0.tempo;
   var tl=sp.v.sqrMagnitude>.0016f?sp.v:default(Vector2);
   w0.tempo=Max(.01f,sp.v.magnitude);
   try{Tick(dt,tl,false,haupt,zweit,ziel,nummer);}
   finally{w0.tempo=t0;}
   p.langsam=langsam;
   // Echte Geschwindigkeit zurücklesen: Wände und Hindernisse nehmen Tempo, kein Schwung gegen die Wand.
   var echt=(p.ort-vor)/dt;
   if(echt.sqrMagnitude<sp.v.sqrMagnitude*.81f){
     if(sp.stufe==Sprungreise.Stufe.Flug&&sp.v.sqrMagnitude>1)sp.blockiert=true;
     sp.v=echt;
   }
   // Schrittfolge nach echtem Tempo statt nach dem Sollwert.
   p.schritt=schritt0+dt*p.tempo*(sp.v.magnitude/(langsam?Gehtempo:Grundtempo));
 }
}
public partial class Ablauf {
 float hubKamera;
 int hubNr;
 Vector3 hubBasis,hubAusgleich;
 // Lesbar für Tests und Diagnose: aktuelle Stufe, Zeiten, Hub, Tempo und der letzte Sprung.
 public string SprungDiagnose=>fahrt==null?"keine Reise":fahrt.Sprung.Diagnose;
 bool Springt(Fahrt f)=>f.Sprung.Aktiv&&f.p.hp>0&&f.Sprung.frau==f.p&&f.Sprung.kapitel==f.k;
 // Darstellung des Sprungs. Der Angriff läuft als Ereignis weiter (Hand des Sprungs liefert den Austritt),
 // nur das Angriffsbild wird für die Dauer des Sprungs von der Hocke/Flugpose ersetzt.
 void ZeigSprung(float dt,bool marke){
    var f=fahrt;var p=f.p;var sp=f.Sprung;var rig=held.rig;
    rig.schwimmAnteil=0;
    float ziel=180-p.winkel*Rad2Deg;
    float alt=held.ort.eulerAngles.y;
    float winkel=marke||dt>=.23f?ziel:LerpAngle(alt,ziel,1-Exp(-dt*(sp.InLuft?9f:15f)));
    var ausrichtung=Quaternion.Euler(0,winkel,0);
    if(!marke){StandImSprung(dt);rig.oberkoerperNick=Abfangen;}
    // Der Schwerpunkt des Clips wandert lokal nach vorn; die Kapsel (Kollision) bleibt maßgeblich.
    var position=f.g.SzeneSpieler(p.ort,UeberHub(f)-Auftritt.Grund*groesse)-ausrichtung*(hubAusgleich*groesse);
    held.ort.SetPositionAndRotation(position,ausrichtung);
    int form=f.s.stil;
    rig.laufAnteil=0;held.stil=form;
    if(marke){rig.Probe("sprung",sp.Posezeit,0,false,0);rig.Anwenden();held.zeichen.Tick("sprung",sp.Posezeit,form,p.seite);return;}
    // Ein laufender Pflegegriff (Bund/Schleppe) ersetzte sonst Clip und Zeit der Sprungpose.
    if(held.pflege!=null&&held.pflege.Beschaeftigt)held.pflege.Abbruch();
    VorDemSchritt();saumkontakt?.Beginn(dt);
    held.Pose("sprung",sp.Posezeit,dt,false,.11f,1f);
    saumkontakt?.Ende(dt);
    var m=held.lastpfad.mitte;
    if(hubNr!=sp.anzahl){hubNr=sp.anzahl;hubBasis=m;}
    float hoch=Max(0,m.y-hubBasis.y);
    sp.hub=hoch;sp.hubMax=Max(sp.hubMax,hoch);
    hubKamera=Lerp(hubKamera,bewegungAus?0f:hoch*groesse,1-Exp(-dt*14));
    hubAusgleich=Vector3.ClampMagnitude(new Vector3(m.x-hubBasis.x,0,m.z-hubBasis.z),1.2f);
 }
 // Nach dem Sprung: Schwerpunktversatz und Kamerahub klingen mit der Überblendung der Pose ab.
 void NachSprung(float dt){
    var sp=fahrt.Sprung;
    if(sp.nachlauf>0){
       var m=held.lastpfad.mitte;
       hubAusgleich=Vector3.ClampMagnitude(new Vector3(m.x-hubBasis.x,0,m.z-hubBasis.z),1.2f)*SmoothStep(0,1,sp.nachlauf/Sprungreise.Auslauf);
    }else hubAusgleich=Vector3.zero;
    hubKamera*=Exp(-dt*9);
    if(hubKamera<.001f)hubKamera=0;
 }
}
}
