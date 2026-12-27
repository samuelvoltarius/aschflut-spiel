using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Fahrt {
 public class Gastspiel {
   public string art="watch",text="";
   public readonly Erschoepfung.Zustand kraft=new Erschoepfung.Zustand();
   public float start,besuch,bis,sperre,alarm=-1,naechste,geste,nicken,winkel=.611f,ziel;
   public bool nah;
   public int anzahl;
   public Dictionary<string,float> gesagt=new Dictionary<string,float>();
 }
 public Gastspiel geselle;
 partial void Ankunft(){geselle=new Gastspiel();}
 public int Bits()=>(e.geloest[0]?1:0)+(e.geloest[1]?2:0)+(e.geloest[2]?4:0);
 public string Stimme(string name)=>(g.Meer?"kai":"docht")+name;
 public int Empfehlung(bool pruefe=true){
   float beste=-10000;int wichtig=-1;
   var route=pruefe?new List<Vector2>():null;
   for(int i=0;i<3;i++){
     var ziel=Spur(i);
     if(ziel==null||k.offen[ziel.id])continue;
     bool begonnen=i==1?e.samen>0:i==0&&e.runde>0;
     float wert=(e.verfolge==i?200:0)+(begonnen?100:0)+(i==1&&p.hp<fx.hp*.55f?55:0)-Vector2.Distance(p.ort,ziel.P);
     if(wert<=beste||pruefe&&!g.suche.Finde(p.ort,ziel.P,Offen,route))continue;
     beste=wert;wichtig=i;
   }
   return wichtig;
 }
 public string Rat(int nr){
   string name=FigurenName;
   if(nr<0){
     if(!g.Meer&&!Offen&&!e.geloest[2]&&e.geloest[0]&&e.geloest[1])return "Zum Kompass kommst du erst mit beiden Siegeln.";
     if(k.gewonnen)return g.Meer?"Die Schiffe haben wieder freie Fahrt.":"Hörst du, wie still es geworden ist?";
     return g.Meer?"Der Wind steht gut, "+name+".":"Ich halte das Licht für dich am Brennen, "+name+".";
   }
   if(nr==1&&p.hp<fx.hp*.55f)return g.Meer?"Jede befreite Möwe gibt dir Kraft zurück. Und du siehst aus, als könntest du sie brauchen.":"Jede Blüte heilt dich ein wenig. Ich sehe, wie schwer dir das Gehen fällt.";
   if(nr==0&&e.runde>0)return g.Meer?"Die erste Lieferung stimmt. Für die zweite fehlen noch die richtigen Gewichte.":"Die erste Melodie kennst du schon. Bei der zweiten sind es fünf Töne.";
   if(nr==1&&e.samen>0)return g.Meer?"Ich habe die Flügelschläge gezählt. Meine Mannschaft ist noch nicht vollzählig.":"An deinen Händen klebt noch Salz. Die übrigen Knospen brauchen auch Wasser.";
   if(e.verfolge==nr)return g.Meer?"Der Kurs in deinem Logbuch stimmt. Lass dich vom Nebel nicht beirren.":"Du hast die Seite in meinem Buch markiert. Ich würde dieser Spur folgen.";
   if(e.besuche>1)return g.Meer?"Schön, dass du zurück bist, "+name+". Ich hab da eine Idee.":"Schön, dich wiederzusehen, "+name+". Eine Spur ist noch offen.";
   if(g.Meer)return nr==1?"Zähl mal die leeren Plätze hier am Kai.":nr==0?"Ich trau den Kaufleuten nicht, "+name+".":"Wenn der Wind dreht, finden sie den Hafen nicht mehr.";
   return nr==1?"Als Kinder haben wir uns dort versteckt, mein Bruder und ich.":nr==0?"Folge dem Klang der Glocke, "+name+".":"Ich erinnere mich an zwei Namen im Messing.";
 }
 public bool Zeige(int nr){
    if(!AmOrt(8)||nr>=0&&nr!=Empfehlung())return false;
    var q=nr<0?Wegweiser(true).p:Spur(nr).P;
    var weg=new List<Vector2>();
    if(!g.suche.Finde(p.ort,q,Offen,weg))return false;
    foreach(var v in weg)if(Vector2.Distance(v,p.ort)>1.4f){q=v;break;}
    e.verfolge=nr;geaendert=true;
    var a=geselle;a.art="point";a.start=k.zeit;a.nah=true;a.ziel=Winkel(q-g.shrines[8].P);
    var key=Stimme("spur"+nr);
    a.text=nr<0?Wegweiser(true).hinweis:buch.Sage(key);
    a.bis=k.zeit+4.8f;a.sperre=k.zeit+6;a.alarm=-1;a.gesagt["hint"]=k.zeit+42;
    if(nr>=0)Anstoss("rede",g.shrines[8].P,text:key);
    return true;
 }
 public void Begegnung(float dt){
   if(probe||dt<=0)return;
   var a=geselle;float t=k.zeit;
   Erschoepfung.Schritt(a.kraft,dt,.1f,0,0,KraftNass,KraftTemperaturAm(g.shrines[8].P),false,k.gefahr>0);
   if(t>=a.bis)a.text="";
   if(t>=a.naechste||k.gefahr>0&&a.art!="warn"){a.naechste=t+.117f;Entscheide(a,t);}
   float u=t-a.start;
   float kraft=a.art=="warn"?1:a.art=="point"?.74f:a.art=="care"?.43f:
       a.art=="greet"||a.art=="remember"||a.art=="thank"||a.art=="reward"?.62f*Max(0,1-u/2.5f):0;
   a.geste=Lerp(a.geste,kraft,1-Exp(-dt*7));
   a.winkel=Abstand(0,a.winkel+Abstand(a.winkel,a.ziel)*(1-Exp(-dt*(a.art=="warn"?5.8f:3.2f))));
   a.nicken=a.geste*(a.art=="point"?.36f:Sin(PI*Clamp01(u/.67f)));
 }
 void Entscheide(Gastspiel a,float t){
   var heim=g.shrines[8].P;float d=Vector2.Distance(heim,p.ort);
   if(!a.nah&&d<4.64f){a.besuch=t;a.nah=true;a.anzahl++;}
   else if(a.nah&&d>6.04f){a.nah=false;a.text="";a.bis=0;}
   bool Faellig(string key)=>!a.gesagt.TryGetValue(key,out float bis)||t>=bis;
   void Reaktion(string art,Vector2 punkt,string zeile=null,float dauer=0,float wieder=18,string key=null,string direkt=null){
      if(a.art!=art){a.art=art;a.start=t;}
      a.ziel=Winkel(punkt-heim);
      key=key??art;
      if((zeile!=null||direkt!=null)&&t>=a.sperre&&Faellig(key)){
        a.text=direkt??buch.Sage(Stimme(zeile));a.bis=t+dauer;a.sperre=a.bis+1;a.gesagt[key]=t+wieder;
        if(zeile!=null)Anstoss("rede",heim,text:Stimme(zeile));
      }
   }
   if(g.Bruch&&a.nah){
      if(t>=a.bis)Reaktion(k.gefahr>0?"warn":"greet",p.ort,dauer:3.26f,wieder:45,key:"bruch",direkt:AuftragRede()??"An der Karte findest du die Jagdwege. Öffne sie mit "+TasteKarte+".");
      return;
   }
   if(!a.nah){Reaktion("watch",heim+Richtung(.61f+.37f*Sin(.53f*t+s.hero)));return;}
   if(k.gefahr>0){
     var ziel=p.ort;float z=10.4f;
     foreach(var m in k.gegner)if(m.hp>0&&m.alarm>0){
        float gap=Vector2.Distance(heim,m.ort);if(gap<z){z=gap;ziel=m.ort;}
     }
     if(a.art!="warn")a.sperre=a.bis=0;
     a.alarm=t+1.35f;Reaktion("warn",ziel,"warn",2.6f,9);return;
   }
   if(t<a.alarm)return;
   if(a.art=="warn"){a.text="";a.bis=0;}
   if(t<a.bis&&a.text!=""){if(a.art!="point")a.ziel=Winkel(p.ort-heim);return;}
   if(p.hp<fx.hp*.4f){Reaktion("care",p.ort,p.traenke>0?"sorge0":"sorge1",3.8f,24);return;}
   if(e.preis>=0){
      string n=FigurenName;
      Reaktion("thank",p.ort,null,3.9f,45,direkt:g.Meer?"Die Mannschaft grüßt dich, "+n+"!":"Jorin hätte dich gern gekannt, "+n+".");return;
   }
   if(Bits()==7){Reaktion("reward",p.ort,"preis",4.2f,25);return;}
   for(int i=0;i<3;i++)if(e.geloest[i]&&(e.erkannt&(1<<i))==0&&Faellig("news"+i)){
     Reaktion("remember",p.ort,"fund"+i,3.7f,30,"news"+i);return;
   }
   float b=t-a.besuch;
   if(b<1.38f){
     bool first=e.besuche==0&&a.anzahl==1;
     Reaktion("greet",p.ort,first?"gruss"+s.hero:"zurueck",first?3.3f:3.9f,20);return;
   }
   if(b>3.9f&&t>=a.sperre&&Faellig("hint")&&!p.unterwegs){
      int nr=Empfehlung(false);if(nr>=0){Reaktion("point",Spur(nr).P,"spur"+nr,4.1f,42,"hint");return;}
   }
   Reaktion("listen",p.ort);
 }
}
}