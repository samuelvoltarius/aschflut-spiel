using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --dorfdienstprobe: Wirt, Heilerin, Stallknecht, Lehrer mit Nachtvertretung (O19) und das Erwachen im Gasthaus der Zuflucht (O21).
// Zusatz --nurregeln lässt die Bilder weg, --nurbilder die Regeln.
public partial class Ablauf {
 IEnumerator Dorfdienstprobe(){
  Bereit();int n=0,fehler=0;
  void Fall(bool ok,string was,string wert=""){n++;if(!ok)fehler++;Log("Dorfdienstprobe | "+(ok?"ok":"ABWEICHUNG")+" | "+was+(wert==""?"":" | "+wert));}
  // Uhrzeit des zweiten oder eines späteren Spieltags.
  float Um(float stunde,int tag=2)=>(Repeat(stunde-10.8f,24)/24+tag)*TalfaunaTal.TagLaenge;
  Fahrt Neu(int klasse=0){var x=KpFertig(klasse,0).f;x.k.gegner.Clear();x.k.gefahr=0;x.k.zeit=Um(12);x.p.ort=x.g.altar.P;x.ausgabe.Clear();return x;}
  if(Flag("--nurbilder")){yield return DorfdienstBilder(Um,Fall);Log("Dorfdienstprobe | Ergebnis | Fälle "+(n-fehler)+"/"+n);Application.Quit(fehler==0?0:2);yield break;}
  var f=Neu();var g=f.g;int haus=Dorfdienste.Gasthaus;

  // 1 Plätze: frei, erreichbar, mit Abstand zu Feuer, Quellstein und zueinander
  var plaetze=new List<Vector2>();var namen=new List<string>();
  for(int i=0;i<Dorfdienste.Alle.Length;i++){plaetze.Add(f.DienstPlatz(i));namen.Add(Dorfdienste.Alle[i].Amt);}
  for(int i=0;i<Klassentafel.Alle.Length;i++)if(f.AusbilderDa(i)){plaetze.Add(f.AusbilderOrt(i,out _));namen.Add("Lehrer "+Klassentafel.Alle[i].Name);}
  var weg=new List<Vector2>();bool frei=true,abstand=true;string liste="";
  for(int i=0;i<plaetze.Count;i++){
   var q=plaetze[i];bool geht=g.Frei(q,.44f,f.Offen)&&g.suche.Finde(g.altar.P,q,f.Offen,weg)&&weg.Count>0&&Vector2.Distance(weg[weg.Count-1],q)<1.2f;frei&=geht;float nah=99;for(int j=0;j<plaetze.Count;j++)if(j!=i)nah=Min(nah,Vector2.Distance(q,plaetze[j]));
   float feuer=Vector2.Distance(q,g.altar.P),quell=Vector2.Distance(q,g.shrines[1].P);bool weit=nah>=1.5f&&feuer>=3.2f&&(i>=Dorfdienste.Alle.Length||quell>=3.2f);abstand&=weit;
   liste+=(i>0?", ":"")+namen[i]+" "+q.ToString("F1")+(geht?"":" UNERREICHBAR")+(weit?"":" ZU NAH "+nah.ToString("F1")+"/"+feuer.ToString("F1")+"/"+quell.ToString("F1"));
  }
  Fall(frei,"Alle Plätze sind frei und zu Fuß erreichbar",liste);Fall(abstand,"Abstand zu Feuer, Quellstein und Nachbarn");
  bool alle=true;string ohne="";for(int i=0;i<Klassentafel.Alle.Length;i++){var a=Klassentafel.Alle[i];if(a.Fertig&&!f.AusbilderDa(i)){alle=false;ohne+=a.Name+" ";}}
  Fall(alle,"Jede fertige Klasse hat einen Lehrer",ohne);
  var doppelt=new HashSet<string>();bool eindeutig=true;foreach(var d in Dorfdienste.Alle)foreach(var x in d.Name)eindeutig&=doppelt.Add(x);
  for(int i=0;i<Klassentafel.Alle.Length;i++)if(f.AusbilderDa(i)){eindeutig&=doppelt.Add(Klassentafel.Alle[i].Ausbilder.Name);eindeutig&=Dorfdienste.NachtName[i]!=""&&doppelt.Add(Dorfdienste.NachtName[i]);}
  Fall(eindeutig,"Kein Name kommt zweimal vor",doppelt.Count+" Namen");

  // 2 Schichten: tags und nachts verschiedene Leute, der Wechsel läuft ohne Sprung zu Fuß
  yield return null;bool wechsel=true,stetig=true,lauf=true;string spruenge="";
  for(int i=0;i<plaetze.Count;i++){
   int nr=i;int klasse=-1;if(i>=Dorfdienste.Alle.Length){int z=i-Dorfdienste.Alle.Length;for(int c=0;c<Klassentafel.Alle.Length;c++)if(f.AusbilderDa(c)&&z--==0){klasse=c;break;}}
   bool Stand(out bool nacht,out Vector2 o,out bool geht)=>klasse<0?f.DienstStand(nr,out nacht,out o,out _,out geht):f.AusbilderStand(klasse,out nacht,out o,out _,out geht);
   f.k.zeit=Um(12);wechsel&=Stand(out bool t,out _,out _)&&!t;f.k.zeit=Um(1);wechsel&=Stand(out t,out _,out _)&&t;
   foreach(float h in new[]{Dorfdienste.Morgen,Dorfdienste.Abend}){
    float ab=Um(h);bool war=false,warNacht=false,gegangen=false;Vector2 vor=default;
    for(float s=-1;s<80;s+=.1f){f.k.zeit=ab+s;bool da=Stand(out bool nacht,out var o,out bool geht);gegangen|=da&&geht;
     if(da&&war&&nacht==warNacht&&Vector2.Distance(vor,o)>.3f){stetig=false;spruenge+=namen[i]+" "+h+" Uhr +"+s.ToString("F1")+" s "+Vector2.Distance(vor,o).ToString("F1")+" m; ";}
     if(da&&war&&nacht!=warNacht&&s>.2f){stetig=false;spruenge+=namen[i]+" tauscht ohne Pause; ";}
     war=da;warNacht=nacht;vor=o;}
    if(!gegangen){lauf=false;spruenge+=namen[i]+" geht nicht; ";}
   }
  }
  Fall(wechsel,"Mittags und um 1 Uhr stehen verschiedene Leute da");Fall(stetig,"Schichtwechsel ohne Sprung",spruenge);Fall(lauf,"Beim Wechsel gehen alle zum Haus und kommen von dort");
  f.k.zeit=0;bool anfang=true;for(int i=0;i<Dorfdienste.Alle.Length;i++)anfang&=f.DienstStand(i,out bool nn,out var o0,out _,out _)&&!nn&&Vector2.Distance(o0,f.DienstPlatz(i))<.01f;Fall(anfang,"Zu Reisebeginn stehen alle auf ihrem Platz");

  // 3 Ansprechen
  yield return null;f=Neu();g=f.g;
  bool Neben(int i){f.k.zeit=Um(12);var q=f.DienstPlatz(i);f.p.ort=q+(g.altar.P-q).normalized*1.2f;f.k.gefahr=0;return f.AusbilderText(out string text)&&text.Contains(Dorfdienste.Alle[i].Name[0])&&f.AusbilderTat();}
  f.p.hp=5;f.p.traenke=0;Fall(Neben(Dorfdienste.Heiler)&&f.p.hp>=f.fx.hp-.5f&&f.p.traenke>=3,"Die Heilerin füllt Leben und Tränke","Leben "+f.p.hp+" von "+f.fx.hp+", Tränke "+f.p.traenke);
  f.k.dorfgasthausBekannt=false;Fall(Neben(Dorfdienste.Wirt)&&f.k.dorfgasthausBekannt,"Beim Wirt lernt man das Gasthaus kennen");
  f.k.reittierBekannt=false;Fall(Neben(Dorfdienste.Stall),"Der Stallknecht antwortet auch ohne Tier");
  f.ReitOrtSichern();var stall=f.DienstPlatz(Dorfdienste.Stall);
  if(f.k.reittierBekannt){f.k.reittierOrt=g.Nahe(g.zones[1].P,.95f,f.Offen,g.zones[1].P);float fern=Vector2.Distance(f.k.reittierOrt,stall);bool da=Neben(Dorfdienste.Stall);float nah=Vector2.Distance(f.k.reittierOrt,stall);Fall(da&&fern>40&&nah<9&&g.Frei(f.k.reittierOrt,.95f,f.Offen),"Der Stallknecht holt ein abgelegenes Reittier",fern.ToString("F0")+" m, danach "+nah.ToString("F0")+" m");}
  else Fall(false,"Reittier für die Prüfung vorhanden");
  f.k.gefahr=5;Fall(!f.AusbilderText(out _),"Im Kampf spricht niemand");f.k.gefahr=0;
  Fall(f.Ortsdienste().Count==10&&f.Ortsdienste().Exists(x=>x.name=="Herberge"&&x.wer==Dorfdienste.Alle[0].Name[0]&&x.offen),"Diensttafel nennt den Wirt und bleibt bei zehn Zeilen");
  for(int kl=0;kl<3;kl++){var x=Neu(kl);var o=x.AusbilderOrt(kl,out _);x.p.ort=o+(x.g.altar.P-o).normalized*1.2f;Fall(x.AusbilderText(out string text)&&text.Contains(Dorfdienste.Grundlehrer[kl].Name)&&x.AusbilderTat(),"Lehrer der Klasse "+Klassentafel.Alle[kl].Name+" spricht",text);yield return null;}

  // 4 Rückkehr
  f=Neu();g=f.g;var tuer=f.HausTuer(haus);
  Vector2 Fallen(Vector2 wo){f.p.ort=wo;f.k.gefahr=0;f.p.hueter=0;f.p.schild=0;f.p.hp=1;f.Leiden(9e5f,null);f.Erwachen();return f.p.ort;}
  f.k.dorfgasthausBekannt=false;f.k.gasthausBekannt=false;var fernOrt=g.Nahe(g.zones[1].P,.44f,f.Offen,g.zones[1].P);
  bool unbekannt=Vector2.Distance(Fallen(fernOrt),g.altar.P)<.5f;Fall(unbekannt,"Unbekanntes Gasthaus: Zuflucht");
  f.p.ort=g.Nahe(tuer,.44f,f.Offen,g.altar.P);for(int i=0;i<200&&!f.k.dorfgasthausBekannt;i++){f.k.gefahr=0;f.Tick(Fahrt.Takt);}Fall(f.k.dorfgasthausBekannt,"Vorbeigehen an der Tür genügt als Besuch");
  int splitter=f.s.splitter,teile=f.s.besitz.Count;f.ausgabe.Clear();var da1=Fallen(fernOrt);
  Fall(Vector2.Distance(da1,tuer)<3.2f&&g.Frei(da1,.4f,f.Offen)&&g.suche.Finde(da1,g.altar.P,f.Offen,weg)&&weg.Count>0&&f.p.hp>=f.fx.hp&&f.s.splitter==splitter&&f.s.besitz.Count==teile,"Bekanntes Gasthaus: erwacht vor der Tür, nichts verloren, nichts bezahlt",da1.ToString("F1")+", "+Vector2.Distance(da1,tuer).ToString("F1")+" m von der Tür");
  Fall(f.ErwachenText.Contains("Gasthaus"),"Der Knopf nennt das Gasthaus",f.ErwachenText);
  f.k.gegner.Add(f.Stelle(2,g.Nahe(tuer,.5f,f.Offen,g.altar.P),3,false));Fall(Vector2.Distance(Fallen(fernOrt),g.altar.P)<.5f,"Feinde vor der Tür: Zuflucht");f.k.gegner.Clear();
  var bau=f.Bau(haus);bau.teil[0]=1;bau.schutt[0]=true;Fall(!f.HausBewohnbar(haus)&&Vector2.Distance(Fallen(fernOrt),g.altar.P)<.5f&&!f.Ortsdienste().Exists(x=>x.name=="Herberge"&&x.offen),"Zerstörtes Haus: Zuflucht, Herberge geschlossen");
  bool draussen=true;foreach(float h in new[]{2f,12f}){f.k.zeit=Um(h);draussen&=f.DienstStand(0,out _,out var o,out _,out _)&&Vector2.Distance(o,f.DienstPlatz(0))<.01f;}Fall(draussen,"Bei zerstörtem Haus steht der Wirt weiter draußen");bau.teil[0]=0;bau.schutt[0]=false;
  // Eigene Schankstube und Dorfgasthaus: das nähere zählt.
  f.k.zeit=Um(12);var platz=g.Nahe(g.zones[3].P,.44f,f.Offen,g.zones[3].P);f.s.siedlungen??=new List<Siedlung>();var ort=new Siedlung{id=1,gebiet=g.id,name="Probe",x=platz.x,z=platz.y};ort.bauten??=new List<Siedlungsbau>();ort.bauten.Add(new Siedlungsbau{id=77,art=6,x=platz.x,z=platz.y+30});f.s.siedlungen.Add(ort);
  f.s.wirtperson=new WirtPerson{gebiet=g.id,siedlung=1,bau=77,x=platz.x,z=platz.y,arbeitsX=platz.x,arbeitsZ=platz.y,status=4};f.k.gasthausBekannt=true;
  var a1=Fallen(platz);var a2=Fallen(g.altar.P);Fall(Vector2.Distance(a1,platz)<4.6f&&Vector2.Distance(a2,tuer)<3.2f,"Zwei bekannte Gasthäuser: das nähere zählt",a1.ToString("F1")+" und "+a2.ToString("F1"));
  // Speichern und alte Stände
  f=Neu();f.k.dorfgasthausBekannt=true;var neu=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(neu,0);bool bleibt=neu.Reise(f.g.id).dorfgasthausBekannt;
  var alt=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s).Replace("\"dorfgasthausBekannt\":true,","").Replace(",\"dorfgasthausBekannt\":true",""));Spielstand.Teste(alt,0);
  Fall(bleibt&&!alt.Reise(f.g.id).dorfgasthausBekannt,"Besuch bleibt gespeichert, alte Stände laden ohne ihn");
  yield return null;if(!Flag("--nurregeln"))yield return DorfdienstBilder(Um,Fall);
  Log("Dorfdienstprobe | Ergebnis | Fälle "+(n-fehler)+"/"+n);Application.Quit(fehler==0?0:2);
 }
 IEnumerator DorfdienstBilder(Func<float,int,float> um,Action<bool,string,string> fall){
  var f=KpFertig(0,0).f;Einschiffen(f);yield return null;f.k.gegner.Clear();var g=f.g;
  IEnumerator Gang(int zahl){for(int i=0;i<zahl;i++){f.k.gefahr=0;f.p.hp=f.fx.hp;Bildgang(Fahrt.Takt);if(i%6==0)yield return null;}}
  foreach(bool nacht in new[]{false,true}){
   f.k.zeit=um(nacht?1:12,2);
   for(int i=0;i<Dorfdienste.Alle.Length;i++){
    var o=f.DienstPlatz(i);f.p.ort=g.Nahe(o+(g.altar.P-o).normalized*1.4f,.44f,f.Offen,g.altar.P);f.Stopp();yield return Gang(60);
    string name="Dienst"+Dorfdienste.Alle[i].Amt+(nacht?"Nacht":"Tag");Foto(name,1440,900);var zu=(g.altar.P-o).normalized;var kam=zu*2.6f+new Vector2(zu.y,-zu.x)*2;RpNah(name+"Nah",o,new Vector3(kam.x,1.7f,-kam.y));
    int id=Fahrt.GefaehrtenId+130+2*i+(nacht?1:0);bool da=f.FigurBlick(id,out var sieht);float mit=da?Vector2.Dot(sieht,(f.p.ort-o).normalized):-9;fall(f.AusbilderText(out string hinweis)&&hinweis.Contains(Dorfdienste.Alle[i].Name[nacht?1:0]),Dorfdienste.Alle[i].Amt+" ist vom Feuer her ansprechbar, "+(nacht?"nachts":"tags"),(hinweis??"kein Hinweis")+", Abstand "+Vector2.Distance(f.p.ort,o).ToString("F1")+" m, Platz "+o.ToString("F1"));fall(mit>.9f,Dorfdienste.Alle[i].Amt+" schaut den Ansprechenden an, "+(nacht?"nachts":"tags"),mit.ToString("F2"));
   }
   f.p.ort=g.altar.P;yield return Gang(60);int soll=f.AusbilderSichtbar().Count;Foto("Feuerkreis"+(nacht?"Nacht":"Tag"),1440,900);RpNah("Feuerkreis"+(nacht?"Nacht":"Tag")+"Weit",g.altar.P,new Vector3(6,6.5f,9));
   fall(f.NetzbildAnzahl>=soll&&soll>=6,"Personen im Bild, "+(nacht?"nachts":"tags"),f.NetzbildAnzahl+" Figuren, "+f.NetzbildEchte+" voll, erwartet "+soll);
  }
  // Lehrer schauen zum Feuer
  f.k.zeit=um(12,2);f.p.ort=g.altar.P;yield return Gang(60);float schief=1;int lehrer=0;for(int i=0;i<Klassentafel.Alle.Length;i++)if(f.AusbilderDa(i)){var lo=f.AusbilderOrt(i,out var soll2);if(f.FigurBlick(Fahrt.GefaehrtenId+91+i,out var ist)){lehrer++;schief=Min(schief,Vector2.Dot(ist,soll2));}}
  fall(lehrer>=3&&schief>.9f,"Die Lehrer schauen zum Feuer",lehrer+" Lehrer, "+schief.ToString("F2"));
  // Schichtwechsel unterwegs
  f.k.zeit=um(Dorfdienste.Abend,2)+2.5f;f.p.ort=g.Nahe(f.HausTuer(Dorfdienste.Gasthaus)+(g.altar.P-f.HausTuer(Dorfdienste.Gasthaus)).normalized*3,.44f,f.Offen,g.altar.P);yield return Gang(30);Foto("Schichtwechsel",1440,900);
  float gang=1;int geher=0;for(int i=0;i<Dorfdienste.Alle.Length;i++)if(f.DienstStand(i,out bool nn,out _,out var ri,out bool geht)&&geht&&f.FigurBlick(Fahrt.GefaehrtenId+130+2*i+(nn?1:0),out var ist)){geher++;gang=Min(gang,Vector2.Dot(ist,ri));}
  fall(geher>0&&gang>.5f,"Beim Schichtwechsel geht niemand rückwärts",geher+" unterwegs, "+gang.ToString("F2"));
  // Niederlage und Erwachen
  f.k.zeit=um(12,3);f.k.dorfgasthausBekannt=true;f.p.ort=g.Nahe(g.zones[1].P,.44f,f.Offen,g.zones[1].P);f.p.hueter=0;f.p.schild=0;f.p.hp=1;f.Leiden(9e5f,null);for(int i=0;i<90;i++){Bildgang(Fahrt.Takt);if(i%6==0)yield return null;}Foto("Besiegt",1440,900);
  f.Erwachen();Fenster("");yield return Gang(50);Foto("ErwachtImGasthaus",1440,900);RpNah("ErwachtNah",f.p.ort,new Vector3(2.8f,2.2f,4.6f));
  Fenster("karte");auftragsAnsicht=dienstAnsicht=true;for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("Diensttafel",1440,900);textGroesse=1.5f;LesbarkeitAnwenden();for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("DiensttafelGross",1440,900);textGroesse=1;LesbarkeitAnwenden();auftragsAnsicht=dienstAnsicht=false;Fenster("");
 }
}
}
