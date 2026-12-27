using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int ratSeite=-2,amulettWahl=-1;
 string StimmeBuch(int nr){
    var f=fahrt;var e=f.e;
    if(nr!=3)return f.buch.records[nr].line;
    return f.g.Meer?e.preis>=0?"heimat":e.Anzahl==3?"ansegeln":"lotse":e.preis>=0?"stille":e.Anzahl==3?"namen":"schwur";
 }
 void Vorlesen(string nr)=>ton.Spreche("v-"+nr,fahrt.buch.Sage(nr));
 partial void Gastbeginn(){
    ratSeite=-2;amulettWahl=-1;
    if(fenster=="intro")Vorlesen(fahrt.g.Meer?"anleger":"docht");
    if(fenster=="gast")Vorlesen(StimmeBuch(3));
 }
 string Buchname(int nr)=>nr<3?fahrt.buch.records[nr].name:fahrt.g.Meer?"Alle an Bord":"Der Junge vor der Tür";
 string Buchstand(int nr){
    var f=fahrt;var e=f.e;
    if(nr==3)return e.preis>=0?"Eingelöst":e.Anzahl==3?"Belohnung":e.Anzahl+" / 3";
    if(e.geloest[nr])return "Geborgen";
    return nr==0?e.runde+" / 2":nr==1?e.samen+" / 3":f.g.Meer||f.Offen?"Offen":"Versiegelt";
 }
 void Buchbild(int nr,float x,float y,float a){
    if(fahrt.g.Meer){
       if(nr==3)u.Atlas("skippers",0,2,2,x,y,a,a,.028f);
       else u.Atlas("bounty",nr+3,3,3,x,y,a,a,.021f);
    }else u.Atlas("echoes",nr,2,2,x,y,a,a,.021f);
    u.Rahmen(x,y,a,a,Linie,.71f);
 }
 void Blaettern(int nr){
    if(fenster!="buch")Fenster("buch");
    else{ton.Ruhe();ton.Effekt("tap",.37f);}
    seiteBuch=nr;
 }
 void GangZumZiel(int nr,bool gehen){
    var f=fahrt;var punkt=f.Spur(nr);
    if(punkt==null)return;
    if(gehen){
       if(Vector2.Distance(f.p.ort,punkt.P)<2.57f){
         f.e.verfolge=nr;Fortfahren();f.Interaktion(punkt.id);
         return;
       }
       if(!f.Weg(punkt.P,punkt.id))return;
    }
    f.e.verfolge=!gehen&&f.e.verfolge==nr?-1:nr;f.geaendert=true;Fortfahren();
 }
 void Leseband(string id,float x,float y,float b,bool erneut=true){
    u.Grund(x,y-6,2,87,Gold,.64f);
    u.Absatz("»"+fahrt.buch.Sage(id)+"«",x+18,y+10,b-25,22,Elfen,4,1.26f);
    if(erneut&&u.Knopf("Noch einmal hören",x,y+104,194,36,false,true,0,14))Vorlesen(id);
 }
 void Prolog(){
    var f=fahrt;bool meer=f.g.Meer;
    float x=Platte(meer?"Kapitel II":"Kapitel I",reiseNamen[f.g.id],1084,593,out var y);
    x+=32;y+=129;
    u.Motiv(meer?"sunrise":"vesper",x,y,481,427,meer?.52f:.67f,.42f);
    u.Rahmen(x,y,481,427,Linie,.88f);
    x+=517;
    u.Rubrik(meer?"Pip    ·    Hafenmeister":"Vesper    ·    Dochtwächterin",x,y+19);
    Leseband(meer?"anleger":"docht",x,y+57,489);
    u.Absatz(meer?"Nimm das Treibgut am Fährhaus an dich. Erobere einen Schlüssel vom Zollkai oder vom Muschelhof, um zum Leuchtturm zu gelangen.":"Öffne das Vermächtnis südlich vom Stern. Die beiden Siegel für das Sternentor findest du in der Gießhalle und am Spiegelsee.",x,y+245,492,17,Text);
    u.Wort("WASD    Laufen        "+TN(Bel.Ansprechen)+"    Nehmen        F1    Hilfe",x,y+334,14,Grau,1);
    if(u.Knopf(meer?"An Land gehen":"Das Kloster betreten",x,y+373,502,52,true)||Gedrueckt(KeyCode.Return))Fortfahren();
 }
 void Amulette(float x,float y){
    var f=fahrt;bool meer=f.g.Meer;var teile=meer?f.w.maritime:f.w.charms;
    u.Wort("Wähle ein Amulett. Es überdauert die nächste Flut.",x,y,16,Text,1);
    for(int i=0;i<3;i++){
       var a=teile[i];float t=y+24+i*87;
       bool an=amulettWahl==i;
       if(u.Zeile(x,t,591,81,an)){amulettWahl=i;ton.Effekt("tink",.4f);}
       Fundbild(new Fund{slot=3,rank=4,set=a.set,gift=(meer?7:4)+i,fest=true},x+7,t+7,67);
       u.Wort(a.name,x+88,t+19,19,Gold,4);
       u.Absatz(a.note,x+88,t+42,481,14,Text,0,1.32f);
    }
    if(u.Knopf("Amulett annehmen",x,y+302,591,45,true,amulettWahl>=0)){
       var item=f.Lohn(amulettWahl);
       if(item==null)return;
       Speichern();ton.Effekt("epic",.58f);Vorlesen(StimmeBuch(3));
       Melde(item.name+(f.s.Finde(item.id)==null?" liegt vor dir.":" ist im Inventar."),4.3f);
    }
 }
 void RatHolen(int nr){ton.Ruhe();ratSeite=nr;ton.Effekt("tap",.33f);}
 void Gespraech(){
    var f=fahrt;var e=f.e;bool meer=f.g.Meer,rat=ratSeite!=-2;
    bool abholen=e.Anzahl==3&&e.preis<0;
    var haupt=f.Wegweiser(true);var q=rat&&ratSeite>=0?f.buch.records[ratSeite]:null;
    string name=rat?q?.name??haupt.titel:meer?abholen?"Die Kapitänskiste":e.preis>=0?"Heimkehr":"Alle an Bord":abholen?"Jorin":e.preis>=0?"Ein Funke bleibt":"Die drei Echos";
    float x=Platte(meer?"Pip    ·    Hafenmeister":"Vesper    ·    Dochtwächterin",name,1121,749,out var y);
    x+=34;y+=137;
    u.Atlas(meer?"skippers":"faces",0,2,2,x,y,421,421,.029f);u.Rahmen(x,y,421,421,Linie,.84f);
    u.Wort(meer?"Sonnenhafen":"Der letzte Docht",x+210,y+473,26,Elfen,3,1);
    u.Wort(meer?"Pips Logbuch":"Vespers Buch",x+210,y+517,16,Grau,0,1);
    for(int i=0;i<3;i++)u.Raute(x+177+i*33,y+553,7,i<e.Anzahl?Gold:Linie,1,i<e.Anzahl);
    x+=463;
    if(rat){
       u.Absatz("»"+f.Rat(ratSeite)+" "+(q==null?haupt.hinweis:f.buch.Sage(f.Stimme("spur"+ratSeite)))+"«",x,y+13,583,22,Elfen,4,1.32f);
       if(q!=null)Buchbild(ratSeite,x,y+149,123);
       float xx=x+(q==null?0:147);
       u.Rubrik(q?.place??"Hauptweg",xx,y+173);
       u.Absatz(q?.lead??haupt.hinweis,xx,y+214,q==null?561:437,16);
       if(q!=null&&u.Knopf("Hinweis anhören",x,y+306,236,38))Vorlesen(q.line);
       if(u.Knopf("Zeig mir den Weg",x,y+386,591,48,true)){
          if(f.Zeige(ratSeite))Fortfahren();else Melde("Im Augenblick ist der Weg blockiert.");
       }
       if(q!=null&&u.Knopf("Wie geht es auf dem Hauptweg weiter?",x,y+451,591,41))RatHolen(-1);
       if(u.Knopf("Zurück zum Gespräch",x,y+527,591,46))RatHolen(-2);
       return;
    }
    Leseband(StimmeBuch(3),x,y+1,577);
    if(abholen)Amulette(x,y+163);
    else{
       var teile=meer?f.w.maritime:f.w.charms;
       string satz=e.preis>=0?"Du hast „"+teile[e.preis].name+"“ erhalten.":meer?"Befreie die Möwen, prüfe die Waage und richte das Sturmlicht aus. Pip hält ein Amulett für dich bereit.":"Jede Erinnerung gewährt dir einen Segen. Sind alle drei geborgen, darfst du eines meiner Amulette wählen.";
       u.Absatz(satz,x,y+185-13*(u.textSkala-1),581,u.textSkala>1.2f?16:17,Text);
       for(int i=0;i<3;i++){
         float left=x+i*202,top=y+254;
         if(u.Zeile(left,top,185,173,false))Blaettern(i);
         Buchbild(i,left+39,top+9,107);
         u.Wort(Buchname(i),left+92,top+136-10*(u.textSkala-1),17,Elfen,4,1,0,1,170);
         u.Wort(Buchstand(i),left+92,top+157,13,Gold,1,1);
       }
       if(u.Knopf(meer?"Logbuch öffnen":"Buch öffnen",x,y+448,591,48,true))Blaettern(3);
    }
    if(u.Knopf("Um Rat fragen",x,y+527,287,46))RatHolen(f.Empfehlung());
    if(u.Knopf("Verabschieden",x+302,y+527,289,46))Fortfahren();
 }
 partial void Buchseite(){
    if(fenster=="intro"){Prolog();return;}
    if(fenster=="gast"){Gespraech();return;}
    var f=fahrt;var e=f.e;bool meer=f.g.Meer;
    if(Gedrueckt(KeyCode.DownArrow))Blaettern((seiteBuch+1)%4);
    if(Gedrueckt(KeyCode.UpArrow))Blaettern((seiteBuch+3)%4);
    float x=Platte(reiseNamen[f.g.id]+"   ·   "+e.Anzahl+" / 3",meer?"Pips Logbuch":"Vespers Buch",1144,692,out var y);
    x+=32;y+=132;
    u.Rubrik(meer?"Aufträge":"Erinnerungen",x,y+8);
    for(int j=0;j<4;j++){
      int i=(j+3)%4;
      float ty=y+34+j*98;bool aktiv=i==seiteBuch;
      if(u.Zeile(x,ty,313,89,aktiv))Blaettern(i);
      Buchbild(i,x+9,ty+9,71);
      u.Wort(Buchname(i),x+94,ty+30,20,Elfen,4,0,0,1,211);
      u.Wort(Buchstand(i)+(e.verfolge==i?"    ·    Aktiv":""),x+94,ty+61,14,e.verfolge==i?Wasser:Grau,1);
    }
    if(u.Knopf("Zum Hauptweg",x,y+469,313,48)){e.verfolge=-1;f.geaendert=true;Fortfahren();return;}
    x+=355;
    int id=seiteBuch;
    bool ziel=id==3,done=ziel?e.preis>=0:e.geloest[id],aktivierbar=!done&&f.Spur(id)!=null;
    var r=ziel?null:f.buch.records[id];
    u.Rubrik(r?.place??(meer?"Fährhaus":"Vespers Laterne"),x,y+8);
    u.Wort(Buchname(id),x,y+55,29,Elfen,3,0,.5f,1,479);
    Leseband(StimmeBuch(id),x,y+108,480);
    Buchbild(id,x+502,y+7,221);
    var a=meer?f.w.maritime:f.w.charms;
    string ort=meer?"Pip am Fährhaus":"Vesper bei der Laterne";
    string hinweis=ziel?(done?"Du hast das Amulett „"+a[e.preis].name+"“ erhalten.":e.Anzahl==3?"Kehre zu "+ort+" zurück, um ein Amulett zu wählen.":meer?"Wiege die Vorräte, befreie drei Möwen und richte das Sturmlicht aus. Die Reihenfolge bestimmst du.":"Finde drei verlorene Erinnerungen und kehre zu Vesper zurück. Der Hauptweg bleibt dir jederzeit offen."):(done?r.@out:r.lead);
    u.Absatz(hinweis,x,y+293,707,17,Text);
    u.Rubrik(ziel?(meer?"Pips Dank":"Vespers Dank"):"Segen dieser Flut    ·    7 Splitter",x,y+379);
    u.Wort(ziel?(done?a[e.preis].note:"Eines von drei legendären Amuletten"):r.effect,x,y+409,17,Wasser,1,0,0,1,720);
    if(u.Knopf(e.verfolge==id?"Markierung lösen":"Verfolgen",x,y+469,223,48,false,aktivierbar))GangZumZiel(id,false);
    if(u.Knopf("Karte",x+233,y+469,177,48)){Fenster("karte");var q=f.Spur(id);if(q!=null)Kartenort(q.P,q.name,q.id);}
    if(u.Knopf(ziel?"Zum Gespräch":"Hinlaufen",x+420,y+469,303,48,true,aktivierbar))GangZumZiel(id,true);
 }
}
}
