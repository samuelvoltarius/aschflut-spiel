using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Ablauf der eigenen Geschichte. Der Fortschritt liegt nur im eigenen Profil (Chronik.erinnerung). Nichts hier schreibt in
// Wirtschaft, Dorf, Ansehen oder Gebiet; deshalb können sich die Geschichten zweier Spieler nicht in die Quere kommen.
// Alte Spielstände ohne das Feld beginnen beim ersten Auftrag, Profile ohne Herkunft bekommen keine Geschichte.
[Serializable] public sealed class Erinnerungsstand {
 public int volk=-1,herkunft=-1; // eingefroren beim ersten Fortschritt
 public int auftrag,schritt,wahl; // wahl: 0 offen, 1 weitererzählt, 2 für sich behalten
}
public sealed partial class Chronik {public Erinnerungsstand erinnerung=new Erinnerungsstand();}
public partial class Fahrt {
 public const float ErinnerungWeite=2.4f;public const int ErinnerungPunkte=24,ErinnerungSplitter=4;
 Gebiet erinnerungGebiet;readonly Dictionary<Erinnerungsschritt,Vector2> erinnerungOrte=new Dictionary<Erinnerungsschritt,Vector2>();
 public Erinnerungsgeschichte Geschichte=>s==null||s.herkunft<0||g==null||!g.Bruch||probe?null:Erinnerungsdaten.Fuer(s.art,s.herkunft);
 Erinnerungsstand ErinnerungStand(Erinnerungsgeschichte q){
  var z=s.erinnerung??(s.erinnerung=new Erinnerungsstand());
  if(z.volk>=0&&(z.volk!=s.art||z.herkunft!=s.herkunft))z=s.erinnerung=new Erinnerungsstand();
  z.auftrag=Clamp(z.auftrag,0,q.auftraege.Length);z.wahl=Clamp(z.wahl,0,2);
  z.schritt=z.auftrag>=q.auftraege.Length||q.auftraege[z.auftrag].wahl?0:Clamp(z.schritt,0,q.auftraege[z.auftrag].schritte.Length-1);
  return z;
 }
 static string ErinnerungId(int i)=>"erinnerung."+i;
 // Was jetzt möglich ist: ein Schritt, bei der Entscheidung zwei. Leer, wenn fertig oder zurückgestellt.
 static readonly Erinnerungsschritt[] keinSchritt=new Erinnerungsschritt[0];readonly Erinnerungsschritt[] einSchritt=new Erinnerungsschritt[1];
 public Erinnerungsschritt[] ErinnerungOffen(){
  var q=Geschichte;if(q==null)return keinSchritt;var z=ErinnerungStand(q);if(z.auftrag>=q.auftraege.Length)return keinSchritt;
  var n=Notiz(ErinnerungId(z.auftrag));if(n!=null&&n.pause)return keinSchritt;var a=q.auftraege[z.auftrag];if(a.wahl)return a.schritte;einSchritt[0]=a.schritte[z.schritt];return einSchritt;
 }
 public Vector2 ErinnerungPlatz(Erinnerungsschritt x){
  if(erinnerungGebiet!=g){erinnerungGebiet=g;erinnerungOrte.Clear();}
  if(!erinnerungOrte.TryGetValue(x,out var o)){var m=g.zones[x.zone].P;o=erinnerungOrte[x]=g.Nahe(m+x.versatz,.7f,true,m,8);}return o;
 }
 // Fehlt der Schmied gerade, richtet Vesper es aus. Sie ist immer da.
 public string ErinnerungPerson(Erinnerungsschritt x){
  return AuftragErreichbar(x.person)?x.person:VesperPerson;
 }
 Erinnerungsschritt ErinnerungHier(float weite=ErinnerungWeite){
  Erinnerungsschritt best=null;foreach(var x in ErinnerungOffen())if(x.person==null){float d=Vector2.Distance(p.ort,ErinnerungPlatz(x));if(d<weite){weite=d;best=x;}}return best;
 }
 public bool ErinnerungNah(float weite,out Vector2 ort){var x=ErinnerungHier(weite);ort=x==null?default:ErinnerungPlatz(x);return x!=null;}
 static string ErinnerungKosten(Erinnerungsschritt x)=>x.stoff<0?"":x.menge+" × "+Jagdstoffe[x.stoff]+" oder "+x.splitter+" Splitter";
 public bool ErinnerungAktionText(out string text){
  text=null;if(k==null||k.gefahr>0)return false;var x=ErinnerungHier();if(x==null)return false;text=x.aktion;
  if(x.stoff>=0)text+=" ("+(s.vorrat[x.stoff]>=x.menge?x.menge+" × "+Jagdstoffe[x.stoff]:x.splitter+" Splitter")+")";return true;
 }
 // Handeln am Ort oder bei Vesper; die übrigen Leute antworten über das normale Ansprechen.
 bool ErinnerungHandeln(int id){
  if(p.hp<=0)return false;
  // Beim ersten Ansprechen begrüßt Vesper wie immer, danach kommt die eigene Geschichte.
  if(id==8){if(VesperGespraeche<1)return false;foreach(var x in ErinnerungOffen())if(x.person!=null&&ErinnerungPerson(x)==VesperPerson){
    VesperGespraeche++;geselle.text=ErinnerungRede(x,VesperPerson);geselle.bis=k.zeit+10;geselle.sperre=geselle.bis;geselle.art="point";geselle.start=k.zeit;return true;}
   return false;}
  if(id>=0)return false;var o=ErinnerungHier();if(o==null)return false;
  if(k.gefahr>0){ErinnerungZeigen("Nicht jetzt. Erst muss es hier wieder ruhig sein.");return true;}
  Stopp();if(o.nurNachts!=null&&!Weltzeit.IstNacht(k.zeit)){ErinnerungZeigen(o.nurNachts);return true;}
  if(o.stoff>=0){if(s.vorrat[o.stoff]>=o.menge)s.vorrat[o.stoff]-=o.menge;else if(s.splitter>=o.splitter)s.splitter-=o.splitter;else{ErinnerungZeigen("Dafür brauchst du "+ErinnerungKosten(o)+".");return true;}}
  ErinnerungZeigen(o.text);ErinnerungWeiter(o);return true;
 }
 void ErinnerungZeigen(string text){VesperStill(13);fundText=text;fundBis=k.zeit+13;fundKapitel=k;fundOrt=p.ort;}
 bool ErinnerungGespraech(string id,out string rede){
  rede=null;foreach(var x in ErinnerungOffen())if(x.person!=null&&ErinnerungPerson(x)==id){rede=ErinnerungRede(x,id);VesperStill(9);return true;}return false;
 }
 // Vespers Hinweise haben in der Anzeige Vorrang und würden den eigenen Satz sonst verdecken.
 void VesperStill(float dauer){if(geselle==null)return;geselle.bis=0;geselle.sperre=Max(geselle.sperre,k.zeit+dauer);}
 string ErinnerungRede(Erinnerungsschritt x,string id){string t=x.person==id?x.text:Erinnerungsdaten.Leute[x.person].wer+" lässt dir ausrichten: „"+x.text+"“";ErinnerungWeiter(x);return t;}
 void ErinnerungWeiter(Erinnerungsschritt x){
  var q=Geschichte;var z=ErinnerungStand(q);var a=q.auftraege[z.auftrag];z.volk=s.art;z.herkunft=s.herkunft;geaendert=true;
  if(a.wahl)z.wahl=x==a.schritte[0]?1:2;else if(++z.schritt<a.schritte.Length){Anstoss("petal",p.ort,0x9fd8e6);return;}
  string alt=ErinnerungId(z.auftrag);z.auftrag++;z.schritt=0;s.splitter+=ErinnerungSplitter;Anstoss("petal",p.ort,0x9fd8e6);Punkte(ErinnerungPunkte);
  // Wer diese Geschichte verfolgt, wird gleich zum nächsten Auftrag geführt.
  if(Auftragsbuch!=null&&Auftragsbuch.verfolgt==alt)Auftragsbuch.verfolgt=z.auftrag<q.auftraege.Length?ErinnerungId(z.auftrag):"";
  Anstoss("info",p.ort,text:z.auftrag<q.auftraege.Length?"Deine Geschichte · "+q.auftraege[z.auftrag].titel:"Deine Geschichte · Du erinnerst dich an "+q.verloren+".");
 }
 void ErinnerungZeilen(List<AuftragsZeile> l){
  var q=Geschichte;if(q==null)return;var z=ErinnerungStand(q);
  for(int i=0;i<q.auftraege.Length&&i<=z.auftrag;i++){
   var a=q.auftraege[i];bool fertig=i<z.auftrag;int bis=fertig?a.schritte.Length:z.schritt;string text=a.anfang;var ziele=new List<string>();var getan=new List<bool>();
   if(a.wahl){ziele.Add(a.schritte[0].ziel);getan.Add(fertig&&z.wahl==1);ziele.Add("Oder: "+a.schritte[1].ziel);getan.Add(fertig&&z.wahl==2);if(fertig&&z.wahl>0)text+=" "+a.schritte[z.wahl-1].text;}
   else for(int n=0;n<a.schritte.Length;n++){ziele.Add(n<=bis?a.schritte[n].ziel:"Danach geht es weiter");getan.Add(n<bis);if(n<bis)text+=(a.schritte[n].person!=null?" "+Erinnerungsdaten.Leute[a.schritte[n].person].wer+": „"+a.schritte[n].text+"“":" "+a.schritte[n].text);}
   var x=fertig?null:a.schritte[a.wahl?0:bis];string wer=x?.person==null?null:ErinnerungPerson(x);
   var ort=x==null?(Vector2?)null:x.person==null?ErinnerungPlatz(x):DorfOrt(wer);
   string next=x==null?"":a.wahl?"Beides ist richtig. "+a.schritte[0].ziel+". Oder: "+a.schritte[1].ziel+".":x.person==null?x.ziel+"."+(x.stoff>=0?" Du brauchst "+ErinnerungKosten(x)+".":""):x.ziel+"."+(wer!=x.person?" "+DorfName(wer)+" richtet es dir aus.":"");
   l.Add(Zeile(new AuftragsZeile{id=ErinnerungId(i),art=Auftragsart.Erinnerung,titel=a.titel,geber="Deine Erinnerung",voraussetzung=i==0?"Keine.":"„"+q.auftraege[i-1].titel+"“ abgeschlossen.",stand=fertig?3:1,ort=ort,naechstes=next,
    lohn=ErinnerungSplitter+" Splitter, "+ErinnerungPunkte+" Erfahrung und ein Stück deiner Geschichte",empfaenger="Nur du",alternativen=a.wahl?"Erzählen oder für dich behalten. Der Lohn ist gleich.":x!=null&&x.stoff>=0?ErinnerungKosten(x)+".":"Lass dir Zeit. Diese Geschichte läuft nicht weg.",pausierbar=true},ziele.ToArray(),getan.ToArray(),text,"Eigene Erinnerung"));
  }
 }
}
// Leiser, kühler Schein am Ort der eigenen Erinnerung. Nur der Finder sieht ihn.
sealed class Erinnerungslicht:IDisposable {
 Lichtschrift licht;bool versucht;
 public void Tick(Fahrt f,Camera cam){
  if(f==null||!cam||f.k==null||!f.ErinnerungNah(26,out var ort)){licht?.Leeren();return;}
  if(!versucht){versucht=true;try{licht=new Lichtschrift();}catch(Exception e){Ablauf.Log("Erinnerungslicht fehlt: "+e.Message);}}if(licht==null)return;
  float puls=.5f+.5f*Sin(f.k.zeit*1.3f);licht.Beginn(cam,f.g);
  for(int i=0;i<4;i++){float t=Repeat(f.k.zeit*.16f+i*.25f,1),w=i*2.4f+f.k.zeit*.35f;licht.Punkt(f.g.Szene(ort+new Vector2(Cos(w),Sin(w))*.28f*(1-t*.5f),.15f+t*1.1f),.035f,0x9fd8e6,(.35f+.25f*puls)*Sin(t*PI),0);}
  licht.Ende();
 }
 public void Dispose(){licht?.Dispose();licht=null;}
}
}
