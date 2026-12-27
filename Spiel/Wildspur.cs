using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Ausgabe der Beobachtung an TalfaunaPose: Rumpf, Flügel und Ohren bleiben
// getrennte Bewegungen; warnung ist die sichtbare Nähe-Reaktion.
public struct WildspurRegung {
 public float rumpf,fluegel,ohren,warnung;
}

// Gewaltfreie Beobachtung der vorhandenen Talfauna. Die drei Artenschlüssel
// kommen ausschließlich aus dem Artenbuch. Jedes vorhandene Tier hat einen
// eigenen Bodenhinweis und einen eigenen Beobachtungszustand; gespeichert
// werden nur die einmaligen Nachweise und Hinweise des Kapitels.
public sealed class Wildspur : IDisposable {
 const int Kennung=0x5719,BitNachweis=0,BitHinweis=3,BitAbschluss=6;
 const float RingHoehe=.068f;
 sealed class Tier {
   public int nr,art;
   public Vector2 hinweisOrt,vorgabe;
   public bool hinweisGelesen,gewarnt,aktiv,rueckzug,sicht,imFenster,zuNah,bewegt;
   public float entfernung,bewegung,fortschritt,pause;
   public string abbruch="";
   public int abbrueche,warnungen,rueckzuege,rueckkehren;
   public WildspurRegung regung;
 }
 readonly TalfaunaTal tal;
 readonly Tier[] tiere;
 Lichtschrift licht;
 int zustand;
 bool beendet,begruesst,lichtVersucht;
 float uhr,naechsteInfo,naechsteErinnerung;

 internal Wildspur(Fahrt f,TalfaunaTal t){
   tal=t;
   if(f==null||f.g==null||t==null)return;
   Laden(f);
   int n=t.tiere.Count;
   tiere=new Tier[n];
   for(int i=0;i<n;i++){
      var a=t.tiere[i];
      var z=tiere[i]=new Tier{nr=a.nr,art=a.art};
      z.hinweisOrt=HinweisPunkt(f.g,a,a.art);
      z.vorgabe=a.ort;
      z.hinweisGelesen=Hinweis(a.art);
   }
   naechsteErinnerung=46f;
 }
 public int Anzahl=>tiere==null?0:tiere.Length;

 public static string ArtenSchluessel(int art){
   switch(art){
     case 0:return "tier.corvus_corax";
     case 1:return "tier.lepus_europaeus";
     case 2:return "tier.bergfalter";
     default:return null;
   }
 }
 static string Name(int art){
   string id=ArtenSchluessel(art);
   ArtenEintrag e=null;
   if(id!=null&&Artenbuch.Suche(id,out e)&&e!=null)return e.Name;
   return null;
 }
 static float Nah(int art){
   switch(art){case 0:return 6.5f;case 1:return 3.2f;default:return 2.3f;}
 }
 static float Fern(int art){
   switch(art){case 0:return 21f;case 1:return 12f;default:return 6.5f;}
 }
 static float NahFern(int art){
   switch(art){case 0:return 7.5f;case 1:return 4f;default:return 2.6f;}
 }
 static float Dauer(int art){
   switch(art){case 0:return 2.4f;case 1:return 2f;default:return 1.6f;}
 }
 static float RingRadius(int art){
   switch(art){case 0:return .46f;case 1:return .36f;default:return .26f;}
 }
 static int RingFarbe(int art){
   switch(art){case 0:return 0xcbd7ea;case 1:return 0xf0c06a;default:return 0xd7a8ff;}
 }
 static string HinweisText(int art){
   switch(art){
     case 0:return "Futterreste: Hier fressen Kolkraben.";
     case 1:return "Eine Sasse im Gras: Hier ruht ein Feldhase.";
     default:return "Flügelstaub an Blüten: Hier fliegt der Bergfalter.";
   }
 }
 static Vector2 Dir(float w)=>new Vector2(Sin(w),Cos(w));

 static Vector2 HinweisPunkt(Gebiet g,TalfaunaTier t,int art){
   // Vom vertrauten Futterplatz aus (beim Erzeugen gleich heim): nach dem Laden bleibt der Hinweis an seinem Ort.
   if(g==null||t==null||art<0||art>2)return t==null?Vector2.zero:t.futter;
   float r=Nah(art)+1.9f+.18f*(t.nr%4);
   float start=t.winkel+1.3f+(t.nr%9)*.7f;
   for(int k=0;k<24;k++){
      float a=start+k*2.399963f;
      var p=t.futter+Dir(a)*(r+.22f*(k%3));
      if(g.Frei(p,.18f,true)&&!g.Tor(p,.55f))return p;
   }
   return g.Nahe(t.futter+Dir(start)*r,.18f,true,t.futter);
 }
 static bool Sichtbar(Camera cam,Vector3 ort){
   if(cam==null)return true;
   var vp=cam.WorldToViewportPoint(ort);
   return vp.z>0f&&vp.x>=-.06f&&vp.x<=1.06f&&vp.y>=-.06f&&vp.y<=1.06f;
 }
 static bool Rueckzug(TalfaunaTier t,float d){
   if(t.art==2)return t.heben>.45f&&d<2.9f;
   return t.unterwegs&&t.flieht;
 }
 static bool TierBewegt(TalfaunaTier t){
   switch(t.art){
     case 0:return t.unterwegs||t.ruft||t.picke>0f||t.heben>.05f||t.ausbreiten>.01f||Abs(t.flattern)>.05f;
     case 1:return t.unterwegs||t.picke>0f||t.folgend>.01f||t.heben>.05f||t.knick>.01f;
     case 2:return Abs(t.flattern)>.05f||t.heben>.05f||t.unterwegs;
     default:return false;
   }
 }
 void Laden(Fahrt f){
   zustand=0;
   if(f==null||f.k==null)return;
   int roh=f.k.werk;
   if(((roh>>16)&0xFFFF)==Kennung)zustand=roh&0xFFFF;
 }
 public void Sichern(Fahrt f){
   if(f==null||f.k==null)return;
   f.k.werk=(Kennung<<16)|(zustand&0xFFFF);
 }
 bool Hat(int bit)=>(zustand&(1<<bit))!=0;
 bool Setze(int bit,Fahrt f){
   if((zustand&(1<<bit))!=0)return false;
   zustand|=1<<bit;
   if(f!=null){Sichern(f);f.geaendert=true;}
   return true;
 }
 public bool Nachgewiesen(int art)=>art>=0&&art<3&&Hat(BitNachweis+art);
 public bool Hinweis(int art)=>art>=0&&art<3&&Hat(BitHinweis+art);
 public int Nachweise=>(Nachgewiesen(0)?1:0)+(Nachgewiesen(1)?1:0)+(Nachgewiesen(2)?1:0);
 public int Hinweise=>(Hinweis(0)?1:0)+(Hinweis(1)?1:0)+(Hinweis(2)?1:0);
 bool Sage(Fahrt f,string text,float sperre=.65f,bool wichtig=false){
   if(f==null||f.k==null||string.IsNullOrEmpty(text))return false;
   if(!wichtig&&(uhr<naechsteInfo||f.k.gefahr>0))return false; // Im Kampf zählen Tierhinweise nicht (O72).
   naechsteInfo=uhr+sperre;
   f.Anstoss("tierinfo",f.p.ort,id:wichtig?1:0,text:text);
   return true;
 }
 void Zeichne(Fahrt f,Tier z){
   if(licht==null||f==null||f.g==null||z==null||z.art<0||z.art>2)return;
   if((f.p.ort-z.hinweisOrt).sqrMagnitude>30f*30f)return;
   float puls=.5f+.5f*Sin(uhr*2.1f+z.nr*.7f);
   float r=RingRadius(z.art)*(1f+.07f*puls);
   float a=z.hinweisGelesen?.22f:.62f+.18f*puls;
   int c=RingFarbe(z.art);
   licht.Ring(z.hinweisOrt,r,c,a,RingHoehe,.055f);
   if(!z.hinweisGelesen){
      var p=f.g.Szene(z.hinweisOrt,RingHoehe+.14f+.04f*puls);
      licht.Punkt(p,.045f,c,.55f+.25f*puls,0);
   }
 }
 WildspurRegung RegungAus(Fahrt f,TalfaunaTier t,Tier z,bool sicht,bool imFenster,bool zuNah,bool rueck){
   var r=new WildspurRegung();
   bool ruhig=f!=null&&f.p!=null&&f.p.hp>0&&f.p.aktion<=0&&(f.k==null||f.k.gefahr<=0);
   bool schlaeft=t.art<2&&t.lage==2;
   bool schau=sicht&&imFenster&&!zuNah&&!rueck&&ruhig&&!schlaeft;
   if(schau){
      r.rumpf=.55f;
      if(z.art==1)r.ohren=1f;
      else r.fluegel=1f;
   }
   if(zuNah||rueck)r.warnung=1f;
   return r;
 }
 void Schritt(Fahrt f,Camera cam,TalfaunaTier t,Tier z,float dt){
   int art=z.art;
   float d=Vector2.Distance(f.p.ort,t.ort);
   z.entfernung=d;
   float v=(t.ort-z.vorgabe).magnitude/Max(dt,.0001f);
   z.bewegung=v;
   bool bewegtJetzt=v>.055f||TierBewegt(t);
   z.vorgabe=t.ort;
   float nah=Nah(art),fern=Fern(art),min=NahFern(art),dauer=Dauer(art);
   bool zuNah=d<nah;
   z.zuNah=zuNah;
   bool schlaeft=t.art<2&&t.lage==2;
   var ort=f.g.Szene(t.ort,t.hoch);
   bool imBild=Sichtbar(cam,ort);
   bool sicht=imBild;
   if(sicht&&d<=fern*1.2f&&!(t.art==0&&t.unterwegs&&t.fliegt))
      sicht=f.g.Direkt(f.p.ort,t.ort,.045f,f.Offen);
   z.sicht=sicht;
   bool imFenster=d>=min&&d<=fern;
   z.imFenster=imFenster;
   bool rueck=Rueckzug(t,d);

   if(!z.hinweisGelesen&&f.p.hp>0&&(f.p.ort-z.hinweisOrt).sqrMagnitude<=1.6f*1.6f){
      z.hinweisGelesen=true;
      bool neu=Hinweis(art)?false:Setze(BitHinweis+art,f);
      if(neu)Sage(f,HinweisText(art),.9f,true);
   }

   if(zuNah){
      if(!z.gewarnt){
         z.gewarnt=true;z.warnungen++;
         bool warAktiv=z.aktiv&&!Nachgewiesen(art);
         if(z.aktiv||z.fortschritt>0){
            z.aktiv=false;z.abbruch="zu nah";z.abbrueche++;z.fortschritt=0;z.bewegt=false;
         }
         z.pause=Max(z.pause,2.2f);
         Sage(f,Name(art)+(warAktiv?" gestört. Halte mehr Abstand.":": Halte mehr Abstand."),.7f);
      }
   }else if(z.gewarnt&&d>nah*1.18f)z.gewarnt=false;

   if(rueck){
      if(!z.rueckzug){
         z.rueckzug=true;z.rueckzuege++;
         if(z.aktiv||z.fortschritt>0){
            z.aktiv=false;z.abbruch="Rückzug";z.abbrueche++;z.fortschritt=0;z.bewegt=false;
         }
         z.pause=Max(z.pause,1.1f);
         if(d<28f)Sage(f,Name(art)+" zieht sich zurück.",.7f);
      }
   }else if(z.rueckzug&&!t.unterwegs&&t.flucht<=.001f&&t.aufmerksam<=.02f&&(art!=2||t.heben<=.08f)){
      z.rueckzug=false;z.rueckkehren++;
      if(d<32f)Sage(f,Name(art)+" ist wieder da.",.7f);
   }

   if(z.pause>0)z.pause=Max(0f,z.pause-dt);
   bool bereit=sicht&&imFenster&&!rueck&&!zuNah&&!schlaeft&&f.p.hp>0&&f.p.aktion<=0&&(f.k==null||f.k.gefahr<=0);
   if(bereit&&z.pause<=0){
      if(!z.aktiv){
         z.aktiv=true;z.bewegt=false;z.fortschritt=0;
         Sage(f,Name(art)+" entdeckt. Bleib ruhig stehen.",.7f);
      }
      if(bewegtJetzt)z.bewegt=true;
      z.fortschritt=Min(dauer,z.fortschritt+dt);
      if(z.fortschritt>=dauer&&z.bewegt){
         if(!Nachgewiesen(art)){
            Setze(BitNachweis+art,f);
            if(Nachweise>=3&&!Hat(BitAbschluss)){
               Setze(BitAbschluss,f);
               Sage(f,Name(art)+" beobachtet. Auftrag des Wildhüters erfüllt.",1.2f,true);
            }else{
               Sage(f,Name(art)+" beobachtet  ·  "+Nachweise+" von 3",1f,true);
            }
         }else{
            z.fortschritt=dauer;
         }
      }
   }else if(z.aktiv){
      string grund=!sicht?"Sichtkontakt verloren":zuNah?"zu nah":rueck?"Rückzug":schlaeft?"Ruhezeit":
         f.p.aktion>0?"Aktion":(f.k!=null&&f.k.gefahr>0)?"Kampf":d>fern?"Entfernung zu groß":"zu nah";
      bool melden=z.fortschritt>=.2f&&!Nachgewiesen(art);
      z.aktiv=false;z.abbruch=grund;z.abbrueche++;z.fortschritt=0;z.bewegt=false;
      z.pause=Max(z.pause,.9f);
      if(melden)Sage(f,"Beobachtung abgebrochen: "+grund+".",.7f);
   }else if(z.fortschritt>0)z.fortschritt=0;

   z.regung=RegungAus(f,t,z,sicht,imFenster,zuNah,rueck);
 }

 public void Verbergen(){licht?.Leeren();} // in Szenen sind die Bodenringe aus
 public void Tick(Fahrt f,Camera cam,float dt){
   if(beendet||f==null||f.g==null||tal==null||tiere==null)return;
   if(dt>0)uhr+=Min(dt,.25f);
   bool zeichnen=cam!=null;
   if(zeichnen&&!lichtVersucht){
      lichtVersucht=true;
      try{licht=new Lichtschrift();}catch(Exception){licht=null;}
   }
   if(zeichnen&&licht!=null)licht.Beginn(cam,f.g);
   int n=Min(tiere.Length,tal.tiere.Count);
   if(dt<=0){
      if(zeichnen&&licht!=null){
         for(int i=0;i<n;i++)if(tiere[i]!=null&&tiere[i].art>=0&&tiere[i].art<=2)Zeichne(f,tiere[i]);
         licht.Ende();
      }
      return;
   }
   float schritt=Min(dt,.25f);
   if(!begruesst&&f.k!=null&&f.k.gefahr<=0&&f.p.hp>0){
      begruesst=true;
      if(Nachweise>=3)Sage(f,"Auftrag des Wildhüters erfüllt: alle drei Arten beobachtet.",0f,true);
      else Sage(f,"Auftrag des Wildhüters: Beobachte Kolkrabe, Feldhase und Bergfalter.",0f,true);
   }
   for(int i=0;i<n;i++){
      var t=tal.tiere[i];var z=tiere[i];
      if(t==null||z==null||z.art<0||z.art>2)continue;
      Schritt(f,cam,t,z,schritt);
      if(zeichnen&&licht!=null)Zeichne(f,z);
   }
   if(zeichnen&&licht!=null)licht.Ende();
   if(f.k!=null&&f.k.gefahr<=0&&Nachweise<3&&uhr>=naechsteErinnerung){
      if(Sage(f,"Wildhüter-Auftrag: "+Nachweise+"/3 Arten beobachtet, "+Hinweise+"/3 Bodenhinweise gelesen.",1.2f))
         naechsteErinnerung=uhr+46f;
   }
 }

 public bool IstAktiv(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null&&tiere[tier].aktiv;
 public float Fortschritt(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].fortschritt:0f;
 public float Entfernung(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].entfernung:0f;
 public bool Sichtkontakt(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null&&tiere[tier].sicht;
 public bool Bewegt(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null&&tiere[tier].bewegt;
 public bool HinweisGelesen(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null&&tiere[tier].hinweisGelesen;
 public bool Gewarnt(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null&&tiere[tier].gewarnt;
 public bool Zurueckgezogen(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null&&tiere[tier].rueckzug;
 public string Abbruch(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].abbruch:"";
 public int Abbrueche(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].abbrueche:0;
 public int Warnungen(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].warnungen:0;
 public int Rueckzuege(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].rueckzuege:0;
 public int Rueckkehren(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].rueckkehren:0;
 public Vector2 HinweisOrt(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].hinweisOrt:default(Vector2);
 public WildspurRegung Regung(int tier)=>tier>=0&&tiere!=null&&tier<tiere.Length&&tiere[tier]!=null?tiere[tier].regung:default(WildspurRegung);

 public void Dispose(){
   if(beendet)return;
   beendet=true;licht?.Dispose();licht=null;
 }
}
}
