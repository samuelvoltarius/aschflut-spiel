using System;
using System.Collections.Generic;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Klassenkraft der gemeinsamen Welt (Flutstand, Klang, Takt, Schatten) und die Zeichen am gewählten Gegner.
// Namen, Marken und Zeiten kommen vom Server („wege“), der Stand aus „wegstand“, die Lage des Gegners aus „gegnerlage“.
public partial class Ablauf {
 [Serializable] sealed class NetzKraft{public string name;public string[] lagen;public float[] marken,sinken;public float ruhe,ruecklauf,schlag,fenster,verbrauch,rest;}
 [Serializable] sealed class NetzWege{public string klasse;public NetzKraft kraft;}
 [Serializable] sealed class NetzWegstand{public float stand=-1,schlag=-1,nebel;public bool ruhend;}
 [Serializable] sealed class NetzGegnerlage{public int quelle,gift,rein;public float giftRest,reinRest,nass,bloesse,schwaeche,langsam,fessel;[NonSerialized]public float seit;}
 const float NetzKampfRuhe=5,NetzWegMax=.4f;const int NetzWegProben=3;
 NetzKraft netzKraft;float netzKraftStand=-1,netzKraftZeit,netzSchlagAb,netzNebelBis;bool netzKraftRuht,netzKraftGefragt;
 // Laufzeit der Leitung hin und zurück: Zeit zwischen der Frage nach den Wegen und ihrer Antwort, die kleinste aus drei Fragen.
 float netzWeg=-1,netzWegSeit,netzWegNaechste;int netzWegProben;
 readonly Dictionary<int,NetzGegnerlage> netzLagen=new Dictionary<int,NetzGegnerlage>();
 void NetzKraftLoeschen(){netzKraft=null;netzKraftStand=-1;netzKraftRuht=netzKraftGefragt=false;netzSchlagAb=netzNebelBis=netzWegSeit=netzWegNaechste=0;netzWeg=-1;netzWegProben=0;netzLagen.Clear();}
 bool NetzKraftMeldung(string typ,string json){
  float t=Time.unscaledTime;
  if(typ=="wege"){
   if(netzWegSeit>0){float w=Time.realtimeSinceStartup-netzWegSeit;if(netzWeg<0||w<netzWeg)netzWeg=w;netzWegSeit=0;}
   var k=JsonUtility.FromJson<NetzWege>(json)?.kraft;if(k!=null&&!string.IsNullOrEmpty(k.name)&&k.lagen?.Length==3&&k.marken?.Length==2)netzKraft=k;return true;
  }
  if(typ=="gegnerlage"){var g=JsonUtility.FromJson<NetzGegnerlage>(json);if(g!=null&&g.quelle>0){g.seit=t;if(netzLagen.Count>=64&&!netzLagen.ContainsKey(g.quelle))netzLagen.Clear();netzLagen[g.quelle]=g;}return true;}
  if(typ!="wegstand")return false;
  var s=JsonUtility.FromJson<NetzWegstand>(json);if(s==null)return true;
  if(s.stand>=0&&s.stand<=100){netzKraftStand=s.stand;netzKraftRuht=s.ruhend;netzKraftZeit=t;}
  if(s.schlag>=0&&s.schlag<=10)netzSchlagAb=t+s.schlag;
  netzNebelBis=s.nebel>0&&s.nebel<=60?t+s.nebel:0;
  return true;
 }
 void NetzKraftTick(float dt){
  if(!EigeneNetzklasse.Kraft)return;float t=Time.unscaledTime;
  bool messen=netzKraft!=null&&netzKraft.schlag>0&&netzWegProben<NetzWegProben&&t>=netzWegNaechste;
  if((!netzKraftGefragt||messen)&&HilfeFrei){netzKraftGefragt=true;netzWegProben++;netzWegNaechste=t+4;netzWegSeit=Time.realtimeSinceStartup;HilfeSende("wege",NetzJson("wege"));}
  // Zwischen zwei Meldungen zählt der Stand so weiter wie am Server: Der Takt sinkt immer, alles andere läuft erst nach dem Kampf zur Ruhelage.
  var k=netzKraft;if(k==null||netzKraftStand<0)return;bool ruht=netzKraftRuht||t-netzKraftZeit>NetzKampfRuhe;
  if(ruht)netzKraftStand=Mathf.MoveTowards(netzKraftStand,k.ruhe,k.ruecklauf*dt);
  else if(k.sinken?.Length==2)netzKraftStand=Mathf.Max(0,netzKraftStand-(netzKraftStand>k.marken[0]?k.sinken[1]:k.sinken[0])*dt);
 }
 // 0 bis 1 von Schlag zu Schlag. Beide Wege der Leitung sind abgezogen: Wer beim Aufleuchten drückt, kommt rechtzeitig am Server an.
 float NetzSchlagPhase(){float d=netzKraft.schlag;return Mathf.Repeat(Time.unscaledTime-netzSchlagAb+Mathf.Clamp(netzWeg,0,NetzWegMax),d)/d;}
 void NetzKraftHud(){
  var k=netzKraft;if(k==null||!EigeneNetzklasse.Kraft)return;
  float s=netzKraftStand<0?k.ruhe:netzKraftStand;int lage=s<=k.marken[0]?0:s>=k.marken[1]?2:1,farbe=EigeneNetzklasse.Farbe;
  bool takt=k.schlag>0&&netzSchlagAb>0,nebel=netzNebelBis>Time.unscaledTime;float h=takt||nebel?60:38;
  u.Grund(20,123,247,h,Dunkel,.84f);u.Grund(20,123,2,h,farbe,.95f);
  u.Wort(k.name,36,137,14,Elfen,0,0,0,1,118);u.Wort(k.lagen[lage],253,137,13,lage==1?Text:Gold,0,2,0,1,92);
  u.Grund(34,150,219,5,0x241d20);u.Grund(34,150,219*s/100,5,farbe);
  foreach(var m in k.marken)if(m>0)u.Grund(34+219*m/100-1,147,2,11,Gold,.9f);
  if(takt){
   // Zwei Marken laufen von außen zur Mitte und treffen sich auf dem Schlag; das helle Feld ist die Zeit, in der eine Kunst als im Takt gilt.
   float p=NetzSchlagPhase(),weit=108,f=Mathf.Clamp01(k.fenster/k.schlag),mx=143.5f;bool auf=p<=f||p>=1-f;
   u.Grund(mx-weit*f,166,weit*2*f,9,Gold,auf?.5f:.16f);u.Grund(34,170,219,1,Linie);
   for(int r=-1;r<=1;r+=2)u.Grund(mx+r*weit*(1-p)-1,165,2,11,auf?Elfen:Text);u.Raute(mx,170.5f,auf?6:4,Gold,1,auf);
  }else if(nebel)u.Wort("Nebel · "+Mathf.CeilToInt(netzNebelBis-Time.unscaledTime)+" s",36,171,13,Elfen);
 }
 // Was auf dem gewählten Gegner liegt, in Worten. Gift, Läuterung und Nässe schickt der Server nur dem, von dem sie stammen.
 string NetzLageText(int id){
  if(!netzLagen.TryGetValue(id,out var g))return "";float v=Time.unscaledTime-g.seit;string t="";
  void Dazu(string name,float rest,int stufen=0){if(rest>v)t+=(t==""?"":"  ·  ")+name+(stufen>1?" "+stufen:"");}
  Dazu("Vergiftet",g.gift>0?g.giftRest:0,g.gift);Dazu("Geläutert",g.rein>0?g.reinRest:0,g.rein);Dazu("Durchnässt",g.nass);Dazu("Blöße",g.bloesse);Dazu("Geschwächt",g.schwaeche);
  if(g.fessel>v)Dazu("Gefesselt",g.fessel);else Dazu("Verlangsamt",g.langsam);return t;
 }
}
}
