using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Z57.1 · Einweisung durch die Wache. Sieben kurze Lektionen, jede einzeln überspringbar und wiederholbar.
// Eine Lektion gilt erst als erledigt, wenn der Spieler die Handlung wirklich ausgeführt hat.
public sealed partial class Chronik {
 // Bits 0-6: Lektion erledigt. Bit 8: Angebot der Wache beantwortet. Fehlt in Altständen (0).
 public int einweisung;
}
public sealed class Einweisung {
 public const int Anzahl=7,Entschieden=1<<8,Alle=(1<<Anzahl)-1;
 public static readonly string[] Namen={"Kamera","Bewegung","Ansprechen","Kampf","Sammeln","Karte","Hilfe"};
 public int lektion=-1;           // laufende Lektion, -1 = keine
 public bool einzeln;             // nur diese Lektion wiederholen
 public float fertigSeit=-1;
 float drehung,strecke;
 float winkelAlt;Vector2 ortAlt;
 int gespraecheAlt,signalAlt,habeAlt,spruengeAlt;
 bool a,b;
 public static bool Angebot(Chronik s)=>(s.einweisung&Entschieden)==0;
 public static bool Erledigt(Chronik s,int i)=>(s.einweisung>>i&1)!=0;
 public bool Laeuft=>lektion>=0;
 // Teilziele für die Anzeige: erstes und zweites Häkchen.
 public bool Erstes=>a;public bool Zweites=>b;
 // Wer schon länger unterwegs ist, wird nicht mehr gefragt; nachholen geht jederzeit über die Hilfe.
 public static void Altstand(Chronik s){if(Angebot(s)&&(s.level>1||s.spielzeit>600))s.einweisung|=Entschieden;}
 static int Habe(Fahrt f){
   int n=f.s.besitz.Count+f.s.folge;foreach(int v in f.s.vorrat)n+=v;
   foreach(bool o in f.k.offen)if(o)n++;return n;
 }
 public void Beginne(Fahrt f,int nr,bool nurDiese,float winkel){
   f.s.einweisung|=Entschieden;f.geaendert=true;einzeln=nurDiese;Setze(f,nr,winkel);
 }
 void Setze(Fahrt f,int nr,float winkel){
   lektion=nr>=Anzahl?-1:nr;fertigSeit=-1;a=b=false;drehung=strecke=0;
   winkelAlt=winkel;ortAlt=f.p.ort;gespraecheAlt=f.VesperGespraeche;signalAlt=f.p.signal;
   habeAlt=Habe(f);spruengeAlt=f.Sprung.anzahl;
 }
 // Lektion auslassen, ohne sie als erledigt zu zählen.
 public void Weiter(Fahrt f,float winkel){
   if(lektion<0)return;
   int n=lektion+1;while(!einzeln&&n<Anzahl&&Erledigt(f.s,n))n++;
   Setze(f,einzeln?Anzahl:n,winkel);
 }
 public void Ablehnen(Fahrt f){f.s.einweisung|=Entschieden;f.geaendert=true;lektion=-1;}
 public void Takt(Fahrt f,float dt,float winkel,bool andereSicht,bool karte,bool zielGewaehlt,bool hilfe){
   if(lektion<0)return;
   if(fertigSeit>=0){fertigSeit+=dt;if(fertigSeit>=1.6f)Weiter(f,winkel);return;}
   float weg=Vector2.Distance(ortAlt,f.p.ort);
   if(weg<1)strecke+=weg; // Eine Rückkehr zur Zuflucht ist keine Laufstrecke.
   ortAlt=f.p.ort;
   drehung+=Abs(Fahrt.Abstand(winkelAlt,winkel));winkelAlt=winkel;
   switch(lektion){
     case 0:a|=drehung>.8f;b|=andereSicht;break;
     case 1:a|=strecke>6;b|=f.Sprung.anzahl!=spruengeAlt;break;
     case 2:a=b=f.VesperGespraeche!=gespraecheAlt;break;
     case 3:a|=f.p.signal!=signalAlt;b|=f.p.schub>0;break;
     case 4:a=b=Habe(f)>habeAlt;break;
     case 5:a|=karte;b|=karte&&zielGewaehlt||f.route.Count>0&&a;break;
     default:a=b=hilfe;break;
   }
   if(a&&b){fertigSeit=0;f.s.einweisung|=1<<lektion;f.geaendert=true;}
 }
}
public partial class Fahrt {
 internal int VesperGespraeche;
 internal readonly Einweisung Einweisung=new Einweisung();
}
}
