using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Körperreaktion auf einen Treffer: Richtung, Höhe (Kopf, Rumpf, Beine), Gewicht des Treffers
// und Erschöpfung bestimmen die Haltung. Die Feuerquelle liegt bei Alarm.cs (D06).
// Die Zeit läuft nur mit dt; bei dt=0 (Pause) bleibt die Haltung stehen.
public sealed partial class Spielerin {
 Vector3 stossRichtung;
 float stossSchwere,stossHoehe,stossSeit=-1,stossDauer,muede,muedeZiel;
 bool stossGetaktet;
 struct Reaktionswinkel {
   public Vector3 becken,unten,oben,hals,kopf,links,rechts;
 }
 Reaktionswinkel vorher;
 float Gleichgewicht=>stossSeit<0?0:stossSchwere*(1-Glatt(.1f,stossDauer,stossSeit));
 public float Muede=>muede;
 public bool Taumelt=>stossSeit>=0;
 // Tempofaktor aus dem laufenden Stoß: schwerer und müder bremst stärker, klingt in Sekunden auf 1 ab; ohne Treffer genau 1.
 public float StossTempo=>stossSeit<0?1:Clamp(1-.4f*stossSchwere*(1-Glatt(.1f,stossDauer,stossSeit))*(1+.5f*muede),.5f,1);
 static float Glatt(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
 // quelle: Richtung vom Körper zur Quelle im Figurenraum; anteil: Schaden/Höchstleben; hoehe: Trefferhöhe in Metern.
 public void Getroffen(Vector3 quelle,float anteil,float hoehe,float restAnteil){
   // Nur den additiven Anteil merken. Die Grundpose, die Erschöpfung
   // und die Gelenkstellung des nächsten Bildes bleiben unabhängig.
   vorher=AktuelleReaktion();
   quelle.y=0;
   if(quelle.sqrMagnitude<.000001f)quelle=Vector3.forward;
   float schwere=Clamp01(anteil/.25f);
   float ermuedung=1-Clamp01(restAnteil);
   // Ein laufender Treffer wird nicht abgeschwächt: der stärkere Anteil bleibt.
   float rest=Gleichgewicht;
   stossRichtung=quelle.normalized;stossHoehe=hoehe;
   stossSchwere=Max(schwere,rest);
   // Ein neuer Treffer verkürzt die noch laufende Erholung nicht.
   float offen=stossSeit<0?0:Max(0,stossDauer-stossSeit);
   // Ausdauer (muede aus EigeneKraft) verlängert die Erholung zusätzlich zum Leben; ohne Müdigkeit unverändert.
   stossDauer=Max(.3f+.5f*stossSchwere+.55f*ermuedung+.3f*muede,offen);
   stossSeit=0;
 }
 // Reisetakt (Fahrt.Reisetick, Sekunden): führt Stoßzeit und Müdigkeit bildratenunabhängig und liefert den Tempofaktor.
 // kraft: Müdigkeit aus der eigenen Kraft (Erschoepfung) der Figur, 0..1. Ab dem ersten Aufruf zählt die Stoßzeit nur noch hier.
 public float StossFuehren(float dt,float kraft){
   stossGetaktet=true;
   if(dt>0){
     if(stossSeit>=0){
       stossSeit+=Min(dt,.16f);
       if(stossSeit>stossDauer)stossSeit=-1;
     }
     // Die sich ändernde Stoßlast hier im selben Takt auswerten. Sonst
     // hält ein 30-Hz-Bild den alten Gleichgewichtswert zwei Takte lang.
     muede=MoveTowards(muede,Max(Max(muedeZiel,.3f*Gleichgewicht),Clamp01(kraft)),Min(dt,.16f)*.45f);
   }
   return StossTempo;
 }
 // Wenig Leben heißt müde: die Haltung sinkt langsam ein, ohne dass ein Treffer nötig ist.
 public void Ermuedet(float restAnteil,float dt,float belastung=0){
   // Ausdauer (Anstrengung) und Gleichgewicht (laufender Stoß) tragen zur Müdigkeit bei, nicht nur das Leben.
   muedeZiel=Max(Glatt(.6f,.12f,Clamp01(restAnteil)),.5f*Clamp01(belastung));
   if(dt<=0||stossGetaktet)return;
   muede=MoveTowards(muede,Max(muedeZiel,.3f*Gleichgewicht),Min(dt,.16f)*.45f);
 }
 // Neue Figur nach dem Laden: die Haltung startet beim gespeicherten Kraftwert statt bei 0 und läuft nicht erst in Sekunden dorthin.
 public void MuedeUebernehmen(float kraft){muede=Clamp01(kraft);}
 public void TrefferZuruecksetzen(){stossSeit=-1;stossSchwere=0;muede=muedeZiel=0;vorher=default;}
 internal void Trefferhaltung(float dt){
   // Ohne Reisetakt (Atelier, Probe) läuft die Stoßzeit hier; mit Reisetakt führt StossFuehren sie.
   if(!stossGetaktet&&stossSeit>=0&&dt>0){
     stossSeit+=Min(dt,.16f);
     if(stossSeit>stossDauer)stossSeit=-1;
   }
   var r=rig;
   void Drehe(string kn,float x,float y,float z)=>r.DreheUm(r.mass.nr[kn],Quaternion.Euler(x,y,z));
   if(muede>0){
     float m=muede;
     Drehe("spine_01",3.2f*m,0,0);Drehe("spine_03",2.4f*m,0,0);
     Drehe("neck_01",2.5f*m,0,0);Drehe("head",-1.2f*m,0,0);
     Drehe("clavicle_l",0,0,2*m);Drehe("clavicle_r",0,0,-2*m);
   }
   if(stossSeit<0)return;
   var d=AktuelleReaktion();
   void Anteil(string kn,Vector3 winkel)=>Drehe(kn,winkel.x,winkel.y,winkel.z);
   Anteil("pelvis",d.becken);
   Anteil("spine_01",d.unten);
   Anteil("spine_03",d.oben);
   Anteil("neck_01",d.hals);
   Anteil("head",d.kopf);
   Anteil("clavicle_l",d.links);
   Anteil("clavicle_r",d.rechts);
 }
 Reaktionswinkel AktuelleReaktion(){
   if(stossSeit<0)return default;
   float t=stossSeit;
   float ein=Glatt(0,.06f,t);
   float huell=ein*(1-Glatt(.1f,stossDauer,t));
   float k=huell*(.35f+.65f*stossSchwere)*(1+.5f*muede);
   float kopf=Glatt(1.2f,1.5f,stossHoehe),bein=1-Glatt(.7f,1f,stossHoehe),rumpf=Max(0,1-kopf-bein);
   // Vorn (z>0) wirft nach hinten, von hinten nach vorn; die Seite kippt und dreht gegenläufig.
   float vor=-stossRichtung.z,seit=stossRichtung.x;
   // seit>0: Quelle auf +x. Positive Z-Drehung neigt den Kopf nach -x, also weg von der Quelle.
   // Einen Folgetreffer vom erreichten Winkel aus in 60 ms annehmen.
   // Das neue Gewicht enthält bereits den Anstieg „ein“.
   Vector3 Mische(Vector3 alt,float x,float y,float z)=>alt*(1-ein)+new Vector3(x,y,z);
   return new Reaktionswinkel{
    becken=Mische(vorher.becken,vor*(2+5*stossSchwere)*bein*k,seit*2*bein*k,seit*3*bein*k),
    unten=Mische(vorher.unten,vor*(4*rumpf+2*bein)*k,seit*3*rumpf*k,seit*3.5f*rumpf*k),
    oben=Mische(vorher.oben,vor*(5*rumpf+2*kopf)*k,seit*4*rumpf*k,seit*2.5f*(rumpf+kopf)*k),
    hals=Mische(vorher.hals,vor*(3+4*kopf)*k,seit*3*kopf*k,seit*2*kopf*k),
    kopf=Mische(vorher.kopf,vor*(4+7*kopf)*k,seit*5*kopf*k,seit*3*kopf*k),
    links=Mische(vorher.links,0,0,(-3-3*stossSchwere)*rumpf*k),
    rechts=Mische(vorher.rechts,0,0,(3+3*stossSchwere)*rumpf*k)
   };
 }
}
}
