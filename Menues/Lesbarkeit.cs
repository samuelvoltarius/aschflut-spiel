using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 // Z77.2: Textgroesse, Kontrast/Deckkraft und reduzierte Kamerabewegung.
 // Die Werte gelten fuer alle u.Wort-/u.Absatz-Texte (auch Karte und Atelier)
 // und werden nur lokal in den PlayerPrefs gespeichert.
 const float TextMassstabMin=1f,TextMassstabMax=2f;
 float textGroesse=1f,panelDeckkraft;
 int kontrastStufe,farbhilfe;
 static readonly string[] farbStufen={"Standard","Rot-Grün","Blau-Gelb"};
 bool bewegungAus,lesbarkeitSeite;
 static readonly string[] kontrastStufen={"Standard","Erhöht","Hoch"};
 void LesbarkeitLaden(){
  if(Test)return;
  textGroesse=Begrenze(PlayerPrefs.GetFloat("LesbarkeitText",1f),TextMassstabMin,TextMassstabMax,1f);
  kontrastStufe=Clamp(PlayerPrefs.GetInt("LesbarkeitKontrast",0),0,2);
  farbhilfe=Clamp(PlayerPrefs.GetInt("LesbarkeitFarben",0),0,2);
  panelDeckkraft=Begrenze(PlayerPrefs.GetFloat("LesbarkeitDeckkraft",0f),0f,1f,0f);
  bewegungAus=PlayerPrefs.GetInt("LesbarkeitBewegung",0)==1;
 }
 void LesbarkeitSichern(){
  if(Test)return;
  PlayerPrefs.SetFloat("LesbarkeitText",textGroesse);
  PlayerPrefs.SetInt("LesbarkeitKontrast",kontrastStufe);
  PlayerPrefs.SetInt("LesbarkeitFarben",farbhilfe);
  PlayerPrefs.SetFloat("LesbarkeitDeckkraft",panelDeckkraft);
  PlayerPrefs.SetInt("LesbarkeitBewegung",bewegungAus?1:0);
 }
 void LesbarkeitAnwenden(){
  textGroesse=Begrenze(textGroesse,TextMassstabMin,TextMassstabMax,1f);
  kontrastStufe=Clamp(kontrastStufe,0,2);
  panelDeckkraft=Clamp01(panelDeckkraft);
  if(bewegungAus)ruckKraft=0;
  Druck.farbhilfe=farbhilfe=Clamp(farbhilfe,0,2);
  if(u!=null){u.SetzeLesbarkeit(textGroesse,kontrastStufe,panelDeckkraft);u.Lesbarruhe=bewegungAus;}
 }
 void LesbarkeitZuruecksetzen(){
  textGroesse=1f;kontrastStufe=farbhilfe=0;panelDeckkraft=0f;bewegungAus=false;
  LesbarkeitAnwenden();LesbarkeitSichern();
 }
 void LesbarkeitOeffnen(){lesbarkeitSeite=true;}
 void LesbarkeitZurueck(){lesbarkeitSeite=false;Einstellen();}
 void LesbarkeitPlatte(bool zu){
  // Feste nutzbare Breite während des Ziehens. Eine Größenänderung
  // darf den Regler unter der Maus nicht verschieben.
  const float breite=1120,hoehe=780;
  float x=Platte("Einstellungen","Lesbarkeit und Bewegung",breite,hoehe,out var y,zu);
  if(lesbarkeitSeite)LesbarkeitSeite(x+44,y+147,breite-88,y+hoehe-82);
 }
 void LesbarkeitSeite(float x,float y,float b,float unten){
  int altFarbe=farbhilfe;float altText=textGroesse,altDeckung=panelDeckkraft;int altKontrast=kontrastStufe;bool altBewegung=bewegungAus;
  float s=u.textSkala;
  float yy=u.Absatz("Text, Kontrast und Bewegung wirken sofort und werden lokal gespeichert.",x,y,b,14,Text,0,1.36f)+17;
  float neu=u.Regler("lesbarkeitText","Textgröße",x,yy,b,textGroesse*100f,100f,200f," %");
  textGroesse=Begrenze(Round(neu/5f)*5f*.01f,TextMassstabMin,TextMassstabMax,1f);
  yy+=53+10*(s-1);
  u.Raute(x+6,yy,4,Gold,1,true);
  yy=u.Absatz(textGroesse>1.501f?"Vorschau: Ziel und Boden bleiben lesbar. Volle Fenster wie Karte und Inventar wachsen bis 150 %.":"Vorschau: Ziel und Boden bleiben lesbar.",x+22,yy,b-22,16,Elfen,0,1.36f)+3;
  u.Verlauf(x,yy,b,1,Linie,.56f,0);yy+=18;
  const float h=49;
  u.Wort("Kontrast",x,yy+h*.5f,14,Text);
  float kb=Min(206,(b-u.Breite("Kontrast",14)-48)/3),kg=12,kx=x+b-3*kb-2*kg;
  for(int i=0;i<3;i++)if(u.Knopf(kontrastStufen[i],kx+i*(kb+kg),yy,kb,h,kontrastStufe==i,true,1,14))kontrastStufe=i;
  yy+=h+14;
  u.Wort("Farben",x,yy+h*.5f,14,Text);
  for(int i=0;i<3;i++)if(u.Knopf(farbStufen[i],kx+i*(kb+kg),yy,kb,h,farbhilfe==i,true,1,14))farbhilfe=i;
  yy+=h+30;
  panelDeckkraft=Clamp01(Round(u.Regler("lesbarkeitDeckung","Hintergrunddeckkraft",x,yy,b,panelDeckkraft*100f,0f,100f," %"))*.01f);
  yy+=52;
  bewegungAus=u.Schalter("Bewegung reduzieren",x,yy,b,bewegungAus,h);
  yy+=h+28;
  u.Absatz("Kamerawackeln und Übergänge werden ruhiger. Ziel und Boden bleiben erreichbar.",x,yy,b,14,Grau,0,1.36f);
  u.Verlauf(x,unten-17,b,1,Linie,.6f,0);
  float links=(b-16)*.5f;
  if(u.Knopf("Zurücksetzen",x,unten,links,50))LesbarkeitZuruecksetzen();
  if(u.Knopf("Zurück",x+links+16,unten,links,50,true))LesbarkeitZurueck();
  if(altText!=textGroesse||altKontrast!=kontrastStufe||altDeckung!=panelDeckkraft||altBewegung!=bewegungAus||altFarbe!=farbhilfe){
   LesbarkeitAnwenden();LesbarkeitSichern();
  }
 }
 // Dieselben breiten Bedienelemente in Titel und Reise. Die normalen
 // 100-Prozent-Seiten behalten ihre Eingabepositionen.
 void GrosseOptionen(bool titel){ohneLupe=true;GrosseOptionenBild(titel);ohneLupe=false;}
 void GrosseOptionenBild(bool titel){
  if(titel&&Gedrueckt(KeyCode.Escape)){
   if(kameraSeite)KameraZurueck();
   else if(bildSeite)BildZurueck();
   else{titelUntermenu=0;Einstellen();}
   return;
  }
  const float breite=1120,b=breite-88;
  if(kameraSeite){
   float p=Platte("Einstellungen","Kamera und Sicht",breite,545,out var z,!titel);
   if(kameraSeite)Kamera(p+44,z+166,b,78);
   return;
  }
  if(bildSeite){
   float p=Platte("Einstellungen","Bild und Spielhilfen",breite,580,out var z,!titel&&entscheidung<=0);
   if(bildSeite)Darstellung(p+44,z+156,b);
   return;
  }
  float x=Platte("Einstellungen","Klang und Darstellung",breite,734,out var y,!titel)+44;
  if(!titel&&fenster!="optionen")return;
  y+=159;
  ton.musik=u.Regler("musik","Musik",x,y,b,ton.musik*100,0,100," %")*.01f;
  ton.geraeusch=u.Regler("fx","Effekte",x,y+72,b,ton.geraeusch*100,0,100," %")*.01f;
  const float spalte=(b-16)*.5f;
  ton.stimme=u.Regler("stimme","Stimmen",x,y+144,spalte,ton.stimme*100,0,100," %")*.01f;ton.dorf=u.Regler("dorf","Dorfstimmen",x+spalte+16,y+144,spalte,ton.dorf*100,0,100," %")*.01f;
  if(u.Knopf(StrahlenText,x,y+206,spalte,51,strahlen,StrahlenWaehlbar))RTX();
  if(u.Knopf(Screen.fullScreen?"Zum Fenster":"Vollbild",x+spalte+16,y+206,spalte,51))Vollbild();
  if(u.Knopf(ton.stumm?"Ton einschalten":"Ton stummschalten",x,y+268,b,51))ton.stumm=!ton.stumm;
  if(u.Knopf("Bild und Spielhilfen",x,y+330,spalte,51))Bildliste();
  if(u.Knopf("Kamera und Sicht",x+spalte+16,y+330,spalte,51))KameraOeffnen();
  if(u.Knopf("Tastenbelegung",x,y+392,b,51))TastenOeffnen();
  if(u.Knopf("Zurück",x,y+466,b,56,true)){
   if(titel){titelUntermenu=0;Einstellen();}else Zuruecktaste();
  }
 }
}
}
