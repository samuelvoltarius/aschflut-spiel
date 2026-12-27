using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Auftragsbuch für den Glockenbruch: liegt als Blatt über der Karte (Taste U oder Knopf unter der Karte).
// Links die Liste nach Art, rechts Voraussetzung, letzte Nachricht, Ziele, Lohn und andere Wege (Spiel/Auftragsbuch.cs).
// Zweites Blatt: Volk, Herkunft, Gilde, Bekanntheit, Bürgerrecht und Interessengruppen (Spiel/Ansehen.cs).
public partial class Ablauf {
 bool auftragsAnsicht;string auftragsRolle;

 // Verfolgung setzen oder lösen; Hauptweg bleibt darunter erhalten.
 void AuftragVerfolgen(int nr){
    var f=fahrt;
    bool an=f.AuftragVerfolgen(nr);
    ton.Effekt("tap",.36f);
    MarkiereZiel();
    if(an)kartenName=f.Wegweiser().titel;
 }

 void AuftragHauptweg(){
    var f=fahrt;
    f.e.verfolge=-1;f.AuftragsbuchVerfolgen("haupt");f.geaendert=true;
    var w=f.Wegweiser(true);
    Kartenort(w.p,w.name??w.titel);
    ton.Effekt("tap",.36f);
    auftragsAnsicht=false;
 }

 string auftragsWahl="haupt",auftragsText="";int auftragsSeite,rufGruppe;bool rufBlatt;float auftragsTextBis;
 void AuftragsMeldung(string t){auftragsText=t;auftragsTextBis=Time.unscaledTime+6;}
 string AuftragsZeit(float t){if(t<0)return "";float alt=Max(0,fahrt.FolgenZeitpunkt-t)/TalfaunaTal.TagLaenge;return alt<.08f?"gerade eben":alt<.5f?"vor wenigen Stunden":alt<1?"heute":alt<2?"gestern":"vor "+FloorToInt(alt)+" Tagen";}
 static readonly string[] blattNamen={"Aufträge","Ansehen","Ortsdienste"};
 void Auftragsliste(float bx,float by,float breite,float hoehe){
    if(dienstAnsicht){Diensttafel(bx,by,breite,hoehe);return;}
    var f=fahrt;u.Tafel(bx,by,breite,hoehe,.985f);
    int blatt=u.Reiter(blattNamen,rufBlatt?1:0,bx+20,by+9,466,36,15);
    if(blatt==2)dienstAnsicht=true;else rufBlatt=blatt==1;
    if(Gedrueckt(KeyCode.JoystickButton3))rufBlatt=!rufBlatt;
    bool vorspann=VorspannVorhanden;if(vorspann&&u.Knopf("Vorspann",bx+494,by+9,120,36,false,true,1,15))Plan(VorspannAnsehen);
    float mx=vorspann?630:498;
    if(rufBlatt)Ansehenblatt(bx,by+54,breite,hoehe-54);else Auftragsblatt(bx,by+54,breite,hoehe-54);
    if(Time.unscaledTime<auftragsTextBis)u.Wort(auftragsText,bx+mx,by+20,14,Elfen,1,0,0,1,breite-mx-24);
    else if(!vorspann)u.Wort(TN(Bel.Auftraege)+" schließt das Blatt.",bx+breite-24,by+20,14,Grau,1,2);
    u.Schutz(bx,by,breite,hoehe);
 }
 void Auftragsblatt(float bx,float by,float breite,float hoehe){
    var f=fahrt;var alle=f.Auftragszeilen();alle.Sort((a,b)=>{int o=(a.stand>=3?1:0)-(b.stand>=3?1:0);return o!=0?o:a.art!=b.art?a.art-b.art:string.CompareOrdinal(a.id,b.id);});
    int nr=alle.FindIndex(z=>z.id==auftragsWahl);if(nr<0)nr=0;if(alle.Count==0)return;
    if(Gedrueckt(KeyCode.DownArrow)||Gedrueckt(KeyCode.JoystickButton5))nr=(nr+1)%alle.Count;if(Gedrueckt(KeyCode.UpArrow)||Gedrueckt(KeyCode.JoystickButton4))nr=(nr+alle.Count-1)%alle.Count;auftragsWahl=alle[nr].id;
    float lb=Min(300,breite*.37f),zh=30+26*u.textSkala;int platz=Max(1,FloorToInt((hoehe-60)/zh));if(nr<auftragsSeite)auftragsSeite=nr;if(nr>=auftragsSeite+platz)auftragsSeite=nr-platz+1;auftragsSeite=Clamp(auftragsSeite,0,Max(0,alle.Count-platz));
    for(int i=0;i<platz&&i+auftragsSeite<alle.Count;i++){
       var a=alle[i+auftragsSeite];float y=by+i*zh;bool wahl=a.id==auftragsWahl,ziel=f.AuftragsbuchVerfolgt(a.id);
       if(u.Zeile(bx+20,y,lb,zh-6,wahl)){auftragsWahl=a.id;nr=i+auftragsSeite;}
       u.Wort(a.titel,bx+32,y+2+12*u.textSkala,16,a.stand>=3?Grau:Elfen,4,0,0,1,lb-24);
       u.Wort((ziel?"Verfolgt · ":"")+Fahrt.AuftragsartNamen[(int)a.art]+" · "+Fahrt.AuftragsstandNamen[a.stand],bx+32,y+zh-19-3*(u.textSkala-1),13,ziel?Gold:a.stand==3?Wasser:a.stand==4?Rot:Grau,1,0,0,1,lb-24);
    }
    if(alle.Count>platz){if(u.Knopf("▲",bx+20,by+hoehe-46,48,30,false,auftragsSeite>0,1,13)){auftragsSeite--;auftragsWahl=alle[Min(nr,auftragsSeite+platz-1)].id;}if(u.Knopf("▼",bx+74,by+hoehe-46,48,30,false,auftragsSeite+platz<alle.Count,1,13)){auftragsSeite++;auftragsWahl=alle[Max(nr,auftragsSeite)].id;}}
    u.Wort(alle.FindAll(z=>z.stand==3).Count+" erledigt, "+alle.FindAll(z=>z.stand==1).Count+" offen",bx+lb+20,by+hoehe-38,13,Grau,1,2);

    var q=alle[nr];float x=bx+lb+40,b=breite-lb-60,yy=by+6;
    u.Wort(q.titel,x,yy,21,Elfen,4,0,0,1,b);yy+=30;u.Wort(Fahrt.AuftragsartNamen[(int)q.art]+"    ·    von: "+q.geber,x,yy,13,Grau,1,0,0,1,b);yy+=24;
    float oben=yy-8,hoch=hoehe-104-(oben-by);if(auftragsRolle!=q.id){auftragsRolle=q.id;u.RolleZurueck("auftrag");}yy=u.Rolle("auftrag",x,oben,b,hoch)+8;
    float links0=Max(112,u.Breite("Voraussetzung",13,1)+10);
    void Punkt(string kopf,string text,int farbe=Text){if(string.IsNullOrEmpty(text))return;u.Wort(kopf,x,yy+1,13,Gold,1);yy=u.Absatz(text,x+links0,yy,b-links0,14,farbe,0,1.32f)+3;}
    Punkt("Voraussetzung",q.voraussetzung);
    if(q.nachricht!=null){string wann=AuftragsZeit(q.nachricht.zeit);Punkt("Nachricht",q.nachricht.text);u.Wort("Quelle: "+q.nachricht.quelle+(wann!=""?", "+wann:""),x+links0,yy-1,13,Grau,1,0,0,1,b-links0);yy+=19*u.textSkala;}
    u.Wort("Ziele",x,yy+1,13,Gold,1);for(int i=0;i<q.ziele.Count;i++){u.Wort((q.fertig[i]?"✓  ":"○  ")+q.ziele[i],x+links0,yy,14,q.fertig[i]?Wasser:Text,1,0,0,1,b-links0);yy+=20*u.textSkala;}yy+=3;
    if(q.stand!=3||q.empfaenger.StartsWith("Steht"))Punkt("Als Nächstes",q.naechstes,Elfen);Punkt("Lage im Ort",q.welt);Punkt("Lohn",q.lohn);Punkt("Empfänger",q.empfaenger);Punkt("Anderer Weg",q.alternativen);u.RollEnde(yy);
    float ky=by+hoehe-88,kx=x,kb=(b-12)*.5f;bool verfolgt=f.AuftragsbuchVerfolgt(q.id),offen=q.stand<=1;
    if(q.id=="haupt"){if(u.Knopf("Zum Hauptweg",kx,ky,kb,32,verfolgt,true,1,14))AuftragHauptweg();}
    else if(u.Knopf(verfolgt?"Markierung lösen":"Verfolgen",kx,ky,kb,32,verfolgt,offen||q.empfaenger.StartsWith("Steht"),1,14)){if(q.neben>=0)AuftragVerfolgen(q.neben);else{f.AuftragsbuchVerfolgen(q.id);ton.Effekt("tap",.36f);MarkiereZiel();}}
    if(u.Knopf("Auf der Karte zeigen",kx+kb+12,ky,kb,32,false,q.ort.HasValue&&q.stand!=3,1,14)){var z=q.neben>=0?f.AuftragZiel(q.neben):new Fahrt.Ziel(q.ort.Value,q.titel,"");Kartenort(z.p,z.name);ton.Effekt("tap",.36f);auftragsAnsicht=false;}
    if(q.stand==2){if(u.Knopf("Wieder aufnehmen",kx,ky+42,kb,32,false,true,1,14)){f.AuftragsbuchWeiter(q.id,out string t);AuftragsMeldung(t);Speichern();}}
    else if(u.Knopf("Zurückstellen",kx,ky+42,kb,32,false,q.pausierbar&&q.stand==1,1,14)){if(f.AuftragsbuchPause(q.id)){AuftragsMeldung("Zurückgestellt. Der Fortschritt bleibt.");Speichern();}}
    if(u.Knopf("Einladung kopieren",kx+kb+12,ky+42,kb,32,false,q.teilbar&&offen,1,14)){string t=f.AuftragsbuchTeilen(q.id,"");if(t!=null){GUIUtility.systemCopyBuffer=t;AuftragsMeldung("Einladung liegt in der Zwischenablage.");}else AuftragsMeldung("Dieser Auftrag lässt sich nicht teilen.");}
 }
 // Gleichartige Taten stehen in einer Zeile mit Anzahl; Knöpfe wirken auf die jüngste davon.
 struct Tatzeile{public AnsehenTat tat;public int anzahl,offen;public string quelle;}
 readonly List<Tatzeile> tatzeilen=new List<Tatzeile>(16);
 void TatenSammeln(AnsehenStand r,int ort){
    var f=fahrt;tatzeilen.Clear();
    for(int i=r.taten.Count-1;i>=0;i--){
       var t=r.taten[i];int offen=f.TatOffen(t);if(!f.TatBekanntIn(t,ort)&&offen==0)continue;
       string quelle="Hier unbekannt";foreach(var k in t.kunde)if(k.ort==ort)quelle=k.quelle;
       int n=tatzeilen.FindIndex(z=>z.tat.was==t.was&&z.tat.art==t.art&&z.tat.absicht==t.absicht&&z.tat.status==t.status&&z.tat.einspruch==t.einspruch&&z.quelle==quelle&&z.offen>0==offen>0);
       if(n<0)tatzeilen.Add(new Tatzeile{tat=t,anzahl=1,offen=offen,quelle=quelle});
       else{var z=tatzeilen[n];z.anzahl++;z.offen+=offen;tatzeilen[n]=z;}
    }
 }
 void Ansehenblatt(float bx,float by,float breite,float hoehe){
    var f=fahrt;var r=f.Ruf;if(r==null)return;int ort=0;float nah=1e12f;for(int i=0;i<5;i++)if(f.MarktOrt(i)){float d=(f.MarktPosition(i)-f.p.ort).sqrMagnitude;if(d<nah){nah=d;ort=i;}}
    float lb=Min(300,breite*.37f),y=by+8;
    u.Wort("Wer du bist",bx+22,y,17,Gold,3);y+=28;
    void Wer(string k,string v){u.Wort(k,bx+22,y,14,Grau,0,0,0,1,104);u.Wort(v,bx+20+lb,y,14,Elfen,1,2,0,1,lb-108);y+=Max(23,16.6f*u.textSkala);}
    Wer("Volk",f.RufVolk);Wer("Herkunft",f.RufHerkunft);Wer("Gilde",r.gilde==""?"keine":Fahrt.GruppeVon(r.gilde).name);Wer("Bekannt bei",f.RufBekanntheit()+(f.RufBekanntheit()==1?" Bewohner":" Bewohnern"));
    Wer("Bürgerrecht",f.RufRecht("buerger",ort,out _)?"ja, hier":r.buerger.Contains(ort)?"ruht hier":"nein, hier");Wer("Ort",f.MarktName(ort));y+=2;
    for(int i=0;i<Fahrt.Gruppen.Length;i++){
       var x=Fahrt.Gruppen[i];int w=f.RufWert(x.id,ort);
       float gh=Max(58,34*u.textSkala+7),oz=4+9.5f*u.textSkala,uz=gh-3-8.2f*u.textSkala;if(gh<59){oz=18;uz=40;}
       if(u.Zeile(bx+20,y,lb,gh,rufGruppe==i)){rufGruppe=i;u.RolleZurueck("ansehen");}
       u.Wort(x.name,bx+34,y+oz,17,Elfen,4,0,0,1,lb-90);u.Wort((w>0?"+":"")+w,bx+lb+6,y+oz,15,w<0?Rot:w>=15?Wasser:Grau,1,2);
       u.Wort(f.RufTitel(x.id,ort),bx+34,y+uz,14,w<0?Rot:w>=15?Wasser:Text,0,0,0,1,lb-30);y+=gh+6;
    }
    if(u.Knopf("Bürger werden",bx+20,y+4,lb,40,false,!r.buerger.Contains(ort),1,15)){if(f.BuergerWerden(ort,out string t))Speichern();AuftragsMeldung(t);}
    var g=Fahrt.Gruppen[Clamp(rufGruppe,0,2)];float x2=bx+lb+44,b=breite-lb-76,hoch=hoehe-46;
    float yy=u.Rolle("ansehen",x2-6,by,b+8,hoch)+12;
    u.Wort(g.name,x2,yy,21,Elfen,4,0,0,1,b);yy+=30;
    void Punkt(string k,string t){float links=Max(84,u.Breite("Aufgaben",14,1)+12);u.Wort(k,x2,yy,14,Gold,1);yy=u.Absatz(t,x2+links,yy,b-links,15,Text,0,1.34f)+4;}
    Punkt("Ziel",g.ziel);Punkt("Aufgaben",g.aufgabe);Punkt("Lehre",g.lehre+", ab Ansehen 15.");yy+=2;
    float kb=(b-12)*.5f;if(u.Knopf(r.gilde==g.id?"Gilde verlassen":"Gilde beitreten",x2,yy,kb,38,r.gilde==g.id,true,1,15)){if(f.GildeWaehlen(r.gilde==g.id?"":g.id,ort,out string t))Speichern();AuftragsMeldung(t);}
    if(u.Knopf("Lehrstunde nehmen",x2+kb+12,yy,kb,38,false,true,1,15)){if(f.GruppeLehre(g.id,ort,out string t))Speichern();AuftragsMeldung(t);}yy+=66;
    u.Wort("Was man von dir weiß",x2,yy,17,Gold,3);u.Trenner(x2,yy+16,b,.6f);yy+=30;
    TatenSammeln(r,ort);
    foreach(var z in tatzeilen){
       var t=z.tat;bool schlecht=t.art==Tatart.Schaden||t.art==Tatart.Diebstahl;
       string mehr=z.quelle+" · "+(schlecht?Tatabsicht.Namen[t.absicht]+(t.status==1?", ersetzt":z.offen>0?", "+z.offen+" Münzen offen":""):Tatart.Namen[t.art])+" · "+AuftragsZeit(t.zeit);
       float kopf=18+12*u.textSkala,text=u.Zeilen(mehr,b-44,14)*14*u.textSkala*1.3f,h=kopf+text+(z.offen>0?48:6);
       u.Mulde(x2-4,yy,b+4,h,.6f,schlecht?Rot:Wasser,.4f);
       u.Symbol(schlecht?"warnung":"haken",x2+14,yy+18,8,schlecht?Rot:Wasser);
       u.Wort(t.was,x2+32,yy+18,16,schlecht?Rot:Wasser,1,0,0,1,b-90);if(z.anzahl>1)u.Wort("× "+z.anzahl,x2+b-10,yy+18,16,Elfen,1,2);
       u.Absatz(mehr,x2+32,yy+kopf+7,b-44,14,Text,0,1.3f);
       if(z.offen>0){
          if(u.Knopf("Schaden ersetzen",x2+6,yy+h-41,kb-10,34,false,true,1,14)){if(f.TatErsetzen(t.id,out string m))Speichern();AuftragsMeldung(m);}
          if(u.Knopf("Es war ein Unfall",x2+kb+8,yy+h-41,kb-10,34,false,!t.einspruch&&t.absicht==Tatabsicht.Absicht,1,14)){f.TatEinspruch(t.id,Tatabsicht.Unfall,out string m);Speichern();AuftragsMeldung(m);}
       }
       yy+=h+8;
    }
    if(tatzeilen.Count==0)yy=u.Absatz("Noch nichts. Taten zählen erst, wenn sie jemand sieht oder berichtet.",x2,yy+4,b,15,Grau,0,1.34f);
    u.RollEnde(yy);
    u.Wort("Das Ansehen gilt nur an diesem Ort. Der Hauptweg bleibt immer frei.",x2,by+hoehe-22,13,Grau,0,0,0,1,b);
 }
}
}
