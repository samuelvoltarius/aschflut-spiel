using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// O178: Der normale Start. Direct3D 11 und Raytracing aus sind der Standard, Raytracing gibt es nur nach eigener Wahl.
// Jeder Lauf legt eine Marke an und räumt sie beim ordentlichen Ende weg. Bleibt sie liegen, ist er abgestürzt.
static class Laufmarke {
 static string eigene;
 static string Ordner=>Path.Combine(Ablauf.DatenOrdner,"Laeufe");
 // true: Ein früherer Lauf wurde nicht ordentlich beendet. Marken noch laufender Spiele zählen nicht.
 public static bool Anlegen(){
  bool absturz=false;
  try{
   Directory.CreateDirectory(Ordner);
   foreach(var q in Directory.GetFiles(Ordner,"lauf-*.txt")){
    if(int.TryParse(Path.GetFileNameWithoutExtension(q).Substring(5),out int nr)&&Laeuft(nr))continue;
    absturz=true;Ablauf.Log("Startweg · letzter Lauf nicht beendet: "+File.ReadAllText(q).Trim());File.Delete(q);
   }
   using var ich=Process.GetCurrentProcess();eigene=Path.Combine(Ordner,"lauf-"+ich.Id+".txt");
   File.WriteAllText(eigene,DateTime.Now.ToString("s")+" "+Application.version+" "+SystemInfo.graphicsDeviceType);
   Application.quitting-=Ende;Application.quitting+=Ende;
  }catch(Exception e){Ablauf.Log("Startweg · Laufmarke: "+e.Message);}
  return absturz;
 }
 static bool Laeuft(int nr){
  try{using var ich=Process.GetCurrentProcess();if(nr==ich.Id)return false;using var p=Process.GetProcessById(nr);return !p.HasExited&&p.ProcessName==ich.ProcessName;}
  catch(ArgumentException){return false;}catch(Exception){return true;} // nicht feststellbar: nicht als Absturz werten
 }
 public static void Ende(){try{if(eigene!=null)File.Delete(eigene);eigene=null;}catch(Exception e){Ablauf.Log("Startweg · Laufmarke: "+e.Message);}}
}
public partial class Ablauf {
 [DllImport("user32.dll")] static extern void DisableProcessWindowsGhosting();
 // Prüfordner für den echten Startweg: kein Prüfmodus, aber eigene Spielstände und keine Änderung an den Einstellungen.
 public static string Startweg=>Arg("--startwegprobe");
 public static string DatenOrdner=>Startweg??Application.persistentDataPath;

 // ------------------------------------------------ Raytracing nur auf Wunsch
 // Eigener Schlüssel: Der alte Wert „DXR“ stand ohne Zutun auf 1 und wird deshalb nicht mehr gelesen.
 const string StrahlenSchluessel="RaytracingGewaehlt",NeustartMarke="--raytracing-neustart";
 [NonSerialized] bool strahlenWunsch,sicherStart,startwegNeu;
 static bool Dx12=>SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D12;
 // Gesperrt, bis der Absturz mit Direct3D 12 behoben ist (O178, OV191: 4 von 4 Läufen, auch ohne Raytracing). Zum Prüfen: --raytracing-erproben
 static bool StrahlenGesperrt=>!Test&&!Flag("--raytracing-erproben")&&!Flag("--startweg-strahlen");
 bool StrahlenWaehlbar=>!StrahlenGesperrt&&(Spiegel.Moeglich||!Test&&!Dx12&&!Flag("--ohne-rtx"));
 string StrahlenText=>StrahlenGesperrt?"Raytracing folgt":strahlen?"Raytracing an":strahlenWunsch&&!Test?"Raytracing ab Neustart":"Raytracing aus";
 // Aus Awake, bevor etwas geladen wird
 void StartwegBeginn(){
  if(Test)return;
  try{DisableProcessWindowsGhosting();}catch(Exception e){Log("Startweg · "+e.Message);} // sonst legt Windows beim Laden ein weißes Bild über das Fenster
  sicherStart=Laufmarke.Anlegen();
  strahlenWunsch=Flag("--startweg-strahlen")||Startweg==null&&PlayerPrefs.GetInt(StrahlenSchluessel,0)==1;
  if(sicherStart)StrahlenMerken(false);
  if(Flag("--ohne-rtx")||StrahlenGesperrt)strahlenWunsch=false;
  if(strahlenWunsch&&!Dx12&&!Flag(NeustartMarke)&&!Flag("-force-d3d11"))startwegNeu=NeustartDx12();
  Log("Startweg · "+SystemInfo.graphicsDeviceType+" · Raytracing "+(strahlenWunsch?"gewählt":"aus")+" · alter Wert DXR "+PlayerPrefs.GetInt("DXR",-1)+(sicherStart?" · sicherer Start":""));
 }
 // Raytracing braucht Direct3D 12, und die Wahl der Schnittstelle steht nur beim Programmstart offen.
 bool NeustartDx12(){
  try{
   using var ich=Process.GetCurrentProcess();string exe=ich.MainModule.FileName,rest="";
   for(int i=1;i<args.Length;i++)rest+="\""+args[i]+"\" ";
   Laufmarke.Ende();Process.Start(new ProcessStartInfo(exe,rest+"-force-d3d12 "+NeustartMarke){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});
   Log("Startweg · Neustart mit Direct3D 12 für Raytracing");Application.Quit();return true;
  }catch(Exception e){Log("Startweg · Neustart nicht möglich: "+e.Message);Laufmarke.Anlegen();return false;}
 }
 void StrahlenMerken(bool an){strahlenWunsch=an;if(Test||Startweg!=null)return;PlayerPrefs.SetInt(StrahlenSchluessel,an?1:0);PlayerPrefs.Save();}
 // Aus Bereit
 void StrahlenStart(){
  if(!Test)strahlen=strahlenWunsch&&!Flag("--ohne-rtx");
  strahlen&=Spiegel.Moeglich;
  if(sicherStart)film.glanz=false; // nur für diesen Lauf, siehe AnzeigeSichern
 }
 void StartwegMeldung(){
  if(sicherStart)Melde("Das Spiel wurde beim letzten Mal nicht richtig beendet. Es startet jetzt mit sicheren Einstellungen: Raytracing und Leuchteffekte sind aus.",14);
  else if(strahlenWunsch&&!strahlen&&!Test){StrahlenMerken(false);Melde("Raytracing ist auf diesem Gerät nicht verfügbar und bleibt aus.",8);}
 }

 // ------------------------------------------------ Laden mit Bild
 [NonSerialized] Action ladeTat;[NonSerialized] string ladeText;[NonSerialized] int ladeBild;[NonSerialized] bool ladeLaeuft;
 // Das Laden blockiert. Vorher steht deshalb sicher ein Bild mit Hinweis da.
 void Laden(string text,Action a){ladeText=text;ladeTat=a;ladeBild=0;}
 void LadeLauf(){
  erLadeText=ladeText;ErLadeSeite();if(++ladeBild<4)return;
  var a=ladeTat;ladeTat=null;ladeLaeuft=true;try{a();}finally{ladeLaeuft=false;}
  Messstufen.MaskeVorher=cam.cullingMask;Messstufen.LoeschenVorher=cam.clearFlags;Messstufen.Beginn();
 }
 // Gespeicherte Reisen der früheren Figuren kamen ohne Ladebild herein und ließen das Fenster stehen. Neue Reisen rufen nach Einschiffen
 // noch Fenster auf und gehen deshalb hier vorbei.
 bool ErstLadebild(Fahrt f){
  if(Test||ladeLaeuft||ort!=Ort.Wahl||f.s.spielzeit<=0)return false;
  Laden("Deine Reise geht weiter",()=>Einschiffen(f));return true;
 }

 // ------------------------------------------------ Probe: genau der Weg des Spielers
 // --startwegprobe ORDNER [--startweg-strahlen] [--startweg-sekunden 120] [--startweg-absturz] [--startweg-titel]; Start über Werkzeug/startweg.py
 [NonSerialized] int startwegFehler;
 void StartwegFehler(string m,string spur,LogType t){if(t==LogType.Exception||t==LogType.Error||t==LogType.Assert)startwegFehler++;}
 void StartwegFest(bool ok,string was){if(!ok)startwegFehler++;Log((ok?"ok":"ABWEICHUNG")+" | STARTWEG | "+was);}
 void StartwegBild(string name)=>ScreenCapture.CaptureScreenshot(Path.Combine(Startweg,name+".png"));
 IEnumerator Startwegprobe(){
  Application.runInBackground=true;Application.logMessageReceived+=StartwegFehler;
  bool strahlenSoll=Flag("--startweg-strahlen")&&!sicherStart,absturzSoll=Flag("--startweg-nach-absturz");
  for(float t=0;t<4;t+=Time.unscaledDeltaTime)yield return null;
  StartwegFest(Dx12==(strahlenSoll||Flag("-force-d3d12")),"Schnittstelle "+SystemInfo.graphicsDeviceType);
  StartwegFest(strahlen==strahlenSoll,"Raytracing "+(strahlen?"an":"aus"));
  StartwegFest(sicherStart==absturzSoll,"sicherer Start "+sicherStart);
  if(absturzSoll)StartwegFest(!film.glanz&&u.Steht("sicheren"),"Hinweis nach dem Absturz steht da");
  StartwegFest(ort==Ort.Titel&&titelStand!=null,"Titel mit Spielstand "+(titelStand!=null?TitelStandText():"keiner"));
  StartwegBild("titel");for(int i=0;i<10;i++)yield return null;
  if(Flag("--startweg-absturz")){Log("Startweg · Absturz wird nachgestellt");yield return null;Process.GetCurrentProcess().Kill();yield break;}
  if(!Flag("--startweg-titel")&&titelStand!=null){
   var uhr=Stopwatch.StartNew();Plan(TitelWeiter); // wie der Klick auf „Weiterspielen“
   bool bild=false;int warten=0;
   while(ort!=Ort.Reise&&warten++<600){if(!bild&&(ladeTat!=null||erLade!=null)&&u.Steht("die Welt wird geladen")){bild=true;StartwegBild("laden");}yield return null;}
   yield return null;StartwegFest(ort==Ort.Reise,"Welt steht nach "+(uhr.ElapsedMilliseconds/1000f).ToString("0.0")+" s");
   StartwegFest(bild,"Ladebild stand vor dem Laden da");
   if(ort==Ort.Reise)yield return StartwegDorf();
  }
  Application.logMessageReceived-=StartwegFehler;
  Log("Startweg · fertig, "+startwegFehler+" Mängel");Application.Quit(startwegFehler==0?0:12);
 }
 // --startweg-tasten: Die Figur steht, Werkzeug/altprobe.py stellt dem Testfenster Nachrichten zu und liest hier mit.
 IEnumerator StartwegTasten(int dauer){
  Log("Startweg · Tasten bereit");float ab=0;var alt=fahrt.p.ort;var uhr=Stopwatch.StartNew();double letzt=0;
  while(uhr.Elapsed.TotalSeconds<dauer){
   yield return null;if(ort!=Ort.Reise)yield break;if(fenster=="pause")fenster="";
   ab+=Time.unscaledDeltaTime;if(ab<.4f)continue;ab=0;double jetzt=uhr.Elapsed.TotalSeconds;
   Log("Startweg · Tasten "+jetzt.ToString("0.0")+" s · W "+Input.GetKey(KeyCode.W)+" · Alt "+Input.GetKey(KeyCode.LeftAlt)+" · Leer "+Input.GetKey(KeyCode.Space)+" · Tempo "+((fahrt.p.ort-alt).magnitude/(jetzt-letzt)).ToString("0.00")+" · Sprung "+fahrt.Sprung.stufe+" "+fahrt.Sprung.anzahl+" · abgefangen "+Fenstermenue.Abgefangen+" · vorn "+Application.isFocused);
   alt=fahrt.p.ort;letzt=jetzt;
  }
 }
 IEnumerator StartwegDorf(){
  int dauer=int.TryParse(Arg("--startweg-sekunden"),out int s)?s:120,bilder=0,abschnitt=0;var paar=new FrameTiming[1];double karteMax=0;float zeitAb=0,schlimm=0,gesamt=0,wende=0;var mitte=fahrt.p.ort;
  if(Flag("--startweg-tasten")){yield return StartwegTasten(dauer);yield break;}
  if(Messstufen.Stufen)yield return Messstufen.Lauf(cam,film);
  for(int i=0;i<3;i++)yield return null; // das erste Bild trägt noch die ganze Ladezeit
  StartwegBild("dorf-anfang");
  while(gesamt<dauer){
   yield return null;float dt=Time.unscaledDeltaTime;gesamt+=dt;zeitAb+=dt;bilder++;FrameTimingManager.CaptureFrameTimings();if(FrameTimingManager.GetLatestTimings(1,paar)>0)karteMax=Math.Max(karteMax,paar[0].gpuFrameTime);if(bilder>1)schlimm=Max(schlimm,dt);
   if(ort!=Ort.Reise){StartwegFest(false,"Reise verlassen: "+ort);yield break;}
   if(fenster=="pause")fenster=""; // ohne Vordergrund öffnet das Spiel sonst die Pause
   if(gesamt>wende){wende+=8;float w=gesamt*.7f;fahrt.Weg(mitte+new Vector2(Sin(w),Cos(w))*9);}
   if(zeitAb>=10){Log("Startweg · "+gesamt.ToString("0")+" s · "+(bilder/zeitAb).ToString("0")+" Bilder je s · längstes "+(schlimm*1000).ToString("0")+" ms · Karte höchstens "+karteMax.ToString("0.0")+" ms · Ort "+fahrt.p.ort+" · Fenster „"+fenster+"“");zeitAb=0;bilder=0;schlimm=0;karteMax=0;
    if(++abschnitt%4==0)StartwegBild("dorf-"+abschnitt*10);}
  }
  StartwegFest(startwegFehler==0,dauer+" s im Dorf ohne Fehler");
 }
}
}
