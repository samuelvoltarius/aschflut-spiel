using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace Aschflut {
// Fragt den Weltserver beim Tippen, ob ein Name frei ist (Notiz homepage-Format-website.md, „Name frei?“, Server/namen.py).
// Nur eine Auskunft: verbindlich ist der Beitritt. Hintergrundarbeit trägt nur Text, alles andere läuft im Bild (Tick).
public sealed class Namensfrage:IDisposable {
 public enum Stand{Still,Wartet,Frei,Belegt,Unbekannt}
 // Verbinden darf dauern (voller Rechner), wie ANMELDEFRIST in Server/dienst.py; steht die Verbindung, zählt nur noch die Antwort.
 public const float Ruhe=.3f;const int Hoechstens=55,Verbindungsfrist=15000,Frist=5000;const float Leerlauf=90,Pause=6;
 [Serializable] sealed class Frage{public string typ="namefrei",name;}
 [Serializable] sealed class Antwort{public string typ,name,grund,text;public bool frei;}
 readonly int port;ClientWebSocket ws;Task<string> lauf;CancellationTokenSource frist;int gestellt;float zuletzt,sperre=-1e9f,getippt;string text,gefragt,beantwortet;bool ende;
 public Stand stand{get;private set;}public string grund{get;private set;}
 public int Fragen{get;private set;}
 public string Ursache{get;private set;} // warum keine Auskunft kam, nur fürs Protokoll
 public Namensfrage(int port){this.port=port;}
 // Jedes Bild mit dem aktuellen, örtlich gültigen Namen aufrufen; null, wenn es nichts zu fragen gibt.
 public void Tick(string name,float zeit){
  if(ende)return;
  if(name!=text){text=name;getippt=zeit;stand=name==null?Stand.Still:Stand.Wartet;grund=null;beantwortet=null;}
  if(lauf!=null&&lauf.IsCompleted){
   string s=lauf.Status==TaskStatus.RanToCompletion?lauf.Result:null;Ursache=lauf.IsFaulted?lauf.Exception.GetBaseException().GetType().Name+": "+lauf.Exception.GetBaseException().Message:lauf.IsCanceled?"Frist abgelaufen":s??"Verbindung vom Server geschlossen";lauf=null;frist.Dispose();frist=null;zuletzt=zeit;Antwort a=null;
   if(s!=null)try{a=JsonUtility.FromJson<Antwort>(s);}catch(ArgumentException){}
   if(a==null||a.typ!="namefrei"){ // kein Dienst, älterer Server oder Fehler: ehrlich „unbekannt“, später noch einmal
    Trenne();sperre=zeit+Pause;if(gefragt==text&&text!=null)stand=Stand.Unbekannt;
   }else if(a.name==text&&gefragt==text){beantwortet=text;stand=a.frei?Stand.Frei:Stand.Belegt;grund=a.frei?null:a.grund;}
  }
  // Der Server trennt nach 120 s ohne Nachricht und nach 60 Fragen.
  if(lauf==null&&ws!=null&&(zeit-zuletzt>Leerlauf||gestellt>=Hoechstens))Trenne();
  if(lauf!=null||text==null||beantwortet==text||zeit-getippt<Ruhe||zeit<sperre)return;
  gefragt=text;gestellt++;Fragen++;
  if(ws==null){ws=new ClientWebSocket();ws.Options.Proxy=null;gestellt=1;}
  var w=ws;var uhr=frist=new CancellationTokenSource(w.State==WebSocketState.None?Verbindungsfrist:Frist);string json=JsonUtility.ToJson(new Frage{name=text});lauf=Task.Run(()=>Stelle(w,json,uhr));
 }
 async Task<string> Stelle(ClientWebSocket w,string json,CancellationTokenSource uhr){
  var ct=uhr.Token;
  if(w.State==WebSocketState.None){await w.ConnectAsync(new Uri("ws://127.0.0.1:"+port+"/welt"),ct).ConfigureAwait(false);uhr.CancelAfter(Frist);}
  await w.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(json)),WebSocketMessageType.Text,true,ct).ConfigureAwait(false);
  var puf=new byte[2048];var ms=new MemoryStream();
  while(true){
   var r=await w.ReceiveAsync(new ArraySegment<byte>(puf),ct).ConfigureAwait(false);
   if(r.MessageType!=WebSocketMessageType.Text||ms.Length+r.Count>16384)return null;
   ms.Write(puf,0,r.Count);if(r.EndOfMessage)return Encoding.UTF8.GetString(ms.GetBuffer(),0,(int)ms.Length);
  }
 }
 void Trenne(){var w=ws;ws=null;gestellt=0;if(w==null)return;try{w.Abort();}catch(ObjectDisposedException){}w.Dispose();}
 public void Dispose(){if(ende)return;ende=true;stand=Stand.Still;try{frist?.Cancel();}catch(ObjectDisposedException){}Trenne();}
}
public partial class Ablauf {
 Namensfrage namensfrage;
 // Nur mit freigegebenem Weltzugang. Ohne ihn gilt allein die örtliche Prüfung.
 Namensfrage NameFragen(string name){
  if(!NetzTitelFreigegeben())return null;namensfrage??=new Namensfrage(int.Parse(Arg("--weltport")));
  namensfrage.Tick(string.IsNullOrEmpty(name)||Eigenfigur.NameFehler(name)!=null?null:Eigenfigur.Ordne(name),Time.realtimeSinceStartup);return namensfrage;
 }
 void NameFrageEnde(){namensfrage?.Dispose();namensfrage=null;}
 static string NameAuskunft(Namensfrage f)=>f.stand==Namensfrage.Stand.Frei?"Dieser Name ist frei. Verbindlich wird er beim Betreten der Welt.":f.stand==Namensfrage.Stand.Belegt?f.grund??"Dieser Name ist schon vergeben.":f.stand==Namensfrage.Stand.Unbekannt?"Die Welt antwortet nicht. Der Name wird beim Betreten geprüft.":"Name wird geprüft …";
}
}
