using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// Das Tier des Wildhüters in der gemeinsamen Welt prüfen (O66): Ansichten (Teil von --oberflaechenprobe --teil netzwelt) und Durchlauf (--muehlennetzprobe --teil tier gegen Server/muehlenprobe.py).
public partial class Ablauf {
 static string TierProbe(int von,string art,Vector2 o,string aktion="ruhe",int hp=94,string lage="wach",int schild=0,float rest=0,float blick=0)=>
  "{\"typ\":\"gefaehrte\",\"id\":"+(3000000+von)+",\"von\":"+von+",\"art\":\""+art+"\",\"name\":\""+(art=="baer"?"Braunbär":"Wolf")+"\",\"x\":"+Punktzahl(o.x)+",\"z\":"+Punktzahl(o.y)+",\"blick\":"+Punktzahl(blick)+",\"aktion\":\""+aktion+"\",\"hp\":"+hp+",\"maxhp\":"+(art=="baer"?165:94)+",\"lage\":\""+lage+"\",\"schild\":"+schild+",\"rest\":"+Punktzahl(rest)+"}";
 static string Punktzahl(float x)=>x.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
 IEnumerable Netztierseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll,NetzFigur ich,Weltleitung netz,Action<Vector2> Hin){
  string rolleVor=weltprobeRolle;var ortVor=fahrt.p.ort;var f=fahrt;var mitte=f.g.altar.P;
  int Raus(string soll){int n=0;while(netz.Pruefausgang(out var s))if(s.Contains(soll))n++;return n;}
  void Leer(){hilfeAus.Clear();hilfeOffen=null;hilfeTakt=0;hilfeMeldung="";hilfeSchlecht=false;netzAusstehend="";netzHinweis="";meldungBis=0;}
  void Lauf(int n){for(int i=0;i<n;i++)Bildgang(.016f);}
  Vector2 stand=mitte;for(int i=0;i<24;i++){var q=mitte+Fahrt.Richtung(i*.26f)*9;if(f.g.Frei(q,1.6f,false)&&f.g.Frei(q+Vector2.up*2.6f,.8f,false)){stand=q;break;}}
  Vector2 V(float seite,float vor){var d=Fahrt.Richtung(f.p.winkel);return stand+d*vor+new Vector2(-d.y,d.x)*seite;}
  Fenster("");Leer();Hin(stand);NetzTierLoeschen();weltprobeRolle=ich.rolle="wildhueter";netzKuensteGefragt=true;netzZiel=0;
  Soll(!NetzFuehrtTier,"ohne Liste vom Server kein Tier");Raus("");Prueftaste(KeyCode.Alpha0);Soll(fenster==""&&Raus("tier")==0,"und die Taste 0 tut nichts");
  string wege=WegProbe(Netzklassen.Von("wildhueter"),3);wege=wege.Substring(0,wege.Length-1)+",\"tiere\":[{\"art\":\"wolf\",\"name\":\"Wolf\",\"leben\":94,\"biss\":18,\"pause\":0.95,\"lauf\":7.4},{\"art\":\"baer\",\"name\":\"Braunbär\",\"leben\":165,\"biss\":22,\"pause\":1.35,\"lauf\":6.2}]}";
  NetzMeldung(wege);Soll(NetzFuehrtTier&&netzTierarten.Length==2,"zwei Tiere vom Server");
  yield return Seite("tier_keins",()=>{Lauf(10);StartKamera();},null);
  Raus("");Prueftaste(KeyCode.Alpha0);Soll(fenster=="netztier","Taste 0 öffnet das Tier");
  yield return Seite("tier_wahl",()=>Leer(),null);Raus("");Soll(ProbeKlick("Rufen"),"Rufen geklickt");string los="";while(netz.Pruefausgang(out var s))if(s.Contains("tierRufen"))los=s;Soll(los.Contains("\"art\":\"")&&f.Netztiere.Count==0,"geht an den Server, bis zur Antwort steht kein Tier da: "+los);
  yield return Seite("tier_abgelehnt",()=>{Leer();HilfeSage("Erst nach dem Kampf.",true);},null);Fenster("");Leer();
  NetzMeldung(TierProbe(7,"wolf",V(1.4f,2.4f)));Soll(NetzMeinTier!=null&&f.NetzRaum==NetzMeinTier.raum,"das Tier ist da");
  yield return Seite("tier_wolf",()=>{Hin(stand);Lauf(30);},null);
  yield return Seite("tier_kampf",()=>{NetzMeldung(TierProbe(7,"wolf",V(.6f,3.4f),"schlag",61,"wach",24,0,40));Hin(stand);NetzMeinTier.bissAb=0;Lauf(8);},null);
  Soll(NetzMeinTier.koerper.hiebe>0&&NetzTierZustand(NetzMeinTier)=="Kämpft mit dir","Biss gezeigt, "+NetzTierZustand(NetzMeinTier));
  yield return Seite("tier_verletzt",()=>{NetzMeldung(TierProbe(7,"wolf",V(1.4f,2.2f),"lauf",18,"zurueck"));Lauf(30);},null);Soll(NetzMeinTier.koerper.hinken>.5f,"es humpelt "+NetzMeinTier.koerper.hinken);
  yield return Seite("tier_ohnmacht",()=>{NetzMeldung(TierProbe(7,"wolf",V(1.4f,2.2f),"ruhe",0,"ohnmacht",0,43));Lauf(140);},null);Soll(NetzMeinTier.koerper.liegen>.9f&&NetzMeinTier.koerper.tempo==0,"es liegt");
  var zweiter=new NetzFigur{id=8,name="Bertram",art="held",rolle="wildhueter",form="m",hp=96,maxhp=110,raum=ich.raum,aktion="ruhe",x=V(-2.6f,3).x,z=V(-2.6f,3).y};
  NetzMeldung("{\"typ\":\"gefaehrteFort\",\"id\":3000007}");Soll(NetzMeinTier==null,"fortgeschickt");
  yield return Seite("tier_baeren",()=>{netz.Pruefbild(ich,zweiter);NetzMeldung(TierProbe(7,"baer",V(1.8f,3)));NetzMeldung(TierProbe(8,"wolf",V(-1.1f,4.2f)));Lauf(30);},null);Soll(f.NetzTierbilder.Count==2,"zwei Tiere im Bild: "+f.NetzTierbilder.Count);
  yield return Seite("tier_dabei",()=>{Fenster("");NetzTierOeffnen();Leer();},null);Raus("");Soll(ProbeKlick("Fortschicken")&&Raus("tierGehen")==1,"Fortschicken geht an den Server");
  Prueftaste(KeyCode.Escape);Soll(fenster=="","Esc schließt das Fenster");Leer();
  yield return Seite("tier_im_register",()=>{Fenster("");Fenster("netz");netzRegister=0;},null);Soll(ProbeKlick("Dein Tier: Braunbär")&&fenster=="netztier","Knopf im Register Personen");
  // Andere Räume bleiben unsichtbar, unbekannte Arten auch
  Fenster("");Leer();NetzMeldung(TierProbe(9,"wolf",new Vector2(Netzraum.Ab,Netzraum.Rand)));Lauf(2);Soll(f.Netztiere.Count==3&&f.NetzTierbilder.Count==2,"ein Tier in einem Mühlenraum ist draußen nicht zu sehen");
  NetzMeldung(TierProbe(10,"greif",stand));Soll(f.Netztiere.Count==3,"unbekannte Art wird übergangen");
  NetzTierLoeschen();Lauf(2);Soll(f.NetzTierbilder.Count==0,"aufgeräumt");NetzKuensteLoeschen();Leer();Raus("");weltprobeRolle=ich.rolle=rolleVor;Hin(ortVor);
 }
 // Bela führt den Wolf gegen einen Wächter, Gerold steht mit seinem Bären daneben. Dateien: „wunde“, „ohnmacht“, „tor“.
 IEnumerator Netztierlauf(Func<Func<bool>,float,IEnumerator> Warte,Action<bool,string> Soll,Action<string> Datei,Func<Vector2,float,bool> Geh,Action Halt){
  bool Ruhe()=>hilfeOffen==null&&hilfeAus.Count==0;Netztier T()=>NetzMeinTier;
  yield return Warte(()=>NetzFuehrtTier&&Ruhe(),30);Soll(NetzFuehrtTier&&netzTierarten.Length==2,"Tiere vom Server");Soll(T()==null,"noch keines da");
  yield return Warte(()=>fahrt.Netztiere.Count>0,30);Soll(fahrt.Netztiere.Count==1,"Gerolds Bär ist zu sehen");yield return Beleg("nt_vorher");
  Prueftaste(KeyCode.Alpha0);yield return Warte(()=>fenster=="netztier"&&Ruhe(),15);yield return Beleg("nt_wahl");NetzTierRufen("wolf");yield return Warte(()=>T()!=null&&Ruhe(),15);Soll(T()!=null&&fenster=="","der Wolf ist da: "+netzHinweis);
  yield return Warte(()=>false,1.5f);Soll(Vector2.Distance(T().koerper.ort,fahrt.p.ort)>1.1f,"steht neben der Figur, "+Vector2.Distance(T().koerper.ort,fahrt.p.ort).ToString("0.0")+" m");yield return Beleg("nt_wolf");
  // Folgen: sechs Meter gehen, das Tier kommt nach und läuft ohne Sprünge.
  var o=fahrt.p.ort;var weg=o;for(int i=0;i<16&&weg==o;i++){var q=o+Fahrt.Richtung(i*.39f)*7;if(fahrt.g.Frei(q,.5f,false)&&fahrt.g.Direkt(o,q,.4f,false))weg=q;}
  float sprung=0,lauf=0;var letzter=T().koerper.ort;bool Folgt(){var b=T()?.koerper;if(b==null)return false;float d=Vector2.Distance(b.ort,letzter);sprung=Mathf.Max(sprung,d);lauf+=d;letzter=b.ort;return false;}
  yield return Warte(()=>{Folgt();return Geh(weg,.6f);},15);Halt();yield return Warte(Folgt,1.5f);
  Soll(lauf>2.5f&&sprung<1.5f&&Vector2.Distance(T().koerper.ort,fahrt.p.ort)<4,"folgt, "+lauf.ToString("0.0")+" m, größter Schritt "+sprung.ToString("0.00")+" m");
  // Kampf: Der Wolf greift an, was Bela trifft.
  NetzFigur Feind(){NetzFigur best=null;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="gegner"&&n.hp>0&&(best==null||NetzDistanz(n)<NetzDistanz(best)))best=n;return best;}
  float schlagAb=0;bool Kampf(){var n=Feind();if(n==null)return false;if(NetzDistanz(n)>EigeneNetzklasse.Weite-.6f){Geh(new Vector2(n.x,n.z),1.6f);return false;}Halt();netzZiel=n.id;if(Time.unscaledTime>schlagAb&&netzAusstehend==""){schlagAb=Time.unscaledTime+.5f;NetzAngriff(n.id);}return false;}
  // Wie weit das Tier im Bild neben der Linie Spieler-Gegner steht, in Grad am Gegner und in Metern
  float Neben(out float quer){var z=Feind();var q=new Vector2(z.x,z.z);var l=fahrt.p.ort-q;var t=T().koerper.ort-q;quer=Mathf.Abs(l.x*t.y-l.y*t.x)/Mathf.Max(.01f,l.magnitude);return Vector2.Angle(l,t);}
  int vor=T().koerper.hiebe,hpVor=Feind()?.hp??0;yield return Warte(()=>{Kampf();return T().koerper.hiebe>=vor+3;},40);Soll(T().koerper.hiebe>=vor+3&&T().kampfBis>Time.unscaledTime,"beißt mit: "+(T().koerper.hiebe-vor)+", Gegner "+hpVor+" → "+Feind()?.hp);yield return Warte(()=>{Kampf();return T().koerper.tempo<.1f&&Neben(out _)>55;},4);{float grad=Neben(out float quer);Soll(grad>50&&grad<100&&quer>1,"greift von der Flanke an, "+grad.ToString("0")+" Grad, "+quer.ToString("0.0")+" m daneben");}yield return Beleg("nt_kampf");
  HilfeSende("tierGehen",NetzJson("tierGehen"),s=>HilfeSage(s));yield return Warte(()=>{Kampf();return Ruhe();},15);Soll(hilfeSchlecht&&T()!=null,"im Kampf kein Fortschicken: "+hilfeMeldung);
  Datei("wunde");yield return Warte(()=>{Kampf();return T().lage=="zurueck";},10);Soll(T().lage=="zurueck","zieht sich verletzt zurück, "+T().hp+" / "+T().maxhp);yield return Warte(()=>{Kampf();return T().koerper.hinken>.8f;},4);yield return Beleg("nt_verletzt");
  Datei("ohnmacht");yield return Warte(()=>T().Ohnmacht,10);Halt();yield return Warte(()=>false,2.5f);Soll(T().Ohnmacht&&T().RestJetzt>40&&T().koerper.liegen>.8f,"ohnmächtig, noch "+T().RestJetzt.ToString("0")+" s");{Neben(out float quer);Soll(quer>1.2f,"liegt neben dem Kampf, "+quer.ToString("0.0")+" m neben der Linie");}yield return Beleg("nt_ohnmacht");
  // In die Mühle kommt es mit.
  Datei("tor");yield return Warte(()=>Vector2.Distance(fahrt.p.ort,fahrt.MuehlenEingang(out _))<14,15);yield return Warte(()=>false,9);
  yield return Warte(()=>!T().Ohnmacht,70);Soll(T()!=null&&T().lage!="ohnmacht","kommt wieder zu sich, "+T().hp+" / "+T().maxhp);
  var tor=fahrt.MuehlenEingang(out var b2)+b2*2.6f;yield return Warte(()=>Geh(tor,1.2f)||NetzMuehleNah,30);Halt();netzZiel=0;Prueftaste(KeyCode.E);yield return Warte(()=>fenster=="muehlenkunde"&&muehleTafel!=null&&Ruhe(),20);Soll(ProbeKlick("Eintreten"),"Mühle betreten");
  yield return Warte(()=>ImNetzraum&&NetzSelbst()?.raum>=0&&!netzWandert,240);yield return Warte(()=>T()!=null&&T().raum==fahrt.NetzRaum&&Vector2.Distance(T().koerper.ort,fahrt.p.ort)<5,20);yield return Warte(()=>false,1.5f);
  Soll(ImNetzraum&&fahrt.NetzTierbilder.Count==1&&Vector2.Distance(T().koerper.ort,fahrt.p.ort)<5,"das Tier steht mit in der Mühle");yield return Beleg("nt_muehle");
  NetzTierOeffnen();yield return Warte(()=>Ruhe(),15);yield return Warte(()=>false,.3f);yield return Beleg("nt_dabei");Soll(ProbeKlick("Stattdessen rufen"),"den Bären rufen");yield return Warte(()=>T()?.koerper.art==Tierart.Baer&&Ruhe(),15);Soll(T()?.koerper.art==Tierart.Baer,"jetzt ist der Bär da: "+netzHinweis+hilfeMeldung);yield return Warte(()=>false,1.5f);yield return Beleg("nt_baer");
  NetzTierFort();yield return Warte(()=>T()==null&&Ruhe(),15);Soll(T()==null,"fortgeschickt: "+netzHinweis);
 }
}
}
