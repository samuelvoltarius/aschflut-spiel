using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Fahrt {
 public int Bergen(){
   if(probe||!Daheim||k.gefahr>0||p.hp<=0)return 0;
   var rest=new List<Lose>(k.beute);
   rest.Sort((a,b)=>a.teil.rank==b.teil.rank?b.teil.id.CompareTo(a.teil.id):b.teil.rank.CompareTo(a.teil.rank));
   int n=0;
   foreach(var q in rest){
     if(s.Tasche>=s.TaschenKapazitaet)break;
     s.besitz.Add(q.teil);k.beute.Remove(q);s.gefunden[q.teil.rank]++;n++;
   }
   if(n>0){Anstoss("item",p.ort,id:rest[0].teil.id);geaendert=true;}
   return n;
 }
}
public partial class Ablauf {
 const float tafelBreite=1346;
 readonly string[] fachNamen=new string[7];
 int sortierart;bool rollenMenue;bool taschenVerwaltung;int lagerSeite,marktSeite;string taschenMeldung;
 readonly List<Fund> tasche=new List<Fund>(72);
 readonly string[] sortierung={"Neueste","Höchster Wert","Seltenheit"};
 float drehFoto,zoomFoto=1;
 bool taschenBlick=>fenster=="sack"||fenster=="schmiede";
 int spielMask;
 Color spielFarbe;
 bool katalogLicht;
 void Inventarlicht(bool an){
    if(an)InventarStille();
    if(an==katalogLicht)return;
    if(!an)InventarStilleEnde();
    katalogLicht=an;
    if(!cam)return;
    cam.cullingMask=an?spielMask&~((1<<27)|(1<<28)):spielMask;
    cam.backgroundColor=an?new Color(.118f,.092f,.115f,1):spielFarbe;
    Shader.SetGlobalFloat("_Katalog",an?1:0);
 }
 void TaschenKamera(){
   var f=fahrt;
   // Dieselbe Vergrößerung und Höhe wie Fenstermass samt Meldungsstreifen für das Inventar, sonst stünde die Figur neben ihrem Feld
   float z=Clamp(Min(u.w/(tafelBreite+24),u.h/816),1,Max(1,textGroesse)),streifen=Meldungshoehe;
   z=Min(z,(u.h-streifen-6)/792);float x=(u.w-tafelBreite*z)*.5f,y=Min((u.h-792*z)/2,u.h-792*z-streifen);
   if(!Test&&u.Bereich(x+10*z,y+98*z,358*z,488*z)){
      if(Input.GetMouseButton(0))drehFoto+=Input.GetAxisRaw("Mouse X")*.099f;
      zoomFoto=Clamp(zoomFoto*Exp(.081f*u.rad),.82f,1.79f);
   }
   // Frame the actual in-game character, with all current pieces and wear.
   float dist=9.85f*u.h/900/zoomFoto/z*(groesse/1.326f);
   Blick(f.g.Szene(f.p.ort,(1.24f+.35f*(zoomFoto-1))*(groesse/1.326f)),.07f,f.p.winkel+.108f+drehFoto,dist);
   float scale=dist*Tan(cam.fieldOfView*PI/360)*2/u.h;
   cam.transform.position+=scale*(cam.transform.right*(u.w*.5f-x-184*z)+cam.transform.up*(y+321*z-u.h*.5f));
 }
 // Einzige Stelle, die das Bild eines Gegenstands wählt. Eigenes Bild einhängen: Resources/Art/Gegenstaende/<Kennung>.png,
 // quadratisch, ohne Codeänderung. Kennungen: Doku/Oberflaeche.md, Abschnitt „Gegenstandsbilder“. Ohne eigenes Bild
 // erscheint der alte Atlas, bei Waren und Zutaten ein Platzhalter.
 static string FundKennung(Fund a)=>a.start>0?Startausruestung.Bild(a.start):a.sig>=0?"relikt_"+a.sig:a.schmuck>0?"jagd_"+(a.schmuck-1):a.fest&&a.gift>=4?"amulett_"+a.gift
    :!string.IsNullOrEmpty(a.arbeitsBeruf)?"berufskleid_"+a.arbeitsBeruf:"satz"+a.set+"_platz"+a.slot+"_rang"+a.rank;
 static string WarenKennung(string ware){
    string k=(ware??"").ToLowerInvariant().Replace("ä","ae").Replace("ö","oe").Replace("ü","ue").Replace("ß","ss");
    return "ware_"+(k=="korn"?"getreide":k=="bauholz"?"holz":k);
 }
 // Alle Kennungen, die im Spiel vorkommen. Die Oberflächenprobe meldet, für welche noch ein eigenes Bild fehlt.
 static System.Collections.Generic.List<string> Gegenstandskennungen(){
    var l=new System.Collections.Generic.List<string>{"splitter","trank_rubin","trank_fokus","trank_kraft","tasche_0","tasche_1","tasche_2"};
    for(int i=0;i<Wissen.Buch.relics.Length;i++)l.Add("relikt_"+i);
    for(int i=0;i<9;i++)l.Add("jagd_"+i);
    for(int i=4;i<10;i++)l.Add("amulett_"+i);
    foreach(var b in Fahrt.BerufskleidBerufe)l.Add("berufskleid_"+b);
    for(int i=0;i<Startausruestung.Klassen;i++)for(int h=0;h<Herkunft.Anzahl;h++)foreach(var z in Startausruestung.Liste(i,h))if(!l.Contains(z.bild))l.Add(z.bild);
    foreach(var k in WaffenBilder)for(int i=1;i<=3;i++)l.Add("waffe_"+k+"_"+i);
    for(int i=0;i<100;i++)l.Add("satz"+i/25+"_platz"+i/5%5+"_rang"+i%5);
    foreach(var liste in new[]{Fahrt.Jagdstoffe,new[]{Fahrt.Schmiedestaub,Fahrt.Flutstahl,Fahrt.Glockenkern},Ortswirtschaft.Waren,NetzWaren,NetzLagerWaren})foreach(var w in liste){var k=WarenKennung(w);if(!l.Contains(k))l.Add(k);}
    return l;
 }
 bool EigenesBild(string kennung,float x,float y,float size,float alpha=1){
    var tex=u.Bild("Gegenstaende/"+kennung);if(!tex)return false;
    u.Ausschnitt(tex,x,y,size,size,new Rect(0,0,1,1),alpha);return true;
 }
 // Waren, Zutaten, Tränke, Taschen und Splitter
 void Gegenstandsbild(string kennung,float x,float y,float size,float alpha=1){
    if(EigenesBild(kennung,x,y,size,alpha)||Schmiedezeichen(kennung,x,y,size,alpha))return;
    if(kennung=="trank_rubin")u.Atlas("loot",11,4,4,x,y,size,size,.021f,alpha);
    else if(kennung=="splitter")u.Atlas("loot",15,4,4,x,y,size,size,.012f,alpha);
    else{
      bool trank=kennung.StartsWith("trank_")||kennung=="ware_trank";
      u.Grund(x,y,size,size,0x0e0b10,.8f*alpha);u.Rahmen(x,y,size,size,Linie,.6f*alpha);
      u.Symbol(trank?"trank":"sack",x+size/2,y+size/2,size*.3f,kennung=="trank_kraft"?0xff9b70:kennung=="trank_fokus"?Wasser:Stil.Bronze,alpha);
    }
 }
 void Warenbild(string ware,float x,float y,float size,float alpha=1)=>Gegenstandsbild(WarenKennung(ware),x,y,size,alpha);
 void Fundbild(Fund a,float x,float y,float size){
    if(EigenesBild(FundKennung(a),x,y,size))return;
    var eigen=Dinge.Bild(Dinge.Kennung(a));if(eigen){u.Ausschnitt(eigen,x,y,size,size,new Rect(0,0,1,1));return;}
    if(a.sig<0&&EigenesBild("satz"+a.set+"_platz"+a.slot,x,y,size))return;
    if(a.sig>=3)u.Atlas("bounty",a.sig-3,3,3,x,y,size,size,.034f);
    else if(a.slot<4)u.Atlas("sets",a.set*4+a.slot,4,4,x,y,size,size,.028f);
    else u.Atlas("loot",a.slot==4?a.set:a.sig+8,4,4,x,y,size,size,.042f);
 }
 void Stueck(Fund a,float x,float y,float b,bool angelegt=false,int slot=-1){
    var f=fahrt;bool hover=u.Bereich(x,y,b,b);
    bool aktiv=a!=null&&ausgewaehlt==a.id;
    int c=a!=null?f.w.Farbe(a.rank):Linie;
    u.NeunTeil("KnopfFlaeche",x,y,b,b,5,.25f,0x0e0b10,.95f,.95f,0x070609);
    if(a!=null){
      Fundbild(a,x+3,y+3,b-6);
      u.Verlauf(x+3,y+b*.45f,b-6,b*.55f-3,c,0,hover||aktiv?.42f:.2f,true);
      if(hover||aktiv)u.Schein(x+b/2,y+b/2,b*1.6f,b*1.6f,Gold,.18f);
      if(a.up>0)Beschriftung("+"+a.up,x+6,y+11,14,Gold,1,0);
      if(Haltbarkeit.Betrifft(a))ZustandMarke(a,x,y,b);
      if(a.fest){u.Raute(x+b-10,y+10,6,Dunkel,1,true);u.Raute(x+b-10,y+10,4,Gold,1,true);}
      if(!angelegt&&a.Guete>(f.s.Getragen(a.slot)?.Guete??0)){
         float l=x+b-10,k=y+b-14;
         u.Grund(l-8,k-4,16,15,0x0b100f,.89f);
         u.Strich(l-5,k+6,l,k+1,0x8befb2,1,2);
         u.Strich(l,k+1,l+5,k+6,0x8befb2,1,2);
      }
    }else if(slot>=0){
      u.Raute(x+b/2,y+b/2-8,7,Linie);
      u.Wort(f.w.slotNames[slot],x+b/2,y+b/2+12,12.5f,Text,1,1,0,1,b-4);
    }
    u.NeunTeil("KnopfRahmen",x-1,y-1,b+2,b+2,6,.25f,hover||aktiv?Elfen:c,a!=null?1:.4f);
    if(aktiv)u.NeunTeil("KnopfRahmen",x-4,y-4,b+8,b+8,7,.25f,Gold,1);
    if(a==null)return;
    if(u.Taste(x,y,b,b)){
      verarbeiten=-1;
      if(a.id==zuletztGedrueckt&&uiZeit-doppel<.396f&&!angelegt){
         f.Trage(a);zuletztGedrueckt=-1;
      }else zuletztGedrueckt=a.id;
      doppel=uiZeit;ausgewaehlt=a.id;ton.Effekt("tap",.32f);
    }
    if(hover&&u.rechts&&!angelegt){ausgewaehlt=a.id;f.Trage(a);verarbeiten=-1;}
 }
 void Eigenschaften(float x,float y,Fund a){
    var f=fahrt;var s=f.s;
    var aktuell=f.fx;var neu=a==null?aktuell:new Wirkung(s,f.k,a);
    void Eintrag(string wort,float wert,float dann,int i,bool pro=false){
       float yy=y+i*29;string F(float n)=>pro?(100*n).ToString("0.#")+" %":n.ToString("0.#");
       u.Wort(wort,x,yy,14,Text,0,0,0,1,212-u.Breite(F(wert),15,1));
       u.Wort(F(wert),x+226,yy,15,Elfen,1,2);
       if(Abs(dann-wert)>.0001f)u.Wort((dann>wert?"+":"−")+F(Abs(dann-wert)),x+314,yy,14,dann>wert?0x83dfba:Rot,1,2);
    }
    Eintrag("Leben",aktuell.hp,neu.hp,0);
    Eintrag("Zaubermacht",aktuell.kraft,neu.kraft,1);
    Eintrag("Fokus",aktuell.fokus,neu.fokus,2);
    Eintrag("Schadensminderung",aktuell.schutz,neu.schutz,3,true);
    Eintrag("Kritischer Treffer",aktuell.treffer,neu.treffer,4,true);
    Eintrag("Kritischer Schaden",aktuell.kritisch,neu.kritisch,5,true);
    Eintrag("Tempo",aktuell.tempo,neu.tempo,6);
 }
 void Beschreibung(Fund a,float x,float y,float b){
    var f=fahrt;var s=f.s;
    if(a==null){u.Wort("Wähle ein Fundstück",x,y+11,21,Text,4);return;}
    var alt=s.Getragen(a.slot);
    bool an=a==alt;
    var farbe=f.w.Farbe(a.rank);
    Fundbild(a,x,y,69);u.Rahmen(x,y,69,69,farbe);
    u.Rubrik(f.w.rarity[a.rank],x+88,y+11,farbe);
    u.Wort(f.w.slotNames[a.slot]+"   ·   Gegenstandsstufe "+a.Gegenstandsstufe,x+88,y+38,16,Elfen,1,0,0,1,b-88);
    for(int j=0;j<3;j++)u.Raute(x+94+j*21,y+62,5,j<a.up?Gold:Linie,.99f,j<a.up);
    u.Wort("Stufe "+a.Teilestufe+(a.gehoben>0?"   ·   "+a.gehoben+" gehoben":""),x+162,y+62,13,Grau,0,0,0,1,b-162);
    u.Wort(a.name,x,y+105,24,farbe,4,0,0,1,b);
    u.Wort("Wert   "+a.Guete,x,y+139,15,Elfen,1);
    if(alt!=null&&!an){
       int d=a.Guete-alt.Guete;
       u.Wort((d>0?"+":"")+d+"   zum angelegten Stück",x+b,y+139,13,d>0?Wasser:d==0?Grau:Rot,1,2);
    }
    u.Grund(x,y+163,b,1,Linie,.56f);
    for(int j=0;j<a.arten.Length;j++){
       u.Raute(x+5,y+189+j*26,3,farbe,.97f,true);
       u.Wort(a.Zeile(j),x+19,y+189+j*26,16,Elfen);
    }
    float yy=y+196+26*a.arten.Length;
    if(Haltbarkeit.Betrifft(a))yy=ZustandZeile(a,x,yy+8,b)-4;
    if(!string.IsNullOrEmpty(a.Hinweis))yy=u.Absatz(a.Hinweis,x,yy+12,b,15,Gold,0,1.24f)+9;
    if(a.rank>0&&a.slot<5){
       int n=f.fx.gruppen[a.set];
       var set=f.w.sets[a.set];
       u.Wort(set.name+"   ·   "+n+" / 5",x,yy+13,18,0x94daca,1);
       for(int j=0;j<2;j++){
          int z=(j+1)*2;
          u.Wort(z+"    "+set.bonus[j],x,yy+42+25*j,14,n>=z?0x9beacf:Grau,0,0,0,1,b);
       }
    }
    float t=y+464;
    // Direkter Vergleich mit dem angelegten Stück, solange Platz ist
    if(alt!=null&&!an&&verarbeiten!=a.id&&yy+(a.rank>0&&a.slot<5?84:16)+44+alt.arten.Length*22<t-26){
       float vy=t-34-alt.arten.Length*22-24;
       u.Mulde(x-8,vy-16,b+16,alt.arten.Length*22+42,.55f);
       u.Wort("Angelegt",x+4,vy+2,13,Gold,1);u.Wort("Wert "+alt.Guete,x+b-4,vy+2,13,Grau,1,2);
       for(int j=0;j<alt.arten.Length;j++)u.Wort(alt.Zeile(j),x+4,vy+25+j*22,14,Text,0,0,0,1,b-8);
    }
    if(a==alt)u.Wort("Angelegt",x,t,15,Wasser,1);
    else if(alt!=null)u.Wort("Ersetzt  ·  "+alt.name,x,t,14,Grau,0,0,0,1,b);
    else u.Wort("Freier Platz",x,t,14,Grau);
    if(verarbeiten==a.id){
       u.Tafel(x-7,t+21,b+14,139);
       bool wertvoll=a.rank>=3||a.up>0||a.gehoben>0;
       u.Wort((a.up>0||a.gehoben>0?"Verbessertes Stück! ":wertvoll?"Seltenes Stück! ":"")+"Endgültig zerlegen?",x+8,t+46,15,wertvoll?Rot:Elfen,1,0,0,1,b-18);
       u.Wort("Ergibt "+f.SplitterAus(a)+" Splitter"+(f.StaubAus(a)>0?" und "+f.StaubAus(a)+" Schmiedestaub":""),x+8,t+72,15,Elfen,0,0,0,1,b-18);
       if(u.Knopf("Zerlegen",x+8,t+99,b*.5f-14,41,true)){
          if(f.Zerlege(a)){ausgewaehlt=-1;verarbeiten=-1;}
       }
       if(u.Knopf("Behalten",x+b*.5f+6,t+99,b*.5f-14,41))verarbeiten=-1;
       return;
    }
    bool tragbar=f.FundAnforderung(a,"held",s.level,out string anforderung);
    if(!tragbar)u.Wort(anforderung,x,t-21,14,Rot,1);
    if(u.Knopf(an?"Ablegen":tragbar?"Anlegen":"Voraussetzung fehlt",x,t+22,b*.61f-5,42,false,an?s.Tasche<s.TaschenKapazitaet:tragbar)){
       if(an)f.Ablegen(a.slot);else f.Trage(a);
    }
    if(u.Knopf(a.fest?"Freigeben":"Schützen",x+b*.61f+5,t+22,b*.39f-5,42,a.fest,true,1,13)){a.fest=!a.fest;f.geaendert=true;}
    bool schmiede=f.Daheim&&!f.probe&&f.k.gefahr<=0;
    string text=!schmiede?"Verstärkung in der Zuflucht":a.up>=3?"Höchste Verstärkung":"Verstärken    ·    "+a.Preis+" Splitter";
    if(u.Knopf("Nachschmieden",x+b*.61f+5,t+74,b*.39f-5,41,false,!f.probe,1,13)){hebePlatz=a.id;HebenOffen=true;hebeMeldung=null;}
    if(u.Knopf(text,x,t+74,b*.61f-5,41,false,schmiede&&a.Preis<=s.splitter&&a.up<3,1,13))f.Schmiede(a);
    bool zerlegen=!a.fest&&!an&&a.rank<5;
    if(u.Knopf(a.rank>=5?"Unikat":a.fest?"Geschützt":"Zerlegen    +"+f.SplitterAus(a)+" Splitter",x,t+125,b,39,false,zerlegen))verarbeiten=a.id;
 }
  partial void Inventarseite(){
     if(fenster=="sack"||fenster=="schmiede"&&!fahrt.g.Bruch){JagdbankOffen=false;JagdMeldung=null;}
     // Unterseiten verdecken die freigestellte Figur
    if(JagdbankOffen||klassenAnsicht||ausbildungAnsicht||rollenMenue||talentAnsicht||taschenVerwaltung||HebenOffen)u.Grund(0,0,u.w,u.h,0x0b0a0f,.95f);
    if(fenster=="schmiede"&&fahrt.g.Bruch&&JagdbankOffen){Jagdseite();return;}
     if(klassenAnsicht){Klassenseite();return;}
     if(ausbildungAnsicht){Ausbildungsseite();return;}
     if(rollenMenue){RollenVerwaltung();return;}
     if(talentAnsicht){Talentseite();return;}
     if(taschenVerwaltung){TaschenVerwaltung();return;}
     if(HebenOffen){Hebeseite();return;}
     var f=fahrt;var s=f.s;var w=f.w;var heldin=w.cast[s.hero];
    Fenstermass(tafelBreite,792);
    float x=(u.w-tafelBreite)*.5f,y=(u.h-792)/2;
    u.Tafel(x,y,368,792,.18f);
    u.Verlauf(x,y,368,116,0x0b080c,.94f,.03f,true);
    u.Verlauf(x,y+429,368,128,0x0b080c,.01f,.98f,true);
    u.Grund(x,y+557,368,235,0x0b080c,.98f);
    u.Rubrik("Stufe "+s.level+"   ·   "+(f.IstFalk?"Reisender":heldin.title),x+25,y+33);
    u.Wort(f.FigurenName,x+24,y+71,33,Elfen,3);
    Beschriftung("Ziehen zum Drehen   ·   Mausrad zum Zoomen",x+184,y+542,13,Text,1,1,1,320);
    u.Tafel(x+380,y,556,792);u.Tafel(x+948,y,398,792);
    float mitte=x+406;
    u.Rubrik(fenster=="schmiede"?"Schmiede":"Ausrüstung",mitte,y+35);
    u.Wort(fenster=="schmiede"?f.g.shrines[0].name:"Inventar",mitte-1,y+75,31,Elfen,3,0,0,1,339);
    Gegenstandsbild("splitter",mitte+359,y+24,31);
    u.Wort(s.splitter+" Splitter",mitte+397,y+39,15,Gold,1,0,0,1,107);
    u.Wort(s.Tasche+" / "+s.TaschenKapazitaet+" Plätze   ·   Ausrüstung "+s.Ausruestungsstufe,mitte,y+119,15,Text,0,0,0,1,275);
    if(u.Knopf("Verlorene Beute   ·   "+f.k.beute.Count,mitte+282,y+100,223,38,false,!f.probe&&f.Daheim&&f.k.gefahr<=0&&f.k.beute.Count>0&&s.Tasche<s.TaschenKapazitaet,1,14)){
       int n=f.Bergen();if(n>0){ausgewaehlt=s.besitz[s.besitz.Count-n].id;fach=-1;ablage=0;verarbeiten=-1;}
    }
    for(int i=0;i<7;i++)fachNamen[i]=i==0?"Alle":w.slotNames[i-1];
    int neuFach=u.Reiter(fachNamen,fach+1,mitte,y+156,505,40,14)-1;
    if(neuFach!=fach){fach=neuFach;verarbeiten=-1;ablage=0;}
    tasche.Clear();
    foreach(var q in s.besitz)if(s.aktiv[q.slot]!=q.id&&(fach<0||fach==q.slot))tasche.Add(q);
    if(sortierart==0)tasche.Sort((a,b)=>b.id.CompareTo(a.id));
    if(sortierart==1)tasche.Sort((a,b)=>a.Guete==b.Guete?b.id.CompareTo(a.id):b.Guete.CompareTo(a.Guete));
    if(sortierart==2)tasche.Sort((a,b)=>a.rank==b.rank?b.Guete.CompareTo(a.Guete):b.rank.CompareTo(a.rank));
    if(f.s.Finde(ausgewaehlt)==null)ausgewaehlt=tasche.Count>0?tasche[0].id:s.aktiv[0];
    int letzte=Max(0,(tasche.Count+7)/8-6);
    if(u.Bereich(mitte,y+209,510,385))ablage-=RoundToInt(u.rad);
    ablage=Clamp(ablage,0,letzte);
    for(int i=0;i<48;i++){
      int j=8*ablage+i;
      Stueck(j<tasche.Count?tasche[j]:null,mitte+(i%8)*64,y+214+i/8*64,56);
    }
    if(tasche.Count==0){
      Saum(mitte+21,y+372,461,51,.88f);
      u.Wort(fach<0?"Noch keine Beute in der Tasche":"Kein Fund in diesem Fach",mitte+251,y+397,19,Grau,4,1);
    }
    for(int i=0;i<6;i++)Stueck(s.Getragen(i),x+15+(i/3)*280,y+157+i%3*118,58,true,i);
    WaffenKachel(x+15,y+476,190);
    if(u.Knopf(sortierung[sortierart],mitte,y+613,177,37,false,true,1,14)){sortierart=(sortierart+1)%3;ablage=0;}
    int tfrei=f.TalenteFrei;
    if(u.Knopf(tfrei>0?"Talente   ·   "+tfrei+" frei":"Talentbaum",mitte+187,y+613,160,37,tfrei>0,true,1,14))TalenteOeffnen();
    if(u.Knopf("<",mitte+356,y+613,37,37,false,ablage>0))ablage--;
    u.Wort((ablage+1)+" / "+(letzte+1),mitte+431,y+632,14,Text,1,1);
    if(u.Knopf(">",mitte+466,y+613,37,37,false,ablage<letzte))ablage++;
    if(u.Knopf("Taschen, Lager und Tränke",mitte,y+656,264,34,false,!f.probe,1,14)){taschenVerwaltung=true;taschenMeldung=null;}
    if(u.Knopf("Zustand und Flicken",mitte+274,y+656,230,34,FlickDran,!f.probe,1,14)){FlickFenster();return;}
    u.Wort("Doppelklick oder Rechtsklick legt an.",mitte,y+708,13,Grau,0,0,0,1,250);
    u.Wort("Grüner Pfeil: besser als angelegt",mitte+505,y+708,13,0x95d2b0,0,2,0,1,245);
     bool bank=fenster=="schmiede"&&f.g.Bruch;
     if(u.Knopf(TN(Bel.Runen)+"    Runen",mitte,y+728,bank?140:238,41,false,!f.probe))Fenster("runen");
     if(bank&&u.Knopf("Jagdbank",mitte+150,y+728,140,41,false,!f.probe))JagdbankOffen=true;
     if(u.Knopf("Weiter",mitte+(bank?300:253),y+728,bank?220:251,41,true))Fortfahren();
    var a1=s.Finde(ausgewaehlt);
    Eigenschaften(x+26,y+588,a1);
    u.Rubrik("Fundstück",x+978,y+39);
    if(u.Knopf("×",x+1283,y+22,39,39,false,true,0,25))Fortfahren();
    u.Trenner(x+978,y+80,338);
    Beschreibung(a1,x+978,y+113,338);
 }
 partial void Runenseite(){
   var f=fahrt;var s=f.s;var c=f.w.cast[s.hero];
   float x=Platte("Stufe "+s.level+"   ·   "+f.FigurenName,"Runen der Gezeiten",965,657,out float y);
   x+=33;
   u.Wort(s.Punkte+(s.Punkte==1?" freier Punkt":" freie Punkte"),x+799,y+69,18,Gold,1,2);
   u.Wort("Pro Stufe erhältst du einen Punkt. Du kannst die Punkte jederzeit neu verteilen.",x,y+132,15,Text);
   for(int i=0;i<6;i++){
      float tx=x+i%2*456,ty=y+161+(i/2)*113;
      var r=f.w.runes[i];
      u.Mulde(tx,ty,439,101);
      u.Atlas("spells",i,3,3,tx+14,ty+16,69,69);
      u.Rahmen(tx+14,ty+16,69,69,s.runen[i]>0?Gold:Linie);
      u.Wort(r.name,tx+102,ty+26,20,Elfen,4);
      u.Absatz(r.effect+" je Rang",tx+102,ty+54,321,14,Grau,0,1.28f);
      if(u.Knopf("−",tx+294,ty+10,33,32,false,s.runen[i]>0,1,18))f.Rune(i,-1);
      for(int j=0;j<3;j++)u.Raute(tx+343+17*j,ty+26,6,s.runen[i]>j?Gold:Linie,1,s.runen[i]>j);
      if(u.Knopf("+",tx+394,ty+10,33,32,false,s.runen[i]<3&&s.Punkte>0,1,17))f.Rune(i,1);
   }
   u.Wort(f.IstFalk?"Eigener Weg":c.trait,x,y+525,21,Gold,4);
   u.Absatz(f.IstFalk?Reisegesicht.Chronik(Reisegesicht.Profil(s.figurenId)):c.desc,x,y+554,565,15,Text,0,1.31f);
   if(u.Knopf(TN(Bel.Inventar)+"    Inventar",x+583,y+574,148,44))Fenster("sack");
   if(u.Knopf("Weiter",x+746,y+574,148,44,true))Fortfahren();
 }
}
}
