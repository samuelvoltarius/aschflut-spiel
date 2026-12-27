using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Kampfprobe: Körperneigung, eigene Angriffe, Gegnerangriffe, Abwehr, Sieg, Niederlage und Laden im Glockenbruch.
// Jeder Fall wird mit Messwert protokolliert. Eine Abweichung hält die übrigen Fälle nicht auf, am Ende steht immer
// eine Ergebniszeile. Exit 0 = alle Fälle bestanden, 2 = Abweichungen. Ohne Bild- oder Tonabnahme.
public partial class Ablauf {
 sealed class Kampfmessung {
  public int faelle,fehler;
  public Fahrt f;
  public float schaden,austeilen;public int treffer,siege,tode,geblockt;public string letzter;
  readonly Vector2 mitte;
  public Kampfmessung(Fahrt f){this.f=f;mitte=Freiplatz();}
  public void Fall(bool ok,string name,string wert){
   faelle++;if(!ok)fehler++;
   Log("Kampfprobe | "+(ok?"ok":"ABWEICHUNG")+" | "+name+" | "+wert);
  }
  // Ebener, rundum freier Platz mit Sicht in alle Richtungen, damit nur der Kampf gemessen wird.
  Vector2 Freiplatz(){
   // Kloster und Meer sind enger als der Glockenbruch: dort genügt notfalls ein kleinerer Platz.
   foreach(float weit in f.g.Bruch?new[]{9f}:new[]{9f,7f,5.5f})foreach(var z in f.g.zones)for(int i=0;i<24;i++){
    var p=z.P+Fahrt.Richtung(i*PI/4)*(i/8*1.5f);bool frei=!f.g.Bruch||f.g.Bezirk(p)!=0;
    foreach(var s in f.g.shrines)if(Vector2.Distance(s.P,p)<4)frei=false;
    for(int a=0;a<16&&frei;a++)for(float r=0;r<=weit&&frei;r+=.75f){
     var q=p+Fahrt.Richtung(a*PI/8)*r;
     frei=f.g.Frei(q,.9f,false)&&f.Sicht(p,q);
    }
    if(frei)return p;
   }
   throw new System.IO.InvalidDataException("Kampfprobe: kein freier Platz in Gebiet "+f.g.id);
  }
  public void Frisch(int stil){
   var k=f.k;k.gegner.Clear();k.zeichen.Clear();k.reste.Clear();k.strahlen.Clear();k.warten.Clear();k.beute.Clear();
   k.gefahr=k.finale=k.heimkehr=0;k.gewonnen=false;for(int i=0;i<3;i++)k.tot[i]=false;
   f.s.stil=stil;k.frau=new Wanderin{ort=mitte,winkel=0};f.Stopp();f.Werte(true);
   f.ausgabe.Clear();Null();
  }
  public void Null(){schaden=austeilen=0;treffer=siege=tode=geblockt=0;letzter=null;}
  public Wache Gegner(int nummer,float abstand,bool elite=false,float richtung=0,bool ruhig=false){
   var ort=mitte+Fahrt.Richtung(richtung)*abstand;
   var m=f.Stelle(nummer,ort,f.g.Bezirk(mitte),elite);
   if(ruhig){m.warten=m.starr=1e6f;m.hp=m.max=1e6f;}
   return m;
  }
  public void Takt(Vector2 lauf=default,bool haupt=false,bool zweit=false,Wache z=null,float dt=Fahrt.Takt){
   f.Tick(dt,lauf,false,haupt,zweit,z?.ort,z?.id??0);
   foreach(var v in f.ausgabe){
    if(v.art=="hurt"){schaden+=v.id;treffer++;letzter=v.text;}
    else if(v.art=="kill")siege++;
    else if(v.art=="death")tode++;
    else if(v.art=="guard")geblockt++;
   }
   f.ausgabe.Clear();
  }
  public void Lauf(float s,Func<bool> bis=null,bool haupt=false,bool zweit=false,Wache z=null,float dt=Fahrt.Takt){
   for(int i=0,n=RoundToInt(s/dt);i<n&&!(bis!=null&&bis());i++)Takt(default,haupt,zweit,z,dt);
  }
 }
 IEnumerator Kampfprobe(){
  Bereit();
  kippBekannt=false;kippRoll=kippNick=0;
  for(int i=0;i<60;i++)KippFuehren(.0167f,0,0,false);
  float standRoll=kippRoll,standNick=kippNick;
  for(int i=0;i<60;i++)KippFuehren(.0167f,i*3f,1,false);
  float s0=0,s1=0;
  for(int i=0;i<200;i++){s0+=AtemSchritt(.0167f,0);s1+=AtemSchritt(.0167f,1);}
  var f=new Fahrt(0,0,2,6088227);f.s.level=5;
  Check(f.g.Bruch,"Glockenbruch geladen");
  var m=new Kampfmessung(f);
  m.Fall(Abs(standRoll)<.01f&&Abs(standNick)<.01f,"Stand ohne Neigung",standRoll.ToString("F3")+"/"+standNick.ToString("F3")+" Grad");
  m.Fall(Abs(kippRoll)>.5f&&Abs(kippRoll)<=KippMax+.001f,"Kurve neigt begrenzt",kippRoll.ToString("F2")+" Grad");
  m.Fall(kippNick>1f&&kippNick<=NickMax,"Anlauf neigt nach vorn",kippNick.ToString("F2")+" Grad");
  m.Fall(s1>s0&&s0>3f,"Atem unter Belastung schneller",s0.ToString("F2")+" zu "+s1.ToString("F2"));
  yield return null;
  Eigene(m);yield return null;
  Fremde(m);yield return null;
  Abwehr(m);yield return null;
  Klassen(m);yield return null;
  Ausgang(m);yield return null;
  yield return Spielkampf(m);
  ZumTitel();
  Log("Kampfprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle+" | Abweichungen "+m.fehler);
  Application.Quit(m.fehler==0?0:2);
 }
 // Eigene Angriffe gegen ein stilles Ziel, je Kampfstil.
 static void Eigene(Kampfmessung m){
  var f=m.f;
  for(int stil=0;stil<4;stil++){
   string name=Fahrt.Stile[stil];float nah=stil==2?1.6f:6f;
   m.Frisch(stil);var z=m.Gegner(0,nah,ruhig:true);
   float erst=-1;for(int i=0;i<300;i++){m.Takt(default,true,false,z);if(erst<0&&z.hp<z.max)erst=(i+1)*Fahrt.Takt;}
   float voll=z.max-z.hp;
   m.Fall(erst>0&&erst<1.2f&&voll>0,name+": Hauptangriff trifft","erster Treffer nach "+erst.ToString("F2")+" s, Schaden in 5 s "+voll.ToString("F0"));
   // Gleiche Angriffsfolge bei halber und doppelter Bildrate.
   var werte=new float[2];
   for(int j=0;j<2;j++){m.Frisch(stil);z=m.Gegner(0,nah,ruhig:true);int sig=f.p.signal;m.Lauf(10,haupt:true,z:z,dt:j==0?1/30f:1/120f);werte[j]=f.p.signal-sig;}
   m.Fall(Abs(werte[0]-werte[1])<=Max(1,werte[1]*.12f),name+": Angriffe in 10 s bei 30 und 120 Takten",werte[0]+" zu "+werte[1]);
   m.Frisch(stil);z=m.Gegner(0,8.5f,ruhig:true);z.ort+=Fahrt.Richtung(0)*20;m.Lauf(3,haupt:true);
   m.Fall(z.hp==z.max,name+": Ziel außer Reichweite bleibt unverletzt","Abstand "+Vector2.Distance(z.ort,f.p.ort).ToString("F1")+" m, Schaden "+(z.max-z.hp).ToString("F0"));
   if(stil==2){
    m.Frisch(stil);z=m.Gegner(0,1.6f,richtung:PI,ruhig:true);var vorn=m.Gegner(0,1.6f,ruhig:true);
    m.Lauf(.4f,haupt:true,z:vorn);
    m.Fall(vorn.hp<vorn.max&&z.hp==z.max,name+": Hieb trifft vorn, nicht hinten","vorn "+(vorn.max-vorn.hp).ToString("F0")+", hinten "+(z.max-z.hp).ToString("F0"));
   }
   for(int i=1;i<=5;i++){
    if(i==4)continue;
    m.Frisch(stil);z=m.Gegner(0,stil==2||i==2||i==5?1.6f:nah,ruhig:true);
    float fokus=f.p.fokus;bool los=f.Wirke(i,z.ort,null,false,z.id);float danach=f.p.fokus;
    bool wieder=f.Wirke(i,z.ort,null,true,z.id);m.Lauf(3.2f);
    m.Fall(los&&!wieder&&z.hp<z.max&&Abs(fokus-danach-f.fx.kosten[i])<.01f,name+": "+f.Titel(i),
     "Schaden "+(z.max-z.hp).ToString("F0")+", Fokus "+(fokus-danach).ToString("F0")+", Sperre "+f.Pause(i).ToString("F1")+" s");
   }
   m.Frisch(stil);z=m.Gegner(0,nah,ruhig:true);f.p.fokus=0;
   bool leer=f.fx.kosten[3]>0&&f.Wirke(3,z.ort,null,true,z.id);
   m.Fall(!leer&&f.p.kunst<0,name+": ohne Fokus kein Zauber","Kosten "+f.fx.kosten[3]);
  }
 }
 // Alle Gegnerarten gegen eine stehende Figur: Ansage vor jedem Schaden und tatsächliche Treffer.
 static void Fremde(Kampfmessung m){
  var f=m.f;
  for(int nr=0;nr<f.g.monsters.Length;nr++)foreach(bool elite in new[]{false,true}){
   if(elite&&nr>=9)continue;
   m.Frisch(0);var z=m.Gegner(nr,5f,elite);z.alarm=5;z.kennt=true;z.reizort=f.p.ort;
   f.p.hp=f.fx.hp;float erst=-1,ansage=-1,ohne=0;bool offen=false;
   for(int i=0;i<1500;i++){
    float vor=m.schaden;
    foreach(var a in f.k.zeichen)if(a.wer==z.id){offen=true;if(ansage<0)ansage=i*Fahrt.Takt;}
    m.Takt();
    if(m.schaden>vor){if(erst<0)erst=(i+1)*Fahrt.Takt;if(!offen)ohne+=m.schaden-vor;}
    f.p.hp=f.fx.hp;
   }
   m.Fall(m.treffer>0&&ohne==0&&erst-ansage>.3f,"Gegner "+z.name+(elite?" (Elite)":z.Boss>=0?" (Boss)":""),
    "Ansage "+ansage.ToString("F2")+" s, erster Treffer "+erst.ToString("F2")+" s, Treffer in 25 s "+m.treffer+", Schaden "+m.schaden.ToString("F0")+" von "+f.fx.hp);
  }
  // Heimkehr: Wer weit genug flieht, wird nicht weiter verfolgt, der Gegner erholt sich.
  m.Frisch(0);var h=m.Gegner(0,4);h.alarm=5;h.hp=h.max*.5f;var heim=h.heim;
  f.p.ort=heim+Fahrt.Richtung(0)*40;m.Lauf(20);
  m.Fall(h.hp==h.max&&Vector2.Distance(h.ort,heim)<Fahrt.Revier(h)+1.3f&&f.k.gefahr==0,"Flucht: Gegner kehrt ins Revier heim und erholt sich",
   "Leben "+h.hp.ToString("F0")+"/"+h.max.ToString("F0")+", Abstand vom Platz "+Vector2.Distance(h.ort,heim).ToString("F2")+" m, Gefahr "+f.k.gefahr);
  // Urteil: Ein schwerer Treffer bricht es ab und darf es nicht auslösen; ungestört trifft es.
  float Urteil(bool stoeren,out bool aus){
   m.Frisch(0);var u=m.Gegner(2,3,ruhig:true);f.Gruppengegner(u,25,1,2);u.elite=true;u.k=0;u.alarm=5;u.kennt=true;u.starr=0;m.Takt();u.starr=0;u.hiebzeit=u.wogezeit=99;u.urteil=u.brechbar=true;u.gesang=u.ansage=Fahrt.UrteilDauer;
   float verlust=0;for(int i=0;i<190;i++){u.hiebzeit=u.wogezeit=99;u.alarm=5;f.p.hp=f.fx.hp;if(stoeren&&i==40)f.Treffer(u,3,0);m.Takt();verlust=Max(verlust,f.fx.hp-f.p.hp);}
   aus=!u.urteil&&!u.brechbar;return verlust;
  }
  float voll=Urteil(false,out bool aus1),gebrochen=Urteil(true,out bool aus2);
  m.Fall(voll>1&&gebrochen<=voll*.05f&&aus1&&aus2,"Schwerer Treffer bricht das Urteil ab, statt es auszulösen","Schaden ungestört "+voll.ToString("F0")+", unterbrochen "+gebrochen.ToString("F0"));
  // Gruppengegner (O99): Weit vom Heimort weggezogen kämpft er weiter, statt zu heilen; allein gelassen gibt er auf; quer durchs Land kehrt er heim.
  m.Frisch(0);var fern=f.g.Nahe(f.p.ort+Fahrt.Richtung(0)*50,1,f.Offen,f.p.ort+Fahrt.Richtung(0)*50);
  var gr=m.Gegner(2,3);f.Gruppengegner(gr,25,.01f,2);gr.kraft=.01f;gr.heim=fern;gr.alarm=5;gr.kennt=true;gr.hp=gr.max*.5f;float weitweg=Vector2.Distance(fern,f.p.ort),halb=gr.hp;bool wach=true;
  for(int i=0;i<600;i++){f.p.hp=f.fx.hp;m.Takt();wach&=gr.alarm>0;}
  m.Fall(weitweg>38&&wach&&gr.hp<=halb,"Gruppengegner vergisst niemanden, der bei ihm kämpft","Heimort "+weitweg.ToString("F0")+" m entfernt, wach "+wach+", Leben "+(100*gr.hp/gr.max).ToString("F0")+" %");
  gr.ort=f.p.ort+Fahrt.Richtung(PI)*3;gr.alarm=5;gr.hp=halb;var alt=f.p.ort;gr.heim=alt+Fahrt.Richtung(0)*72;f.p.hp=f.fx.hp;m.Takt();
  m.Fall(gr.hp==gr.max&&gr.ort==gr.heim&&gr.alarm<=0,"Quer durchs Land gezogen kehrt er heil heim","Leben "+(100*gr.hp/gr.max).ToString("F0")+" %");
  m.Frisch(0);var al=m.Gegner(2,3);f.Gruppengegner(al,25,.01f,2);al.kraft=.01f;al.alarm=5;al.kennt=true;al.hp=al.max*.5f;f.p.ort=al.heim+Fahrt.Richtung(0)*50;m.Lauf(12);
  m.Fall(al.hp==al.max&&al.alarm<=0,"Gruppengegner gibt auf, wenn niemand mehr da ist","Leben "+(100*al.hp/al.max).ToString("F0")+" %, Abstand "+Vector2.Distance(al.ort,al.heim).ToString("F1")+" m");
 }
 static void Abwehr(Kampfmessung m){
  var f=m.f;
  // Gleicher angesagter Schlag: stehen, ausweichen, Schild.
  float[] w=new float[3];float rest=0;
  for(int j=0;j<3;j++){
   m.Frisch(0);var z=m.Gegner(0,1.4f);z.warten=1e6f;
   f.k.zeichen.Add(new Zeichen{form="disc",art="hit",dauer=.5f,r=2.4f,ort=f.p.ort,wer=z.id,c=z.farbe,schaden=60});
   if(j==2){f.Wirke(4,null,null,false,0);}
   for(int i=0;i<60;i++){if(j==1&&i==24)f.Wirke(6,null,Fahrt.Richtung(PI),false,0);m.Takt();}
   w[j]=m.schaden;if(j==2)rest=f.p.schild;
  }
  m.Fall(w[0]>0,"Angesagter Schlag trifft die stehende Figur","Schaden "+w[0]);
  m.Fall(w[1]==0,"Ausweichen im Schlag verhindert Schaden","Schaden "+w[1]);
  m.Fall(w[2]==0&&m.geblockt>0&&rest>0,"Schutzhülle fängt den Schlag","Schaden "+w[2]+", Rest der Hülle "+rest.ToString("F0"));
  // Ausweichen bricht einen noch nicht ausgelösten Zauber ab und erstattet ihn.
  m.Frisch(0);var q=m.Gegner(0,6,ruhig:true);float vorher=f.p.fokus;f.Wirke(3,q.ort,null,false,q.id);f.Wirke(6,null,Fahrt.Richtung(PI),false,0);float zurueck=f.p.fokus;m.Lauf(3);
  m.Fall(Abs(zurueck-vorher)<.01f&&q.hp==q.max&&f.p.cd[3]<=0,"Ausweichen bricht den Zauber ab und erstattet Fokus","Fokus "+vorher.ToString("F0")+" zu "+zurueck.ToString("F0")+", Schaden "+(q.max-q.hp));
  // Außerhalb der gezeichneten Fläche kein Schaden, innerhalb schon. Alle drei Formen.
  foreach(string form in new[]{"disc","arc","line"})foreach(bool drin in new[]{false,true}){
   m.Frisch(0);var z=m.Gegner(0,7);z.warten=1e6f;z.starr=1e6f;
   var von=f.p.ort-Fahrt.Richtung(0)*(drin?1.5f:form=="line"?5.4f:3.4f);
   f.k.zeichen.Add(new Zeichen{form=form,art="hit",dauer=.4f,r=2.5f,lang=4.5f,breit=.6f,bogen=.8f,winkel=0,ort=von,wer=z.id,c=z.farbe,schaden=60});
   m.Lauf(1);m.Fall(drin==(m.schaden>0),"Warnfläche "+form+(drin?" innen":" außen"),"Schaden "+m.schaden);
  }
  // Trank: heilt, zählt herunter, sperrt die Wiederholung.
  m.Frisch(0);f.p.hp=f.fx.hp*.3f;int fl=f.p.traenke;float hp=f.p.hp;bool t1=f.Trank(),t2=f.Trank();
  m.Fall(t1&&!t2&&f.p.traenke==fl-1&&f.p.hp>hp,"Trank heilt einmal","Leben "+hp.ToString("F0")+" zu "+f.p.hp.ToString("F0")+", Flaschen "+fl+" zu "+f.p.traenke);
 }
 // Ausrüstungsprofile: Spezialzauber gegen ein Ziel im Rücken. Schaden am Ziel, und die Figur wendet sich gezielten Schüssen zu.
 static void Klassen(Kampfmessung m){
  var f=m.f;var alt=(int[])f.s.aktiv.Clone();
  foreach(string rolle in new[]{Ausruestungsprofile.Magie,Ausruestungsprofile.Bogen,Ausruestungsprofile.Krieger}){
   m.Frisch(0);Array.Clear(f.s.aktiv,0,f.s.aktiv.Length);
   m.Fall(f.RolleWaehlen(rolle)&&f.s.stil==Ausruestungsprofile.Stil(rolle),"Profil "+rolle,"Stil "+Fahrt.Stile[f.s.stil]);
   foreach(int i in new[]{0,1,2,3,5}){
    m.Frisch(f.s.stil);var z=m.Gegner(0,rolle==Ausruestungsprofile.Bogen?5f:1.6f,richtung:PI,ruhig:true);
    bool los=f.Wirke(i,z.ort,null,false,z.id);float ab=-1;
    for(int n=0;n<200;n++){bool vor=f.p.gesendet;m.Takt();if(!vor&&f.p.gesendet)ab=Abs(Fahrt.Abstand(f.p.winkel,Fahrt.Winkel(z.ort-f.p.ort)))*Rad2Deg;}
    bool gezielt=i<2||i==3||rolle==Ausruestungsprofile.Bogen;
    m.Fall(los&&z.hp<z.max&&(!gezielt||ab<5),"Profil "+rolle+": "+f.Titel(i)+" nach hinten","Schaden "+(z.max-z.hp).ToString("F0")+", Figur zum Ziel "+ab.ToString("F0")+" Grad");
   }
  }
  f.s.ausruestungsRolle="";f.s.aktiv=alt;f.Werte();
 }
 static void Ausgang(Kampfmessung m){
  var f=m.f;
  // Sieg je Stil gegen einen echten Gegner: genau ein Sieg, Erfahrung, keine Nachwirkung des Gefallenen.
  for(int stil=0;stil<4;stil++){
   m.Frisch(stil);var z=m.Gegner(0,3);z.alarm=5;int siege=f.s.siege,lv=f.s.level;float xp=f.s.xp;
   float t0=f.k.zeit;for(int i=0;i<3600&&z.hp>0;i++){m.Takt(default,true,false,z);f.p.hp=f.fx.hp;}
   float dauer=f.k.zeit-t0;m.Lauf(1);float nach=m.schaden;m.Lauf(4);
   m.Fall(z.hp<=0&&m.siege==1&&f.s.siege==siege+1&&(f.s.xp!=xp||f.s.level>lv)&&m.schaden==nach&&f.k.gefahr==0,
    Fahrt.Stile[stil]+": Sieg über "+z.name,"nach "+dauer.ToString("F1")+" s, Siege "+m.siege+", Schaden danach "+(m.schaden-nach)+", Gefahr "+f.k.gefahr);
  }
  // Bosse: Phasen 1 und 2 in Reihenfolge, Sieg bucht den Boss.
  for(int b=0;b<3;b++){
   m.Frisch(1);var z=m.Gegner(9+b,5);z.alarm=5;int p1=0;bool folge=true;
   for(int i=0;i<18000&&z.hp>0;i++){int alt=z.phase;m.Takt(default,true,true,z);f.p.hp=f.fx.hp;z.alarm=5;if(z.phase!=alt){p1++;folge&=z.phase==alt+1;}}
   m.Fall(z.hp<=0&&p1==2&&folge&&f.k.tot[b],"Boss "+z.name,"Phasenwechsel "+p1+", gebucht "+f.k.tot[b]+", Treffer erhalten "+m.treffer);
  }
  // Niederlage und Rückkehr.
  m.Frisch(0);var g=m.Gegner(0,1.5f);g.alarm=5;f.p.hp=1;int tode=f.s.tode;m.Lauf(15,()=>m.tode>0);bool weg=f.p.hp<=0;m.Lauf(2);
  int tot=m.tode;f.Zurueck();
  m.Fall(weg&&tot==1&&f.s.tode==tode+1&&f.p.hp==f.fx.hp&&g.hp==g.max&&f.k.zeichen.Count==0,"Niederlage und Rückkehr",
   "Tode "+tot+", Leben danach "+f.p.hp.ToString("F0")+"/"+f.fx.hp+", Gegner "+g.hp+"/"+g.max);
  // Mitten im Kampf sichern und laden: gleiche Gegner, gleiches Leben, der Kampf geht weiter.
  m.Frisch(0);var v=m.Gegner(9,5);v.alarm=5;m.Lauf(3,haupt:true,z:v);f.p.hp=f.fx.hp*.6f;
  var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));var n=new Fahrt(0,0,2,6088227,kopie);var nv=n.k.Wacht(v.id);
  bool gleich=nv!=null&&v.hp>0&&v.hp<v.max&&Abs(nv.hp-v.hp)<.01f&&Abs(n.p.hp-f.p.hp)<.01f&&Vector2.Distance(n.p.ort,f.p.ort)<.4f;
  if(nv!=null)for(int i=0;i<18000&&nv.hp>0;i++){n.Tick(Fahrt.Takt,default,false,true,false,nv.ort,nv.id);n.p.hp=n.fx.hp;}
  m.Fall(gleich&&nv.hp<=0,"Laden mitten im Kampf",nv==null?"Gegner fehlt":"Leben Gegner "+v.hp.ToString("F0")+", Figur "+f.p.hp.ToString("F0")+", danach besiegt "+(nv.hp<=0));
 }
 // Derselbe Kampf durch die echte Reise: Figur, Anzeige, Effekte, Todesfenster und Rückkehr per Tastendruck.
 IEnumerator Spielkampf(Kampfmessung m){
  var f=new Fahrt(0,0,2,6088227);f.s.level=5;Einschiffen(f);yield return null;
  var n=new Kampfmessung(f);
  for(int stil=3;stil>=0;stil--){
   n.Frisch(stil);var z=n.Gegner(6,stil==2?3f:6f,true,PI*.5f);z.alarm=5;
   for(int i=0;i<8;i++){Bildgang(Fahrt.Takt);if(i%4==0)yield return null;}
   float dreh=180,winkel=0,leben=f.p.hp;int bilder=0;
   for(int i=0;i<3600&&z.hp>0&&f.p.hp>0;i++){
    // Prüfläufe nehmen keine Maus an. Der Hauptangriff wird deshalb wie bei gehaltener Maustaste direkt ausgelöst.
    f.Wirke(0,z.ort,null,true,z.id);bool vor=f.p.gesendet;Bildgang(Fahrt.Takt);bilder++;
    if(stil==2&&Vector2.Distance(z.ort,f.p.ort)>z.r+1.7f)f.p.ort=f.g.Gehe(f.p.ort,(z.ort-f.p.ort).normalized*.1f,.341f,f.Offen);
    if(!vor&&f.p.gesendet&&f.p.kunst>=0){winkel=Abs(DeltaAngle(held.ort.eulerAngles.y,180-Fahrt.Winkel(z.ort-f.p.ort)*Rad2Deg));dreh=Min(dreh,winkel);}
    if(f.p.hp<f.fx.hp*.3f)f.p.hp=f.fx.hp;
    if(i%12==0)yield return null;
   }
   Foto("Kampf"+stil);
   m.Fall(z.hp<=0&&fenster==""&&dreh<25,"Im Spiel, "+Fahrt.Stile[stil]+": Sieg über "+z.name,bilder+" Takte, kleinster Winkel der Figur zum Ziel "+dreh.ToString("F0")+" Grad, Fenster '"+fenster+"'");
   if(stil>0)continue;
   // Niederlage im Spiel.
   n.Frisch(stil);z=n.Gegner(0,1.5f);z.alarm=5;f.p.hp=1;int wart=0;
   while(f.p.hp>0&&wart++<900){Bildgang(Fahrt.Takt);if(wart%12==0)yield return null;}
   for(int i=0;i<30;i++){Bildgang(Fahrt.Takt);if(i%12==0)yield return null;}
   bool offen=fenster=="tod";Foto("Niederlage");
   Prueftaste(KeyCode.Return);for(int i=0;i<20;i++){Bildgang(Fahrt.Takt);if(i%5==0)yield return null;}
   m.Fall(offen&&fenster==""&&fahrt==f&&f.p.hp==f.fx.hp&&Vector2.Distance(f.p.ort,f.g.altar.P)<.5f,"Im Spiel: Niederlage, Fenster und Rückkehr",
    "Fenster tod "+offen+", danach '"+fenster+"', Leben "+f.p.hp.ToString("F0")+"/"+f.fx.hp+", Abstand zum Altar "+Vector2.Distance(f.p.ort,f.g.altar.P).ToString("F2")+" m");
  }
 }
}
}
