using System;
using UnityEngine;
namespace Aschflut {
// Warten auf den Weltserver (O109, Doku/Wo-ist-was/speichern-server.md). Er bestätigt eine Buchung erst, wenn sie auf der Platte steht;
// das darf dauern. Solange bleibt der Auftrag offen und kein zweiter geht hinaus. Erst nach einer Minute gilt er als unbeantwortet,
// und auch dann zählt eine späte Antwort noch.
public partial class Ablauf {
 internal const float NetzWarteBald=1.5f,NetzWarteZaeh=8,NetzWarteEnde=60,NetzKampfFrist=5;
 const string NetzSpeichert="Wird gespeichert …",NetzSpeichertNoch="Wird noch gespeichert. Bitte nicht noch einmal schicken.",NetzUngewiss="Keine Antwort vom Server. Sieh erst nach, ob es gebucht ist.";
 float netzSeit;int netzSpaetNr;bool netzOffenGeblieben;
 // Schläge buchen nichts, was doppelt schaden könnte; sie dürfen nicht eine Minute lang alles sperren.
 static bool NetzNurKampf(string art)=>art=="schlag"||art=="kunst"||art=="klassenkunst"||art=="rollenkunst"||art=="duell"||art=="aufgeben";
 static bool NetzNurFrage(string art)=>art=="post"||art=="anbieten"||art=="einladen"||art=="muehleHalten"||art=="muehleAufstehen"||art=="muehleBetreten"||art=="muehleVerlassen"||art.StartsWith("gruppe",StringComparison.Ordinal);
 static string NetzWartet(string art,float seit)=>NetzNurKampf(art)||NetzNurFrage(art)?"Warte auf Antwort …":seit<NetzWarteZaeh?NetzSpeichert:NetzSpeichertNoch;
 void NetzWarteBeginn(string art){netzSeit=Time.unscaledTime;netzFrist=netzSeit+(NetzNurKampf(art)?NetzKampfFrist:NetzWarteEnde);netzHinweis=NetzWartet(art,0);}
 void NetzWarteTick(){
  if(netzAusstehend=="")return;float jetzt=Time.unscaledTime;
  if(jetzt>netzFrist){
   bool kampf=NetzNurKampf(netzAusstehend);if(!kampf)netzSpaetNr=netzWarteNr;netzAusstehend="";
   NetzToast(kampf?"Der Server antwortet gerade langsam.":NetzUngewiss,kampf?3:12);
  }else if(jetzt-netzSeit>NetzWarteBald){netzHinweis=NetzWartet(netzAusstehend,jetzt-netzSeit);netzHinweisBis=jetzt+.5f;}
 }
 // Antwort auf einen Auftrag, der schon als unbeantwortet galt
 bool NetzSpaeteAntwort(string typ,int nr,string text){
  if(netzSpaetNr==0||nr!=netzSpaetNr||typ!="ok"&&typ!="fehler")return false;
  netzSpaetNr=0;NetzToast(typ=="ok"?"Doch noch gebucht"+(string.IsNullOrEmpty(text)?".":": "+text):"Nicht gebucht: "+text,8);return true;
 }
 static bool HilfeLiest(string art)=>art=="tickets"||art=="ticket"||art=="ticketBildLesen"||art=="leitSuche"||art=="leitTickets"||art=="schmiede"||art=="flickstand"||art=="webcode"||art=="namefrei"||art=="wege"||art=="muehleTafel"||art=="suche"||art=="freunde"||art=="gilde"||art=="post"||art=="postLesen"||art=="ketten"||art=="geschichte";
 // Beim Abriss der Verbindung: War noch etwas offen, das gebucht sein könnte?
 void NetzOffenMerken(){netzOffenGeblieben|=netzAusstehend!=""&&!NetzNurKampf(netzAusstehend)||hilfeOffen!=null&&!HilfeLiest(hilfeOffen.art)||chatOffen.Count>0;}
 string NetzWiederDa(){bool offen=netzOffenGeblieben;netzOffenGeblieben=false;return offen?"Wieder mit der Welt verbunden. Dein letzter Auftrag war noch offen: Sieh erst nach, ob er angekommen ist.":"Wieder mit der Welt verbunden.";}
}
}
