using UnityEngine;
using System;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Pflege {
 // Independent seams. Losing or removing the outer layer must never repair
 // the binding worn under it. A knot consumes length but not a second seam.
 public readonly Borte[] baender=new Borte[8];
 public Borte angefasst;
 internal Stoffanker innenhaut;
 // Real skin (h.rig.haut) for loose satin pieces at the hip; baked only while one hangs free.
 internal Stoffanker huefthaut;
 internal bool huefthautAktiv;
 internal Aufhaengung kontur;
 public Sitz sitz;
 public bool warmreiben=true;
 public static int Umgebung;
 public float zugweg=.039f;
 public bool bereitZumBinden=true;
 public int getrennt {get{int n=0;foreach(var b in baender)if(b.offen)n++;return n;}}
 public Borte Auswahl(Typ typ,int s)=>baender[(typ==Typ.Arm?4:typ==Typ.Zier?6:h.lagen[0]?0:2)+s];
 partial void BortenBereit(){
   kontur=new Aufhaengung(h);sitz=new Sitz(this);
   innenhaut=new Stoffanker(h,h.futter.netz);
   huefthaut=new Stoffanker(h,h.rig.haut);huefthaut.Hueftraster();
   for(int i=0;i<8;i++)baender[i]=new Borte(this,i);
 }
 partial void BortenNeu(){foreach(var b in baender)b.Neu();}
 partial void Ausziehen(){sitz.Dispose();foreach(var b in baender)b.Dispose();innenhaut.Dispose();huefthaut.Dispose();}
 public bool BandAb(Typ typ,int s,float wo=.5f,bool fassen=false){
   var b=Auswahl(typ,s);
   if(typ==Typ.Zier)b.zierGewaehlt=true;
   if(!b.Sichtbar){hinweis=b.gruppe==1&&h.schnitt==4?"Dieser Schnitt hat keine Träger":"Diese Lage ist abgelegt";return false;}
   if(b.asche>0){hinweis="Verkohlte Enden sind nicht mehr bindbar";return false;}
   if(b.offen){
     if(!b.ZweitschnittMoeglich){hinweis=b.knoten?"Hier ist schon ein Knoten":"Bereits gerissen";return false;}
     if(!b.Schneiden(wo)){hinweis="Hier ist bereits ein Schnitt";return false;}
     if(angefasst==b&&Beschaeftigt)Abbruch();
     hinweis=b.name+" · Mittelstück fehlt";
     return true;
   }
   if(angefasst==b&&Beschaeftigt)Abbruch();
   b.Schneiden(wo);
   hinweis=b.name+" · lose Enden";
   if(fassen&&!Beschaeftigt)Beginne(typ,s);
   return true;
 }
 bool BandBeginnen(Typ typ,int s){
   var b=Auswahl(typ,s);
   if(!b.Sichtbar){hinweis=b.gruppe==1&&h.schnitt==4?"Schnitt ohne Schulterband":"Lage abgelegt";return false;}
   if(b.asche>0){hinweis="Verkohlte Enden sind nicht mehr bindbar";return false;}
   if(b.Abgehaengt){hinweis="Zuerst das Halsband schließen";return false;}
   if(typ!=Typ.Ziehen&&(b.AnkerFehlt(0)||b.AnkerFehlt(1))){hinweis="Verlorene Aufhängung · Material fehlt";return false;}
   if(typ==Typ.Ziehen){
     if(b.offen){hinweis="Für den Zug muss das Band intakt sein";return false;}
   }else if(b.Zweifach){hinweis="Mittelstück fehlt · Verknoten nicht möglich";return false;}
   else if(b.offen&&!b.knoten&&b.flicken>=MaxKnoten){hinweis="Band zu kurz · Material fehlt";return false;}
   else if(!b.offen||b.knoten){hinweis=b.knoten?"Bereits verknotet":"Kein offenes Band";return false;}
   angefasst=b;versuche=0;
   return true;
 }
 partial void Pruefe(ref bool ok){
   if(angefasst!=null)ok=angefasst.Sichtbar&&angefasst.asche==0&&!angefasst.AnkerFehlt(0)&&!angefasst.AnkerFehlt(1);
 }
 partial void Abschluss(){
   if(angefasst!=null){
      angefasst.packt=0;if(letzteArbeit!=Typ.Ziehen)angefasst.Unterbrochen(t);
      if(!angefasst.knoten)angefasst.gestrafft=0;
      angefasst=null;
   }
 }
 partial void Klima(float dt,ref float speed){
   if(angefasst==null||job==Typ.Ziehen)return;
   var b=angefasst;
   float step=1/(1+.53f*b.nass+.87f*b.eis+.091f*Max(b.Material.dicke-1,0));
   speed=(t<.71f?1:step)*b.Aufholen(t);
   if(t<2.1f&&t+speed*dt>=1.617f&&(b.eis>.188f||heizen&&b.eis>.084f)){
     heizen=true;speed=dt>0?Max(0,1.617f-t)/dt:0;
     if(warmreiben)b.waerme=Min(1.07f,b.waerme+dt*.279f/Max(1,b.Material.dicke));
   }else heizen=false;
 }
 partial void Nacharbeit(float dt){
   // Unter FalkBild sieht niemand Futter, Ketten und Borten; nur ihr Zustand läuft weiter.
   if(h.verborgen&&innenhaut.Gelesen){Ermuedung(dt);sitz.Bewegung(dt);foreach(var b in baender)b.Tick(dt);return;}
   long z=Figurzeit.Los();h.futter.Tick();innenhaut.Lese();z=Figurzeit.Bis("E Pflege Futter backen",z);
   huefthautAktiv=false;
   foreach(var b in baender)if(b.gruppe==0&&b.Sichtbar&&(b.offen||b.Abgehaengt)){huefthautAktiv=true;break;}
   if(huefthautAktiv)huefthaut.Lese();
   h.futter.mitte.Tick(innenhaut);h.futter.kette.Tick(innenhaut,dt);
   if(h.amulet)h.futter.collier.Tick(innenhaut,dt);z=Figurzeit.Bis("E Pflege Ketten",z);
   Ermuedung(dt);kontur.Start();sitz.Bewegung(dt);sitz.Finger();z=Figurzeit.Bis("E Pflege Sitz",z);
   var geloest=Vector4.zero;var bewegungL=Vector4.zero;var bewegungR=Vector4.zero;
   foreach(var b in baender){
     b.Tick(dt);
     if(!b.Sichtbar||!b.schulter)continue;
     int s=b.s;
     var korr=h.ort.TransformVector(b.reaktion);
     var vec=new Vector4(korr.x,korr.y,korr.z,b.Abgehaengt?-1:b.offen?(b.knoten?1:-1):0);
     if(s==0)bewegungL=vec;else bewegungR=vec;
     if(b.innen&&(b.offen||b.Abgehaengt))geloest[s]=1;
     if(b.innen&&b.Abgehaengt)geloest.z=1;
   }
   z=Figurzeit.Bis("E Pflege Baender",z);h.futter.netz.sharedMaterial.SetVector("_Trennung",geloest);
   foreach(var m in h.stoff.Values){
      m.SetVector("_Querachse",h.ort.TransformVector(Vector3.left));
      m.SetVector("_ZugL",bewegungL);m.SetVector("_ZugR",bewegungR);
   }
   Figurzeit.Bis("E Pflege Materialwerte",z);
 }
 public void Bortenpause(){
    foreach(var b in baender)if(!b.Sichtbar)b.Aus();
 }
 public sealed partial class Borte:IDisposable {
   public readonly int s,gruppe;
   public readonly bool schulter,innen;
   public readonly string name;
   public readonly Typ typ;
   public readonly Pflege pf;
   public readonly Spielerin h;
   public readonly Skelett r;
   public readonly Seidenband[] enden;
   public const float unten=1.437f,oben=1.517f;
   const int N=30;
   readonly float sign;
   public bool offen,knoten;
   public int riss2;
   public bool mitteFehlt;
   public int Lo=>Zweifach?Min(riss,riss2):riss;
   public int Hi=>Zweifach?Max(riss,riss2):riss;
   public bool Zweifach=>riss2>0;
   public bool ZweitschnittMoeglich=>gruppe==0&&offen&&riss2<=0&&!knoten&&asche<=0;
   public float Bandanteil(int ende,float uv){
      if(ende==2){
         if(!Zweifach)return .5f;
         int a=Lo+1,b=Hi;
         if(b<=a)return a/(float)N;
         return (a+Clamp01(uv)*(b-a))/(float)N;
      }
      if(!offen)return ende==0?uv*.5f:1-uv*.5f;
      if(ende==0)return uv*Lo/(float)N;
      return (N-uv*(N-Hi-1))/(float)N;
   }
   bool init,warLose;
   public bool Abgehaengt=>schulter&&(!h.kragen||h.KragenDefekt)&&(!innen||h.schnitt==2);
   public bool LoseNaht=>offen||Abgehaengt;
   public int riss;
   public float nass,eis,waerme,asche,brennt,packt,gestrafft;
   public float ortsfehler;
   public Vector3 reaktion,hub;
   Vector3 speed,rest;
   public Vector3 Rest {get=>rest; set=>rest=value;}
   readonly Stoffanker quelle;
   internal Stoffanker Quelle=>quelle;
   readonly Stoffanker.Heft[] stich=new Stoffanker.Heft[11];
   readonly Vector3[] pins=new Vector3[11],alt=new Vector3[N+1],ziel=new Vector3[N+1];
   public readonly Vector3[] p=new Vector3[N+1];
   int schnitt=-1;
   public Borte(Pflege pf,int nr){
      this.pf=pf;h=pf.h;r=pf.r;gruppe=nr/2;s=nr%2;sign=s==0?-1:1;
      schulter=gruppe<2;innen=gruppe==1||gruppe==3;
      typ=schulter?Typ.Schulter:gruppe==2?Typ.Arm:Typ.Zier;
      name=new[]{"Schulterband","Dessousträger","Ärmelband","Zierband"}[gruppe]+(s==0?" links":" rechts");
      quelle=gruppe==0?new Stoffanker(h,(SkinnedMeshRenderer)h.typ["Satinbahn."+(s==0?"l":"r")]):pf.innenhaut;
      if(gruppe==0)quelle.satin=true;
      enden=new[]{new Seidenband(h,name+" · oben"),new Seidenband(h,name+" · unten"),new Seidenband(h,name+" · Mitte")};
      riss=N/2;
   }
   public bool zierGewaehlt;
   public int KleidKennung{
     get{
       int m=0;for(int i=0;i<h.lagen.Length&&i<16;i++)if(h.lagen[i])m|=1<<i;
       int k=(h.schnitt+1)*37+(h.farbe+1);
       k=k*37+(h.ruecken?2:1);
       k=k*37+(m+1);
       return k*1009+RoundToInt(Clamp(h.tuell,0f,1f)*1000f)+1;
     }
   }
   public bool FeldKennung=>pf.imFeld||(h.gewebe!=null&&h.gewebe.boden!=null);
   public Tuch Material=>gruppe==2?h.wetter.Schleier:innen?h.wetter.Futter:h.wetter.Kleid;
   public bool Sichtbar=>gruppe==0?h.lagen[0]:gruppe==1?!h.lagen[0]&&h.schnitt!=4:gruppe==2?h.lagen[3]&&!h.gewebe.bahnen[s==0?4:3].ab:!h.lagen[0]&&!h.lagen[1]&&(zierGewaehlt||offen);
   public bool arbeitet=>pf.angefasst==this&&!pf.belegt&&pf.warte<=0&&pf.Beschaeftigt;
   public string Zustand=>Abgehaengt?"Am Hals gelöst":asche>0?asche>=1?"Verbrannt":"Verkohlt":knoten?guete<.45f?"Notdürftig verknotet":"Verknotet":fort>0?"Halb gebunden":Zweifach?"Zweifach gerissen":offen?"Gerissen":"Intakt";
   public void Neu(){
      LebenNeu();offen=knoten=init=zierGewaehlt=warLose=mitteFehlt=false;hub=Vector3.zero; riss=0;riss2=0;asche=brennt=waerme=packt=gestrafft=nass=eis=0;
      reaktion=speed=rest=Vector3.zero;
      Array.Clear(freiAktiv,0,N+1);Array.Clear(frischFrei,0,N+1);ortBekannt=false;letzteDs=letzteDt=0;vorher=0;
      Array.Clear(bodenKontakt,0,N+1);Array.Clear(bodenStoss,0,N+1);
      frisch[0]=frisch[1]=frisch[2]=true;
      if(gruppe==0)quelle.Trennen(false,unten,oben);
      Aus();
   }
   public void Aus(){foreach(var band in enden)band.An=false;init=false;frisch[0]=frisch[1]=frisch[2]=true;}
   public bool Schneiden(float anteil){
      int idx=Clamp(RoundToInt(Clamp(anteil,.25f,.75f)*N),3,N-3);
      if(!offen||knoten){
         offen=true;knoten=false;init=false;fort=rutsch=0;gestrafft=0;riss2=0;mitteFehlt=false;riss=idx;
         Array.Clear(freiAktiv,0,N+1);Array.Clear(frischFrei,0,N+1);
         frisch[0]=frisch[1]=frisch[2]=true;
         if(gruppe==0)quelle.Trennen(true,unten,Abgehaengt?1.56f:oben);
         return true;
      }
      if(!ZweitschnittMoeglich||idx==riss||idx==riss2||Abs(idx-riss)<=1)return false;
      riss2=idx;mitteFehlt=false;
      return true;
   }
   public void Dispose(){
      if(gruppe==0)quelle.Dispose();
      foreach(var q in enden)q.Dispose();
   }
   void Stichlage(){
      int variante=gruppe==0?0:h.schnitt;
      if(variante==schnitt)return;
      schnitt=variante;init=false;
      if(schulter){
        for(int i=0;i<=10;i++){
          float y=Lerp(innen?1.52f:oben,innen?schnitt==2?1.395f:schnitt==0?1.405f:schnitt==3?1.418f:1.415f:unten,i*.1f);
          float x=innen?schnitt==2?.011f+.053f*S(1.395f,1.539f,y):schnitt==0?.098f+.011f*S(1.286f,1.525f,y):.116f-.006f*S(1.27f,1.515f,y)
           :Lerp(.047f,.073f,S(oben+.012f,unten+.003f,y));
          stich[i]=quelle.Suche(-sign*x,y,Lerp(.053f,.144f,i/10f));
        }
      }else{
        stich[0]=quelle.Suche(-sign*.125f,1.258f,.117f);
        stich[10]=quelle.Suche(-sign*.136f,1.029f,.092f);
      }
   }
   void Anker(){
      if(gruppe==2){
        var b=h.gewebe.bahnen[s==0?4:3];
        var e=s==0?"_l":"_r";
        var ellbogen=r.Lokal("lowerarm"+e)+Vector3.up*r.hoehe;
        var a=b.p[0];var z=b.p[12*b.w];
        var knick=ellbogen+new Vector3(.057f*sign,0,.063f);
        for(int i=0;i<=N;i++){
          float f=i/(float)N;
          var bogen=f<.5f?Vector3.Lerp(a,knick,f*2):Vector3.Lerp(knick,z,f*2-1);
          ziel[i]=bogen+new Vector3(.008f*sign,0,.011f)*Sin(PI*f);
        }
        return;
      }
      if(gruppe==0)quelle.Lese();
      Stichlage();
      if(schulter)for(int j=0;j<=10;j++){
        // The satin seam sits on the cloth as drawn; it already carries the pull of this band.
        pins[j]=(gruppe==0?quelle.OrtGetragen(stich[j]):quelle.Ort(stich[j]))+Vector3.forward*(innen?.0032f:.0006f);
        if(gruppe==0)zugGewicht[j]=quelle.Zuggewicht(stich[j]);
      }
      else{
        var a=quelle.Ort(stich[0]);var b=quelle.Ort(stich[10]);
        for(int j=0;j<=10;j++)pins[j]=Vector3.Lerp(a,b,j*.1f)+Vector3.forward*(.004f+.017f*Sin(PI*.1f*j));
      }
      for(int i=0;i<=N;i++){
        int j=Min(9,i/3);
        float f=i/(float)N;
        ziel[i]=Vector3.LerpUnclamped(pins[j],pins[j+1],i/3f-j);
        if(schulter&&gruppe!=0)ziel[i]+=reaktion*Anteil(f);
        if(i>0&&i<N)ziel[i]+=new Vector3(schulter?0:.009f*sign,0,.0054f)*Sin(PI*f);
      }
   }
   float Anteil(float f)=>S(0,.82f,f)*(innen?schnitt==2?.40f:.731f:1);
   readonly float[] zugGewicht=new float[11];
   // Share of the pull a node carries: the satin seam follows the drawn cloth, the rest the fitted curve.
   float Zugteil(int i){
      if(gruppe!=0)return Anteil(i/(float)N);
      int j=Min(9,i/3);
      return Lerp(zugGewicht[j],zugGewicht[j+1],i/3f-j);
   }
   void Umfeld(float dt){
     int x=(s==0?1:10)+(gruppe==2?(s==0?1:-1):0),y=gruppe==3?7:gruppe==2?8:9;
     var z=h.klima.teile[x+y*Aschflut.Klima.Breite];
     float wasser=innen?z.futter.voll:z.stoff.voll;
     nass=Lerp(nass,wasser,init?1-Exp(-dt*5):1);
     if(!arbeitet||!pf.heizen)waerme=Max(0,waerme-dt*(h.wetter.temperatur<-5?.061f:.023f));
     eis=Clamp01(Min(z.eis,nass)-waerme);
   }
   void Zug(float dt){
     float t=pf.t;
     float anteil=innen?.505f:.664f;
     int j=RoundToInt(anteil*N);
     float jetzt=arbeitet&&pf.job==Typ.Ziehen?Puls(.649f,1.071f,2.573f,2.942f,t):0;
     float lift=Puls(1.184f,2.126f,2.567f,2.912f,t);
     var naht=ziel[j]-reaktion*Zugteil(j)-Vector3.forward*(.0054f*Sin(PI*j/N));
     if(jetzt>0){
       hub=new Vector3(sign*.29f,1,.65f)*lift*pf.zugweg;
       if(t>=1.184f&&t<2.537f)rest=Vector3.Lerp(rest,hub*(.19f+.81f*Material.reibung)*(.065f+.139f*nass+.088f*Material.spannung/(1+Material.spannung)),1-Exp(-dt*5.4f));
       pf.druck=jetzt;
     }else hub=Vector3.zero;
     // Static friction preserves part of the last lift after release.
     if(!arbeitet)rest*=Exp(-(.024f+.047f*pf.h.klima.aufwand)*dt);
     float auffangen=arbeitet&&pf.job!=Typ.Ziehen?Puls(.344f,.771f,3.8f,4.459f,t):0;
     float straff=knoten?1:arbeitet&&pf.job!=Typ.Ziehen?S(3.691f,4.43f,t):0;
     gestrafft=straff;
     var zielwert=LoseNaht?new Vector3(sign*.0031f,-.044f,.0176f)*(1-straff)*(1-.633f*Max(auffangen,pf.sitz.griff*.381f))+Vector3.up*(straff*Kuerzung*(innen?.0097f:.0149f)):Vector3.Lerp(rest,hub,jetzt);
     int n=Clamp(CeilToInt(dt*120),1,18);float h0=Min(dt,.15f)/n;
     float k=457*Clamp(Material.spannung,.44f,2.2f)/(1+.82f*nass);
     for(int q=0;q<n;q++){
       speed+=(zielwert-reaktion)*(h0*k);
       speed*=Exp(-h0*(27+14*nass));
       reaktion+=speed*h0;
     }
     if(jetzt>0){
       var zielgriff=naht+reaktion;
       pf.Arm(s,zielgriff,jetzt);
       pf.abstand=Vector3.Distance(zielgriff,pf.Griff(s));
       pf.hub=reaktion.y;pf.spitze=Max(pf.spitze,reaktion.y);
     }
   }
   public void Tick(float dt){
     var jetzt=h.ort.localToWorldMatrix;
     if(!ortBekannt){letzteWelt=jetzt;ortBekannt=true;}
     jetztWelt=jetzt;
     TickInnen(dt);
     letzteWelt=jetzt;if(dt>0)letzteDt=dt;
   }
   void TickInnen(float dt){
     if(!Sichtbar){Aus();return;}
     if(Abgehaengt!=warLose){
        warLose=Abgehaengt;vorher=0;
        if(!offen)init=false;
        if(gruppe==0)quelle.Trennen(warLose||offen,unten,warLose?1.56f:oben);
     }
     if(asche>=1){if(schulter)Zug(dt);Aus();return;}
     Umfeld(dt);
     if(schulter&&!LoseNaht&&!arbeitet&&reaktion.sqrMagnitude<1e-10f&&rest.sqrMagnitude<1e-10f){Aus();return;}
     Anker();
     if(schulter){
       var alt=reaktion;Zug(dt);
       for(int i=0;i<=N;i++)ziel[i]+=(reaktion-alt)*Zugteil(i);
     }
     if(schulter&&!LoseNaht){Aus();return;}
     if(schulter){
        if(pf.sitz.aktiv&&gruppe!=0)ziel[N]=pf.sitz.Naht(ziel[N],quelle.Vorlage(stich[10]),innen);
        pf.kontur.Stuetze(ref ziel[N],innen?.0042f:.0031f);
        if(!Abgehaengt)pf.kontur.Stuetze(ref ziel[0],.0032f);
     }
     if(!init){
        for(int i=0;i<=N;i++)if(!freiAktiv[i]){p[i]=ziel[i];alt[i]=p[i];}
        init=true;
      }
      var rueck=jetztWelt.inverse;
      for(int i=0;i<=N;i++)if(freiAktiv[i])p[i]=rueck.MultiplyPoint3x4(weltP[i]);
     Simulieren(dt);
     Knoten(dt);
   }
 }
}
}
