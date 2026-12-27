using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace Aschflut {
// Private loopback test client (net contract v1). The server is the authority;
// background tasks only move strings, all parsing and state live on the main thread (Ticken).
// Reißt die Verbindung oder kommt sie nicht zustande, versucht Ticken es mit wachsenden Pausen erneut (O94).
// Beim Laden der Welt ist der gemeinsame Aufgabenvorrat oft sekundenlang voll; dann stockt auch die Anmeldung.
public sealed class Weltleitung: IDisposable {
 const int MaxEin=262144,MaxAus=2048,MaxAusgang=32,MaxProTick=64,Sendefrist=15000,Versuche=7,Rueckversuche=12;
 const float Frist=12,Laengste=15,Bewaehrt=30;
 static readonly string[] Aktionen={"ruhe","lauf","schlag","bau"};
 [Serializable] class Kopf{public string typ;}
 [Serializable] class Beitritt{public string typ="beitritt";public int version=1,teilbild=1,figurenId,herkunft;public string name,form,rolle,ticket;}
 // Nur mit eigenem Aussehen; ein älterer Server kennt das Feld nicht und lehnt es ab.
 [Serializable] sealed class BeitrittEigen:BeitrittNeu{public Eigenfigur gestalt;}
 // Einmal-Kennung einer neuen Figur, zugleich ihr Ticket: Ein zweiter Versuch öffnet dieselbe Figur und legt keine neue an.
 [Serializable] class BeitrittNeu:Beitritt{public string antrag;}
 [Serializable] class Willkommen{public int id,stand;public string ticket;}
 [Serializable] class Bild{public int takt;public NetzFigur[] figuren;}
 [Serializable] class Takte{public int takt;public int[] werte;}
 [Serializable] class Wechsel{public int takt;public int[] entfernt;public NetzFigur[] neu;}
 [Serializable] class Absage{public string text;}
 // Ein Verbindungsversuch. Was ein aufgegebener Versuch noch nachliefert, bleibt bei ihm liegen.
 sealed class Verbindung {
  public readonly Netzeingang ein=new Netzeingang();
  public readonly ConcurrentQueue<string> aus=new ConcurrentQueue<string>();
  public readonly SemaphoreSlim signal=new SemaphoreSlim(0);
  public readonly CancellationTokenSource abbruch=new CancellationTokenSource();
  public readonly ClientWebSocket ws=new ClientWebSocket();
  public volatile string ende;public volatile bool abgewiesen; // abgewiesen: Der Server will diese Anmeldung nicht
  public float zeit;
  public void Ende(string text){if(ende==null)ende=text;}
  public void Trennen(){
   try{abbruch.Cancel();}catch(ObjectDisposedException){}
   try{ws.Abort();}catch(ObjectDisposedException){}
  }
 }
 readonly Dictionary<int,NetzFigur> figurenIndex=new Dictionary<int,NetzFigur>();
 readonly System.Random wuerfel=new System.Random(Guid.NewGuid().GetHashCode());
 Verbindung v;Beitritt beitritt;int port,versuch;float pause,drin;long uhr;
 string fehler;bool beendet,abgelehnt;
 bool gestartet;
 int nr=1;
 string letzterLauf;long letzterLaufZeit;
 internal float Raffung=1; // nur für Proben: lässt Pausen und Fristen schneller ablaufen
 public bool Bereit{get;private set;}
 public int Selbst{get;private set;}
 public int Stand{get;private set;}
 public int LetzteNummer{get;private set;}
 public int Takt{get;private set;}
 public string Ticket{get;private set;}="";
 public string Fehler{get{return fehler;}}
 public int Versuch{get{return versuch;}}
 // War schon in der Welt und versucht gerade, zurückzukommen.
 public bool Unterbrochen{get;private set;}
 // Für die Anzeige: was die Verbindung gerade tut oder woran sie gescheitert ist. Leer, solange alles läuft.
 public string Auskunft{get{
   if(Bereit)return "";
   if(fehler!=null)return abgelehnt?fehler:Unterbrochen?"Die Verbindung zur Welt ließ sich nicht wiederherstellen.":"Die Welt ist gerade nicht erreichbar. Bitte später noch einmal versuchen.";
   if(versuch<2&&!Unterbrochen)return "Verbindung wird aufgebaut …";
   string was=Unterbrochen?"Verbindung unterbrochen. ":"Die Welt antwortet noch nicht. ";
   return was+(v==null&&pause>=1?"Neuer Versuch in "+Mathf.RoundToInt(pause)+" s.":"Neuer Versuch läuft …");
 }}
 public void TicketWegwerfen(){Ticket="";beitritt=null;}
 public NetzFigur[] Figuren{get;private set;}=new NetzFigur[0];
 public event Action<string> Meldung;

 public void Start(int weltport,string name,string rolle,string form,string ticket,int figurenId=-1,int herkunft=0,Eigenfigur gestalt=null){
   if(gestartet||beendet)return;
   gestartet=true;
   port=weltport;
   if(port<1||port>65535||string.IsNullOrEmpty(name)||!Netzklassen.Gilt(rolle)||(form!="m"&&form!="w")){fehler="Ungueltige Startwerte";return;}
   if(figurenId<0)figurenId=form=="m"?3:0;
   if(herkunft<0||herkunft>3){fehler="Ungueltige Herkunft";return;}
   if(form=="m"&&(figurenId<3||figurenId>5)||form=="w"&&(figurenId<0||figurenId>2)){fehler="Ungueltige Figurenkennung";return;}
   Beitritt b;
   if(gestalt!=null&&!gestalt.Leer&&string.IsNullOrEmpty(ticket)){
     if(gestalt.Fehler()!=null){fehler="Ungueltige Gestalt";return;}
     var g=gestalt.Kopie();g.name="";if(g.FormLeer)g.form=null; // der Name steht schon im Beitritt
     b=new BeitrittEigen{gestalt=g,antrag=Kennung()};
   }else b=string.IsNullOrEmpty(ticket)?new BeitrittNeu{antrag=Kennung()}:new Beitritt();
   b.name=name;b.form=form;b.rolle=rolle;b.ticket=ticket??"";b.figurenId=figurenId;b.herkunft=herkunft;
   if(Encoding.UTF8.GetByteCount(JsonUtility.ToJson(b))>MaxAus){fehler="Beitritt zu gross";return;}
   beitritt=b;
   Verbinden();
 }
 static string Kennung(){
   var b=new byte[32];using(var z=System.Security.Cryptography.RandomNumberGenerator.Create())z.GetBytes(b);
   return Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');
 }
 void Verbinden(){
   versuch++;pause=0;uhr=System.Diagnostics.Stopwatch.GetTimestamp();
   var n=v=new Verbindung();
   n.ws.Options.Proxy=null;
   n.aus.Enqueue(JsonUtility.ToJson(beitritt));
   n.signal.Release();
   int p=port;
   Task.Run(()=>Betrieb(n,p));
 }
 void Verloren(string grund,bool endgueltig){
   v.Trennen();v=null;
   if(Bereit){Unterbrochen=true;letzterLauf=null;letzterLaufZeit=0;}
   Bereit=false;drin=0;
   if(endgueltig||beitritt==null||versuch>=(Unterbrochen?Rueckversuche:Versuche)){fehler=grund;abgelehnt=endgueltig;beitritt=null;return;}
   // 1, 2, 4, 8, 15 … s, um ein Fünftel gestreut, damit nach einem Neustart nicht alle zugleich kommen.
   pause=Math.Min(Laengste,(float)Math.Pow(2,Math.Max(0,versuch-1)))*(.8f+.4f*(float)wuerfel.NextDouble());
 }
 // Prüfstand ohne Netz: Nachrichten bleiben im Ausgang liegen und lassen sich ansehen.
 internal void Pruefstand(int selbst){gestartet=true;Selbst=selbst;Bereit=true;v=new Verbindung();}
 internal void Pruefbild(params NetzFigur[] alle)=>Figuren=alle;
 internal bool Pruefausgang(out string s)=>v.aus.TryDequeue(out s);
 public void Ticken(){
   string s;
   // Ein langes Bild zählt höchstens eine halbe Sekunde: Solange das Spiel selbst steht, kann auch niemand antworten.
   long jetzt=System.Diagnostics.Stopwatch.GetTimestamp();
   float dt=uhr==0?0:Math.Min(.5f,(jetzt-uhr)/(float)System.Diagnostics.Stopwatch.Frequency)*Raffung;uhr=jetzt;
   for(int n=0;n<MaxProTick&&v!=null&&v.ein.Nimm(out s);n++)Verarbeiten(s);
   if(fehler!=null||beendet){Bereit=false;return;}
   if(v==null){
     if(gestartet&&(pause-=dt)<=0)Verbinden();
     return;
   }
   if(v.ende!=null){if(v.ein.Leer)Verloren(v.ende,v.abgewiesen);return;}
   if(Bereit){if((drin+=dt)>Bewaehrt)versuch=0;}
   else if((v.zeit+=dt)>Frist)Verloren("Zeitueberschreitung",false);
 }
 public bool Senden(string jsonOhneNr){
   if(jsonOhneNr==null)return false;
   string s=jsonOhneNr.Trim();
   if(!Flach(s)||s.Contains("\"nr\""))return false;
   try{
     var k=JsonUtility.FromJson<Kopf>(s);
     if(k==null||string.IsNullOrEmpty(k.typ)||k.typ=="beitritt")return false;
   }catch(ArgumentException){return false;}
   return Einreihen(s);
 }
 public bool Lauf(float x,float z,float blick){
   if(!Endlich(x)||!Endlich(z)||!Endlich(blick))return false;
   float m=Mathf.Sqrt(x*x+z*z);
   if(m>1){x/=m;z/=m;}
   int b=Mathf.RoundToInt(Mathf.Repeat(blick,360f))%360;
   string j="{\"typ\":\"lauf\",\"x\":"+Zahl(x)+",\"z\":"+Zahl(z)+",\"blick\":"+b+"}";
   bool stop=x*x+z*z<.000001f;long jetzt=System.Diagnostics.Stopwatch.GetTimestamp();
   if(stop&&j==letzterLauf)return Bereit;
   if(!stop&&letzterLaufZeit!=0&&jetzt-letzterLaufZeit<System.Diagnostics.Stopwatch.Frequency/10)return Bereit;
   if(!Einreihen(j))return false;
   letzterLauf=j;letzterLaufZeit=jetzt;
   return true;
 }
 public void Dispose(){
   if(beendet)return;
   beendet=true;
   Bereit=false;
   if(v!=null)v.Trennen();
 }

 static bool Endlich(float v){return !float.IsNaN(v)&&!float.IsInfinity(v);}
 static string Zahl(float v){return v.ToString("0.###",CultureInfo.InvariantCulture);}
 // One flat JSON object: no nesting outside strings.
 // Eine Ebene. Erlaubt ist darin nur eine Liste aus Texten oder ganzen Zahlen (Klassen und Rollen im Gesuch der Gruppensuche).
 static bool Flach(string s){
   if(s.Length<2||s[0]!='{'||s[s.Length-1]!='}')return false;
   bool str=false,liste=false;
   for(int i=1;i<s.Length-1;i++){
     char c=s[i];
     if(str){if(c=='\\')i++;else if(c=='"')str=false;}
     else if(c=='"')str=true;
     else if(c=='['&&!liste&&s[i-1]==':')liste=true;
     else if(c==']'&&liste)liste=false;
     else if(c=='{'||c=='['||c=='}'||c==']'||liste&&c!=','&&(c<'0'||c>'9'))return false;
   }
   return !str&&!liste;
 }
 bool Einreihen(string s){
   if(!Bereit||beendet||v==null||v.ende!=null||v.aus.Count>=MaxAusgang)return false;
   string j=s.Substring(0,s.Length-1)+",\"nr\":"+nr+"}";
   if(Encoding.UTF8.GetByteCount(j)>MaxAus)return false;
   LetzteNummer=nr;nr++;
   v.aus.Enqueue(j);
   try{v.signal.Release();}catch(ObjectDisposedException){return false;}
   return true;
 }
 void Verarbeiten(string s){
   string typ;
   try{var k=JsonUtility.FromJson<Kopf>(s);typ=k==null?null:k.typ;}catch(ArgumentException){return;}
   if(string.IsNullOrEmpty(typ)||typ=="willkommen"&&Bereit)return;
   try{
     if(typ=="willkommen"){
       var w=JsonUtility.FromJson<Willkommen>(s);
       if(w==null)return;
       Selbst=w.id;Stand=w.stand;Ticket=w.ticket??"";
       nr=Math.Max(1,w.stand+1);
       Takt=0; // Nach einem Neustart zählt der Server von vorn.
       Bereit=fehler==null&&!beendet;Unterbrochen=false;drin=0;
       // Ab jetzt führt nur noch das Ticket zurück zu dieser Figur.
       if(beitritt!=null&&Ticket!="")beitritt=new Beitritt{name=beitritt.name,form=beitritt.form,rolle=beitritt.rolle,ticket=Ticket,figurenId=beitritt.figurenId,herkunft=beitritt.herkunft};
     }else if(typ=="fehler"&&!Bereit){
       var a=JsonUtility.FromJson<Absage>(s);string text=a==null||string.IsNullOrEmpty(a.text)?"Anmeldung abgelehnt":a.text;
       // Der Server hat das Ende der alten Verbindung noch nicht bemerkt.
       if(versuch>1&&text=="Figur bereits verbunden."){Verloren(text,false);return;}
       Verloren(text,true);
       Meldung?.Invoke(s);
     }else if(typ=="bild"){
       var b=JsonUtility.FromJson<Bild>(s);
       if(b==null||b.figuren==null)return;
       figurenIndex.Clear();var l=new List<NetzFigur>(b.figuren.Length);var plaetze=new Dictionary<int,int>();
       foreach(var f in b.figuren){
         if(f==null)continue;
         Netzraum.Verlege(f);
         if(plaetze.TryGetValue(f.id,out var i))l[i]=f;
         else{plaetze.Add(f.id,l.Count);l.Add(f);}
         figurenIndex[f.id]=f;
       }
       Figuren=l.ToArray();Takt=b.takt;
     }else if(typ=="wechsel"){
       var w=JsonUtility.FromJson<Wechsel>(s);if(w==null||w.takt<Takt)return;
       if(w.entfernt!=null)foreach(int id in w.entfernt)figurenIndex.Remove(id);
       if(w.neu!=null)foreach(var f in w.neu)if(f!=null){Netzraum.Verlege(f);figurenIndex[f.id]=f;}
       var liste=new List<NetzFigur>(figurenIndex.Count);var gesehen=new HashSet<int>();
       foreach(var alt in Figuren)if(alt!=null&&figurenIndex.TryGetValue(alt.id,out var aktuell)&&gesehen.Add(alt.id))liste.Add(aktuell);
       if(w.neu!=null)foreach(var f in w.neu)if(f!=null&&figurenIndex.TryGetValue(f.id,out var aktuell)&&gesehen.Add(f.id))liste.Add(aktuell);
       Figuren=liste.ToArray();
       // Takt tracks movement packets only: a same-timestamp takt remains valid.
     }else if(typ=="takt"){
       var t=JsonUtility.FromJson<Takte>(s);
       if(t==null||t.werte==null||t.werte.Length%6!=0||t.takt<=Takt)return;
       var w=t.werte;
       for(int i=0;i<w.Length;i+=6){
         if(!figurenIndex.TryGetValue(w[i],out var f))continue;
         f.x=w[i+1]/100f;f.z=w[i+2]/100f;f.blick=w[i+3];f.hp=w[i+4];Netzraum.Verlege(f);
         if((uint)w[i+5]<(uint)Aktionen.Length)f.aktion=Aktionen[w[i+5]];
       }
       Takt=t.takt;
     }else if(typ=="ticket"||typ=="ticketBild"||!s.Contains("\"ticket\"")){ // sonst ist „ticket“ der Zugang zum Weltkonto und bleibt hier
       var m=Meldung;
       if(m!=null)m(s);
     }
   }catch(ArgumentException){}
   catch(Exception e){Debug.LogException(e);}
 }
 // Läuft im Hintergrund und kennt nur seinen eigenen Versuch.
 static async Task Betrieb(Verbindung v,int port){
   var ct=v.abbruch.Token;
   try{
     await v.ws.ConnectAsync(new Uri("ws://127.0.0.1:"+port+"/welt"),ct).ConfigureAwait(false);
     var a=Schreiben(v,ct);
     var b=Lesen(v,ct);
     await Task.WhenAny(a,b).ConfigureAwait(false);
     v.Ende("Verbindung beendet");
     v.Trennen();
     await Task.WhenAll(a,b).ConfigureAwait(false);
   }catch(OperationCanceledException){v.Ende("Zeitueberschreitung");}
   catch(Exception e){v.Ende(e.Message);}
   finally{
     try{v.ws.Abort();}catch(Exception){}
     v.ws.Dispose();
     v.abbruch.Dispose();
     v.signal.Dispose();
   }
 }
 static async Task Schreiben(Verbindung v,CancellationToken ct){
   try{
     while(true){
       await v.signal.WaitAsync(ct).ConfigureAwait(false);
       string j;
       while(v.aus.TryDequeue(out j)){
         var bytes=Encoding.UTF8.GetBytes(j);
         using(var f=CancellationTokenSource.CreateLinkedTokenSource(ct)){
           f.CancelAfter(Sendefrist);
           await v.ws.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,f.Token).ConfigureAwait(false);
         }
       }
     }
   }catch(OperationCanceledException){v.Ende("Zeitueberschreitung");}
   catch(Exception e){v.Ende(e.Message);}
 }
 static async Task Lesen(Verbindung v,CancellationToken ct){
   var puf=new byte[8192];
   var ms=new MemoryStream();
   try{
     while(true){
       var r=await v.ws.ReceiveAsync(new ArraySegment<byte>(puf),ct).ConfigureAwait(false);
       if(r.MessageType==WebSocketMessageType.Close){
         // 1008: gesperrt, Welt voll oder Regel verletzt. Dann nicht weiter anklopfen.
         v.abgewiesen=v.ws.CloseStatus==WebSocketCloseStatus.PolicyViolation;
         string warum=v.ws.CloseStatusDescription;
         v.Ende(v.abgewiesen&&!string.IsNullOrEmpty(warum)?warum:"Verbindung geschlossen");return;
       }
       if(r.MessageType!=WebSocketMessageType.Text){v.Ende("Binaernachricht");return;}
       if(ms.Length+r.Count>MaxEin){v.Ende("Nachricht zu gross");return;}
       ms.Write(puf,0,r.Count);
       if(!r.EndOfMessage)continue;
       string s=Encoding.UTF8.GetString(ms.GetBuffer(),0,(int)ms.Length);
       ms.SetLength(0);
       // Nichts still weglassen: Ist zu viel aufgestaut, neu verbinden. Dann schickt der Server den ganzen Stand (O166).
       if(!v.ein.Dazu(s)){v.Ende("Zu viel aufgestaut");return;}
     }
   }catch(OperationCanceledException){v.Ende("Abbruch");}
   catch(Exception e){v.Ende(e.Message);}
 }
}
}
