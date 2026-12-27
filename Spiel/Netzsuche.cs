using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Gruppensuche der gemeinsamen Welt: Gesuche lesen, sich bewerben, selbst aushängen, Bewerbungen beantworten.
// Nachrichten und Regeln: Doku/Wo-ist-was/miteinander.md. Der Server entscheidet alles, hier ist nur die Anzeige.
public partial class Ablauf {
 [Serializable] sealed class SuchGesuch{public int id,stufe,ab,bis,frei,rest,grad=-1;public string name,rolle,zweck;public string[] klassen,mitglieder;public int[] sucht=new int[0];public int als=-1;public bool passt;}
 [Serializable] sealed class SuchPerson{public int id,stufe,rest,platz=-1;public string name,rolle;}
 [Serializable] sealed class SuchZiel{public string zweck;public string[] grade;}
 [Serializable] sealed class SuchSeite{public int gesamt,ab;public SuchGesuch[] gesuche;}
 [Serializable] sealed class SuchLage{public SuchGesuch meins;public SuchPerson[] bewerbungen,beworben;public string[] zwecke,klassen,mitrolle=new string[0],rollen=new string[0];public SuchZiel[] ziele=new SuchZiel[0];public int stufen,platz=2;public bool offenerWeg;}
 const int SuchHoechstens=20;const float SuchFrist=8;
 SuchSeite suchSeite;SuchLage suchLage;float suchSeiteAb,suchLageAb,suchFrage;
 int suchReiter,suchZweck,suchAb,suchJe=4,suchRolle=-1,suchGrad=-1,aushangZweck,aushangGrad,aushangAb=1,aushangBis;bool suchPassend;
 readonly HashSet<string> aushangOhne=new HashSet<string>(); // abgewählte Klassen; am Anfang sind alle willkommen
 readonly HashSet<int> aushangOhneRolle=new HashSet<int>();
 void NetzSucheLoeschen(){suchSeite=null;suchLage=null;suchReiter=suchZweck=suchAb=aushangZweck=aushangGrad=aushangBis=0;aushangAb=1;suchRolle=suchGrad=-1;aushangOhneRolle.Clear();suchPassend=false;aushangOhne.Clear();}

 bool NetzSucheMeldung(string typ,string json){
   if(typ=="suche"){
     var s=JsonUtility.FromJson<SuchSeite>(json);if(s?.gesuche==null||s.gesuche.Length>SuchHoechstens||s.gesamt<0)return true;
     foreach(var g in s.gesuche)if(!SuchGut(g))return true;
     suchSeite=s;suchSeiteAb=Time.unscaledTime;return true;
   }
   if(typ!="sucheLage")return false;
   var l=JsonUtility.FromJson<SuchLage>(json);if(l?.zwecke==null||l.zwecke.Length==0||l.zwecke.Length>12||l.stufen<1)return true;
   if(!SuchGut(l.meins))l.meins=null; // JsonUtility macht aus null ein leeres Objekt
   l.klassen??=new string[0];l.bewerbungen??=new SuchPerson[0];l.beworben??=new SuchPerson[0];
   if(fenster!="gruppensuche"&&suchLage!=null)foreach(var p in l.bewerbungen)if(!Array.Exists(suchLage.bewerbungen,q=>q.id==p.id)){NetzToast(NetzText(p.name)+" möchte "+(p.platz>=0?"als "+SuchRollen(l,p.platz)+" ":"")+"in deine Gruppe. F7 · Gruppe · Gruppensuche.",8);break;}
   suchLage=l;suchLageAb=Time.unscaledTime;if(aushangBis<=0||aushangBis>l.stufen)aushangBis=l.stufen;return true;
 }
 static bool SuchGut(SuchGesuch g)=>g!=null&&g.id>0&&g.klassen!=null&&g.mitglieder!=null&&!string.IsNullOrEmpty(g.zweck);
 static int SuchRest(int rest,float seit)=>Max(0,rest-FloorToInt(Time.unscaledTime-seit));
 static string SuchDauer(int s)=>s>=90?RoundToInt(s/60f)+" min":s+" s";
 static string SuchKlassen(string[] k,int alle){
   if(k.Length>=alle)return "alle Klassen";
   var b=new StringBuilder();foreach(var q in k)if(Netzklassen.Gilt(q))b.Append(b.Length>0?", ":"").Append(Netzklassen.Name(q));return b.ToString();
 }
 static string SuchRollen(SuchLage l,params int[] plaetze){var b=new StringBuilder();foreach(int p in plaetze)if(p>=0&&p<l.rollen.Length)b.Append(b.Length>0?", ":"").Append(NetzText(l.rollen[p]));return b.ToString();}
 bool SuchMitRolle(string zweck)=>Array.IndexOf(suchLage.mitrolle,zweck)>=0;
 string[] SuchGrade(string zweck)=>Array.Find(suchLage.ziele,z=>z.zweck==zweck)?.grade;
 string SuchWofuer(SuchGesuch g){var q=SuchGrade(g.zweck);return NetzText(g.zweck)+(q!=null&&g.grad>=0&&g.grad<q.Length?" · "+NetzText(q[g.grad]):"");}
 static string SuchPlaetze(SuchGesuch g)=>g.frei==1?"noch ein Platz":"noch "+g.frei+" Plätze";
 static string SuchStufen(SuchGesuch g,int hoechste)=>g.ab<=1&&g.bis>=hoechste?"jede Stufe":g.ab==g.bis?"Stufe "+g.ab:"Stufe "+g.ab+" bis "+g.bis;

 void NetzSucheOeffnen(){Fenster("gruppensuche");hilfeMeldung="";suchSeite=null;suchAb=0;suchReiter=suchLage?.bewerbungen.Length>0?1:0;NetzSucheFragen();}
 void NetzSucheFragen(){
   suchFrage=Time.unscaledTime+SuchFrist;string zweck=suchZweck>0&&suchLage!=null&&suchZweck<=suchLage.zwecke.Length?suchLage.zwecke[suchZweck-1]:"";
   HilfeSende("suche",NetzJson("suche","zweck",zweck,"passend",suchPassend,"ab",suchAb,"je",suchJe,"rolle",suchRolle,"grad",suchGrad));
 }
 void SuchTun(string art,string json)=>HilfeSende(art,json,s=>{HilfeSage(s);NetzSucheFragen();},NetzSucheFragen);
 bool SuchLeitet=>netzGruppe==null||netzGruppe.mitglieder.Length==0||netzGruppe.leiter==weltprobeLeitung?.Selbst;
 bool SuchInGruppe=>netzGruppe!=null&&netzGruppe.mitglieder.Length>0;

 void NetzSucheSeite(){
   const float b=960,h=700;float x=Platte("Gemeinsame Welt","Gruppensuche",b,h,out float y,false);
   if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)){Fenster("");return;}
   float lx=x+32,lb=b-64,ly=y+112,unten=y+h-74;
   if(u.Knopf("Schließen",x+b-212,y+h-62,180,42)){Fenster("");return;}
   HilfeFuss(lx,y+h-42,lb-200);
   if(suchLage==null){if(hilfeOffen!=null||hilfeMeldung=="")u.Wort("Gesuche werden geholt …",lx,ly+20,16,Text);return;}
   int n=suchLage.bewerbungen.Length,neu=u.Reiter(new[]{"Gesuche",n>0?"Mein Gesuch · "+n+(n==1?" Bewerbung":" Bewerbungen"):"Mein Gesuch"},suchReiter,lx,ly,520,38,15);
   if(neu!=suchReiter){suchReiter=neu;hilfeMeldung="";}
   if(Time.unscaledTime>=suchFrage&&HilfeFrei)NetzSucheFragen();
   if(suchReiter==0)GesuchListe(lx,ly+50,lb,unten-ly-50);else if(suchLage.meins!=null)SuchMeins(lx,ly+50,lb,unten-ly-50);else SuchAushang(lx,ly+50,lb,unten-ly-50);
 }
 void GesuchListe(float x,float y,float b,float h){
   var zwecke=new string[suchLage.zwecke.Length+1];zwecke[0]="Alle";for(int i=1;i<zwecke.Length;i++)zwecke[i]=NetzText(suchLage.zwecke[i-1]);
   suchZweck=Clamp(suchZweck,0,zwecke.Length-1);int zweck=u.Reiter(zwecke,suchZweck,x,y,b,34,14),rolle=suchRolle,grad=suchGrad;string wofuer=zweck>0?suchLage.zwecke[zweck-1]:"";var grade=SuchGrade(wofuer);
   string[] Mit(string alle,string[] rest){var l=new string[rest.Length+1];l[0]=alle;for(int i=0;i<rest.Length;i++)l[i+1]=NetzText(rest[i]);return l;}
   if(zweck==0||SuchMitRolle(wofuer))rolle=u.Reiter(Mit("Jede Rolle",suchLage.rollen),rolle+1,x,y+40,310,34,13)-1;else rolle=-1;
   if(grade!=null)grad=u.Reiter(Mit("Alle",grade),Min(grad,grade.Length-1)+1,x+326,y+40,b-326,34,13)-1;else grad=-1;
   bool passend=u.Schalter("Passende",x+b-184,y-50,184,suchPassend); // neben den Registern, damit die Grade lesbar bleiben
   y+=84;h-=84;float f=u.textSkala,zeile=20*f,hoch=3*zeile+14,lh=h-50;int je=Clamp(FloorToInt((lh-6)/(hoch+6)),1,SuchHoechstens);
   if(zweck!=suchZweck||passend!=suchPassend||rolle!=suchRolle||grad!=suchGrad||je!=suchJe){
     suchAb=je!=suchJe?suchAb/je*je:0;suchZweck=zweck;suchPassend=passend;suchRolle=rolle;suchGrad=grad;suchJe=je;suchSeite=null;hilfeAus.Clear();NetzSucheFragen();
   }
   u.Mulde(x,y,b,h,.6f);
   if(suchSeite==null){u.Wort("Gesuche werden geholt …",x+16,y+26,16,Text);return;}
   if(suchSeite.gesuche.Length==0&&suchSeite.gesamt>0&&suchAb>0&&HilfeFrei){suchAb=(suchSeite.gesamt-1)/je*je;NetzSucheFragen();} // inzwischen sind es weniger
   if(suchSeite.gesamt==0)u.Absatz(suchZweck>0||suchPassend||suchRolle>=0?"Dazu hängt gerade nichts. Unter „Alle“ stehen auch die übrigen Gesuche.":"Gerade sucht niemand. Häng selbst ein Gesuch aus, dann finden dich andere.",x+16,y+26,b-32,16,Text);
   float yy=y+6;
   for(int n=0;n<suchSeite.gesuche.Length&&n<je;n++){
     var g=suchSeite.gesuche[n];const float kb=286;float tb=b-kb-40;u.Mulde(x+8,yy,b-16,hoch,.5f,g.passt?Gold:Stil.Bronze,g.passt?.6f:.3f);float m=yy+7+zeile*.5f,mitte=yy+hoch*.5f,rechts=x+b-20;
     u.Wort(NetzText(g.name)+" · "+Netzklassen.Name(g.rolle)+" · Stufe "+g.stufe,x+22,m,16,Elfen,1,0,0,1,tb);
     u.Wort(SuchWofuer(g)+(g.sucht.Length>0?" · sucht noch: "+SuchRollen(suchLage,g.sucht):""),x+22,m+zeile,15,Gold,1,0,0,1,tb);
     u.Wort(SuchPlaetze(g)+" · "+SuchKlassen(g.klassen,suchLage.klassen.Length)+" · "+SuchStufen(g,suchLage.stufen),x+22,m+2*zeile,14,Text,0,0,0,1,tb);
     var mein=Array.Find(suchLage.beworben,p=>p.id==g.id);
     void Bewerben(int platz)=>SuchTun("sucheBewerben",platz<0?NetzJson("sucheBewerben","gesuch",g.id):NetzJson("sucheBewerben","gesuch",g.id,"rolle",platz));
     if(mein!=null){if(u.Knopf(mein.platz>=0?"Zurückziehen · "+SuchRollen(suchLage,mein.platz):"Zurückziehen",rechts-210,mitte-20,210,40,false,HilfeFrei))SuchTun("sucheZurueck",NetzJson("sucheZurueck","gesuch",g.id));}
     else if(SuchInGruppe)u.Wort("Du hast eine Gruppe",rechts,mitte,14,Grau,0,2,0,1,kb);
     else if(!g.passt)u.Wort("Passt nicht zu dir",rechts,mitte,14,Grau,0,2,0,1,kb);
     else if(u.Knopf(g.als>=0?"Bewerben als "+SuchRollen(suchLage,g.als):"Bewerben",rechts-210,mitte-20,210,40,true,HilfeFrei))Bewerben(g.als);
     yy+=hoch+6;
   }
   if(suchSeite.gesamt<=je)return;
   float by=y+h-44;int letzte=Min(suchSeite.gesamt,suchSeite.ab+suchSeite.gesuche.Length);
   u.Wort((suchSeite.ab+1)+" bis "+letzte+" von "+suchSeite.gesamt,x+b*.5f,by+18,14,Text,0,1);
   void Blatt(int ab){suchAb=Max(0,ab);NetzSucheFragen();}
   if(u.Knopf("Zurück",x+8,by,150,36,false,suchSeite.ab>0&&HilfeFrei))Blatt(suchSeite.ab-je);
   if(u.Knopf("Weiter",x+b-158,by,150,36,false,letzte<suchSeite.gesamt&&HilfeFrei))Blatt(suchSeite.ab+je);
 }
 void SuchAushang(float x,float y,float b,float h){
   if(!SuchLeitet){u.Absatz("Nur die Gruppenleitung kann ein Gesuch aushängen.",x,y+16,b,16,Text);return;}
   if(netzGruppe!=null&&netzGruppe.mitglieder.Length>=5){u.Absatz("Deine Gruppe ist voll.",x,y+16,b,16,Text);return;}
   float unten=y+h;var zwecke=Array.ConvertAll(suchLage.zwecke,NetzText);aushangZweck=Clamp(aushangZweck,0,zwecke.Length-1);
   u.Wort("Wofür suchst du eine Gruppe?",x,y+10,16,Gold,1);aushangZweck=u.Reiter(zwecke,aushangZweck,x,y+24,b,34,14);y+=66;
   string zweck=suchLage.zwecke[aushangZweck];var grade=SuchGrade(zweck);bool mitRolle=SuchMitRolle(zweck);int gesucht=0;
   if(grade!=null){aushangGrad=u.Reiter(Array.ConvertAll(grade,NetzText),Clamp(aushangGrad,0,grade.Length-1),x,y,b*.6f,34,14);y+=42;}
   bool Sucht(int p)=>!aushangOhneRolle.Contains(p)&&(p!=suchLage.platz||p==2); // Tank und Heiler gibt es je Gruppe einmal
   if(mitRolle){
     // Die eigene Rolle folgt aus dem Weg, wählen lässt sich hier nur, wer fehlt.
     float halb=x+b*.5f+8;const float rb=136;u.Wort("Deine Rolle",x,y+12,16,Gold,1);u.Wort("Wen suchst du noch?",halb,y+12,16,Gold,1);
     string rolle=SuchRollen(suchLage,suchLage.platz);u.Wort(rolle,x,y+44,16,Elfen,1);
     float rx=x+u.Breite(rolle,16)+16;u.Wort(suchLage.offenerWeg?"Dein Klassenweg ist noch offen.":NetzMeinWeg!=null?"Weg "+NetzMeinWeg.name:"",rx,y+44,14,suchLage.offenerWeg?Stil.Warnung:Text,0,0,0,1,halb-rx-12);
     for(int i=0;i<suchLage.rollen.Length;i++){
       string name=NetzText(suchLage.rollen[i]);float sx=halb+i*(rb+8);
       bool ja=Sucht(i);if(u.Knopf(name,sx,y+26,rb,36,ja,i!=suchLage.platz||i==2,1,14)){if(ja)aushangOhneRolle.Add(i);else aushangOhneRolle.Remove(i);}
       if(ja){gesucht++;u.Symbol("haken",sx+rb-14,y+44,6,Gold);}
     }
     y+=74;
   }
   u.Wort("Welche Klassen?",x,y+12,16,Gold,1);
   var alle=Netzklassen.Alle;const float luecke=8;float kb=(b-3*luecke)/4;int an=0,zeilen=(alle.Length+3)/4;
   for(int i=0;i<alle.Length;i++){
     var k=alle[i];if(Array.IndexOf(suchLage.klassen,k.Kennung)<0)continue;bool ja=!aushangOhne.Contains(k.Kennung);if(ja)an++;
     float kx=x+i%4*(kb+luecke),ky=y+26+i/4*42;
     if(u.Knopf(k.Name,kx,ky,kb,36,ja,true,1,14)){if(ja)aushangOhne.Add(k.Kennung);else aushangOhne.Remove(k.Kennung);}
     if(ja)u.Symbol("haken",kx+kb-14,ky+18,6,Gold);
   }
   float sy=y+26+zeilen*42+8;u.Wort("Welche Stufen?",x,sy+20,16,Gold,1);
   int Stufe(string name,int wert,float sx,int min,int max){
     u.Wort(name,sx,sy+20,15,Text);float kx=sx+40;
     if(u.Knopf("−",kx,sy,44,40,false,wert>min))wert--;u.Wort(wert.ToString(),kx+76,sy+20,18,Elfen,1,1);if(u.Knopf("+",kx+108,sy,44,40,false,wert<max))wert++;return wert;
   }
   aushangAb=Clamp(aushangAb,1,suchLage.stufen);aushangAb=Stufe("von",aushangAb,x+190,1,aushangBis);aushangBis=Stufe("bis",aushangBis,x+420,aushangAb,suchLage.stufen);
   bool gut=an>0&&(!mitRolle||gesucht>0);
   if(!gut)u.Wort(an==0?"Wähle mindestens eine Klasse.":"Wähle mindestens eine Rolle, die du suchst.",x+250,unten-22,15,Stil.Warnung,1);
   else u.Wort("Es hängt 30 Minuten aus, solange du angemeldet bist.",x+250,unten-22,14,Text,0,0,0,1,b-250);
   if(u.Knopf("Gesuch aushängen",x,unten-44,230,42,true,gut&&HilfeFrei)){
     var l=new StringBuilder();foreach(var k in alle)if(!aushangOhne.Contains(k.Kennung)&&Array.IndexOf(suchLage.klassen,k.Kennung)>=0)l.Append(l.Length>0?",\"":"\"").Append(k.Kennung).Append('"');
     string json=NetzJson("sucheAushang","zweck",zweck,"ab",aushangAb,"bis",aushangBis);json=json.Substring(0,json.Length-1)+",\"klassen\":["+l+"]";
     if(grade!=null)json+=",\"grad\":"+aushangGrad;
     if(mitRolle){l.Clear();for(int i=0;i<suchLage.rollen.Length;i++)if(Sucht(i))l.Append(l.Length>0?",":"").Append(i);json+=",\"rolle\":"+suchLage.platz+",\"rollen\":["+l+"]";}
     SuchTun("sucheAushang",json+"}");
   }
 }
 void SuchMeins(float x,float y,float b,float h){
   var g=suchLage.meins;float f=u.textSkala,zeile=20*f,kopf=2*zeile+18;
   u.Mulde(x,y,b,kopf);float m=y+9+zeile*.5f,tb=b-240;
   u.Wort(SuchWofuer(g)+" · "+SuchPlaetze(g)+" · hängt noch "+SuchDauer(SuchRest(g.rest,suchLageAb)),x+16,m,16,Elfen,1,0,0,1,tb);
   u.Wort((g.sucht.Length>0?"Sucht noch: "+SuchRollen(suchLage,g.sucht)+" · ":"")+SuchKlassen(g.klassen,suchLage.klassen.Length)+" · "+SuchStufen(g,suchLage.stufen),x+16,m+zeile,14,Text,0,0,0,1,tb);
   if(u.Knopf("Gesuch abnehmen",x+b-206,y+kopf*.5f-20,190,40,false,HilfeFrei))SuchTun("sucheEnde",NetzJson("sucheEnde"));
   y+=kopf+24;h-=kopf+24;u.Wort("Bewerbungen",x,y,16,Gold,1);y+=16;h-=16;u.Mulde(x,y,b,h,.6f);
   if(suchLage.bewerbungen.Length==0){u.Absatz("Noch hat sich niemand beworben. Du kannst das Fenster schließen, neue Bewerbungen werden dir gemeldet.",x+16,y+26,b-32,16,Text);return;}
   RolleMitStick("bewerbungen");float hoch=Max(52,2*zeile+12),yy=u.Rolle("bewerbungen",x+6,y+6,b-20,h-12)+1;bool erste=true;
   foreach(var p in suchLage.bewerbungen){
     if(p==null||p.id<=0)continue;u.Mulde(x+8,yy,b-26,hoch,.5f);float q=yy+6+zeile*.5f;
     u.Wort(NetzText(p.name),x+22,q,16,Elfen,1,0,0,1,b-360);u.Wort((p.platz>=0?"als "+SuchRollen(suchLage,p.platz)+" · ":"")+Netzklassen.Name(p.rolle)+" · Stufe "+p.stufe+" · wartet noch "+SuchDauer(SuchRest(p.rest,suchLageAb)),x+22,q+zeile,14,Text,0,0,0,1,b-360);
     float ky=yy+hoch*.5f-20;
     if(u.Knopf("Aufnehmen",x+b-318,ky,140,40,erste,HilfeFrei))SuchTun("sucheAntwort",NetzJson("sucheAntwort","figur",p.id,"ja",true));
     if(u.Knopf("Absagen",x+b-168,ky,134,40,false,HilfeFrei))SuchTun("sucheAntwort",NetzJson("sucheAntwort","figur",p.id,"ja",false));
     erste=false;yy+=hoch+6;
   }
   u.RollEnde(yy);
 }
}
}
