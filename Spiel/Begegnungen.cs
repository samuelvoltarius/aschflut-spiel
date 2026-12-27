using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Fahrt {
 public float Pegel=>Gebiet.Pegel(k.Bild);
 void Hochwasser(float dt){
   float t=k.Bild%44;int i=k.anker;
   if(t<16.2f||t-dt>=16.2f||k.gefahr<=0||k.gewonnen||!(i>=1&&i<=5||i==8||i==9))return;
   var z=g.zones[i];float a=Winkel(p.ort-z.P)+.14f;
   for(int j=0;j<3;j++){
     Vector2 q=z.P-Richtung(a)*((2-j)*2.5f)-Richtung(a+PI/2)*(z.r+.27f);
     k.zeichen.Add(new Zeichen{ort=q,form="line",art="ray",winkel=a+PI/2,breit=1.04f,lang=2*z.r+.54f,
       c=0x44e7e1,dauer=2.1f+.68f*j,schaden=fx.hp*.116f,flut=true});
   }
   Anstoss("high",p.ort,0x44e7e1);
 }
 void Muster(Wache m,float d){
   var zo=Zort(m);
   int ph=m.phase,b=m.Boss,u=m.k%3,n=m.combo++,j=n%5;
   m.winkel=Winkel(zo-m.ort);float a=m.winkel;
   void Z(string form,float zeit,string art="hit",float r=1,float innen=0,float kraft=1,Vector2? ort=null,
     float? winkel=null,float lang=5,float breit=1,float bogen=1,float tempo=0,int farbe=0){
     k.zeichen.Add(new Zeichen{form=form,art=art,dauer=zeit,r=r,innen=innen,ort=ort??m.ort,
      winkel=winkel??a,lang=lang,breit=breit,bogen=bogen,tempo=tempo,wer=m.id,c=farbe==0?m.farbe:farbe,schaden=kraft*m.kraft});
   }
   void Schlag(bool schnell=false)=>Z("arc",schnell?.416f:.69f,r:m.r+(schnell?1.08f:1.67f),bogen:schnell?1.29f:1.41f);
   void Regen(int w,int c,float faktor=1){
     for(int i=0;i<3+w;i++){
       var ziel=i==0?zo:zo+Richtung(2*PI*i/(2+w)+m.combo)*2.94f;
       Z("disc",.97f+.19f*i,"pool",1.55f,kraft:faktor*.8f,ort:ziel,farbe:c);
     }
   }
   void Faecher(int zahl,float winkel,float tempo=6.4f){
      for(int i=0;i<zahl;i++)Z("line",.74f,"bolt",winkel:a+(i-(zahl-1)*.5f)*winkel,lang:7.9f,breit:.215f,tempo:tempo,kraft:.67f);
   }
   void Puls(int zahl){
      for(int i=0;i<zahl;i++)Z("disc",.89f+i*.43f,"surge",2.39f*(i+1),Max(0,i*2.39f-.3f),.69f);
   }
   void Bahn(Vector2 von,float richtung,float laenge,float halb,float pause,float kraft=1){
      Z("line",pause,"ray",ort:von,winkel:richtung,lang:laenge,breit:halb,kraft:kraft);
   }
   void Stern(int zahl,int phase){
      for(int i=0;i<zahl;i++){
         float w=a+i*PI*2/zahl;Bahn(m.ort,w,10.4f,.51f,1.22f);
         if(phase>0)Bahn(m.ort,w+PI/zahl,10.4f,.6f,2.2f);
      }
   }
   void Rad(float w,int zahl,float pause,float weit,float drehung,float halb=.35f){
      for(int i=0;i<zahl;i++)Bahn(m.ort,w+drehung*i,weit,halb,pause+.135f*i,.82f);
   }
   void Spiegel(int zahl,int phase){
     for(int i=0;i<zahl;i++){
        float w=a+(m.combo%2==1?1:-1)*.41f*i;
        Bahn(zo+Richtung(w-PI/2)*7.44f,w+PI/2,14.88f,.41f+.056f*phase,1.11f+.372f*i,1.04f);
     }
   }
   void Brandung(){
      float seite=a+PI/2;
      for(int i=0;i<3+ph;i++){
        var q=zo+Richtung(a)*((i-1)*2.37f);float luft=1.69f*Sin(.7f*m.combo+i*.91f);
        Bahn(q-Richtung(seite)*7.76f,seite,6.61f+luft,.865f,1.24f+i*.497f,.91f);
        Bahn(q+Richtung(seite)*(luft+1.15f),seite,6.61f-luft,.865f,1.24f+i*.497f,.91f);
      }
      m.warten=3.41f+ph*.33f;m.gesang=2.41f;
   }
   void Sturm(float bis,float kraft=1){
      float len=0;
      for(float x=.25f;x<=bis;x+=.25f){
         if(!g.Frei(m.ort+Richtung(a)*x,m.r,Offen))break;len=x;
      }
      if(len<1.6f)Z("disc",.77f,r:2.88f,kraft:.81f);
      else Z("line",.878f,"rush",lang:len,breit:m.r+.31f,kraft:kraft);
   }
   void Ruf(int zahl){
     int total=0;foreach(var o in k.gegner)if(o.ruf&&o.hp>0)total++;
     for(int i=0;i<zahl&&total<4;i++){
       var q=m.ort+Richtung(a+PI/2+i*2*PI/zahl)*2.04f;
       if(!g.Frei(q,.49f,Offen))continue;
       var helfer=Stelle(b*3,q,m.zone,false,true);helfer.alarm=6;helfer.starr=.85f;total++;
       Anstoss("summon",q,m.farbe,r:1.16f);
     }
   }
   if(b<0){
     if(m.elite&&n%4==0){
       if(g.Meer){
          if(m.k==2)Spiegel(3,0);
          if(m.k==5)Z("disc",1.72f,"surge",6.11f,2.74f);
          if(m.k==8)Rad(a,6,1.17f,7.4f,PI/3);
       }else{
          if(m.k==2)Regen(0,0xff4a16,.88f);
          if(m.k==5)Faecher(5,.31f);
          if(m.k==8)Stern(4,0);
       }
       m.warten=g.Meer?2.41f:2.23f;m.gesang=g.Meer?1.32f:1.14f;
     }else if(u==0){
       if(g.Meer&&m.k==6&&n%3==1)Sturm(3.89f,.71f);else Schlag(true);
       m.warten=g.Meer?1.16f+s.Los()*.55f:1.31f+s.Los()*.43f;m.gesang=g.Meer?.73f:.64f;
     }else if(u==1){
       if(g.Meer){
         if(m.k==1&&n%3!=2)Faecher(2,.25f,6.07f);
         else if(m.k==4)Z("disc",1.32f,"pool",1.42f,ort:zo);
         else Bahn(m.ort,a,9.21f,.41f,1.26f);
       }else{
         if(m.k==1&&n%3==2)Z("disc",1.13f,"pool",1.47f,ort:zo);
         else if(m.k==7&&n%2==1)Bahn(m.ort,a,9.11f,.462f,.89f);
         else Faecher(m.k==4?3:1,.3f,5.38f);
       }
       m.warten=g.Meer?2.43f+s.Los()*.66f:2.52f+s.Los()*.412f;m.gesang=g.Meer?1.2f:1.05f;
     }else{
       if(g.Meer&&m.k==5)Z("disc",.97f,"surge",3.47f);
       else if(d>2.31f||n%3==2)Sturm(Min(6,d+1.24f));else Schlag();
       m.warten=g.Meer?2.07f+s.Los()*.41f:1.96f+s.Los()*.38f;m.gesang=g.Meer?1.09f:1.17f;
     }
     m.ansage=m.gesang;return;
   }
   m.warten=g.Meer?2.8f-.172f*ph:2.65f-.211f*ph;m.gesang=g.Meer?1.63f:1.41f;
   if(!g.Meer&&b==0){
     if(j==0||j==3){m.titel="Glockenstoß";Sturm(Min(9,d+1.8f),1.25f);}
     if(j==1){m.titel="Der dritte Schlag";Puls(3+ph);m.warten=3.12f;}
     if(j==2){m.titel="Schlackeregen";Regen(ph,0xff4a16);}
     if(j==4){m.titel="Offener Schlund";Faecher(5+ph*2,.224f);if(ph>0)Ruf(2);}
   }else if(!g.Meer&&b==1){
     if(j==0||j==3){m.titel="Splitterfächer";Faecher(7+2*ph,.259f,6.43f+ph);}
     if(j==1){m.titel="Auge der Ebbe";Z("disc",1.95f,"surge",10.55f,3.58f-.18f*ph,1.41f);m.gesang=2.13f;m.warten=2.91f;}
     if(j==2){m.titel="Brechende Welle";Puls(2+ph);}
     if(j==4){m.titel="Salzspiegel";Stern(5,ph);if(ph>0)Ruf(2);m.gesang=1.76f;}
   }else if(!g.Meer){
     if(j==0||j==4){m.titel="Sternlose Nacht";Stern(5+ph,1);m.gesang=2.33f;m.warten=2.84f;}
     if(j==1){m.titel="Schwarzer Regen";Regen(ph+1,0xc16cff);}
     if(j==2){m.titel="Namenlose";Ruf(2+ph);Faecher(5,.247f,8.42f);}
     if(j==3){m.titel="Letzte Ölung";Puls(3+ph);m.warten=3.24f;}
   }else if(b==0){
     if(j==0||j==3){
       m.titel="Scherenschlag";float seite=j==3?-1:1;
       for(int i=0;i<(ph==2?3:2);i++)Z("arc",.82f+.53f*i,r:5.48f+.38f*ph,winkel:a+seite*(i%2==1?-.68f:.68f),bogen:.89f,kraft:.847f);
       m.gesang=1.59f;
     }
     if(j==1){m.titel="Münzregen";Regen(ph,0xff9a27);Faecher(3,.43f,6.68f);}
     if(j==2){m.titel="Seitenschritt";Sturm(Min(d+1.2f,8.5f),1.2f);if(ph>0)Ruf(2);}
     if(j==4){m.titel="Wechselgeld";Rad(a,7+2*ph,1.17f,9.91f,2*PI/(7+2*ph),.62f);m.warten=3.46f;}
   }else if(b==1){
     if(j==0||j==4){m.titel="Brandung";Brandung();}
     if(j==1){m.titel="Echolot";for(int i=0;i<3;i++)Z("disc",1.19f+i*.68f,"surge",8.77f-2.67f*i,6.42f-2.67f*i,.9f);m.gesang=2.42f;}
     if(j==2){m.titel="Klagegesang";Faecher(5+ph*2,.213f,7.3f);if(ph>0)Ruf(2);}
     if(j==3){m.titel="Sog";Z("disc",2.08f,"surge",11.42f,3.39f,1.21f);m.gesang=2.2f;}
   }else{
     if(j==0||j==3){m.titel="Lichtbrechung";Spiegel(4+ph,ph);m.gesang=2.52f;m.warten=3.19f+.21f*ph;}
     if(j==1){m.titel="Gläserner Atem";Rad(a-.8f,7+ph*2,.9f,11.38f,1.6f/(6+ph*2),.462f);m.warten=2.82f;}
     if(j==2){m.titel="Häutung";Ruf(2+ph);Regen(ph,m.farbe,.79f);}
     if(j==4){m.titel="Sonnenrad";Rad(a,9+ph,1.03f,11.17f,2*PI/(9+ph),.5f);Puls(2);m.gesang=2.28f;m.warten=3.1f;}
   }
   m.ansage=m.gesang;Anstoss("bossCast",m.ort,m.farbe,m.id,m.titel);
 }
 void Verfolge(float dt){
   if(g.Meer)Hochwasser(dt);
   k.gefahr=0;KampfZaehlen();
   float kraftNass=KraftNass,kraftTemp=KraftTemperaturAm(p.ort);
   for(int i=0;i<k.gegner.Count;i++){
     var m=k.gegner[i];if(m.hp<=0){m.tot+=dt;continue;}
     if(GeleitGegner(m,dt)||BoteGegner(m,dt))continue;
     ZielWaehlen(m,dt);var zo=Zort(m);
     bool boss=m.Boss>=0,vorher=m.alarm>0,panzer=g.Meer&&m.k==9;
     float d=Vector2.Distance(m.ort,zo),heim=Vector2.Distance(m.heim,zo);
     if(m.ausdauer==null)m.ausdauer=new Erschoepfung.Zustand();
     m.ausdauerTakt+=dt;
     if(m.ausdauerTakt>=.5f){
       float stufe=m.ritt>0?1.35f:m.bewegt?1f:0;
       float steig=d<40&&m.bewegt?KraftHang(m.ort,Richtung(m.winkel)):0;
       Erschoepfung.Schritt(m.ausdauer,m.ausdauerTakt,stufe,0,steig,kraftNass,kraftTemp,false,m.alarm>0);
       m.ausdauerTakt=0;
     }
     float kraftFaktor=Erschoepfung.Tempo(m.ausdauer,m.alarm>0);
     m.verlangsamt=Max(0,m.verlangsamt-dt);m.starr=Max(0,m.starr-dt);m.stoss=Max(0,m.stoss-dt);
     m.treffer=Max(0,m.treffer-dt);m.alarm=Max(0,m.alarm-dt);m.gesang=Max(0,m.gesang-dt);
     m.warten=Max(0,m.warten-dt);m.schlag=Max(0,m.schlag-dt);m.schwung=Max(0,m.schwung-dt);
     bool arena=boss&&Vector2.Distance(g.zones[m.zone].P,zo)<g.zones[m.zone].r+2.42f;
     Wahrnehmen(m,d,heim<(boss?13.66f:10.83f),out bool nah,out bool sieht,out bool hoert);
     if(nah&&sieht&&!vorher&&Geselle(m)&&!m.ruf)m.rufzeit=.8f;
     RufTick(m,dt);AbwehrTick(m,d,sieht,dt);
     if(m.reiz||nah&&(sieht||hoert)||arena&&vorher)m.alarm=5.8f;
     if(m.alarm>0&&(m.reiz||sieht||hoert)){m.reizort=zo;m.kennt=true;}
     m.reiz=false;
     if(m.gruppe>0&&m.alarm>0&&Vector2.Distance(m.ort,m.heim)>GruppenEnde){GruppenHeim(m);continue;}
     if((m.gruppe>0?m.alarm>0&&GruppenVorbei(m):heim>(boss?17.59f:13.33f))&&!arena||!Offen&&g.Zu(m.zone))m.alarm=0;
     if(m.alarm<=0)m.kennt=false;
      if(m.alarm>0&&!vorher&&boss){Anstoss("boss",m.ort,m.farbe,m.Boss,m.name);Anstoss("summon",m.ort,m.farbe,r:3.7f);if(g.Bruch)Sage(Jagdvorzeichen(m));}
      if(g.Bruch&&m.alarm>0&&!vorher&&!boss&&m.elite)Sage(Jagdvorzeichen(m));
     bool zurueck=m.alarm<=0&&Vector2.Distance(m.ort,m.heim)>.14f;
     m.bewegt=false;
     if(m.alarm<=0){
       m.kampfzeit=0;m.urteil=m.brechbar=false;
       if(vorher){k.zeichen.RemoveAll(z=>z.wer==m.id);m.ritt=m.gesang=0;}
       // Wer verletzt geflohen ist, heilt langsam und bleibt erkennbar angeschlagen.
       m.hp=Min(m.max,m.hp+m.max*dt*(m.geflohen||m.ergeben||m.verschont?.02f:.164f));
       if(m.hp>=m.max)m.geflohen=m.angeschlagen=false;
       m.wut=m.schutz=m.scheu=0;
       if(m.stoss<=0&&m.starr<=0&&d<AlltagWeite){
         bool ausser=Vector2.Distance(m.ort,m.heim)>Revier(m)+1.2f;
         if(Rueckzug(m,d,dt)){}
         else if(m.verdacht<=0&&Durchzug(m,dt)){}
         else if(m.verdacht>0)Nachsehen(m,dt);
         else if(!ausser)Alltag(m,dt);
         else goto heimweg;
         m.schritt=Lerp(m.schritt,m.bewegt?1:0,Min(1,dt*12.01f));m.spur+=dt*m.schritt;continue;
       }
       if(!zurueck){m.schritt=Max(0,m.schritt-dt*7);continue;}
       heimweg:;
     }else{
       k.gefahr=Max(k.gefahr,boss?2:1);if(m.gruppe>0)GruppenSchritt(m,d,dt);
       if(boss){
         int phase=m.hp/m.max<.31f?2:m.hp/m.max<.649f?1:0;
         if(phase>m.phase){
           m.phase=phase;m.schwung=.743f;m.warten=Min(m.warten,.68f);m.combo=m.phase==2?3:2;
           Anstoss("phase",m.ort,m.farbe,m.phase);PhaseBeginnt(m);
         }
       }
     }
     if(m.stoss>0)m.ort=g.Gehe(m.ort,Richtung(m.rueck)*(dt*m.stoss*16),m.r,Offen);
     if(m.ritt>0){
        float l=Min(m.ritt,dt*17.32f);m.ort=g.Gehe(m.ort,Richtung(m.winkel)*l,m.r,Offen);m.ritt-=l;
        int opfer=m.gestuermt?-1:Gerammt(m,panzer?2.89f:m.r+.594f);
        if(opfer>=0){
           LeidenAn(opfer,m.impuls,m,"rush");m.gestuermt=true;
           if(panzer&&p.schub<=0)m.ritt=0;
        }
        if(m.ritt<.01f){m.ritt=0;Anstoss("smash",m.ort,m.farbe,r:m.r+1);if(boss)BossUmwelt(m,.7f);}
     }else if(m.gruppe==0&&m.alarm>0&&(Absetzen(m,d,dt)||Rueckzug(m,d,dt)||m.gesang<=0&&Ausweichen(m,dt))){
     }else if(m.starr<=0&&m.gesang<=0){
        bool sucht=m.alarm>0&&m.kennt&&!sieht&&!arena,halten=false;
        Vector2 ziel=zurueck?m.heim:sucht?m.reizort:Rollenziel(m,d,out halten);
        float dir=Winkel(ziel-m.ort);
        bool fern=m.k%3==1;
        float start=boss?10.98f:fern?7.91f:m.k%3==2?5.39f:1.27f;
        float stop=panzer?4.417f:boss?2.13f:fern?5.12f:m.r+.636f;
        float rest=ziel==zo?d:Vector2.Distance(m.ort,ziel)+stop;
        if(m.alarm>0&&d<start&&m.warten<=0&&DarfAngreifen(m)&&sieht){Muster(m,d);if(!fern&&!boss)nahAngreifer++;if(m.wut>0)m.warten*=.75f;}
        else{
          m.winkel+=Abstand(m.winkel,dir)*Min(1,dt*8.15f);
          float geschwindigkeit=sucht?(Vector2.Distance(m.ort,m.reizort)>.5f?1:0):zurueck||rest>stop+(halten?.3f:0)?1:fern&&d<2.8f&&!boss?-.59f:0;
          if(sucht&&geschwindigkeit==0)m.winkel+=dt*2.2f*Sin(k.Bild*2.3f+m.id);
          if(geschwindigkeit!=0){
            float l=dt*m.tempo*geschwindigkeit*(m.gruppe>0?GruppenTempo(m,d):kraftFaktor)*(m.verlangsamt>0?.442f:1)*(zurueck?1.48f:m.wut>0?1.18f:m.schutz>0?1.12f:1);
            var ort=m.ort;
            m.ort=g.Gehe(ort,Richtung(dir)*l,m.r,Offen);
            if(Vector2.Distance(ort,m.ort)<Abs(l)*.42f)m.ort=g.Gehe(m.ort,Richtung(dir+(m.id%2==1?1:-1)*PI*.48f)*l,m.r,Offen);
            m.bewegt=Vector2.Distance(ort,m.ort)>.0005f;
          }
        }
     }else{SchussPruefen(m);Satz(m,d,dt);}
     m.schritt=Lerp(m.schritt,m.bewegt?1:0,dt*12.01f);m.spur+=dt*m.schritt;
     for(int j=i+1;j<k.gegner.Count;j++){
        var q=k.gegner[j];if(q.hp<=0||Abs(m.ort.x-q.ort.x)>2.57f)continue;
        float l=Vector2.Distance(m.ort,q.ort),r=m.r+q.r;
        if(l>=r)continue;
        Vector2 v=(l<.0001f?Vector2.right:(m.ort-q.ort)/l)*(Min(r-l,.078f)*.6f);
        m.ort=g.Gehe(m.ort,v,m.r,Offen);q.ort=g.Gehe(q.ort,-v,q.r,Offen);
     }
     d=Vector2.Distance(m.ort,p.ort);
     float weit=(panzer?2.477f:m.r)+.341f;
     if(d<weit&&p.schub<=0&&m.ritt<=0&&p.hp>0){
        Vector2 v=(d<.0001f?Vector2.right:(p.ort-m.ort)/d)*((weit-d)*.674f);
        p.ort=g.Gehe(p.ort,v,.341f,Offen,true);m.ort=g.Gehe(m.ort,-v*.519f,m.r,Offen);
     }
   }
   schall.Clear();
 }
 void Gefahren(float dt){
    for(int i=k.zeichen.Count-1;i>=0;i--){
      var a=k.zeichen[i];a.zeit+=dt;if(a.zeit<a.dauer)continue;
      k.zeichen.RemoveAt(i);var m=k.Wacht(a.wer);
      if(!a.flut&&(m==null||m.hp<=0))continue;
      if(m!=null)m.schlag=.327f;
      if(a.art=="bolt"){
        var strahl=Strahl(a.ort+Richtung(a.winkel)*.38f,a.winkel,a.schaden,a.c,a.tempo,true,Min(1.71f,m.hoch*.642f));
        strahl.wer=m.id;
      }else if(a.art=="rush"){
         m.ritt=a.lang;m.winkel=a.winkel;m.gestuermt=false;m.impuls=a.schaden;Anstoss("rush",m.ort,m.farbe,r:m.r);
      }else{
          GeleitTreffer(a);BoteTreffer(a);GruppenTreffer(a,m);
          // Eine Wand zwischen Gegner und Figur fängt Schlag und Strahl ab; der Schlagende prallt zurück.
          bool wand=!a.flut&&a.art!="pool"&&m!=null&&(a.form=="arc"||(a.ort-m.ort).sqrMagnitude<.04f)&&Verdeckt(a.ort,p.ort);
          if(a.Trifft(p.ort,.114f)&&wand){
             Anstoss("abprall",Vector2.Lerp(m.ort,p.ort,.5f),a.c,m.id,hoehe:1);
             if(a.form=="arc"&&m.Boss<0)m.starr=Max(m.starr,.5f);
          }else if(a.Trifft(p.ort,.114f)){
             if(a.flut)Anstoss("gischt",p.ort,a.c,ziel:-Richtung(a.winkel),hoehe:.823f);
             Leiden(a.schaden,m,a.art);
          }else if(a.art!="pool"&&Jagdkonter(m,a.ort,a.r)){
             m.starr=Max(m.starr,.42f);
          }
         if(a.art=="pool"){a.zeit=0;a.takt=.72f;a.dauer=3.72f;k.reste.Add(a);}
         Anstoss(a.art=="ray"?"beam":a.art=="surge"?"wave":a.form=="arc"?"swing":"smash",
           a.ort,a.c,r:a.r,ziel:new Vector2(a.winkel,a.lang),hoehe:a.innen);
      }
    }
    for(int i=k.reste.Count-1;i>=0;i--){
      var a=k.reste[i];a.zeit+=dt;a.takt-=dt;
      bool trifft=a.takt<=0;if(trifft&&GruppenPfuetze(a))a.takt=.75f;
      if(trifft&&a.Trifft(p.ort,.02f)){a.takt=.75f;Leiden(a.schaden*.39f,k.Wacht(a.wer),"pool",a.ort);}
      if(a.zeit>=a.dauer)k.reste.RemoveAt(i);
    }
 }
 public void Tick(float dt,Vector2 lauf=default,bool langsam=false,bool haupt=false,bool zweit=false,Vector2? ziel=null,int nummer=0){
   if(dt<=0)return;if(p.hp<=0&&GruppeDa&&!p.aufgegeben){LiegeTick(dt);return;}if(p.hp<=0){BerufsaktionAbbrechen("handlungsunfähig");AuftragGefallen();return;}
   k.Vor(dt);s.Vor(dt);SplitterlichtTick(dt);FolgenSchritt(dt);StammSpielerTick(dt);ReitKlima(dt);
   HandelTick(dt);WirtschaftTick(dt);AgrarSynchronisiere();SiedlungsBauTick(dt);SiedlungsEinzugTick(dt);SchmiedPersonTick(dt);SchenkeTick();WirtPersonTick(dt);PersonenGangTick(dt);FischTick(dt);
   p.hueter=Max(0,p.hueter-dt);p.schmerz=Max(0,p.schmerz-dt*3.45f);
   p.huelle=Max(0,p.huelle-dt);p.schub=Max(0,p.schub-dt);p.trankzeit=Max(0,p.trankzeit-dt);
   if(s.staerkung>0){s.staerkung=Max(0,s.staerkung-dt);if(s.staerkung<=0)Werte();}
   p.blick=Max(0,p.blick-dt);if(p.huelle<=0)p.schild=0;
   for(int i=0;i<p.cd.Length;i++)p.cd[i]=Max(0,p.cd[i]-dt);
   if(k.finale>0&&(k.finale-=dt)<=0){k.finale=0;Anstoss("won",p.ort);}
   Heile(dt*fx.heilung);Fokus(dt*fx.fluss);
   if(lauf.sqrMagnitude>.00001f||haupt||zweit)Stopp();
   if(schritt>=0){
      var wohin=schritt>=ErstesTeil?Teil(schritt)?.ort:g.shrines[schritt].P;
      if(!wohin.HasValue)Stopp();
      else if(Vector2.Distance(p.ort,wohin.Value)<2.13f){int i=schritt;Stopp();Interaktion(i);}
   }
   while(route.Count>0&&Vector2.Distance(p.ort,route[0])<.115f)route.RemoveAt(0);
   UmwegTakt(dt);if(route.Count>0)lauf=route[0]-p.ort;
   if(s.stil==2&&(haupt||zweit)&&nummer>0&&lauf.sqrMagnitude<.000001f&&p.schub<=0){
     var m=k.Wacht(nummer);
     if(m!=null&&m.hp>0){
       float d=Vector2.Distance(p.ort,m.ort);
       if(d>m.r+1.79f&&d<13)lauf=m.ort-p.ort;
     }
   }
   p.langsam=langsam;float speed=langsam?1.746f:fx.tempo;
   if(p.schub>0){lauf=Richtung(p.ausweg);speed=17.36f;}
   p.unterwegs=false;
   if(lauf.sqrMagnitude>.000001f){
     p.richtung=Winkel(lauf);
     var vor=p.ort;float dist=route.Count>0?Min(dt*speed,lauf.magnitude):dt*speed;
     p.ort=PlatzSchritt(p.ort,lauf.normalized*dist);
     if(probe&&g.Bezirk(p.ort)!=2){p.ort=vor;Stopp();}
     p.unterwegs=Vector2.Distance(vor,p.ort)>.00009f;
     SperrTakt(vor,lauf.normalized*dist,dt);
     if(p.unterwegs&&p.blick<=0)p.winkel=Sprung.Blick(p.winkel,p.richtung);
     k.heimkehr=0;if(route.Count>0&&!UmwegHaelt(p.unterwegs,dt))Stopp();
   }
   if(k.heimkehr>0&&(k.heimkehr-=dt)<=0){k.heimkehr=0;Zurueck(Heimziel());}
   BefreienTick(dt);
   p.tempo=Lerp(p.tempo,p.unterwegs?1:0,1-Exp(-dt*17));
   p.schritt+=dt*p.tempo*(p.langsam?1:fx.tempo/6.12f);
   if(zweit)Wirke(1,ziel,auto:true,nummer:nummer);
   if(haupt)Wirke(0,ziel,auto:true,nummer:nummer);
   Magie(dt);LehreTick(dt);WiederkehrTick(dt);JagdlebenTick(dt);TierweltTick(dt);HausbauTick(dt);Verfolge(dt);Gefahren(dt);RollenTick(dt);GefaehrtenTick(dt);MuehleTick(dt);MuehlenfolgenTick(dt);Begegnung(dt);BerufsaktionTick(dt);WirtschaftFachTick(dt);DorfTick(dt);StoerungTick(dt);WegleuteTick(dt);PostTick(dt);MitreiseTick(dt);AuftragsbuchTick(dt);RufTick(dt);KraeuterTick(dt);BergTick(dt);KetteTick(dt);
   int hier=g.Bezirk(p.ort);
   if(k.anker!=hier){
     k.anker=hier;
     if(!k.gesehen[hier]){k.gesehen[hier]=true;Anstoss("place",p.ort,id:hier,text:g.zones[hier].name);Entdeckt(hier);geaendert=true;}
   }
 }
}
}