using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
namespace Aschflut {
public partial class Ablauf {
 [Serializable]public sealed class Musterteil {public int id,rank,set,slot,quality,cost,worth;public string name;}
 [Serializable]public sealed class Musterfrau {public int hero,hp,power,seed;public float speed;public int[] enemy;public Musterteil[] gear,list;}
 [Serializable]public sealed class Mustersatz {public Musterfrau[] @ref;}
 IEnumerator Fundprobe(){
   string muster=Arg("--muster",Path.GetFullPath(Path.Combine(report,"../Spielraum")));
   for(int id=0;id<2;id++){
      var werte=JsonUtility.FromJson<Mustersatz>(File.ReadAllText(Path.Combine(muster,"Muster"+id+".json")));
      foreach(var ziel in werte.@ref){
        int nr=ziel.hero;
        var f=new Fahrt(nr,nr,id,6088227+nr);var s=f.s;
        void Wie(Fund a,Musterteil x){
          Check(a.id==x.id&&a.name==x.name&&a.rank==x.rank&&a.set==x.set&&a.slot==x.slot&&a.Guete==x.quality&&
             a.Preis==x.cost&&a.Splitter==x.worth,$"Abweichung {a.id} · {a.name} {a.Guete} / {x.name} {x.quality}");
        }
        Check(f.fx.kraft==ziel.power&&f.fx.hp==ziel.hp&&Mathf.Abs(f.fx.tempo-ziel.speed)<.00001f,"Grundwerte");
        for(int i=0;i<ziel.enemy.Length;i++)Check(f.k.gegner[i].max==ziel.enemy[i],"Wache "+i);
        Wie(s.Getragen(0),ziel.gear[0]);Wie(s.Getragen(2),ziel.gear[1]);
        foreach(var x in ziel.list)Wie(f.Wuerfle(),x);
        Check(s.seed==ziel.seed,"Loszustand");
        var l=f.Fall(f.p.ort,1,4,0);Check(f.Nehme(l)&&!f.Nehme(l),"Doppelter Fund");
        Check(f.Trage(l.teil)&&!f.Zerlege(l.teil),"Getragen");
        Check(!f.Schmiede(l.teil),"Ohne Splitter");
        s.splitter=53;int g=l.teil.Guete;
        Check(f.Schmiede(l.teil)&&f.Schmiede(l.teil)&&f.Schmiede(l.teil)&&!f.Schmiede(l.teil)&&l.teil.Guete>g,"Schmiede");
        var lockTeil=f.Fall(f.p.ort,4,3);
        Check(f.Nehme(lockTeil),"Aufnehmen");lockTeil.teil.fest=true;Check(!f.Zerlege(lockTeil.teil),"Sperre");
        lockTeil.teil.fest=false;Check(f.Zerlege(lockTeil.teil)&&!f.Zerlege(lockTeil.teil),"Zerlegen");
        f.Punkte(Stufentempo.Grenze(f.s.level));Check(f.Rune(1,1)&&!f.Rune(1,1),"Verteilung");
        var sig=f.Fall(f.p.ort,sig:id*3);Check(f.Nehme(sig)&&!f.Zerlege(sig.teil)&&f.Trage(sig.teil),"Unikat");
        var extra=f.Fall(f.p.ort,0,4);f.k.gesehen[1]=true;
        f.Reise(1-id);f.k.offen[5]=true;
        f.p.ort=f.g.zones[1].P;f.k.zeichen.Add(new Zeichen{wer=3,form="arc",ort=f.p.ort,zeit=.317f});
        Check(f.k.beute.Count==0&&s.Getragen(1).id==l.teil.id,"Eigentum");
        string path=Spielstand.Pfad(nr);
        Check(Spielstand.Speichere(f,out string error),error);
        int stand=s.folge;
        var geladen=Spielstand.Lade(nr,out error);
        Check(geladen!=null&&geladen.folge==stand&&geladen.gebiet==1-id&&geladen.Getragen(5).sig==id*3,error??"Reise");
        var b=new Fahrt(nr,nr,1-id,stand:geladen);
        Check(b.k.offen[5]&&b.k.zeichen.Count==1&&Mathf.Abs(b.k.zeichen[0].zeit-.317f)<.00001f,"Warnzeit");
        b.Reise(id);
        Check(b.k.beute.Count==1&&b.k.beute[0].teil.id==extra.teil.id&&b.k.gesehen[1],"Rückfahrt");
        while(b.s.Tasche<Fahrt.Platz)b.s.besitz.Add(b.Wuerfle());
        Check(!b.Nehme(b.k.beute[0])&&b.k.beute.Count==1,"Volle Tasche");
        Check(Spielstand.Speichere(b,out error),error);
        var duell=new Fahrt(nr,0,1,duell:true);
        long date=File.GetLastWriteTimeUtc(path).Ticks;
        Check(Spielstand.Speichere(duell,out error)&&File.GetLastWriteTimeUtc(path).Ticks==date,"Übung schreibt Profil");
        Check(Test&&Path.GetFullPath(path).StartsWith(Path.GetFullPath(report)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Testverzeichnis");
        File.WriteAllText(path,"{}");
        var rettung=Spielstand.Lade(nr,out error);
        Check(rettung!=null&&rettung.folge==stand&&error!=null,"Zweite Generation");
        Check(Spielstand.Speichere(b,out error),error);
        Log($"Fundtest {nr} · Welt {id} · {ziel.list.Length}+2 Werte und {ziel.enemy.Length} Gegner, volle Tasche, Havarie und Rückfahrt OK");
        yield return null;
      }
   }
   Log("Fundprobe OK");Application.Quit(0);
 }
}
}