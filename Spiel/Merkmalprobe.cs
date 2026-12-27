#if ASCHFLUT_PROBE || UNITY_STANDALONE || UNITY_EDITOR
using System.Collections;
using UnityEngine;
namespace Aschflut {
// --charakterprobe --teil merkmale: Zeichen, Volksmerkmale, Schmuck, Haltung und Startkleidung in Bildern (O34, O35).
public partial class Ablauf {
 IEnumerator ErMerkmalprobe(){
  bool mann=Flag("--mann");er=new Erstellentwurf{mann=mann,kopf=int.Parse(Arg("--kopf","0"))};er.g.volk=int.Parse(Arg("--volk","0"));er.g.name="Mirane";ErSichern();ErBeginne();yield return ErWarte();
  IEnumerator Bild(string n,int ansicht,float drehung,int gang=0,int bilder=14){ErZeigen();erAnsicht=ansicht;erDrehung=drehung;erGangNr=gang;erPoseZeit=0;yield return ErRuhig(bilder);versteckt=true;Bildgang(1/30f);Foto(n,bQA,hQA);versteckt=false;Bildgang(1/30f);}
  for(int i=0;i<Merkmale.ZeichenNamen.Length;i++){er.g.zeichen=i;er.g.zeichenton=i%Merkmale.ZeichentonNamen.Length;yield return Bild("zeichen"+i,2,i%2==0?0:28);}er.g.zeichen=0;
  int volk=er.g.volk;for(int v=0;v<3;v++)for(int i=1;i<Merkmale.JeVolk;i++){er.g.volk=v;er.g.merkmal=i;yield return Bild("merkmal"+v+i,2,18);}er.g.volk=volk;er.g.merkmal=0;
  for(int i=2;i<5;i++){er.g.ohr=i;er.g.stirn=i-1;er.g.metall=i-2;yield return Bild("schmuck"+i,2,38);yield return Bild("schmuck"+i+"-seite",3,0);}
  foreach(var m in new[]{-1f,1f}){for(int i=0;i<Figurform.Anzahl;i++)er.g.Setze(i,m);yield return Bild("schmuck-grenze"+(m<0?"m":"p"),2,30,0,24);}
  for(int i=0;i<Figurform.Anzahl;i++)er.g.Setze(i,0);
  yield return Bild("schmuck-gehen",2,20,2,17);er.g.ohr=0;er.g.stirn=0;
  for(int i=0;i<Merkmale.HaltungNamen.Length;i++){er.g.haltung=i;yield return Bild("haltung"+i,0,70,0,20);yield return Bild("haltung-gehen"+i,0,70,2,19);}er.g.haltung=0;
  for(int k=0;k<4;k++){er.klasse=k;er.g.tracht=k+1;ErRuestung();yield return Bild("start"+k,0,14,0,20);yield return Bild("start-nah"+k,1,14);}
 }
 // Ohne Welt: Fassung 3, alte Fassungen, Startausrüstung ohne Münzgewinn
 void ErMerkmaldaten(){
  for(int v=0;v<3;v++)for(int i=0;i<36;i++){
   var g=new Eigenfigur{version=Eigenfigur.Version,name="Wert",volk=v,zeichen=i%Merkmale.ZeichenNamen.Length,zeichenton=i%5,merkmal=i%4,ohr=i%5,stirn=i%4,metall=i%4,haltung=i%5};
   Check(g.Fehler()==null,"Merkmale "+g.Fehler());var k=JsonUtility.FromJson<Eigenfigur>(JsonUtility.ToJson(g));Check(k.Gleich(g)&&k.Fehler()==null,"Merkmale lesen");k.haltung=(k.haltung+1)%5;Check(!k.Gleich(g),"Haltung zählt beim Vergleich");
  }
  Check(new Eigenfigur{version=Eigenfigur.Version,name="Wert",zeichen=99}.Fehler()!=null&&new Eigenfigur{version=Eigenfigur.Version,name="Wert",metall=-1}.Fehler()!=null,"Falsche Werte abgelehnt");
  var zwei=JsonUtility.FromJson<Eigenfigur>("{\"version\":2,\"name\":\"Marla\",\"volk\":1,\"tracht\":2}");Check(zwei.Fehler()==null&&zwei.zeichen==0&&zwei.ohr==0&&zwei.haltung==0,"Fassung 2");
  string Kraft(int n){var f=new Fahrt(1,0,2,5);f.s.gestalt=new Eigenfigur{version=Eigenfigur.Version,name="Wert",zeichen=n,merkmal=n,ohr=n,stirn=n,metall=n,haltung=n};f.Werte(true);return JsonUtility.ToJson(f.fx)+f.p.hp;}
  Check(Kraft(0)==Kraft(3),"Merkmale ohne Vorteil");
  for(int k=0;k<Startausruestung.Klassen;k++)for(int h=0;h<Herkunft.Anzahl;h++){
   var f=new Fahrt(k%3,0,2,40+k);f.s.stil=k;f.s.herkunft=h;f.s.platz=6;f.s.figurenId=Reisegesicht.Id(k%3);f.s.gestalt=new Eigenfigur{version=Eigenfigur.Version,name="Start"};int vorher=f.Markt.muenzen,splitter=f.s.splitter;
   Startausruestung.Geben(f,k);f.Werte(true);var l=Startausruestung.Liste(k,h);
   foreach(var z in l){Check(!string.IsNullOrEmpty(z.name)&&!string.IsNullOrEmpty(z.text),"Liste vollständig");Check(z.bild=="trank_rubin"||u.Bild("Gegenstaende/"+z.bild),"Eigenes Bild "+z.bild);}
   for(int slot=0;slot<3;slot++){
    var a=f.s.Getragen(slot);Check(a!=null&&a.name==l[1+slot].name&&FundKennung(a)==l[1+slot].bild&&Startausruestung.Gueltig(a),"Gezeigt gleich übergeben "+slot);
    f.s.aktiv[slot]=0;Check(!f.FundVerkaufen(a)&&f.s.Finde(a.id)==a,"Startstück unverkäuflich");int altLevel=f.s.level;f.s.level=Spirale.WeltStufe;int hoch=f.SplitterAus(a);f.s.level=altLevel;Check(a.Splitter==0&&f.SplitterAus(a)==0&&hoch==0&&f.StaubAus(a)==0,"Kein Splitter und kein Schmiedestaub");Check(l[1+slot].text.EndsWith("Gegenstandsstufe "+a.Gegenstandsstufe+"."),"Gezeigte Stufe stimmt: "+l[1+slot].text);f.s.aktiv[slot]=a.id;
   }
   Check(f.p.traenke==3&&l[5].name.StartsWith("3 ")&&f.Markt.muenzen==vorher&&f.s.splitter==splitter&&l[8].name.StartsWith(vorher+" "),"Tränke und Münzen wie gezeigt");
   Check(f.s.wegbrot==Startausruestung.Brot&&f.s.wegwasser==Startausruestung.Wasser,"Brot und Wasser");
   Check(!f.WegzehrungNutzen(false,out _)&&f.s.wegbrot==Startausruestung.Brot,"Brot bleibt bei vollem Leben");f.p.hp=f.fx.hp*.4f;Check(f.WegzehrungNutzen(false,out string text)&&f.p.hp>f.fx.hp*.6f&&f.s.wegbrot==Startausruestung.Brot-1,"Brot heilt: "+text);
   Check(Spielstand.Speichere(f,out string fehler),"Startstand "+fehler);var s=Spielstand.Lade(6,out fehler);Check(s!=null&&s.wegbrot==Startausruestung.Brot-1&&s.Getragen(0).start==1+k*3,"Startstand laden "+fehler);
  }
  Check(!Startausruestung.Gueltig(new Fund{start=2,slot=0})&&!Startausruestung.Gueltig(new Fund{start=99}),"Falsches Startstück abgelehnt");
 }
}
}
#endif
