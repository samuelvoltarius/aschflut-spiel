using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Beuteerprobung (D33): prueft die echte Todes- und Beutekette auf eigenen Fahrten.
 // Geprueft werden: Beutearten-Regeln, verschiedene reale Gegnerarten und Gebiete,
 // erste-Kill-/Elite-/Boss-/Relikt-/Starttruhen-/Auftragsbeute-Garantien, die
 // 36,1%-Fundchance, Sondermodus 2, Mindeststufe und erzeugte Fundstufe sowie die
 // tatsaechliche Aufnahme ueber Interaktion/Nah/Nehme mit Besitzer, Abstand und
 // den Taschenkapazitaeten 72, 80 und 96.
 // Tests: eigene Fahrten je Pruefgruppe, keine Spielstaende, keine Dateien.
 // Frei aufrufbarer Hook fuer einen separaten Runner (ohne Ablauf-Instanz, ohne Szene/UI):
 //   string befund = Aschflut.Ablauf.BeuteerprobungAusfuehren();
 // Erfolg: Rueckgabe "Beuteerprobung OK ..."; Fehler: System.IO.InvalidDataException
 // aus Check mit dem Namen der fehlgeschlagenen Pruefung. Der Aufruf ist synchron und
 // braucht nur die Unity-Laufzeit mit den Daten unter StreamingAssets/Spielraum.
 // In-Engine-Coroutine (nur fuer einen Aufruf aus Ablauf.Pruefen(), Ablauf.cs ist geschuetzt):
 //   if(Flag("--beuteerprobung")){yield return Beuteerprobung();yield break;}
 // Beide Einstiege rufen den Testkern BeuteerprobungAusfuehren() genau einmal auf.
 // Haken: Fahrt.Besiegt -> Beutearten.Waehle -> Fahrt.Fall/Fahrt.Wuerfle;
 // Aufnahme ueber Fahrt.Interaktion -> Fahrt.Nah/Teil -> Fahrt.Nehme ->
 // Chronik.besitz/TaschenKapazitaet. Fehler laufen ueber Check/InvalidDataException
 // in Ablauf.Fehler (Exit 11), Erfolg ueber Log und Application.Quit(0).
 public IEnumerator Beuteerprobung(){
  Bereit();ZumTitel();yield return null;
  Log(BeuteerprobungAusfuehren());
  Application.Quit(0);
 }
 // Oeffentlicher, synchroner Testkern ohne Instanz-, Szenen- oder UI-Zustand.
 public static string BeuteerprobungAusfuehren(){
  Fahrt Neu(int region,int modus,int seed,int level){
   var f=new Fahrt(0,modus,region,seed);
   f.s.level=level;f.s.xp=0;f.Werte(true);f.p.hp=f.fx.hp;f.p.traenke=3;f.p.ort=f.g.altar.P;
   return f;
  }
  Wache Echt(Fahrt f,int art,bool elite=false,bool boss=false,bool ruf=false){
   int nummer=boss?9+art:art;
   foreach(var m in f.k.gegner)
    if(m.hp>0&&m.ruf==ruf&&m.k==nummer&&m.elite==elite&&(m.Boss>=0)==boss)return m;
   int zone=boss?f.g.bosses[art].zone:0;
   return f.Stelle(nummer,f.g.zones[zone].P,zone,elite&&!boss,ruf);
  }
  void Toete(Fahrt f,Wache m){m.hp=0;f.Besiegt(m);}
  bool Gleich(Beutewahl a,Fund b){return a.slot==b.slot&&a.rank==b.rank&&a.set==b.set;}
  bool GleichF(Fund a,Fund b){return a.slot==b.slot&&a.rank==b.rank&&a.set==b.set;}
  Beutewahl SollRegel(int saat,int art,int region,int level,int modus,out double chance,out int rang){
   var r=new Chronik{seed=saat};
   r.Wurf(); // Splitterwurf des regulaeren Gegners
   chance=r.Wurf();
   Beutewahl w=Beutearten.Waehle(art,0,region,
     (float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),level);
   rang=w.rank;
   if(modus==2&&r.Wurf()<.3)rang=r.Wurf()<.29?4:3;
   return w;
  }
  Beutewahl SollElite(int saat,int art,int region,int level){
   var r=new Chronik{seed=saat};
   return Beutearten.Waehle(art,1,region,
     (float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),level);
  }

  // 1. Regelabschluss der Tabelle
  string regel=Beutearten.Pruefen();
  Check(regel.Contains("27 Arten")&&regel.Contains("Elitezwang"),"Beutearten-Regeln");

  // 2. Unterschiedliche reale Gegnerarten bei gleichem Seed
  int seedArt=-1;
  for(int s=1234;s<5000&&seedArt<0;s++){
   var r=new Chronik{seed=s};r.Wurf();r.Wurf();
   var a=Beutearten.Waehle(0,0,0,(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),8);
   r=new Chronik{seed=s};r.Wurf();r.Wurf();
   var b=Beutearten.Waehle(2,0,0,(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),8);
   if(a.slot!=b.slot||a.rank!=b.rank||a.set!=b.set)seedArt=s;
  }
  Check(seedArt>0,"Gegnerprofile verschieden");
  var f0=Neu(0,0,seedArt,8);var m0=Echt(f0,0);f0.s.seed=seedArt;f0.k.beute.Clear();
  int basisBesitz=f0.s.besitz.Count;
  Toete(f0,m0);
  Check(f0.k.beute.Count==1&&f0.s.besitz.Count==basisBesitz,"Erster Fund Art 0");
  var it0=f0.k.beute[0].teil;
  var soll0=SollRegel(seedArt,0,0,8,0,out double ch0,out int rg0);
  Check(Gleich(soll0,it0)&&it0.level==8&&it0.mindestStufe==8,"Profil Art 0");
  var f2=Neu(0,0,seedArt,8);var m2=Echt(f2,2);f2.s.seed=seedArt;f2.k.beute.Clear();
  Toete(f2,m2);
  Check(f2.k.beute.Count==1,"Erster Fund Art 2");
  var it2=f2.k.beute[0].teil;
  var soll2=SollRegel(seedArt,2,0,8,0,out double ch2,out int rg2);
  Check(Gleich(soll2,it2)&&it2.level==8&&it2.mindestStufe==8,"Profil Art 2");
  Check(!Gleich(soll0,it2)&&!Gleich(soll2,it0),"Profilwechsel");

  // 3. Gleiche Art, drei Gebiete: Region geht in die Tabelle ein
  int seedReg=-1;
  for(int s=2234;s<7000&&seedReg<0;s++){
   var r=new Chronik{seed=s};r.Wurf();r.Wurf();
   var a=Beutearten.Waehle(0,0,0,(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),8);
   r=new Chronik{seed=s};r.Wurf();r.Wurf();
   var b=Beutearten.Waehle(0,0,1,(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),8);
   r=new Chronik{seed=s};r.Wurf();r.Wurf();
   var c=Beutearten.Waehle(0,0,2,(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),8);
   if(a.slot!=b.slot||a.rank!=b.rank||a.set!=b.set||a.slot!=c.slot||a.rank!=c.rank||a.set!=c.set)seedReg=s;
  }
  Check(seedReg>0,"Gebietsprofile verschieden");
  var regionItems=new Fund[3];
  for(int reg=0;reg<3;reg++){
   var fr=Neu(reg,0,seedReg,8);var mr=Echt(fr,0);fr.s.seed=seedReg;fr.k.beute.Clear();
   Toete(fr,mr);
   Check(fr.k.beute.Count==1,"Gebietsfund "+reg);
   regionItems[reg]=fr.k.beute[0].teil;
   var sr=SollRegel(seedReg,0,reg,8,0,out double cr,out int rr);
   Check(Gleich(sr,regionItems[reg]),"Gebiet Zuordnung "+reg);
   Check(regionItems[reg].level==8&&regionItems[reg].mindestStufe==8,"Gebietsstufe "+reg);
  }
  Check(!GleichF(regionItems[0],regionItems[1])||!GleichF(regionItems[0],regionItems[2]),"Gebietswechsel");

  // 4. Alte Garantien und unveraenderte Fundchance
  int seedMiss=-1,seedHit=-1;
  for(int s=7000;s<9500&&(seedMiss<0||seedHit<0);s++){
   var r=new Chronik{seed=s};r.Wurf();double c=r.Wurf();
   if(c>=.361&&seedMiss<0)seedMiss=s;
   if(c<.361&&seedHit<0)seedHit=s;
  }
  Check(seedMiss>0&&seedHit>0,"Chancegrenzen");
  var fg=Neu(0,0,seedMiss,1);var mg=Echt(fg,0);fg.s.seed=seedMiss;fg.s.siege=0;fg.k.beute.Clear();
  Toete(fg,mg);
  Check(fg.k.beute.Count==1,"Erster Fund Garantie");
  var sg=SollRegel(seedMiss,0,0,1,0,out double cg,out int rgg);
  Check(cg>=.361&&Gleich(sg,fg.k.beute[0].teil),"Erster Fund Tabelle");
  var fm=Neu(0,0,seedMiss,1);var mm=Echt(fm,0);fm.s.seed=seedMiss;fm.s.siege=1;fm.p.traenke=3;fm.k.beute.Clear();
  Toete(fm,mm);
  Check(fm.s.siege==2&&fm.k.beute.Count==0,"Chance verfehlt");
  var fh=Neu(0,0,seedHit,1);var mh=Echt(fh,0);fh.s.seed=seedHit;fh.s.siege=1;fh.p.traenke=3;fh.k.beute.Clear();
  Toete(fh,mh);
  Check(fh.k.beute.Count==1,"Chance getroffen");
  var sh=SollRegel(seedHit,0,0,1,0,out double chh,out int rhh);
  Check(chh<.361&&Gleich(sh,fh.k.beute[0].teil),"Chance Tabelle");

  // Bruch: garantierte Auftragsbeute (Jagdausbeute) auch ohne Zufallsfund
  var fb=Neu(2,0,seedMiss,1);var mb=Echt(fb,0);fb.s.seed=seedMiss;fb.s.siege=1;fb.p.traenke=3;fb.k.beute.Clear();
  int[] vorB=(int[])fb.s.vorrat.Clone();int[] gabeB=fb.Jagdausbeute(mb);
  Toete(fb,mb);
  Check(fb.k.beute.Count==0,"Bruch kein Zufallsfund");
  for(int i=0;i<6;i++)Check(fb.s.vorrat[i]==vorB[i]+gabeB[i],"Bruch Auftragsbeute "+i);
  Check(gabeB[2*(mb.k/3)]==1,"Bruch Artstoff");

  // Elite: weiterhin genau ein Fund, Slot m.k/3+1, Rang 3, Set aus der Tabelle
  var fe=Neu(0,0,6100,1);var me=Echt(fe,0,true);fe.s.seed=6100;fe.k.beute.Clear();
  Toete(fe,me);
  Check(fe.k.beute.Count==1,"Elite Garantie");
  var se=SollElite(6100,0,0,1);
  var ie=fe.k.beute[0].teil;
  Check(ie.slot==me.k/3+1&&ie.rank==3&&Gleich(se,ie),"Elite Zwang");
  Check(ie.level==1&&ie.mindestStufe==1,"Elite Stufe");

  // 5. Mindeststufe (vorhandene Tabellen-API) und erzeugte Fundstufe
  int[] stufen={1,2,3,5,6,20};int[] hoechst={2,2,3,3,4,4};
  for(int i=0;i<stufen.Length;i++){
   int lv=stufen[i];int saat=5000+i*37;
   var fl=Neu(0,0,saat,lv);var ml=Echt(fl,0);fl.s.seed=saat;fl.k.beute.Clear();
   Toete(fl,ml);
   Check(fl.k.beute.Count==1,"Stufenfund "+lv);
   var il=fl.k.beute[0].teil;
   var sl=SollRegel(saat,0,0,lv,0,out double cl,out int rl);
   int erwartet=Clamp(lv,1,fl.w.maxLevel);
   Check(Gleich(sl,il)&&il.rank<=hoechst[i],"Rangstufe "+lv+" Rang "+il.rank);
   Check(il.level==erwartet&&il.mindestStufe==erwartet,"Erzeugte Stufe "+lv);
   Check(il.Tragbar(lv)&&(lv<=1||!il.Tragbar(lv-1)),"Tragbar Stufe "+lv);
  }
  int seedLv=-1;Beutewahl lvSoll=default,lvFrei=default;
  for(int s=9000;s<13000&&seedLv<0;s++){
   var r=new Chronik{seed=s};r.Wurf();r.Wurf();
   var a=Beutearten.Waehle(0,0,0,(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),1);
   r=new Chronik{seed=s};r.Wurf();r.Wurf();
   var b=Beutearten.Waehle(0,0,0,(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),0);
   if(a.rank!=b.rank){seedLv=s;lvSoll=a;lvFrei=b;}
  }
  Check(seedLv>0&&lvFrei.rank>2&&lvSoll.rank<=2,"Stufenfilter vorhanden");
  var flv=Neu(0,0,seedLv,1);var mlv=Echt(flv,0);flv.s.seed=seedLv;flv.k.beute.Clear();
  Toete(flv,mlv);
  Check(flv.k.beute.Count==1,"Stufenfilter Fund");
  var ilv=flv.k.beute[0].teil;
  Check(Gleich(lvSoll,ilv)&&ilv.rank!=lvFrei.rank&&ilv.rank<=2,"Stufenfilter Tod");

  // 6. Sondermodus 2: alte Rangverbesserung (1. Wurf < .3, 2. Wurf < .29 -> Rang 4, sonst 3)
  int seedM4=-1,seedM3=-1,seedM0=-1;
  for(int s=13000;s<20000&&(seedM4<0||seedM3<0||seedM0<0);s++){
   var r=new Chronik{seed=s};r.Wurf();r.Wurf();
   Beutearten.Waehle(0,0,0,(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),(float)r.Wurf(),1);
   double b1=r.Wurf();
   if(b1<.3){double b2=r.Wurf();if(b2<.29&&seedM4<0)seedM4=s;else if(b2>=.29&&seedM3<0)seedM3=s;}
   else if(seedM0<0)seedM0=s;
  }
  Check(seedM4>0&&seedM3>0&&seedM0>0,"Sondermodus Proben");
  int[] mSeeds={seedM4,seedM3,seedM0};int[] mRang={4,3,-1};
  for(int i=0;i<3;i++){
   int ms=mSeeds[i];
   var fm2=Neu(0,2,ms,1);var mm2=Echt(fm2,0);fm2.s.seed=ms;fm2.p.traenke=3;fm2.k.beute.Clear();
   var sm=SollRegel(ms,0,0,1,2,out double cm,out int rm);
   Toete(fm2,mm2);
   Check(fm2.k.beute.Count==1,"Sondermodus Fund "+i);
   var im=fm2.k.beute[0].teil;
   int erwartet=mRang[i]<0?sm.rank:mRang[i];
   Check(rm==erwartet&&im.rank==erwartet&&im.slot==sm.slot&&im.set==sm.set,"Sondermodus Rang "+i+" ist "+im.rank+" soll "+erwartet);
   Check(im.level==1&&im.mindestStufe==1,"Sondermodus Stufe "+i);
  }

  // 7. Bosse: Relikt, Rang 4, Rang 3 und im Bruch Jagdteil samt Auftragsbeute unveraendert
  void PruefeBoss(int region,int b,bool bruch){
   int saat=21000+region*10+b;
   var f=Neu(region,0,saat,5);
   var m=Echt(f,b,false,true,false);
   f.s.seed=saat;f.s.siege=5;f.k.beute.Clear();
   int[] vorrat=null;if(bruch)vorrat=(int[])f.s.vorrat.Clone();
   int vorBesitz=f.s.besitz.Count;
   Toete(f,m);
   Check(f.k.beute.Count==3,"Boss drei Funde");
   Check(f.s.besitz.Count==vorBesitz,"Boss nichts direkt");
   var ids=new HashSet<int>();
   foreach(var l in f.k.beute)Check(ids.Add(l.teil.id),"Boss doppelte Kennung");
   Fund rel=null,leg=null,drei=null;
   foreach(var l in f.k.beute){
    if(l.teil.sig>=0)rel=l.teil;
    if(l.teil.sig<0&&l.teil.rank==4)leg=l.teil;
    if(l.teil.sig<0&&l.teil.rank==3)drei=l.teil;
   }
   int sig=b+(region==1?3:0);
   Check(rel!=null&&rel.slot==5&&rel.rank==5&&rel.sig==sig&&rel.set==f.w.relics[sig].set,"Boss Relikt");
   Check(leg!=null&&leg.sig<0&&leg.rank==4&&leg.set==(b==2?3:b==1?2:0),"Boss Rang4");
   Check(drei!=null&&drei.rank==3&&drei.sig<0,"Boss Rang3");
   if(bruch){
    Check(leg.slot==b&&leg.schmuck==3*b+1+b&&leg.name.Contains(m.name),"Boss Jagdteil");
    int[] gabe=f.Jagdausbeute(m);
    for(int i=0;i<6;i++)Check(f.s.vorrat[i]==vorrat[i]+gabe[i],"Boss Auftragsbeute "+i);
   }
  }
  PruefeBoss(0,0,false);
  PruefeBoss(1,2,false);
  PruefeBoss(2,1,true);

  // 8. Startereignis: erste Truhe liefert weiter genau zwei feste Teile; Rufgegner ohne Beute
  var fs=Neu(0,0,23001,1);fs.p.ort=fs.g.shrines[5].P;fs.k.gefahr=0;fs.k.beute.Clear();
  Check(fs.Interaktion(5),"Starttruhe");
  Check(fs.k.beute.Count==2&&!fs.Interaktion(5),"Starttruhe einmalig");
  var st1=fs.k.beute[0].teil;var st2=fs.k.beute[1].teil;
  Check(st1.slot==1&&st1.rank==2&&st1.set==fs.s.hero&&st2.slot==3&&st2.rank==1&&st2.set==fs.s.hero,"Starttruhe Inhalt");
  Check(st1.level==1&&st1.mindestStufe==1&&st2.level==1&&st2.mindestStufe==1,"Starttruhe Stufe");
  var fruf=Neu(0,0,23101,1);var mruf=Echt(fruf,0,false,false,true);fruf.s.seed=23101;fruf.k.beute.Clear();
  int vorRuf=fruf.s.besitz.Count;
  Toete(fruf,mruf);
  Check(fruf.k.beute.Count==0&&fruf.s.besitz.Count==vorRuf,"Rufgegner ohne Beute");

  // 9. Tatsaechliche Aufnahmekette: Interaktion/Nah/Teil/Nehme, Besitzer, Abstand, 72/80/96
  var fp=Neu(0,0,seedHit,7);
  var mp=Echt(fp,0);fp.s.seed=seedHit;fp.s.siege=0;fp.k.beute.Clear();
  int[] gefVor=(int[])fp.s.gefunden.Clone();
  Toete(fp,mp);
  Check(fp.k.beute.Count==1,"Aufnahme Fund");
  var loseA=fp.k.beute[0];var teilA=loseA.teil;
  Check(teilA.level==7&&teilA.mindestStufe==7&&teilA.Tragbar(7)&&!teilA.Tragbar(6),"Erzeugte Stufe 7");
  var fremd=Neu(0,0,seedHit+1,7);int fremdVor=fremd.s.besitz.Count;
  fp.p.ort=loseA.ort;int tascheVorA=fp.s.Tasche;int besitzVorA=fp.s.besitz.Count;
  Check(fp.Nah()==Fahrt.ErstesTeil+teilA.id,"Nah Beute");
  Check(!fremd.Nehme(loseA)&&fremd.s.besitz.Count==fremdVor&&fp.k.beute.Count==1,"Fremder Besitzer");
  Check(fp.Interaktion(),"Aufnahme ueber Interaktion");
  Check(!fp.k.beute.Contains(loseA)&&fp.s.besitz.Contains(teilA)&&fp.s.Finde(teilA.id)==teilA&&fp.s.Tasche==tascheVorA+1,"Aufnahme Kette");
  Check(fp.s.gefunden[teilA.rank]==gefVor[teilA.rank]+1&&fp.s.besitz.Count==besitzVorA+1,"Aufnahme Buchung");
  Check(!fp.Nehme(loseA)&&!fp.Interaktion(Fahrt.ErstesTeil+teilA.id)&&fp.s.besitz.Count==besitzVorA+1&&!fremd.s.besitz.Contains(teilA),"Keine Verdopplung");

  // Randfall Abstand: 2,6 m zu weit, 2,4 m nah genug
  var mRand=Echt(fp,0);fp.s.seed=seedHit;fp.s.siege=1;fp.s.xp=0;fp.p.traenke=3;fp.k.beute.Clear();
  Toete(fp,mRand);
  Check(fp.k.beute.Count==1,"Randfund");
  var loseB=fp.k.beute[0];int bVor=fp.s.besitz.Count;
  fp.p.ort=loseB.ort+new Vector2(2.6f,0f);
  Check(!fp.Nehme(loseB)&&fp.k.beute.Contains(loseB)&&fp.s.besitz.Count==bVor,"Abstand zu weit");
  fp.p.ort=loseB.ort+new Vector2(2.4f,0f);
  Check(fp.Nehme(loseB)&&!fp.k.beute.Contains(loseB)&&fp.s.besitz.Contains(loseB.teil),"Abstand nah");

  // Volle Tasche: Basis 72, dann 80 und 96 ueber die bestehende Taschenkapazitaet
  var ft=Neu(0,0,24001,8);
  var mt=Echt(ft,0);ft.s.seed=seedHit;ft.s.siege=0;ft.k.beute.Clear();
  Toete(ft,mt);
  Check(ft.k.beute.Count==1,"Taschenfund 0");
  var l0=ft.k.beute[0];Fund letzter=null;
  while(ft.s.Tasche<Fahrt.Platz){letzter=ft.Wuerfle();ft.s.besitz.Add(letzter);}
  Check(ft.s.TaschenKapazitaet==72&&ft.s.Tasche==72,"Kapazitaet 72");
  ft.p.ort=l0.ort;int b0=ft.s.besitz.Count;
  Check(!ft.Interaktion(Fahrt.ErstesTeil+l0.teil.id)&&ft.k.beute.Count==1&&ft.k.beute.Contains(l0)&&ft.s.besitz.Count==b0&&ft.s.Tasche==72,"Volle Tasche 72");
  Check(ft.s.besitz.Remove(letzter)&&ft.s.Tasche==71,"Platz 72 schaffen");
  Check(ft.Interaktion(Fahrt.ErstesTeil+l0.teil.id)&&ft.k.beute.Count==0&&ft.s.besitz.Contains(l0.teil)&&ft.s.Tasche==72,"Aufnahme bei 72");

  ft.s.taschenBesitz=(1<<1)|(1<<2);
  Check(ft.TascheWechseln(1)&&ft.s.TaschenKapazitaet==80,"Tasche 80");
  var m80=Echt(ft,0);ft.s.seed=seedHit;ft.s.siege=1;ft.s.xp=0;ft.p.traenke=3;ft.k.beute.Clear();
  Toete(ft,m80);
  Check(ft.k.beute.Count==1,"Fund fuer Tasche 80");
  var l80=ft.k.beute[0];ft.p.ort=l80.ort;
  Check(ft.s.Tasche==72&&ft.Interaktion(Fahrt.ErstesTeil+l80.teil.id)&&ft.s.Tasche==73,"Tasche 80 nimmt bei 72 an");
  while(ft.s.Tasche<ft.s.TaschenKapazitaet)ft.s.besitz.Add(ft.Wuerfle());
  Check(ft.s.Tasche==80,"Tasche 80 voll");
  var m80b=Echt(ft,0);ft.s.seed=seedHit;ft.s.siege=1;ft.s.xp=0;ft.p.traenke=3;ft.k.beute.Clear();
  Toete(ft,m80b);
  Check(ft.k.beute.Count==1,"Fund bei voller Tasche 80");
  var l80b=ft.k.beute[0];ft.p.ort=l80b.ort;int b80=ft.s.besitz.Count;
  Check(!ft.Interaktion(Fahrt.ErstesTeil+l80b.teil.id)&&ft.k.beute.Contains(l80b)&&ft.s.Tasche==80&&ft.s.besitz.Count==b80,"Tasche 80 blockt");
  Check(ft.TascheWechseln(2)&&ft.s.TaschenKapazitaet==96&&ft.s.Tasche==80,"Tasche 96");
  Check(ft.Interaktion(Fahrt.ErstesTeil+l80b.teil.id)&&ft.s.Tasche==81&&!ft.k.beute.Contains(l80b),"Tasche 96 nimmt an");
  while(ft.s.Tasche<ft.s.TaschenKapazitaet)ft.s.besitz.Add(ft.Wuerfle());
  Check(ft.s.Tasche==96,"Tasche 96 voll");
  var m96=Echt(ft,0);ft.s.seed=seedHit;ft.s.siege=1;ft.s.xp=0;ft.p.traenke=3;ft.k.beute.Clear();
  Toete(ft,m96);
  Check(ft.k.beute.Count==1,"Fund bei voller Tasche 96");
  var l96=ft.k.beute[0];ft.p.ort=l96.ort;int b96=ft.s.besitz.Count;
  Check(!ft.Interaktion(Fahrt.ErstesTeil+l96.teil.id)&&ft.k.beute.Contains(l96)&&ft.s.Tasche==96&&ft.s.besitz.Count==b96,"Tasche 96 blockt");
  Fund weg=ft.s.besitz[ft.s.besitz.Count-1];
  Check(ft.s.besitz.Remove(weg)&&ft.s.Tasche==95,"Platz 96 schaffen");
  Check(ft.Interaktion(Fahrt.ErstesTeil+l96.teil.id)&&ft.k.beute.Count==0&&ft.s.besitz.Contains(l96.teil)&&ft.s.Tasche==96,"Aufnahme bei 96");

  return "Beuteerprobung OK · Tabellen, reale Gegner, Garantien, Sondermodus, Stufe, Aufnahme 72/80/96";
 }
}
}
