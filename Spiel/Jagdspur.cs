using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Jagdverfeinerung im Bruch: gestufte Vorzeichen, Ausweichkonter und
// artreine Ausbeute. Die Mengen bleiben unverändert; die Tabelle ist die
// einzige Quelle für JagdBeute und Prüfung.
public partial class Fahrt {
  public static int Jagdart(Wache m)=>m.k>=9?m.k-9:m.k/3;
  public static int Jagdstufe(Wache m)=>m.Boss>=0?2:m.elite?1:0;

  public string Jagdtier(Wache m){
    if(m==null||g==null)return "";
    if(m.Boss>=0)return g.bosses[m.Boss].name;
    return m.elite?g.elites[m.k/3]:g.monsters[m.k].name;
  }

  // Eigenständige Ankündigung je Art und Stufe: Spuren und Geräusche für
  // gewöhnliche Tiere, ein warnender Vorbote für Eliten, ein Machtwort für Bosse.
  public string Jagdvorzeichen(Wache m){
    if(m==null)return "";
    int art=Jagdart(m),stufe=Jagdstufe(m);
    string[] spur={"Glutnester im Boden weisen den Weg",
                   "Nebel kräuselt sich am Boden",
                   "Knackende Äste verraten den Pfad"};
    string[] nah={"Die Glut schlägt Funken",
                  "Ein kalter Hauch zieht auf",
                  "Sichelschatten teilen das Licht"};
    string[] gross={"Der Glockenstoß kündigt sich an",
                    "Die Ebbe zieht sich zurück",
                    "Die Nacht wird sternenlos"};
    string wort=stufe==2?gross[art]:stufe==1?nah[art]:spur[art];
    return Jagdtier(m)+": "+wort;
  }

  // Ausweichen im richtigen Moment öffnet die Deckung gewöhnlicher Tiere.
  // Bosse behalten ihren unveränderten Kampfablauf.
  public bool Jagdkonter(Wache m,Vector2 ort,float radius){
    if(g==null||!g.Bruch||m==null||m.hp<=0||m.Boss>=0)return false;
    return p.schub>0&&Vector2.Distance(p.ort,ort)<radius+2.6f;
  }

  // Artreine Beute: gewöhnlich ein Artstoff, Eliten zusätzlich ein Kernstoff,
  // Bosse zwei und drei Stoffe ihrer Serie. Reihenfolge wie Jagdstoffe.
  public int[] Jagdausbeute(Wache m){
    var gabe=new int[6];
    if(m==null)return gabe;
    if(m.Boss>=0){
      gabe[2*m.Boss]=2;
      gabe[2*m.Boss+1]=3;
    }else{
      int art=2*(m.k/3);
      gabe[art]=1;
      if(m.elite)gabe[art+1]=1;
    }
    return gabe;
  }

  // Fährte des nächsten lebenden Tieres im Revier; erlaubt das Nachziehen
  // ohne Karte. Rufgegner und Gefallene zählen nicht.
  public Wache Jagdfaehrte(out float entfernung){
    Wache nah=null;
    entfernung=float.MaxValue;
    if(k==null||p==null)return null;
    foreach(var m in k.gegner){
      if(m.hp<=0||m.ruf)continue;
      float d=Vector2.Distance(m.ort,p.ort);
      if(d<entfernung){entfernung=d;nah=m;}
    }
    return nah;
  }

  public float JagdarenaAbstand(int boss){
    if(g==null||g.bosses==null||boss<0||boss>=g.bosses.Length)return -1;
    return Vector2.Distance(g.altar.P,g.zones[g.bosses[boss].zone].P);
  }

  public float JagdarenaAbstand(int a,int b){
    if(g==null||g.bosses==null||a<0||b<0||a>=g.bosses.Length||b>=g.bosses.Length)return -1;
    return Vector2.Distance(g.zones[g.bosses[a].zone].P,g.zones[g.bosses[b].zone].P);
  }
}
}
