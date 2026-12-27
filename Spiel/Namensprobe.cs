using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;
namespace Aschflut {
// Vorgeschaltete Leitung zum Server: die Verbindung steht erst nach verzugMs, bei stumm kommt danach keine Antwort mehr durch.
sealed class Namensbremse:IDisposable {
 readonly TcpListener ohr=new(IPAddress.Loopback,0);readonly int ziel,verzugMs;TcpClient a,b;volatile bool ende;public volatile bool stumm;
 public int Port=>((IPEndPoint)ohr.LocalEndpoint).Port;
 public Namensbremse(int ziel,int verzugMs){this.ziel=ziel;this.verzugMs=verzugMs;ohr.Start();_=Task.Run(Lauf);}
 async Task Lauf(){try{a=await ohr.AcceptTcpClientAsync();await Task.Delay(verzugMs);if(ende)return;b=new TcpClient();await b.ConnectAsync(IPAddress.Loopback,ziel);_=Task.Run(()=>Leite(a,b,false));await Leite(b,a,true);}catch(Exception e) when(e is SocketException||e is ObjectDisposedException||e is System.IO.IOException||e is InvalidOperationException){}}
 async Task Leite(TcpClient von,TcpClient nach,bool antwort){try{var p=new byte[4096];int n;var q=von.GetStream();var z=nach.GetStream();while((n=await q.ReadAsync(p,0,p.Length))>0)if(!antwort||!stumm)await z.WriteAsync(p,0,n);}catch(Exception e) when(e is ObjectDisposedException||e is System.IO.IOException||e is InvalidOperationException){}}
 public void Dispose(){ende=true;ohr.Stop();a?.Close();b?.Close();}
}
// --namensprobe: Namensauskunft gegen einen lokalen Server (--weltstart --weltport). Mit --ohnedienst: dort antwortet niemand.
public partial class Ablauf {
 IEnumerator Namensprobe(){
  Bereit();Check(NetzTitelFreigegeben(),"Weltzugang");int port=int.Parse(Arg("--weltport"));bool ohne=Flag("--ohnedienst");
  foreach(var n in new[]{"Vesper","pip"}){Check(Eigenfigur.NameFehler(n)!=null,"Neu gesperrt "+n);Check(new Eigenfigur{version=Eigenfigur.Version,name=n}.Fehler()==null,"Alter Stand bleibt gültig "+n);}
  IEnumerator Warte(Namensfrage q,string name){float ab=Time.realtimeSinceStartup;do{q.Tick(name,Time.realtimeSinceStartup);yield return null;}while(q.stand==Namensfrage.Stand.Wartet&&Time.realtimeSinceStartup-ab<20);Log($"Namensprobe | {name}: {q.stand} {q.grund} {(q.stand==Namensfrage.Stand.Unbekannt?q.Ursache+" nach "+(Time.realtimeSinceStartup-ab).ToString("0.0")+" s":"")}");}
  var f=new Namensfrage(port);
  if(!ohne){
   // Voller Rechner: die Verbindung braucht 7,4 s. Eine Frage muss reichen, der Spieler liest so lange „Name wird geprüft …“.
   using(var bremse=new Namensbremse(port,7400)){
    var lahm=new Namensfrage(bremse.Port);float seit=Time.realtimeSinceStartup;while(Time.realtimeSinceStartup-seit<6.5f){lahm.Tick("Mirane",Time.realtimeSinceStartup);yield return null;}
    Check(NameAuskunft(lahm)=="Name wird geprüft …","Hinweis beim Verbinden: "+NameAuskunft(lahm));
    yield return Warte(lahm,"Mirane");Check(lahm.stand==Namensfrage.Stand.Frei&&lahm.Fragen==1,"Langsame Verbindung, frei nach einer Frage: "+lahm.stand+" "+lahm.Fragen);
    // Steht die Verbindung, bleibt es bei 5 s je Antwort.
    bremse.stumm=true;seit=Time.realtimeSinceStartup;yield return Warte(lahm,"Miran");seit=Time.realtimeSinceStartup-seit;Check(lahm.stand==Namensfrage.Stand.Unbekannt&&lahm.Fragen==2&&seit>4.5f&&seit<9,"Stumme Leitung nach 5 s: "+lahm.stand+" "+lahm.Fragen+" "+seit.ToString("0.0")+" s");lahm.Dispose();
   }
   // Schnelles Tippen stellt nur eine Frage, und die gilt dem letzten Text.
   foreach(var teil in new[]{"Mi","Mir","Mira","Miran"}){f.Tick(teil,Time.realtimeSinceStartup);yield return null;}
   yield return Warte(f,"Mirane");Check(f.stand==Namensfrage.Stand.Frei&&f.Fragen==1,"Frei nach einer Frage: "+f.stand+" "+f.Fragen);
   var l=new Weltleitung();l.Start(port,"Mirane","magie","w","",0,1);float ab=Time.realtimeSinceStartup;while(!l.Bereit&&l.Fehler==null&&Time.realtimeSinceStartup-ab<60){l.Ticken();yield return null;}Check(l.Bereit,"Beitritt "+l.Fehler);
   yield return Warte(f,"Miran");yield return Warte(f,"Mirane");Check(f.stand==Namensfrage.Stand.Belegt&&!string.IsNullOrEmpty(f.grund),"Vergeben");
   yield return Warte(f,"Admin7");Check(f.stand==Namensfrage.Stand.Belegt,"Sperrliste");
   for(int i=0;i<58;i++){yield return Warte(f,"Probe"+(char)('a'+i/26)+(char)('a'+i%26));Check(f.stand==Namensfrage.Stand.Frei,"Frage "+i+" über die Grenze je Verbindung hinaus: "+f.stand);}
   l.Dispose();
   // Anmeldeseite: Absage des Servers nennt den Grund und führt zurück zum Namen
   ZumTitel();yield return null;NetzTitelOeffnen();netzTitelName="Mirane";for(int i=0;i<40;i++){NameFragen(netzTitelName);yield return new WaitForSecondsRealtime(.05f);}
   Bildgang(1/30f);Foto("anmeldung-vergeben",bQA,hQA);netzTitelMerken=false;Check(NetzTitelStart(),"Beitritt gestellt");ab=Time.realtimeSinceStartup;while(netzTitelLeitung!=null&&Time.realtimeSinceStartup-ab<12){NetzTitelTick();yield return null;}
   Log("Namensprobe | Absage: "+netzTitelInfo);Check(netzTitelInfo.Contains("vergeben")&&netzTitelName=="Mirane"&&netzTitelTippt,"Zurück zum Namen: "+netzTitelInfo);titelUntermenu=0;NameFrageEnde();
  }else{yield return Warte(f,"Mirane");Check(f.stand==Namensfrage.Stand.Unbekannt,"Ohne Dienst: "+f.stand);}
  f.Dispose();
  // Namensschritt der Erstellung
  er=new Erstellentwurf{schritt=8,weit=9};er.g.name=ohne?"Lina":"Mirane";ErSichern();ErBeginne();yield return ErWarte();
  float bis=Time.realtimeSinceStartup+(ohne?9:3);while(Time.realtimeSinceStartup<bis)yield return ErRuhig(4);Foto(ohne?"erstellung-ohne-dienst":"erstellung-vergeben",bQA,hQA);
  Check(namensfrage!=null&&namensfrage.stand==(ohne?Namensfrage.Stand.Unbekannt:Namensfrage.Stand.Belegt),"Erstellung: "+namensfrage?.stand);Check(ErGrund()==null,"Eigene Reise bleibt möglich");
  if(!ohne){er.g.name="Lina";ErGeaendert();bis=Time.realtimeSinceStartup+3;while(Time.realtimeSinceStartup<bis)yield return ErRuhig(4);Foto("erstellung-frei",bQA,hQA);Check(namensfrage.stand==Namensfrage.Stand.Frei,"Lina frei");}
  NameFrageEnde();Log("Namensprobe OK");Application.Quit(0);
 }
}
}
