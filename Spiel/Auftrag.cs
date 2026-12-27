using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Drei Nebenaufträge im Glockenbruch (Spuren 9–11). Fortschritt liegt in Erinnerung.auftrag,
// "geborgen" bleibt wie bisher Erinnerung.geloest (einmalig, alte Stände bleiben gültig).
// Stufen: 0 offen, 1 Spur gelesen, 2 Klöppel gerichtet (nur Auftrag 2), 3 geborgen.
public partial class Fahrt {
  static readonly int[] auftragMenge={3,2,2};
  static readonly string[] auftragWild={"Glutwild","Nebelwild","Sichelwild"};

  public int[] AuftragStufen{
    get{
      if(e.auftrag==null||e.auftrag.Length!=3)e.auftrag=new int[3];
      return e.auftrag;
    }
  }
  public int AuftragStufe(int nr){
    if(nr<0||nr>2)return 0;
    return e.geloest[nr]?3:Clamp(AuftragStufen[nr],0,2);
  }
  int Haben(int art)=>s.vorrat!=null&&art>=0&&art<s.vorrat.Length?s.vorrat[art]:0;
  void AuftragMeldung(string text){Anstoss("info",p.ort,text:text);letzteMeldung=k.zeit;}

  static string AuftragLesetext(int nr)=>nr==0
    ?"Verkohlte Pfoten führen zu einer erkalteten Feuerstelle. Mit 3 Glutschuppen von Glutwild lässt sich die Köhlerglut neu entfachen."
    :nr==1
    ?"Eine Schwinge aus Nebel liegt im Moos. Zum Schienen brauchst du 2 Nebelfedern von Nebelwild und ein Fläschchen."
    :"Der Klöppel des stummen Tors ist verbogen. Vesper richtet ihn am Amboss, wenn du ihr 2 Sichelhorn bringst.";

  Fund AuftragStueck(int slot,int serie,string name){
    var o=Wuerfle(slot,3,JagdSet(serie));
    if(o==null)return null;
    o.name=name;
    if(s.Tasche<s.TaschenKapazitaet){s.besitz.Add(o);s.gefunden[o.rank]++;}
    else k.beute.Add(new Lose{teil=o,ort=p.ort,seit=k.zeit});
    Anstoss("loot",p.ort,w.Farbe(o.rank),o.id);geaendert=true;
    return o;
  }

  void AuftragAbschluss(int nr,string text){
    Erfuellt(nr);
    if(e.verfolge<0)for(int i=0;i<3;i++)if(!e.geloest[i]&&AuftragStufen[i]>0){e.verfolge=i;break;}
    AuftragMeldung(text);geaendert=true;
  }

  // Eine aufgezehrte Jagd darf einen begonnenen Auftrag nicht dauerhaft sperren.
  // Nur wenn kein geeignetes Tier mehr lebt, kehrt ein gewöhnliches Tier an
  // einem vorhandenen, zugänglichen Startplatz zurück; keine Beute wird erzeugt.
  bool AuftragWildErneuern(int nr){
    if(Haben(2*nr)>=auftragMenge[nr])return false;
    foreach(var m in k.gegner)
      if(m.hp>0&&!m.ruf&&Jagdart(m)==nr&&(!g.Zu(m.zone)||Offen))return false;
    foreach(var start in g.spawn){
      if(start.k<0||start.k>=9||start.k/3!=nr||start.elite||g.Zu(start.zone)&&!Offen)continue;
      Stelle(start.k,start.P,start.zone);geaendert=true;
      return true;
    }
    return false;
  }

  // Wirkung am Leuchten selbst (Fundort).
  public bool Auftrag(int nr){
    if(g==null||!g.Bruch||nr<0||nr>2||e.geloest[nr])return false;
    if(k.gefahr>0)return Sage("Hier lässt sich erst nach dem Kampf verweilen.");
    var st=AuftragStufen;
    if(st[nr]==0){
      st[nr]=1;e.verfolge=nr;geaendert=true;
      AuftragWildErneuern(nr);
      AuftragMeldung(AuftragLesetext(nr));return true;
    }
    if(AuftragWildErneuern(nr))return Sage("Neue Spuren führen ins Jagdgebiet. Folge dem Auftragsziel.");
    if(nr==0){
      if(Haben(0)<3)return Sage("Es fehlen "+(3-Haben(0))+" Glutschuppen. Glutwild trägt sie.");
      s.vorrat[0]-=3;JagdGabe(1,3);
      AuftragAbschluss(0,"Die Köhlerglut brennt wieder.   +3 Schmelzherz");return true;
    }
    if(nr==1){
      if(Haben(2)<2)return Sage("Es fehlen "+(2-Haben(2))+" Nebelfedern. Nebelwild trägt sie.");
      if(p.traenke<=0)return Sage("Du brauchst ein Fläschchen, um die Schwinge zu versorgen.");
      s.vorrat[2]-=2;p.traenke--;JagdGabe(3,3);
      AuftragAbschluss(1,"Die Schwinge ist geschient.   +3 Gischtperle");return true;
    }
    if(st[2]==1)return Sage("Der Klöppel ist verbogen. Vesper richtet ihn gegen 2 Sichelhorn.");
    JagdGabe(5,2);
    var o=AuftragStueck(0,2,"Klöppelwacht · Gewand");
    AuftragAbschluss(2,"Das stumme Tor klingt wieder.   +2 Kronensplitter"+(o!=null?"   +"+o.name:""));return true;
  }

  // Wirkung bei Vesper in der Schmiedewacht (zweiter Weg bzw. Rückkehr).
  // Vesper-Abgabe: ohne Verfolgung nie eine Belohnung; Armreif/Stiefel brauchen ein zweites E (oder Knopf in der Liste).
  int vesperWahl=-1;
  float vesperBis;

  public bool AuftragBereit(int nr){
    if(g==null||!g.Bruch||nr<0||nr>2||e.geloest[nr])return false;
    int st=AuftragStufe(nr);
    if(st!=1)return false;
    return nr==0?Haben(0)>=3:nr==1?Haben(2)>=2&&p.traenke>0:Haben(4)>=2;
  }
  public bool VesperWartet(int nr)=>vesperWahl==nr&&k.zeit<vesperBis&&AuftragBereit(nr);
  public static string VesperPreis(int nr)=>nr==0?"3 Glutschuppen":nr==1?"2 Nebelfedern und 1 Fläschchen":"2 Sichelhörner";
  public static string VesperLohn(int nr)=>nr==0?"Köhlerglut · Armreif":nr==1?"Windfeder · Stiefel":"gerichteter Klöppel";

  // Verfolgung ein-/ausschalten; true = jetzt verfolgt.
  public bool AuftragVerfolgen(int nr){
    if(g==null||!g.Bruch||nr<0||nr>2||AuftragStufe(nr)==3)return false;
    e.verfolge=e.verfolge==nr?-1:nr;vesperWahl=-1;geaendert=true;
    return e.verfolge==nr;
  }

  bool VesperAbgabe(int nr){
    var st=AuftragStufen;vesperWahl=-1;
    if(nr==0){
      s.vorrat[0]-=3;var o=AuftragStueck(1,0,"Köhlerglut · Armreif");
      AuftragAbschluss(0,"Vesper schmiedet die Glut zu einem Armreif.   +"+(o!=null?o.name:"Armreif"));return true;
    }
    if(nr==1){
      s.vorrat[2]-=2;p.traenke--;var o=AuftragStueck(2,1,"Windfeder · Stiefel");
      AuftragAbschluss(1,"Vesper näht aus den Federn Stiefel.   +"+(o!=null?o.name:"Stiefel"));return true;
    }
    s.vorrat[4]-=2;st[2]=2;e.verfolge=2;geaendert=true;
    AuftragMeldung("Der Klöppel ist gerichtet. Häng ihn am stummen Tor ein.");return true;
  }

  // Reihenfolge: verfolgter Auftrag zuerst, dann die Pflichtstufe (Klöppel). Armreif/Stiefel nur bei Verfolgung.
  public bool AuftragVesper(bool bestaetigt=false){
    if(g==null||!g.Bruch||k.gefahr>0||probe)return false;
    int nr=-1;
    if(e.verfolge>=0&&e.verfolge<3&&AuftragBereit(e.verfolge))nr=e.verfolge;
    else if(AuftragBereit(2))nr=2;
    if(nr<0)return false;
    if(nr==2)return VesperAbgabe(2);
    if(bestaetigt||VesperWartet(nr))return VesperAbgabe(nr);
    vesperWahl=nr;vesperBis=k.zeit+6;
    AuftragMeldung("Vesper bietet: "+VesperLohn(nr)+" für "+VesperPreis(nr)+". Drücke "+TasteAnsprechen+" noch einmal zum Annehmen, oder gib am Fundort ab.");
    return true;
  }

  // Satz für Vesper, wenn der Auftrag gerade eine Antwort braucht; sonst null.
  public string AuftragRede(){
    if(g==null||!g.Bruch)return null;
    for(int i=0;i<3;i++){
      int st=AuftragStufe(i);
      if(st==0||st==3)continue;
      int fehlt=Max(0,auftragMenge[i]-Haben(2*i));
      if(i==2&&st==2)return "Der Klöppel ist gerichtet. Häng ihn am stummen Tor ein.";
      if(fehlt>0)return "Dir fehlen noch "+fehlt+" × "+Jagdstoffe[2*i]+". Jag "+auftragWild[i]+".";
      if(i==0)return "Genug Glutschuppen. Leg sie am Kohlenwald ab oder lass mich einen Armreif daraus schmieden.";
      if(i==1)return "Genug Nebelfedern. An der Schwinge gibt es Gischtperlen, bei mir Stiefel. Ein Fläschchen kostet beides.";
      return "Gib mir die Sichelhörner, dann richte ich den Klöppel.";
    }
    return null;
  }

  public Ziel AuftragZiel(int nr){
    var r=buch.records[nr];var ort=g.shrines[9+nr];int st=AuftragStufe(nr);
    if(st==0)return new Ziel(ort,r.name,"Lies die Spur am Fundort mit "+TasteAnsprechen+".");
    if(nr==2&&st==2)return new Ziel(ort,r.name,"Häng den gerichteten Klöppel am stummen Tor ein. "+TasteAnsprechen+" am Leuchten.");
    int haben=Haben(2*nr),soll=auftragMenge[nr];
    string stand=r.name+"   ·   "+Min(haben,soll)+" / "+soll;
    if(haben<soll){
      Wache m=null;float d=float.MaxValue;
      foreach(var a in k.gegner){
        if(a.hp<=0||a.ruf||Jagdart(a)!=nr||g.Zu(a.zone)&&!Offen)continue;
        float f=Vector2.Distance(a.ort,p.ort);
        if(f<d){d=f;m=a;}
      }
      string was="Erjage "+auftragWild[nr]+" für "+Jagdstoffe[2*nr]+".";
      return m!=null?new Ziel(m.ort,stand,was,Jagdtier(m)):new Ziel(ort,stand,"Keine Fährte im offenen Gebiet. Kehre zum Fundort zurück und untersuche ihn erneut.");
    }
    if(nr==0)return new Ziel(ort,stand,"Am Fundort 3 Schmelzherzen, bei Vesper ein Armreif. Du wählst.");
    if(nr==1&&p.traenke<=0)return new Ziel(g.shrines[1],stand,"Fülle am Quellkelch ein Fläschchen auf. Danach wähle Fundort oder Vesper.");
    if(nr==1)return new Ziel(ort,stand,"Am Fundort 3 Gischtperlen, bei Vesper Stiefel. Beides kostet ein Fläschchen.");
    return new Ziel(g.shrines[8],stand,"Bring die Sichelhörner zu Vesper.");
  }
}
}
