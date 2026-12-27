using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// D43: Sichtbare Weidetiere der Reiseszene, gebunden an den echten Bestand
// (Wirtschaft.weide.Tiere) und an das echte Gelaende. Die Anzeige liest nur:
// Bestand, Takt/Stunde, Bewuchs, Wetter und Wirtschaftsplaetze. Sie schreibt
// weder in die Weidewirtschaft noch in die Ortswirtschaft und hat keine eigene
// Simulationsuhr; Animationszeit ist f.K.zeit, Bewegung laeuft mit dem Frame-dt.
public sealed class Weideanzeige : IDisposable {
 public const float SichtRadius=40f;
 public const float SichtHysterese=2.5f;
 public const float BauAbstand=.55f;
 public const float WirtAbstand=2.2f;

 sealed class Eintrag {
  public int Id,ArtRoh,Variante,Runde,Fehlversuche,Gesundheit=100,Muedigkeit=20;
  public Weideart Art;
  public Vector2 Pos,Ziel;
  public float Richtung,Tempo,BildTempo,ZustandZeit;
  public Weidezustand Zustand;
  public bool Sichtbar,Ausgefallen;
 }

 readonly Fahrt f;
 Weidetiere tiere;
 readonly Dictionary<int,Eintrag> eintraege=new Dictionary<int,Eintrag>();
 readonly List<int> entfernen=new List<int>();
 readonly Func<Vector2,float> boden;
 Weidewirtschaft letzteWeide;
 Vector2 letzteMitte;
 bool beendet,spielerBekannt;
 Vector2 letzterSpieler;

 public int Anzahl{get{return eintraege.Count;}}
 public int AnzeigeBestand{get{return eintraege.Count;}}
 public int Sichtbare{get;private set;}
 public int NichtPlatziert{get;private set;}
 public int Fluchten{get;private set;}
 public bool Entsorgt{get{return beendet;}}
 public Weidetiere Darstellung{get{return tiere;}}

 public Weideanzeige(Fahrt fahrt,Transform eltern=null){
  if(fahrt==null)throw new ArgumentNullException("fahrt");
  f=fahrt;
  tiere=new Weidetiere(eltern);
  boden=q=>f.g!=null?f.g.Hoehe(q):0f;
 }

 static bool IstZahl(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}
 public static float BereichRadius(Weidewirtschaft w,int anzahl){
  int flaeche=w!=null?Max(1,w.Flaeche):1;
  return Clamp(2.4f+Sqrt(flaeche)*1.1f+Min(2.5f,anzahl*.05f),3f,9f);
 }
 static float Radius(Weideart art){return art==Weideart.Kuh?.50f:.28f;}
 static float GehTempo(Eintrag e,float zeit){
  float h=Streu(e.Id,e.Runde*53+7);
  if(e.Art==Weideart.Kuh)return (.52f+.26f*h)*(e.Muedigkeit>=70?.78f:1f);
  return (.43f+.22f*h)*(e.Muedigkeit>=70?.78f:1f);
 }
 static float FluchtTempo(Weideart art){return art==Weideart.Kuh?2.8f:2.2f;}
 static float GrasDauer(Eintrag e,float h){return e.Art==Weideart.Kuh?5f+4.5f*h:2.8f+3.2f*h;}
 static float GehDauer(Eintrag e,float h){return e.Art==Weideart.Kuh?2.4f+1.8f*h:1.8f+1.5f*h;}
 static float RuheDauer(Eintrag e,float h){return e.Art==Weideart.Kuh?2.6f+2f*h:1.8f+1.5f*h;}
 static float Streu(int id,int salz){
  unchecked{
   uint h=(uint)id*2654435761u+(uint)salz*2246822519u+0x9E3779B9u;
   h^=h>>15;h*=2246822519u;h^=h>>13;h*=3266489917u;h^=h>>16;
   return (h&0xFFFFFFu)*(1f/16777216f);
  }
 }

 public bool Enthaelt(int id){return eintraege.ContainsKey(id);}
 public bool IstSichtbar(int id){Eintrag e;return eintraege.TryGetValue(id,out e)&&e.Sichtbar;}
 public Weideart ArtVon(int id){Eintrag e;return eintraege.TryGetValue(id,out e)?e.Art:Weideart.Kuh;}
 public bool Position(int id,out Vector2 pos,out Weidezustand zustand,out float tempo){
  Eintrag e;pos=default;zustand=Weidezustand.Stehen;tempo=0f;
  if(beendet||!eintraege.TryGetValue(id,out e))return false;
  pos=e.Pos;zustand=e.Zustand;tempo=(e.Zustand==Weidezustand.Gehen||e.Zustand==Weidezustand.Flucht)?e.BildTempo:0f;
  return true;
 }
 public bool HufMessung(int id,Vector3[] hufer,float[] abstand,Func<Vector2,float> bodenUeber=null){
  if(beendet||tiere==null)return false;
  return tiere.HufMessung(id,hufer,abstand,bodenUeber??boden);
 }

 // Sucht eine freie, trockene Mitte in Kartenkoordinaten (fuer Pruefung/Anbindung).
 public static bool FreieWeideMitte(Gebiet g,Vector2 wunsch,float radius,out Vector2 mitte){
  mitte=wunsch;if(g==null)return false;
  for(int ring=0;ring<=160;ring++){
   int schritte=ring==0?1:Max(8,ring*6);
   for(int j=0;j<schritte;j++){
    float a=2f*PI*(j+ring*.37f)/schritte;
    Vector2 q=wunsch+new Vector2(Sin(a),Cos(a))*(ring*.5f);
    if(g.Frei(q,radius,true,false)&&Wasserreise.Tiefe(g,q)<=.04f){mitte=q;return true;}
   }
  }
  return false;
 }

 public void Dispose(){
  if(beendet)return;
  beendet=true;
  eintraege.Clear();entfernen.Clear();
  Sichtbare=0;NichtPlatziert=0;
  if(tiere!=null){tiere.Dispose();tiere=null;}
  letzteWeide=null;letzteMitte=default;spielerBekannt=false;letzterSpieler=default;
 }

 bool AbstandOk(Vector2 q,float r){
  if(f.g==null)return false;
  var w=f.Wirtschaft;
  if(w!=null&&w.x!=null&&w.z!=null){
   int n=Min(w.x.Length,w.z.Length);
   for(int i=0;i<n;i++){Vector2 p=new Vector2(w.x[i],w.z[i]);float a=r+WirtAbstand;if((q-p).sqrMagnitude<a*a)return false;}
  }
  if(f.g.siedlungsbauten!=null)foreach(var b in f.g.siedlungsbauten){
   if(b==null)continue;
   float a=r+Siedlungen.BauRadius(b.art)+BauAbstand;
   if((q-b.P).sqrMagnitude<a*a)return false;
  }
  return true;
 }
 bool ZielFrei(Vector2 q,float r){
  if(f.g==null||!IstZahl(q.x)||!IstZahl(q.y))return false;
  if(!f.g.Frei(q,r,f.Offen,false)||!f.WeideGefahrlos(q,r+1.5f))return false;
  foreach(var weg in f.g.roads)if(weg.Breite(q)>-(r+1.5f))return false;
  if(letzteWeide!=null&&(q-letzteMitte).sqrMagnitude>Pow(BereichRadius(letzteWeide,letzteWeide.Tiere.Count)+1f,2))return false;
  if(Wasserreise.Tiefe(f.g,q)>.04f)return false;
  if(!AbstandOk(q,r))return false;
  return true;
 }
 bool NahAnAnderem(Vector2 q,int id,float min){
  foreach(var a in eintraege.Values){
   if(a.Id==id)continue;
   if((a.Pos-q).sqrMagnitude<min*min)return true;
  }
  return false;
 }
 bool FindePos(int id,Vector2 mitte,float bereich,float r,out Vector2 pos){
  pos=default;Vector2 erste=default;bool hatErste=false;
  for(int k=0;k<96;k++){
   float a=Streu(id,101+k*17)*2f*PI;
   float u=Streu(id,211+k*23);
   float rad=k<56?bereich*(.12f+.88f*Sqrt(u)):bereich+(k-56)*.55f*(.4f+.6f*u);
   Vector2 q=mitte+new Vector2(Sin(a),Cos(a))*rad;
   if(!ZielFrei(q,r))continue;
   if(!hatErste){erste=q;hatErste=true;}
   if(!NahAnAnderem(q,id,r*1.5f)){pos=q;return true;}
  }
  if(hatErste){pos=erste;return true;}
  Vector2 nah=f.g.Nahe(mitte,r,f.Offen,mitte,80);
  if(ZielFrei(nah,r)){pos=nah;return true;}
  return false;
 }
 bool NeuesZiel(Eintrag e,Vector2 mitte,float bereich){
  Vector2 erste=default;bool hatErste=false;
  int basis=e.Runde*97+e.Id*13;
  for(int k=0;k<28;k++){
   float a=Streu(e.Id,basis+k*29)*2f*PI;
   float u=Streu(e.Id,basis+k*31+7);
   float rad=bereich*Sqrt(u)*.95f;
   Vector2 q=mitte+new Vector2(Sin(a),Cos(a))*rad;
   if(!ZielFrei(q,Radius(e.Art)))continue;
   if(!hatErste){erste=q;hatErste=true;}
   float minAb=e.Art==Weideart.Kuh?1.15f:.65f;
   if((q-e.Pos).sqrMagnitude>=minAb*minAb&&!NahAnAnderem(q,e.Id,Radius(e.Art)*.9f)){e.Ziel=q;e.Fehlversuche=0;return true;}
  }
  if(hatErste){e.Ziel=erste;e.Fehlversuche=0;return true;}
  return false;
 }
 void EntferneEintrag(int id){
  Eintrag e;if(!eintraege.TryGetValue(id,out e))return;
  if(tiere!=null){try{tiere.Entferne(id);}catch(ObjectDisposedException){}}
  eintraege.Remove(id);
 }
 void EntferneAlle(){
  if(eintraege.Count>0){
   entfernen.Clear();foreach(var id in eintraege.Keys)entfernen.Add(id);
   for(int i=0;i<entfernen.Count;i++)EntferneEintrag(entfernen[i]);
   entfernen.Clear();
  }
  Sichtbare=0;NichtPlatziert=0;
 }
 void ErzeugeEintrag(WdTier t,Weideart art,int artRoh,Weidewirtschaft w,float zeit,Vector2 mitte){
  float r=Radius(art);
  float bereich=BereichRadius(w,Max(1,eintraege.Count+1));
  Vector2 pos;
  if(!t.PositionGesetzt){NichtPlatziert++;return;}pos=new Vector2(t.posX,t.posZ);
  var e=new Eintrag{Id=t.Id,Art=art,ArtRoh=artRoh,Variante=Weidetiere.VarianteFuer(t.Id,art),Pos=pos,Ziel=pos,
   Richtung=t.PositionGesetzt?t.posRichtung:Streu(t.Id,3)*2f*PI,Ausgefallen=t.Ausgefallen,Gesundheit=t.Gesundheit,Muedigkeit=t.Muedigkeit,
   Zustand=Weidezustand.Stehen,ZustandZeit=0f,Runde=0,Fehlversuche=0};
  if(tiere.Enthaelt(e.Id))tiere.Entferne(e.Id);
  if(!tiere.Stelle(e.Id,art,e.Variante,pos,e.Richtung,zeit,0f,Weidezustand.Stehen,boden)){NichtPlatziert++;return;}
  tiere.Sichtbar(e.Id,false);
  eintraege[e.Id]=e;
 }
 void Synchronisiere(Weidewirtschaft w,float zeit,Vector2 mitte){
  if(!object.ReferenceEquals(letzteWeide,w)||(letzteMitte-mitte).sqrMagnitude>.25f){
   EntferneAlle();letzteWeide=w;letzteMitte=mitte;
  }
  NichtPlatziert=0;
  var soll=new HashSet<int>();
  if(w.Tiere!=null){
   for(int i=0;i<w.Tiere.Count;i++){
    var t=w.Tiere[i];if(t==null||t.Id<=0||t.Art<0||t.Art>1)continue;
    if(!soll.Add(t.Id))continue;
    Weideart art=t.Art==1?Weideart.Kuh:Weideart.Schaf;
    Eintrag e;
    if(eintraege.TryGetValue(t.Id,out e)){
     if(e.ArtRoh!=t.Art){EntferneEintrag(t.Id);e=null;}
     else{
       e.Ausgefallen=t.Ausgefallen;e.Gesundheit=t.Gesundheit;e.Muedigkeit=t.Muedigkeit;
       // Eine geänderte Ortsmeldung gilt auch nach dem Ausblenden oder während einer Bindung.
       // Dieselben Toleranzen wie in WeideTierPositionMelden verhindern Eigenkorrekturen.
       var ort=new Vector2(t.posX,t.posZ);
       if(t.PositionGesetzt&&IstZahl(ort.x)&&IstZahl(ort.y)&&IstZahl(t.posRichtung)&&
          ((e.Pos-ort).sqrMagnitude>.000001f||Abs(t.posRichtung-e.Richtung)>.001f)){
         e.Pos=e.Ziel=ort;e.Richtung=t.posRichtung;e.Fehlversuche=0;
         e.Zustand=Weidezustand.Stehen;e.Tempo=e.BildTempo=e.ZustandZeit=0f;
         tiere.Aktualisiere(e.Id,ort,e.Richtung,zeit,0f,e.Zustand,boden);
       }
      }
    }
    if(e==null)ErzeugeEintrag(t,art,t.Art,w,zeit,mitte);
   }
  }
  entfernen.Clear();
  foreach(var kv in eintraege)if(!soll.Contains(kv.Key))entfernen.Add(kv.Key);
  for(int i=0;i<entfernen.Count;i++)EntferneEintrag(entfernen[i]);
  entfernen.Clear();
 }

 void WaehleZustand(Eintrag e,Weidewirtschaft w,bool darfGrasen,Vector2 mitte,float bereich,float nass){
  float h=Streu(e.Id,e.Runde*37+11);
  Weidezustand vor=e.Zustand;
  if(darfGrasen){
   if(vor==Weidezustand.Grasen){
    if(h<.86f&&NeuesZiel(e,mitte,bereich)){e.Zustand=Weidezustand.Gehen;e.Tempo=GehTempo(e,0f);e.ZustandZeit=GehDauer(e,h);}
    else if(h<.96f){e.Zustand=Weidezustand.Ruhen;e.Tempo=0f;e.ZustandZeit=RuheDauer(e,h);}
    else{e.Zustand=Weidezustand.Grasen;e.Tempo=0f;e.ZustandZeit=GrasDauer(e,h);}
   }else if(vor==Weidezustand.Gehen||vor==Weidezustand.Stehen){
    if(h<.9f){e.Zustand=Weidezustand.Grasen;e.Tempo=0f;e.ZustandZeit=GrasDauer(e,h);}
    else if(NeuesZiel(e,mitte,bereich)){e.Zustand=Weidezustand.Gehen;e.Tempo=GehTempo(e,0f);e.ZustandZeit=GehDauer(e,h);}
    else{e.Zustand=Weidezustand.Grasen;e.Tempo=0f;e.ZustandZeit=GrasDauer(e,h);}
   }else{
    if(h<.58f){e.Zustand=Weidezustand.Grasen;e.Tempo=0f;e.ZustandZeit=GrasDauer(e,h);}
    else if(NeuesZiel(e,mitte,bereich)){e.Zustand=Weidezustand.Gehen;e.Tempo=GehTempo(e,0f);e.ZustandZeit=GehDauer(e,h);}
    else{e.Zustand=Weidezustand.Grasen;e.Tempo=0f;e.ZustandZeit=GrasDauer(e,h);}
   }
  }else{
   if(h<.55f&&NeuesZiel(e,mitte,bereich)){e.Zustand=Weidezustand.Gehen;e.Tempo=GehTempo(e,0f)*.75f;e.ZustandZeit=GehDauer(e,h);}
   else{e.Zustand=Weidezustand.Stehen;e.Tempo=0f;e.ZustandZeit=1.5f+2f*h;}
  }
  if(e.Zustand==Weidezustand.Gehen)e.Tempo*=(nass>=.55f ? .86f : 1f);
  e.Runde++;e.Fehlversuche=0;
 }

 // Dichtes Rudel: je Nachbar in Reichweite gestuft langsamer, nie unter 46 % (kein Stillstand).
 float RudelFaktor(Eintrag e){
  int n=0;
  foreach(var a in eintraege.Values){
   if(a.Id==e.Id)continue;
   float reich=(Radius(e.Art)+Radius(a.Art))*2.5f;
   if((a.Pos-e.Pos).sqrMagnitude<reich*reich)n++;
  }
  return 1f-.18f*Min(n,3);
 }
 // Einzelabstand auch bei Flucht und Rückkehr: ein Schritt darf einem Nachbarn nicht näher kommen
 // als die Summe der Körperradien; wer bereits enger steht, darf nur weiter weg treten.
 Vector2 Trenne(Eintrag e,Vector2 neu){
  foreach(var a in eintraege.Values){
   if(a.Id==e.Id)continue;
   float min=Radius(e.Art)+Radius(a.Art);
   Vector2 v=neu-a.Pos;float dist=v.magnitude;
   float vorher=(e.Pos-a.Pos).magnitude;
   if(dist>=min||dist>=vorher)continue;
   if(vorher<min)return e.Pos; // Bestehende Überdeckung nicht durch einen Sprung auflösen.
   Vector2 richt=dist>.0001f?v/dist:Fahrt.Richtung(Streu(e.Id,a.Id)*2f*PI);
   neu=a.Pos+richt*min;
  }
  return neu;
 }

 bool Bewege(Eintrag e,float dt,float tempo,float r,bool flucht){
  Vector2 d=e.Ziel-e.Pos;float l=d.magnitude;
  if(l<.0004f)return false;
  tempo*=RudelFaktor(e);
  float schritt=Min(l,tempo*dt);
  if(!(schritt>0f))return false;
  Vector2 dir=d/l;
  Vector2 neu=Trenne(e,f.g.Gehe(e.Pos,dir*schritt,r,f.Offen,false));
  int pruefungen=Max(1,CeilToInt(Vector2.Distance(e.Pos,neu)/.15f));for(int j=1;j<=pruefungen;j++)if(!ZielFrei(Vector2.Lerp(e.Pos,neu,(float)j/pruefungen),r))return false;
  float moved=(neu-e.Pos).magnitude;
  if(moved<.00005f)return false;
  float zielWinkel=Fahrt.Winkel(dir);
  float diff=Fahrt.Abstand(e.Richtung,zielWinkel);
  float max=dt*((flucht||tempo>1.5f)?7f:3.2f);
  float neuWinkel=e.Richtung+Clamp(diff,-max,max);
  // Dieselbe Körperachse und Breite wie in PlatzFiguren, auch beim Umdrehen.
  bool kuh=e.Art==Weideart.Kuh;
  bool Belegt(float winkel)=>f.PlatzVorFuss(e.Pos,neu,kuh?.35f:.28f,kuh?1.5f:.95f,
     Fahrt.Richtung(winkel),kuh?.54f:.29f);
  if(Belegt(e.Richtung)||neuWinkel!=e.Richtung&&Belegt(neuWinkel))return false;
  e.Pos=neu;e.Richtung=neuWinkel;
  // Das Solltempo bleibt für den nächsten Schritt erhalten. RudelFaktor gilt pro Schritt einmal.
  e.BildTempo=moved/dt;e.Fehlversuche=0;
  return true;
 }

 // Lebende Jagdtiere vertreiben Schafe und Kühe ebenso wie eine rennende Heldin.
 bool GegnerNah(Eintrag e,out Vector2 ort){
  ort=default;if(f.k?.gegner==null)return false;
  foreach(var m in f.k.gegner)if(m.hp>0&&(m.ort-e.Pos).sqrMagnitude<16f&&SpielerNah(e,m.ort,9f)){ort=m.ort;return true;}
  return false;
 }

 bool SpielerNah(Eintrag e,Vector2 spieler,float spielerTempo){
  float r=e.Art==Weideart.Kuh?3.2f:2.6f;
  float d=(e.Pos-spieler).magnitude;
  if(d>r)return false;
  bool angst=spielerTempo>.55f||d<1.25f;
  if(!angst&&f.k!=null&&f.k.gefahr>0f)angst=d<r*1.2f;
  if(!angst)return false;
  if(e.Zustand==Weidezustand.Flucht&&e.ZustandZeit>0f)return true;
  Vector2 weg=e.Pos-spieler;
  if(weg.sqrMagnitude<.0001f)weg=Fahrt.Richtung(Streu(e.Id,e.Runde+7)*2f*PI);
  weg.Normalize();
  e.Ziel=e.Pos+weg*(e.Art==Weideart.Kuh?3.5f:3.0f);
  float radius=Radius(e.Art);
  Vector2 kandidat=f.g.Nahe(e.Ziel,radius,f.Offen,e.Pos,12);
  if(ZielFrei(kandidat,radius))e.Ziel=kandidat;
  e.Zustand=Weidezustand.Flucht;e.Tempo=FluchtTempo(e.Art);e.ZustandZeit=1.3f+Streu(e.Id,19+e.Runde)*1f;e.Fehlversuche=0;
  Fluchten++;
  return true;
 }

 void Simuliere(Eintrag e,float dt,float zeit,Weidewirtschaft w,bool licht,bool futter,bool frost,bool sturm,float nass,Vector2 spieler,float spielerTempo,Vector2 mitte,float bereich){
  float r=Radius(e.Art);
  if(e.Ausgefallen||e.Gesundheit<=30){e.Zustand=Weidezustand.Ruhen;e.Tempo=0f;return;}
  if(sturm||frost||!licht){
   Weidezustand wz=(!licht||frost)?Weidezustand.Ruhen:Weidezustand.Stehen;
   if(e.Zustand!=wz){e.Zustand=wz;e.Tempo=0f;e.ZustandZeit=RuheDauer(e,Streu(e.Id,e.Runde*17+3));}
   else e.ZustandZeit-=dt;
   e.Tempo=0f;return;
  }
  var schreck=spieler;
  if(SpielerNah(e,spieler,spielerTempo)||GegnerNah(e,out schreck)){
   if(e.Zustand==Weidezustand.Flucht&&e.ZustandZeit>0f){
    e.ZustandZeit-=dt;
    if(e.ZustandZeit>0f&&Bewege(e,dt,FluchtTempo(e.Art),r,true))return;
    if(e.ZustandZeit>0f){e.Runde++;if(NeuesZiel(e,mitte,bereich)&&e.Ziel!=e.Pos){Vector2 weg=e.Pos-schreck;weg.Normalize();e.Ziel=e.Pos+weg*2f;}}
    e.Zustand=Weidezustand.Stehen;e.Tempo=0f;e.ZustandZeit=0f;
   }
  }
  if(e.Zustand==Weidezustand.Flucht){
   e.ZustandZeit-=dt;
   if(e.ZustandZeit>0f&&Bewege(e,dt,FluchtTempo(e.Art),r,true))return;
   e.Zustand=Weidezustand.Stehen;e.Tempo=0f;e.ZustandZeit=0f;
  }
  if(e.Zustand==Weidezustand.Pause){e.Zustand=Weidezustand.Stehen;e.ZustandZeit=0f;e.Tempo=0f;}
  if(!futter){
   if(e.Zustand!=Weidezustand.Gehen&&e.Zustand!=Weidezustand.Stehen){e.Zustand=Weidezustand.Gehen;e.ZustandZeit=0f;}
   if(e.Zustand==Weidezustand.Gehen){
    if(e.ZustandZeit<=0f){
     if(NeuesZiel(e,mitte,bereich)){e.Tempo=GehTempo(e,zeit)*.75f*(nass>=.55f ? .86f : 1f);e.ZustandZeit=GehDauer(e,Streu(e.Id,e.Runde*7+1));e.Runde++;}
     else{e.Zustand=Weidezustand.Stehen;e.Tempo=0f;e.ZustandZeit=1.5f;}
    }
    if(e.Zustand==Weidezustand.Gehen){
     if(Bewege(e,dt,e.Tempo,r,false)){
      e.ZustandZeit-=dt;
      if(e.ZustandZeit<=0f||(e.Pos-e.Ziel).sqrMagnitude<.04f){e.Zustand=Weidezustand.Stehen;e.Tempo=0f;e.ZustandZeit=1.5f+2f*Streu(e.Id,e.Runde*11+5);}
     }else{
      e.Fehlversuche++;e.Runde++;
      if(e.Fehlversuche>2||!NeuesZiel(e,mitte,bereich)){e.Zustand=Weidezustand.Stehen;e.Tempo=0f;e.ZustandZeit=1.5f;}
     }
    }else e.ZustandZeit-=dt;
   }else e.ZustandZeit-=dt;
   if(e.Zustand==Weidezustand.Stehen){e.Tempo=0f;if(e.ZustandZeit<=0f){e.Zustand=Weidezustand.Gehen;e.ZustandZeit=0f;}}
   return;
  }
  if(e.ZustandZeit<=0f)WaehleZustand(e,w,true,mitte,bereich,nass);
  switch(e.Zustand){
   case Weidezustand.Ruhen:
   case Weidezustand.Stehen:
    e.Tempo=0f;e.ZustandZeit-=dt;
    if(e.ZustandZeit<=0f)WaehleZustand(e,w,true,mitte,bereich,nass);
    break;
   case Weidezustand.Grasen:
    e.Tempo=0f;e.ZustandZeit-=dt;
    if(e.ZustandZeit<=0f)WaehleZustand(e,w,true,mitte,bereich,nass);
    break;
   case Weidezustand.Gehen:
    if(e.ZustandZeit<=0f||(e.Pos-e.Ziel).sqrMagnitude<.04f){
     e.Zustand=Weidezustand.Grasen;e.Tempo=0f;e.Runde++;e.ZustandZeit=GrasDauer(e,Streu(e.Id,e.Runde*41+13));
     break;
    }
    if(Bewege(e,dt,e.Tempo,r,false))e.ZustandZeit-=dt;
    else{
     e.Fehlversuche++;e.Runde++;
     if(e.Fehlversuche>2||!NeuesZiel(e,mitte,bereich)){e.Zustand=Weidezustand.Grasen;e.Tempo=0f;e.ZustandZeit=GrasDauer(e,Streu(e.Id,e.Runde*41+13));}
    }
    break;
   default:
    WaehleZustand(e,w,true,mitte,bereich,nass);break;
  }
 }

 public void Tick(float dt){
  float zeit=f.k!=null?f.k.Bild:0f;
  Vector2 beob=f.p!=null?f.p.ort:Vector2.zero;
  Tick(dt,zeit,beob,0f,float.NaN);
 }
 public void Tick(float dt,float zeit,Vector2 beobachter,float bodenNass=0f,float temperatur=float.NaN){
  if(beendet)return;
  var weide=f.WirtschaftWeide;
  if(f.g==null||!f.g.Bruch||weide==null||string.IsNullOrEmpty(weide.Name)){
   EntferneAlle();letzteWeide=null;spielerBekannt=false;return;
  }
  if(!IstZahl(zeit))zeit=0f;
  Vector2 mitte=new Vector2(weide.X,weide.Z);
  if(!IstZahl(mitte.x)||!IstZahl(mitte.y)){EntferneAlle();return;}
  if(!IstZahl(beobachter.x)||!IstZahl(beobachter.y))beobachter=mitte;
  Vector2 spieler=f.p!=null?f.p.ort:beobachter;
  if(!IstZahl(spieler.x)||!IstZahl(spieler.y))spieler=mitte;
  f.WeideTierStandorte();Synchronisiere(weide,zeit,mitte);
  if(eintraege.Count==0){Sichtbare=0;spielerBekannt=true;letzterSpieler=spieler;return;}
  var ort=f.Wirtschaft!=null&&f.Wirtschaft.buch!=null?f.Wirtschaft.buch.OrtDaten(0):null;
  int naesse=ort!=null?Max(ort.Naesse,weide.Naesse):weide.Naesse;
  bool frost=(ort!=null&&ort.Frost)||weide.Frost;
  if(!IstZahl(bodenNass))bodenNass=0f;bodenNass=Clamp01(bodenNass);
  bool sturm=naesse>=85||bodenNass>=.9f;
  if(!IstZahl(temperatur))temperatur=10f;
  if(temperatur<-.67f)frost=true;
  bool licht=Weidewirtschaft.Tageslicht(weide.Stunde24);
  bool futter=weide.BewuchsT>(long)weide.Flaeche*Weidewirtschaft.BodenJeFlaeche;
  bool pausiert=weide.Pausiert;
  float bereich=BereichRadius(weide,eintraege.Count);
  float sichtGesamt=SichtRadius+bereich+SichtHysterese;
  bool bereichSichtbar=(beobachter-mitte).sqrMagnitude<=sichtGesamt*sichtGesamt;
  bool dtOk=dt>0f&&!float.IsInfinity(dt)&&!float.IsNaN(dt);
  float spielerTempo=0f;
  if(dtOk&&spielerBekannt){
   float l=(spieler-letzterSpieler).magnitude;
   spielerTempo=l/dt;
   if(spielerTempo>25f)spielerTempo=25f;
  }
  letzterSpieler=spieler;spielerBekannt=true;
  int sicht=0;
  foreach(var e in eintraege.Values){
   float grenze=e.Sichtbar?SichtRadius+SichtHysterese:SichtRadius;
   bool soll=bereichSichtbar&&(e.Pos-beobachter).sqrMagnitude<=grenze*grenze;
   if(soll!=e.Sichtbar){
    if(!tiere.Sichtbar(e.Id,soll))continue;
    e.Sichtbar=soll;
   }
   if(!e.Sichtbar)continue;
   sicht++;
   if(pausiert){
    e.Zustand=Weidezustand.Pause;e.Tempo=0f;
    tiere.Aktualisiere(e.Id,e.Pos,e.Richtung,zeit,0f,Weidezustand.Pause,boden);
    continue;
   }
   if(!dtOk)continue;
   if(f.WeideTierGebunden(e.Id)){e.Zustand=Weidezustand.Stehen;e.Tempo=0;tiere.Aktualisiere(e.Id,e.Pos,e.Richtung,zeit,0,Weidezustand.Stehen,boden);continue;}
   e.BildTempo=0f;
   Simuliere(e,dt,zeit,weide,licht,futter,frost,sturm,bodenNass,spieler,spielerTempo,mitte,bereich);
   f.WeideTierPositionMelden(e.Id,e.Pos,e.Richtung);
   float tempoDarstellung=(e.Zustand==Weidezustand.Gehen||e.Zustand==Weidezustand.Flucht)?e.BildTempo:0f;
   tiere.Aktualisiere(e.Id,e.Pos,e.Richtung,zeit,tempoDarstellung,e.Zustand,boden);
  }
  Sichtbare=sicht;
 }
}
}
