using System.Collections.Generic;
namespace Aschflut {
public sealed partial class Weltfolgen {
 static WeltfolgenAusgangsvorlage A(string name,string art,float wert,string einheit,string empfaenger,string verkehrsmittel="",bool wertAusNeu=false,string beschreibung=""){
  return new WeltfolgenAusgangsvorlage{name=name,art=art,wert=wert,einheit=einheit,empfaenger=empfaenger??"",verkehrsmittel=verkehrsmittel??"",wertAusNeu=wertAusNeu,beschreibung=beschreibung??""};
 }
 static WeltfolgenEmpfaenger E(string schluessel,string art,string kanal,float reichweite,float verzoegerung=0f,string hinweis=""){
  return new WeltfolgenEmpfaenger{schluessel=schluessel,art=art,kanal=kanal,reichweite=reichweite,verzoegerung=verzoegerung,hinweis=hinweis??""};
 }
 static WeltfolgenHandlung H(string name,string art,string faehigkeit,string werkzeug,int personal,float dauer,float fortschritt,float kosten=0f,string verkehrsmittel="",bool begruendungNoetig=false,float umwegFaktor=0f,string beschreibung=""){
  return new WeltfolgenHandlung{name=name,art=art,faehigkeit=faehigkeit??"",werkzeug=werkzeug??"",personal=personal,dauer=dauer,fortschritt=fortschritt,kosten=kosten,verkehrsmittel=verkehrsmittel??"",begruendungNoetig=begruendungNoetig,umwegFaktor=umwegFaktor,beschreibung=beschreibung??""};
 }
 static WeltfolgenKopplung K(string name,string ausgang,string zielRegel,string objekt,string eigenschaft,string altWert,string neuerWert,string grund,float verzoegerung,int ordnung=0,float reichweite=0f,string empfaenger=""){
  return new WeltfolgenKopplung{name=name,ausgang=ausgang??"",zielRegel=zielRegel??"",objekt=objekt??"",eigenschaft=eigenschaft??"",altWert=altWert??"",neuerWert=neuerWert??"",grund=grund??"",verzoegerung=verzoegerung,ordnung=ordnung,reichweite=reichweite,empfaenger=empfaenger??""};
 }

 static List<WeltfolgenHandlung> StandardAktionen(string thema,string faehigkeit,string werkzeug){
  return new List<WeltfolgenHandlung>{
   H("selbsthilfe."+thema,"selbsthilfe",faehigkeit,werkzeug,1,30f,1f,0f,"",false,0f,"Selbsthilfe mit eigenem Werkzeug"),
   H("npc.hilfe."+thema,"npc-hilfe",faehigkeit,werkzeug,1,20f,1f,0f,"",false,0f,"Helfer oder NPC mit demselben Werkzeug"),
   H("auftrag."+thema,"auftrag","","",1,10f,2f,10f,"",false,0f,"Auftrag an vorhandene Werkstatt oder Gruppe"),
   H("gemeinsam."+thema,"gemeinsam",faehigkeit,werkzeug,2,15f,1f,0f,"",false,0f,"Gemeinsames Arbeiten mit Personal"),
   H("warten."+thema,"warten","","",1,20f,0f,0f,"",true,0f,"Begruendet abwarten"),
   H("umweg."+thema,"umweg","","",1,10f,0f,0f,"",true,1f,"Begruendeter Umweg oder Ersatzweg")
  };
 }

 static List<WeltfolgenRegel> Standardregeln(){
  var liste=new List<WeltfolgenRegel>();
  // Wegkapazitaet und Bruecke: getrennte Daten fuer Wagen, Reiter und Fussgaenger.
  var bruecke=new WeltfolgenRegel{
   name="weg.bruch",eigenschaft="wegzustand",objektMuster="*",neuerWert="blockiert|beschaedigt|eingestuerzt",
   wirkung="wegkapazitaet",zielWert="frei",positiv=false,hilfeMoeglich=true,automatischeQuest=true,
   zielFortschritt=2f,belohnung=20f,budget=20f,reichweite=120f,
   ausgaenge={
    A("weg.wagen","wegkapazitaet",0f,"anteil","wagen","wagen",false,"Wagen kommt nicht durch"),
    A("weg.reiter","wegkapazitaet",0.35f,"anteil","reiter","reiter",false,"Reiter kann absteigen und fuehren"),
    A("weg.fuss","wegkapazitaet",1f,"anteil","fussgaenger","fussgaenger",false,"Fussweg bleibt begehbar")
   },
   empfaenger={
    E("wagen","verkehr","zeuge",120f,0f,"Wagenfuehrer am Weg"),
    E("reiter","verkehr","zeuge",120f,0f,"Reiter in Sichtweite"),
    E("fussgaenger","verkehr","zeuge",120f,0f,"Fussgaenger in Sichtweite")
   },
   handlungen={
    H("selbsthilfe.bruecke","selbsthilfe","zimmern","axt",1,30f,1f,0f,"",false,0f,"Selbsthilfe mit Axt"),
    H("npc.hilfe.bruecke","npc-hilfe","zimmern","saege",1,20f,1f,0f,"",false,0f,"NPC-Hilfe mit Saege"),
    H("auftrag.bruecke","auftrag","","",1,10f,2f,10f,"",false,0f,"Brueckenbau beauftragen"),
    H("gemeinsam.bruecke","gemeinsam","zimmern","seil",2,15f,1f,0f,"",false,0f,"Gemeinsam mit Seil"),
    H("warten.bruecke","warten","","",1,20f,0f,0f,"",true,0f,"Abwarten bis der Weg wieder frei ist"),
    H("umweg.bruecke","umweg","","",1,10f,0f,0f,"wagen",true,1.5f,"Wagen nimmt den langen Umweg")
   },
   kopplungen={
    K("nachschub.stockt","weg.wagen","versorgung.knappheit","versorgung:region","versorgung","gedeckt","knapp","Wegausfall verzoegert Nachschub",200f,1,150f,"siedlung")
   }
  };
  liste.Add(bruecke);

  liste.Add(new WeltfolgenRegel{
   name="weg.frei",eigenschaft="wegzustand",objektMuster="*",neuerWert="frei|offen",
   wirkung="wegkapazitaet",positiv=true,hilfeMoeglich=false,automatischeQuest=false,behebtWirkung="wegkapazitaet",reichweite=120f,
   ausgaenge={
    A("weg.wagen","wegkapazitaet",1f,"anteil","wagen","wagen",false,"Weg wieder fuer Wagen frei"),
    A("weg.reiter","wegkapazitaet",1f,"anteil","reiter","reiter",false,"Weg wieder fuer Reiter frei"),
    A("weg.fuss","wegkapazitaet",1f,"anteil","fussgaenger","fussgaenger",false,"Weg wieder fuer Fussgaenger frei"),
    A("entwarnung","entwarnung",1f,"status","reisende","",false,"Weg wieder passierbar")
   },
   empfaenger={
    E("wagen","verkehr","nachricht",120f,0f,"Wagenfuehrer"),
    E("reiter","verkehr","nachricht",120f,0f,"Reiter"),
    E("fussgaenger","verkehr","nachricht",120f,0f,"Fussgaenger"),
    E("reisende","gruppe","nachricht",120f,0f,"Reisende in der Naehe")
   }
  });

  // Ernte und positive Wiederherstellung.
  liste.Add(new WeltfolgenRegel{
   name="ernte.ausfall",eigenschaft="ernte",objektMuster="*",neuerWert="ausgefallen|gering|verdorrt",
   wirkung="ernte",zielWert="gut",positiv=false,hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=1f,belohnung=12f,budget=12f,reichweite=100f,
   ausgaenge={
    A("ernte.menge","ernte",0.2f,"anteil","bauern","",false,"Geringer Ernteanteil"),
    A("versorgung","versorgung",0.6f,"anteil","siedlung","",false,"Versorgung geschwaecht")
   },
   empfaenger={E("bauern","gruppe","zeuge",100f),E("siedlung","gruppe","nachricht",100f,15f)},
   handlungen=StandardAktionen("ernte","ackerbau","sense")
  });
  liste.Add(new WeltfolgenRegel{
   name="ernte.gut",eigenschaft="ernte",objektMuster="*",neuerWert="gut|reich",
   wirkung="ernte",positiv=true,hilfeMoeglich=false,automatischeQuest=false,behebtWirkung="ernte",reichweite=100f,
   ausgaenge={
    A("ernte.menge","ernte",1.2f,"anteil","bauern","",false,"Gute Ernte"),
    A("produktion","produktion",1.2f,"anteil","siedlung","",false,"Verarbeitung laeuft"),
    A("chance","chance",1f,"status","bauern","",false,"Neue Absatzchance"),
    A("entwarnung","entwarnung",1f,"status","siedlung","",false,"Ernte gesichert")
   },
   empfaenger={E("bauern","gruppe","nachricht",100f),E("siedlung","gruppe","nachricht",100f)}
  });

  // Werkstatt.
  liste.Add(new WeltfolgenRegel{
   name="werkstatt.ausfall",eigenschaft="werkstatt",objektMuster="*",neuerWert="ausgefallen|defekt",
   wirkung="werkstatt",zielWert="aktiv",positiv=false,hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=2f,belohnung=18f,budget=18f,reichweite=80f,
   ausgaenge={
    A("werkstatt.kapazitaet","werkstatt",0f,"anteil","schmiede","",false,"Werkstatt steht still"),
    A("preis","preis",1.4f,"faktor","markt","",false,"Preise ziehen an")
   },
   empfaenger={E("schmiede","gruppe","zeuge",80f),E("markt","gruppe","nachricht",80f,20f)},
   handlungen=StandardAktionen("werkstatt","handwerk","hammer")
  });
  liste.Add(new WeltfolgenRegel{
   name="werkstatt.aktiv",eigenschaft="werkstatt",objektMuster="*",neuerWert="aktiv|offen|reparatur",
   wirkung="werkstatt",positiv=true,hilfeMoeglich=false,automatischeQuest=false,behebtWirkung="werkstatt",reichweite=80f,
   ausgaenge={
    A("werkstatt.kapazitaet","werkstatt",1f,"anteil","schmiede","",false,"Werkstatt arbeitet wieder"),
    A("produktion","produktion",1f,"anteil","siedlung","",false,"Produktion laeuft an"),
    A("entwarnung","entwarnung",1f,"status","kunden","",false,"Werkstatt wieder verfuegbar"),
    A("chance","chance",1f,"status","schmiede","",false,"Neue Auftragschance")
   },
   empfaenger={E("schmiede","gruppe","nachricht",80f),E("kunden","gruppe","nachricht",80f),E("siedlung","gruppe","nachricht",80f)}
  });

  // Preis als offene Eigenschaft ohne Objekt-Switch.
  liste.Add(new WeltfolgenRegel{
   name="preis.aenderung",eigenschaft="preis",objektMuster="*",neuerWert="*",wirkung="preis",
   positiv=false,hilfeMoeglich=false,automatischeQuest=false,reichweite=60f,
   ausgaenge={A("preis.faktor","preis",0f,"faktor","markt","",true,"Neuer Preisfaktor")},
   empfaenger={E("markt","gruppe","nachricht",60f,5f)}
  });

  // Versorgung.
  liste.Add(new WeltfolgenRegel{
   name="versorgung.knappheit",eigenschaft="versorgung",objektMuster="*",neuerWert="knapp|ausgeblieben|gering",
   wirkung="versorgung",zielWert="gedeckt",positiv=false,hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=2f,belohnung=25f,budget=25f,reichweite=150f,
   ausgaenge={
    A("versorgung","versorgung",0.4f,"anteil","siedlung","",false,"Versorgung knapp"),
    A("preis","preis",1.3f,"faktor","markt","",false,"Preise steigen"),
    A("gefahr","gefahr",0.3f,"anteil","siedlung","",false,"Versorgungsdruck")
   },
   empfaenger={E("siedlung","gruppe","nachricht",150f,10f),E("markt","gruppe","nachricht",150f,10f)},
   handlungen=StandardAktionen("versorgung","handel","karren")
  });
  liste.Add(new WeltfolgenRegel{
   name="versorgung.gedeckt",eigenschaft="versorgung",objektMuster="*",neuerWert="gedeckt|reichlich|eingetroffen",
   wirkung="versorgung",positiv=true,hilfeMoeglich=false,automatischeQuest=false,behebtWirkung="versorgung",reichweite=150f,
   ausgaenge={
    A("versorgung","versorgung",1f,"anteil","siedlung","",false,"Versorgung gedeckt"),
    A("preis","preis",1f,"faktor","markt","",false,"Preise beruhigen sich"),
    A("entwarnung","entwarnung",1f,"status","siedlung","",false,"Versorgung gesichert"),
    A("chance","chance",1f,"status","siedlung","",false,"Neue Handelsgelegenheit")
   },
   empfaenger={E("siedlung","gruppe","nachricht",150f),E("markt","gruppe","nachricht",150f)}
  });

  // Gefahr und Feuer.
  liste.Add(new WeltfolgenRegel{
   name="gefahr.brand",eigenschaft="gefahr",objektMuster="*",neuerWert="brand|feuer",
   wirkung="gefahr",zielWert="sicher",positiv=false,hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=2f,belohnung=30f,budget=30f,reichweite=90f,
   ausgaenge={
    A("gefahr","gefahr",1f,"anteil","dorf","",false,"Gefahr durch Brand"),
    A("feuer","feuer",1f,"anteil","dorf","",false,"Feuer ausgebrochen")
   },
   empfaenger={E("dorf","gruppe","zeuge",90f),E("siedlung","gruppe","nachricht",90f,12f)},
   handlungen=StandardAktionen("gefahr","feuerwehr","eimer")
  });
  liste.Add(new WeltfolgenRegel{
   name="gefahr.entwarnt",eigenschaft="gefahr",objektMuster="*",neuerWert="frei|sicher|entwarnt|geloescht",
   wirkung="gefahr",positiv=true,hilfeMoeglich=false,automatischeQuest=false,behebtWirkung="gefahr|feuer",reichweite=90f,
   ausgaenge={
    A("gefahr","gefahr",0f,"anteil","dorf","",false,"Gefahr gebannt"),
    A("feuer","feuer",0f,"anteil","dorf","",false,"Feuer geloescht"),
    A("entwarnung","entwarnung",1f,"status","dorf","",false,"Entwarnung"),
    A("produktion","produktion",1f,"anteil","siedlung","",false,"Betrieb laeuft wieder"),
    A("wiederherstellung","wiederherstellung",1f,"status","dorf","",false,"Wiederherstellung")
   },
   empfaenger={E("dorf","gruppe","nachricht",90f),E("siedlung","gruppe","nachricht",90f)}
  });
  liste.Add(new WeltfolgenRegel{
   name="feuer.ausbruch",eigenschaft="feuer",objektMuster="*",neuerWert="brennt|ausgebrochen|brand",
   wirkung="feuer",zielWert="geloescht",positiv=false,hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=2f,belohnung=24f,budget=24f,reichweite=90f,
   ausgaenge={
    A("feuer","feuer",1f,"anteil","dorf","",false,"Offenes Feuer"),
    A("gefahr","gefahr",1f,"anteil","dorf","",false,"Gefahr fuer Anwohner")
   },
   empfaenger={E("dorf","gruppe","zeuge",90f)},
   handlungen=StandardAktionen("feuer","feuerwehr","eimer")
  });
  liste.Add(new WeltfolgenRegel{
   name="feuer.geloescht",eigenschaft="feuer",objektMuster="*",neuerWert="geloescht|aus|sicher",
   wirkung="feuer",positiv=true,hilfeMoeglich=false,automatischeQuest=false,behebtWirkung="feuer",reichweite=90f,
   ausgaenge={
    A("feuer","feuer",0f,"anteil","dorf","",false,"Feuer geloescht"),
    A("entwarnung","entwarnung",1f,"status","dorf","",false,"Entwarnung nach Feuer"),
    A("chance","chance",1f,"status","dorf","",false,"Neue Aufbaugelegenheit"),
    A("produktion","produktion",1f,"anteil","siedlung","",false,"Produktion wieder moeglich")
   },
   empfaenger={E("dorf","gruppe","nachricht",90f),E("siedlung","gruppe","nachricht",90f)}
  });

  // Wasser, Duerre und Regen nach Duerre als gute Aenderung ohne automatische Quest.
  liste.Add(new WeltfolgenRegel{
   name="wasser.knappheit",eigenschaft="wasser",objektMuster="*",neuerWert="knapp|trocken|ausgeblieben",
   wirkung="wasser",zielWert="verfuegbar",positiv=false,hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=1f,belohnung=15f,budget=15f,reichweite=160f,
   ausgaenge={
    A("wasser","wasser",0.2f,"anteil","dorf","",false,"Wenig Wasser"),
    A("ernte.menge","ernte",0.5f,"anteil","bauern","",false,"Trockenstress fuer Felder")
   },
   empfaenger={E("dorf","gruppe","nachricht",160f,20f),E("bauern","gruppe","nachricht",160f,20f)},
   handlungen=StandardAktionen("wasser","wasserholen","eimer")
  });
  liste.Add(new WeltfolgenRegel{
   name="regen.nachDuerre",eigenschaft="wetter",objektMuster="*",neuerWert="regen|regenfall",
   wirkung="wasser",positiv=true,hilfeMoeglich=false,automatischeQuest=false,behebtWirkung="wasser",behebtObjekt="*",reichweite=300f,
   ausgaenge={
    A("entwarnung","entwarnung",1f,"status","dorf","",false,"Entwarnung nach Duerre"),
    A("chance","chance",1f,"status","bauern","",false,"Neue Aussaat- und Erntechance"),
    A("produktion","produktion",1.5f,"anteil","siedlung","",false,"Produktion kommt in Gang"),
    A("wasser","wasser",1f,"anteil","dorf","",false,"Wasser wieder verfuegbar"),
    A("ernte.menge","ernte",1.2f,"anteil","bauern","",false,"Ernte erholt sich")
   },
   empfaenger={
    E("dorf","gruppe","nachricht",300f,15f),
    E("bauern","gruppe","nachricht",300f,15f),
    E("siedlung","gruppe","nachricht",300f,15f)
   }
  });

  // Erwartete und ausgebliebene Lieferung.
  liste.Add(new WeltfolgenRegel{
   name="lieferung.ausgeblieben",eigenschaft="lieferung",objektMuster="*",neuerWert="ausgeblieben|fehlt|vermisst",
   wirkung="versorgung",zielWert="eingetroffen",positiv=false,hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=2f,belohnung=16f,budget=16f,reichweite=100f,
   ausgaenge={
    A("lieferung","lieferung",0f,"anteil","empfaenger","",false,"Lieferung fehlt"),
    A("versorgung","versorgung",0.4f,"anteil","siedlung","",false,"Versorgung wartet")
   },
   empfaenger={E("empfaenger","rolle","ausbleiben",100f,0f,"Lokaler Empfaenger der Lieferung"),E("siedlung","gruppe","nachricht",100f,10f)},
   handlungen=StandardAktionen("lieferung","handel","karren")
  });
  liste.Add(new WeltfolgenRegel{
   name="lieferung.eingetroffen",eigenschaft="lieferung",objektMuster="*",neuerWert="eingetroffen|angekommen|geliefert",
   wirkung="versorgung",positiv=true,hilfeMoeglich=false,automatischeQuest=false,behebtWirkung="versorgung|lieferung",reichweite=100f,
   ausgaenge={
    A("lieferung","lieferung",1f,"anteil","empfaenger","",false,"Lieferung angekommen"),
    A("versorgung","versorgung",1f,"anteil","siedlung","",false,"Versorgung gesichert"),
    A("entwarnung","entwarnung",1f,"status","empfaenger","",false,"Lieferung eingetroffen"),
    A("chance","chance",1f,"status","markt","",false,"Neue Handelsgelegenheit")
   },
   empfaenger={E("empfaenger","rolle","nachricht",100f),E("siedlung","gruppe","nachricht",100f),E("markt","gruppe","nachricht",100f)}
  });

  // Generische positive Wiederherstellung und neue Chance ohne Objekt-Switch.
  liste.Add(new WeltfolgenRegel{
   name="wiederherstellung",eigenschaft="zustand",objektMuster="*",neuerWert="wiederhergestellt|behoben|heil|repariert",
   wirkung="wiederherstellung",positiv=true,hilfeMoeglich=false,automatischeQuest=false,reichweite=80f,
   ausgaenge={
    A("wiederherstellung","wiederherstellung",1f,"status","betroffene","",false,"Zustand wiederhergestellt"),
    A("entwarnung","entwarnung",1f,"status","betroffene","",false,"Entwarnung"),
    A("chance","chance",1f,"status","betroffene","",false,"Neue Chance")
   },
   empfaenger={E("betroffene","gruppe","nachricht",80f)}
  });
  liste.Add(new WeltfolgenRegel{
   name="neueChance",eigenschaft="chance",objektMuster="*",neuerWert="entstanden|neu|offen",
   wirkung="chance",positiv=true,hilfeMoeglich=false,automatischeQuest=false,reichweite=100f,
   ausgaenge={
    A("chance","chance",1f,"status","betroffene","",false,"Neue Chance"),
    A("gelegenheit","gelegenheit",1f,"status","betroffene","",false,"Neue Gelegenheit")
   },
   empfaenger={E("betroffene","gruppe","nachricht",100f)}
  });
  return liste;
 }

 void StandardregelnErgaenzen(){
  if(regeln==null)regeln=new List<WeltfolgenRegel>();
  foreach(var r in Standardregeln()){
   bool vorhanden=false;
   foreach(var alt in regeln)if(alt!=null&&string.Equals(alt.name,r.name,System.StringComparison.OrdinalIgnoreCase)){vorhanden=true;break;}
   if(!vorhanden){RegelSichern(r);regeln.Add(r);}
  }
 }
}
}
