using UnityEngine;
using System;
using static UnityEngine.Mathf;
using System.Collections.Generic;
namespace Aschflut {
public partial class Ablauf {
 Lichtschrift funkeln,atelierFunken;
 string zuletzt;
 float vergangen;
 int menge;
 void Schimmer(float dt){
   int art=held==null?-1:held.zeichen.form;
   if(art<0&&!referenz&&held!=null&&held.schaden.Feuer){
      if(atelierFunken==null)atelierFunken=new Lichtschrift();
      atelierFunken.Leeren();atelierFunken.Beginn(cam);held.schaden.Funken(atelierFunken);
      atelierFunken.Ende();zuletzt=null;return;
   }
   if(art<0||referenz){
      atelierFunken?.Leeren();zuletzt=null;return;
   }
   if(atelierFunken==null)atelierFunken=new Lichtschrift();
   var r=held.rig;var z=held.zeichen;float t=r.t;
   bool neu=zuletzt!=folge||t<vergangen;
   if(neu)atelierFunken.Leeren();
   float alt=neu?Max(0,t-dt):vergangen;
   zuletzt=folge;vergangen=t;
   atelierFunken.Beginn(cam);
   var m=r.Clip(folge).marks;
   if(m!=null)foreach(var a in m){
      float marke=a.t+a.start,rest=marke-t;
      int c=a.key>=2?Wissen.Buch.spells[a.key].c:Fahrt.Tons[art];
      if(rest>0&&t>a.t){
         var f=1-rest/a.start;
         atelierFunken.Punkt(z.punkt,.175f,c,1.73f*f);
         atelierFunken.Punkt(z.punkt,.208f,c,1.34f*f,5);
      }
      if(alt<marke&&t>=marke&&dt>0){
        ton.Effekt(art==2?"swish":a.key==2?"shatter":"spark",.42f,1+(a.key%3)*.07f);
        var p=z.punkt;
        var ende=p+(art==2?Vector3.up*.235f:(held.ort.forward+.069f*held.ort.up))*1.471f;
        atelierFunken.Neu("uebung",p,c,.184f,.379f,ende);
        menge++;
      }
   }
   held.schaden.Funken(atelierFunken);atelierFunken.Tick(dt);atelierFunken.Ende();
 }
 partial void Effekte(float dt){funkeln.dazu=AufstiegLicht;funkeln.Welt(fahrt,held,cam,markiert,dt);}
 partial void Echo(Fahrt.Impuls a);
 partial void Folgeimpuls(Fahrt.Impuls a){
   var f=fahrt;
   if(a.art=="gischt"){
      var einfall=new Vector3(a.q.x,0,-a.q.y);
      var quelle=held.ort.InverseTransformDirection(einfall);
      held.klima.Schwall(held.wetter,quelle,a.hoehe);
      tropfen??=new Niederschlag();
      tropfen.Gischt(f.g.Szene(a.p),einfall);return;
   }
   if(a.art=="bruch"||a.art=="einsturz"||a.art=="bauteil"){Hausschlag(a);if(a.art=="bauteil")return;}
   funkeln.Hinzu(a,f.g);
   string s=null;float volumen=.58f;
   switch(a.art){
     case "hit":{var hin=a.p-f.p.ort;if(!Trefferton(a,(Cos(spielWinkel)*hin.x-Sin(spielWinkel)*hin.y)*.091f,hin.magnitude)){s="impact";volumen=.297f;}break;}
     case "zahl":kritischOrt=a.id==1?a.p:(Vector2?)null;break; // steht immer unmittelbar vor seinem Treffer
     case "abprall":s="tink";volumen=.4f;funkeln.Neu("hit",f.g.Szene(a.p,a.hoehe),a.c,.6f,.319f,f.g.Szene(a.p,a.hoehe));break;
     case "bricht":s="shatter";volumen=.3f;break;
     case "abwehr":s="guard";volumen=.22f;break;
     case "ruf":s="roar";volumen=.2f;funkeln.Neu("wave",f.g.Szene(a.p,.122f),a.c,a.r,.57f,f.g.Szene(a.p,.122f));break;
     case "hurt":s="blood";saumkontakt?.Treffer(a);break;
     case "death":s="death";break;
     case "level":s="ascend";AufstiegBeginn(a.id);break;
     case "boss":s="roar";break;
     case "phase":s="knell";break;
     case "fernruf":s=null;break;
     case "bau":s="tink";Melde(a.text);break;
     case "warp":case "well":case "memory":case "guard":s="guard";break;
     case "seal":case "won":s="epic";break;
     case "smash":case "beam":s="ember";break;
     case "ice":s="shatter";break;
     case "dark":s="dark";volumen=.42f;break;
     case "step":case "swing":case "rush":s="swish";break;
     case "chest":s="gold";break;
     case "wear":case "item":s="bag";break;
     case "loot":s="drop";break;
     case "scrap":case "craft":s="smelt";break;
     case "potion":s="health";break;
     case "cast":s=f.s.stil==2?"swish":a.id==0?"spark":"ember";volumen=.442f;break;
     case "path":s="tap";volumen=.183f;break;
     case "stil":s="tink";Melde(a.text);break;
     case "heilung":s="health";volumen=.2f;break;
     case "schutzlicht":case "gereinigt":case "fessel":s="guard";volumen=.26f;break;
     case "deckung":s="guard";volumen=.3f;break;
     case "herausgefordert":s="roar";volumen=.13f;break;
     case "erweckt":s="ascend";volumen=.4f;break;
     case "gefaehrteFaellt":case "gefallen":s="death";volumen=.4f;break;
   }
   if(a.art=="horch"||a.art=="flieht"||a.art=="ergibt"){var delta=a.p-f.p.ort;Gegnerton(a,(Cos(spielWinkel)*delta.x-Sin(spielWinkel)*delta.y)*.091f,delta.magnitude);}
   if(s!=null){
      var delta=a.p-f.p.ort;
      float seite=(Cos(spielWinkel)*delta.x-Sin(spielWinkel)*delta.y)*.091f;
      ton.Effekt(s,volumen/(1+.08f*delta.magnitude),1+.043f*Sin(65.81f*f.k.Bild+a.id),seite);
   }
   if(f.g.Bruch){
       var delta=a.p-f.p.ort;
       float seite=(Cos(spielWinkel)*delta.x-Sin(spielWinkel)*delta.y)*.091f;
       // Extra Bruch layers: creature call per boss, bell on seal, find on pickup/chest, armour on heavy hits.
       string ruf=null;
       float fern=1.1f/(1+.09f*delta.magnitude);
       if(a.art=="boss"||a.art=="fernruf")ruf=a.id==0?"Echse":a.id==1?"Fluegel":a.id==2?"Hirsch":null;
       else if(a.art=="seal")ruf="Glocke";
       else if(a.art=="item"||a.art=="chest"||a.art=="loot")ruf="Fund";
       else if(a.art=="hit"){
          var ziel=f.k.Wacht(a.id);
          if(ziel!=null&&(ziel.Boss>=0||ziel.elite))ruf="Panzer";
       }
       if(a.art=="fernruf")fern=.75f/(1+.03f*delta.magnitude);
       if(ruf!=null)ton.Bruch(ruf,Clamp01(fern),a.art=="fernruf"?.92f:1f,seite);
    }
    Echo(a);
 }
}
}
