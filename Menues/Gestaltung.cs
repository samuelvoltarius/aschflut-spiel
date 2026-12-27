using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Eigene Figur: Vorlage wählen (Reisewahl), hier Name und Aussehen am lebenden Modell einstellen.
// Der Entwurf bleibt je Platz als Datei liegen, bis die Reise beginnt oder er zurückgesetzt wird.
public partial class Ablauf {
 bool gestaltOffen,gestaltVergleich,gestaltTippt;int gestaltProfil;
 Eigenfigur gestaltEntwurf;FigurVerlauf gestaltVerlauf;readonly bool[] gestaltFest=new bool[Eigenfigur.Felder];
 FalkBild gestaltFalk;System.Random gestaltZufall=new System.Random();string gestaltInfo;
 readonly Eigenfigur[] gestaltNeu=new Eigenfigur[6];
 string EntwurfPfad(int profil)=>Path.Combine(Spielstand.Ordner,(bruchDemo?"Entwurf-Demo":"Entwurf")+profil+".json");
 Eigenfigur EntwurfLesen(int profil){
  try{string p=EntwurfPfad(profil);if(!File.Exists(p))return null;var g=JsonUtility.FromJson<Eigenfigur>(File.ReadAllText(p));
   // Ein halb getippter Name darf im Entwurf stehen; alles andere muss gültig sein.
   if(g==null||g.Leer)return null;var ohne=g.Kopie();ohne.name=null;return ohne.Fehler()==null?g:null;}catch(Exception e){Log("Entwurf · "+e.Message);return null;}
 }
 void EntwurfSichern(){
  try{Directory.CreateDirectory(Spielstand.Ordner);string p=EntwurfPfad(gestaltProfil);File.WriteAllText(p+".neu",JsonUtility.ToJson(gestaltEntwurf));if(File.Exists(p))File.Delete(p);File.Move(p+".neu",p);}
  catch(Exception e){gestaltInfo="Entwurf konnte nicht gesichert werden.";Log("Entwurf · "+e.Message);}
 }
 void EntwurfVerwerfen(int profil){try{if(File.Exists(EntwurfPfad(profil)))File.Delete(EntwurfPfad(profil));}catch(Exception e){Log("Entwurf · "+e.Message);}gestaltNeu[profil]=null;}
 string VorlagenName(int profil)=>NetzTitelFiguren[profil];
 string PlatzName(int profil){
  var g=profile?[profil]!=null&&!(ersetzen&&profil==AktuellesProfil)?profile[profil].gestalt:gestaltNeu[profil];
  return g!=null&&!string.IsNullOrEmpty(g.name)?g.name:VorlagenName(profil);
 }
 // Namen sind auf diesem Gerät eindeutig. In der gemeinsamen Welt vergibt sie allein der Server.
 string NameBelegt(string name,int profil){
  string k=Eigenfigur.Schluessel(name);
  for(int i=0;i<6;i++)if(i!=profil){
   var s=Spielstand.Lade(i,out _,bruchDemo);string n=s?.gestalt?.name??gestaltNeu[i]?.name;
   if(!string.IsNullOrEmpty(n)&&Eigenfigur.Schluessel(n)==k)return "Diesen Namen trägt schon deine Figur auf Platz "+(i+1)+".";
  }
  return ErNameEigen(k);
 }
 // Auch die selbst erstellten Figuren auf den Plätzen 7 bis 12 zählen mit.
 string ErNameEigen(string k){for(int i=0;i<Spielstand.EigenAnzahl;i++){var s=Spielstand.Lade(Spielstand.EigenAb+i,out _);if(!string.IsNullOrEmpty(s?.gestalt?.name)&&Eigenfigur.Schluessel(s.gestalt.name)==k)return "Diesen Namen trägt schon eine deiner eigenen Figuren.";}return null;}
 void GestaltOeffnen(int profil){
  if(profil>=3&&!FalkBild.Verfuegbar(out string fehler)){Melde(fehler);return;}
  var start=EntwurfLesen(profil)??(ersetzen?null:profile?[profil]?.gestalt)??gestaltNeu[profil]??new Eigenfigur{version=Eigenfigur.Version};
  gestaltProfil=profil;gestaltEntwurf=start.Kopie();gestaltVerlauf=new FigurVerlauf(gestaltEntwurf);Array.Clear(gestaltFest,0,gestaltFest.Length);
  gestaltVergleich=gestaltTippt=false;gestaltInfo=null;gestaltOffen=true;
  int vorlage=profil<3?profil:1;ZumAtelier(Array.FindIndex(rollen.catalogue,c=>c.hero==vorlage));atelierEinstieg=false;
  if(profil>=3){gestaltFalk=new FalkBild(held);gestaltFalk.Profil(profil);}
  GestaltZeigen();Ausschnitt(1,true);
 }
 void GestaltZeigen(){
  var g=gestaltVergleich?null:gestaltEntwurf;
  held.Gestalten(g,cam);held.ort.localScale=Vector3.one*(g?.Mass??1);gestaltFalk?.Gestalten(g);
 }
 void GestaltGeaendert(){gestaltVerlauf.Merke(gestaltEntwurf);gestaltVergleich=false;EntwurfSichern();GestaltZeigen();}
 void GestaltSchritt(int d){gestaltEntwurf=gestaltVerlauf.Schritt(d);gestaltVergleich=false;EntwurfSichern();GestaltZeigen();}
 void GestaltSchliessen(){
  bool demo=bruchDemo;int profil=gestaltProfil;bool neu=ersetzen;gestaltTippt=false;
  gestaltFalk?.Dispose();gestaltFalk=null;ZumTitel();gestaltOffen=false;
  Taufe(false,demo);Profile();Waehle(profil);ersetzen=neu;
 }
 string GestaltFehler(){
  if(string.IsNullOrWhiteSpace(gestaltEntwurf.name))return null;
  return Eigenfigur.NameFehler(gestaltEntwurf.name)??NameBelegt(gestaltEntwurf.name,gestaltProfil);
 }
 bool GestaltUebernehmen(){
  gestaltTippt=false;gestaltInfo=GestaltFehler();if(gestaltInfo!=null)return false;
  var g=gestaltEntwurf.Kopie();g.name=string.IsNullOrWhiteSpace(g.name)?null:Eigenfigur.Ordne(g.name);
  var alt=ersetzen?null:Spielstand.Lade(gestaltProfil,out _,bruchDemo);
  if(alt!=null){
   if(!Spielstand.Umgestalten(gestaltProfil,g,bruchDemo,out gestaltInfo))return false;
   EntwurfVerwerfen(gestaltProfil);
  }else gestaltNeu[gestaltProfil]=g;
  GestaltSchliessen();return true;
 }
 void GestaltTippen(string text){
  if(string.IsNullOrEmpty(text))return;string n=gestaltEntwurf.name??"";
  foreach(char c in text){
   if(c=='\b'){if(n.Length>0)n=n.Substring(0,n.Length-(n.Length>1&&char.IsLowSurrogate(n[n.Length-1])?2:1));}
   else if(c=='\n'||c=='\r'){gestaltTippt=false;break;}
   else if(!char.IsControl(c)&&n.Length<23)n+=c;
  }
  gestaltEntwurf.name=n;gestaltInfo=null;GestaltGeaendert();
 }
 int GestaltWert(int i)=>i==0?gestaltEntwurf.haut:i==1?gestaltEntwurf.haar:i==2?gestaltEntwurf.auge:gestaltEntwurf.frisur;
 string[] GestaltListe(int i)=>i==0?Eigenfigur.HautNamen:i==1?Eigenfigur.HaarNamen:i==2?Eigenfigur.AugenNamen:Eigenfigur.FrisurNamen;
 void GestaltSetze(int i,int v){int n=GestaltListe(i).Length;v=(v%n+n)%n;if(i==0)gestaltEntwurf.haut=v;else if(i==1)gestaltEntwurf.haar=v;else if(i==2)gestaltEntwurf.auge=v;else gestaltEntwurf.frisur=v;GestaltGeaendert();}
 // Reisende haben eigene Köpfe: dort wirken Haarfarbe und Größe.
 bool GestaltFeld(int i)=>gestaltProfil<3||i==1||i==5;
 void GestaltSeite(){
  float x=47,y=44,b=372;
  if(gestaltTippt&&!Test&&Application.isFocused)GestaltTippen(Input.inputString);
  if(!gestaltTippt){
   if(Gedrueckt(KeyCode.Escape)){Plan(GestaltSchliessen);return;}
   bool strg=!Test&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl));
   if(strg&&Gedrueckt(KeyCode.Z)&&gestaltVerlauf.Zurueck)GestaltSchritt(-1);
   if(strg&&Gedrueckt(KeyCode.Y)&&gestaltVerlauf.Vor)GestaltSchritt(1);
  }else if(Gedrueckt(KeyCode.Escape))gestaltTippt=false;
  u.Grund(0,0,452,u.h,0x08070b,.9f);u.Verlauf(452,0,70,u.h,0x08070b,.9f,0);
  u.Stern(x+14,y+6,15);u.Rubrik("Eigene Figur     /     Vorlage "+VorlagenName(gestaltProfil),x+42,y+6);
  u.Rubrik("Name",x,y+62);
  string name=gestaltEntwurf.name;
  if(u.Knopf((string.IsNullOrEmpty(name)?gestaltTippt?"":"Name eingeben":name)+(gestaltTippt?" _":""),x,y+82,b,45,gestaltTippt,true,1,18)){gestaltTippt=!gestaltTippt;gestaltInfo=null;}
  string fehler=gestaltInfo??(string.IsNullOrEmpty(name)?null:Eigenfigur.NameFehler(name));
  u.Wort(fehler??"2 bis 23 Zeichen. Ohne Eingabe bleibt "+VorlagenName(gestaltProfil)+".",x,y+146,14,fehler!=null?Rot:Grau,0,0,0,1,b);
  float z=y+190;
  for(int i=0;i<4;i++){
   if(!GestaltFeld(i))continue;
   u.Rubrik(Eigenfigur.FeldNamen[i],x,z);var liste=GestaltListe(i);int w=GestaltWert(i);
   if(u.Knopf("<",x,z+17,36,36))GestaltSetze(i,w-1);
   u.Wort(liste[w],x+148,z+35,20,Elfen,4,1,0,1,206);
   if(u.Knopf(">",x+260,z+17,36,36))GestaltSetze(i,w+1);
   if(u.Knopf(gestaltFest[i]?"Fest":"Frei",x+306,z+17,66,36,gestaltFest[i],true,1,13))gestaltFest[i]=!gestaltFest[i];
   z+=72;
  }
  for(int i=4;i<6;i++){
   if(!GestaltFeld(i))continue;
   float alt=i==4?gestaltEntwurf.sprossen*100:gestaltEntwurf.groesse*Eigenfigur.MaxGroesse*100;
   float neu=i==4?u.Regler("gestalt4",Eigenfigur.FeldNamen[4],x,z+6,290,alt,0,100," %"):u.Regler("gestalt5",Eigenfigur.FeldNamen[5],x,z+6,290,alt,-Eigenfigur.MaxGroesse*100,Eigenfigur.MaxGroesse*100," %",1);
   if(Abs(neu-alt)>.004f){if(i==4)gestaltEntwurf.sprossen=Clamp01(neu/100);else gestaltEntwurf.groesse=Clamp(neu/(Eigenfigur.MaxGroesse*100),-1,1);gestaltRegler=true;gestaltVergleich=false;GestaltZeigen();}
   if(u.Knopf(gestaltFest[i]?"Fest":"Frei",x+306,z-2,66,34,gestaltFest[i],true,1,13))gestaltFest[i]=!gestaltFest[i];
   z+=54;
  }
  // Ein Zug am Regler ist ein einziger Schritt im Verlauf.
  if(gestaltRegler&&!u.blockiert){gestaltRegler=false;GestaltGeaendert();}
  z+=4;float h=(b-8)/2;
  if(u.Knopf("Zufall",x,z,h,39)){gestaltEntwurf.Zufall(gestaltZufall,gestaltFest);GestaltGeaendert();}
  if(u.Knopf("Auf Vorlage zurücksetzen",x+h+8,z,h,39,false,true,1,14)){gestaltEntwurf=new Eigenfigur{version=Eigenfigur.Version,name=name};GestaltGeaendert();}
  if(u.Knopf("Rückgängig",x,z+46,h,39,false,gestaltVerlauf.Zurueck))GestaltSchritt(-1);
  if(u.Knopf("Wiederholen",x+h+8,z+46,h,39,false,gestaltVerlauf.Vor))GestaltSchritt(1);
  float r=u.w-47,o=u.h-74;
  if(u.Knopf(gestaltVergleich?"Zeige Vorlage":"Mit Vorlage vergleichen",r-230,44,230,39,gestaltVergleich)){gestaltVergleich=!gestaltVergleich;GestaltZeigen();}
  if(u.Knopf("Licht",r-330,44,92,39))LichtArt();
  string[] sicht={"Gesicht","Porträt","Figur"};
  for(int i=0;i<3;i++)if(u.Knopf(sicht[i],r-330+i*112,91,106,36,ansicht==i,true,1,14))Ausschnitt(i);
  if(u.Knopf("Drehen",r-330,135,106,36,kreisen,true,1,14))kreisen=!kreisen;
  if(u.Knopf("Zurück, Entwurf behalten",r-560,o,250,45)){Plan(GestaltSchliessen);return;}
  if(u.Knopf("Übernehmen",r-300,o,300,45,true,fehler==null,4,21))Plan(()=>GestaltUebernehmen());
 }
 bool gestaltRegler;
}
}
