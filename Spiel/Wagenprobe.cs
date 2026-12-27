using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // "--wagenprobe": Vorortanschluss in Stücken (O07) und die lesbaren Klangwerte am Wagen (O127). Spielt keinen Ton.
 IEnumerator Wagenprobe(){
  int fehler=0,geprueft=0;var c=CultureInfo.InvariantCulture;void Info(string t)=>Log("WAGEN | "+t);void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | WAGEN | "+t);}}
  string Z(float x)=>x.ToString("F2",c);Bereit();ton.stumm=true;
  Fahrt Neu(){var x=new Fahrt(0,0,2);x.k.gegner.Clear();x.k.gefahr=0;x.p.ort=x.MarktPosition(0);Check(x.WirtschaftAktivieren(),"Dorfwirtschaft");Einschiffen(x);InsBild(.016f,true);Mitspieler(.016f);x.DorfWetter=()=>new Vector4(0,16,0,1);return x;}
  void Schritt(Fahrt x,float dt){x.k.gegner.Clear();x.k.gefahr=0;x.p.hueter=1;x.Reisetick(dt,default,false,false,false,null,0);x.ausgabe.Clear();}

  // Neues Spiel: Der Vorort wird frei, ohne dass ein einzelner Schritt die ganze Suche trägt.
  var f=Neu();Soll(!f.MarktOrt(4),"Vorort ist im neuen Spiel noch nicht angeschlossen");int schritte=0;float spitze=0,summe=0;string gross="";var uhr=new System.Diagnostics.Stopwatch();
  while(schritte<6000&&!f.MarktOrt(4)){uhr.Restart();Zeitmarke.An=true;Zeitmarke.Beginn();Schritt(f,1/60f);Zeitmarke.M("Rest");Zeitmarke.An=false;float ms=(float)uhr.Elapsed.TotalMilliseconds;summe+=ms;if(ms>spitze)spitze=ms;if(ms>30&&gross.Length<900){gross+=" | "+schritte+": "+ms.ToString("F0",c);foreach(var x in Zeitmarke.Schritt)if(x.Value>5)gross+=", "+x.Key+" "+x.Value.ToString("F0",c);}schritte++;if(schritte%30==0)yield return null;}
  Info("Vorort nach "+schritte+" Schritten zu 1/60 s, zusammen "+summe.ToString("F0",c)+" ms, längster Schritt "+spitze.ToString("F0",c)+" ms, über 30 ms:"+(gross==""?" keiner":gross));
  Info("Rechenmaß "+f.KarrenArbeitGesamt+", je ms "+(f.KarrenArbeitGesamt/Mathf.Max(1,summe)).ToString("F0",c));
  Soll(f.MarktOrt(4)&&f.VorortMarktAktivieren(),"Vorort ist angeschlossen");Soll(schritte>5,"Die Suche verteilt sich auf mehrere Schritte");

  // O57: Zwei gleiche Spiele, eins davon mit künstlichen Pausen: Der Wagen muss im selben Schritt mit demselben Weg losfahren.
  var los=new string[2];for(int lauf=0;lauf<2;lauf++){
   f=Neu();int i=0;spitze=0;for(;i<12000&&f.Markt.routen.Count==0;i++){uhr.Restart();Schritt(f,1/60f);spitze=Mathf.Max(spitze,(float)uhr.Elapsed.TotalMilliseconds);if(lauf==1&&i%40==0)System.Threading.Thread.Sleep(15);if(i%60==0)yield return null;}
   los[lauf]="Schritt "+i+", "+(f.Markt.routen.Count==0?"kein Aufbruch":"Weg "+f.HandelswegLaenge(f.Markt.routen[0]).ToString("F4",c)+" m, "+f.Markt.routen[0].Weg.Count+" Punkte")+", Maß "+f.KarrenArbeitGesamt;Info("Aufbruch "+(lauf+1)+": "+los[lauf]+", längster Schritt "+spitze.ToString("F0",c)+" ms");
  }
  Soll(los[0]==los[1]&&!los[0].Contains("kein"),"Gleiches Spiel, gleicher Aufbruch");

  foreach(bool tier in new[]{false,true}){
   string wer=tier?"Zugtier":"Handwagen";f=Neu();for(int i=0;i<4;i++)Schritt(f,.05f);f.DorfProbeUhr(8);f.DorfProbeRuhe();f.Markt.zugtier=tier;if(tier){f.Markt.zugInit=true;f.Markt.zugFutter=f.Markt.zugWasser=3;}
   for(int i=0;i<8000&&f.Markt.routen.Count==0;i++){Schritt(f,.05f);if(i%200==0)yield return null;}
   if(f.Markt.routen.Count==0){Soll(false,wer+" fährt los");continue;}
   var l=HaendlerWagen;Handelsroute r=f.Markt.routen[0];int an0=0,halt0=0,brems0=0;var huf0=new int[4];var roll0=new float[2];float rad0=0,drehFehler=0,hoch=0,tief=0;bool erst=true;var boeden=new System.Collections.Generic.HashSet<string>();int stehend=0,schlaege=0;var hufAlt=new int[4];bool lebt=true;
   for(int i=0;i<520&&f.Markt.routen.Contains(r);i++){
    f.KarrenStellung(r,out var achse,out var pos);f.p.ort=f.g.Nahe(achse-(pos-achse).normalized*4,.36f,f.Offen,f.g.altar.P);
    if(i==400)r.Angehalten=true;Schritt(f,.05f);if(i>=400&&f.Markt.routen.Contains(r))r.Angehalten=true;InsBild(.05f,i==0);Mitspieler(.05f);if(i%10==0)yield return null;
    if(!l.Aktiv){if(i>3)lebt=false;continue;}
    if(erst){erst=false;an0=l.Angefahren;halt0=l.Gehalten;brems0=l.Gebremst;rad0=r.Radweg;for(int k=0;k<2;k++)roll0[k]=l.Rollweg[k];for(int k=0;k<4;k++)huf0[k]=hufAlt[k]=l.Aufgesetzt[k];continue;}
    hoch=Mathf.Max(hoch,l.Schub);tief=Mathf.Min(tief,l.Schub);if(r.Tempo>.5f)drehFehler=Mathf.Max(drehFehler,Mathf.Abs((l.Drehung[0]+l.Drehung[1])*.5f*Wagenlage.Halbmesser-r.Tempo));boeden.Add(l.Boden[0].ToString());
    for(int k=0;k<4;k++){int n=l.Aufgesetzt[k]-hufAlt[k];hufAlt[k]=l.Aufgesetzt[k];schlaege+=n;if(r.Tempo<.05f)stehend+=n;}
   }
   float weg=r.Radweg-rad0,links=l.Rollweg[0]-roll0[0],rechts=l.Rollweg[1]-roll0[1];
   Info(wer+" | Weg "+Z(weg)+" m, Räder "+Z(links)+" / "+Z(rechts)+" m, Boden "+string.Join(" ",boeden)+", Masse "+l.Masse.ToString("F0",c)+" kg, Schub "+Z(tief)+" bis "+Z(hoch)+", angefahren "+(l.Angefahren-an0)+", gebremst "+(l.Gebremst-brems0)+", gehalten "+(l.Gehalten-halt0)+", Drehung gegen Tempo höchstens "+Z(drehFehler)+" m/s");
   Soll(lebt&&weg>5,wer+": Werte da, solange der Wagen im Bild ist");Soll(Mathf.Abs((links+rechts)*.5f-weg)<weg*.1f+.3f,wer+": Räder rollen den gefahrenen Weg ab");
   Soll(l.Gehalten>halt0&&r.Tempo<.05f&&Mathf.Abs(l.Drehung[0])<.05f,wer+": Halt gezählt, Räder stehen");Soll(l.Gebremst>brems0,wer+": Bremsen gezählt");
   Soll(l.Stueck==f.HandelsFrachtMenge(r)&&Mathf.Approximately(l.Masse,280+35*l.Stueck),wer+": Last stimmt mit der Fracht überein, "+l.Stueck+" Stück");
   if(tier){int a=9999,b=0;for(int k=0;k<4;k++){int n=l.Aufgesetzt[k]-huf0[k];a=Mathf.Min(a,n);b=Mathf.Max(b,n);}Info("Hufschläge "+schlaege+", je Bein "+a+" bis "+b+", je Meter "+Z(schlaege/Mathf.Max(1,weg))+", im Stand "+stehend);Soll(l.Zugtier&&a>3&&b-a<=2,"Alle vier Hufe schlagen gleich oft");Soll(stehend<=4,"Im Stand kein Hufschlag");}
   else Soll(!l.Zugtier&&schlaege==0,"Ohne Zugtier kein Hufschlag");
  }
  Info("Ergebnis: "+geprueft+" geprüft, "+fehler+" Abweichungen");Log("PRÜFUNG wagenprobe beendet");Application.Quit(fehler>0?1:0);
 }
}
}
