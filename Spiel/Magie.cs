using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Fahrt {
 public static readonly string[] Stile={"Sternstab","Mondbogen","Schwert & Schild","Freie Hand"},
   Haupt={"Sternenfunke","Mondpfeil","Flutschnitt","Lichtfunke"},
   Zusatz={"Kettenblitz","Sternenpfad","Schildwoge","Kettenblitz"},
   Stellungen={"stab","bogen","klinge","hand"};
 public static readonly int[] Tons={0xffa252,0x7ad5ff,0xffcd86,0xa69bff};
 static readonly float[] dauer={.396f,.607f,.508f,.335f},
  freiA={.175f,.369f,.218f,.142f},endeA={.467f,.721f,.59f,.427f},
  freiB={.279f,.414f,.183f,.247f},endeB={.636f,.785f,.604f,.591f},
  freiC={.222f,.352f,.164f,.401f},endeC={.633f,.892f,.544f,1.027f};
 public const float Takt=1/60f;
 public Func<Wanderin,Vector3> Quelle;
 public int Farbe(int i)=>i<=5&&AktiveKampfklasse>=3||i>=2&&i<=5&&AktiveKampfklasse>=0?Klasse.Farbe:i>=2||s.stil==0||s.stil==3&&i==1?w.spells[i].c:Tons[s.stil];
 public string Titel(int i)=>i==0?Klasse?.Haupt??Haupt[s.stil]:i==1?Klasse?.Zusatz??Zusatz[s.stil]:i<=Talentpfade.LetzterZauber?Talentpfade.Titel(s.TalentBaum,s.level,Talente,i,KlassenBasisTitel(i)):w.spells[i].title;
 // Talente: Kraft- und Radiusfaktor und Nachtreffer eines Spezialzaubers (2..5); ohne gelernten Rang 1, 1 und 0.
 float TK(int z)=>Talentpfade.Kraft(s.TalentBaum,s.level,Talente,z,1);
 float TR(int z)=>Talentpfade.Radius(s.TalentBaum,s.level,Talente,z,1);
 int TN(int z)=>Talentpfade.Nachtreffer(s.TalentBaum,s.level,Talente,z);
 public int Ziele(Vector2 q,float r){
   int n=0;
   foreach(var m in k.gegner)if(m.hp>0&&Vector2.Distance(m.ort,q)<r+.45f*m.r&&Sicht(q,m.ort))n++;
   return n;
 }
 public float Pause(int i)=>i==0?Grundtakt:fx.pause[i];
 public bool Sicht(Vector2 a,Vector2 b){
    int n=CeilToInt(Vector2.Distance(a,b)/.472f);
    for(int i=1;i<=n;i++){
       var q=Vector2.Lerp(a,b,i/(float)n);
       if(g.Breite(q)<-.15f||!Offen&&g.Tor(q,.012f))return false;
    }
    return !Verdeckt(a,b);
 }
 public Wache Naechster(Vector2 ziel,float grenze=15,float weite=13.3f,Vector2? von=null,List<Wache> ohne=null){
   Wache best=null;Vector2 anfang=von??p.ort;
   foreach(var m in k.gegner){
     if(m.hp<=0||m.ergeben||m.verschont||ohne!=null&&ohne.Contains(m))continue;
     float d=Vector2.Distance(ziel,m.ort)-m.r;
     if(d<grenze&&Vector2.Distance(anfang,m.ort)<=weite+m.r&&Sicht(anfang,m.ort)){
       best=m;grenze=d;
     }
   }
   return best;
 }
 public void Stil(int i){
   if(i<0||i>3||p.hp<=0)return;
   if(!string.IsNullOrEmpty(s.ausruestungsRolle)&&Ausruestungsprofile.Stil(s.ausruestungsRolle)!=i){Sage("Zuerst das Ausrüstungsprofil wechseln.");return;}
   if(p.kunst>=0&&!p.gesendet){p.wechsel=i;return;}
   s.stil=i;p.wechsel=-1;p.kunst=-1;p.danach=-1;p.bereit=p.blick=p.aktion=0;
   p.cd[0]=Min(p.cd[0],Grundtakt);geaendert=true;Anstoss("stil",p.ort,Tons[i],i,Waffenname);
 }
 public void Leiden(float kraft,Wache m,string grund=null,Vector2? kontakt=null,float z=0){
   if(p.hp<=0||p.hueter>0||p.schub>.004f||k.finale>0)return;
   float schaden=Fund.Rund(kraft*(1-fx.schutz)*(.898+.193*s.Wurf())*LeidensFaktor(0,m)*Werk.Leid(this,m));if(GruppeDa)schaden=Round(Teilen(0,schaden));
   if(p.schild>0){
     float block=Min(schaden,p.schild);
     p.schild-=block;schaden-=block;if(block>0)LehreBlock(block);
     Anstoss("guard",p.ort,0x84f2eb,r:.74f);
     if(fx.relikt==3&&block>0)Spaet("repulse",p.ort,.079f,5.7f,1.75f+block*.017f);
     if(block>0&&p.talentSchildAnzahl>0)SchildWelle();
   }
   p.hp=Max(0,p.hp-schaden);Bericht.erlitten[0]+=schaden;
   Anstoss("zahl",p.ort,schaden>0?0xff563e:0x84e3fd,text:schaden>0?"−"+RoundToInt(schaden):"Block",hoehe:2.43f);
   var ort=kontakt??m?.ort??p.ort;
   float schicht=z>0?z:grund=="pool"?.24f:grund=="rush"?.82f:
        Clamp((m?.hoch??1.7f)*(grund=="swing"?.86f:grund=="ray"?.76f:.72f),.5f,2.29f);
   Anstoss("hurt",p.ort,m?.farbe??0xf07152,RoundToInt(schaden),grund,ziel:ort,hoehe:p.hp/fx.hp,trefflage:schicht);
   SpielerUnterbrechen(schaden,grund);HaltbarkeitTreffer(schaden,schicht);
   p.schmerz=schaden>0?1:.21f;p.hueter=.081f;k.heimkehr=0;geaendert=true;
   if(p.hp<=0)Umfallen(m?.name??"Die Flut");else LeidGeben(0,m,grund);
 }
 public void Besiegt(Wache m){
    if(IstGeleitAngreifer(m)){
      k.zeichen.RemoveAll(z=>z.wer==m.id);Anstoss("kill",m.ort,m.farbe,m.id,r:m.r,hoehe:m.hoch*.611f);geaendert=true;return;
    }
    s.siege++;geaendert=true;
    k.zeichen.RemoveAll(z=>z.wer==m.id);VerbandReagiert(m,true);
    Anstoss("kill",m.ort,m.farbe,m.id,r:m.r,hoehe:m.hoch*.611f);
    if(fx.gabe[3])Heile(8);
    Herkunftsweg.BeiSieg(this,m);LehreSieg(m);
    if(m.ruf)return;
    bool boss=m.Boss>=0;int b=m.Boss;
    s.splitter+=m.elite?5:boss?12:(int)(s.Wurf()*2);if(boss)BossWerkstoff();
    int xp=KampfEP(m);
    Punkte(xp);Anstoss("gain",m.ort,id:xp);
    if(boss){
      k.tot[b]=true;
      if(g.Muehle){MuehleBesiegt(m);return;}
      if(!g.Bruch&&k.Schluessel==1&&b!=2)foreach(var a in k.gegner)if(a.hp>0&&a.zone!=5&&a.zone!=6&&!a.ruf){
         double f=g.Meer?a.Boss>=0?1.44:1.24:a.Boss>=0?1.67:1.48;
         a.hp=Fund.Rund(a.hp*f);a.max=Fund.Rund(a.max*f);a.kraft*=1.24f;
      }
      Fall(m.ort,sig:b+(g.Meer?3:0),radius:1.46f);
      if(g.Bruch){
         var jagd=Fall(m.ort,slot:b,rank:4,set:b==2?3:b==1?2:0,radius:1.77f);
         if(jagd!=null){jagd.teil.schmuck=3*b+1+b;jagd.teil.name=m.name+" · "+new[]{"Gewand","Armreif","Stiefel"}[b];}
      }else Fall(m.ort,rank:4,set:b==2?3:b==1?2:0,radius:1.77f);
      Fall(m.ort,rank:3,radius:1.88f);
      Anstoss("seal",m.ort,m.farbe,b,m.name);
      p.hueter=3;Heile(fx.hp*.4f);p.traenke=3;k.reste.Clear();
      foreach(var z in k.strahlen)if(z.feind)z.ende=0;
      foreach(var q in k.gegner)if(q.ruf&&q.hp>0&&q.zone==m.zone){
        q.hp=0;Anstoss("kill",q.ort,q.farbe,q.id,r:q.r);
      }
      if(b==2){AuftragEP(true);k.gewonnen=true;k.finale=3.21f;k.best=k.best<=0?k.zeit:Min(k.best,k.zeit);GemeinschaftAbgleichen();}
    }else if(m.elite){
      // D33: Elite bleibt garantierte Beute; die Tabelle erzwingt Slot m.k/3+1 und Rang 3.
      Beutewahl w=Beutearten.Waehle(m.k,1,g.id,
        (float)s.Wurf(),(float)s.Wurf(),(float)s.Wurf(),(float)s.Wurf(),(float)s.Wurf(),s.level);
      Fall(m.ort,w.slot,w.rank,w.set);
    }else if(s.Wurf()<.15||s.siege==1){
      // D33: Nur die zufaellige regulaere Beute folgt der Art-/Gebietstabelle. Die fuenf
      // Wuerse sind die vorhandenen s.Wurf-Aufrufe dieses Beutepfads, kein Extra-Wurf.
      Beutewahl w=Beutearten.Waehle(m.k,0,g.id,
        (float)s.Wurf(),(float)s.Wurf(),(float)s.Wurf(),(float)s.Wurf(),(float)s.Wurf(),s.level);
      int rang=w.rank;
      // Sondermodus: bisherige Rangverbesserung aus Fall bleibt erhalten (gleiche zwei Wuerse).
      if(s.modus==2&&s.Wurf()<.3)rang=s.Wurf()<.29?4:3;
      Fall(m.ort,w.slot,rang,w.set);
    }
    if(!boss&&p.traenke<3&&s.Wurf()<.209){p.traenke++;Anstoss("bottle",p.ort);}
 }
 public int Treffer(Wache m,float faktor,int farbe,float stoss=0,Vector2? von=null){
   if(m==null||m.hp<=0)return 0;
   faktor=LehrFaktor(m,faktor)*MachtFaktor(0,m);
   bool kritisch=s.Wurf()<fx.treffer+(p.schild>0&&fx.gabe[9]?.25:0);
   int n=Max(1,Fund.Rund(fx.kraft*WaffenFaktor*faktor*(.914+.171*s.Wurf())*(kritisch?fx.kritisch:1)*AbwehrFaktor(m,von??p.ort)*AbsetzFaktor(m)));
   Bericht.getan[0]+=Min(n,m.hp);HassDazu(m,0,n);m.fessel=0;
   m.hp=Max(0,m.hp-n);m.treffer=.186f;m.reiz=true;SpurLegen(m,Lehrweg);
   if(stoss>0&&m.Boss<0&&!m.elite){m.stoss=stoss;m.rueck=Winkel(m.ort-(von??p.ort));}
   Anstoss("zahl",m.ort,kritisch?0xffcd5a:0xfff4db,kritisch?1:0,n.ToString(),hoehe:m.hoch+.365f);
   Anstoss("hit",m.ort,farbe,m.id,hoehe:m.hoch*.547f);
   if(kritisch&&fx.gruppen[3]>=4)p.cd[5]=Max(0,p.cd[5]-.61f);
   if(m.hp<=0)Besiegt(m);else GegnerGetroffen(m,(float)faktor);LehreTreffer(m);Werk.Treffer(this,m,n,letzteKunst);HaltbarkeitWaffe("schlag");return 1;
 }
  void Welle(Vector2 q,float r,float kraft,int farbe,float druck){
    foreach(var m in k.gegner)if(m.hp>0&&Vector2.Distance(m.ort,q)<r+.54f*m.r&&Sicht(q,m.ort))
       Treffer(m,kraft,farbe,druck,q);
    bool glut=farbe==0xff671b||farbe==0xff7822||farbe==0xffbb39;
    Hausrad(q,r,kraft,glut);
    if(glut)Brandfunke?.Invoke(q,r,kraft);
   }
 partial void Frostkreis(Vector2 punkt,float kraft,float r,bool heilen){
    Anstoss("ice",punkt,0x71eeff,r:r);int n=0;
    foreach(var m in k.gegner){
      if(m.hp<=0||Vector2.Distance(m.ort,punkt)>r+.45f*m.r||!Sicht(punkt,m.ort))continue;
      n+=Treffer(m,kraft,0x71eeff,.172f,punkt);m.verlangsamt=Max(m.verlangsamt,2.71f*Lehrweg.Frostdauer);
      if(m.Boss<0&&!m.elite){m.starr=Max(m.starr,1.52f*Lehrweg.Frostdauer);m.ritt=0;if(m.hp>0&&m.gesang>0)Unterbrich(m);k.zeichen.RemoveAll(z=>z.wer==m.id);}
    }
    Hausrad(punkt,r,kraft,false);
    if(heilen&&(s.TalentKlasse==2||fx.gruppen[2]>=4))Heile(n*6+5);
 }
 readonly List<Wache> kette=new List<Wache>();
 void Kette(Wache ziel,bool gratis,Vector2 quelle,float h){
    int bonus=(s.TalentKlasse==1?2:0)+s.runen[1],n=gratis?Min(4,2+bonus):4+bonus;
    kette.Clear();var m=ziel;
    if(m.hp<=0)m=Naechster(m.ort,4.27f);
    if(m!=null&&fx.relikt==4)Spaet("refrain",m.ort,.6f);
    for(int i=0;i<n&&m!=null;i++){
      Anstoss("chain",quelle,0x5ca7ff,r:Min(2.31f,m.hoch*.62f),ziel:m.ort,hoehe:h);
      Treffer(m,(gratis?.84f:2.05f)*(fx.gruppen[1]>=4?1.26f:1)*Pow(.914f,i),0x5ca7ff,.089f);
      if(fx.gabe[1]&&i>0)Fokus(2);
      kette.Add(m);quelle=m.ort;h=Min(2.51f,m.hoch*.6f);
      m=Naechster(quelle,4.78f,5.1f,quelle,kette);
    }
 }
 void Aufprall(Wache m,float kraft,int c,bool dritte,bool teil,Vector2 quelle,float h){
    Treffer(m,kraft,c,.052f);if(teil)return;
    Fokus(6);
    if(fx.gruppen[0]>=4||dritte&&s.TalentKlasse==0){Anstoss("smash",m.ort,0xff7822,r:2.41f);Welle(m.ort,2.41f,1.138f,0xff7822,.162f);}
    if(dritte&&fx.gabe[8])Spaet("meteor",m.ort,.39f,2.27f,1.75f);
    if(dritte&&s.TalentKlasse==1)Kette(m,true,quelle,h);
    if(dritte&&s.TalentKlasse==2)Frostkreis(m.ort,.66f,2.19f,false);
 }
 void Spaet(string art,Vector2 q,float wann,float r=0,float kraft=0,bool ende=false){
   k.warten.Add(new Ruf{art=art,ort=q,nach=wann,r=r,kraft=kraft,ende=ende});
 }
 // Der Stoß trifft jeden Gegner längs des Ausweichwegs genau einmal.
 void Vorstoss(Ruf x){
   Anstoss("cleave",p.ort,0xe9bc77,r:x.r);
   for(int i=k.gegner.Count-1;i>=0;i--){
     var m=k.gegner[i];if(m.hp<=0||StammAbstand(m.ort,x.ort,p.ort)>x.r+.54f*m.r||!Sicht(p.ort,m.ort))continue;
     Treffer(m,x.kraft,0xe9bc77,.3f,x.ort);
   }
   Hausrad(p.ort,x.r,x.kraft,false);
 }
 void Nacht(float kraft,float nach){
   float rr=Talentpfade.Radius(s.TalentBaum,s.level,Talente,5,5.89f),kk=Talentpfade.Kraft(s.TalentBaum,s.level,Talente,5,1.75f*kraft);
   for(int i=0;i<5;i++)Spaet("eclipse",p.ort,nach+.058f+.377f*i,rr,kk*(1+.3f*s.runen[5]),i==4);
 }
 // Delayed effects carry their originating profile across a class change and save.
 string TalentRufArt(string art)=>AktiveKampfklasse>=0?art+"."+s.ausruestungsRolle:art;
 int TalentRufKlasse(Ruf r){
   int punkt=r.art.LastIndexOf('.'),klasse=punkt<0?-1:Ausruestungsprofile.Klasse(r.art.Substring(punkt+1));if(klasse>=0)return klasse;
   return s.TalentKlasse; // Old saves contained untagged delayed effects.
 }
 static bool TalentRufIst(Ruf r,string art)=>r.art==art||r.art!=null&&r.art.Length>art.Length+1&&r.art[art.Length]=='.'&&r.art.StartsWith(art,StringComparison.Ordinal)&&Ausruestungsprofile.Klasse(r.art.Substring(art.Length+1))>=0;
 // Talent-Nachtreffer von Zauber 4: die Schutzhülle entlädt sich beim ersten abgefangenen Treffer.
 void SchildWelle(){
   int n=Clamp(p.talentSchildAnzahl,0,3);float r=p.talentSchildRadius,kraft=p.talentSchildKraft;string art=p.talentSchildArt;
   p.talentSchildAnzahl=0;p.talentSchildRadius=p.talentSchildKraft=0;p.talentSchildArt=null;
   if(!TalentRufIst(new Ruf{art=art},"talentwelle")||float.IsNaN(r)||float.IsInfinity(r)||float.IsNaN(kraft)||float.IsInfinity(kraft)||r<=0||kraft<=0)return;
   for(int j=0;j<n;j++)Spaet(art,p.ort,.16f+.34f*j,r,kraft);
 }
 void TalentWelle(Ruf x){
   if(p.hp<=0)return;
   if(TalentRufKlasse(x)==2){
     // Ebbewall: die Welle zieht Gegner zur Mitte, statt sie wegzustoßen.
     Anstoss("ice",p.ort,0x71eeff,r:x.r);
     foreach(var m in k.gegner){
       if(m.hp<=0||Vector2.Distance(m.ort,p.ort)>x.r+.45f*m.r||!Sicht(p.ort,m.ort))continue;
       Treffer(m,x.kraft,0x71eeff,.172f,m.ort+(m.ort-p.ort));
       if(m.hp>0)m.verlangsamt=Max(m.verlangsamt,1.4f);
     }
   }else{
     int c=TalentRufKlasse(x)==0?0xff671b:0x5ca7ff;
     Anstoss("smash",p.ort,c,r:x.r);Welle(p.ort,x.r,x.kraft,c,.133f);
   }
 }
 void TalentFrost(Ruf x){
   if(TalentRufKlasse(x)==1){Anstoss("wave",x.ort,0x5ca7ff,r:x.r);Welle(x.ort,x.r,x.kraft,0x5ca7ff,.1f);}
   else if(TalentRufKlasse(x)==2){Anstoss("cleave",x.ort,0xe9bc77,r:x.r);Welle(x.ort,x.r,x.kraft,0xe9bc77,.16f);}
   else Frostkreis(x.ort,x.kraft,x.r,false);
 }
 void TalentBlitz(Ruf x){
   var m=Naechster(p.ort,12f,13.3f);
   if(m==null)return;
   if(TalentRufKlasse(x)==1){
     var f=Strahl(p.ort,Winkel(m.ort-p.ort),x.kraft,0x91d5ef,25.85f,false,1.4f);f.pfeil=true;
     f.flug=Max(.4f,Vector2.Distance(p.ort,m.ort));f.ziel=Clamp(m.hoch*.559f,.641f,2.15f);return;
   }
   Anstoss("chain",p.ort,0x5ca7ff,r:Min(2.31f,m.hoch*.62f),ziel:m.ort,hoehe:1.5f);
   Treffer(m,x.kraft,0x5ca7ff,.089f);Welle(m.ort,x.r,x.kraft*.5f,0x5ca7ff,.05f);
 }
 public bool Wirke(int i,Vector2? absicht=null,Vector2? lauf=null,bool auto=false,int nummer=0){
   if(k.sturzAktiv)return false;
   if(i<0||i>=7||p.hp<=0||p.cd[i]>.002f||p.schub>.086f)return false;
   if(i!=6&&p.kunst>=0&&(!p.gesendet||p.aktion<p.bereit)){
      if(!auto){p.danach=i;p.folgeziel=absicht??p.ziel;p.puffer=.45f;}
      return false;
   }
   if(fx.kosten[i]>p.fokus)return !auto&&Sage("Zu wenig Fokus");
   var m=nummer!=0?k.Wacht(nummer):null;
   var q=absicht??m?.ort??Naechster(p.ort,11.06f)?.ort??p.ort+Richtung(p.winkel)*4;
   if(m!=null&&(m.hp<=0||!Sicht(p.ort,m.ort)||Vector2.Distance(p.ort,m.ort)>(s.stil==1?14:11.86f)+m.r))m=null;
   if(m==null)m=Naechster(q,auto?14:3.71f,s.stil==1?14:11.86f);
   // Ein Kettenblitz darf auch ohne Gegner auf ein angreifbares Haus gelenkt werden; der Bogen braucht ohnehin kein Ziel.
   float haust=Hausanteil(p.ort,q);
   bool hausziel=i==1&&m==null&&g.Bruch&&haust<=1f&&Vector2.Distance(Vector2.Lerp(p.ort,q,haust),p.ort)<=11.86f;
   if(i==1&&m==null&&s.stil!=2&&!hausziel)return !auto&&Sage("Kein Ziel in Reichweite");
   if(i<2&&s.stil==2&&m!=null&&Vector2.Distance(p.ort,m.ort)>m.r+2.035f&&nummer!=0)return false;
   if(i==3){
      q=m!=null&&Vector2.Distance(q,m.ort)<2.33f?m.ort:p.ort+Vector2.ClampMagnitude(q-p.ort,10.4f);
      if(!Sicht(p.ort,q))return Sage("Ziel außer Sicht");
   }
   k.heimkehr=0;
   if(i==6){
      if(p.kunst>=0&&!p.gesendet){Fokus(fx.kosten[p.kunst]);p.cd[p.kunst]=0;}
      p.kunst=p.danach=-1;p.blick=p.bereit=0;
      p.ausweg=lauf.HasValue?Winkel(lauf.Value):absicht.HasValue?Winkel(absicht.Value-p.ort):p.winkel;
      p.winkel=p.ausweg;p.schub=.245f;p.hueter=.371f;Stopp();
      if(fx.gabe[7]){Fokus(14);Heile(12);}
      LehreAusweichen();if(Lehrweg.Vorstoss)Spaet("vorstoss",p.ort,.246f,1.5f,1.1f);
      if(fx.relikt==5)Spaet("prism",p.ort,.246f);
      if(fx.gabe[4])Spaet("meteor",p.ort,.48f,2.66f,2.33f);
      Anstoss("step",p.ort,0xefd89b,r:1.26f);p.cd[i]=Pause(i);return true;
   }
   int stil=s.stil;
   p.stufe=i==0?(p.folge+1)%3:p.folge;p.gesendet=false;
   p.seite=stil==3?(i==0?-p.seite:1):stil==1||stil==2&&i==1?1:-1;
   p.aktion=0;p.kunst=i;p.ziel=i==3?q:m?.ort??q;p.zielId=m?.id??0;
   p.frei=i==0?(stil==2&&p.stufe==0?.282f:freiA[stil]):i==1?freiB[stil]:freiC[i-2];
   p.ausklang=i==0?endeA[stil]:i==1?endeB[stil]:endeC[i-2];
   p.bereit=p.frei+(i==0?Min(.211f,Max(.02f,Grundtakt-p.frei)):i==1?.147f:.118f);
   // Fächerpfeile und Pfeilregen sind gezielte Schüsse, die Figur wendet sich wie beim Hauptangriff zum Ziel.
   if(i<2||i==3||AktiveKampfklasse==1&&(i==2||i==5)){p.winkel=Winkel(p.ziel-p.ort);p.blick=p.frei+.155f;}
   p.cd[i]=Pause(i);p.fokus-=fx.kosten[i];p.signal++;geaendert=true;
   Zauberspur.Ausloeser(p.signal,i,stil,k.zeit);
   return true;
 }
 Funke Strahl(Vector2 q,float a,float kraft,int c,float tempo,bool boese=false,float h=1.57f){
   var f=new Funke{ort=q,quelle=q,richtung=Richtung(a),kraft=kraft,c=c,tempo=tempo,feind=boese,
     ende=boese?2.45f:.828f,r=boese?.205f:.145f,hoehe=h,anfang=h+g.Hoehe(q),flug=8,ziel=1.06f};
   k.strahlen.Add(f);return f;
 }
 void Senden(){
   if(p.kunst<0||p.gesendet||p.hp<=0)return;
   p.gesendet=true;KraftNutzen(p.kunst);
   int i=p.kunst,c=Farbe(i),stil=s.stil;
   Vector3 hand=Quelle?.Invoke(p)??g.Szene(p.ort+Richtung(p.winkel)*.78f,1.58f);
   var ort=new Vector2(hand.x,-hand.z);
   float h=hand.y-g.Hoehe(ort);
   var m=k.Wacht(p.zielId);if(m!=null&&(m.hp<=0||!Sicht(p.ort,m.ort)))m=null;
   if(m==null&&i<2)m=Naechster(p.ziel,2.77f,13.2f);
   var ziel=m?.ort??p.ziel;
   if(i==0)p.folge=p.stufe;
   float a=Vector2.Distance(ort,ziel)>.26f&&Vector2.Distance(p.ort,ziel)>.59f?Winkel(ziel-ort):p.winkel;
   void Leuchten(float delta,float kraft,bool geteilt=false,bool durch=false,float radius=1){
      var f=Strahl(ort,a+delta,kraft,c,stil==1?25.85f:18.9f,false,h);
       f.dritte=p.stufe==0&&i==0?1:0;f.teil=geteilt;f.durch=durch;f.pfeil=stil==1;
       f.flug=Max(.4f,Vector2.Distance(ort,ziel));
       f.ziel=m==null?1.07f:Clamp(m.hoch*.559f,.641f,2.15f);
       if(m==null)f.getroffen.Add(Freischuss);
      if(durch){f.r=.194f;f.ende=.733f;}f.r*=radius;
   }
   Anstoss("cast",ort,c,i,r:p.winkel,hoehe:h);
   Zauberspur.Senden(p.signal,p.aktion,hand);
   Geraeusch(p.ort,i>=2?10:stil==1?6:8.5f);
   if(i<=5&&Werk.Senden(this,i,m,ziel,ort,h)){}
   else if(i<2&&stil==2){
     bool schutz=i==1,dritte=!schutz&&p.stufe==0;
     float b=schutz?1.39f:dritte?1.821f:1.196f,r=schutz?3.11f:dritte?1.9f:1.7f;
     int n=0;float vorn=9;
     if(schutz){p.hueter=Max(p.hueter,.546f);p.schild=Max(p.schild,Round(fx.hp*.163f+fx.kraft*.35f));p.huelle=Max(p.huelle,1.67f);}
     foreach(var t in k.gegner){
       float d=Vector2.Distance(t.ort,p.ort);
       if(t.hp<=0||d>r+t.r||!Sicht(p.ort,t.ort)||d>.72f&&Abs(Abstand(p.winkel,Winkel(t.ort-p.ort)))>b+.12f*t.r)continue;
       if(schutz){Treffer(t,1.615f,c,.483f);if(t.Boss<0)t.starr=Max(t.starr,.817f);}
       else Aufprall(t,dritte?2.668f:1.844f,c,dritte,n>0,ort,h);
       n++;vorn=Min(vorn,d-t.r);
     }
      Anstoss("cleave",p.ort,c,i,r:r,ziel:new Vector2(p.winkel,b),hoehe:h);
      if(!schutz){
        float haus=(dritte?2.611f:2.31f)+.35f;
        foreach(var t in k.gegner){
          if(t.hp<=0||!Sicht(p.ort,t.ort))continue;
          float d=Vector2.Distance(p.ort,t.ort)-t.r;
          if(d>=haus||Abs(Abstand(p.winkel,Winkel(t.ort-p.ort)))>b+.16f*t.r)continue;
          haus=Max(0,d);
        }
        Hausstoss(p.ort,p.ort+Richtung(p.winkel)*haus,dritte?2.668f:1.844f,false);
        Klingenprall(r,b,vorn);
      }
      if(!schutz&&fx.relikt==0&&n>0)Welle(p.ort,2.391f,.53f,c,.047f);
   }else if(i==0){
      Leuchten(0,stil==1?1.915f:stil==0?1.206f:1);
      if(fx.relikt==0){Leuchten(-.193f,.57f,true);Leuchten(.193f,.57f,true);}
   }else if(i==1){
      if(stil==1){Leuchten(0,3.141f,false,true);if(m!=null&&fx.relikt==4)Spaet("refrain",m.ort,.6f);}
      else if(m!=null){if(!(g.Bruch&&Hausstoss(ort,m.ort,1.75f,false)))Kette(m,false,ort,h);}
      else if(stil!=2&&g.Bruch)Hausstoss(ort,ziel,1.75f,false);
   }else if(i==2){
      float rr=Talentpfade.Radius(s.TalentBaum,s.level,Talente,2,fx.radius),kf=Talentpfade.Kraft(s.TalentBaum,s.level,Talente,2,1.89f)*gewalt;
      int klasse=AktiveKampfklasse;
      if(Lehrweg.Falle)FalleLegen();
      else if(klasse==1){for(int j=-1;j<=1;j++)Leuchten(j*.13f,kf*.56f,false,false,TR(2));}
      else if(klasse==2){Welle(p.ort,rr*.8f,kf*1.12f,0xe9bc77,.22f);Anstoss("cleave",p.ort,0xe9bc77,r:rr*.8f);}
      else Frostkreis(p.ort,kf*Lehrweg.Frostkraft,rr,true);
      int folgen=TN(2);var folgeOrt=klasse==1&&m!=null?m.ort:p.ort;
      if(folgen>0&&!Lehrweg.Falle&&Ziele(folgeOrt,rr)>0)for(int j=1;j<=folgen;j++)Spaet(TalentRufArt("talentfrost"),folgeOrt,.34f*j,rr,kf*.6f);
      if(fx.relikt==1)Spaet("echo",p.ort,.895f,rr+.47f);
   }else if(i==3){
      float kr=Talentpfade.Kraft(s.TalentBaum,s.level,Talente,3,1.85f)*gewalt*Lehrweg.Ruf,rr=Talentpfade.Radius(s.TalentBaum,s.level,Talente,3,2.25f);int klasse=AktiveKampfklasse;
      if(klasse==1)Leuchten(0,kr*1.35f,false,true,TR(3));
      else if(klasse==2){Welle(p.ort,rr*1.1f,kr*1.4f,0xe9bc77,.36f);Anstoss("cleave",p.ort,0xe9bc77,r:rr*1.1f);}
      else{
       int sterne=fx.gabe[0]?4:3;
       for(int j=0;j<sterne;j++)Spaet("meteor",j>0?p.ziel+Richtung(j*PI*2/3+.3f)*1.097f:p.ziel,.56f+j*.232f,rr,kr);
       for(int j=0;j<TN(3);j++)Spaet("meteor",p.ziel+Richtung((sterne+j)*PI*2/3+1.1f)*1.9f,.56f+(sterne+j)*.232f,rr,kr);
       if(s.TalentKlasse==0)Spaet("tremor",p.ziel,1.57f,Talentpfade.Radius(s.TalentBaum,s.level,Talente,3,3.49f),Talentpfade.Kraft(s.TalentBaum,s.level,Talente,3,1.61f));
      }
   }else if(i==4){
      if(fx.gabe[5])Heile(fx.hp*.18f);if(Lehrweg.Huellenheilung>0)Heile(fx.hp*Lehrweg.Huellenheilung);int klasse=AktiveKampfklasse;
      float schutz=klasse==1?.18f:klasse==2?.48f:.392f;
      p.huelle=4;p.schild=Round((fx.hp*schutz+fx.kraft*.32f)*TK(4)*SchutzFaktor);if(klasse==1)p.hueter=Max(p.hueter,.38f);
      Anstoss("guard",p.ort,c,r:Talentpfade.Radius(s.TalentBaum,s.level,Talente,4,1.39f));
      p.talentSchildAnzahl=TN(4);p.talentSchildRadius=2.7f*TR(4);p.talentSchildKraft=.95f*TK(4);p.talentSchildArt=TalentRufArt("talentwelle");
   }else if(i==5){
      int klasse=AktiveKampfklasse;
      if(klasse==1){for(int j=-2;j<=2;j++)Leuchten(j*.12f,1.03f*TK(5)*gewalt,false,true,TR(5));}
      else if(klasse==2){float rr=3.8f*TR(5);Welle(p.ort,rr,2.1f*TK(5)*gewalt,0xe9bc77,.42f);Anstoss("cleave",p.ort,0xe9bc77,r:rr);}
      else{Nacht(gewalt,0);if(fx.relikt==2)Nacht(.65f,2);}
      float br=Talentpfade.Radius(s.TalentBaum,s.level,Talente,5,2.1f),bk=Talentpfade.Kraft(s.TalentBaum,s.level,Talente,5,1.2f);
      for(int j=0;j<TN(5);j++)Spaet(TalentRufArt("talentblitz"),p.ort,1.9f+.3f*j,br,bk);
   }
   if(i==0&&p.folge==0&&fx.gabe[6])for(int j=1;j<7;j++)p.cd[j]=Max(0,p.cd[j]-.7f);
 }
 void Magie(float dt){
   if(p.kunst>=0){
      Ausfallschritt(dt);p.aktion+=dt;
      if(p.aktion>=p.frei&&!p.gesendet)Senden();
      if(p.aktion>=p.ausklang)p.kunst=-1;
   }
   if(p.wechsel>=0&&(p.kunst<0||p.gesendet))Stil(p.wechsel);
   if(p.danach>=0){
      p.puffer-=dt;
      if(p.puffer<=0)p.danach=-1;
      else if(p.kunst<0||p.gesendet&&p.aktion>=p.bereit){
        int i=p.danach;p.danach=-1;Wirke(i,p.folgeziel);
      }
   }
   for(int a=k.warten.Count-1;a>=0;a--){
     var x=k.warten[a];x.nach-=dt;if(x.nach>0)continue;
     k.warten.RemoveAt(a);
     if(x.art=="repulse"){Anstoss("wave",x.ort,0xffbb39,r:x.r);Welle(x.ort,x.r,x.kraft,0xffbb39,.23f);}
     if(x.art=="prism"){
       for(int j=0;j<12;j++){var f=Strahl(p.ort,p.winkel+j*PI/6,1.27f,0x71dfff,15.87f,false,1.24f);f.durch=f.teil=true;}
     }
     if(x.art=="vorstoss"){letzteKunst=6;Vorstoss(x);}
     if(x.art=="refrain")Frostkreis(x.ort,1.08f,2.38f,false);
     if(x.art=="echo"){Fokus(12);Frostkreis(x.ort,1.47f,x.r,false);}
     if(x.art=="eclipse"){Anstoss("dark",p.ort,0xbf69ff,r:x.r);Welle(p.ort,x.r,x.kraft,0xbf69ff,x.ende?.21f:0);}
     if(TalentRufIst(x,"talentwelle"))TalentWelle(x);
     if(TalentRufIst(x,"talentfrost"))TalentFrost(x);
     if(TalentRufIst(x,"talentblitz"))TalentBlitz(x);
     if(x.art=="meteor"||x.art=="tremor"){Anstoss("smash",x.ort,0xff671b,r:x.r);Welle(x.ort,x.r,x.kraft,0xff671b,.133f);}
   }
   for(int a=k.strahlen.Count-1;a>=0;a--){
     var f=k.strahlen[a];f.ende-=dt;f.alter+=dt;
     if(f.ende<=0){k.strahlen.RemoveAt(a);continue;}
     var vorher=f.ort;Vector2 schritt=f.richtung*(dt*f.tempo);f.ort+=schritt;
     float u=Clamp01(f.alter*f.tempo/f.flug);
     f.hoehe=f.feind?Lerp(f.hoehe,1.06f,dt*4.85f):Lerp(f.anfang-g.Hoehe(f.ort),f.ziel,u)+(f.pfeil?.167f:.063f)*Sin(PI*u);
     float Abstand2(Vector2 q){
       float t=Clamp01(Vector2.Dot(q-vorher,schritt)/Max(.0000001f,schritt.sqrMagnitude));
       return (q-vorher-t*schritt).sqrMagnitude;
     }
      // Jeder Spielergeschoß trifft ein Haus, auch wenn zuvor eine Wache anvisiert wurde.
      // Erst vergleichen, was näher liegt: Eine Wache vor der Wand fängt den Schuss, eine dahinter nicht.
      bool haus=!f.feind&&f.von==0&&g.Bruch;
      float tb=haus?Hausanteil(vorher,f.ort):2;
      // Ein Haus am Zonenrand muss den Schuss noch treffen, bevor der Rand ihn löscht.
      if(tb>1&&(g.Breite(f.ort)<-.4f||!Offen&&g.Tor(f.ort,.022f))){k.strahlen.RemoveAt(a);continue;}
      // Dicker Stamm, Fels oder Hauswand fängt das Geschoss beider Seiten ab; Hausschäden rechnet weiter Hausstoss.
      if((tb>1||f.feind)&&(WandZwischen(vorher,f.ort)||f.feind&&g.Bruch&&Hausanteil(vorher,f.ort)<=1)){Anstoss("abprall",f.ort,f.c,hoehe:f.hoehe);k.strahlen.RemoveAt(a);continue;}
      if(f.feind){
        if(Werk.Faengt(this,vorher,f))f.ende=0;
        else if(GruppeDa&&s.gruppe.Find(c=>c.hp>0&&Abstand2(c.ort)<(.341f+f.r)*(.341f+f.r)) is Gefaehrte vorn){f.ende=0;LeidenAn(vorn.platz,f.kraft,k.Wacht(f.wer),"funke");}
        else if(p.hp>0&&Abstand2(p.ort)<(.341f+f.r)*(.341f+f.r)){f.ende=0;Leiden(f.kraft,k.Wacht(f.wer),"funke",f.ort-f.richtung*.12f,f.hoehe);}
      }else foreach(var m in k.gegner){
        if(m.hp<=0)continue;
        float tm=Clamp01(Vector2.Dot(m.ort-vorher,schritt)/Max(.0000001f,schritt.sqrMagnitude));
        if(tb<=1f&&tm>tb)continue;
        float r=g.Meer&&m.k==9?1.787f+.343f*Cos(Abstand(m.winkel,Winkel(f.ort-m.ort))):m.r;
        if(Abstand2(m.ort)>(r+.24f)*(r+.24f))continue;
        if(f.von>0){f.ende=0;var c=Mitglied(f.von);if(c!=null)GefaehrtenTreffer(c,m,f.kraft,f.c);break;}
        if(f.durch){if(f.getroffen.Contains(m.id))continue;f.getroffen.Add(m.id);}
        Aufprall(m,f.kraft,f.c,f.dritte!=0,f.teil,f.quelle,f.anfang-g.Hoehe(f.quelle));
        if(!f.durch){f.ende=0;break;}
      }
      if(haus&&f.ende>0&&tb<=1&&Hausstoss(vorher,f.ort,f.kraft,f.c==0xff671b||f.c==0xff7822))f.ende=0;
     if(f.ende<=0)k.strahlen.RemoveAt(a);
   }
 }
}
}