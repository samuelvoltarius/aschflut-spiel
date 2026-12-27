using System;
using System.IO;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
namespace Aschflut {
public partial class Ablauf:MonoBehaviour {
 [NonSerialized]public Spiegel spiegel;
 public bool strahlen= !Flag("--ohne-rtx");
 public Film film;Glut glut;
 public Camera cam;[NonSerialized]public Beleuchtung licht;
 [NonSerialized]public Raum welt;[NonSerialized]public Gestalt bau;
 public Rollen rollen;
 public int gebiet=-1;
 public float zeit;
 public readonly Dictionary<int,Raum> archiv=new Dictionary<int,Raum>();
 // Ohne Startwert: Flag wird schon gefragt, während die statischen Felder von Ablauf noch entstehen (Klassentafel, Fahrt.TrittBau).
 static string[] argsWert;static string[] args=>argsWert??=Environment.GetCommandLineArgs();
 public static bool Flag(string key)=>Array.IndexOf(args,key)>=0;
 public static string Arg(string key,string alt=null){int i=Array.IndexOf(args,key);return i>=0&&i<args.Length-1?args[i+1]:alt;}
 public static string report=>Arg("--pruefung");
 // Schon das Flag allein schaltet den Prüfmodus: --pruefung ohne Wert darf nie echte PlayerPrefs lesen oder schreiben.
 internal static bool alsSpiel; // Messproben rechnen damit einzelne Bilder so wie im gewöhnlichen Spiel
 public static bool Test=>!alsSpiel&&Pruefstart;
 // Entscheidet, wohin gespeichert wird. Gilt auch, während alsSpiel läuft: Eine Probe darf nie echte Spielstände oder Einstellungen anfassen.
 internal static bool Pruefstart=>Flag("--pruefung")||!string.IsNullOrEmpty(report);
 public static void Log(string msg)=>Debug.Log("[Aschflut] "+msg);
 static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
 public Raum Darsteller(int id){
  bool eigen=rollen.catalogue[id].elite||id==4||id==5;
  if(!archiv.TryGetValue(id,out var r))archiv.Add(id,r=new Raum((eigen?"Wappen":"Gast")+id));
  return r;
 }
 void SetzeWelt(int i){
  Pflege.Umgebung=i+1;
  if(gebiet==i){bau.Zeige(true);licht.Szene(i==1,welt.satz.lights,i==2,i==Muehlenwelt.Id);return;}
  if(bau!=null){spiegel?.Dispose();glut?.Dispose();bau.Dispose();welt.Dispose();}
  gebiet=i;
  welt=new Raum("Welt"+i);if(i==2&&fahrt?.g!=null)welt.StrasseAnpassen(fahrt.g);bau=welt.Setze();Hafenzeile.Baue(bau);Dorfgeraet.Baue(bau,fahrt?.g);Weltstufen.Baue(bau);glut=new Glut(bau,welt.satz.fires);spiegel=new Spiegel(bau,strahlen,cam);
  licht.Szene(i==1,welt.satz.lights,i==2,i==Muehlenwelt.Id);Log("Gebiet "+i+" / "+bau.netze.Length+" Renderer");
 }
 void Blick(Vector3 at,float pitch=.93f,float yaw=.22f,float distance=23.1f){
  var delta=new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),-Mathf.Cos(yaw)*Mathf.Cos(pitch));
  cam.transform.SetPositionAndRotation(at+delta*distance,Quaternion.LookRotation(-delta));
 }
 void Awake(){
  Schlussfrist.Anmelden();Fenstermenue.Sperren();
  if(Test){Application.runInBackground=true;Application.logMessageReceived+=Fehler;}
  var obj=Daten.Gruppe("Kamera");obj.tag="MainCamera";cam=obj.AddComponent<Camera>();obj.AddComponent<AudioListener>();
  licht=new Beleuchtung(cam);film=obj.AddComponent<Film>();
  QualitySettings.vSyncCount=Test?0:1;Application.targetFrameRate=Test?150:90;
  QualitySettings.antiAliasing=2;
  rollen=Daten.Lese<Rollen>("Figuren");
  StartwegBeginn();
  Log(Application.unityVersion+" / "+SystemInfo.graphicsDeviceType+" / "+SystemInfo.graphicsDeviceName+" / DXR "+SystemInfo.supportsRayTracing+" / "+Application.version);
 }
 void Fehler(string m,string trace,LogType tp){
  if(tp!=LogType.Exception&&tp!=LogType.Error&&tp!=LogType.Assert)return;
  Application.logMessageReceived-=Fehler;Debug.LogError("[Aschflut] Prüffehler "+m+"\n"+trace);Application.Quit(11);
 }
 void OnDestroy(){NahblickAbmelden();try{Abbauen();}finally{Schlussfrist.Stellen();}}
 void Abbauen(){ReiseBilderEnde();NetzTitelAbbrechen(false);if(entscheidung>0)BildZurueck();Abtrocknen();atelierFunken?.Dispose();if(fahrt!=null)ReiseSchluss();Einstellen();u?.Dispose();ton?.Dispose();
  Application.logMessageReceived-=Fehler;if(saal!=null)saal.Dispose();else spiegel?.Dispose();held?.Dispose();glut?.Dispose();licht?.Dispose();welt?.Dispose();foreach(var r in archiv.Values)r.Dispose();
 }
 // O48: Unity berechnet verformte Netze (Körper, Kopf, Haar, Kleid) nur einmal je Bild. Nimmt eine Probe mehrere Schritte
 // im selben Bild auf, blieben sie stehen und starre Teile wie Hut und Werkzeug liefen weiter (gemessen: 57 mm).
 bool hautAlt;
 void HautFrisch(){foreach(var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))if(r.forceMatrixRecalculationPerRender==hautAlt)r.forceMatrixRecalculationPerRender=!hautAlt;}
 void Foto(string name,int w=1280,int h=800,string ziel=null){
  var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,2);
  var was=RenderTexture.active;var alt=cam.targetTexture;
  Texture2D pic=null;
  try{
   cam.targetTexture=target;if(Test){hain?.Sicht(cam);HautFrisch();}cam.Render();
   pic=new Texture2D(w,h,TextureFormat.RGB24,false,false);
   RenderTexture.active=target;pic.ReadPixels(new Rect(0,0,w,h),0,0);pic.Apply();
   string ordner=ziel??report;
   Directory.CreateDirectory(ordner);bool jpg=name.EndsWith(".jpg");File.WriteAllBytes(Path.Combine(ordner,jpg?name:name+".png"),jpg?pic.EncodeToJPG(94):pic.EncodeToPNG());
   Log("Bild "+name);
  }finally{if(pic)Destroy(pic);cam.targetTexture=alt;RenderTexture.active=was;RenderTexture.ReleaseTemporary(target);}
 }
 void Start(){
  if(Test){StartCoroutine(Pruefen());return;}
  if(startwegNeu)return;Bereit();if(Startweg!=null)StartCoroutine(Startwegprobe());
  if(Flag("--weltprobe"))WeltprobeStart();
 }
 void Zentrum(int i){
  var p=i==0?new Vector3(0,1.94f,-16.48f):new Vector3(-26,2.74f,-18f);
  Blick(p,.93f,.22f,23.1f);bau.Sicht(p,cam.transform.position,i==1,k=>false,false,.05f,zeit);licht.Tick(zeit,p);spiegel.Tick();
 }
 void Update(){if(!Test&&!startwegNeu)Rahmen(Mathf.Min(Time.unscaledDeltaTime,.095f),Screen.width,Screen.height);}
 IEnumerator Pruefen(){
  yield return null;
  if(Flag("--erstellorte")){yield return Erstellorte();yield break;}
  if(Flag("--backprobe")){yield return Backprobe();yield break;}
  if(Flag("--hoehenprobe")){yield return Hoehenprobe();yield break;}
  if(Flag("--netzgestaltprobe")){yield return Netzgestaltprobe();yield break;}
  if(Flag("--aushangprobe")){yield return Aushangprobe();yield break;}
  if(Flag("--geschichtsprobe")){yield return Geschichtsprobe();yield break;}
  if(Flag("--netzdorfprobe")){yield return Netzdorflauf();yield break;}
  if(Flag("--namensprobe")){yield return Namensprobe();yield break;}
  if(Flag("--neuermannprobe")){yield return Neuermannprobe();yield break;}
  if(Flag("--schubkarrenprobe")){yield return Schubkarrenprobe();yield break;}
  if(Flag("--dorfgestaltprobe")){yield return Dorfgestaltprobe();yield break;}
  if(Flag("--charakterprobe")){yield return Charakterprobe();yield break;}
  if(Flag("--formmassprobe")){yield return Formmassprobe();yield break;}
  if(Flag("--jagdbankprobe")){yield return JagdbankProbe();yield break;}
  if(Flag("--passpunkte")){yield return Passpunkte();yield break;}
  if(Flag("--nahtsitz")){yield return Nahtsitz();yield break;}
  if(Flag("--hausprobe")){yield return Hausprobe();yield break;}
  if(Flag("--menschenprobe")){yield return Menschenprobe();yield break;}
  foreach(var teil in "--stoerungsprobe-1 --stoerungsprobe-2 --stoerungsprobe-3 --stoerungsprobe-4 --stoerungsprobe-5 --stoerungsprobe-6 --stoerungsprobe-7 --stoerungsprobe-8 --stoerungsprobe-9 --stoerungsprobe-10 --stoerungsprobe-11 --stoerungsprobe-12 --stoerungsprobe-13 --stoerungsprobe-14 --stoerungsprobe-15 --stoerungsprobe-16".Split(' '))if(Flag(teil)){yield return Stoerungsprobe(int.Parse(teil.Substring(17)));yield break;}
  if(Flag("--reiseprobe")){yield return Reiseprobe();yield break;}
  if(Flag("--wagenprobe")){yield return Wagenprobe();yield break;}
  if(Flag("--netzpostprobe")){yield return Netzpostprobe();yield break;}
  if(Flag("--postprobe")){yield return Postprobe();yield break;}
  if(Flag("--ruderprobe")){yield return Ruderprobe();yield break;}
  if(Flag("--beilprobe")){yield return Beilprobe();yield break;}
  if(Flag("--seidenprobe")){yield return Seidenprobe();yield break;}
  if(Flag("--langsambildprobe")){yield return Langsambildprobe();yield break;}
  if(Flag("--miederprobe")){yield return Miederprobe();yield break;}
  if(Flag("--bewegungsvergleich")){yield return Bewegungsvergleich();yield break;}
  if(Flag("--hutsitz")){yield return Hutsitzprobe();yield break;}
  if(Flag("--hutprobe")){yield return Hutprobe();yield break;}
  if(Flag("--abzeichenprobe")){yield return Abzeichenprobe();yield break;}
  if(Flag("--zunftprobe")){yield return Zunftprobe();yield break;}
  if(Flag("--formplatzprobe")){Formplatzprobe();yield break;}
  if(Flag("--figurzeitmannprobe")){yield return Figurzeitprobe(true);yield break;}
  if(Flag("--bildzeitprobe")){yield return Bildzeitprobe();yield break;}
  if(Flag("--figurzeitprobe")){yield return Figurzeitprobe();yield break;}
  if(Flag("--netzkoerperprobe")){yield return Netzkoerperprobe();yield break;}
  if(Flag("--sammelablage")){yield return Sammelablage();yield break;}
  if(Flag("--feuerprobe")){yield return Feuerprobe();yield break;}
  if(Flag("--puppenprobe")){yield return Puppenprobe();yield break;}
  if(Flag("--gewandlochprobe")){yield return Gewandlochprobe();yield break;}
  if(Flag("--bestandsprobe")){yield return Bestandsprobe();yield break;}
  if(Flag("--sammelprobe")){yield return Sammelprobe();yield break;}
  if(Flag("--dorfgruppenprobe")){yield return Dorfgruppenprobe();yield break;}
  if(Flag("--engezeitenprobe")){yield return Engezeitenprobe();yield break;}if(Flag("--engpassprobe")){yield return Engpassprobe();yield break;}
  if(Flag("--sperrbilder")){yield return Sperrbilder();yield break;}
  if(Flag("--ausbilderprobe")){yield return Ausbilderprobe();yield break;}if(Flag("--koerperprobe")){yield return Koerperprobe();yield break;}if(Flag("--sperrprobe")){yield return Sperrprobe();yield break;}
  if(Flag("--dorfprobe")){yield return Dorfprobe();yield break;}
  if(Flag("--kettenprobe")){yield return Kettenprobe(false);yield break;}
  if(Flag("--zeidelprobe")){yield return Zeidelprobe();yield break;}
  if(Flag("--kettenbilder")){yield return Kettenbilder();yield break;}
  if(Flag("--kettenspielerprobe")){yield return Kettenprobe(false,true);yield break;}
  if(Flag("--kettenlehre")){yield return Kettenlehre();yield break;}
  if(Flag("--kettenlehrbild")){yield return Kettenlehrbild();yield break;}
  if(Flag("--kettenschaden")){yield return Kettenschaden();yield break;}
  if(Flag("--kettenfernprobe")){yield return Kettenfernprobe();yield break;}
  if(Flag("--kettenfenster")){yield return Kettenfenster();yield break;}
  if(Flag("--kettenjahr")){yield return Kettenjahr();yield break;}if(Flag("--spitzenprobe")){yield return Spitzenprobe();yield break;}if(Flag("--maeuseprobe")){yield return Maeuseprobe();yield break;}
  if(Flag("--kettenregenprobe")){yield return Kettenprobe(true);yield break;}
  if(Flag("--rufprobe")){yield return Rufprobe();yield break;}
  if(Flag("--auftragsbuchprobe")){yield return Auftragsbuchprobe();yield break;}
  if(Flag("--erinnerungsprobe")){yield return Erinnerungsprobe();yield break;}
  if(Flag("--herkunftsreiseprobe")){yield return Herkunftsreiseprobe();yield break;}
  if(Flag("--bodenprobe")){yield return Bodenprobe();yield break;}
  if(Flag("--karstprobe")){yield return Karstprobe();yield break;}
  if(Flag("--sichtfahrt")){yield return Sichtfahrt();yield break;}
  if(Flag("--dingprobe")){yield return Dingprobe();yield break;}
  if(Flag("--dorfgeraetprobe")){yield return Dorfgeraetprobe();yield break;}
  if(Flag("--figurnetze")){yield return Figurnetze();yield break;}
  if(Flag("--kostenprobe")){yield return Kostenprobe();yield break;}
  if(Flag("--grafikprobe")){yield return Grafikprobe();yield break;}
  if(Flag("--umzugsprobe")){yield return Umzugsprobe();yield break;}
  if(Flag("--ornamentprobe")){yield return Ornamentprobe();yield break;}
  if(Flag("--lueckenprobe")){yield return Lueckenprobe();yield break;}
  if(Flag("--arbeitsprobe")){yield return Arbeitsprobe();yield break;}
  if(Flag("--szenenorte")){yield return Szenenorte();yield break;}
  if(Flag("--vorspannprobe")){yield return Vorspannprobe();yield break;}
  if(Flag("--szenentempo")){yield return Szenentempo();yield break;}
  if(Flag("--szenenfilm")){yield return Szenenfilm();yield break;}
  if(Flag("--szenenbilder")){yield return Szenenbilder();yield break;}
  if(Flag("--szenenposen")){yield return Szenenposen();yield break;}
  if(Flag("--oberflaechenprobe")){yield return Oberflaechenprobe();yield break;}
  if(Flag("--hilfeprobe")){yield return Hilfeprobe();yield break;}
  if(Flag("--muehlennetzprobe")){yield return Muehlennetzprobe();yield break;}
  if(Flag("--klassenfensterprobe")){yield return Klassenfensterprobe();yield break;}
  if(Flag("--einstiegprobe")){yield return Einstiegprobe();yield break;}
  if(Flag("--befreiprobe")){yield return Befreiprobe();yield break;}
  if(Flag("--endprobe")){yield return Endprobe();yield break;}
  if(Flag("--trittfestprobe")){yield return Trittfestprobe();yield break;}
  if(Flag("--klangprobe")){yield return Klangprobe();yield break;}
  if(Flag("--gangprobe")){yield return Gangprobe();yield break;}
  if(Flag("--sprungprobe")){yield return SprungProbe();yield break;}
  if(Flag("--kampfprobe")){yield return Kampfprobe();yield break;}
  if(Flag("--fortschrittprobe")){yield return Fortschrittprobe();yield break;}
  if(Flag("--haltbarkeitsprobe")){yield return Haltbarkeitsprobe();yield break;}
  if(Flag("--dorfdienstprobe")){yield return Dorfdienstprobe();yield break;}
  if(Flag("--stufenprobe")){yield return Stufenprobe();yield break;}
  if(Flag("--altstandprobe")){yield return Altstandprobe();yield break;}
  if(Flag("--muehlenprobe")){yield return Muehlenprobe();yield break;}
  if(Flag("--rollenkampfprobe")){yield return Rollenkampfprobe();yield break;}
  if(Flag("--flutrufersimulation")){yield return Flutrufersimulation();yield break;}
  if(Flag("--flutruferprobe")){yield return Flutruferprobe();yield break;}
  if(Flag("--aufstiegfilm")){yield return Aufstiegfilm();yield break;}
  if(Flag("--beinprobe")){yield return Beinprobe();yield break;}
  if(Flag("--schattenklingeprobe")){yield return Schattenklingeprobe();yield break;}
  if(Flag("--tankmessung")){yield return Tankmessung();yield break;}
  if(Flag("--rockprobe")){yield return Rockprobe();yield break;}
  if(Flag("--klassenfilm")){yield return Klassenfilm();yield break;}
  if(Flag("--klassensimulation")){yield return Klassensimulation();yield break;}
  if(Flag("--waffenzustandprobe")){yield return Waffenzustandprobe();yield break;}
  if(Flag("--huellenprobe")){yield return Huellenprobe();yield break;}
  if(Flag("--klassenwaffenprobe")){yield return Klassenwaffenprobe();yield break;}
  if(Flag("--spielmannprobe")){yield return Spielmannprobe();yield break;}
  if(Flag("--glockenhueterprobe")){yield return Glockenhueterprobe();yield break;}
  if(Flag("--klassenprobe")){yield return Klassenprobe();yield break;}
  if(Flag("--wildhueterprobe")){yield return Wildhueterprobe();yield break;}
  if(Flag("--tierfangprobe")){yield return Tierfangprobe();yield break;}
  if(Flag("--jagdlebenprobe")){yield return Jagdlebenprobe();yield break;}
  if(Flag("--hausbauprobe")){yield return Hausbauprobe();yield break;}
  if(Flag("--gegnerprobe")){yield return Gegnerprobe();yield break;}
  if(Flag("--schmiedeton")){yield return Schmiedetonprobe();yield break;}
  if(Flag("--ausdruckprobe")){yield return Ausdruckprobe();yield break;}
  if(Flag("--brandstoffprobe")){yield return Brandstoffprobe();yield break;}
  if(Flag("--beuteprobe")){yield return Beuteprobe();yield break;}
  if(Flag("--tierspurprobe")){yield return Tierspurprobe();yield break;}
  if(Flag("--haltungsprobe")){yield return Haltungsprobe();Application.Quit(0);yield break;}
  if(Flag("--bandlauf")){yield return Bandlauf();yield break;}
  if(Flag("--bahnprobe")){yield return Bahnprobe();yield break;}
  if(Flag("--bandmessung")){yield return Bandmessung();yield break;}
  if(Flag("--stoffrandprobe")){yield return Stoffrandprobe();yield break;}
  if(Flag("--wildprobe")){yield return Wildprobe();Application.Quit(0);yield break;}
  if(Flag("--normaljagd")){yield return Normaljagd();yield break;}
  if(Flag("--werkprobe")){yield return Werkprobe();yield break;}
  if(Flag("--auftragsprobe")){yield return Auftragsprobe();yield break;}
  if(Flag("--matschprobe")){yield return Matschprobe();yield break;}
  if(Flag("--wetterwahlprobe")){yield return Wetterwahlprobe();yield break;}
  if(Flag("--rauchprobe")){yield return Rauchprobe();yield break;}
  if(Flag("--schmiedflickprobe")){yield return Schmiedeflickprobe();yield break;}
  if(Flag("--schneiderprobe")){yield return Schneiderprobe();yield break;}
  if(Flag("--uhrprobe")){yield return Uhrprobe();yield break;}
  if(Flag("--splitterlichtprobe")){yield return Splitterlichtprobe();yield break;}
  if(Flag("--hochwasserprobe")){yield return Hochwasserprobe();yield break;}
  if(Flag("--glockenprobe")){yield return Glockenprobe();yield break;}
  if(Flag("--kamerastellenprobe")){yield return Kamerastellenprobe();yield break;}
  if(Flag("--passbild")){yield return Passbild();yield break;}
  if(Flag("--taktprobe")){yield return Taktprobe();yield break;}
  if(Flag("--bildprobe")){yield return Bildprobe();yield break;}
  if(Flag("--reiseklick")){yield return Reiseklick();yield break;}
  if(Flag("--spielbild")){yield return Spielbild();yield break;}
  if(Flag("--zeichenprobe")){yield return Zeichenprobe();yield break;}
  if(Flag("--feldprobe")){yield return Feldprobe();yield break;}
  if(Flag("--ratsprobe")){yield return Ratsprobe();yield break;}
  if(Flag("--fundprobe")){yield return Fundprobe();yield break;}
  if(Flag("--wegetest")){yield return Wegetest();yield break;}
  if(Flag("--trittprobe")){yield return Trittprobe();yield break;}
  if(Flag("--tropfenprobe")){yield return Tropfenprobe();yield break;}
  if(Flag("--wolkenprobe")){yield return Wolkenprobe();yield break;}
  if(Flag("--wetterfensterprobe")){yield return Wetterfensterprobe();yield break;}
  if(Flag("--wetterprobe")){yield return Wetterprobe();yield break;}
  if(Flag("--krafttest")){yield return KraftTest();yield break;}
  if(Flag("--sprechprobe")){yield return Sprechprobe();yield break;}
  if(Flag("--mimikprobe")){yield return Mimikprobe();yield break;}
  if(Flag("--lastprobe")){yield return Lastprobe();yield break;}
  if(Flag("--kammprobe")){yield return Bogenprobe();yield break;}
  if(Flag("--haarbrand")){yield return Frisurbrand();yield break;}
  if(Flag("--laborstand")){yield return SchrankProbe();yield break;}
   if(Flag("--rutschprobe")){yield return Rutschprobe();yield break;}
  if(Flag("--dehnprobe")){yield return Dehnprobe();yield break;}
  if(Flag("--saumprobe")){yield return Saumprobe();yield break;}
  if(Flag("--nachlauf")){yield return Nachlaufprobe();yield break;}
  if(Flag("--hautprobe")){yield return Hautprobe();yield break;}
  if(Flag("--alarmprobe")){yield return Alarmprobe();yield break;}
  if(Flag("--vollbrand")){yield return Stoffbrand();yield break;}
  if(Flag("--trennprobe")){yield return Trennprobe();yield break;}
  if(Flag("--tuellprobe")){yield return Tuellprobe();yield break;}
  if(Flag("--punktprobe")){yield return Stoffpixelprobe();yield break;}
  if(Flag("--brandprobe")){yield return Brandprobe();yield break;}
  if(Flag("--stofflebenprobe")){yield return Stofflebenprobe();yield break;}
  if(Flag("--figurprobe")){yield return Figurprobe();yield break;}
  if(Flag("--umkleideprobe")){yield return Umkleideprobe();yield break;}
  if(Flag("--schichtprobe")){yield return Schichtprobe();yield break;}
  if(Flag("--lagerprobe")){yield return Lagerprobe();yield break;}
  if(Flag("--binden")){yield return Bindeprobe();yield break;}
  if(Flag("--stofftest")){yield return Stoffkontrolle();yield break;}
  if(Flag("--strick")){yield return Maschenprobe();yield break;}
  if(Flag("--massprobe")){yield return Massprobe();yield break;}
  if(Flag("--gastprobe")){yield return Gastprobe();yield break;}
  if(Flag("--lagen")){yield return Kleiderprobe();yield break;}
  if(Flag("--stegprobe")){yield return Stegprobe();yield break;}
  if(Flag("--schnitte")){yield return AnprobeTest();yield break;}
  if(Flag("--randprobe")){yield return Randprobe();yield break;}
  if(Flag("--brillentest")){yield return Brillenprobe();yield break;}
  if(Flag("--filmrolle")){yield return Filmrolle();yield break;}
  if(Flag("--referenztest")){yield return Referenzprobe();yield break;}
  if(Flag("--kontakt")){yield return Handprobe();yield break;}
  if(Flag("--tuchprobe")){yield return Tuchprobe();yield break;}
  if(Flag("--labor")){yield return Laborprobe();yield break;}
  if(Flag("--stoff")){yield return Sitzprobe();yield break;}
  if(Flag("--bedienung")){yield return Bedienprobe();yield break;}
  if(Flag("--fangprobe")){yield return Fangprobe();yield break;}
  if(Flag("--fischprobe")){yield return FischProbe();yield break;}
  if(Flag("--wappenprobe")){yield return Wappenprobe();yield break;}
  if(Flag("--audit")){yield return Bestand();yield break;}
  if(Flag("--modell")){yield return ModelTest();yield break;}
  for(int id=0;id<2;id++){
   SetzeWelt(id);zeit=2.631f;Zentrum(id);
   yield return null;Foto("Gebiet"+id);
   if(spiegel.aktiv){spiegel.Schalte(false);Foto("Raster"+id);spiegel.Schalte(true);}
   Blick(new Vector3(0,1.8f,0),1.41f,0,68f);Foto("Grundriss"+id);
   if(id==1){
    var gast=Darsteller(30).Setze();gast.Spiele("action",.89f);
    var p=new Vector3(19.8f,1.6f,-14f);gast.ort.position=p;
    Blick(p+Vector3.up*1.1f,.26f,.39f,10f);licht.Tick(zeit,p);
    bau.Sicht(p,cam.transform.position,true,k=>false,false,.05f,zeit);
    Foto("Boss");gast.Dispose();
   }
   yield return null;
  }
  Log("Spielerprüfung OK");Application.Quit(0);
 }
}
}
