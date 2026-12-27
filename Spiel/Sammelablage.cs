using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --sammelablage: schreibt die fertigen Sammelfiguren aller Leute am Feuer nach <Prüfordner>/Sammel. Von dort nach StreamingAssets/Menschen/Sammel
// legen (zusammen mit --koepfe-schreiben auch die Köpfe nach StreamingAssets/Menschen). Nach jeder Änderung an Kleidung, Körpern oder Köpfen nötig.
// --feuerprobe: Stehen am Ende des Ladens alle da? Bilder vom Feuer und Bildzeit mit und ohne eigene Gestalten.
public partial class Ablauf {
 IEnumerator Sammelablage(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;Sammelspeicher.Schreiben=Path.Combine(report,"Sammel");Kopfordner=Path.Combine(report,"koepfe");
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);yield return null;WetterZuruecksetzen();wetterModus=1;var hier=f.MarktPosition(0);hier=f.g.Nahe(hier,.35f,true,hier);f.p.ort=hier;f.Stopp();
  if(gefaehrtenFiguren.Length>0)GefaehrtenBildEnde();netzkoerperAn=true;f.NetzAuge=cam;f.NetzbildVorbereiten(true);f.NetzNurFern=true;versteckt=true;
  foreach(bool nacht in new[]{false,true}){
   var l=Bestandsleute(nacht).ToArray();var namen=new HashSet<string>();for(int i=0;i<l.Length;i++){var q=hier+Fahrt.Richtung(i*.57f)*4;l[i].x=q.x;l[i].z=q.y;namen.Add(f.Bestandsaussehen(l[i]));}
   int b=0;for(;b<9000&&(b<30||f.NetzWartende>0);b++){f.k.zeit=654;f.k.gegner.Clear();f.k.gefahr=0;f.p.hp=100;f.p.ort=hier;Bildgang(1/30f);f.NetzbildAktualisieren(l,int.MinValue,1/30f);yield return null;}
   Log($"SAMMELABLAGE | {(nacht?"Nacht":"Tag")}: {l.Length} Leute, {namen.Count} Aussehen, {b} Bilder, es fehlen {f.NetzWartende}");Check(f.NetzWartende==0,"Vorlagen fehlen");
  }
  long summe=0;int zahl=0;foreach(var d in Directory.GetFiles(Sammelspeicher.Schreiben)){summe+=new FileInfo(d).Length;zahl++;}Log($"SAMMELABLAGE | {zahl} Dateien, {summe/1048576f:F1} MB");
  Sammelspeicher.Schreiben=null;netzkoerperAn=false;f.NetzbildLoeschen();versteckt=false;ZumTitel();yield return null;Log("Sammelablage OK");Application.Quit(0);
 }
 IEnumerator Feuerprobe(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;var de=CultureInfo.InvariantCulture;Fahrt.PuppenBilder=0;Fahrt.PuppenWarten=0;
  var f=new Fahrt(0,0,2,6088227);f.k.zeit=654;var uhr=System.Diagnostics.Stopwatch.StartNew();Einschiffen(f);Log(string.Format(de,"FEUER | Reisestart {0:F0} ms, davon Leute am Feuer {1:F0} ms, Vorlagen aus Dateien {2}",uhr.Elapsed.TotalMilliseconds,FeuerLadezeit,Sammelspeicher.Gelesen));
  int soll=f.AusbilderSichtbar().Count,fehlt=f.NetzWartende+Max(0,soll-f.NetzbildAnzahl);Log($"FEUER | beim Ende des Ladens: {soll} Leute in Sichtweite, es fehlen {fehlt}, voll {f.NetzbildEchte}, Sammel {f.SammelFiguren}, Abstand zum Feuer {Vector2.Distance(f.p.ort,f.g.altar.P):F0} m");
  yield return null;WetterZuruecksetzen();wetterModus=1;
  // Mitte aller Leute; Blickrichtungen mit freier Sicht darauf.
  var leute=gefaehrtenFiguren;Vector2 mitte=default;foreach(var n in leute)mitte+=new Vector2(n.x,n.z)/Max(1,leute.Length);
  var ziel=f.g.Szene(mitte,1.1f);
  void Bild(string n,Vector3 auge,float fov){cam.fieldOfView=fov;cam.transform.position=auge;cam.transform.LookAt(ziel);held.ort.gameObject.SetActive(false);hain?.Sicht(cam);weltpflanzen?.Sicht(cam);spiegel.Tick();AnzeigenAus();meldung=null;meldungBis=0;f.ausgabe.Clear();Foto(n,1920,1080);held.ort.gameObject.SetActive(true);}
  var augen=new List<(int sieht,Vector3 ort,int winkel)>();
  for(int w=0;w<360;w+=15)for(float weit=6;weit<13;weit+=1.5f){var a=f.g.Szene(mitte,0)+Quaternion.Euler(0,w,0)*Vector3.forward*weit;var p=new Vector2(a.x,-a.z);a=f.g.Szene(p,2.1f);if(Physics.CheckSphere(a,.35f))continue;
   int s=0;foreach(var n in leute){var k=f.g.Szene(new Vector2(n.x,n.z),1.5f);if(!Physics.Linecast(a,k)&&Vector3.Angle(ziel-a,k-a)<38)s++;}augen.Add((s,a,w));}
  augen.Sort((a,b)=>b.sieht.CompareTo(a.sieht));
  var ich=f.g.Nahe(f.g.altar.P+new Vector2(2.2f,0),.35f,true,f.p.ort);
  void Schritt(){f.k.zeit=654;f.k.gegner.Clear();f.k.gefahr=0;f.p.hp=Max(f.p.hp,100);f.p.ort=ich;f.Stopp();Bildgang(1/30f);}
  yield return null;Bild("laden-ende",augen[0].ort,48);for(int i=0;i<60;i++){Schritt();yield return null;}
  var gewaehlt=new List<int>();foreach(var a in augen){if(gewaehlt.Count==5)break;if(gewaehlt.Exists(w=>Abs(DeltaAngle(w,a.winkel))<40))continue;gewaehlt.Add(a.winkel);Log($"FEUER | Bild {a.winkel:000}: freie Sicht auf {a.sieht} von {leute.Length}");Bild("feuer-"+a.winkel.ToString("000"),a.ort,48);}
  // Bildzeit am Feuer, abwechselnd mit eigenen Gestalten und wie früher; je das mittlere Bild von 60.
  var zeiten=new[]{new List<float>(),new List<float>()};
  for(int runde=0;runde<4;runde++){int a=runde%2;Feuerleute.Aus=a==1;f.NetzbildLoeschen();gefaehrtenBereit=false;
   for(int i=0;i<900&&(i<60||f.NetzWartende>0);i++){Schritt();yield return null;}
   var l=new List<float>();for(int i=0;i<60;i++){float t=Time.realtimeSinceStartup;Schritt();yield return null;l.Add((Time.realtimeSinceStartup-t)*1000);}l.Sort();zeiten[a].Add(l[30]);
   Log(string.Format(de,"FEUER | Bildzeit {0}: {1:F1} ms, geformt {2}",a==0?"eigene Gestalten":"wie früher",l[30],Formfeld.Aktive));}
  Feuerleute.Aus=false;Log($"FEUER | Puppen in {Fahrt.PuppenBilder} Bildern, längstes Warten {Fahrt.PuppenWarten:F1} s");
  Check(fehlt==0,"Am Ende des Ladens fehlen "+fehlt);Check(Fahrt.PuppenBilder==0,"Puppen "+Fahrt.PuppenBilder);
  ZumTitel();yield return null;Log("Feuerprobe OK");Application.Quit(0);
 }
}
}
