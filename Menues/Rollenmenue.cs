using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Seite "Profile und Garnituren": oben alle Klassen als Kacheln, darunter Profil und Jagdgarnitur der gewählten.
// Profil und Klasse sind dasselbe; die Klassen selbst stehen in Klassentafel, gezeigt wird nur, was Klassensicht erlaubt.
public partial class Ablauf {
 int rollenFertigProfil=-1; // Platz in Klassentafel
 static readonly string[] Garniturname={"Glutpanzer","Nebelflügel","Kronenhirsch"}; // Klassenart.Serie
 void RollenVerwaltung(){
  var f=fahrt;string npc=f.NaechsterKleidungsNpc(),npcName=Fahrt.NpcKleidungsName(npc);
  var liste=Klassensicht.Liste(f.s.ausruestungsRolle);int wahl=rollenFertigProfil,eigene=f.AktiveKampfklasse;
  if(!liste.Exists(k=>k.Nr==wahl))wahl=eigene>=0?eigene:liste[0].Nr;
  int sp=liste.Count<=4?liste.Count:(liste.Count+1)/2,zeilen=(liste.Count+sp-1)/sp;
  float h=(npc!=null?610:514)+zeilen*70;const float b=1040;float x=Platte("Ausrüstung","Profile und Garnituren",b,h,out float y)+32,g=(b-64-24)/3f,gz=u.textSkala-1;
  float yy=y+122,kb=(b-64-(sp-1)*10)/sp;
  for(int i=0;i<liste.Count;i++){
   var k=liste[i];float kx=x+i%sp*(kb+10),ky=yy+i/sp*70;
   if(u.Zeile(kx,ky,kb,62,k.Nr==wahl)){rollenFertigProfil=wahl=k.Nr;taschenMeldung=null;ton.Effekt("tap",.32f);}
   u.Wort(k.Name,kx+16,ky+21-gz,18,k.Nr==eigene?Gold:Elfen,3,0,0,1,kb-46);if(k.Nr==eigene)u.Symbol("haken",kx+kb-20,ky+20,7,Gold);
   u.Wort(Klassensicht.Waffe(k),kx+16,ky+44+gz,13,Text,0,0,0,1,kb-30);
  }
  var a=Klassentafel.Alle[wahl];yy+=zeilen*70+6;
  // Profil der gewählten Klasse für dich und die Feldkraft in der Nähe
  float pb=npc!=null?230:300;
  u.Wort(a.Name,x,yy+12-gz,20,Gold,3,0,0,1,440);u.Wort(Klassensicht.Waffe(a)+"  ·  "+Garniturname[a.Serie],x,yy+36+gz,14,Text,0,0,0,1,440);
  string grund=wahl==eigene?null:KlassenGrund(a);
  if(u.Knopf(wahl==eigene?"Dein Profil":"Profil wählen",x+b-64-pb-(npc!=null?pb+12:0),yy+2,pb,42,wahl==eigene,wahl!=eigene&&grund==null))KlasseWechseln(a,out taschenMeldung);
  if(npc!=null){
   bool ihres=f.NpcKleidungVon(npc)?.ausruestungsRolle==a.Kennung;
   if(u.Knopf("Für "+npcName,x+b-64-pb,yy+2,pb,42,ihres,!ihres))taschenMeldung=f.NpcRolleWaehlen(npc,a.Kennung)?"Profil gewählt: "+npcName+".":"Unpassende Ausrüstung erst tauschen.";
  }
  yy+=62;
  if(npc!=null){
   for(int i=0;i<3;i++){
    int slot=i;var fund=f.NpcKleidungVon(npc)?.Stueck(i);
    if(u.Knopf(fund==null?Fahrt.JagdSlots[i]+" · leer":"Zurück: "+fund.name,x+i*(g+12),yy,g,36,false,fund!=null,1,14))taschenMeldung=f.NpcZuruecknehmen(npc,slot)?"Fund zurückgenommen.":"Rücknahme benötigt Platz.";
   }
   bool mann=f.NpcKoerperVon(npc)==VierteFigurRig.FigurenId;yy+=42;
   if(u.Knopf("Körperform weiblich",x,yy,g,36,!mann,true,1,14))taschenMeldung=f.NpcKoerperWaehlen(npc,"")?"Körperform gewählt: "+npcName+".":"Körperform nicht verfügbar.";
   if(u.Knopf("Körperform männlich",x+g+12,yy,g,36,mann,true,1,14))taschenMeldung=f.NpcKoerperWaehlen(npc,VierteFigurRig.FigurenId)?"Körperform gewählt: "+npcName+".":"Körperform nicht verfügbar.";
   yy+=48;
  }
  u.Wort("Garnitur aus Jagdwerkstoffen",x,yy+6,18,Gold,3);u.Trenner(x,yy+22,b-64,.6f);yy+=34;
  // Bricht die Kostenzeile bei großer Schrift um, wachsen alle drei Karten gleich mit.
  int kz=1;for(int i=0;i<3;i++)kz=Mathf.Max(kz,u.Zeilen(f.JagdKosten(a.Serie*3+i),g-32,14));float zus=(kz-1)*14*u.textSkala*1.6f;
  for(int i=0;i<3;i++){
   int slot=i;float tx=x+i*(g+12);int rezept=a.Serie*3+i;bool kann=f.JagdKann(rezept);
   u.Mulde(tx,yy,g,142+zus);
   Fundbild(new Fund{slot=i,rank=4,set=Fahrt.JagdSet(a.Serie),schmuck=rezept+1},tx+g-44,yy+6,31);u.Wort(Fahrt.JagdSlots[i],tx+16,yy+22,18,Elfen,4,0,0,1,g-80);
   u.Absatz(f.JagdKosten(rezept),tx+16,yy+46,g-32,14,Text);
   u.Wort("Schmied Stufe "+f.Berufsstufe("held","schmied")+" von "+Fahrt.JagdBerufsstufe(rezept)+" nötig",tx+16,yy+76+zus,14,Grau,0,0,0,1,g-32);
   if(u.Knopf("Fertigen",tx+12,yy+94+zus,g-24,38,false,kann)){var neu=f.ProfilRuestungFertigen(a.Kennung,slot);taschenMeldung=neu==null?"Fertigung nicht möglich.":"Hergestellt für "+a.Name+": "+neu.name;}
  }
  u.Wort(taschenMeldung??grund??"Ein Wechsel behält alle Gegenstände. Alte Funde ohne Profil bleiben tragbar.",x,y+h-88,15,taschenMeldung!=null?Gold:Grau,taschenMeldung!=null?1:0,0,0,1,b-64);
  if(u.Knopf("Klassen",x,y+h-66,175,42)){KlassenOeffnen(wahl);return;}
  if(u.Knopf("Ausbildung",x+b-64-362,y+h-66,175,42)){rollenMenue=false;ausbildungAnsicht=true;}
  if(u.Knopf("Zurück",x+b-64-175,y+h-66,175,42,true))rollenMenue=false;
 }
}
}
