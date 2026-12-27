using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --figurzeitprobe [--takte 60]: Was kosten die Figuren am Markt je Bild auf dem Hauptfaden, nach Person und nach Teil,
// je Blickrichtung, im Prüfmodus und wie im gewöhnlichen Spiel (abwechselnd im selben Lauf).
public partial class Ablauf {
 IEnumerator Figurzeitprobe(bool mann=false){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;var de=CultureInfo.InvariantCulture;int takte=int.Parse(Arg("--takte","40"),de);
  var f=new Fahrt(mann?1:0,0,2,6088227);if(mann)f.s.figurenId=Reisegesicht.Id(3);Einschiffen(f);versteckt=true;yield return null;WetterZuruecksetzen();wetterModus=1;f.k.zeit=630;
  var hier=f.MarktPosition(0);hier=f.g.Nahe(hier,.35f,true,hier);f.p.ort=hier;f.Stopp();
  var ziel=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2};float blickW=0;var punkt=new Texture2D(1,1,TextureFormat.RGB24,false);var malen=new List<double>();var warten=new List<double>();
  void Auge(){var b=Fahrt.Richtung(blickW);cam.fieldOfView=48;cam.transform.position=f.g.Szene(hier-b*3)+Vector3.up*2.2f;cam.transform.LookAt(f.g.Szene(hier+b*6)+Vector3.up);}
  void Welt(float dt){f.k.gegner.Clear();f.k.gefahr=0;f.p.hp=Max(f.p.hp,100);f.p.ort=hier;f.Stopp();f.k.Vor(dt);f.s.Vor(dt);versteckt=true;meldung=null;}
  void Bild(){Auge();var alt=cam.targetTexture;cam.targetTexture=ziel;double a=Time.realtimeSinceStartupAsDouble;cam.enabled=false;cam.Render();double b=Time.realtimeSinceStartupAsDouble;RenderTexture.active=ziel;punkt.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=null;double c=Time.realtimeSinceStartupAsDouble;malen.Add((b-a)*1000);warten.Add((c-b)*1000);cam.targetTexture=alt;}
  for(int i=0;i<150;i++){Welt(1/30f);InsBild(1/30f);if(i%4==0)Bild();yield return null;}
  // Vorbereitung: Netze, Formen und Haare sind jetzt da. Ab hier wird gemessen.
  Bildgang(1/60f);versteckt=true;Auge();spiegel.Tick();Foto("markt-nord",1440,900);yield return null;
  static double Mitte(List<double> l,double q){l.Sort();return l.Count==0?0:l[(int)(q*(l.Count-1))];}
  int Menschen(float weit){int n=0;foreach(var a in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))if(a.name=="Gesicht_und_Haende"&&a.enabled&&Vector3.Distance(a.transform.position,held.ort.position)<weit)n++;return n;}
  Log("FIGURZEIT | Menschen mit Gesicht bis 12 m "+Menschen(12)+", bis 20 m "+Menschen(20)+", bis 45 m "+Menschen(45));
  {var raster=new Bodenraster(f.g);var rnd=new System.Random(3);var ab=new List<double>();for(int i=0;i<3000;i++){var q=hier+new Vector2((float)rnd.NextDouble()*30-15,(float)rnd.NextDouble()*30-15);ab.Add(Abs(raster.Hoehe(q)-f.g.Hoehe(q))*1000);if(i%200==0)yield return null;}
   Log(string.Format(de,"FIGURZEIT | Bodenraster gegen echte Hoehe bei 3000 Punkten: Mitte {0:F2} mm, 99 % {1:F2} mm, groesste {2:F2} mm",Mitte(ab,.5),Mitte(ab,.99),Mitte(ab,1)));}
  // Lauf 6: dazu zwölf gedachte Mitspieler mit vollem Körper auf dem Platz, 3 bis 11 m vor der Kamera.
  NetzFigur[] gaeste=null;
  for(int lauf=0;lauf<7;lauf+=lauf==0?2:lauf==2?2:1){int richtung=lauf==6?0:lauf<4?lauf:(lauf-4)*2;Bodenraster.aus=lauf==4||lauf==5;
   if(lauf==6){var l=new List<NetzFigur>();for(float d=3;d<11.5f&&l.Count<12;d+=.7f)for(int a=-3;a<=3&&l.Count<12;a++){var q=hier+Fahrt.Richtung(a*.13f)*d;if(f.BedarfPunktFrei(q,.34f)&&l.TrueForAll(x=>(new Vector2(x.x,x.z)-q).sqrMagnitude>1.4f))l.Add(Netzgast(l.Count,q,hier));}
    gaeste=l.ToArray();if(gefaehrtenFiguren.Length>0)GefaehrtenBildEnde();netzkoerperAn=true;Mehrkern.aus=false;f.NetzAuge=cam;f.NetzbildVorbereiten();Fahrt.NetzVoll=12;blickW=0;for(int i=0;i<400&&(i<60||f.NetzbildEchte<gaeste.Length);i++){Welt(1/30f);InsBild(1/30f);f.NetzbildAktualisieren(gaeste,int.MinValue,1/30f);if(i%4==0)Bild();yield return null;}
    Log("FIGURZEIT | dazu Mitspieler auf dem Platz: "+gaeste.Length+", mit vollem Koerper "+f.NetzbildEchte);Bildgang(1/60f);versteckt=true;Auge();spiegel.Tick();Foto("markt-zwoelf",1440,900);yield return null;}
   Mehrkern.aus=Bodenraster.aus;blickW=richtung*PI/2;Bild();malen.Clear();warten.Clear();
   var ganz=new[]{new List<double>(),new List<double>()};var gc=0L;Figurzeit.Leeren();
   for(int i=0;i<takte*2;i++){bool spiel=(i&1)==1;Welt(1/60f);Auge();Figurzeit.An=!spiel;alsSpiel=spiel;long vor=GC.GetAllocatedBytesForCurrentThread();var u=Stopwatch.StartNew();
    try{InsBild(1/60f);if(gaeste!=null){long z=Figurzeit.Los();f.NetzbildAktualisieren(gaeste,int.MinValue,1/60f);Figurzeit.Bis("A Netzleute",z);}}finally{alsSpiel=false;Figurzeit.An=false;}ganz[spiel?1:0].Add(u.Elapsed.TotalMilliseconds);if(!spiel)gc+=GC.GetAllocatedBytesForCurrentThread()-vor;Bild();yield return null;}
   Log(string.Format(de,"FIGURZEIT | Blick {0}{6}: InsBild Pruefmodus Mitte {1:F1} ms, Viertel {2:F1}; wie im Spiel Mitte {3:F1} ms, Viertel {4:F1}; Speicher je Bild {5} KB",richtung*90,Mitte(ganz[0],.5),Mitte(ganz[0],.25),Mitte(ganz[1],.5),Mitte(ganz[1],.25),gc/takte/1024,lauf==6?" (dazu zwoelf Leute)":lauf>=4?" (wie frueher)":""));Log(string.Format(de,"FIGURZEIT |   Zeichnen: Hauptfaden Mitte {0:F1} ms, danach Warten auf Karte und Zeichenfaden {1:F1} ms",Mitte(malen,.5),Mitte(warten,.5)));
   foreach(var x in Figurzeit.Alle.OrderBy(x=>x.Key[0]).ThenByDescending(x=>x.Value.ticks)){double ms=x.Value.ticks*1000d/Stopwatch.Frequency/takte;if(ms>.03)Log(string.Format(de,"FIGURZEIT |   {0,-34} {1,7:F2} ms je Bild, {2,5:F1} mal, {3:F3} ms je Mal, Boden {4:F1} Fragen und {5:F2} ms",x.Key,ms,x.Value.rufe/(double)takte,ms*takte/x.Value.rufe,x.Value.boden/(double)takte,x.Value.bodenTicks*1000d/Stopwatch.Frequency/takte));}
  }
  Bodenraster.aus=false;Mehrkern.aus=Bodenraster.aus;if(held.gewebe!=null)Log("FIGURZEIT | Stoff verteilt gegen nacheinander, 200 Schritte: groesste Abweichung "+(held.gewebe.Gleichprobe(200)*1000).ToString("F4")+" mm");if(held.strick!=null)Log("FIGURZEIT | Beinform summiert gegen neu gerechnet: groesste Abweichung "+(held.strick.atlas.Formprobe()*1000).ToString("F5")+" mm");if(gaeste!=null){Fahrt.NetzVoll=Fahrt.NetzEchteMax;netzkoerperAn=false;f.NetzbildLoeschen();}cam.enabled=true;cam.targetTexture=null;Destroy(ziel);Log("Figurzeitprobe OK");Application.Quit(0);
 }
}
}
