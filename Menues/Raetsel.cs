using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 static readonly string[] klangNamen={"Tief","Mittel","Hoch"};
 static readonly string[] himmel={"Norden","Osten","Süden","Westen"};
 static readonly string[] nadeln={"Außen","Mitte","Innen"};
 readonly List<Vector2> lichtbahn=new List<Vector2>(14);
 int vortrag=-1,bell=-1;
 float naechsterTon,tonBis;
 bool hinweis;
 partial void Ratselbeginn(){vortrag=bell=-1;antwort="";hinweis=false;}
 bool Ziffer(int i)=>Gedrueckt((KeyCode)((int)KeyCode.Alpha1+i))||Gedrueckt((KeyCode)((int)KeyCode.Keypad1+i));
 void Anschlag(int i){
    bell=i;tonBis=uiZeit+.456f;
    ton.Effekt(fahrt.g.Meer?"tink":"knell",fahrt.g.Meer?.5f:.33f,i==0?.79f:i==1?1.044f:1.381f,(i-1)*.39f);
 }
 void Fortschritt(string art){
    antwort=art;
    if(art=="miss")ton.Effekt("death",.098f,1.22f);
    if(art=="win")ton.Effekt("ascend",.36f);
    if(art!="")Speichern();
 }
 void Abschluss(int nr){
    var f=fahrt;var q=f.buch.records[nr];
    float x=Platte("Erinnerung geborgen    ·    "+f.e.Anzahl+" / 3",q.name,824,468,out var y);
    x+=34;y+=137;
    Buchbild(nr,x,y,220);
    u.Absatz(q.@out,x+253,y+20,495,22,Elfen,4);
    u.Rubrik("Segen dieser Flut    ·    7 Splitter",x+253,y+154);
    u.Wort(q.effect,x+253,y+194,17,Wasser,1);
    if(u.Knopf("Im Buch ansehen",x,y+251,281,46))Blaettern(nr);
    if(u.Knopf("Weiter",x+298,y+251,457,46,true)||Gedrueckt(KeyCode.Return))Fortfahren();
 }
 void Metall(float x,float y,float h,bool gewicht,int nummer,int farbe){
    // Lathed brass bells and counterweights. Paint columns of reflected light across their silhouettes.
    float b=h*.42f;
    if(gewicht){
       u.Kreis(x,y+h*.17f,h*.126f,farbe,1,39,1,5);
    }else{
       u.Strich(x-b,y,x+b,y,farbe,1,3);
       u.Kreis(x,y+h*.121f,h*.079f,farbe,1,28,1,3);
       u.Strich(x,y,x,y+h,farbe,1,4);u.Scheibe(x,y+h,h*.059f,farbe);
    }
    int n=CeilToInt(h*.779f);
    for(int j=0;j<n;j++){
       float k=(j+.5f)/n,ty=y+h*.164f+j;
       float r=b*(gewicht?.628f+.277f*k:Pow(1-Pow(1-Min(1,k*3.1f),2),.5f)*(.66f+.093f*k)+.251f*Pow(k,6));
       int c=gewicht?0x865933:0x9c5e28;
       u.Verlauf(x-r,ty,r*.68f,1.075f,farbe,.17f,.96f);
       u.Verlauf(x-r*.32f,ty,r*1.32f,1.075f,farbe,.96f,.15f);
       u.Verlauf(x+r*.71f,ty,r*.29f,1.075f,c,.07f,.95f);
       if((j+2==n||j+7==n||j==9)||!gewicht&&(j==21||j==24||j+16==n||j+19==n))u.Grund(x-r,ty,2*r,1.51f,0x2d1a0d,.81f);
    }
    if(gewicht)Beschriftung(""+Fahrt.gewicht[nummer],x,y+h*.564f,25,Elfen,3);
    else {u.Raute(x,y+h*.57f,9,0x442d17);u.Raute(x,y+h*.57f,4,0x442d17,1,true);}
 }
 partial void Tonspiel(){
    var f=fahrt;var e=f.e;bool meer=f.g.Meer;
    if(e.geloest[0]){Abschluss(0);return;}
    var folge=e.Melodie;int n=meer?e.runde+2:folge.Length;
    float x=Platte((meer?"Buntmarkt    ·    Bestellung ":"Schlackenkreuz    ·    Melodie ")+(e.runde+1)+" von 2",meer?"Die Gewürzwaage":"Der Glockenstuhl",856,662,out var y);
    x+=34;y+=139;
    if(vortrag>=0&&uiZeit>=naechsterTon){
       if(vortrag>=n){vortrag=bell=-1;antwort="du";}
       else{Anschlag(folge[vortrag++]);naechsterTon=uiZeit+.737f;}
    }
    string ziel=meer?"Lege genau "+n+" Gewichte mit zusammen "+folge[0]+" Pfund auf die Waage.":"Höre die Melodie an. Wiederhole sie mit den Glocken oder den Tasten 1 bis 3.";
    u.Wort(ziel,x+394,y+7,17,Text,0,1);
    for(int i=0;i<n;i++){
       var tx=x+394+62*(i-(n-1)*.5f);
       int id=i<e.folge.Count?e.folge[i]:i<vortrag?folge[i]:-1;
       u.Scheibe(tx,y+68,21,Dunkel);
       u.Kreis(tx,y+68,21,id<0?Linie:antwort=="miss"?Rot:Gold,.9f,36,1,1.42f);
       u.Wort(id<0?"·":meer?""+Fahrt.gewicht[id]:""+(id+1),tx,y+68,22,id<0?Grau:Elfen,1,1);
    }
    if(meer)u.Wort(f.Last+" / "+folge[0]+" Pfund",x+601,y+68,17,Gold,1);
    for(int i=0;i<3;i++){
       float a=x+65+i*225,b=y+122;
       bool over=u.Bereich(a,b,206,191),an=bell==i&&tonBis>uiZeit;
       int gold=an?0xffefb4:over?0xffcc88:0xe5ad67;
       u.Grund(a,b,206,191,Dunkel,.96f);u.Verlauf(a,b,206,191,0xdb8b3c,an?.68f:over?.27f:.12f,0,true);
       u.Rahmen(a,b,206,191,over||an?Gold:Stil.Bronze,over||an?1:.5f);
       float h=meer?82+11*i:118-13*i;
       Metall(a+103,b+24+(meer?105-h:0)+(an?4:0),h,meer,i,gold);
       string wort=meer?Fahrt.gewicht[i]+" Pfund":klangNamen[i];
       u.Wort((i+1)+"    "+wort,a+103,b+164,17,an?Elfen:Gold,1,1);
       if(vortrag<0&&(u.Taste(a,b,206,191)||Ziffer(i))){
          if(meer&&antwort=="miss")e.folge.Clear();
          Anschlag(i);Fortschritt(f.Ton(i));return;
       }
    }
    string t=meer?(antwort=="miss"?"Die Bestellung stimmt noch nicht. Versuche es erneut.":antwort=="again"?"Die erste Ladung ist fertig. Weiter mit der zweiten.":"Tasten 1 bis 3 oder Mausklick. Du kannst Gewichte mehrfach wählen."):
      vortrag>=0?"Hör genau hin …":antwort=="du"?"Jetzt du. Spiele "+n+" Töne.":antwort=="miss"?"Dieser Ton war falsch. Beginne noch einmal.":antwort=="again"?"Erste Melodie geschafft. Höre die zweite an.":antwort=="tone"?"Weiter …":"Mit P hörst und siehst du die Reihenfolge.";
    u.Wort(t,x+394,y+362,16,antwort=="miss"?Rot:Gold,1,1);
    if(u.Knopf(TN(Bel.Buch)+"    Buch",x+65,y+420,224,48))Blaettern(0);
    if(u.Knopf(meer?"P    Waage leeren":vortrag>=0?"Melodie läuft":"P    Vorspielen",x+304,y+420,417,48,true,vortrag<0)||vortrag<0&&Gedrueckt(KeyCode.P)){
       antwort="";e.folge.Clear();Speichern();
       if(!meer){vortrag=0;naechsterTon=uiZeit+.151f;}
    }
 }
 void Wende(int nr){
    var s=fahrt.Drehe(nr);if(s=="")return;
    if(s!="win")ton.Effekt("smelt",.31f,1+nr*.18f);
    Fortschritt(s);
 }
 void Sturmlicht(float x,float y){
    var a=fahrt.e.ringe;const float z=65;
    var o=new Vector2(x+68,y+66);
    Vector2 Feld(Vector2 p)=>p*z+o;
    for(int i=0;i<5;i++)for(int j=0;j<5;j++){
       var v=Feld(new Vector2(i,j));
       u.Grund(v.x-31,v.y-31,62,62,0x110e18,.96f);u.Rahmen(v.x-31,v.y-31,62,62,Linie,.21f);
       u.Raute(v.x,v.y,2,Grau,.39f);
    }
    Fahrt.Lichtweg(a,lichtbahn);
    for(int i=1;i<lichtbahn.Count;i++){
       var c=Feld(lichtbahn[i-1]);var b=Feld(lichtbahn[i]);
       u.Strich(c.x,c.y,b.x,b.y,0xec7e32,.15f,12);
       u.Strich(c.x,c.y,b.x,b.y,Gold,.52f,5);u.Strich(c.x,c.y,b.x,b.y,Elfen,1,2);
       var d=Vector2.Lerp(c,b,Repeat(uiZeit*1.2f,1));u.Scheibe(d.x,d.y,4,Elfen);
    }
    var start=Feld(lichtbahn[0]);u.Stern(start.x,start.y,17);
    var linse=Feld(new Vector2(3,4));
    u.Scheibe(linse.x,linse.y,18,0x25708c);u.Kreis(linse.x,linse.y,16,Wasser,1,28,1,2);u.Stern(linse.x,linse.y,12,Wasser);
    for(int i=0;i<a.Length;i++){
       var v=Feld(Fahrt.spiegel[i]);int s=a[i]==0?-18:18;
       u.Strich(v.x-18,v.y-s,v.x+18,v.y+s,Gold,.66f,6);
       u.Strich(v.x-18,v.y-s,v.x+18,v.y+s,Elfen,1,2.1f);
       u.Scheibe(v.x,v.y,11,Dunkel);u.Wort(""+(i+1),v.x,v.y,13,Gold,1,1);
       if(u.Taste(v.x-29,v.y-29,58,58)){Wende(i);return;}
    }
 }
 void Sternenrad(float x,float y){
    float cx=x+196,cy=y+197;
    u.Scheibe(cx,cy,164,0x0d0e17);u.Kreis(cx,cy,162,Linie,1,90);
    for(int j=0;j<48;j++){
       float t=j*PI/24,dx=Sin(t),dy=-Cos(t),r=j%3==0?141:149;
       u.Strich(cx+r*dx,cy+r*dy,cx+155*dx,cy+155*dy,Gold,j%3==0?1:.688f);
       if(j%12==0)u.Wort(himmel[j/12].Substring(0,1),cx+181*dx,cy+181*dy,22,j==0?Wasser:Gold,3,1);
    }
    for(int i=0;i<3;i++){
       float r=125-i*36;
       int a=fahrt.e.ringe[i],c=a==0?Wasser:i==0?Gold:i==1?0xd4acff:Elfen;
       u.Kreis(cx,cy,r,c,.92f,88,1,2);u.Kreis(cx,cy,r-7,c,.43f,88);
       var v=new Vector2(Sin(a*PI/2),-Cos(a*PI/2));
       var p=new Vector2(cx,cy)+v*(r+7);var b=p-v*23;
       u.Strich(cx,cy,p.x,p.y,c,.34f,1.35f);
       for(int j=-9;j<=9;j++)u.Strich(p.x,p.y,b.x-v.y*j,b.y+v.x*j,c);
       u.Raute(cx-v.x*(r-8),cy-v.y*(r-8),5,c);
       if(Abs(Vector2.Distance(u.Maus,new Vector2(cx,cy))-r)<16&&u.Taste(x,y,392,394))Wende(i);
    }
    u.Stern(cx,cy,28,Elfen);
 }
 partial void Kompassspiel(){
    var f=fahrt;var e=f.e;bool meer=f.g.Meer;
    if(e.geloest[2]){Abschluss(2);return;}
    float x=Platte(meer?"Die Windrose":"Chor der Blinden",meer?"Das Sturmlicht":"Der Sternenkompass",922,661,out var y);
    x+=34;y+=137;
    u.Mulde(x,y,395,395,.95f);
    if(meer)Sturmlicht(x,y);else Sternenrad(x,y);
    var tx=x+437;
    u.Absatz(meer?"Lenke das Licht der Laterne durch die drei Spiegel zur blauen Linse.":"Stelle die drei Nadeln nach Norden. Beim Drehen bewegt sich die nächste kleinere Nadel mit.",tx,y+15,405,21,Elfen,4,1.31f);
    for(int i=0;i<3;i++){
       int a=e.ringe[i];
       string teil=meer?"Spiegel "+(i+1):nadeln[i]+"     ·     "+himmel[a];
       if(u.Knopf((i+1)+"    "+teil,tx,y+133+i*66,413,54,!meer&&a==0)||Ziffer(i)){Wende(i);return;}
    }
    if(hinweis)u.Absatz(meer?"Der Lichtstrahl muss zuerst nach oben, dann rechts und zuletzt nach unten laufen.":"Beginne außen. Drehe erst die nächste Nadel, wenn die vorherige nach Norden zeigt.",tx,y+360,413,15,Wasser);
    else u.Wort("Drehe direkt am Bild oder drücke 1, 2 oder 3.",tx,y+369,15,Grau);
    if(u.Knopf(TN(Bel.Buch)+"    Buch",x,y+438,231,46))Blaettern(2);
    if(u.Knopf(hinweis?"Hinweis ausblenden":"Hinweis",tx,y+438,413,46))hinweis=!hinweis;
 }
}
}
