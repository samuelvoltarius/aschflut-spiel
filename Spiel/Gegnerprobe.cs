using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gegnerprobe (C13): Verteilung, Alltag, Wahrnehmung, Versteck, Hilferuf, Verbündete, Reichweite, Wände,
// Unterbrechung, Flucht, Rollen und der gleiche Kampf bei anderem Anmarsch, Reiz und Schwierigkeitsgrad.
// Jeder Fall mit Messwert, Exit 0 = alle bestanden, 2 = Abweichungen. Dazu Bilder der Posen je Art.
public partial class Ablauf {
 IEnumerator Gegnerprobe(){
  Bereit();
  if(Flag("--nurwaffen")){var w=new Kampfmessung(new Fahrt(0,0,2,6088227));yield return GpWaffen(w);Log("Gegnerprobe | Ergebnis | Fälle "+(w.faelle-w.fehler)+"/"+w.faelle);Application.Quit(w.fehler==0?0:2);yield break;}
  var f=new Fahrt(0,0,2,6088227);f.s.level=5;var m=new Kampfmessung(f);
  if(Flag("--nurarten")){GpArten(m);yield return GpFremdePosen(m);Log("Gegnerprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);yield break;}
  GpWelt(m);yield return null;
  GpSinne(m);yield return null;
  GpVerband(m);yield return null;
  GpWand(m);yield return null;
  GpKampf(m);yield return null;
  GpGegenfall(m);yield return null;
  yield return GpWaffen(m);
  GpArten(m);yield return null;
  yield return GpBilder(m);
  yield return GpFremdePosen(m);
  ZumTitel();
  Log("Gegnerprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle+" | Abweichungen "+m.fehler);
  Application.Quit(m.fehler==0?0:2);
 }
 static void GpWelt(Kampfmessung m){
  // Lebensraum: Glut nicht am Wasser, Nebel nur im feuchten Osten oder am Wasser, Horn nicht im Sumpf.
  var f=new Fahrt(0,0,2,6088227);int falsch=0;string wer="";
  foreach(var a in f.g.spawn){
   if(a.k>=9||a.elite)continue;var z=f.g.zones[a.zone];int art=a.k/3;
   bool ok=art==0?z.h>=5:art==1?z.h<5:z.h>=4;
   if(!ok){falsch++;wer+=" "+f.g.monsters[a.k].name+"@"+z.name;}
  }
  m.Fall(falsch==0,"Verteilung nach Lebensraum",f.g.spawn.Length+" Plätze, unpassend "+falsch+wer);
  // Zwei Minuten Alltag, Figur steht 25 m neben dem Kohlenwald.
  var ort=f.g.Nahe(new Vector2(-10,40),.4f,false,f.g.altar.P);f.p.ort=ort;
  var beob=f.k.gegner.FindAll(q=>q.zone==1||q.zone==3||q.zone==23);var weg=new float[beob.Count];var fern=new float[beob.Count];var arten=new HashSet<Tat>[beob.Count];
  for(int i=0;i<beob.Count;i++)arten[i]=new HashSet<Tat>();
  float hp=f.p.hp;int alarm=0,wand=0;
  for(int t=0;t<7200;t++){
   var alt=beob.ConvertAll(q=>q.ort);f.Tick(Fahrt.Takt);f.ausgabe.Clear();f.p.ort=ort;
   for(int i=0;i<beob.Count;i++){var q=beob[i];weg[i]+=Vector2.Distance(alt[i],q.ort);fern[i]=Max(fern[i],Vector2.Distance(q.ort,q.heim)-Fahrt.Revier(q));arten[i].Add(q.tat);if(q.alarm>0)alarm++;if(!f.g.Frei(q.ort,q.r-.01f,f.Offen))wand++;}
  }
  float wmin=Mathf.Min(weg),wmax=Mathf.Max(weg),fmax=Mathf.Max(fern);int amin=99;foreach(var h in arten)amin=Min(amin,h.Count);
  m.Fall(wmin>4&&fmax<1.3f&&amin>=3&&alarm==0&&wand==0,"Alltag über 2 Minuten, "+beob.Count+" Tiere","Weg "+wmin.ToString("F1")+" bis "+wmax.ToString("F1")+" m, über Revier hinaus "+fmax.ToString("F2")+" m, mindestens "+amin+" Tätigkeiten, Alarm "+alarm+", im Hindernis "+wand);
 }
 static Wache GpTier(Kampfmessung m,int k,float d,float blick,float richtung=0,bool elite=false){
  var z=m.Gegner(k,d,elite,richtung);z.winkel=blick;z.tat=Tat.Wachen;z.tatzeit=1e6f;z.warten=0;return z;
 }
 static float GpBis(Kampfmessung m,float s,Func<bool> bis,Vector2 lauf=default,bool leise=false){
  int n=RoundToInt(s*60);for(int i=0;i<n;i++){if(bis())return i/60f;m.f.Tick(Fahrt.Takt,lauf,leise);foreach(var v in m.f.ausgabe)if(v.art=="hurt"){m.schaden+=v.id;m.treffer++;}m.f.ausgabe.Clear();}
  return bis()?s:-1;
 }
 static void GpSinne(Kampfmessung m){
  var f=m.f;float t;
  m.Frisch(0);var z=GpTier(m,0,5,PI);t=GpBis(m,3,()=>z.alarm>0);m.Fall(t>=0&&t<.3f,"Sicht von vorn, 5 m","Alarm nach "+t.ToString("F2")+" s");
  m.Frisch(0);z=GpTier(m,0,5,0);z.tat=Tat.Fressen;z.tatziel=z.ort;t=GpBis(m,3,()=>z.alarm>0||z.verdacht>0);m.Fall(t<0,"Stehend im Rücken, 5 m, unbemerkt","Ergebnis "+t.ToString("F2"));
  // Von hinten anlaufen gegen anschleichen: Abstand beim Bemerken.
  float[] ab=new float[2];
  for(int j=0;j<2;j++){m.Frisch(0);z=GpTier(m,2,9,0);z.tat=Tat.Fressen;z.tatziel=z.ort;var q=z;GpBis(m,12,()=>q.alarm>0||q.verdacht>0,Vector2.up,j==1);ab[j]=Vector2.Distance(q.ort,f.p.ort);}
  m.Fall(ab[0]>4&&ab[1]<2,"Anlaufen gegen Anschleichen","bemerkt bei "+ab[0].ToString("F1")+" m gegen "+ab[1].ToString("F1")+" m");
  // Zauber außer Sicht: Tier kommt nachsehen, kein sofortiger Alarm.
  m.Frisch(0);z=GpTier(m,0,9.2f,0);z.tat=Tat.Fressen;z.tatziel=z.ort;var vor=z.ort;f.Wirke(2);t=GpBis(m,2,()=>z.verdacht>0);float weg=0;GpBis(m,1.5f,()=>{weg=Vector2.Distance(vor,z.ort);return false;});
  m.Fall(t>=0&&weg>.8f,"Geräusch eines Zaubers in 9 m","aufmerksam nach "+t.ToString("F2")+" s, nachgegangen "+weg.ToString("F1")+" m");
  // Verstecken: gleicher Verfolger, einmal hinter ein Hindernis, einmal offen stehend.
  if(!GpWandpaar(f,2.4f,3.6f,out var a,out var b)){m.Fall(false,"Versteck","kein Hindernis gefunden");return;}
  float[] dauer=new float[2];float leer=-1;
  for(int j=0;j<2;j++){
   m.Frisch(0);z=f.Stelle(1,a,f.g.Bezirk(a));z.heim=a;z.warten=0;z.alarm=5.8f;z.kennt=true;z.reizort=a;z.starr=0;
   f.p.ort=j==0?b:a+(a-b).normalized*3;if(j==1&&!f.Sicht(a,f.p.ort))f.p.ort=f.g.Nahe(a+new Vector2(2.5f,0),.4f,false,a);
   z.winkel=Fahrt.Winkel(f.p.ort-a);var fest=f.p.ort;bool weg0=false;
   for(int i=0;i<1500;i++){f.p.hp=f.fx.hp;z.ort=z.alarm>0&&j==0&&i<30?a:z.ort;f.Tick(Fahrt.Takt);f.ausgabe.Clear();f.p.ort=fest;if(z.alarm<=0&&!weg0){dauer[j]=i/60f;weg0=true;leer=z.verdacht;}}
   if(!weg0)dauer[j]=99;
  }
  m.Fall(dauer[0]<20&&dauer[1]>20,"Versteck hinter Hindernis löst den Alarm, offenes Stehen nicht","verloren nach "+dauer[0].ToString("F1")+" s, offen "+(dauer[1]>90?"nie in 25 s":dauer[1].ToString("F1")+" s"));
 }
 // Zwei freie Punkte mit einem dicken Hindernis dazwischen.
 static bool GpWandpaar(Fahrt f,float von,float bis,out Vector2 a,out Vector2 b){
  a=b=default;
  foreach(var z in f.g.zones){
   if(z.id==0||f.g.Zu(z.id))continue;
   for(int i=0;i<400;i++){
    a=z.P+Fahrt.Richtung(i*2.399f)*(z.r*Sqrt(i/400f));if(!f.g.Frei(a,.75f,false))continue;
    for(int j=0;j<16;j++)for(float l=von;l<=bis;l+=.3f){b=a+Fahrt.Richtung(j*PI/8)*l;if(f.g.Frei(b,.4f,false)&&f.Verdeckt(a,b)&&f.g.Breite((a+b)/2)>0)return true;}
   }
  }
  return false;
 }
 static void GpVerband(Kampfmessung m){
  var f=m.f;
  for(int j=0;j<2;j++){
   m.Frisch(0);var a=GpTier(m,3,5,PI);var b=GpTier(m,3,12.5f,0,.5f);b.tat=Tat.Fressen;b.tatziel=b.ort;float dab=Vector2.Distance(a.ort,b.ort);
   int rufe=0;bool gehoert=false;
   for(int i=0;i<150;i++){if(j==1&&i==20)f.Treffer(a,1.6f,0xffffff,.3f);f.Tick(Fahrt.Takt);foreach(var v in f.ausgabe)if(v.art=="ruf")rufe++;f.ausgabe.Clear();gehoert|=b.verdacht>0||b.alarm>0;}
   m.Fall(j==0?rufe==1&&gehoert:rufe==0,j==0?"Hilferuf holt das zweite Tier":"Treffer vor dem Ruf verhindert ihn","Abstand der Tiere "+dab.ToString("F1")+" m, Rufe "+rufe+", zweites Tier aufmerksam "+gehoert);
  }
  string werte="";bool gut=true;
  for(int art=0;art<3;art++){
   m.Frisch(0);var a=GpTier(m,art*3,4,PI);var b=GpTier(m,art*3+(art==2?0:0),5,PI,.5f);a.alarm=b.alarm=5;a.warten=b.warten=9;a.hp=1;f.Tick(Fahrt.Takt);f.Treffer(a,1,0xffffff);
   bool ok=a.hp<=0&&(art==0?b.wut>0:art==1?b.scheu>0:b.schutz>0);gut&=ok;werte+=(art==0?"Glut wütend ":art==1?", Nebel weicht ":", Horn rückt nach ")+ok;
  }
  m.Fall(gut,"Reaktion auf gefallenen Verbündeten",werte);
 }
 static void GpWand(Kampfmessung m){
  var f=m.f;
  if(!GpWandpaar(f,1.5f,2.6f,out var a,out var b)){m.Fall(false,"Wand","kein Hindernis gefunden");return;}
  int zone=f.g.Bezirk(a);float d=Vector2.Distance(a,b);
  float[] s=new float[2];int prall=0;
  for(int j=0;j<2;j++){
   m.Frisch(0);f.p.ort=j==0?b:f.g.Nahe(a+(a-b).normalized*d,.4f,false,a);var z=f.Stelle(2,a,zone);z.warten=1e6f;z.winkel=Fahrt.Winkel(f.p.ort-z.ort);
   f.k.zeichen.Add(new Zeichen{form="arc",art="hit",dauer=.4f,r=3.4f,bogen=1.4f,winkel=z.winkel,ort=z.ort,wer=z.id,c=z.farbe,schaden=60});
   var fest=f.p.ort;for(int i=0;i<40;i++){f.p.ort=fest;f.Tick(Fahrt.Takt);foreach(var v in f.ausgabe){if(v.art=="hurt")s[j]+=v.id;if(v.art=="abprall"&&j==0)prall++;}f.ausgabe.Clear();}
  }
  m.Fall(s[0]==0&&prall==1&&s[1]>0,"Gegnerhieb durch die Wand","Abstand "+d.ToString("F1")+" m, Schaden mit Wand "+s[0]+", ohne "+s[1]+", Abpraller "+prall);
  // Klinge und Geschoss der Figur.
  for(int stil=0;stil<3;stil++){
   m.Frisch(stil);f.p.ort=b;var z=f.Stelle(0,a,zone);z.warten=z.starr=1e6f;z.hp=z.max=1e6f;f.p.winkel=Fahrt.Winkel(a-b);prall=0;
   for(int i=0;i<150;i++){f.p.ort=b;f.Wirke(0,a,null,true);f.Tick(Fahrt.Takt);foreach(var v in f.ausgabe)if(v.art=="abprall")prall++;f.ausgabe.Clear();}
   m.Fall(z.hp==z.max&&prall>0,Fahrt.Stile[stil]+" prallt am Hindernis ab","Abpraller "+prall+", Schaden dahinter "+(z.max-z.hp));
  }
 }
 static void GpKampf(Kampfmessung m){
  var f=m.f;
  // Waffenreichweite: jeder Nahkämpfer trifft an der Grenze seiner Warnfläche und keinen Schritt weiter.
  string w="";bool gut=true;
  foreach(int k in new[]{0,2,3,5,6,8}){
   float[] h=new float[2];float reich=0;
   for(int j=0;j<2;j++){
    m.Frisch(0);var z=GpTier(m,k,1.2f,PI);z.alarm=5;z.combo=k%3==2?0:0;
    for(int i=0;i<240;i++){
     f.Tick(Fahrt.Takt);var c=f.k.zeichen.Find(x=>x.wer==z.id&&x.form=="arc");
     if(c!=null){reich=c.r;z.starr=9;f.p.ort=z.ort+Fahrt.Richtung(c.winkel)*(c.r+(j==0?-.1f:.35f));m.Null();for(int q=0;q<60;q++){var fest=f.p.ort;m.Takt();f.p.ort=fest;}h[j]=m.schaden;break;}
     f.ausgabe.Clear();
    }
   }
   gut&=reich>0&&h[0]>0&&h[1]==0;w+=f.g.monsters[k].name+" "+reich.ToString("F2")+" m ("+h[0]+"/"+h[1]+") ";
  }
  m.Fall(gut,"Reichweite je Nahkämpfer, Schaden innen/außen",w);
  // Unterbrechen in beide Richtungen.
  m.Frisch(1);var t=GpTier(m,1,5,PI);t.alarm=5;int offen=0;for(int i=0;i<200&&offen==0;i++){f.Tick(Fahrt.Takt);f.ausgabe.Clear();offen=f.k.zeichen.Count;}
  t.hp=t.max=1e5f;f.Treffer(t,1.9f,0xffffff);bool weg=f.k.zeichen.Count==0&&t.gesang==0;m.Null();m.Lauf(.9f);
  m.Fall(offen>0&&weg&&m.schaden==0,"Kräftiger Treffer unterbricht den Angriff","angesagt "+offen+", danach 0, Schaden "+m.schaden);
  m.Frisch(0);t=GpTier(m,8,3,PI,elite:true);t.warten=t.starr=1e6f;f.p.fokus=100;float fok=f.p.fokus;f.Wirke(3,t.ort,null,false,t.id);float kost=fok-f.p.fokus;f.Leiden(f.fx.hp*.3f,t,"smash");m.Lauf(2.5f);
  m.Fall(f.p.signal==1&&t.hp==t.max,"Schwerer Treffer unterbricht den Zauber der Figur","Kosten "+kost+", Schaden am Gegner "+(t.max-t.hp));
  // Schütze bricht den Schuss ab, wenn die Figur hinter ein Hindernis tritt.
  if(GpWandpaar(f,2.4f,3.6f,out var a,out var b)){
   m.Frisch(0);var z=f.Stelle(1,a,f.g.Bezirk(a));z.alarm=5;z.warten=0;f.p.ort=f.g.Nahe(a+(a-b).normalized*2.5f,.4f,false,a);z.winkel=Fahrt.Winkel(f.p.ort-a);
   bool an=false;for(int i=0;i<240&&!an;i++){f.Tick(Fahrt.Takt);an=z.gesang>.3f;}
   z.ort=a;f.p.ort=b;int br=0;for(int i=0;i<6;i++){f.p.ort=b;f.Tick(Fahrt.Takt);foreach(var v in f.ausgabe)if(v.art=="bricht")br++;f.ausgabe.Clear();}
   m.Fall(an&&br==1&&f.k.zeichen.FindAll(x=>x.wer==z.id).Count==0,"Schütze bricht ohne Sicht selbst ab","Schuss angesagt "+an+", Abbrüche "+br);
  }
  // Flucht, Aufgabe, Verschonen und Laden.
  m.Frisch(0);t=GpTier(m,3,3,PI);t.alarm=5;t.hp=t.max*.29f;float d0=Vector2.Distance(t.ort,f.p.ort);f.Treffer(t,.4f,0xffffff);bool flieht=t.flucht>0;m.Lauf(3);float d1=Vector2.Distance(t.ort,f.p.ort);
  m.Fall(flieht&&d1>d0+4&&t.hp<t.max*.5f,"Verletztes Tier flieht","Abstand "+d0.ToString("F1")+" zu "+d1.ToString("F1")+" m, Leben "+(100*t.hp/t.max).ToString("F0")+" %");
  m.Frisch(0);t=GpTier(m,0,3,PI);t.alarm=5;t.hp=t.max*.29f;f.Treffer(t,.4f,0xffffff);bool auf=t.ergeben;m.Null();m.Lauf(4);float still=m.schaden;
  var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(kopie,0);var nach=new Fahrt(0,0,2,6088227,kopie).k.Wacht(t.id);
  float xp=f.s.xp;f.p.ort=t.ort+Fahrt.Richtung(PI)*8.5f;var hier=f.p.ort;for(int i=0;i<240;i++){f.p.ort=hier;f.Tick(Fahrt.Takt);}f.ausgabe.Clear();float gew=f.s.xp-xp;
  f.p.ort=t.ort+Fahrt.Richtung(PI)*3;t.winkel=PI;m.Null();m.Lauf(5);
  m.Fall(auf&&still==0&&nach!=null&&nach.ergeben&&t.verschont&&gew>0&&m.schaden==0,"Allein gestellter Funkenmolch gibt auf","ergeben "+auf+", nach dem Laden "+(nach!=null&&nach.ergeben)+", verschont "+t.verschont+", Erfahrung +"+gew+", späterer Schaden "+m.schaden);
  // Rollen: fünf Tiere eines Verbands.
  m.Frisch(0);var g=new[]{GpTier(m,0,6,PI,0),GpTier(m,0,6,PI,.4f),GpTier(m,0,6,PI,-.4f),GpTier(m,2,6.4f,PI,.2f),GpTier(m,1,8,PI,-.1f)};foreach(var q in g){q.alarm=60;q.kennt=true;q.reizort=f.p.ort;}
  int max=0;float sch=0,zw=0;int n=0;var hin=f.p.ort;float spreiz=0;
  for(int i=0;i<1500;i++){
   f.p.hp=f.fx.hp;f.p.ort=hin;f.Tick(Fahrt.Takt);f.ausgabe.Clear();int nahk=0;foreach(var q in g){q.alarm=60;if(q.k!=1&&q.gesang>0)nahk++;}max=Max(max,nahk);
   if(i>300){n++;sch+=Vector2.Distance(g[4].ort,hin);float a0=Fahrt.Winkel(g[0].ort-hin),a1=Fahrt.Winkel(g[1].ort-hin),a2=Fahrt.Winkel(g[2].ort-hin);spreiz+=Max(Abs(Fahrt.Abstand(a0,a1)),Max(Abs(Fahrt.Abstand(a1,a2)),Abs(Fahrt.Abstand(a0,a2))))*Rad2Deg;zw+=Vector2.Distance(g[3].ort,hin);}
  }
  m.Fall(max<=2&&sch/n>zw/n+1&&spreiz/n>70,"Rollen im Verband","gleichzeitige Nahangriffe höchstens "+max+", Schütze im Mittel "+(sch/n).ToString("F1")+" m, Wächter "+(zw/n).ToString("F1")+" m, Umgeher verteilt über "+(spreiz/n).ToString("F0")+" Grad");
  // Abwehr des Wächters: von vorn halber Schaden, von hinten voller.
  float[] ds=new float[2];for(int j=0;j<2;j++){m.Frisch(0);t=GpTier(m,2,2,PI);t.hp=t.max=1e6f;t.alarm=5;for(int i=0;i<60;i++){t.abwehr=1;f.Treffer(t,1,0xffffff,0,t.ort+Fahrt.Richtung(j==0?PI:0)*2);}ds[j]=t.max-t.hp;f.ausgabe.Clear();}
  m.Fall(ds[0]<ds[1]*.65f&&ds[0]>0,"Wächter stemmt sich gegen den Hieb","60 Hiebe von vorn "+ds[0]+", von hinten "+ds[1]);
 }
 // Gegenfall: gleiche drei Tiere, anderer Anmarsch, anderer Reiz, anderer Schwierigkeitsgrad.
 static void GpGegenfall(Kampfmessung m){
  var zeilen=new List<string>();var erst=new List<float>();
  (float,float,float) Lauf(int modus,int anmarsch,bool laerm){
   var f=new Fahrt(0,modus,2,6088227);f.s.level=5;var n=new Kampfmessung(f);n.Frisch(0);
   var tiere=new[]{GpTier(n,0,10,PI),GpTier(n,0,11,PI,.15f),GpTier(n,1,12,PI,-.1f)};foreach(var q in tiere){q.winkel=anmarsch==0?PI:0;q.tat=anmarsch==0?Tat.Wachen:Tat.Fressen;q.tatziel=q.ort;q.tatzeit=1e6f;}
   float kontakt=-1;int i=0;if(laerm)f.Wirke(2);
   for(;i<7200;i++){
    Wache z=null;float d=99;foreach(var q in tiere)if(q.hp>0&&!q.ergeben&&!q.verschont){float l=Vector2.Distance(q.ort,f.p.ort);if(l<d){d=l;z=q;}}
    if(z==null)break;if(kontakt<0&&z.alarm>0)kontakt=d;
    bool nah=kontakt>=0||d<2.5f;f.Tick(Fahrt.Takt,nah&&d<6.5f?default:(z.ort-f.p.ort).normalized,!nah&&anmarsch==2,nah,false,z.ort,z.id);
    foreach(var v in f.ausgabe)if(v.art=="hurt")n.schaden+=v.id;f.ausgabe.Clear();f.p.hp=f.fx.hp;
   }
   return (kontakt,i/60f,n.schaden);
  }
  string[] weg={"von vorn","von hinten laufend","von hinten schleichend"};var r=new (float,float,float)[6];
  for(int i=0;i<3;i++)r[i]=Lauf(0,i,false);r[3]=Lauf(0,1,true);r[4]=Lauf(1,0,false);r[5]=Lauf(0,0,false);
  string T((float,float,float) x)=>"Kontakt bei "+x.Item1.ToString("F1")+" m, Dauer "+x.Item2.ToString("F1")+" s, Schaden "+x.Item3.ToString("F0");
  for(int i=0;i<3;i++)Log("Gegnerprobe | Gegenfall "+weg[i]+" | "+T(r[i]));
  Log("Gegnerprobe | Gegenfall mit Zauberlärm | "+T(r[3]));Log("Gegnerprobe | Gegenfall Schwierigkeitsgrad 2 | "+T(r[4]));
  m.Fall(r[0]==r[5],"Gleicher Kampf, gleicher Verlauf",T(r[5]));
  m.Fall(r[2].Item1<r[0].Item1-2&&r[1].Item1>r[2].Item1,"Anmarsch ändert den ersten Kontakt",r[0].Item1.ToString("F1")+" / "+r[1].Item1.ToString("F1")+" / "+r[2].Item1.ToString("F1")+" m");
  m.Fall(r[3]!=r[1]&&r[4]!=r[0],"Reiz und Schwierigkeitsgrad ändern den Verlauf",T(r[3])+" · "+T(r[4]));
 }
 // Sichtbare Waffe gegen Rechenwert: Schwertspitze der Figur und vorderster Körperpunkt der Tiere im Augenblick des Treffers.
 IEnumerator GpWaffen(Kampfmessung m){
  var f=new Fahrt(0,0,2,6088227);f.s.level=5;Einschiffen(f);yield return null;var n=new Kampfmessung(f);
  for(int stufe=0;stufe<3;stufe++){
   n.Frisch(2);var z=n.Gegner(2,2.65f,ruhig:true);var ziel=z.ort;f.p.winkel=Fahrt.Winkel(ziel-f.p.ort);for(int i=0;i<20;i++)Bildgang(Fahrt.Takt);
   f.p.folge=stufe;f.p.kunst=-1;f.p.cd[0]=0;f.Wirke(0,ziel,null,true,z.id);float frei=f.p.frei,treff=-1,nah=99,wann=0,weit=0,hp=z.hp,r=(f.p.stufe==0?1.9f:1.7f);
   for(int i=1;i<=30;i++){
    z.ort=ziel;Bildgang(Fahrt.Takt);if(treff<0&&z.hp<hp)treff=i/60f;
    var sp=held.zeichen.punkt;var q=new Vector2(sp.x,-sp.z);float d=Vector2.Distance(q,ziel);weit=Max(weit,Vector2.Distance(q,f.p.ort));if(d<nah){nah=d;wann=i/60f;}
   }
   m.Fall(treff>=0&&Abs(wann-treff)<=.1f&&nah<z.r+.35f,"Schwerthieb "+(stufe+1)+": Spitze am Gegner zum Trefferzeitpunkt","Treffer "+treff.ToString("F2")+" s (Rechenwert "+frei.ToString("F2")+"), Spitze am nächsten "+wann.ToString("F2")+" s mit "+nah.ToString("F2")+" m bei Körperradius "+z.r.ToString("F2")+", Reichweite Spitze "+weit.ToString("F2")+" m, Rechenwert "+r+" m zum Körperrand");
   yield return null;
  }
  foreach(int k in new[]{0,2,3,5,6,8}){
   foreach(var alt in tiere.Values)alt.Dispose();tiere.Clear();
   n.Frisch(0);var z=n.Gegner(k,1.7f);z.winkel=PI;z.alarm=5;z.warten=.2f;float reich=0,vorn=0,winkel=0,wann=-1,mz=-1;Vector2 start=z.ort;int seit=-1;
   for(int i=0;i<300&&seit<18;i++){
    f.p.hp=f.fx.hp;var c=f.k.zeichen.Find(x=>x.wer==z.id&&x.form=="arc");if(c!=null){reich=c.r;winkel=c.winkel;start=c.ort;f.p.ort=c.ort+Fahrt.Richtung(winkel)*(reich+.3f);}
    bool da=c!=null;Bildgang(Fahrt.Takt);if(da&&!f.k.zeichen.Contains(c)&&seit<0){seit=0;wann=i/60f;z.warten=9;}
    if(seit<0)continue;seit++;
    if(!tiere.TryGetValue(z,out var tier))continue;
    if(seit%2==0)continue;float v=Vorderkante(tier.ort,start,Fahrt.Richtung(winkel));if(v>vorn){vorn=v;mz=seit/60f;}
   }
   m.Fall(wann>=0&&vorn>=reich-.35f&&vorn<=reich+.6f,"Körper gegen Warnfläche: "+f.g.monsters[k].name,"Vorderkante des Körpers "+vorn.ToString("F2")+" m, "+mz.ToString("F2")+" s nach dem Treffer, Warnfläche "+reich.ToString("F2")+" m");
   yield return null;
  }
 }
 // Vorderste Stelle des verformten Körpernetzes in Schlagrichtung, gemessen ab dem Standpunkt.
 static float Vorderkante(Transform koerper,Vector2 von,Vector2 richtung){
  float best=0;var netz=new Mesh();var punkte=new List<Vector3>();
  foreach(var r in koerper.GetComponentsInChildren<SkinnedMeshRenderer>()){
   if(!r.enabled)continue;r.BakeMesh(netz,true);netz.GetVertices(punkte);var mat=r.transform.localToWorldMatrix;
   for(int i=0;i<punkte.Count;i+=3){var w=mat.MultiplyPoint3x4(punkte[i]);best=Max(best,Vector2.Dot(new Vector2(w.x,-w.z)-von,richtung));}
  }
  Destroy(netz);return best;
 }
 // Posen je Art im Spiel, aufgenommen über eine eigene Kamera (das Prüffenster ist verdeckt).
 IEnumerator GpBilder(Kampfmessung m){
  var f=new Fahrt(0,0,2,6088227);f.s.level=5;Einschiffen(f);yield return null;var n=new Kampfmessung(f);
  var kam=new GameObject("Gegnerkamera").AddComponent<Camera>();kam.CopyFrom(cam);kam.enabled=false;kam.fieldOfView=24;
  const int B=430,H=330;var rt=new RenderTexture(B,H,24);kam.targetTexture=rt;
  string[] lage={"Neutral","Ruhen","Fressen","Ausholen","Schlag","Abwehr"};int L=lage.Length;
  var bogen=new Texture2D(B*L,H*9,TextureFormat.RGB24,false);
  float uhr=f.k.zeit;var winkel=new float[9,L];var rauschen=new float[9];string schwach="";
  for(int k=0;k<9;k++){
   Quaternion[] grund=null;float hoehe=0;
   // Durchgang -1 wiederholt die Neutralhaltung zu anderer Zeit: Grundrauschen aus Atem und Blick.
   for(int l=-1;l<L;l++){
    foreach(var alt in tiere.Values)alt.Dispose();tiere.Clear();
    n.Frisch(0);var z=n.Gegner(k,4.5f);var platz=z.ort;z.warten=1e6f;int e=Max(0,l);f.k.zeit=uhr;z.id=900001;
    for(int i=0;i<16;i++){
     z.ort=platz;z.winkel=PI*.5f;z.starr=0;z.verdacht=z.stoss=z.ritt=0;z.alarm=e<3?0:5;z.tat=e==1?Tat.Ruhen:e==2?Tat.Fressen:Tat.Keine;z.tatzeit=9;z.tatziel=platz;
     z.ansage=1;z.gesang=e==3?.35f:0;z.schlag=e==4?.24f:0;z.abwehr=e==5?.7f:0;z.abwehrpause=9;f.p.hueter=9;f.p.ort=platz-Vector2.up*12;
     Bildgang(.05f);
    }
    var tier=tiere[z];var q=new Quaternion[tier.gelenke.Length];for(int j=0;j<q.Length;j++)q[j]=tier.gelenke[j].localRotation;
    float hier=tier.gelenke[0].localPosition.y;
    if(l<0){grund=q;hoehe=hier;}
    else{
     float g=0;for(int j=0;j<q.Length;j++)g=Max(g,Quaternion.Angle(grund[j],q[j]));g+=Abs(hier-hoehe)*100;
     if(l==0)rauschen[k]=g;else{winkel[k,l]=g;if(g<rauschen[k]*1.5f+8)schwach+=" "+f.g.monsters[k].name+"/"+lage[l];}
     var mitte=f.g.Szene(platz,z.hoch*.45f);float w=z.hoch*1.9f+2.6f;
     kam.transform.position=mitte+new Vector3(.55f*w,.42f*w,1.45f*w)*1.05f;kam.transform.LookAt(mitte);kam.Render();
     RenderTexture.active=rt;bogen.ReadPixels(new Rect(0,0,B,H),l*B,(8-k)*H);RenderTexture.active=null;
    }
   }
   string w0="";for(int l=1;l<L;l++)w0+=" · "+lage[l]+" "+winkel[k,l].ToString("F0");
   Log("Gegnerprobe | Pose "+f.g.monsters[k].name+" | Rauschen "+rauschen[k].ToString("F0")+w0);yield return null;
  }
  bogen.Apply();File.WriteAllBytes(Path.Combine(report,"Gegnerposen.png"),bogen.EncodeToPNG());
  m.Fall(schwach=="","Posen je Art heben sich von der Neutralhaltung ab",schwach==""?"9 Arten, 5 Lagen":"zu schwach:"+schwach);
  Destroy(kam.gameObject);rt.Release();
 }
}
}
