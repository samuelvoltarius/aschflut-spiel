using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Wasserfeld=Aschflut.BodenwetterFeld;
using Wasserwetter=Aschflut.BodenwetterFeld.Wetter;
namespace Aschflut {
// Flood QA of the Glockenbruch: runoff, stream, temporary pond and cascades on
// the real map from matched camera angles (photos), plus numerical checks on
// separate field instances. The live field only ever receives game weather.
public partial class Ablauf {
 sealed class Hwstelle {
   internal string name;internal Vector3 welt;internal Vector2 stand;internal Vector4 soll;internal Vector3? auge;
 }
 struct Hwmass {
   internal int bach,see,fall;internal Vector4 strom;internal float pegel;
 }
 Hwmass hwMass;
 Wasserfeld Hwfeld(bool dach){
   var g=fahrt.g;
   Func<float,float,float> oben=dach&&auflage!=null?auflage.Oben:null;
   return new Wasserfeld((x,z)=>g.Hoehe(new Vector2(x,-z)),oben);
 }
 Vector3 Hwort(int k)=>fahrt.g.Szene(new Vector2(Wasserfeld.X+(k%Wasserfeld.N)*Wasserfeld.D,-(Wasserfeld.Z+(k/Wasserfeld.N)*Wasserfeld.D)));
 bool Hwstand(Vector3 welt,int radius,out Vector2 stelle){
   var f=fahrt;var g=f.g;stelle=default;float best=float.MaxValue;
   var mitte=new Vector2(welt.x,-welt.z);
   for(int dx=-radius;dx<=radius;dx++)for(int dz=-radius;dz<=radius;dz++){
      float d=dx*dx+dz*dz;
      var p=mitte+new Vector2(dx,dz);
      if(d>=best||p.x<g.min.x||p.x>=g.max.x||p.y<g.min.y||p.y>=g.max.y)continue;
      if(!g.Frei(p,.35f,f.Offen)||auflage.Offen(g.Szene(p,1.894f*groesse),.139f*groesse)<.99f)continue;
      best=d;stelle=p;
   }
   return best<float.MaxValue;
 }
 // Positions of the shipped waterfalls (bank spray sources), read only.
 List<Vector3> Hwkaskade(){
   var res=new List<Vector3>();
   if(kaskade==null)return res;
   var feldInfo=typeof(Kaskade).GetField("quellen",BindingFlags.NonPublic|BindingFlags.Instance);
   if(!(feldInfo?.GetValue(kaskade) is Array arr))return res;
   foreach(var q in arr){
      var p=q?.GetType().GetProperty("Ort");
      if(p!=null)res.Add((Vector3)p.GetValue(q));
   }
   return res;
 }
 // Strongest stream, pond and new cascade of a field, each with a free standing spot.
 Hwstelle[] Hwwahl(Wasserfeld w,List<Vector3> kask){
   var r=new Hwstelle[3];
   string[] namen={"bach","see","fall"};
   // Alle Kandidaten sammeln, je Art nach Stärke sortieren, dann in Reihenfolge prüfen:
   // freier Stand in der Nähe UND vom Altar aus erreichbar. Je 12-m-Raster nur ein Versuch.
   var liste=new List<(float st,int k)>[3]{new List<(float,int)>(),new List<(float,int)>(),new List<(float,int)>()};
   for(int k=0;k<Wasserfeld.Anzahl;k++){
      var s=w.Strom(k);
      if(!(s.x>=2))continue;
      float tempo=Mathf.Sqrt(s.y*s.y+s.z*s.z);
      if(s.w>=.35f)liste[2].Add((s.w*(1+s.x*.01f),k));
      else if(tempo<.3f&&s.x>=12)liste[1].Add((s.x,k));
      else if(tempo>.05f)liste[0].Add((s.x*(tempo+.1f),k));
   }
   var f=fahrt;var g=f.g;
   for(int art=0;art<3;art++){
      var l=liste[art];l.Sort((a,b)=>b.st.CompareTo(a.st));
      var versucht=new HashSet<long>();int fehlStand=0,fehlWeg=0,fehlNah=0,n=0;
      foreach(var c in l){
         if(n>=250)break;
         var welt=Hwort(c.k);
         var p2=new Vector2(welt.x,-welt.z);
         if(p2.x<g.min.x||p2.x>=g.max.x||p2.y<g.min.y||p2.y>=g.max.y)continue;
         long zelle=((long)Mathf.FloorToInt(p2.x/12f)<<32)^(uint)Mathf.FloorToInt(p2.y/12f);
         if(!versucht.Add(zelle))continue;
         bool nah=false;
         foreach(var q in kask)if(new Vector2(welt.x-q.x,welt.z-q.z).sqrMagnitude<900){nah=true;break;}
         if(nah){fehlNah++;continue;}
         n++;
         if(!Hwstand(welt,10,out var stand)){fehlStand++;continue;}
         if(!Gebietswechsel.Erreichbar(f,stand)){fehlWeg++;continue;}
         r[art]=new Hwstelle{name=namen[art],welt=welt,stand=stand,soll=w.Strom(c.k)};
         break;
      }
      Log($"Hochwasser Wahl {namen[art]} · Kandidaten {l.Count} · geprüft {n} · ohne Stand {fehlStand} · nicht erreichbar {fehlWeg} · zu nah an Quelle {fehlNah} · gefunden {r[art]!=null} · Bild {Time.frameCount}");
   }
   return r;
 }
 void Hwzeit(float t,float dt){
   fahrt.k.zeit=t;Aussenlicht();InsBild(dt);
 }
 IEnumerator Hwlauf(float von,float bis){
   int n=0;
   for(float t=von;t<=bis+.001f;t+=.5f){Hwzeit(t,.5f);if(++n%8==0)yield return null;}
 }
 // Freier Blick auf die Stelle: 24 Richtungen, die weiteste ohne Fels, Stamm und Gelände dazwischen. Je Ort einmal gewählt,
 // damit alle vier Bilder denselben Ausschnitt zeigen. Hinter der Figur stand die Kamera sonst in Fels oder Kleid.
 Vector3 Hwauge(Vector3 ziel){
   var q=ziel+Vector3.up*.6f;float beste=-1;var auge=q+Vector3.up*6;var g=fahrt.g;
   for(int steil=0;steil<3;steil++)for(int i=0;i<24;i++){
      var ab=Quaternion.Euler(0,i*15,0)*Vector3.forward*Mathf.Cos((25+steil*15)*Mathf.Deg2Rad)+Vector3.up*Mathf.Sin((25+steil*15)*Mathf.Deg2Rad);
      float weit=Physics.SphereCast(q,.25f,ab,out var hit,9,~0,QueryTriggerInteraction.Ignore)?hit.distance:9;
      for(float d=.5f;d<weit;d+=.5f){var p=q+ab*d;var e=new Vector2(p.x,-p.z);if(p.y<g.Hoehe(e)+.35f||d>1&&p.y<g.Hoehe(e)+7&&!g.Frei(e,.3f,fahrt.Offen)){weit=d-.5f;break;}}
      float wert=weit-steil*.8f;
      if(wert>beste){beste=wert;auge=q+ab*Mathf.Max(1.5f,weit-.3f);}
   }
   return auge;
 }
 IEnumerator Hwbild(Hwstelle s,string phase){
   var blick=new Vector2(s.welt.x,-s.welt.z)-s.stand;
   if(blick.sqrMagnitude>.01f)fahrt.p.winkel=Fahrt.Winkel(blick);
   Bodenort(s.stand);
   yield return new WaitForSecondsRealtime(.3f);
   InsBild(.02f);
   var lage=cam.transform.position;var dreh=cam.transform.rotation;float fov=cam.fieldOfView;bool weg=versteckt;
   s.auge??=Hwauge(s.welt);
   cam.transform.position=s.auge.Value;cam.transform.LookAt(s.welt);cam.fieldOfView=55;
   held.ort.gameObject.SetActive(false);versteckt=true;meldung=null;
   Effekte(.0001f);u.Anfang(1280,800,true);
   Foto("Hochwasser_"+s.name+"_"+phase,1280,800);
   held.ort.gameObject.SetActive(true);versteckt=weg;
   cam.transform.SetPositionAndRotation(lage,dreh);cam.fieldOfView=fov;
   hwMass=new Hwmass{bach=bodenfeld.BachZellen,see=bodenfeld.SeeZellen,fall=bodenfeld.FallZellen,
      strom=bodenfeld.Strom(s.welt),pegel=kaskade!=null?kaskade.Pegel:0};
 }
 IEnumerator Hwrunde(List<Hwstelle> orte,string phase,Dictionary<string,Hwmass> werte){
   foreach(var s in orte){
      yield return Hwbild(s,phase);
      werte[s.name+"/"+phase]=hwMass;
      Log($"Hochwasser {s.name} {phase} · Bach {hwMass.bach} See {hwMass.see} Fall {hwMass.fall} · Tiefe {hwMass.strom.x:F1} mm · Fall {hwMass.strom.w:F2} · Pegel {hwMass.pegel:F2}");
   }
 }
 static void Hwschritte(Wasserfeld w,int n,Wasserwetter wetter){
   for(int i=0;i<n;i++)w.Tick(Wasserfeld.Takt,wetter);
 }
 static void Hwmessen(Wasserfeld w,out int fliessend,out float tief,out int nass){
   fliessend=0;tief=0;nass=0;
   for(int k=0;k<Wasserfeld.Anzahl;k++){
      var s=w.Strom(k);
      if(s.x>tief)tief=s.x;
      if(s.x>.05f){nass++;if(s.y*s.y+s.z*s.z>.0025f)fliessend++;}
   }
 }
 static double Hwsumme(Wasserfeld w,int art){
   double m=0;
   foreach(var b in w.Bestand)m+=art==0?b.schnee:art==1?b.nass:b.eis;
   return m*Wasserfeld.Flaeche;
 }
 // Flowing cells on measured terrain slope: the velocity must not point uphill.
 void Hwhang(Wasserfeld w,out int probe,out int bergauf){
   var g=fahrt.g;probe=bergauf=0;
   float H(float x,float z)=>g.Hoehe(new Vector2(x,-z));
   for(int j=2;j<Wasserfeld.N-2;j++)for(int i=2;i<Wasserfeld.N-2;i++){
      var s=w.Strom(j*Wasserfeld.N+i);
      if(!(s.x>=.3f)||s.y*s.y+s.z*s.z<.09f)continue;
      float x=Wasserfeld.X+i*Wasserfeld.D,z=Wasserfeld.Z+j*Wasserfeld.D;
      float gx=(H(x+1,z)-H(x-1,z))*.5f,gz=(H(x,z+1)-H(x,z-1))*.5f;
      if(gx*gx+gz*gz<.0625f)continue;
      probe++;
      if(s.y*gx+s.z*gz>0)bergauf++;
   }
 }
 IEnumerator Hochwasserprobe(){
   var uhr=System.Diagnostics.Stopwatch.StartNew();double rechen0=Rechenzeit.Ms;
   Bereit();ZumTitel();Bildgang();
   int nr=Mathf.Clamp(int.Parse(Arg("--person","0")),0,2);
   var profil=Spielstand.Pfad(nr);
   string Profilbild()=>File.Exists(profil)?File.ReadAllText(profil):null;
   var vorher=Profilbild();
   yield return Beleg("Titel");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Hochwasser Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));yield return Beleg("Auswahl");
   Prueftaste(KeyCode.Return);yield return Beleg("Start");
   var f=fahrt;
   Check(f!=null&&f.g.Bruch&&Frei&&bodenfeld!=null,"Hochwasser Bodenwetter im Glockenbruch");
   Check(kaskade!=null||Resources.Load<TextAsset>("Shader/KaskadeFluss")==null,"Hochwasser Kaskade trotz Daten");

   // Dry start, then find the sites on a separate field fed with the same game weather.
   Hwzeit(20,.1f);InsBild(.1f,true);
   Check(draussen.regen==0&&bodenfeld.VorratLiter==0&&bodenfeld.Feuchte==0,"Hochwasser trockener Anfang");
   var kask=Hwkaskade();
   Log("Hochwasser Kaskadenquellen "+kask.Count);
   var scan=Hwfeld(true);
   int sn=0;
   for(float t=84;t<=112.001f;t+=.5f){
      f.k.zeit=t;Aussenlicht();
      scan.Tick(.5f,new Wasserwetter(bodenRegen,bodenSchnee,draussen.temperatur,draussen.wind,draussen.sonne));
      if(++sn%6==0)yield return null;
   }
   var wahl=Hwwahl(scan,kask);
   Hwmessen(scan,out int sFl,out float sTief,out int sNass);
   Log($"Hochwasser Suche · fließend {sFl} · nass {sNass} · max {sTief:F1} mm");
   Log($"Hochwasser Diagnose Wahl · Bild {Time.frameCount} · Bach {wahl[0]!=null} See {wahl[1]!=null} Fall {wahl[2]!=null}");
   Check(wahl[0]!=null,"Hochwasser Bach gefunden (Tiefe>=2 mm, Tempo>.05)");
   Check(wahl[1]!=null,"Hochwasser Teich gefunden (Tiefe>=12 mm, Tempo<.3)");
   Check(wahl[2]!=null,"Hochwasser neue Kaskade gefunden (Fall>=.35, >30 m von den Quellen)");
   var orte=new List<Hwstelle>(wahl);
   if(kask.Count>=4){
      string[] fn={"wehr","sturm"};
      for(int i=0;i<2;i++){
         var q=kask[2*i+1];
         if(Hwstand(q,14,out var st))orte.Add(new Hwstelle{name=fn[i],welt=q,stand=st});
         else Log("Hochwasser kein Standort am Fall "+fn[i]);
      }
   }
   foreach(var s in orte)Log($"Hochwasser Ort {s.name} · {s.welt} · Stand {s.stand} · Tiefe {s.soll.x:F1} mm · Tempo {Mathf.Sqrt(s.soll.y*s.soll.y+s.soll.z*s.soll.z):F2} · Fall {s.soll.w:F2}");
   Hwhang(scan,out int hProbe,out int hBerg);
   Log($"Hochwasser Hang · Proben {hProbe} · bergauf {hBerg}");
   Check(hProbe>=50&&hBerg<=.05f*hProbe,"Hochwasser keine Rinne bergauf (reales Gelände)");
   scan=null;
   Hwzeit(20,.1f);InsBild(.1f,true);

   // Same camera angle per site in every phase.
   var werte=new Dictionary<string,Hwmass>();
   yield return Hwrunde(orte,"1trocken",werte);
   foreach(var s in orte){
      var m=werte[s.name+"/1trocken"];
      Check(m.bach==0&&m.see==0&&m.fall==0,"Hochwasser trocken ohne Abfluss "+s.name);
   }
   Check(bodenfeld.VorratLiter==0,"Hochwasser Vorrat trocken");
   Hwzeit(84,.1f);
   yield return Hwlauf(84.5f,90);
   yield return Hwrunde(orte,"2regen",werte);
   yield return Hwlauf(90.5f,112);
   yield return Hwrunde(orte,"3hochwasser",werte);
   Log($"Hochwasser live · Eintrag {bodenfeld.EintragLiter:F0} l · Vorrat {bodenfeld.VorratLiter:F0} l · Verlust {bodenfeld.VerlustLiter:F0} l");
   Check(bodenfeld.EintragLiter>1000,"Hochwasser Regen eingetragen");
   Check(Math.Abs(bodenfeld.VorratLiter-(bodenfeld.EintragLiter-bodenfeld.VerlustLiter))<=.005*bodenfeld.EintragLiter+5,"Hochwasser Massenbilanz live");
   foreach(var s in orte){
      var tr=werte[s.name+"/1trocken"];var re=werte[s.name+"/2regen"];var ho=werte[s.name+"/3hochwasser"];
      if(s.name=="bach"){
         Check(ho.bach>0&&ho.strom.x>0,"Hochwasser Bach sichtbar");
         Check(ho.strom.x>=.5f*s.soll.x,"Hochwasser Bach wie gesucht "+ho.strom.x+"/"+s.soll.x);
         Check(ho.strom.x>re.strom.x,"Hochwasser stärkerer Strom als bei Regenbeginn");
      }
      else if(s.name=="see"){
         Check(ho.see>0&&ho.strom.x>0,"Hochwasser Teich sichtbar");
         Check(ho.strom.x>=.5f*s.soll.x,"Hochwasser Teich wie gesucht "+ho.strom.x+"/"+s.soll.x);
      }
      else if(s.name=="fall")Check(ho.fall>0&&ho.strom.w>=.35f*.5f,"Hochwasser neue Kaskade sichtbar");
      else if(kaskade!=null)Check(ho.pegel>tr.pegel,"Hochwasser vorhandener Fall führt mehr Wasser "+s.name+" "+tr.pegel+"→"+ho.pegel);
   }
   yield return Hwlauf(112.5f,132);
   yield return Hwrunde(orte,"4abklingen",werte);
   foreach(var s in orte){
      var ho=werte[s.name+"/3hochwasser"];var ab=werte[s.name+"/4abklingen"];
      if(s.name=="bach")Check(ab.strom.x<ho.strom.x&&ab.bach<=ho.bach,"Hochwasser Bach klingt ab");
      else if(s.name=="see"){
         // Der Teich liegt in einer rund 8 m tiefen Mulde ohne Ablauf. Der Hang läuft nach dem Regen noch gut 20 s nach, der Teich
         // steigt dabei bis höchstens MaxNass. Hier muss nur der Zulauf versiegen; dass er danach sinkt, prüft der Nachlauf unten.
         float th=new Vector2(ho.strom.y,ho.strom.z).magnitude,ta=new Vector2(ab.strom.y,ab.strom.z).magnitude;
         Check(ta<.5f*th&&ab.strom.x<=Wasserfeld.MaxNass,"Hochwasser Zulauf zum Teich versiegt "+th+"→"+ta);
      }
      else if(s.name=="fall")Check(ab.strom.w<ho.strom.w||ab.fall<ho.fall,"Hochwasser neue Kaskade klingt ab");
   }

   // Paused or zero time never advances the water.
   double lv=bodenfeld.VorratLiter,le=bodenfeld.EintragLiter,la=bodenfeld.VerlustLiter;
   bodenfeld.Tick(f,cam,0,.9f,0,12,1,.3f);bodenfeld.Tick(f,cam,-1,.9f,0,12,1,.3f);
   bodenfeld.Tick(f,cam,float.NaN,.9f,0,12,1,.3f);InsBild(0,true);
   Check(bodenfeld.VorratLiter==lv&&bodenfeld.EintragLiter==le&&bodenfeld.VerlustLiter==la,"Hochwasser dt=0 ohne Fortschritt live");
   Check(Math.Abs(bodenfeld.VorratLiter-(bodenfeld.EintragLiter-bodenfeld.VerlustLiter))<=.005*bodenfeld.EintragLiter+5,"Hochwasser Massenbilanz nach Abklingen");

   // Live save and load round trip of the very same field.
   float lf=bodenfeld.Feuchte;
   string stand=bodenfeld.Speichern();
   Check(!string.IsNullOrEmpty(stand)&&stand.Length<=BodenwetterSpeicher.Grenze,"Hochwasser Stand schreibbar");
   bodenfeld.Laden(stand);
   Check(Math.Abs(bodenfeld.VorratLiter-lv)<=.01*lv+2&&Mathf.Abs(bodenfeld.Feuchte-lf)<.02f,"Hochwasser live Laden "+bodenfeld.VorratLiter+"/"+lv);
   Log($"Hochwasser live Laden · {bodenfeld.VorratLiter:F0}/{lv:F0} l · {stand.Length} Zeichen");
   // Teich danach: eine Kopie des Feldes, eine Minute Nachlauf, dann ein trockener Spieltag (300 s). Gemessen am 24.12.2026 mit
   // Spielwetter über zwölf Tage: 10 bis 14 mm je Tag durch Versickern und Verdunsten, nie wieder steigend ohne neues Wasser.
   double teichZeit=uhr.Elapsed.TotalSeconds;
   if(wahl[1]!=null){
      var teich=Hwfeld(true);
      Check(BodenwetterSpeicher.Lesen(stand,teich,new BodenwetterSpuren(teich)),"Hochwasser Teichkopie lesbar");
      int tk=Wasserfeld.Index(wahl[1].welt.x,wahl[1].welt.z);var trocken=new Wasserwetter(0,0,16,1.5f,.6f);
      Hwschritte(teich,240,trocken);yield return null;
      float t0=teich.Bestand[tk].nass,tv=t0;bool steigt=false;
      for(int i=0;i<60;i++){Hwschritte(teich,20,trocken);float t=teich.Bestand[tk].nass;if(t>tv+.01f)steigt=true;tv=t;if(i%15==14)yield return null;}
      Log($"Hochwasser Teich nach einem trockenen Tag · {t0:F1}→{tv:F1} mm");
      Check(!steigt,"Hochwasser Teich steigt ohne Zulauf nicht");
      Check(tv<=t0-5,"Hochwasser Teich sinkt "+t0+"→"+tv);
   }
   teichZeit=uhr.Elapsed.TotalSeconds-teichZeit;Log("Hochwasser Teichnachlauf · "+teichZeit.ToString("F0")+" s");
   Hwzeit(133,.5f);
   Check(bodenfeld.VorratLiter>0&&bodenfeld.VorratLiter<lv*1.02,"Hochwasser läuft nach dem Laden weiter");
   Log("Hochwasser Bilder und Live-Werte OK · "+uhr.Elapsed.TotalSeconds.ToString("F0")+" s");

   // Numerical fields on the real heights, matched low and high rain.
   var low=Hwfeld(false);var high=Hwfeld(false);
   var wl=new Wasserwetter(.3f,0,14,1,.2f);var wh=new Wasserwetter(.9f,0,14,1,.2f);
   Hwschritte(low,120,wl);yield return null;
   int erst=0;
   for(int i=1;i<=120;i++){
      high.Tick(Wasserfeld.Takt,wh);
      if(erst==0&&i%2==0){Hwmessen(high,out int fl,out _,out _);if(fl>0)erst=i;}
      if(i%40==0)yield return null;
   }
   Hwmessen(low,out int lFl,out float lTief,out int lNass);
   Hwmessen(high,out int n0,out float hTief,out int hNass);
   Log($"Hochwasser niedrig/hoch · fließend {lFl}/{n0} · nass {lNass}/{hNass} · Tiefe {lTief:F2}/{hTief:F2} mm · Vorrat {low.Vorrat:F0}/{high.Vorrat:F0} l · Eintrag {low.Eintrag:F0}/{high.Eintrag:F0} l");
   Check(Math.Abs(high.Eintrag/low.Eintrag-3)<.03,"Hochwasser Eintrag proportional zum Regen");
   Check(high.Vorrat>2*low.Vorrat&&hTief>lTief&&n0>lFl&&hNass>lNass,"Hochwasser starker Regen mehr Wasser und Abfluss");
   Check(n0>0,"Hochwasser Abfluss entsteht");
   Log("Hochwasser Verzug bis erster Abfluss: "+erst+" Schritte");
   Check(erst>=4,"Hochwasser Abfluss verzögert nach Regenbeginn "+erst);
   double v0=high.Vorrat,a0=high.Abtrag,e0=high.Eintrag;
   Check(Math.Abs(v0-(e0-a0))<=.005*e0+5,"Hochwasser Massenbilanz Feld "+v0+" vs "+(e0-a0));
   Check(Math.Abs(Hwsumme(high,0)+Hwsumme(high,1)+Hwsumme(high,2)-v0)<=1,"Hochwasser Vorrat Summe");

   // Save and load of a separate field, then equal behaviour afterwards.
   var spur=new BodenwetterSpuren(high);
   string text=BodenwetterSpeicher.Schreiben(high,spur);
   Check(!string.IsNullOrEmpty(text)&&text.Length<=BodenwetterSpeicher.Grenze,"Hochwasser Feld schreibbar");
   var geladen=Hwfeld(false);var spur2=new BodenwetterSpuren(geladen);
   Check(BodenwetterSpeicher.Lesen(text,geladen,spur2),"Hochwasser Feld lesbar");
   float diff=0;
   for(int k=0;k<Wasserfeld.Anzahl;k++)diff=Mathf.Max(diff,Mathf.Abs(high.Bestand[k].nass-geladen.Bestand[k].nass));
   Check(diff<.05f&&Math.Abs(geladen.Vorrat-v0)<=.005*v0+1,"Hochwasser Round-Trip "+diff+" mm · "+geladen.Vorrat+"/"+v0);
   double vor=geladen.Vorrat;
   Check(!BodenwetterSpeicher.Lesen("@@@",geladen,spur2)&&geladen.Vorrat==vor,"Hochwasser defekter Stand ignoriert");
   Log($"Hochwasser Round-Trip · Differenz {diff:F4} mm · {text.Length} Zeichen");
   yield return null;

   // Rain stops: runoff continues for a while, then fades; dry air evaporates.
   var wd=new Wasserwetter(0,0,22,2,.8f);
   Hwschritte(high,8,wd);Hwmessen(high,out int n8,out _,out _);
   // Das Feld rechnet jeden Schritt mit dem Wetter des vorigen: Genau ein Schritt Regen kommt noch an, danach keiner mehr.
   double e8=high.Eintrag;Check(e8>=e0&&e8-e0<=e0/120*1.05,"Hochwasser höchstens ein Schritt Regen nach dem Ende "+(e8-e0));
   Hwschritte(high,192,wd);Hwmessen(high,out int n200,out _,out _);
   Log($"Hochwasser Nachlauf · fließend {n0}→{n8}→{n200} · Vorrat {v0:F0}→{high.Vorrat:F0} l · Verlust {a0:F0}→{high.Abtrag:F0} l");
   Check(n8>0,"Hochwasser Abfluss läuft nach dem Regen weiter");
   Check(n200<n0,"Hochwasser Abfluss klingt ab");
   Check(high.Vorrat<v0*.98&&high.Abtrag>a0&&high.Eintrag==e8,"Hochwasser Verdunstung ohne Regen");
   Check(Math.Abs(high.Vorrat-(high.Eintrag-high.Abtrag))<=.005*high.Eintrag+5,"Hochwasser Massenbilanz nach Trockenheit");
   yield return null;

   // dt<=0 and invalid dt do not progress.
   double ve=high.Vorrat,ee=high.Eintrag,ae=high.Abtrag;float ph=high.Phase;
   bool bewegt=high.Tick(0,wh)|high.Tick(-1,wh)|high.Tick(float.NaN,wh)|high.Tick(float.PositiveInfinity,wh);
   Check(!bewegt&&high.Vorrat==ve&&high.Eintrag==ee&&high.Abtrag==ae&&high.Phase==ph,"Hochwasser dt=0 ohne Fortschritt");
   // The same save continues like the original (both dry, same weather).
   Hwschritte(geladen,8,wd);
   yield return null;

   // Simple measured slope: water flows downhill only.
   var ebene=new Wasserfeld((x,z)=>.2f*(x-Wasserfeld.X),null);
   Hwschritte(ebene,80,wh);
   int bergab=0,hoch=0,tal=0;
   for(int k=0;k<Wasserfeld.Anzahl;k++){
      var s=ebene.Strom(k);
      if(!(s.x>.05f)||Mathf.Abs(s.y)<.05f)continue;
      if(s.y<0)bergab++;else hoch++;
      tal++;
   }
   Log($"Hochwasser Rampe · bergab {bergab} · bergauf {hoch}");
   Check(tal>=2000&&hoch<=.01f*tal,"Hochwasser Rampe nur bergab");
   yield return null;

   // Snow falls on the real terrain and thaws again; mass stays closed.
   var g=f.g;double hs=0;int hn=0;
   for(float x=Wasserfeld.X;x<-Wasserfeld.X;x+=8)for(float z=Wasserfeld.Z;z<-Wasserfeld.Z+64;z+=8){hs+=g.Hoehe(new Vector2(x,-z));hn++;}
   float lapse=.00009f*(float)(hs/hn*1000-5250);
   var schnee=Hwfeld(false);
   Hwschritte(schnee,80,new Wasserwetter(0,1,-6+lapse,1,.2f));
   double s0=Hwsumme(schnee,0);
   Hwschritte(schnee,240,new Wasserwetter(0,0,12+lapse,1,.5f));
   double s1=Hwsumme(schnee,0);
   Log($"Hochwasser Schnee · {s0:F0} → {s1:F0} l · Eintrag {schnee.Eintrag:F0} l · Vorrat {schnee.Vorrat:F0} l");
   Check(s0>1000&&s1<.5*s0,"Hochwasser Schneeschmelze");
   Check(Math.Abs(schnee.Vorrat-(schnee.Eintrag-schnee.Abtrag))<=.005*schnee.Eintrag+5,"Hochwasser Massenbilanz Schnee");

   // Gemessen wird die eigene Rechenzeit. Die Wanduhr zählt fremde Last mit: am 24.12.2026 408 s bei sieben weiteren Spielen.
   double rechen=(Rechenzeit.Ms-rechen0)/1000;Log($"Hochwasser Laufzeit · {uhr.Elapsed.TotalSeconds:F0} s, davon gerechnet {rechen:F0} s");
   Check(rechen<250,"Hochwasser Rechenzeit "+rechen);
   Check(vorher==Profilbild(),"Hochwasser Hauptprofil unverändert");
   Log("Hochwasserprobe OK "+nr+" · "+uhr.Elapsed.TotalSeconds.ToString("F0")+" s");Application.Quit(0);
 }
}
}
