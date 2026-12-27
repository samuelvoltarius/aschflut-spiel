using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Inventar-Unterfenster "Talentbaum": zeigt den Baum der Heldin aus Talentpfade, vergibt und erstattet Punkte über Fahrt.Talent.
// Geöffnet über den Knopf im Inventar (oder den Hinweis am Spielfeldrand), geschlossen wie das Inventar; keine eigene Taste.
public partial class Ablauf {
 bool talentAnsicht,talentRueck;
 int talentWahl,talentLetzt=-1,talentSicht=-1; // talentSicht: Baumnummer (Klasse + 100 * Weg) einer anderen Klasse oder eines anderen Weges, nur ansehen; -1 = eigener
 void TalenteOeffnen(int klasse=-1){talentAnsicht=true;talentMeldung=null;talentRueck=false;talentSicht=klasse<0||klasse==fahrt.s.TalentKlasse?-1:TalentBaumVon(klasse);talentWahl=0;}
 // Baum einer Klasse: der ihres gewählten Weges, sonst der des ersten. Klassen mit einem gemeinsamen Baum haben nur die Klassennummer.
 int TalentBaumVon(int klasse){
   if(Klassentafel.Alle[klasse].Baeume==null)return klasse;int weg=fahrt.Lehre(klasse).weise;
   return klasse+Talentpfade.Wegschritt*(weg>0?weg:Klassentafel.AnStelle(klasse,0));
 }
 int TalentBaumSicht(Fahrt f)=>talentSicht>=0&&Talentpfade.Vorhanden(talentSicht)&&Klassensicht.Offen(Klassentafel.Alle[Talentpfade.Klasse(talentSicht)],f.s.ausruestungsRolle)?talentSicht:f.s.TalentBaum;
 bool TalentFremd(Fahrt f)=>TalentBaumSicht(f)!=f.s.TalentBaum;
 int[] TalentRaenge(Fahrt f){
   if(!TalentFremd(f))return f.Talente;int nr=TalentBaumSicht(f);f.s.TalentKontenAnlegen();
   var konto=f.s.talentKonten.Find(k=>k!=null&&k.klasse==Klassentafel.Alle[Talentpfade.Klasse(nr)].Kennung);return Talentpfade.Normalisiere(nr,f.s.level,konto?.raenge);
 }
 string TalentKunst(Fahrt f,int z)=>TalentFremd(f)?Klassentafel.Alle[Talentpfade.Klasse(TalentBaumSicht(f))].Kunstnamen[z-2]:f.KlassenBasisTitel(z);
 float talentZeit;
 string talentMeldung;
 const float talentFeldB=770;float knotenB=180,knotenAbstand=188,zeilenAbstand=132;
 float knotenH=>72+16*Max(0,u.textSkala-1);
 static readonly float[] talentSpalte=new float[Talentpfade.Knotenzahl];
 static readonly int[] talentZeile=new int[Talentpfade.Knotenzahl];

 // Zeile = Tiefe im Baum; Spalte = Reihenfolge der Blätter, Elternknoten stehen mittig über ihren Kindern.
 void TalentLage(Talentpfade.Knoten[] b){
   var kinder=new int[b.Length];
   for(int i=0;i<b.Length;i++)if(b[i].Eltern>=0)kinder[b[i].Eltern]++;
   int blatt=0;
   for(int i=0;i<b.Length;i++){
     talentZeile[i]=b[i].Eltern<0?0:talentZeile[b[i].Eltern]+1;
     if(kinder[i]==0)talentSpalte[i]=blatt++;
   }
   for(int i=b.Length-1;i>=0;i--)if(kinder[i]>0){
     float summe=0;
     for(int j=i+1;j<b.Length;j++)if(b[j].Eltern==i)summe+=talentSpalte[j];
     talentSpalte[i]=summe/kinder[i];
   }
   // Breitere oder tiefere Bäume neuer Klassen rücken zusammen, statt aus dem Feld zu laufen.
   int tief=0;foreach(int z in talentZeile)tief=Max(tief,z);
   knotenAbstand=Min(188,(talentFeldB-20)/Max(1,blatt));knotenB=knotenAbstand-8;zeilenAbstand=Min(132,(488-knotenH)/Max(1,tief));
 }
 static string TalentProz(float v)=>(v<-.00005f?"−":"+")+Abs(v*100).ToString("0.#")+" %";

 // Null = Rang kann vergeben werden, sonst der Grund in einem Satz.
 string TalentGrundVergeben(Fahrt f,int i){
   var b=Talentpfade.Baum(TalentBaumSicht(f));var r=TalentRaenge(f);int stufe=f.s.level;
   if(TalentFremd(f))return Talentpfade.Klasse(TalentBaumSicht(f))==f.s.TalentKlasse?"Das ist der Baum eines anderen Weges. Es zählt der Baum deines Weges.":"Punkte vergibst du nur im Baum deiner Klasse.";
   if(i<0||i>=b.Length)return "Kein Knoten gewählt.";
   if(r[i]>=b[i].MaxRang)return b[i].Name+" ist voll ausgebaut.";
   if(stufe<b[i].MinStufe)return b[i].Name+" erfordert Stufe "+b[i].MinStufe+" (du: Stufe "+stufe+").";
   if(b[i].Eltern>=0&&r[b[i].Eltern]<b[i].ElternRang)return "Zuerst "+b[b[i].Eltern].Name+" auf Rang "+b[i].ElternRang+" bringen.";
   if(f.TalenteFrei<=0){
     int naechste=stufe<Talentpfade.ErstePunktStufe?Talentpfade.ErstePunktStufe:stufe%2==1?stufe+2:stufe+1;
     return "Kein freier Talentpunkt."+(naechste<=Talentpfade.MaxStufe?" Der nächste kommt mit Stufe "+naechste+".":" Du hast alle Punkte der Stufe 20 vergeben.");
   }
   return null;
 }
 string TalentGrundZurueck(Fahrt f,int i){
   var b=Talentpfade.Baum(TalentBaumSicht(f));var r=TalentRaenge(f);
   if(TalentFremd(f))return Talentpfade.Klasse(TalentBaumSicht(f))==f.s.TalentKlasse?"Das ist der Baum eines anderen Weges. Es zählt der Baum deines Weges.":"Punkte vergibst du nur im Baum deiner Klasse.";
   if(i<0||i>=b.Length)return "Kein Knoten gewählt.";
   if(r[i]<=0)return "Auf "+b[i].Name+" liegt kein Punkt.";
   for(int j=0;j<b.Length;j++)
     if(b[j].Eltern==i&&r[j]>0&&r[i]-1<b[j].ElternRang)
       return b[j].Name+" braucht "+b[i].Name+" auf Rang "+b[j].ElternRang+". Nimm dort zuerst Punkte zurück.";
   return null;
 }
 // Höchstens zwei Zeilen, und kein Wort bricht mittendrin: dafür notfalls ein kleinerer Grad.
 void TalentName(string name,float x,float mitte,float b,int farbe){
   int size=14;
   for(;size>11;size--){bool passt=u.Zeilen(name,b,size,1)<=2;foreach(var w in name.Split(' '))passt&=u.Breite(w,size,1)<=b;if(passt)break;}
   int n=u.Zeilen(name,b,size,1);if(n<2){u.Wort(name,x,mitte,size,farbe,1,0,0,1,b);return;}
   u.Absatz(name,x,mitte-size*u.textSkala*.58f*(n-1),b,size,farbe,1,1.16f);
 }
 void TalentAendern(int i,int menge){
   var f=fahrt;var b=Talentpfade.Baum(TalentBaumSicht(f));
   string grund=menge>0?TalentGrundVergeben(f,i):TalentGrundZurueck(f,i);
   if(grund==null&&f.Talent(i,menge)){
     talentMeldung=menge>0?b[i].Name+": Rang "+f.Talente[i]+" vergeben."+(b[i].Aktion>=0?" "+f.KlassenBasisTitel(b[i].Aktion)+" heißt jetzt "+b[i].Name+".":"")
       :b[i].Name+": Rang zurückgenommen, der Punkt ist wieder frei.";
     ton.Effekt("tap",.4f);
   }else talentMeldung=grund??"Das ist gerade nicht möglich.";
 }

 // Vorschau auf den nächsten Rang: mit echten Werten (aus Talentpfade), solange er vergeben werden kann, sonst die Wirkung je Rang.
 List<string> TalentVorschau(Fahrt f,int i){
   var s=f.s;var kn=Talentpfade.Baum(TalentBaumSicht(f))[i];var alt=TalentRaenge(f);bool fremd=TalentFremd(f);
   var neu=fremd?null:Talentpfade.Investiere(s.TalentBaum,s.level,alt,i);
   var liste=new List<string>();
   var zauber=new List<int>();
   foreach(var w in kn.Wirkungen){
     if(w.Zauber<0){
       for(int z=Talentpfade.ErsterZauber;z<=Talentpfade.LetzterZauber;z++)if(!zauber.Contains(z))zauber.Add(z);
     }else if(!zauber.Contains(w.Zauber))zauber.Add(w.Zauber);
   }
   zauber.Sort();
   if(kn.Aktion>=0)liste.Add(TalentKunst(f,kn.Aktion)+" wird zu "+kn.Name+".");
   if(neu!=null){
     foreach(int z in zauber){
       var teile=new List<string>();
       float k0=Talentpfade.Kraft(s.TalentBaum,s.level,alt,z,1)-1,k1=Talentpfade.Kraft(s.TalentBaum,s.level,neu,z,1)-1;
       if(Abs(k1-k0)>.0001f)teile.Add("Kraft "+TalentProz(k0)+" auf "+TalentProz(k1));
       float r0=Talentpfade.Radius(s.TalentBaum,s.level,alt,z,1)-1,r1=Talentpfade.Radius(s.TalentBaum,s.level,neu,z,1)-1;
       if(Abs(r1-r0)>.0001f)teile.Add("Radius "+TalentProz(r0)+" auf "+TalentProz(r1));
       float c0=Talentpfade.Abklingzeit(s.TalentBaum,s.level,alt,z,f.fx.basisPause[z]),c1=Talentpfade.Abklingzeit(s.TalentBaum,s.level,neu,z,f.fx.basisPause[z]);
       if(Abs(c1-c0)>.0001f)teile.Add("Abklingzeit "+c0.ToString("0.##")+" auf "+c1.ToString("0.##")+" s");
       float f0=Wirkung.TalentKosten(s.TalentBaum,s.level,alt,z,f.fx.basisKosten[z]),f1=Wirkung.TalentKosten(s.TalentBaum,s.level,neu,z,f.fx.basisKosten[z]);
       if(Abs(f1-f0)>.0001f)teile.Add("Fokus "+f0.ToString("0.#")+" auf "+f1.ToString("0.#"));
       int n0=Talentpfade.Nachtreffer(s.TalentBaum,s.level,alt,z),n1=Talentpfade.Nachtreffer(s.TalentBaum,s.level,neu,z);
       if(n1!=n0)teile.Add("Nachtreffer "+n0+" auf "+n1);
       if(teile.Count>0)liste.Add(TalentKunst(f,z)+":   "+string.Join("   ·   ",teile.ToArray()));
     }
   }else{
     liste.Add(fremd?"Wirkung je Rang:":alt[i]>=kn.MaxRang?"Voll ausgebaut. Wirkung je Rang:":"Jetzt nicht vergebbar. Wirkung je Rang:");
     foreach(var w in kn.Wirkungen){
       string wen=w.Zauber<0?"Alle Spezialzauber":TalentKunst(f,w.Zauber);
       string was=w.Art==Talentpfade.Wirkart.Kraft?TalentProz(w.Pro)+" Kraft":w.Art==Talentpfade.Wirkart.Radius?TalentProz(w.Pro)+" Radius":
         w.Art==Talentpfade.Wirkart.Abklingzeit?TalentProz(-w.Pro)+" Abklingzeit":w.Art==Talentpfade.Wirkart.Kosten?TalentProz(-w.Pro)+" Fokuskosten":
         "+"+(int)w.Pro+" Nachtreffer";
       liste.Add(wen+":   "+was);
     }
   }
   return liste;
 }

 void Talentseite(){
   var f=fahrt;var s=f.s;
   int baum=TalentBaumSicht(f);bool fremd=TalentFremd(f);var b=Talentpfade.Baum(baum);var r=TalentRaenge(f);int stufe=s.level;
   int frei=f.TalenteFrei,gesamt=Talentpfade.Punkte(stufe),vergeben=gesamt-frei;
   talentWahl=Clamp(talentWahl,0,b.Length-1);
   float x=Platte(fremd?"Nur zur Ansicht   ·   "+Klassentafel.Alle[Talentpfade.Klasse(baum)].Name:(f.AktiveKampfklasse<0?"":f.Klasse.Name+"   ·   ")+"Stufe "+stufe+"   ·   "+f.FigurenName,"Talentbaum   ·   "+Talentpfade.Baumname(baum),1240,800,out float y);
   x+=33;
   u.Wort(frei+" frei   ·   "+vergeben+" / "+gesamt+" vergeben",x+1100,y+38,18,frei>0?Gold:Grau,1,2,0,1,420);

   int aktivVergeben=0;foreach(int rang in f.Talente)aktivVergeben+=rang;
   int andere=vergeben-aktivVergeben;
   if(andere>0)u.Wort(andere+" Punkte in anderen Klassen gebunden · nur der aktive Baum wirkt",x,y+101,14,Grau,1);

   // Baum mit Verbindungslinien.
   float tx=x,ty=y+128;
   u.Mulde(tx,ty,770,560);
   // Eigener Baum je Weg: links oben umschalten; die Ränge gelten in allen dreien, die Wirkung nennt der gezeigte Baum.
   int bk=Talentpfade.Klasse(baum),bw=baum/Talentpfade.Wegschritt;
   if(Klassentafel.Alle[bk].Baeume!=null)for(int i=0;i<Klassentafel.Wege(bk);i++){
     int nr=Klassentafel.AnStelle(bk,i),ziel=bk+Talentpfade.Wegschritt*nr;
     if(u.Knopf(Klassentafel.Name(bk,nr),tx+14,ty+12+i*34,200,29,bw==nr,true,1,14)&&bw!=nr){talentSicht=ziel==s.TalentBaum?-1:ziel;talentMeldung=null;return;}
   }
   TalentLage(b);
   for(int i=1;i<b.Length;i++){
     int e=b[i].Eltern;
     float x1=tx+14+talentSpalte[e]*knotenAbstand+knotenB*.5f,y1=ty+24+talentZeile[e]*zeilenAbstand+knotenH;
     float x2=tx+14+talentSpalte[i]*knotenAbstand+knotenB*.5f,y2=ty+24+talentZeile[i]*zeilenAbstand,ym=(y1+y2)*.5f;
     bool vorhanden=r[i]>0,erreichbar=r[e]>=b[i].ElternRang&&stufe>=b[i].MinStufe;
     int farbe=vorhanden?Gold:erreichbar?Wasser:Linie;float alpha=vorhanden?1:erreichbar?.85f:.35f,dicke=vorhanden?3:2;
     u.Strich(x1,y1,x1,ym,farbe,alpha,dicke);u.Strich(x1,ym,x2,ym,farbe,alpha,dicke);u.Strich(x2,ym,x2,y2,farbe,alpha,dicke);
     if(b[i].ElternRang>1)u.Wort("Rang "+b[i].ElternRang,x2+8,y2-11,13,r[e]>=b[i].ElternRang?Wasser:Rot,1);
   }
   int hover=-1;
   for(int i=0;i<b.Length;i++){
     float nx=tx+14+talentSpalte[i]*knotenAbstand,ny=ty+24+talentZeile[i]*zeilenAbstand;
     bool ueber=u.Bereich(nx,ny,knotenB,knotenH);if(ueber)hover=i;
     bool gewaehlt=talentWahl==i,machbar=TalentGrundVergeben(f,i)==null;
     int farbe=r[i]>0?Gold:machbar?Wasser:Linie;float alpha=r[i]>0||machbar?1:.55f;
     u.Grund(nx,ny,knotenB,knotenH,r[i]>0?0x241a11:0x0b090f,.96f);
     if(ueber||gewaehlt)u.Verlauf(nx,ny,knotenB,knotenH,farbe,.16f,.02f,true);
     int symbol=b[i].Wirkungen[0].Zauber;
     if(symbol>=0)u.Atlas("spells",symbol,3,3,nx+7,ny+8,48,48,.034f,alpha);
     else u.Stern(nx+31,ny+32,19,farbe);
     u.Rahmen(nx+7,ny+8,48,48,farbe,alpha);
     int tint=ueber||gewaehlt?Elfen:Text;
     TalentName(b[i].Name,nx+62,ny+26-3*(u.textSkala-1),knotenB-67,tint);
     for(int j=0;j<b[i].MaxRang;j++)u.Raute(nx+78+j*13,ny+knotenH-14,5,r[i]>j?Gold:Linie,1,r[i]>j);
     u.Wort("ab St. "+b[i].MinStufe,nx+knotenB-8,ny+knotenH-14,13,stufe<b[i].MinStufe?Rot:Grau,0,2,0,1,98-13*b[i].MaxRang-8);
     u.Rahmen(nx,ny,knotenB,knotenH,ueber||gewaehlt?Elfen:farbe,ueber||gewaehlt?.96f:alpha*.8f,gewaehlt?2:1);
     if(u.Taste(nx,ny,knotenB,knotenH)){
       if(talentWahl!=i)talentMeldung=null;
       talentWahl=i;
       if(talentLetzt==i&&uiZeit-talentZeit<.396f){TalentAendern(i,1);talentLetzt=-1;}
       else{talentLetzt=i;ton.Effekt("tap",.32f);}
       talentZeit=uiZeit;
     }
     if(ueber&&u.rechts){talentWahl=i;TalentAendern(i,-1);}
   }
   u.Wort("Gold: vergeben   ·   Türkis: jetzt erreichbar   ·   Grau: noch gesperrt   ·   ab St. = Mindeststufe",tx+16,ty+530-9*(u.textSkala-1),13,Grau,0,0,0,1,738);
   u.Wort("Klick wählt aus   ·   Doppelklick vergibt einen Rang   ·   Rechtsklick nimmt einen Rang zurück",tx+16,ty+548,13,Grau,0,0,0,1,738);

   // Einzelheiten zum gewählten (oder überfahrenen) Knoten.
   float px=tx+790,pw=384,ix=px+20,iw=pw-40;
   u.Mulde(px,ty,pw,560);
   int zeige=hover>=0?hover:talentWahl;var kn=b[zeige];
   u.Rubrik(kn.Aktion>=0?"Aktion   ·   "+TalentKunst(f,kn.Aktion):"Passiv",ix,ty+28,kn.Aktion>=0?Wasser:Gold);
   u.Wort(kn.Name,ix,ty+62,26,Elfen,3,0,0,1,iw);
   float yy=u.Absatz(kn.Text,ix,ty+98,iw,15,Text,0,1.34f)+6;
   u.Wort("Rang "+r[zeige]+" / "+kn.MaxRang,ix,yy+6,16,r[zeige]>0?Gold:Grau,1);
   for(int j=0;j<kn.MaxRang;j++)u.Raute(ix+iw-8-j*20,yy+6,6,r[zeige]>j?Gold:Linie,1,r[zeige]>j);
   yy+=26;u.Grund(ix,yy,iw,1,Linie,.5f);yy+=22;
   u.Rubrik("Vorschau",ix,yy);yy+=24;
   foreach(string zeile in TalentVorschau(f,zeige))yy=u.Absatz(zeile,ix,yy,iw,13,Elfen,0,1.3f)+4;
   yy+=10;u.Rubrik("Voraussetzungen",ix,yy);yy+=24;
   void Bedingung(bool ok,string text){
     u.Raute(ix+5,yy,5,ok?0x8befb2:Rot,1,ok);
     yy=u.Absatz(text,ix+18,yy,iw-18,14,ok?Text:Rot,0,1.28f)+5;
   }
   if(kn.Eltern<0)Bedingung(true,"Wurzel des Baums, kein Vorgänger nötig");
   else Bedingung(r[kn.Eltern]>=kn.ElternRang,"Vorgänger: "+b[kn.Eltern].Name+" auf Rang "+kn.ElternRang+" (jetzt Rang "+r[kn.Eltern]+")");
   Bedingung(stufe>=kn.MinStufe,"Mindeststufe "+kn.MinStufe+" (du: Stufe "+stufe+")");
   if(r[zeige]>=kn.MaxRang)Bedingung(true,"Höchster Rang erreicht");
   else if(!fremd)Bedingung(frei>0,"Freier Talentpunkt ("+frei+" frei)");

   // Fußleiste: Vergeben, Rücknahme, Rücksetzen, Rückkehr.
   float fy=y+702;
   if(u.Knopf("Vergeben",px,fy,186,44,false,TalentGrundVergeben(f,talentWahl)==null,1,16))TalentAendern(talentWahl,1);
   if(u.Knopf("Zurücknehmen",px+196,fy,188,44,false,TalentGrundZurueck(f,talentWahl)==null,1,16))TalentAendern(talentWahl,-1);
   if(talentRueck){
     if(u.Knopf("Ja, zurücksetzen",x,fy,200,44,true,true,1,15)){
       if(f.TalentZuruecksetzen()){talentMeldung="Alle Talentpunkte sind zurückgegeben.";ton.Effekt("tap",.4f);}
       talentRueck=false;
     }
     if(u.Knopf("Behalten",x+210,fy,140,44,false,true,1,15))talentRueck=false;
     u.Wort("Alle "+vergeben+" vergebenen Punkte zurückgeben? Sie stehen sofort wieder bereit.",x,y+764,15,Gold,1,0,0,1,730);
   }else{
     if(u.Knopf("Alle zurücksetzen",x,fy,198,44,false,vergeben>0,1,15))talentRueck=true;
     string hinweis=talentMeldung;
     if(hinweis==null){
       string g=TalentGrundVergeben(f,talentWahl);
       hinweis=g==null?b[talentWahl].Name+" lässt sich jetzt vergeben.":g;
       if(g!=null&&r[talentWahl]>0&&TalentGrundZurueck(f,talentWahl)!=null)hinweis=TalentGrundZurueck(f,talentWahl);
     }
     u.Wort(hinweis,x,y+764,15,talentMeldung!=null?Elfen:Grau,1,0,0,1,730);
   }
   if(!fremd)TalentVersuchLeiste(px,fy+50);
   if(!talentRueck){
     if(u.Knopf("Klassen",x+208,fy,126,44,false,true,1,15)){KlassenOeffnen(bk);return;}
     if(u.Knopf("Ausbildung",x+344,fy,142,44,false,true,1,15)){talentAnsicht=false;ausbildungAnsicht=true;}
   }
   if(u.Knopf("Zurück zum Inventar",x+496,fy,250,44,true,true,1,15)){talentAnsicht=false;talentRueck=false;talentMeldung=null;}
 }
}
}
