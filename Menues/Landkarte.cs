using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 readonly List<Vector2> kartenWeg=new List<Vector2>();
 Vector2? kartenWahl;
 string kartenName;
 int kartenAuftrag;
 bool gefunden;
 int kartenFokus=-1;
 void Kartenort(Vector2 ort,string name,int auftrag=-1){
    var f=fahrt;
    kartenFokus=-1;kartenWahl=ort;kartenName=name;kartenAuftrag=auftrag;
    gefunden=f.g.suche.Finde(f.p.ort,ort,f.Offen,kartenWeg)&&kartenWeg.Count>0&&Vector2.Distance(ort,kartenWeg[kartenWeg.Count-1])<2.66f;
 }
 void MarkiereZiel(){
    var f=fahrt;var weg=f.Wegweiser();
    int id=-1;
    foreach(var t in f.g.shrines)if((t.P-weg.p).sqrMagnitude<.0001f&&!f.k.offen[t.id]&&t.id!=2)id=t.id;
    Kartenort(weg.p,weg.name??weg.titel,id);
 }
 // Zeichenerklärung unten links in der Karte; gibt ihre Fläche für die Ortsnamen zurück.
 Rect KartenLegende(float x,float unten){
    string[] n={"Sicherer Ausgang","Eigene Marke","Bekannter Weg"};
    float zeile=13*u.textSkala+7,b=0;foreach(var t in n)b=Max(b,u.Breite(t,13));
    var r=new Rect(x,unten-3*zeile-8,b+46,3*zeile+8);
    u.NeunTeil("KnopfFlaeche",r.x,r.y,r.width,r.height,5,.25f,0x1a1416,.93f,.93f,0x0c090d);u.NeunTeil("KnopfRahmen",r.x,r.y,r.width,r.height,5,.25f,Stil.Bronze,.6f);
    for(int i=0;i<3;i++){
       float y=r.y+4+(i+.5f)*zeile;
       if(i==0){u.Kreis(x+17,y,6,Wasser,.95f);u.Raute(x+17,y,2.4f,Wasser,1,true);}
       else if(i==1)u.Raute(x+17,y,4.6f,Elfen,1,true);
       else{u.Strich(x+8,y,x+27,y,0x150f0b,.85f,5);u.Strich(x+8,y,x+27,y,0xe0bd7c,.95f,2.6f);}
       u.Wort(n[i],x+36,y,13,Text);
    }
    return r;
 }
 partial void Landkarte(){
    var f=fahrt;var g=f.g;var k=f.k;
    var ziel=f.Wegweiser();
    if(!kartenWahl.HasValue)MarkiereZiel();
    if(!g.Bruch)auftragsAnsicht=false;
    if(!u.benutzt&&!u.klick&&(Gedrueckt(KeyCode.JoystickButton1)||Gedrueckt(KeyCode.Backspace))){
       u.benutzt=true;
       if(auftragsAnsicht)auftragsAnsicht=false;
       else{Fortfahren();return;}
    }
    bool auftragsTaste=g.Bruch&&BelDruck(Bel.Auftraege);
    if(auftragsTaste)auftragsAnsicht=!auftragsAnsicht;
    // Den Ortsfokus nur als Anzeigezustand der offenen Karte führen.
    // Der tatsächliche Lauf prüft weiterhin die vorhandene Wegsuche.
    int nOrte=g.zones.Length;
    if(!auftragsAnsicht&&nOrte>0&&!u.benutzt&&!u.klick){
       bool vor=Gedrueckt(KeyCode.DownArrow)||Gedrueckt(KeyCode.RightArrow)||Gedrueckt(KeyCode.JoystickButton5);
       bool zurueck=Gedrueckt(KeyCode.UpArrow)||Gedrueckt(KeyCode.LeftArrow)||Gedrueckt(KeyCode.JoystickButton4);
       if(vor!=zurueck){
          int nr=kartenFokus<0?(vor?0:nOrte-1):(kartenFokus+(vor?1:nOrte-1))%nOrte;
          var z=g.zones[nr];
          Kartenort(z.P,z.name);kartenFokus=nr;u.benutzt=true;
       }
    }
    bool Laufbestaetigung()=>!auftragsAnsicht&&!u.benutzt&&!u.klick&&gefunden&&
      (Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.KeypadEnter)||Gedrueckt(KeyCode.JoystickButton0));
    string fokus=kartenFokus>=0?"Ort "+(kartenFokus+1)+"/"+nOrte:"Ort wählen";
    int besucht=0;
    foreach(bool b in k.gesehen)if(b)besucht++;
    bool gross=u.textSkala>1.001f;
    float seite=gross?Min(u.w-44,1536):1284;
    float x=Platte("Karte    ·    Flut "+(k.flut+1),reiseNamen[g.id],seite,gross?858:791,out var y);
    u.Wort(besucht+" von "+g.zones.Length+" Orten besucht",x+seite-97,y+49,15,Grau,1,2,0,1,seite*.37f);
    float bx=x+32,by=y+126,breite=808,hoehe=581;
    u.Grund(bx,by,breite,hoehe,0x0b0b13);
    u.Verlauf(bx,by,breite,hoehe,g.Meer?0x255463:0x544235,.31f,.066f,true);
    for(int i=1;i<20;i++)u.Grund(bx+i*breite/20,by,1,hoehe,Grau,.046f);
    for(int i=1;i<14;i++)u.Grund(bx,by+hoehe*i/14,breite,1,Grau,.046f);
    float zx=bx+breite-48,zy=by+65;
    Vector2 karteMin=g.min,karteMax=g.max;
    if(g.Bruch&&f.s.markt?.aussenmarkt!=null&&f.s.markt.aussenmarkt.freigegeben){
      karteMin=Vector2.Min(karteMin,f.s.markt.aussenmarkt.P-new Vector2(12,12));
      karteMax=Vector2.Max(karteMax,f.s.markt.aussenmarkt.P+new Vector2(12,12));
    }
    float scale=Min((breite-78)/(karteMax.x-karteMin.x),(hoehe-42)/(karteMax.y-karteMin.y));
    var offset=new Vector2(bx+breite/2,by+hoehe/2)-(karteMax+karteMin)*(.5f*scale);
    Vector2 Map(Vector2 p)=>p*scale+offset;
    void LinieVon(Vector2 a,Vector2 b,int c,float opacity,float width)=>u.Strich(a.x,a.y,b.x,b.y,c,opacity,width);
    if(!g.Bruch)foreach(var r in g.roads){
       var a=Map(r.beginn);var b=Map(r.beginn+r.delta);
       bool offen=f.Offen||!g.Zu(r.from)&&!g.Zu(r.to);
       LinieVon(a,b,offen?Linie:Rot,.7f,r.r*scale*1.35f+2);
       LinieVon(a,b,offen?0x382e28:0x40252d,1,r.r*scale*1.35f);
       LinieVon(a,b,offen?Gold:Rot,.28f,1.4f);
    }
    foreach(var z in g.zones){
       var a=Map(z.P);
       bool hier=k.anker==z.id;
       bool over=z.Rand((u.Maus-offset)/scale)<0;
       bool an=k.gesehen[z.id];int c=over?Elfen:hier?Gold:an?Wasser:Linie;
       float r=z.r*scale,h=z.rz*scale,b=z.rx*scale;
       // Rounded rooms and rectangular docks use the same extents as the collision field.
       int tint=over?0x493729:hier?0x33231f:an?0x202c32:0x1e1a20;
       u.Grund(a.x-b-r,a.y-h,2*(b+r),2*h,tint);
       u.Grund(a.x-b,a.y-h-r,2*b,2*(h+r),tint);
       for(int v=0;v<(b>0?2:1);v++)for(int j=0;j<(h>0?2:1);j++)u.Scheibe(a.x+(v==1?b:-b),a.y+(j==1?h:-h),r,tint);
       var anf=a+Kontur(z,0)*scale;
       for(int i=1;i<=36;i++){
          var ende=a+Kontur(z,i)*scale;
          LinieVon(anf,ende,c,an||over?1:.8f,hier||over?2:1.26f);anf=ende;
       }
    }
    ZeichneRelief(bx,by,breite,hoehe,scale,(karteMin+karteMax)*.5f);
    // Das Relief deckt im Bruch die ganze Fläche; Wege und Karrenroute deshalb erst darüber zeichnen.
    if(g.Bruch)foreach(var r in g.roads){
       var a=Map(r.beginn);var b=Map(r.beginn+r.delta);
       // Bekannt ist ein Weg, sobald eines seiner Enden besucht wurde; sonst bleibt er nur angedeutet.
       if(!k.gesehen[r.from]&&!k.gesehen[r.to]){LinieVon(a,b,0x1a120c,.55f,1.2f);continue;}
       bool offen=f.Offen||!g.Zu(r.from)&&!g.Zu(r.to);
       LinieVon(a,b,0x150f0b,.85f,5);LinieVon(a,b,offen?0xe0bd7c:Rot,.95f,2.6f);
    }
    // The active cart path is exactly the polyline used by travel and arrival.
    if(g.Bruch&&f.s.markt!=null&&f.s.markt.routen.Count==1){
       var reise=f.s.markt.routen[0];
       if(reise.Weg!=null)for(int i=1;i<reise.Weg.Count;i++)
         LinieVon(Map(reise.Weg[i-1]),Map(reise.Weg[i]),reise.WegGesperrt?Rot:0xf2bd68,.8f,2.4f);
    }
    u.NeunTeil("Rahmen",bx-5,by-5,breite+10,hoehe+10,10,.3125f,Stil.Bronze,1);
    Rect ortstext=default;
    if(g.Bruch&&f.s.markt?.aussenmarkt!=null&&f.s.markt.aussenmarkt.freigegeben){
      var vorort=Map(f.s.markt.aussenmarkt.P);u.Raute(vorort.x,vorort.y,5,Gold,.95f,true);
      float mw=Min(breite-24,u.Breite(f.s.markt.aussenmarkt.name,13)+14),mh=13*u.textSkala+9;
      float mx=vorort.x+mw+10<bx+breite?vorort.x+8:vorort.x-mw-8;
      ortstext=new Rect(Clamp(mx,bx+4,bx+breite-mw-4),Clamp(vorort.y-mh*.5f,by+4,by+hoehe-mh-4),mw,mh);
      u.Grund(ortstext.x,ortstext.y,mw,mh,Dunkel,.9f);
      u.Wort(f.s.markt.aussenmarkt.name,ortstext.center.x,ortstext.center.y,13,Gold,0,1,0,1,mw-10);
    }
    u.Scheibe(zx,zy-4,38,0x0b090f,.87f);
    u.Kreis(zx,zy,23,Linie,.73f);
    u.Wort("N",zx,zy-34,16,Gold,3,1);
    u.Strich(zx,zy-24,zx,zy+18,Gold);
    u.Strich(zx-21,zy,zx+21,zy,Linie);
    u.Stern(zx,zy,10,Gold);
    int near=-1;float min=11;
    foreach(var t in g.shrines){
       if(k.offen[t.id])continue;
       var a=Map(t.P);
       float dist=(u.Maus-a).magnitude;
       if(dist<min){near=t.id;min=dist;}
       int c=t.id==8?Wasser:t.id==2&&!f.Offen?Rot:t.id>8?0xb5c4ff:Gold;
       if(g.Bruch&&t.id>=22){u.Kreis(a.x,a.y,6,Wasser,.95f);u.Raute(a.x,a.y,2.4f,Wasser,1,true);} // sicherer Ausgang
       else u.Raute(a.x,a.y,t.id==8?5:3.4f,c,.93f,true);
    }
    int nahMarke=-1;float markenWeite=11;
    for(int i=0;i<k.marken.Count;i++){
       var a=Map(k.marken[i].ort);float dist=(u.Maus-a).magnitude;
       if(dist<markenWeite){nahMarke=i;markenWeite=dist;}
       u.Raute(a.x,a.y,6.4f,0x0b090f,1,true);u.Raute(a.x,a.y,4.6f,Elfen,1,true);
    }
    if(!auftragsAnsicht&&u.Taste(bx,by,breite,hoehe)){
       if(nahMarke>=0&&markenWeite<=min){var q=k.marken[nahMarke];Kartenort(q.ort,q.name);}
       else
       if(near>=0){var q=g.shrines[near];Kartenort(q.P,q.name,near==2?-1:near);}
       else{
          var punkt=(u.Maus-offset)/scale;
          string name="Eigene Wegmarke";
          foreach(var z in g.zones)if(z.Rand(punkt)<0){name=z.name;break;}
          Kartenort(punkt,name);
       }
       ton.Effekt("tap",.36f);
    }
    var vorher=Map(f.p.ort);
    if(gefunden)foreach(var v in kartenWeg){
       var a=Map(v);
       LinieVon(vorher,a,0x150f0b,.89f,4);LinieVon(vorher,a,0xffdb82,1,1.65f);vorher=a;
    }
    var sperre=new Rect[2*g.zones.Length+g.shrines.Length+9+Fahrt.MaxMarken];int sn=0;
    foreach(var m in k.marken)if(sn<Fahrt.MaxMarken){var a=Map(m.ort);sperre[sn++]=new Rect(a.x-9,a.y-9,18,18);}
    if(g.Bruch)sperre[sn++]=KartenLegende(bx+8,by+hoehe-8);
    if(ortstext.width>0)sperre[sn++]=ortstext;
    foreach(var t in g.shrines)if(!k.offen[t.id]){var a=Map(t.P);sperre[sn++]=new Rect(a.x-9,a.y-9,18,18);}
    {var a=Map(f.p.ort);sperre[sn++]=new Rect(a.x-17,a.y-17,34,34);}
    {var a=Map(kartenWahl.Value);sperre[sn++]=new Rect(a.x-15,a.y-15,30,30);}
    sperre[sn++]=new Rect(zx-42,zy-50,84,80);
    foreach(var z in g.zones){
       var a=Map(z.P);
       int vor=0;foreach(var w in g.bosses)if(w.zone==z.id)vor=w.id+1;
       if(vor>0){
          float r=z.r*scale*.266f;
          if(g.Bruch)u.Stern(a.x,a.y-8,r*.8f,k.tot[vor-1]?Wasser:Gold);
          else u.Atlas(g.Meer?"skippers":"faces",vor,2,2,a.x-r,a.y-r-8,2*r,2*r,.025f);
          u.Rahmen(a.x-r,a.y-r-8,2*r,2*r,k.tot[vor-1]?Wasser:Gold);
          if(k.tot[vor-1])u.Strich(a.x-r,a.y+r-8,a.x+r,a.y-r-8,Elfen,1,3);
       }
       if(vor>0){float rb=z.r*scale*.266f;sperre[sn++]=new Rect(a.x-rb-3,a.y-2*rb-11,2*rb+6,2*rb+6);}
    }
    // Fokus und die drei festen Marktorte im Bruch erhalten Vorrang.
    // Ein ruhender Mauszeiger darf den gewählten Namen nicht verdecken.
    var rang=new float[g.zones.Length];var gesetzt=new bool[g.zones.Length];
    var zielPunkt=kartenWahl.Value;
    for(int i=0;i<rang.Length;i++){
       var z=g.zones[i];
       float rr=z.r*scale;
       rang[i]=(z.Rand((u.Maus-offset)/scale)<0?1000:0)+(z.Rand(zielPunkt)<0?900:0)+(k.anker==z.id?800:0)+(z.Rand(f.p.ort)<0?700:0)+(k.gesehen[z.id]?20:0)+rr*.01f;
       if(g.Bruch&&z.id>=0&&z.id<3)rang[i]+=3400;
       if(i==kartenFokus)rang[i]+=8500;
       foreach(var w in g.bosses)if(w.zone==z.id)rang[i]+=300;
    }
    for(int durchlauf=0;durchlauf<g.zones.Length;durchlauf++){
       int bi=-1;
       for(int i=0;i<rang.Length;i++)if(!gesetzt[i]&&(bi<0||rang[i]>rang[bi]))bi=i;
       if(bi<0)break;
       gesetzt[bi]=true;
       var z=g.zones[bi];var a=Map(z.P);
       bool vorrang=rang[bi]>=700;
       float size=z.id==0?18:g.Bruch?14:16;
       float bw=Min(u.Breite(z.name,size,4)+16,breite*.47f);
       float bh=size*u.textSkala+8;
       float ex=(z.r+z.rx)*scale,ey=(z.r+z.rz)*scale;
       bool ok=false;Rect pos=default;
       for(int ring=0;ring<(gross?7:4)&&!ok;ring++){
          float ra=ring*14;
          for(int cnd=0;cnd<12&&!ok;cnd++){
             float dx=0,dy=0;
             float ox=ex+bw*.5f+3+ra,oy=ey+bh*.5f+2+ra;
             switch(cnd){
                case 0:dy=oy;break;case 1:dy=-oy;break;
                case 2:dx=ox;break;case 3:dx=-ox;break;
                case 4:dx=ox*.7f;dy=oy;break;case 5:dx=-ox*.7f;dy=oy;break;
                case 6:dx=ox*.7f;dy=-oy;break;case 7:dx=-ox*.7f;dy=-oy;break;
                case 8:dx=bw*.5f+ex*.4f;dy=oy;break;case 9:dx=-bw*.5f-ex*.4f;dy=oy;break;
                case 10:dx=bw*.5f+ex*.4f;dy=-oy;break;default:dx=-bw*.5f-ex*.4f;dy=-oy;break;
             }
             var kand=new Rect(a.x+dx-bw*.5f,a.y+dy-bh*.5f,bw,bh);
             if(kand.xMin<bx+4||kand.xMax>bx+breite-4||kand.yMin<by+4||kand.yMax>by+hoehe-4)continue;
             bool frei=true;
             for(int s=0;s<sn&&frei;s++)if(kand.Overlaps(sperre[s]))frei=false;
             if(frei){ok=true;pos=kand;}
          }
       }
       if(!ok){
          // An der nächsten freien Kante suchen. Für jede feste Höhe
          // wird zwischen den vorhandenen Namen und Symbolen geschoben.
          float klein=float.PositiveInfinity;
          float y0=by+4,ym=by+hoehe-bh-4,x0=bx+4,xm=bx+breite-bw-4;
          for(float yy=y0;yy<=ym;yy+=Max(6,bh*.25f)){
             float dy=yy+bh*.5f-a.y;
             if(dy*dy>=klein)continue;
             float xstart=Clamp(a.x-bw*.5f,x0,xm);
             for(int seiteK=-1;seiteK<=1;seiteK+=2){
                var r=new Rect(xstart,yy,bw,bh);
                for(int versuch=0;versuch<=sn;versuch++){
                   float alt=r.x;
                   for(int j=0;j<sn;j++)if(r.Overlaps(sperre[j]))r.x=seiteK>0?sperre[j].xMax+2:sperre[j].xMin-bw-2;
                   if(r.x<x0||r.x>xm)break;
                   if(alt==r.x){
                     float d=(r.center-a).sqrMagnitude;
                     if(d<klein&&(vorrang||d<125*125)){klein=d;pos=r;ok=true;}
                     break;
                   }
                }
             }
          }
       }
       if(!ok){
          if(!vorrang)continue;
          // Schwebe/Ziel/Standort: Name wird trotzdem gezeigt, unten am Ort und im Kartenrahmen gehalten.
          float px=Clamp(a.x,bx+4+bw*.5f,bx+breite-4-bw*.5f),py=Clamp(a.y+ey+bh*.5f+2,by+4+bh*.5f,by+hoehe-4-bh*.5f);
          pos=new Rect(px-bw*.5f,py-bh*.5f,bw,bh);
       }
       sperre[sn++]=new Rect(pos.x-2,pos.y-1,pos.width+4,pos.height+2);
       float cx=pos.center.x,cy=pos.center.y;
       bool markiert=bi==kartenFokus;
       u.NeunTeil("KnopfFlaeche",pos.x,pos.y,pos.width,pos.height,4,.25f,markiert?0x4b2d1c:0x1a1416,.93f,.93f,0x0c090d);
       u.NeunTeil("KnopfRahmen",pos.x,pos.y,pos.width,pos.height,4,.25f,markiert?0xffdca2:k.gesehen[z.id]?Wasser:Stil.Bronze,markiert?1:.6f);
       Beschriftung(z.name,cx,cy,size,markiert?Gold:k.gesehen[z.id]?Elfen:Text,4,1,.97f,bw-6);
    }
    var basePos=Map(f.p.ort);var goal=Map(kartenWahl.Value);
    u.Kreis(goal.x,goal.y,bewegungAus?10:10+Sin(uiZeit*4)*2,gefunden?Gold:Rot,.9f,26,1,1.58f);
    u.Raute(goal.x,goal.y,5,gefunden?Gold:Rot,1,true);
    u.Scheibe(basePos.x,basePos.y,6,0x09090c);
    u.Scheibe(basePos.x,basePos.y,4,Elfen);u.Kreis(basePos.x,basePos.y,8,Wasser);
    LinieVon(basePos,basePos+Fahrt.Richtung(f.p.winkel)*14,Elfen,.95f,1.6f);
    if(near>=0&&kartenFokus<0){
       float halb=gross?Min(breite*.47f,u.Breite(g.shrines[near].name,16,1)*.5f+14):94;
       float hoch=gross?10*u.textSkala+5:15;
       float xa=Clamp(u.mx,bx+halb+4,bx+breite-halb-4),ya=Clamp(u.my-hoch-14,by+hoch+5,by+hoehe-hoch-5);
       u.Grund(xa-halb,ya-hoch,halb*2,hoch*2,Dunkel,.95f);
       u.Wort(g.shrines[near].name,xa,ya,16,Elfen,1,1,0,1,2*halb-10);
    }
    float xx=x+871,yy1=by+11;
    if(gross){
       // Die Karte und ihr Maßstab bleiben unverändert. Rechts vom
       // Kartenrand ist bei großem Grad Platz für mehrere Zeilen.
       float b=seite-905,unten=y+774;
       u.Rubrik("Dein Ziel",xx,yy1);
       u.Wort(ziel.titel,xx,yy1+42,24,Elfen,4,0,0,1,b);
       float anfang=yy1+85;
       int grad=15;
       // Der dynamische Hinweis eines Auftrags kann länger als der Hauptweg
       // sein. Erst den verfügbaren Raum bis zum tatsächlichen Umbruch nutzen.
       float zeile=1.22f,grenze=unten-3*78-106-92;
       while(grad>10&&anfang+(u.Zeilen(ziel.hinweis,b,grad)-1)*grad*u.textSkala*zeile+26>grenze)grad--;
       float ende=u.Absatz(ziel.hinweis,xx,anfang,b,grad,Text,0,zeile);
       float knopf=Max(yy1+138,ende-grad*u.textSkala*zeile+26);
       if(u.Knopf("Ziel auf der Karte markieren",xx,knopf,b,46))MarkiereZiel();
       u.Rubrik(g.Meer?"Hafenwächter":"Hüter der Siegel",xx,knopf+72);
       float start=knopf+94;
       foreach(var boss in g.bosses){
          float cy=start+boss.id*78;
          bool over=u.Bereich(xx,cy,b,73);
          u.Mulde(xx,cy,b,73,.8f,over?0xffdca2:Stil.Bronze,over?.95f:.4f);
          if(g.Bruch)u.Stern(xx+34,cy+35,19,k.tot[boss.id]?Wasser:Gold);
          else u.Atlas(g.Meer?"skippers":"faces",boss.id+1,2,2,xx+5,cy+7,58,58,.028f);
          u.Wort(boss.name,xx+77,cy+20-5*(u.textSkala-1),19,Elfen,4,0,0,1,b-86);
          u.Wort(k.tot[boss.id]?"Besiegt":boss.id==2&&!f.Offen?"Zugang verschlossen":g.zones[boss.zone].name,
            xx+77,cy+54+4*(u.textSkala-1),14,k.tot[boss.id]?Wasser:Grau,0,0,0,1,b-86);
          if(u.Taste(xx,cy,b,73))Kartenort(g.zones[boss.zone].P,boss.name);
       }
       u.Rubrik("Wegmarke",xx,unten-101-12*(u.textSkala-1));
       if(g.Bruch)MarkenKnopf(xx+b-210,unten-120-10*(u.textSkala-1),210,38);
       u.Wort(kartenName,xx,unten-62-7*(u.textSkala-1),24,Elfen,4,0,0,1,b);
       u.Wort(gefunden?"Route bereit":"Hier führt noch kein Weg hin.",xx,unten-25+5*(u.textSkala-1),15,gefunden?Wasser:Rot,1,0,0,1,b);
       u.Wort("Klick setzt eine Wegmarke.   ·   WASD stoppt.",bx,unten-33,15,Grau,0,0,0,1,breite);
       u.Wort("Pfeile oder LB/RB   ·   "+fokus,bx,unten+9,15,Grau,0,0,0,1,breite-259);
       u.Wort("Eingabe oder A   ·   Hinlaufen",bx,unten+47,15,Grau,0,0,0,1,breite-259);
       if(g.Bruch&&u.Knopf(auftragsAnsicht?TN(Bel.Auftraege)+"    Karte":TN(Bel.Auftraege)+"    Aufträge",
           bx+breite-244,unten,244,56,auftragsAnsicht)&&!auftragsTaste)auftragsAnsicht=!auftragsAnsicht;
       float teil=(b-16)*.5f;
       if(g.Bruch){if(u.Knopf("Zurück",xx,unten,teil,56))Fortfahren();}
       else if(u.Knopf(TN(Bel.Buch)+"    Buch",xx,unten,teil,56))Fenster("buch");
       if((u.Knopf("Hinlaufen",xx+teil+16,unten,teil,56,true,gefunden)||Laufbestaetigung())&&f.Weg(kartenWahl.Value,kartenAuftrag))Fortfahren();
       if(auftragsAnsicht)Auftragsliste(bx,by,breite,hoehe);
       return;
    }
    u.Rubrik("Dein Ziel",xx,yy1);
    u.Wort(ziel.titel,xx,yy1+33,24,Elfen,4,0,0,1,374);
    u.Absatz(ziel.hinweis,xx,yy1+68,367,15,Text);
    if(u.Knopf("Ziel auf der Karte markieren",xx,yy1+122,378,40))MarkiereZiel();
    u.Rubrik(g.Meer?"Hafenwächter":"Hüter der Siegel",xx,yy1+201);
    foreach(var b in g.bosses){
       float cy=yy1+224+b.id*75;
       bool over=u.Bereich(xx,cy,378,68);
       u.Mulde(xx,cy,378,68,.8f,over?0xffdca2:Stil.Bronze,over?.95f:.4f);
       if(g.Bruch)u.Stern(xx+34,cy+34,19,k.tot[b.id]?Wasser:Gold);
       else u.Atlas(g.Meer?"skippers":"faces",b.id+1,2,2,xx+5,cy+5,58,58,.028f);
       u.Wort(b.name,xx+77,cy+21,19,Elfen,4);
       u.Wort(k.tot[b.id]?"Besiegt":b.id==2&&!f.Offen?"Zugang verschlossen":g.zones[b.zone].name,xx+77,cy+46,14,k.tot[b.id]?Wasser:Grau);
       if(u.Taste(xx,cy,378,68))Kartenort(g.zones[b.zone].P,b.name);
    }
    u.Rubrik("Wegmarke",xx,yy1+484);
    if(g.Bruch)MarkenKnopf(xx+218,yy1+467,160,34);
    u.Wort(kartenName,xx,yy1+519,24,Elfen,4,0,0,1,372);
    u.Wort(gefunden?"Route bereit":"Hier führt noch kein Weg hin.",xx,yy1+552,15,gefunden?Wasser:Rot,1);
    u.Wort("Pfeile oder LB/RB   ·   "+fokus+"      Eingabe oder A   ·   Hinlaufen",bx,y+729,15,Grau,0,0,0,1,g.Bruch?590:breite);
    u.Wort("Klick setzt eine Wegmarke.    ·    WASD stoppt.",bx,y+754,15,Grau,0,0,0,1,g.Bruch?590:breite);
    if(g.Bruch&&u.Knopf(auftragsAnsicht?TN(Bel.Auftraege)+"    Karte":TN(Bel.Auftraege)+"    Aufträge",bx+breite-200,y+723,200,43,auftragsAnsicht)&&!auftragsTaste)auftragsAnsicht=!auftragsAnsicht;
    if(g.Bruch){if(u.Knopf("Zurück",xx,y+723,132,43))Fortfahren();}
    else if(u.Knopf(TN(Bel.Buch)+"    Buch",xx,y+723,132,43))Fenster("buch");
    if((u.Knopf("Hinlaufen",xx+144,y+723,234,43,true,gefunden)||Laufbestaetigung())&&f.Weg(kartenWahl.Value,kartenAuftrag))Fortfahren();
    if(auftragsAnsicht)Auftragsliste(bx,by,breite,hoehe);
 }
}
}
