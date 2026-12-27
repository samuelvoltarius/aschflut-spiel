using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --netzgestaltprobe: mehrere eigene Gestalten in der gemeinsamen Welt, nur gegen einen lokalen Server (Werkzeug/netzgestalt.sh).
// Prüft Beitritt, Weitergabe durch den Server, Bild nah und fern, Rückgabe an den Vorrat und misst die Kosten je geformter Figur.
public partial class Ablauf {
 sealed class NetzgestaltGast{public Weltleitung l;public Eigenfigur g;public string form;public int figur;}
 IEnumerator Netzgestaltprobe(){
  Bereit();var gaeste=new List<NetzgestaltGast>();int port=int.Parse(Arg("--weltport"));
  Eigenfigur G(int volk,float statur,int haut,int haar,int tracht,int bart){var g=new Eigenfigur{version=Eigenfigur.Version,volk=volk,haut=haut,haar=haar,tracht=tracht,bart=bart};g.Setze((int)Figurform.F.Statur,statur);g.Setze((int)Figurform.F.Muskeln,.4f);return g;}
  void Dazu(string name,string form,int figur,string rolle,Eigenfigur g){var l=new Weltleitung();l.Start(port,name,rolle,form,"",figur,0,g);gaeste.Add(new NetzgestaltGast{l=l,g=g,form=form,figur=figur});}
  Fahrt.PuppenBilder=0;Fahrt.PuppenWarten=0;WeltprobeStart();Check(weltprobeLeitung!=null,"Start der Weltprobe");
  Dazu("Dagna","w",0,"krieger",G(1,.5f,3,3,4,0));Dazu("Borgrim","m",3,"krieger",G(1,.6f,2,0,0,0));Dazu("Aelith","w",2,"bogen",G(2,-.4f,1,6,5,0));Dazu("Mirane","w",1,"magie",null);
  IEnumerator Lauf(int n){for(int i=0;i<n;i++){foreach(var x in gaeste)x.l.Ticken();Bildgang(1/30f);yield return null;}}
  // Während die Welt lädt, verbindet die Leitung notfalls mehrmals; gezählt wird deshalb nach der Uhr.
  float los=Time.realtimeSinceStartup;while(Time.realtimeSinceStartup-los<120&&!((weltprobeLeitung==null||weltprobeLeitung.Bereit)&&gaeste.TrueForAll(x=>x.l.Bereit||x.l.Fehler!=null)))yield return Lauf(1);
  Check(weltprobeLeitung!=null&&weltprobeLeitung.Bereit,"Beitritt der eigenen Figur");
  foreach(var x in gaeste)Check(x.l.Bereit&&x.l.Fehler==null,"Beitritt "+x.l.Fehler);
  var f=fahrt;yield return Lauf(60);
  foreach(var x in gaeste){
   NetzFigur n=null;foreach(var a in weltprobeLeitung.Figuren)if(a!=null&&a.id==x.l.Selbst)n=a;Check(n!=null,"Figur "+x.l.Selbst+" kommt beim anderen Spieler an");
   var g=Fahrt.NetzGestalt(n);if(x.g==null)Check(g==null,"Vorlage bleibt Vorlage");else{var soll=x.g.Kopie();soll.name=null;Check(g!=null&&g.Gleich(soll),"Gestalt kommt unverändert an");}
  }
  // Auseinandergehen, damit jede Figur frei steht
  // Der Server rechnet in echter Zeit, die Probe in Bildern: der Weg zählt deshalb nach der Uhr.
  float ab=Time.realtimeSinceStartup;while(Time.realtimeSinceStartup-ab<.55f){for(int k=0;k<gaeste.Count;k++)gaeste[k].l.Lauf(k%2==0?-1:1,k<2?-.55f:.55f,0);yield return Lauf(1);}
  foreach(var x in gaeste)x.l.Lauf(0,0,0);yield return Lauf(50);
  versteckt=true;var mitte=f.g.Szene(f.p.ort,1f);
  void Bild(string n,Vector3 ziel,float abstand,float winkel,float fov){meldung=null;cam.fieldOfView=fov;cam.transform.position=ziel+Quaternion.Euler(0,winkel,0)*Vector3.forward*abstand+Vector3.up*.5f;cam.transform.LookAt(ziel);spiegel.Tick();Foto(n,bQA,hQA);}
  Log($"Netzgestalt | echte Figuren {f.NetzbildEchte} von {f.NetzbildAnzahl}, geformt {Formfeld.Aktive}");
  for(int w=0;w<4;w++)Bild("runde-"+w,mitte,6,w*90,40);
  foreach(var x in gaeste)foreach(var a in weltprobeLeitung.Figuren)if(a!=null&&a.id==x.l.Selbst){var o=f.g.Szene(new Vector2(a.x,a.z),.95f);Bild("nah-"+a.name,o,3.4f,180-a.blick,30);}
  Check(Formfeld.Aktive>=2,"Mehrere Figuren zugleich geformt: "+Formfeld.Aktive);
  // Kosten: dieselbe Ansicht mit und ohne Feld, je das kleinste von vielen Bildern, weil andere Programme mitrechnen
  var formen=f.NetzFormen();var ziel=RenderTexture.GetTemporary(1440,900,24);var eins=new Texture2D(1,1);
  float Messe(){float best=1e9f;for(int i=0;i<60;i++){var u=Stopwatch.StartNew();cam.targetTexture=ziel;cam.Render();RenderTexture.active=ziel;eins.ReadPixels(new Rect(0,0,1,1),0,0);best=Min(best,(float)u.Elapsed.TotalMilliseconds);}cam.targetTexture=null;RenderTexture.active=null;return best;}
  cam.fieldOfView=34;cam.transform.position=mitte+Vector3.forward*7+Vector3.up*.5f;cam.transform.LookAt(mitte);Messe();
  Formfeld.Uhr.Reset();Formfeld.Aufrufe=0;float mit=Messe();float cpu=(float)Formfeld.Uhr.Elapsed.TotalMilliseconds/Max(1,Formfeld.Aufrufe);
  foreach(var (p,g) in formen)p.form.Setze(null,p.formMann);float ohne=Messe();foreach(var (p,g) in formen)p.form.Setze(g,p.formMann);
  Log($"Netzgestalt | Kosten: {formen.Count} geformte Figuren, Bild {mit:0.00} ms mit, {ohne:0.00} ms ohne, je Figur {(mit-ohne)/Max(1,formen.Count):0.000} ms, davon Prozessor {cpu:0.000} ms");
  RenderTexture.ReleaseTemporary(ziel);Daten.Entferne(eins);
  // Fern: eigener Spieler geht weg wäre lang; das ferne Netz lässt sich an denselben Figuren direkt zeigen
  string vollVorher=f.NetzVollWer();f.NetzNurFern=true;yield return Lauf(40);for(int i=0;i<3000&&(Formfeld.Aktive>0||f.NetzWartende>0);i++)yield return Lauf(1); // volle Körper bleiben, bis die Sammelfigur fertig ist
  Bild("fern",mitte,9,0,34);Check(Formfeld.Aktive==0,"Vorrat gibt Plätze zurück: "+Formfeld.Aktive);
  Log("Netzgestalt | voll vor der Ferne: "+vollVorher);f.NetzNurFern=false;for(int i=0;i<60;i++){yield return Lauf(1);if(i==1||i==20||i==59)Log("Netzgestalt | Bild "+i+" nach der Rückkehr, voll: "+f.NetzVollWer());}Bild("wieder-nah",mitte,7,0,34);Check(Formfeld.Aktive>=2,"Wieder geformt: "+Formfeld.Aktive);
  Log($"Netzgestalt | Puppen in {Fahrt.PuppenBilder} Bildern, längstes Warten ohne Bild {Fahrt.PuppenWarten:0.0} s");Check(Fahrt.PuppenBilder==0,"Mensch als glatte Puppe zu sehen: "+Fahrt.PuppenWer+", "+Fahrt.PuppenBilder+" Bilder");
  foreach(var x in gaeste)x.l.Dispose();versteckt=false;ZumTitel();yield return null;Log("Netzgestaltprobe OK");Application.Quit(0);
 }
}
public partial class Fahrt {
 internal bool NetzNurFern; // nur für die Probe: alle Figuren als fernes Netz
 // Wer steht mit vollem Körper da, wie weit weg, und wann war sein letzter Stufenwechsel? Dazu alle, die einen Platz bekommen könnten.
 internal string NetzVollWer(){var t=new System.Text.StringBuilder();foreach(var c in netzKandidaten){if(!NetzEchtMoeglich(c)||!netzBilder.TryGetValue(c.figur.id,out var e))continue;t.Append(e.original?"[":"(").Append(c.figur.name).Append(' ').Append(Sqrt(c.abstand).ToString("0.0")).Append(" m, Wechsel vor ").Append((Time.unscaledTime-e.stufenZeit).ToString("0.0")).Append(" s").Append(e.original?"] ":") ");}return t.ToString();}
 internal List<(Spielerin,Eigenfigur)> NetzFormen(){var l=new List<(Spielerin,Eigenfigur)>();foreach(var e in netzBilder.Values)if(e.spielfigur?.form!=null&&e.spielfigur.form.aktiv)l.Add((e.spielfigur,e.spielfigur.gestalt));return l;}
}
}
