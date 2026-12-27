using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 static void Warnformen(){
   var z=new Zeichen{ort=new Vector2(3,4),form="line",lang=4,breit=.71f,winkel=.387f};
   var a=Fahrt.Richtung(z.winkel);var b=Fahrt.Richtung(z.winkel+PI*.5f);
   bool trifft(float x,float y)=>z.Trifft(z.ort+a*x+b*y,.114f);
   Check(trifft(4.09f,.8f)&&!trifft(4.16f,0)&&trifft(-.08f,-.79f)&&!trifft(-.123f,0)&&!trifft(2,.83f),"Linienende");
   z.form="disc";z.innen=1.5f;z.r=3;
   Check(trifft(0,1.39f)&&!trifft(0,1.38f)&&trifft(3.107f,0)&&!trifft(3.12f,0),"Ringkante");
   z.form="arc";z.bogen=.89f;z.innen=0;
   bool imBogen(float x)=>z.Trifft(z.ort+Fahrt.Richtung(z.winkel+x)*2);
   Check(imBogen(.885f)&&imBogen(-.88f)&&!imBogen(.91f)&&!imBogen(-.91f),"Bogen");
   var h=new Fahrt(1,1,1,duell:true);var gast=h.k.gegner[0];
   h.p.hueter=0;h.p.hp=5;
   h.Leiden(120,gast);Check(h.p.hp==0&&h.s.tode==1,"Niederlage");
   h.Duell();Check(h.p.hp==h.fx.hp&&h.k.gegner.Count==1,"Duellneustart");
   h.p.hueter=0;var pos=h.p.ort;
   Check(h.Wirke(4),"Schutz");
   Check(h.Wirke(6,pos+Vector2.right)&&h.p.cd[4]<=0&&h.p.fokus==h.fx.fokus,"Abbruch");
   h.Leiden(99,gast);Check(h.p.hp==h.fx.hp,"Ausweichen");
   Log("Warnformen, Abbruch, Niederlage und Ausweichen OK");
 }
 static void Gegenstand(Fahrt f){
   foreach(var x in f.k.beute.ToArray()){
     if(!f.Nehme(x))continue;
     var o=x.teil;var alt=f.s.Getragen(o.slot);
     if(alt==null||o.Guete>alt.Guete)f.Trage(o);
     else if(!o.fest)f.Zerlege(o);
   }
   for(int a=0;a<6&&f.s.Punkte>0;a++)while(f.Rune(a,1)){}
 }
 sealed class Laufzahl {
   public int start,angriffe,erwischt,schaden,ausweichen,trank,zauber,phasen,besiegt,welt;
   public bool fertig;
   public float seit;
 }
 // Select combat inputs only. No stat edits, invulnerability or teleports.
 static void Testspieler(Fahrt f,int bild,Laufzahl log,Vector2 punkt,int zone,bool pause=false){
    var p=f.p;var k=f.k;var g=f.g;
    var m=f.Naechster(p.ort,10.36f,11.02f);
    Vector2 richtung=default;
    if(m!=null){
      var v=p.ort-m.ort;float d=v.magnitude;
      bool nah=d<4.2f+m.r;
      bool bald=false;
      foreach(var z in k.zeichen)if(z.dauer-z.zeit<.215f&&z.Trifft(p.ort,.18f)){bald=true;break;}
      if(p.hp<f.fx.hp*.435f&&p.traenke>0)f.Trank();
      if(bald&&p.cd[6]<=0&&p.gesendet){
        float beste=-100;Vector2 weg=v.normalized;
        for(int i=0;i<16;i++){
           var dir=Fahrt.Richtung(i*PI/8);
           var q=g.Gehe(p.ort,dir*4.05f,.341f,f.Offen);
           float gut=Vector2.Distance(p.ort,q)-Abs(Vector2.Distance(m.ort,q)-4.5f)*.65f;
           foreach(var z in k.zeichen)if(z.Trifft(q,.15f))gut-=4;
           foreach(var z in k.reste)if(z.Trifft(q,.15f))gut-=3;
           if(gut>beste){beste=gut;weg=dir;}
        }
        f.Wirke(6,lauf:weg);
      }else if(p.kunst<0||p.gesendet&&p.aktion>=p.bereit){
        if(p.cd[4]<=0&&p.fokus>=12&&(p.hp<f.fx.hp*.83f||k.Boss!=null))f.Wirke(4,m.ort);
        else if(p.cd[5]<=0&&p.fokus>=32&&nah)f.Wirke(5,m.ort);
        else if(p.cd[2]<=0&&p.fokus>=17&&d<f.fx.radius+m.r*.4f)f.Wirke(2,m.ort);
        else if(p.cd[3]<=0&&p.fokus>=26)f.Wirke(3,m.ort);
        else if(p.cd[1]<=0&&p.fokus>=50&&k.gegner.Count(t=>t.hp>0&&Vector2.Distance(t.ort,p.ort)<7)>1)f.Wirke(1,m.ort);
      }
      if(f.s.stil!=2&&p.schub<=0){
        if(d>8.6f&&m.alarm<=0)richtung=-v.normalized;
        else if(bald||d<m.r+2.85f||k.Boss!=null){
          var ziel=g.zones[m.zone].P;
          var seite=new Vector2(v.y,-v.x).normalized;
          richtung=seite*(bild%738<369?1:-1)+v.normalized*(4.6f-d)*.61f+(ziel-p.ort)*.24f;
        }
      }
      f.Tick(Fahrt.Takt,richtung,haupt:true,ziel:m.ort,nummer:m.id);
    }else{
      if(!pause&&f.route.Count==0&&Vector2.Distance(p.ort,punkt)>.56f&&bild%8==0)f.Weg(punkt);
      f.Tick(Fahrt.Takt);
    }
    foreach(var a in f.ausgabe){
       if(a.art=="phase")log.phasen++;
       if(a.art=="potion")log.trank++;
       if(a.art=="step")log.ausweichen++;
       if(a.art=="cast")log.zauber++;
       if(a.art=="bossCast")log.angriffe++;
       if(a.art=="hurt"&&a.id>0){log.erwischt++;log.schaden+=a.id;}
       if(a.art=="seal")log.besiegt++;
    }
    f.ausgabe.Clear();
    if(bild%12==0)Gegenstand(f);
    Check(g.Frei(p.ort,.334f,f.Offen),"Spieler steckt "+p.ort);
 }
 IEnumerator Feldprobe(){
    Warnformen();
    using(var t=new StreamWriter(Path.Combine(report,"Fluten.csv"))){
      t.WriteLine("gebiet;held;stil;ort;sek;zeit;level;hp;ziel;bossmuster;phasen;zauber;angriffe;schaden;trank;ausweichen;siege;tode;offen;beute;status");
      int siege=0,runden=0;
      int modus=int.TryParse(Arg("--stufe","0"),out var m)?m:0;
      for(int stilNr=0;stilNr<(Flag("--breit")?4:1);stilNr++)for(int id=0;id<2;id++)for(int nr=0;nr<3;nr++){
        var f=new Fahrt(nr,modus,id,6088227+nr);var k=f.k;var g=f.g;var s=f.s;
        int stil=Flag("--breit")?stilNr:nr==2?3:nr;
        f.Stil(stil);var log=new Laufzahl();
        f.Weg(g.shrines[5].P,5);int bild=0;
        while(!k.offen[5]&&bild++<140)f.Tick(Fahrt.Takt);
        Gegenstand(f);Check(k.offen[5]&&s.Getragen(1)!=null&&s.Getragen(3)!=null,"Auftakt");
        Check(f.Schmiede(s.Getragen(1)),"Aufwerten");
        int[] strecke=nr==1?new[]{3,4,1,2,5,6}:new[]{1,2,3,4,5,6};
        foreach(int i in strecke){
           var ziel=g.zones[i].P;int boss=i==2?0:i==4?1:i==6?2:-1;
           float beginn=k.zeit;bool ok=false;
           for(int frame=0;frame<60*132;frame++){
              Testspieler(f,bild++,log,ziel,i);
              if(f.p.hp<=0)break;
              if(boss>=0?k.tot[boss]:k.gesehen[i]&&(i==1||i==3||i==5)&&(Vector2.Distance(f.p.ort,ziel)<3.05f||i==5&&f.k.Boss!=null)){
                 ok=true;break;
              }
              if(frame%2400==2399)yield return null;
           }
           string rest=string.Join(",",k.gegner.Where(m=>m.zone==i&&m.hp>0).Select(m=>m.name+" "+RoundToInt(m.hp)));
           var line=FormattableString.Invariant($"{id};{nr};{stil};{i};{k.zeit-beginn:F1};{k.zeit:F1};{s.level};{f.p.hp:F1};{Vector2.Distance(f.p.ort,ziel):F1};{log.angriffe};{log.phasen};{log.zauber};{log.erwischt};{log.schaden};{log.trank};{log.ausweichen};{s.siege};{s.tode};{f.Offen};{s.besitz.Count};{(ok?"OK":rest)}");
           t.WriteLine(line);t.Flush();
           if(!ok){Log("Unterbrochen "+line+" · Figur "+f.p.ort+" Rest "+f.route.Count+" Ziel "+f.Naechster(f.p.ort,10.36f,11.02f)?.name);break;}
           if(boss>=0){
              for(int j=0;j<180&&k.beute.Count>0;j++){
                 var item=k.beute.FirstOrDefault(l=>l.teil.rank>=4&&Vector2.Distance(l.ort,f.p.ort)<14);if(item==null)break;
                 if(j%24==0)f.Weg(item.ort,Fahrt.ErstesTeil+item.teil.id);
                 f.Tick(Fahrt.Takt);Gegenstand(f);
              }
           }
        }
        if(k.gewonnen){siege++;Check(s.gefunden[5]>=1,"Kein Relikt");}
        runden++;
        Log($"Reise {id}/{nr} · {log.besiegt} Bosse · {log.phasen} Übergänge · {log.angriffe} Muster · {s.siege} Siege · {s.tode} Tode · {k.zeit:F1} Sekunden");
        yield return null;
      }
      Log($"Schluss {siege}/{runden}");if(modus==0)Check(siege==runden,"Dämmerung unvollständig");
    }
    Application.Quit(0);
 }
}
}