using System;
using System.Collections.Generic;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Z58 · Reisen gegen Gebühr. Mitfahren: die Figur sitzt auf dem wirklichen Handelswagen und kommt an, wenn er ankommt.
// Pferd holen: ein Stallknecht schickt das eigene Reittier zu Fuß durchs Tal. Nichts springt, nichts wird übersprungen.
// art: 0 keine Reise, 1 auf dem Handelswagen reise.
[Serializable] public sealed class MitreiseStand {
 public int version=1,art,reise,von,nach,gezahlt;public float weg;
 public bool tierUnterwegs;public float tierX,tierZ,tierSeit;public int tierGezahlt;
}
public sealed partial class Chronik {public string mitreise;}
public partial class Fahrt {
 public const float FahrgeldMeter=30;public const int PferdGebuehr=4;const float PferdTempo=2.2f;
 MitreiseStand mitreise;public bool MitreiseSpeicherOk{get;private set;}=true;
 MitreiseStand Mitreise{get{if(mitreise==null)MitreiseLaden();return mitreise;}}
 public MitreiseStand MitreiseJetzt=>Mitreise;
 public bool FaehrtMit=>g!=null&&g.Bruch&&(mitreise!=null||!string.IsNullOrEmpty(s.mitreise))&&Mitreise.art==1;
 void MitreiseLaden(){
  MitreiseSpeicherOk=true;mitreise=new MitreiseStand();if(string.IsNullOrEmpty(s.mitreise))return;MitreiseStand d=null;try{d=JsonUtility.FromJson<MitreiseStand>(s.mitreise);}catch(Exception){}
  if(d==null||d.version!=1||d.art<0||d.art>1||d.gezahlt<0||d.gezahlt>9999||d.tierGezahlt<0||d.von<0||d.von>4||d.nach<0||d.nach>4||!DorfZahl(d.weg,0,1e6f)||!DorfZahl(d.tierSeit,0,1e9f)||!SiedlungsPunktGueltig(new Vector2(d.tierX,d.tierZ))){MitreiseSpeicherOk=false;Ablauf.Log("Mitreise nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}
  mitreise=d;
 }
 public void MitreiseSichern(){if(MitreiseSpeicherOk&&mitreise!=null&&(mitreise.art!=0||mitreise.tierUnterwegs||!string.IsNullOrEmpty(s.mitreise)))s.mitreise=JsonUtility.ToJson(mitreise);}

 // ------------------------------------------------ Auf dem Wagen
 public int Fahrgeld(Handelsroute r)=>Mathf.Max(1,Mathf.CeilToInt(HandelswegLaenge(r)*(1-r.Fortschritt)/FahrgeldMeter));
 public string FahrtDauer(Handelsroute r){float rest=HandelswegLaenge(r)*(1-r.Fortschritt)/Mathf.Max(.7f,r.Tempo);return rest<90?"gut eine Minute":Mathf.CeilToInt(rest/60)+" Minuten";}
 // Warum geht es gerade nicht? null heißt: aufsteigen möglich.
 public string MitfahrSperre(){
  if(!MitreiseSpeicherOk)return "Die Mitreise ist nicht lesbar gespeichert.";if(FaehrtMit)return "Du fährst schon mit.";if(!HaendlerErreichbar())return "Kein Wagen in der Nähe.";var r=Markt.routen[0];
  if(Reitet)return "Steig zuerst ab.";if(Sprung.Aktiv||Wasser.Schwimmt||SturzSichtbar||p.schub>0)return "Komm erst zur Ruhe.";
  if(r.Panne>0||r.Festgefahren||r.WegGesperrt||r.KarrenBergung>0||r.UeberfallPhase==2)return "Der Wagen steht gerade fest.";if(r.Fortschritt>.92f)return "Der Wagen ist gleich da.";
  return Markt.muenzen<Fahrgeld(r)?"Dafür fehlen dir Münzen.":null;
 }
 public bool MitfahrtBeginnen(out string text){
  text=MitfahrSperre();if(text!=null)return false;var r=Markt.routen[0];int geld=Fahrgeld(r);Stopp();Markt.muenzen-=geld;
  var m=Mitreise;m.art=1;m.reise=r.HandelsNr;m.von=r.Start;m.nach=r.Ziel;m.gezahlt=geld;m.weg=HandelswegLaenge(r)*(1-r.Fortschritt);k.heimkehr=0;MitfahrtOrt(r);MitreiseSichern();geaendert=true;
  text="Aufgestiegen. "+geld+(geld==1?" Münze":" Münzen")+" bis "+MarktName(r.Ziel)+". "+TasteAnsprechen+" steigt ab.";return true;
 }
 void MitfahrtOrt(Handelsroute r){KarrenStellung(r,out var achse,out var pos);var vor=(pos-achse).normalized;p.ort=achse-vor*.9f;p.winkel=p.richtung=Winkel(-vor);p.unterwegs=false;p.tempo=0;}
 // Absteigen geht immer. Wer unterwegs absteigt, weil der Wagen steht oder überfallen wird, bekommt den Rest zurück.
 public bool MitfahrtBeenden(string grund=null){
  if(!FaehrtMit)return false;var m=mitreise;var r=Markt.routen.Find(x=>x.HandelsNr==m.reise);var ort=p.ort;Vector2 hinten=ort;
  if(r!=null){KarrenStellung(r,out var achse,out var pos);var vor=(pos-achse).normalized;hinten=achse-vor*1.75f;}else hinten=ort;
  Vector2 platz=g.Nahe(hinten,.36f,Offen,g.altar.P);
  int zurueck=0;if(r!=null&&(r.Panne>0||r.Festgefahren||r.WegGesperrt||r.KarrenBergung>0||r.UeberfallPhase==2||r.Umkehr!=0)&&m.weg>1)zurueck=Mathf.Clamp(Mathf.FloorToInt(m.gezahlt*Mathf.Clamp01(HandelswegLaenge(r)*(1-r.Fortschritt)/m.weg)),0,m.gezahlt);
  m.art=0;m.reise=0;m.gezahlt=0;m.weg=0;Markt.muenzen+=zurueck;p.ort=platz;Sprung.Beenden("Absteigen",true);Sprung.kapitel=k;Sprung.frau=p;Sprung.ort=p.ort;Sprung.bekannt=true;MitreiseSichern();geaendert=true;
  Sage((grund??"Abgestiegen.")+(zurueck>0?" Der Händler gibt dir "+zurueck+(zurueck==1?" Münze":" Münzen")+" zurück.":""));return true;
 }
 // Ersetzt den Fußtakt, solange die Figur auf dem Wagen sitzt. Die Welt läuft normal weiter.
 bool MitfahrtSchritt(float dt){
  if(!FaehrtMit)return false;Stopp();k.heimkehr=0;p.schub=0;
  // Wer inzwischen anderswo ist (Tod, anderes Gebiet), sitzt nicht mehr auf dem Wagen.
  {var w=Markt.routen.Find(x=>x.HandelsNr==mitreise.reise);if(w!=null&&(Handelsposition(w)-p.ort).sqrMagnitude>400){mitreise.art=0;MitreiseSichern();return false;}}
  Tick(dt,Vector2.zero,false,false,false,null,0);if(!FaehrtMit)return true;var m=mitreise;var r=Markt.routen.Find(x=>x.HandelsNr==m.reise);
  if(p.hp<=0){m.art=0;MitreiseSichern();return true;}
  if(r==null){MitfahrtBeenden("Du bist da: "+MarktName(m.nach)+".");return true;}
  MitfahrtOrt(r);
  if(k.gefahr>0||r.UeberfallPhase==2)MitfahrtBeenden("Gefahr! Du springst ab.");else if(r.KarrenBergung>0)MitfahrtBeenden("Der Wagen kippt, du springst ab.");else if(r.Umkehr!=0)MitfahrtBeenden("Der Händler muss umkehren.");
  return true;
 }

 // ------------------------------------------------ Reittier holen lassen
 readonly List<Vector2> pferdWeg=new List<Vector2>();int pferdPunkt;float pferdHalt;bool pferdSuche;
 public bool PferdKommt=>MitreiseSpeicherOk&&g.Bruch&&Mitreise.tierUnterwegs;
 public string PferdSperre(){
  int ort=PostStelle();if(ort<0)return "Das geht an einem Markt.";if(!MitreiseSpeicherOk||!k.reittierBekannt)return "Du hast noch kein Reittier.";if(Reitet)return "Du sitzt schon im Sattel.";if(PferdKommt)return "Dein Reittier ist schon unterwegs.";
  if((k.reittierOrt-p.ort).sqrMagnitude<20*20)return "Dein Reittier steht gleich hier.";return Markt.muenzen<PferdGebuehr?"Dafür fehlen dir Münzen.":null;
 }
 public bool PferdHolen(out string text){
  text=PferdSperre();if(text!=null)return false;int ort=PostStelle();var ziel=g.Nahe(MarktPosition(ort)+Richtung(Winkel(k.reittierOrt-MarktPosition(ort)))*6,1f,Offen,MarktPosition(ort));
  if(!PferdPlanen(ziel)){text="Von dort führt kein sicherer Weg hierher.";return false;}
  var m=Mitreise;m.tierUnterwegs=true;m.tierX=ziel.x;m.tierZ=ziel.y;m.tierSeit=FolgenZeit;m.tierGezahlt=PferdGebuehr;Markt.muenzen-=PferdGebuehr;MitreiseSichern();geaendert=true;
  float lang=0;var v=k.reittierOrt;foreach(var q in pferdWeg){lang+=(q-v).magnitude;v=q;}int min=Mathf.Max(1,Mathf.CeilToInt(lang/PferdTempo/60));text="Dein Reittier wird geholt. Es braucht "+(min==1?"etwa eine Minute.":"etwa "+min+" Minuten.");return true;
 }
 bool PferdPlanen(Vector2 ziel){pferdPunkt=0;pferdHalt=0;pferdSuche=g.suche.FindeBreit(k.reittierOrt,ziel,Offen,.95f,pferdWeg,q=>ReitWassertiefe==null||ReitWassertiefe(q)<=.25f)&&pferdWeg.Count>0;return pferdSuche;}
 void PferdEnde(string text,bool zurueck){var m=mitreise;if(zurueck)Markt.muenzen+=m.tierGezahlt;m.tierUnterwegs=false;m.tierGezahlt=0;pferdSuche=false;MitreiseSichern();geaendert=true;Sage(text);}
 void MitreiseTick(float dt){
  if(!g.Bruch||probe||dt<=0||!PferdKommt)return;var ziel=new Vector2(mitreise.tierX,mitreise.tierZ);
  if(Reitet){PferdEnde("Du bist deinem Reittier entgegengegangen.",false);return;}
  if((k.reittierOrt-ziel).sqrMagnitude<2.5f){PferdEnde("Dein Reittier steht bereit.",false);return;}
  if(!pferdSuche){if((pferdHalt+=dt)<3)return;if(!PferdPlanen(ziel)){if(FolgenZeit-mitreise.tierSeit>TalfaunaTal.TagLaenge*2)PferdEnde("Dein Reittier kam nicht durch. Du bekommst die Gebühr zurück.",true);return;}}
  foreach(var x in k.gegner)if(x.hp>0&&(x.ort-k.reittierOrt).sqrMagnitude<64)return; // Vor Feinden bleibt das Tier stehen.
  float weg=PferdTempo*dt;var vor=k.reittierOrt;
  while(weg>0&&pferdPunkt<pferdWeg.Count){var d=pferdWeg[pferdPunkt]-k.reittierOrt;float l=d.magnitude;if(l<=weg){pferdPunkt++;weg-=l;if(l>0)k.reittierOrt=g.Gehe(k.reittierOrt,d,.9f,Offen);continue;}k.reittierOrt=g.Gehe(k.reittierOrt,d/l*weg,.9f,Offen);break;}
  var ist=k.reittierOrt-vor;freiTempo1=ist/dt;if(ist.sqrMagnitude>.0000001f){k.reittierWinkel+=Abstand(k.reittierWinkel,Winkel(ist))*Mathf.Min(1,dt*3);pferdHalt=0;geaendert=true;}
  else if((pferdHalt+=dt)>4)pferdSuche=false; // Etwas steht im Weg: neu suchen.
  if(pferdPunkt>=pferdWeg.Count&&(k.reittierOrt-ziel).sqrMagnitude>=2.5f)pferdSuche=false;
 }
}
public partial class Ablauf {
 public float MitfahrtGriff{get;private set;}
 // Sitz auf der hinteren Bordwand, Blick zurück auf den Weg. Der Sitz folgt dem Wagenkasten samt Neigung.
 bool MitfahrtPose(float dt,bool marke){
  if(handelskarren==null||!handelskarren.Sichtbar)return false;var r=held.rig;var sitz=handelskarren.Sitz;
  held.ort.SetPositionAndRotation(sitz-Vector3.up*.95f,handelskarren.SitzRichtung);r.laufAnteil=0;r.schwimmAnteil=0;held.stil=fahrt.s.stil;held.zeichen.arbeitVerwahrt=1f;VorDemSchritt();
  held.nachhaltung=()=>MitfahrtSitz();if(held.gewebe!=null)held.gewebe.mitte=1;
  try{held.Pose(Fahrt.Stellungen[fahrt.s.stil],.25f,dt,false,.15f,0);}finally{held.nachhaltung=null;if(held.gewebe!=null){held.gewebe.mitte=0;held.gewebe.niveau=Auftritt.Grund;held.gewebe.boden=Aussenkontakt;}}
  var hinten=handelskarren.SitzRichtung;held.zeichen.Hinlegen(handelskarren.Ladeboden+hinten*new Vector3(.27f,.05f,-.62f),hinten*Quaternion.LookRotation(Vector3.right,Vector3.back));return true;
 }
 void MitfahrtSitz(){
  var r=held.rig;var sitz=handelskarren.Sitz;held.ort.position+=sitz+Vector3.up*.09f-r.Welt("pelvis");Vector3 vor=held.ort.forward,auf=held.ort.up;
  // Stoff hinter der Bordwand liegt auf dem Wagenboden oder der Ladung, davor hängt er frei.
  if(held.gewebe!=null){float grund=held.ort.InverseTransformPoint(handelskarren.Ladeboden).y;held.gewebe.niveau=grund;held.gewebe.boden=a=>a.z>.03f?Auftritt.Grund-grund:0;}
  Vector3 Lokal(Vector3 w)=>held.ort.InverseTransformPoint(w)-Vector3.up*r.hoehe;MitfahrtGriff=0;
  for(int side=0;side<2;side++){string suf=side==0?"_l":"_r";float sign=side==0?-1:1;var seit=held.ort.right*sign;
   int a=r.mass.nr["thigh"+suf],b=r.mass.nr["calf"+suf],c=r.mass.nr["foot"+suf];r.Kette(a,b,c,Lokal(sitz+seit*.13f+vor*.42f-auf*.36f),r.stelle[b]+new Vector3(sign*.05f,.25f,.6f),1);
   a=r.mass.nr["upperarm"+suf];b=r.mass.nr["lowerarm"+suf];c=r.mass.nr["hand"+suf];var halt=sitz+seit*.29f-vor*.02f+auf*.11f;Vector3 schulter=r.stelle[a];float reich=(r.stelle[b]-schulter).magnitude+(r.stelle[c]-r.stelle[b]).magnitude;var griff=schulter+Vector3.ClampMagnitude(Lokal(halt)-schulter,reich*.97f);r.Kette(a,b,c,griff,r.stelle[b]+new Vector3(sign*.25f,0,-.3f),1);}
  r.Anwenden();for(int side=0;side<2;side++)MitfahrtGriff=Mathf.Max(MitfahrtGriff,Vector3.Distance(r.Welt(side==0?"hand_l":"hand_r"),sitz+held.ort.right*(side==0?-.29f:.29f)-vor*.02f+auf*.11f));
 }
 void MitreiseZeilen(){
  var f=fahrt;if(f.FaehrtMit){var r=f.Markt.routen.Find(x=>x.HandelsNr==f.MitreiseJetzt.reise);if(r!=null)Lage("Unterwegs nach "+f.MarktName(r.Ziel)+"  ·  "+Mathf.RoundToInt(r.Fortschritt*100)+" %",Gold);if(Handlung("Absteigen")&&f.MitfahrtBeenden())Speichern();return;}
  if(f.HaendlerErreichbar()&&f.MitfahrSperre()==null){var r=f.Markt.routen[0];int geld=f.Fahrgeld(r);if(Handlung("Mitfahren bis "+f.MarktName(r.Ziel)+"  ·  "+geld+(geld==1?" Münze":" Münzen"))){f.MitfahrtBeginnen(out var text);Melde(text);Speichern();}}
  if(f.PferdKommt)Lage("Dein Reittier ist auf dem Weg",Gold);else if(f.PferdSperre()==null&&Handlung("Reittier holen lassen  ·  "+Fahrt.PferdGebuehr+" Münzen")){f.PferdHolen(out var text);Melde(text);Speichern();}
 }
}
}
