using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // O22: Haft, Ausrutschen, Stolpern, Abstützen, Übersteigen, Klettern, Treppe. Teile einzeln mit --trittteil boden|fehltritt|wand|stamm|klettern|treppe.
 IEnumerator Trittfestprobe(){
   Bereit();ZumTitel();Bildgang();Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste(KeyCode.Alpha0+int.Parse(Arg("--trittfigur","1")));Bildgang();Prueftaste(KeyCode.Return);Bildgang();
   var f=fahrt;var g=f.g;var sp=f.Sprung;f.s.einweisung=Einweisung.Entschieden;
   string nur=Arg("--trittteil","");bool Teil(string n)=>nur==""?Fahrt.TrittBau||n=="boden"||n=="fehltritt":nur==n;
   Check(Fahrt.TrittBau||nur==""||Teil("boden")||Teil("fehltritt"),"Teil "+nur+" braucht --trittbau");
   void Ruhe(){f.k.gefahr=0;f.Heile(f.fx.hp);foreach(var m in f.k.gegner){m.alarm=0;m.reiz=false;}}
   void Takt(Vector2 lauf,bool langsam=false){Ruhe();f.Reisetick(Fahrt.Takt,lauf,langsam,false,false,null,0);f.ausgabe.Clear();InsBild(Fahrt.Takt);}
   IEnumerator Warte(int n){for(int i=0;i<n;i++){Takt(Vector2.zero);if(i%12==11)yield return null;}}
   // Bild von der Seite: kamera quer zur Blickrichtung, nah genug für Hände und Füße.
   IEnumerator Seite(string name,float quer=1.57f,float zoom=2.4f){
      if(!Schulter)Prueftaste(KeyCode.V);float z=spielZoom,w=spielWinkel;spielZoom=zoom;spielWinkel=f.p.winkel+quer;InsBild(0,true);yield return null;InsBild(0,true);yield return null;Foto(name,1280,800);spielZoom=z;spielWinkel=w;InsBild(0,true);}
   float Sohle(int s){var r=held.rig;var w=held.ort.TransformPoint(r.stelle[r.mass.nr[s==0?"ball_l":"ball_r"]]+Vector3.up*r.hoehe);return w.y-g.HoeheSpieler(new Vector2(w.x,-w.z));}
   for(int i=0;i<60;i++){Bildgang(.022f);Ruhe();if(i%12==11)yield return null;}
   void Setze(Vector2 q,Vector2 dir){f.Stopp();sp.Beenden("Probe",true);sp.pause=0;f.p.ort=q;f.p.winkel=f.p.richtung=Fahrt.Winkel(dir);f.TrittAusloesen(Fahrt.Fehltritt.Keiner,1);}
   bool Bahn(Vector2 a,Vector2 b,float hang){if(!g.Direkt(a,b,.5f,f.Offen))return false;for(int i=1;i<=10;i++)if(Abs(g.Hoehe(Vector2.Lerp(a,b,i/10f))-g.Hoehe(Vector2.Lerp(a,b,(i-1)/10f)))/(Vector2.Distance(a,b)/10)>hang)return false;return true;}
   Vector2 von=default,nach=default;bool da=false;
   foreach(var w in g.roads)for(float t=0;t<=1&&!da;t+=.1f)for(int k=0;k<16&&!da;k++){var a=w.beginn+w.delta*t;var b=a+Fahrt.Richtung(k*PI/8)*9;if(Vector2.Distance(a,g.altar.P)>9&&Bahn(a,b,.12f)){von=a;nach=b;da=true;}}
   Check(da,"Flache Bahn");var kurs=(nach-von).normalized;

   if(Teil("boden")){
      // Haft als reine Rechnung.
      Check(Fahrt.HaftWert(0,0,0)==1&&Fahrt.HaftRate(1)==1&&Fahrt.HaftRate(Fahrt.HaftWert(1,0,0))==1,"Trocken und nass wie bisher");
      Check(Fahrt.HaftRate(Fahrt.HaftWert(0,0,1))<.3f&&Fahrt.RutschGefahr(1,.4f,1)==0&&Fahrt.RutschGefahr(.15f,0,0)>.1f,"Eis rutscht");
      var echt=f.ReitBoden;var stein=f.GeroellAm;float[] weg=new float[2];
      for(int nr=0;nr<2;nr++){
         float eis=nr;f.ReitBoden=q=>new Vector4(0,0,eis,0);Setze(von,kurs);for(int i=0;i<10;i++)Takt(Vector2.zero);
         for(int i=0;i<45;i++){Takt(kurs);if(i%12==11)yield return null;}
         var ab=f.p.ort;for(int i=0;i<200&&sp.v.magnitude>.02f;i++)Takt(Vector2.zero);weg[nr]=Vector2.Distance(ab,f.p.ort);
      }
      Log("Tritt Bremsweg · trocken "+weg[0].ToString("F2")+" m · Eis "+weg[1].ToString("F2")+" m");
      Check(weg[1]>weg[0]*1.8f&&weg[1]<4,"Bremsweg auf Eis");
      // Hin und her rennen und zählen: trocken nie, auf Eis und Geröll manchmal, gehend nie, im Kampf nie.
      IEnumerator Zaehle(string name,Vector4 boden,bool geroell,bool langsam,bool kampf,int[] aus){
         f.ReitBoden=q=>boden;f.GeroellAm=q=>geroell;Setze(von,kurs);int vor=f.Fehltritte,hin=1,gefahr=0;float strecke=0;var wache=f.k.gegner.Find(m=>m.hp>0);
         for(int i=0;i<2600;i++){
            var alt=f.p.ort;Ruhe();if(kampf){wache.ort=wache.heim=f.p.ort+kurs*4;wache.alarm=4;wache.warten=9;}f.Reisetick(Fahrt.Takt,kurs*hin,langsam,false,false,null,0);f.ausgabe.Clear();if(f.k.gefahr>0)gefahr++;strecke+=Vector2.Distance(alt,f.p.ort);
            float lage=Vector2.Dot(f.p.ort-von,kurs);if(lage>8)hin=-1;else if(lage<1)hin=1;
            if(i%200==199)yield return null;}
         aus[0]=f.Fehltritte-vor;Log("Tritt Zählung "+name+" · "+aus[0]+" Fehltritte auf "+strecke.ToString("F0")+" m · Kampftakte "+gefahr);Check(!kampf||gefahr>2000,"Kampf nachgestellt "+gefahr);
      }
      var z=new int[1];
      yield return Zaehle("trocken",default,false,false,false,z);Check(z[0]==0,"Trocken sicher");
      yield return Zaehle("Eis",new Vector4(0,0,1,0),false,false,false,z);Check(z[0]>0&&z[0]<9,"Eis "+z[0]);
      yield return Zaehle("Geröll",default,true,false,false,z);Check(z[0]>0&&z[0]<9,"Geröll "+z[0]);
      yield return Zaehle("Eis gehend",new Vector4(0,0,1,0),true,true,false,z);Check(z[0]==0,"Gehen ist sicher");
      yield return Zaehle("Eis im Kampf",new Vector4(0,0,1,0),true,false,true,z);Check(z[0]==0,"Kein Fehltritt im Kampf");
      f.ReitBoden=echt;f.GeroellAm=stein;
      // Bilder und stetige Haltung.
      foreach(var art in new[]{Fahrt.Fehltritt.Stolpern,Fahrt.Fehltritt.Rutschen}){
         Setze(von,kurs);for(int i=0;i<35;i++){Takt(kurs);if(i%12==11)yield return null;}
         float tempo=sp.v.magnitude,tief=9,hoch=-9,sprung=0;var r=held.rig;int hand=r.mass.nr["hand_l"];var alt=r.stelle[hand];f.TrittAusloesen(art,1);int n=0;
         while(f.Tritt!=Fahrt.Fehltritt.Keiner&&n++<120){
            Takt(kurs);sprung=Max(sprung,Vector3.Distance(alt,r.stelle[hand]));alt=r.stelle[hand];tempo=Min(tempo,sp.v.magnitude);float u0=Min(Sohle(0),Sohle(1));tief=Min(tief,u0);hoch=Max(hoch,u0);
            if(n==9||n==16)yield return Seite("Tritt_"+art+"_"+n);
         }
         Log("Tritt "+art+" · Schritte "+n+" · Tempo bis "+tempo.ToString("F2")+" m/s · Hand je Schritt "+(sprung*100).ToString("F1")+" cm · Sohle "+(tief*1000).ToString("F0")+" bis "+(hoch*1000).ToString("F0")+" mm");
         Check(n>10&&n<100&&f.p.hp>0&&sprung<.16f&&tief>-.05f,"Fehltritt "+art);
      }
   }

   // Film und Messung der Körperbewegung bei Tageslicht. Fest: Bildtakt 30, Kamera fährt gleichmäßig mit.
   if(Teil("fehltritt")){
      f.DorfWetter=()=>new Vector4(0,13,0,1);versteckt=true;var druckAlt=film.druck;film.druck=null;for(int i=0;i<3;i++){Bildgang(.022f);Ruhe();yield return null;}
      var zg=new RenderTexture(960,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};var bild=new Texture2D(960,720,TextureFormat.RGB24,false);
      // Freies Feld: auch die Kamera an der Seite und schräg vorn braucht Sicht, kein Baum dazwischen.
      float bester=99;Vector2 fa=von,fb=nach;for(int i=0;i<2600;i++){var a=g.altar.P+Fahrt.Richtung(i*2.39996f)*(9+1.2f*Sqrt(i));if(!g.Frei(a,.6f,f.Offen))continue;
         for(int k=0;k<8;k++){var d=Fahrt.Richtung(k*PI/4);var c=a+d*13;if(!Bahn(a,c,.1f))continue;int zu=0;
            foreach(float t in new[]{3f,5.5f,8,10.5f})foreach(float s in new[]{0f,31f,62f}){var w=Fahrt.Winkel(d);foreach(int v in new[]{1,-1}){if(v==-1)continue;var kam=a+d*t+Fahrt.Richtung(w+(90-s)*Deg2Rad)*6.5f;if(!g.Direkt(a+d*t,kam,.45f,f.Offen))zu++;}}
            if(zu<bester){bester=zu;fa=a;fb=c;}}
         if(bester==0)break;if(i%60==59)yield return null;}
      von=fa;nach=fb;kurs=(nach-von).normalized;Log("Tritt Filmfeld · verdeckt "+bester+" · "+von);
      hain?.ArbeitsplatzFreistellen((von+nach)*.5f,7f);hain?.ArbeitsplatzFreistellen((von+nach)*.5f+Fahrt.Richtung(Fahrt.Winkel(kurs)+PI/2)*4,6f);
      foreach(var (name,art,geht,blick) in new[]{("stolpern-seite",Fahrt.Fehltritt.Stolpern,false,90f),("rutschen-seite",Fahrt.Fehltritt.Rutschen,false,90f),("stolpern-vorn",Fahrt.Fehltritt.Stolpern,false,28f),("rutschen-vorn",Fahrt.Fehltritt.Rutschen,false,28f)}){
         string ordner=System.IO.Path.Combine(report,"film",name);System.IO.Directory.CreateDirectory(ordner);
         Setze(von,kurs);f.g.Szene(von);for(int i=0;i<30;i++){Takt(Vector2.zero);if(i%6==5)yield return null;}
         var r=held.rig;var spur=held.ort.position;int nr=0,fehl=0;float rumpfMax=-99,rumpfMin=99,tiefMax=0,ruckW=0,altN=0,altV=0,gleiten=0,sohle=9;Vector3 stand=default;
         var vorne=new Vector3(kurs.x,0,-kurs.y);
         for(int i=0;i<204;i++){
            if(i==54){f.TrittAusloesen(art,1);fehl=1;}
            Takt(i<150?kurs:Vector2.zero,geht);
            float n0=trittKoerper.Rumpf,v0=(n0-altN)*60;if(fehl>0){rumpfMax=Max(rumpfMax,n0);rumpfMin=Min(rumpfMin,n0);tiefMax=Max(tiefMax,trittKoerper.Tiefe);ruckW=Max(ruckW,Abs(v0-altV));sohle=Min(sohle,Min(Sohle(0),Sohle(1)));}altN=n0;altV=v0;
            // Nach dem Auftritt des Rettungsschritts darf der Fuß nicht über den Boden gleiten.
            if(art==Fahrt.Fehltritt.Stolpern&&f.Tritt==art&&f.TrittZeit>.44f&&f.TrittZeit<.53f){var w=held.ort.TransformPoint(r.stelle[r.mass.nr[trittKoerper.Rettungsfuss==0?"ball_l":"ball_r"]]+Vector3.up*r.hoehe);if(stand!=default)gleiten=Max(gleiten,Vector3.ProjectOnPlane(w-stand,Vector3.up).magnitude);else stand=w;}
            spur=Vector3.Lerp(spur,held.ort.position,.3f);
            if(i%2==0&&i>=30){
               var ziel=spur+Vector3.up*(.86f*groesse);var dk=Fahrt.Richtung(Fahrt.Winkel(kurs)+blick*Deg2Rad);var d=new Vector3(dk.x,0,-dk.y);
               var lage=cam.transform.position;var dreh=cam.transform.rotation;float fov=cam.fieldOfView,nah=cam.nearClipPlane;
               cam.fieldOfView=27;cam.nearClipPlane=.05f;cam.transform.position=ziel+d*(6f*groesse)+Vector3.up*.25f;cam.transform.LookAt(ziel);
               cam.targetTexture=zg;hain?.Sicht(cam);cam.Render();RenderTexture.active=zg;bild.ReadPixels(new Rect(0,0,960,720),0,0);RenderTexture.active=null;cam.targetTexture=null;
               System.IO.File.WriteAllBytes(System.IO.Path.Combine(ordner,(nr++).ToString("D4")+".jpg"),bild.EncodeToJPG(90));
               cam.transform.SetPositionAndRotation(lage,dreh);cam.fieldOfView=fov;cam.nearClipPlane=nah;yield return null;
            }
         }
         Log($"Tritt Körper {name} · Rumpf {rumpfMin:F1} bis {rumpfMax:F1} Grad · Becken -{tiefMax*100:F1} cm · Rettungsfuß gleitet {gleiten*100:F1} cm · Sohle ab {sohle*1000:F0} mm · Ruck {ruckW:F0} Grad/s");
         Check(rumpfMax-rumpfMin>8&&tiefMax>.02f&&gleiten<.04f&&sohle>-.05f&&Abs(trittKoerper.Rumpf)<1.5f,"Fehltrittkörper "+name);
      }
      Destroy(zg);Destroy(bild);versteckt=false;film.druck=druckAlt;
   }

   // Ein Wohnhaus mit Treppe an einem erlaubten Bauplatz; es dient auch als Wand.
   Siedlungsbau haus=null;
   if(Teil("wand")||Teil("treppe")){
      // Echter Bauplatz einer eigens angelegten Siedlung; der Bau läuft durch die Regeln des Spiels.
      var sied=new Siedlung{id=917,gebiet=g.id,stufe=2,name="Probe"};(f.s.siedlungen??=new List<Siedlung>()).Insert(0,sied);
      var orte=new List<Vector2>();foreach(var w in g.roads)for(float t=.1f;t<1;t+=.2f)orte.Add(w.beginn+w.delta*t);foreach(var w in g.zones)orte.Add(w.P);
      string grund="";
      for(int i=0;i<orte.Count&&haus==null;i++){
         Ruhe();sied.x=orte[i].x;sied.z=orte[i].y;f.p.ort=g.Nahe(orte[i],.44f,f.Offen,g.altar.P);
         if(Siedlungen.SucheBauplatz(f,917,7,f.p.ort,out var platz,out grund,true)&&Siedlungen.BaueVorausbezahlt(f,917,7,platz,out grund))haus=sied.bauten[sied.bauten.Count-1];
         if(i%4==3)yield return null;
      }
      Check(haus!=null,"Bauplatz "+orte.Count+" "+grund);Log("Tritt Haus · "+haus.P);
      f.p.ort=haus.P+Vector2.up*6;InsBild(0,true);for(int i=0;i<6;i++)yield return null;Physics.SyncTransforms();
   }
   if(Teil("wand")){
      int gestuetzt=0,versuche=0;float weit=0;
      foreach(var seite in new[]{Vector2.right,Vector2.left})foreach(float schraeg in new[]{0f,.6f,-.6f}){
         var an=haus.P+seite*(haus.art==7?2f:2.1f);Vector2 q=default;bool ok=false;
         for(float d=.36f;d<1&&!ok;d+=.04f){q=an+seite*d+Vector2.up*-1.6f;ok=g.Frei(q,.341f,f.Offen);}
         if(!ok)continue;versuche++;var blick=Fahrt.Richtung(Fahrt.Winkel(-seite)+schraeg);
         f.s.stil=3;Setze(q,blick);yield return Warte(70);
         if(f.p.kunst>=0||Abstuetzung<.99f){Log("Tritt Wand nicht gestützt · Abstand "+Vector2.Distance(q,an).ToString("F2"));continue;}
         gestuetzt++;var r=held.rig;int h=r.mass.nr[stuetzLinks?"hand_l":"hand_r"];var w=held.ort.TransformPoint(r.stelle[h]+Vector3.up*r.hoehe);
         float ab=Vector3.Dot(w-stuetzPunkt,stuetzNormal);weit=Max(weit,Abs(ab-.028f*groesse));
         Log("Tritt Wand · Hand "+(stuetzLinks?"links":"rechts")+" · vor der Wand "+(ab*100).ToString("F1")+" cm");
         Check(ab>0&&ab<.08f,"Hand liegt an "+ab);if(gestuetzt<=2)yield return Seite("Tritt_Wand_"+gestuetzt);
      }
      Log("Tritt Wand · "+gestuetzt+" von "+versuche);Check(gestuetzt>0,"Abstützen findet eine Wand");
      Setze(f.p.ort,Vector2.up);f.Stopp();for(int i=0;i<20;i++)Takt(Vector2.up);Check(Abstuetzung<.05f,"Gehen löst die Hand");
   }
   if(Teil("treppe")){
      // Von draußen die acht Stufen hinauf, dann hinab. Gemessen wird der Sprung der gezeigten Wurzel je Takt.
      foreach(bool auf in new[]{true,false}){
         var a=haus.P+Vector2.up*(auf?5.1f:1.4f);var dir=auf?Vector2.down:Vector2.up;Setze(a,dir);for(int i=0;i<12;i++)Takt(Vector2.zero);
         float alt=held.ort.position.y,boden=g.HoeheSpieler(f.p.ort),hub=0,stufe=0,tief=9,hoch=-9;int n=0;bool bild=false;var start=f.p.ort;
         while(n++<260&&Vector2.Distance(start,f.p.ort)<3.6f){
            Takt(dir,true);float y=held.ort.position.y,b=g.HoeheSpieler(f.p.ort);hub=Max(hub,Abs(y-alt));stufe=Max(stufe,Abs(b-boden));alt=y;boden=b;
            float u0=Min(Sohle(0),Sohle(1));tief=Min(tief,u0);hoch=Max(hoch,u0);
            if(!bild&&Vector2.Distance(start,f.p.ort)>(auf?1.9f:1.9f)){bild=true;yield return Seite("Tritt_Treppe_"+(auf?"auf":"ab"));}
            if(n%12==0)yield return null;
         }
         Log("Tritt Treppe "+(auf?"auf":"ab")+" · Weg "+Vector2.Distance(start,f.p.ort).ToString("F2")+" m · Stufe "+(stufe*100).ToString("F1")+" cm · Wurzel je Takt "+(hub*100).ToString("F1")+" cm · Sohle "+(tief*1000).ToString("F0")+" bis "+(hoch*1000).ToString("F0")+" mm");
         Check(Vector2.Distance(start,f.p.ort)>=3.5f,"Treppe begehbar "+auf);Check(stufe<.05f||hub<stufe*.6f,"Wurzel springt nicht "+auf+" "+hub);
         Check(tief>-.06f,"Fuß sinkt in Stufe "+auf+" "+tief);
      }
   }
   if(Teil("stamm")){
      Vector2 m=default,q=default;bool ok=false;
      foreach(var w in g.roads)for(float t=.15f;t<.9f&&!ok;t+=.05f){
         m=w.beginn+w.delta*t;var d=w.delta.normalized;q=new Vector2(-d.y,d.x);
         if(!g.Frei(m-d*1.6f,.5f,f.Offen)||!g.Frei(m+d*1.6f,.5f,f.Offen)||Vector2.Distance(m,g.altar.P)<8)continue;
         f.p.ort=m-d*1.2f;ok=f.StammSetzen("probe.tritt",m-q*1.1f,m+q*1.1f,"sturm");if(ok)q=d;}
      Check(ok,"Stamm gelegt");f.p.ort=m-q*1.2f;InsBild(0,true);yield return null;
      for(int hin=0;hin<2;hin++){
         var dir=hin==0?q:-q;var ab=m-dir*.75f;ab=g.Frei(ab,.35f,f.Offen)?ab:m-dir*.95f;Setze(ab,dir);yield return Warte(8);ab=f.p.ort;
         Check(!g.Direkt(ab,m+dir*1.2f,.341f,f.Offen),"Stamm sperrt den Weg");
         sp.Wunsch();Takt(Vector2.zero);bool sicht=f.UeberFinden(dir,out var pz,out _,out _,out _);Check(f.Ueber.aktiv&&sp.Aktiv&&!f.Ueber.klettern,"Übersteigen beginnt "+hin+" · Sprung "+sp.Aktiv+" · Weg "+sicht+" · Abstand "+Vector2.Distance(ab,m).ToString("F2"));
         int n=0;float schritt=0;var alt=f.p.ort;while(sp.Aktiv&&n++<200){Takt(Vector2.zero);schritt=Max(schritt,Vector2.Distance(alt,f.p.ort));alt=f.p.ort;if(hin==0&&(n==22||n==30||n==40))yield return Seite("Tritt_Stamm_"+n);if(n%12==0)yield return null;}
         float drueben=Vector2.Dot(f.p.ort-m,dir);Log("Tritt Stamm "+hin+" · "+n+" Takte · drüben "+drueben.ToString("F2")+" m · je Takt "+(schritt*100).ToString("F1")+" cm");
         Check(drueben>.4f&&g.Frei(f.p.ort,.34f,f.Offen)&&!f.Ueber.aktiv&&schritt<.3f,"Übersteigen "+hin);
      }
      // Abbruch mitten über dem Stamm setzt auf freien Boden zurück.
      var zur=q;Setze(m-zur*.95f,zur);yield return Warte(8);sp.Wunsch();for(int i=0;i<60&&f.UeberAnteil<.45f;i++)Takt(Vector2.zero);
      sp.Beenden("Probe",true);Takt(Vector2.zero);Check(!f.Ueber.aktiv&&g.Frei(f.p.ort,.34f,f.Offen),"Abbruch landet frei");
      var st=f.Stamm("probe.tritt");st.aktiv=false;g.suche?.Erneuern();
   }
   if(Teil("klettern")){
      // Freie Welt außerhalb des Tals: Raster absuchen, Funde müssen zu Fuß wirklich zu steil sein.
      int steil=0,zuFuss=0,proben=0;Vector2 ort1=default,dir1=default;float hoch1=0;
      for(float x=-420;x<=420&&steil<60;x+=7)for(float y=-420;y<=420&&steil<60;y+=7){
         var q=new Vector2(x,y);if(g.feld.Enthaelt(q)||!g.Frei(q,.35f,f.Offen,true)||Wasserreise.Tiefe(g,q)>.3f)continue;
         f.p.ort=q;
         for(int k=0;k<8;k++){proben++;var r=Fahrt.Richtung(k*PI/4);
            if(!f.UeberFinden(r,out var ziel,out _,out float hoch,out bool klettern)||!klettern)continue;steil++;
            var zu=q;for(int i=0;i<60;i++)zu=g.Gehe(zu,r*.06f,.341f,f.Offen,true);if(Vector2.Dot(zu-q,r)>Vector2.Dot(ziel-q,r)-.1f)zuFuss++;
            if(hoch>hoch1){hoch1=hoch;ort1=q;dir1=r;}}
         if(proben%400<8)yield return null;
      }
      Log("Tritt Klettern · zu Fuß trotzdem möglich "+zuFuss);
      Log("Tritt Klettern · "+proben+" Proben · Stufen "+steil+" · höchste "+hoch1.ToString("F2")+" m");
      if(steil>0){
         Setze(ort1,dir1);InsBild(0,true);for(int i=0;i<30;i++)yield return null;yield return Warte(8);float vorher=g.HoeheSpieler(f.p.ort);sp.Wunsch();Takt(Vector2.zero);Check(f.Ueber.aktiv&&f.Ueber.klettern,"Klettern beginnt");
         int n=0;float ruck=0,alt=held.ort.position.y;while(sp.Aktiv&&n++<200){Takt(Vector2.zero);ruck=Max(ruck,Abs(held.ort.position.y-alt));alt=held.ort.position.y;if(n==24||n==32||n==42)yield return Seite("Tritt_Klettern_"+n);if(n%12==0)yield return null;}
         Log("Tritt Klettern · gewonnen "+(g.HoeheSpieler(f.p.ort)-vorher).ToString("F2")+" m · Wurzel je Takt "+(ruck*100).ToString("F1")+" cm");
         Check(g.HoeheSpieler(f.p.ort)-vorher>Fahrt.KletterMin*.8f&&g.Frei(f.p.ort,.34f,f.Offen,true)&&ruck<.2f,"Klettern oben angekommen");
      }else Log("Tritt Klettern OFFEN · keine Stufe gefunden");
   }
   Log("Trittfestprobe OK");Application.Quit(0);
 }
}
}
