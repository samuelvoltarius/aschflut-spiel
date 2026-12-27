using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // "--postprobe": Paket mit dem Wagen, Verkauf gegen Nachnahme, Bestellung, Rücksendung, Laden mittendrin, alles genau einmal.
 IEnumerator Postprobe(){
  int fehler=0,geprueft=0;var c=CultureInfo.InvariantCulture;void Info(string t)=>Log("POST | "+t);void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | POST | "+t);}}
  Bereit();ton.stumm=true;string text;
  Fahrt Neu(Chronik stand=null){var x=new Fahrt(0,0,2,stand:stand);x.k.gegner.Clear();x.k.gefahr=0;if(stand==null){x.p.ort=x.MarktPosition(0);Check(x.WirtschaftAktivieren(),"Dorfwirtschaft");}
   Einschiffen(x);InsBild(.016f,true);Mitspieler(.016f);x.DorfWetter=()=>new Vector4(0,16,0,1);if(stand==null){for(int i=0;i<4;i++)x.Tick(.05f);x.DorfProbeUhr(8);x.DorfProbeRuhe();}return x;}
  Fahrt Geladen(Fahrt x){x.FolgenSichern();x.DorfSichern();x.AuftragsbuchSichern();x.StoerungSichern();x.WegleuteSichern();x.PostSichern();return Neu(JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(x.s)));}
  bool Lauf(Fahrt x,float sek,Func<bool> bis=null){for(float t=0;t<sek;t+=.05f){if(!x.DorfArbeitszeit("dorf.feldkraft"))x.DorfProbeUhr(8);x.k.gegner.Clear();x.k.gefahr=0;x.p.hueter=1;if(x.p.hp<1)x.p.hp=1;x.Tick(.05f);if(bis!=null&&bis())return true;}return bis==null;}
  int Ware(Fahrt x,int w){int n=x.s.vorrat[w];for(int o=0;o*6+w<x.Markt.bestand.Length;o++)n+=x.Markt.bestand[o*6+w];foreach(var r in x.Markt.routen)if(r.AgrarFracht==0&&r.Art==w)n+=r.Menge;foreach(var q in x.Post.liste)if(q.ware==w&&!q.abgeholt)n+=q.menge;return n;}
  void Hin(Fahrt x,int markt){x.p.ort=x.MarktPosition(markt);x.k.gefahr=0;}
  void Lage(Fahrt x,string wo){string t="";foreach(var q in x.Post.liste)t+=" ["+q.id+" "+q.art+" "+q.von+"→"+q.nach+" Stand "+q.stand+" Ort "+q.ort+"]";Info(wo+" | Wagen "+(x.Markt.routen.Count>0?x.Markt.routen[0].Start+"→"+x.Markt.routen[0].Ziel+" "+(x.Markt.routen[0].Fortschritt*100).ToString("F0",c)+" %":"am Markt "+x.Markt.standort)+t);}
  const int W=2,V=3;var f=Neu();f.s.vorrat[W]=10;f.s.vorrat[V]=6;f.Markt.muenzen=100;f.Post.liste.Clear();f.Post.anfrageAb=1e8f;Hin(f,0);int alle=Ware(f,W);
  Soll(Lauf(f,300,()=>f.Markt.routen.Count==0&&f.Markt.standort==0),"Wagen steht am ersten Markt");f.Markt.wartezeit=30;Hin(f,0);
  Soll(!f.PostPaket(0,W,1,true,out text)&&!f.PostPaket(1,W,7,true,out text)&&!f.PostPaket(1,W,f.s.vorrat[W]+1,true,out text)&&!f.PostPaket(1,5,f.s.vorrat[5]+1,true,out text)&&f.Markt.muenzen==100&&f.Post.liste.Count==0,"Falsches Ziel, zu viel und fehlende Ware kosten nichts");
  Soll(f.PostPaket(1,W,3,true,out text)&&f.s.vorrat[W]==7&&f.Markt.muenzen==99,"Paket zum Verkauf aufgegeben: "+text);var verkauf=f.Post.liste[0];
  Soll(f.PostPaket(1,W,2,false,out text),"Paket postlagernd aufgegeben");var lager=f.Post.liste[1];Soll(f.PostBestellen(1,V,2,out text)&&f.Markt.muenzen==97,"Bestellung aufgegeben");var wunsch=f.Post.liste[2];
  Hin(f,1);Soll(!f.PostHolen(lager.id,out text)&&f.PostHier(1).Count==0,"Unterwegs: am Ziel liegt noch nichts");f.p.ort=f.g.altar.P;
  Soll(Lauf(f,200,()=>verkauf.ort==-1&&lager.ort==-1)&&f.Markt.routen.Count==1,"Der Wagen nimmt beide Pakete mit");Lage(f,"geladen");Soll(Ware(f,W)==alle,"Warenmenge gleich "+alle);
  Soll(Lauf(f,200,()=>wunsch.stand==2)&&verkauf.stand==0,"Der Brief ist schneller als der Wagen");Lage(f,"Brief da");
  Soll(Lauf(f,300,()=>f.Markt.routen.Count==1&&f.Markt.routen[0].Fortschritt>.4f),"Wagen unterwegs");var halt=f.Markt.routen[0];halt.Angehalten=true;Lauf(f,20);Soll(verkauf.stand==0&&verkauf.ort==-1,"Steht der Wagen, wartet auch das Paket");halt.Angehalten=false;
  f=Geladen(f);verkauf=f.PostVon(verkauf.id);lager=f.PostVon(lager.id);Soll(verkauf!=null&&lager!=null&&verkauf.ort==-1&&f.Markt.routen.Count==1&&Ware(f,W)==alle,"Laden unterwegs: Pakete bleiben auf dem Wagen");
  int muenzen=f.Markt.muenzen;Soll(Lauf(f,500,()=>lager.stand==1)&&verkauf.stand==2,"Pakete angekommen");Lage(f,"angekommen");var geld=f.Post.liste.Find(q=>q.gold>0);Soll(geld!=null&&geld.gold>0&&f.Markt.muenzen==muenzen&&Ware(f,W)==alle,"Erlös kommt als Brief: "+geld?.gold+" Münzen");
  Hin(f,1);int vor=f.s.vorrat[W];Soll(f.PostHolen(lager.id,out text)&&f.s.vorrat[W]==vor+2&&!f.PostHolen(lager.id,out _)&&f.s.vorrat[W]==vor+2,"Postlagernd genau einmal abgeholt: "+text);
  if(geld!=null){Lauf(f,200,()=>geld.stand==1);Hin(f,0);int m=f.Markt.muenzen;Soll(f.PostHolen(geld.id,out text)&&f.Markt.muenzen==m+geld.gold&&!f.PostHolen(geld.id,out _),"Erlös genau einmal: "+text);}
  // Bestellung: der Wagen bringt sie beim nächsten Weg zurück.
  var ware=f.Post.liste.Find(q=>q.ware==V);Soll(ware!=null&&ware.nachnahme>0,"Bestellung gepackt, Nachnahme "+ware?.nachnahme);f.p.ort=f.g.altar.P;
  if(ware!=null){int v=Ware(f,V);Soll(Lauf(f,1500,()=>ware.stand==1),"Bestellung zugestellt");Lage(f,"Bestellung");Hin(f,0);f.Markt.muenzen=ware.nachnahme-1;Soll(!f.PostHolen(ware.id,out text)&&ware.stand==1,"Zu wenig Geld: "+text);f.Markt.muenzen=100;
   var h=Geladen(f);Hin(h,0);int hv=h.s.vorrat[V];Soll(h.PostHolen(ware.id,out text)&&h.s.vorrat[V]==hv+2&&h.Markt.muenzen==100-ware.nachnahme,"Bezahlt und abgeholt: "+text);
   f=Neu(f.s);ware=f.PostVon(ware.id);Hin(f,0);Soll(f.PostZurueck(ware.id,out text)&&!f.PostZurueck(ware.id,out _)&&f.Post.liste.FindAll(q=>q.bezug==ware.id).Count==1,"Ablehnen schickt genau einmal zurück");var z=f.Post.liste.Find(q=>q.bezug==ware.id);f.p.ort=f.g.altar.P;
   Soll(Lauf(f,2400,()=>z.stand==2)&&Ware(f,V)==v&&f.Markt.muenzen==100,"Rückware liegt wieder im Markt, kein Geld geflossen");}
  // Frist: nach der ersten Rücksendung wartet das Paket ohne Verfall.
  Hin(f,0);f.s.vorrat[W]=5;alle=Ware(f,W);Soll(f.PostPaket(1,W,1,false,out text),"Drittes Paket");var p=f.Post.liste[f.Post.liste.Count-1];f.p.ort=f.g.altar.P;float lz=0,ln=0;bool li=Lauf(f,2400,()=>{if((lz+=.05f)>ln){ln+=100;var r=f.Markt.routen.Count>0?f.Markt.routen[0]:null;Info("  "+lz.ToString("F0",c)+" s "+(r==null?"am Markt "+f.Markt.standort+" wartet "+f.Markt.wartezeit.ToString("F0",c)+" "+f.HandelsHalt:r.Start+"→"+r.Ziel+" "+(r.Fortschritt*100).ToString("F0",c)+" % Tempo "+r.Tempo.ToString("F1",c)+" gesperrt "+r.WegGesperrt+" Panne "+r.Panne+" fest "+r.Festgefahren+" Rast "+r.RastZeit.ToString("F0",c)+" Phase "+r.UeberfallPhase+" "+f.HaendlerTut+" "+f.KarrenHaltGrund));}return p.stand==1;});Soll(li,"Liegt bereit");p.frist=f.FolgenZeitpunkt;Lauf(f,2);var zu=f.Post.liste.Find(q=>q.bezug==p.id);
  Soll(p.stand==2&&zu!=null&&Ware(f,W)==alle,"Frist vorbei: Paket geht zurück");if(zu!=null){Soll(Lauf(f,2400,()=>zu.stand==1)&&zu.frist==0&&zu.nach==0,"Rücksendung liegt am Aufgabeort ohne Verfall");Hin(f,0);Soll(!f.PostZurueck(zu.id,out _)&&f.PostHolen(zu.id,out text)&&Ware(f,W)==alle,"Rücksendung abgeholt: "+text);}
  // Knappheit wird durch einen Brief bekannt.
  f.Markt.bestand[6+4]=0;f.Post.anfrageAb=0;Soll(Lauf(f,300,()=>f.Post.liste.Exists(q=>q.art=="anfrage"&&q.stand==1)),"Der Markt schreibt, was ihm fehlt");Lauf(f,5);Soll(f.Post.liste.FindAll(q=>q.art=="anfrage").Count==1,"Nur ein Brief");
  // Bilder der drei Blätter
  Hin(f,0);f.s.vorrat[W]=5;f.PostPaket(1,W,2,true,out _);yield return StoerungBild(f);foreach(var bild in new[]{0,1,2}){Hin(f,0);f.k.gefahr=0;if(fenster!="post")Fenster("post");postReiter=bild;postWahl=0;postMeldung="";Bildgang(.016f);Bildgang(.016f);yield return null;Bildgang(.016f);Foto("Post_"+bild,1280,800);yield return null;}Fenster("");
  var alt=Neu(new Chronik());Soll(alt.Post.liste.Count==0&&alt.PostSpeicherOk,"Alter Stand ohne Post lädt");f.s.post="{kaputt";var kap=Neu(JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));Lauf(kap,2);kap.PostSichern();Soll(!kap.PostSpeicherOk&&kap.s.post=="{kaputt","Unlesbarer Text bleibt erhalten");
  // Antwort des Servers lesen, ohne Verbindung
  long jetzt=1000000;NetzPostMeldung("post","{\"typ\":\"post\",\"jetzt\":1000000,\"sendungen\":[{\"id\":7,\"art\":\"paket\",\"von\":3,\"vonName\":\"Ilva <b>\",\"an\":2,\"betreff\":\"Holz\",\"text\":\"Zeile\\nzwei\",\"waren\":[{\"ware\":\"holz\",\"name\":\"Holz\",\"menge\":4}],\"stuecke\":[{\"id\":9,\"name\":\"Alte Klinge\",\"gegenstandsstufe\":6}],\"gold\":5,\"zustellung\":999000,\"frist\":1100000,\"danach\":\"zurueck\",\"gelesen\":false,\"abgeholt\":false},{\"id\":8,\"art\":\"auktion\",\"von\":0,\"vonName\":\"Auktionshaus\",\"betreff\":\"Verkauft\",\"text\":\"\",\"waren\":[],\"stuecke\":[],\"gold\":3,\"zustellung\":1000600,\"frist\":null,\"gelesen\":false,\"abgeholt\":false}]}");
  Soll(netzPost?.sendungen?.Length==2&&netzPostNeu==1,"Serverpost gelesen");if(netzPost?.sendungen?.Length==2){var a=NetzPostKarte(netzPost.sendungen[0],jetzt);var b=NetzPostKarte(netzPost.sendungen[1],jetzt);Info(a.von+" | "+a.anhang+" | "+a.stand+" || "+b.von+" | "+b.anhang+" | "+b.stand);Soll(a.anhang=="4 × Holz, Alte Klinge (Stufe 6), 5 Münzen"&&a.kannHolen&&a.zurueck&&a.von.IndexOf('<')<0&&!b.kannHolen&&b.von=="Auktionshaus"&&a.stand=="liegt noch 2 Tage, dann zurück"&&b.text.StartsWith("Noch unterwegs")&&!b.neu&&b.stand=="kommt in 10 Min.","Karten stimmen");}
  netzPostText[0]="Ilva";netzPostText[1]="Gruß";Soll(NetzPostFehlt()!="","ohne Text und Anhang fehlt etwas");netzPostText[2]="x";Soll(NetzPostFehlt()==""&&!NetzPostSenden(),"Brief vollständig; ohne Verbindung wird nichts gesendet");NetzPostLoeschen();
  Info("Ergebnis: "+geprueft+" geprüft, "+fehler+" Abweichungen");Log("PRÜFUNG postprobe beendet");Application.Quit(fehler>0?1:0);
 }
 IEnumerator StoerungBild(Fahrt f){for(int i=0;i<30;i++){f.k.gegner.Clear();yield return null;}}
}
}
