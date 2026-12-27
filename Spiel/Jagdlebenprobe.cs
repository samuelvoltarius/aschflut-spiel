using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Jagdlebenprobe (C14): Tageslauf, Wetter, Ruheplätze, Begegnungen, Rückzug der Bosse, Schäden an der Umgebung, Vorzeichen.
public partial class Ablauf {
 IEnumerator Jagdlebenprobe(){
  Bereit();var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  JlAbstaende(m);JlTageslauf(m);yield return null;JlPlaetze(m);yield return null;JlZug(m);yield return null;
  JlBosse(m);yield return null;JlVorzeichen(m);JlDauer(m);yield return null;
  yield return JlBilder(m);
  ZumTitel();Log("Jagdlebenprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static Fahrt JlFahrt(int zone,float weit,float zeit,float regen){
  var f=new Fahrt(0,0,2,6088227);f.k.zeit=zeit;f.FischWetterQuelle=q=>new FischerbootWetter{regen=regen,temperatur=14,wind=Vector2.zero};
  f.k.gegner.RemoveAll(q=>q.zone!=zone&&weit<60);JlStand(f,f.g.zones[zone].P,weit);return f;
 }
 static void JlStand(Fahrt f,Vector2 mitte,float weit){
  for(int i=0;i<24;i++){var q=mitte+Fahrt.Richtung(i*PI/12)*weit;if(f.g.Frei(q,.4f,true)){f.p.ort=q;return;}}
  f.p.ort=mitte+Vector2.up*weit;
 }
 static void JlAbstaende(Kampfmessung m){
  var f=m.f;float eng=1e6f,lager=1e6f;for(int a=0;a<3;a++){lager=Min(lager,f.JagdarenaAbstand(a));for(int b=a+1;b<3;b++)eng=Min(eng,f.JagdarenaAbstand(a,b));}
  int misch=0;var gebiete=new HashSet<int>();foreach(var x in f.k.gegner){if(x.Boss<0)gebiete.Add(x.zone);foreach(var y in f.k.gegner)if(x.zone==y.zone&&x.Boss<0&&y.Boss<0&&x.k/3!=y.k/3)misch++;}
  m.Fall(lager>100&&eng>120&&gebiete.Count>=20&&misch==0,"Arenen liegen auseinander, Jagdgebiete je Verband","Lager bis Arena mindestens "+lager.ToString("F0")+" m, Arenen untereinander "+eng.ToString("F0")+" m, "+gebiete.Count+" Jagdgebiete");
 }
 static float JlRuhe(int zone,float zeit,float regen){
  var f=JlFahrt(zone,24,zeit,regen);int ruhe=0,alle=0;
  for(int i=0;i<7200;i++){f.k.zeit=zeit;f.Tick(Fahrt.Takt);f.ausgabe.Clear();if(i%30==0)foreach(var q in f.k.gegner){alle++;if(q.tat==Tat.Ruhen)ruhe++;}}
  return ruhe/(float)Max(1,alle);
 }
 static void JlTageslauf(Kampfmessung m){
  int[] zonen={9,10,27};string text="";float[,] a=new float[3,3];
  for(int v=0;v<3;v++){a[v,0]=JlRuhe(zonen[v],0,0);a[v,1]=JlRuhe(zonen[v],160,0);a[v,2]=JlRuhe(zonen[v],0,1);
   text+=new[]{"Glut","Nebel","Horn"}[v]+" Tag "+a[v,0].ToString("P0")+" Nacht "+a[v,1].ToString("P0")+" Regen "+a[v,2].ToString("P0")+"; ";}
  m.Fall(a[0,1]>a[0,0]+.2f&&a[2,1]>a[2,0]+.15f&&a[1,1]<a[1,0]&&a[0,2]>a[0,0]+.12f&&a[1,2]<a[1,0]+.02f,"Ruhezeit folgt Tageszeit und Wetter je Verband",text);
  var f=JlFahrt(9,24,0,0);var z=f.k.gegner[0];float tag=f.Sichtweite(z);f.k.zeit=160;float nacht=f.Sichtweite(z);m.Fall(nacht<tag*.9f,"Nachts sehen Gluttiere kürzer",tag.ToString("F1")+" gegen "+nacht.ToString("F1")+" m");
 }
 static void JlPlaetze(Kampfmessung m){
  int fest=0,summe=0;float ruhig=0,offen=0;
  foreach(int zone in new[]{9,10,27}){
   var f=JlFahrt(zone,24,0,0);var orte=new Dictionary<Wache,Vector2>[2]{new Dictionary<Wache,Vector2>(),new Dictionary<Wache,Vector2>()};var schlecht=new HashSet<Wache>();
   for(int i=0;i<12000;i++){f.k.zeit=0;f.Tick(Fahrt.Takt);f.ausgabe.Clear();foreach(var q in f.k.gegner){int t=q.tat==Tat.Ruhen?0:q.tat==Tat.Fressen?1:-1;if(t<0||q.bewegt||q.gast||Vector2.Distance(q.ort,q.tatziel)>.4f)continue;if(!orte[t].TryGetValue(q,out var o))orte[t][q]=q.ort;else if(Vector2.Distance(o,q.ort)>.7f)schlecht.Add(q);}}
   foreach(var q in f.k.gegner){summe++;if(!schlecht.Contains(q)&&orte[0].ContainsKey(q)&&orte[1].ContainsKey(q))fest++;ruhig+=f.g.feld.Luft(q.ruheort);offen+=f.g.feld.Luft(q.futterort);}
  }
  m.Fall(fest==summe&&offen>ruhig,"Tiere kehren an ihren Ruhe- und Futterplatz zurück",fest+" von "+summe+", Freiraum am Ruheplatz im Mittel "+(ruhig/summe).ToString("F1")+" m, am Futterplatz "+(offen/summe).ToString("F1")+" m");
 }
 static void JlZug(Kampfmessung m){
  var f=JlFahrt(17,70,0,0);Wache gast=null,ziel=null;f.k.zeit=0;
  gast=f.k.gegner.Find(q=>q.zone==1&&q.k==0);ziel=f.k.gegner.Find(q=>q.zone==17&&q.k==6);f.k.gegner.RemoveAll(q=>q.zone!=1&&q.zone!=17);
  var heim=gast.heim;f.p.ort=f.g.altar.P;JlStand(f,Vector2.Lerp(gast.heim,ziel.heim,.5f),30);bool los=f.ZugStarten(gast,ziel);float nah=99;int droht=0,weicht=0,t=0;bool ankunft=false,vorher=false;string wer="";
  for(;t<18000&&gast.gast;t++){
   f.k.zeit=0;f.k.gefahr=0;f.Tick(Fahrt.Takt);f.ausgabe.Clear();nah=Min(nah,Vector2.Distance(gast.ort,ziel.ort));if(gast.gast&&gast.zug!=null&&gast.zug.Count==0&&!gast.heimzug)ankunft=true;
   bool jetzt=f.k.gegner.Exists(q=>q.droht>0);if(jetzt&&!vorher)droht++;vorher=jetzt;foreach(var q in f.k.gegner)if(q.weicht>3.9f){weicht++;wer=q.name;}
  }
  m.Fall(los&&ankunft&&!gast.gast&&Vector2.Distance(gast.heim,heim)<.01f&&Vector2.Distance(gast.ort,heim)<6,"Wanderzug ins Nachbarrevier und zurück",(t/60f).ToString("F0")+" s, nächster Abstand "+nah.ToString("F1")+" m, wieder "+Vector2.Distance(gast.ort,heim).ToString("F1")+" m am eigenen Revier");
  m.Fall(droht>0&&weicht>0,"Begegnung: stärkeres Tier droht, schwächeres weicht","Drohen "+droht+", Ausweichen "+weicht+" ("+wer+"), Leben "+gast.max+" gegen "+ziel.max);
  // Von selbst: Spielfigur steht zwischen den Revieren, nach spätestens fünf Minuten ist ein Tier unterwegs.
  f=new Fahrt(0,0,2,6088227);JlStand(f,new Vector2(0,20),4);f.p.ort=f.g.Frei(new Vector2(0,24),.4f,true)?new Vector2(0,24):f.p.ort;t=0;for(;t<18000&&!f.k.gegner.Exists(q=>q.gast);t++){f.k.zeit=0;f.p.hp=f.fx.hp;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}
  m.Fall(t<18000,"Wanderzüge beginnen von selbst","nach "+(t/60f).ToString("F0")+" s");
  var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(kopie,0);var g=new Fahrt(0,0,2,6088227,kopie);var w=g.k.gegner.Find(q=>q.gast);var ur=w?.urheim??default;t=0;if(w!=null)JlStand(g,w.ort,35);for(;w!=null&&w.gast&&t<9000;t++){g.k.zeit=0;g.k.gefahr=0;g.Tick(Fahrt.Takt);g.ausgabe.Clear();}
  m.Fall(w!=null&&!w.gast&&Vector2.Distance(w.heim,ur)<.01f,"Wanderndes Tier findet nach dem Laden heim",(t/60f).ToString("F0")+" s");
 }
 static void JlBosse(Kampfmessung m){
  var alle=new HashSet<string>[3];
  for(int b=0;b<3;b++){
   var f=new Fahrt(0,0,2,6088227);f.s.level=8;f.Werte();if(b==2)f.k.tot[0]=f.k.tot[1]=true;var z=f.k.gegner.Find(q=>q.k==9+b);f.k.gegner.RemoveAll(q=>q!=z);
   alle[b]=new HashSet<string>();string text="";bool gut=true;
   for(int ph=0;ph<3;ph++){
    if(ph>0){
     z.hp=z.max*(ph==1?.6f:.28f);z.alarm=5.8f;z.reiz=true;f.p.ort=f.g.Gehe(z.ort,Vector2.up*2.6f,.34f,true);float vor=Vector2.Distance(z.ort,f.p.ort);int t=0,zeichen=0;f.p.hp=f.fx.hp;f.p.hueter=99;
     f.Tick(Fahrt.Takt);bool los=z.absetzen>0;var fest=f.p.ort;float hp=z.hp;for(;t<200&&z.absetzen>0;t++){f.p.ort=fest;f.p.hueter=99;zeichen+=f.k.zeichen.Count;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}
     float nach=Vector2.Distance(z.ort,fest);gut&=los&&zeichen==0&&nach>vor+1.5f&&z.phase==ph;text+="Phase "+(ph+1)+": Abstand "+vor.ToString("F1")+" auf "+nach.ToString("F1")+" m in "+(t/60f).ToString("F1")+" s; ";
    }
    var muster=new HashSet<string>();float dichte=0;
    for(int t=0;t<3600;t++){
     float a=z.hp;z.hp=z.max*(ph==0?.9f:ph==1?.6f:.28f);z.alarm=5.8f;z.reiz=true;f.p.hp=f.fx.hp;f.p.hueter=99;if(t%240==0)JlStand(f,z.ort,3.5f);f.Tick(Fahrt.Takt);
     foreach(var v in f.ausgabe)if(v.art=="bossCast")muster.Add(v.text);f.ausgabe.Clear();dichte=Max(dichte,f.k.zeichen.Count);if(z.phase!=ph)gut=false;f.k.gegner.RemoveAll(q=>q!=z);
    }
    foreach(var x in muster)alle[b].Add(x);text+=muster.Count+" Muster, bis "+dichte+" Zeichen; ";gut&=muster.Count>=3;
   }
   m.Fall(gut,"Boss "+z.name+": Rückzug beim Phasenwechsel, drei Phasen",text);
  }
  bool eigen=!alle[0].Overlaps(alle[1])&&!alle[1].Overlaps(alle[2])&&!alle[0].Overlaps(alle[2]);m.Fall(eigen,"Jeder Boss kämpft mit eigenen Mustern",string.Join(", ",alle[0])+" | "+string.Join(", ",alle[1])+" | "+string.Join(", ",alle[2]));
 }
 static void JlVorzeichen(Kampfmessung m){
  var f=new Fahrt(0,0,2,6088227);var z=f.k.gegner.Find(q=>q.k==9);f.k.gegner.RemoveAll(q=>q!=z);int ruf=0,luft=0,bild=0;f.Luftstoss=(q,v)=>luft++;f.Faehrtenbild=(i,a,h,w)=>bild=w.Count;
  JlStand(f,z.ort,45);for(int i=0;i<3600;i++){f.Tick(Fahrt.Takt);foreach(var v in f.ausgabe)if(v.art=="fernruf")ruf++;f.ausgabe.Clear();}
  var spur=f.Faehrte(z);string text="";if(spur!=null&&spur.Count>5){f.p.ort=spur[4];f.letzteMeldung=-9;f.Tick(Fahrt.Takt);foreach(var v in f.ausgabe)if(v.art=="info")text=v.text;}
  m.Fall(ruf>=3&&luft==ruf&&bild>20&&text.StartsWith("Frische Fährte"),"Rufe, Laub und Fährte kündigen den Boss an",ruf+" Rufe je Minute in 45 m, Fährte "+(bild*.6f).ToString("F0")+" m; "+text);
  f.p.ort=f.g.altar.P;ruf=0;for(int i=0;i<3600;i++){f.Tick(Fahrt.Takt);foreach(var v in f.ausgabe)if(v.art=="fernruf")ruf++;f.ausgabe.Clear();}m.Fall(ruf==0,"Am Lager bleibt es still",ruf+" Rufe");
 }
 static void JlDauer(Kampfmessung m){
  var f=new Fahrt(0,0,2,6088227);f.NarbeSetzen(new Vector2(-120,-20),2,0,0);f.BaumFaellt(new Vector2(-118,-24),7,1,"probe");bool doppelt=f.BaumFaellt(new Vector2(-118,-24),7,1,"probe");
  var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(kopie,0);kopie.reisen.Clear();var g=new Fahrt(0,0,2,6088227,kopie);
  m.Fall(!doppelt&&g.Narben.Count==1&&g.Baumbrueche.Count==1&&g.k!=f.k,"Narbe und Baum überstehen ein neues Kapitel und das Laden","Narben "+g.Narben.Count+", Bäume "+g.Baumbrueche.Count);
  for(int i=0;i<60;i++)f.NarbeSetzen(new Vector2(-100+i*2,-20),1,1,0);kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));kopie.weltnarben.Add(new Weltnarbe{r=float.NaN});kopie.baumbrueche.Add(null);bool ok=true;try{Spielstand.Teste(kopie,0);}catch(Exception){ok=false;}
  m.Fall(ok&&f.Narben.Count==Fahrt.NarbenGrenze&&kopie.weltnarben.Count==Fahrt.NarbenGrenze&&kopie.baumbrueche.Count==1,"Grenze und Bereinigung","Narben "+kopie.weltnarben.Count);
 }
 IEnumerator JlBilder(Kampfmessung m){
  var kam=new GameObject("Jagdkamera").AddComponent<Camera>();const int B=720,H=460;var rt=new RenderTexture(B,H,24);var bogen=new Texture2D(B*3,H*2,TextureFormat.RGB24,false);
  int baeume=0,narben=0,abdruck=0,faehrten=0;
  for(int b=0;b<3;b++){
   var f=new Fahrt(0,0,2,6088227);f.s.level=8;f.Werte();if(b==2)f.k.tot[0]=f.k.tot[1]=true;var z=f.k.gegner.Find(q=>q.k==9+b);
   Einschiffen(f);yield return null;kam.CopyFrom(cam);kam.enabled=false;kam.fieldOfView=42;kam.targetTexture=rt;
   JlStand(f,z.ort,40);for(int i=0;i<30;i++){Bildgang(Fahrt.Takt);if(i%10==0)yield return null;}
   var spur=f.Faehrte(z);Log("Jagdlebenprobe | Fährte "+z.name+" | "+(spur==null?"nicht gesucht":spur.Count+" Punkte")+", Abstand "+Vector2.Distance(z.ort,f.p.ort).ToString("F0")+" m, Alarm "+z.alarm.ToString("F1"));
   if(spur!=null&&spur.Count>12){
    f.p.ort=spur[6];for(int i=0;i<20;i++)Bildgang(Fahrt.Takt);yield return null;abdruck+=weltnarbenbild.Trittsiegel;if(weltnarbenbild.Trittsiegel>20)faehrten++;f.p.ort=spur[1];f.k.zeichen.Clear();Bildgang(Fahrt.Takt);var q=f.g.Szene(spur[12]);kam.transform.position=q+new Vector3(1.4f,2.6f,2.4f);kam.transform.LookAt(q);kam.Render();RenderTexture.active=rt;bogen.ReadPixels(new Rect(0,0,B,H),b*B,0);RenderTexture.active=null;
   }
   // Zum Rand der Arena, wo Bäume stehen; der Phasenwechsel selbst verändert den Boden.
   Vector2 rand=z.ort;var baum=f.BaumSuchen(z.ort,16);if(baum.HasValue){var bq=new Vector2(baum.Value.x,baum.Value.y);for(float l=2.2f;l<4.5f;l+=.4f){bool frei=false;for(int w=0;w<16&&!frei;w++){var q=bq+Fahrt.Richtung(w*PI/8)*l;if(f.g.Frei(q,z.r,true)&&f.g.Bezirk(q)==z.zone){rand=q;frei=true;}}if(frei)break;}}
   z.ort=rand;f.p.ort=f.g.Gehe(rand,Vector2.up*1.2f,.34f,true);z.hp=z.max*.6f;z.alarm=5.8f;z.reiz=true;
   for(int i=0;i<130;i++){f.p.hp=f.fx.hp;f.p.hueter=99;Bildgang(Fahrt.Takt);if(i%12==0)yield return null;}
   baeume+=f.Baumbrueche.Count;narben+=f.Narben.Count;Log("Jagdlebenprobe | Bild "+z.name+" | Baum in 16 m "+(baum.HasValue?Vector2.Distance(rand,new Vector2(baum.Value.x,baum.Value.y)).ToString("F1")+" m":"keiner")+", Narben "+f.Narben.Count+", Bäume "+f.Baumbrueche.Count);
   if(f.Narben.Count>0){f.p.ort+=Vector2.up*30;f.k.gegner.Clear();foreach(var x in tiere.Values)x.Zeige(false);tiere.Clear();for(int i=0;i<80;i++){f.k.gegner.Clear();f.k.zeichen.Clear();Bildgang(Fahrt.Takt);if(i%12==0)yield return null;}
    var q=f.g.Szene(f.Narben[0].ort);if(f.Baumbrueche.Count>0)q=Vector3.Lerp(q,f.g.Szene(f.Baumbrueche[0].ort),.5f);
    // Blick ohne Stamm davor: die freieste von zwölf Richtungen.
    float frei=-1;Vector3 auge=q+new Vector3(4,4.4f,6);for(int w=0;w<12;w++){var e=q+Quaternion.Euler(0,w*30,0)*new Vector3(0,4.2f,6.6f);float s=Physics.SphereCast(q+Vector3.up*.6f,.35f,(e-q).normalized,out var tr,8,1<<27)?tr.distance:8;var bl=new List<Hain.Baumstelle>();hain.SammleBaeume(new Vector2((q.x+e.x)/2,-(q.z+e.z)/2),4,bl,9);foreach(var x in bl)s=Min(s,Fahrt.StammAbstand(x.ort,new Vector2(q.x,-q.z),new Vector2(e.x,-e.z))*4);if(s>frei){frei=s;auge=e;}}kam.transform.position=auge;kam.transform.LookAt(q+Vector3.up*.3f);kam.Render();RenderTexture.active=rt;bogen.ReadPixels(new Rect(0,0,B,H),b*B,H);RenderTexture.active=null;}
   ZumTitel();yield return null;
  }
  bogen.Apply();File.WriteAllBytes(Path.Combine(report,"Jagdleben.png"),bogen.EncodeToPNG());Destroy(kam.gameObject);rt.Release();
  m.Fall(narben>=3&&baeume>=2&&faehrten==3,"Bosse reißen im Spiel den Boden auf und fällen Bäume","Narben "+narben+", Bäume "+baeume+", Fährten "+faehrten+", Trittsiegel "+abdruck);
 }
}
}
