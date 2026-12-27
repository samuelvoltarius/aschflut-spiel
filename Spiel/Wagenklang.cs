using UnityEngine;
namespace Aschflut {
// Lesbare Werte für den Klang am Wagen (O127). Hier entsteht kein Ton: Wer klingen lässt, liest Ablauf.HaendlerWagen und Ablauf.Baukarren.
public enum Wagenboden{Erde,Schlamm,Stein,Holz,Schnee,Eis,Wasser}
public sealed class Wagenlage {
 public const float Leergewicht=280,JeStueck=35,Halbmesser=.42f;
 // Aktiv heißt: Der Wagen ist im Bild und alle Werte gelten für dieses Bild.
 public bool Aktiv{get;internal set;}
 public Vector3 Ort{get;private set;}
 // Index 0 links, 1 rechts, in Fahrtrichtung gesehen.
 public readonly Vector3[] Rad=new Vector3[2];
 // Abgerollter Weg in m, mit Vorzeichen (rückwärts negativ), und Drehung in rad/s. Bei einem Sprung an einen anderen Ort läuft nichts weiter.
 public readonly float[] Rollweg=new float[2],Drehung=new float[2];
 public readonly Wagenboden[] Boden=new Wagenboden[2];
 // Nässe 0 bis 1 unter jedem Rad, auch auf Stein.
 public readonly float[] Naesse=new float[2];
 public float Tempo{get;private set;} // m/s
 public float Schub{get;private set;} // m/s², geglättet: über 0 Anfahren, unter 0 Bremsen
 public float Masse{get;private set;} // kg mit Fracht
 public int Stueck{get;private set;}
 public float Last=>Mathf.Clamp01(Stueck/12f);
 // Zähler statt Schalter: Wer nur jedes zweite Bild liest, verpasst nichts. Neuer Wert ungleich altem Wert heißt: ist passiert.
 public int Angefahren{get;private set;} public int Gebremst{get;private set;} public int Gehalten{get;private set;}
 public bool Radbruch{get;private set;} public bool Festgefahren{get;private set;} public bool Umgekippt{get;private set;}
 // Zugtier: hinten links, hinten rechts, vorn links, vorn rechts. Aufgesetzt zählt jeden Hufschlag.
 public bool Zugtier{get;private set;}
 public readonly bool[] HufAmBoden=new bool[4];public readonly Vector3[] Huf=new Vector3[4];public readonly int[] Aufgesetzt=new int[4];public readonly Wagenboden[] HufBoden=new Wagenboden[4];
 float bodenZeit,schubAlt;bool rollt,bremst,tierAlt;

 internal void Aus(){Aktiv=false;Tempo=Schub=0;Drehung[0]=Drehung[1]=0;rollt=bremst=tierAlt=false;bodenZeit=0;Zugtier=false;}
 internal void Lies(Fahrt f,Handelskarren w,int stueck,float tempo,bool radbruch,bool fest,bool kippt,float dt){
  bool neu=!Aktiv;Aktiv=true;Ort=(w.RadLinks+w.RadRechts)*.5f;Stueck=Mathf.Max(0,stueck);Masse=Leergewicht+JeStueck*Stueck;Radbruch=radbruch;Festgefahren=fest;Umgekippt=kippt;
  // Lokal -x ist in Fahrtrichtung rechts, siehe Handelskarren.Ansatz.
  Rad[0]=w.RadRechts;Rad[1]=w.RadLinks;
  for(int i=0;i<2;i++){float weg=w.Rollweg(1-i),d=weg-Rollweg[i];Rollweg[i]=weg;Drehung[i]=neu||dt<=0?0:d/(Halbmesser*dt);}
  bodenZeit-=dt;if(neu||bodenZeit<=0){bodenZeit=.1f;for(int i=0;i<2;i++)Boden[i]=Untergrund(f,Rad[i],out Naesse[i]);}
  if(neu||dt<=0){Tempo=tempo;Schub=schubAlt=0;rollt=tempo>.05f;return;}
  float roh=Mathf.Clamp((tempo-Tempo)/dt,-6,6);Schub=schubAlt=Mathf.Lerp(schubAlt,roh,1-Mathf.Exp(-dt*8));Tempo=tempo;
  if(!rollt&&tempo>.12f){rollt=true;Angefahren++;}else if(rollt&&tempo<.03f){rollt=false;Gehalten++;}
  if(!bremst&&Schub<-.35f&&tempo>.03f){bremst=true;Gebremst++;}else if(bremst&&Schub>-.1f)bremst=false;
 }
 internal void LiesTier(Fahrt f,Jagdtier tier,float tempo){
  Zugtier=tier!=null;if(tier==null){tierAlt=false;return;}
  for(int i=0;i<4;i++){bool unten=tier.SohleStuetzt(i);Huf[i]=tier.Huf(i).position;
   if(unten&&!HufAmBoden[i]&&tierAlt&&tempo>.05f){Aufgesetzt[i]++;HufBoden[i]=Untergrund(f,Huf[i],out _);}HufAmBoden[i]=unten;}
  tierAlt=true;
 }
 static Wagenboden Untergrund(Fahrt f,Vector3 welt,out float nass){
  var q=new Vector2(welt.x,-welt.z);var b=f.WagenBoden!=null?f.WagenBoden(q):Vector4.zero;nass=Mathf.Clamp01(Mathf.Max(b.y,b.z));
  if(f.BrueckeTraegt(q)||f.WegFlick(q))return Wagenboden.Holz;
  if(f.WagenTiefe!=null&&f.WagenTiefe(q)>20){nass=1;return Wagenboden.Wasser;}
  if(b.w>.4f)return Wagenboden.Eis;if(b.x>.25f)return Wagenboden.Schnee;
  if(f.WagenFestboden!=null&&f.WagenFestboden(q))return Wagenboden.Stein;
  return b.y>.55f||b.z>.2f?Wagenboden.Schlamm:Wagenboden.Erde;
 }
}
public partial class Ablauf {
 public Wagenlage HaendlerWagen{get;private set;}=new Wagenlage();
 public Wagenlage Baukarren{get;private set;}=new Wagenlage();
 float baukarrenWeg;
 void HaendlerWagenLesen(Fahrt f,Handelsroute r,bool sichtbar,float dt){
  if(!sichtbar||handelskarren==null){if(HaendlerWagen.Aktiv)HaendlerWagen.Aus();return;}
  bool kippt=r!=null&&r.KarrenBergung>0;HaendlerWagen.Lies(f,handelskarren,f.HandelsFrachtMenge(r),r?.Tempo??0,r!=null&&r.Panne==1,r!=null&&r.Festgefahren,kippt,dt);
  HaendlerWagen.LiesTier(f,r!=null&&f.Markt.zugtier&&zugBild!=null&&zugBild.ort.gameObject.activeSelf?zugBild:null,r?.Tempo??0);
 }
 // Der Baukarren kennt kein eigenes Tempo, es folgt aus dem zurückgelegten Weg.
 void BaukarrenLesen(Fahrt f,Hausbau h,bool sichtbar,float dt){
  if(!sichtbar||baukarren==null){if(Baukarren.Aktiv)Baukarren.Aus();return;}
  float weg=h.fracht.strecke,tempo=Baukarren.Aktiv&&dt>0?Mathf.Clamp((weg-baukarrenWeg)/dt,0,3):0;baukarrenWeg=weg;
  Baukarren.Lies(f,baukarren,h.fracht.holz+h.fracht.stein,tempo,false,false,false,dt);
 }
}
}
