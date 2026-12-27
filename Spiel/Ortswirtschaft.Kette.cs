using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Produktionsketten, Felder, Arbeit, Fracht und fester Zeitschritt des Wirtschaftskerns.
public sealed partial class Ortswirtschaft {
 sealed class Rez {
   public string Name,Betrieb,In1,In2,Aus;public int Art,N1,N2,NA,Std,Erf;
   public Rez(string name,int art,string betrieb,string in1,int n1,string in2,int n2,string aus,int na,int std,int erf){
     Name=name;Art=art;Betrieb=betrieb;In1=in1;N1=n1;In2=in2;N2=n2;Aus=aus;NA=na;Std=std;Erf=erf;
   }
 }
 // Fiktive Rezepte: Name, Art, Betrieb, Eingang 1, Eingang 2, Ausgang, Stunden, noetige Erfahrung.
 static readonly Rez[] Rezepte={
   new Rez("saatgut",1,"","getreide",1,"",0,"saatgut",1,1,0),
   new Rez("mahlen",2,"muehle","getreide",3,"",0,"mehl",2,1,0),
   new Rez("backen",3,"","mehl",2,"holz",1,"brot",3,2,0),
   new Rez("raeuchern",3,"","fisch",3,"holz",1,"raeucherfisch",3,1,0),
   new Rez("spinnen",2,"schneiderei","hanf",1,"",0,"garn",3,2,0),
   new Rez("gerben",2,"schneiderei","fell",1,"holz",1,"leder",2,4,0), // die Rinde des Holzes gerbt; nur noch ohne Gerber im Dorf
   new Rez("lohgerben",2,"gerberei","fell",1,"rinde",1,"leder",2,4,0),
   new Rez("holzkohle",2,"koehlerei","holz",4,"",0,"holzkohle",2,2,0),
   new Rez("eisen",2,"schmiede","eisenerz",3,"holzkohle",2,"eisen",1,2,0),
   new Rez("werkzeug",2,"schmiede","eisen",1,"holz",1,"werkzeug",1,2,1),
   new Rez("ruestung",2,"schmiede","eisen",3,"holzkohle",2,"ruestung",1,6,5),
   new Rez("waffe",2,"schmiede","eisen",2,"holzkohle",1,"waffe",1,4,2),
   new Rez("meisterwaffe",2,"schmiede","glockenerz",2,"eisen",2,"meisterwaffe",1,8,3)
 };
 // ---- Arbeit ----
 static int ArbeitFrei(OwAkteur a){return Math.Max(0,a.Kopf*8+a.Geliehen-a.Genutzt);}
 public int ArbeitFrei(string akteur){var a=Akt(akteur);return a==null?0:ArbeitFrei(a);}
 public bool Arbeiten(string akteur,int stunden){
   var a=Akt(akteur);if(a==null||stunden<=0)return Fehl("arbeit");
   if(ArbeitFrei(a)<stunden)return Fehl("arbeit");
   a.Genutzt+=stunden;return true;
 }
 // Helfer arbeitet fuer den Arbeitgeber; Lohn und Stunden wechseln gemeinsam.
 public bool Helfen(string arbeitgeber,string helfer,int stunden,int lohn){
   var g=Akt(arbeitgeber);var h=Akt(helfer);
   if(g==null||h==null||g==h||g.Ort!=h.Ort||stunden<=0||stunden>24||lohn<0)return Fehl("akteur");
   if(ArbeitFrei(h)<stunden)return Fehl("arbeit");
   if(g.Geld<lohn||(long)h.Geld+lohn>MaxGeld)return Fehl("geld");
   h.Genutzt+=stunden;g.Geliehen+=stunden;g.Geld-=lohn;h.Geld+=lohn;return true;
 }

 // ---- Produktion ----
 // Freigabe stammt aus dem gemeinsamen Berufsbuch; keine zweite XP-Skala.
 [NonSerialized] public Func<string,string,int,bool> BerufsFreigabe;
 static Rez FindeRezept(string rezept){for(int i=0;i<Rezepte.Length;i++)if(Rezepte[i].Name==rezept)return Rezepte[i];return null;}
 public static string RezeptBeruf(string rezept){switch(rezept){case "saatgut":return "ackerbauer";case "mahlen":return "mueller";case "backen":case "raeuchern":return "baecker";case "spinnen":case "gerben":return "schneider";case "lohgerben":return "gerber";case "holzkohle":return "koehler";case "eisen":case "werkzeug":case "ruestung":case "waffe":case "meisterwaffe":return "schmied";default:return null;}}
 public static int RezeptBerufsstufe(string rezept){var r=FindeRezept(rezept);return r==null?0:r.Erf+1;}
 bool ProduktBereit(OwAkteur a,Rez r,int mal,string taetiger){
   if(a==null||r==null||mal<=0||mal>20)return Fehl("rezept");
   if(a.Art!=r.Art||r.Betrieb!=""&&a.Betrieb!=r.Betrieb&&!(r.Betrieb=="muehle"&&a.Betrieb=="handmuehle"))return Fehl("betrieb");
   string beruf=RezeptBeruf(r.Name),person=string.IsNullOrEmpty(taetiger)?a.Id:taetiger;
   if(person=="spieler")person="held";
   // Stufe 1 ist frei geuebte Arbeit; fortgeschrittene Rezepte brauchen eine echte Bindung.
   if(BerufsFreigabe!=null?!BerufsFreigabe(person,beruf,r.Erf+1):r.Erf>0)return Fehl("erfahrung");
   var o=Orte[a.Ort];
   if(r.Betrieb=="muehle"){
     if(a.Defekt)return Fehl("defekt");
     if(a.Betrieb=="muehle"&&o.Wasser<WasserMin)return Fehl("niedrigwasser");
     if(a.Betrieb=="muehle"&&o.Wasser>WasserMax)return Fehl("hochwasser");
   }
   if(ArbeitFrei(a)<r.Std*mal)return Fehl("arbeit");
   if(FreiMenge(a,r.In1)<r.N1*mal||r.N2>0&&FreiMenge(a,r.In2)<r.N2*mal)return Fehl("material");
   if((long)Summe(a,r.Aus)+r.NA*mal>MaxMenge)return Fehl("lager_voll");
   return true;
 }
 public bool KannProduzieren(string akteur,string rezept,int mal,string taetiger=null)=>ProduktBereit(Akt(akteur),FindeRezept(rezept),mal,taetiger);
 public bool Produzieren(string akteur,string rezept,int mal,string taetiger=null){
   var a=Akt(akteur);var r=FindeRezept(rezept);if(!ProduktBereit(a,r,mal,taetiger))return false;
   Nehmen(a.Lager,r.In1,r.N1*mal,null);B(r.In1).Verbraucht+=r.N1*mal;
   if(r.N2>0){Nehmen(a.Lager,r.In2,r.N2*mal,null);B(r.In2).Verbraucht+=r.N2*mal;}
   a.Genutzt+=r.Std*mal;
   Fuegen(a.Lager,r.Aus,Quelle(a),Tag,r.NA*mal);B(r.Aus).Zugang+=r.NA*mal;
   // Keine zweite Erfahrungsskala neben dem gemeinsamen Berufssystem.
   if(r.Betrieb=="muehle"){
     a.Verschleiss+=mal;
     if(a.Verschleiss>=VerschleissMax+10*a.Stufe){a.Defekt=true;Meld(a.Ort,"muehle_defekt",a.Id,"",a.Verschleiss,"Muehle verschlissen.");}
   }
   return true;
 }
 // Natuerliche Ressourcen: Arbeit, Tagesstunden und Sperren begrenzen den Zugang.
 public bool Gewinnen(string akteur,string ware,int menge){
   var a=Akt(akteur);
   if(a==null||!Warenbuch.Natur(ware)||menge<=0||menge>50)return Fehl("ware");
   if(Gesperrt(a.Ort,ware))return Fehl("gesperrt");
   int std=(menge+1)/2;
   if(ArbeitFrei(a)<std)return Fehl("arbeit");
   if((long)Summe(a,ware)+menge>MaxMenge)return Fehl("lager_voll");
   a.Genutzt+=std;Fuegen(a.Lager,ware,Quelle(a),Tag,menge);B(ware).Zugang+=menge;return true;
 }
 public bool Stoerung(string akteur,bool defekt){
   var a=Akt(akteur);if(a==null||a.Art!=2||a.Betrieb!="muehle"&&a.Betrieb!="handmuehle")return Fehl("muehle");
   a.Defekt=defekt;if(defekt)Meld(a.Ort,"muehle_defekt",a.Id,"",0,"Defekt an der Muehle gemeldet.");
   return true;
 }
 public bool Reparieren(string muehle,string handwerker){
   var m=Akt(muehle);var h=Akt(handwerker);
   if(m==null||h==null||m==h||m.Ort!=h.Ort||h.Art!=2||!m.Defekt)return Fehl("reparatur");
   if(FreiMenge(m,"holz")<2)return Fehl("material");
   if(m.Geld<6||(long)h.Geld+6>MaxGeld)return Fehl("geld");
   if(ArbeitFrei(h)<4)return Fehl("arbeit");
   Nehmen(m.Lager,"holz",2,null);B("holz").Verbraucht+=2;
   m.Geld-=6;h.Geld+=6;h.Genutzt+=4;m.Defekt=false;m.Verschleiss=0;
   Meld(m.Ort,"repariert",m.Id,"holz",2,"Muehle repariert.");return true;
 }
 public bool Investieren(string akteur,string handwerker,string art){
   var a=Akt(akteur);var h=Akt(handwerker);
   if(a==null||h==null||a==h||a.Ort!=h.Ort||h.Art!=2)return Fehl("akteur");
   int holz,eisen,lohn;
   if(art=="karren"&&a.Art==5){holz=4;eisen=1;lohn=30;}
   else if(art=="muehlenausbau"&&a.Art==2&&a.Betrieb=="muehle"){holz=6;eisen=2;lohn=40;}
   else return Fehl("investition");
   if(FreiMenge(a,"holz")<holz||FreiMenge(a,"eisen")<eisen)return Fehl("material");
   if(a.Geld<lohn||(long)h.Geld+lohn>MaxGeld)return Fehl("geld");
   if(ArbeitFrei(h)<6)return Fehl("arbeit");
   Nehmen(a.Lager,"holz",holz,null);B("holz").Verbraucht+=holz;
   Nehmen(a.Lager,"eisen",eisen,null);B("eisen").Verbraucht+=eisen;
   a.Geld-=lohn;h.Geld+=lohn;h.Genutzt+=6;
   if(art=="karren")a.Karren++;else a.Stufe++;
   var o=Orte[a.Ort];o.Investiert=(int)Math.Min(100000000L,(long)o.Investiert+lohn+holz*Basis("holz")+eisen*Basis("eisen"));
   Meld(a.Ort,"investition",a.Id,"",lohn,art);return true;
 }
 public bool Gastmahl(string gast,string wirt){
   var g=Akt(gast);var w=Akt(wirt);
   if(g==null||w==null||g==w||g.Ort!=w.Ort||w.Art!=4)return Fehl("gasthaus");
   if(FreiMenge(w,"brot")<1)return Fehl("bestand");
   long preis=2L*Preis(g.Ort,"brot");var o=Orte[g.Ort];var h=Akt(o.Herrschaft);
   long steuer=h!=null&&h!=w?preis*o.Steuer/100:0;
   if(g.Geld<preis||(long)w.Geld+preis-steuer>MaxGeld||h!=null&&h!=g&&(long)h.Geld+steuer>MaxGeld)return Fehl("geld");
   Nehmen(w.Lager,"brot",1,null);B("brot").Verbraucht+=1;
   g.Geld-=(int)preis;w.Geld+=(int)(preis-steuer);if(steuer>0)h.Geld+=(int)steuer;
   g.Gegessen++;g.Hunger=0;
   if(g.Eigentuemer!=w.Eigentuemer)Umsatzbuchen(o,preis);return true;
 }

 // ---- Felder ----
 public int Saeen(string hof,int menge){
   var a=Akt(hof);
   if(a==null||a.Art!=1||menge<=0||menge>50){Grund="feld";return 0;}
   var o=Orte[a.Ort];
   if(o.Frost){Grund="frost";return 0;}
   if(ArbeitFrei(a)<2*menge){Grund="arbeit";return 0;}
   if(FreiMenge(a,"saatgut")<menge){Grund="saatgut";return 0;}
   Nehmen(a.Lager,"saatgut",menge,null);B("saatgut").Verbraucht+=menge;a.Genutzt+=2*menge;
   Felder.Add(new OwFeld{Id=++Folge,Hof=hof,Ort=a.Ort,Saat=menge,Tag=Tag});return Folge;
 }
 public bool FeldSchaden(int feld,int prozent,string ursache){
   for(int i=0;i<Felder.Count;i++)if(Felder[i].Id==feld&&Felder[i].Zustand==0&&prozent>0){
     var f=Felder[i];f.Schaden=Math.Min(100,f.Schaden+prozent);Meld(f.Ort,"feld_schaden",f.Hof,"getreide",f.Schaden,ursache);return true;
   }
   return Fehl("feld");
 }
 // Ertrag = Saat x Ertragsfaktor, gemindert um Schaden. -1 bei Ablehnung.
 public bool KannErnten(string hof,int feld){
   var a=Akt(hof);OwFeld f=null;
   for(int i=0;i<Felder.Count;i++)if(Felder[i].Id==feld)f=Felder[i];
   if(a==null||f==null||f.Hof!=hof||f.Zustand!=0){Grund="feld";return false;}
   if(Tag-f.Tag<ReifeTage){Grund="unreif";return false;}
   if(ArbeitFrei(a)<f.Saat){Grund="arbeit";return false;}
   int ertrag=f.Saat*Ertragsfaktor*(100-f.Schaden)/100;
   if((long)Summe(a,"getreide")+ertrag>MaxMenge){Grund="lager_voll";return false;}
   return true;
 }
 public int Ernten(string hof,int feld){
   if(!KannErnten(hof,feld))return -1;
   var a=Akt(hof);OwFeld f=null;foreach(var eintrag in Felder)if(eintrag.Id==feld){f=eintrag;break;}
   int ertrag=f.Saat*Ertragsfaktor*(100-f.Schaden)/100;
   a.Genutzt+=f.Saat;f.Zustand=1;
   if(ertrag>0){Fuegen(a.Lager,"getreide",Quelle(a),Tag,ertrag);B("getreide").Zugang+=ertrag;}
   Meld(f.Ort,"ernte",hof,"getreide",ertrag,ertrag==0?"Ernte verloren.":"Ernte eingebracht.");return ertrag;
 }

 // ---- Wetter, Sperren ----
 public bool Wetter(int ort,int wasser,int naesse,bool frost){
   var o=OrtDaten(ort);if(o==null)return Fehl("ort");
   o.Wasser=Math.Max(0,Math.Min(100,wasser));o.Naesse=Math.Max(0,Math.Min(100,naesse));
   if(o.Wasser<WasserMin)Meld(ort,"niedrigwasser","","",o.Wasser,"Mühlen stehen still.");
   if(o.Wasser>WasserMax)Meld(ort,"hochwasser","","",o.Wasser,"Mühlen stehen still.");
   if(frost&&!o.Frost)Meld(ort,"frost","","",0,"Frost im Ort.");
   o.Frost=frost;return true;
 }
 public bool RessourceSperren(int ort,string ware,int bisTakt,string grund){
   var o=OrtDaten(ort);if(o==null||!Bekannt(ware)||bisTakt<=Takt)return Fehl("sperre");
   o.Sperren.Add(new OwSperre{Ware=ware,Bis=bisTakt,Grund=grund??""});Meld(ort,"sperre","",ware,bisTakt-Takt,grund);return true;
 }
 public bool Gesperrt(int ort,string ware){
   var o=OrtDaten(ort);if(o==null)return false;
   for(int i=0;i<o.Sperren.Count;i++)if(o.Sperren[i].Ware==ware&&o.Sperren[i].Bis>Takt)return true;
   return false;
 }
 public List<string> Versperrt(int ort){
   var l=new List<string>();var o=OrtDaten(ort);if(o==null)return l;
   for(int i=0;i<o.Sperren.Count;i++)if(o.Sperren[i].Bis>Takt&&!l.Contains(o.Sperren[i].Ware))l.Add(o.Sperren[i].Ware);
   return l;
 }
 public bool StreckeSperren(int a,int b,bool gesperrt){
   var s=Strecke(a,b);if(s==null)return Fehl("strecke");
   s.Gesperrt=gesperrt;Meld(a,gesperrt?"strecke_gesperrt":"strecke_frei","","",s.Laenge,"Strecke zu "+Orte[b].Name);return true;
 }

 // ---- Lieferung: Anfrage reserviert, Abholen/Anliefern uebergibt an die echte Fahrt ----
 public OwFracht FrachtDaten(int id){for(int i=0;i<Fracht.Count;i++)if(Fracht[i].Id==id)return Fracht[i];return null;}
 public int Lieferanfrage(string kaeufer,int quellort,string ware,int menge){
   var k=Akt(kaeufer);var q=OrtDaten(quellort);
   Grund="";
   if(k==null||q==null||!Bekannt(ware)||menge<=0||menge>200||k.Ort==quellort){Grund="anfrage";return 0;}
   var s=Strecke(k.Ort,quellort);
   if(s==null){Grund="keine_strecke";return 0;}
   if(s.Gesperrt){Grund="gesperrt";return 0;}
   if(OrtFrei(k.Ort,ware)>=Richt(k.Ort,ware)){Grund="kein_mangel";return 0;}
   if(OrtFrei(quellort,ware)-Richt(quellort,ware)<menge){Grund="kein_ueberschuss";return 0;}
   OwAkteur v=null;OwAkteur t=null;
   for(int i=0;i<Akteure.Count;i++){
     var a=Akteure[i];if(a.Ort!=quellort)continue;
     bool handelbar=!a.Spieler&&a.Betrieb!="personenkonto"&&a.Betrieb!="weidelager"&&a.Betrieb!="baustelle"&&a.Betrieb!="siedlungslager";
     if(handelbar&&FreiMenge(a,ware)>=menge&&(v==null||FreiMenge(a,ware)>FreiMenge(v,ware)))v=a;
     if(a.Art==5&&a.Karren-a.KarrenBelegt>0&&t==null)t=a;
   }
   if(v==null){Grund="kein_verkaeufer";return 0;}
   if(t==null){Grund="kein_karren";return 0;}
   int preis=Preis(quellort,ware);int fahrt=s.Laenge*FahrtProLaenge;long gesamt=(long)preis*menge+fahrt;
   if(gesamt>MaxGeld||k.Geld<gesamt){Grund="geld";return 0;}
   k.Geld-=(int)gesamt;t.KarrenBelegt++;
   var f=new OwFracht{Id=++Folge,Quelle=quellort,Ziel=k.Ort,Menge=menge,Einzelpreis=preis,Fahrt=fahrt,Treuhand=(int)gesamt,
     Zustand=0,Takt=Takt,Verkaeufer=v.Id,Kaeufer=k.Id,Transport=t.Id,Ware=ware};
   Fracht.Add(f);v.Reserv.Add(new OwReserv{Id=f.Id,Ware=ware,Menge=menge});
   Meld(k.Ort,"lieferanfrage",k.Id,ware,menge,"Anfrage an "+q.Name);return f.Id;
 }
 void KarrenFrei(OwFracht f){var t=Akt(f.Transport);if(t!=null)t.KarrenBelegt=Math.Max(0,t.KarrenBelegt-1);}
 bool ReservAus(OwFracht f){
   var v=Akt(f.Verkaeufer);if(v==null)return false;
   for(int i=0;i<v.Reserv.Count;i++)if(v.Reserv[i].Id==f.Id){v.Reserv.RemoveAt(i);return true;}
   return false;
 }
 public bool FrachtStornieren(int id,string text){
   var f=FrachtDaten(id);if(f==null||f.Zustand!=0)return Fehl("fracht");
   ReservAus(f);var k=Akt(f.Kaeufer);k.Geld+=f.Treuhand;f.Treuhand=0;KarrenFrei(f);f.Zustand=4;
   Meld(f.Ziel,"lieferung_storniert",f.Kaeufer,f.Ware,f.Menge,text);return true;
 }
 // Uebergabe an die Fahrt: Ware verlaesst das Lager des Verkaeufers erst jetzt.
 public bool FrachtAbholen(int id){
   var f=FrachtDaten(id);if(f==null||f.Zustand!=0)return Fehl("fracht");
   var s=Strecke(f.Quelle,f.Ziel);if(s==null||s.Gesperrt)return Fehl("gesperrt");
   var v=Akt(f.Verkaeufer);
   if(!ReservAus(f)||Summe(v,f.Ware)<f.Menge){FrachtStornieren(id,"Reservierung verloren");return Fehl("reservierung");}
   Nehmen(v.Lager,f.Ware,f.Menge,f.Posten);f.Zustand=1;f.Takt=Takt;return true;
 }
 public bool FrachtAnliefern(int id){
   var f=FrachtDaten(id);if(f==null||f.Zustand!=1)return Fehl("fracht");
   var s=Strecke(f.Quelle,f.Ziel);if(s==null||s.Gesperrt)return Fehl("gesperrt");
   var v=Akt(f.Verkaeufer);var k=Akt(f.Kaeufer);var t=Akt(f.Transport);
   var o=Orte[f.Quelle];var h=Akt(o.Herrschaft);
   long wert=(long)f.Einzelpreis*f.Menge;long steuer=h!=null&&h!=v?wert*o.Steuer/100:0;
   if(f.Treuhand!=wert+f.Fahrt)return Fehl("treuhand");
   if((long)Summe(k,f.Ware)+f.Menge>MaxMenge)return Fehl("lager_voll");
   if((long)v.Geld+wert-steuer>MaxGeld||(long)t.Geld+f.Fahrt>MaxGeld||h!=null&&(long)h.Geld+steuer>MaxGeld)return Fehl("geld_voll");
   for(int i=0;i<f.Posten.Count;i++)Fuegen(k.Lager,f.Posten[i].Ware,f.Posten[i].Herkunft,f.Posten[i].Tag,f.Posten[i].Menge);
   f.Posten.Clear();
   v.Geld+=(int)(wert-steuer);if(steuer>0)h.Geld+=(int)steuer;t.Geld+=f.Fahrt;f.Treuhand=0;
   KarrenFrei(f);f.Zustand=2;
   if(k.Eigentuemer!=v.Eigentuemer){Umsatzbuchen(Orte[f.Quelle],wert);Umsatzbuchen(Orte[f.Ziel],wert);}
   Meld(f.Ziel,"lieferung_da",f.Kaeufer,f.Ware,f.Menge,"Lieferung aus "+o.Name+" angekommen.");return true;
 }
 // Teil- oder Totalverlust unterwegs (Wegelagerer, Unfall). Ware verschwindet im Waagebuch, Kaeufer erhaelt den Warenwert zurueck.
 public bool FrachtVerlust(int id,int menge){
   var f=FrachtDaten(id);if(f==null||f.Zustand!=1||menge<=0||menge>f.Menge)return Fehl("fracht");
   FrachtSchwund(f,menge,0);return true;
 }
 void FrachtSchwund(OwFracht f,int n,int art){
   Nehmen(f.Posten,f.Ware,n,null);
   var b=B(f.Ware);if(art==0)b.Verloren+=n;else b.Verdorben+=n;
   var k=Akt(f.Kaeufer);int erst=f.Einzelpreis*n;k.Geld+=erst;f.Treuhand-=erst;f.Menge-=n;
   Meld(f.Ziel,art==0?"lieferung_verlust":"lieferung_verdorben",f.Kaeufer,f.Ware,n,"Fracht verringert.");
   if(f.Menge<=0){var t=Akt(f.Transport);t.Geld+=f.Treuhand;f.Treuhand=0;KarrenFrei(f);f.Zustand=3;}
 }
 // Rueckkehr zur Versorgung: Ware geht in das Lager des Verkaeufers, Kaeufer bekommt den Warenwert, Fahrer die Fahrtkosten.
 public bool FrachtZurueck(int id){
   var f=FrachtDaten(id);if(f==null||f.Zustand!=1)return Fehl("fracht");
   var v=Akt(f.Verkaeufer);var k=Akt(f.Kaeufer);var t=Akt(f.Transport);
   for(int i=0;i<f.Posten.Count;i++)Fuegen(v.Lager,f.Posten[i].Ware,f.Posten[i].Herkunft,f.Posten[i].Tag,f.Posten[i].Menge);
   f.Posten.Clear();
   int erst=f.Einzelpreis*f.Menge;k.Geld+=erst;t.Geld+=f.Treuhand-erst;f.Treuhand=0;KarrenFrei(f);f.Zustand=5;
   Meld(f.Quelle,"lieferung_zurueck",f.Verkaeufer,f.Ware,f.Menge,"Fracht kehrt in den Ort zurueck.");return true;
 }

 // ---- Zeit: fester Schritt (eine Spielstunde), unabhaengig von Sichtweite und Bildrate ----
 // Liefert die ausgefuehrten Schritte. Pause, NaN, negative Werte tun nichts; Aufholen ist gedeckelt.
 public int Voranschreiten(float sekunden){
   if(Pausiert||float.IsNaN(sekunden)||sekunden<=0)return 0;
   if(sekunden>MaxAufholSchritte*SchrittSek)sekunden=MaxAufholSchritte*SchrittSek;
   float summe=Rest+sekunden;int n=(int)(summe/SchrittSek);Rest=summe-n*SchrittSek;
   if(Rest<0||Rest>=SchrittSek)Rest=0;
   if(n>MaxAufholSchritte)n=MaxAufholSchritte;
   for(int i=0;i<n;i++)Schritt();
   return n;
 }
 [NonSerialized] public Action<int> NachSchritt;
 void Schritt(){Takt++;if(Takt%StundenTag==0)Tagesablauf();NachSchritt?.Invoke(Takt);}
 void Tagesablauf(){
   for(int i=0;i<Akteure.Count;i++){Akteure[i].Genutzt=0;Akteure[i].Geliehen=0;}
   for(int i=0;i<Felder.Count;i++){
     var f=Felder[i];if(f.Zustand!=0)continue;
     var o=Orte[f.Ort];int add=0;string ur="";
     if(o.Frost&&Tag-f.Tag<ReifeTage){add=25;ur="frost";}
     else if(o.Naesse>=85){add=8;ur="naesse";}
     else if(o.Naesse<=10){add=5;ur="trockenheit";}
     if(add>0&&f.Schaden<100){f.Schaden=Math.Min(100,f.Schaden+add);Meld(f.Ort,"feld_schaden",f.Hof,"getreide",f.Schaden,ur);}
   }
   Verderb();
   for(int i=0;i<Akteure.Count;i++)if(Akteure[i].Art==0&&!Akteure[i].Spieler&&Akteure[i].Betrieb!="personenkonto"&&Akteure[i].Betrieb!="bedarfsmarkt")Versorgen(Akteure[i]);
   for(int i=0;i<Orte.Count;i++){
     var o=Orte[i];
     for(int j=o.Nachfrage.Count-1;j>=0;j--){o.Nachfrage[j].Menge-=Math.Max(1,o.Nachfrage[j].Menge/10);if(o.Nachfrage[j].Menge<=0)o.Nachfrage.RemoveAt(j);}
     for(int j=o.Sperren.Count-1;j>=0;j--)if(o.Sperren[j].Bis<=Takt)o.Sperren.RemoveAt(j);
     o.Umsatz=(int)Math.Min(100000000L,(long)o.Umsatz+Math.Min(o.UmsatzTag,TagesdeckelUmsatz));o.UmsatzTag=0;
   }
   for(int i=0;i<Fracht.Count;i++){
     var f=Fracht[i];
     if(f.Zustand==0&&Takt-f.Takt>=48)FrachtStornieren(f.Id,"Karren nicht abgeholt");
     else if(f.Zustand==1&&Takt-f.Takt>=168)FrachtSchwund(f,f.Menge,0);
   }
   for(int i=Felder.Count-1;i>=0;i--)if(Felder[i].Zustand==1&&Tag-Felder[i].Tag>30)Felder.RemoveAt(i);
   for(int i=Fracht.Count-1;i>=0;i--)if(Fracht[i].Zustand>1&&Tag-Fracht[i].Takt/StundenTag>30)Fracht.RemoveAt(i);
 }
 void Verderb(){
   int heute=Tag;
   for(int i=0;i<Akteure.Count;i++){
     var a=Akteure[i];var namen=new List<string>();
     for(int j=0;j<a.Lager.Count;j++)if(!namen.Contains(a.Lager[j].Ware))namen.Add(a.Lager[j].Ware);
     for(int n=0;n<namen.Count;n++){
       int h=Haltbar(namen[n]);if(h<=0)continue;
       int ab=0;for(int j=0;j<a.Lager.Count;j++)if(a.Lager[j].Ware==namen[n]&&heute-a.Lager[j].Tag>=h)ab+=a.Lager[j].Menge;
       int s=Math.Min(ab,FreiMenge(a,namen[n]));if(s<=0)continue;
       Nehmen(a.Lager,namen[n],s,null);B(namen[n]).Verdorben+=s;Meld(a.Ort,"verderb",a.Id,namen[n],s,"Ware verdorben.");
     }
   }
   for(int i=0;i<Fracht.Count;i++){
     var f=Fracht[i];if(f.Zustand!=1)continue;
     int h=Haltbar(f.Ware);if(h<=0)continue;
     int ab=0;for(int j=0;j<f.Posten.Count;j++)if(heute-f.Posten[j].Tag>=h)ab+=f.Posten[j].Menge;
     if(ab>0)FrachtSchwund(f,ab,1);
   }
 }
 // Haushalte kaufen zu denselben Regeln wie Spielende, essen dann; fehlendes Brot zaehlt als Hunger und Nachfrage.
 void Versorgen(OwAkteur a){
   // One existing household buys and consumes real local milk when the
   // pasture has actually supplied it; no purchase can overdraw its cash.
   if(a.Id=="dorf.haushalt"&&a.Ort==0&&WeideBelege!=null){
     bool weidemilch=false;foreach(var be in WeideBelege)if(be!=null&&be.zugang&&be.ware=="milch"){weidemilch=true;break;}
     if(weidemilch){var hof=Akt("dorf.hof");if(FreiMenge(a,"milch")==0&&hof!=null&&FreiMenge(hof,"milch")>0)Kaufen(a.Id,hof.Id,"milch",1);
       if(FreiMenge(a,"milch")>0){Nehmen(a.Lager,"milch",1,null);B("milch").Verbraucht++;}}
   }
   int need=a.Kopf;int hat=FreiMenge(a,"brot");
   if(hat<need*2){
     int want=need*2-hat;
     for(int i=0;i<Akteure.Count&&want>0;i++){
       var v=Akteure[i];if(v==a||v.Ort!=a.Ort||v.Art==0||v.Betrieb=="baustelle"||v.Betrieb=="weidelager"||v.Betrieb=="siedlungslager"||v.Betrieb=="schankstube")continue;
       int vf=FreiMenge(v,"brot");if(vf<=0)continue;
       int pr=Preis(a.Ort,"brot");int bez=pr>0?a.Geld/pr:0;
       int n=Math.Min(want,Math.Min(vf,bez));if(n<=0)continue;
       if(Kaufen(a.Id,v.Id,"brot",n))want-=n;
     }
     if(want>0)Nachfragen(a.Ort,"brot",want);
   }
   int ess=Math.Min(need,FreiMenge(a,"brot"));
   if(ess>0){Nehmen(a.Lager,"brot",ess,null);B("brot").Verbraucht+=ess;a.Gegessen+=ess;}
   if(ess<need){a.Hunger++;Meld(a.Ort,"hunger",a.Id,"brot",need-ess,"Zu wenig Brot im Haushalt.");}
   else a.Hunger=0;
 }
}
}
