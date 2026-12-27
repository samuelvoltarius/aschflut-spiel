using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// D43: Isolierte Ablauf-Pruefcoroutine ohne Dispatch (kein Eintrag in Ablauf.Pruefen,
// keine Aenderung an Ablauf.cs). Native Testvorlage fuer einen spaeteren Pruefaufruf:
//   if(Flag("--weideprobe")){ yield return Weideprobe(); yield break; }
// Geprueft werden echte Weidewirtschaft.Tiere auf echtem Bruchgelaende:
// Ein-/Ausblenden, Bestandswechsel, Artswechsel, Mehrfachbesuch, Bodenkontakt,
// Gebaeudeabstand, artspezifisches Grasen/Bewegung, Wetterreaktion, Pause und
// die Zusicherung, dass die Anzeige weder Takt noch Futter verbraucht.
public partial class Ablauf {
 IEnumerator Weideprobe(){
  yield return null;
  void Muss(bool ok,string was){if(!ok)throw new InvalidOperationException("Weideanzeige: "+was);}

  var f=new Fahrt(0,0,2);
  Muss(f.g!=null&&f.g.Bruch,"Bruchkarte geladen");
  f.k.gefahr=0f;f.k.zeit=100f;
  Vector2 mitte;
  Muss(Weideanzeige.FreieWeideMitte(f.g,f.g.altar.P,.70f,out mitte),"freie Weideflaeche");
  var bau=new Siedlungsbau{id=1,art=2,x=mitte.x+2.7f,z=mitte.y};
  f.g.SetzeSiedlungsbauten(new List<Siedlungsbau>{bau});

  var ow=new Ortswirtschaft();
  int ort=ow.OrtAnlegen("Weideprobe",100);
  Muss(ort==0&&ow.Akteur("dorf.hof",1,ort,3,"","dorf")&&ow.WareEinbringen("dorf.hof","heu",10)&&ow.Eroeffnen(),"Ortswirtschaft");
  ow.Wetter(ort,60,40,false);
  var weide=Weidewirtschaft.Neu("weide.glockenbruch.0",mitte.x,mitte.y,4,3,2,1,true,12);
  Muss(weide!=null&&weide.Tiere.Count==5&&weide.Takt==12&&weide.Stunde24==12,"Weidewirtschaft");
  var dorf=new WirtschaftsDorf{id="glockenbruch.dorfwirtschaft",buch=ow,weide=weide,
   x=new float[]{mitte.x+6f,mitte.x+7f,mitte.x+8f},z=new float[]{mitte.y,mitte.y+1f,mitte.y-1f}};
  f.s.wirtschaftDorf=dorf;
  f.p.ort=mitte+new Vector2(34f,0f);

  Weideanzeige anzeige=new Weideanzeige(f,null);
  void Tick(float dt,Vector2 beobachter,float nass=0f,float temp=16f){
   f.k.zeit+=dt;
   anzeige.Tick(dt,f.k.zeit,beobachter,nass,temp);
  }

  // 1. Echter Bestand, Bodenkontakt und Abstand zu Gebaeuden/Wirtschaftsplaetzen.
  Tick(.1f,mitte);
  Muss(anzeige.Anzahl==5&&anzeige.AnzeigeBestand==weide.Tiere.Count&&anzeige.Sichtbare==5&&anzeige.NichtPlatziert==0,"echter Bestand sichtbar");
  for(int i=0;i<weide.Tiere.Count;i++){
   var wt=weide.Tiere[i];
   Weideart art=wt.Art==1?Weideart.Kuh:Weideart.Schaf;
   Muss(anzeige.Enthaelt(wt.Id)&&anzeige.IstSichtbar(wt.Id)&&anzeige.ArtVon(wt.Id)==art,"Tier "+wt.Id+" gebunden");
  }
  int takt0=weide.Takt,gefressen0=weide.WeideGefressenT,wuchs0=weide.WachsT,heu0=weide.HeuEntnommenT;
  float maxAbstand=0f;Vector3[] hufer=new Vector3[4];float[] abstaende=new float[4];
  for(int i=0;i<weide.Tiere.Count;i++){
   int id=weide.Tiere[i].Id;
   Muss(anzeige.HufMessung(id,hufer,abstaende,f.g.Hoehe),"Hufmessung "+id);
   for(int k=0;k<4;k++)maxAbstand=Max(maxAbstand,Abs(abstaende[k]));
   Vector2 pos;Weidezustand zustand;float tempo;
   Muss(anzeige.Position(id,out pos,out zustand,out tempo),"Position "+id);
   Muss(Wasserreise.Tiefe(f.g,pos)<=.045f,"Tier "+id+" nicht im Wasser");
   float abGebaeude=(pos-bau.P).magnitude;
   Muss(abGebaeude>=Siedlungen.BauRadius(bau.art)+Weideanzeige.BauAbstand+.28f-.002f,"Gebaeudeabstand "+id+": "+abGebaeude.ToString("0.00"));
   for(int k=0;k<dorf.x.Length;k++){
    Vector2 platz=new Vector2(dorf.x[k],dorf.z[k]);
    Muss((pos-platz).magnitude>=Weideanzeige.WirtAbstand+.28f-.002f,"Wirtschaftsabstand "+id);
   }
  }
  Muss(maxAbstand<.012f,"Bodenkontakt "+maxAbstand.ToString("0.0000"));

  // FOTO 1 · Weide am Tag: Kamera 10,5 m suedwestlich der Weidemitte, Blick leicht erhoeht auf die grasende Herde.
  if(cam!=null)Blick(f.g.Szene(mitte,1.0f),.34f,-.55f,10.5f);

  // 2. Ein- und Ausblenden ueber die Sichtgrenze.
  Tick(.05f,mitte+new Vector2(250f,250f));
  Muss(anzeige.Sichtbare==0&&!anzeige.IstSichtbar(1),"Ausblenden ausserhalb der Sicht");
  Tick(.05f,mitte);
  Muss(anzeige.Sichtbare==5&&anzeige.IstSichtbar(1),"Einblenden in Sicht");

  // 3. Artspezifisches Grasen und echte Bewegung; die Wirtschaft bleibt unveraendert.
  var start=new Dictionary<int,Vector2>();
  foreach(var wt in weide.Tiere){Vector2 p;Weidezustand z;float t;anzeige.Position(wt.Id,out p,out z,out t);start[wt.Id]=p;}
  bool kuhGras=false,schafGras=false;float kuhWeg=0f,schafWeg=0f;
  for(int s=0;s<300;s++){
   Tick(.1f,mitte);
   foreach(var wt in weide.Tiere){
    Vector2 p;Weidezustand z;float t;
    if(!anzeige.Position(wt.Id,out p,out z,out t))continue;
    float weg=(p-start[wt.Id]).magnitude;
    if(wt.Art==1){if(z==Weidezustand.Grasen)kuhGras=true;if(weg>kuhWeg)kuhWeg=weg;}
    else{if(z==Weidezustand.Grasen)schafGras=true;if(weg>schafWeg)schafWeg=weg;}
   }
  }
  Muss(kuhGras&&schafGras,"Grasen je Art");
  Muss(kuhWeg>.25f&&schafWeg>.25f,"Bewegung je Art: Kuh "+kuhWeg.ToString("0.00")+" Schaf "+schafWeg.ToString("0.00"));
  Muss(weide.Takt==takt0&&weide.WeideGefressenT==gefressen0&&weide.WachsT==wuchs0&&weide.HeuEntnommenT==heu0&&weide.Rest==0f,"kein doppelter Takt oder Futterverbrauch");

  // 4. Wetter- und Futterversorgung: Sturm, Frost und fehlender Ueberschuss stoppen das Grasen.
  ow.Wetter(ort,60,95,false);
  Tick(.1f,mitte,.9f,10f);
  foreach(var wt in weide.Tiere){
   Vector2 p;Weidezustand z;float t;anzeige.Position(wt.Id,out p,out z,out t);
   Muss(z==Weidezustand.Stehen||z==Weidezustand.Ruhen||z==Weidezustand.Pause,"Sturm stoppt Weidegang");
  }
  ow.Wetter(ort,40,30,true);
  Tick(.1f,mitte,0f,-2f);
  foreach(var wt in weide.Tiere){
   Vector2 p;Weidezustand z;float t;anzeige.Position(wt.Id,out p,out z,out t);
   Muss(z==Weidezustand.Ruhen,"Frost stoppt Grasen");
  }
  ow.Wetter(ort,60,40,false);
  weide.BewuchsT=weide.Flaeche*Weidewirtschaft.BodenJeFlaeche;
  Tick(.1f,mitte,0f,16f);
  foreach(var wt in weide.Tiere){
   Vector2 p;Weidezustand z;float t;anzeige.Position(wt.Id,out p,out z,out t);
   Muss(z!=Weidezustand.Grasen,"kein Grasen ohne Bewuchsurplus");
  }
  weide.BewuchsT=weide.MaxBewuchs*60/100;

  // 5. Pause friert die Tiere ein, ohne den Bestand zu verlieren.
  int pauseId=weide.Tiere[0].Id;Vector2 pVor;Weidezustand zVor;float tVor;
  anzeige.Position(pauseId,out pVor,out zVor,out tVor);
  weide.Pausiert=true;
  Tick(.5f,mitte);
  Vector2 pNach;anzeige.Position(pauseId,out pNach,out zVor,out tVor);
  Muss((pNach-pVor).sqrMagnitude<.000001f&&zVor==Weidezustand.Pause,"Pause friert ein");
  weide.Pausiert=false;

  // 6. Bewegung des Spielers loest Flucht aus; danach beruhigt sich das Tier wieder.
  int fluchtId=weide.Tiere[0].Id;Vector2 fluchtPos;Weidezustand fluchtZ;float fluchtT;
  anzeige.Position(fluchtId,out fluchtPos,out fluchtZ,out fluchtT);
  int fluchtenVor=anzeige.Fluchten;
  f.p.ort=fluchtPos+new Vector2(2.2f,0f);
  Tick(.1f,mitte);
  anzeige.Position(fluchtId,out fluchtPos,out fluchtZ,out fluchtT);
  Muss(anzeige.Fluchten>fluchtenVor&&fluchtZ==Weidezustand.Flucht,"Bewegung loest Flucht aus");
  f.p.ort=mitte+new Vector2(36f,0f);
  for(int s=0;s<45;s++)Tick(.1f,mitte);
  anzeige.Position(fluchtId,out fluchtPos,out fluchtZ,out fluchtT);
  Muss(fluchtZ!=Weidezustand.Flucht,"Flucht endet");

  // 7. Bestandswechsel: Entfernen, Zugang und Artswechsel spiegeln sich sofort.
  int letzteId=weide.Tiere[weide.Tiere.Count-1].Id;
  weide.Tiere.RemoveAt(weide.Tiere.Count-1);
  Tick(.1f,mitte);
  Muss(!anzeige.Enthaelt(letzteId)&&!anzeige.Darstellung.Enthaelt(letzteId)&&anzeige.Anzahl==4&&anzeige.Sichtbare==4,"Bestand entfernt");
  int neuId=77;while(weide.Tiere.Exists(q=>q.Id==neuId))neuId++;
  weide.Tiere.Add(new WdTier{Id=neuId,Art=1,Gesundheit=100,Muedigkeit=20});
  Tick(.1f,mitte);
  Muss(anzeige.Enthaelt(neuId)&&anzeige.ArtVon(neuId)==Weideart.Kuh&&anzeige.Anzahl==5&&anzeige.Sichtbare==5,"Bestand zugefuegt");
  int wechselId=0;
  foreach(var wt in weide.Tiere)if(wt.Art==0){wechselId=wt.Id;wt.Art=1;break;}
  Muss(wechselId>0,"Schaf fuer Artswechsel");
  Tick(.1f,mitte);
  Muss(anzeige.Enthaelt(wechselId)&&anzeige.ArtVon(wechselId)==Weideart.Kuh&&anzeige.Anzahl==5&&anzeige.Sichtbare==5,"Artswechsel");
  Tick(.2f,mitte,.35f,12f);

  // FOTO 2 · Weide nach Bestands- und Wetterwechsel: Kamera 8,5 m nordoestlich der Weidemitte, Blick auf die veraenderte Herde.
  if(cam!=null)Blick(f.g.Szene(mitte,1.0f),.30f,2.15f,8.5f);

  // 8. Reiseende und Mehrfachbesuch: volle Freigabe, kein Altbestand, keine Ersatzherde.
  anzeige.Dispose();
  Muss(anzeige.Entsorgt&&anzeige.Anzahl==0&&anzeige.Sichtbare==0&&anzeige.Darstellung==null,"Reiseende gibt Anzeige frei");
  int altId=weide.Tiere[0].Id;
  weide.Tiere.RemoveAt(0);
  int neuId2=90;while(weide.Tiere.Exists(q=>q.Id==neuId2))neuId2++;
  weide.Tiere.Add(new WdTier{Id=neuId2,Art=0,Gesundheit=100,Muedigkeit=20});
  anzeige=new Weideanzeige(f,null);
  Tick(.1f,mitte);
  Muss(!anzeige.Enthaelt(altId)&&anzeige.Enthaelt(neuId2)&&anzeige.ArtVon(neuId2)==Weideart.Schaf&&anzeige.Anzahl==weide.Tiere.Count&&anzeige.Sichtbare==weide.Tiere.Count,"zweiter Besuch mit neuem Bestand");
  anzeige.Dispose();
  anzeige=new Weideanzeige(f,null);
  Tick(.1f,mitte);
  Muss(anzeige.Anzahl==weide.Tiere.Count&&anzeige.Sichtbare==anzeige.Anzahl,"dritter Besuch");
  f.s.wirtschaftDorf=null;
  Tick(.1f,mitte);
  Muss(anzeige.Anzahl==0&&anzeige.Sichtbare==0,"ohne Wirtschaft keine Ersatzherde");
  anzeige.Dispose();
  Log("Weideprobe OK · "+weide.Tiere.Count+" Tiere im Bestand · Bodenkontakt max "+maxAbstand.ToString("0.0000")+" m · Kuhweg "+kuhWeg.ToString("0.00")+" m · Schafweg "+schafWeg.ToString("0.00")+" m");
  yield return null;
 }
}
}
