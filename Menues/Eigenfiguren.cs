using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Liste der selbst erstellten Figuren (Plätze 6 bis 11): fortsetzen, neu erstellen, archivieren.
public partial class Ablauf {
 bool eigeneListe;int eigenWahl;bool eigenArchiv;
 readonly Chronik[] eigene=new Chronik[Spielstand.EigenAnzahl];readonly string[] eigenFehler=new string[Spielstand.EigenAnzahl];
 void EigeneOeffnen(){
  Taufe();eigeneListe=true;eigenArchiv=false;eTasten=false;eFokus="los";EigeneLesen();
  eigenWahl=0;long neu=-1;for(int i=0;i<eigene.Length;i++)if(eigene[i]!=null&&eigene[i].datum>neu){neu=eigene[i].datum;eigenWahl=i;}
 }
 void EigeneLesen(){for(int i=0;i<eigene.Length;i++)eigene[i]=Spielstand.Lade(Spielstand.EigenAb+i,out eigenFehler[i]);}
 void EigeneFortsetzen(int i){
  var s=eigene[i];if(s==null)return;
  if(Spielstand.Vorlage(s)>=3&&!FalkBild.Verfuegbar(out string fehler)){Melde(fehler);return;}
  ErLaden("Deine Reise geht weiter",()=>{
   var f=new Fahrt(s.hero,s.modus,s.gebiet,(int)((DateTime.UtcNow.Ticks%2147483645)+1),s);
   f.s.stil=!string.IsNullOrEmpty(s.ausruestungsRolle)?Ausruestungsprofile.Stil(s.ausruestungsRolle):s.stil;eigeneListe=false;bruchDemo=false;Einschiffen(f);});
 }
 // Alle vergebenen Namen auf diesem Gerät, einmal gelesen: Bestandsfiguren beider Ordner und eigene Plätze.
 Dictionary<string,string> namenBelegt;
 void NamenLesen(){
  namenBelegt=new Dictionary<string,string>();
  void Nimm(Chronik s,string wo){string n=s?.gestalt?.name;if(!string.IsNullOrEmpty(n))namenBelegt[Eigenfigur.Schluessel(n)]=wo;}
  for(int i=0;i<6;i++){Nimm(Spielstand.Lade(i,out _),"Diesen Namen trägt schon deine Figur auf Platz "+(i+1)+".");Nimm(Spielstand.Lade(i,out _,true),"Diesen Namen trägt schon deine Figur auf Platz "+(i+1)+".");}
  for(int i=0;i<Spielstand.EigenAnzahl;i++)Nimm(Spielstand.Lade(Spielstand.EigenAb+i,out _),"Diesen Namen trägt schon eine deiner eigenen Figuren.");
 }
 string ErNameBelegt(string n){if(namenBelegt==null)NamenLesen();string k;try{k=Eigenfigur.Schluessel(n);}catch(ArgumentException){return null;}return namenBelegt.TryGetValue(k,out var wo)?wo:null;}
 void EigeneSeite(){
  EAnfang(false);float t=u.textSkala,b=Min(1264,u.w-72),x=(u.w-b)*.5f,h=Min(800,u.h-60),y=(u.h-h)*.5f;
  u.Motiv("vesper",0,0,u.w,u.h,.48f,.5f,1,0x645052);u.Verlauf(0,0,u.w,u.h,0x0b0709,.49f,.95f,true);
  u.Stern(x+20,y+28,17);u.Rubrik("Aschflut     /     Eigene Figuren",x+56,y+28);
  u.Wort("Deine Figuren",x,y+84+20*(t-1),45,Elfen,4,0,0,1,b*.7f);
  float zb=136+70*(t-1);if(EKnopf("titel","Zurück",x+b-zb,y+7,zb,42+6*(t-1))||eZurueck){if(eigenArchiv)eigenArchiv=false;else{eigeneListe=false;Plan(ZumTitel);}return;}
  // Reisen mit den früheren festen Figuren bleiben erreichbar, solange es Stände davon gibt.
  TitelLesen();if(!eigenArchiv){float ab=Min(210+70*(t-1),b*.22f),ax=x+b-zb-14;
   if(titelAlteDemo){ax-=ab;if(EKnopf("altebruch","Frühere Figuren",ax,y+7,ab,42+6*(t-1),false,true,15)){eigeneListe=false;Plan(()=>Taufe(false,true));return;}ax-=10;}
   if(titelAlteReise){ax-=ab;if(EKnopf("altereise","Die Schwestern",ax,y+7,ab,42+6*(t-1),false,true,15)){eigeneListe=false;Plan(()=>Taufe());return;}}}
  float ky=y+132+36*(t-1),kb=(b-32)/3,kh=Min(210,(h-300-60*(t-1))*.5f);
  for(int i=0;i<eigene.Length;i++){
   var s=eigene[i];float cx=x+i%3*(kb+16),cy=ky+i/3*(kh+16);string id="platz"+i;bool an=i==eigenWahl,f=EMelde(id,cx,cy,kb,kh),o=u.Bereich(cx,cy,kb,kh);
   u.Grund(cx,cy,kb,kh,an?0x33221b:0x120f14,.88f);if(an||o)u.Verlauf(cx,cy,kb,kh,0xe3934d,.16f,.01f,true);u.Rahmen(cx,cy,kb,kh,an||o?Gold:Linie,an?1:.55f,an?1.7f:1);u.Raute(cx+kb*.5f,cy,7,an?Gold:Linie,1,an);
   if(s!=null){
    u.Wort(s.gestalt.name,cx+22,cy+kh*.24f,29,Elfen,4,0,0,1,kb-44);
    u.Wort(Erstellwahl.Volk(s.gestalt.volk).name+"  ·  "+Erstellwahl.Klassenname(s.stil),cx+22,cy+kh*.48f,16,Text,0,0,0,1,kb-44);
    u.Wort("Stufe "+s.level,cx+22,cy+kh*.7f,16,Gold,1,0,0,1,kb*.4f);u.Wort((s.spielzeit/60).ToString("0")+" Min. gespielt",cx+kb-22,cy+kh*.7f,15,Grau,0,2,0,1,kb*.5f);
   }else{u.Wort(eigenFehler[i]!=null?"Bitte prüfen":"Freier Platz",cx+kb*.5f,cy+kh*.42f,24,eigenFehler[i]!=null?Rot:Grau,4,1,0,1,kb-30);u.Wort(eigenFehler[i]!=null?"Der Stand ist nicht lesbar. Die Dateien bleiben erhalten.":"Neue Figur erstellen",cx+kb*.5f,cy+kh*.66f,15,Text,0,1,0,1,kb-30);}
   if(u.Taste(cx,cy,kb,kh)||f&&eEnter){eFokus=id;eigenArchiv=false;if(an&&s==null&&eigenFehler[i]==null){eigeneListe=false;Plan(ErBeginne);return;}eigenWahl=i;}
  }
  var w=eigene[eigenWahl];float fy=y+h-58,fh=52,ly=ky+2*kh+16+30;
  string lt=eigenArchiv?"Die Figur wird archiviert. Der Stand bleibt als Datei erhalten.":w!=null?Herkunft.Geschichte(w.gestalt.volk,w.herkunft,w.stil):ErLesen()!=null?"Ein angefangener Entwurf wartet auf dich.":"Sechs Plätze für selbst erstellte Figuren.";ErAbsatz(lt,x,ly-8,b,fy-8,eigenArchiv?Rot:Text,16);
  float nb=Min(b*.34f,250+90*(t-1));
  if(EKnopf("neu",ErLesen()!=null?"Entwurf fortsetzen":"Neue Figur erstellen",x,fy,nb,fh,false,ErFreierPlatz()>=0,16)){eigeneListe=false;Plan(ErBeginne);return;}
  if(w!=null){
   if(EKnopf("archiv",eigenArchiv?"Wirklich archivieren":"Archivieren",x+nb+14,fy,nb*.86f,fh,eigenArchiv,true,15)){
    if(!eigenArchiv)eigenArchiv=true;else{eigenArchiv=false;if(!Spielstand.Archiv(Spielstand.EigenAb+eigenWahl,out string fehler))Melde("Archivierung fehlgeschlagen. "+fehler,5);namenBelegt=null;EigeneLesen();}return;}
   if(EKnopf("los","Fortsetzen",x+b-nb,fy,nb,fh,true,true,21,4)){int i=eigenWahl;Plan(()=>EigeneFortsetzen(i));}
  }
 }
}
}
