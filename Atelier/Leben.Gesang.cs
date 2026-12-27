using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Summen, Pfeifen, Singen (O130). Den Klang macht foto-sprung (Spiel); wer ihn abspielt, setzt je Bild nur diese Größen:
//   gesang        0 nichts, 1 summen, 2 pfeifen, 3 singen
//   gesangLaut    0..1 gerade hörbare Lautstärke der Melodie (0 zwischen den Zeilen: dann holt die Person Luft)
//   gesangTon     -1..1 Tonhöhe innerhalb des Liedes, tief bis hoch
//   gesangTakt    laufende Schlagzahl des Liedes (1 = ein Schlag); Wiegen und Nicken hängen daran
//   gesangVokal   0 a, 1 e, 2 i, 3 o, 4 u beim Singen; -1 sucht die Person selbst aus
// GesangDarf sagt, ob ein Lied gerade passt: nicht bei Angst, im Gespräch, während einer Aufnahme oder beim Rufen.
public sealed partial class Leben {
 public int gesang,gesangVokal=-1;public float gesangLaut,gesangTon,gesangTakt;
 public bool GesangDarf=>rede==0&&Bang<.15f&&tiefe<.35f&&muede<.8f;
 float singt,singtV,gLaut,gLautV,gTon,gTonV,luft=.5f,gKiefer,gBreit,gRund,gSchlag;int gArt,gVokal,gNr=-1;
 // Nach der Rede, vor Anstrengung und Lachen: Die dürfen den Mund weiter übernehmen.
 void GesangSchritt(float dt){
  if(gesang==0&&singt<.002f){singt=singtV=0;return;}
  bool an=gesang>0&&GesangDarf;if(an)gArt=gesang;Feder(ref singt,ref singtV,an?1:0,an?6:9,dt);Feder(ref gLaut,ref gLautV,an?Clamp01(gesangLaut):0,26,dt);Feder(ref gTon,ref gTonV,Clamp(gesangTon,-1,1),11,dt);
  // Luft: zwischen den Zeilen schnell holen, beim Ton langsam hergeben.
  luft=MoveTowards(luft,gLaut<.12f?1:.12f,dt*(gLaut<.12f?1.9f:gArt==1?.16f:.26f));gSchlag=gesangTakt;
  int nr=FloorToInt(gesangTakt*2);if(nr!=gNr){gNr=nr;gVokal=gesangVokal>=0?Min(4,gesangVokal):(int)(Zufall()*4.99f);}
  float k=0,b=0,o=0,zu=0;
  if(gArt==1){k=.05f*gLaut;zu=.62f;b=.10f;}                                  // geschlossene, weiche Lippen
  else if(gArt==2){o=.96f;k=.10f+.05f*gTon;zu=.20f;}                         // gespitzt, beim hohen Ton enger
  else{k=gVokal==0?1.12f:gVokal==1?.78f:gVokal==2?.46f:gVokal==3?.86f:.46f;b=gVokal==1?.45f:gVokal==2?.70f:0;o=gVokal==3?.52f:gVokal==4?.80f:0;
   k=(k+.18f*Max(0,gTon))*(.35f+.65f*gLaut);o*=gLaut;b*=gLaut;if(gLaut<.12f)k=Max(k,.34f*(1-luft));}
  float t=1-Exp(-dt*(gArt==3?17:12));gKiefer=Lerp(gKiefer,k,t);gBreit=Lerp(gBreit,b,t);gRund=Lerp(gRund,o,t);
  float w=Weich(singt)*(1-Clamp01(Bang*3));
  Kiefer=Lerp(Kiefer,gKiefer,w);Breit=Lerp(Breit,gBreit,w);Rund=Lerp(Rund,gRund,w);Lippenschluss=Lerp(Lippenschluss,zu,w);
  Laecheln=Lerp(Laecheln,gArt==2?.02f:Max(Laecheln,gArt==1?.30f:.20f),w);Brauen=Max(Brauen,w*Clamp01(.10f+.34f*gTon)*(.4f+.6f*gLaut));Eng=Lerp(Eng,Max(Eng,.24f),w*.7f);
 }
 float GesangKraft=>Weich(singt)*(1-Clamp01(Bang*3))*(1-.75f*Clamp01(last)); // bei schwerer Arbeit gibt die Arbeit den Takt vor
 // Hoher Ton hebt das Kinn, tiefer senkt es; auf den Schlag ein kleines Nicken.
 float GesangNick=>singt<.002f?0:GesangKraft*(-3.2f*gTon*gLaut-1.2f*(luft-.5f)+1.7f*Pow(.5f+.5f*Cos(2*PI*gSchlag),3));
 float GesangNeig=>singt<.002f?0:GesangKraft*2.6f*Sin(PI*gSchlag);
 // Der Rumpf wiegt über zwei Schläge, die Brust hebt sich beim Luftholen und sinkt mit dem Ton.
 void GesangRumpf(Skelett r,float w){
  if(singt<.002f)return;float k=GesangKraft*w,wieg=Sin(PI*gSchlag-.35f)*k,brust=(luft-.45f)*Weich(singt)*w*(gArt==1?.6f:1);
  r.DreheUm(s1,Quaternion.Euler(.5f*brust,0,-.7f*wieg));r.DreheUm(s2,Quaternion.Euler(-1.0f*brust,0,-.8f*wieg));r.DreheUm(s3,Quaternion.Euler(-2.2f*brust,.8f*wieg,-.6f*wieg));
  r.DreheUm(clavL,Quaternion.Euler(0,0,-2.2f*brust));r.DreheUm(clavR,Quaternion.Euler(0,0,2.2f*brust));
 }
}
}
