using System;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Warnung vor dem Zielwechsel prüfen (Teil von --oberflaechenprobe --teil spiel). Die Bedrohung wird gesetzt, gewählt und gewarnt wird mit den echten Regeln.
public partial class Ablauf {
 IEnumerable Zielwarnseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll){
  var f=fahrt;var ortVor=f.p.ort;string rolleVor=f.s.ausruestungsRolle;int stilVor=f.s.stil;f.s.gruppe.Clear();f.k.gefahr=0;f.p.hp=f.fx.hp; // im Kampf lässt sich niemand einladen
  foreach(int i in new[]{0,2,5})f.Einladen(i);bool ruhte=f.s.gruppeRuht;f.s.gruppeRuht=true;
  Wache b=null;foreach(var m in f.k.gegner)if(m.Boss==0)b=m;
  Soll(b!=null&&f.GruppeDa&&f.s.gruppe.Count>=2,"Boss und Gruppe sind da, "+f.s.gruppe.Count+" Gefährten");if(b==null||!f.GruppeDa)yield break;
  int wer=f.s.gruppe[0].platz;float hp=b.hp,starr=b.starr,warten=b.warten;
  f.p.ort=f.g.Nahe(b.ort+new Vector2(3.4f,2.6f),.44f,f.Offen,b.ort);bool nah=Vector2.Distance(f.p.ort,b.ort)<b.r+3;
  // anteil: eigene Bedrohung im Verhältnis zum Angegriffenen, wie in den Beispielen von fortschritt
  void Setze(float anteil,int opfer){b.alarm=9;b.starr=b.warten=1e4f;b.gesang=b.ritt=0;b.hp=b.max*.6f;f.k.gefahr=5;f.p.hp=f.fx.hp;foreach(var c in f.s.gruppe)c.hp=c.max;b.opfer=opfer;b.hass=new float[Fahrt.Gruppenplaetze];b.hass[opfer==0?0:opfer]=1000;if(opfer!=0)b.hass[0]=anteil*1000;}
  const float dreht=Fahrt.WechselFern+.05f; // der Abstand kann im Lauf über die Nahgrenze wachsen
  void Lauf(float s,float anteil){for(float t=0;t<s;t+=.03f){Setze(anteil,b.opfer);Bildgang(.03f);}}
  int St(){return Zielstufe(b.id,out _);}
  bool tank=f.MeineRolle==Rolle.Tank;Soll(!tank,"die Spielfigur ist kein Tank: "+f.MeineRolle);
  Setze(.5f,wer);Lauf(.3f,.5f);Soll(b.opfer==wer&&St()==0,"halbe Bedrohung: keine Warnung");
  yield return Seite("ziel_ruhig",null,null);
  Lauf(.3f,1000/1341f);Soll(b.opfer==wer&&St()==0,"Beispiel 1000 zu 1341: keine Warnung");
  Lauf(.3f,1100/1341f);Soll(b.opfer==wer&&St()==1,"Beispiel 1100 zu 1341: frühe Warnung, Stufe "+St()+(nah?" nah":" fern"));
  {float w=0,am=-2;for(float t=0;t<6.28f;t+=.05f){float q=Vector2.Dot(Fahrt.Richtung(t),(b.ort-f.p.ort).normalized);if(q>am){am=q;w=t;}}f.p.winkel=w;}
  yield return Seite("ziel_nah",()=>{StartKamera();Lauf(.6f,.85f);},null);if(u.merken)Soll(u.Steht("achtet auf dich"),"frühe Warnung steht in Worten da");
  yield return Seite("ziel_nah_farbhilfe",()=>Druck.farbhilfe=1,()=>Druck.farbhilfe=0);
  yield return Seite("ziel_gleich",()=>Lauf(.6f,.97f),null);Soll(St()==2,"ab 95 %: Stufe "+St());
  if(u.merken)Soll(u.Steht("gleich auf dich"),"steht am Zielrahmen in Worten");
  Lauf(1.2f,.92f);Soll(St()==2,"92 % flackert nicht zurück");Lauf(.3f,.85f);Soll(St()==1,"85 % ist wieder die frühe Stufe");Lauf(1.2f,.77f);Soll(St()==1,"77 % bleibt noch stehen");Lauf(1.2f,.6f);Soll(St()==0,"deutlich darunter ist sie weg");
  Setze(.97f,wer);b.zwang=wer;b.zwangzeit=3.5f;Bildgang(.03f);Soll(St()==1,"ein Ruf hält ihn: nur die frühe Stufe, "+St());
  for(int i=0;i<60;i++){float z=b.zwangzeit;Setze(.97f,wer);b.zwangzeit=z;Bildgang(.03f);}Soll(b.zwangzeit>0&&St()==2,"kurz vor ihrem Ende schon, Rest "+b.zwangzeit.ToString("0.0")+" s");b.zwangzeit=0;
  Setze(dreht,wer);Bildgang(.03f);Bildgang(.03f);Soll(b.opfer==0&&St()==3,"Wechsel: Ziel "+b.opfer+", Stufe "+St()+", Abstand "+Vector2.Distance(f.p.ort,b.ort).ToString("0.0")+", nah unter "+(b.r+3).ToString("0.0"));
  yield return Seite("ziel_wechsel",()=>Lauf(.6f,0),null);
  for(int h=1;h<3;h++){int j=h;yield return Seite("ziel_wechsel_farbhilfe"+h,()=>{Druck.farbhilfe=j;Setze(dreht,wer);Bildgang(.03f);Lauf(.5f,0);},()=>Druck.farbhilfe=0);}
  Lauf(3,0);Soll(St()==0&&b.opfer==0,"danach ruht die Anzeige");
  {string rolleJetzt=f.s.ausruestungsRolle;Setze(.97f,wer);Lauf(.2f,.97f);bool da=St()==2;f.s.ausruestungsRolle=Ausruestungsprofile.Krieger;var lehre=f.Lehre(f.AktiveKampfklasse);int schrittVor=lehre.schritt,weiseVor=lehre.weise;lehre.schritt=Klassenlehre.Schritte;for(int w=0;w<3&&f.MeineRolle!=Rolle.Tank;w++)lehre.weise=w;Bildgang(.03f);Soll(f.MeineRolle==Rolle.Tank&&da&&St()==0,"der Tank sieht nichts: Rolle "+f.MeineRolle+", Stufe "+St());lehre.schritt=schrittVor;lehre.weise=weiseVor;f.s.ausruestungsRolle=rolleJetzt;}
  Setze(.92f,wer);Lauf(.2f,.92f);b.alarm=0;Bildgang(.03f);Soll(St()==0,"ohne Kampf keine Warnung");
  Setze(.92f,wer);Lauf(.2f,.92f);f.s.gruppe.Clear();Bildgang(.03f);Soll(St()==0,"allein gibt es keine Warnung");
  b.hp=hp;b.starr=starr;b.warten=warten;b.alarm=0;b.hass=null;b.opfer=0;f.k.gefahr=0;f.s.gruppeRuht=ruhte;f.p.ort=ortVor;f.s.ausruestungsRolle=rolleVor;f.s.stil=stilVor;f.ausgabe.Clear();Bildgang(.03f);
 }
 // Gemeinsame Welt: Gildenname am Schild und Warnung nach der Meldung „zielwarnung“
 IEnumerable Netzschildseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll,NetzFigur ich,Weltleitung netz,Action<Vector2> Hin){
  var f=fahrt;var ortVor=f.p.ort;string rolleVor=weltprobeRolle;Vector2 mitte=f.g.altar.P,stand=mitte;for(int i=0;i<24;i++){var q=mitte+Fahrt.Richtung(i*.26f)*9;if(f.g.Frei(q,1.6f,false)&&f.g.Frei(q+Vector2.up*2.6f,.8f,false)){stand=q;break;}}
  Fenster("");netzHinweis="";meldungBis=0;NetzKraftLoeschen();netzKraftGefragt=netzKuensteGefragt=true;weltprobeRolle=ich.rolle="bogen";Hin(stand);
  Vector2 V(float seite,float vor){var d=Fahrt.Richtung(f.p.winkel);return stand+d*vor+new Vector2(-d.y,d.x)*seite;}
  NetzFigur N(int id,string name,string rolle,Vector2 o,string gilde)=>new NetzFigur{id=id,name=name,art="held",rolle=rolle,form=id%2==0?"w":"m",hp=90,maxhp=120,herkunft=1+id%3,aktion="ruhe",x=o.x,z=o.y,gilde=gilde};
  var wolf=V(.2f,5.5f);var alle=new[]{ich,N(32,"Bertram","glockenhueter",V(-3,4),"Die Glockenwacht"),N(33,"Mirabella Schattenfels","schattenklinge",V(3.2f,4.4f),"Funkenzunft"),N(34,"Jorin","bogen",V(-1.6f,7.5f),""),new NetzFigur{id=901,name="Schlammwächter",art="gegner",rolle="",form="",hp=210,maxhp=300,aktion="ruhe",wesen=1,x=wolf.x,z=wolf.y}};
  ich.gilde="Die Glockenwacht";NetzMeldung("{\"typ\":\"gilde\",\"id\":3,\"name\":\"Die Glockenwacht\",\"rang\":\"mitglied\",\"hoechstens\":100,\"mitglieder\":[{\"id\":7,\"name\":\"Runa\",\"rolle\":\"bogen\",\"stufe\":5,\"rang\":\"mitglied\",\"da\":true}],\"eingeladen\":[],\"einladungen\":[],\"raenge\":[\"mitglied\",\"vertretung\",\"leitung\"]}");
  void Lauf(int n){for(int i=0;i<n;i++){f.p.ort=stand;netz.Pruefbild(alle);Bildgang(.016f);}}
  yield return Seite("schild_gilde",()=>{StartKamera();Lauf(60);},null);
  bool da=false;for(int i=0;i<f.NetzZahlFiguren;i++)if(f.NetzPlakette(i,out var n,out _,out _,out _)&&n.id==32)da=NetzGildenschild(n)=="Die Glockenwacht";Soll(da,"Bertrams Schild trägt die Gilde");
  Soll(NetzGildenschild(alle[3])==""&&NetzGildenschild(new NetzFigur{art="gegner",gilde="x"})=="","ohne Gilde und an Gegnern keine zweite Zeile");
  Soll(!NetzGildenschild(new NetzFigur{art="held",gilde="<b>Rot</b>"}).Contains("<b>"),"Auszeichnungen im Namen wirken nicht");
  netzZiel=901;void Warnung(int stufe)=>NetzMeldung("{\"typ\":\"zielwarnung\",\"quelle\":901,\"stufe\":"+stufe+"}");
  Soll(NetzZielstufe(901,out _)==0,"ohne Meldung keine Warnung");
  NetzMeldung("{\"typ\":\"zielwarnung\",\"quelle\":901,\"stufe\":1,\"frueh\":true}");Soll(NetzZielstufe(901,out _)==1,"„frueh“ vom Server heißt: achtet auf dich");
  yield return Seite("netz_ziel_gleich",()=>{Warnung(1);Lauf(20);},null);Soll(NetzZielstufe(901,out _)==2&&NetzZielstufeHoechste(out _)==2,"Stufe 1 vom Server heißt: gleich auf dich");
  bool an3=false;yield return Seite("netz_ziel_wechsel",()=>{Warnung(2);NetzMeldung("{\"typ\":\"gegnerlage\",\"quelle\":901,\"langsam\":2}");an3=NetzZielstufe(901,out _)==3;Lauf(20);},null);Soll(an3,"Stufe 2 vom Server heißt: greift dich an");
  Warnung(0);Soll(NetzZielstufeHoechste(out _)==0,"Stufe 0 räumt auf");Warnung(9);Soll(NetzZielstufeHoechste(out _)==0,"unbekannte Stufe bleibt ohne Wirkung");Warnung(1);NetzZustandLoeschen();Soll(netzZielstaende.Count==0,"beim Trennen gelöscht");
  netzZiel=0;ich.gilde="";weltprobeRolle=ich.rolle=rolleVor;NetzGildeLoeschen();NetzMiteinanderLoeschen();netzHinweis="";netzKraftGefragt=netzKuensteGefragt=true;Hin(ortVor);
 }
}
}
