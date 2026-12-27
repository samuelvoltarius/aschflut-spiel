using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using static UnityEngine.Mathf;
namespace Aschflut {
// Feste Bilderserie für den Vergleich vor und nach einer Änderung an Licht, Material oder Shader.
// Gleicher Spielstand, gleiche Standorte, gleiche Uhrzeiten. Nichts wird gespeichert.
//   --grafikprobe [--orte markt,wald] [--lichter tag,nacht] [--takte 40]   (ohne --takte nur Bilder)
//   --film 20 [--filmwinkel 0,90] [--filmabstand 0]   statt der Bilder je Ort eine Fahrt mit 30 Bildern/s, Kamera wie im HDRP-Dorfplatz (21,6 auf 15,5 m, 1,8 m hoch, 44 Grad)
public partial class Ablauf {
 sealed class Bildstand {public string name;public Vector2 ort,ziel;public float neigung=.10f,zoom=4.2f,frei;public Action tun;public Vector3? auge;public Vector3 blick;}
 // Ein trockener Umlauf der Wetteruhr (Sekunde 340 bis 1200); Tagphase siehe TalfaunaTal.TagLaenge.
 static readonly (string name,float zeit,int wetter)[] bildLichter={("tag",630f,1),("abend",654f,1),("abend2",682f,1),("daemmerung",697f,1),("nacht",765f,1),("regen",630f,3),("schnee",630f,5)};
 IEnumerator Grafikprobe(){
   Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;
   var d=CultureInfo.InvariantCulture;
   string nurOrte=Arg("--orte"),nurLicht=Arg("--lichter");
   int takte=int.TryParse(Arg("--takte","0"),out int zahl)?Clamp(zahl,0,400):0;
   bool Will(string liste,string name)=>string.IsNullOrEmpty(liste)||Array.IndexOf(liste.Split(','),name)>=0;
   if(Will(nurOrte,"menue")){
     Foto("menue-titel",1440,900);
     Taufe(false);Rahmen(.016f,1440,900);yield return null;Foto("menue-wahl",1440,900);ZumTitel();
   }
   // Zeit für ein Bild ohne Parallelität: Zeichnen und auf die Grafikkarte warten. Das untere Viertel
   // ist am wenigsten von anderen Programmen auf derselben Karte gestört.
   var zeiten=new List<string>{"Bild,Unteres_Viertel_ms,Median_ms,davon_CPU_ms"};
   var ziel=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2,name="Grafikprobe"};
   var punkt=new Texture2D(1,1,TextureFormat.RGB24,false);
   void Messen(string name){
     if(takte==0)return;
     var bild=new List<double>();var cpu=new List<double>();
     var alt=cam.targetTexture;var aktiv=RenderTexture.active;cam.targetTexture=ziel;hain?.Sicht(cam);
     for(int i=-4;i<takte;i++){
       double a=Time.realtimeSinceStartupAsDouble;
       cam.Render();double b=Time.realtimeSinceStartupAsDouble;
       RenderTexture.active=ziel;punkt.ReadPixels(new Rect(0,0,1,1),0,0);
       if(i<0)continue;
       bild.Add((Time.realtimeSinceStartupAsDouble-a)*1000);cpu.Add((b-a)*1000);
     }
     cam.targetTexture=alt;RenderTexture.active=aktiv;bild.Sort();cpu.Sort();
     string z=string.Format(d,"{0},{1:F2},{2:F2},{3:F2}",name,bild[takte/4],bild[takte/2],cpu[takte/4]);
     zeiten.Add(z);Log("Bildzeit "+z);
   }
   // Offene Welt mit Schmiede, Markt, Wald, Teich und Höhle. Fester Kern, damit alles gleich liegt.
   if(nurOrte==null||Array.Exists(nurOrte.Split(','),o=>o!="menue"&&o!="kloster"&&o!="hafen")){
     var f=new Fahrt(0,0,2,6088227);f.s.modus=0;f.s.stil=0;Einschiffen(f);versteckt=true;yield return null;
     f.k.gegner.Clear();f.k.gefahr=0;
     var plan=new List<Bildstand>();
     Vector2 Karte(Vector3 p)=>new Vector2(p.x,-p.z);
     void Dazu(string name,Vector2 ort,Vector2 blick,float neigung=.10f,float zoom=4.2f,float frei=0)=>plan.Add(new Bildstand{name=name,ort=ort,ziel=blick,neigung=neigung,zoom=zoom,frei=frei});
     if(schmiedewacht?.SchmiedGestalt!=null){var s=Karte(schmiedewacht.SchmiedGestalt.ort.position);Dazu("schmiede",s+new Vector2(3.4f,4.6f),s,.12f);}
     var markt=f.MarktPosition(0);Dazu("markt",markt+new Vector2(10,12),markt,frei:7f);
     var zweiter=f.MarktPosition(1);Dazu("dorf",zweiter+new Vector2(9,9),zweiter,frei:3f);
     Dazu("wald",zweiter+new Vector2(4,-6),zweiter+new Vector2(-14,-24),frei:2.2f);Dazu("hain",new Vector2(38,-36),new Vector2(30,-52),frei:5f);
     var teich=new Vector2(76,64);Dazu("wasser",teich+new Vector2(8,7),teich+new Vector2(-6,-8),frei:3f);
     Dazu("ferne",new Vector2(-132,-72),new Vector2(0,-54),frei:17f);Dazu("fernblick",new Vector2(106,135),new Vector2(0,-54),frei:17f);
     var k=f.g.karst;
     if(k!=null)for(int nr=1;nr<4;nr+=2){var s=k.Stelle(nr);Dazu(nr==1?"hoehle-mund":"hoehle",s.Ort,s.Ort-new Vector2(Sin(s.Winkel),Cos(s.Winkel))*6,.1f);}
     // Feuer aus der Nähe und Zauber im eingefrorenen Augenblick. Nur Darstellung, keine Treffer.
     if(welt.satz.fires.Length>2)for(int nr=0;nr<3;nr+=2){
       var feuer=welt.satz.fires[nr];var q=Karte(feuer.Ort);var her=nr==0&&schmiedewacht?.SchmiedGestalt!=null?(Karte(schmiedewacht.SchmiedGestalt.ort.position)-q).normalized:new Vector2(.6f,.8f);if(nr==0)her=(her+.75f*new Vector2(her.y,-her.x)).normalized;
       var auge=feuer.Ort+new Vector3(her.x,.35f,-her.y)*(nr==0?2.6f:2.2f);
       plan.Add(new Bildstand{name=nr==0?"feuer-esse":"feuer-schale",ort=q+her*3,ziel=q,auge=auge,blick=feuer.Ort+Vector3.up*.25f});
     }
     // Ebener, freier Platz am zweiten Markt, damit Ringe und Flächen flach im Bild liegen.
     Vector2 platz=zweiter,vor=Vector2.up;float eben=1e9f;
     for(int a=0;a<24;a++)for(float w=6;w<27;w+=3){
       var o=zweiter+Fahrt.Richtung(a*PI/12)*w;float h=f.g.Hoehe(o),summe=0;
       for(int b=0;b<12;b++)for(float x=2.5f;x<8;x+=2.5f){var e=o+Fahrt.Richtung(b*PI/6)*x;summe+=Abs(f.g.Hoehe(e)-h)+(f.g.Breite(e)<.4f?1:0);}
       if(summe<eben){eben=summe;platz=o;vor=(zweiter-o).normalized;}
     }
     var quer=new Vector2(-vor.y,vor.x);
     void Impuls(string art,Vector2 p,int c,float r,float hoehe=0,Vector2 q=default,int id=1)=>funkeln.Hinzu(new Fahrt.Impuls{art=art,p=p,c=c,r=r,hoehe=hoehe,q=q,id=id},f.g);
     void Zauber(string name,Action tun)=>plan.Add(new Bildstand{name=name,ort=platz,ziel=platz+vor*8,tun=tun,
       auge=f.g.Szene(platz-vor*2.6f+quer*2.6f,2.9f),blick=f.g.Szene(platz+vor*3.6f,.7f)});
     Zauber("zauber-flug",()=>{
       int[] ton={Fahrt.Tons[0],Fahrt.Tons[1],0x5ca7ff};
       for(int j=0;j<3;j++){var o=platz+vor*(3.2f+j*.8f)+quer*(1.9f-1.9f*j);
         f.k.strahlen.Add(new Funke{ort=o,quelle=platz,richtung=(vor-quer*.75f).normalized,c=ton[j],tempo=18.9f,alter=.16f,ende=9,hoehe=1.35f,anfang=1.4f+f.g.Hoehe(o),flug=8,ziel=1.06f,pfeil=j==1});}
       Impuls("hit",platz+vor*3.4f+quer*2.6f,Fahrt.Tons[0],1,1.1f);});
     Zauber("zauber-blitz",()=>{Impuls("chain",platz+vor*1.4f-quer*2.4f,0x5ca7ff,1.2f,1.5f,platz+vor*4.6f);Impuls("chain",platz+vor*4.6f,0x5ca7ff,1.2f,1.2f,platz+vor*6.5f+quer*3,2);Impuls("hit",platz+vor*4.6f,0x5ca7ff,1,1.2f);});
     Zauber("zauber-frost",()=>Impuls("ice",platz+vor*3.6f,0x71eeff,3));
     Zauber("zauber-glut",()=>{Impuls("smash",platz+vor*3.6f,0xff671b,2.4f);f.k.warten.Add(new Ruf{art="meteor",ort=platz+vor*6.5f+quer*2.4f,nach=.12f,r=2.2f});});
     Zauber("zauber-nacht",()=>Impuls("dark",platz+vor*3.6f,0xbf69ff,3));
     Zauber("zauber-hieb",()=>Impuls("cleave",platz+vor*2.4f,0xffcd86,2.6f,1.2f,new Vector2(Fahrt.Winkel(vor),1.2f)));
     Zauber("zauber-gefahr",()=>{f.k.zeichen.Add(new Zeichen{form="circle",ort=platz+vor*3.4f-quer*1.6f,r=1.7f,zeit=.6f,dauer=1});
       f.k.zeichen.Add(new Zeichen{form="line",ort=platz+vor*2+quer*1.4f,winkel=Fahrt.Winkel(vor),lang=5,breit=.7f,zeit=.6f,dauer=1});});
     // Fußspuren: fünf Meter Lauf mit dem echten Gangtakt, dann von oben auf die Fährte.
     Zauber("spuren",()=>{
       f.p.ort=platz+vor*1.2f;f.p.winkel=Fahrt.Winkel(vor);f.p.schritt=0;f.p.langsam=false;
       for(int i=0;i<60;i++){f.p.ort+=vor*.085f;f.p.schritt+=1/30f;Bodentick(1/30f);}
       Log($"Fußspuren {bodenfeld?.Abdruecke} Abdrücke, davon Heldin {bodenfeld?.HeldKontakte}, Tiefe {bodenfeld?.Spurtiefe:F2}, Schneedecke {bodenfeld?.Schneedecke:F2}");});
     plan[plan.Count-1].auge=f.g.Szene(platz+vor*1.4f+quer*1.5f,1.7f);plan[plan.Count-1].blick=f.g.Szene(platz+vor*3.4f,.0f);
     foreach(var licht0 in bildLichter){
       if(!Will(nurLicht,licht0.name))continue;
       WetterZuruecksetzen();wetterModus=licht0.wetter;f.k.zeit=licht0.zeit-26;
       for(int i=0;i<=26;i++){f.k.zeit=licht0.zeit-26+i;VorDemSchritt();if(licht0.wetter==3)Bodentick(1f);}
       // Schnee braucht Zeit zum Liegenbleiben; die Tagesuhr bleibt dabei stehen.
       if(licht0.wetter==5)for(int i=0;i<240;i++)Bodentick(1f);
       foreach(var st in plan){
         if(!Will(nurOrte,st.name))continue;
         f.p.ort=st.name.StartsWith("hoehle")?st.ort:f.g.Nahe(st.frei>0?st.ort-(st.ziel-st.ort).normalized*4:st.ort,.35f,true,st.ort);f.Stopp();f.k.anker=f.g.Bezirk(f.p.ort);
         float yaw=Atan2(-(st.ziel-f.p.ort).x,-(st.ziel-f.p.ort).y);
         f.p.winkel=yaw+PI;StartKamera();spielWinkel=yaw;spielNeigung=st.neigung;spielZoom=st.zoom;f.k.zeit=licht0.zeit;
         VorDemSchritt();InsBild(.27f,true);Effekte(.016f);
         for(int i=0;i<10;i++){f.k.zeit+=1/30f;VorDemSchritt();InsBild(1/30f);Effekte(1/30f);yield return null;}
         if(float.TryParse(Arg("--film"),NumberStyles.Float,d,out float dauer)&&dauer>0){
           foreach(string wi in Arg("--filmwinkel","0").Split(',')){float.TryParse(wi,NumberStyles.Float,d,out float dreh);var hin=(st.ort-st.ziel).normalized;float cw=Cos(dreh*Deg2Rad),sw=Sin(dreh*Deg2Rad);hin=new Vector2(hin.x*cw-hin.y*sw,hin.x*sw+hin.y*cw);
           float.TryParse(Arg("--filmabstand","0"),NumberStyles.Float,d,out float fern);int zahlBilder=RoundToInt(dauer*30);
           for(int i=0;i<zahlBilder;i++){
             f.k.zeit+=1/30f;VorDemSchritt();InsBild(1/30f);float s=SmoothStep(0,1,i/420f);
             cam.transform.position=f.g.Szene(st.ziel+hin*(Lerp(21.6f,15.5f,s)+fern),1.8f);cam.transform.LookAt(f.g.Szene(st.ziel,2.1f));cam.fieldOfView=44;Effekte(1/30f);
             u.Anfang(1920,1080,true);Foto($"{st.name}-{licht0.name}-{wi}-f{i:0000}.jpg",1920,1080);yield return null;}}
           continue;}
         if(st.auge.HasValue){cam.transform.position=st.auge.Value;cam.transform.LookAt(st.blick);cam.fieldOfView=48;Effekte(.0001f);}
         if(st.tun!=null){st.tun();int n=st.name=="zauber-frost"||st.name=="zauber-glut"||st.name=="zauber-nacht"?12:6;for(int i=0;i<n;i++){f.k.zeit+=1/40f;Effekte(1/40f);}licht.Tick(f.k.zeit,held.ort.position);}
         // Freier Blick ohne Schulterkamera, damit kein Ast und keine Figur vor dem Motiv steht
         if(st.frei>0){var von=f.g.Szene(st.ort,st.frei);cam.transform.position=von;cam.transform.LookAt(f.g.Szene(st.ziel,st.frei>9?4f:1.3f));cam.fieldOfView=54;}
         u.Anfang(1440,900,true);Foto(st.name+"-"+licht0.name,1440,900);
         Messen(st.name+"-"+licht0.name);
         if(st.tun!=null){funkeln.Leeren();f.k.strahlen.Clear();f.k.warten.Clear();f.k.zeichen.Clear();}
         if(cam.transform.position.y<-900)Log("Standort unplausibel "+st.name);
       }
     }
     if(Will(nurOrte,"menue")){
       versteckt=false;Rahmen(.016f,1440,900);yield return null;Foto("menue-spiel",1440,900);
       foreach(string seite in new[]{"pause","sack","karte"}){fenster=seite;Rahmen(.016f,1440,900);yield return null;Rahmen(.016f,1440,900);yield return null;Foto("menue-"+seite,1440,900);}
       fenster="";
     }
     ZumTitel();yield return null;
   }
   for(int gebietNr=0;gebietNr<2;gebietNr++){
     string name=gebietNr==0?"kloster":"hafen";if(!Will(nurOrte,name))continue;
     var f=new Fahrt(0,0,gebietNr);Einschiffen(f);versteckt=true;yield return null;
     f.k.gegner.Clear();f.k.gefahr=0;f.k.zeit=700;f.s.uebersicht=false;
     StartKamera();spielNeigung=.13f;VorDemSchritt();InsBild(.27f,true);Effekte(.016f);
     for(int i=0;i<10;i++){f.k.zeit+=1/30f;VorDemSchritt();InsBild(1/30f);Effekte(1/30f);yield return null;}
     u.Anfang(1440,900,true);Foto(name,1440,900);Messen(name);
     ZumTitel();yield return null;
   }
   File.WriteAllLines(Path.Combine(report,"Bildzeiten.csv"),zeiten);
   Destroy(ziel);Destroy(punkt);Log("Grafikprobe OK");Application.Quit(0);
 }
}
}
