using System.Collections;
using UnityEngine;
namespace Aschflut {
// Der Schneider im Bild (O141): Nähtisch mit kleinem Schutzdach an einer Hauswand, dazu die Figur aus Wegleutebild.cs.
// Das Dach hängt an der Wand und braucht keine Pfosten, es verengt also keinen Weg.
public partial class Fahrt {
 // Tisch als Hindernis: für Wagen der Umriss, für Menschen einschließlich ihrer Breite. Der Arbeitsplatz davor bleibt frei.
 public void SchneiderHindernis(){
  if(!g.Bruch||!Schneider.wohnt)return;SchneiderWand(schneider.person.Arbeitsort,out var wand,out var ab);var quer=new Vector2(-ab.y,ab.x);
  foreach(float x in new[]{-.38f,0,.38f}){var q=wand+ab*.32f+quer*x;KarrenScheibeDazu(q,.34f,false);KarrenScheibeDazu(q,.54f,false,true,true);}
 }
 public void SchneiderLage(out Vector2 wand,out Vector2 ab)=>SchneiderWand(Schneider.person.Arbeitsort,out wand,out ab);
}
public partial class Ablauf {
 const float NaehTisch=.90f; // Höhe der Tischplatte in Metern
 [System.NonSerialized] public Vector2 NaehGriff;GameObject naehplatz;Material[] naehStoff;Vector2 naehOrt;
 public Vector3 NaehMitte=>naehplatz?naehplatz.transform.TransformPoint(new Vector3(0,NaehTisch,.36f)):Vector3.zero;public bool NaehplatzDa=>naehplatz;
 void SchneiderBildEnde(){
  if(naehplatz){foreach(var m in naehplatz.GetComponentsInChildren<MeshFilter>(true))Daten.Entferne(m.sharedMesh);Daten.Entferne(naehplatz);naehplatz=null;}
  if(naehStoff!=null)foreach(var m in naehStoff)Daten.Entferne(m);naehStoff=null;
 }
 void SchneiderBild(float dt){
  var a=fahrt.SchneiderFach;if(a==null){if(naehplatz)SchneiderBildEnde();return;}
  if(!naehplatz||(naehOrt-a.Arbeitsort).sqrMagnitude>.01f){SchneiderBildEnde();naehOrt=a.Arbeitsort;Naehplatz();}
  naehplatz.SetActive((naehOrt-fahrt.p.ort).sqrMagnitude<6400);WegFigurBild(2,Fahrt.SchneiderPerson,Berufstracht.Schneider,dt);
 }
 // Lokal zeigt +Z von der Wand weg, der Schneider steht bei Z = 0,95.
 void Naehplatz(){
  fahrt.SchneiderLage(out var wand,out var ab);hain?.ArbeitsplatzFreistellen(wand+ab*.7f,1.5f);
  naehStoff=new[]{Werkstattnetze.Stoff("Tischbohle",new Color(.40f,.28f,.16f),0),Werkstattnetze.Stoff("Stirnholz",new Color(.50f,.36f,.21f),1),Werkstattnetze.Stoff("Rundholz",new Color(.27f,.18f,.10f),0),Werkstattnetze.Stoff("Leinen",new Color(.46f,.40f,.29f),2),Werkstattnetze.Stoff("Garn",new Color(.34f,.17f,.12f),2)};
  naehplatz=new GameObject("Nähplatz"){layer=28};var t=naehplatz.transform;t.SetParent(bau.ort,false);var fuss=fahrt.g.Szene(wand);fuss.y=fahrt.g.Szene(naehOrt).y;t.SetPositionAndRotation(fuss,Quaternion.LookRotation(new Vector3(ab.x,0,-ab.y),Vector3.up));
  var h=new Holzbau(97);
  // Tisch: drei Bohlen, vier Beine, Zargen
  for(int i=0;i<3;i++)h.Bohle(new Vector3(-.60f,NaehTisch-.02f,.14f+i*.19f),new Vector3(.60f+h.Zufall(-.015f,.015f),NaehTisch-.02f,.14f+i*.19f),.183f,.038f,Vector3.up);
  foreach(float x in new[]{-.50f,.50f}){foreach(float z in new[]{.12f,.54f})h.Bohle(new Vector3(x,-.30f,z),new Vector3(x,NaehTisch-.04f,z),.062f,.062f,Vector3.forward);h.Bohle(new Vector3(x,NaehTisch-.09f,.09f),new Vector3(x,NaehTisch-.09f,.57f),.035f,.09f,Vector3.up);h.Bohle(new Vector3(x,.22f,.12f),new Vector3(x,.22f,.54f),.035f,.05f,Vector3.up);}
  h.Bohle(new Vector3(-.50f,.22f,.33f),new Vector3(.50f,.22f,.33f),.05f,.035f,Vector3.up);
  // Schutzdach auf zwei Wandböcken, nach vorn geneigt
  foreach(float x in new[]{-.72f,.72f}){h.Bohle(new Vector3(x,1.62f,.05f),new Vector3(x,2.42f,.05f),.07f,.07f,Vector3.forward);h.Bohle(new Vector3(x,2.36f,.03f),new Vector3(x,2.12f,1.08f),.06f,.07f,Vector3.up);h.Bohle(new Vector3(x,1.72f,.07f),new Vector3(x,2.20f,.72f),.05f,.05f,Vector3.up);}
  for(int i=0;i<7;i++){float z=.06f+i*.165f,y=2.445f-(z-.03f)*.2286f;h.Bohle(new Vector3(-.90f+h.Zufall(-.02f,.02f),y,z),new Vector3(.90f+h.Zufall(-.02f,.02f),y,z),.20f,.022f,new Vector3(0,1,.2286f));}
  // Arbeitsstück, gefalteter Stoffstapel, Garnrollen
  h.Flaeche(3,18,14,(u,v)=>{float x=Mathf.Lerp(-.27f,.23f,u),z=Mathf.Lerp(.24f,.62f,v);return new Vector3(x,NaehTisch+.006f+.013f*Mathf.PerlinNoise(x*9+3,z*8+7)+.006f*Mathf.Sin(x*31+z*12),z);});
  for(int i=0;i<4;i++)h.Bohle(new Vector3(-.55f,NaehTisch+.014f+i*.026f,.17f+h.Zufall(-.01f,.01f)),new Vector3(-.33f+h.Zufall(-.012f,.012f),NaehTisch+.014f+i*.026f,.17f),.17f,.025f,Vector3.up,3,3);
  foreach(float x in new[]{.36f,.45f,.53f}){h.Rundholz(new Vector3(x,NaehTisch,.15f),new Vector3(x,NaehTisch+.085f,.15f),.010f,.010f);h.Rundholz(new Vector3(x,NaehTisch+.012f,.15f),new Vector3(x,NaehTisch+.070f,.15f),.027f,.025f,4);}
  var o=new GameObject("Nähtisch"){layer=28};o.transform.SetParent(t,false);o.AddComponent<MeshFilter>().sharedMesh=h.Netz("Nähtisch");o.AddComponent<MeshRenderer>().sharedMaterials=naehStoff;
 }
 // Der Faden zwischen Naht und rechter Hand: ein Meter lang gebaut und auf die wirkliche Strecke gezogen.
 GameObject Naehfaden(){
  var h=new Holzbau(5);h.Rundholz(Vector3.zero,Vector3.up,.0014f,.0014f,4);var o=new GameObject("Nähfaden"){layer=28};o.transform.SetParent(bau.ort,false);o.AddComponent<MeshFilter>().sharedMesh=h.Netz(o.name);var r=o.AddComponent<MeshRenderer>();r.sharedMaterials=naehStoff;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return o;
 }
 // Linke Hand hält den Stoff, die rechte sticht ein und zieht den Faden durch.
 void SchneiderPose(WegFigur x,Skelett rig,float w,float zeit){
  if(!naehplatz)return;if(!x.werkzeug)x.werkzeug=Naehfaden();var t=naehplatz.transform;float u=Mathf.Repeat(zeit/2.6f,1);
  float zug=u<.22f?0:u<.58f?Mathf.SmoothStep(0,1,(u-.22f)/.36f):u<.68f?1:Mathf.SmoothStep(1,0,(u-.68f)/.32f);float wandern=.035f*Mathf.Sin(Mathf.Floor(zeit/2.6f)*1.7f);
  // Der Schneider blickt zur Wand: Seine rechte Seite ist im Tischmaß -X.
  var naht=new Vector3(-.02f+wandern,NaehTisch+.028f,.53f);var links=t.TransformPoint(naht+new Vector3(.13f,.030f,.02f));var rechts=t.TransformPoint(naht+new Vector3(-.075f-.23f*zug,.040f+.17f*zug,.02f-.03f*zug));
  Berufsgesten.Haltung(rig,links,rechts,new Berufszyklus{rumpfVor=Mathf.Lerp(20,17,zug),rumpfDreh=4*zug},w,true,true);
  float gl=Berufsbild.Kontakt(rig,"_l",links,w),gr=Berufsbild.Kontakt(rig,"_r",rechts,w);if(w>=.999f){NaehGriff=Vector2.Max(NaehGriff,new Vector2(gl,gr));WegGriffe[2]=Mathf.Max(WegGriffe[2],gl,gr);}Berufsbild.Greife(rig,"_l",w*.35f,null);Berufsbild.Greife(rig,"_r",w,null);
  var n=t.TransformPoint(naht);var weg=rechts-n;var f=x.werkzeug.transform;f.SetPositionAndRotation(n,Quaternion.FromToRotation(Vector3.up,weg.normalized));f.localScale=new Vector3(1,weg.magnitude,1);x.werkzeug.SetActive(w>.5f);
 }
 // --schneiderprobe: findet er einen Platz, kommt er hin, flickt er mit echtem Material, bleibt der Weg frei, hält der Spielstand?
 IEnumerator Schneiderprobe(){
  int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"SCHNEIDER | ok | ":"ABWEICHUNG | SCHNEIDER | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);
  void Schritt(float dt){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(dt);}
  for(int i=0;i<9000&&f.Dorfkette==null;i++)Schritt(.1f);if(f.Dorfkette==null){Log("ABWEICHUNG | SCHNEIDER | keine Kette");Application.Quit(2);yield break;}
  for(int i=0;i<6000&&f.SchneiderFach==null;i++){Schritt(.1f);if(i%100==0)yield return null;}
  var a=f.SchneiderFach;Soll(a!=null,"Platz an einer Hauswand gefunden");if(a==null){Application.Quit(2);yield break;}
  f.SchneiderLage(out var wand,out var ab);var w=f.Wirtschaft.buch;
  Log("SCHNEIDER | Platz "+a.Arbeitsort+", Wand "+wand+", zum Markt "+Vector2.Distance(a.Arbeitsort,f.MarktPosition(0)).ToString("F1")+" m, zur Engstelle (7, 57) "+Vector2.Distance(a.Arbeitsort,new Vector2(7,57)).ToString("F1")+" m");
  Soll(f.BotPunktProbe(a.Arbeitsort),"Arbeitsplatz bleibt begehbar");{var uhr=System.Diagnostics.Stopwatch.StartNew();bool zu=f.SchneiderSperrt(a.Arbeitsort);Soll(!zu,"Tisch und Schneider verschließen keinen Durchgang, gerechnet in "+uhr.Elapsed.TotalMilliseconds.ToString("F1")+" ms");}
  f.p.ort=f.g.Nahe(a.Arbeitsort+ab*4,.38f,true,a.Arbeitsort);InsBild(.016f,true);Mitspieler(.016f);yield return null;Soll(NaehplatzDa,"Nähtisch steht");if(kettenansicht!=null&&kettenansicht.RauchDa){float rauch=Vector2.Distance(kettenansicht.RauchOrt,a.Arbeitsort);Soll(rauch>3.3f,"Räuchergestell steht nicht im Weg: "+rauch.ToString("F1")+" m");}else Soll(false,"Räuchergestell steht");
  // Auftrag wie im Spiel: Die Berufskleidung des Müllers ist durch, Hanf liegt beim Hof.
  var m=f.DorfPersonVon(Fahrt.MuellerPerson);Soll(m!=null,"Müller ist im Dorf");w.Mitbringen(KettenRegel.Ackerhof,"hanf",6);if(m!=null){m.tuch=1;m.flicken=0;}int vor=f.Schneider.genaeht;bool sah=false,warnah=false;float griff=0;
  IEnumerator Bild(string n,Vector3 auge,Vector3 ziel,float feld){
   versteckt=true;for(int i=0;i<4;i++){InsBild(.016f,true);Mitspieler(.016f);yield return null;}cam.transform.position=auge;cam.transform.LookAt(ziel);cam.fieldOfView=feld;held.ort.gameObject.SetActive(false);Effekte(.0001f);u.Anfang(1280,800,true);Foto(n,1280,800);held.ort.gameObject.SetActive(true);versteckt=false;}
  {var ruht=wegFigur[2]?.g?.ort;Soll(ruht&&wegFigur[2].tracht!=null&&wegFigur[2].tracht.beruf==Berufstracht.Schneider,"Trägt die eigene Tracht");if(ruht&&!f.SchneiderNaeht)yield return Bild("schneider-ruhe",ruht.position+ruht.rotation*Quaternion.Euler(0,205,0)*Vector3.forward*2.6f+Vector3.up*1.5f,ruht.position+Vector3.up*.95f,44);}
  for(int i=0;i<60000&&f.Schneider.genaeht==vor;i++){
   Schritt(.1f);if(i%200==0)yield return null;if(sah||!f.SchneiderNaeht||f.Schneider.werk!="naehen")continue;sah=true;warnah=(a.Ort-a.Arbeitsort).sqrMagnitude<1;
   for(int j=0;j<20;j++){Schritt(.05f);InsBild(.05f,true);Mitspieler(.05f);}WegGriffe[2]=0;NaehGriff=Vector2.zero;for(int j=0;j<56;j++){Schritt(.05f);InsBild(.05f,true);Mitspieler(.05f);}griff=WegGriffe[2];Log("SCHNEIDER | Hände links/rechts "+(NaehGriff*1000).ToString("F0")+" mm, Standort weicht "+Vector2.Distance(a.Ort,a.Arbeitsort).ToString("F2")+" m ab");
   Vector3 P(float s,float v,float h)=>f.g.Szene(wand+ab*v+new Vector2(-ab.y,ab.x)*s)+Vector3.up*h;
   yield return Bild("schneider-seite",P(2.3f,1.5f,1.65f),P(0,.65f,1.05f),42);yield return Bild("schneider-platz",P(1.6f,4.6f,2.2f),P(0,.5f,1.2f),46);yield return Bild("schneider-haende",P(-1.05f,.62f,1.62f),P(0,.5f,.98f),40);
  }
  Soll(sah&&warnah,"Näht am eigenen Tisch");Soll(f.Schneider.genaeht>vor,"Kleidung geflickt: "+(f.Schneider.genaeht-vor));Soll(griff<.03f,"Hände am Stoff, Abstand "+(griff*1000).ToString("F0")+" mm");
  Soll(m!=null&&m.tuch<.5f,"Gewand des Müllers wieder heil: "+(m==null?-1:m.tuch).ToString("F2"));Soll(w.Zugang("garn")>0,"Garn aus Hanf gedreht: "+w.Zugang("garn"));
  // Als Kunde: ein zerschlissenes Gewand aus Stoff, zweimal ansprechen, arbeiten lassen, abholen.
  Fund stueck=null;for(int i=0;i<Haltbarkeit.Plaetze&&stueck==null;i++){var q=f.s.Getragen(i);if(q!=null&&f.FlickpreisVon(q).beruf==SchneiderRegel.Beruf)stueck=q;}
  if(stueck==null){for(int i=0;i<200&&stueck==null;i++){var q=f.Wuerfle(0,2,-1,-1,5);q.rollenMaske=0;if(f.FlickpreisVon(q).beruf==SchneiderRegel.Beruf){f.s.besitz.Add(q);f.Trage(q);stueck=q;}}}
  Soll(stueck!=null&&f.s.Getragen(stueck.slot)==stueck,"Getragenes Stück aus Stoff oder Leder");
  w.Mitbringen(SchneiderRegel.Konto,"leder",3);w.Mitbringen(SchneiderRegel.Konto,"garn",3);
  if(stueck!=null){
   stueck.start=0;stueck.verschleiss=.8f;f.Markt.muenzen=200;var r=f.FlickRechnen(f.FlickStuecke(SchneiderRegel.Beruf));int preis=r.lohn+f.FlickMaterialpreis(r);
   string Rede(){for(int i=0;i<20000&&f.DorfNahe()!=Fahrt.SchneiderPerson;i++){f.p.ort=a.Ort+ab*.9f;if(f.DorfNahe()!=Fahrt.SchneiderPerson)Schritt(.1f);}f.k.gefahr=0;f.DorfAnsprechen();return f.DorfRedeText;}
   string t=Rede();if(f.Angebotsthema!="flicken")t=Rede();Log("SCHNEIDER | Angebot: "+t);Soll(f.Angebotsthema=="flicken"&&t.Contains(preis+" Münzen"),"Nennt Zustand und Preis "+preis);Soll(f.Markt.muenzen==200&&!f.Schneider.kunde.da,"Vor der Zusage kostet es nichts");
   t=Rede();Log("SCHNEIDER | Zusage: "+t);Soll(f.Schneider.kunde.da&&f.Markt.muenzen==200-preis,"Zweites Ansprechen: bezahlt");
   f.SchneiderSichern();var mitten=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));Soll(mitten.Schneider.kunde.da&&mitten.Schneider.kunde.funde.Count==f.Schneider.kunde.funde.Count,"Laufender Auftrag übersteht das Laden");
   for(int i=0;i<60000&&!f.Schneider.kunde.fertig;i++){Schritt(.1f);if(i%200==0)yield return null;}
   Soll(f.Schneider.kunde.fertig&&!f.Schneider.kunde.behelf,"Arbeit mit Material fertig");Soll(stueck.Tausendstel==200&&f.s.Getragen(stueck.slot)==stueck,"Stück bleibt bis zum Abholen getragen");
   t=Rede();Log("SCHNEIDER | Abholen: "+t);Soll(stueck.Tausendstel==1000&&!f.Schneider.kunde.da,"Nach dem Abholen heil: "+stueck.Tausendstel);Soll(f.Markt.muenzen==200-preis,"Kein zweites Mal bezahlt");
   Soll(!f.FlickenSelbst(stueck,out _),"Heiles Stück lässt sich nicht selbst flicken");
  }
  f.SchneiderSichern();var y=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));Soll(y.SchneiderFach!=null&&(y.SchneiderFach.Arbeitsort-a.Arbeitsort).sqrMagnitude<.01f&&y.Schneider.genaeht==f.Schneider.genaeht,"Platz und Zählung überstehen das Laden");
  var kaputt=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));kaputt.schneider="{defekt";var z=new Fahrt(0,0,2,stand:kaputt);z.SchneiderSichern();Soll(z.SchneiderFach==null&&!z.SchneiderSpeicherOk&&z.s.schneider=="{defekt","Unlesbarer Text bleibt unangetastet");
  Soll(w.Bilanz()==null,"Buch stimmt");Log("SCHNEIDER | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
