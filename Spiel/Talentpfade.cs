using System;
using System.Collections.Generic;
namespace Aschflut {
// Drei Talentbäume (0 Seraphine/Glutzeichen, 1 Lyra/Himmelsleiter, 2 Aurelia/Raureif), rein rechnend, ohne UI.
// Gespeichert werden nur die Ränge je Knoten (int[Knotenzahl]); Punkte, Gültigkeit und Wirkung folgen aus hero+level.
// Beispiel Haken in Magie.cs:
//   var t=Spielstand-Ränge; float cd=Talentpfade.Abklingzeit(s.hero,Stufe,t,i,Pause(i));
//   fx.kosten[i]=Talentpfade.Kosten(s.hero,Stufe,t,i,basis); int mehr=Talentpfade.Nachtreffer(s.hero,Stufe,t,i);
//   Titel(i)=>Talentpfade.Titel(s.hero,Stufe,t,i,w.spells[i].title); Nachtreffer = zusätzliche Folgeeinschläge nach einem Treffer.
public static class Talentpfade {
 public enum Wirkart{Kraft,Radius,Abklingzeit,Kosten,Nachtreffer}
 public sealed class Wirkung{
   public readonly int Zauber;public readonly Wirkart Art;public readonly float Pro;
   public Wirkung(int zauber,Wirkart art,float pro){Zauber=zauber;Art=art;Pro=pro;}
 }
 public sealed class Knoten{
   public readonly string Name,Text;
   public readonly int Eltern,ElternRang,MaxRang,MinStufe,Aktion;
   public readonly Wirkung[] Wirkungen;
   public Knoten(string name,string text,int eltern,int elternRang,int maxRang,int minStufe,int aktion,Wirkung[] w){
     Name=name;Text=text;Eltern=eltern;ElternRang=elternRang;MaxRang=maxRang;MinStufe=minStufe;Aktion=aktion;Wirkungen=w;
   }
 }
 public const int Helden=3,Knotenzahl=8,MaxStufe=20,ErstePunktStufe=3,ErsterZauber=2,LetzterZauber=5;
 public const float MaxErmaessigung=.5f;
 public static readonly string[] Klassen={"Magie","Bogen","Krieger"},
   Baumnamen={"Glutzeichen","Jagdpfad","Wachtpfad"};
 static readonly Knoten[][] baeume=Bauen();

 static Wirkung W(int zauber,Wirkart art,float pro){return new Wirkung(zauber,art,pro);}
 static Knoten K(string name,string text,int eltern,int elternRang,int max,int minStufe,int aktion,params Wirkung[] w){
   return new Knoten(name,text,eltern,elternRang,max,minStufe,aktion,w);
 }
 static Knoten[][] Bauen(){
   return new[]{
     new[]{
       K("Zeichen der Glut","+4 % Kraft aller Spezialzauber (2..5) je Rang.",-1,0,2,3,-1,W(-1,Wirkart.Kraft,.04f)),
       K("Aschenspur","Zauber 3 reicht weiter: +8 % Radius je Rang.",0,1,2,5,-1,W(3,Wirkart.Radius,.08f)),
       K("Funkenhaut","Zauber 4 kostet weniger: -8 % Fokus je Rang.",0,1,2,5,-1,W(4,Wirkart.Kosten,.08f)),
       K("Zeichensturz","Aktion für Zauber 3: brennt ein Glutzeichen, 2 Nachtreffer-Einschläge, +12 % Radius.",1,2,1,9,3,
         W(3,Wirkart.Nachtreffer,2),W(3,Wirkart.Radius,.12f)),
       K("Erbe der Asche","Zauber 5 kehrt schneller wieder und trifft härter: -10 % Abklingzeit, +15 % Kraft je Rang.",1,2,2,9,-1,
         W(5,Wirkart.Abklingzeit,.1f),W(5,Wirkart.Kraft,.15f)),
       K("Aschenmantel","Aktion für Zauber 4: Schutz birst nach Treffern in eine Glutwelle, 1 Nachtreffer, +20 % Radius, -10 % Abklingzeit.",2,2,1,9,4,
         W(4,Wirkart.Nachtreffer,1),W(4,Wirkart.Radius,.2f),W(4,Wirkart.Abklingzeit,.1f)),
       K("Rußschleier","Zauber 2 kostet -8 % Fokus, Zauber 4 kehrt -6 % schneller wieder, je Rang.",2,1,2,11,-1,
         W(2,Wirkart.Kosten,.08f),W(4,Wirkart.Abklingzeit,.06f)),
       K("Phönixasche","Alle Spezialzauber: -10 % Abklingzeit, +8 % Kraft.",6,2,1,15,-1,
         W(-1,Wirkart.Abklingzeit,.1f),W(-1,Wirkart.Kraft,.08f))
     },
     new[]{
       K("Sehnenruhe","-3 % Abklingzeit aller Spezialzauber (2..5) je Rang.",-1,0,2,3,-1,W(-1,Wirkart.Abklingzeit,.03f)),
       K("Weitsicht","Zauber 5 reicht weiter: +7 % Radius je Rang.",0,1,2,5,-1,W(5,Wirkart.Radius,.07f)),
       K("Präzisionszug","Zauber 2 trifft härter: +6 % Kraft je Rang.",0,1,2,5,-1,W(2,Wirkart.Kraft,.06f)),
       K("Nachsetzende Salve","Pfeilregen: drei weitere gezielte Pfeile folgen, +10 % Treffbreite.",1,2,1,9,5,
         W(5,Wirkart.Nachtreffer,3),W(5,Wirkart.Radius,.1f)),
       K("Durchzug","Zauber 3 kostet -10 % Fokus und trifft +5 % härter je Rang.",1,2,2,9,-1,
         W(3,Wirkart.Kosten,.1f),W(3,Wirkart.Kraft,.05f)),
       K("Windsalve","Fächerpfeile: Windwelle am Ziel folgt, +18 % Wirkbreite, -8 % Abklingzeit.",2,2,1,9,2,
         W(2,Wirkart.Nachtreffer,1),W(2,Wirkart.Radius,.18f),W(2,Wirkart.Abklingzeit,.08f)),
       K("Windschutz","Zauber 4 reicht +8 % weiter und kehrt -5 % schneller wieder, je Rang.",2,1,2,11,-1,
         W(4,Wirkart.Radius,.08f),W(4,Wirkart.Abklingzeit,.05f)),
       K("Rückstoßsalve","Zauber 4: 1 Nachtreffer, -10 % Fokuskosten.",6,2,1,15,-1,
         W(4,Wirkart.Nachtreffer,1),W(4,Wirkart.Kosten,.1f))
     },
     new[]{
       K("Schwunghaltung","+5 % Kraft von Zauber 2 je Rang.",-1,0,2,3,-1,W(2,Wirkart.Kraft,.05f)),
       K("Kreisstand","Zauber 2 reicht weiter: +7 % Radius je Rang.",0,1,2,5,-1,W(2,Wirkart.Radius,.07f)),
       K("Schildriemen","Zauber 4 kostet weniger: -8 % Fokus je Rang.",0,1,2,5,-1,W(4,Wirkart.Kosten,.08f)),
       K("Nachstoß","Rundhieb: zwei weitere Wellen folgen, +15 % Reichweite, +10 % Kraft.",1,2,1,9,2,
         W(2,Wirkart.Nachtreffer,2),W(2,Wirkart.Radius,.15f),W(2,Wirkart.Kraft,.1f)),
       K("Durchhaltewillen","Zauber 5: -10 % Abklingzeit und +6 % Radius je Rang.",1,2,2,9,-1,
         W(5,Wirkart.Abklingzeit,.1f),W(5,Wirkart.Radius,.06f)),
       K("Fesselwall","Schildwall: Beim Block folgt eine verlangsamende Welle, +15 % Radius, -10 % Abklingzeit.",2,2,1,9,4,
         W(4,Wirkart.Nachtreffer,1),W(4,Wirkart.Radius,.15f),W(4,Wirkart.Abklingzeit,.1f)),
       K("Brechergriff","Zauber 3 reicht +8 % weiter und kostet -6 % Fokus, je Rang.",2,1,2,11,-1,
         W(3,Wirkart.Radius,.08f),W(3,Wirkart.Kosten,.06f)),
       K("Stand der Wacht","Alle Spezialzauber: +6 % Kraft, -8 % Abklingzeit.",6,2,1,15,-1,
         W(-1,Wirkart.Kraft,.06f),W(-1,Wirkart.Abklingzeit,.08f))
     }
   };
 }

 // Bäume der ersten drei Klassen; jeder weitere steht bei seiner Klasse in Klassentafel.
 internal static Knoten[] Grundbaum(int i){return baeume[i];}
 static Knoten[] B(int hero){
   if(hero>=0&&hero<Helden)return baeume[hero];
   if(!Vorhanden(hero))throw new ArgumentOutOfRangeException("hero","Talentpfade: Klasse "+hero+" unbekannt");
   var a=Klassentafel.Alle[Klasse(hero)];int weg=hero/Wegschritt;
   return weg>0&&a.Baeume!=null?a.Baeume[weg-1]:a.Baum;
 }
 static int Stufe(int level){return level<1?1:level>MaxStufe?MaxStufe:level;}
 static int Summe(int[] r){int s=0;for(int i=0;i<r.Length;i++)s+=r[i];return s;}
 static bool Voraussetzung(Knoten[] b,int[] r,int i,int level){
   return level>=b[i].MinStufe&&(b[i].Eltern<0||r[b[i].Eltern]>=b[i].ElternRang);
 }

 // Baumnummer = Klassennummer + Wegschritt * Weg (0 = Weg noch offen). Ränge gehören der Klasse, der Weg bestimmt nur, was sie bewirken.
 public const int Wegschritt=100;
 public static int Klasse(int baum){return baum%Wegschritt;}
 public static bool Vorhanden(int baum){return baum>=0&&Klasse(baum)<Klassentafel.Anzahl&&baum/Wegschritt<=3&&Klassentafel.Alle[Klasse(baum)].Fertig;}
 public static string Baumname(int baum){var a=Klassentafel.Alle[Klasse(baum)];int weg=baum/Wegschritt;return weg>0&&a.Baeume!=null?a.Baumnamen[weg-1]:a.Baumname;}
 // Damit Ränge beim Wegwechsel gültig bleiben, müssen alle Bäume einer Klasse gleich aufgebaut sein.
 public static bool GleicherAufbau(Knoten[] a,Knoten[] b){
   if(a==null||b==null||a.Length!=b.Length)return false;
   for(int i=0;i<a.Length;i++)if(a[i].Eltern!=b[i].Eltern||a[i].ElternRang!=b[i].ElternRang||a[i].MaxRang!=b[i].MaxRang||a[i].MinStufe!=b[i].MinStufe)return false;
   return true;
 }
 // Alle Knoten eines Baums (nicht verändern).
 public static Knoten[] Baum(int hero){return B(hero);}
 // Talentpunkte gesamt: ab Stufe 3 einer, danach alle zwei Stufen einer (Stufe 20 = 9).
 public static int Punkte(int level){
   level=Stufe(level);
   return level<ErstePunktStufe?0:(level-ErstePunktStufe)/2+1;
 }
 public static int Frei(int hero,int level,int[] vergebeneRaenge){
   return Punkte(level)-Summe(Normalisiere(hero,level,vergebeneRaenge));
 }
 // Repariert Altstand und manipulierte Ränge: fehlende/zu kurze Felder = 0, Rang in 0..Max, keine Knoten ohne
 // Eltern oder Mindeststufe, bei Punktüberschuss fallen zuerst die tiefsten Knoten weg. Eingabe bleibt unverändert.
 public static int[] Normalisiere(int hero,int level,int[] vergebeneRaenge){
   var b=B(hero);level=Stufe(level);
   var r=new int[b.Length];
   if(vergebeneRaenge!=null)
     for(int i=0;i<r.Length&&i<vergebeneRaenge.Length;i++)r[i]=Math.Max(0,Math.Min(b[i].MaxRang,vergebeneRaenge[i]));
   for(int i=0;i<r.Length;i++)if(r[i]>0&&!Voraussetzung(b,r,i,level))r[i]=0;
   int grenze=Punkte(level);
   for(int j=r.Length-1;j>=0&&Summe(r)>grenze;j--)
     while(r[j]>0&&Summe(r)>grenze)r[j]--;
   return r;
 }
 // Neuer Rangsatz mit einem Rang mehr, oder null (kein Punkt, Maximum, Stufe oder Eltern fehlen).
 public static int[] Investiere(int hero,int level,int[] vergebeneRaenge,int knoten){
   var b=B(hero);level=Stufe(level);
   var r=Normalisiere(hero,level,vergebeneRaenge);
   if(knoten<0||knoten>=b.Length||r[knoten]>=b[knoten].MaxRang||Summe(r)>=Punkte(level))return null;
   r[knoten]++;
   return Voraussetzung(b,r,knoten,level)?r:null;
 }
 // Neuer Rangsatz mit einem Rang weniger (Punkt kommt zurück), oder null, wenn ein Kindknoten ihn noch braucht.
 public static int[] Zurueck(int hero,int level,int[] vergebeneRaenge,int knoten){
   var b=B(hero);
   var r=Normalisiere(hero,level,vergebeneRaenge);
   if(knoten<0||knoten>=b.Length||r[knoten]<=0)return null;
   r[knoten]--;
   for(int i=0;i<b.Length;i++)if(b[i].Eltern==knoten&&r[i]>0&&r[knoten]<b[i].ElternRang)return null;
   return r;
 }
 public static int[] Zuruecksetzen(int hero){return new int[B(hero).Length];}

 static float Anteil(int hero,int level,int[] vergebeneRaenge,int zauber,Wirkart art){
   var b=B(hero);
   if(zauber<ErsterZauber||zauber>LetzterZauber)return 0;
   var r=Normalisiere(hero,level,vergebeneRaenge);float s=0;
   for(int i=0;i<b.Length;i++)if(r[i]>0)
     foreach(var w in b[i].Wirkungen)if(w.Art==art&&(w.Zauber==zauber||w.Zauber<0))s+=w.Pro*r[i];
   return s;
 }
 public static float Kraft(int hero,int level,int[] vergebeneRaenge,int zauber,float basis){
   return basis*(1+Anteil(hero,level,vergebeneRaenge,zauber,Wirkart.Kraft));
 }
 public static float Radius(int hero,int level,int[] vergebeneRaenge,int zauber,float basis){
   return basis*(1+Anteil(hero,level,vergebeneRaenge,zauber,Wirkart.Radius));
 }
 public static float Abklingzeit(int hero,int level,int[] vergebeneRaenge,int zauber,float basis){
   return basis*(1-Math.Min(MaxErmaessigung,Anteil(hero,level,vergebeneRaenge,zauber,Wirkart.Abklingzeit)));
 }
 public static float Kosten(int hero,int level,int[] vergebeneRaenge,int zauber,float basis){
   return basis*(1-Math.Min(MaxErmaessigung,Anteil(hero,level,vergebeneRaenge,zauber,Wirkart.Kosten)));
 }
 // Zusätzliche Folgeausführungen nach einem Treffer des Zaubers.
 public static int Nachtreffer(int hero,int level,int[] vergebeneRaenge,int zauber){
   return (int)Math.Floor(Anteil(hero,level,vergebeneRaenge,zauber,Wirkart.Nachtreffer)+1e-4);
 }
 // Aktiver Aktionsknoten, der Zauber 2..5 umgestaltet, sonst null.
 public static Knoten Aktion(int hero,int level,int[] vergebeneRaenge,int zauber){
   var b=B(hero);var r=Normalisiere(hero,level,vergebeneRaenge);
   for(int i=0;i<b.Length;i++)if(r[i]>0&&b[i].Aktion==zauber)return b[i];
   return null;
 }
 public static string Titel(int hero,int level,int[] vergebeneRaenge,int zauber,string basis){
   var a=Aktion(hero,level,vergebeneRaenge,zauber);
   return a!=null?a.Name:basis;
 }

 sealed class Lauf{
   public int N;
   public void Soll(bool ok,string text){N++;if(!ok)throw new InvalidOperationException("Talentpfade.Pruefen: "+text);}
 }
 static bool Gleich(int[] a,int[] b){
   if(a==null||b==null||a.Length!=b.Length)return false;
   for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
   return true;
 }
 static bool Nah(float a,float b){return Math.Abs(a-b)<1e-4f;}
 static int[] Erreiche(int hero,int level,int[] r,int k){
   var b=B(hero);var weg=new List<int>();
   for(int i=k;i>=0;i=b[i].Eltern)weg.Insert(0,i);
   for(int j=0;j<weg.Count;j++){
     int n=weg[j],soll=j==weg.Count-1?1:b[weg[j+1]].ElternRang;
     while(r!=null&&r[n]<soll)r=Investiere(hero,level,r,n);
   }
   return r;
 }
 static string Signatur(Knoten k){
   string s="";
   foreach(var w in k.Wirkungen)s+=w.Zauber+":"+w.Art+":"+w.Pro+";";
   return s;
 }
 static int Wurzelast(Knoten[] b,int i){
   while(b[i].Eltern>0)i=b[i].Eltern;
   return i;
 }

 public static string Pruefen(){
   var t=new Lauf();
   var namen=new HashSet<string>();
   t.Soll(Punkte(1)==0&&Punkte(2)==0&&Punkte(3)==1&&Punkte(4)==1&&Punkte(5)==2&&Punkte(10)==4&&Punkte(20)==9,"Punktekurve");
   t.Soll(Punkte(-4)==0&&Punkte(99)==9,"Stufe wird auf 1..20 begrenzt");
   bool ausnahme=false;
   try{Baum(99);}catch(ArgumentOutOfRangeException){ausnahme=true;}
   t.Soll(ausnahme,"unbekannte Heldin muss ArgumentOutOfRangeException werfen");
   int baumzahl=0;
   for(int platz=0;platz<Klassentafel.Anzahl*4;platz++){
     int pfad=platz/Klassentafel.Anzahl,h=platz%Klassentafel.Anzahl+Wegschritt*pfad;
     if(!Vorhanden(h))continue;var klasse=Klassentafel.Alle[Klasse(h)];if(klasse.Baeume==null?pfad>0:pfad==0)continue;baumzahl++;
     var b=Baum(h);string hn=klasse.Name+"/"+Baumname(h);
     t.Soll(b.Length==Knotenzahl,hn+": Knotenzahl");
     var kinder=new int[b.Length];int aktionen=0,verzweigt=0;var slots=new HashSet<int>();
     for(int i=0;i<b.Length;i++){
       var k=b[i];
       t.Soll(!string.IsNullOrEmpty(k.Name)&&!string.IsNullOrEmpty(k.Text)&&namen.Add(k.Name),hn+": Name/Text/Eindeutigkeit Knoten "+i);
       t.Soll(k.MaxRang>=1&&k.MinStufe>=ErstePunktStufe&&k.MinStufe<=MaxStufe&&k.Wirkungen.Length>0,hn+": Rang/Stufe/Wirkung Knoten "+i);
       t.Soll(i==0?k.Eltern==-1&&k.ElternRang==0:k.Eltern>=0&&k.Eltern<i&&k.ElternRang>=1&&k.ElternRang<=b[k.Eltern].MaxRang&&k.MinStufe>=b[k.Eltern].MinStufe,
         hn+": Elternbezug Knoten "+i);
       if(k.Eltern>=0)kinder[k.Eltern]++;
       foreach(var w in k.Wirkungen)
         t.Soll(w.Pro>0&&(w.Zauber==-1||w.Zauber>=ErsterZauber&&w.Zauber<=LetzterZauber),hn+": Wirkparameter Knoten "+i);
       if(k.Aktion>=0){
         aktionen++;
         t.Soll(k.Aktion>=ErsterZauber&&k.Aktion<=LetzterZauber&&slots.Add(k.Aktion),hn+": Aktionsslot "+i);
       }
     }
     for(int i=0;i<b.Length;i++)if(kinder[i]>=2)verzweigt++;
     t.Soll(aktionen==2&&slots.Count==2,hn+": genau zwei Aktionen in verschiedenen Slots");
     t.Soll(verzweigt>=2,hn+": mindestens zwei Verzweigungen");
     // Endpunkte: verschieden, in mindestens zwei Ästen, einzeln erreichbar, nie lose.
     var sig=new HashSet<string>();var aeste=new HashSet<int>();int blaetter=0;
     for(int i=0;i<b.Length;i++){
       if(kinder[i]>0)continue;
       blaetter++;sig.Add(Signatur(b[i]));aeste.Add(Wurzelast(b,i));
       var r=Erreiche(h,MaxStufe,new int[b.Length],i);
       t.Soll(r!=null&&r[i]==1,hn+": Endpunkt "+i+" auf Stufe 20 erreichbar");
       t.Soll(Frei(h,MaxStufe,r)>=0&&Erreiche(h,b[i].MinStufe-1,new int[b.Length],i)==null,hn+": Endpunkt "+i+" ohne Mindeststufe gesperrt");
     }
     t.Soll(blaetter>=3&&sig.Count==blaetter&&aeste.Count>=2,hn+": mehrere wirklich verschiedene Endpunkte");
     // Stufen 1, 3, 10, 20.
     var leer=new int[b.Length];
     for(int i=0;i<b.Length;i++)t.Soll(Investiere(h,1,leer,i)==null&&Investiere(h,2,leer,i)==null,hn+": Stufe 1/2 ohne Punkte, Knoten "+i);
     for(int i=1;i<b.Length;i++)t.Soll(Investiere(h,3,leer,i)==null,hn+": Stufe 3 nur Wurzel, Knoten "+i);
     var r3=Investiere(h,3,leer,0);
     t.Soll(r3!=null&&r3[0]==1&&Frei(h,3,r3)==0&&Investiere(h,3,r3,0)==null,hn+": Stufe 3 genau ein Punkt");
     var a10=Erreiche(h,10,leer,3);
     t.Soll(a10!=null&&Frei(h,10,a10)==0&&Investiere(h,10,a10,0)==null,hn+": Stufe 10 erster Aktionsknoten kostet alle 4 Punkte");
     t.Soll(Erreiche(h,10,a10,5)==null&&Erreiche(h,10,leer,7)==null,hn+": Stufe 10 keine Punktedopplung, Endknoten gesperrt");
     var a20=Erreiche(h,20,Erreiche(h,20,leer,3),5);
     t.Soll(a20!=null&&Frei(h,20,a20)==Punkte(20)-7,hn+": Stufe 20 beide Aktionen für 7 Punkte");
     var voll=new int[b.Length];for(int i=0;i<voll.Length;i++)voll[i]=b[i].MaxRang;
     int summeMax=Summe(voll);
     t.Soll(summeMax>Punkte(20)&&Summe(Normalisiere(h,20,voll))<=Punkte(20),hn+": Auswahlzwang, nicht alles erreichbar");
     // Rückerstattung.
     var weg=Erreiche(h,20,leer,3);
     t.Soll(Zurueck(h,20,weg,0)==null&&Zurueck(h,20,weg,1)==null,hn+": Eltern mit Kind nicht zurückgebbar");
     var ohne=Zurueck(h,20,weg,3);
     t.Soll(ohne!=null&&Frei(h,20,ohne)==Frei(h,20,weg)+1&&Gleich(Investiere(h,20,ohne,3),weg),hn+": Rückgabe umkehrbar");
     var zwei=Investiere(h,20,Investiere(h,20,Investiere(h,20,leer,0),0),1);
     t.Soll(zwei!=null&&Zurueck(h,20,zwei,0)!=null&&Zurueck(h,20,Zurueck(h,20,zwei,0),0)==null,hn+": Rang 2 der Wurzel teilweise zurückgebbar");
     t.Soll(Zurueck(h,20,leer,0)==null&&Zurueck(h,20,leer,-1)==null&&Zurueck(h,20,leer,99)==null,hn+": nichts Negatives zurückgeben");
     t.Soll(Investiere(h,20,leer,-1)==null&&Investiere(h,20,leer,99)==null,hn+": ungültiger Knoten");
     // Manipulation und Altstand.
     var kopie=(int[])weg.Clone();
     t.Soll(Gleich(Normalisiere(h,20,weg),weg)&&Gleich(weg,kopie),hn+": gültiger Stand bleibt, Eingabe unverändert");
     t.Soll(Summe(Normalisiere(h,1,weg))==0,hn+": Stufe 1 löscht Altstand");
     t.Soll(Summe(Normalisiere(h,8,weg))==3&&Normalisiere(h,8,weg)[3]==0,hn+": Stufenabfall entfernt Knoten über Stufe");
     var kaputt=new[]{99,99,99,99,99,99,99,99,99,99,99};
     var nk=Normalisiere(h,20,kaputt);
     bool gueltig=nk.Length==b.Length&&Summe(nk)==Punkte(20);
     for(int i=0;i<nk.Length;i++)gueltig=gueltig&&nk[i]>=0&&nk[i]<=b[i].MaxRang&&(nk[i]==0||Voraussetzung(b,nk,i,20));
     t.Soll(gueltig&&nk[0]==2&&nk[7]==0,hn+": überhöhte Ränge werden bereinigt");
     t.Soll(Summe(Normalisiere(h,20,new[]{-5,-1,3}))==0,hn+": negative Ränge und Kind ohne Eltern verfallen");
     var lose=new int[b.Length];lose[3]=1;lose[7]=1;
     t.Soll(Summe(Normalisiere(h,20,lose))==0,hn+": Knoten ohne Eltern verfallen");
     var viel=new int[b.Length];for(int i=0;i<viel.Length;i++)viel[i]=b[i].MaxRang;
     var nv=Normalisiere(h,9,viel);
     t.Soll(Summe(nv)==Punkte(9)&&nv[7]==0&&nv[6]==0,hn+": Punktüberschuss schneidet von unten");
     t.Soll(Summe(Normalisiere(h,20,null))==0&&Normalisiere(h,20,null).Length==b.Length,hn+": Altstand null");
     t.Soll(Gleich(Normalisiere(h,3,new[]{1}),r3),hn+": kurzer Altstand");
     t.Soll(Normalisiere(h,20,new int[40]).Length==b.Length,hn+": zu langer Altstand");
     // Wirkparameter.
     foreach(int z in new[]{0,1,2,3,4,5,6}){
       t.Soll(Nah(Kraft(h,20,null,z,3),3)&&Nah(Radius(h,20,null,z,3),3)&&Nah(Abklingzeit(h,20,null,z,3),3)&&Nah(Kosten(h,20,null,z,3),3)&&
         Nachtreffer(h,20,null,z)==0&&Aktion(h,20,null,z)==null&&Titel(h,20,null,z,"x")=="x",hn+": ohne Talente keine Wirkung, Zauber "+z);
     }
     int slotA=b[3].Aktion,slotB=b[5].Aktion;
     var wa=Erreiche(h,20,leer,3);
     t.Soll(Titel(h,20,wa,slotA,"x")==b[3].Name&&Titel(h,20,wa,slotB,"x")=="x"&&Aktion(h,20,wa,slotA)==b[3],hn+": Aktion benennt nur ihren Slot um");
     t.Soll(Titel(h,8,wa,slotA,"x")=="x",hn+": Aktion unter Stufe 9 wirkt nicht");
     int plus=0;foreach(var w in b[3].Wirkungen)if(w.Art==Wirkart.Nachtreffer)plus+=(int)w.Pro;
     t.Soll(Nachtreffer(h,20,wa,slotA)==plus&&plus>=1&&Radius(h,20,wa,slotA,2)>2,hn+": Nachtreffer und Radius der Aktion");
     t.Soll(Nah(Kraft(h,20,wa,0,2),2)&&Nah(Kraft(h,20,wa,1,2),2)&&Nah(Kraft(h,20,wa,6,2),2),hn+": Zauber 0, 1, 6 bleiben unberührt");
     var zeit=Normalisiere(h,20,voll);
     for(int z=ErsterZauber;z<=LetzterZauber;z++)
       t.Soll(Abklingzeit(h,20,zeit,z,10)>=10*(1-MaxErmaessigung)-1e-4f&&Kosten(h,20,zeit,z,10)>=10*(1-MaxErmaessigung)-1e-4f&&
         Abklingzeit(h,20,zeit,z,10)<=10&&Kosten(h,20,zeit,z,10)<=10,hn+": Ermäßigung begrenzt, Zauber "+z);
     t.Soll(Nah(Abklingzeit(h,20,wa,slotA,0),0)&&Nah(Kosten(h,20,wa,slotA,0),0),hn+": Basis 0 bleibt 0");
   }
   // Wirkung einzelner Knoten, damit jede Wirkart im Bestand belegt ist.
   var art=new HashSet<Wirkart>();
   for(int h=0;h<Helden;h++)foreach(var k in Baum(h))foreach(var w in k.Wirkungen)art.Add(w.Art);
   t.Soll(art.Count==5,"alle Wirkarten (Kraft, Radius, Abklingzeit, Kosten, Nachtreffer) belegt");
   t.Soll(namen.Count==baumzahl*Knotenzahl,"alle Knotennamen heldinnenübergreifend verschieden");
   return "Talentpfade ok: "+baumzahl+" Bäume, "+Knotenzahl+" Knoten, "+t.N+" Regeln";
 }
}
}
