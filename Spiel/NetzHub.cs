using System;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {public partial class Ablauf {
 internal Func<bool> NetzKlickTest;float netzHinweisBis,netzForderungBis,netzDuellBis;int netzDuellZiel;int netzHudHpId,netzHudHp=-1;float netzTrefferBis;int netzTreffer;
 bool NetzFokus()=>WeltprobeFokus!=null?WeltprobeFokus():Application.isFocused;
 void NetzToast(string text,float sekunden=4){netzHinweis=NetzMeldungsText(text);netzHinweisBis=Time.unscaledTime+sekunden;}
 void NetzZeitTick(){NetzWarteTick();if(netzForderung!=null&&Time.unscaledTime>=netzForderungBis){netzForderung=null;NetzToast("Duellanfrage abgelaufen.");}if(netzDuellZiel>0&&Time.unscaledTime>=netzDuellBis){netzDuellZiel=0;NetzToast("Duellanfrage abgelaufen.");}}
 void NetzHubLoeschen(){Array.Clear(netzWarnungen,0,netzWarnungen.Length);netzForderungBis=netzDuellBis=netzHinweisBis=netzTrefferBis=0;netzDuellZiel=netzHudHpId=netzTreffer=0;netzHudHp=-1;}
 bool NetzZielSicht(NetzFigur n){if(n==null||fahrt==null||!NetzKoordinate(n.x)||!NetzKoordinate(n.z))return false;return WeltBeschriftungSichtbar(fahrt.g.Szene(new Vector2(n.x,n.z),1.1f));}
 float NetzDistanz(NetzFigur n)=>n==null||fahrt==null?float.PositiveInfinity:Vector2.Distance(fahrt.p.ort,new Vector2(n.x,n.z));
 NetzFigur NetzWahlAn(Vector2 maus,float radius){var l=weltprobeLeitung;if(l==null||fahrt==null)return null;NetzFigur beste=null;float bester=radius*radius;foreach(var n in l.Figuren){if(n==null||n.id==l.Selbst||n.hp<=0||(n.art!="held"&&n.art!="gegner")||NetzDistanz(n)>20||!NetzKoordinate(n.x)||!NetzKoordinate(n.z))continue;var p=Kartenort(fahrt.g.Szene(new Vector2(n.x,n.z),1.1f));float d=(p-maus).sqrMagnitude;if(d>bester||!NetzZielSicht(n))continue;if(d<bester||beste==null||n.id<beste.id){bester=d;beste=n;}}return beste;}
 NetzFigur NetzNahePerson(){var l=weltprobeLeitung;if(l==null)return null;var gewaehlt=NetzZielFigur(netzZiel);if(gewaehlt!=null&&gewaehlt.art=="held"&&gewaehlt.hp>0&&NetzDistanz(gewaehlt)<=15&&NetzZielSicht(gewaehlt))return gewaehlt;NetzFigur beste=null;float ab=15;foreach(var n in l.Figuren){if(n==null||n.id==l.Selbst||n.art!="held"||n.hp<=0)continue;float d=NetzDistanz(n);if(d>ab||!NetzZielSicht(n))continue;if(d<ab||beste==null||n.id<beste.id){ab=d;beste=n;}}return beste;}
 bool NetzDuellStart(int id){var n=NetzZielFigur(id);if(n==null||n.art!="held"||NetzDistanz(n)>8||!NetzZielSicht(n)||NetzIstGruppe(id)||!NetzDuellHierMoeglich(n))return false;if(!NetzZielBefehl("duell",id))return false;netzDuellZiel=id;netzDuellBis=Time.unscaledTime+20;return true;}
 bool NetzAngriff(int id,bool kunst=false){var n=NetzZielFigur(id);if(n==null||n.hp<=0||!NetzZielSicht(n)||!(n.art=="gegner"||n.art=="held"&&netzStand!=null&&netzStand.duell==id&&!NetzIstGruppe(id)))return false;float reich=EigeneNetzklasse.Weite;if(NetzDistanz(n)>reich)return false;return NetzZielBefehl(kunst?"kunst":"schlag",id);}
 Vector2 NetzSteuern(){NetzZeitTick();if(!Frei||!NetzFokus())return Vector2.zero;
 if(Schulter){
   ReitSteuerung(0,0);
   if(!Test&&mausGefasst&&!mausPause)spielZoom=Mathf.Clamp(spielZoom*Mathf.Exp(-.112f*u.rad),2.72f*groesse,6.82f*groesse);
   if(Gedrueckt(KeyCode.X))seiteKamera*=-1;
   if(Gedrueckt(KeyCode.Home))StartKamera();
 }
 bool kunstwahl=!u.benutzt&&!u.blockiert&&!NetzLiegt&&(Gedrueckt(KeyCode.Mouse1)||pad.da&&PadNeu(PB.Zweitangriff));if(kunstwahl)NetzKunstEinsatz();else kunstwahl=NetzKuensteTasten();
 bool klick=NetzKlickTest!=null?NetzKlickTest():Linksklick;if(!kunstwahl&&klick&&!u.benutzt&&!u.blockiert){var maus=Schulter?new Vector2(u.w*.5f,u.h*.5f):u.Maus;var n=NetzWahlAn(maus,55);netzZiel=n?.id??0;netzHudHpId=0;if(n!=null&&(n.art=="gegner"||n.art=="held"&&netzStand!=null&&netzStand.duell==n.id)&&!NetzAngriff(n.id))NetzToast("Ziel zu weit entfernt oder gerade nicht angreifbar.");}
 if(!kunstwahl&&!klick&&Gedrueckt(KeyCode.Space)&&netzZiel>0&&!u.benutzt&&!NetzAngriff(netzZiel))NetzToast("Ziel wählen und in Reichweite bleiben.");
 if(BelDruck(Bel.Buch)){GeschichteOeffnen();return Vector2.zero;}
 if(Gedrueckt(KeyCode.E)&&!u.benutzt){if(ImNetzraum&&NetzLiegt){NetzraumTat();return Vector2.zero;}if(netzTausch!=null)netzZiel=netzTausch.partner;else if(netzGruppe!=null&&netzGruppe.einladung>0&&Time.unscaledTime<gruppenAblauf)netzZiel=netzGruppe.von;else if(netzForderung!=null)netzZiel=netzForderung.von;else{if(ImNetzraum&&NetzraumGriff(out _,out _)!=MuehleGriff.Keiner){NetzraumTat();return Vector2.zero;}var n=NetzNahePerson();if(NetzMuehleDran){NetzMuehleOeffnen();return Vector2.zero;}if(NetzLehrerDran){NetzWegeOeffnen(true);return Vector2.zero;}if(GeschichteTaste())return Vector2.zero;if(AushangHinweis()!=null){AushangOeffnen();return Vector2.zero;}if(n!=null)netzZiel=n.id;}if(netzZiel>0&&(NetzZielFigur(netzZiel)?.art=="held"||netzTausch!=null||netzForderung!=null||netzGruppe?.einladung>0))Fenster("netzkontext");else NetzToast("Keine sichtbare Person in der Nähe.");}
 return WeltprobeEingabe();}
 readonly Rect[] netzNamen=new Rect[6];int netzNamenszahl;
 readonly System.Collections.Generic.List<Rect> netzTafeln=new System.Collections.Generic.List<Rect>(16); // Tafeln des vorigen Bildes
 // Gildenname in zweiter Zeile unter dem Namen, die eigene Gilde in Gold. Gesäubert wird je Name nur einmal.
 readonly System.Collections.Generic.Dictionary<string,string> netzGildenschild=new System.Collections.Generic.Dictionary<string,string>();
 string NetzGildenschild(NetzFigur n){
   if(n.art!="held"||string.IsNullOrEmpty(n.gilde))return "";
   if(!netzGildenschild.TryGetValue(n.gilde,out string s)){if(netzGildenschild.Count>=64)netzGildenschild.Clear();netzGildenschild[n.gilde]=s=NetzText(n.gilde);}
   return s;
 }
 void NetzNamenszug(){
   netzNamenszahl=0;var f=fahrt;if(f==null||!Frei)return;float grad=13*HudLupe/u.textSkala; // alle Schilder gleich groß, auch bei großer Schrift
   for(int i=0;i<f.NetzZahlFiguren&&netzNamenszahl<netzNamen.Length;i++){
    if(!f.NetzPlakette(i,out var n,out var ort,out string name,out bool freund)||string.IsNullOrEmpty(name))continue;
    Vector2 p=Kartenort(ort);string gilde=NetzGildenschild(n);float klein=grad*.88f,nameHoch=Mathf.Round(grad*u.textSkala+9),breite=Mathf.Clamp(Mathf.Max(u.Breite(name,grad),gilde==""?0:u.Breite(gilde,klein))+22,68,300),hoch=nameHoch+(gilde==""?0:Mathf.Round(klein*u.textSkala+3));
    var r=new Rect(Mathf.Round(p.x-breite*.5f),Mathf.Round(p.y-hoch-1),breite,hoch+1);
    if(r.xMin<14||r.xMax>u.w-14||r.yMin<88||r.yMax>u.h-100)continue;
    var rr=new Rect(r.x-5,r.y-4,r.width+10,r.height+8);bool belegt=false;
    for(int j=0;j<netzNamenszahl;j++)if(rr.Overlaps(netzNamen[j])){belegt=true;break;}foreach(var q in netzTafeln)belegt|=q.Overlaps(rr); // nie unter eine Tafel oder Warnung
    if(belegt)continue;
    netzNamen[netzNamenszahl++]=r;
    int farbe=freund?0xa2e1cd:n.art=="gegner"?0xf39678:n.id==netzZiel?Gold:Elfen;
    u.Grund(r.x,r.y,r.width,hoch,Dunkel,.76f);u.Wort(name,r.center.x,r.y+nameHoch*.5f,grad,farbe,0,1,0,1,breite-9);
    if(gilde!="")u.Wort(gilde,r.center.x,r.y+nameHoch+(hoch-nameHoch)*.5f-2,klein,Gildenliste!=null&&Gildenliste.Drin&&Gildenliste.name==gilde?Gold:Text,0,1,0,1,breite-9);
    if(n.art=="gegner")Zielzeichen(r.x-12,r.y+hoch*.5f,8,NetzZielstufe(n.id,out float za),za);
    if(n.maxhp>0&&n.hp<n.maxhp){u.Grund(r.x,r.y+hoch-1,breite,2,0x38252a);u.Grund(r.x,r.y+hoch-1,breite*Mathf.Clamp01((float)n.hp/n.maxhp),2,0xc5635d);}
   }
 }
 // Gewähltes Ziel oben in der Mitte: Name, Abstand, Leben, darunter die Warnung vor dem Zielwechsel und was auf ihm liegt.
 void NetzZieltafel(NetzFigur ziel){
   const float o=10;int zs=NetzZielstufe(ziel.id,out float za);string lage=NetzLageText(ziel.id),kopf=NetzText(ziel.name)+" · "+Mathf.RoundToInt(NetzDistanz(ziel))+" m · "+ziel.hp+" / "+ziel.maxhp,wort=zs>0?Zielwort(zs):"";
   float x=u.w*.5f,wb=wort==""?0:u.Breite(wort,14,1)+28,lb=lage==""?0:u.Breite(lage,13),zeile=wb+lb+(wb>0&&lb>0?18:0),b=Mathf.Max(260,Mathf.Max(u.Breite(kopf,16),zeile)+44),h=zeile>0?64:42;
   u.Grund(x-b*.5f,o,b,h,Dunkel,.84f);u.Grund(x-b*.5f,o,b,2,zs>0?Zielfarbe(zs):Gold,.9f);
   u.Wort(kopf,x,o+17,16,Elfen,0,1);u.Grund(x-b*.5f+14,o+31,b-28,4,0x38252a);u.Grund(x-b*.5f+14,o+31,(b-28)*(ziel.maxhp>0?Mathf.Clamp01((float)ziel.hp/ziel.maxhp):0),4,ziel.art=="gegner"?0xc5635d:0x6fae7c);
   float lx=x-zeile*.5f;if(wort!=""){Zielzeichen(lx+9,o+50,8,zs,za);u.Wort(wort,lx+28,o+50,14,Zielfarbe(zs),1);lx+=wb+18;}
   if(lage!="")u.Wort(lage,lx,o+50,13,Gold);
   if(Time.unscaledTime<netzTrefferBis)u.Wort("−"+netzTreffer,x+b*.5f+12,o+17,16,Gold);
 }
 void NetzHubHud(){NetzNamenszug();NetzTierschilder();netzTafeln.Clear();NetzTafelnHud();netzTafeln.AddRange(u.hudFelder);}
 void NetzTafelnHud(){NetzZeitTick();var l=weltprobeLeitung;if(l==null||!l.Bereit)return;NetzGefahrZeichnen();u.Lupe(1);u.Lupe(HudLupe);LeitHud();NetzKunstLeiste();NetzKraftHud();NetzTierHud();NetzFlickWache();AushangTick();GeschichteHud();NetzKuensteLeiste();NetzraumHud();NetzFigur selbst=null;foreach(var n in l.Figuren)if(n!=null&&n.id==l.Selbst){selbst=n;break;}if(selbst!=null){float hp=selbst.maxhp>0?Mathf.Clamp01((float)selbst.hp/selbst.maxhp):0;u.Grund(20,18,247,67,Dunkel,.84f);u.Grund(20,18,2,67,Gold,.9f);
   u.Wort(NetzText(selbst.name),34,36,17,Elfen,1,0,0,1,141);u.Wort(selbst.hp+" / "+selbst.maxhp,253,36,13,Elfen,0,2);
   u.Grund(34,50,219,4,0x38252a);u.Grund(34,50,219*hp,4,0xb64c52);{int zs=NetzZielstufeHoechste(out float za);Zielrand(20,18,247,67,zs,za);Zielzeichen(286,51,10,zs,za);}
   u.Wort(Klartext.Klasse(selbst.rolle)+"  ·  "+(selbst.herkunft==1?"Aschenvolk":selbst.herkunft==2?"Gezeitenvolk":selbst.herkunft==3?"Glockenhirten":"Reisende"),34,68,13,Gold,0,0,0,1,218);}
 var ziel=NetzZielFigur(netzZiel);if(ziel!=null){if(netzHudHpId==ziel.id&&netzHudHp>ziel.hp){netzTreffer=netzHudHp-ziel.hp;netzTrefferBis=Time.unscaledTime+1.5f;}netzHudHpId=ziel.id;netzHudHp=ziel.hp;NetzZieltafel(ziel);}
 if(netzGruppe?.mitglieder!=null){int zeile=0;foreach(var m in netzGruppe.mitglieder){if(m==null||m.id==l.Selbst)continue;float y=40+zeile++*32;u.Wort(NetzText(m.name)+" · "+(m.hp<=0?"gefallen":NetzWoMitglied(m)),u.w-240,y,13,Elfen);u.Grund(u.w-240,y+17,126,4,0x38252a);u.Grund(u.w-240,y+17,126*(m.maxhp>0?Mathf.Clamp01((float)m.hp/m.maxhp):0),4,0x9d4652);if(u.Knopf("Ziel",u.w-105,y-3,72,25,netzZiel==m.id))netzZiel=m.id;}}
 string raumtat=NetzraumHinweis(),eingang=netzTausch!=null?"Handel offen · E ansehen":netzGruppe!=null&&netzGruppe.einladung>0&&Time.unscaledTime<gruppenAblauf?"Gruppeneinladung · E ansehen":netzForderung!=null?"Duellanfrage · E ansehen":NetzMuehleDran?NetzMuehleHinweis():NetzLehrerDran?"E · Mit "+NetzLehrer.Name+" sprechen":NetzSelbst()?.hp<=0?"":GeschichteHinweis()??AushangHinweis()??"E · Person    Leertaste · Gegner";NetzHinweis(eingang);float leiste=u.h-(netzKuenste==null?70:118);NetzraumTatHud(raumtat,ref leiste);if(netzHinweis!=""&&Time.unscaledTime<netzHinweisBis)u.Wort(netzHinweis,u.w*.5f,leiste-20,15,Elfen,0,1);ChatHud();u.Lupe(1,textGroesse);}
}}
