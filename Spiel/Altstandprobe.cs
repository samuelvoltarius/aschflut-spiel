using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace Aschflut {
// Altstandprobe: lädt echte Spielstände früherer Fassungen über den normalen Leseweg (Prüfsumme und Teste),
// spielt 20 s weiter, speichert im Speicher und lädt das Ergebnis erneut. Ordner: --altstand PFAD.
public partial class Ablauf {
 IEnumerator Altstandprobe(){
  int fehler=0,n=0;string ordner=Arg("--altstand");
  foreach(var pfad in Directory.GetFiles(ordner,"*.json")){
   string name=Path.GetFileNameWithoutExtension(pfad),text="";bool ok=false;n++;
   try{
    var s=Spielstand.LiesDatei(pfad);int hero=s.hero;
    var stufe=s.level;int besitz=s.besitz.Count,rang=s.TalentPunkteFrei;
    int plan=s.stufenplan,xpAlt=s.xp;float anteilAlt=stufe>=20?0:xpAlt/(float)(plan==0?Stufentempo.AltGrenze(stufe):s.Grenze);string zeug=string.Join(",",s.besitz.ConvertAll(q=>q.id+":"+q.level+":"+q.Guete));
    var f=new Fahrt(hero,s.modus,s.gebiet,s.seed,s);
    // O60: Stufe, Anteil zur nächsten Stufe und Ausrüstung überstehen die Umrechnung.
    bool fair=f.s.level==stufe&&f.s.stufenplan==Stufentempo.Fassung&&(stufe>=20||Mathf.Abs(f.s.xp/(float)f.s.Grenze-anteilAlt)<.002f)&&string.Join(",",f.s.besitz.ConvertAll(q=>q.id+":"+q.level+":"+q.Guete))==zeug;string um=xpAlt+" zu "+f.s.xp+" EP";
    int tiere=f.k.gegner.Count,lebend=f.k.gegner.FindAll(m=>m.hp>0).Count;
    for(int i=0;i<1200;i++){f.Tick(Fahrt.Takt);f.ausgabe.Clear();}
    var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(kopie,hero);
    var g=new Fahrt(hero,kopie.modus,kopie.gebiet,kopie.seed,kopie);
    fair&=g.s.xp==f.s.xp&&g.s.level==f.s.level;
    ok=fair&&g.s.level>=stufe&&g.s.besitz.Count==besitz&&g.k.gegner.Count>=tiere&&(g.s.TalentPunkteFrei==rang||g.s.level>stufe);
    text="Stufe "+stufe+" ("+um+(fair?"":", UMRECHNUNG FALSCH")+"), Besitz "+besitz+", Gegner "+tiere+" ("+lebend+" lebend), Gebiet "+s.gebiet+", nach 20 s und erneutem Laden Gegner "+g.k.gegner.Count+", Leben "+g.p.hp.ToString("F0");
   }catch(Exception e){text=e.GetType().Name+": "+e.Message;}
   if(!ok)fehler++;
   Log("Altstandprobe | "+(ok?"ok":"ABWEICHUNG")+" | "+name+" | "+text);yield return null;
  }
  if(n==0)fehler++;
  Log("Altstandprobe | Ergebnis | Stände "+(n-fehler)+"/"+n);Application.Quit(fehler==0?0:2);
 }
}
}
