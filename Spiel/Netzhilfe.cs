using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace Aschflut {
// Tickets, Dienst und Verwaltung über die bestehende Verbindung. Format: Doku/Wo-ist-was/website.md (Session homepage).
// Hier wird nichts entschieden: Rechte, Fristen und Wirkung kommen vom Server, der Client zeigt nur, was er geschickt hat.
public partial class Ablauf {
 [Serializable] sealed class TicketKurz{public int id,figur;public string art,bezug,stand,name,anfang;public long zeit,geaendert;public bool neu;}
 [Serializable] sealed class TicketListe{public long jetzt;public string[] arten;public TicketKurz[] tickets;}
 [Serializable] sealed class TicketZeile{public bool team,intern;public string name,text;public long zeit;}
 [Serializable] sealed class TicketGanz{public int id,figur;public string art,bezug,stand,name,ort,version;public long zeit,geaendert;public bool neu,bild,team;public TicketZeile[] verlauf;}
 [Serializable] sealed class TicketTeil{public int ticket,teil,teile;public string daten;}
 [Serializable] sealed class DienstOrt{public int id;public string name;}
 [Serializable] sealed class DienstStand{public string rolle;public long bis,frischBis,jetzt;public string[] rechte;public bool unsichtbar;public DienstOrt[] orte;}
 [Serializable] sealed class SuchSperre{public long bis;public string grund;}
 [Serializable] sealed class SuchFigur{public int id,stufe;public string name,klasse,wo,zustand;public SuchSperre sperre,stumm;}
 [Serializable] sealed class SuchListe{public int gesamt,ab;public SuchFigur[] figuren;}
 [Serializable] sealed class LeitErgebnis{public string was,name;public int ziel;public long beleg;}
 [Serializable] sealed class ServerText{public string text;public int id;}
 sealed class HilfeAuftrag{public string art,json;public Action<string> gut;public Action schlecht;}

 readonly Queue<HilfeAuftrag> hilfeAus=new Queue<HilfeAuftrag>();HilfeAuftrag hilfeOffen;int hilfeNr;float hilfeFrist,hilfeTakt;
 string hilfeMeldung="";bool hilfeSchlecht,hilfeWartet;HilfeAuftrag hilfeSpaet;int hilfeSpaetNr;float hilfeSeit;long serverZeit;float serverZeitAb;
 TicketListe ticketListe,leitListe;TicketGanz ticketOffen,leitTicket;DienstStand dienst;SuchListe suchListe;
 int ticketAngelegt;string durchsage;float durchsageBis;
 int bildTicket,bildTeile;string[] bildDaten;Texture2D bildFremd;
 byte[] ticketBild;Texture2D ticketBildSchau;int ticketBildAn,ticketBildStueck,ticketBildVon;
 bool HilfeFrei=>hilfeOffen==null&&hilfeAus.Count==0&&weltprobeLeitung!=null&&weltprobeLeitung.Bereit;
 bool ImDienst=>dienst!=null&&!string.IsNullOrEmpty(dienst.rolle);
 bool Recht(string was)=>ImDienst&&dienst.rechte!=null&&Array.IndexOf(dienst.rechte,was)>=0;
 bool DienstFrisch=>ImDienst&&ServerJetzt<dienst.frischBis;
 long ServerJetzt=>serverZeit+(long)(Time.realtimeSinceStartup-serverZeitAb);
 void ServerUhr(long jetzt){if(jetzt>0){serverZeit=jetzt;serverZeitAb=Time.realtimeSinceStartup;}}

 // Flache JSON-Nachricht aus Name und Wert; der Server lehnt unbekannte Felder ab.
 static string NetzJson(string typ,params object[] paare){
   var b=new StringBuilder("{\"typ\":\""+typ+"\"");
   for(int i=0;i+1<paare.Length;i+=2){
     b.Append(",\"").Append(paare[i]).Append("\":");
     switch(paare[i+1]){
       case string s:NetzJsonText(b,s);break;
       case bool w:b.Append(w?"true":"false");break;
       case int n:b.Append(n.ToString(CultureInfo.InvariantCulture));break;
       default:throw new ArgumentException("Feld "+paare[i]);
     }
   }
   return b.Append('}').ToString();
 }
 static void NetzJsonText(StringBuilder b,string s){
   b.Append('"');
   foreach(char c in s)switch(c){case '"':b.Append("\\\"");break;case '\\':b.Append("\\\\");break;case '\n':b.Append("\\n");break;default:if(c<' ')b.Append("\\u").Append(((int)c).ToString("x4"));else b.Append(c);break;}
   b.Append('"');
 }
 // Eine Nachricht fasst 2048 Byte. Umlaute zählen doppelt, deshalb begrenzt die Eingabe auch die Bytes.
 const int NetzTextBytes=1560;
 static int NetzJsonLaenge(string s){int n=0;foreach(char c in s)n+=c<0x80?c=='"'||c=='\\'||c=='\n'?2:1:c<0x800?2:3;return n;}

 void HilfeSende(string art,string json,Action<string> gut=null,Action schlecht=null){
   if(weltprobeLeitung==null||!weltprobeLeitung.Bereit){HilfeSage("Keine Verbindung zur gemeinsamen Welt.",true);return;}
   hilfeAus.Enqueue(new HilfeAuftrag{art=art,json=json,gut=gut,schlecht=schlecht});HilfeTick();
 }
 void HilfeSage(string text,bool schlecht=false){hilfeMeldung=HilfeText(text,300);hilfeSchlecht=schlecht;hilfeWartet=false;}
 void HilfeWartetText(){if(hilfeWartet){hilfeMeldung="";hilfeWartet=false;}}
 static string HilfeText(string s,int max){
   if(string.IsNullOrEmpty(s))return "";
   var b=new StringBuilder();foreach(char c in s){if(b.Length>=max)break;if(c=='\n'||!char.IsControl(c)&&!char.IsSurrogate(c))b.Append(c);}
   return b.ToString();
 }
 void HilfeTick(){
   if(durchsage!=null){if(uiZeit>=durchsageBis)durchsage=null;else if(uiZeit>=meldungBis)Melde(durchsage,durchsageBis-uiZeit);} // Fensterwechsel löschen Meldungen, eine Durchsage bleibt stehen
   if(hilfeOffen!=null&&Time.unscaledTime>hilfeFrist){
     var alt=hilfeOffen;hilfeSpaet=alt;hilfeSpaetNr=hilfeNr;hilfeOffen=null;hilfeAus.Clear();
     HilfeSage("Der Server hat nicht geantwortet. Sieh erst nach, ob es angekommen ist, bevor du es noch einmal schickst.",true);alt.schlecht?.Invoke();
   }
   if(hilfeOffen!=null&&(hilfeMeldung==""||hilfeWartet)){
     float seit=Time.unscaledTime-hilfeSeit;bool liest=HilfeLiest(hilfeOffen.art);
     if(seit>(liest?NetzWarteZaeh:NetzWarteBald)){HilfeSage(liest?"Der Server antwortet gerade langsam …":seit<NetzWarteZaeh?NetzSpeichert:NetzSpeichertNoch);hilfeWartet=true;}
   }
   if(hilfeOffen!=null||hilfeAus.Count==0||Time.unscaledTime<hilfeTakt||weltprobeLeitung==null||!weltprobeLeitung.Bereit)return;
   var a=hilfeAus.Dequeue();
   if(!weltprobeLeitung.Senden(a.json)){hilfeAus.Clear();HilfeSage("Das ließ sich nicht senden.",true);a.schlecht?.Invoke();return;}
   hilfeOffen=a;hilfeNr=weltprobeLeitung.LetzteNummer;hilfeSeit=Time.unscaledTime;hilfeFrist=hilfeSeit+NetzWarteEnde;hilfeTakt=Time.unscaledTime+.12f; // höchstens zehn Bildteile je Sekunde
 }
 void HilfeLoeschen(){
   NetzFlickLoeschen();schmiedeStand=null;schmiedeWeg=0;hilfeAus.Clear();hilfeOffen=hilfeSpaet=null;hilfeWartet=false;hilfeMeldung="";ticketListe=leitListe=null;ticketOffen=leitTicket=null;dienst=null;suchListe=null;durchsage=null;ticketAngelegt=0;
   leitWas="";leitFigur=0;leitOrtNr=-1;leitOrtName=leitOrtGrund=webcode="";nameFrage=nameText="";nameAntwort=null;ticketNeuAn=false;ticketAntwort=leitAntwort=leitGrund=leitDurchsage="";ticketBildAn=0;TicketBildWeg();FremdbildWeg();
 }
 static bool TicketListeGut(TicketListe l){if(l==null||l.tickets==null||l.tickets.Length>200)return false;foreach(var t in l.tickets)if(t==null||t.id<=0)return false;return true;}
 // true: gehört hierher und ist verarbeitet
 bool NetzHilfeMeldung(string typ,int nr,string text,string json){
   switch(typ){
     case "ok":case "fehler":
       HilfeAuftrag a;
       if(hilfeOffen!=null&&nr==hilfeNr){a=hilfeOffen;hilfeOffen=null;}
       else if(hilfeSpaet!=null&&nr==hilfeSpaetNr){a=hilfeSpaet;hilfeSpaet=null;HilfeSage("");} // doch noch angekommen
       else return false;
       HilfeWartetText();
       if(typ=="ok")a.gut?.Invoke(text);
       else{hilfeAus.Clear();HilfeSage(text,true);a.schlecht?.Invoke();}
       return true;
     case "tickets":{var l=JsonUtility.FromJson<TicketListe>(json);if(TicketListeGut(l)){ticketListe=l;ServerUhr(l.jetzt);}return true;}
     case "leitTickets":{var l=JsonUtility.FromJson<TicketListe>(json);if(TicketListeGut(l)){leitListe=l;ServerUhr(l.jetzt);}return true;}
     case "ticket":{
       var t=JsonUtility.FromJson<TicketGanz>(json);if(t==null||t.id<=0)return true;t.verlauf??=new TicketZeile[0];
       if(t.team){if(leitTicket?.id!=t.id||leitTicket.verlauf.Length!=t.verlauf.Length)u.RolleAnsEnde("leitverlauf");leitTicket=t;}
       else{if(ticketOffen?.id!=t.id||ticketOffen.verlauf.Length!=t.verlauf.Length)u.RolleAnsEnde("ticketverlauf");ticketOffen=t;}
       return true;}
     // Der Server schickt Daten im nächsten Takt, also meist nach dem „ok“. Nichts darf sich auf die Reihenfolge verlassen.
     case "ticketNeu":ticketAngelegt=JsonUtility.FromJson<ServerText>(json)?.id??0;if(ticketAngelegt>0){if(ticketBild!=null)TicketBildSenden(ticketAngelegt);TicketLaden(ticketAngelegt,false);}return true;
     case "ticketBild":FremdbildTeil(JsonUtility.FromJson<TicketTeil>(json));return true;
     case "dienst":{
       var d=JsonUtility.FromJson<DienstStand>(json);if(d==null)return true;ServerUhr(d.jetzt);bool vorher=ImDienst;dienst=d;
       if(!ImDienst){dienst=null;leitListe=null;leitTicket=null;suchListe=null;leitWas="";leitFigur=0;
         if(vorher){if(fenster=="leitung")Fenster("");Melde("Dein Dienst ist beendet.",6);}}
       else{if(!vorher)Melde("Du bist im Dienst. F7 öffnet die Verwaltung.",6);if(!Recht(leitWas))leitWas="";}
       return true;}
     case "leitSuche":{var l=JsonUtility.FromJson<SuchListe>(json);if(l?.figuren!=null&&l.figuren.Length<=60)suchListe=l;return true;}
     case "leitung":return true;
     case "schmiede":SchmiedeLesen(json);return true;
     case "flickstand":NetzFlickLesen(json);return true;
     case "durchsage":{var t=JsonUtility.FromJson<ServerText>(json);if(!string.IsNullOrEmpty(t?.text)){durchsage="Durchsage: "+HilfeText(t.text,300).Replace('\n',' ');durchsageBis=uiZeit+14;Melde(durchsage,14);}return true;}
     case "postwink":NetzPostMeldung("postwink",json);if(fenster=="tickets"&&HilfeFrei)TicketsLaden();return true;
   }
   return false;
 }
 // Eigene Tickets
 void TicketsLaden(){HilfeSende("tickets",NetzJson("tickets"));}
 void TicketLaden(int id,bool team){HilfeSende("ticket",NetzJson(team?"leitTicket":"ticket","ticket",id));}
 void TicketAbschicken(string art,string bezug,string text){
   ticketAngelegt=0;
   HilfeSende("ticketNeu",NetzJson("ticketNeu","art",art,"bezug",bezug.Trim(),"text",text.Trim(),"version",HilfeText(Application.version,40)),s=>{
     ticketText=ticketBezug="";ticketNeuAn=ticketMitBild=false;HilfeSage(s);TicketsLaden();
   },TicketsLaden);
 }
 void TicketAntworten(int id,string text){
   HilfeSende("ticketAntwort",NetzJson("ticketAntwort","ticket",id,"text",text.Trim()),s=>{ticketAntwort="";HilfeSage(s);TicketLaden(id,false);TicketsLaden();},()=>TicketLaden(id,false));
 }
 // Bild der Stelle: nur die Welt, ohne Anzeige und Fenster, und nur wenn man es einschaltet.
 const int TicketBildMax=180000,TicketTeilMax=1600;
 void TicketBildWeg(){ticketBild=null;if(ticketBildSchau)Destroy(ticketBildSchau);ticketBildSchau=null;}
 bool TicketBildAufnehmen(){
   TicketBildWeg();const int w=1280,h=720;
   var feld=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,2);var war=RenderTexture.active;var alt=cam.targetTexture;
   var pic=new Texture2D(w,h,TextureFormat.RGB24,false,false);var druck=film.druck;
   try{
     film.druck=null;cam.targetTexture=feld;cam.Render();RenderTexture.active=feld;pic.ReadPixels(new Rect(0,0,w,h),0,0);pic.Apply();
     for(int guete=82;guete>=22;guete-=12){var d=pic.EncodeToJPG(guete);if(d!=null&&d.Length<=TicketBildMax){ticketBild=d;break;}}
   }finally{film.druck=druck;cam.targetTexture=alt;RenderTexture.active=war;RenderTexture.ReleaseTemporary(feld);}
   if(ticketBild==null){Destroy(pic);return false;}
   ticketBildSchau=pic;return true;
 }
 void TicketBildSenden(int id){
   string d=Convert.ToBase64String(ticketBild);int teile=(d.Length+TicketTeilMax-1)/TicketTeilMax;ticketBildAn=id;ticketBildStueck=0;ticketBildVon=teile;TicketBildWeg();
   void Schluss(){ticketBildAn=0;}
   for(int i=0;i<teile;i++){
     int n=i;string teil=d.Substring(i*TicketTeilMax,Math.Min(TicketTeilMax,d.Length-i*TicketTeilMax));
     HilfeSende("ticketBild",NetzJson("ticketBild","ticket",id,"teil",i,"teile",teile,"daten",teil),s=>{ticketBildStueck=n+1;if(n+1==teile){Schluss();HilfeSage(s);TicketLaden(id,false);}},Schluss);
   }
 }
 void FremdbildWeg(){if(bildFremd)Destroy(bildFremd);bildFremd=null;bildDaten=null;bildTicket=bildTeile=0;}
 void FremdbildLaden(int id){FremdbildWeg();bildTicket=id;HilfeSende("ticketBildLesen",NetzJson("ticketBildLesen","ticket",id,"teil",0),null,FremdbildWeg);}
 void FremdbildTeil(TicketTeil t){
   if(t==null||t.ticket!=bildTicket||t.teile<1||t.teile>64||t.teil<0||t.teil>=t.teile||string.IsNullOrEmpty(t.daten))return;
   if(t.teil==0){bildTeile=t.teile;bildDaten=new string[t.teile];}
   if(bildDaten==null||t.teile!=bildTeile)return;
   bildDaten[t.teil]=t.daten;
   if(t.teil+1<bildTeile){HilfeSende("ticketBildLesen",NetzJson("ticketBildLesen","ticket",bildTicket,"teil",t.teil+1),null,FremdbildWeg);return;}
   int id=bildTicket;var pic=new Texture2D(2,2,TextureFormat.RGB24,false);bool gut=false;
   try{gut=pic.LoadImage(Convert.FromBase64String(string.Concat(bildDaten)));}catch(FormatException){}
   bildDaten=null;if(!gut){Destroy(pic);FremdbildWeg();HilfeSage("Das Bild lässt sich nicht anzeigen.",true);return;}
   bildFremd=pic;bildTicket=id;
 }
 // Verwaltung
 void LeitSuchen(string text,int ab=0){HilfeSende("leitSuche",NetzJson("leitSuche","text",text.Trim(),"ab",ab));}
 void LeitTicketsLaden(){HilfeSende("leitTickets",NetzJson("leitTickets","alle",leitAlle));}
 void LeitAntworten(int id,string text,bool intern,string stand){
   HilfeSende("leitAntwort",NetzJson("leitAntwort","ticket",id,"text",text.Trim(),"intern",intern,"stand",stand),s=>{leitAntwort="";HilfeSage(s);TicketLaden(id,true);LeitTicketsLaden();},()=>TicketLaden(id,true));
 }
 void LeitTun(string was,string grund,int ziel,params object[] weitere){
   var f=new List<object>{"was",was,"grund",grund.Trim()};if(ziel>0){f.Add("ziel");f.Add(ziel);}f.AddRange(weitere);
   HilfeSende("leitung",NetzJson("leitung",f.ToArray()),s=>{HilfeSage(s);leitWas="";leitGrund="";if(was=="durchsage")leitDurchsage="";if(was=="ortUmbenennen"){leitOrtName=leitOrtGrund="";nameFrage="";nameAntwort=null;}else if(was!="durchsage"&&Recht("heimholen"))LeitSuchen(leitText,suchListe?.ab??0);});
 }
}
}
