using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 const int Kraefte=6;
 float zielPhase=-1;
 bool schwerpunkte=true;
 static readonly string[] momente={"Absprung","Scheitel","Aufsetzen","Stützen"};
 static readonly float[] marken={Lastpfad.Ab,Lastpfad.Ab+Lastpfad.V0/Lastpfad.G,Lastpfad.An+.057f,Lastpfad.Echtzeit(1.861f)};
 void LastStart(float bis=-1){
    if(held==null)return;
    if(folge!="sprung")SpielerPose("sprung");
    else if(bis<0||abschnitt>=bis-.0001f)abschnitt=0;
    if(abschnitt<.001f&&ansicht!=2)Ausschnitt(2);
    still=false;zielPhase=bis;
 }
 void LastBefehle(float x,float y,float a){
    if(dehnAnsicht){DehnBefehle(x,y,a);return;}
    float b=(a-12)/3;
    bool laeuft=folge=="sprung";
    if(!laeuft)marken[1]=held.lastpfad.Scheitelzeit;
    if(u.Knopf(laeuft?"Neu starten":"Sprung",x,y-9,b,37,laeuft))LastStart();
    if(u.Knopf(still?"Weiter":"Pause",x+b+6,y-9,b,37,still))still=!still;
    if(u.Knopf("+ 1 Bild",x+2*b+12,y-9,b,37)){still=true;Einzel=true;zielPhase=-1;}
    b=(a-15)/4;
    for(int j=0;j<4;j++)if(u.Knopf(momente[j],x+(b+5)*j,y+39,b,34,
       laeuft&&(Abs(abschnitt-marken[j])<.0002f||Abs(zielPhase-marken[j])<.0002f),true,1,12))LastStart(marken[j]);
    b=(a-7)/2;
    if(u.Knopf(held.lagen[5]?"Mit Absätzen":held.lagen[4]?"In Strümpfen":"Barfuß",x,y+404,b,37,held.lagen[5]))Umschalten(5);
    if(u.Knopf("Zeitlupe",x+b+7,y+404,b,37,langsam))langsam=!langsam;
    if(u.Knopf("Schwerpunkt anzeigen",x,y+451,a,37,schwerpunkte))schwerpunkte=!schwerpunkte;
    if(u.Knopf("Vorbeugen und Strecken",x,y+494,a,35))dehnAnsicht=true;
 }
 void LastAnzeige(){
    if(dehnAnsicht||versteckt||hilfe||held==null||leiste!=3||labor!=Kraefte||auswahl)return;
    float x=u.w-391,y=275,a=319;
    var l=held.lastpfad;
    var r=held.rig;
    bool aktiv=folge=="sprung"&&l.sprung;
    float t=aktiv?r.t:0;
    string phase=!aktiv?"Bereit":t<.42f?"Ausholen":t<=Lastpfad.Ab?"Abdrücken":t<Lastpfad.An?
       (Abs(l.hub)<.036f?"Scheitelpunkt":l.hub>0?"Aufstieg":"Fall"):r.Ablaufzeit<1.764f?"Abfangen":t<2.064f+Lastpfad.Zugabe?"Abstützen":"Aufstehen";
    u.Wort(phase,x,y+100,23,Elfen,4);
    u.Wort(t.ToString("F3")+" s",x+a,y+100,16,Gold,1,2);
    float dauer=r.Clip("sprung").Laenge;
    u.Grund(x,y+124,a,2,Linie);u.Grund(x,y+124,t/dauer*a,2,Gold);
    foreach(var k in marken)u.Raute(x+a*k/dauer,y+125,3,Gold,.95f,true);
    u.Raute(x+a*t/dauer,y+125,5,Elfen,1,true);
    void Zeile(int yy,string s,string txt,int farbe=Elfen){
        u.Wort(s,x,y+yy,15,Text);
        u.Wort(txt,x+a,y+yy,15,farbe,1,2);
    }
    Zeile(153,"Gesamtmasse",l.gesamt.ToString("F2")+" kg");
    Zeile(179,"Kleidung und Zubehör",l.zubehoer.ToString("F2")+" kg");
    Zeile(205,"Schwerpunkt über Boden",(l.mitte.y-Auftritt.Grund).ToString("F3")+" m",Wasser);
    Zeile(231,"Bodenkraft",RoundToInt(l.kraft)+" N",Gold);
    u.Grund(x,y+249,a,1,Linie);
    void Last(int yy,string text,float kraft,int farbe){
       u.Wort(text,x,y+yy,14);
       u.Grund(x+93,y+yy-2,145,4,0x443938);
       if(kraft>.005f)u.Grund(x+93,y+yy-2,145*Clamp01(kraft/l.kraft),4,farbe);
       u.Wort(RoundToInt(kraft)+" N",x+a,y+yy,14,kraft>.01f?farbe:Grau,1,2);
    }
    Last(270,"Fuß links",l.links,Gold);
    Last(301,"Fuß rechts",l.rechts,Gold);
    Last(332,"Knie rechts",l.knie,Wasser);
    Last(363,"Hand rechts",l.hand,Wasser);
    if(!schwerpunkte||referenz)return;
    Vector2 Bild(Vector3 v){
       var p=cam.WorldToViewportPoint(held.ort.TransformPoint(v));
       return new Vector2(p.x*u.w,(1-p.y)*u.h);
    }
    var mitte=Bild(l.mitte);
    float oben=mitte.y;var unten=Bild(new Vector3(l.mitte.x,Auftritt.Grund,l.mitte.z));
    if(mitte.x<337||mitte.x>u.w-439||oben<90||oben>u.h-66)return;
    float dist=Vector2.Distance(mitte,unten);
    int n=Clamp((int)(dist/10),1,68);
    for(int i=1;i<n;i++){
       var p=Vector2.Lerp(mitte,unten,(float)i/n);var q=Vector2.Lerp(mitte,unten,(i+.47f)/n);
       u.Strich(p.x,p.y,q.x,q.y,Wasser,.71f,1.3f);
    }
    u.Raute(mitte.x,mitte.y,9,Dunkel,.86f,true);
    u.Raute(mitte.x,mitte.y,9,Elfen,1);
    u.Raute(mitte.x,mitte.y,4,Wasser,1,true);
    if(unten.y<u.h-56)u.Strich(unten.x-10,unten.y,unten.x+10,unten.y,Wasser,.82f,1.5f);
 }
}
}
