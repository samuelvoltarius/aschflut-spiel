using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Körpersprache im Abenteuer: Neigung in Kurven und beim Anlaufen, unregelmäßiger Ruheatem.
// Reine Darstellung auf der Heldenwurzel, ohne Einfluss auf Kollision, Spielstand oder Sprung.
public partial class Ablauf {
 public const float KippMax=4.5f,NickMax=3.2f;
 float kippRoll,kippNick,kippWinkel,kippTempo,atemPhase;
 bool kippBekannt;
 public float KippRoll=>kippRoll;
 public float KippNick=>kippNick;
 // Zielneigung aus Drehgeschwindigkeit (Kurve), Tempo und Kampfaktion; weich nachgeführt (Trägheit des Oberkörpers).
 public void KippFuehren(float dt,float winkel,float tempo,bool kampf){
    if(dt<=0)return;
    float rate=kippBekannt?DeltaAngle(kippWinkel,winkel)/dt:0;
    float beschl=kippBekannt?Clamp((tempo-kippTempo)/dt,-6f,6f):0;
    float dTempo=kippBekannt?tempo-kippTempo:0;
    kippWinkel=winkel;kippTempo=tempo;kippBekannt=true;
    float roll=Clamp(-rate*.035f,-KippMax,KippMax)*Clamp01(tempo*1.4f+(kampf?.5f:0));
    // Anlauf lehnt kurz weiter vor, Bremsen lehnt zurück; im Beharren bleibt es bei der Temponeigung.
    float nick=NickMax*Clamp01(tempo)*(kampf?1.25f:1f)+Clamp(beschl*.4f,-1.2f,.8f);
    nick=Clamp(nick,-1.2f,NickMax*(kampf?1.25f:1f));
    float k=1-Exp(-dt*7);
    kippRoll=Lerp(kippRoll,roll,k);
    kippNick=Lerp(kippNick,nick,k);
    AbfangFuehren(dt,Min(0,dTempo));
    StandFuehren(dt,kampf?0:1-Clamp01(tempo*4f));
 }
 // Abfangen am Ende des Laufens: Bremsen regt den Oberkörper einmal kurz an, er schwingt gedämpft (ca. 2,4 Hz, nach rund 0,6 s ruhig) aus.
 // Der Impuls folgt der Tempoänderung selbst (Summe der Δtempo, nicht Δtempo/dt) und ist damit bildratenunabhängig; die Feder läuft
 // in Teilschritten von höchstens 1/240 s. Wirkt nur auf den Oberkörper (Skelett.oberkoerperNick), nie auf Wurzel oder Füße; kein Dauerschaukeln.
 public const float AbfangMax=.6f;
 float abfang,abfangRate;
 public float Abfangen=>abfang;
 void AbfangFuehren(float dt,float bremse){
    const float omega=15.08f,daempfung=.4f*2*omega;
    // Lange Bilder: kein Impuls, die Feder klingt mit gedeckeltem dt ab.
    if(dt<=.1f)abfangRate+=7f*Clamp(bremse,-1f,0f);
    dt=Min(dt,.1f);
    int n=Clamp(CeilToInt(dt*240),1,24);float h=dt/n;
    for(int i=0;i<n;i++){
       abfangRate+=(-omega*omega*abfang-daempfung*abfangRate)*h;
       abfang=Clamp(abfang+abfangRate*h,-AbfangMax,AbfangMax);
    }
    if(Abs(abfang)<.002f&&Abs(abfangRate)<.01f)abfang=abfangRate=0;
 }
 // Haltung am Hang und bei Erschöpfung (V02.06, A04.04, A04.16): bergauf vor, bergab leicht zurück, müde etwas gebeugt.
 // Nur Oberkörper (Skelett.oberkoerperNick); Becken, Beine und Fußaufsatz bleiben unberührt. Positiv = nach vorn.
 public const float HangVor=5.5f,HangZurueck=3f,MuedeVor=3.5f;
 float haltungNick;
 public float Hanghaltung=>haltungNick;
 public static float HaltungZiel(float steigung,float tempo,float muede){
    float hang=steigung>0?HangVor*Clamp01(steigung/.45f):-HangZurueck*Clamp01(-steigung/.45f);
    return hang*Clamp01(tempo*1.6f)+MuedeVor*Clamp01(muede);
 }
 public void HaltungFuehren(float dt,float ziel){if(dt>0)haltungNick=Lerp(haltungNick,ziel,1-Exp(-Min(dt,.1f)*4));}
 // Gewichtsverlagerung im Stand: langsames Wiegen (<= .5°), nur Darstellung. Das Standgewicht wird zeitgedämpft
 // zum Ziel geführt (Anlauf, Kunst, Sprung), die Wiegephase läuft mit der Zeit weiter und friert nie ein.
 public const float StandMax=.5f;
 float standGewicht,wiegePhase;
 public float StandGewicht=>standGewicht;
 void StandFuehren(float dt,float ziel){
    wiegePhase+=dt;
    standGewicht=Lerp(standGewicht,ziel,1-Exp(-dt*(ziel<standGewicht?6f:2.5f)));
 }
 // Im Sprung: Wiegen klingt zeitgedämpft aus; die Ableitungsbasis der Kippung wird neu gesetzt (kein Rate-Sprung nach der Landung).
 void StandImSprung(float dt){
    if(dt<=0)return;
    StandFuehren(dt,0);
    AbfangFuehren(dt,0);
    kippBekannt=false;
 }
 float StandWiegen(){
    return standGewicht*(.3f*Sin(wiegePhase*1.05f)+.2f*Sin(wiegePhase*.63f+.7f));
 }
 public Quaternion Kippung(float winkel)=>Quaternion.Euler(kippNick+.3f*StandWiegen(),winkel,kippRoll+StandWiegen());
 // Ruheatem: Grundtakt .84 s, mit langsamer Schwebung (Gewichtsverlagerung) statt starrer Wiederholung.
 public float AtemSchritt(float dt,float tempo,float muede=0){
    atemPhase+=dt;
    float schwebung=1+.12f*Sin(atemPhase*.37f)+.06f*Sin(atemPhase*.91f+1.3f);
    return dt*schwebung*(1+.35f*Clamp01(tempo)+.55f*Clamp01(muede));
 }
}
}
