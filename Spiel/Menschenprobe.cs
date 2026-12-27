using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --menschenprobe: dieselben Szenen für Heldin, Held, Nachbar und Wirt bei fester Kamera (O44).
//   --wer heldin,held,nachbar,wirt   welche Personen
//   --film                           zusätzlich eine JPG-Folge je Szene (24 Bilder je Sekunde)
//   --szenen flut                    reden, Wasser bemerken, erschrecken, rufen, rennen, waten
//   --szenen formen                  jeden Gesichtskanal einzeln (nur Heldin und Alte)
//   --wer alte                       ältere Dorfbewohnerin
//   --ganz                           Reden als Ganzkörperansicht
//   --szenen stehen,gehen,reden,nah nur diese Szenen
//   --neukoerper ORDNER              Netz von figurenbau an das lebende Skelett hängen
//   --kleid wildhueter               Klassenkleidung am neuen Körper (Klassenkleid), --kleidquelle ORDNER ohne Unity-Bau; --szenen kleid: Bilder und Bildzeit
//   --messung                        Bildzeit mit und ohne die neue Schicht, abwechselnd im selben Lauf
//   --nurmessung                     keine Bilder, nur Rechenzeit je Person
// Ohne den Schalter --ohne-leben gilt die neue Körper- und Gesichtsschicht.
public partial class Ablauf {
 const float MenschTakt=1/24f;
 IEnumerator Menschenprobe(){
  Bereit();ton.stumm=true;var de=CultureInfo.InvariantCulture;if(Arg("--szenen","")=="arbeit"){yield return MenschArbeit();yield break;}
  foreach(string wer in Arg("--wer","heldin,held,nachbar,wirt").Split(',')){
   var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;
   if(wer=="held")f.s.figurenId=Reisegesicht.Id(3);
   Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);versteckt=true;InsBild(.016f,true);
   for(int i=0;i<4;i++)yield return null;
   if(!MenschPlatz(f,out var mitte,out float kurs)){Log("ABWEICHUNG | MENSCH | kein freier Platz");Application.Quit(2);yield break;}
   var vor=Fahrt.Richtung(kurs);var quer=new Vector2(-vor.y,vor.x);   // vor zeigt zur Kamera
   Leben.Kamera=cam;cam.enabled=false;
   bool eigen=wer=="heldin"||wer=="held";Gestalt g=null;Berufstracht tracht=null;Altfrau alte=null;float zeit=20;Vector2 ort=mitte;float blick=kurs;
   if(wer=="alte"){g=GastImSpiel(3);alte=new Altfrau(g);g.Zeige(true);f.p.ort=mitte+vor*30;InsBild(.016f,true);}
   else if(!eigen){g=GastImSpiel(3);tracht=Berufstracht.Versuche(g,wer=="wirt"?Berufstracht.Wirt:Berufstracht.Nachbar);Check(tracht!=null,"Tracht "+wer);g.Zeige(true);f.p.ort=mitte+vor*30;InsBild(.016f,true);}
   Neukoerper neu=null;if(g!=null&&Arg("--neukoerper","")!=""){neu=new Neukoerper(g.kopf.hof.r,g.ort,Arg("--neukoerper",""));Log($"MENSCH | {wer} | neuer Körper {neu.Dreiecke} Dreiecke, {neu.Formen} Formen verbunden, {neu.Masse}, fehlt: {(neu.Fehlend==""?"nichts":neu.Fehlend)}");}
   Klassenkleid kleid=neu==null?null:KleidAnziehen(neu,g);
   bool bereit=false;void Ruhe(){f.k.gegner.Clear();f.k.gefahr=bereit?1:0;f.p.hueter=1;}
   void Person(float dt,string verb){
    zeit+=dt;
    if(eigen){Ruhe();if(verb=="idle")f.k.zeit+=dt;InsBild(dt);}
    else{g.ort.SetPositionAndRotation(f.g.Szene(ort),Quaternion.Euler(0,-blick*Rad2Deg,0));Gastwetter(g);g.Spiele(verb,zeit,dt);tracht?.Nachpose(false,false);neu?.Tick(dt);kleid?.Tick(cam,dt);}
   }
   if(eigen){f.Stopp();f.p.ort=mitte;f.p.winkel=f.p.richtung=kurs;InsBild(.016f,true);}
   Vector3 Kopf()=>eigen?held.rig.Kopf:g.kopf.hof.r.Kopf;
   if(hain!=null){hain.ArbeitsplatzFreistellen(mitte,2.6f);for(int i=1;i<4;i++)hain.ArbeitsplatzFreistellen(mitte+vor*(i*2.4f),2.2f);}
   var fuss=f.g.Szene(mitte);for(int i=0;i<20;i++)Person(MenschTakt,"idle");
   float hoch=Kopf().y-fuss.y;var kopfFest=Kopf();var zurKamera=new Vector3(vor.x,0,-vor.y);
   Log($"MENSCH | {wer} | Kopfhöhe {hoch.ToString("F2",de)} m | Platz {mitte}");
   var uhr=new System.Diagnostics.Stopwatch();double ms=0;int bilder=0;
   // Kamera je Szene genau einmal setzen, danach bewegt sich nur noch die Person.
   void Kamera(Vector3 ziel,float seite,float weite,float hub,float winkel){
    cam.fieldOfView=winkel;cam.nearClipPlane=.05f;var d=Quaternion.Euler(0,seite,0)*zurKamera;
    cam.transform.position=ziel+d*weite+Vector3.up*hub;cam.transform.LookAt(ziel);spiegel?.Tick();
   }
   IEnumerator Szene(string name,float dauer,string verb,Action<int> vorBild,params float[] stand){
    if(!Will(name))yield break;int n=RoundToInt(dauer/MenschTakt);var fest=new HashSet<int>();foreach(float s in stand)fest.Add(RoundToInt(s/MenschTakt));
    string ordner=Path.Combine(report,"film",wer+"-"+name);if(Flag("--film"))Directory.CreateDirectory(ordner);
    var lage=cam.transform.position;var dreh=cam.transform.rotation;float fov=cam.fieldOfView;
    for(int i=0;i<n;i++){
     vorBild?.Invoke(i);uhr.Restart();Person(MenschTakt,verb);uhr.Stop();ms+=uhr.Elapsed.TotalMilliseconds;bilder++;
     // Die Haut folgt den Knochen erst im nächsten Bild. Sofort fotografiert, hinge die Hand der Waffe nach.
     if(!Flag("--nurmessung")&&(Flag("--film")||fest.Contains(i)))yield return null;
     cam.transform.SetPositionAndRotation(lage,dreh);cam.fieldOfView=fov;
     if(!Flag("--nurmessung")){
      if(Flag("--film"))MenschBild(Path.Combine(ordner,i.ToString("D4")+".jpg"),720,900);
      if(fest.Contains(i))Foto(wer+"-"+name+"-"+(i*MenschTakt).ToString("0.0",de),720,900);
     }
     if(i%4==3||Flag("--film"))yield return null;
    }
   }
   float Teil(float s)=>s;bool Will(string n)=>Array.IndexOf(Arg("--szenen","stehen,gehen,reden,nah").Split(','),n)>=0;
   float m=hoch/1.62f;   // Maßstab der Figur
   Kamera(fuss+Vector3.up*hoch*.54f,24,5.1f*m,.1f*m,25);
   if(Flag("--messung")){
    // Je Block 12 Bilder, der Zustand wechselt. Verglichen wird der Median, damit fremde Last nicht nur eine Seite trifft.
    var zeiten=new[]{new List<double>(),new List<double>()};var probeziel=new RenderTexture(1920,1080,24);var eins=new Texture2D(1,1,TextureFormat.RGB24,false);
    for(int i=0;i<720;i++){
     Leben.Pause=i/12%2==1;uhr.Restart();Person(MenschTakt,"idle");cam.transform.SetPositionAndRotation(cam.transform.position,cam.transform.rotation);
     cam.targetTexture=probeziel;cam.Render();RenderTexture.active=probeziel;eins.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=null;cam.targetTexture=null;uhr.Stop();
     if(i>=48&&i%12>2)zeiten[Leben.Pause?1:0].Add(uhr.Elapsed.TotalMilliseconds);if(i%12==11)yield return null;
    }
    Leben.Pause=false;foreach(var l in zeiten)l.Sort();
    string Z(List<double> l)=>$"Median {l[l.Count/2].ToString("F2",de)} ms, 90 % unter {l[l.Count*9/10].ToString("F2",de)} ms, {l.Count} Bilder";
    Log($"MENSCH | {wer} | Bildzeit mit {Z(zeiten[0])} | ohne {Z(zeiten[1])}");
    Log($"MENSCH | {wer} | neue Schicht {(Leben.Ticks*1000.0/System.Diagnostics.Stopwatch.Frequency/Max(1,Leben.Aufrufe)).ToString("F3",de)} ms je Aufruf");
    Leben.Ticks=Leben.Aufrufe=0;kleid?.Dispose();neu?.Dispose();tracht?.Dispose();alte?.Dispose();g?.Dispose();continue;
   }
   if(Will("formen")&&(eigen||alte!=null)){
    var rig=eigen?held.rig:g.kopf.hof.r;kopfFest=Kopf();Kamera(kopfFest+Vector3.up*.02f*m,12,1.45f*m,0,17);var lg=cam.transform.position;var dr=cam.transform.rotation;
    for(int i=-1;i<20;i++){Leben.Kanalprobe=i;for(int k=0;k<3;k++){Person(.0001f,"idle");yield return null;}cam.transform.SetPositionAndRotation(lg,dr);cam.fieldOfView=17;Foto(wer+"-form-"+(i+1).ToString("D2"),420,520);}
    Leben.Kanalprobe=-2;Kamera(fuss+Vector3.up*hoch*.54f,24,5.1f*m,.1f*m,25);
   }
   yield return Szene("stehen",Teil(9),"idle",null,.5f,4,8.5f);
   // --szenen stand: 24 s Ruhe, seitlicher Abstand von Füßen und Knien, Becken, Standbein (O126)
   if(Will("stand")){
    Kamera(fuss+Vector3.up*hoch*.52f,8,5.4f*m,.1f*m,25);var sr=eigen?held.rig:g.kopf.hof.r;var fb=new List<float>();var kb=new List<float>();var bk=new List<float>();
    yield return Szene("stand",24,"idle",i=>{if(i<48)return;fb.Add(Abs(sr.Lokal("foot_l").x-sr.Lokal("foot_r").x));kb.Add(Abs(sr.Lokal("calf_l").x-sr.Lokal("calf_r").x));var d=sr.Lokal("thigh_r")-sr.Lokal("thigh_l");bk.Add(Abs(Atan2(d.y,d.x))*Rad2Deg);},3,8,13,18,23);
    fb.Sort();kb.Sort();bk.Sort();if(fb.Count>0)Log(string.Format(de,"MENSCH | {0} | Stand | Fuß {1:F3} bis {2:F3}, Mitte {3:F3} | Knie Mitte {4:F3} | Becken Mitte {5:F1} größte {6:F1} Grad | Soll {7:F3} m",wer,fb[0],fb[fb.Count-1],fb[fb.Count/2],kb[kb.Count/2],bk[bk.Count/2],bk[bk.Count-1],sr.leben?.Standbreite??-1));
   }
   if(wer=="heldin"&&Will("stehen")){var was=RockFehler(held,out var lage);Log($"{(was==null?"MENSCH":"ABWEICHUNG | MENSCH")} | heldin | Rock {lage}{(was==null?"":" | "+was)}");}
   if(!eigen&&(Will("hammer")||Will("hammerseite")||Will("hammerlauf"))){
    var hr=g.kopf.hof.r;var muster=new Hammermuster(hr,Arg("--hammer",""),Arg("--glocke",""));const float tempo=.4f;
    float S(int i,float u)=>Hammermuster.Bild(i,u)/tempo;
    foreach(var (name,seite) in new[]{("hammer",35f),("hammerseite",-48f)}){
     if(!Will(name))continue;muster.Tick(0);Kamera(fuss+Vector3.up*hoch*.50f+zurKamera*.25f,seite,5.9f*m,.15f*m,25);
     yield return Szene(name,Hammermuster.Dauer/tempo,"idle",i=>muster.Tick(i*MenschTakt*tempo),0,S(0,.46f),S(0,1),S(1,1),S(2,.77f),S(2,1),S(3,.8f),S(3,1),S(4,1),S(5,.5f),S(5,1),S(8,.6f),S(8,1),24.5f);
     Log($"MENSCH | {wer} | {name} | Mittelfingergelenk höchstens {muster.Abweichung*100:F1} cm von der Stielachse (geplant 4,6)");
    }
    // Lauf mit dem Hammer auf dem Rücken, quer durchs Bild.
    if(Will("hammerlauf")){
     muster.Verstaut();var ab=mitte-quer*2.2f*m;blick=Fahrt.Winkel(quer);ort=ab;for(int i=0;i<20;i++)Person(MenschTakt,"run");
     Kamera(fuss+Vector3.up*hoch*.52f,0,6.6f*m,.15f*m,25);yield return Szene("hammerlauf",3f,"run",i=>ort=ab+quer*(i*MenschTakt*1.5f*m),.6f,1.2f,1.8f);
     ort=mitte;blick=kurs;
    }
    muster.Dispose();Kamera(fuss+Vector3.up*hoch*.54f,24,5.1f*m,.1f*m,25);
   }
   // Schöpfstab des Flutrufers und Speer des Wildhüters.
   foreach(string waffe in new[]{"stab","speer"})if(!eigen&&(Will(waffe)||Will(waffe+"seite"))){
    var muster=new Stangenmuster(g.kopf.hof.r,Arg("--"+waffe,""),waffe=="speer");const float tempo=.4f;var zeiten=new float[11];
    for(int i=0;i<zeiten.Length;i++)zeiten[i]=muster.Bild(i/2%(waffe=="speer"?5:8),i%2==0?.5f:1)/tempo;Array.Sort(zeiten);
    foreach(var (name,seite) in new[]{(waffe,35f),(waffe+"seite",-48f)}){
     if(!Will(name))continue;muster.Tick(0);Kamera(fuss+Vector3.up*hoch*.55f+zurKamera*.25f,seite,6.8f*m,.15f*m,25);
     yield return Szene(name,muster.Dauer/tempo,"idle",i=>muster.Tick(i*MenschTakt*tempo),zeiten);
     Log($"MENSCH | {wer} | {name} | Mittelfingergelenk höchstens {muster.Abweichung*100:F1} cm von der Stangenachse");
    }
    muster.Dispose();Kamera(fuss+Vector3.up*hoch*.54f,24,5.1f*m,.1f*m,25);
   }
   if(kleid!=null&&Will("kleid"))yield return Kleidszene(kleid,neu,g,fuss,zurKamera,quer,mitte,kurs,hoch,m,Person,(o,b)=>{ort=o;blick=b;});
   if(Will("dorf"))yield return MenschDorf(f,wer,eigen,g,Person,(o,k)=>{if(eigen){f.p.ort=o;f.p.winkel=f.p.richtung=k;}else{ort=o;blick=k;}},eigen?held.rig:g.kopf.hof.r);
   foreach(string flutart in new[]{"flut","flutnah"})if(Will(flutart))yield return MenschFlut(flutart=="flutnah",f,wer,eigen,g,mitte,vor,quer,m,hoch,Person,(o,b)=>{if(eigen){f.p.ort=o;f.p.winkel=f.p.richtung=b;}else{ort=o;blick=b;}},eigen?held.rig:g.kopf.hof.r);
   // Gehen: von rechts ins Bild, durch die Mitte, links anhalten.
   Kamera(fuss+Vector3.up*hoch*.52f,0,6.6f*m,.15f*m,23);
   var start=mitte-quer*1.75f*m;float ging=0;int anzahl=0;
   if(eigen){f.p.ort=start;f.p.winkel=f.p.richtung=Fahrt.Winkel(quer);InsBild(.016f,true);}else{ort=start;blick=Fahrt.Winkel(quer);}
   for(int i=0;i<12;i++){Person(MenschTakt,"idle");if(i>8)yield return null;}
   var weg=start;
   Kamera(fuss+Vector3.up*hoch*.52f,0,6.6f*m,.15f*m,23);
   if(Will("gehen"))yield return MenschGang(()=>anzahl++);
   IEnumerator MenschGang(Action zaehl){
    int n=RoundToInt(4.6f/MenschTakt);string ordner=Path.Combine(report,"film",wer+"-gehen");if(Flag("--film"))Directory.CreateDirectory(ordner);
    var lage=cam.transform.position;var dreh=cam.transform.rotation;float fov=cam.fieldOfView;
    for(int i=0;i<n;i++){
     zaehl();float s=i*MenschTakt;bool geht=s>.6f&&ging<3.5f*m;uhr.Restart();
     if(eigen){Ruhe();var a=f.p.ort;f.Reisetick(MenschTakt,geht?quer:default,true,false,false,f.p.ort,0);ging+=Vector2.Distance(a,f.p.ort);InsBild(MenschTakt);}
     else{if(geht){float v=1.25f*MenschTakt;ort+=quer*v;ging+=v;}Person(MenschTakt,geht?"move":"idle");}
     uhr.Stop();ms+=uhr.Elapsed.TotalMilliseconds;bilder++;
     cam.transform.SetPositionAndRotation(lage,dreh);cam.fieldOfView=fov;
     if(!Flag("--nurmessung")){
      if(Flag("--film"))MenschBild(Path.Combine(ordner,i.ToString("D4")+".jpg"),1280,720);
      if(i==RoundToInt(.9f/MenschTakt)||i==RoundToInt(1.6f/MenschTakt)||i==RoundToInt(2.1f/MenschTakt)||i==n-4)Foto(wer+"-gehen-"+s.ToString("0.0",de),1280,720);
     }
     if(i%4==3||Flag("--film"))yield return null;
    }
   }
   // Waffe in der Hand: ganze Figur und beide Seiten der Waffenhand, je Waffenart.
   if(eigen&&Will("griff")){
    f.Stopp();f.p.ort=mitte;f.p.winkel=f.p.richtung=kurs;InsBild(.016f,true);int stilVorher=f.s.stil;bereit=true;
    for(int stil=0;stil<3;stil++){
     f.s.stil=stil;for(int i=0;i<60;i++){Person(MenschTakt,"idle");if(i>50)yield return null;}
     Kamera(fuss+Vector3.up*hoch*.54f,14,5.1f*m,.1f*m,25);Foto("griff-"+stil+"-ganz",720,900);
     foreach(int seite in new[]{0,1}){var h=held.rig.Welt(seite==0?"hand_r":"hand_l");foreach(int blickseite in new[]{-60,20,100}){Kamera(h,blickseite,1.1f*m,.12f*m,17);Foto($"griff-{stil}-{(seite==0?"r":"l")}-{(blickseite+60)/80}",600,600);}}
    }
    bereit=false;f.s.stil=stilVorher;for(int i=0;i<90;i++)Person(MenschTakt,"idle");yield return null;
   }
   // Zurück auf den Platz: Reden halbnah, danach Zuhören in Großaufnahme.
   if(eigen){f.p.ort=mitte;f.p.winkel=f.p.richtung=kurs;InsBild(.016f,true);}else{ort=mitte;blick=kurs;}
   for(int i=0;i<24;i++){Person(MenschTakt,"idle");if(i>19)yield return null;}
   MenschRede(eigen?held.rig:g.kopf.hof.r,1,fuss+zurKamera*3+Vector3.up*hoch);
   kopfFest=Kopf();
   if(Flag("--ganz"))Kamera(fuss+Vector3.up*hoch*.54f,14,5.1f*m,.1f*m,25);else Kamera(kopfFest-Vector3.up*.2f*m,14,2.9f*m,.05f*m,22);
   yield return Szene("reden",Teil(6),"idle",null,1.2f,2.6f,4);
   MenschRede(eigen?held.rig:g.kopf.hof.r,2,fuss+zurKamera*3+Vector3.up*hoch);
   kopfFest=Kopf();
   Kamera(kopfFest+Vector3.up*.02f*m,10,1.55f*m,.0f,23);
   yield return Szene("nah",Teil(7.5f),"idle",null,1,2.5f,5,7);
   MenschRede(eigen?held.rig:g.kopf.hof.r,0,default);
   // O130: summen, pfeifen, singen, je 4 s, nach einer Übungsmelodie ohne Ton (Schlag, Stufe, Pause).
   if(Will("singen")||Will("singenganz")){
    var l=(eigen?held.rig:g.kopf.hof.r).leben;int[] weise={0,2,4,2,5,4,2,-9,0,2,4,7,5,4,2,-9};kopfFest=Kopf();
    void Lied(int i){float s=i*MenschTakt,schlag=s*1.55f;int a=Min(2,(int)(s/4))+1,n=(int)(schlag*1.5f)%weise.Length;float teil=Repeat(schlag*1.5f,1);l.gesang=a;l.gesangTakt=schlag;l.gesangLaut=weise[n]<-5?0:.55f+.45f*(1-teil);if(weise[n]>-5)l.gesangTon=weise[n]/3.5f-1;}
    Kamera(kopfFest+Vector3.up*.0f*m,10,1.75f*m,.0f,22);yield return Szene("singen",12,"idle",Lied,1,2.5f,5,7,9,10.5f);
    Kamera(fuss+Vector3.up*hoch*.54f,14,5.1f*m,.1f*m,25);yield return Szene("singenganz",12,"idle",Lied,2,6,10);l.gesang=0;
   }
   Log($"MENSCH | {wer} | Pose {(ms/Max(1,bilder)).ToString("F3",de)} ms je Bild über {bilder} Bilder");
   if(Leben.Aufrufe>0)Log($"MENSCH | {wer} | davon neue Schicht {(Leben.Ticks*1000.0/System.Diagnostics.Stopwatch.Frequency/Leben.Aufrufe).ToString("F3",de)} ms je Aufruf, {Leben.Aufrufe} Aufrufe");Leben.Ticks=Leben.Aufrufe=0;
   {var rig=eigen?held.rig:g.kopf.hof.r;var mk=new Muskelspiel();var u=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<2000;i++)mk.Tick(rig,MenschTakt,.5f);u.Stop();Log($"MENSCH | {wer} | Muskelwerte {u.Elapsed.TotalMilliseconds/2000:F4} ms je Aufruf; im Lauf: {Muskelspiel.Kosten}");}
   kleid?.Dispose();neu?.Dispose();tracht?.Dispose();alte?.Dispose();g?.Dispose();
  }
  Log("MENSCH | fertig");Application.Quit(0);
 }
 // Ein durchgehender Ablauf mit Drehbuch. Der Ort kommt aus der Szene, die Bewegung aus Leben.
 IEnumerator MenschFlut(bool nah,Fahrt f,string wer,bool eigen,Gestalt g,Vector2 mitte,Vector2 vor,Vector2 quer,float m,float hoch,Action<float,string> person,Action<Vector2,float> stelle,Skelett rig){
  var l=rig.leben;if(l==null)yield break;var de=CultureInfo.InvariantCulture;string ordner=Path.Combine(report,"film",wer+(nah?"-flutnah":"-flut"));if(!MenschFeld(f,out mitte,out vor,out quer)){Log("ABWEICHUNG | MENSCH | kein Feld für die Flut");yield break;}Log($"MENSCH | Feld {mitte}");if(Flag("--film"))Directory.CreateDirectory(ordner);
  // Das Wasser kommt von links hinten. Die Person steht links und flieht quer durchs Bild nach rechts.
  Vector2 start=mitte,ort=start;var gefahr=f.g.Szene(start-quer*5+vor*-1.2f)+Vector3.up*.4f;float boden=f.g.Szene(mitte).y;
  float kursKamera=Fahrt.Winkel(vor+quer*.25f),kursFlucht=Fahrt.Winkel(quer+vor*.12f),kurs=kursKamera,tempo=0;var flaeche=GameObject.CreatePrimitive(PrimitiveType.Quad);Destroy(flaeche.GetComponent<Collider>());
  var nass=new Material(Resources.Load<Shader>("Shader/Karstwasser"));nass.SetColor("_Color",new Color(.10f,.17f,.19f,.72f));flaeche.GetComponent<Renderer>().sharedMaterial=nass;flaeche.layer=28;
  flaeche.transform.SetPositionAndRotation(new Vector3(f.g.Szene(mitte).x,boden-.1f,f.g.Szene(mitte).z),Quaternion.Euler(90,0,0));flaeche.transform.localScale=Vector3.one*26;
  if(hain!=null)for(int i=-1;i<7;i++)for(int k=0;k<4;k++)hain.ArbeitsplatzFreistellen(mitte+quer*(i*1.8f)+vor*(k*2.2f),2.4f);
  var fuss=f.g.Szene(mitte);var zur=new Vector3(vor.x,0,-vor.y);var auge=fuss+zur*(nah?3.4f:7.2f)+Vector3.up*(nah?hoch:1.5f);Vector3 blickpunkt=f.g.Szene(start)+Vector3.up*hoch*.56f;
  stabInHand=eigen;stelle(start,kurs);l.rede=1;l.partner=fuss+zur*4+Vector3.up*hoch;for(int i=0;i<40;i++){person(MenschTakt,"idle");if(i>30)yield return null;}
  var spritzer=new Watspur();var tropfen2=new Niederschlag();var klar=new Wetter();
  Menschenausfuhr ausfuhr=null;var platz=Matrix4x4.TRS(f.g.Szene(start),Quaternion.LookRotation(-zur,Vector3.up),Vector3.one).inverse;
  if(Flag("--ausfuhr")&&!nah){
   // Zur Person gehört, was an ihr hängt oder dicht bei ihr mitläuft (Hut, Stab, Bart).
   var hier=f.g.Szene(ort)+Vector3.up*hoch*.5f;var alle=new List<Renderer>();foreach(var x in FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(x.enabled&&x.gameObject!=flaeche&&(g!=null&&x.transform.IsChildOf(g.ort)||eigen&&x.transform.IsChildOf(held.ort)||x.bounds.size.magnitude<3.2f*m&&(x.bounds.center-hier).magnitude<.95f*m&&!x.isPartOfStaticBatch))alle.Add(x);
   int Marke(Mesh z){int q=17;var p=z.vertices;for(int i=0;i<p.Length;i+=7)q=unchecked(q*31+p[i].GetHashCode());return q;}Mesh Von(Renderer x)=>x is SkinnedMeshRenderer y?y.sharedMesh:x.TryGetComponent<MeshFilter>(out var z)?z.sharedMesh:null;
   var vorher=new Dictionary<Mesh,int>();foreach(var x in alle){var z=Von(x);if(z&&z.isReadable)vorher[z]=Marke(z);}for(int i=0;i<6;i++){person(MenschTakt,"idle");yield return null;}
   ausfuhr=new Menschenausfuhr(Path.Combine(report,"ausfuhr",wer),g!=null?g.ort:held.ort,alle,z=>vorher.TryGetValue(z,out int q)&&q!=Marke(z),MenschTakt);
  }
  bool erschrak=false;int n=RoundToInt((nah?5.2f:11)/MenschTakt);string spur="t;ort;tempo;tiefe;angst;blickX;blickY\n";
  for(int i=0;i<n;i++){
   if(rig.leben!=null&&rig.leben!=l){Log($"ABWEICHUNG | MENSCH | {wer} | neue Regung bei {(i*MenschTakt).ToString("F2",de)} s");rig.leben.partner=l.partner;l=rig.leben;}
   float s=i*MenschTakt,tiefe=s<2.2f?0:.62f*SmoothStep(0,1,(s-2.2f)/6.5f);
   l.wasser=Max(0,tiefe-Max(0,f.g.Szene(ort).y-boden));flaeche.transform.position=new Vector3(flaeche.transform.position.x,boden+(tiefe>0?tiefe:-.3f),flaeche.transform.position.z);
   if(!erschrak&&s>=2.6f){erschrak=true;l.rede=0;l.partner=null;l.Erschrick(gefahr);}
   l.rede=s<2.6f?1:s>3.6f&&s<5.1f?3:0;bool rennt=s>5.0f;l.flucht=rennt?1:0;
   // Erst dreht der Körper halb zur Gefahr, dann schnell in Laufrichtung.
   float ziel=s<2.9f?kursKamera:s<4.9f?Fahrt.Winkel(vor*.75f-quer*.65f):kursFlucht;kurs+=Mathf.DeltaAngle(kurs*Rad2Deg,ziel*Rad2Deg)*Deg2Rad*(1-Exp(-MenschTakt*(s<4.9f?3.2f:7)));
   float soll=rennt?(wer=="alte"?2.05f:wer=="nachbar"?3.2f:3.5f)*l.Wassertempo:0;tempo=MoveTowards(tempo,soll,MenschTakt*(soll>tempo?5.5f:4));ort+=quer*(tempo*MenschTakt);
   string gang=tempo>.15f||rennt?(l.wasser<.30f&&tempo>1.7f?"run":"move"):"idle";
   if(eigen){f.p.tempo=gang=="idle"?0:Clamp(tempo/3.5f,.36f,1);f.p.langsam=gang!="run";f.p.schritt=gang=="run"?l.Laufzeit:l.Gangzeit;}
   stelle(ort,kurs);person(MenschTakt,gang);
   spur+=$"{s.ToString("F2",de)};{Vector2.Dot(ort-start,quer).ToString("F2",de)};{tempo.ToString("F2",de)};{l.wasser.ToString("F2",de)};{l.Angst.ToString("F2",de)};{l.BlickX.ToString("F1",de)};{l.BlickY.ToString("F1",de)}\n";
   var hin=nah?rig.Kopf+Vector3.down*.05f:f.g.Szene(ort)+Vector3.up*hoch*.53f;blickpunkt=Vector3.Lerp(blickpunkt,hin,1-Exp(-MenschTakt*(nah?5:4.5f)));
   var kam=auge+Vector3.Project(blickpunkt-fuss,new Vector3(quer.x,0,-quer.y))*(nah?0:.92f);cam.nearClipPlane=.05f;cam.transform.position=kam;cam.transform.LookAt(blickpunkt);cam.fieldOfView=nah?13:20;
   spritzer.Tick(rig,tropfen2,flaeche.transform.position.y,MenschTakt,wer=="alte"?.16f:0);tropfen2.Wasserbild(cam,MenschTakt,flaeche.transform.position.y,klar,f.g.Szene(ort));
   ausfuhr?.Bildschritt(platz,l.wasser,l.Angst);
   // Haut wird nur einmal je Spielbild gerechnet, darum beim Film je Aufnahme ein Spielbild.
   if(Flag("--film"))MenschBild(Path.Combine(ordner,i.ToString("D4")+".jpg"),1280,720);
   if(i%4==3||Flag("--film"))yield return null;
  }
  File.WriteAllText(Path.Combine(report,wer+(nah?"-flutnah.csv":"-flut.csv")),spur);Destroy(flaeche);Destroy(nass);tropfen2.Dispose();ausfuhr?.Dispose();stabInHand=false;l.gefahr=null;l.flucht=l.wasser=0;l.rede=0;
 }
 // 0 frei, 1 redet, 2 hört zu. Der alte Stand kennt keinen Unterschied.
 void MenschRede(Skelett r,int art,Vector3 partner){if(r.leben==null)return;r.leben.rede=art;if(art>0)r.leben.partner=partner;else r.leben.partner=null;}
 Texture2D menschFlaeche;
 void MenschBild(string datei,int w,int h){
  var ziel=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,2);var war=RenderTexture.active;var alt=cam.targetTexture;
  try{
   cam.targetTexture=ziel;cam.Render();RenderTexture.active=ziel;if(!menschFlaeche||menschFlaeche.width!=w||menschFlaeche.height!=h)menschFlaeche=new Texture2D(w,h,TextureFormat.RGB24,false,false);
   menschFlaeche.ReadPixels(new Rect(0,0,w,h),0,0);menschFlaeche.Apply();File.WriteAllBytes(datei,menschFlaeche.EncodeToJPG(90));
  }finally{cam.targetTexture=alt;RenderTexture.active=war;RenderTexture.ReleaseTemporary(ziel);}
 }
 // Freie Fläche für die Flucht: 12 m Weg nach rechts im Bild, 9 m Platz zur Kamera.
 bool MenschFeld(Fahrt f,out Vector2 mitte,out Vector2 vor,out Vector2 quer){
  mitte=vor=quer=default;float best=float.MaxValue;var a=f.g.altar.P;
  for(int i=0;i<2600;i++){
   float r=8+1.3f*Sqrt(i),w=i*2.39996f;var q=a+Fahrt.Richtung(w)*r;if(!f.g.Frei(q,.8f,f.Offen))continue;float h=f.g.Hoehe(q);
   for(int k=0;k<8;k++){
    var v=Fahrt.Richtung(k*PI/4);var s=new Vector2(v.y,-v.x);if(Vector3.Dot(Vector3.Cross(Vector3.up,-new Vector3(v.x,0,-v.y)),new Vector3(s.x,0,-s.y))<0)s=-s;float schief=0;bool gut=true;
    for(int x=-3;x<=12&&gut;x+=1)for(int z=-1;z<=9&&gut;z+=2){var o=q+s*x+v*z;gut=f.g.Frei(o,.7f,f.Offen);schief=Max(schief,Abs(f.g.Hoehe(o)-h)*(z<=1?1:.4f));}
    if(!gut)continue;float wert=schief+r*.004f;if(wert<best){best=wert;mitte=q;vor=v;quer=s;}
   }
  }
  return best<float.MaxValue;
 }
 // Ebener, freier Platz nahe dem Dorf: Person, Gehstrecke quer dazu und Blickachse zur Kamera.
 bool MenschPlatz(Fahrt f,out Vector2 mitte,out float kurs){
  mitte=default;kurs=0;float best=float.MaxValue;var a=f.g.altar.P;
  for(int i=0;i<900;i++){
   float r=3+1.1f*Sqrt(i),w=i*2.39996f;var q=a+Fahrt.Richtung(w)*r;if(!f.g.Frei(q,1f,f.Offen))continue;float h=f.g.Hoehe(q);
   for(int k=0;k<8;k++){
    float yaw=k*PI/4;var v=Fahrt.Richtung(yaw);var s=new Vector2(-v.y,v.x);float schief=0;bool gut=true;
    for(int j=1;j<=9&&gut;j++){gut=f.g.Frei(q+v*j,.6f,f.Offen);schief=Max(schief,Abs(f.g.Hoehe(q+v*j)-h)*.5f);}
    for(int j=-6;j<=6&&gut;j++){gut=f.g.Frei(q+s*j*.5f,.5f,f.Offen);schief=Max(schief,Abs(f.g.Hoehe(q+s*j*.5f)-h));}
    if(!gut)continue;float wert=schief+r*.004f;if(wert<best){best=wert;mitte=q;kurs=yaw;}
   }
  }
  return best<float.MaxValue;
 }
}
}
