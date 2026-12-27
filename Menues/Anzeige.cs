using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 static readonly string[] schnell={"karte","sack","runen","buch","pause"};
 string ReiseTaste(int i)=>i==0?TN(Bel.Karte):i==1?TN(Bel.Inventar):i==2?TN(Bel.Runen):i==3?TN(Bel.Buch):"Esc";
 static readonly string[] namen={"Karte","Inventar","Runen","Buch","Pause"};
 static readonly int[] ordnung={7,0,1,2,3,4,5,6};
 static readonly string[] filterNamen={"Alle Stücke","Ab Magisch","Ab Selten","Ab Episch","Ab Legendär","Nur Unikate"};
 int filter;
 float neuBis;
 string oben,unten,gestorben;
 int obenFarbe;
 struct Anzeige { public Vector3 ort; public string text; public float ende; public int ton; public bool kritisch; public bool gestellt; public float seitlich; public Rect feld; }
 readonly List<Anzeige> zahlen=new List<Anzeige>(80);
 readonly List<Rect> hudNeu=new List<Rect>(16);
 readonly List<Rect> schilder=new List<Rect>(32);
 void Ereignis(string was,string weiter="",int farbe=Gold,float dauer=2.78f){
   oben=was;unten=weiter;obenFarbe=farbe;neuBis=fahrt.k.zeit+dauer;
 }
 partial void Echo(Fahrt.Impuls a){
   var f=fahrt;
   Erschuetterung(a);
   switch(a.art){
     case "menu": Fenster(a.text);break;
     case "zahl":
     case "gain":
       if(!trefferZahl)break;
       if(zahlen.Count>=58)zahlen.RemoveAt(0);
       bool ep=a.art=="gain";
       var p=f.g.Szene(a.p,ep?1.48f:a.hoehe);
       p.x+=.28f*Sin((f.k.Bild+zahlen.Count)*54.19f);
       zahlen.Add(new Anzeige{ort=p,ton=ep?0xc3bbff:a.c,text=ep?"+"+a.id+" EP":a.text,ende=f.k.zeit+.864f,kritisch=a.id==1&&!ep});
       break;
     case "bricht":
       if(!trefferZahl||string.IsNullOrEmpty(a.text))break;
       if(zahlen.Count>=58)zahlen.RemoveAt(0);
       zahlen.Add(new Anzeige{ort=f.g.Szene(a.p,a.hoehe),ton=a.c,text=a.text,ende=f.k.zeit+.864f});break;
     case "tierinfo":TierMeldung(a.text,a.id==1);break;
     case "place": Ereignis(a.text,f.g.zones[a.id].detail);break;
     case "boss": Ereignis(a.text,f.g.bosses[a.id].title,a.c,2.1f);break;
     case "geleit": Melde(a.text,4);break;
     case "gefaehrteFaellt":case "gefallen":case "angebot":case "gruppe":case "leid":if(!string.IsNullOrEmpty(a.text))Melde(a.text,3);break;
     case "geleitEnde":
       Wache entfernt=null;foreach(var e in tiere)if(e.Key.id==a.id){entfernt=e.Key;break;}
       if(entfernt!=null){tiere[entfernt].Dispose();tiere.Remove(entfernt);}
       break;
     case "level": Ereignis("Stufe "+a.id,TN(Bel.Runen)+"   Runenpunkt verteilen"+(f.TalenteFrei>0?"   ·   "+TN(Bel.Inventar)+"   Talentpunkt frei":""),0xffd989);break;
     case "item":
       var o=f.s.Finde(a.id);if(o!=null&&!taschenBlick)Melde(o.name+"   ·   "+f.w.rarity[o.rank]+"    ["+TN(Bel.Inventar)+"]",2.26f);break;
     case "high": Melde("Die Flut steigt. Achte auf die Wellen.");break;
     case "seal":
       Ereignis(a.text+" ist gefallen",f.probe?TN(Bel.Rueckkehr)+"   Neues Duell":a.id==2?"Das Licht kehrt zurück":f.k.Schluessel+" / 2   "+(f.g.Meer?"Schlüssel":"Siegel"),Gold,2.92f);break;
     case "death": gestorben=a.text;Fenster("tod");break;
     case "won": if(!f.probe)Fenster("sieg");break;
     case "memory": Ereignis(f.buch.records[a.id].name,(f.g.Bruch?"Spur gelesen   ·   ":"Erinnerung bewahrt   ·   ")+f.e.Anzahl+" / 3");break;
     case "bottle": Melde("Ein Rubintrank kehrt zurück.",1.51f);break;
     case "scrap": Melde("+"+a.id+" Splitter");break;
     case "craft": Melde("Verstärkung geglückt");break;
   }
 }
 void Beschriftung(string wort,float x,float y,float size,int c,int typ=0,int align=1,float alpha=1,float limit=0,float space=0){
   u.Wort(wort,x+1,y+1.6f,size,0x08060a,typ,align,space,.98f*alpha,limit);
   u.Wort(wort,x,y,size,c,typ,align,space,alpha,limit);
 }
 void Saum(float x,float y,float b,float h,float alpha=.82f,int ton=0x0b090f){
   float l=Min(55,b*.17f);
   u.Verlauf(x,y,l,h,ton,0,alpha);u.Grund(x+l,y,b-2*l,h,ton,alpha);
   u.Verlauf(x+b-l,y,l,h,ton,alpha,0);
 }
 void Meldekopf(){
    var f=fahrt;var s=f.s;var k=f.k;
    var c=f.w.cast[s.hero];
    u.Lupe(HudLupe);hudLinks=16*u.lupe;
    if(HudTeil(Hudteil.Kopf,out int kopf)){
    HudKarte(16,16,330,88);
    if(f.IstFalk)u.Wort(f.FigurenName.Substring(0,1),62,58,30,Elfen,4,1);else u.Miniatur(s.hero,62,58,32);
    u.Kreis(62,58,33,Gold,1,60,1,1.4f);u.Kreis(62,58,37,Linie,.82f,60);
    u.Scheibe(88,84,14,0x100b0b);u.Kreis(88,84,14,Gold,.92f);u.Wort(""+s.level,88,83,18,Elfen,5,1);
    if(u.Taste(22,20,84,80))Fenster("sack");
    u.Wort(f.FigurenName,116,38,22,Elfen,3,0,0,1,220);
    u.Symbol("splitter",122,61,7,Gold);
    u.Wort(s.splitter+"   ·   "+(f.probe?"Übung":f.Modus.name+(k.flut>0?"   ·   Flut "+(k.flut+1):"")),136,61,14,Text,1,0,0,1,200);
    var style=f.Waffenname;
    bool styleOver=u.Bereich(112,71,226,28);
    float tx=116+u.Kappe(TN(Bel.Kampfstil),116,84)+9;
    u.Wort(style,tx,84,14,styleOver?Elfen:Gold,1,0,0,1,336-tx);
    if(u.Taste(112,71,226,28))f.Stil((s.stil+1)%4);
    hudLinks=(16+88+10)*u.lupe;HudTeilEnde(Hudteil.Kopf,kopf);
    }
    int aufgabe=0;if(hinweise&&k.Boss==null&&!HudTeil(Hudteil.Aufgabe,out aufgabe)){u.Lupe(1);if(HudEinweisung)zeiger=false;else Wegmarke(f.Wegweiser());}
    else if(hinweise&&k.Boss==null){
       var q=f.Wegweiser();float y=hudLinks/u.lupe;
       int n=u.Zeilen(q.hinweis,294,14,1);float h=46+n*19;
       HudKarte(16,y,330,h);
       u.Symbol("ziel",36,y+20,8,Gold);
       u.Wort(q.titel,54,y+20,17,Elfen,3,0,0,1,282);
       u.Absatz(q.hinweis,34,y+45,294,14,Text,1,19f/14);
       if(!f.probe&&u.Taste(16,y,330,h))Fenster("buch");
       hudLinks+=(h+10)*u.lupe;HudTeilEnde(Hudteil.Aufgabe,aufgabe);
       u.Lupe(1);Wegmarke(q);
    }else zeiger=false;
    bool ruhe=!f.probe&&k.gefahr<=0&&k.Boss==null&&HudTeil(Hudteil.Status,out _);
    if(ruhe&&s.Punkte>0&&Statuszeile(TN(Bel.Runen),s.Punkte+(s.Punkte==1?" Runenpunkt frei":" Runenpunkte frei")))Fenster("runen");
    int talente=f.TalenteFrei;
    if(ruhe&&talente>0&&Statuszeile(TN(Bel.Inventar),talente+(talente==1?" Talentpunkt frei":" Talentpunkte frei"))){Fenster("sack");if(fenster=="sack")TalenteOeffnen();}
    var m=k.Boss;
    if(m!=null){
      u.Lupe(Min(LeistenLupe,1.15f));
      float a=u.w*.5f,w=470;
      HudKarte(a-w*.62f,8,w*1.24f,76);u.Belegt(a-w*.62f,8,w*1.24f,76);
      u.Wort(m.name,a,32,25,Elfen,3,1,0,1,w-250);var oberart=f.OberartVon(m);
      u.Wort(Oberarten.Name[(int)oberart],a-w*.56f,32,13,Oberarten.Farbe[(int)oberart],1,0,0,1,120);
      u.Balken(a-w/2,53,w,17,m.hp/m.max,0xc23a2c);
      for(int i=1;i<3;i++)u.Raute(a-w/2+w*i/3,61.5f,4,Gold,.85f,true);
      foreach(int side in new[]{-1,1}){u.Raute(a+side*(w/2+8),61.5f,9,Gold);u.Raute(a+side*(w/2+8),61.5f,4,Stil.Glut,1,true);}
      u.Wort(CeilToInt(m.hp)+" / "+CeilToInt(m.max),a,61,13,Elfen,1,1);
      if(f.GruppeDa){int zs=Zielstufe(m.id,out float za);string zt=zs>0?Zielwort(zs):"greift "+(m.opfer==0?"dich":f.Namevon(m.opfer))+" an";u.Wort(zt,a+w*.56f,32,13,zs>0?Zielfarbe(zs):Text,1,2,0,1,130);if(zs>0)Zielzeichen(a+w*.56f-Min(130,u.Breite(zt,13,1))-15,32,8,zs,za);}
      if(m.gesang>0&&m.ansage>0){
        u.Band(a-210,92,420,42,.93f,0x2a0f0c);
        u.Symbol("warnung",a-186,111,9,0xffb492);
        u.Wort(m.titel+(m.brechbar?"   ·   unterbrechen!":""),a,109,18,m.brechbar?0x9fe0ff:0xffb492,1,1,0,1,330);
        u.Balken(a-156,124,312,4,1-m.gesang/m.ansage,Stil.Glut);
      }
      u.Lupe(1);
    }
 }
 // Four quarter-circles with straight sections. The two optional
 // extents in a harbour district are additions to its corner radius.
 static Vector2 Kontur(Gebiet.Ort zone,int i){
    i%=36;int viertel=i/9;
    float t=PI*.5f*(viertel+i%9*.125f);
    return new Vector2((viertel==1||viertel==2?-1:1)*zone.rx+zone.r*Cos(t),
        (viertel>=2?-1:1)*zone.rz+zone.r*Sin(t));
 }
 void Kompass(){
    var f=fahrt;var k=f.k;var g=f.g;var p=f.p;
    u.Lupe(HudLupe);float x=u.w-120,y=106,r=78;
    float c=Cos(spielWinkel),s=Sin(spielWinkel),faktor=4.18f;
    var o=new Vector2(x,y);
    Vector2 Drehe(Vector2 a)=>new Vector2(a.x*c-a.y*s,a.x*s+a.y*c);
    Vector2 Lokal(Vector2 q)=>Drehe(q-p.ort)*faktor;
    if(!HudTeil(Hudteil.Karte,out int ring)){hudRechts=(y+r+24)*u.lupe;hudKartenrand=(x-104)*u.lupe;u.Lupe(1);return;} // der Platz bleibt frei, damit Tafeln darunter nicht springen
    u.Schein(x,y+20,330,330,0x000000,.75f);
    u.Scheibe(x,y,r+2,Dunkel,.895f);
    // Clip the world contours and path to the circular compass.
    void LinieKlein(Vector2 a,Vector2 b,int farbe,float alpha=1,float dicke=1){
      var v=b-a;float l=v.sqrMagnitude;
      if(l<1e-8f)return;
      float t=Clamp01(-Vector2.Dot(a,v)/l);float d=(a+t*v).sqrMagnitude;
      if(d>r*r)return;
      float mid=-Vector2.Dot(a,v)/l;
      var m=a+mid*v;float gap=Sqrt(Max(0,(r*r-m.sqrMagnitude)/l));
      var j=o+a+v*Max(0,mid-gap);var h=o+a+v*Min(1,mid+gap);
      u.Strich(j.x,j.y,h.x,h.y,farbe,alpha,dicke);
    }
    foreach(var road in g.roads){
       var a=Lokal(g.zones[road.from].P);var b=Lokal(g.zones[road.to].P);
       LinieKlein(a,b,0x876851,.5f,Max(2,road.r*1.382f));
    }
    foreach(var z in g.zones){
       var a=Lokal(z.P);
       if(a.magnitude>r+(z.rx+z.rz+z.r)*faktor)continue;
       var q=a+Drehe(Kontur(z,0)*faktor);
       for(int i=1;i<=36;i++){
         var b=a+Drehe(Kontur(z,i)*faktor);
         LinieKlein(q,b,z.c,k.gesehen[z.id]?.68f:.33f,1.23f);q=b;
       }
    }
    var ziel=f.Wegweiser().p;
    var begin=Vector2.zero;
    for(int i=0;i<f.route.Count;i++){
       var end=Lokal(f.route[i]);LinieKlein(begin,end,Wasser,.91f,1.64f);begin=end;
    }
    void Punkt(Vector2 a,int color,float size,bool rand=false){
       if(!rand&&a.sqrMagnitude>(r-3)*(r-3))return;
       var b=o+Vector2.ClampMagnitude(a,r-5);
       u.Raute(b.x,b.y,size,color,1,true);
    }
    if(!f.probe)foreach(var a in g.shrines)if(!k.offen[a.id]&&a.id!=2)Punkt(Lokal(a.P),a.id==8?Wasser:a.id<8?Gold:0xc2aae7,a.id==8?4:2.68f);
    if(!f.probe)foreach(var a in k.marken)Punkt(Lokal(a.ort),Elfen,3.6f,true);
    foreach(var a in k.gegner)if(a.hp>0)Punkt(Lokal(a.ort),a.Boss>=0?0xff775c:0xdb5448,a.Boss>=0?5:a.elite?3.5f:2);
    foreach(var a in k.beute)Punkt(Lokal(a.ort),f.w.Farbe(a.teil.rank),3);
    var zt=o+Vector2.ClampMagnitude(Lokal(ziel),r-7);
    if(hinweise)u.Kreis(zt.x,zt.y,5.5f+Sin(k.Bild*4)*1,Gold,1,18,1,1.66f);
    var dir=Drehe(Fahrt.Richtung(p.winkel));
    for(int j=-1;j<=1;j+=2){
       var q=o-dir*5+new Vector2(dir.y,-dir.x)*j*4;
       var v=o+dir*6;u.Strich(q.x,q.y,v.x,v.y,0xfff7df,1,2.4f);
    }
    u.Kreis(x,y,r+2,Gold,.92f,70);u.Kreis(x,y,r+5,Linie,.9f,70);
    var north=o+Drehe(Vector2.down)*(r+5);
    u.Scheibe(north.x,north.y,9,Dunkel);u.Wort("N",north.x,north.y,13,Gold,1,1);
    hudRechts=(y+r+24)*u.lupe;hudKartenrand=(x-104)*u.lupe;
    if(!f.probe&&(u.Maus-o).sqrMagnitude<7140&&u.Taste(x-85,y-85,170,170))Fenster("karte");
    HudTeilEnde(Hudteil.Karte,ring);
    if(!HudTeil(Hudteil.Ortskarte,out int karte)){u.Belegt(x-104,0,208,y+r+16);u.Lupe(1);return;}
    float zy=200;string wetter=Wetterzeile();
    float zh=g.Bruch&&!f.probe?wetter!=null?68:48:30;
    HudKarte(x-104,zy,208,zh+44);
    u.Wort(g.zones[k.anker].name,x,zy+17,16,Elfen,3,1,0,1,194);
    if(g.Bruch&&!f.probe){
      string zeit=Weltzeit.Datum(k.zeit)+"  ·  "+Weltzeit.Uhr(k.zeit)+" Uhr";
      u.Wort(zeit,x,zy+37,14,Text,0,1,0,1,194);
      if(wetter!=null)u.Wort(wetter,x,zy+56,13,Wasser,0,1,0,1,194);
    }
    float ky=zy+zh;string hell=null;
    for(int i=0;i<5;i++){
       float cx=x-98+i*39.5f;bool frei=!f.probe||i==1||i==4,over=u.Bereich(cx,ky,37,37);
       if(u.Knopf("",cx,ky,37,37,false,frei))Fenster(schnell[i]);
       u.Symbol(schnell[i]=="buch"&&g.Bruch?"ziel":schnell[i],cx+18.5f,ky+18,9,over?Elfen:Gold,frei?1:.4f);
       if(over)hell=namen[i]+"   "+ReiseTaste(i);
    }
    hudRechts=(ky+54)*u.lupe;hudKartenrand=(x-104)*u.lupe;
    if(hell!=null){u.Kappe(hell,x,ky+54,14,true);hudRechts+=20*u.lupe;}
    u.Belegt(x-104,0,208,ky+44);HudTeilEnde(Hudteil.Ortskarte,karte);u.Lupe(1);
 }
 void Kugel(float x,float y,float wert,float max,int c,string name){
    u.Scheibe(x,y,55,0x0b0709,.96f);
    u.Phiole(x,y,46,wert/max,fahrt.k.Bild,c);
    u.Kreis(x,y,47,Linie,1,65,1,2.4f);
    u.Kreis(x,y,50,Gold,.91f,65,1,1.12f);
    u.Kreis(x,y,55,Linie,.82f,65);
    u.Raute(x,y-53,5,Gold,1,true);u.Raute(x,y+53,5,Gold,1,true);
    Beschriftung(""+CeilToInt(wert),x,y-6,24,0xfff6e5,5);
    Beschriftung(name,x,y+15,12.5f,0xf2e5d6,1,1,1,74);
    if(u.Bereich(x-52,y-50,104,100))Beschriftung(CeilToInt(wert)+" / "+RoundToInt(max),x,y-72,16,Elfen,1);
 }
 void Kunstleiste(){
    var f=fahrt;var p=f.p;
    u.Lupe(LeistenLupe);
    float x=u.w*.5f,y=u.h-78;
    u.Schein(x,y+10,1180,250,0x000000,.55f);
    u.Schatten(x-314,y-43,628,90,18,.6f);
    u.NeunTeil("Flaeche",x-330,y-43,660,90,10,.3125f,0x241b1c,.97f,.97f,0x0d0a0d);u.Korn(x-326,y-39,652,82,.3f);
    u.Verlauf(x-300,y-39,600,34,0x9a4f24,.22f,0,true);
    u.NeunTeil("Rahmen",x-330,y-43,660,90,10,.3125f,Stil.Bronze,.95f);
    int zs=ZielstufeHoechste(out float za);Zielrand(x-330,y-43,660,90,zs,za);
    u.Schutz(x-376,y-56,752,111);u.Belegt(x-376,y-60,752,138);
    float xp=f.s.level>=f.w.maxLevel?1:f.s.xp/(float)f.s.Grenze;
    u.Balken(x-250,y+53,500,4,xp,Gold);
    if(u.Bereich(x-262,y+45,524,20))Beschriftung(f.s.xp+" / "+f.s.Grenze+" EP",x,y+68,13,Gold,1);
    u.Raute(x,y-42,6,Gold,1,true);u.Raute(x,y-42,3,Dunkel,1,true);
    Kugel(x-318,y,p.hp,f.fx.hp,0xc21d21,"LEBEN");
    Kugel(x+318,y,p.fokus,f.fx.fokus,0x2281d7,"FOKUS");
    KlassenkraftHud(x+318,y-76);
    Zielzeichen(x-364,y-46,14,zs,za);
    if(p.schild>0){
      u.Kreis(x-318,y,57,Wasser,1,54,Clamp01(p.huelle/4),3);
      Beschriftung("+"+CeilToInt(p.schild),x-318,y-67,14,Wasser,1);
    }
    for(int j=0;j<8;j++){
       int i=ordnung[j];
       float cx=x+(j-3.5f)*64+(j==0?-6:j==7?6:0);
       bool trank=i==7;
       float cd=trank?p.trankzeit:p.cd[i];
       string taste=trank?TN(Bel.Rubintrank):ZauberTaste(i);
       bool over=u.Bereich(cx-29,y-35,58,74);
       int farbe=trank?Rot:f.Farbe(i);
       float a=trank||i==6?23:27;
       u.Grund(cx-a-2,y-a-5,2*a+4,2*a+4,0x0b0809);
       if(trank)Gegenstandsbild("trank_rubin",cx-a,y-a-3,a*2);else u.Atlas("spells",i,3,3,cx-a,y-a-3,a*2,a*2,.021f);
       bool leer=trank?p.traenke==0:p.fokus<f.fx.kosten[i];
       if(i<2&&f.s.stil>0){
          u.Verlauf(cx-a,y-a-3,2*a,2*a,farbe,.05f,.45f,true);
          u.Raute(cx,y-3,14,Elfen,.81f);
          u.Stern(cx,y-3,18,Elfen);
       }
       if(leer)u.Grund(cx-a,y-a-3,2*a,2*a,0x0f1018,.69f);
       if(cd>.05f){
         float dl=Clamp01(cd/(trank?1.58f:f.Pause(i)));
         u.Grund(cx-a,y-a-3,2*a,2*a*dl,0x090711,.88f);
         if(cd>.31f)Beschriftung(cd<1?cd.ToString("0.0"):""+CeilToInt(cd),cx,y-4,23,Elfen,5);
       }
       if(over)u.Schein(cx,y-3,a*3.6f,a*3.6f,farbe,.4f);
       u.NeunTeil("KnopfRahmen",cx-a-3,y-a-6,2*a+6,2*a+6,6,.25f,over?0xffe9c0:cd>0||leer?Linie:Gold,1);
       float laenge=Clamp(7*taste.Length+9,19,62);
       u.NeunTeil("KnopfFlaeche",cx-laenge*.5f,y+20,laenge,19,4,.25f,0x32272a,1,1,0x151013);
       u.NeunTeil("KnopfRahmen",cx-laenge*.5f,y+20,laenge,19,4,.25f,Stil.Bronze,.9f);
       u.Wort(taste,cx,y+29,14,Elfen,5,1,.65f,1,laenge-4);
       if(trank)Beschriftung(""+p.traenke,cx+15,y+9,17,Elfen,5);
       // Zusatztränke nur nennen, wenn welche da sind oder wirken; mit Namen statt bloßer Tastenbuchstaben.
       if(trank&&(f.s.fokusflaschen>0||f.s.staerkeflaschen>0||f.s.staerkung>0)){
         string zusatz=f.s.fokusflaschen>0?TN(Bel.Fokustrank)+" Fokus "+f.s.fokusflaschen:"";
         if(f.s.staerkung>0)zusatz+=(zusatz!=""?"  ·  ":"")+"Kraft "+f.s.staerkung.ToString("0")+" s";
         else if(f.s.staerkeflaschen>0)zusatz+=(zusatz!=""?"  ·  ":"")+TN(Bel.Krafttrank)+" Kraft "+f.s.staerkeflaschen;
         u.Wort(zusatz,cx-a,y+42,13,Text);
       }
       if(over){
         float l=cx-171,top=y-218;
         u.Tafel(l,top,342,132);
         u.Wort(trank?"Rubintrank":f.Titel(i),l+17,top+24,21,farbe,3);
         string txt=trank?"Stellt 46,5 % deines Lebens wieder her. In der Zuflucht kannst du nachfüllen.":f.KlassenHinweis(i);
         if(i<2&&f.s.stil==1)txt=i==0?"Der Mondpfeil gibt dir bei einem Treffer Fokus zurück.":"Ein breiter Lichtstreifen trifft mehrere Ziele auf seinem Weg.";
         if(i<2&&f.s.stil==2)txt=i==0?"Nähere dich dem Ziel und löse einen Flutschnitt aus. Ein Treffer füllt deinen Fokus.":"Eine Woge stößt Gegner zurück und verleiht dir eine Barriere.";
         var akt=i>=2&&i<=5?Talentpfade.Aktion(f.s.TalentBaum,f.s.level,f.Talente,i):null;
         if(akt!=null)txt=akt.Text;
         u.Absatz(txt,l+17,top+52,310,14,Text,0,1.31f);
         u.Wort(trank?p.traenke+" / 3 Tränke":f.fx.kosten[i]+" Fokus   ·   "+f.Pause(i).ToString("0.##")+" s Abklingzeit",l+17,top+113,13,Gold,1);
         if(u.Taste(cx-29,y-35,58,74)){if(trank)f.Trank();else f.Wirke(i);}
       }
    }
 }
 // Aufforderung am Ort: Taste und Handlung
 bool Aufforderung(string text,int farbe,float c,float y,Fund fund=null){
   float b=Clamp(u.Breite(text,17,4)+u.Breite(TN(Bel.Ansprechen),14,1)+66+(fund!=null?38:0),200,520),x=c-b/2;bool over=u.Bereich(x,y,b,42);
   u.Schatten(x,y,b,42,12,.5f);u.NeunTeil("KnopfFlaeche",x,y,b,42,6,.25f,0x2a2022,over?.99f:.93f,over?.99f:.93f,0x0f0b0e);
   if(over)u.Verlauf(x+4,y+14,b-8,26,Stil.Glut,0,.3f,true);
   u.NeunTeil("KnopfRahmen",x,y,b,42,6,.25f,Gold,over?1:.75f);u.Belegt(x,y,b,42);
   float k=u.Kappe(TN(Bel.Ansprechen),x+14,y+21,14);if(fund!=null){Fundbild(fund,x+k+22,y+6,30);u.Rahmen(x+k+22,y+6,30,30,farbe,.8f);k+=38;}
   u.Wort(text,x+(b+k+14)*.5f,y+21,17,farbe,4,1,0,1,b-k-34);
   return u.Taste(x,y,b,42);
 }
 void Rede(string wer,string text,float c,float y){
   float b=textGroesse>1.001f?Min(820,u.w-2*376*HudLupe/u.lupe):820;string alles=string.IsNullOrEmpty(wer)?text:wer+"    ·    "+text;
   int n=u.Zeilen(alles,b-90,18,4);float h=22+n*23;y-=h-45;
   u.Band(c-b/2,y,b,h,.96f);u.Belegt(c-b/2,y,b,h);
   int i=0;foreach(var z in u.Umgebrochen(alles,b-90,18,4))u.Wort(z,c,y+h*.5f+(i++-(n-1)*.5f)*23,18,Elfen,4,1,0,1,b-100);
 }
 float RedeUnten=>fahrt.KlassenkraftFrei?210+15*u.textSkala:206; // über der Klassenkraft, sonst dicht über der Zauberleiste
 void Nahes(){
   u.Lupe(LeistenLupe);
   var f=fahrt;int id=f.Nah();
   var k=f.k;float c=u.w/2;
   if(BefreienHud(c))return;
   bool belegt=true; // unten steht schon ein Hinweis: Reden rücken darüber, die Tastenzeile bleibt weg
   if(k.heimkehr>0){
     Saum(c-170,u.h-204,340,43);Beschriftung("Rückkehr zur Zuflucht",c,u.h-185,17,Gold,1);
     float len=244*(1-k.heimkehr/1.68f);u.Grund(c-len/2,u.h-165,len,3,Wasser);
   }else if(id>=0){
     var l=f.Teil(id);
     string name=l==null?f.g.shrines[id].action+"   ·   "+f.g.shrines[id].name:"Nehmen   ·   "+l.teil.name;
     int col=l!=null?f.w.Farbe(l.teil.rank):Elfen;
     if(l==null&&nachLage&&HudKampf&&k.Boss==null)belegt=false; // Erz und Kräuter warten bis nach dem Kampf; die Taste wirkt trotzdem
     else if(Aufforderung(name,col,c,u.h-204,l?.teil))f.Interaktion(id);
   }else if(f.FischAktionText(out string fischText)||f.ErinnerungAktionText(out fischText)||Herkunftsweg.AktionText(f,out fischText)||f.MuehleEingangText(out fischText)||f.AusbilderText(out fischText)||f.FundortAktionText(out fischText)||f.TierAktionText(out fischText)&&!(nachLage&&f.Versuch!=null&&f.Versuch.phase==0&&!f.TierFutter(f.Versuch.Art,false,out _))){ // ohne passendes Futter gibt es nichts anzubieten
      if(Aufforderung(fischText,Elfen,c,u.h-204)&&!f.FischAktion())f.Interaktion();
    }else if(f.probe){
     belegt=false;Saum(c-310,u.h-193,620,36,.82f);
     Beschriftung(f.k.tot[0]?TN(Bel.Ansprechen)+"   Beute nehmen      "+TN(Bel.Inventar)+"   Inventar      "+TN(Bel.Rueckkehr)+"   Neues Duell":TN(Bel.Kampfstil)+"   Stil wechseln      V   Kamera      "+TN(Bel.Rueckkehr)+"   Noch einmal      Esc   Pause",c,u.h-175,14,Elfen,1);
   }else belegt=false;
   if(!f.probe&&f.geselle!=null&&f.geselle.bis>k.zeit&&!string.IsNullOrEmpty(f.geselle.text)){
     Rede(f.g.Meer?"Pip":"Vesper",f.geselle.text,c,u.h-(belegt?265:RedeUnten));
   }
   else if(f.FundortText.Length>0)Rede(null,f.FundortText,c,u.h-265);
   else if(DorfRedeSichtbar(f)&&!HudEinweisung)Rede(f.DorfRedeName,f.DorfRedeText,c,u.h-(belegt?265:RedeUnten));
   else if(hinweise&&!f.probe&&f.Daheim&&k.zeit<144&&!f.Einweisung.Laeuft&&k.gefahr<=0&&!belegt&&!zeiger&&!nachLage){
     Saum(c-310,u.h-193,620,36,.75f);
     string ti=TN(Bel.Inventar),tk=TN(Bel.Karte);
     string tipp=f.s.Tasche>0?(f.g.Bruch?ti+"   Ausrüstung ansehen      "+tk+"   Jagdkarte      "+TN(Bel.Kampfstil)+"   Kampfstil":ti+"   Ausrüstung ansehen      "+tk+"   Karte      "+TN(Bel.Buch)+"   Tagebuch")
         :Schulter?"WASD   Bewegen      Linksklick   Angriff      "+tk+"   Karte":"WASD   Bewegen      Linksklick   Laufen      "+tk+"   Karte";
     Beschriftung(tipp,c,u.h-175,14,Elfen,1);
   }
   if(neuBis>k.zeit&&!string.IsNullOrEmpty(oben)){
      float a=Clamp01(-k.Seit(neuBis)*1.84f);
      float hoch=k.Boss!=null?206:150,eb=textGroesse>1.001f?Min(684,u.w-2*376*HudLupe/u.lupe):684;u.Band(c-eb/2,hoch,eb,80,.94f*a);u.Belegt(c-eb/2,hoch,eb,80);
      u.Wort(oben,c,hoch+28,26,obenFarbe,3,1,0,a,eb-120);
      u.Wort(unten,c,hoch+58,16,Elfen,1,1,0,a,eb-120);
   }
   u.Lupe(1);
 }
 bool Schild(Vector2 pos,int id,string text,int farbe,bool nah,bool beute){
   float grad=beute?14:16,b=Clamp(u.Breite(text,grad,beute?1:4)+20,56,260);
   if(pos.x<15||pos.x>u.w-15||pos.y<19||pos.y>u.h-124)return false;
   Rect box=new Rect(Clamp(pos.x-b*.5f,6,u.w-b-6),pos.y-24,b,24);
   // Tafeln und Karten der Anzeige gehen vor: seitlich ausweichen, sonst entfällt das Schild
   foreach(var q in hudAlt)if(q.Overlaps(box)){
      if(!nah&&id!=5&&(box.center.x<q.xMin+q.width*.25f||box.center.x>q.xMax-q.width*.25f)==false)return false;
      box.x=box.center.x>q.center.x?q.xMax+6:q.xMin-b-6;
   }
   if(box.x<4||box.xMax>u.w-4)return false;
   foreach(var q in hudAlt)if(q.Overlaps(box))return false;
   for(int a=0;a<8;a++){
     bool frei=true;
     foreach(var q in schilder)if(q.Overlaps(box)){box.y=q.yMin-27;frei=false;break;}
     if(frei)break;
   }
   if(box.y<22||pos.y-box.y>183)return false;
   foreach(var q in hudAlt)if(q.Overlaps(box))return false; // beim Stapeln in eine Tafel geraten
   schilder.Add(box);
   float cx=box.center.x,y=box.y;
   bool hover=!Schulter&&box.Contains(u.Maus);
   u.NeunTeil("KnopfFlaeche",box.x,y,b,24,5,.25f,0x171215,nah||hover?.97f:.82f,nah||hover?.97f:.82f,0x0c090c);
   u.NeunTeil("KnopfRahmen",box.x,y,b,24,5,.25f,hover||nah?farbe:Stil.Bronze,hover||nah?.95f:.45f);
   u.Wort(text,cx,y+11.5f,grad,hover?Elfen:farbe,beute?1:4,1,0,1,b-10);
   return !Schulter&&u.Taste(box.x,y,b,24);
 }
 // Text in der Welt, der eine Tafel der Anzeige auch nur anschneidet, entfällt
 bool NebenTafeln(float x,float y,string text,float grad,int typ=1){
   float b=u.Breite(text,grad,typ)*.5f+4;var box=new Rect(x-b,y-grad*.7f,2*b,grad*1.4f);
   foreach(var q in hudAlt)if(q.Overlaps(box))return false;
   return true;
 }
 // Name oder Zustand über einer Figur: entfällt neben Tafeln und Schildern und hält seinen Platz für alles, was danach kommt.
 bool Figurenschild(float x,float y,string text,float grad){
   if(!NebenTafeln(x,y,text,grad))return false;
   float b=u.Breite(text,grad,1)*.5f+4;var box=new Rect(x-b,y-grad*.7f,2*b,grad*1.4f);
   foreach(var q in schilder)if(q.Overlaps(box))return false;
   schilder.Add(box);return true;
 }
 // Zwei Zahlen zugleich stehen nebeneinander statt ineinander. Der Platz wird einmal gewählt, sonst wackelt die Zahl.
 void ZahlNebenZahl(ref Anzeige a,Vector2 v,float hub){
   if(a.gestellt)return;a.gestellt=true;
   float g=a.kritisch?29:22,b=u.Breite(a.text,g,5)+10;
   for(int n=0;n<7;n++){
     a.seitlich=(n+1)/2*(n%2==1?1:-1)*(b*.5f+14);bool frei=true;
     var w=v;w.x+=a.seitlich;ZahlAusweichen(a,ref w);var box=new Rect(w.x-b*.5f,w.y-hub-16,b,32);
     foreach(var z in zahlen)if(z.gestellt&&z.feld.Overlaps(box)){frei=false;break;}
     if(frei)return;
   }
 }
 // Schwebende Zahlen steigen über ein Schild statt durch seine Schrift. Maßgeblich ist der ganze Weg der Zahl, sonst spränge sie unterwegs.
 void ZahlAusweichen(Anzeige a,ref Vector2 v){
   float g=a.kritisch?29:22,b=u.Breite(a.text,g,5)*.5f+4,h=g*.6f;
   for(int n=0;n<6;n++){
     bool frei=true;
     var bahn=Rect.MinMaxRect(v.x-b,v.y-63-h,v.x+b,v.y+h);
     foreach(var q in schilder)if(q.Overlaps(bahn)){v.y=q.yMin-h-2;frei=false;break;}
     if(frei)foreach(var q in hudAlt)if(q.Overlaps(bahn)){
       if(q.xMax<u.w*.5f)v.x=q.xMax+b+4;else if(q.xMin>u.w*.5f)v.x=q.xMin-b-4; // Spalten: zur Mitte
       else if(q.yMin>u.h*.5f)v.y=q.yMin-h-2;else v.y=q.yMax+65+h;              // Leisten unten, Banner oben
       frei=false;break;
     }
     if(frei)break;
   }
   if(v.y-63<24)v.y=87;
 }
 static bool DorfRedeSichtbar(Fahrt f)=>!f.probe&&f.DorfRedeBis>f.k.zeit&&f.DorfRedeBis-f.k.zeit<30&&!string.IsNullOrEmpty(f.DorfRedeText);
 void ImFeld(){
   var f=fahrt;var k=f.k;ZielwarnungTick();
   schilder.Clear();
   int nah=f.Nah(),zielId=-1;var ziel=Vector2.zero;
   if(!f.probe&&f.geselle!=null&&f.geselle.bis>k.zeit&&!string.IsNullOrEmpty(f.geselle.text)||DorfRedeSichtbar(f)){
     schilder.Add(new Rect(u.w/2-350,u.h-(nah<0?RedeUnten:265),700,45));
   }
   if(nah>=0)schilder.Add(new Rect(u.w/2-206,u.h-204,412,40));
   foreach(var m in k.gegner){
      if(m.hp<=0||m.Boss>=0||m.alarm<=0&&markiert!=m.id&&m.hp>=m.max&&m.verdacht<=0)continue;
      var weltpunkt=f.g.Szene(m.ort,m.hoch+.215f);var z=Kartenort(weltpunkt);
      if(z.x<10||z.x>u.w-10||z.y<14||z.y>u.h-19)continue;
      if(!WeltBeschriftungSichtbar(weltpunkt))continue;
      bool aktiv=markiert==m.id;
      // Zustand über dem Tier: Fragezeichen sucht nach einem Geräusch, Text bei Flucht und Aufgabe.
      string lage=m.ergeben?"gibt auf":m.verschont?"verschont":m.flucht>0?"flieht":m.alarm<=0&&m.verdacht>0?"?":m.rufzeit>0?"!":null;
      if(lage!=null&&Figurenschild(z.x,z.y+20,lage,lage.Length==1?24:14))Beschriftung(lage,z.x,z.y+20,lage.Length==1?24:14,lage=="?"||lage=="!"?Gold:Grau,1,1);
      if(m.alarm<=0&&!aktiv&&m.hp>=m.max)continue;
      float w=m.elite?111:66;
      int col=m.starr>0?Wasser:m.elite?Gold:0xe54739;
      u.Grund(z.x-w/2-2,z.y-2,w+4,9,0x130c11,.91f);
      u.Grund(z.x-w/2,z.y,w*Clamp01(m.hp/m.max),5,col);
      Gegnerziel(m,z);Zielzeichen(z.x-w/2-15,z.y+2,8,Zielstufe(m.id,out float za),za);string gn=aktiv?m.name+" · "+Oberarten.Name[(int)f.OberartVon(m)]:m.name;if((aktiv||m.elite)&&Figurenschild(z.x,z.y-15,gn,15))Beschriftung(gn,z.x,z.y-15,15,aktiv?Elfen:Gold,1,1);
   }
   if(!f.probe)foreach(var a in f.g.shrines){
      if(k.gefahr>0&&(nah!=a.id||nachLage&&k.Boss==null)||k.offen[a.id]||a.id==2&&f.Offen||a.id==13&&!f.Offen&&!f.g.Meer&&!f.g.Bruch||Vector2.Distance(f.p.ort,a.P)>14.75f)continue;
      var weltpunkt=f.g.Szene(a.P,a.id==8?(f.g.Meer?2.04f:2.36f):a.id==2?3.5f:a.id==7?1.95f:1.41f);
      var v=Kartenort(weltpunkt);if(v.x<0||v.x>u.w||v.y<0||v.y>u.h||!WeltBeschriftungSichtbar(weltpunkt))continue;
      if(Schild(v,a.id,a.name,a.id==8?Wasser:0xffe6be,nah==a.id,false)){zielId=a.id;ziel=a.P;}
   }
   foreach(var b in k.beute){
      var a=b.teil;int id=a.id+Fahrt.ErstesTeil;
      if(k.gefahr>0&&nah!=id&&a.rank<4||a.rank<filter&&nah!=id||Vector2.Distance(f.p.ort,b.ort)>16)continue;
      var weltpunkt=f.g.Szene(b.ort,.495f);var v=Kartenort(weltpunkt);if(v.x<0||v.x>u.w||v.y<0||v.y>u.h||!WeltBeschriftungSichtbar(weltpunkt))continue;
      if(Schild(v,id,a.name,f.w.Farbe(a.rank),nah==id,true)){zielId=id;ziel=b.ort;}
   }
   if(zielId>=0){
     if(Vector2.Distance(f.p.ort,ziel)<2.13f)f.Interaktion(zielId);
     else f.Weg(ziel,zielId);
   }
   for(int j=zahlen.Count-1;j>=0;j--){
     var a=zahlen[j];float t=-k.Seit(a.ende)/.864f;
     if(t<=0){zahlen.RemoveAt(j);continue;}
     var v=Kartenort(a.ort);if(v.x<0||v.x>u.w||v.y<0||v.y>u.h||!WeltBeschriftungSichtbar(a.ort))continue;
     ZahlNebenZahl(ref a,v,63*(1-t*t));v.x+=a.seitlich;
     ZahlAusweichen(a,ref v);float zy=v.y-63*(1-t*t),zb=u.Breite(a.text,a.kritisch?29:22,5)+6;
     a.feld=new Rect(v.x-zb*.5f,zy-16,zb,32);zahlen[j]=a;
     Beschriftung(a.text,v.x,zy,a.kritisch?29:22,a.ton,5,1,Clamp01(t*3.1f));
   }
 }
 void Anzeigen(){
    var f=fahrt;
    if(f.p.schmerz>0){
      float a=Clamp01(f.p.schmerz)*.58f;
      u.Verlauf(0,0,u.w*.143f,u.h,0xbf2014,a,0);u.Verlauf(u.w*.857f,0,u.w*.143f,u.h,0xbf2014,0,a);
    }
    HudBeginn();HudLage();FlickWache();hudAlt.Clear();hudAlt.AddRange(hudNeu);u.hudFelder.Clear();
    ImFeld();Meldekopf();Kompass();
    if(f.g.Meer&&!f.probe)hudRechts+=36;
    Gruppenanzeige();
    EinweisungHud();if(!HudEinweisung){if(!nachLage||!HudKampf)KraeuterHud();}if(HudEinweisung&&!vorOrt)vorOrtZahl=0;else VorOrtHinweise();u.Lupe(1);
    if(vorOrtGross==0){Nahes();if(HudTeil(Hudteil.Leiste,out int leiste)){Kunstleiste();Rollenleiste();HudTeilEnde(Hudteil.Leiste,leiste);}}u.Lupe(1);
    Wasseranzeige(f);
    TierHud();
    hudNeu.Clear();hudNeu.AddRange(u.hudFelder);
    if(f.g.Meer&&!f.probe){
       float n=f.k.Bild%44;
       u.Lupe(HudLupe);float px=u.w-120,py=300;
       Beschriftung(n>=16.2f&&n<28?"Hochwasser":n<16.2f?"Flut steigt":"Ebbe",px,py,14,Wasser,1);
       u.Balken(px-60,py+14,120,4,(f.Pegel+.72f)/1.393f,Wasser);u.Lupe(1);
    }
    if(!nachLage)Beschriftung(strahlen?"DXR":"Raster",u.w-24,u.h-20,12.5f,Grau,1,2,.81f);
    HudEnde();
 }
}
}
