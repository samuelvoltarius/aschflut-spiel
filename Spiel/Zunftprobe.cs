using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 // Nur für --zunftprobe: derselbe Verschleiß wie im Dorftakt, ohne Tage lang zu warten.
 internal void ZunftProbeTick(string id,float sekunden,bool arbeitet,bool schlaeft,float naesse){for(float t=0;t<sekunden;t+=.5f)ZunftTick(DorfPersonVon(id),.5f,arbeitet,schlaeft,naesse);}
}
public partial class Ablauf {
 // O12: Rang und Abnutzung der Berufskleidung. Regeln, Speichern, Laden und Ganzkörperbilder je Beruf.
 IEnumerator Zunftprobe(){
  int fehler=0,geprueft=0;var d=CultureInfo.InvariantCulture;
  void Info(string t)=>Log("ZUNFT | "+t);
  void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | ZUNFT | "+t);}}
  Bereit();ton.stumm=true;
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);
  Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);
  f.DorfWetter=()=>new Vector4(0,16,0,1);f.DorfProbeUhr(10);for(int i=0;i<40;i++)f.Tick(.05f);

  // Der Wirt kommt sonst erst mit einer gebauten Schankstube.
  if(f.s.wirtperson==null){var w=f.g.Nahe(f.MarktPosition(0)+new Vector2(4,-3),.5f,true,f.MarktPosition(0));f.s.wirtperson=new WirtPerson{gebiet=f.g.id,siedlung=1,x=w.x,z=w.y,arbeitsX=w.x,arbeitsZ=w.y,status=4};}
  // Regeln
  Soll(Fahrt.ZunftRang(1)==0&&Fahrt.ZunftRang(4)==1&&Fahrt.ZunftRang(9)==2&&Fahrt.ZunftRang(16)==3&&Fahrt.ZunftRang(1,2)==2,"Rang folgt der Berufsstufe, ein Meister fällt nicht zurück");
  var ids=new[]{Fahrt.ZunftPerson(Berufstracht.Ackerbauer),Fahrt.MuellerPerson,Fahrt.BaeckerPerson,WirtPerson.Id,Vorortkraft.Id,Fahrt.ZunftHaendler,Fahrt.ZunftBote,Fahrt.ZunftNachbar};
  var arten=new System.Collections.Generic.HashSet<int>();
  foreach(var id in ids){var z=f.Zunft(id);arten.Add(z.beruf);Info(id+" | Beruf "+z.beruf+" | "+Zunfttuch.Raenge[z.rang]+" | Abnutzung "+z.abnutzung.ToString("F2",d)+" | Flicken "+z.flicken);}
  Soll(arten.Count==ids.Length&&!arten.Contains(0),"Acht Personen, acht eigene Gewebe");
  Soll(f.Zunft("spieler").beruf==0,"Die Spielfigur bleibt unverändert");
  var a=f.DorfPersonVon(Fahrt.ZunftPerson(Berufstracht.Ackerbauer));Check(a!=null,"Feldkraft im Dorfleben");
  float vor=f.Zunft(a.id).abnutzung;f.ZunftProbeTick(a.id,300,true,false,0);float trocken=f.Zunft(a.id).abnutzung-vor;
  vor+=trocken;f.ZunftProbeTick(a.id,300,true,false,1);float nass=f.Zunft(a.id).abnutzung-vor;
  Soll(trocken>.05f&&nass>trocken*1.3f,"Arbeit zehrt am Stoff, Nässe stärker: "+trocken.ToString("F3",d)+" / "+nass.ToString("F3",d));
  int geflickt=0,neu=0,tage=0,letzte=a.flicken;float hoch=0;
  for(;tage<60&&neu==0;tage++){f.ZunftProbeTick(a.id,200,true,false,.3f);hoch=Mathf.Max(hoch,f.Zunft(a.id).abnutzung);f.ZunftProbeTick(a.id,100,false,true,0);if(a.flicken>letzte)geflickt++;else if(a.flicken<letzte)neu++;letzte=a.flicken;}
  Soll(geflickt==3&&neu==1&&hoch<=1,"Nachts geflickt "+geflickt+"-mal, dann neues Gewand nach "+tage+" Tagen, höchste Abnutzung "+hoch.ToString("F2",d));

  // Speichern, Laden, alte und falsche Stände
  f.ZunftProbeTick(a.id,900,true,false,0);a.flicken=2;var soll=f.Zunft(a.id);
  // Der Wirt der Probe hat kein Haus; ein echter Stand mit so einem Wirt wird zu Recht abgewiesen.
  var wirtOhneHaus=f.s.wirtperson;f.s.wirtperson=null;
  Soll(Spielstand.Speichere(f,out string fehlt),"Gesichert "+fehlt);var chronik=Spielstand.Lade(0,out fehlt,true);
  f.s.wirtperson=wirtOhneHaus;
  if(chronik!=null){
   var g=new Fahrt(0,0,2,stand:chronik);g.Tick(.02f);var ist=g.Zunft(a.id);Soll(ist.flicken==2&&Mathf.Abs(ist.abnutzung-soll.abnutzung)<.002f,"Geladen: Abnutzung "+ist.abnutzung.ToString("F3",d)+", Flicken "+ist.flicken);
   string alt=System.Text.RegularExpressions.Regex.Replace(chronik.dorfleben,"\"(tuch|flicken|tuchNeu)\":[^,}]*,?","").Replace(",}","}");chronik.dorfleben=alt;
   var h=new Fahrt(0,0,2,stand:chronik);h.Tick(.02f);var zh=h.Zunft(a.id);Soll(!alt.Contains("flicken")&&h.DorfSpeicherOk&&zh.flicken==0&&Mathf.Abs(zh.abnutzung-.34f)<.01f,"Alter Stand ohne die Felder lädt mit Vorgabe "+zh.abnutzung.ToString("F2",d));
  }else Soll(false,"Stand fehlt "+fehlt);
  a.flicken=9;Soll(!Fahrt.DorfGueltig(f.Dorf),"Ungültige Flickenzahl wird abgewiesen");a.flicken=1;
  a.tuch=float.NaN;Soll(!Fahrt.DorfGueltig(f.Dorf),"Ungültige Abnutzung wird abgewiesen");a.tuch=.3f;

  // Bilder: normale Ganzkörperansicht, vier Stände je Person
  var staende=new[]{new Zunftstand{rang=0,abnutzung=0},new Zunftstand{rang=1,abnutzung=.45f,flicken=1},new Zunftstand{rang=2,abnutzung=.12f},new Zunftstand{rang=3,abnutzung=.95f,flicken=3}};
  var namen=new[]{"Feldkraft","Mueller","Baecker","Wirt","Lagerkraft","Haendler"};
  Vector2? Ort(int i)=>i==0?f.Wirtschaft.NpcOrt:i<3?f.WirtschaftFach(ids[i])?.Ort:i==3?f.Wirt?.Ort:i==4?f.VorortPerson?.Ort:f.HaendlerStandort();
  Transform Wurzel(int i)=>i==0?feldkraft?.ort:i<3?(fachGestalt[i-1]?.ort??fachHero[i-1]?.Person.ort):i==3?wirt?.ort:i==4?vorortGestalt?.ort:markthaendler?.ort;
  for(int i=0;i<namen.Length;i++){
   var o=Ort(i);if(!o.HasValue){Soll(false,namen[i]+" nicht vorhanden");continue;}
   f.p.ort=f.g.Nahe(o.Value+new Vector2(3.4f,2.2f),.4f,true,o.Value);InsBild(.04f,true);Mitspieler(.04f);yield return null;
   var w=Wurzel(i);if(!w){Soll(false,namen[i]+" ohne Darstellung");continue;}
   for(int s=0;s<staende.Length;s++){
    Zunfttuch.Vorschau=staende[s];Mitspieler(.01f);
    int treffer=0;foreach(var r in w.GetComponentsInChildren<Renderer>())foreach(var m in r.sharedMaterials)if(m&&m.HasVector("_Zunft")&&m.GetVector("_Zunft").x>0&&Mathf.Abs(m.GetVector("_Zunft").y-staende[s].rang)<.1f)treffer++;
    if(s==0)Soll(treffer>0,namen[i]+": "+treffer+" Werkstoffe tragen das Berufsgewebe");
    // Freie Seite suchen, die Person zeigt nach vorn.
    var q=w.position+Vector3.up*1.0f;float weit=0,gier=0;var vorn=w.forward;
    for(int n=0;n<24;n++){float y=n*Mathf.PI/12;Blick(q,.10f,y,3.6f);var ab=cam.transform.position-q;float frei=Physics.SphereCast(q,.2f,ab.normalized,out var hit,ab.magnitude,~0,QueryTriggerInteraction.Ignore)?hit.distance:ab.magnitude;frei+=1.2f*Mathf.Abs(Vector3.Dot(ab.normalized,vorn));if(frei>weit+.05f){weit=frei;gier=y;}}
    Blick(q,.10f,gier,3.6f);yield return null;Foto("Zunft_"+namen[i]+"_"+s,900,1200);
   }
   Zunfttuch.Vorschau=null;
  }
  Zunfttuch.Vorschau=null;Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
