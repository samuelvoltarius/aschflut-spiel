using System;
using System.Collections.Generic;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Weg durch die Versunkene Mühle in der gemeinsamen Welt (O66). Der Server entscheidet alles, hier wird nur geladen, gezeichnet und gefragt.
// Ablauf, Nachrichten und Regeln: Doku/Wo-ist-was/muehle-server.md und muehle-netzspiel.md.
// Koordinaten der Räume: Netzraum.cs.
public partial class Ablauf {
 [Serializable] sealed class MuehleGast{public int id,hp;public string name;}
 [Serializable] sealed class MuehleLage{public bool drin,hochwasser,offen,keil,geflutet,gewonnen,kampf;public int grad,wehr,wasser,rad,hebel,dauer;public string titel;public MuehleGast[] leute;}
 [Serializable] sealed class MuehleRuf{public int quelle,figur;public string titel,name;public float dauer;}
 enum MuehleGriff{Keiner,Aufstehen,Aufhelfen,Wehrrad,Stauhebel,Keil,Truhe,Ausgang}
 const int Hornblaeserin=1,Hebelrest=2,KeilHolz=4,KeilErz=2;const float RaumTafel=132,RaumAnsage=198,RaumRufHoehe=44,RaumGefahrHoehe=44;const float MuehleGriffWeite=1.9f,KeilWeite=2.2f,HilfeWeite=2.6f,HeilerWeite=12,AusgangWeite=2.6f,UmzugWarten=2;
 MuehleLage muehleLage;string rufTitel="";int rufQuelle;float rufAb,rufDauer,umzugSeit,netzBlick,netzBlickBis;bool netzUmzug,netzWandert,netzGefahrDa;
 readonly Dictionary<int,(string name,float bis)> muehleLeid=new Dictionary<int,(string,float)>();
 float NetzRufRest=>ImNetzraum&&rufQuelle>0?rufAb+rufDauer-Time.unscaledTime:0;
 bool ImNetzraum=>muehleLage!=null&&fahrt!=null&&fahrt.g!=null&&fahrt.g.Muehle;
 void NetzraumLoeschen(){muehleLage=null;rufTitel="";rufQuelle=0;umzugSeit=0;netzWandert=false;muehleLeid.Clear();}
 // true: gehört hierher und ist verarbeitet
 bool NetzraumMeldung(string typ,string json){
  switch(typ){
   case "muehle":{
    var m=JsonUtility.FromJson<MuehleLage>(json);if(m==null||m.wehr<0||m.wehr>100||m.wasser<0||m.wasser>100||m.leute!=null&&m.leute.Length>5)return true;
    if(m.drin)muehleLage=m;else NetzraumLoeschen();return true;}
   case "muehleAnsage":{
    var r=JsonUtility.FromJson<MuehleRuf>(json);if(r==null||r.quelle<=0||!(r.dauer>0&&r.dauer<=10))return true;
    rufQuelle=r.quelle;rufTitel=NetzText(r.titel);rufAb=Time.unscaledTime;rufDauer=r.dauer;fahrt?.NetzAnsage(r.quelle,r.dauer);return true;}
   case "unterbrochen":{ // die Bodenwarnungen räumt danach NetzKunst.cs auf
    var r=JsonUtility.FromJson<MuehleRuf>(json);if(r!=null&&r.quelle==rufQuelle)rufQuelle=0;if(r!=null)fahrt?.NetzAnsage(r.quelle,0);return false;}
   case "muehleLeid":{
    var r=JsonUtility.FromJson<MuehleRuf>(json);if(r!=null&&r.figur>0&&r.dauer>0&&r.dauer<=30)muehleLeid[r.figur]=(NetzText(r.name),Time.unscaledTime+r.dauer);return true;}
   case "muehleFigur":{var r=JsonUtility.FromJson<MuehleRuf>(json);if(r!=null)muehleLeid.Remove(r.figur);return true;}
   case "muehleHieb":case "muehleWoge":return true; // Schlag und Schaden zeigt schon das Figurenbild
  }
  return false;
 }
 NetzFigur NetzSelbst(){var l=weltprobeLeitung;if(l!=null)foreach(var n in l.Figuren)if(n!=null&&n.id==l.Selbst)return n;return null;}

 // ---- Laden und Verlassen: Wo die eigene Figur am Server steht, dorthin zieht das Bild um.
 bool NetzUmzugPlanen(){
  var n=NetzSelbst();if(n==null||fahrt==null)return false;if(danach!=null)return true;int soll=n.raum>=0?Muehlenwelt.Id:2;
  if(fahrt.g.id==soll){umzugSeit=0;return false;}
  // Hochwasser und Wehr stehen in „muehle“; sie kommt im selben Takt oder kurz danach.
  if(umzugSeit<=0)umzugSeit=Time.unscaledTime;
  if(soll==Muehlenwelt.Id&&muehleLage==null&&Time.unscaledTime-umzugSeit<UmzugWarten)return true;
  Plan(()=>NetzUmziehen(soll));return true;
 }
 void NetzUmziehen(int gebiet){
  var f=fahrt;if(f==null||weltprobeLeitung==null)return;float ab=Time.realtimeSinceStartup;netzUmzug=true; // hält die Verbindung über ReiseSchluss hinweg
  try{NetzBautenLoeschen();f.NetzbildLoeschen();f.Reise(gebiet);f.k.gegner.Clear();f.k.gefahr=0;if(f.g.Muehle)NetzraumStand(f,1000);f.NetzAuge=cam;f.NetzbildVorbereiten(true);Einschiffen(f);}
  finally{netzUmzug=false;}
  if(held!=null)held.ort.gameObject.SetActive(false);
  // In die Mühle hinein schauen, draußen zum Tor, wo Odo steht. Der Server kennt noch den alten Blick, bis er den neuen übernimmt.
  var da=NetzSelbst();var blick=f.g.Bruch&&da!=null?f.MuehlenEingang(out _)-new Vector2(da.x,da.z):Vector2.down;
  f.p.winkel=netzBlick=Fahrt.Winkel(blick);netzBlickBis=Time.unscaledTime+1.5f;StartKamera();netzKameraAuf=weltprobeLeitung;
  umzugSeit=0;netzZiel=0;weltprobeBewegt=false;BelegLeeren();NetzGruppeZeichnen();if(f.g.Bruch)NetzBautenMarkieren();
  Log("Netzspiel · Gebiet "+gebiet+" in "+(Time.realtimeSinceStartup-ab).ToString("0.0")+" s");
 }
 // Wo ein Gruppenmitglied steht: im selben Raum die Entfernung, sonst der Ort
 string NetzWoMitglied(GruppenMitglied m){int hier=NetzSelbst()?.raum??-1;return m.raum!=hier?m.raum>=0?"in der Mühle":"draußen":Mathf.RoundToInt(Vector2.Distance(fahrt.p.ort,new Vector2(m.x,m.z)))+" m";}
 string NetzraumHinweis(){if(!ImNetzraum)return null;NetzraumGriff(out _,out var t);return t;}
 // Mühlenwesen sehen aus wie im Einzelspiel (Reisende.cs)
 void NetzraumFiguren(Fahrt f){f.NetzRaum=NetzSelbst()?.raum??-1;if(f.g.Muehle&&f.NetzGegnerbild==null)f.NetzGegnerbild=n=>{bool elite=n.stark==1;var a=GastImSpiel(elite?33+n.wesen/3:21+n.wesen);if(elite)a.ort.localScale=Vector3.one*1.19f;return a;};}
 void NetzGruppeZeichnen(){if(netzGruppe?.mitglieder==null)return;var ids=new List<int>();foreach(var m in netzGruppe.mitglieder)if(m!=null)ids.Add(m.id);fahrt?.NetzgruppeSetzen(ids);}
 // Wehr, Wasser, Räder und Tor für Muehlenbild.cs. Der Server meldet Stufen von zwei Prozent, dazwischen gleitet das Bild.
 void NetzraumStand(Fahrt f,float dt){
  var m=muehleLage;var z=f.k.muehle;if(m==null||z==null)return;
  f.g.hochwasser=m.hochwasser;z.grad=m.grad;z.wehr=Mathf.MoveTowards(z.wehr,m.wehr/100f,dt*.2f);z.wasser=Mathf.MoveTowards(z.wasser,m.wasser/100f,dt*.4f);
  z.offen=m.offen;z.keil=m.keil;z.geflutet=m.geflutet;z.dauer=m.dauer;f.netzRad=m.rad>0?0:m.hebel>0?1:-1;
  f.k.gewonnen=m.gewonnen;f.k.offen[3]=m.gewonnen;f.k.offen[4]=m.offen;f.k.offen[6]=m.keil||m.offen;
 }

 // ---- Taste E im Raum
 MuehleGriff NetzraumGriff(out int wen,out string text){
  wen=0;text=null;var m=muehleLage;var s=NetzSelbst();if(!ImNetzraum||s==null)return MuehleGriff.Keiner;
  if(s.hp<=0){text=m.kampf?Muehlenwort.AufstehenSpaeter:Muehlenwort.Aufstehen;return MuehleGriff.Aufstehen;}
  var p=fahrt.p.ort;bool Nah(Vector2 o,float weit)=>(p-o).sqrMagnitude<=weit*weit;
  bool heiler=netzKuenste?.rolle==NetzHeiler;
  if(m.leute!=null&&(heiler||!m.kampf)){
   float weit=heiler?HeilerWeite:HilfeWeite;string name=null;
   foreach(var g in m.leute){if(g==null||g.hp>0||g.id==s.id)continue;var n=NetzZielFigur(g.id);if(n==null)continue;float d=NetzDistanz(n);if(d<=weit){weit=d;wen=g.id;name=g.name;}}
   if(wen>0){text=Muehlenwort.Aufhelfen(NetzText(name));return MuehleGriff.Aufhelfen;}
  }
  if(!m.offen&&!m.keil&&m.rad!=s.id&&Nah(Muehlenwelt.Wehrrad,MuehleGriffWeite)){text=m.rad>0?Muehlenwort.RadBesetzt:Muehlenwort.Rad;return m.rad>0?MuehleGriff.Keiner:MuehleGriff.Wehrrad;}
  if(m.wasser>Hebelrest&&!m.gewonnen&&m.hebel!=s.id&&Nah(Muehlenwelt.Stauhebel,MuehleGriffWeite)){text=m.hebel>0?Muehlenwort.HebelBesetzt:Muehlenwort.Hebel;return m.hebel>0?MuehleGriff.Keiner:MuehleGriff.Stauhebel;}
  if(!m.offen&&!m.keil&&Nah(Muehlenwelt.Keilkiste,KeilWeite)){int holz=Mathf.Max(0,KeilHolz-NetzBestand("holz")),erz=Mathf.Max(0,KeilErz-NetzBestand("erz"));bool da=holz+erz==0;text=da?Muehlenwort.Keil(KeilHolz,KeilErz):Muehlenwort.KeilFehlt(holz,erz);return da?MuehleGriff.Keil:MuehleGriff.Keiner;}
  if(m.gewonnen&&Nah(Muehlenwelt.Truhe,KeilWeite)){text=Muehlenwort.Truhe;return MuehleGriff.Truhe;}
  if(Nah(new Vector2(fahrt.g.shrines[7].x,fahrt.g.shrines[7].z),AusgangWeite)){text=m.kampf?Muehlenwort.HinausSpaeter:Muehlenwort.Hinaus;return m.kampf?MuehleGriff.Keiner:MuehleGriff.Ausgang;}
  return MuehleGriff.Keiner;
 }
 void NetzraumTat(){
  switch(NetzraumGriff(out int wen,out _)){
   case MuehleGriff.Aufstehen:NetzSende("muehleAufstehen",NetzJson("muehleAufstehen"));break;
   case MuehleGriff.Aufhelfen:NetzSende("rollenkunst",NetzJson("rollenkunst","platz",3,"ziel",wen));break;
   case MuehleGriff.Wehrrad:NetzSende("muehleHalten",NetzJson("muehleHalten","rad",0));break;
   case MuehleGriff.Stauhebel:NetzSende("muehleHalten",NetzJson("muehleHalten","rad",1));break;
   case MuehleGriff.Keil:NetzSende("muehleKeil",NetzJson("muehleKeil"));break;
   case MuehleGriff.Truhe:NetzToast(Muehlenwort.Lohn,7);break;
   case MuehleGriff.Ausgang:NetzSende("muehleVerlassen",NetzJson("muehleVerlassen"));break;
  }
 }

 // ---- Anzeige im Raum
 // Was jetzt mit E geht oder dafür fehlt: mittig über der Leiste, am Boden unter „Du bist gefallen.“
 void NetzraumTatHud(string text,ref float leiste){
  if(string.IsNullOrEmpty(text))return;float b=u.Breite(text,16,1)+36,x=u.w*.5f-b*.5f,y=leiste-38;if(NetzLiegt)y=u.h*.5f+4;else leiste-=42;
  u.Grund(x,y,b,32,Dunkel,.9f);u.Grund(x,y,b,2,Gold,.9f);u.Belegt(x,y,b,32);u.Wort(text,u.w*.5f,y+17,16,Elfen,1,1);
 }
 (string kopf,string text,int anteil) NetzraumZiel(){
  var m=muehleLage;
  if(m.gewonnen)return(Muehlenwort.LaeuftKopf,Muehlenwort.Laeuft,-1);
  if(m.offen)return m.geflutet?("Wasser "+m.wasser+" %",Muehlenwort.Geflutet,m.wasser):
   ("Der Mühlwächter"+(m.wasser>0?"  ·  Wasser "+m.wasser+" %":""),Muehlenwort.Waechter,m.wasser>0?m.wasser:-1);
  foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="gegner"&&n.wesen==Hornblaeserin&&n.stark==1)
   return("Der Vorposten",m.hochwasser&&fahrt.p.ort.y>14?Muehlenwort.Umweg:Muehlenwort.Vorposten,-1);
  return("Wehr "+m.wehr+" %",m.keil?Muehlenwort.KeilHaelt:m.rad>0?Muehlenwort.RadGehalten:Muehlenwort.RadFrei,m.wehr);
 }
 void NetzraumHud(){
  if(!ImNetzraum||!Frei)return;float x=u.w*.5f,jetzt=Time.unscaledTime;var (kopf,text,anteil)=NetzraumZiel();
  const float b=470,y=RaumTafel;u.Grund(x-b/2,y,b,anteil>=0?56:48,Dunkel,.84f);u.Belegt(x-b/2,y,b,anteil>=0?56:48);u.Grund(x-b/2,y,b,2,Wasser,.8f);
  u.Wort(kopf,x,y+16,16,Elfen,1,1,0,1,b-24);u.Wort(text,x,y+36,13,Text,0,1,0,1,b-24);
  if(anteil>=0){u.Grund(x-b/2+16,y+48,b-32,4,0x241d20);u.Grund(x-b/2+16,y+48,(b-32)*anteil/100f,4,Wasser);}
  float rest=NetzRufRest,zeile=RaumAnsage+16;
  if(rest>0){
   zeile+=RaumRufHoehe;u.Belegt(x-160,RaumAnsage,320,36);u.Grund(x-160,y+66,320,36,Dunkel,.9f);u.Wort(rufTitel+"  ·  Unterbrechen",x,y+81,16,0xffaf78,1,1,0,1,300);u.Grund(x-150,y+97,300*Mathf.Clamp01(rest/rufDauer),3,0xff7436);
  }
  // Reinigbares Leid: das eigene immer, fremdes nur für Heiler
  if(netzGefahrDa)zeile+=RaumGefahrHoehe;var s=NetzSelbst();
  if(muehleLage.leute!=null)foreach(var g in muehleLage.leute)if(g!=null&&muehleLeid.TryGetValue(g.id,out var l)&&l.bis>jetzt&&(g.id==s?.id||netzKuenste?.rolle==NetzHeiler)){
   u.Wort((g.id==s?.id?"Auf dir: ":NetzText(g.name)+": ")+l.name+"  ·  "+Mathf.CeilToInt(l.bis-jetzt)+" s",x,zeile,14,0xffaf78,0,1);u.Belegt(x-160,zeile-9,320,18);zeile+=20;}
  if(s!=null&&s.hp<=0)u.Wort(Muehlenwort.Gefallen,x,u.h*.5f-20,24,Elfen,3,1);
 }
}
public partial class Fahrt {
 [NonSerialized]public int netzRad=-1; // gemeinsame Welt: 0 Wehrrad, 1 Stauhebel wird gehalten
 // Bild der Mühlenwesen; null zeichnet wie draußen
 [NonSerialized]public Func<NetzFigur,Gestalt> NetzGegnerbild;
 sealed class NetzFall{public NetzBildEintrag e;public float t;}
 readonly List<NetzFall> netzFall=new List<NetzFall>();
 const float NetzFallDauer=1.19f;
 public void NetzAnsage(int id,float dauer){if(netzBilder.TryGetValue(id,out var e)){e.ansageAb=Time.unscaledTime;e.ansage=dauer;}}
 // Besiegte schickt der Server nicht mehr. Damit sie nicht verschwinden, sinken sie wie im Einzelspiel zu Boden.
 bool NetzSinkt(NetzBildEintrag e){if(e.person==null||e.art!="gegner"||!g.Muehle||netzFall.Count>=12||(e.ort-p.ort).sqrMagnitude>900)return false;netzFall.Add(new NetzFall{e=e});return true;}
 void NetzFallTick(float dt){
  for(int i=netzFall.Count-1;i>=0;i--){
   var f=netzFall[i];f.t+=dt;if(f.t>=NetzFallDauer||f.e.root==null){NetzWeg(f.e);netzFall.RemoveAt(i);continue;}
   float fall=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.116f,NetzFallDauer,f.t));
   f.e.root.transform.rotation=Quaternion.Euler(0,f.e.winkel,0)*Quaternion.Euler(fall*78,0,fall*29);f.e.root.transform.localScale=Vector3.one*Mathf.Max(.003f,1-fall*fall);
   f.e.person.Spiele("react",.35f+f.t,dt,false);
  }
 }
 void NetzFallLeeren(){foreach(var f in netzFall)NetzWeg(f.e);netzFall.Clear();}
 void NetzGegnerPose(NetzBildEintrag e,NetzFigur n,float dt){
  float seit=Time.unscaledTime-e.ansageAb;bool ruft=e.ansage>0&&seit<e.ansage;
  e.person.Spiele(ruft||e.aktionZeit>0?"action":n.aktion=="lauf"?"move":"idle",ruft?.23f+1.04f*seit/e.ansage:e.aktionZeit>0?1.27f+.94f*Mathf.Clamp01(e.aktionZeit/.5f):n.aktion=="lauf"?e.laufZeit:e.zeit+n.id*.717f,dt);
 }
}
}
