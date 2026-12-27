using System;
using System.Collections.Generic;
using System.Text;
namespace Aschflut {
 public partial class Ablauf {
 // D47 Ratsbuch: passive Datenhilfe für das Mehrspieler-Siedlungsmenü.
 // Vergleicht je Ort die zuletzt bestätigte Momentaufnahme mit der nächsten echten Meldung.
 // Der echte Ortstyp Ablauf.NetzSiedlung ist privat; deshalb liegt auch Ratsbuch in Ablauf
 // und nutzt dieselbe Sichtbarkeit. Keine Simulation, keine Server- oder UI-Änderung, nur RAM.
  private sealed class Ratsbuch {
   public const int MaxEintraege=10,MaxOrte=24;
   const int MaxText=24;

   sealed class Ortsstand {
    public int Ort;
    public long Zugriff;
    public readonly List<string> Eintraege=new List<string>();
    public bool HatName;public string Name="";
    public bool HatRang;public string RangCode="",RangAnzeige="";public int RangWert=-1;
    public bool HatFortschritt;public int Fortschritt;
    public bool HatBewohner;public int Bewohner;
    public bool HatBetten;public int Betten;
    public bool HatKorn;public int Korn;
    public bool HatBauten;public Dictionary<string,int> Bauten=new Dictionary<string,int>();
    public bool HatPlaetze;public Dictionary<int,string> Plaetze=new Dictionary<int,string>();
    public bool HatWohnen;public int WohnSuchende,FreieBetten;
   }

   readonly Dictionary<int,Ortsstand> orte=new Dictionary<int,Ortsstand>();
   long uhr;

   static int RangWert(string code){
    if(string.IsNullOrEmpty(code))return -1;
    switch(code.Trim()){
     case "siedlung":return 0;
     case "dorf":return 1;
     case "markt":return 2;
     case "stadt":return 3;
     default:return -1;
    }
   }
   static string RangName(string code){
    switch(RangWert(code)){
     case 0:return "Siedlung";
     case 1:return "Dorf";
     case 2:return "Markt";
     case 3:return "Stadt";
     default:return "";
    }
   }
   static string BauName(string code){
    switch(code){
     case "haus":return "Wohnhaus";
     case "brunnen":return "Brunnen";
     case "markt":return "Markt";
     case "werkstatt":return "Werkstatt";
     case "hof":return "Hof";
     default:return "";
    }
   }
   static bool Koordinate(float a){
    return !float.IsNaN(a)&&!float.IsInfinity(a)&&a>=-10000f&&a<=10000f;
   }
   static string Saeubere(string text,int max){
    if(string.IsNullOrEmpty(text))return "";
    var b=new StringBuilder();
    for(int i=0;i<text.Length;i++){
     char c=text[i];
     if(char.IsControl(c)||c=='<'||c=='>'||c==':'||c==';'){
      if(b.Length>0&&b[b.Length-1]!=' ')b.Append(' ');
      continue;
     }
     if(char.IsWhiteSpace(c)){
      if(b.Length>0&&b[b.Length-1]!=' ')b.Append(' ');
      continue;
     }
     b.Append(c);
    }
    string s=b.ToString().Trim();
    if(max>0&&s.Length>max)s=s.Substring(0,max-1)+"…";
    return s;
   }
   // Zähler ohne eigenen Melde-Haken gelten nur als gemeldet, wenn die Aufnahme echte Sachdaten enthält.
   static bool ZahlenGemeldet(NetzSiedlung o){
    if(o==null)return false;
    if(o.bewohner!=0||o.betten!=0||o.korn!=0||o.holz!=0||o.stein!=0||o.gold!=0||o.prozent!=0)return true;
    return false;
   }
   static bool IstWohnungsbau(string name){
    return name.IndexOf("wohn",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("haus",StringComparison.OrdinalIgnoreCase)>=0;
   }
   static string BauAnzeige(string roh){
    string n=Saeubere(roh,MaxText);
    if(n.Length==0)return "";
    string label=BauName(n);
    return label.Length>0?label:n;
   }
   static void LeseBauten(NetzSiedlung o,Dictionary<string,int> zaehler){
    if(o.bauten==null)return;
    for(int i=0;i<o.bauten.Length;i++){
     string n=BauAnzeige(o.bauten[i]);
     if(n.Length==0)continue;
     int anzahl;zaehler.TryGetValue(n,out anzahl);zaehler[n]=anzahl+1;
    }
   }
   static int AnzahlBauten(Dictionary<string,int> zaehler){
    int summe=0;if(zaehler!=null)foreach(var kv in zaehler)summe+=kv.Value;return summe;
   }
   static void LesePlaetze(NetzSiedlung o,List<int> ids,Dictionary<int,string> karte){
    if(o.plaetze==null)return;
    for(int i=0;i<o.plaetze.Length;i++){
     NetzPlatz p=o.plaetze[i];
     if(p==null||p.id<0)continue;
     string code=p.bau==null?"":p.bau.Trim();
     if(code.Length==0)continue;
     string label=BauAnzeige(code);
     if(label.Length==0||karte.ContainsKey(p.id))continue;
     karte.Add(p.id,label);ids.Add(p.id);
    }
   }
   static string Praefix(Ortsstand s){
    if(s.HatName&&s.Name.Length>0)return s.Name;
    return "Ort "+s.Ort;
   }

   static void Erststand(Ortsstand s,NetzSiedlung o){
    string name=Saeubere(o.name,MaxText);
    if(name.Length>0){s.HatName=true;s.Name=name;}
    int rw=RangWert(o.rang);
    string rang=rw>=0?RangName(o.rang):Saeubere(o.grad,MaxText);
    if(rang.Length>0){s.HatRang=true;s.RangAnzeige=rang;s.RangWert=rw;s.RangCode=rw>=0?o.rang.Trim():"";}
    if(o.rangFortschrittGemeldet&&rw>=0){s.HatFortschritt=true;s.Fortschritt=Math.Max(0,Math.Min(100,o.rangFortschritt));}
    if(o.bauten!=null){
     var zaehler=new Dictionary<string,int>();LeseBauten(o,zaehler);
     s.HatBauten=true;s.Bauten=zaehler;
    }
    if(o.plaetze!=null){
     var ids=new List<int>();var karte=new Dictionary<int,string>();LesePlaetze(o,ids,karte);
     s.HatPlaetze=true;s.Plaetze=karte;
    }
    if(ZahlenGemeldet(o)){
     if(o.bewohner>=0){s.HatBewohner=true;s.Bewohner=o.bewohner;}
     if(o.betten>=0){s.HatBetten=true;s.Betten=o.betten;}
     if(o.korn>=0){s.HatKorn=true;s.Korn=o.korn;}
    }
    if(o.wohnDatenGemeldet){s.HatWohnen=true;s.WohnSuchende=Math.Max(0,o.wohnSuchende);s.FreieBetten=Math.Max(0,o.freieBetten);}
   }

   static string Uebersicht(Ortsstand s){
    var teile=new List<string>();
    teile.Add("Übersicht");
    if(s.HatRang)teile.Add("Rang "+s.RangAnzeige);
    if(s.HatFortschritt)teile.Add("Fortschritt "+s.Fortschritt+" %");
    if(s.HatBewohner&&s.HatBetten)teile.Add("Einwohner "+s.Bewohner+" / "+s.Betten+" Betten");
    else if(s.HatBewohner)teile.Add("Einwohner "+s.Bewohner);
    else if(s.HatBetten)teile.Add("Betten "+s.Betten);
    if(s.HatWohnen){
     teile.Add("Wohnungssuchende "+s.WohnSuchende);
     teile.Add("freie Betten "+s.FreieBetten);
    }
    if(s.HatKorn)teile.Add(s.Korn<=0?"Korn leer":"Korn "+s.Korn);
    if(s.HatBauten)teile.Add("Gebäude "+AnzahlBauten(s.Bauten));
    else if(s.HatPlaetze)teile.Add("Gebäude "+s.Plaetze.Count);
    return Praefix(s)+" · "+string.Join(" · ",teile.ToArray());
   }

   static void Anhaengen(Ortsstand s,string text){
    if(s.Eintraege.Count>=MaxEintraege){
     // Die Übersicht bleibt Ersteintrag; danach rollen die jüngsten Entwicklungen nach.
     if(s.Eintraege.Count>1)s.Eintraege.RemoveAt(1);else s.Eintraege.RemoveAt(0);
    }
    s.Eintraege.Add(text);
   }

   void EntferneAeltesten(){
    bool gefunden=false;int aeltester=0;long zeit=long.MaxValue;
    foreach(var kv in orte){
     if(kv.Value==null)continue;
     if(!gefunden||kv.Value.Zugriff<zeit){gefunden=true;zeit=kv.Value.Zugriff;aeltester=kv.Key;}
    }
    if(gefunden)orte.Remove(aeltester);
   }

   // Nimmt genau eine bestätigte Momentaufnahme eines Ortes entgegen.
   public void Beobachten(NetzSiedlung o){
    if(o==null||o.ort<=0||!Koordinate(o.x)||!Koordinate(o.z))return;
    uhr++;
    Ortsstand s;
    if(!orte.TryGetValue(o.ort,out s)){
     if(orte.Count>=MaxOrte)EntferneAeltesten();
     s=new Ortsstand();s.Ort=o.ort;s.Zugriff=uhr;orte.Add(s.Ort,s);
     Erststand(s,o);
     s.Eintraege.Add(Uebersicht(s));
     return;
    }
    s.Zugriff=uhr;
    var teile=new List<string>();
    bool zahlen=ZahlenGemeldet(o);

    // Name
    string name=Saeubere(o.name,MaxText);
    if(name.Length>0){
     if(s.HatName){
      if(!string.Equals(s.Name,name,StringComparison.Ordinal)){teile.Add("Name nun "+name);s.Name=name;}
     }else{s.HatName=true;s.Name=name;}
    }

    // Rang und Rangfortschritt. Fehlende Rangdaten lassen den letzten echten Stand unberührt.
    int rw=RangWert(o.rang);
    string rang=rw>=0?RangName(o.rang):Saeubere(o.grad,MaxText);
    if(rang.Length>0){
     if(s.HatRang){
      if(!string.Equals(s.RangAnzeige,rang,StringComparison.Ordinal)){
       if(s.RangWert>=0&&rw>=0){
        if(rw>s.RangWert)teile.Add("Aufstieg von "+s.RangAnzeige+" auf "+rang);
        else if(rw<s.RangWert)teile.Add("Abstieg von "+s.RangAnzeige+" auf "+rang);
        else teile.Add("Rang nun "+rang);
       }else teile.Add("Rang nun "+rang);
       s.RangAnzeige=rang;s.RangWert=rw;s.RangCode=rw>=0?o.rang.Trim():"";
      }else if(s.RangWert<0&&rw>=0){s.RangWert=rw;s.RangCode=o.rang.Trim();}
     }else{s.HatRang=true;s.RangAnzeige=rang;s.RangWert=rw;s.RangCode=rw>=0?o.rang.Trim():"";}
    }
    if(o.rangFortschrittGemeldet&&rw>=0){s.HatFortschritt=true;s.Fortschritt=Math.Max(0,Math.Min(100,o.rangFortschritt));}

    // Gebäude und Bauplätze. Listen sind Mengen mit Anzahlen; Umordnung allein ist kein Ereignis.
    var neueBauten=new List<string>();
    if(o.bauten!=null){
     var zaehler=new Dictionary<string,int>();LeseBauten(o,zaehler);
     if(s.HatBauten){
      foreach(var kv in zaehler){
       int alt;s.Bauten.TryGetValue(kv.Key,out alt);
       for(int k=alt;k<kv.Value;k++)neueBauten.Add(kv.Key);
      }
     }
     s.HatBauten=true;s.Bauten=zaehler;
    }
    var neueStarts=new List<string>();
    var auftragsWechsel=new List<string>();
    if(o.plaetze!=null){
     var ids=new List<int>();var karte=new Dictionary<int,string>();LesePlaetze(o,ids,karte);
     if(s.HatPlaetze){
      for(int i=0;i<ids.Count;i++){
       string label=karte[ids[i]],alt;
       if(!s.Plaetze.TryGetValue(ids[i],out alt))neueStarts.Add(label);
       else if(!string.Equals(alt,label,StringComparison.Ordinal))auftragsWechsel.Add(label);
      }
     }
     s.HatPlaetze=true;s.Plaetze=karte;
    }

    // Einwohner, Betten und Korn. Vorratszählungen ohne Engpass werden nicht protokolliert.
    string bevTeil="";
    if(zahlen){
     if(o.bewohner>=0){
      if(s.HatBewohner){
       if(o.bewohner!=s.Bewohner){bevTeil="Einwohner von "+s.Bewohner+" auf "+o.bewohner;s.Bewohner=o.bewohner;}
      }else{s.HatBewohner=true;s.Bewohner=o.bewohner;}
     }
    }
    bool bettenGeaendert=false,bettenHoeher=false;int altBetten=0,neuBetten=0;
    if(zahlen&&o.betten>=0){
     if(s.HatBetten){
      if(o.betten!=s.Betten){altBetten=s.Betten;neuBetten=o.betten;bettenGeaendert=true;bettenHoeher=neuBetten>altBetten;s.Betten=neuBetten;}
     }else{s.HatBetten=true;s.Betten=o.betten;}
    }
    string kornTeil="";
    if(zahlen&&o.korn>=0){
     if(s.HatKorn){
      if(s.Korn>0&&o.korn==0)kornTeil="Nahrungsengpass · Korn leer";
      else if(s.Korn==0&&o.korn>0)kornTeil="Versorgungslage · Korn wieder vorhanden";
      s.Korn=o.korn;
     }else{s.HatKorn=true;s.Korn=o.korn;}
    }

    // Wohnungsnachfrage nur mit echtem Melde-Flag. Freie Betten allein belegen keine neue Wohnung.
    string sucheTeil="",freieTeil="";
    if(o.wohnDatenGemeldet){
     int ns=Math.Max(0,o.wohnSuchende),nf=Math.Max(0,o.freieBetten);
     if(s.HatWohnen){
      if(ns!=s.WohnSuchende){sucheTeil="Wohnungssuchende von "+s.WohnSuchende+" auf "+ns;s.WohnSuchende=ns;}
      if(nf!=s.FreieBetten){freieTeil="Freie Betten von "+s.FreieBetten+" auf "+nf;s.FreieBetten=nf;}
     }else{s.HatWohnen=true;s.WohnSuchende=ns;s.FreieBetten=nf;}
    }

    // Zusammengehörige Beobachtungen derselben Aufnahme bilden einen gemeinsamen Eintrag.
    // Eine neue Wohnung gilt erst als fertig oder durch mehr Betten belegt, nicht schon als Baustart.
    bool neueWohnung=false;
    var wohnungBauten=new List<string>();
    for(int i=0;i<neueBauten.Count;i++)if(IstWohnungsbau(neueBauten[i]))wohnungBauten.Add(neueBauten[i]);
    if(wohnungBauten.Count>0){teile.Add("Neue Wohnung im "+string.Join(", ",wohnungBauten.ToArray()));neueWohnung=true;}
    if(bettenGeaendert){
     if(bettenHoeher&&!neueWohnung){teile.Add("Neue Wohnung · Betten von "+altBetten+" auf "+neuBetten);neueWohnung=true;}
     else teile.Add("Betten von "+altBetten+" auf "+neuBetten);
    }
    if(freieTeil.Length>0)teile.Add(freieTeil);
    if(bevTeil.Length>0)teile.Add(bevTeil);
    if(sucheTeil.Length>0)teile.Add(sucheTeil);
    if(neueStarts.Count>0)teile.Add("Baustart "+string.Join(", ",neueStarts.ToArray()));
    if(auftragsWechsel.Count>0)teile.Add("Bauauftrag nun "+string.Join(", ",auftragsWechsel.ToArray()));
    if(neueBauten.Count>0)teile.Add("Bau abgeschlossen "+string.Join(", ",neueBauten.ToArray()));
    if(kornTeil.Length>0)teile.Add(kornTeil);
    if(teile.Count==0)return;
    Anhaengen(s,Praefix(s)+" · "+string.Join(" · ",teile.ToArray()));
   }

   // Liefert eine Kopie der Einträge, älteste zuerst. Unbekannte oder ungültige IDs liefern ein leeres Feld.
   public string[] Verlauf(int ortId){
    if(ortId<=0)return new string[0];
    Ortsstand s;
    if(!orte.TryGetValue(ortId,out s)||s==null)return new string[0];
    return s.Eintraege.ToArray();
   }

   public void Leeren(){orte.Clear();uhr=0;}

   // ---- Statische Gegenprobe ----
   sealed class Lauf {
    public int Anzahl;
    public void Soll(bool ok,string text){
     Anzahl++;
     if(!ok)throw new InvalidOperationException("Ratsbuch.Pruefen "+text);
    }
   }
   static NetzSiedlung Muster(int ort,string name,string rang,int bewohner,int betten,int korn){
    return new NetzSiedlung{
     typ="siedlung",name=name,ort=ort,x=10f,z=20f,rang=rang,bewohner=bewohner,betten=betten,korn=korn,
     holz=5,stein=5,gold=5,arbeit="Bau",prozent=25,bauten=new string[0],plaetze=new NetzPlatz[0],
     rangFortschrittGemeldet=true,rangFortschritt=10,wohnDatenGemeldet=true,wohnSuchende=0,freieBetten=0
    };
   }
   static bool EnthaeltText(string[] a,string s){
    if(a==null)return false;
    for(int i=0;i<a.Length;i++)if(a[i]!=null&&a[i].IndexOf(s,StringComparison.Ordinal)>=0)return true;
    return false;
   }
   static bool AlleEnthalten(string[] a,string s){
    if(a==null||a.Length==0)return false;
    for(int i=0;i<a.Length;i++)if(a[i]==null||a[i].IndexOf(s,StringComparison.Ordinal)<0)return false;
    return true;
   }
   static bool TexteOk(string[] a){
    if(a==null)return false;
    for(int i=0;i<a.Length;i++){
     string s=a[i];
     if(string.IsNullOrEmpty(s))return false;
     if(s.IndexOf(':')>=0||s.IndexOf(';')>=0||s.IndexOf('<')>=0||s.IndexOf('>')>=0)return false;
    }
    return true;
   }

   // Öffentliche statische Gegenprobe. Wirft InvalidOperationException mit treffendem Text bei Regelbruch.
   public static string Pruefen(){
    var b=new Lauf();
    var r=new Ratsbuch();
    b.Soll(MaxEintraege==10&&MaxOrte==24,"Grenzen 10 Einträge und 24 Orte");
    b.Soll(r.Verlauf(0).Length==0&&r.Verlauf(-3).Length==0&&r.Verlauf(1).Length==0,"leerer Verlauf vor Erstkontakt");

    // Ungültige Werte
    r.Beobachten(null);
    r.Beobachten(new NetzSiedlung{ort=0,name="Ungültig",rang="dorf"});
    r.Beobachten(new NetzSiedlung{ort=-4,name="Ungültig",rang="dorf"});
    r.Beobachten(new NetzSiedlung{ort=77,name="Ungültig",rang="dorf",x=float.NaN,z=0});
    r.Beobachten(new NetzSiedlung{ort=78,name="Ungültig",rang="dorf",x=0,z=float.PositiveInfinity});
    b.Soll(r.Verlauf(77).Length==0&&r.Verlauf(78).Length==0&&r.Verlauf(1).Length==0&&r.Verlauf(-4).Length==0,"ungültige Werte und Koordinaten ignoriert");

    // Erstkontakt, Übersicht, identische Daten und schwankende Vorräte
    r.Beobachten(Muster(1,"Auen","siedlung",4,6,5));
    var v=r.Verlauf(1);
    b.Soll(v.Length==1,"Erstkontakt genau eine Übersicht");
    b.Soll(EnthaeltText(v,"Übersicht")&&EnthaeltText(v,"Auen")&&EnthaeltText(v,"Rang Siedlung")&&EnthaeltText(v,"Einwohner 4 / 6 Betten")&&EnthaeltText(v,"Korn 5")&&EnthaeltText(v,"Gebäude 0"),"Übersicht enthält echte Ausgangsdaten");
    b.Soll(TexteOk(v),"Ersteintrag ohne Doppelpunkt und Semikolon");
    r.Beobachten(Muster(1,"Auen","siedlung",4,6,5));
    b.Soll(r.Verlauf(1).Length==1,"identische Daten flackern nicht");
    var stumm=Muster(1,"Auen","siedlung",4,6,5);stumm.holz=99;stumm.stein=50;stumm.gold=999;stumm.rangFortschritt=55;stumm.prozent=88;
    r.Beobachten(stumm);
    b.Soll(r.Verlauf(1).Length==1,"Vorratszählung und Fortschritt ohne Engpass ignoriert");

    // Rangwechsel, Lücke, Abstieg
    r.Beobachten(Muster(1,"Auen","dorf",4,6,5));
    v=r.Verlauf(1);
    b.Soll(v.Length==2&&v[1].IndexOf("Aufstieg von Siedlung auf Dorf",StringComparison.Ordinal)>=0,"Aufstieg erkannt");
    var ohne=Muster(1,"Auen","dorf",4,6,5);ohne.rang=null;ohne.grad=null;
    r.Beobachten(ohne);
    b.Soll(r.Verlauf(1).Length==2,"fehlender Rang löst keinen Abstieg aus");
    r.Beobachten(Muster(1,"Auen","dorf",4,6,5));
    b.Soll(r.Verlauf(1).Length==2,"gleicher Rang nach Lücke kein Ereignis");
    r.Beobachten(Muster(1,"Auen","siedlung",4,6,5));
    v=r.Verlauf(1);
    b.Soll(v.Length==3&&v[2].IndexOf("Abstieg von Dorf auf Siedlung",StringComparison.Ordinal)>=0,"Abstieg erkannt");

    // Gruppierte Entwicklung, neue Wohnung, Baustart, Abschluss und Engpass
    var ent=Muster(1,"Auen","siedlung",8,8,0);
    ent.bauten=new[]{"Wohnhaus"};
    ent.plaetze=new[]{new NetzPlatz{id=1,bau="brunnen",winkel=0},new NetzPlatz{id=2,bau="haus",winkel=90}};
    r.Beobachten(ent);
    v=r.Verlauf(1);
    b.Soll(v.Length==4,"zusammengehörige Beobachtungen als ein Eintrag");
    string g=v[3];
    b.Soll(g.IndexOf("Neue Wohnung",StringComparison.Ordinal)>=0&&g.IndexOf("Einwohner von 4 auf 8",StringComparison.Ordinal)>=0&&g.IndexOf("Baustart Brunnen, Wohnhaus",StringComparison.Ordinal)>=0&&g.IndexOf("Bau abgeschlossen Wohnhaus",StringComparison.Ordinal)>=0&&g.IndexOf("Nahrungsengpass",StringComparison.Ordinal)>=0&&g.IndexOf("Korn leer",StringComparison.Ordinal)>=0,"Entwicklung gruppiert und vollständig");
    b.Soll(TexteOk(v),"alle Einträge ohne Doppelpunkt und Semikolon");

    var erholt=Muster(1,"Auen","siedlung",8,8,3);
    erholt.bauten=new[]{"Wohnhaus"};erholt.plaetze=ent.plaetze;
    r.Beobachten(erholt);
    v=r.Verlauf(1);
    b.Soll(v.Length==5&&v[4].IndexOf("Versorgungslage",StringComparison.Ordinal)>=0&&v[4].IndexOf("Korn wieder vorhanden",StringComparison.Ordinal)>=0,"Versorgungslage nach Engpass");
    var schwank=Muster(1,"Auen","siedlung",8,8,1);schwank.bauten=new[]{"Wohnhaus"};schwank.plaetze=ent.plaetze;schwank.holz=1;schwank.stein=40;schwank.gold=2;
    r.Beobachten(schwank);
    b.Soll(r.Verlauf(1).Length==5,"schwankende Vorratszählung ohne Engpass bleibt still");

    // Wohnungsdaten nur mit Flag
    var wohn=Muster(1,"Auen","siedlung",8,8,1);wohn.bauten=new[]{"Wohnhaus"};wohn.plaetze=ent.plaetze;wohn.wohnSuchende=2;wohn.freieBetten=1;
    r.Beobachten(wohn);
    v=r.Verlauf(1);
    b.Soll(v.Length==6&&EnthaeltText(new[]{v[5]},"Wohnungssuchende von 0 auf 2")&&EnthaeltText(new[]{v[5]},"Freie Betten von 0 auf 1"),"Wohnungsdaten mit Flag erkannt");
    var ohneWohn=Muster(1,"Auen","siedlung",8,8,1);ohneWohn.bauten=new[]{"Wohnhaus"};ohneWohn.plaetze=ent.plaetze;ohneWohn.wohnDatenGemeldet=false;ohneWohn.wohnSuchende=99;ohneWohn.freieBetten=77;
    r.Beobachten(ohneWohn);
    b.Soll(r.Verlauf(1).Length==6,"Wohnungsdaten ohne Flag ignoriert");

    // Gleichzeitiger realer Übergang Dorf zu Markt mit Engpass und Auftragswechsel
    r.Leeren();
    var dorf=Muster(9,"Dorfbach","dorf",12,14,6);
    dorf.bauten=new[]{"Wohnhaus","Brunnen","Wohnhaus"};
    dorf.plaetze=new[]{new NetzPlatz{id=1,bau="brunnen"},new NetzPlatz{id=2,bau="haus"},new NetzPlatz{id=3,bau="haus"}};
    r.Beobachten(dorf);
    var vd=r.Verlauf(9);
    b.Soll(vd.Length==1&&EnthaeltText(vd,"Übersicht")&&EnthaeltText(vd,"Rang Dorf")&&EnthaeltText(vd,"Gebäude 3"),"Ausgangsstand Dorf mit drei Gebäuden");
    var markt=Muster(9,"Dorfbach","markt",15,16,0);
    markt.bauten=new[]{"Markt","Wohnhaus","Brunnen"};
    markt.plaetze=new[]{new NetzPlatz{id=3,bau="markt"},new NetzPlatz{id=1,bau="brunnen"},new NetzPlatz{id=2,bau="haus"}};
    markt.wohnSuchende=2;markt.freieBetten=1;
    r.Beobachten(markt);
    var vm=r.Verlauf(9);
    b.Soll(vm.Length==2,"gleichzeitiger Wechsel bleibt ein gemeinsamer Eintrag");
    string w=vm[1];
    b.Soll(w.IndexOf("Aufstieg von Dorf auf Markt",StringComparison.Ordinal)>=0&&w.IndexOf("Neue Wohnung · Betten von 14 auf 16",StringComparison.Ordinal)>=0&&w.IndexOf("Einwohner von 12 auf 15",StringComparison.Ordinal)>=0&&w.IndexOf("Wohnungssuchende von 0 auf 2",StringComparison.Ordinal)>=0&&w.IndexOf("Freie Betten von 0 auf 1",StringComparison.Ordinal)>=0,"gruppierter Übergang mit Wohnung, Einwohnern und Wohnungsdaten");
    b.Soll(w.IndexOf("Bauauftrag nun Markt",StringComparison.Ordinal)>=0&&w.IndexOf("Bau abgeschlossen Markt",StringComparison.Ordinal)>=0&&w.IndexOf("Nahrungsengpass",StringComparison.Ordinal)>=0&&w.IndexOf("Korn leer",StringComparison.Ordinal)>=0,"Auftragswechsel, Abschluss und Engpass im selben Eintrag");
    b.Soll(w.IndexOf("Baustart",StringComparison.Ordinal)<0&&TexteOk(vm),"Auftragswechsel nicht als Baustart und Text sauber");
    var gleich=Muster(9,"Dorfbach","markt",15,16,0);
    gleich.bauten=new[]{"Brunnen","Markt","Wohnhaus"};
    gleich.plaetze=new[]{new NetzPlatz{id=1,bau="brunnen"},new NetzPlatz{id=3,bau="markt"},new NetzPlatz{id=2,bau="haus"}};
    gleich.wohnSuchende=2;gleich.freieBetten=1;gleich.holz=1;gleich.stein=99;gleich.gold=3;gleich.prozent=77;gleich.rangFortschritt=30;gleich.arbeit="Feld";
    r.Beobachten(gleich);
    b.Soll(r.Verlauf(9).Length==2,"identische Meldung mit neu geordneten Listen flackert nicht");
    var weiter=Muster(9,"Dorfbach","markt",15,16,2);
    weiter.bauten=new[]{"Wohnhaus","Hof","Markt","Brunnen"};
    weiter.plaetze=new[]{new NetzPlatz{id=4,bau="hof"},new NetzPlatz{id=2,bau="werkstatt"},new NetzPlatz{id=3,bau="markt"},new NetzPlatz{id=1,bau="brunnen"}};
    weiter.wohnSuchende=2;weiter.freieBetten=1;
    r.Beobachten(weiter);
    var vw=r.Verlauf(9);
    b.Soll(vw.Length==3,"Folgewechsel ergänzt genau einen Eintrag");
    string w2=vw[2];
    b.Soll(w2.IndexOf("Baustart Hof",StringComparison.Ordinal)>=0&&w2.IndexOf("Bauauftrag nun Werkstatt",StringComparison.Ordinal)>=0&&w2.IndexOf("Bau abgeschlossen Hof",StringComparison.Ordinal)>=0&&w2.IndexOf("Versorgungslage",StringComparison.Ordinal)>=0&&w2.IndexOf("Korn wieder vorhanden",StringComparison.Ordinal)>=0,"Baustart, Auftragswechsel, Abschluss und Erholung gruppiert");
    b.Soll(w2.IndexOf("Aufstieg",StringComparison.Ordinal)<0&&TexteOk(vw),"kein erfundener Aufstieg und Text sauber");

    // Mehrere gleichnamige Gebäude zählen einzeln, reine Umordnung bleibt still
    r.Leeren();
    var eins=Muster(11,"Hausen","dorf",8,8,4);
    eins.bauten=new[]{"Wohnhaus"};
    r.Beobachten(eins);
    var zwei=Muster(11,"Hausen","dorf",10,12,4);
    zwei.bauten=new[]{"Wohnhaus","Wohnhaus"};
    r.Beobachten(zwei);
    var vz=r.Verlauf(11);
    b.Soll(vz.Length==2&&vz[1].IndexOf("Neue Wohnung im Wohnhaus",StringComparison.Ordinal)>=0&&vz[1].IndexOf("Bau abgeschlossen Wohnhaus",StringComparison.Ordinal)>=0&&vz[1].IndexOf("Betten von 8 auf 12",StringComparison.Ordinal)>=0,"zweites Wohnhaus gleichen Namens zählt als Abschluss");
    var umordnung=Muster(11,"Hausen","dorf",10,12,4);
    umordnung.bauten=new[]{"Wohnhaus","Wohnhaus"};
    r.Beobachten(umordnung);
    b.Soll(r.Verlauf(11).Length==2,"doppeltes Wohnhaus ohne Zuwachs bleibt still");

    // Rang ohne bekannten Code behauptet keine Richtung
    r.Leeren();
    r.Beobachten(Muster(10,"Gradort","dorf",5,5,5));
    var nurGrad=Muster(10,"Gradort","markt",5,5,5);nurGrad.rang=null;nurGrad.grad="Markt";
    r.Beobachten(nurGrad);
    var vg=r.Verlauf(10);
    b.Soll(vg.Length==2&&vg[1].IndexOf("Rang nun Markt",StringComparison.Ordinal)>=0&&vg[1].IndexOf("Abstieg",StringComparison.Ordinal)<0,"unbekannter Rangcode behauptet keinen Abstieg");
    r.Beobachten(Muster(10,"Gradort","markt",5,5,5));
    b.Soll(r.Verlauf(10).Length==2,"gleicher Rangcode nach Grad still");
    r.Beobachten(Muster(10,"Gradort","stadt",5,5,5));
    var vg2=r.Verlauf(10);
    b.Soll(vg2.Length==3&&vg2[2].IndexOf("Aufstieg von Markt auf Stadt",StringComparison.Ordinal)>=0,"Aufstieg nach Grad-Fallback erkannt");

    // Ein Baustart behauptet noch keine fertige Wohnung
    r.Leeren();
    r.Beobachten(Muster(12,"Bauort","dorf",5,5,5));
    var start=Muster(12,"Bauort","dorf",5,5,5);start.plaetze=new[]{new NetzPlatz{id=1,bau="haus"}};
    r.Beobachten(start);
    var vs=r.Verlauf(12);
    b.Soll(vs.Length==2&&vs[1].IndexOf("Baustart Wohnhaus",StringComparison.Ordinal)>=0&&vs[1].IndexOf("Neue Wohnung",StringComparison.Ordinal)<0,"Baustart eines Wohnhauses behauptet keine fertige Wohnung");

    // Parallele Orte, Sprünge, gleiche Namen und Umbenennung
    r.Leeren();
    r.Beobachten(Muster(1,"Auen","dorf",4,6,5));
    r.Beobachten(Muster(2,"Buchen","markt",9,10,2));
    r.Beobachten(Muster(1,"Auen","dorf",5,6,5));
    r.Beobachten(Muster(2,"Buchen","markt",9,11,2));
    r.Beobachten(Muster(3,"Auen","siedlung",1,1,1));
    var v1=r.Verlauf(1);var v2=r.Verlauf(2);var v3=r.Verlauf(3);
    b.Soll(v1.Length==2&&v2.Length==2&&v3.Length==1,"parallele Orte und Sprünge bleiben getrennt");
    b.Soll(AlleEnthalten(v1,"Auen")&&!EnthaeltText(v1,"Buchen")&&AlleEnthalten(v2,"Buchen")&&!EnthaeltText(v2,"Auen")&&v3[0].IndexOf("Auen",StringComparison.Ordinal)>=0&&v3[0].IndexOf("Einwohner 1 / 1",StringComparison.Ordinal)>=0,"IDs und Ortsnamen nicht vermischt");
    r.Beobachten(Muster(1,"Auenberg","dorf",5,6,5));
    v1=r.Verlauf(1);
    b.Soll(v1.Length==3&&EnthaeltText(new[]{v1[2]},"Name nun Auenberg")&&v1[0].IndexOf("Auen ",StringComparison.Ordinal)>=0,"Umbenennung nur am eigenen Ort");
    b.Soll(r.Verlauf(2).Length==2&&!EnthaeltText(r.Verlauf(2),"Auenberg")&&r.Verlauf(3).Length==1,"andere Orte bei Umbenennung unberührt");

    // Obergrenze je Ort mit erhaltener Übersicht
    r.Leeren();
    r.Beobachten(Muster(1,"Lang","dorf",10,10,5));
    for(int i=1;i<=12;i++)r.Beobachten(Muster(1,"Lang","dorf",10+i,10+i,5));
    var vl=r.Verlauf(1);
    b.Soll(vl.Length==MaxEintraege,"höchstens zehn Einträge je Ort");
    b.Soll(vl[0].IndexOf("Übersicht",StringComparison.Ordinal)>=0,"Übersicht bleibt Ersteintrag");
    b.Soll(vl[9].IndexOf("Einwohner von 21 auf 22",StringComparison.Ordinal)>=0,"neuester Eintrag bleibt erhalten");
    b.Soll(!EnthaeltText(vl,"von 10 auf 11"),"ältester Entwicklungseintrag weicht");

    // LRU über 24 Orte
    r.Leeren();
    for(int id=1;id<=24;id++)r.Beobachten(Muster(id,"Ort"+id,"dorf",1,1,1));
    b.Soll(r.Verlauf(1).Length==1&&r.Verlauf(24).Length==1,"24 Orte werden gehalten");
    r.Beobachten(Muster(1,"Ort1","dorf",1,1,1));
    r.Beobachten(Muster(25,"Ort25","dorf",1,1,1));
    b.Soll(r.Verlauf(25).Length==1&&r.Verlauf(1).Length==1&&r.Verlauf(2).Length==0&&r.Verlauf(3).Length==1,"LRU verdrängt den ältesten unberührten Ort");

    // Leeren und frischer Erstkontakt
    r.Leeren();
    b.Soll(r.Verlauf(1).Length==0&&r.Verlauf(25).Length==0,"Leeren entfernt alle Verläufe");
    r.Beobachten(Muster(1,"Neu","dorf",2,2,2));
    var vn=r.Verlauf(1);
    b.Soll(vn.Length==1&&vn[0].IndexOf("Übersicht",StringComparison.Ordinal)>=0,"nach Leeren frischer Erstkontakt");

    // Abwesender und unvollständiger Datensatz
    r.Leeren();
    r.Beobachten(null);
    r.Beobachten(new NetzSiedlung{ort=7});
    var v7=r.Verlauf(7);
    b.Soll(v7.Length==1&&v7[0].IndexOf("Übersicht",StringComparison.Ordinal)>=0,"abwesender Datensatz ändert nichts, leerer Ort liefert nur Übersicht");
    b.Soll(!EnthaeltText(v7,"Rang")&&!EnthaeltText(v7,"Korn")&&!EnthaeltText(v7,"Gebäude"),"unvollständiger Datensatz erfindet keine Angaben");
    var teil=Muster(7,"Teil","dorf",3,4,2);teil.bauten=null;teil.plaetze=null;
    r.Beobachten(teil);
    b.Soll(r.Verlauf(7).Length==1,"erste echte Felder nach Lücke behaupten keine Änderung");
    var kaputt=new NetzSiedlung{ort=8,name="Rand",rang="dorf",x=1,z=1,bauten=new string[]{"",null,"  "},plaetze=new NetzPlatz[]{null,new NetzPlatz{id=-1,bau="haus"},new NetzPlatz{id=0,bau=null},new NetzPlatz{id=1,bau="  "}}};
    r.Beobachten(kaputt);
    var v8=r.Verlauf(8);
    b.Soll(v8.Length==1&&EnthaeltText(v8,"Gebäude 0")&&!EnthaeltText(v8,"Baustart")&&!EnthaeltText(v8,"Bau abgeschlossen"),"unvollständige Bauangaben ohne erfundene Gebäude");
    b.Soll(!EnthaeltText(v8,"Korn")&&!EnthaeltText(v8,"Einwohner")&&!EnthaeltText(v8,"Betten")&&!EnthaeltText(v8,"Wohnungssuchende"),"fehlende Zähler bei Bauangaben erfinden keine Zahlen");
    var ohneZahlen=new NetzSiedlung{ort=7,name="Teil",rang="dorf",x=10,z=20};
    r.Beobachten(ohneZahlen);
    b.Soll(r.Verlauf(7).Length==1,"fehlende Zähler nach vollem Stand erzeugen keine falschen Einbrüche");
    r.Beobachten(Muster(7,"Teil","dorf",5,4,2));
    v7=r.Verlauf(7);
    b.Soll(v7.Length==2&&EnthaeltText(new[]{v7[1]},"Einwohner von 3 auf 5"),"echte Änderung nach Lücke wird berichtet");
    b.Soll(TexteOk(v7)&&TexteOk(v8),"alle geprüften Texte sauber");

    // Rückgabe ist eine Kopie
    var kopie=r.Verlauf(7);kopie[0]="geändert";
    b.Soll(r.Verlauf(7)[0]!="geändert","Verlauf liefert eine Kopie");

    return "Ratsbuch ok · "+b.Anzahl+" Prüfungen · "+MaxEintraege+" Einträge je Ort · "+MaxOrte+" Orte mit LRU";
   }
  }
 }
}
