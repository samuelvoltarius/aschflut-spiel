using System.Collections;
using UnityEngine;
namespace Aschflut {
// Laternen an den drei festen Häusern (O79). Sie hängen an der Wand und verengen keinen Weg.
public partial class Ablauf {
 sealed class SplitterLaterne{public GameObject ort;public Mesh netz;public Light licht;public Vector2 wand;}
 readonly SplitterLaterne[] splitterLaternen=new SplitterLaterne[Fahrt.HausAnzahl];Material[] splitterStoff;float splitterGlut=-1;
 static readonly Color SplitterFarbe=new Color(.50f,.86f,.92f);
 void SplitterlichtEnde(){
  for(int i=0;i<splitterLaternen.Length;i++){var x=splitterLaternen[i];if(x==null)continue;Daten.Entferne(x.netz);if(x.ort)Daten.Entferne(x.ort);splitterLaternen[i]=null;}
  if(splitterStoff!=null)foreach(var m in splitterStoff)Daten.Entferne(m);splitterStoff=null;splitterGlut=-1;
 }
 void SplitterlichtBild(float dt){
  var f=fahrt;if(!f.g.Bruch){if(splitterStoff!=null)SplitterlichtEnde();return;}
  float ziel=f.SplitterlichtBrennt?1:0;bool neu=splitterStoff==null;
  if(neu)splitterStoff=new[]{Werkstattnetze.Stoff("Laternenarm",new Color(.27f,.18f,.10f),0),Werkstattnetze.Stoff("Stirnholz",new Color(.42f,.30f,.17f),1),Werkstattnetze.Stoff("Kette",new Color(.13f,.13f,.14f),3),Werkstattnetze.Stoff("Laternenblech",new Color(.16f,.16f,.17f),3),Werkstattnetze.Stoff("Splitterglas",new Color(.10f,.13f,.14f),3)};
  float glut=neu?ziel:Mathf.MoveTowards(splitterGlut,ziel,dt*.6f);
  if(glut!=splitterGlut){splitterGlut=glut;splitterStoff[4].SetVector("_Dye",Vector4.Lerp(new Vector4(.010f,.015f,.017f,1),new Vector4(1.1f,3.0f,3.4f,1),glut));}
  for(int i=0;i<splitterLaternen.Length;i++){
   bool da=f.HausBewohnbar(i);f.LaternenHaken(i,out var wand,out var ab);var x=splitterLaternen[i];
   if(x==null||(x.wand-wand).sqrMagnitude>.01f){if(x!=null){Daten.Entferne(x.netz);if(x.ort)Daten.Entferne(x.ort);}x=splitterLaternen[i]=SplitterLaterneBauen(wand,ab,i);}
   bool nah=da&&(wand-f.p.ort).sqrMagnitude<6400;if(x.ort.activeSelf!=nah)x.ort.SetActive(nah);
   x.licht.enabled=glut>.01f;x.licht.intensity=5.5f*glut*Mathf.Lerp(.35f,1,Laternen.Anteil);
  }
 }
 // Lokal zeigt +Z von der Wand weg.
 SplitterLaterne SplitterLaterneBauen(Vector2 wand,Vector2 ab,int nr){
  var x=new SplitterLaterne{wand=wand,ort=new GameObject("Splitterlaterne "+nr){layer=28}};var t=x.ort.transform;t.SetParent(bau.ort,false);
  var fuss=fahrt.g.Szene(wand);fuss.y=fahrt.g.Szene(wand+ab*.9f).y;t.SetPositionAndRotation(fuss,Quaternion.LookRotation(new Vector3(ab.x,0,-ab.y),Vector3.up));
  const float hoch=2.62f,vor=.52f,mitte=2.27f;var h=new Holzbau(131+nr);
  h.Bohle(new Vector3(0,hoch-.42f,.04f),new Vector3(0,hoch+.12f,.04f),.09f,.05f,Vector3.forward);h.Bohle(new Vector3(0,hoch,.02f),new Vector3(0,hoch,vor+.10f),.055f,.065f,Vector3.up);h.Bohle(new Vector3(0,hoch-.32f,.05f),new Vector3(0,hoch-.02f,vor-.16f),.045f,.045f,Vector3.up);
  h.Rundholz(new Vector3(0,mitte+.19f,vor),new Vector3(0,hoch-.02f,vor),.006f,.006f,2);
  h.Bohle(new Vector3(0,mitte+.135f,vor),new Vector3(0,mitte+.165f,vor),.21f,.21f,Vector3.forward,3,3);h.Bohle(new Vector3(0,mitte+.165f,vor),new Vector3(0,mitte+.20f,vor),.11f,.11f,Vector3.forward,3,3);h.Bohle(new Vector3(0,mitte-.165f,vor),new Vector3(0,mitte-.135f,vor),.19f,.19f,Vector3.forward,3,3);
  foreach(float a in new[]{-.075f,.075f})foreach(float b in new[]{-.075f,.075f})h.Rundholz(new Vector3(a,mitte-.14f,vor+b),new Vector3(a,mitte+.14f,vor+b),.008f,.008f,2);
  h.Bohle(new Vector3(0,mitte-.13f,vor),new Vector3(0,mitte+.13f,vor),.125f,.125f,Vector3.forward,4,4);
  var o=new GameObject("Laterne"){layer=28};o.transform.SetParent(t,false);o.AddComponent<MeshFilter>().sharedMesh=x.netz=h.Netz("Splitterlaterne");o.AddComponent<MeshRenderer>().sharedMaterials=splitterStoff;
  var q=new GameObject("Splitterschein"){layer=28};q.transform.SetParent(t,false);q.transform.localPosition=new Vector3(0,mitte,vor);x.licht=q.AddComponent<Light>();x.licht.type=LightType.Point;x.licht.color=SplitterFarbe;x.licht.range=6;x.licht.shadows=LightShadows.None;x.licht.enabled=false;licht?.Ortlicht(x.licht);
  return x;
 }
 // --splitterlichtprobe: Preis, Dauer, Vorrat, Grenzen, Speichern, dazu Bilder am Abend mit und ohne Licht.
 IEnumerator Splitterlichtprobe(){
  int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"SPLITTERLICHT | ok | ":"ABWEICHUNG | SPLITTERLICHT | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);var s=f.s;
  void Zeit(float sek){for(float t=0;t<sek;t+=.1f){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(.1f);}}
  int haus=-1;for(int i=0;i<Fahrt.HausAnzahl;i++){f.LaternenHaken(i,out var w0,out var a0);var steh=f.BotPunktProbe(w0+a0*.9f)?w0+a0*.9f:Fahrt.LaternenPlatz(i,w0,a0);bool frei=f.BotPunktProbe(steh);Log("SPLITTERLICHT | Haus "+i+": Haken "+w0+", bewohnbar "+f.HausBewohnbar(i)+", Platz darunter frei "+frei);f.p.ort=steh;s.level=20;bool dran=f.AusbilderText(out string was)&&was.Contains("Splitterlicht");Soll(dran&&frei,"Haus "+i+": Laterne ist ansprechbar"+(dran?"":", stattdessen "+was));if(haus<0&&dran&&f.HausBewohnbar(i))haus=i;}
  f.p.ort=f.DienstPlatz(Dorfdienste.Stall)+(f.g.altar.P-f.DienstPlatz(Dorfdienste.Stall)).normalized*.8f;Soll(f.AusbilderText(out string stall)&&!stall.Contains("Splitterlicht"),"Der Stall bleibt ansprechbar: "+stall);
  Soll(haus>=0,"Eine Laterne ist zu Fuß erreichbar");if(haus<0){Application.Quit(2);yield break;}
  f.LaternenHaken(haus,out var wand,out var ab);void Hin()=>f.p.ort=wand+ab*.9f;Hin();
  s.level=19;s.splitter=100;Soll(!f.AusbilderText(out string text)||!text.Contains("Splitterlicht"),"Vor Stufe 20 kein Angebot");
  s.level=20;Soll(f.AusbilderText(out text)&&text.Contains("40 Splitter")&&text.Contains("30 Minuten"),"Angebot nennt Preis und Dauer: "+text);
  int muenzen=f.Markt.muenzen,teile=s.besitz.Count;float leben=f.fx.hp;
  s.splitter=39;f.AusbilderTat();Soll(s.splitter==39&&!f.SplitterlichtBrennt,"Mit 39 Splittern geschieht nichts");
  s.splitter=130;f.AusbilderTat();Soll(s.splitter==90&&s.splitterlicht==Splitterlicht.Dauer,"Entzünden kostet genau 40");
  f.AusbilderTat();Soll(s.splitter==50&&s.splitterlicht==Splitterlicht.Voll,"Eine Füllung im Voraus geht");
  f.AusbilderTat();Soll(s.splitter==50&&(!f.AusbilderText(out text)||!text.Contains("Splitterlicht")),"Mehr als eine Füllung im Voraus geht nicht");
  Soll(f.Markt.muenzen==muenzen&&s.besitz.Count==teile&&f.fx.hp==leben,"Keine Münzen, keine Ware, keine Kraft");
  float vor=s.splitterlicht;f.p.ort=f.g.Nahe(f.g.zones[1].P,.44f,f.Offen,f.g.zones[1].P);Zeit(60);Soll(Mathf.Abs(vor-s.splitterlicht-60)<.3f,"Brennt fern der Siedlung weiter: "+(vor-s.splitterlicht).ToString("F1")+" s in 60 s");
  s.spielzeit=600000;vor=s.splitterlicht;Zeit(10);Soll(Mathf.Abs(vor-s.splitterlicht-10)<.2f,"Zählt auch nach 166 Stunden richtig");s.spielzeit=0;
  var neu=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));Spielstand.Teste(neu,0);Soll(neu.splitterlicht==s.splitterlicht,"Restzeit bleibt gespeichert");
  var alt=JsonUtility.FromJson<Chronik>(System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(s),",\"splitterlicht\":[^,}]*",""));Spielstand.Teste(alt,0);Soll(alt.splitterlicht==0,"Alter Stand lädt ohne Licht");
  neu.splitterlicht=9e9f;Spielstand.Teste(neu,0);Soll(neu.splitterlicht==Splitterlicht.Voll,"Zu große Restzeit wird begrenzt");
  s.splitterlicht=.05f;Zeit(.2f);Soll(!f.SplitterlichtBrennt,"Danach ist es aus");
  IEnumerator Bild(string n,Vector3 auge,Vector3 blick,float feld){
   versteckt=true;for(int i=0;i<4;i++){InsBild(.5f,true);Mitspieler(.016f);yield return null;}cam.transform.position=auge;cam.transform.LookAt(blick);cam.fieldOfView=feld;held.ort.gameObject.SetActive(false);Effekte(.0001f);u.Anfang(1280,800,true);Foto(n,1280,800);held.ort.gameObject.SetActive(true);versteckt=false;}
  f.p.ort=f.g.Nahe(f.g.altar.P,.38f,true,f.g.altar.P);while(Weltzeit.Stunde(f.k.zeit)<20.5f||Weltzeit.Stunde(f.k.zeit)>22)f.k.zeit+=1;
  foreach(bool an in new[]{false,true}){
   s.splitterlicht=an?Splitterlicht.Dauer:0;
   for(int i=0;i<Fahrt.HausAnzahl;i++){f.LaternenHaken(i,out var w,out var a);var quer=new Vector2(-a.y,a.x);f.p.ort=w+a*3;yield return Bild("licht-"+(an?"an-":"aus-")+i,f.g.Szene(w+a*3.4f+quer*1.2f)+Vector3.up*1.9f,f.g.Szene(w)+Vector3.up*1.9f,50);}
   if(an){f.LaternenHaken(1,out var w,out var a);yield return Bild("licht-nah",f.g.Szene(w+a*1.9f+new Vector2(a.y,-a.x)*.7f)+Vector3.up*2.1f,f.g.Szene(w+a*.5f)+Vector3.up*2.3f,34);}
  }
  Log("SPLITTERLICHT | Ende, Abweichungen "+fehler);Application.Quit(fehler>0?2:0);
 }
}
}
