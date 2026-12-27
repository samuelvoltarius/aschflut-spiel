using System.Collections;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
// Proben zu Mäusen und Katzen: --maeuseprobe prüft Aushang, Hilfe, Lohn und Laden; --kettenjahr --mausreihe misst verschiedene Stärken.
public partial class Ablauf {
 IEnumerator Mausreihe(string text){
  var de=CultureInfo.InvariantCulture;float frass0=MausRegel.Frass,fort0=MausRegel.Fort;
  foreach(int art in new[]{0,1,2})foreach(var (versuch,frass,tage) in new[]{(1,0f,14f),(0,frass0,1/(24*fort0)),(2,frass0,14f)}){
   int n=versuch==0?12:1;float pKorn=0,pMehl=0;float korn=0,mehl=0,brot=0,hunger=0,aushang=0,teuer=0,geerntet=0;int schlimm=0;bool gut=true;
   for(int salz=0;salz<n;salz++){
    MausRegel.Frass=frass;MausRegel.Fort=1/(tage*24);MausRegel.Salz=salz*100;
    var x=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(text));x.KetteFern=true;x.MausVersuch=versuch;var w=x.Wirtschaft.buch;var vor=new bool[KettenRegel.Anzahl];int hier=0;
    for(int tag=1;tag<=48;tag++){
     for(float t=0;t<TalfaunaTal.TagLaenge;t+=.5f){int b=w.Tag;for(int i=0;i<KettenRegel.Anzahl;i++)vor[i]=x.Dorfkette.leute[i].hungerTage>0;float z=x.k.zeit;Wetterlauf.Bei(z,out _,out float regen,out _,out _);float r=art==1?0:art==2?.55f:regen;x.KetteFernlauf(.5f,new Vector4(r,12+Weltzeit.Saisonwaerme(z)-2*r,r>.8f?.8f:0,art==1?6:2+10*r));if(w.Tag>b)for(int i=0;i<KettenRegel.Anzahl;i++)if(i!=4&&vor[i])hier++;}
     for(int i=0;i<Fahrt.KatzenOrte;i++)if(x.MausAushang(i))aushang++;teuer+=w.Preis(0,"brot");pKorn+=w.Preis(0,"getreide");pMehl+=w.Preis(0,"mehl");
    }
    gut&=w.Bilanz()==null;korn+=x.Dorfkette.mausKorn;mehl+=x.Dorfkette.mausMehl;brot+=w.Zugang("brot");geerntet+=w.Zugang("getreide");hunger+=hier;schlimm=Mathf.Max(schlimm,hier);
   }
   Log("MAUSREIHE | "+new[]{"wechselhaft","trocken","nass"}[art]+" | "+(versuch==1?"ohne Mäuse":versuch==2?"nie eine Katze":"normal")+", Fraß "+frass.ToString("F4",de)+" | je Lauf: gefressen "+(korn/n).ToString("F1",de)+" Korn "+(mehl/n).ToString("F1",de)+" Mehl von "+(geerntet/n).ToString("F0",de)+" Korn, Aushangtage "+(aushang/n).ToString("F1",de)+", Brot "+(brot/n).ToString("F0",de)+", Preis im Mittel Korn "+(pKorn/n/48).ToString("F2",de)+" Mehl "+(pMehl/n/48).ToString("F2",de)+" Brot "+(teuer/n/48).ToString("F2",de)+", Hungertage "+(hunger/n).ToString("F1",de)+" (höchstens "+schlimm+" von 288)"+(gut?"":" ABWEICHUNG Bilanz"));yield return null;
  }
  MausRegel.Frass=frass0;MausRegel.Fort=fort0;MausRegel.Salz=0;Log("JAHR | Ende, Abweichungen 0");
 }
 IEnumerator Maeuseprobe(){
  int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"MAUS | ok | ":"ABWEICHUNG | MAUS | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);var wetter=new Vector4(0,14,0,1);f.DorfWetter=()=>wetter;
  for(int i=0;i<9000&&f.Dorfkette==null;i++){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(.1f);}if(f.Dorfkette==null){Log("ABWEICHUNG | MAUS | keine Kette");Application.Quit(2);yield break;}
  float fort0=MausRegel.Fort;MausRegel.Fort=0;Soll(Spielstand.Speichere(f,out _),"Gespeichert");string text=JsonUtility.ToJson(Spielstand.Lade(0,out _,true));
  // Ein Stand ohne Mäuse ist ein alter Stand.
  var alt=JsonUtility.FromJson<Chronik>(text);var ks=JsonUtility.FromJson<KettenStand>(alt.kette);ks.maeuse.Clear();alt.kette=JsonUtility.ToJson(ks).Replace("\"maeuse\":[],","");
  var x=new Fahrt(0,0,2,stand:alt);x.KetteFern=true;Soll(x.KetteSpeicherOk&&x.KatzeDa(0)&&x.KatzeDa(1)&&x.KatzeDa(2),"Alter Stand beginnt mit drei Katzen");
  var w=x.Wirtschaft.buch;void Fern(float tage){for(float t=0;t<tage*TalfaunaTal.TagLaenge;t+=.5f)x.KetteFernlauf(.5f,wetter);}
  void Korn(){w.Mitbringen(KettenRegel.Ackerhof,"getreide",60);}
  Korn();Fern(2);Soll(x.Dorfkette.mausKorn==0&&!x.MausAushang(0),"Mit Katze keine Mäuse");
  Soll(x.KatzeFort(0,"Probe.")&&!x.KatzeFort(0,"Probe.")&&!x.KatzeDa(0),"Katze läuft einmal fort");Fern(1.9f);Soll(x.MausAushang(0)&&x.MausBefall(0)>=MausRegel.Aushang,"Aushang nach knapp zwei Tagen, Befall "+x.MausBefall(0).ToString("F2")+", Lohn "+x.MausLohn(0));
  x.KetteSichern();var y=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(x.s)));y.KetteFern=true;Soll(y.MausAushang(0)&&y.MausLohn(0)==x.MausLohn(0)&&y.MausBefall(0)==x.MausBefall(0),"Aushang und Lohn überstehen das Laden");
  int nr=x.KatzeNummer(0);Fern(4.2f);Soll(x.KatzeDa(0)&&x.KatzeNummer(0)==nr+1&&!x.MausAushang(0)&&x.MausLohn(0)==0,"Das Dorf besorgt selbst eine Katze, gefressen "+x.Dorfkette.mausKorn+" Korn");Soll(w.Bilanz()==null,"Buch stimmt");
  // Der Spieler bringt eine Katze: genau einmal Lohn.
  int gold=y.Markt.muenzen,lohn=y.MausLohn(0);Soll(y.KatzeKommt(0,true)&&y.Markt.muenzen==gold+lohn&&!y.KatzeKommt(0,true)&&y.Markt.muenzen==gold+lohn,"Lohn für die gebrachte Katze genau einmal: "+lohn);Soll(y.Wirtschaft.buch.Bilanz()==null,"Buch stimmt nach dem Lohn");
  // Vor Ort: Fallen mit Holz.
  var b=f.Wirtschaft.buch;f.KatzeFort(0,"Probe.");b.Mitbringen(KettenRegel.Ackerhof,"getreide",60);for(float t=0;t<2.2f*TalfaunaTal.TagLaenge&&!f.MausAushang(0);t+=.1f){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(.1f);if((int)(t*10)%600==0)yield return null;}
  Soll(f.MausAushang(0),"Aushang in der Szene");f.p.ort=f.g.Nahe(f.KatzenOrt(0),.35f,true,f.KatzenOrt(0));f.k.gegner.Clear();Soll(f.MausNahe()==0,"Am Kornspeicher");
  int holz=b.Frei("spieler","holz");if(holz>0)b.Verbrauchen("spieler","holz",holz);Soll(!f.MausFallen(0)&&f.MausAushang(0),"Ohne Holz keine Fallen: "+f.KetteSpielerGrund);b.Mitbringen("spieler","holz",1);
  versteckt=false;fenster="";for(int i=0;i<8;i++){f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;Rahmen(.016f,1440,900);yield return null;}Foto("maeuse-aushang",1440,900);Soll(f.MausNahe()==0,"Beim Bild noch am Speicher");
  gold=f.Markt.muenzen;lohn=f.MausLohn(0);Soll(f.MausFallen(0)&&f.MausBefall(0)==0&&!f.KatzeDa(0)&&b.Frei("spieler","holz")==0&&f.Markt.muenzen==gold+lohn&&!f.MausFallen(0),"Fallen gestellt, Lohn "+lohn+" einmal, Katze fehlt weiter");Soll(b.Bilanz()==null,"Buch stimmt");
  MausRegel.Fort=fort0;Log("MAUS | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
