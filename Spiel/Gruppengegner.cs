using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gruppengegner (Z61, Z62, Z66): Gegner für fünf. Zu ihren bisherigen Angriffen, denen man ausweichen kann, kommen
//  - Hiebe gegen das gewählte Ziel: nur ein Tank hält sie lange aus,
//  - Wogen gegen alle: die Gruppe braucht einen Heiler,
//  - ein Urteil mit Ansage: jemand mit einer Unterbrechung muss es verhindern.
// Gewöhnliche Gegner haben gruppe=0 und bleiben unverändert.
public partial class Fahrt {
 public const float GruppenLeine=36,GruppenFern=30,GruppenEnde=70,HiebTakt=2,WogeTakt=9,UrteilTakt=15,UrteilDauer=2.6f,WutNach=120,Blutdurst=.2f;
 // art 1 Helfer, 2 Anführer. "wucht" ist der Hieb im Verhältnis zur normalen Angriffskraft.
 public void Gruppengegner(Wache m,float leben,float wucht,int art=1){
  m.max=Fund.Rund(m.max*leben);m.hp=m.max;m.gruppe=art;m.wucht=wucht;
 }
 // Ein Gruppengegner gibt erst auf, wenn niemand Lebendes mehr in seiner Nähe ist. Wie weit der Kampf vom Heimort weggewandert
 // ist, zählt nicht: Sonst vergisst er die Gruppe mitten im Kampf, heilt und wird vom nächsten Treffer wieder geweckt (O99).
 // Nur wer ihn quer durchs Land zieht, verliert ihn; dann steht er wieder heil an seinem Platz.
 bool GruppenVorbei(Wache m){
  if(Vector2.Distance(m.ort,m.heim)>GruppenEnde)return true;
  for(int i=0;i<Gruppenplaetze;i++)if(Lebt(i)&&(i==0||Mitglied(i)!=null)&&Vector2.Distance(Ortvon(i),m.ort)<GruppenFern)return false;
  return Vector2.Distance(m.heim,Zort(m))>GruppenLeine;
 }
 void GruppenHeim(Wache m){
  k.zeichen.RemoveAll(z=>z.wer==m.id);m.ort=m.heim;m.hp=m.max;m.alarm=m.starr=m.verlangsamt=m.stoss=m.treffer=m.ritt=m.gesang=m.kampfzeit=0;
  m.phase=0;m.urteil=m.brechbar=m.kennt=m.reiz=false;m.hass=null;m.opfer=0;Sage(m.name+" kehrt an seinen Platz zurück.");
 }
 void GruppenSchritt(Wache m,float d,float dt){
  m.kampfzeit+=dt;m.hiebzeit-=dt;
  // Solange jemand aus der Gruppe in der Halle steht, geht der Kampf weiter; niemand setzt ihn durch Weglaufen um eine Ecke zurück.
  if(d<GruppenFern&&!GruppenVorbei(m)){m.alarm=5.8f;m.kennt=true;m.reizort=Zort(m);}
  float zorn=m.kampfzeit>WutNach?1+(m.kampfzeit-WutNach)/30:1;
  // Jeder Gefallene macht den Anführer stärker; Wiederbeleben nimmt ihm das wieder.
  if(GruppeDa&&m.gruppe>1){if(p.hp<=0)zorn+=Blutdurst;foreach(var c in s.gruppe)if(c.hp<=0)zorn+=Blutdurst;}
  if(m.gruppe>1){
   if(m.kampfzeit<=dt){m.wogezeit=6;m.urteilzeit=10;}
   m.wogezeit-=dt;m.urteilzeit-=dt;
   if(m.urteil){
    if(!m.brechbar){m.urteil=false;m.urteilzeit=UrteilTakt;}
    else if(m.gesang<=0){m.urteil=m.brechbar=false;m.urteilzeit=UrteilTakt;GruppenWoge(m,m.kraft*m.wucht*1.5f*zorn,"urteil");}
    return;
   }
   if(m.starr>0||m.gesang>0||m.ritt>0)return;
   if(m.urteilzeit<=0){
    m.urteil=m.brechbar=true;m.gesang=m.ansage=UrteilDauer;m.titel="Urteil der Tiefe";m.warten=Max(m.warten,UrteilDauer+.6f);
    Anstoss("bossCast",m.ort,0x9fe0ff,m.id,m.titel);return;
   }
   if(m.wogezeit<=0){m.wogezeit=WogeTakt;GruppenWoge(m,m.kraft*m.wucht*.42f*zorn,"woge");}
  }
  if(m.horn&&HornSchritt(m,dt))return;
  if(m.hiebzeit>0||m.starr>0||m.gesang>0||m.ritt>0||d>m.r+2.1f||!Lebt(m.opfer))return;
  m.hiebzeit=m.gruppe>1?HiebTakt:HiebTakt*1.3f;m.schwung=Max(m.schwung,.4f);
  float kraft=m.kraft*m.wucht*zorn*(m.gruppe>1?1:.35f);
  // Nur ein Tank hat gelernt, solche Hiebe abzufangen; alle anderen trifft der Anführer schwerer.
  if(RolleVon(m.opfer)!=Rolle.Tank){if(m.gruppe>1)kraft*=1.7f;}else if(m.opfer==0)kraft*=.5f;
  Anstoss("cleave",m.ort,m.farbe,m.id,r:m.r+1.4f,ziel:new Vector2(m.winkel,.9f));if(m.opfer!=0||!Werk.Haelt(this,m,kraft))LeidenAn(m.opfer,kraft,m,"hieb");
 }
 void GruppenWoge(Wache m,float kraft,string grund){
  Anstoss("wave",m.ort,grund=="urteil"?0xff7d5c:0x6fb8d8,m.id,r:9);
  for(int i=0;i<Gruppenplaetze;i++)if(Lebt(i)&&(i==0||Mitglied(i)!=null)&&Vector2.Distance(Ortvon(i),m.ort)<24)LeidenAn(i,kraft,m,grund);
 }
 // Gruppengegner holen ein Ziel ein, das nur wegläuft; ein Tank in ihrer Nähe merkt davon nichts.
 float GruppenTempo(Wache m,float d)=>m.gruppe==0||d<m.r+1.9f?1:Max(1,fx.tempo*1.06f/Max(.1f,m.tempo));
}
}
