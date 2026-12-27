using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Z82: Eine ganze Fahrt der Spielfigur und eine des Fischers mit Sitz-, Hand- und Fußkontakt.
 IEnumerator Ruderprobe(){
  int fehler=0,geprueft=0;var c=CultureInfo.InvariantCulture;
  void Info(string t)=>Log("RUDER | "+t);
  void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | RUDER | "+t);}}
  string Mm(float x)=>(x*1000).ToString("F0",c)+" mm";
  Bereit();ton.stumm=true;
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=Wasserreise.Becken;Check(f.FischBereitstellen(),"Fischereistelle");
  var d=f.s.fischdienst;d.npcPause=1e5f;f.p.ort=d.Land;Einschiffen(f);
  void Bildlauf(float dt){f.p.hueter=1;f.Tick(dt);InsBild(dt,true);Mitspieler(dt);FischSicht(dt,true);ZeigHeldin(dt);}
  void Sicht(Vector3 mitte,float winkel,float weite=3.9f)=>Blick(mitte,.24f,winkel,weite);
  Bildlauf(.04f);yield return null;
  Soll(f.FischAktion()&&f.FischSpielerImBoot,"Spielfigur eingestiegen");
  float sitz=0,hand=0,fuss=0,sprung=0;Vector3 alt=Vector3.zero;bool da=false;
  void Messe(){
   if(rudersitz==null)return;sitz=Mathf.Max(sitz,rudersitz.SitzFehler);hand=Mathf.Max(hand,rudersitz.HandFehler);fuss=Mathf.Max(fuss,rudersitz.FussFehler);
   var h=fischerbootBild.Wurzel.transform.InverseTransformPoint(held.rig.Welt("hand_r"));if(da)sprung=Mathf.Max(sprung,(h-alt).magnitude);alt=h;da=true;
  }
  IEnumerator Fotos(string name,int seiten=2){
   var m=fischerbootBild.Wurzel.transform.position+Vector3.up*.55f;float k=f.FischBootJetzt.Kurs;
   for(int i=0;i<seiten;i++){Sicht(m,i==0?-k+2.4f:-k+.9f);ZeigHeldin(.001f);yield return null;Foto("Ruder_"+name+(i==0?"":"_b"),1280,960);}
  }
  for(int i=0;i<20;i++){Bildlauf(.033f);Messe();if(i%5==0)yield return null;}
  yield return Fotos("Sitz");
  f.FischAktion();f.FischAktion();Soll(f.FischBootJetzt.Autofahrt,"Fährt zum Fanggrund aus");
  int bilder=0;for(;bilder<4000&&f.FischBootJetzt.Autofahrt;bilder++){Bildlauf(.033f);Messe();if(bilder%12==0)yield return null;if(bilder==90||bilder==115)yield return Fotos("Zug"+(bilder==90?1:2));}
  Soll(!f.FischBootJetzt.Autofahrt,"Fangstelle erreicht nach "+(bilder*.033f).ToString("F0",c)+" s");
  Soll(sitz<.012f,"Becken auf der Bank, größte Abweichung "+Mm(sitz));Soll(hand<.02f,"Beide Hände an den Riemen, größte Abweichung "+Mm(hand));Soll(fuss<.03f,"Füße am Fußbrett, größte Abweichung "+Mm(fuss));Soll(sprung<.09f,"Hand springt nicht, größter Weg je Bild "+Mm(sprung));
  for(int i=0;i<30;i++){Bildlauf(.033f);Messe();}
  hand=sprung=0;f.FischAktion();Soll(f.FischBootJetzt.NetzImWasser,"Netz ausgeworfen");
  for(int i=0;i<130;i++){Bildlauf(.033f);Messe();if(i%10==0)yield return null;if(i==30||i==48)yield return Fotos("Wurf"+(i==30?1:2),1);}
  yield return Fotos("Warten");Info("Am Netz: Hand "+Mm(hand)+", Weg je Bild "+Mm(sprung));Soll(hand<.05f&&sprung<.10f,"Hände erreichen Netz und Bordkante");
  for(int i=0;i<4000&&f.FischBootJetzt.NetzFang<=0;i++){f.Tick(.1f);if(i%50==0)yield return null;}
  Bildlauf(.033f);f.FischAktion();Soll(!f.FischBootJetzt.NetzImWasser&&f.FischBootJetzt.Korb>0,"Netz eingeholt, Fang im Korb");
  for(int i=0;i<100;i++){Bildlauf(.033f);Messe();if(i%10==0)yield return null;if(i==28)yield return Fotos("Holen");}
  Soll(!fischerbootBild.HoltEin&&fischerbootBild.GerolltesNetzSichtbar,"Netz liegt wieder an Bord");
  f.FischAktion();for(int i=0;i<4000&&f.FischBootJetzt.Autofahrt;i++){f.Tick(.05f);if(i%60==0)yield return null;}
  for(int i=0;i<5&&f.FischSpielerImBoot;i++){f.FischAktion();f.Tick(.05f);}Soll(!f.FischSpielerImBoot,"Entladen und ausgestiegen");

  // Der Fischer: Einsteigen, Netz, Heimkehr. Die Spielfigur steht daneben.
  d.npcPause=.2f;f.p.ort=d.Land;int phase=0,vor=d.npcFahrten;float weit=0;Vector3 letzt=Vector3.zero;bool war=false;float kopf=0;
  IEnumerator FotoFischer(string name){
   var m=fischerNpc.kopf.hof.r.Welt("pelvis")+Vector3.up*.25f;float k=f.FischBootJetzt.Kurs;Sicht(m,-k+2.3f,4.2f);FischSicht(.001f,true);yield return null;Foto("Fischer_"+name,1280,960);
  }
  // Jeder einzelne Schritt wird gemessen, auch die zwischen den Fotos.
  bool erster=true;
  void Weg(){
   if(fischerNpc?.kopf?.hof==null)return;var b=fischerNpc.kopf.hof.r.Welt("pelvis");bool imBoot=fischGang>=1;var rel=imBoot?fischerbootBild.Wurzel.transform.InverseTransformPoint(b):b;
   if(war==imBoot&&!erster){float d=(rel-letzt).magnitude;if(d>weit){weit=d;if(d>.10f)Info("Schritt "+Mm(d)+" bei Gang "+fischGang.ToString("F2",c)+", im Boot "+imBoot+", Fahrten "+(d0()-vor));}}
   letzt=rel;war=imBoot;erster=false;
  }
  int d0()=>d.npcFahrten;
  int holBild=0,letzteStufe=-1;bool getragen=false;
  for(int i=0;i<9000&&d.npcFahrten==vor||fischGang>0;i++){
   if(i>9400)break;
   f.p.ort=f.FischBootJetzt.AktiverAkteur==1&&!f.FischBootJetzt.Angelegt?d.Land:d.Land;f.p.hueter=1;f.Tick(.04f);InsBild(.04f,true);Mitspieler(.04f);FischSicht(.04f,true);
   Weg();
   int stufe=fischGang<=0?0:fischGang<FischBord?1:fischGang<FischImBoot?2:fischGang<1?3:4;
   if(stufe!=letzteStufe&&stufe>0&&stufe<4&&phase<8){letzteStufe=stufe;for(int j=0;j<7;j++){f.Tick(.04f);Mitspieler(.04f);FischSicht(.04f,true);Weg();}phase++;yield return FotoFischer("Uebergang"+phase);}else letzteStufe=stufe;
   if(fischKorbLand&&fischKorbVoll&&fischGang<.3f&&fischGang>.05f&&!getragen){getragen=true;yield return FotoFischer("Korb");}
   if(fischerbootBild.HoltEin&&++holBild==30)yield return FotoFischer("Holen");
   if(i%15==0)yield return null;
  }
  Soll(d.npcFahrten==vor+1,"Fischer beendet eine ganze Fahrt");Soll(getragen,"Fischer trägt den vollen Korb an Land");Soll(phase>=4,"Ein- und Aussteigen sichtbar, Stufen "+phase);Soll(weit<.12f,"Kein Versetzen des Fischers, größter Schritt je Bild "+Mm(weit));
  Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
