using System;
using System.IO;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
namespace Aschflut {
public partial class Ablauf {
 // Normaljagd: alle drei Heldinnen jagen den Glockenbruch ohne Wertänderung durch: echte Wege, Angriffe, Ausweichen,
 // Tränke, Beute, Werkbank, Anlegen und Neuladen. Nur Tick, Wirke, Trank, Weg, Rune und Schmiede-Aufrufe der Fahrt.
 // Jeder Tod, jede Blockade und jedes Zeitlimit bricht mit genauem Grund ab (Exit 11 über den Prüffehler-Haken).
 sealed class NjBot {
  public Fahrt f;public readonly int hero;public float wallMax=55;
  public float t;public long n;
  readonly float wall0=Time.realtimeSinceStartup;
  public int nr,kills,gesamtTraenke,gesamtRollen;public float gesamtSchaden;
  float schaden,hpMin;int traenke,rollen;string letzter="?",tod;bool brunnen;
  readonly List<Wache> alarm=new List<Wache>(),uebersprungen=new List<Wache>();
  readonly List<Lose> ignoriert=new List<Lose>();
  readonly HashSet<Wache> abgewiesen=new HashSet<Wache>(),fern=new HashSet<Wache>();
  public NjBot(Fahrt f,int hero){this.f=f;this.hero=hero;}
  Wanderin P=>f.p;
  public string Name=>f.w.cast[hero].name+"/"+Fahrt.Stile[f.s.stil];

  void Scheitern(string grund){
   string kopf="Normaljagd "+Name+" FEHL · Lv "+f.s.level+" · "+t.ToString("F1")+" s · "+n+" Ticks · HP "+Mathf.RoundToInt(P.hp)+"/"+f.fx.hp+
     " · Ort "+P.ort+" · Begegnung "+nr+" · Tode "+f.s.tode;
   Log(kopf+" · "+grund);
   throw new InvalidDataException(kopf+" · "+grund);
  }
  void Schritt(Vector2 lauf,bool haupt,bool zweit,Vector2? ziel,int nummer){
   f.Tick(Fahrt.Takt,lauf,false,haupt,zweit,ziel,nummer);
   t+=Fahrt.Takt;n++;
   foreach(var v in f.ausgabe){
     if(v.art=="hurt"){schaden+=v.id;gesamtSchaden+=v.id;letzter=v.text??"?";}
     else if(v.art=="step"){rollen++;gesamtRollen++;}
     else if(v.art=="potion"){traenke++;gesamtTraenke++;}
     else if(v.art=="well")brunnen=true;
     else if(v.art=="death")tod=v.text;
     else if(v.art=="kill")kills++;
   }
   f.ausgabe.Clear();
   if(P.hp<=0)Scheitern("Spielerin gestorben durch "+(tod??letzter)+" (letzter Treffer "+letzter+", Schaden dieser Begegnung "+Mathf.RoundToInt(schaden)+")");
   if(P.hp<hpMin)hpMin=P.hp;
   if((n&255)==0){
     if(Time.realtimeSinceStartup-wall0>wallMax)Scheitern("Zeitbudget "+wallMax+" s Echtzeit überschritten");
     if(t>6000)Scheitern("Simulationslimit 6000 s überschritten");
   }
  }

  void Sammle(){
   alarm.Clear();
   foreach(var m in f.k.gegner)if(m.hp>0&&m.alarm>0&&!abgewiesen.Contains(m)&&(m.Boss>=0||Vector2.Distance(m.ort,P.ort)<16))alarm.Add(m);
  }
  bool AlarmNah(){
   foreach(var m in f.k.gegner)if(m.hp>0&&m.alarm>0){
     float d=Vector2.Distance(m.ort,P.ort);
     if(d<(fern.Contains(m)?7f:14f))return true;
   }
   return false;
  }
  // Verfolgung pro Ziel: begehbarer Weg zur aktuellen Position, neu geplant bei Zielbewegung; false = Ziel aufgeben (nur Nicht-Bosse).
  Wache jagdZiel;Vector2 planZiel;float planT,fortT,fortBest;int planFehl;
  bool Verfolge(Wache z,float dist,bool angriffsnah){
   if(jagdZiel!=z){jagdZiel=z;planFehl=0;fortT=t;fortBest=dist;planT=-99;f.Stopp();}
   if(angriffsnah||dist<fortBest-1f){fortBest=Mathf.Min(fortBest,dist);fortT=t;}
   if(z.Boss<0&&!angriffsnah&&t-fortT>14f)return false;
   if(f.route.Count==0||t-planT>1.5f||Vector2.Distance(planZiel,z.ort)>2.5f){
    planZiel=z.ort;planT=t;
    if(f.Weg(z.ort))planFehl=0;
    else if(++planFehl>=3&&z.Boss<0)return false;
   }
   return true;
  }
  float Straf(Vector2 q){
   float s=0;
   foreach(var z in f.k.zeichen){
     float rest=z.dauer-z.zeit;if(rest>1.7f)continue;
     if(z.Trifft(q,.5f))s+=rest<.6f?3f:1.5f;
   }
   foreach(var r in f.k.reste)if(r.Trifft(q,.5f))s+=1.5f;
   foreach(var e in f.k.strahlen)if(e.feind){
     var d=q-e.ort;float a=Vector2.Dot(d,e.richtung);
     if(a>-.4f&&a<e.tempo*.7f&&Mathf.Abs(d.x*e.richtung.y-d.y*e.richtung.x)<.9f)s+=2f;
   }
   foreach(var m in alarm)if(Vector2.Distance(q,m.ort)<m.r+.75f)s+=.8f;
   if(!f.g.Frei(q,.34f,f.Offen))s+=6f;
   return s;
  }
  // Restzeit bis zum nächsten Treffer an der eigenen Stelle (99 = keine Gefahr).
  float Eile(){
   float e=99;var o=P.ort;
   foreach(var z in f.k.zeichen){float rest=z.dauer-z.zeit;if(rest<e&&z.Trifft(o,.2f))e=rest;}
   foreach(var r in f.k.reste)if(r.Trifft(o,.2f))e=Mathf.Min(e,.5f);
   foreach(var s in f.k.strahlen)if(s.feind){
     var d=o-s.ort;float a=Vector2.Dot(d,s.richtung);
     if(a>-.4f&&a<s.tempo*.45f&&Mathf.Abs(d.x*s.richtung.y-d.y*s.richtung.x)<.75f)e=Mathf.Min(e,Mathf.Max(0,a)/Mathf.Max(1,s.tempo));
   }
   return e;
  }
  Vector2 Wahl(Vector2 wunsch,float laenge,out float kosten){
   Vector2 best=default;kosten=float.MaxValue;var o=P.ort;
   bool w=wunsch.sqrMagnitude>.0001f;float wa=w?Fahrt.Winkel(wunsch):0;
   for(int i=0;i<=16;i++){
     Vector2 c;
     if(i==16){if(!w)break;c=wunsch.normalized;}else c=Fahrt.Richtung(i*Mathf.PI/8);
     float k0=Straf(o+c*laenge)+.5f*Straf(o+c*laenge*.5f);
     if(w)k0+=.45f*Mathf.Abs(Fahrt.Abstand(Fahrt.Winkel(c),wa));
     if(k0<kosten){kosten=k0;best=c;}
   }
   return best;
  }

  // Ein Kampftakt gegen z: Ausweichen, Trank, Fähigkeiten, Abstand, danach der normale Tick mit Haupt- und Zweitangriff.
  void Takt(Wache z){
   var p=P;var fx=f.fx;int stil=f.s.stil;
   Vector2 zo=z.ort;float dist=Vector2.Distance(p.ort,zo);bool sicht=f.Sicht(p.ort,zo);
   float hq=p.hp/fx.hp,eile=Eile();
   Vector2 lauf=default;float c;
   if(eile<=.3f&&p.hueter<=0&&p.schub<=0){
     var r=Wahl(default,4.2f,out c);
     if(r!=default)f.Wirke(6,null,r,true);
   }
   if(eile<1f&&p.schub<=0){
     var r=Wahl(default,2.4f,out c);
     if(c<Straf(p.ort)*1.5f-.01f)lauf=r;
   }else{
     float soll=stil==1?9f:stil==2?z.r+1.5f:6.5f;
     float reichweite=stil==1?14f:stil==2?13f:11.8f;
     bool nah=sicht&&dist<reichweite-.5f+z.r;
     if(!nah){
       if(!Verfolge(z,dist,false)){
         abgewiesen.Add(z);fern.Add(z);if(!uebersprungen.Contains(z))uebersprungen.Add(z);
         f.Stopp();Log("Normaljagd "+Name+" Ziel aufgegeben (nicht erreichbar/zu fern): "+z.name+" · Abstand "+dist.ToString("F1")+" · Sicht "+sicht);
         return;
       }
     }else{
       fortT=t;
       if(stil!=2&&dist<soll-2.5f)lauf=Wahl(p.ort-zo,2.4f,out c);
     }
   }
   if(hq<.5f&&p.traenke>0&&p.trankzeit<=0&&eile>.6f)f.Trank();
   if(hq<.7f)f.Wirke(4,null,null,true,z.id);
   if(sicht&&dist<11.5f)f.Wirke(3,zo,null,true,z.id);
   if(dist<fx.radius+z.r)f.Wirke(2,zo,null,true,z.id);
   if(dist<5.5f+z.r)f.Wirke(5,zo,null,true,z.id);
   bool chase=f.route.Count>0&&lauf==default;
   bool haupt=!chase&&sicht&&dist<(stil==1?14f:stil==2?13f:11.8f)+z.r;
   bool zweit=!chase&&sicht&&(stil==2?dist<z.r+3.1f&&(hq<.8f||alarm.Count>1)||hq<.5f:p.fokus>=fx.kosten[1]+10);
   Schritt(lauf,haupt,zweit,zo,z.id);
  }

  // Eine Begegnung: Kampf, bis kein alarmierter Gegner mehr lebt und das Ziel gefallen ist.
  public void Kampf(Wache erster,float limit,string art){
   nr++;float t0=t;long n0=n;int k0=kills;schaden=0;hpMin=P.hp;traenke=rollen=0;letzter="?";tod=null;
   var namen=new List<string>();string ort="Zone "+f.g.Bezirk(P.ort);int lv0=f.s.level;
   for(;;){
     Sammle();Wache z=null;
     foreach(var m in alarm)if(m.Boss>=0){z=m;break;}
     if(z==null){float b=999;foreach(var m in alarm){float d=Vector2.Distance(m.ort,P.ort);if(d<b){b=d;z=m;}}}
     if(z==null&&erster!=null&&erster.hp>0&&!abgewiesen.Contains(erster))z=erster;
     if(z==null)break;
     string nm=z.name+(z.Boss>=0?" (Boss)":z.elite?" (Elite)":z.ruf?" (Ruf)":"");
     if(!namen.Contains(nm))namen.Add(nm);
     if(t-t0>limit)Scheitern("Zeitlimit "+limit+" s in Begegnung "+string.Join(", ",namen)+" · "+z.name+" HP "+Mathf.RoundToInt(z.hp)+"/"+Mathf.RoundToInt(z.max)+" · Abstand "+Vector2.Distance(P.ort,z.ort).ToString("F1")+" · Sicht "+f.Sicht(P.ort,z.ort));
     Takt(z);
   }
   Log("Normaljagd "+Name+" Begegnung "+nr+" ["+art+"] "+string.Join(", ",namen)+" · "+ort+" · SIEG · "+(t-t0).ToString("F1")+" s / "+(n-n0)+" Ticks · HP min "+
     Mathf.RoundToInt(hpMin)+"/"+f.fx.hp+" · Schaden "+Mathf.RoundToInt(schaden)+" · Tränke "+traenke+" · Ausweichen "+rollen+" · Tötungen "+(kills-k0)+
     " · Lv "+lv0+"→"+f.s.level+" · Grund: alle alarmierten Gegner besiegt");
  }

  // 1 = angekommen, 0 = Kampf droht, -1 = kein Weg (nur bei weich).
  int Gehe(Vector2 ziel,float nah,int auftrag=-1,Func<bool> erfuellt=null,bool weich=false){
   float t1=t,t2=t;int plan=0;Vector2 letztePos=P.ort;
   if(!f.Weg(ziel,auftrag)){if(weich)return -1;Scheitern("Kein Weg zu "+ziel);}
   for(;;){
     bool fertig=erfuellt!=null?erfuellt():Vector2.Distance(P.ort,ziel)<nah;
     if(fertig){f.Stopp();return 1;}
     if(AlarmNah()){f.Stopp();return 0;}
     if(t-t1>300)Scheitern("Zeitlimit beim Gehen nach "+ziel);
     if(t-t2>3){
       if(Vector2.Distance(P.ort,letztePos)<.25f||f.route.Count==0&&f.schritt<0){
         if(++plan>4){if(weich){f.Stopp();return -1;}Scheitern("Blockiert auf dem Weg nach "+ziel+" (Abstand "+Vector2.Distance(P.ort,ziel).ToString("F1")+")");}
         if(!f.Weg(ziel,auftrag)){if(weich)return -1;Scheitern("Kein Weg mehr nach "+ziel);}
       }
       letztePos=P.ort;t2=t;
     }
     Schritt(default,false,false,null,0);
   }
  }

  public void Heilen(){
   if(P.hp>=f.fx.hp*.8f&&P.traenke>=2)return;
   Gebiet.Stelle q=null;foreach(var a in f.g.shrines)if(a.id==1)q=a;
   if(q==null)Scheitern("Quellstein fehlt");
   brunnen=false;
   for(int i=0;i<8&&!brunnen;i++){
     int r=Gehe(q.P,2f,1,()=>brunnen);
     if(r==0)Kampf(null,150,"Überfall");
     else if(r<0)Scheitern("Quellstein nicht erreichbar");
   }
   if(!brunnen)Scheitern("Quellstein ohne Wirkung");
  }

  public void Ausruesten(){
   for(int sl=0;sl<6;sl++){
     Fund best=null;
     foreach(var a in f.s.besitz)if(a.slot==sl&&(best==null||a.Guete>best.Guete))best=a;
     var cur=f.s.Getragen(sl);
     if(best!=null&&(cur==null||best.Guete>cur.Guete))f.Trage(best);
   }
  }
  void Zerlegen(){
   foreach(var a in new List<Fund>(f.s.besitz))
     if(a.schmuck==0&&a.rank<5&&!a.fest&&Array.IndexOf(f.s.aktiv,a.id)<0)f.Zerlege(a);
  }
  public void Pluendern(){
   for(int i=0;i<80;i++){
     Lose l=null;float b=60;
     foreach(var q in f.k.beute){float d=Vector2.Distance(P.ort,q.ort);if(d<b&&!ignoriert.Contains(q)){b=d;l=q;}}
     if(l==null)return;
     if(f.s.Tasche>=Fahrt.Platz-1){Ausruesten();Zerlegen();}
     int r=Gehe(l.ort,2f,Fahrt.ErstesTeil+l.teil.id,()=>!f.k.beute.Contains(l),true);
     if(r==0)return;
     if(r<0||f.k.beute.Contains(l)){ignoriert.Add(l);Log("Normaljagd "+Name+" Beute nicht erreichbar: "+l.teil.name);}
   }
  }
  public void Vorbereiten(){
   Pluendern();Ausruesten();
   int r=Gehe(f.g.altar.P,3f,-1,null,false);
   if(r==0){Kampf(null,150,"Überfall");r=Gehe(f.g.altar.P,3f);}
   Check(f.Daheim,"Altar nicht erreicht");
   int gebaut=0;
   for(int rz=0;rz<9;rz++)while(f.JagdKann(rz)){var a=f.Jagdschmiede(rz);if(a==null)break;gebaut++;Log("Normaljagd "+Name+" gefertigt: "+a.name+" Güte "+a.Guete);}
   Ausruesten();Zerlegen();
   for(int i=0;i<40;i++){
     Fund b=null;
     for(int sl=0;sl<6;sl++){var a=f.s.Getragen(sl);if(a!=null&&a.up<3&&a.Preis<=f.s.splitter&&(b==null||a.Preis<b.Preis))b=a;}
     if(b==null||!f.Schmiede(b))break;
   }
   int[] prio={0,2,3,1,4,5};
   while(f.s.Punkte>0){bool getan=false;foreach(int i in prio)if(f.Rune(i,1)){getan=true;break;}if(!getan)break;}
   Heilen();
   Log("Normaljagd "+Name+" Vorbereitung · Lv "+f.s.level+" · HP "+f.fx.hp+" · Kraft "+f.fx.kraft+" · gefertigt "+gebaut+" · Splitter "+f.s.splitter+" · Punkte frei "+f.s.Punkte+" · Tasche "+f.s.Tasche);
  }

  // Ein Jagdziel der Serie: hin, kämpfen, Beute holen. false = Serie abgearbeitet.
  public bool JagdSchritt(int serie){
   Wache z=null;float best=1e9f;bool elite=false;
   foreach(var m in f.k.gegner){
     if(m.hp<=0||m.ruf||m.Boss>=0||m.k/3!=serie||uebersprungen.Contains(m))continue;
     float d=Vector2.Distance(m.ort,P.ort);
     if(z==null||(elite&&!m.elite)||(elite==m.elite&&d<best)){z=m;best=d;elite=m.elite;}
   }
   if(z==null)return false;
   Heilen();
   int r=Gehe(z.ort,9f,-1,null,true);
   if(r<0){uebersprungen.Add(z);Log("Normaljagd "+Name+" übersprungen (kein Weg): "+z.name+(z.elite?" (Elite)":""));return true;}
   Kampf(z,z.elite?240:150,z.elite?"Elite":"Jagd");
   Pluendern();Ausruesten();
   return true;
  }

  public void Boss(int b){
   if(f.k.tot[b])return;
   var zone=f.g.zones[f.g.bosses[b].zone];
   for(int versuch=0;versuch<6&&!f.k.tot[b];versuch++){
     Heilen();
     var m=f.k.gegner.Find(a=>a.Boss==b);
     Check(m!=null,"Boss "+b+" fehlt");
     int r=Gehe(zone.P,8f);
     Kampf(m,420,"Boss "+f.g.bosses[b].name);
   }
   if(!f.k.tot[b])Scheitern("Boss "+f.g.bosses[b].name+" nach 6 Versuchen nicht besiegt");
   Pluendern();Ausruesten();
  }

  // Sichern und Fortsetzen wie beim Titel: Stand als Text hin und zurück, neue Fahrt aus dem geladenen Stand.
  public void Neustart(){
   var s=f.s;int lv=s.level,bes=s.besitz.Count,sp=s.splitter;
   var vor=(int[])s.vorrat.Clone();var akt=(int[])s.aktiv.Clone();var tot=(bool[])f.k.tot.Clone();
   var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));
   Spielstand.Teste(kopie,hero);
   f=new Fahrt(hero,0,2,6088227+hero,kopie);
   var g=f.s;
   bool gleich=g.level==lv&&g.besitz.Count==bes&&g.splitter==sp&&Array.TrueForAll(new[]{0,1,2},i=>f.k.tot[i]==tot[i]);
   for(int i=0;i<6;i++)gleich&=g.vorrat[i]==vor[i]&&g.aktiv[i]==akt[i];
   if(!gleich)Scheitern("Neuladen verändert den Stand");
   ignoriert.Clear();uebersprungen.Clear();abgewiesen.Clear();fern.Clear();jagdZiel=null;
   Log("Normaljagd "+Name+" neu geladen · Lv "+lv+" · Besitz "+bes+" · Bosse "+(tot[0]?1:0)+(tot[1]?1:0)+(tot[2]?1:0));
  }
 }

 IEnumerator Normaljagd(){
  Check(Test,"Nur im Prüfordner");
  float start=Time.realtimeSinceStartup;int[] stufe=new int[3];
  for(int hero=0;hero<3;hero++){
   var hv=(double[])Haltbarkeit.Bilanz.Clone();
   var f=new Fahrt(hero,0,2,6088227+hero);f.s.modus=0;f.s.stil=hero;
   Check(f.g.Bruch&&f.g.bosses.Length==3&&f.k.gegner.Count>3,"Glockenbruch geladen");
   var bot=new NjBot(f,hero);
   float h0=Time.realtimeSinceStartup;
   Log("Normaljagd "+bot.Name+" Start · Lv "+f.s.level+" · HP "+f.fx.hp+" · Kraft "+f.fx.kraft+" · Gegner "+f.k.gegner.Count);
   yield return null;
   foreach(int serie in new[]{0,1,2}){
    while(bot.JagdSchritt(serie))yield return null;
    bot.Vorbereiten();yield return null;
    bot.Boss(serie);yield return null;
    bot.Vorbereiten();yield return null;
    bot.Neustart();yield return null;
   }
   f=bot.f;
   Check(f.k.gewonnen&&f.k.tot[0]&&f.k.tot[1]&&f.k.tot[2],"Alle drei Bosse besiegt "+bot.Name);
   Check(f.s.tode==0,"Keine Tode "+bot.Name);
   stufe[hero]=f.s.level;
   var hb=Haltbarkeit.Bilanz;Log("Normaljagd "+bot.Name+" Haltbarkeit · Rüstung "+(hb[0]-hv[0]).ToString("F1")+" · Niederlagen "+(hb[1]-hv[1]).ToString("F1")+" · Waffe "+(hb[2]-hv[2]).ToString("F1")+" Tausendstel in "+bot.t.ToString("F0")+" s");
   Log("Normaljagd "+bot.Name+" ERFOLG · Lv "+f.s.level+" · "+bot.t.ToString("F0")+" s Spielzeit · "+bot.n+" Ticks · "+(Time.realtimeSinceStartup-h0).ToString("F1")+" s Echtzeit · Begegnungen "+bot.nr+
     " · Schaden gesamt "+Mathf.RoundToInt(bot.gesamtSchaden)+" · Tränke "+bot.gesamtTraenke+" · Ausweichen "+bot.gesamtRollen+" · Tötungen "+bot.kills);
   yield return null;
  }
  Log("Normaljagd OK · Level "+stufe[0]+"/"+stufe[1]+"/"+stufe[2]+" · "+(Time.realtimeSinceStartup-start).ToString("F1")+" s Echtzeit");
  Application.Quit(0);
 }
}
}
