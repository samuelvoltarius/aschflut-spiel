using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 bool kampfKlick;
 int markiert;
 float letzterKlick;
 Vector2 zielOrt;
 Vector2 Kartenort(Vector3 p){
    var v=cam.WorldToViewportPoint(p);if(v.z<=0)return new Vector2(-10000,-10000);
    return new Vector2(v.x*u.w,(1-v.y)*u.h);
 }
 Vector3 Zeiger()=>new Vector3(u.mx/u.w,1-u.my/u.h,0);
 bool Frei=>fenster==""&&!vorOrt&&!hilfe&&!standbild&&(fahrt.p.hp>0||fahrt.Liegend);
 Vector2 Steuern(){
   if(!Frei||fahrt.p.hp<=0)return default;
   if(weltprobeTemporaer)return WeltprobeAktiv?NetzSteuern():default;
   var f=fahrt;
   float x=(Halt(KeyCode.D)?1:0)-(Halt(KeyCode.A)?1:0),y=(Halt(KeyCode.S)?1:0)-(Halt(KeyCode.W)?1:0);
   if(PadLauf!=default){x=PadLauf.x;y=PadLauf.y;}
   if(!Schulter)PadKamera(false);
   Vector2 lauf=new Vector2(Cos(spielWinkel)*x+Sin(spielWinkel)*y,-Sin(spielWinkel)*x+Cos(spielWinkel)*y);
   bool ortsklick=!(u.benutzt||u.blockiert||u.mx<0||u.my<0||u.mx>u.w||u.my>u.h);
   if(ortsklick&&!Schulter){
     spielZoom=Clamp(spielZoom*Exp(-.128f*u.rad),8.55f,35);
     if(!Test&&Input.GetMouseButton(2)){
       spielWinkel+=Input.GetAxisRaw("Mouse X")*.069f;
       spielNeigung=Clamp(spielNeigung-Input.GetAxisRaw("Mouse Y")*.022f,.21f,1.43f);
     }
   }
   if(Gedrueckt(KeyCode.Home))StartKamera();
   if(Gedrueckt(KeyCode.V)){
      if(f.probe)StartKamera(!duelNah);
      else{Wechselblick();return default;}
   }
   if(f.Reitet){
      if(BelDruck(Bel.Ansprechen))f.ReitInteraktion();
      return Schulter?ReitSteuerung(x,y):lauf;
   }
   if(f.FaehrtMit){if(BelDruck(Bel.Ansprechen)&&f.MitfahrtBeenden())Speichern();return default;}
   if(f.FischSpielerImBoot){if(BelDruck(Bel.Ansprechen))f.FischAktion();return lauf;}
   if(BelDruck(Bel.Rueckkehr)){
      if(f.probe){f.Duell();FrischerStart();StartKamera(true);f.ausgabe.Clear();held.gewebe.Versetzen();funkeln.Leeren();}
      else f.Heim();
   }
   if(BelDruck(Bel.Kampfstil))f.Stil((f.s.stil+1)%4);
   if(BelDruck(Bel.Rubintrank))f.Trank();
   if(BelDruck(Bel.Fokustrank))f.FokusTrank();
   if(BelDruck(Bel.Krafttrank))f.StaerkeTrank();
   if(!f.Wasser.Schwimmt&&BelDruck(Bel.Ansprechen)&&!f.ReitInteraktion()&&!f.FischAktion())f.Interaktion();
   if(f.Reitet)return Schulter?ReitSteuerung(x,y):lauf;
   // Sprung in beiden Kameras; Frei oben sperrt Pause, Fenster, Hilfe, Standbild und Tod.
   // Y ist ausschließlich dem Tauchen zugeordnet; Sprung und Ausweichen sind umbelegbar (O185).
   f.TauchEingabe=(Halt(KeyCode.Y)||PadHalt(PB.Tauchen))&&(Test||Application.isFocused);
   if(!f.Wasser.Schwimmt&&SpringenGedrueckt&&(Test||Application.isFocused))f.Sprung.Wunsch();
   if(Schulter)return SteuereJagd(x,y);
   if(!Test&&ortsklick)zielOrt=f.g.Boden(cam.ViewportPointToRay(Zeiger()),f.p.ort);
   if(pad.zuletzt&&pad.da){ortsklick=false;var nah=f.Naechster(f.p.ort,9,16);zielOrt=nah!=null?nah.ort:f.p.ort+Fahrt.Richtung(f.p.winkel)*6;}
   var m=f.Naechster(zielOrt,.58f,16);
   if(m==null&&ortsklick&&!Test){
      float d=1000;
      foreach(var g in f.k.gegner){
        if(g.hp<=0||Vector2.Distance(f.p.ort,g.ort)>16)continue;
        float gap=Vector2.Distance(u.Maus,Kartenort(f.g.Szene(g.ort,g.hoch*.49f)));
        if(gap<d&&gap<Clamp(g.r*1039/spielWeite,27,120)){m=g;d=gap;}
      }
   }
   if(!Test&&!Input.GetMouseButton(0))kampfKlick=false;
   bool shift=Halt(KeyCode.LeftShift)||Halt(KeyCode.RightShift);
   if((Linksklick||Rechtsklick)&&ortsklick){
     markiert=m?.id??0;
     kampfKlick=shift||markiert>0;
     if(!kampfKlick&&Linksklick){
       int nr=-1;
       foreach(var e in f.g.shrines)if(!f.k.offen[e.id]&&Vector2.Distance(zielOrt,e.P)<1.02f){nr=e.id;zielOrt=e.P;break;}
       foreach(var l in f.k.beute)if(Vector2.Distance(zielOrt,l.ort)<.793f){nr=l.teil.id+Fahrt.ErstesTeil;zielOrt=l.ort;break;}
       if(nr>=0&&Vector2.Distance(zielOrt,f.p.ort)<2.13f)f.Interaktion(nr);else f.Weg(zielOrt,nr);
       letzterKlick=f.k.zeit;
     }
   }else if(ortsklick&&m!=null)markiert=m.id;
   else if(!kampfKlick)markiert=0;
   Rollentasten();
   for(int i=0;i<4;i++)if(!f.Wasser.Schwimmt&&Gedrueckt((KeyCode)((int)KeyCode.Alpha1+i)))f.Wirke(i+2,zielOrt,nummer:markiert);
   if(!f.Wasser.Schwimmt&&AusweichenGedrueckt&&!f.Sprung.InLuft)f.Wirke(6,zielOrt,lauf.sqrMagnitude>0?(Vector2?)lauf:null);
   return lauf;
 }
 partial void Oberflaeche(float dt);
 partial void Eingaenge(float dt);
 partial void Folgeimpuls(Fahrt.Impuls a);
 partial void Effekte(float dt);
 partial void Reise(float dt){
   var f=fahrt;
   if(szene!=null){SzenenTakt(dt);return;}
   Eingaenge(dt);
   if(f==null||f!=fahrt)return;
   FangMaus(Schulter&&Frei&&(!weltprobeTemporaer||(WeltprobeAktiv&&NetzFokus())));
   long uhr=Figurzeit.Los();Oberflaeche(dt);Figurzeit.Bis("0 Oberflaeche",uhr);
   if(szene!=null)return;
   EinweisungTakt(dt);
   SzenenNachblende(dt);
   var lauf=Steuern();
   WeltprobeVor(dt,lauf);
   if(danach!=null)return;
   bool haupt=!Test&&kampfKlick&&Input.GetMouseButton(0)&&(Schulter||!u.blockiert&&!u.benutzt);
   bool zweit=!Test&&Input.GetMouseButton(1)&&(Schulter?mausGefasst&&!mausPause:!u.blockiert);
   if(pad.da&&(!Test||padProbe)&&Frei){haupt|=PadHalt(PB.Angriff);zweit|=PadHalt(PB.Zweitangriff);}
   if(f.Wasser.Schwimmt||weltprobeTemporaer)haupt=zweit=false;
   mausPause=false;
   float weiter=0;
   if(Frei&&weltprobeTemporaer){
     // Die Netzposition und ihre Interaktionen stammen ausschließlich vom Server.
     // Nur die lokale Darstellungszeit läuft; Solo-Wirtschaft, Begleiter und KI ticken nicht.
     weiter=Min(dt,.12f);f.k.Vor(weiter);spielTakt=0;
   }else if(Frei){
     spielTakt+=Min(dt,.12f);uhr=Figurzeit.Los();
     while(spielTakt+1e-7f>=Fahrt.Takt&&Frei){
       f.Reisetick(Fahrt.Takt,WeltprobeAktiv?default:lauf,PadLangsam||LangsamGehalten,haupt,zweit,zielOrt,markiert);
       spielTakt-=Fahrt.Takt;weiter+=Fahrt.Takt;
     }
     Figurzeit.Bis("0 Reisetick",uhr);
   }
   if(weltprobeTemporaer)f.ausgabe.Clear(); // Keine lokalen Solo-Aufträge in der Netzwelt.
   if(f.ausgabe.Count>0){
     for(int n=0;n<f.ausgabe.Count;n++){
       var a=f.ausgabe[n];if(a.art=="warp"){held.gewebe.Versetzen();sperrziel=0;f.Sprung.Beenden("Warp",true);f.Wasser.Reset();f.Wasser.Tick(f.g,f.p.ort,1f,false,false);}
       if(a.art=="death")f.Sprung.Beenden("Tod",true);
       // Der Tod sperrt die Reise schon vor dem nächsten Takt. Erst den
       // Treffer verarbeiten, dann beim Todes- oder Warp-Impuls abschließen.
       if(a.art=="death"||a.art=="warp")saumkontakt?.Trefferwechsel();
       if(a.art=="info")Melde(a.text);else if(a.art=="rede")ton.Spreche("v-"+a.text,f.buch.Sage(a.text));
       else if(a.art=="wear"||a.art=="craft")KleidungsImpuls(a);
       Folgeimpuls(a);
     }
     f.ausgabe.Clear();
   }
   if(f.Sprung.neu){f.Sprung.neu=false;if(Flag("--sprungdiagnose"))Melde("Sprung "+f.Sprung.letzte,3.4f);}
   still=!Frei;FangMaus(Schulter&&Frei&&(!weltprobeTemporaer||(WeltprobeAktiv&&NetzFokus())));
   ton.Wechsel(f.k.gefahr<1?0:f.k.Boss!=null?2:1,f.g.id);ton.Spannung=Kampfspannung(f);
   if(ratgeber?.kopf!=null){
      string text=ton.Lesung;
      bool spricht=fenster=="gast"||text.StartsWith("v-docht")||text.StartsWith("v-kai")||
                 text=="v-schwur"||text=="v-namen"||text=="v-stille"||text=="v-lotse"||
                 text=="v-ansegeln"||text=="v-heimat";
      ratgeber.kopf.Sprechen(spricht?ton.Silbe:default);
   }
   WeltprobeNach(dt);
   uhr=Figurzeit.Los();InsBild(weiter);uhr=Figurzeit.Bis("0 InsBild",uhr);
   Effekte(weiter);Figurzeit.Bis("0 Effekte",uhr);
   if(!f.probe&&f.s.spielzeit-gesichert>(f.geaendert?8:40)&&f.p.hp>0){gesichert=f.s.spielzeit;Speichern();}
 }
}
}
