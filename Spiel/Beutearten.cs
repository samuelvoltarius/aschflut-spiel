using System;

namespace Aschflut {
// D29: Eigene, normalisierte Gewichtstabellen fuer Gegnerbeute. Die Tabelle waehlt
// nur slot 0..4, rank 1..4 und set 0..3; sie erzeugt keine Funde, keine Werte und
// keinen Reliktfund (slot 5). Ob und wie oft Fall(...) laeuft, bleibt im Todespfad.
// Bosse, Relikte, Auftragsobjekte und feste Sonderbeute laufen nicht ueber diese Tabelle.
public enum BeuteGebiet { Gezeitenkloster=0, Meer=1, Bruch=2 }
public enum Bedrohung { Gewoehnlich=0, Elite=1 }

// Die Werte sind die tatsaechlichen Gegnerarten aus Weg0/Weg1/Weg2 (Gebiet*9 + k).
public enum Gegnerart {
  Unbekannt=-1,
  Glutlaeufer=0, Kesselrufer=1, Schlackentraeger=2,
  Salzkriecher=3, Sirene=4, Korallenritter=5,
  Nachtfalter=6, Kantor=7, Sternwaechter=8,
  Muenzkrabbe=9, Laternenfisch=10, Riffbrecher=11,
  Sturmrochen=12, Schirmqualle=13, Kaemmerschnecke=14,
  Splitterfink=15, Glasauge=16, Kielwaechter=17,
  Funkenmolch=18, Glutspeier=19, Kammwache=20,
  Nebelgleiter=21, Regenfalk=22, Wogenreiher=23,
  Sichelbock=24, Glanzhorn=25, Gratwaechter=26
}

public struct Beutewahl {
  public int slot,rank,set;
  public Beutewahl(int slot,int rank,int set){this.slot=slot;this.rank=rank;this.set=set;}
  public override string ToString(){return slot+"/"+rank+"/"+set;}
}

public sealed class BeuteRegelFehler:InvalidOperationException {
  public BeuteRegelFehler(string meldung):base("Beutearten: "+meldung){}
}

// Positive Gewichte werden erst beim Ziehen normiert; Wahrscheinlichkeiten summieren
// sich auf 1. Ein Wurf ausserhalb [0,1] oder NaN wird deterministisch geklemmt.
public sealed class Gewichtsreihe {
  readonly int[] g;readonly int summe;
  public Gewichtsreihe(int[] gewichte){
    if(gewichte==null||gewichte.Length==0)throw new ArgumentException("Beutearten: Gewichtsreihe leer.");
    g=(int[])gewichte.Clone();int s=0;
    for(int i=0;i<g.Length;i++){
      if(g[i]<=0)throw new ArgumentException("Beutearten: Gewicht muss positiv sein.");
      checked{s+=g[i];}
    }
    summe=s;
  }
  public int Anzahl{get{return g.Length;}}
  public int Summe{get{return summe;}}
  public int Gewicht(int index){
    if(index<0||index>=g.Length)throw new ArgumentOutOfRangeException("index");
    return g[index];
  }
  public double Wahrscheinlichkeit(int index){return Gewicht(index)/(double)summe;}
  public double[] Wahrscheinlichkeiten(){
    var p=new double[g.Length];for(int i=0;i<g.Length;i++)p[i]=g[i]/(double)summe;return p;
  }
  public int Ziehe(float wurf){
    double ziel=Beutearten.Wurf01(wurf)*summe,lauf=0;
    for(int i=0;i<g.Length;i++){lauf+=g[i];if(ziel<lauf)return i;}
    return g.Length-1;
  }
}

// Jede Art traegt ihre eigene oekologische Gewichtung:
// Rang: [1,2,3,4]; SlotGruppe: [Kern 0..2, Erweiterung 3..4];
// KernSlots: [0,1,2]; RandSlots: [3,4]; Tradition: [lokal, allgemein];
// LokaleSets/AllgemeineSets: [set0,set1,set2,set3].
public sealed class ArtTabelle {
  public readonly Gegnerart Art;public readonly BeuteGebiet Gebiet;public readonly int ArtIndex;public readonly string Name;
  public readonly Gewichtsreihe Rang,SlotGruppe,KernSlots,RandSlots,Tradition,LokaleSets,AllgemeineSets;
  public ArtTabelle(Gegnerart art,BeuteGebiet gebiet,int artIndex,string name,
    int[] rang,int[] slotGruppe,int[] kernSlots,int[] randSlots,int[] tradition,int[] lokalSets,int[] allgemeinSets){
    if(artIndex<0||artIndex>8)throw new ArgumentException("Beutearten: ArtIndex ausserhalb 0..8.");
    Art=art;Gebiet=gebiet;ArtIndex=artIndex;Name=name??"";
    Rang=Reihe(rang,4,"Rang");SlotGruppe=Reihe(slotGruppe,2,"SlotGruppe");
    KernSlots=Reihe(kernSlots,3,"KernSlots");RandSlots=Reihe(randSlots,2,"RandSlots");
    Tradition=Reihe(tradition,2,"Tradition");LokaleSets=Reihe(lokalSets,4,"LokaleSets");
    AllgemeineSets=Reihe(allgemeinSets,4,"AllgemeineSets");
  }
  static Gewichtsreihe Reihe(int[] werte,int laenge,string was){
    if(werte==null||werte.Length!=laenge)throw new ArgumentException("Beutearten: "+was+" braucht "+laenge+" Gewichte.");
    return new Gewichtsreihe(werte);
  }
  // Mindeststufe je Rang: 1,1,3,6. level<=0 bedeutet "nicht angegeben" und hebt nicht an.
  public int RangZiehen(float wurf,int level){
    int lv=Beutearten.LevelWert(level),summe=0;
    for(int i=0;i<4;i++)if(lv>=Beutearten.RangMindestLevel[i])summe+=Rang.Gewicht(i);
    if(summe<=0)return 1;
    double ziel=Beutearten.Wurf01(wurf)*summe,lauf=0;
    for(int i=0;i<4;i++){
      if(lv<Beutearten.RangMindestLevel[i])continue;
      lauf+=Rang.Gewicht(i);if(ziel<lauf)return i+1;
    }
    for(int i=3;i>=0;i--)if(lv>=Beutearten.RangMindestLevel[i])return i+1;
    return 1;
  }
  public double RangWahrscheinlichkeit(int rank,int level){
    if(rank<1||rank>4)return 0;
    int lv=Beutearten.LevelWert(level),summe=0;
    for(int i=0;i<4;i++)if(lv>=Beutearten.RangMindestLevel[i])summe+=Rang.Gewicht(i);
    if(summe<=0||lv<Beutearten.RangMindestLevel[rank-1])return 0;
    return Rang.Gewicht(rank-1)/(double)summe;
  }
  public int SlotZiehen(float gruppe,float innerhalb){
    int g=SlotGruppe.Ziehe(gruppe);
    return g==0?KernSlots.Ziehe(innerhalb):3+RandSlots.Ziehe(innerhalb);
  }
  public int SetZiehen(float tradition,float innerhalb){
    bool lokal=Tradition.Ziehe(tradition)==0;
    return (lokal?LokaleSets:AllgemeineSets).Ziehe(innerhalb);
  }
}

public static class Beutearten {
  public const int MaxLevel=20;
  // Voraussetzungen aehneln Mindeststufen: hoehere Raenge erst ab Stufe 3 bzw. 6.
  public static readonly int[] RangMindestLevel={1,1,3,6};
  static readonly int[] AllgKloster={30,30,20,20},AllgMeer={25,25,30,20},AllgBruch={20,15,25,40};
  static readonly ArtTabelle[] Tabellen=Erstelle();
  static readonly ArtTabelle[] Ersatz=ErsatzErstelle();

  public static int AnzahlArten{get{return Tabellen.Length;}}
  public static ArtTabelle[] AlleTabellen{get{return (ArtTabelle[])Tabellen.Clone();}}
  public static ArtTabelle Tabelle(Gegnerart art){
    int i=(int)art;return i>=0&&i<Tabellen.Length?Tabellen[i]:null;
  }
  public static ArtTabelle Tabelle(BeuteGebiet gebiet,int artIndex){
    if(!GebietGueltig(gebiet)||artIndex<0||artIndex>8)return null;
    return Tabellen[(int)gebiet*9+artIndex];
  }
  public static Gegnerart Art(BeuteGebiet gebiet,int artIndex){
    if(!GebietGueltig(gebiet)||artIndex<0||artIndex>8)return Gegnerart.Unbekannt;
    return (Gegnerart)((int)gebiet*9+artIndex);
  }
  static bool GebietGueltig(BeuteGebiet gebiet){int g=(int)gebiet;return g>=0&&g<=2;}
  static Bedrohung NormalisiereBedrohung(Bedrohung b){return (int)b==1?Bedrohung.Elite:Bedrohung.Gewoehnlich;}
  static Bedrohung NormalisiereBedrohung(int b){return b==1?Bedrohung.Elite:Bedrohung.Gewoehnlich;}
  internal static double Wurf01(float wurf){
    if(float.IsNaN(wurf)||wurf<=0f)return 0.0;
    if(wurf>=1f)return 1.0;
    return (double)wurf;
  }
  internal static int LevelWert(int level){return level<=0||level>MaxLevel?MaxLevel:level;}

  // Fuenf externe Wuerse: w1 Rang, w2 Slotgruppe, w3 Slot in der Gruppe,
  // w4 Set-Tradition (lokal/allgemein), w5 Set in der Tradition.
  // level ist optional; <=0 oder ungueltig bedeutet ohne Mindeststufenfilter.
  public static Beutewahl Waehle(Gegnerart art,Bedrohung bedrohung,BeuteGebiet gebiet,
    float w1,float w2,float w3,float w4,float w5,int level=0){
    ArtTabelle tabelle;int artIndex;
    Suche(art,gebiet,out tabelle,out artIndex);
    return WahlAus(tabelle,NormalisiereBedrohung(bedrohung),artIndex,w1,w2,w3,w4,w5,level);
  }
  // Kurzform fuer den Todespfad: art = m.k (0..8, keine Bosse), bedrohung = 0 normal / 1 Elite,
  // gebiet = g.id (0..2). Unbekannte Werte landen sicher in der Gebietsreserve.
  public static Beutewahl Waehle(int art,int bedrohung,int gebiet,
    float w1,float w2,float w3,float w4,float w5,int level=0){
    bool gOk=gebiet>=0&&gebiet<=2,artOk=art>=0&&art<=8;
    if(!gOk||!artOk)return WahlAus(Ersatz[gOk?gebiet:0],NormalisiereBedrohung(bedrohung),0,w1,w2,w3,w4,w5,level);
    return Waehle((Gegnerart)(gebiet*9+art),NormalisiereBedrohung(bedrohung),(BeuteGebiet)gebiet,
      w1,w2,w3,w4,w5,level);
  }
  static void Suche(Gegnerart art,BeuteGebiet gebiet,out ArtTabelle tabelle,out int artIndex){
    int w=(int)art;bool gOk=GebietGueltig(gebiet);
    if(w>=0&&w<Tabellen.Length){
      int region=w/9;artIndex=w%9;
      if(!gOk||region==(int)gebiet){tabelle=Tabellen[w];return;}
    }
    artIndex=0;tabelle=Ersatz[gOk?(int)gebiet:0];
  }
  static Beutewahl WahlAus(ArtTabelle t,Bedrohung b,int artIndex,
    float w1,float w2,float w3,float w4,float w5,int level){
    int slot,rank;
    if(b==Bedrohung.Elite){
      // Erzwungene Elitebeute aus Magie.Besiegt bleibt erhalten: slot = serie+1, rank = 3.
      slot=artIndex/3+1;if(slot<1||slot>3)slot=1;rank=3;
    }else{
      rank=t.RangZiehen(w1,level);slot=t.SlotZiehen(w2,w3);
    }
    int set=t.SetZiehen(w4,w5);
    return new Beutewahl(slot,rank,set);
  }

  static ArtTabelle[] Erstelle(){
    return new[]{
      // Gebiet 0: Gezeitenkloster. Drei Oekologien: Glut/Asche, Salz/Gezeiten, Nacht/Sichel.
      new ArtTabelle(Gegnerart.Glutlaeufer,BeuteGebiet.Gezeitenkloster,0,"Glutläufer",
        new[]{42,37,17,4},new[]{72,28},new[]{24,26,50},new[]{42,58},new[]{70,30},new[]{48,22,18,12},AllgKloster),
      new ArtTabelle(Gegnerart.Kesselrufer,BeuteGebiet.Gezeitenkloster,1,"Kesselrufer",
        new[]{32,36,25,7},new[]{66,34},new[]{25,50,25},new[]{55,45},new[]{68,32},new[]{42,28,18,12},AllgKloster),
      new ArtTabelle(Gegnerart.Schlackentraeger,BeuteGebiet.Gezeitenkloster,2,"Schlackenträger",
        new[]{27,37,28,8},new[]{78,22},new[]{50,25,25},new[]{64,36},new[]{75,25},new[]{50,20,18,12},AllgKloster),
      new ArtTabelle(Gegnerart.Salzkriecher,BeuteGebiet.Gezeitenkloster,3,"Salzkriecher",
        new[]{43,36,17,4},new[]{71,29},new[]{26,24,50},new[]{44,56},new[]{66,34},new[]{16,44,26,14},AllgKloster),
      new ArtTabelle(Gegnerart.Sirene,BeuteGebiet.Gezeitenkloster,4,"Sirene",
        new[]{30,36,26,8},new[]{65,35},new[]{26,50,24},new[]{58,42},new[]{74,26},new[]{14,48,24,14},AllgKloster),
      new ArtTabelle(Gegnerart.Korallenritter,BeuteGebiet.Gezeitenkloster,5,"Korallenritter",
        new[]{25,37,29,9},new[]{79,21},new[]{50,26,24},new[]{66,34},new[]{72,28},new[]{12,46,28,14},AllgKloster),
      new ArtTabelle(Gegnerart.Nachtfalter,BeuteGebiet.Gezeitenkloster,6,"Nachtfalter",
        new[]{40,37,19,4},new[]{69,31},new[]{24,26,50},new[]{46,54},new[]{62,38},new[]{12,22,42,24},AllgKloster),
      new ArtTabelle(Gegnerart.Kantor,BeuteGebiet.Gezeitenkloster,7,"Kantor",
        new[]{31,36,25,8},new[]{67,33},new[]{25,48,27},new[]{54,46},new[]{76,24},new[]{10,24,40,26},AllgKloster),
      new ArtTabelle(Gegnerart.Sternwaechter,BeuteGebiet.Gezeitenkloster,8,"Sternwächter",
        new[]{26,36,29,9},new[]{77,23},new[]{46,28,26},new[]{62,38},new[]{74,26},new[]{10,22,36,32},AllgKloster),
      // Gebiet 1: Meer. Muenze/Hafen, Sturm/Gischt, Splitter/Glas.
      new ArtTabelle(Gegnerart.Muenzkrabbe,BeuteGebiet.Meer,0,"Münzkrabbe",
        new[]{43,36,17,4},new[]{70,30},new[]{46,26,28},new[]{56,44},new[]{64,36},new[]{26,36,22,16},AllgMeer),
      new ArtTabelle(Gegnerart.Laternenfisch,BeuteGebiet.Meer,1,"Laternenfisch",
        new[]{39,37,20,4},new[]{64,36},new[]{24,50,26},new[]{60,40},new[]{58,42},new[]{24,34,26,16},AllgMeer),
      new ArtTabelle(Gegnerart.Riffbrecher,BeuteGebiet.Meer,2,"Riffbrecher",
        new[]{26,37,29,8},new[]{78,22},new[]{50,24,26},new[]{68,32},new[]{70,30},new[]{16,36,30,18},AllgMeer),
      new ArtTabelle(Gegnerart.Sturmrochen,BeuteGebiet.Meer,3,"Sturmrochen",
        new[]{33,37,23,7},new[]{68,32},new[]{26,26,48},new[]{44,56},new[]{57,43},new[]{14,32,40,14},AllgMeer),
      new ArtTabelle(Gegnerart.Schirmqualle,BeuteGebiet.Meer,4,"Schirmqualle",
        new[]{37,36,22,5},new[]{64,36},new[]{24,50,26},new[]{56,44},new[]{61,39},new[]{12,34,40,14},AllgMeer),
      new ArtTabelle(Gegnerart.Kaemmerschnecke,BeuteGebiet.Meer,5,"Kämmerschnecke",
        new[]{28,37,27,8},new[]{76,24},new[]{48,28,24},new[]{64,36},new[]{71,29},new[]{12,36,38,14},AllgMeer),
      new ArtTabelle(Gegnerart.Splitterfink,BeuteGebiet.Meer,6,"Splitterfink",
        new[]{41,37,18,4},new[]{69,31},new[]{24,26,50},new[]{46,54},new[]{59,41},new[]{10,18,40,32},AllgMeer),
      new ArtTabelle(Gegnerart.Glasauge,BeuteGebiet.Meer,7,"Glasauge",
        new[]{30,36,26,8},new[]{63,37},new[]{24,48,28},new[]{58,42},new[]{60,40},new[]{8,18,42,32},AllgMeer),
      new ArtTabelle(Gegnerart.Kielwaechter,BeuteGebiet.Meer,8,"Kielwächter",
        new[]{27,37,28,8},new[]{78,22},new[]{48,26,26},new[]{66,34},new[]{69,31},new[]{8,16,38,38},AllgMeer),
      // Gebiet 2: Bruch. Lokale Werkstattradition: Set 0, 2, 3 gemaess Fahrt.JagdSet(serie).
      new ArtTabelle(Gegnerart.Funkenmolch,BeuteGebiet.Bruch,0,"Funkenmolch",
        new[]{42,37,17,4},new[]{70,30},new[]{25,27,48},new[]{44,56},new[]{72,28},new[]{50,8,22,20},AllgBruch),
      new ArtTabelle(Gegnerart.Glutspeier,BeuteGebiet.Bruch,1,"Glutspeier",
        new[]{32,36,25,7},new[]{66,34},new[]{25,50,25},new[]{56,44},new[]{74,26},new[]{46,8,24,22},AllgBruch),
      new ArtTabelle(Gegnerart.Kammwache,BeuteGebiet.Bruch,2,"Kammwache",
        new[]{27,37,28,8},new[]{79,21},new[]{50,25,25},new[]{66,34},new[]{77,23},new[]{48,8,24,20},AllgBruch),
      new ArtTabelle(Gegnerart.Nebelgleiter,BeuteGebiet.Bruch,3,"Nebelgleiter",
        new[]{41,37,18,4},new[]{67,33},new[]{24,24,52},new[]{42,58},new[]{63,37},new[]{14,8,56,22},AllgBruch),
      new ArtTabelle(Gegnerart.Regenfalk,BeuteGebiet.Bruch,4,"Regenfalk",
        new[]{34,36,23,7},new[]{66,34},new[]{26,48,26},new[]{56,44},new[]{61,39},new[]{12,8,58,22},AllgBruch),
      new ArtTabelle(Gegnerart.Wogenreiher,BeuteGebiet.Bruch,5,"Wogenreiher",
        new[]{28,37,27,8},new[]{77,23},new[]{48,26,26},new[]{64,36},new[]{69,31},new[]{10,8,60,22},AllgBruch),
      new ArtTabelle(Gegnerart.Sichelbock,BeuteGebiet.Bruch,6,"Sichelbock",
        new[]{38,37,20,5},new[]{68,32},new[]{24,26,50},new[]{44,56},new[]{68,32},new[]{8,6,22,64},AllgBruch),
      new ArtTabelle(Gegnerart.Glanzhorn,BeuteGebiet.Bruch,7,"Glanzhorn",
        new[]{31,36,26,7},new[]{64,36},new[]{24,50,26},new[]{56,44},new[]{73,27},new[]{8,6,20,66},AllgBruch),
      new ArtTabelle(Gegnerart.Gratwaechter,BeuteGebiet.Bruch,8,"Gratwächter",
        new[]{25,36,30,9},new[]{80,20},new[]{50,24,26},new[]{66,34},new[]{78,22},new[]{8,5,19,68},AllgBruch)
    };
  }

  static ArtTabelle[] ErsatzErstelle(){
    return new[]{
      new ArtTabelle(Gegnerart.Unbekannt,BeuteGebiet.Gezeitenkloster,0,"Unbekannt",
        new[]{36,37,22,5},new[]{70,30},new[]{34,33,33},new[]{50,50},new[]{65,35},new[]{28,26,24,22},AllgKloster),
      new ArtTabelle(Gegnerart.Unbekannt,BeuteGebiet.Meer,0,"Unbekannt",
        new[]{36,37,22,5},new[]{70,30},new[]{34,33,33},new[]{50,50},new[]{60,40},new[]{24,27,27,22},AllgMeer),
      new ArtTabelle(Gegnerart.Unbekannt,BeuteGebiet.Bruch,0,"Unbekannt",
        new[]{36,37,22,5},new[]{70,30},new[]{34,33,33},new[]{50,50},new[]{65,35},new[]{27,18,28,27},AllgBruch)
    };
  }

  static void Muss(bool ok,string meldung){if(!ok)throw new BeuteRegelFehler(meldung);}
  static bool Gleich(Beutewahl a,Beutewahl b){return a.slot==b.slot&&a.rank==b.rank&&a.set==b.set;}
  static void PruefeWahl(Beutewahl w,string wo){
    Muss(w.slot>=0&&w.slot<=4,wo+": slot "+w.slot+" ausserhalb 0..4");
    Muss(w.rank>=1&&w.rank<=4,wo+": rank "+w.rank+" ausserhalb 1..4");
    Muss(w.set>=0&&w.set<=3,wo+": set "+w.set+" ausserhalb 0..3");
  }
  static void PruefeReihe(Gewichtsreihe r,int laenge,string was,int nr){
    Muss(r!=null&&r.Anzahl==laenge,"Tabelle "+nr+" "+was+": Laenge");
    double s=0;
    for(int i=0;i<laenge;i++){
      Muss(r.Gewicht(i)>0,"Tabelle "+nr+" "+was+": Gewicht "+i+" nicht positiv");
      double anteil=r.Wahrscheinlichkeit(i);
      Muss(anteil>0&&anteil<1,"Tabelle "+nr+" "+was+": Wahrscheinlichkeit "+i);
      Muss(Math.Abs(anteil*r.Summe-r.Gewicht(i))<1e-9,"Tabelle "+nr+" "+was+": Normierung "+i);
      s+=anteil;
    }
    Muss(Math.Abs(s-1.0)<1e-12,"Tabelle "+nr+" "+was+": Summe "+s);
    double[] p=r.Wahrscheinlichkeiten();
    Muss(p!=null&&p.Length==laenge,"Tabelle "+nr+" "+was+": Kopie");
    double s2=0;for(int i=0;i<laenge;i++){Muss(Math.Abs(p[i]-r.Wahrscheinlichkeit(i))<1e-12,"Tabelle "+nr+" "+was+": Kopiewert "+i);s2+=p[i];}
    Muss(Math.Abs(s2-1.0)<1e-12,"Tabelle "+nr+" "+was+": Kopiesumme");
  }
  static void PruefeTabelle(ArtTabelle t,int nr){
    PruefeReihe(t.Rang,4,"Rang",nr);PruefeReihe(t.SlotGruppe,2,"SlotGruppe",nr);
    PruefeReihe(t.KernSlots,3,"KernSlots",nr);PruefeReihe(t.RandSlots,2,"RandSlots",nr);
    PruefeReihe(t.Tradition,2,"Tradition",nr);PruefeReihe(t.LokaleSets,4,"LokaleSets",nr);
    PruefeReihe(t.AllgemeineSets,4,"AllgemeineSets",nr);
    int[] stufen={-3,0,1,2,3,5,6,20,99};
    for(int s=0;s<stufen.Length;s++){
      int lv=LevelWert(stufen[s]);double summe=0;
      for(int rank=1;rank<=4;rank++){
        double p=t.RangWahrscheinlichkeit(rank,stufen[s]);
        if(lv<RangMindestLevel[rank-1])Muss(p==0,"Tabelle "+nr+": Rang "+rank+" trotz Mindeststufe");
        else Muss(p>0,"Tabelle "+nr+": Rang "+rank+" fehlt auf Stufe "+lv);
        summe+=p;
      }
      Muss(Math.Abs(summe-1.0)<1e-12,"Tabelle "+nr+": Rangsumme Stufe "+lv);
      if(stufen[s]<=0)for(int rank=1;rank<=4;rank++)
        Muss(Math.Abs(t.RangWahrscheinlichkeit(rank,stufen[s])-t.Rang.Wahrscheinlichkeit(rank-1))<1e-12,"Tabelle "+nr+": Rang ohne Stufe");
    }
    float[] stich={float.NaN,float.NegativeInfinity,-1f,0f,1e-20f,.25f,.5f,.75f,.999f,1f,2f,float.PositiveInfinity};
    for(int i=0;i<stich.Length;i++){
      float a=stich[i],b=stich[(i*5+1)%stich.Length],c=stich[(i*7+2)%stich.Length],d=stich[(i*3+4)%stich.Length],e=stich[(i*11+5)%stich.Length];
      for(int m=0;m<2;m++){
        Bedrohung br=m==0?Bedrohung.Gewoehnlich:Bedrohung.Elite;
        for(int lv=0;lv<2;lv++){
          int level=lv==0?0:1;
          Beutewahl x=Waehle(t.Art,br,t.Gebiet,a,b,c,d,e,level);
          Beutewahl y=Waehle(t.Art,br,t.Gebiet,a,b,c,d,e,level);
          PruefeWahl(x,"Tabelle "+nr);
          Muss(Gleich(x,y),"Tabelle "+nr+": nicht deterministisch");
          if(br==Bedrohung.Elite){
            Muss(x.slot==t.ArtIndex/3+1&&x.rank==3,"Tabelle "+nr+": Elitezwang veraendert "+x);
          }
        }
      }
    }
    // Deterministische Stichproben gegen die normierten Gewichte (Mittelpunktwerte).
    int n=400;double[] ist=new double[4];
    for(int i=0;i<n;i++){
      float w=(i+.5f)/n;
      Beutewahl x=Waehle(t.Art,Bedrohung.Gewoehnlich,t.Gebiet,w,0f,0f,0f,0f,0);
      PruefeWahl(x,"Rangprobe "+nr);ist[x.rank-1]+=1.0/n;
    }
    Vergleiche(ist,t.Rang,"Rang",nr,n);
    ist=new double[2];
    for(int i=0;i<n;i++){
      float w=(i+.5f)/n;
      Beutewahl x=Waehle(t.Art,Bedrohung.Gewoehnlich,t.Gebiet,.5f,w,.5f,.5f,.5f,0);
      ist[x.slot<3?0:1]+=1.0/n;
    }
    Vergleiche(ist,t.SlotGruppe,"SlotGruppe",nr,n);
    ist=new double[3];
    for(int i=0;i<n;i++){
      float w=(i+.5f)/n;
      Beutewahl x=Waehle(t.Art,Bedrohung.Gewoehnlich,t.Gebiet,.5f,0f,w,.5f,.5f,0);
      Muss(x.slot<=2,"KernSlot "+nr);ist[x.slot]+=1.0/n;
    }
    Vergleiche(ist,t.KernSlots,"KernSlots",nr,n);
    ist=new double[2];
    for(int i=0;i<n;i++){
      float w=(i+.5f)/n;
      Beutewahl x=Waehle(t.Art,Bedrohung.Gewoehnlich,t.Gebiet,.5f,1f,w,.5f,.5f,0);
      Muss(x.slot>=3,"RandSlot "+nr);ist[x.slot-3]+=1.0/n;
    }
    Vergleiche(ist,t.RandSlots,"RandSlots",nr,n);
    ist=new double[2];
    for(int i=0;i<n;i++){
      float w=(i+.5f)/n;
      ist[t.Tradition.Ziehe(w)]+=1.0/n;
    }
    Vergleiche(ist,t.Tradition,"Tradition",nr,n);
    ist=new double[4];
    for(int i=0;i<n;i++){
      float w=(i+.5f)/n;
      Beutewahl x=Waehle(t.Art,Bedrohung.Gewoehnlich,t.Gebiet,.5f,.5f,.5f,0f,w,0);
      PruefeWahl(x,"LokalSet "+nr);ist[x.set]+=1.0/n;
    }
    Vergleiche(ist,t.LokaleSets,"LokaleSets",nr,n);
    ist=new double[4];
    for(int i=0;i<n;i++){
      float w=(i+.5f)/n;
      Beutewahl x=Waehle(t.Art,Bedrohung.Gewoehnlich,t.Gebiet,.5f,.5f,.5f,1f,w,0);
      PruefeWahl(x,"AllgemeinSet "+nr);ist[x.set]+=1.0/n;
    }
    Vergleiche(ist,t.AllgemeineSets,"AllgemeineSets",nr,n);
  }
  static void Vergleiche(double[] ist,Gewichtsreihe soll,string was,int nr,int n){
    Muss(ist!=null&&soll!=null&&ist.Length==soll.Anzahl,"Vergleich "+was+" "+nr);
    double summe=0;
    for(int i=0;i<ist.Length;i++){
      summe+=ist[i];
      Muss(Math.Abs(ist[i]-soll.Wahrscheinlichkeit(i))<=2.0/n+1e-9,"Gewicht "+was+" Tabelle "+nr+" Wert "+i+": ist "+ist[i]+", soll "+soll.Wahrscheinlichkeit(i));
    }
    Muss(Math.Abs(summe-1.0)<=2.0/n,"Stichprobensumme "+was+" Tabelle "+nr);
  }
  static void PruefeUnbekannt(){
    float[] r={float.NaN,float.NegativeInfinity,-1f,-0f,0f,1e-20f,.25f,.5f,.75f,.999f,1f,2f,float.PositiveInfinity};
    for(int i=0;i<r.Length;i++){
      float a=r[i],b=r[(i+1)%r.Length],c=r[(i+2)%r.Length],d=r[(i+3)%r.Length],e=r[(i+4)%r.Length];
      Beutewahl x=Waehle((Gegnerart)999,Bedrohung.Gewoehnlich,BeuteGebiet.Meer,a,b,c,d,e,-5);
      Beutewahl y=Waehle((Gegnerart)999,Bedrohung.Gewoehnlich,BeuteGebiet.Meer,a,b,c,d,e,-5);
      PruefeWahl(x,"Unbekannte Art");Muss(Gleich(x,y),"Unbekannte Art nicht deterministisch");
      Beutewahl z=Waehle(-9,99,99,a,b,c,d,e,99);PruefeWahl(z,"Unbekannte Zahlen");
      Muss(Gleich(z,Waehle(-9,99,99,a,b,c,d,e,99)),"Unbekannte Zahlen nicht deterministisch");
      Beutewahl q=Waehle(9,0,2,a,b,c,d,e,0);PruefeWahl(q,"Bossindex sicher");
      Beutewahl m=Waehle(Gegnerart.Glutlaeufer,Bedrohung.Elite,BeuteGebiet.Meer,a,b,c,d,e,1);
      PruefeWahl(m,"Gebietswechsel");Muss(m.rank==3,"Gebietswechsel Elite");
    }
  }

  // Oeffentlicher Regelabschluss: wirft BeuteRegelFehler mit Befund oder liefert
  // die knappe Erfolgsmeldung. Keine Datei-, Netz- oder Unity-Abhaengigkeit.
  public static string Pruefen(){
    string[] namen={
      "Glutläufer","Kesselrufer","Schlackenträger","Salzkriecher","Sirene","Korallenritter","Nachtfalter","Kantor","Sternwächter",
      "Münzkrabbe","Laternenfisch","Riffbrecher","Sturmrochen","Schirmqualle","Kämmerschnecke","Splitterfink","Glasauge","Kielwächter",
      "Funkenmolch","Glutspeier","Kammwache","Nebelgleiter","Regenfalk","Wogenreiher","Sichelbock","Glanzhorn","Gratwächter"};
    Muss(RangMindestLevel!=null&&RangMindestLevel.Length==4&&RangMindestLevel[0]==1&&RangMindestLevel[1]==1&&RangMindestLevel[2]==3&&RangMindestLevel[3]==6,"Mindeststufen");
    Muss(Tabellen.Length==27&&Ersatz.Length==3,"Tabellenanzahl");
    for(int i=0;i<Tabellen.Length;i++){
      ArtTabelle t=Tabellen[i];
      Muss(t!=null,"Tabelle "+i+" fehlt");
      Muss((int)t.Art==i&&t.ArtIndex==i%9&&(int)t.Gebiet==i/9&&t.Name==namen[i],"Zuordnung Tabelle "+i);
      PruefeTabelle(t,i);
    }
    for(int i=0;i<Ersatz.Length;i++){
      ArtTabelle t=Ersatz[i];
      Muss(t!=null&&t.Art==Gegnerart.Unbekannt&&t.ArtIndex==0&&(int)t.Gebiet==i&&t.Name=="Unbekannt","Ersatz Tabelle "+i);
      PruefeTabelle(t,-1-i);
    }
    PruefeUnbekannt();
    return "Beutearten OK · 27 Arten · 3 Gebiete · Gewichte normalisiert · Elitezwang erhalten";
  }
}
}
