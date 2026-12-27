using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gefährten: bis zu vier Begleiter mit denselben Rollen wie die Spielfigur (Z61, Z62.3, Z88.1).
// Sie kämpfen, heilen, unterbrechen, weichen Warnflächen aus, fallen und werden wiederbelebt.
// Alle Zufälle kommen aus der eigenen Folge des Gefährten; s.Los und s.Wurf der Spielfigur bleiben unberührt.
[Serializable] public sealed class Gefaehrte {
 public int platz,kennung,rolle;public string name;
 public float hp=1,max=1,fokus=100;public Vector2 ort;public float winkel;public uint los;
 [NonSerialized]public float schild,huelle,hueter,schmerz,decktzeit,liegt,guss,gussdauer,schlagzeit,schlagpause,routepause,stau,bereit;
 [NonSerialized]public int deckt=-1,kunst=-1,gussziel,gegner;
 [NonSerialized]public bool unterwegs,folgt;[NonSerialized]public Staerkung staerkung;[NonSerialized]public float klassenstand=-1;
 [NonSerialized]public float[] cd=new float[5];
 [NonSerialized]public List<Leid> leid=new List<Leid>();
 [NonSerialized]public List<Vector2> route=new List<Vector2>();
 public Rolle Rolle=>(Rolle)rolle;
 public Klassenwerk Werk{get{int i=Anwaerter.Alle[kennung].Klasse;return i<0?Klassenwerk.Ohne:Klassentafel.Alle[i].Werk;}}
 public Klassenweg Weg=>Anwaerter.Alle[kennung].Weg;public bool Bogen=>Anwaerter.Alle[kennung].Waffe=="bogen";public bool Nahkaempfer=>Anwaerter.Alle[kennung].Waffe=="klinge";
 public float Los(){if(los==0)los=(uint)(kennung*7919+platz*104729+17);los^=los<<13;los^=los>>17;los^=los<<5;return (los&0xffffff)/16777216f;}
}
public sealed class Anwaerter {
 public readonly string Name,Form,Serie,Waffe,Text;public readonly Rolle Rolle;public readonly int Figur;
 public Klassenweg Weg=Klassentafel.Ohne;public int Klasse=-1; // Klasse mit eigenem Verhalten als Begleiter; -1: Verhalten der Rolle
 public bool Da=>Klasse<0||Klassentafel.Alle[Klasse].Fertig; // Platz ist vergeben, die Klasse dazu aber vielleicht noch nicht im Spiel
 public Anwaerter(string name,Rolle rolle,string form,int figur,string serie,string waffe,string text){Name=name;Rolle=rolle;Form=form;Figur=figur;Serie=serie;Waffe=waffe;Text=text;}
 public static readonly Anwaerter[] Alle={
  new Anwaerter("Hartwin",Rolle.Tank,"m",3,"glut","klinge","Hält Gegner mit dem Schild fest."),
  new Anwaerter("Runa",Rolle.Tank,"w",1,"glut","klinge","Stellt sich vor Schwächere."),
  new Anwaerter("Ilse",Rolle.Heiler,"w",0,"nebel","stab","Heilt und löst Gifte."),
  new Anwaerter("Veit",Rolle.Heiler,"m",4,"nebel","stab","Heilt und holt Gefallene zurück."),
  new Anwaerter("Jorun",Rolle.Nah,"w",2,"glut","klinge","Schlägt aus der Nähe zu und unterbricht."),
  new Anwaerter("Kerrin",Rolle.Fern,"w",1,"hirsch","bogen","Trifft aus der Ferne und unterbricht."),
  new Anwaerter("Edda",Rolle.Magie,"w",0,"nebel","stab","Zaubert und fesselt einzelne Gegner."),
  new Anwaerter("Lorenz",Rolle.Fern,"m",5,"hirsch","bogen","Trifft aus der Ferne und unterbricht."),
  new Anwaerter("Thea",Rolle.Stuetze,"w",2,"glut","klinge","Trägt das Banner und stärkt alle um sich."){Weg=Klassentafel.Weg(2,3)},
  new Anwaerter("Arvid",Rolle.Stuetze,"m",5,"hirsch","bogen","Markiert Gegner und deckt Bedrängte."){Weg=Klassentafel.Weg(1,3)},
  // Neue Begleiter nur hinten anhängen: Die Stelle steht im Spielstand.
  new Anwaerter("Almut",Rolle.Tank,"w",2,"glut","klinge","Hält die Stellung und schirmt sich mit dem Klang ihrer Glocke."){Klasse=3,Weg=Klassentafel.Weg(3,1)},
  new Anwaerter("Ruprecht",Rolle.Heiler,"m",3,"glut","klinge","Läutet und heilt dabei alle, die nahe genug stehen."){Klasse=3,Weg=Klassentafel.Weg(3,2)},
  new Anwaerter("Birk",Rolle.Heiler,"m",5,"hirsch","stab","Heilt mit Kräutern und Rinde."){Klasse=4,Weg=Klassentafel.Weg(4,2)??Klassentafel.Ohne},
  new Anwaerter("Levke",Rolle.Heiler,"w",1,"nebel","stab","Heilt mit klarem Wasser und fängt mehrere Verletzte zugleich auf."){Klasse=5,Weg=Klassentafel.Weg(5,1)??Klassentafel.Ohne},
  new Anwaerter("Tjark",Rolle.Stuetze,"m",3,"nebel","stab","Lässt das Wasser steigen und fallen: stärkt die Gruppe, schwächt Gegner."){Klasse=5,Weg=Klassentafel.Weg(5,3)??Klassentafel.Ohne},
  new Anwaerter("Sunna",Rolle.Tank,"w",2,"nebel","klinge","Lässt Schläge ins Leere gehen und hält Gegner dabei bei sich."){Klasse=6,Weg=Klassentafel.Weg(6,3)??Klassentafel.Ohne},
  new Anwaerter("Falko",Rolle.Nah,"m",5,"hirsch","klinge","Vergiftet seine Klingen und setzt nach."){Klasse=6,Weg=Klassentafel.Weg(6,2)??Klassentafel.Ohne},
  new Anwaerter("Jannis",Rolle.Stuetze,"m",3,"glut","klinge","Schlägt den Takt an und treibt die Gruppe voran."){Klasse=7,Weg=Klassentafel.Weg(7,1)??Klassentafel.Ohne},
  new Anwaerter("Wiebke",Rolle.Heiler,"w",0,"hirsch","klinge","Heilt mit ruhigen Liedern."){Klasse=7,Weg=Klassentafel.Weg(7,2)??Klassentafel.Ohne}};
}
// Aufzeichnung eines Kampfes je Gruppenplatz; der letzte abgeschlossene Kampf bleibt im Gruppenfenster lesbar.
public sealed class Kampfbericht {
 public float dauer;public string ende="";
 public readonly float[] getan=new float[Fahrt.Gruppenplaetze],geheilt=new float[Fahrt.Gruppenplaetze],erlitten=new float[Fahrt.Gruppenplaetze];
 public readonly int[] unterbrochen=new int[Fahrt.Gruppenplaetze],gefallen=new int[Fahrt.Gruppenplaetze];
}
public sealed partial class Chronik {
 public List<Gefaehrte> gruppe=new List<Gefaehrte>();
 public int zugesagt=-1; // Rollenplatz, den die Spielfigur der Gruppe zugesagt hat; -1 ohne Gruppe
 public string zugesagtKlasse;public int zugesagtWeise;public bool gruppeRuht;
 public void GruppeBereinigen(){
  gruppe??=new List<Gefaehrte>();var da=new HashSet<int>();
  gruppe.RemoveAll(c=>c==null||c.kennung<0||c.kennung>=Anwaerter.Alle.Length||!da.Add(c.kennung)||float.IsNaN(c.ort.x+c.ort.y)||float.IsInfinity(c.ort.x+c.ort.y));
  if(gruppe.Count>4)gruppe.RemoveRange(4,gruppe.Count-4);
  for(int i=0;i<gruppe.Count;i++){
   var c=gruppe[i];c.platz=i+1;c.name=Anwaerter.Alle[c.kennung].Name;c.rolle=(int)Anwaerter.Alle[c.kennung].Rolle;
   if(!(c.max>=1&&c.max<1e6f))c.max=1;c.hp=c.hp>=0?Min(c.hp,c.max):c.max;c.fokus=c.fokus>=0?Min(c.fokus,100):100;
   if(float.IsNaN(c.winkel)||float.IsInfinity(c.winkel))c.winkel=0;
  }
  if(gruppe.Count==0||zugesagt<0||zugesagt>2)zugesagt=-1;zugesagtWeise=Clamp(zugesagtWeise,0,Klassentafel.Wege(Ausruestungsprofile.Klasse(zugesagtKlasse)));
 }
}
public partial class Fahrt {
 public Kampfbericht Bericht=new Kampfbericht();public Kampfbericht LetzterKampf;
 float kampfruhe=99;bool rolleGefragt;
 // ---- Gruppe zusammenstellen ----
 public bool GruppeAenderbar=>!probe&&p.hp>0&&k.gefahr<=0;
 public int Anzahl(int rollenplatz){
  int n=Rollenlehre.Platz(MeineRolle)==rollenplatz?1:0;foreach(var c in s.gruppe)if(Rollenlehre.Platz(c.Rolle)==rollenplatz)n++;return n;
 }
 // Was zur vollständigen Fünfergruppe fehlt; leer heißt: 1 Tank, 1 Heiler, 3 Schaden.
 public string GruppenLuecke(){
  string t="";for(int i=0;i<3;i++){int n=Rollenlehre.Soll[i]-Anzahl(i);if(n>0)t+=(t==""?"":", ")+n+" "+Rollenlehre.PlatzName[i];}return t;
 }
 public bool Einladen(int kennung){
  if(!GruppeAenderbar||s.gruppe.Count>=4||kennung<0||kennung>=Anwaerter.Alle.Length||!Anwaerter.Alle[kennung].Da||s.gruppe.Exists(c=>c.kennung==kennung))return false;
  var a=Anwaerter.Alle[kennung];
  var n=new Gefaehrte{kennung=kennung,name=a.Name,rolle=(int)a.Rolle,platz=s.gruppe.Count+1,winkel=p.winkel};
  if(s.gruppe.Count==0)Zusagen();
  s.gruppe.Add(n);n.max=GefaehrtenLeben(n);n.hp=n.max;n.ort=PlatzBei(n);geaendert=true;Anstoss("gruppe",n.ort,Rollenlehre.Farbe[n.rolle],n.platz,n.name+" kommt mit.");return true;
 }
 public bool Entlassen(int platz){
  var c=Mitglied(platz);if(!GruppeAenderbar||c==null)return false;
  s.gruppe.Remove(c);for(int i=0;i<s.gruppe.Count;i++)s.gruppe[i].platz=i+1;
  p.schuetzling=0;p.deckt=0;p.decktzeit=0;foreach(var q in s.gruppe){q.deckt=-1;q.decktzeit=0;q.guss=0;q.kunst=-1;}
  foreach(var m in k.gegner){m.hass=null;m.opfer=0;m.zwangzeit=0;}
  if(s.gruppe.Count==0)s.zugesagt=-1;geaendert=true;return true;
 }
 // Füllt freie Plätze so auf, dass am Ende ein Tank, ein Heiler und drei Schaden dabei sind.
 public bool GruppeFuellen(){
  if(!GruppeAenderbar)return false;
  for(int i=0;i<3;i++)while(Anzahl(i)<Rollenlehre.Soll[i]&&s.gruppe.Count<4){
   int wahl=-1;for(int j=0;j<Anwaerter.Alle.Length&&wahl<0;j++)if(Anwaerter.Alle[j].Da&&Rollenlehre.Platz(Anwaerter.Alle[j].Rolle)==i&&!s.gruppe.Exists(c=>c.kennung==j))wahl=j;
   if(wahl<0||!Einladen(wahl))break;
  }
  return GruppenLuecke()=="";
 }
 // ---- Rollenabgleich (Z88.1) ----
 void Zusagen(){s.zugesagt=Rollenlehre.Platz(MeineRolle);s.zugesagtKlasse=s.ausruestungsRolle;s.zugesagtWeise=Spielweise;rolleGefragt=false;}
 public bool RolleGewechselt=>GruppeDa&&s.zugesagt>=0&&s.zugesagt!=Rollenlehre.Platz(MeineRolle);
 // Bestätigt die neue Rolle und tauscht überzählige Gefährten gegen die jetzt fehlende Rolle.
 public bool RolleBestaetigen(){
  if(!GruppeAenderbar)return false;Zusagen();
  for(int runde=0;runde<4;runde++){
   int zuviel=-1;for(int i=0;i<3;i++)if(Anzahl(i)>Rollenlehre.Soll[i])zuviel=i;
   if(zuviel<0)break;var c=s.gruppe.FindLast(q=>Rollenlehre.Platz(q.Rolle)==zuviel);if(c==null||!Entlassen(c.platz))break;
   if(s.zugesagt<0)Zusagen();
  }
  GruppeFuellen();return true;
 }
 public bool RolleZuruecknehmen(){
  if(!GruppeAenderbar||s.zugesagt<0)return false;
  if(s.ausruestungsRolle!=s.zugesagtKlasse)RolleWaehlen(s.zugesagtKlasse);
  if(Spielweise!=s.zugesagtWeise&&s.zugesagtWeise>0)WeiseWaehlen(s.zugesagtWeise);
  if(RolleGewechselt)return Sage("Die Spielweise kannst du nur am Feuer der Zuflucht zurückwechseln.");
  rolleGefragt=false;return true;
 }
 // ---- Werte ----
 float GefaehrtenLeben(Gefaehrte c)=>Round(fx.hp*(c.Rolle==Rolle.Tank?1.5f:c.Rolle==Rolle.Heiler?.95f:1));
 float GefaehrtenKraft(Gefaehrte c)=>fx.kraft*(c.Rolle==Rolle.Tank?.55f:c.Rolle==Rolle.Heiler?.35f:c.Rolle==Rolle.Stuetze?.9f:1.05f);
 float GefaehrtenSchutz(Gefaehrte c)=>(1-fx.schutz)*(c.Rolle==Rolle.Tank?.42f:c.Rolle==Rolle.Nah||c.Rolle==Rolle.Stuetze&&c.Nahkaempfer?.85f:1);
 Vector2 PlatzBei(Gefaehrte c){
  var q=p.ort+Richtung(p.winkel+PI+(c.platz-2.5f)*.62f)*(c.platz%2==0?2.6f:1.9f);
  if(!g.Frei(q,.35f,Offen)||!g.Direkt(p.ort,q,.35f,Offen))q=g.Nahe(p.ort,.35f,Offen,q);
  return g.Frei(q,.33f,Offen)?q:p.ort;
 }
 // Nach Rückkehr, Gebietswechsel oder Laden: alle stehen wieder bei der Spielfigur.
 public void GruppeSammeln(bool heilen){
  if(s.gruppe==null)return;
  foreach(var c in s.gruppe){
   c.max=GefaehrtenLeben(c);if(heilen||c.hp>c.max)c.hp=c.max;c.ort=PlatzBei(c);c.winkel=p.winkel;c.kunst=-1;c.guss=c.schild=c.liegt=0;c.staerkung=default;c.leid.Clear();c.route.Clear();c.gegner=0;c.deckt=-1;c.decktzeit=0;
   if(heilen){c.fokus=100;for(int i=0;i<c.cd.Length;i++)c.cd[i]=0;}
  }
 }
 void GefaehrteFaellt(Gefaehrte c,Wache m){
  c.hp=0;c.guss=c.schild=c.liegt=0;c.kunst=-1;c.decktzeit=0;c.leid.Clear();c.staerkung=default;c.unterwegs=false;Bericht.gefallen[c.platz]++;
  Anstoss("gefaehrteFaellt",c.ort,0xff8a70,c.platz,c.name+" ist gefallen.");geaendert=true;
 }
 // ---- Treffer eines Gefährten ----
 void GefaehrtenTreffer(Gefaehrte c,Wache m,float faktor,int farbe){
  if(m==null||m.hp<=0)return;
  int n=Max(1,RoundToInt(GefaehrtenKraft(c)*faktor*(.9f+.2f*c.Los())*AbwehrFaktor(m,c.ort)*AbsetzFaktor(m)*MachtFaktor(c.platz,m)));
  m.fessel=0;SpurLegen(m,c.Weg);Bericht.getan[c.platz]+=Min(n,m.hp);HassDazu(m,c.platz,n);m.hp=Max(0,m.hp-n);m.treffer=.186f;m.alarm=Max(m.alarm,5.8f);
  Anstoss("zahl",m.ort,0xc9d6e6,text:n.ToString(),hoehe:m.hoch+.2f);Anstoss("hit",m.ort,farbe,m.id,hoehe:m.hoch*.547f);
  if(m.hp<=0)Besiegt(m);else{handelt=c.platz;GegnerGetroffen(m,faktor*.6f);handelt=0;}
 }
 void GruppenTreffer(Zeichen a,Wache m){
  Werk.Flaeche(this,a,m);if(!GruppeDa)return;
  foreach(var c in s.gruppe){
   if(c.hp<=0||!a.Trifft(c.ort,.114f))continue;
   if(!a.flut&&a.art!="pool"&&m!=null&&(a.form=="arc"||(a.ort-m.ort).sqrMagnitude<.04f)&&Verdeckt(a.ort,c.ort))continue;
   LeidenAn(c.platz,a.schaden,m,a.art);
  }
 }
 bool GruppenPfuetze(Zeichen a){
  bool traf=Werk.Pfuetze(this,a);if(GruppeDa)foreach(var c in s.gruppe)if(c.hp>0&&a.Trifft(c.ort,.02f)){LeidenAn(c.platz,a.schaden*.39f,k.Wacht(a.wer),"pool");traf=true;}
  return traf;
 }
 // Sturmangriff: der Erste im Weg wird getroffen. -1 heißt niemand.
 int Gerammt(Wache m,float weite){
  if(p.hp>0&&Vector2.Distance(m.ort,p.ort)<weite)return 0;
  if(GruppeDa)foreach(var c in s.gruppe)if(c.hp>0&&Vector2.Distance(m.ort,c.ort)<weite)return c.platz;
  return -1;
 }
 // ---- Verhalten ----
 void GefaehrtenTick(float dt){
  BerichtTick(dt);if(!GruppeDa)return;
  if(RolleGewechselt){if(!rolleGefragt&&k.gefahr<=0&&p.hp>0){rolleGefragt=true;Anstoss("menu",p.ort,text:"gruppe");}}else rolleGefragt=false;
  for(int i=0;i<s.gruppe.Count;i++)GefaehrteSchritt(s.gruppe[i],dt);
 }
 void BerichtTick(float dt){
  if(k.gefahr>0){
   if(kampfruhe>4)Bericht=new Kampfbericht();
   kampfruhe=0;Bericht.dauer+=dt;return;
  }
  bool lief=kampfruhe<=4;kampfruhe+=dt;
  if(lief&&kampfruhe>4&&Bericht.dauer>1){if(Bericht.ende=="")Bericht.ende="Gewonnen";LetzterKampf=Bericht;}
 }
 void GefaehrteSchritt(Gefaehrte c,float dt){
  for(int i=0;i<c.cd.Length;i++)c.cd[i]=Max(0,c.cd[i]-dt);
  c.hueter=Max(0,c.hueter-dt);c.schmerz=Max(0,c.schmerz-dt*3);c.schlagzeit=Max(0,c.schlagzeit-dt);c.schlagpause=Max(0,c.schlagpause-dt);
  c.decktzeit=Max(0,c.decktzeit-dt);c.staerkung.Tick(dt);c.routepause=Max(0,c.routepause-dt);c.huelle=Max(0,c.huelle-dt);if(c.huelle<=0)c.schild=0;
  c.unterwegs=false;float max=GefaehrtenLeben(c);if(max!=c.max){c.hp=c.hp<=0?0:Max(1,c.hp*max/c.max);c.max=max;}
  if(c.hp<=0){
   c.liegt+=dt;if(c.liegt>.8f&&Vector2.Distance(c.ort,p.ort)>45&&p.hp>0)c.ort=PlatzBei(c);return;
  }
  LeidTick(c.platz,dt);if(c.hp<=0)return;
  bool kampf=k.gefahr>0&&!s.gruppeRuht;
  c.fokus=Min(100,c.fokus+dt*(k.gefahr>0?6.5f:16));if(k.gefahr<=0)c.hp=Min(c.max,c.hp+c.max*.045f*dt);
  if(p.hp>0&&(Vector2.Distance(c.ort,p.ort)>34||c.stau>4&&Vector2.Distance(c.ort,p.ort)>9)){c.ort=PlatzBei(c);c.route.Clear();c.stau=0;c.guss=0;c.kunst=-1;}
  c.bereit=kampf?c.bereit+dt:0;
  if(kampf)c.Werk.GefaehrteTakt(this,c,dt);
  if(g.Muehle&&RadSchritt(c,dt))return;
  if(Weiche(c,dt)){if(c.Rolle!=Rolle.Tank){c.guss=0;c.kunst=-1;}else TankKuenste(c);return;}
  if(c.kunst>=0){
   c.winkel+=Abstand(c.winkel,Winkel(GussOrt(c)-c.ort))*Min(1,dt*9);
   if((c.guss-=dt)<=0){int i=c.kunst;c.kunst=-1;Vollenden(c,i);}
   return;
  }
  if(Retten(c,dt))return;
  if(!kampf){Folge(c,dt);return;}
  if(c.Werk.Gefaehrte(this,c,dt))return;
  switch(c.Rolle){case Rolle.Tank:TankSchritt(c,dt);break;case Rolle.Heiler:HeilerSchritt(c,dt);break;default:SchadenSchritt(c,dt);break;}
 }
 Vector2 GussOrt(Gefaehrte c)=>c.kunst==4?k.Wacht(c.gussziel)?.ort??c.ort:Ortvon(c.gussziel)==c.ort?c.ort+Richtung(c.winkel):Ortvon(c.gussziel);
 void Beginne(Gefaehrte c,int kunst,float dauer,int ziel){c.kunst=kunst;c.guss=c.gussdauer=dauer;c.gussziel=ziel;c.schlagzeit=Max(c.schlagzeit,Max(.5f,dauer));}
 // Rettung: Heiler auch im Kampf, alle übrigen nur danach. Zwei Retter gleichzeitig ergeben trotzdem nur eine Erweckung (Erwecken prüft).
 bool Retten(Gefaehrte c,float dt){
  bool heiler=c.Rolle==Rolle.Heiler;if(k.gefahr>0&&(!heiler||c.cd[3]>0||c.fokus<35))return false;
  int wer=-1;float nah=99;
  for(int i=0;i<Gruppenplaetze;i++){
   if(i==c.platz||i>0&&Mitglied(i)==null||Lebt(i)||i==0&&(p.angebot>0||p.aufgegeben)||s.gruppe.Exists(q=>q!=c&&q.kunst==3&&q.gussziel==i))continue;
   float d=Vector2.Distance(c.ort,Ortvon(i))-(RolleVon(i)==Rolle.Tank?8:0);if(d<nah){nah=d;wer=i;}
  }
  if(wer<0)return false;
  if(Vector2.Distance(c.ort,Ortvon(wer))>(heiler?7:1.6f)||!Sicht(c.ort,Ortvon(wer))){Laufe(c,Ortvon(wer),1.2f,dt);return true;}
  Beginne(c,3,heiler?RettungHeiler:RettungHand,wer);Anstoss("rettung",Ortvon(wer),0xfff0b8,wer);return true;
 }
 void Vollenden(Gefaehrte c,int i){
  int wer=c.gussziel;bool heiler=c.Rolle==Rolle.Heiler;
  if(i==3){if(Erwecken(wer,heiler?.45f:.3f,c.platz)&&heiler&&k.gefahr>0){c.cd[3]=40;c.fokus-=35;}return;}
  if(i==0&&Lebt(wer)){c.fokus-=13;HeileAn(wer,fx.hp*.2f+fx.kraft*1.1f,c.platz);return;}
  if(i!=4)return;
  var m=k.Wacht(wer);if(m==null||m.hp<=0||!Sicht(c.ort,m.ort))return;
  var hand=c.ort+Richtung(Winkel(m.ort-c.ort))*.5f;
  var f=Strahl(hand,Winkel(m.ort-hand),1.75f,c.Bogen?0x91d5ef:c.Rolle==Rolle.Heiler?0x9ff0c0:0xd0a2ff,c.Bogen?25:18.9f,false,1.4f);
  f.von=c.platz;f.pfeil=c.Bogen;f.flug=Max(.4f,Vector2.Distance(hand,m.ort));f.ziel=Clamp(m.hoch*.559f,.641f,2.15f);
 }
 // Ein neuer Gegner bekommt zuerst den Tank zu spüren; ohne Tank legen alle sofort los.
 bool TankVorn(Gefaehrte c,Wache m){
  int tank=MeineRolle==Rolle.Tank&&p.hp>0?0:s.gruppe.Find(q=>q.Rolle==Rolle.Tank&&q.hp>0)?.platz??-1;
  if(tank<0||c.bereit>3.5f)return true;
  return Hass(m,tank)>Hass(m,c.platz)*1.05f&&Hass(m,tank)>1;
 }
 static bool Kaempft(Wache m)=>m.hp>0&&m.alarm>0&&!m.ergeben&&!m.verschont;
 Wache Kampfziel(Gefaehrte c){
  var alt=k.Wacht(c.gegner);
  var fuehrt=p.hp>0&&p.zielId>0&&p.kunst>=0?k.Wacht(p.zielId):null;
  if(fuehrt!=null&&Kaempft(fuehrt)&&fuehrt.fessel<=0&&Vector2.Distance(fuehrt.ort,c.ort)<24){c.gegner=fuehrt.id;return fuehrt;}
  if(alt!=null&&Kaempft(alt)&&alt.fessel<=0&&Vector2.Distance(alt.ort,c.ort)<24)return alt;
  Wache best=null;float wert=1e9f;
  foreach(var m in k.gegner)if(Kaempft(m)&&m.fessel<=0){
   float d=Vector2.Distance(m.ort,c.ort);if(d>24)continue;
   d+=m.hp/m.max*4+(m.opfer>=0&&RolleVon(m.opfer)==Rolle.Tank?0:3)+(m.Boss>=0?2:0);if(d<wert){wert=d;best=m;}
  }
  c.gegner=best?.id??0;return best;
 }
 // Ein Gegner ist frei, wenn ihn gerade kein Tank bindet.
 bool Frei(Wache m)=>Kaempft(m)&&m.fessel<=0&&!(RolleVon(m.opfer)==Rolle.Tank&&Lebt(m.opfer));
 // Wen der Tank zuerst zurückholt: Endgegner vor Elite vor kleinen Helfern, darunter wer einen Heiler angreift, dann der nächste.
 // Früher nahm er den nächsten freien Gegner. Dann blieb er beim Helfer stehen, während der Endgegner die Heilerin erschlug.
 const float TankWeite=32; // so weit läuft er einem freien Gegner nach; ab 34 m Abstand zur Figur holt GefaehrteSchritt ihn ohnehin nach
 Wache TankZiel(Gefaehrte c){
  Wache best=null;float wert=1e9f;
  foreach(var m in k.gegner)if(Frei(m)){
   float d=Vector2.Distance(m.ort,c.ort);if(d>TankWeite)continue;
   d+=m.gruppe>1||m.Boss>=0?0:m.elite?200:400;if(RolleVon(m.opfer)!=Rolle.Heiler)d+=100;
   if(d<wert){wert=d;best=m;}
  }
  return best;
 }
 bool TankKuenste(Gefaehrte c){
  if(s.gruppeRuht)return false;int lose=0;var ziel=TankZiel(c);float weg=ziel==null?99:Vector2.Distance(ziel.ort,c.ort)-ziel.r;
  foreach(var m in k.gegner)if(Frei(m)&&Vector2.Distance(m.ort,c.ort)-m.r<8)lose++;
  // Die Herausforderungen warten auf das wichtigste Ziel; steht es zu fern, läuft er erst hin.
  if(lose>1&&weg<8&&c.cd[1]<=0){
   foreach(var m in k.gegner)if(Kaempft(m)&&m.fessel<=0&&Vector2.Distance(m.ort,c.ort)<8+m.r&&(m.opfer==c.platz||RolleVon(m.opfer)!=Rolle.Tank))Herausfordern(m,c.platz);
   c.cd[1]=18;c.schlagzeit=.5f;Anstoss("wave",c.ort,0xffc46a,r:8);return true;
  }
  if(weg<14&&c.cd[0]<=0&&Sicht(c.ort,ziel.ort)){Herausfordern(ziel,c.platz);c.gegner=ziel.id;c.cd[0]=8;c.schlagzeit=.5f;return true;}
  if(c.hp<c.max*.55f&&c.cd[3]<=0){SchildAn(c.platz,c.max*.22f,c.platz);c.cd[3]=15;return true;}
  if(c.cd[2]<=0&&c.hp>c.max*.4f)for(int i=0;i<Gruppenplaetze;i++)if(i!=c.platz&&Lebt(i)&&Lebenvon(i)<.45f&&Vector2.Distance(Ortvon(i),c.ort)<14){
   c.deckt=i;c.decktzeit=6;c.cd[2]=14;Anstoss("deckung",c.ort,0xffcd86,c.platz,ziel:Ortvon(i));return true;
  }
  return false;
 }
 void TankSchritt(Gefaehrte c,float dt){
  TankKuenste(c);
  // Zuerst zu dem, der noch jemand anderen angreift, sonst zum nächsten gehaltenen Gegner.
  var m=TankZiel(c);float nah=24;
  if(m==null)foreach(var q in k.gegner)if(Kaempft(q)&&q.fessel<=0){float d=Vector2.Distance(q.ort,c.ort);if(d<nah){nah=d;m=q;}}
  if(m==null){Folge(c,dt);return;}
  Nahkampf(c,m,1.25f,1.15f,dt);
 }
 void Nahkampf(Gefaehrte c,Wache m,float faktor,float pause,float dt){
  float weit=m.r+1.35f;
  if(Vector2.Distance(c.ort,m.ort)>weit){Laufe(c,m.ort+(c.ort-m.ort).normalized*(weit-.35f),.12f,dt);return;}
  c.winkel+=Abstand(c.winkel,Winkel(m.ort-c.ort))*Min(1,dt*12);
  if(c.schlagpause>0)return;
  c.schlagpause=pause;c.schlagzeit=.7f;Anstoss("cleave",c.ort,0xe9bc77,c.platz,r:1.6f,ziel:new Vector2(Winkel(m.ort-c.ort),.9f));GefaehrtenTreffer(c,m,faktor,0xe9bc77);
 }
 void HeilerSchritt(Gefaehrte c,float dt){
  int arm=-1;float leben=1,summe=0;
  for(int i=0;i<Gruppenplaetze;i++)if(Lebt(i)&&(i==0||Mitglied(i)!=null)){
   float l=Lebenvon(i);if(l<leben&&Vector2.Distance(Ortvon(i),c.ort)<24){leben=l;arm=i;}summe+=1-l;
  }
  if(arm>=0&&leben<.8f){
   var ziel=Ortvon(arm);if(Vector2.Distance(ziel,c.ort)>14||!Sicht(c.ort,ziel)){Laufe(c,ziel,6,dt);return;}
   if(leben<.5f&&c.cd[1]<=0&&c.fokus>=15){c.fokus-=15;c.cd[1]=8;c.schlagzeit=.5f;SchildAn(arm,fx.hp*.16f+fx.kraft*.7f,c.platz);return;}
  }
  if(c.cd[2]<=0&&c.fokus>=9&&leben>.35f)for(int i=0;i<Gruppenplaetze;i++){
   var l=Leidvon(i);if(l==null||l.Count==0||!Lebt(i)||Vector2.Distance(Ortvon(i),c.ort)>16||!Sicht(c.ort,Ortvon(i)))continue;
   c.fokus-=9;c.cd[2]=5;c.schlagzeit=.5f;Reinigen(i,c.platz);return;
  }
  if(arm>=0&&leben<.8f&&c.fokus>=13&&c.cd[0]<=0){c.cd[0]=1.7f;Beginne(c,0,1.1f,arm);return;}
  var m=Kampfziel(c);if(m==null){Folge(c,dt);return;}
  // Standplatz: hinter der Gruppe, in Reichweite aller.
  if(Abstandshalten(c,m,8.5f,11,dt))return;
  if(c.schlagpause<=0&&c.fokus>55&&TankVorn(c,m)&&Sicht(c.ort,m.ort)){c.schlagpause=2.2f;Beginne(c,4,.6f,m.id);}
 }
 bool Abstandshalten(Gefaehrte c,Wache m,float nah,float fern,float dt){
  float d=Vector2.Distance(c.ort,m.ort);
  if(d>fern||!Sicht(c.ort,m.ort)){Laufe(c,m.ort,fern-1,dt);return true;}
  if(d<nah*.55f){
   var weg=(c.ort-m.ort).normalized;if(weg.sqrMagnitude<.5f)weg=Richtung(c.winkel+PI);
   for(int i=0;i<5;i++){var q=c.ort+Richtung(Winkel(weg)+(i%2==1?1:-1)*((i+1)/2)*.6f)*2.4f;if(g.Direkt(c.ort,q,.35f,Offen)&&!Droht(c,q,9)){Laufe(c,q,.2f,dt);return true;}}
  }
  return false;
 }
 void SchadenSchritt(Gefaehrte c,float dt){
  bool stuetze=c.Rolle==Rolle.Stuetze,nahkampf=c.Rolle==Rolle.Nah||stuetze&&c.Nahkaempfer;float weit=nahkampf?3.2f:13;
  // Unterbrechen geht vor: jeder angesagte Angriff, den man abbrechen kann.
  // Kämpft ein Anführer mit, bleibt die Unterbrechung für sein Urteil aufgespart.
  bool spart=k.gegner.Exists(q=>q.gruppe>1&&Kaempft(q));
  if(!stuetze&&c.cd[0]<=0&&c.fokus>=10)foreach(var q in k.gegner){
   if(spart&&!q.brechbar)continue;
   if(!Kaempft(q)||q.gesang<.12f||q.ansage-q.gesang<.35f||!(q.brechbar||q.Boss<0&&(q.elite||Fern(q)))||Vector2.Distance(q.ort,c.ort)>weit+q.r||!Sicht(c.ort,q.ort))continue;
   if(!q.brechbar&&c.Los()>.6f){c.cd[0]=1.5f;break;}
   c.winkel=Winkel(q.ort-c.ort);c.schlagzeit=.6f;c.fokus-=10;c.cd[0]=11;if(Brechen(q,c.platz)==null)Bericht.unterbrochen[c.platz]++;return;
  }
  var m=Kampfziel(c);if(m==null){Folge(c,dt);return;}
  if(stuetze&&StuetzKuenste(c,m))return;
  if(c.Rolle==Rolle.Magie&&c.cd[1]<=0&&c.fokus>=18){
   int n=0;Wache frei=null;foreach(var q in k.gegner)if(Kaempft(q)&&q.fessel<=0){n++;if(q!=m&&q.Boss<0&&q.id!=p.zielId&&Vector2.Distance(q.ort,c.ort)<12&&Sicht(c.ort,q.ort)&&(frei==null||q.hp>frei.hp))frei=q;}
   if(n>=3&&frei!=null&&Festhalten(frei,Rolle.Magie,c.platz)){c.cd[1]=18;c.fokus-=18;c.schlagzeit=.6f;return;}
  }
  if(nahkampf){if(TankVorn(c,m))Nahkampf(c,m,1.7f,.95f,dt);else Folge(c,dt);return;}
  if(Abstandshalten(c,m,8,11.5f,dt)||c.schlagpause>0||!TankVorn(c,m))return;
  c.schlagpause=1.25f;Beginne(c,4,c.Bogen?.35f:.5f,m.id);
 }
 // ---- Bewegung ----
 void Folge(Gefaehrte c,float dt){
  var platz=p.ort+Richtung(p.winkel+PI+(c.platz-2.5f)*.62f)*(c.platz%2==0?2.6f:1.9f);
  if(!g.Frei(platz,.35f,Offen))platz=p.ort;
  float d=Vector2.Distance(c.ort,platz);if(d>1.6f)c.folgt=true;if(d<.35f||platz==p.ort&&d<1.5f)c.folgt=false;
  if(c.folgt)Laufe(c,platz,platz==p.ort?1.4f:.3f,dt);
  else if(!p.unterwegs)c.winkel+=Abstand(c.winkel,p.winkel)*Min(1,dt*2);
 }
 void Laufe(Gefaehrte c,Vector2 ziel,float stop,float dt){
  float weit=Vector2.Distance(c.ort,ziel);if(weit<=stop){c.route.Clear();return;}
  var naechst=ziel;
  if(!g.Direkt(c.ort,ziel,.34f,Offen)){
   if(c.route.Count==0||(c.route[c.route.Count-1]-ziel).sqrMagnitude>4){
    if(c.routepause<=0&&weit<45){c.routepause=1+.2f*c.platz;if(!g.suche.Finde(c.ort,ziel,Offen,c.route)){c.route.Clear();c.routepause=3;}}
   }
   while(c.route.Count>0&&Vector2.Distance(c.ort,c.route[0])<.2f)c.route.RemoveAt(0);
   if(c.route.Count>0)naechst=c.route[0];
  }else c.route.Clear();
  // Wer zurückliegt, holt auf; sonst dasselbe Tempo wie die Spielfigur.
  float tempo=fx.tempo*(k.gefahr<=0&&weit>5?1.3f:weit<1.2f&&k.gefahr<=0?.6f:1);
  Trete(c,Winkel(naechst-c.ort),Min(dt*tempo,Vector2.Distance(naechst,c.ort)),dt);
 }
 void Trete(Gefaehrte c,float richtung,float l,float dt){
  var alt=c.ort;c.ort=g.Gehe(alt,Richtung(richtung)*l,.33f,Offen,true);
  if(Vector2.Distance(alt,c.ort)<l*.4f)c.ort=g.Gehe(c.ort,Richtung(richtung+(c.platz%2==1?1:-1)*PI*.48f)*l,.33f,Offen,true);
  // Gefährten stehen nicht ineinander und nicht in der Spielfigur.
  for(int i=0;i<Gruppenplaetze;i++){
   if(i==c.platz||!Lebt(i)||i>0&&Mitglied(i)==null)continue;var v=c.ort-Ortvon(i);float d=v.magnitude;
   if(d<.62f)c.ort=g.Gehe(c.ort,(d<.001f?Richtung(c.platz):v/d)*Min(.62f-d,dt*2.5f),.33f,Offen,true);
  }
  float weit=Vector2.Distance(alt,c.ort);c.unterwegs=weit>.0005f;c.stau=weit<l*.3f?c.stau+dt:0;
  c.winkel+=Abstand(c.winkel,richtung)*Min(1,dt*11);
 }
 // Steht "q" in einer Warnfläche, die in höchstens "vor" Sekunden auslöst, oder in einer Pfütze?
 bool Droht(Gefaehrte c,Vector2 q,float vor){
  foreach(var a in k.reste)if(a.Trifft(q,.3f))return true;
  foreach(var a in k.zeichen){
   if(a.dauer-a.zeit>vor||!a.Trifft(q,.42f))continue;
   // Der Tank steht zu den Schlägen, die ihm gelten; er blockt sie.
   if(c.Rolle==Rolle.Tank&&a.form=="arc")continue;
   if(vor<9&&!Gesehen(c,a))continue;
   return true;
  }
  return false;
 }
 // Nicht jede Warnung wird rechtzeitig erkannt: etwa jede sechste trifft auch einen aufmerksamen Gefährten.
 bool Gesehen(Gefaehrte c,Zeichen a)=>Repeat(Abs(Sin((a.wer*31+c.platz*17+RoundToInt((k.zeit-a.zeit)*10))*12.9898f)*43758.55f),1)>.17f;
 bool Weiche(Gefaehrte c,float dt){
  if(!Droht(c,c.ort,.95f))return false;
  Vector2 best=c.ort;float wert=99;
  for(int j=1;j<=4;j++){
   for(int i=0;i<12;i++){
    var q=c.ort+Richtung(i*PI/6)*(j*1.15f);if(Droht(c,q,9)||!g.Direkt(c.ort,q,.34f,Offen))continue;
    float w=j*1.15f+Vector2.Distance(q,p.ort)*.06f+(c.gegner>0?Vector2.Distance(q,k.Wacht(c.gegner)?.ort??q)*.05f:0);if(w<wert){wert=w;best=q;}
   }
   if(wert<99)break;
  }
  if(wert>=99)return false;
  Trete(c,Winkel(best-c.ort),dt*fx.tempo*1.12f,dt);return true;
 }
}
}
