using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --puppenprobe [--rate 5]: Ankunft am Markt im Einzelspiel und fünf Leute, die gleichzeitig vor einem auftauchen, bei gebremster Bildrate.
// Kein Mensch darf in irgendeinem Bild als glatte Puppe zu sehen sein; gemessen wird, wie lange jemand noch fehlt.
public partial class Ablauf {
 IEnumerator Puppenprobe(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;var de=CultureInfo.InvariantCulture;float rate=float.Parse(Arg("--rate","5"),de),dt=1/rate;var uhr=new Stopwatch();
  IEnumerator Takt(){int rest=(int)(dt*1000-uhr.ElapsedMilliseconds);if(rest>0)System.Threading.Thread.Sleep(rest);uhr.Restart();yield return null;}
  void Bild(string n){hain?.Sicht(cam);weltpflanzen?.Sicht(cam);spiegel.Tick();Foto(n,1440,900);}
  Fahrt.PuppenBilder=0;Fahrt.PuppenWarten=0;Sammelnetz.Bildablage=null;
  // 1. Ankunft im Dorf, genau wie im Einzelspiel: Ausbilder und Dienste kommen aus GefaehrtenBild.
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);yield return null;WetterZuruecksetzen();wetterModus=1;f.k.zeit=654;var hier=f.MarktPosition(0);hier=f.g.Nahe(hier,.35f,true,hier);f.p.ort=hier;f.Stopp();
  float start=Time.realtimeSinceStartup;int zuletzt=-1,fertig=-1;uhr.Restart();
  for(int i=0;i<(int)(120*rate);i++){
   f.k.gegner.Clear();f.k.gefahr=0;f.p.hp=Max(f.p.hp,100);f.p.ort=hier;Bildgang(dt);float t=Time.realtimeSinceStartup-start;int w=f.NetzWartende,alle=f.NetzbildAnzahl;
   if(w!=zuletzt){Log(string.Format(de,"PUPPE | Ankunft {0:F0} Bilder/s | Bild {1}, {2:F1} s: {3} von {4} fehlen noch, voll {5}, Sammel {6}, Puppen bisher {7}",rate,i,t,w,alle,f.NetzbildEchte,f.SammelFiguren,Fahrt.PuppenBilder));zuletzt=w;}
   if(i==3||i==(int)(5*rate)||i==(int)(15*rate))Bild("ankunft-"+i.ToString("000"));
   if(w==0&&alle>4&&i>10){if(fertig<0)fertig=i;if(i>fertig+10)break;}else fertig=-1;yield return Takt();
  }
  Bild("ankunft-ende");Log(string.Format(de,"PUPPE | Ankunft: alle da nach {0:F1} s, längstes Warten {1:F1} s",Time.realtimeSinceStartup-start,Fahrt.PuppenWarten));
  // 2. Fünf fremde Spieler tauchen in einem Bild vor einem auf.
  if(gefaehrtenFiguren.Length>0)GefaehrtenBildEnde();netzkoerperAn=true;f.NetzAuge=cam;f.NetzbildVorbereiten(true);yield return null;
  List<Vector2> best=null;float bw=0;
  for(int r=0;r<24;r++){float a0=r*PI/12;var l=new List<Vector2>();for(float d=3;d<9;d+=.5f)for(int a=-4;a<=4;a++){var q=hier+Fahrt.Richtung(a0+a*.09f)*d;if(!f.BedarfPunktFrei(q,.34f)||l.Exists(x=>(x-q).sqrMagnitude<1.2f))continue;l.Add(q);}if(best==null||l.Count>best.Count){best=l;bw=a0;}}
  Check(best.Count>=5,"Platz für fünf");var leer=new NetzFigur[0];var gaeste=new NetzFigur[5];for(int i=0;i<5;i++)gaeste[i]=Netzgast(i,best[i*best.Count/5],hier);
  void Auge(){var b=Fahrt.Richtung(bw);cam.fieldOfView=48;cam.transform.position=f.g.Szene(hier-b*1.5f)+Vector3.up*2.1f;cam.transform.LookAt(f.g.Szene(hier+b*5)+Vector3.up*.9f);}
  versteckt=true;Fahrt.PuppenWarten=0;start=Time.realtimeSinceStartup;zuletzt=-1;int da=-1;uhr.Restart();
  for(int i=0;i<(int)(60*rate);i++){
   f.k.gegner.Clear();f.p.ort=hier;Bildgang(dt);Auge();f.NetzbildAktualisieren(gaeste,int.MinValue,dt);int w=f.NetzWartende;
   if(w!=zuletzt){Log(string.Format(de,"PUPPE | Fünf auf einmal {0:F0} Bilder/s | Bild {1}, {2:F1} s: {3} fehlen noch, voll {4}, Sammel {5}, Puppen bisher {6}",rate,i,Time.realtimeSinceStartup-start,w,f.NetzbildEchte,f.SammelFiguren,Fahrt.PuppenBilder));zuletzt=w;}
   if(i==1||i==6||i==(int)(3*rate))Bild("fuenf-"+i.ToString("000"));if(w==0&&da<0)da=i;if(da>=0&&i>da+8)break;yield return Takt();
  }
  Bild("fuenf-ende");Log(string.Format(de,"PUPPE | Fünf auf einmal: alle da nach {0:F1} s, längstes Warten {1:F1} s",Time.realtimeSinceStartup-start,Fahrt.PuppenWarten));
  Check(f.NetzWartende==0,"Es fehlen noch "+f.NetzWartende);Check(Fahrt.PuppenBilder==0,"Mensch als glatte Puppe: "+Fahrt.PuppenWer+", "+Fahrt.PuppenBilder+" Bilder");
  netzkoerperAn=false;f.NetzbildLoeschen();versteckt=false;ZumTitel();yield return null;Log("Puppenprobe OK");Application.Quit(0);
 }
}
}
