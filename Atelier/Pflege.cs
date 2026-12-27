using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A take supplies the hand shape and the body's centre of mass. Timing,
// grip and the contact point follow the garment on the active rig.
public sealed partial class Pflege:IDisposable {
 public enum Typ { Frei,Bund,Schleppe,Schulter,Arm,Zier,Ziehen }
 public readonly Spielerin h;
 public readonly Skelett r;
 public Typ job;
 public float t,warte,dauer,ablauf,abstand,hub,spitze,druck,glatt,hebe,reibung=1;
 public float last=1;
 public int seite,erfolge;
 public int versuche;
 public string hinweis;
 public bool belegt,automatik=true;
 // Optional pro Figur gesetzte Weltauflage: (x, z, Deckenhöhe) -> tatsächliche Bodenhöhe in Weltkoordinaten.
 public Func<float,float,float,float> Weltboden;
 public bool Beschaeftigt=>job!=Typ.Frei;
 string take;
 readonly int[] oben=new int[2],ellenbogen=new int[2],hand=new int[2],schenkel=new int[2];
 readonly Vector3[] griff=new Vector3[2];
 public Vector3 punkt,ziel;
 public Gewebe.Bahn saum;
 Vector3 ruht,ansatzWelt;
 bool imRaum;
 float verschub,aktiv;
 static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 static float Puls(float a,float b,float c,float d,float t)=>S(a,b,t)*(1-S(c,d,t));
 public Pflege(Spielerin h){
   this.h=h;r=h.rig;
   for(int s=0;s<2;s++){
      string end=s==0?"_l":"_r";
      oben[s]=r.mass.nr["upperarm"+end];ellenbogen[s]=r.mass.nr["lowerarm"+end];hand[s]=r.mass.nr["hand"+end];
      schenkel[s]=r.mass.nr["thigh"+end];
      griff[s]=Daten.V(r.mass.griff,3*s);
   }
   BortenBereit();
 }
 public Vector3 Griff(int s)=>r.stelle[hand[s]]+r.drehung[hand[s]]*griff[s]+Vector3.up*r.hoehe;
 public string Ablauftext(){
    if(!Beschaeftigt)return hinweis??"Bereit";
    string se=seite==0?"links":"rechts";
    if(belegt)return "Wartet auf freie Hände";
    if(job==Typ.Bund){
      string text=warte>0?"Rutscht":t<1?"Annähern":t<1.36f?"Greifen":t<2.77f?"Hochziehen":t<3.36f?"Glattstreichen":"Loslassen";
      return text+" · "+se;
    }
    if(job==Typ.Schleppe)return (warte>0?"Verhakt":t<1.21f?"Naht greifen":t<1.95f?"Zurechtrücken":"Loslassen")+" · "+se;
    if(job==Typ.Ziehen)return (t<.67f?"Annähern":t<1.18f?"Fassen":t<2.126f?"Anheben":t<2.59f?"Halten":t<2.97f?"Freigeben":"Nachfedern")+" · "+se;
    if(warte>0)return "Zwei freie Enden";
    if(heizen)return warmreiben?"Enden anwärmen":"Band noch gefroren";
    return (t<.73f?"Auffangen":t<1.67f?"Enden fassen":t<2.54f?"Überkreuzen":t<3.46f?"Durchziehen":t<4.43f?"Festziehen":"Knoten prüfen")+" · "+se;
 }
 public bool heizen;
 public bool Beginne(Typ typ,int s,float kraft=1,Vector3? ort=null,int index=-1){
    if(Beschaeftigt||typ==Typ.Frei||s<0||s>1)return false;
    string key;
    float delay=0,zeit=0;
    if(typ==Typ.Bund){
      if(!h.lagen[4]){hinweis="Zuerst Strümpfe anlegen";return false;}
      key="bund";delay=.94f;zeit=4.49f;
      h.strick.seiten[s].Rutschen(kraft);versuche=0;
    }else if(typ==Typ.Schleppe){
      int j=s==0?2:1;
      if(!h.lagen[2]||h.gewebe.bahnen[j].ab){hinweis="Zuerst Schleppe anlegen";return false;}
      saum=h.gewebe.bahnen[j];
      saum.gehalten=index<0?saum.w*RoundToInt(saum.ny*.39f)+saum.nx:Clamp(index,saum.w,saum.p.Length-1);
      ruht=ort??saum.p[saum.gehalten];
      saum.aussen=imRaum=ort.HasValue;ansatzWelt=h.ort.position;
      saum.gefangen=true;saum.hakt=imRaum?h.ort.InverseTransformPoint(ruht):ruht;
      key="saum";delay=1.13f;zeit=2.91f;
    }else{
      if(!BandBeginnen(typ,s))return false;
      switch(typ){
       case Typ.Schulter:key="knoten";break;
       case Typ.Ziehen:key="zug";break;
       case Typ.Arm:key="armband";break;
       default:key="zierrand";break;
      }
      zeit=typ==Typ.Ziehen?4.26f:5.86f;
      delay=typ==Typ.Schulter?.065f:0;
    }
    job=typ;seite=s;take=key+(s==0?"_l":"_r");dauer=zeit;
    t=ablauf=0;warte=delay;abstand=hub=spitze=hebe=druck=glatt=0;
    hinweis=null;belegt=false;aktiv=0;return true;
 }
 Typ letzteArbeit;
 void Frei(){
    if(saum!=null){saum.gefangen=saum.aussen=false;if(!imRaum||t>1.91f)saum.senkung=0;saum=null;}
    var b=h.strick.seiten[seite];
    b.griff=b.streichen=b.zug=0;verschub=0;
    letzteArbeit=job;job=Typ.Frei;belegt=heizen=false;take=null;
    hebe=druck=glatt=0;Abschluss();
 }
 public void Neu(){
    Frei();sitz.Leeren();t=ablauf=warte=0;versuche=schadensstufe=0;
    foreach(var b in h.strick.seiten)b.Reset();
    h.gewebe.Reset();h.kerben?.Neu(true);BortenNeu();h.schaden?.Ersetzen(true);
    hinweis="Neues Teststück";h.Anziehen();
 }
 public void Teststueck(){
    Frei();sitz.Neu();t=ablauf=warte=0;versuche=schadensstufe=0;
    foreach(var b in baender){
      bool getragen=b.gruppe==0?h.lagen[0]:b.gruppe==1?!h.lagen[0]:b.gruppe==2?h.lagen[3]:!h.lagen[0]&&!h.lagen[1];
      if(getragen)b.Neu();
    }
    h.kerben?.Neu(false);
    if(h.lagen[4])foreach(var bund in h.strick.seiten)bund.Reset();
    foreach(var bahn in h.gewebe.bahnen)if(h.lagen[bahn.lage])bahn.Neu();
    foreach(var z in h.klima.teile){
      if(h.futter.oben||h.futter.unten)z.futter.Leeren();
      if(h.lagen[0]||h.lagen[1]||h.lagen[3])z.stoff.Leeren();
    }
    h.klima.Aktualisiere();h.schaden?.Ersetzen(false);
    hinweis="Getragene Stücke ersetzt";h.Anziehen();
 }
 public void Abbruch(){Frei();hinweis="Griff gelöst";}
 public float Belastung=>Beschaeftigt&&t>.08f&&!belegt?.23f:0;
 public void Bewegung(ref string key,ref float wert,float dt,ref bool loop,ref float uebergang){
   bool frei=imFeld?freiImFeld:key=="atelier"||key=="ruhe";
   if(!Beschaeftigt){
     if(!imFeld&&automatik&&dt>0&&h.lagen[4]&&!frei&&(key=="laufen"||key=="mond"||key=="tango")){
       aktiv+=dt*(key=="laufen"?1.5f:1);
       if(aktiv>14.68f+(h.id*3+erfolge)%6)Beginne(Typ.Bund,(erfolge+h.id)%2,.66f);
     }
     return;
   }
   if(job==Typ.Bund&&!h.lagen[4]||job==Typ.Schleppe&&(!h.lagen[2]||saum.ab)||!NochGetragen()){Abbruch();return;}
   ablauf+=dt;
   var b=h.strick.seiten[seite];
   if(job==Typ.Schleppe){
     saum.hakt=imRaum?h.ort.InverseTransformPoint(ruht):ruht+new Vector3(seite==0?-.159f:.159f,.079f,-.117f)*S(0,.51f,ablauf);
     if(ablauf>.748f||imRaum&&((ansatzWelt-h.ort.position).sqrMagnitude>.1369f||!saum.Vorhanden(saum.gehalten)))saum.gefangen=false;
     if(imRaum&&saum.gefangen)verschub=Max(verschub,Min(.034f,.101f*Vector3.Distance(h.ort.position,ansatzWelt)));
     verschub=Min(.034f,verschub+dt*(saum.gefangen?.052f:0));
     saum.senkung=verschub;
   }
   float momentan=Min(warte,dt);
   warte-=momentan;dt-=momentan;
   if(warte>0)return;
   belegt=!frei;
   if(belegt){
      if(job==Typ.Bund){
        if(t<2.98f)t=0;else {Frei();return;}
        b.griff=b.streichen=b.zug=0;
      }else if(job==Typ.Schleppe){if(t>1.93f){Frei();return;}t=0;}
      else if(t>0){Abbruch();return;}
      return;
   }
   float speed=Tempo(dt);
   t+=dt*speed;
   if(t>dauer){
     if(job==Typ.Bund&&b.gleiten>.012f&&versuche<2){
       t=0;warte=.63f;b.griff=b.zug=b.streichen=0;++versuche;return;
     }
     hinweis=job==Typ.Bund?b.gleiten>.012f?"Griff abgerutscht":"Strumpf gerichtet":job==Typ.Schleppe?"Schleppe frei":job==Typ.Ziehen?"Band freigegeben":"Verknotet und gerafft";
     ++erfolge;Frei();return;
   }
   if(job==Typ.Bund){
     druck=Puls(1.002f,1.355f,3.213f,3.519f,t);hebe=S(1.36f,2.826f,t);glatt=S(2.738f,3.325f,t);
     b.griff=druck;b.zug=hebe;b.streichen=glatt;b.bogen=.577f+.054f*glatt;
   }
   if(job==Typ.Schleppe){
     druck=Puls(.99f,1.21f,1.87f,2.13f,t);hebe=Puls(1.21f,1.41f,1.76f,1.94f,t);
     saum.senkung=verschub=Max(0,verschub-dt*.119f*hebe);
   }
   key=take;wert=Max(0,t-r.Clip(take).vorlauf);loop=false;uebergang=job==Typ.Schulter?.221f:.389f;
 }
 public void Greife(Gestrick.Bund band){
    if(!Beschaeftigt||belegt||job!=Typ.Bund||band.seite!=seite||druck<=0)return;
    var a=h.strick.atlas;
    float u=band.bogen,v=.862f-band.Versatz(u);
    if(!a.Suche(seite,u,v,out var p,out var n))return;
    ziel=p+n*(.011f+.0127f*druck+.0043f*hebe*(1-glatt));
    Arm(seite,ziel,druck);
    // Close the supporting fingers in their own measured joint planes.
    // Leave the index pad, thumb opposition and wrist target unchanged.
    var handEnd=seite==0?"_l":"_r";
    // Fingers close only as far as the hand actually reaches the welt.
    float naehe=1f-S(.012f,.039f,Vector3.Distance(ziel,Griff(seite)));
    float rolle=(h.id==2?25f:h.id==0?22f:23f)*druck*naehe*(1f-.313f*glatt);
    Krumme("middle",handEnd,rolle);
    Krumme("ring",handEnd,rolle*.453f);
    Krumme("pinky",handEnd,rolle*.113f);
    r.Anwenden();
    punkt=Griff(seite);
    abstand=Vector3.Distance(ziel,punkt);
    spitze=Max(spitze,abstand*druck);
    // Let go if a changed pose has carried the hand off the welt.
    if(abstand>.039f&&druck>.94f)band.griff=0;
 }
 void Krumme(string name,string ende,float winkel){
    int a=r.mass.nr[name+"_01"+ende],b=r.mass.nr[name+"_02"+ende],c=r.mass.nr[name+"_03"+ende];
    var n=Vector3.Cross(r.stelle[b]-r.stelle[a],r.stelle[c]-r.stelle[b]);
    if(n.sqrMagnitude<1e-10f)return;
    n.Normalize();
    r.DreheUm(a,Quaternion.AngleAxis(winkel*.22f,n));
    r.DreheUm(b,Quaternion.AngleAxis(winkel,n));
    r.DreheUm(c,Quaternion.AngleAxis(winkel*.54f,n));
 }
 public void Arm(int j,Vector3 p,float w){
   int id=hand[j];
   Quaternion q=r.drehung[id];
   var delta=Vector3.ClampMagnitude(p-Griff(j),.073f);
   var ziel=r.stelle[id]+delta;
   r.Kette(oben[j],ellenbogen[j],id,ziel,r.stelle[ellenbogen[j]],w);
   r.DreheUm(id,q*Quaternion.Inverse(r.drehung[id]));
   r.Anwenden();
 }
 // Wie Arm, aber für weite Wege (An- und Ausziehen): ganze Armkette, ohne die 7-cm-Grenze der Feinarbeit.
 public void Fuehre(int j,Vector3 p,float w){
   int id=hand[j];var q=r.drehung[id];
   var ziel=r.stelle[id]+Vector3.ClampMagnitude(p-Griff(j),.75f);
   r.Kette(oben[j],ellenbogen[j],id,ziel,r.stelle[ellenbogen[j]],w);
   r.DreheUm(id,q*Quaternion.Inverse(r.drehung[id]));r.Anwenden();
 }
 partial void BortenBereit();
 partial void BortenNeu();
 partial void Abschluss();
 partial void Nacharbeit(float dt);
 partial void Ausziehen();
 bool NochGetragen(){bool ok=true;Pruefe(ref ok);return ok;}
 float Tempo(float dt){float v=1;Klima(dt,ref v);return v;}
 partial void Pruefe(ref bool ok);
 partial void Klima(float dt,ref float speed);
 public void Kontakt(float dt){Nacharbeit(dt);}
 public void Dispose(){Weltboden=null;Ausziehen();}
}
}
